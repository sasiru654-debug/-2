Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class MessageComposerForm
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
            Me.btnOpenTplSettings = New System.Windows.Forms.Button()
            Me.grpCond = New System.Windows.Forms.GroupBox()
            Me.lblRecipient = New System.Windows.Forms.Label()
            Me.cmbRecipient = New System.Windows.Forms.ComboBox()
            Me.lblTemplate = New System.Windows.Forms.Label()
            Me.cmbTemplate = New System.Windows.Forms.ComboBox()
            Me.rdoGiga = New System.Windows.Forms.RadioButton()
            Me.rdoMega = New System.Windows.Forms.RadioButton()
            Me.lblMegaComment = New System.Windows.Forms.Label()
            Me.cmbMegaComment = New System.Windows.Forms.ComboBox()
            Me.lblDlPw = New System.Windows.Forms.Label()
            Me.txtDlPw = New System.Windows.Forms.TextBox()
            Me.lblExpiry = New System.Windows.Forms.Label()
            Me.txtExpiry = New System.Windows.Forms.TextBox()
            Me.grpFolders = New System.Windows.Forms.GroupBox()
            Me.lvFolders = New System.Windows.Forms.ListView()
            Me.colFolder = New System.Windows.Forms.ColumnHeader()
            Me.colPersons = New System.Windows.Forms.ColumnHeader()
            Me.colCostume = New System.Windows.Forms.ColumnHeader()
            Me.colGiga = New System.Windows.Forms.ColumnHeader()
            Me.colMega = New System.Windows.Forms.ColumnHeader()
            Me.colSent = New System.Windows.Forms.ColumnHeader()
            Me.btnCreateMsg = New System.Windows.Forms.Button()
            Me.btnOpenSelectedMega = New System.Windows.Forms.Button()
            Me.lblStatusMsg = New System.Windows.Forms.Label()
            Me.grpBody = New System.Windows.Forms.GroupBox()
            Me.txtMessage = New System.Windows.Forms.TextBox()
            Me.chkMarkSent = New System.Windows.Forms.CheckBox()
            Me.btnCopyMessage = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpCond.SuspendLayout()
            Me.grpFolders.SuspendLayout()
            Me.grpBody.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.btnOpenTplSettings)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(824, 52)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 15)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(260, 20)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "送付メッセージ作成 (PhotoTools VB.NET)"
            '
            'btnOpenTplSettings
            '
            Me.btnOpenTplSettings.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenTplSettings.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.btnOpenTplSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenTplSettings.Location = New System.Drawing.Point(626, 11)
            Me.btnOpenTplSettings.Name = "btnOpenTplSettings"
            Me.btnOpenTplSettings.Size = New System.Drawing.Size(185, 30)
            Me.btnOpenTplSettings.TabIndex = 1
            Me.btnOpenTplSettings.Text = "定型文・MEGAコメント設定"
            Me.btnOpenTplSettings.UseVisualStyleBackColor = False
            '
            'grpCond
            '
            Me.grpCond.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpCond.Controls.Add(Me.txtExpiry)
            Me.grpCond.Controls.Add(Me.lblExpiry)
            Me.grpCond.Controls.Add(Me.txtDlPw)
            Me.grpCond.Controls.Add(Me.lblDlPw)
            Me.grpCond.Controls.Add(Me.cmbMegaComment)
            Me.grpCond.Controls.Add(Me.lblMegaComment)
            Me.grpCond.Controls.Add(Me.rdoMega)
            Me.grpCond.Controls.Add(Me.rdoGiga)
            Me.grpCond.Controls.Add(Me.cmbTemplate)
            Me.grpCond.Controls.Add(Me.lblTemplate)
            Me.grpCond.Controls.Add(Me.cmbRecipient)
            Me.grpCond.Controls.Add(Me.lblRecipient)
            Me.grpCond.Location = New System.Drawing.Point(14, 60)
            Me.grpCond.Name = "grpCond"
            Me.grpCond.Size = New System.Drawing.Size(796, 112)
            Me.grpCond.TabIndex = 1
            Me.grpCond.TabStop = False
            Me.grpCond.Text = "1. 送信先・リンク種別・定型文設定"
            '
            'lblRecipient
            '
            Me.lblRecipient.Location = New System.Drawing.Point(12, 24)
            Me.lblRecipient.Name = "lblRecipient"
            Me.lblRecipient.Size = New System.Drawing.Size(72, 20)
            Me.lblRecipient.TabIndex = 0
            Me.lblRecipient.Text = "送信先:"
            '
            'cmbRecipient
            '
            Me.cmbRecipient.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbRecipient.Location = New System.Drawing.Point(86, 21)
            Me.cmbRecipient.Name = "cmbRecipient"
            Me.cmbRecipient.Size = New System.Drawing.Size(260, 23)
            Me.cmbRecipient.TabIndex = 1
            '
            'lblTemplate
            '
            Me.lblTemplate.Location = New System.Drawing.Point(362, 24)
            Me.lblTemplate.Name = "lblTemplate"
            Me.lblTemplate.Size = New System.Drawing.Size(64, 20)
            Me.lblTemplate.TabIndex = 2
            Me.lblTemplate.Text = "定型文:"
            '
            'cmbTemplate
            '
            Me.cmbTemplate.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbTemplate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbTemplate.Location = New System.Drawing.Point(430, 21)
            Me.cmbTemplate.Name = "cmbTemplate"
            Me.cmbTemplate.Size = New System.Drawing.Size(352, 23)
            Me.cmbTemplate.TabIndex = 3
            '
            'rdoGiga
            '
            Me.rdoGiga.AutoSize = True
            Me.rdoGiga.Checked = True
            Me.rdoGiga.Location = New System.Drawing.Point(14, 54)
            Me.rdoGiga.Name = "rdoGiga"
            Me.rdoGiga.Size = New System.Drawing.Size(118, 19)
            Me.rdoGiga.TabIndex = 4
            Me.rdoGiga.TabStop = True
            Me.rdoGiga.Text = "ギガファイル便"
            Me.rdoGiga.UseVisualStyleBackColor = True
            '
            'rdoMega
            '
            Me.rdoMega.AutoSize = True
            Me.rdoMega.Location = New System.Drawing.Point(140, 54)
            Me.rdoMega.Name = "rdoMega"
            Me.rdoMega.Size = New System.Drawing.Size(102, 19)
            Me.rdoMega.TabIndex = 5
            Me.rdoMega.Text = "MEGAリンク"
            Me.rdoMega.UseVisualStyleBackColor = True
            '
            'lblMegaComment
            '
            Me.lblMegaComment.Location = New System.Drawing.Point(260, 54)
            Me.lblMegaComment.Name = "lblMegaComment"
            Me.lblMegaComment.Size = New System.Drawing.Size(102, 20)
            Me.lblMegaComment.TabIndex = 6
            Me.lblMegaComment.Text = "MEGAコメント:"
            '
            'cmbMegaComment
            '
            Me.cmbMegaComment.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbMegaComment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbMegaComment.Location = New System.Drawing.Point(366, 51)
            Me.cmbMegaComment.Name = "cmbMegaComment"
            Me.cmbMegaComment.Size = New System.Drawing.Size(416, 23)
            Me.cmbMegaComment.TabIndex = 7
            '
            'lblDlPw
            '
            Me.lblDlPw.Location = New System.Drawing.Point(12, 83)
            Me.lblDlPw.Name = "lblDlPw"
            Me.lblDlPw.Size = New System.Drawing.Size(72, 20)
            Me.lblDlPw.TabIndex = 8
            Me.lblDlPw.Text = "DLパス:"
            '
            'txtDlPw
            '
            Me.txtDlPw.Location = New System.Drawing.Point(86, 80)
            Me.txtDlPw.Name = "txtDlPw"
            Me.txtDlPw.Size = New System.Drawing.Size(180, 23)
            Me.txtDlPw.TabIndex = 9
            '
            'lblExpiry
            '
            Me.lblExpiry.Location = New System.Drawing.Point(280, 83)
            Me.lblExpiry.Name = "lblExpiry"
            Me.lblExpiry.Size = New System.Drawing.Size(72, 20)
            Me.lblExpiry.TabIndex = 10
            Me.lblExpiry.Text = "保持期限:"
            '
            'txtExpiry
            '
            Me.txtExpiry.Location = New System.Drawing.Point(356, 80)
            Me.txtExpiry.Name = "txtExpiry"
            Me.txtExpiry.Size = New System.Drawing.Size(200, 23)
            Me.txtExpiry.TabIndex = 11
            '
            'grpFolders
            '
            Me.grpFolders.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpFolders.Controls.Add(Me.lvFolders)
            Me.grpFolders.Location = New System.Drawing.Point(14, 178)
            Me.grpFolders.Name = "grpFolders"
            Me.grpFolders.Size = New System.Drawing.Size(796, 142)
            Me.grpFolders.TabIndex = 2
            Me.grpFolders.TabStop = False
            Me.grpFolders.Text = "2. 対象フォルダ一覧（チェック項目をメッセージへ出力）"
            '
            'lvFolders
            '
            Me.lvFolders.CheckBoxes = True
            Me.lvFolders.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFolder, Me.colPersons, Me.colCostume, Me.colGiga, Me.colMega, Me.colSent})
            Me.lvFolders.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvFolders.FullRowSelect = True
            Me.lvFolders.GridLines = True
            Me.lvFolders.Location = New System.Drawing.Point(3, 19)
            Me.lvFolders.Name = "lvFolders"
            Me.lvFolders.Size = New System.Drawing.Size(790, 120)
            Me.lvFolders.TabIndex = 0
            Me.lvFolders.UseCompatibleStateImageBehavior = False
            Me.lvFolders.View = System.Windows.Forms.View.Details
            '
            'colFolder
            '
            Me.colFolder.Text = "フォルダ名"
            Me.colFolder.Width = 155
            '
            'colPersons
            '
            Me.colPersons.Text = "区分 / 人数"
            Me.colPersons.Width = 110
            '
            'colCostume
            '
            Me.colCostume.Text = "衣装・キャラ"
            Me.colCostume.Width = 155
            '
            'colGiga
            '
            Me.colGiga.Text = "ギガファイル便"
            Me.colGiga.Width = 110
            '
            'colMega
            '
            Me.colMega.Text = "MEGA"
            Me.colMega.Width = 110
            '
            'colSent
            '
            Me.colSent.Text = "送付状況"
            Me.colSent.Width = 95
            '
            'btnCreateMsg
            '
            Me.btnCreateMsg.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnCreateMsg.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCreateMsg.Font = New System.Drawing.Font("Yu Gothic UI", 10.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnCreateMsg.ForeColor = System.Drawing.Color.White
            Me.btnCreateMsg.Location = New System.Drawing.Point(14, 326)
            Me.btnCreateMsg.Name = "btnCreateMsg"
            Me.btnCreateMsg.Size = New System.Drawing.Size(210, 36)
            Me.btnCreateMsg.TabIndex = 3
            Me.btnCreateMsg.Text = "メッセージを作成"
            Me.btnCreateMsg.UseVisualStyleBackColor = False
            '
            'btnOpenSelectedMega
            '
            Me.btnOpenSelectedMega.BackColor = System.Drawing.Color.White
            Me.btnOpenSelectedMega.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenSelectedMega.Location = New System.Drawing.Point(232, 326)
            Me.btnOpenSelectedMega.Name = "btnOpenSelectedMega"
            Me.btnOpenSelectedMega.Size = New System.Drawing.Size(148, 36)
            Me.btnOpenSelectedMega.TabIndex = 4
            Me.btnOpenSelectedMega.Text = "MEGAリンクを開く"
            Me.btnOpenSelectedMega.UseVisualStyleBackColor = False
            '
            'lblStatusMsg
            '
            Me.lblStatusMsg.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatusMsg.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblStatusMsg.Location = New System.Drawing.Point(390, 334)
            Me.lblStatusMsg.Name = "lblStatusMsg"
            Me.lblStatusMsg.Size = New System.Drawing.Size(420, 22)
            Me.lblStatusMsg.TabIndex = 5
            Me.lblStatusMsg.Text = "条件を確認し、「メッセージを作成」ボタンを押してください。"
            '
            'grpBody
            '
            Me.grpBody.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpBody.Controls.Add(Me.txtMessage)
            Me.grpBody.Location = New System.Drawing.Point(14, 368)
            Me.grpBody.Name = "grpBody"
            Me.grpBody.Size = New System.Drawing.Size(796, 232)
            Me.grpBody.TabIndex = 6
            Me.grpBody.TabStop = False
            Me.grpBody.Text = "3. 作成メッセージ（コピー前に直接編集することも可能です）"
            '
            'txtMessage
            '
            Me.txtMessage.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtMessage.Location = New System.Drawing.Point(3, 19)
            Me.txtMessage.Multiline = True
            Me.txtMessage.Name = "txtMessage"
            Me.txtMessage.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtMessage.Size = New System.Drawing.Size(790, 210)
            Me.txtMessage.TabIndex = 0
            '
            'chkMarkSent
            '
            Me.chkMarkSent.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.chkMarkSent.AutoSize = True
            Me.chkMarkSent.Checked = True
            Me.chkMarkSent.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkMarkSent.Location = New System.Drawing.Point(14, 615)
            Me.chkMarkSent.Name = "chkMarkSent"
            Me.chkMarkSent.Size = New System.Drawing.Size(348, 19)
            Me.chkMarkSent.TabIndex = 7
            Me.chkMarkSent.Text = "コピー時に対象フォルダの送付状況を「送付済み」に自動更新する"
            Me.chkMarkSent.UseVisualStyleBackColor = True
            '
            'btnCopyMessage
            '
            Me.btnCopyMessage.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCopyMessage.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnCopyMessage.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCopyMessage.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnCopyMessage.ForeColor = System.Drawing.Color.White
            Me.btnCopyMessage.Location = New System.Drawing.Point(508, 608)
            Me.btnCopyMessage.Name = "btnCopyMessage"
            Me.btnCopyMessage.Size = New System.Drawing.Size(202, 34)
            Me.btnCopyMessage.TabIndex = 8
            Me.btnCopyMessage.Text = "メッセージをコピー"
            Me.btnCopyMessage.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(718, 608)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(92, 34)
            Me.btnClose.TabIndex = 9
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'MessageComposerForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(824, 654)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnCopyMessage)
            Me.Controls.Add(Me.chkMarkSent)
            Me.Controls.Add(Me.grpBody)
            Me.Controls.Add(Me.lblStatusMsg)
            Me.Controls.Add(Me.btnOpenSelectedMega)
            Me.Controls.Add(Me.btnCreateMsg)
            Me.Controls.Add(Me.grpFolders)
            Me.Controls.Add(Me.grpCond)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(760, 600)
            Me.Name = "MessageComposerForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "送付メッセージ作成"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpCond.ResumeLayout(False)
            Me.grpCond.PerformLayout()
            Me.grpFolders.ResumeLayout(False)
            Me.grpBody.ResumeLayout(False)
            Me.grpBody.PerformLayout()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents btnOpenTplSettings As System.Windows.Forms.Button
        Friend WithEvents grpCond As System.Windows.Forms.GroupBox
        Friend WithEvents lblRecipient As System.Windows.Forms.Label
        Friend WithEvents cmbRecipient As System.Windows.Forms.ComboBox
        Friend WithEvents lblTemplate As System.Windows.Forms.Label
        Friend WithEvents cmbTemplate As System.Windows.Forms.ComboBox
        Friend WithEvents rdoGiga As System.Windows.Forms.RadioButton
        Friend WithEvents rdoMega As System.Windows.Forms.RadioButton
        Friend WithEvents lblMegaComment As System.Windows.Forms.Label
        Friend WithEvents cmbMegaComment As System.Windows.Forms.ComboBox
        Friend WithEvents lblDlPw As System.Windows.Forms.Label
        Friend WithEvents txtDlPw As System.Windows.Forms.TextBox
        Friend WithEvents lblExpiry As System.Windows.Forms.Label
        Friend WithEvents txtExpiry As System.Windows.Forms.TextBox
        Friend WithEvents grpFolders As System.Windows.Forms.GroupBox
        Friend WithEvents lvFolders As System.Windows.Forms.ListView
        Friend WithEvents colFolder As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPersons As System.Windows.Forms.ColumnHeader
        Friend WithEvents colCostume As System.Windows.Forms.ColumnHeader
        Friend WithEvents colGiga As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMega As System.Windows.Forms.ColumnHeader
        Friend WithEvents colSent As System.Windows.Forms.ColumnHeader
        Friend WithEvents btnCreateMsg As System.Windows.Forms.Button
        Friend WithEvents btnOpenSelectedMega As System.Windows.Forms.Button
        Friend WithEvents lblStatusMsg As System.Windows.Forms.Label
        Friend WithEvents grpBody As System.Windows.Forms.GroupBox
        Friend WithEvents txtMessage As System.Windows.Forms.TextBox
        Friend WithEvents chkMarkSent As System.Windows.Forms.CheckBox
        Friend WithEvents btnCopyMessage As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
