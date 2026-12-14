Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class LogViewerDialog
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
            Me.lblLogDirInfo = New System.Windows.Forms.Label()
            Me.pnlControls = New System.Windows.Forms.Panel()
            Me.btnTodayError = New System.Windows.Forms.Button()
            Me.btnLatestDebug = New System.Windows.Forms.Button()
            Me.btnTodayProcess = New System.Windows.Forms.Button()
            Me.lblFileSelect = New System.Windows.Forms.Label()
            Me.cmbLogFiles = New System.Windows.Forms.ComboBox()
            Me.lblLevel = New System.Windows.Forms.Label()
            Me.cmbLevel = New System.Windows.Forms.ComboBox()
            Me.lblKeyword = New System.Windows.Forms.Label()
            Me.txtKeyword = New System.Windows.Forms.TextBox()
            Me.btnRefresh = New System.Windows.Forms.Button()
            Me.txtLogContent = New System.Windows.Forms.TextBox()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.lblFooterStatus = New System.Windows.Forms.Label()
            Me.btnCopyLog = New System.Windows.Forms.Button()
            Me.btnOpenLogFolder = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.pnlControls.SuspendLayout()
            Me.pnlFooter.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.lblLogDirInfo)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(940, 56)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(16, 7)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(260, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "動作ログ・エラーログ確認 (PhotoTools)"
            '
            'lblLogDirInfo
            '
            Me.lblLogDirInfo.AutoSize = True
            Me.lblLogDirInfo.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.lblLogDirInfo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblLogDirInfo.Location = New System.Drawing.Point(16, 32)
            Me.lblLogDirInfo.Name = "lblLogDirInfo"
            Me.lblLogDirInfo.Size = New System.Drawing.Size(340, 14)
            Me.lblLogDirInfo.TabIndex = 1
            Me.lblLogDirInfo.Text = "ログフォルダ: D:\PhotoTools\data\logs"
            '
            'pnlControls
            '
            Me.pnlControls.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.pnlControls.Controls.Add(Me.btnRefresh)
            Me.pnlControls.Controls.Add(Me.txtKeyword)
            Me.pnlControls.Controls.Add(Me.lblKeyword)
            Me.pnlControls.Controls.Add(Me.cmbLevel)
            Me.pnlControls.Controls.Add(Me.lblLevel)
            Me.pnlControls.Controls.Add(Me.cmbLogFiles)
            Me.pnlControls.Controls.Add(Me.lblFileSelect)
            Me.pnlControls.Controls.Add(Me.btnTodayProcess)
            Me.pnlControls.Controls.Add(Me.btnLatestDebug)
            Me.pnlControls.Controls.Add(Me.btnTodayError)
            Me.pnlControls.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlControls.Location = New System.Drawing.Point(0, 56)
            Me.pnlControls.Name = "pnlControls"
            Me.pnlControls.Size = New System.Drawing.Size(940, 76)
            Me.pnlControls.TabIndex = 1
            '
            'btnTodayError
            '
            Me.btnTodayError.BackColor = System.Drawing.Color.FromArgb(CType(CType(185, Byte), Integer), CType(CType(28, Byte), Integer), CType(CType(28, Byte), Integer))
            Me.btnTodayError.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnTodayError.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnTodayError.ForeColor = System.Drawing.Color.White
            Me.btnTodayError.Location = New System.Drawing.Point(14, 10)
            Me.btnTodayError.Name = "btnTodayError"
            Me.btnTodayError.Size = New System.Drawing.Size(134, 28)
            Me.btnTodayError.TabIndex = 0
            Me.btnTodayError.Text = "本日のエラーログ"
            Me.btnTodayError.UseVisualStyleBackColor = False
            '
            'btnLatestDebug
            '
            Me.btnLatestDebug.BackColor = System.Drawing.Color.FromArgb(CType(CType(180, Byte), Integer), CType(CType(83, Byte), Integer), CType(CType(9, Byte), Integer))
            Me.btnLatestDebug.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLatestDebug.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnLatestDebug.ForeColor = System.Drawing.Color.White
            Me.btnLatestDebug.Location = New System.Drawing.Point(154, 10)
            Me.btnLatestDebug.Name = "btnLatestDebug"
            Me.btnLatestDebug.Size = New System.Drawing.Size(148, 28)
            Me.btnLatestDebug.TabIndex = 1
            Me.btnLatestDebug.Text = "最新エラーダンプ"
            Me.btnLatestDebug.UseVisualStyleBackColor = False
            '
            'btnTodayProcess
            '
            Me.btnTodayProcess.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
            Me.btnTodayProcess.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnTodayProcess.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.btnTodayProcess.ForeColor = System.Drawing.Color.White
            Me.btnTodayProcess.Location = New System.Drawing.Point(308, 10)
            Me.btnTodayProcess.Name = "btnTodayProcess"
            Me.btnTodayProcess.Size = New System.Drawing.Size(134, 28)
            Me.btnTodayProcess.TabIndex = 2
            Me.btnTodayProcess.Text = "本日の動作ログ"
            Me.btnTodayProcess.UseVisualStyleBackColor = False
            '
            'lblFileSelect
            '
            Me.lblFileSelect.AutoSize = True
            Me.lblFileSelect.Location = New System.Drawing.Point(456, 16)
            Me.lblFileSelect.Name = "lblFileSelect"
            Me.lblFileSelect.Size = New System.Drawing.Size(52, 15)
            Me.lblFileSelect.TabIndex = 3
            Me.lblFileSelect.Text = "ファイル:"
            '
            'cmbLogFiles
            '
            Me.cmbLogFiles.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbLogFiles.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbLogFiles.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.cmbLogFiles.Location = New System.Drawing.Point(512, 12)
            Me.cmbLogFiles.Name = "cmbLogFiles"
            Me.cmbLogFiles.Size = New System.Drawing.Size(412, 22)
            Me.cmbLogFiles.TabIndex = 4
            '
            'lblLevel
            '
            Me.lblLevel.AutoSize = True
            Me.lblLevel.Location = New System.Drawing.Point(14, 48)
            Me.lblLevel.Name = "lblLevel"
            Me.lblLevel.Size = New System.Drawing.Size(44, 15)
            Me.lblLevel.TabIndex = 5
            Me.lblLevel.Text = "レベル:"
            '
            'cmbLevel
            '
            Me.cmbLevel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbLevel.Location = New System.Drawing.Point(62, 44)
            Me.cmbLevel.Name = "cmbLevel"
            Me.cmbLevel.Size = New System.Drawing.Size(116, 23)
            Me.cmbLevel.TabIndex = 6
            '
            'lblKeyword
            '
            Me.lblKeyword.AutoSize = True
            Me.lblKeyword.Location = New System.Drawing.Point(190, 48)
            Me.lblKeyword.Name = "lblKeyword"
            Me.lblKeyword.Size = New System.Drawing.Size(60, 15)
            Me.lblKeyword.TabIndex = 7
            Me.lblKeyword.Text = "キーワード:"
            '
            'txtKeyword
            '
            Me.txtKeyword.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtKeyword.Location = New System.Drawing.Point(254, 44)
            Me.txtKeyword.Name = "txtKeyword"
            Me.txtKeyword.PlaceholderText = "モジュール名・エラー文言などで絞り込み..."
            Me.txtKeyword.Size = New System.Drawing.Size(556, 23)
            Me.txtKeyword.TabIndex = 8
            '
            'btnRefresh
            '
            Me.btnRefresh.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnRefresh.Location = New System.Drawing.Point(820, 43)
            Me.btnRefresh.Name = "btnRefresh"
            Me.btnRefresh.Size = New System.Drawing.Size(104, 25)
            Me.btnRefresh.TabIndex = 9
            Me.btnRefresh.Text = "最新に更新"
            Me.btnRefresh.UseVisualStyleBackColor = True
            '
            'txtLogContent
            '
            Me.txtLogContent.BackColor = System.Drawing.Color.White
            Me.txtLogContent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.txtLogContent.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtLogContent.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtLogContent.Location = New System.Drawing.Point(0, 132)
            Me.txtLogContent.Multiline = True
            Me.txtLogContent.Name = "txtLogContent"
            Me.txtLogContent.ReadOnly = True
            Me.txtLogContent.ScrollBars = System.Windows.Forms.ScrollBars.Both
            Me.txtLogContent.Size = New System.Drawing.Size(940, 434)
            Me.txtLogContent.TabIndex = 2
            Me.txtLogContent.WordWrap = False
            '
            'pnlFooter
            '
            Me.pnlFooter.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.pnlFooter.Controls.Add(Me.btnClose)
            Me.pnlFooter.Controls.Add(Me.btnOpenLogFolder)
            Me.pnlFooter.Controls.Add(Me.btnCopyLog)
            Me.pnlFooter.Controls.Add(Me.lblFooterStatus)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 566)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(940, 54)
            Me.pnlFooter.TabIndex = 3
            '
            'lblFooterStatus
            '
            Me.lblFooterStatus.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblFooterStatus.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblFooterStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblFooterStatus.Location = New System.Drawing.Point(14, 18)
            Me.lblFooterStatus.Name = "lblFooterStatus"
            Me.lblFooterStatus.Size = New System.Drawing.Size(458, 20)
            Me.lblFooterStatus.TabIndex = 0
            Me.lblFooterStatus.Text = "待機中"
            '
            'btnCopyLog
            '
            Me.btnCopyLog.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCopyLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(37, Byte), Integer), CType(CType(99, Byte), Integer), CType(CType(235, Byte), Integer))
            Me.btnCopyLog.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCopyLog.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnCopyLog.ForeColor = System.Drawing.Color.White
            Me.btnCopyLog.Location = New System.Drawing.Point(482, 11)
            Me.btnCopyLog.Name = "btnCopyLog"
            Me.btnCopyLog.Size = New System.Drawing.Size(166, 32)
            Me.btnCopyLog.TabIndex = 1
            Me.btnCopyLog.Text = "表示中ログをコピー"
            Me.btnCopyLog.UseVisualStyleBackColor = False
            '
            'btnOpenLogFolder
            '
            Me.btnOpenLogFolder.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenLogFolder.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.btnOpenLogFolder.Location = New System.Drawing.Point(656, 11)
            Me.btnOpenLogFolder.Name = "btnOpenLogFolder"
            Me.btnOpenLogFolder.Size = New System.Drawing.Size(160, 32)
            Me.btnOpenLogFolder.TabIndex = 2
            Me.btnOpenLogFolder.Text = "ログフォルダを開く"
            Me.btnOpenLogFolder.UseVisualStyleBackColor = True
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.btnClose.Location = New System.Drawing.Point(824, 11)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(100, 32)
            Me.btnClose.TabIndex = 3
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'LogViewerDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnClose
            Me.ClientSize = New System.Drawing.Size(940, 620)
            Me.Controls.Add(Me.txtLogContent)
            Me.Controls.Add(Me.pnlControls)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlFooter)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(760, 480)
            Me.Name = "LogViewerDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "動作ログ・エラーログ確認"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.pnlControls.ResumeLayout(False)
            Me.pnlControls.PerformLayout()
            Me.pnlFooter.ResumeLayout(False)
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblLogDirInfo As System.Windows.Forms.Label
        Friend WithEvents pnlControls As System.Windows.Forms.Panel
        Friend WithEvents btnTodayError As System.Windows.Forms.Button
        Friend WithEvents btnLatestDebug As System.Windows.Forms.Button
        Friend WithEvents btnTodayProcess As System.Windows.Forms.Button
        Friend WithEvents lblFileSelect As System.Windows.Forms.Label
        Friend WithEvents cmbLogFiles As System.Windows.Forms.ComboBox
        Friend WithEvents lblLevel As System.Windows.Forms.Label
        Friend WithEvents cmbLevel As System.Windows.Forms.ComboBox
        Friend WithEvents lblKeyword As System.Windows.Forms.Label
        Friend WithEvents txtKeyword As System.Windows.Forms.TextBox
        Friend WithEvents btnRefresh As System.Windows.Forms.Button
        Friend WithEvents txtLogContent As System.Windows.Forms.TextBox
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents lblFooterStatus As System.Windows.Forms.Label
        Friend WithEvents btnCopyLog As System.Windows.Forms.Button
        Friend WithEvents btnOpenLogFolder As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
    End Class

End Namespace
