Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class Step4CompareDialog
        Inherits System.Windows.Forms.Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Try
                If disposing Then
                    If tvCompare IsNot Nothing AndAlso Not tvCompare.IsDisposed Then
                        For Each n As System.Windows.Forms.TreeNode In tvCompare.Nodes
                            n.NodeFont = Nothing
                        Next
                    End If
                    If components IsNot Nothing Then
                        components.Dispose()
                    End If
                End If
            Finally
                MyBase.Dispose(disposing)
                If disposing AndAlso _folderBoldFont IsNot Nothing Then
                    _folderBoldFont.Dispose()
                    _folderBoldFont = Nothing
                End If
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.pnlTop = New System.Windows.Forms.Panel()
            Me.lblSummary = New System.Windows.Forms.Label()
            Me.lblImpPath = New System.Windows.Forms.Label()
            Me.lblDevPath = New System.Windows.Forms.Label()
            Me.btnOpenImp = New System.Windows.Forms.Button()
            Me.btnOpenDev = New System.Windows.Forms.Button()
            Me.btnOpenBoth = New System.Windows.Forms.Button()
            Me.btnRescan = New System.Windows.Forms.Button()
            Me.tvCompare = New System.Windows.Forms.TreeView()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.btnSelectAll = New System.Windows.Forms.Button()
            Me.btnUnselectAll = New System.Windows.Forms.Button()
            Me.btnDeleteChecked = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()
            Me.pnlTop.SuspendLayout()
            Me.pnlBottom.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlTop
            '
            Me.pnlTop.BackColor = System.Drawing.Color.FromArgb(CType(CType(246, Byte), Integer), CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer))
            Me.pnlTop.Controls.Add(Me.btnRescan)
            Me.pnlTop.Controls.Add(Me.btnOpenBoth)
            Me.pnlTop.Controls.Add(Me.btnOpenDev)
            Me.pnlTop.Controls.Add(Me.btnOpenImp)
            Me.pnlTop.Controls.Add(Me.lblDevPath)
            Me.pnlTop.Controls.Add(Me.lblImpPath)
            Me.pnlTop.Controls.Add(Me.lblSummary)
            Me.pnlTop.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlTop.Location = New System.Drawing.Point(0, 0)
            Me.pnlTop.Name = "pnlTop"
            Me.pnlTop.Size = New System.Drawing.Size(980, 102)
            Me.pnlTop.TabIndex = 0
            '
            'lblSummary
            '
            Me.lblSummary.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblSummary.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblSummary.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.lblSummary.Location = New System.Drawing.Point(14, 10)
            Me.lblSummary.Name = "lblSummary"
            Me.lblSummary.Size = New System.Drawing.Size(690, 24)
            Me.lblSummary.TabIndex = 0
            Me.lblSummary.Text = "全体集計 ➔ 現像側: 0件 / 取込元: 0件 / 重複(削除対象): 0件"
            '
            'lblImpPath
            '
            Me.lblImpPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblImpPath.AutoEllipsis = True
            Me.lblImpPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblImpPath.Location = New System.Drawing.Point(14, 41)
            Me.lblImpPath.Name = "lblImpPath"
            Me.lblImpPath.Size = New System.Drawing.Size(690, 20)
            Me.lblImpPath.TabIndex = 1
            Me.lblImpPath.Text = "取込元フォルダ："
            '
            'lblDevPath
            '
            Me.lblDevPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblDevPath.AutoEllipsis = True
            Me.lblDevPath.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.lblDevPath.Location = New System.Drawing.Point(14, 69)
            Me.lblDevPath.Name = "lblDevPath"
            Me.lblDevPath.Size = New System.Drawing.Size(690, 20)
            Me.lblDevPath.TabIndex = 2
            Me.lblDevPath.Text = "現像側フォルダ："
            '
            'btnOpenImp
            '
            Me.btnOpenImp.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenImp.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenImp.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenImp.Location = New System.Drawing.Point(716, 36)
            Me.btnOpenImp.Name = "btnOpenImp"
            Me.btnOpenImp.Size = New System.Drawing.Size(120, 26)
            Me.btnOpenImp.TabIndex = 3
            Me.btnOpenImp.Text = "取込元を開く"
            Me.btnOpenImp.UseVisualStyleBackColor = True
            '
            'btnOpenDev
            '
            Me.btnOpenDev.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenDev.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenDev.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenDev.Location = New System.Drawing.Point(716, 66)
            Me.btnOpenDev.Name = "btnOpenDev"
            Me.btnOpenDev.Size = New System.Drawing.Size(120, 26)
            Me.btnOpenDev.TabIndex = 4
            Me.btnOpenDev.Text = "現像側を開く"
            Me.btnOpenDev.UseVisualStyleBackColor = True
            '
            'btnOpenBoth
            '
            Me.btnOpenBoth.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenBoth.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnOpenBoth.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenBoth.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenBoth.ForeColor = System.Drawing.Color.White
            Me.btnOpenBoth.Location = New System.Drawing.Point(842, 36)
            Me.btnOpenBoth.Name = "btnOpenBoth"
            Me.btnOpenBoth.Size = New System.Drawing.Size(124, 56)
            Me.btnOpenBoth.TabIndex = 5
            Me.btnOpenBoth.Text = "両フォルダを開く"
            Me.btnOpenBoth.UseVisualStyleBackColor = False
            '
            'btnRescan
            '
            Me.btnRescan.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnRescan.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRescan.Font = New System.Drawing.Font("Yu Gothic UI", 8.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.btnRescan.Location = New System.Drawing.Point(842, 6)
            Me.btnRescan.Name = "btnRescan"
            Me.btnRescan.Size = New System.Drawing.Size(124, 24)
            Me.btnRescan.TabIndex = 6
            Me.btnRescan.Text = "再比較"
            Me.btnRescan.UseVisualStyleBackColor = True
            '
            'tvCompare
            '
            Me.tvCompare.BackColor = System.Drawing.Color.White
            Me.tvCompare.CheckBoxes = True
            Me.tvCompare.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tvCompare.FullRowSelect = True
            Me.tvCompare.HideSelection = False
            Me.tvCompare.Location = New System.Drawing.Point(0, 102)
            Me.tvCompare.Name = "tvCompare"
            Me.tvCompare.ShowLines = True
            Me.tvCompare.ShowPlusMinus = True
            Me.tvCompare.ShowRootLines = True
            Me.tvCompare.Size = New System.Drawing.Size(980, 482)
            Me.tvCompare.TabIndex = 1
            '
            'pnlBottom
            '
            Me.pnlBottom.BackColor = System.Drawing.Color.FromArgb(CType(CType(246, Byte), Integer), CType(CType(248, Byte), Integer), CType(CType(250, Byte), Integer))
            Me.pnlBottom.Controls.Add(Me.btnClose)
            Me.pnlBottom.Controls.Add(Me.btnDeleteChecked)
            Me.pnlBottom.Controls.Add(Me.btnUnselectAll)
            Me.pnlBottom.Controls.Add(Me.btnSelectAll)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 584)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(980, 56)
            Me.pnlBottom.TabIndex = 2
            '
            'btnSelectAll
            '
            Me.btnSelectAll.Location = New System.Drawing.Point(14, 12)
            Me.btnSelectAll.Name = "btnSelectAll"
            Me.btnSelectAll.Size = New System.Drawing.Size(96, 34)
            Me.btnSelectAll.TabIndex = 0
            Me.btnSelectAll.Text = "全選択"
            Me.btnSelectAll.UseVisualStyleBackColor = True
            '
            'btnUnselectAll
            '
            Me.btnUnselectAll.Location = New System.Drawing.Point(118, 12)
            Me.btnUnselectAll.Name = "btnUnselectAll"
            Me.btnUnselectAll.Size = New System.Drawing.Size(96, 34)
            Me.btnUnselectAll.TabIndex = 1
            Me.btnUnselectAll.Text = "全解除"
            Me.btnUnselectAll.UseVisualStyleBackColor = True
            '
            'btnDeleteChecked
            '
            Me.btnDeleteChecked.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnDeleteChecked.BackColor = System.Drawing.Color.FromArgb(CType(CType(185, Byte), Integer), CType(CType(28, Byte), Integer), CType(CType(28, Byte), Integer))
            Me.btnDeleteChecked.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnDeleteChecked.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnDeleteChecked.ForeColor = System.Drawing.Color.White
            Me.btnDeleteChecked.Location = New System.Drawing.Point(552, 10)
            Me.btnDeleteChecked.Name = "btnDeleteChecked"
            Me.btnDeleteChecked.Size = New System.Drawing.Size(304, 38)
            Me.btnDeleteChecked.TabIndex = 2
            Me.btnDeleteChecked.Text = "チェックした重複取込ファイル (0 件) を削除"
            Me.btnDeleteChecked.UseVisualStyleBackColor = False
            '
            'btnClose
            '
            Me.btnClose.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnClose.Location = New System.Drawing.Point(866, 10)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(100, 38)
            Me.btnClose.TabIndex = 3
            Me.btnClose.Text = "閉じる"
            Me.btnClose.UseVisualStyleBackColor = True
            '
            'Step4CompareDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(980, 640)
            Me.Controls.Add(Me.tvCompare)
            Me.Controls.Add(Me.pnlBottom)
            Me.Controls.Add(Me.pnlTop)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(780, 500)
            Me.Name = "Step4CompareDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "Step 5: フォルダ別ファイル比較・統合リスト (現像側 vs 取込元) ＆ 現像済み取込ファイルの削除"
            Me.pnlTop.ResumeLayout(False)
            Me.pnlBottom.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlTop As System.Windows.Forms.Panel
        Friend WithEvents lblSummary As System.Windows.Forms.Label
        Friend WithEvents lblImpPath As System.Windows.Forms.Label
        Friend WithEvents lblDevPath As System.Windows.Forms.Label
        Friend WithEvents btnOpenImp As System.Windows.Forms.Button
        Friend WithEvents btnOpenDev As System.Windows.Forms.Button
        Friend WithEvents btnOpenBoth As System.Windows.Forms.Button
        Friend WithEvents btnRescan As System.Windows.Forms.Button
        Friend WithEvents tvCompare As System.Windows.Forms.TreeView
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents btnSelectAll As System.Windows.Forms.Button
        Friend WithEvents btnUnselectAll As System.Windows.Forms.Button
        Friend WithEvents btnDeleteChecked As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button

    End Class

End Namespace
