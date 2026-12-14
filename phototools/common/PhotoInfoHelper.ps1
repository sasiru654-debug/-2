#requires -Version 5.1
# ==============================================================================
# PhotoInfoHelper.ps1 - PhotoInfo read/write and legacy migration (UTF-8 BOM / CRLF)
# ==============================================================================
Set-StrictMode -Version Latest

function Get-Tag {
    param([int[]]$Codes)
    $sb = New-Object System.Text.StringBuilder
    foreach ($c in $Codes) { [void]$sb.Append([char]$c) }
    return $sb.ToString()
}

function ConvertTo-SafeNormalizedX {
    param([string]$Raw)
    if (Get-Command Normalize-XAccount -ErrorAction SilentlyContinue) {
        return (Normalize-XAccount $Raw)
    }
    if ([string]::IsNullOrWhiteSpace($Raw)) { return "" }
    $s = $Raw.Trim()
    foreach ($charToRemove in @([char]0xFF08, [char]0xFF09, [char]0x0028, [char]0x0029, [char]0x0020)) {
        $s = $s.Replace([string]$charToRemove, '')
    }
    if ($s.Contains("x.com/") -or $s.Contains("twitter.com/")) {
        $idx = $s.IndexOf("x.com/")
        if ($idx -lt 0) { $idx = $s.IndexOf("twitter.com/") }
        if ($idx -ge 0) {
            $sub = $s.Substring($idx)
            $parts = $sub.Split('/')
            if ($parts.Length -ge 2 -and -not [string]::IsNullOrWhiteSpace($parts[1])) {
                return "@" + $parts[1].Trim()
            }
        }
    }
    $s = $s.TrimStart('@', [char]0xFF20)
    if (-not [string]::IsNullOrWhiteSpace($s)) {
        $clean = ""
        foreach ($ch in $s.ToCharArray()) {
            if (($ch -ge 'a' -and $ch -le 'z') -or ($ch -ge 'A' -and $ch -le 'Z') -or ($ch -ge '0' -and $ch -le '9') -or $ch -eq '_') {
                $clean += $ch
            } else {
                break
            }
        }
        if (-not [string]::IsNullOrWhiteSpace($clean)) {
            return "@" + $clean
        }
    }
    return ""
}

function ConvertTo-SafeCleanModelName {
    param([string]$RawName)
    if (Get-Command ConvertTo-CleanModelName -ErrorAction SilentlyContinue) {
        return (ConvertTo-CleanModelName $RawName)
    }
    if ([string]::IsNullOrWhiteSpace($RawName)) { return "" }
    $n = $RawName.Trim()
    $idxHalf = $n.IndexOf('@')
    $idxFull = $n.IndexOf([char]0xFF20)
    $cut = -1
    if ($idxHalf -ge 0 -and $idxFull -ge 0) { $cut = [Math]::Min($idxHalf, $idxFull) }
    elseif ($idxHalf -ge 0) { $cut = $idxHalf }
    elseif ($idxFull -ge 0) { $cut = $idxFull }
    if ($cut -gt 0) { $n = $n.Substring(0, $cut).Trim() }
    return $n
}

function Resolve-PhotoInfoDateFromFolderName {
    param([string]$FolderName)
    if ([string]::IsNullOrWhiteSpace($FolderName)) { return "" }
    $leaf = $FolderName.Trim()
    $m = [regex]::Match($leaf, '^(\d{4})[-_/.年](\d{1,2})[-_/.月](\d{1,2})(?!\d)')
    if (-not $m.Success) {
        $m = [regex]::Match($leaf, '^(\d{4})(\d{2})(\d{2})(?!\d)')
    }
    if ($m.Success) {
        $yy = [int]$m.Groups[1].Value
        $mo = [int]$m.Groups[2].Value
        $dy = [int]$m.Groups[3].Value
        if ($yy -ge 1990 -and $yy -le 2100 -and $mo -ge 1 -and $mo -le 12 -and $dy -ge 1 -and $dy -le 31) {
            try {
                $dt = New-Object System.DateTime($yy, $mo, $dy)
                return $dt.ToString("yyyy_MM_dd")
            } catch {}
        }
    }
    return ""
}

