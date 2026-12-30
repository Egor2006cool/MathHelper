using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace TutorAiSystem.Services
{
    public class KeyState
    {
        public string Key { get; set; }
        public DateTime CooldownUntil { get; set; } = DateTime.MinValue;
        public bool IsRevoked { get; set; } = false;
    }

    public class ModelCallResult
    {
        public string Text { get; set; }
        public HttpStatusCode? StatusCode { get; set; }
    }

    public class ApiKeyPool
    {
        private readonly List<KeyState> _keys = new List<KeyState>();
        private readonly SemaphoreSlim _semaphore;
        private readonly object _lock = new object();
        private int _roundRobinIndex = 0;

        public ApiKeyPool(IEnumerable<string> keys)
        {
            var cleanKeys = (keys ?? Enumerable.Empty<string>())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => k.Trim())
                .Distinct()
                .ToList();

            foreach (var k in cleanKeys)
            {
                _keys.Add(new KeyState { Key = k });
            }

            int concurrency = Math.Max(2, Math.Min(8, _keys.Count));
            _semaphore = new SemaphoreSlim(concurrency, concurrency);
        }

        public async Task<string> ExecuteWithLeasedKeyAsync(Func<string, Task<ModelCallResult>> action)
        {
            await _semaphore.WaitAsync();
            KeyState leasedKey = null;

            try
            {
                lock (_lock)
                {
                    var now = DateTime.UtcNow;
                    var activeKeys = _keys.Where(k => !k.IsRevoked && k.CooldownUntil <= now).ToList();

                    if (!activeKeys.Any())
                    {
                        leasedKey = _keys.Where(k => !k.IsRevoked).OrderBy(k => k.CooldownUntil).FirstOrDefault()
                                    ?? _keys.FirstOrDefault();
                    }
                    else
                    {
                        leasedKey = activeKeys[_roundRobinIndex % activeKeys.Count];
                        _roundRobinIndex++;
                    }
                }

                if (leasedKey == null)
                    throw new InvalidOperationException("Нет доступных API-ключей.");

                var callResult = await action(leasedKey.Key);

                if (callResult != null && callResult.StatusCode.HasValue)
                {
                    if (callResult.StatusCode.Value == HttpStatusCode.Unauthorized || callResult.StatusCode.Value == HttpStatusCode.Forbidden)
                    {
                        leasedKey.IsRevoked = true;
                    }
                    else if ((int)callResult.StatusCode.Value == 429)
                    {
                        leasedKey.CooldownUntil = DateTime.UtcNow.AddSeconds(4);
                    }
                }

                return callResult != null ? callResult.Text : "";
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }

    public static class AiProviderService
    {
        public static readonly string[] Models = new[]
        {
            "nvidia/nemotron-3.5-lightning:free",
            "google/gemma-4-31b-it:free",
            "z-ai/glm-5.3:free",
            "openrouter/free"
        };

        private static readonly List<string> _keysList = LoadApiKeys();
        private static readonly ApiKeyPool _keyPool = new ApiKeyPool(_keysList);
        private static readonly HttpClient _httpClient = CreateSharedHttpClient();

        private static readonly ConcurrentDictionary<string, string> _jobErrors =
            new ConcurrentDictionary<string, string>();
        private static readonly ConcurrentDictionary<string, bool> _dailyLimitJobs = new ConcurrentDictionary<string, bool>();
        private const string GlobalErrorKey = "__global__";

        public static bool HasKeys => _keysList.Any();

        public static string GetLastError(string jobId = null)
        {
            if (!string.IsNullOrWhiteSpace(jobId) && _jobErrors.TryGetValue(jobId, out var err))
                return err;
            return _jobErrors.TryGetValue(GlobalErrorKey, out var gErr) ? gErr : "";
        }

        public static bool IsDailyLimitReached(string jobId)
        {
            bool reached;
            return !string.IsNullOrWhiteSpace(jobId) && _dailyLimitJobs.TryGetValue(jobId, out reached) && reached;
        }

        private static bool IsDailyLimitResponse(string body)
        {
            string value = (body ?? "").ToLowerInvariant();
            return value.Contains("per day") || value.Contains("daily limit") ||
                   value.Contains("free-models-per-day") || value.Contains("requests per day") || value.Contains("daily quota");
        }

        private static int GetRetryDelayMilliseconds(HttpResponseMessage response)
        {
            try
            {
                if (response.Headers.RetryAfter != null)
                {
                    if (response.Headers.RetryAfter.Delta.HasValue)
                        return (int)Math.Max(1000, Math.Min(10000, response.Headers.RetryAfter.Delta.Value.TotalMilliseconds));
                    if (response.Headers.RetryAfter.Date.HasValue)
                        return (int)Math.Max(1000, Math.Min(10000, (response.Headers.RetryAfter.Date.Value - DateTimeOffset.UtcNow).TotalMilliseconds));
                }
            }
            catch { }
            return 4000;
        }

        public static void SetLastError(string error, string jobId = null)
        {
            if (!string.IsNullOrWhiteSpace(jobId))
                _jobErrors[jobId] = error;
            _jobErrors[GlobalErrorKey] = error;
        }

        private static HttpClient CreateSharedHttpClient()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                ServicePointManager.DefaultConnectionLimit = 64;
                ServicePointManager.Expect100Continue = false;
            }
            catch { }

            var handler = new HttpClientHandler();
            try
            {
                handler.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            }
            catch { }

            return new HttpClient(handler)
            {
                // Bound each provider attempt so one unavailable free model cannot pin the job at 15% for minutes.
                Timeout = TimeSpan.FromSeconds(12)
            };
        }

        public static Task<string> CallModelAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int preferredModelOffset,
            Func<string, bool> validator = null,
            string jobId = null)
        {
            return CallWithModelCascadeAsync(systemPrompt, userPrompt, temperature, preferredModelOffset, validator, jobId);
        }

        public static Task<string> CallExactModelAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int modelIndex,
            Func<string, bool> validator = null,
            string jobId = null)
        {
            return CallExactModelInternalAsync(systemPrompt, userPrompt, temperature, modelIndex, validator, jobId);
        }

        private static async Task<string> CallExactModelInternalAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int modelIndex,
            Func<string, bool> validator,
            string jobId)
        {
            if (IsDailyLimitReached(jobId)) return "";
            if (!HasKeys)
            {
                SetLastError("Переменная среды OPENROUTER_API_KEYS не настроена или пуста.", jobId);
                return "";
            }

            if (modelIndex < 0 || modelIndex >= Models.Length)
            {
                SetLastError($"Некорректный индекс модели: {modelIndex}", jobId);
                return "";
            }

            string model = Models[modelIndex];

            for (int attempt = 0; attempt < 3; attempt++)
            {
                string textResult = await _keyPool.ExecuteWithLeasedKeyAsync(async apiKey =>
                {
                    var payload = new
                    {
                        model = model,
                        messages = new[]
                        {
                            new { role = "system", content = systemPrompt },
                            new { role = "user", content = userPrompt }
                        },
                        temperature = temperature
                    };

                    using (var req = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat/completions"))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");
                        req.Headers.TryAddWithoutValidation("HTTP-Referer", "http://localhost:5000");
                        req.Headers.TryAddWithoutValidation("X-Title", "TutorAiSystem");

                        req.Content = new StringContent(
                            JsonConvert.SerializeObject(payload),
                            Encoding.UTF8,
                            "application/json"
                        );

                        try
                        {
                            using (var resp = await _httpClient.SendAsync(req))
                            {
                                string rawContent = await resp.Content.ReadAsStringAsync();

                                if (resp.IsSuccessStatusCode)
                                {
                                    dynamic data = JsonConvert.DeserializeObject(rawContent);
                                    string text = data?.choices?[0]?.message?.content;
                                    if (!string.IsNullOrWhiteSpace(text) && (validator == null || validator(text)))
                                    {
                                        return new ModelCallResult { Text = text, StatusCode = resp.StatusCode };
                                    }
                                }

                                SetLastError($"Модель {model} (HTTP {(int)resp.StatusCode}): {rawContent}", jobId);
                                MathGenerationDiagnostics.Write(jobId, "api_error", "model=" + model + "; status=" + (int)resp.StatusCode);

                                if ((int)resp.StatusCode == 429)
                                {
                                    if (IsDailyLimitResponse(rawContent))
                                    {
                                        if (!string.IsNullOrWhiteSpace(jobId)) _dailyLimitJobs[jobId] = true;
                                        SetLastError("Достигнут суточный лимит OpenRouter. Генерация остановлена без перебора моделей.", jobId);
                                        MathGenerationDiagnostics.Write(jobId, "api_limit", "HTTP 429 daily limit; model=" + model);
                                    }
                                    else
                                    {
                                        MathGenerationDiagnostics.Write(jobId, "api_limit", "HTTP 429 rate limit; model=" + model);
                                        await Task.Delay(GetRetryDelayMilliseconds(resp));
                                    }
                                }

                                return new ModelCallResult { Text = "", StatusCode = resp.StatusCode };
                            }
                        }
                        catch (Exception ex)
                        {
                            SetLastError($"Ошибка модели {model}: {ex.Message}", jobId);
                            MathGenerationDiagnostics.Write(jobId, "api_error",
                                "model=" + model + "; exception=" + ex.GetType().Name);
                            return new ModelCallResult { Text = "", StatusCode = null };
                        }
                    }
                });

                if (!string.IsNullOrWhiteSpace(textResult)) return textResult;
                if (IsDailyLimitReached(jobId)) return "";
                await Task.Delay(200 * (attempt + 1));
            }

            return "";
        }

        private static async Task<string> CallWithModelCascadeAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int preferredModelOffset,
            Func<string, bool> validator,
            string jobId)
        {
            if (!HasKeys)
            {
                SetLastError("Переменная среды OPENROUTER_API_KEYS не настроена или пуста.", jobId);
                return "";
            }

            int minuteLimitRetries = 0;
            int consecutiveEmptyResponses = 0;
            for (int step = 0; step < Models.Length; step++)
            {
                string model = Models[(preferredModelOffset + step) % Models.Length];

                string textResult = await _keyPool.ExecuteWithLeasedKeyAsync(async apiKey =>
                {
                    var payload = new
                    {
                        model = model,
                        messages = new[]
                        {
                            new { role = "system", content = systemPrompt },
                            new { role = "user", content = userPrompt }
                        },
                        temperature = temperature
                    };

                    using (var req = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat/completions"))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");
                        req.Headers.TryAddWithoutValidation("HTTP-Referer", "http://localhost:5000");
                        req.Headers.TryAddWithoutValidation("X-Title", "TutorAiSystem");

                        req.Content = new StringContent(
                            JsonConvert.SerializeObject(payload),
                            Encoding.UTF8,
                            "application/json"
                        );

                        try
                        {
                            using (var resp = await _httpClient.SendAsync(req))
                            {
                                var rawContent = await resp.Content.ReadAsStringAsync();

                                if (resp.IsSuccessStatusCode)
                                {
                                    dynamic data = JsonConvert.DeserializeObject(rawContent);
                                    string text = data?.choices?[0]?.message?.content;
                                    if (!string.IsNullOrWhiteSpace(text))
                                    {
                                        if (validator == null || validator(text))
                                        {
                                            return new ModelCallResult { Text = text, StatusCode = resp.StatusCode };
                                        }
                                    }
                                }

                                string errText = $"Модель {model} (HTTP {(int)resp.StatusCode}): {rawContent}";
                                SetLastError(errText, jobId);
                                MathGenerationDiagnostics.Write(jobId, "api_error", "model=" + model + "; status=" + (int)resp.StatusCode);

                                if ((int)resp.StatusCode == 429)
                                {
                                    if (IsDailyLimitResponse(rawContent))
                                    {
                                        if (!string.IsNullOrWhiteSpace(jobId)) _dailyLimitJobs[jobId] = true;
                                        SetLastError("Достигнут суточный лимит OpenRouter. Генерация остановлена без перебора моделей.", jobId);
                                        MathGenerationDiagnostics.Write(jobId, "api_limit", "HTTP 429 daily limit; model=" + model);
                                    }
                                    else
                                    {
                                        MathGenerationDiagnostics.Write(jobId, "api_limit", "HTTP 429 rate limit; model=" + model);
                                        await Task.Delay(GetRetryDelayMilliseconds(resp));
                                    }
                                }

                                return new ModelCallResult { Text = "", StatusCode = resp.StatusCode };
                            }
                        }
                        catch (Exception ex)
                        {
                            SetLastError($"Сетевая ошибка при вызове {model}: {ex.Message}", jobId);
                            MathGenerationDiagnostics.Write(jobId, "api_error",
                                "model=" + model + "; exception=" + ex.GetType().Name);
                            return new ModelCallResult { Text = "", StatusCode = (HttpStatusCode?)null };
                        }
                    }
                });

                if (!string.IsNullOrWhiteSpace(textResult)) return textResult;
                if (IsDailyLimitReached(jobId)) return "";

                if (!string.IsNullOrWhiteSpace(jobId) &&
                    GetLastError(jobId).IndexOf("HTTP 429", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    minuteLimitRetries < 1)
                {
                    minuteLimitRetries++;
                    step--; // one bounded retry after Retry-After; do not loop indefinitely on rate limits.
                    continue;
                }

                consecutiveEmptyResponses++;
                MathGenerationDiagnostics.Write(jobId, "ai_model_empty",
                    "model=" + model + "; consecutive=" + consecutiveEmptyResponses);
                if (consecutiveEmptyResponses >= Models.Length)
                {
                    MathGenerationDiagnostics.Write(jobId, "ai_cascade_stop",
                        "Every configured model was tried once (plus at most one bounded 429 retry); no usable response was returned.");
                    break;
                }
            }
            return "";
        }

        private static List<string> LoadApiKeys()
        {
            // Local IIS Express development may use a DPAPI-protected file.
            // It is encrypted for the current Windows user and excluded from Git.
            string protectedPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "App_Data", "Secrets", "openrouter.keys.dpapi");

            if (File.Exists(protectedPath))
            {
                try
                {
                    byte[] encrypted = File.ReadAllBytes(protectedPath);
                    byte[] decrypted = ProtectedData.Unprotect(
                        encrypted, null, DataProtectionScope.CurrentUser);
                    try
                    {
                        return ParseApiKeys(Encoding.UTF8.GetString(decrypted));
                    }
                    finally
                    {
                        Array.Clear(decrypted, 0, decrypted.Length);
                    }
                }
                catch
                {
                    // Do not fall back to an older environment variable if the protected
                    // store exists but cannot be decrypted.
                    return new List<string>();
                }
            }

            // Hosted deployments can continue to inject secrets through the process
            // environment. Never store provider credentials in tracked configuration.
            return ParseApiKeys(Environment.GetEnvironmentVariable("OPENROUTER_API_KEYS"));
        }

        private static List<string> ParseApiKeys(string configured)
        {
            if (string.IsNullOrWhiteSpace(configured))
                return new List<string>();

            return configured
                .Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .Take(5)
                .ToList();
        }
    }
}