Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class ImportSortDialog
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
            Me.components = New System.ComponentModel.Container()
            Me.pnlHeader = New System.Windows.Forms.Panel()
            Me.lblTitle = New System.Windows.Forms.Label()
            Me.lblRootBadge = New System.Windows.Forms.Label()
            Me.lblHeaderStats = New System.Windows.Forms.Label()
            Me.btnReload = New System.Windows.Forms.Button()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.btnStagingUndo = New System.Windows.Forms.Button()
            Me.btnRealFileUndo = New System.Windows.Forms.Button()
            Me.lblStatusMessage = New System.Windows.Forms.Label()
            Me.prgMove = New System.Windows.Forms.ProgressBar()
            Me.btnExecuteMove = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.splitMain = New System.Windows.Forms.SplitContainer()
            Me.pnlLeftTop = New System.Windows.Forms.Panel()
            Me.lblTreeHeader = New System.Windows.Forms.Label()
            Me.btnAddSeqFolder = New System.Windows.Forms.Button()
            Me.btnAddNamedFolder = New System.Windows.Forms.Button()
            Me.btnRenameFolder = New System.Windows.Forms.Button()
            Me.btnDeleteVirtualFolder = New System.Windows.Forms.Button()
            Me.tvFolders = New System.Windows.Forms.TreeView()
            Me.ctxTreeMenu = New System.Windows.Forms.ContextMenuStrip(Me.components)
            Me.mnuTreePaste = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuTreeSep1 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuTreeAddSeq = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuTreeAddNamed = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuTreeRename = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuTreeDeleteVirtual = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuTreeSep2 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuTreeOpenExplorer = New System.Windows.Forms.ToolStripMenuItem()
            Me.splitRight = New System.Windows.Forms.SplitContainer()
            Me.pnlCenterTop = New System.Windows.Forms.Panel()
            Me.btnGoUp = New System.Windows.Forms.Button()
            Me.lblCurrentPath = New System.Windows.Forms.Label()
            Me.chkShowOriginalView = New System.Windows.Forms.CheckBox()
            Me.lblThumbSize = New System.Windows.Forms.Label()
            Me.cmbThumbSize = New System.Windows.Forms.ComboBox()
            Me.btnCutSelected = New System.Windows.Forms.Button()
            Me.btnPasteHere = New System.Windows.Forms.Button()
            Me.btnRangeAssign = New System.Windows.Forms.Button()
            Me.btnDeleteSelected = New System.Windows.Forms.Button()
            Me.btnResetSelected = New System.Windows.Forms.Button()
            Me.chkAutoAdvance = New System.Windows.Forms.CheckBox()
            Me.pnlCenterBody = New System.Windows.Forms.Panel()
            Me.lblEmptyState = New System.Windows.Forms.Label()
            Me.lvShots = New System.Windows.Forms.ListView()
            Me.ctxShotMenu = New System.Windows.Forms.ContextMenuStrip(Me.components)
            Me.mnuShotMoveTo = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotCut = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotMarkDelete = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotDeleteNow = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotReset = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotSep1 = New System.Windows.Forms.ToolStripSeparator()
            Me.mnuShotLightbox = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuShotRevealExplorer = New System.Windows.Forms.ToolStripMenuItem()
            Me.pnlRightHeader = New System.Windows.Forms.Panel()
            Me.lblPreviewHeader = New System.Windows.Forms.Label()
            Me.btnOpenLightbox = New System.Windows.Forms.Button()
            Me.picPreview = New System.Windows.Forms.PictureBox()
            Me.pnlRightDetails = New System.Windows.Forms.Panel()
            Me.lblPreviewTitle = New System.Windows.Forms.Label()
            Me.lblMoveStatus = New System.Windows.Forms.Label()
            Me.lblPreviewMeta = New System.Windows.Forms.Label()
            Me.txtPairedFiles = New System.Windows.Forms.TextBox()
            Me.lblShortcutHelp = New System.Windows.Forms.Label()
            Me.dragExpandTimer = New System.Windows.Forms.Timer(Me.components)
            Me.pnlHeader.SuspendLayout()
            Me.pnlBottom.SuspendLayout()
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitMain.Panel1.SuspendLayout()
            Me.splitMain.Panel2.SuspendLayout()
            Me.splitMain.SuspendLayout()
            Me.pnlLeftTop.SuspendLayout()
            Me.ctxTreeMenu.SuspendLayout()
            CType(Me.splitRight, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitRight.Panel1.SuspendLayout()
            Me.splitRight.Panel2.SuspendLayout()
            Me.splitRight.SuspendLayout()
            Me.pnlCenterTop.SuspendLayout()
            Me.pnlCenterBody.SuspendLayout()
            Me.ctxShotMenu.SuspendLayout()
            Me.pnlRightHeader.SuspendLayout()
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlRightDetails.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.pnlHeader.Controls.Add(Me.btnReload)
            Me.pnlHeader.Controls.Add(Me.lblHeaderStats)
            Me.pnlHeader.Controls.Add(Me.lblRootBadge)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(1280, 52)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 7)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(296, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "取込後ファイル仕分け支援（JPG+RAW連動）"
            '
            'lblRootBadge
            '
            Me.lblRootBadge.AutoEllipsis = True
            Me.lblRootBadge.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.lblRootBadge.ForeColor = System.Drawing.Color.FromArgb(204, 251, 241)
            Me.lblRootBadge.Location = New System.Drawing.Point(16, 30)
            Me.lblRootBadge.Name = "lblRootBadge"
            Me.lblRootBadge.Size = New System.Drawing.Size(640, 16)
            Me.lblRootBadge.TabIndex = 1
            Me.lblRootBadge.Text = "対象フォルダ: (読込中)"
            '
            'lblHeaderStats
            '
            Me.lblHeaderStats.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblHeaderStats.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblHeaderStats.ForeColor = System.Drawing.Color.White
            Me.lblHeaderStats.Location = New System.Drawing.Point(676, 15)
            Me.lblHeaderStats.Name = "lblHeaderStats"
            Me.lblHeaderStats.Size = New System.Drawing.Size(496, 22)
            Me.lblHeaderStats.TabIndex = 2
            Me.lblHeaderStats.Text = "スキャン中..."
            Me.lblHeaderStats.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'btnReload
            '
            Me.btnReload.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnReload.BackColor = System.Drawing.Color.FromArgb(17, 94, 89)
            Me.btnReload.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(94, 234, 212)
            Me.btnReload.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnReload.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnReload.ForeColor = System.Drawing.Color.White
            Me.btnReload.Location = New System.Drawing.Point(1182, 11)
            Me.btnReload.Name = "btnReload"
            Me.btnReload.Size = New System.Drawing.Size(84, 30)
            Me.btnReload.TabIndex = 3
            Me.btnReload.Text = "再読込"
            Me.btnReload.UseVisualStyleBackColor = False
            '
            'pnlBottom
            '
            Me.pnlBottom.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlBottom.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlBottom.Controls.Add(Me.btnClose)
            Me.pnlBottom.Controls.Add(Me.btnExecuteMove)
            Me.pnlBottom.Controls.Add(Me.prgMove)
            Me.pnlBottom.Controls.Add(Me.lblStatusMessage)
            Me.pnlBottom.Controls.Add(Me.btnRealFileUndo)
            Me.pnlBottom.Controls.Add(Me.btnStagingUndo)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 700)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(1280, 60)
            Me.pnlBottom.TabIndex = 2
            '
            'btnStagingUndo
            '
            Me.btnStagingUndo.Enabled = False
            Me.btnStagingUndo.Location = New System.Drawing.Point(12, 12)
            Me.btnStagingUndo.Name = "btnStagingUndo"
            Me.btnStagingUndo.Size = New System.Drawing.Size(152, 34)
            Me.btnStagingUndo.TabIndex = 0
            Me.btnStagingUndo.Text = "割当を1手戻す (Ctrl+Z)"
            Me.btnStagingUndo.UseVisualStyleBackColor = True
            '
            'btnRealFileUndo
            '
            Me.btnRealFileUndo.BackColor = System.Drawing.Color.FromArgb(255, 251, 235)
            Me.btnRealFileUndo.Enabled = False
            Me.btnRealFileUndo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRealFileUndo.ForeColor = System.Drawing.Color.FromArgb(146, 64, 14)
            Me.btnRealFileUndo.Location = New System.Drawing.Point(172, 12)
            Me.btnRealFileUndo.Name = "btnRealFileUndo"
            Me.btnRealFileUndo.Size = New System.Drawing.Size(218, 34)
            Me.btnRealFileUndo.TabIndex = 1
            Me.btnRealFileUndo.Text = "直前の実ファイル移動を元に戻す"
            Me.btnRealFileUndo.UseVisualStyleBackColor = False
            '
            'lblStatusMessage
            '
            Me.lblStatusMessage.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatusMessage.AutoEllipsis = True
            Me.lblStatusMessage.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.lblStatusMessage.Location = New System.Drawing.Point(400, 10)
            Me.lblStatusMessage.Name = "lblStatusMessage"
            Me.lblStatusMessage.Size = New System.Drawing.Size(510, 20)
            Me.lblStatusMessage.TabIndex = 2
            Me.lblStatusMessage.Text = "複数選択して左ツリーへドラッグ＆ドロップ、または 1〜9 キーで仕分けできます。"
            '
            'prgMove
            '
            Me.prgMove.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.prgMove.Location = New System.Drawing.Point(400, 34)
            Me.prgMove.Name = "prgMove"
            Me.prgMove.Size = New System.Drawing.Size(510, 14)
            Me.prgMove.TabIndex = 3
            Me.prgMove.Visible = False
            '
            'btnExecuteMove
            '
            Me.btnExecuteMove.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnExecuteMove.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnExecuteMove.Enabled = False
            Me.btnExecuteMove.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnExecuteMove.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnExecuteMove.ForeColor = System.Drawing.Color.White
            Me.btnExecuteMove.Location = New System.Drawing.Point(922, 11)
            Me.btnExecuteMove.Name = "btnExecuteMove"
            Me.btnExecuteMove.Size = New System.Drawing.Size(250, 36)
            Me.btnExecuteMove.TabIndex = 4
            Me.btnExecuteMove.Text = "仕分け確定・一括実行 (0件)"
            Me.btnExecuteMove.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(1180, 12)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(86, 34)
            Me.btnClose.TabIndex = 5
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'splitMain
            '
            Me.splitMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel1
            Me.splitMain.Location = New System.Drawing.Point(0, 52)
            Me.splitMain.Name = "splitMain"
            Me.splitMain.Panel1.Controls.Add(Me.tvFolders)
            Me.splitMain.Panel1.Controls.Add(Me.pnlLeftTop)
            Me.splitMain.Panel1MinSize = 220
            Me.splitMain.Panel2.Controls.Add(Me.splitRight)
            Me.splitMain.Panel2MinSize = 540
            Me.splitMain.Size = New System.Drawing.Size(1280, 648)
            Me.splitMain.SplitterDistance = 268
            Me.splitMain.TabIndex = 1
            '
            'pnlLeftTop
            '
            Me.pnlLeftTop.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.pnlLeftTop.Controls.Add(Me.btnDeleteVirtualFolder)
            Me.pnlLeftTop.Controls.Add(Me.btnRenameFolder)
            Me.pnlLeftTop.Controls.Add(Me.btnAddNamedFolder)
            Me.pnlLeftTop.Controls.Add(Me.btnAddSeqFolder)
            Me.pnlLeftTop.Controls.Add(Me.lblTreeHeader)
            Me.pnlLeftTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlLeftTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlLeftTop.Name = "pnlLeftTop"
            Me.pnlLeftTop.Size = New System.Drawing.Size(268, 62)
            Me.pnlLeftTop.TabIndex = 0
            '
            'lblTreeHeader
            '
            Me.lblTreeHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblTreeHeader.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblTreeHeader.Location = New System.Drawing.Point(8, 6)
            Me.lblTreeHeader.Name = "lblTreeHeader"
            Me.lblTreeHeader.Size = New System.Drawing.Size(252, 20)
            Me.lblTreeHeader.TabIndex = 0
            Me.lblTreeHeader.Text = "フォルダツリー（ドロップ／選択閲覧）"
            '
            'btnAddSeqFolder
            '
            Me.btnAddSeqFolder.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnAddSeqFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAddSeqFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnAddSeqFolder.ForeColor = System.Drawing.Color.White
            Me.btnAddSeqFolder.Location = New System.Drawing.Point(8, 30)
            Me.btnAddSeqFolder.Name = "btnAddSeqFolder"
            Me.btnAddSeqFolder.Size = New System.Drawing.Size(68, 26)
            Me.btnAddSeqFolder.TabIndex = 1
            Me.btnAddSeqFolder.Text = "＋連番"
            Me.btnAddSeqFolder.UseVisualStyleBackColor = False
            '
            'btnAddNamedFolder
            '
            Me.btnAddNamedFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnAddNamedFolder.Location = New System.Drawing.Point(80, 30)
            Me.btnAddNamedFolder.Name = "btnAddNamedFolder"
            Me.btnAddNamedFolder.Size = New System.Drawing.Size(64, 26)
            Me.btnAddNamedFolder.TabIndex = 2
            Me.btnAddNamedFolder.Text = "＋新規"
            Me.btnAddNamedFolder.UseVisualStyleBackColor = True
            '
            'btnRenameFolder
            '
            Me.btnRenameFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnRenameFolder.Location = New System.Drawing.Point(148, 30)
            Me.btnRenameFolder.Name = "btnRenameFolder"
            Me.btnRenameFolder.Size = New System.Drawing.Size(62, 26)
            Me.btnRenameFolder.TabIndex = 3
            Me.btnRenameFolder.Text = "改名"
            Me.btnRenameFolder.UseVisualStyleBackColor = True
            '
            'btnDeleteVirtualFolder
            '
            Me.btnDeleteVirtualFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnDeleteVirtualFolder.Location = New System.Drawing.Point(214, 30)
            Me.btnDeleteVirtualFolder.Name = "btnDeleteVirtualFolder"
            Me.btnDeleteVirtualFolder.Size = New System.Drawing.Size(48, 26)
            Me.btnDeleteVirtualFolder.TabIndex = 4
            Me.btnDeleteVirtualFolder.Text = "削除"
            Me.btnDeleteVirtualFolder.UseVisualStyleBackColor = True
            '
            'tvFolders
            '
            Me.tvFolders.AllowDrop = True
            Me.tvFolders.BackColor = System.Drawing.Color.White
            Me.tvFolders.ContextMenuStrip = Me.ctxTreeMenu
            Me.tvFolders.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tvFolders.FullRowSelect = True
            Me.tvFolders.HideSelection = False
            Me.tvFolders.ItemHeight = 24
            Me.tvFolders.Location = New System.Drawing.Point(0, 62)
            Me.tvFolders.Name = "tvFolders"
            Me.tvFolders.ShowLines = True
            Me.tvFolders.ShowPlusMinus = True
            Me.tvFolders.ShowRootLines = True
            Me.tvFolders.Size = New System.Drawing.Size(268, 586)
            Me.tvFolders.TabIndex = 1
            '
            'ctxTreeMenu
            '
            Me.ctxTreeMenu.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuTreePaste, Me.mnuTreeSep1, Me.mnuTreeAddSeq, Me.mnuTreeAddNamed, Me.mnuTreeRename, Me.mnuTreeDeleteVirtual, Me.mnuTreeSep2, Me.mnuTreeOpenExplorer})
            Me.ctxTreeMenu.Name = "ctxTreeMenu"
            Me.ctxTreeMenu.Size = New System.Drawing.Size(250, 152)
            '
            'mnuTreePaste
            '
            Me.mnuTreePaste.Name = "mnuTreePaste"
            Me.mnuTreePaste.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreePaste.Text = "切り取った写真をここへ移動 (Ctrl+V)"
            '
            'mnuTreeSep1
            '
            Me.mnuTreeSep1.Name = "mnuTreeSep1"
            Me.mnuTreeSep1.Size = New System.Drawing.Size(246, 6)
            '
            'mnuTreeAddSeq
            '
            Me.mnuTreeAddSeq.Name = "mnuTreeAddSeq"
            Me.mnuTreeAddSeq.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreeAddSeq.Text = "この配下に連番フォルダを追加 (N)"
            '
            'mnuTreeAddNamed
            '
            Me.mnuTreeAddNamed.Name = "mnuTreeAddNamed"
            Me.mnuTreeAddNamed.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreeAddNamed.Text = "この配下に新規フォルダを作成..."
            '
            'mnuTreeRename
            '
            Me.mnuTreeRename.Name = "mnuTreeRename"
            Me.mnuTreeRename.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreeRename.Text = "フォルダ名を変更... (F2)"
            '
            'mnuTreeDeleteVirtual
            '
            Me.mnuTreeDeleteVirtual.Name = "mnuTreeDeleteVirtual"
            Me.mnuTreeDeleteVirtual.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreeDeleteVirtual.Text = "フォルダを削除（ごみ箱へ）"
            '
            'mnuTreeSep2
            '
            Me.mnuTreeSep2.Name = "mnuTreeSep2"
            Me.mnuTreeSep2.Size = New System.Drawing.Size(246, 6)
            '
            'mnuTreeOpenExplorer
            '
            Me.mnuTreeOpenExplorer.Name = "mnuTreeOpenExplorer"
            Me.mnuTreeOpenExplorer.Size = New System.Drawing.Size(249, 22)
            Me.mnuTreeOpenExplorer.Text = "エクスプローラーで開く"
            '
            'splitRight
            '
            Me.splitRight.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitRight.FixedPanel = System.Windows.Forms.FixedPanel.Panel2
            Me.splitRight.Location = New System.Drawing.Point(0, 0)
            Me.splitRight.Name = "splitRight"
            Me.splitRight.Panel1.Controls.Add(Me.pnlCenterBody)
            Me.splitRight.Panel1.Controls.Add(Me.pnlCenterTop)
            Me.splitRight.Panel1MinSize = 360
            Me.splitRight.Panel2.Controls.Add(Me.picPreview)
            Me.splitRight.Panel2.Controls.Add(Me.pnlRightDetails)
            Me.splitRight.Panel2.Controls.Add(Me.pnlRightHeader)
            Me.splitRight.Panel2MinSize = 250
            Me.splitRight.Size = New System.Drawing.Size(1008, 648)
            Me.splitRight.SplitterDistance = 690
            Me.splitRight.TabIndex = 0
            '
            'pnlCenterTop
            '
            Me.pnlCenterTop.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.pnlCenterTop.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlCenterTop.Controls.Add(Me.chkAutoAdvance)
            Me.pnlCenterTop.Controls.Add(Me.btnResetSelected)
            Me.pnlCenterTop.Controls.Add(Me.btnDeleteSelected)
            Me.pnlCenterTop.Controls.Add(Me.btnRangeAssign)
            Me.pnlCenterTop.Controls.Add(Me.btnPasteHere)
            Me.pnlCenterTop.Controls.Add(Me.btnCutSelected)
            Me.pnlCenterTop.Controls.Add(Me.cmbThumbSize)
            Me.pnlCenterTop.Controls.Add(Me.lblThumbSize)
            Me.pnlCenterTop.Controls.Add(Me.chkShowOriginalView)
            Me.pnlCenterTop.Controls.Add(Me.lblCurrentPath)
            Me.pnlCenterTop.Controls.Add(Me.btnGoUp)
            Me.pnlCenterTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlCenterTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlCenterTop.Name = "pnlCenterTop"
            Me.pnlCenterTop.Size = New System.Drawing.Size(690, 68)
            Me.pnlCenterTop.TabIndex = 0
            '
            'btnGoUp
            '
            Me.btnGoUp.Location = New System.Drawing.Point(8, 6)
            Me.btnGoUp.Name = "btnGoUp"
            Me.btnGoUp.Size = New System.Drawing.Size(58, 26)
            Me.btnGoUp.TabIndex = 0
            Me.btnGoUp.Text = "↑ 上へ"
            Me.btnGoUp.UseVisualStyleBackColor = True
            '
            'lblCurrentPath
            '
            Me.lblCurrentPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCurrentPath.AutoEllipsis = True
            Me.lblCurrentPath.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblCurrentPath.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblCurrentPath.Location = New System.Drawing.Point(72, 9)
            Me.lblCurrentPath.Name = "lblCurrentPath"
            Me.lblCurrentPath.Size = New System.Drawing.Size(276, 20)
            Me.lblCurrentPath.TabIndex = 1
            Me.lblCurrentPath.Text = "(読込中)"
            '
            'chkShowOriginalView
            '
            Me.chkShowOriginalView.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.chkShowOriginalView.AutoSize = True
            Me.chkShowOriginalView.Location = New System.Drawing.Point(354, 10)
            Me.chkShowOriginalView.Name = "chkShowOriginalView"
            Me.chkShowOriginalView.Size = New System.Drawing.Size(184, 19)
            Me.chkShowOriginalView.TabIndex = 2
            Me.chkShowOriginalView.Text = "移動元にも予定バッジ付きで残す"
            Me.chkShowOriginalView.UseVisualStyleBackColor = True
            '
            'lblThumbSize
            '
            Me.lblThumbSize.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblThumbSize.AutoSize = True
            Me.lblThumbSize.Location = New System.Drawing.Point(544, 11)
            Me.lblThumbSize.Name = "lblThumbSize"
            Me.lblThumbSize.Size = New System.Drawing.Size(37, 15)
            Me.lblThumbSize.TabIndex = 3
            Me.lblThumbSize.Text = "サイズ:"
            '
            'cmbThumbSize
            '
            Me.cmbThumbSize.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbThumbSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbThumbSize.Location = New System.Drawing.Point(584, 7)
            Me.cmbThumbSize.Name = "cmbThumbSize"
            Me.cmbThumbSize.Size = New System.Drawing.Size(96, 23)
            Me.cmbThumbSize.TabIndex = 4
            '
            'btnCutSelected
            '
            Me.btnCutSelected.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnCutSelected.Location = New System.Drawing.Point(8, 36)
            Me.btnCutSelected.Name = "btnCutSelected"
            Me.btnCutSelected.Size = New System.Drawing.Size(86, 26)
            Me.btnCutSelected.TabIndex = 5
            Me.btnCutSelected.Text = "切取 Ctrl+X"
            Me.btnCutSelected.UseVisualStyleBackColor = True
            '
            'btnPasteHere
            '
            Me.btnPasteHere.Enabled = False
            Me.btnPasteHere.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnPasteHere.Location = New System.Drawing.Point(98, 36)
            Me.btnPasteHere.Name = "btnPasteHere"
            Me.btnPasteHere.Size = New System.Drawing.Size(90, 26)
            Me.btnPasteHere.TabIndex = 6
            Me.btnPasteHere.Text = "貼付 Ctrl+V"
            Me.btnPasteHere.UseVisualStyleBackColor = True
            '
            'btnRangeAssign
            '
            Me.btnRangeAssign.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnRangeAssign.Location = New System.Drawing.Point(192, 36)
            Me.btnRangeAssign.Name = "btnRangeAssign"
            Me.btnRangeAssign.Size = New System.Drawing.Size(120, 26)
            Me.btnRangeAssign.TabIndex = 7
            Me.btnRangeAssign.Text = "ここまで割当..."
            Me.btnRangeAssign.UseVisualStyleBackColor = True
            '
            'btnDeleteSelected
            '
            Me.btnDeleteSelected.BackColor = System.Drawing.Color.FromArgb(254, 226, 226)
            Me.btnDeleteSelected.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(248, 113, 113)
            Me.btnDeleteSelected.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnDeleteSelected.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnDeleteSelected.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.btnDeleteSelected.Location = New System.Drawing.Point(316, 36)
            Me.btnDeleteSelected.Name = "btnDeleteSelected"
            Me.btnDeleteSelected.Size = New System.Drawing.Size(102, 26)
            Me.btnDeleteSelected.TabIndex = 8
            Me.btnDeleteSelected.Text = "削除予定 (Del)"
            Me.btnDeleteSelected.UseVisualStyleBackColor = False
            '
            'btnResetSelected
            '
            Me.btnResetSelected.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnResetSelected.Location = New System.Drawing.Point(422, 36)
            Me.btnResetSelected.Name = "btnResetSelected"
            Me.btnResetSelected.Size = New System.Drawing.Size(94, 26)
            Me.btnResetSelected.TabIndex = 9
            Me.btnResetSelected.Text = "元へ戻す (0)"
            Me.btnResetSelected.UseVisualStyleBackColor = True
            '
            'chkAutoAdvance
            '
            Me.chkAutoAdvance.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.chkAutoAdvance.AutoSize = True
            Me.chkAutoAdvance.Checked = True
            Me.chkAutoAdvance.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkAutoAdvance.Location = New System.Drawing.Point(524, 40)
            Me.chkAutoAdvance.Name = "chkAutoAdvance"
            Me.chkAutoAdvance.Size = New System.Drawing.Size(156, 19)
            Me.chkAutoAdvance.TabIndex = 9
            Me.chkAutoAdvance.Text = "1〜9割当後に次へ進む"
            Me.chkAutoAdvance.UseVisualStyleBackColor = True
            '
            'pnlCenterBody
            '
            Me.pnlCenterBody.Controls.Add(Me.lblEmptyState)
            Me.pnlCenterBody.Controls.Add(Me.lvShots)
            Me.pnlCenterBody.Dock = System.Windows.Forms.DockStyle.Fill
            Me.pnlCenterBody.Location = New System.Drawing.Point(0, 68)
            Me.pnlCenterBody.Name = "pnlCenterBody"
            Me.pnlCenterBody.Size = New System.Drawing.Size(690, 580)
            Me.pnlCenterBody.TabIndex = 1
            '
            'lblEmptyState
            '
            Me.lblEmptyState.BackColor = System.Drawing.Color.White
            Me.lblEmptyState.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lblEmptyState.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!)
            Me.lblEmptyState.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139)
            Me.lblEmptyState.Location = New System.Drawing.Point(0, 0)
            Me.lblEmptyState.Name = "lblEmptyState"
            Me.lblEmptyState.Size = New System.Drawing.Size(690, 580)
            Me.lblEmptyState.TabIndex = 1
            Me.lblEmptyState.Text = "写真を読み込み中です..."
            Me.lblEmptyState.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.lblEmptyState.Visible = False
            '
            'lvShots
            '
            Me.lvShots.BackColor = System.Drawing.Color.White
            Me.lvShots.ContextMenuStrip = Me.ctxShotMenu
            Me.lvShots.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvShots.HideSelection = False
            Me.lvShots.Location = New System.Drawing.Point(0, 0)
            Me.lvShots.MultiSelect = True
            Me.lvShots.Name = "lvShots"
            Me.lvShots.ShowItemToolTips = True
            Me.lvShots.Size = New System.Drawing.Size(690, 580)
            Me.lvShots.TabIndex = 0
            Me.lvShots.UseCompatibleStateImageBehavior = False
            Me.lvShots.View = System.Windows.Forms.View.LargeIcon
            '
            'ctxShotMenu
            '
            Me.ctxShotMenu.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuShotMoveTo, Me.mnuShotCut, Me.mnuShotMarkDelete, Me.mnuShotDeleteNow, Me.mnuShotReset, Me.mnuShotSep1, Me.mnuShotLightbox, Me.mnuShotRevealExplorer})
            Me.ctxShotMenu.Name = "ctxShotMenu"
            Me.ctxShotMenu.Size = New System.Drawing.Size(276, 164)
            '
            'mnuShotMoveTo
            '
            Me.mnuShotMoveTo.Name = "mnuShotMoveTo"
            Me.mnuShotMoveTo.Size = New System.Drawing.Size(275, 22)
            Me.mnuShotMoveTo.Text = "フォルダへ移動指定"
            '
            'mnuShotCut
            '
            Me.mnuShotCut.Name = "mnuShotCut"
            Me.mnuShotCut.Size = New System.Drawing.Size(275, 22)
            Me.mnuShotCut.Text = "切り取り (Ctrl+X)"
            '
            'mnuShotMarkDelete
            '
            Me.mnuShotMarkDelete.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.mnuShotMarkDelete.Name = "mnuShotMarkDelete"
            Me.mnuShotMarkDelete.Size = New System.Drawing.Size(275, 22)
            Me.mnuShotMarkDelete.Text = "削除予定にする（確定時にごみ箱へ） (Del)"
            '
            'mnuShotDeleteNow
            '
            Me.mnuShotDeleteNow.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.mnuShotDeleteNow.Name = "mnuShotDeleteNow"
            Me.mnuShotDeleteNow.Size = New System.Drawing.Size(275, 22)
            Me.mnuShotDeleteNow.Text = "今すぐごみ箱へ削除... (Shift+Del)"
            '
            'mnuShotReset
            '
            Me.mnuShotReset.Name = "mnuShotReset"
            Me.mnuShotReset.Size = New System.Drawing.Size(275, 22)
            Me.mnuShotReset.Text = "元のフォルダへ戻す (0 / BackSpace)"
            '
            'mnuShotSep1
            '
            Me.mnuShotSep1.Name = "mnuShotSep1"
            Me.mnuShotSep1.Size = New System.Drawing.Size(238, 6)
            '
            'mnuShotLightbox
            '
            Me.mnuShotLightbox.Name = "mnuShotLightbox"
            Me.mnuShotLightbox.Size = New System.Drawing.Size(241, 22)
            Me.mnuShotLightbox.Text = "拡大プレビューを開く (Space)"
            '
            'mnuShotRevealExplorer
            '
            Me.mnuShotRevealExplorer.Name = "mnuShotRevealExplorer"
            Me.mnuShotRevealExplorer.Size = New System.Drawing.Size(241, 22)
            Me.mnuShotRevealExplorer.Text = "エクスプローラーでファイルを表示"
            '
            'pnlRightHeader
            '
            Me.pnlRightHeader.BackColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.pnlRightHeader.Controls.Add(Me.btnOpenLightbox)
            Me.pnlRightHeader.Controls.Add(Me.lblPreviewHeader)
            Me.pnlRightHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlRightHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlRightHeader.Name = "pnlRightHeader"
            Me.pnlRightHeader.Size = New System.Drawing.Size(314, 34)
            Me.pnlRightHeader.TabIndex = 0
            '
            'lblPreviewHeader
            '
            Me.lblPreviewHeader.AutoSize = True
            Me.lblPreviewHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblPreviewHeader.ForeColor = System.Drawing.Color.White
            Me.lblPreviewHeader.Location = New System.Drawing.Point(10, 9)
            Me.lblPreviewHeader.Name = "lblPreviewHeader"
            Me.lblPreviewHeader.Size = New System.Drawing.Size(116, 15)
            Me.lblPreviewHeader.TabIndex = 0
            Me.lblPreviewHeader.Text = "プレビュー・ペア詳細"
            '
            'btnOpenLightbox
            '
            Me.btnOpenLightbox.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenLightbox.BackColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.btnOpenLightbox.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(148, 163, 184)
            Me.btnOpenLightbox.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenLightbox.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.btnOpenLightbox.ForeColor = System.Drawing.Color.White
            Me.btnOpenLightbox.Location = New System.Drawing.Point(214, 5)
            Me.btnOpenLightbox.Name = "btnOpenLightbox"
            Me.btnOpenLightbox.Size = New System.Drawing.Size(92, 24)
            Me.btnOpenLightbox.TabIndex = 1
            Me.btnOpenLightbox.Text = "拡大 (Space)"
            Me.btnOpenLightbox.UseVisualStyleBackColor = False
            '
            'picPreview
            '
            Me.picPreview.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.picPreview.Cursor = System.Windows.Forms.Cursors.Hand
            Me.picPreview.Dock = System.Windows.Forms.DockStyle.Fill
            Me.picPreview.Location = New System.Drawing.Point(0, 34)
            Me.picPreview.Name = "picPreview"
            Me.picPreview.Size = New System.Drawing.Size(314, 304)
            Me.picPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picPreview.TabIndex = 1
            Me.picPreview.TabStop = False
            '
            'pnlRightDetails
            '
            Me.pnlRightDetails.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.pnlRightDetails.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlRightDetails.Controls.Add(Me.lblShortcutHelp)
            Me.pnlRightDetails.Controls.Add(Me.txtPairedFiles)
            Me.pnlRightDetails.Controls.Add(Me.lblPreviewMeta)
            Me.pnlRightDetails.Controls.Add(Me.lblMoveStatus)
            Me.pnlRightDetails.Controls.Add(Me.lblPreviewTitle)
            Me.pnlRightDetails.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlRightDetails.Location = New System.Drawing.Point(0, 338)
            Me.pnlRightDetails.Name = "pnlRightDetails"
            Me.pnlRightDetails.Size = New System.Drawing.Size(314, 310)
            Me.pnlRightDetails.TabIndex = 2
            '
            'lblPreviewTitle
            '
            Me.lblPreviewTitle.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblPreviewTitle.AutoEllipsis = True
            Me.lblPreviewTitle.Font = New System.Drawing.Font("Consolas", 10.0!, System.Drawing.FontStyle.Bold)
            Me.lblPreviewTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblPreviewTitle.Location = New System.Drawing.Point(8, 8)
            Me.lblPreviewTitle.Name = "lblPreviewTitle"
            Me.lblPreviewTitle.Size = New System.Drawing.Size(296, 20)
            Me.lblPreviewTitle.TabIndex = 0
            Me.lblPreviewTitle.Text = "(写真を選択)"
            '
            'lblMoveStatus
            '
            Me.lblMoveStatus.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblMoveStatus.AutoEllipsis = True
            Me.lblMoveStatus.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblMoveStatus.ForeColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.lblMoveStatus.Location = New System.Drawing.Point(8, 30)
            Me.lblMoveStatus.Name = "lblMoveStatus"
            Me.lblMoveStatus.Size = New System.Drawing.Size(296, 20)
            Me.lblMoveStatus.TabIndex = 1
            Me.lblMoveStatus.Text = "移動予定: なし"
            '
            'lblPreviewMeta
            '
            Me.lblPreviewMeta.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblPreviewMeta.AutoEllipsis = True
            Me.lblPreviewMeta.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105)
            Me.lblPreviewMeta.Location = New System.Drawing.Point(8, 52)
            Me.lblPreviewMeta.Name = "lblPreviewMeta"
            Me.lblPreviewMeta.Size = New System.Drawing.Size(296, 18)
            Me.lblPreviewMeta.TabIndex = 2
            Me.lblPreviewMeta.Text = "ペア構成ファイル（一緒に移動されます）:"
            '
            'txtPairedFiles
            '
            Me.txtPairedFiles.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtPairedFiles.BackColor = System.Drawing.Color.White
            Me.txtPairedFiles.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.txtPairedFiles.Location = New System.Drawing.Point(8, 72)
            Me.txtPairedFiles.Multiline = True
            Me.txtPairedFiles.Name = "txtPairedFiles"
            Me.txtPairedFiles.ReadOnly = True
            Me.txtPairedFiles.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtPairedFiles.Size = New System.Drawing.Size(296, 86)
            Me.txtPairedFiles.TabIndex = 3
            '
            'lblShortcutHelp
            '
            Me.lblShortcutHelp.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblShortcutHelp.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.lblShortcutHelp.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.lblShortcutHelp.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!)
            Me.lblShortcutHelp.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.lblShortcutHelp.Location = New System.Drawing.Point(8, 166)
            Me.lblShortcutHelp.Name = "lblShortcutHelp"
            Me.lblShortcutHelp.Padding = New System.Windows.Forms.Padding(6)
            Me.lblShortcutHelp.Size = New System.Drawing.Size(296, 134)
            Me.lblShortcutHelp.TabIndex = 4
            Me.lblShortcutHelp.Text = "【操作ガイド】" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・複数選択 → 左ツリーへドラッグ＆ドロップ（ごみ箱も可）" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・Ctrl+X → ツリーでフォルダ選択 → Ctrl+V" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・1〜9: 即割当  /  Shift+1〜9: ここまで一括割当" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・Del: 削除予定  /  Shift+Del: 今すぐごみ箱へ削除" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・0 / BackSpace: 元へ戻す  /  Ctrl+Z: 1手戻す" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・Space / Enter: 拡大プレビュー  /  N: 連番フォルダ追加"
            '
            'dragExpandTimer
            '
            Me.dragExpandTimer.Interval = 550
            '
            'ImportSortDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1280, 760)
            Me.Controls.Add(Me.splitMain)
            Me.Controls.Add(Me.pnlBottom)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(1024, 620)
            Me.Name = "ImportSortDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "Step 2: 取込後ファイル仕分け支援 (PhotoTools)"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlBottom.ResumeLayout(False)
            Me.splitMain.Panel1.ResumeLayout(False)
            Me.splitMain.Panel2.ResumeLayout(False)
            CType(Me.splitMain, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitMain.ResumeLayout(False)
            Me.pnlLeftTop.ResumeLayout(False)
            Me.ctxTreeMenu.ResumeLayout(False)
            Me.splitRight.Panel1.ResumeLayout(False)
            Me.splitRight.Panel2.ResumeLayout(False)
            CType(Me.splitRight, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitRight.ResumeLayout(False)
            Me.pnlCenterTop.ResumeLayout(False)
            Me.pnlCenterTop.PerformLayout()
            Me.pnlCenterBody.ResumeLayout(False)
            Me.ctxShotMenu.ResumeLayout(False)
            Me.pnlRightHeader.ResumeLayout(False)
            Me.pnlRightHeader.PerformLayout()
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlRightDetails.ResumeLayout(False)
            Me.pnlRightDetails.PerformLayout()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblRootBadge As System.Windows.Forms.Label
        Friend WithEvents lblHeaderStats As System.Windows.Forms.Label
        Friend WithEvents btnReload As System.Windows.Forms.Button
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents btnStagingUndo As System.Windows.Forms.Button
        Friend WithEvents btnRealFileUndo As System.Windows.Forms.Button
        Friend WithEvents lblStatusMessage As System.Windows.Forms.Label
        Friend WithEvents prgMove As System.Windows.Forms.ProgressBar
        Friend WithEvents btnExecuteMove As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents splitMain As System.Windows.Forms.SplitContainer
        Friend WithEvents pnlLeftTop As System.Windows.Forms.Panel
        Friend WithEvents lblTreeHeader As System.Windows.Forms.Label
        Friend WithEvents btnAddSeqFolder As System.Windows.Forms.Button
        Friend WithEvents btnAddNamedFolder As System.Windows.Forms.Button
        Friend WithEvents btnRenameFolder As System.Windows.Forms.Button
        Friend WithEvents btnDeleteVirtualFolder As System.Windows.Forms.Button
        Friend WithEvents tvFolders As System.Windows.Forms.TreeView
        Friend WithEvents ctxTreeMenu As System.Windows.Forms.ContextMenuStrip
        Friend WithEvents mnuTreePaste As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuTreeSep1 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuTreeAddSeq As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuTreeAddNamed As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuTreeRename As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuTreeDeleteVirtual As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuTreeSep2 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuTreeOpenExplorer As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents splitRight As System.Windows.Forms.SplitContainer
        Friend WithEvents pnlCenterTop As System.Windows.Forms.Panel
        Friend WithEvents btnGoUp As System.Windows.Forms.Button
        Friend WithEvents lblCurrentPath As System.Windows.Forms.Label
        Friend WithEvents chkShowOriginalView As System.Windows.Forms.CheckBox
        Friend WithEvents lblThumbSize As System.Windows.Forms.Label
        Friend WithEvents cmbThumbSize As System.Windows.Forms.ComboBox
        Friend WithEvents btnCutSelected As System.Windows.Forms.Button
        Friend WithEvents btnPasteHere As System.Windows.Forms.Button
        Friend WithEvents btnRangeAssign As System.Windows.Forms.Button
        Friend WithEvents btnDeleteSelected As System.Windows.Forms.Button
        Friend WithEvents btnResetSelected As System.Windows.Forms.Button
        Friend WithEvents chkAutoAdvance As System.Windows.Forms.CheckBox
        Friend WithEvents pnlCenterBody As System.Windows.Forms.Panel
        Friend WithEvents lblEmptyState As System.Windows.Forms.Label
        Friend WithEvents lvShots As System.Windows.Forms.ListView
        Friend WithEvents ctxShotMenu As System.Windows.Forms.ContextMenuStrip
        Friend WithEvents mnuShotMoveTo As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotCut As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotMarkDelete As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotDeleteNow As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotReset As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotSep1 As System.Windows.Forms.ToolStripSeparator
        Friend WithEvents mnuShotLightbox As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuShotRevealExplorer As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents pnlRightHeader As System.Windows.Forms.Panel
        Friend WithEvents lblPreviewHeader As System.Windows.Forms.Label
        Friend WithEvents btnOpenLightbox As System.Windows.Forms.Button
        Friend WithEvents picPreview As System.Windows.Forms.PictureBox
        Friend WithEvents pnlRightDetails As System.Windows.Forms.Panel
        Friend WithEvents lblPreviewTitle As System.Windows.Forms.Label
        Friend WithEvents lblMoveStatus As System.Windows.Forms.Label
        Friend WithEvents lblPreviewMeta As System.Windows.Forms.Label
        Friend WithEvents txtPairedFiles As System.Windows.Forms.TextBox
        Friend WithEvents lblShortcutHelp As System.Windows.Forms.Label
        Friend WithEvents dragExpandTimer As System.Windows.Forms.Timer

    End Class

End Namespace
