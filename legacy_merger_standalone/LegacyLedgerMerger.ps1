#requires -Version 5.1
# ==============================================================================
# LegacyLedgerMerger.ps1 - 旧撮影DB 2段階変換・統合ツール（PowerShell単独版）
# ・Step 1: 旧Excel（イベント／併せ）解析 → 全8ルート新フォルダ検索 → 未検出手動指定 → 22列中間Excel出力
# ・Step 2: 変換済み22列Excel確認 → ドライラン差分プレビュー → 自動バックアップ付で本番台帳へ安全統合
# ==============================================================================
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$corePath = Join-Path $scriptDir "LegacyMergerCore.ps1"
if (-not (Test-Path -LiteralPath $corePath -PathType Leaf)) {
    [System.Windows.Forms.MessageBox]::Show("LegacyMergerCore.ps1 が見つかりません。同じフォルダに配置してください。`n$corePath", "起動エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
    exit 1
}
. $corePath

# ==============================================================================
# アプリケーション状態
# ==============================================================================
$state = [PSCustomObject]@{
    LoadedInputPath   = ""
    DetectedSheets    = New-Object 'System.Collections.Generic.List[object]'
    Config            = $null
    SearchIndex       = $null
    ConvertedRecords  = New-Object 'System.Collections.Generic.List[object]'
    MissingViewItems  = New-Object 'System.Collections.Generic.List[object]'
    LastExportedPath  = ""
    MergePlan         = $null
    LastBackupPath    = ""
}

$defaultIniCandidates = @(
    "D:\PhotoTools\settings.ini",
    "D:\PhotoTools_Net\settings.ini",
    (Join-Path $scriptDir "settings.ini")
)
$initialIniPath = "D:\PhotoTools\settings.ini"
foreach ($cand in $defaultIniCandidates) {
    if (Test-Path -LiteralPath $cand -PathType Leaf) {
        $initialIniPath = $cand
        break
    }
}
$state.Config = Read-LegacySettingsIni -IniPath $initialIniPath

# ==============================================================================
# 共通カラー・フォント定義
# ==============================================================================
$fontNormal = New-Object System.Drawing.Font("Yu Gothic UI", 9)
$fontBold   = New-Object System.Drawing.Font("Yu Gothic UI", 9, [System.Drawing.FontStyle]::Bold)
$fontTitle  = New-Object System.Drawing.Font("Yu Gothic UI", 12, [System.Drawing.FontStyle]::Bold)
$fontSub    = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
$fontMono   = New-Object System.Drawing.Font("Consolas", 8.5)

$clrHeaderBg = [System.Drawing.Color]::FromArgb(15, 23, 42)
$clrAccent   = [System.Drawing.Color]::FromArgb(15, 118, 110)
$clrPrimary  = [System.Drawing.Color]::FromArgb(30, 58, 138)
$clrSurface  = [System.Drawing.Color]::FromArgb(248, 250, 252)
$clrBorder   = [System.Drawing.Color]::FromArgb(203, 213, 225)

# ==============================================================================
# メインフォーム
# ==============================================================================
$form = New-Object System.Windows.Forms.Form
$form.Text = "PhotoTools 旧リスト変換・統合ツール（2段階・単独実行版）"
$form.Size = New-Object System.Drawing.Size(1280, 860)
$form.MinimumSize = New-Object System.Drawing.Size(1080, 720)
$form.StartPosition = [System.Windows.Forms.FormStartPosition]::CenterScreen
$form.Font = $fontNormal
$form.BackColor = $clrSurface
$form.AllowDrop = $true

# ヘッダーバナー
$pnlHeader = New-Object System.Windows.Forms.Panel
$pnlHeader.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlHeader.Height = 58
$pnlHeader.BackColor = $clrHeaderBg
$pnlHeader.Padding = New-Object System.Windows.Forms.Padding(16, 8, 16, 8)

$lblBannerTitle = New-Object System.Windows.Forms.Label
$lblBannerTitle.Text = "旧撮影DB 2段階変換・安全統合ツール（単独実行・既存PhotoTools無変更）"
$lblBannerTitle.Font = $fontTitle
$lblBannerTitle.ForeColor = [System.Drawing.Color]::White
$lblBannerTitle.AutoSize = $true
$lblBannerTitle.Location = New-Object System.Drawing.Point(16, 8)
[void]$pnlHeader.Controls.Add($lblBannerTitle)

$lblBannerSub = New-Object System.Windows.Forms.Label
$lblBannerSub.Text = "Step 1: 「イベント」「併せ」両シート解析・全8ルート新フォルダ検索・未検出指定 → 22列Excel出力    |    Step 2: 確認後に自動バックアップ付で本番台帳へ統合"
$lblBannerSub.Font = $fontSub
$lblBannerSub.ForeColor = [System.Drawing.Color]::FromArgb(203, 213, 225)
$lblBannerSub.AutoSize = $true
$lblBannerSub.Location = New-Object System.Drawing.Point(18, 34)
[void]$pnlHeader.Controls.Add($lblBannerSub)

# 下部ログ＆ステータス
$statusStrip = New-Object System.Windows.Forms.StatusStrip
$statusStrip.SizingGrip = $false
$statusLabel = New-Object System.Windows.Forms.ToolStripStatusLabel
$statusLabel.Text = "準備完了：Step 1 で旧撮影DB（.xlsx / .csv）を選択してください。"
$statusLabel.Spring = $true
$statusLabel.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$statusStrip.Items.Add($statusLabel)

$pnlLog = New-Object System.Windows.Forms.Panel
$pnlLog.Dock = [System.Windows.Forms.DockStyle]::Bottom
$pnlLog.Height = 92
$pnlLog.Padding = New-Object System.Windows.Forms.Padding(10, 4, 10, 6)
$pnlLog.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)

$txtLog = New-Object System.Windows.Forms.TextBox
$txtLog.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtLog.Multiline = $true
$txtLog.ReadOnly = $true
$txtLog.ScrollBars = [System.Windows.Forms.ScrollBars]::Vertical
$txtLog.Font = $fontMono
$txtLog.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
$txtLog.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
[void]$pnlLog.Controls.Add($txtLog)

function Write-UiLog {
    param([string]$Message)
    $ts = (Get-Date).ToString("HH:mm:ss")
    $txtLog.AppendText("[$ts] $Message`r`n")
    $statusLabel.Text = $Message
    [System.Windows.Forms.Application]::DoEvents()
}

# メインタブ（Step 1 / Step 2）
$tabMain = New-Object System.Windows.Forms.TabControl
$tabMain.Dock = [System.Windows.Forms.DockStyle]::Fill
$tabMain.Font = $fontBold
$tabMain.Padding = New-Object System.Drawing.Point(16, 6)

$tabStep1 = New-Object System.Windows.Forms.TabPage
$tabStep1.Text = "Step 1：旧リスト解析・新フォルダ検索・22列Excel変換"
$tabStep1.BackColor = $clrSurface
$tabStep1.Padding = New-Object System.Windows.Forms.Padding(10)
$tabStep1.Font = $fontNormal

$tabStep2 = New-Object System.Windows.Forms.TabPage
$tabStep2.Text = "Step 2：変換済みExcel確認・本番台帳へ安全統合"
$tabStep2.BackColor = $clrSurface
$tabStep2.Padding = New-Object System.Windows.Forms.Padding(10)
$tabStep2.Font = $fontNormal

[void]$tabMain.TabPages.Add($tabStep1)
[void]$tabMain.TabPages.Add($tabStep2)

# Dock Z-Order（Bottom/Topを先に追加し、Fillを最後に追加）
[void]$form.Controls.Add($tabMain)
[void]$form.Controls.Add($pnlLog)
[void]$form.Controls.Add($statusStrip)
[void]$form.Controls.Add($pnlHeader)

# ==============================================================================
# Helper: DataGridView 共通スタイル設定
# ==============================================================================
function Initialize-GridStyle {
    param([System.Windows.Forms.DataGridView]$Grid)
    $Grid.AllowUserToAddRows = $false
    $Grid.AllowUserToDeleteRows = $false
    $Grid.AllowUserToResizeRows = $false
    $Grid.RowHeadersVisible = $false
    $Grid.SelectionMode = [System.Windows.Forms.DataGridViewSelectionMode]::FullRowSelect
    $Grid.MultiSelect = $false
    $Grid.BackgroundColor = [System.Drawing.Color]::White
    $Grid.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
    $Grid.GridColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
    $Grid.EnableHeadersVisualStyles = $false
    $Grid.ColumnHeadersDefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $Grid.ColumnHeadersDefaultCellStyle.ForeColor = [System.Drawing.Color]::White
    $Grid.ColumnHeadersDefaultCellStyle.Font = $fontBold
    $Grid.ColumnHeadersHeight = 28
    $Grid.RowTemplate.Height = 24
    $Grid.DefaultCellStyle.Font = $fontNormal
}

function Select-FolderModern {
    param(
        [string]$Description,
        [string]$InitialDir = ""
    )
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = $Description
    $dlg.ShowNewFolderButton = $false
    if (-not [string]::IsNullOrWhiteSpace($InitialDir) -and [System.IO.Directory]::Exists($InitialDir)) {
        $dlg.SelectedPath = $InitialDir
    }
    try {
        if ($dlg.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            return $dlg.SelectedPath
        }
        return ""
    }
    finally {
        $dlg.Dispose()
    }
}

