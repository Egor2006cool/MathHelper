using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;
using Newtonsoft.Json.Linq;
using TutorAiSystem.Services;

namespace TutorAiSystem.Tests
{
    public static class MathTemplateEngineMassTest
    {
        private sealed class TestResult
        {
            public string TopicId { get; set; }
            public string Difficulty { get; set; }
            public int Iteration { get; set; }
            public string Status { get; set; }
            public string Details { get; set; }
            public string TemplateId { get; set; }
            public string Question { get; set; }
        }

        public static void Run()
        {
            var report = new StringBuilder();
            var stopwatch = Stopwatch.StartNew();

            report.AppendLine("=== MATH TEMPLATE ENGINE STRESS TEST ===");
            report.AppendLine(
                "Дата: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            );
            report.AppendLine();

            const int repetitionsPerCombination = 20;

            try
            {
                // =========================================================
                // ЗАГРУЖАЕМ КАНОНИЧЕСКИЕ TOPIC ID
                // =========================================================

                string topicsPath =
                    HostingEnvironment.MapPath("~/App_Data/topics.json");

                if (string.IsNullOrWhiteSpace(topicsPath))
                {
                    throw new InvalidOperationException(
                        "Не удалось определить путь к App_Data/topics.json."
                    );
                }

                if (!File.Exists(topicsPath))
                {
                    throw new FileNotFoundException(
                        "Файл topics.json не найден.",
                        topicsPath
                    );
                }

                string json = File.ReadAllText(
                    topicsPath,
                    Encoding.UTF8
                );

                var topicsJson = JArray.Parse(json);

                var topicIds = topicsJson
                    .OfType<JObject>()
                    .Select(x => (string)x["id"])
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                report.AppendLine(
                    $"Найдено канонических TopicId: {topicIds.Count}"
                );

                if (topicIds.Count != 98)
                {
                    report.AppendLine(
                        $"WARNING: ожидалось 98 тем, найдено {topicIds.Count}."
                    );
                }

                string[] difficulties =
                {
                    "Базовый",
                    "Средний",
                    "Сложный"
                };

                int totalTests = 0;
                int passed = 0;
                int failed = 0;
                int exceptions = 0;

                var results = new List<TestResult>();

                // =========================================================
                // TEMPLATE ID
                // =========================================================

                var templateUsage =
                    new Dictionary<string, HashSet<string>>(
                        StringComparer.OrdinalIgnoreCase
                    );

                // =========================================================
                // DIVERSITY
                // =========================================================

                var uniqueQuestionsByCombination =
                    new Dictionary<string, HashSet<string>>(
                        StringComparer.OrdinalIgnoreCase
                    );

                var uniqueAnswersByCombination =
                    new Dictionary<string, HashSet<string>>(
                        StringComparer.OrdinalIgnoreCase
                    );

                var templatesByCombination =
                    new Dictionary<string, HashSet<string>>(
                        StringComparer.OrdinalIgnoreCase
                    );

                var firstQuestionByCombination =
                    new Dictionary<string, string>(
                        StringComparer.OrdinalIgnoreCase
                    );

                var lastQuestionByCombination =
                    new Dictionary<string, string>(
                        StringComparer.OrdinalIgnoreCase
                    );

                // =========================================================
                // ВОСПРОИЗВОДИМЫЙ STRESS TEST
                // =========================================================

                MathTemplateEngine.SetRandomSeedForTests(20261005);

                foreach (string topicId in topicIds)
                {
                    foreach (string difficulty in difficulties)
                    {
                        string combinationKey =
                            topicId + " | " + difficulty;

                        uniqueQuestionsByCombination[
                            combinationKey
                        ] = new HashSet<string>(
                            StringComparer.Ordinal
                        );

                        for (
                            int iteration = 1;
                            iteration <= repetitionsPerCombination;
                            iteration++
                        )
                        {
                            totalTests++;

                            try
                            {
                                // -------------------------------------------------
                                // 1. SupportsTopic
                                // -------------------------------------------------

                                if (!MathTemplateEngine.SupportsTopic(topicId))
                                {
                                    failed++;

                                    results.Add(new TestResult
                                    {
                                        TopicId = topicId,
                                        Difficulty = difficulty,
                                        Iteration = iteration,
                                        Status = "FAIL",
                                        Details =
                                            "SupportsTopic() вернул false."
                                    });

                                    continue;
                                }

                                // -------------------------------------------------
                                // 2. Generate
                                // -------------------------------------------------

                                GeneratedMathModel model =
                                    MathTemplateEngine.Generate(
                                        topicId,
                                        difficulty
                                    );

                                var errors =
                                    new List<string>();

                                // -------------------------------------------------
                                // 3. Проверки модели
                                // -------------------------------------------------

                                if (model == null)
                                {
                                    errors.Add(
                                        "Generate() вернул null."
                                    );
                                }
                                else
                                {
                                    if (!string.Equals(
                                        model.TopicId,
                                        topicId,
                                        StringComparison.OrdinalIgnoreCase))
                                    {
                                        errors.Add(
                                            $"Неверный TopicId: '{model.TopicId}', ожидался '{topicId}'."
                                        );
                                    }

                                    if (!string.Equals(
                                        model.Difficulty,
                                        difficulty,
                                        StringComparison.OrdinalIgnoreCase))
                                    {
                                        errors.Add(
                                            $"Неверная Difficulty: '{model.Difficulty}', ожидалось '{difficulty}'."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.TopicName))
                                    {
                                        errors.Add(
                                            "TopicName пустой."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.TemplateId))
                                    {
                                        errors.Add(
                                            "TemplateId пустой."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.QuestionLatex))
                                    {
                                        errors.Add(
                                            "QuestionLatex пустой."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.SolutionLatex))
                                    {
                                        errors.Add(
                                            "SolutionLatex пустой."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.AnswerLatex))
                                    {
                                        errors.Add(
                                            "AnswerLatex пустой."
                                        );
                                    }

                                    if (string.IsNullOrWhiteSpace(
                                        model.AnswerPlain))
                                    {
                                        errors.Add(
                                            "AnswerPlain пустой."
                                        );
                                    }

                                    if (!string.Equals(
                                        model.AnswerPlain,
                                        model.AnswerLatex?.Trim(),
                                        StringComparison.Ordinal))
                                    {
                                        errors.Add(
                                            "AnswerPlain не совпадает с AnswerLatex.Trim()."
                                        );
                                    }

                                    // -------------------------------------------------
                                    // Проверка контракта структурированного решения
                                    // -------------------------------------------------
                                    if (model.StructuredSolution != null)
                                    {
                                        var valResult = SolutionValidator.Validate(
                                            model.QuestionLatex,
                                            model.StructuredSolution,
                                            model.AnswerLatex
                                        );

                                        if (!valResult.IsValid)
                                        {
                                            errors.Add("SolutionValidator: " + string.Join("; ", valResult.Issues));
                                        }

                                        if (model.StructuredSolution.Steps == null || model.StructuredSolution.Steps.Count == 0)
                                        {
                                            errors.Add("StructuredSolution.Steps пуст.");
                                        }
                                    }

                                    // -------------------------------------------------
                                    // -------------------------------------------------
                                    // 4. Запоминаем уникальные вопросы
                                    // -------------------------------------------------

                                    if (!string.IsNullOrWhiteSpace(
                                        model.QuestionLatex))
                                    {
                                        uniqueQuestionsByCombination[
                                            combinationKey
                                        ].Add(
                                            model.QuestionLatex
                                        );
                                    }

                                    // -------------------------------------------------
                                    // 5. Запоминаем уникальные ответы
                                    // -------------------------------------------------

                                    if (!uniqueAnswersByCombination.TryGetValue(
                                        combinationKey,
                                        out var answerSet))
                                    {
                                        answerSet =
                                            new HashSet<string>(
                                                StringComparer.Ordinal);

                                        uniqueAnswersByCombination[
                                            combinationKey
                                        ] = answerSet;
                                    }

                                    if (!string.IsNullOrWhiteSpace(
                                        model.AnswerLatex))
                                    {
                                        answerSet.Add(
                                            model.AnswerLatex
                                        );
                                    }

                                    // -------------------------------------------------
                                    // 6. Запоминаем TemplateId
                                    // -------------------------------------------------

                                    if (!templatesByCombination.TryGetValue(
                                        combinationKey,
                                        out var templateSet))
                                    {
                                        templateSet =
                                            new HashSet<string>(
                                                StringComparer.OrdinalIgnoreCase);

                                        templatesByCombination[
                                            combinationKey
                                        ] = templateSet;
                                    }

                                    if (!string.IsNullOrWhiteSpace(
                                        model.TemplateId))
                                    {
                                        templateSet.Add(
                                            model.TemplateId
                                        );

                                        if (!templateUsage.TryGetValue(
                                            model.TemplateId,
                                            out var usages))
                                        {
                                            usages =
                                                new HashSet<string>(
                                                    StringComparer.OrdinalIgnoreCase);

                                            templateUsage[
                                                model.TemplateId
                                            ] = usages;
                                        }

                                        // Важно: сохраняем только TopicId + Difficulty,
                                        // а не номер итерации.
                                        usages.Add(
                                            combinationKey
                                        );
                                    }

                                    // -------------------------------------------------
                                    // 7. Сохраняем первый и последний пример
                                    // -------------------------------------------------

                                    if (!firstQuestionByCombination.ContainsKey(
                                        combinationKey))
                                    {
                                        firstQuestionByCombination[
                                            combinationKey
                                        ] = model.QuestionLatex ?? "";
                                    }

                                    lastQuestionByCombination[
                                        combinationKey
                                    ] = model.QuestionLatex ?? "";
                                }

                                // -------------------------------------------------
                                // 8. Результат конкретной генерации
                                // -------------------------------------------------

                                if (errors.Count == 0)
                                {
                                    passed++;

                                    results.Add(new TestResult
                                    {
                                        TopicId = topicId,
                                        Difficulty = difficulty,
                                        Iteration = iteration,
                                        Status = "PASS",
                                        Details = "OK",
                                        TemplateId =
                                            model?.TemplateId,
                                        Question =
                                            model?.QuestionLatex
                                    });
                                }
                                else
                                {
                                    failed++;

                                    results.Add(new TestResult
                                    {
                                        TopicId = topicId,
                                        Difficulty = difficulty,
                                        Iteration = iteration,
                                        Status = "FAIL",
                                        Details =
                                            string.Join(
                                                " | ",
                                                errors
                                            ),
                                        TemplateId =
                                            model?.TemplateId,
                                        Question =
                                            model?.QuestionLatex
                                    });
                                }
                            }
                            catch (Exception ex)
                            {
                                exceptions++;
                                failed++;

                                results.Add(new TestResult
                                {
                                    TopicId = topicId,
                                    Difficulty = difficulty,
                                    Iteration = iteration,
                                    Status = "EXCEPTION",
                                    Details =
                                        ex.GetType().Name +
                                        ": " +
                                        ex.Message
                                });
                            }
                        }
                    }
                }

                // =========================================================
                // SUMMARY
                // =========================================================

                report.AppendLine();
                report.AppendLine("=== SUMMARY ===");
                report.AppendLine(
                    $"Тем проверено: {topicIds.Count}"
                );
                report.AppendLine(
                    $"Повторений на комбинацию: {repetitionsPerCombination}"
                );
                report.AppendLine(
                    $"Ожидаемое количество генераций: {topicIds.Count * difficulties.Length * repetitionsPerCombination}"
                );
                report.AppendLine(
                    $"Всего выполнено: {totalTests}"
                );
                report.AppendLine(
                    $"PASS: {passed}"
                );
                report.AppendLine(
                    $"FAIL: {failed}"
                );
                report.AppendLine(
                    $"EXCEPTION: {exceptions}"
                );
                report.AppendLine();

                if (
                    topicIds.Count == 98 &&
                    totalTests == 5880 &&
                    failed == 0
                )
                {
                    report.AppendLine(
                        "RESULT: PASS"
                    );

                    report.AppendLine(
                        "Все 5880 генераций успешно прошли структурную проверку."
                    );
                }
                else
                {
                    report.AppendLine(
                        "RESULT: FAIL"
                    );
                }

                // =========================================================
                // FAILURES
                // =========================================================

                var failedResults = results
                    .Where(x =>
                        x.Status == "FAIL" ||
                        x.Status == "EXCEPTION")
                    .ToList();

                report.AppendLine();
                report.AppendLine(
                    $"=== FAILURES ({failedResults.Count}) ==="
                );

                if (failedResults.Count == 0)
                {
                    report.AppendLine("Нет.");
                }
                else
                {
                    foreach (var item in failedResults)
                    {
                        report.AppendLine(
                            $"{item.Status} | " +
                            $"{item.TopicId} | " +
                            $"{item.Difficulty} | " +
                            $"итерация #{item.Iteration}"
                        );

                        report.AppendLine(
                            $"TemplateId: {item.TemplateId ?? "(none)"}"
                        );

                        report.AppendLine(
                            $"Причина: {item.Details}"
                        );

                        if (!string.IsNullOrWhiteSpace(
                            item.Question))
                        {
                            report.AppendLine(
                                $"Question: {item.Question}"
                            );
                        }

                        report.AppendLine();
                    }
                }

                // =========================================================
                // TEMPLATE ID USAGE / CROSS-COMBINATION REUSE
                // =========================================================

                var duplicateTemplates =
                    templateUsage
                        .Where(x => x.Value.Count > 1)
                        .OrderBy(x => x.Key)
                        .ToList();

                report.AppendLine();
                report.AppendLine(
                    "=== TEMPLATE ID USAGE ==="
                );

                report.AppendLine(
                    $"Уникальных TemplateId: {templateUsage.Count}"
                );

                report.AppendLine();

                foreach (var item in templateUsage.OrderBy(
                    x => x.Key))
                {
                    report.AppendLine(
                        $"{item.Key}: {item.Value.Count} комбинаций"
                    );
                }

                report.AppendLine();
                report.AppendLine(
                    "=== CROSS-COMBINATION TEMPLATE ID REUSE ==="
                );

                if (duplicateTemplates.Count == 0)
                {
                    report.AppendLine(
                        "Один и тот же TemplateId не используется " +
                        "в разных TopicId/Difficulty комбинациях."
                    );
                }
                else
                {
                    foreach (var item in duplicateTemplates)
                    {
                        report.AppendLine(
                            $"TemplateId: {item.Key}"
                        );

                        foreach (string usage in item.Value.OrderBy(
                            x => x))
                        {
                            report.AppendLine(
                                $"  {usage}"
                            );
                        }

                        report.AppendLine();
                    }
                }

                report.AppendLine(
                    $"TemplateId, используемых в нескольких комбинациях: " +
                    $"{duplicateTemplates.Count}"
                );

                // =========================================================
                // DIVERSITY
                // =========================================================

                report.AppendLine();
                report.AppendLine(
                    "=== DIVERSITY CHECK ==="
                );

                int lowDiversityCount = 0;
                int veryLowDiversityCount = 0;

                foreach (
                    var item in
                    uniqueQuestionsByCombination.OrderBy(x => x.Key))
                {
                    string combinationKey = item.Key;

                    int uniqueQuestions =
                        item.Value.Count;

                    int uniqueAnswers =
                        uniqueAnswersByCombination.TryGetValue(
                            combinationKey,
                            out var answerSet)
                            ? answerSet.Count
                            : 0;

                    int templateCount =
                        templatesByCombination.TryGetValue(
                            combinationKey,
                            out var templateSet)
                            ? templateSet.Count
                            : 0;

                    if (uniqueQuestions <= 1)
                    {
                        lowDiversityCount++;
                        veryLowDiversityCount++;

                        report.AppendLine(
                            $"WARNING: {combinationKey} → " +
                            $"{uniqueQuestions} уникальная задача из " +
                            $"{repetitionsPerCombination}"
                        );

                        report.AppendLine(
                            $"  Уникальных ответов: {uniqueAnswers}"
                        );

                        report.AppendLine(
                            $"  Разных TemplateId: {templateCount}"
                        );

                        report.AppendLine(
                            $"  TemplateId: " +
                            $"{(templateSet == null ? "(none)" : string.Join(", ", templateSet))}"
                        );

                        report.AppendLine(
                            $"  Первый пример: " +
                            $"{firstQuestionByCombination[combinationKey]}"
                        );

                        report.AppendLine(
                            $"  Последний пример: " +
                            $"{lastQuestionByCombination[combinationKey]}"
                        );

                        report.AppendLine();
                    }
                    else if (uniqueQuestions <= 2)
                    {
                        lowDiversityCount++;

                        report.AppendLine(
                            $"NOTE: {combinationKey} → " +
                            $"{uniqueQuestions} уникальные задачи из " +
                            $"{repetitionsPerCombination}"
                        );

                        report.AppendLine(
                            $"  Уникальных ответов: {uniqueAnswers}"
                        );

                        report.AppendLine(
                            $"  Разных TemplateId: {templateCount}"
                        );

                        report.AppendLine();
                    }
                }

                if (lowDiversityCount == 0)
                {
                    report.AppendLine(
                        "Во всех комбинациях получено более двух уникальных условий."
                    );
                }

                report.AppendLine();
                report.AppendLine(
                    $"Комбинаций с низким разнообразием: {lowDiversityCount}"
                );

                report.AppendLine(
                    $"Комбинаций с одним уникальным условием: " +
                    $"{veryLowDiversityCount}"
                );

                // ПО ДИФФЕРЕНЦИАЦИИ
                // =========================================================

                report.AppendLine();
                report.AppendLine(
                    "=== RESULTS BY DIFFICULTY ==="
                );

                foreach (string difficulty in difficulties)
                {
                    int count =
                        results.Count(
                            x => x.Difficulty.Equals(
                                difficulty,
                                StringComparison.OrdinalIgnoreCase
                            )
                        );

                    int ok =
                        results.Count(
                            x =>
                                x.Difficulty.Equals(
                                    difficulty,
                                    StringComparison.OrdinalIgnoreCase
                                ) &&
                                x.Status == "PASS"
                        );

                    report.AppendLine(
                        $"{difficulty}: {ok}/{count} PASS"
                    );
                }
            }
            catch (Exception ex)
            {
                report.AppendLine();
                report.AppendLine(
                    "=== FATAL EXCEPTION ==="
                );

                report.AppendLine(
                    ex.ToString()
                );
            }

            stopwatch.Stop();

            report.AppendLine();
            report.AppendLine(
                $"Время выполнения: {stopwatch.Elapsed}"
            );

            // =========================================================
            // СОХРАНЕНИЕ
            // =========================================================

            string appDataPath =
                HostingEnvironment.MapPath(
                    "~/App_Data"
                );

            if (string.IsNullOrWhiteSpace(appDataPath))
            {
                throw new InvalidOperationException(
                    "Не удалось определить App_Data."
                );
            }

            Directory.CreateDirectory(
                appDataPath
            );

            string reportPath =
                Path.Combine(
                    appDataPath,
                    "MathTemplateStressTest.txt"
                );

            File.WriteAllText(
                reportPath,
                report.ToString(),
                Encoding.UTF8
            );
        }
    }
}