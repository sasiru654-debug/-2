Option Strict On
Option Explicit On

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

    Public Class XBrowserDmResult
        Public Property Success As Boolean = False
        Public Property Canceled As Boolean = False
        Public Property OpenedProfileOnly As Boolean = False
        Public Property UsedBrowserPath As String = ""
        Public Property TargetHandle As String = ""
        Public Property FinalUrl As String = ""
        Public Property Message As String = ""
    End Class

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
        Private Sub New()
        End Sub

        Private Shared ReadOnly _http As New HttpClient() With {
            .Timeout = TimeSpan.FromSeconds(5)
        }

        Public Const DefaultDebugPort As Integer = 9322
        Public Const BrowserTypeAuto As String = "Auto"
        Public Const BrowserTypeChrome As String = "Chrome"
        Public Const BrowserTypeEdge As String = "Edge"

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

        Public Shared Function NormalizeHandleForUrl(rawXAccount As String) As String
            Dim norm As String = PhotoInfoService.NormalizeXAccount(rawXAccount)
            If String.IsNullOrWhiteSpace(norm) Then Return ""
            Return norm.Trim().TrimStart("@"c)
        End Function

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

        Public Shared Function ResolveBrowserExePath(Optional configuredExePath As String = "",
                                                     Optional browserType As String = BrowserTypeAuto) As String
            Return ResolveBrowser(browserType, configuredExePath).ExePath
        End Function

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
                res.Message = String.Format("{0} を開きました。未ログインの場合はこのブラウザで X にログインしてください（ログイン状態は次回以降も保持されます）。", browserInfo.DisplayName)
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

                Using cdp As New CdpClient()
                    Await cdp.ConnectAsync(targetInfo.WebSocketDebuggerUrl, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Page.enable", Nothing, ct).ConfigureAwait(False)
                    Await cdp.SendCommandAsync("Runtime.enable", Nothing, ct).ConfigureAwait(False)
                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)

                    ReportStatus(statusCallback, String.Format("X プロフィールを開いています（@{0}）...", handle))
                    Await cdp.SendCommandAsync("Page.navigate", New Dictionary(Of String, Object)() From {{"url", profileUrl}}, ct).ConfigureAwait(False)
                    Await Task.Delay(900, ct).ConfigureAwait(False)

                    Dim dmButtonClicked As Boolean = False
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

                        Dim probe As DomProbeResult = Await ProbeXPageStateAsync(cdp, handle, ct).ConfigureAwait(False)
                        If probe IsNot Nothing Then
                            res.FinalUrl = probe.Url

                            Select Case probe.State
                                Case "login_required"
                                    loginWasNeeded = True
                                    profileLoadedNoDmSinceUtc = Nothing
                                    If Not waitingLoginNotified Then
                                        waitingLoginNotified = True
                                        deadlineUtc = DateTime.UtcNow.AddMinutes(3)
                                        Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                                        ReportStatus(statusCallback, "X に未ログインです。開いたブラウザで X にログインしてください（完了後に自動続行します）...")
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
                                    Exit While

                                Case "profile_dm_button"
                                    profileLoadedNoDmSinceUtc = Nothing
                                    If Not dmButtonClicked Then
                                        dmButtonClicked = True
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
                        res.OpenedProfileOnly = True
                        res.Message = String.Format("@{0} の DM 入力欄を時間内に検出できませんでした。開いたブラウザで手動貼り付け（Ctrl+V）してください（メッセージはコピー済みです）。", handle)
                        Return res
                    End If

                    ReportStatus(statusCallback, String.Format("@{0} の DM 入力欄へメッセージを貼り付けています...", handle))
                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)

                    Dim pasted As Boolean = Await PasteMessageIntoComposerAsync(cdp, composerX, composerY, composerIsTextarea, cleanMsg, ct).ConfigureAwait(False)
                    If Not pasted Then
                        res.OpenedProfileOnly = True
                        res.Message = String.Format("@{0} の DM 画面を開きましたが、入力欄への自動貼り付けを完了できませんでした。ブラウザの入力欄で Ctrl+V を押してください（コピー済みです）。", handle)
                        Return res
                    End If

                    Await BringTargetWindowToFrontAsync(cdp, targetInfo.Id, ct).ConfigureAwait(False)
                    res.Success = True
                    res.Message = String.Format("@{0} の X DM 入力欄へメッセージを貼り付けました。ブラウザで内容を確認して送信してください。", handle)
                    AppLogger.Write("XBrowserDmService", String.Format("X DM 自動貼り付け成功: Handle=@{0}, Url={1}", handle, res.FinalUrl), "INFO")
                    Return res
                End Using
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

        Private Shared Function IsUrlForHandle(url As String, handle As String) As Boolean
            If String.IsNullOrWhiteSpace(url) OrElse String.IsNullOrWhiteSpace(handle) Then Return False
            Dim needle As String = "/" & handle.Trim().TrimStart("@"c)
            Return url.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        Private Shared Sub ReportStatus(cb As Action(Of String), msg As String)
            If cb Is Nothing Then Return
            Try
                cb(msg)
            Catch
            End Try
        End Sub

