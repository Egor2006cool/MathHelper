using System;
using System.IO;
using System.Text;
using TutorAiSystem.Services;

namespace TutorAiSystem.Tests
{
    /// <summary>
    /// Экспортёр для второго этапа проверки MathTemplateEngine.
    /// Не проверяет математическую семантику сам: он получает реальные задачи
    /// из production-генераторов и сохраняет их для независимого валидатора.
    /// </summary>
    public static class MathTemplateEngineSemanticExport
    {
        private static readonly string[] TopicIds =
        {
            // 5 класс
            "math-05-nat-ops", "math-05-rounding", "math-05-div-remainder",
            "math-05-powers", "math-05-divisibility", "math-05-primes-gcd-lcm",
            "math-05-equations", "math-05-word-sum-diff-parts", "math-05-motion-formulas",
            "math-05-geometry-basic", "math-05-fractions-basic",

            // 6 класс
            "math-06-dec-ops", "math-06-dec-mult-div", "math-06-fract-mixed-ops",
            "math-06-percents-basic", "math-06-percents-tasks", "math-06-proportions",
            "math-06-prop-dependence", "math-06-prop-division", "math-06-circle-geometry",
            "math-06-rational-ops", "math-06-equations-brackets", "math-06-coord-plane",

            // 7 класс
            "alg-07-powers", "alg-07-monomials-poly", "alg-07-mult-formulas",
            "alg-07-factoring", "alg-07-linear-eq", "alg-07-linear-func",
            "alg-07-linear-systems", "alg-07-word-problems", "geom-07-basic-measure",
            "geom-07-adjacent-vertical", "geom-07-parallel-secant", "geom-07-triangles-elements",
            "geom-07-triangle-congruence", "geom-07-right-triangle-30", "geom-07-circle-tangent",

            // 8 класс
            "alg-08-rational-fractions", "alg-08-inverse-prop", "alg-08-square-roots",
            "alg-08-intervals", "alg-08-quad-eq", "alg-08-fractional-eq",
            "alg-08-inequalities", "alg-08-integer-powers", "alg-08-word-problems",
            "alg-08-biquad-eq", "geom-08-quadrilaterals", "geom-08-thales-midline",
            "geom-08-areas", "geom-08-pythagoras", "geom-08-similar-triangles",
            "geom-08-circle-angles-chords",

            // 9 класс
            "alg-09-function-properties", "alg-09-quadratic-func", "alg-09-quadratic-ineq",
            "alg-09-interval-method", "alg-09-nonlinear-systems", "alg-09-progressions",
            "alg-09-complex-word-problems", "geom-09-trig-basic", "geom-09-sine-cosine-laws",
            "geom-09-triangle-area-formulas", "geom-09-regular-polygons",
            "geom-09-circle-length-area", "geom-09-vectors-plane",

            // 10 класс
            "alg-10-radicals-n", "alg-10-rational-powers", "alg-10-trig-functions",
            "alg-10-trig-formulas", "alg-10-inverse-trig", "alg-10-trig-eq",
            "alg-10-derivative-meaning", "alg-10-diff-rules", "alg-10-func-analysis-deriv",
            "geom-10-stereometry-axioms", "geom-10-skew-lines", "geom-10-parallel-line-plane",
            "geom-10-parallel-planes", "geom-10-perp-line-plane", "geom-10-perp-theorem-3",
            "geom-10-space-angles", "geom-10-space-distances", "geom-10-cross-sections",

            // 11 класс
            "alg-11-exponential-func", "alg-11-exponential-eq", "alg-11-exponential-ineq",
            "alg-11-log-calc", "alg-11-log-func", "alg-11-log-eq", "alg-11-log-ineq",
            "alg-11-irrational-eq", "alg-11-parameters", "geom-11-polyhedra",
            "geom-11-revolution-bodies", "geom-11-volumes-surfaces", "geom-11-body-combinations",
            "geom-11-vectors-space"
        };

        private static readonly string[] Difficulties =
        {
            "Базовый",
            "Средний",
            "Сложный"
        };

