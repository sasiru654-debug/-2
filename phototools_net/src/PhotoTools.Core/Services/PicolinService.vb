Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PicolinService.vb
'   Picolin 配布連携用のクリップボード URL/パスワード/保持期限の自動抽出と、写真情報.txt への反映を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' Picolin・クリップボード・Parse・結果（PicolinClipboardParseResult）を表すクラス。
    ''' </summary>
    Public Class PicolinClipboardParseResult
        Public Property Matched As Boolean
        Public Property Url As String = ""
        Public Property Password As String = ""
        Public Property ExpiryText As String = ""
        Public Property RawText As String = ""
    End Class

    ''' <summary>
    ''' Picolin（https://picolin.jp/）を第2の配布チャネルとして連携するための補助サービス。
    ''' ・Picolin Web画面と対象フォルダをワンクリックで同時に開き、フォルダのドラッグ＆ドロップを支援
    ''' ・クリップボードにコピーされた Picolin 共有URL／パスワード／保持期限を自動抽出
    ''' ・写真情報.txt および SQLite への保存・期限ステータス判定を提供
    ''' </summary>
    Public NotInheritable Class PicolinService
        ''' <summary>
        ''' 静的ユーティリティクラス PicolinService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const PicolinHomeUrl As String = "https://picolin.jp/"

        Private Shared ReadOnly PicolinUrlRegex As New Regex(
            "https?://(?:[a-z0-9-]+\.)?picolin\.jp(?:/[^\s""'<>】」』）\)\]]*)?",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Private Shared ReadOnly ExcludedRootSegments As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "login", "signin", "signup", "register", "logout",
            "terms", "privacy", "policy", "contact", "faq", "help",
            "about", "news", "pricing", "plan", "plans", "guide",
            "settings", "account", "mypage", "dashboard", "legal"
        }

        ''' <summary>
        ''' クリップボードや貼り付けテキストから Picolin 共有URL（および任意のパスワード・期限）を抽出します。
        ''' トップページ URL（https://picolin.jp/ 等）のみの場合は誤取込防止のため Matched=False を返します。
        ''' </summary>
        Public Shared Function TryParseClipboardText(rawText As String) As PicolinClipboardParseResult
            Dim result As New PicolinClipboardParseResult() With {
                .RawText = If(rawText, "")
            }
            If String.IsNullOrWhiteSpace(rawText) Then Return result

            Dim urls As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each m As Match In PicolinUrlRegex.Matches(rawText)
                If Not m.Success Then Continue For
                Dim cleaned As String = CleanExtractedUrl(m.Value)
                If IsValidPicolinShareUrl(cleaned) AndAlso seen.Add(cleaned) Then
                    urls.Add(cleaned)
                End If
            Next

            If urls.Count = 0 Then Return result

            result.Matched = True
            result.Url = String.Join(ControlChars.CrLf, urls)
            result.Password = ExtractOptionalPassword(rawText)
            result.ExpiryText = ExtractOptionalExpiry(rawText)
            Return result
        End Function

        ''' <summary>
        ''' 有効・Picolin・Share・URLが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsValidPicolinShareUrl(url As String) As Boolean
            Dim s As String = CleanExtractedUrl(url)
            If String.IsNullOrWhiteSpace(s) Then Return False

            Dim uri As Uri = Nothing
            If Not Uri.TryCreate(s, UriKind.Absolute, uri) Then Return False
            If Not (String.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase) OrElse
                    String.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase)) Then
                Return False
            End If

            Dim host As String = If(uri.Host, "").Trim().ToLowerInvariant()
            If Not (host = "picolin.jp" OrElse host.EndsWith(".picolin.jp", StringComparison.Ordinal)) Then
                Return False
            End If

            Dim pathTrimmed As String = If(uri.AbsolutePath, "").Trim("/"c)
            Dim hasQuery As Boolean = Not String.IsNullOrWhiteSpace(uri.Query) AndAlso uri.Query.Length > 1
            If String.IsNullOrWhiteSpace(pathTrimmed) AndAlso Not hasQuery Then
                ' トップページのみは配布URLとして自動取込しない
                Return False
            End If

            If Not String.IsNullOrWhiteSpace(pathTrimmed) Then
                Dim segments As String() = pathTrimmed.Split("/"c, StringSplitOptions.RemoveEmptyEntries)
                If segments.Length = 1 AndAlso ExcludedRootSegments.Contains(segments(0)) AndAlso Not hasQuery Then
                    Return False
                End If
            End If

            Return True
        End Function

        ''' <summary>
        ''' Extracted・URLについて不要データや文字列をクレンジングする。
        ''' </summary>
        Public Shared Function CleanExtractedUrl(rawUrl As String) As String
            If String.IsNullOrWhiteSpace(rawUrl) Then Return ""
            Dim s As String = rawUrl.Trim()
            While s.Length > 0
                Dim lastCh As Char = s(s.Length - 1)
                If lastCh = "."c OrElse lastCh = ","c OrElse lastCh = ";"c OrElse lastCh = ":"c OrElse
                   lastCh = ")"c OrElse lastCh = "）"c OrElse lastCh = "]"c OrElse lastCh = "】"c OrElse
                   lastCh = "」"c OrElse lastCh = "』"c OrElse lastCh = "。"c OrElse lastCh = "、"c OrElse
                   lastCh = ">"c OrElse lastCh = """"c OrElse lastCh = "'"c Then
                    s = s.Substring(0, s.Length - 1)
                Else
                    Exit While
                End If
            End While
            Return s
        End Function

        ''' <summary>
        ''' Optional・パスワードについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractOptionalPassword(rawText As String) As String
            If String.IsNullOrWhiteSpace(rawText) Then Return ""
            Dim m As Match = Regex.Match(
                rawText,
                "(?:DL)?(?:パスワード|パスコード|パス|PW|PASS|Password)\s*[:：=＝]\s*([A-Za-z0-9_\-@#!$%&*+.]{1,64})",
                RegexOptions.IgnoreCase)
            If m.Success Then
                Return m.Groups(1).Value.Trim()
            End If
            Return ""
        End Function

        ''' <summary>
        ''' Optional・有効期限について対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractOptionalExpiry(rawText As String) As String
            If String.IsNullOrWhiteSpace(rawText) Then Return ""

            Dim mLabeled As Match = Regex.Match(
                rawText,
                "(?:保持期限|保持期間|有効期限|公開期限|ダウンロード期限|DL期限|期限)\s*[:：=＝]?\s*([^\r\n]{2,40})",
                RegexOptions.IgnoreCase)
            If mLabeled.Success Then
                Dim candidate As String = mLabeled.Groups(1).Value.Trim()
                Dim mDateInLine As Match = Regex.Match(candidate, "(\d{4})[/\-\.年](\d{1,2})[/\-\.月](\d{1,2})日?")
                If mDateInLine.Success Then
                    Return String.Format("{0:D4}/{1:D2}/{2:D2}まで",
                                         Integer.Parse(mDateInLine.Groups(1).Value),
                                         Integer.Parse(mDateInLine.Groups(2).Value),
                                         Integer.Parse(mDateInLine.Groups(3).Value))
                End If
                Dim mDays As Match = Regex.Match(candidate, "(\d+)日")
                If mDays.Success Then
                    Return MessageTemplateService.FormatGigaFileExpiryText(mDays.Groups(1).Value & "日")
                End If
            End If

            Dim mStandalone As Match = Regex.Match(rawText, "(\d{4})[/\-\.年](\d{1,2})[/\-\.月](\d{1,2})日?\s*まで")
            If mStandalone.Success Then
                Return String.Format("{0:D4}/{1:D2}/{2:D2}まで",
                                     Integer.Parse(mStandalone.Groups(1).Value),
                                     Integer.Parse(mStandalone.Groups(2).Value),
                                     Integer.Parse(mStandalone.Groups(3).Value))
            End If

            Return ""
        End Function

        ''' <summary>
        ''' Picolin・ステータスが条件やスコアを評価する。
        ''' </summary>
        Public Shared Function EvaluatePicolinStatus(doc As PhotoInfoDocument, ByRef parsedExpiry As DateTime?) As MessageTemplateService.GigaFileLinkState
            parsedExpiry = Nothing
            If doc Is Nothing OrElse String.IsNullOrWhiteSpace(doc.PicolinLink) Then
                Return MessageTemplateService.GigaFileLinkState.Missing
            End If
            If MessageTemplateService.TryParseGigaFileExpiryDate(doc.PicolinExpiry, parsedExpiry) AndAlso parsedExpiry.HasValue Then
                If parsedExpiry.Value.Date < DateTime.Today Then
                    Return MessageTemplateService.GigaFileLinkState.Expired
                End If
                Return MessageTemplateService.GigaFileLinkState.Valid
            End If
            Return MessageTemplateService.GigaFileLinkState.Valid
        End Function

        ''' <summary>
        ''' Picolin・ステータス・バッジについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatPicolinStatusBadge(doc As PhotoInfoDocument) As String
            Dim expDt As DateTime? = Nothing
            Dim st As MessageTemplateService.GigaFileLinkState = EvaluatePicolinStatus(doc, expDt)
            Select Case st
                Case MessageTemplateService.GigaFileLinkState.Missing
                    Return "未作成"
                Case MessageTemplateService.GigaFileLinkState.Expired
                    If expDt.HasValue Then
                        Return String.Format("期限切れ ({0:MM/dd})", expDt.Value)
                    End If
                    Return "期限切れ"
                Case Else
                    If expDt.HasValue Then
                        Return String.Format("有効 (~{0:MM/dd})", expDt.Value)
                    End If
                    Return "有効"
            End Select
        End Function

        ''' <summary>
        ''' Picolin・ブラウザについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Public Shared Sub OpenPicolinInBrowser(Optional targetUrl As String = "")
            Dim url As String = If(String.IsNullOrWhiteSpace(targetUrl), PicolinHomeUrl, targetUrl.Trim())
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        End Sub

        ''' <summary>
        ''' Picolin へフォルダごとドラッグ＆ドロップしやすいよう、対象フォルダを選択状態（/select）で親フォルダを開きます。
        ''' 同じ親フォルダ配下に複数対象がある場合はウィンドウ乱立を防ぐため親フォルダごとに1回だけ開きます。
        ''' </summary>
        Public Shared Function OpenFoldersForDragDrop(folderPaths As IEnumerable(Of String)) As Integer
            If folderPaths Is Nothing Then Return 0

            Dim openedParents As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim openedCount As Integer = 0

            For Each rawPath In folderPaths
                If String.IsNullOrWhiteSpace(rawPath) Then Continue For
                Dim norm As String = rawPath.Trim().TrimEnd("\"c)
                If Not Directory.Exists(norm) Then Continue For

                Dim parentDir As String = Path.GetDirectoryName(norm)
                If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Directory.Exists(parentDir) Then
                    If openedParents.Add(parentDir) Then
                        Process.Start(New ProcessStartInfo("explorer.exe", "/select,""" & norm & """") With {.UseShellExecute = True})
                        openedCount += 1
                    End If
                Else
                    If openedParents.Add(norm) Then
                        Process.Start(New ProcessStartInfo("explorer.exe", """" & norm & """") With {.UseShellExecute = True})
                        openedCount += 1
                    End If
                End If
            Next

            Return openedCount
        End Function

        ''' <summary>
        ''' Picolin・Foldersについて対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Public Shared Function OpenPicolinAndFolders(folderPaths As IEnumerable(Of String)) As Integer
            OpenPicolinInBrowser(PicolinHomeUrl)
            Return OpenFoldersForDragDrop(folderPaths)
        End Function

        ''' <summary>
        ''' 指定フォルダの写真情報.txtおよび SQLite DB へ Picolin 配布情報を保存・同期します。
        ''' </summary>
        Public Shared Function SavePicolinInfoForFolder(folderPath As String,
                                                        picolinUrl As String,
                                                        password As String,
                                                        expiryText As String,
                                                        cfg As AppConfig) As PhotoInfoDocument
            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(folderPath, cfg)
            Dim readDir As String = folderPath
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso File.Exists(Path.Combine(pair.DevFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.DevFolder
                ElseIf Not String.IsNullOrWhiteSpace(pair.TargetFolder) AndAlso File.Exists(Path.Combine(pair.TargetFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.TargetFolder
                ElseIf Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso File.Exists(Path.Combine(pair.ImportFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.ImportFolder
                End If
            End If

            Dim doc As PhotoInfoDocument = PhotoInfoService.Read(readDir)
            doc.PicolinLink = If(picolinUrl, "").Trim()
            doc.PicolinPassword = If(password, "").Trim()
            Dim trimmedExp As String = If(expiryText, "").Trim()
            doc.PicolinExpiry = If(String.IsNullOrWhiteSpace(trimmedExp), "", MessageTemplateService.FormatGigaFileExpiryText(trimmedExp))

            FolderPairService.SavePhotoInfoAndSyncLedger(doc, pair, cfg)
            Return doc
        End Function
    End Class

End Namespace