function New-EmptyPhotoInfo {
    param([string]$FolderPath = "")
    $dateStr = ""
    if (-not [string]::IsNullOrWhiteSpace($FolderPath)) {
        $curr = $FolderPath.TrimEnd('\', '/')
        for ($i = 0; $i -lt 8; $i++) {
            if ([string]::IsNullOrWhiteSpace($curr)) { break }
            $leaf = Split-Path $curr -Leaf
            $resolved = Resolve-PhotoInfoDateFromFolderName -FolderName $leaf
            if (-not [string]::IsNullOrWhiteSpace($resolved)) {
                $dateStr = $resolved
                break
            }
            $parent = Split-Path $curr -Parent
            if ([string]::IsNullOrWhiteSpace($parent) -or $parent -eq $curr) { break }
            $curr = $parent
        }
    }
    $persons = New-Object System.Collections.Generic.List[hashtable]
    $persons.Add(@{ Name = ""; CostumeOrChar = ""; XAccount = ""; XUrl = ""; Comment = "" })

    return [ordered]@{
        FolderPath    = $FolderPath
        FolderName    = if ([string]::IsNullOrWhiteSpace($FolderPath)) { "" } else { Split-Path -Leaf $FolderPath }
        ShootDate     = $dateStr
        DateStr       = $dateStr
        Category      = ""
        EventName     = ""
        CostumeOrChar = ""
        Persons       = $persons
        Models        = @()
        MegaLink       = ""
        GigaFileLink   = ""
        ShareUrl       = ""
        DlPassword     = ""
        GigaFileExpiry = ""
        SentStatus     = (Get-Tag @(0x672A, 0x9001, 0x4ED8))
        IsSent        = $false
        Status        = (Get-Tag @(0x672A, 0x767B, 0x9332))
        IsRegistered  = $false
        Notes         = ""
        Comment       = ""
        UpdatedAt     = ""
    }
}

function Read-PhotoInfoTxt {
    param(
        [Parameter(Mandatory=$true)][string]$FolderPath,
        [string]$FilePath = "",
        [hashtable]$Config = @{}
    )

    $txtPath = if (-not [string]::IsNullOrWhiteSpace($FilePath)) { $FilePath } else { Join-Path $FolderPath "写真情報.txt" }
    $info = New-EmptyPhotoInfo -FolderPath $FolderPath
    if (-not (Test-Path -LiteralPath $txtPath)) {
        return $info
    }

    $rawText = try { [System.IO.File]::ReadAllText($txtPath, [System.Text.Encoding]::UTF8) } catch { "" }
    if ($null -ne $rawText) { $rawText = $rawText.TrimStart([char]0xFEFF) }
    if ([string]::IsNullOrWhiteSpace($rawText)) {
        return $info
    }

    $lines = $rawText -split "`r?`n"
    $isBracketFormat = $rawText.Contains((Get-Tag @(0x3010)))
    $seenLegacyTypoTag = $false

    if ($isBracketFormat) {
        $persons = New-Object System.Collections.Generic.List[hashtable]
        $curPerson = $null
        $inPersonComment = $false
        $inHeaderMemo = $false
        $headerCostume = ""
        $hasExplicitSentStatus = $false
        $seenXTagWithUrl = $false
        $seenXUrlTagCount = 0
        $seenEmptyXWithUrl = $false
        $seenMismatchedXUrl = $false

        $tCatReal  = "【撮影区分】"
        $tCatTypo  = Get-Tag @(0x3010, 0x64EE, 0x5F71, 0x533A, 0x5206, 0x3011)
        $tDateReal = "【撮影日】"
        $tDateTypo = Get-Tag @(0x3010, 0x64EE, 0x5F71, 0x65E5, 0x3011)
        $tDate2    = "【日付】"
        $tEv1      = "【イベント名】"
        $tEv2      = "【イベント・場所】"
        $tSaiReal  = "【催事・場所名】"
        $tSaiShort = "【催事名】"
        $tSts      = "【スタジオ名】"
        $tAse      = "【併せ名】"
        $tPlcReal  = "【場所】"
        $tPlcTypo  = Get-Tag @(0x3010, 0x5834, 0x6245, 0x3011)
        $tSaiTypo  = Get-Tag @(0x3010, 0x50AC, 0x4E8B, 0x30FB, 0x5834, 0x6245, 0x540D, 0x3011)
        $tMegaTypo = Get-Tag @(0x3010, 0x004D, 0x0045, 0x0047, 0x30A2, 0x30EA, 0x30F3, 0x30AF, 0x3011)
        $tMega2    = "【MEGA共有URL】"
        $tMega3    = "【MEGAリンク】"
        $tGigaTyp1 = Get-Tag @(0x3010, 0x30AE, 0x30AC, 0x30D5, 0x30A1, 0x30A4, 0xEB, 0x4FBF, 0x30EA, 0x30F3, 0x30AF, 0x3011)
        $tGigaTyp2 = Get-Tag @(0x3010, 0x30AE, 0x30AC, 0x30D5, 0x30A1, 0x30A4, 0xEB, 0x0055, 0x0052, 0x004C, 0x3011)
        $tGiga3    = "【ギガファイル便リンク】"
        $tGiga4    = "【ギガファイル便URL】"
        $tUrl      = "【共有URL】"
        $tDlPw1    = "【DLパスワード】"
        $tDlPw2    = "【パスワード】"
        $tExp1     = "【保持期限】"
        $tExp2     = "【保持期間】"
        $tSent1    = "【データ送付状況】"
        $tSent2    = "【送付状況】"
        $tUpd      = "【最終更新日時】"
        $tCos1     = "【衣装・キャラ】"
        $tCos2     = "【衣装名ORキャラ名】"
        $tCos3     = "【衣装】"
        $tCos4     = "【キャラ名】"
        $tCos5     = "【衣装・キャラクター】"
        $tNam1     = "【名前】"
        $tNam2     = "【モデル名】"
        $tX1       = "【X】"
        $tX2       = "【Xアカウント】"
        $tX3       = "【アカウント】"
        $tX4       = "【アカウント名】"
        $tX5       = "【Twitter】"
        $tXUrl     = "【X_URL】"
        $tMemoReal = "【メモ】"
        $tMemoTypo = Get-Tag @(0x3010, 0x30E1, 0x30ED, 0x3011)
        $tCom      = "【コメント】"
        $tRem      = "【備考】"
        $bClose    = "】"

        foreach ($line in $lines) {
            $trim = $line.Trim().TrimStart([char]0xFEFF)
            if ($trim.Length -ge 5 -and $trim.Trim('-') -eq "") {
                if ($null -ne $curPerson) {
                    $curPerson.Comment = $curPerson.Comment.TrimEnd("`r", "`n")
                    $persons.Add($curPerson)
                    $curPerson = $null
                }
                $inPersonComment = $false
                $inHeaderMemo = $false
                continue
            }

            if ($trim.StartsWith($tCatTypo) -or $trim.StartsWith($tDateTypo) -or $trim.StartsWith($tPlcTypo) -or $trim.StartsWith($tSaiTypo) -or $trim.StartsWith($tMegaTypo) -or $trim.StartsWith($tGigaTyp1) -or $trim.StartsWith($tGigaTyp2) -or $trim.StartsWith($tMemoTypo)) {
                $seenLegacyTypoTag = $true
            }

            if ($trim.StartsWith($tCatReal) -or $trim.StartsWith($tCatTypo)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $v = $trim.Substring($colonIdx + 1).Trim()
                    if (-not [string]::IsNullOrWhiteSpace($v)) { $info.Category = $v }
                }
            }
            elseif ($trim.StartsWith($tDateReal) -or $trim.StartsWith($tDateTypo) -or $trim.StartsWith($tDate2)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $v = $trim.Substring($colonIdx + 1).Trim()
                    if (-not [string]::IsNullOrWhiteSpace($v)) {
                        $info.ShootDate = $v
                        $info.DateStr = $v
                    }
                }
            }
            elseif ($trim.StartsWith($tEv1) -or $trim.StartsWith($tEv2) -or $trim.StartsWith($tSaiReal) -or $trim.StartsWith($tSaiShort) -or $trim.StartsWith($tSts) -or $trim.StartsWith($tAse) -or $trim.StartsWith($tPlcReal) -or $trim.StartsWith($tPlcTypo) -or $trim.StartsWith($tSaiTypo)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) { $info.EventName = $trim.Substring($colonIdx + 1).Trim() }
            }
            elseif ($trim.StartsWith($tMega3) -or $trim.StartsWith($tMega2) -or $trim.StartsWith($tMegaTypo)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) { $info.MegaLink = $trim.Substring($colonIdx + 1).Trim() }
            }
            elseif ($trim.StartsWith($tGiga3) -or $trim.StartsWith($tGiga4) -or $trim.StartsWith($tGigaTyp1) -or $trim.StartsWith($tGigaTyp2) -or $trim.StartsWith($tUrl)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $v = $trim.Substring($colonIdx + 1).Trim()
                    $info.GigaFileLink = $v
                    $info.ShareUrl = $v
                }
            }
            elseif ($trim.StartsWith($tDlPw1) -or $trim.StartsWith($tDlPw2)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) { $info.DlPassword = $trim.Substring($colonIdx + 1).Trim() }
            }
            elseif ($trim.StartsWith($tExp1) -or $trim.StartsWith($tExp2)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) { $info.GigaFileExpiry = $trim.Substring($colonIdx + 1).Trim() }
            }
            elseif ($trim.StartsWith($tSent1) -or $trim.StartsWith($tSent2)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $v = $trim.Substring($colonIdx + 1).Trim()
                    if (-not [string]::IsNullOrWhiteSpace($v)) {
                        $hasExplicitSentStatus = $true
                        $sentDone = Get-Tag @(0x9001, 0x4ED8, 0x6E08, 0x307F)
                        $sentDoneAlt = Get-Tag @(0x9001, 0x4ED8, 0x6E08)
                        $sentNot = Get-Tag @(0x672A, 0x9001, 0x4ED8)
                        $info.IsSent = ($v -eq $sentDone -or $v -eq $sentDoneAlt -or $v -eq "True" -or $v -eq "1" -or $v -eq [string][char]0x25CF)
                        $info.SentStatus = if ($info.IsSent) { $sentDone } else { $sentNot }
                    }
                }
            }
            elseif ($trim.StartsWith($tUpd)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) { $info.UpdatedAt = $trim.Substring($colonIdx + 1).Trim() }
            }
            elseif ($trim.StartsWith($tCos1) -or $trim.StartsWith($tCos2) -or $trim.StartsWith($tCos3) -or $trim.StartsWith($tCos4) -or $trim.StartsWith($tCos5)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                $colonIdx = $trim.IndexOf($bClose)
                if ($colonIdx -ge 0) {
                    $cVal = $trim.Substring($colonIdx + 1).Trim()
                    if ($null -ne $curPerson) {
                        $curPerson.CostumeOrChar = $cVal
                    } else {
                        $headerCostume = $cVal
                    }
                }
            }
            elseif ($trim.StartsWith($tNam1) -or $trim.StartsWith($tNam2)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                if ($null -ne $curPerson) {
                    $curPerson.Comment = $curPerson.Comment.TrimEnd("`r", "`n")
                    $persons.Add($curPerson)
                }
                $colonIdx = $trim.IndexOf($bClose)
                $nVal = if ($colonIdx -ge 0) { $trim.Substring($colonIdx + 1).Trim() } else { "" }
                $curPerson = @{
                    Name          = ConvertTo-SafeCleanModelName $nVal
                    CostumeOrChar = ""
                    XAccount      = ""
                    XUrl          = ""
                    Comment       = ""
                }
            }
            elseif ($trim.StartsWith($tXUrl)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                if ($null -eq $curPerson) {
                    $curPerson = @{ Name = ""; CostumeOrChar = ""; XAccount = ""; XUrl = ""; Comment = "" }
                }
                $seenXUrlTagCount++
                $colonIdx = $trim.IndexOf($bClose)
                $xuVal = if ($colonIdx -ge 0) { $trim.Substring($colonIdx + 1).Trim() } else { "" }
                $curPerson.XUrl = $xuVal
                if (-not [string]::IsNullOrWhiteSpace($xuVal)) {
                    if ([string]::IsNullOrWhiteSpace([string]$curPerson.XAccount)) {
                        $curPerson.XAccount = ConvertTo-SafeNormalizedX $xuVal
                        if (-not [string]::IsNullOrWhiteSpace([string]$curPerson.XAccount)) {
                            $seenEmptyXWithUrl = $true
                        }
                    }
                } elseif (-not [string]::IsNullOrWhiteSpace([string]$curPerson.XAccount)) {
                    $seenMismatchedXUrl = $true
                }
            }
            elseif ($trim.StartsWith($tX1) -or $trim.StartsWith($tX2) -or $trim.StartsWith($tX3) -or $trim.StartsWith($tX4) -or $trim.StartsWith($tX5)) {
                $inPersonComment = $false; $inHeaderMemo = $false
                if ($null -eq $curPerson) {
                    $curPerson = @{ Name = ""; CostumeOrChar = ""; XAccount = ""; XUrl = ""; Comment = "" }
                }
                $colonIdx = $trim.IndexOf($bClose)
                $xVal = if ($colonIdx -ge 0) { $trim.Substring($colonIdx + 1).Trim() } else { "" }
                if ($xVal -match '(?i)(https?://|x\.com/|twitter\.com/)') {
                    $seenXTagWithUrl = $true
                }
                $curPerson.XAccount = ConvertTo-SafeNormalizedX $xVal
                if (-not [string]::IsNullOrWhiteSpace([string]$curPerson.XAccount) -and [string]::IsNullOrWhiteSpace([string]$curPerson.XUrl)) {
                    $curPerson.XUrl = "https://x.com/" + ([string]$curPerson.XAccount).TrimStart('@')
                }
            }
            elseif ($trim.StartsWith($tMemoReal) -or $trim.StartsWith($tMemoTypo) -or $trim.StartsWith($tCom) -or $trim.StartsWith($tRem)) {
                $colonIdx = $trim.IndexOf($bClose)
                $memoVal = if ($colonIdx -ge 0) { $trim.Substring($colonIdx + 1).Trim() } else { "" }
                if ($null -ne $curPerson) {
                    $curPerson.Comment = $memoVal
                    $inPersonComment = $true
                    $inHeaderMemo = $false
                } else {
                    $info.Notes = $memoVal
                    $inHeaderMemo = $true
                    $inPersonComment = $false
                }
            }
            elseif ($inPersonComment -and $null -ne $curPerson) {
                if ([string]::IsNullOrEmpty($curPerson.Comment)) { $curPerson.Comment = $line }
                else { $curPerson.Comment += "`r`n" + $line }
            }
            elseif ($inHeaderMemo) {
                if ([string]::IsNullOrEmpty($info.Notes)) { $info.Notes = $line }
                else { $info.Notes += "`r`n" + $line }
            }
        }

        if ($null -ne $curPerson) {
            $curPerson.Comment = $curPerson.Comment.TrimEnd("`r", "`n")
            $persons.Add($curPerson)
        }
        if ($persons.Count -eq 0) {
            $persons.Add(@{ Name = ""; CostumeOrChar = ""; XAccount = ""; XUrl = ""; Comment = "" })
        }
        if (-not [string]::IsNullOrWhiteSpace($headerCostume) -and [string]::IsNullOrWhiteSpace($persons[0].CostumeOrChar)) {
            $persons[0].CostumeOrChar = $headerCostume
        }

        for ($i = 0; $i -lt $persons.Count; $i++) {
            $p = $persons[$i]
            if ([string]::IsNullOrWhiteSpace([string]$p.CostumeOrChar) -and -not [string]::IsNullOrWhiteSpace([string]$p.Comment)) {
                $com = [string]$p.Comment
                $cTag1 = Get-Tag @(0x30AD, 0x30E3, 0x30E9, 0xFF1A)
                $cTag2 = Get-Tag @(0x8863, 0x88C5, 0xFF1A)
                $cTag3 = Get-Tag @(0x30AD, 0x30E3, 0x30E9, 0x003A)
                $cTag4 = Get-Tag @(0x8863, 0x88C5, 0x003A)
                if ($com.Contains($cTag1) -or $com.Contains($cTag2) -or $com.Contains($cTag3) -or $com.Contains($cTag4)) {
                    $colonIdx2 = $com.IndexOf([char]0xFF1A)
                    if ($colonIdx2 -lt 0) { $colonIdx2 = $com.IndexOf([char]0x003A) }
                    if ($colonIdx2 -ge 0) {
                        $p.CostumeOrChar = $com.Substring($colonIdx2 + 1).Split("`r`n")[0].Trim()
                    }
                }
            }
            if (-not $p.Contains("XUrl") -or [string]::IsNullOrWhiteSpace([string]$p["XUrl"])) {
                $pXNorm = if ($p.Contains("XAccount")) { ConvertTo-SafeNormalizedX ([string]$p["XAccount"]) } else { "" }
                $p["XUrl"] = if ([string]::IsNullOrWhiteSpace($pXNorm)) { "" } else { "https://x.com/" + $pXNorm.TrimStart('@') }
            }
        }

        $info.Persons = $persons
    }
    else {
        $hasCostumeField = $false
        $hasExplicitSentStatus = $false
        $legacyModels = @()
        foreach ($rawLine in $lines) {
            $line = $rawLine.Trim()
            if ($line -eq "" -or $line.StartsWith("#")) { continue }
            $colonIdx = $line.IndexOf([char]0x003A)
            if ($colonIdx -lt 0) { $colonIdx = $line.IndexOf([char]0xFF1A) }
            if ($colonIdx -ge 0) {
                $key = $line.Substring(0, $colonIdx).Trim()
                $val = $line.Substring($colonIdx + 1).Trim()
                $kDate = "撮影日"
                $kDateTypo = Get-Tag @(0x64EE, 0x5F71, 0x65E5)
                $kCat = "撮影区分"
                $kCatTypo = Get-Tag @(0x64EE, 0x5F71, 0x533A, 0x5206)
                $kDiv = "区分"
                $kEv = "イベント名"
                $kSaiName = "催事・場所名"
                $kStsName = "スタジオ名"
                $kAseName = "併せ名"
                $kPlcName = "場所"
                $kPlcTypo = Get-Tag @(0x5834, 0x6245)
                $kCosName = "衣装名ORキャラ名"
                $kCharOnly = "キャラ名"
                $kCosOnly = "衣装"
                $kModel = "モデル"
                $kModelInfo = "モデル情報"
                $kShare = "共有URL"
                $kGiga = "ギガファイル便URL"
                $kGigaTypo = Get-Tag @(0x30AE, 0x30AC, 0x30D5, 0x30A1, 0x30A4, 0xEB, 0x0055, 0x0052, 0x004C)
                $kMega = "MEGAリンク"
                $kMegaU = "MEGA共有URL"
                $kPass = "DLパスワード"
                $kPass2 = "パスワード"
                $kExp1 = "保持期限"
                $kExp2 = "保持期間"
                $kSent = "送付状況"
                $kSentD = "データ送付状況"
                $kSentDon = "送付済"
                $kSentDonF = "送付済み"
                $kStatus = "状態"
                $kStatusS = "ステータス"
                $kComment = "コメント"
                $kMemo = "メモ"
                $kMemoTypo = Get-Tag @(0x30E1, 0x30ED)
                $kUpdTime = "最終更新日時"

                if ($key -eq $kDate -or $key -eq $kDateTypo -or $key -eq "ShootDate") { $info.ShootDate = $val; $info.DateStr = $val }
                elseif ($key -eq $kCat -or $key -eq $kCatTypo -or $key -eq $kDiv -or $key -eq "Category") { if ($val -ne "") { $info.Category = $val } }
                elseif ($key -eq $kEv -or $key -eq $kSaiName -or $key -eq $kStsName -or $key -eq $kAseName -or $key -eq $kPlcName -or $key -eq $kPlcTypo -or $key -eq "EventName") { $info.EventName = $val }
                elseif ($key -eq $kCosName -or $key -eq $kCharOnly -or $key -eq $kCosOnly -or $key -eq "CostumeOrChar") {
                    $info.CostumeOrChar = $val
                    $hasCostumeField = $true
                }
                elseif ($key -eq $kModel -or $key -eq $kModelInfo -or $key.StartsWith("Model") -or $key -eq "Models") {
                    if ($val -ne "") {
                        $parts = $val.Split('|')
                        $mName = ConvertTo-SafeCleanModelName $parts[0].Trim()
                        $mX = if ($parts.Length -ge 2) { ConvertTo-SafeNormalizedX $parts[1].Trim() } else { "" }
                        $mChar = if ($parts.Length -ge 3) { $parts[2].Trim() } else { "" }
                        $mXUrl = if ([string]::IsNullOrWhiteSpace($mX)) { "" } else { "https://x.com/" + $mX.TrimStart('@') }
                        $legacyModels += @{ Name = $mName; CostumeOrChar = $mChar; XAccount = $mX; XUrl = $mXUrl; Comment = "" }
                    }
                }
                elseif ($key -eq $kShare -or $key -eq $kGiga -or $key -eq $kGigaTypo -or $key -eq "URL" -or $key -eq "ShareUrl") { $info.ShareUrl = $val; $info.GigaFileLink = $val }
                elseif ($key -eq $kMega -or $key -eq $kMegaU) { $info.MegaLink = $val }
                elseif ($key -eq $kPass -or $key -eq $kPass2 -or $key -eq "DlPassword") { $info.DlPassword = $val }
                elseif ($key -eq $kExp1 -or $key -eq $kExp2 -or $key -eq "GigaFileExpiry") { $info.GigaFileExpiry = $val }
                elseif ($key -eq $kSent -or $key -eq $kSentD -or $key -eq $kSentDon -or $key -eq $kSentDonF -or $key -eq "IsSent") {
                    if ($val -ne "") { $hasExplicitSentStatus = $true }
                    $sentDone = "送付済み"
                    $info.IsSent = ($val -eq "True" -or $val -eq $sentDone -or $val -eq $kSentDon -or $val -eq "1" -or $val -eq [string][char]0x25CF)
                    $info.SentStatus = if ($info.IsSent) { $sentDone } else { "未送付" }
                }
                elseif ($key -eq $kStatus -or $key -eq $kStatusS -or $key -eq "Status") { if ($val -ne "") { $info.Status = $val } }
                elseif ($key -eq $kComment -or $key -eq $kMemo -or $key -eq $kMemoTypo -or $key -eq "Comment") { $info.Notes = $val; $info.Comment = $val }
                elseif ($key -eq $kUpdTime -or $key -eq "UpdatedAt") { $info.UpdatedAt = $val }
            }
        }
        if (-not $hasCostumeField -and $info.CostumeOrChar -eq "" -and $info.Comment -ne "") {
            $info.CostumeOrChar = $info.Comment
            $info.Comment = ""
            $info.Notes = ""
        }
        $persons = New-Object System.Collections.Generic.List[hashtable]
        if (@($legacyModels).Count -gt 0) {
            foreach ($lm in $legacyModels) {
                if ([string]::IsNullOrWhiteSpace($lm.CostumeOrChar) -and -not [string]::IsNullOrWhiteSpace($info.CostumeOrChar)) {
                    $lm.CostumeOrChar = $info.CostumeOrChar
                }
                $persons.Add($lm)
            }
        } else {
            $persons.Add(@{ Name = ""; CostumeOrChar = $info.CostumeOrChar; XAccount = ""; XUrl = ""; Comment = $info.Comment })
        }
        $info.Persons = $persons
    }

    if ([string]::IsNullOrWhiteSpace($info.ShareUrl) -and -not [string]::IsNullOrWhiteSpace($info.GigaFileLink)) {
        $info.ShareUrl = $info.GigaFileLink
    } elseif ([string]::IsNullOrWhiteSpace($info.GigaFileLink) -and -not [string]::IsNullOrWhiteSpace($info.ShareUrl)) {
        $info.GigaFileLink = $info.ShareUrl
    }
    $sentNot = Get-Tag @(0x672A, 0x9001, 0x4ED8)
    $sentDone = Get-Tag @(0x9001, 0x4ED8, 0x6E08, 0x307F)
    if ((-not $hasExplicitSentStatus) -and (-not [string]::IsNullOrWhiteSpace($info.GigaFileLink)) -and ($info.SentStatus -eq $sentNot)) {
        $info.SentStatus = $sentDone
        $info.IsSent = $true
    }
    $modelsArr = @()
    foreach ($p in $info.Persons) {
        if ($null -eq $p) { continue }
        $pNm = if ($p -is [System.Collections.IDictionary] -and $p.Contains("Name")) { [string]$p["Name"] } else { "" }
        $pXa = if ($p -is [System.Collections.IDictionary] -and $p.Contains("XAccount")) { [string]$p["XAccount"] } else { "" }
        $pXu = if ($p -is [System.Collections.IDictionary] -and $p.Contains("XUrl")) { [string]$p["XUrl"] } else { "" }
        if ([string]::IsNullOrWhiteSpace($pXu) -and -not [string]::IsNullOrWhiteSpace($pXa)) {
            $pXu = "https://x.com/" + $pXa.TrimStart('@')
        }
        $pCh = if ($p -is [System.Collections.IDictionary] -and $p.Contains("CostumeOrChar")) { [string]$p["CostumeOrChar"] } else { "" }
        if (-not [string]::IsNullOrWhiteSpace($pNm) -or -not [string]::IsNullOrWhiteSpace($pXa) -or -not [string]::IsNullOrWhiteSpace($pCh)) {
            $modelsArr += [pscustomobject]@{
                Name     = $pNm
                XId      = $pXa.TrimStart('@')
                XUrl     = $pXu
                CharName = $pCh
            }
        }
    }
    $info.Models = $modelsArr
    if ([string]::IsNullOrWhiteSpace($info.CostumeOrChar) -and @($info.Persons).Count -gt 0 -and $null -ne $info.Persons[0]) {
        $info.CostumeOrChar = if ($info.Persons[0] -is [System.Collections.IDictionary] -and $info.Persons[0].Contains("CostumeOrChar")) { [string]$info.Persons[0]["CostumeOrChar"] } else { "" }
    }
    $hasAnyInfo = (-not [string]::IsNullOrWhiteSpace($info.EventName)) -or (@($modelsArr).Count -gt 0) -or (-not [string]::IsNullOrWhiteSpace($info.CostumeOrChar))
    if ($hasAnyInfo) {
        $info.Status = "登録済"
        $info.IsRegistered = $true
    }
    $info.Comment = $info.Notes

    # 既存データの自動マイグレーション: 【X】がURL記載・【X_URL】未記載・または旧文字コード誤記タグを含む場合はアクセス時に自動修正
    $needsXMigration = $false
    if ($isBracketFormat) {
        if ($seenLegacyTypoTag -or $seenXTagWithUrl -or $seenEmptyXWithUrl -or $seenMismatchedXUrl -or ($seenXUrlTagCount -lt $info.Persons.Count)) {
            $needsXMigration = $true
        }
    } else {
        foreach ($p in $info.Persons) {
            if ($null -ne $p -and $p -is [System.Collections.IDictionary] -and $p.Contains("XAccount") -and -not [string]::IsNullOrWhiteSpace([string]$p["XAccount"])) {
                $needsXMigration = $true
                break
            }
        }
    }
    if ($needsXMigration) {
        try {
            $saveDir = Split-Path -Parent $txtPath
            if (-not [string]::IsNullOrWhiteSpace($saveDir) -and (Test-Path -LiteralPath $saveDir)) {
                [void](Write-PhotoInfoTxt -FolderPath $saveDir -Info $info -FilePath $txtPath -PreserveUpdatedAt)
            }
        } catch {
            # 読み取り専用ドライブやロック時は読み取り結果を優先して継続
        }
    }

    return $info
}

