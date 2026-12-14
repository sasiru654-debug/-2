#requires -Version 5.1
# ==============================================================================
# send_to_gigafile.ps1 - ギガファイル便 自動アップロードツール (子フォルダ一括URLリスト出力対応)
# ==============================================================================
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$CallbackResultFile = "",
    [string]$DefaultZipName = "",
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$RemainingPaths
)

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$ErrorActionPreference = "Stop"

# ==================================================
# パス・ディレクトリ定義
# ==================================================
$BaseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$HistoryDir = Join-Path $BaseDir "履歴"
$ErrorLogDir = Join-Path $BaseDir "エラーログ"
$ProcessLogPath = Join-Path $BaseDir "process_log.txt"

foreach ($dir in @($HistoryDir, $ErrorLogDir)) {
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

# ==================================================
# ログ出力関数
# ==================================================
function Write-ProcessLog {
    param(
        [string]$Message,
        [string]$Level = "INFO"
    )
    $ts = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss.fff")
    $line = "[$ts] [$Level] $Message"
    try {
        $isNew = -not (Test-Path -LiteralPath $ProcessLogPath)
        $enc = New-Object System.Text.UTF8Encoding($isNew)
        [System.IO.File]::AppendAllText($ProcessLogPath, $line + "`r`n", $enc)
    } catch {}
}

function Write-NewErrorReport {
    param(
        [System.Management.Automation.ErrorRecord]$ErrorRecord,
        [string]$ConditionText,
        [string[]]$TargetPaths
    )
    $tsFile = (Get-Date).ToString("yyyyMMdd_HHmmss")
    $tsDisp = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
    $errFile = Join-Path $ErrorLogDir "error_log_$tsFile.txt"

    $lineNum = if ($ErrorRecord.InvocationInfo) { $ErrorRecord.InvocationInfo.ScriptLineNumber } else { "不明" }
    $lineCode = if ($ErrorRecord.InvocationInfo) { $ErrorRecord.InvocationInfo.Line.Trim() } else { "不明" }
    $errMsg = $ErrorRecord.Exception.Message
    $stack = $ErrorRecord.ScriptStackTrace

    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("==================================================")
    [void]$sb.AppendLine("ギガファイル便 自動アップロードツール エラーレポート")
    [void]$sb.AppendLine("==================================================")
    [void]$sb.AppendLine("発生日時      : $tsDisp")
    [void]$sb.AppendLine("発生行番号    : $lineNum 行目")
    [void]$sb.AppendLine("エラー内容    : $errMsg")
    [void]$sb.AppendLine("該当コード    : $lineCode")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("【実行条件・対象情報】")
    [void]$sb.AppendLine($ConditionText)
    [void]$sb.AppendLine("対象パス: " + ($TargetPaths -join ", "))
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("【スタックトレース】")
    [void]$sb.AppendLine($stack)
    [void]$sb.AppendLine("==================================================")

    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText($errFile, $sb.ToString(), $utf8Bom)
    Write-ProcessLog "単独エラーログを新規作成しました: $errFile" "ERROR"
    return $errFile
}

# ==================================================
# 引数受け取り・事前検証
# ==================================================
$rawCandidates = @()
if ($null -ne $RemainingPaths -and $RemainingPaths.Count -gt 0) {
    $rawCandidates += $RemainingPaths
}
if ($null -ne $args -and $args.Count -gt 0) {
    $rawCandidates += $args
}

$InputPaths = @($rawCandidates | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
Write-ProcessLog "=================================================="
Write-ProcessLog "GUIツール起動 (指定パス数: $($InputPaths.Count) 件)"
if (-not [string]::IsNullOrWhiteSpace($CallbackResultFile)) {
    Write-ProcessLog "コールバック結果出力先指定あり: $CallbackResultFile"
}
if ($InputPaths.Count -gt 0) {
    Write-ProcessLog ("指定パス: " + ($InputPaths -join " | "))
}

if ($InputPaths.Count -eq 0) {
    Write-ProcessLog "対象ファイルまたはフォルダが指定されていません。" "ERROR"
    [System.Windows.Forms.MessageBox]::Show(
        "アップロードするファイルまたはフォルダを右クリックし、「送る」＞「ギガファイル便に送る」から起動してください。",
        "ギガファイル便 自動アップロードツール",
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Warning
    ) | Out-Null
    exit 1
}

$ValidPaths = @()
foreach ($p in $InputPaths) {
    $cleanP = $p.Trim().Trim('"')
    if (Test-Path -LiteralPath $cleanP) {
        $ValidPaths += (Get-Item -LiteralPath $cleanP).FullName
    } else {
        Write-ProcessLog "指定されたパスが存在しません: $cleanP" "ERROR"
    }
}

if ($ValidPaths.Count -eq 0) {
    [System.Windows.Forms.MessageBox]::Show(
        "指定されたファイルまたはフォルダが見つかりませんでした。",
        "エラー",
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Error
    ) | Out-Null
    exit 1
}

# ==================================================
# 自動命名ZIP生成ロジック（写真情報.txt / フォルダ名連動）
# ==================================================
function Repair-PhotoInfoXFormatIfNeeded {
    param([string]$FilePath)
    if ([string]::IsNullOrWhiteSpace($FilePath) -or -not (Test-Path -LiteralPath $FilePath)) { return }
    try {
        $raw = [System.IO.File]::ReadAllText($FilePath, [System.Text.Encoding]::UTF8)
        if ([string]::IsNullOrWhiteSpace($raw) -or -not $raw.Contains("【")) { return }
        $lines = $raw -split "`r?`n"
        $outLines = New-Object System.Collections.ArrayList
        $changed = $false
        for ($i = 0; $i -lt $lines.Length; $i++) {
            $ln = $lines[$i]
            $tr = $ln.Trim()
            if ($tr.StartsWith("【X】")) {
                $val = $tr.Substring(3).Trim()
                $nextIsXUrl = (($i + 1) -lt $lines.Length) -and ($lines[$i + 1].Trim().StartsWith("【X_URL】"))
                if ($val -match '(?i)(?:https?://)?(?:x\.com|twitter\.com)/([A-Za-z0-9_]+)') {
                    $acc = "@" + $Matches[1]
                    $url = "https://x.com/" + $Matches[1]
                    [void]$outLines.Add("【X】$acc")
                    if ($nextIsXUrl) {
                        $i++
                    }
                    [void]$outLines.Add("【X_URL】$url")
                    $changed = $true
                    continue
                } elseif (-not $nextIsXUrl) {
                    $acc = if ([string]::IsNullOrWhiteSpace($val)) { "" } else { "@" + $val.TrimStart('@', '＠') }
                    $url = if ([string]::IsNullOrWhiteSpace($acc)) { "" } else { "https://x.com/" + $acc.TrimStart('@') }
                    [void]$outLines.Add("【X】$acc")
                    [void]$outLines.Add("【X_URL】$url")
                    $changed = $true
                    continue
                }
            }
            [void]$outLines.Add($ln)
        }
        if ($changed) {
            $updated = ($outLines -join "`r`n")
            [System.IO.File]::WriteAllText($FilePath, $updated, (New-Object System.Text.UTF8Encoding($true)))
        }
    } catch {}
}

function ConvertTo-SafeZipSegment {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return "" }
    $s = $Text.Trim()
    $s = $s -replace '[\\/:*?"<>|]', '_'
    return $s.Trim()
}

function ConvertTo-CleanZipModelName {
    param([string]$RawName)
    if ([string]::IsNullOrWhiteSpace($RawName)) { return "" }
    $n = $RawName.Trim()
    $idxHalf = $n.IndexOf('@')
    $idxFull = $n.IndexOf('＠')
    $cut = -1
    if ($idxHalf -ge 0 -and $idxFull -ge 0) { $cut = [Math]::Min($idxHalf, $idxFull) }
    elseif ($idxHalf -ge 0) { $cut = $idxHalf }
    elseif ($idxFull -ge 0) { $cut = $idxFull }
    if ($cut -gt 0) { $n = $n.Substring(0, $cut).Trim() }
    return $n
}

function Normalize-ZipShootDate {
    param([string]$RawDate)
    if ([string]::IsNullOrWhiteSpace($RawDate)) { return "" }
    $s = $RawDate.Trim()
    if ($s -match '(\d{4})[-_./年](\d{1,2})[-_./月](\d{1,2})') {
        return ("{0}_{1:00}_{2:00}" -f $Matches[1], [int]$Matches[2], [int]$Matches[3])
    }
    if ($s -match '(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)') {
        return ("{0}_{1}_{2}" -f $Matches[1], $Matches[2], $Matches[3])
    }
    return ($s -replace '[-/.]', '_')
}

function Resolve-SceneEventNameForZip {
    param([string]$StartFolder)
    if ([string]::IsNullOrWhiteSpace($StartFolder)) { return "" }
    $curr = $StartFolder.Trim().TrimEnd('\')
    for ($i = 0; $i -lt 4; $i++) {
        if ([string]::IsNullOrWhiteSpace($curr)) { break }
        $scPath = Join-Path $curr "scene.txt"
        if (Test-Path -LiteralPath $scPath) {
            try {
                $raw = [System.IO.File]::ReadAllText($scPath, [System.Text.Encoding]::UTF8)
                foreach ($line in ($raw -split "`r?`n")) {
                    $trim = $line.Trim().TrimStart([char]0xFEFF)
                    if ($trim.StartsWith("【催事・場所名】") -or $trim.StartsWith("【イベント・場所】") -or $trim.StartsWith("【イベント名】") -or $trim.StartsWith("【催事名】") -or $trim.StartsWith("【スタジオ名】") -or $trim.StartsWith("【併せ名】") -or $trim.StartsWith("【場所】")) {
                        $colonIdx = $trim.IndexOf('】')
                        if ($colonIdx -ge 0) {
                            $v = $trim.Substring($colonIdx + 1).Trim()
                            if (-not [string]::IsNullOrWhiteSpace($v)) { return $v }
                        }
                    }
                }
            } catch {}
        }
        $parent = Split-Path -Parent $curr
        if ([string]::IsNullOrWhiteSpace($parent) -or $parent -ieq $curr) { break }
        $curr = $parent
    }
    return ""
}

function Get-AutoZipSuggestedName {
    param([string]$TargetPath)
    if ([string]::IsNullOrWhiteSpace($TargetPath)) { return "PhotoArchive.zip" }
    $item = Get-Item -LiteralPath $TargetPath
    $folderPath = if ($item.PSIsContainer) { $item.FullName } else { $item.DirectoryName }

    $infoTxtPath = ""
    $curr = $folderPath
    for ($i = 0; $i -lt 3; $i++) {
        if ([string]::IsNullOrWhiteSpace($curr)) { break }
        foreach ($fn in @("写真情報.txt", "info.txt")) {
            $candidate = Join-Path $curr $fn
            if (Test-Path -LiteralPath $candidate) {
                $infoTxtPath = $candidate
                break
            }
        }
        if (-not [string]::IsNullOrWhiteSpace($infoTxtPath)) { break }
        $parent = Split-Path -Parent $curr
        if ([string]::IsNullOrWhiteSpace($parent) -or $parent -ieq $curr) { break }
        $curr = $parent
    }

    $dateStr = ""
    $eventName = ""
    $headerCostume = ""
    $persons = New-Object System.Collections.Generic.List[hashtable]
    $curPerson = $null

    if (-not [string]::IsNullOrWhiteSpace($infoTxtPath)) {
        try {
            Repair-PhotoInfoXFormatIfNeeded -FilePath $infoTxtPath
            $raw = [System.IO.File]::ReadAllText($infoTxtPath, [System.Text.Encoding]::UTF8)
            foreach ($line in ($raw -split "`r?`n")) {
                $trim = $line.Trim().TrimStart([char]0xFEFF)
                if ($trim.Length -ge 5 -and $trim.Trim('-') -eq "") {
                    if ($null -ne $curPerson) {
                        $persons.Add($curPerson)
                        $curPerson = $null
                    }
                    continue
                }
                if (-not $trim.StartsWith("【")) { continue }
                $closeIdx = $trim.IndexOf('】')
                if ($closeIdx -le 0) { continue }
                $tag = $trim.Substring(0, $closeIdx + 1)
                $val = $trim.Substring($closeIdx + 1).Trim()

                switch ($tag) {
                    { $_ -in @("【撮影日】", "【日付】") } {
                        if (-not [string]::IsNullOrWhiteSpace($val)) { $dateStr = Normalize-ZipShootDate -RawDate $val }
                    }
                    { $_ -in @("【イベント・場所】", "【イベント名】", "【催事・場所名】", "【催事名】", "【スタジオ名】", "【併せ名】", "【場所】") } {
                        if (-not [string]::IsNullOrWhiteSpace($val)) { $eventName = $val }
                    }
                    { $_ -in @("【名前】", "【モデル名】") } {
                        if ($null -ne $curPerson) { $persons.Add($curPerson) }
                        $curPerson = @{
                            Name          = (ConvertTo-CleanZipModelName -RawName $val)
                            CostumeOrChar = ""
                        }
                    }
                    { $_ -in @("【衣装・キャラ】", "【衣装名ORキャラ名】", "【衣装】", "【キャラ名】", "【衣装・キャラクター】") } {
                        if ($null -ne $curPerson) {
                            $curPerson["CostumeOrChar"] = $val
                        } elseif ([string]::IsNullOrWhiteSpace($headerCostume)) {
                            $headerCostume = $val
                        }
                    }
                }
            }
            if ($null -ne $curPerson) { $persons.Add($curPerson) }
        } catch {}
    }

    if ([string]::IsNullOrWhiteSpace($eventName)) {
        $eventName = Resolve-SceneEventNameForZip -StartFolder $folderPath
    }

    if ([string]::IsNullOrWhiteSpace($dateStr)) {
        $probe = $folderPath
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
        if ([string]::IsNullOrWhiteSpace($dateStr)) {
            $dateStr = (Get-Date).ToString("yyyy_MM_dd")
        }
    }

    $namedPersons = New-Object System.Collections.Generic.List[hashtable]
    foreach ($p in $persons) {
        $nm = ConvertTo-SafeZipSegment -Text ([string]$p["Name"])
        if (-not [string]::IsNullOrWhiteSpace($nm)) {
            $cc = ConvertTo-SafeZipSegment -Text ([string]$p["CostumeOrChar"])
            if ([string]::IsNullOrWhiteSpace($cc) -and $namedPersons.Count -eq 0 -and -not [string]::IsNullOrWhiteSpace($headerCostume)) {
                $cc = ConvertTo-SafeZipSegment -Text $headerCostume
            }
            $namedPersons.Add(@{ Name = $nm; CostumeOrChar = $cc })
        }
    }

    $parts = New-Object System.Collections.Generic.List[string]
    $safeDate = ConvertTo-SafeZipSegment -Text $dateStr
    if (-not [string]::IsNullOrWhiteSpace($safeDate)) { [void]$parts.Add($safeDate) }

    $safeEvent = ConvertTo-SafeZipSegment -Text $eventName
    if (-not [string]::IsNullOrWhiteSpace($safeEvent)) { [void]$parts.Add($safeEvent) }

    if ($namedPersons.Count -ge 2) {
        $modelList = @()
        foreach ($np in $namedPersons) { $modelList += [string]$np["Name"] }
        [void]$parts.Add("（" + ($modelList -join "、") + "）")
    } elseif ($namedPersons.Count -eq 1) {
        [void]$parts.Add([string]$namedPersons[0]["Name"])
        $ch = [string]$namedPersons[0]["CostumeOrChar"]
        if (-not [string]::IsNullOrWhiteSpace($ch)) { [void]$parts.Add($ch) }
    } elseif ($item.PSIsContainer) {
        $leafClean = ConvertTo-SafeZipSegment -Text (Split-Path -Leaf $folderPath)
        if (-not [string]::IsNullOrWhiteSpace($leafClean) -and ($leafClean.Replace('-', '_') -ine $safeDate.Replace('-', '_'))) {
            [void]$parts.Add($leafClean)
        }
    } else {
        $fileBase = ConvertTo-SafeZipSegment -Text ([System.IO.Path]::GetFileNameWithoutExtension($item.Name))
        if (-not [string]::IsNullOrWhiteSpace($fileBase)) { [void]$parts.Add($fileBase) }
    }

    if ($parts.Count -eq 0) { return "PhotoArchive.zip" }
    return ($parts -join "_") + ".zip"
}

# ==================================================
# ヘルパー関数（サイズ計算・ZIP圧縮・サーバー通信）
# ==================================================
function Format-FileSize {
    param([long]$Bytes)
    if ($Bytes -ge 1GB) { return "{0:N2} GB" -f ($Bytes / 1GB) }
    if ($Bytes -ge 1MB) { return "{0:N2} MB" -f ($Bytes / 1MB) }
    if ($Bytes -ge 1KB) { return "{0:N2} KB" -f ($Bytes / 1KB) }
    return "$Bytes B"
}

function Add-TreeNodesRecursive {
    param(
        [System.Windows.Forms.TreeNodeCollection]$Nodes,
        [string]$Path,
        [int]$Depth = 0
    )
    $item = Get-Item -LiteralPath $Path
    if ($item.PSIsContainer) {
        $node = New-Object System.Windows.Forms.TreeNode("📁 $($item.Name)")
        $Nodes.Add($node) | Out-Null
        if ($Depth -lt 4) {
            $children = Get-ChildItem -LiteralPath $Path -Force -ErrorAction SilentlyContinue | Sort-Object @{Expression={$_.PSIsContainer};Descending=$true}, Name
            $count = 0
            foreach ($child in $children) {
                $count++
                if ($count -gt 100) {
                    $node.Nodes.Add((New-Object System.Windows.Forms.TreeNode("... (他 $($children.Count - 100) 項目)"))) | Out-Null
                    break
                }
                Add-TreeNodesRecursive -Nodes $node.Nodes -Path $child.FullName -Depth ($Depth + 1)
            }
        }
    } else {
        $sizeStr = Format-FileSize -Bytes $item.Length
        $node = New-Object System.Windows.Forms.TreeNode("📄 $($item.Name) ($sizeStr)")
        $Nodes.Add($node) | Out-Null
    }
}

function Format-ElapsedTime {
    param([TimeSpan]$Elapsed)
    if ($Elapsed.TotalHours -ge 1) {
        return "{0:00}:{1:00}:{2:00}" -f [int][Math]::Floor($Elapsed.TotalHours), $Elapsed.Minutes, $Elapsed.Seconds
    }
    return "{0:00}:{1:00}" -f $Elapsed.Minutes, $Elapsed.Seconds
}

function Collect-ZipEntriesRecursive {
    param(
        [string]$SourceDir,
        [string]$EntryPrefix,
        [System.Collections.ArrayList]$FileEntries,
        [System.Collections.ArrayList]$EmptyDirEntries
    )
    $items = @(Get-ChildItem -LiteralPath $SourceDir -Force -ErrorAction Stop | Sort-Object @{Expression={$_.PSIsContainer};Descending=$false}, Name)
    if ($items.Count -eq 0) {
        $emptyDirEntry = $EntryPrefix.TrimEnd('/') + "/"
        [void]$EmptyDirEntries.Add($emptyDirEntry)
        return
    }
    foreach ($it in $items) {
        $entryName = "$EntryPrefix/$($it.Name)"
        if ($it.PSIsContainer) {
            Collect-ZipEntriesRecursive -SourceDir $it.FullName -EntryPrefix $entryName -FileEntries $FileEntries -EmptyDirEntries $EmptyDirEntries
        } else {
            [void]$FileEntries.Add([PSCustomObject]@{
                SourcePath = $it.FullName
                EntryName  = $entryName
                ShortName  = $it.Name
                Length     = [long]$it.Length
            })
        }
    }
}

function Create-ArchiveFromPaths {
    param(
        [string[]]$Paths,
        [string]$DestZipPath,
        [scriptblock]$OnStatus,
        [scriptblock]$OnLog
    )
    if (Test-Path -LiteralPath $DestZipPath) {
        Remove-Item -LiteralPath $DestZipPath -Force
    }

    if ($OnStatus) { & $OnStatus "対象ファイルをスキャン中..." 1 }

    $fileEntries = New-Object System.Collections.ArrayList
    $emptyDirEntries = New-Object System.Collections.ArrayList
    $usedRootNames = @{}

    foreach ($p in $Paths) {
        $item = Get-Item -LiteralPath $p
        $baseName = $item.Name
        $entryRoot = $baseName
        $idx = 2
        while ($usedRootNames.ContainsKey($entryRoot)) {
            if ($item.PSIsContainer) {
                $entryRoot = "${baseName}_$idx"
            } else {
                $stem = [System.IO.Path]::GetFileNameWithoutExtension($baseName)
                $ext = [System.IO.Path]::GetExtension($baseName)
                $entryRoot = "${stem}_$idx$ext"
            }
            $idx++
        }
        $usedRootNames[$entryRoot] = $true

        if ($item.PSIsContainer) {
            Collect-ZipEntriesRecursive -SourceDir $item.FullName -EntryPrefix $entryRoot -FileEntries $fileEntries -EmptyDirEntries $emptyDirEntries
        } else {
            [void]$fileEntries.Add([PSCustomObject]@{
                SourcePath = $item.FullName
                EntryName  = $entryRoot
                ShortName  = $item.Name
                Length     = [long]$item.Length
            })
        }
    }

    $totalFiles = $fileEntries.Count
    [long]$totalBytes = 0
    foreach ($fe in $fileEntries) { $totalBytes += [long]$fe.Length }
    $zipFileNameOnly = [System.IO.Path]::GetFileName($DestZipPath)

    if ($OnLog) {
        & $OnLog ("ZIP作成開始: {0}（対象 {1}ファイル / 合計 {2}）" -f $zipFileNameOnly, $totalFiles, (Format-FileSize -Bytes $totalBytes))
    }
    if ($OnStatus) {
        & $OnStatus ("ZIP作成中: 0/{0} 件 (0%) | 0 B / {1}" -f $totalFiles, (Format-FileSize -Bytes $totalBytes)) 0
    }

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    [long]$processedBytes = 0
    $lastUiMs = -1000
    $lastLogBucket = 0
    $buffer = New-Object byte[] 262144 # 256 KB

    $fs = [System.IO.File]::Open($DestZipPath, [System.IO.FileMode]::Create)
    try {
        $archive = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create, $false, [System.Text.Encoding]::UTF8)
        try {
            foreach ($emptyDir in $emptyDirEntries) {
                $archive.CreateEntry($emptyDir) | Out-Null
            }

            for ($i = 0; $i -lt $totalFiles; $i++) {
                $fe = $fileEntries[$i]
                $entry = $archive.CreateEntry($fe.EntryName, [System.IO.Compression.CompressionLevel]::Optimal)
                try { $entry.LastWriteTime = [System.IO.File]::GetLastWriteTime($fe.SourcePath) } catch { }

                $entryStream = $entry.Open()
                try {
                    $srcStream = [System.IO.File]::Open($fe.SourcePath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                    try {
                        while ($true) {
                            $readCount = $srcStream.Read($buffer, 0, $buffer.Length)
                            if ($readCount -le 0) { break }
                            $entryStream.Write($buffer, 0, $readCount)
                            $processedBytes += $readCount

                            $nowMs = $sw.ElapsedMilliseconds
                            if (($nowMs - $lastUiMs) -ge 90) {
                                $lastUiMs = $nowMs
                                $pct = if ($totalBytes -gt 0) { [int][Math]::Min(99, [Math]::Floor(($processedBytes * 100.0) / $totalBytes)) } else { [int][Math]::Floor((($i + 1) * 100.0) / [Math]::Max(1, $totalFiles)) }
                                $speedStr = if ($sw.Elapsed.TotalSeconds -ge 0.3) { "{0:N1} MB/s" -f (($processedBytes / 1MB) / $sw.Elapsed.TotalSeconds) } else { "-- MB/s" }
                                $elStr = Format-ElapsedTime -Elapsed $sw.Elapsed
                                if ($OnStatus) {
                                    & $OnStatus ("ZIP作成中: {0}/{1} 件 ({2}%) | {3} / {4} ({5}) | 経過 {6} | {7}" -f ($i + 1), $totalFiles, $pct, (Format-FileSize -Bytes $processedBytes), (Format-FileSize -Bytes $totalBytes), $speedStr, $elStr, $fe.ShortName) $pct
                                }
                                $bucket = [int][Math]::Floor($pct / 20)
                                if ($bucket -gt $lastLogBucket -and $bucket -ge 1 -and $bucket -le 4) {
                                    $lastLogBucket = $bucket
                                    if ($OnLog) {
                                        & $OnLog ("ZIP圧縮進捗: {0}%（{1}/{2}件 / {3} / {4} / 経過 {5}）" -f $pct, ($i + 1), $totalFiles, (Format-FileSize -Bytes $processedBytes), (Format-FileSize -Bytes $totalBytes), $elStr)
                                    }
                                }
                            }
                        }
                    } finally {
                        $srcStream.Dispose()
                    }
                } finally {
                    $entryStream.Dispose()
                }

                $doneCount = $i + 1
                $afterMs = $sw.ElapsedMilliseconds
                if (($afterMs - $lastUiMs) -ge 90 -or $doneCount -eq $totalFiles) {
                    $lastUiMs = $afterMs
                    $pctDone = if ($totalBytes -gt 0) { [int][Math]::Min(100, [Math]::Floor(($processedBytes * 100.0) / $totalBytes)) } else { [int][Math]::Floor(($doneCount * 100.0) / [Math]::Max(1, $totalFiles)) }
                    $speedStr = if ($sw.Elapsed.TotalSeconds -ge 0.3) { "{0:N1} MB/s" -f (($processedBytes / 1MB) / $sw.Elapsed.TotalSeconds) } else { "-- MB/s" }
                    $elStr = Format-ElapsedTime -Elapsed $sw.Elapsed
                    if ($OnStatus) {
                        & $OnStatus ("ZIP作成中: {0}/{1} 件 ({2}%) | {3} / {4} ({5}) | 経過 {6} | {7}" -f $doneCount, $totalFiles, $pctDone, (Format-FileSize -Bytes $processedBytes), (Format-FileSize -Bytes $totalBytes), $speedStr, $elStr, $fe.ShortName) $pctDone
                    }
                }
            }
        } finally {
            $archive.Dispose()
        }
    } finally {
        $fs.Dispose()
    }

    $sw.Stop()
    [long]$finalZipBytes = 0
    try { $finalZipBytes = (Get-Item -LiteralPath $DestZipPath).Length } catch { }
    $summary = "ZIP作成完了: {0}（{1}ファイル / 元 {2} → ZIP {3} / 所要 {4}）" -f $zipFileNameOnly, $totalFiles, (Format-FileSize -Bytes $totalBytes), (Format-FileSize -Bytes $finalZipBytes), (Format-ElapsedTime -Elapsed $sw.Elapsed)
    if ($OnStatus) { & $OnStatus $summary 100 }
    if ($OnLog) { & $OnLog $summary }
}

function Get-GigaFileServer {
    param([string]$CookiePath)
    $curlArgs = @(
        "-s", "-L",
        "-c", $CookiePath,
        "-b", $CookiePath,
        "-A", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
        "https://gigafile.nu/"
    )
    $raw = & curl.exe @curlArgs
    $html = ($raw -join "`n")
    $m = [regex]::Match($html, 'var\s+server\s*=\s*"([^"]+)"')
    if (-not $m.Success) {
        $m = [regex]::Match($html, '([0-9]+\.gigafile\.nu)')
    }
    if (-not $m.Success) {
        throw "ギガファイル便のアップロードサーバー名を取得できませんでした。"
    }
    $server = $m.Groups[1].Value
    $subArgs = @(
        "-s", "-L",
        "-c", $CookiePath,
        "-b", $CookiePath,
        "-A", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
        "https://$server/"
    )
    & curl.exe @subArgs | Out-Null
    return $server
}

function Send-FileChunked {
    param(
        [string]$FilePath,
        [string]$Server,
        [int]$LifetimeDays,
        [string]$CookiePath,
        [string]$WorkDir,
        [scriptblock]$OnProgress
    )
    $fileInfo = Get-Item -LiteralPath $FilePath
    $fileName = $fileInfo.Name
    $totalSize = $fileInfo.Length
    if ($totalSize -le 0) {
        throw "ファイルサイズが 0 バイトのためアップロードできません: $fileName"
    }

    $chunkSize = 50MB
    $totalChunks = [int][Math]::Ceiling($totalSize / $chunkSize)
    $uploadId = [Guid]::NewGuid().ToString("N")
    $uploadUrl = "https://$Server/upload_chunk.php"

    Write-ProcessLog "アップロード準備: $fileName ($(Format-FileSize $totalSize)) / チャンク数: $totalChunks"

    $finalJson = $null
    $fs = [System.IO.File]::OpenRead($FilePath)
    try {
        $buffer = New-Object byte[] $chunkSize
        for ($chunkIdx = 0; $chunkIdx -lt $totalChunks; $chunkIdx++) {
            $bytesRead = $fs.Read($buffer, 0, $chunkSize)
            $chunkFile = Join-Path $WorkDir ("chunk_" + $uploadId + "_" + $chunkIdx + ".bin")

            $cfs = [System.IO.File]::Open($chunkFile, [System.IO.FileMode]::Create)
            try {
                $cfs.Write($buffer, 0, $bytesRead)
            } finally {
                $cfs.Dispose()
            }

            try {
                $pct = [int]((($chunkIdx + 1) / $totalChunks) * 100)
                if ($OnProgress) {
                    & $OnProgress ($chunkIdx + 1) $totalChunks $pct
                }
                Write-ProcessLog "チャンク送信中: $($chunkIdx + 1) / $totalChunks ($pct%)"

                $safeFieldName = $fileName -replace '[";\r\n]', '_'
                $curlArgs = @(
                    "-s", "-S",
                    "-c", $CookiePath,
                    "-b", $CookiePath,
                    "-H", "Referer: https://$Server/",
                    "-H", "Origin: https://$Server",
                    "-A", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
                    "-F", "id=$uploadId",
                    "-F", "name=$safeFieldName",
                    "-F", "chunk=$chunkIdx",
                    "-F", "chunks=$totalChunks",
                    "-F", "lifetime=$LifetimeDays",
                    "-F", "file=@`"$chunkFile`";filename=`"$safeFieldName`"",
                    $uploadUrl
                )
                $resRaw = & curl.exe @curlArgs
                $resText = ($resRaw -join "").Trim()
                if ([string]::IsNullOrWhiteSpace($resText)) {
                    throw "チャンク $($chunkIdx + 1) のサーバー応答が空でした。"
                }
                $json = $resText | ConvertFrom-Json
                if ($null -ne $json.status -and [int]$json.status -ne 0) {
                    throw "サーバーエラー (status=$($json.status)): $resText"
                }
                if ($chunkIdx -eq ($totalChunks - 1)) {
                    $finalJson = $json
                }
            } finally {
                if (Test-Path -LiteralPath $chunkFile) {
                    Remove-Item -LiteralPath $chunkFile -Force -ErrorAction SilentlyContinue
                }
            }
        }
    } finally {
        $fs.Dispose()
    }

    if ($null -eq $finalJson -or [string]::IsNullOrWhiteSpace($finalJson.url)) {
        throw "アップロード完了後のURLを取得できませんでした。"
    }

    $issuedUrl = [string]$finalJson.url
    $issuedDelKey = if ($null -ne $finalJson.delkey) { [string]$finalJson.delkey } else { "（取得なし）" }
    $fileId = ($issuedUrl -split "/")[-1]

    Write-ProcessLog "全チャンク送信完了・URL発行成功: $issuedUrl (削除キー: $issuedDelKey)"

    return [PSCustomObject]@{
        Url = $issuedUrl
        DelKey = $issuedDelKey
        FileId = $fileId
        FileName = $fileName
    }
}

function Set-GigaFileDownloadPassword {
    param(
        [string]$Server,
        [string]$FileId,
        [string]$Password,
        [string]$CookiePath
    )
    if ([string]::IsNullOrWhiteSpace($Password)) { return }
    $setPassUrl = "https://$Server/set_password.php"
    $curlArgs = @(
        "-s", "-S",
        "-c", $CookiePath,
        "-b", $CookiePath,
        "-H", "Referer: https://$Server/",
        "-H", "Origin: https://$Server",
        "-A", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
        "--data-urlencode", "file=$FileId",
        "--data-urlencode", "password=$Password",
        $setPassUrl
    )
    $res = (& curl.exe @curlArgs) -join ""
    Write-ProcessLog "DLパスワード設定完了 (fileId=$FileId, 応答=$res)"
}

# ==================================================
# GUI構築（確定・固定ベースラインレイアウト - かぶり完全解消＆子フォルダ一括対応）
# ==================================================
$Form = New-Object System.Windows.Forms.Form
$Form.Text = "ギガファイル便 自動アップロードツール"
$Form.Size = New-Object System.Drawing.Size(720, 840)
$Form.MinimumSize = New-Object System.Drawing.Size(680, 790)
$Form.StartPosition = "CenterScreen"
$Form.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5)
$Form.BackColor = [System.Drawing.Color]::FromArgb(246, 248, 250)
try {
    $gigaIco = Join-Path (Split-Path -Parent $BaseDir) "icons\gigafile.ico"
    if (Test-Path -LiteralPath $gigaIco) { $Form.Icon = New-Object System.Drawing.Icon($gigaIco) }
} catch {}

$MarginX = 16
$ContentW = 672

# --- 第1段：対象ファイル・フォルダ ツリー表示エリア ---
$GrpTarget = New-Object System.Windows.Forms.GroupBox
$GrpTarget.Text = "1. アップロード対象（選択されたファイル・フォルダ構成）"
$GrpTarget.Location = New-Object System.Drawing.Point($MarginX, 12)
$GrpTarget.Size = New-Object System.Drawing.Size($ContentW, 185)
$GrpTarget.Anchor = "Top,Left,Right"
$Form.Controls.Add($GrpTarget)

$TreeView = New-Object System.Windows.Forms.TreeView
$TreeView.Location = New-Object System.Drawing.Point(12, 24)
$TreeView.Size = New-Object System.Drawing.Size(($ContentW - 24), 148)
$TreeView.Anchor = "Top,Bottom,Left,Right"
$TreeView.BorderStyle = "FixedSingle"
$GrpTarget.Controls.Add($TreeView)

foreach ($vp in $ValidPaths) {
    Add-TreeNodesRecursive -Nodes $TreeView.Nodes -Path $vp
}
if ($TreeView.Nodes.Count -le 5) {
    $TreeView.ExpandAll()
}

# --- 第2段：アップロード設定エリア（かぶり解消・高さ拡張・子フォルダ一括＆送付済みチェックボックス） ---
$GrpConfig = New-Object System.Windows.Forms.GroupBox
$GrpConfig.Text = "2. アップロード設定（フォルダや複数選択時は自動で1つのZIPにまとめて送信します）"
$GrpConfig.Location = New-Object System.Drawing.Point($MarginX, 205)
$GrpConfig.Size = New-Object System.Drawing.Size($ContentW, 172)
$GrpConfig.Anchor = "Top,Left,Right"
$Form.Controls.Add($GrpConfig)

$LblDays = New-Object System.Windows.Forms.Label
$LblDays.Text = "保持期限："
$LblDays.Location = New-Object System.Drawing.Point(14, 28)
$LblDays.AutoSize = $true
$GrpConfig.Controls.Add($LblDays)

$CmbDays = New-Object System.Windows.Forms.ComboBox
$CmbDays.Location = New-Object System.Drawing.Point(90, 24)
$CmbDays.Size = New-Object System.Drawing.Size(100, 26)
$CmbDays.DropDownStyle = "DropDownList"
[void]$CmbDays.Items.AddRange(@("3日", "5日", "7日", "14日", "30日", "60日", "100日"))
$CmbDays.SelectedItem = "100日"
$GrpConfig.Controls.Add($CmbDays)

$LblPass = New-Object System.Windows.Forms.Label
$LblPass.Text = "DLパスワード："
$LblPass.Location = New-Object System.Drawing.Point(215, 28)
$LblPass.AutoSize = $true
$GrpConfig.Controls.Add($LblPass)

$TxtPass = New-Object System.Windows.Forms.TextBox
$TxtPass.Location = New-Object System.Drawing.Point(315, 24)
$TxtPass.Size = New-Object System.Drawing.Size(150, 26)
$TxtPass.MaxLength = 32
$GrpConfig.Controls.Add($TxtPass)

$LblCustomName = New-Object System.Windows.Forms.Label
$LblCustomName.Text = "出力ファイル名（任意）："
$LblCustomName.Location = New-Object System.Drawing.Point(14, 66)
$LblCustomName.AutoSize = $true
$GrpConfig.Controls.Add($LblCustomName)

$TxtCustomFileName = New-Object System.Windows.Forms.TextBox
$TxtCustomFileName.Location = New-Object System.Drawing.Point(165, 62)
$TxtCustomFileName.Size = New-Object System.Drawing.Size(490, 26)
$TxtCustomFileName.MaxLength = 200
$GrpConfig.Controls.Add($TxtCustomFileName)

$ChkBatchSubFolders = New-Object System.Windows.Forms.CheckBox
$ChkBatchSubFolders.Text = "子フォルダごとに個別分割してアップロードし、全URL一覧リストを出力する（日付親フォルダ選択時）"
$ChkBatchSubFolders.Location = New-Object System.Drawing.Point(14, 102)
$ChkBatchSubFolders.AutoSize = $true
$GrpConfig.Controls.Add($ChkBatchSubFolders)

$ChkMarkSent = New-Object System.Windows.Forms.CheckBox
$ChkMarkSent.Text = "アップロード完了時に「送付済み」へ更新する（未チェック時はDMコピーで更新）"
$ChkMarkSent.Location = New-Object System.Drawing.Point(14, 132)
$ChkMarkSent.AutoSize = $true
$ChkMarkSent.Checked = $false
$GrpConfig.Controls.Add($ChkMarkSent)

# 自動命名ZIPの初期設定（明示指定があれば優先）
$suggestedZipName = if (-not [string]::IsNullOrWhiteSpace($DefaultZipName)) {
    $cleanDef = ConvertTo-SafeZipSegment -Text $DefaultZipName
    if ([string]::IsNullOrWhiteSpace($cleanDef)) {
        Get-AutoZipSuggestedName -TargetPath $ValidPaths[0]
    } elseif ($cleanDef.EndsWith(".zip", [System.StringComparison]::OrdinalIgnoreCase)) {
        $cleanDef
    } else {
        $cleanDef + ".zip"
    }
} else {
    Get-AutoZipSuggestedName -TargetPath $ValidPaths[0]
}
$TxtCustomFileName.Text = $suggestedZipName

# --- 第3段：実行ボタン＆プログレスバーエリア ---
$BtnStart = New-Object System.Windows.Forms.Button
$BtnStart.Text = "アップロード開始"
$BtnStart.Location = New-Object System.Drawing.Point($MarginX, 386)
$BtnStart.Size = New-Object System.Drawing.Size(165, 38)
$BtnStart.BackColor = [System.Drawing.Color]::FromArgb(26, 115, 232)
$BtnStart.ForeColor = [System.Drawing.Color]::White
$BtnStart.FlatStyle = "Flat"
$BtnStart.Font = New-Object System.Drawing.Font("Yu Gothic UI", 10, [System.Drawing.FontStyle]::Bold)
$Form.Controls.Add($BtnStart)

$ProgressBar = New-Object System.Windows.Forms.ProgressBar
$ProgressBar.Location = New-Object System.Drawing.Point(192, 386)
$ProgressBar.Size = New-Object System.Drawing.Size(($ContentW - 176), 20)
$ProgressBar.Anchor = "Top,Left,Right"
$ProgressBar.Minimum = 0
$ProgressBar.Maximum = 100
$Form.Controls.Add($ProgressBar)

$LblStatus = New-Object System.Windows.Forms.Label
$LblStatus.Text = "待機中：「アップロード開始」を押してください。"
$LblStatus.Location = New-Object System.Drawing.Point(192, 409)
$LblStatus.Size = New-Object System.Drawing.Size(($ContentW - 176), 20)
$LblStatus.Anchor = "Top,Left,Right"
$LblStatus.AutoEllipsis = $true
$LblStatus.ForeColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
$Form.Controls.Add($LblStatus)

# --- 第4段：リアルタイム処理状況履歴エリア ---
$GrpLog = New-Object System.Windows.Forms.GroupBox
$GrpLog.Text = "3. リアルタイム処理状況"
$GrpLog.Location = New-Object System.Drawing.Point($MarginX, 432)
$GrpLog.Size = New-Object System.Drawing.Size($ContentW, 134)
$GrpLog.Anchor = "Top,Bottom,Left,Right"
$Form.Controls.Add($GrpLog)

$TxtStatusLog = New-Object System.Windows.Forms.TextBox
$TxtStatusLog.Location = New-Object System.Drawing.Point(12, 22)
$TxtStatusLog.Size = New-Object System.Drawing.Size(($ContentW - 24), 106)
$TxtStatusLog.Anchor = "Top,Bottom,Left,Right"
$TxtStatusLog.Multiline = $true
$TxtStatusLog.ReadOnly = $true
$TxtStatusLog.ScrollBars = "Vertical"
$TxtStatusLog.BackColor = [System.Drawing.Color]::White
$TxtStatusLog.Font = New-Object System.Drawing.Font("Consolas", 9)
$GrpLog.Controls.Add($TxtStatusLog)

# --- 第5段：完了結果＆ユーティリティ操作エリア ---
$GrpResult = New-Object System.Windows.Forms.GroupBox
$GrpResult.Text = "4. 発行結果（完了時に履歴メモ帳も自動で開きます）"
$GrpResult.Location = New-Object System.Drawing.Point($MarginX, 574)
$GrpResult.Size = New-Object System.Drawing.Size($ContentW, 102)
$GrpResult.Anchor = "Bottom,Left,Right"
$Form.Controls.Add($GrpResult)

$LblUrl = New-Object System.Windows.Forms.Label
$LblUrl.Text = "共有URL："
$LblUrl.Location = New-Object System.Drawing.Point(12, 28)
$LblUrl.AutoSize = $true
$GrpResult.Controls.Add($LblUrl)

$TxtResultUrl = New-Object System.Windows.Forms.TextBox
$TxtResultUrl.Location = New-Object System.Drawing.Point(82, 24)
$TxtResultUrl.Size = New-Object System.Drawing.Size(376, 26)
$TxtResultUrl.Anchor = "Top,Left,Right"
$TxtResultUrl.ReadOnly = $true
$TxtResultUrl.BackColor = [System.Drawing.Color]::White
$GrpResult.Controls.Add($TxtResultUrl)

$BtnCopyUrl = New-Object System.Windows.Forms.Button
$BtnCopyUrl.Text = "URLコピー"
$BtnCopyUrl.Location = New-Object System.Drawing.Point(466, 23)
$BtnCopyUrl.Size = New-Object System.Drawing.Size(92, 27)
$BtnCopyUrl.Anchor = "Top,Right"
$BtnCopyUrl.Enabled = $false
$GrpResult.Controls.Add($BtnCopyUrl)

$BtnOpenUrl = New-Object System.Windows.Forms.Button
$BtnOpenUrl.Text = "URLを開く"
$BtnOpenUrl.Location = New-Object System.Drawing.Point(564, 23)
$BtnOpenUrl.Size = New-Object System.Drawing.Size(94, 27)
$BtnOpenUrl.Anchor = "Top,Right"
$BtnOpenUrl.Enabled = $false
$GrpResult.Controls.Add($BtnOpenUrl)

$LblDelKeyTitle = New-Object System.Windows.Forms.Label
$LblDelKeyTitle.Text = "削除キー："
$LblDelKeyTitle.Location = New-Object System.Drawing.Point(12, 65)
$LblDelKeyTitle.AutoSize = $true
$GrpResult.Controls.Add($LblDelKeyTitle)

$TxtDelKey = New-Object System.Windows.Forms.TextBox
$TxtDelKey.Location = New-Object System.Drawing.Point(82, 61)
$TxtDelKey.Size = New-Object System.Drawing.Size(140, 26)
$TxtDelKey.ReadOnly = $true
$TxtDelKey.BackColor = [System.Drawing.Color]::White
$GrpResult.Controls.Add($TxtDelKey)

$BtnCopyDelKey = New-Object System.Windows.Forms.Button
$BtnCopyDelKey.Text = "削除キーコピー"
$BtnCopyDelKey.Location = New-Object System.Drawing.Point(230, 60)
$BtnCopyDelKey.Size = New-Object System.Drawing.Size(120, 27)
$BtnCopyDelKey.Enabled = $false
$GrpResult.Controls.Add($BtnCopyDelKey)

$BtnCreateMessage = New-Object System.Windows.Forms.Button
$BtnCreateMessage.Text = "送付メッセージ作成"
$BtnCreateMessage.Location = New-Object System.Drawing.Point(362, 60)
$BtnCreateMessage.Size = New-Object System.Drawing.Size(188, 27)
$BtnCreateMessage.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
$BtnCreateMessage.ForeColor = [System.Drawing.Color]::White
$BtnCreateMessage.FlatStyle = "Flat"
$BtnCreateMessage.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9, [System.Drawing.FontStyle]::Bold)
$BtnCreateMessage.Enabled = $false
$GrpResult.Controls.Add($BtnCreateMessage)

