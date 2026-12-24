Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 DiscordRemoteService.vb
'   Discord Bot API（Webhook / REST / Gateway）による処理完了通知およびスマホからの遠隔電源操作（シャットダウン・スリープ・キャンセル）を担うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Net.WebSockets
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' Discord インタラクティブメッセージのボタンスタイル列挙型。
    ''' </summary>
    Public Enum DiscordButtonStyle
        Primary = 1
        Secondary = 2
        Success = 3
        Danger = 4
    End Enum

    ''' <summary>
    ''' Discord・ボタン・Spec（DiscordButtonSpec）を表すクラス。
    ''' </summary>
    Public Class DiscordButtonSpec
        Public Property ActionId As String = ""
        Public Property Label As String = ""
        Public Property Style As DiscordButtonStyle = DiscordButtonStyle.Secondary

        ''' <summary>
        ''' DiscordButtonSpec のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
        End Sub

        ''' <summary>
        ''' DiscordButtonSpec のインスタンスを初期化する（引数: actionId、label、style）。
        ''' </summary>
        Public Sub New(actionId As String, label As String, style As DiscordButtonStyle)
            Me.ActionId = If(actionId, "")
            Me.Label = If(label, "")
            Me.Style = style
        End Sub
    End Class

    ''' <summary>
    ''' Discord・Bot・写真情報（DiscordBotInfo）を表すクラス。
    ''' </summary>
    Public Class DiscordBotInfo
        Public Property Success As Boolean = False
        Public Property BotId As String = ""
        Public Property Username As String = ""
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' Discord・送付メッセージ・Send・結果（DiscordMessageSendResult）を表すクラス。
    ''' </summary>
    Public Class DiscordMessageSendResult
        Public Property Success As Boolean = False
        Public Property MessageId As String = ""
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' Discord・Interaction・結果（DiscordInteractionResult）を表すクラス。
    ''' </summary>
    Public Class DiscordInteractionResult
        Public Property ActionId As String = ""
        Public Property UserId As String = ""
        Public Property Username As String = ""
        Public Property InteractionId As String = ""
        Public Property InteractionToken As String = ""
        Public Property MessageId As String = ""
        Public Property ReceivedUtc As DateTime = DateTime.UtcNow
    End Class

    ''' <summary>
    ''' Discord Bot API v10 REST 呼び出し・DPAPI トークン暗号化保存・招待URL生成サービス
    ''' </summary>
    Public NotInheritable Class DiscordRemoteService
        ''' <summary>
        ''' 静的ユーティリティクラス DiscordRemoteService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Const ApiBase As String = "https://discord.com/api/v10"
        Private Shared ReadOnly TokenEntropy As Byte() = Encoding.UTF8.GetBytes("PhotoTools.DiscordBot.DPAPI.v1")
        Private Shared ReadOnly _http As HttpClient = CreateHttpClient()

        ''' <summary>
        ''' HTTP通信・クライアントについて新規に生成する。
        ''' </summary>
        Private Shared Function CreateHttpClient() As HttpClient
            Dim client As New HttpClient()
            client.Timeout = TimeSpan.FromSeconds(20)
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PhotoTools/1.0")
            Return client
        End Function

