#requires -Version 5.1
# ==============================================================================
# MasterStageHelper.ps1 - 3段階ステージ管理・安全移動・3ルート子フォルダ名ズレ自動同期 (UTF-8 BOM / CRLF)
# ==============================================================================
Set-StrictMode -Version Latest

function Get-MasterCfgStr {
    param(
        [hashtable]$Config,
        [string]$Key,
        [string]$DefaultVal = ""
    )
    if ($null -eq $Config -or [string]::IsNullOrWhiteSpace($Key)) { return $DefaultVal }
    if ($Config.ContainsKey($Key) -and -not [string]::IsNullOrWhiteSpace([string]$Config[$Key])) {
        return ([string]$Config[$Key]).Trim()
    }
    if ($Config.ContainsKey("Paths") -and $Config["Paths"] -is [System.Collections.IDictionary] -and $Config["Paths"].ContainsKey($Key)) {
        $v = [string]$Config["Paths"][$Key]
        if (-not [string]::IsNullOrWhiteSpace($v)) { return $v.Trim() }
    }
    return $DefaultVal
}

function Normalize-MasterRootPath {
    param([string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return "" }
    $p = $Path.Trim()
    if ($p -match '^[A-Za-z]:\\?$') {
        return ($p.Substring(0, 2) + "\")
    }
    return $p.TrimEnd('\')
}

function Emit-MasterProgress {
    param(
        [scriptblock]$OnProgress = $null,
        [string]$Message = ""
    )
    if ($null -ne $OnProgress -and -not [string]::IsNullOrWhiteSpace($Message)) {
        try { [void](& $OnProgress $Message) } catch {}
    }
}

function Get-MasterStageRoots {
    param(
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [Parameter(Mandatory = $true)][ValidateSet("Work", "Completed", "Archive")][string]$Stage
    )
    if ($Stage -eq "Work") {
        return [PSCustomObject]@{
            Stage            = "Work"
            StageLabel       = "作業用 (H:)"
            ImportRoot       = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "ImportRoot2" -DefaultVal "H:\写真作業用\eos")
            RawRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "RawSaveRoot2" -DefaultVal "H:\写真作業用\作業用RAW")
            DevRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "DevelopedRoot" -DefaultVal "G:\写真\現像後")
            DevIsSharedFromG = $true
        }
    }
    if ($Stage -eq "Completed") {
        return [PSCustomObject]@{
            Stage            = "Completed"
            StageLabel       = "作業完了後 (G:)"
            ImportRoot       = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "ImportRoot1" -DefaultVal "G:\写真\eos")
            RawRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "RawSaveRoot" -DefaultVal "G:\写真raw")
            DevRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "DevelopedRoot" -DefaultVal "G:\写真\現像後")
            DevIsSharedFromG = $false
        }
    }
    return [PSCustomObject]@{
        Stage            = "Archive"
        StageLabel       = "長期アーカイブ (J:, L:)"
        ImportRoot       = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "ImportArchiveRoot" -DefaultVal "J:\写真2\eos")
        RawRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "RawArchiveRoot" -DefaultVal "L:\")
        DevRoot          = Normalize-MasterRootPath (Get-MasterCfgStr -Config $Config -Key "DevelopedArchiveRoot" -DefaultVal "J:\写真2\現像後")
        DevIsSharedFromG = $false
    }
}

function ConvertTo-MasterDateKey {
    param([string]$FolderName)
    if ([string]::IsNullOrWhiteSpace($FolderName)) { return "" }
    $fn = $FolderName.Trim()
    if ($fn -match '^(\d{4})[-_.](\d{2})[-_.](\d{2})(?:$|[_\-\s].*)') {
        $y = [int]$Matches[1]; $m = [int]$Matches[2]; $d = [int]$Matches[3]
        if ($m -ge 1 -and $m -le 12 -and $d -ge 1 -and $d -le 31) {
            return ("{0:D4}-{1:D2}-{2:D2}" -f $y, $m, $d)
        }
    }
    if ($fn -match '^(\d{4})(\d{2})(\d{2})(?:$|[_\-\s].*)') {
        $y = [int]$Matches[1]; $m = [int]$Matches[2]; $d = [int]$Matches[3]
        if ($m -ge 1 -and $m -le 12 -and $d -ge 1 -and $d -le 31) {
            return ("{0:D4}-{1:D2}-{2:D2}" -f $y, $m, $d)
        }
    }
    return ""
}

function Find-DateFoldersUnderRoot {
    param(
        [string]$RootPath,
        [int]$MaxDepth = 3,
        [scriptblock]$OnProgress = $null,
        [string]$ProgressLabel = ""
    )
    $results = New-Object System.Collections.ArrayList
    $normRoot = Normalize-MasterRootPath $RootPath
    $lblPrefix = if (-not [string]::IsNullOrWhiteSpace($ProgressLabel)) { "[$ProgressLabel] " } else { "" }
    if ([string]::IsNullOrWhiteSpace($normRoot) -or -not (Test-Path -LiteralPath $normRoot -PathType Container)) {
        Emit-MasterProgress -OnProgress $OnProgress -Message "  ${lblPrefix}ルート未検出・スキップ: $normRoot"
        return @()
    }
    Emit-MasterProgress -OnProgress $OnProgress -Message "  ${lblPrefix}走査中: $normRoot"

    $skipNames = @('System Volume Information', '$RECYCLE.BIN', 'backup', 'logs', 'data', 'tests', 'common', 'editor', 'workflow', 'gigafile', 'updater')
    $queue = New-Object System.Collections.Queue
    $queue.Enqueue(@{ Path = $normRoot; Depth = 0; RelParent = "" })

    while ($queue.Count -gt 0) {
        $cur = $queue.Dequeue()
        if ($cur.Depth -ge $MaxDepth) { continue }
        $dirs = @(Get-ChildItem -LiteralPath $cur.Path -Directory -ErrorAction SilentlyContinue)
        foreach ($d in $dirs) {
            if ($skipNames -contains $d.Name) { continue }
            $dKey = ConvertTo-MasterDateKey -FolderName $d.Name
            if (-not [string]::IsNullOrWhiteSpace($dKey)) {
                [void]$results.Add([PSCustomObject]@{
                    DateKey     = $dKey
                    FolderName  = $d.Name
                    FullPath    = $d.FullName
                    PeriodLabel = $cur.RelParent
                })
                # 日付フォルダ自体を発見したら、その配下（01, 02 等）はさらに探索しない
                continue
            }
            if (($cur.Depth + 1) -lt $MaxDepth) {
                $nextRel = if ([string]::IsNullOrWhiteSpace($cur.RelParent)) { $d.Name } else { Join-Path $cur.RelParent $d.Name }
                $queue.Enqueue(@{ Path = $d.FullName; Depth = ($cur.Depth + 1); RelParent = $nextRel })
            }
        }
    }
    Emit-MasterProgress -OnProgress $OnProgress -Message "  ${lblPrefix}走査完了: $normRoot ($($results.Count) 件)"
    return @($results.ToArray())
}

function Get-MasterDirFileStemSet {
    param([string]$DirPath)
    # PowerShell 5.1 のパイプラインは HashSet を展開してしまうため、展開されない Hashtable（大文字小文字無視）を返す
    $map = @{}
    if ([string]::IsNullOrWhiteSpace($DirPath) -or -not (Test-Path -LiteralPath $DirPath -PathType Container)) {
        return $map
    }
    $files = @(Get-ChildItem -LiteralPath $DirPath -File -ErrorAction SilentlyContinue)
    foreach ($f in $files) {
        if ($f.Name -ieq "写真情報.txt" -or $f.Name -ieq "scene.txt" -or $f.Name -ieq "event.txt") { continue }
        $stem = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
        if (-not [string]::IsNullOrWhiteSpace($stem)) {
            $map[$stem] = $true
            # Canon 8文字コア名（IMG_2650_1 -> IMG_2650）も併せて登録
            if ($stem -match '^([A-Za-z0-9]{4}_\d{4})[_-].+$') {
                $map[$Matches[1]] = $true
            }
        }
    }
    return $map
}

