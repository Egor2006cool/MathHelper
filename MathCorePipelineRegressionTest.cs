using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Opt-in contract tests. These tests do not invoke external AI providers.
    /// </summary>
    public static class MathCorePipelineRegressionTest
    {
        public static IList<string> Run()
        {
            var failures = new List<string>();

            var empty = MathCorePipeline.ProcessCandidate(null);
            Assert(empty.Status == MathCoreStatus.RejectedInput, "Empty input must be rejected.", failures);
            Assert(!empty.IsPublishable, "Rejected input must never be publishable.", failures);

            var ambiguous = MathCorePipeline.ProcessCandidate("Решите x = 2 и y = 3");
            Assert(ambiguous.Status == MathCoreStatus.RejectedInput, "Multiple independent relations must be rejected.", failures);
            Assert(!ambiguous.IsPublishable, "Ambiguous input must never be publishable.", failures);

            var linear = ExactPolynomialEquationSolver.Solve("Решите уравнение 2*x-6=0");
            Assert(linear.Status == PolynomialSolveStatus.Solved && linear.Answer.Contains("3"),
                "Exact linear solver must solve 2*x-6=0.", failures);

            var quadratic = ExactPolynomialEquationSolver.Solve("x^2-5*x+6=0");
            Assert(quadratic.Status == PolynomialSolveStatus.Solved &&
                   quadratic.Answer.Contains("2") && quadratic.Answer.Contains("3"),
                "Exact quadratic solver must solve x^2-5*x+6=0.", failures);

            var latexWrapped = ExactPolynomialEquationSolver.Solve(@"\\(x^{2}-5x+6=0\\)");
            Assert(latexWrapped.Status == PolynomialSolveStatus.Solved,
                "Inline LaTeX delimiters and braced exponents must be parsed.", failures);

            var noRoots = ExactPolynomialEquationSolver.Solve("x^2+1=0");
            Assert(noRoots.Status == PolynomialSolveStatus.NoRealRoots,
                "Negative discriminant must produce an explicit no-real-roots outcome.", failures);

            var radical = ExactPolynomialEquationSolver.Solve("x^2-2=0");
            Assert(radical.Status == PolynomialSolveStatus.Solved &&
                   radical.Answer.Contains(@"\sqrt{2}"),
                "Irrational quadratic roots must remain exact radicals, not decimal approximations.", failures);

            var integrated = MathCorePipeline.ProcessCandidate("x^2-5*x+6=0");
            Assert(integrated.IsPublishable,
                "An exactly solved and substituted quadratic must be publishable.", failures);

            // Even if the legacy CAS returns an answer, the result remains pending
            // until an independent verifier explicitly marks it as verified.
            var candidate = MathCorePipeline.ProcessCandidate("Решите уравнение x^2 - 5*x + 6 = 0");
            if (candidate.Status == MathCoreStatus.CandidateProduced)
            {
                Assert(candidate.VerificationStatus == MathVerificationStatus.Pending,
                    "Legacy CAS output must remain unverified.", failures);
                Assert(!candidate.IsPublishable,
                    "A solver candidate must not be published before independent verification.", failures);
            }

            return failures;
        }

        private static void Assert(bool condition, string message, IList<string> failures)
        {
            if (!condition)
                failures.Add(message);
        }
    }
}
