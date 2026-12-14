#requires -Version 5.1
# ==============================================================================
# LedgerViewer.ps1 - Excel管理台帳 ツリービューア（全22項目・読み取り専用） (UTF-8 BOM / CRLF)
# ==============================================================================
param(
    [string]$ExcelPath = ""
)

Set-StrictMode -Version Latest

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($scriptDir)) { $scriptDir = $PSScriptRoot }
if ([string]::IsNullOrWhiteSpace($scriptDir)) { $scriptDir = "D:\PhotoTools" }

$configHelperPath    = Join-Path $scriptDir "common\ConfigHelper.ps1"
$excelHelperPath     = Join-Path $scriptDir "common\ExcelHelper.ps1"
$photoInfoHelperPath = Join-Path $scriptDir "common\PhotoInfoHelper.ps1"
$logHelperPath       = Join-Path $scriptDir "common\LogHelper.ps1"

if (Test-Path -LiteralPath $configHelperPath)    { . $configHelperPath }
if (Test-Path -LiteralPath $excelHelperPath)     { . $excelHelperPath }
if (Test-Path -LiteralPath $photoInfoHelperPath) { . $photoInfoHelperPath }
if (Test-Path -LiteralPath $logHelperPath)       { . $logHelperPath }

if (Get-Command Initialize-PhotoLogger -ErrorAction SilentlyContinue) {
    Initialize-PhotoLogger -RootDir $scriptDir | Out-Null
}

function Get-ViewerHeaders22 {
    if (Get-Command Get-PhotoLedgerHeaders -ErrorAction SilentlyContinue) {
        return @(Get-PhotoLedgerHeaders)
    }
    return @(
        "撮影日", "撮影区分", "催事・場所名", "衣装・キャラ名", "モデル名",
        "Xアカウント", "X_URL", "複数フォルダ", "データ送付状況", "コメント",
        "MEGAリンク", "ギガファイル便リンク", "相対パス", "フォルダ名",
        "取込フォルダ", "現像後フォルダ", "RAWフォルダ", "人物連番",
        "最終更新日時", "取込リンク", "現像後リンク", "RAWリンク"
    )
}

