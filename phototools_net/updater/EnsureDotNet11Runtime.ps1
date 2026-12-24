#requires -Version 5.1
<#
.SYNOPSIS
    .NET 11 Desktop Runtime (x64) の導入状態を確認し、未導入時に自動インストールする。
.DESCRIPTION
    dotnet CLI および Program Files 配下の共有ランタイムフォルダを確認し、未導入であれば
    Microsoft 公式直リンク → winget → 公式ダウンロードページ案内 の順に導入を試みる。
    完了後に LaunchExeAfter が指定されていれば対象インストーラー等を引き続き起動する。
.PARAMETER LaunchExeAfter
    ランタイム確認・導入完了後に続けて起動する EXE のフルパス（任意）。
#>
# ==============================================================================
# EnsureDotNet11Runtime.ps1
# .NET 11 Desktop Runtime (x64) の導入有無を確認し、未導入なら自動ダウンロード＆インストールする
# ==============================================================================
param(
    [string]$LaunchExeAfter = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# .NET 11 Desktop Runtime (x64) が現在の PC に導入済みかを CLI と実フォルダの両面から判定する
function Test-DotNet11DesktopRuntimeInstalled {
    # 1. dotnet --list-runtimes で確認
    try {
        $out = & dotnet --list-runtimes 2>$null
        if ($LASTEXITCODE -eq 0 -and $null -ne $out) {
            foreach ($ln in @($out)) {
                if ([string]$ln -match '^Microsoft\.WindowsDesktop\.App\s+11\.') {
                    return $true
                }
            }
        }
    } catch {}

    # 2. 既定インストールディレクトリを直接確認（PATH未反映対策）
    $pf = $env:ProgramFiles
    if (-not [string]::IsNullOrWhiteSpace($pf)) {
        $sharedDir = Join-Path $pf 'dotnet\shared\Microsoft.WindowsDesktop.App'
        if (Test-Path -LiteralPath $sharedDir -PathType Container) {
            $hit = @(Get-ChildItem -LiteralPath $sharedDir -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -like '11.*' })
            if ($hit.Count -gt 0) { return $true }
        }
    }
    return $false
}

# 公式インストーラー直リンク・winget・公式Webページの3段階で .NET 11 Desktop Runtime 導入を試みる
function Install-DotNet11DesktopRuntime {
    Write-Host '[確認] .NET 11 Desktop Runtime (x64) が見つかりませんでした。自動ダウンロードを開始します...'

    # 方法1: Microsoft 公式直リンク (aka.ms) からインストーラーを取得して実行
    $urls = @(
        'https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe',
        'https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/11.0/windowsdesktop-runtime-latest-win-x64.exe'
    )
    $tmpExe = Join-Path ([System.IO.Path]::GetTempPath()) 'windowsdesktop-runtime-11-win-x64.exe'

    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    } catch {}

    $downloaded = $false
    foreach ($u in $urls) {
        try {
            Write-Host "ダウンロード中: $u"
            if (Test-Path -LiteralPath $tmpExe) { Remove-Item -LiteralPath $tmpExe -Force -ErrorAction SilentlyContinue }
            Invoke-WebRequest -Uri $u -OutFile $tmpExe -UseBasicParsing -MaximumRedirection 10 -ErrorAction Stop
            if ((Test-Path -LiteralPath $tmpExe) -and ((Get-Item -LiteralPath $tmpExe).Length -gt 1048576)) {
                $downloaded = $true
                break
            }
        } catch {
            Write-Host "  取得スキップ ($u): $($_.Exception.Message)"
        }
    }

    if ($downloaded) {
        try {
            Write-Host '.NET 11 Desktop Runtime (x64) をインストールしています...'
            $p = Start-Process -FilePath $tmpExe -ArgumentList '/install', '/passive', '/norestart' -Wait -PassThru
            if ($p.ExitCode -eq 0 -or $p.ExitCode -eq 3010) {
                Write-Host '.NET 11 Desktop Runtime (x64) のインストールが完了しました。'
                return $true
            }
            Write-Host "インストーラー終了コード: $($p.ExitCode)"
        } finally {
            if (Test-Path -LiteralPath $tmpExe) { Remove-Item -LiteralPath $tmpExe -Force -ErrorAction SilentlyContinue }
        }
    }

    # 方法2: winget フォールバック
    try {
        $wg = Get-Command winget.exe -ErrorAction SilentlyContinue
        if ($null -ne $wg) {
            Write-Host 'winget 経由で .NET 11 Desktop Runtime をインストールしています...'
            & winget.exe install --id Microsoft.DotNet.DesktopRuntime.11 --exact --accept-source-agreements --accept-package-agreements
            if ($LASTEXITCODE -eq 0) { return $true }
        }
    } catch {}

    # 方法3: ダウンロードページをブラウザで開く
    Write-Host '[案内] 自動ダウンロードに失敗したため、Microsoft 公式ダウンロードページを開きます。'
    try {
        Start-Process 'https://dotnet.microsoft.com/ja-jp/download/dotnet/11.0' | Out-Null
    } catch {}
    return $false
}

# メイン処理：ランタイム存在チェック → 未導入なら自動導入 → 任意で指定EXEを起動
if (-not (Test-DotNet11DesktopRuntimeInstalled)) {
    $ok = Install-DotNet11DesktopRuntime
    if (-not $ok -and -not (Test-DotNet11DesktopRuntimeInstalled)) {
        Write-Host '[エラー] .NET 11 Desktop Runtime (x64) の導入を完了できませんでした。導入後に再度実行してください。'
        exit 1
    }
} else {
    Write-Host '[OK] .NET 11 Desktop Runtime (x64) は導入済みです。'
}

if (-not [string]::IsNullOrWhiteSpace($LaunchExeAfter) -and (Test-Path -LiteralPath $LaunchExeAfter -PathType Leaf)) {
    Start-Process -FilePath $LaunchExeAfter | Out-Null
}
exit 0
