Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 OnlineXNameResolverService.vb
'   抽出された X アカウント ID や表示名候補について、オンライン照合や既存 DB との名寄せを行い確度スコアを算出する名前解決サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Models

Namespace Services

    ''' <summary>
    ''' X (@handle) の表示名をオンラインから自動取得するリゾルバ。
    ''' 厳密なハンドル検証 (^[A-Za-z0-9_]{1,15}$) とセッション内キャッシュ・礼儀正しいウェイト付きで多段フォールバックします。
    ''' </summary>
    Public NotInheritable Class OnlineXNameResolverService
        ''' <summary>
        ''' 静的ユーティリティクラス OnlineXNameResolverService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _http As HttpClient = CreateHttpClient()

        ''' <summary>
        ''' HTTP通信・クライアントについて新規に生成する。
        ''' </summary>
        Private Shared Function CreateHttpClient() As HttpClient
            Dim handler As New HttpClientHandler() With {
                .AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate,
                .AllowAutoRedirect = True
            }
            Dim client As New HttpClient(handler) With {
                .Timeout = TimeSpan.FromSeconds(10)
            }
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36")
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("ja,en-US;q=0.9,en;q=0.8")
            Return client
        End Function

        ''' <summary>
        ''' 単一 @handle の表示名をオンライン取得し、キャッシュへ保存します。
        ''' </summary>
        Public Shared Async Function ResolveSingleHandleOnlineAsync(rawHandle As String,
                                                                    session As LegacyScanSession,
                                                                    forceRefresh As Boolean,
                                                                    ct As CancellationToken) As Task(Of OnlineProfileCacheEntry)
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(rawHandle)
            If String.IsNullOrWhiteSpace(norm) Then
                Return New OnlineProfileCacheEntry() With {
                    .Handle = If(rawHandle, ""),
                    .State = OnlineNameLookupState.NotFoundOrSuspended,
                    .DetailMessage = "無効なXアカウント形式です"
                }
            End If

            LegacySessionService.NormalizeSessionCollections(session)
            Dim cached As OnlineProfileCacheEntry = Nothing
            If Not forceRefresh AndAlso session.OnlineProfileCache.TryGetValue(norm, cached) AndAlso cached IsNot Nothing Then
                If cached.State = OnlineNameLookupState.FetchedOnline OrElse cached.State = OnlineNameLookupState.NotFoundOrSuspended Then
                    Return cached
                End If
            End If

            Dim bare As String = norm.TrimStart("@"c)
            Dim entry As New OnlineProfileCacheEntry() With {
                .Handle = norm,
                .FetchedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            }

            ' 戦略1: FxTwitter 公開ユーザーJSON API (https://api.fxtwitter.com/{handle})
            Dim fxRes As Tuple(Of Boolean, Boolean, String, String) = Await TryFetchFromFxTwitterAsync(bare, ct)
            If fxRes.Item1 AndAlso Not String.IsNullOrWhiteSpace(fxRes.Item3) Then
                entry.DisplayName = CleanResolvedDisplayName(fxRes.Item3, bare)
                entry.State = OnlineNameLookupState.FetchedOnline
                entry.DetailMessage = "オンライン取得成功 (FxTwitter)"
                session.OnlineProfileCache(norm) = entry
                Return entry
            End If

            ' 戦略2: X 公開プロフィールHTMLの og:title / JSON-LD メタタグ
            Dim ogRes As Tuple(Of Boolean, Boolean, String, String) = Await TryFetchFromXPublicHtmlAsync(bare, ct)
            If ogRes.Item1 AndAlso Not String.IsNullOrWhiteSpace(ogRes.Item3) Then
                entry.DisplayName = CleanResolvedDisplayName(ogRes.Item3, bare)
                entry.State = OnlineNameLookupState.FetchedOnline
                entry.DetailMessage = "オンライン取得成功 (X公開メタ)"
                session.OnlineProfileCache(norm) = entry
                Return entry
            End If

            ' 戦略3: Twitter/X 公式 oEmbed エンドポイント
            Dim oembedRes As Tuple(Of Boolean, Boolean, String, String) = Await TryFetchFromOEmbedAsync(bare, ct)
            If oembedRes.Item1 AndAlso Not String.IsNullOrWhiteSpace(oembedRes.Item3) Then
                entry.DisplayName = CleanResolvedDisplayName(oembedRes.Item3, bare)
                entry.State = OnlineNameLookupState.FetchedOnline
                entry.DetailMessage = "オンライン取得成功 (oEmbed)"
                session.OnlineProfileCache(norm) = entry
                Return entry
            End If

            ' いずれも取得できなかった場合（404/凍結 vs ネットワークエラーを区別）
            Dim anyNetworkError As Boolean = fxRes.Item2 OrElse ogRes.Item2 OrElse oembedRes.Item2
            If anyNetworkError AndAlso Not String.Equals(fxRes.Item4, "404", StringComparison.Ordinal) Then
                entry.State = OnlineNameLookupState.NetworkError
                entry.DetailMessage = "通信エラーまたはレート制限（時間をおいて再取得してください）"
            Else
                entry.State = OnlineNameLookupState.NotFoundOrSuspended
                entry.DetailMessage = "アカウント未検出・ID変更または凍結の可能性"
            End If

            session.OnlineProfileCache(norm) = entry
            Return entry
        End Function

        ''' <summary>
        ''' セッション内の全未取得（または強制再取得）Xアカウントに対してオンライン表示名を一括取得し、各フォルダ候補へ反映します。
        ''' </summary>
        Public Shared Async Function ResolveAllSessionHandlesAsync(cfg As AppConfig,
                                                                   session As LegacyScanSession,
                                                                   forceRefresh As Boolean,
                                                                   progress As IProgress(Of ScanProgressInfo),
                                                                   logAction As Action(Of String),
                                                                   ct As CancellationToken) As Task(Of Integer)
            LegacySessionService.NormalizeSessionCollections(session)

            ' 重複なしのユニークハンドルを収集
            Dim uniqueHandles As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each f In session.FolderFindings
                If f.Status = LegacyFindingStatus.Excluded Then Continue For
                For Each c In f.Candidates
                    If String.IsNullOrWhiteSpace(c.Handle) Then Continue For
                    If LegacySessionService.IsHandleIgnored(session, c.Handle) Then Continue For
                    Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(c.Handle)
                    If String.IsNullOrWhiteSpace(norm) Then Continue For

                    Dim needsFetch As Boolean = forceRefresh OrElse
                                                c.OnlineLookupState = OnlineNameLookupState.NotFetched OrElse
                                                c.OnlineLookupState = OnlineNameLookupState.FromLocalDb OrElse
                                                c.OnlineLookupState = OnlineNameLookupState.NetworkError
                    If Not needsFetch AndAlso session.OnlineProfileCache.ContainsKey(norm) Then Continue For
                    If seen.Add(norm) Then uniqueHandles.Add(norm)
                Next
            Next

            If logAction IsNot Nothing Then
                logAction(String.Format("X表示名のオンライン自動取得を開始: 対象アカウント {0}件", uniqueHandles.Count))
            End If

            Dim resolvedCount As Integer = 0
            Dim idx As Integer = 0
            For Each handle In uniqueHandles
                ct.ThrowIfCancellationRequested()
                idx += 1
                If progress IsNot Nothing Then
                    progress.Report(New ScanProgressInfo() With {
                        .PhaseLabel = String.Format("X表示名をオンライン取得中 ({0}/{1})", idx, uniqueHandles.Count),
                        .CurrentPath = handle,
                        .ProcessedCount = idx,
                        .TotalCount = uniqueHandles.Count
                    })
                End If

                Dim hadCache As Boolean = (Not forceRefresh) AndAlso session.OnlineProfileCache.ContainsKey(handle) AndAlso
                                          (session.OnlineProfileCache(handle).State = OnlineNameLookupState.FetchedOnline OrElse
                                           session.OnlineProfileCache(handle).State = OnlineNameLookupState.NotFoundOrSuspended)

                Dim entry As OnlineProfileCacheEntry = Await ResolveSingleHandleOnlineAsync(handle, session, forceRefresh, ct)
                If entry.State = OnlineNameLookupState.FetchedOnline Then
                    resolvedCount += 1
                End If

                ' 実通信が発生した場合のみ礼儀正しいインターバルを挟む
                If Not hadCache AndAlso idx < uniqueHandles.Count Then
                    Await Task.Delay(320, ct)
                End If
            Next

            ' セッション内の全候補へキャッシュ結果を反映
            ApplyOnlineCacheToSessionFindings(session)
            LegacyRootScannerService.RecalculateAllFolderStatuses(session)
            LegacySessionService.Save(cfg, session)

            If logAction IsNot Nothing Then
                logAction(String.Format("X表示名のオンライン取得完了: 成功 {0} / {1}件", resolvedCount, uniqueHandles.Count))
            End If
            Return resolvedCount
        End Function

        ''' <summary>
        ''' オンライン照合・キャッシュ・セッション・検出一覧について設定や変更内容を反映・適用する。
        ''' </summary>
        Public Shared Sub ApplyOnlineCacheToSessionFindings(session As LegacyScanSession)
            If session Is Nothing Then Return
            LegacySessionService.NormalizeSessionCollections(session)
            For Each f In session.FolderFindings
                For Each c In f.Candidates
                    Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(c.Handle)
                    If String.IsNullOrWhiteSpace(norm) Then Continue For
                    Dim cached As OnlineProfileCacheEntry = Nothing
                    If session.OnlineProfileCache.TryGetValue(norm, cached) AndAlso cached IsNot Nothing Then
                        c.OnlineLookupState = cached.State
                        c.OnlineStatusNote = cached.DetailMessage
                        If cached.State = OnlineNameLookupState.FetchedOnline AndAlso Not String.IsNullOrWhiteSpace(cached.DisplayName) Then
                            c.DisplayName = cached.DisplayName
                        End If
                    End If
                Next
            Next
        End Sub

        ' Return Tuple: (Success, IsNetworkError, DisplayName, CodeOrReason)
        ''' <summary>
        ''' Fetch・Fx・Twitterについて非同期で例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Async Function TryFetchFromFxTwitterAsync(bareHandle As String, ct As CancellationToken) As Task(Of Tuple(Of Boolean, Boolean, String, String))
            Try
                Dim url As String = "https://api.fxtwitter.com/" & Uri.EscapeDataString(bareHandle)
                Using resp As HttpResponseMessage = Await _http.GetAsync(url, ct)
                    If resp.StatusCode = HttpStatusCode.NotFound Then
                        Return Tuple.Create(False, False, "", "404")
                    End If
                    If Not resp.IsSuccessStatusCode Then
                        Return Tuple.Create(False, True, "", CInt(resp.StatusCode).ToString())
                    End If
                    Dim json As String = Await resp.Content.ReadAsStringAsync(ct)
                    Using doc As JsonDocument = JsonDocument.Parse(json)
                        Dim root As JsonElement = doc.RootElement
                        Dim userEl As JsonElement
                        If root.TryGetProperty("user", userEl) AndAlso userEl.ValueKind = JsonValueKind.Object Then
                            Dim nameEl As JsonElement
                            If userEl.TryGetProperty("name", nameEl) AndAlso nameEl.ValueKind = JsonValueKind.String Then
                                Dim nm As String = If(nameEl.GetString(), "").Trim()
                                If Not String.IsNullOrWhiteSpace(nm) Then
                                    Return Tuple.Create(True, False, nm, "200")
                                End If
                            End If
                        End If
                    End Using
                    Return Tuple.Create(False, False, "", "empty")
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch
                Return Tuple.Create(False, True, "", "network")
            End Try
        End Function

        ''' <summary>
        ''' Fetch・X（旧Twitter）・公開用・HTMLについて非同期で例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Async Function TryFetchFromXPublicHtmlAsync(bareHandle As String, ct As CancellationToken) As Task(Of Tuple(Of Boolean, Boolean, String, String))
            Try
                Dim url As String = "https://x.com/" & Uri.EscapeDataString(bareHandle)
                Using resp As HttpResponseMessage = Await _http.GetAsync(url, ct)
                    If resp.StatusCode = HttpStatusCode.NotFound Then
                        Return Tuple.Create(False, False, "", "404")
                    End If
                    If Not resp.IsSuccessStatusCode Then
                        Return Tuple.Create(False, True, "", CInt(resp.StatusCode).ToString())
                    End If
                    Dim html As String = Await resp.Content.ReadAsStringAsync(ct)
                    If String.IsNullOrWhiteSpace(html) Then Return Tuple.Create(False, False, "", "empty")

                    ' 1) <meta property="og:title" content="表示名 (@handle) / X">
                    Dim mOg As Match = Regex.Match(html, "<meta[^>]+property=[""']og:title[""'][^>]+content=[""']([^""']+)[""']", RegexOptions.IgnoreCase)
                    If Not mOg.Success Then
                        mOg = Regex.Match(html, "<meta[^>]+content=[""']([^""']+)[""'][^>]+property=[""']og:title[""']", RegexOptions.IgnoreCase)
                    End If
                    If mOg.Success Then
                        Dim parsed As String = ExtractNameFromTitleText(WebUtility.HtmlDecode(mOg.Groups(1).Value), bareHandle)
                        If Not String.IsNullOrWhiteSpace(parsed) Then
                            Return Tuple.Create(True, False, parsed, "og:title")
                        End If
                    End If

                    ' 2) <title>表示名 (@handle) / X</title>
                    Dim mTitle As Match = Regex.Match(html, "<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
                    If mTitle.Success Then
                        Dim parsed As String = ExtractNameFromTitleText(WebUtility.HtmlDecode(mTitle.Groups(1).Value), bareHandle)
                        If Not String.IsNullOrWhiteSpace(parsed) Then
                            Return Tuple.Create(True, False, parsed, "title")
                        End If
                    End If

                    Return Tuple.Create(False, False, "", "no_meta")
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch
                Return Tuple.Create(False, True, "", "network")
            End Try
        End Function

        ''' <summary>
        ''' Fetch・O・埋め込みカードについて非同期で例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Async Function TryFetchFromOEmbedAsync(bareHandle As String, ct As CancellationToken) As Task(Of Tuple(Of Boolean, Boolean, String, String))
            Try
                Dim profileUrl As String = "https://twitter.com/" & Uri.EscapeDataString(bareHandle)
                Dim url As String = "https://publish.twitter.com/oembed?url=" & Uri.EscapeDataString(profileUrl)
                Using resp As HttpResponseMessage = Await _http.GetAsync(url, ct)
                    If resp.StatusCode = HttpStatusCode.NotFound Then
                        Return Tuple.Create(False, False, "", "404")
                    End If
                    If Not resp.IsSuccessStatusCode Then
                        Return Tuple.Create(False, True, "", CInt(resp.StatusCode).ToString())
                    End If
                    Dim json As String = Await resp.Content.ReadAsStringAsync(ct)
                    Using doc As JsonDocument = JsonDocument.Parse(json)
                        Dim authorEl As JsonElement
                        If doc.RootElement.TryGetProperty("author_name", authorEl) AndAlso authorEl.ValueKind = JsonValueKind.String Then
                            Dim nm As String = If(authorEl.GetString(), "").Trim()
                            If Not String.IsNullOrWhiteSpace(nm) AndAlso Not String.Equals(nm, "X", StringComparison.OrdinalIgnoreCase) AndAlso Not String.Equals(nm, "Twitter", StringComparison.OrdinalIgnoreCase) Then
                                Return Tuple.Create(True, False, nm, "oembed")
                            End If
                        End If
                    End Using
                    Return Tuple.Create(False, False, "", "empty")
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch
                Return Tuple.Create(False, True, "", "network")
            End Try
        End Function

        ''' <summary>
        ''' 名称・タイトル・文字列について対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractNameFromTitleText(titleText As String, bareHandle As String) As String
            If String.IsNullOrWhiteSpace(titleText) Then Return ""
            Dim s As String = titleText.Trim()
            Dim m As Match = Regex.Match(s, "^(.*?)\s*\(@([A-Za-z0-9_]{1,15})\)", RegexOptions.IgnoreCase)
            If m.Success AndAlso String.Equals(m.Groups(2).Value, bareHandle, StringComparison.OrdinalIgnoreCase) Then
                Dim namePart As String = m.Groups(1).Value.Trim()
                If Not String.IsNullOrWhiteSpace(namePart) AndAlso Not String.Equals(namePart, "X", StringComparison.OrdinalIgnoreCase) AndAlso Not String.Equals(namePart, "Twitter", StringComparison.OrdinalIgnoreCase) Then
                    Return namePart
                End If
            End If
            Return ""
        End Function

        ''' <summary>
        ''' Resolved・表示・名称について不要データや文字列をクレンジングする。
        ''' </summary>
        Private Shared Function CleanResolvedDisplayName(rawName As String, bareHandle As String) As String
            If String.IsNullOrWhiteSpace(rawName) Then Return ""
            Dim cleaned As String = rawName.Trim()
            ' 改行や余分な空白を整理
            cleaned = Regex.Replace(cleaned, "[\r\n\t]+", " ").Trim()
            If cleaned.Length > 60 Then cleaned = cleaned.Substring(0, 60).Trim()
            If String.Equals(cleaned, "@" & bareHandle, StringComparison.OrdinalIgnoreCase) Then Return ""
            Return cleaned
        End Function

    End Class

End Namespace
