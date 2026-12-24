Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 MegaProgressDialog.vb
'   単一フォルダの MEGA 共有リンク取得進捗・ログ表示および中断制御を行う進捗ダイアログ。
' ============================================================================

Imports System
Imports System.ComponentModel
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 単一フォルダの MEGA 共有リンク取得進捗・ログ表示および中断制御を行う進捗ダイアログ。
    ''' </summary>
    Public Class MegaProgressDialog

        Private ReadOnly _folderPath As String
        Private ReadOnly _cfg As AppConfig
        Private _cts As CancellationTokenSource

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property ExportResult As MegaExportResult = Nothing

        ''' <summary>
        ''' MegaProgressDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _folderPath = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' MegaProgressDialog のインスタンスを初期化する（引数: folderPath、cfg）。
        ''' </summary>
        Public Sub New(folderPath As String, cfg As AppConfig)
            _folderPath = If(folderPath, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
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

        ''' <summary>
        ''' MegaProgressDialog 画面の初回表示完了時に後続の初期処理を実行する。
        ''' </summary>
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

        ''' <summary>
        ''' Cancel・Op（btnCancelOp）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' MegaProgressDialog 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub MegaProgressDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            If _cts IsNot Nothing Then _cts.Dispose()
        End Sub

    End Class

End Namespace
