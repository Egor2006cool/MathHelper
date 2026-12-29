# Secret configuration

## OpenRouter API keys

OpenRouter credentials are intentionally not stored in `Web.config`, source files,
or this repository. The application reads them only from the process environment
variable `OPENROUTER_API_KEYS`.

The variable may contain one or more keys separated by commas, semicolons, or
newlines. Do not put real keys in this document, source control, screenshots,
issue reports, or chat messages.

### Local development (Windows / Visual Studio)

In PowerShell, set the variable for your Windows user (replace the placeholder
locally; do not paste a real value into a command shared with anyone):

```powershell
[Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", "YOUR_KEY_1,YOUR_KEY_2", "User")
```

Close and reopen Visual Studio so IIS Express inherits the updated environment.
To verify configuration without displaying the secret:

```powershell
if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable("OPENROUTER_API_KEYS", "User"))) {
    "OPENROUTER_API_KEYS is not configured"
} else {
    "OPENROUTER_API_KEYS is configured"
}
```

To remove the variable from the Windows user environment:

```powershell
[Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "User")
```

### Hosting

Configure `OPENROUTER_API_KEYS` in the hosting provider's private environment
or application settings for the web application / worker process. Do not add it
to deployment files or publish profiles. Restart the application after changing it.

### GitHub

GitHub Actions secrets are for CI/CD workflows only. They are not a runtime
secret store for an independently hosted IIS application. Add a GitHub Actions
secret only if a workflow explicitly needs the credential.

### Rotation and repository history

If a credential has ever been committed, revoke it at the provider and replace it.
Removing it from the latest file does not erase it from older Git commits. Before
making a repository public, review and, if necessary, purge historical secret
material from Git history and rotate any credentials that appeared there.