# ==============================================================================
# STEP 1 UI 構築
# ==============================================================================
# Step 1 上部パネル（入力・シート選択・実行）※ TableLayoutPanel で右端ボタン切れを完全防止
$pnlS1Top = New-Object System.Windows.Forms.Panel
$pnlS1Top.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlS1Top.Height = 212
$pnlS1Top.BackColor = [System.Drawing.Color]::White
$pnlS1Top.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
$pnlS1Top.Padding = New-Object System.Windows.Forms.Padding(10, 8, 10, 8)

$tblS1Inputs = New-Object System.Windows.Forms.TableLayoutPanel
$tblS1Inputs.Dock = [System.Windows.Forms.DockStyle]::Top
$tblS1Inputs.Height = 68
$tblS1Inputs.ColumnCount = 4
$tblS1Inputs.RowCount = 2
[void]$tblS1Inputs.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 200)))
[void]$tblS1Inputs.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
[void]$tblS1Inputs.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 86)))
[void]$tblS1Inputs.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 96)))
[void]$tblS1Inputs.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 34)))
[void]$tblS1Inputs.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 34)))

$lblLegacyFile = New-Object System.Windows.Forms.Label
$lblLegacyFile.Text = "旧リストファイル (.xlsx / .csv):"
$lblLegacyFile.Font = $fontBold
$lblLegacyFile.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblLegacyFile.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS1Inputs.Controls.Add($lblLegacyFile, 0, 0)

$txtLegacyPath = New-Object System.Windows.Forms.TextBox
$txtLegacyPath.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtLegacyPath.Margin = New-Object System.Windows.Forms.Padding(3, 5, 6, 3)
[void]$tblS1Inputs.Controls.Add($txtLegacyPath, 1, 0)

$btnBrowseLegacy = New-Object System.Windows.Forms.Button
$btnBrowseLegacy.Text = "参照..."
$btnBrowseLegacy.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnBrowseLegacy.Margin = New-Object System.Windows.Forms.Padding(2, 4, 4, 4)
[void]$tblS1Inputs.Controls.Add($btnBrowseLegacy, 2, 0)

$btnReloadSheets = New-Object System.Windows.Forms.Button
$btnReloadSheets.Text = "シート読込"
$btnReloadSheets.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnReloadSheets.Margin = New-Object System.Windows.Forms.Padding(2, 4, 0, 4)
[void]$tblS1Inputs.Controls.Add($btnReloadSheets, 3, 0)

$lblIniPath = New-Object System.Windows.Forms.Label
$lblIniPath.Text = "settings.ini (全8ルート検索用):"
$lblIniPath.Font = $fontBold
$lblIniPath.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblIniPath.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS1Inputs.Controls.Add($lblIniPath, 0, 1)

$txtIniPath = New-Object System.Windows.Forms.TextBox
$txtIniPath.Text = $initialIniPath
$txtIniPath.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtIniPath.Margin = New-Object System.Windows.Forms.Padding(3, 5, 6, 3)
[void]$tblS1Inputs.Controls.Add($txtIniPath, 1, 1)

$btnBrowseIni = New-Object System.Windows.Forms.Button
$btnBrowseIni.Text = "参照..."
$btnBrowseIni.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnBrowseIni.Margin = New-Object System.Windows.Forms.Padding(2, 4, 4, 4)
[void]$tblS1Inputs.Controls.Add($btnBrowseIni, 2, 1)

$lblIniStatus = New-Object System.Windows.Forms.Label
$lblIniStatus.Text = if ($state.Config.LoadedFromFile) { "読込済" } else { "既定値" }
$lblIniStatus.ForeColor = if ($state.Config.LoadedFromFile) { $clrAccent } else { [System.Drawing.Color]::DarkGoldenrod }
$lblIniStatus.Font = $fontBold
$lblIniStatus.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblIniStatus.TextAlign = [System.Drawing.ContentAlignment]::MiddleCenter
[void]$tblS1Inputs.Controls.Add($lblIniStatus, 3, 1)

# 下段: 左＝シート選択グリッド / 右＝オプション＆解析ボタン
$tblS1SheetRow = New-Object System.Windows.Forms.TableLayoutPanel
$tblS1SheetRow.Dock = [System.Windows.Forms.DockStyle]::Fill
$tblS1SheetRow.ColumnCount = 2
$tblS1SheetRow.RowCount = 2
[void]$tblS1SheetRow.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
[void]$tblS1SheetRow.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 348)))
[void]$tblS1SheetRow.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 22)))
[void]$tblS1SheetRow.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 100)))

$lblSheets = New-Object System.Windows.Forms.Label
$lblSheets.Text = "対象シート選択（「イベント」「併せ」自動判定・撮影区分変更可）:"
$lblSheets.Font = $fontBold
$lblSheets.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblSheets.TextAlign = [System.Drawing.ContentAlignment]::BottomLeft
[void]$tblS1SheetRow.Controls.Add($lblSheets, 0, 0)
$tblS1SheetRow.SetColumnSpan($lblSheets, 2)

$dgvSheets = New-Object System.Windows.Forms.DataGridView
Initialize-GridStyle -Grid $dgvSheets
$dgvSheets.Dock = [System.Windows.Forms.DockStyle]::Fill
$dgvSheets.Margin = New-Object System.Windows.Forms.Padding(0, 4, 10, 0)
$dgvSheets.ReadOnly = $false

$colShUse = New-Object System.Windows.Forms.DataGridViewCheckBoxColumn
$colShUse.Name = "Use"
$colShUse.HeaderText = "対象"
$colShUse.Width = 48
[void]$dgvSheets.Columns.Add($colShUse)

$colShName = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
$colShName.Name = "SheetName"
$colShName.HeaderText = "シート名"
$colShName.Width = 150
$colShName.ReadOnly = $true
[void]$dgvSheets.Columns.Add($colShName)

$colShFmt = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
$colShFmt.Name = "Format"
$colShFmt.HeaderText = "判定形式"
$colShFmt.Width = 175
$colShFmt.ReadOnly = $true
[void]$dgvSheets.Columns.Add($colShFmt)

$colShCat = New-Object System.Windows.Forms.DataGridViewComboBoxColumn
$colShCat.Name = "Category"
$colShCat.HeaderText = "反映する撮影区分"
$colShCat.Width = 122
[void]$colShCat.Items.AddRange(@("イベント", "併せ", "個撮", "その他"))
[void]$dgvSheets.Columns.Add($colShCat)

$colShRows = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
$colShRows.Name = "Rows"
$colShRows.HeaderText = "推定行数"
$colShRows.Width = 74
$colShRows.ReadOnly = $true
[void]$dgvSheets.Columns.Add($colShRows)

$colShNote = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
$colShNote.Name = "Note"
$colShNote.HeaderText = "構成メモ"
$colShNote.AutoSizeMode = [System.Windows.Forms.DataGridViewAutoSizeColumnMode]::Fill
$colShNote.ReadOnly = $true
[void]$dgvSheets.Columns.Add($colShNote)
[void]$tblS1SheetRow.Controls.Add($dgvSheets, 0, 1)

# 右側オプション＆解析ボタンパネル
$pnlS1Action = New-Object System.Windows.Forms.Panel
$pnlS1Action.Dock = [System.Windows.Forms.DockStyle]::Fill
$pnlS1Action.Margin = New-Object System.Windows.Forms.Padding(0, 4, 0, 0)

$chkSkipAwaseBlank = New-Object System.Windows.Forms.CheckBox
$chkSkipAwaseBlank.Text = "併せシートの余白空欄行を除外`r`n（全員空の日付は1行残す）"
$chkSkipAwaseBlank.Checked = $true
$chkSkipAwaseBlank.Dock = [System.Windows.Forms.DockStyle]::Top
$chkSkipAwaseBlank.Height = 42

$btnRunStep1Scan = New-Object System.Windows.Forms.Button
$btnRunStep1Scan.Text = "① 旧リスト解析 ＆ 全8ルート新フォルダ自動検索"
$btnRunStep1Scan.Font = $fontBold
$btnRunStep1Scan.BackColor = $clrPrimary
$btnRunStep1Scan.ForeColor = [System.Drawing.Color]::White
$btnRunStep1Scan.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnRunStep1Scan.FlatAppearance.BorderSize = 0
$btnRunStep1Scan.Dock = [System.Windows.Forms.DockStyle]::Bottom
$btnRunStep1Scan.Height = 46

[void]$pnlS1Action.Controls.Add($btnRunStep1Scan)
[void]$pnlS1Action.Controls.Add($chkSkipAwaseBlank)
[void]$tblS1SheetRow.Controls.Add($pnlS1Action, 1, 1)

[void]$pnlS1Top.Controls.Add($tblS1SheetRow)
[void]$pnlS1Top.Controls.Add($tblS1Inputs)

# Step 1 下部アクションバー（中間Excel出力＆Step 2へ）
$pnlS1Bottom = New-Object System.Windows.Forms.Panel
$pnlS1Bottom.Dock = [System.Windows.Forms.DockStyle]::Bottom
$pnlS1Bottom.Height = 52
$pnlS1Bottom.BackColor = [System.Drawing.Color]::White
$pnlS1Bottom.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
$pnlS1Bottom.Padding = New-Object System.Windows.Forms.Padding(10, 8, 10, 8)

$tblS1Bottom = New-Object System.Windows.Forms.TableLayoutPanel
$tblS1Bottom.Dock = [System.Windows.Forms.DockStyle]::Fill
$tblS1Bottom.ColumnCount = 6
$tblS1Bottom.RowCount = 1
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 122)))
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 80)))
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 210)))
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 108)))
[void]$tblS1Bottom.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 178)))
[void]$tblS1Bottom.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 100)))

$lblOutConverted = New-Object System.Windows.Forms.Label
$lblOutConverted.Text = "変換後22列Excel:"
$lblOutConverted.Font = $fontBold
$lblOutConverted.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblOutConverted.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS1Bottom.Controls.Add($lblOutConverted, 0, 0)

