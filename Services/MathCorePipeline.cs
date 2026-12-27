using System;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Transitional gateway between task generation and the mathematical core.
    /// It deliberately labels legacy CAS output as an unverified candidate.
    /// This prevents future orchestration code from confusing "CAS returned an answer"
    /// with "the task and its solution have been independently verified".
    /// </summary>
    public static class MathCorePipeline
    {
        public static MathCoreResult ProcessCandidate(string question)
        {
            var result = new MathCoreResult
            {
                OriginalQuestion = question,
                Status = MathCoreStatus.RejectedInput,
                VerificationStatus = MathVerificationStatus.NotRun
            };

            var intake = MathTaskIntakeGuard.Inspect(question);
            if (!intake.IsAccepted)
            {
                result.Status = intake.Status == MathIntakeStatus.NoMathExpression ||
                                intake.Status == MathIntakeStatus.UnsupportedSystemShape
                    ? MathCoreStatus.UnsupportedTask
                    : MathCoreStatus.RejectedInput;
                result.Diagnostic = intake.Diagnostic;
                return result;
            }

            string answer;
            string solution;
            StructuredSolution structured;

            if (!CasEngineService.TrySolveTaskText(question, out answer, out solution, out structured))
            {
                result.Status = MathCoreStatus.SolverFailed;
                result.Diagnostic = "Текущий решатель не смог получить кандидат ответа. Это не означает, что задача не имеет решения.";
                return result;
            }

            result.Answer = answer;
            result.Solution = solution;
            result.StructuredSolution = structured;
            result.Status = MathCoreStatus.CandidateProduced;
            result.VerificationStatus = MathVerificationStatus.Pending;
            result.Diagnostic = "Получен кандидат от legacy CAS. Независимая проверка исходного условия, ОДЗ и полноты множества решений ещё не выполнена.";
            return result;
        }

        public static bool TryGetPublishableResult(MathCoreResult result, out string answer, out StructuredSolution solution)
        {
            answer = null;
            solution = null;

            if (result == null || !result.IsPublishable)
                return false;

            answer = result.Answer;
            solution = result.StructuredSolution;
            return true;
        }
    }
}
