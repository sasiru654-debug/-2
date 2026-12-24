Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class ModelManagerForm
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
            Me.lblSubtitle = New System.Windows.Forms.Label()
            Me.btnNewModel = New System.Windows.Forms.Button()
            Me.btnMergeModels = New System.Windows.Forms.Button()
            Me.btnReload = New System.Windows.Forms.Button()
            Me.splitMain = New System.Windows.Forms.SplitContainer()
            Me.pnlSearch = New System.Windows.Forms.Panel()
            Me.lblSearch = New System.Windows.Forms.Label()
            Me.txtSearch = New System.Windows.Forms.TextBox()
            Me.btnClearSearch = New System.Windows.Forms.Button()
            Me.dgvModels = New System.Windows.Forms.DataGridView()
            Me.lblModelCount = New System.Windows.Forms.Label()
            Me.pnlSelectedModel = New System.Windows.Forms.Panel()
            Me.lblSelectedModelName = New System.Windows.Forms.Label()
            Me.lblSelectedModelStats = New System.Windows.Forms.Label()
            Me.tabDetail = New System.Windows.Forms.TabControl()
            Me.tpProfile = New System.Windows.Forms.TabPage()
            Me.grpProfile = New System.Windows.Forms.GroupBox()
            Me.lblEditName = New System.Windows.Forms.Label()
            Me.txtEditName = New System.Windows.Forms.TextBox()
            Me.lblEditX = New System.Windows.Forms.Label()
            Me.txtEditX = New System.Windows.Forms.TextBox()
            Me.btnOpenModelX = New System.Windows.Forms.Button()
            Me.lblEditNotes = New System.Windows.Forms.Label()
            Me.txtEditNotes = New System.Windows.Forms.TextBox()
            Me.chkAutoRecordAlias = New System.Windows.Forms.CheckBox()
            Me.btnSaveProfile = New System.Windows.Forms.Button()
            Me.grpAliases = New System.Windows.Forms.GroupBox()
            Me.pnlAliasAdd = New System.Windows.Forms.Panel()
            Me.txtAliasName = New System.Windows.Forms.TextBox()
            Me.txtAliasX = New System.Windows.Forms.TextBox()
            Me.btnAddAlias = New System.Windows.Forms.Button()
            Me.btnDeleteAlias = New System.Windows.Forms.Button()
            Me.dgvAliases = New System.Windows.Forms.DataGridView()
            Me.tpHistory = New System.Windows.Forms.TabPage()
            Me.pnlHistoryBar = New System.Windows.Forms.Panel()
            Me.btnHistOpenDev = New System.Windows.Forms.Button()
            Me.btnHistOpenImport = New System.Windows.Forms.Button()
            Me.btnHistLaunchEditor = New System.Windows.Forms.Button()
            Me.btnHistLaunchComposer = New System.Windows.Forms.Button()
            Me.dgvHistory = New System.Windows.Forms.DataGridView()
            Me.tpDeliveryLogs = New System.Windows.Forms.TabPage()
            Me.pnlDeliveryBar = New System.Windows.Forms.Panel()
            Me.btnLogCopyUrl = New System.Windows.Forms.Button()
            Me.btnLogOpenUrl = New System.Windows.Forms.Button()
            Me.lblDeliveryHint = New System.Windows.Forms.Label()
            Me.dgvDeliveryLogs = New System.Windows.Forms.DataGridView()
            Me.pnlStatus = New System.Windows.Forms.Panel()
            Me.lblStatus = New System.Windows.Forms.Label()

            Me.pnlHeader.SuspendLayout()
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitMain.Panel1.SuspendLayout()
            Me.splitMain.Panel2.SuspendLayout()
            Me.splitMain.SuspendLayout()
            Me.pnlSearch.SuspendLayout()
            CType(Me.dgvModels, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlSelectedModel.SuspendLayout()
            Me.tabDetail.SuspendLayout()
            Me.tpProfile.SuspendLayout()
            Me.grpProfile.SuspendLayout()
            Me.grpAliases.SuspendLayout()
            Me.pnlAliasAdd.SuspendLayout()
            CType(Me.dgvAliases, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.tpHistory.SuspendLayout()
            Me.pnlHistoryBar.SuspendLayout()
            CType(Me.dgvHistory, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.tpDeliveryLogs.SuspendLayout()
            Me.pnlDeliveryBar.SuspendLayout()
            CType(Me.dgvDeliveryLogs, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlStatus.SuspendLayout()
            Me.SuspendLayout()

            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.pnlHeader.Controls.Add(Me.btnReload)
            Me.pnlHeader.Controls.Add(Me.btnMergeModels)
            Me.pnlHeader.Controls.Add(Me.btnNewModel)
            Me.pnlHeader.Controls.Add(Me.lblSubtitle)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(1180, 56)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 7)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(360, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "モデル管理・名寄せ・過去撮影履歴（SQLite DB）"
            '
            'lblSubtitle
            '
            Me.lblSubtitle.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSubtitle.AutoEllipsis = True
            Me.lblSubtitle.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225)
            Me.lblSubtitle.Location = New System.Drawing.Point(15, 32)
            Me.lblSubtitle.Name = "lblSubtitle"
            Me.lblSubtitle.Size = New System.Drawing.Size(790, 18)
            Me.lblSubtitle.TabIndex = 1
            Me.lblSubtitle.Text = "撮影回数・初回/最新撮影日・衣装履歴・送付履歴・旧名義/旧Xアカウントの名寄せを一元管理します"
            '
            'btnNewModel
            '
            Me.btnNewModel.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnNewModel.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnNewModel.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnNewModel.ForeColor = System.Drawing.Color.White
            Me.btnNewModel.Location = New System.Drawing.Point(820, 12)
            Me.btnNewModel.Name = "btnNewModel"
            Me.btnNewModel.Size = New System.Drawing.Size(104, 32)
            Me.btnNewModel.TabIndex = 2
            Me.btnNewModel.Text = "新規追加..."
            Me.btnNewModel.UseVisualStyleBackColor = False
            '
            'btnMergeModels
            '
            Me.btnMergeModels.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnMergeModels.BackColor = System.Drawing.Color.FromArgb(124, 58, 237)
            Me.btnMergeModels.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnMergeModels.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnMergeModels.ForeColor = System.Drawing.Color.White
            Me.btnMergeModels.Location = New System.Drawing.Point(932, 12)
            Me.btnMergeModels.Name = "btnMergeModels"
            Me.btnMergeModels.Size = New System.Drawing.Size(124, 32)
            Me.btnMergeModels.TabIndex = 3
            Me.btnMergeModels.Text = "名寄せ統合..."
            Me.btnMergeModels.UseVisualStyleBackColor = False
            '
            'btnReload
            '
            Me.btnReload.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnReload.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnReload.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnReload.ForeColor = System.Drawing.Color.White
            Me.btnReload.Location = New System.Drawing.Point(1064, 12)
            Me.btnReload.Name = "btnReload"
            Me.btnReload.Size = New System.Drawing.Size(102, 32)
            Me.btnReload.TabIndex = 4
            Me.btnReload.Text = "再読込 (F5)"
            Me.btnReload.UseVisualStyleBackColor = False
            '
            'splitMain
            '
            Me.splitMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitMain.Location = New System.Drawing.Point(0, 56)
            Me.splitMain.Name = "splitMain"
            Me.splitMain.Panel1.Controls.Add(Me.dgvModels)
            Me.splitMain.Panel1.Controls.Add(Me.lblModelCount)
            Me.splitMain.Panel1.Controls.Add(Me.pnlSearch)
            Me.splitMain.Panel1MinSize = 380
            Me.splitMain.Panel2.Controls.Add(Me.tabDetail)
            Me.splitMain.Panel2.Controls.Add(Me.pnlSelectedModel)
            Me.splitMain.Panel2MinSize = 440
            Me.splitMain.Size = New System.Drawing.Size(1180, 638)
            Me.splitMain.SplitterDistance = 545
            Me.splitMain.SplitterWidth = 6
            Me.splitMain.TabIndex = 1
            '
            'pnlSearch
            '
            Me.pnlSearch.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlSearch.Controls.Add(Me.btnClearSearch)
            Me.pnlSearch.Controls.Add(Me.txtSearch)
            Me.pnlSearch.Controls.Add(Me.lblSearch)
            Me.pnlSearch.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlSearch.Location = New System.Drawing.Point(0, 0)
            Me.pnlSearch.Name = "pnlSearch"
            Me.pnlSearch.Size = New System.Drawing.Size(545, 42)
            Me.pnlSearch.TabIndex = 0
            '
            'lblSearch
            '
            Me.lblSearch.AutoSize = True
            Me.lblSearch.Location = New System.Drawing.Point(10, 13)
            Me.lblSearch.Name = "lblSearch"
            Me.lblSearch.Size = New System.Drawing.Size(38, 15)
            Me.lblSearch.TabIndex = 0
            Me.lblSearch.Text = "検索:"
            '
            'txtSearch
            '
            Me.txtSearch.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtSearch.Location = New System.Drawing.Point(50, 9)
            Me.txtSearch.Name = "txtSearch"
            Me.txtSearch.PlaceholderText = "名前・旧名義・@Xアカウント・メモ・衣装で検索..."
            Me.txtSearch.Size = New System.Drawing.Size(415, 23)
            Me.txtSearch.TabIndex = 1
            '
            'btnClearSearch
            '
            Me.btnClearSearch.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClearSearch.Location = New System.Drawing.Point(471, 8)
            Me.btnClearSearch.Name = "btnClearSearch"
            Me.btnClearSearch.Size = New System.Drawing.Size(64, 26)
            Me.btnClearSearch.TabIndex = 2
            Me.btnClearSearch.Text = "クリア"
            Me.btnClearSearch.UseVisualStyleBackColor = True
            '
            'dgvModels
            '
            Me.dgvModels.AllowUserToAddRows = False
            Me.dgvModels.AllowUserToDeleteRows = False
            Me.dgvModels.AllowUserToResizeRows = False
            Me.dgvModels.BackgroundColor = System.Drawing.Color.White
            Me.dgvModels.BorderStyle = System.Windows.Forms.BorderStyle.None
            Me.dgvModels.ColumnHeadersHeight = 28
            Me.dgvModels.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            Me.dgvModels.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvModels.EnableHeadersVisualStyles = False
            Me.dgvModels.Location = New System.Drawing.Point(0, 42)
            Me.dgvModels.MultiSelect = False
            Me.dgvModels.Name = "dgvModels"
            Me.dgvModels.ReadOnly = True
            Me.dgvModels.RowHeadersVisible = False
            Me.dgvModels.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvModels.Size = New System.Drawing.Size(545, 572)
            Me.dgvModels.TabIndex = 1
            '
            'lblModelCount
            '
            Me.lblModelCount.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.lblModelCount.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.lblModelCount.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.lblModelCount.Location = New System.Drawing.Point(0, 614)
            Me.lblModelCount.Name = "lblModelCount"
            Me.lblModelCount.Padding = New System.Windows.Forms.Padding(10, 0, 10, 0)
            Me.lblModelCount.Size = New System.Drawing.Size(545, 24)
            Me.lblModelCount.TabIndex = 2
            Me.lblModelCount.Text = "モデル数: 0 名"
            Me.lblModelCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'pnlSelectedModel
            '
            Me.pnlSelectedModel.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlSelectedModel.Controls.Add(Me.lblSelectedModelStats)
            Me.pnlSelectedModel.Controls.Add(Me.lblSelectedModelName)
            Me.pnlSelectedModel.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlSelectedModel.Location = New System.Drawing.Point(0, 0)
            Me.pnlSelectedModel.Name = "pnlSelectedModel"
            Me.pnlSelectedModel.Size = New System.Drawing.Size(629, 48)
            Me.pnlSelectedModel.TabIndex = 0
            '
            'lblSelectedModelName
            '
            Me.lblSelectedModelName.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSelectedModelName.AutoEllipsis = True
            Me.lblSelectedModelName.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!, System.Drawing.FontStyle.Bold)
            Me.lblSelectedModelName.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblSelectedModelName.Location = New System.Drawing.Point(10, 5)
            Me.lblSelectedModelName.Name = "lblSelectedModelName"
            Me.lblSelectedModelName.Size = New System.Drawing.Size(609, 20)
            Me.lblSelectedModelName.TabIndex = 0
            Me.lblSelectedModelName.Text = "（左の一覧からモデルを選択してください）"
            '
            'lblSelectedModelStats
            '
            Me.lblSelectedModelStats.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSelectedModelStats.AutoEllipsis = True
            Me.lblSelectedModelStats.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblSelectedModelStats.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105)
            Me.lblSelectedModelStats.Location = New System.Drawing.Point(11, 27)
            Me.lblSelectedModelStats.Name = "lblSelectedModelStats"
            Me.lblSelectedModelStats.Size = New System.Drawing.Size(608, 17)
            Me.lblSelectedModelStats.TabIndex = 1
            Me.lblSelectedModelStats.Text = ""
            '
            'tabDetail
            '
            Me.tabDetail.Controls.Add(Me.tpProfile)
            Me.tabDetail.Controls.Add(Me.tpHistory)
            Me.tabDetail.Controls.Add(Me.tpDeliveryLogs)
            Me.tabDetail.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tabDetail.Location = New System.Drawing.Point(0, 48)
            Me.tabDetail.Name = "tabDetail"
            Me.tabDetail.SelectedIndex = 0
            Me.tabDetail.Size = New System.Drawing.Size(629, 590)
            Me.tabDetail.TabIndex = 1
            '
            'tpProfile
            '
            Me.tpProfile.BackColor = System.Drawing.Color.White
            Me.tpProfile.Controls.Add(Me.grpAliases)
            Me.tpProfile.Controls.Add(Me.grpProfile)
            Me.tpProfile.Location = New System.Drawing.Point(4, 24)
            Me.tpProfile.Name = "tpProfile"
            Me.tpProfile.Padding = New System.Windows.Forms.Padding(8)
            Me.tpProfile.Size = New System.Drawing.Size(621, 562)
            Me.tpProfile.TabIndex = 0
            Me.tpProfile.Text = "プロフィール・名寄せ"
            '
            'grpProfile
            '
            Me.grpProfile.Controls.Add(Me.btnSaveProfile)
            Me.grpProfile.Controls.Add(Me.chkAutoRecordAlias)
            Me.grpProfile.Controls.Add(Me.txtEditNotes)
            Me.grpProfile.Controls.Add(Me.lblEditNotes)
            Me.grpProfile.Controls.Add(Me.btnOpenModelX)
            Me.grpProfile.Controls.Add(Me.txtEditX)
            Me.grpProfile.Controls.Add(Me.lblEditX)
            Me.grpProfile.Controls.Add(Me.txtEditName)
            Me.grpProfile.Controls.Add(Me.lblEditName)
            Me.grpProfile.Dock = System.Windows.Forms.DockStyle.Top
            Me.grpProfile.Location = New System.Drawing.Point(8, 8)
            Me.grpProfile.Name = "grpProfile"
            Me.grpProfile.Size = New System.Drawing.Size(605, 242)
            Me.grpProfile.TabIndex = 0
            Me.grpProfile.TabStop = False
            Me.grpProfile.Text = "基本情報・個別メモ"
            '
            'lblEditName
            '
            Me.lblEditName.AutoSize = True
            Me.lblEditName.Location = New System.Drawing.Point(12, 26)
            Me.lblEditName.Name = "lblEditName"
            Me.lblEditName.Size = New System.Drawing.Size(76, 15)
            Me.lblEditName.TabIndex = 0
            Me.lblEditName.Text = "標準表示名:"
            '
            'txtEditName
            '
            Me.txtEditName.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtEditName.Location = New System.Drawing.Point(104, 23)
            Me.txtEditName.Name = "txtEditName"
            Me.txtEditName.Size = New System.Drawing.Size(486, 23)
            Me.txtEditName.TabIndex = 1
            '
            'lblEditX
            '
            Me.lblEditX.AutoSize = True
            Me.lblEditX.Location = New System.Drawing.Point(12, 58)
            Me.lblEditX.Name = "lblEditX"
            Me.lblEditX.Size = New System.Drawing.Size(76, 15)
            Me.lblEditX.TabIndex = 2
            Me.lblEditX.Text = "Xアカウント:"
            '
            'txtEditX
            '
            Me.txtEditX.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtEditX.Location = New System.Drawing.Point(104, 55)
            Me.txtEditX.Name = "txtEditX"
            Me.txtEditX.PlaceholderText = "@example_id"
            Me.txtEditX.Size = New System.Drawing.Size(392, 23)
            Me.txtEditX.TabIndex = 3
            '
            'btnOpenModelX
            '
            Me.btnOpenModelX.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenModelX.Location = New System.Drawing.Point(504, 53)
            Me.btnOpenModelX.Name = "btnOpenModelX"
            Me.btnOpenModelX.Size = New System.Drawing.Size(86, 26)
            Me.btnOpenModelX.TabIndex = 4
            Me.btnOpenModelX.Text = "Xを開く"
            Me.btnOpenModelX.UseVisualStyleBackColor = True
            '
            'lblEditNotes
            '
            Me.lblEditNotes.AutoSize = True
            Me.lblEditNotes.Location = New System.Drawing.Point(12, 90)
            Me.lblEditNotes.Name = "lblEditNotes"
            Me.lblEditNotes.Size = New System.Drawing.Size(68, 15)
            Me.lblEditNotes.TabIndex = 5
            Me.lblEditNotes.Text = "個別メモ:"
            '
            'txtEditNotes
            '
            Me.txtEditNotes.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtEditNotes.Location = New System.Drawing.Point(104, 87)
            Me.txtEditNotes.Multiline = True
            Me.txtEditNotes.Name = "txtEditNotes"
            Me.txtEditNotes.PlaceholderText = "撮影時の注意点・掲載ルール・送付先の希望などをメモ..."
            Me.txtEditNotes.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtEditNotes.Size = New System.Drawing.Size(486, 102)
            Me.txtEditNotes.TabIndex = 6
            '
            'chkAutoRecordAlias
            '
            Me.chkAutoRecordAlias.AutoSize = True
            Me.chkAutoRecordAlias.Checked = True
            Me.chkAutoRecordAlias.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkAutoRecordAlias.Location = New System.Drawing.Point(104, 202)
            Me.chkAutoRecordAlias.Name = "chkAutoRecordAlias"
            Me.chkAutoRecordAlias.Size = New System.Drawing.Size(276, 19)
            Me.chkAutoRecordAlias.TabIndex = 7
            Me.chkAutoRecordAlias.Text = "変更前の名前・Xアカウントを自動で別名義へ登録"
            Me.chkAutoRecordAlias.UseVisualStyleBackColor = True
            '
            'btnSaveProfile
            '
            Me.btnSaveProfile.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSaveProfile.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnSaveProfile.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSaveProfile.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnSaveProfile.ForeColor = System.Drawing.Color.White
            Me.btnSaveProfile.Location = New System.Drawing.Point(448, 198)
            Me.btnSaveProfile.Name = "btnSaveProfile"
            Me.btnSaveProfile.Size = New System.Drawing.Size(142, 30)
            Me.btnSaveProfile.TabIndex = 8
            Me.btnSaveProfile.Text = "プロフィール保存"
            Me.btnSaveProfile.UseVisualStyleBackColor = False
            '
            'grpAliases
            '
            Me.grpAliases.Controls.Add(Me.dgvAliases)
            Me.grpAliases.Controls.Add(Me.pnlAliasAdd)
            Me.grpAliases.Dock = System.Windows.Forms.DockStyle.Fill
            Me.grpAliases.Location = New System.Drawing.Point(8, 250)
            Me.grpAliases.Name = "grpAliases"
            Me.grpAliases.Padding = New System.Windows.Forms.Padding(8)
            Me.grpAliases.Size = New System.Drawing.Size(605, 304)
            Me.grpAliases.TabIndex = 1
            Me.grpAliases.TabStop = False
            Me.grpAliases.Text = "別名義・旧Xアカウント（名寄せエイリアス）"
            '
            'pnlAliasAdd
            '
            Me.pnlAliasAdd.Controls.Add(Me.btnDeleteAlias)
            Me.pnlAliasAdd.Controls.Add(Me.btnAddAlias)
            Me.pnlAliasAdd.Controls.Add(Me.txtAliasX)
            Me.pnlAliasAdd.Controls.Add(Me.txtAliasName)
            Me.pnlAliasAdd.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlAliasAdd.Location = New System.Drawing.Point(8, 20)
            Me.pnlAliasAdd.Name = "pnlAliasAdd"
            Me.pnlAliasAdd.Size = New System.Drawing.Size(589, 36)
            Me.pnlAliasAdd.TabIndex = 0
            '
            'txtAliasName
            '
            Me.txtAliasName.Location = New System.Drawing.Point(0, 6)
            Me.txtAliasName.Name = "txtAliasName"
            Me.txtAliasName.PlaceholderText = "旧名義・別名義..."
            Me.txtAliasName.Size = New System.Drawing.Size(185, 23)
            Me.txtAliasName.TabIndex = 0
            '
            'txtAliasX
            '
            Me.txtAliasX.Location = New System.Drawing.Point(193, 6)
            Me.txtAliasX.Name = "txtAliasX"
            Me.txtAliasX.PlaceholderText = "旧@Xアカウント..."
            Me.txtAliasX.Size = New System.Drawing.Size(170, 23)
            Me.txtAliasX.TabIndex = 1
            '
            'btnAddAlias
            '
            Me.btnAddAlias.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnAddAlias.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAddAlias.ForeColor = System.Drawing.Color.White
            Me.btnAddAlias.Location = New System.Drawing.Point(371, 4)
            Me.btnAddAlias.Name = "btnAddAlias"
            Me.btnAddAlias.Size = New System.Drawing.Size(112, 27)
            Me.btnAddAlias.TabIndex = 2
            Me.btnAddAlias.Text = "別名義を追加"
            Me.btnAddAlias.UseVisualStyleBackColor = False
            '
            'btnDeleteAlias
            '
            Me.btnDeleteAlias.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnDeleteAlias.Location = New System.Drawing.Point(491, 4)
            Me.btnDeleteAlias.Name = "btnDeleteAlias"
            Me.btnDeleteAlias.Size = New System.Drawing.Size(96, 27)
            Me.btnDeleteAlias.TabIndex = 3
            Me.btnDeleteAlias.Text = "選択を削除"
            Me.btnDeleteAlias.UseVisualStyleBackColor = True
            '
            'dgvAliases
            '
            Me.dgvAliases.AllowUserToAddRows = False
            Me.dgvAliases.AllowUserToDeleteRows = False
            Me.dgvAliases.AllowUserToResizeRows = False
            Me.dgvAliases.BackgroundColor = System.Drawing.Color.White
            Me.dgvAliases.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.dgvAliases.ColumnHeadersHeight = 26
            Me.dgvAliases.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            Me.dgvAliases.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvAliases.Location = New System.Drawing.Point(8, 56)
            Me.dgvAliases.MultiSelect = False
            Me.dgvAliases.Name = "dgvAliases"
            Me.dgvAliases.ReadOnly = True
            Me.dgvAliases.RowHeadersVisible = False
            Me.dgvAliases.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvAliases.Size = New System.Drawing.Size(589, 240)
            Me.dgvAliases.TabIndex = 1
            '
            'tpHistory
            '
            Me.tpHistory.BackColor = System.Drawing.Color.White
            Me.tpHistory.Controls.Add(Me.dgvHistory)
            Me.tpHistory.Controls.Add(Me.pnlHistoryBar)
            Me.tpHistory.Location = New System.Drawing.Point(4, 24)
            Me.tpHistory.Name = "tpHistory"
            Me.tpHistory.Padding = New System.Windows.Forms.Padding(6)
            Me.tpHistory.Size = New System.Drawing.Size(621, 562)
            Me.tpHistory.TabIndex = 1
            Me.tpHistory.Text = "過去撮影・衣装履歴"
            '
            'pnlHistoryBar
            '
            Me.pnlHistoryBar.Controls.Add(Me.btnHistLaunchComposer)
            Me.pnlHistoryBar.Controls.Add(Me.btnHistLaunchEditor)
            Me.pnlHistoryBar.Controls.Add(Me.btnHistOpenImport)
            Me.pnlHistoryBar.Controls.Add(Me.btnHistOpenDev)
            Me.pnlHistoryBar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHistoryBar.Location = New System.Drawing.Point(6, 6)
            Me.pnlHistoryBar.Name = "pnlHistoryBar"
            Me.pnlHistoryBar.Size = New System.Drawing.Size(609, 36)
            Me.pnlHistoryBar.TabIndex = 0
            '
            'btnHistOpenDev
            '
            Me.btnHistOpenDev.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnHistOpenDev.Enabled = False
            Me.btnHistOpenDev.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnHistOpenDev.ForeColor = System.Drawing.Color.White
            Me.btnHistOpenDev.Location = New System.Drawing.Point(2, 4)
            Me.btnHistOpenDev.Name = "btnHistOpenDev"
            Me.btnHistOpenDev.Size = New System.Drawing.Size(112, 27)
            Me.btnHistOpenDev.TabIndex = 0
            Me.btnHistOpenDev.Text = "現像後を開く"
            Me.btnHistOpenDev.UseVisualStyleBackColor = False
            '
            'btnHistOpenImport
            '
            Me.btnHistOpenImport.Enabled = False
            Me.btnHistOpenImport.Location = New System.Drawing.Point(120, 4)
            Me.btnHistOpenImport.Name = "btnHistOpenImport"
            Me.btnHistOpenImport.Size = New System.Drawing.Size(102, 27)
            Me.btnHistOpenImport.TabIndex = 1
            Me.btnHistOpenImport.Text = "取込を開く"
            Me.btnHistOpenImport.UseVisualStyleBackColor = True
            '
            'btnHistLaunchEditor
            '
            Me.btnHistLaunchEditor.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnHistLaunchEditor.Enabled = False
            Me.btnHistLaunchEditor.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnHistLaunchEditor.ForeColor = System.Drawing.Color.White
            Me.btnHistLaunchEditor.Location = New System.Drawing.Point(228, 4)
            Me.btnHistLaunchEditor.Name = "btnHistLaunchEditor"
            Me.btnHistLaunchEditor.Size = New System.Drawing.Size(134, 27)
            Me.btnHistLaunchEditor.TabIndex = 2
            Me.btnHistLaunchEditor.Text = "プロパティ編集"
            Me.btnHistLaunchEditor.UseVisualStyleBackColor = False
            '
            'btnHistLaunchComposer
            '
            Me.btnHistLaunchComposer.Enabled = False
            Me.btnHistLaunchComposer.Location = New System.Drawing.Point(368, 4)
            Me.btnHistLaunchComposer.Name = "btnHistLaunchComposer"
            Me.btnHistLaunchComposer.Size = New System.Drawing.Size(142, 27)
            Me.btnHistLaunchComposer.TabIndex = 3
            Me.btnHistLaunchComposer.Text = "送付メッセージ作成"
            Me.btnHistLaunchComposer.UseVisualStyleBackColor = True
            '
            'dgvHistory
            '
            Me.dgvHistory.AllowUserToAddRows = False
            Me.dgvHistory.AllowUserToDeleteRows = False
            Me.dgvHistory.AllowUserToResizeRows = False
            Me.dgvHistory.BackgroundColor = System.Drawing.Color.White
            Me.dgvHistory.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.dgvHistory.ColumnHeadersHeight = 26
            Me.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            Me.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvHistory.Location = New System.Drawing.Point(6, 42)
            Me.dgvHistory.MultiSelect = False
            Me.dgvHistory.Name = "dgvHistory"
            Me.dgvHistory.ReadOnly = True
            Me.dgvHistory.RowHeadersVisible = False
            Me.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvHistory.Size = New System.Drawing.Size(609, 514)
            Me.dgvHistory.TabIndex = 1
            '
            'tpDeliveryLogs
            '
            Me.tpDeliveryLogs.BackColor = System.Drawing.Color.White
            Me.tpDeliveryLogs.Controls.Add(Me.dgvDeliveryLogs)
            Me.tpDeliveryLogs.Controls.Add(Me.pnlDeliveryBar)
            Me.tpDeliveryLogs.Location = New System.Drawing.Point(4, 24)
            Me.tpDeliveryLogs.Name = "tpDeliveryLogs"
            Me.tpDeliveryLogs.Padding = New System.Windows.Forms.Padding(6)
            Me.tpDeliveryLogs.Size = New System.Drawing.Size(621, 562)
            Me.tpDeliveryLogs.TabIndex = 2
            Me.tpDeliveryLogs.Text = "送付履歴ログ"
            '
            'pnlDeliveryBar
            '
            Me.pnlDeliveryBar.Controls.Add(Me.lblDeliveryHint)
            Me.pnlDeliveryBar.Controls.Add(Me.btnLogOpenUrl)
            Me.pnlDeliveryBar.Controls.Add(Me.btnLogCopyUrl)
            Me.pnlDeliveryBar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlDeliveryBar.Location = New System.Drawing.Point(6, 6)
            Me.pnlDeliveryBar.Name = "pnlDeliveryBar"
            Me.pnlDeliveryBar.Size = New System.Drawing.Size(609, 36)
            Me.pnlDeliveryBar.TabIndex = 0
            '
            'btnLogCopyUrl
            '
            Me.btnLogCopyUrl.Enabled = False
            Me.btnLogCopyUrl.Location = New System.Drawing.Point(2, 4)
            Me.btnLogCopyUrl.Name = "btnLogCopyUrl"
            Me.btnLogCopyUrl.Size = New System.Drawing.Size(112, 27)
            Me.btnLogCopyUrl.TabIndex = 0
            Me.btnLogCopyUrl.Text = "URLコピー"
            Me.btnLogCopyUrl.UseVisualStyleBackColor = True
            '
            'btnLogOpenUrl
            '
            Me.btnLogOpenUrl.Enabled = False
            Me.btnLogOpenUrl.Location = New System.Drawing.Point(120, 4)
            Me.btnLogOpenUrl.Name = "btnLogOpenUrl"
            Me.btnLogOpenUrl.Size = New System.Drawing.Size(102, 27)
            Me.btnLogOpenUrl.TabIndex = 1
            Me.btnLogOpenUrl.Text = "URLを開く"
            Me.btnLogOpenUrl.UseVisualStyleBackColor = True
            '
            'lblDeliveryHint
            '
            Me.lblDeliveryHint.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblDeliveryHint.AutoEllipsis = True
            Me.lblDeliveryHint.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!)
            Me.lblDeliveryHint.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139)
            Me.lblDeliveryHint.Location = New System.Drawing.Point(232, 10)
            Me.lblDeliveryHint.Name = "lblDeliveryHint"
            Me.lblDeliveryHint.Size = New System.Drawing.Size(372, 16)
            Me.lblDeliveryHint.TabIndex = 2
            Me.lblDeliveryHint.Text = "※ギガファイル便送信・メッセージコピー時に自動記録されます"
            '
            'dgvDeliveryLogs
            '
            Me.dgvDeliveryLogs.AllowUserToAddRows = False
            Me.dgvDeliveryLogs.AllowUserToDeleteRows = False
            Me.dgvDeliveryLogs.AllowUserToResizeRows = False
            Me.dgvDeliveryLogs.BackgroundColor = System.Drawing.Color.White
            Me.dgvDeliveryLogs.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.dgvDeliveryLogs.ColumnHeadersHeight = 26
            Me.dgvDeliveryLogs.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            Me.dgvDeliveryLogs.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvDeliveryLogs.Location = New System.Drawing.Point(6, 42)
            Me.dgvDeliveryLogs.MultiSelect = False
            Me.dgvDeliveryLogs.Name = "dgvDeliveryLogs"
            Me.dgvDeliveryLogs.ReadOnly = True
            Me.dgvDeliveryLogs.RowHeadersVisible = False
            Me.dgvDeliveryLogs.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvDeliveryLogs.Size = New System.Drawing.Size(609, 514)
            Me.dgvDeliveryLogs.TabIndex = 1
            '
            'pnlStatus
            '
            Me.pnlStatus.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlStatus.Controls.Add(Me.lblStatus)
            Me.pnlStatus.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlStatus.Location = New System.Drawing.Point(0, 694)
            Me.pnlStatus.Name = "pnlStatus"
            Me.pnlStatus.Size = New System.Drawing.Size(1180, 26)
            Me.pnlStatus.TabIndex = 2
            '
            'lblStatus
            '
            Me.lblStatus.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatus.AutoEllipsis = True
            Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.lblStatus.Location = New System.Drawing.Point(10, 5)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(1160, 18)
            Me.lblStatus.TabIndex = 0
            Me.lblStatus.Text = "待機中"
            '
            'ModelManagerForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1180, 720)
            Me.Controls.Add(Me.splitMain)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlStatus)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.KeyPreview = True
            Me.MinimumSize = New System.Drawing.Size(980, 600)
            Me.Name = "ModelManagerForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools モデル管理・名寄せ"

            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.splitMain.Panel1.ResumeLayout(False)
            Me.splitMain.Panel2.ResumeLayout(False)
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitMain.ResumeLayout(False)
            Me.pnlSearch.ResumeLayout(False)
            Me.pnlSearch.PerformLayout()
            CType(Me.dgvModels, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlSelectedModel.ResumeLayout(False)
            Me.tabDetail.ResumeLayout(False)
            Me.tpProfile.ResumeLayout(False)
            Me.grpProfile.ResumeLayout(False)
            Me.grpProfile.PerformLayout()
            Me.grpAliases.ResumeLayout(False)
            Me.pnlAliasAdd.ResumeLayout(False)
            Me.pnlAliasAdd.PerformLayout()
            CType(Me.dgvAliases, System.ComponentModel.ISupportInitialize).EndInit()
            Me.tpHistory.ResumeLayout(False)
            Me.pnlHistoryBar.ResumeLayout(False)
            CType(Me.dgvHistory, System.ComponentModel.ISupportInitialize).EndInit()
            Me.tpDeliveryLogs.ResumeLayout(False)
            Me.pnlDeliveryBar.ResumeLayout(False)
            CType(Me.dgvDeliveryLogs, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlStatus.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblSubtitle As System.Windows.Forms.Label
        Friend WithEvents btnNewModel As System.Windows.Forms.Button
        Friend WithEvents btnMergeModels As System.Windows.Forms.Button
        Friend WithEvents btnReload As System.Windows.Forms.Button
        Friend WithEvents splitMain As System.Windows.Forms.SplitContainer
        Friend WithEvents pnlSearch As System.Windows.Forms.Panel
        Friend WithEvents lblSearch As System.Windows.Forms.Label
        Friend WithEvents txtSearch As System.Windows.Forms.TextBox
        Friend WithEvents btnClearSearch As System.Windows.Forms.Button
        Friend WithEvents dgvModels As System.Windows.Forms.DataGridView
        Friend WithEvents lblModelCount As System.Windows.Forms.Label
        Friend WithEvents pnlSelectedModel As System.Windows.Forms.Panel
        Friend WithEvents lblSelectedModelName As System.Windows.Forms.Label
        Friend WithEvents lblSelectedModelStats As System.Windows.Forms.Label
        Friend WithEvents tabDetail As System.Windows.Forms.TabControl
        Friend WithEvents tpProfile As System.Windows.Forms.TabPage
        Friend WithEvents grpProfile As System.Windows.Forms.GroupBox
        Friend WithEvents lblEditName As System.Windows.Forms.Label
        Friend WithEvents txtEditName As System.Windows.Forms.TextBox
        Friend WithEvents lblEditX As System.Windows.Forms.Label
        Friend WithEvents txtEditX As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenModelX As System.Windows.Forms.Button
        Friend WithEvents lblEditNotes As System.Windows.Forms.Label
        Friend WithEvents txtEditNotes As System.Windows.Forms.TextBox
        Friend WithEvents chkAutoRecordAlias As System.Windows.Forms.CheckBox
        Friend WithEvents btnSaveProfile As System.Windows.Forms.Button
        Friend WithEvents grpAliases As System.Windows.Forms.GroupBox
        Friend WithEvents pnlAliasAdd As System.Windows.Forms.Panel
        Friend WithEvents txtAliasName As System.Windows.Forms.TextBox
        Friend WithEvents txtAliasX As System.Windows.Forms.TextBox
        Friend WithEvents btnAddAlias As System.Windows.Forms.Button
        Friend WithEvents btnDeleteAlias As System.Windows.Forms.Button
        Friend WithEvents dgvAliases As System.Windows.Forms.DataGridView
        Friend WithEvents tpHistory As System.Windows.Forms.TabPage
        Friend WithEvents pnlHistoryBar As System.Windows.Forms.Panel
        Friend WithEvents btnHistOpenDev As System.Windows.Forms.Button
        Friend WithEvents btnHistOpenImport As System.Windows.Forms.Button
        Friend WithEvents btnHistLaunchEditor As System.Windows.Forms.Button
        Friend WithEvents btnHistLaunchComposer As System.Windows.Forms.Button
        Friend WithEvents dgvHistory As System.Windows.Forms.DataGridView
        Friend WithEvents tpDeliveryLogs As System.Windows.Forms.TabPage
        Friend WithEvents pnlDeliveryBar As System.Windows.Forms.Panel
        Friend WithEvents btnLogCopyUrl As System.Windows.Forms.Button
        Friend WithEvents btnLogOpenUrl As System.Windows.Forms.Button
        Friend WithEvents lblDeliveryHint As System.Windows.Forms.Label
        Friend WithEvents dgvDeliveryLogs As System.Windows.Forms.DataGridView
        Friend WithEvents pnlStatus As System.Windows.Forms.Panel
        Friend WithEvents lblStatus As System.Windows.Forms.Label
    End Class

End Namespace
