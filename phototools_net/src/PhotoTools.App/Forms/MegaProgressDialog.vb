Option Strict On
Option Explicit On

Imports System
Imports System.ComponentModel
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class MegaProgressDialog

        Private ReadOnly _folderPath As String
        Private ReadOnly _cfg As AppConfig
        Private _cts As CancellationTokenSource

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property ExportResult As MegaExportResult = Nothing

        Public Sub New()
            _folderPath = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        Public Sub New(folderPath As String, cfg As AppConfig)
            _folderPath = If(folderPath, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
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
            If txtLog IsNot Nothing AndAlso Not txtLog.IsDisposed Then
                txtLog.AppendText(line & ControlChars.CrLf)
            End If
        End Sub

        Private Async Sub MegaProgressDialog_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
            _cts = New CancellationTokenSource()
            Using MegaBackgroundQueueService.BeginBusyScope()
                Try
                    ExportResult = Await MegaService.GetOrCreateShareLinkAsync(_folderPath, _cfg, AddressOf AppendLog, _cts.Token, lowPriority:=False)
                    If ExportResult.Success Then
                        DialogResult = DialogResult.OK
                        Close()
                    ElseIf ExportResult.Cancelled Then
                        DialogResult = DialogResult.Cancel
                        Close()
                    Else
                        progressBar.Style = ProgressBarStyle.Blocks
                        lblStatus.Text = "MEGAリンクを取得できませんでした（ログをご確認ください）"
                        btnCancelOp.Text = "閉じる"
                    End If
                Catch ex As OperationCanceledException
                    DialogResult = DialogResult.Cancel
                    Close()
                Catch ex As Exception
                    progressBar.Style = ProgressBarStyle.Blocks
                    AppendLog("[ERROR] " & ex.Message)
                    lblStatus.Text = "エラーが発生しました"
                    btnCancelOp.Text = "閉じる"
                End Try
            End Using
        End Sub

        Private Sub btnCancelOp_Click(sender As Object, e As EventArgs) Handles btnCancelOp.Click
            If btnCancelOp.Text = "閉じる" Then
                DialogResult = DialogResult.Cancel
                Close()
                Return
            End If
            If _cts IsNot Nothing AndAlso Not _cts.IsCancellationRequested Then
                lblStatus.Text = "キャンセルしています..."
                _cts.Cancel()
            End If
        End Sub

        Private Sub MegaProgressDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            If _cts IsNot Nothing Then _cts.Dispose()
        End Sub

    End Class

End Namespace
