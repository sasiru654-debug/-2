Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GeminiCharacterService.vb
'   Google Gemini API へ顔マスク済みサンプル画像を送信し、コスプレ作品名・キャラクター名候補を推定する AI 支援サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' Gemini AI・モデル（被写体）・写真情報（GeminiModelInfo）を表すクラス。
    ''' </summary>
    Public Class GeminiModelInfo
        Public Property ModelName As String = ""
        Public Property DisplayName As String = ""
        Public Property Score As Integer = 90
    End Class

    ''' <summary>
    ''' Gemini AI・接続・Test・結果（GeminiConnectionTestResult）を表すクラス。
    ''' </summary>
    Public Class GeminiConnectionTestResult
        Public Property Success As Boolean = False
        Public Property ModelName As String = ""
        Public Property DisplayName As String = ""
        Public Property AutoSwitched As Boolean = False
        Public Property PreviousModel As String = ""
        Public Property AvailableModels As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' 6層漏洩対策付き AI キャラクター名判定サービス
    ''' ・APIキーは Win32 DPAPI (同一 Entropy) で data\gemini_api_key.dat に暗号化保存
    ''' ・画像はメモリ上のみで Exif 向き補正・全メタデータ除去・顔マスク適用・長辺縮小（一時ファイル非生成）
    ''' ・モデル名/X/日付/ファイル名等の個人情報ゼロ送信
    ''' ・x-goog-api-key ヘッダ送信・APIキー自動マスク・構造化JSONスキーマ・404/429多段自動フォールバック＆自己修復
    ''' </summary>
    Public NotInheritable Class GeminiCharacterService
        ''' <summary>
        ''' 静的ユーティリティクラス GeminiCharacterService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _entropy As Byte() = Encoding.UTF8.GetBytes("PhotoTools.GeminiCharacterHelper.DPAPI.v1")
        Private Shared ReadOnly _http As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(45)}
        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }
        Private Shared ReadOnly _excludeModelRegex As New Regex(
            "(embedding|aqa|imagen|veo|lyria|tts|transcribe|translate|live|gemma|learnlm|robotics|computer-use|thinking|-image|nano-banana|decision|omni|^gemini-1\.|^gemini-2\.0|^gemini-pro$|^gemini-pro-vision)",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)
        Private Shared ReadOnly _defaultFallbackModels As String() = {
            "gemini-4-hydrogen",
            "gemini-3.1-flash-lite",
            "gemini-2.5-flash",
            "gemini-2.5-flash-lite"
        }

        ''' <summary>
        ''' Redact・API・キーに関する処理を実行する。
        ''' </summary>
        Public Shared Function RedactApiKey(raw As String) As String
            If String.IsNullOrEmpty(raw) Then Return String.Empty
            Return Regex.Replace(raw, "AIza[0-9A-Za-z\-_]+", "[REDACTED_KEY]")
        End Function

        ''' <summary>
        ''' 設定について読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadSettings(settingsPath As String) As GeminiCharacterSettings
            Dim def As New GeminiCharacterSettings()
            If String.IsNullOrWhiteSpace(settingsPath) OrElse Not File.Exists(settingsPath) Then Return def
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(settingsPath)
                Dim parsed As GeminiCharacterSettings = JsonSerializer.Deserialize(Of GeminiCharacterSettings)(raw, _jsonOpts)
                If parsed IsNot Nothing Then
                    parsed.ModelName = NormalizeModelName(parsed.ModelName)
                    If parsed.MaxImageEdgePx < 320 OrElse parsed.MaxImageEdgePx > 1280 Then parsed.MaxImageEdgePx = 640
                    If parsed.JpegQuality < 40 OrElse parsed.JpegQuality > 95 Then parsed.JpegQuality = 75
                    Return parsed
                End If
            Catch ex As Exception
                AppLogger.WriteError("GeminiCharacterService", ex, "LoadSettings")
            End Try
            Return def
        End Function

        ''' <summary>
        ''' 設定について現在の内容を保存する。
        ''' </summary>
        Public Shared Sub SaveSettings(settingsPath As String, settings As GeminiCharacterSettings)
            If String.IsNullOrWhiteSpace(settingsPath) OrElse settings Is Nothing Then Return
            settings.ModelName = NormalizeModelName(settings.ModelName)
            Dim json As String = JsonSerializer.Serialize(settings, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(settingsPath, json)
        End Sub

        ''' <summary>
        ''' モデル（被写体）・名称について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeModelName(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return "gemini-4-hydrogen"
            Dim parts As String() = raw.Trim().Split(New Char() {" "c, ControlChars.Tab}, StringSplitOptions.RemoveEmptyEntries)
            Dim m As String = If(parts.Length > 0, parts(0).Trim(), "")
            If m.StartsWith("models/", StringComparison.OrdinalIgnoreCase) Then
                m = m.Substring(7).Trim()
            End If
            Return If(String.IsNullOrWhiteSpace(m), "gemini-4-hydrogen", m)
        End Function

        ''' <summary>
        ''' モデル（被写体）・Priority・スコアについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetModelPriorityScore(modelId As String) As Integer
            Dim m As String = If(modelId, "").Trim().ToLowerInvariant()
            If m = "gemini-4-hydrogen" Then Return 10
            If m.StartsWith("gemini-4-hydrogen-", StringComparison.Ordinal) Then Return 15
            If m = "gemini-3.1-flash-lite" Then Return 20
            If m.StartsWith("gemini-3.1-flash-lite-", StringComparison.Ordinal) Then Return 25
            If Regex.IsMatch(m, "^gemini-3(\.\d+)?-flash(-lite)?$") Then Return 30
            If Regex.IsMatch(m, "^gemini-3(\.\d+)?-flash") Then Return 35
            If m = "gemini-4-neon" Then Return 40
            If m = "gemini-4-argon" Then Return 45
            If m = "gemini-4-carbon" Then Return 50
            If Regex.IsMatch(m, "^gemini-3(\.\d+)?-pro") Then Return 55
            If m = "gemini-2.5-flash" Then Return 60
            If m = "gemini-2.5-flash-lite" Then Return 65
            If m.StartsWith("gemini-2.5-flash", StringComparison.Ordinal) Then Return 70
            If m = "gemini-2.5-pro" Then Return 75
            If m.Contains("flash") Then Return 80
            Return 90
        End Function

        ''' <summary>
        ''' Stored・API・キーについて対象を保持・存在するかどうかを判定する。
        ''' </summary>
        Public Shared Function HasStoredApiKey(keyPath As String) As Boolean
            Return Not String.IsNullOrWhiteSpace(keyPath) AndAlso File.Exists(keyPath) AndAlso New FileInfo(keyPath).Length > 0
        End Function

        ''' <summary>
        ''' API・キーについて現在の内容を保存する。
        ''' </summary>
        Public Shared Sub SaveApiKey(keyPath As String, apiKey As String)
            If String.IsNullOrWhiteSpace(keyPath) Then Throw New ArgumentException("KeyPath が空です。")
            If String.IsNullOrWhiteSpace(apiKey) Then Throw New ArgumentException("APIキーが空です。")
            Dim dir As String = Path.GetDirectoryName(keyPath)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then Directory.CreateDirectory(dir)
            Dim cipher As Byte() = DpapiHelper.ProtectCurrentUser(Encoding.UTF8.GetBytes(apiKey.Trim()), _entropy)
            File.WriteAllBytes(keyPath, cipher)
        End Sub

        ''' <summary>
        ''' API・キーについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Public Shared Function LoadApiKey(keyPath As String) As String
            If Not HasStoredApiKey(keyPath) Then Return String.Empty
            Dim cipher As Byte() = File.ReadAllBytes(keyPath)
            Dim plain As Byte() = DpapiHelper.UnprotectCurrentUser(cipher, _entropy)
            Return Encoding.UTF8.GetString(plain).Trim()
        End Function

        ''' <summary>
        ''' API・キーについて対象を削除する。
        ''' </summary>
        Public Shared Sub DeleteApiKey(keyPath As String)
            If Not String.IsNullOrWhiteSpace(keyPath) AndAlso File.Exists(keyPath) Then
                File.Delete(keyPath)
            End If
        End Sub

        ''' <summary>Exif 向き補正済み Bitmap をメモリ上にロード（ロック回避）</summary>
        Public Shared Function LoadOrientedBitmap(imagePath As String) As Bitmap
            If String.IsNullOrWhiteSpace(imagePath) OrElse Not File.Exists(imagePath) Then
                Throw New FileNotFoundException("画像ファイルが見つかりません。", imagePath)
            End If
            Dim bytes As Byte() = File.ReadAllBytes(imagePath)
            If bytes Is Nothing OrElse bytes.Length = 0 Then
                Throw New InvalidDataException("画像ファイルが空（0バイト）のため読み込めません: " & Path.GetFileName(imagePath))
            End If
            Try
                Using ms As New MemoryStream(bytes)
                    Using src As New Bitmap(ms)
                        If src.Width <= 0 OrElse src.Height <= 0 Then
                            Throw New InvalidDataException("画像サイズが不正のため読み込めません: " & Path.GetFileName(imagePath))
                        End If
                        Dim bmp As New Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb)
                        Using g As Graphics = Graphics.FromImage(bmp)
                            g.DrawImage(src, 0, 0, src.Width, src.Height)
                        End Using
                        ApplyExifOrientation(bmp, src)
                        Return bmp
                    End Using
                End Using
            Catch ex As ArgumentException
                Throw New InvalidDataException("画像ファイルを開けませんでした（未対応形式または破損の可能性があります）: " & Path.GetFileName(imagePath), ex)
            End Try
        End Function

        ''' <summary>
        ''' メモリ上のみで顔マスク適用＋新規キャンバス再描画（Exif完全除去）＋長辺縮小JPEGバイト生成
        ''' </summary>
        Public Shared Function BuildSanitizedJpegBytes(sourceBitmap As Bitmap, masks As List(Of MaskRegion), maxEdgePx As Integer, jpegQuality As Integer) As Byte()
            If sourceBitmap Is Nothing Then Throw New ArgumentNullException(NameOf(sourceBitmap))

            Dim scale As Double = 1.0
            Dim longest As Integer = Math.Max(sourceBitmap.Width, sourceBitmap.Height)
            If longest > maxEdgePx Then
                scale = CDbl(maxEdgePx) / CDbl(longest)
            End If

            Dim outW As Integer = Math.Max(1, CInt(Math.Round(sourceBitmap.Width * scale)))
            Dim outH As Integer = Math.Max(1, CInt(Math.Round(sourceBitmap.Height * scale)))

            Using cleanBmp As New Bitmap(outW, outH, PixelFormat.Format24bppRgb)
                Using g As Graphics = Graphics.FromImage(cleanBmp)
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic
                    g.SmoothingMode = SmoothingMode.HighQuality
                    g.DrawImage(sourceBitmap, 0, 0, outW, outH)

                    If masks IsNot Nothing Then
                        For Each m In masks
                            Dim r As New Rectangle(
                                CInt(Math.Round(m.Rect.X * scale)),
                                CInt(Math.Round(m.Rect.Y * scale)),
                                Math.Max(1, CInt(Math.Round(m.Rect.Width * scale))),
                                Math.Max(1, CInt(Math.Round(m.Rect.Height * scale))))
                            r.Intersect(New Rectangle(0, 0, outW, outH))
                            If r.Width <= 0 OrElse r.Height <= 0 Then Continue For

                            If String.Equals(m.Style, "Mosaic", StringComparison.OrdinalIgnoreCase) Then
                                ApplyMosaic(cleanBmp, r, 10)
                            Else
                                Using br As New SolidBrush(Color.Black)
                                    g.FillRectangle(br, r)
                                End Using
                            End If
                        Next
                    End If
                End Using

                Using outMs As New MemoryStream()
                    Dim jpgCodec As ImageCodecInfo = ImageCodecInfo.GetImageEncoders().First(Function(c) c.FormatID = ImageFormat.Jpeg.Guid)
                    Using encParams As New EncoderParameters(1)
                        encParams.Param(0) = New EncoderParameter(System.Drawing.Imaging.Encoder.Quality, CLng(jpegQuality))
                        cleanBmp.Save(outMs, jpgCodec, encParams)
                    End Using
                    Return outMs.ToArray()
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Friendly・API・エラーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatFriendlyApiError(statusCode As Integer, rawBody As String, modelName As String, Optional ex As Exception = Nothing) As String
            Dim safeBody As String = RedactApiKey(If(rawBody, "").Trim())
            Dim apiMsg As String = ""
            If Not String.IsNullOrWhiteSpace(safeBody) Then
                Try
                    Using doc As JsonDocument = JsonDocument.Parse(safeBody)
                        Dim errEl As JsonElement
                        Dim msgEl As JsonElement
                        If doc.RootElement.ValueKind = JsonValueKind.Object AndAlso
                           doc.RootElement.TryGetProperty("error", errEl) AndAlso
                           errEl.ValueKind = JsonValueKind.Object AndAlso
                           errEl.TryGetProperty("message", msgEl) AndAlso
                           msgEl.ValueKind = JsonValueKind.String Then
                            apiMsg = RedactApiKey(If(msgEl.GetString(), "").Trim())
                        End If
                    End Using
                Catch
                End Try
            End If

            Dim detailSuffix As String = ""
            If Not String.IsNullOrWhiteSpace(apiMsg) Then
                detailSuffix = ControlChars.CrLf & "詳細: " & apiMsg
            ElseIf Not String.IsNullOrWhiteSpace(safeBody) Then
                Dim clipped As String = If(safeBody.Length > 300, safeBody.Substring(0, 300) & "...", safeBody)
                detailSuffix = ControlChars.CrLf & "詳細: " & clipped
            End If

            Select Case statusCode
                Case 400
                    Return "APIリクエストエラー (400): APIキーの形式または送信設定を確認してください。" & detailSuffix
                Case 401, 403
                    Return String.Format("認証エラー ({0}): APIキーが無効か権限がありません。AI設定タブでAPIキーを確認してください。", statusCode) & detailSuffix
                Case 404
                    Return String.Format("モデル未検出 (404): 指定モデル '{0}' は廃止または現在のAPIキーで利用できません。設定画面の「モデル一覧取得」または「接続テスト」で利用可能な最新モデルへ切り替えてください。", modelName) & detailSuffix
                Case 429
                    Return "レート制限/上限エラー (429): リクエスト上限に達したか、選択モデルが請求先未設定キーで制限されています。Google Cloud の請求先設定・クォータを確認のうえ少し待って再試行してください。" & detailSuffix
                Case Is > 0
                    Return String.Format("Gemini API エラー (HTTP {0}):", statusCode) & detailSuffix
                Case Else
                    Dim rawExMsg As String = If(ex IsNot Nothing, RedactApiKey(ex.Message), "不明な通信エラー")
                    Return "通信エラー: " & rawExMsg
            End Select
        End Function

        ''' <summary>
        ''' Available・モデル一覧について非同期で対象の値または情報を取得する。
        ''' </summary>
        Public Shared Async Function GetAvailableModelsAsync(apiKey As String, Optional ct As CancellationToken = Nothing) As Task(Of List(Of GeminiModelInfo))
            If String.IsNullOrWhiteSpace(apiKey) Then
                Throw New InvalidOperationException("APIキーが入力されていません。")
            End If
            Dim url As String = "https://generativelanguage.googleapis.com/v1beta/models?pageSize=100"
            Using req As New HttpRequestMessage(HttpMethod.Get, url)
                req.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey.Trim())
                Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                    Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If Not resp.IsSuccessStatusCode Then
                        Throw New InvalidOperationException(FormatFriendlyApiError(CInt(resp.StatusCode), body, "models"))
                    End If
                    Return FilterAndSortPreferredModels(body)
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Sort・Preferred・モデル一覧が条件で一覧を絞り込む。
        ''' </summary>
        Private Shared Function FilterAndSortPreferredModels(modelsJson As String) As List(Of GeminiModelInfo)
            Dim result As New List(Of GeminiModelInfo)()
            If String.IsNullOrWhiteSpace(modelsJson) Then Return result
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Using doc As JsonDocument = JsonDocument.Parse(modelsJson)
                Dim modelsEl As JsonElement
                If Not doc.RootElement.TryGetProperty("models", modelsEl) OrElse modelsEl.ValueKind <> JsonValueKind.Array Then
                    Return result
                End If

                For Each m In modelsEl.EnumerateArray()
                    If m.ValueKind <> JsonValueKind.Object Then Continue For
                    Dim nameEl As JsonElement
                    If Not m.TryGetProperty("name", nameEl) OrElse nameEl.ValueKind <> JsonValueKind.String Then Continue For
                    Dim rawName As String = If(nameEl.GetString(), "").Trim()
                    If String.IsNullOrWhiteSpace(rawName) Then Continue For

                    Dim id As String = NormalizeModelName(rawName)
                    If Not id.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase) Then Continue For
                    If _excludeModelRegex.IsMatch(id) Then Continue For

                    Dim methodsEl As JsonElement
                    If m.TryGetProperty("supportedGenerationMethods", methodsEl) AndAlso methodsEl.ValueKind = JsonValueKind.Array Then
                        Dim supportsGen As Boolean = False
                        For Each meth In methodsEl.EnumerateArray()
                            If meth.ValueKind = JsonValueKind.String AndAlso
                               String.Equals(meth.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase) Then
                                supportsGen = True
                                Exit For
                            End If
                        Next
                        If Not supportsGen Then Continue For
                    End If

                    If Not seen.Add(id) Then Continue For

                    Dim dispName As String = id
                    Dim dispEl As JsonElement
                    If m.TryGetProperty("displayName", dispEl) AndAlso dispEl.ValueKind = JsonValueKind.String Then
                        Dim d As String = If(dispEl.GetString(), "").Trim()
                        If Not String.IsNullOrWhiteSpace(d) Then dispName = d
                    End If

                    result.Add(New GeminiModelInfo() With {
                        .ModelName = id,
                        .DisplayName = dispName,
                        .Score = GetModelPriorityScore(id)
                    })
                Next
            End Using

            Return result.OrderBy(Function(x) x.Score).ThenByDescending(Function(x) x.ModelName, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ''' <summary>
        ''' 接続について非同期で接続・機能の動作テストを実行する。
        ''' </summary>
        Public Shared Async Function TestConnectionAsync(apiKey As String, modelName As String, Optional ct As CancellationToken = Nothing) As Task(Of GeminiConnectionTestResult)
            If String.IsNullOrWhiteSpace(apiKey) Then
                Throw New InvalidOperationException("APIキーが入力されていません。")
            End If
            Dim cleanModel As String = NormalizeModelName(modelName)
            Dim url As String = "https://generativelanguage.googleapis.com/v1beta/models/" & Uri.EscapeDataString(cleanModel)
            Using req As New HttpRequestMessage(HttpMethod.Get, url)
                req.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey.Trim())
                Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                    Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    If resp.IsSuccessStatusCode Then
                        Dim disp As String = cleanModel
                        Try
                            Using doc As JsonDocument = JsonDocument.Parse(body)
                                Dim dEl As JsonElement
                                If doc.RootElement.TryGetProperty("displayName", dEl) AndAlso dEl.ValueKind = JsonValueKind.String Then
                                    Dim d As String = If(dEl.GetString(), "").Trim()
                                    If Not String.IsNullOrWhiteSpace(d) Then disp = d
                                End If
                            End Using
                        Catch
                        End Try
                        Return New GeminiConnectionTestResult() With {
                            .Success = True,
                            .ModelName = cleanModel,
                            .DisplayName = disp,
                            .AutoSwitched = False,
                            .PreviousModel = cleanModel
                        }
                    End If

                    If resp.StatusCode = HttpStatusCode.NotFound Then
                        Dim avail As List(Of GeminiModelInfo) = Await GetAvailableModelsAsync(apiKey, ct).ConfigureAwait(False)
                        If avail.Count > 0 Then
                            Dim best As GeminiModelInfo = avail(0)
                            Return New GeminiConnectionTestResult() With {
                                .Success = True,
                                .ModelName = best.ModelName,
                                .DisplayName = best.DisplayName,
                                .AutoSwitched = True,
                                .PreviousModel = cleanModel,
                                .AvailableModels = avail.Select(Function(x) x.ModelName).ToList()
                            }
                        End If
                    End If

                    Throw New InvalidOperationException(FormatFriendlyApiError(CInt(resp.StatusCode), body, cleanModel))
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Identify・キャラクターに関する非同期で処理を実行する。
        ''' </summary>
        Public Shared Async Function IdentifyCharacterAsync(sanitizedJpeg As Byte(), settings As GeminiCharacterSettings, keyPath As String, settingsPath As String, Optional ct As CancellationToken = Nothing) As Task(Of List(Of CharacterCandidate))
            If settings Is Nothing Then Throw New ArgumentNullException(NameOf(settings))
            If Not settings.PaidTierConfirmed Then
                Throw New InvalidOperationException("有料枠（学習不使用）の確認チェックが完了していません。")
            End If
            Dim apiKey As String = LoadApiKey(keyPath)
            If String.IsNullOrWhiteSpace(apiKey) Then
                Throw New InvalidOperationException("Gemini APIキーが登録されていません。設定画面から登録してください。")
            End If

            Dim model As String = NormalizeModelName(settings.ModelName)
            Dim attemptResult As Tuple(Of HttpStatusCode, String)
            Try
                attemptResult = Await CallGenerateContentAsync(model, apiKey, sanitizedJpeg, ct).ConfigureAwait(False)
            Catch ex As Exception
                Throw New InvalidOperationException(FormatFriendlyApiError(0, "", model, ex), ex)
            End Try

            Dim statusCode As HttpStatusCode = attemptResult.Item1
            Dim responseBody As String = attemptResult.Item2

            ' 404 (廃止/未提供) または 429 (モデル別上限/制限) 時は利用可能モデル一覧から上位3候補まで自動フォールバック＆自己修復
            If statusCode = HttpStatusCode.NotFound OrElse CInt(statusCode) = 429 Then
                Dim initialErrMsg As String = FormatFriendlyApiError(CInt(statusCode), responseBody, model)
                Dim fallbackModels As List(Of String) = Await BuildFallbackModelListAsync(apiKey, model, ct).ConfigureAwait(False)
                Dim lastErrMsg As String = initialErrMsg

                For Each fbModel In fallbackModels
                    Try
                        Dim fbAttempt As Tuple(Of HttpStatusCode, String) = Await CallGenerateContentAsync(fbModel, apiKey, sanitizedJpeg, ct).ConfigureAwait(False)
                        Dim fbCode As Integer = CInt(fbAttempt.Item1)
                        If fbCode >= 200 AndAlso fbCode < 300 Then
                            settings.ModelName = fbModel
                            If Not String.IsNullOrWhiteSpace(settingsPath) Then
                                Try
                                    SaveSettings(settingsPath, settings)
                                Catch
                                End Try
                            End If
                            AppLogger.Write("GeminiCharacterService", String.Format("モデル自動切替成功: {0} -> {1}", model, fbModel), "INFO")
                            Return ParseCandidatesFromResponse(fbAttempt.Item2)
                        End If
                        lastErrMsg = FormatFriendlyApiError(fbCode, fbAttempt.Item2, fbModel)
                    Catch ex As Exception
                        lastErrMsg = FormatFriendlyApiError(0, "", fbModel, ex)
                    End Try
                Next

                Throw New InvalidOperationException(lastErrMsg)
            End If

            If CInt(statusCode) < 200 OrElse CInt(statusCode) >= 300 Then
                Throw New InvalidOperationException(FormatFriendlyApiError(CInt(statusCode), responseBody, model))
            End If

            Return ParseCandidatesFromResponse(responseBody)
        End Function

        ''' <summary>
        ''' フォールバック・モデル（被写体）・一覧について非同期で必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Async Function BuildFallbackModelListAsync(apiKey As String, failedModel As String, ct As CancellationToken) As Task(Of List(Of String))
            Dim result As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            seen.Add(failedModel)

            Try
                Dim avail As List(Of GeminiModelInfo) = Await GetAvailableModelsAsync(apiKey, ct).ConfigureAwait(False)
                For Each m In avail
                    If result.Count >= 3 Then Exit For
                    If seen.Add(m.ModelName) Then
                        result.Add(m.ModelName)
                    End If
                Next
            Catch
            End Try

            For Each defModel In _defaultFallbackModels
                If result.Count >= 3 Then Exit For
                If seen.Add(defModel) Then
                    result.Add(defModel)
                End If
            Next

            Return result
        End Function

        ''' <summary>
        ''' Call・Generate・内容に関する非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function CallGenerateContentAsync(modelName As String, apiKey As String, jpegBytes As Byte(), ct As CancellationToken) As Task(Of Tuple(Of HttpStatusCode, String))
            Dim endpoint As String = String.Format("https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent",
                                                   Uri.EscapeDataString(modelName))
            Dim prompt As String = "このコスプレ写真の衣装・髪型・小物・配色から、元の作品名とキャラクター名を推定してください。" & ControlChars.Lf &
                                   "顔がマスク（黒塗り・モザイク）で隠されている場合は、衣装・髪型・アクセサリー・小物のみを手がかりにしてください。" & ControlChars.Lf &
                                   "実在人物の特定は行わず、フィクションのキャラクター名と作品名（または創作・オリジナル衣装である旨）のみを日本語で最大5件、確信度が高い順に返してください。"

            Dim payloadObj As Object = New With {
                .contents = New Object() {
                    New With {
                        .role = "user",
                        .parts = New Object() {
                            New With {
                                .inlineData = New With {
                                    .mimeType = "image/jpeg",
                                    .data = Convert.ToBase64String(jpegBytes)
                                }
                            },
                            New With {.text = prompt}
                        }
                    }
                },
                .generationConfig = New With {
                    .responseMimeType = "application/json",
                    .responseSchema = New With {
                        .type = "OBJECT",
                        .properties = New With {
                            .candidates = New With {
                                .type = "ARRAY",
                                .items = New With {
                                    .type = "OBJECT",
                                    .properties = New With {
                                        .characterName = New With {.type = "STRING"},
                                        .seriesName = New With {.type = "STRING"},
                                        .confidence = New With {.type = "STRING"},
                                        .reason = New With {.type = "STRING"}
                                    },
                                    .required = New String() {"characterName", "seriesName", "confidence", "reason"}
                                }
                            }
                        },
                        .required = New String() {"candidates"}
                    }
                }
            }

            Dim json As String = JsonSerializer.Serialize(payloadObj)
            Using req As New HttpRequestMessage(HttpMethod.Post, endpoint)
                req.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey.Trim())
                req.Content = New StringContent(json, Encoding.UTF8, "application/json")
                Using resp As HttpResponseMessage = Await _http.SendAsync(req, ct).ConfigureAwait(False)
                    Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                    Return Tuple.Create(resp.StatusCode, body)
                End Using
            End Using
        End Function

        ''' <summary>
        ''' 候補一覧・レスポンスについて文字列やデータを解析して構造化する（エラー時はログ記録）。
        ''' </summary>
        Private Shared Function ParseCandidatesFromResponse(apiJson As String) As List(Of CharacterCandidate)
            Dim result As New List(Of CharacterCandidate)()
            Try
                Using doc As JsonDocument = JsonDocument.Parse(apiJson)
                    Dim candsEl As JsonElement
                    If Not doc.RootElement.TryGetProperty("candidates", candsEl) OrElse candsEl.ValueKind <> JsonValueKind.Array OrElse candsEl.GetArrayLength() = 0 Then
                        Return result
                    End If

                    Dim sb As New StringBuilder()
                    Dim contentEl As JsonElement
                    Dim partsEl As JsonElement
                    If candsEl(0).TryGetProperty("content", contentEl) AndAlso
                       contentEl.TryGetProperty("parts", partsEl) AndAlso
                       partsEl.ValueKind = JsonValueKind.Array Then
                        For Each pt In partsEl.EnumerateArray()
                            Dim txtEl As JsonElement
                            If pt.TryGetProperty("text", txtEl) AndAlso txtEl.ValueKind = JsonValueKind.String Then
                                sb.Append(txtEl.GetString())
                            End If
                        Next
                    End If

                    Dim text As String = sb.ToString().Trim()
                    If String.IsNullOrWhiteSpace(text) Then Return result

                    ' ```json ... ``` ラッパーを除去
                    Dim fenceMatch As Match = Regex.Match(text, "^```(?:json)?\s*(.*?)\s*```$", RegexOptions.Singleline Or RegexOptions.IgnoreCase)
                    If fenceMatch.Success Then
                        text = fenceMatch.Groups(1).Value.Trim()
                    End If

                    Using innerDoc As JsonDocument = JsonDocument.Parse(text)
                        Dim arrEl As JsonElement
                        Dim hasArr As Boolean = False
                        If innerDoc.RootElement.ValueKind = JsonValueKind.Object AndAlso
                           innerDoc.RootElement.TryGetProperty("candidates", arrEl) AndAlso
                           arrEl.ValueKind = JsonValueKind.Array Then
                            hasArr = True
                        ElseIf innerDoc.RootElement.ValueKind = JsonValueKind.Array Then
                            arrEl = innerDoc.RootElement
                            hasArr = True
                        End If

                        If hasArr Then
                            Dim parsed As List(Of CharacterCandidate) = JsonSerializer.Deserialize(Of List(Of CharacterCandidate))(arrEl.GetRawText(), _jsonOpts)
                            If parsed IsNot Nothing Then
                                For Each item In parsed
                                    If item Is Nothing Then Continue For
                                    item.CharacterName = If(item.CharacterName, "").Trim()
                                    item.SeriesName = If(item.SeriesName, "").Trim()
                                    item.Confidence = If(String.IsNullOrWhiteSpace(item.Confidence), "中", item.Confidence.Trim())
                                    item.Reason = If(item.Reason, "").Trim()
                                    If Not String.IsNullOrWhiteSpace(item.CharacterName) OrElse Not String.IsNullOrWhiteSpace(item.SeriesName) Then
                                        result.Add(item)
                                    End If
                                Next
                            End If
                        End If
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("GeminiCharacterService", ex, "ParseCandidates")
            End Try
            Return result
        End Function

        ''' <summary>
        ''' EXIF情報・回転向きについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyExifOrientation(target As Bitmap, source As Bitmap)
            Try
                Const OrientationId As Integer = &H112
                If target Is Nothing OrElse source Is Nothing Then Return
                Dim propIds As Integer() = source.PropertyIdList
                If propIds Is Nothing OrElse Not propIds.Contains(OrientationId) Then Return
                Dim prop As PropertyItem = source.GetPropertyItem(OrientationId)
                If prop Is Nothing OrElse prop.Value Is Nothing OrElse prop.Value.Length < 2 Then Return
                Dim orientation As UShort = BitConverter.ToUInt16(prop.Value, 0)
                Select Case orientation
                    Case 2 : target.RotateFlip(RotateFlipType.RotateNoneFlipX)
                    Case 3 : target.RotateFlip(RotateFlipType.Rotate180FlipNone)
                    Case 4 : target.RotateFlip(RotateFlipType.Rotate180FlipX)
                    Case 5 : target.RotateFlip(RotateFlipType.Rotate90FlipX)
                    Case 6 : target.RotateFlip(RotateFlipType.Rotate90FlipNone)
                    Case 7 : target.RotateFlip(RotateFlipType.Rotate270FlipX)
                    Case 8 : target.RotateFlip(RotateFlipType.Rotate270FlipNone)
                End Select
            Catch
                ' EXIF 向きメタデータが破損していても画像表示自体は継続する
            End Try
        End Sub

        ''' <summary>
        ''' Mosaicについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyMosaic(bmp As Bitmap, area As Rectangle, blockSize As Integer)
            For y As Integer = area.Top To area.Bottom - 1 Step blockSize
                For x As Integer = area.Left To area.Right - 1 Step blockSize
                    Dim sampleX As Integer = Math.Min(bmp.Width - 1, x + (blockSize \ 2))
                    Dim sampleY As Integer = Math.Min(bmp.Height - 1, y + (blockSize \ 2))
                    Dim c As Color = bmp.GetPixel(sampleX, sampleY)
                    Dim maxY As Integer = Math.Min(area.Bottom - 1, y + blockSize - 1)
                    Dim maxX As Integer = Math.Min(area.Right - 1, x + blockSize - 1)
                    For yy As Integer = y To maxY
                        For xx As Integer = x To maxX
                            bmp.SetPixel(xx, yy, c)
                        Next
                    Next
                Next
            Next
        End Sub
    End Class

End Namespace
