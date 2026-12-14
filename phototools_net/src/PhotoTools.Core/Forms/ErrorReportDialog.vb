Option Strict On
Option Explicit On

Imports System
Imports System.Diagnostics
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Forms

    Partial Public Class ErrorReportDialog

        Private ReadOnly _copyPayload As String
        Private ReadOnly _logDir As String

        Public Sub New(title As String,
                       summaryMessage As String,
                       copyPayload As String,
                       Optional debugFilePath As String = "")
            InitializeComponent()
            Me.Text = If(String.IsNullOrWhiteSpace(title), "PhotoTools エラー詳細", title)
            lblHeaderTitle.Text = Me.Text
            lblMessage.Text = If(String.IsNullOrWhiteSpace(summaryMessage), "予期しないエラーが発生しました。", summaryMessage)
            _copyPayload = If(copyPayload, "")
            txtDetails.Text = _copyPayload
            txtDetails.SelectionStart = 0
            txtDetails.SelectionLength = 0

            Dim logPathDisplay As String = If(Not String.IsNullOrWhiteSpace(debugFilePath), debugFilePath, AppLogger.GetErrorLogFilePath())
            lblLogPath.Text = "保存先ログ: " & logPathDisplay
            _logDir = AppLogger.GetLogDirectory()
        End Sub

        Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
            Try
                If Not String.IsNullOrEmpty(_copyPayload) Then
                    Clipboard.SetText(_copyPayload)
                    lblCopyFeedback.Text = "クリップボードにコピーしました。"
                End If
            Catch ex As Exception
                lblCopyFeedback.Text = "コピー失敗: " & ex.Message
            End Try
        End Sub

        Private Sub btnOpenLogDir_Click(sender As Object, e As EventArgs) Handles btnOpenLogDir.Click
            Try
                Dim dirToOpen As String = _logDir
                If String.IsNullOrWhiteSpace(dirToOpen) Then dirToOpen = AppLogger.GetLogDirectory()
                If Not Directory.Exists(dirToOpen) Then Directory.CreateDirectory(dirToOpen)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dirToOpen & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ログフォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Me.Close()
        End Sub

        ''' <summary>
        ''' 例外をログ記録（未記録時）したうえで、コピーボタン付きエラー詳細ダイアログを表示する。
        ''' </summary>
        Public Shared Sub ShowError(owner As IWin32Window,
                                    title As String,
                                    moduleName As String,
                                    ex As Exception,
                                    Optional context As String = "",
                                    Optional alreadyLoggedDebugPath As String = "")
            Try
                Dim dbgPath As String = alreadyLoggedDebugPath
                If String.IsNullOrWhiteSpace(dbgPath) AndAlso ex IsNot Nothing Then
                    dbgPath = AppLogger.WriteError(moduleName, ex, context)
                End If
                Dim summary As String = If(ex IsNot Nothing,
                                           If(String.IsNullOrWhiteSpace(context), ex.Message, context & ": " & ex.Message),
                                           If(String.IsNullOrWhiteSpace(context), "予期しないエラーが発生しました。", context))
                Dim copyText As String = AppLogger.FormatExceptionCopyText(moduleName, ex, context, dbgPath)

                Using dlg As New ErrorReportDialog(title, summary, copyText, dbgPath)
                    If owner Is Nothing Then
                        dlg.StartPosition = FormStartPosition.CenterScreen
                        dlg.ShowDialog()
                    Else
                        dlg.ShowDialog(owner)
                    End If
                End Using
            Catch
                Try
                    MessageBox.Show(AppLogger.FormatExceptionSummary(ex),
                                    If(String.IsNullOrWhiteSpace(title), "PhotoTools エラー", title),
                                    MessageBoxButtons.OK, MessageBoxIcon.Error)
                Catch
                End Try
            End Try
        End Sub

    End Class

End Namespace
