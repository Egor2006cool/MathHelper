Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Security

$repoRoot = Split-Path -Parent $PSScriptRoot
$secretDirectory = Join-Path $repoRoot "App_Data\Secrets"

function Set-PrivateDirectoryAcl([string]$Path) {
    $currentSid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl = New-Object System.Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true, $false)
    $acl.SetOwner($currentSid)
    $inheritance = [System.Security.AccessControl.InheritanceFlags]::ContainerInherit -bor [System.Security.AccessControl.InheritanceFlags]::ObjectInherit
    foreach ($sid in @($currentSid)) {
        $rule = [System.Security.AccessControl.FileSystemAccessRule]::new(
            $sid,
            [System.Security.AccessControl.FileSystemRights]::FullControl,
            $inheritance,
            [System.Security.AccessControl.PropagationFlags]::None,
            [System.Security.AccessControl.AccessControlType]::Allow
        )
        [void]$acl.AddAccessRule($rule)
    }
    Set-Acl -LiteralPath $Path -AclObject $acl
}

function Set-PrivateFileAcl([string]$Path) {
    $currentSid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl = New-Object System.Security.AccessControl.FileSecurity
    $acl.SetAccessRuleProtection($true, $false)
    $acl.SetOwner($currentSid)
    foreach ($sid in @($currentSid)) {
        $rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
            $sid,
            [System.Security.AccessControl.FileSystemRights]::FullControl,
            [System.Security.AccessControl.AccessControlType]::Allow
        )
        [void]$acl.AddAccessRule($rule)
    }
    Set-Acl -LiteralPath $Path -AclObject $acl
}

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
$description.Text = "Введи до пяти ключей разных аккаунтов. Для Cloudflare укажи Account ID и API Token каждой учётной записи. DPAPI шифрует данные для текущей учётной записи Windows."
$description.Location = New-Object System.Drawing.Point(24, 51)
$description.Size = New-Object System.Drawing.Size(605, 42)
$form.Controls.Add($description)

$tabs = New-Object System.Windows.Forms.TabControl
$tabs.Location = New-Object System.Drawing.Point(22, 101)
$tabs.Size = New-Object System.Drawing.Size(605, 270)
$form.Controls.Add($tabs)

$providerConfigs = @(
    @{ Id = "openrouter"; Title = "OpenRouter"; File = "openrouter.keys.dpapi" },
    @{ Id = "zai"; Title = "Z.ai"; File = "zai.keys.dpapi" },
    @{ Id = "cloudflare"; Title = "Cloudflare"; File = "cloudflare.keys.dpapi" }
)
$textBoxesByProvider = @{}
$countLabelsByProvider = @{}

