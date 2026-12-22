Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Public Class InstallerWizardForm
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
            Me.lblModeBadge = New System.Windows.Forms.Label()
            Me.lblHeaderTitle = New System.Windows.Forms.Label()
            Me.lblHeaderSub = New System.Windows.Forms.Label()
            Me.grpStatus = New System.Windows.Forms.GroupBox()
            Me.lblVersionCompare = New System.Windows.Forms.Label()
            Me.lblDataProtectNote = New System.Windows.Forms.Label()
            Me.grpLocation = New System.Windows.Forms.GroupBox()
            Me.lblInstallDir = New System.Windows.Forms.Label()
            Me.txtInstallDir = New System.Windows.Forms.TextBox()
            Me.btnBrowseDir = New System.Windows.Forms.Button()
            Me.chkUnlockDir = New System.Windows.Forms.CheckBox()
            Me.chkCleanupLegacyPs = New System.Windows.Forms.CheckBox()
            Me.grpOptions = New System.Windows.Forms.GroupBox()
            Me.chkDesktopShortcut = New System.Windows.Forms.CheckBox()
            Me.chkStartMenuShortcut = New System.Windows.Forms.CheckBox()
            Me.chkOverwriteOsReg = New System.Windows.Forms.CheckBox()
            Me.chkContextMenu = New System.Windows.Forms.CheckBox()
            Me.chkSendTo = New System.Windows.Forms.CheckBox()
            Me.chkGigaContextMenu = New System.Windows.Forms.CheckBox()
            Me.chkGigaShortcuts = New System.Windows.Forms.CheckBox()
            Me.chkProtocol = New System.Windows.Forms.CheckBox()
            Me.chkWindowsStartup = New System.Windows.Forms.CheckBox()
            Me.lblProgressStatus = New System.Windows.Forms.Label()
            Me.prgInstall = New System.Windows.Forms.ProgressBar()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.chkLaunchAfter = New System.Windows.Forms.CheckBox()
            Me.btnAction = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpStatus.SuspendLayout()
            Me.grpLocation.SuspendLayout()
            Me.grpOptions.SuspendLayout()
            Me.SuspendLayout()

            ' pnlHeader
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(660, 82)
            Me.pnlHeader.Controls.Add(Me.lblModeBadge)
            Me.pnlHeader.Controls.Add(Me.lblHeaderTitle)
            Me.pnlHeader.Controls.Add(Me.lblHeaderSub)

            ' lblHeaderTitle
            Me.lblHeaderTitle.AutoSize = True
            Me.lblHeaderTitle.Font = New System.Drawing.Font("Yu Gothic UI", 14.0!, System.Drawing.FontStyle.Bold)
            Me.lblHeaderTitle.ForeColor = System.Drawing.Color.White
            Me.lblHeaderTitle.Location = New System.Drawing.Point(18, 12)
            Me.lblHeaderTitle.Name = "lblHeaderTitle"
            Me.lblHeaderTitle.Text = "PhotoTools (VB.NET版) セットアップ"

            ' lblModeBadge
            Me.lblModeBadge.AutoSize = True
            Me.lblModeBadge.BackColor = System.Drawing.Color.FromArgb(255, 255, 255)
            Me.lblModeBadge.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.lblModeBadge.ForeColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.lblModeBadge.Location = New System.Drawing.Point(500, 16)
            Me.lblModeBadge.Name = "lblModeBadge"
            Me.lblModeBadge.Padding = New System.Windows.Forms.Padding(8, 3, 8, 3)
            Me.lblModeBadge.Text = "新規インストール"

            ' lblHeaderSub
            Me.lblHeaderSub.AutoSize = True
            Me.lblHeaderSub.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.lblHeaderSub.ForeColor = System.Drawing.Color.FromArgb(224, 242, 254)
            Me.lblHeaderSub.Location = New System.Drawing.Point(20, 48)
            Me.lblHeaderSub.Name = "lblHeaderSub"
            Me.lblHeaderSub.Text = "管理者権限不要・1ファイル完結のインストーラーです"

            ' grpStatus
            Me.grpStatus.BackColor = System.Drawing.Color.White
            Me.grpStatus.Location = New System.Drawing.Point(16, 94)
            Me.grpStatus.Name = "grpStatus"
            Me.grpStatus.Size = New System.Drawing.Size(628, 76)
            Me.grpStatus.Text = "導入状態・バージョン情報"
            Me.grpStatus.Controls.Add(Me.lblVersionCompare)
            Me.grpStatus.Controls.Add(Me.lblDataProtectNote)

            ' lblVersionCompare
            Me.lblVersionCompare.AutoSize = True
            Me.lblVersionCompare.Font = New System.Drawing.Font("Consolas", 10.0!, System.Drawing.FontStyle.Bold)
            Me.lblVersionCompare.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblVersionCompare.Location = New System.Drawing.Point(14, 22)
            Me.lblVersionCompare.Name = "lblVersionCompare"
            Me.lblVersionCompare.Text = "新規導入バージョン: v1.1.0"

            ' lblDataProtectNote
            Me.lblDataProtectNote.ForeColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.lblDataProtectNote.Location = New System.Drawing.Point(14, 46)
            Me.lblDataProtectNote.Name = "lblDataProtectNote"
            Me.lblDataProtectNote.Size = New System.Drawing.Size(600, 22)
            Me.lblDataProtectNote.Text = "D:\PhotoTools 内の settings.ini・data フォルダ・既存ファイルは上書き時もすべて保護されます。"

            ' grpLocation
            Me.grpLocation.BackColor = System.Drawing.Color.White
            Me.grpLocation.Location = New System.Drawing.Point(16, 178)
            Me.grpLocation.Name = "grpLocation"
            Me.grpLocation.Size = New System.Drawing.Size(628, 108)
            Me.grpLocation.Text = "インストール先フォルダ（既定: D:\PhotoTools / 管理者権限不要）"
            Me.grpLocation.Controls.Add(Me.lblInstallDir)
            Me.grpLocation.Controls.Add(Me.txtInstallDir)
            Me.grpLocation.Controls.Add(Me.btnBrowseDir)
            Me.grpLocation.Controls.Add(Me.chkUnlockDir)
            Me.grpLocation.Controls.Add(Me.chkCleanupLegacyPs)

            ' lblInstallDir
            Me.lblInstallDir.AutoSize = True
            Me.lblInstallDir.Location = New System.Drawing.Point(14, 26)
            Me.lblInstallDir.Name = "lblInstallDir"
            Me.lblInstallDir.Text = "フォルダ:"

            ' txtInstallDir
            Me.txtInstallDir.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtInstallDir.Location = New System.Drawing.Point(78, 22)
            Me.txtInstallDir.Name = "txtInstallDir"
            Me.txtInstallDir.Size = New System.Drawing.Size(446, 24)

            ' btnBrowseDir
            Me.btnBrowseDir.Location = New System.Drawing.Point(532, 21)
            Me.btnBrowseDir.Name = "btnBrowseDir"
            Me.btnBrowseDir.Size = New System.Drawing.Size(82, 26)
            Me.btnBrowseDir.Text = "参照..."

            ' chkUnlockDir
            Me.chkUnlockDir.AutoSize = True
            Me.chkUnlockDir.Location = New System.Drawing.Point(78, 54)
            Me.chkUnlockDir.Name = "chkUnlockDir"
            Me.chkUnlockDir.Text = "既導入フォルダを変更する（通常アップデートでは変更不要）"
            Me.chkUnlockDir.Visible = False

            ' chkCleanupLegacyPs
            Me.chkCleanupLegacyPs.AutoSize = True
            Me.chkCleanupLegacyPs.Checked = True
            Me.chkCleanupLegacyPs.ForeColor = System.Drawing.Color.FromArgb(180, 83, 9)
            Me.chkCleanupLegacyPs.Location = New System.Drawing.Point(78, 78)
            Me.chkCleanupLegacyPs.Name = "chkCleanupLegacyPs"
            Me.chkCleanupLegacyPs.Text = "旧PowerShell版の不要ファイルを削除する（settings.ini・data等は保護）"
            Me.chkCleanupLegacyPs.Visible = False

            ' grpOptions
            Me.grpOptions.BackColor = System.Drawing.Color.White
            Me.grpOptions.Location = New System.Drawing.Point(16, 294)
            Me.grpOptions.Name = "grpOptions"
            Me.grpOptions.Size = New System.Drawing.Size(628, 194)
            Me.grpOptions.Text = "ショートカット ＆ Windows OS連携オプション"
            Me.grpOptions.Controls.Add(Me.chkDesktopShortcut)
            Me.grpOptions.Controls.Add(Me.chkStartMenuShortcut)
            Me.grpOptions.Controls.Add(Me.chkOverwriteOsReg)
            Me.grpOptions.Controls.Add(Me.chkContextMenu)
            Me.grpOptions.Controls.Add(Me.chkSendTo)
            Me.grpOptions.Controls.Add(Me.chkGigaContextMenu)
            Me.grpOptions.Controls.Add(Me.chkGigaShortcuts)
            Me.grpOptions.Controls.Add(Me.chkProtocol)
            Me.grpOptions.Controls.Add(Me.chkWindowsStartup)

            ' chkDesktopShortcut
            Me.chkDesktopShortcut.AutoSize = True
            Me.chkDesktopShortcut.Checked = True
            Me.chkDesktopShortcut.Location = New System.Drawing.Point(16, 24)
            Me.chkDesktopShortcut.Name = "chkDesktopShortcut"
            Me.chkDesktopShortcut.Text = "デスクトップにショートカットを作成"

            ' chkStartMenuShortcut
            Me.chkStartMenuShortcut.AutoSize = True
            Me.chkStartMenuShortcut.Checked = True
            Me.chkStartMenuShortcut.Location = New System.Drawing.Point(312, 24)
            Me.chkStartMenuShortcut.Name = "chkStartMenuShortcut"
            Me.chkStartMenuShortcut.Text = "スタートメニューにショートカットを作成"

            ' chkOverwriteOsReg
            Me.chkOverwriteOsReg.AutoSize = True
            Me.chkOverwriteOsReg.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold)
            Me.chkOverwriteOsReg.ForeColor = System.Drawing.Color.FromArgb(29, 78, 216)
            Me.chkOverwriteOsReg.Location = New System.Drawing.Point(16, 52)
            Me.chkOverwriteOsReg.Name = "chkOverwriteOsReg"
            Me.chkOverwriteOsReg.Text = "OS連携設定も下記チェック内容で再登録する（OFF時は現在のOS連携設定を維持して自動再同期）"
            Me.chkOverwriteOsReg.Visible = False

            ' chkContextMenu
            Me.chkContextMenu.AutoSize = True
            Me.chkContextMenu.Checked = True
            Me.chkContextMenu.Location = New System.Drawing.Point(16, 80)
            Me.chkContextMenu.Name = "chkContextMenu"
            Me.chkContextMenu.Text = "フォルダ右クリック（被写体プロパティ）"

            ' chkSendTo
            Me.chkSendTo.AutoSize = True
            Me.chkSendTo.Checked = True
            Me.chkSendTo.Location = New System.Drawing.Point(312, 80)
            Me.chkSendTo.Name = "chkSendTo"
            Me.chkSendTo.Text = "送る (SendTo) ギガファイル便"

            ' chkGigaContextMenu
            Me.chkGigaContextMenu.AutoSize = True
            Me.chkGigaContextMenu.Checked = True
            Me.chkGigaContextMenu.Location = New System.Drawing.Point(16, 108)
            Me.chkGigaContextMenu.Name = "chkGigaContextMenu"
            Me.chkGigaContextMenu.Text = "フォルダ／ファイル右クリック（ギガファイル便）"

            ' chkGigaShortcuts
            Me.chkGigaShortcuts.AutoSize = True
            Me.chkGigaShortcuts.Checked = True
            Me.chkGigaShortcuts.Location = New System.Drawing.Point(312, 108)
            Me.chkGigaShortcuts.Name = "chkGigaShortcuts"
            Me.chkGigaShortcuts.Text = "ギガファイル便ショートカット同時作成"

            ' chkProtocol
            Me.chkProtocol.AutoSize = True
            Me.chkProtocol.Checked = True
            Me.chkProtocol.Location = New System.Drawing.Point(16, 136)
            Me.chkProtocol.Name = "chkProtocol"
            Me.chkProtocol.Text = "phototools:// カスタムプロトコル（Excel台帳リンク連携）"

            ' chkWindowsStartup
            Me.chkWindowsStartup.AutoSize = True
            Me.chkWindowsStartup.Checked = True
            Me.chkWindowsStartup.Location = New System.Drawing.Point(16, 164)
            Me.chkWindowsStartup.Name = "chkWindowsStartup"
            Me.chkWindowsStartup.Text = "Windows 起動時にトレイ常駐で自動起動する（設定・トレイからいつでもOFF切替可）"

            ' lblProgressStatus
            Me.lblProgressStatus.AutoSize = True
            Me.lblProgressStatus.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.lblProgressStatus.Location = New System.Drawing.Point(16, 498)
            Me.lblProgressStatus.Name = "lblProgressStatus"
            Me.lblProgressStatus.Text = "待機中 — 「インストール開始」をクリックすると処理が始まります。"

            ' prgInstall
            Me.prgInstall.Location = New System.Drawing.Point(16, 518)
            Me.prgInstall.Name = "prgInstall"
            Me.prgInstall.Size = New System.Drawing.Size(628, 18)

            ' txtLog
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.txtLog.Font = New System.Drawing.Font("Consolas", 8.5!)
            Me.txtLog.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240)
            Me.txtLog.Location = New System.Drawing.Point(16, 542)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(628, 104)

            ' chkLaunchAfter
            Me.chkLaunchAfter.AutoSize = True
            Me.chkLaunchAfter.Checked = True
            Me.chkLaunchAfter.Location = New System.Drawing.Point(18, 664)
            Me.chkLaunchAfter.Name = "chkLaunchAfter"
            Me.chkLaunchAfter.Text = "完了後にアプリを起動する"

            ' btnAction
            Me.btnAction.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnAction.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAction.Font = New System.Drawing.Font("Yu Gothic UI", 10.0!, System.Drawing.FontStyle.Bold)
            Me.btnAction.ForeColor = System.Drawing.Color.White
            Me.btnAction.Location = New System.Drawing.Point(338, 656)
            Me.btnAction.Name = "btnAction"
            Me.btnAction.Size = New System.Drawing.Size(196, 38)
            Me.btnAction.Text = "インストール開始"

            ' btnClose
            Me.btnClose.Location = New System.Drawing.Point(542, 656)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(102, 38)
            Me.btnClose.Text = "閉じる"

            ' InstallerWizardForm
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.ClientSize = New System.Drawing.Size(660, 708)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnAction)
            Me.Controls.Add(Me.chkLaunchAfter)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.prgInstall)
            Me.Controls.Add(Me.lblProgressStatus)
            Me.Controls.Add(Me.grpOptions)
            Me.Controls.Add(Me.grpLocation)
            Me.Controls.Add(Me.grpStatus)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.Name = "InstallerWizardForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools セットアップ"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpStatus.ResumeLayout(False)
            Me.grpStatus.PerformLayout()
            Me.grpLocation.ResumeLayout(False)
            Me.grpLocation.PerformLayout()
            Me.grpOptions.ResumeLayout(False)
            Me.grpOptions.PerformLayout()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblModeBadge As System.Windows.Forms.Label
        Friend WithEvents lblHeaderTitle As System.Windows.Forms.Label
        Friend WithEvents lblHeaderSub As System.Windows.Forms.Label
        Friend WithEvents grpStatus As System.Windows.Forms.GroupBox
        Friend WithEvents lblVersionCompare As System.Windows.Forms.Label
        Friend WithEvents lblDataProtectNote As System.Windows.Forms.Label
        Friend WithEvents grpLocation As System.Windows.Forms.GroupBox
        Friend WithEvents lblInstallDir As System.Windows.Forms.Label
        Friend WithEvents txtInstallDir As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseDir As System.Windows.Forms.Button
        Friend WithEvents chkUnlockDir As System.Windows.Forms.CheckBox
        Friend WithEvents chkCleanupLegacyPs As System.Windows.Forms.CheckBox
        Friend WithEvents grpOptions As System.Windows.Forms.GroupBox
        Friend WithEvents chkDesktopShortcut As System.Windows.Forms.CheckBox
        Friend WithEvents chkStartMenuShortcut As System.Windows.Forms.CheckBox
        Friend WithEvents chkOverwriteOsReg As System.Windows.Forms.CheckBox
        Friend WithEvents chkContextMenu As System.Windows.Forms.CheckBox
        Friend WithEvents chkSendTo As System.Windows.Forms.CheckBox
        Friend WithEvents chkGigaContextMenu As System.Windows.Forms.CheckBox
        Friend WithEvents chkGigaShortcuts As System.Windows.Forms.CheckBox
        Friend WithEvents chkProtocol As System.Windows.Forms.CheckBox
        Friend WithEvents chkWindowsStartup As System.Windows.Forms.CheckBox
        Friend WithEvents lblProgressStatus As System.Windows.Forms.Label
        Friend WithEvents prgInstall As System.Windows.Forms.ProgressBar
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents chkLaunchAfter As System.Windows.Forms.CheckBox
        Friend WithEvents btnAction As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
