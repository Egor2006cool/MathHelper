using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public static class RobustJsonParser
    {
        public static List<T> ParseArray<T>(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<T>();

            string text = raw.Trim();

            // 1. Отрезаем reasoning-блоки моделей (DeepSeek / Qwen think)
            int thinkEnd = text.IndexOf("</think>", StringComparison.OrdinalIgnoreCase);
            if (thinkEnd != -1)
                text = text.Substring(thinkEnd + 8).Trim();

            // 2. Изолируем целевой массив
            var match = Regex.Match(text, @"\[[\s\S]*\]");
            string jsonTarget = match.Success ? match.Value : text;

            // Protect LaTeX commands before JSON escape processing (\\frac, \\times, \\text, etc.).
            string protectedJson = SanitizeJson(jsonTarget);

            // Попытка 1: Deserialize only after protecting LaTeX backslashes.
            try
            {
                var directResult = JsonConvert.DeserializeObject<List<T>>(protectedJson);
                if (directResult != null && directResult.Count > 0)
                    return directResult;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning($"[RobustJsonParser] Direct parse attempt failed: {ex.Message}");
            }

            // Попытка 2: Десериализация после исправления типовых огрехов LLM
            string repaired = protectedJson;
            try
            {
                var sanitizedResult = JsonConvert.DeserializeObject<List<T>>(repaired);
                if (sanitizedResult != null)
                    return sanitizedResult;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning($"[RobustJsonParser] Sanitized parse attempt failed: {ex.Message}");
            }

            // Попытка 3: Извлечение объектов {...} поштучно, если поврежден общий массив
            var individualItems = new List<T>();
            var objMatches = Regex.Matches(repaired, @"\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}");

            foreach (Match m in objMatches)
            {
                try
                {
                    var item = JsonConvert.DeserializeObject<T>(m.Value);
                    if (item != null)
                        individualItems.Add(item);
                }
                catch { }
            }

            return individualItems;
        }

        private static string SanitizeJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "";

            string s = json;

            // Снятие оберток markdown-кода ```json ... ```
            s = Regex.Replace(s, @"```(?:json)?", "", RegexOptions.IgnoreCase);

            // Удаление хвостовых запятых перед закрывающими скобками: [a, b,] -> [a, b]
            s = Regex.Replace(s, @",\s*([\]}])", "$1");

            // 1. Удваиваем слэши перед командами LaTeX, начинающимися на b, f, n, r, t (\times, \frac, \right, \text, \tan, \beta, \neq),
            // чтобы JSON-парсер не превращал их в табуляцию (\t), перевод строки (\n) или formfeed (\f)
            s = Regex.Replace(s, @"(?<!\\)\\(?=[bfnrt][a-zA-Z])", @"\\");

            // 2. Удваиваем все остальные одиночные слэши LaTeX, кроме валидных JSON-эскейпов (\", \\, \/)
            s = Regex.Replace(s, @"(?<!\\)\\(?![\\""/]|u[0-9a-fA-F]{4})", @"\\");

            // 3. Заменяем неэкранированные символы перевода строк внутри строковых литералов на \n
            s = Regex.Replace(s, @"""([^""\\]*(\\.[^""\\]*)*)""", match =>
            {
                return match.Value
                    .Replace("\r\n", "\\n")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\n")
                    .Replace("\t", "\\t");
            });

            return s.Trim();
        }

        // Парсинг с проверкой контракта: если модель вернула меньше требуемого минимума, массив бракуется
        public static List<T> ParseArrayStrict<T>(string raw, int minExpectedCount)
        {
            var list = ParseArray<T>(raw);
            if (list == null || list.Count < minExpectedCount)
            {
                return new List<T>();
            }
            return list;
        }
    }
}