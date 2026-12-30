# Repository security

## Credential handling

- Never place provider keys in source files, tracked configuration, screenshots, issue comments, or diagnostic logs.
- For local IIS Express development, run tools/Manage-OpenRouterKeys.cmd. The utility has separate tabs for OpenRouter, Z.ai, and Cloudflare and stores up to five account keys per provider in App_Data/Secrets/{openrouter,zai,cloudflare}.keys.dpapi, encrypted with Windows DPAPI for the current Windows user.
- The current application key loader reads the OpenRouter protected file (or OPENROUTER_API_KEYS for hosted deployments). The Z.ai and Cloudflare files are securely stored by the utility but are not yet consumed by provider clients; those integrations must be implemented and tested separately.
- Restart the application after changing the local key store.
- The DPAPI file is bound to the Windows user context. Do not copy it to another Windows account or a hosted server. Hosted deployments should inject secrets through the host's protected environment/secret store.
- The desktop key manager is intended for local IIS Express running under the same Windows account that launches the manager. Do not expose the local App_Data folder or credential manager to the public internet.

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
