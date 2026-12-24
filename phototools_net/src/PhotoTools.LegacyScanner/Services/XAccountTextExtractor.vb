Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 XAccountTextExtractor.vb
'   フォルダ名・テキストファイル・メモ等から正規表現で X（@ID / URL）・被写体名・作品キャラ候補を抽出するテキスト解析サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Services

Namespace Services

    ''' <summary>
    ''' テキスト・フォルダ名からの Xアカウント・被写体名・キャラ名抽出結果。
    ''' </summary>
    Public Class TextExtractionResult
        Public Property ExtractedHandles As List(Of String) = New List(Of String)()
        Public Property EstimatedName As String = ""
        Public Property Snippet As String = ""
    End Class

    ''' <summary>
    ''' ファイル名・フォルダ名・任意テキスト・.url/.lnk・OCR生テキストから X アカウント (@handle) を抽出するユーティリティ。
    ''' </summary>
    Public NotInheritable Class XAccountTextExtractor
        ''' <summary>
        ''' 静的ユーティリティクラス XAccountTextExtractor の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly ReservedPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "home", "explore", "notifications", "messages", "bookmarks", "lists",
            "compose", "search", "settings", "i", "intent", "share", "hashtag",
            "status", "statuses", "login", "logout", "signup", "tos", "privacy",
            "rules", "about", "help", "download", "account", "accounts", "jobs",
            "media", "photo", "video", "following", "followers", "verified_followers"
        }

        Private Shared ReadOnly TextExtensions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".txt", ".url", ".md", ".csv", ".tsv", ".json", ".xml", ".htm", ".html",
            ".ini", ".cfg", ".conf", ".log", ".rtf", ".nfo", ".memo", ".yaml", ".yml"
        }

        ' x.com/handle または twitter.com/handle
        Private Shared ReadOnly UrlRegex As New Regex(
            "(?:https?://)?(?:www\.|mobile\.)?(?:x|twitter)\.com/([A-Za-z0-9_]{1,15})(?:[/?#\s""'<>]|$)",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        ' メールアドレスを除外した @handle（直前が英数字・._-でないこと）
        Private Shared ReadOnly AtHandleRegex As New Regex(
            "(?<![A-Za-z0-9._%+\-])[@＠]([A-Za-z0-9_]{2,15})(?![A-Za-z0-9_.]|\.[A-Za-z]{2,})",
            RegexOptions.Compiled)

        ' OCRで @ とIDの間にスペースが入ったケース ("@ user_123")
        Private Shared ReadOnly OcrSpacedAtRegex As New Regex(
            "(?<![A-Za-z0-9._%+\-])[@＠]\s+([A-Za-z0-9_]{3,15})(?![A-Za-z0-9_])",
            RegexOptions.Compiled)

        ' "X: handle" / "Twitter: handle" / "ID: handle" 形式
        Private Shared ReadOnly LabeledHandleRegex As New Regex(
            "(?:^|[\s\[\(【])(?:X|Twitter|ツイッター|アカウント|ID)\s*[:：=]\s*[@＠]?([A-Za-z0-9_]{3,15})(?![A-Za-z0-9_])",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Private Shared ReadOnly PureHandleRegex As New Regex("^[A-Za-z0-9_]{1,15}$", RegexOptions.Compiled)

        ''' <summary>
        ''' 文字列・Readable・拡張子が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsTextReadableExtension(ext As String) As Boolean
            If String.IsNullOrWhiteSpace(ext) Then Return False
            Dim norm As String = ext.Trim()
            If Not norm.StartsWith(".") Then norm = "." & norm
            Return TextExtensions.Contains(norm)
        End Function

        ''' <summary>
        ''' 有効・厳格・ハンドルが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsValidStrictHandle(raw As String) As Boolean
            If String.IsNullOrWhiteSpace(raw) Then Return False
            Dim clean As String = raw.Trim().TrimStart("@"c, "＠"c)
            If Not PureHandleRegex.IsMatch(clean) Then Return False
            If ReservedPaths.Contains(clean) Then Return False
            ' 数字のみ4桁〜8桁（日付や連番など）は誤検知防止のため除外
            If clean.All(Function(c) Char.IsDigit(c)) Then Return False
            Return True
        End Function

        ''' <summary>
        ''' 厳格・ハンドルについて表記ゆれ・パス形式を正規化する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function NormalizeStrictHandle(raw As String) As String
            Dim norm As String = PhotoInfoService.NormalizeXAccount(raw)
            If String.IsNullOrWhiteSpace(norm) Then Return ""
            Dim bare As String = norm.TrimStart("@"c)
            If Not IsValidStrictHandle(bare) Then Return ""
            Return "@" & bare
        End Function

        ''' <summary>
        ''' 名称・文字列について対象から必要な情報を抽出する。
        ''' </summary>
        Public Shared Function ExtractFromNameString(nameOrPath As String) As TextExtractionResult
            Dim res As New TextExtractionResult()
            If String.IsNullOrWhiteSpace(nameOrPath) Then Return res
            Dim found As List(Of String) = ExtractHandlesFromText(nameOrPath, isOcrText:=False)
            res.ExtractedHandles.AddRange(found)

            ' "モデル名_@handle" や "モデル名 (@handle)" から名前推定
            Dim cleaned As String = nameOrPath
            For Each h In found
                cleaned = Regex.Replace(cleaned, Regex.Escape(h), " ", RegexOptions.IgnoreCase)
            Next
            cleaned = cleaned.Replace("(", " ").Replace(")", " ").Replace("（", " ").Replace("）", " ").Replace("_", " ").Trim()
            If Not String.IsNullOrWhiteSpace(cleaned) AndAlso cleaned.Length <= 40 AndAlso Not Regex.IsMatch(cleaned, "^\d{4}[\-_]?\d{2}[\-_]?\d{2}$") Then
                res.EstimatedName = cleaned
            End If
            res.Snippet = TruncateSnippet(nameOrPath, 160)
            Return res
        End Function

        ''' <summary>
        ''' ファイルについて対象から必要な情報を抽出する。
        ''' </summary>
        Public Shared Function ExtractFromFile(fullPath As String) As TextExtractionResult
            Dim res As New TextExtractionResult()
            If String.IsNullOrWhiteSpace(fullPath) OrElse Not File.Exists(fullPath) Then Return res

            Dim fileName As String = Path.GetFileNameWithoutExtension(fullPath)
            Dim ext As String = Path.GetExtension(fullPath)
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            ' 1. ファイル名自体からの抽出
            Dim nameRes As TextExtractionResult = ExtractFromNameString(fileName)
            For Each h In nameRes.ExtractedHandles
                If seen.Add(h) Then res.ExtractedHandles.Add(h)
            Next
            If Not String.IsNullOrWhiteSpace(nameRes.EstimatedName) Then
                res.EstimatedName = nameRes.EstimatedName
            End If

            ' 2. テキスト系ファイルの中身を読む（Shift-JIS / UTF-8 自動判定、最大 512KB）
            If IsTextReadableExtension(ext) Then
                Dim content As String = ReadTextWithAutoEncoding(fullPath, maxBytes:=524288)
                If Not String.IsNullOrWhiteSpace(content) Then
                    Dim bodyHandles As List(Of String) = ExtractHandlesFromText(content, isOcrText:=False)
                    For Each h In bodyHandles
                        If seen.Add(h) Then res.ExtractedHandles.Add(h)
                    Next
                    If String.IsNullOrWhiteSpace(res.EstimatedName) Then
                        res.EstimatedName = EstimateNameFromTextContent(content, res.ExtractedHandles)
                    End If
                    res.Snippet = TruncateSnippet(content, 240)
                End If
            ElseIf String.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) Then
                ' ショートカット .lnk から埋め込みURL文字列を簡易抽出
                Dim lnkText As String = ExtractPrintableAsciiFromBinary(fullPath, maxBytes:=65536)
                If Not String.IsNullOrWhiteSpace(lnkText) Then
                    For Each h In ExtractHandlesFromText(lnkText, isOcrText:=False)
                        If seen.Add(h) Then res.ExtractedHandles.Add(h)
                    Next
                    res.Snippet = TruncateSnippet(lnkText, 180)
                End If
            End If

            Return res
        End Function

        ''' <summary>
        ''' Handles・文字列について対象から必要な情報を抽出する。
        ''' </summary>
        Public Shared Function ExtractHandlesFromText(rawText As String, Optional isOcrText As Boolean = False) As List(Of String)
            Dim result As New List(Of String)()
            If String.IsNullOrWhiteSpace(rawText) Then Return result
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim text As String = rawText
            If isOcrText Then
                ' OCR誤認識の正規化（全角英数・ドット周りの空白等）
                text = NormalizeFullWidthAscii(text)
                text = Regex.Replace(text, "(?i)\bx\s*\.\s*com\s*/\s*", "x.com/")
                text = Regex.Replace(text, "(?i)\btwitter\s*\.\s*com\s*/\s*", "twitter.com/")
            End If

            ' 1. URL形式 (最優先)
            For Each m As Match In UrlRegex.Matches(text)
                AddIfValid(m.Groups(1).Value, seen, result)
            Next

            ' 2. @handle 形式
            For Each m As Match In AtHandleRegex.Matches(text)
                Dim rawCandidate As String = m.Groups(1).Value
                ' メールアドレスのドメイン部 (@gmail.com 等) を除外するため直後文字を検査
                Dim afterIdx As Integer = m.Index + m.Length
                If afterIdx < text.Length AndAlso text(afterIdx) = "."c Then
                    Continue For
                End If
                AddIfValid(rawCandidate, seen, result)
            Next

            ' 3. OCRスペース入り "@ handle" 形式
            If isOcrText Then
                For Each m As Match In OcrSpacedAtRegex.Matches(text)
                    AddIfValid(m.Groups(1).Value, seen, result)
                Next
            End If

            ' 4. ラベル付き ("X: handle", "Twitter: handle", "ID: handle")
            For Each m As Match In LabeledHandleRegex.Matches(text)
                AddIfValid(m.Groups(1).Value, seen, result)
            Next

            Return result
        End Function

        ''' <summary>
        ''' Estimate・名称・文字列・内容に関する処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function EstimateNameFromTextContent(rawText As String, extractedHandles As List(Of String)) As String
            If String.IsNullOrWhiteSpace(rawText) Then Return ""
            Dim lines As String() = rawText.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)

            ' 明示的ラベル ("【モデル名】", "名前:", "Name:") を優先
            For Each line In lines
                Dim t As String = line.Trim()
                Dim m As Match = Regex.Match(t, "^(?:【(?:モデル名|被写体|名前|レイヤー名)】|(?:モデル名|名前|レイヤー名|Name)\s*[:：=])\s*(.+)$", RegexOptions.IgnoreCase)
                If m.Success Then
                    Dim candidate As String = PhotoInfoService.CleanModelName(m.Groups(1).Value)
                    If Not String.IsNullOrWhiteSpace(candidate) AndAlso candidate.Length <= 40 Then
                        Return candidate
                    End If
                End If
            Next

            ' @handle の直前行をプロフィール表示名として推定（スマホXプロフィール画面や名刺で多いパターン）
            If extractedHandles IsNot Nothing AndAlso extractedHandles.Count > 0 Then
                Dim target As String = extractedHandles(0)
                For i As Integer = 1 To lines.Length - 1
                    If lines(i).IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                       lines(i).IndexOf(target.TrimStart("@"c), StringComparison.OrdinalIgnoreCase) >= 0 Then
                        Dim prev As String = lines(i - 1).Trim()
                        If prev.Length >= 1 AndAlso prev.Length <= 32 AndAlso
                           Not prev.StartsWith("@") AndAlso
                           Not prev.StartsWith("http", StringComparison.OrdinalIgnoreCase) AndAlso
                           Not Regex.IsMatch(prev, "^[\d:/\-\s]+$") Then
                            Return PhotoInfoService.CleanModelName(prev)
                        End If
                    End If
                Next
            End If

            Return ""
        End Function

        ''' <summary>
        ''' 文字列・自動・Encodingについてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadTextWithAutoEncoding(fullPath As String, Optional maxBytes As Integer = 524288) As String
            Try
                Dim fi As New FileInfo(fullPath)
                If Not fi.Exists OrElse fi.Length = 0 Then Return ""
                Dim toRead As Integer = CInt(Math.Min(fi.Length, CLng(maxBytes)))
                Dim buf(toRead - 1) As Byte
                Using fs As New FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Dim totalRead As Integer = 0
                    While totalRead < toRead
                        Dim n As Integer = fs.Read(buf, totalRead, toRead - totalRead)
                        If n <= 0 Then Exit While
                        totalRead += n
                    End While
                    If totalRead < toRead Then
                        Array.Resize(buf, totalRead)
                    End If
                End Using

                ' BOM判定
                If buf.Length >= 3 AndAlso buf(0) = &HEF AndAlso buf(1) = &HBB AndAlso buf(2) = &HBF Then
                    Return Encoding.UTF8.GetString(buf, 3, buf.Length - 3)
                End If
                If buf.Length >= 2 AndAlso buf(0) = &HFF AndAlso buf(1) = &HFE Then
                    Return Encoding.Unicode.GetString(buf, 2, buf.Length - 2)
                End If

                ' 厳密UTF-8で試して失敗したらShift-JIS (CP932) にフォールバック
                Try
                    Dim strictUtf8 As New UTF8Encoding(False, True)
                    Return strictUtf8.GetString(buf)
                Catch
                    Try
                        Return Encoding.GetEncoding(932).GetString(buf)
                    Catch
                        Return Encoding.UTF8.GetString(buf)
                    End Try
                End Try
            Catch
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' Printable・Ascii・Binaryについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractPrintableAsciiFromBinary(fullPath As String, maxBytes As Integer) As String
            Try
                Dim fi As New FileInfo(fullPath)
                If Not fi.Exists OrElse fi.Length = 0 Then Return ""
                Dim toRead As Integer = CInt(Math.Min(fi.Length, CLng(maxBytes)))
                Dim buf(toRead - 1) As Byte
                Using fs As New FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Dim readLen As Integer = fs.Read(buf, 0, toRead)
                    If readLen <= 0 Then Return ""
                    Dim sb As New StringBuilder()
                    For i As Integer = 0 To readLen - 1
                        Dim b As Byte = buf(i)
                        If b >= 32 AndAlso b <= 126 Then
                            sb.Append(ChrW(b))
                        Else
                            sb.Append(" "c)
                        End If
                    Next
                    Return Regex.Replace(sb.ToString(), "\s{2,}", " ").Trim()
                End Using
            Catch
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' 有効について項目を追加する。
        ''' </summary>
        Private Shared Sub AddIfValid(rawBare As String, seen As HashSet(Of String), result As List(Of String))
            If Not IsValidStrictHandle(rawBare) Then Return
            Dim formatted As String = "@" & rawBare.Trim().TrimStart("@"c, "＠"c)
            If seen.Add(formatted) Then
                result.Add(formatted)
            End If
        End Sub

        ''' <summary>
        ''' 完全・幅・Asciiについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Private Shared Function NormalizeFullWidthAscii(src As String) As String
            If String.IsNullOrEmpty(src) Then Return ""
            Dim sb As New StringBuilder(src.Length)
            For Each ch As Char In src
                Dim code As Integer = AscW(ch)
                If code >= &HFF01 AndAlso code <= &HFF5E Then
                    sb.Append(ChrW(code - &HFEE0))
                ElseIf code = &H3000 Then
                    sb.Append(" "c)
                Else
                    sb.Append(ch)
                End If
            Next
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' Truncate・Snippetに関する処理を実行する。
        ''' </summary>
        Public Shared Function TruncateSnippet(src As String, maxLen As Integer) As String
            If String.IsNullOrWhiteSpace(src) Then Return ""
            Dim oneLine As String = Regex.Replace(src.Trim(), "[\r\n\t]+", " ")
            oneLine = Regex.Replace(oneLine, "\s{2,}", " ")
            If oneLine.Length <= maxLen Then Return oneLine
            Return oneLine.Substring(0, maxLen) & "..."
        End Function

    End Class

End Namespace
