#requires -Version 5.1
# ==============================================================================
# NextClickOnceRevision.ps1 - ClickOnce リビジョン自動インクリメント補助 (UTF-8 BOM / CRLF)
# ==============================================================================
param(
    [Parameter(Mandatory = $true)][string]$PubxmlPath,
    [string]$PublishedDir = ""
)

$ErrorActionPreference = "SilentlyContinue"
$baseVersion = "1.2.2"
$rev = 1

if (Test-Path -LiteralPath $PubxmlPath) {
    [xml]$xml = Get-Content -LiteralPath $PubxmlPath -Raw -Encoding UTF8
    if ($null -ne $xml -and $null -ne $xml.Project -and $null -ne $xml.Project.PropertyGroup) {
        $av = [string]$xml.Project.PropertyGroup.ApplicationVersion
        if ($av -match '^(\d+\.\d+\.\d+)') {
            $baseVersion = $Matches[1]
        }
        $parsedRev = 0
        if ([int]::TryParse([string]$xml.Project.PropertyGroup.ApplicationRevision, [ref]$parsedRev) -and $parsedRev -ge 0) {
            $rev = $parsedRev
        }
    }
}

if (-not [string]::IsNullOrWhiteSpace($PublishedDir) -and (Test-Path -LiteralPath $PublishedDir)) {
    $manifests = @(Get-ChildItem -LiteralPath $PublishedDir -Filter "*.application" -File -ErrorAction SilentlyContinue)
    foreach ($mf in $manifests) {
        $txt = Get-Content -LiteralPath $mf.FullName -Raw -Encoding UTF8
        if ($txt -match 'assemblyIdentity[^>]+version="(\d+\.\d+\.\d+)\.(\d+)"') {
            $pubBase = $Matches[1]
            $pubRev = [int]$Matches[2]
            if ($pubBase -eq $baseVersion -and $pubRev -ge $rev) {
                $rev = $pubRev + 1
            }
        }
    }
}

if (Test-Path -LiteralPath $PubxmlPath) {
    $raw = Get-Content -LiteralPath $PubxmlPath -Raw -Encoding UTF8
    $updated = [System.Text.RegularExpressions.Regex]::Replace(
        $raw,
        '<ApplicationRevision>\d+</ApplicationRevision>',
        "<ApplicationRevision>$rev</ApplicationRevision>"
    )
    [System.IO.File]::WriteAllText($PubxmlPath, $updated, [System.Text.Encoding]::UTF8)
}

Write-Output $rev
