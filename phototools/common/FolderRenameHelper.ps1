#requires -Version 5.1
# ==============================================================================
# FolderRenameHelper.ps1 - 子・孫フォルダの名前/キャラ名変更＆3ルート・台帳連動 (UTF-8 BOM / CRLF)
# ※日付フォルダ自体は絶対に変更対象外（構造的に除外）
# ==============================================================================
Set-StrictMode -Version Latest

function ConvertTo-NormalizedRelSubPath {
    param([string]$RelSubPath = "")
    if ([string]::IsNullOrWhiteSpace($RelSubPath)) { return "" }
    $norm = $RelSubPath.Trim().Replace('/', '\').Trim('\')
    while ($norm.Contains('\\')) {
        $norm = $norm.Replace('\\', '\')
    }
    return $norm
}

function Test-IsRenameableSubFolder {
    param([object]$PairedObj)
    if ($null -eq $PairedObj) { return $false }

    $isDateRoot = $false
    if ($PairedObj -is [System.Collections.IDictionary]) {
        if ($PairedObj.Contains("IsDateRootMode") -and [bool]$PairedObj["IsDateRootMode"]) { $isDateRoot = $true }
        $relPath = if ($PairedObj.Contains("RelativePath")) { [string]$PairedObj["RelativePath"] } else { "" }
        $dateName = if ($PairedObj.Contains("DateFolderName")) { [string]$PairedObj["DateFolderName"] } else { "" }
        $subRel = if ($PairedObj.Contains("SubFolderRelative")) { [string]$PairedObj["SubFolderRelative"] } else { "" }
    } else {
        if ($null -ne $PairedObj.PSObject.Properties["IsDateRootMode"] -and [bool]$PairedObj.IsDateRootMode) { $isDateRoot = $true }
        $relPath = if ($null -ne $PairedObj.PSObject.Properties["RelativePath"]) { [string]$PairedObj.RelativePath } else { "" }
        $dateName = if ($null -ne $PairedObj.PSObject.Properties["DateFolderName"]) { [string]$PairedObj.DateFolderName } else { "" }
        $subRel = if ($null -ne $PairedObj.PSObject.Properties["SubFolderRelative"]) { [string]$PairedObj.SubFolderRelative } else { "" }
    }

    if ($isDateRoot) { return $false }

    $normSub = ConvertTo-NormalizedRelSubPath -RelSubPath $subRel
    if (-not [string]::IsNullOrWhiteSpace($normSub)) {
        return $true
    }

    $normRel = ConvertTo-NormalizedRelSubPath -RelSubPath $relPath
    if ([string]::IsNullOrWhiteSpace($normRel)) { return $false }
    $segs = @($normRel.Split('\') | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    if ($segs.Count -lt 2) { return $false }
    if (-not [string]::IsNullOrWhiteSpace($dateName) -and ($normRel -ieq $dateName.Trim('\'))) { return $false }
    return $true
}

function Get-SubFolderRelAndDateFromPaired {
    param([object]$PairedObj)
    $res = @{
        IsRenameable   = $false
        DateFolderName = ""
        RelSubPath     = ""
        ImportDateDir  = ""
        RawDateDir     = ""
        DevDateDir     = ""
    }
    if (-not (Test-IsRenameableSubFolder -PairedObj $PairedObj)) { return $res }

    $relPath = ""
    $dateName = ""
    $subRel = ""
    $impFolder = ""
    $devFolder = ""
    $rawFolder = ""

    if ($PairedObj -is [System.Collections.IDictionary]) {
        if ($PairedObj.Contains("RelativePath"))      { $relPath   = [string]$PairedObj["RelativePath"] }
        if ($PairedObj.Contains("DateFolderName"))    { $dateName  = [string]$PairedObj["DateFolderName"] }
        if ($PairedObj.Contains("SubFolderRelative")) { $subRel    = [string]$PairedObj["SubFolderRelative"] }
        if ($PairedObj.Contains("ImportFolder"))      { $impFolder = [string]$PairedObj["ImportFolder"] }
        if ($PairedObj.Contains("DevFolder"))         { $devFolder = [string]$PairedObj["DevFolder"] }
        if ($PairedObj.Contains("RawFolder"))         { $rawFolder = [string]$PairedObj["RawFolder"] }
    } else {
        if ($null -ne $PairedObj.PSObject.Properties["RelativePath"])      { $relPath   = [string]$PairedObj.RelativePath }
        if ($null -ne $PairedObj.PSObject.Properties["DateFolderName"])    { $dateName  = [string]$PairedObj.DateFolderName }
        if ($null -ne $PairedObj.PSObject.Properties["SubFolderRelative"]) { $subRel    = [string]$PairedObj.SubFolderRelative }
        if ($null -ne $PairedObj.PSObject.Properties["ImportFolder"])      { $impFolder = [string]$PairedObj.ImportFolder }
        if ($null -ne $PairedObj.PSObject.Properties["DevFolder"])         { $devFolder = [string]$PairedObj.DevFolder }
        if ($null -ne $PairedObj.PSObject.Properties["RawFolder"])         { $rawFolder = [string]$PairedObj.RawFolder }
    }

    $normRel = ConvertTo-NormalizedRelSubPath -RelSubPath $relPath
    $normSub = ConvertTo-NormalizedRelSubPath -RelSubPath $subRel
    if ([string]::IsNullOrWhiteSpace($normSub) -and -not [string]::IsNullOrWhiteSpace($normRel)) {
        $parts = @($normRel.Split('\'))
        if ($parts.Count -ge 2) {
            if ([string]::IsNullOrWhiteSpace($dateName)) { $dateName = $parts[0] }
            $subParts = New-Object System.Collections.Generic.List[string]
            for ($i = 1; $i -lt $parts.Count; $i++) { [void]$subParts.Add($parts[$i]) }
            $normSub = ($subParts.ToArray() -join '\')
        }
    }
    if ([string]::IsNullOrWhiteSpace($dateName) -and -not [string]::IsNullOrWhiteSpace($normRel)) {
        $dateName = ($normRel.Split('\'))[0]
    }
    if ([string]::IsNullOrWhiteSpace($normSub) -or [string]::IsNullOrWhiteSpace($dateName)) {
        return $res
    }

    $depth = @($normSub.Split('\')).Count
    $resolveDateRoot = {
        param([string]$FullPath, [int]$PopCount)
        if ([string]::IsNullOrWhiteSpace($FullPath)) { return "" }
        $curr = $FullPath.Trim().TrimEnd('\')
        for ($k = 0; $k -lt $PopCount; $k++) {
            $p = [System.IO.Path]::GetDirectoryName($curr)
            if ([string]::IsNullOrWhiteSpace($p)) { break }
            $curr = $p
        }
        return $curr
    }

    $res.IsRenameable   = $true
    $res.DateFolderName = $dateName
    $res.RelSubPath     = $normSub
    $res.ImportDateDir  = & $resolveDateRoot $impFolder $depth
    $res.RawDateDir     = & $resolveDateRoot $rawFolder $depth
    $res.DevDateDir     = & $resolveDateRoot $devFolder $depth
    return $res
}

function ConvertTo-SafeFolderNameSegment {
    param(
        [string]$RawText = "",
        [int]$MaxLength = 80
    )
    if ([string]::IsNullOrWhiteSpace($RawText)) { return "" }
    $invalidChars = [System.IO.Path]::GetInvalidFileNameChars()
    $sb = New-Object System.Text.StringBuilder($RawText.Length)
    foreach ($ch in $RawText.ToCharArray()) {
        if ($ch -in @('\', '/', ':', '*', '?', '"', '<', '>', '|') -or ([Array]::IndexOf($invalidChars, $ch) -ge 0) -or [char]::IsControl($ch)) {
            [void]$sb.Append('_')
        } else {
            [void]$sb.Append($ch)
        }
    }
    $cleaned = $sb.ToString()
    $cleaned = [regex]::Replace($cleaned, '\s{2,}', ' ')
    $cleaned = [regex]::Replace($cleaned, '_{2,}', '_')
    $cleaned = $cleaned.Trim(' ', '_', '.')
    if ([string]::IsNullOrWhiteSpace($cleaned) -or $cleaned -eq "." -or $cleaned -eq "..") { return "" }
    if ($MaxLength -gt 0 -and $cleaned.Length -gt $MaxLength) {
        $cleaned = $cleaned.Substring(0, $MaxLength).Trim(' ', '_', '.')
    }
    if ([string]::IsNullOrWhiteSpace($cleaned)) { return "" }
    $reserved = @("CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9")
    if ($reserved -contains $cleaned.ToUpperInvariant()) {
        $cleaned = $cleaned + "_folder"
    }
    return $cleaned
}

function Test-ValidLeafFolderName {
    param([string]$LeafName = "")
    if ([string]::IsNullOrWhiteSpace($LeafName)) {
        return @{ IsValid = $false; Error = "フォルダ名が空です。" }
    }
    $trimmed = $LeafName.Trim()
    if ($trimmed.Contains('\') -or $trimmed.Contains('/')) {
        return @{ IsValid = $false; Error = "パス区切り文字 (\ や /) は使用できません。" }
    }
    if ($trimmed.IndexOfAny([System.IO.Path]::GetInvalidFileNameChars()) -ge 0) {
        return @{ IsValid = $false; Error = "Windows で使用できない文字が含まれています。" }
    }
    if ($trimmed -eq "." -or $trimmed -eq ".." -or $trimmed.EndsWith(".")) {
        return @{ IsValid = $false; Error = "末尾にドットや特殊名は使用できません。" }
    }
    $reserved = @("CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9")
    if ($reserved -contains $trimmed.ToUpperInvariant()) {
        return @{ IsValid = $false; Error = "Windows 予約名は使用できません。" }
    }
    if ($trimmed.Length -gt 100) {
        return @{ IsValid = $false; Error = "フォルダ名が長すぎます（100文字以内）。" }
    }
    return @{ IsValid = $true; Error = "" }
}

function Get-PersonFieldText {
    param([object]$PersonObj, [string]$Key)
    if ($null -eq $PersonObj) { return "" }
    if ($PersonObj -is [System.Collections.IDictionary]) {
        if ($PersonObj.Contains($Key) -and $null -ne $PersonObj[$Key]) { return ([string]$PersonObj[$Key]).Trim() }
        return ""
    }
    $prop = $PersonObj.PSObject.Properties[$Key]
    if ($null -ne $prop -and $null -ne $prop.Value) { return ([string]$prop.Value).Trim() }
    return ""
}

function Get-SinglePersonFolderToken {
    param(
        [object]$Person,
        [string]$Pattern = "NameAndCharacter"
    )
    if ($null -eq $Person) { return "" }
    $n = ConvertTo-SafeFolderNameSegment -RawText (Get-PersonFieldText $Person "Name")
    $c = ConvertTo-SafeFolderNameSegment -RawText (Get-PersonFieldText $Person "CostumeOrChar")
    if ([string]::IsNullOrEmpty($n) -and [string]::IsNullOrEmpty($c)) { return "" }

    switch ($Pattern) {
        "NameOnly" {
            if (-not [string]::IsNullOrEmpty($n)) { return $n }
            return $c
        }
        "CharacterOnly" {
            if (-not [string]::IsNullOrEmpty($c)) { return $c }
            return $n
        }
        "CharacterAndName" {
            if (-not [string]::IsNullOrEmpty($c) -and -not [string]::IsNullOrEmpty($n)) {
                if ($c -ieq $n) { return $c }
                return (ConvertTo-SafeFolderNameSegment -RawText ($c + "_" + $n))
            }
            if (-not [string]::IsNullOrEmpty($c)) { return $c }
            return $n
        }
        default {
            if (-not [string]::IsNullOrEmpty($n) -and -not [string]::IsNullOrEmpty($c)) {
                if ($n -ieq $c) { return $n }
                return (ConvertTo-SafeFolderNameSegment -RawText ($n + "_" + $c))
            }
            if (-not [string]::IsNullOrEmpty($n)) { return $n }
            return $c
        }
    }
}

function Get-LeadingNumberPrefixFromLeaf {
    param([string]$LeafName = "")
    if ([string]::IsNullOrWhiteSpace($LeafName)) { return "" }
    if ($LeafName.Trim() -match '^(\d{1,3})(?:[_\-\s]+|$)') {
        return [string]$Matches[1]
    }
    return ""
}

function Get-CandidateFolderNameFromPersons {
    param(
        [object[]]$Persons = @(),
        [string]$CurrentLeafName = "",
        [string]$Pattern = "NameAndCharacter",
        [string]$MultiPersonMode = "FirstPerson",
        [int]$SpecificPersonIndex = 0,
        [bool]$KeepNumberPrefix = $false
    )
    $allPersons = @($Persons | Where-Object { $null -ne $_ })
    if ($allPersons.Count -eq 0) { return "" }

    $validPersons = New-Object System.Collections.ArrayList
    foreach ($p in $allPersons) {
        $pn = Get-PersonFieldText $p "Name"
        $pc = Get-PersonFieldText $p "CostumeOrChar"
        if (-not [string]::IsNullOrWhiteSpace($pn) -or -not [string]::IsNullOrWhiteSpace($pc)) {
            [void]$validPersons.Add($p)
        }
    }
    if ($validPersons.Count -eq 0) { return "" }

    $coreName = ""
    switch ($MultiPersonMode) {
        "AllJoined" {
            $tokens = New-Object System.Collections.Generic.List[string]
            $seen = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
            foreach ($p in $validPersons) {
                $tok = Get-SinglePersonFolderToken -Person $p -Pattern $Pattern
                if (-not [string]::IsNullOrEmpty($tok) -and $seen.Add($tok)) {
                    [void]$tokens.Add($tok)
                }
            }
            $coreName = ConvertTo-SafeFolderNameSegment -RawText ($tokens.ToArray() -join "_")
        }
        "SpecificIndex" {
            $idx = $SpecificPersonIndex
            if ($idx -lt 0 -or $idx -ge $allPersons.Count) { $idx = 0 }
            $coreName = Get-SinglePersonFolderToken -Person $allPersons[$idx] -Pattern $Pattern
            if ([string]::IsNullOrEmpty($coreName)) {
                $coreName = Get-SinglePersonFolderToken -Person $validPersons[0] -Pattern $Pattern
            }
        }
        default {
            $coreName = Get-SinglePersonFolderToken -Person $validPersons[0] -Pattern $Pattern
        }
    }

    if ([string]::IsNullOrEmpty($coreName)) { return "" }

    if ($KeepNumberPrefix) {
        $numPfx = Get-LeadingNumberPrefixFromLeaf -LeafName $CurrentLeafName
        if (-not [string]::IsNullOrEmpty($numPfx)) {
            $checkPfx = $numPfx + "_"
            if (-not $coreName.StartsWith($checkPfx, [System.StringComparison]::OrdinalIgnoreCase) -and ($coreName -ine $numPfx)) {
                $coreName = ConvertTo-SafeFolderNameSegment -RawText ($numPfx + "_" + $coreName)
            }
        }
    }
    return $coreName
}

function Format-PersonsSummaryForRename {
    param([object[]]$Persons = @())
    $parts = New-Object System.Collections.Generic.List[string]
    foreach ($p in @($Persons)) {
        if ($null -eq $p) { continue }
        $n = Get-PersonFieldText $p "Name"
        $c = Get-PersonFieldText $p "CostumeOrChar"
        if ([string]::IsNullOrEmpty($n) -and [string]::IsNullOrEmpty($c)) { continue }
        if (-not [string]::IsNullOrEmpty($n) -and -not [string]::IsNullOrEmpty($c)) {
            [void]$parts.Add("$n / $c")
        } elseif (-not [string]::IsNullOrEmpty($n)) {
            [void]$parts.Add($n)
        } else {
            [void]$parts.Add($c)
        }
    }
    if ($parts.Count -eq 0) { return "(被写体情報なし)" }
    if ($parts.Count -eq 1) { return $parts[0] }
    $more = $parts.Count - 1
    return ("{0} (+他{1}名)" -f $parts[0], $more)
}

function Get-FolderRenamePreferences {
    param([hashtable]$Config = @{})
    $prefs = @{
        Pattern          = "NameAndCharacter"
        MultiPersonMode  = "FirstPerson"
        KeepNumberPrefix = $false
        RenameOnSave     = $false
    }
    if ($null -eq $Config) { return $prefs }

    $getP = {
        param([string]$Key, $DefVal)
        if ($Config.ContainsKey("FolderRename") -and $Config["FolderRename"] -is [System.Collections.IDictionary] -and $Config["FolderRename"].Contains($Key)) {
            return $Config["FolderRename"][$Key]
        }
        if ($Config.ContainsKey($Key)) { return $Config[$Key] }
        return $DefVal
    }

    $pat = [string](& $getP "RenamePattern" "NameAndCharacter")
    if ($pat -in @("NameOnly", "CharacterOnly", "NameAndCharacter", "CharacterAndName")) {
        $prefs.Pattern = $pat
    }
    $mp = [string](& $getP "RenameMultiPersonMode" "FirstPerson")
    if ($mp -in @("FirstPerson", "AllJoined")) {
        $prefs.MultiPersonMode = $mp
    }
    $kn = & $getP "RenameKeepNumberPrefix" $false
    $prefs.KeepNumberPrefix = ([string]$kn -match '^(?i:true|1|yes|on)$')
    $rs = & $getP "RenameOnEditorSave" $false
    $prefs.RenameOnSave = ([string]$rs -match '^(?i:true|1|yes|on)$')
    return $prefs
}

function Save-FolderRenamePreferences {
    param(
        [hashtable]$Config = @{},
        [hashtable]$Prefs = @{}
    )
    if ($null -eq $Config -or $null -eq $Prefs) { return }
    if (-not $Config.ContainsKey("FolderRename") -or -not ($Config["FolderRename"] -is [System.Collections.IDictionary])) {
        $Config["FolderRename"] = @{}
    }
    $pat = if ($Prefs.ContainsKey("Pattern")) { [string]$Prefs["Pattern"] } else { "NameAndCharacter" }
    $mp  = if ($Prefs.ContainsKey("MultiPersonMode")) { [string]$Prefs["MultiPersonMode"] } else { "FirstPerson" }
    $kn  = if ($Prefs.ContainsKey("KeepNumberPrefix")) { [bool]$Prefs["KeepNumberPrefix"] } else { $false }
    $rs  = if ($Prefs.ContainsKey("RenameOnSave")) { [bool]$Prefs["RenameOnSave"] } else { $false }

    $Config["FolderRename"]["RenamePattern"]          = $pat
    $Config["FolderRename"]["RenameMultiPersonMode"]  = $mp
    $Config["FolderRename"]["RenameKeepNumberPrefix"] = $kn
    $Config["FolderRename"]["RenameOnEditorSave"]     = $rs
    $Config["RenamePattern"]          = $pat
    $Config["RenameMultiPersonMode"]  = $mp
    $Config["RenameKeepNumberPrefix"] = $kn
    $Config["RenameOnEditorSave"]     = $rs

    $iniPath = if ($Config.ContainsKey("IniPath")) { [string]$Config["IniPath"] } else { "" }
    if ([string]::IsNullOrWhiteSpace($iniPath) -or -not (Test-Path -LiteralPath $iniPath)) { return }

    try {
        $rawLines = [System.IO.File]::ReadAllLines($iniPath, [System.Text.Encoding]::UTF8)
        $outLines = New-Object System.Collections.Generic.List[string]
        $inTargetSection = $false
        $sectionFound = $false
        $targetKeys = @{
            "RenamePattern"          = $pat
            "RenameMultiPersonMode"  = $mp
            "RenameKeepNumberPrefix" = $(if ($kn) { "True" } else { "False" })
            "RenameOnEditorSave"     = $(if ($rs) { "True" } else { "False" })
        }

        foreach ($line in $rawLines) {
            $trimmed = $line.Trim()
            if ($trimmed -match '^\[(.+)\]$') {
                $secName = $Matches[1].Trim()
                if ($secName -ieq "FolderRename") {
                    $inTargetSection = $true
                    $sectionFound = $true
                    [void]$outLines.Add("[FolderRename]")
                    foreach ($tk in @("RenamePattern", "RenameMultiPersonMode", "RenameKeepNumberPrefix", "RenameOnEditorSave")) {
                        [void]$outLines.Add("$tk=$($targetKeys[$tk])")
                    }
                    continue
                } else {
                    $inTargetSection = $false
                }
            }
            if ($inTargetSection) { continue }
            [void]$outLines.Add($line)
        }

        if (-not $sectionFound) {
            if ($outLines.Count -gt 0 -and -not [string]::IsNullOrWhiteSpace($outLines[$outLines.Count - 1])) {
                [void]$outLines.Add("")
            }
            [void]$outLines.Add("[FolderRename]")
            foreach ($tk in @("RenamePattern", "RenameMultiPersonMode", "RenameKeepNumberPrefix", "RenameOnEditorSave")) {
                [void]$outLines.Add("$tk=$($targetKeys[$tk])")
            }
        }

        $utf8Bom = New-Object System.Text.UTF8Encoding($true)
        [System.IO.File]::WriteAllText($iniPath, (($outLines.ToArray() -join "`r`n") + "`r`n"), $utf8Bom)
    } catch {
        # 設定ファイル書込失敗は致命的でないため握り潰す
    }
}

function Get-SubFolderRelPathsRecursive {
    param(
        [string]$BaseDateDir,
        [string]$RelParent,
        [System.Collections.Generic.HashSet[string]]$RelSet,
        [System.Collections.Generic.List[string]]$OrderedList
    )
    $curDir = if ([string]::IsNullOrEmpty($RelParent)) { $BaseDateDir } else { Join-Path $BaseDateDir $RelParent }
    if ([string]::IsNullOrWhiteSpace($curDir) -or -not (Test-Path -LiteralPath $curDir -PathType Container)) { return }
    try {
        foreach ($d in [System.IO.Directory]::GetDirectories($curDir)) {
            $leaf = [System.IO.Path]::GetFileName($d)
            if ([string]::IsNullOrWhiteSpace($leaf) -or $leaf.StartsWith(".")) { continue }
            $nextRel = if ([string]::IsNullOrEmpty($RelParent)) { $leaf } else { Join-Path $RelParent $leaf }
            if ($RelSet.Add($nextRel)) {
                [void]$OrderedList.Add($nextRel)
            }
            Get-SubFolderRelPathsRecursive -BaseDateDir $BaseDateDir -RelParent $nextRel -RelSet $RelSet -OrderedList $OrderedList
        }
    } catch {}
}

function Read-PhotoInfoPersonsAcrossRoots {
    param(
        [string]$RelSubPath,
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = "",
        [hashtable]$Config = @{}
    )
    $cands = New-Object System.Collections.Generic.List[string]
    if (-not [string]::IsNullOrWhiteSpace($DevDateDir))    { [void]$cands.Add((Join-Path $DevDateDir $RelSubPath)) }
    if (-not [string]::IsNullOrWhiteSpace($ImportDateDir)) { [void]$cands.Add((Join-Path $ImportDateDir $RelSubPath)) }
    if (-not [string]::IsNullOrWhiteSpace($RawDateDir))    { [void]$cands.Add((Join-Path $RawDateDir $RelSubPath)) }

    foreach ($dirPath in $cands) {
        if (-not (Test-Path -LiteralPath $dirPath -PathType Container)) { continue }
        $txtPath = Join-Path $dirPath "写真情報.txt"
        if (-not (Test-Path -LiteralPath $txtPath -PathType Leaf)) { continue }
        if (Get-Command Read-PhotoInfoTxt -ErrorAction SilentlyContinue) {
            try {
                $info = Read-PhotoInfoTxt -FolderPath $dirPath -FilePath $txtPath -Config $Config
                if ($null -ne $info -and $null -ne $info.Persons) {
                    return @($info.Persons)
                }
            } catch {}
        }
    }
    return @()
}

function Get-RootBadgeText {
    param([bool]$HasImport, [bool]$HasDev, [bool]$HasRaw)
    $parts = New-Object System.Collections.Generic.List[string]
    if ($HasImport) { [void]$parts.Add("取込") }
    if ($HasDev)    { [void]$parts.Add("現像") }
    if ($HasRaw)    { [void]$parts.Add("RAW") }
    if ($parts.Count -eq 0) { return "-" }
    return ($parts.ToArray() -join "/")
}

function Update-FolderRenamePlansValidation {
    param(
        [object[]]$Plans = @(),
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = ""
    )
    $planList = @($Plans | Where-Object { $null -ne $_ })
    if ($planList.Count -eq 0) { return }

    $roots = New-Object System.Collections.ArrayList
    if (-not [string]::IsNullOrWhiteSpace($ImportDateDir) -and (Test-Path -LiteralPath $ImportDateDir -PathType Container)) { [void]$roots.Add(@{ Label = "取込"; Dir = $ImportDateDir }) }
    if (-not [string]::IsNullOrWhiteSpace($DevDateDir)    -and (Test-Path -LiteralPath $DevDateDir    -PathType Container)) { [void]$roots.Add(@{ Label = "現像"; Dir = $DevDateDir }) }
    if (-not [string]::IsNullOrWhiteSpace($RawDateDir)    -and (Test-Path -LiteralPath $RawDateDir    -PathType Container)) { [void]$roots.Add(@{ Label = "RAW";  Dir = $RawDateDir }) }

    $proposedCounts = @{}
    foreach ($item in $planList) {
        $normRel = ConvertTo-NormalizedRelSubPath -RelSubPath ([string]$item.RelativeSubPath)
        if ([string]::IsNullOrEmpty($normRel)) { continue }
        $prop = ([string]$item.ProposedLeafName).Trim()
        if ([string]::IsNullOrEmpty($prop)) { continue }
        $pRel = [string]$item.ParentRelativePath
        $tRel = if ([string]::IsNullOrEmpty($pRel)) { $prop } else { Join-Path $pRel $prop }
        $k = $tRel.ToLowerInvariant()
        if ($proposedCounts.ContainsKey($k)) { $proposedCounts[$k] = [int]$proposedCounts[$k] + 1 } else { $proposedCounts[$k] = 1 }
    }

    foreach ($item in $planList) {
        $normRel = ConvertTo-NormalizedRelSubPath -RelSubPath ([string]$item.RelativeSubPath)
        if ([string]::IsNullOrEmpty($normRel)) {
            $item.Status = "DateRootExcluded"
            $item.StatusMessage = "日付フォルダは変更対象外"
            $item.IsSelected = $false
            continue
        }

        $prop = ([string]$item.ProposedLeafName).Trim()
        $item.ProposedLeafName = $prop

        $hasAnyPerson = $false
        foreach ($p in @($item.Persons)) {
            if ($null -eq $p) { continue }
            if (-not [string]::IsNullOrWhiteSpace((Get-PersonFieldText $p "Name")) -or -not [string]::IsNullOrWhiteSpace((Get-PersonFieldText $p "CostumeOrChar"))) {
                $hasAnyPerson = $true
                break
            }
        }

        if (-not [bool]$item.IsManuallyEdited -and -not $hasAnyPerson -and ($prop -ceq [string]$item.CurrentLeafName)) {
            $item.Status = "NoInfo"
            $item.StatusMessage = "名前/キャラ未登録"
            continue
        }

        $valRes = Test-ValidLeafFolderName -LeafName $prop
        if (-not [bool]$valRes.IsValid) {
            $item.Status = "InvalidName"
            $item.StatusMessage = [string]$valRes.Error
            continue
        }

        if ($prop -ceq [string]$item.CurrentLeafName) {
            $item.Status = "Unchanged"
            $item.StatusMessage = "変更なし"
            continue
        }

        $pRel = [string]$item.ParentRelativePath
        $tRel = if ([string]::IsNullOrEmpty($pRel)) { $prop } else { Join-Path $pRel $prop }
        $isCaseOnly = ($prop -ieq [string]$item.CurrentLeafName)

        $k = $tRel.ToLowerInvariant()
        if ($proposedCounts.ContainsKey($k) -and ([int]$proposedCounts[$k] -gt 1)) {
            $item.Status = "Conflict"
            $item.StatusMessage = "同階層に変更先重複あり"
            continue
        }

        $maxFullPathLen = 0
        foreach ($rt in $roots) {
            $newDirCheck = Join-Path ([string]$rt.Dir) $tRel
            if ($newDirCheck.Length -gt $maxFullPathLen) { $maxFullPathLen = $newDirCheck.Length }
        }
        if ($maxFullPathLen -gt 230) {
            $item.Status = "InvalidName"
            $item.StatusMessage = ("フルパスが長すぎます ({0}文字 / 230文字以内)" -f $maxFullPathLen)
            continue
        }

        if (-not $isCaseOnly) {
            $conflictRoots = New-Object System.Collections.Generic.List[string]
            foreach ($rt in $roots) {
                $oldDir = Join-Path ([string]$rt.Dir) $normRel
                $newDir = Join-Path ([string]$rt.Dir) $tRel
                if ((Test-Path -LiteralPath $oldDir -PathType Container) -and (Test-Path -LiteralPath $newDir -PathType Container)) {
                    [void]$conflictRoots.Add([string]$rt.Label)
                }
            }
            if ($conflictRoots.Count -gt 0) {
                $item.Status = "Conflict"
                $item.StatusMessage = "既存フォルダと重複 (" + ($conflictRoots.ToArray() -join "/") + ")"
                continue
            }
        }

        $item.Status = "Ready"
        $item.StatusMessage = if ($isCaseOnly) { "変更可 (大文字/小文字)" } else { "変更可" }
    }
}

function New-SingleFolderRenamePlan {
    param(
        [Parameter(Mandatory=$true)][object]$PairedObj,
        [object[]]$Persons = @(),
        [hashtable]$Options = @{}
    )
    $meta = Get-SubFolderRelAndDateFromPaired -PairedObj $PairedObj
    if (-not [bool]$meta.IsRenameable) {
        return @{
            IsSelected         = $false
            RelativeSubPath    = ""
            ParentRelativePath = ""
            Depth              = 0
            CurrentLeafName    = ""
            ProposedLeafName   = ""
            IsManuallyEdited   = $false
            Persons            = @()
            PersonsSummary     = ""
            ExistsInImport     = $false
            ExistsInDev        = $false
            ExistsInRaw        = $false
            RootBadge          = "-"
            Status             = "DateRootExcluded"
            StatusMessage      = "日付フォルダは変更対象外"
        }
    }

    $pat = if ($Options.ContainsKey("Pattern")) { [string]$Options["Pattern"] } else { "NameAndCharacter" }
    $mp  = if ($Options.ContainsKey("MultiPersonMode")) { [string]$Options["MultiPersonMode"] } else { "FirstPerson" }
    $idx = if ($Options.ContainsKey("SpecificPersonIndex")) { [int]$Options["SpecificPersonIndex"] } else { 0 }
    $kn  = if ($Options.ContainsKey("KeepNumberPrefix")) { [bool]$Options["KeepNumberPrefix"] } else { $false }

    $normSub = [string]$meta.RelSubPath
    $segs = @($normSub.Split('\'))
    $leaf = $segs[$segs.Count - 1]
    $parentRel = ""
    if ($segs.Count -gt 1) {
        $pList = New-Object System.Collections.Generic.List[string]
        for ($i = 0; $i -lt ($segs.Count - 1); $i++) { [void]$pList.Add($segs[$i]) }
        $parentRel = $pList.ToArray() -join '\'
    }

    $hasImp = (-not [string]::IsNullOrWhiteSpace([string]$meta.ImportDateDir)) -and (Test-Path -LiteralPath (Join-Path ([string]$meta.ImportDateDir) $normSub) -PathType Container)
    $hasDev = (-not [string]::IsNullOrWhiteSpace([string]$meta.DevDateDir))    -and (Test-Path -LiteralPath (Join-Path ([string]$meta.DevDateDir)    $normSub) -PathType Container)
    $hasRaw = (-not [string]::IsNullOrWhiteSpace([string]$meta.RawDateDir))    -and (Test-Path -LiteralPath (Join-Path ([string]$meta.RawDateDir)    $normSub) -PathType Container)

    $cand = Get-CandidateFolderNameFromPersons -Persons $Persons -CurrentLeafName $leaf -Pattern $pat -MultiPersonMode $mp -SpecificPersonIndex $idx -KeepNumberPrefix $kn
    $prop = if (-not [string]::IsNullOrEmpty($cand)) { $cand } else { $leaf }

    $plan = @{
        IsSelected         = $false
        RelativeSubPath    = $normSub
        ParentRelativePath = $parentRel
        Depth              = $segs.Count
        CurrentLeafName    = $leaf
        ProposedLeafName   = $prop
        IsManuallyEdited   = $false
        Persons            = @($Persons)
        PersonsSummary     = (Format-PersonsSummaryForRename -Persons $Persons)
        ExistsInImport     = $hasImp
        ExistsInDev        = $hasDev
        ExistsInRaw        = $hasRaw
        RootBadge          = (Get-RootBadgeText -HasImport $hasImp -HasDev $hasDev -HasRaw $hasRaw)
        Status             = "NoInfo"
        StatusMessage      = ""
    }
    Update-FolderRenamePlansValidation -Plans @($plan) -ImportDateDir ([string]$meta.ImportDateDir) -RawDateDir ([string]$meta.RawDateDir) -DevDateDir ([string]$meta.DevDateDir)
    $plan.IsSelected = ($plan.Status -eq "Ready")
    return $plan
}

function Get-SubFolderRenamePlansForDate {
    param(
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = "",
        [hashtable]$Config = @{},
        [hashtable]$Options = @{},
        [string]$PreselectRelSubPath = ""
    )
    $pat = if ($Options.ContainsKey("Pattern")) { [string]$Options["Pattern"] } else { "NameAndCharacter" }
    $mp  = if ($Options.ContainsKey("MultiPersonMode")) { [string]$Options["MultiPersonMode"] } else { "FirstPerson" }
    $idx = if ($Options.ContainsKey("SpecificPersonIndex")) { [int]$Options["SpecificPersonIndex"] } else { 0 }
    $kn  = if ($Options.ContainsKey("KeepNumberPrefix")) { [bool]$Options["KeepNumberPrefix"] } else { $false }

    $relSet = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
    $ordered = New-Object System.Collections.Generic.List[string]
    foreach ($baseDir in @($DevDateDir, $ImportDateDir, $RawDateDir)) {
        if ([string]::IsNullOrWhiteSpace($baseDir) -or -not (Test-Path -LiteralPath $baseDir -PathType Container)) { continue }
        Get-SubFolderRelPathsRecursive -BaseDateDir $baseDir -RelParent "" -RelSet $relSet -OrderedList $ordered
    }
    $ordered.Sort([System.StringComparer]::OrdinalIgnoreCase)

    $plans = New-Object System.Collections.ArrayList
    foreach ($relSub in $ordered) {
        $normSub = ConvertTo-NormalizedRelSubPath -RelSubPath $relSub
        if ([string]::IsNullOrEmpty($normSub)) { continue } # 日付ルートは絶対に除外

        $segs = @($normSub.Split('\'))
        $leaf = $segs[$segs.Count - 1]
        $parentRel = ""
        if ($segs.Count -gt 1) {
            $pList = New-Object System.Collections.Generic.List[string]
            for ($i = 0; $i -lt ($segs.Count - 1); $i++) { [void]$pList.Add($segs[$i]) }
            $parentRel = $pList.ToArray() -join '\'
        }

        $hasImp = (-not [string]::IsNullOrWhiteSpace($ImportDateDir)) -and (Test-Path -LiteralPath (Join-Path $ImportDateDir $normSub) -PathType Container)
        $hasDev = (-not [string]::IsNullOrWhiteSpace($DevDateDir))    -and (Test-Path -LiteralPath (Join-Path $DevDateDir    $normSub) -PathType Container)
        $hasRaw = (-not [string]::IsNullOrWhiteSpace($RawDateDir))    -and (Test-Path -LiteralPath (Join-Path $RawDateDir    $normSub) -PathType Container)

        $persons = @(Read-PhotoInfoPersonsAcrossRoots -RelSubPath $normSub -ImportDateDir $ImportDateDir -RawDateDir $RawDateDir -DevDateDir $DevDateDir -Config $Config)
        $cand = Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName $leaf -Pattern $pat -MultiPersonMode $mp -SpecificPersonIndex $idx -KeepNumberPrefix $kn
        $prop = if (-not [string]::IsNullOrEmpty($cand)) { $cand } else { $leaf }

        [void]$plans.Add(@{
            IsSelected         = $false
            RelativeSubPath    = $normSub
            ParentRelativePath = $parentRel
            Depth              = $segs.Count
            CurrentLeafName    = $leaf
            ProposedLeafName   = $prop
            IsManuallyEdited   = $false
            Persons            = @($persons)
            PersonsSummary     = (Format-PersonsSummaryForRename -Persons $persons)
            ExistsInImport     = $hasImp
            ExistsInDev        = $hasDev
            ExistsInRaw        = $hasRaw
            RootBadge          = (Get-RootBadgeText -HasImport $hasImp -HasDev $hasDev -HasRaw $hasRaw)
            Status             = "NoInfo"
            StatusMessage      = ""
        })
    }

    $planArr = @($plans.ToArray())
    Update-FolderRenamePlansValidation -Plans $planArr -ImportDateDir $ImportDateDir -RawDateDir $RawDateDir -DevDateDir $DevDateDir

    $normPre = ConvertTo-NormalizedRelSubPath -RelSubPath $PreselectRelSubPath
    foreach ($item in $planArr) {
        if (-not [string]::IsNullOrEmpty($normPre)) {
            $item.IsSelected = ($item.RelativeSubPath -ieq $normPre) -and ($item.Status -eq "Ready")
        } else {
            $item.IsSelected = ($item.Status -eq "Ready")
        }
    }
    return $planArr
}

function Move-DirectorySafeCaseAware {
    param(
        [Parameter(Mandatory=$true)][string]$OldPath,
        [Parameter(Mandatory=$true)][string]$NewPath,
        [bool]$IsCaseOnly = $false
    )
    if ($IsCaseOnly) {
        $parentDir = [System.IO.Path]::GetDirectoryName($OldPath)
        $tempName = ".__pt_rename_" + ([guid]::NewGuid().ToString("N").Substring(0, 8))
        $tempPath = Join-Path $parentDir $tempName
        [System.IO.Directory]::Move($OldPath, $tempPath)
        try {
            [System.IO.Directory]::Move($tempPath, $NewPath)
        } catch {
            try {
                if ((Test-Path -LiteralPath $tempPath -PathType Container) -and -not (Test-Path -LiteralPath $OldPath -PathType Container)) {
                    [System.IO.Directory]::Move($tempPath, $OldPath)
                }
            } catch {}
            throw
        }
    } else {
        [System.IO.Directory]::Move($OldPath, $NewPath)
    }
}

function Invoke-BatchSubFolderRenameThreeRoots {
    param(
        [Parameter(Mandatory=$true)][string]$DateName,
        [object[]]$Plans = @(),
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = "",
        [hashtable]$Config = @{}
    )
    $result = @{
        RenamedItems      = New-Object System.Collections.ArrayList
        SkippedItems      = New-Object System.Collections.ArrayList
        Errors            = New-Object System.Collections.ArrayList
        LedgerUpdatedRows = 0
        Logs              = New-Object System.Collections.ArrayList
    }
    $planArr = @($Plans | Where-Object { $null -ne $_ })
    if ($planArr.Count -eq 0) { return $result }

    Update-FolderRenamePlansValidation -Plans $planArr -ImportDateDir $ImportDateDir -RawDateDir $RawDateDir -DevDateDir $DevDateDir

    $targets = New-Object System.Collections.ArrayList
    foreach ($item in $planArr) {
        if (-not [bool]$item.IsSelected) { continue }
        $normRel = ConvertTo-NormalizedRelSubPath -RelSubPath ([string]$item.RelativeSubPath)
        if ([string]::IsNullOrEmpty($normRel)) {
            [void]$result.SkippedItems.Add("(日付フォルダは対象外)")
            continue
        }
        if ($item.Status -ne "Ready") {
            [void]$result.SkippedItems.Add(("{0} ({1})" -f $normRel, [string]$item.StatusMessage))
            continue
        }
        [void]$targets.Add($item)
    }
    if ($targets.Count -eq 0) { return $result }

    # 深い階層（孫フォルダ）から先に実行 → 子フォルダ同時リネームでもパスが壊れない
    $sortedTargets = @($targets.ToArray() | Sort-Object -Property @{ Expression = { -1 * [int]$_.Depth } }, @{ Expression = { [string]$_.RelativeSubPath } })

    $rootSpecs = New-Object System.Collections.ArrayList
    if (-not [string]::IsNullOrWhiteSpace($ImportDateDir)) { [void]$rootSpecs.Add(@{ Label = "取込"; Dir = $ImportDateDir; Key = "Import" }) }
    if (-not [string]::IsNullOrWhiteSpace($DevDateDir))    { [void]$rootSpecs.Add(@{ Label = "現像"; Dir = $DevDateDir;    Key = "Dev" }) }
    if (-not [string]::IsNullOrWhiteSpace($RawDateDir))    { [void]$rootSpecs.Add(@{ Label = "RAW";  Dir = $RawDateDir;    Key = "Raw" }) }

    $ledgerBatchItems = New-Object System.Collections.ArrayList

    foreach ($item in $sortedTargets) {
        $oldRel  = ConvertTo-NormalizedRelSubPath -RelSubPath ([string]$item.RelativeSubPath)
        $newLeaf = ([string]$item.ProposedLeafName).Trim()
        $pRel    = [string]$item.ParentRelativePath
        $newRel  = if ([string]::IsNullOrEmpty($pRel)) { $newLeaf } else { Join-Path $pRel $newLeaf }

        if ([string]::IsNullOrEmpty($oldRel) -or [string]::IsNullOrEmpty($newRel) -or ($oldRel -ceq $newRel)) {
            [void]$result.SkippedItems.Add("$oldRel (変更なし)")
            continue
        }

        $isCaseOnly = ($oldRel -ieq $newRel)

        # All-or-Nothing 事前衝突チェック（全3ルート確認）
        $conflicts = New-Object System.Collections.Generic.List[string]
        $moveOps = New-Object System.Collections.ArrayList
        foreach ($rs in $rootSpecs) {
            if (-not (Test-Path -LiteralPath ([string]$rs.Dir) -PathType Container)) { continue }
            $oldPath = Join-Path ([string]$rs.Dir) $oldRel
            $newPath = Join-Path ([string]$rs.Dir) $newRel
            if (-not (Test-Path -LiteralPath $oldPath -PathType Container)) { continue }
            if (-not $isCaseOnly -and (Test-Path -LiteralPath $newPath -PathType Container)) {
                [void]$conflicts.Add([string]$rs.Label)
            } else {
                [void]$moveOps.Add(@{ Label = [string]$rs.Label; Key = [string]$rs.Key; OldPath = $oldPath; NewPath = $newPath })
            }
        }

        if ($conflicts.Count -gt 0) {
            $msg = "{0} → {1}: 既存フォルダと衝突のためスキップ ({2})" -f $oldRel, $newLeaf, ($conflicts.ToArray() -join "/")
            [void]$result.SkippedItems.Add($msg)
            [void]$result.Logs.Add("[SKIP] $msg")
            continue
        }
        if ($moveOps.Count -eq 0) {
            $msg = "{0}: 実フォルダが見つからないためスキップ" -f $oldRel
            [void]$result.SkippedItems.Add($msg)
            [void]$result.Logs.Add("[SKIP] $msg")
            continue
        }

        $movedSoFar = New-Object System.Collections.ArrayList
        $movedLabels = New-Object System.Collections.Generic.List[string]
        $itemErr = ""
        foreach ($op in $moveOps) {
            try {
                Move-DirectorySafeCaseAware -OldPath ([string]$op.OldPath) -NewPath ([string]$op.NewPath) -IsCaseOnly $isCaseOnly
                [void]$movedSoFar.Add($op)
                [void]$movedLabels.Add([string]$op.Label)
            } catch {
                $itemErr = "{0} ({1}): {2}" -f $oldRel, [string]$op.Label, $_.Exception.Message
                break
            }
        }

        if (-not [string]::IsNullOrEmpty($itemErr)) {
            for ($ri = $movedSoFar.Count - 1; $ri -ge 0; $ri--) {
                $rb = $movedSoFar[$ri]
                try {
                    Move-DirectorySafeCaseAware -OldPath ([string]$rb.NewPath) -NewPath ([string]$rb.OldPath) -IsCaseOnly $isCaseOnly
                } catch {}
            }
            [void]$result.Errors.Add($itemErr)
            [void]$result.Logs.Add("[ERR] $itemErr")
            continue
        }

        $oldImpP = if (-not [string]::IsNullOrWhiteSpace($ImportDateDir)) { Join-Path $ImportDateDir $oldRel } else { "" }
        $newImpP = if (-not [string]::IsNullOrWhiteSpace($ImportDateDir)) { Join-Path $ImportDateDir $newRel } else { "" }
        $oldDevP = if (-not [string]::IsNullOrWhiteSpace($DevDateDir))    { Join-Path $DevDateDir    $oldRel } else { "" }
        $newDevP = if (-not [string]::IsNullOrWhiteSpace($DevDateDir))    { Join-Path $DevDateDir    $newRel } else { "" }
        $oldRawP = if (-not [string]::IsNullOrWhiteSpace($RawDateDir))    { Join-Path $RawDateDir    $oldRel } else { "" }
        $newRawP = if (-not [string]::IsNullOrWhiteSpace($RawDateDir))    { Join-Path $RawDateDir    $newRel } else { "" }

        $execRec = @{
            OldRelativeSubPath = $oldRel
            NewRelativeSubPath = $newRel
            OldLeafName        = [string]$item.CurrentLeafName
            NewLeafName        = $newLeaf
            MovedRoots         = @($movedLabels.ToArray())
        }
        [void]$result.RenamedItems.Add($execRec)
        [void]$result.Logs.Add(("[OK] {0} → {1} ({2})" -f $oldRel, $newRel, ($movedLabels.ToArray() -join "/")))

        [void]$ledgerBatchItems.Add(@{
            DateName      = $DateName
            OldRelSubPath = $oldRel
            NewRelSubPath = $newRel
            OldImportPath = $oldImpP
            NewImportPath = $newImpP
            OldDevPath    = $oldDevP
            NewDevPath    = $newDevP
            OldRawPath    = $oldRawP
            NewRawPath    = $newRawP
        })
    }

    if ($ledgerBatchItems.Count -gt 0 -and (Get-Command Update-PhotoLedgerAfterSubFolderRenameBatch -ErrorAction SilentlyContinue)) {
        try {
            $result.LedgerUpdatedRows = [int](Update-PhotoLedgerAfterSubFolderRenameBatch -RenameItems @($ledgerBatchItems.ToArray()) -Config $Config)
            [void]$result.Logs.Add(("[LEDGER] Excel台帳更新: {0} 行" -f $result.LedgerUpdatedRows))
        } catch {
            $errMsg = "Excel台帳の更新に失敗しました: " + $_.Exception.Message
            [void]$result.Errors.Add($errMsg)
            [void]$result.Logs.Add("[ERR] $errMsg")
        }
    }

    return $result
}

function Show-FolderRenameConfirmDialog {
    param(
        [Parameter(Mandatory=$true)][string]$DateName,
        [string]$ImportDateDir = "",
        [string]$RawDateDir = "",
        [string]$DevDateDir = "",
        [object[]]$Plans = @(),
        [hashtable]$Config = @{},
        [bool]$IsSingleMode = $false,
        [System.Windows.Forms.IWin32Window]$Owner = $null
    )
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing

    $planList = @($Plans | Where-Object { $null -ne $_ })
    $savedPrefs = Get-FolderRenamePreferences -Config $Config

    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0)
    $dlg.StartPosition = [System.Windows.Forms.FormStartPosition]::CenterParent
    $dlg.ShowInTaskbar = $false
    if ($IsSingleMode) {
        $dlg.Text = "フォルダ名変更の確認（名前／キャラ名・3ルート連動）"
        $dlg.ClientSize = New-Object System.Drawing.Size(900, 324)
        $dlg.MinimumSize = New-Object System.Drawing.Size(780, 300)
    } else {
        $dlg.Text = "子・孫フォルダ名変更（名前／キャラ名・3ルート連動）"
        $dlg.ClientSize = New-Object System.Drawing.Size(944, 520)
        $dlg.MinimumSize = New-Object System.Drawing.Size(820, 360)
    }

    $tt = New-Object System.Windows.Forms.ToolTip

    $lblBanner = New-Object System.Windows.Forms.Label
    $lblBanner.Dock = [System.Windows.Forms.DockStyle]::Top
    $lblBanner.Height = 38
    $lblBanner.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)
    $lblBanner.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
    $lblBanner.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $lblBanner.ForeColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $lblBanner.Padding = New-Object System.Windows.Forms.Padding(12, 6, 12, 6)
    $lblBanner.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
    if ($IsSingleMode -and $planList.Count -eq 1) {
        $lblBanner.Text = "対象: $DateName\$($planList[0].RelativeSubPath)  （取込・現像後・RAW・Excel台帳を連動更新／※日付フォルダは対象外）"
    } else {
        $lblBanner.Text = "日付フォルダ「$DateName」配下の子・孫フォルダ一括変更（取込・現像後・RAW・Excel台帳を連動更新／※日付フォルダは対象外）"
    }

    $pnlOptions = New-Object System.Windows.Forms.Panel
    $pnlOptions.Dock = [System.Windows.Forms.DockStyle]::Top
    $pnlOptions.Height = 48

    $lblPattern = New-Object System.Windows.Forms.Label
    $lblPattern.Text = "命名ルール:"
    $lblPattern.Location = New-Object System.Drawing.Point(12, 14)
    $lblPattern.Size = New-Object System.Drawing.Size(70, 22)
    $lblPattern.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
    $pnlOptions.Controls.Add($lblPattern)

    $cmbPattern = New-Object System.Windows.Forms.ComboBox
    $cmbPattern.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbPattern.Location = New-Object System.Drawing.Point(84, 12)
    $cmbPattern.Size = New-Object System.Drawing.Size(172, 24)
    $patternDefs = @(
        @{ Label = "名前のみ";            Value = "NameOnly" },
        @{ Label = "キャラクター名のみ";  Value = "CharacterOnly" },
        @{ Label = "名前_キャラクター名"; Value = "NameAndCharacter" },
        @{ Label = "キャラクター名_名前"; Value = "CharacterAndName" }
    )
    $patInitIdx = 2
    for ($pi = 0; $pi -lt $patternDefs.Count; $pi++) {
        [void]$cmbPattern.Items.Add($patternDefs[$pi].Label)
        if ($patternDefs[$pi].Value -eq $savedPrefs.Pattern) { $patInitIdx = $pi }
    }
    $cmbPattern.SelectedIndex = $patInitIdx
    $pnlOptions.Controls.Add($cmbPattern)

    $lblMulti = New-Object System.Windows.Forms.Label
    $lblMulti.Text = "複数人時:"
    $lblMulti.Location = New-Object System.Drawing.Point(268, 14)
    $lblMulti.Size = New-Object System.Drawing.Size(68, 22)
    $lblMulti.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
    $pnlOptions.Controls.Add($lblMulti)

    $cmbMulti = New-Object System.Windows.Forms.ComboBox
    $cmbMulti.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbMulti.Location = New-Object System.Drawing.Point(338, 12)
    $cmbMulti.Size = New-Object System.Drawing.Size(218, 24)
    $multiDefs = New-Object System.Collections.ArrayList
    [void]$multiDefs.Add(@{ Label = "1人目のみ（既定）"; Mode = "FirstPerson"; Index = 0 })
    [void]$multiDefs.Add(@{ Label = "全員を連結（A_B）"; Mode = "AllJoined";   Index = 0 })
    if ($IsSingleMode -and $planList.Count -eq 1 -and @($planList[0].Persons).Count -gt 1) {
        $pArr = @($planList[0].Persons)
        for ($si = 0; $si -lt $pArr.Count; $si++) {
            $pn = Get-PersonFieldText $pArr[$si] "Name"
            $pc = Get-PersonFieldText $pArr[$si] "CostumeOrChar"
            $disp = if ($pn -and $pc) { "$pn / $pc" } elseif ($pn) { $pn } elseif ($pc) { $pc } else { "(未入力)" }
            $numDisp = $si + 1
            [void]$multiDefs.Add(@{ Label = ("{0}人目を指定: {1}" -f $numDisp, $disp); Mode = "SpecificIndex"; Index = $si })
        }
    }
    foreach ($md in $multiDefs) { [void]$cmbMulti.Items.Add([string]$md.Label) }
    $cmbMulti.SelectedIndex = if ($savedPrefs.MultiPersonMode -eq "AllJoined") { 1 } else { 0 }
    $pnlOptions.Controls.Add($cmbMulti)

    $chkKeepNum = New-Object System.Windows.Forms.CheckBox
    $chkKeepNum.Text = "先頭番号を維持 (例: 01_名前)"
    $chkKeepNum.Location = New-Object System.Drawing.Point(568, 14)
    $chkKeepNum.AutoSize = $true
    $chkKeepNum.Checked = [bool]$savedPrefs.KeepNumberPrefix
    $tt.SetToolTip($chkKeepNum, "現在のフォルダ名が「01」や「02_メモ」のように数字で始まる場合、先頭番号を残します")
    $pnlOptions.Controls.Add($chkKeepNum)

    $btnReapply = New-Object System.Windows.Forms.Button
    $btnReapply.Text = if ($IsSingleMode) { "ルールで再生成" } else { "全行へルール再適用" }
    $reapplyX = $dlg.ClientSize.Width - 148
    $btnReapply.Location = New-Object System.Drawing.Point($reapplyX, 10)
    $btnReapply.Size = New-Object System.Drawing.Size(136, 28)
    $btnReapply.Anchor = "Top, Right"
    $pnlOptions.Controls.Add($btnReapply)

    $pnlBatchBar = New-Object System.Windows.Forms.Panel
    $pnlBatchBar.Dock = [System.Windows.Forms.DockStyle]::Top
    $pnlBatchBar.Height = 34
    $pnlBatchBar.Visible = (-not $IsSingleMode)

    $btnSelReady = New-Object System.Windows.Forms.Button
    $btnSelReady.Text = "変更可をすべて選択"
    $btnSelReady.Location = New-Object System.Drawing.Point(12, 3)
    $btnSelReady.Size = New-Object System.Drawing.Size(136, 26)
    $pnlBatchBar.Controls.Add($btnSelReady)

    $btnUnselAll = New-Object System.Windows.Forms.Button
    $btnUnselAll.Text = "すべて解除"
    $btnUnselAll.Location = New-Object System.Drawing.Point(154, 3)
    $btnUnselAll.Size = New-Object System.Drawing.Size(88, 26)
    $pnlBatchBar.Controls.Add($btnUnselAll)

    $lblHint = New-Object System.Windows.Forms.Label
    $lblHint.Text = "※「変更後フォルダ名」のセルはクリックして直接編集できます（孫→子の順で安全に実行）"
    $lblHint.Location = New-Object System.Drawing.Point(254, 6)
    $hintW = $dlg.ClientSize.Width - 266
    $lblHint.Size = New-Object System.Drawing.Size($hintW, 22)
    $lblHint.Anchor = "Top, Left, Right"
    $lblHint.ForeColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $lblHint.TextAlign = [System.Drawing.ContentAlignment]::MiddleRight
    $pnlBatchBar.Controls.Add($lblHint)

    $dgv = New-Object System.Windows.Forms.DataGridView
    $dgv.Dock = [System.Windows.Forms.DockStyle]::Fill
    $dgv.BackgroundColor = [System.Drawing.Color]::White
    $dgv.AllowUserToAddRows = $false
    $dgv.AllowUserToDeleteRows = $false
    $dgv.AllowUserToResizeRows = $false
    $dgv.RowHeadersVisible = $false
    $dgv.MultiSelect = $false
    $dgv.SelectionMode = [System.Windows.Forms.DataGridViewSelectionMode]::FullRowSelect
    $dgv.EditMode = [System.Windows.Forms.DataGridViewEditMode]::EditOnEnter
    $dgv.RowTemplate.Height = 26

    $cSel = New-Object System.Windows.Forms.DataGridViewCheckBoxColumn
    $cSel.HeaderText = "対象"
    $cSel.Width = 44
    [void]$dgv.Columns.Add($cSel)

    $cLvl = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cLvl.HeaderText = "階層"
    $cLvl.Width = 48
    $cLvl.ReadOnly = $true
    [void]$dgv.Columns.Add($cLvl)

    $cCur = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cCur.HeaderText = "現在のフォルダ（相対パス）"
    $cCur.Width = 175
    $cCur.ReadOnly = $true
    [void]$dgv.Columns.Add($cCur)

    $cProp = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cProp.HeaderText = "変更後フォルダ名（編集可）"
    $cProp.Width = 225
    [void]$dgv.Columns.Add($cProp)

    $cPer = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cPer.HeaderText = "登録モデル / キャラ"
    $cPer.Width = 195
    $cPer.ReadOnly = $true
    [void]$dgv.Columns.Add($cPer)

    $cRoot = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cRoot.HeaderText = "連動ルート"
    $cRoot.Width = 100
    $cRoot.ReadOnly = $true
    [void]$dgv.Columns.Add($cRoot)

    $cStat = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $cStat.HeaderText = "状態"
    $cStat.ReadOnly = $true
    $cStat.AutoSizeMode = [System.Windows.Forms.DataGridViewAutoSizeColumnMode]::Fill
    [void]$dgv.Columns.Add($cStat)

    $pnlFooter = New-Object System.Windows.Forms.Panel
    $pnlFooter.Dock = [System.Windows.Forms.DockStyle]::Bottom
    $pnlFooter.Height = 54
    $pnlFooter.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252)

    $lblSummary = New-Object System.Windows.Forms.Label
    $lblSummary.Location = New-Object System.Drawing.Point(12, 16)
    $sumW = $dlg.ClientSize.Width - 322
    $lblSummary.Size = New-Object System.Drawing.Size($sumW, 22)
    $lblSummary.Anchor = "Top, Left, Right"
    $lblSummary.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $lblSummary.ForeColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $lblSummary.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
    $pnlFooter.Controls.Add($lblSummary)

    $btnExec = New-Object System.Windows.Forms.Button
    $btnExec.Text = "実行（3ルート連動変更）"
    $execX = $dlg.ClientSize.Width - 304
    $btnExec.Location = New-Object System.Drawing.Point($execX, 10)
    $btnExec.Size = New-Object System.Drawing.Size(196, 34)
    $btnExec.Anchor = "Top, Right"
    $btnExec.BackColor = [System.Drawing.Color]::FromArgb(26, 115, 232)
    $btnExec.ForeColor = [System.Drawing.Color]::White
    $btnExec.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
    $btnExec.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $pnlFooter.Controls.Add($btnExec)

    $btnCancel = New-Object System.Windows.Forms.Button
    $btnCancel.Text = "キャンセル"
    $cancelX = $dlg.ClientSize.Width - 102
    $btnCancel.Location = New-Object System.Drawing.Point($cancelX, 10)
    $btnCancel.Size = New-Object System.Drawing.Size(90, 34)
    $btnCancel.Anchor = "Top, Right"
    $btnCancel.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
    $pnlFooter.Controls.Add($btnCancel)

    $dlg.Controls.Add($dgv)
    $dlg.Controls.Add($pnlBatchBar)
    $dlg.Controls.Add($pnlOptions)
    $dlg.Controls.Add($lblBanner)
    $dlg.Controls.Add($pnlFooter)
    $dlg.CancelButton = $btnCancel

    # すべてのUIイベント参照を .Tag コンテキストへ集約（PowerShell 5.1 動的スコープ汚染を完全防止）
    $ctx = @{
        Form          = $dlg
        DateName      = $DateName
        ImportDateDir = $ImportDateDir
        RawDateDir    = $RawDateDir
        DevDateDir    = $DevDateDir
        Plans         = $planList
        Config        = $Config
        IsSingleMode  = $IsSingleMode
        PatternDefs   = $patternDefs
        MultiDefs     = @($multiDefs.ToArray())
        CmbPattern    = $cmbPattern
        CmbMulti      = $cmbMulti
        ChkKeepNum    = $chkKeepNum
        Dgv           = $dgv
        LblSummary    = $lblSummary
        BtnExec       = $btnExec
        BtnCancel     = $btnCancel
        IsBinding     = $false
        Result        = $null
    }

    $ctx.RefreshGrid = {
        param($c, [bool]$RebuildRows)
        $c.IsBinding = $true
        try {
            Update-FolderRenamePlansValidation -Plans $c.Plans -ImportDateDir $c.ImportDateDir -RawDateDir $c.RawDateDir -DevDateDir $c.DevDateDir
            if ($RebuildRows) {
                $c.Dgv.Rows.Clear()
                foreach ($item in $c.Plans) {
                    $lvl = if ([int]$item.Depth -le 1) { "子" } elseif ([int]$item.Depth -eq 2) { "孫" } else { "{0}階層" -f [int]$item.Depth }
                    [void]$c.Dgv.Rows.Add([bool]$item.IsSelected, $lvl, [string]$item.RelativeSubPath, [string]$item.ProposedLeafName, [string]$item.PersonsSummary, [string]$item.RootBadge, [string]$item.StatusMessage)
                }
            }
            $rowCount = [Math]::Min($c.Dgv.Rows.Count, $c.Plans.Count)
            for ($i = 0; $i -lt $rowCount; $i++) {
                $item = $c.Plans[$i]
                $row  = $c.Dgv.Rows[$i]
                $row.Cells[0].Value = [bool]$item.IsSelected
                $row.Cells[3].Value = [string]$item.ProposedLeafName
                $row.Cells[6].Value = [string]$item.StatusMessage
                $row.Cells[3].Style.BackColor = [System.Drawing.Color]::FromArgb(254, 252, 232)
                $row.Cells[3].Style.ForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
                if ($item.Status -eq "Ready") {
                    $row.Cells[6].Style.ForeColor = [System.Drawing.Color]::FromArgb(4, 120, 87)
                    $row.Cells[6].Style.BackColor = [System.Drawing.Color]::FromArgb(236, 253, 245)
                } elseif ($item.Status -in @("Conflict", "InvalidName", "DateRootExcluded")) {
                    $row.Cells[6].Style.ForeColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
                    $row.Cells[6].Style.BackColor = [System.Drawing.Color]::FromArgb(254, 242, 242)
                } else {
                    $row.Cells[6].Style.ForeColor = [System.Drawing.Color]::FromArgb(100, 116, 139)
                    $row.Cells[6].Style.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252)
                }
            }
        } finally {
            $c.IsBinding = $false
        }

        $readyChecked = 0
        $probChecked = 0
        $totalReady = 0
        foreach ($item in $c.Plans) {
            if ($item.Status -eq "Ready") { $totalReady++ }
            if ([bool]$item.IsSelected) {
                if ($item.Status -eq "Ready") { $readyChecked++ } else { $probChecked++ }
            }
        }
        if ($c.Plans.Count -eq 0) {
            $c.LblSummary.Text = "変更対象となる子・孫フォルダがありません（日付フォルダは対象外です）。"
            $c.BtnExec.Enabled = $false
        } elseif ($probChecked -gt 0) {
            $c.LblSummary.Text = ("実行対象: {0} 件（変更可 {1} 件中） / ※選択中にエラー・変更なしが {2} 件あります" -f $readyChecked, $totalReady, $probChecked)
            $c.BtnExec.Enabled = ($readyChecked -gt 0)
        } else {
            $c.LblSummary.Text = ("実行対象: {0} 件（変更可 {1} 件中） — 取込・現像後・RAW・Excel台帳を連動更新" -f $readyChecked, $totalReady)
            $c.BtnExec.Enabled = ($readyChecked -gt 0)
        }
    }

    $ctx.GetOpts = {
        param($c)
        $pIdx = $c.CmbPattern.SelectedIndex
        if ($pIdx -lt 0 -or $pIdx -ge $c.PatternDefs.Count) { $pIdx = 2 }
        $mIdx = $c.CmbMulti.SelectedIndex
        if ($mIdx -lt 0 -or $mIdx -ge $c.MultiDefs.Count) { $mIdx = 0 }
        return @{
            Pattern             = [string]$c.PatternDefs[$pIdx].Value
            MultiPersonMode     = [string]$c.MultiDefs[$mIdx].Mode
            SpecificPersonIndex = [int]$c.MultiDefs[$mIdx].Index
            KeepNumberPrefix    = [bool]$c.ChkKeepNum.Checked
        }
    }

    $ctx.Regenerate = {
        param($c, [bool]$OverwriteEdited)
        $opts = & $c.GetOpts $c
        foreach ($item in $c.Plans) {
            if (-not $OverwriteEdited -and [bool]$item.IsManuallyEdited) { continue }
            $cand = Get-CandidateFolderNameFromPersons `
                -Persons $item.Persons `
                -CurrentLeafName ([string]$item.CurrentLeafName) `
                -Pattern ([string]$opts.Pattern) `
                -MultiPersonMode ([string]$opts.MultiPersonMode) `
                -SpecificPersonIndex ([int]$opts.SpecificPersonIndex) `
                -KeepNumberPrefix ([bool]$opts.KeepNumberPrefix)
            $item.ProposedLeafName = if (-not [string]::IsNullOrEmpty($cand)) { $cand } else { [string]$item.CurrentLeafName }
            if ($OverwriteEdited) { $item.IsManuallyEdited = $false }
        }
        Update-FolderRenamePlansValidation -Plans $c.Plans -ImportDateDir $c.ImportDateDir -RawDateDir $c.RawDateDir -DevDateDir $c.DevDateDir
        if ($OverwriteEdited -or ($c.IsSingleMode -and $c.Plans.Count -eq 1)) {
            foreach ($item in $c.Plans) { $item.IsSelected = ($item.Status -eq "Ready") }
        }
        & $c.RefreshGrid $c $false
    }

    foreach ($ctrl in @($dlg, $cmbPattern, $cmbMulti, $chkKeepNum, $btnReapply, $btnSelReady, $btnUnselAll, $dgv, $btnExec)) {
        $ctrl.Tag = $ctx
    }

    $onOptChanged = {
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c -or [bool]$c.IsBinding) { return }
        & $c.Regenerate $c $false
    }
    $cmbPattern.Add_SelectedIndexChanged($onOptChanged)
    $cmbMulti.Add_SelectedIndexChanged($onOptChanged)
    $chkKeepNum.Add_CheckedChanged($onOptChanged)

    $btnReapply.Add_Click({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c) { return }
        & $c.Regenerate $c $true
    })

    $btnSelReady.Add_Click({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c) { return }
        Update-FolderRenamePlansValidation -Plans $c.Plans -ImportDateDir $c.ImportDateDir -RawDateDir $c.RawDateDir -DevDateDir $c.DevDateDir
        foreach ($item in $c.Plans) { $item.IsSelected = ($item.Status -eq "Ready") }
        & $c.RefreshGrid $c $false
    })

    $btnUnselAll.Add_Click({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c) { return }
        foreach ($item in $c.Plans) { $item.IsSelected = $false }
        & $c.RefreshGrid $c $false
    })

    $dgv.Add_CurrentCellDirtyStateChanged({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c -or [bool]$c.IsBinding) { return }
        if ($c.Dgv.IsCurrentCellDirty -and $null -ne $c.Dgv.CurrentCell -and $c.Dgv.CurrentCell.ColumnIndex -eq 0) {
            [void]$c.Dgv.CommitEdit([System.Windows.Forms.DataGridViewDataErrorContexts]::Commit)
        }
    })

    $dgv.Add_CellValueChanged({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c -or [bool]$c.IsBinding) { return }
        if ($e.RowIndex -lt 0 -or $e.RowIndex -ge $c.Plans.Count) { return }
        $item = $c.Plans[$e.RowIndex]
        if ($e.ColumnIndex -eq 0) {
            $v = $c.Dgv.Rows[$e.RowIndex].Cells[0].Value
            $item.IsSelected = ($null -ne $v -and [bool]$v)
            & $c.RefreshGrid $c $false
        } elseif ($e.ColumnIndex -eq 3) {
            $v = $c.Dgv.Rows[$e.RowIndex].Cells[3].Value
            $txt = if ($null -ne $v) { ([string]$v).Trim() } else { "" }
            $item.ProposedLeafName = $txt
            $item.IsManuallyEdited = $true
            Update-FolderRenamePlansValidation -Plans $c.Plans -ImportDateDir $c.ImportDateDir -RawDateDir $c.RawDateDir -DevDateDir $c.DevDateDir
            if ($item.Status -eq "Ready") { $item.IsSelected = $true }
            elseif ($item.Status -eq "Unchanged") { $item.IsSelected = $false }
            & $c.RefreshGrid $c $false
        }
    })

    $btnExec.Add_Click({
        param($sender, $e)
        $c = $sender.Tag
        if ($null -eq $c) { return }
        [void]$c.Dgv.EndEdit()
        & $c.RefreshGrid $c $false

        $readyCount = 0
        foreach ($item in $c.Plans) {
            if ([bool]$item.IsSelected -and $item.Status -eq "Ready") { $readyCount++ }
        }
        if ($readyCount -eq 0) {
            [System.Windows.Forms.MessageBox]::Show($c.Form, "実行可能な変更対象が選択されていません。", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }

        $opts = & $c.GetOpts $c
        $saveMp = if ($opts.MultiPersonMode -eq "AllJoined") { "AllJoined" } else { "FirstPerson" }
        $curPrefs = Get-FolderRenamePreferences -Config $c.Config
        Save-FolderRenamePreferences -Config $c.Config -Prefs @{
            Pattern          = [string]$opts.Pattern
            MultiPersonMode  = $saveMp
            KeepNumberPrefix = [bool]$opts.KeepNumberPrefix
            RenameOnSave     = [bool]$curPrefs.RenameOnSave
        }

        $c.BtnExec.Enabled = $false
        $c.BtnCancel.Enabled = $false
        $c.Form.Cursor = [System.Windows.Forms.Cursors]::WaitCursor
        try {
            $c.Result = Invoke-BatchSubFolderRenameThreeRoots `
                -DateName ([string]$c.DateName) `
                -Plans $c.Plans `
                -ImportDateDir ([string]$c.ImportDateDir) `
                -RawDateDir ([string]$c.RawDateDir) `
                -DevDateDir ([string]$c.DevDateDir) `
                -Config $c.Config
            $c.Form.DialogResult = [System.Windows.Forms.DialogResult]::OK
            $c.Form.Close()
        } catch {
            $c.Form.Cursor = [System.Windows.Forms.Cursors]::Default
            $c.BtnExec.Enabled = $true
            $c.BtnCancel.Enabled = $true
            [System.Windows.Forms.MessageBox]::Show($c.Form, ("フォルダ名変更中にエラーが発生しました:`r`n" + $_.Exception.Message), "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        } finally {
            $c.Form.Cursor = [System.Windows.Forms.Cursors]::Default
        }
    })

    & $ctx.RefreshGrid $ctx $true

    $dr = if ($null -ne $Owner) { $dlg.ShowDialog($Owner) } else { $dlg.ShowDialog() }
    $outRes = $ctx.Result
    $dlg.Dispose()
    if ($dr -eq [System.Windows.Forms.DialogResult]::OK) {
        return $outRes
    }
    return $null
}
