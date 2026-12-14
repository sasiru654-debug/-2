Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class MegaProgressDialog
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
            Me.lblStatus = New System.Windows.Forms.Label()
            Me.progressBar = New System.Windows.Forms.ProgressBar()
            Me.txtLog = New System.Windows.Forms.TextBox()
            Me.btnCancelOp = New System.Windows.Forms.Button()
            Me.SuspendLayout()
            '
            'lblStatus
            '
            Me.lblStatus.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblStatus.Location = New System.Drawing.Point(12, 12)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(576, 22)
            Me.lblStatus.TabIndex = 0
            Me.lblStatus.Text = "MEGA 共有リンクを取得しています..."
            '
            'progressBar
            '
            Me.progressBar.Location = New System.Drawing.Point(12, 38)
            Me.progressBar.Name = "progressBar"
            Me.progressBar.Size = New System.Drawing.Size(576, 18)
            Me.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Marquee
            Me.progressBar.TabIndex = 1
            '
            'txtLog
            '
            Me.txtLog.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(23, Byte), Integer), CType(CType(42, Byte), Integer))
            Me.txtLog.Font = New System.Drawing.Font("Consolas", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.txtLog.ForeColor = System.Drawing.Color.WhiteSmoke
            Me.txtLog.Location = New System.Drawing.Point(12, 64)
            Me.txtLog.Multiline = True
            Me.txtLog.Name = "txtLog"
            Me.txtLog.ReadOnly = True
            Me.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtLog.Size = New System.Drawing.Size(576, 240)
            Me.txtLog.TabIndex = 2
            '
            'btnCancelOp
            '
            Me.btnCancelOp.Location = New System.Drawing.Point(456, 314)
            Me.btnCancelOp.Name = "btnCancelOp"
            Me.btnCancelOp.Size = New System.Drawing.Size(132, 32)
            Me.btnCancelOp.TabIndex = 3
            Me.btnCancelOp.Text = "キャンセル"
            Me.btnCancelOp.UseVisualStyleBackColor = True
            '
            'MegaProgressDialog
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(600, 358)
            Me.ControlBox = False
            Me.Controls.Add(Me.btnCancelOp)
            Me.Controls.Add(Me.txtLog)
            Me.Controls.Add(Me.progressBar)
            Me.Controls.Add(Me.lblStatus)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.Name = "MegaProgressDialog"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "MEGA リンク取得・診断ログ"
            Me.ResumeLayout(False)
            Me.PerformLayout()
        End Sub

        Friend WithEvents lblStatus As System.Windows.Forms.Label
        Friend WithEvents progressBar As System.Windows.Forms.ProgressBar
        Friend WithEvents txtLog As System.Windows.Forms.TextBox
        Friend WithEvents btnCancelOp As System.Windows.Forms.Button

    End Class

End Namespace
