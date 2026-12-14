Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Public Class UninstallConfirmDialog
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
            Me.lblSummary = New System.Windows.Forms.Label()
            Me.grpTarget = New System.Windows.Forms.GroupBox()
            Me.lblInstallDir = New System.Windows.Forms.Label()
            Me.lblVersion = New System.Windows.Forms.Label()
            Me.chkRemoveUserData = New System.Windows.Forms.CheckBox()
            Me.lblDataNote = New System.Windows.Forms.Label()
            Me.btnUninstall = New System.Windows.Forms.Button()
            Me.btnCancel = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpTarget.SuspendLayout()
            Me.SuspendLayout()

            ' pnlHeader
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(153, 27, 27)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(540, 68)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Controls.Add(Me.lblSubtitle)

            ' lblTitle
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 13.0!, System.Drawing.FontStyle.Bold)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(16, 10)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Text = "アンインストール確認"

            ' lblSubtitle
            Me.lblSubtitle.AutoSize = True
            Me.lblSubtitle.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(254, 226, 226)
            Me.lblSubtitle.Location = New System.Drawing.Point(18, 40)
            Me.lblSubtitle.Name = "lblSubtitle"
            Me.lblSubtitle.Text = "OS連携（右クリック・送る・ショートカット・プロトコル）とプログラム本体を削除します"

            ' lblSummary
            Me.lblSummary.Location = New System.Drawing.Point(18, 82)
            Me.lblSummary.Name = "lblSummary"
            Me.lblSummary.Size = New System.Drawing.Size(504, 38)
            Me.lblSummary.Text = "以下のアプリケーションをこのPC（現在のユーザー）からアンインストールします。よろしいですか？"

            ' grpTarget
            Me.grpTarget.Location = New System.Drawing.Point(18, 126)
            Me.grpTarget.Name = "grpTarget"
            Me.grpTarget.Size = New System.Drawing.Size(504, 82)
            Me.grpTarget.Text = "対象アプリケーション"
            Me.grpTarget.Controls.Add(Me.lblVersion)
            Me.grpTarget.Controls.Add(Me.lblInstallDir)

            ' lblVersion
            Me.lblVersion.AutoSize = True
            Me.lblVersion.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblVersion.Location = New System.Drawing.Point(14, 24)
            Me.lblVersion.Name = "lblVersion"
            Me.lblVersion.Text = "PhotoTools (VB.NET版)  v1.1.0"

            ' lblInstallDir
            Me.lblInstallDir.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.lblInstallDir.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105)
            Me.lblInstallDir.Location = New System.Drawing.Point(14, 48)
            Me.lblInstallDir.Name = "lblInstallDir"
            Me.lblInstallDir.Size = New System.Drawing.Size(476, 24)
            Me.lblInstallDir.Text = "場所: "

            ' chkRemoveUserData
            Me.chkRemoveUserData.AutoSize = True
            Me.chkRemoveUserData.Location = New System.Drawing.Point(20, 222)
            Me.chkRemoveUserData.Name = "chkRemoveUserData"
            Me.chkRemoveUserData.Text = "ユーザー設定・履歴データ (%LocalAppData%\PhotoTools_Net) も削除する"
            Me.chkRemoveUserData.Checked = False

            ' lblDataNote
            Me.lblDataNote.ForeColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.lblDataNote.Location = New System.Drawing.Point(20, 248)
            Me.lblDataNote.Name = "lblDataNote"
            Me.lblDataNote.Size = New System.Drawing.Size(502, 34)
            Me.lblDataNote.Text = "※ D:\PhotoTools\ 内の settings.ini・data (履歴/ログ)・共存アプリ・写真・Excel台帳はチェック有無にかかわらず保護されます。"

            ' btnUninstall
            Me.btnUninstall.BackColor = System.Drawing.Color.FromArgb(185, 28, 28)
            Me.btnUninstall.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnUninstall.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnUninstall.ForeColor = System.Drawing.Color.White
            Me.btnUninstall.Location = New System.Drawing.Point(244, 296)
            Me.btnUninstall.Name = "btnUninstall"
            Me.btnUninstall.Size = New System.Drawing.Size(174, 34)
            Me.btnUninstall.Text = "アンインストール実行"

            ' btnCancel
            Me.btnCancel.Location = New System.Drawing.Point(426, 296)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(96, 34)
            Me.btnCancel.Text = "キャンセル"

            ' UninstallConfirmDialog
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.ClientSize = New System.Drawing.Size(540, 346)
            Me.Controls.Add(Me.btnCancel)
            Me.Controls.Add(Me.btnUninstall)
            Me.Controls.Add(Me.lblDataNote)
            Me.Controls.Add(Me.chkRemoveUserData)
            Me.Controls.Add(Me.grpTarget)
            Me.Controls.Add(Me.lblSummary)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "UninstallConfirmDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools アンインストール"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpTarget.ResumeLayout(False)
            Me.grpTarget.PerformLayout()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblSubtitle As System.Windows.Forms.Label
        Friend WithEvents lblSummary As System.Windows.Forms.Label
        Friend WithEvents grpTarget As System.Windows.Forms.GroupBox
        Friend WithEvents lblInstallDir As System.Windows.Forms.Label
        Friend WithEvents lblVersion As System.Windows.Forms.Label
        Friend WithEvents chkRemoveUserData As System.Windows.Forms.CheckBox
        Friend WithEvents lblDataNote As System.Windows.Forms.Label
        Friend WithEvents btnUninstall As System.Windows.Forms.Button
        Friend WithEvents btnCancel As System.Windows.Forms.Button

    End Class

End Namespace
