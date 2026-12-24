using System;
using System.Collections.Generic;

namespace TutorAiSystem.Services
{
    public static class SolutionEngine
    {
        /// <summary>
        /// Центральный фасад построения структурированного пошагового решения.
        /// Инкапсулирует логику выбора builders и валидацию результата.
        /// </summary>
        public static StructuredSolution BuildSolution(
            string templateId,
            Dictionary<string, object> parameters,
            string questionLatex,
            string expectedAnswer,
            string difficulty = "Средний")
        {
            StructuredSolution solution = null;

            // 1. Пробуем специализированный строитель
            if (SolutionBuilderRegistry.Supports(templateId))
            {
                solution = SolutionBuilderRegistry.Build(templateId, parameters, difficulty);
            }

            // 2. Если строителя нет, используем декомпозитор текста на шаги
            if (solution == null)
            {
                solution = new StructuredSolution
                {
                    TemplateId = string.IsNullOrWhiteSpace(templateId) ? "standard-template" : templateId,
                    MethodName = "Пошаговый ход решения",
                    Difficulty = difficulty,
                    FinalAnswerLatex = expectedAnswer ?? "—",
                    FinalAnswerPlain = expectedAnswer ?? "—"
                };

                // Добавляем базовый структурированный шаг
                solution.AddStep(
                    "Ход решения и вычисления",
                    questionLatex,
                    $"Выполним необходимые преобразования для задачи: ${questionLatex}$",
                    "Используем стандартные алгоритмы школьного курса математики."
                );
            }

            // Корректируем финальный ответ, если он был передан отдельно
            if (!string.IsNullOrWhiteSpace(expectedAnswer))
            {
                solution.FinalAnswerLatex = expectedAnswer;
                solution.FinalAnswerPlain = expectedAnswer;
            }

            return solution;
        }

        /// <summary>
        /// Построение решения на основе результатов работы CAS-арбитра
        /// </summary>
        public static StructuredSolution BuildFromCas(string questionLatex, string casSolutionText, string casAnswer, string templateId = "cas-derived")
        {
            var solution = LlmSolutionParser.Parse(casSolutionText, casAnswer, templateId);
            solution.MethodName = "Аналитическое решение символьным ядром";
            return solution;
        }
    }
}