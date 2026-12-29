using System;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Gateway for mathematical candidates. Strict migrated topics use ProcessExactEquation
    /// and never fall back to legacy CAS or model-supplied answers.
    /// </summary>
    public static class MathCorePipeline
    {
        public static MathCoreResult ProcessExactEquation(string question)
        {
            try
            {
                var exact = ExactPolynomialEquationSolver.Solve(question);
                var result = new MathCoreResult
                {
                    OriginalQuestion = question,
                    Status = MathCoreStatus.UnsupportedTask,
                    VerificationStatus = MathVerificationStatus.NotRun,
                    Diagnostic = exact.Diagnostic,
                    PolynomialDegree = exact.PolynomialDegree,
                    Variable = exact.Variable
                };

                if (exact.Status == PolynomialSolveStatus.Solved ||
                    exact.Status == PolynomialSolveStatus.NoRealRoots ||
                    exact.Status == PolynomialSolveStatus.Identity)
                {
                    result.Status = MathCoreStatus.Verified;
                    result.VerificationStatus = MathVerificationStatus.Passed;
                    result.Answer = exact.Answer;
                    result.Solution = exact.Solution;
                    result.StructuredSolution = exact.StructuredSolution;
                    return result;
                }

                if (exact.Status == PolynomialSolveStatus.Invalid)
                    result.Status = MathCoreStatus.SolverFailed;

                return result;
            }
            catch (NotSupportedException ex)
            {
                // A candidate that is not a supported polynomial equation (for example,
                // an arithmetic expression) must continue through ProcessCandidate's
                // intake guard and legacy solver instead of aborting the generation job.
                return new MathCoreResult
                {
                    OriginalQuestion = question,
                    Status = MathCoreStatus.UnsupportedTask,
                    VerificationStatus = MathVerificationStatus.NotRun,
                    Diagnostic = ex.Message
                };
            }
        }

        public static MathCoreResult ProcessCandidate(string question)
        {
            var exactResult = ProcessExactEquation(question);
            if (exactResult.IsPublishable)
                return exactResult;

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

            if (!CasEngineService.TrySolveTaskText(question, out string answer,
                    out string solution, out StructuredSolution structured))
            {
                result.Status = MathCoreStatus.SolverFailed;
                result.Diagnostic = exactResult.Diagnostic ??
                    "Текущий решатель не смог получить кандидат ответа.";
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
            if (result == null || !result.IsPublishable) return false;
            answer = result.Answer;
            solution = result.StructuredSolution;
            return true;
        }
    }
}