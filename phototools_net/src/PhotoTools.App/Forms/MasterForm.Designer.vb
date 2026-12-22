Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class MasterForm
        Inherits System.Windows.Forms.Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.pnlHeader = New System.Windows.Forms.Panel()
            Me.lblTitle = New System.Windows.Forms.Label()
            Me.btnOpenModelManagerHeader = New System.Windows.Forms.Button()
            Me.btnOpenLedgerViewerHeader = New System.Windows.Forms.Button()
            Me.btnOpenLogs = New System.Windows.Forms.Button()
            Me.btnOpenSettings = New System.Windows.Forms.Button()
            Me.btnOpenHelp = New System.Windows.Forms.Button()
            Me.btnOpenAbout = New System.Windows.Forms.Button()
            Me.tabMain = New System.Windows.Forms.TabControl()
            Me.tpStages = New System.Windows.Forms.TabPage()
            Me.pnlStageTop = New System.Windows.Forms.Panel()
            Me.rdoStageWorking = New System.Windows.Forms.RadioButton()
            Me.rdoStageCompleted = New System.Windows.Forms.RadioButton()
            Me.rdoStageArchive = New System.Windows.Forms.RadioButton()
            Me.lblArchiveYear = New System.Windows.Forms.Label()
            Me.cmbArchiveYear = New System.Windows.Forms.ComboBox()
            Me.lblProgressFilter = New System.Windows.Forms.Label()
            Me.cmbProgressFilter = New System.Windows.Forms.ComboBox()
            Me.btnRefreshView = New System.Windows.Forms.Button()
            Me.lblStageRootsInfo = New System.Windows.Forms.Label()
            Me.lblDateListInfo = New System.Windows.Forms.Label()
            Me.lvDates = New System.Windows.Forms.ListView()
            Me.colDate = New System.Windows.Forms.ColumnHeader()
            Me.colEvent = New System.Windows.Forms.ColumnHeader()
            Me.colPeriod = New System.Windows.Forms.ColumnHeader()
            Me.colRoots = New System.Windows.Forms.ColumnHeader()
            Me.colSubs = New System.Windows.Forms.ColumnHeader()
            Me.colPhotoCounts = New System.Windows.Forms.ColumnHeader()
            Me.colUnsent = New System.Windows.Forms.ColumnHeader()
            Me.colMismatch = New System.Windows.Forms.ColumnHeader()
            Me.grpDetail = New System.Windows.Forms.GroupBox()
            Me.lblDetImp = New System.Windows.Forms.Label()
            Me.txtDetImp = New System.Windows.Forms.TextBox()
            Me.btnOpenImp = New System.Windows.Forms.Button()
            Me.lblDetRaw = New System.Windows.Forms.Label()
            Me.txtDetRaw = New System.Windows.Forms.TextBox()
            Me.btnOpenRaw = New System.Windows.Forms.Button()
            Me.lblDetDev = New System.Windows.Forms.Label()
            Me.txtDetDev = New System.Windows.Forms.TextBox()
            Me.btnOpenDev = New System.Windows.Forms.Button()
            Me.pnlStageActions = New System.Windows.Forms.Panel()
            Me.btnMoveBack = New System.Windows.Forms.Button()
            Me.btnMoveForward = New System.Windows.Forms.Button()
            Me.btnSyncDateNames = New System.Windows.Forms.Button()
            Me.btnLaunchDaily = New System.Windows.Forms.Button()
            Me.tpCheck = New System.Windows.Forms.TabPage()
            Me.pnlCheckTop = New System.Windows.Forms.Panel()
            Me.lblCheckDesc = New System.Windows.Forms.Label()
            Me.btnRunCheck = New System.Windows.Forms.Button()
            Me.btnSyncAllMismatches = New System.Windows.Forms.Button()
            Me.btnFixArchivePeriods = New System.Windows.Forms.Button()
            Me.lvIssues = New System.Windows.Forms.ListView()
            Me.colIssCat = New System.Windows.Forms.ColumnHeader()
            Me.colIssDate = New System.Windows.Forms.ColumnHeader()
            Me.colIssDesc = New System.Windows.Forms.ColumnHeader()
            Me.colIssPath = New System.Windows.Forms.ColumnHeader()
            Me.tpLedger = New System.Windows.Forms.TabPage()
            Me.pnlLedgerTop = New System.Windows.Forms.Panel()
            Me.lblLedgerDesc = New System.Windows.Forms.Label()
            Me.btnSyncLedger = New System.Windows.Forms.Button()
            Me.btnOpenLedgerViewer = New System.Windows.Forms.Button()
            Me.btnOpenViewerExcel = New System.Windows.Forms.Button()
            Me.txtLedgerSummary = New System.Windows.Forms.TextBox()
            Me.pnlBottomLog = New System.Windows.Forms.Panel()
            Me.txtLiveLog = New System.Windows.Forms.TextBox()
            Me.pnlStatus = New System.Windows.Forms.Panel()
            Me.progressBar = New System.Windows.Forms.ProgressBar()
            Me.lblStatusBar = New System.Windows.Forms.Label()
            Me.pnlHeader.SuspendLayout()
            Me.tabMain.SuspendLayout()
            Me.tpStages.SuspendLayout()
            Me.pnlStageTop.SuspendLayout()
            Me.grpDetail.SuspendLayout()
            Me.pnlStageActions.SuspendLayout()
            Me.tpCheck.SuspendLayout()
            Me.pnlCheckTop.SuspendLayout()
            Me.tpLedger.SuspendLayout()
            Me.pnlLedgerTop.SuspendLayout()
            Me.pnlBottomLog.SuspendLayout()
            Me.pnlStatus.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.btnOpenModelManagerHeader)
            Me.pnlHeader.Controls.Add(Me.btnOpenLedgerViewerHeader)
            Me.pnlHeader.Controls.Add(Me.btnOpenLogs)
            Me.pnlHeader.Controls.Add(Me.btnOpenSettings)
            Me.pnlHeader.Controls.Add(Me.btnOpenHelp)
            Me.pnlHeader.Controls.Add(Me.btnOpenAbout)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(1160, 48)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(16, 12)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(340, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "PhotoTools Master — 総合データ管理 (VB.NET)"
            '
            'btnOpenModelManagerHeader
            '
            Me.btnOpenModelManagerHeader.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenModelManagerHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(79, Byte), Integer), CType(CType(70, Byte), Integer), CType(CType(229, Byte), Integer))
            Me.btnOpenModelManagerHeader.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenModelManagerHeader.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenModelManagerHeader.ForeColor = System.Drawing.Color.White
            Me.btnOpenModelManagerHeader.Location = New System.Drawing.Point(446, 9)
            Me.btnOpenModelManagerHeader.Name = "btnOpenModelManagerHeader"
            Me.btnOpenModelManagerHeader.Size = New System.Drawing.Size(100, 30)
            Me.btnOpenModelManagerHeader.TabIndex = 1
            Me.btnOpenModelManagerHeader.Text = "モデル管理"
            Me.btnOpenModelManagerHeader.UseVisualStyleBackColor = False
            '
            'btnOpenLedgerViewerHeader
            '
            Me.btnOpenLedgerViewerHeader.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenLedgerViewerHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
            Me.btnOpenLedgerViewerHeader.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenLedgerViewerHeader.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenLedgerViewerHeader.ForeColor = System.Drawing.Color.White
            Me.btnOpenLedgerViewerHeader.Location = New System.Drawing.Point(552, 9)
            Me.btnOpenLedgerViewerHeader.Name = "btnOpenLedgerViewerHeader"
            Me.btnOpenLedgerViewerHeader.Size = New System.Drawing.Size(142, 30)
            Me.btnOpenLedgerViewerHeader.TabIndex = 2
            Me.btnOpenLedgerViewerHeader.Text = "台帳ツリービューア"
            Me.btnOpenLedgerViewerHeader.UseVisualStyleBackColor = False
            '
            'btnOpenLogs
            '
            Me.btnOpenLogs.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenLogs.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnOpenLogs.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenLogs.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenLogs.ForeColor = System.Drawing.Color.White
            Me.btnOpenLogs.Location = New System.Drawing.Point(700, 9)
            Me.btnOpenLogs.Name = "btnOpenLogs"
            Me.btnOpenLogs.Size = New System.Drawing.Size(116, 30)
            Me.btnOpenLogs.TabIndex = 3
            Me.btnOpenLogs.Text = "ログ確認"
            Me.btnOpenLogs.UseVisualStyleBackColor = False
            '
            'btnOpenSettings
            '
            Me.btnOpenSettings.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenSettings.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnOpenSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenSettings.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenSettings.ForeColor = System.Drawing.Color.White
            Me.btnOpenSettings.Location = New System.Drawing.Point(822, 9)
            Me.btnOpenSettings.Name = "btnOpenSettings"
            Me.btnOpenSettings.Size = New System.Drawing.Size(116, 30)
            Me.btnOpenSettings.TabIndex = 4
            Me.btnOpenSettings.Text = "設定 (INI)"
            Me.btnOpenSettings.UseVisualStyleBackColor = False
            '
            'btnOpenHelp
            '
            Me.btnOpenHelp.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenHelp.BackColor = System.Drawing.Color.FromArgb(CType(CType(3, Byte), Integer), CType(CType(105, Byte), Integer), CType(CType(161, Byte), Integer))
            Me.btnOpenHelp.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenHelp.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenHelp.ForeColor = System.Drawing.Color.White
            Me.btnOpenHelp.Location = New System.Drawing.Point(944, 9)
            Me.btnOpenHelp.Name = "btnOpenHelp"
            Me.btnOpenHelp.Size = New System.Drawing.Size(88, 30)
            Me.btnOpenHelp.TabIndex = 5
            Me.btnOpenHelp.Text = "? ヘルプ"
            Me.btnOpenHelp.UseVisualStyleBackColor = False
            '
            'btnOpenAbout
            '
            Me.btnOpenAbout.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenAbout.BackColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.btnOpenAbout.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenAbout.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenAbout.ForeColor = System.Drawing.Color.White
            Me.btnOpenAbout.Location = New System.Drawing.Point(1038, 9)
            Me.btnOpenAbout.Name = "btnOpenAbout"
            Me.btnOpenAbout.Size = New System.Drawing.Size(110, 30)
            Me.btnOpenAbout.TabIndex = 6
            Me.btnOpenAbout.Text = "バージョン情報"
            Me.btnOpenAbout.UseVisualStyleBackColor = False
            '
            'tabMain
            '
            Me.tabMain.Controls.Add(Me.tpStages)
            Me.tabMain.Controls.Add(Me.tpCheck)
            Me.tabMain.Controls.Add(Me.tpLedger)
            Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tabMain.Location = New System.Drawing.Point(0, 48)
            Me.tabMain.Name = "tabMain"
            Me.tabMain.SelectedIndex = 0
            Me.tabMain.Size = New System.Drawing.Size(1160, 562)
            Me.tabMain.TabIndex = 1
            '
            'tpStages
            '
            Me.tpStages.BackColor = System.Drawing.Color.WhiteSmoke
            Me.tpStages.Controls.Add(Me.lvDates)
            Me.tpStages.Controls.Add(Me.lblDateListInfo)
            Me.tpStages.Controls.Add(Me.pnlStageTop)
            Me.tpStages.Controls.Add(Me.grpDetail)
            Me.tpStages.Controls.Add(Me.pnlStageActions)
            Me.tpStages.Location = New System.Drawing.Point(4, 24)
            Me.tpStages.Name = "tpStages"
            Me.tpStages.Padding = New System.Windows.Forms.Padding(8)
            Me.tpStages.Size = New System.Drawing.Size(1152, 534)
            Me.tpStages.TabIndex = 0
            Me.tpStages.Text = "段階別データ管理（作業用 / 完了後 / アーカイブ）"
            '
            'pnlStageTop
            '
            Me.pnlStageTop.Controls.Add(Me.lblStageRootsInfo)
            Me.pnlStageTop.Controls.Add(Me.btnRefreshView)
            Me.pnlStageTop.Controls.Add(Me.cmbProgressFilter)
            Me.pnlStageTop.Controls.Add(Me.lblProgressFilter)
            Me.pnlStageTop.Controls.Add(Me.cmbArchiveYear)
            Me.pnlStageTop.Controls.Add(Me.lblArchiveYear)
            Me.pnlStageTop.Controls.Add(Me.rdoStageArchive)
            Me.pnlStageTop.Controls.Add(Me.rdoStageCompleted)
            Me.pnlStageTop.Controls.Add(Me.rdoStageWorking)
            Me.pnlStageTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlStageTop.Location = New System.Drawing.Point(8, 8)
            Me.pnlStageTop.Name = "pnlStageTop"
            Me.pnlStageTop.Size = New System.Drawing.Size(1136, 62)
            Me.pnlStageTop.TabIndex = 0
            '
            'rdoStageWorking
            '
            Me.rdoStageWorking.Appearance = System.Windows.Forms.Appearance.Button
            Me.rdoStageWorking.Checked = True
            Me.rdoStageWorking.Location = New System.Drawing.Point(4, 4)
            Me.rdoStageWorking.Name = "rdoStageWorking"
            Me.rdoStageWorking.Size = New System.Drawing.Size(172, 30)
            Me.rdoStageWorking.TabIndex = 0
            Me.rdoStageWorking.TabStop = True
            Me.rdoStageWorking.Text = "1. 作業用 (H:)"
            Me.rdoStageWorking.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.rdoStageWorking.UseVisualStyleBackColor = True
            '
            'rdoStageCompleted
            '
            Me.rdoStageCompleted.Appearance = System.Windows.Forms.Appearance.Button
            Me.rdoStageCompleted.Location = New System.Drawing.Point(182, 4)
            Me.rdoStageCompleted.Name = "rdoStageCompleted"
            Me.rdoStageCompleted.Size = New System.Drawing.Size(176, 30)
            Me.rdoStageCompleted.TabIndex = 1
            Me.rdoStageCompleted.Text = "2. 作業完了後 (G:)"
            Me.rdoStageCompleted.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.rdoStageCompleted.UseVisualStyleBackColor = True
            '
            'rdoStageArchive
            '
            Me.rdoStageArchive.Appearance = System.Windows.Forms.Appearance.Button
            Me.rdoStageArchive.Location = New System.Drawing.Point(364, 4)
            Me.rdoStageArchive.Name = "rdoStageArchive"
            Me.rdoStageArchive.Size = New System.Drawing.Size(196, 30)
            Me.rdoStageArchive.TabIndex = 2
            Me.rdoStageArchive.Text = "3. 長期アーカイブ (J: / L:)"
            Me.rdoStageArchive.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.rdoStageArchive.UseVisualStyleBackColor = True
            '
            'lblArchiveYear
            '
            Me.lblArchiveYear.Location = New System.Drawing.Point(570, 10)
            Me.lblArchiveYear.Name = "lblArchiveYear"
            Me.lblArchiveYear.Size = New System.Drawing.Size(48, 20)
            Me.lblArchiveYear.TabIndex = 3
            Me.lblArchiveYear.Text = "表示年:"
            '
            'cmbArchiveYear
            '
            Me.cmbArchiveYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbArchiveYear.Enabled = False
            Me.cmbArchiveYear.Location = New System.Drawing.Point(620, 7)
            Me.cmbArchiveYear.Name = "cmbArchiveYear"
            Me.cmbArchiveYear.Size = New System.Drawing.Size(102, 23)
            Me.cmbArchiveYear.TabIndex = 4
            '
            'lblProgressFilter
            '
            Me.lblProgressFilter.Location = New System.Drawing.Point(732, 10)
            Me.lblProgressFilter.Name = "lblProgressFilter"
            Me.lblProgressFilter.Size = New System.Drawing.Size(60, 20)
            Me.lblProgressFilter.TabIndex = 5
            Me.lblProgressFilter.Text = "進捗絞込:"
            '
            'cmbProgressFilter
            '
            Me.cmbProgressFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbProgressFilter.Location = New System.Drawing.Point(794, 7)
            Me.cmbProgressFilter.Name = "cmbProgressFilter"
            Me.cmbProgressFilter.Size = New System.Drawing.Size(184, 23)
            Me.cmbProgressFilter.TabIndex = 6
            '
            'btnRefreshView
            '
            Me.btnRefreshView.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnRefreshView.Location = New System.Drawing.Point(990, 5)
            Me.btnRefreshView.Name = "btnRefreshView"
            Me.btnRefreshView.Size = New System.Drawing.Size(140, 28)
            Me.btnRefreshView.TabIndex = 7
            Me.btnRefreshView.Text = "再スキャン (最新化)"
            Me.btnRefreshView.UseVisualStyleBackColor = True
            '
            'lblStageRootsInfo
            '
            Me.lblStageRootsInfo.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStageRootsInfo.ForeColor = System.Drawing.Color.DimGray
            Me.lblStageRootsInfo.Location = New System.Drawing.Point(6, 40)
            Me.lblStageRootsInfo.Name = "lblStageRootsInfo"
            Me.lblStageRootsInfo.Size = New System.Drawing.Size(1124, 18)
            Me.lblStageRootsInfo.TabIndex = 6
            Me.lblStageRootsInfo.Text = "スキャン対象パスを表示します。"
            '
            'lblDateListInfo
            '
            Me.lblDateListInfo.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblDateListInfo.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblDateListInfo.Location = New System.Drawing.Point(8, 70)
            Me.lblDateListInfo.Name = "lblDateListInfo"
            Me.lblDateListInfo.Size = New System.Drawing.Size(1136, 22)
            Me.lblDateListInfo.TabIndex = 1
            Me.lblDateListInfo.Text = "日付フォルダ一覧（Ctrl/Shiftで複数選択して一括アーカイブ移動可／1件選択で日次ワークフロー起動可）"
            '
            'lvDates
            '
            Me.lvDates.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colDate, Me.colEvent, Me.colPeriod, Me.colRoots, Me.colSubs, Me.colPhotoCounts, Me.colUnsent, Me.colMismatch})
            Me.lvDates.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvDates.FullRowSelect = True
            Me.lvDates.GridLines = True
            Me.lvDates.HideSelection = False
            Me.lvDates.Location = New System.Drawing.Point(8, 92)
            Me.lvDates.Name = "lvDates"
            Me.lvDates.ShowItemToolTips = True
            Me.lvDates.Size = New System.Drawing.Size(1136, 270)
            Me.lvDates.TabIndex = 2
            Me.lvDates.UseCompatibleStateImageBehavior = False
            Me.lvDates.View = System.Windows.Forms.View.Details
            '
            'colDate
            '
            Me.colDate.Text = "撮影日付フォルダ"
            Me.colDate.Width = 136
            '
            'colEvent
            '
            Me.colEvent.Text = "イベント・場所名"
            Me.colEvent.Width = 215
            '
            'colPeriod
            '
            Me.colPeriod.Text = "年 / 期"
            Me.colPeriod.Width = 96
            '
            'colRoots
            '
            Me.colRoots.Text = "存在ルート"
            Me.colRoots.Width = 148
            '
            'colSubs
            '
            Me.colSubs.Text = "フォルダ"
            Me.colSubs.Width = 68
            '
            'colPhotoCounts
            '
            Me.colPhotoCounts.Text = "取込 / RAW / 現像"
            Me.colPhotoCounts.Width = 166
            '
            'colUnsent
            '
            Me.colUnsent.Text = "未送付"
            Me.colUnsent.Width = 66
            '
            'colMismatch
            '
            Me.colMismatch.Text = "フォルダ名ズレ"
            Me.colMismatch.Width = 213
            '
            'grpDetail
            '
            Me.grpDetail.Controls.Add(Me.btnOpenDev)
            Me.grpDetail.Controls.Add(Me.txtDetDev)
            Me.grpDetail.Controls.Add(Me.lblDetDev)
            Me.grpDetail.Controls.Add(Me.btnOpenRaw)
            Me.grpDetail.Controls.Add(Me.txtDetRaw)
            Me.grpDetail.Controls.Add(Me.lblDetRaw)
            Me.grpDetail.Controls.Add(Me.btnOpenImp)
            Me.grpDetail.Controls.Add(Me.txtDetImp)
            Me.grpDetail.Controls.Add(Me.lblDetImp)
            Me.grpDetail.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.grpDetail.Location = New System.Drawing.Point(8, 362)
            Me.grpDetail.Name = "grpDetail"
            Me.grpDetail.Size = New System.Drawing.Size(1136, 114)
            Me.grpDetail.TabIndex = 3
            Me.grpDetail.TabStop = False
            Me.grpDetail.Text = "選択中日付の3ルート フルパス確認"
            '
            'lblDetImp
            '
            Me.lblDetImp.Location = New System.Drawing.Point(12, 24)
            Me.lblDetImp.Name = "lblDetImp"
            Me.lblDetImp.Size = New System.Drawing.Size(68, 22)
            Me.lblDetImp.TabIndex = 0
            Me.lblDetImp.Text = "取込元 :"
            '
            'txtDetImp
            '
            Me.txtDetImp.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtDetImp.Location = New System.Drawing.Point(84, 21)
            Me.txtDetImp.Name = "txtDetImp"
            Me.txtDetImp.ReadOnly = True
            Me.txtDetImp.Size = New System.Drawing.Size(964, 23)
            Me.txtDetImp.TabIndex = 1
            '
            'btnOpenImp
            '
            Me.btnOpenImp.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenImp.Location = New System.Drawing.Point(1056, 20)
            Me.btnOpenImp.Name = "btnOpenImp"
            Me.btnOpenImp.Size = New System.Drawing.Size(68, 25)
            Me.btnOpenImp.TabIndex = 2
            Me.btnOpenImp.Text = "開く"
            Me.btnOpenImp.UseVisualStyleBackColor = True
            '
            'lblDetRaw
            '
            Me.lblDetRaw.Location = New System.Drawing.Point(12, 54)
            Me.lblDetRaw.Name = "lblDetRaw"
            Me.lblDetRaw.Size = New System.Drawing.Size(68, 22)
            Me.lblDetRaw.TabIndex = 3
            Me.lblDetRaw.Text = "RAW :"
            '
            'txtDetRaw
            '
            Me.txtDetRaw.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtDetRaw.Location = New System.Drawing.Point(84, 51)
            Me.txtDetRaw.Name = "txtDetRaw"
            Me.txtDetRaw.ReadOnly = True
            Me.txtDetRaw.Size = New System.Drawing.Size(964, 23)
            Me.txtDetRaw.TabIndex = 4
            '
            'btnOpenRaw
            '
            Me.btnOpenRaw.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenRaw.Location = New System.Drawing.Point(1056, 50)
            Me.btnOpenRaw.Name = "btnOpenRaw"
            Me.btnOpenRaw.Size = New System.Drawing.Size(68, 25)
            Me.btnOpenRaw.TabIndex = 5
            Me.btnOpenRaw.Text = "開く"
            Me.btnOpenRaw.UseVisualStyleBackColor = True
            '
            'lblDetDev
            '
            Me.lblDetDev.Location = New System.Drawing.Point(12, 84)
            Me.lblDetDev.Name = "lblDetDev"
            Me.lblDetDev.Size = New System.Drawing.Size(68, 22)
            Me.lblDetDev.TabIndex = 6
            Me.lblDetDev.Text = "現像後 :"
            '
            'txtDetDev
            '
            Me.txtDetDev.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtDetDev.Location = New System.Drawing.Point(84, 81)
            Me.txtDetDev.Name = "txtDetDev"
            Me.txtDetDev.ReadOnly = True
            Me.txtDetDev.Size = New System.Drawing.Size(964, 23)
            Me.txtDetDev.TabIndex = 7
            '
            'btnOpenDev
            '
            Me.btnOpenDev.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenDev.Location = New System.Drawing.Point(1056, 80)
            Me.btnOpenDev.Name = "btnOpenDev"
            Me.btnOpenDev.Size = New System.Drawing.Size(68, 25)
            Me.btnOpenDev.TabIndex = 8
            Me.btnOpenDev.Text = "開く"
            Me.btnOpenDev.UseVisualStyleBackColor = True
            '
            'pnlStageActions
            '
            Me.pnlStageActions.Controls.Add(Me.btnLaunchDaily)
            Me.pnlStageActions.Controls.Add(Me.btnSyncDateNames)
            Me.pnlStageActions.Controls.Add(Me.btnMoveForward)
            Me.pnlStageActions.Controls.Add(Me.btnMoveBack)
            Me.pnlStageActions.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlStageActions.Location = New System.Drawing.Point(8, 476)
            Me.pnlStageActions.Name = "pnlStageActions"
            Me.pnlStageActions.Size = New System.Drawing.Size(1136, 50)
            Me.pnlStageActions.TabIndex = 4
            '
            'btnMoveBack
            '
            Me.btnMoveBack.Enabled = False
            Me.btnMoveBack.Location = New System.Drawing.Point(4, 8)
            Me.btnMoveBack.Name = "btnMoveBack"
            Me.btnMoveBack.Size = New System.Drawing.Size(190, 36)
            Me.btnMoveBack.TabIndex = 0
            Me.btnMoveBack.Text = "← 前の段階へ戻す"
            Me.btnMoveBack.UseVisualStyleBackColor = True
            '
            'btnMoveForward
            '
            Me.btnMoveForward.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnMoveForward.Enabled = False
            Me.btnMoveForward.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnMoveForward.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnMoveForward.ForeColor = System.Drawing.Color.White
            Me.btnMoveForward.Location = New System.Drawing.Point(202, 8)
            Me.btnMoveForward.Name = "btnMoveForward"
            Me.btnMoveForward.Size = New System.Drawing.Size(270, 36)
            Me.btnMoveForward.TabIndex = 1
            Me.btnMoveForward.Text = "アーカイブ移動 (作業完了後 G: へ) →"
            Me.btnMoveForward.UseVisualStyleBackColor = False
            '
            'btnSyncDateNames
            '
            Me.btnSyncDateNames.Enabled = False
            Me.btnSyncDateNames.Location = New System.Drawing.Point(480, 8)
            Me.btnSyncDateNames.Name = "btnSyncDateNames"
            Me.btnSyncDateNames.Size = New System.Drawing.Size(220, 36)
            Me.btnSyncDateNames.TabIndex = 2
            Me.btnSyncDateNames.Text = "フォルダ名・移動ズレ同期"
            Me.btnSyncDateNames.UseVisualStyleBackColor = True
            '
            'btnLaunchDaily
            '
            Me.btnLaunchDaily.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnLaunchDaily.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnLaunchDaily.Enabled = False
            Me.btnLaunchDaily.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLaunchDaily.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnLaunchDaily.ForeColor = System.Drawing.Color.White
            Me.btnLaunchDaily.Location = New System.Drawing.Point(922, 8)
            Me.btnLaunchDaily.Name = "btnLaunchDaily"
            Me.btnLaunchDaily.Size = New System.Drawing.Size(210, 36)
            Me.btnLaunchDaily.TabIndex = 3
            Me.btnLaunchDaily.Text = "日次ワークフローを開く"
            Me.btnLaunchDaily.UseVisualStyleBackColor = False
            '
            'tpCheck
            '
            Me.tpCheck.BackColor = System.Drawing.Color.WhiteSmoke
            Me.tpCheck.Controls.Add(Me.lvIssues)
            Me.tpCheck.Controls.Add(Me.pnlCheckTop)
            Me.tpCheck.Location = New System.Drawing.Point(4, 24)
            Me.tpCheck.Name = "tpCheck"
            Me.tpCheck.Padding = New System.Windows.Forms.Padding(8)
            Me.tpCheck.Size = New System.Drawing.Size(1152, 534)
            Me.tpCheck.TabIndex = 1
            Me.tpCheck.Text = "不整合チェック・診断 & ズレ一括同期"
            '
            'pnlCheckTop
            '
            Me.pnlCheckTop.Controls.Add(Me.btnFixArchivePeriods)
            Me.pnlCheckTop.Controls.Add(Me.btnSyncAllMismatches)
            Me.pnlCheckTop.Controls.Add(Me.btnRunCheck)
            Me.pnlCheckTop.Controls.Add(Me.lblCheckDesc)
            Me.pnlCheckTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlCheckTop.Location = New System.Drawing.Point(8, 8)
            Me.pnlCheckTop.Name = "pnlCheckTop"
            Me.pnlCheckTop.Size = New System.Drawing.Size(1136, 76)
            Me.pnlCheckTop.TabIndex = 0
            '
            'lblCheckDesc
            '
            Me.lblCheckDesc.Location = New System.Drawing.Point(4, 6)
            Me.lblCheckDesc.Name = "lblCheckDesc"
            Me.lblCheckDesc.Size = New System.Drawing.Size(1120, 22)
            Me.lblCheckDesc.TabIndex = 0
            Me.lblCheckDesc.Text = "全3段階を横断スキャンし、①ステージ跨ぎ重複・②3ルート間子フォルダ名ズレ（現像後最優先）・③既存アーカイブの年度・期仕分けズレを診断し一括整理します。"
            '
            'btnRunCheck
            '
            Me.btnRunCheck.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnRunCheck.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRunCheck.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnRunCheck.ForeColor = System.Drawing.Color.White
            Me.btnRunCheck.Location = New System.Drawing.Point(4, 34)
            Me.btnRunCheck.Name = "btnRunCheck"
            Me.btnRunCheck.Size = New System.Drawing.Size(290, 34)
            Me.btnRunCheck.TabIndex = 1
            Me.btnRunCheck.Text = "不整合・名ズレ・アーカイブ年\期診断を実行"
            Me.btnRunCheck.UseVisualStyleBackColor = False
            '
            'btnSyncAllMismatches
            '
            Me.btnSyncAllMismatches.Location = New System.Drawing.Point(304, 34)
            Me.btnSyncAllMismatches.Name = "btnSyncAllMismatches"
            Me.btnSyncAllMismatches.Size = New System.Drawing.Size(265, 34)
            Me.btnSyncAllMismatches.TabIndex = 2
            Me.btnSyncAllMismatches.Text = "フォルダ名・移動ズレを一括自動同期"
            Me.btnSyncAllMismatches.UseVisualStyleBackColor = True
            '
            'btnFixArchivePeriods
            '
            Me.btnFixArchivePeriods.Location = New System.Drawing.Point(579, 34)
            Me.btnFixArchivePeriods.Name = "btnFixArchivePeriods"
            Me.btnFixArchivePeriods.Size = New System.Drawing.Size(255, 34)
            Me.btnFixArchivePeriods.TabIndex = 3
            Me.btnFixArchivePeriods.Text = "アーカイブ年\期仕分けを一括整理"
            Me.btnFixArchivePeriods.UseVisualStyleBackColor = True
            '
            'lvIssues
            '
            Me.lvIssues.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colIssCat, Me.colIssDate, Me.colIssDesc, Me.colIssPath})
            Me.lvIssues.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvIssues.FullRowSelect = True
            Me.lvIssues.GridLines = True
            Me.lvIssues.Location = New System.Drawing.Point(8, 84)
            Me.lvIssues.Name = "lvIssues"
            Me.lvIssues.Size = New System.Drawing.Size(1136, 442)
            Me.lvIssues.TabIndex = 1
            Me.lvIssues.UseCompatibleStateImageBehavior = False
            Me.lvIssues.View = System.Windows.Forms.View.Details
            '
            'colIssCat
            '
            Me.colIssCat.Text = "区分"
            Me.colIssCat.Width = 150
            '
            'colIssDate
            '
            Me.colIssDate.Text = "日付フォルダ"
            Me.colIssDate.Width = 160
            '
            'colIssDesc
            '
            Me.colIssDesc.Text = "詳細内容"
            Me.colIssDesc.Width = 420
            '
            'colIssPath
            '
            Me.colIssPath.Text = "対象パス"
            Me.colIssPath.Width = 380
            '
            'tpLedger
            '
            Me.tpLedger.BackColor = System.Drawing.Color.WhiteSmoke
            Me.tpLedger.Controls.Add(Me.txtLedgerSummary)
            Me.tpLedger.Controls.Add(Me.pnlLedgerTop)
            Me.tpLedger.Location = New System.Drawing.Point(4, 24)
            Me.tpLedger.Name = "tpLedger"
            Me.tpLedger.Padding = New System.Windows.Forms.Padding(8)
            Me.tpLedger.Size = New System.Drawing.Size(1152, 534)
            Me.tpLedger.TabIndex = 2
            Me.tpLedger.Text = "台帳自動補完・セルフヒーリング"
            '
            'pnlLedgerTop
            '
            Me.pnlLedgerTop.Controls.Add(Me.btnOpenViewerExcel)
            Me.pnlLedgerTop.Controls.Add(Me.btnOpenLedgerViewer)
            Me.pnlLedgerTop.Controls.Add(Me.btnSyncLedger)
            Me.pnlLedgerTop.Controls.Add(Me.lblLedgerDesc)
            Me.pnlLedgerTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlLedgerTop.Location = New System.Drawing.Point(8, 8)
            Me.pnlLedgerTop.Name = "pnlLedgerTop"
            Me.pnlLedgerTop.Size = New System.Drawing.Size(1136, 76)
            Me.pnlLedgerTop.TabIndex = 0
            '
            'lblLedgerDesc
            '
            Me.lblLedgerDesc.Location = New System.Drawing.Point(4, 6)
            Me.lblLedgerDesc.Name = "lblLedgerDesc"
            Me.lblLedgerDesc.Size = New System.Drawing.Size(1120, 22)
            Me.lblLedgerDesc.TabIndex = 0
            Me.lblLedgerDesc.Text = "現像後・取込元・RAWの全8ルート（作業用/完了後/長期アーカイブ）を横断スキャンし、未登録フォルダの補完・空欄補完・リンク切れ自動修復を一括実行します。"
            '
            'btnSyncLedger
            '
            Me.btnSyncLedger.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnSyncLedger.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSyncLedger.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSyncLedger.ForeColor = System.Drawing.Color.White
            Me.btnSyncLedger.Location = New System.Drawing.Point(4, 34)
            Me.btnSyncLedger.Name = "btnSyncLedger"
            Me.btnSyncLedger.Size = New System.Drawing.Size(268, 34)
            Me.btnSyncLedger.TabIndex = 1
            Me.btnSyncLedger.Text = "全ルート再スキャン＆DB・台帳同期"
            Me.btnSyncLedger.UseVisualStyleBackColor = False
            '
            'btnOpenLedgerViewer
            '
            Me.btnOpenLedgerViewer.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
            Me.btnOpenLedgerViewer.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenLedgerViewer.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenLedgerViewer.ForeColor = System.Drawing.Color.White
            Me.btnOpenLedgerViewer.Location = New System.Drawing.Point(279, 34)
            Me.btnOpenLedgerViewer.Name = "btnOpenLedgerViewer"
            Me.btnOpenLedgerViewer.Size = New System.Drawing.Size(235, 34)
            Me.btnOpenLedgerViewer.TabIndex = 2
            Me.btnOpenLedgerViewer.Text = "台帳ツリービューアを開く（全22項目）"
            Me.btnOpenLedgerViewer.UseVisualStyleBackColor = False
            '
            'btnOpenViewerExcel
            '
            Me.btnOpenViewerExcel.BackColor = System.Drawing.Color.White
            Me.btnOpenViewerExcel.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenViewerExcel.Location = New System.Drawing.Point(524, 34)
            Me.btnOpenViewerExcel.Name = "btnOpenViewerExcel"
            Me.btnOpenViewerExcel.Size = New System.Drawing.Size(225, 34)
            Me.btnOpenViewerExcel.TabIndex = 3
            Me.btnOpenViewerExcel.Text = "閲覧用Excelを開く（安全閲覧）"
            Me.btnOpenViewerExcel.UseVisualStyleBackColor = False
            '
            'txtLedgerSummary
            '
            Me.txtLedgerSummary.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtLedgerSummary.Font = New System.Drawing.Font("Consolas", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLedgerSummary.Location = New System.Drawing.Point(8, 84)
            Me.txtLedgerSummary.Multiline = True
            Me.txtLedgerSummary.Name = "txtLedgerSummary"
            Me.txtLedgerSummary.ReadOnly = True
            Me.txtLedgerSummary.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLedgerSummary.Size = New System.Drawing.Size(1136, 442)
            Me.txtLedgerSummary.TabIndex = 1
            '
            'pnlBottomLog
            '
            Me.pnlBottomLog.Controls.Add(Me.txtLiveLog)
            Me.pnlBottomLog.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottomLog.Location = New System.Drawing.Point(0, 610)
            Me.pnlBottomLog.Name = "pnlBottomLog"
            Me.pnlBottomLog.Padding = New System.Windows.Forms.Padding(8, 4, 8, 4)
            Me.pnlBottomLog.Size = New System.Drawing.Size(1160, 102)
            Me.pnlBottomLog.TabIndex = 2
            '
            'txtLiveLog
            '
            Me.txtLiveLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.txtLiveLog.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtLiveLog.Font = New System.Drawing.Font("Consolas", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLiveLog.ForeColor = System.Drawing.Color.FromArgb(CType(CType(226, Byte), Integer), CType(CType(232, Byte), Integer), CType(CType(240, Byte), Integer))
            Me.txtLiveLog.Location = New System.Drawing.Point(8, 4)
            Me.txtLiveLog.Multiline = True
            Me.txtLiveLog.Name = "txtLiveLog"
            Me.txtLiveLog.ReadOnly = True
            Me.txtLiveLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLiveLog.Size = New System.Drawing.Size(1144, 94)
            Me.txtLiveLog.TabIndex = 0
            '
            'pnlStatus
            '
            Me.pnlStatus.BackColor = System.Drawing.Color.White
            Me.pnlStatus.Controls.Add(Me.lblStatusBar)
            Me.pnlStatus.Controls.Add(Me.progressBar)
            Me.pnlStatus.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlStatus.Location = New System.Drawing.Point(0, 712)
            Me.pnlStatus.Name = "pnlStatus"
            Me.pnlStatus.Size = New System.Drawing.Size(1160, 28)
            Me.pnlStatus.TabIndex = 3
            '
            'progressBar
            '
            Me.progressBar.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.progressBar.Location = New System.Drawing.Point(944, 5)
            Me.progressBar.Name = "progressBar"
            Me.progressBar.Size = New System.Drawing.Size(204, 18)
            Me.progressBar.TabIndex = 0
            '
            'lblStatusBar
            '
            Me.lblStatusBar.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatusBar.Location = New System.Drawing.Point(10, 6)
            Me.lblStatusBar.Name = "lblStatusBar"
            Me.lblStatusBar.Size = New System.Drawing.Size(924, 18)
            Me.lblStatusBar.TabIndex = 1
            Me.lblStatusBar.Text = "待機中"
            '
            'MasterForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1160, 740)
            Me.Controls.Add(Me.tabMain)
            Me.Controls.Add(Me.pnlBottomLog)
            Me.Controls.Add(Me.pnlStatus)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(960, 640)
            Me.Name = "MasterForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools Master — 総合管理"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.tabMain.ResumeLayout(False)
            Me.tpStages.ResumeLayout(False)
            Me.pnlStageTop.ResumeLayout(False)
            Me.grpDetail.ResumeLayout(False)
            Me.grpDetail.PerformLayout()
            Me.pnlStageActions.ResumeLayout(False)
            Me.tpCheck.ResumeLayout(False)
            Me.pnlCheckTop.ResumeLayout(False)
            Me.tpLedger.ResumeLayout(False)
            Me.tpLedger.PerformLayout()
            Me.pnlLedgerTop.ResumeLayout(False)
            Me.pnlBottomLog.ResumeLayout(False)
            Me.pnlBottomLog.PerformLayout()
            Me.pnlStatus.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents btnOpenModelManagerHeader As System.Windows.Forms.Button
        Friend WithEvents btnOpenLedgerViewerHeader As System.Windows.Forms.Button
        Friend WithEvents btnOpenLogs As System.Windows.Forms.Button
        Friend WithEvents btnOpenSettings As System.Windows.Forms.Button
        Friend WithEvents btnOpenHelp As System.Windows.Forms.Button
        Friend WithEvents btnOpenAbout As System.Windows.Forms.Button
        Friend WithEvents tabMain As System.Windows.Forms.TabControl
        Friend WithEvents tpStages As System.Windows.Forms.TabPage
        Friend WithEvents pnlStageTop As System.Windows.Forms.Panel
        Friend WithEvents rdoStageWorking As System.Windows.Forms.RadioButton
        Friend WithEvents rdoStageCompleted As System.Windows.Forms.RadioButton
        Friend WithEvents rdoStageArchive As System.Windows.Forms.RadioButton
        Friend WithEvents lblArchiveYear As System.Windows.Forms.Label
        Friend WithEvents cmbArchiveYear As System.Windows.Forms.ComboBox
        Friend WithEvents lblProgressFilter As System.Windows.Forms.Label
        Friend WithEvents cmbProgressFilter As System.Windows.Forms.ComboBox
        Friend WithEvents btnRefreshView As System.Windows.Forms.Button
        Friend WithEvents lblStageRootsInfo As System.Windows.Forms.Label
        Friend WithEvents lblDateListInfo As System.Windows.Forms.Label
        Friend WithEvents lvDates As System.Windows.Forms.ListView
        Friend WithEvents colDate As System.Windows.Forms.ColumnHeader
        Friend WithEvents colEvent As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPeriod As System.Windows.Forms.ColumnHeader
        Friend WithEvents colRoots As System.Windows.Forms.ColumnHeader
        Friend WithEvents colSubs As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPhotoCounts As System.Windows.Forms.ColumnHeader
        Friend WithEvents colUnsent As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMismatch As System.Windows.Forms.ColumnHeader
        Friend WithEvents grpDetail As System.Windows.Forms.GroupBox
        Friend WithEvents lblDetImp As System.Windows.Forms.Label
        Friend WithEvents txtDetImp As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenImp As System.Windows.Forms.Button
        Friend WithEvents lblDetRaw As System.Windows.Forms.Label
        Friend WithEvents txtDetRaw As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenRaw As System.Windows.Forms.Button
        Friend WithEvents lblDetDev As System.Windows.Forms.Label
        Friend WithEvents txtDetDev As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenDev As System.Windows.Forms.Button
        Friend WithEvents pnlStageActions As System.Windows.Forms.Panel
        Friend WithEvents btnMoveBack As System.Windows.Forms.Button
        Friend WithEvents btnMoveForward As System.Windows.Forms.Button
        Friend WithEvents btnSyncDateNames As System.Windows.Forms.Button
        Friend WithEvents btnLaunchDaily As System.Windows.Forms.Button
        Friend WithEvents tpCheck As System.Windows.Forms.TabPage
        Friend WithEvents pnlCheckTop As System.Windows.Forms.Panel
        Friend WithEvents lblCheckDesc As System.Windows.Forms.Label
        Friend WithEvents btnRunCheck As System.Windows.Forms.Button
        Friend WithEvents btnSyncAllMismatches As System.Windows.Forms.Button
        Friend WithEvents btnFixArchivePeriods As System.Windows.Forms.Button
        Friend WithEvents lvIssues As System.Windows.Forms.ListView
        Friend WithEvents colIssCat As System.Windows.Forms.ColumnHeader
        Friend WithEvents colIssDate As System.Windows.Forms.ColumnHeader
        Friend WithEvents colIssDesc As System.Windows.Forms.ColumnHeader
        Friend WithEvents colIssPath As System.Windows.Forms.ColumnHeader
        Friend WithEvents tpLedger As System.Windows.Forms.TabPage
        Friend WithEvents pnlLedgerTop As System.Windows.Forms.Panel
        Friend WithEvents lblLedgerDesc As System.Windows.Forms.Label
        Friend WithEvents btnSyncLedger As System.Windows.Forms.Button
        Friend WithEvents btnOpenLedgerViewer As System.Windows.Forms.Button
        Friend WithEvents btnOpenViewerExcel As System.Windows.Forms.Button
        Friend WithEvents txtLedgerSummary As System.Windows.Forms.TextBox
        Friend WithEvents pnlBottomLog As System.Windows.Forms.Panel
        Friend WithEvents txtLiveLog As System.Windows.Forms.TextBox
        Friend WithEvents pnlStatus As System.Windows.Forms.Panel
        Friend WithEvents progressBar As System.Windows.Forms.ProgressBar
        Friend WithEvents lblStatusBar As System.Windows.Forms.Label

    End Class

End Namespace
