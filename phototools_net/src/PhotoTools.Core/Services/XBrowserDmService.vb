Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 XBrowserDmService.vb
'   Chrome/Edge の専用プロファイルと CDP/Playwright 連携により、X（旧Twitter）の DM 送信画面へ送付文面を安全に自動入力するサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Net.Http
Imports System.Net.WebSockets
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports System.Threading.Tasks
Imports Microsoft.Win32
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' X（旧Twitter）・ブラウザ・DM・結果（XBrowserDmResult）を表すクラス。
    ''' </summary>
    Public Class XBrowserDmResult
        Public Property Success As Boolean = False
        Public Property Canceled As Boolean = False
        Public Property OpenedProfileOnly As Boolean = False
        Public Property LoginRequired As Boolean = False
        Public Property UsedBrowserPath As String = ""
        Public Property TargetHandle As String = ""
        Public Property FinalUrl As String = ""
        Public Property Message As String = ""
        Public Property DiagnosticText As String = ""
    End Class

    ''' <summary>
    ''' X（旧Twitter）・ブラウザ・Resolved・写真情報（XBrowserResolvedInfo）を表すクラス。
    ''' </summary>
    Public Class XBrowserResolvedInfo
        Public Property BrowserKind As String = ""
        Public Property DisplayName As String = ""
        Public Property ExePath As String = ""
    End Class

    ''' <summary>
    ''' Google Chrome / Microsoft Edge の実ブラウザを Chrome DevTools Protocol (CDP) で操作し、
    ''' 指定した X アカウントのプロフィール → DM 画面を開き、メッセージ入力欄へ自動貼り付けするサービス。
    ''' 誤送信防止のため、送信ボタン押下や Enter 送信は一切行わず、貼り付け完了状態でブラウザを前面表示して終了します。
    ''' </summary>
    Public NotInheritable Class XBrowserDmService
        ''' <summary>
        ''' 静的ユーティリティクラス XBrowserDmService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _http As New HttpClient() With {
            .Timeout = TimeSpan.FromSeconds(5)
        }

        Public Const DefaultDebugPort As Integer = 9322
        Public Const BrowserTypeAuto As String = "Auto"
        Public Const BrowserTypeChrome As String = "Chrome"
        Public Const BrowserTypeEdge As String = "Edge"

        ''' <summary>
        ''' ブラウザ・Typeについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeBrowserType(rawType As String) As String
            Dim s As String = If(rawType, "").Trim()
            If String.Equals(s, BrowserTypeChrome, StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(s, "Google Chrome", StringComparison.OrdinalIgnoreCase) Then
                Return BrowserTypeChrome
            End If
            If String.Equals(s, BrowserTypeEdge, StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(s, "Microsoft Edge", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(s, "msedge", StringComparison.OrdinalIgnoreCase) Then
                Return BrowserTypeEdge
            End If
            Return BrowserTypeAuto
        End Function

        ''' <summary>
        ''' ブラウザ・プロファイル・ディレクトリについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetBrowserProfileDir(Optional browserKind As String = BrowserTypeChrome) As String
            Dim folderName As String = If(String.Equals(browserKind, BrowserTypeEdge, StringComparison.OrdinalIgnoreCase),
                                          "x_dm_profile_edge",
                                          "x_dm_profile_chrome")
            Dim dir As String = Path.Combine(ConfigService.GetPersistentAppDataDir(), folderName)
            If Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Return dir
        End Function

        ''' <summary>
        ''' ハンドル・URLについて表記ゆれ・パス形式を正規化する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function NormalizeHandleForUrl(rawXAccount As String) As String
            Dim norm As String = PhotoInfoService.NormalizeXAccount(rawXAccount)
            If String.IsNullOrWhiteSpace(norm) Then Return ""
            Return norm.Trim().TrimStart("@"c)
        End Function

        ''' <summary>
        ''' Chrome・実行ファイル・パスが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindChromeExePath() As String
            Dim candidates As New List(Of String)()
            Dim pf As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            Dim pf86 As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)

            If Not String.IsNullOrWhiteSpace(pf) Then
                candidates.Add(Path.Combine(pf, "Google", "Chrome", "Application", "chrome.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(pf86) Then
                candidates.Add(Path.Combine(pf86, "Google", "Chrome", "Application", "chrome.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(localApp) Then
                candidates.Add(Path.Combine(localApp, "Google", "Chrome", "Application", "chrome.exe"))
            End If

            Dim regPath As String = ReadAppPathFromRegistry("chrome.exe")
            If Not String.IsNullOrWhiteSpace(regPath) Then
                candidates.Add(regPath)
            End If

            For Each cand In candidates
                If Not String.IsNullOrWhiteSpace(cand) AndAlso File.Exists(cand) Then
                    Return cand
                End If
            Next
            Return ""
        End Function

        ''' <summary>
        ''' Edge・実行ファイル・パスが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindEdgeExePath() As String
            Dim candidates As New List(Of String)()
            Dim pf86 As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            Dim pf As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)

            If Not String.IsNullOrWhiteSpace(pf86) Then
                candidates.Add(Path.Combine(pf86, "Microsoft", "Edge", "Application", "msedge.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(pf) Then
                candidates.Add(Path.Combine(pf, "Microsoft", "Edge", "Application", "msedge.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(localApp) Then
                candidates.Add(Path.Combine(localApp, "Microsoft", "Edge", "Application", "msedge.exe"))
            End If

            Dim regPath As String = ReadAppPathFromRegistry("msedge.exe")
            If Not String.IsNullOrWhiteSpace(regPath) Then
                candidates.Add(regPath)
            End If

            For Each cand In candidates
                If Not String.IsNullOrWhiteSpace(cand) AndAlso File.Exists(cand) Then
                    Return cand
                End If
            Next
            Return ""
        End Function

        ''' <summary>
        ''' アプリ・パス・レジストリについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadAppPathFromRegistry(exeName As String) As String
            Dim subKey As String = "SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" & exeName
            Dim roots As RegistryKey() = {Registry.LocalMachine, Registry.CurrentUser}
            For Each root In roots
                Try
                    Using k As RegistryKey = root.OpenSubKey(subKey, writable:=False)
                        If k IsNot Nothing Then
                            Dim valObj As Object = k.GetValue(Nothing)
                            If valObj IsNot Nothing Then
                                Dim p As String = valObj.ToString().Trim().Trim(""""c)
                                If Not String.IsNullOrWhiteSpace(p) AndAlso File.Exists(p) Then
                                    Return p
                                End If
                            End If
                        End If
                    End Using
                Catch
                End Try
            Next
            Return ""
        End Function

        ''' <summary>
        ''' ブラウザについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveBrowser(Optional browserType As String = BrowserTypeAuto,
                                              Optional configuredExePath As String = "") As XBrowserResolvedInfo
            Dim configured As String = If(configuredExePath, "").Trim().Trim(""""c)
            If Not String.IsNullOrWhiteSpace(configured) AndAlso File.Exists(configured) Then
                Dim fileName As String = Path.GetFileName(configured)
                If fileName.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   fileName.IndexOf("edge", StringComparison.OrdinalIgnoreCase) >= 0 Then
                    Return New XBrowserResolvedInfo() With {
                        .BrowserKind = BrowserTypeEdge,
                        .DisplayName = "Microsoft Edge",
                        .ExePath = configured
                    }
                End If
                Return New XBrowserResolvedInfo() With {
                    .BrowserKind = BrowserTypeChrome,
                    .DisplayName = If(fileName.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0, "Google Chrome", Path.GetFileNameWithoutExtension(configured)),
                    .ExePath = configured
                }
            End If

            Dim normType As String = NormalizeBrowserType(browserType)
            If normType = BrowserTypeChrome Then
                Dim chromePath As String = FindChromeExePath()
                If Not String.IsNullOrWhiteSpace(chromePath) Then
                    Return New XBrowserResolvedInfo() With {
                        .BrowserKind = BrowserTypeChrome,
                        .DisplayName = "Google Chrome",
                        .ExePath = chromePath
                    }
                End If
                Return New XBrowserResolvedInfo() With {.BrowserKind = BrowserTypeChrome, .DisplayName = "Google Chrome", .ExePath = ""}
            End If

            If normType = BrowserTypeEdge Then
                Dim edgePath As String = FindEdgeExePath()
                If Not String.IsNullOrWhiteSpace(edgePath) Then
                    Return New XBrowserResolvedInfo() With {
                        .BrowserKind = BrowserTypeEdge,
                        .DisplayName = "Microsoft Edge",
                        .ExePath = edgePath
                    }
                End If
                Return New XBrowserResolvedInfo() With {.BrowserKind = BrowserTypeEdge, .DisplayName = "Microsoft Edge", .ExePath = ""}
            End If

            ' Auto: Chrome 優先 → Edge フォールバック
            Dim autoChrome As String = FindChromeExePath()
            If Not String.IsNullOrWhiteSpace(autoChrome) Then
                Return New XBrowserResolvedInfo() With {
                    .BrowserKind = BrowserTypeChrome,
                    .DisplayName = "Google Chrome",
                    .ExePath = autoChrome
                }
            End If

            Dim autoEdge As String = FindEdgeExePath()
            If Not String.IsNullOrWhiteSpace(autoEdge) Then
                Return New XBrowserResolvedInfo() With {
                    .BrowserKind = BrowserTypeEdge,
                    .DisplayName = "Microsoft Edge",
                    .ExePath = autoEdge
                }
            End If

            Return New XBrowserResolvedInfo() With {.BrowserKind = BrowserTypeChrome, .DisplayName = "Google Chrome / Microsoft Edge", .ExePath = ""}
        End Function

        ''' <summary>
        ''' ブラウザ・実行ファイル・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveBrowserExePath(Optional configuredExePath As String = "",
                                                     Optional browserType As String = BrowserTypeAuto) As String
            Return ResolveBrowser(browserType, configuredExePath).ExePath
        End Function

        ''' <summary>
        ''' ブラウザ・Not・Found・送付メッセージについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildBrowserNotFoundMessage(browserType As String) As String
            Dim normType As String = NormalizeBrowserType(browserType)
            If normType = BrowserTypeChrome Then
                Return "Google Chrome が見つかりませんでした。設定画面で Microsoft Edge または「自動検出」に切り替えるか、chrome.exe を指定してください。"
            End If
            If normType = BrowserTypeEdge Then
                Return "Microsoft Edge が見つかりませんでした。設定画面で Google Chrome または「自動検出」に切り替えるか、msedge.exe を指定してください。"
            End If
            Return "Google Chrome / Microsoft Edge が見つかりませんでした。設定画面の「フォルダ・台帳パス」タブでブラウザ (.exe) を指定してください。"
        End Function

        ''' <summary>
        ''' PhotoTools 専用の X 連携ブラウザプロファイル（Chrome / Edge）で x.com を開き、初回ログイン確認を行う。
        ''' </summary>
        Public Shared Async Function OpenBrowserForLoginAsync(cfg As AppConfig,
                                                              Optional statusCallback As Action(Of String) = Nothing,
                                                              Optional ct As CancellationToken = Nothing) As Task(Of XBrowserDmResult)
            Dim res As New XBrowserDmResult()
            Dim browserType As String = If(cfg IsNot Nothing, cfg.XBrowserType, BrowserTypeAuto)
            Dim browserInfo As XBrowserResolvedInfo = ResolveBrowser(browserType, If(cfg IsNot Nothing, cfg.XBrowserExePath, ""))
            res.UsedBrowserPath = browserInfo.ExePath

            If String.IsNullOrWhiteSpace(browserInfo.ExePath) Then
                res.Message = BuildBrowserNotFoundMessage(browserType)
                Return res
            End If

            Dim port As Integer = ResolveDebugPort(cfg, browserInfo.BrowserKind)

            Try
                ReportStatus(statusCallback, String.Format("{0} を起動しています...", browserInfo.DisplayName))
                Dim targetInfo As CdpPageTarget = Await EnsureBrowserAndPageTargetAsync(browserInfo, port, "https://x.com/home", ct).ConfigureAwait(False)
                If targetInfo Is Nothing OrElse String.IsNullOrWhiteSpace(targetInfo.WebSocketDebuggerUrl) Then
                    res.Message = String.Format("{0} の接続準備に失敗しました。", browserInfo.DisplayName)
                    Return res
                End If

                Using cdp As New CdpClient()
                    Await cdp.ConnectAsync(targetInfo.WebSocketDebuggerUrl, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Page.enable", Nothing, ct).ConfigureAwait(False)
                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                    If String.IsNullOrWhiteSpace(targetInfo.Url) OrElse
                       (targetInfo.Url.IndexOf("x.com", StringComparison.OrdinalIgnoreCase) < 0 AndAlso
                        targetInfo.Url.IndexOf("twitter.com", StringComparison.OrdinalIgnoreCase) < 0) Then
                        Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", "https://x.com/home"}}, ct).ConfigureAwait(False)
                    End If
                End Using

                res.Success = True
                res.FinalUrl = "https://x.com/home"
                res.Message = String.Format("PhotoTools 専用の {0} プロファイルで X を開きました。未ログインの場合はこのウィンドウで一度だけ X にログインしてください（普段のブラウザとは独立した専用プロファイルのため初回ログインが必要ですが、次回以降はログイン状態が保持されます）。", browserInfo.DisplayName)
                Return res
            Catch ex As OperationCanceledException
                res.Canceled = True
                res.Message = "操作がキャンセルされました。"
                Return res
            Catch ex As Exception
                AppLogger.WriteError("XBrowserDmService", ex, "OpenBrowserForLoginAsync")
                res.Message = String.Format("{0} の起動に失敗しました: {1}", browserInfo.DisplayName, ex.Message)
                Return res
            End Try
        End Function

        ''' <summary>
        ''' 現在開いている X 連携専用ブラウザのターゲット一覧・URL・DOM 要素（下部バー／入力欄／iframe）を解析レポートとして取得する。
        ''' </summary>
        Public Shared Async Function CaptureCurrentBrowserDiagnosticAsync(cfg As AppConfig,
                                                                          Optional ct As CancellationToken = Nothing) As Task(Of String)
            Dim browserType As String = If(cfg IsNot Nothing, cfg.XBrowserType, BrowserTypeAuto)
            Dim browserInfo As XBrowserResolvedInfo = ResolveBrowser(browserType, If(cfg IsNot Nothing, cfg.XBrowserExePath, ""))
            Dim port As Integer = ResolveDebugPort(cfg, browserInfo.BrowserKind)
            Dim trace As New List(Of String)()
            trace.Add(String.Format("ManualCapture Browser={0}, Port={1}", browserInfo.DisplayName, port))

            Dim allTargets As List(Of CdpPageTarget) = Await TryListAllTargetsAsync(port, ct).ConfigureAwait(False)
            If allTargets Is Nothing OrElse allTargets.Count = 0 Then
                Return "X 連携専用ブラウザ（ポート " & port.ToString() & "）が起動していないか、CDP に接続できませんでした。"
            End If

            Dim pick As CdpPageTarget = Nothing
            For Each t In allTargets
                Dim u As String = If(t.Url, "").ToLowerInvariant()
                If u.Contains("/messages") OrElse u.Contains("/i/chat") OrElse u.Contains("chat.x.com") OrElse u.Contains("/chat/") Then
                    pick = t
                    Exit For
                End If
            Next
            If pick Is Nothing Then
                For Each t In allTargets
                    Dim u As String = If(t.Url, "").ToLowerInvariant()
                    If u.Contains("x.com") OrElse u.Contains("twitter.com") Then
                        pick = t
                        Exit For
                    End If
                Next
            End If
            If pick Is Nothing Then pick = allTargets(0)

            Dim connected As Boolean = False
            Using cdp As New CdpClient()
                Try
                    Await cdp.ConnectAsync(pick.WebSocketDebuggerUrl, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Runtime.enable", Nothing, ct).ConfigureAwait(False)
                    connected = True
                    Dim probe As DomProbeResult = Await ProbeXPageStateAsync(cdp, "diag", ct).ConfigureAwait(False)
                    If probe IsNot Nothing Then
                        trace.Add(String.Format("LiveProbe state={0} cx={1} cy={2} url={3}", probe.State, probe.CenterX, probe.CenterY, probe.Url))
                    Else
                        trace.Add("LiveProbe=Nothing EvalErr=" & If(cdp.LastEvalError, ""))
                    End If
                Catch ex As Exception
                    trace.Add("CaptureError=" & ex.Message)
                End Try
                Return Await BuildDiagnosticReportAsync(If(connected, cdp, Nothing), port, pick, trace, ct).ConfigureAwait(False)
            End Using
        End Function

        ''' <summary>
        ''' 指定した X アカウントのプロフィールを開き、DM ボタンクリック → DM 入力欄フォーカス → メッセージ自動貼り付けまでを実行する。
        ''' 送信は一切行わず、確認待ちの状態でブラウザを前面表示して完了する。
        ''' </summary>
        Public Shared Async Function OpenDmAndPasteMessageAsync(rawXAccount As String,
                                                                messageText As String,
                                                                cfg As AppConfig,
                                                                Optional statusCallback As Action(Of String) = Nothing,
                                                                Optional ct As CancellationToken = Nothing) As Task(Of XBrowserDmResult)
            Dim res As New XBrowserDmResult()
            Dim handle As String = NormalizeHandleForUrl(rawXAccount)
            res.TargetHandle = handle

            If String.IsNullOrWhiteSpace(handle) Then
                res.Message = "送信先の X アカウント（@ID）が未登録です。被写体プロパティで X アカウントを設定してください。"
                Return res
            End If

            If String.IsNullOrWhiteSpace(messageText) Then
                res.Message = "貼り付けるメッセージが空です。"
                Return res
            End If

            Dim browserType As String = If(cfg IsNot Nothing, cfg.XBrowserType, BrowserTypeAuto)
            Dim browserInfo As XBrowserResolvedInfo = ResolveBrowser(browserType, If(cfg IsNot Nothing, cfg.XBrowserExePath, ""))
            res.UsedBrowserPath = browserInfo.ExePath

            If String.IsNullOrWhiteSpace(browserInfo.ExePath) Then
                res.Message = BuildBrowserNotFoundMessage(browserType)
                Return res
            End If

            Dim port As Integer = ResolveDebugPort(cfg, browserInfo.BrowserKind)
            Dim profileUrl As String = "https://x.com/" & Uri.EscapeDataString(handle)
            Dim cleanMsg As String = messageText.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf)

            Try
                ReportStatus(statusCallback, String.Format("{0} を準備しています（@{1}）...", browserInfo.DisplayName, handle))
                Dim targetInfo As CdpPageTarget = Await EnsureBrowserAndPageTargetAsync(browserInfo, port, profileUrl, ct).ConfigureAwait(False)
                If targetInfo Is Nothing OrElse String.IsNullOrWhiteSpace(targetInfo.WebSocketDebuggerUrl) Then
                    res.Message = String.Format("{0} へ接続できませんでした。別のプロセスがポート ({1}) を使用していないか確認してください。", browserInfo.DisplayName, port)
                    Return res
                End If

                Dim cdp As New CdpClient()
                Dim traceLog As New List(Of String)()
                traceLog.Add(String.Format("Start browser={0} port={1} targetType={2} initUrl={3}", browserInfo.DisplayName, port, targetInfo.Type, targetInfo.Url))
                Dim lastTraceSig As String = ""
                Try
                    Await cdp.ConnectAsync(targetInfo.WebSocketDebuggerUrl, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Page.enable", Nothing, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Runtime.enable", Nothing, ct).ConfigureAwait(False)
                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)

                    ReportStatus(statusCallback, String.Format("X プロフィールを開いています（@{0}）...", handle))
                    Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", profileUrl}}, ct).ConfigureAwait(False)
                    Await Task.Delay(900, ct).ConfigureAwait(False)

                    Dim dmButtonClicked As Boolean = False
                    Dim dmClickedAtUtc As DateTime? = Nothing
                    Dim placeholderClicked As Boolean = False
                    Dim waitingLoginNotified As Boolean = False
                    Dim waitingPinNotified As Boolean = False
                    Dim loginWasNeeded As Boolean = False
                    Dim profileLoadedNoDmSinceUtc As DateTime? = Nothing
                    Dim deadlineUtc As DateTime = DateTime.UtcNow.AddSeconds(45)

                    Dim composerX As Double = 0
                    Dim composerY As Double = 0
                    Dim composerIsTextarea As Boolean = False
                    Dim composerReady As Boolean = False

                    While DateTime.UtcNow < deadlineUtc
                        ct.ThrowIfCancellationRequested()

                        Dim probe As DomProbeResult = Nothing
                        Dim probeErr As String = ""
                        Try
                            probe = Await ProbeXPageStateAsync(cdp, handle, ct).ConfigureAwait(False)
                        Catch ex As OperationCanceledException
                            Throw
                        Catch ex As Exception
                            probe = Nothing
                            probeErr = ex.GetType().Name & ":" & ex.Message
                        End Try

                        Dim sig As String = If(probe IsNot Nothing,
                                               probe.State & "|" & probe.Url,
                                               "NULL|" & If(Not String.IsNullOrWhiteSpace(probeErr), probeErr, If(cdp.LastEvalError, "")))
                        If sig <> lastTraceSig Then
                            lastTraceSig = sig
                            traceLog.Add(String.Format("{0:HH:mm:ss} probe={1}", DateTime.Now, sig))
                        End If

                        ' DMボタン押下後に別タブまたは別プロセス iframe（/chat・/messages）が開いた・接続が切れた場合は自動切替
                        If dmButtonClicked AndAlso
                           (probe Is Nothing OrElse probe.State = "loading" OrElse probe.State = "profile_dm_button") AndAlso
                           dmClickedAtUtc.HasValue AndAlso (DateTime.UtcNow - dmClickedAtUtc.Value).TotalSeconds >= 2.0 Then
                            Dim switchedTarget As CdpPageTarget = Await TryFindChatPageTargetAsync(port, targetInfo.Id, ct).ConfigureAwait(False)
                            If switchedTarget IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(switchedTarget.WebSocketDebuggerUrl) Then
                                traceLog.Add(String.Format("{0:HH:mm:ss} switchTarget type={1} url={2}", DateTime.Now, switchedTarget.Type, switchedTarget.Url))
                                Try
                                    cdp.Dispose()
                                Catch
                                End Try
                                cdp = New CdpClient()
                                targetInfo = switchedTarget
                                Await cdp.ConnectAsync(targetInfo.WebSocketDebuggerUrl, ct).ConfigureAwait(False)
                                Try
                                    Await cdp.SendCommandAsync("Page.enable", Nothing, ct).ConfigureAwait(False)
                                Catch
                                End Try
                                Await cdp.SendCommandAsync("Runtime.enable", Nothing, ct).ConfigureAwait(False)
                                Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                                dmClickedAtUtc = DateTime.UtcNow
                                Await Task.Delay(500, ct).ConfigureAwait(False)
                                Continue While
                            End If
                        End If

                        If probe IsNot Nothing Then
                            res.FinalUrl = probe.Url

                            Select Case probe.State
                                Case "login_required"
                                    loginWasNeeded = True
                                    profileLoadedNoDmSinceUtc = Nothing
                                    If Not waitingLoginNotified Then
                                        waitingLoginNotified = True
                                        deadlineUtc = DateTime.UtcNow.AddMinutes(5)
                                        Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                                        Dim curUrlLower As String = If(probe.Url, "").ToLowerInvariant()
                                        If Not curUrlLower.Contains("/i/flow/login") AndAlso Not curUrlLower.Contains("/login") Then
                                            Try
                                                Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", "https://x.com/i/flow/login"}}, ct).ConfigureAwait(False)
                                            Catch
                                            End Try
                                        End If
                                        ReportStatus(statusCallback, "X 連携専用ブラウザが未ログインです。開いたブラウザで X にログインしてください（初回のみ・次回以降は保持され、完了後に自動続行します）...")
                                    End If

                                Case "pin_required"
                                    profileLoadedNoDmSinceUtc = Nothing
                                    If Not waitingPinNotified Then
                                        waitingPinNotified = True
                                        deadlineUtc = DateTime.UtcNow.AddMinutes(3)
                                        Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                                        ReportStatus(statusCallback, "X チャットのパスコード（PIN）入力画面です。ブラウザで入力すると自動で貼り付けを続行します...")
                                    End If

                                Case "account_not_found"
                                    res.OpenedProfileOnly = True
                                    res.Message = String.Format("X アカウント「@{0}」が見つからないか凍結されています（メッセージはクリップボードにコピー済みです）。", handle)
                                    Return res

                                Case "composer_ready"
                                    composerX = probe.CenterX
                                    composerY = probe.CenterY
                                    composerIsTextarea = probe.IsTextarea
                                    composerReady = True
                                    traceLog.Add(String.Format("{0:HH:mm:ss} composer_ready cx={1} cy={2} isTa={3}", DateTime.Now, composerX, composerY, composerIsTextarea))
                                    Exit While

                                Case "composer_placeholder"
                                    ' X Chat の下部「メッセージ」欄が未フォーカスでプレースホルダーのみ検出された場合はクリックして起動
                                    If Not placeholderClicked Then
                                        placeholderClicked = True
                                        traceLog.Add(String.Format("{0:HH:mm:ss} click_placeholder cx={1} cy={2}", DateTime.Now, probe.CenterX, probe.CenterY))
                                        Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                                        Await DispatchMouseClickAsync(cdp, probe.CenterX, probe.CenterY, ct).ConfigureAwait(False)
                                        Await Task.Delay(450, ct).ConfigureAwait(False)
                                        Continue While
                                    Else
                                        ' 既にクリック済なら、その座標を直接入力欄として採用して貼り付けを試行
                                        composerX = probe.CenterX
                                        composerY = probe.CenterY
                                        composerIsTextarea = False
                                        composerReady = True
                                        traceLog.Add(String.Format("{0:HH:mm:ss} use_placeholder_coords cx={1} cy={2}", DateTime.Now, composerX, composerY))
                                        Exit While
                                    End If

                                Case "profile_dm_button"
                                    profileLoadedNoDmSinceUtc = Nothing
                                    If Not dmButtonClicked Then
                                        dmButtonClicked = True
                                        dmClickedAtUtc = DateTime.UtcNow
                                        traceLog.Add(String.Format("{0:HH:mm:ss} click_dm_btn cx={1} cy={2}", DateTime.Now, probe.CenterX, probe.CenterY))
                                        ReportStatus(statusCallback, String.Format("@{0} の DM ボタンをクリックしてトーク画面を開いています...", handle))
                                        Await DispatchMouseClickAsync(cdp, probe.CenterX, probe.CenterY, ct).ConfigureAwait(False)
                                        deadlineUtc = DateTime.UtcNow.AddSeconds(35)
                                        Await Task.Delay(700, ct).ConfigureAwait(False)
                                        Continue While
                                    End If

                                Case "profile_loaded_no_dm"
                                    If loginWasNeeded AndAlso Not IsUrlForHandle(probe.Url, handle) Then
                                        loginWasNeeded = False
                                        ReportStatus(statusCallback, String.Format("ログインを検知しました。@{0} のプロフィールへ移動します...", handle))
                                        Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", profileUrl}}, ct).ConfigureAwait(False)
                                        deadlineUtc = DateTime.UtcNow.AddSeconds(40)
                                        Await Task.Delay(900, ct).ConfigureAwait(False)
                                        Continue While
                                    End If

                                    If Not dmButtonClicked Then
                                        If Not profileLoadedNoDmSinceUtc.HasValue Then
                                            profileLoadedNoDmSinceUtc = DateTime.UtcNow
                                        ElseIf (DateTime.UtcNow - profileLoadedNoDmSinceUtc.Value).TotalSeconds >= 4.5 Then
                                            res.OpenedProfileOnly = True
                                            res.DiagnosticText = Await BuildDiagnosticReportAsync(cdp, port, targetInfo, traceLog, ct).ConfigureAwait(False)
                                            res.Message = String.Format("@{0} のプロフィールを開きましたが、DM ボタンが見つかりませんでした（DM 非公開・未フォロー等の可能性があります）。メッセージはクリップボードにコピー済みです。", handle)
                                            Return res
                                        End If
                                    End If

                                Case "logged_in_other"
                                    If loginWasNeeded Then
                                        loginWasNeeded = False
                                        ReportStatus(statusCallback, String.Format("ログイン完了を検知しました。@{0} のプロフィールを開きます...", handle))
                                        Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", profileUrl}}, ct).ConfigureAwait(False)
                                        deadlineUtc = DateTime.UtcNow.AddSeconds(40)
                                        Await Task.Delay(900, ct).ConfigureAwait(False)
                                        Continue While
                                    End If
                            End Select
                        End If

                        Await Task.Delay(500, ct).ConfigureAwait(False)
                    End While

                    If Not composerReady Then
                        traceLog.Add("TIMEOUT: composerReady=False")
                        res.DiagnosticText = Await BuildDiagnosticReportAsync(cdp, port, targetInfo, traceLog, ct).ConfigureAwait(False)
                        If Not String.IsNullOrWhiteSpace(res.DiagnosticText) Then
                            AppLogger.Write("XBrowserDmService", "X DM 入力欄未検出診断:" & ControlChars.CrLf & res.DiagnosticText, "WARN")
                        End If

                        res.OpenedProfileOnly = True
                        If loginWasNeeded Then
                            res.LoginRequired = True
                            res.Message = String.Format("X 連携専用ブラウザ（{0}）で X へのログインが完了しませんでした。" & ControlChars.CrLf &
                                                        "※ Chrome/Edge の仕様上、普段お使いのブラウザのログイン状態は共有できないため、専用プロファイル側で初回のみログインが必要です（一度ログインすると次回以降は保持されます）。" & ControlChars.CrLf &
                                                        "送付メッセージはクリップボードにコピー済みです。", browserInfo.DisplayName)
                        Else
                            res.Message = String.Format("@{0} の DM 入力欄を時間内に検出できませんでした。開いたブラウザで手動貼り付け（Ctrl+V）してください（メッセージはコピー済みです）。", handle)
                        End If
                        Return res
                    End If

                    ReportStatus(statusCallback, String.Format("@{0} の DM 入力欄へメッセージを貼り付けています...", handle))
                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)

                    Dim pasted As Boolean = Await PasteMessageIntoComposerAsync(cdp, composerX, composerY, composerIsTextarea, cleanMsg, traceLog, ct).ConfigureAwait(False)
                    If Not pasted Then
                        traceLog.Add("PASTE_FAILED")
                        res.DiagnosticText = Await BuildDiagnosticReportAsync(cdp, port, targetInfo, traceLog, ct).ConfigureAwait(False)
                        If Not String.IsNullOrWhiteSpace(res.DiagnosticText) Then
                            AppLogger.Write("XBrowserDmService", "X DM 貼付失敗診断:" & ControlChars.CrLf & res.DiagnosticText, "WARN")
                        End If
                        res.OpenedProfileOnly = True
                        res.Message = String.Format("@{0} の DM 画面を開きましたが、入力欄への自動貼り付けを完了できませんでした。ブラウザの入力欄で Ctrl+V を押してください（コピー済みです）。", handle)
                        Return res
                    End If

                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                    res.Success = True
                    res.Message = String.Format("@{0} の X DM 入力欄へメッセージを貼り付けました。ブラウザで内容を確認して送信してください。", handle)
                    AppLogger.Write("XBrowserDmService", String.Format("X DM 自動貼り付け成功: Handle=@{0}, Url={1}", handle, res.FinalUrl), "INFO")
                    Return res
                Finally
                    Try
                        cdp.Dispose()
                    Catch
                    End Try
                End Try
            Catch ex As OperationCanceledException
                res.Canceled = True
                res.Message = "X DM 自動貼り付けをキャンセルしました（メッセージはクリップボードにコピー済みです）。"
                Return res
            Catch ex As Exception
                AppLogger.WriteError("XBrowserDmService", ex, "OpenDmAndPasteMessageAsync")
                res.Message = "X DM のブラウザ操作中にエラーが発生しました: " & ex.Message & "（メッセージはクリップボードにコピー済みです）"
                Return res
            End Try
        End Function

        ''' <summary>
        ''' デバッグ・Portについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveDebugPort(cfg As AppConfig, browserKind As String) As Integer
            Dim basePort As Integer = DefaultDebugPort
            If cfg IsNot Nothing AndAlso cfg.XBrowserDebugPort >= 1024 AndAlso cfg.XBrowserDebugPort <= 65535 Then
                basePort = cfg.XBrowserDebugPort
            End If
            If String.Equals(browserKind, BrowserTypeEdge, StringComparison.OrdinalIgnoreCase) Then
                Return If(basePort < 65535, basePort + 1, basePort - 1)
            End If
            Return basePort
        End Function

        ''' <summary>
        ''' URL・ハンドルが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsUrlForHandle(url As String, handle As String) As Boolean
            If String.IsNullOrWhiteSpace(url) OrElse String.IsNullOrWhiteSpace(handle) Then Return False
            Dim needle As String = "/" & handle.Trim().TrimStart("@"c)
            Return url.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>
        ''' ステータスについて進捗状況や結果を通知・報告する。
        ''' </summary>
        Private Shared Sub ReportStatus(cb As Action(Of String), msg As String)
            If cb Is Nothing Then Return
            Try
                cb(msg)
            Catch
            End Try
        End Sub

#Region "Browser Launch & CDP Target Discovery"

        ''' <summary>
        ''' Cdp・ページ・対象（CdpPageTarget）を表すクラス。
        ''' </summary>
        Private Class CdpPageTarget
            Public Property Id As String = ""
            Public Property Type As String = ""
            Public Property Url As String = ""
            Public Property WebSocketDebuggerUrl As String = ""
        End Class

        ''' <summary>
        ''' Dom・Probe・結果（DomProbeResult）を表すクラス。
        ''' </summary>
        Private Class DomProbeResult
            Public Property State As String = "loading"
            Public Property Url As String = ""
            Public Property CenterX As Double = 0
            Public Property CenterY As Double = 0
            Public Property IsTextarea As Boolean = False
        End Class

        ''' <summary>
        ''' ブラウザ・ページ・対象について非同期で必要に応じて生成・確保する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Shared Async Function EnsureBrowserAndPageTargetAsync(browserInfo As XBrowserResolvedInfo,
                                                                      port As Integer,
                                                                      initialUrl As String,
                                                                      ct As CancellationToken) As Task(Of CdpPageTarget)
            Dim targets As List(Of CdpPageTarget) = Await TryListPageTargetsAsync(port, ct).ConfigureAwait(False)
            If targets Is Nothing Then
                Dim profileDir As String = GetBrowserProfileDir(browserInfo.BrowserKind)
                Dim args As String = String.Format(
                    "--remote-debugging-port={0} --remote-allow-origins=* --user-data-dir=""{1}"" --no-first-run --no-default-browser-check --new-window ""{2}""",
                    port, profileDir, initialUrl)

                Dim psi As New ProcessStartInfo() With {
                    .FileName = browserInfo.ExePath,
                    .Arguments = args,
                    .UseShellExecute = False
                }
                Process.Start(psi)

                Dim waitUntil As DateTime = DateTime.UtcNow.AddSeconds(15)
                While DateTime.UtcNow < waitUntil
                    ct.ThrowIfCancellationRequested()
                    Await Task.Delay(350, ct).ConfigureAwait(False)
                    targets = Await TryListPageTargetsAsync(port, ct).ConfigureAwait(False)
                    If targets IsNot Nothing AndAlso targets.Count > 0 Then
                        Exit While
                    End If
                End While
            End If

            If targets Is Nothing Then Return Nothing

            ' 既存の x.com / twitter.com タブがあれば優先して再利用（タブの乱立を防止）
            For Each t In targets
                If Not String.IsNullOrWhiteSpace(t.WebSocketDebuggerUrl) AndAlso
                   Not String.IsNullOrWhiteSpace(t.Url) AndAlso
                   (t.Url.IndexOf("x.com", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    t.Url.IndexOf("twitter.com", StringComparison.OrdinalIgnoreCase) >= 0) Then
                    Return t
                End If
            Next

            For Each t In targets
                If Not String.IsNullOrWhiteSpace(t.WebSocketDebuggerUrl) Then
                    Return t
                End If
            Next

            Return Await TryCreateNewPageTargetAsync(port, initialUrl, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' 一覧・ページ・Targetsについて非同期で例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Async Function TryListPageTargetsAsync(port As Integer, ct As CancellationToken) As Task(Of List(Of CdpPageTarget))
            Dim allTargets As List(Of CdpPageTarget) = Await TryListAllTargetsAsync(port, ct).ConfigureAwait(False)
            If allTargets Is Nothing Then Return Nothing
            Dim result As New List(Of CdpPageTarget)()
            For Each t In allTargets
                If String.Equals(t.Type, "page", StringComparison.OrdinalIgnoreCase) Then
                    result.Add(t)
                End If
            Next
            Return result
        End Function

        ''' <summary>
        ''' CDP の /json/list から page / iframe を含む全ターゲットを取得する（OOPIF・診断用）。
        ''' </summary>
        Private Shared Async Function TryListAllTargetsAsync(port As Integer, ct As CancellationToken) As Task(Of List(Of CdpPageTarget))
            Try
                Dim url As String = String.Format("http://127.0.0.1:{0}/json/list", port)
                Using resp As HttpResponseMessage = Await _http.GetAsync(url, ct).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then Return Nothing
                    Dim json As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    Dim result As New List(Of CdpPageTarget)()
                    Using doc As JsonDocument = JsonDocument.Parse(json)
                        If doc.RootElement.ValueKind = JsonValueKind.Array Then
                            For Each elem In doc.RootElement.EnumerateArray()
                                Dim tType As String = ReadJsonString(elem, "type")
                                Dim wsUrl As String = ReadJsonString(elem, "webSocketDebuggerUrl")
                                If String.IsNullOrWhiteSpace(wsUrl) Then Continue For
                                Dim tUrl As String = ReadJsonString(elem, "url")
                                If tUrl.StartsWith("devtools://", StringComparison.OrdinalIgnoreCase) Then Continue For
                                result.Add(New CdpPageTarget() With {
                                    .Id = ReadJsonString(elem, "id"),
                                    .Type = tType,
                                    .Url = tUrl,
                                    .WebSocketDebuggerUrl = wsUrl
                                })
                            Next
                        End If
                    End Using
                    Return result
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' Create・新規・ページ・対象について非同期で例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Async Function TryCreateNewPageTargetAsync(port As Integer, initialUrl As String, ct As CancellationToken) As Task(Of CdpPageTarget)
            Dim reqUrl As String = String.Format("http://127.0.0.1:{0}/json/new?{1}", port, Uri.EscapeDataString(initialUrl))
            Dim methods As HttpMethod() = {HttpMethod.Put, HttpMethod.Get}
            For Each m In methods
                Try
                    Using req As New HttpRequestMessage(m, reqUrl)
                        Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                            If Not resp.IsSuccessStatusCode Then Continue For
                            Dim json As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                            Using doc As JsonDocument = JsonDocument.Parse(json)
                                Dim root As JsonElement = doc.RootElement
                                Dim wsUrl As String = ReadJsonString(root, "webSocketDebuggerUrl")
                                If Not String.IsNullOrWhiteSpace(wsUrl) Then
                                    Return New CdpPageTarget() With {
                                        .Id = ReadJsonString(root, "id"),
                                        .Type = ReadJsonString(root, "type"),
                                        .Url = ReadJsonString(root, "url"),
                                        .WebSocketDebuggerUrl = wsUrl
                                    }
                                End If
                            End Using
                        End Using
                    End Using
                Catch ex As OperationCanceledException
                    Throw
                Catch
                End Try
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' JSON・文字列についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadJsonString(elem As JsonElement, propName As String) As String
            Dim p As JsonElement
            If elem.ValueKind = JsonValueKind.Object AndAlso elem.TryGetProperty(propName, p) AndAlso p.ValueKind = JsonValueKind.String Then
                Return If(p.GetString(), "")
            End If
            Return ""
        End Function

#End Region

#Region "CDP DOM Probing, Clicking & Safe Paste (No Auto-Send)"

        ''' <summary>
        ''' Bring・対象・ウィンドウ・Frontに関する非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function BringTargetWindowToFrontAsync(cdp As CdpClient, targetId As String, ct As CancellationToken) As Task
            Try
                If Not String.IsNullOrWhiteSpace(targetId) Then
                    Dim winResp As JsonElement = Await cdp.SendCommandAsync(
                        "Browser.getWindowForTarget",
                        New Dictionary(Of String, Object)() From {{"targetId", targetId}},
                        ct).ConfigureAwait(False)
                    Dim winIdElem As JsonElement
                    Dim boundsElem As JsonElement
                    If winResp.ValueKind = JsonValueKind.Object AndAlso
                       winResp.TryGetProperty("windowId", winIdElem) AndAlso
                       winIdElem.ValueKind = JsonValueKind.Number Then
                        Dim winId As Integer = winIdElem.GetInt32()
                        Dim stateStr As String = ""
                        If winResp.TryGetProperty("bounds", boundsElem) AndAlso boundsElem.ValueKind = JsonValueKind.Object Then
                            stateStr = ReadJsonString(boundsElem, "windowState")
                        End If
                        If String.Equals(stateStr, "minimized", StringComparison.OrdinalIgnoreCase) Then
                            Await cdp.SendCommandAsync(
                                "Browser.setWindowBounds",
                                New Dictionary(Of String, Object)() From {
                                    {"windowId", winId},
                                    {"bounds", New Dictionary(Of String, Object)() From {{"windowState", "normal"}}}
                                },
                                ct).ConfigureAwait(False)
                        End If
                    End If
                End If
            Catch
            End Try
            Try
                Await cdp.SendCommandAsync("Page.bringToFront", Nothing, ct).ConfigureAwait(False)
            Catch
            End Try
        End Function

        ''' <summary>
        ''' Dispatch・Mouse・Clickに関する非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function DispatchMouseClickAsync(cdp As CdpClient, x As Double, y As Double, ct As CancellationToken) As Task
            Dim moveParams As New Dictionary(Of String, Object)() From {
                {"type", "mouseMoved"},
                {"x", x},
                {"y", y}
            }
            Dim downParams As New Dictionary(Of String, Object)() From {
                {"type", "mousePressed"},
                {"x", x},
                {"y", y},
                {"button", "left"},
                {"clickCount", 1}
            }
            Dim upParams As New Dictionary(Of String, Object)() From {
                {"type", "mouseReleased"},
                {"x", x},
                {"y", y},
                {"button", "left"},
                {"clickCount", 1}
            }
            Await cdp.SendCommandAsync("Input.dispatchMouseEvent", moveParams, ct).ConfigureAwait(False)
            Await cdp.SendCommandAsync("Input.dispatchMouseEvent", downParams, ct).ConfigureAwait(False)
            Await cdp.SendCommandAsync("Input.dispatchMouseEvent", upParams, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' DMボタン押下後に別タブまたは別プロセス iframe（/messages・/chat）が開いた場合にその CDP ターゲットを検索する。
        ''' </summary>
        Private Shared Async Function TryFindChatPageTargetAsync(port As Integer, currentTargetId As String, ct As CancellationToken) As Task(Of CdpPageTarget)
            Dim targets As List(Of CdpPageTarget) = Await TryListAllTargetsAsync(port, ct).ConfigureAwait(False)
            If targets Is Nothing Then Return Nothing
            For Each t In targets
                If String.IsNullOrWhiteSpace(t.WebSocketDebuggerUrl) Then Continue For
                If String.Equals(t.Id, currentTargetId, StringComparison.OrdinalIgnoreCase) Then Continue For
                Dim isPageOrIframe As Boolean = String.Equals(t.Type, "page", StringComparison.OrdinalIgnoreCase) OrElse
                                                String.Equals(t.Type, "iframe", StringComparison.OrdinalIgnoreCase)
                If Not isPageOrIframe Then Continue For
                Dim u As String = If(t.Url, "").ToLowerInvariant()
                If u.Contains("/messages") OrElse u.Contains("/i/chat") OrElse u.Contains("chat.x.com") OrElse u.Contains("/chat/") Then
                    Return t
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' 新 X Chat / 従来 DM の双方に対応した入力欄探索用共通 JS ヘルパーを生成する。
        ''' </summary>
        Private Shared Function BuildFindComposerJsHelpers() As String
            Return _
                "const isVis = (el) => {" &
                "  if (!el) return false;" &
                "  const r = el.getBoundingClientRect();" &
                "  if (r.width < 4 || r.height < 4) return false;" &
                "  const st = getComputedStyle(el);" &
                "  return st.visibility !== 'hidden' && st.display !== 'none' && parseFloat(st.opacity || '1') > 0.05;" &
                "};" &
                "const center = (el) => {" &
                "  const r = el.getBoundingClientRect();" &
                "  let x = r.left + r.width / 2;" &
                "  let y = r.top + r.height / 2;" &
                "  try {" &
                "    let win = el.ownerDocument && el.ownerDocument.defaultView;" &
                "    while (win && win !== window && win.frameElement) {" &
                "      const fr = win.frameElement.getBoundingClientRect();" &
                "      x += fr.left; y += fr.top; win = win.parent;" &
                "    }" &
                "  } catch(e) {}" &
                "  return { x: Math.round(x), y: Math.round(y) };" &
                "};" &
                "const isDisabledEl = (el) => !!(el.disabled || el.readOnly || el.getAttribute('aria-disabled') === 'true' || el.getAttribute('contenteditable') === 'false');" &
                "const collectRoots = (root, out, depth) => {" &
                "  if (!root || depth > 4) return;" &
                "  out.push(root);" &
                "  try {" &
                "    const all = root.querySelectorAll('*');" &
                "    for (let i = 0; i < all.length; i++) {" &
                "      const n = all[i];" &
                "      if (n.shadowRoot) collectRoots(n.shadowRoot, out, depth + 1);" &
                "      if (n.tagName === 'IFRAME') {" &
                "        try { if (n.contentDocument) collectRoots(n.contentDocument, out, depth + 1); } catch(e) {}" &
                "      }" &
                "    }" &
                "  } catch(e) {}" &
                "};" &
                "const isExcludedInput = (el) => {" &
                "  const tid = (el.getAttribute('data-testid') || '').toLowerCase();" &
                "  const aria = (el.getAttribute('aria-label') || '').toLowerCase();" &
                "  const ph = (el.getAttribute('placeholder') || el.getAttribute('data-placeholder') || el.getAttribute('aria-placeholder') || '').toLowerCase();" &
                "  const nm = (el.getAttribute('name') || '').toLowerCase();" &
                "  const ac = (el.getAttribute('autocomplete') || '').toLowerCase();" &
                "  const tp = (el.getAttribute('type') || '').toLowerCase();" &
                "  const role = (el.getAttribute('role') || '').toLowerCase();" &
                "  if (tp === 'search' || tp === 'hidden' || tp === 'checkbox' || tp === 'radio' || tp === 'file' || tp === 'submit' || tp === 'button' || tp === 'password' || tp === 'email') return true;" &
                "  if (role === 'searchbox' || role === 'combobox') return true;" &
                "  if (tid.includes('search') || tid.includes('tweet') || tid.includes('post') || tid.includes('filter')) return true;" &
                "  if (aria.includes('search') || aria.includes('検索') || aria.includes('ポスト') || aria.includes('tweet')) return true;" &
                "  if (ph.includes('search') || ph.includes('検索') || ph.includes('いまどうしてる') || ph.includes('what is happening') || ph.includes('返信をポスト') || ph.includes('post your reply')) return true;" &
                "  if (nm === 'password' || nm === 'search' || (nm === 'text' && ac === 'username')) return true;" &
                "  return false;" &
                "};" &
                "const hasMessageCue = (el) => {" &
                "  const tid = (el.getAttribute('data-testid') || '').toLowerCase();" &
                "  const aria = (el.getAttribute('aria-label') || '').toLowerCase();" &
                "  const ph = (el.getAttribute('placeholder') || el.getAttribute('data-placeholder') || el.getAttribute('aria-placeholder') || '').toLowerCase();" &
                "  if (tid === 'dm-composer-textarea' || tid === 'dmcomposertextinput') return 100;" &
                "  if (tid.includes('dm') || tid.includes('chat') || tid.includes('composer') || tid.includes('message')) return 90;" &
                "  if (ph.includes('メッセージ') || ph.includes('message') || aria.includes('メッセージ') || aria.includes('message')) return 85;" &
                "  let p = el.parentElement;" &
                "  for (let d = 0; d < 3 && p; d++, p = p.parentElement) {" &
                "    const pTid = (p.getAttribute('data-testid') || '').toLowerCase();" &
                "    if (pTid.includes('composer') || pTid.includes('dm') || pTid.includes('chat')) return 80;" &
                "    const pTxt = (p.innerText || '').trim();" &
                "    if (pTxt.length > 0 && pTxt.length <= 24 && (pTxt.includes('メッセージ') || pTxt.toLowerCase().includes('message'))) return 75;" &
                "  }" &
                "  return 0;" &
                "};" &
                "const findComposer = (onDmContext) => {" &
                "  const roots = [];" &
                "  collectRoots(document, roots, 0);" &
                "  const primarySels = ['[data-testid=""dm-composer-textarea""]', '[data-testid=""dmComposerTextInput""]', '[data-testid=""chat-composer-textarea""]', '[data-testid=""chat-composer-input""]', '[data-testid=""dm-composer-input""]'];" &
                "  for (const rt of roots) {" &
                "    for (const s of primarySels) { const el = rt.querySelector(s); if (el && isVis(el) && !isDisabledEl(el)) return el; }" &
                "  }" &
                "  const scored = [];" &
                "  const vh = window.innerHeight || 800;" &
                "  const sel = 'textarea, input, [contenteditable], [role=""textbox""]';" &
                "  for (const rt of roots) {" &
                "    const nodes = rt.querySelectorAll(sel);" &
                "    for (let i = 0; i < nodes.length; i++) {" &
                "      const el = nodes[i];" &
                "      if (!isVis(el) || isDisabledEl(el) || isExcludedInput(el)) continue;" &
                "      const tag = (el.tagName || '').toUpperCase();" &
                "      const isEditable = (tag === 'TEXTAREA' || tag === 'INPUT' || !!el.isContentEditable || el.getAttribute('role') === 'textbox');" &
                "      if (!isEditable) continue;" &
                "      if (el.isContentEditable && el.parentElement && el.parentElement.isContentEditable) continue;" &
                "      const r = el.getBoundingClientRect();" &
                "      if (r.width < 40 || r.height < 14) continue;" &
                "      let score = hasMessageCue(el);" &
                "      if (onDmContext) {" &
                "        if (r.top >= vh * 0.45 && r.width >= 100) score += 50 + Math.round((r.bottom / vh) * 20);" &
                "        else if (r.width >= 120) score += 10;" &
                "        if (tag === 'TEXTAREA' || el.isContentEditable) score += 10;" &
                "      }" &
                "      if (score >= 50) scored.push({ el, score, bottom: r.bottom });" &
                "    }" &
                "  }" &
                "  if (scored.length > 0) {" &
                "    scored.sort((a, b) => (b.score - a.score) || (b.bottom - a.bottom));" &
                "    return scored[0].el;" &
                "  }" &
                "  return null;" &
                "};"
        End Function

        ''' <summary>
        ''' X（旧Twitter）・ページ・状態について非同期で環境やツールの利用可否を事前確認する。
        ''' </summary>
        Private Shared Async Function ProbeXPageStateAsync(cdp As CdpClient, handle As String, ct As CancellationToken) As Task(Of DomProbeResult)
            Dim handleJson As String = JsonSerializer.Serialize(handle.ToLowerInvariant())
            Dim js As String =
                "(function(){" &
                "const url = location.href || '';" &
                "const lowUrl = url.toLowerCase();" &
                BuildFindComposerJsHelpers() &
                "const onDmUrl = lowUrl.includes('/messages') || lowUrl.includes('/i/chat') || lowUrl.includes('chat.x.com') || lowUrl.includes('/chat');" &
                "const hasAccountNav = !!(" &
                "  document.querySelector('[data-testid=""SideNav_AccountSwitcher_Button""], [data-testid=""AppTabBar_Profile_Link""], [data-testid=""AppTabBar_DirectMessage_Link""], a[href=""/compose/post""], a[href=""/home""], a[href=""/notifications""], a[href=""/messages""], a[href=""/i/chat""]') ||" &
                "  document.querySelector('button[aria-label=""アカウントメニュー""], button[aria-label=""Account menu""], button[aria-label=""ポストする""], button[aria-label=""Post""]')" &
                ");" &
                "const hasStrictLoginForm = isVis(document.querySelector('input[name=""text""][autocomplete=""username""]')) || isVis(document.querySelector('[data-testid=""loginButton""]'));" &
                "const hasLoggedOutCue = hasStrictLoginForm || isVis(document.querySelector('a[data-testid=""login""]')) || isVis(document.querySelector('a[href=""/login""]')) || isVis(document.querySelector('a[href*=""/i/flow/login""]')) || isVis(document.querySelector('[data-testid=""signupButton""]')) || isVis(document.querySelector('[data-testid=""BottomBar""]'));" &
                "if (lowUrl.includes('/i/flow/login') || lowUrl.includes('/login') || hasStrictLoginForm || (!onDmUrl && !hasAccountNav && (hasLoggedOutCue || isVis(document.querySelector('[data-testid=""UserName""]'))))) {" &
                "  return JSON.stringify({ state: 'login_required', url });" &
                "}" &
                "if (onDmUrl) {" &
                "  const pinEl = document.querySelector('[data-testid=""pin-code-input""], input[autocomplete=""one-time-code""], input[type=""password""][inputmode=""numeric""]');" &
                "  if (isVis(pinEl)) return JSON.stringify({ state: 'pin_required', url });" &
                "  const numIn = document.querySelector('input[inputmode=""numeric""]');" &
                "  const bodyTxt = (document.body && document.body.innerText) ? document.body.innerText : '';" &
                "  if (isVis(numIn) && (/passcode|pin|パスコード/i.test(bodyTxt))) return JSON.stringify({ state: 'pin_required', url });" &
                "}" &
                "const hasChatDrawer = !!(" &
                "  document.querySelector('[data-testid*=""DMDrawer""], [data-testid*=""dm-conversation""], [data-testid*=""chat-conversation""]') ||" &
                "  document.querySelector('button[aria-label*=""音声通話""], button[aria-label*=""ビデオ通話""], button[aria-label*=""Audio call""], button[aria-label*=""Video call""], button[aria-label*=""ボイスメッセージ""], button[aria-label*=""Voice message""]')" &
                ");" &
                "const onDmContext = onDmUrl || hasChatDrawer;" &
                "const comp = findComposer(onDmContext);" &
                "if (comp) {" &
                "  const c = center(comp);" &
                "  return JSON.stringify({ state: 'composer_ready', url, cx: c.x, cy: c.y, isTextarea: comp.tagName === 'TEXTAREA' || comp.tagName === 'INPUT' });" &
                "}" &
                "if (onDmContext) {" &
                "  const vh = window.innerHeight || 800;" &
                "  const phRoots = [];" &
                "  collectRoots(document, phRoots, 0);" &
                "  for (const rt of phRoots) {" &
                "    const allLeaf = rt.querySelectorAll('div, span, p, label, button');" &
                "    for (let i = 0; i < allLeaf.length; i++) {" &
                "      const el = allLeaf[i];" &
                "      if (el.children && el.children.length > 0) continue;" &
                "      const txt = (el.textContent || '').trim();" &
                "      if (txt !== 'メッセージ' && txt !== 'Message' && txt !== 'Start a new message' && txt !== '新しいメッセージを作成') continue;" &
                "      if (!isVis(el)) continue;" &
                "      const r = el.getBoundingClientRect();" &
                "      if (r.top >= vh * 0.55 && r.top <= vh + 10) {" &
                "        const c = center(el);" &
                "        return JSON.stringify({ state: 'composer_placeholder', url, cx: c.x, cy: c.y });" &
                "      }" &
                "    }" &
                "  }" &
                "}" &
                "const emptyTxt = (document.body && document.body.innerText) ? document.body.innerText : '';" &
                "if (emptyTxt.includes('このアカウントは存在しません') || emptyTxt.includes('This account doesn’t exist') || emptyTxt.includes(""This account doesn't exist"") || emptyTxt.includes('アカウントは凍結されています') || emptyTxt.includes('Account suspended')) {" &
                "  return JSON.stringify({ state: 'account_not_found', url });" &
                "}" &
                "const isInLeftNav = (el) => {" &
                "  if (!el) return false;" &
                "  if (el.getAttribute('data-testid') === 'AppTabBar_DirectMessage_Link') return true;" &
                "  if (el.closest && el.closest('header, nav')) return true;" &
                "  const href = (el.getAttribute('href') || '').trim().toLowerCase();" &
                "  if (href === '/messages' || href === '/i/chat' || href === '/chat') return true;" &
                "  return false;" &
                "};" &
                "const isInArticle = (el) => !!(el && el.closest && el.closest('article, [role=""article""]'));" &
                "const findProfileDmBtn = () => {" &
                "  const directTid = document.querySelector('[data-testid=""sendDMFromProfile""]');" &
                "  if (isVis(directTid)) return directTid;" &
                "  const scopes = [document.querySelector('[data-testid=""primaryColumn""]'), document.querySelector('main'), document];" &
                "  const sels = [" &
                "    'button[aria-label=""Message""]'," &
                "    'button[aria-label=""メッセージ""]'," &
                "    'button[aria-label=""Chat""]'," &
                "    'button[aria-label=""チャット""]'," &
                "    'button[aria-label*=""ダイレクトメッセージ""]'," &
                "    'button[aria-label*=""Direct Message""]'," &
                "    'button[aria-label*=""メッセージを送""]'," &
                "    'button[aria-label*=""Send a message""]'," &
                "    'a[aria-label=""Message""]'," &
                "    'a[aria-label=""メッセージ""]'," &
                "    'a[aria-label=""Chat""]'," &
                "    'a[aria-label=""チャット""]'," &
                "    'a[aria-label*=""ダイレクトメッセージ""]'," &
                "    'a[aria-label*=""Direct Message""]'," &
                "    'a[href*=""/messages/compose""]'," &
                "    'a[href*=""/i/chat/""]'," &
                "    'button[aria-label*=""メッセージ""]'," &
                "    'button[aria-label*=""Message""]'" &
                "  ];" &
                "  for (const sc of scopes) {" &
                "    if (!sc) continue;" &
                "    for (const s of sels) {" &
                "      const list = sc.querySelectorAll(s);" &
                "      for (let i = 0; i < list.length; i++) {" &
                "        const el = list[i];" &
                "        if (!isVis(el) || isInArticle(el)) continue;" &
                "        if (sc === document && isInLeftNav(el)) continue;" &
                "        return el;" &
                "      }" &
                "    }" &
                "  }" &
                "  return null;" &
                "};" &
                "const dmBtn = findProfileDmBtn();" &
                "if (dmBtn) { const c = center(dmBtn); return JSON.stringify({ state: 'profile_dm_button', url, cx: c.x, cy: c.y }); }" &
                "if (hasAccountNav && !onDmUrl) {" &
                "  const targetH = " & handleJson & ";" &
                "  if (!lowUrl.includes('/' + targetH)) return JSON.stringify({ state: 'logged_in_other', url });" &
                "  const userHeader = document.querySelector('[data-testid=""UserName""]') || document.querySelector('main [role=""article""], main article');" &
                "  if (isVis(userHeader)) return JSON.stringify({ state: 'profile_loaded_no_dm', url });" &
                "}" &
                "return JSON.stringify({ state: 'loading', url });" &
                "})()"

            Dim rawJson As String = Await cdp.EvaluateStringAsync(js, ct).ConfigureAwait(False)
            If String.IsNullOrWhiteSpace(rawJson) Then Return Nothing

            Try
                Using doc As JsonDocument = JsonDocument.Parse(rawJson)
                    Dim r As JsonElement = doc.RootElement
                    Dim res As New DomProbeResult() With {
                        .State = ReadJsonString(r, "state"),
                        .Url = ReadJsonString(r, "url")
                    }
                    Dim tmp As JsonElement
                    If r.TryGetProperty("cx", tmp) AndAlso tmp.ValueKind = JsonValueKind.Number Then res.CenterX = tmp.GetDouble()
                    If r.TryGetProperty("cy", tmp) AndAlso tmp.ValueKind = JsonValueKind.Number Then res.CenterY = tmp.GetDouble()
                    If r.TryGetProperty("isTextarea", tmp) AndAlso (tmp.ValueKind = JsonValueKind.True OrElse tmp.ValueKind = JsonValueKind.False) Then
                        res.IsTextarea = tmp.GetBoolean()
                    End If
                    Return res
                End Using
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' 失敗時・手動診断時に CDP ターゲット一覧・実行トレース・下部バー／入力欄／iframe の DOM 解析レポートを構築する。
        ''' </summary>
        Private Shared Async Function BuildDiagnosticReportAsync(cdp As CdpClient,
                                                                 port As Integer,
                                                                 currentTarget As CdpPageTarget,
                                                                 traceLog As List(Of String),
                                                                 ct As CancellationToken) As Task(Of String)
            Dim sb As New StringBuilder()
            sb.AppendLine("=== PhotoTools X DM 診断レポート ===")
            sb.AppendLine("Timestamp: " & DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            If currentTarget IsNot Nothing Then
                sb.AppendLine(String.Format("CurrentTarget: type={0}, id={1}, url={2}", currentTarget.Type, currentTarget.Id, currentTarget.Url))
            End If

            Try
                Dim allTargets As List(Of CdpPageTarget) = Await TryListAllTargetsAsync(port, ct).ConfigureAwait(False)
                If allTargets IsNot Nothing Then
                    sb.AppendLine(String.Format("CDP Targets ({0}):", allTargets.Count))
                    For Each t In allTargets
                        sb.AppendLine(String.Format("  - [{0}] {1}", t.Type, t.Url))
                    Next
                Else
                    sb.AppendLine("CDP Targets: (unavailable)")
                End If
            Catch ex As Exception
                sb.AppendLine("CDP Targets Error: " & ex.Message)
            End Try

            If traceLog IsNot Nothing AndAlso traceLog.Count > 0 Then
                sb.AppendLine("Trace:")
                For Each line In traceLog
                    sb.AppendLine("  " & line)
                Next
            End If

            If cdp IsNot Nothing Then
                Try
                    Dim domJson As String = Await CollectDomDiagnosticJsonAsync(cdp, ct).ConfigureAwait(False)
                    sb.AppendLine("DOM Snapshot:")
                    If Not String.IsNullOrWhiteSpace(domJson) Then
                        sb.AppendLine(domJson)
                    Else
                        sb.AppendLine("(empty) LastEvalError=" & If(cdp.LastEvalError, ""))
                    End If
                Catch ex As Exception
                    sb.AppendLine("DOM Snapshot Error: " & ex.Message)
                End Try
            End If

            Return sb.ToString().Trim()
        End Function

        ''' <summary>
        ''' 現在ページの URL・iframe・入力候補・画面下部バー・プロフィール操作ボタンの DOM を JSON で収集する（メッセージ本文履歴は含まない）。
        ''' </summary>
        Private Shared Async Function CollectDomDiagnosticJsonAsync(cdp As CdpClient, ct As CancellationToken) As Task(Of String)
            Dim js As String =
                "(function(){" &
                "const roots = [];" &
                "const walk = (rt, d) => { if (!rt || d > 4) return; roots.push(rt); try { const a = rt.querySelectorAll('*'); for (let i = 0; i < a.length; i++) { if (a[i].shadowRoot) walk(a[i].shadowRoot, d + 1); if (a[i].tagName === 'IFRAME') { try { if (a[i].contentDocument) walk(a[i].contentDocument, d + 1); } catch(e) {} } } } catch(e) {} };" &
                "walk(document, 0);" &
                "const iframes = [];" &
                "const ifNodes = document.querySelectorAll('iframe');" &
                "for (let i = 0; i < ifNodes.length && iframes.length < 8; i++) {" &
                "  const f = ifNodes[i]; const r = f.getBoundingClientRect(); let same = false; try { same = !!f.contentDocument; } catch(e) {}" &
                "  iframes.push({ src: (f.getAttribute('src') || '').slice(0, 140), id: f.id || '', same, x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) });" &
                "}" &
                "const inputs = [];" &
                "for (const rt of roots) {" &
                "  const nodes = rt.querySelectorAll('textarea, input, [contenteditable], [role=""textbox""]');" &
                "  for (let i = 0; i < nodes.length && inputs.length < 20; i++) {" &
                "    const el = nodes[i]; const r = el.getBoundingClientRect();" &
                "    inputs.push({ tag: el.tagName, tp: el.getAttribute('type') || '', ce: el.getAttribute('contenteditable') || '', isCE: !!el.isContentEditable, role: el.getAttribute('role') || '', tid: el.getAttribute('data-testid') || '', ph: el.getAttribute('placeholder') || el.getAttribute('data-placeholder') || el.getAttribute('aria-placeholder') || '', aria: el.getAttribute('aria-label') || '', nm: el.getAttribute('name') || '', x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) });" &
                "  }" &
                "}" &
                "const vw = window.innerWidth || 1200;" &
                "const vh = window.innerHeight || 800;" &
                "const bottomEls = [];" &
                "for (const rt of roots) {" &
                "  const all = rt.querySelectorAll('textarea, input, button, a, [contenteditable], [role], [data-testid], div, span, p');" &
                "  for (let i = 0; i < all.length && bottomEls.length < 30; i++) {" &
                "    const el = all[i];" &
                "    const tag = (el.tagName || '').toUpperCase();" &
                "    if (tag === 'SVG' || tag === 'PATH' || tag === 'G') continue;" &
                "    const r = el.getBoundingClientRect();" &
                "    if (r.bottom < vh - 160 || r.top > vh + 10 || r.width < 16 || r.height < 12 || r.height > 140) continue;" &
                "    const tid = el.getAttribute('data-testid') || '';" &
                "    const role = el.getAttribute('role') || '';" &
                "    const aria = el.getAttribute('aria-label') || '';" &
                "    const ph = el.getAttribute('placeholder') || el.getAttribute('data-placeholder') || el.getAttribute('aria-placeholder') || '';" &
                "    const isLeaf = (!el.children || el.children.length === 0);" &
                "    const txt = isLeaf ? (el.textContent || '').trim().slice(0, 24) : '';" &
                "    if (!tid && !role && !aria && !ph && !el.isContentEditable && !txt && tag !== 'TEXTAREA' && tag !== 'INPUT' && tag !== 'BUTTON') continue;" &
                "    bottomEls.push({ tag, tid, role, ce: el.getAttribute('contenteditable') || '', isCE: !!el.isContentEditable, aria: aria.slice(0, 32), ph: ph.slice(0, 32), txt, x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) });" &
                "  }" &
                "}" &
                "const actionBtns = [];" &
                "const mainEl = document.querySelector('main') || document;" &
                "const btnNodes = mainEl.querySelectorAll('button, a');" &
                "for (let i = 0; i < btnNodes.length && actionBtns.length < 20; i++) {" &
                "  const el = btnNodes[i];" &
                "  if (el.closest && el.closest('article, [role=""article""]')) continue;" &
                "  const r = el.getBoundingClientRect();" &
                "  if (r.width < 14 || r.height < 14 || r.top < 0 || r.top > vh * 0.65) continue;" &
                "  const aria = (el.getAttribute('aria-label') || '').slice(0, 40);" &
                "  const tid = el.getAttribute('data-testid') || '';" &
                "  const href = (el.getAttribute('href') || '').slice(0, 60);" &
                "  const txt = (el.textContent || '').trim().slice(0, 20);" &
                "  if (!aria && !tid && !href && !txt) continue;" &
                "  actionBtns.push({ tag: el.tagName, tid, aria, href, txt, x: Math.round(r.left), y: Math.round(r.top), w: Math.round(r.width), h: Math.round(r.height) });" &
                "}" &
                "const ae = document.activeElement;" &
                "const activeInfo = ae ? { tag: ae.tagName, tid: ae.getAttribute('data-testid') || '', role: ae.getAttribute('role') || '', ce: ae.getAttribute('contenteditable') || '', isCE: !!ae.isContentEditable } : null;" &
                "return JSON.stringify({ url: location.href, ready: document.readyState, vw, vh, hasMain: !!document.querySelector('main'), rootsCount: roots.length, activeInfo, iframes, inputs, actionBtns, bottomEls });" &
                "})()"
            Return Await cdp.EvaluateStringAsync(js, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' 貼り付け・送付メッセージ・Into・送付メッセージ作成に関する非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function PasteMessageIntoComposerAsync(cdp As CdpClient,
                                                                    cx As Double,
                                                                    cy As Double,
                                                                    isTextarea As Boolean,
                                                                    cleanMsg As String,
                                                                    traceLog As List(Of String),
                                                                    ct As CancellationToken) As Task(Of Boolean)
            ' 1) 入力欄を実マウスクリックして確実にフォーカスを当てる
            Await DispatchMouseClickAsync(cdp, cx, cy, ct).ConfigureAwait(False)
            Await Task.Delay(220, ct).ConfigureAwait(False)

            ' 2) 第1手段: Chromium ネイティブのクリップボード貼付コマンド（Ctrl+V 相当、Enter 送信なし）
            Try
                Dim pasteDown As New Dictionary(Of String, Object)() From {
                    {"type", "rawKeyDown"},
                    {"modifiers", 2},
                    {"windowsVirtualKeyCode", 86},
                    {"key", "v"},
                    {"code", "KeyV"},
                    {"commands", New String() {"paste"}}
                }
                Dim pasteUp As New Dictionary(Of String, Object)() From {
                    {"type", "keyUp"},
                    {"modifiers", 2},
                    {"windowsVirtualKeyCode", 86},
                    {"key", "v"},
                    {"code", "KeyV"}
                }
                Await cdp.SendCommandAsync("Input.dispatchKeyEvent", pasteDown, ct).ConfigureAwait(False)
                Await cdp.SendCommandAsync("Input.dispatchKeyEvent", pasteUp, ct).ConfigureAwait(False)
                Await Task.Delay(320, ct).ConfigureAwait(False)

                If Await CheckComposerHasTextAsync(cdp, ct).ConfigureAwait(False) Then
                    If traceLog IsNot Nothing Then traceLog.Add("PasteStep1(Ctrl+V)=OK")
                    Return True
                End If
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep1(Ctrl+V)=NoText")
            Catch ex As Exception
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep1(Ctrl+V)=Err:" & ex.Message)
            End Try

            ' 3) 第2手段: React 対応 textarea 直接注入 または contenteditable 合成 paste / insertText
            Try
                Dim msgJson As String = JsonSerializer.Serialize(cleanMsg)
                Dim fallbackJs As String =
                    "(function(txt){" &
                    BuildFindComposerJsHelpers() &
                    "const el = findComposer(true) || document.activeElement;" &
                    "if (!el) return '0';" &
                    "el.focus();" &
                    "if (el.tagName === 'TEXTAREA' || el.tagName === 'INPUT') {" &
                    "  const proto = el.tagName === 'TEXTAREA' ? HTMLTextAreaElement.prototype : HTMLInputElement.prototype;" &
                    "  const desc = Object.getOwnPropertyDescriptor(proto, 'value');" &
                    "  if (desc && desc.set) { desc.set.call(el, txt); } else { el.value = txt; }" &
                    "  el.dispatchEvent(new InputEvent('input', { bubbles: true, inputType: 'insertFromPaste', data: txt }));" &
                    "  el.dispatchEvent(new Event('change', { bubbles: true }));" &
                    "  return (el.value && el.value.trim().length > 0) ? '1' : '0';" &
                    "} else {" &
                    "  try {" &
                    "    const dt = new DataTransfer();" &
                    "    dt.setData('text/plain', txt);" &
                    "    const evt = new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true });" &
                    "    el.dispatchEvent(evt);" &
                    "  } catch(e) {}" &
                    "  let cur = (el.innerText || el.textContent || '').trim();" &
                    "  if (cur.length === 0 || cur === 'メッセージ' || cur.toLowerCase() === 'message') {" &
                    "    try { document.execCommand('insertText', false, txt); } catch(e) {}" &
                    "    cur = (el.innerText || el.textContent || '').trim();" &
                    "  }" &
                    "  return (cur.length > 0 && cur !== 'メッセージ' && cur.toLowerCase() !== 'message') ? '1' : '0';" &
                    "}" &
                    "})(" & msgJson & ")"

                Dim fbRes As String = Await cdp.EvaluateStringAsync(fallbackJs, ct).ConfigureAwait(False)
                Await Task.Delay(250, ct).ConfigureAwait(False)
                If fbRes = "1" AndAlso Await CheckComposerHasTextAsync(cdp, ct).ConfigureAwait(False) Then
                    If traceLog IsNot Nothing Then traceLog.Add("PasteStep2(JS)=OK")
                    Return True
                End If
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep2(JS)=fbRes:" & fbRes & " err:" & If(cdp.LastEvalError, ""))
            Catch ex As Exception
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep2(JS)=Err:" & ex.Message)
            End Try

            ' 4) 第3手段: 行単位 Input.insertText ＋ 行間 Shift+Enter（Enter 単独送信は絶対に行わない）
            Try
                Await DispatchMouseClickAsync(cdp, cx, cy, ct).ConfigureAwait(False)
                Await Task.Delay(150, ct).ConfigureAwait(False)

                Dim lines As String() = cleanMsg.Split(ControlChars.Lf)
                For i As Integer = 0 To lines.Length - 1
                    ct.ThrowIfCancellationRequested()
                    If Not String.IsNullOrEmpty(lines(i)) Then
                        Await cdp.SendCommandAsync(
                            "Input.insertText",
                            New Dictionary(Of String, Object)() From {{"text", lines(i)}},
                            ct).ConfigureAwait(False)
                    End If
                    If i < lines.Length - 1 Then
                        ' Shift+Enter で安全に改行のみ挿入（送信トリガーを回避）
                        Await cdp.SendCommandAsync(
                            "Input.dispatchKeyEvent",
                            New Dictionary(Of String, Object)() From {
                                {"type", "keyDown"},
                                {"modifiers", 8},
                                {"windowsVirtualKeyCode", 13},
                                {"key", "Enter"},
                                {"code", "Enter"}
                            },
                            ct).ConfigureAwait(False)
                        Await cdp.SendCommandAsync(
                            "Input.dispatchKeyEvent",
                            New Dictionary(Of String, Object)() From {
                                {"type", "keyUp"},
                                {"modifiers", 8},
                                {"windowsVirtualKeyCode", 13},
                                {"key", "Enter"},
                                {"code", "Enter"}
                            },
                            ct).ConfigureAwait(False)
                    End If
                Next

                Await Task.Delay(250, ct).ConfigureAwait(False)
                Dim step3Ok As Boolean = Await CheckComposerHasTextAsync(cdp, ct).ConfigureAwait(False)
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep3(InsertText)=" & If(step3Ok, "OK", "NoText"))
                Return step3Ok
            Catch ex As Exception
                If traceLog IsNot Nothing Then traceLog.Add("PasteStep3(InsertText)=Err:" & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' 送付メッセージ作成・Has・文字列が条件や状態を判定する。
        ''' </summary>
        Private Shared Async Function CheckComposerHasTextAsync(cdp As CdpClient, ct As CancellationToken) As Task(Of Boolean)
            Dim js As String =
                "(function(){" &
                BuildFindComposerJsHelpers() &
                "const el = findComposer(true) || (document.activeElement && (document.activeElement.tagName === 'TEXTAREA' || document.activeElement.tagName === 'INPUT' || document.activeElement.isContentEditable) ? document.activeElement : null);" &
                "if (!el) return '0';" &
                "const raw = (el.tagName === 'TEXTAREA' || el.tagName === 'INPUT') ? (el.value || '') : (el.innerText || el.textContent || '');" &
                "const val = raw.trim();" &
                "return (val.length > 0 && val !== 'メッセージ' && val.toLowerCase() !== 'message') ? '1' : '0';" &
                "})()"
            Dim r As String = Await cdp.EvaluateStringAsync(js, ct).ConfigureAwait(False)
            Return String.Equals(r, "1", StringComparison.Ordinal)
        End Function

#End Region

#Region "Minimal Zero-Dependency CDP WebSocket Client"

        ''' <summary>
        ''' Cdp・クライアント（CdpClient）を表すクラス。
        ''' </summary>
        Private NotInheritable Class CdpClient
            Implements IDisposable

            Private ReadOnly _ws As New ClientWebSocket()
            Private _nextId As Integer = 0
            Private _disposed As Boolean = False

            ''' <summary>
            ''' Connectに関する非同期で処理を実行する。
            ''' </summary>
            Public Async Function ConnectAsync(wsUrl As String, ct As CancellationToken) As Task
                Await _ws.ConnectAsync(New Uri(wsUrl), ct).ConfigureAwait(False)
            End Function

            ''' <summary>
            ''' コマンドについて非同期でメッセージまたは通知を送信する。
            ''' </summary>
            Public Async Function SendCommandAsync(methodName As String, paramsObj As Object, ct As CancellationToken) As Task(Of JsonElement)
                Dim reqId As Integer = Interlocked.Increment(_nextId)
                Dim payload As New Dictionary(Of String, Object)() From {
                    {"id", reqId},
                    {"method", methodName}
                }
                If paramsObj IsNot Nothing Then
                    payload("params") = paramsObj
                End If

                Dim json As String = JsonSerializer.Serialize(payload)
                Dim bytes As Byte() = Encoding.UTF8.GetBytes(json)
                Await _ws.SendAsync(New ArraySegment(Of Byte)(bytes), WebSocketMessageType.Text, True, ct).ConfigureAwait(False)

                Dim readBuf As Byte() = New Byte(16383) {}
                While True
                    ct.ThrowIfCancellationRequested()
                    Dim msgText As String = Await ReceiveFullTextMessageAsync(readBuf, ct).ConfigureAwait(False)
                    If String.IsNullOrWhiteSpace(msgText) Then Continue While

                    Using doc As JsonDocument = JsonDocument.Parse(msgText)
                        Dim root As JsonElement = doc.RootElement
                        Dim idProp As JsonElement
                        If root.TryGetProperty("id", idProp) AndAlso idProp.ValueKind = JsonValueKind.Number AndAlso idProp.GetInt32() = reqId Then
                            Dim errProp As JsonElement
                            If root.TryGetProperty("error", errProp) Then
                                Throw New InvalidOperationException("CDP Error (" & methodName & "): " & errProp.GetRawText())
                            End If
                            Dim resProp As JsonElement
                            If root.TryGetProperty("result", resProp) Then
                                Return resProp.Clone()
                            End If
                            Return Nothing
                        End If
                    End Using
                End While
                Return Nothing
            End Function

            Public Property LastEvalError As String = ""

            ''' <summary>
            ''' 文字列が条件やスコアを評価する。
            ''' </summary>
            Public Async Function EvaluateStringAsync(expression As String, ct As CancellationToken) As Task(Of String)
                LastEvalError = ""
                Dim res As JsonElement = Await SendCommandAsync(
                    "Runtime.evaluate",
                    New Dictionary(Of String, Object)() From {
                        {"expression", expression},
                        {"returnByValue", True},
                        {"awaitPromise", True}
                    },
                    ct).ConfigureAwait(False)

                If res.ValueKind <> JsonValueKind.Object Then Return ""
                Dim exDetails As JsonElement
                If res.TryGetProperty("exceptionDetails", exDetails) Then
                    LastEvalError = exDetails.GetRawText()
                End If
                Dim rObj As JsonElement
                If Not res.TryGetProperty("result", rObj) OrElse rObj.ValueKind <> JsonValueKind.Object Then Return ""
                Dim vProp As JsonElement
                If Not rObj.TryGetProperty("value", vProp) Then Return ""
                If vProp.ValueKind = JsonValueKind.String Then Return If(vProp.GetString(), "")
                If vProp.ValueKind = JsonValueKind.Number OrElse vProp.ValueKind = JsonValueKind.True OrElse vProp.ValueKind = JsonValueKind.False Then
                    Return vProp.GetRawText()
                End If
                Return ""
            End Function

            ''' <summary>
            ''' Receive・完全・文字列・送付メッセージに関する非同期で処理を実行する。
            ''' </summary>
            Private Async Function ReceiveFullTextMessageAsync(buffer As Byte(), ct As CancellationToken) As Task(Of String)
                Using ms As New MemoryStream()
                    Do
                        Dim seg As New ArraySegment(Of Byte)(buffer)
                        Dim recv As WebSocketReceiveResult = Await _ws.ReceiveAsync(seg, ct).ConfigureAwait(False)
                        If recv.MessageType = WebSocketMessageType.Close Then
                            Throw New IOException("ブラウザとの CDP 接続が切断されました。")
                        End If
                        If recv.Count > 0 Then
                            ms.Write(buffer, 0, recv.Count)
                        End If
                        If recv.EndOfMessage Then Exit Do
                    Loop
                    Return Encoding.UTF8.GetString(ms.ToArray())
                End Using
            End Function

            ''' <summary>
            ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
            ''' </summary>
            Public Sub Dispose() Implements IDisposable.Dispose
                If _disposed Then Return
                _disposed = True
                Try
                    _ws.Dispose()
                Catch
                End Try
            End Sub
        End Class

#End Region

    End Class

End Namespace
