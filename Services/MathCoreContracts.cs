using System;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Explicit outcomes for the migration from the legacy CAS facade to the verified math core.
    /// A solver response is never treated as proof by itself.
    /// </summary>
    public enum MathCoreStatus
    {
        RejectedInput,
        UnsupportedTask,
        SolverFailed,
        CandidateProduced,
        VerificationFailed,
        Verified
    }

    public enum MathVerificationStatus
    {
        NotRun,
        Pending,
        Passed,
        Failed
    }

    public sealed class MathCoreResult
    {
        public MathCoreStatus Status { get; set; }
        public MathVerificationStatus VerificationStatus { get; set; }
        public string OriginalQuestion { get; set; }
        public string Answer { get; set; }
        public string Solution { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
        public string Diagnostic { get; set; }

        /// <summary>
        /// Only independently verified results may enter the teacher-facing task pool.
        /// </summary>
        public bool IsPublishable
        {
            get
            {
                return Status == MathCoreStatus.Verified &&
                       VerificationStatus == MathVerificationStatus.Passed &&
                       !string.IsNullOrWhiteSpace(Answer) &&
                       StructuredSolution != null;
            }
        }
    }
}
