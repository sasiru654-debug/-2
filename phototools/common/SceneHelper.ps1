#requires -Version 5.1
# ==============================================================================
# SceneHelper.ps1 - Scene / Costume History and Same Model Search (UTF-8 BOM / CRLF)
# ==============================================================================

function Get-Tag {
    param([int[]]$Codes)
    $sb = New-Object System.Text.StringBuilder
    foreach ($c in $Codes) { [void]$sb.Append([char]$c) }
    return $sb.ToString()
}

function Get-ScenePropStr {
    param(
        [object]$Obj,
        [string[]]$Names,
        [string]$DefaultVal = ""
    )
    if ($null -eq $Obj) { return $DefaultVal }
    if ($Obj -is [System.Collections.IDictionary]) {
        foreach ($n in $Names) {
            if ($Obj.Contains($n) -and $null -ne $Obj[$n]) {
                return ([string]$Obj[$n]).Trim()
            }
        }
        return $DefaultVal
    }
    foreach ($n in $Names) {
        $prop = $Obj.PSObject.Properties[$n]
        if ($null -ne $prop -and $null -ne $prop.Value) {
            return ([string]$prop.Value).Trim()
        }
    }
    return $DefaultVal
}

function Get-SceneHistoryPath {
    param([hashtable]$Config = @{})
    if ($null -ne $Config) {
        if ($Config.ContainsKey("SceneHistoryPath") -and -not [string]::IsNullOrWhiteSpace([string]$Config["SceneHistoryPath"])) {
            return [string]$Config["SceneHistoryPath"]
        }
        if ($Config.ContainsKey("DataDir") -and -not [string]::IsNullOrWhiteSpace([string]$Config["DataDir"])) {
            return (Join-Path ([string]$Config["DataDir"]) "scene_history.json")
        }
        if ($Config.ContainsKey("RootDir") -and -not [string]::IsNullOrWhiteSpace([string]$Config["RootDir"])) {
            return (Join-Path ([string]$Config["RootDir"]) "data\scene_history.json")
        }
    }
    $root = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) { Split-Path -Parent $PSScriptRoot } else { "D:\PhotoTools" }
    return (Join-Path $root "data\scene_history.json")
}

function Ensure-SceneHistoryFile {
    param(
        [hashtable]$Config = @{},
        [string]$HistoryPath = ""
    )
    $path = if (-not [string]::IsNullOrWhiteSpace($HistoryPath)) { $HistoryPath } else { Get-SceneHistoryPath -Config $Config }
    if ([string]::IsNullOrWhiteSpace($path)) { return }
    try {
        $dir = [System.IO.Path]::GetDirectoryName($path)
        if (-not [string]::IsNullOrWhiteSpace($dir) -and -not (Test-Path -LiteralPath $dir)) {
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
        }
        if (-not (Test-Path -LiteralPath $path)) {
            $utf8Bom = New-Object System.Text.UTF8Encoding($true)
            [System.IO.File]::WriteAllText($path, "[]`r`n", $utf8Bom)
        }
    } catch {}
}