function Get-StoredProviderKeyCount([string]$ProviderId, [string]$FileName) {
    $path = Join-Path $secretDirectory $FileName
    if (-not (Test-Path -LiteralPath $path)) { return [pscustomobject]@{ Count = 0; State = "Хранилище пусто" } }
    $cipher = $null
    $plain = $null
    $entropy = $null
    try {
        if ((Get-Item -LiteralPath $path -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) { throw "Invalid protected file." }
        $cipher = [System.IO.File]::ReadAllBytes($path)
        $entropy = [System.Text.Encoding]::UTF8.GetBytes("TutorAiSystem|ProtectedApiKeyStore|v1|$ProviderId")
        $plain = [System.Security.Cryptography.ProtectedData]::Unprotect($cipher, $entropy, [System.Security.Cryptography.DataProtectionScope]::CurrentUser)
        $payload = [System.Text.UTF8Encoding]::new($false, $true).GetString($plain)
        $lines = @($payload -split "\\r?\\n" | Select-Object -Skip 1 | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        return [pscustomobject]@{ Count = $lines.Count; State = "Сохранено" }
    } catch {
        return [pscustomobject]@{ Count = $null; State = "Не удалось прочитать хранилище" }
    } finally {
        if ($cipher) { [Array]::Clear($cipher, 0, $cipher.Length) }
        if ($plain) { [Array]::Clear($plain, 0, $plain.Length) }
        if ($entropy) { [Array]::Clear($entropy, 0, $entropy.Length) }
        $payload = $null
    }
}

function Update-ProviderKeyCount([string]$ProviderId) {
    $provider = $providerConfigs | Where-Object { $_.Id -eq $ProviderId } | Select-Object -First 1
    if (-not $provider -or -not $countLabelsByProvider.ContainsKey($ProviderId)) { return }
    $result = Get-StoredProviderKeyCount -ProviderId $ProviderId -FileName $provider.File
    if ($null -eq $result.Count) {
        $countLabelsByProvider[$ProviderId].Text = "Сохранено ключей: неизвестно ($($result.State))"
    } else {
        $countLabelsByProvider[$ProviderId].Text = "Сохранено ключей: $($result.Count) из 5"
    }
}

foreach ($provider in $providerConfigs) {
    $page = New-Object System.Windows.Forms.TabPage
    $page.Text = $provider.Title
    $page.Tag = $provider.Id
    [void]$tabs.TabPages.Add($page)

    $providerBoxes = @()
    for ($i = 0; $i -lt 5; $i++) {
        $label = New-Object System.Windows.Forms.Label
        $label.Text = "Аккаунт $($i + 1)"
        $label.Location = New-Object System.Drawing.Point(18, (22 + $i * 43))
        $label.Size = New-Object System.Drawing.Size(90, 24)
        $page.Controls.Add($label)

        if ($provider.Id -eq "cloudflare") {
            if ($i -eq 0) {
                $accountHeader = New-Object System.Windows.Forms.Label
                $accountHeader.Text = "Account ID"
                $accountHeader.Location = New-Object System.Drawing.Point(112, 2)
                $accountHeader.Size = New-Object System.Drawing.Size(190, 16)
                $page.Controls.Add($accountHeader)
                $tokenHeader = New-Object System.Windows.Forms.Label
                $tokenHeader.Text = "API Token"
                $tokenHeader.Location = New-Object System.Drawing.Point(310, 2)
                $tokenHeader.Size = New-Object System.Drawing.Size(257, 16)
                $page.Controls.Add($tokenHeader)
            }
            $accountBox = New-Object System.Windows.Forms.TextBox
            $accountBox.Location = New-Object System.Drawing.Point(112, (18 + $i * 43))
            $accountBox.Size = New-Object System.Drawing.Size(190, 26)
            $accountBox.MaxLength = 32
            $page.Controls.Add($accountBox)

            $tokenBox = New-Object System.Windows.Forms.TextBox
            $tokenBox.Location = New-Object System.Drawing.Point(310, (18 + $i * 43))
            $tokenBox.Size = New-Object System.Drawing.Size(257, 26)
            $tokenBox.UseSystemPasswordChar = $true
            $page.Controls.Add($tokenBox)
            $providerBoxes += [pscustomobject]@{ AccountBox = $accountBox; TokenBox = $tokenBox }
        } else {
            $box = New-Object System.Windows.Forms.TextBox
            $box.Location = New-Object System.Drawing.Point(112, (18 + $i * 43))
            $box.Size = New-Object System.Drawing.Size(455, 26)
            $box.UseSystemPasswordChar = $true
            $page.Controls.Add($box)
            $providerBoxes += $box
        }
    }
    $textBoxesByProvider[$provider.Id] = $providerBoxes

    $countLabel = New-Object System.Windows.Forms.Label
    $countLabel.Text = "Сохранено ключей: проверка..."
    $countLabel.Location = New-Object System.Drawing.Point(18, 230)
    $countLabel.Size = New-Object System.Drawing.Size(540, 22)
    $countLabel.Font = New-Object System.Drawing.Font("Segoe UI", 9, [System.Drawing.FontStyle]::Bold)
    $page.Controls.Add($countLabel)
    $countLabelsByProvider[$provider.Id] = $countLabel
}

foreach ($provider in $providerConfigs) { Update-ProviderKeyCount -ProviderId $provider.Id }

function Clear-ProviderInputs([string]$ProviderId) {
    foreach ($entry in $textBoxesByProvider[$ProviderId]) {
        if ($entry -is [System.Windows.Forms.TextBox]) {
            $entry.Clear()
        } else {
            $entry.AccountBox.Clear()
            $entry.TokenBox.Clear()
        }
    }
}

$clearOld = New-Object System.Windows.Forms.CheckBox
$clearOld.Text = "Очистить старую пользовательскую переменную OPENROUTER_API_KEYS"
$clearOld.Checked = $true
$clearOld.Location = New-Object System.Drawing.Point(26, 381)
$clearOld.Size = New-Object System.Drawing.Size(590, 24)
$form.Controls.Add($clearOld)

$tabs.Add_SelectedIndexChanged({
    $clearOld.Visible = ($tabs.SelectedTab.Tag -eq "openrouter")
    Update-ProviderKeyCount -ProviderId ([string]$tabs.SelectedTab.Tag)
})

$save = New-Object System.Windows.Forms.Button
$save.Text = "Зашифровать и сохранить"
$save.Location = New-Object System.Drawing.Point(405, 414)
$save.Size = New-Object System.Drawing.Size(220, 32)
$save.Add_Click({
    $providerId = [string]$tabs.SelectedTab.Tag
    $provider = $providerConfigs | Where-Object { $_.Id -eq $providerId } | Select-Object -First 1
    if ($providerId -eq "cloudflare") {
        $keys = @()
        foreach ($row in $textBoxesByProvider[$providerId]) {
            $accountId = $row.AccountBox.Text.Trim()
            $token = $row.TokenBox.Text.Trim()
            if ([string]::IsNullOrWhiteSpace($accountId) -and [string]::IsNullOrWhiteSpace($token)) { continue }
            if ($accountId -notmatch '^[a-fA-F0-9]{32}$' -or [string]::IsNullOrWhiteSpace($token)) {
                [System.Windows.Forms.MessageBox]::Show("Для каждого Cloudflare API Token укажи соответствующий 32-символьный Account ID.", "Проверка", "OK", "Warning") | Out-Null
                return
            }
            $keys += ($accountId.ToLowerInvariant() + "|" + $token)
        }
    } else {
        $keys = @($textBoxesByProvider[$providerId] | ForEach-Object { $_.Text.Trim() } | Where-Object { $_ })
    }
    $keys = @($keys | Select-Object -Unique)

    if ($keys.Count -lt 1 -or $keys.Count -gt 5) {
        [System.Windows.Forms.MessageBox]::Show("Укажи от одного до пяти непустых ключей для выбранного провайдера.", "Проверка", "OK", "Warning") | Out-Null
        return
    }
    foreach ($key in $keys) {
        if ($key.Length -gt 8192 -or $key.Contains("`r") -or $key.Contains("`n")) {
            [System.Windows.Forms.MessageBox]::Show("Один из ключей имеет недопустимый формат.", "Проверка", "OK", "Warning") | Out-Null
            return
        }
    }

    $secretPath = Join-Path $secretDirectory $provider.File
    $temporaryPath = $secretPath + "." + [Guid]::NewGuid().ToString("N") + ".tmp"
    $plainBytes = $null
    $entropy = $null
    $encryptedBytes = $null
    $stream = $null

    try {
        if (Test-Path -LiteralPath $secretDirectory) {
            if ((Get-Item -LiteralPath $secretDirectory -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
                throw "Invalid protected directory."
            }
        } else {
            New-Item -ItemType Directory -Force -Path $secretDirectory | Out-Null
        }
        Set-PrivateDirectoryAcl -Path $secretDirectory
        $directoryItem = Get-Item -LiteralPath $secretDirectory -Force
        $directoryItem.Attributes = $directoryItem.Attributes -bor [System.IO.FileAttributes]::Hidden

        if (Test-Path -LiteralPath $secretPath) {
            if ((Get-Item -LiteralPath $secretPath -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
                throw "Invalid protected file."
            }
        }

        $payload = "TUTORAI-PROTECTED-KEYS|1|$providerId" + "`n" + ($keys -join [Environment]::NewLine)
        $plainBytes = [System.Text.UTF8Encoding]::new($false).GetBytes($payload)
        $entropy = [System.Text.Encoding]::UTF8.GetBytes("TutorAiSystem|ProtectedApiKeyStore|v1|$providerId")
        $encryptedBytes = [System.Security.Cryptography.ProtectedData]::Protect(
            $plainBytes, $entropy, [System.Security.Cryptography.DataProtectionScope]::CurrentUser)

        $stream = [System.IO.FileStream]::new(
            $temporaryPath,
            [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::None,
            4096,
            [System.IO.FileOptions]::WriteThrough
        )
        $stream.Write($encryptedBytes, 0, $encryptedBytes.Length)
        $stream.Flush($true)
        $stream.Dispose()
        $stream = $null

        Set-PrivateFileAcl -Path $temporaryPath
        if (Test-Path -LiteralPath $secretPath) {
            [System.IO.File]::Replace($temporaryPath, $secretPath, $null)
        } else {
            [System.IO.File]::Move($temporaryPath, $secretPath)
        }
        Set-PrivateFileAcl -Path $secretPath
        [System.IO.File]::SetAttributes($secretPath, [System.IO.File]::GetAttributes($secretPath) -bor [System.IO.FileAttributes]::Hidden)

        if ($providerId -eq "openrouter" -and $clearOld.Checked) {
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "User")
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "Process")
        }

        Clear-ProviderInputs -ProviderId $providerId
        Update-ProviderKeyCount -ProviderId $providerId
        [System.Windows.Forms.MessageBox]::Show(
            "$($provider.Title): ключи сохранены в DPAPI-хранилище с ограниченными NTFS-разрешениями." + [Environment]::NewLine + [Environment]::NewLine + "Перезапусти приложение после изменения ключей.",
            "Готово", "OK", "Information") | Out-Null
        $keys = @()
        $payload = $null
    } catch {
        if ($stream) { $stream.Dispose() }
        if (Test-Path -LiteralPath $temporaryPath) { Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue }
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось сохранить хранилище. Проверь права доступа к папке проекта. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    } finally {
        if ($plainBytes) { [Array]::Clear($plainBytes, 0, $plainBytes.Length) }
        if ($entropy) { [Array]::Clear($entropy, 0, $entropy.Length) }
        if ($encryptedBytes) { [Array]::Clear($encryptedBytes, 0, $encryptedBytes.Length) }
        Clear-ProviderInputs -ProviderId $providerId
        $keys = @()
        $key = $null
        $payload = $null
    }
})
$form.Controls.Add($save)

$clearStored = New-Object System.Windows.Forms.Button
$clearStored.Text = "Удалить сохранённые ключи"
$clearStored.Location = New-Object System.Drawing.Point(22, 414)
$clearStored.Size = New-Object System.Drawing.Size(220, 32)
$clearStored.Add_Click({
    $providerId = [string]$tabs.SelectedTab.Tag
    $provider = $providerConfigs | Where-Object { $_.Id -eq $providerId } | Select-Object -First 1
    $secretPath = Join-Path $secretDirectory $provider.File

    if (-not (Test-Path -LiteralPath $secretPath)) {
        [System.Windows.Forms.MessageBox]::Show(
            "Для $($provider.Title) сохранённых ключей нет.",
            "Хранилище пусто", "OK", "Information") | Out-Null
        return
    }

    $confirmation = [System.Windows.Forms.MessageBox]::Show(
        "Удалить все сохранённые ключи $($provider.Title) с этого компьютера? Это действие нельзя отменить.",
        "Подтверждение удаления", "YesNo", "Warning")
    if ($confirmation -ne [System.Windows.Forms.DialogResult]::Yes) { return }

    try {
        if ((Get-Item -LiteralPath $secretPath -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
            throw "Invalid protected file."
        }
        [System.IO.File]::Delete($secretPath)
        Clear-ProviderInputs -ProviderId $providerId
        Update-ProviderKeyCount -ProviderId $providerId
        [System.Windows.Forms.MessageBox]::Show(
            "Зашифрованное хранилище $($provider.Title) удалено. Старые ключи больше не будут загружаться из этого файла.",
            "Ключи удалены", "OK", "Information") | Out-Null
    } catch {
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось удалить хранилище. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    }
})
$form.Controls.Add($clearStored)

$cancel = New-Object System.Windows.Forms.Button
$cancel.Text = "Закрыть"
$cancel.Location = New-Object System.Drawing.Point(310, 414)
$cancel.Size = New-Object System.Drawing.Size(88, 32)
$cancel.Add_Click({ $form.Close() })
$form.Controls.Add($cancel)

$form.Add_FormClosing({
    foreach ($providerKey in $textBoxesByProvider.Keys) {
        Clear-ProviderInputs -ProviderId $providerKey
    }
})

[void]$form.ShowDialog()
 -or [string]::IsNullOrWhiteSpace($token)) {
                [System.Windows.Forms.MessageBox]::Show("Для каждого Cloudflare API Token укажи соответствующий 32-символьный Account ID.", "Проверка", "OK", "Warning") | Out-Null
                return
            }
            $keys += ($accountId.ToLowerInvariant() + "|" + $token)
        }
    } else {
        $keys = @($textBoxesByProvider[$providerId] | ForEach-Object { $_.Text.Trim() } | Where-Object { $_ })
    }
    $keys = @($keys | Select-Object -Unique)

    if ($keys.Count -lt 1 -or $keys.Count -gt 5) {
        [System.Windows.Forms.MessageBox]::Show("Укажи от одного до пяти непустых ключей для выбранного провайдера.", "Проверка", "OK", "Warning") | Out-Null
        return
    }
    foreach ($key in $keys) {
        if ($key.Length -gt 8192 -or $key.Contains("`r") -or $key.Contains("`n")) {
            [System.Windows.Forms.MessageBox]::Show("Один из ключей имеет недопустимый формат.", "Проверка", "OK", "Warning") | Out-Null
            return
        }
    }

    $secretPath = Join-Path $secretDirectory $provider.File
    $temporaryPath = $secretPath + "." + [Guid]::NewGuid().ToString("N") + ".tmp"
    $plainBytes = $null
    $entropy = $null
    $encryptedBytes = $null
    $stream = $null

    try {
        if (Test-Path -LiteralPath $secretDirectory) {
            if ((Get-Item -LiteralPath $secretDirectory -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
                throw "Invalid protected directory."
            }
        } else {
            New-Item -ItemType Directory -Force -Path $secretDirectory | Out-Null
        }
        Set-PrivateDirectoryAcl -Path $secretDirectory
        $directoryItem = Get-Item -LiteralPath $secretDirectory -Force
        $directoryItem.Attributes = $directoryItem.Attributes -bor [System.IO.FileAttributes]::Hidden

        if (Test-Path -LiteralPath $secretPath) {
            if ((Get-Item -LiteralPath $secretPath -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
                throw "Invalid protected file."
            }
        }

        $payload = "TUTORAI-PROTECTED-KEYS|1|$providerId" + "`n" + ($keys -join [Environment]::NewLine)
        $plainBytes = [System.Text.UTF8Encoding]::new($false).GetBytes($payload)
        $entropy = [System.Text.Encoding]::UTF8.GetBytes("TutorAiSystem|ProtectedApiKeyStore|v1|$providerId")
        $encryptedBytes = [System.Security.Cryptography.ProtectedData]::Protect(
            $plainBytes, $entropy, [System.Security.Cryptography.DataProtectionScope]::CurrentUser)

        $stream = [System.IO.FileStream]::new(
            $temporaryPath,
            [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::None,
            4096,
            [System.IO.FileOptions]::WriteThrough
        )
        $stream.Write($encryptedBytes, 0, $encryptedBytes.Length)
        $stream.Flush($true)
        $stream.Dispose()
        $stream = $null

        Set-PrivateFileAcl -Path $temporaryPath
        if (Test-Path -LiteralPath $secretPath) {
            [System.IO.File]::Replace($temporaryPath, $secretPath, $null)
        } else {
            [System.IO.File]::Move($temporaryPath, $secretPath)
        }
        Set-PrivateFileAcl -Path $secretPath
        [System.IO.File]::SetAttributes($secretPath, [System.IO.File]::GetAttributes($secretPath) -bor [System.IO.FileAttributes]::Hidden)

        if ($providerId -eq "openrouter" -and $clearOld.Checked) {
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "User")
            [Environment]::SetEnvironmentVariable("OPENROUTER_API_KEYS", $null, "Process")
        }

        Clear-ProviderInputs -ProviderId $providerId
        [System.Windows.Forms.MessageBox]::Show(
            "$($provider.Title): ключи сохранены в DPAPI-хранилище с ограниченными NTFS-разрешениями." + [Environment]::NewLine + [Environment]::NewLine + "Перезапусти приложение после изменения ключей.",
            "Готово", "OK", "Information") | Out-Null
        $keys = @()
        $payload = $null
    } catch {
        if ($stream) { $stream.Dispose() }
        if (Test-Path -LiteralPath $temporaryPath) { Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue }
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось сохранить хранилище. Проверь права доступа к папке проекта. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    } finally {
        if ($plainBytes) { [Array]::Clear($plainBytes, 0, $plainBytes.Length) }
        if ($entropy) { [Array]::Clear($entropy, 0, $entropy.Length) }
        if ($encryptedBytes) { [Array]::Clear($encryptedBytes, 0, $encryptedBytes.Length) }
        Clear-ProviderInputs -ProviderId $providerId
        $keys = @()
        $key = $null
        $payload = $null
    }
})
$form.Controls.Add($save)

$clearStored = New-Object System.Windows.Forms.Button
$clearStored.Text = "Удалить сохранённые ключи"
$clearStored.Location = New-Object System.Drawing.Point(22, 414)
$clearStored.Size = New-Object System.Drawing.Size(220, 32)
$clearStored.Add_Click({
    $providerId = [string]$tabs.SelectedTab.Tag
    $provider = $providerConfigs | Where-Object { $_.Id -eq $providerId } | Select-Object -First 1
    $secretPath = Join-Path $secretDirectory $provider.File

    if (-not (Test-Path -LiteralPath $secretPath)) {
        [System.Windows.Forms.MessageBox]::Show(
            "Для $($provider.Title) сохранённых ключей нет.",
            "Хранилище пусто", "OK", "Information") | Out-Null
        return
    }

    $confirmation = [System.Windows.Forms.MessageBox]::Show(
        "Удалить все сохранённые ключи $($provider.Title) с этого компьютера? Это действие нельзя отменить.",
        "Подтверждение удаления", "YesNo", "Warning")
    if ($confirmation -ne [System.Windows.Forms.DialogResult]::Yes) { return }

    try {
        if ((Get-Item -LiteralPath $secretPath -Force).Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
            throw "Invalid protected file."
        }
        [System.IO.File]::Delete($secretPath)
        Clear-ProviderInputs -ProviderId $providerId
        [System.Windows.Forms.MessageBox]::Show(
            "Зашифрованное хранилище $($provider.Title) удалено. Старые ключи больше не будут загружаться из этого файла.",
            "Ключи удалены", "OK", "Information") | Out-Null
    } catch {
        [System.Windows.Forms.MessageBox]::Show(
            "Не удалось удалить хранилище. Тип ошибки: " + $_.Exception.GetType().Name,
            "Ошибка", "OK", "Error") | Out-Null
    }
})
$form.Controls.Add($clearStored)

$cancel = New-Object System.Windows.Forms.Button
$cancel.Text = "Закрыть"
$cancel.Location = New-Object System.Drawing.Point(310, 414)
$cancel.Size = New-Object System.Drawing.Size(88, 32)
$cancel.Add_Click({ $form.Close() })
$form.Controls.Add($cancel)

$form.Add_FormClosing({
    foreach ($providerKey in $textBoxesByProvider.Keys) {
        Clear-ProviderInputs -ProviderId $providerKey
    }
})

[void]$form.ShowDialog()
