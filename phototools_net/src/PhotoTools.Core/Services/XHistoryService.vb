Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 XHistoryService.vb
'   過去に入力・送信した X アカウント・被写体名・作品キャラ履歴の検索・サジェスト・追記保存を行う履歴サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure

Namespace Services

    ''' <summary>
    ''' 過去に記録された X アカウント・被写体・作品キャラの履歴レコード。
    ''' </summary>
    Public Class XHistoryEntry
        Public Property Name As String = ""
        Public Property XAccount As String = ""
        Public Property XUrl As String = ""
        Public Property LastDate As String = ""
        Public Property Dates As List(Of String) = New List(Of String)()
        Public Property UpdatedAt As String = ""
        Public Property CostumeOrChar As String = ""
    End Class

    ''' <summary>
    ''' 過去に入力・送信した X アカウント・被写体名・作品キャラ履歴の検索・サジェスト・追記保存を行う履歴サービス。
    ''' </summary>
    Public NotInheritable Class XHistoryService
        ''' <summary>
        ''' 静的ユーティリティクラス XHistoryService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _http As HttpClient = CreateHttpClient()
        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        ''' <summary>
        ''' HTTP通信・クライアントについて新規に生成する。
        ''' </summary>
        Private Shared Function CreateHttpClient() As HttpClient
            Dim handler As New HttpClientHandler() With {
                .AutomaticDecompression = System.Net.DecompressionMethods.All,
                .AllowAutoRedirect = True
            }
            Dim client As New HttpClient(handler) With {
                .Timeout = TimeSpan.FromSeconds(10)
            }
            Return client
        End Function

        ''' <summary>
        ''' 履歴・ファイルについて必要に応じて生成・確保する。
        ''' </summary>
        Public Shared Sub EnsureHistoryFile(historyPath As String)
            If String.IsNullOrWhiteSpace(historyPath) Then Return
            Try
                If Not File.Exists(historyPath) Then
                    EncodingHelper.WriteAllTextUtf8BomCrlf(historyPath, "[]")
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' 履歴について読み込み、画面または内部状態へ反映する（写真情報.txt を操作・エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadHistory(historyPath As String) As List(Of XHistoryEntry)
            Dim result As New List(Of XHistoryEntry)()
            If String.IsNullOrWhiteSpace(historyPath) Then Return result
            If Not File.Exists(historyPath) Then
                EnsureHistoryFile(historyPath)
                Return result
            End If
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(historyPath)
                If String.IsNullOrWhiteSpace(raw) Then Return result
                Using doc As JsonDocument = JsonDocument.Parse(raw)
                    Dim arrayEl As JsonElement
                    Dim hasArray As Boolean = False
                    If doc.RootElement.ValueKind = JsonValueKind.Array Then
                        arrayEl = doc.RootElement
                        hasArray = True
                    ElseIf doc.RootElement.ValueKind = JsonValueKind.Object Then
                        If doc.RootElement.TryGetProperty("items", arrayEl) AndAlso arrayEl.ValueKind = JsonValueKind.Array Then
                            hasArray = True
                        ElseIf doc.RootElement.TryGetProperty("history", arrayEl) AndAlso arrayEl.ValueKind = JsonValueKind.Array Then
                            hasArray = True
                        End If
                    End If

                    If hasArray Then
                        For Each el In arrayEl.EnumerateArray()
                            If el.ValueKind <> JsonValueKind.Object Then Continue For
                            Dim dates As New List(Of String)()
                            CollectDates(el, dates, "dates", "Dates", "lastDate", "LastDate", "date", "Date", "ShootDate", "DateStr")
                            dates = dates.OrderByDescending(Function(d) d, StringComparer.OrdinalIgnoreCase).ToList()

                            Dim latestDate As String = If(dates.Count > 0, dates(0), GetStr(el, "LastDate", "lastDate", "ShootDate", "Date", "date", "DateStr"))
                            Dim entry As New XHistoryEntry() With {
                                .Name = PhotoInfoService.CleanModelName(GetStr(el, "Name", "name", "ModelName")),
                                .XAccount = PhotoInfoService.NormalizeXAccount(GetStr(el, "XAccount", "account", "Account", "X")),
                                .XUrl = GetStr(el, "XUrl", "X_URL"),
                                .LastDate = latestDate,
                                .Dates = dates,
                                .UpdatedAt = GetStr(el, "UpdatedAt", "updatedAt"),
                                .CostumeOrChar = GetStr(el, "CostumeOrChar", "Costume")
                            }
                            If String.IsNullOrWhiteSpace(entry.XUrl) AndAlso Not String.IsNullOrWhiteSpace(entry.XAccount) Then
                                entry.XUrl = PhotoInfoService.BuildXUrl(entry.XAccount)
                            End If
                            If Not String.IsNullOrWhiteSpace(entry.Name) OrElse Not String.IsNullOrWhiteSpace(entry.XAccount) Then
                                result.Add(entry)
                            End If
                        Next
                    End If
                End Using
            Catch ex As Exception
                AppLogger.WriteError("XHistoryService", ex, "LoadHistory")
            End Try
            Return result
        End Function

        ''' <summary>
        ''' Upsert・履歴に関する処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Sub UpsertHistory(historyPath As String, name As String, xAccount As String, Optional shootDate As String = "", Optional costume As String = "")
            If String.IsNullOrWhiteSpace(historyPath) Then Return
            EnsureHistoryFile(historyPath)
            Dim cleanName As String = PhotoInfoService.CleanModelName(name)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(xAccount)
            If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then Return

            Dim dateVal As String = If(shootDate, "").Trim()
            Dim mergedDates As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(dateVal) Then mergedDates.Add(dateVal)
            Dim mergedCostume As String = If(costume, "").Trim()

            Dim list As List(Of XHistoryEntry) = LoadHistory(historyPath)
            Dim others As New List(Of XHistoryEntry)()
            For Each e In list
                Dim sameAcc As Boolean = (Not String.IsNullOrWhiteSpace(normX)) AndAlso String.Equals(e.XAccount, normX, StringComparison.OrdinalIgnoreCase)
                Dim sameNm As Boolean = String.IsNullOrWhiteSpace(normX) AndAlso (Not String.IsNullOrWhiteSpace(cleanName)) AndAlso String.Equals(e.Name, cleanName, StringComparison.OrdinalIgnoreCase)
                If sameAcc OrElse sameNm Then
                    If e.Dates IsNot Nothing Then
                        For Each d In e.Dates
                            Dim ds As String = If(d, "").Trim()
                            If Not String.IsNullOrWhiteSpace(ds) AndAlso Not mergedDates.Contains(ds, StringComparer.OrdinalIgnoreCase) Then
                                mergedDates.Add(ds)
                            End If
                        Next
                    End If
                    If Not String.IsNullOrWhiteSpace(e.LastDate) AndAlso Not mergedDates.Contains(e.LastDate.Trim(), StringComparer.OrdinalIgnoreCase) Then
                        mergedDates.Add(e.LastDate.Trim())
                    End If
                    If String.IsNullOrWhiteSpace(cleanName) AndAlso Not String.IsNullOrWhiteSpace(e.Name) Then
                        cleanName = e.Name
                    End If
                    If String.IsNullOrWhiteSpace(mergedCostume) AndAlso Not String.IsNullOrWhiteSpace(e.CostumeOrChar) Then
                        mergedCostume = e.CostumeOrChar
                    End If
                Else
                    others.Add(e)
                End If
            Next

            Dim sortedDates As List(Of String) = mergedDates.OrderByDescending(Function(d) d, StringComparer.OrdinalIgnoreCase).ToList()
            Dim latestDate As String = If(sortedDates.Count > 0, sortedDates(0), "")

            Dim outList As New List(Of XHistoryEntry)()
            outList.Add(New XHistoryEntry() With {
                .Name = cleanName,
                .XAccount = normX,
                .XUrl = PhotoInfoService.BuildXUrl(normX),
                .LastDate = latestDate,
                .Dates = sortedDates,
                .UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                .CostumeOrChar = mergedCostume
            })
            outList.AddRange(others)

            If outList.Count > 500 Then outList = outList.Take(500).ToList()
            Dim json As String = JsonSerializer.Serialize(outList, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(historyPath, json)
        End Sub

        ''' <summary>
        ''' Datesについて対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectDates(el As JsonElement, target As List(Of String), ParamArray keys As String())
            For Each k In keys
                Dim prop As JsonElement
                If Not el.TryGetProperty(k, prop) Then Continue For
                If prop.ValueKind = JsonValueKind.Array Then
                    For Each item In prop.EnumerateArray()
                        If item.ValueKind = JsonValueKind.String Then
                            Dim ds As String = If(item.GetString(), "").Trim()
                            If Not String.IsNullOrWhiteSpace(ds) AndAlso Not target.Contains(ds, StringComparer.OrdinalIgnoreCase) Then
                                target.Add(ds)
                            End If
                        End If
                    Next
                ElseIf prop.ValueKind = JsonValueKind.String Then
                    Dim ds As String = If(prop.GetString(), "").Trim()
                    If Not String.IsNullOrWhiteSpace(ds) AndAlso Not target.Contains(ds, StringComparer.OrdinalIgnoreCase) Then
                        target.Add(ds)
                    End If
                End If
            Next
        End Sub

        Private Const BrowserUserAgent As String = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"

        Private Shared ReadOnly GenericXTitles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "X", "Twitter", "Log in", "Log in to X", "Log in to Twitter",
            "ログイン", "Xにログイン", "Home", "ホーム", "Profile",
            "Suspended", "Account suspended", "This account doesn't exist"
        }

        ''' <summary>
        ''' Find・アカウントについて例外を抑止しつつ安全に取得・実行を試みる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function TryFindByAccount(history As IEnumerable(Of XHistoryEntry), xAccountOrUrl As String) As XHistoryEntry
            If history Is Nothing Then Return Nothing
            Dim normX As String = PhotoInfoService.NormalizeXAccount(xAccountOrUrl)
            If String.IsNullOrWhiteSpace(normX) Then Return Nothing
            Return history.FirstOrDefault(Function(x) x IsNot Nothing AndAlso String.Equals(x.XAccount, normX, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' X（旧Twitter）・表示・名称について不要データや文字列をクレンジングする（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function CleanXDisplayName(rawName As String) As String
            If String.IsNullOrWhiteSpace(rawName) Then Return String.Empty
            Dim s As String = WebUtility.HtmlDecode(rawName).Trim()
            If String.IsNullOrWhiteSpace(s) Then Return String.Empty

            ' "表示名 on X: ..." 形式を除去
            s = Regex.Replace(s, "\s+on\s+(X|Twitter)\s*:.*$", "", RegexOptions.IgnoreCase).Trim()
            ' "表示名 (@handle) / X" や "表示名（@handle）" を除去
            s = Regex.Replace(s, "\s*[\(（]\s*[@＠][A-Za-z0-9_]+\s*[\)）](\s*[/／|｜]\s*(X|Twitter))?\s*$", "", RegexOptions.IgnoreCase).Trim()
            ' 末尾の "/ X", "| X", "on X" を除去
            s = Regex.Replace(s, "\s*([/／|｜]\s*(X|Twitter)|on\s+(X|Twitter))\s*$", "", RegexOptions.IgnoreCase).Trim()
            s = s.Trim(""""c, "'"c).Trim()

            ' 先頭以外に @ / ＠ が含まれる場合は付帯情報をカット
            Dim atIdx As Integer = s.IndexOfAny(New Char() {"@"c, "＠"c})
            If atIdx > 0 Then
                s = s.Substring(0, atIdx).Trim()
            End If

            s = PhotoInfoService.CleanModelName(s)
            If String.IsNullOrWhiteSpace(s) Then Return String.Empty
            If GenericXTitles.Contains(s) Then Return String.Empty
            If s.StartsWith("Log in", StringComparison.OrdinalIgnoreCase) OrElse s.Contains("ログイン") Then Return String.Empty
            Return s
        End Function

        ''' <summary>
        ''' Bare・ハンドルが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsBareHandle(candidate As String, handle As String) As Boolean
            If String.IsNullOrWhiteSpace(candidate) OrElse String.IsNullOrWhiteSpace(handle) Then Return False
            Return String.Equals(candidate.Trim().TrimStart("@"c, "＠"c), handle.Trim(), StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' 文字列・ブラウザ・Headersについて非同期で外部APIまたはDBからデータを取得する。
        ''' </summary>
        Private Shared Async Function FetchStringWithBrowserHeadersAsync(url As String, acceptHeader As String) As Task(Of String)
            Using req As New HttpRequestMessage(HttpMethod.Get, url)
                req.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent)
                req.Headers.TryAddWithoutValidation("Accept", acceptHeader)
                req.Headers.TryAddWithoutValidation("Accept-Language", "ja,en-US;q=0.9,en;q=0.8")
                Using resp As HttpResponseMessage = Await _http.SendAsync(req).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then Return String.Empty
                    Dim bytes As Byte() = Await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(False)
                    If bytes Is Nothing OrElse bytes.Length = 0 Then Return String.Empty
                    Return Encoding.UTF8.GetString(bytes)
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Extract・JSON・プロファイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryExtractFromJsonProfile(body As String, ParamArray topKeys As String()) As String
            If String.IsNullOrWhiteSpace(body) Then Return String.Empty
            Using doc As JsonDocument = JsonDocument.Parse(body)
                Dim root As JsonElement = doc.RootElement
                If root.ValueKind <> JsonValueKind.Object Then Return String.Empty

                Dim userEl As JsonElement
                If root.TryGetProperty("user", userEl) AndAlso userEl.ValueKind = JsonValueKind.Object Then
                    Dim fromUser As String = GetStr(userEl, "name", "user_name", "display_name")
                    Dim cleanedUser As String = CleanXDisplayName(fromUser)
                    If Not String.IsNullOrWhiteSpace(cleanedUser) Then Return cleanedUser
                End If

                If topKeys IsNot Nothing AndAlso topKeys.Length > 0 Then
                    Dim fromTop As String = GetStr(root, topKeys)
                    Dim cleanedTop As String = CleanXDisplayName(fromTop)
                    If Not String.IsNullOrWhiteSpace(cleanedTop) Then Return cleanedTop
                End If
            End Using
            Return String.Empty
        End Function

        ''' <summary>
        ''' 名称・表示・名称・Recursiveが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindNameByScreenNameRecursive(el As JsonElement, handle As String, depth As Integer) As String
            If depth > 12 Then Return String.Empty
            If el.ValueKind = JsonValueKind.Object Then
                Dim snEl As JsonElement
                If el.TryGetProperty("screen_name", snEl) AndAlso snEl.ValueKind = JsonValueKind.String Then
                    If String.Equals(If(snEl.GetString(), "").Trim(), handle, StringComparison.OrdinalIgnoreCase) Then
                        Dim nm As String = GetStr(el, "name")
                        Dim cleaned As String = CleanXDisplayName(nm)
                        If Not String.IsNullOrWhiteSpace(cleaned) Then Return cleaned
                    End If
                End If
                For Each prop In el.EnumerateObject()
                    Dim hit As String = FindNameByScreenNameRecursive(prop.Value, handle, depth + 1)
                    If Not String.IsNullOrWhiteSpace(hit) Then Return hit
                Next
            ElseIf el.ValueKind = JsonValueKind.Array Then
                For Each item In el.EnumerateArray()
                    Dim hit As String = FindNameByScreenNameRecursive(item, handle, depth + 1)
                    If Not String.IsNullOrWhiteSpace(hit) Then Return hit
                Next
            End If
            Return String.Empty
        End Function

        ''' <summary>
        ''' Extract・Syndication・HTMLについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryExtractFromSyndicationHtml(html As String, handle As String) As String
            If String.IsNullOrWhiteSpace(html) Then Return String.Empty
            Dim m As Match = Regex.Match(html, "<script[^>]+id=[""']__NEXT_DATA__[""'][^>]*>(.*?)</script>", RegexOptions.IgnoreCase Or RegexOptions.Singleline)
            If m.Success Then
                Try
                    Using doc As JsonDocument = JsonDocument.Parse(m.Groups(1).Value)
                        Dim hit As String = FindNameByScreenNameRecursive(doc.RootElement, handle, 0)
                        If Not String.IsNullOrWhiteSpace(hit) Then Return hit
                    End Using
                Catch
                End Try
            End If
            Return String.Empty
        End Function

        ''' <summary>
        ''' Extract・プロファイル・HTMLについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryExtractFromProfileHtml(html As String) As String
            If String.IsNullOrWhiteSpace(html) Then Return String.Empty
            Dim patterns As String() = {
                "<meta[^>]+(?:property|name)=[""']og:title[""'][^>]+content=[""']([^""']+)[""']",
                "<meta[^>]+content=[""']([^""']+)[""'][^>]+(?:property|name)=[""']og:title[""']",
                "<title[^>]*>([^<]+)</title>"
            }
            For Each pat In patterns
                Dim m As Match = Regex.Match(html, pat, RegexOptions.IgnoreCase Or RegexOptions.Singleline)
                If m.Success Then
                    Dim cleaned As String = CleanXDisplayName(m.Groups(1).Value)
                    If Not String.IsNullOrWhiteSpace(cleaned) Then Return cleaned
                End If
            Next
            Return String.Empty
        End Function

        ''' <summary>
        ''' X (Twitter) アカウントから表示名を多段フォールバック取得
        ''' (fxtwitter → vxtwitter → syndication → oEmbed(twitter/x) → HTML og:title)
        ''' </summary>
        Public Shared Async Function FetchDisplayNameAsync(xAccountOrUrl As String) As Task(Of String)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(xAccountOrUrl)
            If String.IsNullOrWhiteSpace(normX) Then Return String.Empty
            Dim handle As String = normX.TrimStart("@"c)
            Dim escHandle As String = Uri.EscapeDataString(handle)
            Dim softFallback As String = String.Empty

            ' Stage 1: api.fxtwitter.com
            Try
                Dim body As String = Await FetchStringWithBrowserHeadersAsync("https://api.fxtwitter.com/" & escHandle, "application/json, text/plain, */*").ConfigureAwait(False)
                Dim cand As String = TryExtractFromJsonProfile(body, "name", "user_name")
                If Not String.IsNullOrWhiteSpace(cand) Then
                    If Not IsBareHandle(cand, handle) Then Return cand
                    If String.IsNullOrWhiteSpace(softFallback) Then softFallback = cand
                End If
            Catch
            End Try

            ' Stage 2: api.vxtwitter.com
            Try
                Dim body As String = Await FetchStringWithBrowserHeadersAsync("https://api.vxtwitter.com/" & escHandle, "application/json, text/plain, */*").ConfigureAwait(False)
                Dim cand As String = TryExtractFromJsonProfile(body, "user_name", "name")
                If Not String.IsNullOrWhiteSpace(cand) Then
                    If Not IsBareHandle(cand, handle) Then Return cand
                    If String.IsNullOrWhiteSpace(softFallback) Then softFallback = cand
                End If
            Catch
            End Try

            ' Stage 3: syndication.twitter.com
            Try
                Dim html As String = Await FetchStringWithBrowserHeadersAsync("https://syndication.twitter.com/srv/timeline-profile/screen-name/" & escHandle, "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8").ConfigureAwait(False)
                Dim cand As String = TryExtractFromSyndicationHtml(html, handle)
                If Not String.IsNullOrWhiteSpace(cand) Then
                    If Not IsBareHandle(cand, handle) Then Return cand
                    If String.IsNullOrWhiteSpace(softFallback) Then softFallback = cand
                End If
            Catch
            End Try

            ' Stage 4: publish.twitter.com/oembed (twitter.com & x.com)
            Dim oembedTargets As String() = {
                "https://publish.twitter.com/oembed?url=" & Uri.EscapeDataString("https://twitter.com/" & handle),
                "https://publish.twitter.com/oembed?url=" & Uri.EscapeDataString("https://x.com/" & handle)
            }
            For Each oUrl In oembedTargets
                Try
                    Dim body As String = Await FetchStringWithBrowserHeadersAsync(oUrl, "application/json, text/plain, */*").ConfigureAwait(False)
                    Dim cand As String = TryExtractFromJsonProfile(body, "author_name")
                    If Not String.IsNullOrWhiteSpace(cand) Then
                        If Not IsBareHandle(cand, handle) Then Return cand
                        If String.IsNullOrWhiteSpace(softFallback) Then softFallback = cand
                    End If
                Catch
                End Try
            Next

            ' Stage 5: x.com profile HTML (og:title / <title>)
            Try
                Dim html As String = Await FetchStringWithBrowserHeadersAsync("https://x.com/" & escHandle, "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8").ConfigureAwait(False)
                Dim cand As String = TryExtractFromProfileHtml(html)
                If Not String.IsNullOrWhiteSpace(cand) Then
                    If Not IsBareHandle(cand, handle) Then Return cand
                    If String.IsNullOrWhiteSpace(softFallback) Then softFallback = cand
                End If
            Catch
            End Try

            Return softFallback
        End Function

        ''' <summary>
        ''' Strについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetStr(el As JsonElement, ParamArray keys As String()) As String
            For Each k In keys
                Dim prop As JsonElement
                If el.TryGetProperty(k, prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                    Dim s As String = prop.GetString()
                    If Not String.IsNullOrWhiteSpace(s) Then Return s.Trim()
                End If
            Next
            Return String.Empty
        End Function
    End Class

End Namespace