function Read-SceneHistory {
    param(
        [hashtable]$Config = @{},
        [string]$HistoryPath = ""
    )
    $path = if (-not [string]::IsNullOrWhiteSpace($HistoryPath)) { $HistoryPath } else { Get-SceneHistoryPath -Config $Config }
    if (-not (Test-Path -LiteralPath $path)) {
        Ensure-SceneHistoryFile -Config $Config -HistoryPath $path
        return @()
    }
    try {
        $raw = ([System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
        if ([string]::IsNullOrWhiteSpace($raw)) { return @() }
        $parsed = $raw | ConvertFrom-Json
        if ($null -eq $parsed) { return @() }
        $arr = @($parsed)
        return $arr
    } catch {
        return @()
    }
}

function Save-SceneHistoryEntry {
    param(
        [string]$Category = "Event",
        [string]$SceneName = "",
        [string]$ModelName = "",
        [string]$CostumeOrChar = "",
        [string]$DateStr = "",
        [hashtable]$Config = @{},
        [string]$HistoryPath = ""
    )
    if ([string]::IsNullOrWhiteSpace($SceneName) -and [string]::IsNullOrWhiteSpace($CostumeOrChar) -and [string]::IsNullOrWhiteSpace($ModelName)) {
        return
    }
    $path = if (-not [string]::IsNullOrWhiteSpace($HistoryPath)) { $HistoryPath } else { Get-SceneHistoryPath -Config $Config }
    Ensure-SceneHistoryFile -Config $Config -HistoryPath $path

    $list = New-Object System.Collections.ArrayList
    foreach ($item in @(Read-SceneHistory -Config $Config -HistoryPath $path)) {
        if ($null -ne $item) { [void]$list.Add($item) }
    }

    $catNorm = if ([string]::IsNullOrWhiteSpace($Category)) { "Event" } else { $Category.Trim() }
    $scnNorm = if ($null -eq $SceneName) { "" } else { $SceneName.Trim() }
    $modNorm = if ($null -eq $ModelName) { "" } else { $ModelName.Trim() }
    $cosNorm = if ($null -eq $CostumeOrChar) { "" } else { $CostumeOrChar.Trim() }
    $dtNorm  = if ($null -eq $DateStr) { "" } else { $DateStr.Trim() }
    $nowStr  = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")

    $matchedIdx = -1
    for ($i = 0; $i -lt $list.Count; $i++) {
        $it = $list[$i]
        $c1 = Get-ScenePropStr -Obj $it -Names @("Category", "category")
        $s1 = Get-ScenePropStr -Obj $it -Names @("SceneName")
        $m1 = Get-ScenePropStr -Obj $it -Names @("ModelName")
        $o1 = Get-ScenePropStr -Obj $it -Names @("CostumeOrChar", "value")
        if ($c1 -eq $catNorm -and $s1 -eq $scnNorm -and $m1 -eq $modNorm -and $o1 -eq $cosNorm) {
            $matchedIdx = $i
            break
        }
    }

    if ($matchedIdx -ge 0) {
        $old = $list[$matchedIdx]
        $oldCntStr = Get-ScenePropStr -Obj $old -Names @("Count", "count") -DefaultVal "1"
        $oldCnt = 1
        [void][int]::TryParse($oldCntStr, [ref]$oldCnt)
        if ($oldCnt -lt 1) { $oldCnt = 1 }
        $oldDate = Get-ScenePropStr -Obj $old -Names @("LastDate", "lastDate")

        $list.RemoveAt($matchedIdx)
        $entry = [PSCustomObject]@{
            Category      = $catNorm
            SceneName     = $scnNorm
            ModelName     = $modNorm
            CostumeOrChar = $cosNorm
            Count         = ($oldCnt + 1)
            LastDate      = if (-not [string]::IsNullOrWhiteSpace($dtNorm)) { $dtNorm } else { $oldDate }
            UpdatedAt     = $nowStr
        }
        $list.Insert(0, $entry)
    } else {
        $entry = [PSCustomObject]@{
            Category      = $catNorm
            SceneName     = $scnNorm
            ModelName     = $modNorm
            CostumeOrChar = $cosNorm
            Count         = 1
            LastDate      = $dtNorm
            UpdatedAt     = $nowStr
        }
        $list.Insert(0, $entry)
    }

    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    $outArr = [object[]]$list.ToArray()
    $json = ConvertTo-Json -InputObject $outArr -Depth 5
    [System.IO.File]::WriteAllText($path, $json, $utf8Bom)
}

function Get-SceneCandidates {
    param(
        [string]$Category = "",
        [hashtable]$Config = @{},
        [string]$HistoryPath = ""
    )
    $all = @(Read-SceneHistory -Config $Config -HistoryPath $HistoryPath)
    $scenes   = New-Object System.Collections.ArrayList
    $costumes = New-Object System.Collections.ArrayList
    $models   = New-Object System.Collections.ArrayList

    foreach ($it in $all) {
        if ($null -eq $it) { continue }
        $c1 = Get-ScenePropStr -Obj $it -Names @("Category", "category")
        if (-not [string]::IsNullOrWhiteSpace($Category) -and -not [string]::IsNullOrWhiteSpace($c1) -and $c1 -ne $Category) {
            continue
        }
        $s1 = Get-ScenePropStr -Obj $it -Names @("SceneName")
        $o1 = Get-ScenePropStr -Obj $it -Names @("CostumeOrChar", "value")
        $m1 = Get-ScenePropStr -Obj $it -Names @("ModelName")

        if (-not [string]::IsNullOrWhiteSpace($s1) -and ($scenes -notcontains $s1))   { [void]$scenes.Add($s1) }
        if (-not [string]::IsNullOrWhiteSpace($o1) -and ($costumes -notcontains $o1)) { [void]$costumes.Add($o1) }
        if (-not [string]::IsNullOrWhiteSpace($m1) -and ($models -notcontains $m1))   { [void]$models.Add($m1) }
    }

    return @{
        Scenes   = [string[]]$scenes.ToArray()
        Costumes = [string[]]$costumes.ToArray()
        Models   = [string[]]$models.ToArray()
    }
}

function Get-SceneHistoryData {
    param(
        [string]$HistoryPath = "",
        [string]$Category = "",
        [hashtable]$Config = @{}
    )
    return Get-SceneCandidates -Category $Category -Config $Config -HistoryPath $HistoryPath
}

function Update-SceneHistoryData {
    param(
        [string]$HistoryPath = "",
        [string]$Category = "Event",
        [string]$SceneName = "",
        [string]$CostumeName = "",
        [string[]]$ModelNames = @(),
        [string]$DateStr = "",
        [hashtable]$Config = @{}
    )
    $validModels = @()
    if ($null -ne $ModelNames) {
        foreach ($mn in @($ModelNames)) {
            if (-not [string]::IsNullOrWhiteSpace([string]$mn)) {
                $validModels += ([string]$mn).Trim()
            }
        }
    }
    if (@($validModels).Count -eq 0) {
        Save-SceneHistoryEntry -Category $Category -SceneName $SceneName -ModelName "" -CostumeOrChar $CostumeName -DateStr $DateStr -Config $Config -HistoryPath $HistoryPath
        return
    }
    foreach ($m in $validModels) {
        Save-SceneHistoryEntry -Category $Category -SceneName $SceneName -ModelName $m -CostumeOrChar $CostumeName -DateStr $DateStr -Config $Config -HistoryPath $HistoryPath
    }
}

function Update-SceneHistoryFromInfo {
    param(
        [string]$RootDir = "",
        [Parameter(Mandatory=$true)]$Info,
        [hashtable]$Config = @{}
    )
    $histPath = if (-not [string]::IsNullOrWhiteSpace($RootDir)) { Join-Path $RootDir "data\scene_history.json" } else { "" }
    if ($null -ne $Config -and $Config.ContainsKey("SceneHistoryPath") -and -not [string]::IsNullOrWhiteSpace([string]$Config["SceneHistoryPath"])) {
        $histPath = [string]$Config["SceneHistoryPath"]
    }
    $cat = Get-ScenePropStr -Obj $Info -Names @("Category") -DefaultVal "Event"
    $scn = Get-ScenePropStr -Obj $Info -Names @("EventName")
    $dt  = Get-ScenePropStr -Obj $Info -Names @("ShootDate", "DateStr")

    $persons = @()
    if ($null -ne $Info.Persons -and @($Info.Persons).Count -gt 0) {
        $persons = @($Info.Persons)
    } elseif ($null -ne $Info.Models -and @($Info.Models).Count -gt 0) {
        foreach ($m in @($Info.Models)) {
            $persons += @{ Name = [string]$m.Name; CostumeOrChar = [string]$m.CharName }
        }
    }

    if (@($persons).Count -eq 0) {
        $defCos = Get-ScenePropStr -Obj $Info -Names @("CostumeOrChar")
        if (-not [string]::IsNullOrWhiteSpace($scn) -or -not [string]::IsNullOrWhiteSpace($defCos)) {
            Save-SceneHistoryEntry -Category $cat -SceneName $scn -CostumeOrChar $defCos -DateStr $dt -Config $Config -HistoryPath $histPath
        }
        return
    }

    foreach ($p in $persons) {
        $pName = Get-ScenePropStr -Obj $p -Names @("Name")
        $pCos  = Get-ScenePropStr -Obj $p -Names @("CostumeOrChar")
        Save-SceneHistoryEntry -Category $cat -SceneName $scn -ModelName $pName -CostumeOrChar $pCos -DateStr $dt -Config $Config -HistoryPath $histPath
    }
}

function Get-ScenePatternCandidateDirs {
    param([string]$FolderPath)
    $out = New-Object System.Collections.Generic.List[string]
    if ([string]::IsNullOrWhiteSpace($FolderPath)) { return @() }

    $norm = $FolderPath.Trim().TrimEnd('\')
    if (Test-Path -LiteralPath $norm -PathType Leaf) {
        $norm = [System.IO.Path]::GetDirectoryName($norm)
    }
    if ([string]::IsNullOrWhiteSpace($norm)) { return @() }

    $dateRegex = '^\d{4}(?:[-_.]\d{2}[-_.]\d{2}|\d{4})(?:$|[_\-\s].*)'
    $chain = New-Object System.Collections.Generic.List[string]
    $curr = $norm
    $dateIdx = -1
    for ($i = 0; $i -lt 10; $i++) {
        if ([string]::IsNullOrWhiteSpace($curr)) { break }
        [void]$chain.Add($curr)
        $leaf = [System.IO.Path]::GetFileName($curr)
        if ($leaf -match $dateRegex) {
            $dateIdx = $chain.Count - 1
            break
        }
        $curr = [System.IO.Path]::GetDirectoryName($curr)
    }

    if ($dateIdx -ge 0) {
        if ($dateIdx -ge 1) {
            [void]$out.Add($chain[$dateIdx - 1])
        }
        [void]$out.Add($chain[$dateIdx])
    } else {
        [void]$out.Add($norm)
        $parent = [System.IO.Path]::GetDirectoryName($norm)
        if (-not [string]::IsNullOrWhiteSpace($parent)) {
            [void]$out.Add($parent)
        }
    }
    return @($out)
}

function Read-SceneFileRaw {
    param(
        [Alias("FolderPath", "SceneFilePath")]
        [string]$DirPath
    )
    if ([string]::IsNullOrWhiteSpace($DirPath) -or -not (Test-Path -LiteralPath $DirPath)) { return $null }
    if (Test-Path -LiteralPath $DirPath -PathType Leaf) {
        $sceneFile = $DirPath
        $DirPath = Split-Path -Parent $DirPath
    } else {
        $sceneFile = Join-Path $DirPath "scene.txt"
        $eventFile = Join-Path $DirPath "event.txt"
        if ((Test-Path -LiteralPath $eventFile) -and (-not (Test-Path -LiteralPath $sceneFile))) {
            try {
                Rename-Item -LiteralPath $eventFile -NewName "scene.txt" -Force -ErrorAction Stop
            } catch {
                Copy-Item -LiteralPath $eventFile -Destination $sceneFile -Force -ErrorAction SilentlyContinue
            }
        }
    }
    if (-not (Test-Path -LiteralPath $sceneFile)) { return $null }
    $raw = try { [System.IO.File]::ReadAllText($sceneFile, [System.Text.Encoding]::UTF8) } catch { "" }
    if ($null -ne $raw) { $raw = $raw.TrimStart([char]0xFEFF) }
    if ([string]::IsNullOrWhiteSpace($raw)) { return $null }

    $res = @{
        Category      = ""
        SceneName     = ""
        CostumeOrChar = ""
        SourceFile    = $sceneFile
    }
    $lines = @($raw -split "`r?`n")
    $hasTag = $false
    $hadLegacyTypoTag = $false

    # 正規タグ + 旧リビジョン文字コード誤記タグ(0x64EE/0x6245/キャラター)の両方を互換読込
    $legacyCatTypo = Get-Tag @(0x3010, 0x64EE, 0x5F71, 0x533A, 0x5206, 0x3011)
    $legacyScnTypo = Get-Tag @(0x3010, 0x50AC, 0x4E8B, 0x30FB, 0x5834, 0x6245, 0x540D, 0x3011)
    $legacyPlcTypo = Get-Tag @(0x3010, 0x5834, 0x6245, 0x3011)
    $legacyCosTypo = Get-Tag @(0x3010, 0x8863, 0x88C5, 0x30FB, 0x30AD, 0x30E3, 0x30E9, 0x30BF, 0x30FC, 0x3011)

    $catTags = @("【撮影区分】", "【区分】", $legacyCatTypo)
    $evTags  = @(
        "【催事・場所名】",
        "【イベント名】",
        "【イベント・場所】",
        "【催事名】",
        "【スタジオ名】",
        "【併せ名】",
        "【場所名】",
        "【場所】",
        $legacyScnTypo,
        $legacyPlcTypo
    )
    $cosTags = @(
        "【衣装・キャラクター】",
        "【衣装・キャラ】",
        "【衣装】",
        "【キャラクター名】",
        "【キャラ名】",
        $legacyCosTypo
    )
    $bOpen  = "【"
    $bClose = "】"

    foreach ($ln in $lines) {
        if ($null -eq $ln) { continue }
        $trimLn = $ln.Trim().TrimStart([char]0xFEFF)
        if ([string]::IsNullOrWhiteSpace($trimLn)) { continue }

        if ($trimLn.StartsWith($legacyCatTypo) -or $trimLn.StartsWith($legacyScnTypo) -or $trimLn.StartsWith($legacyPlcTypo) -or $trimLn.StartsWith($legacyCosTypo)) {
            $hadLegacyTypoTag = $true
        }

        $matchedCat = $false
        foreach ($ct in $catTags) {
            if ($trimLn.StartsWith($ct)) {
                $res.Category = $trimLn.Substring($ct.Length).Trim()
                $hasTag = $true
                $matchedCat = $true
                break
            }
        }
        if ($matchedCat) { continue }

        $matchedEv = $false
        foreach ($et in $evTags) {
            if ($trimLn.StartsWith($et)) {
                $colonIdx = $trimLn.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $val = $trimLn.Substring($colonIdx + 1).Trim()
                    # 旧バグで【撮影区分】行が誤って催事・場所名へ保存されていた場合は除外
                    if ($val.StartsWith("【撮影区分】") -or $val.StartsWith($legacyCatTypo)) {
                        $val = ""
                    }
                    $res.SceneName = $val
                    $hasTag = $true
                }
                $matchedEv = $true
                break
            }
        }
        if ($matchedEv) { continue }

        foreach ($cst in $cosTags) {
            if ($trimLn.StartsWith($cst)) {
                $colonIdx = $trimLn.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $res.CostumeOrChar = $trimLn.Substring($colonIdx + 1).Trim()
                    $hasTag = $true
                }
                break
            }
        }
    }

    # タグなし1行形式（イベント名のみベタ書き）のフォールバック（【...】タグ行は絶対にイベント名として誤採用しない）
    if (-not $hasTag -and $lines.Count -gt 0) {
        foreach ($ln in $lines) {
            if ($null -eq $ln) { continue }
            $cand = $ln.Trim().TrimStart([char]0xFEFF)
            if (-not [string]::IsNullOrWhiteSpace($cand) -and -not $cand.StartsWith($bOpen)) {
                $res.SceneName = $cand
                break
            }
        }
    }

    # 旧文字コード誤記タグが含まれていた場合は元の更新日時を維持したまま正規タグへ自動修復
    if ($hadLegacyTypoTag -and (-not [string]::IsNullOrWhiteSpace($res.SceneName) -or -not [string]::IsNullOrWhiteSpace($res.Category))) {
        try {
            $origWriteTime = (Get-Item -LiteralPath $sceneFile -ErrorAction Stop).LastWriteTime
            $fixCat = if ([string]::IsNullOrWhiteSpace($res.Category)) { "イベント" } else { $res.Category }
            Save-SceneFile -TargetDir $DirPath -Category $fixCat -SceneName $res.SceneName -CostumeOrChar $res.CostumeOrChar
            (Get-Item -LiteralPath $sceneFile -ErrorAction SilentlyContinue).LastWriteTime = $origWriteTime
        } catch {}
    }

    return $res
}

function Find-SceneInfo {
    param([string[]]$SearchDirs)
    $res = @{
        Category      = ""
        SceneName     = ""
        CostumeOrChar = ""
        SourceFile    = ""
    }

    $patternBCands = New-Object System.Collections.Generic.List[string]
    $patternACands = New-Object System.Collections.Generic.List[string]
    foreach ($baseDir in @($SearchDirs)) {
        if ([string]::IsNullOrWhiteSpace($baseDir)) { continue }
        $cands = @(Get-ScenePatternCandidateDirs -FolderPath $baseDir)
        if (@($cands).Count -ge 2) {
            if (-not $patternBCands.Contains($cands[0])) { [void]$patternBCands.Add($cands[0]) }
            if (-not $patternACands.Contains($cands[1])) { [void]$patternACands.Add($cands[1]) }
        } elseif (@($cands).Count -eq 1) {
            if (-not $patternACands.Contains($cands[0])) { [void]$patternACands.Add($cands[0]) }
        }
    }

    foreach ($candDir in @($patternBCands) + @($patternACands)) {
        $parsed = Read-SceneFileRaw -DirPath $candDir
        if ($null -ne $parsed -and (-not [string]::IsNullOrWhiteSpace($parsed.SceneName) -or -not [string]::IsNullOrWhiteSpace($parsed.CostumeOrChar) -or -not [string]::IsNullOrWhiteSpace($parsed.Category))) {
            return $parsed
        }
    }
    return $res
}

function Resolve-SceneInfoFromHierarchy {
    param(
        [string]$StartDir = "",
        [hashtable]$PairedObj = $null
    )
    $dirs = @()
    if (-not [string]::IsNullOrWhiteSpace($StartDir)) { $dirs += $StartDir }
    if ($null -ne $PairedObj) {
        foreach ($d in @($PairedObj.Target, $PairedObj.ImportFolder, $PairedObj.DevFolder)) {
            if (-not [string]::IsNullOrWhiteSpace($d) -and ($dirs -notcontains $d)) {
                $dirs += $d
            }
        }
    }
    return Find-SceneInfo -SearchDirs $dirs
}

function Save-SceneFile {
    param(
        [Alias("FolderPath", "DirPath")]
        [string]$TargetDir,
        [string]$Category = "イベント",
        [string]$SceneName = "",
        [string]$CostumeOrChar = ""
    )
    if ([string]::IsNullOrWhiteSpace($TargetDir) -or -not (Test-Path -LiteralPath $TargetDir)) { return }
    if ([string]::IsNullOrWhiteSpace($SceneName) -and [string]::IsNullOrWhiteSpace($CostumeOrChar)) { return }

    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    $sceneFile = Join-Path $TargetDir "scene.txt"
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("【撮影区分】$Category")
    [void]$sb.AppendLine("【催事・場所名】$SceneName")
    if (-not [string]::IsNullOrWhiteSpace($CostumeOrChar)) {
        [void]$sb.AppendLine("【衣装・キャラクター】$CostumeOrChar")
    }
    [System.IO.File]::WriteAllText($sceneFile, $sb.ToString(), $utf8Bom)
}

function Extract-CostumeFromLegacyComment {
    param([string]$CommentText)
    if ([string]::IsNullOrWhiteSpace($CommentText)) { return "" }
    return ""
}

function Find-SameModelFoldersOnDate {
    param(
        [string]$CurrentFolder,
        [string]$DateStr = "",
        [string]$ModelName = "",
        [string[]]$ModelNames = @(),
        [string[]]$AdditionalRoots = @()
    )
    $matchesArr = New-Object System.Collections.ArrayList
    $targetModels = @()
    if (-not [string]::IsNullOrWhiteSpace($ModelName)) {
        $targetModels += $ModelName.Trim()
    }
    if ($null -ne $ModelNames) {
        foreach ($mn in @($ModelNames)) {
            $mnt = if ($null -eq $mn) { "" } else { ([string]$mn).Trim() }
            if (-not [string]::IsNullOrWhiteSpace($mnt) -and ($targetModels -notcontains $mnt)) {
                $targetModels += $mnt
            }
        }
    }
    if (@($targetModels).Count -eq 0 -or [string]::IsNullOrWhiteSpace($CurrentFolder)) {
        return @()
    }

    $dateRoots = @()
    $candidateBases = @($CurrentFolder)
    if ($null -ne $AdditionalRoots) {
        foreach ($ar in @($AdditionalRoots)) {
            if (-not [string]::IsNullOrWhiteSpace([string]$ar)) {
                $candidateBases += [string]$ar
            }
        }
    }

    foreach ($base in $candidateBases) {
        if ([string]::IsNullOrWhiteSpace($base) -or -not (Test-Path -LiteralPath $base)) { continue }
        $curr = $base
        $foundDateRoot = ""
        for ($i = 0; $i -lt 5; $i++) {
            if ([string]::IsNullOrWhiteSpace($curr)) { break }
            $leaf = [System.IO.Path]::GetFileName($curr)
            if ((-not [string]::IsNullOrWhiteSpace($DateStr) -and $leaf -eq $DateStr) -or ($leaf -match '^\d{4}[_-]\d{2}[_-]\d{2}')) {
                $foundDateRoot = $curr
                break
            }
            $curr = [System.IO.Path]::GetDirectoryName($curr)
        }
        if (-not [string]::IsNullOrWhiteSpace($foundDateRoot) -and (Test-Path -LiteralPath $foundDateRoot) -and ($dateRoots -notcontains $foundDateRoot)) {
            $dateRoots += $foundDateRoot
        }
    }

    if (@($dateRoots).Count -eq 0) {
        return @()
    }

    $nameTags = @("【名前】", "【モデル名】")
    $cosTags2 = @("【衣装・キャラ】", "【衣装・キャラクター】", "【衣装】", "【キャラクター名】", "【キャラ名】", (Get-Tag @(0x3010, 0x30AD, 0x30E3, 0x30E9, 0x30BF, 0x30FC, 0x540D, 0x3011)))
    $evTags2  = @("【イベント名】", "【催事・場所名】", "【イベント・場所】", "【催事名】", "【スタジオ名】", "【併せ名】", "【場所】", (Get-Tag @(0x3010, 0x5834, 0x6245, 0x3011)), (Get-Tag @(0x3010, 0x50AC, 0x4E8B, 0x30FB, 0x5834, 0x6245, 0x540D, 0x3011)))
    $bClose   = "】"

    $normCurrent = ($CurrentFolder -replace '\\+$', '')
    $seenFolders = @{}
    foreach ($dateRoot in $dateRoots) {
        $paths = try { @([System.IO.Directory]::GetFiles($dateRoot, "写真情報.txt", [System.IO.SearchOption]::AllDirectories)) } catch { @() }
        foreach ($p in $paths) {
            if ([string]::IsNullOrWhiteSpace($p)) { continue }
            $fi = Get-Item -LiteralPath $p -ErrorAction SilentlyContinue
            if ($null -eq $fi) { continue }
            $dir = ($fi.DirectoryName -replace '\\+$', '')
            if ($seenFolders.ContainsKey($dir)) { continue }

            $raw = try { [System.IO.File]::ReadAllText($fi.FullName, [System.Text.Encoding]::UTF8) } catch { "" }
            if ($null -ne $raw) { $raw = $raw.TrimStart([char]0xFEFF) }
            if ([string]::IsNullOrWhiteSpace($raw)) { continue }

            $personBlocks = @()
            $curName = ""
            $curCostume = ""
            $scene = ""
            foreach ($ln in ($raw -split "`r?`n")) {
                $trimLn = $ln.Trim().TrimStart([char]0xFEFF)
                if ($trimLn -match '^-{5,}$') {
                    if (-not [string]::IsNullOrWhiteSpace($curName)) {
                        $personBlocks += @{ Name = $curName; Costume = $curCostume }
                    }
                    $curName = ""
                    $curCostume = ""
                    continue
                }
                $hitNm = $false
                foreach ($nt in $nameTags) {
                    if ($trimLn.StartsWith($nt)) {
                        if (-not [string]::IsNullOrWhiteSpace($curName)) {
                            $personBlocks += @{ Name = $curName; Costume = $curCostume }
                            $curCostume = ""
                        }
                        $colonIdx = $trimLn.IndexOf($bClose)
                        if ($colonIdx -ge 0) { $curName = $trimLn.Substring($colonIdx + 1).Trim() }
                        $hitNm = $true
                        break
                    }
                }
                if ($hitNm) { continue }

                $hitCs = $false
                foreach ($ct in $cosTags2) {
                    if ($trimLn.StartsWith($ct)) {
                        $colonIdx = $trimLn.IndexOf($bClose)
                        if ($colonIdx -ge 0) { $curCostume = $trimLn.Substring($colonIdx + 1).Trim() }
                        $hitCs = $true
                        break
                    }
                }
                if ($hitCs) { continue }

                foreach ($et in $evTags2) {
                    if ($trimLn.StartsWith($et)) {
                        $colonIdx = $trimLn.IndexOf($bClose)
                        if ($colonIdx -ge 0) { $scene = $trimLn.Substring($colonIdx + 1).Trim() }
                        break
                    }
                }
            }
            if (-not [string]::IsNullOrWhiteSpace($curName)) {
                $personBlocks += @{ Name = $curName; Costume = $curCostume }
            }

            $hitModel = ""
            $hitCostume = ""
            foreach ($pb in $personBlocks) {
                $pbName = [string]$pb["Name"]
                foreach ($vm in $targetModels) {
                    if ($pbName -ieq $vm) {
                        $hitModel = $pbName
                        $hitCostume = [string]$pb["Costume"]
                        break
                    }
                }
                if (-not [string]::IsNullOrWhiteSpace($hitModel)) { break }
            }

            if (-not [string]::IsNullOrWhiteSpace($hitModel)) {
                $seenFolders[$dir] = $true
                $rel = ($dir.Substring($dateRoot.Length) -replace '^\\+', '')
                if ([string]::IsNullOrWhiteSpace($rel)) { $rel = [System.IO.Path]::GetFileName($dir) }
                [void]$matchesArr.Add(@{
                    FolderPath    = $dir
                    RelativeLabel = $rel
                    ModelName     = $hitModel
                    SceneName     = $scene
                    CostumeOrChar = $hitCostume
                    IsCurrent     = ($dir -ieq $normCurrent)
                })
            }
        }
    }
    return ([object[]]$matchesArr.ToArray())
}
