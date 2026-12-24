Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 MegaService.vb
'   MEGAcmd（mega-export 等）を呼び出してローカルパスから MEGA リモートパスへの変換・共有リンク発行・接続診断を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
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
        ''' <summary>
        ''' 静的ユーティリティクラス MegaService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _megaUrlRegex As New Regex("(https?://mega\.nz/[^\s\r\n""'<>)\]\},;]+)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        ''' <summary>
        ''' Share・URLについて対象から必要な情報を抽出する。
        ''' </summary>
        Public Shared Function ExtractShareUrl(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return String.Empty
            Dim m As Match = _megaUrlRegex.Match(text)
            If m.Success Then
                Return m.Groups(1).Value.TrimEnd(")"c, "]"c, "}"c, ">"c, """"c, "'"c, ","c, ";"c, "."c)
            End If
            Return String.Empty
        End Function

        ''' <summary>
        ''' リモート・対象・候補一覧について対象パスや設定値を解決する。
        ''' </summary>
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

        ''' <summary>
        ''' フォルダ直下に管理ファイル・一時ファイル以外の実ファイル（写真等）が1件以上存在するかを判定します。
        ''' </summary>
        Public Shared Function HasRealDataFiles(folderPath As String) As Boolean
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then Return False
            Try
                For Each f In Directory.EnumerateFiles(folderPath)
                    Dim name As String = Path.GetFileName(f)
                    If String.IsNullOrWhiteSpace(name) Then Continue For
                    If String.Equals(name, PhotoInfoService.PhotoInfoFileName, StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(name, SceneService.SceneFileName, StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(name, "event.txt", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(name, "thumbs.db", StringComparison.OrdinalIgnoreCase) OrElse
                       name.StartsWith("~$", StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    Dim ext As String = Path.GetExtension(name)
                    If String.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(ext, ".part", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(ext, ".crdownload", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(ext, ".ini", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(ext, ".db", StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    Return True
                Next
            Catch
                Return False
            End Try
            Return False
        End Function

        ''' <summary>
        ''' 指定フォルダが MEGA 同期対象の現像後ルート配下かを判定します（長期アーカイブ等の対象外フォルダを除外）。
        ''' </summary>
        Public Shared Function IsUnderMegaManagedDevRoot(folderPath As String, cfg As AppConfig) As Boolean
            If String.IsNullOrWhiteSpace(folderPath) OrElse cfg Is Nothing Then Return False
            Dim normFolder As String = ConfigService.NormalizeDirPath(folderPath)
            If String.IsNullOrWhiteSpace(normFolder) Then Return False

            Dim bases As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(cfg.MegaSyncRootPath) Then bases.Add(ConfigService.NormalizeDirPath(cfg.MegaSyncRootPath))
            If Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then bases.Add(ConfigService.NormalizeDirPath(cfg.DevelopedRoot))

            For Each b In bases
                If String.IsNullOrWhiteSpace(b) Then Continue For
                If String.Equals(normFolder, b, StringComparison.OrdinalIgnoreCase) Then Return True
                Dim prefix As String = If(b.EndsWith("\"), b, b & "\")
                If normFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function

        ''' <summary>
        ''' 取込後（Import）フォルダ用の MEGA リモートターゲット候補を解決します。
        ''' </summary>
        Public Shared Function ResolveImportRemoteTargetCandidates(importFolderPath As String, cfg As AppConfig) As List(Of String)
            Dim list As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim normFolder As String = ConfigService.NormalizeDirPath(importFolderPath)
            If String.IsNullOrWhiteSpace(normFolder) Then Return list

            Dim importRoots As New List(Of String)()
            If cfg IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then importRoots.Add(ConfigService.NormalizeDirPath(cfg.ImportRoot1))
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then importRoots.Add(ConfigService.NormalizeDirPath(cfg.ImportRoot2))
                If Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot) Then importRoots.Add(ConfigService.NormalizeDirPath(cfg.ImportArchiveRoot))
            End If

            Dim remoteRoots As New List(Of String)()
            Dim addRemoteRoot As Action(Of String) =
                Sub(raw As String)
                    If String.IsNullOrWhiteSpace(raw) Then Return
                    Dim r As String = raw.Replace("\"c, "/"c).Trim().TrimEnd("/"c)
                    If Not r.StartsWith("/") Then r = "/" & r
                    If Not remoteRoots.Contains(r, StringComparer.OrdinalIgnoreCase) Then remoteRoots.Add(r)
                End Sub

            If cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaImportRemoteRoot) Then
                addRemoteRoot(cfg.MegaImportRemoteRoot)
            End If

            ' 未設定時は既存 MegaRemoteRoot（例: /写真1/現像後）の親階層＋取込後ルート名（eos 等）を自動推定
            Dim devRemote As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaRemoteRoot), cfg.MegaRemoteRoot, "/写真1/現像後")
            devRemote = devRemote.Replace("\"c, "/"c).Trim().TrimEnd("/"c)
            Dim lastSlash As Integer = devRemote.LastIndexOf("/"c)
            Dim parentRemote As String = If(lastSlash > 0, devRemote.Substring(0, lastSlash), "")

            Dim matchedRel As String = ""
            Dim matchedBaseLeaf As String = ""
            For Each b In importRoots
                If String.IsNullOrWhiteSpace(b) Then Continue For
                If String.Equals(normFolder, b, StringComparison.OrdinalIgnoreCase) Then
                    matchedRel = ""
                    matchedBaseLeaf = Path.GetFileName(b.TrimEnd("\"c))
                    Exit For
                End If
                Dim prefix As String = If(b.EndsWith("\"), b, b & "\")
                If normFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then
                    matchedRel = normFolder.Substring(prefix.Length).TrimStart("\"c).Replace("\"c, "/"c)
                    matchedBaseLeaf = Path.GetFileName(b.TrimEnd("\"c))
                    Exit For
                End If
            Next

            If Not String.IsNullOrWhiteSpace(parentRemote) Then
                If Not String.IsNullOrWhiteSpace(matchedBaseLeaf) Then
                    addRemoteRoot(parentRemote & "/" & matchedBaseLeaf)
                End If
                addRemoteRoot(parentRemote & "/eos")
                addRemoteRoot(parentRemote & "/取込後")
            End If

            For Each rr In remoteRoots
                Dim cand As String = If(String.IsNullOrWhiteSpace(matchedRel), rr, rr & "/" & matchedRel)
                If seen.Add(cand) Then list.Add(cand)
            Next

            If seen.Add(normFolder) Then list.Add(normFolder)
            Return list
        End Function

        Private Shared ReadOnly _megaCliGate As New SemaphoreSlim(1, 1)
        Private Shared ReadOnly _megaLogLock As New Object()

        ''' <summary>
        ''' Create・Share・共有リンクについて非同期で対象の値または情報を取得する。
        ''' </summary>
        Public Shared Async Function GetOrCreateShareLinkAsync(folderPath As String, cfg As AppConfig, onLog As Action(Of String), ct As CancellationToken, Optional lowPriority As Boolean = False) As Task(Of MegaExportResult)
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If cfg IsNot Nothing AndAlso Not cfg.IsMegaEnabled Then
                Return New MegaExportResult() With {.Success = False, .Diagnostics = "配布モードではMEGA連携は無効です。"}
            End If
            Dim candidates As List(Of String) = ResolveRemoteTargetCandidates(folderPath, cfg)
            Return Await GetOrCreateShareLinkByCandidatesAsync(candidates, cfg, onLog, ct, lowPriority).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' 特例：取込後（Import）フォルダの MEGA 共有リンクを取得します（写真情報.txt や DB には保存しません）。
        ''' </summary>
        Public Shared Async Function GetOrCreateImportShareLinkAsync(importFolderPath As String, cfg As AppConfig, onLog As Action(Of String), ct As CancellationToken, Optional lowPriority As Boolean = False) As Task(Of MegaExportResult)
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If cfg IsNot Nothing AndAlso Not cfg.IsMegaEnabled Then
                Return New MegaExportResult() With {.Success = False, .Diagnostics = "配布モードではMEGA連携は無効です。"}
            End If
            Dim candidates As List(Of String) = ResolveImportRemoteTargetCandidates(importFolderPath, cfg)
            Return Await GetOrCreateShareLinkByCandidatesAsync(candidates, cfg, onLog, ct, lowPriority).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' MEGA・Not・Logged・出力先が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsMegaNotLoggedInOutput(output As String) As Boolean
            If String.IsNullOrWhiteSpace(output) Then Return False
            Return output.IndexOf("Not logged in", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   output.IndexOf("login required", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   output.IndexOf("Please login", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>
        ''' MEGA・パス・Not・Found・出力先が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsMegaPathNotFoundOutput(output As String) As Boolean
            If String.IsNullOrWhiteSpace(output) Then Return False
            Return output.IndexOf("Couldn't find", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   output.IndexOf("Could not find", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   output.IndexOf("No such file or directory", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   output.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>
        ''' Create・Share・共有リンク・候補一覧について非同期で対象の値または情報を取得する。
        ''' </summary>
        Private Shared Async Function GetOrCreateShareLinkByCandidatesAsync(candidates As List(Of String), cfg As AppConfig, onLog As Action(Of String), ct As CancellationToken, lowPriority As Boolean) As Task(Of MegaExportResult)
            Dim res As New MegaExportResult()
            Dim megaCmd As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaCmdPath), cfg.MegaCmdPath, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MEGAcmd\mega-export.bat"))

            If Not File.Exists(megaCmd) Then
                res.Diagnostics = "MEGAcmd が見つかりません: " & megaCmd
                LogDiag(cfg, res.Diagnostics, onLog)
                Return res
            End If

            ' 同時実行による MEGAcmdServer IPC 競合・CPU高騰を防ぐため直列化
            Dim gateAcquired As Boolean = False
            Try
                Await _megaCliGate.WaitAsync(ct).ConfigureAwait(False)
                gateAcquired = True
            Catch ex As OperationCanceledException
                res.Cancelled = True
                res.Diagnostics = "キャンセルされました。"
                Return res
            End Try

            Try
                Dim sbDiag As New StringBuilder()

                For Each cand In candidates
                    If ct.IsCancellationRequested Then
                        res.Cancelled = True
                        res.Diagnostics = "ユーザーによりキャンセルされました。"
                        Return res
                    End If

                    ' 1. 既存共有リンク照会 (-a なし)
                    LogDiag(cfg, "既存MEGAリンク照会: " & cand, onLog)
                    Dim qOut As String = Await RunMegaExportProcessAsync(megaCmd, cand, False, onLog, ct, lowPriority).ConfigureAwait(False)
                    Dim url As String = ExtractShareUrl(qOut)
                    If Not String.IsNullOrWhiteSpace(url) Then
                        res.Success = True
                        res.ShareUrl = url
                        res.UsedTarget = cand
                        LogDiag(cfg, "既存MEGAリンク取得成功: " & url, onLog)
                        Return res
                    End If

                    ' 未ログイン状態なら以降の候補・発行(-a)を試行せず即時終了
                    If IsMegaNotLoggedInOutput(qOut) Then
                        sbDiag.AppendLine("[" & cand & "] " & qOut.Trim())
                        Exit For
                    End If

                    ' リモート側にフォルダ自体が存在しない場合、-a 発行も確実に失敗するため無駄な2回目プロセス起動をスキップ
                    If IsMegaPathNotFoundOutput(qOut) Then
                        sbDiag.AppendLine("[" & cand & "] " & qOut.Trim())
                        Continue For
                    End If

                    ' 2. 新規共有リンク発行 (-a あり)
                    LogDiag(cfg, "MEGA共有リンク発行(-a): " & cand, onLog)
                    Dim aOut As String = Await RunMegaExportProcessAsync(megaCmd, cand, True, onLog, ct, lowPriority).ConfigureAwait(False)
                    url = ExtractShareUrl(aOut)
                    If Not String.IsNullOrWhiteSpace(url) Then
                        res.Success = True
                        res.ShareUrl = url
                        res.UsedTarget = cand
                        LogDiag(cfg, "MEGA共有リンク発行成功: " & url, onLog)
                        Return res
                    End If

                    sbDiag.AppendLine("[" & cand & "] " & aOut.Trim())
                    If IsMegaNotLoggedInOutput(aOut) Then Exit For
                Next

                res.Diagnostics = "MEGA共有リンクを取得できませんでした。" & ControlChars.CrLf & sbDiag.ToString()
                LogDiag(cfg, res.Diagnostics, onLog)
                Return res
            Finally
                If gateAcquired Then
                    Try
                        _megaCliGate.Release()
                    Catch
                    End Try
                End If
            End Try
        End Function

        ''' <summary>
        ''' Resolve・Direct・MEGA・クライアント・実行ファイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryResolveDirectMegaClientExe(megaCmdPath As String) As String
            Try
                If String.IsNullOrWhiteSpace(megaCmdPath) Then Return ""
                Dim fileName As String = Path.GetFileName(megaCmdPath)
                If Not String.Equals(fileName, "mega-export.bat", StringComparison.OrdinalIgnoreCase) AndAlso
                   Not String.Equals(fileName, "mega-export.cmd", StringComparison.OrdinalIgnoreCase) Then
                    Return ""
                End If
                Dim dir As String = Path.GetDirectoryName(megaCmdPath)
                If String.IsNullOrWhiteSpace(dir) Then Return ""
                Dim directClient As String = Path.Combine(dir, "MEGAclient.exe")
                If File.Exists(directClient) Then
                    Return directClient
                End If
            Catch
            End Try
            Return ""
        End Function

        ''' <summary>
        ''' MEGA・書き出し・プロセスについて非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function RunMegaExportProcessAsync(megaCmdPath As String, targetArg As String, addFlag As Boolean, onLog As Action(Of String), ct As CancellationToken, lowPriority As Boolean) As Task(Of String)
            Dim safeTgt As String = targetArg.Replace("""", "")
            Dim ext As String = Path.GetExtension(megaCmdPath)
            Dim directClientExe As String = TryResolveDirectMegaClientExe(megaCmdPath)

            Dim psi As New ProcessStartInfo() With {
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .RedirectStandardInput = True,
                .StandardOutputEncoding = EncodingHelper.Utf8NoBom,
                .StandardErrorEncoding = EncodingHelper.Utf8NoBom
            }

            ' mega-export.bat 経由の cmd.exe 起動オーバーヘッドを排除し、MEGAclient.exe を直接呼び出す
            If Not String.IsNullOrWhiteSpace(directClientExe) Then
                psi.FileName = directClientExe
                psi.Arguments = If(addFlag, String.Format("export -a ""{0}""", safeTgt), String.Format("export ""{0}""", safeTgt))
            ElseIf String.Equals(ext, ".bat", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(ext, ".cmd", StringComparison.OrdinalIgnoreCase) Then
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
                If lowPriority Then
                    Try
                        proc.PriorityClass = ProcessPriorityClass.BelowNormal
                    Catch
                    End Try
                End If
                Try
                    proc.StandardInput.Close()
                Catch
                End Try

                Dim timeoutSec As Integer = If(lowPriority, 25, 45)
                Using timeoutCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct)
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSec))

                    Dim readOutTask As Task = Task.Run(Async Function()
                                                           While True
                                                               Dim line As String = Await proc.StandardOutput.ReadLineAsync().ConfigureAwait(False)
                                                               If line Is Nothing Then Exit While
                                                               ' マルチスレッド競合を防ぐため排他ロックを取得する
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
                                                               ' マルチスレッド競合を防ぐため排他ロックを取得する
                                                               SyncLock outputBuilder
                                                                   outputBuilder.AppendLine(line)
                                                               End SyncLock
                                                               If onLog IsNot Nothing Then onLog("[STDERR] " & line)
                                                           End While
                                                       End Function)

                    Try
                        Await proc.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(False)
                        Await Task.WhenAny(Task.WhenAll(readOutTask, readErrTask), Task.Delay(300)).ConfigureAwait(False)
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

        ''' <summary>
        ''' Diagについて処理内容や診断情報をログへ出力する。
        ''' </summary>
        Private Shared Sub LogDiag(cfg As AppConfig, msg As String, onLog As Action(Of String))
            If onLog IsNot Nothing Then onLog(msg)
            AppLogger.Write("MegaService", msg)
            If cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.MegaLogPath) Then
                Try
                    ' マルチスレッド競合を防ぐため排他ロックを取得する
                    SyncLock _megaLogLock
                        Dim dir As String = Path.GetDirectoryName(cfg.MegaLogPath)
                        If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then Directory.CreateDirectory(dir)
                        File.AppendAllText(cfg.MegaLogPath, String.Format("[{0:yyyy/MM/dd HH:mm:ss}] {1}{2}", DateTime.Now, msg, ControlChars.CrLf), EncodingHelper.Utf8NoBom)
                    End SyncLock
                Catch
                End Try
            End If
        End Sub
    End Class

End Namespace
