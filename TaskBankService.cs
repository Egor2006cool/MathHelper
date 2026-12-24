using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public class TopicDifficultyCriteria
    {
        [JsonProperty("easy")] public string Easy { get; set; }
        [JsonProperty("medium")] public string Medium { get; set; }
        [JsonProperty("hard")] public string Hard { get; set; }

        public string GetByLevel(string level)
        {
            if (string.IsNullOrWhiteSpace(level)) return null;
            string l = level.Trim().ToLowerInvariant();
            if (l.Contains("базов") || l == "easy" || l == "1") return Easy;
            if (l.Contains("средн") || l == "medium" || l == "2") return Medium;
            if (l.Contains("сложн") || l.Contains("повыш") || l == "hard" || l == "3") return Hard;
            return null;
        }
    }

    public class TopicDifficultyExamples
    {
        [JsonProperty("easy")] public List<string> Easy { get; set; } = new List<string>();
        [JsonProperty("medium")] public List<string> Medium { get; set; } = new List<string>();
        [JsonProperty("hard")] public List<string> Hard { get; set; } = new List<string>();

        public List<string> GetAll()
        {
            var res = new List<string>();
            if (Easy != null) res.AddRange(Easy);
            if (Medium != null) res.AddRange(Medium);
            if (Hard != null) res.AddRange(Hard);
            return res;
        }
    }

    public class TopicTemplateItem
    {
        [JsonProperty("topicId")] public string TopicId { get; set; }
        [JsonProperty("grade")] public int Grade { get; set; }
        [JsonProperty("subject")] public string Subject { get; set; }
        [JsonProperty("topic")] public string Topic { get; set; }
        [JsonProperty("difficultyCriteria")] public TopicDifficultyCriteria DifficultyCriteria { get; set; }
        [JsonProperty("examples")] public List<string> Examples { get; set; } = new List<string>();
        [JsonProperty("difficultyExamples")] public TopicDifficultyExamples DifficultyExamples { get; set; }
    }

    public static class TaskBankService
    {
        private static List<TopicTemplateItem> _bankCache;
        private static readonly object _lock = new object();

        private static void EnsureLoaded()
        {
            if (_bankCache != null) return;

            lock (_lock)
            {
                if (_bankCache != null) return;

                string filePath = HostingEnvironment.MapPath("~/App_Data/task_bank.json");
                if (File.Exists(filePath))
                {
                    try
                    {
                        string json = File.ReadAllText(filePath, Encoding.UTF8);
                        _bankCache = JsonConvert.DeserializeObject<List<TopicTemplateItem>>(json) ?? new List<TopicTemplateItem>();

                        // Автоматически связываем записи без TopicId с реестром topics.json
                        TopicCatalogService.EnsureLoaded();
                        foreach (var item in _bankCache)
                        {
                            if (!string.IsNullOrWhiteSpace(item.TopicId))
                            {
                                // Нормализуем существующий ID к каталогу topics.json.
                                item.TopicId = NormalizeTopicId(item.TopicId);
                            }
                            else if (!string.IsNullOrWhiteSpace(item.Topic))
                            {
                                // Если ID отсутствует, пытаемся найти тему по названию.
                                var resolved = TopicCatalogService.ResolveTopic(item.Topic);

                                if (resolved != null)
                                {
                                    item.TopicId = resolved.Id;
                                }
                            }
                        }
                    }
                    catch
                    {
                        _bankCache = new List<TopicTemplateItem>();
                    }
                }
                else
                {
                    _bankCache = new List<TopicTemplateItem>();
                }
            }
        }

        public static List<string> GetTopicsForGrade(int grade)
        {
            EnsureLoaded();
            var topics = _bankCache.Where(b => b.Grade <= grade).Select(b => b.Topic).Distinct().ToList();
            return topics.Any() ? topics : _bankCache.Select(b => b.Topic).Distinct().ToList();
        }

        // Карта миграции устаревших ID тем на актуальные 98 канонических ID
        // Альтернативные ID из task_bank.json и старых версий
        // сопоставляются с существующими каноническими ID topics.json.
        // Не добавлять сюда ID, отсутствующие в topics.json.
        private static readonly Dictionary<string, string> LegacyIdMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
    // Геометрия, 8–9 классы
    { "geom-08-parallelograms", "geom-08-quadrilaterals" },
    { "geom-08-trapezoid", "geom-08-thales-midline" },
    { "geom-08-polygon-areas", "geom-08-areas" },
    { "geom-08-similarity", "geom-08-similar-triangles" },
    { "geom-08-inscribed-angles", "geom-08-circle-angles-chords" },
    { "geom-09-sine-cosine-theorems", "geom-09-sine-cosine-laws" },
    { "geom-09-areas-heron", "geom-09-triangle-area-formulas" },
    { "geom-09-vectors-and-methods", "geom-09-vectors-plane" },

    // Алгебра, 10–11 классы
    { "alg-10-trig-transformations", "alg-10-trig-formulas" },
    { "alg-10-nth-root-and-powers", "alg-10-radicals-n" },
    { "alg-10-derivative-applications", "alg-10-func-analysis-deriv" },
    { "alg-11-exponential-function", "alg-11-exponential-func" },
    { "alg-11-logarithm-properties", "alg-11-log-calc" },
    { "alg-11-logarithmic-function", "alg-11-log-func" },

    // Стереометрия
    { "geom-10-skew-lines-and-angles", "geom-10-skew-lines" },
    { "geom-10-distances-in-space", "geom-10-space-distances" },
    { "geom-11-solid-combinations", "geom-11-body-combinations" },

    // Старые ID из предыдущих версий каталога
    { "alg-10-log-eq", "alg-11-log-eq" },
    { "alg-10-log-ineq", "alg-11-log-ineq" },
    { "alg-10-log-props", "alg-11-log-calc" },
    { "alg-10-exp-func", "alg-11-exponential-func" },
    { "alg-10-exp-eq", "alg-11-exponential-eq" },
    { "geom-09-sine-cosine", "geom-09-sine-cosine-laws" },
    { "alg-08-linear-inequalities", "alg-08-inequalities" },
    { "alg-07-poly-mult", "alg-07-monomials-poly" },
    { "alg-09-word-problems", "alg-09-complex-word-problems" },
    { "geom-09-trig-right-triangle", "geom-09-trig-basic" },

    // Степени с рациональными показателями
{ "alg-11-rational-powers", "alg-10-rational-powers" },

// Координаты и векторы в пространстве
{ "geom-10-coordinates-vectors-applications", "geom-11-vectors-space" },

// Частные виды геометрических тел
{ "geom-11-prism", "geom-11-polyhedra" },
{ "geom-11-cylinder", "geom-11-revolution-bodies" },
        };

        public static string NormalizeTopicId(string rawTopicId)
        {
            if (string.IsNullOrWhiteSpace(rawTopicId))
                return rawTopicId;

            string current = rawTopicId.Trim();

            // Защита от циклических ссылок в карте миграции.
            var visited = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            while (LegacyIdMap.TryGetValue(current, out string canonical))
            {
                if (!visited.Add(current))
                {
                    throw new InvalidOperationException(
                        $"Обнаружен цикл в LegacyIdMap для TopicId '{current}'."
                    );
                }

                current = canonical.Trim();
            }

            return current;
        }

        public static string BuildTopicIntegrityReport()
        {
            EnsureLoaded();

            var lines = new List<string>();

            var catalog = TopicCatalogService.GetTopicsForGrade(11)
                ?? new List<TopicMeta>();

            catalog = catalog
                .Where(t => t != null)
                .ToList();

            // 1. Проверяем повторяющиеся ID в каталоге.
            var duplicateGroups = catalog
                .Where(t => !string.IsNullOrWhiteSpace(t.Id))
                .GroupBy(
                    t => t.Id.Trim(),
                    StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1);

            foreach (var group in duplicateGroups)
            {
                string names = string.Join(
                    " / ",
                    group.Select(t => t.Name ?? "(без названия)"));

                lines.Add(
                    $"DUPLICATE_CATALOG_ID: {group.Key}; темы: {names}");
            }

            // 2. Проверяем, что каждый целевой ID из LegacyIdMap
            // существует в каталоге.
            foreach (var mapping in LegacyIdMap)
            {
                string targetId = (mapping.Value ?? string.Empty).Trim();

                bool exists = catalog.Any(t =>
                    string.Equals(
                        (t.Id ?? string.Empty).Trim(),
                        targetId,
                        StringComparison.OrdinalIgnoreCase));

                if (!exists)
                {
                    lines.Add(
                        $"INVALID_LEGACY_TARGET: {mapping.Key} -> " +
                        $"{mapping.Value}; целевой ID отсутствует в topics.json");
                }
            }

            // 3. Проверяем записи банка.
            int bankRows = 0;
            int unresolvedRows = 0;

            foreach (var item in _bankCache
                ?? new List<TopicTemplateItem>())
            {
                if (item == null)
                    continue;

                bankRows++;

                if (string.IsNullOrWhiteSpace(item.TopicId))
                {
                    unresolvedRows++;

                    lines.Add(
                        $"BANK_TOPIC_WITHOUT_ID: " +
                        $"Topic='{item.Topic ?? "(пусто)"}'");
                    continue;
                }

                string canonicalId = NormalizeTopicId(item.TopicId);

                bool exists = catalog.Any(t =>
                    string.Equals(
                        (t.Id ?? string.Empty).Trim(),
                        canonicalId,
                        StringComparison.OrdinalIgnoreCase));

                if (!exists)
                {
                    unresolvedRows++;

                    lines.Add(
                        $"BANK_TOPIC_NOT_IN_CATALOG: " +
                        $"TopicId='{item.TopicId}', " +
                        $"NormalizedId='{canonicalId}', " +
                        $"Topic='{item.Topic ?? "(пусто)"}'");
                }
            }

            // 4. Проверяем дубли записей банка после нормализации ID.
            var normalizedBankGroups = (_bankCache ??
                    new List<TopicTemplateItem>())
                .Where(item =>
                    item != null &&
                    !string.IsNullOrWhiteSpace(item.TopicId))
                .GroupBy(
                    item => NormalizeTopicId(item.TopicId).Trim(),
                    StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .ToList();

            foreach (var group in normalizedBankGroups)
            {
                lines.Add(
                    $"DUPLICATE_BANK_TOPIC_AFTER_NORMALIZATION: " +
                    $"{group.Key}; записей: {group.Count()}");
            }

            // 5. Проверяем, каким темам каталога не соответствует
            // ни одна запись банка.
            var bankCanonicalIds = new HashSet<string>(
                (_bankCache ?? new List<TopicTemplateItem>())
                    .Where(item =>
                        item != null &&
                        !string.IsNullOrWhiteSpace(item.TopicId))
                    .Select(item =>
                        NormalizeTopicId(item.TopicId).Trim()),
                StringComparer.OrdinalIgnoreCase);

            foreach (var topic in catalog)
            {
                if (topic == null ||
                    string.IsNullOrWhiteSpace(topic.Id))
                {
                    continue;
                }

                if (!bankCanonicalIds.Contains(topic.Id.Trim()))
                {
                    lines.Add(
                        $"CATALOG_TOPIC_WITHOUT_BANK: " +
                        $"TopicId='{topic.Id}', " +
                        $"Topic='{topic.Name ?? "(без названия)"}'");
                }
            }
            var header = new List<string>
    {
        "=== TOPIC INTEGRITY AUDIT ===",
        $"Каталог: {catalog.Count} записей",
        $"Записей банка проверено: {bankRows}",
        $"Повторяющихся ID каталога: {duplicateGroups.Count()}",
        $"Проблемных записей банка: {unresolvedRows}",
        $"Всего найдено проблем: {lines.Count}"
    };

            if (lines.Count == 0)
                lines.Add("RESULT: PASS — несоответствий не обнаружено.");

            header.AddRange(lines);

            return string.Join(Environment.NewLine, header);
        }

        // Получение критериев сложности конкретной темы для промпта LLM
        public static string GetCriteria(string topicId, string difficulty)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(topicId) || !_bankCache.Any()) return null;

            string tid = NormalizeTopicId(topicId).ToLowerInvariant();
            var match = _bankCache.FirstOrDefault(t =>
    !string.IsNullOrWhiteSpace(t.TopicId) &&
    t.TopicId.Equals(tid, StringComparison.OrdinalIgnoreCase));
            return match?.DifficultyCriteria?.GetByLevel(difficulty);
        }

        // Поиск примеров по TopicId и уровню сложности
        public static List<string> GetExamplesByTopicId(string topicId, string difficulty = null)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(topicId) || !_bankCache.Any())
                return new List<string>();

            string tid = NormalizeTopicId(topicId).ToLowerInvariant();

            var match = _bankCache.FirstOrDefault(t =>
                !string.IsNullOrWhiteSpace(t.TopicId) && t.TopicId.ToLowerInvariant() == tid);

            if (match != null)
            {
                // 1. Если задан конкретный уровень сложности
                if (!string.IsNullOrWhiteSpace(difficulty) && match.DifficultyExamples != null)
                {
                    string diff = difficulty.Trim().ToLowerInvariant();
                    if ((diff.Contains("базов") || diff.Contains("easy") || diff.Contains("легк")) && match.DifficultyExamples.Easy != null && match.DifficultyExamples.Easy.Any())
                        return match.DifficultyExamples.Easy;

                    if ((diff.Contains("средн") || diff.Contains("medium")) && match.DifficultyExamples.Medium != null && match.DifficultyExamples.Medium.Any())
                        return match.DifficultyExamples.Medium;

                    if ((diff.Contains("сложн") || diff.Contains("hard")) && match.DifficultyExamples.Hard != null && match.DifficultyExamples.Hard.Any())
                        return match.DifficultyExamples.Hard;
                }

                // 2. Если сложность НЕ указана — возвращаем репрезентативную выборку со всех уровней
                if (match.DifficultyExamples != null)
                {
                    var sample = new List<string>();
                    if (match.DifficultyExamples.Easy != null && match.DifficultyExamples.Easy.Any()) sample.Add(match.DifficultyExamples.Easy.First());
                    if (match.DifficultyExamples.Medium != null && match.DifficultyExamples.Medium.Any()) sample.Add(match.DifficultyExamples.Medium.First());
                    if (match.DifficultyExamples.Hard != null && match.DifficultyExamples.Hard.Any()) sample.Add(match.DifficultyExamples.Hard.First());
                    if (sample.Any()) return sample;
                }

                // 3. Фоллбэк на плоский список примеров (если остался)
                if (match.Examples != null && match.Examples.Any())
                    return match.Examples;
            }

            // 4. Поиск по имени темы через каталог
            var meta = TopicCatalogService.ResolveTopic(topicId);
            if (meta != null)
            {
                return GetExamplesForTopic(meta.Name);
            }

            return new List<string>();
        }

        // Поиск примеров по текстовому запросу/названию
        public static List<string> GetExamplesForTopic(string topicQuery)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(topicQuery) || !_bankCache.Any())
                return new List<string>();

            string q = topicQuery.Trim().ToLowerInvariant();

            // 1. Точное совпадение по TopicId
            var byId = _bankCache.FirstOrDefault(t =>
                !string.IsNullOrWhiteSpace(t.TopicId) && t.TopicId.ToLowerInvariant() == q);
            if (byId != null && byId.Examples.Any()) return byId.Examples;

            // 2. Точное совпадение по названию темы
            var exact = _bankCache.FirstOrDefault(t => t.Topic.ToLowerInvariant() == q);
            if (exact != null && exact.Examples.Any()) return exact.Examples;

            // 3. Вхождение подстроки
            var partial = _bankCache.FirstOrDefault(t =>
                t.Topic.ToLowerInvariant().Contains(q) || q.Contains(t.Topic.ToLowerInvariant()));
            if (partial != null && partial.Examples.Any()) return partial.Examples;

            // 4. Поиск по ключевым словам
            var words = q.Split(new[] { ' ', ',', '-', '(', ')', '«', '»', '"', '.', ':' }, StringSplitOptions.RemoveEmptyEntries)
                         .Where(w => w.Length >= 4).ToList();

            foreach (var item in _bankCache)
            {
                string itemTopic = item.Topic.ToLowerInvariant();
                if (words.Any(w => itemTopic.Contains(w)) && item.Examples.Any())
                {
                    return item.Examples;
                }
            }

            return new List<string>();
        }
    }
}