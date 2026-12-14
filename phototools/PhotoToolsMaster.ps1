#requires -Version 5.1
# ==============================================================================
# PhotoToolsMaster.ps1 - PhotoTools Master 3段階管理・段階移動・ズレ自動同期・台帳同期 (UTF-8 BOM / CRLF)
# ==============================================================================
param(
    [string]$FocusDate = "",
    [string]$StageHint = ""
)

Set-StrictMode -Version Latest

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($scriptDir)) { $scriptDir = $PSScriptRoot }
if ([string]::IsNullOrWhiteSpace($scriptDir)) { $scriptDir = "D:\PhotoTools" }

$configHelperPath      = Join-Path $scriptDir "common\ConfigHelper.ps1"
$excelHelperPath       = Join-Path $scriptDir "common\ExcelHelper.ps1"
$photoInfoHelperPath   = Join-Path $scriptDir "common\PhotoInfoHelper.ps1"
$logHelperPath         = Join-Path $scriptDir "common\LogHelper.ps1"
$masterStageHelperPath = Join-Path $scriptDir "common\MasterStageHelper.ps1"
$sceneHelperPath       = Join-Path $scriptDir "common\SceneHelper.ps1"
$windowNavHelperPath   = Join-Path $scriptDir "common\WindowNavHelper.ps1"

if (Test-Path -LiteralPath $configHelperPath)      { . $configHelperPath }
if (Test-Path -LiteralPath $excelHelperPath)       { . $excelHelperPath }
if (Test-Path -LiteralPath $photoInfoHelperPath)   { . $photoInfoHelperPath }
if (Test-Path -LiteralPath $logHelperPath)         { . $logHelperPath }
if (Test-Path -LiteralPath $masterStageHelperPath) { . $masterStageHelperPath }
if (Test-Path -LiteralPath $sceneHelperPath)       { . $sceneHelperPath }
if (Test-Path -LiteralPath $windowNavHelperPath)   { . $windowNavHelperPath }

if (Get-Command Initialize-PhotoLogger -ErrorAction SilentlyContinue) {
    Initialize-PhotoLogger -RootDir $scriptDir | Out-Null
}

function Reload-MasterConfig {
    if (Get-Command Get-PhotoToolsConfig -ErrorAction SilentlyContinue) {
        $script:config = Get-PhotoToolsConfig -RootDir $scriptDir
    } else {
        $script:config = @{
            ImportRoot1          = "G:\写真\eos"
            ImportRoot2          = "H:\写真作業用\eos"
            RawSaveRoot          = "G:\写真raw"
            RawSaveRoot2         = "H:\写真作業用\作業用RAW"
            DevelopedRoot        = "G:\写真\現像後"
            RawArchiveRoot       = "L:\"
            DevelopedArchiveRoot = "J:\写真2\現像後"
            ImportArchiveRoot    = "J:\写真2\eos"
            ExcelPath            = "G:\写真\現像後\写真管理一覧.xlsx"
        }
    }
    if (Get-Command Ensure-SceneHistoryFile -ErrorAction SilentlyContinue) {
        $shPath = if ($script:config.ContainsKey("SceneHistoryPath")) { [string]$script:config["SceneHistoryPath"] } else { "" }
        Ensure-SceneHistoryFile -Config $script:config -HistoryPath $shPath
    }
}

function Show-SyncPreviewDialog {
    param(
        [Parameter(Mandatory = $true)][System.Windows.Forms.Form]$Owner,
        [Parameter(Mandatory = $true)][object[]]$Plans,
        [string]$Title = "フォルダ名ズレ自動同期の確認"
    )
    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = $Title
    $dlg.Size = New-Object System.Drawing.Size(820, 440)
    $dlg.MinimumSize = New-Object System.Drawing.Size(680, 340)
    $dlg.StartPosition = "CenterParent"
    $dlg.Font = New-Object System.Drawing.Font("Meiryo UI", 9)

    $lbl = New-Object System.Windows.Forms.Label
    $lbl.Text = "以下の3ルート間フォルダ名ズレを自動同期します（Excel台帳パスも自動追従します）。内容を確認して実行してください。"
    $lbl.Location = New-Object System.Drawing.Point(14, 12)
    $lbl.Size = New-Object System.Drawing.Size(775, 22)
    $lbl.Anchor = "Top, Left, Right"
    $dlg.Controls.Add($lbl)

    $lv = New-Object System.Windows.Forms.ListView
    $lv.Location = New-Object System.Drawing.Point(14, 40)
    $lv.Size = New-Object System.Drawing.Size(776, 305)
    $lv.Anchor = "Top, Bottom, Left, Right"
    $lv.View = [System.Windows.Forms.View]::Details
    $lv.FullRowSelect = $true
    $lv.GridLines = $true
    $lv.Columns.Add("撮影日付", 95) | Out-Null
    $lv.Columns.Add("対象ルート", 85) | Out-Null
    $lv.Columns.Add("変更前", 130) | Out-Null
    $lv.Columns.Add("変更後", 150) | Out-Null
    $lv.Columns.Add("判定理由 / 状態", 295) | Out-Null
    $dlg.Controls.Add($lv)

    foreach ($p in @($Plans)) {
        if ($null -eq $p) { continue }
        $it = New-Object System.Windows.Forms.ListViewItem([string]$p.DateKey)
        [void]$it.SubItems.Add([string]$p.RootLabel)
        [void]$it.SubItems.Add([string]$p.OldName)
        [void]$it.SubItems.Add([string]$p.NewName)
        $reasonDisp = if ($p.HasConflict) { "⚠ 同名衝突のためスキップ: $($p.Reason)" } else { [string]$p.Reason }
        [void]$it.SubItems.Add($reasonDisp)
        if ($p.HasConflict) {
            $it.ForeColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
        }
        [void]$lv.Items.Add($it)
    }

    $btnOk = New-Object System.Windows.Forms.Button
    $btnOk.Text = "自動同期を実行"
    $btnOk.Location = New-Object System.Drawing.Point(556, 356)
    $btnOk.Size = New-Object System.Drawing.Size(130, 32)
    $btnOk.Anchor = "Bottom, Right"
    $btnOk.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnOk.ForeColor = [System.Drawing.Color]::White
    $btnOk.FlatStyle = "Flat"
    $btnOk.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $btnOk.DialogResult = [System.Windows.Forms.DialogResult]::OK
    $dlg.Controls.Add($btnOk)

    $btnCancel = New-Object System.Windows.Forms.Button
    $btnCancel.Text = "キャンセル"
    $btnCancel.Location = New-Object System.Drawing.Point(696, 356)
    $btnCancel.Size = New-Object System.Drawing.Size(94, 32)
    $btnCancel.Anchor = "Bottom, Right"
    $btnCancel.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
    $dlg.Controls.Add($btnCancel)

    $dlg.AcceptButton = $btnOk
    $dlg.CancelButton = $btnCancel

    $res = $dlg.ShowDialog($Owner)
    $dlg.Dispose()
    return ($res -eq [System.Windows.Forms.DialogResult]::OK)
}

function Show-ArchivePeriodPreviewDialog {
    param(
        [Parameter(Mandatory = $true)][System.Windows.Forms.Form]$Owner,
        [Parameter(Mandatory = $true)][object[]]$Plans,
        [string]$Title = "既存アーカイブ 年度・期仕分け一括整理の確認"
    )
    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = $Title
    $dlg.Size = New-Object System.Drawing.Size(960, 480)
    $dlg.MinimumSize = New-Object System.Drawing.Size(760, 360)
    $dlg.StartPosition = "CenterParent"
    $dlg.Font = New-Object System.Drawing.Font("Meiryo UI", 9)

    $execCount = @($Plans | Where-Object { $null -ne $_ -and -not $_.HasConflict }).Count
    $confCount = @($Plans | Where-Object { $null -ne $_ -and $_.HasConflict }).Count

    $lbl = New-Object System.Windows.Forms.Label
    $lbl.Text = "以下の既存アーカイブフォルダを設定上の「YYYY年\N期\」構成へ一括整理します（移動対象: ${execCount}件 / 衝突スキップ: ${confCount}件 / Excel台帳パス自動追従）。"
    $lbl.Location = New-Object System.Drawing.Point(14, 12)
    $lbl.Size = New-Object System.Drawing.Size(915, 22)
    $lbl.Anchor = "Top, Left, Right"
    $dlg.Controls.Add($lbl)

    $lv = New-Object System.Windows.Forms.ListView
    $lv.Location = New-Object System.Drawing.Point(14, 40)
    $lv.Size = New-Object System.Drawing.Size(916, 345)
    $lv.Anchor = "Top, Bottom, Left, Right"
    $lv.View = [System.Windows.Forms.View]::Details
    $lv.FullRowSelect = $true
    $lv.GridLines = $true
    $lv.Columns.Add("撮影日付", 90) | Out-Null
    $lv.Columns.Add("ルート", 95) | Out-Null
    $lv.Columns.Add("現在の場所", 230) | Out-Null
    $lv.Columns.Add("整理後 (年\期)", 250) | Out-Null
    $lv.Columns.Add("理由 / 状態", 230) | Out-Null
    $dlg.Controls.Add($lv)

    foreach ($p in @($Plans)) {
        if ($null -eq $p) { continue }
        $it = New-Object System.Windows.Forms.ListViewItem([string]$p.DateKey)
        [void]$it.SubItems.Add([string]$p.RootLabel)
        [void]$it.SubItems.Add([string]$p.SourcePath)
        [void]$it.SubItems.Add([string]$p.DestPath)
        $stText = if ($p.HasConflict) { "⚠ 同名衝突のためスキップ" } else { [string]$p.Reason }
        [void]$it.SubItems.Add($stText)
        if ($p.HasConflict) {
            $it.ForeColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
        }
        [void]$lv.Items.Add($it)
    }

    $btnOk = New-Object System.Windows.Forms.Button
    $btnOk.Text = "年\期整理を実行 (${execCount}件)"
    $btnOk.Location = New-Object System.Drawing.Point(650, 396)
    $btnOk.Size = New-Object System.Drawing.Size(170, 32)
    $btnOk.Anchor = "Bottom, Right"
    $btnOk.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
    $btnOk.ForeColor = [System.Drawing.Color]::White
    $btnOk.FlatStyle = "Flat"
    $btnOk.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $btnOk.Enabled = ($execCount -gt 0)
    $btnOk.DialogResult = [System.Windows.Forms.DialogResult]::OK
    $dlg.Controls.Add($btnOk)

    $btnCancel = New-Object System.Windows.Forms.Button
    $btnCancel.Text = "キャンセル"
    $btnCancel.Location = New-Object System.Drawing.Point(830, 396)
    $btnCancel.Size = New-Object System.Drawing.Size(100, 32)
    $btnCancel.Anchor = "Bottom, Right"
    $btnCancel.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
    $dlg.Controls.Add($btnCancel)

    $dlg.AcceptButton = $btnOk
    $dlg.CancelButton = $btnCancel

    $res = $dlg.ShowDialog($Owner)
    $dlg.Dispose()
    return ($res -eq [System.Windows.Forms.DialogResult]::OK)
}

