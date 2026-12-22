Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class ArchiveMoveProgressDialog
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
            Me.lblHeaderTitle = New System.Windows.Forms.Label()
            Me.lblHeaderSub = New System.Windows.Forms.Label()
            Me.pnlProgress = New System.Windows.Forms.Panel()
            Me.lblPhaseBadge = New System.Windows.Forms.Label()
            Me.lblDateCounter = New System.Windows.Forms.Label()
            Me.lblPercent = New System.Windows.Forms.Label()
            Me.progressBar = New System.Windows.Forms.ProgressBar()
            Me.lblRemainingFiles = New System.Windows.Forms.Label()
            Me.lblBytesAndEta = New System.Windows.Forms.Label()
            Me.grpCurrent = New System.Windows.Forms.GroupBox()
            Me.lblCapMode = New System.Windows.Forms.Label()
            Me.lblTransferMode = New System.Windows.Forms.Label()
            Me.lblCapRoot = New System.Windows.Forms.Label()
            Me.lblCurrentRoot = New System.Windows.Forms.Label()
            Me.lblCapFolder = New System.Windows.Forms.Label()
            Me.lblCurrentSubFolder = New System.Windows.Forms.Label()
            Me.lblCapFile = New System.Windows.Forms.Label()
            Me.lblCurrentFile = New System.Windows.Forms.Label()
            Me.lblCapSrc = New System.Windows.Forms.Label()
            Me.lblSourcePath = New System.Windows.Forms.Label()
            Me.lblCapDst = New System.Windows.Forms.Label()
            Me.lblTargetPath = New System.Windows.Forms.Label()
            Me.lblLogCaption = New System.Windows.Forms.Label()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.lblCancelNote = New System.Windows.Forms.Label()
            Me.btnCancelOrClose = New System.Windows.Forms.Button()
            Me.tmrRefresh = New System.Windows.Forms.Timer(Me.components)
            Me.pnlHeader.SuspendLayout()
            Me.pnlProgress.SuspendLayout()
            Me.grpCurrent.SuspendLayout()
            Me.pnlFooter.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.lblHeaderSub)
            Me.pnlHeader.Controls.Add(Me.lblHeaderTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(724, 58)
            Me.pnlHeader.TabIndex = 0
            '
            'lblHeaderTitle
            '
            Me.lblHeaderTitle.AutoSize = True
            Me.lblHeaderTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblHeaderTitle.ForeColor = System.Drawing.Color.White
            Me.lblHeaderTitle.Location = New System.Drawing.Point(16, 10)
            Me.lblHeaderTitle.Name = "lblHeaderTitle"
            Me.lblHeaderTitle.Size = New System.Drawing.Size(180, 20)
            Me.lblHeaderTitle.TabIndex = 0
            Me.lblHeaderTitle.Text = "アーカイブ移動を実行中..."
            '
            'lblHeaderSub
            '
            Me.lblHeaderSub.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblHeaderSub.AutoEllipsis = True
            Me.lblHeaderSub.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblHeaderSub.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblHeaderSub.Location = New System.Drawing.Point(16, 34)
            Me.lblHeaderSub.Name = "lblHeaderSub"
            Me.lblHeaderSub.Size = New System.Drawing.Size(692, 18)
            Me.lblHeaderSub.TabIndex = 1
            Me.lblHeaderSub.Text = "移動対象のファイルを集計しています..."
            '
            'pnlProgress
            '
            Me.pnlProgress.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.pnlProgress.BackColor = System.Drawing.Color.White
            Me.pnlProgress.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlProgress.Controls.Add(Me.lblBytesAndEta)
            Me.pnlProgress.Controls.Add(Me.lblRemainingFiles)
            Me.pnlProgress.Controls.Add(Me.progressBar)
            Me.pnlProgress.Controls.Add(Me.lblPercent)
            Me.pnlProgress.Controls.Add(Me.lblDateCounter)
            Me.pnlProgress.Controls.Add(Me.lblPhaseBadge)
            Me.pnlProgress.Location = New System.Drawing.Point(14, 68)
            Me.pnlProgress.Name = "pnlProgress"
            Me.pnlProgress.Size = New System.Drawing.Size(696, 108)
            Me.pnlProgress.TabIndex = 1
            '
            'lblPhaseBadge
            '
            Me.lblPhaseBadge.AutoSize = True
            Me.lblPhaseBadge.BackColor = System.Drawing.Color.FromArgb(CType(CType(224, Byte), Integer), CType(CType(242, Byte), Integer), CType(CType(254, Byte), Integer))
            Me.lblPhaseBadge.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblPhaseBadge.ForeColor = System.Drawing.Color.FromArgb(CType(CType(3, Byte), Integer), CType(CType(105, Byte), Integer), CType(CType(161, Byte), Integer))
            Me.lblPhaseBadge.Location = New System.Drawing.Point(12, 10)
            Me.lblPhaseBadge.Name = "lblPhaseBadge"
            Me.lblPhaseBadge.Padding = New System.Windows.Forms.Padding(6, 2, 6, 2)
            Me.lblPhaseBadge.Size = New System.Drawing.Size(96, 19)
            Me.lblPhaseBadge.TabIndex = 0
            Me.lblPhaseBadge.Text = "事前スキャン中"
            '
            'lblDateCounter
            '
            Me.lblDateCounter.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblDateCounter.AutoEllipsis = True
            Me.lblDateCounter.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblDateCounter.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblDateCounter.Location = New System.Drawing.Point(142, 11)
            Me.lblDateCounter.Name = "lblDateCounter"
            Me.lblDateCounter.Size = New System.Drawing.Size(458, 18)
            Me.lblDateCounter.TabIndex = 1
            Me.lblDateCounter.Text = "対象フォルダを確認中..."
            '
            'lblPercent
            '
            Me.lblPercent.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblPercent.Font = New System.Drawing.Font("Yu Gothic UI", 11.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblPercent.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.lblPercent.Location = New System.Drawing.Point(604, 8)
            Me.lblPercent.Name = "lblPercent"
            Me.lblPercent.Size = New System.Drawing.Size(78, 22)
            Me.lblPercent.TabIndex = 2
            Me.lblPercent.Text = "0%"
            Me.lblPercent.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'progressBar
            '
            Me.progressBar.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.progressBar.Location = New System.Drawing.Point(12, 35)
            Me.progressBar.Maximum = 1000
            Me.progressBar.Name = "progressBar"
            Me.progressBar.Size = New System.Drawing.Size(670, 22)
            Me.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Marquee
            Me.progressBar.TabIndex = 3
            '
            'lblRemainingFiles
            '
            Me.lblRemainingFiles.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblRemainingFiles.AutoEllipsis = True
            Me.lblRemainingFiles.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblRemainingFiles.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.lblRemainingFiles.Location = New System.Drawing.Point(12, 63)
            Me.lblRemainingFiles.Name = "lblRemainingFiles"
            Me.lblRemainingFiles.Size = New System.Drawing.Size(670, 20)
            Me.lblRemainingFiles.TabIndex = 4
            Me.lblRemainingFiles.Text = "残りファイル数: 集計中..."
            '
            'lblBytesAndEta
            '
            Me.lblBytesAndEta.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblBytesAndEta.AutoEllipsis = True
            Me.lblBytesAndEta.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblBytesAndEta.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblBytesAndEta.Location = New System.Drawing.Point(12, 84)
            Me.lblBytesAndEta.Name = "lblBytesAndEta"
            Me.lblBytesAndEta.Size = New System.Drawing.Size(670, 18)
            Me.lblBytesAndEta.TabIndex = 5
            Me.lblBytesAndEta.Text = "容量・残り時間の目安を算出中..."
            '
            'grpCurrent
            '
            Me.grpCurrent.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpCurrent.BackColor = System.Drawing.Color.White
            Me.grpCurrent.Controls.Add(Me.lblTargetPath)
            Me.grpCurrent.Controls.Add(Me.lblCapDst)
            Me.grpCurrent.Controls.Add(Me.lblSourcePath)
            Me.grpCurrent.Controls.Add(Me.lblCapSrc)
            Me.grpCurrent.Controls.Add(Me.lblCurrentFile)
            Me.grpCurrent.Controls.Add(Me.lblCapFile)
            Me.grpCurrent.Controls.Add(Me.lblCurrentSubFolder)
            Me.grpCurrent.Controls.Add(Me.lblCapFolder)
            Me.grpCurrent.Controls.Add(Me.lblCurrentRoot)
            Me.grpCurrent.Controls.Add(Me.lblCapRoot)
            Me.grpCurrent.Controls.Add(Me.lblTransferMode)
            Me.grpCurrent.Controls.Add(Me.lblCapMode)
            Me.grpCurrent.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.grpCurrent.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.grpCurrent.Location = New System.Drawing.Point(14, 184)
            Me.grpCurrent.Name = "grpCurrent"
            Me.grpCurrent.Size = New System.Drawing.Size(696, 152)
            Me.grpCurrent.TabIndex = 2
            Me.grpCurrent.TabStop = False
            Me.grpCurrent.Text = "現在移動中の項目"
            '
            'lblCapMode
            '
            Me.lblCapMode.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapMode.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapMode.Location = New System.Drawing.Point(12, 24)
            Me.lblCapMode.Name = "lblCapMode"
            Me.lblCapMode.Size = New System.Drawing.Size(86, 18)
            Me.lblCapMode.TabIndex = 0
            Me.lblCapMode.Text = "処理方式:"
            '
            'lblTransferMode
            '
            Me.lblTransferMode.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblTransferMode.AutoEllipsis = True
            Me.lblTransferMode.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblTransferMode.Location = New System.Drawing.Point(102, 24)
            Me.lblTransferMode.Name = "lblTransferMode"
            Me.lblTransferMode.Size = New System.Drawing.Size(220, 18)
            Me.lblTransferMode.TabIndex = 1
            Me.lblTransferMode.Text = "-"
            '
            'lblCapRoot
            '
            Me.lblCapRoot.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapRoot.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapRoot.Location = New System.Drawing.Point(334, 24)
            Me.lblCapRoot.Name = "lblCapRoot"
            Me.lblCapRoot.Size = New System.Drawing.Size(86, 18)
            Me.lblCapRoot.TabIndex = 2
            Me.lblCapRoot.Text = "対象ルート:"
            '
            'lblCurrentRoot
            '
            Me.lblCurrentRoot.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCurrentRoot.AutoEllipsis = True
            Me.lblCurrentRoot.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCurrentRoot.ForeColor = System.Drawing.Color.FromArgb(CType(CType(3, Byte), Integer), CType(CType(105, Byte), Integer), CType(CType(161, Byte), Integer))
            Me.lblCurrentRoot.Location = New System.Drawing.Point(424, 24)
            Me.lblCurrentRoot.Name = "lblCurrentRoot"
            Me.lblCurrentRoot.Size = New System.Drawing.Size(260, 18)
            Me.lblCurrentRoot.TabIndex = 3
            Me.lblCurrentRoot.Text = "-"
            '
            'lblCapFolder
            '
            Me.lblCapFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapFolder.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapFolder.Location = New System.Drawing.Point(12, 48)
            Me.lblCapFolder.Name = "lblCapFolder"
            Me.lblCapFolder.Size = New System.Drawing.Size(86, 18)
            Me.lblCapFolder.TabIndex = 4
            Me.lblCapFolder.Text = "子フォルダ:"
            '
            'lblCurrentSubFolder
            '
            Me.lblCurrentSubFolder.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCurrentSubFolder.AutoEllipsis = True
            Me.lblCurrentSubFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblCurrentSubFolder.Location = New System.Drawing.Point(102, 48)
            Me.lblCurrentSubFolder.Name = "lblCurrentSubFolder"
            Me.lblCurrentSubFolder.Size = New System.Drawing.Size(582, 18)
            Me.lblCurrentSubFolder.TabIndex = 5
            Me.lblCurrentSubFolder.Text = "-"
            '
            'lblCapFile
            '
            Me.lblCapFile.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapFile.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapFile.Location = New System.Drawing.Point(12, 72)
            Me.lblCapFile.Name = "lblCapFile"
            Me.lblCapFile.Size = New System.Drawing.Size(86, 18)
            Me.lblCapFile.TabIndex = 6
            Me.lblCapFile.Text = "現在ファイル:"
            '
            'lblCurrentFile
            '
            Me.lblCurrentFile.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCurrentFile.AutoEllipsis = True
            Me.lblCurrentFile.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCurrentFile.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.lblCurrentFile.Location = New System.Drawing.Point(102, 71)
            Me.lblCurrentFile.Name = "lblCurrentFile"
            Me.lblCurrentFile.Size = New System.Drawing.Size(582, 20)
            Me.lblCurrentFile.TabIndex = 7
            Me.lblCurrentFile.Text = "-"
            '
            'lblCapSrc
            '
            Me.lblCapSrc.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapSrc.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapSrc.Location = New System.Drawing.Point(12, 98)
            Me.lblCapSrc.Name = "lblCapSrc"
            Me.lblCapSrc.Size = New System.Drawing.Size(86, 18)
            Me.lblCapSrc.TabIndex = 8
            Me.lblCapSrc.Text = "移動元:"
            '
            'lblSourcePath
            '
            Me.lblSourcePath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSourcePath.AutoEllipsis = True
            Me.lblSourcePath.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblSourcePath.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblSourcePath.Location = New System.Drawing.Point(102, 98)
            Me.lblSourcePath.Name = "lblSourcePath"
            Me.lblSourcePath.Size = New System.Drawing.Size(582, 18)
            Me.lblSourcePath.TabIndex = 9
            Me.lblSourcePath.Text = "-"
            '
            'lblCapDst
            '
            Me.lblCapDst.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCapDst.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCapDst.Location = New System.Drawing.Point(12, 122)
            Me.lblCapDst.Name = "lblCapDst"
            Me.lblCapDst.Size = New System.Drawing.Size(86, 18)
            Me.lblCapDst.TabIndex = 10
            Me.lblCapDst.Text = "移動先:"
            '
            'lblTargetPath
            '
            Me.lblTargetPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblTargetPath.AutoEllipsis = True
            Me.lblTargetPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblTargetPath.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.lblTargetPath.Location = New System.Drawing.Point(102, 122)
            Me.lblTargetPath.Name = "lblTargetPath"
            Me.lblTargetPath.Size = New System.Drawing.Size(582, 18)
            Me.lblTargetPath.TabIndex = 11
            Me.lblTargetPath.Text = "-"
            '
            'lblLogCaption
            '
            Me.lblLogCaption.AutoSize = True
            Me.lblLogCaption.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblLogCaption.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblLogCaption.Location = New System.Drawing.Point(14, 342)
            Me.lblLogCaption.Name = "lblLogCaption"
            Me.lblLogCaption.Size = New System.Drawing.Size(68, 15)
            Me.lblLogCaption.TabIndex = 3
            Me.lblLogCaption.Text = "移動ログ:"
            '
            'txtLog
            '
            Me.txtLog.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(255, Byte), Integer), CType(CType(255, Byte), Integer), CType(CType(255, Byte), Integer))
            Me.txtLog.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLog.Location = New System.Drawing.Point(14, 360)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(696, 86)
            Me.txtLog.TabIndex = 4
            '
            'pnlFooter
            '
            Me.pnlFooter.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.pnlFooter.Controls.Add(Me.btnCancelOrClose)
            Me.pnlFooter.Controls.Add(Me.lblCancelNote)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 456)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(724, 48)
            Me.pnlFooter.TabIndex = 5
            '
            'lblCancelNote
            '
            Me.lblCancelNote.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblCancelNote.Font = New System.Drawing.Font("Yu Gothic UI", 8.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblCancelNote.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblCancelNote.Location = New System.Drawing.Point(14, 15)
            Me.lblCancelNote.Name = "lblCancelNote"
            Me.lblCancelNote.Size = New System.Drawing.Size(574, 18)
            Me.lblCancelNote.TabIndex = 0
            Me.lblCancelNote.Text = "※移動中も他画面の操作が可能です。「中止」してもコピー途中の移動元は削除されず保護されます。"
            '
            'btnCancelOrClose
            '
            Me.btnCancelOrClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCancelOrClose.BackColor = System.Drawing.Color.FromArgb(CType(CType(220, Byte), Integer), CType(CType(38, Byte), Integer), CType(CType(38, Byte), Integer))
            Me.btnCancelOrClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCancelOrClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnCancelOrClose.ForeColor = System.Drawing.Color.White
            Me.btnCancelOrClose.Location = New System.Drawing.Point(598, 9)
            Me.btnCancelOrClose.Name = "btnCancelOrClose"
            Me.btnCancelOrClose.Size = New System.Drawing.Size(112, 30)
            Me.btnCancelOrClose.TabIndex = 1
            Me.btnCancelOrClose.Text = "中止"
            Me.btnCancelOrClose.UseVisualStyleBackColor = False
            '
            'tmrRefresh
            '
            Me.tmrRefresh.Interval = 80
            '
            'ArchiveMoveProgressDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.ClientSize = New System.Drawing.Size(724, 504)
            Me.Controls.Add(Me.pnlFooter)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.lblLogCaption)
            Me.Controls.Add(Me.grpCurrent)
            Me.Controls.Add(Me.pnlProgress)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MaximizeBox = False
            Me.MinimizeBox = True
            Me.MinimumSize = New System.Drawing.Size(640, 440)
            Me.Name = "ArchiveMoveProgressDialog"
            Me.ShowInTaskbar = True
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "アーカイブ移動の進捗"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlProgress.ResumeLayout(False)
            Me.pnlProgress.PerformLayout()
            Me.grpCurrent.ResumeLayout(False)
            Me.pnlFooter.ResumeLayout(False)
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblHeaderTitle As System.Windows.Forms.Label
        Friend WithEvents lblHeaderSub As System.Windows.Forms.Label
        Friend WithEvents pnlProgress As System.Windows.Forms.Panel
        Friend WithEvents lblPhaseBadge As System.Windows.Forms.Label
        Friend WithEvents lblDateCounter As System.Windows.Forms.Label
        Friend WithEvents lblPercent As System.Windows.Forms.Label
        Friend WithEvents progressBar As System.Windows.Forms.ProgressBar
        Friend WithEvents lblRemainingFiles As System.Windows.Forms.Label
        Friend WithEvents lblBytesAndEta As System.Windows.Forms.Label
        Friend WithEvents grpCurrent As System.Windows.Forms.GroupBox
        Friend WithEvents lblCapMode As System.Windows.Forms.Label
        Friend WithEvents lblTransferMode As System.Windows.Forms.Label
        Friend WithEvents lblCapRoot As System.Windows.Forms.Label
        Friend WithEvents lblCurrentRoot As System.Windows.Forms.Label
        Friend WithEvents lblCapFolder As System.Windows.Forms.Label
        Friend WithEvents lblCurrentSubFolder As System.Windows.Forms.Label
        Friend WithEvents lblCapFile As System.Windows.Forms.Label
        Friend WithEvents lblCurrentFile As System.Windows.Forms.Label
        Friend WithEvents lblCapSrc As System.Windows.Forms.Label
        Friend WithEvents lblSourcePath As System.Windows.Forms.Label
        Friend WithEvents lblCapDst As System.Windows.Forms.Label
        Friend WithEvents lblTargetPath As System.Windows.Forms.Label
        Friend WithEvents lblLogCaption As System.Windows.Forms.Label
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents lblCancelNote As System.Windows.Forms.Label
        Friend WithEvents btnCancelOrClose As System.Windows.Forms.Button
        Friend WithEvents tmrRefresh As System.Windows.Forms.Timer

    End Class

End Namespace
