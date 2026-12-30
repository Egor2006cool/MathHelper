Add-Type -AssemblyName System.Windows.Forms

function Invoke-GitChecked([string]$WorkingDirectory, [string[]]$Arguments) {
    $output = & git -C $WorkingDirectory @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw ("Git command failed: git " + ($Arguments -join " ")) }
    return $output
}
function Show-Failure([string]$message) {
    [System.Windows.Forms.MessageBox]::Show($message, "Git history security cleanup", "OK", "Error") | Out-Null
}

$picker = New-Object System.Windows.Forms.FolderBrowserDialog
$picker.Description = "Select any local MathHelper clone. This folder will not be modified."
$picker.ShowNewFolderButton = $false
if ($picker.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { exit }

$reportPath = $null
$replacePath = $null
$progress = $null
try {
    $sourceRepo = $picker.SelectedPath
    $null = Invoke-GitChecked $sourceRepo @("rev-parse", "--git-dir")
    $remote = (Invoke-GitChecked $sourceRepo @("remote", "get-url", "origin") | Select-Object -First 1).Trim()
    if (-not $remote) { throw "The selected repository has no origin remote." }

    if (-not (Get-Command gitleaks -ErrorAction SilentlyContinue)) {
        throw "Gitleaks is not installed or is not on PATH. Install Gitleaks for Windows, then run this tool again. No repository changes were made."
    }
    $null = & git filter-repo -h 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "git-filter-repo is not installed. Install it with Python (py -m pip install git-filter-repo), then run this tool again. No repository changes were made."
    }

    $answer = [System.Windows.Forms.MessageBox]::Show(
        "This tool creates a private mirror backup, scans every fetched branch and tag, replaces detected secret values in a separate mirror clone, verifies the rewritten history, and then force-updates GitHub refs atomically." + [Environment]::NewLine + [Environment]::NewLine +
        "Your selected working folder, local edits, and stashes will not be changed." + [Environment]::NewLine + [Environment]::NewLine +
        "The backup retains the old secrets. Keep it private and delete it after verification." + [Environment]::NewLine + [Environment]::NewLine +
        "Continue?",
        "Confirm history rewrite", "YesNo", "Warning")
    if ($answer -ne [System.Windows.Forms.DialogResult]::Yes) { exit }

    $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $backupRoot = Join-Path ([Environment]::GetFolderPath("MyDocuments")) "MathHelper-Security-Backups"
    New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null
    $backupMirror = Join-Path $backupRoot "MathHelper-before-rewrite-$stamp.git"
    $rewriteMirror = Join-Path $env:TEMP "MathHelper-rewrite-$stamp.git"
    $reportPath = Join-Path $env:TEMP "MathHelper-gitleaks-$stamp.json"
    $replacePath = Join-Path $env:TEMP "MathHelper-replacements-$stamp.txt"

    $progress = New-Object System.Windows.Forms.Form
    $progress.Text = "Scanning and rewriting Git history"
    $progress.Size = New-Object System.Drawing.Size(560, 140)
    $progress.StartPosition = "CenterScreen"
    $status = New-Object System.Windows.Forms.Label
    $status.Text = "Creating private mirror backup..."
    $status.Location = New-Object System.Drawing.Point(18, 24)
    $status.Size = New-Object System.Drawing.Size(510, 55)
    $progress.Controls.Add($status)
    $progress.Show()
    [System.Windows.Forms.Application]::DoEvents()

    & git clone --mirror $remote $backupMirror 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not create the backup mirror. No history was rewritten." }
    & git clone --mirror $remote $rewriteMirror 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not create the rewrite mirror. No history was rewritten." }

    $beforeRefs = @(& git -C $backupMirror ls-remote --heads --tags $remote | ForEach-Object { $_.Trim() } | Sort-Object)
    if ($LASTEXITCODE -ne 0) { throw "Could not snapshot the remote branches and tags." }

    $status.Text = "Scanning complete Git history for secrets..."
    [System.Windows.Forms.Application]::DoEvents()
    $scanOutput = & gitleaks git --log-opts="--all" --report-format=json --report-path=$reportPath $rewriteMirror 2>&1
    $scanExit = $LASTEXITCODE
    if ($scanExit -notin @(0, 1)) { throw "Gitleaks scan failed. No history was rewritten." }

    $findings = @()
    if (Test-Path $reportPath) {
        $json = Get-Content -Raw -Path $reportPath
        if ($json.Trim()) { $findings = @($json | ConvertFrom-Json) }
    }
    $secrets = @($findings | ForEach-Object { $_.Secret } | Where-Object { $_ -and $_.Trim() } | Select-Object -Unique)
    if ($secrets.Count -eq 0) {
        throw "Gitleaks found no recognized secret values. Automatic rewriting was skipped. This is not proof that no unknown token format exists."
    }
    foreach ($secret in $secrets) {
        if ($secret -match "[\r\n]" -or $secret.Contains("==>")) {
            throw "A finding has an unsupported replacement format. Automatic rewrite was stopped."
        }
    }

    $status.Text = "Replacing detected values in all mirrored refs..."
    [System.Windows.Forms.Application]::DoEvents()
    $lines = @($secrets | ForEach-Object { "literal:$($_)==>***REMOVED***" })
    [System.IO.File]::WriteAllLines($replacePath, $lines, [System.Text.Encoding]::UTF8)
    $filterOutput = & git -C $rewriteMirror filter-repo --replace-text $replacePath --force 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git-filter-repo failed. The private backup is preserved and nothing was pushed." }

    $status.Text = "Verifying rewritten history..."
    [System.Windows.Forms.Application]::DoEvents()
    $verifyOutput = & gitleaks git --log-opts="--all" --report-format=json --report-path=$reportPath $rewriteMirror 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "The rewritten history still has findings or the verification scan failed. Nothing was pushed. The backup is preserved."
    }

    $currentRefs = @(& git ls-remote --heads --tags $remote | ForEach-Object { $_.Trim() } | Sort-Object)
    if ($LASTEXITCODE -ne 0) { throw "Could not re-check remote refs. Push was cancelled." }
    if (($beforeRefs -join [Environment]::NewLine) -ne ($currentRefs -join [Environment]::NewLine)) {
        throw "Remote branches or tags changed during this operation. Push was cancelled to avoid overwriting newer commits."
    }

    $status.Text = "Pushing rewritten branches and tags atomically..."
    [System.Windows.Forms.Application]::DoEvents()
    $null = Invoke-GitChecked $rewriteMirror @("remote", "add", "origin", $remote)
    $pushOutput = & git -C $rewriteMirror push --atomic --force origin "+refs/heads/*:refs/heads/*" "+refs/tags/*:refs/tags/*" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "GitHub rejected the atomic force-push. The backup is preserved; check branch rules and repository permissions." }

    $progress.Close()
    [System.Windows.Forms.MessageBox]::Show(
        "The scanned branch and tag history was rewritten and pushed. Gitleaks found no remaining recognized secrets in those refs." + [Environment]::NewLine + [Environment]::NewLine +
        "Private backup (contains the old history and old secrets):" + [Environment]::NewLine + $backupMirror + [Environment]::NewLine + [Environment]::NewLine +
        "Do not upload or share this backup. After checking GitHub, delete it. Pull-request refs and cached pages may require GitHub Support. Re-clone working copies after the rewrite.",
        "History rewrite completed", "OK", "Information") | Out-Null
}
catch {
    Show-Failure ($_.Exception.Message + [Environment]::NewLine + [Environment]::NewLine + "If a backup was created, keep it private until the result is reviewed.")
}
finally {
    if ($progress -and -not $progress.IsDisposed) { $progress.Close() }
    foreach ($path in @($reportPath, $replacePath)) {
        if ($path -and (Test-Path $path)) { Remove-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue }
    }
}