$defaultConvertedPath = Join-Path $scriptDir ("旧リスト変換済み_" + (Get-Date).ToString("yyyyMMdd_HHmmss") + ".xlsx")
$txtConvertedOut = New-Object System.Windows.Forms.TextBox
$txtConvertedOut.Text = $defaultConvertedPath
$txtConvertedOut.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtConvertedOut.Margin = New-Object System.Windows.Forms.Padding(2, 6, 6, 2)
[void]$tblS1Bottom.Controls.Add($txtConvertedOut, 1, 0)

$btnBrowseConvertedOut = New-Object System.Windows.Forms.Button
$btnBrowseConvertedOut.Text = "保存先..."
$btnBrowseConvertedOut.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnBrowseConvertedOut.Margin = New-Object System.Windows.Forms.Padding(2, 2, 6, 2)
[void]$tblS1Bottom.Controls.Add($btnBrowseConvertedOut, 2, 0)

$btnExportConverted = New-Object System.Windows.Forms.Button
$btnExportConverted.Text = "② 変換済み22列Excelを出力"
$btnExportConverted.Font = $fontBold
$btnExportConverted.BackColor = $clrAccent
$btnExportConverted.ForeColor = [System.Drawing.Color]::White
$btnExportConverted.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnExportConverted.FlatAppearance.BorderSize = 0
$btnExportConverted.Enabled = $false
$btnExportConverted.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnExportConverted.Margin = New-Object System.Windows.Forms.Padding(2, 2, 6, 2)
[void]$tblS1Bottom.Controls.Add($btnExportConverted, 3, 0)

$btnOpenConverted = New-Object System.Windows.Forms.Button
$btnOpenConverted.Text = "Excelで確認"
$btnOpenConverted.Enabled = $false
$btnOpenConverted.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnOpenConverted.Margin = New-Object System.Windows.Forms.Padding(2, 2, 6, 2)
[void]$tblS1Bottom.Controls.Add($btnOpenConverted, 4, 0)

$btnGoStep2 = New-Object System.Windows.Forms.Button
$btnGoStep2.Text = "Step 2（本番統合）へ →"
$btnGoStep2.Font = $fontBold
$btnGoStep2.BackColor = $clrHeaderBg
$btnGoStep2.ForeColor = [System.Drawing.Color]::White
$btnGoStep2.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnGoStep2.FlatAppearance.BorderSize = 0
$btnGoStep2.Enabled = $false
$btnGoStep2.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnGoStep2.Margin = New-Object System.Windows.Forms.Padding(2, 2, 0, 2)
[void]$tblS1Bottom.Controls.Add($btnGoStep2, 5, 0)

[void]$pnlS1Bottom.Controls.Add($tblS1Bottom)

# Step 1 中央スプリット（上: 未検出フォルダ手動指定 / 下: 22列変換プレビュー）
$splitS1 = New-Object System.Windows.Forms.SplitContainer
$splitS1.Dock = [System.Windows.Forms.DockStyle]::Fill
$splitS1.Orientation = [System.Windows.Forms.Orientation]::Horizontal
$splitS1.Size = New-Object System.Drawing.Size(1200, 500)
$splitS1.SplitterWidth = 6

# --- 上段: 未検出フォルダ解決パネル ---
$pnlMissingToolbar = New-Object System.Windows.Forms.Panel
$pnlMissingToolbar.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlMissingToolbar.Height = 62
$pnlMissingToolbar.BackColor = [System.Drawing.Color]::FromArgb(255, 251, 235)
$pnlMissingToolbar.Padding = New-Object System.Windows.Forms.Padding(8, 5, 8, 5)

$lblMissingTitle = New-Object System.Windows.Forms.Label
$lblMissingTitle.Text = "新フォルダ検索結果・未検出フォルダ指定（見つからないフォルダを選択して新しい場所を指定してください）"
$lblMissingTitle.Font = $fontBold
$lblMissingTitle.ForeColor = [System.Drawing.Color]::FromArgb(146, 64, 14)
$lblMissingTitle.AutoSize = $true
$lblMissingTitle.Location = New-Object System.Drawing.Point(8, 6)
[void]$pnlMissingToolbar.Controls.Add($lblMissingTitle)

$cmbMissingGroupMode = New-Object System.Windows.Forms.ComboBox
$cmbMissingGroupMode.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
[void]$cmbMissingGroupMode.Items.AddRange(@("日付・催事単位（配下を一括指定）", "個別フォルダ単位（1フォルダずつ指定）"))
$cmbMissingGroupMode.SelectedIndex = 0
$cmbMissingGroupMode.Location = New-Object System.Drawing.Point(8, 30)
$cmbMissingGroupMode.Size = New-Object System.Drawing.Size(245, 23)
[void]$pnlMissingToolbar.Controls.Add($cmbMissingGroupMode)

$chkMissingOnly = New-Object System.Windows.Forms.CheckBox
$chkMissingOnly.Text = "未検出のみ表示"
$chkMissingOnly.Checked = $true
$chkMissingOnly.AutoSize = $true
$chkMissingOnly.Location = New-Object System.Drawing.Point(264, 33)
[void]$pnlMissingToolbar.Controls.Add($chkMissingOnly)

$btnSetDevFolder = New-Object System.Windows.Forms.Button
$btnSetDevFolder.Text = "現像後フォルダ指定..."
$btnSetDevFolder.BackColor = $clrAccent
$btnSetDevFolder.ForeColor = [System.Drawing.Color]::White
$btnSetDevFolder.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnSetDevFolder.FlatAppearance.BorderSize = 0
$btnSetDevFolder.Location = New-Object System.Drawing.Point(392, 28)
$btnSetDevFolder.Size = New-Object System.Drawing.Size(152, 26)
[void]$pnlMissingToolbar.Controls.Add($btnSetDevFolder)

$btnSetImpFolder = New-Object System.Windows.Forms.Button
$btnSetImpFolder.Text = "取込元フォルダ指定..."
$btnSetImpFolder.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
$btnSetImpFolder.ForeColor = [System.Drawing.Color]::White
$btnSetImpFolder.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnSetImpFolder.FlatAppearance.BorderSize = 0
$btnSetImpFolder.Location = New-Object System.Drawing.Point(550, 28)
$btnSetImpFolder.Size = New-Object System.Drawing.Size(152, 26)
[void]$pnlMissingToolbar.Controls.Add($btnSetImpFolder)

$btnSetRawFolder = New-Object System.Windows.Forms.Button
$btnSetRawFolder.Text = "RAWフォルダ指定..."
$btnSetRawFolder.BackColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
$btnSetRawFolder.ForeColor = [System.Drawing.Color]::White
$btnSetRawFolder.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnSetRawFolder.FlatAppearance.BorderSize = 0
$btnSetRawFolder.Location = New-Object System.Drawing.Point(708, 28)
$btnSetRawFolder.Size = New-Object System.Drawing.Size(142, 26)
[void]$pnlMissingToolbar.Controls.Add($btnSetRawFolder)

$btnClearFolderSpec = New-Object System.Windows.Forms.Button
$btnClearFolderSpec.Text = "パスを空欄クリア"
$btnClearFolderSpec.Location = New-Object System.Drawing.Point(858, 28)
$btnClearFolderSpec.Size = New-Object System.Drawing.Size(118, 26)
[void]$pnlMissingToolbar.Controls.Add($btnClearFolderSpec)

$dgvMissing = New-Object System.Windows.Forms.DataGridView
Initialize-GridStyle -Grid $dgvMissing
$dgvMissing.Dock = [System.Windows.Forms.DockStyle]::Fill
$dgvMissing.ReadOnly = $true
foreach ($colSpec in @(
    @{ N = "Category";     H = "区分";       W = 68 },
    @{ N = "ShootDate";    H = "撮影日";     W = 92 },
    @{ N = "EventName";    H = "催事・併せ名"; W = 155 },
    @{ N = "RelativePath"; H = "対象フォルダ"; W = 135 },
    @{ N = "RowCount";     H = "行数";       W = 54 },
    @{ N = "MissingStatus";H = "検出状況";   W = 190 },
    @{ N = "DevStatus";    H = "現像後";     W = 175 },
    @{ N = "ImpStatus";    H = "取込元";     W = 155 },
    @{ N = "RawStatus";    H = "RAW";        W = 155 }
)) {
    $c = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $c.Name = $colSpec.N
    $c.HeaderText = $colSpec.H
    $c.Width = $colSpec.W
    [void]$dgvMissing.Columns.Add($c)
}

[void]$splitS1.Panel1.Controls.Add($dgvMissing)
[void]$splitS1.Panel1.Controls.Add($pnlMissingToolbar)

# --- 下段: 22列変換プレビュー ---
$pnlPreviewToolbar = New-Object System.Windows.Forms.Panel
$pnlPreviewToolbar.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlPreviewToolbar.Height = 36
$pnlPreviewToolbar.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)

$lblPreviewTitle = New-Object System.Windows.Forms.Label
$lblPreviewTitle.Text = "変換結果プレビュー（22列）： 0 件"
$lblPreviewTitle.Font = $fontBold
$lblPreviewTitle.AutoSize = $true
$lblPreviewTitle.Location = New-Object System.Drawing.Point(8, 10)
[void]$pnlPreviewToolbar.Controls.Add($lblPreviewTitle)

