Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 MessageTemplateService.vb
'   送付メッセージ定型文・MEGAコメントパターンの保存読込と、プレースホルダ（{名前}/{URL}/{撮影者名} 等）の差し込み展開を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 送付メッセージ作成画面の左一覧に表示する1フォルダ分の送信対象レコード。
    ''' </summary>
    Public Class ComposerFolderRecord
        Public Property FolderPath As String = ""
        Public Property FolderName As String = ""
        Public Property PhotoInfo As PhotoInfoDocument = New PhotoInfoDocument()
        Public Property Selected As Boolean = True
    End Class

    ''' <summary>
    ''' 送付メッセージ定型文・MEGAコメントパターンの保存読込と、プレースホルダ（{名前}/{URL}/{撮影者名} 等）の差し込み展開を行うサービス。
    ''' </summary>
    Public NotInheritable Class MessageTemplateService
        ''' <summary>
        ''' 静的ユーティリティクラス MessageTemplateService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Shared ReadOnly ShootingCategories As String() = {"イベント", "個撮", "併せ", "スタジオ", "その他"}
        Public Shared ReadOnly TemplateCategories As String() = {"イベント", "個撮", "併せ", "スタジオ", "その他", "共通"}
        Public Shared ReadOnly PlaceholderTokens As String() = {"{名前}", "{撮影者名}", "{Xアカウント}", "{X_URL}", "{撮影日}", "{撮影区分}", "{イベント名}", "{衣装}", "{データリンク}", "{GoogleドライブURL}", "{MEGAコメント}"}

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        ''' <summary>
        ''' 定型文テンプレート・撮影区分について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeTemplateCategory(raw As String) As String
            Dim s As String = If(raw, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return "共通"
            If String.Equals(s, "ロケ", StringComparison.OrdinalIgnoreCase) Then Return "その他"
            For Each c In TemplateCategories
                If String.Equals(c, s, StringComparison.OrdinalIgnoreCase) Then Return c
            Next
            Return "共通"
        End Function

        ''' <summary>
        ''' 既定値・定型文一覧について対象の値または情報を取得する。
        ''' </summary>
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
                            "{撮影者名}と申します。" & nl &
                            "このたびは先日の「{イベント名}（{撮影日}）」にて、{衣装}のお写真を撮影させて頂きましてありがとうございました。" & nl & nl &
                            "お写真の準備ができましたので送付させていただきます。" & nl &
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
                            "こんばんは、{撮影者名}です。" & nl &
                            "先日は「{イベント名}（{撮影日}）」での個撮、ありがとうございました！" & nl &
                            "{衣装}、とても素敵でした。" & nl & nl &
                            "お写真の準備ができましたのでお送りいたします。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl &
                            "またご一緒できる機会がありましたらよろしくお願いします！"
                },
                New MessageTemplateItem() With {
                    .Id = "tpl_default_group",
                    .Name = "併せ用（標準）",
                    .Category = "併せ",
                    .IsDefault = True,
                    .Body = "{名前}様" & nl & nl &
                            "こんばんは、{撮影者名}です。" & nl &
                            "先日の「{イベント名}（{撮影日}）」の併せでは、撮影させて頂きましてありがとうございました！" & nl &
                            "皆さまとの撮影、とても楽しかったです。" & nl & nl &
                            "お写真の準備ができましたので、{衣装}のお写真をお送りいたします。" & nl &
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
                            "こんばんは、{撮影者名}です。" & nl &
                            "先日は「{イベント名}（{撮影日}）」での撮影、ありがとうございました！" & nl & nl &
                            "{衣装}のお写真の準備ができましたので送付させていただきます。" & nl &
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
                            "{撮影者名}と申します。" & nl &
                            "先日は「{イベント名}（{撮影日}）」にて撮影させて頂きましてありがとうございました。" & nl & nl &
                            "お写真の準備ができましたので送付させていただきます。" & nl &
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
                            "{撮影者名}と申します。" & nl &
                            "このたびは先日の「{イベント名}（{撮影日}）」にて撮影させて頂きましてありがとうございました。" & nl & nl &
                            "お写真の準備ができましたので送付させていただきます。" & nl &
                            "{データリンク}" & nl & nl &
                            "{MEGAコメント}" & nl & nl &
                            "なお、お写真の扱いはご自由にされて構いませんが、SNS等に公開される際はタグや撮影者名などを付けて頂けると幸いです。" & nl &
                            "あわせて、もし宜しければ厳選頂いてこちらでも公開できる状態のお写真を頂けると嬉しいです。" & nl & nl &
                            "またの機会がありましたらよろしくお願いします。"
                }
            }
        End Function

        ''' <summary>
        ''' 旧形式・単体・既定値・定型文テンプレートが条件を満たすかどうかを判定する。
        ''' </summary>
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

        ''' <summary>
        ''' 欠損・既定値・定型文一覧について複数データを統合・マージする。
        ''' </summary>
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

        ''' <summary>
        ''' 既定値・定型文テンプレート・撮影区分について項目を選択状態にする。
        ''' </summary>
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

        ''' <summary>
        ''' 既定値・MEGA・Comment・プリセット一覧について対象の値または情報を取得する。
        ''' </summary>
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

        ''' <summary>
        ''' ストアについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Public Shared Function LoadStore(filePath As String) As MessageTemplateStore
            Return LoadStoreFromJsonOnly(filePath)
        End Function

        ''' <summary>
        ''' ストア・JSON・Onlyについて読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadStoreFromJsonOnly(filePath As String) As MessageTemplateStore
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
                AppLogger.WriteError("MessageTemplateService", ex, "LoadStoreFromJsonOnly")
            End Try
            Return store
        End Function

        ''' <summary>
        ''' SQLite の message_templates テーブルから定型文ストアを読み込みます。
        ''' テーブルが空の場合は既存 message_templates.json（または既定テンプレート）を自動移行してから返します。
        ''' </summary>
        Public Shared Function LoadStore(cfg As AppConfig) As MessageTemplateStore
            If cfg Is Nothing Then Return LoadStoreFromJsonOnly("")
            Try
                SqliteDbService.EnsureDatabaseReady(cfg)
                Dim loadedTemplates As New List(Of MessageTemplateItem)()
                Dim megaJson As String = ""
                Dim defMegaId As String = ""

                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT template_key, name, category, is_default, body FROM message_templates ORDER BY sort_order ASC, id ASC;"
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                loadedTemplates.Add(New MessageTemplateItem() With {
                                    .Id = SqliteDbService.ReadStr(r, 0),
                                    .Name = SqliteDbService.ReadStr(r, 1),
                                    .Category = NormalizeTemplateCategory(SqliteDbService.ReadStr(r, 2)),
                                    .IsDefault = (SqliteDbService.ReadInt(r, 3) <> 0),
                                    .Body = EncodingHelper.NormalizeCrlf(SqliteDbService.ReadStr(r, 4))
                                })
                            End While
                        End Using
                    End Using
                    megaJson = SqliteDbService.GetMetaValue(conn, "mega_comment_presets_json")
                    defMegaId = SqliteDbService.GetMetaValue(conn, "default_mega_comment_id")
                End Using

                If loadedTemplates.Count = 0 Then
                    Dim migrated As MessageTemplateStore = LoadStoreFromJsonOnly(cfg.MessageTemplatesPath)
                    SaveStoreToDb(cfg, migrated)
                    Return migrated
                End If

                Dim store As New MessageTemplateStore() With {
                    .Templates = loadedTemplates,
                    .MegaCommentPresets = GetDefaultMegaCommentPresets(),
                    .DefaultMegaCommentId = "mega_balance"
                }
                If Not String.IsNullOrWhiteSpace(megaJson) Then
                    Try
                        Dim parsedPresets As List(Of MegaCommentPreset) = JsonSerializer.Deserialize(Of List(Of MegaCommentPreset))(megaJson, _jsonOpts)
                        If parsedPresets IsNot Nothing AndAlso parsedPresets.Count > 0 Then
                            For Each mp In parsedPresets
                                If mp Is Nothing Then Continue For
                                mp.Body = EncodingHelper.NormalizeCrlf(If(mp.Body, ""))
                            Next
                            store.MegaCommentPresets = parsedPresets
                        End If
                    Catch
                    End Try
                End If
                If Not String.IsNullOrWhiteSpace(defMegaId) AndAlso
                   store.MegaCommentPresets.Any(Function(p) String.Equals(p.Id, defMegaId, StringComparison.OrdinalIgnoreCase)) Then
                    store.DefaultMegaCommentId = defMegaId
                End If
                Return store
            Catch ex As Exception
                AppLogger.WriteError("MessageTemplateService", ex, "LoadStore(AppConfig)")
                Return LoadStoreFromJsonOnly(cfg.MessageTemplatesPath)
            End Try
        End Function

        ''' <summary>
        ''' ストア・SQLite DBについて現在の内容を保存する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Sub SaveStoreToDb(cfg As AppConfig, store As MessageTemplateStore)
            If cfg Is Nothing OrElse store Is Nothing Then Return
            If store.Templates Is Nothing Then store.Templates = New List(Of MessageTemplateItem)()
            For Each t In store.Templates
                If t Is Nothing Then Continue For
                If String.IsNullOrWhiteSpace(t.Id) Then t.Id = Guid.NewGuid().ToString("N")
                t.Category = NormalizeTemplateCategory(t.Category)
                t.Body = EncodingHelper.NormalizeCrlf(If(t.Body, ""))
            Next
            If store.MegaCommentPresets Is Nothing OrElse store.MegaCommentPresets.Count = 0 Then
                store.MegaCommentPresets = GetDefaultMegaCommentPresets()
            End If

            SqliteDbService.EnsureDatabaseReady(cfg)
            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    Using cmdDel As SqliteCommand = conn.CreateCommand()
                        cmdDel.Transaction = tx
                        cmdDel.CommandText = "DELETE FROM message_templates;"
                        cmdDel.ExecuteNonQuery()
                    End Using

                    Dim sortOrder As Integer = 1
                    Dim nowStr As String = SqliteDbService.NowIso()
                    For Each t In store.Templates
                        If t Is Nothing Then Continue For
                        Using cmdIns As SqliteCommand = conn.CreateCommand()
                            cmdIns.Transaction = tx
                            cmdIns.CommandText =
                                "INSERT INTO message_templates (template_key, name, category, is_default, body, sort_order, updated_at) " &
                                "VALUES (@tk, @nm, @cat, @def, @body, @so, @ua);"
                            cmdIns.Parameters.AddWithValue("@tk", If(t.Id, Guid.NewGuid().ToString("N")))
                            cmdIns.Parameters.AddWithValue("@nm", If(t.Name, "").Trim())
                            cmdIns.Parameters.AddWithValue("@cat", NormalizeTemplateCategory(t.Category))
                            cmdIns.Parameters.AddWithValue("@def", If(t.IsDefault, 1, 0))
                            cmdIns.Parameters.AddWithValue("@body", EncodingHelper.NormalizeCrlf(If(t.Body, "")))
                            cmdIns.Parameters.AddWithValue("@so", sortOrder)
                            cmdIns.Parameters.AddWithValue("@ua", nowStr)
                            cmdIns.ExecuteNonQuery()
                        End Using
                        sortOrder += 1
                    Next

                    Dim megaJson As String = JsonSerializer.Serialize(store.MegaCommentPresets, _jsonOpts)
                    SqliteDbService.SetMetaValue(conn, "mega_comment_presets_json", megaJson, tx)
                    SqliteDbService.SetMetaValue(conn, "default_mega_comment_id", If(store.DefaultMegaCommentId, "mega_balance"), tx)
                    tx.Commit()
                End Using
            End Using
        End Sub

        ''' <summary>
        ''' 定型文ストアを SQLite（message_templates）へ保存します（元の JSON は削除せず任意バックアップとして維持）。
        ''' </summary>
        Public Shared Sub SaveStore(cfg As AppConfig, store As MessageTemplateStore)
            If cfg Is Nothing OrElse store Is Nothing Then Return
            SaveStoreToDb(cfg, store)
        End Sub

        ''' <summary>
        ''' ストアについて現在の内容を保存する。
        ''' </summary>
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

        ''' <summary>
        ''' ギガファイル便・共有リンク・状態（GigaFileLinkState）を表す列挙型。
        ''' </summary>
        Public Enum GigaFileLinkState
            Missing = 0
            Valid = 1
            Expired = 2
        End Enum

        ''' <summary>
        ''' Parse・ギガファイル便・有効期限・撮影日について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Public Shared Function TryParseGigaFileExpiryDate(rawExpiry As String, ByRef parsedDate As DateTime?) As Boolean
            parsedDate = Nothing
            Dim s As String = If(rawExpiry, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return False
            Dim mDate As Match = Regex.Match(s, "(\d{4})[/\-\.年](\d{1,2})[/\-\.月](\d{1,2})")
            If mDate.Success Then
                Try
                    Dim dt As New DateTime(Integer.Parse(mDate.Groups(1).Value), Integer.Parse(mDate.Groups(2).Value), Integer.Parse(mDate.Groups(3).Value))
                    parsedDate = dt.Date
                    Return True
                Catch
                    Return False
                End Try
            End If
            Return False
        End Function

        ''' <summary>
        ''' ギガファイル便・ステータスが条件やスコアを評価する。
        ''' </summary>
        Public Shared Function EvaluateGigaFileStatus(doc As PhotoInfoDocument, ByRef parsedExpiry As DateTime?) As GigaFileLinkState
            parsedExpiry = Nothing
            If doc Is Nothing OrElse String.IsNullOrWhiteSpace(doc.GigaFileLink) Then
                Return GigaFileLinkState.Missing
            End If
            If TryParseGigaFileExpiryDate(doc.GigaFileExpiry, parsedExpiry) AndAlso parsedExpiry.HasValue Then
                If parsedExpiry.Value.Date < DateTime.Today Then
                    Return GigaFileLinkState.Expired
                End If
                Return GigaFileLinkState.Valid
            End If
            ' URLがあり保持期限テキストが空欄または解析不能な場合は有効として再利用
            Return GigaFileLinkState.Valid
        End Function

        ''' <summary>
        ''' ギガファイル便・ステータス・バッジについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatGigaFileStatusBadge(doc As PhotoInfoDocument) As String
            Dim expDt As DateTime? = Nothing
            Dim st As GigaFileLinkState = EvaluateGigaFileStatus(doc, expDt)
            Select Case st
                Case GigaFileLinkState.Missing
                    Return "未作成"
                Case GigaFileLinkState.Expired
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
        ''' ギガファイル便・有効期限・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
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

        ''' <summary>
        ''' 送付メッセージについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildMessage(templateBody As String, recipientName As String, recipientX As String, records As List(Of ComposerFolderRecord), useMega As Boolean, megaCommentBody As String, dlPassword As String, expiryText As String, Optional photographerName As String = "") As String
            Return BuildMessage(templateBody, recipientName, recipientX, records, includeMega:=useMega, includeGigaFile:=Not useMega, megaCommentBody:=megaCommentBody, dlPassword:=dlPassword, expiryText:=expiryText, photographerName:=photographerName)
        End Function

        ''' <summary>
        ''' 送付メッセージについて必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function BuildMessage(templateBody As String, recipientName As String, recipientX As String, records As List(Of ComposerFolderRecord), includeMega As Boolean, includeGigaFile As Boolean, megaCommentBody As String, dlPassword As String, expiryText As String, Optional includePicolin As Boolean = False, Optional picolinPassword As String = "", Optional picolinExpiryText As String = "", Optional photographerName As String = "", Optional includeGoogleDrive As Boolean = False) As String
            Dim firstDoc As PhotoInfoDocument = If(records IsNot Nothing AndAlso records.Count > 0 AndAlso records(0) IsNot Nothing AndAlso records(0).PhotoInfo IsNot Nothing, records(0).PhotoInfo, New PhotoInfoDocument())
            Dim resolvedShootDate As String = If(firstDoc.ShootDate, "").Trim()
            Dim resolvedCategory As String = If(firstDoc.Category, "").Trim()
            Dim resolvedEventName As String = If(firstDoc.EventName, "").Trim()
            If records IsNot Nothing Then
                For Each rec In records
                    If rec Is Nothing OrElse rec.PhotoInfo Is Nothing Then Continue For
                    If String.IsNullOrWhiteSpace(resolvedShootDate) AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.ShootDate) Then
                        resolvedShootDate = rec.PhotoInfo.ShootDate.Trim()
                    End If
                    If String.IsNullOrWhiteSpace(resolvedCategory) AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.Category) Then
                        resolvedCategory = rec.PhotoInfo.Category.Trim()
                    End If
                    If String.IsNullOrWhiteSpace(resolvedEventName) AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.EventName) Then
                        resolvedEventName = rec.PhotoInfo.EventName.Trim()
                    End If
                Next
            End If
            Dim normX As String = PhotoInfoService.NormalizeXAccount(recipientX)
            Dim xUrl As String = PhotoInfoService.BuildXUrl(normX)
            Dim dateDisp As String = FormatShootDateDisplay(resolvedShootDate)

            Dim costumes As New List(Of String)()
            Dim cleanRecName As String = If(recipientName, "").Trim()
            Dim cleanPhotoName As String = If(photographerName, "").Trim()
            Dim hasRecipientFilter As Boolean = (Not String.IsNullOrWhiteSpace(cleanRecName) OrElse Not String.IsNullOrWhiteSpace(normX))
            If records IsNot Nothing Then
                If hasRecipientFilter Then
                    For Each rec In records
                        If rec Is Nothing OrElse rec.PhotoInfo Is Nothing OrElse rec.PhotoInfo.Persons Is Nothing Then Continue For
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
                        If rec Is Nothing OrElse rec.PhotoInfo Is Nothing OrElse rec.PhotoInfo.Persons Is Nothing Then Continue For
                        For Each p In rec.PhotoInfo.Persons
                            If Not String.IsNullOrWhiteSpace(p.CostumeOrChar) AndAlso Not costumes.Contains(p.CostumeOrChar) Then
                                costumes.Add(p.CostumeOrChar)
                            End If
                        Next
                    Next
                End If
            End If

            Dim costumeDisp As String = String.Join(" / ", costumes)
            Dim effectiveMegaComment As String = If(includeMega, EncodingHelper.NormalizeCrlf(If(megaCommentBody, "").Trim()), "")

            Dim body As String = EncodingHelper.NormalizeCrlf(If(templateBody, ""))
            If String.IsNullOrWhiteSpace(body) Then
                Dim fallbackTpl As MessageTemplateItem = GetDefaultTemplates().Last()
                body = fallbackTpl.Body
            End If

            Dim hasMegaPlaceholder As Boolean = body.Contains("{MEGAコメント}")
            Dim linkBlock As String = BuildDataLinkBlock(records, includeMega, includeGigaFile, dlPassword, expiryText, recipientName, recipientX, effectiveMegaComment, Not hasMegaPlaceholder, includePicolin, picolinPassword, picolinExpiryText, includeGoogleDrive)
            Dim googleDriveUrls As New List(Of String)()
            If includeGoogleDrive AndAlso records IsNot Nothing Then
                For Each rec In records
                    If rec Is Nothing OrElse rec.PhotoInfo Is Nothing Then Continue For
                    Dim gdUrl As String = If(rec.PhotoInfo.GoogleDriveLink, "").Trim()
                    If Not String.IsNullOrWhiteSpace(gdUrl) AndAlso Not googleDriveUrls.Contains(gdUrl, StringComparer.OrdinalIgnoreCase) Then
                        googleDriveUrls.Add(gdUrl)
                    End If
                Next
            End If
            Dim googleDriveUrlText As String = String.Join(ControlChars.CrLf, googleDriveUrls)

            ' {撮影者名} が未設定のときに名乗り文が不自然にならないよう自然整形
            If String.IsNullOrWhiteSpace(cleanPhotoName) Then
                body = Regex.Replace(body, "(?m)^[ \t]*\{撮影者名\}と申します。[ \t]*\r?\n?", "")
                body = body.Replace("、{撮影者名}です。", "。") _
                           .Replace("，{撮影者名}です。", "。")
                body = Regex.Replace(body, "(?m)^[ \t]*\{撮影者名\}です。[ \t]*\r?\n?", "")
                body = body.Replace("{撮影者名}", "")
            Else
                body = body.Replace("{撮影者名}", cleanPhotoName)
            End If

            ' {衣装} が空欄のときに既定テンプレートの助詞・単独行が崩れないよう自然整形
            If String.IsNullOrWhiteSpace(costumeDisp) Then
                body = body.Replace("にて、{衣装}のお写真を", "にて") _
                           .Replace("、{衣装}のお写真を", "お写真を") _
                           .Replace("{衣装}のお写真が", "お写真が") _
                           .Replace("{衣装}のお写真の", "お写真の")
                body = Regex.Replace(body, "(?m)^[ \t]*\{衣装\}、とても素敵でした。\r?\n?", "")
            End If

            ' {イベント名} が本当に未設定の場合のみ、空括弧「（2026/12/20）」にならないよう整形
            If String.IsNullOrWhiteSpace(resolvedEventName) Then
                body = body.Replace("「{イベント名}（{撮影日}）」", If(String.IsNullOrWhiteSpace(dateDisp), "", "「{撮影日}」")) _
                           .Replace("「{イベント名}({撮影日})」", If(String.IsNullOrWhiteSpace(dateDisp), "", "「{撮影日}」"))
            End If

            body = body.Replace("{名前}", cleanRecName) _
                       .Replace("{Xアカウント}", normX) _
                       .Replace("{X_URL}", xUrl) _
                       .Replace("{撮影日}", dateDisp) _
                       .Replace("{撮影区分}", resolvedCategory) _
                       .Replace("{イベント名}", resolvedEventName) _
                       .Replace("{衣装}", costumeDisp) _
                       .Replace("{データリンク}", linkBlock)

            If body.Contains("{GoogleドライブURL}") Then
                If String.IsNullOrWhiteSpace(googleDriveUrlText) Then
                    body = Regex.Replace(body, "(?m)^[ \t]*\{GoogleドライブURL\}[ \t]*\r?\n?", "")
                    body = body.Replace("{GoogleドライブURL}", "")
                Else
                    body = body.Replace("{GoogleドライブURL}", googleDriveUrlText)
                End If
            End If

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

        ''' <summary>
        ''' Shoot・撮影日・表示について表示用・出力用の書式へ整形する。
        ''' </summary>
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

        ''' <summary>
        ''' フォルダ・共有リンク・エントリ（FolderLinkEntry）を表すクラス。
        ''' </summary>
        Private Class FolderLinkEntry
            Public Property Record As ComposerFolderRecord
            Public Property MegaUrl As String = ""
            Public Property GoogleDriveUrl As String = ""
            Public Property GigaUrls As List(Of String) = New List(Of String)()
            Public Property PicolinUrls As List(Of String) = New List(Of String)()
            Public Property IsMulti As Boolean
            Public Property MultiHeadingBase As String = ""
        End Class

        ''' <summary>
        ''' 複数・被写体（人物）・フォルダ・Headingについて必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function BuildMultiPersonFolderHeading(persons As List(Of PersonEntry), Optional fallbackFolderName As String = "") As String
            Dim tokens As New List(Of String)()
            If persons IsNot Nothing Then
                For Each p In persons
                    If p Is Nothing Then Continue For
                    Dim pChar As String = If(p.CostumeOrChar, "").Trim()
                    Dim pAcct As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                    Dim pName As String = If(p.Name, "").Trim()
                    If String.IsNullOrWhiteSpace(pChar) AndAlso String.IsNullOrWhiteSpace(pAcct) AndAlso String.IsNullOrWhiteSpace(pName) Then
                        Continue For
                    End If

                    If Not String.IsNullOrWhiteSpace(pChar) AndAlso Not String.IsNullOrWhiteSpace(pAcct) Then
                        tokens.Add(pChar & "（" & pAcct & "）")
                    ElseIf Not String.IsNullOrWhiteSpace(pChar) AndAlso Not String.IsNullOrWhiteSpace(pName) Then
                        tokens.Add(pChar & "（" & pName & "）")
                    ElseIf Not String.IsNullOrWhiteSpace(pChar) Then
                        tokens.Add(pChar)
                    ElseIf Not String.IsNullOrWhiteSpace(pName) AndAlso Not String.IsNullOrWhiteSpace(pAcct) Then
                        tokens.Add(pName & "（" & pAcct & "）")
                    ElseIf Not String.IsNullOrWhiteSpace(pAcct) Then
                        tokens.Add(pAcct)
                    Else
                        tokens.Add(pName)
                    End If
                Next
            End If
            If tokens.Count > 0 Then
                Return String.Join("、", tokens)
            End If
            Return If(fallbackFolderName, "").Trim()
        End Function

        ''' <summary>
        ''' Data・共有リンク・ブロックについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildDataLinkBlock(records As List(Of ComposerFolderRecord), useMega As Boolean, dlPassword As String, expiryText As String, Optional recipientName As String = "", Optional recipientX As String = "", Optional megaCommentText As String = "", Optional appendMegaComment As Boolean = False) As String
            Return BuildDataLinkBlock(records, includeMega:=useMega, includeGigaFile:=Not useMega, dlPassword:=dlPassword, expiryText:=expiryText, recipientName:=recipientName, recipientX:=recipientX, megaCommentText:=megaCommentText, appendMegaComment:=appendMegaComment)
        End Function

        ''' <summary>
        ''' Data・共有リンク・ブロックについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildDataLinkBlock(records As List(Of ComposerFolderRecord), includeMega As Boolean, includeGigaFile As Boolean, dlPassword As String, expiryText As String, Optional recipientName As String = "", Optional recipientX As String = "", Optional megaCommentText As String = "", Optional appendMegaComment As Boolean = False, Optional includePicolin As Boolean = False, Optional picolinPassword As String = "", Optional picolinExpiryText As String = "", Optional includeGoogleDrive As Boolean = False) As String
            Dim sb As New StringBuilder()
            If records IsNot Nothing AndAlso records.Count > 0 Then
                Dim entries As New List(Of FolderLinkEntry)()

                For Each rec In records
                    If rec Is Nothing OrElse rec.PhotoInfo Is Nothing Then Continue For
                    Dim validPCount As Integer = 0
                    If rec.PhotoInfo.Persons IsNot Nothing Then
                        For Each p In rec.PhotoInfo.Persons
                            If p IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar)) Then
                                validPCount += 1
                            End If
                        Next
                    End If
                    Dim isMulti As Boolean = (validPCount >= 2)

                    Dim megaUrl As String = If(includeMega, If(rec.PhotoInfo.MegaLink, "").Trim(), "")
                    Dim googleDriveUrl As String = If(includeGoogleDrive, If(rec.PhotoInfo.GoogleDriveLink, "").Trim(), "")
                    Dim gigaUrls As New List(Of String)()
                    If includeGigaFile Then
                        Dim rawGiga As String = If(rec.PhotoInfo.GigaFileLink, "").Trim()
                        If Not String.IsNullOrWhiteSpace(rawGiga) Then
                            For Each part In rawGiga.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                                Dim tp As String = part.Trim()
                                If Not String.IsNullOrWhiteSpace(tp) Then gigaUrls.Add(tp)
                            Next
                        End If
                    End If

                    Dim picolinUrls As New List(Of String)()
                    If includePicolin Then
                        Dim rawPico As String = If(rec.PhotoInfo.PicolinLink, "").Trim()
                        If Not String.IsNullOrWhiteSpace(rawPico) Then
                            For Each part In rawPico.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                                Dim tp As String = part.Trim()
                                If Not String.IsNullOrWhiteSpace(tp) Then picolinUrls.Add(tp)
                            Next
                        End If
                    End If

                    If String.IsNullOrWhiteSpace(megaUrl) AndAlso String.IsNullOrWhiteSpace(googleDriveUrl) AndAlso gigaUrls.Count = 0 AndAlso picolinUrls.Count = 0 Then Continue For

                    entries.Add(New FolderLinkEntry() With {
                        .Record = rec,
                        .MegaUrl = megaUrl,
                        .GoogleDriveUrl = googleDriveUrl,
                        .GigaUrls = gigaUrls,
                        .PicolinUrls = picolinUrls,
                        .IsMulti = isMulti,
                        .MultiHeadingBase = If(isMulti, BuildMultiPersonFolderHeading(rec.PhotoInfo.Persons, rec.FolderName), "")
                    })
                Next

                ' 2フォルダ以上のときのみ見出しを付与：
                ' - 1人フォルダ: 1件のみなら「個人」、2件以上なら「個人1」「個人2」...
                ' - 複数人フォルダ: キャラ名（アカウント名）を「、」区切り（同じキャラ構成パターンが2件以上ある場合のみ末尾に「 1」「 2」...）
                Dim showFolderHeaders As Boolean = (entries.Count >= 2)
                Dim totalSoloCount As Integer = 0
                Dim multiPatternTotals As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

                If showFolderHeaders Then
                    For Each e In entries
                        If Not e.IsMulti Then
                            totalSoloCount += 1
                        Else
                            Dim key As String = If(e.MultiHeadingBase, "").Trim()
                            Dim curCnt As Integer = 0
                            multiPatternTotals.TryGetValue(key, curCnt)
                            multiPatternTotals(key) = curCnt + 1
                        End If
                    Next
                End If

                Dim soloIndex As Integer = 0
                Dim multiPatternSeen As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)

                For Each entry In entries
                    If sb.Length > 0 Then sb.AppendLine()

                    If showFolderHeaders Then
                        If Not entry.IsMulti Then
                            soloIndex += 1
                            If totalSoloCount >= 2 Then
                                sb.AppendLine("個人" & soloIndex.ToString())
                            Else
                                sb.AppendLine("個人")
                            End If
                        Else
                            Dim baseHead As String = If(entry.MultiHeadingBase, "").Trim()
                            Dim totalForPattern As Integer = 0
                            multiPatternTotals.TryGetValue(baseHead, totalForPattern)
                            If totalForPattern >= 2 Then
                                Dim seq As Integer = 0
                                multiPatternSeen.TryGetValue(baseHead, seq)
                                seq += 1
                                multiPatternSeen(baseHead) = seq
                                sb.AppendLine(baseHead & " " & seq.ToString())
                            Else
                                sb.AppendLine(baseHead)
                            End If
                        End If
                    End If

                    Dim hasMega As Boolean = Not String.IsNullOrWhiteSpace(entry.MegaUrl)
                    Dim hasGoogleDrive As Boolean = Not String.IsNullOrWhiteSpace(entry.GoogleDriveUrl)
                    Dim hasGiga As Boolean = (entry.GigaUrls IsNot Nothing AndAlso entry.GigaUrls.Count > 0)
                    Dim hasPicolin As Boolean = (entry.PicolinUrls IsNot Nothing AndAlso entry.PicolinUrls.Count > 0)
                    Dim enabledServices As Integer = If(includeMega, 1, 0) + If(includeGoogleDrive, 1, 0) + If(includeGigaFile, 1, 0) + If(includePicolin, 1, 0)
                    Dim labelServices As Boolean = (enabledServices >= 2)

                    If hasMega Then
                        If labelServices Then
                            sb.AppendLine("MEGA：" & entry.MegaUrl)
                        Else
                            sb.AppendLine(entry.MegaUrl)
                        End If
                    End If

                    If hasGoogleDrive Then
                        If labelServices Then
                            sb.AppendLine("Googleドライブ：" & entry.GoogleDriveUrl)
                        Else
                            sb.AppendLine(entry.GoogleDriveUrl)
                        End If
                    End If

                    If hasGiga Then
                        For gi As Integer = 0 To entry.GigaUrls.Count - 1
                            If labelServices Then
                                Dim prefix As String = If(entry.GigaUrls.Count > 1, String.Format("ギガファイル便{0}：", gi + 1), "ギガファイル便：")
                                sb.AppendLine(prefix & entry.GigaUrls(gi))
                            Else
                                sb.AppendLine(entry.GigaUrls(gi))
                            End If
                        Next
                        Dim pw As String = If(Not String.IsNullOrWhiteSpace(dlPassword), dlPassword.Trim(), If(entry.Record.PhotoInfo.DlPassword, "").Trim())
                        Dim rawExp As String = If(Not String.IsNullOrWhiteSpace(expiryText), expiryText.Trim(), If(entry.Record.PhotoInfo.GigaFileExpiry, "").Trim())
                        Dim exp As String = FormatGigaFileExpiryText(rawExp)
                        If Not String.IsNullOrWhiteSpace(pw) Then sb.AppendLine("DLパスワード：" & pw)
                        If Not String.IsNullOrWhiteSpace(exp) Then sb.AppendLine("保持期間：" & exp)
                    End If

                    If hasPicolin Then
                        For pi As Integer = 0 To entry.PicolinUrls.Count - 1
                            If labelServices Then
                                Dim prefix As String = If(entry.PicolinUrls.Count > 1, String.Format("Picolin{0}：", pi + 1), "Picolin：")
                                sb.AppendLine(prefix & entry.PicolinUrls(pi))
                            Else
                                sb.AppendLine(entry.PicolinUrls(pi))
                            End If
                        Next
                        Dim ppw As String = If(Not String.IsNullOrWhiteSpace(picolinPassword), picolinPassword.Trim(), If(entry.Record.PhotoInfo.PicolinPassword, "").Trim())
                        Dim rawPExp As String = If(Not String.IsNullOrWhiteSpace(picolinExpiryText), picolinExpiryText.Trim(), If(entry.Record.PhotoInfo.PicolinExpiry, "").Trim())
                        Dim pexp As String = FormatGigaFileExpiryText(rawPExp)
                        If Not String.IsNullOrWhiteSpace(ppw) Then sb.AppendLine("DLパスワード：" & ppw)
                        If Not String.IsNullOrWhiteSpace(pexp) Then sb.AppendLine("保持期間：" & pexp)
                    End If
                Next
            End If

            Dim resultText As String = sb.ToString().TrimEnd()
            If includeMega AndAlso appendMegaComment AndAlso Not String.IsNullOrWhiteSpace(megaCommentText) Then
                Dim trimmedCmt As String = EncodingHelper.NormalizeCrlf(megaCommentText.Trim())
                If String.IsNullOrWhiteSpace(resultText) Then
                    resultText = trimmedCmt
                Else
                    resultText &= ControlChars.CrLf & ControlChars.CrLf & trimmedCmt
                End If
            End If

            Return resultText
        End Function
    End Class

End Namespace
