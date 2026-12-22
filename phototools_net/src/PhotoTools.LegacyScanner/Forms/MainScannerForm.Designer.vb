Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class MainScannerForm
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
            Me.pnlToolbar = New System.Windows.Forms.Panel()
            Me.btnStartScan = New System.Windows.Forms.Button()
            Me.btnCancelWork = New System.Windows.Forms.Button()
            Me.btnFetchAllOnlineNames = New System.Windows.Forms.Button()
            Me.btnOpenDecisionWizard = New System.Windows.Forms.Button()
            Me.btnOpenApplyDialog = New System.Windows.Forms.Button()
            Me.btnExportCsv = New System.Windows.Forms.Button()
            Me.btnSaveSession = New System.Windows.Forms.Button()
            Me.lblOcrStatus = New System.Windows.Forms.Label()
            Me.pnlOptions = New System.Windows.Forms.Panel()
            Me.chkRootImp1 = New System.Windows.Forms.CheckBox()
            Me.chkRootImp2 = New System.Windows.Forms.CheckBox()
            Me.chkRootImpArc = New System.Windows.Forms.CheckBox()
            Me.chkRootDev = New System.Windows.Forms.CheckBox()
            Me.chkRootDevArc = New System.Windows.Forms.CheckBox()
            Me.chkRootRaw1 = New System.Windows.Forms.CheckBox()
            Me.chkRootRaw2 = New System.Windows.Forms.CheckBox()
            Me.chkRootRawArc = New System.Windows.Forms.CheckBox()
            Me.lblDepth = New System.Windows.Forms.Label()
            Me.cboScanDepth = New System.Windows.Forms.ComboBox()
            Me.lblSensitivity = New System.Windows.Forms.Label()
            Me.nudSensitivity = New System.Windows.Forms.NumericUpDown()
            Me.lblDateRange = New System.Windows.Forms.Label()
            Me.txtDateFrom = New System.Windows.Forms.TextBox()
            Me.txtDateTo = New System.Windows.Forms.TextBox()
            Me.chkOnlyMissingDb = New System.Windows.Forms.CheckBox()
            Me.chkOnlyUnresolved = New System.Windows.Forms.CheckBox()
            Me.chkScanImages = New System.Windows.Forms.CheckBox()
            Me.chkAutoFetchOnline = New System.Windows.Forms.CheckBox()
            Me.chkIncludePhotoInfo = New System.Windows.Forms.CheckBox()
            Me.lblSearch = New System.Windows.Forms.Label()
            Me.txtSearch = New System.Windows.Forms.TextBox()
            Me.btnClearSearch = New System.Windows.Forms.Button()
            Me.splitMain = New System.Windows.Forms.SplitContainer()
            Me.tabMain = New System.Windows.Forms.TabControl()
            Me.tpFolders = New System.Windows.Forms.TabPage()
            Me.lvFolders = New System.Windows.Forms.ListView()
            Me.colFKey = New System.Windows.Forms.ColumnHeader()
            Me.colFStatus = New System.Windows.Forms.ColumnHeader()
            Me.colFDb = New System.Windows.Forms.ColumnHeader()
            Me.colFHandles = New System.Windows.Forms.ColumnHeader()
            Me.colFNames = New System.Windows.Forms.ColumnHeader()
            Me.colFSources = New System.Windows.Forms.ColumnHeader()
            Me.colFUnreadable = New System.Windows.Forms.ColumnHeader()
            Me.colFReason = New System.Windows.Forms.ColumnHeader()
            Me.tpNonPhotos = New System.Windows.Forms.TabPage()
            Me.lvNonPhotos = New System.Windows.Forms.ListView()
            Me.colNpName = New System.Windows.Forms.ColumnHeader()
            Me.colNpExt = New System.Windows.Forms.ColumnHeader()
            Me.colNpStatus = New System.Windows.Forms.ColumnHeader()
            Me.colNpRoot = New System.Windows.Forms.ColumnHeader()
            Me.colNpFolder = New System.Windows.Forms.ColumnHeader()
            Me.colNpHandles = New System.Windows.Forms.ColumnHeader()
            Me.colNpSnippet = New System.Windows.Forms.ColumnHeader()
            Me.tpImages = New System.Windows.Forms.TabPage()
            Me.pnlImgBar = New System.Windows.Forms.Panel()
            Me.chkOnlyUnreadableImages = New System.Windows.Forms.CheckBox()
            Me.cboBatchReOcrPreset = New System.Windows.Forms.ComboBox()
            Me.btnBatchReOcrUnreadable = New System.Windows.Forms.Button()
            Me.lvImages = New System.Windows.Forms.ListView()
            Me.colImgStatus = New System.Windows.Forms.ColumnHeader()
            Me.colImgKind = New System.Windows.Forms.ColumnHeader()
            Me.colImgScore = New System.Windows.Forms.ColumnHeader()
            Me.colImgFile = New System.Windows.Forms.ColumnHeader()
            Me.colImgFolder = New System.Windows.Forms.ColumnHeader()
            Me.colImgHandles = New System.Windows.Forms.ColumnHeader()
            Me.colImgPresets = New System.Windows.Forms.ColumnHeader()
            Me.colImgNote = New System.Windows.Forms.ColumnHeader()
            Me.tpDecisions = New System.Windows.Forms.TabPage()
            Me.lvDecisions = New System.Windows.Forms.ListView()
            Me.colDecKind = New System.Windows.Forms.ColumnHeader()
            Me.colDecTarget = New System.Windows.Forms.ColumnHeader()
            Me.colDecReason = New System.Windows.Forms.ColumnHeader()
            Me.colDecHint = New System.Windows.Forms.ColumnHeader()
            Me.lblInspectorHeader = New System.Windows.Forms.Label()
            Me.picInspector = New System.Windows.Forms.PictureBox()
            Me.pnlImgTools = New System.Windows.Forms.Panel()
            Me.btnRotLeft = New System.Windows.Forms.Button()
            Me.btnRotRight = New System.Windows.Forms.Button()
            Me.chkInvertPreview = New System.Windows.Forms.CheckBox()
            Me.btnOpenSelFile = New System.Windows.Forms.Button()
            Me.btnOpenSelFolder = New System.Windows.Forms.Button()
            Me.pnlReOcrTools = New System.Windows.Forms.Panel()
            Me.cboSingleOcrPreset = New System.Windows.Forms.ComboBox()
            Me.btnRunSingleReOcr = New System.Windows.Forms.Button()
            Me.btnExcludeSelected = New System.Windows.Forms.Button()
            Me.txtInspectorDetail = New System.Windows.Forms.TextBox()
            Me.grpQuickEdit = New System.Windows.Forms.GroupBox()
            Me.lblEditHandle = New System.Windows.Forms.Label()
            Me.txtEditHandle = New System.Windows.Forms.TextBox()
            Me.btnSingleOnlineName = New System.Windows.Forms.Button()
            Me.lblEditName = New System.Windows.Forms.Label()
            Me.txtEditName = New System.Windows.Forms.TextBox()
            Me.btnAssignToFolder = New System.Windows.Forms.Button()
            Me.btnOpenXProfile = New System.Windows.Forms.Button()
            Me.btnIgnoreHandle = New System.Windows.Forms.Button()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.pbScan = New System.Windows.Forms.ProgressBar()
            Me.lblProgress = New System.Windows.Forms.Label()
            Me.txtMainLog = New System.Windows.Forms.TextBox()
            Me.pnlToolbar.SuspendLayout()
            Me.pnlOptions.SuspendLayout()
            CType(Me.nudSensitivity, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitMain.Panel1.SuspendLayout()
            Me.splitMain.Panel2.SuspendLayout()
            Me.splitMain.SuspendLayout()
            Me.tabMain.SuspendLayout()
            Me.tpFolders.SuspendLayout()
            Me.tpNonPhotos.SuspendLayout()
            Me.tpImages.SuspendLayout()
            Me.pnlImgBar.SuspendLayout()
            Me.tpDecisions.SuspendLayout()
            CType(Me.picInspector, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlImgTools.SuspendLayout()
            Me.pnlReOcrTools.SuspendLayout()
            Me.grpQuickEdit.SuspendLayout()
            Me.pnlBottom.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlToolbar
            '
            Me.pnlToolbar.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.pnlToolbar.Controls.Add(Me.lblOcrStatus)
            Me.pnlToolbar.Controls.Add(Me.btnSaveSession)
            Me.pnlToolbar.Controls.Add(Me.btnExportCsv)
            Me.pnlToolbar.Controls.Add(Me.btnOpenApplyDialog)
            Me.pnlToolbar.Controls.Add(Me.btnOpenDecisionWizard)
            Me.pnlToolbar.Controls.Add(Me.btnFetchAllOnlineNames)
            Me.pnlToolbar.Controls.Add(Me.btnCancelWork)
            Me.pnlToolbar.Controls.Add(Me.btnStartScan)
            Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlToolbar.Location = New System.Drawing.Point(0, 0)
            Me.pnlToolbar.Name = "pnlToolbar"
            Me.pnlToolbar.Size = New System.Drawing.Size(1340, 72)
            Me.pnlToolbar.TabIndex = 0
            '
            'btnStartScan
            '
            Me.btnStartScan.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnStartScan.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnStartScan.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnStartScan.ForeColor = System.Drawing.Color.White
            Me.btnStartScan.Location = New System.Drawing.Point(12, 8)
            Me.btnStartScan.Name = "btnStartScan"
            Me.btnStartScan.Size = New System.Drawing.Size(144, 34)
            Me.btnStartScan.TabIndex = 0
            Me.btnStartScan.Text = "全ルートスキャン開始"
            Me.btnStartScan.UseVisualStyleBackColor = False
            '
            'btnCancelWork
            '
            Me.btnCancelWork.BackColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.btnCancelWork.Enabled = False
            Me.btnCancelWork.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCancelWork.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnCancelWork.ForeColor = System.Drawing.Color.White
            Me.btnCancelWork.Location = New System.Drawing.Point(164, 8)
            Me.btnCancelWork.Name = "btnCancelWork"
            Me.btnCancelWork.Size = New System.Drawing.Size(80, 34)
            Me.btnCancelWork.TabIndex = 1
            Me.btnCancelWork.Text = "中断"
            Me.btnCancelWork.UseVisualStyleBackColor = False
            '
            'btnFetchAllOnlineNames
            '
            Me.btnFetchAllOnlineNames.BackColor = System.Drawing.Color.FromArgb(3, 105, 161)
            Me.btnFetchAllOnlineNames.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnFetchAllOnlineNames.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnFetchAllOnlineNames.ForeColor = System.Drawing.Color.White
            Me.btnFetchAllOnlineNames.Location = New System.Drawing.Point(254, 8)
            Me.btnFetchAllOnlineNames.Name = "btnFetchAllOnlineNames"
            Me.btnFetchAllOnlineNames.Size = New System.Drawing.Size(172, 34)
            Me.btnFetchAllOnlineNames.TabIndex = 2
            Me.btnFetchAllOnlineNames.Text = "X名前をオンライン一括取得"
            Me.btnFetchAllOnlineNames.UseVisualStyleBackColor = False
            '
            'btnOpenDecisionWizard
            '
            Me.btnOpenDecisionWizard.BackColor = System.Drawing.Color.FromArgb(217, 119, 6)
            Me.btnOpenDecisionWizard.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenDecisionWizard.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOpenDecisionWizard.ForeColor = System.Drawing.Color.White
            Me.btnOpenDecisionWizard.Location = New System.Drawing.Point(436, 8)
            Me.btnOpenDecisionWizard.Name = "btnOpenDecisionWizard"
            Me.btnOpenDecisionWizard.Size = New System.Drawing.Size(176, 34)
            Me.btnOpenDecisionWizard.TabIndex = 3
            Me.btnOpenDecisionWizard.Text = "要判断を対話処理 (0件)"
            Me.btnOpenDecisionWizard.UseVisualStyleBackColor = False
            '
            'btnOpenApplyDialog
            '
            Me.btnOpenApplyDialog.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnOpenApplyDialog.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenApplyDialog.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOpenApplyDialog.ForeColor = System.Drawing.Color.White
            Me.btnOpenApplyDialog.Location = New System.Drawing.Point(622, 8)
            Me.btnOpenApplyDialog.Name = "btnOpenApplyDialog"
            Me.btnOpenApplyDialog.Size = New System.Drawing.Size(212, 34)
            Me.btnOpenApplyDialog.TabIndex = 4
            Me.btnOpenApplyDialog.Text = "DB・写真情報.txtへ反映 (0件)"
            Me.btnOpenApplyDialog.UseVisualStyleBackColor = False
            '
            'btnExportCsv
            '
            Me.btnExportCsv.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnExportCsv.Location = New System.Drawing.Point(1110, 10)
            Me.btnExportCsv.Name = "btnExportCsv"
            Me.btnExportCsv.Size = New System.Drawing.Size(102, 30)
            Me.btnExportCsv.TabIndex = 5
            Me.btnExportCsv.Text = "CSVリスト出力"
            Me.btnExportCsv.UseVisualStyleBackColor = True
            '
            'btnSaveSession
            '
            Me.btnSaveSession.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSaveSession.Location = New System.Drawing.Point(1220, 10)
            Me.btnSaveSession.Name = "btnSaveSession"
            Me.btnSaveSession.Size = New System.Drawing.Size(108, 30)
            Me.btnSaveSession.TabIndex = 6
            Me.btnSaveSession.Text = "作業状況を保存"
            Me.btnSaveSession.UseVisualStyleBackColor = True
            '
            'lblOcrStatus
            '
            Me.lblOcrStatus.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblOcrStatus.AutoEllipsis = True
            Me.lblOcrStatus.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225)
            Me.lblOcrStatus.Location = New System.Drawing.Point(12, 47)
            Me.lblOcrStatus.Name = "lblOcrStatus"
            Me.lblOcrStatus.Size = New System.Drawing.Size(1316, 20)
            Me.lblOcrStatus.TabIndex = 7
            Me.lblOcrStatus.Text = "Windows OCR 診断中..."
            '
            'pnlOptions
            '
            Me.pnlOptions.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlOptions.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlOptions.Controls.Add(Me.btnClearSearch)
            Me.pnlOptions.Controls.Add(Me.txtSearch)
            Me.pnlOptions.Controls.Add(Me.lblSearch)
            Me.pnlOptions.Controls.Add(Me.chkIncludePhotoInfo)
            Me.pnlOptions.Controls.Add(Me.chkAutoFetchOnline)
            Me.pnlOptions.Controls.Add(Me.chkScanImages)
            Me.pnlOptions.Controls.Add(Me.chkOnlyUnresolved)
            Me.pnlOptions.Controls.Add(Me.chkOnlyMissingDb)
            Me.pnlOptions.Controls.Add(Me.txtDateTo)
            Me.pnlOptions.Controls.Add(Me.txtDateFrom)
            Me.pnlOptions.Controls.Add(Me.lblDateRange)
            Me.pnlOptions.Controls.Add(Me.nudSensitivity)
            Me.pnlOptions.Controls.Add(Me.lblSensitivity)
            Me.pnlOptions.Controls.Add(Me.cboScanDepth)
            Me.pnlOptions.Controls.Add(Me.lblDepth)
            Me.pnlOptions.Controls.Add(Me.chkRootRawArc)
            Me.pnlOptions.Controls.Add(Me.chkRootRaw2)
            Me.pnlOptions.Controls.Add(Me.chkRootRaw1)
            Me.pnlOptions.Controls.Add(Me.chkRootDevArc)
            Me.pnlOptions.Controls.Add(Me.chkRootDev)
            Me.pnlOptions.Controls.Add(Me.chkRootImpArc)
            Me.pnlOptions.Controls.Add(Me.chkRootImp2)
            Me.pnlOptions.Controls.Add(Me.chkRootImp1)
            Me.pnlOptions.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlOptions.Location = New System.Drawing.Point(0, 72)
            Me.pnlOptions.Name = "pnlOptions"
            Me.pnlOptions.Size = New System.Drawing.Size(1340, 96)
            Me.pnlOptions.TabIndex = 1
            '
            'chkRootImp1
            '
            Me.chkRootImp1.AutoSize = True
            Me.chkRootImp1.Checked = True
            Me.chkRootImp1.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootImp1.Location = New System.Drawing.Point(12, 8)
            Me.chkRootImp1.Name = "chkRootImp1"
            Me.chkRootImp1.Size = New System.Drawing.Size(66, 19)
            Me.chkRootImp1.TabIndex = 0
            Me.chkRootImp1.Text = "取込後1"
            Me.chkRootImp1.UseVisualStyleBackColor = True
            '
            'chkRootImp2
            '
            Me.chkRootImp2.AutoSize = True
            Me.chkRootImp2.Checked = True
            Me.chkRootImp2.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootImp2.Location = New System.Drawing.Point(84, 8)
            Me.chkRootImp2.Name = "chkRootImp2"
            Me.chkRootImp2.Size = New System.Drawing.Size(66, 19)
            Me.chkRootImp2.TabIndex = 1
            Me.chkRootImp2.Text = "取込後2"
            Me.chkRootImp2.UseVisualStyleBackColor = True
            '
            'chkRootImpArc
            '
            Me.chkRootImpArc.AutoSize = True
            Me.chkRootImpArc.Checked = True
            Me.chkRootImpArc.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootImpArc.Location = New System.Drawing.Point(156, 8)
            Me.chkRootImpArc.Name = "chkRootImpArc"
            Me.chkRootImpArc.Size = New System.Drawing.Size(116, 19)
            Me.chkRootImpArc.TabIndex = 2
            Me.chkRootImpArc.Text = "取込後アーカイブ"
            Me.chkRootImpArc.UseVisualStyleBackColor = True
            '
            'chkRootDev
            '
            Me.chkRootDev.AutoSize = True
            Me.chkRootDev.Checked = True
            Me.chkRootDev.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootDev.Location = New System.Drawing.Point(280, 8)
            Me.chkRootDev.Name = "chkRootDev"
            Me.chkRootDev.Size = New System.Drawing.Size(60, 19)
            Me.chkRootDev.TabIndex = 3
            Me.chkRootDev.Text = "現像後"
            Me.chkRootDev.UseVisualStyleBackColor = True
            '
            'chkRootDevArc
            '
            Me.chkRootDevArc.AutoSize = True
            Me.chkRootDevArc.Checked = True
            Me.chkRootDevArc.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootDevArc.Location = New System.Drawing.Point(346, 8)
            Me.chkRootDevArc.Name = "chkRootDevArc"
            Me.chkRootDevArc.Size = New System.Drawing.Size(116, 19)
            Me.chkRootDevArc.TabIndex = 4
            Me.chkRootDevArc.Text = "現像後アーカイブ"
            Me.chkRootDevArc.UseVisualStyleBackColor = True
            '
            'chkRootRaw1
            '
            Me.chkRootRaw1.AutoSize = True
            Me.chkRootRaw1.Checked = True
            Me.chkRootRaw1.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootRaw1.Location = New System.Drawing.Point(470, 8)
            Me.chkRootRaw1.Name = "chkRootRaw1"
            Me.chkRootRaw1.Size = New System.Drawing.Size(58, 19)
            Me.chkRootRaw1.TabIndex = 5
            Me.chkRootRaw1.Text = "RAW1"
            Me.chkRootRaw1.UseVisualStyleBackColor = True
            '
            'chkRootRaw2
            '
            Me.chkRootRaw2.AutoSize = True
            Me.chkRootRaw2.Checked = True
            Me.chkRootRaw2.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootRaw2.Location = New System.Drawing.Point(534, 8)
            Me.chkRootRaw2.Name = "chkRootRaw2"
            Me.chkRootRaw2.Size = New System.Drawing.Size(58, 19)
            Me.chkRootRaw2.TabIndex = 6
            Me.chkRootRaw2.Text = "RAW2"
            Me.chkRootRaw2.UseVisualStyleBackColor = True
            '
            'chkRootRawArc
            '
            Me.chkRootRawArc.AutoSize = True
            Me.chkRootRawArc.Checked = True
            Me.chkRootRawArc.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkRootRawArc.Location = New System.Drawing.Point(598, 8)
            Me.chkRootRawArc.Name = "chkRootRawArc"
            Me.chkRootRawArc.Size = New System.Drawing.Size(110, 19)
            Me.chkRootRawArc.TabIndex = 7
            Me.chkRootRawArc.Text = "RAWアーカイブ"
            Me.chkRootRawArc.UseVisualStyleBackColor = True
            '
            'lblDepth
            '
            Me.lblDepth.AutoSize = True
            Me.lblDepth.Location = New System.Drawing.Point(12, 39)
            Me.lblDepth.Name = "lblDepth"
            Me.lblDepth.Size = New System.Drawing.Size(62, 15)
            Me.lblDepth.TabIndex = 8
            Me.lblDepth.Text = "解析モード:"
            '
            'cboScanDepth
            '
            Me.cboScanDepth.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cboScanDepth.Location = New System.Drawing.Point(78, 35)
            Me.cboScanDepth.Name = "cboScanDepth"
            Me.cboScanDepth.Size = New System.Drawing.Size(218, 23)
            Me.cboScanDepth.TabIndex = 9
            '
            'lblSensitivity
            '
            Me.lblSensitivity.AutoSize = True
            Me.lblSensitivity.Location = New System.Drawing.Point(306, 39)
            Me.lblSensitivity.Name = "lblSensitivity"
            Me.lblSensitivity.Size = New System.Drawing.Size(80, 15)
            Me.lblSensitivity.TabIndex = 10
            Me.lblSensitivity.Text = "画像抽出感度:"
            '
            'nudSensitivity
            '
            Me.nudSensitivity.Increment = New Decimal(New Integer() {5, 0, 0, 0})
            Me.nudSensitivity.Location = New System.Drawing.Point(390, 36)
            Me.nudSensitivity.Name = "nudSensitivity"
            Me.nudSensitivity.Size = New System.Drawing.Size(56, 23)
            Me.nudSensitivity.TabIndex = 11
            Me.nudSensitivity.Value = New Decimal(New Integer() {55, 0, 0, 0})
            '
            'lblDateRange
            '
            Me.lblDateRange.AutoSize = True
            Me.lblDateRange.Location = New System.Drawing.Point(458, 39)
            Me.lblDateRange.Name = "lblDateRange"
            Me.lblDateRange.Size = New System.Drawing.Size(60, 15)
            Me.lblDateRange.TabIndex = 12
            Me.lblDateRange.Text = "日付絞り:"
            '
            'txtDateFrom
            '
            Me.txtDateFrom.Location = New System.Drawing.Point(520, 36)
            Me.txtDateFrom.Name = "txtDateFrom"
            Me.txtDateFrom.PlaceholderText = "2020_01_01"
            Me.txtDateFrom.Size = New System.Drawing.Size(88, 23)
            Me.txtDateFrom.TabIndex = 13
            '
            'txtDateTo
            '
            Me.txtDateTo.Location = New System.Drawing.Point(616, 36)
            Me.txtDateTo.Name = "txtDateTo"
            Me.txtDateTo.PlaceholderText = "2026_12_31"
            Me.txtDateTo.Size = New System.Drawing.Size(88, 23)
            Me.txtDateTo.TabIndex = 14
            '
            'chkOnlyMissingDb
            '
            Me.chkOnlyMissingDb.AutoSize = True
            Me.chkOnlyMissingDb.Location = New System.Drawing.Point(12, 68)
            Me.chkOnlyMissingDb.Name = "chkOnlyMissingDb"
            Me.chkOnlyMissingDb.Size = New System.Drawing.Size(156, 19)
            Me.chkOnlyMissingDb.TabIndex = 15
            Me.chkOnlyMissingDb.Text = "DB未登録フォルダのみ対象"
            Me.chkOnlyMissingDb.UseVisualStyleBackColor = True
            '
            'chkOnlyUnresolved
            '
            Me.chkOnlyUnresolved.AutoSize = True
            Me.chkOnlyUnresolved.Location = New System.Drawing.Point(176, 68)
            Me.chkOnlyUnresolved.Name = "chkOnlyUnresolved"
            Me.chkOnlyUnresolved.Size = New System.Drawing.Size(154, 19)
            Me.chkOnlyUnresolved.TabIndex = 16
            Me.chkOnlyUnresolved.Text = "未解決フォルダのみ再試行"
            Me.chkOnlyUnresolved.UseVisualStyleBackColor = True
            '
            'chkScanImages
            '
            Me.chkScanImages.AutoSize = True
            Me.chkScanImages.Checked = True
            Me.chkScanImages.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkScanImages.Location = New System.Drawing.Point(338, 68)
            Me.chkScanImages.Name = "chkScanImages"
            Me.chkScanImages.Size = New System.Drawing.Size(218, 19)
            Me.chkScanImages.TabIndex = 17
            Me.chkScanImages.Text = "写真(スマホ/名刺/スケッチ/QR)も解析"
            Me.chkScanImages.UseVisualStyleBackColor = True
            '
            'chkAutoFetchOnline
            '
            Me.chkAutoFetchOnline.AutoSize = True
            Me.chkAutoFetchOnline.Checked = True
            Me.chkAutoFetchOnline.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkAutoFetchOnline.Location = New System.Drawing.Point(564, 68)
            Me.chkAutoFetchOnline.Name = "chkAutoFetchOnline"
            Me.chkAutoFetchOnline.Size = New System.Drawing.Size(204, 19)
            Me.chkAutoFetchOnline.TabIndex = 18
            Me.chkAutoFetchOnline.Text = "スキャン後にX名前をオンライン取得"
            Me.chkAutoFetchOnline.UseVisualStyleBackColor = True
            '
            'chkIncludePhotoInfo
            '
            Me.chkIncludePhotoInfo.AutoSize = True
            Me.chkIncludePhotoInfo.Location = New System.Drawing.Point(776, 68)
            Me.chkIncludePhotoInfo.Name = "chkIncludePhotoInfo"
            Me.chkIncludePhotoInfo.Size = New System.Drawing.Size(196, 19)
            Me.chkIncludePhotoInfo.TabIndex = 19
            Me.chkIncludePhotoInfo.Text = "写真情報.txt も非写真一覧に含める"
            Me.chkIncludePhotoInfo.UseVisualStyleBackColor = True
            '
            'lblSearch
            '
            Me.lblSearch.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSearch.AutoSize = True
            Me.lblSearch.Location = New System.Drawing.Point(976, 39)
            Me.lblSearch.Name = "lblSearch"
            Me.lblSearch.Size = New System.Drawing.Size(58, 15)
            Me.lblSearch.TabIndex = 20
            Me.lblSearch.Text = "一覧検索:"
            '
            'txtSearch
            '
            Me.txtSearch.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtSearch.Location = New System.Drawing.Point(1038, 36)
            Me.txtSearch.Name = "txtSearch"
            Me.txtSearch.PlaceholderText = "日付 / フォルダ / @ID / 名前..."
            Me.txtSearch.Size = New System.Drawing.Size(222, 23)
            Me.txtSearch.TabIndex = 21
            '
            'btnClearSearch
            '
            Me.btnClearSearch.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClearSearch.Location = New System.Drawing.Point(1266, 35)
            Me.btnClearSearch.Name = "btnClearSearch"
            Me.btnClearSearch.Size = New System.Drawing.Size(60, 25)
            Me.btnClearSearch.TabIndex = 22
            Me.btnClearSearch.Text = "クリア"
            Me.btnClearSearch.UseVisualStyleBackColor = True
            '
            'splitMain
            '
            Me.splitMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitMain.Location = New System.Drawing.Point(0, 168)
            Me.splitMain.Name = "splitMain"
            Me.splitMain.Panel1.Controls.Add(Me.tabMain)
            Me.splitMain.Panel2.Controls.Add(Me.txtInspectorDetail)
            Me.splitMain.Panel2.Controls.Add(Me.pnlReOcrTools)
            Me.splitMain.Panel2.Controls.Add(Me.pnlImgTools)
            Me.splitMain.Panel2.Controls.Add(Me.picInspector)
            Me.splitMain.Panel2.Controls.Add(Me.lblInspectorHeader)
            Me.splitMain.Panel2.Controls.Add(Me.grpQuickEdit)
            Me.splitMain.Size = New System.Drawing.Size(1340, 500)
            Me.splitMain.SplitterDistance = 850
            Me.splitMain.TabIndex = 2
            '
            'tabMain
            '
            Me.tabMain.Controls.Add(Me.tpFolders)
            Me.tabMain.Controls.Add(Me.tpNonPhotos)
            Me.tabMain.Controls.Add(Me.tpImages)
            Me.tabMain.Controls.Add(Me.tpDecisions)
            Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tabMain.Location = New System.Drawing.Point(0, 0)
            Me.tabMain.Name = "tabMain"
            Me.tabMain.SelectedIndex = 0
            Me.tabMain.Size = New System.Drawing.Size(850, 500)
            Me.tabMain.TabIndex = 0
            '
            'tpFolders
            '
            Me.tpFolders.Controls.Add(Me.lvFolders)
            Me.tpFolders.Location = New System.Drawing.Point(4, 24)
            Me.tpFolders.Name = "tpFolders"
            Me.tpFolders.Size = New System.Drawing.Size(842, 472)
            Me.tpFolders.TabIndex = 0
            Me.tpFolders.Text = "① フォルダ別候補 (0)"
            Me.tpFolders.UseVisualStyleBackColor = True
            '
            'lvFolders
            '
            Me.lvFolders.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFKey, Me.colFStatus, Me.colFDb, Me.colFHandles, Me.colFNames, Me.colFSources, Me.colFUnreadable, Me.colFReason})
            Me.lvFolders.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvFolders.FullRowSelect = True
            Me.lvFolders.GridLines = True
            Me.lvFolders.HideSelection = False
            Me.lvFolders.Location = New System.Drawing.Point(0, 0)
            Me.lvFolders.Name = "lvFolders"
            Me.lvFolders.Size = New System.Drawing.Size(842, 472)
            Me.lvFolders.TabIndex = 0
            Me.lvFolders.UseCompatibleStateImageBehavior = False
            Me.lvFolders.View = System.Windows.Forms.View.Details
            '
            'colFKey
            '
            Me.colFKey.Text = "論理フォルダキー"
            Me.colFKey.Width = 175
            '
            'colFStatus
            '
            Me.colFStatus.Text = "状態"
            Me.colFStatus.Width = 92
            '
            'colFDb
            '
            Me.colFDb.Text = "既存DB"
            Me.colFDb.Width = 110
            '
            'colFHandles
            '
            Me.colFHandles.Text = "抽出Xアカウント"
            Me.colFHandles.Width = 135
            '
            'colFNames
            '
            Me.colFNames.Text = "表示名(オンライン/DB)"
            Me.colFNames.Width = 140
            '
            'colFSources
            '
            Me.colFSources.Text = "発見元"
            Me.colFSources.Width = 120
            '
            'colFUnreadable
            '
            Me.colFUnreadable.Text = "読取不可画像"
            Me.colFUnreadable.Width = 82
            '
            'colFReason
            '
            Me.colFReason.Text = "詳細・要判断理由"
            Me.colFReason.Width = 220
            '
            'tpNonPhotos
            '
            Me.tpNonPhotos.Controls.Add(Me.lvNonPhotos)
            Me.tpNonPhotos.Location = New System.Drawing.Point(4, 24)
            Me.tpNonPhotos.Name = "tpNonPhotos"
            Me.tpNonPhotos.Size = New System.Drawing.Size(842, 472)
            Me.tpNonPhotos.TabIndex = 1
            Me.tpNonPhotos.Text = "② 非写真ファイル全件 (0)"
            Me.tpNonPhotos.UseVisualStyleBackColor = True
            '
            'lvNonPhotos
            '
            Me.lvNonPhotos.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colNpName, Me.colNpExt, Me.colNpStatus, Me.colNpRoot, Me.colNpFolder, Me.colNpHandles, Me.colNpSnippet})
            Me.lvNonPhotos.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvNonPhotos.FullRowSelect = True
            Me.lvNonPhotos.GridLines = True
            Me.lvNonPhotos.HideSelection = False
            Me.lvNonPhotos.Location = New System.Drawing.Point(0, 0)
            Me.lvNonPhotos.Name = "lvNonPhotos"
            Me.lvNonPhotos.Size = New System.Drawing.Size(842, 472)
            Me.lvNonPhotos.TabIndex = 0
            Me.lvNonPhotos.UseCompatibleStateImageBehavior = False
            Me.lvNonPhotos.View = System.Windows.Forms.View.Details
            '
            'colNpName
            '
            Me.colNpName.Text = "ファイル名"
            Me.colNpName.Width = 165
            '
            'colNpExt
            '
            Me.colNpExt.Text = "拡張子"
            Me.colNpExt.Width = 58
            '
            'colNpStatus
            '
            Me.colNpStatus.Text = "状態"
            Me.colNpStatus.Width = 86
            '
            'colNpRoot
            '
            Me.colNpRoot.Text = "ルート"
            Me.colNpRoot.Width = 100
            '
            'colNpFolder
            '
            Me.colNpFolder.Text = "論理フォルダ"
            Me.colNpFolder.Width = 155
            '
            'colNpHandles
            '
            Me.colNpHandles.Text = "抽出アカウント"
            Me.colNpHandles.Width = 125
            '
            'colNpSnippet
            '
            Me.colNpSnippet.Text = "内容抜粋 / 備考"
            Me.colNpSnippet.Width = 240
            '
            'tpImages
            '
            Me.tpImages.Controls.Add(Me.lvImages)
            Me.tpImages.Controls.Add(Me.pnlImgBar)
            Me.tpImages.Location = New System.Drawing.Point(4, 24)
            Me.tpImages.Name = "tpImages"
            Me.tpImages.Size = New System.Drawing.Size(842, 472)
            Me.tpImages.TabIndex = 2
            Me.tpImages.Text = "③ 候補画像・読取不可 (0)"
            Me.tpImages.UseVisualStyleBackColor = True
            '
            'pnlImgBar
            '
            Me.pnlImgBar.BackColor = System.Drawing.Color.FromArgb(254, 242, 242)
            Me.pnlImgBar.Controls.Add(Me.btnBatchReOcrUnreadable)
            Me.pnlImgBar.Controls.Add(Me.cboBatchReOcrPreset)
            Me.pnlImgBar.Controls.Add(Me.chkOnlyUnreadableImages)
            Me.pnlImgBar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlImgBar.Location = New System.Drawing.Point(0, 0)
            Me.pnlImgBar.Name = "pnlImgBar"
            Me.pnlImgBar.Size = New System.Drawing.Size(842, 36)
            Me.pnlImgBar.TabIndex = 0
            '
            'chkOnlyUnreadableImages
            '
            Me.chkOnlyUnreadableImages.AutoSize = True
            Me.chkOnlyUnreadableImages.Location = New System.Drawing.Point(10, 9)
            Me.chkOnlyUnreadableImages.Name = "chkOnlyUnreadableImages"
            Me.chkOnlyUnreadableImages.Size = New System.Drawing.Size(172, 19)
            Me.chkOnlyUnreadableImages.TabIndex = 0
            Me.chkOnlyUnreadableImages.Text = "読取不可の画像のみ絞り込み"
            Me.chkOnlyUnreadableImages.UseVisualStyleBackColor = True
            '
            'cboBatchReOcrPreset
            '
            Me.cboBatchReOcrPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cboBatchReOcrPreset.Location = New System.Drawing.Point(198, 6)
            Me.cboBatchReOcrPreset.Name = "cboBatchReOcrPreset"
            Me.cboBatchReOcrPreset.Size = New System.Drawing.Size(210, 23)
            Me.cboBatchReOcrPreset.TabIndex = 1
            '
            'btnBatchReOcrUnreadable
            '
            Me.btnBatchReOcrUnreadable.BackColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.btnBatchReOcrUnreadable.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnBatchReOcrUnreadable.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnBatchReOcrUnreadable.ForeColor = System.Drawing.Color.White
            Me.btnBatchReOcrUnreadable.Location = New System.Drawing.Point(416, 5)
            Me.btnBatchReOcrUnreadable.Name = "btnBatchReOcrUnreadable"
            Me.btnBatchReOcrUnreadable.Size = New System.Drawing.Size(244, 26)
            Me.btnBatchReOcrUnreadable.TabIndex = 2
            Me.btnBatchReOcrUnreadable.Text = "読取不可画像をまとめて別プリセット再OCR"
            Me.btnBatchReOcrUnreadable.UseVisualStyleBackColor = False
            '
            'lvImages
            '
            Me.lvImages.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colImgStatus, Me.colImgKind, Me.colImgScore, Me.colImgFile, Me.colImgFolder, Me.colImgHandles, Me.colImgPresets, Me.colImgNote})
            Me.lvImages.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvImages.FullRowSelect = True
            Me.lvImages.GridLines = True
            Me.lvImages.HideSelection = False
            Me.lvImages.Location = New System.Drawing.Point(0, 36)
            Me.lvImages.Name = "lvImages"
            Me.lvImages.Size = New System.Drawing.Size(842, 436)
            Me.lvImages.TabIndex = 1
            Me.lvImages.UseCompatibleStateImageBehavior = False
            Me.lvImages.View = System.Windows.Forms.View.Details
            '
            'colImgStatus
            '
            Me.colImgStatus.Text = "読取結果"
            Me.colImgStatus.Width = 78
            '
            'colImgKind
            '
            Me.colImgKind.Text = "推定種別"
            Me.colImgKind.Width = 118
            '
            'colImgScore
            '
            Me.colImgScore.Text = "スコア"
            Me.colImgScore.Width = 54
            '
            'colImgFile
            '
            Me.colImgFile.Text = "画像ファイル"
            Me.colImgFile.Width = 135
            '
            'colImgFolder
            '
            Me.colImgFolder.Text = "論理フォルダ"
            Me.colImgFolder.Width = 148
            '
            'colImgHandles
            '
            Me.colImgHandles.Text = "抽出アカウント"
            Me.colImgHandles.Width = 120
            '
            'colImgPresets
            '
            Me.colImgPresets.Text = "試行済プリセット"
            Me.colImgPresets.Width = 130
            '
            'colImgNote
            '
            Me.colImgNote.Text = "備考"
            Me.colImgNote.Width = 180
            '
            'tpDecisions
            '
            Me.tpDecisions.Controls.Add(Me.lvDecisions)
            Me.tpDecisions.Location = New System.Drawing.Point(4, 24)
            Me.tpDecisions.Name = "tpDecisions"
            Me.tpDecisions.Size = New System.Drawing.Size(842, 472)
            Me.tpDecisions.TabIndex = 3
            Me.tpDecisions.Text = "④ 要判断キュー (0)"
            Me.tpDecisions.UseVisualStyleBackColor = True
            '
            'lvDecisions
            '
            Me.lvDecisions.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colDecKind, Me.colDecTarget, Me.colDecReason, Me.colDecHint})
            Me.lvDecisions.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvDecisions.FullRowSelect = True
            Me.lvDecisions.GridLines = True
            Me.lvDecisions.HideSelection = False
            Me.lvDecisions.Location = New System.Drawing.Point(0, 0)
            Me.lvDecisions.Name = "lvDecisions"
            Me.lvDecisions.Size = New System.Drawing.Size(842, 472)
            Me.lvDecisions.TabIndex = 0
            Me.lvDecisions.UseCompatibleStateImageBehavior = False
            Me.lvDecisions.View = System.Windows.Forms.View.Details
            '
            'colDecKind
            '
            Me.colDecKind.Text = "要判断種別"
            Me.colDecKind.Width = 125
            '
            'colDecTarget
            '
            Me.colDecTarget.Text = "対象フォルダ / ファイル"
            Me.colDecTarget.Width = 200
            '
            'colDecReason
            '
            Me.colDecReason.Text = "判断が必要な理由"
            Me.colDecReason.Width = 310
            '
            'colDecHint
            '
            Me.colDecHint.Text = "候補 / 抜粋"
            Me.colDecHint.Width = 190
            '
            'lblInspectorHeader
            '
            Me.lblInspectorHeader.BackColor = System.Drawing.Color.FromArgb(226, 232, 240)
            Me.lblInspectorHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblInspectorHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblInspectorHeader.Location = New System.Drawing.Point(0, 0)
            Me.lblInspectorHeader.Name = "lblInspectorHeader"
            Me.lblInspectorHeader.Padding = New System.Windows.Forms.Padding(8, 5, 4, 4)
            Me.lblInspectorHeader.Size = New System.Drawing.Size(486, 26)
            Me.lblInspectorHeader.TabIndex = 0
            Me.lblInspectorHeader.Text = "詳細インスペクタ（行を選択して確認・再OCR・手動補完）"
            '
            'picInspector
            '
            Me.picInspector.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.picInspector.Dock = System.Windows.Forms.DockStyle.Top
            Me.picInspector.Location = New System.Drawing.Point(0, 26)
            Me.picInspector.Name = "picInspector"
            Me.picInspector.Size = New System.Drawing.Size(486, 186)
            Me.picInspector.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picInspector.TabIndex = 1
            Me.picInspector.TabStop = False
            '
            'pnlImgTools
            '
            Me.pnlImgTools.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlImgTools.Controls.Add(Me.btnOpenSelFolder)
            Me.pnlImgTools.Controls.Add(Me.btnOpenSelFile)
            Me.pnlImgTools.Controls.Add(Me.chkInvertPreview)
            Me.pnlImgTools.Controls.Add(Me.btnRotRight)
            Me.pnlImgTools.Controls.Add(Me.btnRotLeft)
            Me.pnlImgTools.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlImgTools.Location = New System.Drawing.Point(0, 212)
            Me.pnlImgTools.Name = "pnlImgTools"
            Me.pnlImgTools.Size = New System.Drawing.Size(486, 34)
            Me.pnlImgTools.TabIndex = 2
            '
            'btnRotLeft
            '
            Me.btnRotLeft.Location = New System.Drawing.Point(6, 4)
            Me.btnRotLeft.Name = "btnRotLeft"
            Me.btnRotLeft.Size = New System.Drawing.Size(60, 26)
            Me.btnRotLeft.TabIndex = 0
            Me.btnRotLeft.Text = "左90°"
            Me.btnRotLeft.UseVisualStyleBackColor = True
            '
            'btnRotRight
            '
            Me.btnRotRight.Location = New System.Drawing.Point(70, 4)
            Me.btnRotRight.Name = "btnRotRight"
            Me.btnRotRight.Size = New System.Drawing.Size(60, 26)
            Me.btnRotRight.TabIndex = 1
            Me.btnRotRight.Text = "右90°"
            Me.btnRotRight.UseVisualStyleBackColor = True
            '
            'chkInvertPreview
            '
            Me.chkInvertPreview.AutoSize = True
            Me.chkInvertPreview.Location = New System.Drawing.Point(138, 8)
            Me.chkInvertPreview.Name = "chkInvertPreview"
            Me.chkInvertPreview.Size = New System.Drawing.Size(100, 19)
            Me.chkInvertPreview.TabIndex = 2
            Me.chkInvertPreview.Text = "反転強調表示"
            Me.chkInvertPreview.UseVisualStyleBackColor = True
            '
            'btnOpenSelFile
            '
            Me.btnOpenSelFile.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenSelFile.Location = New System.Drawing.Point(298, 4)
            Me.btnOpenSelFile.Name = "btnOpenSelFile"
            Me.btnOpenSelFile.Size = New System.Drawing.Size(90, 26)
            Me.btnOpenSelFile.TabIndex = 3
            Me.btnOpenSelFile.Text = "ファイルを開く"
            Me.btnOpenSelFile.UseVisualStyleBackColor = True
            '
            'btnOpenSelFolder
            '
            Me.btnOpenSelFolder.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenSelFolder.Location = New System.Drawing.Point(392, 4)
            Me.btnOpenSelFolder.Name = "btnOpenSelFolder"
            Me.btnOpenSelFolder.Size = New System.Drawing.Size(88, 26)
            Me.btnOpenSelFolder.TabIndex = 4
            Me.btnOpenSelFolder.Text = "フォルダを開く"
            Me.btnOpenSelFolder.UseVisualStyleBackColor = True
            '
            'pnlReOcrTools
            '
            Me.pnlReOcrTools.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.pnlReOcrTools.Controls.Add(Me.btnExcludeSelected)
            Me.pnlReOcrTools.Controls.Add(Me.btnRunSingleReOcr)
            Me.pnlReOcrTools.Controls.Add(Me.cboSingleOcrPreset)
            Me.pnlReOcrTools.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlReOcrTools.Location = New System.Drawing.Point(0, 246)
            Me.pnlReOcrTools.Name = "pnlReOcrTools"
            Me.pnlReOcrTools.Size = New System.Drawing.Size(486, 34)
            Me.pnlReOcrTools.TabIndex = 3
            '
            'cboSingleOcrPreset
            '
            Me.cboSingleOcrPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cboSingleOcrPreset.Location = New System.Drawing.Point(6, 5)
            Me.cboSingleOcrPreset.Name = "cboSingleOcrPreset"
            Me.cboSingleOcrPreset.Size = New System.Drawing.Size(200, 23)
            Me.cboSingleOcrPreset.TabIndex = 0
            '
            'btnRunSingleReOcr
            '
            Me.btnRunSingleReOcr.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnRunSingleReOcr.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRunSingleReOcr.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnRunSingleReOcr.ForeColor = System.Drawing.Color.White
            Me.btnRunSingleReOcr.Location = New System.Drawing.Point(212, 4)
            Me.btnRunSingleReOcr.Name = "btnRunSingleReOcr"
            Me.btnRunSingleReOcr.Size = New System.Drawing.Size(116, 26)
            Me.btnRunSingleReOcr.TabIndex = 1
            Me.btnRunSingleReOcr.Text = "この画像を再OCR"
            Me.btnRunSingleReOcr.UseVisualStyleBackColor = False
            '
            'btnExcludeSelected
            '
            Me.btnExcludeSelected.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnExcludeSelected.Location = New System.Drawing.Point(334, 4)
            Me.btnExcludeSelected.Name = "btnExcludeSelected"
            Me.btnExcludeSelected.Size = New System.Drawing.Size(146, 26)
            Me.btnExcludeSelected.TabIndex = 2
            Me.btnExcludeSelected.Text = "無関係として除外(学習)"
            Me.btnExcludeSelected.UseVisualStyleBackColor = True
            '
            'txtInspectorDetail
            '
            Me.txtInspectorDetail.BackColor = System.Drawing.Color.White
            Me.txtInspectorDetail.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtInspectorDetail.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.txtInspectorDetail.Location = New System.Drawing.Point(0, 280)
            Me.txtInspectorDetail.Multiline = True
            Me.txtInspectorDetail.Name = "txtInspectorDetail"
            Me.txtInspectorDetail.ReadOnly = True
            Me.txtInspectorDetail.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtInspectorDetail.Size = New System.Drawing.Size(486, 94)
            Me.txtInspectorDetail.TabIndex = 4
            '
            'grpQuickEdit
            '
            Me.grpQuickEdit.Controls.Add(Me.btnIgnoreHandle)
            Me.grpQuickEdit.Controls.Add(Me.btnOpenXProfile)
            Me.grpQuickEdit.Controls.Add(Me.btnAssignToFolder)
            Me.grpQuickEdit.Controls.Add(Me.txtEditName)
            Me.grpQuickEdit.Controls.Add(Me.lblEditName)
            Me.grpQuickEdit.Controls.Add(Me.btnSingleOnlineName)
            Me.grpQuickEdit.Controls.Add(Me.txtEditHandle)
            Me.grpQuickEdit.Controls.Add(Me.lblEditHandle)
            Me.grpQuickEdit.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.grpQuickEdit.Location = New System.Drawing.Point(0, 374)
            Me.grpQuickEdit.Name = "grpQuickEdit"
            Me.grpQuickEdit.Size = New System.Drawing.Size(486, 126)
            Me.grpQuickEdit.TabIndex = 5
            Me.grpQuickEdit.TabStop = False
            Me.grpQuickEdit.Text = "目視・手動アカウント補完 / オンライン名前取得"
            '
            'lblEditHandle
            '
            Me.lblEditHandle.AutoSize = True
            Me.lblEditHandle.Location = New System.Drawing.Point(8, 26)
            Me.lblEditHandle.Name = "lblEditHandle"
            Me.lblEditHandle.Size = New System.Drawing.Size(70, 15)
            Me.lblEditHandle.TabIndex = 0
            Me.lblEditHandle.Text = "Xアカウント:"
            '
            'txtEditHandle
            '
            Me.txtEditHandle.Location = New System.Drawing.Point(84, 22)
            Me.txtEditHandle.Name = "txtEditHandle"
            Me.txtEditHandle.PlaceholderText = "@handle"
            Me.txtEditHandle.Size = New System.Drawing.Size(218, 23)
            Me.txtEditHandle.TabIndex = 1
            '
            'btnSingleOnlineName
            '
            Me.btnSingleOnlineName.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSingleOnlineName.Location = New System.Drawing.Point(310, 21)
            Me.btnSingleOnlineName.Name = "btnSingleOnlineName"
            Me.btnSingleOnlineName.Size = New System.Drawing.Size(168, 25)
            Me.btnSingleOnlineName.TabIndex = 2
            Me.btnSingleOnlineName.Text = "オンラインで名前を取得"
            Me.btnSingleOnlineName.UseVisualStyleBackColor = True
            '
            'lblEditName
            '
            Me.lblEditName.AutoSize = True
            Me.lblEditName.Location = New System.Drawing.Point(8, 56)
            Me.lblEditName.Name = "lblEditName"
            Me.lblEditName.Size = New System.Drawing.Size(66, 15)
            Me.lblEditName.TabIndex = 3
            Me.lblEditName.Text = "モデル名前:"
            '
            'txtEditName
            '
            Me.txtEditName.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtEditName.Location = New System.Drawing.Point(84, 52)
            Me.txtEditName.Name = "txtEditName"
            Me.txtEditName.PlaceholderText = "自動取得または手入力"
            Me.txtEditName.Size = New System.Drawing.Size(394, 23)
            Me.txtEditName.TabIndex = 4
            '
            'btnAssignToFolder
            '
            Me.btnAssignToFolder.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnAssignToFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAssignToFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnAssignToFolder.ForeColor = System.Drawing.Color.White
            Me.btnAssignToFolder.Location = New System.Drawing.Point(8, 86)
            Me.btnAssignToFolder.Name = "btnAssignToFolder"
            Me.btnAssignToFolder.Size = New System.Drawing.Size(188, 30)
            Me.btnAssignToFolder.TabIndex = 5
            Me.btnAssignToFolder.Text = "このフォルダへ登録・確定"
            Me.btnAssignToFolder.UseVisualStyleBackColor = False
            '
            'btnOpenXProfile
            '
            Me.btnOpenXProfile.Location = New System.Drawing.Point(204, 86)
            Me.btnOpenXProfile.Name = "btnOpenXProfile"
            Me.btnOpenXProfile.Size = New System.Drawing.Size(124, 30)
            Me.btnOpenXProfile.TabIndex = 6
            Me.btnOpenXProfile.Text = "ブラウザでX確認"
            Me.btnOpenXProfile.UseVisualStyleBackColor = True
            '
            'btnIgnoreHandle
            '
            Me.btnIgnoreHandle.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnIgnoreHandle.Location = New System.Drawing.Point(334, 86)
            Me.btnIgnoreHandle.Name = "btnIgnoreHandle"
            Me.btnIgnoreHandle.Size = New System.Drawing.Size(144, 30)
            Me.btnIgnoreHandle.TabIndex = 7
            Me.btnIgnoreHandle.Text = "ノイズIDとして除外"
            Me.btnIgnoreHandle.UseVisualStyleBackColor = True
            '
            'pnlBottom
            '
            Me.pnlBottom.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.pnlBottom.Controls.Add(Me.txtMainLog)
            Me.pnlBottom.Controls.Add(Me.lblProgress)
            Me.pnlBottom.Controls.Add(Me.pbScan)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 668)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(1340, 122)
            Me.pnlBottom.TabIndex = 3
            '
            'pbScan
            '
            Me.pbScan.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.pbScan.Location = New System.Drawing.Point(12, 8)
            Me.pbScan.Name = "pbScan"
            Me.pbScan.Size = New System.Drawing.Size(420, 18)
            Me.pbScan.TabIndex = 0
            '
            'lblProgress
            '
            Me.lblProgress.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblProgress.AutoEllipsis = True
            Me.lblProgress.ForeColor = System.Drawing.Color.WhiteSmoke
            Me.lblProgress.Location = New System.Drawing.Point(442, 8)
            Me.lblProgress.Name = "lblProgress"
            Me.lblProgress.Size = New System.Drawing.Size(886, 18)
            Me.lblProgress.TabIndex = 1
            Me.lblProgress.Text = "待機中"
            '
            'txtMainLog
            '
            Me.txtMainLog.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtMainLog.BackColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.txtMainLog.BorderStyle = System.Windows.Forms.BorderStyle.None
            Me.txtMainLog.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.txtMainLog.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240)
            Me.txtMainLog.Location = New System.Drawing.Point(12, 32)
            Me.txtMainLog.Multiline = True
            Me.txtMainLog.Name = "txtMainLog"
            Me.txtMainLog.ReadOnly = True
            Me.txtMainLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtMainLog.Size = New System.Drawing.Size(1316, 82)
            Me.txtMainLog.TabIndex = 2
            '
            'MainScannerForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1340, 790)
            Me.Controls.Add(Me.splitMain)
            Me.Controls.Add(Me.pnlOptions)
            Me.Controls.Add(Me.pnlToolbar)
            Me.Controls.Add(Me.pnlBottom)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(1080, 660)
            Me.Name = "MainScannerForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools 過去フォルダ Xアカウント発掘・DB補完ツール (LegacyAccountScanner)"
            Me.pnlToolbar.ResumeLayout(False)
            Me.pnlOptions.ResumeLayout(False)
            Me.pnlOptions.PerformLayout()
            CType(Me.nudSensitivity, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitMain.Panel1.ResumeLayout(False)
            Me.splitMain.Panel2.ResumeLayout(False)
            Me.splitMain.Panel2.PerformLayout()
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitMain.ResumeLayout(False)
            Me.tabMain.ResumeLayout(False)
            Me.tpFolders.ResumeLayout(False)
            Me.tpNonPhotos.ResumeLayout(False)
            Me.tpImages.ResumeLayout(False)
            Me.pnlImgBar.ResumeLayout(False)
            Me.pnlImgBar.PerformLayout()
            Me.tpDecisions.ResumeLayout(False)
            CType(Me.picInspector, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlImgTools.ResumeLayout(False)
            Me.pnlImgTools.PerformLayout()
            Me.pnlReOcrTools.ResumeLayout(False)
            Me.grpQuickEdit.ResumeLayout(False)
            Me.grpQuickEdit.PerformLayout()
            Me.pnlBottom.ResumeLayout(False)
            Me.pnlBottom.PerformLayout()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlToolbar As System.Windows.Forms.Panel
        Friend WithEvents btnStartScan As System.Windows.Forms.Button
        Friend WithEvents btnCancelWork As System.Windows.Forms.Button
        Friend WithEvents btnFetchAllOnlineNames As System.Windows.Forms.Button
        Friend WithEvents btnOpenDecisionWizard As System.Windows.Forms.Button
        Friend WithEvents btnOpenApplyDialog As System.Windows.Forms.Button
        Friend WithEvents btnExportCsv As System.Windows.Forms.Button
        Friend WithEvents btnSaveSession As System.Windows.Forms.Button
        Friend WithEvents lblOcrStatus As System.Windows.Forms.Label
        Friend WithEvents pnlOptions As System.Windows.Forms.Panel
        Friend WithEvents chkRootImp1 As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootImp2 As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootImpArc As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootDev As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootDevArc As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootRaw1 As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootRaw2 As System.Windows.Forms.CheckBox
        Friend WithEvents chkRootRawArc As System.Windows.Forms.CheckBox
        Friend WithEvents lblDepth As System.Windows.Forms.Label
        Friend WithEvents cboScanDepth As System.Windows.Forms.ComboBox
        Friend WithEvents lblSensitivity As System.Windows.Forms.Label
        Friend WithEvents nudSensitivity As System.Windows.Forms.NumericUpDown
        Friend WithEvents lblDateRange As System.Windows.Forms.Label
        Friend WithEvents txtDateFrom As System.Windows.Forms.TextBox
        Friend WithEvents txtDateTo As System.Windows.Forms.TextBox
        Friend WithEvents chkOnlyMissingDb As System.Windows.Forms.CheckBox
        Friend WithEvents chkOnlyUnresolved As System.Windows.Forms.CheckBox
        Friend WithEvents chkScanImages As System.Windows.Forms.CheckBox
        Friend WithEvents chkAutoFetchOnline As System.Windows.Forms.CheckBox
        Friend WithEvents chkIncludePhotoInfo As System.Windows.Forms.CheckBox
        Friend WithEvents lblSearch As System.Windows.Forms.Label
        Friend WithEvents txtSearch As System.Windows.Forms.TextBox
        Friend WithEvents btnClearSearch As System.Windows.Forms.Button
        Friend WithEvents splitMain As System.Windows.Forms.SplitContainer
        Friend WithEvents tabMain As System.Windows.Forms.TabControl
        Friend WithEvents tpFolders As System.Windows.Forms.TabPage
        Friend WithEvents lvFolders As System.Windows.Forms.ListView
        Friend WithEvents colFKey As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFStatus As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFDb As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFHandles As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFNames As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFSources As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFUnreadable As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFReason As System.Windows.Forms.ColumnHeader
        Friend WithEvents tpNonPhotos As System.Windows.Forms.TabPage
        Friend WithEvents lvNonPhotos As System.Windows.Forms.ListView
        Friend WithEvents colNpName As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpExt As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpStatus As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpRoot As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpFolder As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpHandles As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNpSnippet As System.Windows.Forms.ColumnHeader
        Friend WithEvents tpImages As System.Windows.Forms.TabPage
        Friend WithEvents pnlImgBar As System.Windows.Forms.Panel
        Friend WithEvents chkOnlyUnreadableImages As System.Windows.Forms.CheckBox
        Friend WithEvents cboBatchReOcrPreset As System.Windows.Forms.ComboBox
        Friend WithEvents btnBatchReOcrUnreadable As System.Windows.Forms.Button
        Friend WithEvents lvImages As System.Windows.Forms.ListView
        Friend WithEvents colImgStatus As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgKind As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgScore As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgFile As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgFolder As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgHandles As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgPresets As System.Windows.Forms.ColumnHeader
        Friend WithEvents colImgNote As System.Windows.Forms.ColumnHeader
        Friend WithEvents tpDecisions As System.Windows.Forms.TabPage
        Friend WithEvents lvDecisions As System.Windows.Forms.ListView
        Friend WithEvents colDecKind As System.Windows.Forms.ColumnHeader
        Friend WithEvents colDecTarget As System.Windows.Forms.ColumnHeader
        Friend WithEvents colDecReason As System.Windows.Forms.ColumnHeader
        Friend WithEvents colDecHint As System.Windows.Forms.ColumnHeader
        Friend WithEvents lblInspectorHeader As System.Windows.Forms.Label
        Friend WithEvents picInspector As System.Windows.Forms.PictureBox
        Friend WithEvents pnlImgTools As System.Windows.Forms.Panel
        Friend WithEvents btnRotLeft As System.Windows.Forms.Button
        Friend WithEvents btnRotRight As System.Windows.Forms.Button
        Friend WithEvents chkInvertPreview As System.Windows.Forms.CheckBox
        Friend WithEvents btnOpenSelFile As System.Windows.Forms.Button
        Friend WithEvents btnOpenSelFolder As System.Windows.Forms.Button
        Friend WithEvents pnlReOcrTools As System.Windows.Forms.Panel
        Friend WithEvents cboSingleOcrPreset As System.Windows.Forms.ComboBox
        Friend WithEvents btnRunSingleReOcr As System.Windows.Forms.Button
        Friend WithEvents btnExcludeSelected As System.Windows.Forms.Button
        Friend WithEvents txtInspectorDetail As System.Windows.Forms.TextBox
        Friend WithEvents grpQuickEdit As System.Windows.Forms.GroupBox
        Friend WithEvents lblEditHandle As System.Windows.Forms.Label
        Friend WithEvents txtEditHandle As System.Windows.Forms.TextBox
        Friend WithEvents btnSingleOnlineName As System.Windows.Forms.Button
        Friend WithEvents lblEditName As System.Windows.Forms.Label
        Friend WithEvents txtEditName As System.Windows.Forms.TextBox
        Friend WithEvents btnAssignToFolder As System.Windows.Forms.Button
        Friend WithEvents btnOpenXProfile As System.Windows.Forms.Button
        Friend WithEvents btnIgnoreHandle As System.Windows.Forms.Button
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents pbScan As System.Windows.Forms.ProgressBar
        Friend WithEvents lblProgress As System.Windows.Forms.Label
        Friend WithEvents txtMainLog As System.Windows.Forms.TextBox

    End Class

End Namespace