function Find-SubFolderNameMismatchesForDate {
    param(
        [string]$DateName = "",
        [string]$DateKey = "",
        [string]$Stage = "",
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = ""
    )
    $activeRoots = New-Object System.Collections.ArrayList
    if (-not [string]::IsNullOrWhiteSpace($DevDateDir) -and (Test-Path -LiteralPath $DevDateDir -PathType Container)) {
        [void]$activeRoots.Add(@{ Key = "Dev"; Label = "現像後"; ColumnType = "Developed"; Path = $DevDateDir })
    }
    if (-not [string]::IsNullOrWhiteSpace($ImportDateDir) -and (Test-Path -LiteralPath $ImportDateDir -PathType Container)) {
        [void]$activeRoots.Add(@{ Key = "Imp"; Label = "取込元"; ColumnType = "Import"; Path = $ImportDateDir })
    }
    if (-not [string]::IsNullOrWhiteSpace($RawDateDir) -and (Test-Path -LiteralPath $RawDateDir -PathType Container)) {
        [void]$activeRoots.Add(@{ Key = "Raw"; Label = "RAW"; ColumnType = "RAW"; Path = $RawDateDir })
    }
    if ($activeRoots.Count -lt 2) { return @() }

    $dirsByRoot = @{}
    $nameMapByRoot = @{}
    foreach ($rt in $activeRoots) {
        $subDirs = @(Get-ChildItem -LiteralPath $rt.Path -Directory -ErrorAction SilentlyContinue)
        $dirsByRoot[$rt.Key] = $subDirs
        $nmSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($sd in $subDirs) { [void]$nmSet.Add($sd.Name) }
        $nameMapByRoot[$rt.Key] = $nmSet
    }

    # 候補グループを構築（番号プレフィックス一致 または 内部ファイルステム一致）
    $plans = New-Object System.Collections.ArrayList
    $plannedKeys = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    # 優先順位: Dev -> Imp -> Raw（ただし「01」より「01_モデル名」のように詳細化された名前を常に優先）
    $allEntries = New-Object System.Collections.ArrayList
    foreach ($rt in $activeRoots) {
        foreach ($sd in $dirsByRoot[$rt.Key]) {
            $prefix = ""
            $isBareNum = $false
            if ($sd.Name -match '^(\d{1,3})$') {
                $prefix = $Matches[1].PadLeft(2, '0')
                $isBareNum = $true
            } elseif ($sd.Name -match '^(\d{1,3})[_\-\s].+') {
                $prefix = $Matches[1].PadLeft(2, '0')
                $isBareNum = $false
            }
            [void]$allEntries.Add([PSCustomObject]@{
                RootKey    = $rt.Key
                RootLabel  = $rt.Label
                ColumnType = $rt.ColumnType
                BaseDir    = $rt.Path
                DirInfo    = $sd
                Name       = $sd.Name
                Prefix     = $prefix
                IsBareNum  = $isBareNum
                Stems      = $null
            })
        }
    }

    # 1) 番号プレフィックスでグループ化（同じ番号で名前が食い違っているものを検出）
    $byPrefix = @{}
    foreach ($ent in $allEntries) {
        if ([string]::IsNullOrWhiteSpace($ent.Prefix)) { continue }
        if (-not $byPrefix.ContainsKey($ent.Prefix)) {
            $byPrefix[$ent.Prefix] = New-Object System.Collections.ArrayList
        }
        [void]$byPrefix[$ent.Prefix].Add($ent)
    }

    foreach ($pfx in @($byPrefix.Keys | Sort-Object)) {
        $grp = @($byPrefix[$pfx])
        if ($grp.Count -lt 2) { continue }
        # 同一ルート内に同じプレフィックスのフォルダが複数ある場合は曖昧なので自動同期対象外
        $rootDup = $false
        $seenRt = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($g in $grp) {
            if (-not $seenRt.Add($g.RootKey)) { $rootDup = $true; break }
        }
        if ($rootDup) { continue }

        $distinctNames = @($grp | ForEach-Object { $_.Name } | Sort-Object -Unique)
        if ($distinctNames.Count -le 1) { continue }

        # 採用名決定: 常に「現像後 (Dev)」を絶対最優先とし、現像後がない場合のみ Imp -> Raw の順で決定
        $prioOrder = @{ "Dev" = 0; "Imp" = 1; "Raw" = 2 }
        $winner = $grp | Sort-Object -Property @(
            @{ Expression = { $prioOrder[$_.RootKey] }; Ascending = $true },
            @{ Expression = { $_.DirInfo.LastWriteTimeUtc.Ticks }; Descending = $true }
        ) | Select-Object -First 1

        $prioNote = if ($winner.RootKey -eq "Dev") { "現像後優先" } else { "$($winner.RootLabel)側基準" }
        foreach ($g in $grp) {
            if ($g.Name -ieq $winner.Name) { continue }
            $planKey = "$($g.RootKey)|$($g.Name)"
            if (-not $plannedKeys.Add($planKey)) { continue }
            $newPath = Join-Path $g.BaseDir $winner.Name
            $hasConflict = (Test-Path -LiteralPath $newPath -PathType Container) -and ($g.DirInfo.FullName -ine $newPath)
            [void]$plans.Add([PSCustomObject]@{
                DateName    = $DateName
                DateKey     = $DateKey
                Stage       = $Stage
                RootKey     = $g.RootKey
                RootLabel   = $g.RootLabel
                ColumnType  = $g.ColumnType
                BaseDateDir = $g.BaseDir
                OldName     = $g.Name
                NewName     = $winner.Name
                OldPath     = $g.DirInfo.FullName
                NewPath     = $newPath
                Reason      = "番号一致 (${prioNote}: 「$($winner.Name)」へ統一)"
                HasConflict = $hasConflict
            })
        }
    }

    # 2) 番号プレフィックスなし／番号不一致でも、内部写真ファイルステム一致によるリネームズレを検出
    $stemCache = @{}
    $getStemsCached = {
        param([string]$DirFullPath)
        if (-not $stemCache.ContainsKey($DirFullPath)) {
            $stemCache[$DirFullPath] = Get-MasterDirFileStemSet -DirPath $DirFullPath
        }
        return $stemCache[$DirFullPath]
    }

    $rootPrioMap = @{ "Dev" = 0; "Imp" = 1; "Raw" = 2 }
    foreach ($srcRoot in @("Dev", "Imp")) {
        if (-not $dirsByRoot.ContainsKey($srcRoot)) { continue }
        $srcRootObj = $activeRoots | Where-Object { $_.Key -eq $srcRoot } | Select-Object -First 1
        foreach ($candDir in @($dirsByRoot[$srcRoot])) {
            $srcKey = "$srcRoot|$($candDir.Name)"
            # 既に上位ルート基準でリネーム計画済みのフォルダは基準元として扱わない
            if ($plannedKeys.Contains($srcKey)) { continue }
            $newName = $candDir.Name
            $candStems = $null
            foreach ($otherRt in $activeRoots) {
                # 優先順位が下位のルートのみを対象とする（現像後 Dev を取込元 Imp から逆リネームしない）
                if ($rootPrioMap[$otherRt.Key] -le $rootPrioMap[$srcRoot]) { continue }
                if ($nameMapByRoot[$otherRt.Key].Contains($newName)) { continue }

                foreach ($od in @($dirsByRoot[$otherRt.Key])) {
                    if ($nameMapByRoot[$srcRoot].Contains($od.Name)) { continue }
                    $planKey = "$($otherRt.Key)|$($od.Name)"
                    if ($plannedKeys.Contains($planKey)) { continue }

                    if ($null -eq $candStems) { $candStems = & $getStemsCached $candDir.FullName }
                    if ($null -eq $candStems -or $candStems.Count -eq 0) { break }
                    $otherStems = & $getStemsCached $od.FullName
                    if ($null -eq $otherStems -or $otherStems.Count -eq 0) { continue }
                    $overlap = 0
                    foreach ($st in @($candStems.Keys)) {
                        if ($otherStems.ContainsKey($st)) { $overlap++; break }
                    }
                    if ($overlap -gt 0) {
                        [void]$plannedKeys.Add($planKey)
                        $newPath = Join-Path $otherRt.Path $newName
                        $hasConflict = (Test-Path -LiteralPath $newPath -PathType Container) -and ($od.FullName -ine $newPath)
                        [void]$plans.Add([PSCustomObject]@{
                            DateName    = $DateName
                            DateKey     = $DateKey
                            Stage       = $Stage
                            RootKey     = $otherRt.Key
                            RootLabel   = $otherRt.Label
                            ColumnType  = $otherRt.ColumnType
                            BaseDateDir = $otherRt.Path
                            OldName     = $od.Name
                            NewName     = $newName
                            OldPath     = $od.FullName
                            NewPath     = $newPath
                            Reason      = $(if ($srcRoot -eq "Dev") { "写真ファイル名一致 (現像後優先: 「$newName」へ統一)" } else { "写真ファイル名一致 ($($srcRootObj.Label)側基準: 「$newName」へ統一)" })
                            HasConflict = $hasConflict
                        })
                        break
                    }
                }
            }
        }
    }

    return @($plans.ToArray())
}

