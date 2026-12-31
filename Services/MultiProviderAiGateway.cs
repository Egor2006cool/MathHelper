using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TutorAiSystem.Services;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Routes independent solver/verifier calls across the three configured providers.
    /// Solver slots 1-3 map to OpenRouter, Z.ai and Cloudflare respectively; the
    /// remaining OpenRouter models are fallback slots for ordinary cascade calls.
    /// </summary>
    public static class MultiProviderAiGateway
    {
        public static readonly string[] Models =
        {
            "openrouter::nvidia/nemotron-3.5-lightning:free",
            "zai::glm-5.4",
            "cloudflare::@cf/google/gemma-4-26b-a4b-it",
            "openrouter::google/gemma-4-31b-it:free",
            "openrouter::z-ai/glm-5.3:free",
            "openrouter::openrouter/free"
        };

        private const string OpenRouterEndpoint = "https://openrouter.ai/api/v1/chat/completions";
        private const string ZaiEndpoint = "https://api.z.ai/api/paas/v4/chat/completions";
        private const string CloudflareEndpoint = "https://api.cloudflare.com/client/v4/accounts/";
        private static readonly HttpClient Http = CreateHttpClient();

        private static readonly ProviderKeyRing OpenRouter = new ProviderKeyRing(
            "OpenRouter", LoadOpenRouterCredentials(), TimeSpan.FromSeconds(12));
        private static readonly ProviderKeyRing Zai = new ProviderKeyRing(
            "Z.ai", LoadSimpleCredentials("zai"), TimeSpan.FromSeconds(12));
        private static readonly ProviderKeyRing Cloudflare = new ProviderKeyRing(
            "Cloudflare Workers AI", LoadCloudflareCredentials(), TimeSpan.FromSeconds(12));

        public static bool HasAnyKeys => OpenRouter.HasCredentials || Zai.HasCredentials || Cloudflare.HasCredentials;

        private static int _nextGenerationProviderOffset;
        public static int GetNextGenerationProviderOffset()
        {
            return (Interlocked.Increment(ref _nextGenerationProviderOffset) - 1) % 3;
        }

        public static async Task<string> CallExactAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int modelIndex,
            Func<string, bool> validator,
            string jobId)
        {
            if (modelIndex < 0 || modelIndex >= Models.Length)
            {
                AiProviderService.SetLastError("Некорректный индекс модели: " + modelIndex, jobId);
                return "";
            }

            string[] parts = Models[modelIndex].Split(new[] { "::" }, 2, StringSplitOptions.None);
            if (parts.Length != 2)
                return "";

            ProviderKeyRing ring = GetRing(parts[0]);
            if (ring == null || !ring.HasCredentials)
            {
                AiProviderService.SetLastError("Для провайдера " + parts[0] + " не настроены доступные учётные данные.", jobId);
                MathGenerationDiagnostics.Write(jobId, "provider_unconfigured", "provider=" + parts[0]);
                return "";
            }

            return await CallProviderAsync(ring, parts[0], parts[1], systemPrompt, userPrompt, temperature, validator, jobId, 2);
        }

        public static async Task<string> CallCascadeAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            int preferredModelOffset,
            Func<string, bool> validator,
            string jobId)
        {
            if (!HasAnyKeys)
            {
                AiProviderService.SetLastError("Не настроены ключи ни одного AI-провайдера.", jobId);
                return "";
            }

            // Visit each provider once per generation request. Repeating OpenRouter's
            // alternate model slots here multiplied latency and load without improving
            // the chance of reaching a healthy independent provider.
            int start = ((preferredModelOffset % Models.Length) + Models.Length) % Models.Length;
            var visitedProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int step = 0; step < Models.Length; step++)
            {
                int index = (start + step) % Models.Length;
                string[] parts = Models[index].Split(new[] { "::" }, 2, StringSplitOptions.None);
                if (parts.Length != 2 || !visitedProviders.Add(parts[0])) continue;

                ProviderKeyRing ring = GetRing(parts[0]);
                if (ring == null || !ring.HasCredentials || ring.IsCoolingDown)
                {
                    MathGenerationDiagnostics.Write(jobId, "provider_skipped",
                        "provider=" + parts[0] + "; reason=" +
                        (ring == null || !ring.HasCredentials ? "no_credentials" : "provider_cooldown"));
                    continue;
                }

                string answer = await CallProviderAsync(
                    ring, parts[0], parts[1], systemPrompt, userPrompt, temperature, validator, jobId, 1);
                if (!string.IsNullOrWhiteSpace(answer))
                    return answer;
            }

            AiProviderService.SetLastError(
                "Все настроенные провайдеры либо недоступны, либо не вернули ответ, прошедший проверку.",
                jobId);
            MathGenerationDiagnostics.Write(jobId, "provider_cascade_exhausted",
                "providers=OpenRouter,Z.ai,Cloudflare; uniqueProviderAttempts=" + visitedProviders.Count);
            return "";
        }

        private static async Task<string> CallProviderAsync(
            ProviderKeyRing ring,
            string providerId,
            string model,
            string systemPrompt,
            string userPrompt,
            double temperature,
            Func<string, bool> validator,
            string jobId,
            int maxCredentialAttempts)
        {
            ProviderResponse response = await ring.ExecuteAsync(jobId, async credential =>
            {
                string endpoint;
                if (providerId == "openrouter")
                    endpoint = OpenRouterEndpoint;
                else if (providerId == "zai")
                    endpoint = ZaiEndpoint;
                else if (providerId == "cloudflare")
                    endpoint = CloudflareEndpoint + credential.AccountId + "/ai/v1/chat/completions";
                else
                    throw new InvalidOperationException("Unsupported AI provider.");

                var payload = new
                {
                    model = model,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt ?? "" },
                        new { role = "user", content = userPrompt ?? "" }
                    },
                    temperature = temperature,
                    stream = false
                };

                using (var request = new HttpRequestMessage(HttpMethod.Post, endpoint))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + credential.ApiKey);
                    if (providerId == "openrouter")
                    {
                        request.Headers.TryAddWithoutValidation("HTTP-Referer", "http://localhost:5000");
                        request.Headers.TryAddWithoutValidation("X-Title", "TutorAiSystem");
                    }
                    request.Content = new StringContent(
                        JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                    using (var httpResponse = await Http.SendAsync(request))
                    {
                        string body = await httpResponse.Content.ReadAsStringAsync();
                        string text = "";
                        if (httpResponse.IsSuccessStatusCode)
                        {
                            try
                            {
                                dynamic data = JsonConvert.DeserializeObject(body);
                                text = data == null ? "" : (string)data.choices[0].message.content;
                            }
                            catch { text = ""; }
                        }

                        bool accepted = !string.IsNullOrWhiteSpace(text) &&
                            (validator == null || SafeValidate(validator, text));
                        int? retryAfter = GetRetryAfterSeconds(httpResponse);
                        if ((int)httpResponse.StatusCode == 429 && IsDailyLimitResponse(body))
                            retryAfter = 86400;
                        return new ProviderResponse
                        {
                            Text = accepted ? text : "",
                            StatusCode = httpResponse.StatusCode,
                            RetryAfterSeconds = retryAfter,
                            ErrorSummary = accepted ? "" : "HTTP " + (int)httpResponse.StatusCode,
                            ProviderWideLimit = (int)httpResponse.StatusCode == 429 && IsProviderWideLimitResponse(body)
                        };
                    }
                }
            }, maxCredentialAttempts);

            if (response != null && !string.IsNullOrWhiteSpace(response.Text))
            {
                AiProviderService.SetLastError("", jobId);
                MathGenerationDiagnostics.Write(jobId, "provider_success",
                    "provider=" + providerId + "; model=" + model);
                return response.Text;
            }

            if (response != null)
            {
                string status = response.StatusCode.HasValue
                    ? "HTTP " + (int)response.StatusCode.Value
                    : (!string.IsNullOrWhiteSpace(response.ErrorSummary) ? response.ErrorSummary : "network/timeout");
                AiProviderService.SetLastError(
                    providerId + " / " + model + ": " + status + ". Ответ не прошёл проверку или сервис недоступен.",
                    jobId);
                MathGenerationDiagnostics.Write(jobId, "provider_error",
                    "provider=" + providerId + "; model=" + model + "; status=" + status);
            }
            return "";
        }

        private static bool SafeValidate(Func<string, bool> validator, string text)
        {
            try { return validator(text); }
            catch { return false; }
        }

        private static bool IsProviderWideLimitResponse(string body)
        {
            string value = (body ?? "").ToLowerInvariant();
            return value.Contains("provider-wide rate limit") || value.Contains("global rate limit") ||
                value.Contains("model-wide rate limit") || value.Contains("shared rate limit");
        }

        private static bool IsDailyLimitResponse(string body)
        {
            string value = (body ?? "").ToLowerInvariant();
            return value.Contains("per day") || value.Contains("daily limit") ||
                value.Contains("daily quota") || value.Contains("requests per day") ||
                value.Contains("free-models-per-day");
        }

        private static int? GetRetryAfterSeconds(HttpResponseMessage response)
        {
            try
            {
                if (response.Headers.RetryAfter == null) return null;
                if (response.Headers.RetryAfter.Delta.HasValue)
                    return Math.Max(1, (int)Math.Ceiling(response.Headers.RetryAfter.Delta.Value.TotalSeconds));
                if (response.Headers.RetryAfter.Date.HasValue)
                    return Math.Max(1, (int)Math.Ceiling(
                        (response.Headers.RetryAfter.Date.Value - DateTimeOffset.UtcNow).TotalSeconds));
            }
            catch { }
            return null;
        }

        private static ProviderKeyRing GetRing(string provider)
        {
            switch ((provider ?? "").ToLowerInvariant())
            {
                case "openrouter": return OpenRouter;
                case "zai": return Zai;
                case "cloudflare": return Cloudflare;
                default: return null;
            }
        }

        private static List<ProviderCredential> LoadOpenRouterCredentials()
        {
            List<string> keys = ProtectedApiKeyStore.Exists("openrouter")
                ? ProtectedApiKeyStore.Load("openrouter")
                : ParseEnvironmentKeys(Environment.GetEnvironmentVariable("OPENROUTER_API_KEYS"));
            return keys.Select(k => new ProviderCredential { ApiKey = k }).ToList();
        }

        private static List<ProviderCredential> LoadSimpleCredentials(string provider)
        {
            return ProtectedApiKeyStore.Load(provider)
                .Select(k => new ProviderCredential { ApiKey = k })
                .ToList();
        }

        private static List<ProviderCredential> LoadCloudflareCredentials()
        {
            var credentials = new List<ProviderCredential>();
            foreach (string entry in ProtectedApiKeyStore.Load("cloudflare"))
            {
                if (string.IsNullOrWhiteSpace(entry)) continue;
                int separator = entry.IndexOf('|');
                if (separator <= 0 || separator == entry.Length - 1) continue;

                string accountId = entry.Substring(0, separator).Trim();
                string apiKey = entry.Substring(separator + 1).Trim();
                if (!Regex.IsMatch(accountId, "^[a-fA-F0-9]{32}$") ||
                    string.IsNullOrWhiteSpace(apiKey))
                    continue;

                credentials.Add(new ProviderCredential { AccountId = accountId, ApiKey = apiKey });
            }
            return credentials;
        }

        private static List<string> ParseEnvironmentKeys(string configured)
        {
            if (string.IsNullOrWhiteSpace(configured)) return new List<string>();
            return configured.Split(new[] { ',', ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim()).Where(x => x.Length > 0)
                .Distinct(StringComparer.Ordinal).Take(5).ToList();
        }

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 64;
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        }

        private sealed class ProviderCredential
        {
            public string ApiKey { get; set; }
            public string AccountId { get; set; }
            public bool Disabled { get; set; }
            public DateTime CooldownUntil { get; set; } = DateTime.MinValue;
        }

        private sealed class ProviderResponse
        {
            public string Text { get; set; }
            public HttpStatusCode? StatusCode { get; set; }
            public int? RetryAfterSeconds { get; set; }
            public string ErrorSummary { get; set; }
            public bool ProviderWideLimit { get; set; }
        }

        private sealed class ProviderKeyRing
        {
            private readonly string _name;
            private readonly List<ProviderCredential> _credentials;
            private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(4, 4);
            private readonly object _sync = new object();
            private int _nextIndex;
            private DateTime _providerCooldownUntil = DateTime.MinValue;
            private readonly Dictionary<string, ProviderCredential> _jobAssignments =
                new Dictionary<string, ProviderCredential>(StringComparer.Ordinal);
            private readonly Queue<KeyValuePair<string, ProviderCredential>> _assignmentOrder =
                new Queue<KeyValuePair<string, ProviderCredential>>();

            public ProviderKeyRing(string name, IEnumerable<ProviderCredential> credentials, TimeSpan timeout)
            {
                _name = name;
                _credentials = (credentials ?? Enumerable.Empty<ProviderCredential>())
                    .Where(c => c != null && !string.IsNullOrWhiteSpace(c.ApiKey))
                    .GroupBy(c => c.ApiKey, StringComparer.Ordinal)
                    .Select(g => g.First()).ToList();
            }

            public bool HasCredentials
            {
                get { lock (_sync) return _credentials.Any(c => !c.Disabled); }
            }

            public bool IsCoolingDown
            {
                get { lock (_sync) return _providerCooldownUntil > DateTime.UtcNow; }
            }

            public async Task<ProviderResponse> ExecuteAsync(string jobId, Func<ProviderCredential, Task<ProviderResponse>> action, int maxCredentialAttempts)
            {
                await _semaphore.WaitAsync();
                try
                {
                    List<ProviderCredential> candidates;
                    lock (_sync)
                    {
                        if (_providerCooldownUntil > DateTime.UtcNow)
                            return new ProviderResponse { ErrorSummary = "provider-wide cooldown" };
                        var now = DateTime.UtcNow;
                        var active = _credentials.Where(c => !c.Disabled && c.CooldownUntil <= now).ToList();
                        if (active.Count == 0)
                            return new ProviderResponse { ErrorSummary = "all credential slots are cooling down" };
                        ProviderCredential assigned = null;
                        if (!string.IsNullOrWhiteSpace(jobId))
                            _jobAssignments.TryGetValue(jobId, out assigned);
                        candidates = new List<ProviderCredential>();
                        if (assigned != null && !assigned.Disabled && assigned.CooldownUntil <= now)
                            candidates.Add(assigned);
                        int start = _nextIndex % active.Count;
                        for (int i = 0; i < active.Count; i++)
                        {
                            var item = active[(start + i) % active.Count];
                            if (!candidates.Any(x => object.ReferenceEquals(x, item))) candidates.Add(item);
                        }
                        _nextIndex++;
                    }
                    ProviderResponse lastResponse = null;
                    foreach (var credential in candidates.Take(Math.Max(1, Math.Min(5, maxCredentialAttempts))))
                    {
                        ProviderResponse response;
                        try { response = await action(credential); }
                        catch (TaskCanceledException)
                        {
                            lastResponse = new ProviderResponse { ErrorSummary = "timeout" };
                            MathGenerationDiagnostics.Write(jobId, "credential_attempt",
                                "provider=" + _name + "; outcome=timeout; credentialSlot=" + (_credentials.IndexOf(credential) + 1));
                            continue;
                        }
                        catch (Exception ex)
                        {
                            lastResponse = new ProviderResponse { ErrorSummary = "network error (" + ex.GetType().Name + ")" };
                            MathGenerationDiagnostics.Write(jobId, "credential_attempt",
                                "provider=" + _name + "; outcome=network_error; credentialSlot=" + (_credentials.IndexOf(credential) + 1));
                            continue;
                        }
                        lastResponse = response;
                        if (response != null && !string.IsNullOrWhiteSpace(response.Text))
                        {
                            lock (_sync)
                            {
                                if (!string.IsNullOrWhiteSpace(jobId))
                                {
                                    _jobAssignments[jobId] = credential;
                                    _assignmentOrder.Enqueue(new KeyValuePair<string, ProviderCredential>(jobId, credential));
                                    while (_assignmentOrder.Count > 1000)
                                    {
                                        var oldest = _assignmentOrder.Dequeue();
                                        if (_jobAssignments.TryGetValue(oldest.Key, out var current) &&
                                            object.ReferenceEquals(current, oldest.Value))
                                            _jobAssignments.Remove(oldest.Key);
                                    }
                                }
                            }
                            MathGenerationDiagnostics.Write(jobId, "credential_attempt",
                                "provider=" + _name + "; outcome=success; credentialSlot=" + (_credentials.IndexOf(credential) + 1));
                            return response;
                        }
                        int status = response != null && response.StatusCode.HasValue ? (int)response.StatusCode.Value : 0;
                        lock (_sync)
                        {
                            if (status == 401 || status == 403)
                                credential.Disabled = true;
                            else if (status == 429)
                            {
                                if (response.ProviderWideLimit)
                                {
                                    int providerCooldownSeconds = response.RetryAfterSeconds.HasValue ? Math.Min(86400, response.RetryAfterSeconds.Value) : 60;
                                    _providerCooldownUntil = DateTime.UtcNow.AddSeconds(Math.Max(1, providerCooldownSeconds));
                                    return response;
                                }
                                int seconds = response.RetryAfterSeconds.HasValue ? Math.Min(3600, response.RetryAfterSeconds.Value) : 30;
                                credential.CooldownUntil = DateTime.UtcNow.AddSeconds(Math.Max(1, seconds));
                            }
                        }
                        MathGenerationDiagnostics.Write(jobId, "credential_attempt",
                            "provider=" + _name + "; status=" + (status == 0 ? "network" : status.ToString()) +
                            "; credentialSlot=" + (_credentials.IndexOf(credential) + 1) +
                            "; action=" + ((status == 401 || status == 403 || status == 429 || status >= 500 || status == 0) ? "try_next_slot" : "stop_provider"));
                        if (status != 401 && status != 403 && status != 429 && status < 500 && status != 0)
                            return response;
                    }
                    return lastResponse;
                }
                finally { _semaphore.Release(); }
            }
        }
    }
}
