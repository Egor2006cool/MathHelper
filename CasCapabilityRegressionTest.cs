using System;
using System.Collections.Generic;
using System.Text;
using TutorAiSystem.Services;

namespace TutorAiSystem.Tests
{
    /// <summary>
    /// Изолированная диагностика CAS. Не запускается автоматически при старте сайта.
    /// В Visual Studio можно вызвать из Immediate Window:
    /// ?TutorAiSystem.Tests.CasCapabilityRegressionTest.Run()
    /// </summary>
    public static class CasCapabilityRegressionTest
    {
        private sealed class TestCase
        {
            public string Name { get; set; }
            public string Question { get; set; }
            public string ExpectedAnswer { get; set; }
            public string KnownStatus { get; set; }
        }

        public static string Run()
        {
            var report = new StringBuilder();
            int passed = 0;
            int failed = 0;
            int knownIssues = 0;

            report.AppendLine("=== CAS CAPABILITY DIAGNOSTIC ===");
            report.AppendLine("Date UTC: " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("This diagnostic does not modify production data.");
            report.AppendLine();

            var cases = new List<TestCase>
            {
                new TestCase
                {
                    Name = "Linear equation",
                    Question = "Решите уравнение $x - 5 = 0$.",
                    ExpectedAnswer = "5"
                },
                new TestCase
                {
                    Name = "Quadratic equation",
                    Question = "Решите уравнение $x^2 - 5x + 6 = 0$.",
                    ExpectedAnswer = "2; 3"
                },
                new TestCase
                {
                    Name = "Rational equation with cancellation",
                    Question = "Решите уравнение $\\frac{x^2 - 9}{x - 3} = 4$.",
                    ExpectedAnswer = "1"
                },
                new TestCase
                {
                    Name = "Extraneous root caused by denominator",
                    Question = "Решите уравнение $\\frac{x^2 - 9}{x - 3} = 0$.",
                    ExpectedAnswer = "-3"
                },
                new TestCase
                {
                    Name = "Multiple formulas in statement (extractor diagnostic)",
                    Question = "Известно, что $x = 1$. Решите уравнение $x = 2$.",
                    ExpectedAnswer = "2",
                    KnownStatus = "KNOWN_EXTRACTION_RISK"
                }
            };

            foreach (var test in cases)
            {
                try
                {
                    string answer;
                    string solution;
                    StructuredSolution structured;

                    bool success = CasEngineService.TrySolveTaskText(
                        test.Question,
                        out answer,
                        out solution,
                        out structured);

                    bool matches = success &&
                        MathAnswerComparer.AreEquivalent(answer, test.ExpectedAnswer);

                    string status;
                    if (matches)
                    {
                        status = "PASS";
                        passed++;
                    }
                    else if (!string.IsNullOrWhiteSpace(test.KnownStatus))
                    {
                        status = test.KnownStatus;
                        knownIssues++;
                    }
                    else
                    {
                        status = "FAIL";
                        failed++;
                    }

                    report.AppendLine("[" + status + "] " + test.Name);
                    report.AppendLine("  Expected: " + test.ExpectedAnswer);
                    report.AppendLine("  Success: " + success);
                    report.AppendLine("  Actual: " + (answer ?? "<null>"));
                    report.AppendLine("  Structured solution: " + (structured == null ? "null" : "present"));
                    if (!string.IsNullOrWhiteSpace(solution))
                        report.AppendLine("  Solution preview: " + Preview(solution, 220));
                    report.AppendLine();
                }
                catch (Exception ex)
                {
                    failed++;
                    report.AppendLine("[EXCEPTION] " + test.Name);
                    report.AppendLine("  " + ex.GetType().FullName + ": " + ex.Message);
                    report.AppendLine();
                }
            }

            // Проверяем преобразование вложенной дроби отдельно от решения.
            const string nestedLatex = @"\\frac{\\frac{x}{2} + 1}{x - 1}";
            string normalized = CasEngineService.ConvertLatexToCas(nestedLatex);
            report.AppendLine("[INFO] Nested fraction normalization");
            report.AppendLine("  Input: " + nestedLatex);
            report.AppendLine("  Output: " + normalized);
            report.AppendLine();

            report.AppendLine("=== SUMMARY ===");
            report.AppendLine("PASS: " + passed);
            report.AppendLine("FAIL: " + failed);
            report.AppendLine("KNOWN_ISSUES: " + knownIssues);
            report.AppendLine("Total: " + cases.Count);
            report.AppendLine();
            report.AppendLine("Important: PASS here means answer agreement for this case only; it is not a proof of general CAS correctness.");

            string result = report.ToString();
            System.Diagnostics.Debug.WriteLine(result);
            return result;
        }

        private static string Preview(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value ?? "";
            return value.Substring(0, maxLength) + "...";
        }
    }
}
