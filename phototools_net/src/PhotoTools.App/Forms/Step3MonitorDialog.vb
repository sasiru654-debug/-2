Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class Step3MonitorDialog

        Private ReadOnly _devDateFolder As String
        Private ReadOnly _rawDateFolder As String
        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _fileCache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Private _isSweeping As Boolean = False
        Private _totalMovedToDev As Integer = 0
        Private _totalMoved As Integer = 0
        Private _lastHoldCount As Integer = 0
        Private _isInitializingUi As Boolean = True

        Public Sub New()
            _devDateFolder = ""
            _rawDateFolder = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
            InitializeOutputMoveState()
        End Sub

        Public Sub New(devDateFolder As String, rawDateFolder As String, cfg As AppConfig)
            _devDateFolder = If(devDateFolder, "")
            _rawDateFolder = If(rawDateFolder, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
            InitializeOutputMoveState()
        End Sub

        Private Sub InitializeOutputMoveState()
            _isInitializingUi = True
            Try
                Dim outDir As String = If(_cfg.DevelopOutputFolder, "").Trim()
                Dim hasValidOutput As Boolean = Not String.IsNullOrWhiteSpace(outDir) AndAlso Directory.Exists(outDir)

                If String.IsNullOrWhiteSpace(outDir) Then
                    lblOutputPathInfo.Text = "固定現像出力先: 未設定（設定画面「フォルダ・台帳パス」で指定してください）"
                    lblOutputPathInfo.ForeColor = Color.FromArgb(146, 64, 14)
                    btnOpenOutput.Enabled = False
                ElseIf Not Directory.Exists(outDir) Then
                    lblOutputPathInfo.Text = "固定現像出力先 (未検出): " & outDir & "  ※設定画面でパスを確認してください"
                    lblOutputPathInfo.ForeColor = Color.FromArgb(185, 28, 28)
                    btnOpenOutput.Enabled = False
                Else
                    lblOutputPathInfo.Text = "固定現像出力先: " & outDir & "  →  移動先: " & _devDateFolder
                    lblOutputPathInfo.ForeColor = Color.FromArgb(51, 65, 85)
                    btnOpenOutput.Enabled = True
                End If

                chkAutoMoveOutput.Checked = hasValidOutput AndAlso _cfg.AutoMoveFromOutputFolder
                UpdateRunOnceButtonLabel()
                UpdateMonitorStatusLabel()
            Finally
                _isInitializingUi = False
            End Try
        End Sub

        Private Sub UpdateRunOnceButtonLabel()
            If chkAutoMoveOutput.Checked Then
                btnRunOnce.Text = "今すぐ1回移動+振分"
            Else
                btnRunOnce.Text = "今すぐ1回振分"
            End If
        End Sub

        Private Sub UpdateMonitorStatusLabel()
            Dim stateText As String
            If tmrWatch.Enabled Then
                stateText = If(chkAutoMoveOutput.Checked, "ON (移動+振分)", "ON (振分のみ)")
                lblMonitorState.ForeColor = Color.FromArgb(15, 118, 110)
            Else
                stateText = "OFF"
                lblMonitorState.ForeColor = Color.DimGray
            End If
            lblMonitorState.Text = String.Format("監視: {0} / 移動: {1}件 / 振分: {2}件 / 保留: {3}件",
                                                 stateText, _totalMovedToDev, _totalMoved, _lastHoldCount)
        End Sub

        Private Function ValidateOutputFolderForUse(actionLabel As String) As Boolean
            Dim outDir As String = If(_cfg.DevelopOutputFolder, "").Trim()
            If String.IsNullOrWhiteSpace(outDir) Then
                MessageBox.Show(Me,
                                actionLabel & "を使用するには、設定画面の「フォルダ・台帳パス」タブで「固定現像出力先 (Step4監視)」を設定してください。",
                                "固定現像出力先が未設定",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
                Return False
            End If
            If Not Directory.Exists(outDir) Then
                MessageBox.Show(Me,
                                "設定されている固定現像出力先フォルダが見つかりません:" & Environment.NewLine & outDir & Environment.NewLine & Environment.NewLine &
                                "フォルダを作成するか、設定画面で正しいパスを指定してください。",
                                "フォルダ未検出",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
                Return False
            End If
            Return True
        End Function

        Private Sub RenderHoldList(items As List(Of Step3HoldItem))
            _lastHoldCount = If(items Is Nothing, 0, items.Count)
            lvHold.BeginUpdate()
            Try
                lvHold.Items.Clear()
                If items IsNot Nothing Then
                    For Each h In items
                        Dim lvi As New ListViewItem(h.FileName) With {.Tag = h}
                        lvi.SubItems.Add(h.Reason)
                        lvi.SubItems.Add(h.DetectedAt.ToString("HH:mm:ss"))
                        lvHold.Items.Add(lvi)
                    Next
                End If
            Finally
                lvHold.EndUpdate()
            End Try
        End Sub

        Private Sub AppendScreenLog(line As String)
            If IsDisposed OrElse Disposing Then Return
            txtLog.AppendText(String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, line, ControlChars.CrLf))
        End Sub

        Private Async Function SweepOnceAsync(Optional isManual As Boolean = False) As Task
            If _isSweeping OrElse IsDisposed OrElse Disposing Then Return
            _isSweeping = True
            Try
                Dim overwrite As Boolean = chkOverwrite.Checked
                Dim moveFromOutput As Boolean = chkAutoMoveOutput.Checked
                Dim res As Step3SweepResult = Await Task.Run(Function()
                                                                 If moveFromOutput Then
                                                                     Return WorkflowStepsService.ExecuteStep3PipelineOnce(_devDateFolder, _rawDateFolder, _cfg, overwrite, True, _fileCache)
                                                                 Else
                                                                     Return WorkflowStepsService.ExecuteStep3SweepOnce(_devDateFolder, _rawDateFolder, _cfg, overwrite, _fileCache)
                                                                 End If
                                                             End Function)
                If IsDisposed OrElse Disposing Then Return

                _totalMovedToDev += res.MovedToDevCount
                _totalMoved += res.MovedCount

                For Each logLine In res.Logs
                    AppendScreenLog(logLine)
                Next

                If isManual AndAlso res.MovedToDevCount = 0 AndAlso res.MovedCount = 0 AndAlso res.Logs.Count = 0 Then
                    AppendScreenLog(If(moveFromOutput, "固定出力先および現像後直下に新規処理対象の画像はありませんでした。", "現像後直下に新規振分対象の画像はありませんでした。"))
                End If

                If res.MovedToDevCount > 0 OrElse res.MovedCount > 0 Then
                    AppLogger.Write("Step3MonitorDialog",
                                    String.Format("Step4実行完了: 出力先移動={0}件 / RAW振分={1}件 / 保留={2}件 / MoveLink={3}",
                                                  res.MovedToDevCount, res.MovedCount, res.HoldItems.Count, moveFromOutput),
                                    "INFO")
                End If

                RenderHoldList(res.HoldItems)
                UpdateMonitorStatusLabel()
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "SweepOnceAsync")
                If Not IsDisposed AndAlso Not Disposing Then
                    AppendScreenLog("[エラー] " & ex.Message)
                    If isManual Then
                        PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "Step 4 実行エラー", "Step 4 の処理中にエラーが発生しました。", ex, "Step3MonitorDialog.SweepOnceAsync")
                    End If
                End If
            Finally
                _isSweeping = False
            End Try
        End Function

        Private Async Function MoveOutputOnlyAsync() As Task
            If _isSweeping OrElse IsDisposed OrElse Disposing Then Return
            If Not ValidateOutputFolderForUse("一括移動") Then Return

            _isSweeping = True
            btnMoveOutputNow.Enabled = False
            Try
                Dim overwrite As Boolean = chkOverwrite.Checked
                Dim outDir As String = _cfg.DevelopOutputFolder
                Dim res As Step3SweepResult = Await Task.Run(Function() WorkflowStepsService.ExecuteStep3MoveFromOutputFolder(outDir, _devDateFolder, _cfg, overwrite, _fileCache))
                If IsDisposed OrElse Disposing Then Return

                _totalMovedToDev += res.MovedToDevCount
                For Each logLine In res.Logs
                    AppendScreenLog(logLine)
                Next

                If res.MovedToDevCount = 0 AndAlso res.HoldItems.Count = 0 AndAlso res.Logs.Count = 0 Then
                    AppendScreenLog("固定現像出力先に移動対象の画像はありませんでした。")
                Else
                    AppendScreenLog(String.Format("一括移動完了: {0}件を現像後フォルダ直下へ移動しました（保留: {1}件）。", res.MovedToDevCount, res.HoldItems.Count))
                    AppLogger.Write("Step3MonitorDialog",
                                    String.Format("固定現像出力先から一括移動完了: 移動={0}件 / 保留={1}件 / From={2} -> To={3}",
                                                  res.MovedToDevCount, res.HoldItems.Count, outDir, _devDateFolder),
                                    "INFO")
                End If

                RenderHoldList(res.HoldItems)
                UpdateMonitorStatusLabel()
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "MoveOutputOnlyAsync")
                If Not IsDisposed AndAlso Not Disposing Then
                    AppendScreenLog("[エラー] " & ex.Message)
                    PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "一括移動エラー", "固定現像出力先からの一括移動中にエラーが発生しました。", ex, "Step3MonitorDialog.MoveOutputOnlyAsync")
                End If
            Finally
                _isSweeping = False
                If Not IsDisposed AndAlso Not Disposing Then
                    btnMoveOutputNow.Enabled = True
                End If
            End Try
        End Function

        Private Sub chkAutoMoveOutput_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoMoveOutput.CheckedChanged
            If _isInitializingUi Then Return

            If chkAutoMoveOutput.Checked Then
                If Not ValidateOutputFolderForUse("固定現像出力先からの自動移動連動") Then
                    _isInitializingUi = True
                    chkAutoMoveOutput.Checked = False
                    _isInitializingUi = False
                    Return
                End If
            End If

            _cfg.AutoMoveFromOutputFolder = chkAutoMoveOutput.Checked
            Try
                ConfigService.Save(_cfg)
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "SaveAutoMoveToggle")
            End Try

            UpdateRunOnceButtonLabel()
            UpdateMonitorStatusLabel()
            Dim stateText As String = If(chkAutoMoveOutput.Checked, "ON（固定出力先→現像後→仕分け連動）", "OFF（現像後フォルダの仕分けのみ）")
            AppendScreenLog("自動移動連動を " & stateText & " に切り替えました。")
            AppLogger.Write("Step3MonitorDialog", "自動移動連動切替: " & stateText, "INFO")
        End Sub

        Private Async Sub btnMoveOutputNow_Click(sender As Object, e As EventArgs) Handles btnMoveOutputNow.Click
            Await MoveOutputOnlyAsync()
        End Sub

        Private Sub btnToggleMonitor_Click(sender As Object, e As EventArgs) Handles btnToggleMonitor.Click
            If tmrWatch.Enabled Then
                tmrWatch.Stop()
                btnToggleMonitor.Text = "1秒監視を開始 (現在OFF)"
                btnToggleMonitor.BackColor = Color.FromArgb(26, 115, 232)
                UpdateMonitorStatusLabel()
                AppendScreenLog("1秒監視を停止しました。")
                AppLogger.Write("Step3MonitorDialog", "1秒監視を停止しました。", "INFO")
            Else
                If chkAutoMoveOutput.Checked AndAlso Not ValidateOutputFolderForUse("移動連動監視") Then
                    Return
                End If
                tmrWatch.Start()
                btnToggleMonitor.Text = "監視を停止 (現在ON)"
                btnToggleMonitor.BackColor = Color.FromArgb(185, 28, 28)
                UpdateMonitorStatusLabel()
                Dim modeText As String = If(chkAutoMoveOutput.Checked, "移動+仕分け連動", "仕分けのみ")
                AppendScreenLog("1秒監視を開始しました（モード: " & modeText & "）。")
                AppLogger.Write("Step3MonitorDialog", "1秒監視を開始しました: Mode=" & modeText & " / Dev=" & _devDateFolder, "INFO")
            End If
        End Sub

        Private Async Sub btnRunOnce_Click(sender As Object, e As EventArgs) Handles btnRunOnce.Click
            If chkAutoMoveOutput.Checked AndAlso Not ValidateOutputFolderForUse("移動+振分") Then
                Return
            End If
            Await SweepOnceAsync(isManual:=True)
        End Sub

        Private Async Sub tmrWatch_Tick(sender As Object, e As EventArgs) Handles tmrWatch.Tick
            Await SweepOnceAsync(isManual:=False)
        End Sub

        Private Sub btnClearHoldCache_Click(sender As Object, e As EventArgs) Handles btnClearHoldCache.Click
            _fileCache.Clear()
            AppendScreenLog("保留キャッシュをクリアしました。")
        End Sub

        Private Sub btnOpenOutput_Click(sender As Object, e As EventArgs) Handles btnOpenOutput.Click
            If Not ValidateOutputFolderForUse("固定現像出力先を開く") Then Return
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _cfg.DevelopOutputFolder & """") With {.UseShellExecute = True})
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ起動エラー", "固定現像出力先フォルダを開けませんでした。", ex, "Step3MonitorDialog.OpenOutput")
            End Try
        End Sub

        Private Sub btnOpenDev_Click(sender As Object, e As EventArgs) Handles btnOpenDev.Click
            If String.IsNullOrWhiteSpace(_devDateFolder) OrElse Not Directory.Exists(_devDateFolder) Then
                MessageBox.Show(Me, "現像後フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _devDateFolder & """") With {.UseShellExecute = True})
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ起動エラー", "現像後フォルダを開けませんでした。", ex, "Step3MonitorDialog.OpenDev")
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            tmrWatch.Stop()
            Close()
        End Sub

        Private Sub Step3MonitorDialog_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            tmrWatch.Stop()
        End Sub

    End Class

End Namespace
