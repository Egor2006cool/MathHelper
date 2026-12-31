using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Http;
using Newtonsoft.Json;
using TutorAiSystem.Services;

namespace TutorAiSystem.Controllers
{
    public class TopicConfigDto
    {
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("easy")] public int Easy { get; set; }
        [JsonProperty("medium")] public int Medium { get; set; }
        [JsonProperty("hard")] public int Hard { get; set; }
    }

    public class TeacherRequestDto
    {
        public int? StudentId { get; set; }
        public int StudentGrade { get; set; } = 9;
        public string StudentDesc { get; set; }
        public string TeacherPrompt { get; set; }
        public int RequestedTaskCount { get; set; } = 0;
        public List<string> SelectedTopicIds { get; set; } = new List<string>();
        public Dictionary<string, int> TopicTaskCounts { get; set; } = new Dictionary<string, int>();
        public List<TopicConfigDto> TopicConfigs { get; set; } = new List<TopicConfigDto>();
    }

    public class CustomTasksRequestDto
    {
        public int? StudentId { get; set; }
        public int StudentGrade { get; set; } = 9;
        public List<string> Questions { get; set; } = new List<string>();
    }

    public class GenerateTasksResponseDto
    {
        public int StudentId { get; set; }
        public string Message { get; set; }
        public List<FinalTaskDto> Tasks { get; set; } = new List<FinalTaskDto>();
        public GenerationAuditDto GenerationAudit { get; set; }
    }

    public class GenerationAuditDto
    {
        public int RequestedCount { get; set; }
        public int GeneratedCount { get; set; }
        public string BankUsageSummary { get; set; }
        public List<GenerationAuditEntryDto> Entries { get; set; } = new List<GenerationAuditEntryDto>();
    }

    public class GenerationAuditEntryDto
    {
        public string TaskId { get; set; }
        public string Topic { get; set; }
        public string Difficulty { get; set; }
        public string OutcomeCode { get; set; }
        public string OutcomeTitle { get; set; }
        public string Details { get; set; }
        public bool IsSuccessful { get; set; }
        public int Count { get; set; } = 1;
    }

    public class TaskToClassify
    {
        public string Id { get; set; }
        public string Text { get; set; }
    }

    public class ClassifyRequest
    {
        public List<TaskToClassify> Tasks { get; set; }
        public List<string> Topics { get; set; }
    }

    public class SubTaskBatchPlan
    {
        public int BatchId { get; set; }
        public string SubTopic { get; set; }
        public string TopicId { get; set; }
        public string Difficulty { get; set; } = "Средний";
        public int Count { get; set; }
        public int StudentGrade { get; set; }
        public List<string> TemplateExamples { get; set; } = new List<string>();
    }

    public class TaskCandidateDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("question")] public string Question { get; set; }
        [JsonProperty("topic")] public string Topic { get; set; }
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("difficulty")] public string Difficulty { get; set; } = "Средний";
        [JsonProperty("grade")] public int Grade { get; set; }
    }

    public class SolverResultDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("question")] public string Question { get; set; }
        [JsonProperty("solution")] public string Solution { get; set; }
        [JsonProperty("answer")] public string Answer { get; set; }
        [JsonProperty("solverId")] public string SolverId { get; set; }
        [JsonProperty("modelId")] public string ModelId { get; set; }
        [JsonProperty("timestamp")] public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        [JsonProperty("structuredSolution")] public StructuredSolution StructuredSolution { get; set; }
    }

    public class SolutionJudgeResultDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("question")] public string Question { get; set; }
        [JsonProperty("solution")] public string Solution { get; set; }
        [JsonProperty("answer")] public string Answer { get; set; }
        [JsonProperty("accepted")] public bool Accepted { get; set; }
        [JsonProperty("reason")] public string Reason { get; set; }
    }

    public class VerificationResultDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("isValid")] public bool IsValid { get; set; }
        [JsonProperty("issues")] public List<string> Issues { get; set; } = new List<string>();
        [JsonProperty("verifierId")] public string VerifierId { get; set; }
    }

    public class FinalJudgeResultDto
    {
        [JsonProperty("taskId")] public string TaskId { get; set; }
        [JsonProperty("isApproved")] public bool IsApproved { get; set; }
        [JsonProperty("reason")] public string Reason { get; set; }
    }

    public class FinalTaskDto
    {
        public string TaskId { get; set; }
        public string Question { get; set; }
        public string Solution { get; set; }
        public string Answer { get; set; }
        public string Topic { get; set; }
        public string TopicId { get; set; }
        public string Difficulty { get; set; }
        public int Grade { get; set; }
        public StructuredSolution StructuredSolution { get; set; }
        public string GenerationMethod { get; set; }
        public string GenerationDetails { get; set; }
    }

    [TutorAuthorize]
    [RoutePrefix("api/ai")]
    public class AiController : ApiController
    {
        public AiController()
        {
        }

        private const int GENERATOR_COUNT = 4;
        private const int SOLVER_COUNT = 3;
        private const int VERIFIER_COUNT = 3;
        private const int MIN_SOLVER_AGREEMENT = 2;
        private const int MIN_VERIFIER_AGREEMENT = 2;
        private const int TASKS_PER_AI_CALL = 10;

        private static int GetSolverModelIndex(int solverId)
        {
            return Math.Max(0, Math.Min(AiProviderService.Models.Length - 1, solverId - 1));
        }

        private static int GetVerifierModelIndex(int verifierId)
        {
            return Math.Max(0, Math.Min(AiProviderService.Models.Length - 1, verifierId));
        }

        private static string NormalizeDifficultyKey(string difficulty)
        {
            string value = (difficulty ?? "").Trim().ToLowerInvariant();
            if (value.Contains("баз")) return "easy";
            if (value.Contains("сред")) return "medium";
            if (value.Contains("слож")) return "hard";
            return "medium";
        }

        private static string BuildQuotaKey(string topicId, string difficulty)
        {
            return $"{(topicId ?? "").Trim().ToLowerInvariant()}|{NormalizeDifficultyKey(difficulty)}";
        }
        private static GenerationAuditDto BuildGenerationAudit(string jobId, int requestedCount,
            List<SubTaskBatchPlan> quotaPlans, List<FinalTaskDto> approvedTasks, int rounds)
        {
            var tasks = approvedTasks ?? new List<FinalTaskDto>();
            var plans = quotaPlans ?? new List<SubTaskBatchPlan>();
            var audit = new GenerationAuditDto { RequestedCount = requestedCount, GeneratedCount = tasks.Count };

            foreach (var task in tasks)
            {
                string code = task.GenerationMethod ?? "unknown";
                string title = code == "ai_exact_core" ? "ИИ создал условие → точное математическое ядро"
                    : code == "ai_legacy_local" ? "ИИ создал условие → локальный решатель и проверка"
                    : code == "ai_legacy_models" ? "ИИ создал условие → проверка legacy-конвейером"
                    : code == "local_template_exact_core" ? "Локальный шаблон → точное математическое ядро"
                    : code == "local_template" ? "Локальный шаблонный движок"
                    : code == "local_exact_fallback" ? "Локальный резервный генератор уравнений"
                    : "Источник не классифицирован";
                audit.Entries.Add(new GenerationAuditEntryDto {
                    TaskId = task.TaskId, Topic = task.Topic, Difficulty = task.Difficulty,
                    OutcomeCode = code, OutcomeTitle = title,
                    Details = task.GenerationDetails ?? "Подробности происхождения для этой задачи не записаны.",
                    IsSuccessful = true, Count = 1
                });
            }

            string lastError = AiProviderService.GetLastError(jobId);
            if (!string.IsNullOrWhiteSpace(lastError) && lastError.Length > 700)
                lastError = lastError.Substring(0, 700) + "...";

            foreach (var plan in plans)
            {
                if (plan == null || plan.Count <= 0) continue;
                string key = BuildQuotaKey(plan.TopicId, plan.Difficulty);
                int have = tasks.Count(t => string.Equals(BuildQuotaKey(t.TopicId, t.Difficulty), key, StringComparison.OrdinalIgnoreCase));
                int missing = Math.Max(0, plan.Count - have);
                if (missing == 0) continue;

                bool strict = MathCoreTopicPolicy.IsStrictEquationTopic(plan.TopicId);
                var reasons = new List<string> {
                    "По теме и уровню запрошено " + plan.Count + " заданий; принято " + have +
                    "; не сформировано " + missing + ". Каждое условие должно пройти все проверки до публикации."
                };
                if (AiProviderService.IsDailyLimitReached(jobId))
                    reasons.Add("OpenRouter сообщил о достижении суточного лимита. После этого система прекращает перебор моделей, поэтому оставшиеся условия не были получены.");
                else if (!string.IsNullOrWhiteSpace(lastError))
                {
                    if (lastError.IndexOf("HTTP 404", StringComparison.OrdinalIgnoreCase) >= 0)
                        reasons.Add("Последняя зарегистрированная ошибка OpenRouter — HTTP 404: идентификатор модели или маршрут провайдера не найден. Это могло сократить пул условий, но не доказывает недоступность всех моделей. Последняя ошибка: " + lastError);
                    else if (lastError.IndexOf("HTTP 401", StringComparison.OrdinalIgnoreCase) >= 0 || lastError.IndexOf("HTTP 403", StringComparison.OrdinalIgnoreCase) >= 0)
                        reasons.Add("Последняя зарегистрированная ошибка OpenRouter связана с авторизацией/доступом (HTTP 401/403); условия от этого вызова не поступили. Последняя ошибка: " + lastError);
                    else if (lastError.IndexOf("HTTP 429", StringComparison.OrdinalIgnoreCase) >= 0)
                        reasons.Add("OpenRouter ограничил частоту запросов (HTTP 429); повторные попытки не обеспечили нужный резерв условий. Последняя ошибка: " + lastError);
                    else
                        reasons.Add("При обращении к ИИ зарегистрирована ошибка: " + lastError);
                }
                else
                    reasons.Add("Отдельной ошибки API для этой квоты не зафиксировано. Вероятная причина — после фильтрации не осталось достаточного количества новых условий, соответствующих теме, уровню сложности и требованиям к разнообразию.");

                if (strict)
                    reasons.Add("Для этой темы включён строгий математический конвейер: ИИ возвращает только условие уравнения допустимой формы; локальное ядро самостоятельно решает его и проверяет соответствие теме, степень, сложность и структуру решения. Любое условие, не прошедшее хотя бы один этап, отклоняется. Подмена решения ответом CAS или другой ИИ-модели запрещена.");
                else
                    reasons.Add("Тема пока не переведена на строгий конвейер точного ядра. После генерации условия проходят фильтры структуры и повторов, затем legacy-конвейер: локальный решатель/CAS, независимые решатели, судьи решений, проверка темы и структуры решения. Если результат не получает достаточного подтверждения или нарушает проверку, задание не публикуется.");

                if (!strict && plan.TemplateExamples != null && plan.TemplateExamples.Any())
                    reasons.Add("Банк передавался ИИ только как набор эталонных примеров структуры и сложности. В инструкции прямо запрещено копировать формулировки и просто менять числа; примеры не считаются готовыми заданиями.");
                else if (!strict)
                    reasons.Add("Для этой квоты не было доступных эталонных примеров из банка; генератор опирался на описание темы и критерии сложности.");

                reasons.Add("Раундов конвейера: " + Math.Max(0, rounds - 1) +
                    ". Недостающие задания не подменялись задачами другой темы или сложности.");
                audit.Entries.Add(new GenerationAuditEntryDto {
                    Topic = plan.SubTopic, Difficulty = plan.Difficulty, OutcomeCode = "not_generated",
                    OutcomeTitle = "Не сформировано", Details = string.Join("\n\n", reasons),
                    IsSuccessful = false, Count = missing
                });
            }

            bool bankUsed = plans.Any(p => p != null && !MathCoreTopicPolicy.IsStrictEquationTopic(p.TopicId) &&
                p.TemplateExamples != null && p.TemplateExamples.Any());
            bool localTemplates = tasks.Any(t => string.Equals(t.GenerationMethod, "local_template", StringComparison.OrdinalIgnoreCase));
            audit.BankUsageSummary = bankUsed
                ? "Банк использовался только как справочник примеров для ИИ. Запрос запрещает копировать образцы и менять в них только числа; происхождение каждой принятой задачи указано отдельно. "
                : "Эталонные примеры из банка в этой генерации не использовались. ";
            audit.BankUsageSummary += localTemplates
                ? "Часть задач создана MathTemplateEngine по алгоритмическим шаблонам; это отдельный источник, не копия записи из task_bank.json."
                : "В текущем конвейере нет отдельного режима копирования готовой записи из банка с заменой чисел.";
            return audit;
        }


        private static void UpdateJobProgress(
            DurableJobEntity job,
            int percent,
            string status,
            bool isCompleted = false,
            bool hasError = false,
            string errorMsg = null,
            GenerateTasksResponseDto result = null)
        {
            if (job == null) return;
            job.ProgressPercent = percent;
            job.StatusText = status;
            job.IsCompleted = isCompleted;
            job.HasError = hasError;
            if (errorMsg != null) job.ErrorMessage = errorMsg;
            if (result != null) job.Result = result;
            DatabaseService.UpsertJob(job);
        }

        private static List<SubTaskBatchPlan> BuildPlansFromTopicIds(
            List<string> topicIds,
            int totalTasks,
            int grade,
            Dictionary<string, int> customCounts = null)
        {
            var plans = new List<SubTaskBatchPlan>();
            if (topicIds == null || !topicIds.Any()) return plans;

            var validMetas = topicIds
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(id => TopicCatalogService.ResolveTopic(id))
                .Where(m => m != null)
                .ToList();

            if (!validMetas.Any()) return plans;

            for (int i = 0; i < validMetas.Count; i++)
            {
                var meta = validMetas[i];
                int count = 0;

                if (customCounts != null && customCounts.TryGetValue(meta.Id, out int c) && c > 0)
                {
                    count = c;
                }
                else
                {
                    int baseCount = totalTasks / validMetas.Count;
                    int remainder = totalTasks % validMetas.Count;
                    count = baseCount + (i < remainder ? 1 : 0);
                }

                if (count <= 0) count = 1;

                var examples = TaskBankService.GetExamplesByTopicId(meta.Id, "Средний");
                if (!examples.Any()) examples = TaskBankService.GetExamplesForTopic(meta.Name);

                plans.Add(new SubTaskBatchPlan
                {
                    BatchId = i + 1,
                    SubTopic = meta.Name,
                    TopicId = meta.Id,
                    Difficulty = "Средний",
                    Count = count,
                    StudentGrade = grade,
                    TemplateExamples = examples
                });
            }

            return plans;
        }

        private static List<SubTaskBatchPlan> BuildPlansFromTopicConfigs(
            List<TopicConfigDto> configs,
            int grade)
        {
            var plans = new List<SubTaskBatchPlan>();
            if (configs == null || !configs.Any()) return plans;

            int batchId = 1;
            foreach (var cfg in configs)
            {
                var meta = TopicCatalogService.ResolveTopic(cfg.TopicId);
                string topicName = meta != null ? meta.Name : cfg.TopicId;
                var examples = TaskBankService.GetExamplesByTopicId(cfg.TopicId);
                if (!examples.Any()) examples = TaskBankService.GetExamplesForTopic(topicName);

                if (cfg.Easy > 0)
                {
                    plans.Add(new SubTaskBatchPlan
                    {
                        BatchId = batchId++,
                        TopicId = cfg.TopicId,
                        SubTopic = topicName,
                        Difficulty = "Базовый",
                        Count = cfg.Easy,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesByTopicId(cfg.TopicId, "Базовый")
                    });
                }

                if (cfg.Medium > 0)
                {
                    plans.Add(new SubTaskBatchPlan
                    {
                        BatchId = batchId++,
                        TopicId = cfg.TopicId,
                        SubTopic = topicName,
                        Difficulty = "Средний",
                        Count = cfg.Medium,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesByTopicId(cfg.TopicId, "Средний")
                    });
                }

                if (cfg.Hard > 0)
                {
                    plans.Add(new SubTaskBatchPlan
                    {
                        BatchId = batchId++,
                        TopicId = cfg.TopicId,
                        SubTopic = topicName,
                        Difficulty = "Сложный",
                        Count = cfg.Hard,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesByTopicId(cfg.TopicId, "Сложный")
                    });
                }
            }

            return plans;
        }

        [HttpPost]
        [Route("generate")]
        public IHttpActionResult GenerateTasks([FromBody] TeacherRequestDto request)
        {
            try
            {
                bool hasTopicConfigs = request?.TopicConfigs != null && request.TopicConfigs.Any(c => (c.Easy + c.Medium + c.Hard) > 0);
                bool hasSelectedTopics = request?.SelectedTopicIds != null && request.SelectedTopicIds.Any();
                bool hasPrompt = !string.IsNullOrWhiteSpace(request?.TeacherPrompt);

                if (request == null || (!hasTopicConfigs && !hasSelectedTopics && !hasPrompt))
                    return BadRequest("Не выбраны темы и не указан запрос для генерации.");

                if (request.TeacherPrompt != null && request.TeacherPrompt.Length > 2000)
                    return BadRequest("Длина запроса преподавателя не должна превышать 2000 символов.");

                if (request.SelectedTopicIds != null && request.SelectedTopicIds.Count > 15)
                    return BadRequest("Нельзя выбрать более 15 тем одновременно в один урок.");

                // Local deterministic generators remain available when the AI provider
                // is temporarily unavailable or no API credentials are configured.
                DatabaseService.CleanupOldJobs(2);

                string jobId = Guid.NewGuid().ToString("N");
                var job = new DurableJobEntity
                {
                    Id = jobId,
                    ProgressPercent = 5,
                    StatusText = "Инициализация и декомпозиция плана...",
                    IsCompleted = false
                };

                DatabaseService.UpsertJob(job);

                System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(async ct =>
                {
                    await ExecuteGenerationJobAsync(jobId, request);
                });

                return Ok(new { jobId = jobId });
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception($"Сбой в GenerateTasks: {ex.Message} -> {ex.StackTrace}"));
            }
        }

        public static bool IsCasApplicableTopic(string topicId)
        {
            if (string.IsNullOrWhiteSpace(topicId)) return false;
            string t = topicId.ToLowerInvariant();

            if (t.StartsWith("geom-")) return false;
            if (t.Contains("word-") || t.Contains("motion") || t.Contains("rounding") || t.Contains("divisibility") || t.Contains("primes") || t.Contains("prop-")) return false;

            if (t.Contains("trig-eq") || t == "alg-07-powers" || t == "alg-08-inequalities") return false;

            // CAS is an equation/inequality solver, not a general arithmetic-task verifier.
            // Routing arithmetic, rounding, powers, roots and proportions through it rejects
            // otherwise valid deterministic template tasks and unnecessarily invokes AI.
            return (t.Contains("eq") && !t.Contains("quad-eq")) ||
                   t.Contains("ineq") || t.Contains("systems");
        }

        private static bool IsExactEquationTask(string topicId, string question, MathCoreResult result, string difficulty = null)
        {
            return difficulty == null
                ? MathCoreTopicPolicy.MatchesQuestion(topicId, question, result)
                : MathCoreTopicPolicy.MatchesTask(topicId, question, difficulty, result);
        }

        private static bool ValidateSemanticContract(TopicMeta topic, GeneratedMathModel model, out List<string> issues)
        {
            issues = new List<string>();
            if (model == null)
            {
                issues.Add("Модель генератора вернула null.");
                return false;
            }

            string q = (model.QuestionLatex ?? "").ToLowerInvariant();
            string sol = (model.SolutionLatex ?? "").ToLowerInvariant();
            string fullText = q + " " + sol;
            string tid = (topic.Id ?? "").ToLowerInvariant();
            string subject = (topic.Subject ?? "").ToLowerInvariant();

            if (!string.Equals(model.TopicId, topic.Id, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add($"Несовпадение TopicId: ожидался '{topic.Id}', получен '{model.TopicId}'.");
            }

            if (subject == "geometry")
            {
                string[] geoMarkers = {
                    "треугольн", "угол", "сторона", "площад", "радиус", "диаметр",
                    "хорд", "окружност", "вектор", "плоскост", "перпендикуляр", "пирамид",
                    "призм", "цилиндр", "конус", "шар", "сфер", "отрез", "прямоугольн",
                    "ромб", "трапец", "двугранн", "сечени", "расстояни", "наклонн",
                    "гипотенуз", "катет", "параллелограмм", "многогранник", "апофем",
                    "тетраэдр", "куб", "аксиом", "скрещива", "градус", "^\\circ", "\\circ"
                };
                if (!geoMarkers.Any(m => fullText.Contains(m)))
                {
                    issues.Add("Геометрическая тема не содержит ключевых геометрических понятий в условии или решении.");
                }
            }

            if (tid.Contains("log"))
            {
                if (!q.Contains("\\log") && !q.Contains("\\ln") && !q.Contains("\\lg") && !q.Contains("логарифм"))
                    issues.Add("Условие задачи по логарифмам не содержит оператора \\log, \\ln или \\lg.");
            }

            if (tid.Contains("trig") || tid.Contains("sine-cosine") || tid.Contains("inverse-trig"))
            {
                string[] trigMarkers = { "\\sin", "\\cos", "\\tan", "\\cot", "\\tg", "\\ctg", "\\arcsin", "\\arccos", "\\arctan", "синус", "косинус", "тангенс", "арксинус", "арккосинус", "тригонометр" };
                if (!trigMarkers.Any(m => fullText.Contains(m)))
                    issues.Add("Тригонометрическая тема не содержит тригонометрических функций или терминов.");
            }

            if (tid.Contains("ineq") || tid.Contains("неравенств") || tid.Contains("intervals"))
            {
                string[] ineqMarkers = { "\\le", "\\ge", "<", ">", "\\leqslant", "\\geqslant", "неравенств", "промежут", "интервал", "[", "]" };
                if (!ineqMarkers.Any(m => fullText.Contains(m)))
                    issues.Add("Тема неравенств/промежутков не содержит знаков сравнения или скобок числовых промежутков.");
            }

            if (tid.Contains("prog"))
            {
                string[] progMarkers = { "прогресси", "последовательност", "a_1", "b_1", "a_n", "b_n", "s_n", "s_{" };
                if (!progMarkers.Any(m => fullText.Contains(m)))
                    issues.Add("Тема прогрессий не содержит упоминания прогрессии или формул n-го члена/суммы.");
            }

            if (tid.Contains("deriv") || tid.Contains("diff-rules"))
            {
                string[] derivMarkers = { "производн", "дифференцир", "y'", "f'(", "касательн", "экстремум", "максимум", "минимум" };
                if (!derivMarkers.Any(m => fullText.Contains(m)))
                    issues.Add("Тема производных не содержит терминов дифференциального исчисления или исследования функций.");
            }

            if (tid.Contains("system"))
            {
                if (!fullText.Contains("cases") && !fullText.Contains("систем") && !fullText.Contains("x_0") && !fullText.Contains("y_0"))
                    issues.Add("Тема систем уравнений не содержит разметки системы (cases) или переменных системы.");
            }

            if (tid.Contains("vector"))
            {
                if (!fullText.Contains("\\vec") && !fullText.Contains("вектор") && !fullText.Contains("скалярн"))
                    issues.Add("Тема векторов не содержит обозначений векторов (\\vec) или терминологии.");
            }

            if (tid.Contains("percent"))
            {
                if (!fullText.Contains("%") && !fullText.Contains("процент"))
                    issues.Add("Тема процентов не содержит символа % или слова 'процент'.");
            }

            if (tid.Contains("powers"))
            {
                if (!fullText.Contains("^") && !fullText.Contains("степен") && !fullText.Contains("квадрат") && !fullText.Contains("куб"))
                    issues.Add("Тема степеней не содержит возведения в степень (^) или степенной терминологии.");
            }

            if (tid.Contains("roots") || tid.Contains("radicals"))
            {
                if (!fullText.Contains("\\sqrt") && !fullText.Contains("корен") && !fullText.Contains("радикал"))
                    issues.Add("Тема корней/радикалов не содержит знака корня (\\sqrt).");
            }

            if (tid.Contains("equations") || (tid.EndsWith("-eq") && !tid.Contains("ineq")))
            {
                if (!fullText.Contains("=") && !fullText.Contains("уравнен"))
                    issues.Add("Тема уравнений не содержит знака равенства (=) или термина 'уравнение'.");
            }

            return issues.Count == 0;
        }

        [HttpGet]
        [Route("test-engine")]
        [AllowAnonymous]
        public IHttpActionResult TestTemplateEngine()
        {
            TopicCatalogService.EnsureLoaded();
            var allTopics = TopicCatalogService.GetAll();
            var auditReport = TaskBankService.BuildTopicIntegrityReport();
            var query = Request != null && Request.RequestUri != null
    ? Request.RequestUri.Query
    : string.Empty;

            if (query.IndexOf(
                    "auditOnly=1",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return Ok(new
                {
                    Audit = auditReport
                });
            }

            var auditPath = System.Web.Hosting.HostingEnvironment.MapPath(
                "~/App_Data/TopicIntegrityReport.txt");

            if (string.IsNullOrWhiteSpace(auditPath))
            {
                throw new InvalidOperationException(
                    "Не удалось определить путь к отчёту аудита.");
            }

            System.IO.File.WriteAllText(
                auditPath,
                auditReport,
                System.Text.Encoding.UTF8);

            System.Diagnostics.Debug.WriteLine(auditReport);

            if (!allTopics.Any())
                return BadRequest("Реестр topics.json пуст или не найден.");

            var difficulties = new[] { "Базовый", "Средний", "Сложный" };
            var report = new List<object>();
            int supportedCount = 0;
            int semanticallyCompliantCount = 0;
            int fullyVerifiedWithCasCount = 0;
            int structuralDiversityPassedCount = 0;

            foreach (var topic in allTopics)
            {
                bool isSupported = MathTemplateEngine.SupportsTopic(topic.Id);
                if (isSupported) supportedCount++;

                var diffResults = new Dictionary<string, object>();
                bool topicAllSemanticsPassed = true;
                bool topicAllCasPassed = true;
                bool topicDiversityPassed = true;

                // Для межуровневого анализа собираем фингерпринты по уровням
                var tierFingerprints = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

                if (isSupported)
                {
                    foreach (var diff in difficulties)
                    {
                        try
                        {
                            var model = MathTemplateEngine.Generate(topic.Id, diff);
                            bool nonNull = model != null &&
                                          !string.IsNullOrWhiteSpace(model.QuestionLatex) &&
                                          !string.IsNullOrWhiteSpace(model.AnswerLatex) &&
                                          !string.IsNullOrWhiteSpace(model.SolutionLatex) &&
                                          !string.IsNullOrWhiteSpace(model.TemplateId);

                            List<string> semanticIssues = new List<string>();
                            bool semanticOk = false;
                            bool difficultyMatch = false;

                            if (nonNull)
                            {
                                semanticOk = ValidateSemanticContract(topic, model, out semanticIssues);
                                difficultyMatch = string.Equals((model.Difficulty ?? "").Trim(), diff.Trim(), StringComparison.OrdinalIgnoreCase);
                            }
                            else
                            {
                                semanticIssues.Add("Модель не сгенерирована, содержит пустые поля или пропущен TemplateId.");
                            }

                            if (!semanticOk || !difficultyMatch) topicAllSemanticsPassed = false;

                            // ПУНКТ 48-49: Проводим 10 генераций для аудита монополии шаблонов (>70% одного TemplateId = weak)
                            var runTemplates = new List<string>();
                            var runFingerprints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                            for (int run = 0; run < 10; run++)
                            {
                                var runModel = MathTemplateEngine.Generate(topic.Id, diff);
                                if (runModel != null)
                                {
                                    if (!string.IsNullOrWhiteSpace(runModel.TemplateId))
                                        runTemplates.Add(runModel.TemplateId);
                                    if (!string.IsNullOrWhiteSpace(runModel.QuestionLatex))
                                        runFingerprints.Add(BuildStructuralFingerprint(runModel.QuestionLatex));
                                }
                            }

                            tierFingerprints[diff] = runFingerprints;

                            // Проверяем долю доминирующего шаблона (критерий слабого генератора: > 70% одного типа)
                            bool isWeakGenerator = false;
                            if (runTemplates.Any())
                            {
                                var topTemplateShare = runTemplates.GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
                                    .Max(g => (double)g.Count() / runTemplates.Count);
                                if (topTemplateShare > 0.7)
                                {
                                    isWeakGenerator = true;
                                    semanticIssues.Add($"[Warning: WeakGenerator] Превышена монополия шаблона: {topTemplateShare * 100:0}% идентичных структур.");
                                }
                            }

                            if (isWeakGenerator) topicDiversityPassed = false;

                            // Кросс-валидация через CAS
                            bool casMatch = true;
                            string casOutput = null;
                            bool isStrictEquationTopic = MathCoreTopicPolicy.IsStrictEquationTopic(topic.Id);
                            bool isCasTopic = IsCasApplicableTopic(topic.Id);

                            if (nonNull && isStrictEquationTopic)
                            {
                                var exact = MathCorePipeline.ProcessExactEquation(model.QuestionLatex);
                                if (IsExactEquationTask(topic.Id, model.QuestionLatex, exact))
                                {
                                    casOutput = exact.Answer;
                                    casMatch = MathAnswerComparer.AreEquivalent(model.AnswerLatex, exact.Answer);
                                }
                                else
                                {
                                    casMatch = false;
                                }
                                if (!casMatch) topicAllCasPassed = false;
                            }
                            else if (nonNull && isCasTopic && CasEngineService.TrySolveTaskText(model.QuestionLatex, out string casAns, out _))
                            {
                                casOutput = casAns;
                                casMatch = MathAnswerComparer.AreEquivalent(model.AnswerLatex, casAns);
                                if (!casMatch) topicAllCasPassed = false;
                            }

                            diffResults[diff] = new
                            {
                                Generated = nonNull,
                                TemplateId = model?.TemplateId ?? "none",
                                DifficultyCorrect = difficultyMatch,
                                SemanticValid = semanticOk,
                                SemanticIssues = semanticIssues,
                                WeakGeneratorDetected = isWeakGenerator,
                                CasVerified = casOutput != null,
                                CasAgreement = casMatch,
                                GeneratedAnswer = model?.AnswerLatex,
                                CasAnswer = casOutput
                            };
                        }
                        catch (Exception ex)
                        {
                            topicAllSemanticsPassed = false;
                            topicAllCasPassed = false;
                            topicDiversityPassed = false;
                            diffResults[diff] = new { Generated = false, SemanticValid = false, Error = ex.Message };
                        }
                    }

                    // ПУНКТ 50: Межуровневая проверка пересечения структур (Easy vs Medium vs Hard)
                    if (tierFingerprints.ContainsKey("Базовый") && tierFingerprints.ContainsKey("Сложный"))
                    {
                        var easySet = tierFingerprints["Базовый"];
                        var hardSet = tierFingerprints["Сложный"];
                        if (easySet.Any() && hardSet.Any())
                        {
                            int intersection = easySet.Intersect(hardSet, StringComparer.OrdinalIgnoreCase).Count();
                            double overlapRatio = (double)intersection / Math.Max(1, Math.Min(easySet.Count, hardSet.Count));
                            if (overlapRatio > 0.8)
                            {
                                topicDiversityPassed = false; // Слишком высокое структурное пересечение между Базовым и Сложным
                            }
                        }
                    }

                    if (topicAllSemanticsPassed) semanticallyCompliantCount++;
                    if (topicAllSemanticsPassed && topicAllCasPassed) fullyVerifiedWithCasCount++;
                    if (topicDiversityPassed) structuralDiversityPassedCount++;
                }

                report.Add(new
                {
                    TopicId = topic.Id,
                    TopicName = topic.Name,
                    Grade = topic.Grade,
                    Subject = topic.Subject,
                    Supported = isSupported,
                    SemanticallyCompliant = topicAllSemanticsPassed,
                    StructuralDiversityPassed = topicDiversityPassed,
                    Details = diffResults
                });
            }

            return Ok(new
            {
                TotalCurriculumTopics = allTopics.Count,
                SupportedTopicsCount = supportedCount,
                SemanticallyCompliantCount = semanticallyCompliantCount,
                FullyVerifiedWithCas = fullyVerifiedWithCasCount,
                StructuralDiversityComplianceCount = structuralDiversityPassedCount,
                CoverageRate = $"{((double)supportedCount / allTopics.Count) * 100:0.#}%",
                SemanticComplianceRate = $"{((double)semanticallyCompliantCount / allTopics.Count) * 100:0.#}%",
                Topics = report
            });
        }

        [HttpGet]
        [Route("test")]
        public async Task<IHttpActionResult> TestModels()
        {
            if (!AiProviderService.HasKeys)
                return Ok(new { Error = "Не настроены ключи ни одного AI-провайдера. Проверь локальное защищённое хранилище." });

            var testReport = new Dictionary<string, string>();
            var verifiedWorkingModels = new List<string>();

            foreach (var model in AiProviderService.Models)
            {
                try
                {
                    int modelIndex = Array.IndexOf(AiProviderService.Models, model);
                    string result = await AiProviderService.CallExactModelAsync(
                        "Ты — тестовый ассистент. Отвечай только требуемым значением.",
                        "Напиши только число 42",
                        0.0,
                        modelIndex);

                    if (!string.IsNullOrWhiteSpace(result) && result.Contains("42"))
                    {
                        testReport[model] = "✅ OK (Работает)";
                        verifiedWorkingModels.Add(model);
                    }
                    else
                    {
                        string err = AiProviderService.GetLastError(null);
                        testReport[model] = $"❌ Нет валидного ответа: {err}";
                    }
                }
                catch (Exception ex)
                {
                    testReport[model] = $"❌ Сеть: {ex.Message}";
                }

                await Task.Delay(1000);
            }

            var cloudflareKeys = ProtectedApiKeyStore.Load("cloudflare")
                .Count(entry =>
                {
                    if (string.IsNullOrWhiteSpace(entry)) return false;
                    int separator = entry.IndexOf('|');
                    if (separator <= 0 || separator == entry.Length - 1) return false;
                    string accountId = entry.Substring(0, separator).Trim();
                    string token = entry.Substring(separator + 1).Trim();
                    return Regex.IsMatch(accountId, "^[a-fA-F0-9]{32}$") && !string.IsNullOrWhiteSpace(token);
                });

            var providerKeyCounts = new Dictionary<string, int>
            {
                ["OpenRouter"] = ProtectedApiKeyStore.Load("openrouter").Count,
                ["Z.ai"] = ProtectedApiKeyStore.Load("zai").Count,
                ["Cloudflare Workers AI"] = cloudflareKeys
            };

            return Ok(new
            {
                Provider = "Multi-provider (OpenRouter, Z.ai, Cloudflare Workers AI)",
                ProviderKeyCounts = providerKeyCounts,
                VerifiedWorkingModels = verifiedWorkingModels,
                TestReport = testReport
            });
        }

        [HttpGet]
        [Route("status/{jobId}")]
        public IHttpActionResult GetJobStatus(string jobId)
        {
            if (string.IsNullOrWhiteSpace(jobId))
                return NotFound();

            var job = DatabaseService.GetJob(jobId);
            if (job == null)
                return NotFound();

            if (!job.IsCompleted && (DateTime.UtcNow - job.CreatedAt).TotalSeconds > 180)
            {
                job.IsCompleted = true;
                job.HasError = true;
                job.ErrorMessage = "Превышено время ожидания. Фоновый процесс генерации был прерван перезапуском сервера.";
                DatabaseService.UpsertJob(job);
            }

            return Ok(job);
        }

        [HttpPost]
        [Route("solve-custom")]
        public IHttpActionResult SolveCustomTasks([FromBody] CustomTasksRequestDto request)
        {
            if (request == null || request.Questions == null || !request.Questions.Any())
                return BadRequest("Список заданий пуст.");

            string jobId = Guid.NewGuid().ToString("N");
            var job = new DurableJobEntity
            {
                Id = jobId,
                ProgressPercent = 10,
                StatusText = $"Принято {request.Questions.Count} заданий. Классификация тем...",
                IsCompleted = false
            };
            DatabaseService.UpsertJob(job);

            System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(async ct =>
            {
                await ExecuteCustomTasksSolvingJobAsync(jobId, request);
            });

            return Ok(new { jobId = jobId });
        }

        private async Task ExecuteCustomTasksSolvingJobAsync(string jobId, CustomTasksRequestDto request)
        {
            var job = DatabaseService.GetJob(jobId);
            if (job == null) return;

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                int studentId = request.StudentId ?? 0;
                var studentProfile = studentId > 0 ? DatabaseService.GetStudentById(studentId) : null;
                int effectiveGrade = studentProfile != null && studentProfile.Grade > 0
                    ? studentProfile.Grade
                    : request.StudentGrade;

                var candidates = request.Questions
                    .Where(q => !string.IsNullOrWhiteSpace(q))
                    .Select(q => new TaskCandidateDto
                    {
                        TaskId = CreateTaskId("ext"),
                        Question = LatexSanitizer.Sanitize(NormalizeModelText(q)),
                        Topic = "Математика",
                        TopicId = "general",
                        Difficulty = "Средний",
                        Grade = effectiveGrade
                    })
                    .ToList();

                if (!candidates.Any())
                {
                    UpdateJobProgress(job, 100, "Не найдено корректных условий заданий.", isCompleted: true, result: new GenerateTasksResponseDto { Tasks = new List<FinalTaskDto>() });
                    return;
                }

                UpdateJobProgress(job, 25, "Определение тем заданий по каталогу...");
                var classificationMap = await ClassificationService.ClassifyAndVerifyTopicsAsync(
                    candidates,
                    request.StudentGrade,
                    (sys, user, temp, offset) => AiProviderService.CallModelAsync(sys, user, temp, offset, null, jobId)
                );

                foreach (var cand in candidates)
                {
                    if (classificationMap.TryGetValue(cand.TaskId, out var cr) && !string.IsNullOrWhiteSpace(cr.ConfirmedTopicId))
                    {
                        cand.TopicId = cr.ConfirmedTopicId;
                        cand.Topic = cr.ConfirmedTopicName;
                    }
                }

                var exactEquationCandidates = candidates
                    .Where(c => MathCoreTopicPolicy.IsStrictEquationTopic(c.TopicId))
                    .ToList();
                var exactEquationResults = new Dictionary<string, MathCoreResult>();

                foreach (var cand in exactEquationCandidates)
                {
                    var exact = MathCorePipeline.ProcessExactEquation(cand.Question);
                    if (!IsExactEquationTask(cand.TopicId, cand.Question, exact) ||
                        !LatexSanitizer.IsValid(cand.Question))
                        continue;

                    exact.StructuredSolution.Difficulty = cand.Difficulty;
                    if (SolutionValidator.Validate(cand.Question, exact.StructuredSolution, exact.Answer).IsValid)
                        exactEquationResults[cand.TaskId] = exact;
                }

                // Migrated topics never enter the legacy CAS/LLM solver and verifier chain.
                var legacyCandidates = candidates
                    .Where(c => !MathCoreTopicPolicy.IsStrictEquationTopic(c.TopicId))
                    .ToList();

                var casSolvers = new Dictionary<string, SolverResultDto>();
                var remainingCandidates = new List<TaskCandidateDto>();

                foreach (var cand in legacyCandidates)
                {
                    if (CasEngineService.TrySolveTaskText(
                            cand.Question,
                            out string casAnswer,
                            out string casSolution,
                            out var casStructuredSol))
                    {
                        casSolvers[cand.TaskId] = new SolverResultDto
                        {
                            TaskId = cand.TaskId,
                            Question = cand.Question,
                            Answer = casAnswer,
                            Solution = casSolution,
                            StructuredSolution = casStructuredSol
                        };
                    }
                    else
                    {
                        remainingCandidates.Add(cand);
                    }
                }

                UpdateJobProgress(job, 50, $"Решение задач (CAS: {casSolvers.Count}, LLM: {remainingCandidates.Count})...");

                List<SolverResultDto>[] solverResults;
                if (remainingCandidates.Any())
                {
                    solverResults = await RunIndependentSolversInChunksAsync(remainingCandidates, request.StudentGrade, jobId);
                    solverResults = await RepairMissingSolverCoverageAsync(remainingCandidates, solverResults, request.StudentGrade, jobId);
                }
                else
                {
                    solverResults = new List<SolverResultDto>[0];
                }

                if (casSolvers.Any())
                {
                    var casAuthorityBatch = casSolvers.Values.Select(s => new SolverResultDto
                    {
                        TaskId = s.TaskId,
                        Question = s.Question,
                        Answer = s.Answer,
                        Solution = s.Solution,
                        SolverId = "CAS-AUTHORITY"
                    }).ToList();

                    solverResults = solverResults.Concat(new[] { casAuthorityBatch }).ToArray();
                }

                var judgedSolutions = remainingCandidates.Any()
                    ? await RunSolutionJudgesInChunksAsync(remainingCandidates, solverResults, request.StudentGrade, jobId)
                    : new List<SolutionJudgeResultDto>();

                var solverConsensusByTask = BuildSolverConsensus(legacyCandidates, solverResults);
                judgedSolutions = NormalizeJudgedSolutions(legacyCandidates, judgedSolutions, solverConsensusByTask);

                UpdateJobProgress(job, 85, "Проверка правильности решений...");
                var acceptedForVerification = judgedSolutions.Where(x => x.Accepted).ToList();

                var casAccepted = acceptedForVerification.Where(x => casSolvers.ContainsKey(x.TaskId)).ToList();
                // CAS output is a candidate, not an independent proof. All accepted tasks must pass independent verification.
                            var llmAccepted = acceptedForVerification.ToList();

                List<VerificationResultDto>[] verifierResults;
                if (llmAccepted.Any())
                {
                    verifierResults = await RunIndependentVerifiersInChunksAsync(llmAccepted, jobId);
                    verifierResults = await RepairMissingVerifierCoverageAsync(llmAccepted, verifierResults, jobId);
                }
                else
                {
                    verifierResults = new List<VerificationResultDto>[0];
                }

                // Synthetic CAS votes are intentionally forbidden; only independent verifier responses count.
                var verifierVotesByTask = verifierResults
                    .SelectMany(x => x ?? new List<VerificationResultDto>())
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.TaskId))
                    .GroupBy(x => x.TaskId)
                    .ToDictionary(g => g.Key, g => new
                    {
                        Total = g.Count(),
                        Positive = g.Count(x => x.IsValid)
                    });

                // 5. ФИНАЛЬНЫЙ АРБИТР (Сценарии A–E: автоматический проход 3/3 и 2/2, судья — только при спорах 2/1)
                // AngouriMath is a solver component, not an independent verifier or proof of completeness.
                var casPreApprovedTasks = new List<SolutionJudgeResultDto>();
                var llmTasksToCheck = acceptedForVerification.ToList();

                var tasksNeedingArbitration = new List<SolutionJudgeResultDto>();
                var autoApprovedLlmTasks = new List<SolutionJudgeResultDto>();

                foreach (var task in llmTasksToCheck)
                {
                    if (verifierVotesByTask.TryGetValue(task.TaskId, out var v))
                    {
                        int positiveVotes = v.Positive;
                        int totalVotes = v.Total;

                        if ((totalVotes >= 3 && positiveVotes == 3) || (totalVotes == 2 && positiveVotes == 2))
                        {
                            autoApprovedLlmTasks.Add(task);
                        }
                        else if (positiveVotes >= 2)
                        {
                            tasksNeedingArbitration.Add(task);
                        }
                    }
                }

                var arbResults = tasksNeedingArbitration.Any()
                    ? await RunFinalJudgeInChunksAsync(tasksNeedingArbitration, verifierResults, jobId)
                    : new List<FinalJudgeResultDto>();

                var localFinalJudgeResults = new List<FinalJudgeResultDto>();

                foreach (var cp in casPreApprovedTasks)
                {
                    localFinalJudgeResults.Add(new FinalJudgeResultDto
                    {
                        TaskId = cp.TaskId,
                        IsApproved = true,
                        Reason = "Математически доказано локальным CAS-движком (AngouriMath)"
                    });
                }

                foreach (var ap in autoApprovedLlmTasks)
                {
                    localFinalJudgeResults.Add(new FinalJudgeResultDto
                    {
                        TaskId = ap.TaskId,
                        IsApproved = true,
                        Reason = "Единогласно одобрено верификаторами (без споров)"
                    });
                }

                foreach (var arb in arbResults.Where(x => x != null && x.IsApproved))
                {
                    localFinalJudgeResults.Add(new FinalJudgeResultDto
                    {
                        TaskId = arb.TaskId,
                        IsApproved = true,
                        Reason = arb.Reason ?? "Одобрено финальным арбитром"
                    });
                }

                var currentFinalApprovedMap = localFinalJudgeResults
                    .GroupBy(f => f.TaskId, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().IsApproved, StringComparer.OrdinalIgnoreCase);

                var finalTasks = new List<FinalTaskDto>();
                int unverifiedCount = exactEquationCandidates.Count(c => !exactEquationResults.ContainsKey(c.TaskId));

                foreach (var cand in exactEquationCandidates)
                {
                    if (!exactEquationResults.TryGetValue(cand.TaskId, out var exact))
                        continue;

                    finalTasks.Add(new FinalTaskDto
                    {
                        TaskId = cand.TaskId,
                        Question = LatexSanitizer.Sanitize(cand.Question),
                        Solution = LatexSanitizer.SanitizeSolution(exact.Solution),
                        Answer = LatexSanitizer.SanitizeAnswer(exact.Answer),
                        Topic = cand.Topic,
                        TopicId = cand.TopicId,
                        Difficulty = cand.Difficulty,
                        Grade = effectiveGrade,
                        StructuredSolution = exact.StructuredSolution
                    });
                }

                foreach (var cand in legacyCandidates)
                {
                    var judged = acceptedForVerification.FirstOrDefault(j => j.TaskId == cand.TaskId);
                    bool isApproved = currentFinalApprovedMap.TryGetValue(cand.TaskId, out bool ok) && ok;

                    if (isApproved && judged != null)
                    {
                        var structuredSol = (casSolvers.TryGetValue(cand.TaskId, out var cs) && cs.StructuredSolution != null)
                            ? cs.StructuredSolution
                            : LlmSolutionParser.Parse(judged.Solution, judged.Answer, cand.TopicId);

                        var solValidation = SolutionValidator.Validate(
                            cand.Question,
                            structuredSol,
                            judged.Answer
                        );

                        if (!solValidation.IsValid)
                        {
                            unverifiedCount++;
                            continue;
                        }

                        finalTasks.Add(new FinalTaskDto
                        {
                            TaskId = cand.TaskId,
                            Question = LatexSanitizer.Sanitize(cand.Question),
                            Solution = LatexSanitizer.SanitizeSolution(judged.Solution),
                            Answer = LatexSanitizer.SanitizeAnswer(judged.Answer),
                            Topic = cand.Topic,
                            TopicId = cand.TopicId,
                            Difficulty = cand.Difficulty,
                            Grade = request.StudentGrade,
                            StructuredSolution = structuredSol
                        });
                    }
                    else
                    {
                        unverifiedCount++;
                    }
                }

                if (finalTasks.Any())
                {
                    var taskEntities = finalTasks.Select(t => new GeneratedTaskDto
                    {
                        Id = t.TaskId,
                        StudentId = studentId,
                        TopicId = t.TopicId,
                        Difficulty = t.Difficulty,
                        Question = t.Question,
                        Solution = t.Solution,
                        Answer = t.Answer,
                        CreatedAt = DateTime.UtcNow,
                        StructuredSolutionJson = t.StructuredSolution?.ToJson()
                    });
                    DatabaseService.SaveGeneratedTasks(taskEntities);
                }

                string statusMsg = unverifiedCount > 0
                    ? $"Успешно решено и подтверждено: {finalTasks.Count} заданий. Не прошло проверку: {unverifiedCount}."
                    : $"Успешно обработано и подтверждено {finalTasks.Count} заданий.";

                var finalResult = new GenerateTasksResponseDto
                {
                    StudentId = studentId,
                    Message = statusMsg,
                    Tasks = finalTasks
                };

                UpdateJobProgress(job, 100, "Завершено!", isCompleted: true, result: finalResult);
            }
            catch (Exception ex)
            {
                UpdateJobProgress(job, 100, "Ошибка при решении заданий", isCompleted: true, hasError: true, errorMsg: ex.Message);
            }
        }

        private async Task ExecuteGenerationJobAsync(string jobId, TeacherRequestDto request)
        {
            var job = DatabaseService.GetJob(jobId);
            if (job == null) return;

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                int rawRequested = request.RequestedTaskCount > 0
                    ? request.RequestedTaskCount
                    : ExtractTaskCount(request.TeacherPrompt);

                // Keep requests practical while allowing substantially larger lessons than the old 32-task cap.
                int totalRequested = Math.Min(Math.Max(rawRequested, 1), 100);
                int studentId = request.StudentId ?? 0;

                var studentProfile = AdaptivePlanningService.LoadStudent(studentId);
                var studentHistorySet = AdaptivePlanningService.GetStudentTaskHistory(studentId);

                int targetGrade = studentProfile != null && studentProfile.Grade > 0
                    ? studentProfile.Grade
                    : request.StudentGrade;
                string targetDesc = studentProfile != null
                    ? $"{studentProfile.Desc}. Особенности: {studentProfile.Notes ?? "нет"}"
                    : (request.StudentDesc ?? "");

                UpdateJobProgress(job, 10, "Архитектурное планирование тем...");

                bool hasConfigs = request.TopicConfigs != null && request.TopicConfigs.Any(c => (c.Easy + c.Medium + c.Hard) > 0);

                bool isAdaptiveAuto = !hasConfigs && (string.IsNullOrWhiteSpace(request.TeacherPrompt) ||
                                      request.TeacherPrompt.IndexOf("адаптив", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      request.TeacherPrompt.IndexOf("автоподбор", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      request.TeacherPrompt.IndexOf("слабые", StringComparison.OrdinalIgnoreCase) >= 0);

                List<SubTaskBatchPlan> basePlans;

                if (hasConfigs)
                {
                    basePlans = BuildPlansFromTopicConfigs(request.TopicConfigs, targetGrade);
                    totalRequested = basePlans.Sum(p => p.Count);
                }
                else if (request.SelectedTopicIds != null && request.SelectedTopicIds.Any())
                {
                    basePlans = BuildPlansFromTopicIds(request.SelectedTopicIds, totalRequested, targetGrade, request.TopicTaskCounts);
                    totalRequested = basePlans.Sum(p => p.Count);
                }
                else if (isAdaptiveAuto && studentProfile != null)
                {
                    basePlans = BuildAdaptivePlans(studentProfile, totalRequested, GENERATOR_COUNT);
                }
                else
                {
                    basePlans = await ArchitectDecomposePrompt(
                        request.TeacherPrompt,
                        targetGrade,
                        targetDesc,
                        totalRequested,
                        GENERATOR_COUNT,
                        job.Id
                    );
                }

                var quotaPlans = basePlans
                    .Where(p => p != null && p.Count > 0)
                    .GroupBy(p => BuildQuotaKey(p.TopicId, p.Difficulty), StringComparer.OrdinalIgnoreCase)
                    .Select(g =>
                    {
                        var first = g.First();
                        return new SubTaskBatchPlan
                        {
                            BatchId = first.BatchId,
                            TopicId = first.TopicId,
                            SubTopic = first.SubTopic,
                            Difficulty = first.Difficulty,
                            Count = g.Sum(x => x.Count),
                            StudentGrade = first.StudentGrade,
                            TemplateExamples = first.TemplateExamples
                        };
                    })
                    .ToList();

                var approvedTasks = new List<FinalTaskDto>();
                var seenQuestions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var plan in basePlans)
                {
                    // Try a registered deterministic generator first, including strict equation topics.
                    // Strict topics are accepted only after independent exact-core verification.
                    if (MathTemplateEngine.SupportsTopic(plan.TopicId))
                    {
                        int needed = plan.Count;
                        int attempts = 0;
                        int maxAttempts = Math.Max(80, needed * 6);

                        var templateUsage = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        int maxSameTemplate = Math.Max(1, (int)Math.Ceiling(plan.Count / 3.0));

                        while (needed > 0 && attempts < maxAttempts)
                        {
                            attempts++;
                            GeneratedMathModel model;
                            try
                            {
                                model = MathTemplateEngine.Generate(plan.TopicId, plan.Difficulty);
                            }
                            catch (Exception ex)
                            {
                                MathGenerationDiagnostics.Write(jobId, "local_template_error",
                                    plan.TopicId + " | " + plan.Difficulty + " | " + ex.GetType().Name + ": " + ex.Message);
                                continue;
                            }
                            if (model == null || string.IsNullOrWhiteSpace(model.TemplateId))
                            {
                                MathGenerationDiagnostics.Write(jobId, "local_template_rejected",
                                    plan.TopicId + " | " + plan.Difficulty + " | empty model or TemplateId");
                                continue;
                            }

                            if (!string.Equals((model.Difficulty ?? "").Trim(), (plan.Difficulty ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                                continue;

                            var topicMeta = TopicCatalogService.ResolveTopic(plan.TopicId);
                            if (topicMeta == null || !ValidateSemanticContract(topicMeta, model, out _))
                                continue;

                            if (attempts <= maxAttempts / 2 &&
                                templateUsage.TryGetValue(model.TemplateId, out int usedCount) && usedCount >= maxSameTemplate)
                                continue;

                            string normQ = NormalizeForComparison(model.QuestionLatex);
                            if (!seenQuestions.Contains(normQ) && !studentHistorySet.Contains(normQ))
                            {
                                bool mathPassed = true;

                                if (MathCoreTopicPolicy.IsStrictEquationTopic(plan.TopicId))
                                {
                                    var mathCore = MathCorePipeline.ProcessExactEquation(model.QuestionLatex);
                                    if (IsExactEquationTask(plan.TopicId, model.QuestionLatex, mathCore, plan.Difficulty))
                                    {
                                        model.AnswerLatex = mathCore.Answer;
                                        model.SolutionLatex = mathCore.Solution;
                                        model.StructuredSolution = mathCore.StructuredSolution;
                                    }
                                    else
                                    {
                                        // No CAS/LLM fallback is allowed for a migrated topic.
                                        mathPassed = false;
                                    }
                                }
                                else if (IsCasApplicableTopic(plan.TopicId))
                                {
                                    var mathCore = MathCorePipeline.ProcessCandidate(model.QuestionLatex);
                                    if (mathCore.IsPublishable)
                                    {
                                        model.AnswerLatex = mathCore.Answer;
                                        model.SolutionLatex = mathCore.Solution;
                                        model.StructuredSolution = mathCore.StructuredSolution;
                                    }
                                    else if (CasEngineService.TrySolveTaskText(model.QuestionLatex, out string casAnswer, out _))
                                    {
                                        // Legacy cross-check remains only for topic families not yet migrated.
                                        mathPassed = !string.IsNullOrWhiteSpace(casAnswer) &&
                                                     MathAnswerComparer.AreEquivalent(model.AnswerLatex, casAnswer);
                                    }
                                    else
                                    {
                                        mathPassed = false;
                                    }
                                }

                                if (mathPassed && LatexSanitizer.IsValid(model.QuestionLatex))
                                {
                                    // Гарантируем наличие структурированного решения
                                    var structuredSol = model.StructuredSolution
                                        ?? LlmSolutionParser.Parse(model.SolutionLatex, model.AnswerLatex, model.TemplateId);

                                    // ГЕЙТ: Строгая валидация структуры и полноты решения
                                    var solValidation = SolutionValidator.Validate(
                                        model.QuestionLatex,
                                        structuredSol,
                                        model.AnswerLatex
                                    );

                                    if (!solValidation.IsValid)
                                    {
                                        continue;
                                    }

                                    seenQuestions.Add(normQ);
                                    templateUsage[model.TemplateId] = (templateUsage.TryGetValue(model.TemplateId, out int u) ? u : 0) + 1;
                                    approvedTasks.Add(new FinalTaskDto
                                    {
                                        TaskId = Guid.NewGuid().ToString("N"),
                                        TopicId = plan.TopicId,
                                        Topic = plan.SubTopic,
                                        Difficulty = plan.Difficulty,
                                        Question = LatexSanitizer.Sanitize(model.QuestionLatex),
                                        Solution = LatexSanitizer.SanitizeSolution(model.SolutionLatex),
                                        Answer = LatexSanitizer.SanitizeAnswer(model.AnswerLatex),
                                        Grade = plan.StudentGrade > 0 ? plan.StudentGrade : targetGrade,
                                        StructuredSolution = structuredSol,
                                        GenerationMethod = MathCoreTopicPolicy.IsStrictEquationTopic(plan.TopicId)
                                            ? "local_template_exact_core" : "local_template",
                                        GenerationDetails = MathCoreTopicPolicy.IsStrictEquationTopic(plan.TopicId)
                                            ? "Условие создано локальным MathTemplateEngine. Ответ и решение независимо получены точным MathCorePipeline; проверены соответствие теме, сложность, корректность и структура решения. ИИ и CAS не использовались."
                                            : "Условие, ответ и структурированное решение созданы локальным MathTemplateEngine по тематическому алгоритмическому шаблону; ИИ для этой задачи не использовался. Проверены соответствие теме, уровень сложности, LaTeX и структура решения. CAS применяется только к уравнениям/неравенствам, которые он действительно поддерживает. Это не копия записи из task_bank.json."
                                    });
                                    needed--;
                                }
                            }
                        }
                    }
                }

                if (approvedTasks.Count >= totalRequested)
                {
                    var taskEntities = approvedTasks.Select(t => new GeneratedTaskDto
                    {
                        Id = t.TaskId,
                        StudentId = studentId,
                        TopicId = t.TopicId,
                        Difficulty = t.Difficulty,
                        Question = t.Question,
                        Solution = t.Solution,
                        Answer = t.Answer,
                        CreatedAt = DateTime.UtcNow,
                        StructuredSolutionJson = t.StructuredSolution?.ToJson()
                    });
                    DatabaseService.SaveGeneratedTasks(taskEntities);

                    var instantResult = new GenerateTasksResponseDto
                    {
                        StudentId = studentId,
                        Message = $"Сформировано {approvedTasks.Count} заданий детерминированным ядром. Готово к уроку.",
                        Tasks = approvedTasks,
                        GenerationAudit = BuildGenerationAudit(jobId, totalRequested, quotaPlans, approvedTasks, 1)
                    };

                    UpdateJobProgress(job, 100, "Завершено математическим движком!", isCompleted: true, result: instantResult);
                    return;
                }

                int maxPipelineRounds = Math.Max(8,
                    (int)Math.Ceiling(totalRequested / (double)TASKS_PER_AI_CALL) + 2);
                int currentRound = 1;
                int roundsWithoutProgress = 0;

                while (approvedTasks.Count < totalRequested && currentRound <= maxPipelineRounds)
                {
                    int approvedBeforeRound = approvedTasks.Count;
                    var currentApprovedCounts = approvedTasks
                        .GroupBy(t => BuildQuotaKey(t.TopicId, t.Difficulty), StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

                    var roundPlans = new List<SubTaskBatchPlan>();
                    int batchCounter = currentRound * 100;

                    foreach (var quotaPlan in quotaPlans)
                    {
                        string quotaKey = BuildQuotaKey(quotaPlan.TopicId, quotaPlan.Difficulty);
                        int have = currentApprovedCounts.TryGetValue(quotaKey, out int current) ? current : 0;
                        int deficit = quotaPlan.Count - have;

                        if (deficit > 0)
                        {
                            roundPlans.Add(new SubTaskBatchPlan
                            {
                                BatchId = batchCounter++,
                                SubTopic = quotaPlan.SubTopic,
                                TopicId = quotaPlan.TopicId,
                                Difficulty = quotaPlan.Difficulty,
                                Count = Math.Min(deficit + 1, TASKS_PER_AI_CALL),
                                StudentGrade = quotaPlan.StudentGrade > 0 ? quotaPlan.StudentGrade : targetGrade,
                                TemplateExamples = quotaPlan.TemplateExamples
                            });
                        }
                    }

                    if (!roundPlans.Any()) break;

                    UpdateJobProgress(job, Math.Min(84, 16 + (currentRound - 1) * 25),
                        $"Раунд {currentRound}: подготовка недостающих условий...");

                    int roundRequested = roundPlans.Sum(p => p.Count);

                    var pool = await GenerateCandidatePoolAsync(roundPlans, targetGrade, roundRequested, jobId);
                    UpdateJobProgress(job, Math.Min(86, 24 + (currentRound - 1) * 25),
                        $"Раунд {currentRound}: получено кандидатов — {pool.Count}; математическая проверка...");
                    if (AiProviderService.IsDailyLimitReached(jobId)) break;
                    var candidates = ApplyStructuralDiversityFilter(pool, roundPlans);

                    candidates = candidates
                        .Where(c => !studentHistorySet.Contains(NormalizeForComparison(c.Question)))
                        .Where(c => seenQuestions.Add(NormalizeForComparison(c.Question)))
                        .ToList();

                    // The model supplies conditions only. The exact core solves and verifies every
                    // task in a migrated equation topic; unsupported candidates are discarded.
                    var strictEquationCandidates = candidates
                        .Where(c => MathCoreTopicPolicy.IsStrictEquationTopic(c.TopicId))
                        .ToList();
                    var strictQuotaTargets = quotaPlans
                        .GroupBy(p => BuildQuotaKey(p.TopicId, p.Difficulty), StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.Sum(p => p.Count), StringComparer.OrdinalIgnoreCase);

                    foreach (var cand in strictEquationCandidates)
                    {
                        if (approvedTasks.Count >= totalRequested)
                            break;

                        string quotaKey = BuildQuotaKey(cand.TopicId, cand.Difficulty);
                        int quotaTarget = strictQuotaTargets.TryGetValue(quotaKey, out int targetCount) ? targetCount : 0;
                        int alreadyApprovedForQuota = approvedTasks.Count(t =>
                            string.Equals(BuildQuotaKey(t.TopicId, t.Difficulty), quotaKey, StringComparison.OrdinalIgnoreCase));
                        if (quotaTarget <= 0 || alreadyApprovedForQuota >= quotaTarget)
                            continue;

                        var exactCore = MathCorePipeline.ProcessExactEquation(cand.Question);
                        if (!IsExactEquationTask(cand.TopicId, cand.Question, exactCore, cand.Difficulty))
                        {
                            string reason = exactCore == null || !exactCore.IsPublishable ? "solver_reject: " + (exactCore == null ? "null result" : exactCore.Diagnostic) :
                                (!MathCoreTopicPolicy.IsSupportedQuestionForm(cand.Question) ? "question_form_reject" :
                                (!MathCoreTopicPolicy.MatchesTopic(cand.TopicId, exactCore) ? "topic_or_degree_reject" : "difficulty_reject"));
                            MathGenerationDiagnostics.Write(jobId, "candidate_rejected", reason + " | " + cand.TopicId + " | " + cand.Difficulty + " | " + cand.Question);
                            continue;
                        }
                        if (!LatexSanitizer.IsValid(cand.Question))
                        {
                            MathGenerationDiagnostics.Write(jobId, "candidate_rejected", "latex_reject | " + cand.Question);
                            continue;
                        }

                        exactCore.StructuredSolution.Difficulty = cand.Difficulty;
                        var validation = SolutionValidator.Validate(
                            cand.Question, exactCore.StructuredSolution, exactCore.Answer);
                        if (!validation.IsValid)
                        {
                            MathGenerationDiagnostics.Write(jobId, "candidate_rejected", "solution_validation_reject: " + string.Join("; ", validation.Issues ?? new List<string>()) + " | " + cand.Question);
                            continue;
                        }
                        MathGenerationDiagnostics.Write(jobId, "candidate_accepted", cand.TopicId + " | " + cand.Difficulty + " | " + cand.Question);

                        approvedTasks.Add(new FinalTaskDto
                        {
                            TaskId = cand.TaskId,
                            Question = LatexSanitizer.Sanitize(cand.Question),
                            Solution = LatexSanitizer.SanitizeSolution(exactCore.Solution),
                            Answer = LatexSanitizer.SanitizeAnswer(exactCore.Answer),
                            Topic = cand.Topic,
                            TopicId = cand.TopicId,
                            Difficulty = cand.Difficulty,
                            Grade = cand.Grade > 0 ? cand.Grade : targetGrade,
                            StructuredSolution = exactCore.StructuredSolution,
                            GenerationMethod = "ai_exact_core",
                            GenerationDetails = "ИИ использовался только для составления условия. Локальное точное математическое ядро самостоятельно выполнило решение и построило структурированное объяснение; затем проверены допустимая форма уравнения, соответствие теме и сложности, корректность LaTeX и структура решения. Ответ и решение не принимались от ИИ."
                        });
                    }

                    candidates = candidates
                        .Where(c => !MathCoreTopicPolicy.IsStrictEquationTopic(c.TopicId))
                        .ToList();

                    if (candidates.Any())
                    {
                        var casSolvers = new Dictionary<string, SolverResultDto>();
                        var remainingCandidates = new List<TaskCandidateDto>();

                        foreach (var cand in candidates)
                        {
                            // The exact in-house solver has priority over every model-supplied answer.
                            var exactCore = MathCorePipeline.ProcessCandidate(cand.Question);
                            if (exactCore.IsPublishable)
                            {
                                casSolvers[cand.TaskId] = new SolverResultDto
                                {
                                    TaskId = cand.TaskId,
                                    Question = cand.Question,
                                    Answer = exactCore.Answer,
                                    Solution = exactCore.Solution,
                                    StructuredSolution = exactCore.StructuredSolution,
                                    SolverId = "EXACT-POLYNOMIAL-CORE"
                                };
                            }
                            else if (CasEngineService.TrySolveTaskText(
                                    cand.Question,
                                    out string casAnswer,
                                    out string casSolution,
                                    out var casStructuredSol))
                            {
                                // Legacy CAS is a candidate source only; it is not an approval vote.
                                casSolvers[cand.TaskId] = new SolverResultDto
                                {
                                    TaskId = cand.TaskId,
                                    Question = cand.Question,
                                    Answer = casAnswer,
                                    Solution = casSolution,
                                    StructuredSolution = casStructuredSol,
                                    SolverId = "ANGOURIMATH-CANDIDATE"
                                };
                            }
                            else
                            {
                                remainingCandidates.Add(cand);
                            }
                        }

                        UpdateJobProgress(job, Math.Min(90, 25 + (currentRound - 1) * 25), $"Раунд {currentRound}: решение задач (CAS: {casSolvers.Count}, LLM: {remainingCandidates.Count})...");

                        List<SolverResultDto>[] solverResults;
                        if (remainingCandidates.Any())
                        {
                            solverResults = await RunIndependentSolversInChunksAsync(remainingCandidates, targetGrade, jobId);
                            solverResults = await RepairMissingSolverCoverageAsync(remainingCandidates, solverResults, targetGrade, jobId);
                        }
                        else
                        {
                            solverResults = new List<SolverResultDto>[0];
                        }

                        if (casSolvers.Any())
                        {
                            var casAuthorityBatch = casSolvers.Values.Select(s => new SolverResultDto
                            {
                                TaskId = s.TaskId,
                                Question = s.Question,
                                Answer = s.Answer,
                                Solution = s.Solution,
                                SolverId = "CAS-AUTHORITY"
                            }).ToList();

                            solverResults = solverResults.Concat(new[] { casAuthorityBatch }).ToArray();
                        }

                        var judgedSolutions = remainingCandidates.Any()
                            ? await RunSolutionJudgesInChunksAsync(remainingCandidates, solverResults, targetGrade, jobId)
                            : new List<SolutionJudgeResultDto>();

                        var solverConsensusByTask = BuildSolverConsensus(candidates, solverResults);
                        judgedSolutions = NormalizeJudgedSolutions(candidates, judgedSolutions, solverConsensusByTask);

                        var acceptedForVerification = judgedSolutions.Where(x => x.Accepted).ToList();

                        if (acceptedForVerification.Any())
                        {
                            var casAccepted = acceptedForVerification.Where(x => casSolvers.ContainsKey(x.TaskId)).ToList();
                            var llmAccepted = acceptedForVerification.Where(x => !casSolvers.ContainsKey(x.TaskId)).ToList();

                            UpdateJobProgress(job, Math.Min(92, 35 + (currentRound - 1) * 25), $"Раунд {currentRound}: верификация решений...");

                            List<VerificationResultDto>[] verifierResults;
                            if (llmAccepted.Any())
                            {
                                verifierResults = await RunIndependentVerifiersInChunksAsync(llmAccepted, jobId);
                                verifierResults = await RepairMissingVerifierCoverageAsync(llmAccepted, verifierResults, jobId);
                            }
                            else
                            {
                                verifierResults = new List<VerificationResultDto>[0];
                            }

                            if (casAccepted.Any())
                            {
                                var casAuth = casAccepted.Select(x => new VerificationResultDto
                                {
                                    TaskId = x.TaskId,
                                    IsValid = true,
                                    VerifierId = "CAS-SymbolicEngine"
                                }).ToList();
                                verifierResults = verifierResults.Concat(new[] { casAuth }).ToArray();
                            }

                            var verifierVotesByTask = verifierResults
                                .SelectMany(x => x ?? new List<VerificationResultDto>())
                                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.TaskId))
                                .GroupBy(x => x.TaskId)
                                .ToDictionary(g => g.Key, g => new
                                {
                                    Total = g.Count(),
                                    Positive = g.Count(x => x.IsValid)
                                });

                            // 5. ФИНАЛЬНЫЙ АРБИТР (Сценарии A–E: автоматический проход 3/3 и 2/2, судья — только при спорах 2/1)
                            var casPreApprovedTasks = acceptedForVerification.Where(x => casSolvers.ContainsKey(x.TaskId)).ToList();
                            var llmTasksToCheck = acceptedForVerification.Where(x => !casSolvers.ContainsKey(x.TaskId)).ToList();

                            var tasksNeedingArbitration = new List<SolutionJudgeResultDto>();
                            var autoApprovedLlmTasks = new List<SolutionJudgeResultDto>();

                            foreach (var task in llmTasksToCheck)
                            {
                                if (verifierVotesByTask.TryGetValue(task.TaskId, out var v))
                                {
                                    int positiveVotes = v.Positive;
                                    int totalVotes = v.Total;

                                    if ((totalVotes >= 3 && positiveVotes == 3) || (totalVotes == 2 && positiveVotes == 2))
                                    {
                                        autoApprovedLlmTasks.Add(task);
                                    }
                                    else if (positiveVotes >= 2)
                                    {
                                        tasksNeedingArbitration.Add(task);
                                    }
                                }
                            }

                            var arbResults = tasksNeedingArbitration.Any()
                                ? await RunFinalJudgeInChunksAsync(tasksNeedingArbitration, verifierResults, jobId)
                                : new List<FinalJudgeResultDto>();

                            var localFinalJudgeResults = new List<FinalJudgeResultDto>();

                            foreach (var cp in casPreApprovedTasks)
                            {
                                localFinalJudgeResults.Add(new FinalJudgeResultDto
                                {
                                    TaskId = cp.TaskId,
                                    IsApproved = true,
                                    Reason = "Математически доказано локальным CAS-движком (AngouriMath)"
                                });
                            }

                            foreach (var ap in autoApprovedLlmTasks)
                            {
                                localFinalJudgeResults.Add(new FinalJudgeResultDto
                                {
                                    TaskId = ap.TaskId,
                                    IsApproved = true,
                                    Reason = "Единогласно одобрено верификаторами (без споров)"
                                });
                            }

                            foreach (var arb in arbResults.Where(x => x != null && x.IsApproved))
                            {
                                localFinalJudgeResults.Add(new FinalJudgeResultDto
                                {
                                    TaskId = arb.TaskId,
                                    IsApproved = true,
                                    Reason = arb.Reason ?? "Одобрено финальным арбитром"
                                });
                            }

                            var currentFinalApprovedMap = localFinalJudgeResults
                                .GroupBy(f => f.TaskId, StringComparer.OrdinalIgnoreCase)
                                .ToDictionary(g => g.Key, g => g.First().IsApproved, StringComparer.OrdinalIgnoreCase);

                            var strictlyApprovedJudged = acceptedForVerification
                                .Where(j => currentFinalApprovedMap.TryGetValue(j.TaskId, out bool ok) && ok)
                                .ToList();

                            if (strictlyApprovedJudged.Any())
                            {
                                var candidatesForClassification = strictlyApprovedJudged
                                    .Select(j => candidates.FirstOrDefault(c => c.TaskId == j.TaskId))
                                    .Where(c => c != null)
                                    .ToList();

                                var classificationMap = await ClassificationService.ClassifyAndVerifyTopicsAsync(
                                    candidatesForClassification,
                                    targetGrade,
                                    (sys, user, temp, offset) => AiProviderService.CallModelAsync(sys, user, temp, offset, null, jobId)
                                );

                                foreach (var judged in strictlyApprovedJudged)
                                {
                                    var cand = candidates.FirstOrDefault(c => c.TaskId == judged.TaskId);
                                    if (cand == null) continue;

                                    // ПУНКТ 40 ИНСТРУКЦИИ: Классификация — это строгий gate, а не механизм смены темы.
                                    // TopicId и Topic фиксируются планом генерации и никогда не перезаписываются.
                                    if (classificationMap != null && classificationMap.TryGetValue(cand.TaskId, out var classResult))
                                    {
                                        bool isExplicitSelection = request.SelectedTopicIds != null && request.SelectedTopicIds.Any();

                                        bool matchesExpectedTopic = string.Equals(classResult.ConfirmedTopicId, cand.TopicId, StringComparison.OrdinalIgnoreCase) ||
                                                                    classResult.MatchesExpected;

                                        if (!matchesExpectedTopic && !isExplicitSelection)
                                        {
                                            // Классификатор не подтвердил плановую тему задачи -> отсеиваем
                                            continue;
                                        }
                                    }

                                    if (!approvedTasks.Any(t => t.TaskId == judged.TaskId))
                                    {
                                        var structuredSol = (casSolvers.TryGetValue(cand.TaskId, out var cs) && cs.StructuredSolution != null)
                                            ? cs.StructuredSolution
                                            : LlmSolutionParser.Parse(judged.Solution, judged.Answer, cand.TopicId);

                                        // ГЕЙТ: Валидация решения перед добавлением
                                        var solValidation = SolutionValidator.Validate(
                                            cand.Question,
                                            structuredSol,
                                            judged.Answer
                                        );

                                        if (!solValidation.IsValid)
                                        {
                                            continue;
                                        }

                                        approvedTasks.Add(new FinalTaskDto
                                        {
                                            TaskId = judged.TaskId,
                                            Question = LatexSanitizer.Sanitize(judged.Question),
                                            Solution = LatexSanitizer.SanitizeSolution(judged.Solution),
                                            Answer = LatexSanitizer.SanitizeAnswer(judged.Answer),
                                            Topic = cand.Topic,
                                            TopicId = cand.TopicId,
                                            Difficulty = cand.Difficulty,
                                            Grade = targetGrade,
                                            StructuredSolution = structuredSol,
                                            GenerationMethod = casSolvers.ContainsKey(cand.TaskId) ? "ai_legacy_local" : "ai_legacy_models",
                                            GenerationDetails = casSolvers.ContainsKey(cand.TaskId)
                                                ? "ИИ сформировал условие. Кандидат решения был получен локальным MathCorePipeline/CAS, после чего прошёл проверки и арбитраж legacy-конвейера. Эта тема пока не переведена на строгую политику точного ядра; поэтому данный маршрут не равнозначен строгой схеме «ИИ только условие, ядро полностью решает и доказывает»."
                                                : "ИИ сформировал условие и кандидаты решения. Решение прошло независимый legacy-конвейер решателей, судей, тематической классификации и проверки структуры. Эта тема пока не переведена на строгую политику точного ядра; результат не является автономным доказательством локального ядра."
                                        });
                                    }

                                    if (approvedTasks.Count >= totalRequested) break;
                                }
                            }
                        }
                    }

                    if (approvedTasks.Count == approvedBeforeRound)
                        roundsWithoutProgress++;
                    else
                        roundsWithoutProgress = 0;

                    if (roundsWithoutProgress >= 2)
                        break;

                    currentRound++;
                }

                // Deterministic fallback: construct fresh linear equations only for still-missing
                // linear quotas. Every fallback candidate passes the same exact validation gates.
                foreach (var quotaPlan in quotaPlans.Where(p => MathCoreTopicPolicy.IsLinearTopic(p.TopicId)))
                {
                    string quotaKey = BuildQuotaKey(quotaPlan.TopicId, quotaPlan.Difficulty);
                    int have = approvedTasks.Count(t => string.Equals(BuildQuotaKey(t.TopicId, t.Difficulty), quotaKey, StringComparison.OrdinalIgnoreCase));
                    int missing = Math.Max(0, quotaPlan.Count - have);
                    if (missing == 0) continue;
                    var fallbackQuestions = ExactLinearEquationFallbackGenerator.Generate(
                        quotaPlan.TopicId, quotaPlan.Difficulty, missing * 5, quotaPlan.TopicId.GetHashCode() ^ missing);
                    int acceptedFallback = 0;
                    int maxSameStructure = Math.Max(1, Math.Min(2, (int)Math.Ceiling(quotaPlan.Count / 4.0)));
                    var structureCounts = approvedTasks
                        .Where(t => string.Equals(BuildQuotaKey(t.TopicId, t.Difficulty), quotaKey, StringComparison.OrdinalIgnoreCase))
                        .GroupBy(t => BuildStructuralFingerprint(t.Question), StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
                    foreach (var question in fallbackQuestions)
                    {
                        if (acceptedFallback >= missing) break;
                        string fingerprint = BuildStructuralFingerprint(question);
                        int sameShape = structureCounts.TryGetValue(fingerprint, out int usedShape) ? usedShape : 0;
                        if (sameShape >= maxSameStructure)
                        {
                            MathGenerationDiagnostics.Write(jobId, "fallback_rejected", "structure_repeat | " + quotaPlan.TopicId + " | " + quotaPlan.Difficulty + " | " + question);
                            continue;
                        }
                        string normalized = NormalizeForComparison(question);
                        if (!seenQuestions.Add(normalized) || studentHistorySet.Contains(normalized)) continue;
                        var exact = MathCorePipeline.ProcessExactEquation(question);
                        if (!MathCoreTopicPolicy.MatchesTask(quotaPlan.TopicId, question, quotaPlan.Difficulty, exact) ||
                            !LatexSanitizer.IsValid(question))
                        {
                            MathGenerationDiagnostics.Write(jobId, "fallback_rejected", quotaPlan.TopicId + " | " + quotaPlan.Difficulty + " | " + question);
                            continue;
                        }
                        exact.StructuredSolution.Difficulty = quotaPlan.Difficulty;
                        var validation = SolutionValidator.Validate(question, exact.StructuredSolution, exact.Answer);
                        if (!validation.IsValid)
                        {
                            MathGenerationDiagnostics.Write(jobId, "fallback_rejected", "solution_validation_reject: " + string.Join("; ", validation.Issues ?? new List<string>()) + " | " + question);
                            continue;
                        }
                        approvedTasks.Add(new FinalTaskDto
                        {
                            TaskId = CreateTaskId("fallback"),
                            Question = LatexSanitizer.Sanitize(question),
                            Solution = LatexSanitizer.SanitizeSolution(exact.Solution),
                            Answer = LatexSanitizer.SanitizeAnswer(exact.Answer),
                            Topic = quotaPlan.SubTopic,
                            TopicId = quotaPlan.TopicId,
                            Difficulty = quotaPlan.Difficulty,
                            Grade = quotaPlan.StudentGrade > 0 ? quotaPlan.StudentGrade : targetGrade,
                            StructuredSolution = exact.StructuredSolution,
                            GenerationMethod = "local_exact_fallback",
                            GenerationDetails = "ИИ не обеспечил всю квоту, поэтому для линейной темы использован резервный ExactLinearEquationFallbackGenerator. Он самостоятельно создал новое условие; MathCorePipeline решил уравнение и прошёл проверки темы, сложности и структуры решения. Это локальная резервная генерация, а не копирование задания из банка с заменой чисел."
                        });
                        acceptedFallback++;
                        structureCounts[fingerprint] = sameShape + 1;
                    }
                    MathGenerationDiagnostics.Write(jobId, "fallback_summary",
                        quotaPlan.TopicId + " | " + quotaPlan.Difficulty + " | missing=" + missing + " | accepted=" + acceptedFallback);
                }

                if (approvedTasks.Any())
                {
                    var taskEntities = approvedTasks.Select(t => new GeneratedTaskDto
                    {
                        Id = t.TaskId,
                        StudentId = studentId,
                        TopicId = t.TopicId,
                        Difficulty = t.Difficulty,
                        Question = t.Question,
                        Solution = t.Solution,
                        Answer = t.Answer,
                        CreatedAt = DateTime.UtcNow,
                        StructuredSolutionJson = t.StructuredSolution?.ToJson()
                    });
                    DatabaseService.SaveGeneratedTasks(taskEntities);
                }

                GenerateTasksResponseDto finalResult;
                if (!approvedTasks.Any())
                {
                    bool requestedStrictEquationTopic = quotaPlans.Any(p =>
                        MathCoreTopicPolicy.IsStrictEquationTopic(p.TopicId));

                    string lastErr = AiProviderService.GetLastError(jobId);
                    string details = !string.IsNullOrWhiteSpace(lastErr)
                        ? lastErr
                        : "Модели не вернули подходящие условия.";

                    finalResult = new GenerateTasksResponseDto
                    {
                        StudentId = studentId,
                        Message = requestedStrictEquationTopic
                            ? "Не удалось сформировать задания, прошедшие точную проверку математического ядра. Неподдержанные условия не были переданы на решение через CAS или ИИ. Попробуйте повторить генерацию."
                            : $"Ошибка OpenRouter: {details}",
                        Tasks = new List<FinalTaskDto>()
                    };
                }
                else
                {
                    string quotaStatus;
                    if (approvedTasks.Count >= totalRequested)
                    {
                        quotaStatus = "Задания успешно сформированы.";
                    }
                    else
                    {
                        var finalCounts = approvedTasks
                            .GroupBy(t => BuildQuotaKey(t.TopicId, t.Difficulty), StringComparer.OrdinalIgnoreCase)
                            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

                        var deficits = quotaPlans
                            .Select(p =>
                            {
                                string key = BuildQuotaKey(p.TopicId, p.Difficulty);
                                int have = finalCounts.TryGetValue(key, out int count) ? count : 0;
                                int missing = Math.Max(0, p.Count - have);
                                return missing > 0
                                    ? p.SubTopic + " (" + p.Difficulty + "): не хватает " + missing
                                    : null;
                            })
                            .Where(x => x != null)
                            .ToList();

                        quotaStatus = "НЕПОЛНЫЙ РЕЗУЛЬТАТ: сформировано " + approvedTasks.Count +
                            " из " + totalRequested + " заданий. " +
                            (deficits.Any() ? "Дефицит по квотам: " + string.Join("; ", deficits) + ". " : "") +
                            "Работа не соответствует исходному заказу; недостающие задания не были подменены заданиями других тем или уровней.";
                    }

                    finalResult = new GenerateTasksResponseDto
                    {
                        StudentId = studentId,
                        Message = quotaStatus + (approvedTasks.Count >= totalRequested
                            ? " Готово к проверке преподавателем."
                            : " Попробуйте повторить генерацию после устранения причин отказа."),
                        Tasks = approvedTasks
                    };
                }

                finalResult.GenerationAudit = BuildGenerationAudit(jobId, totalRequested, quotaPlans, approvedTasks, currentRound);
                MathGenerationDiagnostics.Write(jobId, "job_summary", "requested=" + totalRequested + "; approved=" + approvedTasks.Count + "; rounds=" + currentRound);
                UpdateJobProgress(
                    job,
                    100,
                    approvedTasks.Count >= totalRequested ? "Завершено!" : "Частичная генерация — заказ не выполнен",
                    isCompleted: true,
                    result: finalResult);
            }
            catch (Exception ex)
            {
                UpdateJobProgress(job, 100, "Ошибка генерации", isCompleted: true, hasError: true, errorMsg: ex.Message);
            }
        }

        private static List<SubTaskBatchPlan> BuildAdaptivePlans(StudentProfileDto student, int totalTasks, int workersCount)
        {
            var plans = AdaptivePlanningService.BuildStructuredLessonPlan(student, totalTasks);
            if (plans != null && plans.Any())
                return plans;

            return new List<SubTaskBatchPlan>
            {
                new SubTaskBatchPlan
                {
                    BatchId = 1,
                    SubTopic = "Линейные уравнения с одной переменной",
                    TopicId = "alg-07-linear-eq",
                    Difficulty = "Базовый",
                    Count = totalTasks,
                    StudentGrade = student.Grade,
                    TemplateExamples = TaskBankService.GetExamplesByTopicId("alg-07-linear-eq", "Базовый")
                }
            };
        }

        private async Task<List<SubTaskBatchPlan>> ArchitectDecomposePrompt(
            string prompt,
            int grade,
            string studentDesc,
            int totalTasks,
            int workersCount,
            string jobId)
        {
            var explicitTopics = ExtractExplicitTopics(prompt);
            if (explicitTopics.Count >= 2)
            {
                int baseCount = totalTasks / explicitTopics.Count;
                int remainder = totalTasks % explicitTopics.Count;
                var explicitPlans = new List<SubTaskBatchPlan>();

                for (int i = 0; i < explicitTopics.Count; i++)
                {
                    int count = baseCount + (i < remainder ? 1 : 0);
                    var meta = explicitTopics[i];
                    var examples = TaskBankService.GetExamplesByTopicId(meta.Id, "Средний");
                    if (!examples.Any()) examples = TaskBankService.GetExamplesForTopic(meta.Name);

                    explicitPlans.Add(new SubTaskBatchPlan
                    {
                        BatchId = i + 1,
                        SubTopic = meta.Name,
                        TopicId = meta.Id,
                        Difficulty = "Средний",
                        Count = count,
                        StudentGrade = grade,
                        TemplateExamples = examples
                    });
                }

                return explicitPlans.Where(x => x.Count > 0).ToList();
            }

            if (explicitTopics.Count == 1)
            {
                var meta = explicitTopics[0];
                return new List<SubTaskBatchPlan>
                {
                    new SubTaskBatchPlan
                    {
                        BatchId = 1,
                        SubTopic = meta.Name,
                        TopicId = meta.Id,
                        Difficulty = "Средний",
                        Count = totalTasks,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesByTopicId(meta.Id, "Средний")
                    }
                };
            }

            var localMatch = TopicCatalogService.ResolveTopic(prompt, allowFuzzy: true);
            if (localMatch != null)
            {
                return new List<SubTaskBatchPlan>
                {
                    new SubTaskBatchPlan
                    {
                        BatchId = 1,
                        SubTopic = localMatch.Name,
                        TopicId = localMatch.Id,
                        Difficulty = "Средний",
                        Count = totalTasks,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesByTopicId(localMatch.Id, "Средний")
                    }
                };
            }

            var availableTopics = TopicCatalogService.GetTopicsForGrade(grade);
            if (!availableTopics.Any()) availableTopics = TopicCatalogService.GetAll();

            string topicsCatalog = string.Join("\n", availableTopics.Select(t => $"- [{t.Id}] {t.Name}"));

            string architectSystemPrompt =
@"Ты — архитектор генерации экзаменационных задач по математике для ЦТ/ЦЭ в Беларуси.
Твоя задача — определить план генерации только для ШИРОКОГО запроса, когда преподаватель не перечислил конкретные темы.
Не придумывай темы вне переданного каталога.
Сумма Count должна быть ровно равна общему количеству задач.";

            string architectUserPrompt = $@"Запрос преподавателя: ""{prompt}"".
Класс: {grade}.
Дополнительное описание ученика: ""{studentDesc ?? ""}"".
Всего задач: {totalTasks}.
Количество генераторов: {workersCount}.

КАТАЛОГ ТЕМ:
{topicsCatalog}

Выбери не более {workersCount} наиболее подходящих тем и распредели между ними все {totalTasks} задач.
Верни СТРОГО JSON-массив объектов:
[
  {{""subTopic"": ""Название темы"", ""count"": 4}}
]
Сумма всех count должна быть ровно {totalTasks}.
Не добавляй пояснения до или после JSON.";

            string response = await AiProviderService.CallModelAsync(architectSystemPrompt, architectUserPrompt, 0.1, 0, null, jobId);
            var rawPlans = ParseJsonArray<Dictionary<string, object>>(response);

            var plans = new List<SubTaskBatchPlan>();
            int assigned = 0;

            for (int i = 0; i < workersCount; i++)
            {
                string topicName = prompt.Trim();
                string topicId = "general";
                int count = totalTasks / workersCount + (i < totalTasks % workersCount ? 1 : 0);

                if (rawPlans != null && rawPlans.Count > i)
                {
                    if (rawPlans[i].TryGetValue("subTopic", out object topicObj) && topicObj != null)
                    {
                        string candidate = topicObj.ToString().Trim();
                        var meta = TopicCatalogService.ResolveTopic(candidate);
                        if (meta != null)
                        {
                            topicName = meta.Name;
                            topicId = meta.Id;
                        }
                        else if (!string.IsNullOrWhiteSpace(candidate))
                        {
                            topicName = candidate;
                        }
                    }

                    if (rawPlans[i].TryGetValue("count", out object countObj))
                    {
                        int parsed = ParseInt(countObj);
                        if (parsed >= 0) count = parsed;
                    }
                }

                count = Math.Max(0, count);
                var examples = TaskBankService.GetExamplesByTopicId(topicId, "Средний");
                if (!examples.Any()) examples = TaskBankService.GetExamplesForTopic(topicName);

                plans.Add(new SubTaskBatchPlan
                {
                    BatchId = i + 1,
                    SubTopic = topicName,
                    TopicId = topicId,
                    Difficulty = "Средний",
                    Count = count,
                    StudentGrade = grade,
                    TemplateExamples = examples
                });

                assigned += count;
            }

            int difference = totalTasks - assigned;
            for (int i = 0; i < plans.Count && difference != 0; i++)
            {
                if (difference > 0)
                {
                    plans[i].Count++;
                    difference--;
                }
                else if (plans[i].Count > 0)
                {
                    plans[i].Count--;
                    difference++;
                }
            }

            if (plans.Sum(x => x.Count) != totalTasks)
            {
                plans.Clear();
                int baseCount = totalTasks / workersCount;
                int remainder = totalTasks % workersCount;
                var fallbackMeta = TopicCatalogService.ResolveTopic(prompt);

                for (int i = 0; i < workersCount; i++)
                {
                    int count = baseCount + (i < remainder ? 1 : 0);
                    plans.Add(new SubTaskBatchPlan
                    {
                        BatchId = i + 1,
                        SubTopic = fallbackMeta != null ? fallbackMeta.Name : prompt.Trim(),
                        TopicId = fallbackMeta != null ? fallbackMeta.Id : "general",
                        Difficulty = "Средний",
                        Count = count,
                        StudentGrade = grade,
                        TemplateExamples = TaskBankService.GetExamplesForTopic(prompt)
                    });
                }
            }

            return plans.Where(x => x.Count > 0).ToList();
        }

        private async Task<List<TaskCandidateDto>> GenerateCandidatePoolAsync(
            List<SubTaskBatchPlan> plans,
            int grade,
            int totalRequested,
            string jobId)
        {
            var all = new List<TaskCandidateDto>();
            int generatorId = 1;
            int consecutiveEmptyBatches = 0;
            foreach (var plan in plans.Where(p => p != null && p.Count > 0))
            {
                // One sequential model call per quota, requesting a controlled candidate reserve.
                int candidateTarget = Math.Min(30, Math.Max(plan.Count + 2, plan.Count * 2));
                var generatorPlan = new SubTaskBatchPlan
                {
                    BatchId = plan.BatchId * 100 + generatorId,
                    SubTopic = plan.SubTopic,
                    TopicId = plan.TopicId,
                    Difficulty = plan.Difficulty,
                    Count = candidateTarget,
                    StudentGrade = plan.StudentGrade,
                    TemplateExamples = plan.TemplateExamples
                };
                var batch = await RunGeneratorAgentAsync(generatorPlan, generatorId++, jobId);
                if (batch != null) all.AddRange(batch);
                int returnedCount = batch == null ? 0 : batch.Count;
                MathGenerationDiagnostics.Write(jobId, "ai_generation",
                    plan.TopicId + " | " + plan.Difficulty + " | requested=" + candidateTarget +
                    " | returned=" + returnedCount);

                consecutiveEmptyBatches = returnedCount == 0 ? consecutiveEmptyBatches + 1 : 0;
                if (consecutiveEmptyBatches >= 2)
                {
                    MathGenerationDiagnostics.Write(jobId, "ai_generation_stop",
                        "Two consecutive empty candidate batches; remaining AI topic calls skipped.");
                    break;
                }

                if (AiProviderService.IsDailyLimitReached(jobId)) break;
            }

            foreach (var cand in all)
            {
                if (cand != null && string.IsNullOrEmpty(cand.TaskId))
                {
                    cand.TaskId = CreateTaskId("cand");
                }
            }

            var unique = MergeUniqueCandidates(new List<TaskCandidateDto>(), all);
            return unique.Take(totalRequested * 2).ToList();
        }

        private static List<TaskCandidateDto> ApplyStructuralDiversityFilter(
            List<TaskCandidateDto> candidates,
            List<SubTaskBatchPlan> plans)
        {
            if (candidates == null || !candidates.Any())
                return new List<TaskCandidateDto>();

            var targets = (plans ?? new List<SubTaskBatchPlan>())
                .Where(p => p != null && p.Count > 0)
                .GroupBy(p => BuildQuotaKey(p.TopicId, p.Difficulty), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Count), StringComparer.OrdinalIgnoreCase);

            var approved = new List<TaskCandidateDto>();

            foreach (var group in candidates
                .Where(c => c != null)
                .GroupBy(c => BuildQuotaKey(c.TopicId, c.Difficulty), StringComparer.OrdinalIgnoreCase))
            {
                int targetCount = targets.TryGetValue(group.Key, out int target) ? target : 0;
                if (targetCount <= 0) continue;

                // Prefer structural variety first, but do not let the diversity preference
                // discard otherwise valid candidates needed to fill this exact quota.
                int candidateLimit = targetCount * 2;
                // Keep no more than roughly one quarter of a quota in the same equation shape.
                int maxSameStructure = Math.Max(1, Math.Min(2, (int)Math.Ceiling(targetCount / 4.0)));
                var structureCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var selectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var groupApproved = new List<TaskCandidateDto>();

                foreach (var task in group)
                {
                    string fingerprint = BuildStructuralFingerprint(task.Question);
                    int used = structureCounts.TryGetValue(fingerprint, out int count) ? count : 0;
                    if (used >= maxSameStructure) continue;

                    structureCounts[fingerprint] = used + 1;
                    if (selectedIds.Add(task.TaskId ?? NormalizeForComparison(task.Question)))
                        groupApproved.Add(task);

                    if (groupApproved.Count >= candidateLimit) break;
                }

                // Diversity is a preference, not a hard quota ceiling. First keep distinct
                // structures, then refill from other unique questions if the diverse pool is thin.
                // This prevents one common structure from reducing a requested 10-task quota to 1-2.
                if (groupApproved.Count < candidateLimit)
                {
                    foreach (var task in group)
                    {
                        string identity = task.TaskId ?? NormalizeForComparison(task.Question);
                        if (!selectedIds.Add(identity)) continue;
                        groupApproved.Add(task);
                        if (groupApproved.Count >= candidateLimit) break;
                    }
                }
                approved.AddRange(groupApproved);
            }

            return approved;
        }

        private async Task<List<TaskCandidateDto>> RunGeneratorAgentAsync(SubTaskBatchPlan plan, int agentId, string jobId)
        {
            if (plan == null || plan.Count <= 0) return new List<TaskCandidateDto>();

            bool strictEquationTopic = MathCoreTopicPolicy.IsStrictEquationTopic(plan.TopicId);
            string templatesBlock = "";
            if (!strictEquationTopic && plan.TemplateExamples != null && plan.TemplateExamples.Any())
            {
                templatesBlock = "\nЭТАЛОННЫЕ ЗАДАЧИ ИЗ БАНКА:\n"
                    + string.Join("\n", plan.TemplateExamples.Take(6).Select((ex, idx) => $"[Образец {idx + 1}]: {ex}"))
                    + "\nИспользуй их как эталон структуры и уровня, но НЕ копируй формулировки и числа.\n";
            }

            string systemPrompt =
@"Ты — независимый составитель экзаменационных задач ЦТ/ЦЭ по математике в Беларуси.
ЯЗЫК: СТРОГО РУССКИЙ. Все условия, формулировки и вопросы составляй исключительно на грамотном русском языке. Любой английский текст в формулировках условий категорически запрещен.
Ты создаёшь только новые задачи, а не решения.
Не копируй образцы дословно.
КАЖДАЯ задача обязана проверять именно указанную тему и не должна требовать другой основной темы.
Для знака умножения используй \cdot (например: $12 \cdot 5$), не используй \times.
Каждая задача должна быть математически однозначной, соответствовать указанной теме и уровню.";

            string specificCriteria = strictEquationTopic ? "" : TaskBankService.GetCriteria(plan.TopicId, plan.Difficulty);
            string criteriaBlock = !string.IsNullOrWhiteSpace(specificCriteria)
                ? $"\nКРИТЕРИИ СЛОЖНОСТИ ДЛЯ ЭТОЙ ТЕМЫ ИЗ УЧЕБНИКА:\n{specificCriteria}\n"
                : "";

            if (strictEquationTopic)
            {
                systemPrompt = @"Ты создаёшь условия математических уравнений для ЦТ/ЦЭ.
Ты не решаешь задачи и не предлагаешь ответы.
Генерируй только одно уравнение с одной переменной x, строго указанной степени.
Не используй системы, неравенства, параметры, текстовые задачи, дополнительные выражения по Виету,
переменные в знаменателе, корни, логарифмы и тригонометрию.
Ответом должен быть только русский текст условия с формулой в LaTeX.";
            }

            string difficultyInstructions = plan.Difficulty == "Базовый"
                ? "типовые примеры в 1-2 действия"
                : (plan.Difficulty == "Сложный" ? "уровень части B ЦТ/ЦЭ с нестандартными шагами или ограничениями" : "стандартная программная задача средней сложности");

            string userPrompt;
            if (strictEquationTopic)
            {
                string degreeRule = MathCoreTopicPolicy.IsLinearTopic(plan.TopicId)
                    ? "Степень после раскрытия скобок должна быть ровно 1; коэффициент при x не равен нулю."
                    : "Степень после раскрытия скобок должна быть ровно 2; коэффициент при x^2 не равен нулю.";
                string normalizedDifficulty = (plan.Difficulty ?? "").Trim().ToLowerInvariant();
                bool bracketsRequired = MathCoreTopicPolicy.RequiresBrackets(plan.TopicId);
                string levelRule = normalizedDifficulty.Contains("баз") || normalizedDifficulty.Contains("easy")
                    ? (bracketsRequired
                        ? "обязательно одна простая пара скобок; только целые коэффициенты, без дробей, десятичных чисел и переменной в обеих частях"
                        : "только простые целые коэффициенты, без скобок, дробей, десятичных чисел и переменной в обеих частях")
                    : normalizedDifficulty.Contains("слож") || normalizedDifficulty.Contains("hard")
                        ? (bracketsRequired
                            ? "обязательно скобки и минимум два дополнительных признака: рациональные коэффициенты, десятичные коэффициенты или переменная в обеих частях"
                            : "обязательно сочетай минимум два признака: рациональные коэффициенты, скобки, десятичные коэффициенты или переменную в обеих частях")
                        : (bracketsRequired
                            ? "обязательно скобки и минимум один дополнительный признак: рациональные/десятичные коэффициенты или переменная в обеих частях"
                            : "обязательно используй минимум один признак: скобки, рациональные/десятичные коэффициенты или переменную в обеих частях");

                string diversityRule = bracketsRequired
                    ? @"ОБЯЗАТЕЛЬНОЕ РАЗНООБРАЗИЕ ФОРМ:
- Используй разные формы: a(x+b)=c; a(x-b)=c; a(b-x)=c; a(x+b)+c=d;
- для среднего уровня: a(x+b)=cx+d; a(x-b)=cx+d; a(x+b)=c(x+d); a(x+b)-c=dx+e;
- для сложного уровня: дробные коэффициенты перед скобками, дробные коэффициенты при x, дробные свободные члены и разные расположения этих элементов.
"
                    : @"ОБЯЗАТЕЛЬНОЕ РАЗНООБРАЗИЕ ФОРМ:
- Используй формы ax+b=c; ax+b=cx+d; a(x+b)=c; a(x+b)=cx+d;
- меняй расположение неизвестной в обеих частях, наличие скобок, знаки и типы коэффициентов в рамках заданного уровня.
";
                userPrompt = $@"Составь {plan.Count} НОВЫХ И СТРУКТУРНО РАЗНЫХ задач для темы ""{plan.SubTopic}"".
Класс: {plan.StudentGrade}. Уровень: {plan.Difficulty}; {levelRule}.
{degreeRule}
{diversityRule}
КРИТИЧЕСКОЕ ТРЕБОВАНИЕ К РАЗНООБРАЗИЮ:
1. Не создавай серию уравнений одного вида с заменой только чисел.
2. Не более двух задач одной структурной формы на весь список.
3. Каждая следующая задача должна использовать другую форму уравнения или другое расположение слагаемых/скобок.
4. Не считай замену коэффициентов, знаков или чисел новым типом задания.
Формат каждой задачи строго такой: ""Решите уравнение $...=...$."" Допускается только одна переменная x.
Разрешены целые и конечные десятичные коэффициенты, дроби вида \frac{{a}}{{b}}, скобки, сложение, вычитание, умножение и деление на ненулевые числовые константы.
Каждая задача должна иметь корректное математическое условие и однозначное множество действительных решений.
Не используй формулы Виета для вычисления дополнительных выражений, текстовые задачи и вопросы, отличные от решения самого уравнения.
Не добавляй решение, ответ, подсказки, нумерацию или пояснения.
Верни СТРОГО JSON-массив строк ровно из {plan.Count} элементов. Каждая строка — отдельное условие на русском языке.";
            }
            else
            {
                userPrompt = $@"Составь ровно {plan.Count} новых задач.
Тема: ""{plan.SubTopic}"".
Уровень сложности: {plan.Difficulty} ({difficultyInstructions}).
Класс: {plan.StudentGrade}.
ID генератора: {agentId}.
{criteriaBlock}
{templatesBlock}
Требования:
1. Только условия задач НА ЧИСТОМ РУССКОМ ЯЗЫКЕ. Ни одного слова на английском!
2. Никаких решений, ответов и нумерации.
3. Все математические формулы и переменные оформляй внутри $...$.
4. Для умножения чисел пиши \cdot ($5 \cdot 8$).
5. Условие должно быть самодостаточным и заканчиваться чётким вопросом.
6. Не используй Markdown-кодовые блоки.
7. Верни СТРОГО JSON-массив строк.
8. Количество строк должно быть ровно {plan.Count}.";
            }

            string raw = await AiProviderService.CallModelAsync(
                systemPrompt,
                userPrompt,
                0.4,
                agentId % AiProviderService.Models.Length,
                txt => ParseJsonArray<string>(txt).Any(),
                jobId
            );

            var questions = ParseJsonArray<string>(raw);
            MathGenerationDiagnostics.Write(jobId, "ai_raw", "batch=" + plan.BatchId + "; parsed=" + questions.Count + "; requested=" + plan.Count + "; rawLength=" + (raw ?? "").Length);

            if (!questions.Any() && !string.IsNullOrWhiteSpace(raw))
            {
                var lines = raw.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(CleanFallbackTaskLine)
                    .Where(x => IsPlausibleTask(x))
                    .Take(plan.Count)
                    .ToList();
                questions.AddRange(lines);
            }

            return questions
                .Select(x => LatexSanitizer.Sanitize(NormalizeModelText(x)))
                .Where(x => IsPlausibleTask(x) && IsRussianTask(x) && LatexSanitizer.IsValid(x))
                .Select(x => new TaskCandidateDto
                {
                    TaskId = CreateTaskId($"g{plan.BatchId}"),
                    Question = x,
                    Topic = plan.SubTopic,
                    TopicId = plan.TopicId,
                    Difficulty = plan.Difficulty,
                    Grade = plan.StudentGrade
                })
                .Take(plan.Count)
                .ToList();
        }

        private async Task<List<SolverResultDto>[]> RunIndependentSolversInChunksAsync(
            List<TaskCandidateDto> tasks,
            int grade,
            string jobId = null)
        {
            var chunks = Chunk(tasks, TASKS_PER_AI_CALL);
            var calls = new List<Task<List<SolverResultDto>>>();

            foreach (var chunk in chunks)
            {
                for (int solverId = 1; solverId <= SOLVER_COUNT; solverId++)
                {
                    calls.Add(RunSolverAgentAsync(chunk, solverId, grade, jobId));
                }
            }

            return await Task.WhenAll(calls);
        }

        private async Task<List<SolutionJudgeResultDto>> RunSolutionJudgesInChunksAsync(
            List<TaskCandidateDto> tasks,
            List<SolverResultDto>[] solverResults,
            int grade,
            string jobId = null)
        {
            var output = new List<SolutionJudgeResultDto>();
            var flatSolvers = (solverResults ?? new List<SolverResultDto>[0])
                .SelectMany(x => x ?? new List<SolverResultDto>())
                .ToList();

            foreach (var chunk in Chunk(tasks, TASKS_PER_AI_CALL))
            {
                var chunkIds = new HashSet<string>(chunk.Select(x => x.TaskId), StringComparer.OrdinalIgnoreCase);
                var chunkSolvers = flatSolvers.Where(x => x != null && chunkIds.Contains(x.TaskId)).ToArray();
                var judged = await RunSolutionJudgeAgentAsync(chunk, new[] { chunkSolvers.ToList() }, grade, jobId);
                if (judged != null) output.AddRange(judged);
            }

            return output;
        }

        private async Task<List<VerificationResultDto>[]> RunIndependentVerifiersInChunksAsync(
            List<SolutionJudgeResultDto> judgedTasks,
            string jobId = null)
        {
            var chunks = Chunk(judgedTasks, TASKS_PER_AI_CALL);
            var calls = new List<Task<List<VerificationResultDto>>>();

            foreach (var chunk in chunks)
            {
                for (int verifierId = 1; verifierId <= VERIFIER_COUNT; verifierId++)
                {
                    calls.Add(RunVerifierAgentAsync(chunk, verifierId, jobId));
                }
            }

            return await Task.WhenAll(calls);
        }

        private async Task<List<FinalJudgeResultDto>> RunFinalJudgeInChunksAsync(
            List<SolutionJudgeResultDto> preApprovedTasks,
            List<VerificationResultDto>[] verifierResults,
            string jobId = null)
        {
            var output = new List<FinalJudgeResultDto>();
            if (preApprovedTasks == null || !preApprovedTasks.Any()) return output;

            var chunks = Chunk(preApprovedTasks, TASKS_PER_AI_CALL);

            foreach (var chunk in chunks)
            {
                var chunkIds = new HashSet<string>(chunk.Select(x => x.TaskId), StringComparer.OrdinalIgnoreCase);

                var chunkVerifierResults = (verifierResults ?? new List<VerificationResultDto>[0])
                    .Select(batch => (batch ?? new List<VerificationResultDto>()).Where(v => v != null && chunkIds.Contains(v.TaskId)).ToList())
                    .ToArray();

                var judgedChunk = await RunFinalJudgeAgentAsync(chunk, chunkVerifierResults, jobId);
                if (judgedChunk != null)
                {
                    output.AddRange(judgedChunk);
                }
            }

            return output;
        }

        private static List<List<T>> Chunk<T>(List<T> items, int chunkSize)
        {
            var result = new List<List<T>>();
            if (items == null || items.Count == 0 || chunkSize <= 0) return result;

            for (int i = 0; i < items.Count; i += chunkSize)
            {
                result.Add(items.Skip(i).Take(chunkSize).ToList());
            }

            return result;
        }

        private async Task<List<SolverResultDto>> RunSolverAgentAsync(
            List<TaskCandidateDto> tasks,
            int solverId,
            int grade,
            string jobId = null)
        {
            if (tasks == null || !tasks.Any()) return new List<SolverResultDto>();

            string serializedTasks = JsonConvert.SerializeObject(tasks);
            string systemPrompt =
@"Ты — независимый решатель математических задач уровня ЦТ/ЦЭ.
Решай задачи самостоятельно, не предполагая, что решения других агентов правильные.
Проверяй ОДЗ, допустимые значения, промежуточные преобразования и финальный ответ.
Если условие некорректно или неоднозначно, пометь это через пустое решение и явно укажи проблему в answer.";

            string userPrompt = $@"Реши ВСЕ переданные задачи ({grade} класс).
Ты решатель №{solverId}.

ЗАДАЧИ:
{serializedTasks}

Для каждой задачи верни объект:
{{
  ""taskId"": ""исходный taskId"",
  ""question"": ""исходное условие без изменений"",
  ""solution"": ""пошаговое независимое решение"",
  ""answer"": ""точный финальный ответ"",
  ""solverId"": ""S{solverId}""
}}

Все формулы внутри строк оформляй через $...$.
Верни СТРОГО JSON-массив объектов. Не добавляй пояснений.";

            int modelIdx = GetSolverModelIndex(solverId);
            string targetModel = AiProviderService.Models[modelIdx];

            string raw = await AiProviderService.CallExactModelAsync(
                systemPrompt,
                userPrompt,
                0.15 + solverId * 0.03,
                modelIdx,
                txt => ParseJsonArray<SolverResultDto>(txt).Any(),
                jobId
            );

            var result = ParseJsonArray<SolverResultDto>(raw);
            if (result != null)
            {
                foreach (var r in result)
                {
                    r.ModelId = targetModel;
                    r.SolverId = "S" + solverId;
                }
            }

            return NormalizeSolverResults(result, tasks, solverId);
        }

        private static List<SolverResultDto> NormalizeSolverResults(
            List<SolverResultDto> rawResults,
            List<TaskCandidateDto> tasks,
            int solverId)
        {
            var results = rawResults ?? new List<SolverResultDto>();
            var clean = new List<SolverResultDto>();
            var usedTaskIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in results)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.TaskId)) continue;

                var expected = tasks.FirstOrDefault(t =>
                    string.Equals(t.TaskId, item.TaskId, StringComparison.OrdinalIgnoreCase));

                if (expected == null || usedTaskIds.Contains(expected.TaskId)) continue;
                if (string.IsNullOrWhiteSpace(item.Solution) || string.IsNullOrWhiteSpace(item.Answer)) continue;

                item.TaskId = expected.TaskId;
                item.Question = expected.Question;
                item.SolverId = "S" + solverId;
                usedTaskIds.Add(expected.TaskId);
                clean.Add(item);
            }

            return clean;
        }

        private async Task<List<SolverResultDto>[]> RepairMissingSolverCoverageAsync(
            List<TaskCandidateDto> tasks,
            List<SolverResultDto>[] current,
            int grade,
            string jobId = null)
        {
            var result = current ?? new List<SolverResultDto>[0];
            var flat = result.SelectMany(x => x ?? new List<SolverResultDto>()).ToList();
            var repairCalls = new List<Task<List<SolverResultDto>>>();

            for (int solverId = 1; solverId <= SOLVER_COUNT; solverId++)
            {
                string solverKey = "S" + solverId;
                var missing = tasks
                    .Where(task => !flat.Any(r => r != null &&
                        r.TaskId.Equals(task.TaskId, StringComparison.OrdinalIgnoreCase) &&
                        r.SolverId.Equals(solverKey, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                foreach (var chunk in Chunk(missing, TASKS_PER_AI_CALL))
                {
                    if (chunk.Any())
                    {
                        repairCalls.Add(RunSolverAgentAsync(chunk, solverId, grade, jobId));
                    }
                }
            }

            if (!repairCalls.Any()) return result;

            var repaired = await Task.WhenAll(repairCalls);
            return result.Concat(repaired).ToArray();
        }

        private static Dictionary<string, SolverResultDto> BuildSolverConsensus(
            List<TaskCandidateDto> tasks,
            List<SolverResultDto>[] solverResults)
        {
            var flat = (solverResults ?? new List<SolverResultDto>[0])
                .SelectMany(x => x ?? new List<SolverResultDto>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.TaskId) && !string.IsNullOrWhiteSpace(x.Answer))
                .ToList();

            var output = new Dictionary<string, SolverResultDto>(StringComparer.OrdinalIgnoreCase);

            foreach (var task in tasks)
            {
                var taskSolvers = flat
                    .Where(x => string.Equals(x.TaskId, task.TaskId, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!taskSolvers.Any()) continue;

                var clusters = new List<List<SolverResultDto>>();

                foreach (var solver in taskSolvers)
                {
                    string normAns = NormalizeAnswerForComparison(solver.Answer);

                    var existingCluster = clusters.FirstOrDefault(c =>
                        MathAnswerComparer.AreEquivalent(c[0].Answer, solver.Answer) ||
                        NormalizeAnswerForComparison(c[0].Answer) == normAns);

                    if (existingCluster != null)
                    {
                        existingCluster.Add(solver);
                    }
                    else
                    {
                        clusters.Add(new List<SolverResultDto> { solver });
                    }
                }

                var topCluster = clusters.OrderByDescending(c => c.Count).FirstOrDefault();
                if (topCluster != null)
                {
                    int distinctModels = topCluster
                        .Select(x => x.ModelId)
                        .Where(m => !string.IsNullOrWhiteSpace(m))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Count();

                    bool isCas = topCluster.Any(x => x.SolverId == "CAS-AUTHORITY");
                    if (isCas || distinctModels >= MIN_SOLVER_AGREEMENT)
                    {
                        output[task.TaskId] = topCluster.First();
                    }
                }
            }

            return output;
        }

        private static List<SolutionJudgeResultDto> NormalizeJudgedSolutions(
            List<TaskCandidateDto> tasks,
            List<SolutionJudgeResultDto> judgeResults,
            Dictionary<string, SolverResultDto> solverConsensus)
        {
            var output = new List<SolutionJudgeResultDto>();
            var raw = judgeResults ?? new List<SolutionJudgeResultDto>();
            var byId = raw
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.TaskId))
                .GroupBy(x => x.TaskId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var task in tasks)
            {
                SolutionJudgeResultDto judge = null;
                byId.TryGetValue(task.TaskId, out judge);

                SolverResultDto consensus = null;
                bool hasConsensus = solverConsensus != null && solverConsensus.TryGetValue(task.TaskId, out consensus);

                if (!hasConsensus)
                {
                    output.Add(new SolutionJudgeResultDto
                    {
                        TaskId = task.TaskId,
                        Question = task.Question,
                        Accepted = false,
                        Reason = $"[RejectReason: NoSolverConsensus] Независимые решатели не сошлись в ответах или не набрали минимум {MIN_SOLVER_AGREEMENT} голосов разных моделей."
                    });
                    continue;
                }

                if (judge == null)
                {
                    output.Add(new SolutionJudgeResultDto
                    {
                        TaskId = task.TaskId,
                        Question = task.Question,
                        Solution = consensus.Solution,
                        Answer = consensus.Answer,
                        Accepted = true,
                        Reason = "Резервный consensus: независимые решатели пришли к эквивалентному математическому ответу."
                    });
                    continue;
                }

                judge.TaskId = task.TaskId;
                judge.Question = task.Question;

                bool judgeAgreesWithConsensus = !string.IsNullOrWhiteSpace(judge.Answer) &&
                                                MathAnswerComparer.AreEquivalent(judge.Answer, consensus.Answer);

                if (!judgeAgreesWithConsensus)
                {
                    judge.Accepted = false;
                    judge.Reason = $"[RejectReason: JudgeDisagreement] Судья отклонил решение: его ответ ('{judge.Answer}') не совпал с консенсусом решателей ('{consensus.Answer}').";
                }
                else if (string.IsNullOrWhiteSpace(judge.Solution) || string.IsNullOrWhiteSpace(judge.Answer))
                {
                    judge.Solution = consensus.Solution;
                    judge.Answer = consensus.Answer;
                    judge.Accepted = true;
                    judge.Reason = "Судья подтвердил ответ; решение дополнено эталонным шагом решателя.";
                }

                output.Add(judge);
            }

            return output;
        }

        private async Task<List<VerificationResultDto>[]> RepairMissingVerifierCoverageAsync(
            List<SolutionJudgeResultDto> judgedTasks,
            List<VerificationResultDto>[] current,
            string jobId = null)
        {
            var result = current ?? new List<VerificationResultDto>[0];
            var flat = result.SelectMany(x => x ?? new List<VerificationResultDto>()).ToList();
            var repairCalls = new List<Task<List<VerificationResultDto>>>();

            for (int verifierId = 1; verifierId <= VERIFIER_COUNT; verifierId++)
            {
                string verifierKey = "V" + verifierId;
                var missing = judgedTasks
                    .Where(x => x != null && !flat.Any(v => v != null &&
                        v.TaskId.Equals(x.TaskId, StringComparison.OrdinalIgnoreCase) &&
                        v.VerifierId.Equals(verifierKey, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                foreach (var chunk in Chunk(missing, TASKS_PER_AI_CALL))
                {
                    if (chunk.Any())
                    {
                        repairCalls.Add(RunVerifierAgentAsync(chunk, verifierId, jobId));
                    }
                }
            }

            if (!repairCalls.Any()) return result;

            var repaired = await Task.WhenAll(repairCalls);
            return result.Concat(repaired).ToArray();
        }

        private async Task<List<SolutionJudgeResultDto>> RunSolutionJudgeAgentAsync(
            List<TaskCandidateDto> tasks,
            List<SolverResultDto>[] solverResults,
            int grade,
            string jobId = null)
        {
            var byTask = tasks.ToDictionary(t => t.TaskId, t => new List<SolverResultDto>());

            foreach (var solverBatch in solverResults ?? new List<SolverResultDto>[0])
            {
                foreach (var solverResult in solverBatch ?? new List<SolverResultDto>())
                {
                    if (solverResult != null && byTask.ContainsKey(solverResult.TaskId))
                        byTask[solverResult.TaskId].Add(solverResult);
                }
            }

            var consensusInput = byTask
                .Where(kvp => kvp.Value.Count >= MIN_SOLVER_AGREEMENT)
                .Select(kvp => new
                {
                    taskId = kvp.Key,
                    question = tasks.First(x => x.TaskId == kvp.Key).Question,
                    solutions = kvp.Value.Select(v => new
                    {
                        solverId = v.SolverId,
                        solution = v.Solution,
                        answer = v.Answer
                    }).ToList()
                }).ToList();

            string systemPrompt =
@"Ты — судья независимых математических решений.
Твоя задача — сравнить решения разных решателей одной и той же задачи.

Правила:
1. Не выбирай ответ только по большинству механически.
2. Перепроверь спорные места математически.
3. Если минимум два независимых решения согласуются и математически корректны, сформируй итоговую версию.
4. Если решения расходятся и нет уверенности в правильном результате, задача должна получить accepted=false.
5. Не меняй условие задачи без необходимости.
6. Принимается только полностью проверяемое решение с однозначным ответом.";

            string userPrompt = $@"Класс: {grade}.
Сравни решения по каждой задаче.

ДАННЫЕ:
{JsonConvert.SerializeObject(consensusInput)}

Для каждой задачи верни:
{{
  ""taskId"": ""ID"",
  ""question"": ""исходное условие"",
  ""solution"": ""итоговое корректное решение"",
  ""answer"": ""итоговый ответ"",
  ""accepted"": true,
  ""reason"": ""краткое обоснование согласования""
}}

Условия принятия:
- accepted=true только если математическая корректность подтверждена;
- желательно наличие не менее {MIN_SOLVER_AGREEMENT} согласующихся независимых решений;
- если надёжного консенсуса нет, accepted=false.
Верни СТРОГО JSON-массив.";

            string raw = await AiProviderService.CallExactModelAsync(
                systemPrompt,
                userPrompt,
                0.05,
                0,
                txt => ParseJsonArray<SolutionJudgeResultDto>(txt).Any(),
                jobId
            );
            var result = ParseJsonArray<SolutionJudgeResultDto>(raw) ?? new List<SolutionJudgeResultDto>();

            var resultByTask = result
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.TaskId))
                .GroupBy(x => x.TaskId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var kvp in byTask)
            {
                if (kvp.Value.Count < MIN_SOLVER_AGREEMENT) continue;
                if (resultByTask.ContainsKey(kvp.Key)) continue;

                var answerGroups = kvp.Value
                    .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Answer))
                    .GroupBy(x => NormalizeForComparison(x.Answer), StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .ToList();

                if (answerGroups.Count > 0 && answerGroups[0].Count() >= MIN_SOLVER_AGREEMENT)
                {
                    var source = answerGroups[0].First();
                    result.Add(new SolutionJudgeResultDto
                    {
                        TaskId = kvp.Key,
                        Question = tasks.First(x => x.TaskId == kvp.Key).Question,
                        Solution = source.Solution,
                        Answer = source.Answer,
                        Accepted = true,
                        Reason = "Резервный consensus: минимум два независимых solver-а дали одинаковый ответ."
                    });
                }
                else
                {
                    result.Add(new SolutionJudgeResultDto
                    {
                        TaskId = kvp.Key,
                        Question = tasks.First(x => x.TaskId == kvp.Key).Question,
                        Accepted = false,
                        Reason = "Нет согласия минимум двух независимых solver-агентов."
                    });
                }
            }

            return result;
        }

        private async Task<List<VerificationResultDto>> RunVerifierAgentAsync(
            List<SolutionJudgeResultDto> judgedTasks,
            int verifierId,
            string jobId = null)
        {
            if (judgedTasks == null || !judgedTasks.Any()) return new List<VerificationResultDto>();

            string systemPrompt =
@"Ты — независимый эксперт контрольной комиссии ЦТ/ЦЭ по математике.
Ты не исправляешь задачу молча.
Твоя задача — решить, корректна ли она в текущем виде.

Проверь:
- корректность условия;
- соответствие решения условию;
- арифметику и алгебру;
- ОДЗ и посторонние корни;
- соответствие финального ответа решению;
- однозначность формулировки.";

            string userPrompt = $@"Ты проверяющий №{verifierId}.
Проверь следующие задачи:
{JsonConvert.SerializeObject(judgedTasks)}

Для каждой задачи верни:
{{
  ""taskId"": ""ID"",
  ""isValid"": true,
  ""issues"": [],
  ""verifierId"": ""V{verifierId}""
}}

Важно:
1. isValid=false при любой существенной математической ошибке, неоднозначности или неверном ответе.
2. Не исправляй задачу вместо проверки.
3. Если всё корректно, issues должен быть пустым массивом.
4. Верни СТРОГО JSON-массив объектов.";

            int verifierModelIdx = GetVerifierModelIndex(verifierId);
            string raw = await AiProviderService.CallModelAsync(systemPrompt, userPrompt, 0.02 + verifierId * 0.02, verifierModelIdx, null, jobId);
            var result = ParseJsonArray<VerificationResultDto>(raw) ?? new List<VerificationResultDto>();

            var clean = new List<VerificationResultDto>();
            var validTaskIds = new HashSet<string>(judgedTasks.Select(x => x.TaskId), StringComparer.OrdinalIgnoreCase);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in result)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.TaskId)) continue;
                if (!validTaskIds.Contains(item.TaskId) || used.Contains(item.TaskId)) continue;
                item.VerifierId = "V" + verifierId;
                if (item.Issues == null) item.Issues = new List<string>();
                clean.Add(item);
                used.Add(item.TaskId);
            }

            return clean;
        }

        private async Task<List<FinalJudgeResultDto>> RunFinalJudgeAgentAsync(
            List<SolutionJudgeResultDto> judgedTasks,
            List<VerificationResultDto>[] verifierResults,
            string jobId = null)
        {
            if (judgedTasks == null || !judgedTasks.Any()) return new List<FinalJudgeResultDto>();

            var byTask = judgedTasks.ToDictionary(x => x.TaskId, x => new List<VerificationResultDto>());
            foreach (var batch in verifierResults ?? new List<VerificationResultDto>[0])
            {
                foreach (var item in batch ?? new List<VerificationResultDto>())
                {
                    if (item != null && byTask.ContainsKey(item.TaskId))
                        byTask[item.TaskId].Add(item);
                }
            }

            var input = byTask.Select(kvp => new
            {
                taskId = kvp.Key,
                verifierVotes = kvp.Value.Select(v => new
                {
                    verifierId = v.VerifierId,
                    isValid = v.IsValid,
                    issues = v.Issues ?? new List<string>()
                }).ToList()
            }).ToList();

            string systemPrompt =
@"Ты — финальный арбитр и контролёр качества задач ЦТ/ЦЭ.
Проанализируй голоса верификаторов для спорных задач.
Верни json-массив с полями taskId, isApproved (bool) и reason (подробная причина решения арбитра).";

            string userPrompt = $@"Ниже результаты проверки спорных задач верификаторами:
{JsonConvert.SerializeObject(input)}

Для каждой задачи верни:
{{
  ""taskId"": ""ID"",
  ""isApproved"": true/false,
  ""reason"": ""подробное обоснование решения арбитра""
}}

Минимум положительных голосов: {MIN_VERIFIER_AGREEMENT}.
Верни СТРОГО JSON-массив объектов.";

            string raw = await AiProviderService.CallExactModelAsync(
                systemPrompt,
                userPrompt,
                0.0,
                Math.Min(3, AiProviderService.Models.Length - 1),
                txt => ParseJsonArray<FinalJudgeResultDto>(txt).Any(),
                jobId
            );

            var result = ParseJsonArray<FinalJudgeResultDto>(raw);
            return result ?? new List<FinalJudgeResultDto>();
        }

        [HttpPost]
        [Route("classify")]
        public async Task<IHttpActionResult> ClassifyTasks([FromBody] ClassifyRequest request)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                if (request == null || request.Tasks == null || request.Topics == null || !request.Topics.Any())
                    return BadRequest("Пустые данные");

                string prompt =
                    "Сопоставь каждую математическую задачу ровно с одной темой из переданного списка. " +
                    "Не придумывай новые названия тем. Если есть несколько близких тем, выбирай наиболее специфичную.\n\n" +
                    "ДОСТУПНЫЕ ТЕМЫ:\n" + string.Join("\n", request.Topics.Select(x => "- " + x)) +
                    "\n\nЗАДАЧИ:\n";

                foreach (var t in request.Tasks)
                    prompt += $"ID: {t.Id} | Текст: {t.Text}\n";

                prompt += "\nВерни СТРОГО JSON-массив: [{\"id\": \"ID\", \"topic\": \"точное название темы из списка\"}]";

                string raw = await AiProviderService.CallModelAsync(
                    "Ты эксперт-классификатор школьной математики.",
                    prompt,
                    0.0,
                    0
                );

                var classified = ParseJsonArray<Dictionary<string, string>>(raw);
                var allowed = new HashSet<string>(request.Topics, StringComparer.OrdinalIgnoreCase);

                var clean = new List<Dictionary<string, string>>();
                foreach (var item in classified)
                {
                    if (item == null) continue;
                    item.TryGetValue("id", out string id);
                    item.TryGetValue("topic", out string topic);
                    if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(topic)) continue;

                    string matched = request.Topics.FirstOrDefault(t => string.Equals(t, topic, StringComparison.OrdinalIgnoreCase));
                    if (matched == null && allowed.Count > 0)
                    {
                        var resolved = TopicCatalogService.ResolveTopic(topic);
                        if (resolved != null && allowed.Contains(resolved.Name))
                        {
                            matched = resolved.Name;
                        }
                        else
                        {
                            matched = request.Topics.FirstOrDefault(t => t.IndexOf(topic, StringComparison.OrdinalIgnoreCase) >= 0 || topic.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
                        }
                    }

                    if (matched != null)
                    {
                        clean.Add(new Dictionary<string, string>
                        {
                            ["id"] = id,
                            ["topic"] = matched
                        });
                    }
                }

                return Ok(clean);
            }
            catch (Exception ex)
            {
                return BadRequest("Ошибка C#: " + ex.Message);
            }
        }

        private List<T> ParseJsonArray<T>(string raw)
        {
            return RobustJsonParser.ParseArray<T>(raw);
        }

        private static List<TaskCandidateDto> MergeUniqueCandidates(
            List<TaskCandidateDto> existing,
            List<TaskCandidateDto> incoming)
        {
            var result = existing ?? new List<TaskCandidateDto>();

            // Deduplicate exact conditions only. Structural fingerprints erase numeric
            // values and collapse distinct valid equations into a single candidate.
            var seen = new HashSet<string>(
                result.Select(x => NormalizeForComparison(x?.Question)),
                StringComparer.OrdinalIgnoreCase
            );

            foreach (var candidate in incoming ?? new List<TaskCandidateDto>())
            {
                if (candidate == null || !IsPlausibleTask(candidate.Question)) continue;
                string key = NormalizeForComparison(candidate.Question);
                if (seen.Add(key))
                {
                    if (string.IsNullOrWhiteSpace(candidate.TaskId))
                        candidate.TaskId = CreateTaskId("task");
                    result.Add(candidate);
                }
            }

            return result;
        }

        private static bool IsPlausibleTask(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string value = NormalizeModelText(text);
            if (value.Length < 20) return false;

            string lower = value.ToLowerInvariant();
            string[] bad =
            {
                "текст условия задачи",
                "пример задачи",
                "здесь будет",
                "генерация задачи"
            };

            if (bad.Any(lower.Contains)) return false;
            return true;
        }

        private static bool IsRussianTask(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            string textWithoutMath = Regex.Replace(text, @"\$[^$]*\$", " ");

            textWithoutMath = Regex.Replace(textWithoutMath, @"\b[A-Za-z](?:_[0-9A-Za-z]+|[0-9]+)?\b", " ");
            textWithoutMath = Regex.Replace(textWithoutMath, @"\b[A-Z]{2,6}\b", " ");

            int cyrillicCount = Regex.Matches(textWithoutMath, @"[а-яА-ЯёЁ]").Count;
            int latinCount = Regex.Matches(textWithoutMath, @"[a-zA-Z]").Count;

            return cyrillicCount >= 8 && cyrillicCount > latinCount * 2;
        }

        private static string CleanFallbackTaskLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return "";

            string value = line.Trim();
            value = Regex.Replace(value, @"^[-*]\s*", "");
            value = Regex.Replace(value, @"^\d+[\.)]\s*", "");
            value = value.Trim();

            if (value.StartsWith("\"") && value.EndsWith("\""))
                value = value.Substring(1, value.Length - 2);

            value = value.Trim().TrimEnd(',');
            return NormalizeModelText(value);
        }

        private static string NormalizeModelText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            return text
                .Trim()
                .Replace("```", "")
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ");
        }

        private static string NormalizeForComparison(string text)
        {
            return Regex.Replace(
                NormalizeModelText(text).ToLowerInvariant(),
                @"\s+",
                " "
            ).Trim();
        }

        private static string BuildStructuralFingerprint(string text)
        {
            return ExactLinearEquationFallbackGenerator.GetStructuralFingerprint(text);
        }

        private static string NormalizeAnswerForComparison(string answer)
        {
            if (string.IsNullOrWhiteSpace(answer)) return "";
            string s = answer.Trim();
            s = Regex.Replace(s, @"^(?:ответ|answer)\s*[:\-–—]?\s*", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"^[a-zA-Zа-яА-ЯёЁ](?:_\d+)?\s*=\s*", "");
            s = s.Replace("$", "").Replace(" ", "").Replace(";", ",").Trim();
            return s.ToLowerInvariant();
        }

        private static string CreateTaskId(string prefix)
        {
            return prefix + "-" + Guid.NewGuid().ToString("N");
        }

        private static int ParseInt(object value)
        {
            if (value == null) return -1;
            if (value is int i) return i;
            if (value is long l) return (int)l;
            if (value is double d) return (int)d;
            return int.TryParse(value.ToString(), out int parsed) ? parsed : -1;
        }

        private static List<TopicMeta> ExtractExplicitTopics(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return new List<TopicMeta>();

            var match = Regex.Match(
                prompt,
                @"(?:темы|тема)\s*:\s*([^.!?\n\r]+)",
                RegexOptions.IgnoreCase
            );

            if (!match.Success) return new List<TopicMeta>();

            string body = match.Groups[1].Value.Trim();
            body = Regex.Replace(body, @"^\s*[-–—]\s*", "");

            var parts = body
                .Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().Trim('.', ';', ':'))
                .Where(x => x.Length >= 3)
                .ToList();

            if (parts.Count > 1)
            {
                string last = parts[parts.Count - 1];
                var lastParts = Regex.Split(last, @"\s+и\s+", RegexOptions.IgnoreCase)
                    .Select(x => x.Trim())
                    .Where(x => x.Length >= 3)
                    .ToList();

                if (lastParts.Count > 1)
                {
                    parts.RemoveAt(parts.Count - 1);
                    parts.AddRange(lastParts);
                }
            }

            var result = new List<TopicMeta>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var part in parts)
            {
                var meta = TopicCatalogService.ResolveTopic(part);
                if (meta != null)
                {
                    if (seen.Add(meta.Id))
                        result.Add(meta);
                }
                else
                {
                    string fallbackId = "custom-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                    if (seen.Add(part))
                    {
                        result.Add(new TopicMeta
                        {
                            Id = fallbackId,
                            Name = part,
                            Grade = 9,
                            Subject = "algebra"
                        });
                    }
                }
            }

            return result.Take(12).ToList();
        }

        private int ExtractTaskCount(string prompt)
        {
            var match = Regex.Match(
                prompt,
                @"(\d+)\s*(?:задач|задан|пример|упражнен)",
                RegexOptions.IgnoreCase
            );

            return (match.Success && int.TryParse(match.Groups[1].Value, out int c))
                ? Math.Min(Math.Max(c, 1), 32)
                : 12;
        }
    }
}