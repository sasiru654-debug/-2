Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Public Class GigaFileUploadForm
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
            Me.lblHeader = New System.Windows.Forms.Label()
            Me.btnOsSetup = New System.Windows.Forms.Button()
            Me.lstTargets = New System.Windows.Forms.ListBox()
            Me.btnAddFolder = New System.Windows.Forms.Button()
            Me.btnAddFile = New System.Windows.Forms.Button()
            Me.btnClearTargets = New System.Windows.Forms.Button()
            Me.lblZipName = New System.Windows.Forms.Label()
            Me.txtZipName = New System.Windows.Forms.TextBox()
            Me.lblRetention = New System.Windows.Forms.Label()
            Me.cmbRetention = New System.Windows.Forms.ComboBox()
            Me.lblPassword = New System.Windows.Forms.Label()
            Me.txtPassword = New System.Windows.Forms.TextBox()
            Me.chkBatchSubFolders = New System.Windows.Forms.CheckBox()
            Me.chkAutoRecord = New System.Windows.Forms.CheckBox()
            Me.chkMarkSent = New System.Windows.Forms.CheckBox()
            Me.btnUpload = New System.Windows.Forms.Button()
            Me.btnCancel = New System.Windows.Forms.Button()
            Me.prgUpload = New System.Windows.Forms.ProgressBar()
            Me.lblStatus = New System.Windows.Forms.Label()
            Me.lblResultUrl = New System.Windows.Forms.Label()
            Me.txtResultUrl = New System.Windows.Forms.TextBox()
            Me.btnCopyUrl = New System.Windows.Forms.Button()
            Me.btnOpenBrowser = New System.Windows.Forms.Button()
            Me.lblDeleteKey = New System.Windows.Forms.Label()
            Me.txtDeleteKey = New System.Windows.Forms.TextBox()
            Me.btnCopyDeleteKey = New System.Windows.Forms.Button()
            Me.btnOpenMessageComposer = New System.Windows.Forms.Button()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.SuspendLayout()

            '
            ' lblHeader
            '
            Me.lblHeader.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!, System.Drawing.FontStyle.Bold)
            Me.lblHeader.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblHeader.Location = New System.Drawing.Point(16, 12)
            Me.lblHeader.Name = "lblHeader"
            Me.lblHeader.Size = New System.Drawing.Size(526, 24)
            Me.lblHeader.Text = "ギガファイル便アップローダー（ドラッグ＆ドロップ対応）"

            '
            ' btnOsSetup
            '
            Me.btnOsSetup.Location = New System.Drawing.Point(552, 10)
            Me.btnOsSetup.Name = "btnOsSetup"
            Me.btnOsSetup.Size = New System.Drawing.Size(112, 26)
            Me.btnOsSetup.TabIndex = 19
            Me.btnOsSetup.Text = "OS連携設定..."

            '
            ' lstTargets
            '
            Me.lstTargets.FormattingEnabled = True
            Me.lstTargets.ItemHeight = 16
            Me.lstTargets.Location = New System.Drawing.Point(16, 42)
            Me.lstTargets.Name = "lstTargets"
            Me.lstTargets.Size = New System.Drawing.Size(526, 84)
            Me.lstTargets.TabIndex = 0

            '
            ' btnAddFolder
            '
            Me.btnAddFolder.Location = New System.Drawing.Point(552, 42)
            Me.btnAddFolder.Name = "btnAddFolder"
            Me.btnAddFolder.Size = New System.Drawing.Size(112, 26)
            Me.btnAddFolder.TabIndex = 1
            Me.btnAddFolder.Text = "+ フォルダ追加"

            '
            ' btnAddFile
            '
            Me.btnAddFile.Location = New System.Drawing.Point(552, 72)
            Me.btnAddFile.Name = "btnAddFile"
            Me.btnAddFile.Size = New System.Drawing.Size(112, 26)
            Me.btnAddFile.TabIndex = 2
            Me.btnAddFile.Text = "+ ファイル追加"

            '
            ' btnClearTargets
            '
            Me.btnClearTargets.Location = New System.Drawing.Point(552, 102)
            Me.btnClearTargets.Name = "btnClearTargets"
            Me.btnClearTargets.Size = New System.Drawing.Size(112, 26)
            Me.btnClearTargets.TabIndex = 3
            Me.btnClearTargets.Text = "クリア"

            '
            ' lblZipName
            '
            Me.lblZipName.Location = New System.Drawing.Point(16, 138)
            Me.lblZipName.Name = "lblZipName"
            Me.lblZipName.Size = New System.Drawing.Size(130, 22)
            Me.lblZipName.Text = "ZIPファイル名:"

            '
            ' txtZipName
            '
            Me.txtZipName.Location = New System.Drawing.Point(150, 135)
            Me.txtZipName.Name = "txtZipName"
            Me.txtZipName.Size = New System.Drawing.Size(514, 23)
            Me.txtZipName.TabIndex = 4

            '
            ' lblRetention
            '
            Me.lblRetention.Location = New System.Drawing.Point(16, 170)
            Me.lblRetention.Name = "lblRetention"
            Me.lblRetention.Size = New System.Drawing.Size(130, 22)
            Me.lblRetention.Text = "保持期限:"

            '
            ' cmbRetention
            '
            Me.cmbRetention.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbRetention.Items.AddRange(New Object() {"3日", "5日", "7日", "14日", "30日", "60日", "100日"})
            Me.cmbRetention.Location = New System.Drawing.Point(150, 167)
            Me.cmbRetention.Name = "cmbRetention"
            Me.cmbRetention.Size = New System.Drawing.Size(130, 23)
            Me.cmbRetention.TabIndex = 5

            '
            ' lblPassword
            '
            Me.lblPassword.Location = New System.Drawing.Point(304, 170)
            Me.lblPassword.Name = "lblPassword"
            Me.lblPassword.Size = New System.Drawing.Size(110, 22)
            Me.lblPassword.Text = "DLパスワード:"

            '
            ' txtPassword
            '
            Me.txtPassword.Location = New System.Drawing.Point(418, 167)
            Me.txtPassword.Name = "txtPassword"
            Me.txtPassword.Size = New System.Drawing.Size(246, 23)
            Me.txtPassword.TabIndex = 6

            '
            ' chkBatchSubFolders
            '
            Me.chkBatchSubFolders.AutoSize = True
            Me.chkBatchSubFolders.Location = New System.Drawing.Point(150, 198)
            Me.chkBatchSubFolders.Name = "chkBatchSubFolders"
            Me.chkBatchSubFolders.Size = New System.Drawing.Size(470, 19)
            Me.chkBatchSubFolders.TabIndex = 7
            Me.chkBatchSubFolders.Text = "子フォルダごとに個別分割ZIP化してアップロードする（日付親フォルダ選択時）"

            '
            ' chkAutoRecord
            '
            Me.chkAutoRecord.AutoSize = True
            Me.chkAutoRecord.Checked = True
            Me.chkAutoRecord.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkAutoRecord.Location = New System.Drawing.Point(150, 222)
            Me.chkAutoRecord.Name = "chkAutoRecord"
            Me.chkAutoRecord.Size = New System.Drawing.Size(440, 19)
            Me.chkAutoRecord.TabIndex = 8
            Me.chkAutoRecord.Text = "完了後に 写真情報.txt（ペア同期）および Excel管理台帳 へURL・期限を記録する"

            '
            ' chkMarkSent
            '
            Me.chkMarkSent.AutoSize = True
            Me.chkMarkSent.Checked = False
            Me.chkMarkSent.Location = New System.Drawing.Point(150, 246)
            Me.chkMarkSent.Name = "chkMarkSent"
            Me.chkMarkSent.Size = New System.Drawing.Size(390, 19)
            Me.chkMarkSent.TabIndex = 9
            Me.chkMarkSent.Text = "アップロード完了時に「送付済み」へ更新する（未チェック時はDMコピーで更新）"

            '
            ' btnUpload
            '
            Me.btnUpload.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnUpload.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnUpload.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnUpload.ForeColor = System.Drawing.Color.White
            Me.btnUpload.Location = New System.Drawing.Point(16, 274)
            Me.btnUpload.Name = "btnUpload"
            Me.btnUpload.Size = New System.Drawing.Size(210, 36)
            Me.btnUpload.TabIndex = 10
            Me.btnUpload.Text = "アップロード開始"
            Me.btnUpload.UseVisualStyleBackColor = False

            '
            ' btnCancel
            '
            Me.btnCancel.Enabled = False
            Me.btnCancel.Location = New System.Drawing.Point(236, 274)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(106, 36)
            Me.btnCancel.TabIndex = 11
            Me.btnCancel.Text = "中止"

            '
            ' prgUpload
            '
            Me.prgUpload.Location = New System.Drawing.Point(354, 280)
            Me.prgUpload.Name = "prgUpload"
            Me.prgUpload.Size = New System.Drawing.Size(310, 24)
            Me.prgUpload.TabIndex = 12

            '
            ' lblStatus
            '
            Me.lblStatus.AutoEllipsis = True
            Me.lblStatus.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblStatus.ForeColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.lblStatus.Location = New System.Drawing.Point(16, 317)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(648, 20)
            Me.lblStatus.Text = "待機中：「アップロード開始」を押してください。"

            '
            ' lblResultUrl
            '
            Me.lblResultUrl.Location = New System.Drawing.Point(16, 346)
            Me.lblResultUrl.Name = "lblResultUrl"
            Me.lblResultUrl.Size = New System.Drawing.Size(130, 22)
            Me.lblResultUrl.Text = "発行URL:"

            '
            ' txtResultUrl
            '
            Me.txtResultUrl.Location = New System.Drawing.Point(150, 343)
            Me.txtResultUrl.Name = "txtResultUrl"
            Me.txtResultUrl.ReadOnly = True
            Me.txtResultUrl.Size = New System.Drawing.Size(338, 23)
            Me.txtResultUrl.TabIndex = 13

            '
            ' btnCopyUrl
            '
            Me.btnCopyUrl.Enabled = False
            Me.btnCopyUrl.Location = New System.Drawing.Point(496, 342)
            Me.btnCopyUrl.Name = "btnCopyUrl"
            Me.btnCopyUrl.Size = New System.Drawing.Size(80, 25)
            Me.btnCopyUrl.TabIndex = 14
            Me.btnCopyUrl.Text = "コピー"

            '
            ' btnOpenBrowser
            '
            Me.btnOpenBrowser.Enabled = False
            Me.btnOpenBrowser.Location = New System.Drawing.Point(584, 342)
            Me.btnOpenBrowser.Name = "btnOpenBrowser"
            Me.btnOpenBrowser.Size = New System.Drawing.Size(80, 25)
            Me.btnOpenBrowser.TabIndex = 15
            Me.btnOpenBrowser.Text = "開く"

            '
            ' lblDeleteKey
            '
            Me.lblDeleteKey.Location = New System.Drawing.Point(16, 378)
            Me.lblDeleteKey.Name = "lblDeleteKey"
            Me.lblDeleteKey.Size = New System.Drawing.Size(130, 22)
            Me.lblDeleteKey.Text = "削除キー:"

            '
            ' txtDeleteKey
            '
            Me.txtDeleteKey.Location = New System.Drawing.Point(150, 375)
            Me.txtDeleteKey.Name = "txtDeleteKey"
            Me.txtDeleteKey.ReadOnly = True
            Me.txtDeleteKey.Size = New System.Drawing.Size(166, 23)
            Me.txtDeleteKey.TabIndex = 16

            '
            ' btnCopyDeleteKey
            '
            Me.btnCopyDeleteKey.Enabled = False
            Me.btnCopyDeleteKey.Location = New System.Drawing.Point(324, 374)
            Me.btnCopyDeleteKey.Name = "btnCopyDeleteKey"
            Me.btnCopyDeleteKey.Size = New System.Drawing.Size(116, 25)
            Me.btnCopyDeleteKey.TabIndex = 17
            Me.btnCopyDeleteKey.Text = "削除キーコピー"

            '
            ' btnOpenMessageComposer
            '
            Me.btnOpenMessageComposer.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnOpenMessageComposer.Enabled = False
            Me.btnOpenMessageComposer.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenMessageComposer.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOpenMessageComposer.ForeColor = System.Drawing.Color.White
            Me.btnOpenMessageComposer.Location = New System.Drawing.Point(452, 373)
            Me.btnOpenMessageComposer.Name = "btnOpenMessageComposer"
            Me.btnOpenMessageComposer.Size = New System.Drawing.Size(212, 27)
            Me.btnOpenMessageComposer.TabIndex = 18
            Me.btnOpenMessageComposer.Text = "送付メッセージ作成"
            Me.btnOpenMessageComposer.UseVisualStyleBackColor = False

            '
            ' txtLog
            '
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.txtLog.Location = New System.Drawing.Point(16, 412)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(648, 144)
            Me.txtLog.TabIndex = 20

            '
            ' GigaFileUploadForm
            '
            Me.AllowDrop = True
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.White
            Me.ClientSize = New System.Drawing.Size(680, 570)
            Me.Controls.Add(Me.lblHeader)
            Me.Controls.Add(Me.btnOsSetup)
            Me.Controls.Add(Me.lstTargets)
            Me.Controls.Add(Me.btnAddFolder)
            Me.Controls.Add(Me.btnAddFile)
            Me.Controls.Add(Me.btnClearTargets)
            Me.Controls.Add(Me.lblZipName)
            Me.Controls.Add(Me.txtZipName)
            Me.Controls.Add(Me.lblRetention)
            Me.Controls.Add(Me.cmbRetention)
            Me.Controls.Add(Me.lblPassword)
            Me.Controls.Add(Me.txtPassword)
            Me.Controls.Add(Me.chkBatchSubFolders)
            Me.Controls.Add(Me.chkAutoRecord)
            Me.Controls.Add(Me.chkMarkSent)
            Me.Controls.Add(Me.btnUpload)
            Me.Controls.Add(Me.btnCancel)
            Me.Controls.Add(Me.prgUpload)
            Me.Controls.Add(Me.lblStatus)
            Me.Controls.Add(Me.lblResultUrl)
            Me.Controls.Add(Me.txtResultUrl)
            Me.Controls.Add(Me.btnCopyUrl)
            Me.Controls.Add(Me.btnOpenBrowser)
            Me.Controls.Add(Me.lblDeleteKey)
            Me.Controls.Add(Me.txtDeleteKey)
            Me.Controls.Add(Me.btnCopyDeleteKey)
            Me.Controls.Add(Me.btnOpenMessageComposer)
            Me.Controls.Add(Me.txtLog)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle
            Me.MaximizeBox = False
            Me.Name = "GigaFileUploadForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "PhotoTools ギガファイル便アップローダー（VB.NET版）"
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents lblHeader As System.Windows.Forms.Label
        Friend WithEvents btnOsSetup As System.Windows.Forms.Button
        Friend WithEvents lstTargets As System.Windows.Forms.ListBox
        Friend WithEvents btnAddFolder As System.Windows.Forms.Button
        Friend WithEvents btnAddFile As System.Windows.Forms.Button
        Friend WithEvents btnClearTargets As System.Windows.Forms.Button
        Friend WithEvents lblZipName As System.Windows.Forms.Label
        Friend WithEvents txtZipName As System.Windows.Forms.TextBox
        Friend WithEvents lblRetention As System.Windows.Forms.Label
        Friend WithEvents cmbRetention As System.Windows.Forms.ComboBox
        Friend WithEvents lblPassword As System.Windows.Forms.Label
        Friend WithEvents txtPassword As System.Windows.Forms.TextBox
        Friend WithEvents chkBatchSubFolders As System.Windows.Forms.CheckBox
        Friend WithEvents chkAutoRecord As System.Windows.Forms.CheckBox
        Friend WithEvents chkMarkSent As System.Windows.Forms.CheckBox
        Friend WithEvents btnUpload As System.Windows.Forms.Button
        Friend WithEvents btnCancel As System.Windows.Forms.Button
        Friend WithEvents prgUpload As System.Windows.Forms.ProgressBar
        Friend WithEvents lblStatus As System.Windows.Forms.Label
        Friend WithEvents lblResultUrl As System.Windows.Forms.Label
        Friend WithEvents txtResultUrl As System.Windows.Forms.TextBox
        Friend WithEvents btnCopyUrl As System.Windows.Forms.Button
        Friend WithEvents btnOpenBrowser As System.Windows.Forms.Button
        Friend WithEvents lblDeleteKey As System.Windows.Forms.Label
        Friend WithEvents txtDeleteKey As System.Windows.Forms.TextBox
        Friend WithEvents btnCopyDeleteKey As System.Windows.Forms.Button
        Friend WithEvents btnOpenMessageComposer As System.Windows.Forms.Button
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
    End Class

End Namespace
