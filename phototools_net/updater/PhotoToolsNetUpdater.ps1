#requires -Version 5.1
# ==============================================================================
# PhotoToolsNetUpdater.ps1
# PhotoTools VB.NET版 自動更新・ビルド・ClickOnce発行・導入ツール (WinForms GUI)
# - ローカルダウンロードフォルダからの最新 PhotoTools_Net*.zip 自動検出
# - GitHub リポジトリからの最新ブランチZIP自動ダウンロード (公開 / PAT非公開対応)
# - ZIP階層自動判定 (PhotoTools.sln / src\PhotoTools.App\PhotoTools.App.vbproj)
# - 更新前自動バックアップ (backup\YYYYMMDD_HHMMSS、直近5世代保持)
# - backup / publish / .vs / bin / obj / *.user / updater_settings_net.json 完全保護
# - Unblock-File 自動実行 & 不要ソースファイル確認削除ダイアログ
# - Visual Studio 2026 / 2022 MSBuild 自動検出 (vswhere.exe)
# - dotnet restore -> MSBuild ClickOnce発行 -> setup.exe 自動起動まで一括実行
# ==============================================================================
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.Windows.Forms.Application]::EnableVisualStyles()

$Script:ScriptDir = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($Script:ScriptDir)) {
    if ($null -ne $MyInvocation.MyCommand -and -not [string]::IsNullOrWhiteSpace($MyInvocation.MyCommand.Path)) {
        $Script:ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    } else {
        $Script:ScriptDir = (Get-Location).Path
    }
}
$Script:SettingsPath = Join-Path $Script:ScriptDir 'updater_settings_net.json'
$Script:ErrorLogPath = Join-Path $Script:ScriptDir 'updater_error.log'
$Script:Utf8Bom = New-Object System.Text.UTF8Encoding($true)
$Script:IsBusy = $false
$Script:AutoMigratedFromClickOnce = $false

function Write-Utf8BomText {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Content
    )
    $parent = Split-Path -Parent $Path
    if (-not [string]::IsNullOrWhiteSpace($parent) -and -not (Test-Path -LiteralPath $parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }
    $normalized = ($Content -replace "`r`n", "`n" -replace "`r", "`n") -replace "`n", "`r`n"
    [System.IO.File]::WriteAllText($Path, $normalized, $Script:Utf8Bom)
}

function Get-DefaultNetTargetDir {
    $parentDir = Split-Path -Parent $Script:ScriptDir
    if (-not [string]::IsNullOrWhiteSpace($parentDir)) {
        if (Test-Path -LiteralPath (Join-Path $parentDir 'PhotoTools.sln')) {
            return $parentDir
        }
    }
    if (Test-Path -LiteralPath (Join-Path $Script:ScriptDir 'PhotoTools.sln')) {
        return $Script:ScriptDir
    }
    return 'D:\PhotoTools_Net'
}

function Get-DefaultDownloadDir {
    $dl = Join-Path $env:USERPROFILE 'Downloads'
    if (Test-Path -LiteralPath $dl) { return $dl }
    return $env:USERPROFILE
}

