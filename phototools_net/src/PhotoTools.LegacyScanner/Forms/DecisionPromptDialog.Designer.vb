Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class DecisionPromptDialog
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
            Me.lblStepBadge = New System.Windows.Forms.Label()
            Me.lblFolderKey = New System.Windows.Forms.Label()
            Me.lblReason = New System.Windows.Forms.Label()
            Me.splitBody = New System.Windows.Forms.SplitContainer()
            Me.lblExistingDb = New System.Windows.Forms.Label()
            Me.lblCandHeader = New System.Windows.Forms.Label()
            Me.clbCandidates = New System.Windows.Forms.CheckedListBox()
            Me.grpManual = New System.Windows.Forms.GroupBox()
            Me.lblManualHandle = New System.Windows.Forms.Label()
            Me.txtManualHandle = New System.Windows.Forms.TextBox()
            Me.lblManualName = New System.Windows.Forms.Label()
            Me.txtManualName = New System.Windows.Forms.TextBox()
            Me.btnFetchOnlineName = New System.Windows.Forms.Button()
            Me.btnAddManualCand = New System.Windows.Forms.Button()
            Me.btnOpenFolder = New System.Windows.Forms.Button()
            Me.btnOpenSourceFile = New System.Windows.Forms.Button()
            Me.btnOpenXBrowser = New System.Windows.Forms.Button()
            Me.lblPreviewTitle = New System.Windows.Forms.Label()
            Me.picPreview = New System.Windows.Forms.PictureBox()
            Me.txtSnippet = New System.Windows.Forms.TextBox()
            Me.pnlActions = New System.Windows.Forms.Panel()
            Me.btnMergeApprove = New System.Windows.Forms.Button()
            Me.btnOverwriteApprove = New System.Windows.Forms.Button()
            Me.btnAliasApprove = New System.Windows.Forms.Button()
            Me.btnKeepExisting = New System.Windows.Forms.Button()
            Me.btnExcludeItem = New System.Windows.Forms.Button()
            Me.btnSkipNext = New System.Windows.Forms.Button()
            Me.btnCloseWizard = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            CType(Me.splitBody, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.splitBody.Panel1.SuspendLayout()
            Me.splitBody.Panel2.SuspendLayout()
            Me.splitBody.SuspendLayout()
            Me.grpManual.SuspendLayout()
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlActions.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(255, 251, 235)
            Me.pnlHeader.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlHeader.Controls.Add(Me.lblReason)
            Me.pnlHeader.Controls.Add(Me.lblFolderKey)
            Me.pnlHeader.Controls.Add(Me.lblStepBadge)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(960, 88)
            Me.pnlHeader.TabIndex = 0
            '
            'lblStepBadge
            '
            Me.lblStepBadge.BackColor = System.Drawing.Color.FromArgb(217, 119, 6)
            Me.lblStepBadge.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblStepBadge.ForeColor = System.Drawing.Color.White
            Me.lblStepBadge.Location = New System.Drawing.Point(12, 10)
            Me.lblStepBadge.Name = "lblStepBadge"
            Me.lblStepBadge.Size = New System.Drawing.Size(176, 24)
            Me.lblStepBadge.TabIndex = 0
            Me.lblStepBadge.Text = "要判断 1 / 1"
            Me.lblStepBadge.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            '
            'lblFolderKey
            '
            Me.lblFolderKey.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblFolderKey.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!, System.Drawing.FontStyle.Bold)
            Me.lblFolderKey.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblFolderKey.Location = New System.Drawing.Point(198, 10)
            Me.lblFolderKey.Name = "lblFolderKey"
            Me.lblFolderKey.Size = New System.Drawing.Size(748, 24)
            Me.lblFolderKey.TabIndex = 1
            Me.lblFolderKey.Text = "2023_05_01\Folder"
            '
            'lblReason
            '
            Me.lblReason.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblReason.ForeColor = System.Drawing.Color.FromArgb(146, 64, 14)
            Me.lblReason.Location = New System.Drawing.Point(12, 42)
            Me.lblReason.Name = "lblReason"
            Me.lblReason.Size = New System.Drawing.Size(934, 38)
            Me.lblReason.TabIndex = 2
            Me.lblReason.Text = "処理方法を選択してください。"
            '
            'splitBody
            '
            Me.splitBody.Dock = System.Windows.Forms.DockStyle.Fill
            Me.splitBody.Location = New System.Drawing.Point(0, 88)
            Me.splitBody.Name = "splitBody"
            Me.splitBody.Panel1.Controls.Add(Me.btnOpenXBrowser)
            Me.splitBody.Panel1.Controls.Add(Me.btnOpenSourceFile)
            Me.splitBody.Panel1.Controls.Add(Me.btnOpenFolder)
            Me.splitBody.Panel1.Controls.Add(Me.grpManual)
            Me.splitBody.Panel1.Controls.Add(Me.clbCandidates)
            Me.splitBody.Panel1.Controls.Add(Me.lblCandHeader)
            Me.splitBody.Panel1.Controls.Add(Me.lblExistingDb)
            Me.splitBody.Panel2.Controls.Add(Me.txtSnippet)
            Me.splitBody.Panel2.Controls.Add(Me.picPreview)
            Me.splitBody.Panel2.Controls.Add(Me.lblPreviewTitle)
            Me.splitBody.Size = New System.Drawing.Size(960, 468)
            Me.splitBody.SplitterDistance = 510
            Me.splitBody.TabIndex = 1
            '
            'lblExistingDb
            '
            Me.lblExistingDb.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblExistingDb.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.lblExistingDb.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.lblExistingDb.Location = New System.Drawing.Point(12, 10)
            Me.lblExistingDb.Name = "lblExistingDb"
            Me.lblExistingDb.Padding = New System.Windows.Forms.Padding(6, 4, 6, 4)
            Me.lblExistingDb.Size = New System.Drawing.Size(486, 44)
            Me.lblExistingDb.TabIndex = 0
            Me.lblExistingDb.Text = "既存DB登録: (未登録)"
            '
            'lblCandHeader
            '
            Me.lblCandHeader.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblCandHeader.Location = New System.Drawing.Point(12, 62)
            Me.lblCandHeader.Name = "lblCandHeader"
            Me.lblCandHeader.Size = New System.Drawing.Size(486, 20)
            Me.lblCandHeader.TabIndex = 1
            Me.lblCandHeader.Text = "検出されたXアカウント候補（チェックした全員を複数人として登録）"
            '
            'clbCandidates
            '
            Me.clbCandidates.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.clbCandidates.CheckOnClick = True
            Me.clbCandidates.FormattingEnabled = True
            Me.clbCandidates.Location = New System.Drawing.Point(12, 84)
            Me.clbCandidates.Name = "clbCandidates"
            Me.clbCandidates.Size = New System.Drawing.Size(486, 172)
            Me.clbCandidates.TabIndex = 2
            '
            'grpManual
            '
            Me.grpManual.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpManual.Controls.Add(Me.btnAddManualCand)
            Me.grpManual.Controls.Add(Me.btnFetchOnlineName)
            Me.grpManual.Controls.Add(Me.txtManualName)
            Me.grpManual.Controls.Add(Me.lblManualName)
            Me.grpManual.Controls.Add(Me.txtManualHandle)
            Me.grpManual.Controls.Add(Me.lblManualHandle)
            Me.grpManual.Location = New System.Drawing.Point(12, 266)
            Me.grpManual.Name = "grpManual"
            Me.grpManual.Size = New System.Drawing.Size(486, 146)
            Me.grpManual.TabIndex = 3
            Me.grpManual.TabStop = False
            Me.grpManual.Text = "手動でアカウントを追加・名前修正"
            '
            'lblManualHandle
            '
            Me.lblManualHandle.AutoSize = True
            Me.lblManualHandle.Location = New System.Drawing.Point(10, 28)
            Me.lblManualHandle.Name = "lblManualHandle"
            Me.lblManualHandle.Size = New System.Drawing.Size(80, 15)
            Me.lblManualHandle.TabIndex = 0
            Me.lblManualHandle.Text = "Xアカウント:"
            '
            'txtManualHandle
            '
            Me.txtManualHandle.Location = New System.Drawing.Point(96, 24)
            Me.txtManualHandle.Name = "txtManualHandle"
            Me.txtManualHandle.PlaceholderText = "@example_id"
            Me.txtManualHandle.Size = New System.Drawing.Size(220, 23)
            Me.txtManualHandle.TabIndex = 1
            '
            'btnFetchOnlineName
            '
            Me.btnFetchOnlineName.Location = New System.Drawing.Point(324, 23)
            Me.btnFetchOnlineName.Name = "btnFetchOnlineName"
            Me.btnFetchOnlineName.Size = New System.Drawing.Size(150, 26)
            Me.btnFetchOnlineName.TabIndex = 2
            Me.btnFetchOnlineName.Text = "オンライン名前取得"
            Me.btnFetchOnlineName.UseVisualStyleBackColor = True
            '
            'lblManualName
            '
            Me.lblManualName.AutoSize = True
            Me.lblManualName.Location = New System.Drawing.Point(10, 64)
            Me.lblManualName.Name = "lblManualName"
            Me.lblManualName.Size = New System.Drawing.Size(80, 15)
            Me.lblManualName.TabIndex = 3
            Me.lblManualName.Text = "モデル表示名:"
            '
            'txtManualName
            '
            Me.txtManualName.Location = New System.Drawing.Point(96, 60)
            Me.txtManualName.Name = "txtManualName"
            Me.txtManualName.PlaceholderText = "自動取得または手入力"
            Me.txtManualName.Size = New System.Drawing.Size(378, 23)
            Me.txtManualName.TabIndex = 4
            '
            'btnAddManualCand
            '
            Me.btnAddManualCand.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnAddManualCand.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAddManualCand.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnAddManualCand.ForeColor = System.Drawing.Color.White
            Me.btnAddManualCand.Location = New System.Drawing.Point(96, 98)
            Me.btnAddManualCand.Name = "btnAddManualCand"
            Me.btnAddManualCand.Size = New System.Drawing.Size(210, 32)
            Me.btnAddManualCand.TabIndex = 5
            Me.btnAddManualCand.Text = "この内容を候補へ追加/更新"
            Me.btnAddManualCand.UseVisualStyleBackColor = False
            '
            'btnOpenFolder
            '
            Me.btnOpenFolder.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.btnOpenFolder.Location = New System.Drawing.Point(12, 424)
            Me.btnOpenFolder.Name = "btnOpenFolder"
            Me.btnOpenFolder.Size = New System.Drawing.Size(140, 30)
            Me.btnOpenFolder.TabIndex = 4
            Me.btnOpenFolder.Text = "フォルダを開く"
            Me.btnOpenFolder.UseVisualStyleBackColor = True
            '
            'btnOpenSourceFile
            '
            Me.btnOpenSourceFile.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.btnOpenSourceFile.Location = New System.Drawing.Point(160, 424)
            Me.btnOpenSourceFile.Name = "btnOpenSourceFile"
            Me.btnOpenSourceFile.Size = New System.Drawing.Size(150, 30)
            Me.btnOpenSourceFile.TabIndex = 5
            Me.btnOpenSourceFile.Text = "元ファイルを開く"
            Me.btnOpenSourceFile.UseVisualStyleBackColor = True
            '
            'btnOpenXBrowser
            '
            Me.btnOpenXBrowser.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.btnOpenXBrowser.Location = New System.Drawing.Point(318, 424)
            Me.btnOpenXBrowser.Name = "btnOpenXBrowser"
            Me.btnOpenXBrowser.Size = New System.Drawing.Size(180, 30)
            Me.btnOpenXBrowser.TabIndex = 6
            Me.btnOpenXBrowser.Text = "Xプロフィールをブラウザ確認"
            Me.btnOpenXBrowser.UseVisualStyleBackColor = True
            '
            'lblPreviewTitle
            '
            Me.lblPreviewTitle.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblPreviewTitle.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblPreviewTitle.Location = New System.Drawing.Point(0, 0)
            Me.lblPreviewTitle.Name = "lblPreviewTitle"
            Me.lblPreviewTitle.Padding = New System.Windows.Forms.Padding(8, 6, 4, 4)
            Me.lblPreviewTitle.Size = New System.Drawing.Size(446, 28)
            Me.lblPreviewTitle.TabIndex = 0
            Me.lblPreviewTitle.Text = "手がかりプレビュー（画像 / 抽出テキスト）"
            '
            'picPreview
            '
            Me.picPreview.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.picPreview.Dock = System.Windows.Forms.DockStyle.Top
            Me.picPreview.Location = New System.Drawing.Point(0, 28)
            Me.picPreview.Name = "picPreview"
            Me.picPreview.Size = New System.Drawing.Size(446, 260)
            Me.picPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picPreview.TabIndex = 1
            Me.picPreview.TabStop = False
            '
            'txtSnippet
            '
            Me.txtSnippet.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.txtSnippet.Dock = System.Windows.Forms.DockStyle.Fill
            Me.txtSnippet.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtSnippet.Location = New System.Drawing.Point(0, 288)
            Me.txtSnippet.Multiline = True
            Me.txtSnippet.Name = "txtSnippet"
            Me.txtSnippet.ReadOnly = True
            Me.txtSnippet.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtSnippet.Size = New System.Drawing.Size(446, 180)
            Me.txtSnippet.TabIndex = 2
            '
            'pnlActions
            '
            Me.pnlActions.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlActions.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.pnlActions.Controls.Add(Me.btnCloseWizard)
            Me.pnlActions.Controls.Add(Me.btnSkipNext)
            Me.pnlActions.Controls.Add(Me.btnExcludeItem)
            Me.pnlActions.Controls.Add(Me.btnKeepExisting)
            Me.pnlActions.Controls.Add(Me.btnAliasApprove)
            Me.pnlActions.Controls.Add(Me.btnOverwriteApprove)
            Me.pnlActions.Controls.Add(Me.btnMergeApprove)
            Me.pnlActions.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlActions.Location = New System.Drawing.Point(0, 556)
            Me.pnlActions.Name = "pnlActions"
            Me.pnlActions.Size = New System.Drawing.Size(960, 84)
            Me.pnlActions.TabIndex = 2
            '
            'btnMergeApprove
            '
            Me.btnMergeApprove.BackColor = System.Drawing.Color.FromArgb(26, 115, 232)
            Me.btnMergeApprove.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnMergeApprove.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnMergeApprove.ForeColor = System.Drawing.Color.White
            Me.btnMergeApprove.Location = New System.Drawing.Point(12, 10)
            Me.btnMergeApprove.Name = "btnMergeApprove"
            Me.btnMergeApprove.Size = New System.Drawing.Size(210, 32)
            Me.btnMergeApprove.TabIndex = 0
            Me.btnMergeApprove.Text = "選択アカウントで確定(追記)"
            Me.btnMergeApprove.UseVisualStyleBackColor = False
            '
            'btnOverwriteApprove
            '
            Me.btnOverwriteApprove.BackColor = System.Drawing.Color.FromArgb(180, 83, 9)
            Me.btnOverwriteApprove.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOverwriteApprove.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOverwriteApprove.ForeColor = System.Drawing.Color.White
            Me.btnOverwriteApprove.Location = New System.Drawing.Point(230, 10)
            Me.btnOverwriteApprove.Name = "btnOverwriteApprove"
            Me.btnOverwriteApprove.Size = New System.Drawing.Size(185, 32)
            Me.btnOverwriteApprove.TabIndex = 1
            Me.btnOverwriteApprove.Text = "既存DBを上書きして確定"
            Me.btnOverwriteApprove.UseVisualStyleBackColor = False
            '
            'btnAliasApprove
            '
            Me.btnAliasApprove.BackColor = System.Drawing.Color.FromArgb(109, 40, 217)
            Me.btnAliasApprove.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAliasApprove.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnAliasApprove.ForeColor = System.Drawing.Color.White
            Me.btnAliasApprove.Location = New System.Drawing.Point(423, 10)
            Me.btnAliasApprove.Name = "btnAliasApprove"
            Me.btnAliasApprove.Size = New System.Drawing.Size(215, 32)
            Me.btnAliasApprove.TabIndex = 2
            Me.btnAliasApprove.Text = "既存モデルの旧IDとして紐付け"
            Me.btnAliasApprove.UseVisualStyleBackColor = False
            '
            'btnKeepExisting
            '
            Me.btnKeepExisting.Location = New System.Drawing.Point(12, 46)
            Me.btnKeepExisting.Name = "btnKeepExisting"
            Me.btnKeepExisting.Size = New System.Drawing.Size(210, 28)
            Me.btnKeepExisting.TabIndex = 3
            Me.btnKeepExisting.Text = "既存DBを維持（今回は変更しない）"
            Me.btnKeepExisting.UseVisualStyleBackColor = True
            '
            'btnExcludeItem
            '
            Me.btnExcludeItem.Location = New System.Drawing.Point(230, 46)
            Me.btnExcludeItem.Name = "btnExcludeItem"
            Me.btnExcludeItem.Size = New System.Drawing.Size(185, 28)
            Me.btnExcludeItem.TabIndex = 4
            Me.btnExcludeItem.Text = "無関係として除外(学習)"
            Me.btnExcludeItem.UseVisualStyleBackColor = True
            '
            'btnSkipNext
            '
            Me.btnSkipNext.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSkipNext.Location = New System.Drawing.Point(718, 12)
            Me.btnSkipNext.Name = "btnSkipNext"
            Me.btnSkipNext.Size = New System.Drawing.Size(116, 30)
            Me.btnSkipNext.TabIndex = 5
            Me.btnSkipNext.Text = "保留して次へ"
            Me.btnSkipNext.UseVisualStyleBackColor = True
            '
            'btnCloseWizard
            '
            Me.btnCloseWizard.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCloseWizard.Location = New System.Drawing.Point(842, 12)
            Me.btnCloseWizard.Name = "btnCloseWizard"
            Me.btnCloseWizard.Size = New System.Drawing.Size(104, 30)
            Me.btnCloseWizard.TabIndex = 6
            Me.btnCloseWizard.Text = "閉じる"
            Me.btnCloseWizard.UseVisualStyleBackColor = True
            '
            'DecisionPromptDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(960, 640)
            Me.Controls.Add(Me.splitBody)
            Me.Controls.Add(Me.pnlHeader)
            Me.Controls.Add(Me.pnlActions)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.MinimumSize = New System.Drawing.Size(860, 560)
            Me.Name = "DecisionPromptDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "要判断アイテムの処理確認ウィザード"
            Me.pnlHeader.ResumeLayout(False)
            Me.splitBody.Panel1.ResumeLayout(False)
            Me.splitBody.Panel2.ResumeLayout(False)
            Me.splitBody.Panel2.PerformLayout()
            CType(Me.splitBody, System.ComponentModel.ISupportInitialize).EndInit()
            Me.splitBody.ResumeLayout(False)
            Me.grpManual.ResumeLayout(False)
            Me.grpManual.PerformLayout()
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlActions.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblStepBadge As System.Windows.Forms.Label
        Friend WithEvents lblFolderKey As System.Windows.Forms.Label
        Friend WithEvents lblReason As System.Windows.Forms.Label
        Friend WithEvents splitBody As System.Windows.Forms.SplitContainer
        Friend WithEvents lblExistingDb As System.Windows.Forms.Label
        Friend WithEvents lblCandHeader As System.Windows.Forms.Label
        Friend WithEvents clbCandidates As System.Windows.Forms.CheckedListBox
        Friend WithEvents grpManual As System.Windows.Forms.GroupBox
        Friend WithEvents lblManualHandle As System.Windows.Forms.Label
        Friend WithEvents txtManualHandle As System.Windows.Forms.TextBox
        Friend WithEvents lblManualName As System.Windows.Forms.Label
        Friend WithEvents txtManualName As System.Windows.Forms.TextBox
        Friend WithEvents btnFetchOnlineName As System.Windows.Forms.Button
        Friend WithEvents btnAddManualCand As System.Windows.Forms.Button
        Friend WithEvents btnOpenFolder As System.Windows.Forms.Button
        Friend WithEvents btnOpenSourceFile As System.Windows.Forms.Button
        Friend WithEvents btnOpenXBrowser As System.Windows.Forms.Button
        Friend WithEvents lblPreviewTitle As System.Windows.Forms.Label
        Friend WithEvents picPreview As System.Windows.Forms.PictureBox
        Friend WithEvents txtSnippet As System.Windows.Forms.TextBox
        Friend WithEvents pnlActions As System.Windows.Forms.Panel
        Friend WithEvents btnMergeApprove As System.Windows.Forms.Button
        Friend WithEvents btnOverwriteApprove As System.Windows.Forms.Button
        Friend WithEvents btnAliasApprove As System.Windows.Forms.Button
        Friend WithEvents btnKeepExisting As System.Windows.Forms.Button
        Friend WithEvents btnExcludeItem As System.Windows.Forms.Button
        Friend WithEvents btnSkipNext As System.Windows.Forms.Button
        Friend WithEvents btnCloseWizard As System.Windows.Forms.Button

    End Class

End Namespace
