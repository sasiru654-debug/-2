Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 OfflineImageAnalyzerService.vb
'   外部通信なしでフォルダ内画像の解像度・向き・類似度・代表フレーム特徴を解析し、衣装や被写体グループの分類を行うオフライン画像解析サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.LegacyScanner.Models
Imports Windows.Globalization
Imports Windows.Graphics.Imaging
Imports Windows.Media.Ocr
Imports Windows.Storage.Streams
Imports ZXing
Imports ZXing.Common
Imports ZXing.Windows.Compatibility

Namespace Services

    ''' <summary>
    ''' オフライン画像解析によるフォルダ内画像の分類・品質・代表画像判定結果。
    ''' </summary>
    Public Class ImageClassificationResult
        Public Property Kind As CandidatePhotoKind = CandidatePhotoKind.Unknown
        Public Property Score As Integer = 0
        Public Property HasExifCamera As Boolean = False
        Public Property Breakdown As String = ""
    End Class

    ''' <summary>
    ''' 画像・Analysis・結果（ImageAnalysisResult）を表すクラス。
    ''' </summary>
    Public Class ImageAnalysisResult
        Public Property QrText As String = ""
        Public Property RawOcrText As String = ""
        Public Property ExtractedHandles As List(Of String) = New List(Of String)()
        Public Property EstimatedName As String = ""
        Public Property TriedPresets As List(Of String) = New List(Of String)()
        Public Property OcrAvailable As Boolean = True
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' Windows・Ocr・Diagnostic（WindowsOcrDiagnostic）を表すクラス。
    ''' </summary>
    Public Class WindowsOcrDiagnostic
        Public Property IsAvailable As Boolean = False
        Public Property AvailableLanguages As List(Of String) = New List(Of String)()
        Public Property SummaryMessage As String = ""
    End Class

    ''' <summary>
    ''' 完全オフラインの画像候補分類（スマホ画面・名刺・スケッチブック推定）＋ ZXing QRデコード ＋ Windows.Media.Ocr 多段認識エンジン。
    ''' </summary>
    Public NotInheritable Class OfflineImageAnalyzerService
        ''' <summary>
        ''' 静的ユーティリティクラス OfflineImageAnalyzerService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Const ExifOrientationTagId As Integer = &H112
        Private Const ExifMakeTagId As Integer = &H10F
        Private Const ExifModelTagId As Integer = &H110

        ''' <summary>
        ''' Windows・Ocr・ステータスが条件や状態を判定する。
        ''' </summary>
        Public Shared Function CheckWindowsOcrStatus() As WindowsOcrDiagnostic
            Dim diag As New WindowsOcrDiagnostic()
            Try
                Dim langs As IReadOnlyList(Of Language) = OcrEngine.AvailableRecognizerLanguages
                If langs IsNot Nothing Then
                    For Each l In langs
                        diag.AvailableLanguages.Add(l.LanguageTag)
                    Next
                End If

                Dim engines As List(Of OcrEngine) = BuildAvailableOcrEngines()
                diag.IsAvailable = (engines.Count > 0)
                If diag.IsAvailable Then
                    diag.SummaryMessage = "Windows標準OCR 利用可能 (" & String.Join(", ", diag.AvailableLanguages) & ")"
                Else
                    diag.SummaryMessage = "Windows標準OCR 言語パック未検出（Windows設定 > 時刻と言語 > 言語と地域 で日本語/英語パックを追加してください。QRコード・テキスト抽出はそのまま利用できます）"
                End If
            Catch ex As Exception
                diag.IsAvailable = False
                diag.SummaryMessage = "Windows標準OCR 初期化エラー: " & ex.Message
            End Try
            Return diag
        End Function

        ''' <summary>
        ''' Available・Ocr・Enginesについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildAvailableOcrEngines() As List(Of OcrEngine)
            Dim list As New List(Of OcrEngine)()
            Dim addedTags As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Try
                For Each tag In New String() {"en-US", "ja", "ja-JP"}
                    Try
                        Dim lang As New Language(tag)
                        If OcrEngine.IsLanguageSupported(lang) Then
                            Dim eng As OcrEngine = OcrEngine.TryCreateFromLanguage(lang)
                            If eng IsNot Nothing AndAlso addedTags.Add(eng.RecognizerLanguage.LanguageTag) Then
                                list.Add(eng)
                            End If
                        End If
                    Catch
                    End Try
                Next

                Dim userEng As OcrEngine = OcrEngine.TryCreateFromUserProfileLanguages()
                If userEng IsNot Nothing AndAlso addedTags.Add(userEng.RecognizerLanguage.LanguageTag) Then
                    list.Add(userEng)
                End If
            Catch
            End Try
            Return list
        End Function

        ''' <summary>
        ''' ファイルロックを起こさずに画像をロードし、EXIF回転補正済みBitmapを返します。RAWファイルは埋め込みJPEGプレビューを抽出します。
        ''' </summary>
        Public Shared Function LoadBitmapSafe(filePath As String, cfg As AppConfig, ByRef hasExifCamera As Boolean) As Bitmap
            hasExifCamera = False
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return Nothing

            Dim ext As String = Path.GetExtension(filePath)
            Dim isRaw As Boolean = (cfg IsNot Nothing AndAlso cfg.IsRawExtension(ext))

            Try
                Dim imageBytes As Byte()
                If isRaw Then
                    imageBytes = ExtractEmbeddedJpegFromRaw(filePath)
                    hasExifCamera = True
                    If imageBytes Is Nothing OrElse imageBytes.Length < 1024 Then Return Nothing
                Else
                    imageBytes = File.ReadAllBytes(filePath)
                    If imageBytes Is Nothing OrElse imageBytes.Length = 0 Then Return Nothing
                End If

                Using ms As New MemoryStream(imageBytes)
                    Using srcImg As Image = Image.FromStream(ms, useEmbeddedColorManagement:=False, validateImageData:=False)
                        If Not isRaw Then
                            hasExifCamera = HasCameraExifMetadata(srcImg)
                        End If
                        Dim orient As Integer = ReadExifOrientation(srcImg)
                        Dim bmp As New Bitmap(srcImg.Width, srcImg.Height, PixelFormat.Format24bppRgb)
                        Using g As Graphics = Graphics.FromImage(bmp)
                            g.DrawImage(srcImg, 0, 0, srcImg.Width, srcImg.Height)
                        End Using
                        ApplyExifOrientation(bmp, orient)
                        Return bmp
                    End Using
                End Using
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' RAWファイル内に埋め込まれている最大サイズのJPEGプレビュー領域 (FFD8FF..FFD9) を抽出します。
        ''' </summary>
        Private Shared Function ExtractEmbeddedJpegFromRaw(rawPath As String) As Byte()
            Try
                Dim fi As New FileInfo(rawPath)
                If Not fi.Exists OrElse fi.Length < 4096 Then Return Nothing
                ' RAWの先頭最大 16MB 範囲から最大JPEGプレビューを探す（大半のCR2/CR3/ARW/NEFは先頭〜数MBに埋め込み）
                Dim readCap As Integer = CInt(Math.Min(fi.Length, 16L * 1024L * 1024L))
                Dim buf(readCap - 1) As Byte
                Using fs As New FileStream(rawPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Dim total As Integer = 0
                    While total < readCap
                        Dim n As Integer = fs.Read(buf, total, readCap - total)
                        If n <= 0 Then Exit While
                        total += n
                    End While
                    If total < readCap Then Array.Resize(buf, total)
                End Using

                Dim bestStart As Integer = -1
                Dim bestLen As Integer = 0
                Dim i As Integer = 0
                Dim limit As Integer = buf.Length - 4
                While i < limit
                    If buf(i) = &HFF AndAlso buf(i + 1) = &HD8 AndAlso buf(i + 2) = &HFF Then
                        ' 対応する終端 FFD9 を探す（ネストサムネを跨ぐため最大 6MB 以内で最後の FFD9 候補を探索）
                        Dim searchMax As Integer = Math.Min(buf.Length - 2, i + 6 * 1024 * 1024)
                        Dim foundEnd As Integer = -1
                        For j As Integer = i + 2048 To searchMax
                            If buf(j) = &HFF AndAlso buf(j + 1) = &HD9 Then
                                foundEnd = j + 2
                                ' 20KB以上のプレビューが見つかったら採用候補
                                If (foundEnd - i) >= 25000 Then Exit For
                            End If
                        Next
                        If foundEnd > i Then
                            Dim segLen As Integer = foundEnd - i
                            If segLen > bestLen AndAlso segLen >= 10000 Then
                                bestStart = i
                                bestLen = segLen
                            End If
                            i = foundEnd
                            Continue While
                        End If
                    End If
                    i += 1
                End While

                If bestStart >= 0 AndAlso bestLen >= 10000 Then
                    Dim outBytes(bestLen - 1) As Byte
                    System.Buffer.BlockCopy(buf, bestStart, outBytes, 0, bestLen)
                    Return outBytes
                End If
            Catch
            End Try
            Return Nothing
        End Function

        ''' <summary>
        ''' Camera・EXIF情報・Metadataについて対象を保持・存在するかどうかを判定する。
        ''' </summary>
        Private Shared Function HasCameraExifMetadata(img As Image) As Boolean
            Try
                Dim ids As Integer() = img.PropertyIdList
                If ids Is Nothing Then Return False
                For Each id In ids
                    If id = ExifMakeTagId OrElse id = ExifModelTagId Then Return True
                Next
            Catch
            End Try
            Return False
        End Function

        ''' <summary>
        ''' EXIF情報・回転向きについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadExifOrientation(img As Image) As Integer
            Try
                If img.PropertyIdList IsNot Nothing AndAlso img.PropertyIdList.Contains(ExifOrientationTagId) Then
                    Dim prop As PropertyItem = img.GetPropertyItem(ExifOrientationTagId)
                    If prop IsNot Nothing AndAlso prop.Value IsNot Nothing AndAlso prop.Value.Length >= 2 Then
                        Return BitConverter.ToUInt16(prop.Value, 0)
                    End If
                End If
            Catch
            End Try
            Return 1
        End Function

        ''' <summary>
        ''' EXIF情報・回転向きについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyExifOrientation(bmp As Bitmap, orientation As Integer)
            Select Case orientation
                Case 2 : bmp.RotateFlip(RotateFlipType.RotateNoneFlipX)
                Case 3 : bmp.RotateFlip(RotateFlipType.Rotate180FlipNone)
                Case 4 : bmp.RotateFlip(RotateFlipType.Rotate180FlipX)
                Case 5 : bmp.RotateFlip(RotateFlipType.Rotate90FlipX)
                Case 6 : bmp.RotateFlip(RotateFlipType.Rotate90FlipNone)
                Case 7 : bmp.RotateFlip(RotateFlipType.Rotate270FlipX)
                Case 8 : bmp.RotateFlip(RotateFlipType.Rotate270FlipNone)
            End Select
        End Sub

        ''' <summary>
        ''' 画像が「スマホ画面」「名刺」「スケッチブック」「QRコード」のどれに該当しそうかを高速ローカル特徴量でスコアリングします。
        ''' </summary>
        Public Shared Function ClassifyImageCandidate(filePath As String, cfg As AppConfig) As ImageClassificationResult
            Dim res As New ImageClassificationResult()
            Dim hasExif As Boolean = False
            Using bmp As Bitmap = LoadBitmapSafe(filePath, cfg, hasExif)
                If bmp Is Nothing Then Return res
                res.HasExifCamera = hasExif

                ' 1. 高速QRプローブ（最大1000px縮小）→ QRが見つかれば最優先候補
                Using qrProbeBmp As Bitmap = ResizeMaxSide(bmp, 1000)
                    Dim qr As String = TryDecodeQrFromBitmap(qrProbeBmp, tryHarder:=False)
                    If Not String.IsNullOrWhiteSpace(qr) Then
                        res.Kind = CandidatePhotoKind.QrCode
                        res.Score = 100
                        res.Breakdown = "QRコード検出: " & XAccountTextExtractor.TruncateSnippet(qr, 60)
                        Return res
                    End If
                End Using

                ' 2. 軽量解析サムネイル（最大240px）で色・輝度・エッジ・中央領域特徴を算出
                Using small As Bitmap = ResizeMaxSide(bmp, 240)
                    Dim w As Integer = small.Width
                    Dim h As Integer = small.Height
                    If w < 16 OrElse h < 16 Then Return res

                    Dim totalPx As Integer = w * h
                    Dim brightWhitePx As Integer = 0
                    Dim paperCreamPx As Integer = 0
                    Dim darkUiPx As Integer = 0
                    Dim darkInkPx As Integer = 0
                    Dim skinPx As Integer = 0
                    Dim centerBrightPx As Integer = 0
                    Dim centerDarkUiPx As Integer = 0
                    Dim centerTotalPx As Integer = 0
                    Dim strongEdgePx As Integer = 0
                    Dim sharpTextTransitions As Integer = 0
                    Dim centerSharpTextTransitions As Integer = 0

                    Dim cx1 As Integer = CInt(w * 0.18)
                    Dim cx2 As Integer = CInt(w * 0.82)
                    Dim cy1 As Integer = CInt(h * 0.15)
                    Dim cy2 As Integer = CInt(h * 0.85)

                    Dim rect As New Rectangle(0, 0, w, h)
                    Dim bd As BitmapData = small.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb)
                    Try
                        Dim stride As Integer = bd.Stride
                        Dim bytes(stride * h - 1) As Byte
                        Marshal.Copy(bd.Scan0, bytes, 0, bytes.Length)

                        Dim lum(w * h - 1) As Integer
                        For y As Integer = 0 To h - 1
                            Dim rowOff As Integer = y * stride
                            Dim inCenterY As Boolean = (y >= cy1 AndAlso y <= cy2)
                            For x As Integer = 0 To w - 1
                                Dim idx As Integer = rowOff + x * 3
                                Dim b As Integer = bytes(idx)
                                Dim g As Integer = bytes(idx + 1)
                                Dim r As Integer = bytes(idx + 2)
                                Dim l As Integer = (r * 77 + g * 150 + b * 29) >> 8
                                lum(y * w + x) = l

                                Dim maxC As Integer = Math.Max(r, Math.Max(g, b))
                                Dim minC As Integer = Math.Min(r, Math.Min(g, b))
                                Dim sat As Integer = maxC - minC
                                Dim inCenter As Boolean = inCenterY AndAlso (x >= cx1 AndAlso x <= cx2)
                                If inCenter Then centerTotalPx += 1

                                ' 純白UI/紙
                                If l >= 205 AndAlso sat <= 28 Then
                                    brightWhitePx += 1
                                    If inCenter Then centerBrightPx += 1
                                End If
                                ' クリーム系スケッチブック・名刺紙面
                                If l >= 175 AndAlso sat <= 42 Then
                                    paperCreamPx += 1
                                End If
                                ' Xダークモード（黒〜濃紺フラットUI）
                                If l <= 36 AndAlso sat <= 26 Then
                                    darkUiPx += 1
                                    If inCenter Then centerDarkUiPx += 1
                                End If
                                ' ペン・文字インク
                                If l <= 75 AndAlso sat <= 55 Then
                                    darkInkPx += 1
                                End If
                                ' 人物ポートレートの肌色目安
                                If r > 95 AndAlso g > 40 AndAlso b > 20 AndAlso (r - b) > 15 AndAlso r > g AndAlso sat > 18 Then
                                    skinPx += 1
                                End If
                            Next
                        Next

                        ' 文字らしい高コントラスト急峻エッジ密度を計算
                        For y As Integer = 1 To h - 2
                            Dim inCenterY As Boolean = (y >= cy1 AndAlso y <= cy2)
                            For x As Integer = 1 To w - 2
                                Dim c As Integer = lum(y * w + x)
                                Dim dx As Integer = Math.Abs(c - lum(y * w + (x - 1)))
                                Dim dy As Integer = Math.Abs(c - lum((y - 1) * w + x))
                                If dx >= 55 OrElse dy >= 55 Then
                                    strongEdgePx += 1
                                End If
                                ' 明るい地と暗い文字の急激な境界（テキスト行の強い特徴）
                                If dx >= 80 AndAlso ((c >= 165 AndAlso lum(y * w + (x - 1)) <= 95) OrElse (c <= 95 AndAlso lum(y * w + (x - 1)) >= 165)) Then
                                    sharpTextTransitions += 1
                                    If inCenterY AndAlso x >= cx1 AndAlso x <= cx2 Then
                                        centerSharpTextTransitions += 1
                                    End If
                                End If
                            Next
                        Next
                    Finally
                        small.UnlockBits(bd)
                    End Try

                    Dim whiteRatio As Double = brightWhitePx / CDbl(totalPx)
                    Dim paperRatio As Double = paperCreamPx / CDbl(totalPx)
                    Dim darkUiRatio As Double = darkUiPx / CDbl(totalPx)
                    Dim inkRatio As Double = darkInkPx / CDbl(totalPx)
                    Dim skinRatio As Double = skinPx / CDbl(totalPx)
                    Dim centerBrightRatio As Double = If(centerTotalPx > 0, centerBrightPx / CDbl(centerTotalPx), 0.0)
                    Dim centerDarkRatio As Double = If(centerTotalPx > 0, centerDarkUiPx / CDbl(centerTotalPx), 0.0)
                    Dim textTransRatio As Double = sharpTextTransitions / CDbl(totalPx)
                    Dim centerTextRatio As Double = If(centerTotalPx > 0, centerSharpTextTransitions / CDbl(centerTotalPx), 0.0)
                    Dim edgeRatio As Double = strongEdgePx / CDbl(totalPx)

                    ' アスペクト比（スマホスクショは縦長 16:9 〜 21:9 が多い）
                    Dim aspect As Double = Math.Max(bmp.Width, bmp.Height) / CDbl(Math.Max(1, Math.Min(bmp.Width, bmp.Height)))
                    Dim isPhoneScreenshotShape As Boolean = (Not hasExif) AndAlso (bmp.Height > bmp.Width) AndAlso aspect >= 1.55 AndAlso aspect <= 2.45

                    ' 各カテゴリ別のスコアを 0..100 で算出
                    Dim phoneScore As Double = 0
                    If isPhoneScreenshotShape Then phoneScore += 55
                    If Not hasExif AndAlso (whiteRatio >= 0.45 OrElse darkUiRatio >= 0.45) Then phoneScore += 25
                    ' ダークモードのスマホ画面をカメラで撮影したケース
                    If centerDarkRatio >= 0.3 AndAlso centerTextRatio >= 0.008 Then phoneScore += 45
                    If darkUiRatio >= 0.25 AndAlso textTransRatio >= 0.01 AndAlso skinRatio < 0.28 Then phoneScore += 25
                    ' ライトモードのスマホ画面（中央が白く文字エッジ豊富）
                    If centerBrightRatio >= 0.32 AndAlso centerTextRatio >= 0.015 AndAlso edgeRatio >= 0.05 Then phoneScore += 35

                    Dim cardScore As Double = 0
                    ' 名刺：中央部に白・明色矩形があり、細かい文字エッジが密集している
                    If centerBrightRatio >= 0.22 AndAlso centerBrightRatio <= 0.88 AndAlso centerTextRatio >= 0.012 Then cardScore += 50
                    If paperRatio >= 0.18 AndAlso paperRatio <= 0.78 AndAlso textTransRatio >= 0.012 Then cardScore += 22
                    If inkRatio >= 0.02 AndAlso inkRatio <= 0.35 AndAlso edgeRatio >= 0.04 Then cardScore += 16

                    Dim sketchScore As Double = 0
                    ' スケッチブック／紙ボード：広い白〜クリーム紙面と手書きインク線
                    If paperRatio >= 0.28 AndAlso inkRatio >= 0.015 AndAlso inkRatio <= 0.32 AndAlso textTransRatio >= 0.005 Then sketchScore += 52
                    If centerBrightRatio >= 0.35 AndAlso whiteRatio >= 0.22 AndAlso edgeRatio >= 0.025 Then sketchScore += 24
                    If skinRatio < 0.35 Then sketchScore += 10

                    ' 通常の人物ポートレート（肌色が多くテキストエッジが極端に少ない）を減点
                    If skinRatio >= 0.32 AndAlso textTransRatio < 0.008 Then
                        phoneScore -= 25
                        cardScore -= 25
                        sketchScore -= 20
                    End If
                    ' ぼけた背景写真（文字境界ゼロに近い）を大幅減点
                    If textTransRatio < 0.0025 AndAlso Not isPhoneScreenshotShape Then
                        phoneScore -= 30
                        cardScore -= 30
                        sketchScore -= 25
                    End If

                    Dim bestKind As CandidatePhotoKind = CandidatePhotoKind.Unknown
                    Dim bestVal As Double = 0
                    If phoneScore >= cardScore AndAlso phoneScore >= sketchScore Then
                        bestKind = CandidatePhotoKind.SmartphoneScreen
                        bestVal = phoneScore
                    ElseIf cardScore >= phoneScore AndAlso cardScore >= sketchScore Then
                        bestKind = CandidatePhotoKind.BusinessCard
                        bestVal = cardScore
                    Else
                        bestKind = CandidatePhotoKind.Sketchbook
                        bestVal = sketchScore
                    End If

                    res.Kind = bestKind
                    res.Score = Math.Max(0, Math.Min(100, CInt(Math.Round(bestVal))))
                    res.Breakdown = String.Format("Phone={0:0} / Card={1:0} / Sketch={2:0} (白={3:P0}, 暗UI={4:P0}, 文字境界={5:P1}, EXIF={6})",
                                                  phoneScore, cardScore, sketchScore, whiteRatio, darkUiRatio, textTransRatio, If(hasExif, "有", "無"))
                End Using
            End Using
            Return res
        End Function

        ''' <summary>
        ''' 指定プリセットで QRコード解析 ＋ Windows標準OCR を多段実行します。
        ''' </summary>
        Public Shared Async Function AnalyzeImageAsync(filePath As String,
                                                       cfg As AppConfig,
                                                       preset As OcrPresetKind,
                                                       ct As CancellationToken) As Task(Of ImageAnalysisResult)
            Dim res As New ImageAnalysisResult()
            Dim engines As List(Of OcrEngine) = BuildAvailableOcrEngines()
            res.OcrAvailable = (engines.Count > 0)

            Dim hasExif As Boolean = False
            Using baseBmp As Bitmap = LoadBitmapSafe(filePath, cfg, hasExif)
                If baseBmp Is Nothing Then
                    res.ErrorMessage = "画像を読み込めませんでした。"
                    Return res
                End If

                Dim allTextParts As New List(Of String)()
                Dim seenHandles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                Dim runPass = Async Function(passLabel As String, workBmp As Bitmap, tryHardQr As Boolean) As Task
                                  ct.ThrowIfCancellationRequested()
                                  If Not res.TriedPresets.Contains(passLabel) Then
                                      res.TriedPresets.Add(passLabel)
                                  End If

                                  ' 1) QRコード解析
                                  If String.IsNullOrWhiteSpace(res.QrText) Then
                                      Dim qr As String = TryDecodeQrFromBitmap(workBmp, tryHardQr)
                                      If Not String.IsNullOrWhiteSpace(qr) Then
                                          res.QrText = qr
                                          allTextParts.Add("[QR] " & qr)
                                          For Each h In XAccountTextExtractor.ExtractHandlesFromText(qr, isOcrText:=False)
                                              If seenHandles.Add(h) Then res.ExtractedHandles.Add(h)
                                          Next
                                      End If
                                  End If

                                  ' 2) Windows標準OCR実行
                                  If engines.Count > 0 Then
                                      Dim ocrTxt As String = Await RunWindowsOcrOnBitmapAsync(workBmp, engines, ct)
                                      If Not String.IsNullOrWhiteSpace(ocrTxt) Then
                                          allTextParts.Add(ocrTxt)
                                          For Each h In XAccountTextExtractor.ExtractHandlesFromText(ocrTxt, isOcrText:=True)
                                              If seenHandles.Add(h) Then res.ExtractedHandles.Add(h)
                                          Next
                                      End If
                                  End If
                              End Function

                Try
                    Select Case preset
                        Case OcrPresetKind.Standard
                            Using scaled As Bitmap = ResizeMaxSide(baseBmp, 2000)
                                Await runPass("標準", scaled, True)
                            End Using
                            ' 見つからなければダークモード反転も自動補完（スマホX黒画面対策）
                            If res.ExtractedHandles.Count = 0 Then
                                Using scaled As Bitmap = ResizeMaxSide(baseBmp, 1800)
                                    Using inv As Bitmap = CreateInvertedContrastBitmap(scaled)
                                        Await runPass("ダーク反転", inv, True)
                                    End Using
                                End Using
                            End If

                        Case OcrPresetKind.DarkModeInvert
                            Using scaled As Bitmap = ResizeMaxSide(baseBmp, 2200)
                                Using inv As Bitmap = CreateInvertedContrastBitmap(scaled)
                                    Await runPass("ダーク反転", inv, True)
                                End Using
                                If res.ExtractedHandles.Count = 0 Then
                                    Using binInv As Bitmap = CreateThresholdBitmap(scaled, invert:=True)
                                        Await runPass("ダーク二値化", binInv, True)
                                    End Using
                                End If
                            End Using

                        Case OcrPresetKind.BusinessCardUpscale
                            Using cropped As Bitmap = CropCenterRegion(baseBmp, 0.72)
                                Using up As Bitmap = ScaleBitmap(cropped, 2.0, maxSide:=2800)
                                    Using stretched As Bitmap = CreateContrastStretchBitmap(up)
                                        Await runPass("名刺中央2倍", stretched, True)
                                    End Using
                                End Using
                            End Using
                            If res.ExtractedHandles.Count = 0 Then
                                Using upFull As Bitmap = ScaleBitmap(baseBmp, 1.8, maxSide:=2800)
                                    Using stretched As Bitmap = CreateContrastStretchBitmap(upFull)
                                        Await runPass("全体コントラスト拡大", stretched, True)
                                    End Using
                                End Using
                            End If

                        Case OcrPresetKind.SketchbookHighContrast
                            Using scaled As Bitmap = ResizeMaxSide(baseBmp, 2400)
                                Using bin As Bitmap = CreateThresholdBitmap(scaled, invert:=False)
                                    Await runPass("スケッチ高コントラスト", bin, True)
                                End Using
                                If res.ExtractedHandles.Count = 0 Then
                                    Using crop As Bitmap = CropCenterRegion(scaled, 0.78)
                                        Using stretched As Bitmap = CreateContrastStretchBitmap(crop)
                                            Await runPass("スケッチ中央強調", stretched, True)
                                        End Using
                                    End Using
                                End If
                            End Using

                        Case OcrPresetKind.RotateAll4
                            Using scaled As Bitmap = ResizeMaxSide(baseBmp, 2000)
                                For Each deg In New Integer() {0, 90, 180, 270}
                                    Using rot As Bitmap = RotateBitmap(scaled, deg)
                                        Await runPass("回転" & deg.ToString() & "°", rot, True)
                                    End Using
                                    If res.ExtractedHandles.Count > 0 Then Exit For
                                Next
                            End Using

                        Case OcrPresetKind.ExhaustiveAll
                            ' 徹底総当たり（見つかった時点で即打ち切り）
                            Using scaled As Bitmap = ResizeMaxSide(baseBmp, 2200)
                                Await runPass("標準", scaled, True)
                                If res.ExtractedHandles.Count = 0 Then
                                    Using inv As Bitmap = CreateInvertedContrastBitmap(scaled)
                                        Await runPass("ダーク反転", inv, True)
                                    End Using
                                End If
                                If res.ExtractedHandles.Count = 0 Then
                                    Using crop As Bitmap = CropCenterRegion(baseBmp, 0.72)
                                        Using up As Bitmap = ScaleBitmap(crop, 2.0, maxSide:=2800)
                                            Using st As Bitmap = CreateContrastStretchBitmap(up)
                                                Await runPass("名刺中央2倍", st, True)
                                            End Using
                                        End Using
                                    End Using
                                End If
                                If res.ExtractedHandles.Count = 0 Then
                                    Using bin As Bitmap = CreateThresholdBitmap(scaled, invert:=False)
                                        Await runPass("スケッチ二値化", bin, True)
                                    End Using
                                End If
                                If res.ExtractedHandles.Count = 0 Then
                                    Using binInv As Bitmap = CreateThresholdBitmap(scaled, invert:=True)
                                        Await runPass("ダーク二値化", binInv, True)
                                    End Using
                                End If
                                If res.ExtractedHandles.Count = 0 Then
                                    For Each deg In New Integer() {90, 270, 180}
                                        Using rot As Bitmap = RotateBitmap(scaled, deg)
                                            Await runPass("回転" & deg.ToString() & "°", rot, True)
                                            If res.ExtractedHandles.Count = 0 Then
                                                Using rotInv As Bitmap = CreateInvertedContrastBitmap(rot)
                                                    Await runPass("回転" & deg.ToString() & "°反転", rotInv, False)
                                                End Using
                                            End If
                                        End Using
                                        If res.ExtractedHandles.Count > 0 Then Exit For
                                    Next
                                End If
                            End Using
                    End Select
                Catch ex As OperationCanceledException
                    Throw
                Catch ex As Exception
                    res.ErrorMessage = ex.Message
                    AppLogger.WriteError("OfflineImageAnalyzerService", ex, "AnalyzeImageAsync:" & filePath)
                End Try

                Dim mergedText As String = String.Join(Environment.NewLine & "---" & Environment.NewLine,
                                                       allTextParts.Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct())
                res.RawOcrText = mergedText
                If Not String.IsNullOrWhiteSpace(mergedText) Then
                    res.EstimatedName = XAccountTextExtractor.EstimateNameFromTextContent(mergedText, res.ExtractedHandles)
                End If
            End Using

            Return res
        End Function

        ''' <summary>
        ''' UIインスペクタ用のプレビューBitmapを生成（回転・ダーク反転コントラスト表示切替対応）
        ''' </summary>
        Public Shared Function CreatePreviewBitmap(filePath As String,
                                                   cfg As AppConfig,
                                                   rotateDegrees As Integer,
                                                   invertContrast As Boolean,
                                                   Optional maxSide As Integer = 900) As Bitmap
            Dim hasExif As Boolean = False
            Using baseBmp As Bitmap = LoadBitmapSafe(filePath, cfg, hasExif)
                If baseBmp Is Nothing Then Return Nothing
                Using resized As Bitmap = ResizeMaxSide(baseBmp, maxSide)
                    Dim work As Bitmap = RotateBitmap(resized, rotateDegrees)
                    If invertContrast Then
                        Using tmp As Bitmap = work
                            Return CreateInvertedContrastBitmap(tmp)
                        End Using
                    End If
                    Return work
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Decode・Qr・ビットマップ画像について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryDecodeQrFromBitmap(bmp As Bitmap, tryHarder As Boolean) As String
            If bmp Is Nothing Then Return ""
            Try
                Dim reader As New ZXing.Windows.Compatibility.BarcodeReader() With {
                    .AutoRotate = True,
                    .Options = New DecodingOptions() With {
                        .TryHarder = tryHarder,
                        .TryInverted = tryHarder,
                        .PossibleFormats = New List(Of BarcodeFormat) From {BarcodeFormat.QR_CODE}
                    }
                }
                Dim decoded As ZXing.Result = reader.Decode(bmp)
                If decoded IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(decoded.Text) Then
                    Return decoded.Text.Trim()
                End If
            Catch
            End Try
            Return ""
        End Function

        ''' <summary>
        ''' Windows・Ocr・ビットマップ画像について非同期で処理を実行する。
        ''' </summary>
        Private Shared Async Function RunWindowsOcrOnBitmapAsync(bmp As Bitmap,
                                                                 engines As List(Of OcrEngine),
                                                                 ct As CancellationToken) As Task(Of String)
            If bmp Is Nothing OrElse engines Is Nothing OrElse engines.Count = 0 Then Return ""
            ct.ThrowIfCancellationRequested()

            Dim pngBytes As Byte()
            Using ms As New MemoryStream()
                bmp.Save(ms, ImageFormat.Png)
                pngBytes = ms.ToArray()
            End Using

            Using ras As New InMemoryRandomAccessStream()
                Using dw As New DataWriter(ras.GetOutputStreamAt(0))
                    dw.WriteBytes(pngBytes)
                    Await dw.StoreAsync().AsTask(ct)
                    dw.DetachStream()
                End Using
                ras.Seek(0)

                Dim decoder As BitmapDecoder = Await BitmapDecoder.CreateAsync(ras).AsTask(ct)
                Using softBmp As SoftwareBitmap = Await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied).AsTask(ct)
                    Dim sb As New StringBuilder()
                    For Each eng In engines
                        ct.ThrowIfCancellationRequested()
                        Try
                            Dim ocrRes As OcrResult = Await eng.RecognizeAsync(softBmp).AsTask(ct)
                            If ocrRes IsNot Nothing AndAlso ocrRes.Lines IsNot Nothing Then
                                For Each ln In ocrRes.Lines
                                    If Not String.IsNullOrWhiteSpace(ln.Text) Then
                                        sb.AppendLine(ln.Text.Trim())
                                    End If
                                Next
                            End If
                        Catch
                        End Try
                    Next
                    Return sb.ToString().Trim()
                End Using
            End Using
        End Function

        ''' <summary>
        ''' 最大・Sideについてサイズや配置を再計算して調整する。
        ''' </summary>
        Private Shared Function ResizeMaxSide(src As Bitmap, maxSide As Integer) As Bitmap
            If src.Width <= maxSide AndAlso src.Height <= maxSide Then
                Return New Bitmap(src)
            End If
            Dim ratio As Double = Math.Min(maxSide / CDbl(src.Width), maxSide / CDbl(src.Height))
            Dim nw As Integer = Math.Max(1, CInt(Math.Round(src.Width * ratio)))
            Dim nh As Integer = Math.Max(1, CInt(Math.Round(src.Height * ratio)))
            Dim dst As New Bitmap(nw, nh, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.PixelOffsetMode = PixelOffsetMode.HighQuality
                g.DrawImage(src, 0, 0, nw, nh)
            End Using
            Return dst
        End Function

        ''' <summary>
        ''' Scale・ビットマップ画像に関する処理を実行する。
        ''' </summary>
        Private Shared Function ScaleBitmap(src As Bitmap, factor As Double, maxSide As Integer) As Bitmap
            Dim nw As Integer = CInt(Math.Round(src.Width * factor))
            Dim nh As Integer = CInt(Math.Round(src.Height * factor))
            If nw > maxSide OrElse nh > maxSide Then
                Dim ratio As Double = Math.Min(maxSide / CDbl(nw), maxSide / CDbl(nh))
                nw = Math.Max(1, CInt(Math.Round(nw * ratio)))
                nh = Math.Max(1, CInt(Math.Round(nh * ratio)))
            End If
            Dim dst As New Bitmap(nw, nh, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.InterpolationMode = InterpolationMode.HighQualityBicubic
                g.DrawImage(src, 0, 0, nw, nh)
            End Using
            Return dst
        End Function

        ''' <summary>
        ''' トリミング・Center・Regionに関する処理を実行する。
        ''' </summary>
        Private Shared Function CropCenterRegion(src As Bitmap, ratio As Double) As Bitmap
            Dim cw As Integer = Math.Max(32, CInt(Math.Round(src.Width * ratio)))
            Dim ch As Integer = Math.Max(32, CInt(Math.Round(src.Height * ratio)))
            Dim x As Integer = Math.Max(0, (src.Width - cw) \ 2)
            Dim y As Integer = Math.Max(0, (src.Height - ch) \ 2)
            Dim dst As New Bitmap(cw, ch, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.DrawImage(src, New Rectangle(0, 0, cw, ch), New Rectangle(x, y, cw, ch), GraphicsUnit.Pixel)
            End Using
            Return dst
        End Function

        ''' <summary>
        ''' 回転・ビットマップ画像に関する処理を実行する。
        ''' </summary>
        Private Shared Function RotateBitmap(src As Bitmap, degrees As Integer) As Bitmap
            Dim dst As New Bitmap(src)
            Dim norm As Integer = ((degrees Mod 360) + 360) Mod 360
            Select Case norm
                Case 90 : dst.RotateFlip(RotateFlipType.Rotate90FlipNone)
                Case 180 : dst.RotateFlip(RotateFlipType.Rotate180FlipNone)
                Case 270 : dst.RotateFlip(RotateFlipType.Rotate270FlipNone)
            End Select
            Return dst
        End Function

        ''' <summary>
        ''' Inverted・Contrast・ビットマップ画像について新規に生成する。
        ''' </summary>
        Private Shared Function CreateInvertedContrastBitmap(src As Bitmap) As Bitmap
            Dim dst As New Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.DrawImage(src, 0, 0, src.Width, src.Height)
            End Using
            Dim rect As New Rectangle(0, 0, dst.Width, dst.Height)
            Dim bd As BitmapData = dst.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb)
            Try
                Dim totalBytes As Integer = bd.Stride * dst.Height
                Dim buf(totalBytes - 1) As Byte
                Marshal.Copy(bd.Scan0, buf, 0, totalBytes)
                For y As Integer = 0 To dst.Height - 1
                    Dim rowOff As Integer = y * bd.Stride
                    For x As Integer = 0 To dst.Width - 1
                        Dim idx As Integer = rowOff + x * 3
                        Dim l As Integer = (buf(idx + 2) * 77 + buf(idx + 1) * 150 + buf(idx) * 29) >> 8
                        Dim inv As Integer = 255 - l
                        ' コントラスト強調 (1.35倍)
                        Dim boosted As Integer = CInt(Math.Round((inv - 128) * 1.35 + 128))
                        Dim v As Byte = CByte(Math.Max(0, Math.Min(255, boosted)))
                        buf(idx) = v
                        buf(idx + 1) = v
                        buf(idx + 2) = v
                    Next
                Next
                Marshal.Copy(buf, 0, bd.Scan0, totalBytes)
            Finally
                dst.UnlockBits(bd)
            End Try
            Return dst
        End Function

        ''' <summary>
        ''' Contrast・Stretch・ビットマップ画像について新規に生成する。
        ''' </summary>
        Private Shared Function CreateContrastStretchBitmap(src As Bitmap) As Bitmap
            Dim dst As New Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.DrawImage(src, 0, 0, src.Width, src.Height)
            End Using
            Dim rect As New Rectangle(0, 0, dst.Width, dst.Height)
            Dim bd As BitmapData = dst.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb)
            Try
                Dim totalBytes As Integer = bd.Stride * dst.Height
                Dim buf(totalBytes - 1) As Byte
                Marshal.Copy(bd.Scan0, buf, 0, totalBytes)
                Dim hist(255) As Integer
                Dim pxCount As Integer = dst.Width * dst.Height
                For y As Integer = 0 To dst.Height - 1
                    Dim rowOff As Integer = y * bd.Stride
                    For x As Integer = 0 To dst.Width - 1
                        Dim idx As Integer = rowOff + x * 3
                        Dim l As Integer = (buf(idx + 2) * 77 + buf(idx + 1) * 150 + buf(idx) * 29) >> 8
                        hist(l) += 1
                    Next
                Next

                ' 上下2%クリップでヒストグラムストレッチ
                Dim lowCut As Integer = CInt(pxCount * 0.02)
                Dim highCut As Integer = CInt(pxCount * 0.98)
                Dim acc As Integer = 0
                Dim minL As Integer = 0
                Dim maxL As Integer = 255
                For i As Integer = 0 To 255
                    acc += hist(i)
                    If acc >= lowCut Then
                        minL = i
                        Exit For
                    End If
                Next
                acc = 0
                For i As Integer = 0 To 255
                    acc += hist(i)
                    If acc >= highCut Then
                        maxL = i
                        Exit For
                    End If
                Next
                Dim span As Integer = Math.Max(1, maxL - minL)

                For y As Integer = 0 To dst.Height - 1
                    Dim rowOff As Integer = y * bd.Stride
                    For x As Integer = 0 To dst.Width - 1
                        Dim idx As Integer = rowOff + x * 3
                        Dim l As Integer = (buf(idx + 2) * 77 + buf(idx + 1) * 150 + buf(idx) * 29) >> 8
                        Dim stretched As Integer = ((l - minL) * 255) \ span
                        Dim v As Byte = CByte(Math.Max(0, Math.Min(255, stretched)))
                        buf(idx) = v
                        buf(idx + 1) = v
                        buf(idx + 2) = v
                    Next
                Next
                Marshal.Copy(buf, 0, bd.Scan0, totalBytes)
            Finally
                dst.UnlockBits(bd)
            End Try
            Return dst
        End Function

        ''' <summary>
        ''' Threshold・ビットマップ画像について新規に生成する。
        ''' </summary>
        Private Shared Function CreateThresholdBitmap(src As Bitmap, invert As Boolean) As Bitmap
            Dim dst As New Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb)
            Using g As Graphics = Graphics.FromImage(dst)
                g.DrawImage(src, 0, 0, src.Width, src.Height)
            End Using
            Dim rect As New Rectangle(0, 0, dst.Width, dst.Height)
            Dim bd As BitmapData = dst.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb)
            Try
                Dim totalBytes As Integer = bd.Stride * dst.Height
                Dim buf(totalBytes - 1) As Byte
                Marshal.Copy(bd.Scan0, buf, 0, totalBytes)

                ' 大津の二値化 (Otsu) 閾値を算出
                Dim hist(255) As Integer
                Dim totalPx As Integer = dst.Width * dst.Height
                For y As Integer = 0 To dst.Height - 1
                    Dim rowOff As Integer = y * bd.Stride
                    For x As Integer = 0 To dst.Width - 1
                        Dim idx As Integer = rowOff + x * 3
                        Dim l As Integer = (buf(idx + 2) * 77 + buf(idx + 1) * 150 + buf(idx) * 29) >> 8
                        If invert Then l = 255 - l
                        hist(l) += 1
                    Next
                Next

                Dim sumAll As Double = 0
                For t As Integer = 0 To 255
                    sumAll += t * CDbl(hist(t))
                Next
                Dim sumB As Double = 0
                Dim wB As Integer = 0
                Dim maxVar As Double = -1
                Dim threshold As Integer = 128
                For t As Integer = 0 To 255
                    wB += hist(t)
                    If wB = 0 Then Continue For
                    Dim wF As Integer = totalPx - wB
                    If wF = 0 Then Exit For
                    sumB += t * CDbl(hist(t))
                    Dim mB As Double = sumB / wB
                    Dim mF As Double = (sumAll - sumB) / wF
                    Dim varBetween As Double = CDbl(wB) * CDbl(wF) * (mB - mF) * (mB - mF)
                    If varBetween > maxVar Then
                        maxVar = varBetween
                        threshold = t
                    End If
                Next

                For y As Integer = 0 To dst.Height - 1
                    Dim rowOff As Integer = y * bd.Stride
                    For x As Integer = 0 To dst.Width - 1
                        Dim idx As Integer = rowOff + x * 3
                        Dim l As Integer = (buf(idx + 2) * 77 + buf(idx + 1) * 150 + buf(idx) * 29) >> 8
                        If invert Then l = 255 - l
                        Dim v As Byte = If(l >= threshold, CByte(255), CByte(0))
                        buf(idx) = v
                        buf(idx + 1) = v
                        buf(idx + 2) = v
                    Next
                Next
                Marshal.Copy(buf, 0, bd.Scan0, totalBytes)
            Finally
                dst.UnlockBits(bd)
            End Try
            Return dst
        End Function

    End Class

End Namespace
