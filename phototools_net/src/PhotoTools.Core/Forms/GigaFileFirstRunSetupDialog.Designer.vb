Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Public Class GigaFileFirstRunSetupDialog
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
            Me.grpOsLinks = New System.Windows.Forms.GroupBox()
            Me.chkSendTo = New System.Windows.Forms.CheckBox()
            Me.chkContextMenu = New System.Windows.Forms.CheckBox()
            Me.lblNote = New System.Windows.Forms.Label()
            Me.btnUnregisterAll = New System.Windows.Forms.Button()
            Me.btnApply = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpOsLinks.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.lblSubtitle)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(544, 68)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(16, 12)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(276, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "ギガファイル便 OS連携セットアップ"
            '
            'lblSubtitle
            '
            Me.lblSubtitle.AutoSize = True
            Me.lblSubtitle.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblSubtitle.Location = New System.Drawing.Point(18, 39)
            Me.lblSubtitle.Name = "lblSubtitle"
            Me.lblSubtitle.Size = New System.Drawing.Size(442, 15)
            Me.lblSubtitle.TabIndex = 1
            Me.lblSubtitle.Text = "「送る」および右クリックメニューの登録（管理者権限不要）を一括管理します"
            '
            'grpOsLinks
            '
            Me.grpOsLinks.Controls.Add(Me.lblNote)
            Me.grpOsLinks.Controls.Add(Me.chkContextMenu)
            Me.grpOsLinks.Controls.Add(Me.chkSendTo)
            Me.grpOsLinks.Location = New System.Drawing.Point(16, 82)
            Me.grpOsLinks.Name = "grpOsLinks"
            Me.grpOsLinks.Size = New System.Drawing.Size(512, 152)
            Me.grpOsLinks.TabIndex = 1
            Me.grpOsLinks.TabStop = False
            Me.grpOsLinks.Text = "Windows OS 連携の登録（HKCU・管理者権限不要）"
            '
            'chkSendTo
            '
            Me.chkSendTo.AutoSize = True
            Me.chkSendTo.Checked = True
            Me.chkSendTo.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkSendTo.Location = New System.Drawing.Point(16, 28)
            Me.chkSendTo.Name = "chkSendTo"
            Me.chkSendTo.Size = New System.Drawing.Size(348, 19)
            Me.chkSendTo.TabIndex = 0
            Me.chkSendTo.Text = "「送る (SendTo)」にギガファイル便アップローダーを登録する"
            Me.chkSendTo.UseVisualStyleBackColor = True
            '
            'chkContextMenu
            '
            Me.chkContextMenu.AutoSize = True
            Me.chkContextMenu.Checked = True
            Me.chkContextMenu.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkContextMenu.Location = New System.Drawing.Point(16, 58)
            Me.chkContextMenu.Name = "chkContextMenu"
            Me.chkContextMenu.Size = New System.Drawing.Size(432, 19)
            Me.chkContextMenu.TabIndex = 1
            Me.chkContextMenu.Text = "フォルダ／ファイル右クリックメニュー（「ギガファイル便で送る」）を登録する"
            Me.chkContextMenu.UseVisualStyleBackColor = True
            '
            'lblNote
            '
            Me.lblNote.ForeColor = System.Drawing.Color.DimGray
            Me.lblNote.Location = New System.Drawing.Point(16, 92)
            Me.lblNote.Name = "lblNote"
            Me.lblNote.Size = New System.Drawing.Size(480, 48)
            Me.lblNote.TabIndex = 2
            Me.lblNote.Text = "※ スタートメニュー・デスクトップショートカットは ClickOnce 導入時に自動作成されます。新バージョンへ更新した際は、有効な連携パスを次回起動時に自動で最新化します。"
            '
            'btnUnregisterAll
            '
            Me.btnUnregisterAll.ForeColor = System.Drawing.Color.Firebrick
            Me.btnUnregisterAll.Location = New System.Drawing.Point(16, 250)
            Me.btnUnregisterAll.Name = "btnUnregisterAll"
            Me.btnUnregisterAll.Size = New System.Drawing.Size(222, 34)
            Me.btnUnregisterAll.TabIndex = 2
            Me.btnUnregisterAll.Text = "OS連携をすべて解除（削除前推奨）"
            Me.btnUnregisterAll.UseVisualStyleBackColor = True
            '
            'btnApply
            '
            Me.btnApply.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnApply.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnApply.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnApply.ForeColor = System.Drawing.Color.White
            Me.btnApply.Location = New System.Drawing.Point(298, 250)
            Me.btnApply.Name = "btnApply"
            Me.btnApply.Size = New System.Drawing.Size(134, 34)
            Me.btnApply.TabIndex = 3
            Me.btnApply.Text = "設定を適用"
            Me.btnApply.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnClose.Location = New System.Drawing.Point(440, 250)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(88, 34)
            Me.btnClose.TabIndex = 4
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'GigaFileFirstRunSetupDialog
            '
            Me.AcceptButton = Me.btnApply
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnClose
            Me.ClientSize = New System.Drawing.Size(544, 300)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnApply)
            Me.Controls.Add(Me.btnUnregisterAll)
            Me.Controls.Add(Me.grpOsLinks)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "GigaFileFirstRunSetupDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "ギガファイル便 OS連携セットアップ"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpOsLinks.ResumeLayout(False)
            Me.grpOsLinks.PerformLayout()
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblSubtitle As System.Windows.Forms.Label
        Friend WithEvents grpOsLinks As System.Windows.Forms.GroupBox
        Friend WithEvents chkSendTo As System.Windows.Forms.CheckBox
        Friend WithEvents chkContextMenu As System.Windows.Forms.CheckBox
        Friend WithEvents lblNote As System.Windows.Forms.Label
        Friend WithEvents btnUnregisterAll As System.Windows.Forms.Button
        Friend WithEvents btnApply As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
