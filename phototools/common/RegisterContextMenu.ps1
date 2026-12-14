#requires -Version 5.1
# ==============================================================================
# RegisterContextMenu.ps1 - PS版 右クリックメニュー登録・アイコン更新・旧メモ項目整理 (UTF-8 BOM / CRLF)
# ==============================================================================
param(
    [switch]$SkipLegacyCleanup,
    [switch]$CleanupHklmOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$commonDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($commonDir)) { $commonDir = $PSScriptRoot }
$rootDir = Split-Path -Parent $commonDir

$iconPath     = Join-Path $rootDir "icons\phototools.ico"
$gigaIconPath = Join-Path $rootDir "icons\gigafile.ico"
$launchVbs    = Join-Path $rootDir "common\LaunchHidden.vbs"
$editorScript = Join-Path $rootDir "editor\PhotoInfoEditor.ps1"

if (-not ("PhotoToolsShellNotify" -as [type])) {
    $shellNotifySrc = @"
using System;
using System.Runtime.InteropServices;

public static class PhotoToolsShellNotify
{
    [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
"@
    Add-Type -TypeDefinition $shellNotifySrc -ErrorAction SilentlyContinue
}

function Invoke-ExplorerIconRefresh {
    try {
        [PhotoToolsShellNotify]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
    } catch {}
}

function Test-IsAdministrator {
    try {
        $id = [Security.Principal.WindowsIdentity]::GetCurrent()
        $pr = New-Object Security.Principal.WindowsPrincipal($id)
        return $pr.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    } catch {
        return $false
    }
}

function Get-RegistryDefaultString {
    param([string]$RegPath)
    try {
        $props = Get-ItemProperty -LiteralPath $RegPath -ErrorAction SilentlyContinue
        if ($null -ne $props -and $null -ne $props.PSObject.Properties["(default)"]) {
            return [string]$props."(default)"
        }
    } catch {}
    return ""
}

function Get-RegistryNamedString {
    param([string]$RegPath, [string]$Name)
    try {
        $props = Get-ItemProperty -LiteralPath $RegPath -Name $Name -ErrorAction SilentlyContinue
        if ($null -ne $props -and $null -ne $props.PSObject.Properties[$Name]) {
            return [string]$props.$Name
        }
    } catch {}
    return ""
}

function Remove-MatchingShellEntries {
    param(
        [string]$HivePrefix,
        [string[]]$SubRoots,
        [switch]$RemoveLegacyMemo,
        [switch]$RemoveOldPsProperty,
        [switch]$WhatIfScanOnly
    )
    $matches = New-Object System.Collections.Generic.List[string]
    foreach ($sub in $SubRoots) {
        $parent = "$HivePrefix\$sub"
        if (-not (Test-Path -LiteralPath $parent)) { continue }
        $children = @(Get-ChildItem -LiteralPath $parent -ErrorAction SilentlyContinue)
        foreach ($child in $children) {
            $keyName = $child.PSChildName
            # VB.NET版および今回の新規PS版キーは保護
            if ($keyName -ieq "PhotoToolsEdit" -or $keyName -ieq "PhotoToolsGigaFile" -or $keyName -ieq "PhotoToolsPS") {
                continue
            }
            $regPath = $child.PSPath
            $defVal  = (Get-RegistryDefaultString -RegPath $regPath).Trim()
            $muiVal  = (Get-RegistryNamedString -RegPath $regPath -Name "MUIVerb").Trim()
            $cmdPath = Join-Path $regPath "command"
            $cmdVal  = if (Test-Path -LiteralPath $cmdPath) { (Get-RegistryDefaultString -RegPath $cmdPath).Trim() } else { "" }

            $isLegacyMemo = (
                $defVal -like "*被写体情報メモ*" -or
                $muiVal -like "*被写体情報メモ*" -or
                $keyName -like "*被写体情報メモ*"
            )

            $isOldPsProp = (
                (
                    $defVal -eq "被写体プロパティ" -or
                    $muiVal -eq "被写体プロパティ"
                ) -and (
                    $cmdVal -like "*PhotoInfoEditor.ps1*" -or
                    $cmdVal -like "*MakePhotoInfo.bat*" -or
                    $cmdVal -like "*PhotoTools*" -or
                    [string]::IsNullOrWhiteSpace($cmdVal)
                )
            )

            $shouldHit = ($RemoveLegacyMemo -and $isLegacyMemo) -or ($RemoveOldPsProperty -and $isOldPsProp)
            if ($shouldHit) {
                $display = "$HivePrefix\$sub\$keyName ($defVal)"
                [void]$matches.Add($display)
                if (-not $WhatIfScanOnly) {
                    try {
                        Remove-Item -LiteralPath $regPath -Recurse -Force -ErrorAction Stop
                    } catch {
                        Write-Host "  [警告] 削除できませんでした: $display ($($_.Exception.Message))" -ForegroundColor Yellow
                    }
                }
            }
        }
    }
    return @($matches.ToArray())
}

$allShellSubRoots = @(
    "Directory\shell",
    "Directory\Background\shell",
    "Folder\shell",
    "*\shell",
    "Drive\shell"
)

if ($CleanupHklmOnly) {
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host "  HKLM 旧右クリックメニュー項目のクリーンアップ" -ForegroundColor Cyan
    Write-Host "============================================================" -ForegroundColor Cyan
    if (-not (Test-IsAdministrator)) {
        Write-Host "[ERROR] 管理者権限が必要です。" -ForegroundColor Red
        exit 1
    }
    $removedHklm = @(Remove-MatchingShellEntries -HivePrefix "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Classes" -SubRoots $allShellSubRoots -RemoveLegacyMemo -RemoveOldPsProperty)
    if ($removedHklm.Count -gt 0) {
        foreach ($r in $removedHklm) {
            Write-Host "  [削除済] $r" -ForegroundColor Green
        }
    } else {
        Write-Host "  削除対象の旧項目は見つかりませんでした。" -ForegroundColor Gray
    }
    Invoke-ExplorerIconRefresh
    Write-Host "[OK] 完了しました。" -ForegroundColor Green
    exit 0
}

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  PhotoTools (PS版) 右クリックメニュー・アイコン登録" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "ルートフォルダ : $rootDir"

if (-not (Test-Path -LiteralPath $editorScript)) {
    Write-Host "[ERROR] PhotoInfoEditor.ps1 が見つかりません: $editorScript" -ForegroundColor Red
    exit 1
}

# Mark-of-the-Web 解除
foreach ($p in @($iconPath, $gigaIconPath, $launchVbs, $editorScript)) {
    if (Test-Path -LiteralPath $p) {
        try { Unblock-File -LiteralPath $p -ErrorAction SilentlyContinue } catch {}
    }
}

$resolvedIcon = if (Test-Path -LiteralPath $iconPath) { $iconPath } else { "imageres.dll,-5302" }
Write-Host "設定アイコン   : $resolvedIcon"

# 1. HKCU 側の旧 PS版「被写体プロパティ」および旧「被写体情報メモを作成」を整理（重複防止）
$removedHkcu = @(Remove-MatchingShellEntries `
    -HivePrefix "Registry::HKEY_CURRENT_USER\Software\Classes" `
    -SubRoots $allShellSubRoots `
    -RemoveLegacyMemo:(-not $SkipLegacyCleanup) `
    -RemoveOldPsProperty)
if ($removedHkcu.Count -gt 0) {
    Write-Host ""
    Write-Host "旧メニュー項目を整理しました (HKCU):" -ForegroundColor Yellow
    foreach ($r in $removedHkcu) {
        Write-Host "  - 削除: $r" -ForegroundColor Yellow
    }
}

# 2. 新規 PS版「被写体プロパティ」をカスタムアイコン付きで登録
$dirCmd = if (Test-Path -LiteralPath $launchVbs) {
    "wscript.exe `"$launchVbs`" `"$editorScript`" -TargetPath `"%1`""
} else {
    "powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$editorScript`" -TargetPath `"%1`""
}
$bgCmd = if (Test-Path -LiteralPath $launchVbs) {
    "wscript.exe `"$launchVbs`" `"$editorScript`" -TargetPath `"%V`""
} else {
    "powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$editorScript`" -TargetPath `"%V`""
}

$targets = @(
    @{ Base = "Registry::HKEY_CURRENT_USER\Software\Classes\Directory\shell\PhotoToolsPS";            Cmd = $dirCmd; Label = "フォルダ右クリック" },
    @{ Base = "Registry::HKEY_CURRENT_USER\Software\Classes\Directory\Background\shell\PhotoToolsPS"; Cmd = $bgCmd;  Label = "フォルダ背景右クリック" }
)

foreach ($t in $targets) {
    New-Item -Path $t.Base -Force | Out-Null
    Set-Item -Path $t.Base -Value "被写体プロパティ"
    Set-ItemProperty -Path $t.Base -Name "MUIVerb" -Value "被写体プロパティ" -Type String
    Set-ItemProperty -Path $t.Base -Name "Icon" -Value $resolvedIcon -Type String

    $cmdKey = Join-Path $t.Base "command"
    New-Item -Path $cmdKey -Force | Out-Null
    Set-Item -Path $cmdKey -Value $t.Cmd
    Write-Host "[OK] 登録完了 ($($t.Label)): $($t.Base)" -ForegroundColor Green
}

# 3. 既存の「送る → ギガファイル便に送る.lnk」があればアイコンも最新化
if (Test-Path -LiteralPath $gigaIconPath) {
    try {
        $sendToDir = [Environment]::GetFolderPath("SendTo")
        $lnkName = ([char]0x30AE + [char]0x30AC + [char]0x30D5 + [char]0x30A1 + [char]0x30A4 + [char]0x30EB + [char]0x4FBF + [char]0x306B + [char]0x9001 + [char]0x308B + ".lnk")
        $lnkPath = Join-Path $sendToDir $lnkName
        if (Test-Path -LiteralPath $lnkPath) {
            $ws = New-Object -ComObject WScript.Shell
            $sc = $ws.CreateShortcut($lnkPath)
            $sc.IconLocation = $gigaIconPath
            $sc.Save()
            Write-Host "[OK] 送るショートカットのアイコンを更新しました: $lnkPath" -ForegroundColor Green
        }
    } catch {}
}

# 4. HKLM 側に旧「被写体情報メモを作成」や旧PS版「被写体プロパティ」が残っていないか検出
$hklmFound = @(Remove-MatchingShellEntries `
    -HivePrefix "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Classes" `
    -SubRoots $allShellSubRoots `
    -RemoveLegacyMemo:(-not $SkipLegacyCleanup) `
    -RemoveOldPsProperty `
    -WhatIfScanOnly)

if ($hklmFound.Count -gt 0) {
    Write-Host ""
    Write-Host "[注意] 管理者領域 (HKLM) に古い右クリックメニュー項目が残っています:" -ForegroundColor Yellow
    foreach ($f in $hklmFound) {
        Write-Host "  - $f" -ForegroundColor Yellow
    }
    if (Test-IsAdministrator) {
        $removedNow = @(Remove-MatchingShellEntries `
            -HivePrefix "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Classes" `
            -SubRoots $allShellSubRoots `
            -RemoveLegacyMemo:(-not $SkipLegacyCleanup) `
            -RemoveOldPsProperty)
        Write-Host "[OK] HKLM の旧項目を削除しました ($($removedNow.Count) 件)。" -ForegroundColor Green
    } else {
        Write-Host "管理者権限でこれらの旧項目を自動削除できます。" -ForegroundColor Cyan
        $ans = Read-Host "今すぐ管理者権限で削除しますか？ [Y/n]"
        if ([string]::IsNullOrWhiteSpace($ans) -or $ans.Trim().ToUpperInvariant().StartsWith("Y")) {
            try {
                $selfScript = $MyInvocation.MyCommand.Path
                $p = Start-Process -FilePath "powershell.exe" `
                    -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$selfScript`" -CleanupHklmOnly" `
                    -Verb RunAs -Wait -PassThru
                if ($p.ExitCode -eq 0) {
                    Write-Host "[OK] HKLM の旧項目を削除しました。" -ForegroundColor Green
                }
            } catch {
                Write-Host "[情報] 管理者昇格がキャンセルされたため、HKLM の旧項目はそのまま残っています。" -ForegroundColor Yellow
            }
        }
    }
}

# 5. Explorer へアイコンキャッシュ更新を通知
Invoke-ExplorerIconRefresh

Write-Host ""
Write-Host "[完了] PS版の右クリックメニューとアイコンの更新が完了しました。" -ForegroundColor Green
