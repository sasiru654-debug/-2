Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class RelatedFoldersDialog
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
            Me.lvRelated = New System.Windows.Forms.ListView()
            Me.colState = New System.Windows.Forms.ColumnHeader()
            Me.colCostume = New System.Windows.Forms.ColumnHeader()
            Me.colPath = New System.Windows.Forms.ColumnHeader()
            Me.btnSwitch = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.SuspendLayout()
            '
            'lvRelated
            '
            Me.lvRelated.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lvRelated.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.colState, Me.colCostume, Me.colPath})
            Me.lvRelated.FullRowSelect = True
            Me.lvRelated.GridLines = True
            Me.lvRelated.HideSelection = False
            Me.lvRelated.Location = New System.Drawing.Point(12, 12)
            Me.lvRelated.MultiSelect = False
            Me.lvRelated.Name = "lvRelated"
            Me.lvRelated.Size = New System.Drawing.Size(600, 215)
            Me.lvRelated.TabIndex = 0
            Me.lvRelated.UseCompatibleStateImageBehavior = False
            Me.lvRelated.View = System.Windows.Forms.View.Details
            '
            'colState
            '
            Me.colState.Text = "状態"
            Me.colState.Width = 70
            '
            'colCostume
            '
            Me.colCostume.Text = "衣装・キャラ名"
            Me.colCostume.Width = 180
            '
            'colPath
            '
            Me.colPath.Text = "フォルダパス"
            Me.colPath.Width = 340
            '
            'btnSwitch
            '
            Me.btnSwitch.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSwitch.BackColor = System.Drawing.Color.SteelBlue
            Me.btnSwitch.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSwitch.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSwitch.ForeColor = System.Drawing.Color.White
            Me.btnSwitch.Location = New System.Drawing.Point(345, 238)
            Me.btnSwitch.Name = "btnSwitch"
            Me.btnSwitch.Size = New System.Drawing.Size(180, 32)
            Me.btnSwitch.TabIndex = 1
            Me.btnSwitch.Text = "選択したフォルダに切り替える"
            Me.btnSwitch.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.DialogResult = System.Windows.Forms.DialogResult.Cancel
            Me.btnClose.Location = New System.Drawing.Point(532, 238)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(80, 32)
            Me.btnClose.TabIndex = 2
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'RelatedFoldersDialog
            '
            Me.AcceptButton = Me.btnSwitch
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 16.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.CancelButton = Me.btnClose
            Me.ClientSize = New System.Drawing.Size(624, 281)
            Me.Controls.Add(Me.btnClose)
            Me.Controls.Add(Me.btnSwitch)
            Me.Controls.Add(Me.lvRelated)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "RelatedFoldersDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "同一モデルの関連フォルダ一覧（選択して切り替え）"
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents lvRelated As System.Windows.Forms.ListView
        Friend WithEvents colState As System.Windows.Forms.ColumnHeader
        Friend WithEvents colCostume As System.Windows.Forms.ColumnHeader
        Friend WithEvents colPath As System.Windows.Forms.ColumnHeader
        Friend WithEvents btnSwitch As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