$cmbPrevCat = New-Object System.Windows.Forms.ComboBox
$cmbPrevCat.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
[void]$cmbPrevCat.Items.AddRange(@("区分: すべて", "イベント", "併せ", "個撮", "その他"))
$cmbPrevCat.SelectedIndex = 0
$cmbPrevCat.Location = New-Object System.Drawing.Point(340, 6)
$cmbPrevCat.Size = New-Object System.Drawing.Size(115, 23)
[void]$pnlPreviewToolbar.Controls.Add($cmbPrevCat)

$cmbPrevState = New-Object System.Windows.Forms.ComboBox
$cmbPrevState.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
[void]$cmbPrevState.Items.AddRange(@("検出状態: すべて", "全検出のみ", "一部未検出のみ", "全未検出のみ"))
$cmbPrevState.SelectedIndex = 0
$cmbPrevState.Location = New-Object System.Drawing.Point(462, 6)
$cmbPrevState.Size = New-Object System.Drawing.Size(135, 23)
[void]$pnlPreviewToolbar.Controls.Add($cmbPrevState)

$txtPrevKeyword = New-Object System.Windows.Forms.TextBox
$txtPrevKeyword.Location = New-Object System.Drawing.Point(606, 6)
$txtPrevKeyword.Size = New-Object System.Drawing.Size(220, 23)
[void]$pnlPreviewToolbar.Controls.Add($txtPrevKeyword)

$lblPrevHint = New-Object System.Windows.Forms.Label
$lblPrevHint.Text = "キーワード絞込（モデル/キャラ/催事/パス）"
$lblPrevHint.ForeColor = [System.Drawing.Color]::FromArgb(100, 116, 139)
$lblPrevHint.AutoSize = $true
$lblPrevHint.Location = New-Object System.Drawing.Point(834, 10)
[void]$pnlPreviewToolbar.Controls.Add($lblPrevHint)

$dgvConverted = New-Object System.Windows.Forms.DataGridView
Initialize-GridStyle -Grid $dgvConverted
$dgvConverted.Dock = [System.Windows.Forms.DockStyle]::Fill
$dgvConverted.ReadOnly = $true
foreach ($colSpec in @(
    @{ N = "MatchNote";        H = "検出状態";     W = 140 },
    @{ N = "ShootDate";        H = "撮影日";       W = 86 },
    @{ N = "Category";         H = "撮影区分";     W = 68 },
    @{ N = "EventName";        H = "催事・場所名"; W = 130 },
    @{ N = "CostumeOrChar";    H = "衣装・キャラ"; W = 115 },
    @{ N = "ModelName";        H = "モデル名";     W = 115 },
    @{ N = "XAccount";         H = "Xアカウント";  W = 125 },
    @{ N = "MultiFolder";      H = "複数";         W = 48 },
    @{ N = "SentStatus";       H = "送付状況";     W = 72 },
    @{ N = "Comment";          H = "コメント";     W = 100 },
    @{ N = "RelativePath";     H = "相対パス";     W = 110 },
    @{ N = "DevBaseFolder";    H = "現像後フォルダ"; W = 175 },
    @{ N = "ImportBaseFolder"; H = "取込フォルダ"; W = 155 },
    @{ N = "RawBaseFolder";    H = "RAWフォルダ";  W = 145 },
    @{ N = "PersonIndex";      H = "連番";         W = 44 }
)) {
    $c = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $c.Name = $colSpec.N
    $c.HeaderText = $colSpec.H
    $c.Width = $colSpec.W
    [void]$dgvConverted.Columns.Add($c)
}

[void]$splitS1.Panel2.Controls.Add($dgvConverted)
[void]$splitS1.Panel2.Controls.Add($pnlPreviewToolbar)

[void]$tabStep1.Controls.Add($splitS1)
[void]$tabStep1.Controls.Add($pnlS1Bottom)
[void]$tabStep1.Controls.Add($pnlS1Top)

# ==============================================================================
# STEP 2 UI 構築
# ==============================================================================
$pnlS2Top = New-Object System.Windows.Forms.Panel
$pnlS2Top.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlS2Top.Height = 120
$pnlS2Top.BackColor = [System.Drawing.Color]::White
$pnlS2Top.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle
$pnlS2Top.Padding = New-Object System.Windows.Forms.Padding(10, 8, 10, 8)

$tblS2Top = New-Object System.Windows.Forms.TableLayoutPanel
$tblS2Top.Dock = [System.Windows.Forms.DockStyle]::Fill
$tblS2Top.ColumnCount = 4
$tblS2Top.RowCount = 3
[void]$tblS2Top.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 185)))
[void]$tblS2Top.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
[void]$tblS2Top.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 84)))
[void]$tblS2Top.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 70)))
[void]$tblS2Top.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 33)))
[void]$tblS2Top.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Absolute, 33)))
[void]$tblS2Top.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 100)))

$lblS2In = New-Object System.Windows.Forms.Label
$lblS2In.Text = "変換済み22列Excel (.xlsx):"
$lblS2In.Font = $fontBold
$lblS2In.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblS2In.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS2Top.Controls.Add($lblS2In, 0, 0)

$txtS2ConvertedIn = New-Object System.Windows.Forms.TextBox
$txtS2ConvertedIn.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtS2ConvertedIn.Margin = New-Object System.Windows.Forms.Padding(3, 5, 6, 3)
[void]$tblS2Top.Controls.Add($txtS2ConvertedIn, 1, 0)

$btnS2BrowseIn = New-Object System.Windows.Forms.Button
$btnS2BrowseIn.Text = "参照..."
$btnS2BrowseIn.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnS2BrowseIn.Margin = New-Object System.Windows.Forms.Padding(2, 3, 4, 3)
[void]$tblS2Top.Controls.Add($btnS2BrowseIn, 2, 0)

$btnS2OpenIn = New-Object System.Windows.Forms.Button
$btnS2OpenIn.Text = "開く"
$btnS2OpenIn.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnS2OpenIn.Margin = New-Object System.Windows.Forms.Padding(2, 3, 0, 3)
[void]$tblS2Top.Controls.Add($btnS2OpenIn, 3, 0)

$lblS2Target = New-Object System.Windows.Forms.Label
$lblS2Target.Text = "統合先 本番台帳 (.xlsx):"
$lblS2Target.Font = $fontBold
$lblS2Target.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblS2Target.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS2Top.Controls.Add($lblS2Target, 0, 1)

$txtS2TargetLedger = New-Object System.Windows.Forms.TextBox
$txtS2TargetLedger.Text = $state.Config.ExcelPath
$txtS2TargetLedger.Dock = [System.Windows.Forms.DockStyle]::Fill
$txtS2TargetLedger.Margin = New-Object System.Windows.Forms.Padding(3, 5, 6, 3)
[void]$tblS2Top.Controls.Add($txtS2TargetLedger, 1, 1)

$btnS2BrowseTarget = New-Object System.Windows.Forms.Button
$btnS2BrowseTarget.Text = "参照..."
$btnS2BrowseTarget.Dock = [System.Windows.Forms.DockStyle]::Fill
$btnS2BrowseTarget.Margin = New-Object System.Windows.Forms.Padding(2, 3, 4, 3)
[void]$tblS2Top.Controls.Add($btnS2BrowseTarget, 2, 1)

$pnlS2DryBar = New-Object System.Windows.Forms.Panel
$pnlS2DryBar.Dock = [System.Windows.Forms.DockStyle]::Fill
$pnlS2DryBar.Margin = New-Object System.Windows.Forms.Padding(0, 4, 0, 0)

$btnRunDryRun = New-Object System.Windows.Forms.Button
$btnRunDryRun.Text = "③ 統合プレビュー（ドライラン実行）"
$btnRunDryRun.Font = $fontBold
$btnRunDryRun.BackColor = $clrPrimary
$btnRunDryRun.ForeColor = [System.Drawing.Color]::White
$btnRunDryRun.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnRunDryRun.FlatAppearance.BorderSize = 0
$btnRunDryRun.Dock = [System.Windows.Forms.DockStyle]::Left
$btnRunDryRun.Width = 285

$lblS2RuleNote = New-Object System.Windows.Forms.Label
$lblS2RuleNote.Text = "  統合ルール：既存の入力値を最優先し、空欄項目のみ補完（送付状況は未送付→送付済みのみ昇格）／本番書込前に自動バックアップ作成"
$lblS2RuleNote.ForeColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
$lblS2RuleNote.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblS2RuleNote.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft

[void]$pnlS2DryBar.Controls.Add($lblS2RuleNote)
[void]$pnlS2DryBar.Controls.Add($btnRunDryRun)
[void]$tblS2Top.Controls.Add($pnlS2DryBar, 0, 2)
$tblS2Top.SetColumnSpan($pnlS2DryBar, 4)

[void]$pnlS2Top.Controls.Add($tblS2Top)

# Step 2 サマリー＆フィルタバー
$pnlS2Summary = New-Object System.Windows.Forms.Panel
$pnlS2Summary.Dock = [System.Windows.Forms.DockStyle]::Top
$pnlS2Summary.Height = 38
$pnlS2Summary.BackColor = [System.Drawing.Color]::FromArgb(241, 245, 249)
$pnlS2Summary.Padding = New-Object System.Windows.Forms.Padding(8, 4, 8, 4)

$tblS2Summary = New-Object System.Windows.Forms.TableLayoutPanel
$tblS2Summary.Dock = [System.Windows.Forms.DockStyle]::Fill
$tblS2Summary.ColumnCount = 2
$tblS2Summary.RowCount = 1
[void]$tblS2Summary.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
[void]$tblS2Summary.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 190)))
[void]$tblS2Summary.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 100)))

