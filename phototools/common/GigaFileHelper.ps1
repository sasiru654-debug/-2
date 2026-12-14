#requires -Version 5.1
# ==============================================================================
# GigaFileHelper.ps1 - ギガファイル便ツール連携ブリッジ (UTF-8 BOM / CRLF)
# ==============================================================================

function Resolve-GigaFileScriptPath {
    param([hashtable]$Config = @{})
    if ($null -ne $Config) {
        foreach ($key in @("GigaScriptPath", "GigaFileScriptPath")) {
            if ($Config.ContainsKey($key) -and -not [string]::IsNullOrWhiteSpace([string]$Config[$key])) {
                $p = [string]$Config[$key]
                if (Test-Path -LiteralPath $p) { return $p }
            }
        }
        if ($Config.ContainsKey("RootDir") -and -not [string]::IsNullOrWhiteSpace([string]$Config["RootDir"])) {
            $p2 = Join-Path ([string]$Config["RootDir"]) "gigafile\send_to_gigafile.ps1"
            if (Test-Path -LiteralPath $p2) { return $p2 }
        }
    }
    $commonDir = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) { $PSScriptRoot } else { "D:\PhotoTools\common" }
    $rootDir = Split-Path -Parent $commonDir
    return (Join-Path $rootDir "gigafile\send_to_gigafile.ps1")
}

