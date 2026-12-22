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
            Me.grpMembers = New System.Windows.Forms.GroupBox()
            Me.txtMemberSearch = New System.Windows.Forms.TextBox()
            Me.lvMembers = New System.Windows.Forms.ListView()
            Me.colMemberName = New System.Windows.Forms.ColumnHeader()
            Me.colMemberChar = New System.Windows.Forms.ColumnHeader()
            Me.colMemberCount = New System.Windows.Forms.ColumnHeader()
            Me.colMemberSent = New System.Windows.Forms.ColumnHeader()
            Me.btnLoadSameDay = New System.Windows.Forms.Button()
            Me.grpCond = New System.Windows.Forms.GroupBox()
            Me.lblRecipient = New System.Windows.Forms.Label()
            Me.cmbRecipient = New System.Windows.Forms.ComboBox()
            Me.lblTemplate = New System.Windows.Forms.Label()
            Me.cmbTemplate = New System.Windows.Forms.ComboBox()
            Me.lblMegaAlways = New System.Windows.Forms.Label()
            Me.chkIncludeGigaFile = New System.Windows.Forms.CheckBox()
            Me.chkIncludePicolin = New System.Windows.Forms.CheckBox()
            Me.lblMegaComment = New System.Windows.Forms.Label()
            Me.cmbMegaComment = New System.Windows.Forms.ComboBox()
            Me.lblDlPw = New System.Windows.Forms.Label()
            Me.txtDlPw = New System.Windows.Forms.TextBox()
            Me.lblExpiry = New System.Windows.Forms.Label()
            Me.txtExpiry = New System.Windows.Forms.TextBox()
            Me.btnOpenPicolinAssist = New System.Windows.Forms.Button()
            Me.grpFolders = New System.Windows.Forms.GroupBox()
            Me.lvFolders = New System.Windows.Forms.ListView()
            Me.colFolder = New System.Windows.Forms.ColumnHeader()
            Me.colPersons = New System.Windows.Forms.ColumnHeader()
            Me.colCostume = New System.Windows.Forms.ColumnHeader()
            Me.colMega = New System.Windows.Forms.ColumnHeader()
            Me.colGiga = New System.Windows.Forms.ColumnHeader()
            Me.colPicolin = New System.Windows.Forms.ColumnHeader()
            Me.colSent = New System.Windows.Forms.ColumnHeader()
            Me.btnCreateMsg = New System.Windows.Forms.Button()
            Me.btnPreviewPhotos = New System.Windows.Forms.Button()
            Me.btnCopyImportMega = New System.Windows.Forms.Button()
            Me.btnOpenSelectedMega = New System.Windows.Forms.Button()
            Me.lblStatusMsg = New System.Windows.Forms.Label()
            Me.grpBody = New System.Windows.Forms.GroupBox()
            Me.txtMessage = New System.Windows.Forms.TextBox()
            Me.chkMarkSent = New System.Windows.Forms.CheckBox()
            Me.btnOpenXDmAndPaste = New System.Windows.Forms.Button()
            Me.btnCopyMessage = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlMegaBgBar = New System.Windows.Forms.Panel()
            Me.lblMegaBgStatus = New System.Windows.Forms.Label()
            Me.pnlHeader.SuspendLayout()
            Me.grpMembers.SuspendLayout()
            Me.grpCond.SuspendLayout()
            Me.grpFolders.SuspendLayout()
            Me.grpBody.SuspendLayout()
            Me.pnlMegaBgBar.SuspendLayout()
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
            Me.pnlHeader.Size = New System.Drawing.Size(1124, 52)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 15)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(340, 20)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "送付メッセージ作成（同日まとめ送付対応）"
            '
            'btnOpenTplSettings
            '
            Me.btnOpenTplSettings.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenTplSettings.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.btnOpenTplSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenTplSettings.Location = New System.Drawing.Point(926, 11)
            Me.btnOpenTplSettings.Name = "btnOpenTplSettings"
            Me.btnOpenTplSettings.Size = New System.Drawing.Size(185, 30)
            Me.btnOpenTplSettings.TabIndex = 1
            Me.btnOpenTplSettings.Text = "定型文・MEGAコメント設定"
            Me.btnOpenTplSettings.UseVisualStyleBackColor = False
            '
            'grpMembers
            '
            Me.grpMembers.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.grpMembers.Controls.Add(Me.btnLoadSameDay)
            Me.grpMembers.Controls.Add(Me.lvMembers)
            Me.grpMembers.Controls.Add(Me.txtMemberSearch)
            Me.grpMembers.Location = New System.Drawing.Point(12, 60)
            Me.grpMembers.Name = "grpMembers"
            Me.grpMembers.Size = New System.Drawing.Size(316, 604)
            Me.grpMembers.TabIndex = 1
            Me.grpMembers.TabStop = False
            Me.grpMembers.Text = "この日のメンバー一覧（クリックで一括選択）"
            '
            'txtMemberSearch
            '
            Me.txtMemberSearch.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtMemberSearch.Location = New System.Drawing.Point(8, 22)
            Me.txtMemberSearch.Name = "txtMemberSearch"
            Me.txtMemberSearch.PlaceholderText = "キャラ名・アカウント名・名前で絞り込み..."
            Me.txtMemberSearch.Size = New System.Drawing.Size(300, 23)
            Me.txtMemberSearch.TabIndex = 0
            '
            'lvMembers
            '
            Me.lvMembers.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lvMembers.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colMemberName, Me.colMemberChar, Me.colMemberCount, Me.colMemberSent})
            Me.lvMembers.FullRowSelect = True
            Me.lvMembers.GridLines = True
            Me.lvMembers.HideSelection = False
            Me.lvMembers.Location = New System.Drawing.Point(8, 52)
            Me.lvMembers.MultiSelect = False
            Me.lvMembers.Name = "lvMembers"
            Me.lvMembers.Size = New System.Drawing.Size(300, 512)
            Me.lvMembers.TabIndex = 1
            Me.lvMembers.UseCompatibleStateImageBehavior = False
            Me.lvMembers.View = System.Windows.Forms.View.Details
            '
            'colMemberName
            '
            Me.colMemberName.Text = "メンバー"
            Me.colMemberName.Width = 108
            '
            'colMemberChar
            '
            Me.colMemberChar.Text = "キャラ名"
            Me.colMemberChar.Width = 96
            '
            'colMemberCount
            '
            Me.colMemberCount.Text = "件数"
            Me.colMemberCount.Width = 40
            '
            'colMemberSent
            '
            Me.colMemberSent.Text = "状況"
            Me.colMemberSent.Width = 52
            '
            'btnLoadSameDay
            '
            Me.btnLoadSameDay.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnLoadSameDay.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.btnLoadSameDay.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLoadSameDay.Location = New System.Drawing.Point(8, 570)
            Me.btnLoadSameDay.Name = "btnLoadSameDay"
            Me.btnLoadSameDay.Size = New System.Drawing.Size(300, 26)
            Me.btnLoadSameDay.TabIndex = 2
            Me.btnLoadSameDay.Text = "同日の他フォルダも読み込む"
            Me.btnLoadSameDay.UseVisualStyleBackColor = False
            Me.btnLoadSameDay.Visible = False
            '
            'grpCond
            '
            Me.grpCond.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpCond.Controls.Add(Me.btnOpenPicolinAssist)
            Me.grpCond.Controls.Add(Me.txtExpiry)
            Me.grpCond.Controls.Add(Me.lblExpiry)
            Me.grpCond.Controls.Add(Me.txtDlPw)
            Me.grpCond.Controls.Add(Me.lblDlPw)
            Me.grpCond.Controls.Add(Me.cmbMegaComment)
            Me.grpCond.Controls.Add(Me.lblMegaComment)
            Me.grpCond.Controls.Add(Me.chkIncludePicolin)
            Me.grpCond.Controls.Add(Me.chkIncludeGigaFile)
            Me.grpCond.Controls.Add(Me.lblMegaAlways)
            Me.grpCond.Controls.Add(Me.cmbTemplate)
            Me.grpCond.Controls.Add(Me.lblTemplate)
            Me.grpCond.Controls.Add(Me.cmbRecipient)
            Me.grpCond.Controls.Add(Me.lblRecipient)
            Me.grpCond.Location = New System.Drawing.Point(336, 60)
            Me.grpCond.Name = "grpCond"
            Me.grpCond.Size = New System.Drawing.Size(776, 114)
            Me.grpCond.TabIndex = 2
            Me.grpCond.TabStop = False
            Me.grpCond.Text = "1. 送信先・データリンク構成（{データリンク}統一・テンプレート無変更）"
            '
            'lblRecipient
            '
            Me.lblRecipient.Location = New System.Drawing.Point(12, 24)
            Me.lblRecipient.Name = "lblRecipient"
            Me.lblRecipient.Size = New System.Drawing.Size(60, 20)
            Me.lblRecipient.TabIndex = 0
            Me.lblRecipient.Text = "送信先:"
            '
            'cmbRecipient
            '
            Me.cmbRecipient.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbRecipient.Location = New System.Drawing.Point(74, 21)
            Me.cmbRecipient.Name = "cmbRecipient"
            Me.cmbRecipient.Size = New System.Drawing.Size(276, 23)
            Me.cmbRecipient.TabIndex = 1
            '
            'lblTemplate
            '
            Me.lblTemplate.Location = New System.Drawing.Point(364, 24)
            Me.lblTemplate.Name = "lblTemplate"
            Me.lblTemplate.Size = New System.Drawing.Size(58, 20)
            Me.lblTemplate.TabIndex = 2
            Me.lblTemplate.Text = "定型文:"
            '
            'cmbTemplate
            '
            Me.cmbTemplate.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbTemplate.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbTemplate.Location = New System.Drawing.Point(426, 21)
            Me.cmbTemplate.Name = "cmbTemplate"
            Me.cmbTemplate.Size = New System.Drawing.Size(338, 23)
            Me.cmbTemplate.TabIndex = 3
            '
            'lblMegaAlways
            '
            Me.lblMegaAlways.AutoSize = True
            Me.lblMegaAlways.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblMegaAlways.ForeColor = System.Drawing.Color.FromArgb(CType(CType(4, Byte), Integer), CType(CType(120, Byte), Integer), CType(CType(87, Byte), Integer))
            Me.lblMegaAlways.Location = New System.Drawing.Point(12, 54)
            Me.lblMegaAlways.Name = "lblMegaAlways"
            Me.lblMegaAlways.Size = New System.Drawing.Size(96, 15)
            Me.lblMegaAlways.TabIndex = 4
            Me.lblMegaAlways.Text = "■ MEGA: 常時"
            '
            'chkIncludeGigaFile
            '
            Me.chkIncludeGigaFile.AutoSize = True
            Me.chkIncludeGigaFile.Location = New System.Drawing.Point(114, 53)
            Me.chkIncludeGigaFile.Name = "chkIncludeGigaFile"
            Me.chkIncludeGigaFile.Size = New System.Drawing.Size(134, 19)
            Me.chkIncludeGigaFile.TabIndex = 5
            Me.chkIncludeGigaFile.Text = "ギガファイル便追加"
            Me.chkIncludeGigaFile.UseVisualStyleBackColor = True
            '
            'chkIncludePicolin
            '
            Me.chkIncludePicolin.AutoSize = True
            Me.chkIncludePicolin.Location = New System.Drawing.Point(258, 53)
            Me.chkIncludePicolin.Name = "chkIncludePicolin"
            Me.chkIncludePicolin.Size = New System.Drawing.Size(94, 19)
            Me.chkIncludePicolin.TabIndex = 6
            Me.chkIncludePicolin.Text = "Picolin追加"
            Me.chkIncludePicolin.UseVisualStyleBackColor = True
            '
            'lblMegaComment
            '
            Me.lblMegaComment.Location = New System.Drawing.Point(364, 54)
            Me.lblMegaComment.Name = "lblMegaComment"
            Me.lblMegaComment.Size = New System.Drawing.Size(96, 20)
            Me.lblMegaComment.TabIndex = 7
            Me.lblMegaComment.Text = "MEGAコメント:"
            '
            'cmbMegaComment
            '
            Me.cmbMegaComment.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbMegaComment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbMegaComment.Location = New System.Drawing.Point(462, 51)
            Me.cmbMegaComment.Name = "cmbMegaComment"
            Me.cmbMegaComment.Size = New System.Drawing.Size(302, 23)
            Me.cmbMegaComment.TabIndex = 8
            '
            'lblDlPw
            '
            Me.lblDlPw.Location = New System.Drawing.Point(12, 85)
            Me.lblDlPw.Name = "lblDlPw"
            Me.lblDlPw.Size = New System.Drawing.Size(112, 20)
            Me.lblDlPw.TabIndex = 9
            Me.lblDlPw.Text = "DLパス(一括上書き):"
            '
            'txtDlPw
            '
            Me.txtDlPw.Location = New System.Drawing.Point(128, 82)
            Me.txtDlPw.Name = "txtDlPw"
            Me.txtDlPw.PlaceholderText = "空欄時は個別値"
            Me.txtDlPw.Size = New System.Drawing.Size(140, 23)
            Me.txtDlPw.TabIndex = 10
            '
            'lblExpiry
            '
            Me.lblExpiry.Location = New System.Drawing.Point(280, 85)
            Me.lblExpiry.Name = "lblExpiry"
            Me.lblExpiry.Size = New System.Drawing.Size(124, 20)
            Me.lblExpiry.TabIndex = 11
            Me.lblExpiry.Text = "保持期限(一括上書き):"
            '
            'txtExpiry
            '
            Me.txtExpiry.Location = New System.Drawing.Point(408, 82)
            Me.txtExpiry.Name = "txtExpiry"
            Me.txtExpiry.PlaceholderText = "空欄時は個別値"
            Me.txtExpiry.Size = New System.Drawing.Size(154, 23)
            Me.txtExpiry.TabIndex = 12
            '
            'btnOpenPicolinAssist
            '
            Me.btnOpenPicolinAssist.BackColor = System.Drawing.Color.FromArgb(CType(CType(204, Byte), Integer), CType(CType(251, Byte), Integer), CType(CType(241, Byte), Integer))
            Me.btnOpenPicolinAssist.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenPicolinAssist.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenPicolinAssist.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnOpenPicolinAssist.Location = New System.Drawing.Point(574, 80)
            Me.btnOpenPicolinAssist.Name = "btnOpenPicolinAssist"
            Me.btnOpenPicolinAssist.Size = New System.Drawing.Size(130, 27)
            Me.btnOpenPicolinAssist.TabIndex = 13
            Me.btnOpenPicolinAssist.Text = "Picolin連携・取込"
            Me.btnOpenPicolinAssist.UseVisualStyleBackColor = False
            '
            'grpFolders
            '
            Me.grpFolders.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpFolders.Controls.Add(Me.lvFolders)
            Me.grpFolders.Location = New System.Drawing.Point(336, 180)
            Me.grpFolders.Name = "grpFolders"
            Me.grpFolders.Size = New System.Drawing.Size(776, 152)
            Me.grpFolders.TabIndex = 3
            Me.grpFolders.TabStop = False
            Me.grpFolders.Text = "2. 対象フォルダ一覧（チェック項目を出力／ダブルクリックで写真タイル確認）"
            '
            'lvFolders
            '
            Me.lvFolders.CheckBoxes = True
            Me.lvFolders.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colFolder, Me.colPersons, Me.colCostume, Me.colMega, Me.colGiga, Me.colPicolin, Me.colSent})
            Me.lvFolders.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvFolders.FullRowSelect = True
            Me.lvFolders.GridLines = True
            Me.lvFolders.Location = New System.Drawing.Point(3, 19)
            Me.lvFolders.Name = "lvFolders"
            Me.lvFolders.Size = New System.Drawing.Size(770, 130)
            Me.lvFolders.TabIndex = 0
            Me.lvFolders.UseCompatibleStateImageBehavior = False
            Me.lvFolders.View = System.Windows.Forms.View.Details
            '
            'colFolder
            '
            Me.colFolder.Text = "フォルダ名"
            Me.colFolder.Width = 144
            '
            'colPersons
            '
            Me.colPersons.Text = "区分 / 人数"
            Me.colPersons.Width = 94
            '
            'colCostume
            '
            Me.colCostume.Text = "衣装・キャラ"
            Me.colCostume.Width = 130
            '
            'colMega
            '
            Me.colMega.Text = "MEGA"
            Me.colMega.Width = 74
            '
            'colGiga
            '
            Me.colGiga.Text = "ギガファイル便"
            Me.colGiga.Width = 112
            '
            'colPicolin
            '
            Me.colPicolin.Text = "Picolin"
            Me.colPicolin.Width = 112
            '
            'colSent
            '
            Me.colSent.Text = "送付状況"
            Me.colSent.Width = 76
            '
            'btnCreateMsg
            '
            Me.btnCreateMsg.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnCreateMsg.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCreateMsg.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnCreateMsg.ForeColor = System.Drawing.Color.White
            Me.btnCreateMsg.Location = New System.Drawing.Point(336, 338)
            Me.btnCreateMsg.Name = "btnCreateMsg"
            Me.btnCreateMsg.Size = New System.Drawing.Size(172, 34)
            Me.btnCreateMsg.TabIndex = 4
            Me.btnCreateMsg.Text = "メッセージを作成"
            Me.btnCreateMsg.UseVisualStyleBackColor = False
            '
            'btnPreviewPhotos
            '
            Me.btnPreviewPhotos.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnPreviewPhotos.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnPreviewPhotos.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnPreviewPhotos.ForeColor = System.Drawing.Color.White
            Me.btnPreviewPhotos.Location = New System.Drawing.Point(516, 338)
            Me.btnPreviewPhotos.Name = "btnPreviewPhotos"
            Me.btnPreviewPhotos.Size = New System.Drawing.Size(186, 34)
            Me.btnPreviewPhotos.TabIndex = 5
            Me.btnPreviewPhotos.Text = "フォルダ写真確認（タイル）"
            Me.btnPreviewPhotos.UseVisualStyleBackColor = False
            '
            'btnCopyImportMega
            '
            Me.btnCopyImportMega.BackColor = System.Drawing.Color.FromArgb(CType(CType(254, Byte), Integer), CType(CType(243, Byte), Integer), CType(CType(199, Byte), Integer))
            Me.btnCopyImportMega.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCopyImportMega.ForeColor = System.Drawing.Color.FromArgb(CType(CType(146, Byte), Integer), CType(CType(64, Byte), Integer), CType(CType(14, Byte), Integer))
            Me.btnCopyImportMega.Location = New System.Drawing.Point(710, 338)
            Me.btnCopyImportMega.Name = "btnCopyImportMega"
            Me.btnCopyImportMega.Size = New System.Drawing.Size(210, 34)
            Me.btnCopyImportMega.TabIndex = 6
            Me.btnCopyImportMega.Text = "取込後MEGA取得(コピーのみ)"
            Me.btnCopyImportMega.UseVisualStyleBackColor = False
            '
            'btnOpenSelectedMega
            '
            Me.btnOpenSelectedMega.BackColor = System.Drawing.Color.White
            Me.btnOpenSelectedMega.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenSelectedMega.Location = New System.Drawing.Point(928, 338)
            Me.btnOpenSelectedMega.Name = "btnOpenSelectedMega"
            Me.btnOpenSelectedMega.Size = New System.Drawing.Size(142, 34)
            Me.btnOpenSelectedMega.TabIndex = 7
            Me.btnOpenSelectedMega.Text = "MEGAリンクを開く"
            Me.btnOpenSelectedMega.UseVisualStyleBackColor = False
            '
            'lblStatusMsg
            '
            Me.lblStatusMsg.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblStatusMsg.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblStatusMsg.Location = New System.Drawing.Point(338, 376)
            Me.lblStatusMsg.Name = "lblStatusMsg"
            Me.lblStatusMsg.Size = New System.Drawing.Size(774, 20)
            Me.lblStatusMsg.TabIndex = 8
            Me.lblStatusMsg.Text = "左のメンバー一覧から送信先を選択し、「メッセージを作成」を押してください。"
            '
            'grpBody
            '
            Me.grpBody.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpBody.Controls.Add(Me.txtMessage)
            Me.grpBody.Location = New System.Drawing.Point(336, 400)
            Me.grpBody.Name = "grpBody"
            Me.grpBody.Size = New System.Drawing.Size(776, 218)
            Me.grpBody.TabIndex = 9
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
            Me.txtMessage.Size = New System.Drawing.Size(770, 196)
            Me.txtMessage.TabIndex = 0
            '
            'chkMarkSent
            '
            Me.chkMarkSent.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.chkMarkSent.AutoSize = True
            Me.chkMarkSent.Checked = True
            Me.chkMarkSent.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkMarkSent.Location = New System.Drawing.Point(336, 632)
            Me.chkMarkSent.Name = "chkMarkSent"
            Me.chkMarkSent.Size = New System.Drawing.Size(214, 19)
            Me.chkMarkSent.TabIndex = 10
            Me.chkMarkSent.Text = "実行時に「送付済み」へ自動更新"
            Me.chkMarkSent.UseVisualStyleBackColor = True
            '
            'btnOpenXDmAndPaste
            '
            Me.btnOpenXDmAndPaste.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenXDmAndPaste.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.btnOpenXDmAndPaste.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenXDmAndPaste.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenXDmAndPaste.ForeColor = System.Drawing.Color.White
            Me.btnOpenXDmAndPaste.Location = New System.Drawing.Point(656, 624)
            Me.btnOpenXDmAndPaste.Name = "btnOpenXDmAndPaste"
            Me.btnOpenXDmAndPaste.Size = New System.Drawing.Size(160, 34)
            Me.btnOpenXDmAndPaste.TabIndex = 11
            Me.btnOpenXDmAndPaste.Text = "X DMに貼り付け"
            Me.btnOpenXDmAndPaste.UseVisualStyleBackColor = False
            '
            'btnCopyMessage
            '
            Me.btnCopyMessage.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCopyMessage.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnCopyMessage.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnCopyMessage.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnCopyMessage.ForeColor = System.Drawing.Color.White
            Me.btnCopyMessage.Location = New System.Drawing.Point(824, 624)
            Me.btnCopyMessage.Name = "btnCopyMessage"
            Me.btnCopyMessage.Size = New System.Drawing.Size(184, 34)
            Me.btnCopyMessage.TabIndex = 12
            Me.btnCopyMessage.Text = "メッセージをコピー"
            Me.btnCopyMessage.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(1016, 624)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(92, 34)
            Me.btnClose.TabIndex = 13
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'pnlMegaBgBar
            '
            Me.pnlMegaBgBar.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.pnlMegaBgBar.Controls.Add(Me.lblMegaBgStatus)
            Me.pnlMegaBgBar.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlMegaBgBar.Location = New System.Drawing.Point(0, 672)
            Me.pnlMegaBgBar.Name = "pnlMegaBgBar"
            Me.pnlMegaBgBar.Size = New System.Drawing.Size(1124, 24)
            Me.pnlMegaBgBar.TabIndex = 13
            '
            'lblMegaBgStatus
            '
            Me.lblMegaBgStatus.AutoSize = True
            Me.lblMegaBgStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblMegaBgStatus.Location = New System.Drawing.Point(12, 4)
            Me.lblMegaBgStatus.Name = "lblMegaBgStatus"
            Me.lblMegaBgStatus.Size = New System.Drawing.Size(150, 15)
            Me.lblMegaBgStatus.TabIndex = 0
            Me.lblMegaBgStatus.Text = "MEGA自動取得: 待機中"
            '
            'MessageComposerForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1124, 696)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnCopyMessage)
            Me.Controls.Add(Me.btnOpenXDmAndPaste)
            Me.Controls.Add(Me.chkMarkSent)
            Me.Controls.Add(Me.grpBody)
            Me.Controls.Add(Me.lblStatusMsg)
            Me.Controls.Add(Me.btnOpenSelectedMega)
            Me.Controls.Add(Me.btnCopyImportMega)
            Me.Controls.Add(Me.btnPreviewPhotos)
            Me.Controls.Add(Me.btnCreateMsg)
            Me.Controls.Add(Me.grpFolders)
            Me.Controls.Add(Me.grpCond)
            Me.Controls.Add(Me.grpMembers)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlMegaBgBar)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(1060, 620)
            Me.Name = "MessageComposerForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "送付メッセージ作成"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpMembers.ResumeLayout(False)
            Me.grpMembers.PerformLayout()
            Me.grpCond.ResumeLayout(False)
            Me.grpCond.PerformLayout()
            Me.grpFolders.ResumeLayout(False)
            Me.grpBody.ResumeLayout(False)
            Me.grpBody.PerformLayout()
            Me.pnlMegaBgBar.ResumeLayout(False)
            Me.pnlMegaBgBar.PerformLayout()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents btnOpenTplSettings As System.Windows.Forms.Button
        Friend WithEvents grpMembers As System.Windows.Forms.GroupBox
        Friend WithEvents txtMemberSearch As System.Windows.Forms.TextBox
        Friend WithEvents lvMembers As System.Windows.Forms.ListView
        Friend WithEvents colMemberName As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMemberChar As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMemberCount As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMemberSent As System.Windows.Forms.ColumnHeader
        Friend WithEvents btnLoadSameDay As System.Windows.Forms.Button
        Friend WithEvents grpCond As System.Windows.Forms.GroupBox
        Friend WithEvents lblRecipient As System.Windows.Forms.Label
        Friend WithEvents cmbRecipient As System.Windows.Forms.ComboBox
        Friend WithEvents lblTemplate As System.Windows.Forms.Label
        Friend WithEvents cmbTemplate As System.Windows.Forms.ComboBox
        Friend WithEvents lblMegaAlways As System.Windows.Forms.Label
        Friend WithEvents chkIncludeGigaFile As System.Windows.Forms.CheckBox
        Friend WithEvents chkIncludePicolin As System.Windows.Forms.CheckBox
        Friend WithEvents lblMegaComment As System.Windows.Forms.Label
        Friend WithEvents cmbMegaComment As System.Windows.Forms.ComboBox
        Friend WithEvents lblDlPw As System.Windows.Forms.Label
        Friend WithEvents txtDlPw As System.Windows.Forms.TextBox
        Friend WithEvents lblExpiry As System.Windows.Forms.Label
        Friend WithEvents txtExpiry As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenPicolinAssist As System.Windows.Forms.Button
        Friend WithEvents grpFolders As System.Windows.Forms.GroupBox
        Friend WithEvents lvFolders As System.Windows.Forms.ListView
        Friend WithEvents colFolder As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPersons As System.Windows.Forms.ColumnHeader
        Friend WithEvents colCostume As System.Windows.Forms.ColumnHeader
        Friend WithEvents colMega As System.Windows.Forms.ColumnHeader
        Friend WithEvents colGiga As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPicolin As System.Windows.Forms.ColumnHeader
        Friend WithEvents colSent As System.Windows.Forms.ColumnHeader
        Friend WithEvents btnCreateMsg As System.Windows.Forms.Button
        Friend WithEvents btnPreviewPhotos As System.Windows.Forms.Button
        Friend WithEvents btnCopyImportMega As System.Windows.Forms.Button
        Friend WithEvents btnOpenSelectedMega As System.Windows.Forms.Button
        Friend WithEvents lblStatusMsg As System.Windows.Forms.Label
        Friend WithEvents grpBody As System.Windows.Forms.GroupBox
        Friend WithEvents txtMessage As System.Windows.Forms.TextBox
        Friend WithEvents chkMarkSent As System.Windows.Forms.CheckBox
        Friend WithEvents btnOpenXDmAndPaste As System.Windows.Forms.Button
        Friend WithEvents btnCopyMessage As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents pnlMegaBgBar As System.Windows.Forms.Panel
        Friend WithEvents lblMegaBgStatus As System.Windows.Forms.Label

    End Class

End Namespace