function Invoke-SubFolderNameAutoSync {
    param(
        [Parameter(Mandatory = $true)][object[]]$SyncPlans,
        [hashtable]$Config = @{},
        [scriptblock]$OnProgress = $null
    )
    $renamed = 0
    $skippedConflict = 0
    $ledgerUpdated = 0
    $errors = New-Object System.Collections.ArrayList
    $details = New-Object System.Collections.ArrayList

    $ledgerGroups = @{}
    $planList = @($SyncPlans | Where-Object { $null -ne $_ })
    Emit-MasterProgress -OnProgress $OnProgress -Message "[名ズレ自動同期開始] 対象 $($planList.Count) 件を処理します..."

    $idx = 0
    foreach ($p in $planList) {
        $idx++
        if ($p.HasConflict -or ((Test-Path -LiteralPath $p.NewPath -PathType Container) -and ($p.OldPath -ine $p.NewPath))) {
            $skippedConflict++
            $skipMsg = "[スキップ(同名衝突)] $($p.DateKey) [$($p.RootLabel)] $($p.OldName) -> $($p.NewName)"
            [void]$details.Add($skipMsg)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  ($idx/$($planList.Count)) $skipMsg"
            continue
        }
        if (-not (Test-Path -LiteralPath $p.OldPath -PathType Container)) {
            continue
        }
        try {
            Rename-Item -LiteralPath $p.OldPath -NewName $p.NewName -Force -ErrorAction Stop
            $renamed++
            $okMsg = "[同期完了] $($p.DateKey) [$($p.RootLabel)] $($p.OldName) -> $($p.NewName)"
            [void]$details.Add($okMsg)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  ($idx/$($planList.Count)) $okMsg"

            $gKey = "$($p.DateName)|$($p.OldName)|$($p.NewName)"
            if (-not $ledgerGroups.ContainsKey($gKey)) {
                $ledgerGroups[$gKey] = @{
                    DateName      = $p.DateName
                    OldName       = $p.OldName
                    NewName       = $p.NewName
                    OldImportPath = ""
                    NewImportPath = ""
                    OldDevPath    = ""
                    NewDevPath    = ""
                    OldRawPath    = ""
                    NewRawPath    = ""
                }
            }
            if ($p.RootKey -eq "Imp") {
                $ledgerGroups[$gKey].OldImportPath = $p.OldPath
                $ledgerGroups[$gKey].NewImportPath = $p.NewPath
            } elseif ($p.RootKey -eq "Dev") {
                $ledgerGroups[$gKey].OldDevPath = $p.OldPath
                $ledgerGroups[$gKey].NewDevPath = $p.NewPath
            } elseif ($p.RootKey -eq "Raw") {
                $ledgerGroups[$gKey].OldRawPath = $p.OldPath
                $ledgerGroups[$gKey].NewRawPath = $p.NewPath
            }
        } catch {
            $errMsg = "$($p.DateKey) [$($p.RootLabel)] $($p.OldName) -> $($p.NewName): $($_.Exception.Message)"
            [void]$errors.Add($errMsg)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $errMsg"
        }
    }

    if ($ledgerGroups.Count -gt 0) {
        Emit-MasterProgress -OnProgress $OnProgress -Message "Excel台帳のパス・フォルダ名を一括追従更新中 ($($ledgerGroups.Count) グループをまとめて1回で反映)..."
        if (Get-Command Update-PhotoLedgerAfterSubFolderRenameBatch -ErrorAction SilentlyContinue) {
            try {
                $renameBatch = @($ledgerGroups.Values)
                $u = Update-PhotoLedgerAfterSubFolderRenameBatch -RenameItems $renameBatch -Config $Config
                $ledgerUpdated = [int]$u
                Emit-MasterProgress -OnProgress $OnProgress -Message "  Excel台帳一括追従完了: ${ledgerUpdated} 行を更新しました。"
            } catch {
                $le = "Excel台帳一括更新エラー: $($_.Exception.Message)"
                [void]$errors.Add($le)
                Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $le"
            }
        } else {
            foreach ($lg in $ledgerGroups.Values) {
                if (-not [string]::IsNullOrWhiteSpace($lg.OldImportPath) -or -not [string]::IsNullOrWhiteSpace($lg.OldDevPath) -or -not [string]::IsNullOrWhiteSpace($lg.OldRawPath)) {
                    if (Get-Command Update-PhotoLedgerAfterSubFolderRename -ErrorAction SilentlyContinue) {
                        try {
                            $u = Update-PhotoLedgerAfterSubFolderRename `
                                -DateName $lg.DateName `
                                -OldRelSubPath $lg.OldName `
                                -NewRelSubPath $lg.NewName `
                                -OldImportPath $lg.OldImportPath `
                                -NewImportPath $lg.NewImportPath `
                                -OldDevPath $lg.OldDevPath `
                                -NewDevPath $lg.NewDevPath `
                                -OldRawPath $lg.OldRawPath `
                                -NewRawPath $lg.NewRawPath `
                                -Config $Config
                            $ledgerUpdated += [int]$u
                        } catch {
                            $le = "Excel台帳更新エラー ($($lg.DateName)/$($lg.OldName)): $($_.Exception.Message)"
                            [void]$errors.Add($le)
                            Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $le"
                        }
                    }
                }
            }
        }
    }

    Emit-MasterProgress -OnProgress $OnProgress -Message "[名ズレ自動同期完了] リネーム: ${renamed}件 / 衝突スキップ: ${skippedConflict}件 / 台帳更新: ${ledgerUpdated}行"

    return [PSCustomObject]@{
        RenamedCount         = $renamed
        SkippedConflictCount = $skippedConflict
        LedgerUpdatedRows    = $ledgerUpdated
        Errors               = @($errors.ToArray())
        Details              = @($details.ToArray())
    }
}

function Get-MasterPhotoInfoStatus {
    param(
        [string]$DevPath = "",
        [string]$ImportPath = ""
    )
    $checkDir = if (-not [string]::IsNullOrWhiteSpace($DevPath) -and (Test-Path -LiteralPath $DevPath -PathType Container)) {
        $DevPath
    } elseif (-not [string]::IsNullOrWhiteSpace($ImportPath) -and (Test-Path -LiteralPath $ImportPath -PathType Container)) {
        $ImportPath
    } else {
        ""
    }
    if ([string]::IsNullOrWhiteSpace($checkDir)) {
        return "詳細未登録(仮)"
    }
    $hasDirectTxt = Test-Path -LiteralPath (Join-Path $checkDir "写真情報.txt")
    $childTxts = @(Get-ChildItem -LiteralPath $checkDir -Filter "写真情報.txt" -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.DirectoryName -ine $checkDir })
    if ($hasDirectTxt -and $childTxts.Count -gt 0) {
        return "日付直下+子($($childTxts.Count)件)"
    }
    if ($hasDirectTxt) {
        return "日付直下登録済"
    }
    if ($childTxts.Count -gt 0) {
        return "子フォルダ($($childTxts.Count)件)"
    }
    return "詳細未登録(仮)"
}

function Read-MasterEventNameFromFile {
    param(
        [string]$FilePath = "",
        [bool]$AllowPlainLineFallback = $false
    )
    if ([string]::IsNullOrWhiteSpace($FilePath) -or -not (Test-Path -LiteralPath $FilePath -PathType Leaf)) {
        return ""
    }
    try {
        $raw = [System.IO.File]::ReadAllText($FilePath, [System.Text.Encoding]::UTF8)
        if ($null -ne $raw) { $raw = $raw.TrimStart([char]0xFEFF) }
        if ([string]::IsNullOrWhiteSpace($raw)) { return "" }

        $evPrefixes = @(
            "【催事・場所名】",
            "【イベント名】",
            "【イベント・場所名】",
            "【イベント・場所】",
            "【催事名】",
            "【スタジオ名】",
            "【併せ名】",
            "【場所名】",
            "【撮影場所】",
            "【場所】",
            "【イベント】",
            "【催事・場扅名】",
            "【場扅】"
        )

        $hasAnyTag = $false
        $firstPlain = ""
        foreach ($ln in @($raw -split "`r?`n")) {
            if ($null -eq $ln) { continue }
            $t = $ln.Trim().TrimStart([char]0xFEFF)
            if ([string]::IsNullOrWhiteSpace($t)) { continue }

            if ($t.StartsWith("【")) {
                $hasAnyTag = $true
                foreach ($pfx in $evPrefixes) {
                    if ($t.StartsWith($pfx, [System.StringComparison]::Ordinal)) {
                        $val = $t.Substring($pfx.Length).Trim()
                        if (-not [string]::IsNullOrWhiteSpace($val)) {
                            return $val
                        }
                    }
                }
            } elseif ($AllowPlainLineFallback -and [string]::IsNullOrWhiteSpace($firstPlain)) {
                if (-not $t.StartsWith("#") -and -not $t.StartsWith("=")) {
                    $firstPlain = $t
                }
            }
        }

        if ($AllowPlainLineFallback -and (-not $hasAnyTag) -and (-not [string]::IsNullOrWhiteSpace($firstPlain))) {
            return $firstPlain
        }
    } catch {}
    return ""
}

function Get-MasterEventNamesForDate {
    param(
        [string]$DevPath = "",
        [string]$ImportPath = ""
    )
    $names = New-Object System.Collections.ArrayList
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    $addName = {
        param([string]$RawVal)
        if ([string]::IsNullOrWhiteSpace($RawVal)) { return }
        $v = $RawVal.Trim()
        if ($v -eq "-" -or $v -eq "—" -or $v -eq "未設定" -or $v -eq "（未設定）" -or $v -eq "なし") { return }
        if ($seen.Add($v)) {
            [void]$names.Add($v)
        }
    }

    $roots = New-Object System.Collections.ArrayList
    if (-not [string]::IsNullOrWhiteSpace($DevPath) -and (Test-Path -LiteralPath $DevPath -PathType Container)) {
        [void]$roots.Add($DevPath)
    }
    if (-not [string]::IsNullOrWhiteSpace($ImportPath) -and (Test-Path -LiteralPath $ImportPath -PathType Container)) {
        if ($roots.Count -eq 0 -or ($roots[0] -ine $ImportPath)) {
            [void]$roots.Add($ImportPath)
        }
    }

    # 1. scene.txt / event.txt を優先スキャン（日付直下 → 1階層目の子フォルダ昇順）
    foreach ($rt in $roots) {
        & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $rt "scene.txt") -AllowPlainLineFallback $true)
        & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $rt "event.txt") -AllowPlainLineFallback $true)

        $subDirs = @(Get-ChildItem -LiteralPath $rt -Directory -ErrorAction SilentlyContinue | Sort-Object -Property Name)
        foreach ($sd in $subDirs) {
            & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $sd.FullName "scene.txt") -AllowPlainLineFallback $true)
            & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $sd.FullName "event.txt") -AllowPlainLineFallback $true)
        }
    }

    # 2. 写真情報.txt から補完スキャン（scene.txt 未作成や子フォルダ個別イベントを拾う）
    foreach ($rt in $roots) {
        & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $rt "写真情報.txt") -AllowPlainLineFallback $false)

        $subDirs = @(Get-ChildItem -LiteralPath $rt -Directory -ErrorAction SilentlyContinue | Sort-Object -Property Name)
        foreach ($sd in $subDirs) {
            & $addName (Read-MasterEventNameFromFile -FilePath (Join-Path $sd.FullName "写真情報.txt") -AllowPlainLineFallback $false)
        }
    }

    $arr = @($names.ToArray())
    return [PSCustomObject]@{
        EventNames   = $arr
        EventSummary = ($arr -join " / ")
    }
}

