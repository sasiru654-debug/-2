Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class PhotoInfoEditorForm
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
            Me.toolTip1 = New System.Windows.Forms.ToolTip(Me.components)
            Me.btnPrevFolder = New System.Windows.Forms.Button()
            Me.cmbFolderNav = New System.Windows.Forms.ComboBox()
            Me.btnNextFolder = New System.Windows.Forms.Button()
            Me.lblPath = New System.Windows.Forms.Label()
            Me.btnOpenWorkflow = New System.Windows.Forms.Button()
            Me.lblCategory = New System.Windows.Forms.Label()
            Me.cmbCategory = New System.Windows.Forms.ComboBox()
            Me.lblDate = New System.Windows.Forms.Label()
            Me.txtDate = New System.Windows.Forms.TextBox()
            Me.btnMultiFolder = New System.Windows.Forms.Button()
            Me.lblEvent = New System.Windows.Forms.Label()
            Me.txtEvent = New System.Windows.Forms.TextBox()
            Me.btnOpenDailyScene = New System.Windows.Forms.Button()
            Me.lblMega = New System.Windows.Forms.Label()
            Me.txtMega = New System.Windows.Forms.TextBox()
            Me.btnGetMega = New System.Windows.Forms.Button()
            Me.btnCopyMega = New System.Windows.Forms.Button()
            Me.btnOpenMega = New System.Windows.Forms.Button()
            Me.lblGiga = New System.Windows.Forms.Label()
            Me.txtGiga = New System.Windows.Forms.TextBox()
            Me.btnSendGiga = New System.Windows.Forms.Button()
            Me.btnCopyGiga = New System.Windows.Forms.Button()
            Me.lblPicolin = New System.Windows.Forms.Label()
            Me.txtPicolin = New System.Windows.Forms.TextBox()
            Me.btnSendPicolin = New System.Windows.Forms.Button()
            Me.btnCopyPicolin = New System.Windows.Forms.Button()
            Me.btnOpenPicolin = New System.Windows.Forms.Button()
            Me.lblMemo = New System.Windows.Forms.Label()
            Me.txtMemo = New System.Windows.Forms.TextBox()
            Me.grpPerson = New System.Windows.Forms.GroupBox()
            Me.lblPersonCount = New System.Windows.Forms.Label()
            Me.cmbPersonSelect = New System.Windows.Forms.ComboBox()
            Me.btnAddPerson = New System.Windows.Forms.Button()
            Me.btnDelPerson = New System.Windows.Forms.Button()
            Me.lblName = New System.Windows.Forms.Label()
            Me.cmbName = New System.Windows.Forms.ComboBox()
            Me.lblCostume = New System.Windows.Forms.Label()
            Me.cmbCostume = New System.Windows.Forms.ComboBox()
            Me.btnLookupChar = New System.Windows.Forms.Button()
            Me.lblX = New System.Windows.Forms.Label()
            Me.txtX = New System.Windows.Forms.TextBox()
            Me.btnFetchX = New System.Windows.Forms.Button()
            Me.btnHistoryX = New System.Windows.Forms.Button()
            Me.btnOpenX = New System.Windows.Forms.Button()
            Me.lblComment = New System.Windows.Forms.Label()
            Me.txtComment = New System.Windows.Forms.TextBox()
            Me.btnRenameFolderByPerson = New System.Windows.Forms.Button()
            Me.chkAutoRenameOnSave = New System.Windows.Forms.CheckBox()
            Me.lblRenameScopeHint = New System.Windows.Forms.Label()
            Me.btnOpenDevFolder = New System.Windows.Forms.Button()
            Me.btnCreateMessage = New System.Windows.Forms.Button()
            Me.chkSent = New System.Windows.Forms.CheckBox()
            Me.btnSave = New System.Windows.Forms.Button()
            Me.btnSaveAndClose = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlSamplePreview = New System.Windows.Forms.Panel()
            Me.lblSampleHeader = New System.Windows.Forms.Label()
            Me.btnSampleSourceSwitch = New System.Windows.Forms.Button()
            Me.btnSampleGallery = New System.Windows.Forms.Button()
            Me.btnSampleRefresh = New System.Windows.Forms.Button()
            Me.pnlSampleCanvas = New System.Windows.Forms.Panel()
            Me.lblSampleEmpty = New System.Windows.Forms.Label()
            Me.picSample = New System.Windows.Forms.PictureBox()
            Me.lblSampleFileName = New System.Windows.Forms.Label()
            Me.lblSampleMeta = New System.Windows.Forms.Label()
            Me.btnSamplePrev = New System.Windows.Forms.Button()
            Me.btnSampleZoom = New System.Windows.Forms.Button()
            Me.btnSampleNext = New System.Windows.Forms.Button()
            Me.grpPerson.SuspendLayout()
            Me.pnlSamplePreview.SuspendLayout()
            Me.pnlSampleCanvas.SuspendLayout()
            CType(Me.picSample, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.SuspendLayout()
            '
            'btnPrevFolder
            '
            Me.btnPrevFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnPrevFolder.Location = New System.Drawing.Point(15, 9)
            Me.btnPrevFolder.Name = "btnPrevFolder"
            Me.btnPrevFolder.Size = New System.Drawing.Size(58, 28)
            Me.btnPrevFolder.TabIndex = 0
            Me.btnPrevFolder.Text = "◀ 前"
            Me.toolTip1.SetToolTip(Me.btnPrevFolder, "同じ撮影日の前のフォルダへ移動します (Alt+←)")
            Me.btnPrevFolder.UseVisualStyleBackColor = True
            '
            'cmbFolderNav
            '
            Me.cmbFolderNav.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbFolderNav.DropDownWidth = 460
            Me.cmbFolderNav.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.cmbFolderNav.FormattingEnabled = True
            Me.cmbFolderNav.Location = New System.Drawing.Point(77, 11)
            Me.cmbFolderNav.Name = "cmbFolderNav"
            Me.cmbFolderNav.Size = New System.Drawing.Size(382, 23)
            Me.cmbFolderNav.TabIndex = 1
            Me.toolTip1.SetToolTip(Me.cmbFolderNav, "同じ撮影日のフォルダ一覧から切り替えます（子・孫フォルダ対応）")
            '
            'btnNextFolder
            '
            Me.btnNextFolder.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnNextFolder.Location = New System.Drawing.Point(463, 9)
            Me.btnNextFolder.Name = "btnNextFolder"
            Me.btnNextFolder.Size = New System.Drawing.Size(58, 28)
            Me.btnNextFolder.TabIndex = 2
            Me.btnNextFolder.Text = "次 ▶"
            Me.toolTip1.SetToolTip(Me.btnNextFolder, "同じ撮影日の次のフォルダへ移動します (Alt+→)")
            Me.btnNextFolder.UseVisualStyleBackColor = True
            '
            'btnOpenWorkflow
            '
            Me.btnOpenWorkflow.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnOpenWorkflow.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenWorkflow.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenWorkflow.ForeColor = System.Drawing.Color.White
            Me.btnOpenWorkflow.Location = New System.Drawing.Point(529, 9)
            Me.btnOpenWorkflow.Name = "btnOpenWorkflow"
            Me.btnOpenWorkflow.Size = New System.Drawing.Size(149, 28)
            Me.btnOpenWorkflow.TabIndex = 3
            Me.btnOpenWorkflow.Text = "ワークフローを開く"
            Me.toolTip1.SetToolTip(Me.btnOpenWorkflow, "この撮影日の日次ワークフローを開きます（既に開いている場合は前面へ移動）")
            Me.btnOpenWorkflow.UseVisualStyleBackColor = False
            '
            'lblPath
            '
            Me.lblPath.AutoEllipsis = True
            Me.lblPath.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.lblPath.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.lblPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblPath.ForeColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.lblPath.Location = New System.Drawing.Point(15, 42)
            Me.lblPath.Name = "lblPath"
            Me.lblPath.Padding = New System.Windows.Forms.Padding(6, 2, 6, 2)
            Me.lblPath.Size = New System.Drawing.Size(663, 22)
            Me.lblPath.TabIndex = 4
            Me.lblPath.Text = "対象フォルダ:"
            Me.lblPath.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'lblCategory
            '
            Me.lblCategory.Location = New System.Drawing.Point(15, 72)
            Me.lblCategory.Name = "lblCategory"
            Me.lblCategory.Size = New System.Drawing.Size(88, 22)
            Me.lblCategory.TabIndex = 5
            Me.lblCategory.Text = "撮影区分:"
            '
            'cmbCategory
            '
            Me.cmbCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbCategory.Items.AddRange(New Object() {"イベント", "個撮", "併せ", "スタジオ", "その他"})
            Me.cmbCategory.Location = New System.Drawing.Point(105, 69)
            Me.cmbCategory.Name = "cmbCategory"
            Me.cmbCategory.Size = New System.Drawing.Size(145, 23)
            Me.cmbCategory.TabIndex = 6
            '
            'lblDate
            '
            Me.lblDate.Location = New System.Drawing.Point(268, 72)
            Me.lblDate.Name = "lblDate"
            Me.lblDate.Size = New System.Drawing.Size(64, 22)
            Me.lblDate.TabIndex = 7
            Me.lblDate.Text = "撮影日:"
            '
            'txtDate
            '
            Me.txtDate.Location = New System.Drawing.Point(336, 69)
            Me.txtDate.Name = "txtDate"
            Me.txtDate.Size = New System.Drawing.Size(136, 23)
            Me.txtDate.TabIndex = 8
            '
            'btnMultiFolder
            '
            Me.btnMultiFolder.BackColor = System.Drawing.Color.LemonChiffon
            Me.btnMultiFolder.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnMultiFolder.ForeColor = System.Drawing.Color.DarkRed
            Me.btnMultiFolder.Location = New System.Drawing.Point(480, 67)
            Me.btnMultiFolder.Name = "btnMultiFolder"
            Me.btnMultiFolder.Size = New System.Drawing.Size(198, 27)
            Me.btnMultiFolder.TabIndex = 9
            Me.btnMultiFolder.Text = "複数あり (確認)"
            Me.toolTip1.SetToolTip(Me.btnMultiFolder, "同日に同じモデル名のフォルダが複数見つかりました。クリックして一覧表示・切り替えができます")
            Me.btnMultiFolder.UseVisualStyleBackColor = False
            Me.btnMultiFolder.Visible = False
            '
            'lblEvent
            '
            Me.lblEvent.Location = New System.Drawing.Point(15, 104)
            Me.lblEvent.Name = "lblEvent"
            Me.lblEvent.Size = New System.Drawing.Size(88, 22)
            Me.lblEvent.TabIndex = 10
            Me.lblEvent.Text = "催事・場所名:"
            '
            'txtEvent
            '
            Me.txtEvent.BackColor = System.Drawing.Color.WhiteSmoke
            Me.txtEvent.Location = New System.Drawing.Point(105, 101)
            Me.txtEvent.Name = "txtEvent"
            Me.txtEvent.ReadOnly = True
            Me.txtEvent.Size = New System.Drawing.Size(417, 23)
            Me.txtEvent.TabIndex = 11
            Me.toolTip1.SetToolTip(Me.txtEvent, "scene.txt から自動読込されます（文字選択・Ctrl+C コピー可）")
            '
            'btnOpenDailyScene
            '
            Me.btnOpenDailyScene.Location = New System.Drawing.Point(528, 100)
            Me.btnOpenDailyScene.Name = "btnOpenDailyScene"
            Me.btnOpenDailyScene.Size = New System.Drawing.Size(150, 27)
            Me.btnOpenDailyScene.TabIndex = 12
            Me.btnOpenDailyScene.Text = "日次ワークフローで変更"
            Me.toolTip1.SetToolTip(Me.btnOpenDailyScene, "イベント・併せ・スタジオ・場所（scene.txt）の設定・変更は日次ワークフローから行います")
            Me.btnOpenDailyScene.UseVisualStyleBackColor = True
            '
            'lblMega
            '
            Me.lblMega.Location = New System.Drawing.Point(15, 138)
            Me.lblMega.Name = "lblMega"
            Me.lblMega.Size = New System.Drawing.Size(88, 22)
            Me.lblMega.TabIndex = 13
            Me.lblMega.Text = "MEGAリンク:"
            '
            'txtMega
            '
            Me.txtMega.Location = New System.Drawing.Point(105, 135)
            Me.txtMega.Name = "txtMega"
            Me.txtMega.Size = New System.Drawing.Size(333, 23)
            Me.txtMega.TabIndex = 14
            '
            'btnGetMega
            '
            Me.btnGetMega.Location = New System.Drawing.Point(444, 134)
            Me.btnGetMega.Name = "btnGetMega"
            Me.btnGetMega.Size = New System.Drawing.Size(106, 27)
            Me.btnGetMega.TabIndex = 15
            Me.btnGetMega.Text = "リンク取得/診断"
            Me.btnGetMega.UseVisualStyleBackColor = True
            '
            'btnCopyMega
            '
            Me.btnCopyMega.Location = New System.Drawing.Point(555, 134)
            Me.btnCopyMega.Name = "btnCopyMega"
            Me.btnCopyMega.Size = New System.Drawing.Size(58, 27)
            Me.btnCopyMega.TabIndex = 16
            Me.btnCopyMega.Text = "コピー"
            Me.btnCopyMega.UseVisualStyleBackColor = True
            '
            'btnOpenMega
            '
            Me.btnOpenMega.Location = New System.Drawing.Point(618, 134)
            Me.btnOpenMega.Name = "btnOpenMega"
            Me.btnOpenMega.Size = New System.Drawing.Size(60, 27)
            Me.btnOpenMega.TabIndex = 17
            Me.btnOpenMega.Text = "開く"
            Me.toolTip1.SetToolTip(Me.btnOpenMega, "設定されているMEGA共有リンクを既定のブラウザで開きます")
            Me.btnOpenMega.UseVisualStyleBackColor = True
            '
            'lblGiga
            '
            Me.lblGiga.Location = New System.Drawing.Point(15, 172)
            Me.lblGiga.Name = "lblGiga"
            Me.lblGiga.Size = New System.Drawing.Size(88, 22)
            Me.lblGiga.TabIndex = 18
            Me.lblGiga.Text = "ギガファイル便:"
            '
            'txtGiga
            '
            Me.txtGiga.Location = New System.Drawing.Point(105, 169)
            Me.txtGiga.Name = "txtGiga"
            Me.txtGiga.Size = New System.Drawing.Size(363, 23)
            Me.txtGiga.TabIndex = 19
            '
            'btnSendGiga
            '
            Me.btnSendGiga.BackColor = System.Drawing.Color.AliceBlue
            Me.btnSendGiga.Location = New System.Drawing.Point(474, 168)
            Me.btnSendGiga.Name = "btnSendGiga"
            Me.btnSendGiga.Size = New System.Drawing.Size(135, 27)
            Me.btnSendGiga.TabIndex = 20
            Me.btnSendGiga.Text = "ギガファイル便で送る"
            Me.btnSendGiga.UseVisualStyleBackColor = False
            '
            'btnCopyGiga
            '
            Me.btnCopyGiga.Location = New System.Drawing.Point(614, 168)
            Me.btnCopyGiga.Name = "btnCopyGiga"
            Me.btnCopyGiga.Size = New System.Drawing.Size(64, 27)
            Me.btnCopyGiga.TabIndex = 21
            Me.btnCopyGiga.Text = "コピー"
            Me.btnCopyGiga.UseVisualStyleBackColor = True
            '
            'lblPicolin
            '
            Me.lblPicolin.Location = New System.Drawing.Point(15, 206)
            Me.lblPicolin.Name = "lblPicolin"
            Me.lblPicolin.Size = New System.Drawing.Size(88, 22)
            Me.lblPicolin.TabIndex = 22
            Me.lblPicolin.Text = "Picolinリンク:"
            '
            'txtPicolin
            '
            Me.txtPicolin.Location = New System.Drawing.Point(105, 203)
            Me.txtPicolin.Name = "txtPicolin"
            Me.txtPicolin.Size = New System.Drawing.Size(363, 23)
            Me.txtPicolin.TabIndex = 23
            Me.toolTip1.SetToolTip(Me.txtPicolin, "Picolin（https://picolin.jp/）の共有URL。右の「Picolin連携」で自動取込できます")
            '
            'btnSendPicolin
            '
            Me.btnSendPicolin.BackColor = System.Drawing.Color.FromArgb(CType(CType(204, Byte), Integer), CType(CType(251, Byte), Integer), CType(CType(241, Byte), Integer))
            Me.btnSendPicolin.Location = New System.Drawing.Point(474, 202)
            Me.btnSendPicolin.Name = "btnSendPicolin"
            Me.btnSendPicolin.Size = New System.Drawing.Size(96, 27)
            Me.btnSendPicolin.TabIndex = 24
            Me.btnSendPicolin.Text = "Picolin連携"
            Me.toolTip1.SetToolTip(Me.btnSendPicolin, "Picolin とフォルダを開き、コピーした共有URLを自動取込します")
            Me.btnSendPicolin.UseVisualStyleBackColor = False
            '
            'btnCopyPicolin
            '
            Me.btnCopyPicolin.Location = New System.Drawing.Point(574, 202)
            Me.btnCopyPicolin.Name = "btnCopyPicolin"
            Me.btnCopyPicolin.Size = New System.Drawing.Size(52, 27)
            Me.btnCopyPicolin.TabIndex = 25
            Me.btnCopyPicolin.Text = "コピー"
            Me.btnCopyPicolin.UseVisualStyleBackColor = True
            '
            'btnOpenPicolin
            '
            Me.btnOpenPicolin.Location = New System.Drawing.Point(630, 202)
            Me.btnOpenPicolin.Name = "btnOpenPicolin"
            Me.btnOpenPicolin.Size = New System.Drawing.Size(48, 27)
            Me.btnOpenPicolin.TabIndex = 26
            Me.btnOpenPicolin.Text = "開く"
            Me.toolTip1.SetToolTip(Me.btnOpenPicolin, "設定されている Picolin 共有リンクをブラウザで開きます")
            Me.btnOpenPicolin.UseVisualStyleBackColor = True
            '
            'lblMemo
            '
            Me.lblMemo.Location = New System.Drawing.Point(15, 240)
            Me.lblMemo.Name = "lblMemo"
            Me.lblMemo.Size = New System.Drawing.Size(88, 22)
            Me.lblMemo.TabIndex = 27
            Me.lblMemo.Text = "メモ:"
            '
            'txtMemo
            '
            Me.txtMemo.Location = New System.Drawing.Point(105, 237)
            Me.txtMemo.Multiline = True
            Me.txtMemo.Name = "txtMemo"
            Me.txtMemo.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtMemo.Size = New System.Drawing.Size(573, 52)
            Me.txtMemo.TabIndex = 28
            Me.toolTip1.SetToolTip(Me.txtMemo, "フォルダ全体の備考・ギガファイル便やPicolinのパスワード控え等")
            '
            'grpPerson
            '
            Me.grpPerson.Controls.Add(Me.txtComment)
            Me.grpPerson.Controls.Add(Me.lblComment)
            Me.grpPerson.Controls.Add(Me.btnOpenX)
            Me.grpPerson.Controls.Add(Me.btnHistoryX)
            Me.grpPerson.Controls.Add(Me.btnFetchX)
            Me.grpPerson.Controls.Add(Me.txtX)
            Me.grpPerson.Controls.Add(Me.lblX)
            Me.grpPerson.Controls.Add(Me.btnLookupChar)
            Me.grpPerson.Controls.Add(Me.cmbCostume)
            Me.grpPerson.Controls.Add(Me.lblCostume)
            Me.grpPerson.Controls.Add(Me.cmbName)
            Me.grpPerson.Controls.Add(Me.lblName)
            Me.grpPerson.Controls.Add(Me.btnDelPerson)
            Me.grpPerson.Controls.Add(Me.btnAddPerson)
            Me.grpPerson.Controls.Add(Me.cmbPersonSelect)
            Me.grpPerson.Controls.Add(Me.lblPersonCount)
            Me.grpPerson.Location = New System.Drawing.Point(15, 300)
            Me.grpPerson.Name = "grpPerson"
            Me.grpPerson.Size = New System.Drawing.Size(663, 322)
            Me.grpPerson.TabIndex = 29
            Me.grpPerson.TabStop = False
            Me.grpPerson.Text = "被写体・人物情報（複数人登録対応）"
            '
            'lblPersonCount
            '
            Me.lblPersonCount.Location = New System.Drawing.Point(14, 26)
            Me.lblPersonCount.Name = "lblPersonCount"
            Me.lblPersonCount.Size = New System.Drawing.Size(78, 22)
            Me.lblPersonCount.TabIndex = 0
            Me.lblPersonCount.Text = "編集中の人:"
            '
            'cmbPersonSelect
            '
            Me.cmbPersonSelect.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbPersonSelect.Location = New System.Drawing.Point(98, 23)
            Me.cmbPersonSelect.Name = "cmbPersonSelect"
            Me.cmbPersonSelect.Size = New System.Drawing.Size(288, 23)
            Me.cmbPersonSelect.TabIndex = 1
            '
            'btnAddPerson
            '
            Me.btnAddPerson.Location = New System.Drawing.Point(396, 22)
            Me.btnAddPerson.Name = "btnAddPerson"
            Me.btnAddPerson.Size = New System.Drawing.Size(120, 26)
            Me.btnAddPerson.TabIndex = 2
            Me.btnAddPerson.Text = "+ 人物を追加"
            Me.btnAddPerson.UseVisualStyleBackColor = True
            '
            'btnDelPerson
            '
            Me.btnDelPerson.Location = New System.Drawing.Point(524, 22)
            Me.btnDelPerson.Name = "btnDelPerson"
            Me.btnDelPerson.Size = New System.Drawing.Size(124, 26)
            Me.btnDelPerson.TabIndex = 3
            Me.btnDelPerson.Text = "この人物を削除"
            Me.btnDelPerson.UseVisualStyleBackColor = True
            '
            'lblName
            '
            Me.lblName.Location = New System.Drawing.Point(14, 64)
            Me.lblName.Name = "lblName"
            Me.lblName.Size = New System.Drawing.Size(78, 22)
            Me.lblName.TabIndex = 4
            Me.lblName.Text = "モデル名:"
            '
            'cmbName
            '
            Me.cmbName.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend
            Me.cmbName.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems
            Me.cmbName.FormattingEnabled = True
            Me.cmbName.Location = New System.Drawing.Point(98, 61)
            Me.cmbName.Name = "cmbName"
            Me.cmbName.Size = New System.Drawing.Size(550, 23)
            Me.cmbName.TabIndex = 5
            Me.toolTip1.SetToolTip(Me.cmbName, "同じ撮影日の候補から選択（選択時に衣装・キャラ・Xアカウントも連動）、または直接入力できます")
            '
            'lblCostume
            '
            Me.lblCostume.Location = New System.Drawing.Point(14, 102)
            Me.lblCostume.Name = "lblCostume"
            Me.lblCostume.Size = New System.Drawing.Size(78, 22)
            Me.lblCostume.TabIndex = 6
            Me.lblCostume.Text = "衣装・キャラ:"
            '
            'cmbCostume
            '
            Me.cmbCostume.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend
            Me.cmbCostume.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems
            Me.cmbCostume.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDown
            Me.cmbCostume.FormattingEnabled = True
            Me.cmbCostume.Location = New System.Drawing.Point(98, 99)
            Me.cmbCostume.Name = "cmbCostume"
            Me.cmbCostume.Size = New System.Drawing.Size(400, 23)
            Me.cmbCostume.TabIndex = 7
            Me.toolTip1.SetToolTip(Me.cmbCostume, "同じ撮影日の候補から選択（選択時にモデル名・Xアカウントも連動）、または直接入力できます")
            '
            'btnLookupChar
            '
            Me.btnLookupChar.BackColor = System.Drawing.Color.AliceBlue
            Me.btnLookupChar.Location = New System.Drawing.Point(504, 98)
            Me.btnLookupChar.Name = "btnLookupChar"
            Me.btnLookupChar.Size = New System.Drawing.Size(144, 27)
            Me.btnLookupChar.TabIndex = 8
            Me.btnLookupChar.Text = "写真からキャラ検索"
            Me.toolTip1.SetToolTip(Me.btnLookupChar, "フォルダ内の写真を顔マスク・縮小・Exif除去してからAIでキャラ名候補を調べます")
            Me.btnLookupChar.UseVisualStyleBackColor = False
            '
            'lblX
            '
            Me.lblX.Location = New System.Drawing.Point(14, 143)
            Me.lblX.Name = "lblX"
            Me.lblX.Size = New System.Drawing.Size(78, 22)
            Me.lblX.TabIndex = 9
            Me.lblX.Text = "Xアカウント:"
            '
            'txtX
            '
            Me.txtX.Location = New System.Drawing.Point(98, 140)
            Me.txtX.Name = "txtX"
            Me.txtX.Size = New System.Drawing.Size(270, 23)
            Me.txtX.TabIndex = 10
            '
            'btnFetchX
            '
            Me.btnFetchX.BackColor = System.Drawing.Color.AliceBlue
            Me.btnFetchX.Location = New System.Drawing.Point(374, 139)
            Me.btnFetchX.Name = "btnFetchX"
            Me.btnFetchX.Size = New System.Drawing.Size(88, 27)
            Me.btnFetchX.TabIndex = 11
            Me.btnFetchX.Text = "名前取得"
            Me.toolTip1.SetToolTip(Me.btnFetchX, "入力したXアカウントから表示名を自動取得します")
            Me.btnFetchX.UseVisualStyleBackColor = False
            '
            'btnHistoryX
            '
            Me.btnHistoryX.Location = New System.Drawing.Point(468, 139)
            Me.btnHistoryX.Name = "btnHistoryX"
            Me.btnHistoryX.Size = New System.Drawing.Size(92, 27)
            Me.btnHistoryX.TabIndex = 12
            Me.btnHistoryX.Text = "履歴検索..."
            Me.toolTip1.SetToolTip(Me.btnHistoryX, "過去のXアカウント登録履歴から検索してモデル名・Xアカウントを反映します")
            Me.btnHistoryX.UseVisualStyleBackColor = True
            '
            'btnOpenX
            '
            Me.btnOpenX.Location = New System.Drawing.Point(566, 139)
            Me.btnOpenX.Name = "btnOpenX"
            Me.btnOpenX.Size = New System.Drawing.Size(82, 27)
            Me.btnOpenX.TabIndex = 13
            Me.btnOpenX.Text = "Xを開く"
            Me.btnOpenX.UseVisualStyleBackColor = True
            '
            'lblComment
            '
            Me.lblComment.Location = New System.Drawing.Point(14, 182)
            Me.lblComment.Name = "lblComment"
            Me.lblComment.Size = New System.Drawing.Size(78, 22)
            Me.lblComment.TabIndex = 14
            Me.lblComment.Text = "コメント:"
            '
            'txtComment
            '
            Me.txtComment.Location = New System.Drawing.Point(98, 180)
            Me.txtComment.Multiline = True
            Me.txtComment.Name = "txtComment"
            Me.txtComment.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtComment.Size = New System.Drawing.Size(550, 124)
            Me.txtComment.TabIndex = 15
            '
            'btnRenameFolderByPerson
            '
            Me.btnRenameFolderByPerson.BackColor = System.Drawing.Color.FromArgb(CType(CType(79, Byte), Integer), CType(CType(70, Byte), Integer), CType(CType(229, Byte), Integer))
            Me.btnRenameFolderByPerson.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRenameFolderByPerson.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnRenameFolderByPerson.ForeColor = System.Drawing.Color.White
            Me.btnRenameFolderByPerson.Location = New System.Drawing.Point(15, 632)
            Me.btnRenameFolderByPerson.Name = "btnRenameFolderByPerson"
            Me.btnRenameFolderByPerson.Size = New System.Drawing.Size(218, 32)
            Me.btnRenameFolderByPerson.TabIndex = 30
            Me.btnRenameFolderByPerson.Text = "名前/キャラでフォルダ名変更"
            Me.toolTip1.SetToolTip(Me.btnRenameFolderByPerson, "この子・孫フォルダ名を名前やキャラ名へ変更します（取込・現像後・RAW・台帳を連動／※日付フォルダは対象外）")
            Me.btnRenameFolderByPerson.UseVisualStyleBackColor = False
            '
            'chkAutoRenameOnSave
            '
            Me.chkAutoRenameOnSave.AutoSize = True
            Me.chkAutoRenameOnSave.Location = New System.Drawing.Point(244, 639)
            Me.chkAutoRenameOnSave.Name = "chkAutoRenameOnSave"
            Me.chkAutoRenameOnSave.Size = New System.Drawing.Size(230, 19)
            Me.chkAutoRenameOnSave.TabIndex = 31
            Me.chkAutoRenameOnSave.Text = "保存時にフォルダ名へ反映（確認あり）"
            Me.toolTip1.SetToolTip(Me.chkAutoRenameOnSave, "ONにすると保存時に名前/キャラ名からフォルダ名変更の確認画面を表示します（日付フォルダは対象外）")
            Me.chkAutoRenameOnSave.UseVisualStyleBackColor = True
            '
            'lblRenameScopeHint
            '
            Me.lblRenameScopeHint.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblRenameScopeHint.Location = New System.Drawing.Point(494, 638)
            Me.lblRenameScopeHint.Name = "lblRenameScopeHint"
            Me.lblRenameScopeHint.Size = New System.Drawing.Size(184, 20)
            Me.lblRenameScopeHint.TabIndex = 32
            Me.lblRenameScopeHint.Text = "3ルート・台帳連動"
            Me.lblRenameScopeHint.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'btnOpenDevFolder
            '
            Me.btnOpenDevFolder.Location = New System.Drawing.Point(15, 676)
            Me.btnOpenDevFolder.Name = "btnOpenDevFolder"
            Me.btnOpenDevFolder.Size = New System.Drawing.Size(98, 36)
            Me.btnOpenDevFolder.TabIndex = 33
            Me.btnOpenDevFolder.Text = "現像後を開く"
            Me.btnOpenDevFolder.UseVisualStyleBackColor = True
            '
            'btnCreateMessage
            '
            Me.btnCreateMessage.BackColor = System.Drawing.Color.AliceBlue
            Me.btnCreateMessage.Location = New System.Drawing.Point(119, 676)
            Me.btnCreateMessage.Name = "btnCreateMessage"
            Me.btnCreateMessage.Size = New System.Drawing.Size(108, 36)
            Me.btnCreateMessage.TabIndex = 34
            Me.btnCreateMessage.Text = "メッセージ作成"
            Me.toolTip1.SetToolTip(Me.btnCreateMessage, "このフォルダの送付メッセージを作成します（単独モード・MEGA未取得確認＆送付済み連動対応）")
            Me.btnCreateMessage.UseVisualStyleBackColor = False
            '
            'chkSent
            '
            Me.chkSent.AutoSize = True
            Me.chkSent.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.chkSent.Location = New System.Drawing.Point(237, 685)
            Me.chkSent.Name = "chkSent"
            Me.chkSent.Size = New System.Drawing.Size(112, 19)
            Me.chkSent.TabIndex = 35
            Me.chkSent.Text = "データ送付済み"
            Me.toolTip1.SetToolTip(Me.chkSent, "チェックを入れると「送付済み」として写真情報.txtおよびExcel台帳の送付状況欄に記録されます")
            Me.chkSent.UseVisualStyleBackColor = True
            '
            'btnSave
            '
            Me.btnSave.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnSave.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSave.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSave.ForeColor = System.Drawing.Color.White
            Me.btnSave.Location = New System.Drawing.Point(360, 676)
            Me.btnSave.Name = "btnSave"
            Me.btnSave.Size = New System.Drawing.Size(94, 36)
            Me.btnSave.TabIndex = 36
            Me.btnSave.Text = "保存"
            Me.toolTip1.SetToolTip(Me.btnSave, "写真情報.txt（ペア同期）と Excel 台帳へ保存します（画面は開いたまま維持 / Ctrl+S）")
            Me.btnSave.UseVisualStyleBackColor = False
            '
            'btnSaveAndClose
            '
            Me.btnSaveAndClose.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnSaveAndClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSaveAndClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSaveAndClose.ForeColor = System.Drawing.Color.White
            Me.btnSaveAndClose.Location = New System.Drawing.Point(460, 676)
            Me.btnSaveAndClose.Name = "btnSaveAndClose"
            Me.btnSaveAndClose.Size = New System.Drawing.Size(134, 36)
            Me.btnSaveAndClose.TabIndex = 37
            Me.btnSaveAndClose.Text = "保存して閉じる"
            Me.toolTip1.SetToolTip(Me.btnSaveAndClose, "写真情報.txt と Excel 台帳へ保存し、完了ダイアログなしでこのまま閉じます")
            Me.btnSaveAndClose.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Location = New System.Drawing.Point(600, 676)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(78, 36)
            Me.btnClose.TabIndex = 38
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'pnlSamplePreview
            '
            Me.pnlSamplePreview.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.pnlSamplePreview.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlSamplePreview.Controls.Add(Me.btnSampleNext)
            Me.pnlSamplePreview.Controls.Add(Me.btnSampleZoom)
            Me.pnlSamplePreview.Controls.Add(Me.btnSamplePrev)
            Me.pnlSamplePreview.Controls.Add(Me.lblSampleMeta)
            Me.pnlSamplePreview.Controls.Add(Me.lblSampleFileName)
            Me.pnlSamplePreview.Controls.Add(Me.pnlSampleCanvas)
            Me.pnlSamplePreview.Controls.Add(Me.btnSampleRefresh)
            Me.pnlSamplePreview.Controls.Add(Me.btnSampleGallery)
            Me.pnlSamplePreview.Controls.Add(Me.btnSampleSourceSwitch)
            Me.pnlSamplePreview.Controls.Add(Me.lblSampleHeader)
            Me.pnlSamplePreview.Location = New System.Drawing.Point(694, 10)
            Me.pnlSamplePreview.Name = "pnlSamplePreview"
            Me.pnlSamplePreview.Size = New System.Drawing.Size(354, 702)
            Me.pnlSamplePreview.TabIndex = 39
            '
            'lblSampleHeader
            '
            Me.lblSampleHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblSampleHeader.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.lblSampleHeader.Location = New System.Drawing.Point(8, 9)
            Me.lblSampleHeader.Name = "lblSampleHeader"
            Me.lblSampleHeader.Size = New System.Drawing.Size(84, 22)
            Me.lblSampleHeader.TabIndex = 0
            Me.lblSampleHeader.Text = "サンプル画像"
            Me.lblSampleHeader.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'btnSampleSourceSwitch
            '
            Me.btnSampleSourceSwitch.BackColor = System.Drawing.Color.FromArgb(CType(CType(226, Byte), Integer), CType(CType(232, Byte), Integer), CType(CType(240, Byte), Integer))
            Me.btnSampleSourceSwitch.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSampleSourceSwitch.Font = New System.Drawing.Font("Yu Gothic UI", 8.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSampleSourceSwitch.ForeColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnSampleSourceSwitch.Location = New System.Drawing.Point(94, 7)
            Me.btnSampleSourceSwitch.Name = "btnSampleSourceSwitch"
            Me.btnSampleSourceSwitch.Size = New System.Drawing.Size(134, 26)
            Me.btnSampleSourceSwitch.TabIndex = 1
            Me.btnSampleSourceSwitch.Text = "確認中..."
            Me.toolTip1.SetToolTip(Me.btnSampleSourceSwitch, "クリックで「現像後」と「取込元」を切り替えます")
            Me.btnSampleSourceSwitch.UseVisualStyleBackColor = False
            '
            'btnSampleGallery
            '
            Me.btnSampleGallery.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnSampleGallery.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSampleGallery.Font = New System.Drawing.Font("Yu Gothic UI", 8.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSampleGallery.ForeColor = System.Drawing.Color.White
            Me.btnSampleGallery.Location = New System.Drawing.Point(232, 7)
            Me.btnSampleGallery.Name = "btnSampleGallery"
            Me.btnSampleGallery.Size = New System.Drawing.Size(78, 26)
            Me.btnSampleGallery.TabIndex = 2
            Me.btnSampleGallery.Text = "サムネ一覧"
            Me.toolTip1.SetToolTip(Me.btnSampleGallery, "フォルダ内の写真をサムネイル一覧で表示します")
            Me.btnSampleGallery.UseVisualStyleBackColor = False
            '
            'btnSampleRefresh
            '
            Me.btnSampleRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSampleRefresh.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSampleRefresh.Location = New System.Drawing.Point(314, 7)
            Me.btnSampleRefresh.Name = "btnSampleRefresh"
            Me.btnSampleRefresh.Size = New System.Drawing.Size(30, 26)
            Me.btnSampleRefresh.TabIndex = 3
            Me.btnSampleRefresh.Text = "↻"
            Me.toolTip1.SetToolTip(Me.btnSampleRefresh, "フォルダを再スキャンしてサンプル画像を更新します")
            Me.btnSampleRefresh.UseVisualStyleBackColor = True
            '
            'pnlSampleCanvas
            '
            Me.pnlSampleCanvas.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.pnlSampleCanvas.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlSampleCanvas.Controls.Add(Me.lblSampleEmpty)
            Me.pnlSampleCanvas.Controls.Add(Me.picSample)
            Me.pnlSampleCanvas.Location = New System.Drawing.Point(8, 38)
            Me.pnlSampleCanvas.Name = "pnlSampleCanvas"
            Me.pnlSampleCanvas.Padding = New System.Windows.Forms.Padding(4)
            Me.pnlSampleCanvas.Size = New System.Drawing.Size(336, 562)
            Me.pnlSampleCanvas.TabIndex = 3
            '
            'lblSampleEmpty
            '
            Me.lblSampleEmpty.BackColor = System.Drawing.Color.Transparent
            Me.lblSampleEmpty.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lblSampleEmpty.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblSampleEmpty.ForeColor = System.Drawing.Color.FromArgb(CType(CType(203, Byte), Integer), CType(CType(213, Byte), Integer), CType(CType(225, Byte), Integer))
            Me.lblSampleEmpty.Location = New System.Drawing.Point(4, 4)
            Me.lblSampleEmpty.Name = "lblSampleEmpty"
            Me.lblSampleEmpty.Padding = New System.Windows.Forms.Padding(12)
            Me.lblSampleEmpty.Size = New System.Drawing.Size(326, 552)
            Me.lblSampleEmpty.TabIndex = 1
            Me.lblSampleEmpty.Text = "画像を読み込み中..."
            Me.lblSampleEmpty.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.lblSampleEmpty.Visible = True
            '
            'picSample
            '
            Me.picSample.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.picSample.Cursor = System.Windows.Forms.Cursors.Hand
            Me.picSample.Dock = System.Windows.Forms.DockStyle.Fill
            Me.picSample.Location = New System.Drawing.Point(4, 4)
            Me.picSample.Name = "picSample"
            Me.picSample.Size = New System.Drawing.Size(326, 552)
            Me.picSample.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picSample.TabIndex = 0
            Me.picSample.TabStop = False
            Me.toolTip1.SetToolTip(Me.picSample, "クリックすると拡大プレビューを開きます")
            '
            'lblSampleFileName
            '
            Me.lblSampleFileName.AutoEllipsis = True
            Me.lblSampleFileName.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblSampleFileName.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblSampleFileName.Location = New System.Drawing.Point(8, 606)
            Me.lblSampleFileName.Name = "lblSampleFileName"
            Me.lblSampleFileName.Size = New System.Drawing.Size(336, 20)
            Me.lblSampleFileName.TabIndex = 4
            Me.lblSampleFileName.Text = ""
            Me.lblSampleFileName.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            '
            'lblSampleMeta
            '
            Me.lblSampleMeta.AutoEllipsis = True
            Me.lblSampleMeta.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblSampleMeta.ForeColor = System.Drawing.Color.FromArgb(CType(CType(100, Byte), Integer), CType(CType(116, Byte), Integer), CType(CType(139, Byte), Integer))
            Me.lblSampleMeta.Location = New System.Drawing.Point(8, 628)
            Me.lblSampleMeta.Name = "lblSampleMeta"
            Me.lblSampleMeta.Size = New System.Drawing.Size(336, 20)
            Me.lblSampleMeta.TabIndex = 5
            Me.lblSampleMeta.Text = ""
            Me.lblSampleMeta.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            '
            'btnSamplePrev
            '
            Me.btnSamplePrev.Location = New System.Drawing.Point(8, 656)
            Me.btnSamplePrev.Name = "btnSamplePrev"
            Me.btnSamplePrev.Size = New System.Drawing.Size(104, 34)
            Me.btnSamplePrev.TabIndex = 6
            Me.btnSamplePrev.Text = "◀ 前へ"
            Me.btnSamplePrev.UseVisualStyleBackColor = True
            '
            'btnSampleZoom
            '
            Me.btnSampleZoom.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnSampleZoom.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSampleZoom.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSampleZoom.ForeColor = System.Drawing.Color.White
            Me.btnSampleZoom.Location = New System.Drawing.Point(118, 656)
            Me.btnSampleZoom.Name = "btnSampleZoom"
            Me.btnSampleZoom.Size = New System.Drawing.Size(116, 34)
            Me.btnSampleZoom.TabIndex = 7
            Me.btnSampleZoom.Text = "拡大表示"
            Me.toolTip1.SetToolTip(Me.btnSampleZoom, "サンプル画像を大きなウィンドウで拡大表示します")
            Me.btnSampleZoom.UseVisualStyleBackColor = False
            '
            'btnSampleNext
            '
            Me.btnSampleNext.Location = New System.Drawing.Point(240, 656)
            Me.btnSampleNext.Name = "btnSampleNext"
            Me.btnSampleNext.Size = New System.Drawing.Size(104, 34)
            Me.btnSampleNext.TabIndex = 8
            Me.btnSampleNext.Text = "次へ ▶"
            Me.btnSampleNext.UseVisualStyleBackColor = True
            '
            'PhotoInfoEditorForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(1062, 726)
            Me.Controls.Add(Me.pnlSamplePreview)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnSaveAndClose)
            Me.Controls.Add(Me.btnSave)
            Me.Controls.Add(Me.chkSent)
            Me.Controls.Add(Me.btnCreateMessage)
            Me.Controls.Add(Me.btnOpenDevFolder)
            Me.Controls.Add(Me.lblRenameScopeHint)
            Me.Controls.Add(Me.chkAutoRenameOnSave)
            Me.Controls.Add(Me.btnRenameFolderByPerson)
            Me.Controls.Add(Me.grpPerson)
            Me.Controls.Add(Me.txtMemo)
            Me.Controls.Add(Me.lblMemo)
            Me.Controls.Add(Me.btnOpenPicolin)
            Me.Controls.Add(Me.btnCopyPicolin)
            Me.Controls.Add(Me.btnSendPicolin)
            Me.Controls.Add(Me.txtPicolin)
            Me.Controls.Add(Me.lblPicolin)
            Me.Controls.Add(Me.btnCopyGiga)
            Me.Controls.Add(Me.btnSendGiga)
            Me.Controls.Add(Me.txtGiga)
            Me.Controls.Add(Me.lblGiga)
            Me.Controls.Add(Me.btnOpenMega)
            Me.Controls.Add(Me.btnCopyMega)
            Me.Controls.Add(Me.btnGetMega)
            Me.Controls.Add(Me.txtMega)
            Me.Controls.Add(Me.lblMega)
            Me.Controls.Add(Me.btnOpenDailyScene)
            Me.Controls.Add(Me.txtEvent)
            Me.Controls.Add(Me.lblEvent)
            Me.Controls.Add(Me.btnMultiFolder)
            Me.Controls.Add(Me.txtDate)
            Me.Controls.Add(Me.lblDate)
            Me.Controls.Add(Me.cmbCategory)
            Me.Controls.Add(Me.lblCategory)
            Me.Controls.Add(Me.lblPath)
            Me.Controls.Add(Me.btnOpenWorkflow)
            Me.Controls.Add(Me.btnNextFolder)
            Me.Controls.Add(Me.cmbFolderNav)
            Me.Controls.Add(Me.btnPrevFolder)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.Name = "PhotoInfoEditorForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "被写体プロパティ (PhotoInfoEditor VB.NET)"
            Me.grpPerson.ResumeLayout(False)
            Me.grpPerson.PerformLayout()
            Me.pnlSamplePreview.ResumeLayout(False)
            Me.pnlSampleCanvas.ResumeLayout(False)
            CType(Me.picSample, System.ComponentModel.ISupportInitialize).EndInit()
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents toolTip1 As System.Windows.Forms.ToolTip
        Friend WithEvents btnPrevFolder As System.Windows.Forms.Button
        Friend WithEvents cmbFolderNav As System.Windows.Forms.ComboBox
        Friend WithEvents btnNextFolder As System.Windows.Forms.Button
        Friend WithEvents lblPath As System.Windows.Forms.Label
        Friend WithEvents btnOpenWorkflow As System.Windows.Forms.Button
        Friend WithEvents lblCategory As System.Windows.Forms.Label
        Friend WithEvents cmbCategory As System.Windows.Forms.ComboBox
        Friend WithEvents lblDate As System.Windows.Forms.Label
        Friend WithEvents txtDate As System.Windows.Forms.TextBox
        Friend WithEvents btnMultiFolder As System.Windows.Forms.Button
        Friend WithEvents lblEvent As System.Windows.Forms.Label
        Friend WithEvents txtEvent As System.Windows.Forms.TextBox
        Friend WithEvents btnOpenDailyScene As System.Windows.Forms.Button
        Friend WithEvents lblMega As System.Windows.Forms.Label
        Friend WithEvents txtMega As System.Windows.Forms.TextBox
        Friend WithEvents btnGetMega As System.Windows.Forms.Button
        Friend WithEvents btnCopyMega As System.Windows.Forms.Button
        Friend WithEvents btnOpenMega As System.Windows.Forms.Button
        Friend WithEvents lblGiga As System.Windows.Forms.Label
        Friend WithEvents txtGiga As System.Windows.Forms.TextBox
        Friend WithEvents btnSendGiga As System.Windows.Forms.Button
        Friend WithEvents btnCopyGiga As System.Windows.Forms.Button
        Friend WithEvents lblPicolin As System.Windows.Forms.Label
        Friend WithEvents txtPicolin As System.Windows.Forms.TextBox
        Friend WithEvents btnSendPicolin As System.Windows.Forms.Button
        Friend WithEvents btnCopyPicolin As System.Windows.Forms.Button
        Friend WithEvents btnOpenPicolin As System.Windows.Forms.Button
        Friend WithEvents lblMemo As System.Windows.Forms.Label
        Friend WithEvents txtMemo As System.Windows.Forms.TextBox
        Friend WithEvents grpPerson As System.Windows.Forms.GroupBox
        Friend WithEvents lblPersonCount As System.Windows.Forms.Label
        Friend WithEvents cmbPersonSelect As System.Windows.Forms.ComboBox
        Friend WithEvents btnAddPerson As System.Windows.Forms.Button
        Friend WithEvents btnDelPerson As System.Windows.Forms.Button
        Friend WithEvents lblName As System.Windows.Forms.Label
        Friend WithEvents cmbName As System.Windows.Forms.ComboBox
        Friend WithEvents lblCostume As System.Windows.Forms.Label
        Friend WithEvents cmbCostume As System.Windows.Forms.ComboBox
        Friend WithEvents btnLookupChar As System.Windows.Forms.Button
        Friend WithEvents lblX As System.Windows.Forms.Label
        Friend WithEvents txtX As System.Windows.Forms.TextBox
        Friend WithEvents btnFetchX As System.Windows.Forms.Button
        Friend WithEvents btnHistoryX As System.Windows.Forms.Button
        Friend WithEvents btnOpenX As System.Windows.Forms.Button
        Friend WithEvents lblComment As System.Windows.Forms.Label
        Friend WithEvents txtComment As System.Windows.Forms.TextBox
        Friend WithEvents btnRenameFolderByPerson As System.Windows.Forms.Button
        Friend WithEvents chkAutoRenameOnSave As System.Windows.Forms.CheckBox
        Friend WithEvents lblRenameScopeHint As System.Windows.Forms.Label
        Friend WithEvents btnOpenDevFolder As System.Windows.Forms.Button
        Friend WithEvents btnCreateMessage As System.Windows.Forms.Button
        Friend WithEvents chkSent As System.Windows.Forms.CheckBox
        Friend WithEvents btnSave As System.Windows.Forms.Button
        Friend WithEvents btnSaveAndClose As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents pnlSamplePreview As System.Windows.Forms.Panel
        Friend WithEvents lblSampleHeader As System.Windows.Forms.Label
        Friend WithEvents btnSampleSourceSwitch As System.Windows.Forms.Button
        Friend WithEvents btnSampleGallery As System.Windows.Forms.Button
        Friend WithEvents btnSampleRefresh As System.Windows.Forms.Button
        Friend WithEvents pnlSampleCanvas As System.Windows.Forms.Panel
        Friend WithEvents lblSampleEmpty As System.Windows.Forms.Label
        Friend WithEvents picSample As System.Windows.Forms.PictureBox
        Friend WithEvents lblSampleFileName As System.Windows.Forms.Label
        Friend WithEvents lblSampleMeta As System.Windows.Forms.Label
        Friend WithEvents btnSamplePrev As System.Windows.Forms.Button
        Friend WithEvents btnSampleZoom As System.Windows.Forms.Button
        Friend WithEvents btnSampleNext As System.Windows.Forms.Button

    End Class

End Namespace
