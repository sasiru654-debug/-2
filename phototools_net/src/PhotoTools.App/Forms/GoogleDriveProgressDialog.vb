Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GoogleDriveProgressDialog.vb
'   単一フォルダの Google ドライブ共有リンク取得（rclone link）の進捗・ログ表示および中断制御を行う進捗ダイアログ。
' ============================================================================

Imports System
Imports System.ComponentModel
Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 単一フォルダの Google ドライブ共有リンク取得（rclone）の進捗・ログ表示および中断制御を行う進捗ダイアログ。
    ''' </summary>
    Public Class GoogleDriveProgressDialog
        Inherits Form

        Private ReadOnly _folderPath As String
        Private ReadOnly _cfg As AppConfig
        Private _cts As CancellationTokenSource

        Private ReadOnly _lblStatus As Label
        Private ReadOnly _progressBar As ProgressBar
        Private ReadOnly _txtLog As TextBox
        Private ReadOnly _btnCancelOp As Button

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property LinkResult As GoogleDriveLinkResult = Nothing

        Public Sub New(folderPath As String, cfg As AppConfig)
            _folderPath = If(folderPath, "")
            _cfg = If(cfg, ConfigService.Load())

            Me.Name = "GoogleDriveProgressDialog"
            Me.Text = _cfg.FormatWindowTitle("Google ドライブ共有リンク取得・診断ログ")
            Me.Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Regular)
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.StartPosition = FormStartPosition.CenterParent
            Me.ControlBox = False
            Me.ClientSize = New Size(600, 358)

            _lblStatus = New Label() With {
                .Font = New Font("Yu Gothic UI", 9.5!, FontStyle.Bold),
                .Location = New Point(12, 12),
                .Size = New Size(576, 22),
                .Text = "Google ドライブ共有リンク（rclone）を取得しています..."
            }
            _progressBar = New ProgressBar() With {
                .Location = New Point(12, 38),
                .Size = New Size(576, 18),
                .Style = ProgressBarStyle.Marquee
            }
            _txtLog = New TextBox() With {
                .Name = "txtLog",
                .BackColor = Color.FromArgb(15, 23, 42),
                .ForeColor = Color.WhiteSmoke,
                .Font = New Font("Consolas", 9.0!, FontStyle.Regular),
                .Location = New Point(12, 64),
                .Size = New Size(576, 240),
                .Multiline = True,
                .ReadOnly = True,
                .ScrollBars = ScrollBars.Vertical
            }
            _btnCancelOp = New Button() With {
                .Name = "btnCancelOp",
                .Location = New Point(456, 314),
                .Size = New Size(132, 32),
                .Text = "キャンセル",
                .UseVisualStyleBackColor = True
            }
            AddHandler _btnCancelOp.Click, AddressOf OnCancelClick

            Me.Controls.Add(_lblStatus)
            Me.Controls.Add(_progressBar)
            Me.Controls.Add(_txtLog)
            Me.Controls.Add(_btnCancelOp)

            AddHandler Me.Shown, AddressOf OnDialogShown
            AddHandler Me.FormClosed, AddressOf OnDialogClosed
            UiToolTipService.Attach(Me)
        End Sub

        Private Sub AppendLog(line As String)
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(Of String)(AddressOf AppendLog), line)
                Catch
                End Try
                Return
            End If
            If _txtLog IsNot Nothing AndAlso Not _txtLog.IsDisposed Then
                _txtLog.AppendText(line & ControlChars.CrLf)
            End If
        End Sub

        Private Async Sub OnDialogShown(sender As Object, e As EventArgs)
            _cts = New CancellationTokenSource()
            Try
                LinkResult = Await GoogleDriveRcloneService.GetOrCreateShareLinkAsync(_folderPath, _cfg, AddressOf AppendLog, _cts.Token)
                If LinkResult IsNot Nothing AndAlso LinkResult.Success Then
                    DialogResult = DialogResult.OK
                    Close()
                ElseIf LinkResult IsNot Nothing AndAlso LinkResult.Cancelled Then
                    DialogResult = DialogResult.Cancel
                    Close()
                Else
                    _progressBar.Style = ProgressBarStyle.Blocks
                    _lblStatus.Text = "Google ドライブ共有リンクを取得できませんでした（ログをご確認ください）"
                    _btnCancelOp.Text = "閉じる"
                End If
            Catch ex As OperationCanceledException
                DialogResult = DialogResult.Cancel
                Close()
            Catch ex As Exception
                _progressBar.Style = ProgressBarStyle.Blocks
                AppendLog("[ERROR] " & ex.Message)
                _lblStatus.Text = "エラーが発生しました"
                _btnCancelOp.Text = "閉じる"
            End Try
        End Sub

        Private Sub OnCancelClick(sender As Object, e As EventArgs)
            If _btnCancelOp.Text = "閉じる" Then
                DialogResult = DialogResult.Cancel
                Close()
                Return
            End If
            If _cts IsNot Nothing AndAlso Not _cts.IsCancellationRequested Then
                _lblStatus.Text = "キャンセルしています..."
                _cts.Cancel()
            End If
        End Sub

        Private Sub OnDialogClosed(sender As Object, e As FormClosedEventArgs)
            If _cts IsNot Nothing Then _cts.Dispose()
        End Sub
    End Class

End Namespace
