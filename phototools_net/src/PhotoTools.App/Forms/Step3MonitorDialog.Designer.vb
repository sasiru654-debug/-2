Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class Step3MonitorDialog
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
            Me.pnlTop = New System.Windows.Forms.Panel()
            Me.btnToggleMonitor = New System.Windows.Forms.Button()
            Me.btnRunOnce = New System.Windows.Forms.Button()
            Me.chkOverwrite = New System.Windows.Forms.CheckBox()
            Me.lblMonitorState = New System.Windows.Forms.Label()
            Me.pnlOutputMove = New System.Windows.Forms.Panel()
            Me.chkAutoMoveOutput = New System.Windows.Forms.CheckBox()
            Me.btnMoveOutputNow = New System.Windows.Forms.Button()
            Me.btnOpenOutput = New System.Windows.Forms.Button()
            Me.lblOutputPathInfo = New System.Windows.Forms.Label()
            Me.lblHoldHeader = New System.Windows.Forms.Label()
            Me.lvHold = New System.Windows.Forms.ListView()
            Me.colFile = New System.Windows.Forms.ColumnHeader()
            Me.colReason = New System.Windows.Forms.ColumnHeader()
            Me.colTime = New System.Windows.Forms.ColumnHeader()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.btnClearHoldCache = New System.Windows.Forms.Button()
            Me.btnOpenDev = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.tmrWatch = New System.Windows.Forms.Timer(Me.components)
            Me.pnlTop.SuspendLayout()
            Me.pnlOutputMove.SuspendLayout()
            Me.pnlFooter.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlTop
            '
            Me.pnlTop.Controls.Add(Me.lblMonitorState)
            Me.pnlTop.Controls.Add(Me.chkOverwrite)
            Me.pnlTop.Controls.Add(Me.btnRunOnce)
            Me.pnlTop.Controls.Add(Me.btnToggleMonitor)
            Me.pnlTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlTop.Name = "pnlTop"
            Me.pnlTop.Size = New System.Drawing.Size(880, 54)
            Me.pnlTop.TabIndex = 0
            '
            'btnToggleMonitor
            '
            Me.btnToggleMonitor.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnToggleMonitor.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnToggleMonitor.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnToggleMonitor.ForeColor = System.Drawing.Color.White
            Me.btnToggleMonitor.Location = New System.Drawing.Point(12, 10)
            Me.btnToggleMonitor.Name = "btnToggleMonitor"
            Me.btnToggleMonitor.Size = New System.Drawing.Size(176, 34)
            Me.btnToggleMonitor.TabIndex = 0
            Me.btnToggleMonitor.Text = "1秒監視を開始 (現在OFF)"
            Me.btnToggleMonitor.UseVisualStyleBackColor = False
            '
            'btnRunOnce
            '
            Me.btnRunOnce.Location = New System.Drawing.Point(196, 10)
            Me.btnRunOnce.Name = "btnRunOnce"
            Me.btnRunOnce.Size = New System.Drawing.Size(136, 34)
            Me.btnRunOnce.TabIndex = 1
            Me.btnRunOnce.Text = "今すぐ1回振分"
            Me.btnRunOnce.UseVisualStyleBackColor = True
            '
            'chkOverwrite
            '
            Me.chkOverwrite.AutoSize = True
            Me.chkOverwrite.Location = New System.Drawing.Point(344, 18)
            Me.chkOverwrite.Name = "chkOverwrite"
            Me.chkOverwrite.Size = New System.Drawing.Size(172, 19)
            Me.chkOverwrite.TabIndex = 2
            Me.chkOverwrite.Text = "同名ファイルを上書き許可"
            Me.chkOverwrite.UseVisualStyleBackColor = True
            '
            'lblMonitorState
            '
            Me.lblMonitorState.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblMonitorState.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblMonitorState.ForeColor = System.Drawing.Color.DimGray
            Me.lblMonitorState.Location = New System.Drawing.Point(524, 17)
            Me.lblMonitorState.Name = "lblMonitorState"
            Me.lblMonitorState.Size = New System.Drawing.Size(344, 20)
            Me.lblMonitorState.TabIndex = 3
            Me.lblMonitorState.Text = "監視: OFF / 移動: 0件 / 振分: 0件 / 保留: 0件"
            Me.lblMonitorState.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'pnlOutputMove
            '
            Me.pnlOutputMove.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.pnlOutputMove.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlOutputMove.Controls.Add(Me.lblOutputPathInfo)
            Me.pnlOutputMove.Controls.Add(Me.btnOpenOutput)
            Me.pnlOutputMove.Controls.Add(Me.btnMoveOutputNow)
            Me.pnlOutputMove.Controls.Add(Me.chkAutoMoveOutput)
            Me.pnlOutputMove.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlOutputMove.Location = New System.Drawing.Point(0, 54)
            Me.pnlOutputMove.Name = "pnlOutputMove"
            Me.pnlOutputMove.Size = New System.Drawing.Size(880, 66)
            Me.pnlOutputMove.TabIndex = 1
            '
            'chkAutoMoveOutput
            '
            Me.chkAutoMoveOutput.AutoSize = True
            Me.chkAutoMoveOutput.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.chkAutoMoveOutput.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.chkAutoMoveOutput.Location = New System.Drawing.Point(12, 11)
            Me.chkAutoMoveOutput.Name = "chkAutoMoveOutput"
            Me.chkAutoMoveOutput.Size = New System.Drawing.Size(392, 19)
            Me.chkAutoMoveOutput.TabIndex = 0
            Me.chkAutoMoveOutput.Text = "固定現像出力先 → 日付の現像後への自動移動を連動する (ON/OFF)"
            Me.chkAutoMoveOutput.UseVisualStyleBackColor = True
            '
            'btnMoveOutputNow
            '
            Me.btnMoveOutputNow.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnMoveOutputNow.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnMoveOutputNow.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnMoveOutputNow.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnMoveOutputNow.ForeColor = System.Drawing.Color.White
            Me.btnMoveOutputNow.Location = New System.Drawing.Point(562, 7)
            Me.btnMoveOutputNow.Name = "btnMoveOutputNow"
            Me.btnMoveOutputNow.Size = New System.Drawing.Size(196, 28)
            Me.btnMoveOutputNow.TabIndex = 1
            Me.btnMoveOutputNow.Text = "固定出力先→現像後へ一括移動"
            Me.btnMoveOutputNow.UseVisualStyleBackColor = False
            '
            'btnOpenOutput
            '
            Me.btnOpenOutput.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenOutput.Location = New System.Drawing.Point(764, 7)
            Me.btnOpenOutput.Name = "btnOpenOutput"
            Me.btnOpenOutput.Size = New System.Drawing.Size(102, 28)
            Me.btnOpenOutput.TabIndex = 2
            Me.btnOpenOutput.Text = "出力先を開く"
            Me.btnOpenOutput.UseVisualStyleBackColor = True
            '
            'lblOutputPathInfo
            '
            Me.lblOutputPathInfo.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblOutputPathInfo.AutoEllipsis = True
            Me.lblOutputPathInfo.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblOutputPathInfo.Location = New System.Drawing.Point(14, 39)
            Me.lblOutputPathInfo.Name = "lblOutputPathInfo"
            Me.lblOutputPathInfo.Size = New System.Drawing.Size(852, 20)
            Me.lblOutputPathInfo.TabIndex = 3
            Me.lblOutputPathInfo.Text = "固定現像出力先: 未設定（設定画面「フォルダ・台帳パス」で指定してください）"
            '
            'lblHoldHeader
            '
            Me.lblHoldHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblHoldHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblHoldHeader.Location = New System.Drawing.Point(0, 120)
            Me.lblHoldHeader.Name = "lblHoldHeader"
            Me.lblHoldHeader.Padding = New System.Windows.Forms.Padding(10, 4, 0, 2)
            Me.lblHoldHeader.Size = New System.Drawing.Size(880, 24)
            Me.lblHoldHeader.TabIndex = 2
            Me.lblHoldHeader.Text = "未振分・移動待機・保留ファイル一覧（メタデータTXTは自動除外）"
            '
            'lvHold
            '
            Me.lvHold.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFile, Me.colReason, Me.colTime})
            Me.lvHold.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvHold.FullRowSelect = True
            Me.lvHold.GridLines = True
            Me.lvHold.Location = New System.Drawing.Point(0, 144)
            Me.lvHold.Name = "lvHold"
            Me.lvHold.Size = New System.Drawing.Size(880, 250)
            Me.lvHold.TabIndex = 3
            Me.lvHold.UseCompatibleStateImageBehavior = False
            Me.lvHold.View = System.Windows.Forms.View.Details
            '
            'colFile
            '
            Me.colFile.Text = "ファイル名"
            Me.colFile.Width = 220
            '
            'colReason
            '
            Me.colReason.Text = "保留・待機理由"
            Me.colReason.Width = 500
            '
            'colTime
            '
            Me.colTime.Text = "検知時刻"
            Me.colTime.Width = 130
            '
            'txtLog
            '
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.txtLog.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.txtLog.Font = New System.Drawing.Font("Consolas", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLog.ForeColor = System.Drawing.Color.WhiteSmoke
            Me.txtLog.Location = New System.Drawing.Point(0, 394)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(880, 158)
            Me.txtLog.TabIndex = 4
            '
            'pnlFooter
            '
            Me.pnlFooter.Controls.Add(Me.btnClose)
            Me.pnlFooter.Controls.Add(Me.btnOpenDev)
            Me.pnlFooter.Controls.Add(Me.btnClearHoldCache)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 552)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(880, 48)
            Me.pnlFooter.TabIndex = 5
            '
            'btnClearHoldCache
            '
            Me.btnClearHoldCache.Location = New System.Drawing.Point(12, 9)
            Me.btnClearHoldCache.Name = "btnClearHoldCache"
            Me.btnClearHoldCache.Size = New System.Drawing.Size(165, 30)
            Me.btnClearHoldCache.TabIndex = 0
            Me.btnClearHoldCache.Text = "保留キャッシュを解除"
            Me.btnClearHoldCache.UseVisualStyleBackColor = True
            '
            'btnOpenDev
            '
            Me.btnOpenDev.Location = New System.Drawing.Point(185, 9)
            Me.btnOpenDev.Name = "btnOpenDev"
            Me.btnOpenDev.Size = New System.Drawing.Size(150, 30)
            Me.btnOpenDev.TabIndex = 1
            Me.btnOpenDev.Text = "現像後フォルダを開く"
            Me.btnOpenDev.UseVisualStyleBackColor = True
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(776, 9)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(92, 30)
            Me.btnClose.TabIndex = 2
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'tmrWatch
            '
            Me.tmrWatch.Interval = 1000
            '
            'Step3MonitorDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(880, 600)
            Me.Controls.Add(Me.lvHold)
            Me.Controls.Add(Me.lblHoldHeader)
            Me.Controls.Add(Me.pnlOutputMove)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.pnlFooter)
            Me.Controls.Add(Me.pnlTop)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(780, 480)
            Me.Name = "Step3MonitorDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "Step 4: JPEG 自動振分・固定出力先移動 1秒監視"
            Me.pnlTop.ResumeLayout(False)
            Me.pnlTop.PerformLayout()
            Me.pnlOutputMove.ResumeLayout(False)
            Me.pnlOutputMove.PerformLayout()
            Me.pnlFooter.ResumeLayout(False)
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlTop As System.Windows.Forms.Panel
        Friend WithEvents btnToggleMonitor As System.Windows.Forms.Button
        Friend WithEvents btnRunOnce As System.Windows.Forms.Button
        Friend WithEvents chkOverwrite As System.Windows.Forms.CheckBox
        Friend WithEvents lblMonitorState As System.Windows.Forms.Label
        Friend WithEvents pnlOutputMove As System.Windows.Forms.Panel
        Friend WithEvents chkAutoMoveOutput As System.Windows.Forms.CheckBox
        Friend WithEvents btnMoveOutputNow As System.Windows.Forms.Button
        Friend WithEvents btnOpenOutput As System.Windows.Forms.Button
        Friend WithEvents lblOutputPathInfo As System.Windows.Forms.Label
        Friend WithEvents lblHoldHeader As System.Windows.Forms.Label
        Friend WithEvents lvHold As System.Windows.Forms.ListView
        Friend WithEvents colFile As System.Windows.Forms.ColumnHeader
        Friend WithEvents colReason As System.Windows.Forms.ColumnHeader
        Friend WithEvents colTime As System.Windows.Forms.ColumnHeader
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents btnClearHoldCache As System.Windows.Forms.Button
        Friend WithEvents btnOpenDev As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents tmrWatch As System.Windows.Forms.Timer

    End Class

End Namespace
