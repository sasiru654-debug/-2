Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class SampleImageViewerDialog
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
            Me.pnlTop = New System.Windows.Forms.Panel()
            Me.lblSourceBadge = New System.Windows.Forms.Label()
            Me.lblFileTitle = New System.Windows.Forms.Label()
            Me.lblMetaInfo = New System.Windows.Forms.Label()
            Me.pnlCanvas = New System.Windows.Forms.Panel()
            Me.lblStatus = New System.Windows.Forms.Label()
            Me.picViewer = New System.Windows.Forms.PictureBox()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.btnPrev = New System.Windows.Forms.Button()
            Me.btnNext = New System.Windows.Forms.Button()
            Me.btnOpenExternal = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlTop.SuspendLayout()
            Me.pnlCanvas.SuspendLayout()
            CType(Me.picViewer, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlBottom.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlTop
            '
            Me.pnlTop.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.pnlTop.Controls.Add(Me.lblMetaInfo)
            Me.pnlTop.Controls.Add(Me.lblFileTitle)
            Me.pnlTop.Controls.Add(Me.lblSourceBadge)
            Me.pnlTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlTop.Name = "pnlTop"
            Me.pnlTop.Size = New System.Drawing.Size(980, 44)
            Me.pnlTop.TabIndex = 0
            '
            'lblSourceBadge
            '
            Me.lblSourceBadge.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.lblSourceBadge.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblSourceBadge.ForeColor = System.Drawing.Color.White
            Me.lblSourceBadge.Location = New System.Drawing.Point(14, 11)
            Me.lblSourceBadge.Name = "lblSourceBadge"
            Me.lblSourceBadge.Size = New System.Drawing.Size(76, 22)
            Me.lblSourceBadge.TabIndex = 0
            Me.lblSourceBadge.Text = "現像後"
            Me.lblSourceBadge.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            '
            'lblFileTitle
            '
            Me.lblFileTitle.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblFileTitle.AutoEllipsis = True
            Me.lblFileTitle.Font = New System.Drawing.Font("Yu Gothic UI", 10.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblFileTitle.ForeColor = System.Drawing.Color.White
            Me.lblFileTitle.Location = New System.Drawing.Point(98, 10)
            Me.lblFileTitle.Name = "lblFileTitle"
            Me.lblFileTitle.Size = New System.Drawing.Size(560, 24)
            Me.lblFileTitle.TabIndex = 1
            Me.lblFileTitle.Text = ""
            Me.lblFileTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'lblMetaInfo
            '
            Me.lblMetaInfo.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblMetaInfo.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblMetaInfo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblMetaInfo.Location = New System.Drawing.Point(666, 10)
            Me.lblMetaInfo.Name = "lblMetaInfo"
            Me.lblMetaInfo.Size = New System.Drawing.Size(300, 24)
            Me.lblMetaInfo.TabIndex = 2
            Me.lblMetaInfo.Text = ""
            Me.lblMetaInfo.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'pnlCanvas
            '
            Me.pnlCanvas.BackColor = System.Drawing.Color.FromArgb(CType(CType(11, Byte), Integer), CType(CType(17, Byte), Integer), CType(CType(32, Byte), Integer))
            Me.pnlCanvas.Controls.Add(Me.lblStatus)
            Me.pnlCanvas.Controls.Add(Me.picViewer)
            Me.pnlCanvas.Dock = System.Windows.Forms.DockStyle.Fill
            Me.pnlCanvas.Location = New System.Drawing.Point(0, 44)
            Me.pnlCanvas.Name = "pnlCanvas"
            Me.pnlCanvas.Padding = New System.Windows.Forms.Padding(12)
            Me.pnlCanvas.Size = New System.Drawing.Size(980, 660)
            Me.pnlCanvas.TabIndex = 1
            '
            'lblStatus
            '
            Me.lblStatus.BackColor = System.Drawing.Color.Transparent
            Me.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lblStatus.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(148, Byte), Integer), CType(CType(163, Byte), Integer), CType(CType(184, Byte), Integer))
            Me.lblStatus.Location = New System.Drawing.Point(12, 12)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(956, 636)
            Me.lblStatus.TabIndex = 1
            Me.lblStatus.Text = "画像を読み込み中..."
            Me.lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.lblStatus.Visible = False
            '
            'picViewer
            '
            Me.picViewer.BackColor = System.Drawing.Color.FromArgb(CType(CType(11, Byte), Integer), CType(CType(17, Byte), Integer), CType(CType(32, Byte), Integer))
            Me.picViewer.Dock = System.Windows.Forms.DockStyle.Fill
            Me.picViewer.Location = New System.Drawing.Point(12, 12)
            Me.picViewer.Name = "picViewer"
            Me.picViewer.Size = New System.Drawing.Size(956, 636)
            Me.picViewer.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picViewer.TabIndex = 0
            Me.picViewer.TabStop = False
            '
            'pnlBottom
            '
            Me.pnlBottom.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.pnlBottom.Controls.Add(Me.btnClose)
            Me.pnlBottom.Controls.Add(Me.btnOpenExternal)
            Me.pnlBottom.Controls.Add(Me.btnNext)
            Me.pnlBottom.Controls.Add(Me.btnPrev)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 704)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(980, 56)
            Me.pnlBottom.TabIndex = 2
            '
            'btnPrev
            '
            Me.btnPrev.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnPrev.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnPrev.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnPrev.ForeColor = System.Drawing.Color.White
            Me.btnPrev.Location = New System.Drawing.Point(16, 11)
            Me.btnPrev.Name = "btnPrev"
            Me.btnPrev.Size = New System.Drawing.Size(124, 34)
            Me.btnPrev.TabIndex = 0
            Me.btnPrev.Text = "◀ 前へ (←)"
            Me.btnPrev.UseVisualStyleBackColor = False
            '
            'btnNext
            '
            Me.btnNext.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnNext.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnNext.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnNext.ForeColor = System.Drawing.Color.White
            Me.btnNext.Location = New System.Drawing.Point(150, 11)
            Me.btnNext.Name = "btnNext"
            Me.btnNext.Size = New System.Drawing.Size(124, 34)
            Me.btnNext.TabIndex = 1
            Me.btnNext.Text = "次へ ▶ (→)"
            Me.btnNext.UseVisualStyleBackColor = False
            '
            'btnOpenExternal
            '
            Me.btnOpenExternal.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenExternal.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(64, Byte), Integer), CType(CType(175, Byte), Integer))
            Me.btnOpenExternal.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenExternal.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenExternal.ForeColor = System.Drawing.Color.White
            Me.btnOpenExternal.Location = New System.Drawing.Point(710, 11)
            Me.btnOpenExternal.Name = "btnOpenExternal"
            Me.btnOpenExternal.Size = New System.Drawing.Size(146, 34)
            Me.btnOpenExternal.TabIndex = 2
            Me.btnOpenExternal.Text = "既定アプリで開く"
            Me.btnOpenExternal.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.BackColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnClose.ForeColor = System.Drawing.Color.White
            Me.btnClose.Location = New System.Drawing.Point(864, 11)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(100, 34)
            Me.btnClose.TabIndex = 3
            Me.btnClose.Text = "閉じる (Esc)"
            Me.btnClose.UseVisualStyleBackColor = False
            '
            'SampleImageViewerDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.FromArgb(CType(CType(11, Byte), Integer), CType(CType(17, Byte), Integer), CType(CType(32, Byte), Integer))
            Me.ClientSize = New System.Drawing.Size(980, 760)
            Me.Controls.Add(Me.pnlCanvas)
            Me.Controls.Add(Me.pnlBottom)
            Me.Controls.Add(Me.pnlTop)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.KeyPreview = True
            Me.MinimumSize = New System.Drawing.Size(640, 480)
            Me.Name = "SampleImageViewerDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "サンプル画像 拡大プレビュー"
            Me.pnlTop.ResumeLayout(False)
            Me.pnlCanvas.ResumeLayout(False)
            CType(Me.picViewer, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlBottom.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlTop As System.Windows.Forms.Panel
        Friend WithEvents lblSourceBadge As System.Windows.Forms.Label
        Friend WithEvents lblFileTitle As System.Windows.Forms.Label
        Friend WithEvents lblMetaInfo As System.Windows.Forms.Label
        Friend WithEvents pnlCanvas As System.Windows.Forms.Panel
        Friend WithEvents lblStatus As System.Windows.Forms.Label
        Friend WithEvents picViewer As System.Windows.Forms.PictureBox
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents btnPrev As System.Windows.Forms.Button
        Friend WithEvents btnNext As System.Windows.Forms.Button
        Friend WithEvents btnOpenExternal As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
