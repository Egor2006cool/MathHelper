using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using Newtonsoft.Json;
using TutorAiSystem.Controllers;

namespace TutorAiSystem.Services
{
    public class TopicDeficitScore
    {
        public string TopicId { get; set; }
        public string TopicName { get; set; }
        public double Mastery { get; set; }
        public double Confidence { get; set; }
        public double DeficitScore { get; set; }
        public string SuggestedDifficulty { get; set; }
        public int TotalSolved { get; set; }
    }

    public static class AdaptivePlanningService
    {
        // 1. Расчет матрицы дефицита строго через единый AssessmentService с учетом динамической сложности
        public static List<TopicDeficitScore> CalculateDeficitMatrix(StudentProfileDto student)
        {
            TopicCatalogService.EnsureLoaded();
            var report = AssessmentService.EvaluateStudent(student);
            var results = new List<TopicDeficitScore>();

            foreach (var topicStat in report.Topics)
            {
                double mastery = topicStat.BayesianPercentage / 100.0;
                double confidence = topicStat.ConfidenceLevel / 100.0;
                int total = topicStat.TotalTasks;

                TopicMetricDto metric = null;
                if (student.Metrics != null)
                {
                    student.Metrics.TryGetValue(topicStat.TopicId, out metric);
                    if (metric == null) student.Metrics.TryGetValue(topicStat.TopicName, out metric);
                }

                int recentErrors = 0;
                int recentTotal = 0;
                if (metric != null && metric.Tasks != null)
                {
                    var recentTasks = metric.Tasks
                        .OrderByDescending(t => t.Date)
                        .Take(5)
                        .ToList();

                    recentTotal = recentTasks.Count;
                    // Ошибкой считаем отказ от задачи или решение с 3-й и более попытки
                    recentErrors = recentTasks.Count(t => t.GaveUp || (t.Attempt.HasValue && t.Attempt.Value >= 3));
                }

                double deficit;
                string difficulty;

                // Учитываем класс темы: ликвидация пробелов младших классов приоритетнее
                var meta = TopicCatalogService.ResolveTopic(topicStat.TopicId);
                int topicGrade = meta?.Grade ?? student.Grade;
                double foundationWeight = Math.Max(0.0, (student.Grade - topicGrade) * 0.05);

                if (total == 0)
                {
                    // Новая тема: умеренный дефицит первого знакомства (0.60 + вес класса),
                    // чтобы не вытеснять реально горящие пробелы ученика
                    deficit = 0.60 + foundationWeight;
                    difficulty = "Базовый";
                }
                else
                {
                    double recentErrorFactor = recentTotal > 0 ? (double)recentErrors / recentTotal : 0.0;

                    // Формула дефицита:
                    // 45% — нехватка мастерства (1.0 - mastery),
                    // 30% — недавние ошибки ученика (серия сбоев),
                    // 25% — нехватка уверенности выборки (мало решено задач),
                    // + приоритет долгов прошлых классов
                    deficit = ((1.0 - mastery) * 0.45)
                            + (recentErrorFactor * 0.30)
                            + ((1.0 - confidence) * 0.25)
                            + foundationWeight;

                    // ДИНАМИЧЕСКИЙ ОТКАТ СЛОЖНОСТИ ПРИ СЕРИИ ОШИБОК:
                    if (recentErrors >= 2)
                    {
                        // Если ученик спотыкается на последних номерах, снижаем планку для закрепления
                        difficulty = mastery < 0.70 ? "Базовый" : "Средний";
                    }
                    else
                    {
                        if (mastery < 0.50) difficulty = "Базовый";
                        else if (mastery < 0.78) difficulty = "Средний";
                        else difficulty = "Сложный";
                    }
                }

                // Анализ пререквизитов: если тема сложная и не дается, проверяем ее фундамент
                double prerequisitePenalty = 0.0;
                var prereqIds = TopicCatalogService.GetPrerequisites(topicStat.TopicId);
                if (prereqIds.Any() && mastery < 0.65)
                {
                    // Если база слабая — слегка понижаем приоритет тяжелой темы в пользу базы
                    prerequisitePenalty = 0.10;
                }

                // Если же сама эта тема является пререквизитом для тем, где ученик спотыкается,
                // повышаем ее важность для закрытия фундаментального пробела
                bool isRootCause = report.Topics.Any(other =>
                    other.BayesianPercentage < 60 &&
                    TopicCatalogService.GetPrerequisites(other.TopicId).Contains(topicStat.TopicId, StringComparer.OrdinalIgnoreCase));

                double rootCauseBonus = isRootCause ? 0.20 : 0.0;

                double finalDeficit = Math.Max(0.05, Math.Min(1.0, deficit - prerequisitePenalty + rootCauseBonus));

                results.Add(new TopicDeficitScore
                {
                    TopicId = topicStat.TopicId,
                    TopicName = topicStat.TopicName,
                    Mastery = Math.Round(mastery, 2),
                    Confidence = Math.Round(confidence, 2),
                    DeficitScore = Math.Round(finalDeficit, 3),
                    SuggestedDifficulty = difficulty,
                    TotalSolved = total
                });
            }

            return results.OrderByDescending(r => r.DeficitScore).ToList();
        }

