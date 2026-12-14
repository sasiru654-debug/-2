#requires -Version 5.1
# ==============================================================================
# CleanOldClickOnceVersions.ps1
# ClickOnce の Application Files 配下から最新バージョン以外の過去フォルダを自動削除
# - *.application マニフェストが参照している現行フォルダのみを残すため安全
# ==============================================================================
param(
    [Parameter(Mandatory = $true)]
    [string]$PublishedDir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'SilentlyContinue'

$dir = $PublishedDir.Trim().Trim('"').TrimEnd('\')
if ([string]::IsNullOrWhiteSpace($dir) -or -not (Test-Path -LiteralPath $dir -PathType Container)) {
    exit 0
}

$appFilesDir = Join-Path $dir 'Application Files'
if (-not (Test-Path -LiteralPath $appFilesDir -PathType Container)) {
    exit 0
}

# 現行 .application マニフェストが参照するフォルダ名を特定
$activeFolders = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
$manifests = @(Get-ChildItem -LiteralPath $dir -Filter '*.application' -File -ErrorAction SilentlyContinue)
foreach ($mf in $manifests) {
    try {
        $raw = [System.IO.File]::ReadAllText($mf.FullName, [System.Text.Encoding]::UTF8)
        $matchesAll = [System.Text.RegularExpressions.Regex]::Matches($raw, 'Application Files[\\/]([^\\/"<>]+)[\\/]')
        foreach ($m in $matchesAll) {
            if ($m.Groups.Count -ge 2) {
                $fn = $m.Groups[1].Value.Trim()
                if (-not [string]::IsNullOrWhiteSpace($fn)) {
                    [void]$activeFolders.Add($fn)
                }
            }
        }
    } catch {}
}

# マニフェストから特定できなかった場合は、誤削除防止のため更新日時が最新の1フォルダのみ保持
$subDirs = @(Get-ChildItem -LiteralPath $appFilesDir -Directory -ErrorAction SilentlyContinue | Sort-Object -Property LastWriteTimeUtc -Descending)
if ($subDirs.Count -le 1) {
    exit 0
}

if ($activeFolders.Count -eq 0) {
    [void]$activeFolders.Add($subDirs[0].Name)
}

foreach ($sd in $subDirs) {
    if (-not $activeFolders.Contains($sd.Name)) {
        try {
            Remove-Item -LiteralPath $sd.FullName -Recurse -Force -ErrorAction SilentlyContinue
        } catch {}
    }
}
exit 0