#Region "DPAPI Token Storage"

        ''' <summary>
        ''' Bot・トークンについて対象を保持・存在するかどうかを判定する。
        ''' </summary>
        Public Shared Function HasBotToken(cfg As AppConfig) As Boolean
            If cfg Is Nothing Then Return False
            Dim p As String = cfg.DiscordBotTokenPath
            Return Not String.IsNullOrWhiteSpace(p) AndAlso File.Exists(p)
        End Function

        ''' <summary>
        ''' Bot・トークンについて読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadBotToken(cfg As AppConfig) As String
            If cfg Is Nothing Then Return ""
            Dim p As String = cfg.DiscordBotTokenPath
            If String.IsNullOrWhiteSpace(p) OrElse Not File.Exists(p) Then Return ""
            Try
                Dim cipher As Byte() = File.ReadAllBytes(p)
                If cipher Is Nothing OrElse cipher.Length = 0 Then Return ""
                Dim plain As Byte() = DpapiHelper.UnprotectCurrentUser(cipher, TokenEntropy)
                Return Encoding.UTF8.GetString(plain).Trim()
            Catch ex As Exception
                AppLogger.WriteError("DiscordRemote", ex, "LoadBotToken")
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' Bot・トークンについて現在の内容を保存する。
        ''' </summary>
        Public Shared Sub SaveBotToken(cfg As AppConfig, rawToken As String)
            If cfg Is Nothing Then Throw New ArgumentNullException(NameOf(cfg))
            Dim clean As String = If(rawToken, "").Trim()
            If String.IsNullOrWhiteSpace(clean) Then
                Throw New ArgumentException("Bot トークンが空です。", NameOf(rawToken))
            End If
            Dim p As String = cfg.DiscordBotTokenPath
            Dim dir As String = Path.GetDirectoryName(p)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Dim plain As Byte() = Encoding.UTF8.GetBytes(clean)
            Dim cipher As Byte() = DpapiHelper.ProtectCurrentUser(plain, TokenEntropy)
            File.WriteAllBytes(p, cipher)
        End Sub

        ''' <summary>
        ''' Bot・トークンについて対象を削除する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Sub DeleteBotToken(cfg As AppConfig)
            If cfg Is Nothing Then Return
            Dim p As String = cfg.DiscordBotTokenPath
            Try
                If Not String.IsNullOrWhiteSpace(p) AndAlso File.Exists(p) Then
                    File.Delete(p)
                End If
            Catch ex As Exception
                AppLogger.WriteError("DiscordRemote", ex, "DeleteBotToken")
            End Try
        End Sub

        ''' <summary>
        ''' Redact・トークンに関する処理を実行する。
        ''' </summary>
        Public Shared Function RedactToken(text As String, Optional token As String = "") As String
            Dim s As String = If(text, "")
            If Not String.IsNullOrWhiteSpace(token) Then
                s = s.Replace(token, "***REDACTED***")
            End If
            Return s
        End Function

#End Region

#Region "Custom ID & Invite URL"

        ''' <summary>
        ''' Generate・セッション・Nonceに関する処理を実行する。
        ''' </summary>
        Public Shared Function GenerateSessionNonce() As String
            Return Guid.NewGuid().ToString("N").Substring(0, 12)
        End Function

        ''' <summary>
        ''' カスタム・Idについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildCustomId(sessionNonce As String, actionId As String) As String
            Return "pt:" & If(sessionNonce, "").Trim() & ":" & If(actionId, "").Trim()
        End Function

        ''' <summary>
        ''' Bot・Invite・URLについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildBotInviteUrl(clientId As String) As String
            Dim id As String = If(clientId, "").Trim()
            If String.IsNullOrWhiteSpace(id) Then Return ""
            ' 84992 = View Channel(1024) + Send Messages(2048) + Embed Links(16384) + Read Message History(65536)
            Return "https://discord.com/oauth2/authorize?client_id=" & Uri.EscapeDataString(id) & "&permissions=84992&scope=bot"
        End Function

#End Region

