Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoExifToolService.vb
'   ExifTool（exiftool.exe）の自動検出・疎通テスト・バッチ JSON 読み取り・Canon MakerNotes 正規化・ファイル名日付抽出を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' ExifTool（exiftool.exe）と連携し、標準 EXIF および Canon MakerNotes（Fv・ドライブモード・WB補正値・ピクチャースタイル・ストロボ調光補正等）＋全タグ JSON を高速バッチ取得するサービス。
    ''' </summary>
    Public NotInheritable Class PhotoExifToolService
        Private Sub New()
        End Sub

        Public Const ExifToolDownloadUrl As String = "https://exiftool.org/"

        Private Shared ReadOnly _dateDelimRegex As New Regex("(?<!\d)((?:199\d|20\d{2}))[-._/年](\d{1,2})[-._/月](\d{1,2})(?!\d)", RegexOptions.Compiled)
        Private Shared ReadOnly _dateCompactRegex As New Regex("(?<!\d)((?:199\d|20\d{2}))(\d{2})(\d{2})(?!\d)", RegexOptions.Compiled)
        Private Shared ReadOnly _numExtractRegex As New Regex("[+-]?\d+(?:\.\d+)?", RegexOptions.Compiled)
        Private Shared ReadOnly _fractionRegex As New Regex("^\s*([+-]?\d+(?:\.\d+)?)\s*/\s*(\d+(?:\.\d+)?)\s*$", RegexOptions.Compiled)

        ''' <summary>
        ''' 指定パス・アプリ同梱・環境変数 PATH・一般的な導入先から exiftool.exe を自動検出する。
        ''' </summary>
        Public Shared Function ResolveExifToolExePath(configuredPath As String) As String
            Dim cleaned As String = If(configuredPath, "").Trim().Trim(""""c)
            If Not String.IsNullOrWhiteSpace(cleaned) Then
                If File.Exists(cleaned) Then Return cleaned
                If Directory.Exists(cleaned) Then
                    Dim inDir1 As String = Path.Combine(cleaned, "exiftool.exe")
                    If File.Exists(inDir1) Then Return inDir1
                    Dim inDir2 As String = Path.Combine(cleaned, "exiftool(-k).exe")
                    If File.Exists(inDir2) Then Return inDir2
                End If
            End If

            Dim candidates As New List(Of String)()
            Try
                Dim baseDir As String = AppDomain.CurrentDomain.BaseDirectory
                If Not String.IsNullOrWhiteSpace(baseDir) Then
                    candidates.Add(Path.Combine(baseDir, "tools", "exiftool.exe"))
                    candidates.Add(Path.Combine(baseDir, "exiftool", "exiftool.exe"))
                    candidates.Add(Path.Combine(baseDir, "exiftool.exe"))
                    candidates.Add(Path.Combine(baseDir, "tools", "exiftool(-k).exe"))
                End If
            Catch
            End Try

            Try
                Dim pathEnv As String = If(Environment.GetEnvironmentVariable("PATH"), "")
                For Each dirEntry In pathEnv.Split(New Char() {";"c}, StringSplitOptions.RemoveEmptyEntries)
                    Dim d As String = dirEntry.Trim().Trim(""""c)
                    If String.IsNullOrWhiteSpace(d) Then Continue For
                    candidates.Add(Path.Combine(d, "exiftool.exe"))
                    candidates.Add(Path.Combine(d, "exiftool(-k).exe"))
                Next
            Catch
            End Try

            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            Dim userProf As String = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            Dim progFiles As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)

            candidates.Add("C:\exiftool\exiftool.exe")
            candidates.Add("C:\Tools\exiftool\exiftool.exe")
            candidates.Add("D:\Tools\exiftool\exiftool.exe")
            If Not String.IsNullOrWhiteSpace(progFiles) Then
                candidates.Add(Path.Combine(progFiles, "ExifTool", "exiftool.exe"))
                candidates.Add(Path.Combine(progFiles, "exiftool", "exiftool.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(localApp) Then
                candidates.Add(Path.Combine(localApp, "Microsoft", "WinGet", "Links", "exiftool.exe"))
                candidates.Add(Path.Combine(localApp, "exiftool", "exiftool.exe"))
                candidates.Add(Path.Combine(localApp, "Programs", "exiftool", "exiftool.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(userProf) Then
                candidates.Add(Path.Combine(userProf, "scoop", "shims", "exiftool.exe"))
                candidates.Add(Path.Combine(userProf, "exiftool", "exiftool.exe"))
            End If
            candidates.Add("C:\ProgramData\chocolatey\bin\exiftool.exe")

            For Each c In candidates
                Try
                    If Not String.IsNullOrWhiteSpace(c) AndAlso File.Exists(c) Then
                        Return c
                    End If
                Catch
                End Try
            Next

            ' WinGet Packages 配下を探索
            If Not String.IsNullOrWhiteSpace(localApp) Then
                Try
                    Dim wingetPkgs As String = Path.Combine(localApp, "Microsoft", "WinGet", "Packages")
                    If Directory.Exists(wingetPkgs) Then
                        For Each pkgDir In Directory.GetDirectories(wingetPkgs, "*ExifTool*")
                            For Each found In Directory.GetFiles(pkgDir, "exiftool*.exe", SearchOption.AllDirectories)
                                If String.Equals(Path.GetFileName(found), "exiftool.exe", StringComparison.OrdinalIgnoreCase) Then
                                    Return found
                                End If
                            Next
                        Next
                    End If
                Catch
                End Try
            End If

            Return ""
        End Function

        ''' <summary>
        ''' ファイル名に「(-k)」を含む終了待ち付き ExifTool かどうかを判定する。
        ''' </summary>
        Public Shared Function IsPauseKVariantPath(exePath As String) As Boolean
            If String.IsNullOrWhiteSpace(exePath) Then Return False
            Dim name As String = Path.GetFileName(exePath)
            Return name.IndexOf("(-k)", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>
        ''' ExifTool の動作・バージョン確認テストを非同期実行する。
        ''' </summary>
        Public Shared Async Function TestExifToolAsync(configuredPath As String, Optional ct As CancellationToken = Nothing) As Task(Of ExifToolTestResult)
            Dim res As New ExifToolTestResult()
            Dim exe As String = ResolveExifToolExePath(configuredPath)
            If String.IsNullOrWhiteSpace(exe) Then
                res.Success = False
                res.Message = "exiftool.exe が見つかりません。ExifTool 公式サイトから Windows 版をダウンロードし、exiftool(-k).exe を exiftool.exe にリネームして指定してください。"
                Return res
            End If

            res.ResolvedExePath = exe
            res.IsPauseKVariant = IsPauseKVariantPath(exe)

            Try
                Dim procResult = Await RunExifToolProcessAsync(exe, "-ver", 15000, ct)
                If procResult.TimedOut Then
                    res.Success = False
                    res.Message = "ExifTool の応答がタイムアウトしました。ファイル名が exiftool(-k).exe の場合は exiftool.exe へリネームしてから再試行してください。"
                    Return res
                End If
                Dim ver As String = If(procResult.StdOut, "").Trim().Split(New Char() {ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                If procResult.ExitCode = 0 AndAlso Not String.IsNullOrWhiteSpace(ver) Then
                    res.Success = True
                    res.VersionText = ver.Trim()
                    If res.IsPauseKVariant Then
                        res.Message = String.Format("ExifTool v{0} を検出しました（警告: ファイル名が exiftool(-k).exe のため、安定動作のため exiftool.exe へリネームすることを推奨します）。", res.VersionText)
                    Else
                        res.Message = String.Format("ExifTool v{0} の正常動作を確認しました。", res.VersionText)
                    End If
                Else
                    res.Success = False
                    Dim errText As String = If(procResult.StdErr, "").Trim()
                    res.Message = String.Format("ExifTool の実行に失敗しました（終了コード: {0}）。{1}", procResult.ExitCode, errText)
                End If
            Catch ex As OperationCanceledException
                res.Success = False
                res.Message = "接続テストがキャンセルされました。"
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifToolService", ex, "TestExifToolAsync")
                res.Success = False
                res.Message = "ExifTool テスト中にエラーが発生しました: " & ex.Message
            End Try
            Return res
        End Function

        ''' <summary>
        ''' 複数ファイルに対して ExifTool を UTF-8 引数ファイル（-@）経由で一括実行し、PhotoExifRecord リストを返す。
        ''' </summary>
        Public Shared Async Function ReadBatchAsync(
            filePaths As IList(Of String),
            cfg As AppConfig,
            Optional sourceKindResolver As Func(Of String, String) = Nothing,
            Optional logCallback As Action(Of String) = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of List(Of PhotoExifRecord))

            Dim results As New List(Of PhotoExifRecord)()
            If filePaths Is Nothing OrElse filePaths.Count = 0 Then Return results

            Dim exe As String = ResolveExifToolExePath(If(cfg IsNot Nothing, cfg.ExifToolExePath, ""))
            If String.IsNullOrWhiteSpace(exe) Then
                Throw New FileNotFoundException("exiftool.exe が見つかりません。設定画面「撮影データ分析」タブでパスを確認してください。")
            End If

            Dim validFiles As New List(Of String)()
            For Each p In filePaths
                If Not String.IsNullOrWhiteSpace(p) AndAlso File.Exists(p) Then
                    validFiles.Add(Path.GetFullPath(p))
                End If
            Next
            If validFiles.Count = 0 Then Return results

            Dim tempArgFile As String = Path.Combine(Path.GetTempPath(), "pt_exiftool_" & Guid.NewGuid().ToString("N") & ".txt")
            Try
                Dim argSb As New StringBuilder()
                argSb.AppendLine("-charset")
                argSb.AppendLine("filename=UTF8")
                argSb.AppendLine("-json")
                argSb.AppendLine("-G1")
                argSb.AppendLine("-a")
                argSb.AppendLine("-s")
                argSb.AppendLine("-q")
                argSb.AppendLine("-q")
                For Each f In validFiles
                    argSb.AppendLine(f)
                Next
                ' UTF-8 (BOM なし) で引数ファイルを作成（BOM があると ExifTool が1行目オプションを誤認するため）
                File.WriteAllText(tempArgFile, argSb.ToString(), New UTF8Encoding(False))

                Dim args As String = "-@ """ & tempArgFile & """"
                Dim timeoutMs As Integer = Math.Max(45000, validFiles.Count * 1500)
                Dim procRes = Await RunExifToolProcessAsync(exe, args, timeoutMs, ct)
                If procRes.TimedOut Then
                    If logCallback IsNot Nothing Then logCallback("[WARN] ExifTool バッチ応答がタイムアウトしました。")
                    Return results
                End If

                Dim jsonText As String = If(procRes.StdOut, "").Trim()
                If String.IsNullOrWhiteSpace(jsonText) Then
                    If Not String.IsNullOrWhiteSpace(procRes.StdErr) AndAlso logCallback IsNot Nothing Then
                        logCallback("[WARN] ExifTool 出力が空でした: " & procRes.StdErr.Trim())
                    End If
                    Return results
                End If

                ' 先頭の '[' から末尾の ']' までを安全に抽出
                Dim startIdx As Integer = jsonText.IndexOf("["c)
                Dim endIdx As Integer = jsonText.LastIndexOf("]"c)
                If startIdx < 0 OrElse endIdx <= startIdx Then
                    Return results
                End If
                jsonText = jsonText.Substring(startIdx, endIdx - startIdx + 1)

                Dim nowIso As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                Using doc As JsonDocument = JsonDocument.Parse(jsonText)
                    If doc.RootElement.ValueKind <> JsonValueKind.Array Then Return results
                    For Each elem As JsonElement In doc.RootElement.EnumerateArray()
                        If ct.IsCancellationRequested Then Exit For
                        If elem.ValueKind <> JsonValueKind.Object Then Continue For
                        Dim rec As PhotoExifRecord = ParseJsonObjectToRecord(elem, sourceKindResolver, nowIso)
                        If rec IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.FilePath) Then
                            results.Add(rec)
                        End If
                    Next
                End Using
            Catch ex As OperationCanceledException
                Throw
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifToolService", ex, "ReadBatchAsync")
                If logCallback IsNot Nothing Then logCallback("[ERROR] ExifTool 読取失敗: " & ex.Message)
            Finally
                Try
                    If File.Exists(tempArgFile) Then File.Delete(tempArgFile)
                Catch
                End Try
            End Try

            Return results
        End Function

        ''' <summary>
        ''' ExifTool の1ファイル分 JSON オブジェクトを PhotoExifRecord へ変換する。
        ''' </summary>
        Public Shared Function ParseJsonObjectToRecord(elem As JsonElement, sourceKindResolver As Func(Of String, String), scannedAtIso As String) As PhotoExifRecord
            Dim tagsByFullKey As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim tagsByShortKey As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

            For Each prop As JsonProperty In elem.EnumerateObject()
                Dim valStr As String = JsonElementToDisplayString(prop.Value)
                If valStr Is Nothing Then Continue For
                tagsByFullKey(prop.Name) = valStr
                Dim colonIdx As Integer = prop.Name.IndexOf(":"c)
                Dim shortKey As String = If(colonIdx >= 0 AndAlso colonIdx < prop.Name.Length - 1, prop.Name.Substring(colonIdx + 1), prop.Name)
                If Not tagsByShortKey.ContainsKey(shortKey) OrElse String.IsNullOrWhiteSpace(tagsByShortKey(shortKey)) Then
                    tagsByShortKey(shortKey) = valStr
                End If
            Next

            Dim srcFile As String = PickTag(tagsByFullKey, tagsByShortKey, {"SourceFile"})
            If String.IsNullOrWhiteSpace(srcFile) Then Return Nothing
            Dim normFilePath As String = srcFile.Replace("/"c, "\"c)
            Try
                normFilePath = Path.GetFullPath(normFilePath)
            Catch
            End Try

            Dim folderPath As String = ""
            Dim fileName As String = ""
            Dim fileStem As String = ""
            Dim fileExt As String = ""
            Dim fileSize As Long = 0
            Dim fileMtimeUtc As String = ""
            Try
                folderPath = ConfigService.NormalizeDirPath(Path.GetDirectoryName(normFilePath))
                fileName = Path.GetFileName(normFilePath)
                fileStem = Path.GetFileNameWithoutExtension(normFilePath)
                fileExt = Path.GetExtension(normFilePath).ToUpperInvariant()
                If File.Exists(normFilePath) Then
                    Dim fi As New FileInfo(normFilePath)
                    fileSize = fi.Length
                    fileMtimeUtc = fi.LastWriteTimeUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
                End If
            Catch
            End Try

            Dim rec As New PhotoExifRecord() With {
                .FilePath = normFilePath,
                .FolderPath = folderPath,
                .SourceKind = If(sourceKindResolver IsNot Nothing, If(sourceKindResolver(normFilePath), ""), ""),
                .FileName = fileName,
                .FileStem = fileStem,
                .FileExt = fileExt,
                .FileSize = fileSize,
                .FileMtimeUtc = fileMtimeUtc,
                .RawTagsJson = elem.GetRawText(),
                .ScannedAt = scannedAtIso
            }

            ' 日付（ファイル名抽出 → EXIF 撮影日時 → フォルダ名日付フォールバック）
            rec.FileNameDate = ExtractDateFromFileName(fileName)
            Dim rawTakenAt As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:DateTimeOriginal", "DateTimeOriginal", "CreateDate", "SubSecDateTimeOriginal"})
            rec.TakenAt = NormalizeExifDateTime(rawTakenAt)
            Dim exifDateOnly As String = If(rec.TakenAt.Length >= 10, rec.TakenAt.Substring(0, 10), "")
            Dim folderDateOnly As String = ExtractDateFromPathHierarchy(folderPath)
            If Not String.IsNullOrWhiteSpace(exifDateOnly) Then
                rec.ShootDate = exifDateOnly
            ElseIf Not String.IsNullOrWhiteSpace(rec.FileNameDate) Then
                rec.ShootDate = rec.FileNameDate
            Else
                rec.ShootDate = folderDateOnly
            End If

            ' 機材・レンズ・焦点距離
            rec.CameraMake = PickTag(tagsByFullKey, tagsByShortKey, {"IFD0:Make", "Make"})
            rec.CameraModel = PickTag(tagsByFullKey, tagsByShortKey, {"IFD0:Model", "Model", "Canon:CanonModelID"})
            rec.LensModel = PickTag(tagsByFullKey, tagsByShortKey, {"Composite:LensID", "Canon:LensType", "ExifIFD:LensModel", "LensModel", "LensID", "Lens"})
            rec.FocalLengthMm = TryParseFirstNumber(PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:FocalLength", "FocalLength"}))
            rec.FocalLength35mm = TryParseFirstNumber(PickTag(tagsByFullKey, tagsByShortKey, {"Composite:FocalLength35efl", "ExifIFD:FocalLengthIn35mmFormat", "FocalLengthIn35mmFormat"}))

            ' 絞り（F値）
            Dim rawF As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:FNumber", "Composite:Aperture", "FNumber", "Aperture", "Canon:TargetAperture"})
            rec.FNumber = TryParseFirstNumber(rawF)
            If rec.FNumber.HasValue AndAlso rec.FNumber.Value > 0 Then
                rec.FNumberText = "F" & rec.FNumber.Value.ToString("0.#", CultureInfo.InvariantCulture)
            Else
                rec.FNumberText = ""
            End If

            ' シャッタースピード
            Dim rawSs As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:ExposureTime", "Composite:ShutterSpeed", "ExposureTime", "ShutterSpeed", "ShutterSpeedValue"})
            rec.ShutterSpeedSec = ParseShutterSpeedSeconds(rawSs)
            rec.ShutterSpeedText = NormalizeShutterSpeedText(rawSs, rec.ShutterSpeedSec)

            ' ISO感度
            Dim rawIso As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:ISO", "ISO", "Canon:CameraISO", "Canon:BaseISO"})
            Dim isoD As Double? = TryParseFirstNumber(rawIso)
            If isoD.HasValue AndAlso isoD.Value > 0 AndAlso isoD.Value <= 10000000 Then
                rec.Iso = CInt(Math.Round(isoD.Value))
            End If

            ' 露出補正量
            Dim rawEv As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:ExposureCompensation", "ExposureCompensation", "ExposureBiasValue"})
            rec.ExposureComp = NormalizeExposureCompText(rawEv)

            ' 測光モード
            rec.MeteringMode = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:MeteringMode", "ExifIFD:MeteringMode", "MeteringMode"})

            ' 撮影モード（Canon MakerNotes の Fv 等を最優先で正規化）
            Dim rawCanonExpMode As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:CanonExposureMode", "CanonExposureMode"})
            Dim rawExpProg As String = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:ExposureProgram", "ExposureProgram"})
            Dim rawShootMode As String = PickTag(tagsByFullKey, tagsByShortKey, {"Composite:ShootingMode", "ShootingMode"})
            rec.ShootingMode = NormalizeShootingMode(rawCanonExpMode, rawExpProg, rawShootMode)

            ' ドライブモード（Canon ContinuousDrive 優先）
            rec.DriveMode = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:ContinuousDrive", "ContinuousDrive", "Canon:DriveMode", "DriveMode", "ReleaseMode"})

            ' ホワイトバランス＆色温度＆WB補正値（AB / GM）
            rec.WhiteBalance = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:WhiteBalance", "WhiteBalance", "ExifIFD:WhiteBalance"})
            Dim rawKelv As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:ColorTemperature", "ColorTemperature", "ColorTempMeasured", "ColorTempAsShot"})
            Dim kelvD As Double? = TryParseFirstNumber(rawKelv)
            If kelvD.HasValue AndAlso kelvD.Value >= 1000 AndAlso kelvD.Value <= 25000 Then
                rec.WbColorTemp = CInt(Math.Round(kelvD.Value))
            End If

            Dim rawWbAb As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:WBShiftAB", "WBShiftAB", "WBShiftAB_GM"})
            Dim rawWbGm As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:WBShiftGM", "WBShiftGM"})
            Dim abVal As Integer? = TryParseSignedInt(rawWbAb)
            Dim gmVal As Integer? = TryParseSignedInt(rawWbGm)
            ' WBShiftAB_GM のように "2 -1" 形式で入っている場合にも対応
            If (Not abVal.HasValue OrElse Not gmVal.HasValue) AndAlso Not String.IsNullOrWhiteSpace(rawWbAb) Then
                Dim ms As MatchCollection = _numExtractRegex.Matches(rawWbAb)
                If ms.Count >= 2 Then
                    Dim aTmp As Integer
                    Dim gTmp As Integer
                    If Integer.TryParse(ms(0).Value, aTmp) Then abVal = aTmp
                    If Integer.TryParse(ms(1).Value, gTmp) Then gmVal = gTmp
                End If
            End If
            rec.WbShiftAb = abVal
            rec.WbShiftGm = gmVal
            rec.WbShiftText = FormatWbShiftText(abVal, gmVal)

            ' ピクチャースタイル
            rec.PictureStyle = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:PictureStyle", "PictureStyle", "Canon:PictureStylePC", "PictureControlName", "CreativeStyle", "FilmMode"})

            ' ストロボ発光・モード・調光補正
            rec.FlashMode = PickTag(tagsByFullKey, tagsByShortKey, {"ExifIFD:Flash", "Flash", "Canon:CanonFlashMode", "CanonFlashMode"})
            Dim rawFlashActivity As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:FlashActivity", "FlashActivity", "Canon:FlashBits"})
            rec.FlashFired = EvaluateFlashFired(rec.FlashMode, rawFlashActivity)

            Dim rawFec As String = PickTag(tagsByFullKey, tagsByShortKey, {"Canon:FlashExposureComp", "FlashExposureComp", "FlashExposureCompensation", "Canon:ExternalFlashExposureComp"})
            rec.FlashExposureComp = NormalizeExposureCompText(rawFec)

            Return rec
        End Function

        ''' <summary>
        ''' ファイル名文字列から撮影日（YYYY-MM-DD）を抽出する。
        ''' </summary>
        Public Shared Function ExtractDateFromFileName(fileName As String) As String
            If String.IsNullOrWhiteSpace(fileName) Then Return ""
            Dim stem As String = Path.GetFileNameWithoutExtension(fileName)
            If String.IsNullOrWhiteSpace(stem) Then Return ""

            Dim m1 As Match = _dateDelimRegex.Match(stem)
            If m1.Success Then
                Dim dt As DateTime? = TryBuildDate(m1.Groups(1).Value, m1.Groups(2).Value, m1.Groups(3).Value)
                If dt.HasValue Then Return dt.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            End If

            Dim m2 As Match = _dateCompactRegex.Match(stem)
            If m2.Success Then
                Dim dt As DateTime? = TryBuildDate(m2.Groups(1).Value, m2.Groups(2).Value, m2.Groups(3).Value)
                If dt.HasValue Then Return dt.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            End If

            Return ""
        End Function

        Private Shared Function ExtractDateFromPathHierarchy(folderPath As String) As String
            If String.IsNullOrWhiteSpace(folderPath) Then Return ""
            Try
                Dim cur As New DirectoryInfo(folderPath)
                For depth As Integer = 0 To 4
                    If cur Is Nothing Then Exit For
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(cur.Name)
                    If dt.HasValue Then Return dt.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    cur = cur.Parent
                Next
            Catch
            End Try
            Return ""
        End Function

        Private Shared Function TryBuildDate(yStr As String, mStr As String, dStr As String) As DateTime?
            Dim y As Integer, m As Integer, d As Integer
            If Integer.TryParse(yStr, y) AndAlso Integer.TryParse(mStr, m) AndAlso Integer.TryParse(dStr, d) Then
                If y >= 1995 AndAlso y <= 2100 AndAlso m >= 1 AndAlso m <= 12 AndAlso d >= 1 AndAlso d <= 31 Then
                    Try
                        Return New DateTime(y, m, d)
                    Catch
                    End Try
                End If
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Canon MakerNotes の撮影モードと標準 ExposureProgram を分かりやすい撮影モード表記（M / Av / Tv / P / Fv / Bulb 等）へ正規化する。
        ''' </summary>
        Public Shared Function NormalizeShootingMode(rawCanonMode As String, rawExposureProgram As String, rawShootingMode As String) As String
            Dim candidates As String() = {rawCanonMode, rawShootingMode, rawExposureProgram}
            For Each raw In candidates
                Dim s As String = If(raw, "").Trim()
                If String.IsNullOrWhiteSpace(s) Then Continue For
                Dim lower As String = s.ToLowerInvariant()
                If lower.Contains("flexible") OrElse lower = "fv" Then Return "Fv"
                If lower.Contains("bulb") Then Return "Bulb"
                If lower.Contains("aperture-priority") OrElse lower.Contains("aperture priority") OrElse lower = "av" Then Return "Av"
                If lower.Contains("shutter speed priority") OrElse lower.Contains("shutter-priority") OrElse lower.Contains("shutter priority") OrElse lower = "tv" Then Return "Tv"
                If lower = "manual" OrElse lower = "m" Then Return "M"
                If lower.Contains("program ae") OrElse lower = "program" OrElse lower = "p" Then Return "P"
                If lower.Contains("custom") Then Return s
                If lower.Contains("easy") OrElse lower.Contains("auto") Then Return "Auto"
                If lower <> "not defined" AndAlso lower <> "unknown" Then Return s
            Next
            Return ""
        End Function

        ''' <summary>
        ''' WB補正値（AB / GM）を「A2 / G1」「B1 / M2」「補正なし (0/0)」等の見やすい文字列へ整形する。
        ''' </summary>
        Public Shared Function FormatWbShiftText(ab As Integer?, gm As Integer?) As String
            If Not ab.HasValue AndAlso Not gm.HasValue Then Return ""
            Dim aVal As Integer = If(ab.HasValue, ab.Value, 0)
            Dim gVal As Integer = If(gm.HasValue, gm.Value, 0)
            If aVal = 0 AndAlso gVal = 0 Then Return "0 / 0 (補正なし)"
            ' Canon ExifTool の WBShiftAB は正が Amber(A) / 負が Blue(B) のため符号を標準Canon準拠で表現
            Dim abPart As String = If(aVal > 0, "A" & aVal.ToString(CultureInfo.InvariantCulture), If(aVal < 0, "B" & Math.Abs(aVal).ToString(CultureInfo.InvariantCulture), "0"))
            Dim gmPart As String = If(gVal > 0, "G" & gVal.ToString(CultureInfo.InvariantCulture), If(gVal < 0, "M" & Math.Abs(gVal).ToString(CultureInfo.InvariantCulture), "0"))
            Return abPart & " / " & gmPart
        End Function

        ''' <summary>
        ''' シャッタースピード文字列（例: "1/250", "0.5", "2"）を秒数（Double）へ変換する。
        ''' </summary>
        Public Shared Function ParseShutterSpeedSeconds(rawText As String) As Double?
            If String.IsNullOrWhiteSpace(rawText) Then Return Nothing
            Dim s As String = rawText.Trim().Replace("sec", "").Replace("s", "").Trim()
            Dim fm As Match = _fractionRegex.Match(s)
            If fm.Success Then
                Dim num As Double, den As Double
                If Double.TryParse(fm.Groups(1).Value, NumberStyles.Float, CultureInfo.InvariantCulture, num) AndAlso
                   Double.TryParse(fm.Groups(2).Value, NumberStyles.Float, CultureInfo.InvariantCulture, den) AndAlso
                   den > 0 Then
                    Return num / den
                End If
            End If
            Dim d As Double
            If Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, d) AndAlso d > 0 Then
                Return d
            End If
            Return Nothing
        End Function

        Private Shared Function NormalizeShutterSpeedText(rawText As String, sec As Double?) As String
            Dim s As String = If(rawText, "").Trim()
            If Not String.IsNullOrWhiteSpace(s) Then
                If s.Contains("/") Then Return s
                If sec.HasValue AndAlso sec.Value > 0 Then
                    If sec.Value >= 0.5 Then
                        Return sec.Value.ToString("0.##", CultureInfo.InvariantCulture) & "s"
                    End If
                    Dim inv As Integer = CInt(Math.Round(1.0 / sec.Value))
                    If inv >= 2 Then Return "1/" & inv.ToString(CultureInfo.InvariantCulture)
                End If
                Return s
            End If
            Return ""
        End Function

        Private Shared Function NormalizeExposureCompText(rawText As String) As String
            Dim s As String = If(rawText, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return ""
            If s = "0" OrElse s = "0.0" OrElse s = "+0" OrElse s = "-0" OrElse s = "0 EV" Then Return "0"
            Return s
        End Function

        Private Shared Function EvaluateFlashFired(flashMode As String, flashActivity As String) As Integer?
            Dim fm As String = If(flashMode, "").Trim().ToLowerInvariant()
            If Not String.IsNullOrWhiteSpace(fm) Then
                If fm.Contains("did not fire") OrElse fm.Contains("no flash") OrElse fm = "off" Then Return 0
                If fm.Contains("fired") Then Return 1
            End If
            Dim fa As String = If(flashActivity, "").Trim().ToLowerInvariant()
            If Not String.IsNullOrWhiteSpace(fa) Then
                Dim n As Integer
                If Integer.TryParse(fa, n) Then
                    Return If(n > 0, 1, 0)
                End If
                If fa.Contains("did not fire") OrElse fa = "none" OrElse fa = "off" Then Return 0
                If fa.Contains("fired") OrElse fa.Contains("e-ttl") OrElse fa.Contains("external") Then Return 1
            End If
            Return Nothing
        End Function

        Private Shared Function NormalizeExifDateTime(rawText As String) As String
            Dim s As String = If(rawText, "").Trim()
            If String.IsNullOrWhiteSpace(s) OrElse s.StartsWith("0000") Then Return ""
            ' 例: "2026:04:12 14:22:10" or "2026:04:12 14:22:10+09:00"
            Dim m As Match = Regex.Match(s, "^(\d{4})[:\-/](\d{2})[:\-/](\d{2})(?:[ T](\d{2}):(\d{2}):(\d{2}))?")
            If m.Success Then
                Dim dPart As String = String.Format("{0}-{1}-{2}", m.Groups(1).Value, m.Groups(2).Value, m.Groups(3).Value)
                If m.Groups(4).Success Then
                    Return String.Format("{0} {1}:{2}:{3}", dPart, m.Groups(4).Value, m.Groups(5).Value, m.Groups(6).Value)
                End If
                Return dPart
            End If
            Return ""
        End Function

        Private Shared Function PickTag(byFull As Dictionary(Of String, String), byShort As Dictionary(Of String, String), keys As String()) As String
            For Each k In keys
                Dim v As String = Nothing
                If byFull.TryGetValue(k, v) AndAlso Not String.IsNullOrWhiteSpace(v) AndAlso v <> "-" Then
                    Return v.Trim()
                End If
                If byShort.TryGetValue(k, v) AndAlso Not String.IsNullOrWhiteSpace(v) AndAlso v <> "-" Then
                    Return v.Trim()
                End If
            Next
            Return ""
        End Function

        Private Shared Function JsonElementToDisplayString(el As JsonElement) As String
            Select Case el.ValueKind
                Case JsonValueKind.String
                    Return If(el.GetString(), "").Trim()
                Case JsonValueKind.Number
                    Return el.GetRawText()
                Case JsonValueKind.True
                    Return "True"
                Case JsonValueKind.False
                    Return "False"
                Case JsonValueKind.Array
                    Dim items As New List(Of String)()
                    For Each child In el.EnumerateArray()
                        Dim s As String = JsonElementToDisplayString(child)
                        If Not String.IsNullOrWhiteSpace(s) Then items.Add(s)
                    Next
                    Return String.Join(", ", items)
                Case Else
                    Return ""
            End Select
        End Function

        Private Shared Function TryParseFirstNumber(rawText As String) As Double?
            If String.IsNullOrWhiteSpace(rawText) Then Return Nothing
            Dim m As Match = _numExtractRegex.Match(rawText)
            If Not m.Success Then Return Nothing
            Dim d As Double
            If Double.TryParse(m.Value, NumberStyles.Float, CultureInfo.InvariantCulture, d) Then
                Return d
            End If
            Return Nothing
        End Function

        Private Shared Function TryParseSignedInt(rawText As String) As Integer?
            If String.IsNullOrWhiteSpace(rawText) Then Return Nothing
            Dim m As Match = Regex.Match(rawText.Trim(), "^[+-]?\d+$")
            If Not m.Success Then Return Nothing
            Dim n As Integer
            If Integer.TryParse(m.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, n) Then
                Return n
            End If
            Return Nothing
        End Function

        Private Class ExifToolProcResult
            Public Property ExitCode As Integer = -1
            Public Property StdOut As String = ""
            Public Property StdErr As String = ""
            Public Property TimedOut As Boolean = False
        End Class

        Private Shared Async Function RunExifToolProcessAsync(exePath As String, arguments As String, timeoutMs As Integer, ct As CancellationToken) As Task(Of ExifToolProcResult)
            Dim res As New ExifToolProcResult()
            Dim psi As New ProcessStartInfo() With {
                .FileName = exePath,
                .Arguments = arguments,
                .UseShellExecute = False,
                .CreateNoWindow = True,
                .RedirectStandardOutput = True,
                .RedirectStandardError = True,
                .RedirectStandardInput = True,
                .StandardOutputEncoding = New UTF8Encoding(False),
                .StandardErrorEncoding = New UTF8Encoding(False)
            }

            Using proc As New Process() With {.StartInfo = psi}
                proc.Start()
                ' exiftool(-k).exe の「press RETURN」待ちハングを防ぐため標準入力へ改行送信して即クローズ
                Try
                    proc.StandardInput.WriteLine()
                    proc.StandardInput.Close()
                Catch
                End Try

                Dim outTask As Task(Of String) = proc.StandardOutput.ReadToEndAsync()
                Dim errTask As Task(Of String) = proc.StandardError.ReadToEndAsync()

                Using timeoutCts As New CancellationTokenSource(timeoutMs)
                    Using linkedCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token)
                        Try
                            Await proc.WaitForExitAsync(linkedCts.Token)
                        Catch ex As OperationCanceledException
                            Try
                                If Not proc.HasExited Then proc.Kill(entireProcessTree:=True)
                            Catch
                            End Try
                            If ct.IsCancellationRequested Then Throw
                            res.TimedOut = True
                            Return res
                        End Try
                    End Using
                End Using

                res.ExitCode = proc.ExitCode
                res.StdOut = Await outTask
                res.StdErr = Await errTask
            End Using

            Return res
        End Function

    End Class

End Namespace
