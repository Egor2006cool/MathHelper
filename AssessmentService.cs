using System;
using System.Collections.Generic;
using System.Linq;
using TutorAiSystem.Controllers;

namespace TutorAiSystem.Services
{
    public class TopicMasteryStats
    {
        public string TopicId { get; set; }
        public string TopicName { get; set; }
        public int TotalTasks { get; set; }
        public double RawPercentage { get; set; }
        public double BayesianPercentage { get; set; }
        public int ConfidenceLevel { get; set; }
        public bool IsReliable { get; set; }

        // Метрики интервального повторения
        public int? DaysSinceLastPractice { get; set; }
        public double RetentionRate { get; set; } = 1.0; // 0.0 - 1.0 (100% удержание)
        public double EffectiveMastery { get; set; }     // BayesianPercentage * RetentionRate
        public bool NeedsReview { get; set; }            // Сигнал: пора освежить знания
    }

    public class FoundationalGapWarning
    {
        public string BlockedTopicName { get; set; }
        public string RootTopicId { get; set; }
        public string RootTopicName { get; set; }
        public double RootMastery { get; set; }
    }

    public class StudentReadinessReport
    {
        public int StudentId { get; set; }
        public double ActiveMastery { get; set; }
        public double CurriculumReadiness { get; set; }
        public int TotalTasksAttempted { get; set; }     // Всего попыток решения
        public int SolvedSuccessfully { get; set; }      // Решено верно (любая попытка 1-5)
        public int TotalGaveUp { get; set; }             // Сдался
        public int ActiveTopicsCount { get; set; }
        public int TotalCurriculumTopics { get; set; }
        public int DisabledTopicsCount { get; set; }
        public double CoverageRatio { get; set; }
        public List<TopicMasteryStats> Topics { get; set; } = new List<TopicMasteryStats>();
        public List<FoundationalGapWarning> FoundationalGaps { get; set; } = new List<FoundationalGapWarning>();
        public int EstimatedTestScore { get; set; }      // 0 - 100 баллов
        public int ScoreRangeMin { get; set; }           // Нижняя граница
        public int ScoreRangeMax { get; set; }           // Верхняя граница
    }

    public static class AssessmentService
    {
        private const double PRIOR_MEAN = 0.50; // Априорное среднее: 50%
        private const double PSEUDO_COUNT = 3.0; // Вес априорной базы (эквивалент 3 задач)
        private const int RELIABLE_THRESHOLD = 5;

        // 1. Байесовский расчет мастерства темы:
        // Posterior = (Score + C * M0) / (Total + C)
        public static double CalculateBayesianMastery(double score, int total)
        {
            if (total <= 0) return 0.0;
            double bayesianRatio = (score + (PSEUDO_COUNT * PRIOR_MEAN)) / (total + PSEUDO_COUNT);
            return Math.Round(Math.Min(100.0, bayesianRatio * 100.0), 1);
        }

        // 2. Расчет уровня доверия выборке (Confidence Score)
        public static int CalculateConfidence(int total)
        {
            if (total <= 0) return 0;
            // Логистическая функция насыщения выборки (5 задач ~ 65%, 10 задач ~ 88%, 15+ задач ~ 98%)
            double conf = 1.0 - Math.Exp(-0.25 * total);
            return (int)Math.Round(conf * 100);
        }

