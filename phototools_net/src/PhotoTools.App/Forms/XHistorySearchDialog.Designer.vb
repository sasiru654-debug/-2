Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class XHistorySearchDialog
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
            Me.lblSearch = New System.Windows.Forms.Label()
            Me.txtQuery = New System.Windows.Forms.TextBox()
            Me.chkSameDate = New System.Windows.Forms.CheckBox()
            Me.lvHistory = New System.Windows.Forms.ListView()
            Me.colName = New System.Windows.Forms.ColumnHeader()
            Me.colAccount = New System.Windows.Forms.ColumnHeader()
            Me.colDate = New System.Windows.Forms.ColumnHeader()
            Me.colUpdated = New System.Windows.Forms.ColumnHeader()
            Me.lblCount = New System.Windows.Forms.Label()
            Me.btnSelect = New System.Windows.Forms.Button()
            Me.btnCancel = New System.Windows.Forms.Button()
            Me.SuspendLayout()
            '
            'lblSearch
            '
            Me.lblSearch.Location = New System.Drawing.Point(12, 15)
            Me.lblSearch.Name = "lblSearch"
            Me.lblSearch.Size = New System.Drawing.Size(45, 22)
            Me.lblSearch.TabIndex = 0
            Me.lblSearch.Text = "検索:"
            '
            'txtQuery
            '
            Me.txtQuery.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtQuery.Location = New System.Drawing.Point(60, 12)
            Me.txtQuery.Name = "txtQuery"
            Me.txtQuery.Size = New System.Drawing.Size(294, 24)
            Me.txtQuery.TabIndex = 1
            '
            'chkSameDate
            '
            Me.chkSameDate.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.chkSameDate.AutoSize = True
            Me.chkSameDate.Location = New System.Drawing.Point(366, 14)
            Me.chkSameDate.Name = "chkSameDate"
            Me.chkSameDate.Size = New System.Drawing.Size(185, 20)
            Me.chkSameDate.TabIndex = 2
            Me.chkSameDate.Text = "同日のみ絞り込み"
            Me.chkSameDate.UseVisualStyleBackColor = True
            '
            'lvHistory
            '
            Me.lvHistory.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lvHistory.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colName, Me.colAccount, Me.colDate, Me.colUpdated})
            Me.lvHistory.FullRowSelect = True
            Me.lvHistory.GridLines = True
            Me.lvHistory.HideSelection = False
            Me.lvHistory.Location = New System.Drawing.Point(12, 46)
            Me.lvHistory.MultiSelect = False
            Me.lvHistory.Name = "lvHistory"
            Me.lvHistory.Size = New System.Drawing.Size(576, 304)
            Me.lvHistory.TabIndex = 3
            Me.lvHistory.UseCompatibleStateImageBehavior = False
            Me.lvHistory.View = System.Windows.Forms.View.Details
            '
            'colName
            '
            Me.colName.Text = "名前"
            Me.colName.Width = 180
            '
            'colAccount
            '
            Me.colAccount.Text = "Xアカウント"
            Me.colAccount.Width = 155
            '
            'colDate
            '
            Me.colDate.Text = "撮影日"
            Me.colDate.Width = 105
            '
            'colUpdated
            '
            Me.colUpdated.Text = "更新日時"
            Me.colUpdated.Width = 128
            '
            'lblCount
            '
            Me.lblCount.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
            Me.lblCount.ForeColor = System.Drawing.Color.DimGray
            Me.lblCount.Location = New System.Drawing.Point(12, 368)
            Me.lblCount.Name = "lblCount"
            Me.lblCount.Size = New System.Drawing.Size(300, 22)
            Me.lblCount.TabIndex = 4
            Me.lblCount.Text = "表示件数: 0 件 / 全 0 件"
            '
            'btnSelect
            '
            Me.btnSelect.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSelect.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnSelect.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSelect.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSelect.ForeColor = System.Drawing.Color.White
            Me.btnSelect.Location = New System.Drawing.Point(378, 360)
            Me.btnSelect.Name = "btnSelect"
            Me.btnSelect.Size = New System.Drawing.Size(120, 32)
            Me.btnSelect.TabIndex = 5
            Me.btnSelect.Text = "選択して反映"
            Me.btnSelect.UseVisualStyleBackColor = False
            '
            'btnCancel
            '
            Me.btnCancel.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnCancel.Location = New System.Drawing.Point(506, 360)
            Me.btnCancel.Name = "btnCancel"
            Me.btnCancel.Size = New System.Drawing.Size(82, 32)
            Me.btnCancel.TabIndex = 6
            Me.btnCancel.Text = "キャンセル"
            Me.btnCancel.UseVisualStyleBackColor = True
            '
            'XHistorySearchDialog
            '
            Me.AcceptButton = Me.btnSelect
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 16.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnCancel
            Me.ClientSize = New System.Drawing.Size(600, 404)
            Me.Controls.Add(Me.btnCancel)
            Me.Controls.Add(Me.btnSelect)
            Me.Controls.Add(Me.lblCount)
            Me.Controls.Add(Me.lvHistory)
            Me.Controls.Add(Me.chkSameDate)
            Me.Controls.Add(Me.txtQuery)
            Me.Controls.Add(Me.lblSearch)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "XHistorySearchDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "Xアカウント履歴検索"
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents lblSearch As System.Windows.Forms.Label
        Friend WithEvents txtQuery As System.Windows.Forms.TextBox
        Friend WithEvents chkSameDate As System.Windows.Forms.CheckBox
        Friend WithEvents lvHistory As System.Windows.Forms.ListView
        Friend WithEvents colName As System.Windows.Forms.ColumnHeader
        Friend WithEvents colAccount As System.Windows.Forms.ColumnHeader
        Friend WithEvents colDate As System.Windows.Forms.ColumnHeader
        Friend WithEvents colUpdated As System.Windows.Forms.ColumnHeader
        Friend WithEvents lblCount As System.Windows.Forms.Label
        Friend WithEvents btnSelect As System.Windows.Forms.Button
        Friend WithEvents btnCancel As System.Windows.Forms.Button

    End Class

End Namespace
