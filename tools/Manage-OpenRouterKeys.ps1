Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Security

$repoRoot = Split-Path -Parent $PSScriptRoot
$secretDirectory = Join-Path $repoRoot "App_Data\Secrets"

$form = New-Object System.Windows.Forms.Form
$form.Text = "TutorAiSystem - управление API-ключами"
$form.Size = New-Object System.Drawing.Size(660, 485)
$form.StartPosition = "CenterScreen"
$form.FormBorderStyle = "FixedDialog"
$form.MaximizeBox = $false
$form.MinimizeBox = $false
$form.Font = New-Object System.Drawing.Font("Segoe UI", 9)

$heading = New-Object System.Windows.Forms.Label
$heading.Text = "Локальное защищённое хранилище"
$heading.Location = New-Object System.Drawing.Point(22, 16)
$heading.Size = New-Object System.Drawing.Size(600, 28)
$heading.Font = New-Object System.Drawing.Font("Segoe UI", 13, [System.Drawing.FontStyle]::Bold)
$form.Controls.Add($heading)

$description = New-Object System.Windows.Forms.Label
$description.Text = "Выбери провайдера и введи до пяти ключей разных аккаунтов. При сохранении Windows зашифрует их DPAPI. Файлы хранилища исключены из Git."
$description.Location = New-Object System.Drawing.Point(24, 51)
$description.Size = New-Object System.Drawing.Size(605, 42)
$form.Controls.Add($description)

$tabs = New-Object System.Windows.Forms.TabControl
$tabs.Location = New-Object System.Drawing.Point(22, 101)
$tabs.Size = New-Object System.Drawing.Size(605, 270)
$form.Controls.Add($tabs)

$providerConfigs = @(
    @{ Id = "OpenRouter"; Title = "OpenRouter"; File = "openrouter.keys.dpapi" },
    @{ Id = "ZAI"; Title = "Z.ai"; File = "zai.keys.dpapi" },
    @{ Id = "Cloudflare"; Title = "Cloudflare"; File = "cloudflare.keys.dpapi" }
)
$textBoxesByProvider = @{}

foreach ($provider in $providerConfigs) {
    $page = New-Object System.Windows.Forms.TabPage
    $page.Text = $provider.Title
    $page.Tag = $provider.Id
    $tabs.TabPages.Add($page)

    $providerBoxes = @()
    for ($i = 0; $i -lt 5; $i++) {
        $label = New-Object System.Windows.Forms.Label
        $label.Text = "Аккаунт $($i + 1)"
        $label.Location = New-Object System.Drawing.Point(18, (22 + $i * 43))
        $label.Size = New-Object System.Drawing.Size(90, 24)
        $page.Controls.Add($label)

        $box = New-Object System.Windows.Forms.TextBox
        $box.Location = New-Object System.Drawing.Point(112, (18 + $i * 43))
        $box.Size = New-Object System.Drawing.Size(455, 26)
        $box.UseSystemPasswordChar = $true
        $page.Controls.Add($box)
        $providerBoxes += $box
    }

    $textBoxesByProvider[$provider.Id] = $providerBoxes
}

$clearOld = New-Object System.Windows.Forms.CheckBox
$clearOld.Text = "Очистить старую пользовательскую переменную OPENROUTER_API_KEYS"
$clearOld.Checked = $true
$clearOld.Location = New-Object System.Drawing.Point(26, 381)
$clearOld.Size = New-Object System.Drawing.Size(590, 24)
$form.Controls.Add($clearOld)

$tabs.Add_SelectedIndexChanged({
    $clearOld.Visible = ($tabs.SelectedTab.Tag -eq "OpenRouter")
})

$save = New-Object System.Windows.Forms.Button
$save.Text = "Зашифровать и сохранить"
$save.Location = New-Object System.Drawing.Point(405, 414)
$save.Size = New-Object System.Drawing.Size(220, 32)
$save.Add_Click({
    $providerId = [string]$tabs.SelectedTab.Tag
    $provider = $providerConfigs | Where-Object { $_.Id -eq $providerId } | Select-Object -First 1
    $keys = @($textBoxesByProvider[$providerId] | ForEach-Object { $_.Text.Trim() } | Where-Object { $_ })
    $keys = @($keys | Select-Object -Unique)

    if ($keys.Count -lt 1 -or $keys.Count -gt 5) {
        [System.Windows.Forms.MessageBox]::Show("Укажи от одного до пяти непустых ключей для выбранного провайдера.", "Проверка", "OK", "Warning") | Out-Null
        return
    }

    $secretPath = Join-Path $secretDirectory $provider.File
    $temporaryPath = $secretPath + ".tmp"
    $plainBytes = $null
    $encryptedBytes = $null

    try {
        New-Item -ItemType Directory -Force -Path $secretDirectory | Out-Null
        $plainBytes = [System.Text.Encoding]::UTF8.GetBytes(($keys -join [Environment]::NewLine))
        $encryptedBytes = [System.Security.Cryptography.ProtectedData]::Protect(
            $plainBytes, $null, [System.Security.Cryptography.DataProtectionScope]::CurrentUser)

        [System.IO.File]::WriteAllBytes($temporaryPath, $encryptedBytes)
        if (Test-Path $secretPath) {
            [System.IO.File]::Replace($temporaryPath, $secretPath, $null)
        } else {
            [System.IO.File]::Move($temporaryPath, $secretPath)
        }
        [System.IO.File]::SetAttributes($secretPath, [System.IO.FileAttributes]::Hidden)

        if ($providerId -eq "OpenRouter" -and $clearOld.Checked) {
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "User")
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "Process")
        }

        foreach ($box in $textBoxesByProvider[$providerId]) { $box.Clear() }
        [System.Windows.Forms.MessageBox]::Show(
            "$($provider.Title): ключи сохранены в отдельном локальном хранилище DPAPI." + [Environment]::NewLine + [Environment]::NewLine + "Перезапусти приложение после настройки провайдера.",
            "Готово", "OK", "Information") | Out-Null
    } catch {
        if (Test-Path $temporaryPath) { Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue }
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось сохранить хранилище. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    } finally {
        if ($plainBytes) { [Array]::Clear($plainBytes, 0, $plainBytes.Length) }
        if ($encryptedBytes) { [Array]::Clear($encryptedBytes, 0, $encryptedBytes.Length) }
    }
})
$form.Controls.Add($save)

$cancel = New-Object System.Windows.Forms.Button
$cancel.Text = "Закрыть"
$cancel.Location = New-Object System.Drawing.Point(310, 414)
$cancel.Size = New-Object System.Drawing.Size(88, 32)
$cancel.Add_Click({ $form.Close() })
$form.Controls.Add($cancel)

[void]$form.ShowDialog()