function Write-PhotoInfoTxt {
    param(
        [Parameter(Mandatory=$true)][string]$FolderPath,
        [Parameter(Mandatory=$true)]$Info,
        [string]$FilePath = "",
        [switch]$PreserveUpdatedAt
    )
    $txtPath = if (-not [string]::IsNullOrWhiteSpace($FilePath)) { $FilePath } else { Join-Path $FolderPath "写真情報.txt" }
    $parentDir = Split-Path -Parent $txtPath
    if (-not [string]::IsNullOrWhiteSpace($parentDir) -and -not (Test-Path -LiteralPath $parentDir)) {
        throw "Target folder not found: $parentDir"
    }
    $nowStr = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")

    $getProp = {
        param([object]$Obj, [string]$Key, [string]$Fallback = "")
        if ($null -eq $Obj) { return $Fallback }
        if ($Obj -is [System.Collections.IDictionary]) {
            if ($Obj.Contains($Key) -and $null -ne $Obj[$Key]) { return [string]$Obj[$Key] }
        } else {
            $p = $Obj.PSObject.Properties[$Key]
            if ($null -ne $p -and $null -ne $p.Value) { return [string]$p.Value }
        }
        return $Fallback
    }

    $catVal   = & $getProp $Info "Category" ""
    $dateVal  = & $getProp $Info "DateStr" (& $getProp $Info "ShootDate" "")
    $eventVal = & $getProp $Info "EventName" ""
    $megaVal  = & $getProp $Info "MegaLink" ""
    $gigaVal  = & $getProp $Info "GigaFileLink" (& $getProp $Info "ShareUrl" "")
    $dlPwVal  = & $getProp $Info "DlPassword" ""
    $expVal   = & $getProp $Info "GigaFileExpiry" ""
    $sentVal  = & $getProp $Info "SentStatus" ""
    $sentDone = Get-Tag @(0x9001, 0x4ED8, 0x6E08, 0x307F)
    $sentDoneAlt = Get-Tag @(0x9001, 0x4ED8, 0x6E08)
    $sentNot = Get-Tag @(0x672A, 0x9001, 0x4ED8)
    if ($sentVal -eq $sentDoneAlt) { $sentVal = $sentDone }
    if ([string]::IsNullOrWhiteSpace($sentVal)) {
        $isSentFlag = $false
        if ($Info -is [System.Collections.IDictionary] -and $Info.Contains("IsSent")) { $isSentFlag = [bool]$Info["IsSent"] }
        elseif ($null -ne $Info.PSObject.Properties["IsSent"]) { $isSentFlag = [bool]$Info.IsSent }
        $sentVal = if ($isSentFlag -or -not [string]::IsNullOrWhiteSpace($gigaVal)) { $sentDone } else { $sentNot }
    }
    $memoVal  = & $getProp $Info "Notes" (& $getProp $Info "Comment" "")

    $personsList = New-Object System.Collections.ArrayList
    $rawPersons = if ($Info -is [System.Collections.IDictionary] -and $Info.Contains("Persons")) { $Info["Persons"] }
                  elseif ($null -ne $Info.PSObject.Properties["Persons"]) { $Info.Persons }
                  else { $null }

    $personItems = New-Object System.Collections.ArrayList
    if ($null -ne $rawPersons) {
        if (($rawPersons -is [System.Collections.IDictionary]) -or ($rawPersons -is [PSCustomObject])) {
            [void]$personItems.Add($rawPersons)
        } elseif ($rawPersons -is [System.Collections.IEnumerable] -and -not ($rawPersons -is [string])) {
            foreach ($rpItem in $rawPersons) {
                if ($null -ne $rpItem) {
                    if (($rpItem -is [System.Collections.IDictionary]) -or ($rpItem -is [PSCustomObject])) {
                        [void]$personItems.Add($rpItem)
                    } elseif (($rpItem -is [System.Collections.IEnumerable]) -and -not ($rpItem -is [string])) {
                        foreach ($subRp in $rpItem) {
                            if ($null -ne $subRp) { [void]$personItems.Add($subRp) }
                        }
                    } else {
                        [void]$personItems.Add($rpItem)
                    }
                }
            }
        } else {
            [void]$personItems.Add($rawPersons)
        }
    }

    if ($personItems.Count -gt 0) {
        foreach ($rp in $personItems) {
            $rawXAcc = & $getProp $rp "XAccount" (& $getProp $rp "XId" "")
            $rawXUrl = & $getProp $rp "XUrl" ""
            $normX = ConvertTo-SafeNormalizedX $rawXAcc
            if ([string]::IsNullOrWhiteSpace($normX) -and -not [string]::IsNullOrWhiteSpace($rawXUrl)) {
                $normX = ConvertTo-SafeNormalizedX $rawXUrl
            }
            $finalXUrl = if (-not [string]::IsNullOrWhiteSpace($normX)) { "https://x.com/" + $normX.TrimStart('@') } else { $rawXUrl }
            [void]$personsList.Add(@{
                Name          = ConvertTo-SafeCleanModelName (& $getProp $rp "Name" "")
                CostumeOrChar = & $getProp $rp "CostumeOrChar" (& $getProp $rp "CharName" "")
                XAccount      = $normX
                XUrl          = $finalXUrl
                Comment       = & $getProp $rp "Comment" ""
            })
        }
    } else {
        $rawModels = if ($Info -is [System.Collections.IDictionary] -and $Info.Contains("Models")) { $Info["Models"] }
                     elseif ($null -ne $Info.PSObject.Properties["Models"]) { $Info.Models }
                     else { $null }
        $defCostume = & $getProp $Info "CostumeOrChar" ""
        if ($null -ne $rawModels -and @($rawModels).Count -gt 0) {
            foreach ($rm in $rawModels) {
                $c = & $getProp $rm "CharName" ""
                if ([string]::IsNullOrWhiteSpace($c)) { $c = $defCostume }
                $normX = ConvertTo-SafeNormalizedX (& $getProp $rm "XId" (& $getProp $rm "XUrl" ""))
                $finalXUrl = if ([string]::IsNullOrWhiteSpace($normX)) { "" } else { "https://x.com/" + $normX.TrimStart('@') }
                [void]$personsList.Add(@{
                    Name          = ConvertTo-SafeCleanModelName (& $getProp $rm "Name" "")
                    CostumeOrChar = $c
                    XAccount      = $normX
                    XUrl          = $finalXUrl
                    Comment       = ""
                })
            }
        } else {
            [void]$personsList.Add(@{
                Name          = ""
                CostumeOrChar = $defCostume
                XAccount      = ""
                XUrl          = ""
                Comment       = ""
            })
        }
    }

    $tCatTag   = "【撮影区分】"
    $tDateTag  = "【撮影日】"
    $tEvTag    = "【イベント名】"
    $tSentTag  = "【データ送付状況】"
    $tMegaTag  = "【MEGAリンク】"
    $tGigaTag  = "【ギガファイル便リンク】"
    $tDlPwTag  = "【DLパスワード】"
    $tExpTag   = "【保持期限】"
    $tMemoTag  = "【メモ】"
    $tUpdTag   = "【最終更新日時】"
    $tNameTag  = "【名前】"
    $tCosTag   = "【衣装・キャラ】"
    $tXTag     = "【X】"
    $tXUrlTag  = "【X_URL】"
    $tComTag   = "【コメント】"

    $existingUpd = & $getProp $Info "UpdatedAt" ""
    $updToWrite = if ($PreserveUpdatedAt -and -not [string]::IsNullOrWhiteSpace($existingUpd)) { $existingUpd } else { $nowStr }

    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("$tCatTag$catVal")
    [void]$sb.AppendLine("$tDateTag$dateVal")
    [void]$sb.AppendLine("$tEvTag$eventVal")
    [void]$sb.AppendLine("$tSentTag$sentVal")
    if (-not [string]::IsNullOrWhiteSpace($megaVal)) {
        [void]$sb.AppendLine("$tMegaTag$megaVal")
    }
    if (-not [string]::IsNullOrWhiteSpace($gigaVal)) {
        [void]$sb.AppendLine("$tGigaTag$gigaVal")
    }
    if (-not [string]::IsNullOrWhiteSpace($dlPwVal)) {
        [void]$sb.AppendLine("$tDlPwTag$dlPwVal")
    }
    if (-not [string]::IsNullOrWhiteSpace($expVal)) {
        [void]$sb.AppendLine("$tExpTag$expVal")
    }
    if (-not [string]::IsNullOrWhiteSpace($memoVal)) {
        [void]$sb.AppendLine("$tMemoTag$memoVal")
    }
    [void]$sb.AppendLine("$tUpdTag$updToWrite")
    [void]$sb.AppendLine("----------------------------------------")

    foreach ($p in $personsList) {
        $xAccount = [string]$p.XAccount
        $xUrl = if (-not [string]::IsNullOrWhiteSpace($xAccount)) { "https://x.com/" + $xAccount.TrimStart('@') } else { [string]$p.XUrl }
        [void]$sb.AppendLine("$tNameTag$($p.Name)")
        [void]$sb.AppendLine("$tCosTag$($p.CostumeOrChar)")
        [void]$sb.AppendLine("$tXTag$xAccount")
        [void]$sb.AppendLine("$tXUrlTag$xUrl")
        [void]$sb.AppendLine("$tComTag$($p.Comment)")
        [void]$sb.AppendLine("----------------------------------------")
    }

    $utf8Bom = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText($txtPath, $sb.ToString(), $utf8Bom)
    return $txtPath
}

function Read-PhotoInfoFile {
    param([Parameter(Mandatory=$true)][string]$FolderPath, [hashtable]$Config = @{})
    return Read-PhotoInfoTxt -FolderPath $FolderPath -Config $Config
}

function Get-PhotoInfoData {
    param([Parameter(Mandatory=$true)][string]$FolderPath, [hashtable]$Config = @{})
    return Read-PhotoInfoTxt -FolderPath $FolderPath -Config $Config
}

function Save-PhotoInfoData {
    param([Parameter(Mandatory=$true)][string]$FolderPath, [Parameter(Mandatory=$true)]$Data)
    return Write-PhotoInfoTxt -FolderPath $FolderPath -Info $Data
}
