using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace TutorAiSystem.Services
{
    public enum PolynomialSolveStatus { Solved, NoRealRoots, Identity, Unsupported, Invalid }

    public sealed class PolynomialSolveResult
    {
        public PolynomialSolveStatus Status { get; set; }
        public string Answer { get; set; }
        public string Solution { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
        public string Diagnostic { get; set; }
        public int PolynomialDegree { get; set; } = -1;
        public string Variable { get; set; }
    }

    /// <summary>
    /// Exact solver for one-variable polynomial equations of degree at most two.
    /// Arithmetic is rational and unsupported syntax is rejected, never approximated.
    /// </summary>
    public static class ExactPolynomialEquationSolver
    {
        public static PolynomialSolveResult Solve(string question)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(question))
                    return Unsupported("Пустое условие.");

                string equation = ExtractEquation(question);
                equation = ExpandLatexFractions(equation);
                equation = equation.Replace(@"\cdot", "*").Replace(@"\times", "*")
                                   .Replace("×", "*").Replace("·", "*").Replace("÷", "/");
                equation = Regex.Replace(equation, @"\\(?:left|right|displaystyle|,|;|!|quad|qquad)", "");
                equation = equation.Replace("{", "(").Replace("}", ")");
                equation = Regex.Replace(equation, @"\^\s*\(\s*(\d+)\s*\)", "^$1");
                equation = equation.Replace(" ", "").Replace("\t", "").Replace("\r", "").Replace("\n", "");

                if (equation.Contains("\\"))
                    return Unsupported("Обнаружена неподдерживаемая команда LaTeX.");

                int eq = equation.IndexOf('=');
                string left = equation.Substring(0, eq);
                string right = equation.Substring(eq + 1);

                string variableScan = Regex.Replace(equation, @"\\[A-Za-z]+", "");
                MatchCollection variableMatches = Regex.Matches(variableScan, @"[A-Za-z]");
                var variables = new System.Collections.Generic.HashSet<char>();
                foreach (Match match in variableMatches)
                    variables.Add(match.Value[0]);

                if (variables.Count != 1)
                    return Unsupported("Поддерживается уравнение с одной явно указанной переменной.");

                char variable = System.Linq.Enumerable.First(variables);
                Polynomial polynomial = new Parser(left, variable).Parse() - new Parser(right, variable).Parse();
                int degree = polynomial.Degree;

                if (degree < 0)
                {
                    string answer = variable + @" \in \mathbb{R}";
                    var solution = BuildSolution("Проверим равенство", "P(" + variable + ")=0",
                        "0=0", "Получено тождество, поэтому подходит любое действительное значение переменной.");
                    solution.FinalAnswerLatex = answer;
                    solution.FinalAnswerPlain = "любое действительное число";
                    return Success(PolynomialSolveStatus.Identity, answer, solution, degree, variable,
                        "Тождество подтверждено точной рациональной арифметикой.");
                }

                if (degree == 0)
                {
                    var solution = BuildSolution("Проверим равенство", polynomial.C0.ToLatex() + "=0",
                        polynomial.C0.ToLatex() + "\\ne 0", "Ненулевое число не может быть равно нулю.");
                    solution.FinalAnswerLatex = @"\varnothing";
                    solution.FinalAnswerPlain = "нет решений";
                    return Success(PolynomialSolveStatus.NoRealRoots, @"\varnothing", solution, degree, variable,
                        "После приведения получено неверное числовое равенство.");
                }

                if (degree == 1)
                {
                    Rational root = -polynomial.C0 / polynomial.C1;
                    if (!polynomial.Evaluate(root).IsZero)
                        return Unsupported("Линейный корень не прошёл точную подстановочную проверку.");

                    string answer = variable + " = " + root.ToLatex();
                    var solution = new StructuredSolution
                    {
                        TemplateId = "exact-linear-equation",
                        MethodName = "Точное решение линейного уравнения",
                        FinalAnswerLatex = answer,
                        FinalAnswerPlain = variable + " = " + root
                    };
                    solution.AddStep("Приведём уравнение к стандартному виду",
                        "ax+b=0", polynomial.ToLatex(variable) + "=0",
                        "Раскрываем скобки и переносим слагаемые, сохраняя равносильность.");
                    solution.AddStep("Выразим неизвестную",
                        variable + "=-\\frac{b}{a}",
                        variable + "=-\\frac{" + polynomial.C0.ToLatex() + "}{" +
                        polynomial.C1.ToLatex() + "}=" + root.ToLatex(),
                        "Делим обе части на ненулевой коэффициент при переменной.");
                    solution.AddStep("Проверим корень",
                        "P(" + root.ToLatex() + ")=0", "0=0",
                        "Подстановка выполнена в исходный многочлен точной рациональной арифметикой.");

                    return Success(PolynomialSolveStatus.Solved, answer, solution, degree, variable,
                        "Линейное уравнение решено; корень подтверждён точной подстановкой.");
                }

                Rational a = polynomial.C2;
                Rational b = polynomial.C1;
                Rational c = polynomial.C0;
                Rational discriminant = b * b - new Rational(4, 1) * a * c;

                if (discriminant.Sign < 0)
                {
                    var solution = BuildQuadraticNoRoots(a, b, c, discriminant, variable);
                    return Success(PolynomialSolveStatus.NoRealRoots, @"\varnothing", solution, degree, variable,
                        "Дискриминант отрицателен, действительных корней нет.");
                }

                Rational sqrtD;
                bool rationalSquare = discriminant.TrySqrt(out sqrtD);
                string x1Latex;
                string x2Latex;
                string verificationText;

                if (rationalSquare)
                {
                    Rational x1 = (-b - sqrtD) / (new Rational(2, 1) * a);
                    Rational x2 = (-b + sqrtD) / (new Rational(2, 1) * a);
                    if (!polynomial.Evaluate(x1).IsZero || !polynomial.Evaluate(x2).IsZero)
                        return Unsupported("Кандидаты квадратного уравнения не прошли точную подстановочную проверку.");

                    x1Latex = x1.ToLatex();
                    x2Latex = x2.ToLatex();
                    verificationText = "Оба корня подставлены в исходный многочлен с точной рациональной арифметикой.";
                }
                else
                {
                    string radical = @"\sqrt{" + discriminant.ToLatex() + "}";
                    x1Latex = @"\frac{-(" + b.ToLatex() + ")-" + radical + "}{2\\cdot " + a.ToLatex() + "}";
                    x2Latex = @"\frac{-(" + b.ToLatex() + ")+" + radical + "}{2\\cdot " + a.ToLatex() + "}";
                    verificationText = "Полнота и корректность корней следуют из точной формулы квадратного уравнения при D≥0; округление не применяется.";
                }

                string roots = x1Latex == x2Latex
                    ? variable + " = " + x1Latex
                    : variable + "_1 = " + x1Latex + ",\\quad " + variable + "_2 = " + x2Latex;

                var quadraticSolution = new StructuredSolution
                {
                    TemplateId = "exact-quadratic-equation",
                    MethodName = "Решение квадратного уравнения через дискриминант",
                    FinalAnswerLatex = roots,
                    FinalAnswerPlain = roots
                };
                quadraticSolution.AddStep("Приведём к стандартному виду",
                    "ax^2+bx+c=0", polynomial.ToLatex(variable) + "=0",
                    "Раскрываем скобки и приводим подобные слагаемые точной арифметикой.");
                quadraticSolution.AddStep("Вычислим дискриминант",
                    "D=b^2-4ac",
                    "D=(" + b.ToLatex() + ")^2-4\\cdot " + a.ToLatex() + "\\cdot " + c.ToLatex() +
                    "=" + discriminant.ToLatex(),
                    "Подставляем точные коэффициенты a, b и c.");
                quadraticSolution.AddStep("Найдём корни",
                    variable + @"_{1,2}=\frac{-b\pm\sqrt D}{2a}",
                    variable + "_1=" + x1Latex + ";\\quad " + variable + "_2=" + x2Latex,
                    rationalSquare ? "Корни вычислены точно." : "Корни оставлены в точном радикальном виде без десятичных приближений.");
                quadraticSolution.AddStep("Обоснуем полноту ответа",
                    "D\\ge 0",
                    verificationText,
                    "Квадратное уравнение имеет не более двух корней; формула даёт все действительные корни.");

                return Success(PolynomialSolveStatus.Solved, roots, quadraticSolution, degree, variable,
                    rationalSquare
                        ? "Квадратное уравнение решено точной рациональной арифметикой."
                        : "Квадратное уравнение решено по формуле корней в точном радикальном виде.");
            }
            catch (NotSupportedException ex)
            {
                return Unsupported(ex.Message);
            }
            catch (Exception ex)
            {
                return new PolynomialSolveResult
                {
                    Status = PolynomialSolveStatus.Invalid,
                    Diagnostic = "Ошибка разбора математического условия: " + ex.Message
                };
            }
        }

        private static PolynomialSolveResult Success(PolynomialSolveStatus status, string answer,
            StructuredSolution solution, int degree, char variable, string diagnostic)
        {
            return new PolynomialSolveResult
            {
                Status = status,
                Answer = answer,
                Solution = solution.ToFormattedLatexString(),
                StructuredSolution = solution,
                PolynomialDegree = degree,
                Variable = variable.ToString(),
                Diagnostic = diagnostic
            };
        }

        private static string ExtractEquation(string question)
        {
            string text = question.Replace("−", "-").Replace("–", "-")
                                  .Replace("＝", "=").Replace("$", "")
                                  .Replace("²", "^2").Replace("³", "^3")
                                  .Replace("⁴", "^4").Replace("⁵", "^5")
                                  .Replace("⁶", "^6").Replace("⁷", "^7")
                                  .Replace("⁸", "^8").Replace("⁹", "^9")
                                  .Replace("⁰", "^0").Replace("¹", "^1")
                                  .Replace(@"\(", "").Replace(@"\)", "")
                                  .Replace(@"\[", "").Replace(@"\]", "");

            if (Regex.IsMatch(text, @"(?:<=|>=|!=|<>|<|>|≠|\\leq?\b|\\geq?\b|\\neq\b|\\ne\b)"))
                throw new NotSupportedException("Это неравенство или другое отношение; поддерживаются только уравнения.");

            if (text.IndexOf('=') != text.LastIndexOf('=') || text.IndexOf('=') < 0)
                throw new NotSupportedException("Условие должно содержать ровно одно равенство.");

            int eq = text.IndexOf('=');
            int start = eq - 1;
            while (start >= 0 && IsExpressionCharacter(text[start])) start--;
            int end = eq + 1;
            while (end < text.Length && IsExpressionCharacter(text[end])) end++;

            string left = text.Substring(start + 1, eq - start - 1).Trim();
            string right = text.Substring(eq + 1, end - eq - 1).Trim().TrimEnd('.', ',').Trim();
            if (left.Length == 0 || right.Length == 0)
                throw new NotSupportedException("Не удалось выделить обе части уравнения.");

            return left + "=" + right;
        }

        private static bool IsExpressionCharacter(char c)
        {
            return char.IsWhiteSpace(c) || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                   char.IsDigit(c) || "+-*/^().,{}\\×·÷⁰¹²³⁴⁵⁶⁷⁸⁹₀₁₂₃₄₅₆₇₈₉⁻⁺".IndexOf(c) >= 0;
        }

        private static string ExpandLatexFractions(string text)
        {
            var output = new StringBuilder();
            for (int i = 0; i < text.Length;)
            {
                string command = text.Substring(i).StartsWith(@"\dfrac", StringComparison.Ordinal) ? @"\dfrac" :
                                 text.Substring(i).StartsWith(@"\tfrac", StringComparison.Ordinal) ? @"\tfrac" :
                                 text.Substring(i).StartsWith(@"\frac", StringComparison.Ordinal) ? @"\frac" : null;

                if (command == null)
                {
                    output.Append(text[i++]);
                    continue;
                }

                i += command.Length;
                string numerator = ReadLatexArgument(text, ref i);
                string denominator = ReadLatexArgument(text, ref i);
                output.Append("(").Append(ExpandLatexFractions(numerator)).Append(")/(")
                      .Append(ExpandLatexFractions(denominator)).Append(")");
            }
            return output.ToString();
        }

        private static string ReadLatexArgument(string text, ref int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
            if (index >= text.Length)
                throw new NotSupportedException("В дроби отсутствует числитель или знаменатель.");

            if (text[index] == '{' || text[index] == '(')
            {
                char open = text[index++];
                char close = open == '{' ? '}' : ')';
                int depth = 1;
                int start = index;
                while (index < text.Length && depth > 0)
                {
                    if (text[index] == open) depth++;
                    else if (text[index] == close) depth--;
                    index++;
                }
                if (depth != 0)
                    throw new NotSupportedException("Не закрыта группа в дроби LaTeX.");
                return text.Substring(start, index - start - 1);
            }

            int tokenStart = index;
            if (text[index] == '\\')
            {
                index++;
                while (index < text.Length && char.IsLetter(text[index])) index++;
            }
            else
            {
                index++;
            }
            return text.Substring(tokenStart, index - tokenStart);
        }

        private static PolynomialSolveResult Unsupported(string message)
        {
            return new PolynomialSolveResult { Status = PolynomialSolveStatus.Unsupported, Diagnostic = message };
        }

        private static StructuredSolution BuildSolution(string title, string formula, string computation, string explanation)
        {
            var solution = new StructuredSolution
            {
                TemplateId = "exact-polynomial-equation",
                MethodName = "Точное алгебраическое решение"
            };
            solution.AddStep(title, formula, computation, explanation);
            return solution;
        }

        private static StructuredSolution BuildQuadraticNoRoots(Rational a, Rational b, Rational c, Rational d, char variable)
        {
            var solution = new StructuredSolution
            {
                TemplateId = "exact-quadratic-no-real-roots",
                MethodName = "Дискриминант",
                FinalAnswerLatex = @"\varnothing",
                FinalAnswerPlain = "нет действительных корней"
            };
            string standardForm = a.ToLatex() + variable + "^2";
            if (!b.IsZero) standardForm += (b.Sign > 0 ? "+" : "") + b.ToLatex() + variable;
            if (!c.IsZero) standardForm += (c.Sign > 0 ? "+" : "") + c.ToLatex();
            solution.AddStep("Приведём к стандартному виду", "ax^2+bx+c=0",
                standardForm + "=0");
            solution.AddStep("Вычислим дискриминант", "D=b^2-4ac", "D=" + d.ToLatex());
            solution.AddStep("Сделаем вывод", "D<0", @"\varnothing",
                "При отрицательном дискриминанте действительных корней нет.");
            return solution;
        }

        private sealed class Polynomial
        {
            public Rational C0, C1, C2;
            public int Degree
            {
                get { if (!C2.IsZero) return 2; if (!C1.IsZero) return 1; if (!C0.IsZero) return 0; return -1; }
            }

            public Polynomial(Rational c0, Rational c1, Rational c2) { C0 = c0; C1 = c1; C2 = c2; }
            public static Polynomial operator +(Polynomial x, Polynomial y) { return new Polynomial(x.C0 + y.C0, x.C1 + y.C1, x.C2 + y.C2); }
            public static Polynomial operator -(Polynomial x, Polynomial y) { return new Polynomial(x.C0 - y.C0, x.C1 - y.C1, x.C2 - y.C2); }

            public static Polynomial operator *(Polynomial x, Polynomial y)
            {
                Rational[] z = {
                    x.C0 * y.C0,
                    x.C0 * y.C1 + x.C1 * y.C0,
                    x.C0 * y.C2 + x.C1 * y.C1 + x.C2 * y.C0,
                    x.C1 * y.C2 + x.C2 * y.C1,
                    x.C2 * y.C2
                };
                if (!z[3].IsZero || !z[4].IsZero)
                    throw new NotSupportedException("Степень уравнения выше второй.");
                return new Polynomial(z[0], z[1], z[2]);
            }

            public Polynomial Divide(Rational divisor)
            {
                if (divisor.IsZero) throw new NotSupportedException("Деление на ноль.");
                return new Polynomial(C0 / divisor, C1 / divisor, C2 / divisor);
            }

            public Rational Evaluate(Rational x) { return C0 + C1 * x + C2 * x * x; }

            public string ToLatex(char variable)
            {
                var parts = new StringBuilder();
                if (!C2.IsZero) parts.Append(C2.ToLatex() + variable + "^2");
                if (!C1.IsZero)
                {
                    if (parts.Length > 0 && C1.Sign > 0) parts.Append("+");
                    parts.Append(C1.ToLatex() + variable);
                }
                if (!C0.IsZero || parts.Length == 0)
                {
                    if (parts.Length > 0 && C0.Sign > 0) parts.Append("+");
                    parts.Append(C0.ToLatex());
                }
                return parts.ToString();
            }
        }

        private sealed class Parser
        {
            private readonly string text;
            private readonly char variable;
            private int index;

            public Parser(string text, char variable) { this.text = text; this.variable = variable; }

            public Polynomial Parse()
            {
                Polynomial result = Expression();
                if (index != text.Length)
                    throw new NotSupportedException("Неподдерживаемый символ: " + text[index]);
                return result;
            }

            private Polynomial Expression()
            {
                Polynomial value = Term();
                while (index < text.Length && (text[index] == '+' || text[index] == '-'))
                {
                    char op = text[index++];
                    Polynomial next = Term();
                    value = op == '+' ? value + next : value - next;
                }
                return value;
            }

            private Polynomial Term()
            {
                Polynomial value = Unary();
                while (index < text.Length)
                {
                    if (text[index] == '*')
                    {
                        index++;
                        value = value * Unary();
                    }
                    else if (text[index] == '/')
                    {
                        index++;
                        Polynomial divisor = Unary();
                        if (divisor.Degree > 0)
                            throw new NotSupportedException("Деление на выражение с переменной не поддерживается.");
                        value = value.Divide(divisor.C0);
                    }
                    else if (char.IsDigit(text[index]) || text[index] == '(' || text[index] == variable)
                    {
                        value = value * Unary();
                    }
                    else
                    {
                        break;
                    }
                }
                return value;
            }

            private Polynomial Unary()
            {
                if (index < text.Length && text[index] == '+') { index++; return Unary(); }
                if (index < text.Length && text[index] == '-')
                {
                    index++;
                    return new Polynomial(new Rational(-1, 1), new Rational(0, 1), new Rational(0, 1)) * Unary();
                }
                return Power();
            }

            private Polynomial Power()
            {
                Polynomial value = Primary();
                if (index < text.Length && text[index] == '^')
                {
                    index++;
                    if (index >= text.Length || !char.IsDigit(text[index]))
                        throw new NotSupportedException("Степень должна быть целым числом 0, 1 или 2.");
                    int exponentStart = index;
                    while (index < text.Length && char.IsDigit(text[index])) index++;
                    int exponent;
                    if (!int.TryParse(text.Substring(exponentStart, index - exponentStart), out exponent) || exponent > 2)
                        throw new NotSupportedException("Поддерживается степень не выше второй.");
                    if (exponent == 0 && (value.Degree > 0 || value.C0.IsZero))
                        throw new NotSupportedException("Нулевая степень переменного выражения или нуля требует отдельной проверки ОДЗ.");
                    var result = new Polynomial(new Rational(1, 1), new Rational(0, 1), new Rational(0, 1));
                    for (int i = 0; i < exponent; i++) result = result * value;
                    return result;
                }
                return value;
            }

            private Polynomial Primary()
            {
                if (index >= text.Length)
                    throw new NotSupportedException("Неожиданный конец выражения.");

                if (text[index] == '(')
                {
                    index++;
                    Polynomial value = Expression();
                    if (index >= text.Length || text[index] != ')')
                        throw new NotSupportedException("Не закрыта скобка.");
                    index++;
                    return value;
                }

                if (text[index] == variable)
                {
                    index++;
                    return new Polynomial(new Rational(0, 1), new Rational(1, 1), new Rational(0, 1));
                }

                int start = index;
                while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.' || text[index] == ','))
                    index++;
                if (start == index)
                    throw new NotSupportedException("Ожидалось число, переменная или скобка.");

                return new Polynomial(Rational.Parse(text.Substring(start, index - start)),
                    new Rational(0, 1), new Rational(0, 1));
            }
        }

        private struct Rational
        {
            public readonly BigInteger Numerator;
            public readonly BigInteger Denominator;

            public Rational(BigInteger numerator, BigInteger denominator)
            {
                if (denominator.IsZero) throw new DivideByZeroException();
                if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
                BigInteger gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
                Numerator = numerator / gcd;
                Denominator = denominator / gcd;
            }

            public bool IsZero { get { return Numerator.IsZero; } }
            public int Sign { get { return Numerator.Sign; } }

            public static Rational operator -(Rational a) { return new Rational(-a.Numerator, a.Denominator); }
            public static Rational operator +(Rational a, Rational b) { return new Rational(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator); }
            public static Rational operator -(Rational a, Rational b) { return new Rational(a.Numerator * b.Denominator - b.Numerator * a.Denominator, a.Denominator * b.Denominator); }
            public static Rational operator *(Rational a, Rational b) { return new Rational(a.Numerator * b.Numerator, a.Denominator * b.Denominator); }
            public static Rational operator /(Rational a, Rational b) { return new Rational(a.Numerator * b.Denominator, a.Denominator * b.Numerator); }

            public static Rational Parse(string value)
            {
                value = value.Replace(',', '.');
                int point = value.IndexOf('.');
                if (point < 0)
                    return new Rational(BigInteger.Parse(value, CultureInfo.InvariantCulture), 1);

                int decimalPlaces = value.Length - point - 1;
                string digits = value.Remove(point, 1);
                if (digits.Length == 0) throw new FormatException("Некорректное десятичное число.");
                return new Rational(BigInteger.Parse(digits, CultureInfo.InvariantCulture), BigInteger.Pow(10, decimalPlaces));
            }

            public bool TrySqrt(out Rational root)
            {
                BigInteger numeratorRoot = IntegerSqrt(Numerator);
                BigInteger denominatorRoot = IntegerSqrt(Denominator);
                if (numeratorRoot * numeratorRoot == Numerator &&
                    denominatorRoot * denominatorRoot == Denominator)
                {
                    root = new Rational(numeratorRoot, denominatorRoot);
                    return true;
                }
                root = new Rational(0, 1);
                return false;
            }

            private static BigInteger IntegerSqrt(BigInteger value)
            {
                if (value.Sign < 0) throw new ArgumentOutOfRangeException("value");
                if (value < 2) return value;
                BigInteger x = value;
                BigInteger y = (x + 1) >> 1;
                while (y < x) { x = y; y = (x + value / x) >> 1; }
                return x;
            }

            public override string ToString()
            {
                return Denominator.IsOne ? Numerator.ToString() : Numerator.ToString() + "/" + Denominator.ToString();
            }

            public string ToLatex()
            {
                return Denominator.IsOne
                    ? Numerator.ToString()
                    : @"\frac{" + Numerator + "}{" + Denominator + "}";
            }
        }
    }
}