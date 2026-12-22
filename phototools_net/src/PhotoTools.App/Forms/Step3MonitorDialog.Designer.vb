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
            Me.pnlListHeader = New System.Windows.Forms.Panel()
            Me.lblHoldHeader = New System.Windows.Forms.Label()
            Me.btnFilterAll = New System.Windows.Forms.Button()
            Me.btnFilterUnsorted = New System.Windows.Forms.Button()
            Me.btnFilterSorted = New System.Windows.Forms.Button()
            Me.lvHold = New System.Windows.Forms.ListView()
            Me.colFile = New System.Windows.Forms.ColumnHeader()
            Me.colStatus = New System.Windows.Forms.ColumnHeader()
            Me.colFixed = New System.Windows.Forms.ColumnHeader()
            Me.colDevRoot = New System.Windows.Forms.ColumnHeader()
            Me.colTarget = New System.Windows.Forms.ColumnHeader()
            Me.colReason = New System.Windows.Forms.ColumnHeader()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.btnClearHoldCache = New System.Windows.Forms.Button()
            Me.btnOpenDev = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.tmrWatch = New System.Windows.Forms.Timer(Me.components)
            Me.tmrDebounce = New System.Windows.Forms.Timer(Me.components)
            Me.pnlTop.SuspendLayout()
            Me.pnlOutputMove.SuspendLayout()
            Me.pnlListHeader.SuspendLayout()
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
            Me.pnlTop.Size = New System.Drawing.Size(1040, 54)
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
            Me.btnToggleMonitor.Size = New System.Drawing.Size(184, 34)
            Me.btnToggleMonitor.TabIndex = 0
            Me.btnToggleMonitor.Text = "フォルダ監視を開始 (現在OFF)"
            Me.btnToggleMonitor.UseVisualStyleBackColor = False
            '
            'btnRunOnce
            '
            Me.btnRunOnce.Location = New System.Drawing.Point(204, 10)
            Me.btnRunOnce.Name = "btnRunOnce"
            Me.btnRunOnce.Size = New System.Drawing.Size(148, 34)
            Me.btnRunOnce.TabIndex = 1
            Me.btnRunOnce.Text = "今すぐ1回振分"
            Me.btnRunOnce.UseVisualStyleBackColor = True
            '
            'chkOverwrite
            '
            Me.chkOverwrite.AutoSize = True
            Me.chkOverwrite.Location = New System.Drawing.Point(362, 18)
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
            Me.lblMonitorState.Location = New System.Drawing.Point(624, 17)
            Me.lblMonitorState.Name = "lblMonitorState"
            Me.lblMonitorState.Size = New System.Drawing.Size(404, 20)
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
            Me.pnlOutputMove.Size = New System.Drawing.Size(1040, 66)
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
            Me.btnMoveOutputNow.Location = New System.Drawing.Point(722, 7)
            Me.btnMoveOutputNow.Name = "btnMoveOutputNow"
            Me.btnMoveOutputNow.Size = New System.Drawing.Size(196, 28)
            Me.btnMoveOutputNow.TabIndex = 1
            Me.btnMoveOutputNow.Text = "固定出力先→現像後へ一括移動"
            Me.btnMoveOutputNow.UseVisualStyleBackColor = False
            '
            'btnOpenOutput
            '
            Me.btnOpenOutput.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenOutput.Location = New System.Drawing.Point(924, 7)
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
            Me.lblOutputPathInfo.Size = New System.Drawing.Size(1012, 20)
            Me.lblOutputPathInfo.TabIndex = 3
            Me.lblOutputPathInfo.Text = "固定現像出力先: 未設定（設定画面「フォルダ・台帳パス」で指定してください）"
            '
            'pnlListHeader
            '
            Me.pnlListHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.pnlListHeader.Controls.Add(Me.btnFilterSorted)
            Me.pnlListHeader.Controls.Add(Me.btnFilterUnsorted)
            Me.pnlListHeader.Controls.Add(Me.btnFilterAll)
            Me.pnlListHeader.Controls.Add(Me.lblHoldHeader)
            Me.pnlListHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlListHeader.Location = New System.Drawing.Point(0, 120)
            Me.pnlListHeader.Name = "pnlListHeader"
            Me.pnlListHeader.Size = New System.Drawing.Size(1040, 36)
            Me.pnlListHeader.TabIndex = 2
            '
            'lblHoldHeader
            '
            Me.lblHoldHeader.AutoSize = True
            Me.lblHoldHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblHoldHeader.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblHoldHeader.Location = New System.Drawing.Point(10, 10)
            Me.lblHoldHeader.Name = "lblHoldHeader"
            Me.lblHoldHeader.Size = New System.Drawing.Size(372, 15)
            Me.lblHoldHeader.TabIndex = 0
            Me.lblHoldHeader.Text = "処理ファイル一覧（固定 → 現像直下 → 振り分け先 / メタTXT除外）"
            '
            'btnFilterAll
            '
            Me.btnFilterAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnFilterAll.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.btnFilterAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnFilterAll.Location = New System.Drawing.Point(676, 5)
            Me.btnFilterAll.Name = "btnFilterAll"
            Me.btnFilterAll.Size = New System.Drawing.Size(112, 26)
            Me.btnFilterAll.TabIndex = 1
            Me.btnFilterAll.Text = "全て (0)"
            Me.btnFilterAll.UseVisualStyleBackColor = False
            '
            'btnFilterUnsorted
            '
            Me.btnFilterUnsorted.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnFilterUnsorted.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.btnFilterUnsorted.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnFilterUnsorted.Location = New System.Drawing.Point(794, 5)
            Me.btnFilterUnsorted.Name = "btnFilterUnsorted"
            Me.btnFilterUnsorted.Size = New System.Drawing.Size(116, 26)
            Me.btnFilterUnsorted.TabIndex = 2
            Me.btnFilterUnsorted.Text = "未振分 (0)"
            Me.btnFilterUnsorted.UseVisualStyleBackColor = False
            '
            'btnFilterSorted
            '
            Me.btnFilterSorted.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnFilterSorted.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.btnFilterSorted.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnFilterSorted.Location = New System.Drawing.Point(916, 5)
            Me.btnFilterSorted.Name = "btnFilterSorted"
            Me.btnFilterSorted.Size = New System.Drawing.Size(112, 26)
            Me.btnFilterSorted.TabIndex = 3
            Me.btnFilterSorted.Text = "振分済 (0)"
            Me.btnFilterSorted.UseVisualStyleBackColor = False
            '
            'lvHold
            '
            Me.lvHold.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFile, Me.colStatus, Me.colFixed, Me.colDevRoot, Me.colTarget, Me.colReason})
            Me.lvHold.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvHold.FullRowSelect = True
            Me.lvHold.GridLines = True
            Me.lvHold.Location = New System.Drawing.Point(0, 156)
            Me.lvHold.Name = "lvHold"
            Me.lvHold.Size = New System.Drawing.Size(1040, 258)
            Me.lvHold.TabIndex = 3
            Me.lvHold.UseCompatibleStateImageBehavior = False
            Me.lvHold.View = System.Windows.Forms.View.Details
            '
            'colFile
            '
            Me.colFile.Text = "ファイル名"
            Me.colFile.Width = 170
            '
            'colStatus
            '
            Me.colStatus.Text = "状態"
            Me.colStatus.Width = 76
            '
            'colFixed
            '
            Me.colFixed.Text = "固定"
            Me.colFixed.Width = 112
            '
            'colDevRoot
            '
            Me.colDevRoot.Text = "現像直下"
            Me.colDevRoot.Width = 112
            '
            'colTarget
            '
            Me.colTarget.Text = "振り分け先"
            Me.colTarget.Width = 230
            '
            'colReason
            '
            Me.colReason.Text = "備考・保留理由"
            Me.colReason.Width = 300
            '
            'txtLog
            '
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.txtLog.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.txtLog.Font = New System.Drawing.Font("Consolas", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLog.ForeColor = System.Drawing.Color.WhiteSmoke
            Me.txtLog.Location = New System.Drawing.Point(0, 414)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(1040, 158)
            Me.txtLog.TabIndex = 4
            '
            'pnlFooter
            '
            Me.pnlFooter.Controls.Add(Me.btnClose)
            Me.pnlFooter.Controls.Add(Me.btnOpenDev)
            Me.pnlFooter.Controls.Add(Me.btnClearHoldCache)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 572)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(1040, 48)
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
            Me.btnClose.Location = New System.Drawing.Point(936, 9)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(92, 30)
            Me.btnClose.TabIndex = 2
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'tmrWatch (書き込みロック保留時の再試行専用タイマー)
            '
            Me.tmrWatch.Interval = 1500
            '
            'tmrDebounce (FileSystemWatcher イベントまとめ処理用)
            '
            Me.tmrDebounce.Interval = 250
            '
            'Step3MonitorDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1040, 620)
            Me.Controls.Add(Me.lvHold)
            Me.Controls.Add(Me.pnlListHeader)
            Me.Controls.Add(Me.pnlOutputMove)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.pnlFooter)
            Me.Controls.Add(Me.pnlTop)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(860, 480)
            Me.Name = "Step3MonitorDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "Step 5: JPEG 自動振分・固定出力先移動（フォルダ即時監視）"
            Me.pnlTop.ResumeLayout(False)
            Me.pnlTop.PerformLayout()
            Me.pnlOutputMove.ResumeLayout(False)
            Me.pnlOutputMove.PerformLayout()
            Me.pnlListHeader.ResumeLayout(False)
            Me.pnlListHeader.PerformLayout()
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
        Friend WithEvents pnlListHeader As System.Windows.Forms.Panel
        Friend WithEvents lblHoldHeader As System.Windows.Forms.Label
        Friend WithEvents btnFilterAll As System.Windows.Forms.Button
        Friend WithEvents btnFilterUnsorted As System.Windows.Forms.Button
        Friend WithEvents btnFilterSorted As System.Windows.Forms.Button
        Friend WithEvents lvHold As System.Windows.Forms.ListView
        Friend WithEvents colFile As System.Windows.Forms.ColumnHeader
        Friend WithEvents colStatus As System.Windows.Forms.ColumnHeader
        Friend WithEvents colFixed As System.Windows.Forms.ColumnHeader
        Friend WithEvents colDevRoot As System.Windows.Forms.ColumnHeader
        Friend WithEvents colTarget As System.Windows.Forms.ColumnHeader
        Friend WithEvents colReason As System.Windows.Forms.ColumnHeader
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents btnClearHoldCache As System.Windows.Forms.Button
        Friend WithEvents btnOpenDev As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents tmrWatch As System.Windows.Forms.Timer
        Friend WithEvents tmrDebounce As System.Windows.Forms.Timer

    End Class

End Namespace
