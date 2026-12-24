using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public class TopicMeta
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("grade")] public int Grade { get; set; }
        [JsonProperty("subject")] public string Subject { get; set; }
        [JsonProperty("name")] public string Name { get; set; }
        [JsonProperty("synonyms")] public List<string> Synonyms { get; set; } = new List<string>();
        [JsonProperty("prerequisites")] public List<string> Prerequisites { get; set; } = new List<string>();
    }

    public static class TopicCatalogService
    {
        private static List<TopicMeta> _catalog;
        private static readonly object _lock = new object();

        public static void EnsureLoaded()
        {
            if (_catalog != null) return;
            lock (_lock)
            {
                if (_catalog != null) return;
                string filePath = HostingEnvironment.MapPath("~/App_Data/topics.json");
                if (File.Exists(filePath))
                {
                    try
                    {
                        string json = File.ReadAllText(filePath, Encoding.UTF8);
                        var rawCatalog = JsonConvert.DeserializeObject<List<TopicMeta>>(json) ?? new List<TopicMeta>();

                        var registeredSynonyms = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var topic in rawCatalog)
                        {
                            if (topic.Synonyms == null) continue;
                            for (int i = topic.Synonyms.Count - 1; i >= 0; i--)
                            {
                                string syn = topic.Synonyms[i]?.Trim();
                                if (string.IsNullOrWhiteSpace(syn)) continue;

                                if (registeredSynonyms.TryGetValue(syn, out string existingTopicId))
                                {
                                    System.Diagnostics.Debug.WriteLine($"[TopicCatalog] Коллизия синонима: '{syn}' уже привязан к {existingTopicId}. Удален из {topic.Id}.");
                                    topic.Synonyms.RemoveAt(i);
                                }
                                else
                                {
                                    registeredSynonyms[syn] = topic.Id;
                                }
                            }
                        }

                        _catalog = rawCatalog;
                    }
                    catch
                    {
                        _catalog = new List<TopicMeta>();
                    }
                }
                else
                {
                    _catalog = new List<TopicMeta>();
                }
            }
        }

        public static TopicMeta ResolveTopic(string query, bool allowFuzzy = false)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query.Trim().ToLowerInvariant();

            // 1. Строгое совпадение по Id или Name
            var exact = _catalog.FirstOrDefault(t =>
                t.Id.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                t.Name.Equals(q, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;

            // 2. Поиск по зарегистрированным синонимам
            var bySynonym = _catalog.FirstOrDefault(t =>
                t.Synonyms != null && t.Synonyms.Any(s => s.Equals(q, StringComparison.OrdinalIgnoreCase)));
            if (bySynonym != null) return bySynonym;

            // 3. Нечеткое совпадение разрешено только при явном флаге
            if (!allowFuzzy) return null;

            return _catalog
                .Where(t => t.Name.ToLowerInvariant().Contains(q) || q.Contains(t.Name.ToLowerInvariant()))
                .OrderByDescending(t => CalculateMatchScore(t.Name.ToLowerInvariant(), q))
                .FirstOrDefault();
        }

        private static int CalculateMatchScore(string name, string q)
        {
            if (name == q) return 1000;
            int score = 0;
            if (q.Contains(name)) score += name.Length * 2;
            if (name.Contains(q)) score += q.Length;
            return score;
        }

        public static List<TopicMeta> GetTopicsForGrade(int grade)
        {
            EnsureLoaded();
            return _catalog.Where(t => t.Grade <= grade).ToList();
        }

        public static List<TopicMeta> GetAll()
        {
            EnsureLoaded();
            return _catalog ?? new List<TopicMeta>();
        }

        public static List<string> GetPrerequisites(string topicId)
        {
            EnsureLoaded();
            var meta = ResolveTopic(topicId);
            return meta?.Prerequisites ?? new List<string>();
        }

        // Транзитивное замыкание: собирает всю цепочку фундаментальных пререквизитов вглубь до 5 класса
        public static List<TopicMeta> GetPrerequisiteChainRecursive(string topicId)
        {
            EnsureLoaded();
            var result = new List<TopicMeta>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Traverse(string currentId)
            {
                if (string.IsNullOrWhiteSpace(currentId) || visited.Contains(currentId)) return;
                visited.Add(currentId);

                var meta = ResolveTopic(currentId);
                if (meta == null) return;

                if (meta.Prerequisites != null)
                {
                    foreach (var parentId in meta.Prerequisites)
                    {
                        var parentMeta = ResolveTopic(parentId);
                        if (parentMeta != null && !visited.Contains(parentMeta.Id))
                        {
                            result.Add(parentMeta);
                            Traverse(parentMeta.Id);
                        }
                    }
                }
            }

            Traverse(topicId);
            // Сортируем: в начале самый младший фундамент (5 класс -> 6 класс -> ...)
            return result.OrderBy(t => t.Grade).ToList();
        }
    }
}