#Region "REST API v10"

        ''' <summary>
        ''' Bot・トークンについて非同期で入力値や前提条件の妥当性を検証する。
        ''' </summary>
        Public Shared Async Function ValidateBotTokenAsync(token As String, Optional ct As CancellationToken = Nothing) As Task(Of DiscordBotInfo)
            Dim res As New DiscordBotInfo()
            Dim cleanToken As String = If(token, "").Trim()
            If String.IsNullOrWhiteSpace(cleanToken) Then
                res.ErrorMessage = "Bot トークンが入力されていません。"
                Return res
            End If

            Try
                Using req As New HttpRequestMessage(HttpMethod.Get, ApiBase & "/users/@me")
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bot", cleanToken)
                    Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                        Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                        If Not resp.IsSuccessStatusCode Then
                            res.ErrorMessage = String.Format("Discord 認証エラー (HTTP {0}): {1}", CInt(resp.StatusCode), TruncateError(body))
                            Return res
                        End If

                        Using doc As JsonDocument = JsonDocument.Parse(body)
                            Dim root As JsonElement = doc.RootElement
                            res.BotId = GetJsonString(root, "id")
                            res.Username = GetJsonString(root, "username")
                            res.Success = Not String.IsNullOrWhiteSpace(res.BotId)
                            If Not res.Success Then
                                res.ErrorMessage = "Bot 情報の解析に失敗しました。"
                            End If
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                res.ErrorMessage = "接続に失敗しました: " & RedactToken(ex.Message, cleanToken)
            End Try
            Return res
        End Function

        ''' <summary>
        ''' 送付メッセージ・Buttonsについて非同期でメッセージまたは通知を送信する。
        ''' </summary>
        Public Shared Async Function SendMessageWithButtonsAsync(token As String,
                                                                 channelId As String,
                                                                 content As String,
                                                                 sessionNonce As String,
                                                                 buttons As IReadOnlyList(Of DiscordButtonSpec),
                                                                 Optional ct As CancellationToken = Nothing) As Task(Of DiscordMessageSendResult)
            Dim res As New DiscordMessageSendResult()
            Dim cleanToken As String = If(token, "").Trim()
            Dim cleanChannel As String = If(channelId, "").Trim()

            If String.IsNullOrWhiteSpace(cleanToken) Then
                res.ErrorMessage = "Discord Bot トークンが設定されていません。"
                Return res
            End If
            If String.IsNullOrWhiteSpace(cleanChannel) Then
                res.ErrorMessage = "Discord チャンネル ID が設定されていません。"
                Return res
            End If

            Try
                Dim payload As New Dictionary(Of String, Object)()
                payload("content") = If(content, "")
                payload("components") = BuildComponentsPayload(sessionNonce, buttons)

                Dim json As String = JsonSerializer.Serialize(payload)
                Dim url As String = ApiBase & "/channels/" & Uri.EscapeDataString(cleanChannel) & "/messages"

                Using req As New HttpRequestMessage(HttpMethod.Post, url)
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bot", cleanToken)
                    req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                    Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                        Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                        If Not resp.IsSuccessStatusCode Then
                            res.ErrorMessage = String.Format("メッセージ送信失敗 (HTTP {0}): {1}", CInt(resp.StatusCode), TruncateError(body))
                            Return res
                        End If
                        Using doc As JsonDocument = JsonDocument.Parse(body)
                            res.MessageId = GetJsonString(doc.RootElement, "id")
                            res.Success = True
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                res.ErrorMessage = "送信例外: " & RedactToken(ex.Message, cleanToken)
            End Try
            Return res
        End Function

        ''' <summary>
        ''' 送付メッセージについて非同期で状態を最新の内容へ更新する。
        ''' </summary>
        Public Shared Async Function UpdateMessageAsync(token As String,
                                                        channelId As String,
                                                        messageId As String,
                                                        content As String,
                                                        Optional sessionNonce As String = "",
                                                        Optional buttons As IReadOnlyList(Of DiscordButtonSpec) = Nothing,
                                                        Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
            Dim cleanToken As String = If(token, "").Trim()
            Dim cleanChannel As String = If(channelId, "").Trim()
            Dim cleanMsg As String = If(messageId, "").Trim()
            If String.IsNullOrWhiteSpace(cleanToken) OrElse String.IsNullOrWhiteSpace(cleanChannel) OrElse String.IsNullOrWhiteSpace(cleanMsg) Then
                Return False
            End If

            Try
                Dim payload As New Dictionary(Of String, Object)()
                payload("content") = If(content, "")
                payload("components") = BuildComponentsPayload(sessionNonce, buttons)

                Dim json As String = JsonSerializer.Serialize(payload)
                Dim url As String = ApiBase & "/channels/" & Uri.EscapeDataString(cleanChannel) & "/messages/" & Uri.EscapeDataString(cleanMsg)

                Using req As New HttpRequestMessage(HttpMethod.Patch, url)
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bot", cleanToken)
                    req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                    Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                        Return resp.IsSuccessStatusCode
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteWarn("DiscordRemote", "UpdateMessage 失敗: " & RedactToken(ex.Message, cleanToken))
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Respond・更新・送付メッセージに関する非同期で処理を実行する。
        ''' </summary>
        Public Shared Async Function RespondUpdateMessageAsync(interactionId As String,
                                                               interactionToken As String,
                                                               newContent As String,
                                                               Optional sessionNonce As String = "",
                                                               Optional buttons As IReadOnlyList(Of DiscordButtonSpec) = Nothing,
                                                               Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
            If String.IsNullOrWhiteSpace(interactionId) OrElse String.IsNullOrWhiteSpace(interactionToken) Then
                Return False
            End If

            Try
                Dim dataObj As New Dictionary(Of String, Object)()
                dataObj("content") = If(newContent, "")
                dataObj("components") = BuildComponentsPayload(sessionNonce, buttons)

                Dim payload As New Dictionary(Of String, Object)()
                payload("type") = 7 ' UPDATE_MESSAGE
                payload("data") = dataObj

                Dim json As String = JsonSerializer.Serialize(payload)
                Dim url As String = ApiBase & "/interactions/" & Uri.EscapeDataString(interactionId) & "/" & Uri.EscapeDataString(interactionToken) & "/callback"

                Using req As New HttpRequestMessage(HttpMethod.Post, url)
                    req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                    Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                        Return resp.IsSuccessStatusCode
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteWarn("DiscordRemote", "RespondUpdateMessage 失敗: " & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Respond・Ephemeralに関する非同期で処理を実行する。
        ''' </summary>
        Public Shared Async Function RespondEphemeralAsync(interactionId As String,
                                                           interactionToken As String,
                                                           message As String,
                                                           Optional ct As CancellationToken = Nothing) As Task(Of Boolean)
            If String.IsNullOrWhiteSpace(interactionId) OrElse String.IsNullOrWhiteSpace(interactionToken) Then
                Return False
            End If

            Try
                Dim dataObj As New Dictionary(Of String, Object)()
                dataObj("content") = If(message, "")
                dataObj("flags") = 64 ' EPHEMERAL

                Dim payload As New Dictionary(Of String, Object)()
                payload("type") = 4 ' CHANNEL_MESSAGE_WITH_SOURCE
                payload("data") = dataObj

                Dim json As String = JsonSerializer.Serialize(payload)
                Dim url As String = ApiBase & "/interactions/" & Uri.EscapeDataString(interactionId) & "/" & Uri.EscapeDataString(interactionToken) & "/callback"

                Using req As New HttpRequestMessage(HttpMethod.Post, url)
                    req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                    Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                        Return resp.IsSuccessStatusCode
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteWarn("DiscordRemote", "RespondEphemeral 失敗: " & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Components・ペイロードについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildComponentsPayload(sessionNonce As String, buttons As IReadOnlyList(Of DiscordButtonSpec)) As List(Of Object)
            Dim rows As New List(Of Object)()
            If buttons Is Nothing OrElse buttons.Count = 0 Then Return rows

            Dim currentRow As New List(Of Object)()
            For Each btn In buttons
                If btn Is Nothing Then Continue For
                Dim btnObj As New Dictionary(Of String, Object)()
                btnObj("type") = 2 ' Button
                btnObj("style") = CInt(btn.Style)
                btnObj("label") = If(btn.Label, "")
                btnObj("custom_id") = BuildCustomId(sessionNonce, btn.ActionId)
                currentRow.Add(btnObj)

                If currentRow.Count = 5 Then
                    Dim rowObj As New Dictionary(Of String, Object)()
                    rowObj("type") = 1 ' ActionRow
                    rowObj("components") = currentRow
                    rows.Add(rowObj)
                    currentRow = New List(Of Object)()
                End If
            Next

            If currentRow.Count > 0 Then
                Dim rowObj As New Dictionary(Of String, Object)()
                rowObj("type") = 1 ' ActionRow
                rowObj("components") = currentRow
                rows.Add(rowObj)
            End If

            Return rows
        End Function

        ''' <summary>
        ''' JSON・文字列について対象の値または情報を取得する。
        ''' </summary>
        Friend Shared Function GetJsonString(el As JsonElement, propName As String) As String
            Dim child As JsonElement
            If el.ValueKind = JsonValueKind.Object AndAlso el.TryGetProperty(propName, child) AndAlso child.ValueKind = JsonValueKind.String Then
                Return If(child.GetString(), "")
            End If
            Return ""
        End Function

        ''' <summary>
        ''' Truncate・エラーに関する処理を実行する。
        ''' </summary>
        Private Shared Function TruncateError(body As String) As String
            Dim s As String = If(body, "").Replace(ControlChars.Cr, " "c).Replace(ControlChars.Lf, " "c).Trim()
            If s.Length > 180 Then Return s.Substring(0, 180) & "..."
            Return s
        End Function

#End Region
    End Class

    ''' <summary>
    ''' Discord Gateway v10 (ClientWebSocket, intents=0) によるボタンタップ受信セッション。
    ''' ポート開放・外部ライブラリ・特権インテント不要で、指定ユーザーID・一時nonce・有効期限を厳格検証する。
    ''' </summary>
    Public Class DiscordRemoteSession
        Implements IDisposable

        Private Const GatewayUrl As String = "wss://gateway.discord.gg/?v=10&encoding=json"

        Private ReadOnly _botToken As String
        Private ReadOnly _allowedUserId As String
        Private ReadOnly _cts As New CancellationTokenSource()
        Private ReadOnly _syncLock As New Object()

        Private _ws As ClientWebSocket = Nothing
        Private _lastSequence As Integer? = Nothing
        Private _heartbeatIntervalMs As Integer = 41250
        Private _readyTcs As New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)

        Private _expectedNonce As String = ""
        Private _expiresUtc As DateTime = DateTime.MinValue
        Private _pendingActionTcs As TaskCompletionSource(Of DiscordInteractionResult) = Nothing

        Private _loopTask As Task = Nothing
        Private _disposed As Boolean = False

        ''' <summary>
        ''' DiscordRemoteSession のインスタンスを初期化する（引数: botToken、allowedUserId）。
        ''' </summary>
        Public Sub New(botToken As String, allowedUserId As String)
            _botToken = If(botToken, "").Trim()
            _allowedUserId = If(allowedUserId, "").Trim()
        End Sub

        ''' <summary>
        ''' Wait・Readyについて非同期で処理・監視・タイマーを開始する。
        ''' </summary>
        Public Async Function StartAndWaitReadyAsync(Optional timeoutMs As Integer = 15000,
                                                     Optional externalCt As CancellationToken = Nothing) As Task(Of Boolean)
            If String.IsNullOrWhiteSpace(_botToken) Then Return False
            If _loopTask Is Nothing Then
                _loopTask = Task.Run(Function() GatewaySupervisorLoopAsync(_cts.Token))
            End If

            Using linked As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token, externalCt)
                Dim delayTask As Task = Task.Delay(Math.Max(2000, timeoutMs), linked.Token)
                Dim finished As Task = Await Task.WhenAny(_readyTcs.Task, delayTask).ConfigureAwait(False)
                If finished Is _readyTcs.Task Then
                    Return Await _readyTcs.Task.ConfigureAwait(False)
                End If
                Return False
            End Using
        End Function

        ''' <summary>
        ''' 指定 nonce の最初の許可済みボタン押下を待機する（ワンタイム）。
        ''' </summary>
        Public Function ExpectAction(sessionNonce As String, expiresUtc As DateTime) As Task(Of DiscordInteractionResult)
            Dim tcs As New TaskCompletionSource(Of DiscordInteractionResult)(TaskCreationOptions.RunContinuationsAsynchronously)
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                If _pendingActionTcs IsNot Nothing AndAlso Not _pendingActionTcs.Task.IsCompleted Then
                    _pendingActionTcs.TrySetCanceled()
                End If
                _expectedNonce = If(sessionNonce, "").Trim()
                _expiresUtc = expiresUtc
                _pendingActionTcs = tcs
            End SyncLock
            Return tcs.Task
        End Function

        ''' <summary>
        ''' Expected・アクションについて内容や選択状態をクリアする。
        ''' </summary>
        Public Sub ClearExpectedAction()
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                _expectedNonce = ""
                _expiresUtc = DateTime.MinValue
                If _pendingActionTcs IsNot Nothing AndAlso Not _pendingActionTcs.Task.IsCompleted Then
                    _pendingActionTcs.TrySetCanceled()
                End If
                _pendingActionTcs = Nothing
            End SyncLock
        End Sub

        ''' <summary>
        ''' Gateway接続・Supervisor・Loopに関する非同期で処理を実行する。
        ''' </summary>
        Private Async Function GatewaySupervisorLoopAsync(ct As CancellationToken) As Task
            While Not ct.IsCancellationRequested
                Dim ws As New ClientWebSocket()
                Dim hbCts As New CancellationTokenSource()
                Dim shouldExit As Boolean = False
                Try
                    ' マルチスレッド競合を防ぐため排他ロックを取得する
                    SyncLock _syncLock
                        _ws = ws
                    End SyncLock

                    Await ws.ConnectAsync(New Uri(GatewayUrl), ct).ConfigureAwait(False)
                    Await ReceiveLoopAsync(ws, hbCts, ct).ConfigureAwait(False)
                Catch ex As OperationCanceledException
                    shouldExit = True
                Catch ex As Exception
                    AppLogger.WriteWarn("DiscordGateway", "接続中断: " & DiscordRemoteService.RedactToken(ex.Message, _botToken))
                Finally
                    Try
                        hbCts.Cancel()
                        hbCts.Dispose()
                    Catch
                    End Try
                    ' マルチスレッド競合を防ぐため排他ロックを取得する
                    SyncLock _syncLock
                        If _ws Is ws Then _ws = Nothing
                    End SyncLock
                End Try

                Try
                    If ws.State = WebSocketState.Open Then
                        Await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None).ConfigureAwait(False)
                    End If
                Catch
                End Try
                Try
                    ws.Dispose()
                Catch
                End Try

                If shouldExit Then Exit While

                If Not ct.IsCancellationRequested Then
                    Try
                        Await Task.Delay(2500, ct).ConfigureAwait(False)
                    Catch
                        Exit While
                    End Try
                End If
            End While

            _readyTcs.TrySetResult(False)
        End Function

        ''' <summary>
        ''' Receive・Loopに関する非同期で処理を実行する。
        ''' </summary>
        Private Async Function ReceiveLoopAsync(ws As ClientWebSocket,
                                                hbCts As CancellationTokenSource,
                                                ct As CancellationToken) As Task
            Dim buffer(8191) As Byte
            Dim heartbeatStarted As Boolean = False

            While ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested
                Dim jsonText As String = Await ReceiveFullTextMessageAsync(ws, buffer, ct).ConfigureAwait(False)
                If jsonText Is Nothing Then Exit While
                If String.IsNullOrWhiteSpace(jsonText) Then Continue While

                Try
                    Using doc As JsonDocument = JsonDocument.Parse(jsonText)
                        Dim root As JsonElement = doc.RootElement
                        Dim opEl As JsonElement
                        If Not root.TryGetProperty("op", opEl) OrElse opEl.ValueKind <> JsonValueKind.Number Then Continue While
                        Dim op As Integer = opEl.GetInt32()

                        Dim sEl As JsonElement
                        If root.TryGetProperty("s", sEl) AndAlso sEl.ValueKind = JsonValueKind.Number Then
                            _lastSequence = sEl.GetInt32()
                        End If

                        Select Case op
                            Case 10 ' HELLO
                                Dim dEl As JsonElement
                                If root.TryGetProperty("d", dEl) AndAlso dEl.ValueKind = JsonValueKind.Object Then
                                    Dim hbEl As JsonElement
                                    If dEl.TryGetProperty("heartbeat_interval", hbEl) AndAlso hbEl.ValueKind = JsonValueKind.Number Then
                                        _heartbeatIntervalMs = Math.Max(5000, hbEl.GetInt32())
                                    End If
                                End If

                                If Not heartbeatStarted Then
                                    heartbeatStarted = True
                                    Dim linkedHb As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct, hbCts.Token)
                                    Dim ignoredTask As Task = Task.Run(Async Function()
                                                                           Using linkedHb
                                                                               Await HeartbeatLoopAsync(ws, linkedHb.Token).ConfigureAwait(False)
                                                                           End Using
                                                                       End Function)
                                End If

                                Await SendIdentifyAsync(ws, ct).ConfigureAwait(False)

                            Case 1 ' HEARTBEAT request
                                Await SendHeartbeatAsync(ws, ct).ConfigureAwait(False)

                            Case 7, 9 ' RECONNECT / INVALID_SESSION
                                AppLogger.WriteWarn("DiscordGateway", "Gateway 再接続要求を受信 (op=" & op.ToString() & ")")
                                Exit While

                            Case 0 ' DISPATCH
                                Dim eventName As String = DiscordRemoteService.GetJsonString(root, "t")
                                If String.Equals(eventName, "READY", StringComparison.OrdinalIgnoreCase) Then
                                    AppLogger.Write("DiscordGateway", "Discord Gateway 接続完了 (READY)", "INFO")
                                    _readyTcs.TrySetResult(True)
                                ElseIf String.Equals(eventName, "INTERACTION_CREATE", StringComparison.OrdinalIgnoreCase) Then
                                    Dim dEl As JsonElement
                                    If root.TryGetProperty("d", dEl) AndAlso dEl.ValueKind = JsonValueKind.Object Then
                                        HandleInteractionCreate(dEl)
                                    End If
                                End If
                        End Select
                    End Using
                Catch ex As Exception
                    AppLogger.WriteWarn("DiscordGateway", "メッセージ処理例外: " & ex.Message)
                End Try
            End While
        End Function

        ''' <summary>
        ''' Receive・完全・文字列・送付メッセージに関する非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function ReceiveFullTextMessageAsync(ws As ClientWebSocket,
                                                                  buffer As Byte(),
                                                                  ct As CancellationToken) As Task(Of String)
            Using ms As New MemoryStream()
                While True
                    Dim seg As New ArraySegment(Of Byte)(buffer)
                    Dim result As WebSocketReceiveResult = Await ws.ReceiveAsync(seg, ct).ConfigureAwait(False)
                    If result.MessageType = WebSocketMessageType.Close Then
                        Return Nothing
                    End If
                    If result.Count > 0 Then
                        ms.Write(buffer, 0, result.Count)
                    End If
                    If result.EndOfMessage Then
                        Exit While
                    End If
                End While
                Return Encoding.UTF8.GetString(ms.ToArray())
            End Using
        End Function

        ''' <summary>
        ''' ハートビート・Loopに関する非同期で処理を実行する。
        ''' </summary>
        Private Async Function HeartbeatLoopAsync(ws As ClientWebSocket, ct As CancellationToken) As Task
            Try
                ' 初回は少しランダムジッター後に送信
                Await Task.Delay(Math.Min(5000, _heartbeatIntervalMs \ 2), ct).ConfigureAwait(False)
                While ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested
                    Await SendHeartbeatAsync(ws, ct).ConfigureAwait(False)
                    Await Task.Delay(_heartbeatIntervalMs, ct).ConfigureAwait(False)
                End While
            Catch
            End Try
        End Function

        ''' <summary>
        ''' ハートビートについて非同期でメッセージまたは通知を送信する。
        ''' </summary>
        Private Async Function SendHeartbeatAsync(ws As ClientWebSocket, ct As CancellationToken) As Task
            Dim payload As New Dictionary(Of String, Object)()
            payload("op") = 1
            payload("d") = If(_lastSequence.HasValue, CObj(_lastSequence.Value), Nothing)
            Await SendJsonAsync(ws, payload, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' Identifyについて非同期でメッセージまたは通知を送信する。
        ''' </summary>
        Private Async Function SendIdentifyAsync(ws As ClientWebSocket, ct As CancellationToken) As Task
            Dim props As New Dictionary(Of String, Object)()
            props("os") = "windows"
            props("browser") = "PhotoTools"
            props("device") = "PhotoTools"

            Dim dataObj As New Dictionary(Of String, Object)()
            dataObj("token") = _botToken
            dataObj("intents") = 0
            dataObj("properties") = props

            Dim payload As New Dictionary(Of String, Object)()
            payload("op") = 2
            payload("d") = dataObj

            Await SendJsonAsync(ws, payload, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' JSONについて非同期でメッセージまたは通知を送信する。
        ''' </summary>
        Private Shared Async Function SendJsonAsync(ws As ClientWebSocket, payload As Object, ct As CancellationToken) As Task
            If ws Is Nothing OrElse ws.State <> WebSocketState.Open Then Return
            Dim json As String = JsonSerializer.Serialize(payload)
            Dim bytes As Byte() = Encoding.UTF8.GetBytes(json)
            Await ws.SendAsync(New ArraySegment(Of Byte)(bytes), WebSocketMessageType.Text, True, ct).ConfigureAwait(False)
        End Function

        ''' <summary>
        ''' Interaction・Createについてイベントまたは要求を処理する。
        ''' </summary>
        Private Sub HandleInteractionCreate(d As JsonElement)
            Dim typeEl As JsonElement
            If Not d.TryGetProperty("type", typeEl) OrElse typeEl.ValueKind <> JsonValueKind.Number Then Return
            If typeEl.GetInt32() <> 3 Then Return ' 3 = MESSAGE_COMPONENT (Button)

            Dim interactionId As String = DiscordRemoteService.GetJsonString(d, "id")
            Dim interactionToken As String = DiscordRemoteService.GetJsonString(d, "token")
            If String.IsNullOrWhiteSpace(interactionId) OrElse String.IsNullOrWhiteSpace(interactionToken) Then Return

            Dim customId As String = ""
            Dim dataEl As JsonElement
            If d.TryGetProperty("data", dataEl) AndAlso dataEl.ValueKind = JsonValueKind.Object Then
                customId = DiscordRemoteService.GetJsonString(dataEl, "custom_id")
            End If
            If Not customId.StartsWith("pt:", StringComparison.Ordinal) Then Return

            Dim parts As String() = customId.Split(":"c)
            If parts.Length <> 3 Then Return
            Dim nonce As String = parts(1)
            Dim actionId As String = parts(2)

            Dim messageId As String = ""
            Dim msgEl As JsonElement
            If d.TryGetProperty("message", msgEl) AndAlso msgEl.ValueKind = JsonValueKind.Object Then
                messageId = DiscordRemoteService.GetJsonString(msgEl, "id")
            End If

            Dim userId As String = ""
            Dim username As String = ""
            Dim memberEl As JsonElement
            Dim userEl As JsonElement
            If d.TryGetProperty("member", memberEl) AndAlso memberEl.ValueKind = JsonValueKind.Object AndAlso
               memberEl.TryGetProperty("user", userEl) AndAlso userEl.ValueKind = JsonValueKind.Object Then
                userId = DiscordRemoteService.GetJsonString(userEl, "id")
                username = DiscordRemoteService.GetJsonString(userEl, "username")
            ElseIf d.TryGetProperty("user", userEl) AndAlso userEl.ValueKind = JsonValueKind.Object Then
                userId = DiscordRemoteService.GetJsonString(userEl, "id")
                username = DiscordRemoteService.GetJsonString(userEl, "username")
            End If

            ' 1) 許可ユーザー ID の厳格検証
            If String.IsNullOrWhiteSpace(_allowedUserId) OrElse
               Not String.Equals(userId, _allowedUserId, StringComparison.Ordinal) Then
                AppLogger.WriteWarn("DiscordGateway", String.Format("未許可ユーザーからの操作を拒否しました: UserId={0}, Action={1}", userId, actionId))
                Dim ignoredAuth As Task = DiscordRemoteService.RespondEphemeralAsync(
                    interactionId,
                    interactionToken,
                    "このボタンを操作する権限がありません（PhotoTools で許可されたユーザーIDと一致しません）。")
                Return
            End If

            ' 2) アクティブ nonce・有効期限検証
            Dim tcsToComplete As TaskCompletionSource(Of DiscordInteractionResult) = Nothing
            Dim expiredOrMismatch As Boolean = False

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                If String.IsNullOrWhiteSpace(_expectedNonce) OrElse
                   Not String.Equals(nonce, _expectedNonce, StringComparison.Ordinal) OrElse
                   DateTime.UtcNow > _expiresUtc OrElse
                   _pendingActionTcs Is Nothing OrElse
                   _pendingActionTcs.Task.IsCompleted Then
                    expiredOrMismatch = True
                Else
                    tcsToComplete = _pendingActionTcs
                    _expectedNonce = ""
                    _pendingActionTcs = Nothing
                End If
            End SyncLock

            If expiredOrMismatch OrElse tcsToComplete Is Nothing Then
                Dim ignoredExp As Task = DiscordRemoteService.RespondEphemeralAsync(
                    interactionId,
                    interactionToken,
                    "この操作ボタンはすでに処理済み、または有効期限切れです。")
                Return
            End If

            Dim result As New DiscordInteractionResult() With {
                .ActionId = actionId,
                .UserId = userId,
                .Username = username,
                .InteractionId = interactionId,
                .InteractionToken = interactionToken,
                .MessageId = messageId,
                .ReceivedUtc = DateTime.UtcNow
            }
            AppLogger.Write("DiscordGateway", String.Format("Discord ボタン操作を受信: Action={0} / User={1}({2})", actionId, username, userId), "INFO")
            tcsToComplete.TrySetResult(result)
        End Sub

        ''' <summary>
        ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
        ''' </summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            If _disposed Then Return
            _disposed = True
            ClearExpectedAction()
            Try
                _cts.Cancel()
            Catch
            End Try
            Try
                _cts.Dispose()
            Catch
            End Try
        End Sub
    End Class

End Namespace