function Join-ViewerBaseAndRel {
    param([string]$BasePath, [string]$RelPath)
    $b = if ($null -ne $BasePath) { $BasePath.Trim() } else { "" }
    $r = if ($null -ne $RelPath) { $RelPath.Trim().TrimStart('\', '/') } else { "" }
    if ([string]::IsNullOrWhiteSpace($b) -or [string]::IsNullOrWhiteSpace($r)) { return "" }
    if ($b.EndsWith("\")) { return ($b + $r) }
    return ($b + "\" + $r)
}

function Strip-ViewerRelativeSuffix {
    param([string]$RawPath, [string]$RelPath)
    if ([string]::IsNullOrWhiteSpace($RawPath)) { return "" }
    $norm = $RawPath.Trim().TrimEnd('\')
    if ([string]::IsNullOrWhiteSpace($RelPath)) { return $norm }
    $suffix = "\" + $RelPath.Trim().Trim('\', '/')
    if ($norm.EndsWith($suffix, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $norm.Substring(0, $norm.Length - $suffix.Length).TrimEnd('\')
    }
    return $norm
}

function Get-ViewerYear {
    param([string]$ShootDate)
    if ([string]::IsNullOrWhiteSpace($ShootDate)) { return "" }
    $m = [regex]::Match($ShootDate, '(\d{4})')
    if ($m.Success) { return $m.Groups[1].Value }
    return ""
}

function Get-ViewerDateSortKey {
    param([string]$ShootDate)
    if ([string]::IsNullOrWhiteSpace($ShootDate)) { return "00000000" }
    $m = [regex]::Match($ShootDate, '(\d{4})[^\d]?(\d{1,2})[^\d]?(\d{1,2})')
    if ($m.Success) {
        return ("{0}{1:00}{2:00}" -f $m.Groups[1].Value, [int]$m.Groups[2].Value, [int]$m.Groups[3].Value)
    }
    return $ShootDate.Trim()
}

function Parse-ViewerIntSafe {
    param([string]$Raw)
    $outVal = 0
    if (-not [string]::IsNullOrWhiteSpace($Raw) -and [int]::TryParse($Raw.Trim(), [ref]$outVal)) {
        return $outVal
    }
    return 9999
}

function Test-ViewerSafeWebUrl {
    param([string]$UrlText)
    if ([string]::IsNullOrWhiteSpace($UrlText)) { return $false }
    $uriObj = $null
    if (-not [System.Uri]::TryCreate($UrlText.Trim(), [System.UriKind]::Absolute, [ref]$uriObj)) {
        return $false
    }
    return ($uriObj.Scheme -eq [System.Uri]::UriSchemeHttp -or $uriObj.Scheme -eq [System.Uri]::UriSchemeHttps)
}

function Resolve-ViewerXUrl {
    param($Rec)
    if ($null -eq $Rec) { return "" }
    if (-not [string]::IsNullOrWhiteSpace([string]$Rec.XUrl)) { return ([string]$Rec.XUrl).Trim() }
    $acct = ([string]$Rec.XAccount).Trim()
    if (-not [string]::IsNullOrWhiteSpace($acct)) {
        $handle = $acct.TrimStart('@')
        if (-not [string]::IsNullOrWhiteSpace($handle)) {
            return "https://x.com/$handle"
        }
    }
    return ""
}

function Read-ViewerLedgerRecords {
    param([string]$XlsxPath)
    $list = New-Object System.Collections.Generic.List[object]
    if ([string]::IsNullOrWhiteSpace($XlsxPath) -or -not (Test-Path -LiteralPath $XlsxPath)) {
        return ,$list
    }

    # Excel ロック回避のため必ず一時コピー経由で読み取り
    $tempCopy = Join-Path ([System.IO.Path]::GetTempPath()) ("pt_view_" + [Guid]::NewGuid().ToString("N") + ".xlsx")
    try {
        $srcFs = [System.IO.File]::Open($XlsxPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, ([System.IO.FileShare]::ReadWrite -bor [System.IO.FileShare]::Delete))
        try {
            $dstFs = [System.IO.File]::Open($tempCopy, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
            try {
                $srcFs.CopyTo($dstFs)
            } finally {
                $dstFs.Dispose()
            }
        } finally {
            $srcFs.Dispose()
        }

        $matrix = New-Object System.Collections.Generic.List[object]
        if ($null -ne ([System.Management.Automation.PSTypeName]'PhotoToolsFastXlsxV3').Type) {
            $rawRows = [PhotoToolsFastXlsxV3]::ReadRows($tempCopy)
            if ($null -ne $rawRows) {
                for ($ri = 0; $ri -lt $rawRows.Length; $ri++) {
                    [void]$matrix.Add($rawRows[$ri])
                }
            }
        } else {
            $fallbackRows = @(Read-XlsxRows -XlsxPath $tempCopy)
            for ($ri = 0; $ri -lt $fallbackRows.Count; $ri++) {
                [void]$matrix.Add($fallbackRows[$ri])
            }
        }
        if ($matrix.Count -le 1) { return ,$list }

        $hdr = @($matrix[0])
        $h16 = if ($hdr.Count -gt 16 -and $null -ne $hdr[16]) { [string]$hdr[16] } else { "" }
        $isLegacy18 = ([string]::IsNullOrWhiteSpace($h16) -or $h16 -eq "人物連番")

        for ($r = 1; $r -lt $matrix.Count; $r++) {
            $raw = @($matrix[$r])
            $c = New-Object string[] 22
            for ($ci = 0; $ci -lt 22; $ci++) {
                $c[$ci] = if ($ci -lt $raw.Count -and $null -ne $raw[$ci]) { [string]$raw[$ci] } else { "" }
            }
            $allBlank = $true
            for ($ci = 0; $ci -lt 22; $ci++) {
                if (-not [string]::IsNullOrWhiteSpace($c[$ci])) { $allBlank = $false; break }
            }
            if ($allBlank) { continue }

            $rel = $c[12].Trim()
            if ($isLegacy18) {
                $impBase = Strip-ViewerRelativeSuffix -RawPath $c[14] -RelPath $rel
                $devBase = Strip-ViewerRelativeSuffix -RawPath $c[15] -RelPath $rel
                $rawBase = ""
                $pIdx    = if ([string]::IsNullOrWhiteSpace($c[16])) { "1" } else { $c[16].Trim() }
                $updAt   = $c[17]
            } else {
                $impBase = Strip-ViewerRelativeSuffix -RawPath $c[14] -RelPath $rel
                $devBase = Strip-ViewerRelativeSuffix -RawPath $c[15] -RelPath $rel
                $rawBase = Strip-ViewerRelativeSuffix -RawPath $c[16] -RelPath $rel
                $pIdx    = if ([string]::IsNullOrWhiteSpace($c[17])) { "1" } else { $c[17].Trim() }
                $updAt   = $c[18]
            }

            $impLink = Join-ViewerBaseAndRel -BasePath $impBase -RelPath $rel
            $devLink = Join-ViewerBaseAndRel -BasePath $devBase -RelPath $rel
            $rawLink = Join-ViewerBaseAndRel -BasePath $rawBase -RelPath $rel
            $sentVal = if ([string]::IsNullOrWhiteSpace($c[8])) { "未送付" } else { $c[8].Trim() }

            $vals22 = [string[]]@(
                $c[0], $c[1], $c[2], $c[3], $c[4],
                $c[5], $c[6], $c[7], $sentVal, $c[9],
                $c[10], $c[11], $rel, $c[13],
                $impBase, $devBase, $rawBase, $pIdx,
                $updAt, $impLink, $devLink, $rawLink
            )

            $rec = [PSCustomObject]@{
                ShootDate        = $c[0]
                Category         = $c[1]
                EventName        = $c[2]
                CostumeOrChar    = $c[3]
                ModelName        = $c[4]
                XAccount         = $c[5]
                XUrl             = $c[6]
                MultiFolder      = $c[7]
                SentStatus       = $sentVal
                Comment          = $c[9]
                MegaLink         = $c[10]
                GigaFileLink     = $c[11]
                RelativePath     = $rel
                FolderName       = $c[13]
                ImportBaseFolder = $impBase
                DevBaseFolder    = $devBase
                RawBaseFolder    = $rawBase
                PersonIndex      = $pIdx
                UpdatedAt        = $updAt
                ImportLink       = $impLink
                DevLink          = $devLink
                RawLink          = $rawLink
                Values22         = $vals22
                SearchBlob       = ($vals22 -join " ")
                UniqueKey        = ("{0}|{1}|{2}" -f $rel.Trim('\', '/').ToLowerInvariant(), $c[4].Trim().ToLowerInvariant(), $pIdx)
            }
            [void]$list.Add($rec)
        }
    } finally {
        if (Test-Path -LiteralPath $tempCopy) {
            try { Remove-Item -LiteralPath $tempCopy -Force -ErrorAction SilentlyContinue } catch {}
        }
    }
    return ,$list
}

function Show-PhotoLedgerViewerGui {
    param(
        [string]$InitialExcelPath = ""
    )

    [System.Windows.Forms.Application]::EnableVisualStyles()

    $cfg = if (Get-Command Get-PhotoToolsConfig -ErrorAction SilentlyContinue) {
        Get-PhotoToolsConfig -RootDir $scriptDir
    } else {
        @{ ExcelPath = "G:\写真\現像後\写真管理一覧.xlsx" }
    }

    $defaultExcel = if (-not [string]::IsNullOrWhiteSpace($InitialExcelPath)) {
        $InitialExcelPath.Trim()
    } elseif (Get-Command Get-ExcelLedgerPathFromConfig -ErrorAction SilentlyContinue) {
        Get-ExcelLedgerPathFromConfig -Config $cfg
    } elseif ($cfg.ContainsKey("ExcelPath")) {
        [string]$cfg["ExcelPath"]
    } else {
        ""
    }

    $headers22 = Get-ViewerHeaders22
    $colWidths = @(
        215, 88, 175, 165, 130,
        120, 185, 76, 92, 180,
        195, 195, 160, 125,
        150, 150, 150, 68,
        135, 220, 220, 220
    )

    $script:ViewerExcelPath     = $defaultExcel
    $script:AllRecords          = New-Object System.Collections.Generic.List[object]
    $script:FilteredRecords     = New-Object System.Collections.Generic.List[object]
    $script:DisplayRows         = New-Object System.Collections.Generic.List[object]
    $script:CollapsedKeys       = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    $script:AllGroupKeys        = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    $script:SuppressFilter      = $false

    $form = New-Object System.Windows.Forms.Form
    $form.Text = "PhotoTools Excel管理台帳 ツリービューア (PS版)"
    $form.Size = New-Object System.Drawing.Size(1340, 840)
    $form.MinimumSize = New-Object System.Drawing.Size(1020, 620)
    $form.StartPosition = "CenterScreen"
    $form.Font = New-Object System.Drawing.Font("Meiryo UI", 9)
    $form.KeyPreview = $true
    try {
        $icoPath = Join-Path $scriptDir "icons\phototools.ico"
        if (Test-Path -LiteralPath $icoPath) { $form.Icon = New-Object System.Drawing.Icon($icoPath) }
    } catch {}

    # ヘッダー
    $pnlHeader = New-Object System.Windows.Forms.Panel
    $pnlHeader.Dock = "Top"
    $pnlHeader.Height = 56
    $pnlHeader.BackColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $form.Controls.Add($pnlHeader)

    $lblTitle = New-Object System.Windows.Forms.Label
    $lblTitle.Text = "Excel管理台帳 ツリービューア（全22項目・読み取り専用）"
    $lblTitle.Font = New-Object System.Drawing.Font("Meiryo UI", 11.5, [System.Drawing.FontStyle]::Bold)
    $lblTitle.ForeColor = [System.Drawing.Color]::White
    $lblTitle.Location = New-Object System.Drawing.Point(14, 7)
    $lblTitle.AutoSize = $true
    $pnlHeader.Controls.Add($lblTitle)

    $lblExcelPath = New-Object System.Windows.Forms.Label
    $lblExcelPath.Text = "参照対象: （読込中...）"
    $lblExcelPath.Font = New-Object System.Drawing.Font("Meiryo UI", 8.25)
    $lblExcelPath.ForeColor = [System.Drawing.Color]::FromArgb(203, 213, 225)
    $lblExcelPath.Location = New-Object System.Drawing.Point(15, 33)
    $lblExcelPath.Size = New-Object System.Drawing.Size(870, 18)
    $lblExcelPath.Anchor = "Top, Left, Right"
    $lblExcelPath.AutoEllipsis = $true
    $pnlHeader.Controls.Add($lblExcelPath)

    $btnSelectExcel = New-Object System.Windows.Forms.Button
    $btnSelectExcel.Text = "別Excelを参照..."
    $btnSelectExcel.Location = New-Object System.Drawing.Point(912, 12)
    $btnSelectExcel.Size = New-Object System.Drawing.Size(128, 32)
    $btnSelectExcel.Anchor = "Top, Right"
    $btnSelectExcel.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $btnSelectExcel.ForeColor = [System.Drawing.Color]::White
    $btnSelectExcel.FlatStyle = "Flat"
    $pnlHeader.Controls.Add($btnSelectExcel)

    $btnReload = New-Object System.Windows.Forms.Button
    $btnReload.Text = "再読込 (F5)"
    $btnReload.Location = New-Object System.Drawing.Point(1048, 12)
    $btnReload.Size = New-Object System.Drawing.Size(102, 32)
    $btnReload.Anchor = "Top, Right"
    $btnReload.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnReload.ForeColor = [System.Drawing.Color]::White
    $btnReload.FlatStyle = "Flat"
    $btnReload.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlHeader.Controls.Add($btnReload)

    $btnOpenExcelExt = New-Object System.Windows.Forms.Button
    $btnOpenExcelExt.Text = "閲覧用Excelを開く"
    $btnOpenExcelExt.Location = New-Object System.Drawing.Point(1158, 12)
    $btnOpenExcelExt.Size = New-Object System.Drawing.Size(154, 32)
    $btnOpenExcelExt.Anchor = "Top, Right"
    $btnOpenExcelExt.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
    $btnOpenExcelExt.ForeColor = [System.Drawing.Color]::White
    $btnOpenExcelExt.FlatStyle = "Flat"
    $pnlHeader.Controls.Add($btnOpenExcelExt)

    # 検索・フィルタバー
    $pnlFilter = New-Object System.Windows.Forms.Panel
    $pnlFilter.Dock = "Top"
    $pnlFilter.Height = 44
    $pnlFilter.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)
    $form.Controls.Add($pnlFilter)
    $pnlFilter.BringToFront()

    $lblSearch = New-Object System.Windows.Forms.Label
    $lblSearch.Text = "検索:"
    $lblSearch.Location = New-Object System.Drawing.Point(12, 13)
    $lblSearch.AutoSize = $true
    $pnlFilter.Controls.Add($lblSearch)

    $txtSearch = New-Object System.Windows.Forms.TextBox
    $txtSearch.Location = New-Object System.Drawing.Point(52, 10)
    $txtSearch.Size = New-Object System.Drawing.Size(256, 23)
    $pnlFilter.Controls.Add($txtSearch)

    $lblYear = New-Object System.Windows.Forms.Label
    $lblYear.Text = "年:"
    $lblYear.Location = New-Object System.Drawing.Point(318, 13)
    $lblYear.AutoSize = $true
    $pnlFilter.Controls.Add($lblYear)

    $cmbYear = New-Object System.Windows.Forms.ComboBox
    $cmbYear.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbYear.Location = New-Object System.Drawing.Point(344, 10)
    $cmbYear.Size = New-Object System.Drawing.Size(86, 23)
    [void]$cmbYear.Items.Add("すべて")
    $cmbYear.SelectedIndex = 0
    $pnlFilter.Controls.Add($cmbYear)

    $lblCategory = New-Object System.Windows.Forms.Label
    $lblCategory.Text = "区分:"
    $lblCategory.Location = New-Object System.Drawing.Point(440, 13)
    $lblCategory.AutoSize = $true
    $pnlFilter.Controls.Add($lblCategory)

    $cmbCategory = New-Object System.Windows.Forms.ComboBox
    $cmbCategory.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbCategory.Location = New-Object System.Drawing.Point(478, 10)
    $cmbCategory.Size = New-Object System.Drawing.Size(112, 23)
    [void]$cmbCategory.Items.Add("すべて")
    $cmbCategory.SelectedIndex = 0
    $pnlFilter.Controls.Add($cmbCategory)

    $lblSent = New-Object System.Windows.Forms.Label
    $lblSent.Text = "送付:"
    $lblSent.Location = New-Object System.Drawing.Point(598, 13)
    $lblSent.AutoSize = $true
    $pnlFilter.Controls.Add($lblSent)

    $cmbSent = New-Object System.Windows.Forms.ComboBox
    $cmbSent.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbSent.Location = New-Object System.Drawing.Point(636, 10)
    $cmbSent.Size = New-Object System.Drawing.Size(96, 23)
    [void]$cmbSent.Items.AddRange(@("すべて", "未送付", "送付済み"))
    $cmbSent.SelectedIndex = 0
    $pnlFilter.Controls.Add($cmbSent)

    $lblLink = New-Object System.Windows.Forms.Label
    $lblLink.Text = "リンク:"
    $lblLink.Location = New-Object System.Drawing.Point(740, 13)
    $lblLink.AutoSize = $true
    $pnlFilter.Controls.Add($lblLink)

    $cmbLink = New-Object System.Windows.Forms.ComboBox
    $cmbLink.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    $cmbLink.Location = New-Object System.Drawing.Point(786, 10)
    $cmbLink.Size = New-Object System.Drawing.Size(124, 23)
    [void]$cmbLink.Items.AddRange(@("すべて", "リンクあり", "MEGAあり", "GigaFileあり", "リンクなし"))
    $cmbLink.SelectedIndex = 0
    $pnlFilter.Controls.Add($cmbLink)

    $btnClearFilter = New-Object System.Windows.Forms.Button
    $btnClearFilter.Text = "条件クリア"
    $btnClearFilter.Location = New-Object System.Drawing.Point(918, 9)
    $btnClearFilter.Size = New-Object System.Drawing.Size(82, 26)
    $pnlFilter.Controls.Add($btnClearFilter)

    $btnExpandAll = New-Object System.Windows.Forms.Button
    $btnExpandAll.Text = "すべて展開"
    $btnExpandAll.Location = New-Object System.Drawing.Point(1092, 9)
    $btnExpandAll.Size = New-Object System.Drawing.Size(102, 26)
    $btnExpandAll.Anchor = "Top, Right"
    $pnlFilter.Controls.Add($btnExpandAll)

    $btnCollapseAll = New-Object System.Windows.Forms.Button
    $btnCollapseAll.Text = "すべて折りたたむ"
    $btnCollapseAll.Location = New-Object System.Drawing.Point(1200, 9)
    $btnCollapseAll.Size = New-Object System.Drawing.Size(114, 26)
    $btnCollapseAll.Anchor = "Top, Right"
    $pnlFilter.Controls.Add($btnCollapseAll)

    # 下部ステータスバー
    $pnlStatus = New-Object System.Windows.Forms.Panel
    $pnlStatus.Dock = "Bottom"
    $pnlStatus.Height = 26
    $pnlStatus.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)
    $form.Controls.Add($pnlStatus)

    $lblStatus = New-Object System.Windows.Forms.Label
    $lblStatus.Text = "待機中"
    $lblStatus.Location = New-Object System.Drawing.Point(10, 5)
    $lblStatus.Size = New-Object System.Drawing.Size(860, 18)
    $lblStatus.Anchor = "Top, Left, Right"
    $lblStatus.AutoEllipsis = $true
    $lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $pnlStatus.Controls.Add($lblStatus)

    $lblCountSummary = New-Object System.Windows.Forms.Label
    $lblCountSummary.Text = "0件"
    $lblCountSummary.Location = New-Object System.Drawing.Point(880, 5)
    $lblCountSummary.Size = New-Object System.Drawing.Size(430, 18)
    $lblCountSummary.Anchor = "Top, Right"
    $lblCountSummary.TextAlign = "MiddleRight"
    $lblCountSummary.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5, [System.Drawing.FontStyle]::Bold)
    $lblCountSummary.ForeColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $pnlStatus.Controls.Add($lblCountSummary)

    # 中央 SplitContainer（上: 全22列ツリーテーブル / 下: 詳細パネル＋操作バー）
    $splitMain = New-Object System.Windows.Forms.SplitContainer
    $splitMain.Size = New-Object System.Drawing.Size(1320, 700)
    $splitMain.Orientation = [System.Windows.Forms.Orientation]::Horizontal
    $splitMain.SplitterWidth = 6
    $splitMain.Panel1MinSize = 180
    $splitMain.Panel2MinSize = 190
    $splitMain.SplitterDistance = 420
    $splitMain.Dock = "Fill"
    $form.Controls.Add($splitMain)
    $splitMain.BringToFront()

    # 右クリックメニュー
    $ctxGrid = New-Object System.Windows.Forms.ContextMenuStrip
    $mnuToggleNode     = $ctxGrid.Items.Add("このノードを展開 / 折りたたみ")
    [void]$ctxGrid.Items.Add("-")
    $mnuCopyCell       = $ctxGrid.Items.Add("選択セルの値をコピー")
    $mnuCopyRow        = $ctxGrid.Items.Add("選択行をコピー（全22項目・TSV）")
    $mnuCopyAllVisible = $ctxGrid.Items.Add("表示中一覧をすべてコピー（TSV）")
    [void]$ctxGrid.Items.Add("-")
    $mnuOpenDev        = $ctxGrid.Items.Add("現像後フォルダを開く")
    $mnuOpenImport     = $ctxGrid.Items.Add("取込フォルダを開く")
    $mnuOpenRaw        = $ctxGrid.Items.Add("RAWフォルダを開く")
    [void]$ctxGrid.Items.Add("-")
    $mnuOpenX          = $ctxGrid.Items.Add("X_URL をブラウザで開く")
    $mnuOpenMega       = $ctxGrid.Items.Add("MEGAリンク をブラウザで開く")
    $mnuOpenGiga       = $ctxGrid.Items.Add("ギガファイル便リンク をブラウザで開く")
    [void]$ctxGrid.Items.Add("-")
    $mnuLaunchEditor   = $ctxGrid.Items.Add("被写体プロパティ編集を開く")
    $mnuLaunchComposer = $ctxGrid.Items.Add("送付メッセージ作成を開く")
    $mnuLaunchWorkflow = $ctxGrid.Items.Add("日次ワークフローを開く")

    # メイングリッド（全22列）
    $dgvLedger = New-Object System.Windows.Forms.DataGridView
    $dgvLedger.Dock = "Fill"
    $dgvLedger.ReadOnly = $true
    $dgvLedger.AllowUserToAddRows = $false
    $dgvLedger.AllowUserToDeleteRows = $false
    $dgvLedger.AllowUserToOrderColumns = $false
    $dgvLedger.AllowUserToResizeRows = $false
    $dgvLedger.MultiSelect = $false
    $dgvLedger.RowHeadersVisible = $false
    $dgvLedger.SelectionMode = [System.Windows.Forms.DataGridViewSelectionMode]::FullRowSelect
    $dgvLedger.BackgroundColor = [System.Drawing.Color]::White
    $dgvLedger.BorderStyle = [System.Windows.Forms.BorderStyle]::None
    $dgvLedger.EnableHeadersVisualStyles = $false
    $dgvLedger.ColumnHeadersHeight = 28
    $dgvLedger.ColumnHeadersHeightSizeMode = [System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode]::DisableResizing
    $dgvLedger.ColumnHeadersDefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $dgvLedger.ColumnHeadersDefaultCellStyle.ForeColor = [System.Drawing.Color]::White
    $dgvLedger.ColumnHeadersDefaultCellStyle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5, [System.Drawing.FontStyle]::Bold)
    $dgvLedger.DefaultCellStyle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5)
    $dgvLedger.DefaultCellStyle.SelectionBackColor = [System.Drawing.Color]::FromArgb(219, 234, 254)
    $dgvLedger.DefaultCellStyle.SelectionForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $dgvLedger.GridColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
    $dgvLedger.RowTemplate.Height = 25
    $dgvLedger.ContextMenuStrip = $ctxGrid

    try {
        $piDb = $dgvLedger.GetType().GetProperty("DoubleBuffered", ([System.Reflection.BindingFlags]::Instance -bor [System.Reflection.BindingFlags]::NonPublic))
        if ($null -ne $piDb) { $piDb.SetValue($dgvLedger, $true, $null) }
    } catch {}

    for ($ci = 0; $ci -lt $headers22.Count; $ci++) {
        $col = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
        $col.Name = "col$ci"
        $col.HeaderText = if ($ci -eq 0) { "撮影日（ツリー階層）" } else { [string]$headers22[$ci] }
        $col.Width = if ($ci -lt $colWidths.Count) { [int]$colWidths[$ci] } else { 130 }
        $col.SortMode = [System.Windows.Forms.DataGridViewColumnSortMode]::NotSortable
        $col.ReadOnly = $true
        [void]$dgvLedger.Columns.Add($col)
    }
    if ($dgvLedger.Columns.Count -gt 0) {
        $dgvLedger.Columns[0].Frozen = $true
    }
    $splitMain.Panel1.Controls.Add($dgvLedger)

    # 下部詳細パネル
    $splitMain.Panel2.BackColor = [System.Drawing.Color]::WhiteSmoke
    $splitMain.Panel2.Padding = New-Object System.Windows.Forms.Padding(8, 4, 8, 6)

    $pnlDetailActions = New-Object System.Windows.Forms.Panel
    $pnlDetailActions.Dock = "Top"
    $pnlDetailActions.Height = 64
    $splitMain.Panel2.Controls.Add($pnlDetailActions)

    $flpRow1 = New-Object System.Windows.Forms.FlowLayoutPanel
    $flpRow1.Dock = "Top"
    $flpRow1.Height = 32
    $flpRow1.WrapContents = $false
    $pnlDetailActions.Controls.Add($flpRow1)

    $flpRow2 = New-Object System.Windows.Forms.FlowLayoutPanel
    $flpRow2.Dock = "Top"
    $flpRow2.Height = 32
    $flpRow2.WrapContents = $false
    $pnlDetailActions.Controls.Add($flpRow2)
    $flpRow2.BringToFront()

    $newActionBtn = {
        param([string]$Text, [int]$W, [int]$MarginRight = 6, [System.Drawing.Color]$Bg = [System.Drawing.Color]::Empty, [bool]$Bold = $false)
        $b = New-Object System.Windows.Forms.Button
        $b.Text = $Text
        $b.Size = New-Object System.Drawing.Size($W, 26)
        $b.Margin = New-Object System.Windows.Forms.Padding(0, 2, $MarginRight, 2)
        $b.Enabled = $false
        if ($Bg -ne [System.Drawing.Color]::Empty) {
            $b.BackColor = $Bg
            $b.ForeColor = [System.Drawing.Color]::White
            $b.FlatStyle = "Flat"
            $b.UseVisualStyleBackColor = $false
        }
        if ($Bold) {
            $b.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5, [System.Drawing.FontStyle]::Bold)
        }
        return $b
    }

    $btnOpenDev        = & $newActionBtn "現像後を開く" 116 6 ([System.Drawing.Color]::FromArgb(15, 118, 110)) $false
    $btnOpenImport     = & $newActionBtn "取込を開く" 106 6
    $btnOpenRaw        = & $newActionBtn "RAWを開く" 102 16
    $btnOpenX          = & $newActionBtn "Xを開く" 82 4
    $btnCopyX          = & $newActionBtn "Xコピー" 78 12
    $btnOpenMega       = & $newActionBtn "MEGA開く" 94 4
    $btnCopyMega       = & $newActionBtn "MEGAコピー" 96 12
    $btnOpenGiga       = & $newActionBtn "GigaFile開く" 110 4
    $btnCopyGiga       = & $newActionBtn "GigaFileコピー" 114 4
    $flpRow1.Controls.AddRange(@($btnOpenDev, $btnOpenImport, $btnOpenRaw, $btnOpenX, $btnCopyX, $btnOpenMega, $btnCopyMega, $btnOpenGiga, $btnCopyGiga))

    $btnLaunchEditor   = & $newActionBtn "被写体プロパティ編集" 172 6 ([System.Drawing.Color]::FromArgb(37, 99, 235)) $true
    $btnLaunchComposer = & $newActionBtn "送付メッセージ作成" 148 6 ([System.Drawing.Color]::FromArgb(14, 116, 144)) $true
    $btnLaunchWorkflow = & $newActionBtn "日次ワークフロー" 142 16
    $btnCopyCell       = & $newActionBtn "選択セルをコピー" 128 6
    $btnCopyRow        = & $newActionBtn "選択行コピー (全22項目)" 166 6
    $btnCopyFiltered   = & $newActionBtn "表示中一覧をTSVコピー" 176 4
    $btnCopyFiltered.Enabled = $true
    $flpRow2.Controls.AddRange(@($btnLaunchEditor, $btnLaunchComposer, $btnLaunchWorkflow, $btnCopyCell, $btnCopyRow, $btnCopyFiltered))

    $lblDetailHeader = New-Object System.Windows.Forms.Label
    $lblDetailHeader.Dock = "Top"
    $lblDetailHeader.Height = 22
    $lblDetailHeader.Font = New-Object System.Drawing.Font("Meiryo UI", 8.75, [System.Drawing.FontStyle]::Bold)
    $lblDetailHeader.ForeColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $lblDetailHeader.TextAlign = "MiddleLeft"
    $lblDetailHeader.Text = "選択行の全22項目詳細（各項目のダブルクリックで値をコピー）"
    $splitMain.Panel2.Controls.Add($lblDetailHeader)
    $lblDetailHeader.BringToFront()

    $tblDetail = New-Object System.Windows.Forms.TableLayoutPanel
    $tblDetail.Dock = "Fill"
    $tblDetail.ColumnCount = 2
    $tblDetail.RowCount = 1
    [void]$tblDetail.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 50)))
    [void]$tblDetail.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 50)))
    [void]$tblDetail.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 100)))
    $splitMain.Panel2.Controls.Add($tblDetail)
    $tblDetail.BringToFront()

    $makeDetailGrid = {
        param([int]$RightMargin, [int]$LeftMargin)
        $g = New-Object System.Windows.Forms.DataGridView
        $g.Dock = "Fill"
        $g.Margin = New-Object System.Windows.Forms.Padding($LeftMargin, 0, $RightMargin, 0)
        $g.ReadOnly = $true
        $g.AllowUserToAddRows = $false
        $g.AllowUserToDeleteRows = $false
        $g.AllowUserToResizeRows = $false
        $g.MultiSelect = $false
        $g.RowHeadersVisible = $false
        $g.ColumnHeadersVisible = $false
        $g.SelectionMode = [System.Windows.Forms.DataGridViewSelectionMode]::FullRowSelect
        $g.BackgroundColor = [System.Drawing.Color]::White
        $g.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
        $g.GridColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
        $g.DefaultCellStyle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5)
        $g.DefaultCellStyle.WrapMode = [System.Windows.Forms.DataGridViewTriState]::True
        $g.DefaultCellStyle.SelectionBackColor = [System.Drawing.Color]::FromArgb(224, 242, 254)
        $g.DefaultCellStyle.SelectionForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
        $g.AutoSizeRowsMode = [System.Windows.Forms.DataGridViewAutoSizeRowsMode]::AllCells

        $ck = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
        $ck.Width = 132
        $ck.ReadOnly = $true
        $ck.SortMode = [System.Windows.Forms.DataGridViewColumnSortMode]::NotSortable
        $ck.DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)
        $ck.DefaultCellStyle.ForeColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
        $ck.DefaultCellStyle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.25, [System.Drawing.FontStyle]::Bold)

        $cv = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
        $cv.AutoSizeMode = [System.Windows.Forms.DataGridViewAutoSizeColumnMode]::Fill
        $cv.ReadOnly = $true
        $cv.SortMode = [System.Windows.Forms.DataGridViewColumnSortMode]::NotSortable

        [void]$g.Columns.Add($ck)
        [void]$g.Columns.Add($cv)
        return $g
    }

    $dgvDetailLeft  = & $makeDetailGrid 4 0
    $dgvDetailRight = & $makeDetailGrid 0 4
    $tblDetail.Controls.Add($dgvDetailLeft, 0, 0)
    $tblDetail.Controls.Add($dgvDetailRight, 1, 0)

    # ==========================================================================
    # ヘルパー・描画ロジック
    # ==========================================================================
    $copyWithFeedback = {
        param([string]$Text, [string]$Label)
        if ([string]::IsNullOrEmpty($Text)) {
            $lblStatus.Text = "$Label は空のためコピーしませんでした。"
            return
        }
        try {
            [System.Windows.Forms.Clipboard]::SetText($Text)
            $lblStatus.Text = "コピーしました: $Label"
        } catch {
            $lblStatus.Text = "コピーに失敗しました: $($_.Exception.Message)"
        }
    }

    $openFolderSafe = {
        param([string]$FolderPath, [string]$Label)
        if ([string]::IsNullOrWhiteSpace($FolderPath) -or -not (Test-Path -LiteralPath $FolderPath -PathType Container)) {
            [System.Windows.Forms.MessageBox]::Show($form, "$Label が見つかりません:`r`n$FolderPath", "フォルダ未検出", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        try {
            Start-Process -FilePath "explorer.exe" -ArgumentList ('"' + $FolderPath + '"')
            $lblStatus.Text = "$Label を開きました: $FolderPath"
        } catch {
            [System.Windows.Forms.MessageBox]::Show($form, "$Label を開けませんでした:`r`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    }

    $openWebUrlSafe = {
        param([string]$UrlText, [string]$Label)
        if (-not (Test-ViewerSafeWebUrl -UrlText $UrlText)) {
            [System.Windows.Forms.MessageBox]::Show($form, "$Label が有効なURL（http/https）ではありません。", "URL確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
            return
        }
        try {
            Start-Process -FilePath $UrlText.Trim()
            $lblStatus.Text = "$Label をブラウザで開きました。"
        } catch {
            [System.Windows.Forms.MessageBox]::Show($form, "$Label の起動に失敗しました:`r`n$($_.Exception.Message)", "起動エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    }

    $resolvePreferredFolder = {
        param($Rec)
        if ($null -eq $Rec) { return "" }
        if (-not [string]::IsNullOrWhiteSpace([string]$Rec.DevLink) -and (Test-Path -LiteralPath ([string]$Rec.DevLink) -PathType Container)) { return [string]$Rec.DevLink }
        if (-not [string]::IsNullOrWhiteSpace([string]$Rec.ImportLink) -and (Test-Path -LiteralPath ([string]$Rec.ImportLink) -PathType Container)) { return [string]$Rec.ImportLink }
        if (-not [string]::IsNullOrWhiteSpace([string]$Rec.RawLink) -and (Test-Path -LiteralPath ([string]$Rec.RawLink) -PathType Container)) { return [string]$Rec.RawLink }
        return ""
    }

    $resolveDateFolder = {
        param($Rec)
        $pref = & $resolvePreferredFolder $Rec
        if ([string]::IsNullOrWhiteSpace($pref)) { return "" }
        $leaf = Split-Path -Leaf $pref
        if ($leaf -match '^\d{4}[-_]\d{2}[-_]\d{2}') { return $pref }
        $parent = Split-Path -Parent $pref
        if (-not [string]::IsNullOrWhiteSpace($parent) -and (Test-Path -LiteralPath $parent -PathType Container)) {
            $pLeaf = Split-Path -Leaf $parent
            if ($pLeaf -match '^\d{4}[-_]\d{2}[-_]\d{2}') { return $parent }
        }
        return $pref
    }

    $getSelectedDisplayRow = {
        if ($null -eq $dgvLedger.CurrentRow) { return $null }
        return $dgvLedger.CurrentRow.Tag
    }

    $setActionState = {
        param($Rec)
        $hasRow = ($null -ne $Rec)
        $hasDev = ($hasRow -and -not [string]::IsNullOrWhiteSpace([string]$Rec.DevLink) -and (Test-Path -LiteralPath ([string]$Rec.DevLink) -PathType Container))
        $hasImp = ($hasRow -and -not [string]::IsNullOrWhiteSpace([string]$Rec.ImportLink) -and (Test-Path -LiteralPath ([string]$Rec.ImportLink) -PathType Container))
        $hasRaw = ($hasRow -and -not [string]::IsNullOrWhiteSpace([string]$Rec.RawLink) -and (Test-Path -LiteralPath ([string]$Rec.RawLink) -PathType Container))

        $xUrl    = if ($hasRow) { Resolve-ViewerXUrl -Rec $Rec } else { "" }
        $megaUrl = if ($hasRow) { ([string]$Rec.MegaLink).Trim() } else { "" }
        $gigaUrl = if ($hasRow) { ([string]$Rec.GigaFileLink).Trim() } else { "" }

        $hasX    = Test-ViewerSafeWebUrl -UrlText $xUrl
        $hasMega = Test-ViewerSafeWebUrl -UrlText $megaUrl
        $hasGiga = Test-ViewerSafeWebUrl -UrlText $gigaUrl
        $hasDir  = ($hasDev -or $hasImp -or $hasRaw)

        $btnOpenDev.Enabled        = $hasDev
        $btnOpenImport.Enabled     = $hasImp
        $btnOpenRaw.Enabled        = $hasRaw
        $btnOpenX.Enabled          = $hasX
        $btnCopyX.Enabled          = ($hasRow -and (-not [string]::IsNullOrWhiteSpace($xUrl) -or -not [string]::IsNullOrWhiteSpace([string]$Rec.XAccount)))
        $btnOpenMega.Enabled       = $hasMega
        $btnCopyMega.Enabled       = ($hasRow -and -not [string]::IsNullOrWhiteSpace($megaUrl))
        $btnOpenGiga.Enabled       = $hasGiga
        $btnCopyGiga.Enabled       = ($hasRow -and -not [string]::IsNullOrWhiteSpace($gigaUrl))
        $btnLaunchEditor.Enabled   = $hasDir
        $btnLaunchComposer.Enabled = $hasDir
        $btnLaunchWorkflow.Enabled = $hasDir
        $btnCopyCell.Enabled       = ($null -ne $dgvLedger.CurrentCell)
        $btnCopyRow.Enabled        = $hasRow

        $mnuOpenDev.Enabled        = $hasDev
        $mnuOpenImport.Enabled     = $hasImp
        $mnuOpenRaw.Enabled        = $hasRaw
        $mnuOpenX.Enabled          = $hasX
        $mnuOpenMega.Enabled       = $hasMega
        $mnuOpenGiga.Enabled       = $hasGiga
        $mnuLaunchEditor.Enabled   = $hasDir
        $mnuLaunchComposer.Enabled = $hasDir
        $mnuLaunchWorkflow.Enabled = $hasDir
    }

    $updateDetailPanel = {
        $dr = & $getSelectedDisplayRow
        $dgvDetailLeft.Rows.Clear()
        $dgvDetailRight.Rows.Clear()

        if ($null -eq $dr) {
            $lblDetailHeader.Text = "選択行の全22項目詳細（データ行を選択すると詳細と操作が表示されます）"
            & $setActionState $null
            return
        }

        if ($dr.Kind -ne "DataRow" -or $null -eq $dr.Data) {
            $lblDetailHeader.Text = "グループサマリー: $($dr.SummaryTitle)（ダブルクリックまたは先頭列クリックで展開/折りたたみ）"
            [void]$dgvDetailLeft.Rows.Add("種別", $(if ($dr.Kind -eq "DateGroup") { "日付グループ" } else { "イベントグループ" }))
            [void]$dgvDetailLeft.Rows.Add("サマリー", [string]$dr.SummaryTitle)
            [void]$dgvDetailLeft.Rows.Add("配下レコード数", "$($dr.ChildCount) 件")
            [void]$dgvDetailLeft.Rows.Add("イベント数", "$($dr.EventCount) 件")
            [void]$dgvDetailLeft.Rows.Add("送付済み件数", "$($dr.SentCount) / $($dr.ChildCount) 件")
            & $setActionState $null
            $btnCopyCell.Enabled = ($null -ne $dgvLedger.CurrentCell)
            $btnCopyRow.Enabled = $true
            return
        }

        $rec = $dr.Data
        $dDisp = if ([string]::IsNullOrWhiteSpace([string]$rec.ShootDate)) { "日付なし" } else { [string]$rec.ShootDate }
        $eDisp = if ([string]::IsNullOrWhiteSpace([string]$rec.EventName)) { "イベントなし" } else { [string]$rec.EventName }
        $mDisp = if ([string]::IsNullOrWhiteSpace([string]$rec.ModelName)) { "モデル名なし" } else { [string]$rec.ModelName }
        $lblDetailHeader.Text = "選択行の全22項目詳細: $dDisp / $eDisp / $mDisp（項目ダブルクリックで値コピー）"

        for ($i = 0; $i -lt 11; $i++) {
            [void]$dgvDetailLeft.Rows.Add([string]$headers22[$i], [string]$rec.Values22[$i])
        }
        for ($i = 11; $i -lt 22; $i++) {
            [void]$dgvDetailRight.Rows.Add([string]$headers22[$i], [string]$rec.Values22[$i])
        }
        & $setActionState $rec
    }

    $resolveUniformText = {
        param([object[]]$Items, [string]$PropName)
        $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        $ordered = New-Object System.Collections.Generic.List[string]
        foreach ($it in @($Items)) {
            $v = ([string]$it.$PropName).Trim()
            if (-not [string]::IsNullOrWhiteSpace($v) -and $seen.Add($v)) {
                [void]$ordered.Add($v)
            }
        }
        if ($ordered.Count -eq 1) { return $ordered[0] }
        if ($ordered.Count -gt 1) {
            $take = if ($ordered.Count -gt 3) { $ordered.GetRange(0, 3) } else { $ordered }
            return ($take -join " / ")
        }
        return ""
    }

    $buildTreeRows = {
        param([bool]$ForceExpand)
        $script:DisplayRows.Clear()
        $script:AllGroupKeys.Clear()

        $sorted = @($script:FilteredRecords | Sort-Object `
            @{ Expression = { Get-ViewerDateSortKey -ShootDate ([string]$_.ShootDate) }; Descending = $true }, `
            @{ Expression = { ([string]$_.EventName).Trim() }; Ascending = $true }, `
            @{ Expression = { ([string]$_.RelativePath).Trim() }; Ascending = $true }, `
            @{ Expression = { Parse-ViewerIntSafe -Raw ([string]$_.PersonIndex) }; Ascending = $true }, `
            @{ Expression = { ([string]$_.ModelName).Trim() }; Ascending = $true })

        # 日付順にグループ化（Dictionary + List でソート順維持 & 数値キー誤認識防止）
        $dateMap = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        $dateOrder = New-Object System.Collections.Generic.List[string]
        foreach ($rec in $sorted) {
            $dk = ([string]$rec.ShootDate).Trim()
            if ([string]::IsNullOrWhiteSpace($dk)) { $dk = "（撮影日未設定）" }
            if (-not $dateMap.ContainsKey($dk)) {
                $dateMap[$dk] = New-Object System.Collections.Generic.List[object]
                [void]$dateOrder.Add($dk)
            }
            [void]$dateMap[$dk].Add($rec)
        }

        foreach ($dateKey in $dateOrder) {
            $dateList = $dateMap[$dateKey]
            $dateCount = $dateList.Count

            # 単一レコードの日付は親ノードを作らずそのままフラット表示
            if ($dateCount -eq 1) {
                $single = $dateList[0]
                $cells = [string[]]$single.Values22.Clone()
                $cells[0] = [string]$dateKey
                [void]$script:DisplayRows.Add([PSCustomObject]@{
                    Kind         = "DataRow"
                    NodeKey      = "R|" + $single.UniqueKey
                    Depth        = 0
                    ChildCount   = 1
                    EventCount   = 1
                    SentCount    = $(if ($single.SentStatus -eq "送付済み") { 1 } else { 0 })
                    SummaryTitle = ""
                    Cells        = $cells
                    Data         = $single
                })
                continue
            }

            # イベント別グループ化
            $evMap = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
            $evOrder = New-Object System.Collections.Generic.List[string]
            $dateSent = 0
            foreach ($rec in $dateList) {
                if ($rec.SentStatus -eq "送付済み") { $dateSent++ }
                $ek = ([string]$rec.EventName).Trim()
                if ([string]::IsNullOrWhiteSpace($ek)) { $ek = "（イベント未設定）" }
                if (-not $evMap.ContainsKey($ek)) {
                    $evMap[$ek] = New-Object System.Collections.Generic.List[object]
                    [void]$evOrder.Add($ek)
                }
                [void]$evMap[$ek].Add($rec)
            }

            $dateNodeKey = "D|" + [string]$dateKey
            [void]$script:AllGroupKeys.Add($dateNodeKey)
            $isDateExp = ($ForceExpand -or -not $script:CollapsedKeys.Contains($dateNodeKey))
            $dateToggle = if ($isDateExp) { "▼" } else { "▶" }

            if ($evOrder.Count -eq 1) {
                $onlyEvName = [string]$evOrder[0]
                $gCells = New-Object string[] 22
                for ($ci = 0; $ci -lt 22; $ci++) { $gCells[$ci] = "" }
                $gCells[0] = "$dateToggle $dateKey (${dateCount}名)"
                $gCells[1] = & $resolveUniformText $dateList.ToArray() "Category"
                $gCells[2] = $onlyEvName
                $gCells[4] = "計 ${dateCount}名"
                $gCells[8] = "送付済 ${dateSent}/${dateCount}"

                [void]$script:DisplayRows.Add([PSCustomObject]@{
                    Kind         = "DateGroup"
                    NodeKey      = $dateNodeKey
                    Depth        = 0
                    ChildCount   = $dateCount
                    EventCount   = 1
                    SentCount    = $dateSent
                    SummaryTitle = "$dateKey — $onlyEvName（${dateCount}名 / 送付済 ${dateSent}件）"
                    Cells        = $gCells
                    Data         = $null
                })

                if ($isDateExp) {
                    for ($idx = 0; $idx -lt $dateCount; $idx++) {
                        $pr = $dateList[$idx]
                        $branch = if ($idx -eq ($dateCount - 1)) { "  └─ " } else { "  ├─ " }
                        $cells = [string[]]$pr.Values22.Clone()
                        $cells[0] = $branch + [string]$dateKey
                        [void]$script:DisplayRows.Add([PSCustomObject]@{
                            Kind         = "DataRow"
                            NodeKey      = "R|" + $pr.UniqueKey + "|" + $idx
                            Depth        = 1
                            ChildCount   = 1
                            EventCount   = 1
                            SentCount    = $(if ($pr.SentStatus -eq "送付済み") { 1 } else { 0 })
                            SummaryTitle = ""
                            Cells        = $cells
                            Data         = $pr
                        })
                    }
                }
            } else {
                $evCount = $evOrder.Count
                $dCells = New-Object string[] 22
                for ($ci = 0; $ci -lt 22; $ci++) { $dCells[$ci] = "" }
                $dCells[0] = "$dateToggle $dateKey (${evCount}イベント / ${dateCount}名)"
                $dCells[1] = & $resolveUniformText $dateList.ToArray() "Category"
                $dCells[2] = "複数イベント (${evCount}件)"
                $dCells[4] = "計 ${dateCount}名"
                $dCells[8] = "送付済 ${dateSent}/${dateCount}"

                [void]$script:DisplayRows.Add([PSCustomObject]@{
                    Kind         = "DateGroup"
                    NodeKey      = $dateNodeKey
                    Depth        = 0
                    ChildCount   = $dateCount
                    EventCount   = $evCount
                    SentCount    = $dateSent
                    SummaryTitle = "$dateKey（${evCount}イベント / 計${dateCount}名 / 送付済 ${dateSent}件）"
                    Cells        = $dCells
                    Data         = $null
                })

                if ($isDateExp) {
                    for ($evIdx = 0; $evIdx -lt $evOrder.Count; $evIdx++) {
                        $evName = [string]$evOrder[$evIdx]
                        $evList = $evMap[$evName]
                        $isLastEv = ($evIdx -eq ($evOrder.Count - 1))
                        $evBranch = if ($isLastEv) { "  └─ " } else { "  ├─ " }

                        if ($evList.Count -eq 1) {
                            $onlyRec = $evList[0]
                            $cells = [string[]]$onlyRec.Values22.Clone()
                            $cells[0] = $evBranch + [string]$dateKey
                            [void]$script:DisplayRows.Add([PSCustomObject]@{
                                Kind         = "DataRow"
                                NodeKey      = "R|" + $onlyRec.UniqueKey + "|e" + $evIdx
                                Depth        = 1
                                ChildCount   = 1
                                EventCount   = 1
                                SentCount    = $(if ($onlyRec.SentStatus -eq "送付済み") { 1 } else { 0 })
                                SummaryTitle = ""
                                Cells        = $cells
                                Data         = $onlyRec
                            })
                        } else {
                            $evNodeKey = "E|" + [string]$dateKey + "|" + $evName
                            [void]$script:AllGroupKeys.Add($evNodeKey)
                            $isEvExp = ($ForceExpand -or -not $script:CollapsedKeys.Contains($evNodeKey))
                            $evToggle = if ($isEvExp) { "▼" } else { "▶" }
                            $evSent = 0
                            foreach ($er in $evList) { if ($er.SentStatus -eq "送付済み") { $evSent++ } }

                            $eCells = New-Object string[] 22
                            for ($ci = 0; $ci -lt 22; $ci++) { $eCells[$ci] = "" }
                            $eCells[0] = "${evBranch}${evToggle} $evName ($($evList.Count)名)"
                            $eCells[1] = & $resolveUniformText $evList.ToArray() "Category"
                            $eCells[2] = $evName
                            $eCells[4] = "計 $($evList.Count)名"
                            $eCells[8] = "送付済 ${evSent}/$($evList.Count)"

                            [void]$script:DisplayRows.Add([PSCustomObject]@{
                                Kind         = "EventGroup"
                                NodeKey      = $evNodeKey
                                Depth        = 1
                                ChildCount   = $evList.Count
                                EventCount   = 1
                                SentCount    = $evSent
                                SummaryTitle = "$dateKey / $evName（$($evList.Count)名 / 送付済 ${evSent}件）"
                                Cells        = $eCells
                                Data         = $null
                            })

                            if ($isEvExp) {
                                $pipePrefix = if ($isLastEv) { "      " } else { "  │   " }
                                for ($pIdx = 0; $pIdx -lt $evList.Count; $pIdx++) {
                                    $pr = $evList[$pIdx]
                                    $pBranch = if ($pIdx -eq ($evList.Count - 1)) { "└─ " } else { "├─ " }
                                    $cells = [string[]]$pr.Values22.Clone()
                                    $cells[0] = $pipePrefix + $pBranch + [string]$dateKey
                                    [void]$script:DisplayRows.Add([PSCustomObject]@{
                                        Kind         = "DataRow"
                                        NodeKey      = "R|" + $pr.UniqueKey + "|e" + $evIdx + "|p" + $pIdx
                                        Depth        = 2
                                        ChildCount   = 1
                                        EventCount   = 1
                                        SentCount    = $(if ($pr.SentStatus -eq "送付済み") { 1 } else { 0 })
                                        SummaryTitle = ""
                                        Cells        = $cells
                                        Data         = $pr
                                    })
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    $renderGrid = {
        param([string]$PreserveKey = "")
        $firstRow = if ($dgvLedger.FirstDisplayedScrollingRowIndex -ge 0) { $dgvLedger.FirstDisplayedScrollingRowIndex } else { 0 }
        $firstCol = if ($dgvLedger.FirstDisplayedScrollingColumnIndex -ge 0) { $dgvLedger.FirstDisplayedScrollingColumnIndex } else { 0 }

        $boldFont     = New-Object System.Drawing.Font($dgvLedger.Font, [System.Drawing.FontStyle]::Bold)
        $dateGroupBg  = [System.Drawing.Color]::FromArgb(226, 232, 240)
        $eventGroupBg = [System.Drawing.Color]::FromArgb(241, 245, 249)
        $altDataBg    = [System.Drawing.Color]::FromArgb(250, 252, 255)
        $sentOkColor  = [System.Drawing.Color]::FromArgb(15, 118, 110)
        $sentNoColor  = [System.Drawing.Color]::FromArgb(180, 83, 9)

        $dgvLedger.SuspendLayout()
        try {
            $dgvLedger.Rows.Clear()
            $targetSelIdx = -1

            for ($i = 0; $i -lt $script:DisplayRows.Count; $i++) {
                $dr = $script:DisplayRows[$i]
                $rowIdx = $dgvLedger.Rows.Add([object[]]$dr.Cells)
                $gRow = $dgvLedger.Rows[$rowIdx]
                $gRow.Tag = $dr

                if ($dr.Kind -eq "DateGroup") {
                    $gRow.DefaultCellStyle.BackColor = $dateGroupBg
                    $gRow.DefaultCellStyle.ForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
                    $gRow.DefaultCellStyle.Font = $boldFont
                } elseif ($dr.Kind -eq "EventGroup") {
                    $gRow.DefaultCellStyle.BackColor = $eventGroupBg
                    $gRow.DefaultCellStyle.ForeColor = [System.Drawing.Color]::FromArgb(30, 64, 175)
                    $gRow.DefaultCellStyle.Font = $boldFont
                } else {
                    if (($i % 2) -eq 1) {
                        $gRow.DefaultCellStyle.BackColor = $altDataBg
                    }
                    if ([string]$dr.Cells[8] -eq "送付済み") {
                        $gRow.Cells[8].Style.ForeColor = $sentOkColor
                        $gRow.Cells[8].Style.Font = $boldFont
                    } else {
                        $gRow.Cells[8].Style.ForeColor = $sentNoColor
                    }
                }

                if (-not [string]::IsNullOrWhiteSpace($PreserveKey) -and $dr.NodeKey.Equals($PreserveKey, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $targetSelIdx = $rowIdx
                }
            }

            if ($dgvLedger.Rows.Count -gt 0) {
                $selIdx = if ($targetSelIdx -ge 0) { $targetSelIdx } else { 0 }
                $dgvLedger.ClearSelection()
                $dgvLedger.Rows[$selIdx].Selected = $true
                $dgvLedger.CurrentCell = $dgvLedger.Rows[$selIdx].Cells[0]
                if ($firstRow -lt $dgvLedger.Rows.Count) {
                    try { $dgvLedger.FirstDisplayedScrollingRowIndex = $firstRow } catch {}
                }
                if ($firstCol -gt 0 -and $firstCol -lt $dgvLedger.Columns.Count) {
                    try { $dgvLedger.FirstDisplayedScrollingColumnIndex = $firstCol } catch {}
                }
            }
        } finally {
            $dgvLedger.ResumeLayout()
        }

        $allDateSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($r in $script:AllRecords) { if (-not [string]::IsNullOrWhiteSpace([string]$r.ShootDate)) { [void]$allDateSet.Add(([string]$r.ShootDate).Trim()) } }
        $shownDateSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($r in $script:FilteredRecords) { if (-not [string]::IsNullOrWhiteSpace([string]$r.ShootDate)) { [void]$shownDateSet.Add(([string]$r.ShootDate).Trim()) } }

        $lblCountSummary.Text = "表示: $($script:FilteredRecords.Count)件（$($shownDateSet.Count)日付） / 全$($script:AllRecords.Count)件（$($allDateSet.Count)日付）"
        & $updateDetailPanel
    }

    $applyFilterAndRender = {
        param([string]$PreserveKey = "")
        $kwRaw = $txtSearch.Text.Trim()
        $kwTokens = New-Object System.Collections.Generic.List[string]
        if (-not [string]::IsNullOrWhiteSpace($kwRaw)) {
            foreach ($tok in ($kwRaw -split '[ \u3000]+')) {
                if (-not [string]::IsNullOrWhiteSpace($tok)) {
                    [void]$kwTokens.Add($tok)
                }
            }
        }
        $selYear = if ($null -ne $cmbYear.SelectedItem) { [string]$cmbYear.SelectedItem } else { "すべて" }
        $selCat  = if ($null -ne $cmbCategory.SelectedItem) { [string]$cmbCategory.SelectedItem } else { "すべて" }
        $selSent = if ($null -ne $cmbSent.SelectedItem) { [string]$cmbSent.SelectedItem } else { "すべて" }
        $selLink = if ($null -ne $cmbLink.SelectedItem) { [string]$cmbLink.SelectedItem } else { "すべて" }

        $script:FilteredRecords.Clear()
        foreach ($rec in $script:AllRecords) {
            if ($selYear -ne "すべて" -and (Get-ViewerYear -ShootDate ([string]$rec.ShootDate)) -ne $selYear) { continue }
            if ($selCat -ne "すべて" -and ([string]$rec.Category).Trim() -ne $selCat) { continue }
            if ($selSent -ne "すべて" -and ([string]$rec.SentStatus).Trim() -ne $selSent) { continue }

            $hasMega = -not [string]::IsNullOrWhiteSpace([string]$rec.MegaLink)
            $hasGiga = -not [string]::IsNullOrWhiteSpace([string]$rec.GigaFileLink)
            if ($selLink -eq "リンクあり" -and -not ($hasMega -or $hasGiga)) { continue }
            if ($selLink -eq "MEGAあり" -and -not $hasMega) { continue }
            if ($selLink -eq "GigaFileあり" -and -not $hasGiga) { continue }
            if ($selLink -eq "リンクなし" -and ($hasMega -or $hasGiga)) { continue }

            if ($kwTokens.Count -gt 0) {
                $hitAll = $true
                foreach ($tk in $kwTokens) {
                    if ($rec.SearchBlob.IndexOf($tk, [System.StringComparison]::OrdinalIgnoreCase) -lt 0) {
                        $hitAll = $false
                        break
                    }
                }
                if (-not $hitAll) { continue }
            }
            [void]$script:FilteredRecords.Add($rec)
        }

        & $buildTreeRows ($kwTokens.Count -gt 0)
        & $renderGrid $PreserveKey
    }

    $populateDynamicFilters = {
        $script:SuppressFilter = $true
        try {
            $prevYear = if ($null -ne $cmbYear.SelectedItem) { [string]$cmbYear.SelectedItem } else { "すべて" }
            $prevCat  = if ($null -ne $cmbCategory.SelectedItem) { [string]$cmbCategory.SelectedItem } else { "すべて" }

            $years = @($script:AllRecords | ForEach-Object { Get-ViewerYear -ShootDate ([string]$_.ShootDate) } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Sort-Object -Unique -Descending)
            $cmbYear.Items.Clear()
            [void]$cmbYear.Items.Add("すべて")
            foreach ($y in $years) { [void]$cmbYear.Items.Add($y) }
            $yIdx = $cmbYear.Items.IndexOf($prevYear)
            $cmbYear.SelectedIndex = if ($yIdx -ge 0) { $yIdx } else { 0 }

            $cats = @($script:AllRecords | ForEach-Object { ([string]$_.Category).Trim() } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Sort-Object -Unique)
            $cmbCategory.Items.Clear()
            [void]$cmbCategory.Items.Add("すべて")
            foreach ($c in $cats) { [void]$cmbCategory.Items.Add($c) }
            $cIdx = $cmbCategory.Items.IndexOf($prevCat)
            $cmbCategory.SelectedIndex = if ($cIdx -ge 0) { $cIdx } else { 0 }
        } finally {
            $script:SuppressFilter = $false
        }
    }

    $reloadLedger = {
        param([string]$PreserveKey = "")
        $form.Cursor = [System.Windows.Forms.Cursors]::WaitCursor
        $lblExcelPath.Text = "参照対象: " + $(if ([string]::IsNullOrWhiteSpace($script:ViewerExcelPath)) { "（未設定）" } else { $script:ViewerExcelPath })
        $lblStatus.Text = "Excel管理台帳を読み込み中（読み取り専用コピー経由）..."
        [System.Windows.Forms.Application]::DoEvents()

        try {
            if ([string]::IsNullOrWhiteSpace($script:ViewerExcelPath) -or -not (Test-Path -LiteralPath $script:ViewerExcelPath)) {
                $script:AllRecords = New-Object System.Collections.Generic.List[object]
                & $populateDynamicFilters
                & $applyFilterAndRender $PreserveKey
                $lblStatus.Text = "Excel台帳が見つかりません。「別Excelを参照...」またはMasterの台帳補完を実行してください。"
                return
            }
            $loadedList = Read-ViewerLedgerRecords -XlsxPath $script:ViewerExcelPath
            $safeAll = New-Object System.Collections.Generic.List[object]
            if ($null -ne $loadedList) {
                foreach ($item in $loadedList) {
                    if ($null -ne $item) { [void]$safeAll.Add($item) }
                }
            }
            $script:AllRecords = $safeAll
            & $populateDynamicFilters
            & $applyFilterAndRender $PreserveKey
            $lblStatus.Text = "読込完了: $(Split-Path -Leaf $script:ViewerExcelPath)（$((Get-Date).ToString('HH:mm:ss')) 更新）"
        } catch {
            $errLine = if ($null -ne $_.InvocationInfo) { " (L$($_.InvocationInfo.ScriptLineNumber))" } else { "" }
            $lblStatus.Text = "読込エラー${errLine}: $($_.Exception.Message)"
            [System.Windows.Forms.MessageBox]::Show($form, "Excel管理台帳の読み込みに失敗しました${errLine}:`r`n$($_.Exception.Message)", "読込エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        } finally {
            $form.Cursor = [System.Windows.Forms.Cursors]::Default
        }
    }

    $toggleNode = {
        param($Dr)
        if ($null -eq $Dr -or $Dr.Kind -eq "DataRow") { return }
        if (-not [string]::IsNullOrWhiteSpace($txtSearch.Text)) {
            $lblStatus.Text = "キーワード検索中はヒット行を自動展開表示しています（条件クリアで折りたたみ可能）。"
            return
        }
        if ($script:CollapsedKeys.Contains([string]$Dr.NodeKey)) {
            [void]$script:CollapsedKeys.Remove([string]$Dr.NodeKey)
        } else {
            [void]$script:CollapsedKeys.Add([string]$Dr.NodeKey)
        }
        & $buildTreeRows $false
        & $renderGrid ([string]$Dr.NodeKey)
    }

    # ==========================================================================
    # イベントバインディング
    # ==========================================================================
    $onFilterChanged = {
        if ($script:SuppressFilter) { return }
        & $applyFilterAndRender ""
    }
    $txtSearch.Add_TextChanged($onFilterChanged)
    $cmbYear.Add_SelectedIndexChanged($onFilterChanged)
    $cmbCategory.Add_SelectedIndexChanged($onFilterChanged)
    $cmbSent.Add_SelectedIndexChanged($onFilterChanged)
    $cmbLink.Add_SelectedIndexChanged($onFilterChanged)

    $btnClearFilter.Add_Click({
        $script:SuppressFilter = $true
        try {
            $txtSearch.Text = ""
            if ($cmbYear.Items.Count -gt 0) { $cmbYear.SelectedIndex = 0 }
            if ($cmbCategory.Items.Count -gt 0) { $cmbCategory.SelectedIndex = 0 }
            if ($cmbSent.Items.Count -gt 0) { $cmbSent.SelectedIndex = 0 }
            if ($cmbLink.Items.Count -gt 0) { $cmbLink.SelectedIndex = 0 }
        } finally {
            $script:SuppressFilter = $false
        }
        & $applyFilterAndRender ""
    })

    $btnExpandAll.Add_Click({
        $cur = & $getSelectedDisplayRow
        $script:CollapsedKeys.Clear()
        & $buildTreeRows $false
        & $renderGrid $(if ($null -ne $cur) { [string]$cur.NodeKey } else { "" })
        $lblStatus.Text = "すべてのツリーノードを展開しました。"
    })

    $btnCollapseAll.Add_Click({
        if (-not [string]::IsNullOrWhiteSpace($txtSearch.Text)) {
            $lblStatus.Text = "キーワード検索中はヒット行表示のため折りたたみを無効にしています。"
            return
        }
        $cur = & $getSelectedDisplayRow
        $script:CollapsedKeys.Clear()
        foreach ($k in $script:AllGroupKeys) { [void]$script:CollapsedKeys.Add($k) }
        & $buildTreeRows $false
        & $renderGrid $(if ($null -ne $cur) { [string]$cur.NodeKey } else { "" })
        $lblStatus.Text = "すべての複数日付・イベントノードを折りたたみました。"
    })

    $btnReload.Add_Click({
        $cur = & $getSelectedDisplayRow
        & $reloadLedger $(if ($null -ne $cur) { [string]$cur.NodeKey } else { "" })
    })

    $btnSelectExcel.Add_Click({
        $dlg = New-Object System.Windows.Forms.OpenFileDialog
        $dlg.Title = "参照するExcel管理台帳 (.xlsx) を選択"
        $dlg.Filter = "Excel ブック (*.xlsx)|*.xlsx|すべてのファイル (*.*)|*.*"
        if (-not [string]::IsNullOrWhiteSpace($script:ViewerExcelPath)) {
            $d = Split-Path -Parent $script:ViewerExcelPath
            if (-not [string]::IsNullOrWhiteSpace($d) -and (Test-Path -LiteralPath $d)) { $dlg.InitialDirectory = $d }
        }
        if ($dlg.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $script:ViewerExcelPath = $dlg.FileName
            $script:CollapsedKeys.Clear()
            & $reloadLedger ""
        }
        $dlg.Dispose()
    })

    $btnOpenExcelExt.Add_Click({
        if ([string]::IsNullOrWhiteSpace($script:ViewerExcelPath) -or -not (Test-Path -LiteralPath $script:ViewerExcelPath)) {
            [System.Windows.Forms.MessageBox]::Show($form, "Excel台帳が見つかりません。", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $openTarget = $script:ViewerExcelPath
        if (Get-Command Get-PhotoLedgerViewerCopyPath -ErrorAction SilentlyContinue) {
            $vp = Get-PhotoLedgerViewerCopyPath -XlsxPath $script:ViewerExcelPath
            if (-not [string]::IsNullOrWhiteSpace($vp)) {
                [void](Sync-PhotoLedgerViewerCopy -XlsxPath $script:ViewerExcelPath)
                if (Test-Path -LiteralPath $vp) { $openTarget = $vp }
            }
        }
        Start-Process -FilePath $openTarget
        $lblStatus.Text = "閲覧用Excelを開きました: $(Split-Path -Leaf $openTarget)"
    })

    $dgvLedger.Add_SelectionChanged({ & $updateDetailPanel })

    $dgvLedger.Add_CellClick({
        param($s, $e)
        if ($e.RowIndex -lt 0 -or $e.ColumnIndex -ne 0) { return }
        $dr = $dgvLedger.Rows[$e.RowIndex].Tag
        if ($null -ne $dr -and $dr.Kind -ne "DataRow") {
            & $toggleNode $dr
        }
    })

    $dgvLedger.Add_CellDoubleClick({
        param($s, $e)
        if ($e.RowIndex -lt 0) { return }
        $dr = $dgvLedger.Rows[$e.RowIndex].Tag
        if ($null -eq $dr) { return }
        if ($dr.Kind -ne "DataRow") {
            & $toggleNode $dr
        } elseif ($e.ColumnIndex -ge 0) {
            $v = [string]$dgvLedger.Rows[$e.RowIndex].Cells[$e.ColumnIndex].Value
            & $copyWithFeedback $v ([string]$dgvLedger.Columns[$e.ColumnIndex].HeaderText)
        }
    })

    $dgvLedger.Add_CellMouseDown({
        param($s, $e)
        if ($e.Button -eq [System.Windows.Forms.MouseButtons]::Right -and $e.RowIndex -ge 0 -and $e.ColumnIndex -ge 0) {
            $dgvLedger.ClearSelection()
            $dgvLedger.Rows[$e.RowIndex].Selected = $true
            $dgvLedger.CurrentCell = $dgvLedger.Rows[$e.RowIndex].Cells[$e.ColumnIndex]
            $dr = $dgvLedger.Rows[$e.RowIndex].Tag
            $mnuToggleNode.Enabled = ($null -ne $dr -and $dr.Kind -ne "DataRow")
        }
    })

    $dgvLedger.Add_KeyDown({
        param($s, $e)
        $dr = & $getSelectedDisplayRow
        if ($null -eq $dr -or $dr.Kind -eq "DataRow") { return }
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Space -or $e.KeyCode -eq [System.Windows.Forms.Keys]::Enter) {
            $e.Handled = $true
            & $toggleNode $dr
        } elseif ($e.KeyCode -eq [System.Windows.Forms.Keys]::Left -and -not $script:CollapsedKeys.Contains([string]$dr.NodeKey)) {
            $e.Handled = $true
            & $toggleNode $dr
        } elseif ($e.KeyCode -eq [System.Windows.Forms.Keys]::Right -and $script:CollapsedKeys.Contains([string]$dr.NodeKey)) {
            $e.Handled = $true
            & $toggleNode $dr
        }
    })

    $form.Add_KeyDown({
        param($s, $e)
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::F5) {
            $e.Handled = $true
            $cur = & $getSelectedDisplayRow
            & $reloadLedger $(if ($null -ne $cur) { [string]$cur.NodeKey } else { "" })
        }
    })

    $onDetailDblClick = {
        param($s, $e)
        if ($e.RowIndex -lt 0) { return }
        $kName = [string]$s.Rows[$e.RowIndex].Cells[0].Value
        $vText = [string]$s.Rows[$e.RowIndex].Cells[1].Value
        & $copyWithFeedback $vText $kName
    }
    $dgvDetailLeft.Add_CellDoubleClick($onDetailDblClick)
    $dgvDetailRight.Add_CellDoubleClick($onDetailDblClick)

    $mnuToggleNode.Add_Click({ & $toggleNode (& $getSelectedDisplayRow) })

    $actOpenDev    = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openFolderSafe ([string]$dr.Data.DevLink) "現像後フォルダ" } }
    $actOpenImp    = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openFolderSafe ([string]$dr.Data.ImportLink) "取込フォルダ" } }
    $actOpenRaw    = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openFolderSafe ([string]$dr.Data.RawLink) "RAWフォルダ" } }
    $actOpenX      = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openWebUrlSafe (Resolve-ViewerXUrl -Rec $dr.Data) "X_URL" } }
    $actCopyX      = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { $u = Resolve-ViewerXUrl -Rec $dr.Data; & $copyWithFeedback $(if (-not [string]::IsNullOrWhiteSpace($u)) { $u } else { [string]$dr.Data.XAccount }) "X情報" } }
    $actOpenMega   = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openWebUrlSafe ([string]$dr.Data.MegaLink) "MEGAリンク" } }
    $actCopyMega   = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $copyWithFeedback ([string]$dr.Data.MegaLink) "MEGAリンク" } }
    $actOpenGiga   = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $openWebUrlSafe ([string]$dr.Data.GigaFileLink) "ギガファイル便リンク" } }
    $actCopyGiga   = { $dr = & $getSelectedDisplayRow; if ($null -ne $dr -and $null -ne $dr.Data) { & $copyWithFeedback ([string]$dr.Data.GigaFileLink) "ギガファイル便リンク" } }

    $actCopyCell = {
        if ($null -eq $dgvLedger.CurrentCell) { return }
        $val = [string]$dgvLedger.CurrentCell.Value
        $hdrTitle = [string]$dgvLedger.Columns[$dgvLedger.CurrentCell.ColumnIndex].HeaderText
        & $copyWithFeedback $val $hdrTitle
    }
    $actCopyRow = {
        $dr = & $getSelectedDisplayRow
        if ($null -eq $dr) { return }
        $vals = if ($null -ne $dr.Data) { $dr.Data.Values22 } else { $dr.Cells }
        $clean = @($vals | ForEach-Object { ([string]$_) -replace "[\r\n\t]", " " })
        $tsv = ($headers22 -join "`t") + "`r`n" + ($clean -join "`t")
        & $copyWithFeedback $tsv "選択行（全22項目・TSV）"
    }
    $actCopyFiltered = {
        if ($script:FilteredRecords.Count -eq 0) {
            $lblStatus.Text = "コピー対象の表示レコードがありません。"
            return
        }
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.AppendLine(($headers22 -join "`t"))
        foreach ($r in $script:FilteredRecords) {
            $clean = @($r.Values22 | ForEach-Object { ([string]$_) -replace "[\r\n\t]", " " })
            [void]$sb.AppendLine(($clean -join "`t"))
        }
        & $copyWithFeedback ($sb.ToString()) "表示中一覧（$($script:FilteredRecords.Count)件・全22項目TSV）"
    }

    $actLaunchEditor = {
        $dr = & $getSelectedDisplayRow
        if ($null -eq $dr -or $null -eq $dr.Data) { return }
        $targetDir = & $resolvePreferredFolder $dr.Data
        if ([string]::IsNullOrWhiteSpace($targetDir)) {
            [System.Windows.Forms.MessageBox]::Show($form, "対象フォルダが存在しないため被写体プロパティ編集を開けません。", "フォルダ未検出", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $editorScript = Join-Path $scriptDir "editor\PhotoInfoEditor.ps1"
        if (-not (Test-Path -LiteralPath $editorScript)) {
            [System.Windows.Forms.MessageBox]::Show($form, "PhotoInfoEditor.ps1 が見つかりません:`r`n$editorScript", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        $lblStatus.Text = "被写体プロパティ編集を起動中..."
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = "powershell.exe"
        $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$editorScript`" -TargetFolder `"$targetDir`" -ForceEditor"
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
        $proc = [System.Diagnostics.Process]::Start($psi)
        if ($null -ne $proc) {
            while (-not $proc.HasExited) {
                [System.Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 100
            }
            & $reloadLedger ([string]$dr.NodeKey)
        }
    }

    $actLaunchComposer = {
        $dr = & $getSelectedDisplayRow
        if ($null -eq $dr -or $null -eq $dr.Data) { return }
        $targetDir = & $resolvePreferredFolder $dr.Data
        if ([string]::IsNullOrWhiteSpace($targetDir)) {
            [System.Windows.Forms.MessageBox]::Show($form, "対象フォルダが存在しないため送付メッセージ作成を開けません。", "フォルダ未検出", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $composerScript = Join-Path $scriptDir "editor\MessageComposerDialog.ps1"
        if (-not (Test-Path -LiteralPath $composerScript)) {
            [System.Windows.Forms.MessageBox]::Show($form, "MessageComposerDialog.ps1 が見つかりません:`r`n$composerScript", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        try {
            . $composerScript
            $dateDir = & $resolveDateFolder $dr.Data
            $roots = @($dateDir) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path -LiteralPath $_ -PathType Container) }
            $msgRes = Show-MessageComposerDialog `
                -Mode "Combined" `
                -PrimaryFolder $targetDir `
                -DateSearchRoots @($roots) `
                -RootDir $scriptDir `
                -Config $cfg `
                -OwnerForm $form
            if ($null -ne $msgRes -and ($msgRes.UpdatedMega -or $msgRes.MarkedSent)) {
                & $reloadLedger ([string]$dr.NodeKey)
            }
        } catch {
            [System.Windows.Forms.MessageBox]::Show($form, "送付メッセージ作成の起動に失敗しました:`r`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    }

    $actLaunchWorkflow = {
        $dr = & $getSelectedDisplayRow
        if ($null -eq $dr -or $null -eq $dr.Data) { return }
        $dateDir = & $resolveDateFolder $dr.Data
        if ([string]::IsNullOrWhiteSpace($dateDir)) {
            [System.Windows.Forms.MessageBox]::Show($form, "対象の日付フォルダが見つからないため日次ワークフローを開けません。", "フォルダ未検出", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $wfScript = Join-Path $scriptDir "workflow\DailyWorkflow.ps1"
        if (-not (Test-Path -LiteralPath $wfScript)) {
            [System.Windows.Forms.MessageBox]::Show($form, "DailyWorkflow.ps1 が見つかりません:`r`n$wfScript", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        $lblStatus.Text = "日次ワークフローを起動中..."
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = "powershell.exe"
        $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$wfScript`" -TargetFolder `"$dateDir`""
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
        $proc = [System.Diagnostics.Process]::Start($psi)
        if ($null -ne $proc) {
            while (-not $proc.HasExited) {
                [System.Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 100
            }
            & $reloadLedger ([string]$dr.NodeKey)
        }
    }

    $btnOpenDev.Add_Click($actOpenDev)
    $mnuOpenDev.Add_Click($actOpenDev)
    $btnOpenImport.Add_Click($actOpenImp)
    $mnuOpenImport.Add_Click($actOpenImp)
    $btnOpenRaw.Add_Click($actOpenRaw)
    $mnuOpenRaw.Add_Click($actOpenRaw)
    $btnOpenX.Add_Click($actOpenX)
    $mnuOpenX.Add_Click($actOpenX)
    $btnCopyX.Add_Click($actCopyX)
    $btnOpenMega.Add_Click($actOpenMega)
    $mnuOpenMega.Add_Click($actOpenMega)
    $btnCopyMega.Add_Click($actCopyMega)
    $btnOpenGiga.Add_Click($actOpenGiga)
    $mnuOpenGiga.Add_Click($actOpenGiga)
    $btnCopyGiga.Add_Click($actCopyGiga)
    $btnLaunchEditor.Add_Click($actLaunchEditor)
    $mnuLaunchEditor.Add_Click($actLaunchEditor)
    $btnLaunchComposer.Add_Click($actLaunchComposer)
    $mnuLaunchComposer.Add_Click($actLaunchComposer)
    $btnLaunchWorkflow.Add_Click($actLaunchWorkflow)
    $mnuLaunchWorkflow.Add_Click($actLaunchWorkflow)
    $btnCopyCell.Add_Click($actCopyCell)
    $mnuCopyCell.Add_Click($actCopyCell)
    $btnCopyRow.Add_Click($actCopyRow)
    $mnuCopyRow.Add_Click($actCopyRow)
    $btnCopyFiltered.Add_Click($actCopyFiltered)
    $mnuCopyAllVisible.Add_Click($actCopyFiltered)

    $form.Add_Shown({
        $form.Activate()
        try {
            $availH = $splitMain.Height
            $minSum = $splitMain.Panel1MinSize + $splitMain.Panel2MinSize + $splitMain.SplitterWidth
            if ($availH -gt $minSum) {
                $targetDist = [Math]::Max($splitMain.Panel1MinSize, [Math]::Min(420, $availH - $splitMain.Panel2MinSize - $splitMain.SplitterWidth))
                $splitMain.SplitterDistance = $targetDist
            }
        } catch {}
        & $reloadLedger ""
    })

    [void]$form.ShowDialog()
    $form.Dispose()
}

Show-PhotoLedgerViewerGui -InitialExcelPath $ExcelPath
