#requires -Version 5.1
# ==============================================================================
# WorkflowStep5Helper.ps1 - Step5: 四半期アーカイブ移動＆台帳パス追従 (UTF-8 BOM / CRLF)
# ==============================================================================

function Find-Step5DateDir {
    param(
        [string]$BaseRoot,
        [string]$DateFolderName
    )
    if ([string]::IsNullOrWhiteSpace($BaseRoot) -or [string]::IsNullOrWhiteSpace($DateFolderName)) { return "" }
    $normBase = $BaseRoot.Trim().TrimEnd('\')
    $exact = Join-Path $normBase $DateFolderName
    if (Test-Path -LiteralPath $exact) { return $exact }

    if ((Test-Path -LiteralPath $normBase) -and (Get-Command Resolve-DateFromFolderName -ErrorAction SilentlyContinue)) {
        $targetDt = Resolve-DateFromFolderName -FolderName $DateFolderName
        if ($null -ne $targetDt) {
            foreach ($sd in @(Get-ChildItem -LiteralPath $normBase -Directory -ErrorAction SilentlyContinue | Sort-Object Name)) {
                $candDt = Resolve-DateFromFolderName -FolderName $sd.Name
                if ($null -ne $candDt -and $candDt.Date -eq $targetDt.Date) {
                    return $sd.FullName
                }
            }
        }
    }
    return ""
}

function Test-Step5PathUnderRoot {
    param([string]$TargetPath, [string]$BaseRoot)
    if ([string]::IsNullOrWhiteSpace($TargetPath) -or [string]::IsNullOrWhiteSpace($BaseRoot)) { return $false }
    $t = $TargetPath.Trim().TrimEnd('\')
    $b = $BaseRoot.Trim().TrimEnd('\')
    if ([string]::IsNullOrWhiteSpace($t) -or [string]::IsNullOrWhiteSpace($b)) { return $false }
    if ($t -ieq $b) { return $true }
    $pfx = if ($b.EndsWith('\')) { $b } else { $b + '\' }
    return $t.StartsWith($pfx, [System.StringComparison]::OrdinalIgnoreCase)
}

function Get-Step5CfgPath {
    param([hashtable]$Config, [string]$Key, [string]$DefaultVal)
    if ($null -ne $Config) {
        if ($Config.ContainsKey("Paths") -and $Config.Paths -is [System.Collections.IDictionary] -and $Config.Paths.ContainsKey($Key)) {
            $v = [string]$Config.Paths[$Key]
            if (-not [string]::IsNullOrWhiteSpace($v)) { return $v }
        }
        if ($Config.ContainsKey($Key)) {
            $v2 = [string]$Config[$Key]
            if (-not [string]::IsNullOrWhiteSpace($v2)) { return $v2 }
        }
    }
    return $DefaultVal
}

function Invoke-WorkflowStep5 {
    param(
        [Parameter(Mandatory=$true)][string]$DateFolderName,
        [Parameter(Mandatory=$true)][hashtable]$Config,
        [string]$DevelopedDateFolder = "",
        [string]$RawDateFolder = "",
        [string]$ImportDateFolder = ""
    )
    $periodInfo = Get-ArchivePeriodSubPath -DateFolderName $DateFolderName -Config $Config

    $impRoot1    = Get-Step5CfgPath -Config $Config -Key "ImportRoot1"          -DefaultVal "G:\写真\eos"
    $impRoot2    = Get-Step5CfgPath -Config $Config -Key "ImportRoot2"          -DefaultVal "H:\写真作業用\eos"
    $rawRoot     = Get-Step5CfgPath -Config $Config -Key "RawSaveRoot"          -DefaultVal "G:\写真raw"
    $rawRoot2    = Get-Step5CfgPath -Config $Config -Key "RawSaveRoot2"         -DefaultVal "H:\写真作業用\作業用RAW"
    $devRoot     = Get-Step5CfgPath -Config $Config -Key "DevelopedRoot"        -DefaultVal "G:\写真\現像後"
    $impArchRoot = Get-Step5CfgPath -Config $Config -Key "ImportArchiveRoot"    -DefaultVal "J:\写真2\eos"
    $devArchRoot = Get-Step5CfgPath -Config $Config -Key "DevelopedArchiveRoot" -DefaultVal "J:\写真2\現像後"
    $rawArchRoot = Get-Step5CfgPath -Config $Config -Key "RawArchiveRoot"       -DefaultVal "L:\"

    $devSrc = if (-not [string]::IsNullOrWhiteSpace($DevelopedDateFolder) -and (Test-Path -LiteralPath $DevelopedDateFolder)) {
        $DevelopedDateFolder.Trim().TrimEnd('\')
    } else {
        Find-Step5DateDir -BaseRoot $devRoot -DateFolderName $DateFolderName
    }

    $rawSrc = if (-not [string]::IsNullOrWhiteSpace($RawDateFolder) -and (Test-Path -LiteralPath $RawDateFolder)) {
        $RawDateFolder.Trim().TrimEnd('\')
    } else {
        $candRaw2 = Find-Step5DateDir -BaseRoot $rawRoot2 -DateFolderName $DateFolderName
        if (-not [string]::IsNullOrWhiteSpace($candRaw2)) { $candRaw2 } else { Find-Step5DateDir -BaseRoot $rawRoot -DateFolderName $DateFolderName }
    }

    # 取込フォルダ（作業用 ImportRoot2 優先 → 作業完了後 ImportRoot1）のソース検出
    $impSrc = ""
    if (-not [string]::IsNullOrWhiteSpace($ImportDateFolder) -and (Test-Path -LiteralPath $ImportDateFolder)) {
        $impSrc = $ImportDateFolder.Trim().TrimEnd('\')
    } else {
        foreach ($ir in @($impRoot2, $impRoot1)) {
            if ([string]::IsNullOrWhiteSpace($ir)) { continue }
            $candImp = Find-Step5DateDir -BaseRoot $ir -DateFolderName $DateFolderName
            if (-not [string]::IsNullOrWhiteSpace($candImp) -and (Test-Path -LiteralPath $candImp)) {
                $impSrc = $candImp
                break
            }
        }
    }

    # 現在ステージ判定: 作業用(H:) → 作業完了後(G:) / 作業完了後(G:) → 長期アーカイブ(J:,L:) / 既アーカイブ → 中止
    $isWorkStage = (Test-Step5PathUnderRoot -TargetPath $impSrc -BaseRoot $impRoot2) -or
                   (Test-Step5PathUnderRoot -TargetPath $rawSrc -BaseRoot $rawRoot2)
    $isArchStage = (-not $isWorkStage) -and (
        (Test-Step5PathUnderRoot -TargetPath $devSrc -BaseRoot $devArchRoot) -or
        (Test-Step5PathUnderRoot -TargetPath $impSrc -BaseRoot $impArchRoot) -or
        (Test-Step5PathUnderRoot -TargetPath $rawSrc -BaseRoot $rawArchRoot)
    )
    if ($isArchStage) {
        throw "この日付フォルダはすでに長期アーカイブへ移動済みです。"
    }

    $sourceStage = if ($isWorkStage) { "Work" } else { "Completed" }
    $targetStage = if ($isWorkStage) { "Completed" } else { "Archive" }

    $moveDirSafe = {
        param([string]$Src, [string]$Dst)
        if (Get-Command Move-DirectoryCrossVolumeSafe -ErrorAction SilentlyContinue) {
            Move-DirectoryCrossVolumeSafe -SourceDir $Src -DestDir $Dst
            return
        }
        $srcRoot = [System.IO.Path]::GetPathRoot($Src)
        $dstRoot = [System.IO.Path]::GetPathRoot($Dst)
        if (-not [string]::IsNullOrWhiteSpace($srcRoot) -and ($srcRoot -ieq $dstRoot)) {
            Move-Item -LiteralPath $Src -Destination $Dst -Force -ErrorAction Stop
            return
        }
        New-Item -ItemType Directory -Path $Dst -Force | Out-Null
        foreach ($sd in @(Get-ChildItem -LiteralPath $Src -Directory -Recurse -ErrorAction Stop)) {
            $rel = $sd.FullName.Substring($Src.Length).TrimStart('\')
            $tSub = Join-Path $Dst $rel
            if (-not (Test-Path -LiteralPath $tSub -PathType Container)) { New-Item -ItemType Directory -Path $tSub -Force | Out-Null }
        }
        $sFiles = @(Get-ChildItem -LiteralPath $Src -File -Recurse -ErrorAction Stop)
        foreach ($sf in $sFiles) {
            $rel = $sf.FullName.Substring($Src.Length).TrimStart('\')
            $tFile = Join-Path $Dst $rel
            $tDir = Split-Path -Parent $tFile
            if (-not (Test-Path -LiteralPath $tDir -PathType Container)) { New-Item -ItemType Directory -Path $tDir -Force | Out-Null }
            [System.IO.File]::Copy($sf.FullName, $tFile, $false)
            try { [System.IO.File]::SetLastWriteTimeUtc($tFile, $sf.LastWriteTimeUtc) } catch {}
        }
        foreach ($sf in $sFiles) {
            $rel = $sf.FullName.Substring($Src.Length).TrimStart('\')
            $tFile = Join-Path $Dst $rel
            if (-not (Test-Path -LiteralPath $tFile -PathType Leaf) -or (Get-Item -LiteralPath $tFile).Length -ne $sf.Length) {
                throw "別ドライブ間アーカイブコピー検証失敗: $tFile"
            }
        }
        Remove-Item -LiteralPath $Src -Recurse -Force -ErrorAction Stop
    }

    $movedDev = $false
    $movedRaw = $false
    $movedImp = $false
    $devDest  = ""
    $rawDest  = ""
    $impDest  = ""
    $step5LedgerBatch = New-Object System.Collections.ArrayList

    if ($targetStage -eq "Completed") {
        # 作業用 (H:) → 作業完了後 (G:): 取込元・RAW を G: へ移動、現像後 (G:共有) はそのまま維持
        $rawLeafName = if (-not [string]::IsNullOrWhiteSpace($rawSrc)) { Split-Path -Leaf $rawSrc } else { $DateFolderName }
        $impLeafName = if (-not [string]::IsNullOrWhiteSpace($impSrc)) { Split-Path -Leaf $impSrc } else { $DateFolderName }
        $rawDest = Join-Path ($rawRoot.Trim().TrimEnd('\')) $rawLeafName
        $impDest = Join-Path ($impRoot1.Trim().TrimEnd('\')) $impLeafName
        $devDest = $devSrc

        if (-not [string]::IsNullOrWhiteSpace($impSrc) -and (Test-Path -LiteralPath $impSrc) -and ($impSrc -ine $impDest)) {
            if (Test-Path -LiteralPath $impDest) { throw "移動先に既に存在します: $impDest" }
            New-Item -ItemType Directory -Path ($impRoot1.Trim().TrimEnd('\')) -Force | Out-Null
            & $moveDirSafe $impSrc $impDest
            $movedImp = $true
            [void]$step5LedgerBatch.Add(@{ OldBasePath = $impSrc; NewBasePath = $impDest; ColumnType = "Import" })
        }

        if (-not [string]::IsNullOrWhiteSpace($rawSrc) -and (Test-Path -LiteralPath $rawSrc) -and ($rawSrc -ine $rawDest)) {
            if (Test-Path -LiteralPath $rawDest) { throw "移動先に既に存在します: $rawDest" }
            New-Item -ItemType Directory -Path ($rawRoot.Trim().TrimEnd('\')) -Force | Out-Null
            & $moveDirSafe $rawSrc $rawDest
            $movedRaw = $true
            [void]$step5LedgerBatch.Add(@{ OldBasePath = $rawSrc; NewBasePath = $rawDest; ColumnType = "RAW" })
        }
    } else {
        # 作業完了後 (G:) → 長期アーカイブ (J:, L: YYYY年\N期\)
        $devDestParent = Join-Path $devArchRoot $periodInfo.RelativePeriodPath
        $rawDestParent = Join-Path $rawArchRoot $periodInfo.RelativePeriodPath
        $impDestParent = Join-Path $impArchRoot $periodInfo.RelativePeriodPath

        $devLeafName = if (-not [string]::IsNullOrWhiteSpace($devSrc)) { Split-Path -Leaf $devSrc } else { $DateFolderName }
        $rawLeafName = if (-not [string]::IsNullOrWhiteSpace($rawSrc)) { Split-Path -Leaf $rawSrc } else { $DateFolderName }
        $impLeafName = if (-not [string]::IsNullOrWhiteSpace($impSrc)) { Split-Path -Leaf $impSrc } else { $DateFolderName }

        $devDest = Join-Path $devDestParent $devLeafName
        $rawDest = Join-Path $rawDestParent $rawLeafName
        $impDest = Join-Path $impDestParent $impLeafName

        if (-not [string]::IsNullOrWhiteSpace($devSrc) -and (Test-Path -LiteralPath $devSrc)) {
            if (Test-Path -LiteralPath $devDest) { throw "移動先に既に存在します: $devDest" }
            New-Item -ItemType Directory -Path $devDestParent -Force | Out-Null
            & $moveDirSafe $devSrc $devDest
            $movedDev = $true
            [void]$step5LedgerBatch.Add(@{ OldBasePath = $devSrc; NewBasePath = $devDest; ColumnType = "Developed" })
        }

        if (-not [string]::IsNullOrWhiteSpace($rawSrc) -and (Test-Path -LiteralPath $rawSrc)) {
            if (Test-Path -LiteralPath $rawDest) { throw "移動先に既に存在します: $rawDest" }
            New-Item -ItemType Directory -Path $rawDestParent -Force | Out-Null
            & $moveDirSafe $rawSrc $rawDest
            $movedRaw = $true
            [void]$step5LedgerBatch.Add(@{ OldBasePath = $rawSrc; NewBasePath = $rawDest; ColumnType = "RAW" })
        }

        if (-not [string]::IsNullOrWhiteSpace($impSrc) -and (Test-Path -LiteralPath $impSrc)) {
            if (Test-Path -LiteralPath $impDest) { throw "移動先に既に存在します: $impDest" }
            New-Item -ItemType Directory -Path $impDestParent -Force | Out-Null
            & $moveDirSafe $impSrc $impDest
            $movedImp = $true
            [void]$step5LedgerBatch.Add(@{ OldBasePath = $impSrc; NewBasePath = $impDest; ColumnType = "Import" })
        }
    }

    if ($step5LedgerBatch.Count -gt 0) {
        if (Get-Command Update-PhotoLedgerPathsAfterMoveBatch -ErrorAction SilentlyContinue) {
            [void](Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @($step5LedgerBatch.ToArray()) -Config $Config)
        } elseif (Get-Command Update-PhotoLedgerPathsAfterMove -ErrorAction SilentlyContinue) {
            foreach ($bm in $step5LedgerBatch) {
                [void](Update-PhotoLedgerPathsAfterMove -OldBasePath $bm.OldBasePath -NewBasePath $bm.NewBasePath -ColumnType $bm.ColumnType -Config $Config)
            }
        }
    }

    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message "Step5完了 ($sourceStage -> $targetStage): Dev=$movedDev, Raw=$movedRaw, Import=$movedImp / $DateFolderName" -ModuleName "WorkflowStep5" -Level "INFO" | Out-Null
    }
    return @{
        SourceStage          = $sourceStage
        TargetStage          = $targetStage
        DestDevelopedPath    = if ($movedDev) { $devDest } else { $devSrc }
        DestRawPath          = if ($movedRaw) { $rawDest } else { "" }
        DestImportPath       = if ($movedImp) { $impDest } else { "" }
        ArchiveDevelopedPath = if ($targetStage -eq "Archive" -and $movedDev) { $devDest } else { "" }
        ArchiveRawPath       = if ($targetStage -eq "Archive" -and $movedRaw) { $rawDest } else { "" }
        ArchiveImportPath    = if ($targetStage -eq "Archive" -and $movedImp) { $impDest } else { "" }
        MovedDeveloped       = $movedDev
        MovedRaw             = $movedRaw
        MovedImport          = $movedImp
        MovedAny             = ($movedDev -or $movedRaw -or $movedImp)
    }
}
