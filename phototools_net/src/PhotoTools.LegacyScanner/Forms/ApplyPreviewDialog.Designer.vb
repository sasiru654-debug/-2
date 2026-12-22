Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class ApplyPreviewDialog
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
            Me.lblSummary = New System.Windows.Forms.Label()
            Me.chkWritePhotoInfoTxt = New System.Windows.Forms.CheckBox()
            Me.chkSyncAllStageTxt = New System.Windows.Forms.CheckBox()
            Me.btnSelectAll = New System.Windows.Forms.Button()
            Me.btnClearAll = New System.Windows.Forms.Button()
            Me.lvPreview = New System.Windows.Forms.ListView()
            Me.colFolderKey = New System.Windows.Forms.ColumnHeader()
            Me.colAction = New System.Windows.Forms.ColumnHeader()
            Me.colExisting = New System.Windows.Forms.ColumnHeader()
            Me.colNewValue = New System.Windows.Forms.ColumnHeader()
            Me.colTxtPath = New System.Windows.Forms.ColumnHeader()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.btnExecuteApply = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlTop.SuspendLayout()
            Me.pnlBottom.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlTop
            '
            Me.pnlTop.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlTop.Controls.Add(Me.btnClearAll)
            Me.pnlTop.Controls.Add(Me.btnSelectAll)
            Me.pnlTop.Controls.Add(Me.chkSyncAllStageTxt)
            Me.pnlTop.Controls.Add(Me.chkWritePhotoInfoTxt)
            Me.pnlTop.Controls.Add(Me.lblSummary)
            Me.pnlTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlTop.Name = "pnlTop"
            Me.pnlTop.Size = New System.Drawing.Size(980, 74)
            Me.pnlTop.TabIndex = 0
            '
            'lblSummary
            '
            Me.lblSummary.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblSummary.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblSummary.Location = New System.Drawing.Point(12, 10)
            Me.lblSummary.Name = "lblSummary"
            Me.lblSummary.Size = New System.Drawing.Size(700, 22)
            Me.lblSummary.TabIndex = 0
            Me.lblSummary.Text = "反映対象: 0件（実行前に phototools.db の自動バックアップを作成します）"
            '
            'chkWritePhotoInfoTxt
            '
            Me.chkWritePhotoInfoTxt.AutoSize = True
            Me.chkWritePhotoInfoTxt.Checked = True
            Me.chkWritePhotoInfoTxt.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkWritePhotoInfoTxt.Location = New System.Drawing.Point(14, 42)
            Me.chkWritePhotoInfoTxt.Name = "chkWritePhotoInfoTxt"
            Me.chkWritePhotoInfoTxt.Size = New System.Drawing.Size(252, 19)
            Me.chkWritePhotoInfoTxt.TabIndex = 1
            Me.chkWritePhotoInfoTxt.Text = "対象フォルダの 写真情報.txt にも書き戻す"
            Me.chkWritePhotoInfoTxt.UseVisualStyleBackColor = True
            '
            'chkSyncAllStageTxt
            '
            Me.chkSyncAllStageTxt.AutoSize = True
            Me.chkSyncAllStageTxt.Location = New System.Drawing.Point(280, 42)
            Me.chkSyncAllStageTxt.Name = "chkSyncAllStageTxt"
            Me.chkSyncAllStageTxt.Size = New System.Drawing.Size(296, 19)
            Me.chkSyncAllStageTxt.TabIndex = 2
            Me.chkSyncAllStageTxt.Text = "取込後と現像後の両方がある場合は両方へ同期する"
            Me.chkSyncAllStageTxt.UseVisualStyleBackColor = True
            '
            'btnSelectAll
            '
            Me.btnSelectAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSelectAll.Location = New System.Drawing.Point(778, 36)
            Me.btnSelectAll.Name = "btnSelectAll"
            Me.btnSelectAll.Size = New System.Drawing.Size(90, 26)
            Me.btnSelectAll.TabIndex = 3
            Me.btnSelectAll.Text = "すべて選択"
            Me.btnSelectAll.UseVisualStyleBackColor = True
            '
            'btnClearAll
            '
            Me.btnClearAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClearAll.Location = New System.Drawing.Point(876, 36)
            Me.btnClearAll.Name = "btnClearAll"
            Me.btnClearAll.Size = New System.Drawing.Size(90, 26)
            Me.btnClearAll.TabIndex = 4
            Me.btnClearAll.Text = "選択解除"
            Me.btnClearAll.UseVisualStyleBackColor = True
            '
            'lvPreview
            '
            Me.lvPreview.CheckBoxes = True
            Me.lvPreview.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFolderKey, Me.colAction, Me.colExisting, Me.colNewValue, Me.colTxtPath})
            Me.lvPreview.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvPreview.FullRowSelect = True
            Me.lvPreview.GridLines = True
            Me.lvPreview.Location = New System.Drawing.Point(0, 74)
            Me.lvPreview.Name = "lvPreview"
            Me.lvPreview.Size = New System.Drawing.Size(980, 342)
            Me.lvPreview.TabIndex = 1
            Me.lvPreview.UseCompatibleStateImageBehavior = False
            Me.lvPreview.View = System.Windows.Forms.View.Details
            '
            'colFolderKey
            '
            Me.colFolderKey.Text = "論理フォルダキー"
            Me.colFolderKey.Width = 210
            '
            'colAction
            '
            Me.colAction.Text = "反映方式"
            Me.colAction.Width = 140
            '
            'colExisting
            '
            Me.colExisting.Text = "既存DB内容"
            Me.colExisting.Width = 160
            '
            'colNewValue
            '
            Me.colNewValue.Text = "反映するアカウント・名前"
            Me.colNewValue.Width = 230
            '
            'colTxtPath
            '
            Me.colTxtPath.Text = "写真情報.txt 出力先"
            Me.colTxtPath.Width = 220
            '
            'txtLog
            '
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.txtLog.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.txtLog.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtLog.ForeColor = System.Drawing.Color.WhiteSmoke
            Me.txtLog.Location = New System.Drawing.Point(0, 416)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(980, 120)
            Me.txtLog.TabIndex = 2
            '
            'pnlBottom
            '
            Me.pnlBottom.Controls.Add(Me.btnClose)
            Me.pnlBottom.Controls.Add(Me.btnExecuteApply)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 536)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(980, 52)
            Me.pnlBottom.TabIndex = 3
            '
            'btnExecuteApply
            '
            Me.btnExecuteApply.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnExecuteApply.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnExecuteApply.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnExecuteApply.ForeColor = System.Drawing.Color.White
            Me.btnExecuteApply.Location = New System.Drawing.Point(12, 9)
            Me.btnExecuteApply.Name = "btnExecuteApply"
            Me.btnExecuteApply.Size = New System.Drawing.Size(270, 34)
            Me.btnExecuteApply.TabIndex = 0
            Me.btnExecuteApply.Text = "DBバックアップ取得して一括反映"
            Me.btnExecuteApply.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(868, 10)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(100, 32)
            Me.btnClose.TabIndex = 1
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'ApplyPreviewDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(980, 588)
            Me.Controls.Add(Me.lvPreview)
            Me.Controls.Add(Me.pnlTop)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.pnlBottom)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(820, 480)
            Me.Name = "ApplyPreviewDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "DB・写真情報.txt 一括反映プレビュー"
            Me.pnlTop.ResumeLayout(False)
            Me.pnlTop.PerformLayout()
            Me.pnlBottom.ResumeLayout(False)
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlTop As System.Windows.Forms.Panel
        Friend WithEvents lblSummary As System.Windows.Forms.Label
        Friend WithEvents chkWritePhotoInfoTxt As System.Windows.Forms.CheckBox
        Friend WithEvents chkSyncAllStageTxt As System.Windows.Forms.CheckBox
        Friend WithEvents btnSelectAll As System.Windows.Forms.Button
        Friend WithEvents btnClearAll As System.Windows.Forms.Button
        Friend WithEvents lvPreview As System.Windows.Forms.ListView
        Friend WithEvents colFolderKey As System.Windows.Forms.ColumnHeader
        Friend WithEvents colAction As System.Windows.Forms.ColumnHeader
        Friend WithEvents colExisting As System.Windows.Forms.ColumnHeader
        Friend WithEvents colNewValue As System.Windows.Forms.ColumnHeader
        Friend WithEvents colTxtPath As System.Windows.Forms.ColumnHeader
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents btnExecuteApply As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
