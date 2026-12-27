using System;
using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    public class SolutionValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Issues { get; set; } = new List<string>();
    }

    public static class SolutionValidator
    {
        public static SolutionValidationResult Validate(
            string questionLatex,
            StructuredSolution solution,
            string expectedAnswer)
        {
            var result = new SolutionValidationResult { IsValid = true };

            if (solution == null)
            {
                result.IsValid = false;
                result.Issues.Add("Решение не предоставлено (null).");
                return result;
            }

            if (solution.Steps == null || solution.Steps.Count == 0)
            {
                result.IsValid = false;
                result.Issues.Add("Решение не содержит шагов.");
            }

            if (string.IsNullOrWhiteSpace(solution.FinalAnswerLatex))
            {
                result.IsValid = false;
                result.Issues.Add("Отсутствует итоговый ответ.");
            }

            for (int i = 0; i < (solution.Steps?.Count ?? 0); i++)
            {
                var step = solution.Steps[i];
                if (step.StepNumber != i + 1)
                {
                    result.IsValid = false;
                    result.Issues.Add($"Нарушена нумерация шагов: шаг {i + 1} имеет номер {step.StepNumber}.");
                }

                if (string.IsNullOrWhiteSpace(step.Title))
                {
                    result.IsValid = false;
                    result.Issues.Add($"Шаг {i + 1} не содержит заголовка/действия.");
                }

                if (string.IsNullOrWhiteSpace(step.ComputationLatex) && string.IsNullOrWhiteSpace(step.FormulaLatex))
                {
                    result.IsValid = false;
                    result.Issues.Add($"Шаг {i + 1} не содержит математической выкладки.");
                }
            }

            if (!string.IsNullOrWhiteSpace(expectedAnswer) && !string.IsNullOrWhiteSpace(solution.FinalAnswerLatex))
            {
                if (!MathAnswerComparer.AreEquivalent(solution.FinalAnswerLatex, expectedAnswer))
                {
                    result.IsValid = false;
                    result.Issues.Add($"Финальный ответ '{solution.FinalAnswerLatex}' не совпадает с ожидаемым '{expectedAnswer}'.");
                }
            }

            string qLower = (questionLatex ?? "").ToLowerInvariant();
            if (qLower.Contains("виет") && !(solution.MethodName ?? string.Empty).ToLowerInvariant().Contains("виет"))
            {
                result.IsValid = false;
                result.Issues.Add("Условие требует теоремы Виета, но метод решения другой.");
            }

            return result;
        }
    }
}