$script:LastUploadedResults = @()
$script:LastDlPassword = ""
$script:LastExpiryDate = ""

# --- 最下部フッター操作行 ---
$BtnOpenHistory = New-Object System.Windows.Forms.Button
$BtnOpenHistory.Text = "履歴フォルダを開く"
$BtnOpenHistory.Location = New-Object System.Drawing.Point($MarginX, 688)
$BtnOpenHistory.Size = New-Object System.Drawing.Size(150, 32)
$BtnOpenHistory.Anchor = "Bottom,Left"
$Form.Controls.Add($BtnOpenHistory)

$BtnOpenErrorLog = New-Object System.Windows.Forms.Button
$BtnOpenErrorLog.Text = "エラーログフォルダを開く"
$BtnOpenErrorLog.Location = New-Object System.Drawing.Point(174, 688)
$BtnOpenErrorLog.Size = New-Object System.Drawing.Size(175, 32)
$BtnOpenErrorLog.Anchor = "Bottom,Left"
$Form.Controls.Add($BtnOpenErrorLog)

$BtnClose = New-Object System.Windows.Forms.Button
$BtnClose.Text = "閉じる"
$BtnClose.Location = New-Object System.Drawing.Point(($MarginX + $ContentW - 105), 688)
$BtnClose.Size = New-Object System.Drawing.Size(105, 32)
$BtnClose.Anchor = "Bottom,Right"
$Form.Controls.Add($BtnClose)


