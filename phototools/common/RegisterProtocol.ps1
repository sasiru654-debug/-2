#requires -Version 5.1
# ==============================================================================
# RegisterProtocol.ps1 - PS版 photoinfo:// URLプロトコル登録（カスタムアイコン対応） (UTF-8 BOM / CRLF)
# ==============================================================================
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$commonDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($commonDir)) { $commonDir = $PSScriptRoot }
$rootDir = Split-Path -Parent $commonDir

$iconPath     = Join-Path $rootDir "icons\phototools.ico"
$launchVbs    = Join-Path $rootDir "common\LaunchHidden.vbs"
$openScript   = Join-Path $rootDir "common\OpenFromProtocol.ps1"

if (-not ("PhotoToolsProtoNotify" -as [type])) {
    $protoNotifySrc = @"
using System;
using System.Runtime.InteropServices;

public static class PhotoToolsProtoNotify
{
    [DllImport("shell32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
"@
    Add-Type -TypeDefinition $protoNotifySrc -ErrorAction SilentlyContinue
}

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  PhotoTools (PS版) photoinfo:// URLプロトコル登録" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

if (-not (Test-Path -LiteralPath $openScript)) {
    Write-Host "[ERROR] OpenFromProtocol.ps1 が見つかりません: $openScript" -ForegroundColor Red
    exit 1
}

foreach ($p in @($iconPath, $launchVbs, $openScript)) {
    if (Test-Path -LiteralPath $p) {
        try { Unblock-File -LiteralPath $p -ErrorAction SilentlyContinue } catch {}
    }
}

$resolvedIcon = if (Test-Path -LiteralPath $iconPath) { $iconPath } else { "imageres.dll,-5302" }
$baseKey = "Registry::HKEY_CURRENT_USER\Software\Classes\photoinfo"
$iconKey = Join-Path $baseKey "DefaultIcon"
$cmdKey  = Join-Path $baseKey "shell\open\command"

$cmdValue = if (Test-Path -LiteralPath $launchVbs) {
    "wscript.exe `"$launchVbs`" `"$openScript`" `"%1`""
} else {
    "powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$openScript`" -Uri `"%1`""
}

New-Item -Path $baseKey -Force | Out-Null
Set-Item -Path $baseKey -Value "URL:PhotoTools PhotoInfo Protocol"
Set-ItemProperty -Path $baseKey -Name "URL Protocol" -Value "" -Type String

New-Item -Path $iconKey -Force | Out-Null
Set-Item -Path $iconKey -Value $resolvedIcon

New-Item -Path $cmdKey -Force | Out-Null
Set-Item -Path $cmdKey -Value $cmdValue

try {
    [PhotoToolsProtoNotify]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
} catch {}

Write-Host "[OK] URLプロトコル photoinfo:// を登録しました。" -ForegroundColor Green
Write-Host "  アイコン : $resolvedIcon"
Write-Host "  コマンド : $cmdValue"
