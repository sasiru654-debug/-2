Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' MEGA共有リンク取得（REV-65 準拠: リモートパス最優先・URL末尾括弧除外・UTF-8リアルタイムストリーミング＆即時キャンセル）
    ''' </summary>
    Public NotInheritable Class MegaService
        Private Sub New()
        End Sub

        Private Shared ReadOnly _megaUrlRegex As New Regex("(https?://mega\.nz/[^\s\r\n""'<>)\]\},;]+)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Public Shared Function ExtractShareUrl(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return String.Empty
            Dim m As Match = _megaUrlRegex.Match(text)
            If m.Success Then
                Return m.Groups(1).Value.TrimEnd(")"c, "]"c, "}"c, ">"c, """"c, "'"c, ","c, ";"c, "."c)
            End If
            Return String.Empty
        End Function

        Public Shared Function ResolveRemoteTargetCandidates(folderPath As String, cfg As AppConfig) As List(Of String)
            Dim list As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim normFolder As String = ConfigService.NormalizeDirPath(folderPath)
            Dim remoteRoot As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaRemoteRoot), cfg.MegaRemoteRoot, "/写真1/現像後")
            remoteRoot = remoteRoot.Replace("\"c, "/"c).Trim().TrimEnd("/"c)
            If Not String.IsNullOrWhiteSpace(remoteRoot) AndAlso Not remoteRoot.StartsWith("/") Then
                remoteRoot = "/" & remoteRoot
            End If

            Dim bases As New List(Of String)()
            If cfg IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(cfg.MegaSyncRootPath) Then bases.Add(ConfigService.NormalizeDirPath(cfg.MegaSyncRootPath))
                If Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then bases.Add(ConfigService.NormalizeDirPath(cfg.DevelopedRoot))
            End If

            For Each b In bases
                If String.Equals(normFolder, b, StringComparison.OrdinalIgnoreCase) Then
                    If seen.Add(remoteRoot) Then list.Add(remoteRoot)
                Else
                    Dim prefix As String = If(b.EndsWith("\"), b, b & "\")
                    If normFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then
                        Dim rel As String = normFolder.Substring(prefix.Length).TrimStart("\"c).Replace("\"c, "/"c)
                        Dim cand As String = If(String.IsNullOrWhiteSpace(rel), remoteRoot, remoteRoot & "/" & rel)
                        If seen.Add(cand) Then list.Add(cand)
                    End If
                End If
            Next

            If list.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(normFolder) Then
                If seen.Add(normFolder) Then list.Add(normFolder)
            End If
            Return list
        End Function

        Public Shared Async Function GetOrCreateShareLinkAsync(folderPath As String, cfg As AppConfig, onLog As Action(Of String), ct As CancellationToken) As Task(Of MegaExportResult)
            Dim res As New MegaExportResult()
            Dim megaCmd As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaCmdPath), cfg.MegaCmdPath, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MEGAcmd\mega-export.bat"))

            If Not File.Exists(megaCmd) Then
                res.Diagnostics = "MEGAcmd が見つかりません: " & megaCmd
                LogDiag(cfg, res.Diagnostics, onLog)
                Return res
            End If

            Dim candidates As List(Of String) = ResolveRemoteTargetCandidates(folderPath, cfg)
            Dim sbDiag As New StringBuilder()

            For Each cand In candidates
                If ct.IsCancellationRequested Then
                    res.Cancelled = True
                    res.Diagnostics = "ユーザーによりキャンセルされました。"
                    Return res
                End If

                ' 1. 既存共有リンク照会 (-a なし)
                LogDiag(cfg, "既存MEGAリンク照会: " & cand, onLog)
                Dim qOut As String = Await RunMegaExportProcessAsync(megaCmd, cand, False, onLog, ct).ConfigureAwait(False)
                Dim url As String = ExtractShareUrl(qOut)
                If Not String.IsNullOrWhiteSpace(url) Then
                    res.Success = True
                    res.ShareUrl = url
                    res.UsedTarget = cand
                    LogDiag(cfg, "既存MEGAリンク取得成功: " & url, onLog)
                    Return res
                End If

                ' 2. 新規共有リンク発行 (-a あり)
                LogDiag(cfg, "MEGA共有リンク発行(-a): " & cand, onLog)
                Dim aOut As String = Await RunMegaExportProcessAsync(megaCmd, cand, True, onLog, ct).ConfigureAwait(False)
                url = ExtractShareUrl(aOut)
                If Not String.IsNullOrWhiteSpace(url) Then
                    res.Success = True
                    res.ShareUrl = url
                    res.UsedTarget = cand
                    LogDiag(cfg, "MEGA共有リンク発行成功: " & url, onLog)
                    Return res
                End If

                sbDiag.AppendLine("[" & cand & "] " & aOut.Trim())
            Next

            res.Diagnostics = "MEGA共有リンクを取得できませんでした。" & ControlChars.CrLf & sbDiag.ToString()
            LogDiag(cfg, res.Diagnostics, onLog)
            Return res
        End Function

        Private Shared Async Function RunMegaExportProcessAsync(megaCmdPath As String, targetArg As String, addFlag As Boolean, onLog As Action(Of String), ct As CancellationToken) As Task(Of String)
            Dim safeTgt As String = targetArg.Replace("""", "")
            Dim ext As String = Path.GetExtension(megaCmdPath)
            Dim psi As New ProcessStartInfo() With {
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .RedirectStandardInput = True,
                .StandardOutputEncoding = EncodingHelper.Utf8NoBom,
                .StandardErrorEncoding = EncodingHelper.Utf8NoBom
            }

            If String.Equals(ext, ".bat", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(ext, ".cmd", StringComparison.OrdinalIgnoreCase) Then
                Dim comSpec As String = Environment.GetEnvironmentVariable("ComSpec")
                psi.FileName = If(String.IsNullOrWhiteSpace(comSpec), "cmd.exe", comSpec)
                Dim innerCmd As String = If(addFlag, String.Format("""{0}"" -a ""{1}""", megaCmdPath, safeTgt), String.Format("""{0}"" ""{1}""", megaCmdPath, safeTgt))
                psi.Arguments = "/d /s /c """ & innerCmd & """"
            Else
                psi.FileName = megaCmdPath
                psi.Arguments = If(addFlag, String.Format("-a ""{0}""", safeTgt), String.Format("""{0}""", safeTgt))
            End If

            Dim outputBuilder As New StringBuilder()
            Using proc As New Process() With {.StartInfo = psi}
                proc.Start()
                Try
                    proc.StandardInput.Close()
                Catch
                End Try

                Using timeoutCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct)
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(60))

                    Dim readOutTask As Task = Task.Run(Async Function()
                                                           While True
                                                               Dim line As String = Await proc.StandardOutput.ReadLineAsync().ConfigureAwait(False)
                                                               If line Is Nothing Then Exit While
                                                               SyncLock outputBuilder
                                                                   outputBuilder.AppendLine(line)
                                                               End SyncLock
                                                               If onLog IsNot Nothing Then onLog(line)
                                                           End While
                                                       End Function)

                    Dim readErrTask As Task = Task.Run(Async Function()
                                                           While True
                                                               Dim line As String = Await proc.StandardError.ReadLineAsync().ConfigureAwait(False)
                                                               If line Is Nothing Then Exit While
                                                               SyncLock outputBuilder
                                                                   outputBuilder.AppendLine(line)
                                                               End SyncLock
                                                               If onLog IsNot Nothing Then onLog("[STDERR] " & line)
                                                           End While
                                                       End Function)

                    Try
                        Await proc.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(False)
                        Await Task.WhenAny(Task.WhenAll(readOutTask, readErrTask), Task.Delay(450)).ConfigureAwait(False)
                    Catch ex As OperationCanceledException
                        Try
                            If Not proc.HasExited Then proc.Kill(True)
                        Catch
                        End Try
                        If ct.IsCancellationRequested Then Throw
                    End Try
                End Using
            End Using

            Return outputBuilder.ToString()
        End Function

        Private Shared Sub LogDiag(cfg As AppConfig, msg As String, onLog As Action(Of String))
            If onLog IsNot Nothing Then onLog(msg)
            AppLogger.Write("MegaService", msg)
            If cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaLogPath) Then
                Try
                    Dim dir As String = Path.GetDirectoryName(cfg.MegaLogPath)
                    If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then Directory.CreateDirectory(dir)
                    File.AppendAllText(cfg.MegaLogPath, String.Format("[{0:yyyy/MM/dd HH:mm:ss}] {1}{2}", DateTime.Now, msg, ControlChars.CrLf), EncodingHelper.Utf8NoBom)
                Catch
                End Try
            End If
        End Sub
    End Class

End Namespace
