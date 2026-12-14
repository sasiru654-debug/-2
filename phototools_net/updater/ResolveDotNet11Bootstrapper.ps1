#requires -Version 5.1
# ==============================================================================
# ResolveDotNet11Bootstrapper.ps1
# Visual Studio / Windows SDK に導入済みの ClickOnce Bootstrapper パッケージから
# .NET 11 Desktop Runtime (x64) の ProductCode を自動検出する (UTF-8 BOM / CRLF)
# ==============================================================================
Set-StrictMode -Version Latest
$ErrorActionPreference = 'SilentlyContinue'

$searchRoots = New-Object System.Collections.ArrayList

$pf86 = ${env:ProgramFiles(x86)}
$pf64 = $env:ProgramFiles

if (-not [string]::IsNullOrWhiteSpace($pf86)) {
    [void]$searchRoots.Add((Join-Path $pf86 'Microsoft SDKs\ClickOnce Bootstrapper\Packages'))
    $vsRoot86 = Join-Path $pf86 'Microsoft Visual Studio'
    if (Test-Path -LiteralPath $vsRoot86) {
        foreach ($d in @(Get-ChildItem -LiteralPath $vsRoot86 -Directory -ErrorAction SilentlyContinue)) {
            foreach ($ed in @(Get-ChildItem -LiteralPath $d.FullName -Directory -ErrorAction SilentlyContinue)) {
                [void]$searchRoots.Add((Join-Path $ed.FullName 'SDK\Bootstrapper\Packages'))
            }
        }
    }
}

if (-not [string]::IsNullOrWhiteSpace($pf64)) {
    $vsRoot64 = Join-Path $pf64 'Microsoft Visual Studio'
    if (Test-Path -LiteralPath $vsRoot64) {
        foreach ($d in @(Get-ChildItem -LiteralPath $vsRoot64 -Directory -ErrorAction SilentlyContinue)) {
            foreach ($ed in @(Get-ChildItem -LiteralPath $d.FullName -Directory -ErrorAction SilentlyContinue)) {
                [void]$searchRoots.Add((Join-Path $ed.FullName 'SDK\Bootstrapper\Packages'))
            }
        }
    }
}

$foundCode = ''
foreach ($root in $searchRoots) {
    if ([string]::IsNullOrWhiteSpace($root) -or -not (Test-Path -LiteralPath $root -PathType Container)) { continue }
    $pkgDirs = @(Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue)
    foreach ($pd in $pkgDirs) {
        $prodXml = Join-Path $pd.FullName 'product.xml'
        if (-not (Test-Path -LiteralPath $prodXml -PathType Leaf)) { continue }
        try {
            $raw = [System.IO.File]::ReadAllText($prodXml, [System.Text.Encoding]::UTF8)
            if ($raw -match 'ProductCode="(Microsoft\.NetCore\.DesktopRuntime\.11\.[^"]*x64)"') {
                $foundCode = $Matches[1].Trim()
                break
            }
        } catch {}
    }
    if (-not [string]::IsNullOrWhiteSpace($foundCode)) { break }
}

if (-not [string]::IsNullOrWhiteSpace($foundCode)) {
    Write-Output $foundCode
}