$lblS2Summary = New-Object System.Windows.Forms.Label
$lblS2Summary.Text = "ドライラン未実行：「③ 統合プレビュー」を押して差分を確認してください。"
$lblS2Summary.Font = $fontBold
$lblS2Summary.Dock = [System.Windows.Forms.DockStyle]::Fill
$lblS2Summary.TextAlign = [System.Drawing.ContentAlignment]::MiddleLeft
[void]$tblS2Summary.Controls.Add($lblS2Summary, 0, 0)

$cmbS2ActionFilter = New-Object System.Windows.Forms.ComboBox
$cmbS2ActionFilter.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
[void]$cmbS2ActionFilter.Items.AddRange(@("処理区分: すべて", "既存補完", "新規追加", "複数名追加", "変更なし"))
$cmbS2ActionFilter.SelectedIndex = 0
$cmbS2ActionFilter.Dock = [System.Windows.Forms.DockStyle]::Fill
$cmbS2ActionFilter.Margin = New-Object System.Windows.Forms.Padding(6, 3, 0, 2)
[void]$tblS2Summary.Controls.Add($cmbS2ActionFilter, 1, 0)

[void]$pnlS2Summary.Controls.Add($tblS2Summary)

# Step 2 差分プレビューグリッド
$dgvMergePreview = New-Object System.Windows.Forms.DataGridView
Initialize-GridStyle -Grid $dgvMergePreview
$dgvMergePreview.Dock = [System.Windows.Forms.DockStyle]::Fill
$dgvMergePreview.ReadOnly = $true
foreach ($colSpec in @(
    @{ N = "Action";        H = "処理区分";     W = 92 },
    @{ N = "ShootDate";     H = "撮影日";       W = 88 },
    @{ N = "Category";      H = "撮影区分";     W = 68 },
    @{ N = "EventName";     H = "催事・場所名"; W = 140 },
    @{ N = "RelativePath";  H = "相対パス";     W = 120 },
    @{ N = "ModelName";     H = "モデル名";     W = 125 },
    @{ N = "CostumeOrChar"; H = "衣装・キャラ"; W = 125 },
    @{ N = "XAccount";      H = "Xアカウント";  W = 130 },
    @{ N = "SentStatus";    H = "送付状況";     W = 74 },
    @{ N = "Detail";        H = "反映詳細";     W = 280 }
)) {
    $c = New-Object System.Windows.Forms.DataGridViewTextBoxColumn
    $c.Name = $colSpec.N
    $c.HeaderText = $colSpec.H
    $c.Width = $colSpec.W
    [void]$dgvMergePreview.Columns.Add($c)
}

# Step 2 下部アクションバー
$pnlS2Bottom = New-Object System.Windows.Forms.Panel
$pnlS2Bottom.Dock = [System.Windows.Forms.DockStyle]::Bottom
$pnlS2Bottom.Height = 54
$pnlS2Bottom.BackColor = [System.Drawing.Color]::White
$pnlS2Bottom.BorderStyle = [System.Windows.Forms.BorderStyle]::FixedSingle

$btnExecuteMerge = New-Object System.Windows.Forms.Button
$btnExecuteMerge.Text = "④ 本番台帳へ統合を実行（自動バックアップ付）"
$btnExecuteMerge.Font = $fontBold
$btnExecuteMerge.BackColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
$btnExecuteMerge.ForeColor = [System.Drawing.Color]::White
$btnExecuteMerge.FlatStyle = [System.Windows.Forms.FlatStyle]::Flat
$btnExecuteMerge.FlatAppearance.BorderSize = 0
$btnExecuteMerge.Enabled = $false
$btnExecuteMerge.Location = New-Object System.Drawing.Point(12, 10)
$btnExecuteMerge.Size = New-Object System.Drawing.Size(340, 32)
[void]$pnlS2Bottom.Controls.Add($btnExecuteMerge)

$btnOpenBackupDir = New-Object System.Windows.Forms.Button
$btnOpenBackupDir.Text = "バックアップ保存先を開く"
$btnOpenBackupDir.Enabled = $false
$btnOpenBackupDir.Location = New-Object System.Drawing.Point(366, 11)
$btnOpenBackupDir.Size = New-Object System.Drawing.Size(175, 30)
[void]$pnlS2Bottom.Controls.Add($btnOpenBackupDir)

$btnOpenLedgerDir = New-Object System.Windows.Forms.Button
$btnOpenLedgerDir.Text = "本番台帳フォルダを開く"
$btnOpenLedgerDir.Location = New-Object System.Drawing.Point(550, 11)
$btnOpenLedgerDir.Size = New-Object System.Drawing.Size(165, 30)
[void]$pnlS2Bottom.Controls.Add($btnOpenLedgerDir)

[void]$tabStep2.Controls.Add($dgvMergePreview)
[void]$tabStep2.Controls.Add($pnlS2Bottom)
[void]$tabStep2.Controls.Add($pnlS2Summary)
[void]$tabStep2.Controls.Add($pnlS2Top)

# ==============================================================================
# UI 更新関数
# ==============================================================================
function Load-SheetsFromInputFile {
    param([string]$PathToLoad)
    $dgvSheets.Rows.Clear()
    $state.LoadedInputPath = ""
    $state.DetectedSheets = New-Object 'System.Collections.Generic.List[object]'
    $state.ConvertedRecords = New-Object 'System.Collections.Generic.List[object]'
    $dgvMissing.Rows.Clear()
    $dgvConverted.Rows.Clear()
    $btnExportConverted.Enabled = $false
    $btnGoStep2.Enabled = $false

    if ([string]::IsNullOrWhiteSpace($PathToLoad) -or -not (Test-Path -LiteralPath $PathToLoad -PathType Leaf)) {
        return
    }
    try {
        Write-UiLog "入力ファイルのシート構成を解析しています: $PathToLoad"
        $sheets = Inspect-LegacyInputSource -InputPath $PathToLoad
        $state.LoadedInputPath = $PathToLoad
        $state.DetectedSheets = $sheets
        foreach ($sh in $sheets) {
            $fmtLabel = switch ($sh.FormatType) {
                "Event" { "イベント形式 (22列・サブフォルダ)" }
                "Awase" { "併せ形式 (13列・日付フォルダ)" }
                default { "未対応 / 対象外" }
            }
            $catVal = if (-not [string]::IsNullOrWhiteSpace($sh.DefaultCategory)) { $sh.DefaultCategory } else { "その他" }
            $note = if ($sh.HeaderRowIndex -ge 0) { "ヘッダー行: $($sh.HeaderRowIndex + 1)行目" } else { "撮影日ヘッダー未検出" }
            $rowIdx = $dgvSheets.Rows.Add($sh.SelectedByDefault, $sh.SheetName, $fmtLabel, $catVal, $sh.EstimatedRows, $note)
            $dgvSheets.Rows[$rowIdx].Tag = $sh
        }
        $targetCount = @($sheets | Where-Object { $_.SelectedByDefault }).Count
        Write-UiLog "シート検出完了：全 $($sheets.Count) シート中、変換対象 $targetCount シートを自動選択しました。"
    }
    catch {
        [System.Windows.Forms.MessageBox]::Show("ファイルの読み込みに失敗しました:`n$($_.Exception.Message)", "読込エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        Write-UiLog "読込エラー: $($_.Exception.Message)"
    }
}

function Refresh-MissingGrid {
    $dgvMissing.Rows.Clear()
    if ($state.ConvertedRecords.Count -eq 0) { return }
    $groupByDate = ($cmbMissingGroupMode.SelectedIndex -eq 0)
    $onlyMissing = $chkMissingOnly.Checked
    $summary = Build-MissingFolderSummary -Records $state.ConvertedRecords -GroupByDate $groupByDate
    $state.MissingViewItems = $summary

    $missCount = 0
    $allMissCount = 0
    foreach ($item in $summary) {
        if ($item.HasMissing) { $missCount++ }
        if ($item.AllMissing) { $allMissCount++ }
        if ($onlyMissing -and -not $item.HasMissing) { continue }
        $rIdx = $dgvMissing.Rows.Add(
            $item.Category,
            $item.ShootDate,
            $item.EventName,
            $item.RelativePath,
            $item.RowCount,
            $item.MissingStatus,
            $item.DevStatus,
            $item.ImpStatus,
            $item.RawStatus
        )
        $dgvMissing.Rows[$rIdx].Tag = $item
        if ($item.AllMissing) {
            $dgvMissing.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(254, 226, 226)
        }
        elseif ($item.HasMissing) {
            $dgvMissing.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(254, 243, 199)
        }
        else {
            $dgvMissing.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(236, 253, 245)
        }
    }

    $unitName = if ($groupByDate) { "日付・催事グループ" } else { "フォルダ" }
    $lblMissingTitle.Text = "新フォルダ検索結果（$unitName 全 $($summary.Count) 件 / 未検出あり: $missCount 件 / 3種とも未検出: $allMissCount 件）"
}

function Refresh-ConvertedGrid {
    $dgvConverted.Rows.Clear()
    if ($state.ConvertedRecords.Count -eq 0) {
        $lblPreviewTitle.Text = "変換結果プレビュー（22列）： 0 件"
        return
    }
    $catFilter = if ($cmbPrevCat.SelectedIndex -gt 0) { [string]$cmbPrevCat.SelectedItem } else { "" }
    $stMode = $cmbPrevState.SelectedIndex
    $kw = $txtPrevKeyword.Text.Trim().ToLowerInvariant()

    $shown = 0
    $fullOk = 0
    $partMiss = 0
    $allMiss = 0

    foreach ($rec in $state.ConvertedRecords) {
        if ($rec.MatchNote -eq "全検出(現像/取込/RAW)") { $fullOk++ }
        elseif ($rec.MatchNote -eq "全未検出") { $allMiss++ }
        else { $partMiss++ }

        if (-not [string]::IsNullOrWhiteSpace($catFilter) -and $rec.Category -ne $catFilter) { continue }
        if ($stMode -eq 1 -and $rec.MatchNote -ne "全検出(現像/取込/RAW)") { continue }
        if ($stMode -eq 2 -and -not $rec.MatchNote.StartsWith("一部未検出")) { continue }
        if ($stMode -eq 3 -and $rec.MatchNote -ne "全未検出") { continue }
        if (-not [string]::IsNullOrWhiteSpace($kw)) {
            $hay = "$($rec.ShootDate) $($rec.Category) $($rec.EventName) $($rec.CostumeOrChar) $($rec.ModelName) $($rec.XAccount) $($rec.RelativePath) $($rec.DevBaseFolder) $($rec.ImportBaseFolder) $($rec.RawBaseFolder)".ToLowerInvariant()
            if ($hay.IndexOf($kw) -lt 0) { continue }
        }

        $rIdx = $dgvConverted.Rows.Add(
            $rec.MatchNote,
            $rec.ShootDate,
            $rec.Category,
            $rec.EventName,
            $rec.CostumeOrChar,
            $rec.ModelName,
            $rec.XAccount,
            $rec.MultiFolder,
            $rec.SentStatus,
            $rec.Comment,
            $rec.RelativePath,
            $rec.DevBaseFolder,
            $rec.ImportBaseFolder,
            $rec.RawBaseFolder,
            $rec.PersonIndex
        )
        $dgvConverted.Rows[$rIdx].Tag = $rec
        if ($rec.MatchNote -eq "全検出(現像/取込/RAW)") {
            $dgvConverted.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(240, 253, 244)
        }
        elseif ($rec.MatchNote -eq "全未検出") {
            $dgvConverted.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(254, 242, 242)
        }
        else {
            $dgvConverted.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(255, 251, 235)
        }
        $shown++
    }
    $lblPreviewTitle.Text = "変換結果プレビュー：表示 $shown / 全 $($state.ConvertedRecords.Count) 件（全検出 $fullOk / 一部未検出 $partMiss / 全未検出 $allMiss）"
}

function Refresh-MergePreviewGrid {
    $dgvMergePreview.Rows.Clear()
    if ($null -eq $state.MergePlan) { return }
    $actFilter = if ($cmbS2ActionFilter.SelectedIndex -gt 0) { [string]$cmbS2ActionFilter.SelectedItem } else { "" }

    foreach ($p in $state.MergePlan.PreviewItems) {
        if (-not [string]::IsNullOrWhiteSpace($actFilter) -and $p.Action -ne $actFilter) { continue }
        $rIdx = $dgvMergePreview.Rows.Add(
            $p.Action,
            $p.ShootDate,
            $p.Category,
            $p.EventName,
            $p.RelativePath,
            $p.ModelName,
            $p.CostumeOrChar,
            $p.XAccount,
            $p.SentStatus,
            $p.Detail
        )
        switch ($p.Action) {
            "既存補完"   { $dgvMergePreview.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(219, 234, 254) }
            "新規追加"   { $dgvMergePreview.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(220, 252, 231) }
            "複数名追加" { $dgvMergePreview.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(254, 243, 199) }
            default      { $dgvMergePreview.Rows[$rIdx].DefaultCellStyle.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252) }
        }
    }
}