#Region "Browser Launch & CDP Target Discovery"

        Private Class CdpPageTarget
            Public Property Id As String = ""
            Public Property Type As String = ""
            Public Property Url As String = ""
            Public Property WebSocketDebuggerUrl As String = ""
        End Class

        Private Class DomProbeResult
            Public Property State As String = "loading"
            Public Property Url As String = ""
            Public Property CenterX As Double = 0
            Public Property CenterY As Double = 0
            Public Property IsTextarea As Boolean = False
        End Class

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

        Private Shared Async Function TryListPageTargetsAsync(port As Integer, ct As CancellationToken) As Task(Of List(Of CdpPageTarget))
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
                                If Not String.Equals(tType, "page", StringComparison.OrdinalIgnoreCase) Then Continue For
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

        Private Shared Function ReadJsonString(elem As JsonElement, propName As String) As String
            Dim p As JsonElement
            If elem.ValueKind = JsonValueKind.Object AndAlso elem.TryGetProperty(propName, p) AndAlso p.ValueKind = JsonValueKind.String Then
                Return If(p.GetString(), "")
            End If
            Return ""
        End Function

#End Region

#Region "CDP DOM Probing, Clicking & Safe Paste (No Auto-Send)"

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

        Private Shared Async Function ProbeXPageStateAsync(cdp As CdpClient, handle As String, ct As CancellationToken) As Task(Of DomProbeResult)
            Dim handleJson As String = JsonSerializer.Serialize(handle.ToLowerInvariant())
            Dim js As String =
                "(function(){" &
                "const url = location.href || '';" &
                "const lowUrl = url.toLowerCase();" &
                "const isVis = (el) => { if(!el) return false; const r = el.getBoundingClientRect(); if(r.width < 4 || r.height < 4) return false; const st = getComputedStyle(el); return st.visibility !== 'hidden' && st.display !== 'none' && parseFloat(st.opacity || '1') > 0.05; };" &
                "const center = (el) => { const r = el.getBoundingClientRect(); return { x: Math.round(r.left + r.width/2), y: Math.round(r.top + r.height/2) }; };" &
                "const hasAccountNav = !!document.querySelector('[data-testid=""SideNav_AccountSwitcher_Button""]');" &
                "if (lowUrl.includes('/i/flow/login') || lowUrl.includes('/login') || (!hasAccountNav && (isVis(document.querySelector('input[name=""text""][autocomplete=""username""]')) || isVis(document.querySelector('[data-testid=""loginButton""]'))))) {" &
                "  return JSON.stringify({ state: 'login_required', url });" &
                "}" &
                "const onDmUrl = lowUrl.includes('/messages') || lowUrl.includes('/i/chat');" &
                "if (onDmUrl) {" &
                "  const pinEl = document.querySelector('[data-testid=""pin-code-input""], input[autocomplete=""one-time-code""], input[type=""password""][inputmode=""numeric""]');" &
                "  if (isVis(pinEl)) return JSON.stringify({ state: 'pin_required', url });" &
                "  const numIn = document.querySelector('input[inputmode=""numeric""]');" &
                "  const bodyTxt = (document.body && document.body.innerText) ? document.body.innerText : '';" &
                "  if (isVis(numIn) && (/passcode|pin|パスコード/i.test(bodyTxt))) return JSON.stringify({ state: 'pin_required', url });" &
                "}" &
                "const findComposer = () => {" &
                "  const primarySels = ['[data-testid=""dm-composer-textarea""]', '[data-testid=""dmComposerTextInput""]'];" &
                "  for (const s of primarySels) { const el = document.querySelector(s); if (isVis(el)) return el; }" &
                "  if (onDmUrl) {" &
                "    const taSels = ['textarea[data-testid*=""dm""]', 'textarea[data-testid*=""chat""]', 'textarea[placeholder*=""Message""]', 'textarea[placeholder*=""メッセージ""]', 'textarea[aria-label*=""Message""]', 'textarea[aria-label*=""メッセージ""]', '[data-testid=""dm-conversation-panel""] textarea', 'main textarea'];" &
                "    for (const s of taSels) { const el = document.querySelector(s); if (isVis(el)) return el; }" &
                "    const boxes = document.querySelectorAll('div[role=""textbox""][contenteditable=""true""]');" &
                "    for (const b of boxes) {" &
                "      const tid = (b.getAttribute('data-testid') || '').toLowerCase();" &
                "      if (tid.includes('search') || tid.includes('tweet')) continue;" &
                "      if (isVis(b)) return b;" &
                "    }" &
                "  }" &
                "  return null;" &
                "};" &
                "const comp = findComposer();" &
                "if (comp) {" &
                "  const c = center(comp);" &
                "  return JSON.stringify({ state: 'composer_ready', url, cx: c.x, cy: c.y, isTextarea: comp.tagName === 'TEXTAREA' });" &
                "}" &
                "const emptyTxt = (document.body && document.body.innerText) ? document.body.innerText : '';" &
                "if (emptyTxt.includes('このアカウントは存在しません') || emptyTxt.includes('This account doesn’t exist') || emptyTxt.includes(""This account doesn't exist"") || emptyTxt.includes('アカウントは凍結されています') || emptyTxt.includes('Account suspended')) {" &
                "  return JSON.stringify({ state: 'account_not_found', url });" &
                "}" &
                "const dmBtnSels = ['[data-testid=""sendDMFromProfile""]', 'button[aria-label=""Message""]', 'button[aria-label=""メッセージ""]', 'a[aria-label=""Message""]', 'a[aria-label=""メッセージ""]', '[data-testid=""primaryColumn""] button[aria-label*=""ダイレクトメッセージ""]', '[data-testid=""primaryColumn""] a[aria-label*=""ダイレクトメッセージ""]'];" &
                "for (const s of dmBtnSels) {" &
                "  const btn = document.querySelector(s);" &
                "  if (isVis(btn)) { const c = center(btn); return JSON.stringify({ state: 'profile_dm_button', url, cx: c.x, cy: c.y }); }" &
                "}" &
                "if (hasAccountNav && !onDmUrl) {" &
                "  const userHeader = document.querySelector('[data-testid=""UserName""]');" &
                "  if (isVis(userHeader)) return JSON.stringify({ state: 'profile_loaded_no_dm', url });" &
                "  const targetH = " & handleJson & ";" &
                "  if (!lowUrl.includes('/' + targetH)) return JSON.stringify({ state: 'logged_in_other', url });" &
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

        Private Shared Async Function PasteMessageIntoComposerAsync(cdp As CdpClient,
                                                                    cx As Double,
                                                                    cy As Double,
                                                                    isTextarea As Boolean,
                                                                    cleanMsg As String,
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
                    Return True
                End If
            Catch
            End Try

            ' 3) 第2手段: React 対応 textarea 直接注入 または contenteditable 合成 paste イベント
            Try
                Dim msgJson As String = JsonSerializer.Serialize(cleanMsg)
                Dim fallbackJs As String =
                    "(function(txt){" &
                    "const findEl = () => document.querySelector('[data-testid=""dm-composer-textarea""]') || document.querySelector('[data-testid=""dmComposerTextInput""]') || document.activeElement;" &
                    "const el = findEl();" &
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
                    "  const cur = (el.innerText || el.textContent || '').trim();" &
                    "  return cur.length > 0 ? '1' : '0';" &
                    "}" &
                    "})(" & msgJson & ")"

                Dim fbRes As String = Await cdp.EvaluateStringAsync(fallbackJs, ct).ConfigureAwait(False)
                Await Task.Delay(250, ct).ConfigureAwait(False)
                If fbRes = "1" AndAlso Await CheckComposerHasTextAsync(cdp, ct).ConfigureAwait(False) Then
                    Return True
                End If
            Catch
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
                Return Await CheckComposerHasTextAsync(cdp, ct).ConfigureAwait(False)
            Catch
                Return False
            End Try
        End Function

        Private Shared Async Function CheckComposerHasTextAsync(cdp As CdpClient, ct As CancellationToken) As Task(Of Boolean)
            Dim js As String =
                "(function(){" &
                "const el = document.querySelector('[data-testid=""dm-composer-textarea""]') || document.querySelector('[data-testid=""dmComposerTextInput""]') || document.querySelector('main textarea') || document.querySelector('div[role=""textbox""][contenteditable=""true""]');" &
                "if (!el) return '0';" &
                "const val = (el.tagName === 'TEXTAREA' || el.tagName === 'INPUT') ? (el.value || '') : (el.innerText || el.textContent || '');" &
                "return val.trim().length > 0 ? '1' : '0';" &
                "})()"
            Dim r As String = Await cdp.EvaluateStringAsync(js, ct).ConfigureAwait(False)
            Return String.Equals(r, "1", StringComparison.Ordinal)
        End Function

#End Region

#Region "Minimal Zero-Dependency CDP WebSocket Client"

        Private NotInheritable Class CdpClient
            Implements IDisposable

            Private ReadOnly _ws As New ClientWebSocket()
            Private _nextId As Integer = 0
            Private _disposed As Boolean = False

            Public Async Function ConnectAsync(wsUrl As String, ct As CancellationToken) As Task
                Await _ws.ConnectAsync(New Uri(wsUrl), ct).ConfigureAwait(False)
            End Function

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

            Public Async Function EvaluateStringAsync(expression As String, ct As CancellationToken) As Task(Of String)
                Dim res As JsonElement = Await SendCommandAsync(
                    "Runtime.evaluate",
                    New Dictionary(Of String, Object)() From {
                        {"expression", expression},
                        {"returnByValue", True},
                        {"awaitPromise", True}
                    },
                    ct).ConfigureAwait(False)

                If res.ValueKind <> JsonValueKind.Object Then Return ""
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
