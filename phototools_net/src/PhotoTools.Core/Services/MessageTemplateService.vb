Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    Public Class ComposerFolderRecord
        Public Property FolderPath As String = ""
        Public Property FolderName As String = ""
        Public Property PhotoInfo As PhotoInfoDocument = New PhotoInfoDocument()
        Public Property Selected As Boolean = True
    End Class

    Public NotInheritable Class MessageTemplateService
        Private Sub New()
        End Sub

        Public Shared ReadOnly ShootingCategories As String() = {"イベント", "個撮", "併せ", "スタジオ", "その他"}
        Public Shared ReadOnly TemplateCategories As String() = {"イベント", "個撮", "併せ", "スタジオ", "その他", "共通"}
        Public Shared ReadOnly PlaceholderTokens As String() = {"{名前}", "{Xアカウント}", "{X_URL}", "{撮影日}", "{撮影区分}", "{イベント名}", "{衣装}", "{データリンク}", "{MEGAコメント}"}

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        Public Shared Function NormalizeTemplateCategory(raw As String) As String
            Dim s As String = If(raw, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return "共通"
            If String.Equals(s, "ロケ", StringComparison.OrdinalIgnoreCase) Then Return "その他"
            For Each c In TemplateCategories
                If String.Equals(c, s, StringComparison.OrdinalIgnoreCase) Then Return c
            Next
            Return "共通"
        End Function

        Public Shared Function GetDefaultTemplates() As List(Of MessageTemplateItem)
            Dim nl As String = ControlChars.CrLf
            Return New List(Of MessageTemplateItem)() From {
                New MessageTemplateItem() With {
                    .Id = "tpl_default_event",
                    .Name = "イベント用（標準）",
                    .Category = "イベント",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは。" & nl &
                            "さーしると申します。" & nl &
                            "このたびは先日の「{イベント名}（{撮影日}）」にて、{衣装}のお写真を撮影させて頂きましてありがとうございました。" & nl & nl &
                            "現像できましたので送付させていただきます。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします。"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_solo",
                    .Name = "個撮用（標準）",
                    .Category = "個撮",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは、さーしるです。" & nl &
                            "先日は「{イベント名}（{撮影日}）」での個撮、ありがとうございました！" & nl &
                            "{衣装}、とても素敵でした。" & nl & nl &
                            "現像ができましたのでお写真をお送りいたします。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またご一緒できる機会がありましたらよろしくお願いします！"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_group",
                    .Name = "併せ用（標準）",
                    .Category = "併せ",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは、さーしるです。" & nl &
                            "先日の「{イベント名}（{撮影日}）」の併せでは、撮影させて頂きましてありがとうございました！" & nl &
                            "皆さまとの撮影、とても楽しかったです。" & nl & nl &
                            "現像ができましたので、{衣装}のお写真をお送りいたします。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします！"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_studio",
                    .Name = "スタジオ用（標準）",
                    .Category = "スタジオ",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは、さーしるです。" & nl &
                            "先日は「{イベント名}（{撮影日}）」での撮影、ありがとうございました！" & nl & nl &
                            "{衣装}のお写真が現像できましたので送付させていただきます。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします！"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_other",
                    .Name = "その他用（標準）",
                    .Category = "その他",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは。" & nl &
                            "さーしると申します。" & nl &
                            "先日は「{イベント名}（{撮影日}）」にて撮影させて頂きましてありがとうございました。" & nl & nl &
                            "現像できましたので送付させていただきます。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします。"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_common",
                    .Name = "共通（標準）",
                    .Category = "共通",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは。" & nl &
                            "さーしると申します。" & nl &
                            "このたびは先日の「{イベント名}（{撮影日}）」にて撮影させて頂きましてありがとうございました。" & nl & nl &
                            "現像できましたので送付させていただきます。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします。"
                }
            }
        End Function

        Private Shared Function IsLegacySingleDefaultTemplate(templates As List(Of MessageTemplateItem)) As Boolean
            If templates Is Nothing OrElse templates.Count <> 1 Then Return False
            Dim t As MessageTemplateItem = templates(0)
            If t Is Nothing Then Return False
            Dim nm As String = If(t.Name, "").Trim()
            If Not String.Equals(nm, "標準お渡しメッセージ", StringComparison.Ordinal) Then Return False
            Dim normBody As String = EncodingHelper.NormalizeCrlf(If(t.Body, "")).Trim()
            Dim legacyBody As String =
                "{名前}様" & ControlChars.CrLf & ControlChars.CrLf &
                "先日は撮影ありがとうございました！" & ControlChars.CrLf &
                "{撮影日}（{イベント名}）のお写真をお送りいたします。" & ControlChars.CrLf & ControlChars.CrLf &
                "{データリンク}" & ControlChars.CrLf & ControlChars.CrLf &
                "{MEGAコメント}" & ControlChars.CrLf & ControlChars.CrLf &
                "ご確認よろしくお願いいたします。"
            Return String.Equals(normBody, legacyBody, StringComparison.Ordinal)
        End Function

        Public Shared Function MergeMissingDefaultTemplates(store As MessageTemplateStore) As Integer
            If store Is Nothing Then Return 0
            If store.Templates Is Nothing Then store.Templates = New List(Of MessageTemplateItem)()

            Dim added As Integer = 0
            For Each defTpl In GetDefaultTemplates()
                Dim hasCat As Boolean = store.Templates.Any(Function(t) t IsNot Nothing AndAlso String.Equals(NormalizeTemplateCategory(t.Category), defTpl.Category, StringComparison.Ordinal))
                If Not hasCat Then
                    store.Templates.Add(defTpl)
                    added += 1
                End If
            Next
            Return added
        End Function

        Public Shared Function SelectDefaultTemplateForCategory(store As MessageTemplateStore, category As String) As MessageTemplateItem
            If store Is Nothing OrElse store.Templates Is Nothing OrElse store.Templates.Count = 0 Then Return Nothing
            Dim cat As String = If(category, "").Trim()
            If String.Equals(cat, "ロケ", StringComparison.OrdinalIgnoreCase) Then cat = "その他"

            If Not String.IsNullOrWhiteSpace(cat) Then
                Dim exactDef As MessageTemplateItem = store.Templates.FirstOrDefault(Function(t) t IsNot Nothing AndAlso String.Equals(NormalizeTemplateCategory(t.Category), cat, StringComparison.Ordinal) AndAlso t.IsDefault)
                If exactDef IsNot Nothing Then Return exactDef

                Dim exactAny As MessageTemplateItem = store.Templates.FirstOrDefault(Function(t) t IsNot Nothing AndAlso String.Equals(NormalizeTemplateCategory(t.Category), cat, StringComparison.Ordinal))
                If exactAny IsNot Nothing Then Return exactAny
            End If

            Dim commonDef As MessageTemplateItem = store.Templates.FirstOrDefault(Function(t) t IsNot Nothing AndAlso String.Equals(NormalizeTemplateCategory(t.Category), "共通", StringComparison.Ordinal) AndAlso t.IsDefault)
            If commonDef IsNot Nothing Then Return commonDef

            Dim commonAny As MessageTemplateItem = store.Templates.FirstOrDefault(Function(t) t IsNot Nothing AndAlso String.Equals(NormalizeTemplateCategory(t.Category), "共通", StringComparison.Ordinal))
            If commonAny IsNot Nothing Then Return commonAny

            Return store.Templates(0)
        End Function

        Public Shared Function GetDefaultMegaCommentPresets() As List(Of MegaCommentPreset)
            Return New List(Of MegaCommentPreset)() From {
                New MegaCommentPreset() With {
                    .Id = "mega_detail",
                    .Name = "丁寧・詳細版（長文）",
                    .Body = "※MEGAは会員登録不要でブラウザからご覧いただけます（Xのアプリ内ブラウザでは保存できない場合があるため、SafariやChrome等で開いてください）。" & ControlChars.CrLf &
                            "※スマホブラウザでは1枚ずつの保存になります。まとめて保存する場合はPCブラウザまたはMEGAアプリをご利用ください。" & ControlChars.CrLf &
                            "※データ整理のため一定期間後にリンクを削除する場合がありますので、お早めに保存をお願いいたします。" & ControlChars.CrLf &
                            "※うまく開けない・保存できない場合はギガファイル便等で再送いたしますのでお気軽にご連絡ください。"
                },
                New MegaCommentPreset() With {
                    .Id = "mega_balance",
                    .Name = "バランス版（3行）",
                    .Body = "※MEGAは登録不要でブラウザ（Safari/Chrome等）から閲覧・保存できます。" & ControlChars.CrLf &
                            "※一括保存はPCブラウザまたはMEGAアプリがスムーズです。お早めに保存をお願いいたします。" & ControlChars.CrLf &
                            "※うまく開けない場合はギガファイル便等で再送しますのでお気軽にご連絡ください。"
                },
                New MegaCommentPreset() With {
                    .Id = "mega_soft",
                    .Name = "やわらかめ版（3行）",
                    .Body = "※MEGAはアカウント不要でSafari・Chrome等からご覧いただけます（一括保存はPCかアプリが便利です）。" & ControlChars.CrLf &
                            "※容量整理のため後日リンクを削除する場合がありますので、お早めに保存をお願いします。" & ControlChars.CrLf &
                            "※保存できない場合はギガファイル便等で送り直しますのでお知らせください！"
                },
                New MegaCommentPreset() With {
                    .Id = "mega_min",
                    .Name = "最小限版（2行）",
                    .Body = "※MEGAは登録不要でブラウザ（Safari/Chrome等）から保存できます。" & ControlChars.CrLf &
                            "※データ整理のため予告なく削除する場合がありますので、お早めに保存をお願いいたします。"
                },
                New MegaCommentPreset() With {
                    .Id = "mega_none",
                    .Name = "コメントなし",
                    .Body = ""
                }
            }
        End Function

        Public Shared Function LoadStore(filePath As String) As MessageTemplateStore
            Dim store As New MessageTemplateStore() With {
                .Templates = GetDefaultTemplates(),
                .MegaCommentPresets = GetDefaultMegaCommentPresets(),
                .DefaultMegaCommentId = "mega_balance"
            }
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return store

            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(filePath)
                If String.IsNullOrWhiteSpace(raw) Then Return store
                Dim parsed As MessageTemplateStore = JsonSerializer.Deserialize(Of MessageTemplateStore)(raw, _jsonOpts)
                If parsed IsNot Nothing Then
                    If parsed.Templates IsNot Nothing AndAlso parsed.Templates.Count > 0 Then
                        For Each t In parsed.Templates
                            If t Is Nothing Then Continue For
                            If String.IsNullOrWhiteSpace(t.Id) Then t.Id = Guid.NewGuid().ToString("N")
                            t.Category = NormalizeTemplateCategory(t.Category)
                            t.Body = EncodingHelper.NormalizeCrlf(If(t.Body, ""))
                        Next
                        If IsLegacySingleDefaultTemplate(parsed.Templates) Then
                            store.Templates = GetDefaultTemplates()
                        Else
                            store.Templates = parsed.Templates
                        End If
                    End If
                    If parsed.MegaCommentPresets IsNot Nothing AndAlso parsed.MegaCommentPresets.Count > 0 Then
                        For Each mp In parsed.MegaCommentPresets
                            If mp Is Nothing Then Continue For
                            If String.IsNullOrWhiteSpace(mp.Id) Then mp.Id = Guid.NewGuid().ToString("N")
                            mp.Body = EncodingHelper.NormalizeCrlf(If(mp.Body, ""))
                        Next
                        store.MegaCommentPresets = parsed.MegaCommentPresets
                    End If
                    If Not String.IsNullOrWhiteSpace(parsed.DefaultMegaCommentId) Then
                        If store.MegaCommentPresets.Any(Function(p) String.Equals(p.Id, parsed.DefaultMegaCommentId, StringComparison.OrdinalIgnoreCase)) Then
                            store.DefaultMegaCommentId = parsed.DefaultMegaCommentId
                        End If
                    End If
                End If
            Catch ex As Exception
                AppLogger.WriteError("MessageTemplateService", ex, "LoadStore")
            End Try
            Return store
        End Function

        Public Shared Sub SaveStore(filePath As String, store As MessageTemplateStore)
            If String.IsNullOrWhiteSpace(filePath) OrElse store Is Nothing Then Return
            If store.Templates IsNot Nothing Then
                For Each t In store.Templates
                    If t Is Nothing Then Continue For
                    If String.IsNullOrWhiteSpace(t.Id) Then t.Id = Guid.NewGuid().ToString("N")
                    t.Category = NormalizeTemplateCategory(t.Category)
                    t.Body = EncodingHelper.NormalizeCrlf(If(t.Body, ""))
                Next
            End If
            If store.MegaCommentPresets Is Nothing OrElse store.MegaCommentPresets.Count = 0 Then
                store.MegaCommentPresets = GetDefaultMegaCommentPresets()
            End If
            Dim json As String = JsonSerializer.Serialize(store, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(filePath, json)
        End Sub

        Public Shared Function FormatGigaFileExpiryText(rawExpiry As String) As String
            Dim s As String = If(rawExpiry, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return ""
            Dim mDate As Match = Regex.Match(s, "^(\d{4})[/\-\.年](\d{1,2})[/\-\.月](\d{1,2})日?(?:まで)?$")
            If mDate.Success Then
                Return String.Format("{0:D4}/{1:D2}/{2:D2}まで", Integer.Parse(mDate.Groups(1).Value), Integer.Parse(mDate.Groups(2).Value), Integer.Parse(mDate.Groups(3).Value))
            End If
            Dim mDays As Match = Regex.Match(s, "^(\d+)日$")
            If mDays.Success Then
                Return DateTime.Now.AddDays(Integer.Parse(mDays.Groups(1).Value)).ToString("yyyy/MM/dd") & "まで"
            End If
            If s.EndsWith("まで", StringComparison.Ordinal) Then Return s
            Return s & "まで"
        End Function

        Public Shared Function BuildMessage(templateBody As String, recipientName As String, recipientX As String, records As List(Of ComposerFolderRecord), useMega As Boolean, megaCommentBody As String, dlPassword As String, expiryText As String) As String
            Dim firstDoc As PhotoInfoDocument = If(records IsNot Nothing AndAlso records.Count > 0, records(0).PhotoInfo, New PhotoInfoDocument())
            Dim normX As String = PhotoInfoService.NormalizeXAccount(recipientX)
            Dim xUrl As String = PhotoInfoService.BuildXUrl(normX)
            Dim dateDisp As String = FormatShootDateDisplay(If(firstDoc.ShootDate, ""))

            Dim costumes As New List(Of String)()
            Dim cleanRecName As String = If(recipientName, "").Trim()
            Dim hasRecipientFilter As Boolean = (Not String.IsNullOrWhiteSpace(cleanRecName) OrElse Not String.IsNullOrWhiteSpace(normX))
            If records IsNot Nothing Then
                If hasRecipientFilter Then
                    For Each rec In records
                        For Each p In rec.PhotoInfo.Persons
                            Dim pNormX As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                            Dim pName As String = If(p.Name, "").Trim()
                            Dim matched As Boolean = False
                            If Not String.IsNullOrWhiteSpace(normX) AndAlso Not String.IsNullOrWhiteSpace(pNormX) Then
                                matched = String.Equals(normX, pNormX, StringComparison.OrdinalIgnoreCase)
                            ElseIf Not String.IsNullOrWhiteSpace(cleanRecName) AndAlso Not String.IsNullOrWhiteSpace(pName) Then
                                matched = String.Equals(cleanRecName, pName, StringComparison.OrdinalIgnoreCase)
                            End If
                            If matched AndAlso Not String.IsNullOrWhiteSpace(p.CostumeOrChar) AndAlso Not costumes.Contains(p.CostumeOrChar) Then
                                costumes.Add(p.CostumeOrChar)
                            End If
                        Next
                    Next
                End If
                If costumes.Count = 0 Then
                    For Each rec In records
                        For Each p In rec.PhotoInfo.Persons
                            If Not String.IsNullOrWhiteSpace(p.CostumeOrChar) AndAlso Not costumes.Contains(p.CostumeOrChar) Then
                                costumes.Add(p.CostumeOrChar)
                            End If
                        Next
                    Next
                End If
            End If

            Dim costumeDisp As String = String.Join(" / ", costumes)
            Dim effectiveMegaComment As String = If(useMega, EncodingHelper.NormalizeCrlf(If(megaCommentBody, "").Trim()), "")

            Dim body As String = EncodingHelper.NormalizeCrlf(If(templateBody, ""))
            If String.IsNullOrWhiteSpace(body) Then
                Dim fallbackTpl As MessageTemplateItem = GetDefaultTemplates().Last()
                body = fallbackTpl.Body
            End If

            Dim hasMegaPlaceholder As Boolean = body.Contains("{MEGAコメント}")
            Dim linkBlock As String = BuildDataLinkBlock(records, useMega, dlPassword, expiryText, recipientName, recipientX, effectiveMegaComment, Not hasMegaPlaceholder)

            ' {衣装} が空欄のときに既定テンプレートの助詞・単独行が崩れないよう自然整形
            If String.IsNullOrWhiteSpace(costumeDisp) Then
                body = body.Replace("にて、{衣装}のお写真を", "にて") _
                           .Replace("、{衣装}のお写真を", "お写真を") _
                           .Replace("{衣装}のお写真が", "お写真が")
                body = Regex.Replace(body, "(?m)^[ \t]*\{衣装\}、とても素敵でした。\r?\n?", "")
            End If

            body = body.Replace("{名前}", cleanRecName) _
                       .Replace("{Xアカウント}", normX) _
                       .Replace("{X_URL}", xUrl) _
                       .Replace("{撮影日}", dateDisp) _
                       .Replace("{撮影区分}", If(firstDoc.Category, "")) _
                       .Replace("{イベント名}", If(firstDoc.EventName, "")) _
                       .Replace("{衣装}", costumeDisp) _
                       .Replace("{データリンク}", linkBlock)

            If hasMegaPlaceholder Then
                If String.IsNullOrWhiteSpace(effectiveMegaComment) Then
                    body = Regex.Replace(body, "(?m)^[ \t]*\{MEGAコメント\}[ \t]*\r?\n?", "")
                    body = body.Replace("{MEGAコメント}", "")
                Else
                    body = body.Replace("{MEGAコメント}", effectiveMegaComment)
                End If
            End If

            ' 3連続以上の空行を2連続（空行1行）に整える
            body = EncodingHelper.NormalizeCrlf(body)
            body = Regex.Replace(body, "(\r\n){3,}", ControlChars.CrLf & ControlChars.CrLf)
            Return body.Trim()
        End Function

        Private Shared Function FormatShootDateDisplay(rawDate As String) As String
            Dim s As String = If(rawDate, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return ""
            Dim m As Match = Regex.Match(s, "^(\d{4})[-_/.](\d{1,2})[-_/.](\d{1,2})")
            If m.Success Then
                Return String.Format("{0:D4}/{1:D2}/{2:D2}", Integer.Parse(m.Groups(1).Value), Integer.Parse(m.Groups(2).Value), Integer.Parse(m.Groups(3).Value))
            End If
            Dim m8 As Match = Regex.Match(s, "^(\d{4})(\d{2})(\d{2})")
            If m8.Success Then
                Return String.Format("{0:D4}/{1:D2}/{2:D2}", Integer.Parse(m8.Groups(1).Value), Integer.Parse(m8.Groups(2).Value), Integer.Parse(m8.Groups(3).Value))
            End If
            Return s.Replace("_"c, "/"c)
        End Function

        Private Shared Function BuildCompanionsLine(persons As List(Of PersonEntry), recipientName As String, recipientX As String) As String
            If persons Is Nothing Then Return ""
            Dim validPersons As New List(Of PersonEntry)()
            For Each p In persons
                If p Is Nothing Then Continue For
                If Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                    validPersons.Add(p)
                End If
            Next
            If validPersons.Count < 2 Then Return ""

            Dim recXNorm As String = PhotoInfoService.NormalizeXAccount(recipientX)
            Dim recNameClean As String = If(recipientName, "").Trim()
            Dim companions As New List(Of String)()
            Dim matchedSelfOnce As Boolean = False

            For Each p In validPersons
                Dim pXNorm As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                Dim pName As String = If(p.Name, "").Trim()
                Dim pCos As String = If(p.CostumeOrChar, "").Trim()
                If Not matchedSelfOnce Then
                    Dim isSelf As Boolean = False
                    If Not String.IsNullOrWhiteSpace(recXNorm) AndAlso Not String.IsNullOrWhiteSpace(pXNorm) AndAlso String.Equals(recXNorm, pXNorm, StringComparison.OrdinalIgnoreCase) Then
                        isSelf = True
                    ElseIf Not String.IsNullOrWhiteSpace(recNameClean) AndAlso Not String.IsNullOrWhiteSpace(pName) AndAlso String.Equals(recNameClean, pName, StringComparison.OrdinalIgnoreCase) Then
                        isSelf = True
                    End If
                    If isSelf Then
                        matchedSelfOnce = True
                        Continue For
                    End If
                End If
                Dim dispName As String = If(Not String.IsNullOrWhiteSpace(pName), pName, If(Not String.IsNullOrWhiteSpace(pXNorm), pXNorm, ""))
                If Not String.IsNullOrWhiteSpace(dispName) AndAlso Not String.IsNullOrWhiteSpace(pCos) Then
                    companions.Add(dispName & "（" & pCos & "）")
                ElseIf Not String.IsNullOrWhiteSpace(dispName) Then
                    companions.Add(dispName)
                ElseIf Not String.IsNullOrWhiteSpace(pCos) Then
                    companions.Add("（" & pCos & "）")
                End If
            Next
            Return String.Join("、", companions)
        End Function

        Public Shared Function BuildDataLinkBlock(records As List(Of ComposerFolderRecord), useMega As Boolean, dlPassword As String, expiryText As String, Optional recipientName As String = "", Optional recipientX As String = "", Optional megaCommentText As String = "", Optional appendMegaComment As Boolean = False) As String
            Dim sb As New StringBuilder()
            If records IsNot Nothing AndAlso records.Count > 0 Then
                Dim singleCount As Integer = 0
                Dim multiCount As Integer = 0
                Dim linkEntries As New List(Of Tuple(Of ComposerFolderRecord, String, Boolean))()

                For Each rec In records
                    If rec Is Nothing OrElse rec.PhotoInfo Is Nothing Then Continue For
                    Dim validPCount As Integer = rec.PhotoInfo.Persons.Where(Function(p) p IsNot Nothing AndAlso
                        (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar))).Count()
                    Dim isMulti As Boolean = (validPCount >= 2)
                    If useMega Then
                        Dim u As String = If(rec.PhotoInfo.MegaLink, "").Trim()
                        If Not String.IsNullOrWhiteSpace(u) Then
                            linkEntries.Add(Tuple.Create(rec, u, isMulti))
                        End If
                    Else
                        Dim rawGiga As String = If(rec.PhotoInfo.GigaFileLink, "").Trim()
                        If Not String.IsNullOrWhiteSpace(rawGiga) Then
                            For Each part In rawGiga.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                                Dim tp As String = part.Trim()
                                If Not String.IsNullOrWhiteSpace(tp) Then
                                    linkEntries.Add(Tuple.Create(rec, tp, isMulti))
                                End If
                            Next
                        End If
                    End If
                Next

                Dim showLabels As Boolean = (linkEntries.Count > 1 OrElse linkEntries.Any(Function(e) e.Item3))
                For Each entry In linkEntries
                    Dim rec As ComposerFolderRecord = entry.Item1
                    Dim url As String = entry.Item2
                    Dim isMulti As Boolean = entry.Item3

                    If sb.Length > 0 Then sb.AppendLine()

                    If showLabels Then
                        If isMulti Then
                            multiCount += 1
                            sb.AppendLine("複数リンク" & ToFullWidthNumber(multiCount))
                            Dim companionLine As String = BuildCompanionsLine(rec.PhotoInfo.Persons, recipientName, recipientX)
                            If Not String.IsNullOrWhiteSpace(companionLine) Then
                                sb.AppendLine(companionLine)
                            End If
                        Else
                            singleCount += 1
                            sb.AppendLine("個撮リンク" & ToFullWidthNumber(singleCount))
                        End If
                    End If

                    sb.AppendLine(url)
                    If Not useMega Then
                        Dim pw As String = If(Not String.IsNullOrWhiteSpace(dlPassword), dlPassword.Trim(), If(rec.PhotoInfo.DlPassword, "").Trim())
                        Dim rawExp As String = If(Not String.IsNullOrWhiteSpace(expiryText), expiryText.Trim(), If(rec.PhotoInfo.GigaFileExpiry, "").Trim())
                        Dim exp As String = FormatGigaFileExpiryText(rawExp)
                        If Not String.IsNullOrWhiteSpace(pw) Then sb.AppendLine("DLパスワード：" & pw)
                        If Not String.IsNullOrWhiteSpace(exp) Then sb.AppendLine("保持期間：" & exp)
                    End If
                Next
            End If

            Dim resultText As String = sb.ToString().TrimEnd()
            If useMega AndAlso appendMegaComment AndAlso Not String.IsNullOrWhiteSpace(megaCommentText) Then
                Dim trimmedCmt As String = EncodingHelper.NormalizeCrlf(megaCommentText.Trim())
                If String.IsNullOrWhiteSpace(resultText) Then
                    resultText = trimmedCmt
                Else
                    resultText &= ControlChars.CrLf & ControlChars.CrLf & trimmedCmt
                End If
            End If

            Return resultText
        End Function

        Private Shared Function ToFullWidthNumber(n As Integer) As String
            Dim s As String = n.ToString()
            Dim sb As New StringBuilder()
            For Each ch In s
                If ch >= "0"c AndAlso ch <= "9"c Then
                    sb.Append(ChrW(AscW(ch) - AscW("0"c) + &HFF10))
                Else
                    sb.Append(ch)
                End If
            Next
            Return sb.ToString()
        End Function
    End Class

End Namespace