function Build-GigaFileAutoZipName {
    param(
        [string]$ShootDate = "",
        [string]$EventName = "",
        [object[]]$Persons = @(),
        [string]$FallbackFolder = ""
    )

    $sanitize = {
        param([string]$t)
        if ([string]::IsNullOrWhiteSpace($t)) { return "" }
        return (($t.Trim()) -replace '[\\/:*?"<>|]', '_').Trim()
    }

    $cleanName = {
        param([string]$raw)
        if ([string]::IsNullOrWhiteSpace($raw)) { return "" }
        $n = $raw.Trim()
        $idxHalf = $n.IndexOf('@')
        $idxFull = $n.IndexOf('＠')
        $cut = -1
        if ($idxHalf -ge 0 -and $idxFull -ge 0) { $cut = [Math]::Min($idxHalf, $idxFull) }
        elseif ($idxHalf -ge 0) { $cut = $idxHalf }
        elseif ($idxFull -ge 0) { $cut = $idxFull }
        if ($cut -gt 0) { $n = $n.Substring(0, $cut).Trim() }
        return $n
    }

    $dateStr = ""
    if (-not [string]::IsNullOrWhiteSpace($ShootDate)) {
        $s = $ShootDate.Trim()
        if ($s -match '(\d{4})[-_./年](\d{1,2})[-_./月](\d{1,2})') {
            $dateStr = "{0}_{1:00}_{2:00}" -f $Matches[1], [int]$Matches[2], [int]$Matches[3]
        } elseif ($s -match '(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)') {
            $dateStr = "{0}_{1}_{2}" -f $Matches[1], $Matches[2], $Matches[3]
        } else {
            $dateStr = ($s -replace '[-/.]', '_')
        }
    }
    if ([string]::IsNullOrWhiteSpace($dateStr) -and -not [string]::IsNullOrWhiteSpace($FallbackFolder)) {
        $probe = $FallbackFolder.Trim().TrimEnd('\')
        for ($i = 0; $i -lt 5; $i++) {
            if ([string]::IsNullOrWhiteSpace($probe)) { break }
            $leaf = Split-Path -Leaf $probe
            if ($leaf -match '^(\d{4})[-_.](\d{2})[-_.](\d{2})') {
                $dateStr = "$($Matches[1])_$($Matches[2])_$($Matches[3])"
                break
            } elseif ($leaf -match '^(\d{4})(\d{2})(\d{2})(?:$|[_\-\s])') {
                $dateStr = "$($Matches[1])_$($Matches[2])_$($Matches[3])"
                break
            }
            $parent = Split-Path -Parent $probe
            if ([string]::IsNullOrWhiteSpace($parent) -or $parent -ieq $probe) { break }
            $probe = $parent
        }
    }
    if ([string]::IsNullOrWhiteSpace($dateStr)) {
        $dateStr = (Get-Date).ToString("yyyy_MM_dd")
    }

    $named = New-Object System.Collections.Generic.List[hashtable]
    if ($null -ne $Persons) {
        foreach ($p in $Persons) {
            if ($null -eq $p) { continue }
            $rawN = ""
            $rawC = ""
            if ($p -is [System.Collections.IDictionary]) {
                if ($p.Contains("Name")) { $rawN = [string]$p["Name"] }
                if ($p.Contains("CostumeOrChar")) { $rawC = [string]$p["CostumeOrChar"] }
            } else {
                if ($null -ne $p.PSObject.Properties["Name"]) { $rawN = [string]$p.Name }
                if ($null -ne $p.PSObject.Properties["CostumeOrChar"]) { $rawC = [string]$p.CostumeOrChar }
            }
            $nm = & $sanitize (& $cleanName $rawN)
            if (-not [string]::IsNullOrWhiteSpace($nm)) {
                $named.Add(@{ Name = $nm; CostumeOrChar = (& $sanitize $rawC) })
            }
        }
    }

    $parts = New-Object System.Collections.Generic.List[string]
    $safeDate = & $sanitize $dateStr
    if (-not [string]::IsNullOrWhiteSpace($safeDate)) { [void]$parts.Add($safeDate) }

    $safeEvent = & $sanitize $EventName
    if (-not [string]::IsNullOrWhiteSpace($safeEvent)) { [void]$parts.Add($safeEvent) }

    if ($named.Count -ge 2) {
        $namesArr = @()
        foreach ($np in $named) { $namesArr += [string]$np["Name"] }
        [void]$parts.Add("（" + ($namesArr -join "、") + "）")
    } elseif ($named.Count -eq 1) {
        [void]$parts.Add([string]$named[0]["Name"])
        $ch = [string]$named[0]["CostumeOrChar"]
        if (-not [string]::IsNullOrWhiteSpace($ch)) { [void]$parts.Add($ch) }
    } elseif (-not [string]::IsNullOrWhiteSpace($FallbackFolder)) {
        $leafClean = & $sanitize (Split-Path -Leaf ($FallbackFolder.Trim().TrimEnd('\')))
        if (-not [string]::IsNullOrWhiteSpace($leafClean) -and ($leafClean.Replace('-', '_') -ine $safeDate.Replace('-', '_'))) {
            [void]$parts.Add($leafClean)
        }
    }

    if ($parts.Count -eq 0) { return "PhotoArchive.zip" }
    return ($parts -join "_") + ".zip"
}

function Invoke-GigaFileUploadWithCallback {
    param(
        [string[]]$TargetPaths = @(),
        [string]$TargetFolder = "",
        [string]$RootDir = "",
        [hashtable]$Config = @{},
        [string]$DefaultZipName = ""
    )

    $paths = New-Object System.Collections.Generic.List[string]
    if (-not [string]::IsNullOrWhiteSpace($TargetFolder) -and (Test-Path -LiteralPath $TargetFolder)) {
        $paths.Add($TargetFolder)
    }
    if ($null -ne $TargetPaths) {
        foreach ($tp in $TargetPaths) {
            if (-not [string]::IsNullOrWhiteSpace($tp) -and (Test-Path -LiteralPath $tp) -and -not $paths.Contains($tp)) {
                $paths.Add($tp)
            }
        }
    }
    if ($paths.Count -eq 0) {
        throw "アップロード対象のファイルまたはフォルダが見つかりません。"
    }

    $cfg = if ($null -ne $Config) { $Config.Clone() } else { @{} }
    if (-not [string]::IsNullOrWhiteSpace($RootDir) -and -not $cfg.ContainsKey("RootDir")) {
        $cfg["RootDir"] = $RootDir
    }
    $gigaScript = Resolve-GigaFileScriptPath -Config $cfg
    if (-not (Test-Path -LiteralPath $gigaScript)) {
        throw "ギガファイル便スクリプトが見つかりません: $gigaScript"
    }

    $callbackFile = Join-Path ([System.IO.Path]::GetTempPath()) ("GigaCallback_" + [Guid]::NewGuid().ToString("N") + ".json")

    try {
        $argList = @(
            "-NoProfile",
            "-STA",
            "-ExecutionPolicy", "Bypass",
            "-WindowStyle", "Hidden",
            "-File", "`"$gigaScript`"",
            "-CallbackResultFile", "`"$callbackFile`""
        )
        if (-not [string]::IsNullOrWhiteSpace($DefaultZipName)) {
            $argList += @("-DefaultZipName", "`"$DefaultZipName`"")
        }
        foreach ($p in $paths) {
            $argList += "`"$p`""
        }

        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = "powershell.exe"
        $psi.Arguments = ($argList -join " ")
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
        $gigaProc = [System.Diagnostics.Process]::Start($psi)
        if ($null -ne $gigaProc) {
            $gigaProc.WaitForExit()
        }

        if (Test-Path -LiteralPath $callbackFile) {
            $jsonRaw = [System.IO.File]::ReadAllText($callbackFile, [System.Text.Encoding]::UTF8)
            if (-not [string]::IsNullOrWhiteSpace($jsonRaw)) {
                $obj = $jsonRaw | ConvertFrom-Json
                $getField = {
                    param([object]$O, [string[]]$Names, [string]$Def = "")
                    foreach ($n in $Names) {
                        $prop = $O.PSObject.Properties[$n]
                        if ($null -ne $prop -and $null -ne $prop.Value) { return [string]$prop.Value }
                    }
                    return $Def
                }
                $u = & $getField $obj @("Url", "url")
                $d = & $getField $obj @("DelKey", "delkey")
                $pw = & $getField $obj @("Password", "password")
                $lt = & $getField $obj @("LifetimeDays", "lifetime") "0"
                $exp = & $getField $obj @("ExpiryDate", "expiryDate", "GigaFileExpiry")
                $ltInt = 0
                [void][int]::TryParse($lt, [ref]$ltInt)
                if ([string]::IsNullOrWhiteSpace($exp) -and $ltInt -gt 0) {
                    $exp = (Get-Date).AddDays($ltInt).ToString("yyyy/MM/dd") + "まで"
                }
                return @{
                    Success      = (-not [string]::IsNullOrWhiteSpace($u))
                    Url          = $u
                    DelKey       = $d
                    Password     = $pw
                    LifetimeDays = $ltInt
                    ExpiryDate   = $exp
                }
            }
        }

        return @{
            Success      = $false
            Url          = ""
            DelKey       = ""
            Password     = ""
            LifetimeDays = 0
            ExpiryDate   = ""
        }
    } finally {
        if (Test-Path -LiteralPath $callbackFile) {
            Remove-Item -LiteralPath $callbackFile -Force -ErrorAction SilentlyContinue
        }
    }
}

function Invoke-GigaFileUploadForFolder {
    param(
        [Parameter(Mandatory = $true)]
        [string]$TargetFolder,
        [hashtable]$Config = @{},
        [string]$DefaultZipName = ""
    )
    return Invoke-GigaFileUploadWithCallback -TargetFolder $TargetFolder -Config $Config -DefaultZipName $DefaultZipName
}
