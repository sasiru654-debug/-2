#requires -Version 5.1
# ==============================================================================
# BuildSingleFileInstaller.ps1
# PhotoTools VB.NET版 単一ファイルインストーラー (.exe) 生成スクリプト
# - 外部ツール不要（.NET SDK の dotnet publish のみで完結）
# - PhotoTools_Setup.exe（本体・ギガファイル便統合）および
#   GigaFileUploader_Setup.exe（ギガファイル便単体）を publish\Installer\ へ出力
# ==============================================================================
param(
    [string]$TargetDir = '',
    [ValidateSet('Both', 'App', 'GigaFile')]
    [string]$Target = 'Both',
    [string]$OutputDir = '',
    [switch]$SkipRestore
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression.FileSystem

function Write-BuildLog {
    param([string]$Message)
    $ts = Get-Date -Format 'HH:mm:ss'
    Write-Host "[$ts] $Message"
}

function Get-ProjectVersion {
    param([string]$VbprojPath)
    if (Test-Path -LiteralPath $VbprojPath) {
        try {
            $txt = [System.IO.File]::ReadAllText($VbprojPath, [System.Text.Encoding]::UTF8)
            if ($txt -match '<Version>([^<]+)</Version>') {
                $v = $Matches[1].Trim()
                if (-not [string]::IsNullOrWhiteSpace($v)) { return $v }
            }
        } catch { }
    }
    return '1.1.0'
}

function Convert-ToFourPartVersion {
    param([string]$Ver)
    $clean = ($Ver -replace '^v', '' -replace '[-+].*$', '').Trim()
    $parts = @($clean.Split('.') | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $nums = @(1, 0, 0, 0)
    for ($i = 0; $i -lt [Math]::Min(4, $parts.Count); $i++) {
        $n = 0
        if ([int]::TryParse($parts[$i], [ref]$n) -and $n -ge 0) {
            $nums[$i] = $n
        }
    }
    return ($nums -join '.')
}

function Invoke-DotnetStep {
    param(
        [string[]]$Arguments,
        [string]$WorkingDir
    )
    Push-Location -LiteralPath $WorkingDir
    try {
        & dotnet @Arguments
        $code = $LASTEXITCODE
        if ($code -ne 0) {
            throw "dotnet コマンドが失敗しました (ExitCode=$code): dotnet $($Arguments -join ' ')"
        }
    } finally {
        Pop-Location
    }
}

function Build-OneInstaller {
    param(
        [string]$RootDir,
        [string]$OutDir,
        [string]$Kind
    )

    $isGiga = ($Kind -eq 'GigaFile')
    $projRel = if ($isGiga) { 'src\PhotoTools.GigaFile\PhotoTools.GigaFile.vbproj' } else { 'src\PhotoTools.App\PhotoTools.App.vbproj' }
    $projFull = Join-Path $RootDir $projRel
    if (-not (Test-Path -LiteralPath $projFull)) {
        throw "対象プロジェクトが見つかりません: $projFull"
    }

    $installerProj = Join-Path $RootDir 'src\PhotoTools.Installer\PhotoTools.Installer.vbproj'
    if (-not (Test-Path -LiteralPath $installerProj)) {
        throw "インストーラープロジェクトが見つかりません: $installerProj"
    }

    $ver = Get-ProjectVersion -VbprojPath $projFull
    $ver4 = Convert-ToFourPartVersion -Ver $ver
    $setupBaseName = if ($isGiga) { 'GigaFileUploader_Setup' } else { 'PhotoTools_Setup' }
    $displayName = if ($isGiga) { 'ギガファイル便アップローダー (PhotoTools)' } else { 'PhotoTools (VB.NET版)' }
    $appId = if ($isGiga) { 'PhotoTools_GigaFile' } else { 'PhotoTools_Net' }
    $mainExeName = if ($isGiga) { 'GigaFileUploader.exe' } else { 'PhotoTools.exe' }
    $defaultFolder = 'PhotoTools'

    $workTemp = Join-Path ([System.IO.Path]::GetTempPath()) ("PhotoToolsInstBuild_" + $Kind + "_" + [Guid]::NewGuid().ToString('N'))
    $payloadStage = Join-Path $workTemp 'payload_stage'
    $payloadZip = Join-Path $workTemp 'payload.zip'
    $metaJsonPath = Join-Path $workTemp 'package_meta.json'
    $installerStage = Join-Path $workTemp 'installer_out'

    try {
        New-Item -ItemType Directory -Path $payloadStage -Force | Out-Null
        New-Item -ItemType Directory -Path $installerStage -Force | Out-Null

        Write-BuildLog '------------------------------------------------------------'
        Write-BuildLog "[1/3] $displayName (v$ver) の軽量フレームワーク依存バイナリをビルド中..."
        try {
            Invoke-DotnetStep -WorkingDir $RootDir -Arguments @(
                'clean', $projRel,
                '-c', 'Release',
                '--nologo',
                '-v', 'minimal'
            )
        } catch { }
        Invoke-DotnetStep -WorkingDir $RootDir -Arguments @(
            'publish', $projRel,
            '-c', 'Release',
            '-r', 'win-x64',
            '--self-contained', 'false',
            '--no-restore',
            '-p:PublishSingleFile=true',
            '-p:EnableCompressionInSingleFile=true',
            '-p:DebugType=none',
            '-p:DebugSymbols=false',
            '-o', $payloadStage
        )

        # デバッグシンボルがあれば除外してパッケージを軽量化
        Get-ChildItem -LiteralPath $payloadStage -Filter '*.pdb' -Recurse -File -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

        $stagedExe = Join-Path $payloadStage $mainExeName
        if (-not (Test-Path -LiteralPath $stagedExe)) {
            throw "発行された実行ファイルが見つかりません: $stagedExe"
        }

        Write-BuildLog "[2/3] ペイロードZIPとメタデータを作成中..."
        [System.IO.Compression.ZipFile]::CreateFromDirectory(
            $payloadStage,
            $payloadZip,
            [System.IO.Compression.CompressionLevel]::Optimal,
            $false
        )

        $metaObj = [ordered]@{
            AppId                    = $appId
            TargetKind               = $Kind
            DisplayName              = $displayName
            Version                  = $ver
            MainExeName              = $mainExeName
            DefaultInstallFolderName = $defaultFolder
            Publisher                = 'PhotoTools'
            BuildTimestamp           = (Get-Date -Format 'yyyy-MM-dd HH:mm:ss')
        }
        $metaJson = $metaObj | ConvertTo-Json -Depth 3
        [System.IO.File]::WriteAllText($metaJsonPath, $metaJson, (New-Object System.Text.UTF8Encoding($false)))

        Write-BuildLog "[3/3] 軽量単一ファイルインストーラー ($setupBaseName.exe) を生成中..."
        try {
            Invoke-DotnetStep -WorkingDir $RootDir -Arguments @(
                'clean', 'src\PhotoTools.Installer\PhotoTools.Installer.vbproj',
                '-c', 'Release',
                '--nologo',
                '-v', 'minimal'
            )
        } catch { }
        Invoke-DotnetStep -WorkingDir $RootDir -Arguments @(
            'publish', 'src\PhotoTools.Installer\PhotoTools.Installer.vbproj',
            '-c', 'Release',
            '-r', 'win-x64',
            '--self-contained', 'false',
            '--no-restore',
            '-p:IsInstallerPublish=true',
            "-p:InstallerAssemblyName=$setupBaseName",
            "-p:InstallerVersion=$ver",
            "-p:InstallerFileVersion=$ver4",
            "-p:PayloadZipPath=$payloadZip",
            "-p:PackageMetaPath=$metaJsonPath",
            '-o', $installerStage
        )

        $builtExe = Join-Path $installerStage ($setupBaseName + '.exe')
        if (-not (Test-Path -LiteralPath $builtExe)) {
            throw "単一インストーラーEXEの出力が見つかりません: $builtExe"
        }

        if (-not (Test-Path -LiteralPath $OutDir)) {
            New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
        }

        $finalExe = Join-Path $OutDir ($setupBaseName + '.exe')
        Copy-Item -LiteralPath $builtExe -Destination $finalExe -Force
        $sizeMb = [Math]::Round((Get-Item -LiteralPath $finalExe).Length / 1MB, 1)
        Write-BuildLog "生成完了: $finalExe (${sizeMb} MB / v$ver)"
        return $finalExe
    } finally {
        if (Test-Path -LiteralPath $workTemp) {
            Remove-Item -LiteralPath $workTemp -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

# メイン処理
if ([string]::IsNullOrWhiteSpace($TargetDir)) {
    $TargetDir = Split-Path -Parent $PSScriptRoot
}
$TargetDir = (Resolve-Path -LiteralPath $TargetDir).Path.TrimEnd('\')

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $TargetDir 'publish\Installer'
}

$slnPath = Join-Path $TargetDir 'PhotoTools.sln'
if (-not (Test-Path -LiteralPath $slnPath)) {
    throw "PhotoTools.sln が見つかりません: $slnPath"
}

Write-BuildLog "PhotoTools 単一ファイルインストーラー生成を開始します (Target=$Target)"
Write-BuildLog "ソリューション: $slnPath"
Write-BuildLog "出力先フォルダ: $OutputDir"

if (-not $SkipRestore) {
    Write-BuildLog 'dotnet restore (win-x64 ランタイムパック復元) を実行中...'
    Invoke-DotnetStep -WorkingDir $TargetDir -Arguments @(
        'restore', 'PhotoTools.sln',
        '-r', 'win-x64',
        '--source', 'https://api.nuget.org/v3/index.json'
    )
}

$outputs = New-Object System.Collections.ArrayList
if ($Target -eq 'Both' -or $Target -eq 'App') {
    [void]$outputs.Add((Build-OneInstaller -RootDir $TargetDir -OutDir $OutputDir -Kind 'App'))
}
if ($Target -eq 'Both' -or $Target -eq 'GigaFile') {
    [void]$outputs.Add((Build-OneInstaller -RootDir $TargetDir -OutDir $OutputDir -Kind 'GigaFile'))
}

# .NET 11 Desktop Runtime 未導入PC向けの自動ダウンロード起動ランチャーも同梱
$runtimeHelperSrc = Join-Path $TargetDir 'updater\EnsureDotNet11Runtime.ps1'
if (Test-Path -LiteralPath $runtimeHelperSrc) {
    Copy-Item -LiteralPath $runtimeHelperSrc -Destination (Join-Path $OutputDir 'EnsureDotNet11Runtime.ps1') -Force
    $batPath = Join-Path $OutputDir 'Install_With_RuntimeCheck.bat'
    $batBody = @(
        '@echo off',
        'chcp 932 >nul',
        'cd /d "%~dp0"',
        'set "TARGET_EXE=%~dp0PhotoTools_Setup.exe"',
        'if not exist "%TARGET_EXE%" set "TARGET_EXE=%~dp0GigaFileUploader_Setup.exe"',
        'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0EnsureDotNet11Runtime.ps1" -LaunchExeAfter "%TARGET_EXE%"',
        'if errorlevel 1 pause'
    ) -join "`r`n"
    [System.IO.File]::WriteAllText($batPath, $batBody + "`r`n", [System.Text.Encoding]::GetEncoding(932))
}

Write-BuildLog '============================================================'
Write-BuildLog "すべての軽量インストーラー生成が完了しました ($($outputs.Count)件):"
foreach ($o in $outputs) {
    Write-BuildLog "  -> $o"
}
