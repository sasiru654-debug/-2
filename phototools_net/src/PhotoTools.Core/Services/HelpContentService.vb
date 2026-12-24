Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 HelpContentService.vb
'   アプリ内ヘルプセンターおよびブラウザ表示用の完全版 HTML マニュアルのトピック本文を定義・生成するヘルプコンテンツサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Net
Imports System.Text
Imports PhotoTools.Core.Infrastructure

Namespace Services

    ''' <summary>
    ''' ヘルプ・詳細・セクション（HelpDetailSection）を表すクラス。
    ''' </summary>
    Public Class HelpDetailSection
        Public Property Heading As String = ""
        Public Property Body As String = ""
    End Class

    ''' <summary>
    ''' ヘルプ・トピック（HelpTopic）を表すクラス。
    ''' </summary>
    Public Class HelpTopic
        Public Property Id As String = ""
        Public Property NumberLabel As String = ""
        Public Property Title As String = ""
        Public Property ShortTitle As String = ""
        Public Property Keywords As String = ""
        Public Property QuickSummary As String = ""
        Public Property QuickSteps As New List(Of String)()
        Public Property QuickTips As New List(Of String)()
        Public Property DetailedSections As New List(Of HelpDetailSection)()

        ''' <summary>
        ''' デバッグや一覧表示向けの文字列表現を返す。
        ''' </summary>
        Public Overrides Function ToString() As String
            If String.IsNullOrWhiteSpace(NumberLabel) Then Return ShortTitle
            Return NumberLabel & " " & ShortTitle
        End Function
    End Class

    ''' <summary>
    ''' PhotoTools 内蔵ヘルプ（簡易ヘルプ ＋ 詳細マニュアル説明書 ＋ オフラインHTML生成）サービス。
    ''' </summary>
    Public NotInheritable Class HelpContentService
        ''' <summary>
        ''' 静的ユーティリティクラス HelpContentService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const TopicOverview As String = "overview"
        Public Const TopicMaster As String = "master"
        Public Const TopicWorkflow As String = "workflow"
        Public Const TopicImportSort As String = "import_sort"
        Public Const TopicPhotoInfo As String = "photo_info"
        Public Const TopicMessageComposer As String = "message_composer"
        Public Const TopicMessageTemplate As String = "message_template"
        Public Const TopicGigaFile As String = "gigafile"
        Public Const TopicMega As String = "mega"
        Public Const TopicGoogleDrive As String = "google_drive"
        Public Const TopicPhotoStats As String = "photo_stats"
        Public Const TopicLedgerModels As String = "ledger_models"
        Public Const TopicSettings As String = "settings"
        Public Const TopicAboutUpdate As String = "about_update"
        Public Const TopicFaq As String = "faq"

        Private Shared _cachedTopics As List(Of HelpTopic) = Nothing

        ''' <summary>
        ''' 全体・Topicsについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetAllTopics() As List(Of HelpTopic)
            If _cachedTopics Is Nothing Then
                _cachedTopics = BuildTopics()
            End If
            Return _cachedTopics
        End Function

        ''' <summary>
        ''' トピック・Idについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetTopicById(topicId As String) As HelpTopic
            Dim list As List(Of HelpTopic) = GetAllTopics()
            If String.IsNullOrWhiteSpace(topicId) Then Return list(0)
            Dim hit As HelpTopic = list.FirstOrDefault(Function(t) String.Equals(t.Id, topicId.Trim(), StringComparison.OrdinalIgnoreCase))
            Return If(hit, list(0))
        End Function

        ''' <summary>
        ''' Topicsが条件に基づいて検索を実行する。
        ''' </summary>
        Public Shared Function SearchTopics(query As String) As List(Of HelpTopic)
            Dim all As List(Of HelpTopic) = GetAllTopics()
            If String.IsNullOrWhiteSpace(query) Then Return New List(Of HelpTopic)(all)

            Dim tokens As String() = query.Trim().Split(New Char() {" "c, "　"c}, StringSplitOptions.RemoveEmptyEntries)
            If tokens.Length = 0 Then Return New List(Of HelpTopic)(all)

            Dim matched As New List(Of HelpTopic)()
            For Each t As HelpTopic In all
                Dim haystack As String = BuildSearchableText(t)
                Dim ok As Boolean = True
                For Each tk As String In tokens
                    If haystack.IndexOf(tk, StringComparison.OrdinalIgnoreCase) < 0 Then
                        ok = False
                        Exit For
                    End If
                Next
                If ok Then matched.Add(t)
            Next
            Return matched
        End Function

        ''' <summary>
        ''' Searchable・文字列について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildSearchableText(t As HelpTopic) As String
            Dim sb As New StringBuilder()
            sb.AppendLine(t.Title)
            sb.AppendLine(t.ShortTitle)
            sb.AppendLine(t.Keywords)
            sb.AppendLine(t.QuickSummary)
            For Each s As String In t.QuickSteps
                sb.AppendLine(s)
            Next
            For Each tip As String In t.QuickTips
                sb.AppendLine(tip)
            Next
            For Each sec As HelpDetailSection In t.DetailedSections
                sb.AppendLine(sec.Heading)
                sb.AppendLine(sec.Body)
            Next
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' Generate・完全・マニュアル・HTMLに関する処理を実行する。
        ''' </summary>
        Public Shared Function GenerateFullManualHtml(currentVersionText As String) As String
            Dim topics As List(Of HelpTopic) = GetAllTopics()
            Dim ver As String = If(String.IsNullOrWhiteSpace(currentVersionText), "1.9.8.0", currentVersionText.Trim())
            Dim sb As New StringBuilder()

            sb.AppendLine("<!DOCTYPE html>")
            sb.AppendLine("<html lang=""ja"">")
            sb.AppendLine("<head>")
            sb.AppendLine("<meta charset=""utf-8"">")
            sb.AppendLine("<meta name=""viewport"" content=""width=device-width, initial-scale=1"">")
            sb.AppendLine("<title>PhotoTools 完全マニュアル説明書 (v" & WebUtility.HtmlEncode(ver) & ")</title>")
            sb.AppendLine("<style>")
            sb.AppendLine("  :root { --bg:#f8fafc; --card:#ffffff; --ink:#0f172a; --muted:#475569; --accent:#1d4ed8; --accent-soft:#eff6ff; --border:#e2e8f0; --header:#1e293b; }")
            sb.AppendLine("  * { box-sizing:border-box; }")
            sb.AppendLine("  body { margin:0; font-family:'Yu Gothic UI','Meiryo',sans-serif; background:var(--bg); color:var(--ink); line-height:1.75; }")
            sb.AppendLine("  .topbar { background:var(--header); color:#fff; padding:18px 28px; display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:12px; }")
            sb.AppendLine("  .topbar h1 { margin:0; font-size:20px; }")
            sb.AppendLine("  .topbar .meta { font-size:13px; color:#cbd5e1; }")
            sb.AppendLine("  .layout { display:grid; grid-template-columns:280px 1fr; max-width:1320px; margin:0 auto; }")
            sb.AppendLine("  nav { position:sticky; top:0; align-self:start; height:100vh; overflow-y:auto; background:#fff; border-right:1px solid var(--border); padding:18px 14px; }")
            sb.AppendLine("  nav input { width:100%; padding:8px 10px; border:1px solid #cbd5e1; border-radius:6px; font-size:13px; margin-bottom:12px; }")
            sb.AppendLine("  nav ul { list-style:none; margin:0; padding:0; }")
            sb.AppendLine("  nav li { margin-bottom:4px; }")
            sb.AppendLine("  nav a { display:block; padding:6px 10px; border-radius:6px; color:var(--ink); text-decoration:none; font-size:13px; }")
            sb.AppendLine("  nav a:hover { background:var(--accent-soft); color:var(--accent); }")
            sb.AppendLine("  main { padding:28px 34px 64px; }")
            sb.AppendLine("  section.chapter { background:var(--card); border:1px solid var(--border); border-radius:10px; padding:24px 28px; margin-bottom:24px; box-shadow:0 1px 2px rgba(15,23,42,.04); }")
            sb.AppendLine("  section.chapter h2 { margin:0 0 12px; font-size:20px; color:#0f172a; border-bottom:2px solid var(--accent); padding-bottom:6px; }")
            sb.AppendLine("  .quick-box { background:var(--accent-soft); border-left:4px solid var(--accent); border-radius:6px; padding:14px 18px; margin:12px 0 20px; }")
            sb.AppendLine("  .quick-box h3 { margin:0 0 6px; font-size:15px; color:#1e40af; }")
            sb.AppendLine("  .quick-box ol { margin:6px 0 8px 20px; padding:0; }")
            sb.AppendLine("  .tips { font-size:13px; color:#334155; margin:6px 0 0; }")
            sb.AppendLine("  .detail-block { margin-top:16px; }")
            sb.AppendLine("  .detail-block h3 { margin:0 0 6px; font-size:16px; color:#1e293b; }")
            sb.AppendLine("  .detail-block p { margin:0 0 10px; white-space:pre-line; font-size:14px; color:#1e293b; }")
            sb.AppendLine("  footer { text-align:center; color:var(--muted); font-size:13px; margin-top:24px; }")
            sb.AppendLine("  @media (max-width:860px) { .layout { grid-template-columns:1fr; } nav { position:static; height:auto; border-right:none; border-bottom:1px solid var(--border); } main { padding:18px; } }")
            sb.AppendLine("  @media print { nav, .no-print { display:none !important; } .layout { display:block; } section.chapter { break-inside:avoid; box-shadow:none; } }")
            sb.AppendLine("</style>")
            sb.AppendLine("</head>")
            sb.AppendLine("<body>")
            sb.AppendLine("<div class=""topbar"">")
            sb.AppendLine("  <h1>PhotoTools 簡易ガイド ＆ 詳細マニュアル説明書</h1>")
            sb.AppendLine("  <div class=""meta"">Version " & WebUtility.HtmlEncode(ver) & " ｜ 考案: さーしる ｜ 開発: Google AI Studio ｜ お問合せ: @sa__siru</div>")
            sb.AppendLine("</div>")
            sb.AppendLine("<div class=""layout"">")
            sb.AppendLine("  <nav>")
            sb.AppendLine("    <input id=""tocSearch"" type=""search"" placeholder=""章・キーワードで絞り込み..."" oninput=""filterManual()"">")
            sb.AppendLine("    <ul id=""tocList"">")
            For Each t As HelpTopic In topics
                sb.AppendLine("      <li data-id=""" & WebUtility.HtmlEncode(t.Id) & """><a href=""#" & WebUtility.HtmlEncode(t.Id) & """>" & WebUtility.HtmlEncode(t.ToString()) & "</a></li>")
            Next
            sb.AppendLine("    </ul>")
            sb.AppendLine("  </nav>")
            sb.AppendLine("  <main id=""manualBody"">")

            For Each t As HelpTopic In topics
                sb.AppendLine("    <section class=""chapter"" id=""" & WebUtility.HtmlEncode(t.Id) & """ data-keywords=""" & WebUtility.HtmlEncode((t.Title & " " & t.Keywords).ToLowerInvariant()) & """>")
                sb.AppendLine("      <h2>" & WebUtility.HtmlEncode(If(String.IsNullOrWhiteSpace(t.NumberLabel), t.Title, t.NumberLabel & " " & t.Title)) & "</h2>")
                sb.AppendLine("      <div class=""quick-box"">")
                sb.AppendLine("        <h3>簡易ヘルプ（要点・すぐわかる手順）</h3>")
                sb.AppendLine("        <p style=""margin:0 0 8px;"">" & WebUtility.HtmlEncode(t.QuickSummary) & "</p>")
                If t.QuickSteps.Count > 0 Then
                    sb.AppendLine("        <ol>")
                    For Each st As String In t.QuickSteps
                        sb.AppendLine("          <li>" & WebUtility.HtmlEncode(st) & "</li>")
                    Next
                    sb.AppendLine("        </ol>")
                End If
                If t.QuickTips.Count > 0 Then
                    sb.AppendLine("        <div class=""tips"">")
                    For Each tip As String In t.QuickTips
                        sb.AppendLine("          <div>・" & WebUtility.HtmlEncode(tip) & "</div>")
                    Next
                    sb.AppendLine("        </div>")
                End If
                sb.AppendLine("      </div>")

                For Each sec As HelpDetailSection In t.DetailedSections
                    sb.AppendLine("      <div class=""detail-block"">")
                    sb.AppendLine("        <h3>" & WebUtility.HtmlEncode(sec.Heading) & "</h3>")
                    sb.AppendLine("        <p>" & WebUtility.HtmlEncode(sec.Body) & "</p>")
                    sb.AppendLine("      </div>")
                Next
                sb.AppendLine("    </section>")
            Next

            sb.AppendLine("    <footer>PhotoTools v" & WebUtility.HtmlEncode(ver) & " — 考案: さーしる / 開発: Google AI Studio / お問合せ: <a href=""https://x.com/sa__siru"" target=""_blank"" rel=""noopener"">@sa__siru</a><br>無償配布ソフトウェア（本ソフトの利用によって生じた損害について作者は一切の責任を負いません）</footer>")
            sb.AppendLine("  </main>")
            sb.AppendLine("</div>")
            sb.AppendLine("<script>")
            sb.AppendLine("function filterManual(){")
            sb.AppendLine("  var q=(document.getElementById('tocSearch').value||'').trim().toLowerCase();")
            sb.AppendLine("  var secs=document.querySelectorAll('section.chapter');")
            sb.AppendLine("  secs.forEach(function(sec){")
            sb.AppendLine("    var hit=!q || sec.innerText.toLowerCase().indexOf(q)>=0 || (sec.getAttribute('data-keywords')||'').indexOf(q)>=0;")
            sb.AppendLine("    sec.style.display=hit?'':'none';")
            sb.AppendLine("    var li=document.querySelector('#tocList li[data-id=""'+sec.id+'""]');")
            sb.AppendLine("    if(li) li.style.display=hit?'':'none';")
            sb.AppendLine("  });")
            sb.AppendLine("}")
            sb.AppendLine("</script>")
            sb.AppendLine("</body>")
            sb.AppendLine("</html>")
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' 完全・マニュアル・ブラウザについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Public Shared Function OpenFullManualInBrowser(currentVersionText As String) As String
            Dim helpDir As String = Path.Combine(Path.GetTempPath(), "PhotoTools_Help")
            If Not Directory.Exists(helpDir) Then
                Directory.CreateDirectory(helpDir)
            End If
            Dim htmlPath As String = Path.Combine(helpDir, "PhotoTools_Manual.html")
            Dim html As String = GenerateFullManualHtml(currentVersionText)
            File.WriteAllText(htmlPath, html, New UTF8Encoding(True))

            Process.Start(New ProcessStartInfo(htmlPath) With {.UseShellExecute = True})
            Return htmlPath
        End Function

        ''' <summary>
        ''' Topicsについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildTopics() As List(Of HelpTopic)
            Dim list As New List(Of HelpTopic)()

            ' 0. Overview
            Dim t0 As New HelpTopic() With {
                .Id = TopicOverview,
                .NumberLabel = "📘",
                .Title = "はじめに・全体の仕事の流れ",
                .ShortTitle = "はじめに・全体フロー",
                .Keywords = "概要 全体 流れ ステップ ワークフロー 初心者 使い方 F1 ショートカット",
                .QuickSummary = "PhotoTools は、撮影データの取り込み・仕分け・現像確認・人物/キャラ情報登録・共有リンク作成・送付メッセージ作成・台帳管理・アーカイブ移動までを一貫して支援する写真管理ツールです。"
            }
            t0.QuickSteps.AddRange({
                "【1. 取込・仕分け】カメラから取り込んだ写真を、人物・キャラごとのフォルダへ仕分けます。",
                "【2. 現像・確認】現像ソフト（Luminar Neo 等）で書き出し、未現像漏れがないか比較確認します。",
                "【3. 情報登録】写真情報編集でキャラ名・Xアカウント・メモを登録します。",
                "【4. 送付メッセージ作成】メンバー一覧から対象を選び、タイル写真確認のうえMEGA（必要時ギガファイル便）付きメッセージを作成して送付します。",
                "【5. 完了・アーカイブ】送付が終わった日付フォルダを「完了後」→「長期アーカイブ」へ移動し、台帳へ記録します。"
            })
            t0.QuickTips.AddRange({
                "どの主要画面でも [F1] キー、または画面上の [? ヘルプ] ボタンから、その画面の説明をすぐ開けます。",
                "ヘルプ画面は開いたまま元画面を操作できます。印刷や全体検索をしたいときは下の「ブラウザで全説明書を開く」をご活用ください。"
            })
            t0.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "基本データ構造（日付フォルダ → 子／孫フォルダ）",
                .Body = "PhotoTools は「撮影日ごとの親フォルダ（例: 2026-04-12 イベント名）」の下に、人物・キャラごとの子フォルダ（衣装違いやシチュエーション分けがある場合は孫フォルダ）を置く構造を前提としています。" & Environment.NewLine &
                        "原則として「子フォルダ」を1件の送付・管理単位として扱い、子フォルダの中にさらに孫フォルダがある場合は「孫フォルダ」が実データの末端（リーフ）単位として扱われます。"
            })
            t0.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "データ保存の3段階（作業用 → 完了後 → 長期アーカイブ）",
                .Body = "・1. 作業用: 撮影直後の取込データ（RAW/JPG）や現像中データを置く高速ドライブ上の作業領域です。" & Environment.NewLine &
                        "・2. 作業完了後: 現像・情報登録・送付が進行中または完了した日付フォルダを保管する領域です。" & Environment.NewLine &
                        "・3. 長期アーカイブ: 過去年ごとの大容量保管先です。年別に切り替えながらいつでも参照・台帳検索できます。"
            })
            t0.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "データ保存先（SQLite台帳・写真情報.txt・settings.ini・github_update.json）",
                .Body = "・写真情報.txt: 各フォルダ内に置かれるキャラ名・アカウント名・MEGA/ギガファイル便URL・送付済フラグの原本テキストです。" & Environment.NewLine &
                        "・SQLite DB: 全フォルダ情報を高速検索するためのデータベースで、台帳ツリービューアやモデル管理・MEGA未取得バックグラウンド探索の基準になります。" & Environment.NewLine &
                        "・settings.ini: フォルダパス・MEGAリモート・テンプレート・常駐動作などの個人設定ファイルです。" & Environment.NewLine &
                        "・github_update.json: アップデート確認先のGitHubリポジトリを管理する専用ファイル（settings.ini とは別管理）です。"
            })
            list.Add(t0)

            ' 1. MasterForm
            Dim t1 As New HelpTopic() With {
                .Id = TopicMaster,
                .NumberLabel = "1.",
                .Title = "マスター画面（段階別管理・自動更新インターバル）",
                .ShortTitle = "マスター画面",
                .Keywords = "マスター 段階 作業用 完了後 アーカイブ 自動監視 インターバル クールダウン 台帳更新 未送付 フィルタ",
                .QuickSummary = "すべての日付フォルダを「作業用」「完了後」「長期アーカイブ」の3段階で一覧管理し、日別ワークフローの起動・進捗確認・アーカイブ移動・台帳更新を行うメイン画面です。"
            }
            t1.QuickSteps.AddRange({
                "上部の「1. 作業用」「2. 作業完了後」「3. 長期アーカイブ」ボタンで表示対象を切り替えます。",
                "日付行をダブルクリック（または「日別ワークフローを開く」）すると、その日の作業画面が開きます。",
                "右上の進捗フィルタで「未送付あり」「現像中」などに絞り込んで残作業を確認できます。",
                "完了した日付は下部ボタンから「完了後へ移動」や「アーカイブへ移動」を実行します。"
            })
            t1.QuickTips.AddRange({
                "作業用フォルダにファイル変更があると自動更新されますが、負荷抑制のため自動更新後はインターバル（既定30秒）が入ります。",
                "インターバル中に今すぐ最新化したい場合は [更新] ボタンを押すと待ち時間を待たずに即時更新できます。"
            })
            t1.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "自動監視と更新インターバル（クールダウン）の仕組み",
                .Body = "作業用ステージ表示中は、取込ルートおよび現像後ルートのファイル変化を自動監視しています。" & Environment.NewLine &
                        "ファイルコピーや現像書き出し中に連続で画面再スキャンが走ってPC負荷が上がるのを防ぐため、自動更新が1回完了すると設定秒数（既定30秒、設定画面で5〜300秒に変更可能）のインターバルに入ります。" & Environment.NewLine &
                        "・インターバル中は上部バナーと最下部ステータスバーに「更新インターバル中: 残り XX秒」と表示されます。" & Environment.NewLine &
                        "・インターバル中に発生した変更は破棄されず保留され（「変更保留中・次回更新まで XX秒」）、カウントが0になったタイミングで1回にまとめて自動更新されます。" & Environment.NewLine &
                        "・手動で [更新] ボタンを押した場合はインターバルを即解除してスキャンを実行します。"
            })
            t1.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "各タブとヘッダーボタンの役割",
                .Body = "・段階別データ管理タブ: 日付フォルダ一覧、選択日の内訳サマリー、ワークフロー起動、アーカイブ移動を行います。" & Environment.NewLine &
                        "・チェック・一括処理タブ: 複数日付に対する整合性チェックや未取得確認をまとめて行えます。" & Environment.NewLine &
                        "・台帳タブ: SQLite台帳の再構築・Excel台帳出力・サマリー確認を行います。" & Environment.NewLine &
                        "・上部ヘッダー: [モデル管理] [台帳ツリービューア] [ログ確認] [設定] [? ヘルプ] [バージョン情報] へすぐ移動できます。"
            })
            list.Add(t1)

            ' 2. DailyWorkflowForm
            Dim t2 As New HelpTopic() With {
                .Id = TopicWorkflow,
                .NumberLabel = "2.",
                .Title = "日別ワークフロー（Step 1〜5・右クリックメニュー）",
                .ShortTitle = "日別ワークフロー",
                .Keywords = "日別 ワークフロー Step1 Step2 Step3 Step4 Step5 ツリー 右クリック 取込後MEGA 送付メッセージ 完了後移動",
                .QuickSummary = "1つの撮影日に対する作業（取込仕分け → 現像監視 → 比較確認 → 写真情報編集 → 送付メッセージ作成）を順番に進める作業ハブ画面です。"
            }
            t2.QuickSteps.AddRange({
                "Step 1「取込仕分け」でカメラ写真をキャラ・人物フォルダへ整理します。",
                "Step 2〜3 で現像ソフトを起動・書き出し監視し、Step 4 で取込と現像後の枚数・フォルダ漏れを比較します。",
                "ツリーからフォルダをダブルクリック（または選択して「写真情報編集」）でキャラ名・Xアカウント等を登録します。",
                "Step 5「送付メッセージ作成」を押すと、その日のメンバー一覧付き送付メッセージ画面が開きます。"
            })
            t2.QuickTips.AddRange({
                "フォルダツリーを右クリックすると、エクスプローラー起動・サムネイル確認・ギガファイル便アップロード・取込後MEGAコピー（非保存）などの操作が素早く行えます。",
                "画面最下部のステータスバーで、バックグラウンドMEGA自動取得の進行状況も確認できます。"
            })
            t2.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "ツリー右クリックメニューの主な機能",
                .Body = "・写真情報を編集: 選択フォルダのキャラ名・Xアカウント・リンク等を編集します。" & Environment.NewLine &
                        "・フォルダ内写真を確認（タイル）: サムネイル一覧ダイアログで写真内容を確認します。" & Environment.NewLine &
                        "・送付メッセージ作成: 選択フォルダにフォーカスを当てた状態で、その日のメンバー一覧付き送付メッセージ作成画面を開きます。" & Environment.NewLine &
                        "・取込後MEGAリンク取得（コピーのみ・非保存）: 特例で取込後（未現像）フォルダを共有したい場合にMEGAリンクを取得してクリップボードへコピーします。写真情報.txt や SQLite DB には一切保存しません。"
            })
            t2.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "子フォルダ・孫フォルダの自動判定",
                .Body = "送付メッセージ作成画面を開く際やMEGA自動取得キューへ登録する際は、各子フォルダの下にさらに孫フォルダが存在するかを自動判定します。" & Environment.NewLine &
                        "孫フォルダがない場合は子フォルダ自身を、孫フォルダがある場合は各孫フォルダを末端（リーフ）フォルダとして収集します。"
            })
            list.Add(t2)

            ' 3. ImportSortDialog
            Dim t3 As New HelpTopic() With {
                .Id = TopicImportSort,
                .NumberLabel = "3.",
                .Title = "取込仕分け（ImportSort）",
                .ShortTitle = "取込仕分け",
                .Keywords = "取込 仕分け インポート RAW JPG グループ 振り分け フォルダ作成 プレビュー",
                .QuickSummary = "カメラから取り込んだ大量の写真をサムネイルで確認しながら、人物・キャラごとのフォルダへ素早く振り分ける画面です。"
            }
            t3.QuickSteps.AddRange({
                "未仕分け一覧から同一人物・同一キャラの写真範囲を選択します（Shiftクリックで連続選択）。",
                "左側のツリーから移動先フォルダを選ぶか、新規フォルダを作成します。",
                "移動ボタンまたはドラッグ＆ドロップで、RAW＋JPGペアごとまとめて振り分けます。"
            })
            t3.QuickTips.AddRange({
                "写真をクリックすると大きなプレビューで表情やピントを確認できます。",
                "RAWとJPGが同名で存在する場合はセットで移動されるため、片方だけ残るミスを防げます。"
            })
            t3.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "効率的な仕分けのポイント",
                .Body = "・連写や撮影時刻の間隔を意識しながら範囲選択すると、大人数イベントでも短時間でフォルダ分けが完了します。" & Environment.NewLine &
                        "・衣装チェンジや併せ撮影がある場合は、親フォルダの下に孫フォルダを作成して分けると、後の送付メッセージ作成時に自動で見出し分けされます。"
            })
            list.Add(t3)

            ' 4. PhotoInfoEditorForm
            Dim t4 As New HelpTopic() With {
                .Id = TopicPhotoInfo,
                .NumberLabel = "4.",
                .Title = "写真情報編集（キャラ名・アカウント・逆引き）",
                .ShortTitle = "写真情報編集",
                .Keywords = "写真情報 キャラ名 キャラクター Xアカウント モデル 複数人 サンプル画像 履歴検索 逆引き",
                .QuickSummary = "フォルダごとに撮影対象者の「キャラ名」「作品名」「Xアカウント名」「名前」「共有リンク」「送付状態」を登録・保存する画面です。"
            }
            t4.QuickSteps.AddRange({
                "右側の写真プレビューを見ながら、キャラ名・Xアカウント（@xxx）・名前を入力します。",
                "過去にも撮影した方であれば「X履歴検索」や「モデル補完」から過去の登録情報を呼び出せます。",
                "複数人が一緒に写っているフォルダでは「複数人モード」で人数分のキャラ名・アカウントを追加します。",
                "[保存] を押すと 写真情報.txt・SQLite DB・台帳へ反映されます。"
            })
            t4.QuickTips.AddRange({
                "ここで登録したキャラ名・アカウント名が、そのまま送付メッセージ作成画面の「その日のメンバー一覧」や複数フォルダ見出しに使われます。",
                "同じ人物が個人フォルダと併せ（複数人）フォルダの両方に登場する場合、同じXアカウントまたはキャラ名を入れておくと自動で一括紐付けされます。"
            })
            t4.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "個人フォルダと複数人（併せ）フォルダの入力ルール",
                .Body = "・1人のフォルダ: 通常のキャラ名・アカウント欄に入力します。複数フォルダ送付時は自動で「個人」（複数ある場合は「個人1」「個人2」…）の見出しが付きます。" & Environment.NewLine &
                        "・複数人のフォルダ: メンバー全員分のキャラ名・アカウントを登録しておくと、複数フォルダ送付時に「キャラ名（アカウント名）、キャラ名（アカウント名）」の形式で自動整形されます。"
            })
            list.Add(t4)

            ' 5. MessageComposerForm
            Dim t5 As New HelpTopic() With {
                .Id = TopicMessageComposer,
                .NumberLabel = "5.",
                .Title = "送付メッセージ作成（複数フォルダ・統一リンク・タイル確認）",
                .ShortTitle = "送付メッセージ作成",
                .Keywords = "送付 メッセージ テンプレート メンバー一覧 複数フォルダ 個人 連番 データリンク MEGA ギガファイル便 期限 タイル 写真確認 混入チェック 取込後MEGA",
                .QuickSummary = "その日のメンバー一覧から相手を選ぶだけで、該当する全フォルダ（個人＋併せ）のリンクを自動集約して送付メッセージを作成できる画面です。送信前の全写真タイル確認にも対応しています。"
            }
            t5.QuickSteps.AddRange({
                "左の「この日のメンバー一覧」から送りたい相手をクリックします（キャラ名・アカウント名で絞り込み検索可能）。",
                "該当するフォルダ（個人・複数人）が自動でチェックされ上部に並びます。必要に応じてチェックを手動調整します。",
                "送信前に [フォルダ写真確認（タイル）] を押し、他人の写真が紛れていないか目視確認します（小・中・大サイズ切替可）。",
                "通常はMEGAリンクが自動で入ります。ギガファイル便も必要な相手だけ「ギガファイル便リンクも追加する」にチェックします。",
                "プレビュー確認後、[クリップボードにコピー]（必要に応じて「送付済にする」）で完了です。"
            })
            t5.QuickTips.AddRange({
                "既存のメッセージテンプレートは一切変更せず、{データリンク} 欄の中身だけが状況（MEGAのみ／MEGA＋ギガファイル便／単一／複数フォルダ）に応じて自動で切り替わります。",
                "フォルダ行をダブルクリックしても、そのフォルダのタイル写真確認ダイアログが開きます。"
            })
            t5.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "複数フォルダ出力時の見出し・連番ルール",
                .Body = "チェックしたフォルダが1件だけのときは見出しなしでシンプルにリンクが出力されます。2件以上のフォルダをまとめて送るときは、何のリンクか一目で分かるよう各リンクの前に自動見出しが付きます。" & Environment.NewLine &
                        "・1人のフォルダ（個人）が1件のみ → 「個人」" & Environment.NewLine &
                        "・1人のフォルダ（個人）が2件以上 → 「個人1」「個人2」…" & Environment.NewLine &
                        "・複数人のフォルダ → 「キャラ名（アカウント名）」を「、」区切りで並記" & Environment.NewLine &
                        "・同じキャラ構成の複数人フォルダが2件以上ある場合 → 末尾に「 1」「 2」…と自動連番を付与"
            })
            t5.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "統一 {データリンク} と Googleドライブ・ギガファイル便・Picolin の自動連携",
                .Body = "・通常モードでは MEGA リンクが常時含まれます（配布モードでは MEGA は出力されません）。" & Environment.NewLine &
                        "・Googleドライブ連携（rclone）を設定画面で ON にしている場合は「Googleドライブ追加」チェックと「Gドライブ一括取得」ボタンが表示され、ON にすると共有リンクを自動取得・出力できます（通常モード・配布モード両対応）。" & Environment.NewLine &
                        "・「ギガファイル便追加」「Picolin追加」にチェックを入れた場合は、期限内の既存URLを再利用し、未作成・期限切れのフォルダだけ作成画面へスムーズに案内します。"
            })
            t5.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "フォルダ写真確認（タイル）による他者写真混入チェック",
                .Body = "[フォルダ写真確認（タイル）] ボタンを押すと、選択中（チェック中）フォルダ内の全写真をタイル一覧で表示します。" & Environment.NewLine &
                        "・タイルサイズは「小 (128×96)」「中 (176×132)」「大 (240×180)」の3段階から選べます。" & Environment.NewLine &
                        "・複数フォルダをチェックしているときは上部にフォルダ切替バー（前フォルダ／次フォルダ／ドロップダウン）が表示され、画面を閉じずに全フォルダを順番に目視チェックできます。"
            })
            t5.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "取込後MEGA取得（コピーのみ・非保存）",
                .Body = "特例で現像前の「取込後」フォルダを共有したい場合は、[取込後MEGA取得(コピーのみ)] ボタンを押します。" & Environment.NewLine &
                        "取得したURLはクリップボードへのみコピーされ、写真情報.txt や SQLite DB には一切保存されません。"
            })
            list.Add(t5)

            ' 6. Message Templates
            Dim t6 As New HelpTopic() With {
                .Id = TopicMessageTemplate,
                .NumberLabel = "6.",
                .Title = "送付テンプレートの作成・編集マニュアル",
                .ShortTitle = "送付テンプレート作成",
                .Keywords = "送付テンプレート テンプレート 作成 編集 変数 プレースホルダー 差し込み 名前 Xアカウント 撮影日 撮影区分 イベント名 衣装 データリンク MEGAコメント プリセット 既定 デフォルト message_templates.json",
                .QuickSummary = "イベント・個撮・併せ・スタジオなどの撮影区分ごとに送付文面のひな形を作成し、差し込み変数（{名前} や {データリンク} など）で自動整形するための設定マニュアルです。"
            }
            t6.QuickSteps.AddRange({
                "送付メッセージ作成画面右上の [テンプレート設定] ボタン（または設定画面の「送付テンプレート」タブ）を開きます。",
                "[新規作成] を押してテンプレート名と撮影区分（イベント／個撮／併せ／スタジオ／その他／共通）を選びます。",
                "本文欄にメッセージを入力し、自動差し込みしたい場所へ {名前}・{イベント名}・{データリンク}・{MEGAコメント} などの変数を挿入します。",
                "その区分で優先的に使いたいテンプレートに「既定」を設定し、[保存] を押すと送付画面へ即時反映されます。"
            })
            t6.QuickTips.AddRange({
                "リンク欄は {データリンク} の1か所だけで構いません。MEGAのみ・MEGA＋ギガファイル便・複数フォルダ見出し＆連番まですべて自動展開されます。",
                "{衣装} が空欄のフォルダでも「{衣装}のお写真が」→「お写真が」のように不自然な日本語を自動補正する仕組みが入っています。"
            })
            t6.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "撮影区分と既定テンプレートの自動選択",
                .Body = "テンプレートは「イベント」「個撮」「併せ」「スタジオ」「その他」「共通」の6区分で管理できます。" & Environment.NewLine &
                        "・送付メッセージ作成画面を開くと、対象フォルダに登録された撮影区分と一致するテンプレートのうち「既定（デフォルト）」設定のものが自動選択されます。" & Environment.NewLine &
                        "・該当区分にテンプレートがない場合は「共通」区分のテンプレートへ自動でフォールバックします。" & Environment.NewLine &
                        "・作成したテンプレートは message_templates.json および SQLite DB へ保存されます。"
            })
            t6.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "使える差し込み変数（プレースホルダー）一覧",
                .Body = "本文中に以下の変数をそのまま記述すると、送付メッセージ作成時に選択フォルダの情報へ自動置換されます（半角の中括弧 {} を使用します）。" & Environment.NewLine &
                        "・{名前} / {相手名} : 相手の名前（未入力時はキャラ名・アカウント名等から自動補完）" & Environment.NewLine &
                        "・{Xアカウント} : 相手のXアカウント（例: @example）" & Environment.NewLine &
                        "・{X_URL} : 相手のXプロフィールURL（https://x.com/...）" & Environment.NewLine &
                        "・{撮影日} : 撮影日（例: 2026年4月12日）" & Environment.NewLine &
                        "・{撮影区分} : イベント／個撮／併せ／スタジオ／その他" & Environment.NewLine &
                        "・{イベント名} : イベント名・スタジオ名・撮影名" & Environment.NewLine &
                        "・{衣装} : キャラ名・衣装名（空欄時は前後の助詞を自動補正）" & Environment.NewLine &
                        "・{データリンク} : 統一データリンク欄（有効な MEGA / Googleドライブ / ギガファイル便 / Picolin および複数フォルダ見出し＆連番を自動生成）" & Environment.NewLine &
                        "・{GoogleドライブURL} : Googleドライブ共有リンクのみを独立した位置へ差し込み（Googleドライブ連携 ON 時のみ有効・未設定時は行ごと省略）" & Environment.NewLine &
                        "・{MEGAコメント} : 送付画面で選んだMEGA案内コメントプリセットを差し込み（通常モードのみ）" & Environment.NewLine &
                        "・{撮影者名} : 設定画面で登録したご自身の撮影者名"
            })
            t6.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "{データリンク} と {MEGAコメント} の配置ルール",
                .Body = "・{データリンク} を本文中のリンクを置きたい場所へ1行書いておくだけで、単一フォルダ時はシンプルに、2件以上の複数フォルダ時は「個人」「個人1」「キャラ名（アカウント名）」等の見出し付きで自動展開されます。" & Environment.NewLine &
                        "・ギガファイル便も追加したときは、同じ {データリンク} 欄の中に MEGA と ギガファイル便（DLパスワード・保持期間含む）が自動で整理されて入ります。" & Environment.NewLine &
                        "・{MEGAコメント} を本文中の好きな位置へ置いておくと、送付画面のドロップダウンで選んだ案内文（保存期間案内・お礼強調など）がそのまま展開されます。本文に {MEGAコメント} を書き忘れた場合でも、MEGAリンク有効時は {データリンク} の直下へ自動追記されます。" & Environment.NewLine &
                        "・変数が空になって空行が3行以上連続した場合は、自動的に見やすい空行幅へ整形されます。"
            })
            t6.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "MEGAコメントプリセットの作成・編集方法",
                .Body = "設定画面の「送付テンプレート」タブ下部にある「MEGAコメントプリセット」では、相手や状況に応じて使い分けるMEGA用の補足定型文（ダウンロード方法の案内や保持方針など）を複数登録できます。" & Environment.NewLine &
                        "・よく使うプリセットを「既定」にしておくと、送付画面を開いたときに自動選択されます。" & Environment.NewLine &
                        "・送付画面で相手ごとに別のプリセットへ切り替えるだけで、本文中の {MEGAコメント} 部分だけが差し替わります。"
            })
            t6.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "テンプレート記述例（このまま参考にできます）",
                .Body = "{名前}様" & Environment.NewLine & Environment.NewLine &
                        "こんばんは。先日は「{イベント名}（{撮影日}）」にて、{衣装}のお写真を撮影させて頂きありがとうございました。" & Environment.NewLine &
                        "現像ができましたので送付いたします。" & Environment.NewLine & Environment.NewLine &
                        "{データリンク}" & Environment.NewLine & Environment.NewLine &
                        "{MEGAコメント}" & Environment.NewLine & Environment.NewLine &
                        "お写真の掲載はご自由にどうぞ。またご一緒できる機会がありましたらよろしくお願いいたします。"
            })
            list.Add(t6)

            ' 7. GigaFileUploadForm
            Dim t7 As New HelpTopic() With {
                .Id = TopicGigaFile,
                .NumberLabel = "7.",
                .Title = "ギガファイル便アップローダー",
                .ShortTitle = "ギガファイル便",
                .Keywords = "ギガファイル便 アップロード ZIP 保持期間 保持日数 パスワード 期限 再利用",
                .QuickSummary = "対象フォルダの写真を自動でZIP圧縮し、ギガファイル便へアップロードしてURL・保持期限・DLパスワードを写真情報へ自動保存する画面です。"
            }
            t7.QuickSteps.AddRange({
                "アップロード対象フォルダを確認（複数フォルダの連続処理も可能）します。",
                "保持日数（3日〜100日）と必要ならDLパスワードを設定します。",
                "[アップロード開始] を押すと、ZIP作成 → 送信 → 写真情報.txt ＆ DB へのURL/期限保存まで自動完了します。"
            })
            t7.QuickTips.AddRange({
                "送付メッセージ作成画面から未作成／期限切れフォルダで移行した場合は、完了後に自動で元のメッセージ画面へ戻りリンクが反映されます。",
                "アップロード中はバックグラウンドのMEGA自動取得を一時停止し、回線やCPUの競合を防ぎます。"
            })
            t7.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "保持期限の自動記録と再利用",
                .Body = "アップロード成功時に「URL」「保持期限日（YYYY/MM/DD）」「DLパスワード」がフォルダの 写真情報.txt と SQLite DB に記録されます。" & Environment.NewLine &
                        "以降、送付メッセージ作成画面でギガファイル便追加を選んだ際、保持期限が本日以降であれば再アップロードせず既存URLをそのまま使用します。"
            })
            list.Add(t7)

            ' 8. MEGA Link Management
            Dim t8 As New HelpTopic() With {
                .Id = TopicMega,
                .NumberLabel = "8.",
                .Title = "MEGAリンク管理（空き時間自動取得・特例コピー）",
                .ShortTitle = "MEGAリンク管理",
                .Keywords = "MEGA メガ 自動取得 バックグラウンド アイドル 空き時間 実ファイル 子フォルダ 孫フォルダ 取込後 コピーのみ MEGAcmd",
                .QuickSummary = "現像後フォルダに実ファイルが入ったタイミングで、メイン操作の邪魔にならない空き時間にバックグラウンドでMEGA共有リンクを自動取得します。"
            }
            t8.QuickSteps.AddRange({
                "設定画面で MEGAcmd（mega-export）と MEGAリモートパス（現像後／必要なら取込後）を設定しておきます。",
                "通常は意識せず作業を進めるだけで、空き時間に未取得フォルダのMEGAリンクが自動取得・保存されます。",
                "進行状況はマスター画面・日別ワークフロー・送付メッセージ画面下部のステータス表示で確認できます。"
            })
            t8.QuickTips.AddRange({
                "フォルダが作成されただけの空状態（写真情報.txt や scene.txt のみ）では取得せず、写真等の実ファイルが1件以上入ってから取得します。",
                "スキャン中・アップロード中・手動取得中などメイン処理が忙しい間は自動で一時停止し、落ち着いてから再開します。"
            })
            t8.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "対象フォルダの判定ルール（DB準拠・子／孫フォルダ）",
                .Body = "バックグラウンド自動取得は SQLite DB に登録されている未取得フォルダを基準に探索します。" & Environment.NewLine &
                        "・原則として「子フォルダ」が対象ですが、子フォルダの下に「孫フォルダ」が存在する場合は「孫フォルダ」が対象になります。" & Environment.NewLine &
                        "・MEGA同期フォルダ配下の現像後フォルダであり、かつ実データファイルが1件以上存在することを確認してから1件ずつ順番（同時実行1・4秒間隔）に取得します。" & Environment.NewLine &
                        "・MEGA Desktop 側のクラウド同期がまだ完了していない場合は、20秒 → 45秒 → 90秒と間隔を空けて自動リトライします。"
            })
            t8.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "取込後フォルダの特例MEGAリンク取得（コピーのみ・非保存）",
                .Body = "日別ワークフローの右クリックメニュー、または送付メッセージ作成画面の [取込後MEGA取得(コピーのみ)] ボタンから実行できます。" & Environment.NewLine &
                        "設定画面の「取込後MEGAリモート」が指定されていればそのパスを優先し、未指定時は現像後リモートパスの親階層から自動推定して取得します。結果はクリップボードのみへ入り、DBや写真情報.txtへは保存されません。"
            })
            list.Add(t8)

            ' 8.5 Google Drive (rclone)
            Dim t8gd As New HelpTopic() With {
                .Id = TopicGoogleDrive,
                .NumberLabel = "8-2.",
                .Title = "Googleドライブ連携（rclone で共有リンク自動取得）",
                .ShortTitle = "Googleドライブ連携",
                .Keywords = "Googleドライブ Google Drive rclone link 共有リンク フォルダリンク ON OFF 配布モード 通常モード リモート パス対応 接続テスト rclone.conf",
                .QuickSummary = "オープンソース CLI ツール「rclone」と連携し、Google ドライブ上の同期フォルダから共有リンクをワンクリックで自動取得・保存・送付メッセージ反映できる機能です（通常モード・配布モード両対応、既定 OFF・いつでも ON/OFF 切替可能）。"
            }
            t8gd.QuickSteps.AddRange({
                "rclone 公式サイト（https://rclone.org/downloads/）から Windows 版をダウンロードして展開します（winget install Rclone.Rclone でも導入可能）。",
                "PhotoTools の設定画面「Googleドライブ連携」タブを開き、チェックボックスで機能を有効にします。",
                "「rclone.exe」を指定（または自動検出）し、「rclone 初期設定を開く」から Google ドライブのリモート（例: gdrive:）を作成してブラウザログインを完了します。",
                "「リモート自動検出」でリモート名を選択し、ローカル同期ルートと Google ドライブ側ルートを設定して [接続テスト] で疎通確認 → [すべて保存] で完了です。",
                "以降は被写体プロパティの「Gドライブ取得」または送付メッセージ作成画面の「Googleドライブ追加」から共有リンクを自動取得・出力できます。"
            })
            t8gd.QuickTips.AddRange({
                "Google Cloud（GCP）でのアプリ作成や API キー発行は不要です。rclone の対話ウィザードで普段の Google アカウントへブラウザログインするだけで利用できます。",
                "通常モードでも配布モードでも利用でき、使わない場合はチェックを OFF にすれば画面から関連 UI がすっきり非表示になります（保存済みの設定や取得済み URL は消去されません）。"
            })
            t8gd.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "rclone 初回設定ウィザード（rclone config）の進め方",
                .Body = "設定画面の [rclone 初期設定を開く] を押すとコマンドプロンプトで `rclone config` が起動します。" & Environment.NewLine &
                        "1. `n`（New remote）を入力して Enter" & Environment.NewLine &
                        "2. リモート名（例: `gdrive`）を入力して Enter" & Environment.NewLine &
                        "3. ストレージ一覧から `drive`（Google Drive）の番号または `drive` と入力して Enter" & Environment.NewLine &
                        "4. `client_id` / `client_secret` は空欄のまま Enter（個人利用は既定のままで動作します）" & Environment.NewLine &
                        "5. `scope` は `1`（Full access）を入力して Enter" & Environment.NewLine &
                        "6. `Edit advanced config?` は `n`、`Use web browser to automatically authenticate?` は `y` を選択するとブラウザが開くので Google アカウントで許可します。" & Environment.NewLine &
                        "7. 最後に `y` で保存して `q` で終了し、PhotoTools に戻って [リモート自動検出] を押してください。"
            })
            t8gd.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "ローカルフォルダと Google ドライブ側パスの対応ルール",
                .Body = "・ローカル同期基準フォルダ（例: `G:\写真\現像後`）と、Google ドライブ側ルートパス（例: `写真/現像後`）を設定しておくと、対象フォルダの相対パスから自動で `gdrive:写真/現像後/2026_11_28/01` のように変換して `rclone link` を実行します。" & Environment.NewLine &
                        "・ローカル同期基準フォルダが空欄の場合は、PhotoTools 設定済みの現像後ルート／取込ルートを基準に自動計算します。" & Environment.NewLine &
                        "・Google ドライブ側ルートパスが空欄の場合は、リモート直下（マイドライブ直下）を基準として探索します。"
            })
            t8gd.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "写真情報.txt・SQLite DB・定型文での扱いとセキュリティ",
                .Body = "・取得した URL は各フォルダの `写真情報.txt` の `【Googleドライブリンク】` 欄、および SQLite DB（`folders.google_drive_url`）へ MEGA やギガファイル便とは独立して保存されます。" & Environment.NewLine &
                        "・送付メッセージ作成画面では、`{データリンク}`（複数サービス併用時は「Googleドライブ：」見出し付き）または独立変数 `{GoogleドライブURL}` の両方で出力できます。" & Environment.NewLine &
                        "・Google アカウントの認証トークンは rclone 自身の設定ファイル（`%APPDATA%\rclone\rclone.conf`）のみに保存され、PhotoTools の配布パッケージや `settings.ini` には一切保存されません。"
            })
            list.Add(t8gd)

            ' 8-3. PhotoStats (ExifTool)
            Dim t8ps As New HelpTopic() With {
                .Id = TopicPhotoStats,
                .NumberLabel = "8-3.",
                .Title = "撮影データ分析・EXIF集計（ExifTool 連携）",
                .ShortTitle = "撮影データ分析 (EXIF)",
                .Keywords = "撮影データ分析 EXIF ExifTool Canon MakerNotes F値 絞り シャッタースピード ISO 露出補正 測光 撮影モード Fv ドライブ ホワイトバランス WB補正 ピクチャースタイル ストロボ 調光補正 ランキング 分布 クロス集計 CSV SQLite",
                .QuickSummary = "ExifTool と連携して写真の EXIF および Canon 固有タグ（WB補正値・ピクチャースタイル・ドライブモード・Fv モード・ストロボ調光補正等）を含む全メタデータを SQLite へ蓄積し、22軸のランキング＆分布表・2軸クロス集計・全タグ確認・CSV出力を行う分析機能です（通常・配布両モード対応 / 既定 OFF）。"
            }
            t8ps.QuickSteps.AddRange({
                "ExifTool 公式サイト（https://exiftool.org/）から Windows 版 ZIP をダウンロードして展開し、exiftool(-k).exe を exiftool.exe へリネームします（exiftool_files フォルダも同じ階層に配置）。",
                "設定画面「撮影データ分析」タブを開き、チェックボックスで機能を有効にして exiftool.exe のパスを指定（または自動検出）→ [ExifTool 動作テスト] で動作確認 → [すべて保存] します。",
                "メイン画面（または日別画面）ヘッダーの [撮影データ分析] ボタンから分析画面を開きます。",
                "右上の [一括スキャン実行...] から管理フォルダまたは指定撮影日の写真を SQLite へ登録します（取込仕分け確定時・Step 5 現像振分時のバックグラウンド自動登録も設定可能です）。",
                "期間・イベント・モデル・カメラ・レンズ・重複整理条件で絞り込み、項目別ランキング＆分布表・2軸クロス集計・写真明細＆全タグ確認・UTF-8 BOM CSV 出力を活用します。"
            })
            t8ps.QuickTips.AddRange({
                "RAW（.CR3 / .CR2 等）もスキャン対象に含めると、現像ソフトで一部欠落しやすい Canon 固有 MakerNotes（WB補正・ピクチャースタイル・ドライブ・調光補正等）まで最も確実に記録できます。",
                "現像後と取込元・RAW で同一カットが重複登録されている場合は、集計単位を「1カット1件（現像後優先）」または「1カット1件（取込元優先）」にすると1ショット1件で正確に集計できます。",
                "機能を OFF にしても、設定済みの exiftool.exe パスや SQLite へ蓄積済みの撮影メタデータは一切消去されず保全されます。"
            })
            t8ps.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "ExifTool の導入と注意点（exiftool(-k).exe のリネーム）",
                .Body = "・ExifTool 公式サイト（https://exiftool.org/）の「Windows Executable」ZIP を任意のフォルダ（例: C:\Tools\ExifTool\ または PhotoTools 実行フォルダ配下の tools\exiftool\）へ展開します。" & Environment.NewLine &
                        "・展開直後のファイル名は `exiftool(-k).exe` になっています。`(-k)` が付いたままだと実行完了後にキー入力待ちになるため、必ず **`exiftool.exe`** にリネームしてからご使用ください。" & Environment.NewLine &
                        "・最近の Windows 版 ExifTool に同梱されている `exiftool_files` フォルダは `exiftool.exe` と同じ階層に置いたままにしてください。"
            })
            t8ps.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "収集・DB登録される項目と全タグ保存（raw_tags_json）",
                .Body = "・主要インデックス項目: ファイル名日付（YYYY_MM_DD 等を自動抽出）、撮影日、撮影日時、カメラ機種、レンズ名、焦点距離、F値（絞り）、シャッタースピード、ISO感度、露出補正量、測光モード、撮影モード（M / Av / Tv / P / Fv / Bulb 等）、ドライブモード、ホワイトバランス、色温度(K)、WB補正値（A/B・G/M）、ピクチャースタイル、ストロボ発光有無・発光モード・調光補正量。" & Environment.NewLine &
                        "・さらに ExifTool が読み取った **すべてのタグ（グループ付き JSON）** を SQLite の `photo_exif_records.raw_tags_json` へまるごと保存するため、後から「写真明細＆全タグ確認」タブで任意の Canon MakerNotes タグを検索・確認できます。"
            })
            t8ps.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "手動一括スキャンと自動バックグラウンド登録の使い分け",
                .Body = "・手動一括スキャン: 過去の全管理フォルダ（現像後・取込元・RAW・任意でアーカイブ）や特定撮影日・任意フォルダをまとめて登録します。既定ではファイルサイズ・更新日時が同じ登録済みファイルを自動スキップするため、2回目以降は差分のみ高速更新されます。" & Environment.NewLine &
                        "・自動バックグラウンド登録: 取込仕分け（ImportSort）の確定移動時、および Step 5（現像後自動振分）の移動完了時に、画面操作を止めずにバックグラウンドキューで自動登録します（設定画面で個別に ON / OFF 可能）。"
            })
            list.Add(t8ps)

            ' 9. Ledger & Models
            Dim t9 As New HelpTopic() With {
                .Id = TopicLedgerModels,
                .NumberLabel = "9.",
                .Title = "台帳ツリービューア ＆ モデル管理",
                .ShortTitle = "台帳・モデル管理",
                .Keywords = "台帳 ツリービューア モデル管理 過去履歴 送付ログ Excel SQLite 検索",
                .QuickSummary = "これまでに撮影した全イベント・全モデル・全送付履歴を横断検索し、過去フォルダや共有URLを素早く呼び出せる管理画面です。"
            }
            t9.QuickSteps.AddRange({
                "マスター画面ヘッダーまたはタスクトレイから [台帳ツリービューア] または [モデル管理] を開きます。",
                "キャラ名・Xアカウント・日付・イベント名でキーワード検索します。",
                "一覧から該当フォルダをエクスプローラーで開いたり、登録済み共有URLをブラウザで確認できます。"
            })
            t9.QuickTips.AddRange({
                "モデル管理画面では同一人物の過去撮影一覧と送付ログを時系列で一覧できます。",
                "台帳ビューアからExcel形式の台帳ファイルを開くことも可能です。"
            })
            t9.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "台帳データの同期タイミング",
                .Body = "写真情報編集での保存、ギガファイル便アップロード完了、MEGAリンク取得完了、送付済チェックのたびに SQLite 台帳へ即時反映されます。" & Environment.NewLine &
                        "外部でフォルダを直接移動・リネームした場合は、マスター画面の「台帳」タブから再スキャンを実行すると最新の状態へ整合します。"
            })
            list.Add(t9)

            ' 10. Settings
            Dim t10 As New HelpTopic() With {
                .Id = TopicSettings,
                .NumberLabel = "10.",
                .Title = "設定画面（settings.ini）・配布モード・常駐機能",
                .ShortTitle = "設定・配布モード・常駐",
                .Keywords = "設定 settings.ini パス MEGAリモート 自動更新 インターバル 常駐 タスクトレイ 自動起動 右クリック連携 ブラウザ 配布モード 配布版 機能ON/OFF RAW 現像 アーカイブ",
                .QuickSummary = "各種データフォルダのパス、MEGA設定、自動更新インターバル秒数、メッセージテンプレート、機能ON/OFF・配布モード、常駐モードやWindows自動起動を設定する画面です。"
            }
            t10.QuickSteps.AddRange({
                "マスター画面右上の [設定 (INI)] またはタスクトレイ右クリックの「設定...」から開きます。",
                "基本フォルダパス（作業用・完了後・アーカイブ・現像出力）と MEGA設定を確認します。",
                "「機能ON/OFF・モード」タブで RAW・現像・アーカイブの利用有無や配布モード（テスト切替）を調整できます。",
                "[保存] を押すと設定が反映され、各画面の表示やバックグラウンド監視設定も即時更新されます。"
            })
            t10.QuickTips.AddRange({
                "GitHubアップデート先のリポジトリ設定は settings.ini ではなく別ファイル（github_update.json）に保存されるため、バージョン情報画面から管理できます。",
                "常駐モードをONにしておくと、ウィンドウを閉じてもタスクトレイに待機し、右クリックから各画面・ヘルプ・バージョン情報をすぐ開けます。"
            })
            t10.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "主な設定項目一覧",
                .Body = "・データルート設定: 作業用・完了後・アーカイブの取込／現像後ルートフォルダを指定します。" & Environment.NewLine &
                        "・MEGA設定: mega-export.bat のパス、現像後MEGAリモート（例: /写真1/現像後）、特例用の取込後MEGAリモートを指定します（通常モードのみ）。" & Environment.NewLine &
                        "・Googleドライブ連携: rclone.exe のパス・リモート名・ローカル同期基準・Googleドライブ側ルートと機能 ON/OFF を設定します（通常モード・配布モード両対応、既定 OFF）。" & Environment.NewLine &
                        "・常駐・自動監視: タスクトレイ常駐、Windows起動時自動起動、メイン画面の自動更新後インターバル（秒）を設定します。" & Environment.NewLine &
                        "・送付テンプレート: 撮影区分ごとの送付文面やMEGAコメントプリセットを管理します（詳しい作成方法は「6. 送付テンプレート作成」を参照）。"
            })
            t10.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "通常モードと配布モード（配布版 / テスト切替）の違い",
                .Body = "・通常モードは settings.ini の機能フラグ値に関わらず常にフル機能（RAW・現像・アーカイブ・3段階管理・MEGA・Luminar・Discord・Gemini AIキャラ検索すべてON）で動作し、設定画面の機能ON/OFF欄と起動時の初回機能選択ウィザードは非表示になります。" & Environment.NewLine &
                        "・配布モード動作時（配布版または通常版でのテスト切替ON時）は、機能ON/OFF設定と初回ウィザードが有効になり、管理段階は単一の「管理中」フォルダ＋任意で「長期アーカイブ」の最大2段階へ統合されます（作業用ルート2および作業用↔作業完了後の移動ボタンは非表示）。" & Environment.NewLine &
                        "・配布モードでは MEGA・Luminar・Discord（タブごと）・Gemini AIキャラ検索（検索ボタン＆タブごと）に加えて、機能設定で OFF にした RAW・現像・アーカイブ関連のボタン・入力欄・フィルタ選択肢・枚数項目も自動で非表示・整理されます。" & Environment.NewLine &
                        "・通常版（PhotoTools_Setup.exe）でテスト用に配布モードを ON にしている時のみ、各画面のタイトル末尾に「[配布モード]」と表示されます（配布版 PhotoTools_Public_Setup.exe では通常タイトルのまま表示されます）。" & Environment.NewLine &
                        "・通常版で配布モードテストを切り替えても、既存のフォルダパス・機能ON/OFF設定・MEGA設定／リンク・Discord設定・Gemini APIキー・Luminarパスは一切消去されず保全されます。"
            })
            list.Add(t10)

            ' 11. About & GitHub Update & License/Disclaimer
            Dim t11 As New HelpTopic() With {
                .Id = TopicAboutUpdate,
                .NumberLabel = "11.",
                .Title = "バージョン情報・アップデート・免責事項・ライセンス",
                .ShortTitle = "バージョン・免責・ライセンス",
                .Keywords = "バージョン情報 About GitHub アップデート 更新 ダウンロード リポジトリ github_update.json さーしる sa__siru お問合せ 免責 損害 責任 無償配布 フリーウェア ライセンス MIT Apache OSS SQLite ZXing APIキー 個人情報",
                .QuickSummary = "現在のバージョン・お問合せ先（@sa__siru）・GitHub更新確認のほか、無償配布に伴う免責事項、APIキー等の取り扱い、オープンソースライセンス表記を確認できます。"
            }
            t11.QuickSteps.AddRange({
                "マスター画面右上の [バージョン情報] ボタン、またはタスクトレイ右クリックの「バージョン情報...」を開きます。",
                "[GitHubで更新確認] を押すと、最新リリースの有無を自動で照会します。",
                "新バージョンが見つかったら [GitHubから更新] を押すだけで、インストーラーを自動ダウンロードしてそのまま更新を起動できます。",
                "不具合報告や質問の際は、[情報コピー] でバージョン情報をコピーし、@sa__siru（クリックでXを開けます）へご連絡ください。"
            })
            t11.QuickTips.AddRange({
                "本ソフトは無償配布であり、本ソフトの利用によって生じた損害について作者は一切の責任を負いません。",
                "APIキー・設定・履歴等の個人データは配布パッケージに含まれず、利用者のPC内のみに保存されます。",
                "更新確認先のリポジトリ（既定: sasiru654-debug/-2）は settings.ini とは別の専用ファイル（github_update.json）に保存されます。"
            })
            t11.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "免責事項（無償配布について）",
                .Body = "本ソフトウェアは無償（フリーウェア）で配布しています。" & Environment.NewLine &
                        "本ソフトの利用によって生じた損害について作者は一切の責任を負いません。" & Environment.NewLine &
                        "・ファイルの移動・リネーム・削除・外部連携機能を使用する際は、大切な写真データのバックアップを取ったうえで自己責任にてご利用ください。" & Environment.NewLine &
                        "・外部サービス（ギガファイル便 / Picolin / X / Discord / Google Gemini / GitHub 等）の仕様変更やサービス停止により、一部機能が予告なく利用できなくなる場合があります。"
            })
            t11.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "個人情報・APIキーの取り扱い",
                .Body = "・配布用インストーラーおよびプログラム本体には、作者または他者の APIキー・Botトークン・設定ファイル（settings.ini）・データベース（phototools.db）・撮影履歴等の個人データは一切含まれていません。" & Environment.NewLine &
                        "・利用者が設定画面から入力した Gemini APIキーおよび Discord Botトークンは、利用者PCのローカル保存領域に Windows DPAPI（現在ユーザー専用暗号化）で保護して保存されます。" & Environment.NewLine &
                        "・利用者が明示的に実行した外部連携（AIキャラ検索・Discord通知・ギガファイル便アップロード・GitHub更新確認等）を除き、作者側へ個人データや設定が送信されることはありません。"
            })
            t11.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "ライセンス・使用オープンソースライブラリ・商標",
                .Body = "【本ソフトウェア本体】" & Environment.NewLine &
                        "・著作権は作者（さーしる）に帰属します。個人・非商用範囲で無償利用できます（無断での商用再販・作者偽称はご遠慮ください）。" & Environment.NewLine &
                        Environment.NewLine &
                        "【使用しているオープンソースライブラリ（OSS）】" & Environment.NewLine &
                        "・Microsoft.Data.Sqlite (v9.0.0) — MIT License（Copyright (c) .NET Foundation and Contributors）" & Environment.NewLine &
                        "・SQLitePCLRaw.bundle_e_sqlite3 — Apache License 2.0（Copyright (c) Eric Sink / SourceGear, LLC）※ Microsoft.Data.Sqlite 経由で同梱" & Environment.NewLine &
                        "・SQLite — Public Domain" & Environment.NewLine &
                        "・.NET Desktop Runtime — MIT License（Copyright (c) .NET Foundation and Contributors）※ 別途ランタイム導入" & Environment.NewLine &
                        "・ZXing.Net / ZXing.Net.Bindings.Windows.Compatibility — Apache License 2.0（Copyright (c) Michael Jahn / ZXing Authors）※ 過去フォルダ発掘ツールで使用" & Environment.NewLine &
                        Environment.NewLine &
                        "【サードパーティ商標・外部サービス】" & Environment.NewLine &
                        "Windows / Microsoft Excel / .NET / Google Drive / Google Gemini / rclone / ExifTool / Canon / GitHub / Discord / X / ギガファイル便 / Picolin / Luminar Neo / MEGA 等の名称・商標は各権利者に帰属します。各連携機能はそれぞれのサービス利用規約に従ってご利用ください。"
            })
            t11.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "GitHubアップデート専用ファイル（github_update.json）の仕組み",
                .Body = "アップデート元リポジトリは個人環境設定（settings.ini）と分離して「%LOCALAPPDATA%\PhotoTools_Net\github_update.json」に保存されます。" & Environment.NewLine &
                        "初回起動時にファイルがない場合は既定リポジトリ「sasiru654-debug/-2」で自動作成されます。" & Environment.NewLine &
                        "バージョン情報画面の「リポジトリ」入力欄から変更して [保存] を押すことで、settings.ini に影響を与えずに更新先を切り替えられます。"
            })
            t11.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "クレジット・お問合せ先",
                .Body = "・考案: さーしる" & Environment.NewLine &
                        "・開発: Google AI Studio" & Environment.NewLine &
                        "・お問合せ: X (Twitter) @sa__siru （https://x.com/sa__siru）"
            })
            list.Add(t11)

            ' 12. FAQ & Troubleshooting
            Dim t12 As New HelpTopic() With {
                .Id = TopicFaq,
                .NumberLabel = "12.",
                .Title = "トラブルシューティング ＆ よくある質問（FAQ）",
                .ShortTitle = "よくある質問 (FAQ)",
                .Keywords = "トラブル エラー 困った FAQ 質問 取得できない 期限切れ 更新できない インターバル ログ",
                .QuickSummary = "運用中によくある疑問や、うまく動かないときの確認ポイントをまとめています。"
            }
            t12.QuickSteps.AddRange({
                "MEGAリンクが自動取得されない → フォルダに実写真が入っているか、MEGA同期が完了しているか、DBにフォルダ登録済みかを確認します。",
                "ギガファイル便が作成画面へ移る → 未作成または保持期限切れのフォルダが含まれている正常動作です。そのままアップロードすれば自動で戻ります。",
                "メイン画面がすぐ自動更新されない → 更新インターバル中です。すぐ反映したいときは [更新] ボタンを押してください。",
                "エラーの詳細を見たい → マスター画面の [ログ確認] から動作・エラーログを確認できます。"
            })
            t12.QuickTips.AddRange({
                "問題が解決しない場合は、バージョン情報画面の [情報コピー] とエラーログの内容を添えて @sa__siru までお問合せください。"
            })
            t12.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "Q1. 現像後フォルダを作ったのに、すぐにはMEGAリンクが入りません",
                .Body = "A. 空フォルダ（写真情報.txt や scene.txt のみ）の段階では誤取得を防ぐためスキップし、写真等の実ファイルが1件以上入ってから取得対象になります。また、他の重い処理中は一時停止し、空き時間になってから1件ずつ取得します。MEGA Desktop 側の同期完了待ちの場合は最大3回（20秒→45秒→90秒後）自動再試行します。"
            })
            t12.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "Q2. 複数フォルダを送るとき、どの順番や見出しでリンクが出ますか？",
                .Body = "A. チェックされたフォルダが2件以上ある場合、1人フォルダは「個人」（2件以上なら「個人1」「個人2」…）、複数人フォルダは「キャラ名（アカウント名）」の「、」区切りが見出しとして付きます。同じキャラ構成の複数人フォルダが複数ある場合だけ末尾に番号（1, 2…）が付きます。"
            })
            t12.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "Q3. GitHubアップデート確認で「公開リリースがまだありません」と出ます",
                .Body = "A. 対象リポジトリに GitHub Releases（タグ付きリリース）が未作成、またはリポジトリが非公開の場合に表示されます。公開リリースを作成し、インストーラーEXE（PhotoTools_Setup*.exe）をアセットとして添付すると、アプリ内からワンクリックで自動ダウンロード＆更新できるようになります。"
            })
            t12.DetailedSections.Add(New HelpDetailSection() With {
                .Heading = "Q4. タスクトレイアイコンが見当たりません",
                .Body = "A. Windows タスクバー右下の「^（隠れているインジケーターを表示）」の中に格納されている場合があります。常駐モードがOFFの場合は、設定画面で常駐モードをONにして保存すると常時表示されます。"
            })
            list.Add(t12)

            Return list
        End Function

    End Class

End Namespace
