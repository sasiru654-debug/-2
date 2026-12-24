Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoInfoService.vb
'   各被写体フォルダ内の 写真情報.txt（人物・作品・キャラ・Xアカウント・各配布URL・送付状況）の解析・保存・同期を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 各被写体フォルダ内の 写真情報.txt（人物・作品・キャラ・Xアカウント・各配布URL・送付状況）の解析・保存・同期を行うサービス。
    ''' </summary>
    Public NotInheritable Class PhotoInfoService
        ''' <summary>
        ''' 静的ユーティリティクラス PhotoInfoService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const PhotoInfoFileName As String = "写真情報.txt"

        ''' <summary>
        ''' X（旧Twitter）・アカウントについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeXAccount(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
            Dim s As String = raw.Trim()
            For Each ch In New Char() {"（"c, "）"c, "("c, ")"c, " "c}
                s = s.Replace(ch.ToString(), "")
            Next
            Dim idx As Integer = s.IndexOf("x.com/", StringComparison.OrdinalIgnoreCase)
            If idx < 0 Then idx = s.IndexOf("twitter.com/", StringComparison.OrdinalIgnoreCase)
            If idx >= 0 Then
                Dim parts As String() = s.Substring(idx).Split("/"c)
                If parts.Length >= 2 AndAlso Not String.IsNullOrWhiteSpace(parts(1)) Then
                    Dim handle As String = ExtractHandleChars(parts(1).TrimStart("@"c, "＠"c))
                    If Not String.IsNullOrWhiteSpace(handle) Then Return "@" & handle
                End If
            End If
            s = s.TrimStart("@"c, "＠"c)
            Dim clean As String = ExtractHandleChars(s)
            Return If(String.IsNullOrWhiteSpace(clean), String.Empty, "@" & clean)
        End Function

        ''' <summary>
        ''' X（旧Twitter）・URLについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildXUrl(xAccountOrUrl As String) As String
            Dim norm As String = NormalizeXAccount(xAccountOrUrl)
            If String.IsNullOrWhiteSpace(norm) Then Return String.Empty
            Return "https://x.com/" & norm.TrimStart("@"c)
        End Function

        ''' <summary>
        ''' モデル（被写体）・名称について不要データや文字列をクレンジングする。
        ''' </summary>
        Public Shared Function CleanModelName(rawName As String) As String
            If String.IsNullOrWhiteSpace(rawName) Then Return String.Empty
            Dim n As String = rawName.Trim()
            Dim idxHalf As Integer = n.IndexOf("@"c)
            Dim idxFull As Integer = n.IndexOf("＠"c)
            Dim cut As Integer = -1
            If idxHalf >= 0 AndAlso idxFull >= 0 Then
                cut = Math.Min(idxHalf, idxFull)
            ElseIf idxHalf >= 0 Then
                cut = idxHalf
            ElseIf idxFull >= 0 Then
                cut = idxFull
            End If
            If cut > 0 Then n = n.Substring(0, cut).Trim()
            Return n
        End Function

        ''' <summary>
        ''' 空について新規に生成する。
        ''' </summary>
        Public Shared Function CreateEmpty(Optional folderPath As String = "") As PhotoInfoDocument
            Dim doc As New PhotoInfoDocument() With {
                .FolderPath = If(folderPath, ""),
                .FolderName = If(String.IsNullOrWhiteSpace(folderPath), "", Path.GetFileName(folderPath.TrimEnd("\"c))),
                .Category = "",
                .SentStatus = "未送付"
            }

            If Not String.IsNullOrWhiteSpace(folderPath) Then
                Dim curr As String = folderPath.TrimEnd("\"c)
                For i As Integer = 0 To 7
                    If String.IsNullOrWhiteSpace(curr) Then Exit For
                    Dim leaf As String = Path.GetFileName(curr)
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                    If dt.HasValue Then
                        doc.ShootDate = dt.Value.ToString("yyyy_MM_dd")
                        Exit For
                    End If
                    Dim p As String = Path.GetDirectoryName(curr)
                    If String.IsNullOrWhiteSpace(p) OrElse p = curr Then Exit For
                    curr = p
                Next
            End If

            doc.Persons.Add(New PersonEntry())
            Return doc
        End Function

        ''' <summary>
        ''' データを読み取る。
        ''' </summary>
        Public Shared Function Read(folderPath As String, Optional filePath As String = "") As PhotoInfoDocument
            Dim doc As PhotoInfoDocument = CreateEmpty(folderPath)
            Dim txtPath As String
            If Not String.IsNullOrWhiteSpace(filePath) Then
                txtPath = filePath
            ElseIf Not String.IsNullOrWhiteSpace(folderPath) Then
                txtPath = Path.Combine(folderPath, PhotoInfoFileName)
            Else
                Return doc
            End If
            If Not File.Exists(txtPath) Then Return doc

            Dim rawText As String = EncodingHelper.ReadAllTextUtf8(txtPath)
            If String.IsNullOrWhiteSpace(rawText) Then Return doc

            Dim lines As String() = rawText.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.None)
            Dim persons As New List(Of PersonEntry)()
            Dim curPerson As PersonEntry = Nothing
            Dim inPersonComment As Boolean = False
            Dim inHeaderMemo As Boolean = False
            Dim headerCostume As String = ""

            For Each line In lines
                Dim trim As String = line.Trim().TrimStart(ChrW(&HFEFF))
                If trim.Length >= 5 AndAlso trim.Trim("-"c) = "" Then
                    If curPerson IsNot Nothing Then
                        curPerson.Comment = curPerson.Comment.TrimEnd(ControlChars.Cr, ControlChars.Lf)
                        persons.Add(curPerson)
                        curPerson = Nothing
                    End If
                    inPersonComment = False
                    inHeaderMemo = False
                    Continue For
                End If

                Dim closeIdx As Integer = trim.IndexOf("】"c)
                If trim.StartsWith("【") AndAlso closeIdx > 0 Then
                    Dim tag As String = trim.Substring(0, closeIdx + 1)
                    Dim val As String = trim.Substring(closeIdx + 1).Trim()
                    inPersonComment = False
                    inHeaderMemo = False

                    Select Case tag
                        Case "【撮影区分】"
                            If Not String.IsNullOrWhiteSpace(val) Then doc.Category = val
                        Case "【撮影日】", "【日付】"
                            If Not String.IsNullOrWhiteSpace(val) Then doc.ShootDate = val
                        Case "【イベント名】", "【イベント・場所】", "【催事・場所名】", "【催事名】", "【スタジオ名】", "【併せ名】", "【場所】"
                            doc.EventName = val
                        Case "【MEGAリンク】", "【MEGA共有URL】"
                            doc.MegaLink = val
                        Case "【Googleドライブリンク】", "【Googleドライブ】", "【GoogleドライブURL】", "【GoogleDriveLink】"
                            doc.GoogleDriveLink = val
                        Case "【ギガファイル便リンク】", "【ギガファイル便URL】", "【共有URL】"
                            doc.GigaFileLink = val
                        Case "【DLパスワード】", "【パスワード】"
                            doc.DlPassword = val
                        Case "【保持期限】", "【保持期間】"
                            doc.GigaFileExpiry = val
                        Case "【Picolinリンク】", "【PicolinURL】", "【ピコリンリンク】", "【ピコリンURL】"
                            doc.PicolinLink = val
                        Case "【Picolinパスワード】", "【PicolinDLパスワード】", "【ピコリンパスワード】"
                            doc.PicolinPassword = val
                        Case "【Picolin保持期限】", "【Picolin保持期間】", "【Picolin有効期限】", "【ピコリン保持期限】"
                            doc.PicolinExpiry = val
                        Case "【データ送付状況】", "【送付状況】"
                            doc.HasExplicitSentStatus = True
                            If val.Contains("済") Then
                                doc.SentStatus = "送付済み"
                                doc.IsSent = True
                            Else
                                doc.SentStatus = "未送付"
                                doc.IsSent = False
                            End If
                        Case "【最終更新日時】"
                            doc.UpdatedAt = val
                        Case "【メモ】", "【備考】"
                            doc.Notes = val
                            inHeaderMemo = True
                        Case "【名前】", "【モデル名】"
                            If curPerson IsNot Nothing Then
                                curPerson.Comment = curPerson.Comment.TrimEnd(ControlChars.Cr, ControlChars.Lf)
                                persons.Add(curPerson)
                            End If
                            curPerson = New PersonEntry() With {.Name = CleanModelName(val)}
                        Case "【衣装・キャラ】", "【衣装名ORキャラ名】", "【衣装】", "【キャラ名】", "【衣装・キャラクター】"
                            If curPerson IsNot Nothing Then
                                curPerson.CostumeOrChar = val
                            Else
                                headerCostume = val
                            End If
                        Case "【X】", "【Xアカウント】", "【アカウント】", "【アカウント名】", "【Twitter】"
                            If curPerson Is Nothing Then curPerson = New PersonEntry()
                            If val.Contains("http://") OrElse val.Contains("https://") OrElse val.Contains("x.com/") OrElse val.Contains("twitter.com/") Then
                                doc.NeedsAutoRewrite = True
                            End If
                            Dim normX As String = NormalizeXAccount(val)
                            curPerson.XAccount = normX
                            If String.IsNullOrWhiteSpace(curPerson.XUrl) AndAlso Not String.IsNullOrWhiteSpace(normX) Then
                                curPerson.XUrl = BuildXUrl(normX)
                            End If
                        Case "【X_URL】"
                            If curPerson Is Nothing Then curPerson = New PersonEntry()
                            curPerson.XUrl = val
                            If String.IsNullOrWhiteSpace(curPerson.XAccount) AndAlso Not String.IsNullOrWhiteSpace(val) Then
                                curPerson.XAccount = NormalizeXAccount(val)
                                doc.NeedsAutoRewrite = True
                            End If
                        Case "【コメント】"
                            If curPerson Is Nothing Then curPerson = New PersonEntry()
                            curPerson.Comment = val
                            inPersonComment = True
                    End Select
                ElseIf inPersonComment AndAlso curPerson IsNot Nothing Then
                    curPerson.Comment = If(String.IsNullOrEmpty(curPerson.Comment), line, curPerson.Comment & ControlChars.CrLf & line)
                ElseIf inHeaderMemo Then
                    doc.Notes = If(String.IsNullOrEmpty(doc.Notes), line, doc.Notes & ControlChars.CrLf & line)
                End If
            Next

            If curPerson IsNot Nothing Then
                curPerson.Comment = curPerson.Comment.TrimEnd(ControlChars.Cr, ControlChars.Lf)
                persons.Add(curPerson)
            End If

            If persons.Count = 0 Then
                persons.Add(New PersonEntry() With {.CostumeOrChar = headerCostume})
            ElseIf Not String.IsNullOrWhiteSpace(headerCostume) AndAlso String.IsNullOrWhiteSpace(persons(0).CostumeOrChar) Then
                persons(0).CostumeOrChar = headerCostume
            End If

            For Each p In persons
                If Not String.IsNullOrWhiteSpace(p.XAccount) Then
                    Dim expectedUrl As String = BuildXUrl(p.XAccount)
                    If Not String.Equals(p.XUrl, expectedUrl, StringComparison.OrdinalIgnoreCase) Then
                        p.XUrl = expectedUrl
                        doc.NeedsAutoRewrite = True
                    End If
                End If
            Next

            doc.Persons = persons
            doc.CostumeOrChar = persons(0).CostumeOrChar

            ' 明示的な未送付が記録されている場合はURLがあっても未送付を維持する
            If Not doc.HasExplicitSentStatus Then
                doc.IsSent = False
                doc.SentStatus = "未送付"
            End If

            If doc.NeedsAutoRewrite AndAlso File.Exists(txtPath) Then
                Try
                    Write(doc, txtPath)
                    doc.NeedsAutoRewrite = False
                Catch
                End Try
            End If

            Return doc
        End Function

        ''' <summary>
        ''' データを書き出す。
        ''' </summary>
        Public Shared Sub Write(doc As PhotoInfoDocument, targetFilePath As String)
            If doc Is Nothing Then Throw New ArgumentNullException(NameOf(doc))
            doc.UpdatedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")
            doc.SentStatus = If(doc.IsSent, "送付済み", "未送付")

            Dim sb As New StringBuilder()
            sb.AppendLine("【撮影区分】" & If(doc.Category, "").Trim())
            sb.AppendLine("【撮影日】" & If(doc.ShootDate, "").Trim())
            sb.AppendLine("【イベント名】" & If(doc.EventName, "").Trim())
            sb.AppendLine("【データ送付状況】" & doc.SentStatus)
            sb.AppendLine("【MEGAリンク】" & If(doc.MegaLink, "").Trim())
            If Not String.IsNullOrWhiteSpace(doc.GoogleDriveLink) Then
                sb.AppendLine("【Googleドライブリンク】" & doc.GoogleDriveLink.Trim())
            End If
            sb.AppendLine("【ギガファイル便リンク】" & If(doc.GigaFileLink, "").Trim())
            If Not String.IsNullOrWhiteSpace(doc.DlPassword) Then
                sb.AppendLine("【DLパスワード】" & doc.DlPassword.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(doc.GigaFileExpiry) Then
                sb.AppendLine("【保持期限】" & doc.GigaFileExpiry.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(doc.PicolinLink) Then
                sb.AppendLine("【Picolinリンク】" & doc.PicolinLink.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(doc.PicolinPassword) Then
                sb.AppendLine("【Picolinパスワード】" & doc.PicolinPassword.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(doc.PicolinExpiry) Then
                sb.AppendLine("【Picolin保持期限】" & doc.PicolinExpiry.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(doc.Notes) Then
                sb.AppendLine("【メモ】" & doc.Notes.Trim())
            End If
            sb.AppendLine("【最終更新日時】" & doc.UpdatedAt)

            Dim personsList As List(Of PersonEntry) = If(doc.Persons IsNot Nothing AndAlso doc.Persons.Count > 0, doc.Persons, New List(Of PersonEntry) From {New PersonEntry()})
            For Each p In personsList
                Dim normX As String = NormalizeXAccount(p.XAccount)
                Dim xUrl As String = If(Not String.IsNullOrWhiteSpace(normX), BuildXUrl(normX), If(p.XUrl, "").Trim())
                sb.AppendLine("----------------------------------------")
                sb.AppendLine("【名前】" & CleanModelName(p.Name))
                sb.AppendLine("【衣装・キャラ】" & If(p.CostumeOrChar, "").Trim())
                sb.AppendLine("【X】" & normX)
                sb.AppendLine("【X_URL】" & xUrl)
                sb.AppendLine("【コメント】" & If(p.Comment, "").Trim())
            Next

            EncodingHelper.WriteAllTextUtf8BomCrlf(targetFilePath, sb.ToString())
        End Sub

        ''' <summary>
        ''' ハンドル・Charsについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractHandleChars(raw As String) As String
            Dim sb As New StringBuilder()
            For Each ch In raw
                If (ch >= "a"c AndAlso ch <= "z"c) OrElse (ch >= "A"c AndAlso ch <= "Z"c) OrElse (ch >= "0"c AndAlso ch <= "9"c) OrElse ch = "_"c Then
                    sb.Append(ch)
                Else
                    Exit For
                End If
            Next
            Return sb.ToString()
        End Function
    End Class

End Namespace