        private const int Repeats = 20;
        private const int Seed = 20261005;

        private static string B64(string value)
        {
            if (value == null) return "";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }

        public static string Run(string outputPath)
        {
            if (string.IsNullOrWhiteSpace(outputPath))
                throw new ArgumentException("Не указан outputPath.", nameof(outputPath));

            string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            int expected = TopicIds.Length * Difficulties.Length * Repeats;
            int generated = 0;
            int exceptions = 0;
            int contractFails = 0;

            var sb = new StringBuilder();
            sb.AppendLine("Index\tTopicId\tDifficulty\tRepeat\tStatus\tExceptionType\tExceptionMessage\tTemplateId\tTopicName\tModelDifficulty\tQuestionB64\tSolutionB64\tAnswerB64\tEquationB64\tAnswerPlainB64");

            int index = 0;

            MathTemplateEngine.SetRandomSeedForTests(Seed);

            foreach (string topicId in TopicIds)
            {
                foreach (string difficulty in Difficulties)
                {
                    for (int repeat = 1; repeat <= Repeats; repeat++)
                    {
                        index++;

                        try
                        {
                            GeneratedMathModel model = MathTemplateEngine.Generate(topicId, difficulty);
                            generated++;

                            bool ok = model != null
                                      && string.Equals(model.TopicId, topicId, StringComparison.OrdinalIgnoreCase)
                                      && !string.IsNullOrWhiteSpace(model.TemplateId)
                                      && !string.IsNullOrWhiteSpace(model.QuestionLatex)
                                      && !string.IsNullOrWhiteSpace(model.SolutionLatex)
                                      && !string.IsNullOrWhiteSpace(model.AnswerLatex)
                                      && string.Equals(model.AnswerPlain, model.AnswerLatex.Trim(), StringComparison.Ordinal);

                            if (!ok)
                                contractFails++;

                            sb.Append(index).Append('\t')
                              .Append(topicId).Append('\t')
                              .Append(difficulty).Append('\t')
                              .Append(repeat).Append('\t')
                              .Append(ok ? "OK" : "CONTRACT_FAIL").Append('\t')
                              .Append("\t\t")
                              .Append(B64(model == null ? null : model.TemplateId)).Append('\t')
                              .Append(B64(model == null ? null : model.TopicName)).Append('\t')
                              .Append(B64(model == null ? null : model.Difficulty)).Append('\t')
                              .Append(B64(model == null ? null : model.QuestionLatex)).Append('\t')
                              .Append(B64(model == null ? null : model.SolutionLatex)).Append('\t')
                              .Append(B64(model == null ? null : model.AnswerLatex)).Append('\t')
                              .Append(B64(model == null ? null : model.EquationPlain)).Append('\t')
                              .Append(B64(model == null ? null : model.AnswerPlain))
                              .AppendLine();
                        }
                        catch (Exception ex)
                        {
                            exceptions++;

                            sb.Append(index).Append('\t')
                              .Append(topicId).Append('\t')
                              .Append(difficulty).Append('\t')
                              .Append(repeat).Append('\t')
                              .Append("EXCEPTION").Append('\t')
                              .Append(ex.GetType().FullName).Append('\t')
                              .Append(B64(ex.Message)).Append('\t')
                              .AppendLine("\t\t\t\t\t\t\t");
                        }
                    }
                }
            }

            File.WriteAllText(outputPath, sb.ToString(), new UTF8Encoding(false));

            Console.WriteLine("=== SEMANTIC EXPORT ===");
            Console.WriteLine("TopicId: " + TopicIds.Length);
            Console.WriteLine("Difficulty: " + Difficulties.Length);
            Console.WriteLine("Repeats: " + Repeats);
            Console.WriteLine("Expected: " + expected);
            Console.WriteLine("Generated: " + generated);
            Console.WriteLine("Exceptions: " + exceptions);
            Console.WriteLine("Contract fails: " + contractFails);
            Console.WriteLine("Output: " + Path.GetFullPath(outputPath));

            return outputPath;
        }
    }
}
