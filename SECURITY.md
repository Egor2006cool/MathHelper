# Repository security

## Credential handling

- Never place provider keys in source files, tracked configuration, screenshots, issue comments, or diagnostic logs.
- For local Windows development, run tools/Manage-OpenRouterKeys.cmd. The utility has separate tabs for OpenRouter, Z.ai, and Cloudflare and stores up to five account keys per provider in App_Data/Secrets/{openrouter,zai,cloudflare}.keys.dpapi.
- Each provider file is encrypted with Windows DPAPI using DataProtectionScope.CurrentUser and provider-specific optional entropy. DPAPI also authenticates the protected blob; changing the ciphertext causes decryption to fail. The optional entropy is domain separation, not a second secret.
- The manager applies a protected NTFS ACL to the secret directory and files: only the current Windows user receives an explicit access rule; Windows administrators can still take ownership with sufficient privileges. The directory is hidden as an additional convenience, not as a security boundary. Writes use a unique temporary ciphertext file and an atomic replacement.
- The application reads OpenRouter from the same protected store. If that file exists but cannot be decrypted or validated, the application fails closed and does not fall back to OPENROUTER_API_KEYS. A one-time migration path upgrades the earlier OpenRouter DPAPI format without optional entropy.
- OpenRouter, Z.ai and Cloudflare Workers AI are read from their provider-specific DPAPI stores by the multi-provider gateway. Cloudflare entries are stored as paired Account ID and API Token values in the same encrypted record so credentials from different accounts cannot be mismatched. Restart the application after changing credentials.
- Solver slots 1–3 are routed independently to OpenRouter, Z.ai and Cloudflare Workers AI. Additional cascade slots are OpenRouter model fallbacks. Each provider selects one saved account for a generation job and keeps that account sticky across the job; the next job advances that provider’s round-robin account independently. A 429 opens a provider-wide cooldown using Retry-After (daily-limit responses receive a 24-hour cooldown); the gateway does not rotate accounts within that provider to evade rate limits. A 401/403 disables only the failing credential for the current process.
- Restart the application after changing the local key store. DPAPI files are bound to the Windows user profile and are not portable to another Windows account or hosted server.
- Hosted deployments should use the host's dedicated secret manager or protected environment configuration, with least-privilege access. Do not copy local DPAPI files to hosting.
- The manager is intended for local Windows/IIS Express use under the same Windows account. Never expose the local App_Data folder or credential manager over the public internet.

## Threat model and limitations

This design protects credentials at rest against casual file access, repository commits, and offline copying of the encrypted files. It does not make credentials unknowable to everyone:

- Code running as the same Windows user can request DPAPI decryption because the application must use the credentials to call providers.
- Malware running as that user, a process debugger, memory dump, administrator/SYSTEM access, a compromised Windows profile, or an unlocked session can potentially recover or use credentials.
- While a provider request is being made, the key necessarily exists in process memory and is sent to the provider over HTTPS.
- DPAPI CurrentUser is not a substitute for a hardware-backed vault, endpoint protection, disk encryption, Windows updates, account MFA, or physical device security.
- Avoid screenshots, screen sharing, clipboard copying, diagnostic logging, crash dumps, and untrusted extensions while handling credentials. Never paste real keys into chat or source control.
- Rotate/revoke any key that may have been exposed. Encryption cannot make an already-compromised credential safe again.

## History audit and cleanup

1. The Secret Scan GitHub Actions workflow checks the complete fetched history of refs available to the checkout. The Gitleaks configuration adds an OpenRouter key pattern to the built-in rules.
2. Before making the repository public, run Gitleaks against all refs and inspect the findings without copying secret values into reports or chat.
3. Revoke every exposed credential independently of history cleanup. A force-push does not invalidate a credential.
4. Rewriting history requires a private mirror backup and a separate rewrite clone. The backup retains the old secrets and must never be published or shared.
5. A successful scan is not proof that no unknown/custom token format exists. Review provider-specific formats and any Gitleaks findings.
6. GitHub may retain pull-request refs, cached commit pages, forks, and existing clones. A force-push does not erase those copies. Re-clone working copies after a rewrite; contact GitHub Support for cached sensitive-data removal when necessary.

## Incident response

If a credential is found:
- Revoke/rotate it at the provider immediately.
- Do not paste it into chat, issues, or logs.
- Preserve a private backup before rewriting history.
- Do not bypass provider rate limits, suspensions, or security controls by switching credentials.

## Automated history rewrite utility

The Windows utility is tools/Rewrite-GitHistory.cmd. It requires Gitleaks and git-filter-repo on PATH. It works from separate mirror clones and leaves the selected local working folder, its uncommitted changes, and stashes untouched. It creates a private backup, replaces only values detected by Gitleaks, rescans before pushing, and cancels if the remote refs changed during the operation.

The utility rewrites remote branches and tags only. GitHub pull-request refs, cached pages, forks, and existing clones may retain old objects. The backup itself contains the old secret-bearing history; never publish it.