        // 3. Формирование комплексного отчета готовности ученика
        public static StudentReadinessReport EvaluateStudent(StudentProfileDto student)
        {
            TopicCatalogService.EnsureLoaded();
            var curriculumTopics = TopicCatalogService.GetAll()
                .Where(t => t.Grade <= student.Grade)
                .ToList();

            if (!curriculumTopics.Any())
                curriculumTopics = TopicCatalogService.GetAll();

            var disabled = new HashSet<string>(student.DisabledTopics ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            var report = new StudentReadinessReport
            {
                StudentId = student.Id,
                TotalCurriculumTopics = curriculumTopics.Count,
                DisabledTopicsCount = disabled.Count
            };

            var topicStatsList = new List<TopicMasteryStats>();
            int solvedTopicsCount = 0;
            int totalAttempted = 0;
            int solvedSuccess = 0;
            int totalGaveUp = 0;
            double bayesianSum = 0;

            foreach (var meta in curriculumTopics)
            {
                if (disabled.Contains(meta.Name) || disabled.Contains(meta.Id))
                    continue;

                TopicMetricDto metric = null;
                if (student.Metrics != null)
                {
                    student.Metrics.TryGetValue(meta.Id, out metric);
                    if (metric == null) student.Metrics.TryGetValue(meta.Name, out metric);
                }

                int total = metric?.Total ?? 0;
                double score = metric?.Score ?? 0.0;

                if (metric?.Tasks != null)
                {
                    totalAttempted += metric.Tasks.Count;
                    solvedSuccess += metric.Tasks.Count(t => !t.GaveUp && t.Attempt.HasValue);
                    totalGaveUp += metric.Tasks.Count(t => t.GaveUp);
                }

                double rawPct = total > 0 ? Math.Min(100.0, (score / total) * 100.0) : 0.0;
                double bayesianPct = total > 0 ? CalculateBayesianMastery(score, total) : 0.0;
                int confidence = CalculateConfidence(total);

                // Расчет интервального повторения (Spaced Repetition) с безопасным парсингом дат из строк
                int? daysAgo = null;
                double retention = 1.0;
                bool needsReview = false;

                if (metric?.Tasks != null && metric.Tasks.Any())
                {
                    DateTime latestDate = DateTime.MinValue;
                    bool hasValidDate = false;

                    foreach (var t in metric.Tasks)
                    {
                        if (!string.IsNullOrWhiteSpace(t.Date) && DateTime.TryParse(t.Date, out DateTime parsedDate))
                        {
                            if (parsedDate > latestDate)
                            {
                                latestDate = parsedDate;
                                hasValidDate = true;
                            }
                        }
                    }

                    if (hasValidDate)
                    {
                        daysAgo = Math.Max(0, (int)(DateTime.UtcNow - latestDate.ToUniversalTime()).TotalDays);

                        // Стабильность памяти: каждая решенная задача увеличивает "период полураспада"
                        // 3 задачи ~ 18 дней, 8 задач ~ 35 дней, 15+ задач ~ 60+ дней
                        double stabilityDays = 12.0 + Math.Min(50.0, total * 3.2);

                        // Экспоненциальная кривая сохранения навыка
                        retention = Math.Exp(-((double)daysAgo.Value / stabilityDays));
                        retention = Math.Max(0.20, Math.Min(1.0, retention));

                        // Если тема была освоена (>= 60%), но не повторялась достаточно долго (удержание < 75%)
                        if (bayesianPct >= 60.0 && retention < 0.75 && daysAgo >= 14)
                        {
                            needsReview = true;
                        }
                    }
                }

                double effectiveMastery = Math.Round(bayesianPct * retention, 1);

                if (total > 0)
                {
                    solvedTopicsCount++;
                    // Используем эффективное мастерство (с учетом кривой забывания), а не сырой bayesianPct
                    bayesianSum += effectiveMastery;
                }

                topicStatsList.Add(new TopicMasteryStats
                {
                    TopicId = meta.Id,
                    TopicName = meta.Name,
                    TotalTasks = total,
                    RawPercentage = Math.Round(rawPct, 1),
                    BayesianPercentage = bayesianPct,
                    ConfidenceLevel = confidence,
                    IsReliable = total >= RELIABLE_THRESHOLD,
                    DaysSinceLastPractice = daysAgo,
                    RetentionRate = Math.Round(retention, 2),
                    EffectiveMastery = effectiveMastery,
                    NeedsReview = needsReview
                });
            }

            report.Topics = topicStatsList;
            report.TotalTasksAttempted = totalAttempted;
            report.SolvedSuccessfully = solvedSuccess;
            report.TotalGaveUp = totalGaveUp;
            report.ActiveTopicsCount = solvedTopicsCount;

            int activeCurriculumCount = Math.Max(1, curriculumTopics.Count - disabled.Count);

            // Непрерывный расчет охвата: тема считается полностью покрытой при решении >= 6 задач
            double weightedCoverageSum = 0.0;
            foreach (var tStat in topicStatsList)
            {
                if (tStat.TotalTasks <= 0) continue;
                if (tStat.TotalTasks < 3) weightedCoverageSum += 0.35;       // поверхностное знакомство
                else if (tStat.TotalTasks < 6) weightedCoverageSum += 0.70;  // базовое закрепление
                else weightedCoverageSum += 1.0;                             // надежное освоение
            }

            report.CoverageRatio = Math.Round(weightedCoverageSum / activeCurriculumCount, 3);

            // Активное мастерство — среднее эффективное мастерство с учетом забывания
            report.ActiveMastery = solvedTopicsCount > 0
                ? Math.Round(bayesianSum / solvedTopicsCount, 1)
                : 0.0;

            // Готовность к экзамену: эффективное мастерство, взвешенное по глубине покрытия программы
            report.CurriculumReadiness = Math.Round(report.ActiveMastery * Math.Min(1.0, report.CoverageRatio), 1);

            // Расчет прогноза ЦТ/ЦЭ
            var rikz = EstimateRikzScore(report.CurriculumReadiness, report.ActiveMastery, report.CoverageRatio);
            report.EstimatedTestScore = rikz.Score;
            report.ScoreRangeMin = rikz.Min;
            report.ScoreRangeMax = rikz.Max;

            // 4. Глубокий Root Cause Analysis: поиск исходного корня пробелов по всей цепочке зависимостей
            var warnings = new List<FoundationalGapWarning>();
            var statsMap = topicStatsList.ToDictionary(x => x.TopicId, StringComparer.OrdinalIgnoreCase);

            foreach (var topic in topicStatsList)
            {
                // Если тема начата и ученик спотыкается (< 60% мастерства)
                if (topic.TotalTasks > 0 && topic.BayesianPercentage < 60.0)
                {
                    // Собираем полное генеалогическое дерево пререквизитов
                    var chain = TopicCatalogService.GetPrerequisiteChainRecursive(topic.TopicId);

                    // Ищем самый младший и самый слабый корень проблемы
                    TopicMasteryStats deepestRoot = null;

                    foreach (var ancestor in chain)
                    {
                        if (statsMap.TryGetValue(ancestor.Id, out var rootStat))
                        {
                            if (rootStat.TotalTasks == 0 || rootStat.BayesianPercentage < 65.0)
                            {
                                deepestRoot = rootStat;
                                break; // Берем самый ранний фундамент (отсортирован по Grade)
                            }
                        }
                    }

                    if (deepestRoot != null)
                    {
                        warnings.Add(new FoundationalGapWarning
                        {
                            BlockedTopicName = topic.TopicName,
                            RootTopicId = deepestRoot.TopicId,
                            RootTopicName = deepestRoot.TopicName,
                            RootMastery = deepestRoot.BayesianPercentage
                        });
                    }
                }
            }
            report.FoundationalGaps = warnings.GroupBy(w => w.BlockedTopicName).Select(g => g.First()).ToList();

            return report;
        }

        // 5. Модель прогноза балла ЦТ / ЦЭ (нелинейная сигмоида шкалирования РИКЗ)
        public static (int Score, int Min, int Max) EstimateRikzScore(double curriculumReadiness, double activeMastery, double coverageRatio)
        {
            if (curriculumReadiness <= 0.0) return (0, 0, 0);

            // Первичный приведенный индекс (взвешенное сочетание охвата программы и точности решений)
            double index = (curriculumReadiness * 0.70) + (activeMastery * coverageRatio * 0.30);

            // Логистическая функция перевода в 100-балльную шкалу РИКЗ
            // Позволяет смоделировать крутой подъем в средних баллах и сопротивление на 85+
            double normalized = index / 100.0;
            double scoreRaw;

            if (normalized < 0.20)
            {
                // Начальный порог: 0-25 баллов
                scoreRaw = normalized * 125.0;
            }
            else if (normalized <= 0.75)
            {
                // Основной крутой диапазон: от 25 до ~78 баллов
                scoreRaw = 25.0 + ((normalized - 0.20) / 0.55) * 53.0;
            }
            else
            {
                // Часть «B» повышенной сложности: от 78 до 100 баллов
                scoreRaw = 78.0 + Math.Pow((normalized - 0.75) / 0.25, 1.25) * 22.0;
            }

            int score = (int)Math.Round(Math.Min(100.0, Math.Max(0.0, scoreRaw)));

            // Погрешность зависит от охвата программы: чем меньше тем решено, тем шире вилка прогноза
            int margin = (int)Math.Round(12.0 * (1.0 - Math.Min(1.0, coverageRatio))) + 3;
            int min = Math.Max(0, score - margin);
            int max = Math.Min(100, score + margin);

            return (score, min, max);
        }
    }
}