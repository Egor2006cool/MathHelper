using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TutorAiSystem.Controllers;

namespace TutorAiSystem.Services
{
    public class ClassificationCheckResult
    {
        public string TaskId { get; set; }
        public string ConfirmedTopicId { get; set; }
        public string ConfirmedTopicName { get; set; }
        public bool MatchesExpected { get; set; }
        public double MatchScore { get; set; }
        public bool IsAmbiguous { get; set; }
    }

    public static class ClassificationService
    {
        public static async Task<Dictionary<string, ClassificationCheckResult>> ClassifyAndVerifyTopicsAsync(
            List<TaskCandidateDto> candidateTasks,
            int grade,
            Func<string, string, double, int, Task<string>> modelCaller)
        {
            var results = new Dictionary<string, ClassificationCheckResult>(StringComparer.OrdinalIgnoreCase);
            if (candidateTasks == null || !candidateTasks.Any()) return results;

            TopicCatalogService.EnsureLoaded();
            var availableTopics = TopicCatalogService.GetTopicsForGrade(grade);
            if (!availableTopics.Any()) availableTopics = TopicCatalogService.GetAll();

            string catalogText = string.Join("\n", availableTopics.Select(t => $"- ID: \"{t.Id}\" | Тема: \"{t.Name}\""));

            var payload = candidateTasks.Select(t => new
            {
                taskId = t.TaskId,
                question = t.Question
            }).ToList();

            string systemPrompt =
@"Ты — эксперт-классификатор школьной программы по математике (ЦТ/ЦЭ).
Твоя задача — точно определить, к какой ОДНОЙ теме из предложенного каталога относится каждая задача.
Используй ТОЛЬКО существующие идентификаторы тем (ID) из каталога. Не придумывай новые ID.
Верни СТРОГО JSON-массив объектов: [{""taskId"": ""..."", ""topicId"": ""...""}].";

            string userPrompt = $@"КАТАЛОГ ТЕМ ({grade} КЛАСС):
{catalogText}

ЗАДАЧИ ДЛЯ КЛАССИФИКАЦИИ:
{JsonConvert.SerializeObject(payload)}

Определи точный topicId для каждой задачи. Верни СТРОГО JSON-массив.";

            try
            {
                string raw = await modelCaller(systemPrompt, userPrompt, 0.0, 0);

                // Правка 1: требуем полный ответ для каждого кандидата без скидок на половину
                var parsed = RobustJsonParser.ParseArrayStrict<Dictionary<string, string>>(raw, candidateTasks.Count);

                var parsedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in parsed)
                {
                    if (item.TryGetValue("taskId", out string tid) && item.TryGetValue("topicId", out string topId))
                    {
                        parsedMap[tid] = topId;
                    }
                }

                foreach (var task in candidateTasks)
                {
                    string detectedId = null;
                    parsedMap.TryGetValue(task.TaskId, out detectedId);

                    var detectedMeta = !string.IsNullOrWhiteSpace(detectedId)
                        ? TopicCatalogService.ResolveTopic(detectedId)
                        : null;

                    var expectedMeta = !string.IsNullOrWhiteSpace(task.TopicId)
                        ? TopicCatalogService.ResolveTopic(task.TopicId)
                        : null;

                    bool matches = false;
                    string finalId = task.TopicId;
                    string finalName = task.Topic;

                    if (detectedMeta != null)
                    {
                        // Правка 2: Классификация как строгий gate.
                        // Если у плана есть конкретная тема (не "general"),
                        // принимаем только точное совпадение с этой темой плана.
                        // Иначе — задача НЕ подтверждается, тема плана НЕ перезаписывается.
                        bool planHasConcreteTopic =
                            expectedMeta != null &&
                            !string.Equals(task.TopicId, "general", StringComparison.OrdinalIgnoreCase);

                        if (planHasConcreteTopic)
                        {
                            if (detectedMeta.Id.Equals(expectedMeta.Id, StringComparison.OrdinalIgnoreCase))
                            {
                                matches = true;
                                finalId = expectedMeta.Id;
                                finalName = expectedMeta.Name;
                            }
                            // else: matches остаётся false, finalId/finalName сохраняют тему плана
                        }
                        else
                        {
                            // План без конкретной темы — используем классификацию как заполнение пропуска
                            matches = true;
                            finalId = detectedMeta.Id;
                            finalName = detectedMeta.Name;
                        }
                    }
                    else
                    {
                        // Резервная проверка по ключевым словам и синонимам реестра
                        if (expectedMeta != null && IsQuestionMatchingTopic(task.Question, expectedMeta))
                        {
                            matches = true;
                            finalId = expectedMeta.Id;
                            finalName = expectedMeta.Name;
                        }
                    }

                    results[task.TaskId] = new ClassificationCheckResult
                    {
                        TaskId = task.TaskId,
                        ConfirmedTopicId = finalId,
                        ConfirmedTopicName = finalName,
                        MatchesExpected = matches
                    };
                }
            }
            catch
            {
                // При сетевом сбое используем локальный синтаксический анализ по темам реестра
                foreach (var task in candidateTasks)
                {
                    var expectedMeta = TopicCatalogService.ResolveTopic(task.TopicId);
                    bool matches = expectedMeta != null && IsQuestionMatchingTopic(task.Question, expectedMeta);

                    results[task.TaskId] = new ClassificationCheckResult
                    {
                        TaskId = task.TaskId,
                        ConfirmedTopicId = expectedMeta != null ? expectedMeta.Id : task.TopicId,
                        ConfirmedTopicName = expectedMeta != null ? expectedMeta.Name : task.Topic,
                        MatchesExpected = matches
                    };
                }
            }

            return results;
        }

        private static readonly HashSet<string> StopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "уравнение", "уравнения", "решите", "найдите", "вычислите", "значение",
            "выражение", "выражения", "функция", "функции", "число", "числа",
            "задача", "задачи", "ответ", "точки", "точка", "прямая", "плоскость"
        };

        public static double CalculateTopicMatchScore(string question, TopicMeta topic)
        {
            if (string.IsNullOrWhiteSpace(question) || topic == null) return 0.0;
            string q = question.ToLowerInvariant();
            double score = 0.0;

            if (topic.Synonyms != null)
            {
                foreach (var s in topic.Synonyms)
                {
                    if (!string.IsNullOrWhiteSpace(s) && q.Contains(s.ToLowerInvariant()))
                    {
                        score += 3.0;
                    }
                }
            }

            var meaningfulWords = topic.Name.ToLowerInvariant()
                .Split(new[] { ' ', ',', '(', ')', '-', ':', '«', '»', '.', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 4 && !StopWords.Contains(w))
                .ToList();

            foreach (var w in meaningfulWords)
            {
                if (q.Contains(w)) score += 1.0;
            }

            return score;
        }

        private static bool IsQuestionMatchingTopic(string question, TopicMeta topic)
        {
            return CalculateTopicMatchScore(question, topic) >= 2.0;
        }
    }
}