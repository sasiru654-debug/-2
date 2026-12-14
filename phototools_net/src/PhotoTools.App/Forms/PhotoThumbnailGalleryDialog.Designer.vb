Option Strict On
Option Explicit On

Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class PhotoThumbnailGalleryDialog
        Inherits System.Windows.Forms.Form

        Private components As System.ComponentModel.IContainer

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

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.pnlToolbar = New System.Windows.Forms.Panel()
            Me.btnSourceDev = New System.Windows.Forms.Button()
            Me.btnSourceImport = New System.Windows.Forms.Button()
            Me.lblSize = New System.Windows.Forms.Label()
            Me.cmbThumbSize = New System.Windows.Forms.ComboBox()
            Me.btnRefresh = New System.Windows.Forms.Button()
            Me.btnOpenFolder = New System.Windows.Forms.Button()
            Me.pnlStatus = New System.Windows.Forms.Panel()
            Me.lblProgress = New System.Windows.Forms.Label()
            Me.lblFolderPath = New System.Windows.Forms.Label()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlBody = New System.Windows.Forms.Panel()
            Me.lvThumbs = New System.Windows.Forms.ListView()
            Me.lblEmptyState = New System.Windows.Forms.Label()
            Me.pnlToolbar.SuspendLayout()
            Me.pnlStatus.SuspendLayout()
            Me.pnlBody.SuspendLayout()
            Me.SuspendLayout()

            ' pnlToolbar
            Me.pnlToolbar.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlToolbar.Location = New System.Drawing.Point(0, 0)
            Me.pnlToolbar.Name = "pnlToolbar"
            Me.pnlToolbar.Size = New System.Drawing.Size(1064, 50)
            Me.pnlToolbar.TabIndex = 0
            Me.pnlToolbar.Controls.Add(Me.btnSourceDev)
            Me.pnlToolbar.Controls.Add(Me.btnSourceImport)
            Me.pnlToolbar.Controls.Add(Me.lblSize)
            Me.pnlToolbar.Controls.Add(Me.cmbThumbSize)
            Me.pnlToolbar.Controls.Add(Me.btnRefresh)
            Me.pnlToolbar.Controls.Add(Me.btnOpenFolder)

            ' btnSourceDev
            Me.btnSourceDev.BackColor = System.Drawing.Color.FromArgb(15, 118, 110)
            Me.btnSourceDev.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(45, 212, 191)
            Me.btnSourceDev.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSourceDev.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnSourceDev.ForeColor = System.Drawing.Color.White
            Me.btnSourceDev.Location = New System.Drawing.Point(12, 9)
            Me.btnSourceDev.Name = "btnSourceDev"
            Me.btnSourceDev.Size = New System.Drawing.Size(150, 32)
            Me.btnSourceDev.TabIndex = 0
            Me.btnSourceDev.Text = "現像後 (0枚)"
            Me.btnSourceDev.UseVisualStyleBackColor = False

            ' btnSourceImport
            Me.btnSourceImport.BackColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.btnSourceImport.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(100, 116, 139)
            Me.btnSourceImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSourceImport.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnSourceImport.ForeColor = System.Drawing.Color.White
            Me.btnSourceImport.Location = New System.Drawing.Point(168, 9)
            Me.btnSourceImport.Name = "btnSourceImport"
            Me.btnSourceImport.Size = New System.Drawing.Size(150, 32)
            Me.btnSourceImport.TabIndex = 1
            Me.btnSourceImport.Text = "取込元 (0枚)"
            Me.btnSourceImport.UseVisualStyleBackColor = False

            ' lblSize
            Me.lblSize.AutoSize = False
            Me.lblSize.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.lblSize.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225)
            Me.lblSize.Location = New System.Drawing.Point(336, 14)
            Me.lblSize.Name = "lblSize"
            Me.lblSize.Size = New System.Drawing.Size(52, 22)
            Me.lblSize.TabIndex = 2
            Me.lblSize.Text = "サイズ:"
            Me.lblSize.TextAlign = System.Drawing.ContentAlignment.MiddleRight

            ' cmbThumbSize
            Me.cmbThumbSize.BackColor = System.Drawing.Color.FromArgb(30, 41, 59)
            Me.cmbThumbSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbThumbSize.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.cmbThumbSize.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.cmbThumbSize.ForeColor = System.Drawing.Color.White
            Me.cmbThumbSize.Location = New System.Drawing.Point(392, 12)
            Me.cmbThumbSize.Name = "cmbThumbSize"
            Me.cmbThumbSize.Size = New System.Drawing.Size(134, 23)
            Me.cmbThumbSize.TabIndex = 3

            ' btnRefresh
            Me.btnRefresh.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnRefresh.BackColor = System.Drawing.Color.FromArgb(51, 65, 85)
            Me.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRefresh.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnRefresh.ForeColor = System.Drawing.Color.White
            Me.btnRefresh.Location = New System.Drawing.Point(812, 9)
            Me.btnRefresh.Name = "btnRefresh"
            Me.btnRefresh.Size = New System.Drawing.Size(96, 32)
            Me.btnRefresh.TabIndex = 4
            Me.btnRefresh.Text = "↻ 再読込"
            Me.btnRefresh.UseVisualStyleBackColor = False

            ' btnOpenFolder
            Me.btnOpenFolder.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenFolder.BackColor = System.Drawing.Color.FromArgb(30, 64, 175)
            Me.btnOpenFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenFolder.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnOpenFolder.ForeColor = System.Drawing.Color.White
            Me.btnOpenFolder.Location = New System.Drawing.Point(914, 9)
            Me.btnOpenFolder.Name = "btnOpenFolder"
            Me.btnOpenFolder.Size = New System.Drawing.Size(138, 32)
            Me.btnOpenFolder.TabIndex = 5
            Me.btnOpenFolder.Text = "フォルダを開く"
            Me.btnOpenFolder.UseVisualStyleBackColor = False

            ' pnlStatus
            Me.pnlStatus.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.pnlStatus.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlStatus.Location = New System.Drawing.Point(0, 675)
            Me.pnlStatus.Name = "pnlStatus"
            Me.pnlStatus.Size = New System.Drawing.Size(1064, 46)
            Me.pnlStatus.TabIndex = 2
            Me.pnlStatus.Controls.Add(Me.lblProgress)
            Me.pnlStatus.Controls.Add(Me.lblFolderPath)
            Me.pnlStatus.Controls.Add(Me.btnClose)

            ' lblProgress
            Me.lblProgress.AutoSize = False
            Me.lblProgress.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.lblProgress.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240)
            Me.lblProgress.Location = New System.Drawing.Point(14, 12)
            Me.lblProgress.Name = "lblProgress"
            Me.lblProgress.Size = New System.Drawing.Size(340, 22)
            Me.lblProgress.TabIndex = 0
            Me.lblProgress.Text = "読込中..."
            Me.lblProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft

            ' lblFolderPath
            Me.lblFolderPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblFolderPath.AutoEllipsis = True
            Me.lblFolderPath.AutoSize = False
            Me.lblFolderPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lblFolderPath.ForeColor = System.Drawing.Color.FromArgb(148, 163, 184)
            Me.lblFolderPath.Location = New System.Drawing.Point(362, 12)
            Me.lblFolderPath.Name = "lblFolderPath"
            Me.lblFolderPath.Size = New System.Drawing.Size(570, 22)
            Me.lblFolderPath.TabIndex = 1
            Me.lblFolderPath.Text = ""
            Me.lblFolderPath.TextAlign = System.Drawing.ContentAlignment.MiddleRight

            ' btnClose
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.BackColor = System.Drawing.Color.FromArgb(71, 85, 105)
            Me.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnClose.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold)
            Me.btnClose.ForeColor = System.Drawing.Color.White
            Me.btnClose.Location = New System.Drawing.Point(940, 7)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(112, 32)
            Me.btnClose.TabIndex = 2
            Me.btnClose.Text = "閉じる (Esc)"
            Me.btnClose.UseVisualStyleBackColor = False

            ' pnlBody
            Me.pnlBody.BackColor = System.Drawing.Color.FromArgb(11, 17, 32)
            Me.pnlBody.Dock = System.Windows.Forms.DockStyle.Fill
            Me.pnlBody.Location = New System.Drawing.Point(0, 50)
            Me.pnlBody.Name = "pnlBody"
            Me.pnlBody.Padding = New System.Windows.Forms.Padding(10)
            Me.pnlBody.Size = New System.Drawing.Size(1064, 625)
            Me.pnlBody.TabIndex = 1
            Me.pnlBody.Controls.Add(Me.lvThumbs)
            Me.pnlBody.Controls.Add(Me.lblEmptyState)

            ' lvThumbs
            Me.lvThumbs.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lvThumbs.BorderStyle = System.Windows.Forms.BorderStyle.None
            Me.lvThumbs.Cursor = System.Windows.Forms.Cursors.Hand
            Me.lvThumbs.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lvThumbs.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!)
            Me.lvThumbs.ForeColor = System.Drawing.Color.White
            Me.lvThumbs.HideSelection = False
            Me.lvThumbs.Location = New System.Drawing.Point(10, 10)
            Me.lvThumbs.MultiSelect = False
            Me.lvThumbs.Name = "lvThumbs"
            Me.lvThumbs.ShowItemToolTips = True
            Me.lvThumbs.Size = New System.Drawing.Size(1044, 605)
            Me.lvThumbs.TabIndex = 0
            Me.lvThumbs.UseCompatibleStateImageBehavior = False
            Me.lvThumbs.View = System.Windows.Forms.View.LargeIcon

            ' lblEmptyState
            Me.lblEmptyState.BackColor = System.Drawing.Color.FromArgb(15, 23, 42)
            Me.lblEmptyState.Dock = System.Windows.Forms.DockStyle.Fill
            Me.lblEmptyState.Font = New System.Drawing.Font("Yu Gothic UI", 10.5!)
            Me.lblEmptyState.ForeColor = System.Drawing.Color.FromArgb(148, 163, 184)
            Me.lblEmptyState.Location = New System.Drawing.Point(10, 10)
            Me.lblEmptyState.Name = "lblEmptyState"
            Me.lblEmptyState.Size = New System.Drawing.Size(1044, 605)
            Me.lblEmptyState.TabIndex = 1
            Me.lblEmptyState.Text = "画像を検索中..."
            Me.lblEmptyState.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            Me.lblEmptyState.Visible = False

            ' PhotoThumbnailGalleryDialog
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.BackColor = System.Drawing.Color.FromArgb(11, 17, 32)
            Me.ClientSize = New System.Drawing.Size(1064, 721)
            Me.Controls.Add(Me.pnlBody)
            Me.Controls.Add(Me.pnlToolbar)
            Me.Controls.Add(Me.pnlStatus)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.KeyPreview = True
            Me.MinimumSize = New System.Drawing.Size(760, 520)
            Me.Name = "PhotoThumbnailGalleryDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "写真サムネイル一覧"
            Me.pnlToolbar.ResumeLayout(False)
            Me.pnlStatus.ResumeLayout(False)
            Me.pnlBody.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlToolbar As System.Windows.Forms.Panel
        Friend WithEvents btnSourceDev As System.Windows.Forms.Button
        Friend WithEvents btnSourceImport As System.Windows.Forms.Button
        Friend WithEvents lblSize As System.Windows.Forms.Label
        Friend WithEvents cmbThumbSize As System.Windows.Forms.ComboBox
        Friend WithEvents btnRefresh As System.Windows.Forms.Button
        Friend WithEvents btnOpenFolder As System.Windows.Forms.Button
        Friend WithEvents pnlStatus As System.Windows.Forms.Panel
        Friend WithEvents lblProgress As System.Windows.Forms.Label
        Friend WithEvents lblFolderPath As System.Windows.Forms.Label
        Friend WithEvents btnClose As System.Windows.Forms.Button
        Friend WithEvents pnlBody As System.Windows.Forms.Panel
        Friend WithEvents lvThumbs As System.Windows.Forms.ListView
        Friend WithEvents lblEmptyState As System.Windows.Forms.Label

    End Class

End Namespace