        // 2. Сбор истории задач ученика для защиты от повторов
        public static HashSet<string> GetStudentTaskHistory(int studentId)
        {
            var history = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var student = LoadStudent(studentId);

            if (student != null)
            {
                if (student.Metrics != null)
                {
                    foreach (var m in student.Metrics.Values)
                    {
                        if (m != null && m.Tasks != null)
                        {
                            foreach (var t in m.Tasks)
                            {
                                if (!string.IsNullOrWhiteSpace(t.Text))
                                    history.Add(CleanTextForCompare(t.Text));
                            }
                        }
                    }
                }

                // Исключаем задачи, которые уже назначены в активное домашнее задание
                if (student.ActiveHomework != null)
                {
                    foreach (var hw in student.ActiveHomework)
                    {
                        if (!string.IsNullOrWhiteSpace(hw.Question))
                            history.Add(CleanTextForCompare(hw.Question));
                    }
                }
            }

            return history;
        }

        public static StudentProfileDto LoadStudent(int studentId)
        {
            try
            {
                return DatabaseService.GetStudentById(studentId);
            }
            catch
            {
                return null;
            }
        }

        private static string CleanTextForCompare(string text)
        {
            return Regex.Replace((text ?? "").ToLowerInvariant(), @"\s+", " ").Trim();
        }

