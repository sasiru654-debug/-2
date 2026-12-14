Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class CharacterLookupDialog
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
            Me.pnlLeft = New System.Windows.Forms.Panel()
            Me.lblImgList = New System.Windows.Forms.Label()
            Me.lstImages = New System.Windows.Forms.ListBox()
            Me.pnlCenter = New System.Windows.Forms.Panel()
            Me.lblMaskHint = New System.Windows.Forms.Label()
            Me.picPreview = New System.Windows.Forms.PictureBox()
            Me.pnlMaskBar = New System.Windows.Forms.Panel()
            Me.rdoMaskBlack = New System.Windows.Forms.RadioButton()
            Me.rdoMaskMosaic = New System.Windows.Forms.RadioButton()
            Me.btnUndoMask = New System.Windows.Forms.Button()
            Me.btnClearMasks = New System.Windows.Forms.Button()
            Me.pnlRight = New System.Windows.Forms.Panel()
            Me.grpSafety = New System.Windows.Forms.GroupBox()
            Me.lblPrivacySummary = New System.Windows.Forms.Label()
            Me.chkPaidTier = New System.Windows.Forms.CheckBox()
            Me.btnAnalyze = New System.Windows.Forms.Button()
            Me.lblCandidates = New System.Windows.Forms.Label()
            Me.lvCandidates = New System.Windows.Forms.ListView()
            Me.colChar = New System.Windows.Forms.ColumnHeader()
            Me.colSeries = New System.Windows.Forms.ColumnHeader()
            Me.colConf = New System.Windows.Forms.ColumnHeader()
            Me.lblFormat = New System.Windows.Forms.Label()
            Me.cmbFormat = New System.Windows.Forms.ComboBox()
            Me.btnApply = New System.Windows.Forms.Button()
            Me.btnCancel = New System.Windows.Forms.Button()
            Me.pnlLeft.SuspendLayout()
            Me.pnlCenter.SuspendLayout()
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlMaskBar.SuspendLayout()
            Me.pnlRight.SuspendLayout()
            Me.grpSafety.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlLeft
            '
            Me.pnlLeft.Controls.Add(Me.lstImages)
            Me.pnlLeft.Controls.Add(Me.lblImgList)
            Me.pnlLeft.Dock = System.Windows.Forms.DockStyle.Left
            Me.pnlLeft.Location = New System.Drawing.Point(0, 0)
            Me.pnlLeft.Name = "pnlLeft"
            Me.pnlLeft.Padding = New System.Windows.Forms.Padding(8)
            Me.pnlLeft.Size = New System.Drawing.Size(210, 620)
            Me.pnlLeft.TabIndex = 0
            '
            'lblImgList
            '
            Me.lblImgList.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblImgList.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblImgList.Location = New System.Drawing.Point(8, 8)
            Me.lblImgList.Name = "lblImgList"
            Me.lblImgList.Size = New System.Drawing.Size(194, 22)
            Me.lblImgList.TabIndex = 0
            Me.lblImgList.Text = "1. フォルダ内の写真"
            '
            'lstImages
            '
            Me.lstImages.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lstImages.FormattingEnabled = True
            Me.lstImages.ItemHeight = 15
            Me.lstImages.Location = New System.Drawing.Point(8, 30)
            Me.lstImages.Name = "lstImages"
            Me.lstImages.Size = New System.Drawing.Size(194, 582)
            Me.lstImages.TabIndex = 1
            '
            'pnlCenter
            '
            Me.pnlCenter.Controls.Add(Me.picPreview)
            Me.pnlCenter.Controls.Add(Me.pnlMaskBar)
            Me.pnlCenter.Controls.Add(Me.lblMaskHint)
            Me.pnlCenter.Dock = System.Windows.Forms.DockStyle.Fill
            Me.pnlCenter.Location = New System.Drawing.Point(210, 0)
            Me.pnlCenter.Name = "pnlCenter"
            Me.pnlCenter.Padding = New System.Windows.Forms.Padding(8)
            Me.pnlCenter.Size = New System.Drawing.Size(440, 620)
            Me.pnlCenter.TabIndex = 1
            '
            'lblMaskHint
            '
            Me.lblMaskHint.Dock = System.Windows.Forms.DockStyle.Top
            Me.lblMaskHint.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblMaskHint.Location = New System.Drawing.Point(8, 8)
            Me.lblMaskHint.Name = "lblMaskHint"
            Me.lblMaskHint.Size = New System.Drawing.Size(424, 24)
            Me.lblMaskHint.TabIndex = 0
            Me.lblMaskHint.Text = "2. マウスドラッグで顔・背景をマスク（Exif除去＆縮小後に送信）"
            '
            'picPreview
            '
            Me.picPreview.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(41, Byte), Integer), CType(CType(59, Byte), Integer))
            Me.picPreview.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
            Me.picPreview.Cursor = System.Windows.Forms.Cursors.Cross
            Me.picPreview.Dock = System.Windows.Forms.DockStyle.Fill
            Me.picPreview.Location = New System.Drawing.Point(8, 32)
            Me.picPreview.Name = "picPreview"
            Me.picPreview.Size = New System.Drawing.Size(424, 536)
            Me.picPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom
            Me.picPreview.TabIndex = 1
            Me.picPreview.TabStop = False
            '
            'pnlMaskBar
            '
            Me.pnlMaskBar.Controls.Add(Me.btnClearMasks)
            Me.pnlMaskBar.Controls.Add(Me.btnUndoMask)
            Me.pnlMaskBar.Controls.Add(Me.rdoMaskMosaic)
            Me.pnlMaskBar.Controls.Add(Me.rdoMaskBlack)
            Me.pnlMaskBar.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlMaskBar.Location = New System.Drawing.Point(8, 568)
            Me.pnlMaskBar.Name = "pnlMaskBar"
            Me.pnlMaskBar.Size = New System.Drawing.Size(424, 44)
            Me.pnlMaskBar.TabIndex = 2
            '
            'rdoMaskBlack
            '
            Me.rdoMaskBlack.AutoSize = True
            Me.rdoMaskBlack.Checked = True
            Me.rdoMaskBlack.Location = New System.Drawing.Point(6, 12)
            Me.rdoMaskBlack.Name = "rdoMaskBlack"
            Me.rdoMaskBlack.Size = New System.Drawing.Size(68, 19)
            Me.rdoMaskBlack.TabIndex = 0
            Me.rdoMaskBlack.TabStop = True
            Me.rdoMaskBlack.Text = "黒塗り"
            Me.rdoMaskBlack.UseVisualStyleBackColor = True
            '
            'rdoMaskMosaic
            '
            Me.rdoMaskMosaic.AutoSize = True
            Me.rdoMaskMosaic.Location = New System.Drawing.Point(82, 12)
            Me.rdoMaskMosaic.Name = "rdoMaskMosaic"
            Me.rdoMaskMosaic.Size = New System.Drawing.Size(74, 19)
            Me.rdoMaskMosaic.TabIndex = 1
            Me.rdoMaskMosaic.Text = "モザイク"
            Me.rdoMaskMosaic.UseVisualStyleBackColor = True
            '
            'btnUndoMask
            '
            Me.btnUndoMask.Location = New System.Drawing.Point(170, 8)
            Me.btnUndoMask.Name = "btnUndoMask"
            Me.btnUndoMask.Size = New System.Drawing.Size(114, 28)
            Me.btnUndoMask.TabIndex = 2
            Me.btnUndoMask.Text = "1つ元に戻す"
            Me.btnUndoMask.UseVisualStyleBackColor = True
            '
            'btnClearMasks
            '
            Me.btnClearMasks.Location = New System.Drawing.Point(292, 8)
            Me.btnClearMasks.Name = "btnClearMasks"
            Me.btnClearMasks.Size = New System.Drawing.Size(124, 28)
            Me.btnClearMasks.TabIndex = 3
            Me.btnClearMasks.Text = "マスク全解除"
            Me.btnClearMasks.UseVisualStyleBackColor = True
            '
            'pnlRight
            '
            Me.pnlRight.Controls.Add(Me.btnCancel)
            Me.pnlRight.Controls.Add(Me.btnApply)
            Me.pnlRight.Controls.Add(Me.cmbFormat)
            Me.pnlRight.Controls.Add(Me.lblFormat)
            Me.pnlRight.Controls.Add(Me.lvCandidates)
            Me.pnlRight.Controls.Add(Me.lblCandidates)
            Me.pnlRight.Controls.Add(Me.grpSafety)
            Me.pnlRight.Dock = System.Windows.Forms.DockStyle.Right
            Me.pnlRight.Location = New System.Drawing.Point(650, 0)
            Me.pnlRight.Name = "pnlRight"
            Me.pnlRight.Padding = New System.Windows.Forms.Padding(8)
            Me.pnlRight.Size = New System.Drawing.Size(340, 620)
            Me.pnlRight.TabIndex = 2
            '
            'grpSafety
            '
            Me.grpSafety.Controls.Add(Me.btnAnalyze)
            Me.grpSafety.Controls.Add(Me.chkPaidTier)
            Me.grpSafety.Controls.Add(Me.lblPrivacySummary)
            Me.grpSafety.Location = New System.Drawing.Point(8, 10)
            Me.grpSafety.Name = "grpSafety"
            Me.grpSafety.Size = New System.Drawing.Size(324, 174)
            Me.grpSafety.TabIndex = 0
            Me.grpSafety.TabStop = False
            Me.grpSafety.Text = "3. 6層漏洩対策・送信実行"
            '
            'lblPrivacySummary
            '
            Me.lblPrivacySummary.ForeColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.lblPrivacySummary.Location = New System.Drawing.Point(10, 22)
            Me.lblPrivacySummary.Name = "lblPrivacySummary"
            Me.lblPrivacySummary.Size = New System.Drawing.Size(304, 64)
            Me.lblPrivacySummary.TabIndex = 0
            Me.lblPrivacySummary.Text = "・メモリ上のみでExif完全除去＆長辺640px縮小（一時ファイル非生成）" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・モデル名/X/日付/ファイル名等の個人情報は一切送信しません"
            '
            'chkPaidTier
            '
            Me.chkPaidTier.Location = New System.Drawing.Point(10, 92)
            Me.chkPaidTier.Name = "chkPaidTier"
            Me.chkPaidTier.Size = New System.Drawing.Size(304, 34)
            Me.chkPaidTier.TabIndex = 1
            Me.chkPaidTier.Text = "有料枠API（学習不使用）であることを確認しました"
            Me.chkPaidTier.UseVisualStyleBackColor = True
            '
            'btnAnalyze
            '
            Me.btnAnalyze.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnAnalyze.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnAnalyze.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnAnalyze.ForeColor = System.Drawing.Color.White
            Me.btnAnalyze.Location = New System.Drawing.Point(10, 130)
            Me.btnAnalyze.Name = "btnAnalyze"
            Me.btnAnalyze.Size = New System.Drawing.Size(304, 34)
            Me.btnAnalyze.TabIndex = 2
            Me.btnAnalyze.Text = "AIでキャラ名候補を調べる"
            Me.btnAnalyze.UseVisualStyleBackColor = False
            '
            'lblCandidates
            '
            Me.lblCandidates.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblCandidates.Location = New System.Drawing.Point(8, 194)
            Me.lblCandidates.Name = "lblCandidates"
            Me.lblCandidates.Size = New System.Drawing.Size(324, 20)
            Me.lblCandidates.TabIndex = 1
            Me.lblCandidates.Text = "4. 判定候補（選択して反映）"
            '
            'lvCandidates
            '
            Me.lvCandidates.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colChar, Me.colSeries, Me.colConf})
            Me.lvCandidates.FullRowSelect = True
            Me.lvCandidates.GridLines = True
            Me.lvCandidates.Location = New System.Drawing.Point(8, 218)
            Me.lvCandidates.Name = "lvCandidates"
            Me.lvCandidates.Size = New System.Drawing.Size(324, 294)
            Me.lvCandidates.TabIndex = 2
            Me.lvCandidates.UseCompatibleStateImageBehavior = False
            Me.lvCandidates.View = System.Windows.Forms.View.Details
            '
            'colChar
            '
            Me.colChar.Text = "キャラ名"
            Me.colChar.Width = 130
            '
            'colSeries
            '
            Me.colSeries.Text = "作品名"
            Me.colSeries.Width = 130
            '
            'colConf
            '
            Me.colConf.Text = "確度"
            Me.colConf.Width = 54
            '
            'lblFormat
            '
            Me.lblFormat.Location = New System.Drawing.Point(8, 522)
            Me.lblFormat.Name = "lblFormat"
            Me.lblFormat.Size = New System.Drawing.Size(80, 20)
            Me.lblFormat.TabIndex = 3
            Me.lblFormat.Text = "反映書式:"
            '
            'cmbFormat
            '
            Me.cmbFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbFormat.Items.AddRange(New Object() {"キャラ名（作品名）", "キャラ名のみ", "作品名 / キャラ名"})
            Me.cmbFormat.Location = New System.Drawing.Point(92, 519)
            Me.cmbFormat.Name = "cmbFormat"
            Me.cmbFormat.Size = New System.Drawing.Size(240, 23)
            Me.cmbFormat.TabIndex = 4
            '
            'btnApply
            '
            Me.btnApply.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnApply.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnApply.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnApply.ForeColor = System.Drawing.Color.White
            Me.btnApply.Location = New System.Drawing.Point(8, 566)
            Me.btnApply.Name = "btnApply"
            Me.btnApply.Size = New System.Drawing.Size(214, 36)
            Me.btnApply.TabIndex = 5
            Me.btnApply.Text = "選択候補を衣装・キャラ欄へ反映"
            Me.btnApply.UseVisualStyleBackColor = False
            '
            'btnCancel
            '
            Me.btnCancel.Location = New System.Drawing.Point(230, 566)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(102, 36)
            Me.btnCancel.TabIndex = 6
            Me.btnCancel.Text = "キャンセル"
            Me.btnCancel.UseVisualStyleBackColor = True
            '
            'CharacterLookupDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(990, 620)
            Me.Controls.Add(Me.pnlCenter)
            Me.Controls.Add(Me.pnlRight)
            Me.Controls.Add(Me.pnlLeft)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.Name = "CharacterLookupDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "写真からキャラ検索（6層漏洩対策・AI判定）"
            Me.pnlLeft.ResumeLayout(False)
            Me.pnlCenter.ResumeLayout(False)
            CType(Me.picPreview, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlMaskBar.ResumeLayout(False)
            Me.pnlMaskBar.PerformLayout()
            Me.pnlRight.ResumeLayout(False)
            Me.grpSafety.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlLeft As System.Windows.Forms.Panel
        Friend WithEvents lblImgList As System.Windows.Forms.Label
        Friend WithEvents lstImages As System.Windows.Forms.ListBox
        Friend WithEvents pnlCenter As System.Windows.Forms.Panel
        Friend WithEvents lblMaskHint As System.Windows.Forms.Label
        Friend WithEvents picPreview As System.Windows.Forms.PictureBox
        Friend WithEvents pnlMaskBar As System.Windows.Forms.Panel
        Friend WithEvents rdoMaskBlack As System.Windows.Forms.RadioButton
        Friend WithEvents rdoMaskMosaic As System.Windows.Forms.RadioButton
        Friend WithEvents btnUndoMask As System.Windows.Forms.Button
        Friend WithEvents btnClearMasks As System.Windows.Forms.Button
        Friend WithEvents pnlRight As System.Windows.Forms.Panel
        Friend WithEvents grpSafety As System.Windows.Forms.GroupBox
        Friend WithEvents lblPrivacySummary As System.Windows.Forms.Label
        Friend WithEvents chkPaidTier As System.Windows.Forms.CheckBox
        Friend WithEvents btnAnalyze As System.Windows.Forms.Button
        Friend WithEvents lblCandidates As System.Windows.Forms.Label
        Friend WithEvents lvCandidates As System.Windows.Forms.ListView
        Friend WithEvents colChar As System.Windows.Forms.ColumnHeader
        Friend WithEvents colSeries As System.Windows.Forms.ColumnHeader
        Friend WithEvents colConf As System.Windows.Forms.ColumnHeader
        Friend WithEvents lblFormat As System.Windows.Forms.Label
        Friend WithEvents cmbFormat As System.Windows.Forms.ComboBox
        Friend WithEvents btnApply As System.Windows.Forms.Button
        Friend WithEvents btnCancel As System.Windows.Forms.Button

    End Class

End Namespace
