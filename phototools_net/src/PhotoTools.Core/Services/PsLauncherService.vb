Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    Public Enum PsLaunchTarget
        Master = 0
        DailyWorkflow = 1
        PhotoInfoEditor = 2
    End Enum

    Public Class PsLaunchResult
        Public Property Success As Boolean = False
        Public Property ResolvedRootDir As String = ""
        Public Property ScriptPath As String = ""
        Public Property LaunchSummary As String = ""
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' VB.NET版の各画面から PowerShell版（PhotoToolsMaster / DailyWorkflow / PhotoInfoEditor）を呼び出すサービス
    ''' </summary>
    Public NotInheritable Class PsLauncherService
        Private Sub New()
        End Sub

        Public Const DefaultPsRootDir As String = "D:\PhotoTools"

        Public Shared Function GetRelativeScriptPath(target As PsLaunchTarget) As String
            Select Case target
                Case PsLaunchTarget.Master
                    Return "PhotoToolsMaster.ps1"
                Case PsLaunchTarget.DailyWorkflow
                    Return Path.Combine("workflow", "DailyWorkflow.ps1")
                Case PsLaunchTarget.PhotoInfoEditor
                    Return Path.Combine("editor", "PhotoInfoEditor.ps1")
                Case Else
                    Return "PhotoToolsMaster.ps1"
            End Select
        End Function

        Public Shared Function GetTargetDisplayName(target As PsLaunchTarget) As String
            Select Case target
                Case PsLaunchTarget.Master
                    Return "PhotoTools Master (PS版)"
                Case PsLaunchTarget.DailyWorkflow
                    Return "日次ワークフロー (PS版)"
                Case PsLaunchTarget.PhotoInfoEditor
                    Return "被写体プロパティ (PS版)"
                Case Else
                    Return "PhotoTools (PS版)"
            End Select
        End Function

        Public Shared Function ResolvePsRootDir(cfg As AppConfig, Optional requiredTarget As PsLaunchTarget? = Nothing, Optional overrideRootDir As String = Nothing) As String
            Dim candidates As New List(Of String)()

            Dim addCand As Action(Of String) =
                Sub(raw As String)
                    Dim norm As String = ConfigService.NormalizeDirPath(raw)
                    If String.IsNullOrWhiteSpace(norm) Then Return
                    For Each existing In candidates
                        If String.Equals(existing, norm, StringComparison.OrdinalIgnoreCase) Then Return
                    Next
                    candidates.Add(norm)
                End Sub

            If Not String.IsNullOrWhiteSpace(overrideRootDir) Then
                addCand(overrideRootDir)
            ElseIf cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.PsToolsRootDir) Then
                addCand(cfg.PsToolsRootDir)
            End If

            addCand(DefaultPsRootDir)

            If cfg IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(cfg.GigaFileScriptPath) Then
                    Try
                        Dim gigaDir As String = Path.GetDirectoryName(cfg.GigaFileScriptPath)
                        If Not String.IsNullOrWhiteSpace(gigaDir) Then
                            Dim gigaParent As DirectoryInfo = Directory.GetParent(gigaDir.TrimEnd("\"c, "/"c))
                            If gigaParent IsNot Nothing Then addCand(gigaParent.FullName)
                        End If
                    Catch
                    End Try
                End If
                If Not String.IsNullOrWhiteSpace(cfg.RootDir) Then
                    addCand(cfg.RootDir)
                End If
            End If

            For Each cand In candidates
                If Not Directory.Exists(cand) Then Continue For
                If requiredTarget.HasValue Then
                    If File.Exists(Path.Combine(cand, GetRelativeScriptPath(requiredTarget.Value))) Then
                        Return cand
                    End If
                Else
                    If File.Exists(Path.Combine(cand, GetRelativeScriptPath(PsLaunchTarget.Master))) OrElse
                       File.Exists(Path.Combine(cand, GetRelativeScriptPath(PsLaunchTarget.DailyWorkflow))) OrElse
                       File.Exists(Path.Combine(cand, GetRelativeScriptPath(PsLaunchTarget.PhotoInfoEditor))) Then
                        Return cand
                    End If
                End If
            Next

            Return String.Empty
        End Function

        Public Shared Function ResolveScriptPath(target As PsLaunchTarget, cfg As AppConfig, Optional overrideRootDir As String = Nothing) As String
            Dim rootDir As String = ResolvePsRootDir(cfg, target, overrideRootDir)
            If String.IsNullOrWhiteSpace(rootDir) Then Return String.Empty
            Dim scriptPath As String = Path.Combine(rootDir, GetRelativeScriptPath(target))
            Return If(File.Exists(scriptPath), scriptPath, String.Empty)
        End Function

        Public Shared Function GetAvailabilitySummary(cfg As AppConfig, Optional overrideRootDir As String = Nothing) As String
            Dim resolved As String = ResolvePsRootDir(cfg, Nothing, overrideRootDir)
            If String.IsNullOrWhiteSpace(resolved) Then
                Return "未検出（空欄時は既定の " & DefaultPsRootDir & " を自動検出します）"
            End If

            Dim available As New List(Of String)()
            If File.Exists(Path.Combine(resolved, GetRelativeScriptPath(PsLaunchTarget.Master))) Then available.Add("Master")
            If File.Exists(Path.Combine(resolved, GetRelativeScriptPath(PsLaunchTarget.DailyWorkflow))) Then available.Add("日次ワークフロー")
            If File.Exists(Path.Combine(resolved, GetRelativeScriptPath(PsLaunchTarget.PhotoInfoEditor))) Then available.Add("被写体プロパティ")

            Return String.Format("検出済: {0}（利用可能: {1}）", resolved, String.Join(" / ", available))
        End Function

        Public Shared Function Launch(target As PsLaunchTarget,
                                      cfg As AppConfig,
                                      Optional targetPath As String = "",
                                      Optional onProcessError As Action(Of String) = Nothing) As PsLaunchResult
            Dim res As New PsLaunchResult()
            Dim rootDir As String = ResolvePsRootDir(cfg, target)
            If String.IsNullOrWhiteSpace(rootDir) Then
                res.ErrorMessage = String.Format("PS版スクリプト（{0}）が見つかりませんでした。", GetRelativeScriptPath(target))
                Return res
            End If

            Dim scriptPath As String = Path.Combine(rootDir, GetRelativeScriptPath(target))
            If Not File.Exists(scriptPath) Then
                res.ErrorMessage = String.Format("PS版スクリプトが見つかりません: {0}", scriptPath)
                Return res
            End If

            Try
                Dim cleanPath As String = NormalizeLaunchArgPath(targetPath)
                Dim psExe As String = ResolveWindowsPowerShellExe()

                ' WinExe(GUI)から powershell.exe を安全に非表示起動するための設定:
                ' ・CreateNoWindow=True のみでコンソール画面を抑止（WindowStyle=Hidden / -WindowStyle Hidden は
                '   STARTF_USESHOWWINDOW=SW_HIDE が WinForms の ShowDialog() へ波及するため使用しない）
                ' ・StandardInput をリダイレクトして即 Close() し、WinExe 親プロセスでの標準入力待ちハングを防止
                ' ・StandardOutput / StandardError を非同期で回収し、異常終了時に詳細を即通知する
                Dim psi As New ProcessStartInfo(psExe) With {
                    .UseShellExecute = False,
                    .CreateNoWindow = True,
                    .WorkingDirectory = rootDir,
                    .RedirectStandardInput = True,
                    .RedirectStandardOutput = True,
                    .RedirectStandardError = True
                }
                psi.ArgumentList.Add("-NoProfile")
                psi.ArgumentList.Add("-ExecutionPolicy")
                psi.ArgumentList.Add("Bypass")
                psi.ArgumentList.Add("-STA")
                psi.ArgumentList.Add("-File")
                psi.ArgumentList.Add(scriptPath)

                Select Case target
                    Case PsLaunchTarget.DailyWorkflow
                        If Not String.IsNullOrWhiteSpace(cleanPath) Then
                            psi.ArgumentList.Add("-TargetPath")
                            psi.ArgumentList.Add(cleanPath)
                        End If
                    Case PsLaunchTarget.PhotoInfoEditor
                        If Not String.IsNullOrWhiteSpace(cleanPath) Then
                            psi.ArgumentList.Add("-TargetPath")
                            psi.ArgumentList.Add(cleanPath)
                        End If
                        psi.ArgumentList.Add("-ForceEditor")
                End Select

                Dim proc As New Process() With {
                    .StartInfo = psi,
                    .EnableRaisingEvents = True
                }

                Dim stdoutBuf As New StringBuilder()
                Dim stderrBuf As New StringBuilder()
                Dim bufLock As New Object()
                Dim startedAt As DateTime = DateTime.UtcNow
                Dim targetLabel As String = GetTargetDisplayName(target)

                AddHandler proc.OutputDataReceived,
                    Sub(s As Object, ev As DataReceivedEventArgs)
                        If ev.Data Is Nothing Then Return
                        SyncLock bufLock
                            If stdoutBuf.Length < 4000 Then stdoutBuf.AppendLine(ev.Data)
                        End SyncLock
                    End Sub

                AddHandler proc.ErrorDataReceived,
                    Sub(s As Object, ev As DataReceivedEventArgs)
                        If ev.Data Is Nothing Then Return
                        SyncLock bufLock
                            If stderrBuf.Length < 4000 Then stderrBuf.AppendLine(ev.Data)
                        End SyncLock
                    End Sub

                AddHandler proc.Exited,
                    Sub(s As Object, ev As EventArgs)
                        Try
                            Threading.Thread.Sleep(150)
                            Dim exitCode As Integer = 0
                            Try
                                exitCode = proc.ExitCode
                            Catch
                            End Try
                            Dim elapsedSec As Double = (DateTime.UtcNow - startedAt).TotalSeconds
                            Dim errText As String
                            Dim outText As String
                            SyncLock bufLock
                                errText = stderrBuf.ToString().Trim()
                                outText = stdoutBuf.ToString().Trim()
                            End SyncLock

                            If exitCode <> 0 OrElse (elapsedSec < 5.0 AndAlso Not String.IsNullOrWhiteSpace(errText)) Then
                                Dim sb As New StringBuilder()
                                sb.AppendLine(String.Format("{0} の起動プロセスが異常終了しました (ExitCode={1}, {2:0.0}秒)。", targetLabel, exitCode, elapsedSec))
                                sb.AppendLine("スクリプト: " & scriptPath)
                                If Not String.IsNullOrWhiteSpace(errText) Then
                                    sb.AppendLine()
                                    sb.AppendLine("--- エラー出力 ---")
                                    sb.AppendLine(errText)
                                End If
                                If Not String.IsNullOrWhiteSpace(outText) Then
                                    sb.AppendLine()
                                    sb.AppendLine("--- 標準出力 ---")
                                    sb.AppendLine(outText)
                                End If
                                Dim detail As String = sb.ToString().Trim()
                                AppLogger.Write("PsLauncherService", detail, "ERROR")
                                If onProcessError IsNot Nothing Then
                                    onProcessError(detail)
                                End If
                            End If
                        Finally
                            Try
                                proc.Dispose()
                            Catch
                            End Try
                        End Try
                    End Sub

                If Not proc.Start() Then
                    proc.Dispose()
                    res.Success = False
                    res.ErrorMessage = "PowerShell プロセスを開始できませんでした。"
                    Return res
                End If

                Try
                    proc.StandardInput.Close()
                Catch
                End Try
                proc.BeginOutputReadLine()
                proc.BeginErrorReadLine()

                res.Success = True
                res.ResolvedRootDir = rootDir
                res.ScriptPath = scriptPath
                res.LaunchSummary = String.Format("{0} (PID={1})", scriptPath, proc.Id)
                AppLogger.Write("PsLauncherService", String.Format("Launched {0} PID={1}: {2} (Arg={3})", target.ToString(), proc.Id, scriptPath, cleanPath))
            Catch ex As Exception
                res.Success = False
                res.ErrorMessage = "PS版の起動に失敗しました: " & ex.Message
                AppLogger.WriteError("PsLauncherService", ex, "Launch:" & target.ToString())
            End Try
            Return res
        End Function

        Public Shared Function LaunchWithInteractiveFallback(owner As IWin32Window,
                                                             target As PsLaunchTarget,
                                                             cfg As AppConfig,
                                                             Optional targetPath As String = "",
                                                             Optional onLogMessage As Action(Of String) = Nothing) As PsLaunchResult
            Dim errorHandler As Action(Of String) =
                Sub(detail As String)
                    If onLogMessage IsNot Nothing Then
                        Try
                            onLogMessage("[PS版起動エラー] " & detail.Replace(ControlChars.CrLf, " | "))
                        Catch
                        End Try
                    End If
                    Dim ctrl As Control = TryCast(owner, Control)
                    If ctrl IsNot Nothing AndAlso Not ctrl.IsDisposed AndAlso ctrl.IsHandleCreated Then
                        Try
                            Dim showDlg As Action =
                                Sub()
                                    If Not ctrl.IsDisposed Then
                                        MessageBox.Show(ctrl, detail, "PS版 起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                    End If
                                End Sub
                            ctrl.BeginInvoke(showDlg)
                            Return
                        Catch
                        End Try
                    End If
                    MessageBox.Show(detail, "PS版 起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Sub

            Dim res As PsLaunchResult = Launch(target, cfg, targetPath, errorHandler)
            If res.Success Then Return res

            Dim relScript As String = GetRelativeScriptPath(target)
            Dim ask As DialogResult = MessageBox.Show(
                owner,
                String.Format("{0} が見つかりませんでした。{1}期待されるファイル: {2}{1}{1}PS版フォルダ（PhotoToolsMaster.ps1 があるフォルダ）を指定して起動しますか？",
                              GetTargetDisplayName(target), Environment.NewLine, relScript),
                "PS版フォルダの指定",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question)

            If ask <> DialogResult.Yes Then Return res

            Using dlg As New FolderBrowserDialog()
                dlg.Description = "PS版 PhotoTools フォルダを選択してください（例: D:\PhotoTools）"
                If cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.PsToolsRootDir) AndAlso Directory.Exists(cfg.PsToolsRootDir) Then
                    dlg.SelectedPath = cfg.PsToolsRootDir
                ElseIf Directory.Exists(DefaultPsRootDir) Then
                    dlg.SelectedPath = DefaultPsRootDir
                End If

                If dlg.ShowDialog(owner) <> DialogResult.OK Then Return res

                Dim picked As String = ConfigService.NormalizeDirPath(dlg.SelectedPath)
                Dim expected As String = Path.Combine(picked, relScript)
                If Not File.Exists(expected) Then
                    MessageBox.Show(
                        owner,
                        String.Format("選択されたフォルダ内に {0} が見つかりませんでした。{1}指定フォルダ: {2}", relScript, Environment.NewLine, picked),
                        "PS版スクリプト未検出",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning)
                    Return res
                End If

                If cfg IsNot Nothing Then
                    cfg.PsToolsRootDir = picked
                    Try
                        If Not String.IsNullOrWhiteSpace(cfg.IniPath) Then
                            ConfigService.Save(cfg)
                        End If
                    Catch ex As Exception
                        AppLogger.WriteError("PsLauncherService", ex, "SavePickedPsRootDir")
                    End Try
                End If

                res = Launch(target, cfg, targetPath, errorHandler)
                If Not res.Success AndAlso Not String.IsNullOrWhiteSpace(res.ErrorMessage) Then
                    MessageBox.Show(owner, res.ErrorMessage, "PS版起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
                Return res
            End Using
        End Function

        Private Shared Function ResolveWindowsPowerShellExe() As String
            Dim sysDir As String = Environment.GetFolderPath(Environment.SpecialFolder.System)
            If Not String.IsNullOrWhiteSpace(sysDir) Then
                Dim fullPath As String = Path.Combine(sysDir, "WindowsPowerShell", "v1.0", "powershell.exe")
                If File.Exists(fullPath) Then Return fullPath
            End If
            Return "powershell.exe"
        End Function

        Private Shared Function NormalizeLaunchArgPath(rawPath As String) As String
            If String.IsNullOrWhiteSpace(rawPath) Then Return String.Empty
            Dim p As String = rawPath.Trim().Trim(""""c)
            If p.Length > 3 Then
                p = p.TrimEnd("\"c, "/"c)
            End If
            Return p
        End Function
    End Class

End Namespace