function Find-MasterStageDateFolders {
    param(
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [Parameter(Mandatory = $true)][ValidateSet("Work", "Completed", "Archive")][string]$Stage,
        [switch]$IncludeWorkOverlap,
        [scriptblock]$OnProgress = $null
    )
    $roots = Get-MasterStageRoots -Config $Config -Stage $Stage
    $maxDepth = if ($Stage -eq "Archive") { 3 } else { 1 }
    Emit-MasterProgress -OnProgress $OnProgress -Message "[スキャン開始] $($roots.StageLabel) の3ルートを走査中..."

    $impFound = @(Find-DateFoldersUnderRoot -RootPath $roots.ImportRoot -MaxDepth $maxDepth -OnProgress $OnProgress -ProgressLabel "取込元")
    $rawFound = @(Find-DateFoldersUnderRoot -RootPath $roots.RawRoot -MaxDepth $maxDepth -OnProgress $OnProgress -ProgressLabel "RAW")
    $devFound = @(Find-DateFoldersUnderRoot -RootPath $roots.DevRoot -MaxDepth $maxDepth -OnProgress $OnProgress -ProgressLabel "現像後")

    $devByDate = @{}
    foreach ($df in $devFound) {
        if (-not $devByDate.ContainsKey($df.DateKey)) { $devByDate[$df.DateKey] = $df }
    }

    # 作業用(H:)に存在する日付集合（作業完了後 G: の一覧からは作業中項目を非表示にする）
    $workDateSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    if ($Stage -eq "Completed" -and (-not $IncludeWorkOverlap)) {
        $workRoots = Get-MasterStageRoots -Config $Config -Stage "Work"
        foreach ($wf in (@(Find-DateFoldersUnderRoot -RootPath $workRoots.ImportRoot -MaxDepth 1) + @(Find-DateFoldersUnderRoot -RootPath $workRoots.RawRoot -MaxDepth 1))) {
            [void]$workDateSet.Add($wf.DateKey)
        }
        if ($workDateSet.Count -gt 0) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "  作業用(H:)に存在する $($workDateSet.Count) 日付を作業完了後(G:)一覧から除外します。"
        }
    }

    $byDate = @{}
    $ensureEntry = {
        param([string]$DKey, [string]$FName, [string]$PLabel)
        if (-not $byDate.ContainsKey($DKey)) {
            $byDate[$DKey] = @{
                DateKey          = $DKey
                FolderName       = $FName
                Stage            = $Stage
                PeriodLabel      = $PLabel
                ImportPath       = ""
                RawPath          = ""
                DevPath          = ""
                DevIsSharedFromG = $false
            }
        } else {
            if ([string]::IsNullOrWhiteSpace($byDate[$DKey].PeriodLabel) -and -not [string]::IsNullOrWhiteSpace($PLabel)) {
                $byDate[$DKey].PeriodLabel = $PLabel
            }
        }
    }

    foreach ($it in $impFound) {
        & $ensureEntry $it.DateKey $it.FolderName $it.PeriodLabel
        if ([string]::IsNullOrWhiteSpace($byDate[$it.DateKey].ImportPath)) {
            $byDate[$it.DateKey].ImportPath = $it.FullPath
        }
    }
    foreach ($it in $rawFound) {
        & $ensureEntry $it.DateKey $it.FolderName $it.PeriodLabel
        if ([string]::IsNullOrWhiteSpace($byDate[$it.DateKey].RawPath)) {
            $byDate[$it.DateKey].RawPath = $it.FullPath
        }
    }

    if ($Stage -eq "Work") {
        # 作業用(H:)では H: に取込元またはRAWが存在する日付のみを表示し、同日の G: 現像後フォルダを紐づけ表示
        foreach ($dKey in @($byDate.Keys)) {
            if ($devByDate.ContainsKey($dKey)) {
                $byDate[$dKey].DevPath = $devByDate[$dKey].FullPath
                $byDate[$dKey].DevIsSharedFromG = $true
            }
        }
    } else {
        foreach ($it in $devFound) {
            & $ensureEntry $it.DateKey $it.FolderName $it.PeriodLabel
            if ([string]::IsNullOrWhiteSpace($byDate[$it.DateKey].DevPath)) {
                $byDate[$it.DateKey].DevPath = $it.FullPath
            }
        }
    }

    $targetKeys = @($byDate.Keys | Sort-Object -Descending | Where-Object {
        -not ($Stage -eq "Completed" -and (-not $IncludeWorkOverlap) -and $workDateSet.Contains($_))
    })
    $totalKeys = $targetKeys.Count
    if ($totalKeys -gt 0) {
        Emit-MasterProgress -OnProgress $OnProgress -Message "  対象 $totalKeys 日付の写真情報・子フォルダ整合性を解析中..."
    }

    $outList = New-Object System.Collections.ArrayList
    $idx = 0
    foreach ($dKey in $targetKeys) {
        $idx++
        if ($idx -eq 1 -or ($idx % 10 -eq 0) -or $idx -eq $totalKeys) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [$idx/$totalKeys] $dKey を解析中..."
        }
        $entry = $byDate[$dKey]
        $infoStatus = Get-MasterPhotoInfoStatus -DevPath $entry.DevPath -ImportPath $entry.ImportPath
        $evInfo = Get-MasterEventNamesForDate -DevPath $entry.DevPath -ImportPath $entry.ImportPath
        $mismatches = @(Find-SubFolderNameMismatchesForDate `
            -DateName $entry.FolderName `
            -DateKey $entry.DateKey `
            -Stage $Stage `
            -ImportDateDir $entry.ImportPath `
            -RawDateDir $entry.RawPath `
            -DevDateDir $entry.DevPath)

        $notes = New-Object System.Collections.ArrayList
        if ($mismatches.Count -gt 0) {
            [void]$notes.Add("フォルダ名ズレ($($mismatches.Count)件)")
        }
        $statusText = if ($notes.Count -gt 0) { "⚠ " + ($notes -join " / ") } else { "正常" }

        $stageDisp = if ($Stage -eq "Archive") {
            if (-not [string]::IsNullOrWhiteSpace($entry.PeriodLabel)) { $entry.PeriodLabel } else { "アーカイブ直下" }
        } elseif ($Stage -eq "Work") {
            "作業用 (H:)"
        } else {
            "作業完了後 (G:)"
        }

        [void]$outList.Add([PSCustomObject]@{
            DateKey          = $entry.DateKey
            FolderName       = $entry.FolderName
            Stage            = $Stage
            StageDisplay     = $stageDisp
            PeriodLabel      = $entry.PeriodLabel
            ImportPath       = $entry.ImportPath
            RawPath          = $entry.RawPath
            DevPath          = $entry.DevPath
            DevIsSharedFromG = [bool]$entry.DevIsSharedFromG
            EventNames       = @($evInfo.EventNames)
            EventSummary     = [string]$evInfo.EventSummary
            InfoStatus       = $infoStatus
            StatusText       = $statusText
            HasWarning       = ($notes.Count -gt 0)
            MismatchCount    = $mismatches.Count
            MismatchPlans    = $mismatches
        })
    }

    Emit-MasterProgress -OnProgress $OnProgress -Message "[スキャン完了] $($roots.StageLabel): $($outList.Count) 件の日付フォルダを抽出しました。"
    return @($outList.ToArray())
}

