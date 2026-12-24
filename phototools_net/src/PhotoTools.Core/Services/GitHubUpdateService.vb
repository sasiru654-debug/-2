Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GitHubUpdateService.vb
'   GitHub Releases API から最新リリース情報を取得し、更新有無の比較・インストーラーダウンロード・自動適用を行う更新サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Reflection
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure

Namespace Services

    ''' <summary>
    ''' GitHub Releases 確認結果（最新バージョン・更新有無・リリースノート・アセットURL）。
    ''' </summary>
    Public Class GitHubUpdateCheckResult
        Public Property Success As Boolean = False
        Public Property Repository As String = ""
        Public Property CurrentVersion As Version
        Public Property LatestVersion As Version
        Public Property LatestTag As String = ""
        Public Property ReleaseName As String = ""
        Public Property ReleaseNotes As String = ""
        Public Property ReleasePageUrl As String = ""
        Public Property PublishedAtLocalText As String = ""
        Public Property HasUpdate As Boolean = False
        Public Property AssetName As String = ""
        Public Property AssetDownloadUrl As String = ""
        Public Property AssetSizeBytes As Long = 0
        Public Property StatusMessage As String = ""
        Public Property ErrorDetail As String = ""

        Public ReadOnly Property HasDownloadableInstaller As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(AssetDownloadUrl)
            End Get
        End Property
    End Class

    ''' <summary>
    ''' GitHub・Download・進捗（GitHubDownloadProgress）を表すクラス。
    ''' </summary>
    Public Class GitHubDownloadProgress
        Public Property BytesReceived As Long
        Public Property TotalBytes As Long
        Public Property Percent As Integer
        Public Property StatusText As String = ""
    End Class

    ''' <summary>
    ''' GitHub Releases を用いたアップデート確認・インストーラー直接ダウンロード更新サービス。
    ''' 更新元リポジトリは settings.ini とは分離した専用ファイル (github_update.json) に保存する。
    ''' </summary>
    Public NotInheritable Class GitHubUpdateService
        ''' <summary>
        ''' 静的ユーティリティクラス GitHubUpdateService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const DefaultRepository As String = "sasiru654-debug/-2"
        Public Const ConfigFileName As String = "github_update.json"

        Private Shared ReadOnly _repoSegmentRegex As New Regex("^[A-Za-z0-9._-]+$", RegexOptions.Compiled)
        Private Shared ReadOnly _versionExtractRegex As New Regex("(\d+\.\d+(?:\.\d+){0,2})", RegexOptions.Compiled)
        Private Shared ReadOnly _httpClient As HttpClient = CreateHttpClient()

        ''' <summary>
        ''' HTTP通信・クライアントについて新規に生成する。
        ''' </summary>
        Private Shared Function CreateHttpClient() As HttpClient
            Dim client As New HttpClient()
            client.Timeout = TimeSpan.FromSeconds(20)
            Dim verText As String = FormatVersionShort(GetCurrentRunningVersion())
            client.DefaultRequestHeaders.UserAgent.Clear()
            client.DefaultRequestHeaders.UserAgent.Add(New ProductInfoHeaderValue("PhotoTools", verText))
            client.DefaultRequestHeaders.Accept.Clear()
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/vnd.github+json"))
            Return client
        End Function

        ''' <summary>
        ''' 現在実行中のエントリアセンブリからバージョン情報を取得する。
        ''' </summary>
        Public Shared Function GetCurrentRunningVersion() As Version
            Dim entryAsm As Assembly = Assembly.GetEntryAssembly()
            If entryAsm IsNot Nothing AndAlso entryAsm.GetName().Version IsNot Nothing Then
                Return entryAsm.GetName().Version
            End If
            Return New Version(1, 0, 0, 0)
        End Function

        ''' <summary>
        ''' バージョン・Shortについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatVersionShort(v As Version) As String
            If v Is Nothing Then Return "1.0.0.0"
            Dim maj As Integer = Math.Max(0, v.Major)
            Dim min As Integer = Math.Max(0, v.Minor)
            Dim bld As Integer = Math.Max(0, v.Build)
            Dim rev As Integer = Math.Max(0, v.Revision)
            Return String.Format("{0}.{1}.{2}.{3}", maj, min, bld, rev)
        End Function

        ''' <summary>
        ''' 設定・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetConfigFilePath() As String
            Return Path.Combine(ConfigService.GetPersistentAppDataDir(), ConfigFileName)
        End Function

        ''' <summary>
        ''' Bundled・設定・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetBundledConfigFilePath() As String
            Dim baseDir As String = If(AppDomain.CurrentDomain.BaseDirectory, "")
            If String.IsNullOrWhiteSpace(baseDir) Then Return ""
            Return Path.Combine(baseDir, ConfigFileName)
        End Function

        ''' <summary>
        ''' owner/repo または https://github.com/owner/repo 形式を安全な "owner/repo" に正規化する。
        ''' 不正な形式の場合は空文字を返す。
        ''' </summary>
        Public Shared Function NormalizeRepository(rawInput As String) As String
            If String.IsNullOrWhiteSpace(rawInput) Then Return ""
            Dim s As String = rawInput.Trim()

            If s.StartsWith("https://", StringComparison.OrdinalIgnoreCase) OrElse
               s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) Then
                Dim u As Uri = Nothing
                If Not Uri.TryCreate(s, UriKind.Absolute, u) Then Return ""
                If Not String.Equals(u.Host, "github.com", StringComparison.OrdinalIgnoreCase) AndAlso
                   Not String.Equals(u.Host, "www.github.com", StringComparison.OrdinalIgnoreCase) Then
                    Return ""
                End If
                s = u.AbsolutePath.Trim("/"c)
            ElseIf s.StartsWith("github.com/", StringComparison.OrdinalIgnoreCase) Then
                s = s.Substring("github.com/".Length).Trim("/"c)
            ElseIf s.StartsWith("www.github.com/", StringComparison.OrdinalIgnoreCase) Then
                s = s.Substring("www.github.com/".Length).Trim("/"c)
            Else
                s = s.Trim("/"c)
            End If

            Dim parts As String() = s.Split(New Char() {"/"c}, StringSplitOptions.RemoveEmptyEntries)
            If parts.Length < 2 Then Return ""

            Dim owner As String = parts(0).Trim()
            Dim repo As String = parts(1).Trim()
            If repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) Then
                repo = repo.Substring(0, repo.Length - 4)
            End If

            If String.IsNullOrWhiteSpace(owner) OrElse String.IsNullOrWhiteSpace(repo) Then Return ""
            If owner = "." OrElse owner = ".." OrElse repo = "." OrElse repo = ".." Then Return ""
            If Not _repoSegmentRegex.IsMatch(owner) OrElse Not _repoSegmentRegex.IsMatch(repo) Then Return ""

            Return owner & "/" & repo
        End Function

        ''' <summary>
        ''' settings.ini とは別の専用ファイル (github_update.json) から更新元リポジトリを読み込む。
        ''' 未作成時は既定値 (sasiru654-debug/-2) を自動生成して返す。
        ''' </summary>
        Public Shared Function LoadRepository(Optional ensureFileCreated As Boolean = True) As String
            Dim userFile As String = GetConfigFilePath()
            Dim repo As String = TryReadRepositoryFromFile(userFile)
            If Not String.IsNullOrWhiteSpace(repo) Then
                Return repo
            End If

            Dim bundledFile As String = GetBundledConfigFilePath()
            If Not String.IsNullOrWhiteSpace(bundledFile) AndAlso
               Not String.Equals(bundledFile, userFile, StringComparison.OrdinalIgnoreCase) Then
                repo = TryReadRepositoryFromFile(bundledFile)
            End If

            If String.IsNullOrWhiteSpace(repo) Then
                repo = DefaultRepository
            End If

            If ensureFileCreated Then
                Try
                    SaveRepository(repo)
                Catch ex As Exception
                    AppLogger.WriteError("GitHubUpdateService", ex, "初回 github_update.json 自動生成失敗")
                End Try
            End If
            Return repo
        End Function

        ''' <summary>
        ''' Read・リポジトリ・ファイルについて例外を抑止しつつ安全に取得・実行を試みる（エラー時はログ記録）。
        ''' </summary>
        Private Shared Function TryReadRepositoryFromFile(filePath As String) As String
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return ""
            Try
                Dim raw As String = File.ReadAllText(filePath, Encoding.UTF8).Trim()
                If String.IsNullOrWhiteSpace(raw) Then Return ""

                If raw.StartsWith("{", StringComparison.Ordinal) Then
                    Using doc As JsonDocument = JsonDocument.Parse(raw)
                        Dim root As JsonElement = doc.RootElement
                        Dim prop As JsonElement
                        If root.TryGetProperty("repository", prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                            Dim norm As String = NormalizeRepository(prop.GetString())
                            If Not String.IsNullOrWhiteSpace(norm) Then Return norm
                        End If
                        If root.TryGetProperty("repo", prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                            Dim norm As String = NormalizeRepository(prop.GetString())
                            If Not String.IsNullOrWhiteSpace(norm) Then Return norm
                        End If
                    End Using
                Else
                    Dim firstLine As String = raw.Split(New Char() {ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                    Dim norm As String = NormalizeRepository(If(firstLine, ""))
                    If Not String.IsNullOrWhiteSpace(norm) Then Return norm
                End If
            Catch ex As Exception
                AppLogger.WriteError("GitHubUpdateService", ex, "github_update.json 読込失敗: " & filePath)
            End Try
            Return ""
        End Function

        ''' <summary>
        ''' 更新元リポジトリを専用ファイル (github_update.json) へ保存する（settings.ini には保存しない）。
        ''' </summary>
        Public Shared Function SaveRepository(rawInput As String) As String
            Dim norm As String = NormalizeRepository(rawInput)
            If String.IsNullOrWhiteSpace(norm) Then
                Throw New ArgumentException("GitHubリポジトリは「owner/repo」または「https://github.com/owner/repo」形式で指定してください。")
            End If

            Dim pathStr As String = GetConfigFilePath()
            Dim dirPath As String = Path.GetDirectoryName(pathStr)
            If Not String.IsNullOrWhiteSpace(dirPath) AndAlso Not Directory.Exists(dirPath) Then
                Directory.CreateDirectory(dirPath)
            End If

            Dim payload As New Dictionary(Of String, Object) From {
                {"repository", norm},
                {"updatedAtUtc", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")}
            }
            Dim opts As New JsonSerializerOptions With {.WriteIndented = True}
            Dim json As String = JsonSerializer.Serialize(payload, opts)
            File.WriteAllText(pathStr, json, New UTF8Encoding(False))
            Return norm
        End Function

        ''' <summary>
        ''' リリース・バージョンについて文字列やデータを解析して構造化する。
        ''' </summary>
        Public Shared Function ParseReleaseVersion(tagOrName As String) As Version
            If String.IsNullOrWhiteSpace(tagOrName) Then Return Nothing
            Dim m As Match = _versionExtractRegex.Match(tagOrName.Trim())
            If Not m.Success Then Return Nothing
            Dim parsed As Version = Nothing
            If Version.TryParse(m.Groups(1).Value, parsed) Then
                Return NormalizeVersion4(parsed)
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' バージョン・4について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeVersion4(v As Version) As Version
            If v Is Nothing Then Return New Version(0, 0, 0, 0)
            Return New Version(
                Math.Max(0, v.Major),
                Math.Max(0, v.Minor),
                Math.Max(0, v.Build),
                Math.Max(0, v.Revision))
        End Function

        ''' <summary>
        ''' Versionsについて対象同士の差分を比較する。
        ''' </summary>
        Public Shared Function CompareVersions(leftVer As Version, rightVer As Version) As Integer
            Dim l As Version = NormalizeVersion4(leftVer)
            Dim r As Version = NormalizeVersion4(rightVer)
            Return l.CompareTo(r)
        End Function

        ''' <summary>
        ''' GitHub Releases API から最新リリースを取得し、現行バージョンと比較する。
        ''' </summary>
        Public Shared Async Function CheckLatestReleaseAsync(
            Optional repositoryOverride As String = "",
            Optional ct As CancellationToken = Nothing) As Task(Of GitHubUpdateCheckResult)

            Dim result As New GitHubUpdateCheckResult()
            result.CurrentVersion = NormalizeVersion4(GetCurrentRunningVersion())

            Dim repo As String = If(String.IsNullOrWhiteSpace(repositoryOverride), LoadRepository(True), NormalizeRepository(repositoryOverride))
            If String.IsNullOrWhiteSpace(repo) Then
                result.Success = False
                result.StatusMessage = "GitHubリポジトリの形式が正しくありません（例: sasiru654-debug/-2）。"
                Return result
            End If

            result.Repository = repo
            result.ReleasePageUrl = "https://github.com/" & repo & "/releases"

            Dim parts As String() = repo.Split("/"c)
            Dim apiUrl As String = String.Format(
                "https://api.github.com/repos/{0}/{1}/releases/latest",
                Uri.EscapeDataString(parts(0)),
                Uri.EscapeDataString(parts(1)))

            Try
                Using req As New HttpRequestMessage(HttpMethod.Get, apiUrl)
                    Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(False)
                        Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)

                        If resp.StatusCode = HttpStatusCode.NotFound Then
                            result.Success = False
                            result.StatusMessage = "GitHub上に公開リリースがまだありません（またはリポジトリ名をご確認ください）。"
                            result.ErrorDetail = "HTTP 404"
                            Return result
                        End If

                        If resp.StatusCode = HttpStatusCode.Forbidden OrElse CInt(resp.StatusCode) = 429 Then
                            result.Success = False
                            result.StatusMessage = "GitHub APIのアクセス制限に達しました。少し時間をおいて再度お試しください。"
                            result.ErrorDetail = "HTTP " & CInt(resp.StatusCode).ToString()
                            Return result
                        End If

                        If Not resp.IsSuccessStatusCode Then
                            result.Success = False
                            result.StatusMessage = String.Format("GitHubからの更新確認に失敗しました (HTTP {0})。", CInt(resp.StatusCode))
                            result.ErrorDetail = resp.ReasonPhrase
                            Return result
                        End If

                        ParseLatestReleaseJson(body, result)
                        result.Success = True

                        If result.LatestVersion IsNot Nothing Then
                            result.HasUpdate = (CompareVersions(result.LatestVersion, result.CurrentVersion) > 0)
                            If result.HasUpdate Then
                                result.StatusMessage = String.Format(
                                    "新しいバージョン v{0} が公開されています（現在: v{1}）。",
                                    FormatVersionShort(result.LatestVersion),
                                    FormatVersionShort(result.CurrentVersion))
                            Else
                                result.StatusMessage = String.Format(
                                    "現在のバージョン (v{0}) が最新です（GitHub最新: v{1}）。",
                                    FormatVersionShort(result.CurrentVersion),
                                    FormatVersionShort(result.LatestVersion))
                            End If
                        Else
                            result.HasUpdate = False
                            result.StatusMessage = String.Format(
                                "最新リリース ({0}) を確認しましたがバージョン番号を判定できませんでした。",
                                If(String.IsNullOrWhiteSpace(result.LatestTag), "(タグ不明)", result.LatestTag))
                        End If

                        Return result
                    End Using
                End Using
            Catch ex As OperationCanceledException
                result.Success = False
                result.StatusMessage = "アップデート確認をキャンセルしました。"
                result.ErrorDetail = "Cancelled"
                Return result
            Catch ex As Exception
                AppLogger.WriteError("GitHubUpdateService", ex, "GitHubアップデート確認エラー: " & repo)
                result.Success = False
                result.StatusMessage = "GitHubへ接続できませんでした。ネットワーク接続をご確認のうえ再試行してください。"
                result.ErrorDetail = ex.Message
                Return result
            End Try
        End Function

        ''' <summary>
        ''' Latest・リリース・JSONについて文字列やデータを解析して構造化する。
        ''' </summary>
        Private Shared Sub ParseLatestReleaseJson(jsonBody As String, result As GitHubUpdateCheckResult)
            Using doc As JsonDocument = JsonDocument.Parse(jsonBody)
                Dim root As JsonElement = doc.RootElement
                result.LatestTag = ReadJsonString(root, "tag_name")
                result.ReleaseName = ReadJsonString(root, "name")
                result.ReleaseNotes = ReadJsonString(root, "body")
                Dim htmlUrl As String = ReadJsonString(root, "html_url")
                If Not String.IsNullOrWhiteSpace(htmlUrl) Then
                    result.ReleasePageUrl = htmlUrl
                End If

                Dim pubRaw As String = ReadJsonString(root, "published_at")
                Dim pubDt As DateTimeOffset
                If Not String.IsNullOrWhiteSpace(pubRaw) AndAlso DateTimeOffset.TryParse(pubRaw, pubDt) Then
                    result.PublishedAtLocalText = pubDt.ToLocalTime().ToString("yyyy/MM/dd HH:mm")
                End If

                result.LatestVersion = ParseReleaseVersion(result.LatestTag)
                If result.LatestVersion Is Nothing Then
                    result.LatestVersion = ParseReleaseVersion(result.ReleaseName)
                End If

                Dim assetsEl As JsonElement
                If root.TryGetProperty("assets", assetsEl) AndAlso assetsEl.ValueKind = JsonValueKind.Array Then
                    Dim bestScore As Integer = -1
                    For Each item As JsonElement In assetsEl.EnumerateArray()
                        Dim aName As String = ReadJsonString(item, "name")
                        Dim aUrl As String = ReadJsonString(item, "browser_download_url")
                        Dim aSize As Long = 0
                        Dim sizeEl As JsonElement
                        If item.TryGetProperty("size", sizeEl) AndAlso sizeEl.ValueKind = JsonValueKind.Number Then
                            sizeEl.TryGetInt64(aSize)
                        End If

                        If String.IsNullOrWhiteSpace(aName) OrElse String.IsNullOrWhiteSpace(aUrl) Then Continue For
                        Dim score As Integer = ScoreInstallerAsset(aName)
                        If score > bestScore Then
                            bestScore = score
                            result.AssetName = aName
                            result.AssetDownloadUrl = aUrl
                            result.AssetSizeBytes = aSize
                        End If
                    Next
                End If
            End Using
        End Sub

        ''' <summary>
        ''' インストーラー・Assetについて候補の一致スコアを算出する。
        ''' </summary>
        Private Shared Function ScoreInstallerAsset(assetName As String) As Integer
            Dim lower As String = assetName.ToLowerInvariant()
            If Not lower.EndsWith(".exe", StringComparison.Ordinal) Then Return -1
            If lower.StartsWith("phototools_setup", StringComparison.Ordinal) Then Return 100
            If lower.Contains("phototools") AndAlso lower.Contains("setup") Then Return 90
            If lower.Contains("phototools") AndAlso lower.Contains("installer") Then Return 80
            If lower.Contains("setup") Then Return 60
            Return 30
        End Function

        ''' <summary>
        ''' JSON・文字列についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadJsonString(el As JsonElement, propName As String) As String
            Dim p As JsonElement
            If el.TryGetProperty(propName, p) AndAlso p.ValueKind = JsonValueKind.String Then
                Return If(p.GetString(), "")
            End If
            Return ""
        End Function

        ''' <summary>
        ''' GitHub リリースのインストーラーEXEを一時フォルダへ進捗付きでダウンロードする。
        ''' </summary>
        Public Shared Async Function DownloadInstallerAsync(
            checkResult As GitHubUpdateCheckResult,
            progress As IProgress(Of GitHubDownloadProgress),
            Optional ct As CancellationToken = Nothing) As Task(Of String)

            If checkResult Is Nothing OrElse String.IsNullOrWhiteSpace(checkResult.AssetDownloadUrl) Then
                Throw New InvalidOperationException("ダウンロード可能なインストーラーアセットがありません。")
            End If

            Dim dlUri As Uri = Nothing
            If Not Uri.TryCreate(checkResult.AssetDownloadUrl, UriKind.Absolute, dlUri) OrElse
               Not String.Equals(dlUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException("ダウンロードURLが安全なHTTPS形式ではありません。")
            End If

            Dim safeFileName As String = SanitizeFileName(checkResult.AssetName)
            If String.IsNullOrWhiteSpace(safeFileName) OrElse Not safeFileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) Then
                safeFileName = "PhotoTools_Setup_Update.exe"
            End If

            Dim updateDir As String = Path.Combine(Path.GetTempPath(), "PhotoTools_Updates")
            If Not Directory.Exists(updateDir) Then
                Directory.CreateDirectory(updateDir)
            End If

            Dim finalPath As String = Path.Combine(updateDir, safeFileName)
            Dim partPath As String = finalPath & ".download"

            Try
                If File.Exists(partPath) Then File.Delete(partPath)
            Catch
            End Try

            Using dlClient As New HttpClient()
                dlClient.Timeout = TimeSpan.FromMinutes(10)
                dlClient.DefaultRequestHeaders.UserAgent.Add(New ProductInfoHeaderValue("PhotoTools", FormatVersionShort(checkResult.CurrentVersion)))

                Try
                    Using resp As HttpResponseMessage = Await dlClient.GetAsync(dlUri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(False)
                        resp.EnsureSuccessStatusCode()
                        Dim totalBytes As Long = If(resp.Content.Headers.ContentLength.HasValue, resp.Content.Headers.ContentLength.Value, checkResult.AssetSizeBytes)

                        Using netStream As Stream = Await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(False)
                            Using fs As New FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync:=True)
                                Dim buffer(65535) As Byte
                                Dim received As Long = 0
                                Dim lastReportTick As Long = 0

                                While True
                                    Dim readCount As Integer = Await netStream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(False)
                                    If readCount <= 0 Then Exit While
                                    Await fs.WriteAsync(buffer, 0, readCount, ct).ConfigureAwait(False)
                                    received += readCount

                                    Dim nowTick As Long = Environment.TickCount64
                                    If progress IsNot Nothing AndAlso (nowTick - lastReportTick >= 100 OrElse (totalBytes > 0 AndAlso received >= totalBytes)) Then
                                        lastReportTick = nowTick
                                        Dim pct As Integer = If(totalBytes > 0, CInt(Math.Min(100L, (received * 100L) \ totalBytes)), 0)
                                        progress.Report(New GitHubDownloadProgress() With {
                                            .BytesReceived = received,
                                            .TotalBytes = totalBytes,
                                            .Percent = pct,
                                            .StatusText = FormatDownloadStatus(received, totalBytes, pct)
                                        })
                                    End If
                                End While
                            End Using
                        End Using
                    End Using

                    If File.Exists(finalPath) Then
                        Try
                            File.Delete(finalPath)
                        Catch
                            finalPath = Path.Combine(updateDir, Path.GetFileNameWithoutExtension(safeFileName) & "_" & DateTime.Now.ToString("yyyyMMddHHmmss") & ".exe")
                        End Try
                    End If
                    File.Move(partPath, finalPath)
                    Return finalPath
                Catch
                    Try
                        If File.Exists(partPath) Then File.Delete(partPath)
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Function

        ''' <summary>
        ''' Download・ステータスについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatDownloadStatus(received As Long, total As Long, pct As Integer) As String
            Dim recMb As Double = received / (1024.0 * 1024.0)
            If total > 0 Then
                Dim totMb As Double = total / (1024.0 * 1024.0)
                Return String.Format("ダウンロード中... {0:0.0} / {1:0.0} MB ({2}%)", recMb, totMb, pct)
            End If
            Return String.Format("ダウンロード中... {0:0.0} MB", recMb)
        End Function

        ''' <summary>
        ''' ファイル・名称について禁止文字や不正文字を安全な文字列へ変換する。
        ''' </summary>
        Private Shared Function SanitizeFileName(name As String) As String
            If String.IsNullOrWhiteSpace(name) Then Return ""
            Dim justName As String = Path.GetFileName(name.Trim())
            For Each c As Char In Path.GetInvalidFileNameChars()
                justName = justName.Replace(c, "_"c)
            Next
            Return justName
        End Function

        ''' <summary>
        ''' インストーラーについて外部アプリケーションまたは子画面を起動する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LaunchInstaller(installerPath As String) As Boolean
            If String.IsNullOrWhiteSpace(installerPath) OrElse Not File.Exists(installerPath) Then Return False
            Try
                Process.Start(New ProcessStartInfo(installerPath) With {
                    .UseShellExecute = True,
                    .WorkingDirectory = Path.GetDirectoryName(installerPath)
                })
                Return True
            Catch ex As Exception
                AppLogger.WriteError("GitHubUpdateService", ex, "GitHubダウンロード済みインストーラー起動失敗: " & installerPath)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' URL・ブラウザについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
        ''' </summary>
        Public Shared Function OpenUrlInBrowser(url As String) As Boolean
            If String.IsNullOrWhiteSpace(url) Then Return False
            Dim u As Uri = Nothing
            If Not Uri.TryCreate(url.Trim(), UriKind.Absolute, u) Then Return False
            If Not String.Equals(u.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) AndAlso
               Not String.Equals(u.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) Then
                Return False
            End If
            Try
                Process.Start(New ProcessStartInfo(u.AbsoluteUri) With {.UseShellExecute = True})
                Return True
            Catch ex As Exception
                AppLogger.WriteError("GitHubUpdateService", ex, "ブラウザ起動失敗: " & url)
                Return False
            End Try
        End Function

    End Class

End Namespace
