Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Security

$repoRoot = Split-Path -Parent $PSScriptRoot
$secretDirectory = Join-Path $repoRoot "App_Data\Secrets"
$secretPath = Join-Path $secretDirectory "openrouter.keys.dpapi"

$form = New-Object System.Windows.Forms.Form
$form.Text = "TutorAiSystem - управление ключами OpenRouter"
$form.Size = New-Object System.Drawing.Size(620, 430)
$form.StartPosition = "CenterScreen"
$form.FormBorderStyle = "FixedDialog"
$form.MaximizeBox = $false
$form.MinimizeBox = $false
$form.Font = New-Object System.Drawing.Font("Segoe UI", 9)

$heading = New-Object System.Windows.Forms.Label
$heading.Text = "Локальное защищённое хранилище"
$heading.Location = New-Object System.Drawing.Point(22, 18)
$heading.Size = New-Object System.Drawing.Size(560, 28)
$heading.Font = New-Object System.Drawing.Font("Segoe UI", 13, [System.Drawing.FontStyle]::Bold)
$form.Controls.Add($heading)

$description = New-Object System.Windows.Forms.Label
$description.Text = "Вставь новые ключи в отдельные поля. После сохранения Windows зашифрует их DPAPI. Значения не попадут в Git."
$description.Location = New-Object System.Drawing.Point(24, 55)
$description.Size = New-Object System.Drawing.Size(555, 42)
$form.Controls.Add($description)

$textBoxes = @()
for ($i = 0; $i -lt 5; $i++) {
    $label = New-Object System.Windows.Forms.Label
    $label.Text = "Аккаунт $($i + 1)"
    $label.Location = New-Object System.Drawing.Point(26, (112 + $i * 43))
    $label.Size = New-Object System.Drawing.Size(90, 24)
    $form.Controls.Add($label)

    $box = New-Object System.Windows.Forms.TextBox
    $box.Location = New-Object System.Drawing.Point(120, (108 + $i * 43))
    $box.Size = New-Object System.Drawing.Size(455, 26)
    $box.UseSystemPasswordChar = $true
    $form.Controls.Add($box)
    $textBoxes += $box
}

$clearOld = New-Object System.Windows.Forms.CheckBox
$clearOld.Text = "Очистить старую пользовательскую переменную OPENROUTER_API_KEYS"
$clearOld.Checked = $true
$clearOld.Location = New-Object System.Drawing.Point(26, 333)
$clearOld.Size = New-Object System.Drawing.Size(550, 24)
$form.Controls.Add($clearOld)

$save = New-Object System.Windows.Forms.Button
$save.Text = "Зашифровать и сохранить"
$save.Location = New-Object System.Drawing.Point(390, 385)
$save.Size = New-Object System.Drawing.Size(185, 32)
$save.Add_Click({
    $keys = @($textBoxes | ForEach-Object { $_.Text.Trim() } | Where-Object { $_ })
    $keys = @($keys | Select-Object -Unique)
    if ($keys.Count -lt 1 -or $keys.Count -gt 5) {
        [System.Windows.Forms.MessageBox]::Show("Укажи от одного до пяти непустых ключей.", "Проверка", "OK", "Warning") | Out-Null
        return
    }
    try {
        New-Item -ItemType Directory -Force -Path $secretDirectory | Out-Null
        $plainBytes = [System.Text.Encoding]::UTF8.GetBytes(($keys -join [Environment]::NewLine))
        try {
            $encryptedBytes = [System.Security.Cryptography.ProtectedData]::Protect(
                $plainBytes, $null, [System.Security.Cryptography.DataProtectionScope]::CurrentUser)
        } finally {
            [Array]::Clear($plainBytes, 0, $plainBytes.Length)
        }
        $temporaryPath = $secretPath + ".tmp"
        [System.IO.File]::WriteAllBytes($temporaryPath, $encryptedBytes)
        if (Test-Path $secretPath) {
            [System.IO.File]::Replace($temporaryPath, $secretPath, $null)
        } else {
            [System.IO.File]::Move($temporaryPath, $secretPath)
        }
        [System.IO.File]::SetAttributes($secretPath, [System.IO.FileAttributes]::Hidden)

        if ($clearOld.Checked) {
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "User")
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "Process")
        }
        foreach ($box in $textBoxes) { $box.Clear() }
        [System.Windows.Forms.MessageBox]::Show(
            "Ключи сохранены в локальном зашифрованном хранилище." + [Environment]::NewLine + [Environment]::NewLine + "Закрой приложение и запусти его заново через Visual Studio (F5).",
            "Готово", "OK", "Information") | Out-Null
        $form.Close()
    } catch {
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось сохранить хранилище. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    }
})
$form.Controls.Add($save)

$cancel = New-Object System.Windows.Forms.Button
$cancel.Text = "Отмена"
$cancel.Location = New-Object System.Drawing.Point(292, 385)
$cancel.Size = New-Object System.Drawing.Size(88, 32)
$cancel.Add_Click({ $form.Close() })
$form.Controls.Add($cancel)

[void]$form.ShowDialog()
