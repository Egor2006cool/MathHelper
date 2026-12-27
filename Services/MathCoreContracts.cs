using System;

namespace TutorAiSystem.Services
{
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
        public int PolynomialDegree { get; set; } = -1;
        public string Variable { get; set; }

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