function Move-DirectoryCrossVolumeSafe {
    param(
        [Parameter(Mandatory = $true)][string]$SourceDir,
        [Parameter(Mandatory = $true)][string]$DestDir,
        [scriptblock]$OnProgress = $null
    )
    $srcNorm = $SourceDir.Trim().TrimEnd('\')
    $dstNorm = $DestDir.Trim().TrimEnd('\')
    if (-not (Test-Path -LiteralPath $srcNorm -PathType Container)) {
        throw "移動元フォルダが見つかりません: $srcNorm"
    }
    if (Test-Path -LiteralPath $dstNorm) {
        throw "移動先に同名のフォルダまたはファイルが既に存在します: $dstNorm"
    }

    $dstParent = Split-Path -Parent $dstNorm
    if (-not [string]::IsNullOrWhiteSpace($dstParent) -and -not (Test-Path -LiteralPath $dstParent -PathType Container)) {
        New-Item -ItemType Directory -Path $dstParent -Force | Out-Null
    }

    $srcRoot = [System.IO.Path]::GetPathRoot($srcNorm)
    $dstRoot = [System.IO.Path]::GetPathRoot($dstNorm)

    if (-not [string]::IsNullOrWhiteSpace($srcRoot) -and ($srcRoot -ieq $dstRoot)) {
        Emit-MasterProgress -OnProgress $OnProgress -Message "  同一ドライブ高速移動: $srcNorm -> $dstNorm"
        Move-Item -LiteralPath $srcNorm -Destination $dstNorm -Force -ErrorAction Stop
        return
    }

    # 異なるドライブ間（H: <-> G: / G: <-> J:, L:）はコピー＋全ファイルサイズ検証後に移動元を削除
    New-Item -ItemType Directory -Path $dstNorm -Force | Out-Null

    $srcSubDirs = @(Get-ChildItem -LiteralPath $srcNorm -Directory -Recurse -ErrorAction Stop)
    foreach ($sd in $srcSubDirs) {
        $rel = $sd.FullName.Substring($srcNorm.Length).TrimStart('\')
        $targetSub = Join-Path $dstNorm $rel
        if (-not (Test-Path -LiteralPath $targetSub -PathType Container)) {
            New-Item -ItemType Directory -Path $targetSub -Force | Out-Null
        }
    }

    $srcFiles = @(Get-ChildItem -LiteralPath $srcNorm -File -Recurse -ErrorAction Stop)
    $totalFiles = $srcFiles.Count
    Emit-MasterProgress -OnProgress $OnProgress -Message "  別ドライブ安全コピー開始 (${totalFiles} ファイル): $srcNorm -> $dstNorm"
    $copied = 0
    foreach ($sf in $srcFiles) {
        $rel = $sf.FullName.Substring($srcNorm.Length).TrimStart('\')
        $targetFile = Join-Path $dstNorm $rel
        $targetFileDir = Split-Path -Parent $targetFile
        if (-not (Test-Path -LiteralPath $targetFileDir -PathType Container)) {
            New-Item -ItemType Directory -Path $targetFileDir -Force | Out-Null
        }
        [System.IO.File]::Copy($sf.FullName, $targetFile, $false)
        try {
            [System.IO.File]::SetLastWriteTimeUtc($targetFile, $sf.LastWriteTimeUtc)
        } catch {}
        $copied++
        if ($copied -eq 1 -or ($copied % 25 -eq 0) -or $copied -eq $totalFiles) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "    コピー進捗: $copied / $totalFiles ファイル完了..."
        }
    }

    # 検証: 全ファイルの存在とサイズ完全一致を確認
    Emit-MasterProgress -OnProgress $OnProgress -Message "  全 ${totalFiles} ファイルの存在・サイズ完全一致を検証中..."
    foreach ($sf in $srcFiles) {
        $rel = $sf.FullName.Substring($srcNorm.Length).TrimStart('\')
        $targetFile = Join-Path $dstNorm $rel
        if (-not (Test-Path -LiteralPath $targetFile -PathType Leaf)) {
            throw "コピー検証失敗（ファイル欠落）: $targetFile （移動元は保護されています）"
        }
        $dstLen = (Get-Item -LiteralPath $targetFile -ErrorAction Stop).Length
        if ($dstLen -ne $sf.Length) {
            throw "コピー検証失敗（サイズ不一致）: $targetFile （移動元は保護されています）"
        }
    }

    Emit-MasterProgress -OnProgress $OnProgress -Message "  検証OK → 移動元フォルダを安全削除中: $srcNorm"
    Remove-Item -LiteralPath $srcNorm -Recurse -Force -ErrorAction Stop
}

function Get-StageMovePlan {
    param(
        [Parameter(Mandatory = $true)]$DateRecord,
        [Parameter(Mandatory = $true)][ValidateSet("Work", "Completed", "Archive")][string]$TargetStage,
        [Parameter(Mandatory = $true)][hashtable]$Config
    )
    $srcStage = [string]$DateRecord.Stage
    if ($srcStage -eq $TargetStage) {
        throw "移動元と移動先のステージが同じです ($srcStage)。"
    }

    $dstRoots = Get-MasterStageRoots -Config $Config -Stage $TargetStage
    $periodRel = ""
    if ($TargetStage -eq "Archive") {
        $periodRel = Resolve-ExpectedArchivePeriodRelPath -FolderName ([string]$DateRecord.FolderName) -DateKey ([string]$DateRecord.DateKey) -Config $Config
    }

    $items = New-Object System.Collections.ArrayList
    $kept  = New-Object System.Collections.ArrayList
    $conflicts = New-Object System.Collections.ArrayList

    $addMoveItem = {
        param([string]$RoleLabel, [string]$ColType, [string]$SrcPath, [string]$DstRoot)
        if ([string]::IsNullOrWhiteSpace($SrcPath) -or -not (Test-Path -LiteralPath $SrcPath -PathType Container)) { return }
        if ([string]::IsNullOrWhiteSpace($DstRoot)) { return }
        $leaf = Split-Path -Leaf $SrcPath
        $dstBase = if (-not [string]::IsNullOrWhiteSpace($periodRel)) { Join-Path $DstRoot $periodRel } else { $DstRoot }
        $dstPath = Join-Path $dstBase $leaf
        if ($SrcPath.TrimEnd('\') -ieq $dstPath.TrimEnd('\')) {
            [void]$kept.Add("$RoleLabel : $SrcPath (そのまま維持)")
            return
        }
        $isConf = Test-Path -LiteralPath $dstPath
        if ($isConf) {
            [void]$conflicts.Add("$RoleLabel 移動先に既存フォルダあり: $dstPath")
        }
        [void]$items.Add([PSCustomObject]@{
            RoleLabel  = $RoleLabel
            ColumnType = $ColType
            SourcePath = $SrcPath
            DestPath   = $dstPath
            HasConflict = $isConf
        })
    }

    # 取込元・RAW は全遷移で移動対象
    & $addMoveItem "取込元" "Import" ([string]$DateRecord.ImportPath) $dstRoots.ImportRoot
    & $addMoveItem "RAW"    "RAW"    ([string]$DateRecord.RawPath)    $dstRoots.RawRoot

    # 現像後は Work <-> Completed 間は G:\写真\現像後 を共有維持、Archive との間のみ移動
    if (($srcStage -eq "Work" -and $TargetStage -eq "Completed") -or ($srcStage -eq "Completed" -and $TargetStage -eq "Work")) {
        if (-not [string]::IsNullOrWhiteSpace([string]$DateRecord.DevPath)) {
            [void]$kept.Add("現像後 : $($DateRecord.DevPath) (G:共有のまま維持)")
        }
    } else {
        & $addMoveItem "現像後" "Developed" ([string]$DateRecord.DevPath) $dstRoots.DevRoot
    }

    return [PSCustomObject]@{
        SourceStage = $srcStage
        TargetStage = $TargetStage
        DateKey     = [string]$DateRecord.DateKey
        FolderName  = [string]$DateRecord.FolderName
        PeriodPath  = $periodRel
        Items       = @($items.ToArray())
        KeptItems   = @($kept.ToArray())
        Conflicts   = @($conflicts.ToArray())
    }
}

function Invoke-StageMoveExecution {
    param(
        [Parameter(Mandatory = $true)]$MovePlan,
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [scriptblock]$OnProgress = $null
    )
    $conflicts = @($MovePlan.Conflicts | Where-Object { $null -ne $_ })
    if ($conflicts.Count -gt 0) {
        throw ("移動先に重複フォルダが存在するため中止しました:`r`n" + ($conflicts -join "`r`n"))
    }
    $items = @($MovePlan.Items | Where-Object { $null -ne $_ })
    if ($items.Count -eq 0) {
        throw "移動対象のフォルダが存在しません。"
    }

    Emit-MasterProgress -OnProgress $OnProgress -Message "[段階移動開始] $($MovePlan.DateKey) ($($MovePlan.SourceStage) -> $($MovePlan.TargetStage) / 対象 $($items.Count) ルート)"

    # 実行直前にも再度衝突検証
    foreach ($it in $items) {
        if (Test-Path -LiteralPath $it.DestPath) {
            throw "移動先に既存フォルダが存在するため中止しました: $($it.DestPath)"
        }
    }

    $movedItems = New-Object System.Collections.ArrayList
    $ledgerMoveBatch = New-Object System.Collections.ArrayList
    $ledgerUpdated = 0

    $idx = 0
    foreach ($it in $items) {
        $idx++
        Emit-MasterProgress -OnProgress $OnProgress -Message "[$idx/$($items.Count)] [$($it.RoleLabel)] 移動開始: $($it.SourcePath) -> $($it.DestPath)"
        Move-DirectoryCrossVolumeSafe -SourceDir $it.SourcePath -DestDir $it.DestPath -OnProgress $OnProgress
        [void]$movedItems.Add([PSCustomObject]@{
            RoleLabel  = $it.RoleLabel
            ColumnType = $it.ColumnType
            SourcePath = $it.SourcePath
            DestPath   = $it.DestPath
        })
        [void]$ledgerMoveBatch.Add(@{
            OldBasePath = $it.SourcePath
            NewBasePath = $it.DestPath
            ColumnType  = $it.ColumnType
        })
    }

    if ($ledgerMoveBatch.Count -gt 0) {
        if (Get-Command Update-PhotoLedgerPathsAfterMoveBatch -ErrorAction SilentlyContinue) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "Excel台帳パスを一括追従更新中 ($($ledgerMoveBatch.Count) ルートをまとめて1回で反映)..."
            $u = Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @($ledgerMoveBatch.ToArray()) -Config $Config
            $ledgerUpdated = [int]$u
            Emit-MasterProgress -OnProgress $OnProgress -Message "  Excel台帳パス一括追従完了: ${ledgerUpdated} 行を更新しました。"
        } elseif (Get-Command Update-PhotoLedgerPathsAfterMove -ErrorAction SilentlyContinue) {
            foreach ($lm in $ledgerMoveBatch) {
                Emit-MasterProgress -OnProgress $OnProgress -Message "  Excel台帳パス ($($lm.ColumnType)) を追従更新中..."
                $u = Update-PhotoLedgerPathsAfterMove -OldBasePath $lm.OldBasePath -NewBasePath $lm.NewBasePath -ColumnType $lm.ColumnType -Config $Config
                $ledgerUpdated += [int]$u
            }
        }
    }

    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message "Master段階移動完了: $($MovePlan.DateKey) ($($MovePlan.SourceStage) -> $($MovePlan.TargetStage) / 移動=$($movedItems.Count)件 / 台帳更新=${ledgerUpdated}行)" -ModuleName "PhotoToolsMaster" -Level "INFO" | Out-Null
    }
    Emit-MasterProgress -OnProgress $OnProgress -Message "[段階移動完了] $($MovePlan.DateKey): $($movedItems.Count) ルート移動 / Excel台帳更新 ${ledgerUpdated} 行"

    return [PSCustomObject]@{
        SourceStage       = $MovePlan.SourceStage
        TargetStage       = $MovePlan.TargetStage
        DateKey           = $MovePlan.DateKey
        MovedCount        = $movedItems.Count
        LedgerUpdatedRows = $ledgerUpdated
        MovedItems        = @($movedItems.ToArray())
        KeptItems         = @($MovePlan.KeptItems | Where-Object { $null -ne $_ })
    }
}

function Resolve-PhotoStageForPaths {
    param(
        [hashtable]$Config = @{},
        [string]$ImportPath = "",
        [string]$RawPath = "",
        [string]$DevPath = ""
    )
    $isUnder = {
        param([string]$TargetPath, [string]$BaseRoot)
        $t = Normalize-MasterRootPath $TargetPath
        $b = Normalize-MasterRootPath $BaseRoot
        if ([string]::IsNullOrWhiteSpace($t) -or [string]::IsNullOrWhiteSpace($b)) { return $false }
        if ($t -ieq $b) { return $true }
        $pfx = if ($b.EndsWith('\')) { $b } else { $b + '\' }
        return $t.StartsWith($pfx, [System.StringComparison]::OrdinalIgnoreCase)
    }

    $workRoots = Get-MasterStageRoots -Config $Config -Stage "Work"
    $archRoots = Get-MasterStageRoots -Config $Config -Stage "Archive"

    if ((& $isUnder $ImportPath $workRoots.ImportRoot) -or (& $isUnder $RawPath $workRoots.RawRoot)) {
        return "Work"
    }
    if ((& $isUnder $DevPath $archRoots.DevRoot) -or (& $isUnder $ImportPath $archRoots.ImportRoot) -or (& $isUnder $RawPath $archRoots.RawRoot)) {
        return "Archive"
    }
    return "Completed"
}

function Invoke-StageMoveBatchExecution {
    param(
        [Parameter(Mandatory = $true)][object[]]$MovePlans,
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [scriptblock]$OnProgress = $null
    )
    $planList = @($MovePlans | Where-Object { $null -ne $_ })
    if ($planList.Count -eq 0) {
        throw "移動対象の日付フォルダがありません。"
    }

    # 全件事前衝突チェック
    $allConflicts = New-Object System.Collections.ArrayList
    foreach ($pl in $planList) {
        foreach ($cf in @($pl.Conflicts | Where-Object { $null -ne $_ })) {
            [void]$allConflicts.Add("[$($pl.DateKey)] $cf")
        }
        foreach ($it in @($pl.Items | Where-Object { $null -ne $_ })) {
            if (Test-Path -LiteralPath $it.DestPath) {
                [void]$allConflicts.Add("[$($pl.DateKey)] 移動先に既存フォルダあり: $($it.DestPath)")
            }
        }
    }
    if ($allConflicts.Count -gt 0) {
        throw ("移動先に重複フォルダが存在するため一括移動を中止しました:`r`n" + ($allConflicts -join "`r`n"))
    }

    $totalPlans = $planList.Count
    Emit-MasterProgress -OnProgress $OnProgress -Message "[一括アーカイブ移動開始] 対象 ${totalPlans} 日付を順次移動します..."

    $movedDateCount = 0
    $movedRootCount = 0
    $ledgerMoveBatch = New-Object System.Collections.ArrayList
    $errors = New-Object System.Collections.ArrayList
    $movedDates = New-Object System.Collections.ArrayList

    $pIdx = 0
    foreach ($pl in $planList) {
        $pIdx++
        $items = @($pl.Items | Where-Object { $null -ne $_ })
        if ($items.Count -eq 0) { continue }
        Emit-MasterProgress -OnProgress $OnProgress -Message "=== [$pIdx/$totalPlans] $($pl.DateKey) ($($pl.SourceStage) -> $($pl.TargetStage) / $($items.Count) ルート) ==="
        $dateHadError = $false
        $dateMoved = 0
        $rIdx = 0
        foreach ($it in $items) {
            $rIdx++
            try {
                Emit-MasterProgress -OnProgress $OnProgress -Message "  [$rIdx/$($items.Count)] [$($it.RoleLabel)] $($it.SourcePath) -> $($it.DestPath)"
                Move-DirectoryCrossVolumeSafe -SourceDir $it.SourcePath -DestDir $it.DestPath -OnProgress $OnProgress
                $movedRootCount++
                $dateMoved++
                [void]$ledgerMoveBatch.Add(@{
                    OldBasePath = $it.SourcePath
                    NewBasePath = $it.DestPath
                    ColumnType  = $it.ColumnType
                })
            } catch {
                $dateHadError = $true
                $em = "[$($pl.DateKey) / $($it.RoleLabel)] $($_.Exception.Message)"
                [void]$errors.Add($em)
                Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $em"
            }
        }
        if ($dateMoved -gt 0) {
            $movedDateCount++
            [void]$movedDates.Add([string]$pl.DateKey)
        }
        if ($dateHadError) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [注意] $($pl.DateKey) の一部移動でエラーが発生しました。"
        }
    }

    $ledgerUpdated = 0
    if ($ledgerMoveBatch.Count -gt 0) {
        if (Get-Command Update-PhotoLedgerPathsAfterMoveBatch -ErrorAction SilentlyContinue) {
            try {
                Emit-MasterProgress -OnProgress $OnProgress -Message "Excel台帳パスを一括追従更新中 ($($ledgerMoveBatch.Count) ルート分をまとめて1回で反映)..."
                $u = Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @($ledgerMoveBatch.ToArray()) -Config $Config
                $ledgerUpdated = [int]$u
                Emit-MasterProgress -OnProgress $OnProgress -Message "  Excel台帳パス一括追従完了: ${ledgerUpdated} 行を更新しました。"
            } catch {
                $le = "Excel台帳一括更新エラー: $($_.Exception.Message)"
                [void]$errors.Add($le)
                Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $le"
            }
        } elseif (Get-Command Update-PhotoLedgerPathsAfterMove -ErrorAction SilentlyContinue) {
            foreach ($lm in $ledgerMoveBatch) {
                try {
                    $u = Update-PhotoLedgerPathsAfterMove -OldBasePath $lm.OldBasePath -NewBasePath $lm.NewBasePath -ColumnType $lm.ColumnType -Config $Config
                    $ledgerUpdated += [int]$u
                } catch {
                    [void]$errors.Add("Excel台帳更新エラー ($($lm.OldBasePath)): $($_.Exception.Message)")
                }
            }
        }
    }

    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message "Master一括移動完了: 対象=${movedDateCount}日付 / 移動=${movedRootCount}ルート / 台帳更新=${ledgerUpdated}行 / エラー=$($errors.Count)件" -ModuleName "PhotoToolsMaster" -Level "INFO" | Out-Null
    }
    Emit-MasterProgress -OnProgress $OnProgress -Message "[一括アーカイブ移動完了] 対象: ${movedDateCount}日付 / 移動ルート: ${movedRootCount}件 / 台帳更新: ${ledgerUpdated}行"

    return [PSCustomObject]@{
        MovedDateCount    = $movedDateCount
        MovedRootCount    = $movedRootCount
        LedgerUpdatedRows = $ledgerUpdated
        MovedDates        = @($movedDates.ToArray())
        Errors            = @($errors.ToArray())
    }
}

function ConvertTo-MasterQuarterMonthInts {
    param(
        [object]$RawVal,
        [int[]]$DefaultMonths
    )
    if ($null -eq $RawVal) { return $DefaultMonths }
    $list = New-Object System.Collections.Generic.List[int]
    if ($RawVal -is [string]) {
        foreach ($tok in ($RawVal -split '[,\s;]+')) {
            $n = 0
            if ([int]::TryParse($tok.Trim(), [ref]$n) -and $n -ge 1 -and $n -le 12) {
                [void]$list.Add($n)
            }
        }
    } else {
        foreach ($el in @($RawVal)) {
            $n = 0
            if ([int]::TryParse(([string]$el).Trim(), [ref]$n) -and $n -ge 1 -and $n -le 12) {
                [void]$list.Add($n)
            }
        }
    }
    if ($list.Count -eq 0) { return $DefaultMonths }
    return @($list.ToArray())
}

function Resolve-ExpectedArchivePeriodRelPath {
    param(
        [string]$FolderName = "",
        [string]$DateKey = "",
        [hashtable]$Config = @{}
    )
    $dk = if (-not [string]::IsNullOrWhiteSpace($DateKey)) { $DateKey.Trim() } else { "" }
    if ($dk -notmatch '^(\d{4})-(\d{2})-(\d{2})$' -and -not [string]::IsNullOrWhiteSpace($FolderName)) {
        $dk = ConvertTo-MasterDateKey -FolderName $FolderName
    }
    $yearNum = 0
    $monthNum = 0
    if ($dk -match '^(\d{4})-(\d{2})-(\d{2})$') {
        $yearNum  = [int]$Matches[1]
        $monthNum = [int]$Matches[2]
    } elseif (-not [string]::IsNullOrWhiteSpace($dk)) {
        [datetime]$parsedDt = [datetime]::MinValue
        if ([datetime]::TryParse($dk, [ref]$parsedDt)) {
            $yearNum  = $parsedDt.Year
            $monthNum = $parsedDt.Month
        }
    }
    if ($yearNum -le 0 -or $monthNum -lt 1 -or $monthNum -gt 12) { return "" }

    $ap = $null
    if ($null -ne $Config -and $Config.ContainsKey("ArchivePeriod") -and $Config["ArchivePeriod"] -is [System.Collections.IDictionary]) {
        $ap = $Config["ArchivePeriod"]
    }
    $getQ = {
        param([string]$Key, [int[]]$Def)
        $raw = $null
        if ($null -ne $ap -and $ap.ContainsKey($Key)) { $raw = $ap[$Key] }
        elseif ($null -ne $Config -and $Config.ContainsKey($Key)) { $raw = $Config[$Key] }
        return ConvertTo-MasterQuarterMonthInts -RawVal $raw -DefaultMonths $Def
    }
    $q1 = & $getQ "Q1_Months" @(1, 2, 3)
    $q2 = & $getQ "Q2_Months" @(4, 5, 6)
    $q3 = & $getQ "Q3_Months" @(7, 8, 9)
    $q4 = & $getQ "Q4_Months" @(10, 11, 12)

    $qNum = 1
    if ($q1 -contains $monthNum) { $qNum = 1 }
    elseif ($q2 -contains $monthNum) { $qNum = 2 }
    elseif ($q3 -contains $monthNum) { $qNum = 3 }
    elseif ($q4 -contains $monthNum) { $qNum = 4 }
    else { $qNum = [int][math]::Ceiling($monthNum / 3.0) }

    return ("{0}年\{1}期" -f $yearNum, $qNum)
}

function Find-ArchivePeriodMismatches {
    param(
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [scriptblock]$OnProgress = $null
    )
    $archRoots = Get-MasterStageRoots -Config $Config -Stage "Archive"
    $rootDefs = @(
        @{ Key = "Dev"; Label = "現像後(J:)"; ColumnType = "Developed"; Path = $archRoots.DevRoot },
        @{ Key = "Imp"; Label = "取込元(J:)"; ColumnType = "Import";    Path = $archRoots.ImportRoot },
        @{ Key = "Raw"; Label = "RAW(L:)";    ColumnType = "RAW";       Path = $archRoots.RawRoot }
    )

    Emit-MasterProgress -OnProgress $OnProgress -Message "[アーカイブ年\期チェック] 全3ルート (現像後 J: / 取込元 J: / RAW L:) を走査中..."

    $plans = New-Object System.Collections.ArrayList
    foreach ($rd in $rootDefs) {
        $rootBase = Normalize-MasterRootPath $rd.Path
        if ([string]::IsNullOrWhiteSpace($rootBase) -or -not (Test-Path -LiteralPath $rootBase -PathType Container)) {
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [$($rd.Label)] ルート未検出・スキップ: $rootBase"
            continue
        }
        $found = @(Find-DateFoldersUnderRoot -RootPath $rootBase -MaxDepth 3 -OnProgress $OnProgress -ProgressLabel $rd.Label)
        foreach ($it in $found) {
            $expectedPeriod = Resolve-ExpectedArchivePeriodRelPath -FolderName $it.FolderName -DateKey $it.DateKey -Config $Config
            if ([string]::IsNullOrWhiteSpace($expectedPeriod)) { continue }

            $expectedParent = Join-Path $rootBase $expectedPeriod
            $expectedDest   = Join-Path $expectedParent $it.FolderName
            $curNorm = $it.FullPath.Trim().TrimEnd('\')
            $expNorm = $expectedDest.Trim().TrimEnd('\')
            if ($curNorm -ieq $expNorm) { continue }

            $curPeriodDisp = if ([string]::IsNullOrWhiteSpace($it.PeriodLabel)) { "(アーカイブ直下)" } else { [string]$it.PeriodLabel }
            $reason = if ([string]::IsNullOrWhiteSpace($it.PeriodLabel)) {
                "直下未分類 → $expectedPeriod へ仕分け"
            } else {
                "期ズレ ($curPeriodDisp → $expectedPeriod)"
            }
            $hasConflict = Test-Path -LiteralPath $expectedDest

            [void]$plans.Add([PSCustomObject]@{
                DateKey        = $it.DateKey
                FolderName     = $it.FolderName
                RootKey        = $rd.Key
                RootLabel      = $rd.Label
                ColumnType     = $rd.ColumnType
                RootBasePath   = $rootBase
                CurrentPeriod  = $curPeriodDisp
                ExpectedPeriod = $expectedPeriod
                SourcePath     = $it.FullPath
                DestPath       = $expectedDest
                Reason         = $reason
                HasConflict    = $hasConflict
            })
        }
    }

    $sorted = @($plans.ToArray() | Sort-Object -Property @(
        @{ Expression = { $_.DateKey }; Descending = $true },
        @{ Expression = { $_.RootLabel }; Ascending = $true }
    ))
    Emit-MasterProgress -OnProgress $OnProgress -Message "[アーカイブ年\期チェック完了] 未分類・期ズレ $($sorted.Count) 件を検出しました。"
    return @($sorted)
}

function Invoke-ArchivePeriodNormalization {
    param(
        [Parameter(Mandatory = $true)][object[]]$Plans,
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [scriptblock]$OnProgress = $null
    )
    $movedCount = 0
    $skippedConflict = 0
    $cleanedEmptyDirs = 0
    $ledgerUpdated = 0
    $errors = New-Object System.Collections.ArrayList
    $details = New-Object System.Collections.ArrayList
    $parentsToCheck = New-Object System.Collections.ArrayList
    $ledgerMoveBatch = New-Object System.Collections.ArrayList

    $planList = @($Plans | Where-Object { $null -ne $_ })
    Emit-MasterProgress -OnProgress $OnProgress -Message "[アーカイブ年\期整理開始] 対象 $($planList.Count) 件を処理します..."

    $idx = 0
    foreach ($p in $planList) {
        $idx++
        if ($p.HasConflict -or (Test-Path -LiteralPath $p.DestPath)) {
            $skippedConflict++
            $skipMsg = "[スキップ(同名衝突)] $($p.DateKey) [$($p.RootLabel)] $($p.SourcePath) -> $($p.DestPath)"
            [void]$details.Add($skipMsg)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [$idx/$($planList.Count)] $skipMsg"
            continue
        }
        if (-not (Test-Path -LiteralPath $p.SourcePath -PathType Container)) {
            continue
        }
        try {
            Emit-MasterProgress -OnProgress $OnProgress -Message "[$idx/$($planList.Count)] [$($p.RootLabel)] $($p.DateKey): $($p.CurrentPeriod) -> $($p.ExpectedPeriod)"
            $srcParent = Split-Path -Parent ($p.SourcePath.Trim().TrimEnd('\'))
            Move-DirectoryCrossVolumeSafe -SourceDir $p.SourcePath -DestDir $p.DestPath -OnProgress $OnProgress
            $movedCount++
            $okMsg = "[整理完了] $($p.DateKey) [$($p.RootLabel)] $($p.CurrentPeriod) -> $($p.ExpectedPeriod)"
            [void]$details.Add($okMsg)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  $okMsg"

            if (-not [string]::IsNullOrWhiteSpace($srcParent)) {
                [void]$parentsToCheck.Add(@{ DirPath = $srcParent; RootBase = (Normalize-MasterRootPath $p.RootBasePath) })
            }
            [void]$ledgerMoveBatch.Add(@{
                OldBasePath = $p.SourcePath
                NewBasePath = $p.DestPath
                ColumnType  = $p.ColumnType
            })
        } catch {
            $em = "$($p.DateKey) [$($p.RootLabel)] $($p.SourcePath) -> $($p.DestPath): $($_.Exception.Message)"
            [void]$errors.Add($em)
            Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $em"
        }
    }

    if ($ledgerMoveBatch.Count -gt 0) {
        if (Get-Command Update-PhotoLedgerPathsAfterMoveBatch -ErrorAction SilentlyContinue) {
            try {
                Emit-MasterProgress -OnProgress $OnProgress -Message "Excel台帳パスを一括追従更新中 ($($ledgerMoveBatch.Count) 件の移動分をまとめて1回で反映)..."
                $u = Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @($ledgerMoveBatch.ToArray()) -Config $Config
                $ledgerUpdated = [int]$u
                Emit-MasterProgress -OnProgress $OnProgress -Message "  Excel台帳パス一括追従完了: ${ledgerUpdated} 行を更新しました。"
            } catch {
                $le = "Excel台帳一括更新エラー: $($_.Exception.Message)"
                [void]$errors.Add($le)
                Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $le"
            }
        } elseif (Get-Command Update-PhotoLedgerPathsAfterMove -ErrorAction SilentlyContinue) {
            foreach ($lm in $ledgerMoveBatch) {
                try {
                    $u = Update-PhotoLedgerPathsAfterMove -OldBasePath $lm.OldBasePath -NewBasePath $lm.NewBasePath -ColumnType $lm.ColumnType -Config $Config
                    $ledgerUpdated += [int]$u
                } catch {
                    $le = "Excel台帳更新エラー ($($lm.OldBasePath)): $($_.Exception.Message)"
                    [void]$errors.Add($le)
                    Emit-MasterProgress -OnProgress $OnProgress -Message "  [エラー] $le"
                }
            }
        }
    }

    # 移動後に空になった旧「年\期」「年」フォルダのみ安全に清掃（ルート自体は絶対に消さない）
    if ($parentsToCheck.Count -gt 0) {
        Emit-MasterProgress -OnProgress $OnProgress -Message "移動後の空フォルダ清掃をチェック中..."
    }
    $checkedDirs = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in @($parentsToCheck.ToArray())) {
        $cur = ([string]$entry.DirPath).Trim().TrimEnd('\')
        $rootStop = ([string]$entry.RootBase).Trim().TrimEnd('\')
        $guardDepth = 0
        while ($guardDepth -lt 4 -and -not [string]::IsNullOrWhiteSpace($cur) -and ($cur -ine $rootStop)) {
            $guardDepth++
            if (-not [string]::IsNullOrWhiteSpace($rootStop)) {
                $prefixCheck = if ($rootStop.EndsWith('\')) { $rootStop } else { $rootStop + '\' }
                if (-not $cur.StartsWith($prefixCheck, [System.StringComparison]::OrdinalIgnoreCase)) { break }
            }
            if (-not $checkedDirs.Add($cur)) {
                $cur = Split-Path -Parent $cur
                continue
            }
            if (Test-Path -LiteralPath $cur -PathType Container) {
                $rem = @(Get-ChildItem -LiteralPath $cur -Force -ErrorAction SilentlyContinue)
                if ($rem.Count -eq 0) {
                    try {
                        Remove-Item -LiteralPath $cur -Force -ErrorAction Stop
                        $cleanedEmptyDirs++
                        [void]$details.Add("[空フォルダ清掃] $cur")
                        Emit-MasterProgress -OnProgress $OnProgress -Message "  [空フォルダ清掃] $cur"
                    } catch {
                        break
                    }
                } else {
                    break
                }
            }
            $nextParent = Split-Path -Parent $cur
            if ([string]::IsNullOrWhiteSpace($nextParent) -or ($nextParent.TrimEnd('\') -ieq $cur)) { break }
            $cur = $nextParent.TrimEnd('\')
        }
    }

    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message "アーカイブ年\期整理完了: 移動=${movedCount}件 / 衝突スキップ=${skippedConflict}件 / 空フォルダ清掃=${cleanedEmptyDirs}件 / 台帳更新=${ledgerUpdated}行" -ModuleName "PhotoToolsMaster" -Level "INFO" | Out-Null
    }
    Emit-MasterProgress -OnProgress $OnProgress -Message "[アーカイブ年\期整理完了] 移動: ${movedCount}件 / 衝突スキップ: ${skippedConflict}件 / 空フォルダ清掃: ${cleanedEmptyDirs}件 / 台帳更新: ${ledgerUpdated}行"

    return [PSCustomObject]@{
        MovedCount           = $movedCount
        SkippedConflictCount = $skippedConflict
        CleanedEmptyDirCount = $cleanedEmptyDirs
        LedgerUpdatedRows    = $ledgerUpdated
        Errors               = @($errors.ToArray())
        Details              = @($details.ToArray())
    }
}

function Invoke-MasterCrossStageDiagnostics {
    param(
        [Parameter(Mandatory = $true)][hashtable]$Config,
        [scriptblock]$OnProgress = $null
    )
    $report = New-Object System.Collections.ArrayList
    $allMismatches = New-Object System.Collections.ArrayList

    Emit-MasterProgress -OnProgress $OnProgress -Message "[総合診断開始] 全3段階の横断スキャンを開始します..."
    Emit-MasterProgress -OnProgress $OnProgress -Message "[診断 1/4] 作業用 (H:) をスキャン中..."
    $workList     = @(Find-MasterStageDateFolders -Config $Config -Stage "Work" -OnProgress $OnProgress)

    Emit-MasterProgress -OnProgress $OnProgress -Message "[診断 2/4] 作業完了後 (G:) をスキャン中..."
    $compListAll  = @(Find-MasterStageDateFolders -Config $Config -Stage "Completed" -IncludeWorkOverlap -OnProgress $OnProgress)
    $workKeySet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($wr in $workList) { [void]$workKeySet.Add([string]$wr.DateKey) }
    $compListView = @($compListAll | Where-Object { -not $workKeySet.Contains([string]$_.DateKey) })

    Emit-MasterProgress -OnProgress $OnProgress -Message "[診断 3/4] 長期アーカイブ (J:, L:) をスキャン中..."
    $archList     = @(Find-MasterStageDateFolders -Config $Config -Stage "Archive" -OnProgress $OnProgress)

    Emit-MasterProgress -OnProgress $OnProgress -Message "[診断 4/4] 既存アーカイブの年度・期仕分けズレを検査中..."
    $archPeriodPlans = @(Find-ArchivePeriodMismatches -Config $Config -OnProgress $OnProgress)

    [void]$report.Add("[診断開始] 全3段階（作業用 H: / 作業完了後 G: / 長期アーカイブ J:, L:）を横断スキャンしました。")
    [void]$report.Add("  ・作業用 (H:)         : $($workList.Count) 件の日付フォルダ")
    [void]$report.Add("  ・作業完了後 (G:)     : $($compListView.Count) 件の日付フォルダ（※作業用 H: にある日付は除外済）")
    [void]$report.Add("  ・長期アーカイブ(J:,L:): $($archList.Count) 件の日付フォルダ")
    [void]$report.Add("")

    # 1. ステージ跨ぎ重複チェック
    $stageMap = @{}
    $regLoc = {
        param([string]$DKey, [string]$StageLbl, [string]$RoleLbl, [string]$FullPath)
        if ([string]::IsNullOrWhiteSpace($FullPath)) { return }
        if (-not $stageMap.ContainsKey($DKey)) { $stageMap[$DKey] = New-Object System.Collections.ArrayList }
        [void]$stageMap[$DKey].Add([PSCustomObject]@{ Stage = $StageLbl; Role = $RoleLbl; Path = $FullPath })
    }
    foreach ($r in $workList) {
        & $regLoc $r.DateKey "作業用(H:)" "取込元" $r.ImportPath
        & $regLoc $r.DateKey "作業用(H:)" "RAW"    $r.RawPath
    }
    foreach ($r in $compListAll) {
        & $regLoc $r.DateKey "作業完了後(G:)" "取込元" $r.ImportPath
        & $regLoc $r.DateKey "作業完了後(G:)" "RAW"    $r.RawPath
        & $regLoc $r.DateKey "作業完了後(G:)" "現像後" $r.DevPath
    }
    foreach ($r in $archList) {
        & $regLoc $r.DateKey "長期アーカイブ(J:,L:)" "取込元" $r.ImportPath
        & $regLoc $r.DateKey "長期アーカイブ(J:,L:)" "RAW"    $r.RawPath
        & $regLoc $r.DateKey "長期アーカイブ(J:,L:)" "現像後" $r.DevPath
    }

    $overlapCount = 0
    foreach ($dKey in @($stageMap.Keys | Sort-Object -Descending)) {
        $locs = @($stageMap[$dKey])
        $hasArch = @($locs | Where-Object { $_.Stage -like "長期アーカイブ*" }).Count -gt 0
        $hasNonArch = @($locs | Where-Object { $_.Stage -notlike "長期アーカイブ*" }).Count -gt 0
        $hasWorkImp = @($locs | Where-Object { $_.Stage -eq "作業用(H:)" -and $_.Role -eq "取込元" }).Count -gt 0
        $hasCompImp = @($locs | Where-Object { $_.Stage -eq "作業完了後(G:)" -and $_.Role -eq "取込元" }).Count -gt 0
        $hasWorkRaw = @($locs | Where-Object { $_.Stage -eq "作業用(H:)" -and $_.Role -eq "RAW" }).Count -gt 0
        $hasCompRaw = @($locs | Where-Object { $_.Stage -eq "作業完了後(G:)" -and $_.Role -eq "RAW" }).Count -gt 0

        if (($hasArch -and $hasNonArch) -or ($hasWorkImp -and $hasCompImp) -or ($hasWorkRaw -and $hasCompRaw)) {
            $overlapCount++
            [void]$report.Add("[警告: ステージ跨ぎ重複] $dKey が複数ステージに存在します:")
            foreach ($lc in $locs) {
                [void]$report.Add("    - [$($lc.Stage) / $($lc.Role)] $($lc.Path)")
            }
        }
    }
    if ($overlapCount -eq 0) {
        [void]$report.Add("[OK] ステージ跨ぎの重複残存は検出されませんでした。")
    }

    # 2. 3ルート間の子フォルダ名ズレチェック（現像後最優先）
    [void]$report.Add("")
    $seenPlanKey = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($rec in (@($workList) + @($compListView) + @($archList))) {
        foreach ($mp in @($rec.MismatchPlans)) {
            $pk = "$($mp.OldPath)|$($mp.NewName)"
            if ($seenPlanKey.Add($pk)) {
                [void]$allMismatches.Add($mp)
            }
        }
    }
    if ($allMismatches.Count -gt 0) {
        [void]$report.Add("[警告: 子フォルダ名ズレ（現像後最優先）] 3ルート間で $($allMismatches.Count) 件のフォルダ名不一致を検出しました:")
        foreach ($mp in $allMismatches) {
            $cfNote = if ($mp.HasConflict) { " ※移動先衝突あり" } else { "" }
            [void]$report.Add("    - [$($mp.DateKey) / $($mp.Stage) / $($mp.RootLabel)] $($mp.OldName) -> $($mp.NewName) ($($mp.Reason))$cfNote")
        }
        [void]$report.Add("  → 「検出したフォルダ名ズレを一括自動同期」ボタンから確認のうえ自動同期できます。")
    } else {
        [void]$report.Add("[OK] 3ルート間の子フォルダ名ズレは検出されませんでした。")
    }

    # 3. 既存アーカイブの年度・期仕分け整合チェック（全3ルート: J:取込 / L:RAW / J:現像後）
    [void]$report.Add("")
    if ($archPeriodPlans.Count -gt 0) {
        [void]$report.Add("[警告: アーカイブ年度・期仕分けズレ] 既存アーカイブで $($archPeriodPlans.Count) 件の未分類／期ズレを検出しました:")
        foreach ($ap in $archPeriodPlans) {
            $cfNote = if ($ap.HasConflict) { " ※移動先衝突あり（スキップ対象）" } else { "" }
            [void]$report.Add("    - [$($ap.DateKey) / $($ap.RootLabel)] $($ap.CurrentPeriod) -> $($ap.ExpectedPeriod) ($($ap.Reason))$cfNote")
        }
        [void]$report.Add("  → 「アーカイブ年\期仕分けを一括整理」ボタンからプレビュー確認のうえ一括移動できます。")
    } else {
        [void]$report.Add("[OK] 既存アーカイブの年度・期仕分けズレは検出されませんでした。")
    }

    [void]$report.Add("")
    [void]$report.Add("[診断完了] ステージ重複: $overlapCount 件 / フォルダ名ズレ: $($allMismatches.Count) 件 / アーカイブ年\期ズレ: $($archPeriodPlans.Count) 件")
    Emit-MasterProgress -OnProgress $OnProgress -Message "[総合診断完了] ステージ重複: $overlapCount 件 / フォルダ名ズレ: $($allMismatches.Count) 件 / アーカイブ年\期ズレ: $($archPeriodPlans.Count) 件"

    return [PSCustomObject]@{
        WorkCount                  = $workList.Count
        CompletedCount             = $compListView.Count
        ArchiveCount               = $archList.Count
        OverlapCount               = $overlapCount
        MismatchCount              = $allMismatches.Count
        AllMismatchPlans           = @($allMismatches.ToArray())
        ArchivePeriodMismatchCount = $archPeriodPlans.Count
        ArchivePeriodPlans         = @($archPeriodPlans)
        ReportLines                = @($report.ToArray())
    }
}
