using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngouriMath;
using AngouriMath.Extensions;

namespace TutorAiSystem.Services
{
    public class CasSolveResult
    {
        public bool Success { get; set; }
        public string TaskType { get; set; } // "Equation", "Inequality", "Simplify", "System"
        public string InputRaw { get; set; }
        public string NormalizedMath { get; set; }
        public List<string> Roots { get; set; } = new List<string>();
        public string FormattedAnswer { get; set; }
        public string GeneratedSolution { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
        public string Error { get; set; }
    }

    public static class CasEngineService
    {
        // ----------------------------------------------------------------------
        // 1. ТОЧКА ВХОДА ДЛЯ ПАЙПЛАЙНА (вызывается из AiController)
        // ----------------------------------------------------------------------
        // Перегрузка с 3 параметрами (для совместимости)
        public static bool TrySolveTaskText(string taskQuestion, out string finalAnswer, out string generatedSolution)
        {
            return TrySolveTaskText(taskQuestion, out finalAnswer, out generatedSolution, out _);
        }

        // Перегрузка с 4 параметрами (возвращает также StructuredSolution)
        public static bool TrySolveTaskText(
            string taskQuestion,
            out string finalAnswer,
            out string generatedSolution,
            out StructuredSolution structuredSolution)
        {
            finalAnswer = null;
            generatedSolution = null;
            structuredSolution = null;

            if (string.IsNullOrWhiteSpace(taskQuestion))
                return false;

            try
            {
                // 0. ПРИОРИТЕТ: СИСТЕМЫ УРАВНЕНИЙ \begin{cases} eq1 \\ eq2 \end{cases}
                if (taskQuestion.Contains(@"\begin{cases}") || taskQuestion.Contains(@"\cases{") || taskQuestion.Contains(@"\begin{aligned}"))
                {
                    var matchCases = Regex.Match(taskQuestion, @"\\begin\{cases\}([\s\S]+?)\\end\{cases\}");
                    string inner = matchCases.Success ? matchCases.Groups[1].Value : taskQuestion;

                    var eqLines = inner.Split(new[] { @"\\", @"\cr", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                                       .Select(line => line.Replace("$", "").Trim())
                                       .Where(line => line.Contains("="))
                                       .ToList();

                    if (eqLines.Count >= 2)
                    {
                        var sysRes = SolveSystemOfEquations(eqLines[0], eqLines[1], "x", "y");
                        if (sysRes.Success)
                        {
                            string targetedAnswer = ApplyCtSystemTarget(taskQuestion, sysRes.Roots, sysRes.FormattedAnswer);

                            finalAnswer = targetedAnswer;
                            generatedSolution = (targetedAnswer != sysRes.FormattedAnswer)
                                ? sysRes.GeneratedSolution + $"\\newline В соответствии с вопросом задачи ответ: ${targetedAnswer}$."
                                : sysRes.GeneratedSolution;

                            structuredSolution = sysRes.StructuredSolution
                                ?? LlmSolutionParser.Parse(generatedSolution, finalAnswer, "linear-system-cas");

                            return true;
                        }
                    }
                }

                // Защитный шлюз: неоднозначные условия не должны решаться выбором
                // первого попавшегося знака равенства/сравнения.
                var intake = MathTaskIntakeGuard.Inspect(taskQuestion);
                if (!intake.IsAccepted)
                    return false;

                // Извлекаем формулу и очищаем её от LaTeX
                string rawMath = ExtractMathFromText(taskQuestion, out bool isInequality, out bool isEquation);
                if (string.IsNullOrWhiteSpace(rawMath))
                    return false;

                string normalized = ConvertLatexToCas(rawMath);
                string variable = DetectVariable(normalized);

                // А) НЕРАВЕНСТВА (<=, >=, <, >)
                if (isInequality)
                {
                    var ineqRes = SolveInequality(normalized, variable);
                    if (ineqRes.Success)
                    {
                        finalAnswer = ineqRes.FormattedAnswer;
                        generatedSolution = ineqRes.GeneratedSolution;
                        structuredSolution = ineqRes.StructuredSolution
                            ?? LlmSolutionParser.Parse(generatedSolution, finalAnswer, "inequality-cas");
                        return true;
                    }
                }

                // Б) УРАВНЕНИЯ (=)
                if (isEquation)
                {
                    var eqRes = SolveEquation(normalized, variable);
                    if (eqRes.Success)
                    {
                        string targetedAnswer = ApplyCtQuestionTarget(taskQuestion, eqRes.Roots, eqRes.FormattedAnswer);

                        if (targetedAnswer != eqRes.FormattedAnswer)
                        {
                            generatedSolution = eqRes.GeneratedSolution + $"\\newline В соответствии с вопросом задачи ответ: ${targetedAnswer}$.";
                            finalAnswer = targetedAnswer;
                        }
                        else
                        {
                            finalAnswer = eqRes.FormattedAnswer;
                            generatedSolution = eqRes.GeneratedSolution;
                        }

                        structuredSolution = eqRes.StructuredSolution
                            ?? LlmSolutionParser.Parse(generatedSolution, finalAnswer, "equation-cas");

                        return true;
                    }
                }

                // В) УПРОЩЕНИЕ / ВЫЧИСЛЕНИЕ (нет = и нет знаков сравнения)
                var simpRes = SimplifyExpression(normalized);
                if (simpRes.Success)
                {
                    finalAnswer = simpRes.FormattedAnswer;
                    generatedSolution = simpRes.GeneratedSolution;
                    structuredSolution = simpRes.StructuredSolution
                        ?? LlmSolutionParser.Parse(generatedSolution, finalAnswer, "simplify-cas");
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        // Проверка: является ли задача алгебраической (к которой применим CAS)
        public static bool IsCasApplicable(string taskQuestion)
        {
            if (string.IsNullOrWhiteSpace(taskQuestion)) return false;

            if (taskQuestion.Contains(@"\begin{cases}") || taskQuestion.Contains(@"\cases{") || taskQuestion.Contains(@"\begin{aligned}"))
                return true;

            string raw = ExtractMathFromText(taskQuestion, out bool isIneq, out bool isEq);
            if (isIneq || isEq) return true;

            // Если есть явные математические знаки операций
            if (!string.IsNullOrWhiteSpace(raw) && (raw.Contains("+") || raw.Contains("-") || raw.Contains("*") || raw.Contains("/") || raw.Contains("^") || raw.Contains(@"\sqrt")))
                return true;

            return false;
        }

        // ----------------------------------------------------------------------
        // 2. РЕШЕНИЕ УРАВНЕНИЙ (с верификацией подстановкой и отсевом корней)
        // ----------------------------------------------------------------------
        public static CasSolveResult SolveEquation(string equationStr, string variable = "x")
        {
            var result = new CasSolveResult
            {
                TaskType = "Equation",
                InputRaw = equationStr,
                NormalizedMath = equationStr
            };

            try
            {
                Entity left;
                Entity right = 0;

                if (equationStr.Contains("="))
                {
                    var parts = equationStr.Split('=');
                    if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                    {
                        result.Success = false;
                        result.Error = "Уравнение должно содержать ровно один знак равенства и две непустые части.";
                        return result;
                    }

                    left = parts[0].Trim();
                    right = parts[1].Trim();
                }
                else
                {
                    left = equationStr.Trim();
                }

                // А) Логарифмические уравнения: log(a, f(x)) = c => f(x) = a^(c)
                if (left.ToString().StartsWith("log(") && right.ToString().IndexOf(variable) < 0)
                {
                    var logMatch = Regex.Match(left.ToString(), @"log\(([^,]+),\s*([^()]+)\)");
                    if (logMatch.Success)
                    {
                        string baseVal = logMatch.Groups[1].Value.Trim();
                        string argVal = logMatch.Groups[2].Value.Trim();
                        left = argVal;
                        right = $"({baseVal})^({right})";
                    }
                }

                // Б) Показательные уравнения вида: a^(f(x)) = b => f(x) = ln(b) / ln(a)
                var expMatch = Regex.Match(left.ToString(), @"^([0-9\.]+)\s*\^\s*\(([^()]+)\)$");
                if (expMatch.Success && right.ToString().IndexOf(variable) < 0 && double.TryParse(right.ToString(), out double rVal) && rVal > 0)
                {
                    double baseA = double.Parse(expMatch.Groups[1].Value);
                    string powerExpr = expMatch.Groups[2].Value.Trim();
                    double exponentValue = Math.Log(rVal) / Math.Log(baseA);

                    left = powerExpr;
                    right = Math.Abs(exponentValue - Math.Round(exponentValue)) < 1e-6
                        ? Math.Round(exponentValue).ToString()
                        : exponentValue.ToString("0.######");
                }

                // В) Уравнения с модулем: abs(f(x)) = c => f(x) = c ИЛИ f(x) = -c
                var absMatch = Regex.Match(left.ToString(), @"^abs\(([^()]+)\)$");
                if (absMatch.Success && right.ToString().IndexOf(variable) < 0)
                {
                    string inner = absMatch.Groups[1].Value.Trim();
                    var solPos = SolveEquation($"{inner} = {right}", variable);
                    var solNeg = SolveEquation($"{inner} = -({right})", variable);

                    var allAbsRoots = solPos.Roots.Concat(solNeg.Roots).Distinct().ToList();
                    allAbsRoots = SortRoots(allAbsRoots);

                    var absSol = new StructuredSolution
                    {
                        TemplateId = "abs-equation-cas",
                        MethodName = "Раскрытие модуля",
                        FinalAnswerLatex = string.Join("; ", allAbsRoots),
                        FinalAnswerPlain = string.Join("; ", allAbsRoots)
                    };
                    absSol.AddStep("Раскрытие модуля", null, $"Рассматриваем два случая: ${inner} = {right}$ или ${inner} = -({right})$.");
                    absSol.AddStep("Найденные корни", null, $"$x = {string.Join("; ", allAbsRoots)}$");

                    return new CasSolveResult
                    {
                        TaskType = "Equation",
                        Success = true,
                        Roots = allAbsRoots,
                        FormattedAnswer = allAbsRoots.Any() ? string.Join("; ", allAbsRoots) : "нет корней",
                        GeneratedSolution = $"Раскроем модуль на два случая: ${inner} = {right}$ или ${inner} = -({right})$.\\newline Ответ: ${string.Join("; ", allAbsRoots)}$",
                        StructuredSolution = absSol
                    };
                }

                var statement = left.Equalizes(right);
                var solutions = statement.Solve(variable);

                var verifiedRoots = new List<string>();

                if (solutions is Entity.Set.FiniteSet finiteSet)
                {
                    foreach (var sol in finiteSet)
                    {
                        string s = sol.Simplify().ToString();

                        // Исключаем комплексные корни (содержащие мнимую единицу 'i')
                        if (Regex.IsMatch(s, @"\b[iI]\b")) continue;

                        // Проверка подстановкой (Substitution check) для отсечения посторонних корней ОДЗ
                        if (VerifyRootBySubstitution(left, right, variable, sol))
                        {
                            verifiedRoots.Add(FormatAngouriOutput(s));
                        }
                    }
                }
                else
                {
                    string strSol = solutions.ToString();
                    if (strSol != "{ }" && strSol != "empty" && !Regex.IsMatch(strSol, @"\b[iI]\b"))
                    {
                        verifiedRoots.Add(FormatAngouriOutput(strSol));
                    }
                }

                verifiedRoots = SortRoots(verifiedRoots);

                result.Success = true;
                result.Roots = verifiedRoots;

                if (!verifiedRoots.Any())
                {
                    result.FormattedAnswer = "нет корней";
                    var emptySol = new StructuredSolution
                    {
                        TemplateId = "equation-no-roots",
                        MethodName = "Исследование уравнения на ОДЗ",
                        FinalAnswerLatex = "\\varnothing",
                        FinalAnswerPlain = "нет корней"
                    };
                    emptySol.AddStep("Анализ уравнения", ConvertToDisplayLatex(equationStr), "Действительных корней нет (ОДЗ не выполняется либо D < 0).");
                    result.StructuredSolution = emptySol;
                    result.GeneratedSolution = emptySol.ToFormattedLatexString();
                }
                else
                {
                    result.FormattedAnswer = string.Join("; ", verifiedRoots);

                    // Пробуем построить пошаговое экзаменационное решение через SolutionBuilder
                    if (TryBuildQuadraticSolutionFromCas(left, right, variable, verifiedRoots, out var builtSol))
                    {
                        result.StructuredSolution = builtSol;
                        result.GeneratedSolution = builtSol.ToFormattedLatexString();
                    }
                    else
                    {
                        // Стандартное пошаговое структурированное решение CAS
                        var defaultSol = new StructuredSolution
                        {
                            TemplateId = "equation-symbolic-cas",
                            MethodName = "Аналитическое решение уравнения",
                            FinalAnswerLatex = result.FormattedAnswer,
                            FinalAnswerPlain = result.FormattedAnswer
                        };
                        defaultSol.AddStep("Исходное уравнение", null, $"${ConvertToDisplayLatex(equationStr)}$");
                        defaultSol.AddStep("Преобразование и нахождение корней", null,
                            verifiedRoots.Count == 1
                                ? $"${variable} = {result.FormattedAnswer}$"
                                : $"${variable}_1, {variable}_2 = {result.FormattedAnswer}$");

                        result.StructuredSolution = defaultSol;
                        result.GeneratedSolution = defaultSol.ToFormattedLatexString();
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        }

        // ----------------------------------------------------------------------
        // 6. СИСТЕМЫ УРАВНЕНИЙ С ДВУМЯ ПЕРЕМЕННЫМИ (C# 7.3 совместимо)
        // ----------------------------------------------------------------------
        public static CasSolveResult SolveSystemOfEquations(string eq1Str, string eq2Str, string var1 = "x", string var2 = "y")
        {
            var result = new CasSolveResult
            {
                TaskType = "System",
                InputRaw = $"{eq1Str}; {eq2Str}"
            };

            try
            {
                string norm1 = ConvertLatexToCas(eq1Str);
                string norm2 = ConvertLatexToCas(eq2Str);

                var parts1 = norm1.Split('=');
                var parts2 = norm2.Split('=');

                Entity left1 = parts1[0].Trim();
                Entity right1 = parts1.Length > 1 ? parts1[1].Trim() : "0";
                Entity left2 = parts2[0].Trim();
                Entity right2 = parts2.Length > 1 ? parts2[1].Trim() : "0";

                Entity statement1 = left1.Equalizes(right1);
                Entity statement2 = left2.Equalizes(right2);

                var pairs = new List<Tuple<double, double>>();

                // Пробуем выразить переменные методом подстановки
                bool solved = TrySubstitution(statement1, statement2, var1, var2, pairs) ||
                              TrySubstitution(statement2, statement1, var1, var2, pairs) ||
                              TrySubstitution(statement1, statement2, var2, var1, pairs, inverted: true) ||
                              TrySubstitution(statement2, statement1, var2, var1, pairs, inverted: true);

                if (!solved || !pairs.Any())
                {
                    result.Success = true;
                    result.FormattedAnswer = "нет решений";
                    result.GeneratedSolution = "Система уравнений не имеет действительных решений.";
                    return result;
                }

                // Убираем дубликаты
                var uniquePairs = pairs
                    .GroupBy(p => $"{Math.Round(p.Item1, 4)};{Math.Round(p.Item2, 4)}")
                    .Select(g => g.First())
                    .OrderBy(p => p.Item1)
                    .ThenBy(p => p.Item2)
                    .ToList();

                var pairStrings = uniquePairs.Select(p => $"({p.Item1}; {p.Item2})").ToList();

                result.Success = true;
                result.Roots = pairStrings;
                result.FormattedAnswer = string.Join("; ", pairStrings);
                result.GeneratedSolution =
                    $"Решим систему уравнений методом подстановки:\\newline " +
                    $"$\\begin{{cases}} {ConvertToDisplayLatex(norm1)} \\\\ {ConvertToDisplayLatex(norm2)} \\end{{cases}}$.\\newline " +
                    (pairStrings.Count == 1
                        ? $"Решение системы: $(x; y) = {result.FormattedAnswer}$."
                        : $"Решения системы: ${result.FormattedAnswer}$.") +
                    $"\\newline Ответ: ${result.FormattedAnswer}$";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        }

        private static bool TrySubstitution(
            Entity eqMain,
            Entity eqExpress,
            string solveVar,
            string expressVar,
            List<Tuple<double, double>> pairs,
            bool inverted = false)
        {
            try
            {
                var expressed = eqExpress.Solve(expressVar);
                var fSet = expressed as Entity.Set.FiniteSet;
                if (fSet == null || !fSet.Any())
                    return false;

                bool found = false;

                foreach (var exprVal in fSet)
                {
                    string exprStr = exprVal.Simplify().ToString();
                    if (Regex.IsMatch(exprStr, @"\b[iI]\b")) continue;

                    var subStatement = eqMain.Substitute(expressVar, exprVal);
                    var mainSolutions = subStatement.Solve(solveVar);

                    var mainSet = mainSolutions as Entity.Set.FiniteSet;
                    if (mainSet != null)
                    {
                        foreach (var mainRoot in mainSet)
                        {
                            string mStr = mainRoot.Simplify().ToString();
                            if (Regex.IsMatch(mStr, @"\b[iI]\b")) continue;

                            if (double.TryParse(mainRoot.EvalNumerical().ToString(), out double sVal))
                            {
                                var eValEntity = exprVal.Substitute(solveVar, sVal).EvalNumerical();
                                if (double.TryParse(eValEntity.ToString(), out double eVal))
                                {
                                    if (!double.IsNaN(sVal) && !double.IsNaN(eVal) &&
                                        !double.IsInfinity(sVal) && !double.IsInfinity(eVal))
                                    {
                                        double fx = inverted ? Math.Round(eVal, 4) : Math.Round(sVal, 4);
                                        double fy = inverted ? Math.Round(sVal, 4) : Math.Round(eVal, 4);

                                        pairs.Add(Tuple.Create(fx, fy));
                                        found = true;
                                    }
                                }
                            }
                        }
                    }
                }

                return found;
            }
            catch
            {
                return false;
            }
        }

        // ----------------------------------------------------------------------
        // 4. РЕШЕНИЕ НЕРАВЕНСТВ (Метод интервалов)
        // ----------------------------------------------------------------------
        public static CasSolveResult SolveInequality(string inequalityStr, string variable = "x")
        {
            var result = new CasSolveResult
            {
                TaskType = "Inequality",
                InputRaw = inequalityStr,
                NormalizedMath = inequalityStr
            };

            try
            {
                string op = null;
                if (inequalityStr.Contains("<=")) op = "<=";
                else if (inequalityStr.Contains(">=")) op = ">=";
                else if (inequalityStr.Contains("<")) op = "<";
                else if (inequalityStr.Contains(">")) op = ">";

                if (op == null)
                {
                    result.Success = false;
                    return result;
                }

                var parts = inequalityStr.Split(new[] { op }, StringSplitOptions.None);
                string leftStr = parts[0].Trim();
                string rightStr = parts[1].Trim();

                // Учет ОДЗ для логарифмических неравенств вида log_a(x - c) <= b
                if (leftStr.StartsWith("log(") && double.TryParse(rightStr, out double rNum))
                {
                    var logM = Regex.Match(leftStr, @"log\(([^,]+),\s*([^()]+)\)");
                    if (logM.Success)
                    {
                        double baseVal = double.Parse(logM.Groups[1].Value);
                        string arg = logM.Groups[2].Value.Trim();
                        double rightBound = Math.Pow(baseVal, rNum);

                        // Решаем arg > 0 и arg <= rightBound
                        var solArgZero = SolveEquation($"{arg} = 0", variable);
                        var solArgRight = SolveEquation($"{arg} = {rightBound}", variable);

                        if (solArgZero.Roots.Any() && solArgRight.Roots.Any())
                        {
                            string low = solArgZero.Roots.First();
                            string high = solArgRight.Roots.First();
                            string ansStr = $"({low}; {high}]";

                            result.Success = true;
                            result.FormattedAnswer = ansStr;
                            result.GeneratedSolution = $"Решим логарифмическое неравенство с учетом ОДЗ: ${arg} > 0$ и ${arg} \\le {rightBound}$.\\newline Ответ: ${ansStr}$";
                            return result;
                        }
                    }
                }

                string exprStr = $"(({leftStr}) - ({rightStr}))";
                Entity diffExpr = exprStr;

                var zeroRoots = new List<double>();
                try
                {
                    var sol = diffExpr.Equalizes(0).Solve(variable);
                    if (sol is Entity.Set.FiniteSet fSet)
                    {
                        foreach (var root in fSet)
                        {
                            if (double.TryParse(root.EvalNumerical().ToString(), out double d))
                            {
                                if (!double.IsNaN(d) && !double.IsInfinity(d))
                                    zeroRoots.Add(d);
                            }
                        }
                    }
                }
                catch { }

                var domainBreaks = ExtractDenominatorRoots(leftStr + " + " + rightStr, variable);
                var allPoints = zeroRoots.Concat(domainBreaks).Distinct().OrderBy(x => x).ToList();

                if (!allPoints.Any())
                {
                    bool satisfies = TestInequalityPoint(diffExpr, variable, 0, op);
                    result.Success = true;
                    result.FormattedAnswer = satisfies ? "(-infty; +infty)" : "нет решений";
                    result.GeneratedSolution = $"Неравенство ${ConvertToDisplayLatex(inequalityStr)}$ верно при $x \\in {result.FormattedAnswer}$.";
                    return result;
                }

                var intervals = new List<string>();
                var testPoints = new List<double> { allPoints.First() - 1 };
                for (int i = 0; i < allPoints.Count - 1; i++)
                {
                    testPoints.Add((allPoints[i] + allPoints[i + 1]) / 2.0);
                }
                testPoints.Add(allPoints.Last() + 1);

                for (int i = 0; i < testPoints.Count; i++)
                {
                    double testX = testPoints[i];
                    if (TestInequalityPoint(diffExpr, variable, testX, op))
                    {
                        string leftBound = (i == 0) ? "(-\\infty" : FormatIntervalPoint(allPoints[i - 1], domainBreaks, op, isLeft: true);
                        string rightBound = (i == testPoints.Count - 1) ? "+\\infty)" : FormatIntervalPoint(allPoints[i], domainBreaks, op, isLeft: false);

                        intervals.Add($"{leftBound}; {rightBound}");
                    }
                }

                result.Success = true;
                result.FormattedAnswer = intervals.Any() ? string.Join(" \\cup ", intervals) : "нет решений";
                result.GeneratedSolution =
                    $"Решим неравенство методом интервалов: ${ConvertToDisplayLatex(inequalityStr)}$.\\newline " +
                    $"Критические точки: ${string.Join("; ", allPoints.Select(p => Math.Round(p, 3)))}$.\\newline " +
                    $"Множество решений: ${variable} \\in {result.FormattedAnswer}$.\\newline " +
                    $"Ответ: ${result.FormattedAnswer}$";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        }

        // ----------------------------------------------------------------------
        // 5. УПРОЩЕНИЕ ВЫРАЖЕНИЙ
        // ----------------------------------------------------------------------
        public static CasSolveResult SimplifyExpression(string expressionStr)
        {
            var result = new CasSolveResult
            {
                TaskType = "Simplify",
                InputRaw = expressionStr,
                NormalizedMath = expressionStr
            };

            try
            {
                Entity expr = expressionStr;
                var simplified = expr.Simplify();
                string output = simplified.ToString();

                if (output.Contains("provided"))
                {
                    output = output.Split(new[] { "provided" }, StringSplitOptions.None)[0].Trim();
                }

                string answer = ConvertToDisplayLatex(output);

                result.Success = true;
                result.FormattedAnswer = answer;
                result.GeneratedSolution =
                    $"Упростим выражение: ${ConvertToDisplayLatex(expressionStr)}$.\\newline " +
                    $"В результате тождественных преобразований получаем:\\newline " +
                    $"${answer}$.\\newline " +
                    $"Ответ: ${answer}$";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        }

        // ----------------------------------------------------------------------
        // 6. ТРАНСЛЯТОР LATEX -> CAS
        // ----------------------------------------------------------------------
        public static string ConvertLatexToCas(string latex)
        {
            string s = latex.Trim();

            s = s.Replace(@"\le", "<=").Replace(@"\leq", "<=").Replace(@"\leqslant", "<=")
                 .Replace(@"\ge", ">=").Replace(@"\geq", ">=").Replace(@"\geqslant", ">=");

            // 1. Сначала преобразуем корни, чтобы убрать внутренние фигурные скобки из знаменателей дробей
            while (s.Contains(@"\sqrt["))
            {
                var match = Regex.Match(s, @"\\sqrt\[([^\]]+)\]\{([^{}]+)\}");
                if (!match.Success) break;
                s = s.Replace(match.Value, $"(({match.Groups[2].Value})^(1/({match.Groups[1].Value})))");
            }

            while (s.Contains(@"\sqrt"))
            {
                var match = Regex.Match(s, @"\\sqrt\{([^{}]+)\}");
                if (!match.Success) break;
                s = s.Replace(match.Value, $"sqrt({match.Groups[1].Value})");
            }

            // 2. Теперь дроби с корнями в знаменателе раскрываются без сбоев
            while (s.Contains(@"\frac"))
            {
                var match = Regex.Match(s, @"\\frac\{([^{}]+)\}\{([^{}]+)\}");
                if (!match.Success) break;
                s = s.Replace(match.Value, $"(({match.Groups[1].Value})/({match.Groups[2].Value}))");
            }
            s = Regex.Replace(s, @"\\frac\s*(\d+|\w)\s*(\d+|\w)", "(($1)/($2))");
            s = s.Replace(@"\frac", "");

            s = Regex.Replace(s, @"\\log_\{?([0-9a-zA-Z]+)\}?\s*\(([^()]+)\)", "log($1, $2)");
            s = Regex.Replace(s, @"\\log_\{?([0-9a-zA-Z]+)\}?\s*([a-zA-Z0-9]+)", "log($1, $2)");
            s = Regex.Replace(s, @"\\ln\s*\(([^()]+)\)", "ln($1)");
            s = Regex.Replace(s, @"\\lg\s*\(([^()]+)\)", "log(10, $1)");
            s = Regex.Replace(s, @"\|([^|]+)\|", "abs($1)");
            s = Regex.Replace(s, @"\^\{([^{}]+)\}", "^($1)");

            s = s.Replace(@"\sin", "sin").Replace(@"\cos", "cos")
                 .Replace(@"\tg", "tan").Replace(@"\tan", "tan")
                 .Replace(@"\ctg", "cot").Replace(@"\cot", "cot");

            s = s.Replace(@"\cdot", "*").Replace(@"\times", "*")
                 .Replace(":", "/").Replace("{", "(").Replace("}", ")")
                 .Replace(@"\", "");

            s = Regex.Replace(s, @"(\d)\s*([a-zA-Z\(])", "$1*$2");
            s = Regex.Replace(s, @"\)\s*\(", ")*(");
            s = Regex.Replace(s, @"\)\s*(\d)", ")*$1");
            s = Regex.Replace(s, @"\)\s*([a-zA-Z])", ")*$1");
            s = Regex.Replace(s, @"\b([a-zA-Z])\s*\(", "$1*(");

            return s;
        }

        // ----------------------------------------------------------------------
        // 7. ВСПОМОГАТЕЛЬНЫЕ МАТЕМАТИЧЕСКИЕ МЕТОДЫ И ПОСТПРОЦЕССОРЫ ЦТ
        // ----------------------------------------------------------------------
        public static string ApplyCtQuestionTarget(string questionText, List<string> roots, string defaultAnswer)
        {
            if (roots == null || !roots.Any() || roots.Contains("нет корней"))
                return defaultAnswer;

            string q = questionText.ToLowerInvariant();
            var nums = new List<double>();
            foreach (var r in roots)
            {
                if (double.TryParse(r, out double d)) nums.Add(d);
            }

            if (!nums.Any()) return defaultAnswer;

            if (q.Contains("сумму корней") || q.Contains("сумме корней") || q.Contains("сумма корней"))
            {
                double sum = nums.Sum();
                return (Math.Abs(sum - Math.Round(sum)) < 1e-5) ? Math.Round(sum).ToString() : sum.ToString("0.##");
            }

            if (q.Contains("произведение корней") || q.Contains("произведению корней"))
            {
                double prod = nums.Aggregate(1.0, (acc, val) => acc * val);
                return (Math.Abs(prod - Math.Round(prod)) < 1e-5) ? Math.Round(prod).ToString() : prod.ToString("0.##");
            }

            if (q.Contains("наибольший корень") || q.Contains("больший корень") || q.Contains("максимальный корень"))
            {
                double max = nums.Max();
                return (Math.Abs(max - Math.Round(max)) < 1e-5) ? Math.Round(max).ToString() : max.ToString("0.##");
            }

            if (q.Contains("наименьший корень") || q.Contains("меньший корень") || q.Contains("минимальный корень"))
            {
                double min = nums.Min();
                return (Math.Abs(min - Math.Round(min)) < 1e-5) ? Math.Round(min).ToString() : min.ToString("0.##");
            }

            if (q.Contains("число корней") || q.Contains("количество корней") || q.Contains("сколько корней"))
            {
                return nums.Count.ToString();
            }

            return defaultAnswer;
        }

        public static string ApplyCtSystemTarget(string questionText, List<string> pairs, string defaultAnswer)
        {
            if (pairs == null || !pairs.Any() || defaultAnswer == "нет решений")
                return defaultAnswer;

            string q = questionText.ToLowerInvariant();
            var match = Regex.Match(pairs[0], @"\(([^;]+);\s*([^)]+)\)");
            if (!match.Success) return defaultAnswer;

            if (double.TryParse(match.Groups[1].Value, out double x0) && double.TryParse(match.Groups[2].Value, out double y0))
            {
                if (q.Contains("x_0 + y_0") || q.Contains("x0 + y0") || q.Contains("сумму x_0 + y_0") ||
                    q.Contains("сумму решений") || q.Contains("сумма решений"))
                {
                    double sum = x0 + y0;
                    return (Math.Abs(sum - Math.Round(sum)) < 1e-5) ? Math.Round(sum).ToString() : sum.ToString("0.##");
                }

                if (q.Contains("x_0 \\cdot y_0") || q.Contains("x_0 * y_0") || q.Contains("x0 * y0") ||
                    q.Contains("произведение решений") || q.Contains("произведению решений"))
                {
                    double prod = x0 * y0;
                    return (Math.Abs(prod - Math.Round(prod)) < 1e-5) ? Math.Round(prod).ToString() : prod.ToString("0.##");
                }

                if (q.Contains("x_0 - y_0") || q.Contains("x0 - y0") || q.Contains("разность решений"))
                {
                    double diff = x0 - y0;
                    return (Math.Abs(diff - Math.Round(diff)) < 1e-5) ? Math.Round(diff).ToString() : diff.ToString("0.##");
                }
            }

            return defaultAnswer;
        }

        private static string ExtractMathFromText(string text, out bool isInequality, out bool isEquation)
        {
            isInequality = false;
            isEquation = false;

            var matches = Regex.Matches(text, @"\$([^$]+)\$");
            var formulas = matches.Cast<Match>().Select(m => m.Groups[1].Value.Trim()).ToList();

            var ineqCandidate = formulas.FirstOrDefault(f => ContainsInequalitySymbol(f));
            if (ineqCandidate != null)
            {
                isInequality = true;
                return ineqCandidate;
            }

            var eqCandidate = formulas.FirstOrDefault(f => f.Contains("="));
            if (eqCandidate != null)
            {
                isEquation = true;
                return eqCandidate;
            }

            if (!formulas.Any())
            {
                if (ContainsInequalitySymbol(text))
                {
                    isInequality = true;
                    return text.Trim();
                }
                if (text.Contains("="))
                {
                    isEquation = true;
                    return text.Trim();
                }
                return text.Trim();
            }

            return formulas.OrderByDescending(f => f.Length).First();
        }

        private static bool ContainsInequalitySymbol(string s)
        {
            return s.Contains("<=") || s.Contains(">=") || s.Contains("<") || s.Contains(">") ||
                   s.Contains(@"\le") || s.Contains(@"\ge") || s.Contains(@"\leqslant") || s.Contains(@"\geqslant");
        }

        private static string DetectVariable(string math)
        {
            foreach (var cand in new[] { "x", "y", "t", "a", "b", "z" })
            {
                if (Regex.IsMatch(math, $@"\b{cand}\b")) return cand;
            }
            return "x";
        }

        private static bool VerifyRootBySubstitution(Entity left, Entity right, string variable, Entity root)
        {
            try
            {
                var subLeft = left.Substitute(variable, root);
                var subRight = right.Substitute(variable, root);

                double valL = (double)subLeft.EvalNumerical();
                double valR = (double)subRight.EvalNumerical();

                if (double.IsNaN(valL) || double.IsNaN(valR) || double.IsInfinity(valL) || double.IsInfinity(valR))
                    return false;

                return Math.Abs(valL - valR) < 1e-4;
            }
            catch
            {
                return false;
            }
        }

        private static List<double> ExtractDenominatorRoots(string math, string variable)
        {
            var result = new List<double>();
            var matches = Regex.Matches(math, @"/\s*\(([^()]+)\)");
            foreach (Match m in matches)
            {
                try
                {
                    Entity den = m.Groups[1].Value;
                    var sol = den.Equalizes(0).Solve(variable);
                    if (sol is Entity.Set.FiniteSet set)
                    {
                        foreach (var root in set)
                        {
                            if (double.TryParse(root.EvalNumerical().ToString(), out double d))
                                result.Add(d);
                        }
                    }
                }
                catch { }
            }
            return result.Distinct().ToList();
        }

        private static bool TestInequalityPoint(Entity diffExpr, string variable, double point, string op)
        {
            try
            {
                double val = (double)diffExpr.Substitute(variable, point).EvalNumerical();
                if (double.IsNaN(val) || double.IsInfinity(val)) return false;

                if (op == "<=") return val <= 1e-7;
                if (op == ">=") return val >= -1e-7;
                if (op == "<") return val < -1e-7;
                if (op == ">") return val > 1e-7;
            }
            catch { }
            return false;
        }

        private static string FormatIntervalPoint(double pt, List<double> domainBreaks, string op, bool isLeft)
        {
            bool isStrict = (op == "<" || op == ">");
            bool isExcluded = isStrict || domainBreaks.Any(b => Math.Abs(b - pt) < 1e-5);

            string bracket = isLeft ? (isExcluded ? "(" : "[") : (isExcluded ? ")" : "]");
            string valStr = (Math.Abs(pt - Math.Round(pt)) < 1e-5) ? Math.Round(pt).ToString() : pt.ToString("0.##");

            if (valStr.Contains("\\infty") || valStr.Contains("infty"))
            {
                return isLeft ? $"({valStr}" : $"{valStr})";
            }
            return isLeft ? $"{bracket}{valStr}" : $"{valStr}{bracket}";
        }

        private static string FormatAngouriOutput(string s)
        {
            string clean = s.Replace(" ", "");
            clean = Regex.Replace(clean, @"sqrt\(([^()]+)\)", @"\sqrt{$1}");
            return clean;
        }

        private static string ConvertToDisplayLatex(string str)
        {
            string s = str;
            s = Regex.Replace(s, @"sqrt\(([^()]+)\)", @"\sqrt{$1}");
            s = Regex.Replace(s, @"log\(([^,]+),\s*([^()]+)\)", @"\log_{$1}($2)");

            s = s.Replace("*", @" \cdot ")
                 .Replace("<=", @" \le ")
                 .Replace(">=", @" \ge ");

            return s;
        }

        private static List<string> SortRoots(List<string> roots)
        {
            return roots.OrderBy(r =>
            {
                if (double.TryParse(r, out double d)) return d;
                return 999999.0;
            }).ToList();
        }

        private static bool TryBuildQuadraticSolutionFromCas(
            Entity left,
            Entity right,
            string variable,
            List<string> verifiedRoots,
            out StructuredSolution structured)
        {
            structured = null;
            if (verifiedRoots == null || verifiedRoots.Count == 0) return false;

            try
            {
                // P(x) = left - right
                Entity diff = (left - right).Simplify();

                // Вычисляем значения в точках 0, 1, -1 для извлечения a, b, c
                double p0 = (double)diff.Substitute(variable, 0).EvalNumerical();
                double p1 = (double)diff.Substitute(variable, 1).EvalNumerical();
                double pm1 = (double)diff.Substitute(variable, -1).EvalNumerical();
                double p2 = (double)diff.Substitute(variable, 2).EvalNumerical();

                if (double.IsNaN(p0) || double.IsNaN(p1) || double.IsNaN(pm1) || double.IsNaN(p2))
                    return false;

                // Извлекаем коэффициенты квадратичной функции
                double c = p0;
                double a = (p1 + pm1 - 2.0 * c) / 2.0;
                double b = (p1 - pm1) / 2.0;

                // Проверка: действительно ли это квадратичная функция (степень строго 2, a != 0)
                if (Math.Abs(a) < 1e-4) return false;

                // Контрольная проверка на третьей точке x = 2, чтобы исключить степени выше 2 (x^3, x^4 и т.д.)
                double expectedP2 = a * 4.0 + b * 2.0 + c;
                if (Math.Abs(p2 - expectedP2) > 1e-4) return false;

                // Проверяем, являются ли коэффициенты целыми числами
                if (Math.Abs(a - Math.Round(a)) > 1e-4 ||
                    Math.Abs(b - Math.Round(b)) > 1e-4 ||
                    Math.Abs(c - Math.Round(c)) > 1e-4)
                {
                    return false;
                }

                int intA = (int)Math.Round(a);
                int intB = (int)Math.Round(b);
                int intC = (int)Math.Round(c);

                if (verifiedRoots.Count == 2 &&
                    double.TryParse(verifiedRoots[0], out double r1) &&
                    double.TryParse(verifiedRoots[1], out double r2))
                {
                    int x1 = (int)Math.Round(r1);
                    int x2 = (int)Math.Round(r2);

                    // 1. Неполное вида ax^2 + bx = 0
                    if (intC == 0 && intB != 0)
                    {
                        int k = -intB / intA;
                        var p = new Dictionary<string, object> { { "a", intA }, { "b", intB }, { "k", k } };
                        structured = SolutionBuilderRegistry.Build("quad-incomplete-b", p);
                        return structured != null;
                    }

                    // 2. Неполное вида x^2 - c = 0
                    if (intB == 0 && intC < 0 && intA == 1)
                    {
                        int r = (int)Math.Round(Math.Sqrt(-intC));
                        var p = new Dictionary<string, object> { { "r", r } };
                        structured = SolutionBuilderRegistry.Build("quad-incomplete-c", p);
                        return structured != null;
                    }

                    // 3. Приведенное x^2 + bx + c = 0
                    if (intA == 1)
                    {
                        var p = new Dictionary<string, object> { { "b", intB }, { "c", intC }, { "x1", x1 }, { "x2", x2 } };
                        structured = SolutionBuilderRegistry.Build("quad-monic", p);
                        return structured != null;
                    }
                    else
                    {
                        // 4. Полное неприведенное ax^2 + bx + c = 0
                        var p = new Dictionary<string, object> { { "a", intA }, { "b", intB }, { "c", intC }, { "x1", x1 }, { "x2", x2 } };
                        structured = SolutionBuilderRegistry.Build("quad-non-monic", p);
                        return structured != null;
                    }
                }
            }
            catch
            {
                return false;
            }

            return false;
        }
    }
}