        // 3. Формирование сбалансированного сценария урока (3-фазная траектория)
        public static List<SubTaskBatchPlan> BuildStructuredLessonPlan(StudentProfileDto student, int totalTasks)
        {
            var deficitMatrix = CalculateDeficitMatrix(student);
            var report = AssessmentService.EvaluateStudent(student);
            var plans = new List<SubTaskBatchPlan>();

            if (totalTasks < 3) totalTasks = 3;

            // Распределение квот:
            // Фаза 1 (Разминка): 2-3 задачи
            // Фаза 3 (Challenge): 1-2 задачи
            // Фаза 2 (Основная тема): оставшиеся задачи
            int warmupCount = Math.Max(1, (int)Math.Round(totalTasks * 0.25));
            int challengeCount = Math.Max(1, (int)Math.Round(totalTasks * 0.15));
            int coreCount = Math.Max(1, totalTasks - warmupCount - challengeCount);

            int batchId = 1;

            // ФАЗА 1: РАЗМИНКА (Приоритет: 1. Остывшие темы интервального повторения -> 2. Фундаментальный пререквизит -> 3. Базовый дефицит)
            TopicDeficitScore warmupTopic = null;

            // 1. Проверяем, есть ли темы, требующие интервального закрепления
            var staleTopicStat = report.Topics.FirstOrDefault(t => t.NeedsReview);
            if (staleTopicStat != null)
            {
                warmupTopic = deficitMatrix.FirstOrDefault(d => d.TopicId.Equals(staleTopicStat.TopicId, StringComparison.OrdinalIgnoreCase));
            }

            // 2. Если остывших тем нет — проверяем фундаментальные пререквизиты
            if (warmupTopic == null && report.FoundationalGaps != null && report.FoundationalGaps.Any())
            {
                var rootGap = report.FoundationalGaps.First();
                warmupTopic = deficitMatrix.FirstOrDefault(d => d.TopicId.Equals(rootGap.RootTopicId, StringComparison.OrdinalIgnoreCase));
            }

            // 3. Фоллбэк: берем тему с наименьшим количеством решенных задач для плавного входа
            if (warmupTopic == null)
            {
                warmupTopic = deficitMatrix.OrderBy(d => d.TotalSolved).FirstOrDefault() ?? deficitMatrix.FirstOrDefault();
            }

            if (warmupTopic != null)
            {
                plans.Add(new SubTaskBatchPlan
                {
                    BatchId = batchId++,
                    SubTopic = warmupTopic.TopicName,
                    TopicId = warmupTopic.TopicId,
                    Difficulty = "Базовый", // Разминка всегда базовой сложности
                    Count = warmupCount,
                    StudentGrade = student.Grade,
                    TemplateExamples = TaskBankService.GetExamplesByTopicId(warmupTopic.TopicId, "Базовый")
                });
            }

            // ФАЗА 2: ОСНОВНОЙ БЛОК (Текущий дефицит)
            var coreTopic = deficitMatrix.FirstOrDefault(d => d.TopicId != warmupTopic?.TopicId)
                            ?? deficitMatrix.FirstOrDefault();

            if (coreTopic != null)
            {
                plans.Add(new SubTaskBatchPlan
                {
                    BatchId = batchId++,
                    SubTopic = coreTopic.TopicName,
                    TopicId = coreTopic.TopicId,
                    Difficulty = coreTopic.SuggestedDifficulty,
                    Count = coreCount,
                    StudentGrade = student.Grade,
                    TemplateExamples = TaskBankService.GetExamplesByTopicId(coreTopic.TopicId, coreTopic.SuggestedDifficulty)
                });
            }

            // ФАЗА 3: CHALLENGE (Задача на максимум)
            // Ищем тему, где у ученика уже есть уверенное мастерство (> 70%), либо углубляем основную
            var challengeTopic = deficitMatrix
                .Where(d => d.Mastery >= 0.65 && d.TopicId != warmupTopic?.TopicId)
                .OrderByDescending(d => d.Mastery)
                .FirstOrDefault() ?? coreTopic;

            if (challengeTopic != null && challengeCount > 0)
            {
                plans.Add(new SubTaskBatchPlan
                {
                    BatchId = batchId++,
                    SubTopic = challengeTopic.TopicName,
                    TopicId = challengeTopic.TopicId,
                    Difficulty = "Сложный",
                    Count = challengeCount,
                    StudentGrade = student.Grade,
                    TemplateExamples = TaskBankService.GetExamplesByTopicId(challengeTopic.TopicId, "Сложный")
                });
            }

            // Корректировка суммы квот под requested count
            int diff = totalTasks - plans.Sum(p => p.Count);
            if (diff != 0 && plans.Count >= 2)
            {
                plans[1].Count += diff; // Балансируем за счет основного блока
            }

            return plans.Where(p => p.Count > 0).ToList();
        }

        // Расчет квот сложности (Easy, Medium, Hard) с гарантией Easy + Medium + Hard == totalCount
        public static (int Easy, int Medium, int Hard) CalculateDifficultyQuotas(double mastery, int totalCount)
        {
            if (totalCount <= 0) return (0, 0, 0);

            // Обработка граничных случаев при N = 1 и N = 2 без превышения суммы
            if (totalCount == 1)
            {
                if (mastery < 0.50) return (1, 0, 0);
                if (mastery < 0.78) return (0, 1, 0);
                return (0, 0, 1);
            }

            if (totalCount == 2)
            {
                if (mastery < 0.50) return (1, 1, 0);
                if (mastery < 0.78) return (0, 2, 0);
                return (0, 1, 1);
            }

            // При N >= 3 распределяем по процентам
            int easy, med, hard;
            if (mastery < 0.50)
            {
                easy = Math.Max(1, (int)Math.Round(totalCount * 0.60));
                hard = 0;
                med = totalCount - easy;
            }
            else if (mastery < 0.78)
            {
                easy = Math.Max(1, (int)Math.Round(totalCount * 0.25));
                hard = Math.Max(1, (int)Math.Round(totalCount * 0.20));
                med = totalCount - easy - hard;
                if (med < 0) { med = 0; easy = totalCount - hard; }
            }
            else
            {
                easy = Math.Max(1, (int)Math.Round(totalCount * 0.15));
                hard = Math.Max(1, (int)Math.Round(totalCount * 0.45));
                med = totalCount - easy - hard;
                if (med < 0) { med = 0; hard = totalCount - easy; }
            }

            return (easy, med, hard);
        }
    }
}