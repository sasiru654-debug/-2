Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class ErrorReportDialog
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
            Me.lblHeaderTitle = New System.Windows.Forms.Label()
            Me.lblHeaderSub = New System.Windows.Forms.Label()
            Me.pnlSummary = New System.Windows.Forms.Panel()
            Me.lblMessage = New System.Windows.Forms.Label()
            Me.lblLogPath = New System.Windows.Forms.Label()
            Me.txtDetails = New System.Windows.Forms.TextBox()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.lblCopyFeedback = New System.Windows.Forms.Label()
            Me.btnCopy = New System.Windows.Forms.Button()
            Me.btnOpenLogDir = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.pnlSummary.SuspendLayout()
            Me.pnlFooter.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(153, Byte), Integer), CType(CType(27, Byte), Integer), CType(CType(27, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.lblHeaderSub)
            Me.pnlHeader.Controls.Add(Me.lblHeaderTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(680, 58)
            Me.pnlHeader.TabIndex = 0
            '
            'lblHeaderTitle
            '
            Me.lblHeaderTitle.AutoSize = True
            Me.lblHeaderTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold)
            Me.lblHeaderTitle.ForeColor = System.Drawing.Color.White
            Me.lblHeaderTitle.Location = New System.Drawing.Point(16, 8)
            Me.lblHeaderTitle.Name = "lblHeaderTitle"
            Me.lblHeaderTitle.Size = New System.Drawing.Size(180, 21)
            Me.lblHeaderTitle.TabIndex = 0
            Me.lblHeaderTitle.Text = "エラーが発生しました"
            '
            'lblHeaderSub
            '
            Me.lblHeaderSub.AutoSize = True
            Me.lblHeaderSub.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblHeaderSub.ForeColor = System.Drawing.Color.FromArgb(CType(CType(254, Byte), Integer), CType(CType(226, Byte), Integer), CType(CType(226, Byte), Integer))
            Me.lblHeaderSub.Location = New System.Drawing.Point(16, 33)
            Me.lblHeaderSub.Name = "lblHeaderSub"
            Me.lblHeaderSub.Size = New System.Drawing.Size(380, 15)
            Me.lblHeaderSub.TabIndex = 1
            Me.lblHeaderSub.Text = "エラー詳細は自動でログファイルへ保存されました。「エラー内容をコピー」で共有できます。"
            '
            'pnlSummary
            '
            Me.pnlSummary.BackColor = System.Drawing.Color.White
            Me.pnlSummary.Controls.Add(Me.lblLogPath)
            Me.pnlSummary.Controls.Add(Me.lblMessage)
            Me.pnlSummary.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlSummary.Location = New System.Drawing.Point(0, 58)
            Me.pnlSummary.Name = "pnlSummary"
            Me.pnlSummary.Padding = New System.Windows.Forms.Padding(16, 10, 16, 8)
            Me.pnlSummary.Size = New System.Drawing.Size(680, 74)
            Me.pnlSummary.TabIndex = 1
            '
            'lblMessage
            '
            Me.lblMessage.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblMessage.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblMessage.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblMessage.Location = New System.Drawing.Point(16, 10)
            Me.lblMessage.Name = "lblMessage"
            Me.lblMessage.Size = New System.Drawing.Size(648, 36)
            Me.lblMessage.TabIndex = 0
            Me.lblMessage.Text = "処理中にエラーが発生しました。"
            '
            'lblLogPath
            '
            Me.lblLogPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblLogPath.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.lblLogPath.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblLogPath.Location = New System.Drawing.Point(16, 48)
            Me.lblLogPath.Name = "lblLogPath"
            Me.lblLogPath.Size = New System.Drawing.Size(648, 20)
            Me.lblLogPath.TabIndex = 1
            Me.lblLogPath.Text = "保存先ログ:"
            '
            'txtDetails
            '
            Me.txtDetails.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.txtDetails.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.txtDetails.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtDetails.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtDetails.Location = New System.Drawing.Point(0, 132)
            Me.txtDetails.Multiline = True
            Me.txtDetails.Name = "txtDetails"
            Me.txtDetails.ReadOnly = True
            Me.txtDetails.ScrollBars = System.Windows.Forms.ScrollBars.Both
            Me.txtDetails.Size = New System.Drawing.Size(680, 256)
            Me.txtDetails.TabIndex = 2
            Me.txtDetails.WordWrap = False
            '
            'pnlFooter
            '
            Me.pnlFooter.BackColor = System.Drawing.Color.White
            Me.pnlFooter.Controls.Add(Me.lblCopyFeedback)
            Me.pnlFooter.Controls.Add(Me.btnCopy)
            Me.pnlFooter.Controls.Add(Me.btnOpenLogDir)
            Me.pnlFooter.Controls.Add(Me.btnClose)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 388)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(680, 52)
            Me.pnlFooter.TabIndex = 3
            '
            'btnCopy
            '
            Me.btnCopy.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
            Me.btnCopy.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCopy.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnCopy.ForeColor = System.Drawing.Color.White
            Me.btnCopy.Location = New System.Drawing.Point(16, 10)
            Me.btnCopy.Name = "btnCopy"
            Me.btnCopy.Size = New System.Drawing.Size(166, 32)
            Me.btnCopy.TabIndex = 0
            Me.btnCopy.Text = "エラー内容をコピー"
            Me.btnCopy.UseVisualStyleBackColor = False
            '
            'btnOpenLogDir
            '
            Me.btnOpenLogDir.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenLogDir.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.btnOpenLogDir.Location = New System.Drawing.Point(190, 10)
            Me.btnOpenLogDir.Name = "btnOpenLogDir"
            Me.btnOpenLogDir.Size = New System.Drawing.Size(148, 32)
            Me.btnOpenLogDir.TabIndex = 1
            Me.btnOpenLogDir.Text = "ログフォルダを開く"
            Me.btnOpenLogDir.UseVisualStyleBackColor = True
            '
            'lblCopyFeedback
            '
            Me.lblCopyFeedback.AutoSize = True
            Me.lblCopyFeedback.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblCopyFeedback.ForeColor = System.Drawing.Color.FromArgb(CType(CType(5, Byte), Integer), CType(CType(150, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblCopyFeedback.Location = New System.Drawing.Point(348, 17)
            Me.lblCopyFeedback.Name = "lblCopyFeedback"
            Me.lblCopyFeedback.Size = New System.Drawing.Size(0, 15)
            Me.lblCopyFeedback.TabIndex = 2
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.btnClose.Location = New System.Drawing.Point(568, 10)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(96, 32)
            Me.btnClose.TabIndex = 3
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'ErrorReportDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnClose
            Me.ClientSize = New System.Drawing.Size(680, 440)
            Me.Controls.Add(Me.txtDetails)
            Me.Controls.Add(Me.pnlSummary)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlFooter)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(560, 360)
            Me.Name = "ErrorReportDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "PhotoTools エラー詳細"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlSummary.ResumeLayout(False)
            Me.pnlFooter.ResumeLayout(False)
            Me.pnlFooter.PerformLayout()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblHeaderTitle As System.Windows.Forms.Label
        Friend WithEvents lblHeaderSub As System.Windows.Forms.Label
        Friend WithEvents pnlSummary As System.Windows.Forms.Panel
        Friend WithEvents lblMessage As System.Windows.Forms.Label
        Friend WithEvents lblLogPath As System.Windows.Forms.Label
        Friend WithEvents txtDetails As System.Windows.Forms.TextBox
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents lblCopyFeedback As System.Windows.Forms.Label
        Friend WithEvents btnCopy As System.Windows.Forms.Button
        Friend WithEvents btnOpenLogDir As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
    End Class

End Namespace
