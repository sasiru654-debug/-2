Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class FolderRenameDialog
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
            Me.lblBanner = New System.Windows.Forms.Label()
            Me.pnlOptions = New System.Windows.Forms.Panel()
            Me.lblPattern = New System.Windows.Forms.Label()
            Me.cmbPattern = New System.Windows.Forms.ComboBox()
            Me.lblMultiPerson = New System.Windows.Forms.Label()
            Me.cmbMultiPerson = New System.Windows.Forms.ComboBox()
            Me.chkKeepNumberPrefix = New System.Windows.Forms.CheckBox()
            Me.chkUseEventNameForChild = New System.Windows.Forms.CheckBox()
            Me.btnReapplyAll = New System.Windows.Forms.Button()
            Me.pnlBatchBar = New System.Windows.Forms.Panel()
            Me.btnSelectReady = New System.Windows.Forms.Button()
            Me.btnUnselectAll = New System.Windows.Forms.Button()
            Me.lblEditHint = New System.Windows.Forms.Label()
            Me.dgvPlans = New System.Windows.Forms.DataGridView()
            Me.colSelect = New System.Windows.Forms.DataGridViewCheckBoxColumn()
            Me.colLevel = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.colCurrentRel = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.colProposedLeaf = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.colPersons = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.colRoots = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.colStatus = New System.Windows.Forms.DataGridViewTextBoxColumn()
            Me.pnlFooter = New System.Windows.Forms.Panel()
            Me.lblSummary = New System.Windows.Forms.Label()
            Me.btnExecute = New System.Windows.Forms.Button()
            Me.btnCancel = New System.Windows.Forms.Button()
            Me.pnlOptions.SuspendLayout()
            Me.pnlBatchBar.SuspendLayout()
            CType(Me.dgvPlans, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlFooter.SuspendLayout()
            Me.SuspendLayout()
            '
            'lblBanner
            '
            Me.lblBanner.BackColor = System.Drawing.Color.FromArgb(CType(CType(241, Byte), Integer), CType(CType(245, Byte), Integer), CType(CType(249, Byte), Integer))
            Me.lblBanner.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.lblBanner.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblBanner.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblBanner.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblBanner.Location = New System.Drawing.Point(0, 0)
            Me.lblBanner.Name = "lblBanner"
            Me.lblBanner.Padding = New System.Windows.Forms.Padding(12, 8, 12, 8)
            Me.lblBanner.Size = New System.Drawing.Size(944, 38)
            Me.lblBanner.TabIndex = 0
            Me.lblBanner.Text = "子・孫フォルダ名を名前／キャラ名へ変更（取込・現像後・RAW・Excel台帳を連動更新／※日付フォルダは対象外）"
            Me.lblBanner.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'pnlOptions
            '
            Me.pnlOptions.Controls.Add(Me.btnReapplyAll)
            Me.pnlOptions.Controls.Add(Me.chkUseEventNameForChild)
            Me.pnlOptions.Controls.Add(Me.chkKeepNumberPrefix)
            Me.pnlOptions.Controls.Add(Me.cmbMultiPerson)
            Me.pnlOptions.Controls.Add(Me.lblMultiPerson)
            Me.pnlOptions.Controls.Add(Me.cmbPattern)
            Me.pnlOptions.Controls.Add(Me.lblPattern)
            Me.pnlOptions.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlOptions.Location = New System.Drawing.Point(0, 38)
            Me.pnlOptions.Name = "pnlOptions"
            Me.pnlOptions.Size = New System.Drawing.Size(944, 74)
            Me.pnlOptions.TabIndex = 1
            '
            'lblPattern
            '
            Me.lblPattern.Location = New System.Drawing.Point(12, 14)
            Me.lblPattern.Name = "lblPattern"
            Me.lblPattern.Size = New System.Drawing.Size(68, 22)
            Me.lblPattern.TabIndex = 0
            Me.lblPattern.Text = "命名ルール:"
            Me.lblPattern.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'cmbPattern
            '
            Me.cmbPattern.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbPattern.FormattingEnabled = True
            Me.cmbPattern.Location = New System.Drawing.Point(82, 12)
            Me.cmbPattern.Name = "cmbPattern"
            Me.cmbPattern.Size = New System.Drawing.Size(172, 23)
            Me.cmbPattern.TabIndex = 1
            '
            'lblMultiPerson
            '
            Me.lblMultiPerson.Location = New System.Drawing.Point(268, 14)
            Me.lblMultiPerson.Name = "lblMultiPerson"
            Me.lblMultiPerson.Size = New System.Drawing.Size(70, 22)
            Me.lblMultiPerson.TabIndex = 2
            Me.lblMultiPerson.Text = "複数人時:"
            Me.lblMultiPerson.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'cmbMultiPerson
            '
            Me.cmbMultiPerson.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbMultiPerson.FormattingEnabled = True
            Me.cmbMultiPerson.Location = New System.Drawing.Point(340, 12)
            Me.cmbMultiPerson.Name = "cmbMultiPerson"
            Me.cmbMultiPerson.Size = New System.Drawing.Size(218, 23)
            Me.cmbMultiPerson.TabIndex = 3
            '
            'chkKeepNumberPrefix
            '
            Me.chkKeepNumberPrefix.AutoSize = True
            Me.chkKeepNumberPrefix.Location = New System.Drawing.Point(572, 14)
            Me.chkKeepNumberPrefix.Name = "chkKeepNumberPrefix"
            Me.chkKeepNumberPrefix.Size = New System.Drawing.Size(172, 19)
            Me.chkKeepNumberPrefix.TabIndex = 4
            Me.chkKeepNumberPrefix.Text = "先頭番号を維持 (例: 01_名前)"
            Me.toolTip1.SetToolTip(Me.chkKeepNumberPrefix, "現在のフォルダ名が「01」や「02_メモ」のように数字で始まる場合、先頭番号を残します")
            Me.chkKeepNumberPrefix.UseVisualStyleBackColor = True
            '
            'chkUseEventNameForChild
            '
            Me.chkUseEventNameForChild.AutoSize = True
            Me.chkUseEventNameForChild.Location = New System.Drawing.Point(12, 44)
            Me.chkUseEventNameForChild.Name = "chkUseEventNameForChild"
            Me.chkUseEventNameForChild.Size = New System.Drawing.Size(376, 19)
            Me.chkUseEventNameForChild.TabIndex = 5
            Me.chkUseEventNameForChild.Text = "子フォルダがイベント (scene.txt等) の場合はイベント名にする"
            Me.toolTip1.SetToolTip(Me.chkUseEventNameForChild, "1日2件以上などで子フォルダ直下に scene.txt または孫フォルダ共通のイベント名がある場合、子フォルダ名をイベント名に変更します")
            Me.chkUseEventNameForChild.UseVisualStyleBackColor = True
            '
            'btnReapplyAll
            '
            Me.btnReapplyAll.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnReapplyAll.Location = New System.Drawing.Point(796, 22)
            Me.btnReapplyAll.Name = "btnReapplyAll"
            Me.btnReapplyAll.Size = New System.Drawing.Size(136, 28)
            Me.btnReapplyAll.TabIndex = 6
            Me.btnReapplyAll.Text = "全行へルール再適用"
            Me.toolTip1.SetToolTip(Me.btnReapplyAll, "手編集した行も含めて、現在の命名ルールで変更後フォルダ名を再生成します")
            Me.btnReapplyAll.UseVisualStyleBackColor = True
            '
            'pnlBatchBar
            '
            Me.pnlBatchBar.Controls.Add(Me.lblEditHint)
            Me.pnlBatchBar.Controls.Add(Me.btnUnselectAll)
            Me.pnlBatchBar.Controls.Add(Me.btnSelectReady)
            Me.pnlBatchBar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlBatchBar.Location = New System.Drawing.Point(0, 112)
            Me.pnlBatchBar.Name = "pnlBatchBar"
            Me.pnlBatchBar.Size = New System.Drawing.Size(944, 34)
            Me.pnlBatchBar.TabIndex = 2
            '
            'btnSelectReady
            '
            Me.btnSelectReady.Location = New System.Drawing.Point(12, 3)
            Me.btnSelectReady.Name = "btnSelectReady"
            Me.btnSelectReady.Size = New System.Drawing.Size(136, 26)
            Me.btnSelectReady.TabIndex = 0
            Me.btnSelectReady.Text = "変更可をすべて選択"
            Me.btnSelectReady.UseVisualStyleBackColor = True
            '
            'btnUnselectAll
            '
            Me.btnUnselectAll.Location = New System.Drawing.Point(154, 3)
            Me.btnUnselectAll.Name = "btnUnselectAll"
            Me.btnUnselectAll.Size = New System.Drawing.Size(88, 26)
            Me.btnUnselectAll.TabIndex = 1
            Me.btnUnselectAll.Text = "すべて解除"
            Me.btnUnselectAll.UseVisualStyleBackColor = True
            '
            'lblEditHint
            '
            Me.lblEditHint.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblEditHint.ForeColor = System.Drawing.Color.FromArgb(CType(CType(71, Byte), Integer), CType(CType(85, Byte), Integer), CType(CType(105, Byte), Integer))
            Me.lblEditHint.Location = New System.Drawing.Point(254, 6)
            Me.lblEditHint.Name = "lblEditHint"
            Me.lblEditHint.Size = New System.Drawing.Size(678, 22)
            Me.lblEditHint.TabIndex = 2
            Me.lblEditHint.Text = "※「変更後フォルダ名」のセルはクリックして直接編集できます（孫フォルダ→子フォルダの順で安全に実行）"
            Me.lblEditHint.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'dgvPlans
            '
            Me.dgvPlans.AllowUserToAddRows = False
            Me.dgvPlans.AllowUserToDeleteRows = False
            Me.dgvPlans.AllowUserToResizeRows = False
            Me.dgvPlans.BackgroundColor = System.Drawing.Color.White
            Me.dgvPlans.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
            Me.dgvPlans.Columns.AddRange(New System.Windows.Forms.DataGridViewColumn() {Me.colSelect, Me.colLevel, Me.colCurrentRel, Me.colProposedLeaf, Me.colPersons, Me.colRoots, Me.colStatus})
            Me.dgvPlans.Dock = System.Windows.Forms.DockStyle.Fill
            Me.dgvPlans.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnEnter
            Me.dgvPlans.Location = New System.Drawing.Point(0, 146)
            Me.dgvPlans.MultiSelect = False
            Me.dgvPlans.Name = "dgvPlans"
            Me.dgvPlans.RowHeadersVisible = False
            Me.dgvPlans.RowTemplate.Height = 26
            Me.dgvPlans.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect
            Me.dgvPlans.Size = New System.Drawing.Size(944, 318)
            Me.dgvPlans.TabIndex = 3
            '
            'colSelect
            '
            Me.colSelect.HeaderText = "対象"
            Me.colSelect.Name = "colSelect"
            Me.colSelect.Width = 44
            '
            'colLevel
            '
            Me.colLevel.HeaderText = "階層"
            Me.colLevel.Name = "colLevel"
            Me.colLevel.ReadOnly = True
            Me.colLevel.Width = 48
            '
            'colCurrentRel
            '
            Me.colCurrentRel.HeaderText = "現在のフォルダ（相対パス）"
            Me.colCurrentRel.Name = "colCurrentRel"
            Me.colCurrentRel.ReadOnly = True
            Me.colCurrentRel.Width = 175
            '
            'colProposedLeaf
            '
            Me.colProposedLeaf.HeaderText = "変更後フォルダ名（編集可）"
            Me.colProposedLeaf.Name = "colProposedLeaf"
            Me.colProposedLeaf.Width = 225
            '
            'colPersons
            '
            Me.colPersons.HeaderText = "登録モデル / キャラ / イベント"
            Me.colPersons.Name = "colPersons"
            Me.colPersons.ReadOnly = True
            Me.colPersons.Width = 195
            '
            'colRoots
            '
            Me.colRoots.HeaderText = "連動ルート"
            Me.colRoots.Name = "colRoots"
            Me.colRoots.ReadOnly = True
            Me.colRoots.Width = 100
            '
            'colStatus
            '
            Me.colStatus.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill
            Me.colStatus.HeaderText = "状態"
            Me.colStatus.Name = "colStatus"
            Me.colStatus.ReadOnly = True
            '
            'pnlFooter
            '
            Me.pnlFooter.BackColor = System.Drawing.Color.FromArgb(CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer), CType(CType(252, Byte), Integer))
            Me.pnlFooter.Controls.Add(Me.btnCancel)
            Me.pnlFooter.Controls.Add(Me.btnExecute)
            Me.pnlFooter.Controls.Add(Me.lblSummary)
            Me.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlFooter.Location = New System.Drawing.Point(0, 464)
            Me.pnlFooter.Name = "pnlFooter"
            Me.pnlFooter.Size = New System.Drawing.Size(944, 54)
            Me.pnlFooter.TabIndex = 4
            '
            'lblSummary
            '
            Me.lblSummary.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSummary.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblSummary.ForeColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.lblSummary.Location = New System.Drawing.Point(12, 16)
            Me.lblSummary.Name = "lblSummary"
            Me.lblSummary.Size = New System.Drawing.Size(610, 22)
            Me.lblSummary.TabIndex = 0
            Me.lblSummary.Text = "実行対象: 0 件"
            Me.lblSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            '
            'btnExecute
            '
            Me.btnExecute.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnExecute.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnExecute.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnExecute.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnExecute.ForeColor = System.Drawing.Color.White
            Me.btnExecute.Location = New System.Drawing.Point(634, 10)
            Me.btnExecute.Name = "btnExecute"
            Me.btnExecute.Size = New System.Drawing.Size(196, 34)
            Me.btnExecute.TabIndex = 1
            Me.btnExecute.Text = "実行（3ルート連動変更）"
            Me.btnExecute.UseVisualStyleBackColor = False
            '
            'btnCancel
            '
            Me.btnCancel.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnCancel.Location = New System.Drawing.Point(838, 10)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(94, 34)
            Me.btnCancel.TabIndex = 2
            Me.btnCancel.Text = "キャンセル"
            Me.btnCancel.UseVisualStyleBackColor = True
            '
            'FolderRenameDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnCancel
            Me.ClientSize = New System.Drawing.Size(944, 518)
            Me.Controls.Add(Me.dgvPlans)
            Me.Controls.Add(Me.pnlBatchBar)
            Me.Controls.Add(Me.pnlOptions)
            Me.Controls.Add(Me.lblBanner)
            Me.Controls.Add(Me.pnlFooter)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(820, 360)
            Me.Name = "FolderRenameDialog"
            Me.ShowInTaskbar = False
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "子・孫フォルダ名変更（名前／キャラ名・3ルート連動）"
            Me.pnlOptions.ResumeLayout(False)
            Me.pnlOptions.PerformLayout()
            Me.pnlBatchBar.ResumeLayout(False)
            CType(Me.dgvPlans, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlFooter.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents toolTip1 As System.Windows.Forms.ToolTip
        Friend WithEvents lblBanner As System.Windows.Forms.Label
        Friend WithEvents pnlOptions As System.Windows.Forms.Panel
        Friend WithEvents lblPattern As System.Windows.Forms.Label
        Friend WithEvents cmbPattern As System.Windows.Forms.ComboBox
        Friend WithEvents lblMultiPerson As System.Windows.Forms.Label
        Friend WithEvents cmbMultiPerson As System.Windows.Forms.ComboBox
        Friend WithEvents chkKeepNumberPrefix As System.Windows.Forms.CheckBox
        Friend WithEvents chkUseEventNameForChild As System.Windows.Forms.CheckBox
        Friend WithEvents btnReapplyAll As System.Windows.Forms.Button
        Friend WithEvents pnlBatchBar As System.Windows.Forms.Panel
        Friend WithEvents btnSelectReady As System.Windows.Forms.Button
        Friend WithEvents btnUnselectAll As System.Windows.Forms.Button
        Friend WithEvents lblEditHint As System.Windows.Forms.Label
        Friend WithEvents dgvPlans As System.Windows.Forms.DataGridView
        Friend WithEvents colSelect As System.Windows.Forms.DataGridViewCheckBoxColumn
        Friend WithEvents colLevel As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents colCurrentRel As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents colProposedLeaf As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents colPersons As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents colRoots As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents colStatus As System.Windows.Forms.DataGridViewTextBoxColumn
        Friend WithEvents pnlFooter As System.Windows.Forms.Panel
        Friend WithEvents lblSummary As System.Windows.Forms.Label
        Friend WithEvents btnExecute As System.Windows.Forms.Button
        Friend WithEvents btnCancel As System.Windows.Forms.Button

    End Class

End Namespace
