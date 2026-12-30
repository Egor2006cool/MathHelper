using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace TutorAiSystem.Services
{
    /// <summary>
    /// Windows-user-bound API credential storage. DPAPI provides encryption and
    /// integrity protection; filesystem ACLs restrict who can read the ciphertext.
    /// </summary>
    public static class ProtectedApiKeyStore
    {
        private const string HeaderPrefix = "TUTORAI-PROTECTED-KEYS|1|";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        public static string GetPath(string provider)
        {
            string normalized = NormalizeProvider(provider);
            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "App_Data", "Secrets", normalized + ".keys.dpapi");
        }

        public static bool Exists(string provider)
        {
            return File.Exists(GetPath(provider));
        }

        public static List<string> Load(string provider)
        {
            string normalized = NormalizeProvider(provider);
            string path = GetPath(normalized);
            if (!File.Exists(path))
                return new List<string>();

            byte[] encrypted = null;
            byte[] plaintext = null;
            byte[] entropy = BuildEntropy(normalized);

            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!Directory.Exists(directory) ||
                    (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0 ||
                    (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    return new List<string>();

                // Re-assert least-privilege ACLs before touching an existing store.
                ApplyPrivateDirectoryAcl(directory);
                ApplyPrivateFileAcl(path);
                encrypted = ReadCiphertext(path);
                try
                {
                    plaintext = ProtectedData.Unprotect(
                        encrypted, entropy, DataProtectionScope.CurrentUser);
                    return DecodeProtectedPayload(
                        plaintext, HeaderPrefix + normalized + "\n", true);
                }
                catch (CryptographicException)
                {
                    // One-time compatibility path for the original OpenRouter-only
                    // DPAPI file, which was created without optional entropy.
                    if (normalized != "openrouter")
                        return new List<string>();

                    Clear(plaintext);
                    plaintext = ProtectedData.Unprotect(
                        encrypted, null, DataProtectionScope.CurrentUser);
                    List<string> legacyKeys = DecodeProtectedPayload(plaintext, HeaderPrefix, false);
                    if (legacyKeys.Count > 0)
                    {
                        try { Save(normalized, legacyKeys); }
                        catch { /* The legacy DPAPI blob remains protected if migration cannot update it. */ }
                    }
                    return legacyKeys;
                }
            }
            catch
            {
                // A present but unreadable store is a hard failure. Never fall back
                // to environment variables or another provider's credentials.
                return new List<string>();
            }
            finally
            {
                Clear(encrypted);
                Clear(plaintext);
                Clear(entropy);
            }
        }

        public static void Save(string provider, IEnumerable<string> keys)
        {
            string normalized = NormalizeProvider(provider);
            List<string> cleanKeys = (keys ?? Enumerable.Empty<string>())
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(k => k.Trim())
                .Distinct(StringComparer.Ordinal)
                .Take(5)
                .ToList();

            if (cleanKeys.Count == 0)
                throw new InvalidOperationException("At least one API key is required.");

            foreach (string key in cleanKeys)
            {
                if (key.Length > 8192 || key.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
                    throw new InvalidOperationException("An API key has an invalid format.");
            }

            string path = GetPath(normalized);
            string directory = Path.GetDirectoryName(path);
            if (Directory.Exists(directory) &&
                (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Protected credential directory cannot be a reparse point.");
            if (File.Exists(path) &&
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Protected credential file cannot be a reparse point.");

            Directory.CreateDirectory(directory);
            ApplyPrivateDirectoryAcl(directory);

            string payload = HeaderPrefix + normalized + "\n" + string.Join(Environment.NewLine, cleanKeys);
            byte[] plaintext = null;
            byte[] entropy = null;
            byte[] encrypted = null;
            string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                plaintext = Utf8.GetBytes(payload);
                entropy = BuildEntropy(normalized);
                encrypted = ProtectedData.Protect(
                    plaintext, entropy, DataProtectionScope.CurrentUser);

                using (var stream = new FileStream(
                    temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    4096, FileOptions.WriteThrough))
                {
                    stream.Write(encrypted, 0, encrypted.Length);
                    stream.Flush(true);
                }

                ApplyPrivateFileAcl(temporaryPath);
                if (File.Exists(path))
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);

                ApplyPrivateFileAcl(path);
                File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.Hidden);
            }
            finally
            {
                Clear(plaintext);
                Clear(entropy);
                Clear(encrypted);
                if (File.Exists(temporaryPath))
                {
                    try { File.Delete(temporaryPath); } catch { }
                }
            }
        }

        private static byte[] ReadCiphertext(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length < 1 || stream.Length > 1024 * 1024)
                    throw new InvalidDataException("Protected key store has an invalid size.");

                byte[] data = new byte[(int)stream.Length];
                int offset = 0;
                while (offset < data.Length)
                {
                    int read = stream.Read(data, offset, data.Length - offset);
                    if (read <= 0) throw new EndOfStreamException();
                    offset += read;
                }
                return data;
            }
        }

        private static List<string> DecodeProtectedPayload(byte[] plaintext, string expectedHeader, bool requireHeader)
        {
            char[] characters = Utf8.GetChars(plaintext);
            try
            {
                int startIndex = 0;
                if (requireHeader)
                {
                    if (!StartsWith(characters, expectedHeader))
                        return new List<string>();
                    startIndex = expectedHeader.Length;
                }
                else if (StartsWith(characters, HeaderPrefix))
                {
                    return new List<string>();
                }

                return ParseKeys(characters, startIndex);
            }
            finally
            {
                Array.Clear(characters, 0, characters.Length);
            }
        }

        private static bool StartsWith(char[] value, string prefix)
        {
            if (value == null || prefix == null || value.Length < prefix.Length)
                return false;

            for (int i = 0; i < prefix.Length; i++)
                if (value[i] != prefix[i])
                    return false;

            return true;
        }

        private static List<string> ParseKeys(char[] value, int startIndex)
        {
            var keys = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int tokenStart = startIndex;

            for (int i = startIndex; i <= value.Length; i++)
            {
                bool delimiter = i == value.Length ||
                    value[i] == '\\r' || value[i] == '\\n' ||
                    value[i] == ',' || value[i] == ';';
                if (!delimiter)
                    continue;

                int first = tokenStart;
                int last = i - 1;
                while (first <= last && char.IsWhiteSpace(value[first])) first++;
                while (last >= first && char.IsWhiteSpace(value[last])) last--;

                int length = last - first + 1;
                if (length > 0 && length <= 8192)
                {
                    string key = new string(value, first, length);
                    if (seen.Add(key))
                        keys.Add(key);
                    if (keys.Count == 5)
                        break;
                }
                tokenStart = i + 1;
            }

            return keys;
        }

        private static List<string> ParseKeys(string value)
        {
            return (value ?? "")
                .Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length > 0 && x.Length <= 8192)
                .Distinct(StringComparer.Ordinal)
                .Take(5)
                .ToList();
        }

        private static string NormalizeProvider(string provider)
        {
            string value = (provider ?? "").Trim().ToLowerInvariant();
            if (value != "openrouter" && value != "zai" && value != "cloudflare")
                throw new ArgumentException("Unsupported credential provider.", "provider");
            return value;
        }

        private static byte[] BuildEntropy(string provider)
        {
            return Encoding.UTF8.GetBytes(
                "TutorAiSystem|ProtectedApiKeyStore|v1|" + provider);
        }

        private static void ApplyPrivateDirectoryAcl(string path)
        {
            var currentSid = WindowsIdentity.GetCurrent().User;
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(true, false);
            security.SetOwner(currentSid);

            var inheritance = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            AddDirectoryRule(security, currentSid, inheritance);
            new DirectoryInfo(path).SetAccessControl(security);
        }

        private static void AddDirectoryRule(DirectorySecurity security, SecurityIdentifier sid, InheritanceFlags inheritance)
        {
            security.AddAccessRule(new FileSystemAccessRule(
                sid, FileSystemRights.FullControl, inheritance,
                PropagationFlags.None, AccessControlType.Allow));
        }

        private static void ApplyPrivateFileAcl(string path)
        {
            var currentSid = WindowsIdentity.GetCurrent().User;
            var security = new FileSecurity();
            security.SetAccessRuleProtection(true, false);
            security.SetOwner(currentSid);
            AddFileRule(security, currentSid);
            new FileInfo(path).SetAccessControl(security);
        }

        private static void AddFileRule(FileSecurity security, SecurityIdentifier sid)
        {
            security.AddAccessRule(new FileSystemAccessRule(
                sid, FileSystemRights.FullControl, AccessControlType.Allow));
        }

        private static void Clear(byte[] bytes)
        {
            if (bytes != null)
                Array.Clear(bytes, 0, bytes.Length);
        }
    }
}