# ==================================================
# UI更新＆ボタンイベント処理
# ==================================================
function Append-UiLog {
    param([string]$Msg)
    $ts = (Get-Date).ToString("HH:mm:ss")
    $TxtStatusLog.AppendText("[$ts] $Msg`r`n")
    [System.Windows.Forms.Application]::DoEvents()
}

function Set-UiStatus {
    param([string]$Text, [int]$Percent = -1)
    $LblStatus.Text = $Text
    if ($Percent -ge 0 -and $Percent -le 100) {
        $ProgressBar.Value = $Percent
    }
    [System.Windows.Forms.Application]::DoEvents()
}

$BtnCopyUrl.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($TxtResultUrl.Text)) {
        [System.Windows.Forms.Clipboard]::SetText($TxtResultUrl.Text)
        Set-UiStatus "共有URLをクリップボードにコピーしました。"
    }
})

$BtnOpenUrl.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($TxtResultUrl.Text)) {
        Start-Process $TxtResultUrl.Text
    }
})

$BtnCopyDelKey.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($TxtDelKey.Text)) {
        [System.Windows.Forms.Clipboard]::SetText($TxtDelKey.Text)
        Set-UiStatus "削除キーをクリップボードにコピーしました。"
    }
})

$BtnCreateMessage.Add_Click({
    $parentRoot = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) { Split-Path -Parent $PSScriptRoot } else { "D:\PhotoTools" }
    $composerScript = Join-Path $parentRoot "editor\MessageComposerDialog.ps1"
    if (-not (Test-Path -LiteralPath $composerScript)) {
        $fallbackComposer = "D:\PhotoTools\editor\MessageComposerDialog.ps1"
        if (Test-Path -LiteralPath $fallbackComposer) {
            $composerScript = $fallbackComposer
            $parentRoot = "D:\PhotoTools"
        } else {
            [System.Windows.Forms.MessageBox]::Show($Form, "メッセージ作成画面（MessageComposerDialog.ps1）が見つかりません。`nPhotoTools 本体と同じフォルダ構成で実行してください。", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
            return
        }
    }
    try {
        . $composerScript
        $upFolders = New-Object System.Collections.Generic.List[string]
        foreach ($ur in @($script:LastUploadedResults)) {
            $fp = if ($null -ne $ur -and -not [string]::IsNullOrWhiteSpace([string]$ur.FolderPath)) { [string]$ur.FolderPath } else { "" }
            if (-not [string]::IsNullOrWhiteSpace($fp) -and (Test-Path -LiteralPath $fp -PathType Container) -and -not $upFolders.Contains($fp)) {
                [void]$upFolders.Add($fp)
            }
        }
        $firstUrl = if (@($script:LastUploadedResults).Count -gt 0) { [string]$script:LastUploadedResults[0].Url } else { $TxtResultUrl.Text.Trim() }
        $modeUse = if ($upFolders.Count -gt 1) { "Combined" } else { "Single" }
        [void](Show-MessageComposerDialog `
            -FolderPaths @($upFolders.ToArray()) `
            -Mode $modeUse `
            -PreferredLinkType "GigaFile" `
            -OverrideGigaUrl $firstUrl `
            -OverrideDlPassword $script:LastDlPassword `
            -OverrideExpiryDate $script:LastExpiryDate `
            -RootDir $parentRoot `
            -OwnerForm $Form)
    } catch {
        [System.Windows.Forms.MessageBox]::Show($Form, "メッセージ作成画面の起動に失敗しました:`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
    }
})

$BtnOpenHistory.Add_Click({
    Start-Process "explorer.exe" -ArgumentList "`"$HistoryDir`""
})

$BtnOpenErrorLog.Add_Click({
    Start-Process "explorer.exe" -ArgumentList "`"$ErrorLogDir`""
})

$BtnClose.Add_Click({
    $Form.Close()
})

$BtnStart.Add_Click({
    $BtnStart.Enabled = $false
    $CmbDays.Enabled = $false
    $TxtPass.Enabled = $false
    $ChkBatchSubFolders.Enabled = $false
    $ChkMarkSent.Enabled = $false
    $BtnCopyUrl.Enabled = $false
    $BtnOpenUrl.Enabled = $false
    $BtnCopyDelKey.Enabled = $false
    $TxtResultUrl.Text = ""
    $TxtDelKey.Text = ""

    $daysStr = [string]$CmbDays.SelectedItem
    $lifetimeDays = [int]($daysStr -replace "[^0-9]", "")
    $dlPass = $TxtPass.Text.Trim()
    $condText = "保持期限: ${lifetimeDays}日 / DLパスワード: " + $(if ($dlPass) { "あり" } else { "なし" })

    Write-ProcessLog "処理開始指示: $condText"
    Append-UiLog "処理を開始します（$condText）"

    $workDir = Join-Path ([System.IO.Path]::GetTempPath()) ("GigaWork_" + [Guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $workDir -Force | Out-Null
    Write-ProcessLog "一時作業フォルダ作成: $workDir"

    try {
        $uploadTargets = @() # Array of [PSCustomObject]@{ ZipPath = ...; TargetName = ...; FolderPath = ... }

        $isBatchMode = $ChkBatchSubFolders.Checked
        $subFolders = @()
        if ($isBatchMode -and $ValidPaths.Count -eq 1) {
            $rootItem = Get-Item -LiteralPath $ValidPaths[0]
            if ($rootItem.PSIsContainer) {
                $subDirs = Get-ChildItem -LiteralPath $rootItem.FullName -Directory -ErrorAction SilentlyContinue
                if ($subDirs.Count -gt 0) {
                    $subFolders = @($subDirs)
                }
            }
        }

        if ($subFolders.Count -gt 0) {
            Append-UiLog "子フォルダ一括モード: $($subFolders.Count) 件の子フォルダを検出しました。"
            foreach ($subDir in $subFolders) {
                $sName = $subDir.Name
                $autoZip = Get-AutoZipSuggestedName -TargetPath $subDir.FullName
                $zipPath = Join-Path $workDir $autoZip
                Append-UiLog "子フォルダ圧縮中: $sName -> $autoZip"
                Create-ArchiveFromPaths -Paths @($subDir.FullName) -DestZipPath $zipPath -OnStatus {
                    param($s, $pct)
                    Set-UiStatus "[$sName] $s" $pct
                } -OnLog {
                    param($msg)
                    Append-UiLog "[$sName] $msg"
                }
                $uploadTargets += [PSCustomObject]@{
                    ZipPath = $zipPath
                    TargetName = $sName
                    FolderPath = $subDir.FullName
                }
            }
        } else {
            $customName = $TxtCustomFileName.Text.Trim()
            if ([string]::IsNullOrWhiteSpace($customName)) {
                $customName = Get-AutoZipSuggestedName -TargetPath $ValidPaths[0]
            }

            $firstItem = Get-Item -LiteralPath $ValidPaths[0]
            if ($ValidPaths.Count -eq 1 -and (-not $firstItem.PSIsContainer) -and [string]::IsNullOrWhiteSpace($TxtCustomFileName.Text)) {
                $uploadTargets += [PSCustomObject]@{
                    ZipPath = $firstItem.FullName
                    TargetName = $firstItem.Name
                    FolderPath = $firstItem.DirectoryName
                }
            } else {
                $zipBaseName = $customName -replace '\.zip$', ''
                $zipName = "${zipBaseName}.zip"
                $zipPath = Join-Path $workDir $zipName

                Set-UiStatus "ZIPファイル作成準備中..." 0
                Create-ArchiveFromPaths -Paths $ValidPaths -DestZipPath $zipPath -OnStatus {
                    param($s, $pct)
                    Set-UiStatus $s $pct
                } -OnLog {
                    param($msg)
                    Append-UiLog $msg
                }
                $uploadTargets += [PSCustomObject]@{
                    ZipPath = $zipPath
                    TargetName = $zipBaseName
                    FolderPath = if ($firstItem.PSIsContainer) { $firstItem.FullName } else { $firstItem.DirectoryName }
                }
            }
        }

        Append-UiLog "ギガファイル便サーバーに接続中..."
        Set-UiStatus "アップロードサーバーを取得中..." 15
        $cookiePath = Join-Path $workDir "session_cookies.txt"
        $server = Get-GigaFileServer -CookiePath $cookiePath
        Append-UiLog "アップロードサーバー確定: $server"

        $uploadedResults = New-Object System.Collections.ArrayList
        $totalTargets = $uploadTargets.Count
        $idx = 0

        foreach ($target in $uploadTargets) {
            $idx++
            $pctBase = 15 + [int]((($idx - 1) / $totalTargets) * 75)
            Append-UiLog "アップロード中 ($idx / $totalTargets): $($target.TargetName)"
            Set-UiStatus "アップロード中: $($target.TargetName)" $pctBase

            $res = Send-FileChunked -FilePath $target.ZipPath -Server $server -LifetimeDays $lifetimeDays -CookiePath $cookiePath -WorkDir $workDir -OnProgress {
                param($cur, $tot, $pct)
                $subPct = $pctBase + [int](($pct / 100) * (75 / $totalTargets))
                Set-UiStatus "アップロード中 [$idx/$totalTargets] ($pct%)" $subPct
            }

            if (-not [string]::IsNullOrWhiteSpace($dlPass)) {
                Set-GigaFileDownloadPassword -Server $server -FileId $res.FileId -Password $dlPass -CookiePath $cookiePath
            }

            [void]$uploadedResults.Add([PSCustomObject]@{
                TargetName = $target.TargetName
                Url = $res.Url
                DelKey = $res.DelKey
                FolderPath = $target.FolderPath
            })
        }

        # 履歴および一括リスト保存
        Set-UiStatus "履歴ファイルおよびURLリストを保存中..." 97
        $nowDisp = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
        $expiryDateText = (Get-Date).AddDays($lifetimeDays).ToString("yyyy/MM/dd") + "まで"
        $passDisp = if ([string]::IsNullOrWhiteSpace($dlPass)) { "なし" } else { $dlPass }

        $hsb = New-Object System.Text.StringBuilder
        [void]$hsb.AppendLine("==================================================")
        [void]$hsb.AppendLine("ギガファイル便 アップロード結果一覧")
        [void]$hsb.AppendLine("アップロード日時：$nowDisp")
        [void]$hsb.AppendLine("保持期限：${expiryDateText}（${lifetimeDays}日） / DLパスワード：$passDisp")
        [void]$hsb.AppendLine("==================================================")
        [void]$hsb.AppendLine("")

        $markSentChecked = [bool]$ChkMarkSent.Checked
        $ptSyncReady = $false
        $ptConfig = $null
        try {
            $parentPtRoot = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) { Split-Path -Parent $PSScriptRoot } else { "D:\PhotoTools" }
            $commonDir = Join-Path $parentPtRoot "common"
            if (-not (Test-Path -LiteralPath $commonDir) -and (Test-Path -LiteralPath "D:\PhotoTools\common")) {
                $parentPtRoot = "D:\PhotoTools"
                $commonDir = "D:\PhotoTools\common"
            }
            $reqHelpers = @("ConfigHelper.ps1", "PhotoInfoHelper.ps1", "PhotoEditorLogic.ps1", "ExcelHelper.ps1")
            $allExist = $true
            foreach ($hf in $reqHelpers) {
                if (-not (Test-Path -LiteralPath (Join-Path $commonDir $hf))) { $allExist = $false; break }
            }
            if ($allExist) {
                foreach ($hf in $reqHelpers) {
                    . (Join-Path $commonDir $hf)
                }
                $ptConfig = Get-PhotoToolsConfig -RootDir $parentPtRoot
                if ($null -ne $ptConfig) { $ptSyncReady = $true }
            }
        } catch {
            $ptSyncReady = $false
        }

        $syncedLedgerRecords = New-Object System.Collections.ArrayList

        foreach ($ur in $uploadedResults) {
            [void]$hsb.AppendLine("■ 対象：$($ur.TargetName)")
            [void]$hsb.AppendLine("URL：$($ur.Url)")
            [void]$hsb.AppendLine("削除キー：$($ur.DelKey)")
            [void]$hsb.AppendLine("--------------------------------------------------")

            $passNote = if (-not [string]::IsNullOrWhiteSpace($dlPass)) { " / PW: $dlPass" } else { "" }
            $expNote  = if (-not [string]::IsNullOrWhiteSpace($expiryDateText)) { " / 期限: $expiryDateText" } else { "" }
            $delNote  = if (-not [string]::IsNullOrWhiteSpace([string]$ur.DelKey) -and [string]$ur.DelKey -ne "（取得なし）") { " / 削除キー: $($ur.DelKey)" } else { "" }
            $memoLine = "【ギガファイル便】$($ur.Url)${passNote}${expNote}${delNote}"

            if ($ptSyncReady -and -not [string]::IsNullOrWhiteSpace([string]$ur.FolderPath) -and (Test-Path -LiteralPath $ur.FolderPath -PathType Container)) {
                try {
                    $pairedDirs = New-Object System.Collections.Generic.List[string]
                    [void]$pairedDirs.Add($ur.FolderPath)
                    if (Get-Command Resolve-PairedPhotoFolders -ErrorAction SilentlyContinue) {
                        $pairedObj = Resolve-PairedPhotoFolders -TargetPath $ur.FolderPath -Config $ptConfig
                        foreach ($candDir in @($pairedObj.DevFolder, $pairedObj.ImportFolder, $pairedObj.Target)) {
                            if (-not [string]::IsNullOrWhiteSpace([string]$candDir) -and (Test-Path -LiteralPath $candDir -PathType Container)) {
                                if (-not ($pairedDirs | Where-Object { $_ -ieq $candDir })) {
                                    [void]$pairedDirs.Add([string]$candDir)
                                }
                            }
                        }
                    }
                    $primaryUpdatedInfo = $null
                    foreach ($pDir in $pairedDirs) {
                        $infoObj = Read-PhotoInfoTxt -FolderPath $pDir -Config $ptConfig
                        $infoObj.ShareUrl = [string]$ur.Url
                        $infoObj.GigaFileLink = [string]$ur.Url
                        if (-not [string]::IsNullOrWhiteSpace($dlPass)) { $infoObj.DlPassword = $dlPass }
                        if (-not [string]::IsNullOrWhiteSpace($expiryDateText)) { $infoObj.GigaFileExpiry = $expiryDateText }
                        if ($markSentChecked) {
                            $infoObj.SentStatus = "送付済み"
                            $infoObj.IsSent = $true
                        }
                        if ([string]::IsNullOrWhiteSpace([string]$infoObj.Notes)) {
                            $infoObj.Notes = $memoLine
                        } elseif ([string]$infoObj.Notes -notmatch [regex]::Escape([string]$ur.Url)) {
                            $infoObj.Notes = ([string]$infoObj.Notes).TrimEnd() + "`r`n" + $memoLine
                        }
                        [void](Write-PhotoInfoTxt -FolderPath $pDir -Info $infoObj)
                        if ($pDir -ieq $ur.FolderPath -or $null -eq $primaryUpdatedInfo) {
                            $primaryUpdatedInfo = $infoObj
                        }
                    }
                    if ($null -ne $primaryUpdatedInfo) {
                        [void]$syncedLedgerRecords.Add($primaryUpdatedInfo)
                    }
                    Append-UiLog "写真情報.txt（ペア同期）を更新しました: $($ur.TargetName)"
                    continue
                } catch {
                    Write-ProcessLog "ペア同期記録に失敗したため単体記録へフォールバック: $($_.Exception.Message)" "WARN"
                }
            }

            # フォールバック：単体起動時など、写真情報.txt がある場合のみ直接更新
            $infoTxt = Join-Path $ur.FolderPath "写真情報.txt"
            if (Test-Path -LiteralPath $infoTxt) {
                try {
                    Repair-PhotoInfoXFormatIfNeeded -FilePath $infoTxt
                    $infoContent = [System.IO.File]::ReadAllText($infoTxt, [System.Text.Encoding]::UTF8)
                    if ($infoContent -match '【ギガファイル便URL】.*') {
                        $infoContent = $infoContent -replace '【ギガファイル便URL】.*', "【ギガファイル便URL】$($ur.Url)"
                    } elseif ($infoContent -match '【ギガファイル便リンク】.*') {
                        $infoContent = $infoContent -replace '【ギガファイル便リンク】.*', "【ギガファイル便リンク】$($ur.Url)"
                    } elseif ($infoContent -match '【ギガファイë便リンク】.*') {
                        $infoContent = $infoContent -replace '【ギガファイë便リンク】.*', "【ギガファイë便リンク】$($ur.Url)"
                    }
                    if ($markSentChecked -and $infoContent -match '【データ送付状況】.*') {
                        $infoContent = $infoContent -replace '【データ送付状況】.*', "【データ送付状況】送付済み"
                    }
                    if (-not [string]::IsNullOrWhiteSpace($dlPass)) {
                        if ($infoContent -match '【DLパスワード】.*') {
                            $infoContent = $infoContent -replace '【DLパスワード】.*', "【DLパスワード】$dlPass"
                        } elseif ($infoContent -match '(?m)^(【データ送付状況】[^\r\n]*)') {
                            $infoContent = [regex]::Replace($infoContent, '(?m)^(【データ送付状況】[^\r\n]*)', "`$1`r`n【DLパスワード】$dlPass", 1)
                        }
                    }
                    if ($infoContent -match '【保持期限】.*') {
                        $infoContent = $infoContent -replace '【保持期限】.*', "【保持期限】$expiryDateText"
                    } elseif ($infoContent -match '(?m)^(【DLパスワード】[^\r\n]*)') {
                        $infoContent = [regex]::Replace($infoContent, '(?m)^(【DLパスワード】[^\r\n]*)', "`$1`r`n【保持期限】$expiryDateText", 1)
                    } elseif ($infoContent -match '(?m)^(【データ送付状況】[^\r\n]*)') {
                        $infoContent = [regex]::Replace($infoContent, '(?m)^(【データ送付状況】[^\r\n]*)', "`$1`r`n【保持期限】$expiryDateText", 1)
                    }
                    [System.IO.File]::WriteAllText($infoTxt, $infoContent, (New-Object System.Text.UTF8Encoding($true)))
                } catch {}
            }
        }

        if ($ptSyncReady -and $syncedLedgerRecords.Count -gt 0 -and (Get-Command Sync-RecordsToExcelLedger -ErrorAction SilentlyContinue)) {
            try {
                Sync-RecordsToExcelLedger -Config $ptConfig -Records @($syncedLedgerRecords)
                Append-UiLog "Excel管理台帳へアップロード結果を同期しました（$($syncedLedgerRecords.Count)件）。"
            } catch {
                Write-ProcessLog "Excel台帳同期スキップ/警告: $($_.Exception.Message)" "WARN"
                Append-UiLog "警告: Excel管理台帳への同期に失敗しました（写真情報.txtは保存済み）: $($_.Exception.Message)"
            }
        }

        $histFileName = "gigafile_batch_" + (Get-Date).ToString("yyyyMMdd_HHmmss") + ".txt"
        $histFilePath = Join-Path $HistoryDir $histFileName
        $utf8Bom = New-Object System.Text.UTF8Encoding($true)
        [System.IO.File]::WriteAllText($histFilePath, $hsb.ToString(), $utf8Bom)

        $script:LastUploadedResults = @($uploadedResults)
        $script:LastDlPassword = $dlPass
        $script:LastExpiryDate = $expiryDateText

        if (-not [string]::IsNullOrWhiteSpace($CallbackResultFile) -and $uploadedResults.Count -gt 0) {
            try {
                $cbObj = [ordered]@{
                    Url          = $uploadedResults[0].Url
                    DelKey       = $uploadedResults[0].DelKey
                    Password     = $dlPass
                    LifetimeDays = $lifetimeDays
                    ExpiryDate   = $expiryDateText
                    MarkSent     = $markSentChecked
                    Files        = @($uploadedResults | ForEach-Object { $_.TargetName })
                    UploadedAt   = $nowDisp
                }
                $cbJson = $cbObj | ConvertTo-Json -Depth 3
                [System.IO.File]::WriteAllText($CallbackResultFile, $cbJson, $utf8Bom)
            } catch {}
        }

        $allUrlsText = ($uploadedResults | ForEach-Object { "$($_.TargetName): $($_.Url)" }) -join "`r`n"
        [System.Windows.Forms.Clipboard]::SetText($allUrlsText)

        if ($uploadedResults.Count -eq 1) {
            $TxtResultUrl.Text = $uploadedResults[0].Url
            $TxtDelKey.Text = $uploadedResults[0].DelKey
        } else {
            $TxtResultUrl.Text = "（一括出力: $($uploadedResults.Count)件のURLをクリップボードにコピーしました）"
            $TxtDelKey.Text = "一括出力完了"
        }
        $BtnCopyUrl.Enabled = $true
        $BtnOpenUrl.Enabled = $true
        $BtnCopyDelKey.Enabled = $true
        $BtnCreateMessage.Enabled = $true

        Set-UiStatus "アップロード完了！（保持期限: $expiryDateText / 全URL一覧をクリップボードへコピーしました）" 100
        Append-UiLog "すべての処理が正常に完了しました！（全 $($uploadedResults.Count) 件 / 保持期限: $expiryDateText）"

        Start-Process "notepad.exe" -ArgumentList "`"$histFilePath`""

    } catch {
        $errRec = $_
        Write-ProcessLog ("エラー発生: " + $errRec.Exception.Message) "ERROR"
        $errFile = Write-NewErrorReport -ErrorRecord $errRec -ConditionText $condText -TargetPaths $ValidPaths
        Set-UiStatus "エラーが発生しました。詳細はエラーログを確認してください。" 0
        Append-UiLog "[エラー] $($errRec.Exception.Message)"

        [System.Windows.Forms.MessageBox]::Show(
            "アップロード処理中にエラーが発生しました。`r`n`r`n内容: $($errRec.Exception.Message)`r`n`r`n新規エラーログを保存しました:`r`n$errFile",
            "アップロードエラー",
            [System.Windows.Forms.MessageBoxButtons]::OK,
            [System.Windows.Forms.MessageBoxIcon]::Error
        ) | Out-Null
    } finally {
        if (Test-Path -LiteralPath $workDir) {
            Remove-Item -LiteralPath $workDir -Recurse -Force -ErrorAction SilentlyContinue
        }
        $BtnStart.Enabled = $true
        $CmbDays.Enabled = $true
        $TxtPass.Enabled = $true
        $ChkBatchSubFolders.Enabled = $true
        $ChkMarkSent.Enabled = $true
    }
})

$Form.Add_FormClosing({
    Write-ProcessLog "GUI画面を閉じました。"
})

[void]$Form.ShowDialog()
