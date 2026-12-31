using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace TutorAiSystem.Services
{
    public class GeneratedMathModel
    {
        public string TopicId { get; set; }
        public string TopicName { get; set; }
        public string Difficulty { get; set; }
        public string TemplateId { get; set; } // Уникальный идентификатор структурного подтипа

        public string QuestionLatex { get; set; }
        public string SolutionLatex { get; set; }
        public string AnswerLatex { get; set; }

        // Дополнительное математическое представление для верификации.
        // Может содержать уравнение, неравенство, выражение или вспомогательную запись.
        // Не следует использовать это поле как источник итогового ответа.
        public string EquationPlain { get; set; }

        // Каноническое текстовое представление итогового ответа без требования к формату EquationPlain.
        public string AnswerPlain { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
    }

    public static class MathTemplateEngine
    {
        // Создаёт обычный Random для production-работы.
        // При обычном запуске сайта seed генерируется автоматически.
        private static Random CreateRandom()
        {
            return new Random(Guid.NewGuid().GetHashCode());
        }

        // Потокобезопасный Random для многопоточной среды ASP.NET / BackgroundWorkItem
        private static readonly ThreadLocal<Random> _threadRnd =
            new ThreadLocal<Random>(CreateRandom);

        private static Random _rnd => _threadRnd.Value;
        // Принудительно задаёт seed для тестирования.
        // В production вызывать этот метод не нужно.
        public static void SetRandomSeedForTests(int seed)
        {
            _threadRnd.Value = new Random(seed);

            // Начинаем ротацию подтипов заново,
            // чтобы одинаковый seed давал одинаковую последовательность.
            lock (_counterLock)
            {
                _subtypeCounters.Clear();
            }
        }

        // Механизм ротации подтипов для исключения одинаковых задач подряд
        private static readonly Dictionary<string, int> _subtypeCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _counterLock = new object();

        private static int GetNextSubtypeIndex(string key, int totalVariants)
        {
            if (totalVariants <= 1) return 0;
            lock (_counterLock)
            {
                if (!_subtypeCounters.TryGetValue(key, out int current))
                {
                    current = _rnd.Next(totalVariants);
                }
                int selected = current % totalVariants;
                _subtypeCounters[key] = (current + 1) % totalVariants;
                return selected;
            }
        }

        private static readonly Dictionary<string, Func<string, GeneratedMathModel>> _dispatchTable
            = new Dictionary<string, Func<string, GeneratedMathModel>>(StringComparer.OrdinalIgnoreCase);

        static MathTemplateEngine()
        {
            RegisterAll98Generators();
        }

        // Проверка: поддерживается ли тема детерминированным генератором
        public static bool SupportsTopic(string topicId)
        {
            if (string.IsNullOrWhiteSpace(topicId)) return false;
            return _dispatchTable.ContainsKey(topicId.Trim());
        }

        private static GeneratedMathModel CreateStructuredModel(
    string topicId,
    string topicName,
    string difficulty,
    string templateId,
    string questionLatex,
    string equationPlain,
    string expectedAnswer,
    Dictionary<string, object> parameters)
        {
            if (parameters == null)
                parameters = new Dictionary<string, object>();

            parameters["templateId"] = templateId;
            parameters["answer"] = expectedAnswer;

            var structuredSolution = SolutionEngine.BuildSolution(
                templateId,
                parameters,
                questionLatex,
                expectedAnswer,
                difficulty);

            if (structuredSolution == null)
            {
                throw new InvalidOperationException(
                    "Не удалось построить структурированное решение для шаблона: " +
                    templateId);
            }

            return new GeneratedMathModel
            {
                TopicId = topicId,
                TopicName = topicName,
                Difficulty = difficulty,
                TemplateId = templateId,
                QuestionLatex = questionLatex,
                SolutionLatex = structuredSolution.ToFormattedLatexString(),
                AnswerLatex = expectedAnswer,
                AnswerPlain = expectedAnswer,
                EquationPlain = equationPlain,
                StructuredSolution = structuredSolution
            };
        }

        // Диспетчер генерации через строгий реестр тем
        public static GeneratedMathModel Generate(string topicId, string difficulty = "Средний")
        {
            if (string.IsNullOrWhiteSpace(topicId))
                return null;

            string tid = topicId.Trim();
            GeneratedMathModel model = null;

            if (!_dispatchTable.TryGetValue(tid, out var generator))
            {
                throw new KeyNotFoundException($"[MathTemplateEngine] Тема с TopicId '{tid}' не зарегистрирована в детерминированном реестре!");
            }

            model = generator(difficulty);

            model.TopicId = tid;

            // СТРОГИЙ КОНТРАКТ: запрет суррогатных ID. Если генератор забыл указать подтип — это ошибка генератора.
            if (string.IsNullOrWhiteSpace(model.TemplateId))
            {
                throw new InvalidOperationException(
                    $"[MathTemplateEngine] Генератор темы '{tid}' вернул задачу без явного TemplateId!");
            }

            FinalizeModelContract(model);

            return model;
        }

        private static void FinalizeModelContract(GeneratedMathModel model)
        {
            if (model == null)
                return;

            // Ответ всегда имеет отдельное каноническое поле.
            model.AnswerPlain = string.IsNullOrWhiteSpace(model.AnswerLatex)
                ? null
                : model.AnswerLatex.Trim();

            // Если EquationPlain фактически дублирует ответ,
            // значит это не уравнение, а просто числовой/текстовый результат.
            // В таком случае не выдаём его за математическое уравнение.
            string equationComparable = NormalizeComparable(model.EquationPlain);
            string answerComparable = NormalizeComparable(model.AnswerLatex);

            if (!string.IsNullOrEmpty(equationComparable) &&
                !string.IsNullOrEmpty(answerComparable) &&
                string.Equals(equationComparable, answerComparable, StringComparison.OrdinalIgnoreCase))
            {
                model.EquationPlain = null;
            }
        }

        private static string NormalizeComparable(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return value
                .Replace("$", "")
                .Replace(" ", "")
                .Replace("\r", "")
                .Replace("\n", "")
                .Trim();
        }

        private static GeneratedMathModel BuildStructuredModel(
    string topicId,
    string topicName,
    string difficulty,
    string templateId,
    string questionLatex,
    string expectedAnswer,
    Dictionary<string, object> parameters)
        {
            var structuredSolution = SolutionEngine.BuildSolution(
                templateId,
                parameters,
                questionLatex,
                expectedAnswer,
                difficulty);

            if (structuredSolution == null)
            {
                throw new InvalidOperationException(
                    $"Не удалось построить StructuredSolution для шаблона '{templateId}'.");
            }

            if (string.IsNullOrWhiteSpace(structuredSolution.FinalAnswerLatex))
            {
                structuredSolution.FinalAnswerLatex = expectedAnswer;
            }

            if (string.IsNullOrWhiteSpace(structuredSolution.FinalAnswerPlain))
            {
                structuredSolution.FinalAnswerPlain = expectedAnswer;
            }

            return new GeneratedMathModel
            {
                TopicId = topicId,
                TopicName = topicName,
                Difficulty = difficulty,
                TemplateId = templateId,
                QuestionLatex = questionLatex,
                SolutionLatex = structuredSolution.ToFormattedLatexString(),
                AnswerLatex = structuredSolution.FinalAnswerLatex,
                AnswerPlain = structuredSolution.FinalAnswerPlain,
                EquationPlain = null,
                StructuredSolution = structuredSolution
            };
        }

        // 1. Квадратные уравнения и теорема Виета (Паттерны по уровням сложности)
        private static GeneratedMathModel GenerateQuadraticEquation(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int hardVariant = GetNextSubtypeIndex("alg-08-quad-hard", 2);

                return hardVariant == 0
                    ? GenerateVietaSumOfSquares()
                    : GenerateVietaFractionSum();
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int mediumVariant = GetNextSubtypeIndex("alg-08-quad-medium", 2);

                return mediumVariant == 0
                    ? GenerateNonMonicQuadratic()
                    : GenerateIncompleteQuadratic();
            }

            return GenerateBasicMonicQuadratic();
        }

        private static GeneratedMathModel GenerateBasicMonicQuadratic()
        {
            int x1 = _rnd.Next(-6, 7);
            int x2;
            do { x2 = _rnd.Next(-6, 7); } while (x2 == x1 || (x1 == 0 && x2 == 0));

            int b = -(x1 + x2);
            int c = x1 * x2;
            string eq = $"{FormatPoly(1, b, c)} = 0";

            var parameters = new Dictionary<string, object>
            {
                { "b", b },
                { "c", c },
                { "x1", x1 },
                { "x2", x2 }
            };

            var structuredSol = SolutionEngine.BuildSolution("quad-monic", parameters, $"Решите уравнение: ${eq}$", null, "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-quad-eq",
                TopicName = "Квадратные уравнения и теорема Виета",
                Difficulty = "Базовый",
                TemplateId = "quad-monic",
                QuestionLatex = $"Решите уравнение: ${eq}$",
                SolutionLatex = structuredSol.ToFormattedLatexString(),
                AnswerLatex = structuredSol.FinalAnswerLatex,
                AnswerPlain = structuredSol.FinalAnswerPlain,
                EquationPlain = eq,
                StructuredSolution = structuredSol
            };
        }

        private static GeneratedMathModel GenerateNonMonicQuadratic()
        {
            int a = new[] { 2, 3, 4, 5 }[_rnd.Next(4)];
            int x1 = _rnd.Next(-5, 6);
            int x2;
            do { x2 = _rnd.Next(-5, 6); } while (x2 == x1);

            int b = -a * (x1 + x2);
            int c = a * x1 * x2;
            string eq = $"{FormatPoly(a, b, c)} = 0";

            var parameters = new Dictionary<string, object>
            {
                { "a", a },
                { "b", b },
                { "c", c },
                { "x1", x1 },
                { "x2", x2 }
            };

            var structuredSol = SolutionEngine.BuildSolution("quad-non-monic", parameters, $"Решите уравнение: ${eq}$", null, "Средний");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-quad-eq",
                TopicName = "Квадратные уравнения и теорема Виета",
                Difficulty = "Средний",
                TemplateId = "quad-non-monic",
                QuestionLatex = $"Решите уравнение: ${eq}$",
                SolutionLatex = structuredSol.ToFormattedLatexString(),
                AnswerLatex = structuredSol.FinalAnswerLatex,
                AnswerPlain = structuredSol.FinalAnswerPlain,
                EquationPlain = eq,
                StructuredSolution = structuredSol
            };
        }

        private static GeneratedMathModel GenerateIncompleteQuadratic()
        {
            bool isTypeNoC = _rnd.Next(2) == 0;
            if (isTypeNoC)
            {
                int a = _rnd.Next(2, 6);
                int k = _rnd.Next(1, 7);
                int b = -a * k;
                string eq = $"{a}x^2 {(b < 0 ? $"- {Math.Abs(b)}" : $"+ {b}")}x = 0";

                var parameters = new Dictionary<string, object> { { "a", a }, { "b", b }, { "k", k } };
                var structuredSol = SolutionEngine.BuildSolution("quad-incomplete-b", parameters, $"Решите неполное квадратное уравнение: ${eq}$", null, "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-quad-eq",
                    TopicName = "Квадратные уравнения и теорема Виета",
                    Difficulty = "Средний",
                    TemplateId = "quad-incomplete-b",
                    QuestionLatex = $"Решите неполное квадратное уравнение: ${eq}$",
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = eq,
                    StructuredSolution = structuredSol
                };
            }
            else
            {
                int r = _rnd.Next(3, 12);
                int cVal = r * r;
                string eq = $"x^2 - {cVal} = 0";

                var parameters = new Dictionary<string, object> { { "r", r } };
                var structuredSol = SolutionEngine.BuildSolution("quad-incomplete-c", parameters, $"Решите неполное квадратное уравнение: ${eq}$", null, "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-quad-eq",
                    TopicName = "Квадратные уравнения и теорема Виета",
                    Difficulty = "Средний",
                    TemplateId = "quad-incomplete-c",
                    QuestionLatex = $"Решите неполное квадратное уравнение: ${eq}$",
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = eq,
                    StructuredSolution = structuredSol
                };
            }
        }

        private static GeneratedMathModel GenerateVietaSumOfSquares()
        {
            int p = _rnd.Next(4, 10);
            int q = _rnd.Next(1, p);
            string eq = $"x^2 - {p}x + {q} = 0";
            int resultVal = p * p - 2 * q;

            var parameters = new Dictionary<string, object>
            {
                { "p", p }, { "q", q }
            };

            var structuredSol = SolutionEngine.BuildSolution("vieta-sum-squares", parameters, $"Не находя корни уравнения ${eq}$, найдите значение выражения $x_1^2 + x_2^2$.", null, "Сложный");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-quad-eq",
                TopicName = "Квадратные уравнения и теорема Виета",
                Difficulty = "Сложный",
                TemplateId = "vieta-sum-squares",
                QuestionLatex = $"Не находя корни уравнения ${eq}$, найдите значение выражения $x_1^2 + x_2^2$.",
                SolutionLatex = structuredSol.ToFormattedLatexString(),
                AnswerLatex = structuredSol.FinalAnswerLatex,
                AnswerPlain = structuredSol.FinalAnswerPlain,
                EquationPlain = $"{eq}; x1^2 + x2^2 = {resultVal}",
                StructuredSolution = structuredSol
            };
        }

        private static GeneratedMathModel GenerateVietaFractionSum()
        {
            int k = _rnd.Next(2, 5);
            int q = _rnd.Next(2, 5);
            int p = k * q;
            string eq = $"x^2 - {p}x + {q} = 0";

            var parameters = new Dictionary<string, object> { { "p", p }, { "q", q } };
            var structuredSol = SolutionEngine.BuildSolution("vieta-fraction-sum", parameters, $"Пусть $x_1$ и $x_2$ — корни уравнения ${eq}$. Найдите значение выражения $\\frac{{1}}{{x_1}} + \\frac{{1}}{{x_2}}$.", null, "Сложный");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-quad-eq",
                TopicName = "Квадратные уравнения и теорема Виета",
                Difficulty = "Сложный",
                TemplateId = "vieta-fraction-sum",
                QuestionLatex = $"Пусть $x_1$ и $x_2$ — корни уравнения ${eq}$. Найдите значение выражения $\\frac{{1}}{{x_1}} + \\frac{{1}}{{x_2}}$.",
                SolutionLatex = structuredSol.ToFormattedLatexString(),
                AnswerLatex = structuredSol.FinalAnswerLatex,
                AnswerPlain = structuredSol.FinalAnswerPlain,
                EquationPlain = $"{eq}; 1/x1 + 1/x2 = {k}",
                StructuredSolution = structuredSol
            };
        }

        // 2. Дробно-рациональные уравнения (с ОДЗ)
        private static GeneratedMathModel GenerateFractionalEquation(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int b = _rnd.Next(2, 6);
                int a = _rnd.Next(2, 5);
                int c = _rnd.Next(1, 4);
                while (a == c) c = _rnd.Next(1, 4);

                // Гарантируем целый корень.
                // Для:
                // a/(x-b) + c/(x+b) = 0
                // имеем:
                // x = (c-a)b / (a+c)

                int denomSum = a + c;
                int factor = _rnd.Next(1, 4);

                // b кратно (a+c), поэтому корень получается целым
                b = denomSum * factor;

                int finalRoot = ((c - a) * b) / denomSum;

                string eq = $"\\frac{{{a}}}{{x - {b}}} + \\frac{{{c}}}{{x + {b}}} = 0";
                string sol = $"1) ОДЗ: $x \\neq \\pm {b}$;\\newline " +
                             $"2) Приведем к общему знаменателю: ${a}(x + {b}) + {c}(x - {b}) = 0$;\\newline " +
                             $"3) ${a + c}x + {(a - c) * b} = 0 \\implies x = {finalRoot}$.\\newline " +
                             $"Корень удовлетворяет ОДЗ.\\newline Ответ: ${finalRoot}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-fractional-eq",
                    TopicName = "Дробно-рациональные уравнения",
                    Difficulty = "Сложный",
                    TemplateId = "fractional-eq-two-fractions-sum",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = sol,
                    AnswerLatex = finalRoot.ToString(),
                    EquationPlain = eq
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int p = _rnd.Next(-5, 6);
                if (p == 0) p = 2;
                int validRoot = _rnd.Next(-6, 7);
                while (validRoot == p) validRoot = _rnd.Next(-6, 7);

                int S = validRoot + p;
                int P = validRoot * p;
                string num = FormatPoly(1, -S, P);
                string den = p > 0 ? $"x - {p}" : $"x + {Math.Abs(p)}";
                string eq = $"\\frac{{{num}}}{{{den}}} = 0";

                string sol = $"1) ОДЗ: ${den} \\neq 0 \\implies x \\neq {p}$;\\newline " +
                             $"2) Числитель равен нулю: ${num} = 0 \\implies x_1 = {p}, x_2 = {validRoot}$;\\newline " +
                             $"3) Корень $x = {p}$ посторонний по ОДЗ.\\newline Ответ: ${validRoot}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-fractional-eq",
                    TopicName = "Дробно-рациональные уравнения",
                    Difficulty = "Средний",
                    TemplateId = "fractional-eq-basic-odz",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = sol,
                    AnswerLatex = validRoot.ToString(),
                    EquationPlain = eq
                };
            }

            int kCoeff = _rnd.Next(6, 18);
            int bVal = new[] { 2, 3 }[_rnd.Next(2)];
            int aVal = _rnd.Next(1, 5);
            int xBase = (kCoeff / bVal) + aVal;
            kCoeff = bVal * (xBase - aVal);

            string eqBase = $"\\frac{{{kCoeff}}}{{x - {aVal}}} = {bVal}";

            return new GeneratedMathModel
            {
                TopicId = "alg-08-fractional-eq",
                TopicName = "Дробно-рациональные уравнения",
                Difficulty = "Базовый",
                TemplateId = "fractional-eq-single-fraction",
                QuestionLatex = $"Решите уравнение: ${eqBase}$",
                SolutionLatex = $"По свойству пропорции: ${bVal}(x - {aVal}) = {kCoeff} \\implies x - {aVal} = {kCoeff / bVal} \\implies x = {xBase}$.\\newline Ответ: ${xBase}$",
                AnswerLatex = xBase.ToString(),
                EquationPlain = eqBase
            };
        }

        // 3. Биквадратные уравнения
        private static GeneratedMathModel GenerateBiquadraticEquation(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r1 = _rnd.Next(1, 4);
                int r2 = _rnd.Next(r1 + 2, 6);

                int u1 = r1 * r1;
                int u2 = r2 * r2;
                int B = u1 + u2;
                int C = u1 * u2;

                string eq = $"x^4 - {B}x^2 + {C} = 0";
                string answer = $"-{r2}; -{r1}; {r1}; {r2}";
                string q = $"Решите биквадратное уравнение: ${eq}$";

                var p = new Dictionary<string, object>
                {
                    ["r1"] = r1,
                    ["r2"] = r2,
                    ["B"] = B,
                    ["C"] = C
                };

                var structured = SolutionEngine.BuildSolution(
                    "biquadratic-hard-vieta",
                    p, q, answer, "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-biquad-eq",
                    TopicName = "Дробно-рациональные и биквадратные уравнения",
                    Difficulty = "Сложный",
                    TemplateId = "biquadratic-hard-vieta",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = eq,
                    StructuredSolution = structured
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int r1 = _rnd.Next(1, 4);
                int r2 = _rnd.Next(r1 + 1, 5);

                int u1 = r1 * r1;
                int u2 = r2 * r2;
                int B = u1 + u2;
                int C = u1 * u2;

                string eq = $"x^4 - {B}x^2 + {C} = 0";
                string answer = $"-{r2}; -{r1}; {r1}; {r2}";
                string q = $"Решите биквадратное уравнение: ${eq}$";

                var p = new Dictionary<string, object>
                {
                    ["r1"] = r1,
                    ["r2"] = r2,
                    ["B"] = B,
                    ["C"] = C
                };

                var structured = SolutionEngine.BuildSolution(
                    "biquadratic-standard",
                    p, q, answer, "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-biquad-eq",
                    TopicName = "Дробно-рациональные и биквадратные уравнения",
                    Difficulty = "Средний",
                    TemplateId = "biquadratic-standard",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = eq,
                    StructuredSolution = structured
                };
            }

            int r = _rnd.Next(2, 6);
            int r4 = r * r * r * r;

            string eqBase = $"x^4 - {r4} = 0";
            string answerBase = $"-{r}; {r}";
            string qBase = $"Решите уравнение: ${eqBase}$";

            var basicParameters = new Dictionary<string, object>
            {
                ["r"] = r,
                ["r4"] = r4
            };

            var basicStructured = SolutionEngine.BuildSolution(
                "biquadratic-basic",
                basicParameters,
                qBase,
                answerBase,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-biquad-eq",
                TopicName = "Дробно-рациональные и биквадратные уравнения",
                Difficulty = "Базовый",
                TemplateId = "biquadratic-basic",
                QuestionLatex = qBase,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = answerBase,
                EquationPlain = eqBase,
                StructuredSolution = basicStructured
            };
        }

        // 4. Иррациональные уравнения
        private static GeneratedMathModel GenerateIrrationalEquation(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { b = 1, c = 5, valid = 4 },
            new { b = 2, c = 4, valid = 5 },
            new { b = 2, c = 10, valid = 6 },
            new { b = 3, c = 9, valid = 7 },
            new { b = 3, c = 17, valid = 8 },
            new { b = 4, c = 16, valid = 9 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-irrational-eq-hard", variants.Length)];

                string eq = $"\\sqrt{{x + {v.c}}} = x - {v.b}";
                string question = $"Решите уравнение: ${eq}$";

                var parameters = new Dictionary<string, object>
        {
            { "b", v.b },
            { "c", v.c },
            { "equation", eq }
        };

                return CreateStructuredModel(
                    "alg-11-irrational-eq",
                    "Иррациональные уравнения",
                    "Сложный",
                    "irrational-eq-root-equals-linear",
                    question,
                    eq,
                    v.valid.ToString(),
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x0 = _rnd.Next(2, 9);
                int k = new[] { 2, 3, 4 }[_rnd.Next(3)];
                int c = _rnd.Next(3, 8);
                int b = c * c - k * x0;

                string inner = b >= 0
                    ? $"{k}x + {b}"
                    : $"{k}x - {Math.Abs(b)}";

                string eq = $"\\sqrt{{{inner}}} = {c}";
                string question = $"Решите уравнение: ${eq}$";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "b", b },
            { "c", c },
            { "x0", x0 },
            { "inner", inner },
            { "equation", eq }
        };

                return CreateStructuredModel(
                    "alg-11-irrational-eq",
                    "Иррациональные уравнения",
                    "Средний",
                    "irrational-eq-linear-inner",
                    question,
                    eq,
                    x0.ToString(),
                    parameters);
            }

            int cBase = _rnd.Next(3, 10);
            int answer = cBase * cBase;
            string baseEq = $"\\sqrt{{x}} = {cBase}";
            string baseQuestion = $"Решите уравнение: ${baseEq}$";

            var baseParameters = new Dictionary<string, object>
    {
        { "c", cBase },
        { "equation", baseEq }
    };

            return CreateStructuredModel(
                "alg-11-irrational-eq",
                "Иррациональные уравнения",
                "Базовый",
                "irrational-eq-simple-square",
                baseQuestion,
                baseEq,
                answer.ToString(),
                baseParameters);
        }

        // 5. Квадратные неравенства (метод интервалов)
        private static GeneratedMathModel GenerateQuadraticInequality(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-09-quadratic-ineq";
            const string topicName = "Квадратные неравенства";

            // СЛОЖНЫЙ УРОВЕНЬ:
            // отрицательный старший коэффициент.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x1 = _rnd.Next(-5, 1);
                int x2 = _rnd.Next(x1 + 2, 6);

                int b = x1 + x2;
                int c = -(x1 * x2);

                string bPart = b > 0
                    ? $"+ {b}x"
                    : b < 0
                        ? $"- {Math.Abs(b)}x"
                        : "";

                string cPart = c > 0
                    ? $"+ {c}"
                    : c < 0
                        ? $"- {Math.Abs(c)}"
                        : "";

                string expression = $"-x^2 {bPart} {cPart} > 0";
                string answer = $"({x1}; {x2})";

                string question =
                    $"Решите неравенство: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "expression", expression },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "quad-ineq-negative-leading-coeff",
                    question,
                    answer,
                    parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ:
            // квадратный трёхчлен с положительным старшим коэффициентом.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x1 = _rnd.Next(-5, 4);
                int x2 = _rnd.Next(x1 + 1, x1 + 6);

                int b = -(x1 + x2);
                int c = x1 * x2;

                string poly = FormatPoly(1, b, c);
                string expression = $"{poly} \\le 0";
                string answer = $"[{x1}; {x2}]";

                string question =
                    $"Решите неравенство: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "expression", expression },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "quad-ineq-interval",
                    question,
                    answer,
                    parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ:
            // неполное квадратное неравенство.
            int aVal = _rnd.Next(3, 10);

            string expressionBasic = $"x^2 - {aVal * aVal} < 0";
            string answerBasic = $"(-{aVal}; {aVal})";

            string questionBasic =
                $"Решите неравенство: ${expressionBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "aVal", aVal },
        { "expression", expressionBasic },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "quad-ineq-incomplete-strict",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // 6. Показательные уравнения
        private static GeneratedMathModel GenerateExponentialEquation(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-exponential-eq";
            const string topicName = "Показательные уравнения";

            // СЛОЖНЫЙ УРОВЕНЬ: квадратная замена t = 2^x.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { r1 = 0, r2 = 1 },
            new { r1 = 0, r2 = 2 },
            new { r1 = 1, r2 = 2 },
            new { r1 = 1, r2 = 3 },
            new { r1 = 2, r2 = 3 },
            new { r1 = 0, r2 = 3 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-exponential-eq-hard", variants.Length)];

                int t1 = (int)Math.Pow(2, v.r1);
                int t2 = (int)Math.Pow(2, v.r2);
                int S = t1 + t2;
                int P = t1 * t2;

                string equation = $"4^x - {S}\\cdot 2^x + {P} = 0";
                string answer = $"{v.r1}; {v.r2}";

                string question =
                    $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "r1", v.r1 },
            { "r2", v.r2 },
            { "t1", t1 },
            { "t2", t2 },
            { "S", S },
            { "P", P },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "exp-eq-quadratic-substitution",
                    question, answer, parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: вынесение общего множителя.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x0 = _rnd.Next(1, 4);
                int R = 8 * (int)Math.Pow(3, x0);
                int quotient = R / 8;

                string equation = $"3^{{x+2}} - 3^x = {R}";
                string answer = x0.ToString();

                string question =
                    $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x0", x0 },
            { "R", R },
            { "quotient", quotient },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "exp-eq-factor-out",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: равенство степеней с одинаковым основанием.
            int baseA = new[] { 2, 3, 5 }[_rnd.Next(3)];

            int m = baseA == 2
                ? _rnd.Next(2, 6)
                : baseA == 3
                    ? _rnd.Next(2, 5)
                    : _rnd.Next(2, 4);

            int xTarget = _rnd.Next(1, 6);
            int kCoeff = _rnd.Next(1, 3);
            int bConst = m - kCoeff * xTarget;
            int Rval = (int)Math.Pow(baseA, m);

            string pwr;

            if (kCoeff == 1)
            {
                pwr = bConst == 0
                    ? "x"
                    : bConst > 0
                        ? $"x + {bConst}"
                        : $"x - {Math.Abs(bConst)}";
            }
            else
            {
                pwr = bConst == 0
                    ? $"{kCoeff}x"
                    : bConst > 0
                        ? $"{kCoeff}x + {bConst}"
                        : $"{kCoeff}x - {Math.Abs(bConst)}";
            }

            string equationBasic = $"{baseA}^{{{pwr}}} = {Rval}";
            string answerBasic = xTarget.ToString();

            string questionBasic =
                $"Решите уравнение: ${equationBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "baseA", baseA },
        { "m", m },
        { "xTarget", xTarget },
        { "kCoeff", kCoeff },
        { "bConst", bConst },
        { "pwr", pwr },
        { "Rval", Rval },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "exp-eq-same-base",
                questionBasic, answerBasic, basicParameters);
        }

        // 7. Логарифмические уравнения
        private static GeneratedMathModel GenerateLogarithmicEquation(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-log-eq";
            const string topicName = "Логарифмические уравнения";

            // СЛОЖНЫЙ УРОВЕНЬ: квадратное уравнение относительно логарифма.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { Base = 2, R1 = 0, R2 = 2 },
            new { Base = 2, R1 = 1, R2 = 3 },
            new { Base = 3, R1 = 1, R2 = 2 },
            new { Base = 3, R1 = 0, R2 = 2 },
            new { Base = 4, R1 = 1, R2 = 2 },
            new { Base = 5, R1 = 0, R2 = 1 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-log-eq-hard", variants.Length)];

                int x1 = (int)Math.Pow(v.Base, v.R1);
                int x2 = (int)Math.Pow(v.Base, v.R2);
                int sum = v.R1 + v.R2;
                int product = v.R1 * v.R2;

                string equation =
                    $"\\log_{{{v.Base}}}^2 x-{sum}\\log_{{{v.Base}}}x+{product}=0";

                string answer = $"{x1}; {x2}";
                string question = $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "Base", v.Base },
            { "R1", v.R1 },
            { "R2", v.R2 },
            { "x1", x1 },
            { "x2", x2 },
            { "sum", sum },
            { "product", product },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "log-eq-quadratic-substitution",
                    question, answer, parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: сумма логарифмов с ОДЗ.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { Base = 2, Shift = 2, Power = 3, Answer = 4 },
            new { Base = 3, Shift = 8, Power = 2, Answer = 9 },
            new { Base = 4, Shift = 3, Power = 1, Answer = 4 },
            new { Base = 5, Shift = 24, Power = 2, Answer = 25 },
            new { Base = 2, Shift = 6, Power = 4, Answer = 8 },
            new { Base = 3, Shift = 24, Power = 4, Answer = 27 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-log-eq-medium", variants.Length)];

                int product = (int)Math.Pow(v.Base, v.Power);
                int root2 = v.Shift - v.Answer;

                string equation =
                    $"\\log_{{{v.Base}}}x+\\log_{{{v.Base}}}(x-{v.Shift})={v.Power}";

                string answer = v.Answer.ToString();
                string question = $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "Base", v.Base },
            { "Shift", v.Shift },
            { "Power", v.Power },
            { "product", product },
            { "Answer", v.Answer },
            { "root2", root2 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "log-eq-sum-with-odz",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: определение логарифма.
            int baseDirect = 3;
            int mVal = 2;
            int bVal = _rnd.Next(2, 6);
            int power = (int)Math.Pow(baseDirect, mVal);
            int xAns = power + bVal;

            string equationBasic =
                $"\\log_{{{baseDirect}}}(x-{bVal})={mVal}";

            string answerBasic = xAns.ToString();
            string questionBasic =
                $"Решите уравнение: ${equationBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "baseDirect", baseDirect },
        { "mVal", mVal },
        { "bVal", bVal },
        { "xAns", xAns },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "log-eq-definition",
                questionBasic, answerBasic, basicParameters);
        }

        // 8. Уравнения с модулем
        private static GeneratedMathModel GenerateAbsoluteValueEquation(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ============================================================
            // СЛОЖНЫЙ
            // Уравнение вида |ax+b| = |cx+d|.
            // ============================================================
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                string eq = "|2x - 3| = |x + 4|";
                string ans = "-1/3; 7";

                string sol =
                    "Рассмотрим два случая:\\newline " +
                    "1) $2x-3=x+4 \\implies x=7$;\\newline " +
                    "2) $2x-3=-(x+4) \\implies 3x=-1 \\implies x=-\\frac{1}{3}$.\\newline " +
                    "Ответ: $-\\frac{1}{3};\\ 7$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-abs-eq",
                    TopicName = "Уравнения с модулем",
                    Difficulty = "Сложный",
                    TemplateId = "abs-eq-equal-moduli",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = sol,
                    AnswerLatex = ans,
                    EquationPlain = eq
                };
            }

            // ============================================================
            // СРЕДНИЙ
            // Линейное выражение под модулем.
            // ============================================================
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int xCenter = _rnd.Next(-4, 5);
                int k = _rnd.Next(1, 4);
                int step = _rnd.Next(2, 6);
                int c = k * step;

                int b = -k * xCenter;

                string inner =
                    (b == 0)
                        ? $"{k}x"
                        : (b > 0 ? $"{k}x + {b}" : $"{k}x - {Math.Abs(b)}");

                if (k == 1)
                {
                    inner = (b == 0)
                        ? "x"
                        : (b > 0 ? $"x + {b}" : $"x - {Math.Abs(b)}");
                }

                string eq = $"|{inner}| = {c}";

                int x1 = xCenter - step;
                int x2 = xCenter + step;

                string ans = $"{x1}; {x2}";

                string sol =
                    $"Решим уравнение ${eq}$.\\newline " +
                    "Рассмотрим два случая:\\newline " +
                    $"1) ${inner}={c} \\implies x={x2}$;\\newline " +
                    $"2) ${inner}=-{c} \\implies x={x1}$.\\newline " +
                    $"Ответ: ${ans}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-abs-eq",
                    TopicName = "Уравнения с модулем",
                    Difficulty = "Средний",
                    TemplateId = "abs-eq-linear",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = sol,
                    AnswerLatex = ans,
                    EquationPlain = eq
                };
            }

            // ============================================================
            // БАЗОВЫЙ
            // Простейшее |x| = a.
            // ============================================================
            {
                int a = _rnd.Next(2, 10);

                string eq = $"|x| = {a}";
                string ans = $"-{a}; {a}";

                string sol =
                    $"По определению модуля: $x={a}$ или $x=-{a}$.\\newline " +
                    $"Ответ: $-{a};\\ {a}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-abs-eq",
                    TopicName = "Уравнения с модулем",
                    Difficulty = "Базовый",
                    TemplateId = "abs-eq-basic",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = sol,
                    AnswerLatex = ans,
                    EquationPlain = eq
                };
            }
        }

        // 9. Системы линейных уравнений
        private static GeneratedMathModel GenerateLinearSystem(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x = 2;
                int y = 3;

                int a1 = 2;
                int b1 = 3;
                int a2 = 3;
                int b2 = -2;

                int c1 = a1 * x + b1 * y;
                int c2 = a2 * x + b2 * y;

                string answer = $"({x}; {y})";

                string q =
                    $"Решите систему уравнений: " +
                    $"$\\begin{{cases}} {a1}x+{b1}y={c1} \\\\ {a2}x-{Math.Abs(b2)}y={c2} \\end{{cases}}$";

                var solution = SolutionEngine.BuildSolution(
                    "linear-system-multiplied-addition",
                    new Dictionary<string, object>
                    {
                        ["a1"] = a1,
                        ["b1"] = b1,
                        ["c1"] = c1,
                        ["a2"] = a2,
                        ["b2"] = b2,
                        ["c2"] = c2,
                        ["x"] = x,
                        ["y"] = y
                    },
                    q,
                    answer,
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-systems",
                    TopicName = "Системы двух линейных уравнений",
                    Difficulty = "Сложный",
                    TemplateId = "linear-system-multiplied-addition",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x = 2;
                int y = 3;
                int k = 4;

                int c1 = x + k * y;
                int c2 = 2 * x - y;

                string answer = $"({x}; {y})";

                string q =
                    $"Решите систему методом подстановки: " +
                    $"$\\begin{{cases}} x+{k}y={c1} \\\\ 2x-y={c2} \\end{{cases}}$";

                var solution = SolutionEngine.BuildSolution(
                    "linear-system-substitution",
                    new Dictionary<string, object>
                    {
                        ["k"] = k,
                        ["c1"] = c1,
                        ["c2"] = c2,
                        ["x"] = x,
                        ["y"] = y
                    },
                    q,
                    answer,
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-systems",
                    TopicName = "Системы двух линейных уравнений",
                    Difficulty = "Средний",
                    TemplateId = "linear-system-substitution",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            int xBase = 7;
            int yBase = 3;
            int sum = xBase + yBase;
            int diffBase = xBase - yBase;

            string answerBase = $"({xBase}; {yBase})";

            string qBase =
                $"Решите систему: " +
                $"$\\begin{{cases}} x+y={sum} \\\\ x-y={diffBase} \\end{{cases}}$";

            var solutionBase = SolutionEngine.BuildSolution(
                "linear-system-simple-sum-diff",
                new Dictionary<string, object>
                {
                    ["sum"] = sum,
                    ["diff"] = diffBase,
                    ["x"] = xBase,
                    ["y"] = yBase
                },
                qBase,
                answerBase,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-07-linear-systems",
                TopicName = "Системы двух линейных уравнений",
                Difficulty = "Базовый",
                TemplateId = "linear-system-simple-sum-diff",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = answerBase,
                EquationPlain = answerBase,
                StructuredSolution = solutionBase
            };
        }

        // 10. Сокращение рациональных дробей
        private static GeneratedMathModel GenerateRationalFractionTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r1 = _rnd.Next(2, 6);
                int r2 = _rnd.Next(r1 + 1, 8);
                int sum = r1 + r2;
                int product = r1 * r2;

                string polynomial = $"x^2 - {sum}x + {product}";
                string answer = $"x - {r2}";
                string question =
                    $"Сократите рациональную дробь: " +
                    $"$\\frac{{{polynomial}}}{{x-{r1}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "r1", r1 },
            { "r2", r2 }
        };

                return CreateStructuredModel(
                    "alg-08-rational-fractions",
                    "Рациональные дроби и тождественные преобразования",
                    "Сложный",
                    "rational-fraction-quadratic-reduction",
                    question,
                    "Сокращение рациональной дроби",
                    answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = _rnd.Next(2, 8);
                int coeff = _rnd.Next(2, 6);
                int kSquared = k * k;

                string answer = $"\\frac{{{coeff}}}{{x+{k}}}";
                string question =
                    $"Сократите дробь: " +
                    $"$\\frac{{{coeff}x-{coeff * k}}}{{x^2-{kSquared}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "coeff", coeff }
        };

                return CreateStructuredModel(
                    "alg-08-rational-fractions",
                    "Рациональные дроби и тождественные преобразования",
                    "Средний",
                    "rational-fraction-diff-squares",
                    question,
                    "Сокращение рациональной дроби",
                    answer,
                    parameters);
            }

            int aNum = _rnd.Next(2, 6);
            int bNum = _rnd.Next(1, 5);
            int numeratorCoeff = aNum + bNum;

            string baseQuestion =
                $"Выполните сложение дробей: " +
                $"$\\frac{{{aNum}x}}{{x-3}}+\\frac{{{bNum}x}}{{x-3}}$.";

            string baseAnswer = $"\\frac{{{numeratorCoeff}x}}{{x-3}}";

            var baseParameters = new Dictionary<string, object>
    {
        { "aNum", aNum },
        { "bNum", bNum }
    };

            return CreateStructuredModel(
                "alg-08-rational-fractions",
                "Рациональные дроби и тождественные преобразования",
                "Базовый",
                "rational-fraction-same-denom-add",
                baseQuestion,
                "Сложение дробей с одинаковыми знаменателями",
                baseAnswer,
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 11. АРИФМЕТИЧЕСКАЯ ПРОГРЕССИЯ
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateArithmeticProgression(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            int subType;

            if (diff.Contains("сложн") || diff.Contains("hard"))
                subType = 2;
            else if (diff.Contains("средн") || diff.Contains("medium"))
                subType = 1;
            else
                subType = 0;

            if (subType == 0 || difficulty == "Базовый")
            {
                int a1 = _rnd.Next(-15, 25);
                int d = new[] { -5, -4, -3, -2, 2, 3, 4, 5, 6 }[_rnd.Next(9)];
                int n1 = _rnd.Next(2, 5);
                int n2 = _rnd.Next(n1 + 2, n1 + 6);

                int a_n1 = a1 + (n1 - 1) * d;
                int a_n2 = a1 + (n2 - 1) * d;
                int targetN = n2 + _rnd.Next(3, 7);
                int targetVal = a1 + (targetN - 1) * d;

                string q = $"В арифметической прогрессии $(a_n)$ известно, что $a_{{{n1}}} = {a_n1}$ и $a_{{{n2}}} = {a_n2}$. Найдите $a_{{{targetN}}}$.";

                string sol = $"Дана арифметическая прогрессия $(a_n)$.\\newline " +
                             $"1) Выразим члены прогрессии через формулу $n$-го члена $a_n = a_1 + (n - 1)d$:\\newline " +
                             $"$a_{{{n2}}} - a_{{{n1}}} = ({n2} - {n1})d \\implies {a_n2} - ({a_n1}) = {n2 - n1}d$.\\newline " +
                             $"${a_n2 - a_n1} = {n2 - n1}d \\implies d = {d}$.\\newline " +
                             $"2) Найдем первый член $a_1$:\\newline " +
                             $"$a_1 = a_{{{n1}}} - ({n1} - 1)d = {a_n1} - {n1 - 1} \\cdot ({d}) = {a1}$.\\newline " +
                             $"3) Вычислим искомый член $a_{{{targetN}}}$:\\newline " +
                             $"$a_{{{targetN}}} = a_1 + ({targetN} - 1)d = {a1} + {targetN - 1} \\cdot ({d}) = {targetVal}$.\\newline " +
                             $"Ответ: ${targetVal}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-arith-prog",
                    TopicName = "Арифметическая прогрессия",
                    Difficulty = difficulty,
                    TemplateId = "arith-prog-find-term",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = targetVal.ToString(),
                    EquationPlain = $"a_{targetN} = {targetVal}"
                };
            }

            if (subType == 1)
            {
                int a1 = _rnd.Next(-10, 15);
                int d = new[] { -4, -3, -2, 2, 3, 4, 5 }[_rnd.Next(7)];
                int n = _rnd.Next(8, 16);

                int an = a1 + (n - 1) * d;
                int Sn = ((a1 + an) * n) / 2;

                string q = $"Найдите сумму первых ${n}$ членов арифметической прогрессии $(a_n)$, если $a_1 = {a1}$ и разность $d = {d}$.";

                string sol = $"Найдем сумму первых ${n}$ членов прогрессии $(a_n)$.\\newline " +
                             $"1) Формула суммы: $S_n = \\frac{{2a_1 + d(n - 1)}}{{2}} \\cdot n$.\\newline " +
                             $"2) Подставим числовые значения:\\newline " +
                             $"$S_{{{n}}} = \\frac{{2 \\cdot ({a1}) + ({d}) \\cdot ({n} - 1)}}{{2}} \\cdot {n} = " +
                             $"\\frac{{{2 * a1} + ({d * (n - 1)})}}{{2}} \\cdot {n} = " +
                             $"\\frac{{{2 * a1 + d * (n - 1)}}}{{2}} \\cdot {n} = {Sn}$.\\newline " +
                             $"Ответ: ${Sn}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-arith-prog",
                    TopicName = "Арифметическая прогрессия",
                    Difficulty = difficulty,
                    TemplateId = "arith-prog-sum-first-n",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = Sn.ToString(),
                    EquationPlain = $"S_{n} = {Sn}"
                };
            }

            {
                int d = -_rnd.Next(3, 7);
                int count = _rnd.Next(6, 13);
                int lastPositive = _rnd.Next(1, Math.Abs(d));
                int a1 = lastPositive - (count - 1) * d;

                int an = a1 + (count - 1) * d;
                int sumPos = ((a1 + an) * count) / 2;

                string q = $"Найдите сумму всех положительных членов арифметической прогрессии: ${a1}, {a1 + d}, {a1 + 2 * d}, \\dots$";

                string sol = $"Дана убывающая арифметическая прогрессия с первым членом $a_1 = {a1}$ и разностью $d = {d}$.\\newline " +
                             $"1) Определим число положительных членов ($a_n > 0$):\\newline " +
                             $"$a_n = a_1 + (n - 1)d > 0 \\implies {a1} + (n - 1)({d}) > 0$.\\newline " +
                             $"${a1} {d}n - ({d}) > 0 \\implies {Math.Abs(d)}n < {a1 - d} \\implies n < {((double)(a1 - d) / Math.Abs(d)):0.##}$.\\newline " +
                             $"Следовательно, количество положительных членов: $n = {count}$.\\newline " +
                             $"2) Последний положительный член: $a_{{{count}}} = {a1} + {count - 1} \\cdot ({d}) = {an}$.\\newline " +
                             $"3) Сумма положительных членов:\\newline " +
                             $"$S_{{{count}}} = \\frac{{a_1 + a_{{{count}}}}}{{2}} \\cdot {count} = \\frac{{{a1} + {an}}}{{2}} \\cdot {count} = {sumPos}$.\\newline " +
                             $"Ответ: ${sumPos}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-arith-prog",
                    TopicName = "Арифметическая прогрессия",
                    Difficulty = "Сложный",
                    TemplateId = "arith-prog-sum-positive",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = sumPos.ToString(),
                    EquationPlain = $"S_{count} = {sumPos}"
                };
            }
        }

        // ----------------------------------------------------------------------
        // 12. ГЕОМЕТРИЧЕСКАЯ ПРОГРЕССИЯ
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateGeometricProgression(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            int subType;

            if (diff.Contains("сложн") || diff.Contains("hard"))
                subType = 0;
            else if (diff.Contains("средн") || diff.Contains("medium"))
                subType = 2;
            else
                subType = 1;

            if (subType == 0 || difficulty == "Сложный")
            {
                var configs = new[]
                {
                    new { qText = @"\frac{1}{2}", qDen = 2, qNum = 1, mult = 1 },
                    new { qText = @"\frac{1}{3}", qDen = 3, qNum = 1, mult = 2 },
                    new { qText = @"\frac{2}{3}", qDen = 3, qNum = 2, mult = 1 },
                    new { qText = @"\frac{1}{4}", qDen = 4, qNum = 1, mult = 3 },
                    new { qText = @"-\frac{1}{2}", qDen = 2, qNum = -1, mult = 3 }
                };

                var cfg = configs[
                    GetNextSubtypeIndex("alg-09-geom-prog-hard", configs.Length)
                ];
                int k = _rnd.Next(2, 8);
                int b1 = cfg.mult * k * (cfg.qDen - cfg.qNum == 3 ? 3 : 2);

                int sum = (b1 * cfg.qDen) / (cfg.qDen - cfg.qNum);

                string q = $"Найдите сумму бесконечно убывающей геометрической прогрессии $(b_n)$, если $b_1 = {b1}$, а знаменатель $q = {cfg.qText}$.";

                string sol = $"Найдем сумму бесконечно убывающей геометрической прогрессии ($|q| < 1$).\\newline " +
                             $"1) Формула суммы: $S = \\frac{{b_1}}{{1 - q}}$.\\newline " +
                             $"2) Подставим значения:\\newline " +
                             $"$S = \\frac{{{b1}}}{{1 - ({cfg.qText})}} = \\frac{{{b1}}}{{\\frac{{{cfg.qDen - cfg.qNum}}}{{{cfg.qDen}}}}} = " +
                             $"\\frac{{{b1} \\cdot {cfg.qDen}}}{{{cfg.qDen - cfg.qNum}}} = {sum}$.\\newline " +
                             $"Ответ: ${sum}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-geom-prog",
                    TopicName = "Геометрическая прогрессия",
                    Difficulty = difficulty,
                    TemplateId = "geom-prog-infinite-sum",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = sum.ToString(),
                    EquationPlain = $"S = {sum}"
                };
            }

            if (subType == 1)
            {
                int b1 = _rnd.Next(2, 6);
                int qVal = new[] { 2, 3 }[_rnd.Next(2)];
                int n = (qVal == 2) ? _rnd.Next(4, 7) : _rnd.Next(3, 5);

                int qPowN = (int)Math.Pow(qVal, n);
                int Sn = (b1 * (qPowN - 1)) / (qVal - 1);

                string q = $"Найдите сумму первых ${n}$ членов геометрической прогрессии $(b_n)$, если $b_1 = {b1}$ и знаменатель $q = {qVal}$.";

                string sol = $"Найдем сумму первых ${n}$ членов геометрической прогрессии $(b_n)$.\\newline " +
                             $"1) Формула суммы: $S_n = \\frac{{b_1(q^n - 1)}}{{q - 1}}$.\\newline " +
                             $"2) Вычислим $q^{{{n}}} = {qVal}^{{{n}}} = {qPowN}$.\\newline " +
                             $"3) $S_{{{n}}} = \\frac{{{b1} \\cdot ({qPowN} - 1)}}{{{qVal} - 1}} = " +
                             $"\\frac{{{b1} \\cdot {qPowN - 1}}}{{{qVal - 1}}} = {Sn}$.\\newline " +
                             $"Ответ: ${Sn}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-geom-prog",
                    TopicName = "Геометрическая прогрессия",
                    Difficulty = difficulty,
                    TemplateId = "geom-prog-sum-first-n",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = Sn.ToString(),
                    EquationPlain = $"S_{n} = {Sn}"
                };
            }

            {
                // Два корректных варианта с целым решением.
                int x0 = new[] { 3, 7 }[_rnd.Next(2)];
                int lastConst = (x0 == 3) ? 13 : 11;

                // При x = 3:
                // 4, 8, 16 -> q = 2
                //
                // При x = 7:
                // 8, 12, 18 -> q = 3/2
                string t1 = "x + 1";
                string t2 = "x + 5";
                string t3 = $"x + {lastConst}";

                int numerator = lastConst - 25;
                int denominator = 9 - lastConst;

                string q = $"При каком значении $x$ числа ${t1}$, ${t2}$ и ${t3}$ образуют геометрическую прогрессию?";

                string sol =
                    "Для трёх последовательных членов геометрической прогрессии выполняется условие:\\newline " +
                    $"$({t2})^2 = ({t1})({t3})$.\\newline " +
                    $"$(x+5)^2=(x+1)(x+{lastConst})$.\\newline " +
                    $"$x^2+10x+25=x^2+{lastConst + 1}x+{lastConst}$.\\newline " +
                    $"{10 - (lastConst + 1)}x={lastConst - 25}.\\newline " +
                    $"x=\\frac{{{numerator}}}{{{denominator}}}={x0}$.\\newline " +
                    $"Проверка: при $x={x0}$ получаем числа " +
                    $"{x0 + 1}, {x0 + 5}, {x0 + lastConst}, которые образуют геометрическую прогрессию.\\newline " +
                    $"Ответ: ${x0}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-geom-prog",
                    TopicName = "Геометрическая прогрессия",
                    Difficulty = "Средний",
                    TemplateId = "geom-prog-characteristic",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = x0.ToString(),
                    EquationPlain = $"x = {x0}"
                };
            }
        }

        // --- Вспомогательные методы форматирования многочленов ---
        private static string FormatPoly(int a, int b, int c)
        {
            var sb = new StringBuilder();
            if (a == 1) sb.Append("x^2");
            else if (a == -1) sb.Append("-x^2");
            else sb.Append($"{a}x^2");

            if (b > 0) sb.Append($" + {(b == 1 ? "" : b.ToString())}x");
            else if (b < 0) sb.Append($" - {(b == -1 ? "" : Math.Abs(b).ToString())}x");

            if (c > 0) sb.Append($" + {c}");
            else if (c < 0) sb.Append($" - {Math.Abs(c)}");

            return sb.ToString();
        }

        private static string FormatLinear(int a, string varA, int b, string varB)
        {
            var sb = new StringBuilder();
            if (a == 1) sb.Append(varA);
            else if (a == -1) sb.Append("-" + varA);
            else sb.Append($"{a}{varA}");

            if (b > 0) sb.Append($" + {(b == 1 ? "" : b.ToString())}{varB}");
            else if (b < 0) sb.Append($" - {(b == -1 ? "" : Math.Abs(b).ToString())}{varB}");

            return sb.ToString();
        }

        // ----------------------------------------------------------------------
        // 13. ЛИНЕЙНЫЕ УРАВНЕНИЯ (alg-07-linear-eq)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLinearEquation(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x0 = _rnd.Next(-7, 8);
                int M = _rnd.Next(1, 6);
                int N = _rnd.Next(1, 5);
                while (M == N) N = _rnd.Next(1, 5);

                int b1 = 2 * M - x0;
                int b2 = 3 * N - x0;
                int C = M - N;

                string t1 = $"x {(b1 >= 0 ? $"+ {b1}" : $"- {Math.Abs(b1)}")}";
                string t2 = $"x {(b2 >= 0 ? $"+ {b2}" : $"- {Math.Abs(b2)}")}";
                string constantTerm = C >= 0 ? $"+ {C}" : $"- {Math.Abs(C)}";
                string eq = $"\\frac{{{t1}}}{{2}} = \\frac{{{t2}}}{{3}} {constantTerm}";

                var parameters = new Dictionary<string, object>
                {
                    { "eq", eq },
                    { "root", x0.ToString() }
                };

                var structuredSol = SolutionEngine.BuildSolution("linear-eq-standard", parameters, $"Решите уравнение: ${eq}$", x0.ToString(), "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-eq",
                    TopicName = "Линейные уравнения с одной переменной",
                    Difficulty = "Сложный",
                    TemplateId = "linear-eq-fraction-clearing",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = eq,
                    StructuredSolution = structuredSol
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x0 = _rnd.Next(-8, 9);
                int a = _rnd.Next(2, 6);
                int c = a + _rnd.Next(1, 4);
                int b = _rnd.Next(-5, 6);
                int d = _rnd.Next(-5, 6);
                int e = a * (x0 + b) - c * (x0 + d);

                string eq = $"{a}(x {(b >= 0 ? $"+ {b}" : $"- {Math.Abs(b)}")}) = {c}(x {(d >= 0 ? $"+ {d}" : $"- {Math.Abs(d)}")}) {(e >= 0 ? $"+ {e}" : $"- {Math.Abs(e)}")}";

                var parameters = new Dictionary<string, object>
                {
                    { "eq", eq },
                    { "root", x0.ToString() }
                };

                var structuredSol = SolutionEngine.BuildSolution("linear-eq-standard", parameters, $"Решите уравнение: ${eq}$", x0.ToString(), "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-eq",
                    TopicName = "Линейные уравнения с одной переменной",
                    Difficulty = "Средний",
                    TemplateId = "linear-eq-brackets-both-sides",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = eq,
                    StructuredSolution = structuredSol
                };
            }

            {
                int x0 = _rnd.Next(-9, 10);
                int a = _rnd.Next(2, 8);
                int b = _rnd.Next(-15, 16);
                int c = a * x0 + b;

                string eq = $"{a}x {(b >= 0 ? $"+ {b}" : $"- {Math.Abs(b)}")} = {c}";

                var parameters = new Dictionary<string, object>
                {
                    { "eq", eq },
                    { "root", x0.ToString() }
                };

                var structuredSol = SolutionEngine.BuildSolution("linear-eq-standard", parameters, $"Решите уравнение: ${eq}$", x0.ToString(), "Базовый");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-eq",
                    TopicName = "Линейные уравнения с одной переменной",
                    Difficulty = "Базовый",
                    TemplateId = "linear-eq-single-step",
                    QuestionLatex = $"Решите уравнение: ${eq}$",
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = eq,
                    StructuredSolution = structuredSol
                };
            }
        }

        // ----------------------------------------------------------------------
        // 14. ФОРМУЛЫ СОКРАЩЕННОГО УМНОЖЕНИЯ (alg-07-mult-formulas)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateShortMultiplicationFormulas(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = 87;
                int b = 73;
                long answer = (long)a * a - (long)b * b;

                string q =
                    $"Вычислите наиболее рациональным способом: ${a}^2-{b}^2$.";

                var solution = SolutionEngine.BuildSolution(
                    "mult-formula-diff-squares",
                    new Dictionary<string, object>
                    {
                        ["a"] = a,
                        ["b"] = b,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-mult-formulas",
                    TopicName = "Формулы сокращенного умножения",
                    Difficulty = "Сложный",
                    TemplateId = "mult-formula-diff-squares",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer.ToString(),
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = 4;
                int b = 3;
                int coeffX = 2 * b;
                int constant = -(a * a + b * b);
                string answer = $"{coeffX}x - {Math.Abs(constant)}";

                string q =
                    $"Упростите выражение: $(x-{a})(x+{a})-(x-{b})^2$.";

                var solution = SolutionEngine.BuildSolution(
                    "mult-formula-simplify-mix",
                    new Dictionary<string, object>
                    {
                        ["a"] = a,
                        ["b"] = b,
                        ["coeffX"] = coeffX,
                        ["constant"] = constant,
                        ["answer"] = answer
                    },
                    q,
                    answer,
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-mult-formulas",
                    TopicName = "Формулы сокращенного умножения",
                    Difficulty = "Средний",
                    TemplateId = "mult-formula-simplify-mix",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            int baseA = 3;
            int baseB = 2;
            int middle = 2 * baseA * baseB;
            int constantBase = baseB * baseB;
            string baseAnswer = $"{baseA * baseA}x^2 - {middle}x + {constantBase}";

            string qBase =
                $"Раскройте скобки: $({baseA}x-{baseB})^2$.";

            var solutionBase = SolutionEngine.BuildSolution(
                "mult-formula-square-binomial",
                new Dictionary<string, object>
                {
                    ["a"] = baseA,
                    ["b"] = baseB,
                    ["sign"] = -1,
                    ["answer"] = baseAnswer
                },
                qBase,
                baseAnswer,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-07-mult-formulas",
                TopicName = "Формулы сокращенного умножения",
                Difficulty = "Базовый",
                TemplateId = "mult-formula-square-binomial",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = baseAnswer,
                EquationPlain = baseAnswer,
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 15. СВОЙСТВА СТЕПЕНЕЙ (alg-07-powers / alg-08-integer-powers)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePowersOperation(string difficulty)
        {
            int baseNum = new[] { 2, 3, 5 }[_rnd.Next(3)];
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int p1 = _rnd.Next(5, 10);
                int p2 = _rnd.Next(2, 5);
                int p3 = _rnd.Next(3, 6);

                int targetPower = p1 + 2 * p2 - 3 * p3;

                while (targetPower < 0 || targetPower > 5)
                {
                    p3 = _rnd.Next(3, 6);
                    targetPower = p1 + 2 * p2 - 3 * p3;
                }

                long answer = (long)Math.Pow(2, targetPower);

                string q =
                    $"Вычислите значение числового выражения: " +
                    $"$\\frac{{2^{{{p1}}} \\cdot 4^{{{p2}}}}}{{8^{{{p3}}}}}$.";

                var parameters = new Dictionary<string, object>
                {
                    ["p1"] = p1,
                    ["p2"] = p2,
                    ["p3"] = p3,
                    ["targetPower"] = targetPower,
                    ["answer"] = answer
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "powers-mixed-base-reduction",
                        parameters,
                        q,
                        answer.ToString(),
                        "Сложный"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-powers",
                    TopicName = "Степень с натуральным показателем",
                    Difficulty = "Сложный",
                    TemplateId = "powers-mixed-base-reduction",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer.ToString(),
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structured
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(2, 5);
                int b = _rnd.Next(3, 6);
                int c = _rnd.Next(2, 6);
                int totalTop = a * b + c;
                int d = totalTop - _rnd.Next(1, 4);
                int resPower = totalTop - d;

                string answer = resPower == 1
                    ? "x"
                    : $"x^{{{resPower}}}";

                string q =
                    $"Упростите выражение: " +
                    $"$\\frac{{(x^{{{a}}})^{{{b}}} \\cdot x^{{{c}}}}}{{x^{{{d}}}}}$.";

                var parameters = new Dictionary<string, object>
                {
                    ["a"] = a,
                    ["b"] = b,
                    ["c"] = c,
                    ["d"] = d,
                    ["resPower"] = resPower
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "powers-symbolic-simplify",
                        parameters,
                        q,
                        answer,
                        "Средний"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-powers",
                    TopicName = "Свойства степеней",
                    Difficulty = "Средний",
                    TemplateId = "powers-symbolic-simplify",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = structured
                };
            }

            int p1Base = _rnd.Next(2, 5);
            int p2Base = _rnd.Next(2, 4);
            int targetPowerBase = _rnd.Next(1, 4);
            int p3Base = p1Base + p2Base - targetPowerBase;

            long answerBase =
                (long)Math.Pow(baseNum, targetPowerBase);

            string questionBase =
                $"Найдите значение выражения: " +
                $"$\\frac{{{baseNum}^{{{p1Base}}} \\cdot {baseNum}^{{{p2Base}}}}}" +
                $"{{{baseNum}^{{{p3Base}}}}}$.";

            var basicParameters = new Dictionary<string, object>
            {
                ["baseNum"] = baseNum,
                ["p1"] = p1Base,
                ["p2"] = p2Base,
                ["p3"] = p3Base,
                ["targetPower"] = targetPowerBase,
                ["answer"] = answerBase
            };

            StructuredSolution basicStructured =
                SolutionEngine.BuildSolution(
                    "powers-same-base-division",
                    basicParameters,
                    questionBase,
                    answerBase.ToString(),
                    "Базовый"
                );

            return new GeneratedMathModel
            {
                TopicId = "alg-07-powers",
                TopicName = "Свойства степеней",
                Difficulty = "Базовый",
                TemplateId = "powers-same-base-division",
                QuestionLatex = questionBase,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = answerBase.ToString(),
                EquationPlain = answerBase.ToString(),
                StructuredSolution = basicStructured
            };
        }

        // ----------------------------------------------------------------------
        // 16. АРИФМЕТИЧЕСКИЙ КВАДРАТНЫЙ КОРЕНЬ (alg-08-square-roots)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSquareRootsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int rad = new[] { 2, 3, 5, 7 }[_rnd.Next(4)];
                int denDiff = rad - 1;
                int mult = _rnd.Next(1, 4);
                int numerator = denDiff * mult;

                string denText = $"\\sqrt{{{rad}}} - 1";

                string q =
                    $"Освободитесь от иррациональности в знаменателе дроби: " +
                    $"$\\frac{{{numerator}}}{{{denText}}}$.";

                string ans = mult == 1
                    ? $"\\sqrt{{{rad}}} + 1"
                    : $"{mult}(\\sqrt{{{rad}}} + 1)";

                var parameters = new Dictionary<string, object>
                {
                    ["rad"] = rad,
                    ["denDiff"] = denDiff,
                    ["mult"] = mult,
                    ["numerator"] = numerator
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "roots-denominator-rationalization",
                        parameters,
                        q,
                        ans,
                        "Сложный"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-square-roots",
                    TopicName = "Арифметический квадратный корень",
                    Difficulty = "Сложный",
                    TemplateId = "roots-denominator-rationalization",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = ans,
                    EquationPlain = ans,
                    StructuredSolution = structured
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int baseRad = new[] { 2, 3, 5 }[_rnd.Next(3)];
                int k1 = _rnd.Next(2, 5);
                int k2 = _rnd.Next(2, 5);

                int num1 = k1 * k1 * baseRad;
                int num2 = k2 * k2 * baseRad;
                int sumCoeff = k1 + k2;

                string ans = $"{sumCoeff}\\sqrt{{{baseRad}}}";

                string q =
                    $"Упростите выражение: " +
                    $"$\\sqrt{{{num1}}} + \\sqrt{{{num2}}}$.";

                var parameters = new Dictionary<string, object>
                {
                    ["baseRad"] = baseRad,
                    ["k1"] = k1,
                    ["k2"] = k2
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "roots-like-radicals-add",
                        parameters,
                        q,
                        ans,
                        "Средний"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-square-roots",
                    TopicName = "Арифметический квадратный корень",
                    Difficulty = "Средний",
                    TemplateId = "roots-like-radicals-add",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = ans,
                    EquationPlain = ans,
                    StructuredSolution = structured
                };
            }

            // БАЗОВЫЙ
            int a = _rnd.Next(2, 8);
            int b = _rnd.Next(2, 8);
            int answer = a * b;

            string question =
                $"Вычислите точное значение: " +
                $"$\\sqrt{{{a * a}}} \\cdot \\sqrt{{{b * b}}}$.";

            string answerLatex = answer.ToString();

            var basicParameters = new Dictionary<string, object>
            {
                ["a"] = a,
                ["b"] = b
            };

            StructuredSolution basicStructured =
                SolutionEngine.BuildSolution(
                    "roots-multiplication-direct",
                    basicParameters,
                    question,
                    answerLatex,
                    "Базовый"
                );

            return new GeneratedMathModel
            {
                TopicId = "alg-08-square-roots",
                TopicName = "Арифметический квадратный корень",
                Difficulty = "Базовый",
                TemplateId = "roots-multiplication-direct",
                QuestionLatex = question,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = answerLatex,
                EquationPlain = answerLatex,
                StructuredSolution = basicStructured
            };
        }

        // ----------------------------------------------------------------------
        // 17. ЛИНЕЙНЫЕ НЕРАВЕНСТВА И СИСТЕМЫ (alg-08-inequalities)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLinearInequality(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = new[] { 2, 3, 4, 5 }[
                    GetNextSubtypeIndex("alg-08-lin-ineq-hard", 4)
                ];

                int left = _rnd.Next(-3, 3);
                int width = _rnd.Next(2, 6);
                int right = left + width;

                int shift = -a * left;
                int upper = a * (right - left);

                string middle = shift >= 0
                    ? $"{a}x + {shift}"
                    : $"{a}x - {Math.Abs(shift)}";

                string q =
                    $"Решите двойное неравенство: " +
                    $"$0 < {middle} < {upper}$.";

                string answer = $"({left};{right})";

                var parameters = new Dictionary<string, object>
                {
                    ["left"] = left,
                    ["right"] = right
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "lin-ineq-double",
                        parameters,
                        q,
                        answer,
                        "Сложный"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-inequalities",
                    TopicName = "Числовые неравенства и системы неравенств",
                    Difficulty = "Сложный",
                    TemplateId = "lin-ineq-double",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = structured
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int lower = _rnd.Next(2, 7);
                int upper = lower + _rnd.Next(2, 6);

                int a1 = _rnd.Next(2, 6);
                int a2 = _rnd.Next(2, 6);

                string first =
                    $"{a1}(x - {lower - 1}) \\ge {a1}";

                string second =
                    $"{a2}x < {a2 * upper}";

                string answer = $"[{lower};{upper})";

                string q =
                    "Решите систему неравенств: " +
                    $"$\\begin{{cases}}{first}\\\\{second}\\end{{cases}}$";

                var parameters = new Dictionary<string, object>
                {
                    ["lower"] = lower,
                    ["upper"] = upper,
                    ["a1"] = a1,
                    ["a2"] = a2
                };

                StructuredSolution structured =
                    SolutionEngine.BuildSolution(
                        "lin-ineq-system",
                        parameters,
                        q,
                        answer,
                        "Средний"
                    );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-inequalities",
                    TopicName = "Числовые неравенства и системы неравенств",
                    Difficulty = "Средний",
                    TemplateId = "lin-ineq-system",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = structured
                };
            }

            int aBase = _rnd.Next(2, 7);
            int bBase = _rnd.Next(1, 9);
            int rhsBase = aBase * bBase;

            string qBase =
                $"-{aBase}x \\le {rhsBase}";

            string answerBase =
                $"[-{bBase};+\\infty)";

            string questionBase =
                $"Решите неравенство: ${qBase}$";

            var basicParameters = new Dictionary<string, object>
            {
                ["aBase"] = aBase,
                ["bBase"] = bBase
            };

            StructuredSolution basicStructured =
                SolutionEngine.BuildSolution(
                    "lin-ineq-sign-flip",
                    basicParameters,
                    questionBase,
                    answerBase,
                    "Базовый"
                );

            return new GeneratedMathModel
            {
                TopicId = "alg-08-inequalities",
                TopicName = "Числовые неравенства и системы неравенств",
                Difficulty = "Базовый",
                TemplateId = "lin-ineq-sign-flip",
                QuestionLatex = questionBase,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = answerBase,
                EquationPlain = answerBase,
                StructuredSolution = basicStructured
            };
        }

        // ----------------------------------------------------------------------
        // 18. ВЫЧИСЛЕНИЕ ЛОГАРИФМОВ (alg-11-log-calc)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLogCalculation(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-log-calc";
            const string topicName = "Логарифмы: свойства и вычисления";

            // СЛОЖНЫЙ УРОВЕНЬ: основное тождество и логарифм степени.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int baseA = new[] { 2, 3, 5, 7 }[_rnd.Next(4)];
                int bVal = _rnd.Next(3, 12);
                int baseC = 3;
                int pwr = _rnd.Next(2, 5);
                int cArg = (int)Math.Pow(baseC, pwr);
                int ans = bVal + pwr;

                string expression =
                    $"{baseA}^{{\\log_{{{baseA}}}{bVal}}}" +
                    $" + \\log_{{{baseC}}}{cArg}";

                string answer = ans.ToString();
                string question = $"Вычислите значение выражения: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "baseA", baseA },
            { "bVal", bVal },
            { "baseC", baseC },
            { "pwr", pwr },
            { "cArg", cArg },
            { "ans", ans },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "log-calc-main-identity",
                    question, answer, parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: разность логарифмов.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int baseA = new[] { 2, 3, 5 }[_rnd.Next(3)];
                int targetExp = _rnd.Next(2, 5);
                int targetQuotient = (int)Math.Pow(baseA, targetExp);
                int mult = _rnd.Next(2, 7);
                int arg1 = targetQuotient * mult;
                int arg2 = mult;

                string expression =
                    $"\\log_{{{baseA}}}{arg1}-\\log_{{{baseA}}}{arg2}";

                string answer = targetExp.ToString();
                string question = $"Вычислите значение: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "baseA", baseA },
            { "targetExp", targetExp },
            { "targetQuotient", targetQuotient },
            { "mult", mult },
            { "arg1", arg1 },
            { "arg2", arg2 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "log-calc-difference-rule",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: определение логарифма.
            int baseDirect = new[] { 2, 3, 5 }[_rnd.Next(3)];
            int pDirect = _rnd.Next(2, 5);
            int argDirect = (int)Math.Pow(baseDirect, pDirect);

            string answerBasic = pDirect.ToString();
            string questionBasic =
                $"Вычислите значение логарифма: " +
                $"$\\log_{{{baseDirect}}}{argDirect}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "baseDirect", baseDirect },
        { "pDirect", pDirect },
        { "argDirect", argDirect },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "log-calc-direct-definition",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 19. ТЕОРЕМА ПИФАГОРА (geom-08-pythagoras)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePythagorasTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var hardVariants = new[]
                {
            new { A = 6, B = 8, C = 10, Answer = "\\frac{24}{5}" },
            new { A = 8, B = 15, C = 17, Answer = "\\frac{120}{17}" },
            new { A = 7, B = 24, C = 25, Answer = "\\frac{168}{25}" },
            new { A = 9, B = 40, C = 41, Answer = "\\frac{360}{41}" },
            new { A = 12, B = 35, C = 37, Answer = "\\frac{420}{37}" },
            new { A = 20, B = 21, C = 29, Answer = "\\frac{420}{29}" }
        };

                var hardV = hardVariants[
                    GetNextSubtypeIndex("geom-08-pythagoras-hard", hardVariants.Length)];

                string hardQuestion =
                    $"В прямоугольном треугольнике катеты равны " +
                    $"${hardV.A}$ см и ${hardV.B}$ см. " +
                    "Найдите высоту, опущенную на гипотенузу.";

                var hardParameters = new Dictionary<string, object>
        {
            { "a", hardV.A },
            { "b", hardV.B },
            { "c", hardV.C }
        };

                return CreateStructuredModel(
                    "geom-08-pythagoras",
                    "Теорема Пифагора",
                    "Сложный",
                    "pythagoras-altitude-to-hypotenuse",
                    hardQuestion,
                    "h = a*b/c",
                    hardV.Answer,
                    hardParameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var mediumTriples = new[]
                {
            Tuple.Create(5, 12, 13),
            Tuple.Create(8, 15, 17),
            Tuple.Create(7, 24, 25)
        };

                var mediumTriple = mediumTriples[
                    GetNextSubtypeIndex("geom-08-pyth-leg", mediumTriples.Length)];

                string mediumQuestion =
                    $"В прямоугольном треугольнике гипотенуза равна " +
                    $"${mediumTriple.Item3}$ см, а один катет равен " +
                    $"${mediumTriple.Item1}$ см. Найдите второй катет.";

                var mediumParameters = new Dictionary<string, object>
        {
            { "givenLeg", mediumTriple.Item1 },
            { "leg", mediumTriple.Item2 },
            { "hyp", mediumTriple.Item3 }
        };

                return CreateStructuredModel(
                    "geom-08-pythagoras",
                    "Теорема Пифагора",
                    "Средний",
                    "pythagoras-find-leg",
                    mediumQuestion,
                    "b = sqrt(c^2 - a^2)",
                    mediumTriple.Item2.ToString(),
                    mediumParameters);
            }

            var baseTriples = new[]
            {
        Tuple.Create(3, 4, 5),
        Tuple.Create(5, 12, 13),
        Tuple.Create(8, 15, 17),
        Tuple.Create(7, 24, 25),
        Tuple.Create(9, 40, 41),
        Tuple.Create(12, 16, 20)
    };

            var baseTriple = baseTriples[
                GetNextSubtypeIndex("geom-08-pythagoras-base", baseTriples.Length)];

            string baseQuestion =
                $"В прямоугольном треугольнике катеты равны " +
                $"${baseTriple.Item1}$ см и ${baseTriple.Item2}$ см. " +
                "Найдите длину гипотенузы.";

            var baseParameters = new Dictionary<string, object>
    {
        { "a", baseTriple.Item1 },
        { "b", baseTriple.Item2 },
        { "c", baseTriple.Item3 }
    };

            return CreateStructuredModel(
                "geom-08-pythagoras",
                "Теорема Пифагора",
                "Базовый",
                "pythagoras-find-hypotenuse",
                baseQuestion,
                "c = sqrt(a^2 + b^2)",
                baseTriple.Item3.ToString(),
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 20. НОД И НОК ЧИСЕЛ (math-05-primes-gcd-lcm)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateGcdLcmTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-primes-gcd-lcm";
            const string topicName = "Простые и составные числа, НОД и НОК";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int t1 = new[] { 6, 8, 12 }[_rnd.Next(3)];
                int t2 = new[] { 9, 10, 15 }[_rnd.Next(3)];
                int gcd = Gcd(t1, t2);
                int lcm = (t1 * t2) / gcd;

                string answer = lcm.ToString();
                string question =
                    $"Автобус первого маршрута отправляется с конечной остановки " +
                    $"каждые ${t1}$ мин, а второго — каждые ${t2}$ мин. " +
                    "В 8:00 они отправились одновременно. " +
                    "Через сколько минут они в следующий раз снова отправятся вместе?";

                var parameters = new Dictionary<string, object>
        {
            { "t1", t1 },
            { "t2", t2 },
            { "gcd", gcd },
            { "lcm", lcm },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "lcm-periodic-schedule",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int g = _rnd.Next(4, 9);
                int u = new[] { 2, 3, 5 }[_rnd.Next(3)];
                int v = new[] { 7, 11 }[_rnd.Next(2)];
                int aNum = g * u;
                int bNum = g * v;
                int lcmVal = g * u * v;

                string answer = lcmVal.ToString();
                string question =
                    $"Найдите наименьшее общее кратное (НОК) чисел ${aNum}$ и ${bNum}$.";

                var parameters = new Dictionary<string, object>
        {
            { "g", g },
            { "u", u },
            { "v", v },
            { "aNum", aNum },
            { "bNum", bNum },
            { "lcmVal", lcmVal },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "lcm-two-composite-numbers",
                    question, answer, parameters);
            }

            int gcdBase = _rnd.Next(6, 16);
            int m1 = new[] { 2, 3, 5 }[_rnd.Next(3)];
            int m2 = new[] { 7, 11 }[_rnd.Next(2)];
            int n1 = gcdBase * m1;
            int n2 = gcdBase * m2;

            string answerBasic = gcdBase.ToString();
            string questionBasic =
                $"Найдите наибольший общий делитель (НОД) чисел ${n1}$ и ${n2}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "gcdBase", gcdBase },
        { "m1", m1 },
        { "m2", m2 },
        { "n1", n1 },
        { "n2", n2 },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "gcd-two-numbers",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 21. ЗАДАЧИ НА ПРОЦЕНТЫ (math-06-percents-tasks)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePercentTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-percents-tasks";
            const string topicName = "Основные задачи на проценты (3 ключевых типа)";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int initPrice = _rnd.Next(4, 12) * 50;
                int p1 = 20;
                int p2 = 10;
                int afterP1 = initPrice + initPrice * p1 / 100;
                int finalPrice = afterP1 - afterP1 * p2 / 100;

                string answer = finalPrice.ToString();
                string question =
                    $"Товар стоил ${initPrice}$ рублей. Сначала цену повысили " +
                    $"на ${p1}\\%$, а затем снизили на ${p2}\\%$. " +
                    "Сколько рублей стал стоить товар?";

                var parameters = new Dictionary<string, object>
        {
            { "initPrice", initPrice },
            { "p1", p1 },
            { "p2", p2 },
            { "afterP1", afterP1 },
            { "finalPrice", finalPrice },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "pct-task-successive-price-change",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int totalWorkers = _rnd.Next(4, 15) * 20;
                int pct = new[] { 35, 40, 45, 60 }[_rnd.Next(4)];
                int partCount = totalWorkers * pct / 100;
                string answer = totalWorkers.ToString();

                string question =
                    $"В цехе ${partCount}$ рабочих имеют высший разряд, " +
                    $"что составляет ${pct}\\%$ всех рабочих цеха. " +
                    "Сколько всего рабочих трудится в цехе?";

                var parameters = new Dictionary<string, object>
        {
            { "totalWorkers", totalWorkers },
            { "pct", pct },
            { "partCount", partCount },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "pct-task-find-total-by-story-part",
                    question, answer, parameters);
            }

            int totalItems = _rnd.Next(2, 8) * 100;
            int pVal = new[] { 10, 15, 20, 25, 30 }[_rnd.Next(5)];
            int ansVal = totalItems * pVal / 100;
            string answerBasic = ansVal.ToString();

            string questionBasic =
                $"В парке высадили ${totalItems}$ деревьев, из них ${pVal}\\%$ " +
                "составляют клёны. Сколько клёнов высадили в парке?";

            var basicParameters = new Dictionary<string, object>
    {
        { "totalItems", totalItems },
        { "pVal", pVal },
        { "part", ansVal },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "pct-task-direct-percentage-find",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 22. ПРОИЗВОДНАЯ ФУНКЦИИ (alg-10-diff-rules)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDerivativeTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-diff-rules";
            const string topicName = "Правила дифференцирования и таблица производных";

            // СЛОЖНЫЙ: производная после раскрытия произведения.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { a = 2, b = 3, x0 = 1 },
            new { a = 3, b = 2, x0 = 2 },
            new { a = 1, b = 5, x0 = 3 },
            new { a = 4, b = 1, x0 = 1 },
            new { a = 2, b = 6, x0 = 2 }
        };

                var item = variants[
                    GetNextSubtypeIndex("alg-10-diff-rules-hard", variants.Length)];

                int derivativeValue =
                    3 * item.x0 * item.x0 - 2 * item.a * item.x0 + item.b;

                string answer = derivativeValue.ToString();

                string question =
                    $"Найдите значение производной функции " +
                    $"$f(x)=(x-{item.a})(x^2+{item.b})$ " +
                    $"в точке $x_0={item.x0}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", item.a },
            { "b", item.b },
            { "x0", item.x0 },
            { "derivativeValue", derivativeValue },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "derivative-product-rule",
                    question, answer, parameters);
            }

            // СРЕДНИЙ: значение производной в точке.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { a = 1, b = 3, c = 2, x0 = 2 },
            new { a = 2, b = 1, c = 4, x0 = 1 },
            new { a = 1, b = 4, c = 3, x0 = 3 },
            new { a = 3, b = 2, c = 1, x0 = 2 },
            new { a = 2, b = 5, c = 2, x0 = 3 }
        };

                var item = variants[
                    GetNextSubtypeIndex("alg-10-diff-rules-medium", variants.Length)];

                int derivativeValue =
                    3 * item.a * item.x0 * item.x0
                    - 2 * item.b * item.x0
                    + item.c;

                string function =
                    $"{item.a}x^3 - {item.b}x^2 + {item.c}x";

                string answer = derivativeValue.ToString();

                string question =
                    $"Найдите значение производной функции " +
                    $"$f(x)={function}$ в точке $x_0={item.x0}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", item.a },
            { "b", item.b },
            { "c", item.c },
            { "x0", item.x0 },
            { "derivativeValue", derivativeValue },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "derivative-value-at-point",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ: производная степенной функции.
            int aCoeff = _rnd.Next(2, 7);
            int pwr = _rnd.Next(3, 6);
            int newCoeff = aCoeff * pwr;
            int newPwr = pwr - 1;

            string answerBasic = $"{newCoeff}x^{{{newPwr}}}";

            string questionBasic =
                $"Найдите производную функции $y={aCoeff}x^{{{pwr}}}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "aCoeff", aCoeff },
        { "pwr", pwr },
        { "newCoeff", newCoeff },
        { "newPwr", newPwr },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "derivative-power-rule",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 23. ТРИГОНОМЕТРИЧЕСКИЕ УРАВНЕНИЯ (alg-10-trig-eq)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTrigonometricEquation(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-trig-eq";
            const string topicName = "Тригонометрические уравнения";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                equation = "2\\cos^2 x-3\\cos x+1=0",
                polynomialT = "2t^2-3t+1=0",
                root1 = "1",
                root2 = "\\frac{1}{2}",
                solution1 = "x=2\\pi k",
                solution2 = "x=\\pm\\frac{\\pi}{3}+2\\pi k",
                answer = "2\\pi k; \\pm\\frac{\\pi}{3}+2\\pi k, k\\in\\mathbb{Z}"
            },
            new
            {
                equation = "2\\cos^2 x-\\cos x-1=0",
                polynomialT = "2t^2-t-1=0",
                root1 = "1",
                root2 = "-\\frac{1}{2}",
                solution1 = "x=2\\pi k",
                solution2 = "x=\\pm\\frac{2\\pi}{3}+2\\pi k",
                answer = "2\\pi k; \\pm\\frac{2\\pi}{3}+2\\pi k, k\\in\\mathbb{Z}"
            },
            new
            {
                equation = "2\\cos^2 x+\\cos x-1=0",
                polynomialT = "2t^2+t-1=0",
                root1 = "-1",
                root2 = "\\frac{1}{2}",
                solution1 = "x=\\pi+2\\pi k",
                solution2 = "x=\\pm\\frac{\\pi}{3}+2\\pi k",
                answer = "\\pi+2\\pi k; \\pm\\frac{\\pi}{3}+2\\pi k, k\\in\\mathbb{Z}"
            },
            new
            {
                equation = "2\\cos^2 x-\\cos x=0",
                polynomialT = "2t^2-t=0",
                root1 = "0",
                root2 = "\\frac{1}{2}",
                solution1 = "x=\\frac{\\pi}{2}+\\pi k",
                solution2 = "x=\\pm\\frac{\\pi}{3}+2\\pi k",
                answer = "\\frac{\\pi}{2}+\\pi k; \\pm\\frac{\\pi}{3}+2\\pi k, k\\in\\mathbb{Z}"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-trig-eq-hard", variants.Length)];

                string question = $"Решите уравнение: ${v.equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "equation", v.equation },
            { "polynomialT", v.polynomialT },
            { "root1", v.root1 },
            { "root2", v.root2 },
            { "solution1", v.solution1 },
            { "solution2", v.solution2 },
            { "answer", v.answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "trig-eq-quadratic-substitution",
                    question, v.answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new
            {
                equation = "2\\cos x-\\sqrt{3}=0",
                cosValue = "\\frac{\\sqrt{3}}{2}",
                angle = "\\frac{\\pi}{6}",
                answer = "\\pm\\frac{\\pi}{6}+2\\pi k,\\quad k\\in\\mathbb{Z}"
            },
            new
            {
                equation = "2\\cos x-\\sqrt{2}=0",
                cosValue = "\\frac{\\sqrt{2}}{2}",
                angle = "\\frac{\\pi}{4}",
                answer = "\\pm\\frac{\\pi}{4}+2\\pi k,\\quad k\\in\\mathbb{Z}"
            },
            new
            {
                equation = "2\\cos x-1=0",
                cosValue = "\\frac{1}{2}",
                angle = "\\frac{\\pi}{3}",
                answer = "\\pm\\frac{\\pi}{3}+2\\pi k,\\quad k\\in\\mathbb{Z}"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-trig-eq-medium", variants.Length)];

                string question = $"Решите уравнение: ${v.equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "equation", v.equation },
            { "cosValue", v.cosValue },
            { "angle", v.angle },
            { "answer", v.answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "trig-eq-simple-cos",
                    question, v.answer, parameters);
            }

            var basicVariants = new[]
            {
        new
        {
            equation = "2\\sin x-1=0",
            sinValue = "\\frac{1}{2}",
            angle = "\\frac{\\pi}{6}",
            answer = "(-1)^k\\frac{\\pi}{6}+\\pi k,\\quad k\\in\\mathbb{Z}"
        },
        new
        {
            equation = "2\\sin x-\\sqrt{2}=0",
            sinValue = "\\frac{\\sqrt{2}}{2}",
            angle = "\\frac{\\pi}{4}",
            answer = "(-1)^k\\frac{\\pi}{4}+\\pi k,\\quad k\\in\\mathbb{Z}"
        },
        new
        {
            equation = "2\\sin x-\\sqrt{3}=0",
            sinValue = "\\frac{\\sqrt{3}}{2}",
            angle = "\\frac{\\pi}{3}",
            answer = "(-1)^k\\frac{\\pi}{3}+\\pi k,\\quad k\\in\\mathbb{Z}"
        }
    };

            var basic = basicVariants[
                GetNextSubtypeIndex("alg-10-trig-eq-basic", basicVariants.Length)];

            string questionBasic = $"Решите уравнение: ${basic.equation}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "equation", basic.equation },
        { "sinValue", basic.sinValue },
        { "angle", basic.angle },
        { "answer", basic.answer }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "trig-eq-simple-sin",
                questionBasic, basic.answer, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 24. МЕТОД ИНТЕРВАЛОВ (alg-09-interval-method)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateIntervalMethodTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "alg-09-interval-method";
            const string topicName = "Метод интервалов для рациональных неравенств";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r1 = _rnd.Next(-3, 2);
                int r2 = _rnd.Next(r1 + 2, 6);

                string f1 = r1 >= 0 ? $"(x - {r1})" : $"(x + {Math.Abs(r1)})";
                string f2 = r2 >= 0 ? $"(x - {r2})" : $"(x + {Math.Abs(r2)})";
                string expression = $"{f1}^2 {f2} \\le 0";
                string answer = $"(-\\infty; {r2}]";
                string question =
                    $"Решите неравенство методом интервалов: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "r1", r1 },
            { "r2", r2 },
            { "expression", expression },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "interval-method-even-power",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int r1 = _rnd.Next(-6, 1);
                int r2 = _rnd.Next(r1 + 2, r1 + 5);
                int r3 = _rnd.Next(r2 + 2, r2 + 5);

                string factor1 = r1 >= 0 ? $"(x - {r1})" : $"(x + {Math.Abs(r1)})";
                string factor2 = r2 >= 0 ? $"(x - {r2})" : $"(x + {Math.Abs(r2)})";
                string denominator = r3 >= 0 ? $"x - {r3}" : $"x + {Math.Abs(r3)}";

                string numerator = $"{factor1}{factor2}";
                string expression = $"\\frac{{{numerator}}}{{{denominator}}} \\le 0";
                string answer = $"(-\\infty; {r1}] \\cup [{r2}; {r3})";
                string question = $"Решите неравенство: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "r1", r1 },
            { "r2", r2 },
            { "r3", r3 },
            { "numerator", numerator },
            { "denominator", denominator },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "interval-method-rational",
                    question, answer, parameters);
            }

            int aVal = _rnd.Next(-5, 1);
            int bVal = _rnd.Next(aVal + 2, 7);

            string first = aVal >= 0 ? $"(x - {aVal})" : $"(x + {Math.Abs(aVal)})";
            string second = bVal >= 0 ? $"(x - {bVal})" : $"(x + {Math.Abs(bVal)})";

            string expressionBasic = $"{first}{second} > 0";
            string answerBasic = $"(-\\infty; {aVal}) \\cup ({bVal}; +\\infty)";
            string questionBasic =
                $"Решите неравенство методом интервалов: ${expressionBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "aVal", aVal },
        { "bVal", bVal },
        { "factor1", first },
        { "factor2", second },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "interval-method-simple-product",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 25. ЛИНЕЙНАЯ ФУНКЦИЯ (alg-07-linear-func)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLinearFunctionTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int k1 = 3;
                int b1 = 2;
                int k2 = -2;
                int b2 = 7;

                int x = 1;
                int y = 5;

                string answer = $"({x}; {y})";

                string q =
                    $"Найдите координаты точки пересечения графиков функций " +
                    $"$y={k1}x+{b1}$ и $y={k2}x+{b2}$.";

                var solution = SolutionEngine.BuildSolution(
                    "linear-func-intersection-point",
                    new Dictionary<string, object>
                    {
                        ["k1"] = k1,
                        ["b1"] = b1,
                        ["k2"] = k2,
                        ["b2"] = b2,
                        ["x"] = x,
                        ["y"] = y
                    },
                    q,
                    answer,
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-func",
                    TopicName = "Линейная функция y = kx + b",
                    Difficulty = "Сложный",
                    TemplateId = "linear-func-intersection-point",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = 3;
                int x = 4;
                int b = -k * x;

                string q =
                    $"Найдите нуль функции: $y={k}x-{Math.Abs(b)}$.";

                var solution = SolutionEngine.BuildSolution(
                    "linear-func-find-zero",
                    new Dictionary<string, object>
                    {
                        ["k"] = k,
                        ["b"] = b,
                        ["x"] = x
                    },
                    q,
                    x.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-linear-func",
                    TopicName = "Линейная функция y = kx + b",
                    Difficulty = "Средний",
                    TemplateId = "linear-func-find-zero",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = x.ToString(),
                    EquationPlain = x.ToString(),
                    StructuredSolution = solution
                };
            }

            int kBase = -2;
            int bBase = 6;
            string answerBase = $"(0; {bBase})";

            string qBase =
                $"Найдите координаты точки пересечения графика функции " +
                $"$y={kBase}x+{bBase}$ с осью ординат ($Oy$).";

            var solutionBase = SolutionEngine.BuildSolution(
                "linear-func-y-intercept",
                new Dictionary<string, object>
                {
                    ["k"] = kBase,
                    ["b"] = bBase,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-07-linear-func",
                TopicName = "Линейная функция y = kx + b",
                Difficulty = "Базовый",
                TemplateId = "linear-func-y-intercept",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = answerBase,
                EquationPlain = answerBase,
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 26. ПЛОЩАДИ МНОГОУГОЛЬНИКОВ (geom-08-areas)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePolygonAreaTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { A = 10, B = 6, Ha = 3, Hb = 5 },
            new { A = 12, B = 8, Ha = 4, Hb = 6 },
            new { A = 14, B = 8, Ha = 4, Hb = 7 },
            new { A = 15, B = 9, Ha = 6, Hb = 10 },
            new { A = 18, B = 12, Ha = 4, Hb = 6 },
            new { A = 20, B = 12, Ha = 6, Hb = 10 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-08-areas-hard", variants.Length)
                ];

                int area = v.A * v.Ha;

                string q =
                    $"Стороны параллелограмма равны ${v.A}$ см и ${v.B}$ см, " +
                    $"а высота, проведенная к большей стороне, равна ${v.Ha}$ см. " +
                    "Найдите высоту, проведенную к меньшей стороне.";

                string sol =
                    $"Площадь параллелограмма: $S = a \\cdot h_a = {v.A} \\cdot {v.Ha} = {area}$ см$^2$.\\newline " +
                    $"Вторая высота: $h_b = \\frac{{S}}{{b}} = \\frac{{{area}}}{{{v.B}}} = {v.Hb}$ см.\\newline " +
                    $"Ответ: ${v.Hb}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-areas",
                    TopicName = "Площади многоугольников",
                    Difficulty = "Сложный",
                    TemplateId = "area-parallelogram-second-altitude",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = v.Hb.ToString(),
                    EquationPlain = v.Hb.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(4, 10);
                int b = a + _rnd.Next(2, 6) * 2;
                int h = _rnd.Next(3, 8);
                int S = ((a + b) * h) / 2;

                string q =
                    $"Основания трапеции равны ${a}$ см и ${b}$ см, " +
                    $"а высота равна ${h}$ см. Найдите площадь трапеции.";

                string sol =
                    $"$S = \\frac{{{a} + {b}}}{{2}} \\cdot {h} = {S}$ см$^2$.\\newline " +
                    $"Ответ: ${S}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-areas",
                    TopicName = "Площади многоугольников",
                    Difficulty = "Средний",
                    TemplateId = "area-trapezoid",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = S.ToString(),
                    EquationPlain = S.ToString()
                };
            }

            int d1 = _rnd.Next(3, 8) * 2;
            int d2 = _rnd.Next(4, 9) * 2;
            int sRhomb = (d1 * d2) / 2;

            return new GeneratedMathModel
            {
                TopicId = "geom-08-areas",
                TopicName = "Площади многоугольников",
                Difficulty = "Базовый",
                TemplateId = "area-rhombus-diagonals",
                QuestionLatex =
                    $"Диагонали ромба равны ${d1}$ см и ${d2}$ см. " +
                    "Найдите его площадь.",
                SolutionLatex =
                    $"$S = \\frac{{1}}{{2}} \\cdot {d1} \\cdot {d2} = {sRhomb}$ см$^2$.\\newline " +
                    $"Ответ: ${sRhomb}$",
                AnswerLatex = sRhomb.ToString(),
                EquationPlain = sRhomb.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 27. ВЕКТОРЫ НА ПЛОСКОСТИ (geom-09-vectors-plane)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateVectorsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { X1 = 3, Y1 = 4, Y2 = -6, M = 8 },
            new { X1 = 5, Y1 = 12, Y2 = -10, M = 24 },
            new { X1 = 8, Y1 = 15, Y2 = -8, M = 15 },
            new { X1 = 7, Y1 = 24, Y2 = -14, M = 48 },
            new { X1 = 9, Y1 = 40, Y2 = -9, M = 40 },
            new { X1 = 12, Y1 = 35, Y2 = -12, M = 35 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-09-vectors-plane-hard", variants.Length)
                ];

                string q =
                    $"При каком значении параметра $m$ векторы " +
                    $"$\\vec{{a}}({v.X1}; {v.Y1})$ и " +
                    $"$\\vec{{b}}(m; {v.Y2})$ взаимно перпендикулярны?";

                int productConst = v.Y1 * v.Y2;

                string sol =
                    "Векторы перпендикулярны тогда и только тогда, " +
                    "когда их скалярное произведение равно нулю:\\newline " +
                    $"${v.X1}\\cdot m + {productConst} = 0$.\\newline " +
                    $"${v.X1}m = {-productConst} \\implies m = {v.M}$.\\newline " +
                    $"Ответ: ${v.M}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-vectors-plane",
                    TopicName = "Векторы на плоскости",
                    Difficulty = "Сложный",
                    TemplateId = "vectors-perpendicular-parameter",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = v.M.ToString(),
                    EquationPlain = v.M.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x1 = _rnd.Next(-5, 6);
                int y1 = _rnd.Next(-5, 6);
                int x2 = _rnd.Next(-5, 6);
                int y2 = _rnd.Next(-5, 6);
                int dot = x1 * x2 + y1 * y2;

                string q =
                    $"Найдите скалярное произведение векторов " +
                    $"$\\vec{{a}}({x1}; {y1})$ и $\\vec{{b}}({x2}; {y2})$.";

                string sol =
                    $"$\\vec{{a}} \\cdot \\vec{{b}} = " +
                    $"x_1x_2 + y_1y_2 = ({x1})({x2}) + ({y1})({y2}) = {dot}$.\\newline " +
                    $"Ответ: ${dot}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-vectors-plane",
                    TopicName = "Векторы на плоскости",
                    Difficulty = "Средний",
                    TemplateId = "vectors-dot-product",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = dot.ToString(),
                    EquationPlain = dot.ToString()
                };
            }

            var baseVariants = new[]
            {
        new { X = 3, Y = -4, Len = 5 },
        new { X = 5, Y = 12, Len = 13 },
        new { X = 8, Y = 15, Len = 17 },
        new { X = 7, Y = 24, Len = 25 },
        new { X = 9, Y = 40, Len = 41 },
        new { X = 12, Y = 16, Len = 20 }
    };

            var vBase = baseVariants[
                GetNextSubtypeIndex("geom-09-vectors-plane-base", baseVariants.Length)
            ];

            return new GeneratedMathModel
            {
                TopicId = "geom-09-vectors-plane",
                TopicName = "Векторы на плоскости",
                Difficulty = "Базовый",
                TemplateId = "vectors-length",
                QuestionLatex =
                    $"Найдите длину вектора $\\vec{{a}}({vBase.X}; {vBase.Y})$.",
                SolutionLatex =
                    $"$|\\vec{{a}}| = \\sqrt{{{vBase.X}^2 + ({vBase.Y})^2}} = " +
                    $"\\sqrt{{{vBase.X * vBase.X + vBase.Y * vBase.Y}}} = {vBase.Len}$.\\newline " +
                    $"Ответ: ${vBase.Len}$",
                AnswerLatex = vBase.Len.ToString(),
                EquationPlain = vBase.Len.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 28. ОБЫКНОВЕННЫЕ ДРОБИ (math-05-fractions-basic)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateFractionsBasicTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-fractions-basic";
            const string topicName =
                "Обыкновенные дроби: правильные, неправильные, сложение и вычитание";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { Total = 144, D1 = 3, D2 = 3 },
            new { Total = 180, D1 = 4, D2 = 5 },
            new { Total = 240, D1 = 3, D2 = 4 },
            new { Total = 210, D1 = 5, D2 = 3 },
            new { Total = 300, D1 = 6, D2 = 5 },
            new { Total = 360, D1 = 4, D2 = 6 }
        };

                var v = variants[
                    GetNextSubtypeIndex("math-05-fractions-basic-hard", variants.Length)];

                int day1 = v.Total / v.D1;
                int rest1 = v.Total - day1;
                int day2 = rest1 / v.D2;
                int remaining = rest1 - day2;

                string answer = remaining.ToString();
                string question =
                    $"В книге ${v.Total}$ страниц. В первый день ученик прочитал " +
                    $"$\\frac{{1}}{{{v.D1}}}$ всей книги, а во второй день — " +
                    $"$\\frac{{1}}{{{v.D2}}}$ оставшейся части. " +
                    "Сколько страниц осталось прочитать?";

                var parameters = new Dictionary<string, object>
        {
            { "Total", v.Total },
            { "D1", v.D1 },
            { "D2", v.D2 },
            { "day1", day1 },
            { "rest1", rest1 },
            { "day2", day2 },
            { "remaining", remaining },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "fract-part-of-remainder-story",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int whole = _rnd.Next(2, 5);
                int numerator = 3;
                int denominator = 8;
                string answer =
                    $"{whole - 1}\\frac{{{denominator - numerator}}}{{{denominator}}}";

                string question =
                    $"Вычислите значение выражения: " +
                    $"${whole}-\\frac{{{numerator}}}{{{denominator}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "whole", whole },
            { "num", numerator },
            { "den", denominator },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "fract-sub-from-whole",
                    question, answer, parameters);
            }

            int denB = _rnd.Next(7, 15);
            int n1 = _rnd.Next(1, denB / 2);
            int n2 = _rnd.Next(1, denB - n1);
            int sumN = n1 + n2;

            string answerBasic = $"\\frac{{{sumN}}}{{{denB}}}";
            string questionBasic =
                $"Вычислите: " +
                $"$\\frac{{{n1}}}{{{denB}}}+\\frac{{{n2}}}{{{denB}}}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "n1", n1 },
        { "n2", n2 },
        { "denB", denB },
        { "sumN", sumN },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "fract-same-denom-add",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 29. ПРОПОРЦИИ (math-06-proportions)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateProportionsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-proportions";
            const string topicName = "Пропорции и их основное свойство";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int d = _rnd.Next(2, 5);
                int c = _rnd.Next(2, 6);
                int m = _rnd.Next(2, 5);
                int b = m * d;
                int targetNumerator = m * c;
                int aVal = _rnd.Next(1, targetNumerator);
                int x0 = targetNumerator - aVal;

                string answer = x0.ToString();
                string question =
                    $"Решите уравнение с помощью основного свойства пропорции: " +
                    $"$\\frac{{x+{aVal}}}{{{b}}}=\\frac{{{c}}}{{{d}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "d", d },
            { "c", c },
            { "b", b },
            { "aVal", aVal },
            { "x0", x0 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "prop-binomial-numerator",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int c = _rnd.Next(2, 8);
                int ansX = 3 * c;
                string answer = ansX.ToString();

                string question =
                    $"Найдите неизвестный член пропорции: " +
                    $"$1.5:x=0.5:{c}$.";

                var parameters = new Dictionary<string, object>
        {
            { "c", c },
            { "x", ansX },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "prop-decimal-terms",
                    question, answer, parameters);
            }

            int k = _rnd.Next(2, 5);
            int cVal = _rnd.Next(3, 9);
            int aValBase = _rnd.Next(2, 6);
            int bValBase = aValBase * k;
            int xBase = cVal * k;
            string answerBasic = xBase.ToString();

            string questionBasic =
                $"Найдите неизвестный член пропорции: " +
                $"$\\frac{{x}}{{{cVal}}}=\\frac{{{bValBase}}}{{{aValBase}}}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "aValBase", aValBase },
        { "bValBase", bValBase },
        { "cVal", cVal },
        { "xBase", xBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "prop-direct-integer",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 30. ЛОГАРИФМИЧЕСКИЕ НЕРАВЕНСТВА (alg-11-log-ineq)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLogarithmicInequality(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-log-ineq";
            const string topicName = "Логарифмические неравенства";

            // СЛОЖНЫЙ УРОВЕНЬ: основание меньше единицы.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(1, 5);
                int bPwr = 2;
                int maxBound = a + 4;

                string inequality =
                    $"\\log_{{0.5}}(x-{a})\\ge -{bPwr}";

                string answer = $"({a}; {maxBound}]";
                string question = $"Решите неравенство: ${inequality}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "bPwr", bPwr },
            { "maxBound", maxBound },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "log-ineq-base-less-than-one",
                    question, answer, parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: основание больше единицы.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(1, 6);
                int b = _rnd.Next(2, 5);
                int powVal = (int)Math.Pow(2, b);
                int maxBound = a + powVal;

                string inequality =
                    $"\\log_2(x-{a})\\le {b}";

                string answer = $"({a}; {maxBound}]";
                string question = $"Решите неравенство: ${inequality}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "powVal", powVal },
            { "maxBound", maxBound },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "log-ineq-base-greater-than-one",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: простое логарифмическое неравенство.
            int bBase = _rnd.Next(1, 4);
            int boundBase = (int)Math.Pow(3, bBase);

            string inequalityBasic = $"\\log_3 x>{bBase}";
            string answerBasic = $"({boundBase}; +\\infty)";

            string questionBasic =
                $"Решите неравенство: ${inequalityBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "bBase", bBase },
        { "boundBase", boundBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "log-ineq-simple-strict",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 31. КВАДРАТИЧНАЯ ФУНКЦИЯ (alg-09-quadratic-func)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateQuadraticFunctionTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-09-quadratic-func";
            const string topicName = "Квадратичная функция y = ax^2 + bx + c";

            int a = new[] { -1, 1, 2 }[_rnd.Next(3)];
            int x0 = _rnd.Next(-4, 5);
            int b = -2 * a * x0;
            int c = _rnd.Next(-7, 8);

            int y0 = a * x0 * x0 + b * x0 + c;
            string poly = FormatPoly(a, b, c);

            // СЛОЖНЫЙ УРОВЕНЬ: нахождение экстремального значения.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                string answer = y0.ToString();

                string question =
                    $"Найдите {(a > 0 ? "наименьшее" : "наибольшее")} " +
                    $"значение функции $y = {poly}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "x0", x0 },
            { "y0", y0 },
            { "quadratic", poly },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "quad-func-extremum",
                    question,
                    answer,
                    parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: нахождение вершины параболы.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                string answer = $"({x0}; {y0})";

                string question =
                    $"Найдите координаты вершины параболы $y = {poly}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "x0", x0 },
            { "y0", y0 },
            { "quadratic", poly },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "quad-func-vertex",
                    question,
                    answer,
                    parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: нахождение нулей функции.
            int r1 = _rnd.Next(-5, 2);
            int r2 = _rnd.Next(r1 + 2, 6);

            int bMonic = -(r1 + r2);
            int cMonic = r1 * r2;

            string monicPoly = FormatPoly(1, bMonic, cMonic);
            string answerBasic = $"{r1}; {r2}";

            string questionBasic =
                $"Найдите нули функции: $y = {monicPoly}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "r1", r1 },
        { "r2", r2 },
        { "quadratic", monicPoly },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "quad-func-find-zeros",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 32. СМЕЖНЫЕ И ВЕРТИКАЛЬНЫЕ УГЛЫ (geom-07-adjacent-vertical)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateAdjacentVerticalAnglesTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int[] acuteValues = { 30, 40, 50, 60, 70 };
                int answer = acuteValues[
                    GetNextSubtypeIndex(
                        "geom-07-adjacent-vertical-hard",
                        acuteValues.Length)];

                int sumThree = 360 - answer;

                string q =
                    $"При пересечении двух прямых сумма трех образовавшихся углов равна " +
                    $"${sumThree}^\\circ$. Найдите градусную меру четвертого угла.";

                var solution = SolutionEngine.BuildSolution(
                    "vertical-sum-three-angles",
                    new Dictionary<string, object>
                    {
                        ["sumThree"] = sumThree,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-adjacent-vertical",
                    TopicName = "Смежные и вертикальные углы",
                    Difficulty = "Сложный",
                    TemplateId = "vertical-sum-three-angles",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = 3;
                int small = 45;
                int answer = 135;

                string q =
                    $"Один из смежных углов в ${k}$ раза больше другого. " +
                    "Найдите градусную меру большего угла.";

                var solution = SolutionEngine.BuildSolution(
                    "adjacent-angles-ratio",
                    new Dictionary<string, object>
                    {
                        ["k"] = k,
                        ["small"] = small,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-adjacent-vertical",
                    TopicName = "Смежные и вертикальные углы",
                    Difficulty = "Средний",
                    TemplateId = "adjacent-angles-ratio",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            int baseAngle = _rnd.Next(35, 146);
            int answerBase = 180 - baseAngle;

            string qBase =
                $"Один из смежных углов равен ${baseAngle}^\\circ$. " +
                "Найдите градусную меру другого угла.";

            var solutionBase = SolutionEngine.BuildSolution(
                "adjacent-angles-direct-sub",
                new Dictionary<string, object>
                {
                    ["angle"] = baseAngle,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "geom-07-adjacent-vertical",
                TopicName = "Смежные и вертикальные углы",
                Difficulty = "Базовый",
                TemplateId = "adjacent-angles-direct-sub",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = solutionBase.FinalAnswerLatex,
                AnswerPlain = solutionBase.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 33. ЭЛЕМЕНТЫ ТРЕУГОЛЬНИКА (geom-07-triangles-elements)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTrianglesElementsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int m = 2;
                int n = 3;
                int k = 4;
                int unit = 20;
                int answer = k * unit;

                string q =
                    $"Углы треугольника относятся как ${m}:{n}:{k}$. " +
                    "Найдите величину наибольшего угла.";

                var solution = SolutionEngine.BuildSolution(
                    "triangle-angles-ratio",
                    new Dictionary<string, object>
                    {
                        ["m"] = m,
                        ["n"] = n,
                        ["k"] = k,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-triangles-elements",
                    TopicName = "Треугольник: сумма углов, внешний угол, неравенство треугольника",
                    Difficulty = "Сложный",
                    TemplateId = "triangle-angles-ratio",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int vertex = 40;
                int answer = (180 - vertex) / 2;

                string q =
                    $"В равнобедренном треугольнике угол при вершине равен " +
                    $"${vertex}^\\circ$. Найдите угол при основании.";

                var solution = SolutionEngine.BuildSolution(
                    "triangle-isosceles-base-angle",
                    new Dictionary<string, object>
                    {
                        ["vertex"] = vertex,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-triangles-elements",
                    TopicName = "Треугольник: сумма углов, внешний угол, неравенство треугольника",
                    Difficulty = "Средний",
                    TemplateId = "triangle-isosceles-base-angle",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            int a = 50;
            int b = 60;
            int answerBase = a + b;

            string qBase =
                $"Внешний угол треугольника равен сумме двух внутренних углов, " +
                $"не смежных с ним. Эти углы равны ${a}^\\circ$ и ${b}^\\circ$. " +
                "Найдите внешний угол.";

            var solutionBase = SolutionEngine.BuildSolution(
                "triangle-external-angle",
                new Dictionary<string, object>
                {
                    ["a"] = a,
                    ["b"] = b,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "geom-07-triangles-elements",
                TopicName = "Треугольник: сумма углов, внешний угол, неравенство треугольника",
                Difficulty = "Базовый",
                TemplateId = "triangle-external-angle",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = solutionBase.FinalAnswerLatex,
                AnswerPlain = solutionBase.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 34. ТЕОРЕМЫ СИНУСОВ И КОСИНУСОВ (geom-09-sine-cosine-laws)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSineCosineLawsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { A = 3, B = 5, C = 7 },
            new { A = 5, B = 16, C = 19 },
            new { A = 7, B = 8, C = 13 },
            new { A = 9, B = 15, C = 21 },
            new { A = 11, B = 24, C = 31 },
            new { A = 12, B = 20, C = 28 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-09-sine-cosine-laws-hard", variants.Length)
                ];

                string q =
                    $"В треугольнике стороны равны ${v.A}$ см и ${v.B}$ см, " +
                    "а угол между ними равен $120^\\circ$. " +
                    "Найдите третью сторону.";

                int sumSquares = v.A * v.A + v.B * v.B;
                int product = v.A * v.B;
                int cSquared = v.C * v.C;

                string sol =
                    $"По теореме косинусов:\\newline " +
                    $"$c^2 = a^2 + b^2 - 2ab\\cos120^\\circ$.\\newline " +
                    $"Так как $\\cos120^\\circ = -\\frac{{1}}{{2}}$:\\newline " +
                    $"$c^2 = {sumSquares} + {product} = {cSquared}$.\\newline " +
                    $"Следовательно, $c = {v.C}$ см.\\newline " +
                    $"Ответ: ${v.C}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-sine-cosine-laws",
                    TopicName = "Теоремы синусов и косинусов",
                    Difficulty = "Сложный",
                    TemplateId = "cosine-law-120-degrees",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = v.C.ToString(),
                    EquationPlain = v.C.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { A = 5, B = 8, C = 7 },
            new { A = 7, B = 15, C = 13 },
            new { A = 8, B = 15, C = 13 },
            new { A = 10, B = 16, C = 14 },
            new { A = 14, B = 30, C = 26 },
            new { A = 15, B = 24, C = 21 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-09-sine-cosine-laws-medium", variants.Length)
                ];

                string q =
                    $"В треугольнике стороны равны ${v.A}$ см и ${v.B}$ см, " +
                    "а угол между ними равен $60^\\circ$. " +
                    "Найдите третью сторону.";

                int sumSquares = v.A * v.A + v.B * v.B;
                int product = v.A * v.B;
                int cSquared = v.C * v.C;

                string sol =
                    $"По теореме косинусов:\\newline " +
                    $"$c^2 = {v.A}^2 + {v.B}^2 - 2 \\cdot {v.A} \\cdot {v.B}\\cos60^\\circ$.\\newline " +
                    $"Так как $\\cos60^\\circ = \\frac{{1}}{{2}}$:\\newline " +
                    $"$c^2 = {sumSquares} - {product} = {cSquared}$.\\newline " +
                    $"Следовательно, $c = {v.C}$ см.\\newline " +
                    $"Ответ: ${v.C}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-sine-cosine-laws",
                    TopicName = "Теоремы синусов и косинусов",
                    Difficulty = "Средний",
                    TemplateId = "cosine-law-60-degrees",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = v.C.ToString(),
                    EquationPlain = v.C.ToString()
                };
            }

            int aSide = _rnd.Next(4, 15) * 2;
            int R = aSide;

            return new GeneratedMathModel
            {
                TopicId = "geom-09-sine-cosine-laws",
                TopicName = "Теоремы синусов и косинусов",
                Difficulty = "Базовый",
                TemplateId = "sine-law-circumradius",
                QuestionLatex =
                    $"Сторона треугольника равна ${aSide}$ см, " +
                    "а противолежащий ей угол равен $30^\\circ$. " +
                    "Найдите радиус описанной окружности.",
                SolutionLatex =
                    $"$R = \\frac{{a}}{{2\\sin30^\\circ}} = " +
                    $"\\frac{{{aSide}}}{{2 \\cdot \\frac{{1}}{{2}}}} = {R}$ см.\\newline " +
                    $"Ответ: ${R}$",
                AnswerLatex = R.ToString(),
                EquationPlain = R.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 35. ОБРАТНЫЕ ТРИГОНОМЕТРИЧЕСКИЕ ФУНКЦИИ (alg-10-inverse-trig)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateInverseTrigTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-inverse-trig";
            const string topicName = "Обратные тригонометрические функции";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { numerator = 3, denominator = 5, adjacent = 4 },
            new { numerator = 5, denominator = 13, adjacent = 12 },
            new { numerator = 8, denominator = 17, adjacent = 15 },
            new { numerator = 7, denominator = 25, adjacent = 24 },
            new { numerator = 12, denominator = 37, adjacent = 35 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-inverse-trig-hard", variants.Length)];

                string answer = $"\\frac{{{v.adjacent}}}{{{v.denominator}}}";
                string expression =
                    $"\\cos\\left(\\arcsin\\frac{{{v.numerator}}}{{{v.denominator}}}\\right)";

                string question =
                    $"Вычислите точное значение выражения: ${expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "numerator", v.numerator },
            { "denominator", v.denominator },
            { "adjacent", v.adjacent },
            { "expression", expression },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "inverse-trig-composition-cos-arcsin",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new
            {
                expression = "\\arccos(-\\frac{1}{2})+\\arcsin(-\\frac{1}{2})",
                firstAngle = "120^\\circ",
                secondAngle = "-30^\\circ",
                answer = "90"
            },
            new
            {
                expression = "\\arccos(-\\frac{\\sqrt{2}}{2})+\\arcsin(-\\frac{\\sqrt{2}}{2})",
                firstAngle = "135^\\circ",
                secondAngle = "-45^\\circ",
                answer = "90"
            },
            new
            {
                expression = "\\arccos(-\\frac{\\sqrt{3}}{2})+\\arcsin(-\\frac{\\sqrt{3}}{2})",
                firstAngle = "150^\\circ",
                secondAngle = "-60^\\circ",
                answer = "90"
            },
            new
            {
                expression = "\\arccos(\\frac{1}{2})+\\arcsin(-\\frac{1}{2})",
                firstAngle = "60^\\circ",
                secondAngle = "-30^\\circ",
                answer = "30"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-inverse-trig-medium", variants.Length)];

                string question =
                    $"Вычислите значение в градусах: ${v.expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "expression", v.expression },
            { "firstAngle", v.firstAngle },
            { "secondAngle", v.secondAngle },
            { "answer", v.answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "inverse-trig-negative-args",
                    question, v.answer, parameters);
            }

            var basicVariants = new[]
            {
        new
        {
            expression = "\\arcsin(\\frac{\\sqrt{3}}{2})+\\arccos(\\frac{1}{2})",
            firstAngle = "60^\\circ",
            secondAngle = "60^\\circ",
            answer = "120"
        },
        new
        {
            expression = "\\arcsin(\\frac{1}{2})+\\arccos(\\frac{\\sqrt{3}}{2})",
            firstAngle = "30^\\circ",
            secondAngle = "30^\\circ",
            answer = "60"
        },
        new
        {
            expression = "\\arcsin(\\frac{\\sqrt{2}}{2})+\\arccos(\\frac{\\sqrt{2}}{2})",
            firstAngle = "45^\\circ",
            secondAngle = "45^\\circ",
            answer = "90"
        },
        new
        {
            expression = "\\arcsin(-\\frac{1}{2})+\\arccos(\\frac{\\sqrt{3}}{2})",
            firstAngle = "-30^\\circ",
            secondAngle = "30^\\circ",
            answer = "0"
        }
    };

            var basic = basicVariants[
                GetNextSubtypeIndex("alg-10-inverse-trig-basic", basicVariants.Length)];

            string questionBasic =
                $"Вычислите значение в градусах: ${basic.expression}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "expression", basic.expression },
        { "firstAngle", basic.firstAngle },
        { "secondAngle", basic.secondAngle },
        { "answer", basic.answer }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "inverse-trig-tabular-sum",
                questionBasic, basic.answer, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 36. ТРИГОНОМЕТРИЧЕСКИЕ ФОРМУЛЫ (alg-10-trig-formulas)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTrigFormulasTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-trig-formulas";
            const string topicName = "Тригонометрические формулы";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                k = 8,
                cosValue = "\\frac{\\sqrt{3}}{2}",
                sinValue = "\\frac{1}{2}",
                answer = "4\\sqrt{3}"
            },
            new
            {
                k = 8,
                cosValue = "\\frac{\\sqrt{2}}{2}",
                sinValue = "\\frac{\\sqrt{2}}{2}",
                answer = "8"
            },
            new
            {
                k = 4,
                cosValue = "\\frac{1}{2}",
                sinValue = "\\frac{\\sqrt{3}}{2}",
                answer = "2\\sqrt{3}"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-trig-formulas-hard", variants.Length)];

                string answer = v.answer;
                string question =
                    $"Найдите значение выражения ${v.k}\\sin 2\\alpha$, " +
                    $"если $\\cos\\alpha={v.cosValue}$ " +
                    "и угол $\\alpha\\in(0;\\frac{\\pi}{2})$.";

                var parameters = new Dictionary<string, object>
        {
            { "k", v.k },
            { "cosValue", v.cosValue },
            { "sinValue", v.sinValue },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "trig-formula-double-angle-eval",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new
            {
                expression = "(\\sin\\alpha + \\cos\\alpha)^2 - \\sin 2\\alpha",
                identity = "(\\sin\\alpha+\\cos\\alpha)^2=1+\\sin 2\\alpha",
                simplified = "1+\\sin 2\\alpha-\\sin 2\\alpha=1",
                answer = "1"
            },
            new
            {
                expression = "(\\sin\\alpha - \\cos\\alpha)^2 + \\sin 2\\alpha",
                identity = "(\\sin\\alpha-\\cos\\alpha)^2=1-\\sin 2\\alpha",
                simplified = "1-\\sin 2\\alpha+\\sin 2\\alpha=1",
                answer = "1"
            },
            new
            {
                expression = "2(\\sin\\alpha + \\cos\\alpha)^2 - 2\\sin 2\\alpha",
                identity = "(\\sin\\alpha+\\cos\\alpha)^2=1+\\sin 2\\alpha",
                simplified = "2(1+\\sin 2\\alpha)-2\\sin 2\\alpha=2",
                answer = "2"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-trig-formulas-medium", variants.Length)];

                string question = $"Упростите выражение: ${v.expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "expression", v.expression },
            { "identity", v.identity },
            { "simplified", v.simplified },
            { "answer", v.answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "trig-formula-simplify-square",
                    question, v.answer, parameters);
            }

            int kBase = _rnd.Next(2, 7);
            string expressionBasic = $"{kBase} - {kBase}\\cos^2\\alpha";
            string answerBasic = $"{kBase}\\sin^2\\alpha";

            string questionBasic =
                $"Упростите тождественное выражение: ${expressionBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "k", kBase },
        { "expression", expressionBasic },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "trig-formula-main-identity",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 37. ПОКАЗАТЕЛЬНЫЕ НЕРАВЕНСТВА (alg-11-exponential-ineq)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateExponentialInequality(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-exponential-ineq";
            const string topicName = "Показательные неравенства";

            // СЛОЖНЫЙ УРОВЕНЬ: замена t = 2^x.
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                Ineq = "4^x - 3\\cdot 2^x - 4 \\le 0",
                Quadratic = "t^2 - 3t - 4 \\le 0",
                Factored = "(t + 1)(t - 4) \\le 0",
                TBounds = "0 < t \\le 4",
                Answer = "(-\\infty; 2]"
            },
            new
            {
                Ineq = "4^x - 5\\cdot 2^x + 4 \\le 0",
                Quadratic = "t^2 - 5t + 4 \\le 0",
                Factored = "(t - 1)(t - 4) \\le 0",
                TBounds = "1 \\le t \\le 4",
                Answer = "[0; 2]"
            },
            new
            {
                Ineq = "4^x - 9\\cdot 2^x + 8 \\le 0",
                Quadratic = "t^2 - 9t + 8 \\le 0",
                Factored = "(t - 1)(t - 8) \\le 0",
                TBounds = "1 \\le t \\le 8",
                Answer = "[0; 3]"
            },
            new
            {
                Ineq = "4^x - 10\\cdot 2^x + 16 \\le 0",
                Quadratic = "t^2 - 10t + 16 \\le 0",
                Factored = "(t - 2)(t - 8) \\le 0",
                TBounds = "2 \\le t \\le 8",
                Answer = "[1; 3]"
            },
            new
            {
                Ineq = "4^x - 6\\cdot 2^x + 8 \\ge 0",
                Quadratic = "t^2 - 6t + 8 \\ge 0",
                Factored = "(t - 2)(t - 4) \\ge 0",
                TBounds = "0 < t \\le 2 \\quad\\text{или}\\quad t \\ge 4",
                Answer = "(-\\infty; 1] \\cup [2; +\\infty)"
            },
            new
            {
                Ineq = "4^x - 12\\cdot 2^x + 32 \\ge 0",
                Quadratic = "t^2 - 12t + 32 \\ge 0",
                Factored = "(t - 4)(t - 8) \\ge 0",
                TBounds = "0 < t \\le 4 \\quad\\text{или}\\quad t \\ge 8",
                Answer = "(-\\infty; 2] \\cup [3; +\\infty)"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-exponential-ineq-hard", variants.Length)];

                string question =
                    $"Решите неравенство: ${v.Ineq}$.";

                var parameters = new Dictionary<string, object>
        {
            { "originalIneq", v.Ineq },
            { "quadratic", v.Quadratic },
            { "factored", v.Factored },
            { "tBounds", v.TBounds },
            { "answer", v.Answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "exp-ineq-quadratic-substitution",
                    question, v.Answer, parameters);
            }

            // СРЕДНИЙ УРОВЕНЬ: основание от 0 до 1.
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int b = _rnd.Next(1, 4);
                int k = _rnd.Next(2, 4);
                int rightNum = (int)Math.Pow(2, k);
                int maxBound = b - k;

                string originalIneq =
                    $"\\left(\\frac{{1}}{{2}}\\right)^{{x-{b}}}\\ge {rightNum}";

                string answer = $"(-\\infty; {maxBound}]";

                string question =
                    $"Решите неравенство: ${originalIneq}$.";

                var parameters = new Dictionary<string, object>
        {
            { "b", b },
            { "k", k },
            { "rightNum", rightNum },
            { "maxBound", maxBound },
            { "originalIneq", originalIneq },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "exp-ineq-base-less-than-one",
                    question, answer, parameters);
            }

            // БАЗОВЫЙ УРОВЕНЬ: основание больше 1.
            int pExp = _rnd.Next(2, 5);
            int powVal = (int)Math.Pow(2, pExp);
            int shift = _rnd.Next(1, 4);
            int maxBoundBase = pExp - shift;

            string ineqBase = $"2^{{x+{shift}}}\\le {powVal}";
            string answerBasic = $"(-\\infty; {maxBoundBase}]";

            string questionBasic =
                $"Решите неравенство: ${ineqBase}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "pExp", pExp },
        { "shift", shift },
        { "powVal", powVal },
        { "maxBound", maxBoundBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "exp-ineq-base-greater-than-one",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 38. ГЕОМЕТРИЧЕСКИЙ СМЫСЛ ПРОИЗВОДНОЙ (alg-10-derivative-meaning)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDerivativeMeaningTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-derivative-meaning";
            const string topicName = "Производная: физический и геометрический смысл";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                // Значения углов соответствуют округлению arctan(k)
                // до ближайшего целого градуса.
                var variants = new[]
                {
            new { a = 1, b = -2, slope = 0, angle = 0 },
            new { a = 1, b = -1, slope = 1, angle = 45 },
            new { a = 1, b = 0,  slope = 2, angle = 63 },
            new { a = 1, b = 1,  slope = 3, angle = 72 },
            new { a = 1, b = 2,  slope = 4, angle = 76 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-10-derivative-meaning-hard", variants.Length)];

                int x0 = 1;
                string function = FormatPoly(v.a, v.b, 0);
                string derivative =
                    $"{2 * v.a}x" +
                    (v.b > 0 ? $" + {v.b}" :
                     v.b < 0 ? $" - {Math.Abs(v.b)}" : "");

                string answer = v.angle.ToString();
                string question =
                    $"Найдите градусную меру угла наклона касательной к графику " +
                    $"функции $f(x)={function}$ в точке с абсциссой $x_0={x0}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", v.a },
            { "b", v.b },
            { "x0", x0 },
            { "slope", v.slope },
            { "angle", v.angle },
            { "function", function },
            { "derivative", derivative },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "derivative-meaning-tangent-angle",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(1, 4);
                int b = _rnd.Next(-5, 6);
                int c = _rnd.Next(-5, 6);
                int x0 = _rnd.Next(1, 5);
                int slope = 2 * a * x0 + b;

                string function = FormatPoly(a, b, c);
                string derivative =
                    $"{2 * a}x" +
                    (b > 0 ? $" + {b}" :
                     b < 0 ? $" - {Math.Abs(b)}" : "");

                string answer = slope.ToString();
                string question =
                    $"Найдите угловой коэффициент касательной к графику функции " +
                    $"$f(x)={function}$ в точке с абсциссой $x_0={x0}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "x0", x0 },
            { "slope", slope },
            { "derivative", derivative },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "derivative-meaning-slope",
                    question, answer, parameters);
            }

            int t0 = _rnd.Next(2, 6);
            int velocity = 6 * t0;

            string answerBasic = velocity.ToString();
            string questionBasic =
                $"Точка движется прямолинейно по закону $s(t)=3t^2$ " +
                $"(расстояние в метрах, время в секундах). " +
                $"Найдите скорость точки в момент времени $t={t0}$ с.";

            var basicParameters = new Dictionary<string, object>
    {
        { "t0", t0 },
        { "velocity", velocity },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "derivative-meaning-physics-velocity",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 39. ДЕЛЕНИЕ С ОСТАТКОМ (math-05-div-remainder)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDivRemainderTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-div-remainder";
            const string topicName = "Деление с остатком";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int capacity = new[] { 35, 42, 45, 48 }[_rnd.Next(4)];
                int fullBuses = _rnd.Next(4, 9);
                int remPeople = _rnd.Next(3, capacity - 2);
                int totalPeople = fullBuses * capacity + remPeople;
                int busesNeeded = fullBuses + 1;

                string answer = busesNeeded.ToString();
                string question =
                    $"Для поездки на экскурсию ${totalPeople}$ человек заказали " +
                    $"автобусы вместимостью не более ${capacity}$ пассажиров каждый. " +
                    "Какое наименьшее количество таких автобусов потребуется?";

                var parameters = new Dictionary<string, object>
        {
            { "capacity", capacity },
            { "fullBuses", fullBuses },
            { "remPeople", remPeople },
            { "totalPeople", totalPeople },
            { "busesNeeded", busesNeeded },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "div-rem-ceil-transport",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int perFloor = new[] { 4, 6, 8 }[_rnd.Next(3)];
                int floor = _rnd.Next(3, 14);
                int apartment =
                    (floor - 1) * perFloor + _rnd.Next(1, perFloor + 1);

                string answer = floor.ToString();
                string question =
                    $"В доме на каждом этаже расположено по ${perFloor}$ квартир. " +
                    $"На каком этаже находится квартира №${apartment}$?";

                var parameters = new Dictionary<string, object>
        {
            { "perFloor", perFloor },
            { "floor", floor },
            { "apartment", apartment },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "div-rem-floor-lookup",
                    question, answer, parameters);
            }

            int b = _rnd.Next(14, 38);
            int qVal = _rnd.Next(4, 18);
            int r = _rnd.Next(1, b);
            int dividend = b * qVal + r;

            string answerBasic = dividend.ToString();
            string questionBasic =
                $"Найдите делимое при делении с остатком, если делитель равен " +
                $"${b}$, неполное частное равно ${qVal}$, а остаток равен ${r}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "b", b },
        { "qVal", qVal },
        { "r", r },
        { "dividend", dividend },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "div-rem-find-dividend",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 40. ДЛИНА ОКРУЖНОСТИ И ПЛОЩАДЬ КРУГА (geom-09-circle-length-area)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateCircleLengthAreaTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int R = 6;
                int alpha = new[] { 60, 90, 120 }[_rnd.Next(3)];
                int sSectorWithoutPi = (R * R * alpha) / 360;

                string q = $"Радиус круга равен ${R}$ см. Найдите площадь кругового сектора с центральным углом ${alpha}^\\circ$ (в ответе запишите $\\frac{{S}}{{\\pi}}$).";
                string sol = $"$S = \\frac{{\\pi R^2 \\cdot \\alpha}}{{360^\\circ}} = \\frac{{\\pi \\cdot {R * R} \\cdot {alpha}}}{{360}} = {sSectorWithoutPi}\\pi$ см$^2$.\\newline Ответ: ${sSectorWithoutPi}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-circle-length-area",
                    TopicName = "Длина окружности и площадь круга",
                    Difficulty = "Сложный",
                    TemplateId = "circle-sector-area",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = sSectorWithoutPi.ToString(),
                    EquationPlain = sSectorWithoutPi.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int R = 18;
                int alpha = new[] { 30, 60, 90 }[_rnd.Next(3)];
                int lWithoutPi = (R * alpha) / 180;

                string q = $"Радиус окружности равен ${R}$ см. Найдите длину дуги с градусной мерой ${alpha}^\\circ$ (в ответе запишите $\\frac{{l}}{{\\pi}}$).";
                string sol = $"$l = \\frac{{\\pi R \\alpha}}{{180^\\circ}} = \\frac{{\\pi \\cdot {R} \\cdot {alpha}}}{{180}} = {lWithoutPi}\\pi$ см.\\newline Ответ: ${lWithoutPi}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-circle-length-area",
                    TopicName = "Длина окружности и площадь круга",
                    Difficulty = "Средний",
                    TemplateId = "circle-arc-length",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = lWithoutPi.ToString(),
                    EquationPlain = lWithoutPi.ToString()
                };
            }

            int rDirect = _rnd.Next(3, 11);
            int sDirect = rDirect * rDirect;

            return new GeneratedMathModel
            {
                TopicId = "geom-09-circle-length-area",
                TopicName = "Длина окружности и площадь круга",
                Difficulty = "Базовый",
                TemplateId = "circle-area-direct",
                QuestionLatex = $"Найдите площадь круга радиусом ${rDirect}$ см (в ответе запишите $\\frac{{S}}{{\\pi}}$).",
                SolutionLatex = $"$S = \\pi R^2 = \\pi \\cdot {rDirect}^2 = {sDirect}\\pi$ см$^2$.\\newline Ответ: ${sDirect}$",
                AnswerLatex = sDirect.ToString(),
                EquationPlain = sDirect.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 41. ПРИЗНАКИ ДЕЛИМОСТИ (math-05-divisibility)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDivisibilityTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-divisibility";
            const string topicName = "Признаки делимости (на 2, 3, 4, 5, 9, 10)";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int thousands = _rnd.Next(1, 9);
                int hundreds = _rnd.Next(0, 9);
                int tens = _rnd.Next(0, 9);
                int knownSum = thousands + hundreds + tens;
                int ansDigit = (3 - (knownSum % 3)) % 3;

                string answer = ansDigit.ToString();
                string question =
                    $"Какую наименьшую цифру нужно поставить вместо звёздочки " +
                    $"в числе ${thousands}{hundreds}*{tens}0$, " +
                    "чтобы оно делилось на 3?";

                var parameters = new Dictionary<string, object>
        {
            { "thousands", thousands },
            { "hundreds", hundreds },
            { "tens", tens },
            { "ansDigit", ansDigit },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "divisibility-combined-2-3-5",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int prefix = _rnd.Next(12, 85);
                int tenDigit = _rnd.Next(2, 8);
                int unitDigit = 0;

                while ((tenDigit * 10 + unitDigit) % 4 != 0)
                {
                    unitDigit++;
                }

                string answer = unitDigit.ToString();
                string question =
                    $"Какую наименьшую цифру нужно поставить вместо звёздочки " +
                    $"в числе ${prefix}{tenDigit}*$, чтобы полученное число делилось на 4?";

                var parameters = new Dictionary<string, object>
        {
            { "prefix", prefix },
            { "tenDigit", tenDigit },
            { "unitDigit", unitDigit },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "divisibility-by-four",
                    question, answer, parameters);
            }

            int d1 = _rnd.Next(2, 9);
            int d2 = _rnd.Next(1, 9);
            int d3 = _rnd.Next(1, 9);
            int curSum = d1 + d2 + d3;
            int nextM = ((curSum / 9) + 1) * 9;
            int star = nextM - curSum;

            if (star == 9)
            {
                star = 0;
            }

            string answerBasic = star.ToString();
            string questionBasic =
                $"Какую цифру нужно поставить вместо звёздочки " +
                $"в числе ${d1}{d2}*{d3}$, чтобы число делилось на 9 без остатка?";

            var basicParameters = new Dictionary<string, object>
    {
        { "d1", d1 },
        { "d2", d2 },
        { "d3", d3 },
        { "curSum", curSum },
        { "nextM", nextM },
        { "star", star },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "divisibility-by-nine",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 42. ДЕСЯТИЧНЫЕ ДРОБИ (math-06-dec-mult-div)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDecimalsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-dec-mult-div";
            const string topicName = "Умножение и деление десятичных дробей";

            var culture = System.Globalization.CultureInfo.InvariantCulture;

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                decimal[] divisors = { 0.15m, 0.25m, 0.4m, 0.5m, 1.2m, 1.5m };
                decimal divisor = divisors[_rnd.Next(divisors.Length)];
                int quotient = _rnd.Next(14, 45);
                decimal dividend = divisor * quotient;

                string divisorText = divisor.ToString(culture);
                string dividendText = dividend.ToString(culture);
                int decimalPlaces = divisorText.Contains(".")
                    ? divisorText.Length - divisorText.IndexOf('.') - 1
                    : 0;
                int factor = decimalPlaces == 1 ? 10 : 100;
                string shiftedDividend = (dividend * factor).ToString(culture);
                string shiftedDivisor = (divisor * factor).ToString(culture);
                string answer = quotient.ToString();

                string question =
                    $"Вычислите частное: ${dividendText}:{divisorText}$.";

                var parameters = new Dictionary<string, object>
        {
            { "dividend", dividendText },
            { "divisor", divisorText },
            { "shiftedDividend", shiftedDividend },
            { "shiftedDivisor", shiftedDivisor },
            { "factor", factor },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "dec-div-by-decimal-shift",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                decimal a = _rnd.Next(12, 35) / 10m;
                decimal b = _rnd.Next(15, 45) / 10m;
                decimal product = a * b;

                string aText = a.ToString(culture);
                string bText = b.ToString(culture);
                string productText = product.ToString(culture);
                string answer = productText;

                int decimalPlaces =
                    (aText.Contains(".") ? aText.Length - aText.IndexOf('.') - 1 : 0) +
                    (bText.Contains(".") ? bText.Length - bText.IndexOf('.') - 1 : 0);

                // Число произведения без запятой и с удалённой возможной точкой.
                string integerProduct = decimal.Round(
                    product * (decimal)Math.Pow(10, decimalPlaces), 0).ToString(culture);

                string question =
                    $"Вычислите произведение: ${aText}\\cdot {bText}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", aText },
            { "b", bText },
            { "integerProduct", integerProduct },
            { "decimalPlaces", decimalPlaces },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "dec-mult-two-decimals",
                    question, answer, parameters);
            }

            int shift = new[] { 10, 100 }[_rnd.Next(2)];
            decimal value = _rnd.Next(115, 985) / 100m;
            decimal result = value * shift;

            string valueText = value.ToString(culture);
            string answerBasic = result.ToString(culture);
            string questionBasic =
                $"Вычислите: ${valueText}\\cdot {shift}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "val", valueText },
        { "shift", shift },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "dec-mult-power-ten",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 43. ИЗМЕРЕНИЕ ОТРЕЗКОВ (geom-07-basic-measure)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateBasicMeasureTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int[] values = { 20, 24, 28, 32, 36 };
                int ab = values[GetNextSubtypeIndex(
                    "geom-07-basic-measure-hard",
                    values.Length)];

                int answer = ab / 2;

                string q =
                    $"Точка $C$ лежит на отрезке $AB$ длиной ${ab}$ см. " +
                    "Найдите расстояние между серединами отрезков $AC$ и $CB$.";

                var solution = SolutionEngine.BuildSolution(
                    "measure-distance-between-midpoints",
                    new Dictionary<string, object>
                    {
                        ["ab"] = ab,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-basic-measure",
                    TopicName = "Базовые геометрические объекты и измерение отрезков",
                    Difficulty = "Сложный",
                    TemplateId = "measure-distance-between-midpoints",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int[] totals = { 15, 20, 21, 24, 28 };
                int total = totals[
                    GetNextSubtypeIndex(
                        "geom-07-basic-measure-medium",
                        totals.Length)];

                int m = 1;
                int n = total == 15 ? 2 :
                        total == 20 ? 3 :
                        total == 21 ? 2 :
                        total == 24 ? 3 : 4;

                int unit = total / (m + n);
                int answer = m * unit;

                string q =
                    $"На отрезке $AB$ длиной ${total}$ см взята точка $C$ так, что " +
                    $"$AC : CB = {m} : {n}$. Найдите длину $AC$.";

                var solution = SolutionEngine.BuildSolution(
                    "measure-segment-ratio",
                    new Dictionary<string, object>
                    {
                        ["total"] = total,
                        ["m"] = m,
                        ["n"] = n,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-basic-measure",
                    TopicName = "Базовые геометрические объекты и измерение отрезков",
                    Difficulty = "Средний",
                    TemplateId = "measure-segment-ratio",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            int ac = _rnd.Next(5, 15);
            int cb = _rnd.Next(6, 16);
            int answerBase = ac + cb;

            string qBase =
                $"Точка $C$ лежит на отрезке $AB$. Найдите длину отрезка $AB$, " +
                $"если $AC = {ac}$ см, а $CB = {cb}$ см.";

            var solutionBase = SolutionEngine.BuildSolution(
                "measure-segment-direct-sum",
                new Dictionary<string, object>
                {
                    ["ac"] = ac,
                    ["cb"] = cb,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "geom-07-basic-measure",
                TopicName = "Базовые геометрические объекты и измерение отрезков",
                Difficulty = "Базовый",
                TemplateId = "measure-segment-direct-sum",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = solutionBase.FinalAnswerLatex,
                AnswerPlain = solutionBase.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 44. ПРЯМОУГОЛЬНЫЙ ТРЕУГОЛЬНИК И УГОЛ 30° (geom-07-right-triangle-30)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRightTriangle30Task(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int hardLeg = _rnd.Next(6, 18);
                int hardHyp = 2 * hardLeg;
                int hardSum = hardLeg + hardHyp;

                string hardQuestion =
                    $"В прямоугольном треугольнике один из углов равен $30^\\circ$, " +
                    $"а сумма меньшего катета и гипотенузы равна ${hardSum}$ см. " +
                    "Найдите длину гипотенузы.";

                var hardParameters = new Dictionary<string, object>
        {
            { "leg", hardLeg },
            { "hyp", hardHyp },
            { "sumSides", hardSum }
        };

                return CreateStructuredModel(
                    "geom-07-right-triangle-30",
                    "Прямоугольный треугольник и угол 30°",
                    "Сложный",
                    "right-triangle-30-sum-sides",
                    hardQuestion,
                    "a + c = sumSides",
                    hardHyp.ToString(),
                    hardParameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int mediumLeg = _rnd.Next(5, 20);
                int mediumHyp = 2 * mediumLeg;

                string mediumQuestion =
                    $"В прямоугольном треугольнике гипотенуза равна ${mediumHyp}$ см, " +
                    "а один из углов равен $30^\\circ$. " +
                    "Найдите катет, лежащий против этого угла.";

                var mediumParameters = new Dictionary<string, object>
        {
            { "leg", mediumLeg },
            { "hyp", mediumHyp }
        };

                return CreateStructuredModel(
                    "geom-07-right-triangle-30",
                    "Прямоугольный треугольник и угол 30°",
                    "Средний",
                    "right-triangle-30-find-leg",
                    mediumQuestion,
                    "leg = hypotenuse / 2",
                    mediumLeg.ToString(),
                    mediumParameters);
            }

            int baseLeg = _rnd.Next(4, 16);
            int baseHyp = 2 * baseLeg;

            string baseQuestion =
                $"В прямоугольном треугольнике катет, лежащий против угла " +
                $"$30^\\circ$, равен ${baseLeg}$ см. Найдите гипотенузу.";

            var baseParameters = new Dictionary<string, object>
    {
        { "leg", baseLeg },
        { "hyp", baseHyp }
    };

            return CreateStructuredModel(
                "geom-07-right-triangle-30",
                "Прямоугольный треугольник и угол 30°",
                "Базовый",
                "right-triangle-30-find-hyp",
                baseQuestion,
                "hypotenuse = 2 * leg",
                baseHyp.ToString(),
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 45. РАЗЛОЖЕНИЕ НА МНОЖИТЕЛИ (alg-07-factoring)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateFactoringTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = 7;
                int b = 3;
                string answer = "4(x+y)";

                string q =
                    $"Разложите на множители способом группировки: ${a}x+{a}y-{b}x-{b}y$.";

                var solution = SolutionEngine.BuildSolution(
                    "factoring-grouping-four-terms",
                    new Dictionary<string, object>
                    {
                        ["a"] = a,
                        ["b"] = b,
                        ["answer"] = answer
                    },
                    q,
                    answer,
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-factoring",
                    TopicName = "Разложение многочленов на множители",
                    Difficulty = "Сложный",
                    TemplateId = "factoring-grouping-four-terms",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = 3;
                int r = 4;
                int c = k * r * r;

                string answer = $"{k}(x-{r})(x+{r})";
                string q = $"Разложите на множители: ${k}x^2-{c}$.";

                var solution = SolutionEngine.BuildSolution(
                    "factoring-common-and-diff-squares",
                    new Dictionary<string, object>
                    {
                        ["k"] = k,
                        ["r"] = r,
                        ["answer"] = answer
                    },
                    q,
                    answer,
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-factoring",
                    TopicName = "Разложение многочленов на множители",
                    Difficulty = "Средний",
                    TemplateId = "factoring-common-and-diff-squares",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = answer,
                    StructuredSolution = solution
                };
            }

            int commonCoeff = 4;
            int factor = 5;
            string baseAnswer = $"{commonCoeff}({factor}x+y)";

            string qBase =
                $"Вынесите общий множитель за скобки: ${commonCoeff * factor}x+{commonCoeff}y$.";

            var solutionBase = SolutionEngine.BuildSolution(
                "factoring-common-monomial-direct",
                new Dictionary<string, object>
                {
                    ["k"] = commonCoeff,
                    ["factor"] = factor,
                    ["answer"] = baseAnswer
                },
                qBase,
                baseAnswer,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-07-factoring",
                TopicName = "Разложение многочленов на множители",
                Difficulty = "Базовый",
                TemplateId = "factoring-common-monomial-direct",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = baseAnswer,
                EquationPlain = baseAnswer,
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 46. ТЕОРЕМА ФАЛЕСА И СРЕДНЯЯ ЛИНИЯ (geom-08-thales-midline)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateThalesMidlineTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int b = _rnd.Next(6, 12);
                int a = b + _rnd.Next(4, 10) * 2;
                int answer = (a - b) / 2;

                string q =
                    $"Основания трапеции равны {a} см и {b} см. " +
                    "Найдите длину отрезка средней линии трапеции, заключённого между её диагоналями.";

                var solution = SolutionEngine.BuildSolution(
                    "midline-between-diagonals",
                    new Dictionary<string, object>
                    {
                        ["a"] = a,
                        ["b"] = b,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-thales-midline",
                    TopicName = "Теорема Фалеса и средняя линия",
                    Difficulty = "Сложный",
                    TemplateId = "midline-between-diagonals",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(6, 12);
                int b = a + _rnd.Next(2, 6) * 2;
                int answer = b;

                int m = (a + b) / 2;

                string q =
                    $"Средняя линия трапеции равна {m} см, " +
                    $"а меньшее основание равно {a} см. " +
                    "Найдите большее основание.";

                var solution = SolutionEngine.BuildSolution(
                    "midline-find-larger-base",
                    new Dictionary<string, object>
                    {
                        ["m"] = m,
                        ["a"] = a,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-thales-midline",
                    TopicName = "Теорема Фалеса и средняя линия",
                    Difficulty = "Средний",
                    TemplateId = "midline-find-larger-base",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            int aBase = _rnd.Next(4, 10);
            int bBase = aBase + _rnd.Next(2, 6) * 2;
            int answerBase = (aBase + bBase) / 2;

            string qBase =
                $"Основания трапеции равны {aBase} см и {bBase} см. " +
                "Найдите длину её средней линии.";

            var solutionBase = SolutionEngine.BuildSolution(
                "midline-find-average",
                new Dictionary<string, object>
                {
                    ["a"] = aBase,
                    ["b"] = bBase,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "geom-08-thales-midline",
                TopicName = "Теорема Фалеса и средняя линия",
                Difficulty = "Базовый",
                TemplateId = "midline-find-average",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = solutionBase.FinalAnswerLatex,
                AnswerPlain = solutionBase.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 47. ПОДОБНЫЕ ТРЕУГОЛЬНИКИ И БИССЕКТРИСА (geom-08-similar-triangles)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSimilarTrianglesTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int k = 3;
                int s1 = _rnd.Next(4, 12);
                int s2 = s1 * k * k;

                string q = $"Стороны двух подобных треугольников относятся как $1 : {k}$. Площадь меньшего треугольника равна ${s1}$ см$^2$. Найдите площадь большего треугольника.";
                string sol = $"Отношение площадей подобных фигур равно квадрату коэффициента подобия:\\newline " +
                             $"$\\frac{{S_2}}{{S_1}} = k^2 = {k}^2 = {k * k} \\implies S_2 = {s1} \\cdot {k * k} = {s2}$ см$^2$.\\newline Ответ: ${s2}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-similar-triangles",
                    TopicName = "Подобные треугольники и свойство биссектрисы",
                    Difficulty = "Сложный",
                    TemplateId = "similar-triangles-area-ratio",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = s2.ToString(),
                    EquationPlain = s2.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int mult = _rnd.Next(2, 5);
                int a = 2 * mult;
                int b = 3 * mult;
                int step = _rnd.Next(2, 5);
                int x = 2 * step;
                int y = 3 * step;
                int c = x + y;

                string q = $"В треугольнике со сторонами ${a}$ см и ${b}$ см проведена биссектриса к третьей стороне длиной ${c}$ см. Найдите длину меньшего из отрезков, на которые биссектриса делит эту сторону.";
                string sol = $"По свойству биссектрисы: $\\frac{{x}}{{y}} = \\frac{{{a}}}{{{b}}} = \\frac{{2}}{{3}}$.\\newline " +
                             $"$2k + 3k = {c} \\implies 5k = {c} \\implies k = {step}$.\\newline " +
                             $"Меньший отрезок: $2 \\cdot {step} = {x}$ см.\\newline Ответ: ${x}$";

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-similar-triangles",
                    TopicName = "Подобные треугольники и свойство биссектрисы",
                    Difficulty = "Средний",
                    TemplateId = "similar-triangles-bisector",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = x.ToString(),
                    EquationPlain = x.ToString()
                };
            }

            int kBase = _rnd.Next(2, 5);
            int aSide = _rnd.Next(4, 9);
            int aSimilar = aSide * kBase;

            return new GeneratedMathModel
            {
                TopicId = "geom-08-similar-triangles",
                TopicName = "Подобные треугольники и свойство биссектрисы",
                Difficulty = "Базовый",
                TemplateId = "similar-triangles-direct-ratio",
                QuestionLatex = $"Треугольники $ABC$ и $A_1B_1C_1$ подобны с коэффициентом подобия $k = {kBase}$. Сторона $AB = {aSide}$ см. Найдите длину сходственной стороны $A_1B_1$.",
                SolutionLatex = $"$A_1B_1 = k \\cdot AB = {kBase} \\cdot {aSide} = {aSimilar}$ см.\\newline Ответ: ${aSimilar}$",
                AnswerLatex = aSimilar.ToString(),
                EquationPlain = aSimilar.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 48. ВПИСАННЫЕ УГЛЫ И ХОРДЫ (geom-08-circle-angles-chords)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateCircleAnglesChordsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int arc1 = _rnd.Next(3, 7) * 10;
                int arc2 = _rnd.Next(7, 12) * 10;
                int angle = (arc1 + arc2) / 2;

                string q =
                    $"Две хорды окружности пересекаются. " +
                    $"Градусные меры противоположных дуг, заключенных между ними, равны " +
                    $"${arc1}^\\circ$ и ${arc2}^\\circ$. " +
                    $"Найдите острый угол между этими хордами.";

                var parameters = new Dictionary<string, object>
        {
            { "arc1", arc1 },
            { "arc2", arc2 },
            { "angle", angle }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "chords-angle-arcs-semisum",
                    parameters,
                    q,
                    null,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-circle-angles-chords",
                    TopicName = "Окружность: углы и хорды",
                    Difficulty = "Сложный",
                    TemplateId = "chords-angle-arcs-semisum",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = angle.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int am = 2 * _rnd.Next(2, 5);
                int mb = 6;
                int prod = am * mb;
                int cm = 3;
                int md = prod / cm;

                string q =
                    $"Две хорды $AB$ и $CD$ пересекаются в точке $M$. " +
                    $"Отрезки $AM = {am}$ см, $MB = {mb}$ см, $CM = {cm}$ см. " +
                    $"Найдите длину отрезка $MD$.";

                var parameters = new Dictionary<string, object>
        {
            { "am", am },
            { "mb", mb },
            { "cm", cm },
            { "md", md }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "chords-intersection-theorem",
                    parameters,
                    q,
                    null,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-circle-angles-chords",
                    TopicName = "Окружность: углы и хорды",
                    Difficulty = "Средний",
                    TemplateId = "chords-intersection-theorem",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = md.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            int inscribed = _rnd.Next(25, 75);
            int central = inscribed * 2;

            string qBase =
                $"Центральный угол опирается на дугу окружности и равен " +
                $"${central}^\\circ$. Найдите величину вписанного угла, " +
                $"опирающегося на ту же дугу.";

            var baseParameters = new Dictionary<string, object>
    {
        { "central", central },
        { "inscribed", inscribed }
    };

            var baseStructuredSol = SolutionEngine.BuildSolution(
                "inscribed-central-angle-half",
                baseParameters,
                qBase,
                null,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-08-circle-angles-chords",
                TopicName = "Окружность: углы и хорды",
                Difficulty = "Базовый",
                TemplateId = "inscribed-central-angle-half",
                QuestionLatex = qBase,
                SolutionLatex = baseStructuredSol.ToFormattedLatexString(),
                AnswerLatex = baseStructuredSol.FinalAnswerLatex,
                AnswerPlain = baseStructuredSol.FinalAnswerPlain,
                EquationPlain = inscribed.ToString(),
                StructuredSolution = baseStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 49. ОБЛАСТЬ ОПРЕДЕЛЕНИЯ ФУНКЦИИ (alg-09-function-properties)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateFunctionDomainTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(2, 6);
                int b = a * _rnd.Next(2, 6);
                int c = b / a;
                int exc = c + _rnd.Next(2, 5);

                string expr =
                    $"\\frac{{1}}{{\\sqrt{{{a}x - {b}}}}} + " +
                    $"\\frac{{3}}{{x - {exc}}}";

                string ans =
                    $"({c}; {exc}) \\cup ({exc}; +\\infty)";

                string q =
                    $"Найдите область определения функции: $y = {expr}$.";

                var parameters = new Dictionary<string, object>
        {
            // Основные параметры
            { "a", a },
            { "b", b },
            { "c", c },
            { "exc", exc },

            // Параметры, которые использует текущий builder
            { "answer", ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "func-domain-sqrt-and-fraction",
                    parameters,
                    q,
                    null,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-function-properties",
                    TopicName = "Общие свойства функций",
                    Difficulty = "Сложный",
                    TemplateId = "func-domain-sqrt-and-fraction",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = ans,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(2, 6);
                int k = _rnd.Next(2, 8);
                int b = a * k;

                string expr =
                    $"\\frac{{5}}{{\\sqrt{{{a}x - {b}}}}}";

                string ans =
                    $"({k}; +\\infty)";

                string q =
                    $"Найдите область определения функции: $y = {expr}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "k", k },

            // Дополнительный алиас
            { "boundary", k },

            { "answer", ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "func-domain-sqrt-denominator",
                    parameters,
                    q,
                    null,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-09-function-properties",
                    TopicName = "Общие свойства функций",
                    Difficulty = "Средний",
                    TemplateId = "func-domain-sqrt-denominator",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = ans,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int kBase = _rnd.Next(2, 6);
            int stepBase = _rnd.Next(2, 7);
            int bBase = kBase * stepBase;

            string ansBase =
                $"[{stepBase}; +\\infty)";

            string qBase =
                $"Найдите область определения функции: " +
                $"$y = \\sqrt{{{kBase}x - {bBase}}}$.";

            var baseParameters = new Dictionary<string, object>
    {
        { "kBase", kBase },
        { "stepBase", stepBase },
        { "bBase", bBase },

        // Алиасы для альтернативной схемы builder
        { "a", kBase },
        { "b", bBase },
        { "boundary", stepBase },

        { "answer", ansBase }
    };

            var baseStructuredSol = SolutionEngine.BuildSolution(
                "func-domain-simple-sqrt",
                baseParameters,
                qBase,
                null,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "alg-09-function-properties",
                TopicName = "Общие свойства функций",
                Difficulty = "Базовый",
                TemplateId = "func-domain-simple-sqrt",
                QuestionLatex = qBase,
                SolutionLatex = baseStructuredSol.ToFormattedLatexString(),
                AnswerLatex = baseStructuredSol.FinalAnswerLatex,
                AnswerPlain = baseStructuredSol.FinalAnswerPlain,
                EquationPlain = ansBase,
                StructuredSolution = baseStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 50. КОРЕНЬ N-Й СТЕПЕНИ (alg-10-radicals-n)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRadicalsNTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int aVal = _rnd.Next(2, 5);
                int a4 = aVal * aVal * aVal * aVal;
                int bRad = 3;
                int totalInner = a4 * bRad;

                string ans =
                    $"{aVal}\\sqrt[4]{{{bRad}}}";

                string q =
                    $"Вынесите множитель из-под знака корня: " +
                    $"$\\sqrt[4]{{{totalInner}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "aVal", aVal },
            { "a4", a4 },
            { "bRad", bRad },
            { "totalInner", totalInner },

            // Возможные имена, используемые builder
            { "answer", ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "radicals-n-extract-multiplier",
                    parameters,
                    q,
                    null,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-10-radicals-n",
                    TopicName = "Корень n-й степени и преобразование радикалов",
                    Difficulty = "Сложный",
                    TemplateId = "radicals-n-extract-multiplier",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = ans,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new
            {
                Expression = "\\sqrt[3]{2} \\cdot \\sqrt[3]{4} + \\sqrt[4]{16}",
                Answer = "4",
                CubeBase = 2,
                FourthRoot = 2
            },
            new
            {
                Expression = "\\sqrt[3]{3} \\cdot \\sqrt[3]{9} + \\sqrt[4]{16}",
                Answer = "5",
                CubeBase = 3,
                FourthRoot = 2
            },
            new
            {
                Expression = "\\sqrt[3]{4} \\cdot \\sqrt[3]{16} + \\sqrt[4]{16}",
                Answer = "6",
                CubeBase = 4,
                FourthRoot = 2
            },
            new
            {
                Expression = "\\sqrt[3]{4} \\cdot \\sqrt[3]{16} + \\sqrt[4]{81}",
                Answer = "7",
                CubeBase = 4,
                FourthRoot = 3
            },
            new
            {
                Expression = "\\sqrt[3]{5} \\cdot \\sqrt[3]{25} + \\sqrt[4]{81}",
                Answer = "8",
                CubeBase = 5,
                FourthRoot = 3
            },
            new
            {
                Expression = "\\sqrt[3]{7} \\cdot \\sqrt[3]{49} + \\sqrt[4]{16}",
                Answer = "9",
                CubeBase = 7,
                FourthRoot = 2
            }
        };

                int variantIndex =
                    GetNextSubtypeIndex(
                        "alg-10-radicals-n-medium",
                        variants.Length
                    );

                var v = variants[variantIndex];

                string q =
                    $"Вычислите значение числового выражения: ${v.Expression}$.";

                var parameters = new Dictionary<string, object>
        {
            { "variantIndex", variantIndex },

            // Имена для текущего builder
            { "cubeBase", v.CubeBase },
            { "fourthRoot", v.FourthRoot },

            // Дополнительные данные
            { "answer", v.Answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "radicals-n-product-and-sum",
                    parameters,
                    q,
                    null,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-10-radicals-n",
                    TopicName = "Корень n-й степени и преобразование радикалов",
                    Difficulty = "Средний",
                    TemplateId = "radicals-n-product-and-sum",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.Answer,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int rootVal = _rnd.Next(2, 5);
            int p3 = rootVal * rootVal * rootVal;
            int ansBase = rootVal + 2;

            string qBase =
                $"Вычислите значение числового выражения: " +
                $"$\\sqrt[3]{{{p3}}} + \\sqrt[4]{{16}}$.";

            var baseParameters = new Dictionary<string, object>
    {
        { "rootVal", rootVal },
        { "p3", p3 },
        { "powerVal", p3 },

        { "answer", ansBase }
    };

            var baseStructuredSol = SolutionEngine.BuildSolution(
                "radicals-n-direct-sum",
                baseParameters,
                qBase,
                null,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "alg-10-radicals-n",
                TopicName = "Корень n-й степени и преобразование радикалов",
                Difficulty = "Базовый",
                TemplateId = "radicals-n-direct-sum",
                QuestionLatex = qBase,
                SolutionLatex = baseStructuredSol.ToFormattedLatexString(),
                AnswerLatex = baseStructuredSol.FinalAnswerLatex,
                AnswerPlain = baseStructuredSol.FinalAnswerPlain,
                EquationPlain = ansBase.ToString(),
                StructuredSolution = baseStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 51. ОБЪЕМЫ И ПЛОЩАДИ ПОВЕРХНОСТЕЙ (geom-11-volumes-surfaces)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateVolumesSurfacesTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int radius = _rnd.Next(3, 9);
                int result = 4 * radius * radius;

                string question =
                    $"Радиус сферы равен ${radius}$ см. Найдите площадь её поверхности " +
                    "(в ответе запишите $\\frac{S}{\\pi}$).";

                var parameters = new Dictionary<string, object>
        {
            { "R", radius }
        };

                return CreateStructuredModel(
                    "geom-11-volumes-surfaces",
                    "Площади поверхностей и объёмы геометрических тел",
                    "Сложный",
                    "volumes-sphere-surface",
                    question,
                    $"S = 4*pi*{radius}^2",
                    result.ToString(),
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int radius = _rnd.Next(3, 8);
                int height = 3 * _rnd.Next(2, 6);
                int result = radius * radius * height / 3;

                string question =
                    $"Радиус основания конуса равен ${radius}$ см, а его высота равна " +
                    $"${height}$ см. Найдите объём конуса " +
                    "(в ответе запишите $\\frac{V}{\\pi}$).";

                var parameters = new Dictionary<string, object>
        {
            { "r", radius },
            { "h", height }
        };

                return CreateStructuredModel(
                    "geom-11-volumes-surfaces",
                    "Площади поверхностей и объёмы геометрических тел",
                    "Средний",
                    "volumes-cone-volume",
                    question,
                    $"V/pi = {radius}^2*{height}/3",
                    result.ToString(),
                    parameters);
            }

            int radiusBase = _rnd.Next(3, 7);
            int heightBase = _rnd.Next(4, 9);
            int cylinderVolume = radiusBase * radiusBase * heightBase;

            string baseQuestion =
                $"Радиус основания цилиндра равен ${radiusBase}$ см, а его высота " +
                $"равна ${heightBase}$ см. Найдите объём цилиндра " +
                "(в ответе запишите $\\frac{V}{\\pi}$).";

            var baseParameters = new Dictionary<string, object>
    {
        { "rB", radiusBase },
        { "hB", heightBase }
    };

            return CreateStructuredModel(
                "geom-11-volumes-surfaces",
                "Площади поверхностей и объёмы геометрических тел",
                "Базовый",
                "volumes-cylinder-direct",
                baseQuestion,
                $"V/pi = {radiusBase}^2*{heightBase}",
                cylinderVolume.ToString(),
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 52. ВЕКТОРЫ В ПРОСТРАНСТВЕ (geom-11-vectors-space)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateVectorsSpaceTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ — скалярное произведение
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { X1 = 1, Y1 = -2, Z1 = 3, X2 = 2, Y2 = 4, Z2 = 1 },
            new { X1 = 2, Y1 = -1, Z1 = 4, X2 = 3, Y2 = 2, Z2 = -1 },
            new { X1 = 3, Y1 = 4, Z1 = 1, X2 = -2, Y2 = 1, Z2 = 5 },
            new { X1 = 4, Y1 = -3, Z1 = 2, X2 = 1, Y2 = 5, Z2 = -2 },
            new { X1 = 5, Y1 = 2, Z1 = -2, X2 = 2, Y2 = -1, Z2 = 3 },
            new { X1 = 6, Y1 = -1, Z1 = 2, X2 = -1, Y2 = 4, Z2 = 3 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "geom-11-vectors-space-hard",
                        variants.Length)
                ];

                int dot =
                    v.X1 * v.X2 +
                    v.Y1 * v.Y2 +
                    v.Z1 * v.Z2;

                string q =
                    $"Найдите скалярное произведение пространственных векторов " +
                    $"$\\vec{{a}}({v.X1}; {v.Y1}; {v.Z1})$ и " +
                    $"$\\vec{{b}}({v.X2}; {v.Y2}; {v.Z2})$.";

                var parameters = new Dictionary<string, object>
        {
            // Имена builder'а
            { "X1", v.X1 },
            { "Y1", v.Y1 },
            { "Z1", v.Z1 },
            { "X2", v.X2 },
            { "Y2", v.Y2 },
            { "Z2", v.Z2 },

            // Дополнительные алиасы
            { "x1", v.X1 },
            { "y1", v.Y1 },
            { "z1", v.Z1 },
            { "x2", v.X2 },
            { "y2", v.Y2 },
            { "z2", v.Z2 },

            { "answer", dot }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "vectors-space-dot-product",
                    parameters,
                    q,
                    null,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-11-vectors-space",
                    TopicName = "Координаты и векторы в пространстве",
                    Difficulty = "Сложный",
                    TemplateId = "vectors-space-dot-product",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = dot.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ — длина вектора
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var quads = new[]
                {
            new { x = 1, y = 2, z = 2, len = 3 },
            new { x = 2, y = 3, z = 6, len = 7 },
            new { x = 1, y = 4, z = 8, len = 9 },
            new { x = 2, y = 6, z = 9, len = 11 }
        };

                var v = quads[
                    GetNextSubtypeIndex(
                        "geom-11-vector-len",
                        quads.Length)
                ];

                string q =
                    $"Найдите длину вектора " +
                    $"$\\vec{{a}}({v.x}; {v.y}; {v.z})$ в пространстве.";

                var parameters = new Dictionary<string, object>
        {
            { "x", v.x },
            { "y", v.y },
            { "z", v.z },
            { "answer", v.len }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "vectors-space-length",
                    parameters,
                    q,
                    null,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-11-vectors-space",
                    TopicName = "Координаты и векторы в пространстве",
                    Difficulty = "Средний",
                    TemplateId = "vectors-space-length",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.len.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ — расстояние между точками
            // ----------------------------------------------------------------------
            var baseVariants = new[]
            {
        new
        {
            XA = 1, YA = 2, ZA = 3,
            XB = 4, YB = 2, ZB = 7,
            Dist = 5
        },
        new
        {
            XA = 0, YA = 0, ZA = 0,
            XB = 8, YB = 0, ZB = 0,
            Dist = 8
        },
        new
        {
            XA = 2, YA = 1, ZA = -1,
            XB = 2, YB = 7, ZB = 7,
            Dist = 10
        },
        new
        {
            XA = -2, YA = 3, ZA = 1,
            XB = 3, YB = 3, ZB = 13,
            Dist = 13
        },
        new
        {
            XA = 4, YA = 1, ZA = -2,
            XB = 4, YB = 1, ZB = 15,
            Dist = 17
        },
        new
        {
            XA = 5, YA = -1, ZA = 2,
            XB = 14, YB = -1, ZB = 14,
            Dist = 15
        }
    };

            var vBase = baseVariants[
                GetNextSubtypeIndex(
                    "geom-11-vectors-space-base",
                    baseVariants.Length)
            ];

            string qBase =
                $"Найдите расстояние между точками " +
                $"$A({vBase.XA}; {vBase.YA}; {vBase.ZA})$ и " +
                $"$B({vBase.XB}; {vBase.YB}; {vBase.ZB})$ в пространстве.";

            var baseParameters = new Dictionary<string, object>
    {
        // Имена текущего builder
        { "XA", vBase.XA },
        { "YA", vBase.YA },
        { "ZA", vBase.ZA },
        { "XB", vBase.XB },
        { "YB", vBase.YB },
        { "ZB", vBase.ZB },

        // Алиасы
        { "xa", vBase.XA },
        { "ya", vBase.YA },
        { "za", vBase.ZA },
        { "xb", vBase.XB },
        { "yb", vBase.YB },
        { "zb", vBase.ZB },

        { "answer", vBase.Dist },
        { "Dist", vBase.Dist }
    };

            var baseStructuredSol = SolutionEngine.BuildSolution(
                "vectors-space-points-distance",
                baseParameters,
                qBase,
                null,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-11-vectors-space",
                TopicName = "Координаты и векторы в пространстве",
                Difficulty = "Базовый",
                TemplateId = "vectors-space-points-distance",
                QuestionLatex = qBase,
                SolutionLatex = baseStructuredSol.ToFormattedLatexString(),
                AnswerLatex = baseStructuredSol.FinalAnswerLatex,
                AnswerPlain = baseStructuredSol.FinalAnswerPlain,
                EquationPlain = vBase.Dist.ToString(),
                StructuredSolution = baseStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 53. ПЕРИМЕТР И ПЛОЩАДЬ ПРЯМОУГОЛЬНИКА (math-05-geometry-basic)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRectangleGeometryTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ: площадь прямоугольника
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { Square = 10, Width = 4 },
            new { Square = 12, Width = 6 },
            new { Square = 15, Width = 5 },
            new { Square = 14, Width = 7 },
            new { Square = 16, Width = 8 },
            new { Square = 20, Width = 10 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "math-05-geometry-basic-hard",
                        variants.Length
                    )
                ];

                int area = v.Square * v.Square;
                int rectLength = area / v.Width;
                int pSquare = 4 * v.Square;
                int pRect = 2 * (v.Width + rectLength);
                int pDiff = pRect - pSquare;

                string q =
                    $"Квадрат со стороной ${v.Square}$ см и прямоугольник имеют равные площади. " +
                    $"Ширина прямоугольника равна ${v.Width}$ см. " +
                    $"На сколько сантиметров периметр прямоугольника больше периметра квадрата?";

                var parameters = new Dictionary<string, object>
        {
            { "square", v.Square },
            { "width", v.Width },
            { "area", area },
            { "rectLength", rectLength },
            { "pSquare", pSquare },
            { "pRect", pRect },
            { "answer", pDiff }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "geom-rect-square-equal-area",
                    parameters,
                    q,
                    pDiff.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-geometry-basic",
                    TopicName = "Наглядная геометрия: отрезки, лучи, координатный луч, периметр и площадь прямоугольника",
                    Difficulty = "Сложный",
                    TemplateId = "geom-rect-square-equal-area",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = pDiff.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ: площадь прямоугольника по периметру и одной стороне
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(12, 28);
                int b = _rnd.Next(6, a - 2);

                int perimeter = 2 * (a + b);
                int area = a * b;

                string q =
                    $"Периметр прямоугольника равен ${perimeter}$ см, " +
                    $"а его длина равна ${a}$ см. " +
                    $"Найдите площадь прямоугольника.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "P", perimeter },
            { "answer", area }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "geom-rect-area-via-perimeter",
                    parameters,
                    q,
                    area.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-geometry-basic",
                    TopicName = "Наглядная геометрия: отрезки, лучи, координатный луч, периметр и площадь прямоугольника",
                    Difficulty = "Средний",
                    TemplateId = "geom-rect-area-via-perimeter",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = area.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ: площадь прямоугольника по двум сторонам
            // ----------------------------------------------------------------------
            {
                int w = _rnd.Next(5, 14);
                int h = _rnd.Next(4, 12);
                int area = w * h;

                string q =
                    $"Найдите площадь прямоугольника со сторонами ${w}$ см и ${h}$ см.";

                var parameters = new Dictionary<string, object>
        {
            { "w", w },
            { "h", h },
            { "answer", area }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "geom-rect-area-direct",
                    parameters,
                    q,
                    area.ToString(),
                    "Базовый"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-geometry-basic",
                    TopicName = "Наглядная геометрия: отрезки, лучи, координатный луч, периметр и площадь прямоугольника",
                    Difficulty = "Базовый",
                    TemplateId = "geom-rect-area-direct",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = area.ToString(),
                    StructuredSolution = structuredSol
                };
            }
        }

        // ----------------------------------------------------------------------
        // 54. КООРДИНАТНАЯ ПЛОСКОСТЬ: СЕРЕДИНА ОТРЕЗКА (math-06-coord-plane)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateCoordPlaneTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ: площадь прямоугольника на координатной плоскости
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x1 = _rnd.Next(-6, -1);
                int width = _rnd.Next(4, 9);
                int x2 = x1 + width;

                int y1 = _rnd.Next(-5, -1);
                int height = _rnd.Next(3, 7);
                int y2 = y1 + height;

                int area = width * height;

                string q =
                    $"Найдите площадь прямоугольника с вершинами в точках " +
                    $"$A({x1}; {y2})$, $B({x2}; {y2})$, " +
                    $"$C({x2}; {y1})$ и $D({x1}; {y1})$.";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "y1", y1 },
            { "y2", y2 },
            { "width", width },
            { "height", height },
            { "answer", area }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "coord-plane-rect-area",
                    parameters,
                    q,
                    area.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-coord-plane",
                    TopicName = "Координатная плоскость и графики зависимостей",
                    Difficulty = "Сложный",
                    TemplateId = "coord-plane-rect-area",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = area.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ: середина отрезка
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x1 = 2 * _rnd.Next(-5, 4);
                int x2 = 2 * _rnd.Next(-4, 5);
                int y1 = 2 * _rnd.Next(-5, 4);
                int y2 = 2 * _rnd.Next(-4, 5);

                int xc = (x1 + x2) / 2;
                int yc = (y1 + y2) / 2;

                string answer = $"({xc}; {yc})";

                string q =
                    $"Найдите координаты середины отрезка $AB$, " +
                    $"если $A({x1}; {y1})$ и $B({x2}; {y2})$.";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "y1", y1 },
            { "y2", y2 },
            { "xc", xc },
            { "yc", yc },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "coord-plane-midpoint",
                    parameters,
                    q,
                    answer,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-coord-plane",
                    TopicName = "Координатная плоскость и графики зависимостей",
                    Difficulty = "Средний",
                    TemplateId = "coord-plane-midpoint",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ: определение координатной четверти
            // ----------------------------------------------------------------------
            int px = _rnd.Next(2, 8);
            int py = _rnd.Next(2, 8);

            var configs = new[]
            {
        new { x = px,  y = py,  qNum = 1, desc = "I" },
        new { x = -px, y = py,  qNum = 2, desc = "II" },
        new { x = -px, y = -py, qNum = 3, desc = "III" },
        new { x = px,  y = -py, qNum = 4, desc = "IV" }
    };

            int pIdx = GetNextSubtypeIndex(
                "math-06-coord-quadrant",
                configs.Length
            );

            var cfg = configs[pIdx];

            string basicQuestion =
                $"В какой координатной четверти расположена точка " +
                $"$M({cfg.x}; {cfg.y})$? " +
                $"В ответе укажите номер четверти (1, 2, 3 или 4).";

            var basicParameters = new Dictionary<string, object>
    {
        { "x", cfg.x },
        { "y", cfg.y },
        { "qNum", cfg.qNum },
        { "quadrant", cfg.desc }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "coord-plane-quadrant-lookup",
                basicParameters,
                basicQuestion,
                cfg.qNum.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-06-coord-plane",
                TopicName = "Координатная плоскость и графики зависимостей",
                Difficulty = "Базовый",
                TemplateId = "coord-plane-quadrant-lookup",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = cfg.qNum.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 55. ПРОПОРЦИОНАЛЬНОЕ ДЕЛЕНИЕ (math-06-prop-division)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePropDivisionTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int m = _rnd.Next(3, 6);
                int n = m + _rnd.Next(2, 5);
                int part = _rnd.Next(5, 18) * 4;
                int diffVal = (n - m) * part;
                int cement = n * part;

                string q =
                    $"Для приготовления строительного раствора взяли песок и цемент " +
                    $"в отношении ${m} : {n}$. Сколько килограммов цемента использовали, " +
                    $"если песка взяли на ${diffVal}$ кг меньше, чем цемента?";

                var parameters = new Dictionary<string, object>
        {
            { "m", m },
            { "n", n },
            { "part", part },
            { "diffVal", diffVal },
            { "cement", cement }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "prop-div-difference-given",
                    parameters,
                    q,
                    cement.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-prop-division",
                    TopicName = "Задачи на пропорциональное деление (деление на части)",
                    Difficulty = "Сложный",
                    TemplateId = "prop-div-difference-given",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = cement.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int p1 = 2;
                int p2 = 3;
                int p3 = 5;

                int step = _rnd.Next(4, 15);
                int total = (p1 + p2 + p3) * step;
                int largest = p3 * step;

                string q =
                    $"Разделите число ${total}$ на три части " +
                    $"в отношении ${p1} : {p2} : {p3}$. Найдите наибольшую часть.";

                var parameters = new Dictionary<string, object>
        {
            { "p1", p1 },
            { "p2", p2 },
            { "p3", p3 },
            { "total", total },
            { "step", step },
            { "largest", largest }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "prop-div-three-parts",
                    parameters,
                    q,
                    largest.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-prop-division",
                    TopicName = "Задачи на пропорциональное деление (деление на части)",
                    Difficulty = "Средний",
                    TemplateId = "prop-div-three-parts",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = largest.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int a = _rnd.Next(2, 5);
            int b = _rnd.Next(3, 7);

            while (a == b)
                b = _rnd.Next(3, 7);

            int unit = _rnd.Next(6, 16);
            int sum = (a + b) * unit;
            int smaller = Math.Min(a, b) * unit;

            string basicQuestion =
                $"Разделите число ${sum}$ на две части " +
                $"в отношении ${a} : {b}$. Найдите меньшую часть.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a", a },
        { "b", b },
        { "unit", unit },
        { "sum", sum },
        { "smaller", smaller }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "prop-div-two-parts-direct",
                basicParameters,
                basicQuestion,
                smaller.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-06-prop-division",
                TopicName = "Задачи на пропорциональное деление (деление на части)",
                Difficulty = "Базовый",
                TemplateId = "prop-div-two-parts-direct",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = smaller.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 56. ПАРАЛЛЕЛЬНЫЕ ПРЯМЫЕ И СЕКУЩАЯ (geom-07-parallel-secant)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateParallelSecantTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { M = 1, N = 2 },
            new { M = 2, N = 3 },
            new { M = 1, N = 3 },
            new { M = 4, N = 5 },
            new { M = 3, N = 7 },
            new { M = 5, N = 7 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "geom-07-parallel-secant-hard",
                        variants.Length
                    )
                ];

                int unit = 180 / (v.M + v.N);
                int bigger = unit * v.N;

                string q =
                    $"Две параллельные прямые пересечены секущей. " +
                    $"Внутренние односторонние углы относятся как ${v.M} : {v.N}$. " +
                    $"Найдите градусную меру большего из них.";

                var parameters = new Dictionary<string, object>
{
    { "M", v.M },
    { "N", v.N },
    { "unit", unit },
    { "bigger", bigger },

    // Алиасы для SolutionBuilder
    { "m", v.M },
    { "n", v.N },
    { "answer", bigger }
};

                var structuredSol = SolutionEngine.BuildSolution(
                    "parallel-secant-interior-ratio",
                    parameters,
                    q,
                    bigger.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-parallel-secant",
                    TopicName = "Параллельные прямые и секущая",
                    Difficulty = "Сложный",
                    TemplateId = "parallel-secant-interior-ratio",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = bigger.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int angle = _rnd.Next(4, 14) * 10;
                int sumAngles = angle * 2;

                string q =
                    $"При пересечении двух параллельных прямых секущей сумма двух " +
                    $"накрест лежащих углов равна ${sumAngles}^\\circ$. " +
                    "Найдите каждый из этих углов.";

                var parameters = new Dictionary<string, object>
{
    { "angle", angle },
    { "sumAngles", sumAngles },

    // Алиас для SolutionBuilder
    { "sum", sumAngles },
    { "answer", angle }
};

                var structuredSol = SolutionEngine.BuildSolution(
                    "parallel-secant-alternate-sum",
                    parameters,
                    q,
                    angle.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-parallel-secant",
                    TopicName = "Параллельные прямые и секущая",
                    Difficulty = "Средний",
                    TemplateId = "parallel-secant-alternate-sum",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = angle.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int alpha = _rnd.Next(4, 14) * 10;
            int beta = 180 - alpha;

            string basicQuestion =
                $"Две параллельные прямые пересечены секущей. " +
                $"Один из внутренних односторонних углов равен ${alpha}^\\circ$. " +
                "Найдите другой внутренний односторонний угол.";

            var basicParameters = new Dictionary<string, object>
{
    { "alpha", alpha },
    { "beta", beta },

    // Алиасы для SolutionBuilder
    { "angle", alpha },
    { "answer", beta }
};

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "parallel-secant-interior-angles",
                basicParameters,
                basicQuestion,
                beta.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-07-parallel-secant",
                TopicName = "Параллельные прямые и секущая",
                Difficulty = "Базовый",
                TemplateId = "parallel-secant-interior-angles",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = beta.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 57. КАСАТЕЛЬНАЯ К ОКРУЖНОСТИ (geom-07-circle-tangent)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateCircleTangentTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r = _rnd.Next(4, 12);
                int dist = 2 * r;

                string q =
                    $"Из точки $M$ к окружности радиусом ${r}$ см проведены две касательные, " +
                    "угол между которыми равен $60^\\circ$. " +
                    "Найдите расстояние от точки $M$ до центра окружности.";

                var parameters = new Dictionary<string, object>
        {
            { "r", r },
            { "dist", dist }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "tangent-angle-sixty-degrees",
                    parameters,
                    q,
                    dist.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-circle-tangent",
                    TopicName = "Окружность и касательная",
                    Difficulty = "Сложный",
                    TemplateId = "tangent-angle-sixty-degrees",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = dist.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { R = 3, Tangent = 4, Distance = 5 },
            new { R = 5, Tangent = 12, Distance = 13 },
            new { R = 8, Tangent = 15, Distance = 17 },
            new { R = 7, Tangent = 24, Distance = 25 },
            new { R = 9, Tangent = 40, Distance = 41 },
            new { R = 12, Tangent = 35, Distance = 37 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "geom-07-circle-tangent-medium",
                        variants.Length
                    )
                ];

                string q =
                    $"Прямая касается окружности с центром $O$ и радиусом ${v.R}$ см " +
                    $"в точке $A$. Найдите расстояние от центра окружности до точки $B$ " +
                    $"на касательной, если $AB = {v.Tangent}$ см.";

                var parameters = new Dictionary<string, object>
        {
            { "R", v.R },
            { "Tangent", v.Tangent },
            { "Distance", v.Distance }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "geom07-circle-tangent-pythagoras",
                    parameters,
                    q,
                    v.Distance.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-circle-tangent",
                    TopicName = "Окружность и касательная",
                    Difficulty = "Средний",
                    TemplateId = "geom07-circle-tangent-pythagoras",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.Distance.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int tangentL = _rnd.Next(7, 24);

            string basicQuestion =
                $"Из точки $M$ к окружности проведены касательные $MA$ и $MB$ " +
                $"($A$ и $B$ — точки касания). Найдите длину отрезка $MB$, " +
                $"если $MA = {tangentL}$ см.";

            var basicParameters = new Dictionary<string, object>
    {
        { "tangentL", tangentL }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "tangent-segments-equal",
                basicParameters,
                basicQuestion,
                tangentL.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-07-circle-tangent",
                TopicName = "Окружность и касательная",
                Difficulty = "Базовый",
                TemplateId = "tangent-segments-equal",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = tangentL.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 58. ОБРАТНАЯ ПРОПОРЦИОНАЛЬНОСТЬ (alg-08-inverse-prop)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateInversePropTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r = new[] { 2, 3, 4, 5 }[_rnd.Next(4)];
                int kVal = r * r;

                string q =
                    $"Найдите положительную абсциссу точки пересечения графика функции " +
                    $"$y = \\frac{{{kVal}}}{{x}}$ и прямой $y = x$.";

                var parameters = new Dictionary<string, object>
        {
            { "r", r },
            { "kVal", kVal }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "inverse-prop-intersection-line",
                    parameters,
                    q,
                    r.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-inverse-prop",
                    TopicName = "Функция обратной пропорциональности y = k/x",
                    Difficulty = "Сложный",
                    TemplateId = "inverse-prop-intersection-line",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = r.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x0 = new[] { -4, -3, -2, 2, 3, 4 }[_rnd.Next(6)];
                int y0 = new[] { -5, -4, -2, 2, 4, 5 }[_rnd.Next(6)];
                int k = x0 * y0;

                string q =
                    $"График функции обратной пропорциональности $y = \\frac{{k}}{{x}}$ " +
                    $"проходит через точку $A({x0}; {y0})$. Найдите значение коэффициента $k$.";

                var parameters = new Dictionary<string, object>
        {
            { "x0", x0 },
            { "y0", y0 },
            { "k", k }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "inverse-prop-find-k",
                    parameters,
                    q,
                    k.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-inverse-prop",
                    TopicName = "Функция обратной пропорциональности y = k/x",
                    Difficulty = "Средний",
                    TemplateId = "inverse-prop-find-k",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = k.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            var pairs = new[]
            {
        new { k = 12, x = 2 },
        new { k = 12, x = 3 },
        new { k = 18, x = 3 },
        new { k = 18, x = 6 },
        new { k = 24, x = 4 },
        new { k = 24, x = 6 },
        new { k = 36, x = 3 },
        new { k = 36, x = 6 }
    };

            var pair = pairs[_rnd.Next(pairs.Length)];

            int kBase = pair.k;
            int xArg = pair.x;
            int yRes = kBase / xArg;

            string basicQuestion =
                $"Для функции $y = \\frac{{{kBase}}}{{x}}$ " +
                $"найдите значение $y$ при $x = {xArg}$.";

            var basicParameters = new Dictionary<string, object>
{
    { "kBase", kBase },
    { "xArg", xArg },
    { "yRes", yRes },

    // Алиасы для SolutionBuilder
    { "k", kBase },
    { "x", xArg },
    { "y", yRes },
    { "answer", yRes }
};

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "inverse-prop-calc-value",
                basicParameters,
                basicQuestion,
                yRes.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "alg-08-inverse-prop",
                TopicName = "Функция обратной пропорциональности y = k/x",
                Difficulty = "Базовый",
                TemplateId = "inverse-prop-calc-value",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = yRes.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 59. ЧЕТЫРЕХУГОЛЬНИКИ: РОМБ (geom-08-quadrilaterals)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateQuadrilateralsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int seg1 = _rnd.Next(4, 9);
                int seg2 = _rnd.Next(3, 7);

                int aSide = seg1;
                int bSide = seg1 + seg2;
                int perimeter = 2 * (aSide + bSide);

                string q =
                    $"Биссектриса угла параллелограмма делит его большую сторону " +
                    $"на отрезки ${seg1}$ см и ${seg2}$ см, считая от вершины. " +
                    "Найдите периметр параллелограмма.";

                var parameters = new Dictionary<string, object>
{
    { "seg1", seg1 },
    { "seg2", seg2 },
    { "aSide", aSide },
    { "bSide", bSide },
    { "P", perimeter },

    // Алиасы для SolutionBuilder
    { "answer", perimeter },
    { "a", aSide },
    { "b", bSide }
};

                var structuredSol = SolutionEngine.BuildSolution(
                    "quadrilateral-parallelogram-bisector-perimeter",
                    parameters,
                    q,
                    perimeter.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-quadrilaterals",
                    TopicName = "Четырехугольники: параллелограмм, ромб, трапеция",
                    Difficulty = "Сложный",
                    TemplateId = "quadrilateral-parallelogram-bisector-perimeter",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = perimeter.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { D1 = 6, D2 = 8, Side = 5, P = 20 },
            new { D1 = 12, D2 = 16, Side = 10, P = 40 },
            new { D1 = 10, D2 = 24, Side = 13, P = 52 },
            new { D1 = 16, D2 = 30, Side = 17, P = 68 },
            new { D1 = 14, D2 = 48, Side = 25, P = 100 },
            new { D1 = 18, D2 = 24, Side = 15, P = 60 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "geom-08-quadrilaterals-medium",
                        variants.Length
                    )
                ];

                string q =
                    $"Диагонали ромба равны ${v.D1}$ см и ${v.D2}$ см. " +
                    "Найдите периметр этого ромба.";

                var parameters = new Dictionary<string, object>
{
    { "D1", v.D1 },
    { "D2", v.D2 },
    { "Side", v.Side },
    { "P", v.P },

    // Алиасы для SolutionBuilder
    { "d1", v.D1 },
    { "d2", v.D2 },
    { "side", v.Side },
    { "answer", v.P }
};

                var structuredSol = SolutionEngine.BuildSolution(
                    "rhombus-perimeter-via-diagonals",
                    parameters,
                    q,
                    v.P.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-08-quadrilaterals",
                    TopicName = "Четырехугольники: параллелограмм, ромб, трапеция",
                    Difficulty = "Средний",
                    TemplateId = "rhombus-perimeter-via-diagonals",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.P.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int acuteAngle = _rnd.Next(35, 75);
            int obtuseAngle = 180 - acuteAngle;

            string basicQuestion =
                $"Один из углов параллелограмма равен ${acuteAngle}^\\circ$. " +
                "Найдите градусную меру большего угла.";

            var basicParameters = new Dictionary<string, object>
{
    { "acuteAngle", acuteAngle },
    { "obtuseAngle", obtuseAngle },

    // Алиасы для SolutionBuilder
    { "angle", acuteAngle },
    { "answer", obtuseAngle }
};

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "parallelogram-angles-adjacent-sum",
                basicParameters,
                basicQuestion,
                obtuseAngle.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-08-quadrilaterals",
                TopicName = "Четырехугольники: параллелограмм, ромб, трапеция",
                Difficulty = "Базовый",
                TemplateId = "parallelogram-angles-adjacent-sum",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = obtuseAngle.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 60. ПЛОЩАДЬ ТРЕУГОЛЬНИКА ЧЕРЕЗ СИНУС (geom-09-triangle-area-formulas)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTriangleAreaFormulasTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { A = 13, B = 14, C = 15, P = 21, Area = 84 },
            new { A = 5, B = 12, C = 13, P = 15, Area = 30 },
            new { A = 5, B = 5, C = 6, P = 8, Area = 12 },
            new { A = 8, B = 15, C = 17, P = 20, Area = 60 },
            new { A = 7, B = 24, C = 25, P = 28, Area = 84 },
            new { A = 10, B = 10, C = 12, P = 16, Area = 48 }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "geom-09-triangle-area-formulas-hard",
                        variants.Length)
                ];

                string q =
                    $"Найдите площадь треугольника со сторонами " +
                    $"${v.A}$ см, ${v.B}$ см и ${v.C}$ см по формуле Герона.";

                var parameters = new Dictionary<string, object>
        {
            { "A", v.A },
            { "B", v.B },
            { "C", v.C },
            { "P", v.P },
            { "Area", v.Area },
            { "answer", v.Area }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "area-heron-formula",
                    parameters,
                    q,
                    v.Area.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-triangle-area-formulas",
                    TopicName = "Формулы площади треугольника",
                    Difficulty = "Сложный",
                    TemplateId = "area-heron-formula",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.Area.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(4, 9) * 2;
                int b = _rnd.Next(3, 7);
                int area = (a * b) / 2;

                string q =
                    $"Стороны параллелограмма равны ${a}$ см и ${b}$ см, " +
                    "а угол между ними равен $30^\\circ$. Найдите площадь параллелограмма.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "answer", area }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "area-parallelogram-via-sine",
                    parameters,
                    q,
                    area.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-triangle-area-formulas",
                    TopicName = "Формулы площади треугольника",
                    Difficulty = "Средний",
                    TemplateId = "area-parallelogram-via-sine",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = area.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int aSide = _rnd.Next(3, 8) * 2;
            int bSide = _rnd.Next(2, 7) * 2;
            int directArea = (aSide * bSide) / 4;

            string basicQuestion =
                $"Стороны треугольника равны ${aSide}$ см и ${bSide}$ см, " +
                "а угол между ними равен $30^\\circ$. Найдите площадь треугольника.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a", aSide },
        { "b", bSide },
        { "answer", directArea }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "triangle-area-via-sine",
                basicParameters,
                basicQuestion,
                directArea.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-09-triangle-area-formulas",
                TopicName = "Формулы площади треугольника",
                Difficulty = "Базовый",
                TemplateId = "triangle-area-via-sine",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = directArea.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 61. ПРАВИЛЬНЫЕ МНОГОУГОЛЬНИКИ (geom-09-regular-polygons)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRegularPolygonsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int R = _rnd.Next(4, 12);

                string q =
                    $"Радиус окружности, описанной около правильного треугольника, " +
                    $"равен ${R}$ см. Найдите длину стороны треугольника " +
                    $"(в ответе запишите $\\frac{{a}}{{\\sqrt{{3}}}}$).";

                var parameters = new Dictionary<string, object>
        {
            { "R", R },
            { "answer", R }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "regular-triangle-side-circumradius",
                    parameters,
                    q,
                    R.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-regular-polygons",
                    TopicName = "Правильные многоугольники",
                    Difficulty = "Сложный",
                    TemplateId = "regular-triangle-side-circumradius",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = R.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int n = new[] { 5, 8, 10, 12 }[_rnd.Next(4)];
                int angle = 180 * (n - 2) / n;

                string q =
                    $"Найдите градусную меру внутреннего угла " +
                    $"правильного ${n}$-угольника.";

                var parameters = new Dictionary<string, object>
        {
            { "n", n },
            { "angle", angle }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "regular-polygon-interior-angle",
                    parameters,
                    q,
                    angle.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-09-regular-polygons",
                    TopicName = "Правильные многоугольники",
                    Difficulty = "Средний",
                    TemplateId = "regular-polygon-interior-angle",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = angle.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            int radius = _rnd.Next(4, 12);
            int perimeter = 6 * radius;

            string basicQuestion =
                $"Радиус окружности, описанной около правильного шестиугольника, " +
                $"равен ${radius}$ см. Найдите периметр этого шестиугольника.";

            var basicParameters = new Dictionary<string, object>
    {
        { "rBase", radius },
        { "answer", perimeter }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "regular-hexagon-perimeter",
                basicParameters,
                basicQuestion,
                perimeter.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-09-regular-polygons",
                TopicName = "Правильные многоугольники",
                Difficulty = "Базовый",
                TemplateId = "regular-hexagon-perimeter",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = perimeter.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 62. СТЕПЕНЬ С ДРОБНЫМ ПОКАЗАТЕЛЕМ (alg-10-rational-powers)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRationalPowersTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { b = 16,  p = @"-\frac{3}{4}", basePow = "2^4", ans = @"\frac{1}{8}" },
            new { b = 81,  p = @"-\frac{3}{4}", basePow = "3^4", ans = @"\frac{1}{27}" },
            new { b = 32,  p = @"-\frac{2}{5}", basePow = "2^5", ans = @"\frac{1}{4}" },
            new { b = 125, p = @"-\frac{2}{3}", basePow = "5^3", ans = @"\frac{1}{25}" },
            new { b = 64,  p = @"-\frac{5}{6}", basePow = "2^6", ans = @"\frac{1}{32}" }
        };

                var item = variants[
                    GetNextSubtypeIndex("alg-10-rat-powers-hard", variants.Length)
                ];

                string q =
                    $"Вычислите точное значение степени: ${item.b}^{{{item.p}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "b", item.b },
            { "p", item.p },
            { "basePow", item.basePow },
            { "answer", item.ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rational-powers-negative-fractional",
                    parameters,
                    q,
                    item.ans,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-10-rational-powers",
                    TopicName = "Степень с рациональным показателем",
                    Difficulty = "Сложный",
                    TemplateId = "rational-powers-negative-fractional",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = item.ans,
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var presets = new[]
                {
            new { b1 = 27, p1 = @"\frac{2}{3}", v1 = 9,  b2 = 16, p2 = @"\frac{3}{4}", v2 = 8,  ans = 17 },
            new { b1 = 8,  p1 = @"\frac{4}{3}", v1 = 16, b2 = 81, p2 = @"\frac{1}{4}", v2 = 3,  ans = 19 },
            new { b1 = 32, p1 = @"\frac{3}{5}", v1 = 8,  b2 = 64, p2 = @"\frac{2}{3}", v2 = 16, ans = 24 }
        };

                var item = presets[
                    GetNextSubtypeIndex("alg-10-rat-powers", presets.Length)
                ];

                string q =
                    $"Вычислите значение числового выражения: " +
                    $"${item.b1}^{{{item.p1}}} + {item.b2}^{{{item.p2}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "b1", item.b1 },
            { "p1", item.p1 },
            { "v1", item.v1 },
            { "b2", item.b2 },
            { "p2", item.p2 },
            { "v2", item.v2 },
            { "answer", item.ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rational-powers-sum",
                    parameters,
                    q,
                    item.ans.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-10-rational-powers",
                    TopicName = "Степень с рациональным показателем",
                    Difficulty = "Средний",
                    TemplateId = "rational-powers-sum",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = item.ans.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            var variantsBase = new[]
            {
        new { b = 27, p = @"\frac{2}{3}", basePow = "3^3", ans = 9 },
        new { b = 64, p = @"\frac{1}{3}", basePow = "2^6", ans = 4 },
        new { b = 16, p = @"\frac{3}{4}", basePow = "2^4", ans = 8 },
        new { b = 81, p = @"\frac{1}{2}", basePow = "3^4", ans = 9 },
        new { b = 32, p = @"\frac{2}{5}", basePow = "2^5", ans = 4 }
    };

            var itemBase = variantsBase[
                GetNextSubtypeIndex("alg-10-rat-powers-basic", variantsBase.Length)
            ];

            string basicQuestion =
                $"Вычислите: ${itemBase.b}^{{{itemBase.p}}}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "b", itemBase.b },
        { "p", itemBase.p },
        { "basePow", itemBase.basePow },
        { "answer", itemBase.ans }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "rational-powers-single-eval",
                basicParameters,
                basicQuestion,
                itemBase.ans.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "alg-10-rational-powers",
                TopicName = "Степень с рациональным показателем",
                Difficulty = "Базовый",
                TemplateId = "rational-powers-single-eval",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = itemBase.ans.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 63. ПЕРПЕНДИКУЛЯР И НАКЛОННАЯ (geom-10-perp-theorem-3)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePerpTheorem3Task(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // ----------------------------------------------------------------------
            // СЛОЖНЫЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { H = 12, A = 5,  Ans = 13 },
            new { H = 8,  A = 6,  Ans = 10 },
            new { H = 15, A = 8,  Ans = 17 },
            new { H = 20, A = 21, Ans = 29 },
            new { H = 12, A = 16, Ans = 20 },
            new { H = 9,  A = 12, Ans = 15 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-perp-theorem-3-hard", variants.Length)
                ];

                string q =
                    $"Из вершины $A$ квадрата $ABCD$ со стороной ${v.A}$ см " +
                    $"восставлен перпендикуляр $AK={v.H}$ см к плоскости квадрата. " +
                    "Найдите расстояние от точки $K$ до стороны $BC$.";

                var parameters = new Dictionary<string, object>
        {
            { "H", v.H },
            { "A", v.A },
            { "answer", v.Ans }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "perp-ttp-square-distance",
                    parameters,
                    q,
                    v.Ans.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-10-perp-theorem-3",
                    TopicName = "Перпендикуляр, наклонная и теорема о трех перпендикулярах",
                    Difficulty = "Сложный",
                    TemplateId = "perp-ttp-square-distance",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.Ans.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // СРЕДНИЙ
            // ----------------------------------------------------------------------
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { H = 12, L = 13, D = 5 },
            new { H = 8,  L = 10, D = 6 },
            new { H = 15, L = 17, D = 8 },
            new { H = 20, L = 25, D = 15 },
            new { H = 9,  L = 15, D = 12 },
            new { H = 16, L = 20, D = 12 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-perp-theorem-3-medium", variants.Length)
                ];

                string q =
                    $"Из точки к плоскости проведены перпендикуляр длиной ${v.H}$ см " +
                    $"и наклонная длиной ${v.L}$ см. " +
                    "Найдите длину проекции наклонной.";

                var parameters = new Dictionary<string, object>
        {
            { "H", v.H },
            { "L", v.L },
            { "D", v.D }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "perp-projectile-length-medium",
                    parameters,
                    q,
                    v.D.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "geom-10-perp-theorem-3",
                    TopicName = "Перпендикуляр, наклонная и теорема о трех перпендикулярах",
                    Difficulty = "Средний",
                    TemplateId = "perp-projectile-length-medium",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.D.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // ----------------------------------------------------------------------
            // БАЗОВЫЙ
            // ----------------------------------------------------------------------
            var variantsBase = new[]
            {
        new
        {
            Q = "Из точки к плоскости проведены перпендикуляр и наклонная. " +
                "Как называется отрезок, соединяющий основание перпендикуляра " +
                "с основанием наклонной?",
            A = "проекция наклонной"
        },
        new
        {
            Q = "Как называется отрезок, соединяющий основание перпендикуляра " +
                "с основанием наклонной, проведённых из одной точки к плоскости?",
            A = "проекция наклонной"
        },
        new
        {
            Q = "Из точки $S$ к плоскости $\\alpha$ проведены перпендикуляр $SA$ " +
                "и наклонная $SB$. Как называется отрезок $AB$?",
            A = "проекция наклонной"
        },
        new
        {
            Q = "Из точки вне плоскости проведены перпендикуляр и наклонная. " +
                "Как называется отрезок между их основаниями?",
            A = "проекция наклонной"
        }
    };

            var vBase = variantsBase[
                GetNextSubtypeIndex("geom-10-perp-theorem-3-base", variantsBase.Length)
            ];

            var basicParameters = new Dictionary<string, object>
    {
        { "answer", vBase.A }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "perp-projection-definition",
                basicParameters,
                vBase.Q,
                vBase.A,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "geom-10-perp-theorem-3",
                TopicName = "Перпендикуляр, наклонная и теорема о трех перпендикулярах",
                Difficulty = "Базовый",
                TemplateId = "perp-projection-definition",
                QuestionLatex = vBase.Q,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = vBase.A,
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 64. МНОГОГРАННИКИ: ДИАГОНАЛЬ ПАРАЛЛЕЛЕПИПЕДА (geom-11-polyhedra)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePolyhedraTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = 6;
                int b = 8;
                int h = _rnd.Next(5, 12);

                int area = a * b / 2;
                int volume = area * h;

                string questionFirst =
                    $"Основанием прямой призмы является прямоугольный треугольник " +
                    $"с катетами ${a}$ см и ${b}$ см. Высота призмы равна ${h}$ см. " +
                    "Найдите объём призмы.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "h", h }
        };

                return CreateStructuredModel(
                    "geom-11-polyhedra",
                    "Многогранники",
                    "Сложный",
                    "polyhedra-prism-right-triangle-volume",
                    questionFirst,
                    $"V = {area} * {h}",
                    volume.ToString(),
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int aSide = _rnd.Next(4, 9);
                int h = _rnd.Next(6, 14);
                int area = 4 * aSide * h;

                string questionSecond =
                    $"В правильной четырёхугольной призме сторона основания равна " +
                    $"${aSide}$ см, а боковое ребро — ${h}$ см. " +
                    "Найдите площадь боковой поверхности призмы.";

                var parameters = new Dictionary<string, object>
        {
            { "aSide", aSide },
            { "h", h }
        };

                return CreateStructuredModel(
                    "geom-11-polyhedra",
                    "Многогранники",
                    "Средний",
                    "polyhedra-prism-lateral-surface",
                    questionSecond,
                    $"S_bok = 4 * {aSide} * {h}",
                    area.ToString(),
                    parameters);
            }

            var variants = new[]
            {
        new { A = 2,  B = 3,  C = 6,  Diag = "7" },
        new { A = 3,  B = 4,  C = 12, Diag = "13" },
        new { A = 6,  B = 8,  C = 24, Diag = "26" },
        new { A = 9,  B = 12, C = 20, Diag = "25" },
        new { A = 12, B = 16, C = 20, Diag = "20\\sqrt{2}" },
        new { A = 4,  B = 4,  C = 12, Diag = "4\\sqrt{11}" }
    };

            var v = variants[
                GetNextSubtypeIndex("geom-11-polyhedra-base", variants.Length)];

            int sumSquares = v.A * v.A + v.B * v.B + v.C * v.C;

            string question =
                $"Измерения прямоугольного параллелепипеда равны " +
                $"${v.A}$ см, ${v.B}$ см и ${v.C}$ см. " +
                "Найдите длину диагонали этого параллелепипеда.";

            var baseParameters = new Dictionary<string, object>
    {
        { "A", v.A },
        { "B", v.B },
        { "C", v.C }
    };

            return CreateStructuredModel(
                "geom-11-polyhedra",
                "Многогранники",
                "Базовый",
                "polyhedra-parallelepiped-diagonal",
                question,
                $"d^2 = {sumSquares}",
                v.Diag,
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 65. ПОРЯДОК ВЫЧИСЛЕНИЙ (math-05-nat-ops)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateNatOpsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int sub = _rnd.Next(5, 15);
                int div = new[] { 2, 3, 4 }[_rnd.Next(3)];
                int add = _rnd.Next(6, 20);
                int mult = new[] { 2, 3, 5 }[_rnd.Next(3)];
                int step2 = _rnd.Next(4, 15);

                int answer = step2 * div + sub;
                int finalRes = (step2 + add) * mult;

                string q =
                    $"Задумали натуральное число. Из него вычли ${sub}$, " +
                    $"результат разделили на ${div}$, затем прибавили ${add}$ " +
                    $"и результат умножили на ${mult}$. В итоге получили ${finalRes}$. " +
                    "Какое число было задумано?";

                var parameters = new Dictionary<string, object>
        {
            { "sub", sub },
            { "div", div },
            { "add", add },
            { "mult", mult },
            { "step2", step2 },
            { "finalRes", finalRes },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "nat-ops-reverse-guess",
                    parameters,
                    q,
                    answer.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-nat-ops",
                    TopicName = "Натуральные числа: действия и порядок вычислений",
                    Difficulty = "Сложный",
                    TemplateId = "nat-ops-reverse-guess",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int divisor = _rnd.Next(12, 35);
                int quotient = _rnd.Next(15, 45);
                int dividend = divisor * quotient;

                int a = _rnd.Next(12, 40);
                int b = _rnd.Next(5, 15);

                int product = a * b;
                int answer = quotient + product;

                string q =
                    $"Вычислите значение числового выражения: " +
                    $"${dividend} : {divisor} + {a} \\cdot {b}$.";

                var parameters = new Dictionary<string, object>
        {
            { "dividend", dividend },
            { "divisor", divisor },
            { "a", a },
            { "b", b },
            { "quotient", quotient },
            { "product", product },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "nat-ops-order-brackets",
                    parameters,
                    q,
                    answer.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-nat-ops",
                    TopicName = "Натуральные числа: действия и порядок вычислений",
                    Difficulty = "Средний",
                    TemplateId = "nat-ops-order-brackets",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // БАЗОВЫЙ
            int variant = GetNextSubtypeIndex(
                "math-05-nat-ops-easy",
                2
            );

            if (variant == 0)
            {
                int roundSum = _rnd.Next(2, 8) * 100;
                int a1 = _rnd.Next(25, roundSum - 25);
                int a2 = roundSum - a1;
                int mid = _rnd.Next(110, 450);

                int answer = roundSum + mid;

                string q =
                    $"Вычислите наиболее удобным способом: " +
                    $"${a1} + {mid} + {a2}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a1", a1 },
            { "a2", a2 },
            { "mid", mid },
            { "roundSum", roundSum },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "nat-ops-assoc-addition",
                    parameters,
                    q,
                    answer.ToString(),
                    "Базовый"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-nat-ops",
                    TopicName = "Натуральные числа: действия и порядок вычислений",
                    Difficulty = "Базовый",
                    TemplateId = "nat-ops-assoc-addition",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            int k = new[] { 2, 4, 8 }[_rnd.Next(3)];
            int partner = k == 2 ? 5 : k == 4 ? 25 : 125;
            int midMul = _rnd.Next(3, 19);

            int roundProd = k * partner;
            int answerMul = midMul * roundProd;

            string multiplyQuestion =
                $"Вычислите наиболее рациональным способом: " +
                $"${k} \\cdot {midMul} \\cdot {partner}$.";

            var multiplyParameters = new Dictionary<string, object>
    {
        { "k", k },
        { "partner", partner },
        { "mid", midMul },
        { "roundProd", roundProd },
        { "answer", answerMul }
    };

            var multiplyStructuredSol = SolutionEngine.BuildSolution(
                "nat-ops-assoc-multiplication",
                multiplyParameters,
                multiplyQuestion,
                answerMul.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-05-nat-ops",
                TopicName = "Натуральные числа: действия и порядок вычислений",
                Difficulty = "Базовый",
                TemplateId = "nat-ops-assoc-multiplication",
                QuestionLatex = multiplyQuestion,
                SolutionLatex = multiplyStructuredSol.ToFormattedLatexString(),
                AnswerLatex = multiplyStructuredSol.FinalAnswerLatex,
                AnswerPlain = multiplyStructuredSol.FinalAnswerPlain,
                EquationPlain = answerMul.ToString(),
                StructuredSolution = multiplyStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 66. ОКРУГЛЕНИЕ ЧИСЕЛ (math-05-rounding)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRoundingTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int targetThousands = _rnd.Next(15, 80);
                int answer = targetThousands * 1000 - 500;

                string q =
                    $"Назовите наименьшее натуральное число, при округлении которого " +
                    $"до тысяч получается ${targetThousands}\\,000$.";

                var parameters = new Dictionary<string, object>
        {
            { "targetThousands", targetThousands },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rounding-reverse-bounds",
                    parameters,
                    q,
                    answer.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-rounding",
                    TopicName = "Округление натуральных чисел и оценка",
                    Difficulty = "Сложный",
                    TemplateId = "rounding-reverse-bounds",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int baseTenThousands = _rnd.Next(1, 8);
                int number =
                    baseTenThousands * 10000 +
                    9 * 1000 +
                    _rnd.Next(5, 10) * 100 +
                    _rnd.Next(10, 99);

                int rounded = (baseTenThousands + 1) * 10000;

                string q =
                    $"Округлите число ${number}$ до десятков тысяч.";

                var parameters = new Dictionary<string, object>
        {
            { "number", number },
            { "answer", rounded }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rounding-cascade-nines",
                    parameters,
                    q,
                    rounded.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-05-rounding",
                    TopicName = "Округление натуральных чисел и оценка",
                    Difficulty = "Средний",
                    TemplateId = "rounding-cascade-nines",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = rounded.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            int hundreds = _rnd.Next(1, 9);
            int tens = _rnd.Next(1, 9);
            int units = _rnd.Next(1, 9);

            int numberBase = hundreds * 100 + tens * 10 + units;
            int answerBase =
                tens >= 5
                    ? (hundreds + 1) * 100
                    : hundreds * 100;

            string basicQuestion =
                $"Округлите число ${numberBase}$ до сотен.";

            var basicParameters = new Dictionary<string, object>
    {
        { "number", numberBase },
        { "tens", tens },
        { "answer", answerBase }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "rounding-direct-hundreds",
                basicParameters,
                basicQuestion,
                answerBase.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-05-rounding",
                TopicName = "Округление натуральных чисел и оценка",
                Difficulty = "Базовый",
                TemplateId = "rounding-direct-hundreds",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 67. РАЦИОНАЛЬНЫЕ ЧИСЛА (math-06-rational-ops)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRationalOpsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(15, 45);
                int b = new[] { 2, 3 }[_rnd.Next(2)];

                int module = a;
                int cube = -(b * b * b);
                int answer = module - cube;

                string q =
                    $"Вычислите значение выражения: " +
                    $"$|-{a}| - (-{b})^3$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "module", module },
            { "cube", cube },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rational-ops-module-and-cube",
                    parameters,
                    q,
                    answer.ToString(),
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-rational-ops",
                    TopicName = "Рациональные числа: модуль, сравнение и 4 действия",
                    Difficulty = "Сложный",
                    TemplateId = "rational-ops-module-and-cube",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(3, 9);
                int b = _rnd.Next(4, 8);
                int d = _rnd.Next(2, 6);
                int c = d * _rnd.Next(3, 9);

                int product = a * b;
                int quotient = -(c / d);
                int answer = product - quotient;

                string q =
                    $"Вычислите значение выражения: " +
                    $"$(-{a}) \\cdot (-{b}) - {c} : (-{d})$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "d", d },
            { "product", product },
            { "quotient", quotient },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "rational-ops-mult-div-signs",
                    parameters,
                    q,
                    answer.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-rational-ops",
                    TopicName = "Рациональные числа: модуль, сравнение и 4 действия",
                    Difficulty = "Средний",
                    TemplateId = "rational-ops-mult-div-signs",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            int x1 = _rnd.Next(15, 55);
            int x2 = _rnd.Next(12, 45);
            int answerBase = -x1 - x2;

            string basicQuestion =
                $"Вычислите: $-{x1} + (-{x2})$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "x1", x1 },
        { "x2", x2 },
        { "answer", answerBase }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "rational-ops-add-negatives",
                basicParameters,
                basicQuestion,
                answerBase.ToString(),
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-06-rational-ops",
                TopicName = "Рациональные числа: модуль, сравнение и 4 действия",
                Difficulty = "Базовый",
                TemplateId = "rational-ops-add-negatives",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 68. СОВМЕСТНЫЕ ДЕЙСТВИЯ С ДРОБЯМИ (math-06-fract-mixed-ops)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateFractMixedOpsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { DecimalText = "0{,}6", Multiplier = 5, Numerator = "3", Denominator = "1{,}5", Answer = "2" },
            new { DecimalText = "0{,}9", Multiplier = 5, Numerator = "4{,}5", Denominator = "1{,}5", Answer = "3" },
            new { DecimalText = "1{,}2", Multiplier = 5, Numerator = "6", Denominator = "1{,}5", Answer = "4" },
            new { DecimalText = "1{,}5", Multiplier = 5, Numerator = "7{,}5", Denominator = "1{,}5", Answer = "5" },
            new { DecimalText = "1{,}8", Multiplier = 5, Numerator = "9", Denominator = "1{,}5", Answer = "6" },
            new { DecimalText = "2{,}1", Multiplier = 5, Numerator = "10{,}5", Denominator = "1{,}5", Answer = "7" }
        };

                var v = variants[
                    GetNextSubtypeIndex(
                        "math-06-fract-mixed-ops-hard",
                        variants.Length)
                ];

                string q =
                    $"Вычислите значение дробного выражения: " +
                    $"$\\frac{{{v.DecimalText}\\cdot{v.Multiplier}}}" +
                    $"{{\\frac{{1}}{{2}}+1}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "decimalText", v.DecimalText },
            { "multiplier", v.Multiplier },
            { "numerator", v.Numerator },
            { "denominator", v.Denominator },
            { "answer", v.Answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "fract-mixed-multi-tier",
                    parameters,
                    q,
                    v.Answer,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-fract-mixed-ops",
                    TopicName = "Совместные действия с обыкновенными и десятичными дробями",
                    Difficulty = "Сложный",
                    TemplateId = "fract-mixed-multi-tier",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = v.Answer,
                    StructuredSolution = structuredSol
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int multInt = _rnd.Next(2, 5);
                double dec = 0.5 * multInt;
                int answer = (int)(dec * 2);

                string decimalText =
                    dec.ToString(
                        "0.0",
                        System.Globalization.CultureInfo.InvariantCulture);

                string q =
                    $"Вычислите значение выражения: " +
                    $"${decimalText} \\cdot " +
                    $"\\left(\\frac{{2}}{{3}}+\\frac{{4}}{{3}}\\right)$.";

                var parameters = new Dictionary<string, object>
        {
            { "decimalText", decimalText },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "fract-mixed-bracket-convert",
                    parameters,
                    q,
                    answer.ToString(),
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "math-06-fract-mixed-ops",
                    TopicName = "Совместные действия с обыкновенными и десятичными дробями",
                    Difficulty = "Средний",
                    TemplateId = "fract-mixed-bracket-convert",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = structuredSol
                };
            }

            var presets = new[]
            {
        new { dec = 1.5, fText = @"\frac{1}{4}", fVal = "0.25", ans = "1.75" },
        new { dec = 3.2, fText = @"\frac{1}{2}", fVal = "0.50", ans = "3.7" },
        new { dec = 2.1, fText = @"\frac{3}{4}", fVal = "0.75", ans = "2.85" },
        new { dec = 4.4, fText = @"\frac{2}{5}", fVal = "0.40", ans = "4.8" }
    };

            int pIdx = GetNextSubtypeIndex(
                "math-06-fract-mixed-base",
                presets.Length
            );

            var p = presets[pIdx];

            string basicDecimal =
                p.dec.ToString(
                    "0.0",
                    System.Globalization.CultureInfo.InvariantCulture);

            string basicQuestion =
                $"Вычислите значение выражения: ${basicDecimal} + {p.fText}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "decimalText", basicDecimal },
        { "fractionText", p.fText },
        { "fractionValue", p.fVal },
        { "answer", p.ans }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "fract-mixed-simple-add",
                basicParameters,
                basicQuestion,
                p.ans,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "math-06-fract-mixed-ops",
                TopicName = "Совместные действия с обыкновенными и десятичными дробями",
                Difficulty = "Базовый",
                TemplateId = "fract-mixed-simple-add",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = p.ans,
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 69. ОДНОЧЛЕНЫ И МНОГОЧЛЕНЫ (alg-07-monomials-poly)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateMonomialsPolyTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            // СЛОЖНЫЙ
            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int coefficient = 2;
                int power = _rnd.Next(2, 4);
                int denominatorCoefficient = 2;
                int denominatorPower = _rnd.Next(1, 3);

                int answerCoefficient =
                    (int)Math.Pow(-coefficient, 3) / denominatorCoefficient;

                int answerPower =
                    3 * power - denominatorPower;

                string answer =
                    $"{answerCoefficient}x^{{{answerPower}}}";

                string q =
                    $"Упростите выражение: " +
                    $"$\\frac{{(-{coefficient}x^{{{power}}})^3}}" +
                    $"{{{denominatorCoefficient}x^{{{denominatorPower}}}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "coefficient", coefficient },
            { "power", power },
            { "denominatorCoefficient", denominatorCoefficient },
            { "denominatorPower", denominatorPower },
            { "answerCoefficient", answerCoefficient },
            { "answerPower", answerPower },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "monom-cube-division",
                    parameters,
                    q,
                    answer,
                    "Сложный"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-monomials-poly",
                    TopicName = "Одночлены и многочлены",
                    Difficulty = "Сложный",
                    TemplateId = "monom-cube-division",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer,
                    StructuredSolution = structuredSol
                };
            }

            // СРЕДНИЙ
            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(2, 5);
                int b = _rnd.Next(2, 6);
                int c = _rnd.Next(3, 9);

                string answer =
                    $"{a * b}x^3 - {a * c}x";

                string q =
                    $"Выполните умножение и приведите к стандартному виду: " +
                    $"${a}x({b}x^2 - {c})$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "answer", answer }
        };

                var structuredSol = SolutionEngine.BuildSolution(
                    "poly-monom-times-binom",
                    parameters,
                    q,
                    answer,
                    "Средний"
                );

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-monomials-poly",
                    TopicName = "Одночлены и многочлены",
                    Difficulty = "Средний",
                    TemplateId = "poly-monom-times-binom",
                    QuestionLatex = q,
                    SolutionLatex = structuredSol.ToFormattedLatexString(),
                    AnswerLatex = structuredSol.FinalAnswerLatex,
                    AnswerPlain = structuredSol.FinalAnswerPlain,
                    EquationPlain = answer,
                    StructuredSolution = structuredSol
                };
            }

            // БАЗОВЫЙ
            int a1 = _rnd.Next(3, 8);
            int a2 = _rnd.Next(2, 6);
            int b1 = _rnd.Next(2, 7);
            int b2 = _rnd.Next(3, 8);

            int aResult = a1 - a2;
            int bResult = b1 + b2;

            string answerBase =
                $"{aResult}a + {bResult}b";

            string basicQuestion =
                $"Приведите подобные слагаемые в многочлене: " +
                $"${a1}a + {b1}b - {a2}a + {b2}b$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a1", a1 },
        { "a2", a2 },
        { "b1", b1 },
        { "b2", b2 },
        { "answer", answerBase }
    };

            var basicStructuredSol = SolutionEngine.BuildSolution(
                "poly-combine-like-terms",
                basicParameters,
                basicQuestion,
                answerBase,
                "Базовый"
            );

            return new GeneratedMathModel
            {
                TopicId = "alg-07-monomials-poly",
                TopicName = "Одночлены и многочлены",
                Difficulty = "Базовый",
                TemplateId = "poly-combine-like-terms",
                QuestionLatex = basicQuestion,
                SolutionLatex = basicStructuredSol.ToFormattedLatexString(),
                AnswerLatex = basicStructuredSol.FinalAnswerLatex,
                AnswerPlain = basicStructuredSol.FinalAnswerPlain,
                EquationPlain = answerBase,
                StructuredSolution = basicStructuredSol
            };
        }

        // ----------------------------------------------------------------------
        // 70. ЧИСЛОВЫЕ ПРОМЕЖУТКИ (alg-08-intervals)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateIntervalsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            const string topicId = "alg-08-intervals";
            const string topicName = "Действительные числа и числовые промежутки";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(-6, -2);
                int b = _rnd.Next(2, 6);

                // c всегда строго меньше b, поэтому пересечение не пустое.
                int c = _rnd.Next(-1, 2);
                int d = b + _rnd.Next(2, 5);
                int count = b - c;

                string answer = count.ToString();
                string question =
                    $"Сколько целых чисел принадлежит пересечению промежутков " +
                    $"$[{a}; {b})$ и $[{c}; {d}]$?";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "d", d },
            { "count", count },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "intervals-count-integers",
                    question,
                    answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(-7, -2);
                int b = _rnd.Next(3, 7);
                int c = _rnd.Next(0, 3);
                int d = b + _rnd.Next(2, 5);

                string answer = $"[{c}; {b})";
                string question =
                    $"Найдите пересечение числовых промежутков " +
                    $"$[{a}; {b})$ и $[{c}; {d}]$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "d", d },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "intervals-intersection",
                    question,
                    answer,
                    parameters);
            }

            int left = _rnd.Next(-5, 0);
            int right = _rnd.Next(1, 6);

            string inequality = $"{left} \\le x \\le {right}";
            string answerBasic = $"[{left}; {right}]";
            string questionBasic =
                $"Запишите в виде числового промежутка множество решений " +
                $"двойного неравенства: ${inequality}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "left", left },
        { "right", right },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "intervals-from-inequality",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 71. СТАНДАРТНЫЙ ВИД ЧИСЛА (alg-08-integer-powers)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateIntegerPowersTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            const string topicId = "alg-08-integer-powers";
            const string topicName = "Степень с целым показателем и стандартный вид числа";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int p1 = _rnd.Next(2, 5);
                int p2 = _rnd.Next(1, 3);
                int answerValue = (int)Math.Pow(2, p1);

                string answer = answerValue.ToString();
                string question =
                    $"Вычислите значение выражения: " +
                    $"$2^{{-{p2}}} \\cdot 2^{{{p1 + p2}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "p1", p1 },
            { "p2", p2 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "integer-powers-negative-product",
                    question,
                    answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int numerator = 1;
                int denominator = new[] { 2, 3, 4, 5 }[_rnd.Next(4)];
                int power = new[] { 2, 3 }[_rnd.Next(2)];
                int answerValue = (int)Math.Pow(denominator, power);

                string answer = answerValue.ToString();
                string question =
                    $"Вычислите: " +
                    $"$\\left(\\frac{{{numerator}}}{{{denominator}}}\\right)^{{-{power}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "numerator", numerator },
            { "denominator", denominator },
            { "power", power },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "integer-powers-fraction-negative",
                    question,
                    answer,
                    parameters);
            }

            int coefficient = _rnd.Next(2, 9);
            int exponent = _rnd.Next(3, 6);
            int number = coefficient * (int)Math.Pow(10, exponent);
            string answerBasic = $"{coefficient} \\cdot 10^{{{exponent}}}";

            string questionBasic =
                $"Запишите число ${number}$ в стандартном виде.";

            var basicParameters = new Dictionary<string, object>
    {
        { "number", number },
        { "coefficient", coefficient },
        { "exponent", exponent },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "integer-powers-standard-form",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 72. СИСТЕМЫ НЕЛИНЕЙНЫХ УРАВНЕНИЙ (alg-09-nonlinear-systems)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateNonlinearSystem(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            const string topicId = "alg-09-nonlinear-systems";
            const string topicName = "Системы нелинейных уравнений";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x1 = _rnd.Next(1, 4);
                int x2 = _rnd.Next(x1 + 1, 6);

                int sum = x1 + x2;
                int product = x1 * x2;
                int sumSquares = x1 * x1 + x2 * x2;

                string answer = $"({x1}; {x2}); ({x2}; {x1})";
                string eq1 = $"x^2 + y^2 = {sumSquares}";
                string eq2 = $"x + y = {sum}";

                string question =
                    $"Решите систему нелинейных уравнений: " +
                    $"$\\begin{{cases}} {eq1} \\\\ {eq2} \\end{{cases}}$";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "sum", sum },
            { "product", product },
            { "sumSquares", sumSquares },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "nonlinear-system-circle-line",
                    question,
                    answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x1 = _rnd.Next(1, 5);
                int x2 = _rnd.Next(x1 + 1, 7);

                int sum = x1 + x2;
                int product = x1 * x2;

                string answer = $"({x1}; {x2}); ({x2}; {x1})";
                string question =
                    $"Решите систему уравнений: " +
                    $"$\\begin{{cases}} x + y = {sum} \\\\ xy = {product} \\end{{cases}}$";

                var parameters = new Dictionary<string, object>
        {
            { "x1", x1 },
            { "x2", x2 },
            { "sum", sum },
            { "product", product },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "nonlinear-system-vieta",
                    question,
                    answer,
                    parameters);
            }

            int k = _rnd.Next(2, 6);
            string answerBasic = $"(0; 0); ({k}; {k * k})";

            string questionBasic =
                $"Решите систему уравнений: " +
                $"$\\begin{{cases}} y = x^2 \\\\ y = {k}x \\end{{cases}}$";

            var basicParameters = new Dictionary<string, object>
    {
        { "k", k },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "nonlinear-system-parabola-line",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 73. ТРИГОНОМЕТРИЯ ТУПЫХ УГЛОВ (geom-09-trig-basic)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTrigBasicTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            const string topicId = "geom-09-trig-basic";
            const string topicName = "Тригонометрические функции углов от 0° до 180°";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                Sin = "\\frac{3}{5}",
                Mult = 5,
                Cos = "-\\frac{4}{5}",
                Answer = "-4"
            },
            new
            {
                Sin = "\\frac{5}{13}",
                Mult = 13,
                Cos = "-\\frac{12}{13}",
                Answer = "-12"
            },
            new
            {
                Sin = "\\frac{8}{17}",
                Mult = 17,
                Cos = "-\\frac{15}{17}",
                Answer = "-15"
            },
            new
            {
                Sin = "\\frac{7}{25}",
                Mult = 25,
                Cos = "-\\frac{24}{25}",
                Answer = "-24"
            },
            new
            {
                Sin = "\\frac{9}{41}",
                Mult = 41,
                Cos = "-\\frac{40}{41}",
                Answer = "-40"
            },
            new
            {
                Sin = "\\frac{20}{29}",
                Mult = 29,
                Cos = "-\\frac{21}{29}",
                Answer = "-21"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-09-trig-basic-hard", variants.Length)];

                string question =
                    $"Угол $\\alpha$ — тупой, причем $\\sin\\alpha = {v.Sin}$. " +
                    $"Найдите значение выражения ${v.Mult}\\cos\\alpha$.";

                var parameters = new Dictionary<string, object>
        {
            { "sin", v.Sin },
            { "multiplier", v.Mult },
            { "cos", v.Cos },
            { "answer", v.Answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "trig-basic-obtuse-cos-from-sin",
                    question,
                    v.Answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var presets = new[]
                {
            new
            {
                Q = "\\sin 150^\\circ + \\cos 120^\\circ",
                A = "0",
                Sol = "\\sin(180^\\circ-30^\\circ)+\\cos(180^\\circ-60^\\circ)=" +
                      "\\frac{1}{2}-\\frac{1}{2}=0"
            },
            new
            {
                Q = "\\cos 120^\\circ - \\sin 150^\\circ",
                A = "-1",
                Sol = "-\\frac{1}{2}-\\frac{1}{2}=-1"
            },
            new
            {
                Q = "2\\cos 120^\\circ + 1",
                A = "0",
                Sol = "2\\cdot\\left(-\\frac{1}{2}\\right)+1=0"
            }
        };

                var p = presets[
                    GetNextSubtypeIndex("geom-09-trig-presets", presets.Length)];

                string question =
                    $"Вычислите точное значение выражения: ${p.Q}$.";

                var parameters = new Dictionary<string, object>
        {
            { "expression", p.Q },
            { "reduction", p.Sol },
            { "answer", p.A }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "trig-basic-reduction-formulas",
                    question,
                    p.A,
                    parameters);
            }

            var baseVariants = new[]
            {
        new
        {
            Q = "2\\sin 30^\\circ + \\cos 0^\\circ",
            A = "2",
            Sol = "\\sin30^\\circ=\\frac12,\\ \\cos0^\\circ=1;\\newline " +
                  "2\\cdot\\frac12+1=2"
        },
        new
        {
            Q = "\\sin 30^\\circ + \\cos 60^\\circ",
            A = "1",
            Sol = "\\sin30^\\circ=\\frac12,\\ \\cos60^\\circ=\\frac12;\\newline " +
                  "\\frac12+\\frac12=1"
        },
        new
        {
            Q = "\\cos 60^\\circ + \\sin 90^\\circ",
            A = "\\frac32",
            Sol = "\\cos60^\\circ=\\frac12,\\ \\sin90^\\circ=1;\\newline " +
                  "\\frac12+1=\\frac32"
        },
        new
        {
            Q = "2\\cos 60^\\circ - \\sin 30^\\circ",
            A = "\\frac12",
            Sol = "2\\cdot\\frac12-\\frac12=\\frac12"
        },
        new
        {
            Q = "\\sin 90^\\circ - \\cos 0^\\circ",
            A = "0",
            Sol = "1-1=0"
        },
        new
        {
            Q = "\\cos 0^\\circ + \\sin 0^\\circ",
            A = "1",
            Sol = "1+0=1"
        }
    };

            var vBase = baseVariants[
                GetNextSubtypeIndex("geom-09-trig-basic-base", baseVariants.Length)];

            string questionBasic = $"Вычислите: ${vBase.Q}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "expression", vBase.Q },
        { "evaluation", vBase.Sol },
        { "answer", vBase.A }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "trig-basic-table-angle",
                questionBasic,
                vBase.A,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 74. ИССЛЕДОВАНИЕ ФУНКЦИИ (alg-10-func-analysis-deriv)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateFuncAnalysisDerivTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            const string topicId = "alg-10-func-analysis-deriv";
            const string topicName = "Применение производной к исследованию функций";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r = _rnd.Next(1, 4);
                int coefficient = 3 * r * r;
                int answerValue = r;

                string answer = answerValue.ToString();
                string question =
                    $"Найдите абсциссу точки локального минимума функции: " +
                    $"$y = x^3 - {coefficient}x + 10$.";

                var parameters = new Dictionary<string, object>
        {
            { "r", r },
            { "coefficient", coefficient },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Сложный",
                    "func-analysis-find-min",
                    question,
                    answer,
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int r = _rnd.Next(1, 4);
                int coefficient = 3 * r * r;
                int answerValue = -r;

                string answer = answerValue.ToString();
                string question =
                    $"Найдите абсциссу точки локального максимума функции: " +
                    $"$y = x^3 - {coefficient}x + 5$.";

                var parameters = new Dictionary<string, object>
        {
            { "r", r },
            { "coefficient", coefficient },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId,
                    topicName,
                    "Средний",
                    "func-analysis-find-max",
                    question,
                    answer,
                    parameters);
            }

            int b = _rnd.Next(2, 8) * 2;
            int criticalPoint = b / 2;

            string answerBasic = criticalPoint.ToString();
            string questionBasic =
                $"Найдите абсциссу критической точки функции: " +
                $"$y = x^2 - {b}x + 7$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "b", b },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId,
                topicName,
                "Базовый",
                "func-analysis-critical-point",
                questionBasic,
                answerBasic,
                basicParameters);
        }

        // ----------------------------------------------------------------------
        // 75. ЛОГАРИФМИЧЕСКАЯ ФУНКЦИЯ (alg-11-log-func)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLogFunctionDomainTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "alg-11-log-func";
            const string topicName = "Логарифмическая функция, ее свойства и график";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r1 = _rnd.Next(1, 4);
                int r2 = _rnd.Next(r1 + 2, 7);
                int sum = r1 + r2;
                int product = r1 * r2;

                string answer = $"(-\\infty; {r1}) \\cup ({r2}; +\\infty)";
                string question =
                    $"Найдите область определения функции: " +
                    $"$y = \\lg(x^2 - {sum}x + {product})$.";

                var parameters = new Dictionary<string, object>
        {
            { "r1", r1 },
            { "r2", r2 },
            { "S", sum },
            { "P", product },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "log-func-domain-quadratic",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = _rnd.Next(2, 6);
                int bound = _rnd.Next(3, 8);
                int b = k * bound;

                string answer = $"(-\\infty; {bound})";
                string question =
                    $"Найдите область определения функции: " +
                    $"$y = \\log_3({b} - {k}x)$.";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "b", b },
            { "bound", bound },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "log-func-domain-linear",
                    question, answer, parameters);
            }

            int cBase = _rnd.Next(2, 9);
            string answerBasic = $"({cBase}; +\\infty)";
            string questionBasic =
                $"Найдите область определения функции: " +
                $"$y = \\log_2(x - {cBase})$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "cBase", cBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "log-func-domain-simple",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 76. ТЕЛА ВРАЩЕНИЯ: ЦИЛИНДР (geom-11-revolution-bodies)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateRevolutionBodiesTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "geom-11-revolution-bodies";
            const string topicName = "Тела вращения (цилиндр, конус, шар и сфера)";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { R = 5,  Dist = 3,  HalfChord = 4,  H = 10 },
            new { R = 10, Dist = 6,  HalfChord = 8,  H = 7  },
            new { R = 13, Dist = 5,  HalfChord = 12, H = 8  },
            new { R = 17, Dist = 8,  HalfChord = 15, H = 6  },
            new { R = 25, Dist = 7,  HalfChord = 24, H = 9  },
            new { R = 26, Dist = 10, HalfChord = 24, H = 11 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-11-revolution-bodies-hard", variants.Length)];

                int chord = 2 * v.HalfChord;
                int area = chord * v.H;

                string answer = area.ToString();
                string question =
                    $"Высота цилиндра равна ${v.H}$ см, а радиус основания — ${v.R}$ см. " +
                    $"Параллельно оси цилиндра проведено сечение на расстоянии " +
                    $"${v.Dist}$ см от оси. Найдите площадь этого сечения.";

                var parameters = new Dictionary<string, object>
        {
            { "R", v.R },
            { "Dist", v.Dist },
            { "HalfChord", v.HalfChord },
            { "H", v.H },
            { "chord", chord },
            { "area", area },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "revolution-cylinder-parallel-section",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { R = 6,  H = 8,  L = 10 },
            new { R = 5,  H = 12, L = 13 },
            new { R = 8,  H = 15, L = 17 },
            new { R = 12, H = 16, L = 20 },
            new { R = 7,  H = 24, L = 25 },
            new { R = 9,  H = 12, L = 15 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-11-revolution-bodies-medium", variants.Length)];

                string answer = v.L.ToString();
                string question =
                    $"Радиус основания конуса равен ${v.R}$ см, " +
                    $"а его высота равна ${v.H}$ см. Найдите длину образующей конуса.";

                var parameters = new Dictionary<string, object>
        {
            { "R", v.R },
            { "H", v.H },
            { "L", v.L },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "revolution-cone-generatrix",
                    question, answer, parameters);
            }

            int radius = _rnd.Next(2, 6);
            int diameter = 2 * radius;
            int squareArea = diameter * diameter;

            string answerBasic = radius.ToString();
            string questionBasic =
                $"Осевым сечением цилиндра является квадрат, площадь которого " +
                $"равна ${squareArea}$ см$^2$. Найдите радиус основания цилиндра.";

            var basicParameters = new Dictionary<string, object>
    {
        { "rBase", radius },
        { "sideBase", diameter },
        { "sSquare", squareArea },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "revolution-cylinder-axis-section",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 77. ЗАДАЧИ НА СУММУ И РАЗНОСТЬ (math-05-word-sum-diff-parts)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSumDiffPartsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-word-sum-diff-parts";
            const string topicName = "Текстовые задачи: на части, на сумму и разность";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int finalEach = _rnd.Next(35, 75);
                int transfer = _rnd.Next(8, 20);
                int inFirst = finalEach + transfer;
                int total = 2 * finalEach;

                string answer = inFirst.ToString();
                string question =
                    $"В двух ящиках было всего ${total}$ кг чая. " +
                    $"Когда из первого ящика переложили во второй ${transfer}$ кг, " +
                    $"в обоих ящиках чая стало поровну. " +
                    $"Сколько килограммов чая было в первом ящике первоначально?";

                var parameters = new Dictionary<string, object>
        {
            { "finalEach", finalEach },
            { "transfer", transfer },
            { "inFirst", inFirst },
            { "total", total },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "word-parts-transfer-equal",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = _rnd.Next(3, 7);
                int part = _rnd.Next(12, 35);
                int total = (k + 1) * part;
                int bigger = k * part;

                string answer = bigger.ToString();
                string question =
                    $"В двух рулонах ткани всего ${total}$ м ткани, причем " +
                    $"в первом рулоне в ${k}$ раз больше ткани, чем во втором. " +
                    $"Сколько метров ткани в первом рулоне?";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "part", part },
            { "total", total },
            { "bigger", bigger },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "word-parts-multiple-times",
                    question, answer, parameters);
            }

            int delta = _rnd.Next(4, 16) * 2;
            int secondBox = _rnd.Next(15, 45);
            int sumVal = 2 * secondBox + delta;

            string answerBasic = secondBox.ToString();
            string questionBasic =
                $"В двух корзинах всего ${sumVal}$ яблок, причем в первой корзине " +
                $"на ${delta}$ яблок больше, чем во второй. " +
                $"Сколько яблок во второй корзине?";

            var basicParameters = new Dictionary<string, object>
    {
        { "delta", delta },
        { "secondBox", secondBox },
        { "sumVal", sumVal },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "word-parts-sum-diff-direct",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 78. ФОРМУЛЫ ДВИЖЕНИЯ (math-05-motion-formulas)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateMotionFormulasTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-motion-formulas";
            const string topicName = "Формулы движения";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int boatSpeed = _rnd.Next(14, 24);
                int riverSpeed = _rnd.Next(2, 5);
                int time = _rnd.Next(2, 5);

                int upstreamSpeed = boatSpeed - riverSpeed;
                int distance = upstreamSpeed * time;

                string answer = distance.ToString();
                string question =
                    $"Собственная скорость катера равна ${boatSpeed}$ км/ч, " +
                    $"а скорость течения реки равна ${riverSpeed}$ км/ч. " +
                    $"Какое расстояние пройдет катер против течения реки за ${time}$ ч?";

                var parameters = new Dictionary<string, object>
        {
            { "vBoat", boatSpeed },
            { "vRiver", riverSpeed },
            { "t", time },
            { "vUp", upstreamSpeed },
            { "sUp", distance },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "motion-river-upstream",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int v1 = _rnd.Next(11, 19) * 5;
                int v2 = _rnd.Next(13, 21) * 5;
                int time = _rnd.Next(2, 5);
                int distance = (v1 + v2) * time;

                string answer = distance.ToString();
                string question =
                    $"Из двух городов навстречу друг другу одновременно выехали " +
                    $"два автомобиля со скоростями ${v1}$ км/ч и ${v2}$ км/ч " +
                    $"и встретились через ${time}$ ч. Найдите расстояние между городами.";

                var parameters = new Dictionary<string, object>
        {
            { "v1", v1 },
            { "v2", v2 },
            { "t", time },
            { "sTotal", distance },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "motion-towards-each-other",
                    question, answer, parameters);
            }

            int speed = _rnd.Next(12, 22) * 5;
            int travelTime = _rnd.Next(3, 7);
            int dist = speed * travelTime;

            string answerBasic = speed.ToString();
            string questionBasic =
                $"Поезд прошел расстояние ${dist}$ км за ${travelTime}$ ч " +
                $"с постоянной скоростью. С какой скоростью двигался поезд?";

            var basicParameters = new Dictionary<string, object>
    {
        { "dist", dist },
        { "time", travelTime },
        { "speed", speed },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "motion-single-object-direct",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 79. ДЕСЯТИЧНЫЕ ДРОБИ: СЛОЖЕНИЕ И ВЫЧИТАНИЕ (math-06-dec-ops)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateDecOpsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-dec-ops";
            const string topicName =
                "Десятичные дроби: сравнение, округление, сложение и вычитание";

            var culture = System.Globalization.CultureInfo.InvariantCulture;

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int whole = _rnd.Next(10, 35);
                int thousandths = _rnd.Next(125, 875);

                decimal subValue =
                    thousandths / 1000m + _rnd.Next(1, whole - 2);

                decimal result = decimal.Round(whole - subValue, 3);

                string subText = subValue.ToString(culture);
                string subAligned = subValue.ToString("0.000", culture);
                string answer = result.ToString(culture);

                string question =
                    $"Вычислите значение разности: ${whole} - {subText}$.";

                var parameters = new Dictionary<string, object>
        {
            { "whole", whole },
            { "subVal", subText },
            { "subValAligned", subAligned },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "dec-ops-sub-from-integer",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                decimal a = _rnd.Next(25, 75) / 10m;
                decimal b = _rnd.Next(12, 45) / 10m;
                decimal c = _rnd.Next(15, 35) / 10m;

                decimal inner = b - c;
                decimal result = a - inner;

                string aText = a.ToString(culture);
                string bText = b.ToString(culture);
                string cText = c.ToString(culture);
                string innerText = inner.ToString(culture);
                string answer = result.ToString(culture);

                string question =
                    $"Вычислите: ${aText} - ({bText} - {cText})$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", aText },
            { "b", bText },
            { "c", cText },
            { "inner", innerText },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "dec-ops-brackets-two-step",
                    question, answer, parameters);
            }

            decimal d1 = _rnd.Next(15, 65) / 10m;
            decimal d2 = _rnd.Next(12, 48) / 10m;
            decimal sum = decimal.Round(d1 + d2, 1);

            string d1TextBasic = d1.ToString(culture);
            string d2TextBasic = d2.ToString(culture);
            string answerBasic = sum.ToString(culture);

            string questionBasic =
                $"Вычислите сумму: ${d1TextBasic} + {d2TextBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "d1", d1TextBasic },
        { "d2", d2TextBasic },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "dec-ops-add-simple",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 80. ПРОПОРЦИОНАЛЬНЫЕ ЗАВИСИМОСТИ (math-06-prop-dependence)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePropDependenceTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-prop-dependence";
            const string topicName = "Прямая и обратная пропорциональные зависимости";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { Workers = 6, Days = 8, TargetDays = 6 },
            new { Workers = 5, Days = 12, TargetDays = 10 },
            new { Workers = 8, Days = 15, TargetDays = 10 },
            new { Workers = 9, Days = 14, TargetDays = 7 },
            new { Workers = 10, Days = 18, TargetDays = 12 },
            new { Workers = 12, Days = 20, TargetDays = 15 }
        };

                var v = variants[
                    GetNextSubtypeIndex("math-06-prop-dependence-hard", variants.Length)];

                int totalWork = v.Workers * v.Days;
                int totalWorkersNeeded = totalWork / v.TargetDays;
                int addWorkers = totalWorkersNeeded - v.Workers;

                string answer = addWorkers.ToString();
                string question =
                    $"Бригада из ${v.Workers}$ рабочих выполняет заказ за ${v.Days}$ дней. " +
                    $"Сколько рабочих нужно добавить, чтобы выполнить тот же заказ за ${v.TargetDays}$ дней?";

                var parameters = new Dictionary<string, object>
        {
            { "workers", v.Workers },
            { "days", v.Days },
            { "targetDays", v.TargetDays },
            { "totalWork", totalWork },
            { "totalWorkersNeeded", totalWorkersNeeded },
            { "addWorkers", addWorkers },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "prop-dep-inverse-workers-add",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { V1 = 60, T1 = 4, V2 = 80, T2 = 3 },
            new { V1 = 72, T1 = 5, V2 = 90, T2 = 4 },
            new { V1 = 75, T1 = 4, V2 = 60, T2 = 5 },
            new { V1 = 84, T1 = 5, V2 = 70, T2 = 6 },
            new { V1 = 96, T1 = 5, V2 = 60, T2 = 8 },
            new { V1 = 105, T1 = 4, V2 = 60, T2 = 7 }
        };

                var v = variants[
                    GetNextSubtypeIndex("math-06-prop-dependence-medium", variants.Length)];

                int distance = v.V1 * v.T1;
                string answer = v.T2.ToString();

                string question =
                    $"Автомобиль проехал расстояние со скоростью ${v.V1}$ км/ч за ${v.T1}$ ч. " +
                    $"За сколько часов он проедет тот же путь со скоростью ${v.V2}$ км/ч?";

                var parameters = new Dictionary<string, object>
        {
            { "v1", v.V1 },
            { "t1", v.T1 },
            { "v2", v.V2 },
            { "distance", distance },
            { "t2", v.T2 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "prop-dep-inverse-speed-time",
                    question, answer, parameters);
            }

            int weight1 = _rnd.Next(2, 5) * 5;
            int salt1 = weight1 * 50;
            int weight2 = weight1 * 2;
            int ansSalt = salt1 * 2;

            string answerBasic = ansSalt.ToString();

            string questionBasic =
                $"Для засолки ${weight1}$ кг овощей требуется ${salt1}$ г соли. " +
                $"Сколько граммов соли потребуется для засолки ${weight2}$ кг таких же овощей?";

            var basicParameters = new Dictionary<string, object>
    {
        { "weight1", weight1 },
        { "salt1", salt1 },
        { "weight2", weight2 },
        { "ansSalt", ansSalt },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "prop-dep-direct-recipe",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 81. РАВНОБЕДРЕННЫЙ ТРЕУГОЛЬНИК (geom-07-triangle-congruence)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTriangleCongruenceTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int hardBaseSide = 12;
                int median = 8;
                int halfBase = hardBaseSide / 2;
                int equalSide = 10;
                int answer = 32;

                string q =
                    $"В равнобедренном треугольнике длина основания равна {hardBaseSide} см, " +
                    $"а медиана, проведённая к основанию, равна {median} см. " +
                    "Найдите периметр треугольника.";

                var solution = SolutionEngine.BuildSolution(
                    "triangle-isosceles-median-perimeter",
                    new Dictionary<string, object>
                    {
                        ["base"] = hardBaseSide,
                        ["median"] = median,
                        ["halfBase"] = halfBase,
                        ["equalSide"] = equalSide,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-triangle-congruence",
                    TopicName = "Признаки равенства треугольников и равнобедренный треугольник",
                    Difficulty = "Сложный",
                    TemplateId = "triangle-isosceles-median-perimeter",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int mediumBaseSide = 7;
                int k = 2;
                int answer = mediumBaseSide * k;

                string q =
                    $"В равнобедренном треугольнике боковая сторона в {k} раза " +
                    $"больше основания длиной {mediumBaseSide} см. " +
                    "Найдите длину боковой стороны.";

                var solution = SolutionEngine.BuildSolution(
                    "triangle-isosceles-ratio-sides",
                    new Dictionary<string, object>
                    {
                        ["base"] = mediumBaseSide,
                        ["k"] = k,
                        ["answer"] = answer
                    },
                    q,
                    answer.ToString(),
                    "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "geom-07-triangle-congruence",
                    TopicName = "Признаки равенства треугольников и равнобедренный треугольник",
                    Difficulty = "Средний",
                    TemplateId = "triangle-isosceles-ratio-sides",
                    QuestionLatex = q,
                    SolutionLatex = solution.ToFormattedLatexString(),
                    AnswerLatex = solution.FinalAnswerLatex,
                    AnswerPlain = solution.FinalAnswerPlain,
                    EquationPlain = answer.ToString(),
                    StructuredSolution = solution
                };
            }

            int perimeter = 26;
            int baseSide = 10;
            int answerBase = (perimeter - baseSide) / 2;

            string qBase =
                $"Периметр равнобедренного треугольника равен ${perimeter}$ см, " +
                $"а основание имеет длину ${baseSide}$ см. " +
                "Найдите длину боковой стороны.";

            var solutionBase = SolutionEngine.BuildSolution(
                "triangle-isosceles-find-side",
                new Dictionary<string, object>
                {
                    ["perimeter"] = perimeter,
                    ["base"] = baseSide,
                    ["answer"] = answerBase
                },
                qBase,
                answerBase.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "geom-07-triangle-congruence",
                TopicName = "Признаки равенства треугольников и равнобедренный треугольник",
                Difficulty = "Базовый",
                TemplateId = "triangle-isosceles-find-side",
                QuestionLatex = qBase,
                SolutionLatex = solutionBase.ToFormattedLatexString(),
                AnswerLatex = solutionBase.FinalAnswerLatex,
                AnswerPlain = solutionBase.FinalAnswerPlain,
                EquationPlain = answerBase.ToString(),
                StructuredSolution = solutionBase
            };
        }

        // ----------------------------------------------------------------------
        // 82. ЗАДАЧИ НА СОВМЕСТНУЮ РАБОТУ (alg-08-word-problems)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateWorkProblemsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { t1 = 6,  t2 = 3,  total = 2 },
            new { t1 = 12, t2 = 4,  total = 3 },
            new { t1 = 20, t2 = 5,  total = 4 },
            new { t1 = 18, t2 = 9,  total = 6 },
            new { t1 = 24, t2 = 12, total = 8 }
        };

                var item = variants[
                    GetNextSubtypeIndex("alg-08-work-hard", variants.Length)
                ];

                int delta = item.t1 - item.t2;

                string q =
                    $"Две бригады, работая совместно, могут выполнить работу за " +
                    $"{item.total} дней. Первая бригада выполняет эту работу на " +
                    $"{delta} дня дольше второй. За сколько дней выполнит всю работу " +
                    "вторая бригада самостоятельно?";

                var p = new Dictionary<string, object>
                {
                    ["t1"] = item.t1,
                    ["t2"] = item.t2,
                    ["delta"] = delta,
                    ["total"] = item.total,
                    ["answer"] = item.t2
                };

                var structured = SolutionEngine.BuildSolution(
                    "work-problem-rate-difference",
                    p, q, item.t2.ToString(), "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-word-problems",
                    TopicName = "Задачи на составление дробно-рациональных уравнений",
                    Difficulty = "Сложный",
                    TemplateId = "work-problem-rate-difference",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = item.t2.ToString(),
                    EquationPlain = item.t2.ToString(),
                    StructuredSolution = structured
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var pairs = new[]
                {
            new { t1 = 6,  t2 = 3,  T = 2 },
            new { t1 = 12, t2 = 4,  T = 3 },
            new { t1 = 20, t2 = 5,  T = 4 },
            new { t1 = 15, t2 = 10, T = 6 }
        };

                var item = pairs[
                    GetNextSubtypeIndex("alg-08-work-pairs", pairs.Length)
                ];

                string q =
                    $"Первая бригада выполняет задание за {item.t1} дней, " +
                    $"а вторая — за {item.t2} дней. За сколько дней выполнят " +
                    "задание обе бригады, работая совместно?";

                var p = new Dictionary<string, object>
                {
                    ["t1"] = item.t1,
                    ["t2"] = item.t2,
                    ["T"] = item.T
                };

                var structured = SolutionEngine.BuildSolution(
                    "work-problems-joint",
                    p, q, item.T.ToString(), "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-word-problems",
                    TopicName = "Задачи на составление дробно-рациональных уравнений",
                    Difficulty = "Средний",
                    TemplateId = "work-problems-joint",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = item.T.ToString(),
                    EquationPlain = item.T.ToString(),
                    StructuredSolution = structured
                };
            }

            int width = _rnd.Next(4, 9);
            int deltaBase = _rnd.Next(2, 6);
            int length = width + deltaBase;
            int area = width * length;

            string qBase =
                $"Длина прямоугольника на {deltaBase} см больше его ширины, " +
                $"а площадь равна {area} см$^2$. Найдите ширину прямоугольника.";

            var basicParameters = new Dictionary<string, object>
            {
                ["width"] = width,
                ["delta"] = deltaBase,
                ["length"] = length,
                ["area"] = area
            };

            var basicStructured = SolutionEngine.BuildSolution(
                "word-quadratic-rectangle-area",
                basicParameters,
                qBase,
                width.ToString(),
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-word-problems",
                TopicName = "Задачи на составление дробно-рациональных уравнений",
                Difficulty = "Базовый",
                TemplateId = "word-quadratic-rectangle-area",
                QuestionLatex = qBase,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = width.ToString(),
                EquationPlain = width.ToString(),
                StructuredSolution = basicStructured
            };
        }

        // ----------------------------------------------------------------------
        // 83. ЗАДАЧИ НА СМЕСИ И СПЛАВЫ (alg-09-complex-word-problems)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateComplexWordProblemsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            const string topicId = "alg-09-complex-word-problems";
            const string topicName = "Задачи на смеси, сплавы, сложные проценты";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int initM = _rnd.Next(3, 8);
                int pInit = 20;
                int pTarget = 10;
                decimal sugar = initM * pInit / 100m;
                int finalMass = (int)(sugar / (pTarget / 100m));
                int waterToAdd = finalMass - initM;

                string sugarText = sugar.ToString("0.##", culture);
                string answer = waterToAdd.ToString();
                string question =
                    $"Сколько килограммов чистой воды нужно добавить к ${initM}$ кг " +
                    $"{pInit}\\%-го раствора сахара, чтобы получить {pTarget}\\%-й раствор?";

                var parameters = new Dictionary<string, object>
        {
            { "initM", initM },
            { "pInit", pInit },
            { "pTarget", pTarget },
            { "sugar", sugarText },
            { "finalMass", finalMass },
            { "waterToAdd", waterToAdd },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "mix-alloy-dilution-water",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { m1 = 2, p1 = 10, m2 = 8, p2 = 25, result = 22 },
            new { m1 = 3, p1 = 10, m2 = 7, p2 = 20, result = 17 },
            new { m1 = 4, p1 = 15, m2 = 6, p2 = 25, result = 21 },
            new { m1 = 5, p1 = 20, m2 = 5, p2 = 40, result = 30 },
            new { m1 = 2, p1 = 25, m2 = 8, p2 = 10, result = 13 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-09-mix-concentration-medium", variants.Length)];

                int totalM = v.m1 + v.m2;
                decimal pure1 = v.m1 * v.p1 / 100m;
                decimal pure2 = v.m2 * v.p2 / 100m;
                decimal totalPure = pure1 + pure2;

                string pure1Text = pure1.ToString("0.##", culture);
                string pure2Text = pure2.ToString("0.##", culture);
                string totalPureText = totalPure.ToString("0.##", culture);
                string answer = v.result.ToString();

                string question =
                    $"Смешали ${v.m1}$ кг ${v.p1}\\%-го раствора соли и " +
                    $"${v.m2}$ кг ${v.p2}\\%-го раствора той же соли. " +
                    "Найдите процентное содержание соли в полученной смеси.";

                var parameters = new Dictionary<string, object>
        {
            { "m1", v.m1 },
            { "p1", v.p1 },
            { "m2", v.m2 },
            { "p2", v.p2 },
            { "totalM", totalM },
            { "pure1", pure1Text },
            { "pure2", pure2Text },
            { "totalPure", totalPureText },
            { "result", v.result },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "mix-alloy-concentration",
                    question, answer, parameters);
            }

            int mRatio = 3;
            int nRatio = 2;
            int multVal = _rnd.Next(3, 8);
            int totalAlloy = (mRatio + nRatio) * multVal;
            int copper = mRatio * multVal;

            string answerBasic = copper.ToString();
            string questionBasic =
                $"Сплав содержит медь и цинк в отношении ${mRatio}:{nRatio}$. " +
                $"Сколько килограммов меди содержится в ${totalAlloy}$ кг такого сплава?";

            var basicParameters = new Dictionary<string, object>
    {
        { "mRatio", mRatio },
        { "nRatio", nRatio },
        { "multVal", multVal },
        { "totalAlloy", totalAlloy },
        { "copper", copper },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "mix-alloy-ratio-parts",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 84. ПЕРИОД ТРИГОНОМЕТРИЧЕСКОЙ ФУНКЦИИ (alg-10-trig-functions)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateTrigFunctionsPeriodTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-10-trig-functions";
            const string topicName =
                "Тригонометрические функции аргумента, свойства и графики";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int A = _rnd.Next(2, 5);
                int B = _rnd.Next(1, 6);
                int minVal = -A + B;
                int maxVal = A + B;

                string answer = $"[{minVal}; {maxVal}]";
                string question =
                    $"Найдите множество значений функции: $y = {A}\\sin x + {B}$.";

                var parameters = new Dictionary<string, object>
        {
            { "A", A },
            { "B", B },
            { "minVal", minVal },
            { "maxVal", maxVal },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "trig-func-range-sin",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int[] periods = { 2, 4, 6 };
                int k = periods[
                    GetNextSubtypeIndex("alg-10-trig-period", periods.Length)];

                string answer = k == 2
                    ? "\\pi"
                    : k == 4
                        ? "\\frac{\\pi}{2}"
                        : "\\frac{\\pi}{3}";

                string question =
                    $"Найдите наименьший положительный период функции $y = \\cos({k}x)$.";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "trig-func-period-cos",
                    question, answer, parameters);
            }

            var variants = new[]
            {
        new { Power = 2, Trig = "cos" },
        new { Power = 4, Trig = "cos" },
        new { Power = 3, Trig = "sin" },
        new { Power = 6, Trig = "cos" },
        new { Power = 7, Trig = "sin" },
        new { Power = 6, Trig = "sin" },
        new { Power = 2, Trig = "sin" },
        new { Power = 4, Trig = "sin" },
        new { Power = 3, Trig = "cos" },
        new { Power = 5, Trig = "cos" }
    };

            var v = variants[
                GetNextSubtypeIndex("alg-10-trig-functions-parity", variants.Length)];

            int power = v.Power;
            string trig = v.Trig;
            bool evenPower = power % 2 == 0;
            bool evenTrig = trig == "cos";
            bool isEven = evenPower == evenTrig;

            string function = $"x^{{{power}}}\\{trig} x";
            string transformation;

            if (evenPower && evenTrig)
            {
                transformation =
                    $"(-x)^{{{power}}}\\cos(-x)=x^{{{power}}}\\cos x=f(x)";
            }
            else if (!evenPower && !evenTrig)
            {
                transformation =
                    $"(-x)^{{{power}}}\\sin(-x)" +
                    $"=(-x^{{{power}}})(-\\sin x)=x^{{{power}}}\\sin x=f(x)";
            }
            else if (evenPower)
            {
                transformation =
                    $"(-x)^{{{power}}}\\sin(-x)=-x^{{{power}}}\\sin x=-f(x)";
            }
            else
            {
                transformation =
                    $"(-x)^{{{power}}}\\cos(-x)=-x^{{{power}}}\\cos x=-f(x)";
            }

            string answerBasic = isEven ? "четная" : "нечетная";
            string questionBasic =
                $"Укажите, является ли функция $y = {function}$ чётной или нечётной " +
                "(в ответе запишите: четная или нечетная).";

            var basicParameters = new Dictionary<string, object>
    {
        { "function", function },
        { "power", power },
        { "trigFunction", trig },
        { "transformation", transformation },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "trig-func-parity",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 85. УГЛЫ В ПРОСТРАНСТВЕ (geom-10-space-angles)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSpaceAnglesTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-space-angles";
            const string topicName =
                "Угол между прямой и плоскостью, теорема о трёх перпендикулярах и двугранный угол";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                Alpha = 30, Beta = 45,
                AlphaCos = "\\frac{\\sqrt{3}}{2}",
                BetaCos = "\\frac{\\sqrt{2}}{2}",
                Answer = "\\frac{\\sqrt{6}}{4}"
            },
            new
            {
                Alpha = 60, Beta = 30,
                AlphaCos = "\\frac{1}{2}",
                BetaCos = "\\frac{\\sqrt{3}}{2}",
                Answer = "\\frac{\\sqrt{3}}{4}"
            },
            new
            {
                Alpha = 45, Beta = 60,
                AlphaCos = "\\frac{\\sqrt{2}}{2}",
                BetaCos = "\\frac{1}{2}",
                Answer = "\\frac{\\sqrt{2}}{4}"
            },
            new
            {
                Alpha = 30, Beta = 60,
                AlphaCos = "\\frac{\\sqrt{3}}{2}",
                BetaCos = "\\frac{1}{2}",
                Answer = "\\frac{\\sqrt{3}}{4}"
            },
            new
            {
                Alpha = 60, Beta = 45,
                AlphaCos = "\\frac{1}{2}",
                BetaCos = "\\frac{\\sqrt{2}}{2}",
                Answer = "\\frac{\\sqrt{2}}{4}"
            },
            new
            {
                Alpha = 45, Beta = 45,
                AlphaCos = "\\frac{\\sqrt{2}}{2}",
                BetaCos = "\\frac{\\sqrt{2}}{2}",
                Answer = "\\frac{1}{2}"
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-space-angles-hard", variants.Length)];

                string question =
                    $"Прямая $l$ образует с плоскостью $\\alpha$ угол ${v.Alpha}^\\circ$. " +
                    $"В плоскости $\\alpha$ прямая $m$ образует с проекцией $l$ угол " +
                    $"${v.Beta}^\\circ$. Найдите косинус угла между прямыми $l$ и $m$.";

                var parameters = new Dictionary<string, object>
        {
            { "Alpha", v.Alpha },
            { "Beta", v.Beta },
            { "AlphaCos", v.AlphaCos },
            { "BetaCos", v.BetaCos },
            { "answer", v.Answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "space-angles-three-cosines",
                    question, v.Answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { L = "10", Angle = "30", H = "5", Formula = "10\\cdot\\frac{1}{2}=5" },
            new { L = "10\\sqrt{2}", Angle = "45", H = "10", Formula = "10\\sqrt{2}\\cdot\\frac{\\sqrt{2}}{2}=10" },
            new { L = "12", Angle = "30", H = "6", Formula = "12\\cdot\\frac{1}{2}=6" },
            new { L = "8\\sqrt{2}", Angle = "45", H = "8", Formula = "8\\sqrt{2}\\cdot\\frac{\\sqrt{2}}{2}=8" },
            new { L = "20", Angle = "60", H = "10\\sqrt{3}", Formula = "20\\cdot\\frac{\\sqrt{3}}{2}=10\\sqrt{3}" },
            new { L = "6\\sqrt{3}", Angle = "60", H = "9", Formula = "6\\sqrt{3}\\cdot\\frac{\\sqrt{3}}{2}=9" }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-space-angles-medium", variants.Length)];

                string question =
                    $"Из точки к плоскости проведена наклонная длиной ${v.L}$ см, " +
                    $"образующая с плоскостью угол ${v.Angle}^\\circ$. " +
                    "Найдите длину перпендикуляра к плоскости.";

                var parameters = new Dictionary<string, object>
        {
            { "L", v.L },
            { "Angle", v.Angle },
            { "H", v.H },
            { "Formula", v.Formula },
            { "answer", v.H }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "space-angles-inclined-line",
                    question, v.H, parameters);
            }

            var baseVariants = new[]
            {
        new { Diagonal = "AB_1", Plane = "ABCD" },
        new { Diagonal = "BC_1", Plane = "ABCD" },
        new { Diagonal = "CD_1", Plane = "ABCD" },
        new { Diagonal = "DA_1", Plane = "ABCD" },
        new { Diagonal = "A_1B", Plane = "A_1B_1C_1D_1" },
        new { Diagonal = "B_1C", Plane = "A_1B_1C_1D_1" }
    };

            var baseItem = baseVariants[
                GetNextSubtypeIndex("geom-10-space-angles-base", baseVariants.Length)];

            string answerBasic = "45";

            string questionBasic =
                $"В кубе $ABCDA_1B_1C_1D_1$ найдите угол между диагональю грани " +
                $"${baseItem.Diagonal}$ и плоскостью ${baseItem.Plane}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "Diagonal", baseItem.Diagonal },
        { "Plane", baseItem.Plane },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "space-angles-cube-face-diagonal",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 86. РАССТОЯНИЯ В ПРОСТРАНСТВЕ (geom-10-space-distances)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSpaceDistancesTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-space-distances";
            const string topicName = "Расстояния в пространстве";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { L = 10, R = 6, H = 8 },
            new { L = 13, R = 5, H = 12 },
            new { L = 15, R = 9, H = 12 },
            new { L = 17, R = 8, H = 15 },
            new { L = 25, R = 7, H = 24 },
            new { L = 26, R = 10, H = 24 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-space-distances-hard", variants.Length)];

                string answer = v.H.ToString();

                string question =
                    $"Точка $M$ удалена от всех вершин правильного треугольника " +
                    $"на расстояние ${v.L}$ см. Радиус окружности, описанной около " +
                    $"треугольника, равен ${v.R}$ см. Найдите расстояние от точки $M$ " +
                    "до плоскости треугольника.";

                var parameters = new Dictionary<string, object>
        {
            { "L", v.L },
            { "R", v.R },
            { "H", v.H },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "space-distances-point-to-triangle",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int cEdge = _rnd.Next(5, 14);
                string answer = cEdge.ToString();

                string question =
                    $"В прямоугольном параллелепипеде $ABCDA_1B_1C_1D_1$ " +
                    $"боковое ребро $AA_1={cEdge}$ см. Найдите расстояние " +
                    "от прямой $A_1B_1$ до плоскости основания $ABCD$.";

                var parameters = new Dictionary<string, object>
        {
            { "cEdge", cEdge },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "space-distances-line-to-plane",
                    question, answer, parameters);
            }

            int a = _rnd.Next(4, 15);
            string answerBasic = a.ToString();

            string questionBasic =
                $"Ребро куба равно ${a}$ см. Найдите расстояние между плоскостями " +
                "двух противоположных граней куба.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a", a },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "space-distances-cube-planes",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 87. ТЕКСТОВЫЕ ЗАДАЧИ НА ЛИНЕЙНЫЕ УРАВНЕНИЯ (alg-07-word-problems)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateLinearWordProblemsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int v1 = 12;
                int v2 = 15;
                int t = _rnd.Next(2, 5);
                int totalDist = (v1 + v2) * t;

                string q = $"Из двух пунктов навстречу друг другу одновременно выехали два велосипедиста со скоростями ${v1}$ км/ч и ${v2}$ км/ч. Через сколько часов они встретятся, если расстояние между пунктами равно ${totalDist}$ км?";
                string sol = $"1) Скорость сближения: $v_{{сбл}} = {v1} + {v2} = {v1 + v2}$ км/ч;\\newline " +
                             $"2) Время до встречи: $t = {totalDist} : {v1 + v2} = {t}$ ч.\\newline Ответ: ${t}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-word-problems",
                    TopicName = "Текстовые задачи на линейные уравнения и системы",
                    Difficulty = "Сложный",
                    TemplateId = "word-linear-motion-meeting",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = t.ToString(),
                    EquationPlain = t.ToString()
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int pricePen = _rnd.Next(2, 6) * 10;
                int diffPrice = _rnd.Next(3, 8) * 10;
                int priceBook = pricePen + diffPrice;
                int total = 2 * priceBook + 3 * pricePen;

                string q = $"Книга дороже ручки на ${diffPrice}$ руб. За $2$ книги и $3$ ручки заплатили ${total}$ руб. Сколько рублей стоит одна ручка?";
                string sol = $"Пусть ручка стоит $x$ руб., тогда книга стоит $(x + {diffPrice})$ руб.\\newline " +
                             $"$2(x + {diffPrice}) + 3x = {total} \\implies 5x + {2 * diffPrice} = {total} \\implies 5x = {total - 2 * diffPrice} \\implies x = {pricePen}$.\\newline Ответ: ${pricePen}$";

                return new GeneratedMathModel
                {
                    TopicId = "alg-07-word-problems",
                    TopicName = "Текстовые задачи на линейные уравнения и системы",
                    Difficulty = "Средний",
                    TemplateId = "word-linear-cost-system",
                    QuestionLatex = q,
                    SolutionLatex = sol,
                    AnswerLatex = pricePen.ToString(),
                    EquationPlain = pricePen.ToString()
                };
            }

            int diffNum = _rnd.Next(4, 16);
            int smaller = _rnd.Next(10, 40);
            int sum = 2 * smaller + diffNum;

            return new GeneratedMathModel
            {
                TopicId = "alg-07-word-problems",
                TopicName = "Текстовые задачи на линейные уравнения и системы",
                Difficulty = "Базовый",
                TemplateId = "word-linear-numbers-diff",
                QuestionLatex = $"Одно число больше другого на ${diffNum}$, а их сумма равна ${sum}$. Найдите меньшее число.",
                SolutionLatex = $"$x + (x + {diffNum}) = {sum} \\implies 2x = {sum - diffNum} \\implies x = {smaller}$.\\newline Ответ: ${smaller}$",
                AnswerLatex = smaller.ToString(),
                EquationPlain = smaller.ToString()
            };
        }

        // ----------------------------------------------------------------------
        // 88. АКСИОМЫ СТЕРЕОМЕТРИИ (geom-10-stereometry-axioms)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateStereometryAxiomsTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-stereometry-axioms";
            const string topicName = "Аксиомы стереометрии";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int n = _rnd.Next(5, 9);
                int answerValue = n * (n - 1) / 2;
                string answer = answerValue.ToString();

                string question =
                    $"Сколько различных прямых можно провести через ${n}$ точек пространства, " +
                    "никакие три из которых не лежат на одной прямой?";

                var parameters = new Dictionary<string, object>
        {
            { "n", n },
            { "answerValue", answerValue },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "stereometry-lines-count",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int n = _rnd.Next(4, 8);
                int answerValue = n * (n - 1) * (n - 2) / 6;
                string answer = answerValue.ToString();

                string question =
                    $"Дано ${n}$ точек пространства, никакие три из которых не коллинеарны " +
                    "и никакие четыре не компланарны. Сколько различных плоскостей " +
                    "определяется этими точками?";

                var parameters = new Dictionary<string, object>
        {
            { "n", n },
            { "answerValue", answerValue },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "stereometry-axioms-planes-count",
                    question, answer, parameters);
            }

            string questionBasic =
                "Сколько неколлинеарных точек достаточно, чтобы однозначно определить плоскость?";

            string answerBasic = "3";

            var basicParameters = new Dictionary<string, object>
    {
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "stereometry-three-points-axiom",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 89. СКРЕЩИВАЮЩИЕСЯ ПРЯМЫЕ (geom-10-skew-lines)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateSkewLinesTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-skew-lines";
            const string topicName = "Взаимное расположение прямых в пространстве";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { L1 = "A_1B", L2 = "B_1C" },
            new { L1 = "B_1C", L2 = "C_1D" },
            new { L1 = "C_1D", L2 = "D_1A" },
            new { L1 = "D_1A", L2 = "A_1B" },
            new { L1 = "A_1B", L2 = "B_1C" },
            new { L1 = "B_1C", L2 = "C_1D" }
        };

                var item = variants[
                    GetNextSubtypeIndex("geom-10-skew-lines-hard", variants.Length)];

                int angle = 60;
                string answer = angle.ToString();

                string explanation =
                    "Для соответствующих направляющих векторов куба " +
                    "$|\\cos\\alpha|=\\frac{1}{2}$, поэтому меньший угол равен $60^\\circ$.";

                string question =
                    $"В кубе $ABCDA_1B_1C_1D_1$ найдите градусную меру угла " +
                    $"между скрещивающимися прямыми ${item.L1}$ и ${item.L2}$.";

                var parameters = new Dictionary<string, object>
        {
            { "L1", item.L1 },
            { "L2", item.L2 },
            { "angle", angle },
            { "explanation", explanation },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "skew-lines-cube-diagonals-angle",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { L1 = "A_1B", L2 = "CD" },
            new { L1 = "B_1C", L2 = "AD" },
            new { L1 = "C_1D", L2 = "AB" },
            new { L1 = "D_1A", L2 = "BC" },
            new { L1 = "B_1A", L2 = "CD" },
            new { L1 = "C_1B", L2 = "AD" }
        };

                var item = variants[
                    GetNextSubtypeIndex("geom-10-skew-lines-medium", variants.Length)];

                int angle = 45;
                string answer = angle.ToString();

                string explanation =
                    "Направление диагонали квадратной грани образует с направлением её стороны " +
                    "$45^\\circ$. Соответствующая сторона параллельна выбранной прямой.";

                string question =
                    $"В кубе $ABCDA_1B_1C_1D_1$ найдите градусную меру угла " +
                    $"между скрещивающимися прямыми ${item.L1}$ и ${item.L2}$.";

                var parameters = new Dictionary<string, object>
        {
            { "L1", item.L1 },
            { "L2", item.L2 },
            { "angle", angle },
            { "explanation", explanation },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "skew-lines-face-diagonal-and-edge",
                    question, answer, parameters);
            }

            var baseVariants = new[]
            {
        new { L1 = "AA_1", L2 = "BC" },
        new { L1 = "BB_1", L2 = "CD" },
        new { L1 = "CC_1", L2 = "AD" },
        new { L1 = "DD_1", L2 = "AB" },
        new { L1 = "A_1B_1", L2 = "BC" },
        new { L1 = "B_1C_1", L2 = "CD" }
    };

            var baseItem = baseVariants[
                GetNextSubtypeIndex("geom-10-skew-lines-base", baseVariants.Length)];

            int baseAngle = 90;
            string answerBasic = baseAngle.ToString();

            string explanationBasic =
                "Направления выбранных прямых перпендикулярны. " +
                "Угол между скрещивающимися прямыми определяется через параллельные " +
                "им пересекающиеся прямые.";

            string questionBasic =
                $"В кубе $ABCDA_1B_1C_1D_1$ найдите угол в градусах " +
                $"между скрещивающимися прямыми ${baseItem.L1}$ и ${baseItem.L2}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "L1", baseItem.L1 },
        { "L2", baseItem.L2 },
        { "angle", baseAngle },
        { "explanation", explanationBasic },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "skew-lines-perpendicular-edges",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 90. ПАРАЛЛЕЛЬНОСТЬ ПРЯМОЙ И ПЛОСКОСТИ (geom-10-parallel-line-plane)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateParallelLinePlaneTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-parallel-line-plane";
            const string topicName = "Параллельность прямой и плоскости";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int m = 2;
                int n = 3;
                int baseSide = _rnd.Next(4, 8) * (m + n);
                int segment = m * baseSide / (m + n);

                string answer = segment.ToString();

                string question =
                    $"Плоскость, параллельная стороне $AC$ треугольника $ABC$, " +
                    "пересекает стороны $AB$ и $BC$ в точках $M$ и $N$. " +
                    $"Найдите длину $MN$, если $AC={baseSide}$ см " +
                    $"и $BM:MA={m}:{n}$.";

                var parameters = new Dictionary<string, object>
        {
            { "m", m },
            { "n", n },
            { "baseSide", baseSide },
            { "segment", segment },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "parallel-line-plane-similarity",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int aSide = _rnd.Next(6, 16);
                string answer = aSide.ToString();

                string question =
                    $"В параллелограмме $ABCD$ сторона $AB={aSide}$ см лежит в плоскости $\\alpha$. " +
                    "Найдите длину противоположной стороны $CD$, параллельной плоскости $\\alpha$.";

                var parameters = new Dictionary<string, object>
        {
            { "aSide", aSide },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "parallel-line-plane-parallelogram-edge",
                    question, answer, parameters);
            }

            int distH = _rnd.Next(4, 15);
            string answerBasic = distH.ToString();

            string questionBasic =
                $"Прямая $a$ параллельна плоскости $\\alpha$. " +
                $"Точка $A$ лежит на прямой $a$ и удалена от плоскости на ${distH}$ см. " +
                "Найдите расстояние от точки $B$ этой же прямой до плоскости $\\alpha$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "distH", distH },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "parallel-line-plane-equidistant-property",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 91. ПАРАЛЛЕЛЬНОСТЬ ПЛОСКОСТЕЙ (geom-10-parallel-planes)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateParallelPlanesTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-parallel-planes";
            const string topicName = "Параллельность плоскостей";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { SA1 = 8, A1A2 = 12, BGap = 15, SB1 = 10 },
            new { SA1 = 6, A1A2 = 9, BGap = 9, SB1 = 6 },
            new { SA1 = 5, A1A2 = 10, BGap = 16, SB1 = 8 },
            new { SA1 = 9, A1A2 = 6, BGap = 10, SB1 = 15 },
            new { SA1 = 8, A1A2 = 8, BGap = 18, SB1 = 18 },
            new { SA1 = 12, A1A2 = 6, BGap = 15, SB1 = 30 }
        };

                var item = variants[
                    GetNextSubtypeIndex("geom-10-parallel-planes-hard", variants.Length)];

                string answer = item.SB1.ToString();

                string question =
                    "Две параллельные плоскости пересекают стороны угла с вершиной S " +
                    $"в точках $A_1,A_2$ и $B_1,B_2$. Известно: " +
                    $"$SA_1={item.SA1}$ см, $A_1A_2={item.A1A2}$ см и " +
                    $"$B_1B_2={item.BGap}$ см. Найдите $SB_1$.";

                var parameters = new Dictionary<string, object>
        {
            { "SA1", item.SA1 },
            { "A1A2", item.A1A2 },
            { "BGap", item.BGap },
            { "SB1", item.SB1 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "parallel-planes-similarity-full-segments",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { SA1 = 3, A1A2 = 3, BGap = 10, SB1 = 10 },
            new { SA1 = 5, A1A2 = 5, BGap = 14, SB1 = 14 },
            new { SA1 = 4, A1A2 = 8, BGap = 12, SB1 = 6 },
            new { SA1 = 6, A1A2 = 3, BGap = 12, SB1 = 24 },
            new { SA1 = 7, A1A2 = 7, BGap = 16, SB1 = 16 },
            new { SA1 = 9, A1A2 = 6, BGap = 10, SB1 = 15 }
        };

                var item = variants[
                    GetNextSubtypeIndex("geom-10-parallel-planes-medium", variants.Length)];

                string answer = item.SB1.ToString();

                string question =
                    "Две параллельные плоскости пересекают стороны угла с вершиной S " +
                    $"в точках $A_1,A_2$ и $B_1,B_2$. Известно: " +
                    $"$SA_1={item.SA1}$ см, $A_1A_2={item.A1A2}$ см и " +
                    $"$B_1B_2={item.BGap}$ см. Найдите $SB_1$.";

                var parameters = new Dictionary<string, object>
        {
            { "SA1", item.SA1 },
            { "A1A2", item.A1A2 },
            { "BGap", item.BGap },
            { "SB1", item.SB1 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "parallel-planes-similarity-medium",
                    question, answer, parameters);
            }

            int segVal = _rnd.Next(8, 25);
            string answerBasic = segVal.ToString();

            string questionBasic =
                "Отрезки параллельных прямых $AB$ и $CD$ заключены между двумя " +
                $"параллельными плоскостями. Длина отрезка $AB={segVal}$ см. " +
                "Найдите длину отрезка $CD$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "segVal", segVal },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "parallel-planes-equal-segments",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 92. ПЕРПЕНДИКУЛЯРНОСТЬ ПРЯМОЙ И ПЛОСКОСТИ (geom-10-perp-line-plane)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePerpLinePlaneTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-perp-line-plane";
            const string topicName = "Перпендикулярность прямой и плоскости";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { SA = 5, AB = 12, SB = 13 },
            new { SA = 6, AB = 8, SB = 10 },
            new { SA = 9, AB = 12, SB = 15 },
            new { SA = 8, AB = 15, SB = 17 },
            new { SA = 20, AB = 21, SB = 29 },
            new { SA = 12, AB = 16, SB = 20 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-perp-line-plane-hard", variants.Length)];

                string answer = v.SB.ToString();

                string question =
                    "В плоскости $\\alpha$ прямая $AB$ перпендикулярна прямой $BC$. " +
                    $"Из точки $S$ вне плоскости проведён перпендикуляр $SA$ к плоскости $\\alpha$. " +
                    $"Известно, что $SA={v.SA}$ см и $AB={v.AB}$ см. " +
                    "Найдите расстояние от точки $S$ до прямой $BC$.";

                var parameters = new Dictionary<string, object>
        {
            { "SA", v.SA },
            { "AB", v.AB },
            { "SB", v.SB },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "perp-line-plane-three-perpendiculars",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { AB = 5, BC = 6, SA = 3, AH = 4, SH = 5 },
            new { AB = 13, BC = 10, SA = 5, AH = 12, SH = 13 },
            new { AB = 10, BC = 12, SA = 6, AH = 8, SH = 10 },
            new { AB = 17, BC = 16, SA = 8, AH = 15, SH = 17 },
            new { AB = 25, BC = 14, SA = 7, AH = 24, SH = 25 },
            new { AB = 37, BC = 24, SA = 12, AH = 35, SH = 37 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-10-perp-line-plane-medium", variants.Length)];

                string answer = v.SH.ToString();

                string question =
                    $"В равнобедренном треугольнике $ABC$ стороны $AB=AC={v.AB}$ см, " +
                    $"основание $BC={v.BC}$ см. Из вершины $A$ проведён отрезок " +
                    $"$SA={v.SA}$ см, перпендикулярный плоскости треугольника. " +
                    "Найдите расстояние от точки $S$ до прямой $BC$.";

                var parameters = new Dictionary<string, object>
        {
            { "AB", v.AB },
            { "BC", v.BC },
            { "SA", v.SA },
            { "AH", v.AH },
            { "SH", v.SH },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "perp-line-plane-distance-medium",
                    question, answer, parameters);
            }

            var baseVariants = new[]
            {
        new { Line = "l", First = "a", Second = "b", Plane = "\\alpha" },
        new { Line = "m", First = "p", Second = "q", Plane = "\\beta" },
        new { Line = "c", First = "a", Second = "b", Plane = "\\gamma" },
        new { Line = "t", First = "r", Second = "s", Plane = "\\delta" },
        new { Line = "w", First = "u", Second = "v", Plane = "\\eta" },
        new { Line = "k", First = "d", Second = "e", Plane = "\\theta" }
    };

            var baseItem = baseVariants[
                GetNextSubtypeIndex("geom-10-perp-line-plane-base", baseVariants.Length)];

            string answerBasic = $"{baseItem.Line}\\perp{baseItem.Plane}";

            string questionBasic =
                $"Прямая ${baseItem.Line}$ перпендикулярна двум пересекающимся прямым " +
                $"${baseItem.First}$ и ${baseItem.Second}$, лежащим в плоскости " +
                $"${baseItem.Plane}$. Как расположена прямая ${baseItem.Line}$ " +
                $"относительно плоскости ${baseItem.Plane}?";

            var basicParameters = new Dictionary<string, object>
    {
        { "line", baseItem.Line },
        { "first", baseItem.First },
        { "second", baseItem.Second },
        { "plane", baseItem.Plane },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "perp-line-plane-definition",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 93. СЕЧЕНИЯ МНОГОГРАННИКОВ (geom-10-cross-sections)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateCrossSectionsTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "geom-10-cross-sections";
            const string topicName = "Сечения многогранников";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(2, 6) * 2;
                int aSq = a * a;
                string answer = aSq.ToString();

                string question =
                    $"Ребро куба равно ${a}$ см. Найдите площадь диагонального сечения куба. " +
                    "В ответе запишите $\\frac{S}{\\sqrt{2}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "aSq", aSq },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "cross-sections-cube-diagonal",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(2, 6) * 2;
                int aSq = a * a;
                string answer = $"{aSq}\\sqrt{2}";

                string question =
                    $"Ребро куба равно ${a}$ см. Найдите площадь его диагонального сечения.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "aSq", aSq },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "cross-sections-cube-diagonal-medium",
                    question, answer, parameters);
            }

            int sBase = _rnd.Next(4, 15) * 4;
            int sSec = sBase / 4;

            string answerBasic = sSec.ToString();

            string questionBasic =
                $"Площадь основания пирамиды равна ${sBase}$ см$^2$. " +
                "Плоскость, параллельная основанию, делит высоту пирамиды пополам. " +
                "Найдите площадь полученного сечения.";

            var basicParameters = new Dictionary<string, object>
    {
        { "sBase", sBase },
        { "sSec", sSec },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "cross-sections-pyramid-half",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 94. ПОКАЗАТЕЛЬНАЯ ФУНКЦИЯ (alg-11-exponential-func)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateExponentialFuncTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "alg-11-exponential-func";
            const string topicName = "Показательная функция, её свойства и график";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new
            {
                Base = 2,
                Expanded = "-x^2 + 2x + 3",
                Completed = "-(x - 1)^2 + 4",
                VertexX = 1,
                MaxExponent = 4
            },
            new
            {
                Base = 3,
                Expanded = "-x^2 + 4x + 1",
                Completed = "-(x - 2)^2 + 5",
                VertexX = 2,
                MaxExponent = 5
            },
            new
            {
                Base = 2,
                Expanded = "-x^2 - 4x + 6",
                Completed = "-(x + 2)^2 + 10",
                VertexX = -2,
                MaxExponent = 10
            },
            new
            {
                Base = 5,
                Expanded = "-x^2 + 6x - 5",
                Completed = "-(x - 3)^2 + 4",
                VertexX = 3,
                MaxExponent = 4
            },
            new
            {
                Base = 3,
                Expanded = "-x^2 - 2x + 3",
                Completed = "-(x + 1)^2 + 4",
                VertexX = -1,
                MaxExponent = 4
            },
            new
            {
                Base = 2,
                Expanded = "-x^2 + 8x - 13",
                Completed = "-(x - 4)^2 + 3",
                VertexX = 4,
                MaxExponent = 3
            }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-11-exponential-func-hard", variants.Length)];

                int maxVal = (int)Math.Pow(v.Base, v.MaxExponent);
                string answer = maxVal.ToString();

                string question =
                    $"Найдите наибольшее значение функции: " +
                    $"$y={v.Base}^{{{v.Expanded}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "Base", v.Base },
            { "Expanded", v.Expanded },
            { "Completed", v.Completed },
            { "VertexX", v.VertexX },
            { "MaxExponent", v.MaxExponent },
            { "maxVal", maxVal },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "exp-func-max-value-quadratic",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int c = _rnd.Next(2, 6);
                int minVal = (int)Math.Pow(2, c);
                string answer = minVal.ToString();

                string question =
                    $"Найдите наименьшее значение функции: " +
                    $"$y=2^{{x^2-2x+{c + 1}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "c", c },
            { "minVal", minVal },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "exp-func-min-value",
                    question, answer, parameters);
            }

            int aBase = new[] { 2, 3, 5 }[_rnd.Next(3)];
            int bShift = _rnd.Next(1, 8);
            string answerBasic = $"({bShift}; +\\infty)";

            string questionBasic =
                $"Найдите множество значений функции: $y={aBase}^x+{bShift}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "aBase", aBase },
        { "bShift", bShift },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "exp-func-range-shift",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 95. УРАВНЕНИЯ С ПАРАМЕТРАМИ (alg-11-parameters)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateParametersTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int aVal = _rnd.Next(2, 6);
                int cTerm = aVal * aVal;

                string eq = $"x^2 - 2ax + {cTerm} = 0";
                string question =
                    $"При каком положительном значении параметра $a$ уравнение " +
                    $"${eq}$ имеет ровно один корень?";

                var parameters = new Dictionary<string, object>
        {
            { "aVal", aVal },
            { "cTerm", cTerm },
            { "equation", eq }
        };

                return CreateStructuredModel(
                    "alg-11-parameters",
                    "Уравнения и неравенства с параметрами",
                    "Сложный",
                    "parameters-quadratic-single-root",
                    question,
                    eq,
                    aVal.ToString(),
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = _rnd.Next(2, 7);
                int bConst = _rnd.Next(3, 9);

                string eq = $"({k} - a)x = {bConst}";
                string question =
                    $"При каком значении параметра $a$ уравнение ${eq}$ не имеет корней?";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "bConst", bConst },
            { "equation", eq }
        };

                return CreateStructuredModel(
                    "alg-11-parameters",
                    "Уравнения и неравенства с параметрами",
                    "Средний",
                    "parameters-linear-no-roots",
                    question,
                    eq,
                    k.ToString(),
                    parameters);
            }

            int aBase = _rnd.Next(2, 7);
            int constant = aBase * aBase;

            string baseEq = $"({aBase} - a)x = a^2 - {constant}";
            string baseQuestion =
                $"При каком значении параметра $a$ уравнение ${baseEq}$ " +
                "имеет бесконечно много корней?";

            var baseParameters = new Dictionary<string, object>
    {
        { "aBase", aBase },
        { "equation", baseEq }
    };

            return CreateStructuredModel(
                "alg-11-parameters",
                "Уравнения и неравенства с параметрами",
                "Базовый",
                "parameters-infinite-roots",
                baseQuestion,
                baseEq,
                aBase.ToString(),
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 96. КОМБИНАЦИИ ГЕОМЕТРИЧЕСКИХ ТЕЛ (geom-11-body-combinations)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateBodyCombinationsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { A = 2, B = 3, C = 6, D = 7 },
            new { A = 3, B = 4, C = 12, D = 13 },
            new { A = 8, B = 9, C = 12, D = 17 },
            new { A = 6, B = 8, C = 24, D = 26 },
            new { A = 4, B = 13, C = 16, D = 21 },
            new { A = 9, B = 12, C = 20, D = 25 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-11-body-combinations-hard", variants.Length)];

                int sumSquares = v.A * v.A + v.B * v.B + v.C * v.C;

                string question =
                    $"Около прямоугольного параллелепипеда с измерениями " +
                    $"${v.A}$ см, ${v.B}$ см и ${v.C}$ см описана сфера. " +
                    "Найдите диаметр этой сферы.";

                var parameters = new Dictionary<string, object>
        {
            { "A", v.A },
            { "B", v.B },
            { "C", v.C }
        };

                return CreateStructuredModel(
                    "geom-11-body-combinations",
                    "Комбинации геометрических тел",
                    "Сложный",
                    "body-combinations-sphere-cuboid",
                    question,
                    $"D^2 = {sumSquares}",
                    v.D.ToString(),
                    parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                var variants = new[]
                {
            new { R = 4, Area = 32 },
            new { R = 5, Area = 50 },
            new { R = 6, Area = 72 },
            new { R = 7, Area = 98 },
            new { R = 8, Area = 128 },
            new { R = 10, Area = 200 }
        };

                var v = variants[
                    GetNextSubtypeIndex("geom-11-body-combinations-medium", variants.Length)];

                string question =
                    $"В цилиндр с радиусом основания ${v.R}$ см вписана " +
                    "правильная четырёхугольная призма. Найдите площадь основания этой призмы.";

                var parameters = new Dictionary<string, object>
        {
            { "R", v.R }
        };

                return CreateStructuredModel(
                    "geom-11-body-combinations",
                    "Комбинации геометрических тел",
                    "Средний",
                    "body-combinations-prism-in-cylinder",
                    question,
                    $"S = 2*{v.R}^2",
                    v.Area.ToString(),
                    parameters);
            }

            var baseVariants = new[]
            {
        new { R = 2, Edge = 4, Volume = 64 },
        new { R = 3, Edge = 6, Volume = 216 },
        new { R = 4, Edge = 8, Volume = 512 },
        new { R = 5, Edge = 10, Volume = 1000 },
        new { R = 6, Edge = 12, Volume = 1728 },
        new { R = 7, Edge = 14, Volume = 2744 }
    };

            var vBase = baseVariants[
                GetNextSubtypeIndex("geom-11-body-combinations-base", baseVariants.Length)];

            string baseQuestion =
                $"Шар радиусом ${vBase.R}$ см вписан в куб. " +
                "Найдите объём этого куба.";

            var baseParameters = new Dictionary<string, object>
    {
        { "R", vBase.R }
    };

            return CreateStructuredModel(
                "geom-11-body-combinations",
                "Комбинации геометрических тел",
                "Базовый",
                "body-combinations-ball-cube",
                baseQuestion,
                $"V = {vBase.Edge}^3",
                vBase.Volume.ToString(),
                baseParameters);
        }

        // ----------------------------------------------------------------------
        // 97. СТЕПЕНЬ ЧИСЛА: КВАДРАТ И КУБ (math-05-powers)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GenerateMath05PowersTask(string difficulty)
        {
            string diff = (difficulty ?? "").Trim().ToLowerInvariant();

            const string topicId = "math-05-powers";
            const string topicName = "Степень числа с натуральным показателем: квадрат и куб";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = _rnd.Next(4, 9);
                int b = _rnd.Next(2, a);
                int answerValue = a * a + a * b + b * b;
                string answer = answerValue.ToString();

                string question =
                    $"Вычислите значение выражения: " +
                    $"$\\frac{{{a}^3-{b}^3}}{{{a}-{b}}}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "powers-difference-cubes",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(3, 9);
                int b = _rnd.Next(2, 6);
                int answerValue = 2 * a * a + b * b;
                string answer = answerValue.ToString();

                string question =
                    $"Найдите значение числового выражения: " +
                    $"$2\\cdot {a}^2+{b}^2$.";

                var parameters = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "powers-multistep",
                    question, answer, parameters);
            }

            int aBase = _rnd.Next(5, 12);
            int bBase = _rnd.Next(2, aBase);
            int directAnswer = aBase * aBase - bBase * bBase;
            string answerBasic = directAnswer.ToString();

            string questionBasic =
                $"Вычислите: ${aBase}^2-{bBase}^2$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a", aBase },
        { "b", bBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "powers-direct-subtraction",
                questionBasic, answerBasic, basicParameters);
        }

        // ----------------------------------------------------------------------
        // 98. НАХОЖДЕНИЕ ЧИСЛА ПО ПРОЦЕНТУ (math-06-percents-basic)
        // ----------------------------------------------------------------------
        private static GeneratedMathModel GeneratePercentsBasicTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-percents-basic";
            const string topicName = "Проценты: базовые понятия и вычисления";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int baseN = _rnd.Next(2, 6) * 100;
                int p2 = new[] { 10, 20, 30 }[_rnd.Next(3)];
                int intermediate = baseN * p2 / 100;
                int p1 = new[] { 25, 50 }[_rnd.Next(2)];
                int answerValue = intermediate * 100 / p1;

                string answer = answerValue.ToString();
                string question =
                    $"Найдите число, ${p1}\\%$ которого составляют " +
                    $"${p2}\\%$ от числа ${baseN}$.";

                var parameters = new Dictionary<string, object>
        {
            { "baseN", baseN },
            { "p2", p2 },
            { "intermediate", intermediate },
            { "p1", p1 },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "pct-find-from-percentage-of-number",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int total = _rnd.Next(4, 10) * 25;
                int pct = new[] { 12, 16, 24, 32, 48 }[_rnd.Next(5)];
                int part = total * pct / 100;
                string answer = pct.ToString();

                string question =
                    $"Сколько процентов число ${part}$ составляет от числа ${total}$?";

                var parameters = new Dictionary<string, object>
        {
            { "total", total },
            { "part", part },
            { "pct", pct },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "pct-ratio-two-numbers",
                    question, answer, parameters);
            }

            int pBase = new[] { 10, 20, 25, 50 }[_rnd.Next(4)];
            int fullNum = _rnd.Next(3, 12) * 40;
            int partVal = fullNum * pBase / 100;
            string answerBasic = fullNum.ToString();

            string questionBasic =
                $"Найдите число, если ${pBase}\\%$ этого числа равны ${partVal}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "pBase", pBase },
        { "partVal", partVal },
        { "fullNum", fullNum },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "pct-find-whole-by-part",
                questionBasic, answerBasic, basicParameters);
        }

        // ============================================================
        // 13.1 GenerateGeom07CircleTask
        // ============================================================
        private static GeneratedMathModel GenerateGeom07CircleTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const int radius = 13;
                const int side1 = 10;
                const int side2 = 24;
                const int answer = 240;

                string question =
                    "В окружность радиуса 13 см вписан прямоугольник. " +
                    "Одна сторона равна 10 см. Найдите площадь прямоугольника.";

                var p = new Dictionary<string, object>
        {
            { "radius", radius },
            { "side1", side1 },
            { "side2", side2 }
        };

                return CreateStructuredModel(
                    "geom-07-circle",
                    "Окружность и круг",
                    "Сложный",
                    "circle-inscribed-rectangle-area",
                    question,
                    "S = 10 * 24",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int radius = 5;
                const int chord = 6;
                const int answer = 16;

                string question =
                    "Центр O окружности соединён с концами хорды AB. " +
                    "OA = OB = 5 см, AB = 6 см. Найдите периметр треугольника OAB.";

                var p = new Dictionary<string, object>
        {
            { "radius", radius },
            { "chord", chord }
        };

                return CreateStructuredModel(
                    "geom-07-circle",
                    "Окружность и круг",
                    "Средний",
                    "circle-chord-triangle-perimeter",
                    question,
                    "P = 5 + 5 + 6",
                    answer.ToString(),
                    p);
            }

            const int diameter = 16;
            const int answerBasic = 8;

            string baseQuestion =
                "Диаметр окружности равен 16 см. Найдите радиус.";

            var baseParameters = new Dictionary<string, object>
    {
        { "diameter", diameter }
    };

            return CreateStructuredModel(
                "geom-07-circle",
                "Окружность и круг",
                "Базовый",
                "circle-diameter-radius",
                baseQuestion,
                "R = d / 2",
                answerBasic.ToString(),
                baseParameters);
        }

        // ============================================================
        // 13.2 GenerateGeom08CircleTangentTask
        // ============================================================
        private static GeneratedMathModel GenerateGeom08CircleTangentTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const int r1 = 9;
                const int r2 = 4;
                const int tangent = 12;

                string question =
                    "Две окружности радиусов 9 см и 4 см внешне касаются. " +
                    "Общая внешняя касательная касается их в точках A и B. " +
                    "Найдите длину AB.";

                var p = new Dictionary<string, object>
        {
            { "r1", r1 },
            { "r2", r2 },
            { "tangent", tangent }
        };

                return CreateStructuredModel(
                    "geom-08-circle-tangent",
                    "Касательная к окружности",
                    "Сложный",
                    "circle-tangent-external-common-tangent",
                    question,
                    "AB = sqrt((9 + 4)^2 - (9 - 4)^2)",
                    tangent.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int radius = 6;
                const int tangent = 8;
                const int distance = 10;

                string question =
                    "Из точки M к окружности радиуса 6 см проведена касательная " +
                    "длиной 8 см. Найдите расстояние OM.";

                var p = new Dictionary<string, object>
        {
            { "radius", radius },
            { "tangent", tangent },
            { "distance", distance }
        };

                return CreateStructuredModel(
                    "geom-08-circle-tangent",
                    "Касательная к окружности",
                    "Средний",
                    "geom08-circle-tangent-external-point-pyth",
                    question,
                    "OM = sqrt(6^2 + 8^2)",
                    distance.ToString(),
                    p);
            }

            const int answerBasic = 90;

            string baseQuestion =
                "Какой угол образует радиус, проведённый в точку касания, " +
                "с касательной прямой?";

            return CreateStructuredModel(
                "geom-08-circle-tangent",
                "Касательная к окружности",
                "Базовый",
                "circle-tangent-radius-perpendicular",
                baseQuestion,
                "angle = 90",
                answerBasic.ToString(),
                new Dictionary<string, object>());
        }

        // ============================================================
        // 13.3 GenerateRationalExpressionsTask
        // ============================================================
        private static GeneratedMathModel GenerateRationalExpressionsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const string answer = "\\frac{x+5}{x+3}";
                const string question =
                    "Упростите выражение: " +
                    "$\\frac{x^2-9}{x^2-6x+9}\\cdot\\frac{x-3}{x+3}" +
                    "+\\frac{4}{x+3}-\\frac{2}{x+3}$.";

                return CreateStructuredModel(
                    "alg-09-rational-expressions",
                    "Рациональные дроби и преобразования рациональных выражений",
                    "Сложный",
                    "rational-expressions-four-operations",
                    question,
                    "Рациональное выражение",
                    answer,
                    new Dictionary<string, object>());
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const string answer = "\\frac{3x-1}{x^2-1}";
                const string question =
                    "Выполните сложение: " +
                    "$\\frac{1}{x-1}+\\frac{2}{x+1}$.";

                return CreateStructuredModel(
                    "alg-09-rational-expressions",
                    "Рациональные дроби и преобразования рациональных выражений",
                    "Средний",
                    "rational-expressions-different-denominators",
                    question,
                    "Рациональное выражение",
                    answer,
                    new Dictionary<string, object>());
            }

            const string baseAnswer = "2a";
            const string baseQuestion =
                "Сократите дробь: $\\frac{4a^2}{2a}$.";

            return CreateStructuredModel(
                "alg-09-rational-expressions",
                "Рациональные дроби и преобразования рациональных выражений",
                "Базовый",
                "rational-expressions-basic-cancel",
                baseQuestion,
                "Рациональная дробь",
                baseAnswer,
                new Dictionary<string, object>());
        }

        // ============================================================
        // 13.4 GenerateRationalEquationsTask
        // ============================================================
        private static GeneratedMathModel GenerateRationalEquationsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const string answer = "-1-\\sqrt5; -1+\\sqrt5";
                const string question =
                    "Решите уравнение: " +
                    "$\\frac{1}{x^2+2x}+\\frac{3}{x^2+2x}=1$.";

                return CreateStructuredModel(
                    "alg-09-rational-equations",
                    "Дробно-рациональные уравнения",
                    "Сложный",
                    "rational-equations-substitution",
                    question,
                    "Дробно-рациональное уравнение",
                    answer,
                    new Dictionary<string, object>());
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const string answer = "4";
                const string question =
                    "Решите уравнение: " +
                    "$\\frac{x^2-3x+2}{x-1}=2$.";

                return CreateStructuredModel(
                    "alg-09-rational-equations",
                    "Дробно-рациональные уравнения",
                    "Средний",
                    "rational-equations-quadratic-odz",
                    question,
                    "Дробно-рациональное уравнение",
                    answer,
                    new Dictionary<string, object>());
            }

            const string baseAnswer = "-3";
            const string baseQuestion =
                "Решите уравнение: $\\frac{x^2-9}{x-3}=0$.";

            return CreateStructuredModel(
                "alg-09-rational-equations",
                "Дробно-рациональные уравнения",
                "Базовый",
                "rational-equations-zero-fraction",
                baseQuestion,
                "Дробно-рациональное уравнение",
                baseAnswer,
                new Dictionary<string, object>());
        }

        // ============================================================
        // 13.5 GenerateInscribedCircumscribedCirclesTask
        // ============================================================
        private static GeneratedMathModel GenerateInscribedCircumscribedCirclesTask(
    string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const int a = 12;
                const int b = 16;
                const int c = 20;
                const int r = 4;
                const int R = 10;
                const string answer = "2\\sqrt5";

                string question =
                    "В прямоугольном треугольнике с катетами 12 см и 16 см " +
                    "найдите расстояние между центрами вписанной и описанной окружностей.";

                var p = new Dictionary<string, object>
        {
            { "a", a },
            { "b", b },
            { "c", c },
            { "r", r },
            { "R", R }
        };

                return CreateStructuredModel(
                    "geom-09-inscribed-circumscribed-circles",
                    "Вписанная и описанная окружности треугольника",
                    "Сложный",
                    "inscribed-circumscribed-euler",
                    question,
                    "OI = sqrt(R * (R - 2*r))",
                    answer,
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int side = 10;
                const int baseLength = 12;
                const int height = 8;
                const int radius = 3;

                string question =
                    "В равнобедренном треугольнике боковые стороны равны 10 см, " +
                    "основание равно 12 см. Найдите радиус вписанной окружности.";

                var p = new Dictionary<string, object>
        {
            { "side", side },
            { "base", baseLength },
            { "height", height },
            { "radius", radius }
        };

                return CreateStructuredModel(
                    "geom-09-inscribed-circumscribed-circles",
                    "Вписанная и описанная окружности треугольника",
                    "Средний",
                    "inscribed-circumscribed-isosceles",
                    question,
                    "r = S / p",
                    radius.ToString(),
                    p);
            }

            const int hypotenuse = 10;
            const int answerBasic = 5;

            string baseQuestion =
                "Гипотенуза прямоугольного треугольника равна 10 см. " +
                "Найдите радиус описанной окружности.";

            var baseParameters = new Dictionary<string, object>
    {
        { "hypotenuse", hypotenuse },
        { "radius", answerBasic }
    };

            return CreateStructuredModel(
                "geom-09-inscribed-circumscribed-circles",
                "Вписанная и описанная окружности треугольника",
                "Базовый",
                "inscribed-circumscribed-right-triangle",
                baseQuestion,
                "R = c / 2",
                answerBasic.ToString(),
                baseParameters);
        }

        // ============================================================
        // 13.6 GenerateCirclesQuadrilateralsTask
        // ============================================================
        private static GeneratedMathModel GenerateCirclesQuadrilateralsTask(
    string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const int segment1 = 1;
                const int segment2 = 4;
                const int height = 4;
                const int baseDifference = 3;
                const int baseSum = 9;
                const int answer = 18;

                string question =
                    "Окружность, вписанная в прямоугольную трапецию, делит " +
                    "большую боковую сторону точкой касания на отрезки 1 см и 4 см. " +
                    "Найдите площадь трапеции.";

                var p = new Dictionary<string, object>
        {
            { "segment1", segment1 },
            { "segment2", segment2 },
            { "height", height },
            { "baseDifference", baseDifference },
            { "baseSum", baseSum }
        };

                return CreateStructuredModel(
                    "geom-09-circles-quadrilaterals",
                    "Окружности и четырёхугольники",
                    "Сложный",
                    "circles-quad-right-trapezoid",
                    question,
                    "S = (a + b) * h / 2",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int base1 = 4;
                const int base2 = 16;
                const int leg = 10;
                const int height = 8;
                const int answer = 80;

                string question =
                    "В равнобедренную трапецию с основаниями 4 см и 16 см " +
                    "вписана окружность. Найдите площадь трапеции.";

                var p = new Dictionary<string, object>
        {
            { "base1", base1 },
            { "base2", base2 },
            { "leg", leg },
            { "height", height }
        };

                return CreateStructuredModel(
                    "geom-09-circles-quadrilaterals",
                    "Окружности и четырёхугольники",
                    "Средний",
                    "circles-quad-isosceles-trapezoid",
                    question,
                    "S = (a + b) * h / 2",
                    answer.ToString(),
                    p);
            }

            const int angle = 76;
            const int answerBasic = 104;

            string baseQuestion =
                "Четырёхугольник вписан в окружность. Один из его углов равен 76°. " +
                "Найдите противоположный угол.";

            var baseParameters = new Dictionary<string, object>
    {
        { "angle", angle }
    };

            return CreateStructuredModel(
                "geom-09-circles-quadrilaterals",
                "Окружности и четырёхугольники",
                "Базовый",
                "circles-quad-opposite-angle",
                baseQuestion,
                "oppositeAngle = 180 - angle",
                answerBasic.ToString(),
                baseParameters);
        }

        // ============================================================
        // 13.7 GenerateAlg10IrrationalEquationsTask
        // ============================================================
        private static GeneratedMathModel GenerateAlg10IrrationalEquationsTask(
    string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                const int answer = 1;

                string question =
                    "Решите уравнение: " +
                    "$\\sqrt{x+3}+\\sqrt{3x-2}=\\sqrt{4x+5}$.";

                return CreateStructuredModel(
                    "alg-10-irrational-equations",
                    "Иррациональные уравнения",
                    "Сложный",
                    "irrational-two-squarings",
                    question,
                    "Иррациональное уравнение",
                    answer.ToString(),
                    new Dictionary<string, object>());
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int answer = 3;

                string question =
                    "Решите уравнение: $\\sqrt{2x^2-3x-5}=x-1$.";

                return CreateStructuredModel(
                    "alg-10-irrational-equations",
                    "Иррациональные уравнения",
                    "Средний",
                    "irrational-square-check",
                    question,
                    "Иррациональное уравнение",
                    answer.ToString(),
                    new Dictionary<string, object>());
            }

            const int baseAnswer = 9;

            string baseQuestion = "Решите уравнение: $\\sqrt{x}=3$.";

            return CreateStructuredModel(
                "alg-10-irrational-equations",
                "Иррациональные уравнения",
                "Базовый",
                "irrational-basic",
                baseQuestion,
                "sqrt(x) = 3",
                baseAnswer.ToString(),
                new Dictionary<string, object>());
        }

        // ============================================================
        // 13.8 GenerateAlg11PowerFunctionTask
        // ============================================================
        private static GeneratedMathModel GenerateAlg11PowerFunctionTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                string answer =
                    "(-\\infty;-4)\\cup(-4;-3)\\cup(-3;1]\\cup(4;+\\infty)";

                string q =
                    "Найдите область определения функции: " +
                    "$f(x)=(x^2-5x+4)^{\\frac{23}{10}}" +
                    "-\\left(\\frac{16-x^2}{x+3}\\right)^{-\\frac37}$.";

                var p = new Dictionary<string, object>();

                return CreateStructuredModel(
                    "alg-11-power-function",
                    "Степенная функция и её свойства",
                    "Сложный",
                    "power-function-domain-combined",
                    q,
                    "Область определения функции",
                    answer,
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                string answer = "[4;+\\infty)";

                string q =
                    "Найдите область определения функции: " +
                    "$y=(x^2-5x+4)^{\\frac{17}{10}}" +
                    "+(2x-6)^{-\\sqrt3}$.";

                var p = new Dictionary<string, object>();

                return CreateStructuredModel(
                    "alg-11-power-function",
                    "Степенная функция и её свойства",
                    "Средний",
                    "power-function-domain-medium",
                    q,
                    "Область определения функции",
                    answer,
                    p);
            }

            const int x = 4;
            const int answerBasic = 8;

            string qBasic =
                "Для функции $f(x)=x^{\\frac32}$ найдите $f(4)$.";

            var baseParameters = new Dictionary<string, object>
    {
        { "x", x }
    };

            return CreateStructuredModel(
                "alg-11-power-function",
                "Степенная функция и её свойства",
                "Базовый",
                "power-function-value-basic",
                qBasic,
                "f(4)",
                answerBasic.ToString(),
                baseParameters);
        }

        // Выделенный генератор для пирамид (устраняет подмену на сечения)
        private static GeneratedMathModel GeneratePyramidTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = 6;
                int l = 5;
                int h = 4;
                int answer = 48;

                string q =
                    $"В правильной четырёхугольной пирамиде сторона основания равна " +
                    $"${a}$ см, а апофема — ${l}$ см. Найдите объём пирамиды.";

                var p = new Dictionary<string, object>
        {
            { "a", a },
            { "l", l },
            { "h", h }
        };

                return CreateStructuredModel(
                    "geom-11-pyramid",
                    "Пирамида и усечённая пирамида",
                    "Сложный",
                    "pyramid-volume-via-apothem",
                    q,
                    "V = 1/3 * a^2 * h",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a = _rnd.Next(4, 9) * 2;
                int l = _rnd.Next(5, 12);
                int answer = 2 * a * l;

                string q =
                    $"В правильной четырёхугольной пирамиде сторона основания равна " +
                    $"${a}$ см, а апофема равна ${l}$ см. " +
                    "Найдите площадь боковой поверхности пирамиды.";

                var p = new Dictionary<string, object>
        {
            { "a", a },
            { "l", l }
        };

                return CreateStructuredModel(
                    "geom-11-pyramid",
                    "Пирамида и усечённая пирамида",
                    "Средний",
                    "pyramid-lateral-surface-regular",
                    q,
                    "S_bok = 2*a*l",
                    answer.ToString(),
                    p);
            }

            int aBase = _rnd.Next(3, 8) * 2;
            int hBase = 3 * _rnd.Next(2, 5);
            int baseArea = aBase * aBase;
            int answerBase = baseArea * hBase / 3;

            string qBase =
                $"Площадь основания правильной четырёхугольной пирамиды равна " +
                $"${baseArea}$ см$^2$, а высота равна ${hBase}$ см. " +
                "Найдите объём пирамиды.";

            var baseParameters = new Dictionary<string, object>
    {
        { "baseArea", baseArea },
        { "h", hBase }
    };

            return CreateStructuredModel(
                "geom-11-pyramid",
                "Пирамида и усечённая пирамида",
                "Базовый",
                "pyramid-direct-volume",
                qBase,
                "V = 1/3 * S_base * h",
                answerBase.ToString(),
                baseParameters);
        }

        // Выделенный генератор для конуса (устраняет подмену на цилиндр/шар)
        private static GeneratedMathModel GenerateConeTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int r = 3;
                int l = 5;
                int answer = r * (r + l);

                string q =
                    $"Радиус основания конуса равен ${r}$ см, а образующая равна " +
                    $"${l}$ см. Найдите площадь полной поверхности конуса " +
                    "(в ответе запишите $\\frac{S}{\\pi}$).";

                var p = new Dictionary<string, object>
        {
            { "r", r },
            { "l", l }
        };

                return CreateStructuredModel(
                    "geom-11-cone",
                    "Конус и усечённый конус",
                    "Сложный",
                    "cone-total-surface",
                    q,
                    "S/pi = r*(r+l)",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int r = 6;
                int h = 8;
                int l = 10;
                int answer = r * l;

                string q =
                    $"Высота конуса равна ${h}$ см, а радиус основания — ${r}$ см. " +
                    "Найдите площадь боковой поверхности конуса " +
                    "(в ответе запишите $\\frac{S}{\\pi}$).";

                var p = new Dictionary<string, object>
        {
            { "r", r },
            { "h", h },
            { "l", l }
        };

                return CreateStructuredModel(
                    "geom-11-cone",
                    "Конус и усечённый конус",
                    "Средний",
                    "cone-lateral-surface-pyth",
                    q,
                    "S_side/pi = r*l",
                    answer.ToString(),
                    p);
            }

            int rBase = _rnd.Next(2, 6);
            int hBase = 3 * _rnd.Next(2, 5);
            int answerBase = rBase * rBase * hBase / 3;

            string qBase =
                $"Радиус основания конуса равен ${rBase}$ см, а высота — " +
                $"${hBase}$ см. Найдите объём конуса " +
                "(в ответе запишите $\\frac{V}{\\pi}$).";

            var baseParameters = new Dictionary<string, object>
    {
        { "r", rBase },
        { "h", hBase }
    };

            return CreateStructuredModel(
                "geom-11-cone",
                "Конус и усечённый конус",
                "Базовый",
                "cone-direct-volume",
                qBase,
                "V/pi = r^2*h/3",
                answerBase.ToString(),
                baseParameters);
        }

        // Выделенный генератор для сферы и шара
        private static GeneratedMathModel GenerateSphereBallTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int R = 10;
                int dist = 6;
                int rSection = 8;
                int answer = rSection * rSection;

                string q =
                    $"Шар радиусом ${R}$ см пересечён плоскостью на расстоянии " +
                    $"${dist}$ см от центра. Найдите площадь получившегося кругового " +
                    "сечения (в ответе запишите $\\frac{S}{\\pi}$).";

                var p = new Dictionary<string, object>
        {
            { "R", R },
            { "dist", dist },
            { "rSection", rSection }
        };

                return CreateStructuredModel(
                    "geom-11-sphere-ball",
                    "Сфера и шар",
                    "Сложный",
                    "sphere-plane-section-area",
                    q,
                    "S/pi = r_section^2",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int R = 3;
                int answer = 4 * R * R * R / 3;

                string q =
                    $"Радиус шара равен ${R}$ см. Найдите объём шара " +
                    "(в ответе запишите $\\frac{V}{\\pi}$).";

                var p = new Dictionary<string, object>
        {
            { "R", R }
        };

                return CreateStructuredModel(
                    "geom-11-sphere-ball",
                    "Сфера и шар",
                    "Средний",
                    "sphere-ball-volume-exact",
                    q,
                    "V/pi = 4*R^3/3",
                    answer.ToString(),
                    p);
            }

            int rBase = _rnd.Next(3, 9);
            int answerBase = 4 * rBase * rBase;

            string qBase =
                $"Радиус сферы равен ${rBase}$ см. Найдите площадь её поверхности " +
                "(в ответе запишите $\\frac{S}{\\pi}$).";

            var baseParameters = new Dictionary<string, object>
    {
        { "R", rBase }
    };

            return CreateStructuredModel(
                "geom-11-sphere-ball",
                "Сфера и шар",
                "Базовый",
                "sphere-surface-area-direct",
                qBase,
                "S/pi = 4*R^2",
                answerBase.ToString(),
                baseParameters);
        }

        // Выделенный генератор для правильных многогранников
        private static GeneratedMathModel GenerateRegularPolyhedraTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int a = 6;
                int answer = a * a;

                string q =
                    $"Ребро правильного тетраэдра равно ${a}$ см. Найдите площадь " +
                    "его полной поверхности (в ответе запишите " +
                    "$\\frac{S}{\\sqrt{3}}$).";

                var p = new Dictionary<string, object>
        {
            { "a", a }
        };

                return CreateStructuredModel(
                    "geom-11-regular-polyhedra",
                    "Правильные многогранники",
                    "Сложный",
                    "regular-polyhedra-tetrahedron-surface",
                    q,
                    "S/sqrt(3) = a^2",
                    answer.ToString(),
                    p);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                const int vertices = 20;
                const int faces = 12;
                const int answer = 30;

                string q =
                    "Правильный додекаэдр имеет 12 граней и 20 вершин. " +
                    "Сколько рёбер имеет правильный додекаэдр?";

                var p = new Dictionary<string, object>
        {
            { "vertices", vertices },
            { "faces", faces }
        };

                return CreateStructuredModel(
                    "geom-11-regular-polyhedra",
                    "Правильные многогранники",
                    "Средний",
                    "regular-polyhedra-euler-dodecahedron",
                    q,
                    "E = V + F - 2",
                    answer.ToString(),
                    p);
            }

            const int cubeEdges = 12;
            const string question =
                "Сколько рёбер имеет правильный гексаэдр (куб)?";

            var baseParameters = new Dictionary<string, object>();

            return CreateStructuredModel(
                "geom-11-regular-polyhedra",
                "Правильные многогранники",
                "Базовый",
                "regular-polyhedra-cube-edges",
                question,
                "Количество рёбер куба",
                cubeEdges.ToString(),
                baseParameters);
        }

        // Обеспечивает покрытие и дробно-рациональных, и биквадратных уравнений
        private static GeneratedMathModel GenerateFractionalAndBiquadraticTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { k = 2, t1 = 3, t2 = -1, answer = "-1; 1; 3",
                  equation = "(x^2 - 2x)^2 - 2(x^2 - 2x) - 3 = 0" },

            new { k = 3, t1 = 4, t2 = -2, answer = "-1; 1; 2; 4",
                  equation = "(x^2 - 3x)^2 - 2(x^2 - 3x) - 8 = 0" },

            new { k = 4, t1 = 5, t2 = -3, answer = "-1; 1; 3; 5",
                  equation = "(x^2 - 4x)^2 - 2(x^2 - 4x) - 15 = 0" }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-08-frac-biquad-hard", variants.Length)
                ];

                var q =
                    $"Решите уравнение: ${v.equation}$";

                var p = new Dictionary<string, object>
                {
                    ["k"] = v.k,
                    ["t1"] = v.t1,
                    ["t2"] = v.t2,
                    ["answer"] = v.answer,
                    ["equation"] = v.equation
                };

                var structured = SolutionEngine.BuildSolution(
                    "rational-reducible-composite-substitution",
                    p,
                    q,
                    v.answer,
                    "Сложный");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-fractional-eq",
                    TopicName = "Целые рациональные и биквадратные уравнения",
                    Difficulty = "Сложный",
                    TemplateId = "rational-reducible-composite-substitution",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = v.answer,
                    EquationPlain = v.equation,
                    StructuredSolution = structured
                };
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int r1 = _rnd.Next(1, 4);
                int r2 = _rnd.Next(r1 + 1, 5);

                int B = r1 * r1 + r2 * r2;
                int C = r1 * r1 * r2 * r2;

                string equation = $"x^4 - {B}x^2 + {C} = 0";
                string answer = $"-{r2}; -{r1}; {r1}; {r2}";

                string q = $"Решите биквадратное уравнение: ${equation}$";

                var p = new Dictionary<string, object>
                {
                    ["r1"] = r1,
                    ["r2"] = r2,
                    ["B"] = B,
                    ["C"] = C
                };

                var structured = SolutionEngine.BuildSolution(
                    "fractional-biquad-medium",
                    p, q, answer, "Средний");

                return new GeneratedMathModel
                {
                    TopicId = "alg-08-fractional-eq",
                    TopicName = "Целые рациональные и биквадратные уравнения",
                    Difficulty = "Средний",
                    TemplateId = "fractional-biquad-medium",
                    QuestionLatex = q,
                    SolutionLatex = structured.ToFormattedLatexString(),
                    AnswerLatex = answer,
                    EquationPlain = equation,
                    StructuredSolution = structured
                };
            }

            int r = _rnd.Next(2, 6);
            int r4 = r * r * r * r;

            string baseEquation = $"x^4 - {r4} = 0";
            string baseAnswer = $"-{r}; {r}";
            string baseQuestion = $"Решите уравнение: ${baseEquation}$";

            var basicParameters = new Dictionary<string, object>
            {
                ["r"] = r,
                ["r4"] = r4
            };

            var basicStructured = SolutionEngine.BuildSolution(
                "fractional-biquad-basic",
                basicParameters,
                baseQuestion,
                baseAnswer,
                "Базовый");

            return new GeneratedMathModel
            {
                TopicId = "alg-08-fractional-eq",
                TopicName = "Целые рациональные и биквадратные уравнения",
                Difficulty = "Базовый",
                TemplateId = "fractional-biquad-basic",
                QuestionLatex = baseQuestion,
                SolutionLatex = basicStructured.ToFormattedLatexString(),
                AnswerLatex = baseAnswer,
                EquationPlain = baseEquation,
                StructuredSolution = basicStructured
            };
        }

        // Покрывает и аксиомы, и сечения
        private static GeneratedMathModel GenerateSpatialFiguresAxiomsSectionsTask(string difficulty)
        {
            int variant = GetNextSubtypeIndex("geom-10-axioms-sections", 2);
            var model = (variant == 0)
                ? GenerateStereometryAxiomsTask(difficulty)
                : GenerateCrossSectionsTask(difficulty);

            model.TopicId = "geom-10-spatial-figures-axioms-sections";
            model.TopicName = "Пространственные фигуры, аксиомы стереометрии и сечения многогранников";
            return model;
        }

        // Покрывает и параллельность прямой плоскости, и параллельность плоскостей
        private static GeneratedMathModel GenerateParallelLinePlaneAndPlanesTask(string difficulty)
        {
            int variant = GetNextSubtypeIndex("geom-10-parallel-combined", 2);
            var model = (variant == 0)
                ? GenerateParallelLinePlaneTask(difficulty)
                : GenerateParallelPlanesTask(difficulty);

            model.TopicId = "geom-10-parallel-line-plane-and-planes";
            model.TopicName = "Параллельность прямой и плоскости, параллельность плоскостей";
            return model;
        }

        private static void RegisterAll98Generators()
        {
            // --- 5 КЛАСС (11 тем) ---
            _dispatchTable["math-05-nat-ops"] = GenerateNatOpsTask;
            _dispatchTable["math-05-rounding"] = GenerateRoundingTask;
            _dispatchTable["math-05-div-remainder"] = GenerateDivRemainderTask;
            _dispatchTable["math-05-powers"] = GenerateMath05PowersTask;
            _dispatchTable["math-05-divisibility"] = GenerateDivisibilityTask;
            _dispatchTable["math-05-primes-gcd-lcm"] = GenerateGcdLcmTask;
            _dispatchTable["math-05-equations"] = GenerateMath05EquationsTask;
            _dispatchTable["math-05-word-sum-diff-parts"] = GenerateSumDiffPartsTask;
            _dispatchTable["math-05-motion-formulas"] = GenerateMotionFormulasTask;
            _dispatchTable["math-05-geometry-basic"] = GenerateRectangleGeometryTask;
            _dispatchTable["math-05-fractions-basic"] = GenerateFractionsBasicTask;

            // --- 6 КЛАСС (12 тем) ---
            _dispatchTable["math-06-dec-ops"] = GenerateDecOpsTask;
            _dispatchTable["math-06-dec-mult-div"] = GenerateDecimalsTask;
            _dispatchTable["math-06-fract-mixed-ops"] = GenerateFractMixedOpsTask;
            _dispatchTable["math-06-percents-basic"] = GeneratePercentsBasicTask;
            _dispatchTable["math-06-percents-tasks"] = GeneratePercentTask;
            _dispatchTable["math-06-proportions"] = GenerateProportionsTask;
            _dispatchTable["math-06-prop-dependence"] = GeneratePropDependenceTask;
            _dispatchTable["math-06-prop-division"] = GeneratePropDivisionTask;
            _dispatchTable["math-06-circle-geometry"] = GenerateMath06CircleGeometryTask;
            _dispatchTable["math-06-rational-ops"] = GenerateRationalOpsTask;
            _dispatchTable["math-06-equations-brackets"] = GenerateMath06EquationsBracketsTask;
            _dispatchTable["math-06-coord-plane"] = GenerateCoordPlaneTask;

            // --- 7 КЛАСС (15 тем) ---
            _dispatchTable["alg-07-powers"] = GeneratePowersOperation;
            _dispatchTable["alg-07-monomials-poly"] = GenerateMonomialsPolyTask;
            _dispatchTable["alg-07-mult-formulas"] = GenerateShortMultiplicationFormulas;
            _dispatchTable["alg-07-factoring"] = GenerateFactoringTask;
            _dispatchTable["alg-07-linear-eq"] = GenerateLinearEquation;
            _dispatchTable["alg-07-linear-func"] = GenerateLinearFunctionTask;
            _dispatchTable["alg-07-linear-systems"] = GenerateLinearSystem;
            _dispatchTable["alg-07-word-problems"] = GenerateLinearWordProblemsTask;

            _dispatchTable["geom-07-basic-measure"] = GenerateBasicMeasureTask;
            _dispatchTable["geom-07-adjacent-vertical"] = GenerateAdjacentVerticalAnglesTask;
            _dispatchTable["geom-07-parallel-secant"] = GenerateParallelSecantTask;
            _dispatchTable["geom-07-triangles-elements"] = GenerateTrianglesElementsTask;
            _dispatchTable["geom-07-triangle-congruence"] = GenerateTriangleCongruenceTask;
            _dispatchTable["geom-07-right-triangle-30"] = GenerateRightTriangle30Task;
            _dispatchTable["geom-07-circle-tangent"] = GenerateCircleTangentTask;

            // --- 8 КЛАСС (15 тем) ---
            _dispatchTable["alg-08-rational-fractions"] = GenerateRationalFractionTask;
            _dispatchTable["alg-08-inverse-prop"] = GenerateInversePropTask;
            _dispatchTable["alg-08-square-roots"] = GenerateSquareRootsTask;
            _dispatchTable["alg-08-intervals"] = GenerateIntervalsTask;
            _dispatchTable["alg-08-quad-eq"] = GenerateQuadraticEquation;
            _dispatchTable["alg-08-fractional-eq"] = GenerateFractionalAndBiquadraticTask;
            _dispatchTable["alg-08-inequalities"] = GenerateLinearInequality;
            _dispatchTable["alg-08-integer-powers"] = GenerateIntegerPowersTask;
            _dispatchTable["alg-08-word-problems"] = GenerateWorkProblemsTask;
            _dispatchTable["alg-08-biquad-eq"] = GenerateBiquadraticEquation;

            _dispatchTable["geom-08-quadrilaterals"] = GenerateQuadrilateralsTask;
            _dispatchTable["geom-08-thales-midline"] = GenerateThalesMidlineTask;
            _dispatchTable["geom-08-areas"] = GeneratePolygonAreaTask;
            _dispatchTable["geom-08-pythagoras"] = GeneratePythagorasTask;
            _dispatchTable["geom-08-similar-triangles"] = GenerateSimilarTrianglesTask;
            _dispatchTable["geom-08-circle-angles-chords"] = GenerateCircleAnglesChordsTask;

            // --- 9 КЛАСС (13 тем) ---
            _dispatchTable["alg-09-function-properties"] = GenerateFunctionDomainTask;
            _dispatchTable["alg-09-quadratic-func"] = GenerateQuadraticFunctionTask;
            _dispatchTable["alg-09-quadratic-ineq"] = GenerateQuadraticInequality;
            _dispatchTable["alg-09-interval-method"] = GenerateIntervalMethodTask;
            _dispatchTable["alg-09-nonlinear-systems"] = GenerateNonlinearSystem;
            _dispatchTable["alg-09-progressions"] = GenerateProgressionsUnifiedTask;
            _dispatchTable["alg-09-complex-word-problems"] = GenerateComplexWordProblemsTask;

            _dispatchTable["geom-09-trig-basic"] = GenerateTrigBasicTask;
            _dispatchTable["geom-09-sine-cosine-laws"] = GenerateSineCosineLawsTask;
            _dispatchTable["geom-09-triangle-area-formulas"] = GenerateTriangleAreaFormulasTask;
            _dispatchTable["geom-09-regular-polygons"] = GenerateRegularPolygonsTask;
            _dispatchTable["geom-09-circle-length-area"] = GenerateCircleLengthAreaTask;
            _dispatchTable["geom-09-vectors-plane"] = GenerateVectorsTask;

            // --- 10 КЛАСС (18 тем) ---
            _dispatchTable["alg-10-radicals-n"] = GenerateRadicalsNTask;
            _dispatchTable["alg-10-rational-powers"] = GenerateRationalPowersTask;
            _dispatchTable["alg-10-trig-functions"] = GenerateTrigFunctionsPeriodTask;
            _dispatchTable["alg-10-trig-formulas"] = GenerateTrigFormulasTask;
            _dispatchTable["alg-10-inverse-trig"] = GenerateInverseTrigTask;
            _dispatchTable["alg-10-trig-eq"] = GenerateTrigonometricEquation;
            _dispatchTable["alg-10-derivative-meaning"] = GenerateDerivativeMeaningTask;
            _dispatchTable["alg-10-diff-rules"] = GenerateDerivativeTask;
            _dispatchTable["alg-10-func-analysis-deriv"] = GenerateFuncAnalysisDerivTask;

            _dispatchTable["geom-10-stereometry-axioms"] = GenerateStereometryAxiomsTask;
            _dispatchTable["geom-10-skew-lines"] = GenerateSkewLinesTask;
            _dispatchTable["geom-10-parallel-line-plane"] = GenerateParallelLinePlaneTask;
            _dispatchTable["geom-10-parallel-planes"] = GenerateParallelPlanesTask;
            _dispatchTable["geom-10-perp-line-plane"] = GeneratePerpLinePlaneTask;
            _dispatchTable["geom-10-perp-theorem-3"] = GeneratePerpTheorem3Task;
            _dispatchTable["geom-10-space-angles"] = GenerateSpaceAnglesTask;
            _dispatchTable["geom-10-space-distances"] = GenerateSpaceDistancesTask;
            _dispatchTable["geom-10-cross-sections"] = GenerateCrossSectionsTask;

            // --- 11 КЛАСС (14 тем) ---
            _dispatchTable["alg-11-exponential-func"] = GenerateExponentialFuncTask;
            _dispatchTable["alg-11-exponential-eq"] = GenerateExponentialEquation;
            _dispatchTable["alg-11-exponential-ineq"] = GenerateExponentialInequality;
            _dispatchTable["alg-11-log-calc"] = GenerateLogCalculation;
            _dispatchTable["alg-11-log-func"] = GenerateLogFunctionDomainTask;
            _dispatchTable["alg-11-log-eq"] = GenerateLogarithmicEquation;
            _dispatchTable["alg-11-log-ineq"] = GenerateLogarithmicInequality;
            _dispatchTable["alg-11-irrational-eq"] = GenerateIrrationalEquation;
            _dispatchTable["alg-11-parameters"] = GenerateParametersTask;

            _dispatchTable["geom-11-polyhedra"] = GeneratePolyhedraTask;
            _dispatchTable["geom-11-revolution-bodies"] = GenerateRevolutionBodiesTask;
            _dispatchTable["geom-11-volumes-surfaces"] = GenerateVolumesSurfacesTask;
            _dispatchTable["geom-11-body-combinations"] = GenerateBodyCombinationsTask;
            _dispatchTable["geom-11-vectors-space"] = GenerateVectorsSpaceTask;

            // Дублирующие алиасы для канонических ID из task_bank.json и topics.json
            _dispatchTable["geom-08-parallelograms"] = GenerateQuadrilateralsTask;
            _dispatchTable["geom-08-trapezoid"] = GenerateThalesMidlineTask;
            _dispatchTable["geom-08-polygon-areas"] = GeneratePolygonAreaTask;
            _dispatchTable["geom-08-similarity"] = GenerateSimilarTrianglesTask;
            _dispatchTable["geom-08-inscribed-angles"] = GenerateCircleAnglesChordsTask;
            _dispatchTable["alg-09-word-problems"] = GenerateComplexWordProblemsTask;
            _dispatchTable["geom-09-trig-right-triangle"] = GenerateTrigBasicTask;
            _dispatchTable["geom-09-sine-cosine-theorems"] = GenerateSineCosineLawsTask;
            _dispatchTable["geom-09-areas-heron"] = GenerateTriangleAreaFormulasTask;
            _dispatchTable["geom-09-regular-polygons-circles"] = GenerateRegularPolygonsTask;
            _dispatchTable["geom-09-vectors-and-methods"] = GenerateVectorsTask;
            _dispatchTable["alg-10-nth-root-and-powers"] = GenerateRadicalsNTask;
            _dispatchTable["alg-10-trig-transformations"] = GenerateTrigFormulasTask;
            _dispatchTable["alg-10-trig-equations"] = GenerateTrigonometricEquation;
            _dispatchTable["alg-10-derivative-rules-tangent"] = GenerateDerivativeTask;
            _dispatchTable["alg-10-derivative-applications"] = GenerateFuncAnalysisDerivTask;
            _dispatchTable["geom-10-spatial-figures-axioms-sections"] = GenerateSpatialFiguresAxiomsSectionsTask;
            _dispatchTable["geom-10-skew-lines-and-angles"] = GenerateSkewLinesTask;
            _dispatchTable["geom-10-parallel-line-plane-and-planes"] = GenerateParallelLinePlaneAndPlanesTask;
            _dispatchTable["geom-10-distances-in-space"] = GenerateSpaceDistancesTask;
            _dispatchTable["geom-10-line-plane-angles-and-perp-planes"] = GenerateSpaceAnglesTask;
            _dispatchTable["geom-10-coordinates-vectors-applications"] = GenerateVectorsSpaceTask;
            _dispatchTable["alg-11-rational-powers"] = GenerateRationalPowersTask;
            _dispatchTable["alg-11-exponential-function"] = GenerateExponentialFuncTask;
            _dispatchTable["alg-11-exponential-eq-ineq"] = GenerateExponentialEquation;
            _dispatchTable["alg-11-logarithm-properties"] = GenerateLogCalculation;
            _dispatchTable["alg-11-logarithmic-function"] = GenerateLogFunctionDomainTask;
            _dispatchTable["alg-11-logarithmic-eq-ineq"] = GenerateLogarithmicEquation;
            _dispatchTable["geom-11-prism"] = GeneratePolyhedraTask;
            _dispatchTable["geom-11-cylinder"] = GenerateRevolutionBodiesTask;
            _dispatchTable["geom-11-pyramid"] = GeneratePyramidTask;
            _dispatchTable["geom-11-cone"] = GenerateConeTask;
            _dispatchTable["geom-11-sphere-ball"] = GenerateSphereBallTask;
            _dispatchTable["geom-11-solid-combinations"] = GenerateBodyCombinationsTask;
            _dispatchTable["geom-11-regular-polyhedra"] = GenerateRegularPolyhedraTask;

            // ============================================================
            // КАНОНИЧЕСКИЕ ТЕМЫ, КОТОРЫЕ РАНЬШЕ НЕ БЫЛИ ЗАРЕГИСТРИРОВАНЫ
            // ============================================================

            _dispatchTable["geom-07-circle"] =
                GenerateGeom07CircleTask;

            _dispatchTable["geom-08-circle-tangent"] =
                GenerateGeom08CircleTangentTask;

            _dispatchTable["alg-09-rational-expressions"] =
                GenerateRationalExpressionsTask;

            _dispatchTable["alg-09-rational-equations"] =
                GenerateRationalEquationsTask;

            _dispatchTable["geom-09-inscribed-circumscribed-circles"] =
                GenerateInscribedCircumscribedCirclesTask;

            _dispatchTable["geom-09-circles-quadrilaterals"] =
                GenerateCirclesQuadrilateralsTask;

            _dispatchTable["alg-10-irrational-equations"] =
                GenerateAlg10IrrationalEquationsTask;

            _dispatchTable["alg-11-power-function"] =
                GenerateAlg11PowerFunctionTask;
        }

        private static GeneratedMathModel GenerateMath05EquationsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-05-equations";
            const string topicName = "Уравнения и выражения с переменными";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x0 = _rnd.Next(4, 12);
                int div = _rnd.Next(2, 6);
                int b = div * x0;
                int c = _rnd.Next(15, 45);
                int A = _rnd.Next(50, 95);
                int R = A - (b / x0 + c);

                string equation = $"{A} - ({b} : x + {c}) = {R}";
                string answer = x0.ToString();
                string question = $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x0", x0 },
            { "div", div },
            { "b", b },
            { "c", c },
            { "A", A },
            { "R", R },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "eq-nested-bracket-three-step",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int k = _rnd.Next(3, 8);
                int x0 = _rnd.Next(15, 50);
                int b = _rnd.Next(4, x0 - 3);
                int c = k * (x0 - b);

                string equation = $"{k} \\cdot (x - {b}) = {c}";
                string answer = x0.ToString();
                string question = $"Решите уравнение: ${equation}$.";

                var parameters = new Dictionary<string, object>
        {
            { "k", k },
            { "x0", x0 },
            { "b", b },
            { "c", c },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "eq-bracket-multiplier",
                    question, answer, parameters);
            }

            int xBase = _rnd.Next(14, 85);
            int aVal = _rnd.Next(25, 95);
            int sum = aVal + xBase;

            string answerBasic = xBase.ToString();
            string equationBasic = $"{aVal} + x = {sum}";
            string questionBasic = $"Решите уравнение: ${equationBasic}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "xBase", xBase },
        { "aVal", aVal },
        { "sum", sum },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "eq-single-step-addition",
                questionBasic, answerBasic, basicParameters);
        }

        private static GeneratedMathModel GenerateMath06CircleGeometryTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            const string topicId = "math-06-circle-geometry";
            const string topicName =
                "Окружность и круг: длина окружности, площадь круга, круговые диаграммы";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { r = 4, w = 1 },
            new { r = 5, w = 2 },
            new { r = 6, w = 1 },
            new { r = 3, w = 2 },
            new { r = 7, w = 3 },
            new { r = 8, w = 2 }
        };

                var v = variants[
                    GetNextSubtypeIndex("math-06-circle-geometry-hard", variants.Length)];

                int R = v.r + v.w;
                int diffSquares = R * R - v.r * v.r;
                decimal areaValue = decimal.Round(3.14m * diffSquares, 2);
                string area = areaValue.ToString("0.00", culture);
                string answer = area;

                string question =
                    $"Круглая клумба радиусом ${v.r}$ м окружена дорожкой шириной ${v.w}$ м. " +
                    "Найдите площадь дорожки, приняв π ≈ 3,14.";

                var parameters = new Dictionary<string, object>
        {
            { "r", v.r },
            { "w", v.w },
            { "R", R },
            { "diffSquares", diffSquares },
            { "area", area },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "circle-ring-area",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int d = 2;
                int revs = _rnd.Next(25, 75);

                decimal circumferenceValue = 3.14m * d;
                decimal distanceValue = circumferenceValue * revs;

                string circumference =
                    circumferenceValue.ToString("0.00", culture);
                string distance =
                    distanceValue.ToString("0.00", culture);

                string answer = revs.ToString();

                string question =
                    $"Диаметр колеса равен ${d}$ м. Сколько полных оборотов оно сделает " +
                    $"на дистанции ${distance}$ м, считая π ≈ 3,14?";

                var parameters = new Dictionary<string, object>
        {
            { "d", d },
            { "distance", distance },
            { "circumference", circumference },
            { "revs", revs },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "circle-wheel-revolutions",
                    question, answer, parameters);
            }

            int radius = _rnd.Next(3, 8);
            int radiusSquared = radius * radius;

            decimal areaValueBasic =
                decimal.Round(3.14m * radiusSquared, 2);

            string areaBasic =
                areaValueBasic.ToString("0.00", culture);

            string questionBasic =
                $"Найдите площадь круга радиусом ${radius}$ см, приняв π ≈ 3,14.";

            var basicParameters = new Dictionary<string, object>
    {
        { "radius", radius },
        { "radiusSquared", radiusSquared },
        { "area", areaBasic },
        { "answer", areaBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "circle-direct-area",
                questionBasic, areaBasic, basicParameters);
        }

        private static GeneratedMathModel GenerateMath06EquationsBracketsTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "math-06-equations-brackets";
            const string topicName =
                "Уравнения с рациональными числами: раскрытие скобок и перенос слагаемых";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                int x0 = _rnd.Next(-7, 8);
                int a = _rnd.Next(4, 8);
                int b = _rnd.Next(2, 6);
                int c = _rnd.Next(2, 5);

                while (a == c)
                {
                    c = _rnd.Next(2, 5);
                }

                int d = _rnd.Next(1, 5);
                int R = a * (x0 - b) - c * (x0 + d);

                string answer = x0.ToString();
                string question =
                    $"Решите уравнение: ${a}(x - {b}) - {c}(x + {d}) = {R}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x0", x0 },
            { "a", a },
            { "b", b },
            { "c", c },
            { "d", d },
            { "R", R },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "eq-brackets-two-groups-minus",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int x0 = _rnd.Next(-6, 9);
                int a = _rnd.Next(3, 6);
                int b = _rnd.Next(2, 5);
                int c = a * (x0 - b) - x0;

                string cTerm = c >= 0
                    ? $"+ {c}"
                    : $"- {Math.Abs(c)}";

                string answer = x0.ToString();
                string question =
                    $"Решите уравнение: ${a}(x - {b}) = x {cTerm}$.";

                var parameters = new Dictionary<string, object>
        {
            { "x0", x0 },
            { "a", a },
            { "b", b },
            { "c", c },
            { "cTerm", cTerm },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "eq-brackets-single-expand-transfer",
                    question, answer, parameters);
            }

            int k = -_rnd.Next(3, 8);
            int ansBase = _rnd.Next(-8, 9);
            int prod = k * ansBase;

            string answerBasic = ansBase.ToString();
            string questionBasic =
                $"Найдите корень уравнения: ${k}x = {prod}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "k", k },
        { "prod", prod },
        { "ansBase", ansBase },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "eq-brackets-single-step-negative",
                questionBasic, answerBasic, basicParameters);
        }

        private static GeneratedMathModel GenerateProgressionsUnifiedTask(string difficulty)
        {
            string diff = (difficulty ?? "").ToLowerInvariant();

            const string topicId = "alg-09-progressions";
            const string topicName = "Числовые последовательности и прогрессии";

            if (diff.Contains("сложн") || diff.Contains("hard"))
            {
                var variants = new[]
                {
            new { qText = "\\frac{1}{2}", qNum = 1, qDen = 2, multiplier = 2 },
            new { qText = "\\frac{1}{3}", qNum = 1, qDen = 3, multiplier = 2 },
            new { qText = "\\frac{2}{3}", qNum = 2, qDen = 3, multiplier = 1 },
            new { qText = "-\\frac{1}{2}", qNum = -1, qDen = 2, multiplier = 3 }
        };

                var v = variants[
                    GetNextSubtypeIndex("alg-09-progressions-hard", variants.Length)];

                int k = _rnd.Next(2, 8);
                int b1 = v.multiplier * k;
                int sum = b1 * v.qDen / (v.qDen - v.qNum);

                string answer = sum.ToString();
                string question =
                    $"Найдите сумму бесконечно убывающей геометрической прогрессии, " +
                    $"если $b_1 = {b1}$ и $q = {v.qText}$.";

                var parameters = new Dictionary<string, object>
        {
            { "b1", b1 },
            { "qText", v.qText },
            { "qNum", v.qNum },
            { "qDen", v.qDen },
            { "sum", sum },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Сложный",
                    "unified-geom-prog-infinite-sum",
                    question, answer, parameters);
            }

            if (diff.Contains("средн") || diff.Contains("medium"))
            {
                int a1 = _rnd.Next(-10, 15);
                int d = new[] { -4, -3, -2, 2, 3, 4, 5 }[_rnd.Next(7)];
                int n = _rnd.Next(8, 16);
                int an = a1 + (n - 1) * d;
                int sum = ((a1 + an) * n) / 2;

                string answer = sum.ToString();
                string question =
                    $"Найдите сумму первых ${n}$ членов арифметической прогрессии, " +
                    $"если $a_1 = {a1}$ и $d = {d}$.";

                var parameters = new Dictionary<string, object>
        {
            { "a1", a1 },
            { "d", d },
            { "n", n },
            { "an", an },
            { "sum", sum },
            { "answer", answer }
        };

                return BuildStructuredModel(
                    topicId, topicName, "Средний",
                    "unified-arith-prog-sum-first-n",
                    question, answer, parameters);
            }

            int first = _rnd.Next(-15, 25);
            int delta = new[] { -5, -4, -3, -2, 2, 3, 4, 5, 6 }[_rnd.Next(9)];
            int n1 = _rnd.Next(2, 5);
            int n2 = _rnd.Next(n1 + 2, n1 + 6);
            int term1 = first + (n1 - 1) * delta;
            int term2 = first + (n2 - 1) * delta;
            int targetN = n2 + _rnd.Next(3, 7);
            int targetVal = first + (targetN - 1) * delta;

            string answerBasic = targetVal.ToString();
            string questionBasic =
                $"В арифметической прогрессии известно, что " +
                $"$a_{{{n1}}} = {term1}$ и $a_{{{n2}}} = {term2}$. " +
                $"Найдите $a_{{{targetN}}}$.";

            var basicParameters = new Dictionary<string, object>
    {
        { "a1", first },
        { "d", delta },
        { "n1", n1 },
        { "n2", n2 },
        { "an1", term1 },
        { "an2", term2 },
        { "targetN", targetN },
        { "targetVal", targetVal },
        { "answer", answerBasic }
    };

            return BuildStructuredModel(
                topicId, topicName, "Базовый",
                "unified-arith-prog-find-term",
                questionBasic, answerBasic, basicParameters);
        }

        // Вспомогательный алгоритм Евклида для дробей
        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int temp = b;
                b = a % b;
                a = temp;
            }
            return Math.Abs(a);
        }
    }
}