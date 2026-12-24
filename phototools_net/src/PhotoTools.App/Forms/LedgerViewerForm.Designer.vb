Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class LedgerViewerForm
        Inherits System.Windows.Forms.Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
                If disposing AndAlso _boldFont IsNot Nothing Then
                    _boldFont.Dispose()
                    _boldFont = Nothing
                End If
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.components = New System.ComponentModel.Container()
            Me.pnlHeader = New System.Windows.Forms.Panel()
            Me.lblTitle = New System.Windows.Forms.Label()
            Me.lblExcelPath = New System.Windows.Forms.Label()
            Me.btnOpenModelManager = New System.Windows.Forms.Button()
            Me.btnUseDbMode = New System.Windows.Forms.Button()
            Me.btnSelectExcel = New System.Windows.Forms.Button()
            Me.btnReload = New System.Windows.Forms.Button()
            Me.btnOpenExcelExternal = New System.Windows.Forms.Button()
            Me.pnlFilter = New System.Windows.Forms.Panel()
            Me.lblSearch = New System.Windows.Forms.Label()
            Me.txtSearch = New System.Windows.Forms.TextBox()
            Me.lblYear = New System.Windows.Forms.Label()
            Me.cmbYear = New System.Windows.Forms.ComboBox()
            Me.lblCategory = New System.Windows.Forms.Label()
            Me.cmbCategory = New System.Windows.Forms.ComboBox()
            Me.lblSent = New System.Windows.Forms.Label()
            Me.cmbSent = New System.Windows.Forms.ComboBox()
            Me.lblLinkFilter = New System.Windows.Forms.Label()
            Me.cmbLinkFilter = New System.Windows.Forms.ComboBox()
            Me.btnClearFilter = New System.Windows.Forms.Button()
            Me.lblDateRange = New System.Windows.Forms.Label()
            Me.dtpDateFrom = New System.Windows.Forms.DateTimePicker()
            Me.lblDateTilde = New System.Windows.Forms.Label()
            Me.dtpDateTo = New System.Windows.Forms.DateTimePicker()
            Me.lblSearchModeHint = New System.Windows.Forms.Label()
            Me.btnExpandAll = New System.Windows.Forms.Button()
            Me.btnCollapseAll = New System.Windows.Forms.Button()
            Me.splitMain = New System.Windows.Forms.SplitContainer()
            Me.dgvLedger = New System.Windows.Forms.DataGridView()
            Me.ctxGrid = New System.Windows.Forms.ContextMenuStrip(Me.components)
            Me.mnuToggleNode = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuSep0 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuCopyCell = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCopyRow = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCopyAllVisible = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuSep1 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuOpenDev = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuOpenImport = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuOpenRaw = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuSep2 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuOpenX = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuOpenMega = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuOpenGiga = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuOpenPicolin = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuSep3 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuLaunchEditor = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuLaunchComposer = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuLaunchWorkflow = New System.Windows.Forms.ToolStripMenuItem()
            Me.pnlDetailActions = New System.Windows.Forms.Panel()
            Me.flpActionsRow1 = New System.Windows.Forms.FlowLayoutPanel()
            Me.btnOpenDev = New System.Windows.Forms.Button()
            Me.btnOpenImport = New System.Windows.Forms.Button()
            Me.btnOpenRaw = New System.Windows.Forms.Button()
            Me.btnOpenX = New System.Windows.Forms.Button()
            Me.btnCopyX = New System.Windows.Forms.Button()
            Me.btnOpenMega = New System.Windows.Forms.Button()
            Me.btnCopyMega = New System.Windows.Forms.Button()
            Me.btnOpenGiga = New System.Windows.Forms.Button()
            Me.btnCopyGiga = New System.Windows.Forms.Button()
            Me.btnOpenPicolin = New System.Windows.Forms.Button()
            Me.btnCopyPicolin = New System.Windows.Forms.Button()
            Me.flpActionsRow2 = New System.Windows.Forms.FlowLayoutPanel()
            Me.btnLaunchEditor = New System.Windows.Forms.Button()
            Me.btnLaunchComposer = New System.Windows.Forms.Button()
            Me.btnLaunchWorkflow = New System.Windows.Forms.Button()
            Me.btnCopyCell = New System.Windows.Forms.Button()
            Me.btnCopyRow = New System.Windows.Forms.Button()
            Me.btnCopyFiltered = New System.Windows.Forms.Button()
            Me.lblDetailHeader = New System.Windows.Forms.Label()
            Me.tblDetailGrids = New System.Windows.Forms.TableLayoutPanel()
            Me.dgvDetailLeft = New System.Windows.Forms.DataGridView()
            Me.dgvDetailRight = New System.Windows.Forms.DataGridView()
            Me.pnlStatus = New System.Windows.Forms.Panel()
            Me.lblStatus = New System.Windows.Forms.Label()
            Me.lblCountSummary = New System.Windows.Forms.Label()

            Me.pnlHeader.SuspendLayout()
            Me.pnlFilter.SuspendLayout()
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitMain.Panel1.SuspendLayout()
            Me.splitMain.Panel2.SuspendLayout()
            Me.splitMain.SuspendLayout()
            CType(Me.dgvLedger, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.ctxGrid.SuspendLayout()
            Me.pnlDetailActions.SuspendLayout()
            Me.flpActionsRow1.SuspendLayout()
            Me.flpActionsRow2.SuspendLayout()
            Me.tblDetailGrids.SuspendLayout()
            CType(Me.dgvDetailLeft, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(Me.dgvDetailRight, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlStatus.SuspendLayout()
            Me.SuspendLayout()

            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.pnlHeader.Controls.Add(Me.btnOpenExcelExternal)
            Me.pnlHeader.Controls.Add(Me.btnReload)
            Me.pnlHeader.Controls.Add(Me.btnSelectExcel)
            Me.pnlHeader.Controls.Add(Me.btnUseDbMode)
            Me.pnlHeader.Controls.Add(Me.btnOpenModelManager)
            Me.pnlHeader.Controls.Add(Me.lblExcelPath)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(1320, 56)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 7)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(390, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "SQLite / Excel 管理台帳 ツリービューア（横断検索・名寄せ対応）"
            '
            'lblExcelPath
            '
            Me.lblExcelPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblExcelPath.AutoEllipsis = True
            Me.lblExcelPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblExcelPath.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225)
            Me.lblExcelPath.Location = New System.Drawing.Point(15, 32)
            Me.lblExcelPath.Name = "lblExcelPath"
            Me.lblExcelPath.Size = New System.Drawing.Size(660, 18)
            Me.lblExcelPath.TabIndex = 1
            Me.lblExcelPath.Text = "参照対象: （読込中...）"
            '
            'btnOpenModelManager
            '
            Me.btnOpenModelManager.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenModelManager.BackColor = System.Drawing.Color.FromArgb(79, 70, 229)
            Me.btnOpenModelManager.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenModelManager.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOpenModelManager.ForeColor = System.Drawing.Color.White
            Me.btnOpenModelManager.Location = New System.Drawing.Point(688, 12)
            Me.btnOpenModelManager.Name = "btnOpenModelManager"
            Me.btnOpenModelManager.Size = New System.Drawing.Size(114, 32)
            Me.btnOpenModelManager.TabIndex = 2
            Me.btnOpenModelManager.Text = "モデル管理..."
            Me.btnOpenModelManager.UseVisualStyleBackColor = False
            '
            'btnUseDbMode
            '
            Me.btnUseDbMode.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnUseDbMode.BackColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.btnUseDbMode.Enabled = False
            Me.btnUseDbMode.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnUseDbMode.ForeColor = System.Drawing.Color.White
            Me.btnUseDbMode.Location = New System.Drawing.Point(808, 12)
            Me.btnUseDbMode.Name = "btnUseDbMode"
            Me.btnUseDbMode.Size = New System.Drawing.Size(108, 32)
            Me.btnUseDbMode.TabIndex = 3
            Me.btnUseDbMode.Text = "DBモード表示中"
            Me.btnUseDbMode.UseVisualStyleBackColor = False
            '
            'btnSelectExcel
            '
            Me.btnSelectExcel.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSelectExcel.BackColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.btnSelectExcel.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSelectExcel.ForeColor = System.Drawing.Color.White
            Me.btnSelectExcel.Location = New System.Drawing.Point(922, 12)
            Me.btnSelectExcel.Name = "btnSelectExcel"
            Me.btnSelectExcel.Size = New System.Drawing.Size(126, 32)
            Me.btnSelectExcel.TabIndex = 4
            Me.btnSelectExcel.Text = "別Excelを参照..."
            Me.btnSelectExcel.UseVisualStyleBackColor = False
            '
            'btnReload
            '
            Me.btnReload.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnReload.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnReload.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnReload.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnReload.ForeColor = System.Drawing.Color.White
            Me.btnReload.Location = New System.Drawing.Point(1054, 12)
            Me.btnReload.Name = "btnReload"
            Me.btnReload.Size = New System.Drawing.Size(100, 32)
            Me.btnReload.TabIndex = 5
            Me.btnReload.Text = "再読込 (F5)"
            Me.btnReload.UseVisualStyleBackColor = False
            '
            'btnOpenExcelExternal
            '
            Me.btnOpenExcelExternal.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenExcelExternal.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnOpenExcelExternal.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenExcelExternal.ForeColor = System.Drawing.Color.White
            Me.btnOpenExcelExternal.Location = New System.Drawing.Point(1160, 12)
            Me.btnOpenExcelExternal.Name = "btnOpenExcelExternal"
            Me.btnOpenExcelExternal.Size = New System.Drawing.Size(146, 32)
            Me.btnOpenExcelExternal.TabIndex = 6
            Me.btnOpenExcelExternal.Text = "閲覧用Excelを開く"
            Me.btnOpenExcelExternal.UseVisualStyleBackColor = False
            '
            'pnlFilter
            '
            Me.pnlFilter.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlFilter.Controls.Add(Me.btnCollapseAll)
            Me.pnlFilter.Controls.Add(Me.btnExpandAll)
            Me.pnlFilter.Controls.Add(Me.lblSearchModeHint)
            Me.pnlFilter.Controls.Add(Me.dtpDateTo)
            Me.pnlFilter.Controls.Add(Me.lblDateTilde)
            Me.pnlFilter.Controls.Add(Me.dtpDateFrom)
            Me.pnlFilter.Controls.Add(Me.lblDateRange)
            Me.pnlFilter.Controls.Add(Me.btnClearFilter)
            Me.pnlFilter.Controls.Add(Me.cmbLinkFilter)
            Me.pnlFilter.Controls.Add(Me.lblLinkFilter)
            Me.pnlFilter.Controls.Add(Me.cmbSent)
            Me.pnlFilter.Controls.Add(Me.lblSent)
            Me.pnlFilter.Controls.Add(Me.cmbCategory)
            Me.pnlFilter.Controls.Add(Me.lblCategory)
            Me.pnlFilter.Controls.Add(Me.cmbYear)
            Me.pnlFilter.Controls.Add(Me.lblYear)
            Me.pnlFilter.Controls.Add(Me.txtSearch)
            Me.pnlFilter.Controls.Add(Me.lblSearch)
            Me.pnlFilter.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlFilter.Location = New System.Drawing.Point(0, 56)
            Me.pnlFilter.Name = "pnlFilter"
            Me.pnlFilter.Size = New System.Drawing.Size(1320, 74)
            Me.pnlFilter.TabIndex = 1
            '
            'lblSearch
            '
            Me.lblSearch.AutoSize = True
            Me.lblSearch.Location = New System.Drawing.Point(12, 14)
            Me.lblSearch.Name = "lblSearch"
            Me.lblSearch.Size = New System.Drawing.Size(40, 15)
            Me.lblSearch.TabIndex = 0
            Me.lblSearch.Text = "検索:"
            '
            'txtSearch
            '
            Me.txtSearch.Location = New System.Drawing.Point(52, 8)
            Me.txtSearch.Name = "txtSearch"
            Me.txtSearch.PlaceholderText = "全項目・旧名義・旧@Xアカウントを横断検索（スペースAND）..."
            Me.txtSearch.Size = New System.Drawing.Size(262, 23)
            Me.txtSearch.TabIndex = 1
            '
            'lblYear
            '
            Me.lblYear.AutoSize = True
            Me.lblYear.Location = New System.Drawing.Point(322, 12)
            Me.lblYear.Name = "lblYear"
            Me.lblYear.Size = New System.Drawing.Size(28, 15)
            Me.lblYear.TabIndex = 2
            Me.lblYear.Text = "年:"
            '
            'cmbYear
            '
            Me.cmbYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbYear.Location = New System.Drawing.Point(350, 8)
            Me.cmbYear.Name = "cmbYear"
            Me.cmbYear.Size = New System.Drawing.Size(88, 23)
            Me.cmbYear.TabIndex = 3
            '
            'lblCategory
            '
            Me.lblCategory.AutoSize = True
            Me.lblCategory.Location = New System.Drawing.Point(448, 12)
            Me.lblCategory.Name = "lblCategory"
            Me.lblCategory.Size = New System.Drawing.Size(38, 15)
            Me.lblCategory.TabIndex = 4
            Me.lblCategory.Text = "区分:"
            '
            'cmbCategory
            '
            Me.cmbCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbCategory.Location = New System.Drawing.Point(488, 8)
            Me.cmbCategory.Name = "cmbCategory"
            Me.cmbCategory.Size = New System.Drawing.Size(112, 23)
            Me.cmbCategory.TabIndex = 5
            '
            'lblSent
            '
            Me.lblSent.AutoSize = True
            Me.lblSent.Location = New System.Drawing.Point(610, 12)
            Me.lblSent.Name = "lblSent"
            Me.lblSent.Size = New System.Drawing.Size(38, 15)
            Me.lblSent.TabIndex = 6
            Me.lblSent.Text = "送付:"
            '
            'cmbSent
            '
            Me.cmbSent.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbSent.Location = New System.Drawing.Point(650, 8)
            Me.cmbSent.Name = "cmbSent"
            Me.cmbSent.Size = New System.Drawing.Size(96, 23)
            Me.cmbSent.TabIndex = 7
            '
            'lblLinkFilter
            '
            Me.lblLinkFilter.AutoSize = True
            Me.lblLinkFilter.Location = New System.Drawing.Point(756, 12)
            Me.lblLinkFilter.Name = "lblLinkFilter"
            Me.lblLinkFilter.Size = New System.Drawing.Size(44, 15)
            Me.lblLinkFilter.TabIndex = 8
            Me.lblLinkFilter.Text = "リンク:"
            '
            'cmbLinkFilter
            '
            Me.cmbLinkFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbLinkFilter.Location = New System.Drawing.Point(804, 8)
            Me.cmbLinkFilter.Name = "cmbLinkFilter"
            Me.cmbLinkFilter.Size = New System.Drawing.Size(128, 23)
            Me.cmbLinkFilter.TabIndex = 9
            '
            'btnClearFilter
            '
            Me.btnClearFilter.Location = New System.Drawing.Point(940, 7)
            Me.btnClearFilter.Name = "btnClearFilter"
            Me.btnClearFilter.Size = New System.Drawing.Size(80, 26)
            Me.btnClearFilter.TabIndex = 10
            Me.btnClearFilter.Text = "条件クリア"
            Me.btnClearFilter.UseVisualStyleBackColor = True
            '
            'lblDateRange
            '
            Me.lblDateRange.AutoSize = True
            Me.lblDateRange.Location = New System.Drawing.Point(12, 44)
            Me.lblDateRange.Name = "lblDateRange"
            Me.lblDateRange.Size = New System.Drawing.Size(70, 15)
            Me.lblDateRange.TabIndex = 11
            Me.lblDateRange.Text = "撮影日期間:"
            '
            'dtpDateFrom
            '
            Me.dtpDateFrom.Checked = False
            Me.dtpDateFrom.CustomFormat = "yyyy/MM/dd"
            Me.dtpDateFrom.Format = System.Windows.Forms.DateTimePickerFormat.Custom
            Me.dtpDateFrom.Location = New System.Drawing.Point(86, 40)
            Me.dtpDateFrom.Name = "dtpDateFrom"
            Me.dtpDateFrom.ShowCheckBox = True
            Me.dtpDateFrom.Size = New System.Drawing.Size(122, 23)
            Me.dtpDateFrom.TabIndex = 12
            '
            'lblDateTilde
            '
            Me.lblDateTilde.AutoSize = True
            Me.lblDateTilde.Location = New System.Drawing.Point(213, 44)
            Me.lblDateTilde.Name = "lblDateTilde"
            Me.lblDateTilde.Size = New System.Drawing.Size(17, 15)
            Me.lblDateTilde.TabIndex = 13
            Me.lblDateTilde.Text = "〜"
            '
            'dtpDateTo
            '
            Me.dtpDateTo.Checked = False
            Me.dtpDateTo.CustomFormat = "yyyy/MM/dd"
            Me.dtpDateTo.Format = System.Windows.Forms.DateTimePickerFormat.Custom
            Me.dtpDateTo.Location = New System.Drawing.Point(234, 40)
            Me.dtpDateTo.Name = "dtpDateTo"
            Me.dtpDateTo.ShowCheckBox = True
            Me.dtpDateTo.Size = New System.Drawing.Size(122, 23)
            Me.dtpDateTo.TabIndex = 14
            '
            'lblSearchModeHint
            '
            Me.lblSearchModeHint.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSearchModeHint.AutoEllipsis = True
            Me.lblSearchModeHint.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!)
            Me.lblSearchModeHint.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105)
            Me.lblSearchModeHint.Location = New System.Drawing.Point(368, 44)
            Me.lblSearchModeHint.Name = "lblSearchModeHint"
            Me.lblSearchModeHint.Size = New System.Drawing.Size(708, 16)
            Me.lblSearchModeHint.TabIndex = 15
            Me.lblSearchModeHint.Text = "※SQLiteモードでは名寄せ済みの旧名義・旧Xアカウントでも検索ヒットします"
            '
            'btnExpandAll
            '
            Me.btnExpandAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnExpandAll.Location = New System.Drawing.Point(1086, 39)
            Me.btnExpandAll.Name = "btnExpandAll"
            Me.btnExpandAll.Size = New System.Drawing.Size(102, 26)
            Me.btnExpandAll.TabIndex = 16
            Me.btnExpandAll.Text = "すべて展開"
            Me.btnExpandAll.UseVisualStyleBackColor = True
            '
            'btnCollapseAll
            '
            Me.btnCollapseAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCollapseAll.Location = New System.Drawing.Point(1194, 39)
            Me.btnCollapseAll.Name = "btnCollapseAll"
            Me.btnCollapseAll.Size = New System.Drawing.Size(114, 26)
            Me.btnCollapseAll.TabIndex = 17
            Me.btnCollapseAll.Text = "すべて折りたたむ"
            Me.btnCollapseAll.UseVisualStyleBackColor = True
            '
            'splitMain
            '
            Me.splitMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitMain.Location = New System.Drawing.Point(0, 130)
            Me.splitMain.Name = "splitMain"
            Me.splitMain.Orientation = System.Windows.Forms.Orientation.Horizontal
            Me.splitMain.Panel1.Controls.Add(Me.dgvLedger)
            Me.splitMain.Panel1MinSize = 180
            Me.splitMain.Panel2.BackColor = System.Drawing.Color.WhiteSmoke
            Me.splitMain.Panel2.Controls.Add(Me.tblDetailGrids)
            Me.splitMain.Panel2.Controls.Add(Me.lblDetailHeader)
            Me.splitMain.Panel2.Controls.Add(Me.pnlDetailActions)
            Me.splitMain.Panel2.Padding = New System.Windows.Forms.Padding(8, 4, 8, 6)
            Me.splitMain.Panel2MinSize = 190
            Me.splitMain.Size = New System.Drawing.Size(1320, 682)
            Me.splitMain.SplitterDistance = 408
            Me.splitMain.SplitterWidth = 6
            Me.splitMain.TabIndex = 2
            '
            'dgvLedger
            '
            Me.dgvLedger.AllowUserToAddRows = False
            Me.dgvLedger.AllowUserToDeleteRows = False
            Me.dgvLedger.AllowUserToOrderColumns = False
            Me.dgvLedger.AllowUserToResizeRows = False
            Me.dgvLedger.BackgroundColor = System.Drawing.Color.White
            Me.dgvLedger.BorderStyle = System.Windows.Forms.BorderStyle.None
            Me.dgvLedger.ColumnHeadersHeight = 28
            Me.dgvLedger.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            Me.dgvLedger.ContextMenuStrip = Me.ctxGrid
            Me.dgvLedger.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvLedger.EnableHeadersVisualStyles = False
            Me.dgvLedger.Location = New System.Drawing.Point(0, 0)
            Me.dgvLedger.MultiSelect = False
            Me.dgvLedger.Name = "dgvLedger"
            Me.dgvLedger.ReadOnly = True
            Me.dgvLedger.RowHeadersVisible = False
            Me.dgvLedger.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvLedger.Size = New System.Drawing.Size(1320, 408)
            Me.dgvLedger.TabIndex = 0
            '
            'ctxGrid
            '
            Me.ctxGrid.Items.AddRange(New System.Windows.Forms.ToolStripItem() {
                Me.mnuToggleNode, Me.mnuSep0,
                Me.mnuCopyCell, Me.mnuCopyRow, Me.mnuCopyAllVisible, Me.mnuSep1,
                Me.mnuOpenDev, Me.mnuOpenImport, Me.mnuOpenRaw, Me.mnuSep2,
                Me.mnuOpenX, Me.mnuOpenMega, Me.mnuOpenGiga, Me.mnuOpenPicolin, Me.mnuSep3,
                Me.mnuLaunchEditor, Me.mnuLaunchComposer, Me.mnuLaunchWorkflow
            })
            Me.ctxGrid.Name = "ctxGrid"
            Me.ctxGrid.Size = New System.Drawing.Size(228, 342)
            Me.mnuToggleNode.Text = "このノードを展開 / 折りたたみ"
            Me.mnuCopyCell.Text = "選択セルの値をコピー"
            Me.mnuCopyRow.Text = "選択行をコピー（全23項目・TSV）"
            Me.mnuCopyAllVisible.Text = "表示中一覧をすべてコピー（TSV）"
            Me.mnuOpenDev.Text = "現像後フォルダを開く"
            Me.mnuOpenImport.Text = "取込フォルダを開く"
            Me.mnuOpenRaw.Text = "RAWフォルダを開く"
            Me.mnuOpenX.Text = "X_URL をブラウザで開く"
            Me.mnuOpenMega.Text = "MEGAリンク をブラウザで開く"
            Me.mnuOpenGiga.Text = "ギガファイル便リンク をブラウザで開く"
            Me.mnuOpenPicolin.Text = "Picolinリンク をブラウザで開く"
            Me.mnuLaunchEditor.Text = "被写体プロパティ編集を開く"
            Me.mnuLaunchComposer.Text = "送付メッセージ作成を開く"
            Me.mnuLaunchWorkflow.Text = "日次ワークフローを開く"
            '
            'pnlDetailActions
            '
            Me.pnlDetailActions.Controls.Add(Me.flpActionsRow2)
            Me.pnlDetailActions.Controls.Add(Me.flpActionsRow1)
            Me.pnlDetailActions.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlDetailActions.Location = New System.Drawing.Point(8, 4)
            Me.pnlDetailActions.Name = "pnlDetailActions"
            Me.pnlDetailActions.Size = New System.Drawing.Size(1304, 64)
            Me.pnlDetailActions.TabIndex = 0
            '
            'flpActionsRow1
            '
            Me.flpActionsRow1.Controls.Add(Me.btnOpenDev)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenImport)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenRaw)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenX)
            Me.flpActionsRow1.Controls.Add(Me.btnCopyX)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenMega)
            Me.flpActionsRow1.Controls.Add(Me.btnCopyMega)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenGiga)
            Me.flpActionsRow1.Controls.Add(Me.btnCopyGiga)
            Me.flpActionsRow1.Controls.Add(Me.btnOpenPicolin)
            Me.flpActionsRow1.Controls.Add(Me.btnCopyPicolin)
            Me.flpActionsRow1.Dock = System.Windows.Forms.DockStyle.Top
            Me.flpActionsRow1.Location = New System.Drawing.Point(0, 0)
            Me.flpActionsRow1.Name = "flpActionsRow1"
            Me.flpActionsRow1.Size = New System.Drawing.Size(1304, 32)
            Me.flpActionsRow1.TabIndex = 0
            Me.flpActionsRow1.WrapContents = False
            '
            'btnOpenDev
            '
            Me.btnOpenDev.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnOpenDev.Enabled = False
            Me.btnOpenDev.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenDev.ForeColor = System.Drawing.Color.White
            Me.btnOpenDev.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
            Me.btnOpenDev.Name = "btnOpenDev"
            Me.btnOpenDev.Size = New System.Drawing.Size(104, 26)
            Me.btnOpenDev.TabIndex = 0
            Me.btnOpenDev.Text = "現像後を開く"
            Me.btnOpenDev.UseVisualStyleBackColor = False
            '
            'btnOpenImport
            '
            Me.btnOpenImport.Enabled = False
            Me.btnOpenImport.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
            Me.btnOpenImport.Name = "btnOpenImport"
            Me.btnOpenImport.Size = New System.Drawing.Size(94, 26)
            Me.btnOpenImport.TabIndex = 1
            Me.btnOpenImport.Text = "取込を開く"
            Me.btnOpenImport.UseVisualStyleBackColor = True
            '
            'btnOpenRaw
            '
            Me.btnOpenRaw.Enabled = False
            Me.btnOpenRaw.Margin = New System.Windows.Forms.Padding(0, 2, 10, 2)
            Me.btnOpenRaw.Name = "btnOpenRaw"
            Me.btnOpenRaw.Size = New System.Drawing.Size(92, 26)
            Me.btnOpenRaw.TabIndex = 2
            Me.btnOpenRaw.Text = "RAWを開く"
            Me.btnOpenRaw.UseVisualStyleBackColor = True
            '
            'btnOpenX
            '
            Me.btnOpenX.Enabled = False
            Me.btnOpenX.Margin = New System.Windows.Forms.Padding(0, 2, 3, 2)
            Me.btnOpenX.Name = "btnOpenX"
            Me.btnOpenX.Size = New System.Drawing.Size(76, 26)
            Me.btnOpenX.TabIndex = 3
            Me.btnOpenX.Text = "Xを開く"
            Me.btnOpenX.UseVisualStyleBackColor = True
            '
            'btnCopyX
            '
            Me.btnCopyX.Enabled = False
            Me.btnCopyX.Margin = New System.Windows.Forms.Padding(0, 2, 8, 2)
            Me.btnCopyX.Name = "btnCopyX"
            Me.btnCopyX.Size = New System.Drawing.Size(74, 26)
            Me.btnCopyX.TabIndex = 4
            Me.btnCopyX.Text = "Xコピー"
            Me.btnCopyX.UseVisualStyleBackColor = True
            '
            'btnOpenMega
            '
            Me.btnOpenMega.Enabled = False
            Me.btnOpenMega.Margin = New System.Windows.Forms.Padding(0, 2, 3, 2)
            Me.btnOpenMega.Name = "btnOpenMega"
            Me.btnOpenMega.Size = New System.Drawing.Size(88, 26)
            Me.btnOpenMega.TabIndex = 5
            Me.btnOpenMega.Text = "MEGA開く"
            Me.btnOpenMega.UseVisualStyleBackColor = True
            '
            'btnCopyMega
            '
            Me.btnCopyMega.Enabled = False
            Me.btnCopyMega.Margin = New System.Windows.Forms.Padding(0, 2, 8, 2)
            Me.btnCopyMega.Name = "btnCopyMega"
            Me.btnCopyMega.Size = New System.Drawing.Size(92, 26)
            Me.btnCopyMega.TabIndex = 6
            Me.btnCopyMega.Text = "MEGAコピー"
            Me.btnCopyMega.UseVisualStyleBackColor = True
            '
            'btnOpenGiga
            '
            Me.btnOpenGiga.Enabled = False
            Me.btnOpenGiga.Margin = New System.Windows.Forms.Padding(0, 2, 3, 2)
            Me.btnOpenGiga.Name = "btnOpenGiga"
            Me.btnOpenGiga.Size = New System.Drawing.Size(102, 26)
            Me.btnOpenGiga.TabIndex = 7
            Me.btnOpenGiga.Text = "GigaFile開く"
            Me.btnOpenGiga.UseVisualStyleBackColor = True
            '
            'btnCopyGiga
            '
            Me.btnCopyGiga.Enabled = False
            Me.btnCopyGiga.Margin = New System.Windows.Forms.Padding(0, 2, 8, 2)
            Me.btnCopyGiga.Name = "btnCopyGiga"
            Me.btnCopyGiga.Size = New System.Drawing.Size(104, 26)
            Me.btnCopyGiga.TabIndex = 8
            Me.btnCopyGiga.Text = "GigaFileコピー"
            Me.btnCopyGiga.UseVisualStyleBackColor = True
            '
            'btnOpenPicolin
            '
            Me.btnOpenPicolin.Enabled = False
            Me.btnOpenPicolin.Margin = New System.Windows.Forms.Padding(0, 2, 3, 2)
            Me.btnOpenPicolin.Name = "btnOpenPicolin"
            Me.btnOpenPicolin.Size = New System.Drawing.Size(94, 26)
            Me.btnOpenPicolin.TabIndex = 9
            Me.btnOpenPicolin.Text = "Picolin開く"
            Me.btnOpenPicolin.UseVisualStyleBackColor = True
            '
            'btnCopyPicolin
            '
            Me.btnCopyPicolin.Enabled = False
            Me.btnCopyPicolin.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
            Me.btnCopyPicolin.Name = "btnCopyPicolin"
            Me.btnCopyPicolin.Size = New System.Drawing.Size(100, 26)
            Me.btnCopyPicolin.TabIndex = 10
            Me.btnCopyPicolin.Text = "Picolinコピー"
            Me.btnCopyPicolin.UseVisualStyleBackColor = True
            '
            'flpActionsRow2
            '
            Me.flpActionsRow2.Controls.Add(Me.btnLaunchEditor)
            Me.flpActionsRow2.Controls.Add(Me.btnLaunchComposer)
            Me.flpActionsRow2.Controls.Add(Me.btnLaunchWorkflow)
            Me.flpActionsRow2.Controls.Add(Me.btnCopyCell)
            Me.flpActionsRow2.Controls.Add(Me.btnCopyRow)
            Me.flpActionsRow2.Controls.Add(Me.btnCopyFiltered)
            Me.flpActionsRow2.Dock = System.Windows.Forms.DockStyle.Top
            Me.flpActionsRow2.Location = New System.Drawing.Point(0, 32)
            Me.flpActionsRow2.Name = "flpActionsRow2"
            Me.flpActionsRow2.Size = New System.Drawing.Size(1304, 32)
            Me.flpActionsRow2.TabIndex = 1
            Me.flpActionsRow2.WrapContents = False
            '
            'btnLaunchEditor
            '
            Me.btnLaunchEditor.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnLaunchEditor.Enabled = False
            Me.btnLaunchEditor.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLaunchEditor.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold)
            Me.btnLaunchEditor.ForeColor = System.Drawing.Color.White
            Me.btnLaunchEditor.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
            Me.btnLaunchEditor.Name = "btnLaunchEditor"
            Me.btnLaunchEditor.Size = New System.Drawing.Size(172, 26)
            Me.btnLaunchEditor.TabIndex = 0
            Me.btnLaunchEditor.Text = "被写体プロパティ編集"
            Me.btnLaunchEditor.UseVisualStyleBackColor = False
            '
            'btnLaunchComposer
            '
            Me.btnLaunchComposer.BackColor = System.Drawing.Color.FromArgb(14, 116, 144)
            Me.btnLaunchComposer.Enabled = False
            Me.btnLaunchComposer.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLaunchComposer.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold)
            Me.btnLaunchComposer.ForeColor = System.Drawing.Color.White
            Me.btnLaunchComposer.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
            Me.btnLaunchComposer.Name = "btnLaunchComposer"
            Me.btnLaunchComposer.Size = New System.Drawing.Size(148, 26)
            Me.btnLaunchComposer.TabIndex = 1
            Me.btnLaunchComposer.Text = "送付メッセージ作成"
            Me.btnLaunchComposer.UseVisualStyleBackColor = False
            '
            'btnLaunchWorkflow
            '
            Me.btnLaunchWorkflow.Enabled = False
            Me.btnLaunchWorkflow.Margin = New System.Windows.Forms.Padding(0, 2, 16, 2)
            Me.btnLaunchWorkflow.Name = "btnLaunchWorkflow"
            Me.btnLaunchWorkflow.Size = New System.Drawing.Size(142, 26)
            Me.btnLaunchWorkflow.TabIndex = 2
            Me.btnLaunchWorkflow.Text = "日次ワークフロー"
            Me.btnLaunchWorkflow.UseVisualStyleBackColor = True
            '
            'btnCopyCell
            '
            Me.btnCopyCell.Enabled = False
            Me.btnCopyCell.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
            Me.btnCopyCell.Name = "btnCopyCell"
            Me.btnCopyCell.Size = New System.Drawing.Size(128, 26)
            Me.btnCopyCell.TabIndex = 3
            Me.btnCopyCell.Text = "選択セルをコピー"
            Me.btnCopyCell.UseVisualStyleBackColor = True
            '
            'btnCopyRow
            '
            Me.btnCopyRow.Enabled = False
            Me.btnCopyRow.Margin = New System.Windows.Forms.Padding(0, 2, 6, 2)
            Me.btnCopyRow.Name = "btnCopyRow"
            Me.btnCopyRow.Size = New System.Drawing.Size(164, 26)
            Me.btnCopyRow.TabIndex = 4
            Me.btnCopyRow.Text = "選択行コピー (全23項目)"
            Me.btnCopyRow.UseVisualStyleBackColor = True
            '
            'btnCopyFiltered
            '
            Me.btnCopyFiltered.Margin = New System.Windows.Forms.Padding(0, 2, 4, 2)
            Me.btnCopyFiltered.Name = "btnCopyFiltered"
            Me.btnCopyFiltered.Size = New System.Drawing.Size(176, 26)
            Me.btnCopyFiltered.TabIndex = 5
            Me.btnCopyFiltered.Text = "表示中一覧をTSVコピー"
            Me.btnCopyFiltered.UseVisualStyleBackColor = True
            '
            'lblDetailHeader
            '
            Me.lblDetailHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblDetailHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblDetailHeader.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.lblDetailHeader.Location = New System.Drawing.Point(8, 68)
            Me.lblDetailHeader.Name = "lblDetailHeader"
            Me.lblDetailHeader.Size = New System.Drawing.Size(1304, 22)
            Me.lblDetailHeader.TabIndex = 1
            Me.lblDetailHeader.Text = "選択行の全23項目詳細（各項目のダブルクリックで値をコピー）"
            Me.lblDetailHeader.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'tblDetailGrids
            '
            Me.tblDetailGrids.ColumnCount = 2
            Me.tblDetailGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
            Me.tblDetailGrids.ColumnStyles.Add(New System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50.0!))
            Me.tblDetailGrids.Controls.Add(Me.dgvDetailLeft, 0, 0)
            Me.tblDetailGrids.Controls.Add(Me.dgvDetailRight, 1, 0)
            Me.tblDetailGrids.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tblDetailGrids.Location = New System.Drawing.Point(8, 90)
            Me.tblDetailGrids.Name = "tblDetailGrids"
            Me.tblDetailGrids.RowCount = 1
            Me.tblDetailGrids.RowStyles.Add(New System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100.0!))
            Me.tblDetailGrids.Size = New System.Drawing.Size(1304, 172)
            Me.tblDetailGrids.TabIndex = 2
            '
            'dgvDetailLeft
            '
            Me.dgvDetailLeft.AllowUserToAddRows = False
            Me.dgvDetailLeft.AllowUserToDeleteRows = False
            Me.dgvDetailLeft.AllowUserToResizeRows = False
            Me.dgvDetailLeft.BackgroundColor = System.Drawing.Color.White
            Me.dgvDetailLeft.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.dgvDetailLeft.ColumnHeadersVisible = False
            Me.dgvDetailLeft.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvDetailLeft.Location = New System.Drawing.Point(0, 0)
            Me.dgvDetailLeft.Margin = New System.Windows.Forms.Padding(0, 0, 4, 0)
            Me.dgvDetailLeft.MultiSelect = False
            Me.dgvDetailLeft.Name = "dgvDetailLeft"
            Me.dgvDetailLeft.ReadOnly = True
            Me.dgvDetailLeft.RowHeadersVisible = False
            Me.dgvDetailLeft.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvDetailLeft.Size = New System.Drawing.Size(648, 172)
            Me.dgvDetailLeft.TabIndex = 0
            '
            'dgvDetailRight
            '
            Me.dgvDetailRight.AllowUserToAddRows = False
            Me.dgvDetailRight.AllowUserToDeleteRows = False
            Me.dgvDetailRight.AllowUserToResizeRows = False
            Me.dgvDetailRight.BackgroundColor = System.Drawing.Color.White
            Me.dgvDetailRight.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.dgvDetailRight.ColumnHeadersVisible = False
            Me.dgvDetailRight.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvDetailRight.Location = New System.Drawing.Point(656, 0)
            Me.dgvDetailRight.Margin = New System.Windows.Forms.Padding(4, 0, 0, 0)
            Me.dgvDetailRight.MultiSelect = False
            Me.dgvDetailRight.Name = "dgvDetailRight"
            Me.dgvDetailRight.ReadOnly = True
            Me.dgvDetailRight.RowHeadersVisible = False
            Me.dgvDetailRight.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvDetailRight.Size = New System.Drawing.Size(648, 172)
            Me.dgvDetailRight.TabIndex = 1
            '
            'pnlStatus
            '
            Me.pnlStatus.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlStatus.Controls.Add(Me.lblCountSummary)
            Me.pnlStatus.Controls.Add(Me.lblStatus)
            Me.pnlStatus.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlStatus.Location = New System.Drawing.Point(0, 782)
            Me.pnlStatus.Name = "pnlStatus"
            Me.pnlStatus.Size = New System.Drawing.Size(1320, 26)
            Me.pnlStatus.TabIndex = 3
            '
            'lblStatus
            '
            Me.lblStatus.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatus.AutoEllipsis = True
            Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.lblStatus.Location = New System.Drawing.Point(10, 5)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(870, 18)
            Me.lblStatus.TabIndex = 0
            Me.lblStatus.Text = "待機中"
            '
            'lblCountSummary
            '
            Me.lblCountSummary.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCountSummary.Font = New System.Drawing.Font("Yu Gothic UI", 8.75!, System.Drawing.FontStyle.Bold)
            Me.lblCountSummary.ForeColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.lblCountSummary.Location = New System.Drawing.Point(890, 5)
            Me.lblCountSummary.Name = "lblCountSummary"
            Me.lblCountSummary.Size = New System.Drawing.Size(420, 18)
            Me.lblCountSummary.TabIndex = 1
            Me.lblCountSummary.Text = "0件"
            Me.lblCountSummary.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'LedgerViewerForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1320, 808)
            Me.Controls.Add(Me.splitMain)
            Me.Controls.Add(Me.pnlFilter)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlStatus)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.KeyPreview = True
            Me.MinimumSize = New System.Drawing.Size(1020, 620)
            Me.Name = "LedgerViewerForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools Excel管理台帳 ツリービューア"

            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlFilter.ResumeLayout(False)
            Me.pnlFilter.PerformLayout()
            Me.splitMain.Panel1.ResumeLayout(False)
            Me.splitMain.Panel2.ResumeLayout(False)
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitMain.ResumeLayout(False)
            CType(Me.dgvLedger, System.ComponentModel.ISupportInitialize).EndInit()
            Me.ctxGrid.ResumeLayout(False)
            Me.pnlDetailActions.ResumeLayout(False)
            Me.flpActionsRow1.ResumeLayout(False)
            Me.flpActionsRow2.ResumeLayout(False)
            Me.tblDetailGrids.ResumeLayout(False)
            CType(Me.dgvDetailLeft, System.ComponentModel.ISupportInitialize).EndInit()
            CType(Me.dgvDetailRight, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlStatus.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblExcelPath As System.Windows.Forms.Label
        Friend WithEvents btnOpenModelManager As System.Windows.Forms.Button
        Friend WithEvents btnUseDbMode As System.Windows.Forms.Button
        Friend WithEvents btnSelectExcel As System.Windows.Forms.Button
        Friend WithEvents btnReload As System.Windows.Forms.Button
        Friend WithEvents btnOpenExcelExternal As System.Windows.Forms.Button
        Friend WithEvents pnlFilter As System.Windows.Forms.Panel
        Friend WithEvents lblSearch As System.Windows.Forms.Label
        Friend WithEvents txtSearch As System.Windows.Forms.TextBox
        Friend WithEvents lblYear As System.Windows.Forms.Label
        Friend WithEvents cmbYear As System.Windows.Forms.ComboBox
        Friend WithEvents lblCategory As System.Windows.Forms.Label
        Friend WithEvents cmbCategory As System.Windows.Forms.ComboBox
        Friend WithEvents lblSent As System.Windows.Forms.Label
        Friend WithEvents cmbSent As System.Windows.Forms.ComboBox
        Friend WithEvents lblLinkFilter As System.Windows.Forms.Label
        Friend WithEvents cmbLinkFilter As System.Windows.Forms.ComboBox
        Friend WithEvents btnClearFilter As System.Windows.Forms.Button
        Friend WithEvents lblDateRange As System.Windows.Forms.Label
        Friend WithEvents dtpDateFrom As System.Windows.Forms.DateTimePicker
        Friend WithEvents lblDateTilde As System.Windows.Forms.Label
        Friend WithEvents dtpDateTo As System.Windows.Forms.DateTimePicker
        Friend WithEvents lblSearchModeHint As System.Windows.Forms.Label
        Friend WithEvents btnExpandAll As System.Windows.Forms.Button
        Friend WithEvents btnCollapseAll As System.Windows.Forms.Button
        Friend WithEvents splitMain As System.Windows.Forms.SplitContainer
        Friend WithEvents dgvLedger As System.Windows.Forms.DataGridView
        Friend WithEvents ctxGrid As System.Windows.Forms.ContextMenuStrip
        Friend WithEvents mnuToggleNode As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuSep0 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuCopyCell As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCopyRow As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCopyAllVisible As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuSep1 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuOpenDev As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuOpenImport As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuOpenRaw As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuSep2 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuOpenX As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuOpenMega As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuOpenGiga As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuOpenPicolin As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuSep3 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuLaunchEditor As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuLaunchComposer As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuLaunchWorkflow As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents pnlDetailActions As System.Windows.Forms.Panel
        Friend WithEvents flpActionsRow1 As System.Windows.Forms.FlowLayoutPanel
        Friend WithEvents btnOpenDev As System.Windows.Forms.Button
        Friend WithEvents btnOpenImport As System.Windows.Forms.Button
        Friend WithEvents btnOpenRaw As System.Windows.Forms.Button
        Friend WithEvents btnOpenX As System.Windows.Forms.Button
        Friend WithEvents btnCopyX As System.Windows.Forms.Button
        Friend WithEvents btnOpenMega As System.Windows.Forms.Button
        Friend WithEvents btnCopyMega As System.Windows.Forms.Button
        Friend WithEvents btnOpenGiga As System.Windows.Forms.Button
        Friend WithEvents btnCopyGiga As System.Windows.Forms.Button
        Friend WithEvents btnOpenPicolin As System.Windows.Forms.Button
        Friend WithEvents btnCopyPicolin As System.Windows.Forms.Button
        Friend WithEvents flpActionsRow2 As System.Windows.Forms.FlowLayoutPanel
        Friend WithEvents btnLaunchEditor As System.Windows.Forms.Button
        Friend WithEvents btnLaunchComposer As System.Windows.Forms.Button
        Friend WithEvents btnLaunchWorkflow As System.Windows.Forms.Button
        Friend WithEvents btnCopyCell As System.Windows.Forms.Button
        Friend WithEvents btnCopyRow As System.Windows.Forms.Button
        Friend WithEvents btnCopyFiltered As System.Windows.Forms.Button
        Friend WithEvents lblDetailHeader As System.Windows.Forms.Label
        Friend WithEvents tblDetailGrids As System.Windows.Forms.TableLayoutPanel
        Friend WithEvents dgvDetailLeft As System.Windows.Forms.DataGridView
        Friend WithEvents dgvDetailRight As System.Windows.Forms.DataGridView
        Friend WithEvents pnlStatus As System.Windows.Forms.Panel
        Friend WithEvents lblStatus As System.Windows.Forms.Label
        Friend WithEvents lblCountSummary As System.Windows.Forms.Label
    End Class

End Namespace