function Load-NetUpdaterSettings {
    $defaults = [ordered]@{
        DownloadDir           = Get-DefaultDownloadDir
        BaseFileName          = 'PhotoTools_Net*.zip'
        TargetDir             = Get-DefaultNetTargetDir
        GitHubRepo            = ''
        GitHubBranch          = 'main'
        EnableBackup          = $true
        KeepBackupCount       = 5
        AutoUnblock           = $true
        ConfirmDeleteObsolete = $true
        AutoBuildPublish           = $true
        PublishMode                = 'Installer'
        PublishApp                 = $true
        PublishGigaFile            = $false
        PublishLegacyScanner       = $false
        AutoRunSetup               = $true
        RunTestsAfterUpdate        = $false
        MigratedToSingleFileExeV1  = $false
    }
    if (-not (Test-Path -LiteralPath $Script:SettingsPath)) {
        $defaults['MigratedToSingleFileExeV1'] = $true
        return [PSCustomObject]$defaults
    }
    try {
        $raw = ([System.IO.File]::ReadAllText($Script:SettingsPath, [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
        $loaded = $raw | ConvertFrom-Json
        if ($null -ne $loaded) {
            foreach ($key in @($defaults.Keys)) {
                $prop = $loaded.PSObject.Properties[$key]
                if ($null -ne $prop -and $null -ne $prop.Value) {
                    $defaults[$key] = $prop.Value
                }
            }
        }
        $loadedBase = ([string]$defaults['BaseFileName']).Trim()
        if ([string]::IsNullOrWhiteSpace($loadedBase)) {
            $defaults['BaseFileName'] = 'PhotoTools_Net*.zip'
        }
        # 旧ClickOnce既定時代に保存された updater_settings_net.json を1回だけ単一EXE (D:\PhotoTools) へ自動移行
        if (-not [bool]$defaults['MigratedToSingleFileExeV1']) {
            if (([string]$defaults['PublishMode']) -eq 'ClickOnce') {
                $defaults['PublishMode'] = 'Installer'
                $Script:AutoMigratedFromClickOnce = $true
            }
            $defaults['MigratedToSingleFileExeV1'] = $true
            try { Save-NetUpdaterSettings -SettingsObj ([PSCustomObject]$defaults) } catch { }
        }
    } catch { }
    return [PSCustomObject]$defaults
}

function Save-NetUpdaterSettings {
    param([Parameter(Mandatory = $true)]$SettingsObj)
    $json = $SettingsObj | ConvertTo-Json -Depth 4
    Write-Utf8BomText -Path $Script:SettingsPath -Content $json
}

function Get-BaseStemFromInput {
    param([string]$InputName)
    $s = if ($null -eq $InputName) { '' } else { $InputName.Trim() }
    if ([string]::IsNullOrWhiteSpace($s)) { return 'PhotoTools_Net*' }
    if ($s -match '(?i)\.zip$') { $s = $s.Substring(0, $s.Length - 4) }
    $s = ($s -replace '\s*\(\d+\)\s*$', '').Trim()
    if ([string]::IsNullOrWhiteSpace($s)) { return 'PhotoTools_Net*' }
    return $s
}

function Find-MatchingNetZipFiles {
    param(
        [Parameter(Mandatory = $true)][string]$DownloadDir,
        [string]$BaseFileName = 'PhotoTools_Net*.zip'
    )
    if ([string]::IsNullOrWhiteSpace($DownloadDir) -or -not (Test-Path -LiteralPath $DownloadDir)) {
        return @()
    }
    $stem = Get-BaseStemFromInput -InputName $BaseFileName
    if (-not $stem.Contains('*')) { $stem = $stem + '*' }
    $escaped = [regex]::Escape($stem) -replace '\\\*', '.*'
    $pattern = '(?i)^' + $escaped + '\.zip$'

    $allZips = @(Get-ChildItem -LiteralPath $DownloadDir -File -Filter '*.zip' -ErrorAction SilentlyContinue)
    $matched = New-Object System.Collections.ArrayList
    foreach ($f in $allZips) {
        if ($f.Name -match $pattern) {
            [void]$matched.Add($f)
        }
    }
    if ($matched.Count -eq 0) { return @() }

    $sorted = @($matched | Sort-Object -Property @(
        @{ Expression = { [Math]::Max($_.LastWriteTimeUtc.Ticks, $_.CreationTimeUtc.Ticks) }; Descending = $true },
        @{ Expression = { $_.LastWriteTimeUtc.Ticks }; Descending = $true },
        @{ Expression = { $_.CreationTimeUtc.Ticks }; Descending = $true },
        @{ Expression = { if ($_.BaseName -match '\((\d+)\)\s*$') { [int]$Matches[1] } else { 0 } }; Descending = $true },
        @{ Expression = { $_.Name }; Descending = $true }
    ))
    return $sorted
}

function Parse-GitHubRepoSpec {
    param([string]$RepoInput)
    $raw = if ($null -eq $RepoInput) { '' } else { $RepoInput.Trim() }
    if ([string]::IsNullOrWhiteSpace($raw)) { return $null }
    if ($raw -match '(?i)^https?://github\.com/([^/\s]+)/([^/\s]+)') {
        return [PSCustomObject]@{ Owner = $Matches[1]; Repo = ($Matches[2] -replace '(?i)\.git$', '') }
    }
    if ($raw -match '^([^/\s]+)/([^/\s]+)$') {
        return [PSCustomObject]@{ Owner = $Matches[1]; Repo = ($Matches[2] -replace '(?i)\.git$', '') }
    }
    return $null
}

function Get-UniqueDownloadFilePath {
    param(
        [Parameter(Mandatory = $true)][string]$DownloadDir,
        [Parameter(Mandatory = $true)][string]$BaseStem
    )
    $safeStem = ($BaseStem -replace '[\\/:*?"<>|]', '_').Trim()
    if ([string]::IsNullOrWhiteSpace($safeStem)) { $safeStem = 'PhotoTools_Net' }
    $candidate = Join-Path $DownloadDir ($safeStem + '.zip')
    if (-not (Test-Path -LiteralPath $candidate)) { return $candidate }
    for ($i = 1; $i -le 999; $i++) {
        $candidate = Join-Path $DownloadDir ("{0} ({1}).zip" -f $safeStem, $i)
        if (-not (Test-Path -LiteralPath $candidate)) { return $candidate }
    }
    return Join-Path $DownloadDir ("{0}_{1}.zip" -f $safeStem, (Get-Date -Format 'yyyyMMdd_HHmmss'))
}

function Invoke-GitHubZipDownload {
    param(
        [Parameter(Mandatory = $true)][string]$RepoInput,
        [string]$Branch = 'main',
        [string]$Token = '',
        [Parameter(Mandatory = $true)][string]$DownloadDir,
        [scriptblock]$LogCallback
    )
    $parsed = Parse-GitHubRepoSpec -RepoInput $RepoInput
    if ($null -eq $parsed) {
        throw "GitHubリポジトリの形式が正しくありません。「https://github.com/owner/repo」または「owner/repo」形式で指定してください。"
    }
    $br = if ([string]::IsNullOrWhiteSpace($Branch)) { 'main' } else { $Branch.Trim() }
    if (-not (Test-Path -LiteralPath $DownloadDir)) {
        New-Item -ItemType Directory -Path $DownloadDir -Force | Out-Null
    }
    $stem = "PhotoTools_Net_{0}_{1}" -f $parsed.Repo, $br
    $destZip = Get-UniqueDownloadFilePath -DownloadDir $DownloadDir -BaseStem $stem

    try {
        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor [System.Net.SecurityProtocolType]::Tls12
    } catch { }

    $headers = @{ 'User-Agent' = 'PhotoToolsNetUpdater/1.0' }
    if (-not [string]::IsNullOrWhiteSpace($Token)) {
        $url = "https://api.github.com/repos/{0}/{1}/zipball/{2}" -f $parsed.Owner, $parsed.Repo, [Uri]::EscapeDataString($br)
        $headers['Authorization'] = "Bearer $($Token.Trim())"
        $headers['Accept'] = 'application/vnd.github+json'
    } else {
        $url = "https://github.com/{0}/{1}/archive/refs/heads/{2}.zip" -f $parsed.Owner, $parsed.Repo, [Uri]::EscapeDataString($br)
    }

    if ($null -ne $LogCallback) {
        & $LogCallback ("GitHubから取得開始: {0}/{1} (ブランチ: {2})" -f $parsed.Owner, $parsed.Repo, $br)
        & $LogCallback ("保存先: {0}" -f $destZip)
    }

    try {
        Invoke-WebRequest -Uri $url -Headers $headers -OutFile $destZip -UseBasicParsing -MaximumRedirection 10
    } catch {
        if (Test-Path -LiteralPath $destZip) { Remove-Item -LiteralPath $destZip -Force -ErrorAction SilentlyContinue }
        throw "GitHubからのダウンロードに失敗しました。URL・ブランチ・トークン(PAT)をご確認ください。`r`n詳細: $($_.Exception.Message)"
    }

    $bytes = [System.IO.File]::ReadAllBytes($destZip)
    if ($bytes.Length -lt 22 -or $bytes[0] -ne 0x50 -or $bytes[1] -ne 0x4B) {
        Remove-Item -LiteralPath $destZip -Force -ErrorAction SilentlyContinue
        throw "ダウンロードされたファイルが有効なZIP形式ではありません。"
    }
    try { Unblock-File -LiteralPath $destZip -ErrorAction SilentlyContinue } catch { }
    return $destZip
}

function Resolve-NetPackageRootInExtractedDir {
    param([Parameter(Mandatory = $true)][string]$ExtractDir)

    if (Test-Path -LiteralPath (Join-Path $ExtractDir 'PhotoTools.sln')) {
        return [PSCustomObject]@{ RootPath = $ExtractDir; Confidence = 'Exact'; Reason = 'ZIP直下に PhotoTools.sln を検出' }
    }

    $slnHits = @(Get-ChildItem -LiteralPath $ExtractDir -Recurse -File -Filter 'PhotoTools.sln' -ErrorAction SilentlyContinue |
        Sort-Object { $_.FullName.Length })
    if ($slnHits.Count -gt 0) {
        $root = $slnHits[0].DirectoryName
        return [PSCustomObject]@{ RootPath = $root; Confidence = 'Exact'; Reason = "サブフォルダ内で PhotoTools.sln を検出 ($root)" }
    }

    $appHits = @(Get-ChildItem -LiteralPath $ExtractDir -Recurse -File -Filter 'PhotoTools.App.vbproj' -ErrorAction SilentlyContinue |
        Sort-Object { $_.FullName.Length })
    if ($appHits.Count -gt 0) {
        $appDir = $appHits[0].DirectoryName
        $srcDir = Split-Path -Parent $appDir
        if ((Split-Path -Leaf $srcDir) -ieq 'src') {
            $root = Split-Path -Parent $srcDir
            return [PSCustomObject]@{ RootPath = $root; Confidence = 'High'; Reason = "src\PhotoTools.App からルートを推定 ($root)" }
        }
    }

    $topFiles = @(Get-ChildItem -LiteralPath $ExtractDir -File -ErrorAction SilentlyContinue)
    $topDirs = @(Get-ChildItem -LiteralPath $ExtractDir -Directory -ErrorAction SilentlyContinue)
    if ($topFiles.Count -eq 0 -and $topDirs.Count -eq 1) {
        return [PSCustomObject]@{ RootPath = $topDirs[0].FullName; Confidence = 'Fallback'; Reason = '単一トップフォルダを採用' }
    }
    return [PSCustomObject]@{ RootPath = $ExtractDir; Confidence = 'Fallback'; Reason = 'ZIP直下を採用' }
}

function Test-IsProtectedNetRelPath {
    param([Parameter(Mandatory = $true)][string]$RelPath)
    $norm = ($RelPath -replace '/', '\').TrimStart('\')
    if ($norm -match '(?i)^backup(\\|$)') { return $true }
    if ($norm -match '(?i)^publish(\\|$)') { return $true }
    if ($norm -match '(?i)^\.vs(\\|$)') { return $true }
    if ($norm -match '(?i)^\.git(\\|$)') { return $true }
    if ($norm -match '(?i)(^|\\)(bin|obj)(\\|$)') { return $true }
    if ($norm -match '(?i)\.(user|suo)$') { return $true }
    if ($norm -match '(?i)(^|\\)updater_settings_net\.json$') { return $true }
    if ($norm -match '(?i)(^|\\)updater_error\.log$') { return $true }
    if ($norm -match '(?i)^publish_(app|gigafile)\.log$') { return $true }
    return $false
}

function Get-RelativeFileMap {
    param(
        [Parameter(Mandatory = $true)][string]$RootDir,
        [switch]$SkipProtected
    )
    $map = @{}
    if (-not (Test-Path -LiteralPath $RootDir)) { return $map }
    $baseLen = $RootDir.TrimEnd('\').Length + 1
    $files = @(Get-ChildItem -LiteralPath $RootDir -Recurse -File -Force -ErrorAction SilentlyContinue)
    foreach ($f in $files) {
        if ($f.FullName.Length -le $baseLen) { continue }
        $rel = $f.FullName.Substring($baseLen)
        if ($SkipProtected -and (Test-IsProtectedNetRelPath -RelPath $rel)) { continue }
        $map[$rel.ToLowerInvariant()] = [PSCustomObject]@{
            RelPath  = $rel
            FullPath = $f.FullName
            Length   = $f.Length
        }
    }
    return $map
}

function Get-FileSha256 {
    param([string]$FilePath)
    if (-not (Test-Path -LiteralPath $FilePath)) { return '' }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fs = [System.IO.File]::OpenRead($FilePath)
        try {
            $hash = $sha.ComputeHash($fs)
            return ([BitConverter]::ToString($hash) -replace '-', '')
        } finally {
            $fs.Dispose()
        }
    } finally {
        $sha.Dispose()
    }
}

function Create-NetSourceBackup {
    param(
        [Parameter(Mandatory = $true)][string]$TargetDir,
        [int]$KeepCount = 5,
        [scriptblock]$LogCallback
    )
    if (-not (Test-Path -LiteralPath $TargetDir)) { return '' }
    $existingMap = Get-RelativeFileMap -RootDir $TargetDir -SkipProtected
    if ($existingMap.Count -eq 0) { return '' }

    $backupRoot = Join-Path $TargetDir 'backup'
    $stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
    $backupDir = Join-Path $backupRoot $stamp
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

    $copied = 0
    foreach ($entry in $existingMap.Values) {
        $dest = Join-Path $backupDir $entry.RelPath
        $destParent = Split-Path -Parent $dest
        if (-not (Test-Path -LiteralPath $destParent)) {
            New-Item -ItemType Directory -Path $destParent -Force | Out-Null
        }
        Copy-Item -LiteralPath $entry.FullPath -Destination $dest -Force
        $copied++
    }
    if ($null -ne $LogCallback) {
        & $LogCallback ("更新前バックアップ完了: {0} ({1} ファイル)" -f $backupDir, $copied)
    }

    if ($KeepCount -gt 0 -and (Test-Path -LiteralPath $backupRoot)) {
        $dirs = @(Get-ChildItem -LiteralPath $backupRoot -Directory -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending)
        if ($dirs.Count -gt $KeepCount) {
            for ($i = $KeepCount; $i -lt $dirs.Count; $i++) {
                try {
                    Remove-Item -LiteralPath $dirs[$i].FullName -Recurse -Force -ErrorAction SilentlyContinue
                    if ($null -ne $LogCallback) {
                        & $LogCallback ("古いバックアップを削除: {0}" -f $dirs[$i].Name)
                    }
                } catch { }
            }
        }
    }
    return $backupDir
}

function Show-ObsoleteFilesConfirmDialog {
    param(
        [Parameter(Mandatory = $true)][System.Windows.Forms.IWin32Window]$Owner,
        [Parameter(Mandatory = $true)][object[]]$ObsoleteEntries
    )
    $anchorAll = [System.Windows.Forms.AnchorStyles]::Top -bor [System.Windows.Forms.AnchorStyles]::Bottom -bor [System.Windows.Forms.AnchorStyles]::Left -bor [System.Windows.Forms.AnchorStyles]::Right
    $anchorBL  = [System.Windows.Forms.AnchorStyles]::Bottom -bor [System.Windows.Forms.AnchorStyles]::Left
    $anchorBR  = [System.Windows.Forms.AnchorStyles]::Bottom -bor [System.Windows.Forms.AnchorStyles]::Right

    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = '不要ファイルの削除確認 (VB.NET版)'
    $dlg.Size = New-Object System.Drawing.Size(640, 440)
    $dlg.StartPosition = [System.Windows.Forms.FormStartPosition]::CenterParent
    $dlg.Font = New-Object System.Drawing.Font('Meiryo UI', [float]9.5)

    $lbl = New-Object System.Windows.Forms.Label
    $lbl.Text = "新しいZIPに含まれない旧ソースファイルが $($ObsoleteEntries.Count) 件あります。`r`n削除したいファイルにチェックを入れて「選択した項目を削除」を押してください。"
    $lbl.Location = New-Object System.Drawing.Point(14, 12)
    $lbl.Size = New-Object System.Drawing.Size(596, 40)
    $dlg.Controls.Add($lbl)

    $clb = New-Object System.Windows.Forms.CheckedListBox
    $clb.Location = New-Object System.Drawing.Point(14, 58)
    $clb.Size = New-Object System.Drawing.Size(596, 286)
    $clb.Anchor = $anchorAll
    $clb.CheckOnClick = $true
    foreach ($ent in ($ObsoleteEntries | Sort-Object RelPath)) {
        $idx = $clb.Items.Add($ent.RelPath)
        $clb.SetItemChecked($idx, $true)
    }
    $dlg.Controls.Add($clb)

    $btnAll = New-Object System.Windows.Forms.Button
    $btnAll.Text = 'すべて選択'
    $btnAll.Location = New-Object System.Drawing.Point(14, 356)
    $btnAll.Size = New-Object System.Drawing.Size(96, 30)
    $btnAll.Anchor = $anchorBL
    $btnAll.Add_Click({ for ($i = 0; $i -lt $clb.Items.Count; $i++) { $clb.SetItemChecked($i, $true) } })
    $dlg.Controls.Add($btnAll)

    $btnNone = New-Object System.Windows.Forms.Button
    $btnNone.Text = 'すべて解除'
    $btnNone.Location = New-Object System.Drawing.Point(116, 356)
    $btnNone.Size = New-Object System.Drawing.Size(96, 30)
    $btnNone.Anchor = $anchorBL
    $btnNone.Add_Click({ for ($i = 0; $i -lt $clb.Items.Count; $i++) { $clb.SetItemChecked($i, $false) } })
    $dlg.Controls.Add($btnNone)

    $btnSkip = New-Object System.Windows.Forms.Button
    $btnSkip.Text = '削除せずスキップ'
    $btnSkip.Location = New-Object System.Drawing.Point(330, 356)
    $btnSkip.Size = New-Object System.Drawing.Size(128, 30)
    $btnSkip.Anchor = $anchorBR
    $btnSkip.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
    $dlg.Controls.Add($btnSkip)

    $btnOk = New-Object System.Windows.Forms.Button
    $btnOk.Text = '選択した項目を削除'
    $btnOk.Location = New-Object System.Drawing.Point(464, 356)
    $btnOk.Size = New-Object System.Drawing.Size(146, 30)
    $btnOk.Anchor = $anchorBR
    $btnOk.BackColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
    $btnOk.ForeColor = [System.Drawing.Color]::White
    $btnOk.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
    $btnOk.DialogResult = [System.Windows.Forms.DialogResult]::OK
    $dlg.Controls.Add($btnOk)

    $dlg.CancelButton = $btnSkip
    $res = $dlg.ShowDialog($Owner)
    $selected = New-Object System.Collections.ArrayList
    if ($res -eq [System.Windows.Forms.DialogResult]::OK) {
        foreach ($checkedRel in $clb.CheckedItems) {
            [void]$selected.Add([string]$checkedRel)
        }
    }
    $dlg.Dispose()
    return @($selected)
}

function Find-VisualStudioMsBuild {
    $pf86 = [Environment]::GetEnvironmentVariable('ProgramFiles(x86)')
    $pf64 = [Environment]::GetEnvironmentVariable('ProgramFiles')
    $vswherePaths = New-Object System.Collections.ArrayList
    if (-not [string]::IsNullOrWhiteSpace($pf86)) { [void]$vswherePaths.Add((Join-Path $pf86 'Microsoft Visual Studio\Installer\vswhere.exe')) }
    if (-not [string]::IsNullOrWhiteSpace($pf64)) { [void]$vswherePaths.Add((Join-Path $pf64 'Microsoft Visual Studio\Installer\vswhere.exe')) }

    foreach ($vw in $vswherePaths) {
        if (-not [string]::IsNullOrWhiteSpace($vw) -and (Test-Path -LiteralPath $vw)) {
            try {
                $prevEap = $ErrorActionPreference
                $ErrorActionPreference = 'Continue'
                try {
                    $out = & $vw -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' 2>$null
                } finally {
                    $ErrorActionPreference = $prevEap
                }
                foreach ($line in @($out)) {
                    $p = ([string]$line).Trim()
                    if (-not [string]::IsNullOrWhiteSpace($p) -and (Test-Path -LiteralPath $p)) {
                        return $p
                    }
                }
            } catch { }
        }
    }

    $fallbackRoots = @($pf64, $pf86)
    foreach ($root in $fallbackRoots) {
        if ([string]::IsNullOrWhiteSpace($root)) { continue }
        foreach ($ver in @('18', '2026', '2022')) {
            foreach ($ed in @('Community', 'Professional', 'Enterprise', 'BuildTools', 'Preview', 'Insiders')) {
                $cand = Join-Path $root "Microsoft Visual Studio\$ver\$ed\MSBuild\Current\Bin\MSBuild.exe"
                if (Test-Path -LiteralPath $cand) { return $cand }
            }
        }
    }
    return ''
}

function Get-CurrentClickOnceVersionLabel {
    param([string]$TargetDir)
    if ([string]::IsNullOrWhiteSpace($TargetDir)) { return '未検出' }
    $appProj = Join-Path $TargetDir 'src\PhotoTools.App\PhotoTools.App.vbproj'
    if (Test-Path -LiteralPath $appProj) {
        try {
            $projTxt = [System.IO.File]::ReadAllText($appProj, [System.Text.Encoding]::UTF8)
            if ($projTxt -match '<Version>([^<]+)</Version>') {
                $pv = $Matches[1].Trim()
                if (-not [string]::IsNullOrWhiteSpace($pv)) { return $pv }
            }
        } catch { }
    }
    $pubxml = Join-Path $TargetDir 'src\PhotoTools.App\My Project\PublishProfiles\ClickOnceProfile.pubxml'
    if (-not (Test-Path -LiteralPath $pubxml)) { return '未検出' }
    try {
        $raw = [System.IO.File]::ReadAllText($pubxml, [System.Text.Encoding]::UTF8)
        $ver = if ($raw -match '<ApplicationVersion>([^<]+)</ApplicationVersion>') { $Matches[1].Trim() } else { '' }
        $rev = if ($raw -match '<ApplicationRevision>([^<]+)</ApplicationRevision>') { $Matches[1].Trim() } else { '' }
        if (-not [string]::IsNullOrWhiteSpace($ver)) {
            $cleanVer = $ver -replace '\.\*$', ''
            if (-not [string]::IsNullOrWhiteSpace($rev)) {
                return "$cleanVer.$rev"
            }
            return $cleanVer
        }
    } catch { }
    return '不明'
}

function Check-AndHandleRunningNetApps {
    param(
        [Parameter(Mandatory = $true)][System.Windows.Forms.IWin32Window]$Owner,
        [scriptblock]$LogCallback
    )
    $procNames = @('PhotoTools', 'PhotoTools.App', 'GigaFileUploader', 'PhotoTools.GigaFile', 'LegacyAccountScanner', 'PhotoTools.LegacyScanner')
    $running = @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $procNames -contains $_.ProcessName })
    if ($running.Count -eq 0) { return $true }

    $namesList = ($running | Select-Object -ExpandProperty ProcessName -Unique) -join ', '
    $ans = [System.Windows.Forms.MessageBox]::Show(
        $Owner,
        "実行中の VB.NET版アプリが検出されました ($namesList)。`r`n`r`n更新・インストールを安全に進めるため、これらのアプリを終了しますか？`r`n「いいえ」を選ぶと終了せずに続行します。「キャンセル」で中止します。",
        '実行中アプリの確認',
        [System.Windows.Forms.MessageBoxButtons]::YesNoCancel,
        [System.Windows.Forms.MessageBoxIcon]::Question
    )
    if ($ans -eq [System.Windows.Forms.DialogResult]::Cancel) { return $false }
    if ($ans -eq [System.Windows.Forms.DialogResult]::Yes) {
        $navDir = Join-Path $env:LOCALAPPDATA 'PhotoTools\window_nav'
        foreach ($p in $running) {
            try {
                if (-not $p.HasExited) {
                    try {
                        if (-not (Test-Path -LiteralPath $navDir)) {
                            New-Item -ItemType Directory -Path $navDir -Force | Out-Null
                        }
                        $cmdPath = Join-Path $navDir ("net_cmd_{0}.json" -f $p.Id)
                        Write-Utf8BomText -Path $cmdPath -Content '{"Action":"shutdown"}'
                    } catch { }
                    [void]$p.CloseMainWindow()
                    if (-not $p.WaitForExit(3000)) {
                        $p.Kill()
                    }
                    if ($null -ne $LogCallback) { & $LogCallback ("実行中プロセスを終了しました: {0} (PID={1})" -f $p.ProcessName, $p.Id) }
                }
            } catch { }
        }
        Start-Sleep -Milliseconds 400
    }
    return $true
}

function Invoke-ExternalProcessLogged {
    param(
        [Parameter(Mandatory = $true)][string]$FileName,
        [Parameter(Mandatory = $true)][string]$Arguments,
        [Parameter(Mandatory = $true)][string]$WorkingDirectory,
        [scriptblock]$LogCallback
    )
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $FileName
    $psi.Arguments = $Arguments
    $psi.WorkingDirectory = $WorkingDirectory
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    if ([System.IO.Path]::GetFileNameWithoutExtension($FileName) -ieq 'dotnet') {
        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
        $psi.StandardOutputEncoding = $utf8NoBom
        $psi.StandardErrorEncoding = $utf8NoBom
    }

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi

    $queue = New-Object 'System.Collections.Concurrent.ConcurrentQueue[string]'
    $outSub = $null
    $errSub = $null
    try {
        $outSub = Register-ObjectEvent -InputObject $proc -EventName OutputDataReceived -MessageData $queue -Action {
            if ($null -ne $EventArgs.Data) {
                $Event.MessageData.Enqueue([string]$EventArgs.Data)
            }
        }
        $errSub = Register-ObjectEvent -InputObject $proc -EventName ErrorDataReceived -MessageData $queue -Action {
            if ($null -ne $EventArgs.Data) {
                $Event.MessageData.Enqueue('[ERR] ' + [string]$EventArgs.Data)
            }
        }

        [void]$proc.Start()
        try { $proc.StandardInput.Close() } catch { }
        $proc.BeginOutputReadLine()
        $proc.BeginErrorReadLine()

        while (-not $proc.HasExited) {
            $line = ''
            while ($queue.TryDequeue([ref]$line)) {
                if ($null -ne $LogCallback -and -not [string]::IsNullOrWhiteSpace($line)) {
                    & $LogCallback $line
                }
            }
            [System.Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 60
        }
        $proc.WaitForExit()
        Start-Sleep -Milliseconds 120

        $line = ''
        while ($queue.TryDequeue([ref]$line)) {
            if ($null -ne $LogCallback -and -not [string]::IsNullOrWhiteSpace($line)) {
                & $LogCallback $line
            }
        }
        return $proc.ExitCode
    } finally {
        if ($null -ne $outSub) {
            try { Unregister-Event -SourceIdentifier $outSub.Name -ErrorAction SilentlyContinue } catch { }
            try { Remove-Job -Id $outSub.Id -Force -ErrorAction SilentlyContinue } catch { }
        }
        if ($null -ne $errSub) {
            try { Unregister-Event -SourceIdentifier $errSub.Name -ErrorAction SilentlyContinue } catch { }
            try { Remove-Job -Id $errSub.Id -Force -ErrorAction SilentlyContinue } catch { }
        }
        try { $proc.Dispose() } catch { }
    }
}

# ==============================================================================
# WinForms GUI 構築・起動
# ==============================================================================
function Show-PhotoToolsNetUpdaterGui {
    $Settings = Load-NetUpdaterSettings

    $anchorTLR = [System.Windows.Forms.AnchorStyles]::Top -bor [System.Windows.Forms.AnchorStyles]::Left -bor [System.Windows.Forms.AnchorStyles]::Right
    $anchorTR  = [System.Windows.Forms.AnchorStyles]::Top -bor [System.Windows.Forms.AnchorStyles]::Right
    $anchorAll = [System.Windows.Forms.AnchorStyles]::Top -bor [System.Windows.Forms.AnchorStyles]::Bottom -bor [System.Windows.Forms.AnchorStyles]::Left -bor [System.Windows.Forms.AnchorStyles]::Right

    $Form = New-Object System.Windows.Forms.Form
    $Form.Text = 'PhotoTools VB.NET版 自動更新・ビルド・インストーラー発行ツール'
    $Form.Size = New-Object System.Drawing.Size(880, 760)
    $Form.MinimumSize = New-Object System.Drawing.Size(820, 680)
    $Form.StartPosition = [System.Windows.Forms.FormStartPosition]::CenterScreen
    $Form.Font = New-Object System.Drawing.Font('Meiryo UI', [float]9)
    $Form.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252)

    # ヘッダー
    $PnlHeader = New-Object System.Windows.Forms.Panel
    $PnlHeader.Dock = [System.Windows.Forms.DockStyle]::Top
    $PnlHeader.Height = 52
    $PnlHeader.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $Form.Controls.Add($PnlHeader)

    $LblTitle = New-Object System.Windows.Forms.Label
    $LblTitle.Text = 'PhotoTools VB.NET版 自動更新・発行アップデータ'
    $LblTitle.ForeColor = [System.Drawing.Color]::White
    $LblTitle.Font = New-Object System.Drawing.Font('Meiryo UI', [float]12, [System.Drawing.FontStyle]::Bold)
    $LblTitle.Location = New-Object System.Drawing.Point(16, 7)
    $LblTitle.AutoSize = $true
    $PnlHeader.Controls.Add($LblTitle)

    $LblSubTitle = New-Object System.Windows.Forms.Label
    $LblSubTitle.Text = 'ZIP自動検出 -> 保護展開 -> 単一EXEインストーラー / ClickOnce発行 -> 自動起動まで一括自動化'
    $LblSubTitle.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
    $LblSubTitle.Font = New-Object System.Drawing.Font('Meiryo UI', [float]8.5)
    $LblSubTitle.Location = New-Object System.Drawing.Point(18, 31)
    $LblSubTitle.AutoSize = $true
    $PnlHeader.Controls.Add($LblSubTitle)

    # 1. ZIP 取得元グループ
    $GrpSource = New-Object System.Windows.Forms.GroupBox
    $GrpSource.Text = '1. 更新元ZIPの選択（ダウンロードフォルダ自動検出 / GitHub直接取得）'
    $GrpSource.Location = New-Object System.Drawing.Point(14, 62)
    $GrpSource.Size = New-Object System.Drawing.Size(836, 152)
    $GrpSource.Anchor = $anchorTLR
    $Form.Controls.Add($GrpSource)

    $LblDlDir = New-Object System.Windows.Forms.Label
    $LblDlDir.Text = 'ダウンロード先:'
    $LblDlDir.Location = New-Object System.Drawing.Point(12, 26)
    $LblDlDir.Size = New-Object System.Drawing.Size(102, 22)
    $GrpSource.Controls.Add($LblDlDir)

    $TxtDlDir = New-Object System.Windows.Forms.TextBox
    $TxtDlDir.Location = New-Object System.Drawing.Point(116, 23)
    $TxtDlDir.Size = New-Object System.Drawing.Size(432, 24)
    $TxtDlDir.Anchor = $anchorTLR
    $TxtDlDir.Text = [string]$Settings.DownloadDir
    $GrpSource.Controls.Add($TxtDlDir)

    $BtnBrowseDl = New-Object System.Windows.Forms.Button
    $BtnBrowseDl.Text = '参照...'
    $BtnBrowseDl.Location = New-Object System.Drawing.Point(554, 22)
    $BtnBrowseDl.Size = New-Object System.Drawing.Size(64, 26)
    $BtnBrowseDl.Anchor = $anchorTR
    $GrpSource.Controls.Add($BtnBrowseDl)

    $LblPattern = New-Object System.Windows.Forms.Label
    $LblPattern.Text = '検索パターン:'
    $LblPattern.Location = New-Object System.Drawing.Point(626, 26)
    $LblPattern.Size = New-Object System.Drawing.Size(78, 22)
    $LblPattern.Anchor = $anchorTR
    $GrpSource.Controls.Add($LblPattern)

    $TxtPattern = New-Object System.Windows.Forms.TextBox
    $TxtPattern.Location = New-Object System.Drawing.Point(706, 23)
    $TxtPattern.Size = New-Object System.Drawing.Size(118, 24)
    $TxtPattern.Anchor = $anchorTR
    $TxtPattern.Text = [string]$Settings.BaseFileName
    $GrpSource.Controls.Add($TxtPattern)

    $LblZipSel = New-Object System.Windows.Forms.Label
    $LblZipSel.Text = '適用するZIP:'
    $LblZipSel.Location = New-Object System.Drawing.Point(12, 58)
    $LblZipSel.Size = New-Object System.Drawing.Size(102, 22)
    $GrpSource.Controls.Add($LblZipSel)

    $CmbZipFiles = New-Object System.Windows.Forms.ComboBox
    $CmbZipFiles.Location = New-Object System.Drawing.Point(116, 55)
    $CmbZipFiles.Size = New-Object System.Drawing.Size(534, 25)
    $CmbZipFiles.Anchor = $anchorTLR
    $CmbZipFiles.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $GrpSource.Controls.Add($CmbZipFiles)

    $BtnRescanZip = New-Object System.Windows.Forms.Button
    $BtnRescanZip.Text = '最新ZIP再検出'
    $BtnRescanZip.Location = New-Object System.Drawing.Point(656, 54)
    $BtnRescanZip.Size = New-Object System.Drawing.Size(96, 26)
    $BtnRescanZip.Anchor = $anchorTR
    $GrpSource.Controls.Add($BtnRescanZip)

    $BtnPickZip = New-Object System.Windows.Forms.Button
    $BtnPickZip.Text = '直接選択'
    $BtnPickZip.Location = New-Object System.Drawing.Point(756, 54)
    $BtnPickZip.Size = New-Object System.Drawing.Size(68, 26)
    $BtnPickZip.Anchor = $anchorTR
    $GrpSource.Controls.Add($BtnPickZip)

    $LblGitHub = New-Object System.Windows.Forms.Label
    $LblGitHub.Text = 'GitHub取得(任意):'
    $LblGitHub.Location = New-Object System.Drawing.Point(12, 92)
    $LblGitHub.Size = New-Object System.Drawing.Size(102, 22)
    $GrpSource.Controls.Add($LblGitHub)

    $TxtGitHubRepo = New-Object System.Windows.Forms.TextBox
    $TxtGitHubRepo.Location = New-Object System.Drawing.Point(116, 89)
    $TxtGitHubRepo.Size = New-Object System.Drawing.Size(276, 24)
    $TxtGitHubRepo.Text = [string]$Settings.GitHubRepo
    $GrpSource.Controls.Add($TxtGitHubRepo)

    $LblBranch = New-Object System.Windows.Forms.Label
    $LblBranch.Text = 'ブランチ:'
    $LblBranch.Location = New-Object System.Drawing.Point(398, 92)
    $LblBranch.Size = New-Object System.Drawing.Size(54, 22)
    $GrpSource.Controls.Add($LblBranch)

    $TxtBranch = New-Object System.Windows.Forms.TextBox
    $TxtBranch.Location = New-Object System.Drawing.Point(454, 89)
    $TxtBranch.Size = New-Object System.Drawing.Size(80, 24)
    $TxtBranch.Text = [string]$Settings.GitHubBranch
    $GrpSource.Controls.Add($TxtBranch)

    $LblPat = New-Object System.Windows.Forms.Label
    $LblPat.Text = 'PAT:'
    $LblPat.Location = New-Object System.Drawing.Point(540, 92)
    $LblPat.Size = New-Object System.Drawing.Size(34, 22)
    $GrpSource.Controls.Add($LblPat)

    $TxtGitHubPat = New-Object System.Windows.Forms.TextBox
    $TxtGitHubPat.Location = New-Object System.Drawing.Point(576, 89)
    $TxtGitHubPat.Size = New-Object System.Drawing.Size(124, 24)
    $TxtGitHubPat.UseSystemPasswordChar = $true
    $GrpSource.Controls.Add($TxtGitHubPat)

    $BtnDownloadGitHub = New-Object System.Windows.Forms.Button
    $BtnDownloadGitHub.Text = 'GitHubから取得'
    $BtnDownloadGitHub.Location = New-Object System.Drawing.Point(706, 88)
    $BtnDownloadGitHub.Size = New-Object System.Drawing.Size(118, 26)
    $BtnDownloadGitHub.Anchor = $anchorTR
    $GrpSource.Controls.Add($BtnDownloadGitHub)

    $LblZipStatus = New-Object System.Windows.Forms.Label
    $LblZipStatus.Location = New-Object System.Drawing.Point(116, 121)
    $LblZipStatus.Size = New-Object System.Drawing.Size(708, 22)
    $LblZipStatus.Anchor = $anchorTLR
    $LblZipStatus.ForeColor = [System.Drawing.Color]::FromArgb(3, 105, 161)
    $GrpSource.Controls.Add($LblZipStatus)

    # 2. 更新先・保護設定グループ
    $GrpTarget = New-Object System.Windows.Forms.GroupBox
    $GrpTarget.Text = '2. 更新先ソリューションフォルダ ＆ バックアップ保護'
    $GrpTarget.Location = New-Object System.Drawing.Point(14, 220)
    $GrpTarget.Size = New-Object System.Drawing.Size(836, 92)
    $GrpTarget.Anchor = $anchorTLR
    $Form.Controls.Add($GrpTarget)

    $LblTargetDir = New-Object System.Windows.Forms.Label
    $LblTargetDir.Text = '更新先フォルダ:'
    $LblTargetDir.Location = New-Object System.Drawing.Point(12, 26)
    $LblTargetDir.Size = New-Object System.Drawing.Size(102, 22)
    $GrpTarget.Controls.Add($LblTargetDir)

    $TxtTargetDir = New-Object System.Windows.Forms.TextBox
    $TxtTargetDir.Location = New-Object System.Drawing.Point(116, 23)
    $TxtTargetDir.Size = New-Object System.Drawing.Size(556, 24)
    $TxtTargetDir.Anchor = $anchorTLR
    $TxtTargetDir.Text = [string]$Settings.TargetDir
    $GrpTarget.Controls.Add($TxtTargetDir)

    $BtnBrowseTarget = New-Object System.Windows.Forms.Button
    $BtnBrowseTarget.Text = '参照...'
    $BtnBrowseTarget.Location = New-Object System.Drawing.Point(678, 22)
    $BtnBrowseTarget.Size = New-Object System.Drawing.Size(64, 26)
    $BtnBrowseTarget.Anchor = $anchorTR
    $GrpTarget.Controls.Add($BtnBrowseTarget)

    $LblCurVer = New-Object System.Windows.Forms.Label
    $LblCurVer.Location = New-Object System.Drawing.Point(746, 26)
    $LblCurVer.Size = New-Object System.Drawing.Size(82, 22)
    $LblCurVer.Anchor = $anchorTR
    $LblCurVer.Font = New-Object System.Drawing.Font('Consolas', [float]9, [System.Drawing.FontStyle]::Bold)
    $LblCurVer.ForeColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $GrpTarget.Controls.Add($LblCurVer)

    $ChkBackup = New-Object System.Windows.Forms.CheckBox
    $ChkBackup.Text = '更新前に自動バックアップ (直近5世代保持)'
    $ChkBackup.Location = New-Object System.Drawing.Point(116, 56)
    $ChkBackup.AutoSize = $true
    $ChkBackup.Checked = [bool]$Settings.EnableBackup
    $GrpTarget.Controls.Add($ChkBackup)

    $ChkUnblock = New-Object System.Windows.Forms.CheckBox
    $ChkUnblock.Text = '展開後に Unblock-File 実行'
    $ChkUnblock.Location = New-Object System.Drawing.Point(398, 56)
    $ChkUnblock.AutoSize = $true
    $ChkUnblock.Checked = [bool]$Settings.AutoUnblock
    $GrpTarget.Controls.Add($ChkUnblock)

    $ChkDeleteObsolete = New-Object System.Windows.Forms.CheckBox
    $ChkDeleteObsolete.Text = '不要ソース削除を確認ダイアログで選択'
    $ChkDeleteObsolete.Location = New-Object System.Drawing.Point(588, 56)
    $ChkDeleteObsolete.AutoSize = $true
    $ChkDeleteObsolete.Checked = [bool]$Settings.ConfirmDeleteObsolete
    $GrpTarget.Controls.Add($ChkDeleteObsolete)

    # 3. 自動ビルド・インストーラー発行・導入グループ
    $GrpBuild = New-Object System.Windows.Forms.GroupBox
    $GrpBuild.Text = '3. 自動ビルド・インストーラー発行（単一EXE / ClickOnce）・自動導入連携'
    $GrpBuild.Location = New-Object System.Drawing.Point(14, 318)
    $GrpBuild.Size = New-Object System.Drawing.Size(836, 152)
    $GrpBuild.Anchor = $anchorTLR
    $Form.Controls.Add($GrpBuild)

    $LblMsBuild = New-Object System.Windows.Forms.Label
    $LblMsBuild.Location = New-Object System.Drawing.Point(14, 22)
    $LblMsBuild.Size = New-Object System.Drawing.Size(808, 20)
    $LblMsBuild.Anchor = $anchorTLR
    $LblMsBuild.Font = New-Object System.Drawing.Font('Meiryo UI', [float]8.5)
    $GrpBuild.Controls.Add($LblMsBuild)

    $ChkAutoBuild = New-Object System.Windows.Forms.CheckBox
    $ChkAutoBuild.Text = 'ZIP展開後に自動でビルド＆インストーラー生成を実行'
    $ChkAutoBuild.Location = New-Object System.Drawing.Point(14, 46)
    $ChkAutoBuild.AutoSize = $true
    $ChkAutoBuild.Font = New-Object System.Drawing.Font('Meiryo UI', [float]9, [System.Drawing.FontStyle]::Bold)
    $ChkAutoBuild.Checked = [bool]$Settings.AutoBuildPublish
    $GrpBuild.Controls.Add($ChkAutoBuild)

    $LblPubMode = New-Object System.Windows.Forms.Label
    $LblPubMode.Text = '配布形式:'
    $LblPubMode.Location = New-Object System.Drawing.Point(410, 48)
    $LblPubMode.Size = New-Object System.Drawing.Size(64, 22)
    $GrpBuild.Controls.Add($LblPubMode)

    $CmbPublishMode = New-Object System.Windows.Forms.ComboBox
    $CmbPublishMode.Location = New-Object System.Drawing.Point(476, 44)
    $CmbPublishMode.Size = New-Object System.Drawing.Size(344, 25)
    $CmbPublishMode.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    [void]$CmbPublishMode.Items.Add('単一ファイルインストーラー (.exe) [推奨・D:\PhotoTools へ導入]')
    [void]$CmbPublishMode.Items.Add('ClickOnce 方式 (旧方式・AppData\Local\Apps\2.0 へ導入)')
    [void]$CmbPublishMode.Items.Add('両方生成（単一EXE + ClickOnce）')
    $savedPubMode = [string]$Settings.PublishMode
    if ($savedPubMode -eq 'ClickOnce') {
        $CmbPublishMode.SelectedIndex = 1
    } elseif ($savedPubMode -eq 'Both') {
        $CmbPublishMode.SelectedIndex = 2
    } else {
        $CmbPublishMode.SelectedIndex = 0
    }
    $GrpBuild.Controls.Add($CmbPublishMode)

    $ChkPublishApp = New-Object System.Windows.Forms.CheckBox
    $ChkPublishApp.Text = 'PhotoTools 本体 (PhotoTools_Setup.exe)'
    $ChkPublishApp.Location = New-Object System.Drawing.Point(34, 76)
    $ChkPublishApp.AutoSize = $true
    $ChkPublishApp.Checked = [bool]$Settings.PublishApp
    $GrpBuild.Controls.Add($ChkPublishApp)

    $ChkPublishGiga = New-Object System.Windows.Forms.CheckBox
    $ChkPublishGiga.Text = 'ギガファイル便単体 (GigaFileUploader)'
    $ChkPublishGiga.Location = New-Object System.Drawing.Point(286, 76)
    $ChkPublishGiga.AutoSize = $true
    $ChkPublishGiga.Checked = [bool]$Settings.PublishGigaFile
    $GrpBuild.Controls.Add($ChkPublishGiga)

    $ChkPublishLegacy = New-Object System.Windows.Forms.CheckBox
    $ChkPublishLegacy.Text = '過去アカウント発掘ツール (LegacyAccountScanner)'
    $ChkPublishLegacy.Location = New-Object System.Drawing.Point(530, 76)
    $ChkPublishLegacy.AutoSize = $true
    $ChkPublishLegacy.Checked = [bool]$Settings.PublishLegacyScanner
    $GrpBuild.Controls.Add($ChkPublishLegacy)

    $ChkAutoSetup = New-Object System.Windows.Forms.CheckBox
    $ChkAutoSetup.Text = '発行完了後にインストーラーを自動起動して最新版へ更新'
    $ChkAutoSetup.Location = New-Object System.Drawing.Point(34, 102)
    $ChkAutoSetup.AutoSize = $true
    $ChkAutoSetup.Checked = [bool]$Settings.AutoRunSetup
    $GrpBuild.Controls.Add($ChkAutoSetup)

    $ChkRunTests = New-Object System.Windows.Forms.CheckBox
    $ChkRunTests.Text = '自動テスト (PhotoTools.Tests) を実行'
    $ChkRunTests.Location = New-Object System.Drawing.Point(454, 102)
    $ChkRunTests.AutoSize = $true
    $ChkRunTests.Checked = [bool]$Settings.RunTestsAfterUpdate
    $GrpBuild.Controls.Add($ChkRunTests)

    $LblModeHint = New-Object System.Windows.Forms.Label
    $LblModeHint.Location = New-Object System.Drawing.Point(34, 126)
    $LblModeHint.Size = New-Object System.Drawing.Size(786, 18)
    $LblModeHint.ForeColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $LblModeHint.Font = New-Object System.Drawing.Font('Meiryo UI', [float]8)
    $LblModeHint.Text = '単一EXEは publish\Installer\ へ出力し D:\PhotoTools へ配置します（既導入は自動更新・旧ClickOnceショートカット整理対応）。'
    $GrpBuild.Controls.Add($LblModeHint)

    # アクションバー
    $BtnRunFullUpdate = New-Object System.Windows.Forms.Button
    $BtnRunFullUpdate.Text = '更新を実行（ZIP展開 -> ビルド＆発行 -> 導入）'
    $BtnRunFullUpdate.Location = New-Object System.Drawing.Point(14, 480)
    $BtnRunFullUpdate.Size = New-Object System.Drawing.Size(344, 40)
    $BtnRunFullUpdate.BackColor = [System.Drawing.Color]::FromArgb(26, 115, 232)
    $BtnRunFullUpdate.ForeColor = [System.Drawing.Color]::White
    $BtnRunFullUpdate.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
    $BtnRunFullUpdate.Font = New-Object System.Drawing.Font('Meiryo UI', [float]9.5, [System.Drawing.FontStyle]::Bold)
    $Form.Controls.Add($BtnRunFullUpdate)

    $BtnBuildOnly = New-Object System.Windows.Forms.Button
    $BtnBuildOnly.Text = '現在フォルダから再ビルド＆発行のみ'
    $BtnBuildOnly.Location = New-Object System.Drawing.Point(366, 480)
    $BtnBuildOnly.Size = New-Object System.Drawing.Size(232, 40)
    $BtnBuildOnly.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $BtnBuildOnly.ForeColor = [System.Drawing.Color]::White
    $BtnBuildOnly.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
    $BtnBuildOnly.Font = New-Object System.Drawing.Font('Meiryo UI', [float]9, [System.Drawing.FontStyle]::Bold)
    $Form.Controls.Add($BtnBuildOnly)

    $BtnOpenPublishDir = New-Object System.Windows.Forms.Button
    $BtnOpenPublishDir.Text = '発行フォルダを開く'
    $BtnOpenPublishDir.Location = New-Object System.Drawing.Point(606, 480)
    $BtnOpenPublishDir.Size = New-Object System.Drawing.Size(134, 40)
    $Form.Controls.Add($BtnOpenPublishDir)

    $BtnClose = New-Object System.Windows.Forms.Button
    $BtnClose.Text = '閉じる'
    $BtnClose.Location = New-Object System.Drawing.Point(748, 480)
    $BtnClose.Size = New-Object System.Drawing.Size(102, 40)
    $BtnClose.Anchor = $anchorTR
    $Form.Controls.Add($BtnClose)

    $ProgressBar = New-Object System.Windows.Forms.ProgressBar
    $ProgressBar.Location = New-Object System.Drawing.Point(14, 528)
    $ProgressBar.Size = New-Object System.Drawing.Size(836, 16)
    $ProgressBar.Anchor = $anchorTLR
    $Form.Controls.Add($ProgressBar)

    $TxtLog = New-Object System.Windows.Forms.TextBox
    $TxtLog.Location = New-Object System.Drawing.Point(14, 550)
    $TxtLog.Size = New-Object System.Drawing.Size(836, 158)
    $TxtLog.Anchor = $anchorAll
    $TxtLog.Multiline = $true
    $TxtLog.ReadOnly = $true
    $TxtLog.ScrollBars = [System.Windows.Forms.ScrollBars]::Both
    $TxtLog.WordWrap = $false
    $TxtLog.BackColor = [System.Drawing.Color]::White
    $TxtLog.Font = New-Object System.Drawing.Font('Consolas', [float]9)
    $Form.Controls.Add($TxtLog)

    # 状態・ローカル操作ブロック
    $zipCandidates = New-Object System.Collections.ArrayList

    $appendLog = {
        param([string]$Message)
        $ts = Get-Date -Format 'HH:mm:ss'
        $TxtLog.AppendText("[$ts] $Message`r`n")
        $TxtLog.SelectionStart = $TxtLog.TextLength
        $TxtLog.ScrollToCaret()
        [System.Windows.Forms.Application]::DoEvents()
    }

    $getSelectedPublishMode = {
        if ($CmbPublishMode.SelectedIndex -eq 1) { return 'ClickOnce' }
        if ($CmbPublishMode.SelectedIndex -eq 2) { return 'Both' }
        return 'Installer'
    }

    $persistSettings = {
        $obj = [PSCustomObject]@{
            DownloadDir           = $TxtDlDir.Text.Trim()
            BaseFileName          = $TxtPattern.Text.Trim()
            TargetDir             = $TxtTargetDir.Text.Trim()
            GitHubRepo            = $TxtGitHubRepo.Text.Trim()
            GitHubBranch          = $TxtBranch.Text.Trim()
            EnableBackup          = $ChkBackup.Checked
            KeepBackupCount       = 5
            AutoUnblock           = $ChkUnblock.Checked
            ConfirmDeleteObsolete = $ChkDeleteObsolete.Checked
            AutoBuildPublish      = $ChkAutoBuild.Checked
            PublishMode           = (& $getSelectedPublishMode)
            PublishApp            = $ChkPublishApp.Checked
            PublishGigaFile       = $ChkPublishGiga.Checked
            PublishLegacyScanner  = $ChkPublishLegacy.Checked
            AutoRunSetup               = $ChkAutoSetup.Checked
            RunTestsAfterUpdate        = $ChkRunTests.Checked
            MigratedToSingleFileExeV1  = $true
        }
        Save-NetUpdaterSettings -SettingsObj $obj
    }

    $refreshBuildOptions = {
        $en = $ChkAutoBuild.Checked
        $CmbPublishMode.Enabled = $en
        $ChkPublishApp.Enabled = $en
        $ChkPublishGiga.Enabled = $en
        $ChkPublishLegacy.Enabled = $en
        $ChkAutoSetup.Enabled = $en
    }

    $refreshEnvironment = {
        $pubMode = & $getSelectedPublishMode
        $msBuild = Find-VisualStudioMsBuild
        if ($pubMode -eq 'Installer') {
            $dotnetCmd = Get-Command 'dotnet' -ErrorAction SilentlyContinue
            if ($null -ne $dotnetCmd) {
                $LblMsBuild.Text = "単一インストーラーモード: dotnet CLI 検出済 ($($dotnetCmd.Source)) ※MSBuild不要"
                $LblMsBuild.ForeColor = [System.Drawing.Color]::FromArgb(4, 120, 87)
            } else {
                $LblMsBuild.Text = 'dotnet SDK が見つかりません。.NET SDK をインストールしてから実行してください。'
                $LblMsBuild.ForeColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
            }
        } else {
            if (-not [string]::IsNullOrWhiteSpace($msBuild)) {
                $LblMsBuild.Text = "MSBuild 検出済: $msBuild"
                $LblMsBuild.ForeColor = [System.Drawing.Color]::FromArgb(4, 120, 87)
            } else {
                $LblMsBuild.Text = 'MSBuild 未検出（ClickOnce自動発行には Visual Studio 2026 / 2022 の MSBuild コンポーネントが必要です）'
                $LblMsBuild.ForeColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
            }
        }
        $ver = Get-CurrentClickOnceVersionLabel -TargetDir $TxtTargetDir.Text.Trim()
        $LblCurVer.Text = "v$ver"
    }

    $refreshZipCandidates = {
        param([string]$PreferredPath = '')
        $CmbZipFiles.Items.Clear()
        $zipCandidates.Clear()

        $dlDir = $TxtDlDir.Text.Trim()
        $pat = $TxtPattern.Text.Trim()
        $found = @(Find-MatchingNetZipFiles -DownloadDir $dlDir -BaseFileName $pat)

        if (-not [string]::IsNullOrWhiteSpace($PreferredPath) -and (Test-Path -LiteralPath $PreferredPath)) {
            $prefItem = Get-Item -LiteralPath $PreferredPath
            $already = $false
            foreach ($f in $found) {
                if ($f.FullName -ieq $prefItem.FullName) { $already = $true; break }
            }
            if (-not $already) {
                $found = @($prefItem) + $found
            }
        }

        $selIdx = 0
        for ($i = 0; $i -lt $found.Count; $i++) {
            $f = $found[$i]
            $sizeKb = [Math]::Round($f.Length / 1KB, 1)
            $label = "{0}  ({1:yyyy/MM/dd HH:mm:ss} / {2:N1} KB)" -f $f.Name, $f.LastWriteTime, $sizeKb
            [void]$CmbZipFiles.Items.Add($label)
            [void]$zipCandidates.Add($f.FullName)
            if (-not [string]::IsNullOrWhiteSpace($PreferredPath) -and $f.FullName -ieq $PreferredPath) {
                $selIdx = $i
            }
        }

        if ($CmbZipFiles.Items.Count -gt 0) {
            $CmbZipFiles.SelectedIndex = $selIdx
            $LblZipStatus.Text = "検出済 ($($CmbZipFiles.Items.Count)件) - 先頭が最新ZIPです"
            $LblZipStatus.ForeColor = [System.Drawing.Color]::FromArgb(4, 120, 87)
        } else {
            $LblZipStatus.Text = "対象ZIPが見つかりません（$dlDir 内の $pat）"
            $LblZipStatus.ForeColor = [System.Drawing.Color]::FromArgb(180, 83, 9)
        }
    }

    $setBusy = {
        param([bool]$Busy)
        $Script:IsBusy = $Busy
        foreach ($ctrl in @($BtnRunFullUpdate, $BtnBuildOnly, $BtnDownloadGitHub, $BtnRescanZip, $BtnPickZip, $BtnBrowseDl, $BtnBrowseTarget, $BtnClose)) {
            $ctrl.Enabled = -not $Busy
        }
        $ProgressBar.Style = if ($Busy) { [System.Windows.Forms.ProgressBarStyle]::Marquee } else { [System.Windows.Forms.ProgressBarStyle]::Blocks }
        if (-not $Busy) { $ProgressBar.Value = 0 }
        [System.Windows.Forms.Application]::DoEvents()
    }

    $runBuildAndPublish = {
        param([string]$TargetDir)
        $slnPath = Join-Path $TargetDir 'PhotoTools.sln'
        if (-not (Test-Path -LiteralPath $slnPath)) {
            throw "PhotoTools.sln が見つかりません: $slnPath"
        }

        if (-not $ChkPublishApp.Checked -and -not $ChkPublishGiga.Checked -and -not $ChkPublishLegacy.Checked) {
            & $appendLog '発行対象（本体 / ギガファイル便単体 / 過去アカウント発掘ツール）がいずれも未選択のため発行工程をスキップします。'
            return
        }

        $pubMode = & $getSelectedPublishMode
        $needClickOnce = ($pubMode -eq 'ClickOnce' -or $pubMode -eq 'Both')
        $needSingleExe = ($pubMode -eq 'Installer' -or $pubMode -eq 'Both')
        $msBuild = ''

        if ($needClickOnce) {
            $msBuild = Find-VisualStudioMsBuild
            if ([string]::IsNullOrWhiteSpace($msBuild)) {
                throw "ClickOnce 発行には Visual Studio の MSBuild.exe が必要です。単一ファイルインストーラー (.exe) モードであれば dotnet SDK のみで発行できます。"
            }
        }

        if (-not (Check-AndHandleRunningNetApps -Owner $Form -LogCallback $appendLog)) {
            throw 'ユーザーにより処理がキャンセルされました。'
        }

        & $appendLog '------------------------------------------------------------'
        & $appendLog '[Step 2/3] dotnet restore (win-x64 ランタイムパック復元)...'
        $rcRestore = Invoke-ExternalProcessLogged `
            -FileName 'dotnet' `
            -Arguments 'restore "PhotoTools.sln" -r win-x64 --source https://api.nuget.org/v3/index.json' `
            -WorkingDirectory $TargetDir `
            -LogCallback $appendLog
        if ($rcRestore -ne 0) {
            throw "dotnet restore に失敗しました (ExitCode=$rcRestore)。"
        }

        $singleExeLaunchList = New-Object System.Collections.ArrayList
        $clickOnceLaunchList = New-Object System.Collections.ArrayList

        if ($needSingleExe) {
            $instScript = Join-Path $TargetDir 'updater\BuildSingleFileInstaller.ps1'
            if (-not (Test-Path -LiteralPath $instScript)) {
                $instScript = Join-Path $Script:ScriptDir 'BuildSingleFileInstaller.ps1'
            }
            if (-not (Test-Path -LiteralPath $instScript)) {
                throw "BuildSingleFileInstaller.ps1 が見つかりません: $instScript"
            }

            $instTargets = New-Object System.Collections.ArrayList
            if ($ChkPublishApp.Checked) { [void]$instTargets.Add('App') }
            if ($ChkPublishGiga.Checked) { [void]$instTargets.Add('GigaFile') }
            if ($ChkPublishLegacy.Checked) { [void]$instTargets.Add('LegacyScanner') }

            foreach ($instTarget in $instTargets) {
                & $appendLog '------------------------------------------------------------'
                & $appendLog "[単一インストーラー生成] 対象=$instTarget -> publish\Installer\"
                $psArgs = "-NoProfile -ExecutionPolicy Bypass -File `"$instScript`" -TargetDir `"$TargetDir`" -Target $instTarget -SkipRestore"
                $rcInst = Invoke-ExternalProcessLogged `
                    -FileName 'powershell.exe' `
                    -Arguments $psArgs `
                    -WorkingDirectory $TargetDir `
                    -LogCallback $appendLog
                if ($rcInst -ne 0) {
                    throw "単一ファイルインストーラーの生成に失敗しました (Target=$instTarget / ExitCode=$rcInst)。ログ上部のエラー内容をご確認ください。"
                }
            }

            $instOutDir = Join-Path $TargetDir 'publish\Installer'
            if ($ChkPublishApp.Checked) {
                $appSetupExe = Join-Path $instOutDir 'PhotoTools_Setup.exe'
                if (Test-Path -LiteralPath $appSetupExe) {
                    & $appendLog "単一EXE出力成功: $appSetupExe"
                    [void]$singleExeLaunchList.Add($appSetupExe)
                }
            }
            if ($ChkPublishGiga.Checked) {
                $gigaSetupExe = Join-Path $instOutDir 'GigaFileUploader_Setup.exe'
                if (Test-Path -LiteralPath $gigaSetupExe) {
                    & $appendLog "単一EXE出力成功: $gigaSetupExe"
                    [void]$singleExeLaunchList.Add($gigaSetupExe)
                }
            }
            if ($ChkPublishLegacy.Checked) {
                $legacySetupExe = Join-Path $instOutDir 'LegacyAccountScanner_Setup.exe'
                if (Test-Path -LiteralPath $legacySetupExe) {
                    & $appendLog "単一EXE出力成功: $legacySetupExe"
                    [void]$singleExeLaunchList.Add($legacySetupExe)
                }
            }
        }

        if ($needClickOnce) {
            $resolveAndSaveNextClickOnceRev = {
                param([string]$PubxmlPath, [string]$PublishedDir)
                $baseMajorMinorBuild = '1.2.2'
                $profileRev = 1
                if (Test-Path -LiteralPath $PubxmlPath) {
                    try {
                        $pxRaw = [System.IO.File]::ReadAllText($PubxmlPath, [System.Text.Encoding]::UTF8)
                        if ($pxRaw -match '<ApplicationVersion>\s*(\d+\.\d+\.\d+)') { $baseMajorMinorBuild = $Matches[1] }
                        $rv = 0
                        if ($pxRaw -match '<ApplicationRevision>\s*(\d+)\s*</ApplicationRevision>' -and [int]::TryParse($Matches[1], [ref]$rv) -and $rv -ge 0) {
                            $profileRev = $rv
                        }
                    } catch {}
                }
                if (Test-Path -LiteralPath $PublishedDir) {
                    try {
                        $manifests = @(Get-ChildItem -LiteralPath $PublishedDir -Filter '*.application' -File -ErrorAction SilentlyContinue)
                        foreach ($mf in $manifests) {
                            $mTxt = Get-Content -LiteralPath $mf.FullName -Raw -Encoding UTF8
                            if ($mTxt -match 'assemblyIdentity[^>]+version="(\d+\.\d+\.\d+)\.(\d+)"') {
                                $pubPrefix = $Matches[1]
                                $pubRev = [int]$Matches[2]
                                if ($pubPrefix -eq $baseMajorMinorBuild -and $pubRev -ge $profileRev) {
                                    $profileRev = $pubRev + 1
                                }
                            }
                        }
                    } catch {}
                }
                # 次回以降も確実に上がるよう .pubxml の ApplicationRevision を更新保存
                if (Test-Path -LiteralPath $PubxmlPath) {
                    try {
                        $xmlRaw = Get-Content -LiteralPath $PubxmlPath -Raw -Encoding UTF8
                        $xmlUpdated = [System.Text.RegularExpressions.Regex]::Replace(
                            $xmlRaw,
                            '<ApplicationRevision>\d+</ApplicationRevision>',
                            "<ApplicationRevision>$profileRev</ApplicationRevision>"
                        )
                        [System.IO.File]::WriteAllText($PubxmlPath, $xmlUpdated, [System.Text.Encoding]::UTF8)
                    } catch {}
                }
                return $profileRev
            }

            $copyCleanClickOnceOutput = {
                param([string]$StageDir, [string]$ReleaseRootDir, [string]$OutDir)
                $srcDir = ''
                if (Test-Path -LiteralPath (Join-Path $StageDir 'setup.exe')) {
                    $srcDir = $StageDir
                } elseif (Test-Path -LiteralPath $ReleaseRootDir) {
                    $hit = Get-ChildItem -LiteralPath $ReleaseRootDir -Filter 'setup.exe' -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1
                    if ($null -ne $hit) { $srcDir = $hit.DirectoryName }
                }
                if ([string]::IsNullOrWhiteSpace($srcDir)) { return $false }
                if (Test-Path -LiteralPath $OutDir) { Remove-Item -LiteralPath $OutDir -Recurse -Force -ErrorAction SilentlyContinue }
                New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
                Copy-Item -LiteralPath (Join-Path $srcDir 'setup.exe') -Destination $OutDir -Force
                foreach ($af in @(Get-ChildItem -LiteralPath $srcDir -Filter '*.application' -File -ErrorAction SilentlyContinue)) {
                    Copy-Item -LiteralPath $af.FullName -Destination $OutDir -Force
                }
                $appFilesSrc = Join-Path $srcDir 'Application Files'
                if (Test-Path -LiteralPath $appFilesSrc) {
                    Copy-Item -LiteralPath $appFilesSrc -Destination (Join-Path $OutDir 'Application Files') -Recurse -Force
                }
                return (Test-Path -LiteralPath (Join-Path $OutDir 'setup.exe'))
            }

            $dotNet11BootCode = ''
            $bootHelper = Join-Path $TargetDir 'updater\ResolveDotNet11Bootstrapper.ps1'
            if (Test-Path -LiteralPath $bootHelper) {
                try {
                    $detectedCode = (& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $bootHelper 2>$null | Select-Object -First 1)
                    if (-not [string]::IsNullOrWhiteSpace([string]$detectedCode)) {
                        $dotNet11BootCode = ([string]$detectedCode).Trim()
                        & $appendLog "[前提条件] .NET 11 Desktop Runtime Bootstrapper 検出: $dotNet11BootCode (未導入PCでは自動ダウンロード)"
                    }
                } catch {}
            }
            $bootArg = if (-not [string]::IsNullOrWhiteSpace($dotNet11BootCode)) { " /p:DotNet11BootstrapperCode=`"$dotNet11BootCode`"" } else { '' }
            $cleanHelper = Join-Path $TargetDir 'updater\CleanOldClickOnceVersions.ps1'

            if ($ChkPublishApp.Checked) {
                $appPubDir = (Join-Path $TargetDir 'publish\ClickOnce').TrimEnd('\')
                $appPubxml = Join-Path $TargetDir 'src\PhotoTools.App\My Project\PublishProfiles\ClickOnceProfile.pubxml'
                $appStage  = Join-Path $TargetDir 'src\PhotoTools.App\bin\Release\net11.0-windows\win-x64\app.publish'
                $appNextRev = & $resolveAndSaveNextClickOnceRev $appPubxml $appPubDir
                if (Test-Path -LiteralPath $appStage) { Remove-Item -LiteralPath $appStage -Recurse -Force -ErrorAction SilentlyContinue }
                & $appendLog '------------------------------------------------------------'
                & $appendLog "[ClickOnce発行] PhotoTools 本体 (軽量フレームワーク依存 / Revision=$appNextRev) -> $appPubDir"
                $appArgs = "`"src\PhotoTools.App\PhotoTools.App.vbproj`" /t:Publish /p:Configuration=Release /p:PublishProtocol=ClickOnce /p:PublishProfile=`"$appPubxml`" /p:PublishProfileFullPath=`"$appPubxml`" /p:ApplicationRevision=$appNextRev /p:SelfContained=False /p:BootstrapperEnabled=True /p:GenerateBootstrapper=True /p:BootstrapperComponentsLocation=HomeSite /p:IsWebBootstrapper=True$bootArg /m /v:minimal"
                $rcApp = Invoke-ExternalProcessLogged `
                    -FileName $msBuild `
                    -Arguments $appArgs `
                    -WorkingDirectory $TargetDir `
                    -LogCallback $appendLog
                if ($rcApp -ne 0) {
                    throw "PhotoTools 本体の ClickOnce 発行に失敗しました (ExitCode=$rcApp)。ログ上部のエラー内容をご確認ください。"
                }
                $copiedApp = & $copyCleanClickOnceOutput $appStage (Join-Path $TargetDir 'src\PhotoTools.App\bin\Release') $appPubDir
                if (Test-Path -LiteralPath $cleanHelper) {
                    try { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $cleanHelper -PublishedDir $appPubDir 2>$null | Out-Null } catch {}
                }
                $appSetup = Join-Path $appPubDir 'setup.exe'
                if ($copiedApp -and (Test-Path -LiteralPath $appSetup)) {
                    & $appendLog "発行成功: $appSetup"
                    [void]$clickOnceLaunchList.Add($appSetup)
                } else {
                    throw "PhotoTools 本体の setup.exe が生成されませんでした。Visual Studio の [ClickOnce 発行ツール] コンポーネントを確認してください。"
                }
                try {
                    $localStateDir = Join-Path $env:LOCALAPPDATA 'PhotoTools_Net'
                    if (-not (Test-Path -LiteralPath $localStateDir)) { New-Item -ItemType Directory -Path $localStateDir -Force | Out-Null }
                    [System.IO.File]::WriteAllText((Join-Path $localStateDir 'clickonce_update_source.txt'), $appPubDir, [System.Text.Encoding]::UTF8)
                } catch {}
            }

            if ($ChkPublishGiga.Checked) {
                $gigaPubDir = (Join-Path $TargetDir 'publish\ClickOnce_GigaFile').TrimEnd('\')
                $gigaPubxml = Join-Path $TargetDir 'src\PhotoTools.GigaFile\My Project\PublishProfiles\ClickOnceProfile.pubxml'
                $gigaStage  = Join-Path $TargetDir 'src\PhotoTools.GigaFile\bin\Release\net11.0-windows\win-x64\app.publish'
                $gigaNextRev = & $resolveAndSaveNextClickOnceRev $gigaPubxml $gigaPubDir
                if (Test-Path -LiteralPath $gigaStage) { Remove-Item -LiteralPath $gigaStage -Recurse -Force -ErrorAction SilentlyContinue }
                & $appendLog '------------------------------------------------------------'
                & $appendLog "[ClickOnce発行] ギガファイル便単体 (軽量フレームワーク依存 / Revision=$gigaNextRev) -> $gigaPubDir"
                $gigaArgs = "`"src\PhotoTools.GigaFile\PhotoTools.GigaFile.vbproj`" /t:Publish /p:Configuration=Release /p:PublishProtocol=ClickOnce /p:PublishProfile=`"$gigaPubxml`" /p:PublishProfileFullPath=`"$gigaPubxml`" /p:ApplicationRevision=$gigaNextRev /p:SelfContained=False /p:BootstrapperEnabled=True /p:GenerateBootstrapper=True /p:BootstrapperComponentsLocation=HomeSite /p:IsWebBootstrapper=True$bootArg /m /v:minimal"
                $rcGiga = Invoke-ExternalProcessLogged `
                    -FileName $msBuild `
                    -Arguments $gigaArgs `
                    -WorkingDirectory $TargetDir `
                    -LogCallback $appendLog
                if ($rcGiga -ne 0) {
                    throw "ギガファイル便単体の ClickOnce 発行に失敗しました (ExitCode=$rcGiga)。"
                }
                $copiedGiga = & $copyCleanClickOnceOutput $gigaStage (Join-Path $TargetDir 'src\PhotoTools.GigaFile\bin\Release') $gigaPubDir
                if (Test-Path -LiteralPath $cleanHelper) {
                    try { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $cleanHelper -PublishedDir $gigaPubDir 2>$null | Out-Null } catch {}
                }
                $gigaSetup = Join-Path $gigaPubDir 'setup.exe'
                if ($copiedGiga -and (Test-Path -LiteralPath $gigaSetup)) {
                    & $appendLog "発行成功: $gigaSetup"
                    [void]$clickOnceLaunchList.Add($gigaSetup)
                } else {
                    throw "ギガファイル便単体の setup.exe が生成されませんでした。Visual Studio の [ClickOnce 発行ツール] コンポーネントを確認してください。"
                }
                try {
                    $localStateDir = Join-Path $env:LOCALAPPDATA 'PhotoTools_Net'
                    if (-not (Test-Path -LiteralPath $localStateDir)) { New-Item -ItemType Directory -Path $localStateDir -Force | Out-Null }
                    [System.IO.File]::WriteAllText((Join-Path $localStateDir 'clickonce_giga_update_source.txt'), $gigaPubDir, [System.Text.Encoding]::UTF8)
                } catch {}
            }
        }

        if ($ChkRunTests.Checked) {
            & $appendLog '------------------------------------------------------------'
            & $appendLog '[自動テスト] PhotoTools.Tests を実行中...'
            $rcTest = Invoke-ExternalProcessLogged `
                -FileName 'dotnet' `
                -Arguments 'run --project "tests\PhotoTools.Tests\PhotoTools.Tests.vbproj" -c Release' `
                -WorkingDirectory $TargetDir `
                -LogCallback $appendLog
            if ($rcTest -ne 0) {
                & $appendLog "[WARN] 自動テストが失敗しました (ExitCode=$rcTest)"
            } else {
                & $appendLog '[PASS] 自動テスト完了'
            }
        }

        $launchTargets = @()
        if ($singleExeLaunchList.Count -gt 0) {
            $launchTargets = @($singleExeLaunchList.ToArray())
        } elseif ($clickOnceLaunchList.Count -gt 0) {
            $launchTargets = @($clickOnceLaunchList.ToArray())
        }
        if ($ChkAutoSetup.Checked -and $launchTargets.Count -gt 0) {
            & $appendLog '------------------------------------------------------------'
            foreach ($setupExe in $launchTargets) {
                & $appendLog "[Step 3/3] インストーラー起動: $setupExe"
                Start-Process -FilePath $setupExe -WorkingDirectory (Split-Path -Parent $setupExe)
            }
        }
    }

    $runFullZipUpdate = {
        $targetDir = $TxtTargetDir.Text.Trim()
        if ([string]::IsNullOrWhiteSpace($targetDir)) {
            [System.Windows.Forms.MessageBox]::Show($Form, '更新先フォルダを指定してください。', '確認', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }

        $zipPath = ''
        if ($CmbZipFiles.SelectedIndex -ge 0 -and $CmbZipFiles.SelectedIndex -lt $zipCandidates.Count) {
            $zipPath = [string]$zipCandidates[$CmbZipFiles.SelectedIndex]
        }
        if ([string]::IsNullOrWhiteSpace($zipPath) -or -not (Test-Path -LiteralPath $zipPath)) {
            [System.Windows.Forms.MessageBox]::Show($Form, '適用する PhotoTools_Net の ZIP ファイルが見つかりません。ダウンロードフォルダを確認するか「直接選択」してください。', 'ZIP未選択', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }

        try { & $persistSettings } catch { }
        & $setBusy $true
        $tempExtract = Join-Path ([System.IO.Path]::GetTempPath()) ('PhotoToolsNetUpdate_' + [Guid]::NewGuid().ToString('N'))

        try {
            & $appendLog '============================================================'
            & $appendLog "VB.NET版 更新開始: $zipPath"
            & $appendLog "更新先フォルダ: $targetDir"

            New-Item -ItemType Directory -Path $tempExtract -Force | Out-Null
            [System.IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $tempExtract)

            $resolved = Resolve-NetPackageRootInExtractedDir -ExtractDir $tempExtract
            $srcRoot = $resolved.RootPath
            & $appendLog "ZIPルート判定: $($resolved.Reason)"

            if (-not (Test-Path -LiteralPath (Join-Path $srcRoot 'PhotoTools.sln'))) {
                throw "選択されたZIP内に PhotoTools.sln が見つかりませんでした。PS版のZIPなど別パッケージを指定していないかご確認ください。"
            }

            if (-not (Test-Path -LiteralPath $targetDir)) {
                New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
            }

            if ($ChkBackup.Checked) {
                [void](Create-NetSourceBackup -TargetDir $targetDir -KeepCount 5 -LogCallback $appendLog)
            }

            $srcMap = Get-RelativeFileMap -RootDir $srcRoot -SkipProtected
            $dstMap = Get-RelativeFileMap -RootDir $targetDir -SkipProtected

            $added = 0
            $updated = 0
            $unchanged = 0

            foreach ($key in $srcMap.Keys) {
                $srcEnt = $srcMap[$key]
                $destPath = Join-Path $targetDir $srcEnt.RelPath
                $destParent = Split-Path -Parent $destPath
                if (-not (Test-Path -LiteralPath $destParent)) {
                    New-Item -ItemType Directory -Path $destParent -Force | Out-Null
                }

                if (Test-Path -LiteralPath $destPath) {
                    $hSrc = Get-FileSha256 -FilePath $srcEnt.FullPath
                    $hDst = Get-FileSha256 -FilePath $destPath
                    if ($hSrc -eq $hDst) {
                        $unchanged++
                        continue
                    }
                    Copy-Item -LiteralPath $srcEnt.FullPath -Destination $destPath -Force
                    try { [System.IO.File]::SetLastWriteTime($destPath, [DateTime]::Now) } catch { }
                    $updated++
                } else {
                    Copy-Item -LiteralPath $srcEnt.FullPath -Destination $destPath -Force
                    try { [System.IO.File]::SetLastWriteTime($destPath, [DateTime]::Now) } catch { }
                    $added++
                }
                if ($ChkUnblock.Checked) {
                    try { Unblock-File -LiteralPath $destPath -ErrorAction SilentlyContinue } catch { }
                }
            }

            & $appendLog ("[Step 1/3] ソース反映完了: 新規 {0}件 / 更新 {1}件 / 変更なし {2}件" -f $added, $updated, $unchanged)

            if ($ChkDeleteObsolete.Checked) {
                $obsolete = New-Object System.Collections.ArrayList
                foreach ($key in $dstMap.Keys) {
                    if (-not $srcMap.ContainsKey($key)) {
                        [void]$obsolete.Add($dstMap[$key])
                    }
                }
                if ($obsolete.Count -gt 0) {
                    $toDelete = @(Show-ObsoleteFilesConfirmDialog -Owner $Form -ObsoleteEntries @($obsolete))
                    $delCnt = 0
                    foreach ($relDel in $toDelete) {
                        $fp = Join-Path $targetDir $relDel
                        if (Test-Path -LiteralPath $fp) {
                            Remove-Item -LiteralPath $fp -Force -ErrorAction SilentlyContinue
                            $delCnt++
                        }
                    }
                    if ($delCnt -gt 0) {
                        & $appendLog "不要ソースファイルを $delCnt 件削除しました。"
                    }
                }
            }

            & $refreshEnvironment
            $newVer = Get-CurrentClickOnceVersionLabel -TargetDir $targetDir
            & $appendLog "更新後バージョン定義: v$newVer"

            if ($ChkAutoBuild.Checked) {
                & $runBuildAndPublish $targetDir
            }

            & $appendLog '=== すべての更新処理が完了しました ==='
            $pubModeDone = & $getSelectedPublishMode
            $pubLabel = if ($pubModeDone -eq 'Installer') { '単一インストーラー生成' } elseif ($pubModeDone -eq 'Both') { '単一インストーラー＆ClickOnce発行' } else { 'ClickOnce発行' }
            $doneMsg = if ($ChkAutoBuild.Checked -and $ChkAutoSetup.Checked) {
                "VB.NET版 (v$newVer) のZIP展開・ビルド・${pubLabel}が完了し、インストーラーを起動しました。`r`n画面に従ってインストール／アップデートを完了してください。"
            } elseif ($ChkAutoBuild.Checked) {
                "VB.NET版 (v$newVer) のZIP展開・ビルド・${pubLabel}が完了しました。`r`npublish フォルダからインストーラーを実行できます。"
            } else {
                "VB.NET版 (v$newVer) のソース展開が完了しました。"
            }
            [System.Windows.Forms.MessageBox]::Show($Form, $doneMsg, '更新完了', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
        } catch {
            & $appendLog ("[ERROR] $($_.Exception.Message)")
            [System.Windows.Forms.MessageBox]::Show($Form, "更新処理中にエラーが発生しました:`r`n`r`n$($_.Exception.Message)", '更新エラー', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        } finally {
            if (Test-Path -LiteralPath $tempExtract) {
                Remove-Item -LiteralPath $tempExtract -Recurse -Force -ErrorAction SilentlyContinue
            }
            & $setBusy $false
        }
    }

    # イベントハンドラ
    $ChkAutoBuild.Add_CheckedChanged({ & $refreshBuildOptions })
    $CmbPublishMode.Add_SelectedIndexChanged({ & $refreshEnvironment })

    $BtnBrowseDl.Add_Click({
        $fbd = New-Object System.Windows.Forms.FolderBrowserDialog
        if (Test-Path -LiteralPath $TxtDlDir.Text.Trim()) { $fbd.SelectedPath = $TxtDlDir.Text.Trim() }
        if ($fbd.ShowDialog($Form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $TxtDlDir.Text = $fbd.SelectedPath
            & $refreshZipCandidates ''
        }
        $fbd.Dispose()
    })

    $BtnRescanZip.Add_Click({ & $refreshZipCandidates '' })

    $BtnPickZip.Add_Click({
        $ofd = New-Object System.Windows.Forms.OpenFileDialog
        $ofd.Filter = 'ZIPファイル (*.zip)|*.zip|すべてのファイル (*.*)|*.*'
        if (Test-Path -LiteralPath $TxtDlDir.Text.Trim()) { $ofd.InitialDirectory = $TxtDlDir.Text.Trim() }
        if ($ofd.ShowDialog($Form) -eq [System.Windows.Forms.DialogResult]::OK) {
            & $refreshZipCandidates $ofd.FileName
        }
        $ofd.Dispose()
    })

    $BtnDownloadGitHub.Add_Click({
        if ($Script:IsBusy) { return }
        $repo = $TxtGitHubRepo.Text.Trim()
        if ([string]::IsNullOrWhiteSpace($repo)) {
            [System.Windows.Forms.MessageBox]::Show($Form, 'GitHubリポジトリ（owner/repo または URL）を入力してください。', '入力確認', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        try { & $persistSettings } catch { }
        & $setBusy $true
        try {
            $zipPath = Invoke-GitHubZipDownload `
                -RepoInput $repo `
                -Branch $TxtBranch.Text.Trim() `
                -Token $TxtGitHubPat.Text `
                -DownloadDir $TxtDlDir.Text.Trim() `
                -LogCallback $appendLog
            & $refreshZipCandidates $zipPath
            & $appendLog "GitHubからZIPを取得しました: $zipPath"
        } catch {
            & $appendLog "[ERROR] $($_.Exception.Message)"
            [System.Windows.Forms.MessageBox]::Show($Form, $_.Exception.Message, 'GitHub取得エラー', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        } finally {
            & $setBusy $false
        }
    })

    $BtnBrowseTarget.Add_Click({
        $fbd = New-Object System.Windows.Forms.FolderBrowserDialog
        if (Test-Path -LiteralPath $TxtTargetDir.Text.Trim()) { $fbd.SelectedPath = $TxtTargetDir.Text.Trim() }
        if ($fbd.ShowDialog($Form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $TxtTargetDir.Text = $fbd.SelectedPath
            & $refreshEnvironment
        }
        $fbd.Dispose()
    })

    $BtnRunFullUpdate.Add_Click({
        if ($Script:IsBusy) { return }
        & $runFullZipUpdate
    })

    $BtnBuildOnly.Add_Click({
        if ($Script:IsBusy) { return }
        $targetDir = $TxtTargetDir.Text.Trim()
        if ([string]::IsNullOrWhiteSpace($targetDir) -or -not (Test-Path -LiteralPath (Join-Path $targetDir 'PhotoTools.sln'))) {
            [System.Windows.Forms.MessageBox]::Show($Form, "指定フォルダに PhotoTools.sln が見つかりません:`r`n$targetDir", '確認', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        try { & $persistSettings } catch { }
        & $setBusy $true
        try {
            & $appendLog '============================================================'
            & $appendLog "現在フォルダから再ビルド＆発行を開始: $targetDir (形式=$(& $getSelectedPublishMode))"
            & $runBuildAndPublish $targetDir
            & $appendLog '=== 再ビルド＆発行が完了しました ==='
            [System.Windows.Forms.MessageBox]::Show($Form, 'ビルドおよびインストーラー発行が完了しました。', '完了', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
        } catch {
            & $appendLog "[ERROR] $($_.Exception.Message)"
            [System.Windows.Forms.MessageBox]::Show($Form, "ビルド・発行中にエラーが発生しました:`r`n`r`n$($_.Exception.Message)", 'エラー', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        } finally {
            & $setBusy $false
        }
    })

    $BtnOpenPublishDir.Add_Click({
        $pubModeNow = & $getSelectedPublishMode
        $preferred = if ($pubModeNow -eq 'ClickOnce') { 'publish\ClickOnce' } else { 'publish\Installer' }
        $pubDir = Join-Path $TxtTargetDir.Text.Trim() $preferred
        if (-not (Test-Path -LiteralPath $pubDir)) {
            $pubDir = Join-Path $TxtTargetDir.Text.Trim() 'publish'
        }
        if (Test-Path -LiteralPath $pubDir) {
            Start-Process 'explorer.exe' -ArgumentList "`"$pubDir`""
        } else {
            [System.Windows.Forms.MessageBox]::Show($Form, 'まだ publish フォルダが作成されていません。先にビルド＆発行を実行してください。', '確認', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
        }
    })

    $BtnClose.Add_Click({
        try { & $persistSettings } catch { }
        $Form.Close()
    })

    $Form.Add_Shown({
        try {
            $Form.TopMost = $true
            $Form.Activate()
            $Form.TopMost = $false
        } catch { }
        try { & $refreshBuildOptions } catch { & $appendLog "[WARN] $($_.Exception.Message)" }
        try { & $refreshEnvironment } catch { & $appendLog "[WARN] $($_.Exception.Message)" }
        try { & $refreshZipCandidates '' } catch { & $appendLog "[WARN] $($_.Exception.Message)" }
        & $appendLog 'PhotoTools VB.NET版 自動更新・発行ツールを起動しました。'
        if ($Script:AutoMigratedFromClickOnce) {
            & $appendLog '[自動切替] 旧ClickOnce設定(AppData\Local\Apps\2.0)を検出したため、D:\PhotoTools へ配置する「単一ファイルインストーラー (.exe)」モードへ自動切替しました。'
        }
    })

    [void]$Form.ShowDialog()
    $Form.Dispose()
}

if ($MyInvocation.InvocationName -ne '.') {
    try {
        Show-PhotoToolsNetUpdaterGui
    } catch {
        $errText = "PhotoTools VB.NET版 自動更新ツールで予期しないエラーが発生しました。`r`n`r`n$($_.Exception.Message)`r`n$($_.ScriptStackTrace)"
        try { Write-Utf8BomText -Path $Script:ErrorLogPath -Content $errText } catch { }
        [System.Windows.Forms.MessageBox]::Show($errText, 'PhotoToolsNetUpdater エラー', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        exit 1
    }
}