function Show-PhotoToolsMasterGui {
    param(
        [string]$InitialFocusDate = "",
        [string]$InitialStageHint = ""
    )
    Reload-MasterConfig

    $script:IsMasterBusy = $false
    $script:RunningMoveProc = $null
    $script:LastDiagnosticMismatches = @()
    $script:LastArchivePeriodPlans = @()
    $script:CurrentStageRecords = @()
    $script:CurrentStageLabel = ""
    $script:IsUpdatingYearCombo = $false
    $script:SuppressStageRadioEvent = $false

    $form = New-Object System.Windows.Forms.Form
    $form.Text = "PhotoTools Master - 3段階管理・段階移動・整合性チェック・台帳同期"
    $form.Size = New-Object System.Drawing.Size(1180, 860)
    $form.StartPosition = "CenterScreen"
    $form.MinimumSize = New-Object System.Drawing.Size(960, 680)
    $form.Font = New-Object System.Drawing.Font("Meiryo UI", 9)
    if (Get-Command Set-PhotoToolsWindowIcon -ErrorAction SilentlyContinue) {
        Set-PhotoToolsWindowIcon -Form $form -RootDir $scriptDir
    }

    # ヘッダー
    $pnlHeader = New-Object System.Windows.Forms.Panel
    $pnlHeader.Dock = "Top"
    $pnlHeader.Height = 64
    $pnlHeader.BackColor = [System.Drawing.Color]::FromArgb(20, 45, 60)
    $form.Controls.Add($pnlHeader)

    $lblTitle = New-Object System.Windows.Forms.Label
    $lblTitle.Text = "PhotoTools Master 総合管理コンソール"
    $lblTitle.Font = New-Object System.Drawing.Font("Meiryo UI", 12, [System.Drawing.FontStyle]::Bold)
    $lblTitle.ForeColor = [System.Drawing.Color]::White
    $lblTitle.Location = New-Object System.Drawing.Point(16, 10)
    $lblTitle.AutoSize = $true
    $pnlHeader.Controls.Add($lblTitle)

    $lblSubTitle = New-Object System.Windows.Forms.Label
    $lblSubTitle.Text = "作業用(H:) ⇄ 作業完了後(G:) ⇄ 長期アーカイブ(J:, L:) の3ルート一括管理・段階移動・フォルダ名ズレ自動同期"
    $lblSubTitle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.5)
    $lblSubTitle.ForeColor = [System.Drawing.Color]::FromArgb(180, 210, 225)
    $lblSubTitle.Location = New-Object System.Drawing.Point(17, 37)
    $lblSubTitle.AutoSize = $true
    $pnlHeader.Controls.Add($lblSubTitle)

    $btnOpenLedgerHeader = New-Object System.Windows.Forms.Button
    $btnOpenLedgerHeader.Text = "台帳ツリービューア"
    $btnOpenLedgerHeader.Location = New-Object System.Drawing.Point(772, 14)
    $btnOpenLedgerHeader.Size = New-Object System.Drawing.Size(166, 35)
    $btnOpenLedgerHeader.Anchor = "Top, Right"
    $btnOpenLedgerHeader.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
    $btnOpenLedgerHeader.ForeColor = [System.Drawing.Color]::White
    $btnOpenLedgerHeader.FlatStyle = "Flat"
    $btnOpenLedgerHeader.Font = New-Object System.Drawing.Font("Meiryo UI", 9.25, [System.Drawing.FontStyle]::Bold)
    $pnlHeader.Controls.Add($btnOpenLedgerHeader)

    $btnOpenSettings = New-Object System.Windows.Forms.Button
    $btnOpenSettings.Text = "設定編集 (settings.ini 等)"
    $btnOpenSettings.Location = New-Object System.Drawing.Point(948, 14)
    $btnOpenSettings.Size = New-Object System.Drawing.Size(200, 35)
    $btnOpenSettings.Anchor = "Top, Right"
    $btnOpenSettings.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnOpenSettings.ForeColor = [System.Drawing.Color]::White
    $btnOpenSettings.FlatStyle = "Flat"
    $btnOpenSettings.Font = New-Object System.Drawing.Font("Meiryo UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $pnlHeader.Controls.Add($btnOpenSettings)

    # 下部ステータスバー（最下部: 進捗テキスト + マーキープログレスバー）
    $pnlStatus = New-Object System.Windows.Forms.Panel
    $pnlStatus.Dock = "Bottom"
    $pnlStatus.Height = 28
    $pnlStatus.BackColor = [System.Drawing.Color]::FromArgb(236, 240, 245)
    $form.Controls.Add($pnlStatus)

    $lblStatusBar = New-Object System.Windows.Forms.Label
    $lblStatusBar.Text = "準備完了"
    $lblStatusBar.Location = New-Object System.Drawing.Point(12, 6)
    $lblStatusBar.Size = New-Object System.Drawing.Size(905, 18)
    $lblStatusBar.Anchor = "Top, Left, Right"
    $lblStatusBar.ForeColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $pnlStatus.Controls.Add($lblStatusBar)

    $prgBusy = New-Object System.Windows.Forms.ProgressBar
    $prgBusy.Location = New-Object System.Drawing.Point(926, 5)
    $prgBusy.Size = New-Object System.Drawing.Size(224, 18)
    $prgBusy.Anchor = "Top, Right"
    $prgBusy.Style = [System.Windows.Forms.ProgressBarStyle]::Blocks
    $prgBusy.MarqueeAnimationSpeed = 28
    $prgBusy.Value = 0
    $prgBusy.Visible = $false
    $pnlStatus.Controls.Add($prgBusy)

    # 下部常設 リアルタイム実行ログパネル
    $pnlLiveLog = New-Object System.Windows.Forms.Panel
    $pnlLiveLog.Dock = "Bottom"
    $pnlLiveLog.Height = 148
    $pnlLiveLog.BackColor = [System.Drawing.Color]::FromArgb(24, 28, 34)
    $form.Controls.Add($pnlLiveLog)

    $pnlLiveLogHeader = New-Object System.Windows.Forms.Panel
    $pnlLiveLogHeader.Dock = "Top"
    $pnlLiveLogHeader.Height = 26
    $pnlLiveLogHeader.BackColor = [System.Drawing.Color]::FromArgb(35, 45, 58)
    $pnlLiveLog.Controls.Add($pnlLiveLogHeader)

    $lblLiveLogTitle = New-Object System.Windows.Forms.Label
    $lblLiveLogTitle.Text = "実行ログ（リアルタイム） — 各処理の進捗・結果が非同期で逐次表示されます"
    $lblLiveLogTitle.Location = New-Object System.Drawing.Point(10, 5)
    $lblLiveLogTitle.AutoSize = $true
    $lblLiveLogTitle.ForeColor = [System.Drawing.Color]::FromArgb(210, 225, 240)
    $lblLiveLogTitle.Font = New-Object System.Drawing.Font("Meiryo UI", 8.25, [System.Drawing.FontStyle]::Bold)
    $pnlLiveLogHeader.Controls.Add($lblLiveLogTitle)

    $btnClearLiveLog = New-Object System.Windows.Forms.Button
    $btnClearLiveLog.Text = "ログクリア"
    $btnClearLiveLog.Location = New-Object System.Drawing.Point(1070, 3)
    $btnClearLiveLog.Size = New-Object System.Drawing.Size(82, 20)
    $btnClearLiveLog.Anchor = "Top, Right"
    $btnClearLiveLog.FlatStyle = "Flat"
    $btnClearLiveLog.BackColor = [System.Drawing.Color]::FromArgb(55, 68, 84)
    $btnClearLiveLog.ForeColor = [System.Drawing.Color]::White
    $btnClearLiveLog.Font = New-Object System.Drawing.Font("Meiryo UI", 7.75)
    $pnlLiveLogHeader.Controls.Add($btnClearLiveLog)

    $txtLiveLog = New-Object System.Windows.Forms.TextBox
    $txtLiveLog.Dock = "Fill"
    $txtLiveLog.Multiline = $true
    $txtLiveLog.ReadOnly = $true
    $txtLiveLog.ScrollBars = "Vertical"
    $txtLiveLog.WordWrap = $false
    $txtLiveLog.BorderStyle = [System.Windows.Forms.BorderStyle]::None
    $txtLiveLog.BackColor = [System.Drawing.Color]::FromArgb(18, 22, 28)
    $txtLiveLog.ForeColor = [System.Drawing.Color]::FromArgb(215, 232, 245)
    $txtLiveLog.Font = New-Object System.Drawing.Font("Consolas", 8.75)
    $pnlLiveLog.Controls.Add($txtLiveLog)
    $txtLiveLog.BringToFront()

    # タブコントロール
    $tabControl = New-Object System.Windows.Forms.TabControl
    $tabControl.Dock = "Fill"
    $tabControl.Padding = New-Object System.Drawing.Point(14, 6)
    $form.Controls.Add($tabControl)
    $tabControl.BringToFront()

    # ==========================================================================
    # Tab 1: フォルダ構造 & アーカイブ移動・日次ワークフロー呼出（全領域 Dock 構成）
    # ==========================================================================
    $tpFolders = New-Object System.Windows.Forms.TabPage
    $tpFolders.Text = "フォルダ構造 & アーカイブ移動・日次ワークフロー"
    $tpFolders.BackColor = [System.Drawing.Color]::FromArgb(245, 247, 250)
    $tpFolders.Padding = New-Object System.Windows.Forms.Padding(10, 8, 10, 8)
    $tabControl.Controls.Add($tpFolders)

    # 上部: ステージ切替 + 長期アーカイブ年絞り込み + 再スキャン
    $pnlTopStage = New-Object System.Windows.Forms.Panel
    $pnlTopStage.Dock = "Top"
    $pnlTopStage.Height = 82
    $pnlTopStage.Padding = New-Object System.Windows.Forms.Padding(0, 0, 0, 6)
    $tpFolders.Controls.Add($pnlTopStage)

    $grpViewSelect = New-Object System.Windows.Forms.GroupBox
    $grpViewSelect.Text = "表示対象ステージの切替（取込元・RAW・現像後 3ルート横断スキャン）"
    $grpViewSelect.Dock = "Fill"
    $pnlTopStage.Controls.Add($grpViewSelect)

    $rbtnWork = New-Object System.Windows.Forms.RadioButton
    $rbtnWork.Text = "作業用 (H: 取込2 / 作業RAW2)"
    $rbtnWork.Location = New-Object System.Drawing.Point(14, 21)
    $rbtnWork.AutoSize = $true
    $rbtnWork.Checked = $true
    $grpViewSelect.Controls.Add($rbtnWork)

    $rbtnCompleted = New-Object System.Windows.Forms.RadioButton
    $rbtnCompleted.Text = "作業完了後 (G: 取込1 / RAW / 現像後)"
    $rbtnCompleted.Location = New-Object System.Drawing.Point(242, 21)
    $rbtnCompleted.AutoSize = $true
    $grpViewSelect.Controls.Add($rbtnCompleted)

    $rbtnArchive = New-Object System.Windows.Forms.RadioButton
    $rbtnArchive.Text = "長期アーカイブ (J:, L: 年\期\日付)"
    $rbtnArchive.Location = New-Object System.Drawing.Point(502, 21)
    $rbtnArchive.AutoSize = $true
    $grpViewSelect.Controls.Add($rbtnArchive)

    $lblArchiveYear = New-Object System.Windows.Forms.Label
    $lblArchiveYear.Text = "表示年:"
    $lblArchiveYear.Location = New-Object System.Drawing.Point(752, 23)
    $lblArchiveYear.Size = New-Object System.Drawing.Size(50, 20)
    $lblArchiveYear.ForeColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $lblArchiveYear.Visible = $false
    $grpViewSelect.Controls.Add($lblArchiveYear)

    $cmbArchiveYear = New-Object System.Windows.Forms.ComboBox
    $cmbArchiveYear.Location = New-Object System.Drawing.Point(804, 19)
    $cmbArchiveYear.Size = New-Object System.Drawing.Size(118, 24)
    $cmbArchiveYear.DropDownStyle = [System.Windows.Forms.ComboBoxStyle]::DropDownList
    [void]$cmbArchiveYear.Items.Add("すべて")
    $cmbArchiveYear.SelectedIndex = 0
    $cmbArchiveYear.Visible = $false
    $cmbArchiveYear.Enabled = $false
    $grpViewSelect.Controls.Add($cmbArchiveYear)

    $btnRefreshView = New-Object System.Windows.Forms.Button
    $btnRefreshView.Text = "再スキャン"
    $btnRefreshView.Location = New-Object System.Drawing.Point(988, 16)
    $btnRefreshView.Size = New-Object System.Drawing.Size(118, 28)
    $btnRefreshView.Anchor = "Top, Right"
    $btnRefreshView.BackColor = [System.Drawing.Color]::FromArgb(0, 120, 215)
    $btnRefreshView.ForeColor = [System.Drawing.Color]::White
    $btnRefreshView.FlatStyle = "Flat"
    $grpViewSelect.Controls.Add($btnRefreshView)

    $lblStageRootsInfo = New-Object System.Windows.Forms.Label
    $lblStageRootsInfo.Text = ""
    $lblStageRootsInfo.Location = New-Object System.Drawing.Point(14, 48)
    $lblStageRootsInfo.Size = New-Object System.Drawing.Size(1090, 18)
    $lblStageRootsInfo.Anchor = "Top, Left, Right"
    $lblStageRootsInfo.ForeColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $lblStageRootsInfo.Font = New-Object System.Drawing.Font("Meiryo UI", 8.25)
    $grpViewSelect.Controls.Add($lblStageRootsInfo)

    # 最下部: アクションボタンバー（Dock=Bottom で解像度・DPI問わず常時表示）
    $pnlActionBar = New-Object System.Windows.Forms.Panel
    $pnlActionBar.Dock = "Bottom"
    $pnlActionBar.Height = 46
    $pnlActionBar.Padding = New-Object System.Windows.Forms.Padding(0, 6, 0, 0)
    $tpFolders.Controls.Add($pnlActionBar)

    $btnMoveBack = New-Object System.Windows.Forms.Button
    $btnMoveBack.Text = "← 前の段階へ戻す"
    $btnMoveBack.Location = New-Object System.Drawing.Point(0, 8)
    $btnMoveBack.Size = New-Object System.Drawing.Size(185, 36)
    $btnMoveBack.BackColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $btnMoveBack.ForeColor = [System.Drawing.Color]::White
    $btnMoveBack.FlatStyle = "Flat"
    $btnMoveBack.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlActionBar.Controls.Add($btnMoveBack)

    $btnMoveForward = New-Object System.Windows.Forms.Button
    $btnMoveForward.Text = "アーカイブ移動 (作業完了後 G: へ) →"
    $btnMoveForward.Location = New-Object System.Drawing.Point(195, 8)
    $btnMoveForward.Size = New-Object System.Drawing.Size(270, 36)
    $btnMoveForward.BackColor = [System.Drawing.Color]::FromArgb(2, 132, 199)
    $btnMoveForward.ForeColor = [System.Drawing.Color]::White
    $btnMoveForward.FlatStyle = "Flat"
    $btnMoveForward.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlActionBar.Controls.Add($btnMoveForward)

    $btnSyncDateNames = New-Object System.Windows.Forms.Button
    $btnSyncDateNames.Text = "フォルダ名ズレを自動同期"
    $btnSyncDateNames.Location = New-Object System.Drawing.Point(475, 8)
    $btnSyncDateNames.Size = New-Object System.Drawing.Size(215, 36)
    $btnSyncDateNames.BackColor = [System.Drawing.Color]::FromArgb(217, 119, 6)
    $btnSyncDateNames.ForeColor = [System.Drawing.Color]::White
    $btnSyncDateNames.FlatStyle = "Flat"
    $btnSyncDateNames.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $btnSyncDateNames.Enabled = $false
    $pnlActionBar.Controls.Add($btnSyncDateNames)

    $btnLaunchDaily = New-Object System.Windows.Forms.Button
    $btnLaunchDaily.Text = "日次ワークフローを開く"
    $btnLaunchDaily.Dock = "Right"
    $btnLaunchDaily.Width = 240
    $btnLaunchDaily.BackColor = [System.Drawing.Color]::FromArgb(16, 124, 65)
    $btnLaunchDaily.ForeColor = [System.Drawing.Color]::White
    $btnLaunchDaily.FlatStyle = "Flat"
    $btnLaunchDaily.Font = New-Object System.Drawing.Font("Meiryo UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $pnlActionBar.Controls.Add($btnLaunchDaily)

    # 下部2段目: 選択日付の3パス詳細確認パネル（Dock=Bottom）
    $pnlDetailWrap = New-Object System.Windows.Forms.Panel
    $pnlDetailWrap.Dock = "Bottom"
    $pnlDetailWrap.Height = 108
    $pnlDetailWrap.Padding = New-Object System.Windows.Forms.Padding(0, 6, 0, 0)
    $tpFolders.Controls.Add($pnlDetailWrap)

    $grpDetail = New-Object System.Windows.Forms.GroupBox
    $grpDetail.Text = "選択中日付の3ルート フルパス確認"
    $grpDetail.Dock = "Fill"
    $pnlDetailWrap.Controls.Add($grpDetail)

    $tblDetail = New-Object System.Windows.Forms.TableLayoutPanel
    $tblDetail.Dock = "Fill"
    $tblDetail.ColumnCount = 3
    $tblDetail.RowCount = 3
    $tblDetail.Padding = New-Object System.Windows.Forms.Padding(8, 2, 8, 4)
    [void]$tblDetail.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 64)))
    [void]$tblDetail.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Percent, 100)))
    [void]$tblDetail.ColumnStyles.Add((New-Object System.Windows.Forms.ColumnStyle([System.Windows.Forms.SizeType]::Absolute, 78)))
    [void]$tblDetail.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 33.33)))
    [void]$tblDetail.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 33.33)))
    [void]$tblDetail.RowStyles.Add((New-Object System.Windows.Forms.RowStyle([System.Windows.Forms.SizeType]::Percent, 33.34)))
    $grpDetail.Controls.Add($tblDetail)

    $lblDetImp = New-Object System.Windows.Forms.Label
    $lblDetImp.Text = "取込元 :"
    $lblDetImp.Dock = "Fill"
    $lblDetImp.TextAlign = "MiddleLeft"
    $tblDetail.Controls.Add($lblDetImp, 0, 0)

    $txtDetImp = New-Object System.Windows.Forms.TextBox
    $txtDetImp.Dock = "Fill"
    $txtDetImp.ReadOnly = $true
    $txtDetImp.BackColor = [System.Drawing.Color]::White
    $tblDetail.Controls.Add($txtDetImp, 1, 0)

    $btnOpenImp = New-Object System.Windows.Forms.Button
    $btnOpenImp.Text = "開く"
    $btnOpenImp.Dock = "Fill"
    $btnOpenImp.Enabled = $false
    $tblDetail.Controls.Add($btnOpenImp, 2, 0)

    $lblDetRaw = New-Object System.Windows.Forms.Label
    $lblDetRaw.Text = "RAW :"
    $lblDetRaw.Dock = "Fill"
    $lblDetRaw.TextAlign = "MiddleLeft"
    $tblDetail.Controls.Add($lblDetRaw, 0, 1)

    $txtDetRaw = New-Object System.Windows.Forms.TextBox
    $txtDetRaw.Dock = "Fill"
    $txtDetRaw.ReadOnly = $true
    $txtDetRaw.BackColor = [System.Drawing.Color]::White
    $tblDetail.Controls.Add($txtDetRaw, 1, 1)

    $btnOpenRaw = New-Object System.Windows.Forms.Button
    $btnOpenRaw.Text = "開く"
    $btnOpenRaw.Dock = "Fill"
    $btnOpenRaw.Enabled = $false
    $tblDetail.Controls.Add($btnOpenRaw, 2, 1)

    $lblDetDev = New-Object System.Windows.Forms.Label
    $lblDetDev.Text = "現像後 :"
    $lblDetDev.Dock = "Fill"
    $lblDetDev.TextAlign = "MiddleLeft"
    $tblDetail.Controls.Add($lblDetDev, 0, 2)

    $txtDetDev = New-Object System.Windows.Forms.TextBox
    $txtDetDev.Dock = "Fill"
    $txtDetDev.ReadOnly = $true
    $txtDetDev.BackColor = [System.Drawing.Color]::White
    $tblDetail.Controls.Add($txtDetDev, 1, 2)

    $btnOpenDev = New-Object System.Windows.Forms.Button
    $btnOpenDev.Text = "開く"
    $btnOpenDev.Dock = "Fill"
    $btnOpenDev.Enabled = $false
    $tblDetail.Controls.Add($btnOpenDev, 2, 2)

    # 中央: 日付フォルダ一覧（Dock=Fill、最前面に配置して残領域を正確に占有）
    $pnlListArea = New-Object System.Windows.Forms.Panel
    $pnlListArea.Dock = "Fill"
    $tpFolders.Controls.Add($pnlListArea)
    $pnlListArea.BringToFront()

    $lblDateListInfo = New-Object System.Windows.Forms.Label
    $lblDateListInfo.Text = "日付フォルダ一覧（Ctrl/Shiftで複数選択して一括アーカイブ移動可／1件選択で日次ワークフロー起動可）"
    $lblDateListInfo.Dock = "Top"
    $lblDateListInfo.Height = 22
    $lblDateListInfo.TextAlign = "MiddleLeft"
    $pnlListArea.Controls.Add($lblDateListInfo)

    $listViewDates = New-Object System.Windows.Forms.ListView
    $listViewDates.Dock = "Fill"
    $listViewDates.View = [System.Windows.Forms.View]::Details
    $listViewDates.FullRowSelect = $true
    $listViewDates.MultiSelect = $true
    $listViewDates.GridLines = $true
    $listViewDates.HideSelection = $false
    $listViewDates.ShowItemToolTips = $true
    $listViewDates.Columns.Add("撮影日付", 94) | Out-Null
    $listViewDates.Columns.Add("イベント・場所名", 195) | Out-Null
    $listViewDates.Columns.Add("ステージ / 期", 110) | Out-Null
    $listViewDates.Columns.Add("取込元パス", 175) | Out-Null
    $listViewDates.Columns.Add("RAWパス", 175) | Out-Null
    $listViewDates.Columns.Add("現像後パス", 175) | Out-Null
    $listViewDates.Columns.Add("写真情報.txt", 104) | Out-Null
    $listViewDates.Columns.Add("整合状態", 120) | Out-Null
    $pnlListArea.Controls.Add($listViewDates)
    $listViewDates.BringToFront()

    # ==========================================================================
    # Tab 2: 不整合チェック・診断 & ズレ一括自動同期（Dock 構成）
    # ==========================================================================
    $tpCheck = New-Object System.Windows.Forms.TabPage
    $tpCheck.Text = "不整合チェック・診断 & ズレ一括同期"
    $tpCheck.BackColor = [System.Drawing.Color]::FromArgb(245, 247, 250)
    $tpCheck.Padding = New-Object System.Windows.Forms.Padding(12, 10, 12, 10)
    $tabControl.Controls.Add($tpCheck)

    $pnlCheckTop = New-Object System.Windows.Forms.Panel
    $pnlCheckTop.Dock = "Top"
    $pnlCheckTop.Height = 76
    $tpCheck.Controls.Add($pnlCheckTop)

    $lblCheckDesc = New-Object System.Windows.Forms.Label
    $lblCheckDesc.Text = "全3段階を横断スキャンし、①ステージ跨ぎ重複・②3ルート間子フォルダ名ズレ（現像後最優先）・③既存アーカイブの年度・期仕分けズレを診断し一括整理します。"
    $lblCheckDesc.Location = New-Object System.Drawing.Point(0, 2)
    $lblCheckDesc.Size = New-Object System.Drawing.Size(1100, 22)
    $lblCheckDesc.Anchor = "Top, Left, Right"
    $pnlCheckTop.Controls.Add($lblCheckDesc)

    $btnRunCheck = New-Object System.Windows.Forms.Button
    $btnRunCheck.Text = "不整合・名ズレ・アーカイブ年\期診断を実行"
    $btnRunCheck.Location = New-Object System.Drawing.Point(0, 30)
    $btnRunCheck.Size = New-Object System.Drawing.Size(285, 34)
    $btnRunCheck.BackColor = [System.Drawing.Color]::FromArgb(200, 80, 0)
    $btnRunCheck.ForeColor = [System.Drawing.Color]::White
    $btnRunCheck.FlatStyle = "Flat"
    $btnRunCheck.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlCheckTop.Controls.Add($btnRunCheck)

    $btnSyncAllMismatches = New-Object System.Windows.Forms.Button
    $btnSyncAllMismatches.Text = "検出したフォルダ名ズレを一括自動同期"
    $btnSyncAllMismatches.Location = New-Object System.Drawing.Point(296, 30)
    $btnSyncAllMismatches.Size = New-Object System.Drawing.Size(260, 34)
    $btnSyncAllMismatches.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnSyncAllMismatches.ForeColor = [System.Drawing.Color]::White
    $btnSyncAllMismatches.FlatStyle = "Flat"
    $btnSyncAllMismatches.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $btnSyncAllMismatches.Enabled = $false
    $pnlCheckTop.Controls.Add($btnSyncAllMismatches)

    $btnFixArchivePeriods = New-Object System.Windows.Forms.Button
    $btnFixArchivePeriods.Text = "アーカイブ年\期仕分けを一括整理"
    $btnFixArchivePeriods.Location = New-Object System.Drawing.Point(568, 30)
    $btnFixArchivePeriods.Size = New-Object System.Drawing.Size(250, 34)
    $btnFixArchivePeriods.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
    $btnFixArchivePeriods.ForeColor = [System.Drawing.Color]::White
    $btnFixArchivePeriods.FlatStyle = "Flat"
    $btnFixArchivePeriods.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $btnFixArchivePeriods.Enabled = $false
    $pnlCheckTop.Controls.Add($btnFixArchivePeriods)

    $txtCheckLog = New-Object System.Windows.Forms.TextBox
    $txtCheckLog.Dock = "Fill"
    $txtCheckLog.Multiline = $true
    $txtCheckLog.ScrollBars = "Vertical"
    $txtCheckLog.ReadOnly = $true
    $txtCheckLog.Font = New-Object System.Drawing.Font("Consolas", 9.5)
    $txtCheckLog.BackColor = [System.Drawing.Color]::FromArgb(30, 30, 30)
    $txtCheckLog.ForeColor = [System.Drawing.Color]::FromArgb(220, 220, 220)
    $tpCheck.Controls.Add($txtCheckLog)
    $txtCheckLog.BringToFront()

    # ==========================================================================
    # Tab 3: 台帳自動補完・セルフヒーリング（Dock 構成）
    # ==========================================================================
    $tpLedger = New-Object System.Windows.Forms.TabPage
    $tpLedger.Text = "台帳自動補完・セルフヒーリング"
    $tpLedger.BackColor = [System.Drawing.Color]::FromArgb(245, 247, 250)
    $tpLedger.Padding = New-Object System.Windows.Forms.Padding(12, 10, 12, 10)
    $tabControl.Controls.Add($tpLedger)

    $pnlLedgerTop = New-Object System.Windows.Forms.Panel
    $pnlLedgerTop.Dock = "Top"
    $pnlLedgerTop.Height = 76
    $tpLedger.Controls.Add($pnlLedgerTop)

    $lblLedgerDesc = New-Object System.Windows.Forms.Label
    $lblLedgerDesc.Text = "現像後・取込元・RAWの全8ルート（作業用/完了後/長期アーカイブ）を横断スキャンし、未登録フォルダの補完・空欄補完・リンク切れ自動修復を一括実行します。"
    $lblLedgerDesc.Location = New-Object System.Drawing.Point(0, 2)
    $lblLedgerDesc.Size = New-Object System.Drawing.Size(1100, 22)
    $lblLedgerDesc.Anchor = "Top, Left, Right"
    $pnlLedgerTop.Controls.Add($lblLedgerDesc)

    $btnSyncLedger = New-Object System.Windows.Forms.Button
    $btnSyncLedger.Text = "全ルート台帳補完・リンク修復を実行"
    $btnSyncLedger.Location = New-Object System.Drawing.Point(0, 30)
    $btnSyncLedger.Size = New-Object System.Drawing.Size(260, 34)
    $btnSyncLedger.BackColor = [System.Drawing.Color]::FromArgb(0, 120, 215)
    $btnSyncLedger.ForeColor = [System.Drawing.Color]::White
    $btnSyncLedger.FlatStyle = "Flat"
    $btnSyncLedger.Font = New-Object System.Drawing.Font("Meiryo UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $pnlLedgerTop.Controls.Add($btnSyncLedger)

    $btnOpenLedgerViewer = New-Object System.Windows.Forms.Button
    $btnOpenLedgerViewer.Text = "台帳ツリービューアを開く（全22項目）"
    $btnOpenLedgerViewer.Location = New-Object System.Drawing.Point(272, 30)
    $btnOpenLedgerViewer.Size = New-Object System.Drawing.Size(242, 34)
    $btnOpenLedgerViewer.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
    $btnOpenLedgerViewer.ForeColor = [System.Drawing.Color]::White
    $btnOpenLedgerViewer.FlatStyle = "Flat"
    $btnOpenLedgerViewer.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlLedgerTop.Controls.Add($btnOpenLedgerViewer)

    $btnOpenViewerExcel = New-Object System.Windows.Forms.Button
    $btnOpenViewerExcel.Text = "閲覧用Excelを開く（安全閲覧）"
    $btnOpenViewerExcel.Location = New-Object System.Drawing.Point(526, 30)
    $btnOpenViewerExcel.Size = New-Object System.Drawing.Size(220, 34)
    $btnOpenViewerExcel.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnOpenViewerExcel.ForeColor = [System.Drawing.Color]::White
    $btnOpenViewerExcel.FlatStyle = "Flat"
    $btnOpenViewerExcel.Font = New-Object System.Drawing.Font("Meiryo UI", 9, [System.Drawing.FontStyle]::Bold)
    $pnlLedgerTop.Controls.Add($btnOpenViewerExcel)

    $txtLedgerLog = New-Object System.Windows.Forms.TextBox
    $txtLedgerLog.Dock = "Fill"
    $txtLedgerLog.Multiline = $true
    $txtLedgerLog.ScrollBars = "Vertical"
    $txtLedgerLog.ReadOnly = $true
    $txtLedgerLog.Font = New-Object System.Drawing.Font("Consolas", 9.5)
    $txtLedgerLog.BackColor = [System.Drawing.Color]::FromArgb(30, 30, 30)
    $txtLedgerLog.ForeColor = [System.Drawing.Color]::FromArgb(220, 220, 220)
    $tpLedger.Controls.Add($txtLedgerLog)
    $txtLedgerLog.BringToFront()

    # ==========================================================================
    # UI 状態・リアルタイムログ・非同期実行ヘルパークロージャ
    # ==========================================================================
    $appendMasterLog = {
        param(
            [string]$Message,
            [System.Windows.Forms.TextBox]$MirrorBox = $null,
            [switch]$UpdateStatus
        )
        if ($form.IsDisposed -or $form.Disposing) { return }
        if ([string]::IsNullOrWhiteSpace($Message)) { return }
        $ts = (Get-Date).ToString("HH:mm:ss")
        $rawLines = $Message -split "`r?`n"
        foreach ($rl in $rawLines) {
            if ([string]::IsNullOrWhiteSpace($rl)) { continue }
            $formatted = "[$ts] $rl"
            if ($txtLiveLog.TextLength -gt 80000) {
                $txtLiveLog.Text = $txtLiveLog.Text.Substring($txtLiveLog.TextLength - 40000)
            }
            $txtLiveLog.AppendText($formatted + "`r`n")
            $txtLiveLog.SelectionStart = $txtLiveLog.TextLength
            $txtLiveLog.ScrollToCaret()
            if ($null -ne $MirrorBox -and -not $MirrorBox.IsDisposed) {
                $MirrorBox.AppendText($formatted + "`r`n")
                $MirrorBox.SelectionStart = $MirrorBox.TextLength
                $MirrorBox.ScrollToCaret()
            }
            if ($UpdateStatus) {
                $lblStatusBar.Text = $rl.Trim()
            }
        }
    }

    $getCurrentStage = {
        if ($rbtnWork.Checked) { return "Work" }
        if ($rbtnCompleted.Checked) { return "Completed" }
        return "Archive"
    }

    $getSelectedRecords = {
        $list = New-Object System.Collections.ArrayList
        foreach ($selItem in $listViewDates.SelectedItems) {
            if ($null -ne $selItem -and $null -ne $selItem.Tag) {
                [void]$list.Add($selItem.Tag)
            }
        }
        return @($list.ToArray())
    }

    $getSelectedRecord = {
        if ($listViewDates.SelectedItems.Count -ne 1) { return $null }
        return $listViewDates.SelectedItems[0].Tag
    }

    $updateSelectionDetailAndButtons = {
        if ($form.IsDisposed -or $form.Disposing) { return }
        $stage = & $getCurrentStage
        $selRecs = @(& $getSelectedRecords)
        $selCount = $selRecs.Count
        $hasSel = ($selCount -gt 0)
        $isSingle = ($selCount -eq 1)
        $rec = if ($isSingle) { $selRecs[0] } else { $null }
        $cntSuffix = if ($selCount -gt 1) { " (${selCount}件)" } else { "" }

        $isArchStage = ($stage -eq "Archive")
        $lblArchiveYear.Visible = $isArchStage
        $cmbArchiveYear.Visible = $isArchStage
        $cmbArchiveYear.Enabled = ($isArchStage -and -not $script:IsMasterBusy)

        if ($stage -eq "Work") {
            $btnMoveBack.Text = "← 前の段階なし"
            $btnMoveBack.Enabled = $false
            $btnMoveForward.Text = "アーカイブ移動 (作業完了後 G: へ)${cntSuffix} →"
            $btnMoveForward.Enabled = ($hasSel -and -not $script:IsMasterBusy)
        } elseif ($stage -eq "Completed") {
            $btnMoveBack.Text = "← 作業用 (H:) へ戻す${cntSuffix}"
            $btnMoveBack.Enabled = ($hasSel -and -not $script:IsMasterBusy)
            $btnMoveForward.Text = "アーカイブ移動 (長期アーカイブへ)${cntSuffix} →"
            $btnMoveForward.Enabled = ($hasSel -and -not $script:IsMasterBusy)
        } else {
            $btnMoveBack.Text = "← 作業完了後 (G:) へ戻す${cntSuffix}"
            $btnMoveBack.Enabled = ($hasSel -and -not $script:IsMasterBusy)
            $btnMoveForward.Text = "アーカイブ移動 (長期アーカイブ済)"
            $btnMoveForward.Enabled = $false
        }

        if ($isSingle -and $null -ne $rec) {
            $txtDetImp.Text = if ([string]::IsNullOrWhiteSpace([string]$rec.ImportPath)) { "（なし）" } else { [string]$rec.ImportPath }
            $txtDetRaw.Text = if ([string]::IsNullOrWhiteSpace([string]$rec.RawPath)) { "（なし）" } else { [string]$rec.RawPath }
            $devDisp = if ([string]::IsNullOrWhiteSpace([string]$rec.DevPath)) {
                "（なし）"
            } elseif ([bool]$rec.DevIsSharedFromG) {
                "$($rec.DevPath)  [G:共有・移動時はそのまま維持]"
            } else {
                [string]$rec.DevPath
            }
            $txtDetDev.Text = $devDisp
            $btnOpenImp.Enabled = (-not [string]::IsNullOrWhiteSpace([string]$rec.ImportPath)) -and (Test-Path -LiteralPath ([string]$rec.ImportPath))
            $btnOpenRaw.Enabled = (-not [string]::IsNullOrWhiteSpace([string]$rec.RawPath)) -and (Test-Path -LiteralPath ([string]$rec.RawPath))
            $btnOpenDev.Enabled = (-not [string]::IsNullOrWhiteSpace([string]$rec.DevPath)) -and (Test-Path -LiteralPath ([string]$rec.DevPath))
            $btnSyncDateNames.Enabled = (-not $script:IsMasterBusy) -and ([int]$rec.MismatchCount -gt 0)
            $btnSyncDateNames.Text = if ([int]$rec.MismatchCount -gt 0) { "フォルダ名ズレを自動同期 ($($rec.MismatchCount)件)" } else { "フォルダ名ズレを自動同期" }
        } elseif ($selCount -gt 1) {
            $txtDetImp.Text = "${selCount} 件の日付フォルダを選択中 — 「アーカイブ移動」で一括移動できます"
            $txtDetRaw.Text = "（※「日次ワークフローを開く」および個別フォルダ「開く」は1件のみ選択時に有効です）"
            $txtDetDev.Text = ""
            $btnOpenImp.Enabled = $false
            $btnOpenRaw.Enabled = $false
            $btnOpenDev.Enabled = $false
            $btnSyncDateNames.Enabled = $false
            $btnSyncDateNames.Text = "フォルダ名ズレを自動同期"
        } else {
            $txtDetImp.Text = ""
            $txtDetRaw.Text = ""
            $txtDetDev.Text = ""
            $btnOpenImp.Enabled = $false
            $btnOpenRaw.Enabled = $false
            $btnOpenDev.Enabled = $false
            $btnSyncDateNames.Enabled = $false
            $btnSyncDateNames.Text = "フォルダ名ズレを自動同期"
        }
        # 日次ワークフローボタンは単一選択時のみ有効（未選択・複数選択時は無効）
        $btnLaunchDaily.Enabled = ($isSingle -and -not $script:IsMasterBusy)
    }

    $setBusyState = {
        param([bool]$Busy, [string]$StatusMsg = "")
        if ($form.IsDisposed -or $form.Disposing) { return }
        $script:IsMasterBusy = $Busy
        $rbtnWork.Enabled = -not $Busy
        $rbtnCompleted.Enabled = -not $Busy
        $rbtnArchive.Enabled = -not $Busy
        $btnRefreshView.Enabled = -not $Busy
        $btnOpenSettings.Enabled = -not $Busy
        $btnRunCheck.Enabled = -not $Busy
        $btnSyncLedger.Enabled = -not $Busy
        $btnSyncAllMismatches.Enabled = (-not $Busy) -and (@($script:LastDiagnosticMismatches).Count -gt 0)
        $btnFixArchivePeriods.Enabled = (-not $Busy) -and (@($script:LastArchivePeriodPlans | Where-Object { $null -ne $_ -and -not $_.HasConflict }).Count -gt 0)
        if ($Busy) {
            $prgBusy.Style = [System.Windows.Forms.ProgressBarStyle]::Marquee
            $prgBusy.Visible = $true
        } else {
            $prgBusy.Style = [System.Windows.Forms.ProgressBarStyle]::Blocks
            $prgBusy.Value = 0
            $prgBusy.Visible = $false
        }
        if (-not [string]::IsNullOrWhiteSpace($StatusMsg)) {
            $lblStatusBar.Text = $StatusMsg
        }
        $form.Cursor = if ($Busy) { [System.Windows.Forms.Cursors]::AppStarting } else { [System.Windows.Forms.Cursors]::Default }
        & $updateSelectionDetailAndButtons
        [System.Windows.Forms.Application]::DoEvents()
    }

    # 全重量処理共通の非同期バックグラウンド実行ランナー（UIスレッド完全非ブロッキング + UTF-8逐次ログ表示）
    $invokeMasterBgTask = {
        param(
            [string]$TaskLabel,
            [object]$InputData = $null,
            [string]$BodyCode,
            [System.Windows.Forms.TextBox]$MirrorBox = $null
        )
        if ($script:IsMasterBusy) {
            return [PSCustomObject]@{ Ok = $false; Cancelled = $true; Error = "別の処理を実行中です。" ; Result = $null }
        }

        $guid = [Guid]::NewGuid().ToString("N")
        $tmpDir = [System.IO.Path]::GetTempPath()
        $tempInFile   = Join-Path $tmpDir ("master_bg_in_" + $guid + ".json")
        $tempOutFile  = Join-Path $tmpDir ("master_bg_out_" + $guid + ".json")
        $tempProgFile = Join-Path $tmpDir ("master_bg_prog_" + $guid + ".log")
        $utf8Bom   = New-Object System.Text.UTF8Encoding($true)
        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)

        [System.IO.File]::WriteAllText($tempInFile, (@{ Data = $InputData } | ConvertTo-Json -Depth 8), $utf8Bom)
        [System.IO.File]::WriteAllText($tempProgFile, "", $utf8NoBom)

        $qRoot = $scriptDir.Replace("'", "''")
        $qIn   = $tempInFile.Replace("'", "''")
        $qOut  = $tempOutFile.Replace("'", "''")
        $qProg = $tempProgFile.Replace("'", "''")

        $runnerTemplate = @'
$ErrorActionPreference = 'Stop'
$utf8Bom   = New-Object System.Text.UTF8Encoding($true)
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$progPath  = '__PROG__'
$emitProg = {
    param([string]$Msg)
    if (-not [string]::IsNullOrWhiteSpace($Msg)) {
        try { [System.IO.File]::AppendAllText($progPath, ($Msg + "`r`n"), $utf8NoBom) } catch {}
    }
}
try {
    . '__ROOT__\common\LogHelper.ps1'
    . '__ROOT__\common\ConfigHelper.ps1'
    . '__ROOT__\common\ExcelHelper.ps1'
    . '__ROOT__\common\PhotoInfoHelper.ps1'
    . '__ROOT__\common\MasterStageHelper.ps1'
    if (Get-Command Initialize-PhotoLogger -ErrorAction SilentlyContinue) {
        Initialize-PhotoLogger -RootDir '__ROOT__' | Out-Null
    }
    $cfg = Get-PhotoToolsConfig -RootDir '__ROOT__'
    $inJson = ([System.IO.File]::ReadAllText('__IN__', [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
    $inEnvelope = $inJson | ConvertFrom-Json
    $inData = $inEnvelope.Data
    $taskResult = $null
__BODY__
    $payload = @{ Ok = $true; Result = $taskResult } | ConvertTo-Json -Depth 8
    [System.IO.File]::WriteAllText('__OUT__', $payload, $utf8Bom)
} catch {
    $errLoc = if ($null -ne $_.InvocationInfo -and -not [string]::IsNullOrWhiteSpace($_.InvocationInfo.ScriptName)) {
        " ($(([System.IO.Path]::GetFileName($_.InvocationInfo.ScriptName))):L$($_.InvocationInfo.ScriptLineNumber))"
    } else { "" }
    $errDetail = "$($_.Exception.Message)$errLoc"
    & $emitProg "[エラー] $errDetail"
    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message "Master非同期処理エラー: $errDetail | $($_.ScriptStackTrace)" -ModuleName "PhotoToolsMaster" -Level "ERROR" | Out-Null
    }
    $payload = @{ Ok = $false; Error = $errDetail; Trace = $_.ScriptStackTrace } | ConvertTo-Json -Depth 4
    [System.IO.File]::WriteAllText('__OUT__', $payload, $utf8Bom)
}
'@
        $runnerCode = $runnerTemplate.Replace('__ROOT__', $qRoot).Replace('__IN__', $qIn).Replace('__OUT__', $qOut).Replace('__PROG__', $qProg).Replace('__BODY__', $BodyCode)
        $encodedCmd = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($runnerCode))

        $tailState = @{ Offset = [long]0; Remainder = "" }
        $drainProgress = {
            param([switch]$FlushRemainder)
            if ($form.IsDisposed -or $form.Disposing) { return }
            if (Test-Path -LiteralPath $tempProgFile) {
                try {
                    $fs = New-Object System.IO.FileStream($tempProgFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                    try {
                        if ($fs.Length -gt $tailState.Offset) {
                            $toRead = [int]($fs.Length - $tailState.Offset)
                            $buf = New-Object byte[] $toRead
                            [void]$fs.Seek($tailState.Offset, [System.IO.SeekOrigin]::Begin)
                            $readBytes = $fs.Read($buf, 0, $toRead)
                            if ($readBytes -gt 0) {
                                $tailState.Offset += $readBytes
                                $chunk = [System.Text.Encoding]::UTF8.GetString($buf, 0, $readBytes)
                                $combined = $tailState.Remainder + $chunk
                                $lines = $combined -split "`r?`n"
                                if ($combined.EndsWith("`n")) {
                                    $tailState.Remainder = ""
                                    $emitLines = $lines
                                } else {
                                    $tailState.Remainder = $lines[$lines.Count - 1]
                                    $emitLines = if ($lines.Count -gt 1) { $lines[0..($lines.Count - 2)] } else { @() }
                                }
                                foreach ($ln in $emitLines) {
                                    if (-not [string]::IsNullOrWhiteSpace($ln)) {
                                        & $appendMasterLog $ln $MirrorBox -UpdateStatus
                                    }
                                }
                            }
                        }
                    } finally {
                        $fs.Dispose()
                    }
                } catch {}
            }
            if ($FlushRemainder -and -not [string]::IsNullOrWhiteSpace($tailState.Remainder)) {
                & $appendMasterLog $tailState.Remainder $MirrorBox -UpdateStatus
                $tailState.Remainder = ""
            }
        }

        & $appendMasterLog "=== $TaskLabel ===" $MirrorBox -UpdateStatus
        & $setBusyState $true $TaskLabel
        try {
            $psi = New-Object System.Diagnostics.ProcessStartInfo
            $psi.FileName = "powershell.exe"
            $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand $encodedCmd"
            $psi.UseShellExecute = $false
            $psi.CreateNoWindow = $true
            $proc = [System.Diagnostics.Process]::Start($psi)
            $script:RunningMoveProc = $proc

            while ($null -ne $proc -and -not $proc.HasExited) {
                & $drainProgress
                [System.Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 80
            }
            & $drainProgress -FlushRemainder
            $script:RunningMoveProc = $null

            if ($form.IsDisposed -or $form.Disposing) {
                return [PSCustomObject]@{ Ok = $false; Cancelled = $true; Error = "ウィンドウが閉じられました。"; Result = $null }
            }
            if (-not (Test-Path -LiteralPath $tempOutFile)) {
                return [PSCustomObject]@{ Ok = $false; Cancelled = $false; Error = "バックグラウンド処理が中断されたため結果を読み取れませんでした。"; Result = $null }
            }
            $outJson = ([System.IO.File]::ReadAllText($tempOutFile, [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
            $payloadObj = $outJson | ConvertFrom-Json
            if ($null -ne $payloadObj.PSObject.Properties["Ok"] -and -not [bool]$payloadObj.Ok) {
                $errMsg = if ($null -ne $payloadObj.PSObject.Properties["Error"]) { [string]$payloadObj.Error } else { "バックグラウンド処理でエラーが発生しました。" }
                return [PSCustomObject]@{ Ok = $false; Cancelled = $false; Error = $errMsg; Result = $null }
            }
            return [PSCustomObject]@{ Ok = $true; Cancelled = $false; Error = ""; Result = $payloadObj.Result }
        } catch {
            & $appendMasterLog "[エラー] $($_.Exception.Message)" $MirrorBox -UpdateStatus
            return [PSCustomObject]@{ Ok = $false; Cancelled = $false; Error = $_.Exception.Message; Result = $null }
        } finally {
            $script:RunningMoveProc = $null
            if (Test-Path -LiteralPath $tempInFile)   { Remove-Item -LiteralPath $tempInFile -Force -ErrorAction SilentlyContinue }
            if (Test-Path -LiteralPath $tempOutFile)  { Remove-Item -LiteralPath $tempOutFile -Force -ErrorAction SilentlyContinue }
            if (Test-Path -LiteralPath $tempProgFile) { Remove-Item -LiteralPath $tempProgFile -Force -ErrorAction SilentlyContinue }
            if (-not $form.IsDisposed -and -not $form.Disposing) {
                & $setBusyState $false $lblStatusBar.Text
            }
        }
    }

    $renderDateListView = {
        if ($form.IsDisposed -or $form.Disposing) { return }
        $stage = & $getCurrentStage
        $allRecs = @($script:CurrentStageRecords | Where-Object { $null -ne $_ })
        $yearFilter = "すべて"
        if ($stage -eq "Archive" -and $cmbArchiveYear.SelectedItem -is [string] -and -not [string]::IsNullOrWhiteSpace([string]$cmbArchiveYear.SelectedItem)) {
            $yearFilter = [string]$cmbArchiveYear.SelectedItem
        }

        $records = if ($stage -eq "Archive" -and $yearFilter -ne "すべて") {
            $yDigits = ($yearFilter -replace '[^0-9]', '')
            @($allRecs | Where-Object {
                $dk = [string]$_.DateKey
                $pl = [string]$_.PeriodLabel
                ($dk -like "$yDigits-*") -or ($pl -like "$yearFilter*")
            })
        } else {
            $allRecs
        }

        try {
            $listViewDates.BeginUpdate()
            $listViewDates.Items.Clear()
            $totalMismatchDates = 0
            foreach ($rec in $records) {
                if ([int]$rec.MismatchCount -gt 0) { $totalMismatchDates++ }
                $item = New-Object System.Windows.Forms.ListViewItem([string]$rec.DateKey)
                $evSummary = if ($null -ne $rec.PSObject.Properties["EventSummary"]) { [string]$rec.EventSummary } else { "" }
                [void]$item.SubItems.Add($(if ([string]::IsNullOrWhiteSpace($evSummary)) { "—" } else { $evSummary }))
                [void]$item.SubItems.Add([string]$rec.StageDisplay)
                [void]$item.SubItems.Add($(if ([string]::IsNullOrWhiteSpace([string]$rec.ImportPath)) { "—" } else { [string]$rec.ImportPath }))
                [void]$item.SubItems.Add($(if ([string]::IsNullOrWhiteSpace([string]$rec.RawPath)) { "—" } else { [string]$rec.RawPath }))
                $devColDisp = if ([string]::IsNullOrWhiteSpace([string]$rec.DevPath)) {
                    "—"
                } elseif ([bool]$rec.DevIsSharedFromG) {
                    "[G:] $($rec.DevPath)"
                } else {
                    [string]$rec.DevPath
                }
                [void]$item.SubItems.Add($devColDisp)
                [void]$item.SubItems.Add([string]$rec.InfoStatus)
                [void]$item.SubItems.Add([string]$rec.StatusText)
                if (-not [string]::IsNullOrWhiteSpace($evSummary)) {
                    $item.ToolTipText = "イベント・場所名: $evSummary"
                }
                $item.Tag = $rec
                if ([bool]$rec.HasWarning) {
                    $item.ForeColor = [System.Drawing.Color]::FromArgb(180, 60, 0)
                }
                [void]$listViewDates.Items.Add($item)
            }
            $listViewDates.EndUpdate()

            $filterNote = if ($stage -eq "Archive" -and $yearFilter -ne "すべて") { "（$yearFilter 絞込: $($records.Count) / 全$($allRecs.Count) 件）" } else { "$($records.Count) 件表示" }
            $lblDateListInfo.Text = "日付フォルダ一覧 [$($script:CurrentStageLabel)] : $filterNote / フォルダ名ズレあり: $totalMismatchDates 日付 （複数選択で一括アーカイブ移動可／1件選択で日次ワークフロー起動可）"
            $lblStatusBar.Text = "$($script:CurrentStageLabel) 表示中 ($filterNote / 名ズレあり $totalMismatchDates 日付)"
            & $updateSelectionDetailAndButtons
        } catch {
            try { $listViewDates.EndUpdate() } catch {}
            & $appendMasterLog "[エラー] 一覧描画エラー: $($_.Exception.Message)" $null -UpdateStatus
            [System.Windows.Forms.MessageBox]::Show($form, "一覧の更新に失敗しました:`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    }

    $loadDateFoldersForView = {
        if ($script:IsMasterBusy) { return }
        $stage = & $getCurrentStage
        $roots = Get-MasterStageRoots -Config $script:config -Stage $stage
        $script:CurrentStageLabel = [string]$roots.StageLabel
        $devNote = if ($roots.DevIsSharedFromG) { "（G:共有表示）" } else { "" }
        $lblStageRootsInfo.Text = "スキャン対象 → 取込元: $($roots.ImportRoot)  |  RAW: $($roots.RawRoot)  |  現像後: $($roots.DevRoot)$devNote"

        $scanBody = @'
    $recs = @(Find-MasterStageDateFolders -Config $cfg -Stage ([string]$inData.Stage) -OnProgress $emitProg)
    $taskResult = @{ Records = @($recs) }
'@
        $bgRes = & $invokeMasterBgTask "$($roots.StageLabel) の3ルートをスキャン中..." @{ Stage = $stage } $scanBody $null
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "スキャンエラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "フォルダスキャンに失敗しました:`n$($bgRes.Error)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            return
        }

        $records = if ($null -ne $bgRes.Result -and $null -ne $bgRes.Result.PSObject.Properties["Records"] -and $null -ne $bgRes.Result.Records) {
            @($bgRes.Result.Records | Where-Object { $null -ne $_ })
        } else { @() }
        $script:CurrentStageRecords = $records

        if ($stage -eq "Archive") {
            $yearSet = @{}
            foreach ($rec in $records) {
                $dk = [string]$rec.DateKey
                if ($dk -match '^(\d{4})-') {
                    $yearSet[$Matches[1]] = $true
                } elseif ([string]$rec.PeriodLabel -match '^(\d{4})年') {
                    $yearSet[$Matches[1]] = $true
                }
            }
            $yearsSorted = @($yearSet.Keys | Sort-Object -Descending)
            $script:IsUpdatingYearCombo = $true
            try {
                $cmbArchiveYear.Items.Clear()
                [void]$cmbArchiveYear.Items.Add("すべて")
                foreach ($yr in $yearsSorted) {
                    [void]$cmbArchiveYear.Items.Add("${yr}年")
                }
                $cmbArchiveYear.SelectedIndex = 0
            } finally {
                $script:IsUpdatingYearCombo = $false
            }
        }

        & $renderDateListView
    }

    $executeStagedMove = {
        param([string]$TargetStage)
        $selRecs = @(& $getSelectedRecords)
        if ($selRecs.Count -eq 0) {
            [System.Windows.Forms.MessageBox]::Show($form, "一覧から移動する日付フォルダを選択してください。", "未選択", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }

        $plans = New-Object System.Collections.ArrayList
        $allConflicts = New-Object System.Collections.ArrayList
        $totalMoveRoots = 0
        $totalKept = New-Object System.Collections.ArrayList

        foreach ($rec in $selRecs) {
            try {
                $pl = Get-StageMovePlan -DateRecord $rec -TargetStage $TargetStage -Config $script:config
            } catch {
                & $appendMasterLog "[エラー] 移動計画の作成失敗 ($($rec.DateKey)): $($_.Exception.Message)" $null -UpdateStatus
                [System.Windows.Forms.MessageBox]::Show($form, "移動計画の作成に失敗しました ($($rec.DateKey)):`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
                return
            }
            foreach ($cf in @($pl.Conflicts | Where-Object { $null -ne $_ })) {
                [void]$allConflicts.Add("[$($pl.DateKey)] $cf")
            }
            if (@($pl.Items).Count -gt 0) {
                [void]$plans.Add($pl)
                $totalMoveRoots += @($pl.Items).Count
            }
            foreach ($kp in @($pl.KeptItems | Where-Object { $null -ne $_ })) {
                [void]$totalKept.Add("[$($pl.DateKey)] $kp")
            }
        }

        if ($allConflicts.Count -gt 0) {
            $confMsg = "移動先に既に同名のフォルダが存在するため、安全のため移動を中止しました。`r`n`r`n" + ($allConflicts -join "`r`n")
            & $appendMasterLog "[移動中止] 移動先重複検出 ($($allConflicts.Count)件)" $null -UpdateStatus
            [System.Windows.Forms.MessageBox]::Show($form, $confMsg, "移動先の重複エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        if ($plans.Count -eq 0) {
            [System.Windows.Forms.MessageBox]::Show($form, "選択された日付に移動対象のフォルダがありません。", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
            return
        }

        $stageNameMap = @{ "Work" = "作業用 (H:)"; "Completed" = "作業完了後 (G:)"; "Archive" = "長期アーカイブ (J:, L:)" }
        $srcLbl = $stageNameMap[[string]$plans[0].SourceStage]
        $dstLbl = $stageNameMap[[string]$plans[0].TargetStage]

        $sb = New-Object System.Text.StringBuilder
        [void]$sb.AppendLine("選択した $($plans.Count) 日付（計 ${totalMoveRoots} ルート）を「$srcLbl」→「$dstLbl」へ移動します。")
        [void]$sb.AppendLine("全移動完了後、Excel台帳のフォルダパス列をまとめて1回で自動追従更新します。")
        [void]$sb.AppendLine("")
        [void]$sb.AppendLine("【移動対象】")
        $shownLines = 0
        foreach ($pl in $plans) {
            foreach ($it in @($pl.Items)) {
                $shownLines++
                if ($shownLines -le 12) {
                    [void]$sb.AppendLine("  [$($pl.DateKey) / $($it.RoleLabel)] $($it.SourcePath)")
                    [void]$sb.AppendLine("       → $($it.DestPath)")
                }
            }
        }
        if ($shownLines -gt 12) {
            [void]$sb.AppendLine("  ...ほか $($shownLines - 12) ルート（全 ${totalMoveRoots} ルート）")
        }
        if ($totalKept.Count -gt 0 -and $plans.Count -le 3) {
            [void]$sb.AppendLine("")
            [void]$sb.AppendLine("【そのまま維持】")
            foreach ($kp in $totalKept) {
                [void]$sb.AppendLine("  ・$kp")
            }
        }
        [void]$sb.AppendLine("")
        [void]$sb.AppendLine("※異なるドライブ間の移動はコピー後に全ファイルサイズを検証してから移動元を削除します。")
        [void]$sb.AppendLine("実行してよろしいですか？")

        $ans = [System.Windows.Forms.MessageBox]::Show($form, $sb.ToString(), "アーカイブ移動の実行確認", [System.Windows.Forms.MessageBoxButtons]::YesNo, [System.Windows.Forms.MessageBoxIcon]::Question)
        if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) { return }

        $moveBody = @'
    $planArr = @($inData.Plans | Where-Object { $null -ne $_ })
    $taskResult = Invoke-StageMoveBatchExecution -MovePlans $planArr -Config $cfg -OnProgress $emitProg
'@
        $taskTitle = if ($plans.Count -eq 1) {
            "アーカイブ移動を実行中: $($plans[0].DateKey) ($srcLbl → $dstLbl)"
        } else {
            "一括アーカイブ移動を実行中: $($plans.Count) 日付 ($srcLbl → $dstLbl)"
        }
        $bgRes = & $invokeMasterBgTask $taskTitle @{ Plans = @($plans.ToArray()) } $moveBody $null
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "移動エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "移動中にエラーが発生しました:`r`n$($bgRes.Error)", "移動エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            & $loadDateFoldersForView
            return
        }

        $r = $bgRes.Result
        $errList = if ($null -ne $r.PSObject.Properties["Errors"] -and $null -ne $r.Errors) { @($r.Errors | Where-Object { $null -ne $_ }) } else { @() }
        $doneMsg = "移動が完了しました。`r`n`r`n遷移: $srcLbl → $dstLbl`r`n移動日付数: $($r.MovedDateCount) 日付`r`n移動ルート数: $($r.MovedRootCount) 件`r`nExcel台帳パス追従: $($r.LedgerUpdatedRows) 行"
        if ($errList.Count -gt 0) {
            $doneMsg += "`r`n`r`nエラー ($($errList.Count)件):`r`n" + ($errList -join "`r`n")
        }
        $icon = if ($errList.Count -gt 0) { [System.Windows.Forms.MessageBoxIcon]::Warning } else { [System.Windows.Forms.MessageBoxIcon]::Information }
        $lblStatusBar.Text = "移動完了 ($srcLbl → $dstLbl / $($r.MovedDateCount)日付・$($r.MovedRootCount)ルート)"
        [System.Windows.Forms.MessageBox]::Show($form, $doneMsg, "移動完了", [System.Windows.Forms.MessageBoxButtons]::OK, $icon) | Out-Null
        & $loadDateFoldersForView
    }

    $launchDailyWorkflowForSelected = {
        if ($listViewDates.SelectedItems.Count -ne 1) {
            [System.Windows.Forms.MessageBox]::Show($form, "日次ワークフローを起動するには、一覧から日付フォルダを1件だけ選択してください。", "選択確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $rec = & $getSelectedRecord
        if ($null -eq $rec) {
            [System.Windows.Forms.MessageBox]::Show($form, "一覧から日付フォルダを選択してください。", "警告", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
            return
        }
        $targetPath = if (-not [string]::IsNullOrWhiteSpace([string]$rec.DevPath) -and (Test-Path -LiteralPath ([string]$rec.DevPath))) {
            [string]$rec.DevPath
        } elseif (-not [string]::IsNullOrWhiteSpace([string]$rec.ImportPath) -and (Test-Path -LiteralPath ([string]$rec.ImportPath))) {
            [string]$rec.ImportPath
        } elseif (-not [string]::IsNullOrWhiteSpace([string]$rec.RawPath) -and (Test-Path -LiteralPath ([string]$rec.RawPath))) {
            [string]$rec.RawPath
        } else {
            ""
        }
        if ([string]::IsNullOrWhiteSpace($targetPath)) {
            [System.Windows.Forms.MessageBox]::Show($form, "起動対象の実フォルダが見つかりません。", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        $wfDateKey = ""
        if (Get-Command Get-PhotoToolsNormalizedDateKey -ErrorAction SilentlyContinue) {
            $wfDateKey = Get-PhotoToolsNormalizedDateKey -InputText ([string]$rec.DateKey)
            if ([string]::IsNullOrWhiteSpace($wfDateKey)) {
                $wfDateKey = Get-PhotoToolsNormalizedDateKey -InputText $targetPath
            }
        }
        if (-not [string]::IsNullOrWhiteSpace($wfDateKey) -and (Get-Command Try-ActivatePhotoToolsWindow -ErrorAction SilentlyContinue)) {
            if (Try-ActivatePhotoToolsWindow -RootDir $scriptDir -Key ("workflow:" + $wfDateKey) -Command @{ action = "refresh"; dateKey = $wfDateKey; targetPath = $targetPath }) {
                & $appendMasterLog "[前面復帰] 既に開いている日次ワークフローを前面に表示しました: $targetPath" $null -UpdateStatus
                return
            }
        }
        $dailyWorkflowScript = Join-Path $scriptDir "workflow\DailyWorkflow.ps1"
        if (-not (Test-Path -LiteralPath $dailyWorkflowScript)) {
            [System.Windows.Forms.MessageBox]::Show($form, "DailyWorkflow.ps1 が見つかりません:`n$dailyWorkflowScript", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        $psi = New-Object System.Diagnostics.ProcessStartInfo
        $psi.FileName = "powershell.exe"
        $psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$dailyWorkflowScript`" -TargetPath `"$targetPath`""
        $psi.UseShellExecute = $false
        $psi.CreateNoWindow = $true
        $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
        [void][System.Diagnostics.Process]::Start($psi)
        & $appendMasterLog "[起動] 日次ワークフローを起動しました: $targetPath" $null -UpdateStatus
    }

    $normalizeMasterStageHint = {
        param([string]$Hint)
        if ([string]::IsNullOrWhiteSpace($Hint)) { return "" }
        switch ($Hint.Trim().ToLowerInvariant()) {
            "work"      { return "Work" }
            "working"   { return "Work" }
            "completed" { return "Completed" }
            "archive"   { return "Archive" }
            default     { return "" }
        }
    }

    $setStageRadioSilently = {
        param([string]$StageName)
        $script:SuppressStageRadioEvent = $true
        try {
            $rbtnWork.Checked = ($StageName -eq "Work")
            $rbtnCompleted.Checked = ($StageName -eq "Completed")
            $rbtnArchive.Checked = ($StageName -eq "Archive")
        } finally {
            $script:SuppressStageRadioEvent = $false
        }
    }

    $selectDateInCurrentListView = {
        param([string]$NormKey, [string]$RawDate)
        if ($form.IsDisposed -or $form.Disposing) { return $false }
        $matchedItem = $null
        foreach ($lvItem in $listViewDates.Items) {
            $rec = $lvItem.Tag
            $recKey = if ($null -ne $rec -and $null -ne $rec.PSObject.Properties["DateKey"]) { [string]$rec.DateKey } else { [string]$lvItem.Text }
            $recNorm = if (Get-Command Get-PhotoToolsNormalizedDateKey -ErrorAction SilentlyContinue) {
                Get-PhotoToolsNormalizedDateKey -InputText $recKey
            } else {
                $recKey
            }
            if ((-not [string]::IsNullOrWhiteSpace($NormKey) -and ($recNorm -ieq $NormKey)) -or
                (-not [string]::IsNullOrWhiteSpace($RawDate) -and ($recKey -ieq $RawDate))) {
                $matchedItem = $lvItem
                break
            }
        }
        if ($null -eq $matchedItem) { return $false }
        $listViewDates.SelectedItems.Clear()
        $matchedItem.Selected = $true
        $matchedItem.Focused = $true
        $matchedItem.EnsureVisible()
        [void]$listViewDates.Focus()
        & $updateSelectionDetailAndButtons
        return $true
    }

    $focusMasterDate = {
        param([string]$DateInput, [string]$StageHintArg = "")
        if ([string]::IsNullOrWhiteSpace($DateInput) -or $form.IsDisposed -or $form.Disposing) { return }
        if ($script:IsMasterBusy) { return }

        $rawDate = $DateInput.Trim()
        $normKey = if (Get-Command Get-PhotoToolsNormalizedDateKey -ErrorAction SilentlyContinue) {
            Get-PhotoToolsNormalizedDateKey -InputText $rawDate
        } else {
            $rawDate
        }

        if (& $selectDateInCurrentListView $normKey $rawDate) {
            & $appendMasterLog "[ナビ連携] 日次ワークフローから撮影日 $rawDate を選択しました。" $null -UpdateStatus
            return
        }

        $curStage = & $getCurrentStage
        if ($curStage -eq "Archive" -and $cmbArchiveYear.SelectedIndex -gt 0) {
            $hasInAll = $false
            foreach ($r in @($script:CurrentStageRecords | Where-Object { $null -ne $_ })) {
                $rk = if (Get-Command Get-PhotoToolsNormalizedDateKey -ErrorAction SilentlyContinue) {
                    Get-PhotoToolsNormalizedDateKey -InputText ([string]$r.DateKey)
                } else {
                    [string]$r.DateKey
                }
                if (($rk -ieq $normKey) -or ([string]$r.DateKey -ieq $rawDate)) {
                    $hasInAll = $true
                    break
                }
            }
            if ($hasInAll) {
                $script:IsUpdatingYearCombo = $true
                try { $cmbArchiveYear.SelectedIndex = 0 } finally { $script:IsUpdatingYearCombo = $false }
                & $renderDateListView
                if (& $selectDateInCurrentListView $normKey $rawDate) {
                    & $appendMasterLog "[ナビ連携] 日次ワークフローから撮影日 $rawDate を選択しました（年度フィルタを「すべて」へ変更）。" $null -UpdateStatus
                    return
                }
            }
        }

        $candidates = New-Object System.Collections.ArrayList
        $hintStage = & $normalizeMasterStageHint $StageHintArg
        if (-not [string]::IsNullOrWhiteSpace($hintStage) -and $hintStage -ne $curStage) {
            [void]$candidates.Add($hintStage)
        }
        foreach ($st in @("Work", "Completed", "Archive")) {
            if ($st -ne $curStage -and -not $candidates.Contains($st)) {
                [void]$candidates.Add($st)
            }
        }

        foreach ($st in $candidates) {
            & $setStageRadioSilently $st
            & $loadDateFoldersForView
            if ($form.IsDisposed -or $form.Disposing) { return }
            if ($st -eq "Archive" -and $cmbArchiveYear.SelectedIndex -gt 0) {
                $script:IsUpdatingYearCombo = $true
                try { $cmbArchiveYear.SelectedIndex = 0 } finally { $script:IsUpdatingYearCombo = $false }
                & $renderDateListView
            }
            if (& $selectDateInCurrentListView $normKey $rawDate) {
                & $appendMasterLog "[ナビ連携] 日次ワークフローから撮影日 $rawDate を選択しました（ステージ: $st）。" $null -UpdateStatus
                return
            }
        }
        & $appendMasterLog "[ナビ連携] 指定撮影日 $rawDate は全ステージの一覧で見つかりませんでした。" $null -UpdateStatus
    }

    # ==========================================================================
    # イベントバインド
    # ==========================================================================
    $btnClearLiveLog.Add_Click({
        $txtLiveLog.Clear()
    })
    $btnRefreshView.Add_Click({ & $loadDateFoldersForView })
    $rbtnWork.Add_CheckedChanged({ if (-not $script:SuppressStageRadioEvent -and $rbtnWork.Checked) { & $loadDateFoldersForView } })
    $rbtnCompleted.Add_CheckedChanged({ if (-not $script:SuppressStageRadioEvent -and $rbtnCompleted.Checked) { & $loadDateFoldersForView } })
    $rbtnArchive.Add_CheckedChanged({ if (-not $script:SuppressStageRadioEvent -and $rbtnArchive.Checked) { & $loadDateFoldersForView } })
    $cmbArchiveYear.Add_SelectedIndexChanged({
        if (-not $script:IsUpdatingYearCombo -and (& $getCurrentStage) -eq "Archive") {
            & $renderDateListView
        }
    })
    $listViewDates.Add_SelectedIndexChanged({ & $updateSelectionDetailAndButtons })
    $listViewDates.Add_DoubleClick({
        if ($listViewDates.SelectedItems.Count -eq 1) {
            & $launchDailyWorkflowForSelected
        }
    })
    $btnLaunchDaily.Add_Click({ & $launchDailyWorkflowForSelected })

    $btnOpenImp.Add_Click({
        $rec = & $getSelectedRecord
        if ($null -ne $rec -and -not [string]::IsNullOrWhiteSpace([string]$rec.ImportPath) -and (Test-Path -LiteralPath ([string]$rec.ImportPath))) {
            Start-Process explorer.exe -ArgumentList "`"$($rec.ImportPath)`""
            & $appendMasterLog "[Explorer] 取込元フォルダを開きました: $($rec.ImportPath)" $null
        }
    })
    $btnOpenRaw.Add_Click({
        $rec = & $getSelectedRecord
        if ($null -ne $rec -and -not [string]::IsNullOrWhiteSpace([string]$rec.RawPath) -and (Test-Path -LiteralPath ([string]$rec.RawPath))) {
            Start-Process explorer.exe -ArgumentList "`"$($rec.RawPath)`""
            & $appendMasterLog "[Explorer] RAWフォルダを開きました: $($rec.RawPath)" $null
        }
    })
    $btnOpenDev.Add_Click({
        $rec = & $getSelectedRecord
        if ($null -ne $rec -and -not [string]::IsNullOrWhiteSpace([string]$rec.DevPath) -and (Test-Path -LiteralPath ([string]$rec.DevPath))) {
            Start-Process explorer.exe -ArgumentList "`"$($rec.DevPath)`""
            & $appendMasterLog "[Explorer] 現像後フォルダを開きました: $($rec.DevPath)" $null
        }
    })

    $btnMoveForward.Add_Click({
        $stage = & $getCurrentStage
        if ($stage -eq "Work") {
            & $executeStagedMove "Completed"
        } elseif ($stage -eq "Completed") {
            & $executeStagedMove "Archive"
        }
    })

    $btnMoveBack.Add_Click({
        $stage = & $getCurrentStage
        if ($stage -eq "Completed") {
            & $executeStagedMove "Work"
        } elseif ($stage -eq "Archive") {
            & $executeStagedMove "Completed"
        }
    })

    $btnSyncDateNames.Add_Click({
        $rec = & $getSelectedRecord
        if ($null -eq $rec -or [int]$rec.MismatchCount -eq 0) { return }
        $plans = if ($null -ne $rec.PSObject.Properties["MismatchPlans"] -and $null -ne $rec.MismatchPlans) {
            @($rec.MismatchPlans | Where-Object { $null -ne $_ })
        } else { @() }
        if ($plans.Count -eq 0) { return }
        if (-not (Show-SyncPreviewDialog -Owner $form -Plans $plans -Title "フォルダ名ズレ自動同期の確認 ($($rec.DateKey))")) {
            return
        }

        $syncBody = @'
    $planArr = @($inData.Plans | Where-Object { $null -ne $_ })
    $taskResult = Invoke-SubFolderNameAutoSync -SyncPlans $planArr -Config $cfg -OnProgress $emitProg
'@
        $bgRes = & $invokeMasterBgTask "フォルダ名ズレを自動同期中 ($($rec.DateKey))" @{ Plans = @($plans) } $syncBody $null
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "自動同期エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "フォルダ名ズレの自動同期に失敗しました:`r`n$($bgRes.Error)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            & $loadDateFoldersForView
            return
        }

        $syncRes = $bgRes.Result
        $errList = if ($null -ne $syncRes.PSObject.Properties["Errors"] -and $null -ne $syncRes.Errors) { @($syncRes.Errors | Where-Object { $null -ne $_ }) } else { @() }
        $msg = "フォルダ名ズレの自動同期が完了しました。`r`n`r`n同期リネーム: $($syncRes.RenamedCount) 件`r`n衝突スキップ: $($syncRes.SkippedConflictCount) 件`r`nExcel台帳更新: $($syncRes.LedgerUpdatedRows) 行"
        if ($errList.Count -gt 0) {
            $msg += "`r`n`r`nエラー:`r`n" + ($errList -join "`r`n")
        }
        $icon = if ($errList.Count -gt 0) { [System.Windows.Forms.MessageBoxIcon]::Warning } else { [System.Windows.Forms.MessageBoxIcon]::Information }
        $lblStatusBar.Text = "フォルダ名ズレ自動同期完了 ($($rec.DateKey): $($syncRes.RenamedCount)件)"
        [System.Windows.Forms.MessageBox]::Show($form, $msg, "自動同期完了", [System.Windows.Forms.MessageBoxButtons]::OK, $icon) | Out-Null
        & $loadDateFoldersForView
    })

    $btnOpenSettings.Add_Click({
        $settingsEditorScript = Join-Path $scriptDir "editor\SettingsEditor.ps1"
        if (-not (Test-Path -LiteralPath $settingsEditorScript)) {
            [System.Windows.Forms.MessageBox]::Show($form, "設定編集スクリプトが見つかりません:`n$settingsEditorScript", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            return
        }
        try {
            & $appendMasterLog "[設定] 設定編集画面を開きました。" $null
            . $settingsEditorScript
            $saved = Show-PhotoToolsSettingsDialog -RootDir $scriptDir -OwnerForm $form
            if ($saved -eq $true) {
                Reload-MasterConfig
                & $appendMasterLog "[設定] 設定変更を保存し、構成を再読み込みしました。" $null -UpdateStatus
                & $loadDateFoldersForView
            }
        } catch {
            & $appendMasterLog "[エラー] 設定編集画面の起動失敗: $($_.Exception.Message)" $null -UpdateStatus
            [System.Windows.Forms.MessageBox]::Show($form, "設定編集画面の起動に失敗しました:`n$($_.Exception.Message)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    })

    $btnRunCheck.Add_Click({
        $txtCheckLog.Clear()
        $diagBody = @'
    $taskResult = Invoke-MasterCrossStageDiagnostics -Config $cfg -OnProgress $emitProg
'@
        $bgRes = & $invokeMasterBgTask "全3段階の重複・フォルダ名ズレ・アーカイブ年\期診断を実行中..." @{} $diagBody $txtCheckLog
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "診断エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "診断中にエラーが発生しました:`r`n$($bgRes.Error)", "診断エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            return
        }

        $diag = $bgRes.Result
        $script:LastDiagnosticMismatches = if ($null -ne $diag.PSObject.Properties["AllMismatchPlans"] -and $null -ne $diag.AllMismatchPlans) {
            @($diag.AllMismatchPlans | Where-Object { $null -ne $_ })
        } else { @() }
        $script:LastArchivePeriodPlans = if ($null -ne $diag.PSObject.Properties["ArchivePeriodPlans"] -and $null -ne $diag.ArchivePeriodPlans) {
            @($diag.ArchivePeriodPlans | Where-Object { $null -ne $_ })
        } else { @() }
        $reportLines = if ($null -ne $diag.PSObject.Properties["ReportLines"] -and $null -ne $diag.ReportLines) {
            @($diag.ReportLines)
        } else { @() }

        $txtCheckLog.AppendText("`r`n==================== 診断サマリー ====================`r`n")
        $txtCheckLog.AppendText(($reportLines -join "`r`n") + "`r`n")
        $txtCheckLog.SelectionStart = $txtCheckLog.TextLength
        $txtCheckLog.ScrollToCaret()

        $summaryMsg = "診断完了: ステージ重複 $($diag.OverlapCount) 件 / 名ズレ $($diag.MismatchCount) 件 / アーカイブ年\期ズレ $($diag.ArchivePeriodMismatchCount) 件"
        & $setBusyState $false $summaryMsg
    })

    $btnSyncAllMismatches.Add_Click({
        $plans = @($script:LastDiagnosticMismatches)
        if ($plans.Count -eq 0) { return }
        if (-not (Show-SyncPreviewDialog -Owner $form -Plans $plans -Title "検出したフォルダ名ズレの一括自動同期（現像後最優先）")) {
            return
        }

        $syncAllBody = @'
    $planArr = @($inData.Plans | Where-Object { $null -ne $_ })
    $taskResult = Invoke-SubFolderNameAutoSync -SyncPlans $planArr -Config $cfg -OnProgress $emitProg
'@
        $bgRes = & $invokeMasterBgTask "検出したフォルダ名ズレを一括自動同期中 ($($plans.Count) 件)..." @{ Plans = @($plans) } $syncAllBody $txtCheckLog
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "一括同期エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "フォルダ名ズレの一括自動同期でエラーが発生しました:`r`n$($bgRes.Error)", "エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            & $loadDateFoldersForView
            return
        }

        $syncRes = $bgRes.Result
        $script:LastDiagnosticMismatches = @()
        $doneText = "一括自動同期完了: リネーム $($syncRes.RenamedCount) 件 / 衝突スキップ $($syncRes.SkippedConflictCount) 件 / 台帳更新 $($syncRes.LedgerUpdatedRows) 行"
        & $setBusyState $false $doneText
        & $loadDateFoldersForView
    })

    $btnFixArchivePeriods.Add_Click({
        $plans = @($script:LastArchivePeriodPlans)
        if ($plans.Count -eq 0) { return }
        if (-not (Show-ArchivePeriodPreviewDialog -Owner $form -Plans $plans)) {
            return
        }

        $normBody = @'
    $planArr = @($inData.Plans | Where-Object { $null -ne $_ })
    $taskResult = Invoke-ArchivePeriodNormalization -Plans $planArr -Config $cfg -OnProgress $emitProg
'@
        $bgRes = & $invokeMasterBgTask "既存アーカイブの年度・期仕分けを一括整理中 ($($plans.Count) 件)..." @{ Plans = @($plans) } $normBody $txtCheckLog
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "アーカイブ整理エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "アーカイブ年\期整理中にエラーが発生しました:`r`n$($bgRes.Error)", "整理エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            & $loadDateFoldersForView
            return
        }

        $r = $bgRes.Result
        $errList = if ($null -ne $r.PSObject.Properties["Errors"] -and $null -ne $r.Errors) { @($r.Errors | Where-Object { $null -ne $_ }) } else { @() }
        $script:LastArchivePeriodPlans = @()
        $doneText = "アーカイブ年\期整理完了: 移動 $($r.MovedCount) 件 / 衝突スキップ $($r.SkippedConflictCount) 件 / 空フォルダ清掃 $($r.CleanedEmptyDirCount) 件 / 台帳更新 $($r.LedgerUpdatedRows) 行"
        & $setBusyState $false $doneText
        $icon = if ($errList.Count -gt 0) { [System.Windows.Forms.MessageBoxIcon]::Warning } else { [System.Windows.Forms.MessageBoxIcon]::Information }
        [System.Windows.Forms.MessageBox]::Show(
            $form,
            "既存アーカイブの年度・期仕分け整理が完了しました。`r`n`r`n移動: $($r.MovedCount) 件`r`n衝突スキップ: $($r.SkippedConflictCount) 件`r`n空フォルダ清掃: $($r.CleanedEmptyDirCount) 件`r`nExcel台帳更新: $($r.LedgerUpdatedRows) 行",
            "アーカイブ年\期整理完了",
            [System.Windows.Forms.MessageBoxButtons]::OK,
            $icon
        ) | Out-Null
        & $loadDateFoldersForView
    })

    $launchLedgerViewerAction = {
        try {
            $viewerScript = Join-Path $scriptDir "LedgerViewer.ps1"
            if (-not (Test-Path -LiteralPath $viewerScript)) {
                [System.Windows.Forms.MessageBox]::Show($form, "LedgerViewer.ps1 が見つかりません:`r`n$viewerScript", "ファイル未検出", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
                return
            }
            $excelPath = Get-ExcelLedgerPathFromConfig -Config $script:config
            $argStr = "-NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File `"$viewerScript`""
            if (-not [string]::IsNullOrWhiteSpace($excelPath)) {
                $argStr += " -ExcelPath `"$excelPath`""
            }
            $psi = New-Object System.Diagnostics.ProcessStartInfo
            $psi.FileName = "powershell.exe"
            $psi.Arguments = $argStr
            $psi.UseShellExecute = $false
            $psi.CreateNoWindow = $true
            $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
            [void][System.Diagnostics.Process]::Start($psi)
            $lblStatusBar.Text = "Excel管理台帳 ツリービューアを起動しました。"
        } catch {
            [System.Windows.Forms.MessageBox]::Show($form, "台帳ツリービューアの起動に失敗しました:`r`n$($_.Exception.Message)", "起動エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    }
    $btnOpenLedgerViewer.Add_Click($launchLedgerViewerAction)
    $btnOpenLedgerHeader.Add_Click($launchLedgerViewerAction)

    $btnOpenViewerExcel.Add_Click({
        try {
            $excelPath = Get-ExcelLedgerPathFromConfig -Config $script:config
            if (-not (Test-Path -LiteralPath $excelPath)) {
                [System.Windows.Forms.MessageBox]::Show($form, "Excel台帳がまだ作成されていません:`r`n$excelPath`r`n先に「全ルート台帳補完・リンク修復を実行」を行ってください。", "台帳未作成", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
                return
            }
            $viewerPath = Get-PhotoLedgerViewerCopyPath -XlsxPath $excelPath
            if (-not [string]::IsNullOrWhiteSpace($viewerPath)) {
                [void](Sync-PhotoLedgerViewerCopy -XlsxPath $excelPath)
                if (Test-Path -LiteralPath $viewerPath) {
                    Start-Process -FilePath $viewerPath
                    $lblStatusBar.Text = "閲覧用Excelを開きました: $(Split-Path -Leaf $viewerPath)"
                    return
                }
            }
            Start-Process -FilePath $excelPath
            $lblStatusBar.Text = "Excel台帳を開きました: $(Split-Path -Leaf $excelPath)"
        } catch {
            [System.Windows.Forms.MessageBox]::Show($form, "閲覧用Excelの起動に失敗しました:`r`n$($_.Exception.Message)", "起動エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
        }
    })

    $btnSyncLedger.Add_Click({
        $txtLedgerLog.Clear()
        $ledgerBody = @'
    & $emitProg "[全ルート台帳補完・セルフヒーリング開始] 現像後・取込元・RAW（作業用/完了後/長期アーカイブ）の全8ルートをスキャンします..."
    $res = Invoke-PhotoLedgerFullBackfillAndHeal -Config $cfg -OnProgress $emitProg
    & $emitProg "------------------------------------------------------------"
    & $emitProg "[台帳補完・修復完了サマリー]"
    & $emitProg "  走査フォルダ数 : 現像後=$($res.ScannedDevDirs) / 取込元=$($res.ScannedImpDirs) / RAW=$($res.ScannedRawDirs)"
    & $emitProg "  新規補完登録   : $($res.NewRowsAdded) 件 / 既存行同期: $($res.ExistingRowsSynced) 件 (台帳合計: $($res.TotalRows) 行)"
    & $emitProg "  空欄パス補完   : 取込=$($res.ImportFilled) 件 / 現像後=$($res.DevFilled) 件 / RAW=$($res.RawFilled) 件"
    & $emitProg "  リンク切れ修復 : $($res.BrokenRepaired) 件 / 撮影日誤記修復: $($res.DateRepaired) 件 / 空データ区分クリア: $($res.CategoryCleared) 件 / 未発見(既存保持): $($res.UnresolvedPaths) 件"
    if ($res.ViewerCopySynced) {
        & $emitProg "  閲覧用コピー   : 同期済み ($($res.ViewerCopyPath))"
    } elseif (-not [string]::IsNullOrWhiteSpace($res.ViewerCopyPath)) {
        & $emitProg "  閲覧用コピー   : 閲覧用Excelが開かれているため更新スキップ（本体は正常更新済み）"
    }
    $taskResult = @{
        TotalRows       = $res.TotalRows
        NewRowsAdded    = $res.NewRowsAdded
        ImportFilled    = $res.ImportFilled
        DevFilled       = $res.DevFilled
        RawFilled       = $res.RawFilled
        BrokenRepaired  = $res.BrokenRepaired
        DateRepaired    = $res.DateRepaired
        CategoryCleared = $res.CategoryCleared
        ExcelPath       = [string]$res.ExcelPath
    }
'@
        $bgRes = & $invokeMasterBgTask "全ルートExcel台帳の自動補完・リンク修復を実行中..." @{} $ledgerBody $txtLedgerLog
        if ($form.IsDisposed -or $form.Disposing) { return }

        if (-not $bgRes.Ok) {
            if (-not $bgRes.Cancelled) {
                $lblStatusBar.Text = "台帳同期エラー: $($bgRes.Error)"
                [System.Windows.Forms.MessageBox]::Show($form, "Excel台帳の自動補完・修復に失敗しました:`r`n$($bgRes.Error)", "台帳同期エラー", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error) | Out-Null
            }
            return
        }

        $tot = if ($null -ne $bgRes.Result -and $null -ne $bgRes.Result.PSObject.Properties["TotalRows"]) { [int]$bgRes.Result.TotalRows } else { 0 }
        $newC = if ($null -ne $bgRes.Result -and $null -ne $bgRes.Result.PSObject.Properties["NewRowsAdded"]) { [int]$bgRes.Result.NewRowsAdded } else { 0 }
        $repC = if ($null -ne $bgRes.Result -and $null -ne $bgRes.Result.PSObject.Properties["BrokenRepaired"]) { [int]$bgRes.Result.BrokenRepaired } else { 0 }
        $lblStatusBar.Text = "台帳補完完了 (全${tot}行 / 新規${newC}件 / リンク修復${repC}件)"
    })

    $form.Add_FormClosing({
        param($sender, $e)
        if ($script:IsMasterBusy -or ($null -ne $script:RunningMoveProc -and -not $script:RunningMoveProc.HasExited)) {
            $ans = [System.Windows.Forms.MessageBox]::Show(
                $form,
                "現在バックグラウンドで移動または処理を実行中です。`n強制終了して画面を閉じますか？（データ不整合の原因になる可能性があります）",
                "処理中クローズ警告",
                [System.Windows.Forms.MessageBoxButtons]::YesNo,
                [System.Windows.Forms.MessageBoxIcon]::Warning
            )
            if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) {
                $e.Cancel = $true
                return
            }
            try {
                if ($null -ne $script:RunningMoveProc -and -not $script:RunningMoveProc.HasExited) {
                    $script:RunningMoveProc.Kill()
                }
            } catch {}
        }
    })

    $navCmdTimer = New-Object System.Windows.Forms.Timer
    $navCmdTimer.Interval = 400
    $navCmdTimer.Add_Tick({
        if ($form.IsDisposed -or $form.Disposing -or $script:IsMasterBusy) { return }
        if (Get-Command Read-PhotoToolsWindowCommand -ErrorAction SilentlyContinue) {
            $cmd = Read-PhotoToolsWindowCommand -RootDir $scriptDir
            if ($null -ne $cmd -and $null -ne $cmd.PSObject.Properties["action"]) {
                $act = [string]$cmd.action
                if ($act -ieq "focus-date") {
                    if ($form.WindowState -eq [System.Windows.Forms.FormWindowState]::Minimized) {
                        $form.WindowState = [System.Windows.Forms.FormWindowState]::Normal
                    }
                    $form.BringToFront()
                    $form.Activate()
                    $dName = if ($null -ne $cmd.PSObject.Properties["dateName"] -and -not [string]::IsNullOrWhiteSpace([string]$cmd.dateName)) {
                        [string]$cmd.dateName
                    } elseif ($null -ne $cmd.PSObject.Properties["dateKey"]) {
                        [string]$cmd.dateKey
                    } else {
                        ""
                    }
                    $sHint = if ($null -ne $cmd.PSObject.Properties["stageHint"]) { [string]$cmd.stageHint } else { "" }
                    if (-not [string]::IsNullOrWhiteSpace($dName)) {
                        & $focusMasterDate $dName $sHint
                    }
                }
            }
        }
    })

    $form.Add_FormClosed({
        try {
            $navCmdTimer.Stop()
            $navCmdTimer.Dispose()
        } catch {}
        if (Get-Command Unregister-PhotoToolsWindow -ErrorAction SilentlyContinue) {
            Unregister-PhotoToolsWindow -RootDir $scriptDir -Key "master"
        }
    })

    $form.Add_Shown({
        if (Get-Command Register-PhotoToolsWindow -ErrorAction SilentlyContinue) {
            Register-PhotoToolsWindow -RootDir $scriptDir -Key "master" -Form $form
        }
        $navCmdTimer.Start()
        if (-not [string]::IsNullOrWhiteSpace($InitialStageHint)) {
            $hintSt = & $normalizeMasterStageHint $InitialStageHint
            if (-not [string]::IsNullOrWhiteSpace($hintSt)) {
                & $setStageRadioSilently $hintSt
            }
        }
        & $appendMasterLog "PhotoTools Master を起動しました。初期ステージのスキャンを開始します..." $null
        & $loadDateFoldersForView
        if (-not [string]::IsNullOrWhiteSpace($InitialFocusDate)) {
            & $focusMasterDate $InitialFocusDate $InitialStageHint
        }
    })

    [void]$form.ShowDialog()
    $form.Dispose()
}

if ($MyInvocation.InvocationName -ne '.') {
    Show-PhotoToolsMasterGui -InitialFocusDate $FocusDate -InitialStageHint $StageHint
}
