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
