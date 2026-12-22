Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class FirstRunSetupDialog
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
            Me.chkContextMenu = New System.Windows.Forms.CheckBox()
            Me.chkSendTo = New System.Windows.Forms.CheckBox()
            Me.chkGigaFileContextMenu = New System.Windows.Forms.CheckBox()
            Me.chkGigaFileShortcuts = New System.Windows.Forms.CheckBox()
            Me.chkProtocol = New System.Windows.Forms.CheckBox()
            Me.chkWindowsStartup = New System.Windows.Forms.CheckBox()
            Me.lblAutoUpdateNote = New System.Windows.Forms.Label()
            Me.grpDataPreserve = New System.Windows.Forms.GroupBox()
            Me.lblConfigStatus = New System.Windows.Forms.Label()
            Me.lblDataDirInfo = New System.Windows.Forms.Label()
            Me.btnApply = New System.Windows.Forms.Button()
            Me.btnSkip = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpOsLinks.SuspendLayout()
            Me.grpDataPreserve.SuspendLayout()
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
            Me.pnlHeader.Size = New System.Drawing.Size(584, 68)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(16, 12)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(224, 21)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "PhotoTools 初回セットアップ"
            '
            'lblSubtitle
            '
            Me.lblSubtitle.AutoSize = True
            Me.lblSubtitle.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblSubtitle.Location = New System.Drawing.Point(18, 39)
            Me.lblSubtitle.Name = "lblSubtitle"
            Me.lblSubtitle.Size = New System.Drawing.Size(490, 15)
            Me.lblSubtitle.TabIndex = 1
            Me.lblSubtitle.Text = "PhotoTools・ギガファイル便のWindows連携（管理者権限不要）と設定保護を一括構成します"
            '
            'grpOsLinks
            '
            Me.grpOsLinks.Controls.Add(Me.lblAutoUpdateNote)
            Me.grpOsLinks.Controls.Add(Me.chkWindowsStartup)
            Me.grpOsLinks.Controls.Add(Me.chkProtocol)
            Me.grpOsLinks.Controls.Add(Me.chkGigaFileShortcuts)
            Me.grpOsLinks.Controls.Add(Me.chkGigaFileContextMenu)
            Me.grpOsLinks.Controls.Add(Me.chkSendTo)
            Me.grpOsLinks.Controls.Add(Me.chkContextMenu)
            Me.grpOsLinks.Location = New System.Drawing.Point(16, 82)
            Me.grpOsLinks.Name = "grpOsLinks"
            Me.grpOsLinks.Size = New System.Drawing.Size(552, 240)
            Me.grpOsLinks.TabIndex = 1
            Me.grpOsLinks.TabStop = False
            Me.grpOsLinks.Text = "1. Windows OS 連携・ギガファイル便同時導入（HKCU・管理者権限不要）"
            '
            'chkContextMenu
            '
            Me.chkContextMenu.AutoSize = True
            Me.chkContextMenu.Checked = True
            Me.chkContextMenu.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkContextMenu.Location = New System.Drawing.Point(16, 28)
            Me.chkContextMenu.Name = "chkContextMenu"
            Me.chkContextMenu.Size = New System.Drawing.Size(344, 19)
            Me.chkContextMenu.TabIndex = 0
            Me.chkContextMenu.Text = "フォルダ右クリックメニュー（「被写体プロパティ」）を登録する"
            Me.chkContextMenu.UseVisualStyleBackColor = True
            '
            'chkSendTo
            '
            Me.chkSendTo.AutoSize = True
            Me.chkSendTo.Checked = True
            Me.chkSendTo.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkSendTo.Location = New System.Drawing.Point(16, 56)
            Me.chkSendTo.Name = "chkSendTo"
            Me.chkSendTo.Size = New System.Drawing.Size(348, 19)
            Me.chkSendTo.TabIndex = 1
            Me.chkSendTo.Text = "「送る (SendTo)」にギガファイル便アップローダーを登録する"
            Me.chkSendTo.UseVisualStyleBackColor = True
            '
            'chkGigaFileContextMenu
            '
            Me.chkGigaFileContextMenu.AutoSize = True
            Me.chkGigaFileContextMenu.Checked = True
            Me.chkGigaFileContextMenu.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkGigaFileContextMenu.Location = New System.Drawing.Point(16, 84)
            Me.chkGigaFileContextMenu.Name = "chkGigaFileContextMenu"
            Me.chkGigaFileContextMenu.Size = New System.Drawing.Size(432, 19)
            Me.chkGigaFileContextMenu.TabIndex = 2
            Me.chkGigaFileContextMenu.Text = "フォルダ／ファイル右クリックメニュー（「ギガファイル便で送る」）を登録する"
            Me.chkGigaFileContextMenu.UseVisualStyleBackColor = True
            '
            'chkGigaFileShortcuts
            '
            Me.chkGigaFileShortcuts.AutoSize = True
            Me.chkGigaFileShortcuts.Checked = True
            Me.chkGigaFileShortcuts.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkGigaFileShortcuts.Location = New System.Drawing.Point(16, 112)
            Me.chkGigaFileShortcuts.Name = "chkGigaFileShortcuts"
            Me.chkGigaFileShortcuts.Size = New System.Drawing.Size(468, 19)
            Me.chkGigaFileShortcuts.TabIndex = 3
            Me.chkGigaFileShortcuts.Text = "ギガファイル便のデスクトップ＆スタートメニューショートカットを同時作成する"
            Me.chkGigaFileShortcuts.UseVisualStyleBackColor = True
            '
            'chkProtocol
            '
            Me.chkProtocol.AutoSize = True
            Me.chkProtocol.Checked = True
            Me.chkProtocol.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkProtocol.Location = New System.Drawing.Point(16, 140)
            Me.chkProtocol.Name = "chkProtocol"
            Me.chkProtocol.Size = New System.Drawing.Size(392, 19)
            Me.chkProtocol.TabIndex = 4
            Me.chkProtocol.Text = "phototools:// カスタムプロトコルを登録する（Excel台帳リンク起動用）"
            Me.chkProtocol.UseVisualStyleBackColor = True
            '
            'chkWindowsStartup
            '
            Me.chkWindowsStartup.AutoSize = True
            Me.chkWindowsStartup.Checked = True
            Me.chkWindowsStartup.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkWindowsStartup.Location = New System.Drawing.Point(16, 168)
            Me.chkWindowsStartup.Name = "chkWindowsStartup"
            Me.chkWindowsStartup.Size = New System.Drawing.Size(440, 19)
            Me.chkWindowsStartup.TabIndex = 5
            Me.chkWindowsStartup.Text = "Windows 起動時にトレイ常駐で自動起動する（設定・トレイからいつでもOFF可）"
            Me.chkWindowsStartup.UseVisualStyleBackColor = True
            '
            'lblAutoUpdateNote
            '
            Me.lblAutoUpdateNote.ForeColor = System.Drawing.Color.DimGray
            Me.lblAutoUpdateNote.Location = New System.Drawing.Point(16, 198)
            Me.lblAutoUpdateNote.Name = "lblAutoUpdateNote"
            Me.lblAutoUpdateNote.Size = New System.Drawing.Size(520, 34)
            Me.lblAutoUpdateNote.TabIndex = 6
            Me.lblAutoUpdateNote.Text = "※ 新バージョンへ更新した際は、有効化した連携・ショートカット・自動起動のパスを自動で最新化します。いつでも設定画面から変更・全解除できます。"
            '
            'grpDataPreserve
            '
            Me.grpDataPreserve.Controls.Add(Me.lblDataDirInfo)
            Me.grpDataPreserve.Controls.Add(Me.lblConfigStatus)
            Me.grpDataPreserve.Location = New System.Drawing.Point(16, 332)
            Me.grpDataPreserve.Name = "grpDataPreserve"
            Me.grpDataPreserve.Size = New System.Drawing.Size(552, 92)
            Me.grpDataPreserve.TabIndex = 2
            Me.grpDataPreserve.TabStop = False
            Me.grpDataPreserve.Text = "2. 設定ファイル (settings.ini) ・データ保護（更新時に上書き消去しません）"
            '
            'lblConfigStatus
            '
            Me.lblConfigStatus.AutoEllipsis = True
            Me.lblConfigStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.lblConfigStatus.Location = New System.Drawing.Point(16, 28)
            Me.lblConfigStatus.Name = "lblConfigStatus"
            Me.lblConfigStatus.Size = New System.Drawing.Size(520, 22)
            Me.lblConfigStatus.TabIndex = 0
            Me.lblConfigStatus.Text = "設定ファイル:"
            '
            'lblDataDirInfo
            '
            Me.lblDataDirInfo.AutoEllipsis = True
            Me.lblDataDirInfo.ForeColor = System.Drawing.Color.DimGray
            Me.lblDataDirInfo.Location = New System.Drawing.Point(16, 56)
            Me.lblDataDirInfo.Name = "lblDataDirInfo"
            Me.lblDataDirInfo.Size = New System.Drawing.Size(520, 22)
            Me.lblDataDirInfo.TabIndex = 1
            Me.lblDataDirInfo.Text = "データ保存先:"
            '
            'btnApply
            '
            Me.btnApply.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnApply.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnApply.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnApply.ForeColor = System.Drawing.Color.White
            Me.btnApply.Location = New System.Drawing.Point(214, 440)
            Me.btnApply.Name = "btnApply"
            Me.btnApply.Size = New System.Drawing.Size(188, 36)
            Me.btnApply.TabIndex = 3
            Me.btnApply.Text = "設定を適用して起動"
            Me.btnApply.UseVisualStyleBackColor = False
            '
            'btnSkip
            '
            Me.btnSkip.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnSkip.Location = New System.Drawing.Point(410, 440)
            Me.btnSkip.Name = "btnSkip"
            Me.btnSkip.Size = New System.Drawing.Size(158, 36)
            Me.btnSkip.TabIndex = 4
            Me.btnSkip.Text = "あとで設定画面から行う"
            Me.btnSkip.UseVisualStyleBackColor = True
            '
            'FirstRunSetupDialog
            '
            Me.AcceptButton = Me.btnApply
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnSkip
            Me.ClientSize = New System.Drawing.Size(584, 490)
            Me.Controls.Add(Me.btnSkip)
            Me.Controls.Add(Me.btnApply)
            Me.Controls.Add(Me.grpDataPreserve)
            Me.Controls.Add(Me.grpOsLinks)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "FirstRunSetupDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools 初回セットアップ"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpOsLinks.ResumeLayout(False)
            Me.grpOsLinks.PerformLayout()
            Me.grpDataPreserve.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblSubtitle As System.Windows.Forms.Label
        Friend WithEvents grpOsLinks As System.Windows.Forms.GroupBox
        Friend WithEvents chkContextMenu As System.Windows.Forms.CheckBox
        Friend WithEvents chkSendTo As System.Windows.Forms.CheckBox
        Friend WithEvents chkGigaFileContextMenu As System.Windows.Forms.CheckBox
        Friend WithEvents chkGigaFileShortcuts As System.Windows.Forms.CheckBox
        Friend WithEvents chkProtocol As System.Windows.Forms.CheckBox
        Friend WithEvents chkWindowsStartup As System.Windows.Forms.CheckBox
        Friend WithEvents lblAutoUpdateNote As System.Windows.Forms.Label
        Friend WithEvents grpDataPreserve As System.Windows.Forms.GroupBox
        Friend WithEvents lblConfigStatus As System.Windows.Forms.Label
        Friend WithEvents lblDataDirInfo As System.Windows.Forms.Label
        Friend WithEvents btnApply As System.Windows.Forms.Button
        Friend WithEvents btnSkip As System.Windows.Forms.Button

    End Class

End Namespace
