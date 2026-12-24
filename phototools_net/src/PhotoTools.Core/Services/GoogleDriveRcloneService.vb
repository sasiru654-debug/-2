Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GoogleDriveRcloneService.vb
'   rclone（rclone link / listremotes / lsd）を呼び出してローカルパスから Google ドライブのリモートパスへ変換・共有リンク取得・接続診断を行うサービス。
' ============================================================================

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
    ''' Google ドライブ共有リンク取得サービス（rclone CLI 連携：UTF-8ストリーミング・即時キャンセル・接続診断対応）。
    ''' </summary>
    Public NotInheritable Class GoogleDriveRcloneService
        Private Sub New()
        End Sub

        Public Const RcloneDownloadUrl As String = "https://rclone.org/downloads/"

        Private Shared ReadOnly _googleDriveUrlRegex As New Regex("(https?://(?:drive|docs)\.google\.com/[^\s\r\n""'<>)\]\},;]+)", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
        Private Shared ReadOnly _rcloneCliGate As New SemaphoreSlim(1, 1)

        ''' <summary>
        ''' 出力テキストから Google ドライブ共有 URL を安全に抽出する。
        ''' </summary>
        Public Shared Function ExtractShareUrl(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return String.Empty
            Dim m As Match = _googleDriveUrlRegex.Match(text)
            If m.Success Then
                Return m.Groups(1).Value.TrimEnd(")"c, "]"c, "}"c, ">"c, """"c, "'"c, ","c, ";"c, "."c)
            End If
            Return String.Empty
        End Function

        ''' <summary>
        ''' rclone リモート名から末尾コロンと空白を除去して正規化する（例: "gdrive:" -> "gdrive"）。
        ''' </summary>
        Public Shared Function NormalizeRemoteName(rawRemote As String) As String
            If String.IsNullOrWhiteSpace(rawRemote) Then Return String.Empty
            Return rawRemote.Trim().TrimEnd(":"c).Trim()
        End Function

        ''' <summary>
        ''' rclone.exe の実行パスを設定値・PATH・標準配置先から解決する。見つからない場合は空文字を返す。
        ''' </summary>
        Public Shared Function ResolveRcloneExePath(Optional configuredPath As String = "") As String
            Dim direct As String = If(configuredPath, "").Trim().Trim(""""c)
            If Not String.IsNullOrWhiteSpace(direct) Then
                If File.Exists(direct) Then Return direct
                If Directory.Exists(direct) Then
                    Dim inDir As String = Path.Combine(direct, "rclone.exe")
                    If File.Exists(inDir) Then Return inDir
                End If
            End If

            ' 1. PATH 環境変数を検索
            Try
                Dim pathEnv As String = Environment.GetEnvironmentVariable("PATH")
                If Not String.IsNullOrWhiteSpace(pathEnv) Then
                    For Each dirRaw In pathEnv.Split(";"c)
                        Dim d As String = If(dirRaw, "").Trim().Trim(""""c)
                        If String.IsNullOrWhiteSpace(d) Then Continue For
                        Try
                            Dim cand As String = Path.Combine(d, "rclone.exe")
                            If File.Exists(cand) Then Return cand
                        Catch
                        End Try
                    Next
                End If
            Catch
            End Try

            ' 2. よくある配置先を検索
            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            Dim userProf As String = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            Dim progFiles As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            Dim appDir As String = AppDomain.CurrentDomain.BaseDirectory

            Dim commonCandidates As String() = {
                Path.Combine(appDir, "rclone.exe"),
                Path.Combine(localApp, "Microsoft\WinGet\Links\rclone.exe"),
                Path.Combine(userProf, "scoop\shims\rclone.exe"),
                Path.Combine(localApp, "rclone\rclone.exe"),
                Path.Combine(userProf, "rclone\rclone.exe"),
                "C:\rclone\rclone.exe",
                Path.Combine(progFiles, "rclone\rclone.exe"),
                "C:\ProgramData\chocolatey\bin\rclone.exe"
            }

            For Each cand In commonCandidates
                Try
                    If Not String.IsNullOrWhiteSpace(cand) AndAlso File.Exists(cand) Then
                        Return cand
                    End If
                Catch
                End Try
            Next

            Return String.Empty
        End Function

        ''' <summary>
        ''' AppConfig から rclone.exe パスを解決する。
        ''' </summary>
        Public Shared Function ResolveRcloneExePath(cfg As AppConfig) As String
            Return ResolveRcloneExePath(If(cfg IsNot Nothing, cfg.RcloneExePath, ""))
        End Function

        ''' <summary>
        ''' ローカルフォルダパスから rclone のターゲットパス候補（例: "gdrive:写真/現像後/2026_05_01/モデルA"）一覧を解決する。
        ''' </summary>
        Public Shared Function ResolveRemoteTargetCandidates(folderPath As String, cfg As AppConfig) As List(Of String)
            Dim list As New List(Of String)()
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(folderPath) Then Return list

            Dim remoteName As String = NormalizeRemoteName(cfg.GoogleDriveRcloneRemote)
            If String.IsNullOrWhiteSpace(remoteName) Then Return list

            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim normFolder As String = ConfigService.NormalizeDirPath(folderPath)
            Dim remoteRoot As String = If(cfg.GoogleDriveRemoteRoot, "").Replace("\"c, "/"c).Trim().Trim("/"c)

            Dim bases As New List(Of String)()
            Dim addBase As Action(Of String) =
                Sub(raw As String)
                    Dim nb As String = ConfigService.NormalizeDirPath(raw)
                    If String.IsNullOrWhiteSpace(nb) Then Return
                    If Not bases.Exists(Function(x) String.Equals(x, nb, StringComparison.OrdinalIgnoreCase)) Then
                        bases.Add(nb)
                    End If
                End Sub

            ' ローカル同期ルート設定を最優先し、未設定・一致しない場合は現像後／取込ルートをフォールバック参照
            addBase(cfg.GoogleDriveLocalSyncRoot)
            If cfg.EnableDevelopWorkflow Then addBase(cfg.DevelopedRoot)
            addBase(cfg.ImportRoot1)
            If cfg.IsWorkingStageEnabled Then addBase(cfg.ImportRoot2)

            For Each b In bases
                Dim rel As String = Nothing
                If String.Equals(normFolder, b, StringComparison.OrdinalIgnoreCase) Then
                    rel = ""
                Else
                    Dim prefix As String = If(b.EndsWith("\"), b, b & "\")
                    If normFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then
                        rel = normFolder.Substring(prefix.Length).TrimStart("\"c).Replace("\"c, "/"c).Trim("/"c)
                    End If
                End If

                If rel IsNot Nothing Then
                    Dim combinedPath As String
                    If String.IsNullOrWhiteSpace(remoteRoot) Then
                        combinedPath = rel
                    ElseIf String.IsNullOrWhiteSpace(rel) Then
                        combinedPath = remoteRoot
                    Else
                        combinedPath = remoteRoot & "/" & rel
                    End If
                    Dim targetSpec As String = remoteName & ":" & combinedPath
                    If seen.Add(targetSpec) Then list.Add(targetSpec)
                End If
            Next

            Return list
        End Function

        ''' <summary>
        ''' rclone listremotes を実行し、登録済みのリモート名一覧（末尾コロン除去済み）を取得する。
        ''' </summary>
        Public Shared Async Function ListRemotesAsync(rcloneExePath As String, ct As CancellationToken) As Task(Of Tuple(Of Boolean, List(Of String), String))
            Dim remotes As New List(Of String)()
            Dim exe As String = ResolveRcloneExePath(rcloneExePath)
            If String.IsNullOrWhiteSpace(exe) Then
                Return Tuple.Create(False, remotes, "rclone.exe が見つかりません。rclone を導入するか実行パスを指定してください。")
            End If

            Try
                Dim runRes As Tuple(Of Integer, String) = Await RunRcloneProcessAsync(exe, "listremotes", Nothing, ct, 15).ConfigureAwait(False)
                If runRes.Item1 <> 0 Then
                    Return Tuple.Create(False, remotes, "rclone listremotes の実行に失敗しました: " & runRes.Item2.Trim())
                End If
                For Each rawLine In runRes.Item2.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                    Dim nm As String = NormalizeRemoteName(rawLine)
                    If Not String.IsNullOrWhiteSpace(nm) AndAlso Not remotes.Exists(Function(x) String.Equals(x, nm, StringComparison.OrdinalIgnoreCase)) Then
                        remotes.Add(nm)
                    End If
                Next
                Return Tuple.Create(True, remotes, "")
            Catch ex As OperationCanceledException
                Return Tuple.Create(False, remotes, "キャンセルされました。")
            Catch ex As Exception
                AppLogger.WriteError("GoogleDriveRcloneService", ex, "ListRemotesAsync")
                Return Tuple.Create(False, remotes, ex.Message)
            End Try
        End Function

        ''' <summary>
        ''' 設定された rclone.exe・リモート名・Googleドライブ基準パスの疎通テストを実行する。
        ''' </summary>
        Public Shared Async Function TestConnectionAsync(rcloneExePath As String, remoteNameRaw As String, remoteRootRaw As String, ct As CancellationToken) As Task(Of Tuple(Of Boolean, String))
            Dim exe As String = ResolveRcloneExePath(rcloneExePath)
            If String.IsNullOrWhiteSpace(exe) Then
                Return Tuple.Create(False, "rclone.exe が見つかりません。rclone をインストールするか、実行ファイルパスを指定してください。")
            End If

            Dim remoteName As String = NormalizeRemoteName(remoteNameRaw)
            If String.IsNullOrWhiteSpace(remoteName) Then
                Return Tuple.Create(False, "rclone リモート名が未入力です。「リモート自動検出」または「rclone初期設定を開く」から設定してください。")
            End If

            Dim listRes As Tuple(Of Boolean, List(Of String), String) = Await ListRemotesAsync(exe, ct).ConfigureAwait(False)
            If Not listRes.Item1 Then
                Return Tuple.Create(False, listRes.Item3)
            End If
            If Not listRes.Item2.Exists(Function(r) String.Equals(r, remoteName, StringComparison.OrdinalIgnoreCase)) Then
                Dim available As String = If(listRes.Item2.Count > 0, String.Join(", ", listRes.Item2), "（未登録）")
                Return Tuple.Create(False, String.Format("リモート「{0}」は rclone に登録されていません。登録済みリモート: {1}", remoteName, available))
            End If

            Dim remoteRoot As String = If(remoteRootRaw, "").Replace("\"c, "/"c).Trim().Trim("/"c)
            Dim targetSpec As String = remoteName & ":" & remoteRoot
            Dim safeSpec As String = targetSpec.Replace("""", "")

            Try
                Dim runRes As Tuple(Of Integer, String) = Await RunRcloneProcessAsync(exe, String.Format("lsd ""{0}"" --max-depth 1", safeSpec), Nothing, ct, 25).ConfigureAwait(False)
                If runRes.Item1 = 0 Then
                    Dim dirCount As Integer = 0
                    For Each ln In runRes.Item2.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                        If Not String.IsNullOrWhiteSpace(ln) Then dirCount += 1
                    Next
                    Return Tuple.Create(True, String.Format("接続成功！ ({0} / 直下フォルダ {1} 件を確認 / 使用: {2})", targetSpec, dirCount, exe))
                End If

                Dim diag As String = BuildFriendlyErrorDiagnosis(runRes.Item2, targetSpec)
                Return Tuple.Create(False, diag)
            Catch ex As OperationCanceledException
                Return Tuple.Create(False, "接続テストがキャンセルされました。")
            Catch ex As Exception
                AppLogger.WriteError("GoogleDriveRcloneService", ex, "TestConnectionAsync")
                Return Tuple.Create(False, "接続テストで例外が発生しました: " & ex.Message)
            End Try
        End Function

        ''' <summary>
        ''' 指定ローカルフォルダに対応する Google ドライブ共有リンクを rclone link で取得する。
        ''' </summary>
        Public Shared Async Function GetOrCreateShareLinkAsync(folderPath As String, cfg As AppConfig, onLog As Action(Of String), ct As CancellationToken) As Task(Of GoogleDriveLinkResult)
            Dim res As New GoogleDriveLinkResult()
            If cfg Is Nothing OrElse Not cfg.IsGoogleDriveEnabled Then
                res.Diagnostics = "Googleドライブ連携が OFF です。設定画面から ON にしてください。"
                Return res
            End If

            Dim exe As String = ResolveRcloneExePath(cfg)
            If String.IsNullOrWhiteSpace(exe) Then
                res.Diagnostics = "rclone.exe が見つかりません。設定画面「Googleドライブ連携」で rclone.exe のパスを確認してください。"
                LogDiag(res.Diagnostics, onLog)
                Return res
            End If

            Dim remoteName As String = NormalizeRemoteName(cfg.GoogleDriveRcloneRemote)
            If String.IsNullOrWhiteSpace(remoteName) Then
                res.Diagnostics = "rclone リモート名が未設定です。設定画面「Googleドライブ連携」でリモート名を設定してください。"
                LogDiag(res.Diagnostics, onLog)
                Return res
            End If

            Dim candidates As List(Of String) = ResolveRemoteTargetCandidates(folderPath, cfg)
            If candidates.Count = 0 Then
                res.Diagnostics = String.Format("対象フォルダがローカル同期ルート配下に見つかりません。{0}対象: {1}{0}設定画面「Googleドライブ連携」のローカル同期ルートを確認してください。", ControlChars.CrLf, folderPath)
                LogDiag(res.Diagnostics, onLog)
                Return res
            End If

            Dim gateAcquired As Boolean = False
            Try
                Await _rcloneCliGate.WaitAsync(ct).ConfigureAwait(False)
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

                    LogDiag("Googleドライブ共有リンク取得 (rclone link): " & cand, onLog)
                    Dim safeCand As String = cand.Replace("""", "")
                    Dim runRes As Tuple(Of Integer, String) = Await RunRcloneProcessAsync(exe, String.Format("link ""{0}""", safeCand), onLog, ct, 45).ConfigureAwait(False)
                    Dim url As String = ExtractShareUrl(runRes.Item2)
                    If Not String.IsNullOrWhiteSpace(url) Then
                        res.Success = True
                        res.ShareUrl = url
                        res.UsedTarget = cand
                        LogDiag("Googleドライブ共有リンク取得成功: " & url, onLog)
                        Return res
                    End If

                    sbDiag.AppendLine("[" & cand & "] " & BuildFriendlyErrorDiagnosis(runRes.Item2, cand))
                Next

                res.Diagnostics = "Googleドライブ共有リンクを取得できませんでした。" & ControlChars.CrLf & sbDiag.ToString().TrimEnd()
                LogDiag(res.Diagnostics, onLog)
                Return res
            Catch ex As OperationCanceledException
                res.Cancelled = True
                res.Diagnostics = "ユーザーによりキャンセルされました。"
                Return res
            Catch ex As Exception
                AppLogger.WriteError("GoogleDriveRcloneService", ex, "GetOrCreateShareLinkAsync")
                res.Diagnostics = "Googleドライブ共有リンク取得中に例外が発生しました: " & ex.Message
                LogDiag(res.Diagnostics, onLog)
                Return res
            Finally
                If gateAcquired Then
                    Try
                        _rcloneCliGate.Release()
                    Catch
                    End Try
                End If
            End Try
        End Function

        ''' <summary>
        ''' rclone の対話初期設定ウィザード（rclone config）をコマンドプロンプトで起動する。
        ''' </summary>
        Public Shared Function LaunchInteractiveRcloneConfig(rcloneExePath As String, ByRef errorMessage As String) As Boolean
            errorMessage = ""
            Dim exe As String = ResolveRcloneExePath(rcloneExePath)
            If String.IsNullOrWhiteSpace(exe) Then
                errorMessage = "rclone.exe が見つかりません。先に rclone をインストールするか、実行ファイルパスを指定してください。"
                Return False
            End If
            Try
                Dim comSpec As String = Environment.GetEnvironmentVariable("ComSpec")
                Dim psi As New ProcessStartInfo() With {
                    .FileName = If(String.IsNullOrWhiteSpace(comSpec), "cmd.exe", comSpec),
                    .Arguments = String.Format("/k """"{0}"" config""", exe.Replace("""", "")),
                    .UseShellExecute = True
                }
                Process.Start(psi)
                Return True
            Catch ex As Exception
                errorMessage = "rclone config の起動に失敗しました: " & ex.Message
                AppLogger.WriteError("GoogleDriveRcloneService", ex, "LaunchInteractiveRcloneConfig")
                Return False
            End Try
        End Function

        Private Shared Function BuildFriendlyErrorDiagnosis(rawOutput As String, targetSpec As String) As String
            Dim s As String = If(rawOutput, "").Trim()
            If s.IndexOf("directory not found", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               s.IndexOf("object not found", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               s.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return String.Format("Googleドライブ上にフォルダが見つかりません ({0})。パソコン版Googleドライブの同期完了やリモート基準パスを確認してください。", targetSpec)
            End If
            If s.IndexOf("couldn't fetch token", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               s.IndexOf("invalid_grant", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               s.IndexOf("token expired", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               s.IndexOf("unauthorized", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return "rclone の Google 認証トークンが期限切れまたは未認証です。「rclone初期設定を開く」で再認証（rclone config reconnect）してください。"
            End If
            If s.IndexOf("didn't find section in config file", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return "指定されたリモート名が rclone.conf に存在しません。「リモート自動検出」から正しいリモートを選択してください。"
            End If
            If String.IsNullOrWhiteSpace(s) Then
                Return "rclone から応答がありませんでした (" & targetSpec & ")。"
            End If
            Return s
        End Function

        Private Shared Async Function RunRcloneProcessAsync(rcloneExe As String, arguments As String, onLog As Action(Of String), ct As CancellationToken, timeoutSeconds As Integer) As Task(Of Tuple(Of Integer, String))
            Dim psi As New ProcessStartInfo() With {
                .FileName = rcloneExe,
                .Arguments = arguments,
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .RedirectStandardInput = True,
                .StandardOutputEncoding = EncodingHelper.Utf8NoBom,
                .StandardErrorEncoding = EncodingHelper.Utf8NoBom
            }

            Dim outputBuilder As New StringBuilder()
            Dim exitCode As Integer = -1
            Using proc As New Process() With {.StartInfo = psi}
                proc.Start()
                Try
                    proc.StandardInput.Close()
                Catch
                End Try

                Using timeoutCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct)
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, timeoutSeconds)))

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
                        Await Task.WhenAny(Task.WhenAll(readOutTask, readErrTask), Task.Delay(300)).ConfigureAwait(False)
                        exitCode = proc.ExitCode
                    Catch ex As OperationCanceledException
                        Try
                            If Not proc.HasExited Then proc.Kill(True)
                        Catch
                        End Try
                        If ct.IsCancellationRequested Then Throw
                    End Try
                End Using
            End Using

            Return Tuple.Create(exitCode, outputBuilder.ToString())
        End Function

        Private Shared Sub LogDiag(msg As String, onLog As Action(Of String))
            If onLog IsNot Nothing Then onLog(msg)
            AppLogger.Write("GoogleDriveRcloneService", msg)
        End Sub
    End Class

End Namespace