function Invoke-ManualFolderAssignment {
    param([string]$Kind, [string]$KindLabel)
    if ($dgvMissing.SelectedRows.Count -eq 0) {
        [System.Windows.Forms.MessageBox]::Show("先に上のリストから対象の行を選択してください。", "選択確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
        return
    }
    $selItem = $dgvMissing.SelectedRows[0].Tag
    if ($null -eq $selItem) { return }

    $groupByDate = ($cmbMissingGroupMode.SelectedIndex -eq 0)
    $initDir = switch ($Kind) {
        "Dev"    { if ($state.Config.DevelopedArchiveRoot -and [System.IO.Directory]::Exists($state.Config.DevelopedArchiveRoot)) { $state.Config.DevelopedArchiveRoot } else { $state.Config.DevelopedRoot } }
        "Import" { if ($state.Config.ImportArchiveRoot -and [System.IO.Directory]::Exists($state.Config.ImportArchiveRoot)) { $state.Config.ImportArchiveRoot } else { $state.Config.ImportRoot1 } }
        "Raw"    { if ($state.Config.RawArchiveRoot -and [System.IO.Directory]::Exists($state.Config.RawArchiveRoot)) { $state.Config.RawArchiveRoot } else { $state.Config.RawSaveRoot } }
        default  { "" }
    }

    $desc = if ($groupByDate) {
        "[$KindLabel] $($selItem.ShootDate) $($selItem.EventName)（$($selItem.Category)）の日付フォルダを選択してください（イベントの場合は配下サブフォルダへ一括反映）"
    } else {
        "[$KindLabel] $($selItem.RelativePath)（$($selItem.Category) / $($selItem.EventName)）の実フォルダを選択してください"
    }

    $picked = Select-FolderModern -Description $desc -InitialDir $initDir
    if ([string]::IsNullOrWhiteSpace($picked)) { return }

    $cnt = 0
    if ($groupByDate) {
        $cnt = Apply-ManualDateFolderOverride -Records $state.ConvertedRecords -DateGroupKey $selItem.DateGroupKey -Kind $Kind -SelectedDateFolderPath $picked
        if ($cnt -eq 0 -and $selItem.SourceType -eq "Event") {
            [System.Windows.Forms.MessageBox]::Show("選択した日付フォルダ配下に一致するサブフォルダ（01, 02等）が見つかりませんでした。`nサブフォルダ名が変わっている場合は「個別フォルダ単位」へ切り替えて直接指定してください。`n`n選択パス: $picked", "一致なし", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
    }
    else {
        $cnt = Apply-ManualSingleFolderOverride -Records $state.ConvertedRecords -SourceType $selItem.SourceType -CurrentRelativePath $selItem.RelativePath -Kind $Kind -SelectedFolderPath $picked
    }

    Write-UiLog "手動指定反映 [$KindLabel]: $picked → $cnt 行を更新しました。"
    Refresh-MissingGrid
    Refresh-ConvertedGrid
}

# ==============================================================================
# イベントハンドラ登録
# ==============================================================================
$form.Add_Shown({
    try {
        $splitS1.Panel1MinSize = 140
        $splitS1.Panel2MinSize = 150
        $targetDist = [int]($splitS1.Height * 0.45)
        if ($targetDist -ge $splitS1.Panel1MinSize -and $targetDist -le ($splitS1.Height - $splitS1.Panel2MinSize)) {
            $splitS1.SplitterDistance = $targetDist
        }
    }
    catch { }
})

$form.Add_DragEnter({
    param($s, $e)
    if ($e.Data.GetDataPresent([System.Windows.Forms.DataFormats]::FileDrop)) {
        $e.Effect = [System.Windows.Forms.DragDropEffects]::Copy
    }
})

$form.Add_DragDrop({
    param($s, $e)
    $files = $e.Data.GetData([System.Windows.Forms.DataFormats]::FileDrop)
    if ($null -ne $files -and $files.Length -gt 0) {
        $f = [string]$files[0]
        if ($tabMain.SelectedTab -eq $tabStep1) {
            $txtLegacyPath.Text = $f
            Load-SheetsFromInputFile -PathToLoad $f
        }
        else {
            $txtS2ConvertedIn.Text = $f
            $state.MergePlan = $null
            $btnExecuteMerge.Enabled = $false
        }
    }
})

$btnBrowseLegacy.Add_Click({
    $ofd = New-Object System.Windows.Forms.OpenFileDialog
    $ofd.Title = "旧撮影DBファイルを選択（Excel .xlsx または CSV/TSV）"
    $ofd.Filter = "Excel / CSV ファイル (*.xlsx;*.csv;*.tsv;*.txt)|*.xlsx;*.csv;*.tsv;*.txt|すべてのファイル (*.*)|*.*"
    try {
        if ($ofd.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $txtLegacyPath.Text = $ofd.FileName
            Load-SheetsFromInputFile -PathToLoad $ofd.FileName
        }
    }
    finally { $ofd.Dispose() }
})

$txtLegacyPath.Add_KeyDown({
    param($s, $e)
    if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Enter) {
        $e.SuppressKeyPress = $true
        Load-SheetsFromInputFile -PathToLoad $txtLegacyPath.Text.Trim()
    }
})

$btnReloadSheets.Add_Click({
    Load-SheetsFromInputFile -PathToLoad $txtLegacyPath.Text.Trim()
})

$btnBrowseIni.Add_Click({
    $ofd = New-Object System.Windows.Forms.OpenFileDialog
    $ofd.Title = "PhotoTools の settings.ini を選択"
    $ofd.Filter = "INIファイル (*.ini)|*.ini|すべてのファイル (*.*)|*.*"
    try {
        if ($ofd.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $txtIniPath.Text = $ofd.FileName
            $state.Config = Read-LegacySettingsIni -IniPath $ofd.FileName
            $lblIniStatus.Text = if ($state.Config.LoadedFromFile) { "読込済" } else { "既定値" }
            $lblIniStatus.ForeColor = if ($state.Config.LoadedFromFile) { $clrAccent } else { [System.Drawing.Color]::DarkGoldenrod }
            if (-not [string]::IsNullOrWhiteSpace($state.Config.ExcelPath)) {
                $txtS2TargetLedger.Text = $state.Config.ExcelPath
            }
            Write-UiLog "settings.ini を読み込みました: $($ofd.FileName)"
        }
    }
    finally { $ofd.Dispose() }
})

$dgvSheets.Add_CurrentCellDirtyStateChanged({
    if ($dgvSheets.IsCurrentCellDirty) {
        [void]$dgvSheets.CommitEdit([System.Windows.Forms.DataGridViewDataErrorContexts]::Commit)
    }
})

$btnRunStep1Scan.Add_Click({
    [void]$dgvSheets.EndEdit()
    $srcPath = $txtLegacyPath.Text.Trim()
    if ([string]::IsNullOrWhiteSpace($srcPath) -or -not (Test-Path -LiteralPath $srcPath -PathType Leaf)) {
        [System.Windows.Forms.MessageBox]::Show("旧リストファイル（.xlsx / .csv）を選択してください。", "入力確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }
    if ($dgvSheets.Rows.Count -eq 0 -or -not [string]::Equals($state.LoadedInputPath, $srcPath, [System.StringComparison]::OrdinalIgnoreCase)) {
        Load-SheetsFromInputFile -PathToLoad $srcPath
    }

    $selectedTargets = New-Object 'System.Collections.Generic.List[object]'
    foreach ($row in $dgvSheets.Rows) {
        $rawUse = $row.Cells["Use"].Value
        $isUse = if ($null -ne $rawUse) { [bool]$rawUse } else { $false }
        if (-not $isUse) { continue }
        $meta = $row.Tag
        if ($null -eq $meta -or ($meta.FormatType -ne "Event" -and $meta.FormatType -ne "Awase")) { continue }
        $catVal = [string]$row.Cells["Category"].Value
        [void]$selectedTargets.Add([PSCustomObject]@{ Meta = $meta; Category = $catVal })
    }
    if ($selectedTargets.Count -eq 0) {
        [System.Windows.Forms.MessageBox]::Show("変換対象シートが1つも選択されていません。対象チェックボックスを確認してください。", "シート未選択", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }

    $btnRunStep1Scan.Enabled = $false
    $form.Cursor = [System.Windows.Forms.Cursors]::WaitCursor
    try {
        $state.Config = Read-LegacySettingsIni -IniPath $txtIniPath.Text.Trim()
        if (-not [string]::IsNullOrWhiteSpace($state.Config.ExcelPath) -and [string]::IsNullOrWhiteSpace($txtS2TargetLedger.Text)) {
            $txtS2TargetLedger.Text = $state.Config.ExcelPath
        }

        Write-UiLog "Step 1 開始：選択された $($selectedTargets.Count) シートを解析しています..."
        $allRecords = New-Object 'System.Collections.Generic.List[object]'
        foreach ($t in $selectedTargets) {
            $parsed = Parse-LegacySheetRecords -SheetMeta $t.Meta -OverrideCategory $t.Category -SkipBlankAwaseSlots $chkSkipAwaseBlank.Checked
            foreach ($rec in $parsed) { [void]$allRecords.Add($rec) }
            Write-UiLog "  シート「$($t.Meta.SheetName)」($($t.Category)): $($parsed.Count) 行を抽出"
        }

        Write-UiLog "settings.ini 全8ルート（現行＋アーカイブ年/期）をスキャンしています..."
        $idx = Build-AllRootsSearchIndex -Config $state.Config -LogCallback { param($m) Write-UiLog "  $m" }
        $state.SearchIndex = $idx
        Write-UiLog "ルートスキャン完了：オンライン $($idx.OnlineRoots.Count) ルート / オフライン $($idx.OfflineRoots.Count) ルート / 検出フォルダ $($idx.TotalFolders) 件"

        Apply-AllRootsAutoSearch -Records $allRecords -SearchIndex $idx
        $state.ConvertedRecords = $allRecords

        Refresh-MissingGrid
        Refresh-ConvertedGrid

        $btnExportConverted.Enabled = ($allRecords.Count -gt 0)
        $missGroups = @($state.MissingViewItems | Where-Object { $_.HasMissing }).Count
        $allMissGroups = @($state.MissingViewItems | Where-Object { $_.AllMissing }).Count

        Write-UiLog "解析＆新フォルダ自動検索が完了しました：合計 $($allRecords.Count) 行（未検出ありグループ: $missGroups 件 / 3種とも未検出: $allMissGroups 件）"
        if ($missGroups -gt 0) {
            [System.Windows.Forms.MessageBox]::Show(
                "解析と全8ルート検索が完了しました（合計 $($allRecords.Count) 行）。`n`n未検出フォルダを含むグループが $missGroups 件あります（うち3種とも未検出: $allMissGroups 件）。`n上段の「新フォルダ検索結果」から対象を選択し、新しいフォルダを指定してください。`n（削除済み等で存在しない種別は、そのまま空欄で22列Excel出力へ進めます）",
                "未検出フォルダの確認",
                [System.Windows.Forms.MessageBoxButtons]::OK,
                [System.Windows.Forms.MessageBoxIcon]::Information
            ) | Out-Null
        }
    }
    catch {
        [System.Windows.Forms.MessageBox]::Show("解析中にエラーが発生しました:`n$($_.Exception.Message)", "解析エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        Write-UiLog "解析エラー: $($_.Exception.Message)"
    }
    finally {
        $form.Cursor = [System.Windows.Forms.Cursors]::Default
        $btnRunStep1Scan.Enabled = $true
    }
})

$cmbMissingGroupMode.Add_SelectedIndexChanged({ Refresh-MissingGrid })
$chkMissingOnly.Add_CheckedChanged({ Refresh-MissingGrid })
$cmbPrevCat.Add_SelectedIndexChanged({ Refresh-ConvertedGrid })
$cmbPrevState.Add_SelectedIndexChanged({ Refresh-ConvertedGrid })
$txtPrevKeyword.Add_TextChanged({ Refresh-ConvertedGrid })

$btnSetDevFolder.Add_Click({ Invoke-ManualFolderAssignment -Kind "Dev" -KindLabel "現像後フォルダ" })
$btnSetImpFolder.Add_Click({ Invoke-ManualFolderAssignment -Kind "Import" -KindLabel "取込元フォルダ" })
$btnSetRawFolder.Add_Click({ Invoke-ManualFolderAssignment -Kind "Raw" -KindLabel "RAWフォルダ" })
$dgvMissing.Add_CellDoubleClick({ Invoke-ManualFolderAssignment -Kind "Dev" -KindLabel "現像後フォルダ" })

$btnClearFolderSpec.Add_Click({
    if ($dgvMissing.SelectedRows.Count -eq 0) { return }
    $selItem = $dgvMissing.SelectedRows[0].Tag
    if ($null -eq $selItem) { return }
    $ans = [System.Windows.Forms.MessageBox]::Show(
        "選択中「$($selItem.ShootDate) $($selItem.EventName) / $($selItem.RelativePath)」の現像後・取込・RAWベースパスをすべて空欄へクリアしますか？",
        "空欄クリア確認",
        [System.Windows.Forms.MessageBoxButtons]::YesNo,
        [System.Windows.Forms.MessageBoxIcon]::Question
    )
    if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) { return }
    $groupByDate = ($cmbMissingGroupMode.SelectedIndex -eq 0)
    $cnt = Clear-FolderKindOverride -Records $state.ConvertedRecords -DateGroupKey $selItem.DateGroupKey -SourceType $selItem.SourceType -RelativePath $selItem.RelativePath -Kind "All" -IsDateLevel $groupByDate
    Write-UiLog "パスを空欄クリアしました: $cnt 行"
    Refresh-MissingGrid
    Refresh-ConvertedGrid
})

$btnBrowseConvertedOut.Add_Click({
    $sfd = New-Object System.Windows.Forms.SaveFileDialog
    $sfd.Title = "変換済み22列Excelの保存先を指定"
    $sfd.Filter = "Excel ブック (*.xlsx)|*.xlsx"
    $sfd.FileName = [System.IO.Path]::GetFileName($txtConvertedOut.Text)
    try {
        if ($sfd.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $txtConvertedOut.Text = $sfd.FileName
        }
    }
    finally { $sfd.Dispose() }
})

$btnExportConverted.Add_Click({
    if ($state.ConvertedRecords.Count -eq 0) { return }
    $outPath = $txtConvertedOut.Text.Trim()
    if ([string]::IsNullOrWhiteSpace($outPath)) {
        [System.Windows.Forms.MessageBox]::Show("変換後22列Excelの保存先パスを指定してください。", "保存先確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }
    $missCount = @($state.ConvertedRecords | Where-Object { $_.MatchNote -ne "全検出(現像/取込/RAW)" }).Count
    if ($missCount -gt 0) {
        $confirm = [System.Windows.Forms.MessageBox]::Show(
            "全 $($state.ConvertedRecords.Count) 行のうち、一部または全部のフォルダが未検出の行が $missCount 行あります。`n未検出の種別列は空欄のまま 22列Excel へ出力してよろしいですか？",
            "22列Excel 出力確認",
            [System.Windows.Forms.MessageBoxButtons]::YesNo,
            [System.Windows.Forms.MessageBoxIcon]::Question
        )
        if ($confirm -ne [System.Windows.Forms.DialogResult]::Yes) { return }
    }

    try {
        Export-ConvertedLedger22 -OutputPath $outPath -Records $state.ConvertedRecords
        $state.LastExportedPath = $outPath
        $txtS2ConvertedIn.Text = $outPath
        $btnOpenConverted.Enabled = $true
        $btnGoStep2.Enabled = $true
        $state.MergePlan = $null
        $btnExecuteMerge.Enabled = $false
        Write-UiLog "変換済み22列Excelを出力しました ($($state.ConvertedRecords.Count) 行): $outPath"
        [System.Windows.Forms.MessageBox]::Show(
            "変換済み22列Excelの出力が完了しました（$($state.ConvertedRecords.Count) 行）。`n`n保存先: $outPath`n`n「Excelで確認」で中身を目視チェック・必要なら手修正して保存したあと、「Step 2（本番統合）へ →」へ進んでください。",
            "Step 1 変換完了",
            [System.Windows.Forms.MessageBoxButtons]::OK,
            [System.Windows.Forms.MessageBoxIcon]::Information
        ) | Out-Null
    }
    catch {
        [System.Windows.Forms.MessageBox]::Show("Excel出力に失敗しました:`n$($_.Exception.Message)", "出力エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        Write-UiLog "出力エラー: $($_.Exception.Message)"
    }
})

$btnOpenConverted.Add_Click({
    $p = $txtConvertedOut.Text.Trim()
    if (-not [string]::IsNullOrWhiteSpace($p) -and (Test-Path -LiteralPath $p -PathType Leaf)) {
        Start-Process -FilePath $p
    }
})

$btnGoStep2.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($txtConvertedOut.Text.Trim())) {
        $txtS2ConvertedIn.Text = $txtConvertedOut.Text.Trim()
    }
    $tabMain.SelectedTab = $tabStep2
})

# ==============================================================================
# STEP 2 イベントハンドラ
# ==============================================================================
$btnS2BrowseIn.Add_Click({
    $ofd = New-Object System.Windows.Forms.OpenFileDialog
    $ofd.Title = "Step 1 で出力した変換済み22列Excelを選択"
    $ofd.Filter = "Excel ブック (*.xlsx)|*.xlsx"
    try {
        if ($ofd.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $txtS2ConvertedIn.Text = $ofd.FileName
            $state.MergePlan = $null
            $btnExecuteMerge.Enabled = $false
        }
    }
    finally { $ofd.Dispose() }
})

$btnS2OpenIn.Add_Click({
    $p = $txtS2ConvertedIn.Text.Trim()
    if (-not [string]::IsNullOrWhiteSpace($p) -and (Test-Path -LiteralPath $p -PathType Leaf)) {
        Start-Process -FilePath $p
    }
})

$btnS2BrowseTarget.Add_Click({
    $ofd = New-Object System.Windows.Forms.OpenFileDialog
    $ofd.Title = "統合先の本番Excel台帳（写真管理一覧.xlsx）を選択"
    $ofd.Filter = "Excel ブック (*.xlsx)|*.xlsx"
    $ofd.CheckFileExists = $false
    try {
        if ($ofd.ShowDialog($form) -eq [System.Windows.Forms.DialogResult]::OK) {
            $txtS2TargetLedger.Text = $ofd.FileName
            $state.MergePlan = $null
            $btnExecuteMerge.Enabled = $false
        }
    }
    finally { $ofd.Dispose() }
})

$cmbS2ActionFilter.Add_SelectedIndexChanged({ Refresh-MergePreviewGrid })

$btnRunDryRun.Add_Click({
    $convPath = $txtS2ConvertedIn.Text.Trim()
    $prodPath = $txtS2TargetLedger.Text.Trim()

    if ([string]::IsNullOrWhiteSpace($convPath) -or -not (Test-Path -LiteralPath $convPath -PathType Leaf)) {
        [System.Windows.Forms.MessageBox]::Show("変換済み22列Excel（.xlsx）が存在しません。Step 1 で出力するか、参照ボタンから指定してください。", "入力確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }
    if ([string]::IsNullOrWhiteSpace($prodPath)) {
        [System.Windows.Forms.MessageBox]::Show("統合先の本番台帳（写真管理一覧.xlsx）のパスを指定してください。", "入力確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        return
    }

    $btnRunDryRun.Enabled = $false
    $form.Cursor = [System.Windows.Forms.Cursors]::WaitCursor
    try {
        Write-UiLog "Step 2 ドライラン開始：変換済みExcel と本番台帳を突合しています..."
        $incomingRows = Read-Ledger22Rows -XlsxPath $convPath
        $existingRows = if (Test-Path -LiteralPath $prodPath -PathType Leaf) {
            Read-Ledger22Rows -XlsxPath $prodPath
        } else {
            New-Object 'System.Collections.Generic.List[object]'
        }

        $plan = Compute-LedgerMergePlan -ExistingRows $existingRows -IncomingRows $incomingRows
        $state.MergePlan = $plan

        $lblS2Summary.Text = "既存 $($plan.ExistingCount)行 ＋ 変換 $($plan.IncomingCount)行  →  既存補完: $($plan.FillCount) / 新規追加: $($plan.NewCount) / 複数名追加: $($plan.MultiAddCount) / 変更なし: $($plan.NoChangeCount)  ⇒  統合後合計: $($plan.FinalRowCount)行"
        Refresh-MergePreviewGrid
        $btnExecuteMerge.Enabled = ($plan.IncomingCount -gt 0)
        Write-UiLog "ドライラン完了：$($lblS2Summary.Text)"
    }
    catch {
        [System.Windows.Forms.MessageBox]::Show("ドライラン計算に失敗しました:`n$($_.Exception.Message)", "ドライランエラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        Write-UiLog "ドライランエラー: $($_.Exception.Message)"
    }
    finally {
        $form.Cursor = [System.Windows.Forms.Cursors]::Default
        $btnRunDryRun.Enabled = $true
    }
})

$btnExecuteMerge.Add_Click({
    if ($null -eq $state.MergePlan) { return }
    $prodPath = $txtS2TargetLedger.Text.Trim()
    $p = $state.MergePlan

    $confirmMsg = @"
以下の内容で本番Excel台帳へ統合を実行します。よろしいですか？

統合先: $prodPath
・既存行数: $($p.ExistingCount) 行
・既存補完（空欄のみ補完）: $($p.FillCount) 件
・新規追加: $($p.NewCount) 件
・複数名追加: $($p.MultiAddCount) 件
・変更なし（既存優先維持）: $($p.NoChangeCount) 件
・統合後の合計行数: $($p.FinalRowCount) 行

※ 書き込み直前にタイムスタンプ付きバックアップ（*_backup_YYYYMMDD_HHMMSS.xlsx）を自動作成します。
※ 本番台帳をExcelで開いている場合は、先に閉じてから「はい」を押してください。
"@
    $ans = [System.Windows.Forms.MessageBox]::Show($confirmMsg, "本番台帳への統合確認", [System.Windows.Forms.MessageBoxButtons]::YesNo, [System.Windows.Forms.MessageBoxIcon]::Warning)
    if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) { return }

    $btnExecuteMerge.Enabled = $false
    $form.Cursor = [System.Windows.Forms.Cursors]::WaitCursor
    try {
        Write-UiLog "本番台帳のバックアップ作成・排他ロック書込を開始します: $prodPath"
        $res = Write-ProductionLedgerSafe -XlsxPath $prodPath -MergedRows $p.MergedRows
        $state.LastBackupPath = $res.BackupPath
        $btnOpenBackupDir.Enabled = (-not [string]::IsNullOrWhiteSpace($res.BackupPath))

        $viewerNote = if ($res.ViewerSynced) { "同期済み (_閲覧用.xlsx)" } else { "スキップ（閲覧中の可能性）" }
        Write-UiLog "本番統合完了！ 合計 $($res.TotalRows) 行 / バックアップ: $($res.BackupPath) / 閲覧用コピー: $viewerNote"

        [System.Windows.Forms.MessageBox]::Show(
            "本番台帳への統合が正常に完了しました！`n`n・統合先: $prodPath`n・統合後合計: $($res.TotalRows) 行`n・自動バックアップ: $(if ($res.BackupPath) { $res.BackupPath } else { '(新規作成のためなし)' })`n・閲覧用コピー: $viewerNote",
            "統合完了",
            [System.Windows.Forms.MessageBoxButtons]::OK,
            [System.Windows.Forms.MessageBoxIcon]::Information
        ) | Out-Null
    }
    catch {
        [System.Windows.Forms.MessageBox]::Show("本番台帳への書き込みに失敗しました:`n$($_.Exception.Message)`n`n（既存ファイルおよびバックアップは保全されています）", "書込エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        Write-UiLog "書込エラー: $($_.Exception.Message)"
        $btnExecuteMerge.Enabled = $true
    }
    finally {
        $form.Cursor = [System.Windows.Forms.Cursors]::Default
    }
})

$btnOpenBackupDir.Add_Click({
    if (-not [string]::IsNullOrWhiteSpace($state.LastBackupPath) -and (Test-Path -LiteralPath $state.LastBackupPath)) {
        Start-Process -FilePath "explorer.exe" -ArgumentList "/select,`"$($state.LastBackupPath)`""
    }
})

$btnOpenLedgerDir.Add_Click({
    $p = $txtS2TargetLedger.Text.Trim()
    if (-not [string]::IsNullOrWhiteSpace($p)) {
        if (Test-Path -LiteralPath $p) {
            Start-Process -FilePath "explorer.exe" -ArgumentList "/select,`"$p`""
        }
        else {
            $d = [System.IO.Path]::GetDirectoryName($p)
            if (-not [string]::IsNullOrWhiteSpace($d) -and (Test-Path -LiteralPath $d)) {
                Start-Process -FilePath "explorer.exe" -ArgumentList "`"$d`""
            }
        }
    }
})

# ==============================================================================
# アプリケーション起動
# ==============================================================================
Write-UiLog "旧リスト変換・統合ツールを起動しました。settings.ini = $initialIniPath ($($lblIniStatus.Text))"
[void]$form.ShowDialog()

$form.Dispose()
$fontNormal.Dispose()
$fontBold.Dispose()
$fontTitle.Dispose()
$fontSub.Dispose()
$fontMono.Dispose()
