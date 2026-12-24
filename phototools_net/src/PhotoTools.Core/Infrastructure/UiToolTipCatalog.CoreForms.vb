Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 UiToolTipCatalog.CoreForms.vb
'   全画面共通コントロールおよび主要5画面（MasterForm / DailyWorkflowForm / PhotoInfoEditorForm / MessageComposerForm / SettingsForm）の詳細日本語ツールチップ辞書。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Infrastructure

    ''' <summary>
    ''' 全画面・全ダイアログのボタン・タブ・入力項目・列ヘッダー用 詳細ツールチップ文言カタログ（主要業務画面）。
    ''' </summary>
    Partial Public NotInheritable Class UiToolTipCatalog
        ''' <summary>
        ''' UiToolTipCatalog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _lock As New Object()
        Private Shared _catalog As Dictionary(Of String, Dictionary(Of String, String)) = Nothing
        Private Shared _sharedEntries As Dictionary(Of String, String) = Nothing

        ''' <summary>
        ''' Entries・フォームについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetEntriesForForm(formName As String) As Dictionary(Of String, String)
            EnsureInitialized()
            If String.IsNullOrWhiteSpace(formName) Then Return Nothing
            Dim result As Dictionary(Of String, String) = Nothing
            _catalog.TryGetValue(formName.Trim(), result)
            Return result
        End Function

        ''' <summary>
        ''' Shared・Entriesについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetSharedEntries() As Dictionary(Of String, String)
            EnsureInitialized()
            Return _sharedEntries
        End Function

        ''' <summary>
        ''' Initializedについて必要に応じて生成・確保する。
        ''' </summary>
        Private Shared Sub EnsureInitialized()
            If _catalog IsNot Nothing Then Return
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lock
                If _catalog IsNot Nothing Then Return
                Dim cat As New Dictionary(Of String, Dictionary(Of String, String))(StringComparer.OrdinalIgnoreCase)
                Dim sh As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

                PopulateSharedEntries(sh)
                PopulateCoreForms(cat)
                PopulateSubForms(cat)

                _sharedEntries = sh
                _catalog = cat
            End SyncLock
        End Sub

        ''' <summary>
        ''' フォームについて項目を追加する。
        ''' </summary>
        Private Shared Function AddForm(cat As Dictionary(Of String, Dictionary(Of String, String)), formName As String) As Dictionary(Of String, String)
            Dim d As Dictionary(Of String, String) = Nothing
            If Not cat.TryGetValue(formName, d) Then
                d = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                cat(formName) = d
            End If
            Return d
        End Function

        ''' <summary>
        ''' Tipについて項目を追加する。
        ''' </summary>
        Private Shared Sub AddTip(d As Dictionary(Of String, String), key As String, line1 As String, Optional line2 As String = "", Optional line3 As String = "")
            Dim parts As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(line1) Then parts.Add(line1)
            If Not String.IsNullOrWhiteSpace(line2) Then parts.Add(line2)
            If Not String.IsNullOrWhiteSpace(line3) Then parts.Add(line3)
            d(key) = String.Join(ControlChars.CrLf, parts)
        End Sub

        ''' <summary>
        ''' 全画面共通で利用されるコントロール（ヘルプ・閉じる・更新・検索など）のツールチップ説明を登録する。
        ''' </summary>
        Private Shared Sub PopulateSharedEntries(sh As Dictionary(Of String, String))
            AddTip(sh, "btnContextHelp",
                   "この画面に対応したヘルプセンターを開きます（F1 キーでも起動可能）。",
                   "簡易手順・詳細マニュアル・全文検索・ブラウザ印刷表示に対応しています。")
        End Sub

        ''' <summary>
        ''' 主要5画面のツールチップ辞書をまとめて登録する。
        ''' </summary>
        Private Shared Sub PopulateCoreForms(cat As Dictionary(Of String, Dictionary(Of String, String)))
            PopulateMasterForm(AddForm(cat, "MasterForm"))
            PopulateDailyWorkflowForm(AddForm(cat, "DailyWorkflowForm"))
            PopulatePhotoInfoEditorForm(AddForm(cat, "PhotoInfoEditorForm"))
            PopulateMessageComposerForm(AddForm(cat, "MessageComposerForm"))
            PopulateSettingsForm(AddForm(cat, "SettingsForm"))
        End Sub

        ''' <summary>
        ''' MasterForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateMasterForm(d As Dictionary(Of String, String))
            ' タブ見出し
            AddTip(d, "tpStages",
                   "【段階別データ管理タブ】",
                   "作業用・作業完了後・長期アーカイブの3段階を切り替えて撮影日フォルダを一覧管理します。",
                   "行をダブルクリックすると日次ワークフローを開けます。")
            AddTip(d, "tpCheck",
                   "【不整合チェック・診断タブ】",
                   "取込元・RAW・現像後フォルダ間の名前ズレや移動漏れ、アーカイブの年\期ズレを一括診断します。",
                   "見つかったズレはこのタブから安全に自動同期・整理できます。")
            AddTip(d, "tpLedger",
                   "【台帳自動補完・セルフヒーリングタブ】",
                   "全ルートの写真情報.txt・scene.txt・SQLite DB を再スキャンして Excel 管理台帳へ同期します。",
                   "台帳ツリービューアや閲覧専用 Excel の起動も行えます。")

            ' ヘッダーボタン
            AddTip(d, "btnOpenPhotoStatsHeader",
                   "撮影データ分析・EXIF集計画面を開きます（設定の「撮影データ分析」ON 時のみ表示）。",
                   "ExifTool で収集した F値・SS・ISO・露出補正・測光・撮影モード・WB補正・ピクチャースタイル・ストロボ等の集計と CSV 出力を行えます。")
            AddTip(d, "btnOpenModelManagerHeader",
                   "モデル管理画面（名寄せ・旧名・別名・撮影履歴・送付履歴）を開きます。",
                   "名前変更やXアカウント変更があった被写体を1つのモデル情報へ統合管理できます。")
            AddTip(d, "btnOpenLedgerViewerHeader",
                   "全22項目を撮影日・フォルダ階層ごとに閲覧・検索できる台帳ツリービューアを開きます。",
                   "Excel を直接開かずに高速検索やフォルダ・URL起動、TSVコピーが行えます。")
            AddTip(d, "btnOpenLogs",
                   "PhotoTools の動作ログ・エラーログ・最新エラーダンプを確認するログビューアを開きます。",
                   "トラブル時の原因確認やログ内容のコピーに利用します。")
            AddTip(d, "btnOpenSettings",
                   "PhotoTools 設定エディタ（settings.ini・機能ON/OFF・定型文・AI・DB・Discord等）を開きます。",
                   "保存すると変更内容がメイン画面へ即時反映されます。")
            AddTip(d, "btnOpenHelp",
                   "2層ヘルプセンター（簡易手順＋完全マニュアル）を開きます（F1 キーでも起動可）。",
                   "元画面を操作しながら参照できるため、手順確認に便利です。")
            AddTip(d, "btnOpenAbout",
                   "PhotoTools のバージョン情報・更新確認・GitHub からの自動アップデート画面を開きます。",
                   "現在導入中のバージョン確認やサポート情報のコピーも行えます。")

            ' 段階ラジオ・フィルタ
            AddTip(d, "rdoStageWorking",
                   "「作業用」段階の撮影日一覧へ切り替えます。",
                   "カメラから取り込んだ直後〜現像・整理作業中の撮影日を管理する段階です。")
            AddTip(d, "rdoStageCompleted",
                   "「作業完了後」段階の撮影日一覧へ切り替えます。",
                   "整理・現像・送付管理を行うメイン保存先（取込後1・現像後・RAW1）を表示します。")
            AddTip(d, "rdoStageArchive",
                   "「長期アーカイブ」段階の撮影日一覧へ切り替えます。",
                   "年\期フォルダへ退避済みの過去データを年別に絞り込んで閲覧・確認できます。")
            AddTip(d, "cmbArchiveYear",
                   "長期アーカイブ表示時に、指定した撮影年のみで一覧を絞り込みます。",
                   "「すべて」を選ぶと全年度のアーカイブ撮影日が表示されます。")
            AddTip(d, "cmbProgressFilter",
                   "進捗・送付状況（「未完了のみ」「送付待ち」など）で撮影日一覧を絞り込みます。",
                   "作業が残っている撮影日を素早く見つけたい時に便利です。")
            AddTip(d, "btnRefreshView",
                   "現在表示中の段階について実フォルダを再スキャンし、写真枚数・進捗・DBキャッシュを最新化します。",
                   "エクスプローラー側で直接フォルダ追加・移動を行った後に押してください。")

            ' 一覧・詳細・操作ボタン
            AddTip(d, "lvDates",
                   "選択中段階の撮影日一覧です（クリックで下部詳細を表示、ダブルクリックで日次ワークフロー起動）。",
                   "Ctrl / Shift クリックで複数日を選択し、まとめて段階移動することもできます。")
            AddTip(d, "txtDetImp",
                   "選択中の撮影日に対応する「取込元」フォルダのフルパスです（選択してコピー可能）。",
                   "複数日選択時はサマリー表示になります。")
            AddTip(d, "btnOpenImp",
                   "選択中の撮影日の「取込元」フォルダを Windows エクスプローラーで開きます。",
                   "1件のみ選択している時に使用できます。")
            AddTip(d, "txtDetRaw",
                   "選択中の撮影日に対応する「RAW保存先」フォルダのフルパスです（選択してコピー可能）。",
                   "RAW管理が有効で、対応フォルダが存在する場合に表示されます。")
            AddTip(d, "btnOpenRaw",
                   "選択中の撮影日の「RAW保存先」フォルダを Windows エクスプローラーで開きます。",
                   "1件のみ選択している時に使用できます。")
            AddTip(d, "txtDetDev",
                   "選択中の撮影日に対応する「現像後」フォルダのフルパスです（選択してコピー可能）。",
                   "現像ワークフローが有効で、対応フォルダが存在する場合に表示されます。")
            AddTip(d, "btnOpenDev",
                   "選択中の撮影日の「現像後」フォルダを Windows エクスプローラーで開きます。",
                   "1件のみ選択している時に使用できます。")
            AddTip(d, "btnMoveBack",
                   "選択した撮影日フォルダ（取込・RAW・現像後の有効なルート）を1つ前の管理段階へ戻します。",
                   "例：作業完了後 → 作業用、または長期アーカイブ → 作業完了後へ安全に戻せます。")
            AddTip(d, "btnMoveForward",
                   "選択した撮影日フォルダ（取込・RAW・現像後の有効なルート）を次の管理段階へ移動します。",
                   "作業完了後 → 長期アーカイブ時は年\期フォルダへ自動整理され、進捗画面で安全に処理します。")
            AddTip(d, "btnSyncDateNames",
                   "選択した撮影日について、取込元・RAW・現像後フォルダ間の日付フォルダ名や子フォルダ名のズレを同期します。",
                   "片方だけ名前変更してしまった際の整合性回復に使用します。")
            AddTip(d, "btnLaunchDaily",
                   "選択中の撮影日の「日次ワークフロー画面」を開きます（一覧のダブルクリックと同じ動作）。",
                   "連番作成・仕分け・RAW分離・現像振分・被写体編集・送付まで一貫して作業できます。")

            ' 診断タブ
            AddTip(d, "btnRunCheck",
                   "全ルートを走査し、取込・RAW・現像後間の名前ズレ、移動漏れ、アーカイブの年\期ズレを診断します。",
                   "診断のみを行い、このボタンだけではファイルの変更・移動は実行されません。")
            AddTip(d, "btnSyncAllMismatches",
                   "診断で見つかったフォルダ名ズレ・段階移動ズレを一括で自動同期します。",
                   "実行前に内容を確認し、安全にリネーム・移動を揃えます。")
            AddTip(d, "btnFixArchivePeriods",
                   "アーカイブ直下に置かれた日付フォルダを、設定された期分けルール（年\1期〜4期）配下へ一括整理します。",
                   "写真情報.txt や SQLite DB のパス情報も合わせて更新されます。")
            AddTip(d, "lvIssues",
                   "診断で検出された不整合・ズレの一覧です。",
                   "種類・対象撮影日・詳細内容を確認してから同期ボタンを実行してください。")

            ' 台帳タブ
            AddTip(d, "btnSyncLedger",
                   "全ルートの実フォルダ・写真情報.txt・scene.txt を再スキャンし、SQLite DB と Excel 管理台帳を最新状態へ同期します。",
                   "外付けHDD未接続時の既存履歴レコードは削除せず保全されます。")
            AddTip(d, "btnOpenLedgerViewer",
                   "SQLite DB / Excel 台帳の全22項目を階層ツリー形式で高速検索・閲覧できるビューアを開きます。",
                   "フォルダや X / 配布リンクのワンクリック起動にも対応しています。")
            AddTip(d, "btnOpenViewerExcel",
                   "Excel 管理台帳を読み取り安全な閲覧用コピーとして Excel で開きます。",
                   "原本ファイルをロックしないため、PhotoTools からの保存・自動同期を妨げません。")
            AddTip(d, "txtLedgerSummary",
                   "台帳同期・補完・リンク修復の実行結果サマリーが表示されます。",
                   "新規追加件数・空欄補完件数・リンク修復件数を確認できます。")
            AddTip(d, "txtLiveLog",
                   "メイン画面で実行したスキャン・段階移動・同期処理のリアルタイム動作ログです。",
                   "処理の進行状況やスキップ理由を時系列で確認できます。")
        End Sub

        ''' <summary>
        ''' DailyWorkflowForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateDailyWorkflowForm(d As Dictionary(Of String, String))
            AddTip(d, "btnOpenMaster",
                   "PhotoTools メイン管理画面（マスター）を開きます（既に開いている場合は前面へ表示）。",
                   "別の日付へ切り替えたい時や全体の進捗を確認したい時に押します。")
            AddTip(d, "btnOpenPhotoStats",
                   "この撮影日の写真に絞り込んだ状態で「撮影データ分析・EXIF集計」画面を開きます。",
                   "設定の「撮影データ分析」が ON の時のみ表示されます。")
            AddTip(d, "txtImpPath",
                   "この撮影日の「取込元」フォルダのフルパスです（選択・Ctrl+C でコピー可能）。",
                   "現像 OFF 運用時はこのフォルダが管理・送付の主対象になります。")
            AddTip(d, "txtRawPath",
                   "この撮影日の「RAW保存先」フォルダのフルパスです。",
                   "RAW管理が ON の場合に、分離保存された RAW データの配置先を表示します。")
            AddTip(d, "txtDevPath",
                   "この撮影日の「現像後」フォルダのフルパスです。",
                   "現像ワークフローが ON の場合に、現像済み写真の保存先を表示します。")

            ' シーン設定
            AddTip(d, "rdoPatternA",
                   "【日付フォルダ直下モード（1日1件のイベント・スタジオ等）】",
                   "この撮影日全体に対して1つの scene.txt（区分・イベント名）を保存します。",
                   "配下の全フォルダで同じイベント名が自動共有されます。")
            AddTip(d, "rdoPatternB",
                   "【子フォルダ直下モード（1日に複数の併せ・イベントがある場合）】",
                   "日付フォルダ配下に複数の子フォルダを作成し、子フォルダごとに別々の scene.txt を管理できます。")
            AddTip(d, "btnAddChildFolder",
                   "日付フォルダ配下へ新しい子フォルダを作成します（1日に複数イベント・スタジオがある時用）。",
                   "取込元・現像後・RAW の有効なルートへ連動して作成できます。")
            AddTip(d, "cmbCategory",
                   "撮影区分（イベント / 併せ / スタジオ / 屋外撮影 / 個撮など）を選択または入力します。",
                   "送付メッセージ作成時の既定テンプレート自動選択や台帳集計にも連動します。")
            AddTip(d, "cmbEventName",
                   "イベント名・スタジオ名・撮影場所を選択または直接入力します（過去の入力履歴から候補表示）。",
                   "scene.txt に保存され、全被写体プロパティや定型文の {イベント名} へ反映されます。")
            AddTip(d, "btnSaveScene",
                   "選択中の区分・イベント名を scene.txt と SQLite DB / Excel 台帳へ保存します。",
                   "保存後、配下の被写体プロパティや送付メッセージへ自動的に引き継がれます。")

            ' Step 1〜7
            AddTip(d, "btnStep1",
                   "【Step 1: 連番フォルダ一括作成】",
                   "被写体・衣装ごとの整理用に 01, 02, 03... の連番サブフォルダをまとめて作成します。",
                   "先に枠を作ってから仕分けしたい場合に便利です。")
            AddTip(d, "btnImportSort",
                   "【Step 2: 仕分け支援画面を開く】",
                   "取り込んだ写真をサムネイル確認しながらキーボード（1〜9キー等）で高速にフォルダ分けできます。",
                   "RAW 同名ファイルがある場合は JPEG と連動して移動・削除予定管理を行います。")
            AddTip(d, "btnStep2",
                   "【Step 3: RAW 分離移動・フォルダ構造複製】",
                   "取込フォルダ内の RAW ファイルを RAW 保存先ルートへ同じ階層構造のまま安全に移動・整理します。",
                   "RAW管理が ON の場合に利用できます。")
            AddTip(d, "btnLaunchLuminarNeo",
                   "【Step 4: 現像ソフト (Luminar) を起動】",
                   "設定された Luminar を起動し、現像作業を開始します（必要に応じて完了監視も連動）。",
                   "通常版かつ現像ワークフロー ON の場合に利用できます。")
            AddTip(d, "btnStep3",
                   "【Step 5: 現像後 JPEG 自動振分・完了監視】",
                   "現像ソフトから出力された JPEG を元フォルダ階層へ自動振分します。",
                   "出力フォルダ監視や完了時通知・電源操作の自動実行にも対応しています。")
            AddTip(d, "btnStep4",
                   "【Step 6: 現像比較・重複削除】",
                   "取込元と現像後を比較し、現像が完了した重複 JPEG 等を確認したうえで安全に整理・削除できます。",
                   "削除対象はチェックボックスで個別に確認してから実行されます。")
            AddTip(d, "btnStep5",
                   "【Step 7: 次段階へ移動（完了後 / アーカイブ）】",
                   "作業が終わったこの撮影日フォルダを次の管理段階（作業完了後または長期アーカイブ）へ移動します。",
                   "有効な全ルート（取込・RAW・現像後）を一括で安全に移動します。")

            ' ツリーと下部バー・右クリックメニュー
            AddTip(d, "tvFolders",
                   "この撮影日のフォルダ階層と登録済み被写体（モデル名・キャラ・送付状況・枚数）の一覧です。",
                   "クリックで対象を選択、ダブルクリックで被写体プロパティ編集、右クリックで各種操作メニューを開きます。")
            AddTip(d, "btnEditPhotoInfo",
                   "選択中フォルダの「被写体プロパティ編集画面」を開きます。",
                   "モデル名・衣装/キャラ・Xアカウント・配布リンク・送付済み状態を編集できます。")
            AddTip(d, "btnPhotoGallery",
                   "選択中フォルダ内の写真をタイル状のサムネイル一覧で確認します。",
                   "JPEG が無いフォルダでは RAW 内蔵プレビューを自動表示します。")
            AddTip(d, "btnSendGiga",
                   "選択中フォルダをギガファイル便アップローダーへ渡して ZIP 圧縮＆アップロードします。",
                   "完了後に URL・パスワード・保持期限を写真情報.txt と台帳へ自動記録できます。")
            AddTip(d, "btnSendPicolin",
                   "選択中フォルダの Picolin 連携画面を開きます。",
                   "Picolin サイトと対象フォルダを同時に開き、コピーした共有URLをクリップボード監視で自動保存します。")
            AddTip(d, "btnComposeMessage",
                   "選択中フォルダ（または同日の同一モデル複数フォルダまとめ）の送付メッセージ作成画面を開きます。",
                   "定型文の自動差し込み・メッセージコピー・X DM 自動貼り付けに対応しています。")
            AddTip(d, "btnOpenExplorer",
                   "選択中フォルダを Windows エクスプローラーで開きます。",
                   "現像 ON 時は現像後フォルダ優先、現像 OFF 時は取込フォルダを開きます。")
            AddTip(d, "btnRenameSub",
                   "選択中の子・孫フォルダ名を手動入力で変更します（有効なルートを一括同期）。",
                   "写真情報.txt・SQLite DB・Excel 台帳のリンクも自動で追従します。")
            AddTip(d, "btnRenameByPerson",
                   "登録済みのモデル名やキャラ名からルールに従って子・孫フォルダ名を一括改名します。",
                   "実行前に変更プレビュー画面で対象と新名称を確認できます（日付フォルダ自体は保護）。")
            AddTip(d, "btnReloadTree",
                   "実フォルダと写真情報.txt・DB を再読込し、ツリー表示と写真枚数を最新状態へ更新します。",
                   "外部からフォルダやファイルを追加・変更した後に押してください。")

            ' コンテキストメニュー
            AddTip(d, "mnuCtxEditPhotoInfo", "選択フォルダの被写体プロパティ編集画面を開きます。", "モデル名・キャラ・X・配布URLを編集・保存できます。")
            AddTip(d, "mnuCtxPhotoGallery", "選択フォルダの写真をサムネイル一覧で表示します。", "複数フォルダの切り替えや拡大表示にも対応しています。")
            AddTip(d, "mnuCtxImportSort", "取込後写真の仕分け支援画面を開きます。", "キーボード操作で高速にサブフォルダへ仕分けできます。")
            AddTip(d, "mnuCtxSendGiga", "選択フォルダをギガファイル便アップローダーで送信します。", "URL・パスワード・保持期限を写真情報.txt へ自動記録できます。")
            AddTip(d, "mnuCtxSendPicolin", "Picolin 連携画面を開き、共有URLをクリップボードから自動取込します。")
            AddTip(d, "mnuCtxComposeMessage", "選択フォルダの送付メッセージ作成画面を開きます。", "同日の同一Xアカウントのフォルダをまとめて送付文にすることもできます。")
            AddTip(d, "mnuCtxOpenExplorer", "選択フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "mnuCtxRenameSub", "子・孫フォルダ名を手動変更します（有効なルート・DB・台帳を一括同期）。")
            AddTip(d, "mnuCtxRenameByPerson", "登録済みの名前／キャラ名を使ってフォルダ名を変更する確認画面を開きます。")
            AddTip(d, "mnuCtxCopyImportMega", "取込後フォルダの MEGA 共有リンクを特例取得してクリップボードへコピーします。", "写真情報.txt の現像後 MEGA リンクは上書きしません。")
        End Sub

        ''' <summary>
        ''' PhotoInfoEditorForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePhotoInfoEditorForm(d As Dictionary(Of String, String))
            AddTip(d, "btnPrevFolder",
                   "同じ撮影日の「前のフォルダ」へ切り替えます（Alt + ←）。",
                   "未保存の変更がある場合は移動前に確認されます。")
            AddTip(d, "cmbFolderNav",
                   "同じ撮影日に含まれるフォルダ一覧から編集対象を直接切り替えます（子・孫フォルダ対応）。",
                   "連続して複数人の情報を登録する時に便利です。")
            AddTip(d, "btnNextFolder",
                   "同じ撮影日の「次のフォルダ」へ切り替えます（Alt + →）。",
                   "保存と組み合わせてテンポよく全員分を入力できます。")
            AddTip(d, "btnOpenWorkflow",
                   "この撮影日の「日次ワークフロー画面」を開きます（既に開いている場合は前面へ移動）。",
                   "全体のフォルダ構成や他ステップを実行したい時に押します。")
            AddTip(d, "cmbCategory",
                   "このフォルダの撮影区分（イベント / スタジオ / 併せ等）を選択します。",
                   "通常は scene.txt から自動読込され、送付テンプレート選択にも使われます。")
            AddTip(d, "txtDate",
                   "フォルダ名から自動認識された撮影日（YYYY-MM-DD）です。",
                   "Excel 管理台帳や定型文の {撮影日} にそのまま利用されます。")
            AddTip(d, "btnMultiFolder",
                   "同じ撮影日に同一モデル名のフォルダが複数見つかった場合に表示されます。",
                   "クリックすると関連フォルダ一覧を開き、すぐ別フォルダへ切り替えられます。")
            AddTip(d, "txtEvent",
                   "scene.txt から読み込まれたイベント名・スタジオ名です（選択・Ctrl+C コピー可）。",
                   "変更したい場合は右の「日次ワークフローで変更」から scene.txt を更新してください。")
            AddTip(d, "btnOpenDailyScene",
                   "イベント名・併せ名・スタジオ名（scene.txt）を編集するため日次ワークフローを開きます。",
                   "撮影日単位で一括管理することで表記ゆれを防ぎます。")

            ' リンク類
            AddTip(d, "txtMega",
                   "このフォルダの MEGA 共有リンク URL です。",
                   "右の「リンク取得/診断」で MEGAcmd から自動取得することもできます。")
            AddTip(d, "btnGetMega",
                   "MEGAcmd を呼び出してこのフォルダの MEGA 共有リンクを自動取得・診断します。",
                   "取得に成功すると左の欄へ自動入力されます。")
            AddTip(d, "btnCopyMega",
                   "入力されている MEGA 共有リンクをクリップボードへコピーします。")
            AddTip(d, "btnOpenMega",
                   "入力されている MEGA 共有リンクを既定の Web ブラウザで開いて確認します。")
            AddTip(d, "txtGoogleDrive",
                   "このフォルダの Google ドライブ共有リンク URL です（写真情報.txt【Googleドライブリンク】に保存）。",
                   "右の「Gドライブ取得」で rclone（rclone link）から自動取得することもできます。")
            AddTip(d, "btnGetGoogleDrive",
                   "rclone を呼び出してこのフォルダの Google ドライブ共有リンクを自動取得します。",
                   "取得に成功すると URL を自動入力・保存し、クリップボードへもコピーします。")
            AddTip(d, "btnCopyGoogleDrive",
                   "入力されている Google ドライブ共有リンクをクリップボードへコピーします。")
            AddTip(d, "btnOpenGoogleDrive",
                   "入力されている Google ドライブ共有リンクを既定の Web ブラウザで開いて確認します。")
            AddTip(d, "txtGiga",
                   "ギガファイル便のダウンロード URL です。",
                   "ギガファイル便アップローダーで送信すると自動的に記録されます。")
            AddTip(d, "btnSendGiga",
                   "このフォルダをギガファイル便アップローダーで開きます。",
                   "アップロード完了後に URL・パスワード・保持期限を自動反映できます。")
            AddTip(d, "btnCopyGiga",
                   "入力されているギガファイル便の URL をクリップボードへコピーします。")
            AddTip(d, "txtPicolin",
                   "Picolin（https://picolin.jp/）の共有 URL です。",
                   "右の「Picolin連携」を使うとブラウザ操作後にコピーした URL を自動取込できます。")
            AddTip(d, "btnSendPicolin",
                   "Picolin 連携ダイアログを開きます。",
                   "Picolin サイトとこのフォルダを同時に開き、コピーした共有URLを自動で取り込みます。")
            AddTip(d, "btnCopyPicolin",
                   "入力されている Picolin 共有 URL をクリップボードへコピーします。")
            AddTip(d, "btnOpenPicolin",
                   "入力されている Picolin 共有 URL を既定の Web ブラウザで開いて確認します。")
            AddTip(d, "txtMemo",
                   "フォルダ全体のメモ欄です（パスワード控え・受け渡し注意事項・特記事項など）。",
                   "写真情報.txt および台帳に保存されます。")

            ' 人物管理
            AddTip(d, "cmbPersonSelect",
                   "このフォルダに登録されている人物（1人目・2人目...）を切り替えます。",
                   "複数人で撮影した写真フォルダ（併せ等）では全員分を個別に登録できます。")
            AddTip(d, "btnAddPerson",
                   "このフォルダへ新しい人物エントリ（2人目以降）を追加します。",
                   "2ショ・併せ写真などで複数人へデータ送付・台帳管理したい時に使用します。")
            AddTip(d, "btnDelPerson",
                   "現在選択中の人物エントリを削除します（1人目のみの場合は入力クリア扱い）。",
                   "保存ボタンを押すまでファイルへは確定されません。")
            AddTip(d, "cmbName",
                   "被写体（モデル）の名前・ハンドルネームを入力します。",
                   "同日・過去履歴から候補が補完され、選択すると衣装・キャラ・Xアカウントも連動します。")
            AddTip(d, "cmbCostume",
                   "キャラクター名・作品名・衣装名を入力します。",
                   "同日候補からの選択や、右の「写真からキャラ検索」での AI 候補検索にも対応しています。")
            AddTip(d, "btnLookupChar",
                   "フォルダ内の写真から AI（Gemini）でキャラクター名・作品名候補を検索します。",
                   "送信前に顔マスク・縮小・Exif除去を必須で実施するため安全に利用できます。")
            AddTip(d, "txtX",
                   "被写体の X（旧Twitter）アカウント（@ID またはプロフィール URL）を入力します。",
                   "「@なし」「URL形式」でも保存時に正規化され、X DM 自動貼り付けにも使用されます。")
            AddTip(d, "btnFetchX",
                   "入力した X アカウントから現在の表示名をオンライン取得して名前欄へ補完します。",
                   "X 側の仕様変更等で取得できない場合は手動入力または履歴検索をご利用ください。")
            AddTip(d, "btnHistoryX",
                   "過去に撮影・登録した X アカウント履歴から検索してモデル名・Xアカウントを反映します。",
                   "同日絞り込みやキーワード検索で素早く過去の被写体を見つけられます。")
            AddTip(d, "btnOpenX",
                   "入力されている X アカウントのプロフィールページを既定ブラウザで開きます。",
                   "アカウントの入力間違い確認や送付前の確認に便利です。")
            AddTip(d, "txtComment",
                   "この人物ごとの個別メモ・撮影コメントを入力します（写真情報.txt に保存）。",
                   "送付時の話題メモや特徴記録などに活用できます。")

            ' リネーム・下部操作・サンプル画像
            AddTip(d, "btnRenameFolderByPerson",
                   "入力したモデル名・キャラ名を使ってこの子・孫フォルダ名を変更します。",
                   "確認画面で変更後名称を確認でき、有効な全ルート・DB・台帳を連動更新します（日付フォルダは対象外）。")
            AddTip(d, "chkAutoRenameOnSave",
                   "ON にすると「保存」実行時に、登録した名前／キャラ名からフォルダ名変更の確認画面を自動で開きます。",
                   "※日付フォルダ直下には誤改名防止のため適用されません。")
            AddTip(d, "btnOpenDevFolder",
                   "このフォルダ（現像 ON 時は現像後フォルダ、現像 OFF 時は取込フォルダ）をエクスプローラーで開きます。")
            AddTip(d, "btnCreateMessage",
                   "このフォルダを対象に「送付メッセージ作成画面」を開きます。",
                   "未保存の変更がある場合は先に確認してから送付画面へ引き継ぎます。")
            AddTip(d, "chkSent",
                   "このフォルダの写真を「データ送付済み」として記録します。",
                   "写真情報.txt・SQLite DB・Excel 管理台帳の送付状況および進捗フィルタへ即時連動します。")
            AddTip(d, "btnSave",
                   "編集内容を写真情報.txt（有効ルート間ペア同期）・SQLite DB・Excel 台帳へ保存します（Ctrl + S）。",
                   "画面は開いたまま維持されるため、続けて次のフォルダへ移動して編集できます。")
            AddTip(d, "btnSaveAndClose",
                   "編集内容を写真情報.txt・DB・台帳へ保存し、完了ダイアログを出さずにこの画面を閉じます。",
                   "1件だけ素早く編集して終わりたい時に便利です。")
            AddTip(d, "btnClose",
                   "被写体プロパティ編集画面を閉じます（未保存の変更がある場合は確認メッセージを表示します）。")
            AddTip(d, "btnSampleSourceSwitch",
                   "右側サンプル写真の表示ソース（「現像後」⇔「取込元」）を切り替えます。",
                   "JPEG が無いフォルダでは RAW 内蔵プレビューを自動表示します（現像 OFF 時は取込元固定）。")
            AddTip(d, "btnSampleGallery",
                   "このフォルダ内の全写真をタイル状のサムネイル一覧画面で表示します。",
                   "被写体や衣装を全体から見渡して確認したい時に便利です。")
            AddTip(d, "btnSampleRefresh",
                   "フォルダ内の写真一覧を再スキャンしてサンプル画像を最新状態へ読み込み直します。")
            AddTip(d, "picSample",
                   "選択中フォルダのサンプル写真プレビューです。",
                   "クリックすると大きなウィンドウで拡大表示（サンプル画像ビューア）を開きます。")
            AddTip(d, "btnSamplePrev",
                   "前のサンプル写真へ切り替えます。")
            AddTip(d, "btnSampleZoom",
                   "現在表示中のサンプル写真を拡大プレビューウィンドウで大きく表示します。",
                   "キャラ細部や名札・衣装確認に便利です。")
            AddTip(d, "btnSampleNext",
                   "次のサンプル写真へ切り替えます。")
        End Sub

        ''' <summary>
        ''' MessageComposerForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateMessageComposerForm(d As Dictionary(Of String, String))
            AddTip(d, "btnOpenTplSettings",
                   "設定画面の「送付メッセージ定型文」タブを開きます。",
                   "定型文の追加・編集・撮影区分別既定設定を行い、保存後すぐ反映されます。")
            AddTip(d, "txtMemberSearch",
                   "左の被写体一覧を名前・キャラ名・Xアカウントでリアルタイムに絞り込みます。",
                   "人数が多いイベント撮影日でも送付相手を素早く見つけられます。")
            AddTip(d, "lvMembers",
                   "撮影日に含まれる被写体（同一Xアカウント／同一名で集約）の一覧です。",
                   "選択すると右側の対象フォルダ一覧とメッセージ本文が自動で切り替わります。")
            AddTip(d, "btnLoadSameDay",
                   "同じ撮影日の他フォルダも読み込み、複数フォルダをまとめて1通の送付メッセージにできるようにします。",
                   "単独フォルダから開いた場合でも、同日に撮影した他衣装分を合算送付できます。")
            AddTip(d, "cmbRecipient",
                   "メッセージ本文の {相手名} へ差し込む宛先名を選択または変更します。",
                   "フォルダ内に複数人が登録されている場合は送付相手を切り替えられます。")
            AddTip(d, "cmbTemplate",
                   "使用する送付メッセージ定型文を選択します。",
                   "撮影区分に応じて既定テンプレートが自動選択され、切り替えると本文プレビューへ即反映されます。")
            AddTip(d, "chkIncludeGigaFile",
                   "ON にすると、記録済みのギガファイル便 URL・パスワード・保持期限を {データリンク} へ出力します。",
                   "未登録または期限切れフォルダが含まれる場合は作成時にアップロード画面へ案内されます。")
            AddTip(d, "chkIncludePicolin",
                   "ON にすると、記録済みの Picolin 共有 URL・パスワード・保持期限を {データリンク} へ出力します。",
                   "未登録フォルダがある場合は Picolin 連携画面で URL を取り込んでから出力できます。")
            AddTip(d, "chkIncludeGoogleDrive",
                   "ON にすると、記録済みの Google ドライブ共有リンクを {データリンク} および {GoogleドライブURL} へ出力します。",
                   "未取得フォルダが含まれる場合は作成時に rclone での自動取得を確認します。")
            AddTip(d, "btnFetchGoogleDriveLinks",
                   "チェック済みフォルダのうち Google ドライブ共有リンクが未取得のものを rclone でまとめて取得・保存します。")
            AddTip(d, "cmbMegaComment",
                   "MEGA リンク出力時に {MEGAコメント} へ差し込む補足文パターンを選択します。",
                   "パターンの追加・編集は右上の定型文設定から行えます。")
            AddTip(d, "txtDlPw",
                   "ダウンロードパスワードを入力します（空欄時は各フォルダに記録されたパスワードを使用）。",
                   "ここで入力した値は本文のパスワード表示へ反映されます。")
            AddTip(d, "txtExpiry",
                   "データの保持期限・ダウンロード期限（例: 7日間 / 2026年5月1日まで）を指定します。",
                   "空欄時は各フォルダの記録値を使用します。")
            AddTip(d, "btnOpenPicolinAssist",
                   "対象フォルダの Picolin 連携・URL 自動取込ダイアログを開きます。",
                   "Picolin へアップロードしてコピーした共有URLをそのまま自動保存できます。")
            AddTip(d, "lvFolders",
                   "送付対象となるフォルダ一覧と、各配布リンク（ギガファイル便 / Picolin 等）・送付済み状況です。",
                   "チェックを入れたフォルダのみがメッセージのリンク出力・送付済み更新の対象になります。")
            AddTip(d, "btnCreateMsg",
                   "選択中の定型文・宛先・チェック済みフォルダのリンク情報を組み合わせて送付メッセージ本文を生成します。",
                   "必要なリンクが未取得の場合は自動で取得・登録フローへ案内します。")
            AddTip(d, "btnPreviewPhotos",
                   "選択中フォルダの写真をサムネイル一覧で確認します。",
                   "送付先と写真内容の取り違え防止のため、送信前の最終確認に便利です。")
            AddTip(d, "btnCopyImportMega",
                   "選択フォルダに対応する取込後フォルダの MEGA 共有リンクを特例取得してコピーします。",
                   "現像後 MEGA リンク設定は上書きせずに確認用・元データ共有用として取得できます。")
            AddTip(d, "btnOpenSelectedMega",
                   "選択フォルダに記録されている MEGA 共有リンクをブラウザで開いて動作確認します。")
            AddTip(d, "txtMessage",
                   "生成された送付メッセージ本文です（直接追記・微修正も可能）。",
                   "確認後に「メッセージをコピー」または「X DMに貼り付け」を実行してください。")
            AddTip(d, "chkMarkSent",
                   "ON にすると、「メッセージをコピー」または「X DMに貼り付け」実行時に対象フォルダを自動で「送付済み」へ更新します。",
                   "写真情報.txt・SQLite DB・Excel 台帳・送付履歴ログまで一括記録されます。")
            AddTip(d, "btnOpenXDmAndPaste",
                   "設定されたブラウザ（Chrome / Edge）で相手の X プロフィール → DM 入力欄を開き、本文を自動貼り付けします。",
                   "※誤送信防止のため送信ボタン押下や Enter 送信は一切行いません。内容確認のうえ手動で送信してください。")
            AddTip(d, "btnCopyMessage",
                   "本文をクリップボードへコピーします（チェックが ON の場合は送付済みも自動更新）。",
                   "X・Instagram・LINE など任意の送信先へ Ctrl+V で貼り付けて送付できます。")
            AddTip(d, "btnClose",
                   "送付メッセージ作成画面を閉じます。")
        End Sub

        ''' <summary>
        ''' SettingsForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateSettingsForm(d As Dictionary(Of String, String))
            ' タブ見出し（8タブ）
            AddTip(d, "tabPaths",
                   "【フォルダ・台帳パスタブ】",
                   "取込元・RAW・現像後・アーカイブ・データ保存先・Excel台帳・現像出力先・X連携ブラウザのパスを設定します。")
            AddTip(d, "tabPeriodMega",
                   "【期分け・拡張子（・MEGA）タブ】",
                   "アーカイブ時の1期〜4期の月割り当て、RAW／画像として扱う拡張子一覧を設定します。")
            AddTip(d, "tabOsData",
                   "【OS登録・データ管理タブ】",
                   "エクスプローラー右クリックメニュー・送る・カスタムプロトコル・トレイ常駐・フォルダ説明・ログ出力先を管理します。")
            AddTip(d, "tabTemplates",
                   "【送付メッセージ定型文タブ】",
                   "撮影区分ごとの送付メッセージテンプレートの作成・複製・既定設定、差し込みトークンの挿入を行います。")
            AddTip(d, "tabAiSettings",
                   "【AIキャラ名検索設定タブ】",
                   "Gemini API キーの暗号化保存、使用モデル選択、送信画像の顔マスク・縮小サイズなど保護設定を行います。")
            AddTip(d, "tabDatabase",
                   "【SQLite DB管理タブ】",
                   "ローカルデータベースの件数・状態確認、手動バックアップ・復元、全ルート再スキャン、Excel台帳再同期を行います。")
            AddTip(d, "tabDiscord",
                   "【Discord・完了監視タブ】",
                   "現像エクスポート完了監視の待機秒数・安全ガード、および外出先から操作できる Discord Bot 通知設定を行います。")
            AddTip(d, "tabFeatures",
                   "【機能ON/OFF・モードタブ】",
                   "撮影者名、ツールチップ表示のON/OFF、RAW・現像・アーカイブ機能の個別ON/OFF、配布モード切替を行います。")
            AddTip(d, "tabGoogleDrive",
                   "【Googleドライブ連携タブ】",
                   "rclone を用いた Google ドライブ共有リンク自動取得の ON/OFF、rclone.exe・リモート名・パス対応・接続テストを設定します（通常・配布モード両対応）。")
            AddTip(d, "tabPhotoStats",
                   "【撮影データ分析タブ】",
                   "ExifTool による写真 EXIF・Canon 固有タグの SQLite 登録・集計機能の ON/OFF、exiftool.exe パス、自動登録オプションを設定します（通常・配布両モード対応）。")

            ' Tab 0: フォルダ・台帳パス
            AddTip(d, "txtImportRoot1",
                   "メインの「取込写真」保存先ルートフォルダ（作業完了後段階・JPEG/元写真）を指定します。",
                   "現像ワークフロー OFF 時は、このフォルダが管理・送付・サムネイル確認の主対象になります。")
            AddTip(d, "txtImportRoot2",
                   "サブの「作業用取込写真」ルートフォルダ（任意・高速SSD等の作業領域）を指定します。",
                   "使わない場合は空欄のままで問題ありません。設定すると「作業用」段階が有効になります。")
            AddTip(d, "txtRawSaveRoot",
                   "メインの「RAWデータ」保存先ルートフォルダ（作業完了後段階）を指定します。",
                   "RAW管理が ON の場合に Step 3 の分離移動先として使用されます。")
            AddTip(d, "txtRawSaveRoot2",
                   "サブの「作業用RAW」ルートフォルダ（任意・作業用ドライブ側）を指定します。",
                   "作業用段階から完了後段階へ移動する際、RAW フォルダも連動移動されます。")
            AddTip(d, "txtDevelopedRoot",
                   "現像済み写真を管理する「現像後」ルートフォルダを指定します。",
                   "現像ワークフロー ON 時、送付リンク作成やサムネイル確認の主対象になります。")
            AddTip(d, "txtRawArchiveRoot",
                   "長期アーカイブ段階へ移動した「RAWデータ」の退避先ルート（外付けHDD等）を指定します。",
                   "配下に「年\期」フォルダが自動生成されます。")
            AddTip(d, "txtDevArchiveRoot",
                   "長期アーカイブ段階へ移動した「現像後写真」の退避先ルートを指定します。",
                   "配下に「年\期」フォルダが自動生成されます。")
            AddTip(d, "txtImportArchiveRoot",
                   "長期アーカイブ段階へ移動した「取込元写真」の退避先ルートを指定します。",
                   "配下に「年\期」フォルダが自動生成されます。")
            AddTip(d, "txtDataDir",
                   "SQLite DB・定型文・X履歴・AI設定・ログファイルを保存する内部データフォルダです。",
                   "通常は既定値のまま運用することを推奨します。")
            AddTip(d, "txtExcelPath",
                   "自動同期する Excel 管理台帳（写真管理一覧.xlsx）の保存先ファイルパスを指定します。",
                   "写真情報.txt 保存時や台帳同期時に自動更新されます。")
            AddTip(d, "txtDevelopOutputFolder",
                   "現像ソフトが書き出す「固定の現像出力フォルダ」（任意）を指定します。",
                   "設定すると Step 5 監視画面から撮影日ごとの現像後フォルダへ自動移動・振分できます。")
            AddTip(d, "txtLuminarNeoExe",
                   "Step 4 で起動する Luminar 実行ファイル (.exe) のパスを指定します（空欄時は自動検出）。",
                   "配布モード時は非表示、通常版で現像 OFF 時は無効化されます（保存済みパスは保持されます）。")
            AddTip(d, "cmbXBrowserType",
                   "送付メッセージ「X DMに貼り付け」で使用するブラウザを選択します。",
                   "「自動検出」は Google Chrome を優先し、未導入時は Microsoft Edge を自動利用します。")
            AddTip(d, "btnTestXBrowserLogin",
                   "X DM 連携用の専用プロファイルでブラウザを起動し、X へのログイン状態を確認・事前ログインします。",
                   "普段使いのブラウザ履歴とは分離された専用プロファイルで安全にログインを保持します。")
            AddTip(d, "txtXBrowserExe",
                   "標準以外の場所にある Chrome / Edge 実行ファイル (.exe) を使いたい場合のみ指定します。",
                   "通常は空欄のままで自動検出されます。")

            ' Tab 1: 期分け・拡張子・MEGA
            AddTip(d, "txtQ1", "アーカイブ「1期」に振り分ける月をカンマ区切りで指定します（例: 1,2,3）。", "アーカイブ移動時の「YYYY年\1期」自動振り分けに使用します。")
            AddTip(d, "txtQ2", "アーカイブ「2期」に振り分ける月をカンマ区切りで指定します（例: 4,5,6）。", "アーカイブ移動時の「YYYY年\2期」自動振り分けに使用します。")
            AddTip(d, "txtQ3", "アーカイブ「3期」に振り分ける月をカンマ区切りで指定します（例: 7,8,9）。", "アーカイブ移動時の「YYYY年\3期」自動振り分けに使用します。")
            AddTip(d, "txtQ4", "アーカイブ「4期」に振り分ける月をカンマ区切りで指定します（例: 10,11,12）。", "アーカイブ移動時の「YYYY年\4期」自動振り分けに使用します。")
            AddTip(d, "txtRawExt", "RAW ファイルとして扱う拡張子をカンマ区切りで指定します（例: .ARW,.CR2,.CR3,.NEF,.DNG）。", "Step 2 仕分け連動・Step 3 RAW移動・RAWプレビュー判定に使用します。")
            AddTip(d, "txtImgExt", "通常の画像ファイルとして扱う拡張子をカンマ区切りで指定します（例: .JPG,.JPEG,.PNG,.TIF）。", "写真枚数集計・サムネイル一覧・現像後振分の対象になります。")
            AddTip(d, "txtMegaCmdPath", "MEGAcmd の mega-export.bat（または実行ファイル）のパスを指定します。", "MEGA 共有リンクの自動取得・診断に使用します。")
            AddTip(d, "txtMegaRemoteRoot", "MEGA 上の現像後写真ルートパス（例: /写真1/現像後）を指定します。", "ローカルパスとの対応付けから共有リンクを自動取得します。")
            AddTip(d, "txtMegaImportRemoteRoot", "特例コピー機能で使用する取込後写真の MEGA リモートパス（例: /写真1/eos）を指定します。", "空欄時は通常の MEGA リモートパスから自動推定します。")
            AddTip(d, "txtMegaSyncRoot", "MEGA 同期対象ローカルルートパス（任意）を指定します。", "ローカルフォルダから MEGA リモートパスを変換する際の基準になります。")
            AddTip(d, "txtMegaLogPath", "MEGA 共有リンク取得時のデバッグログ出力先ファイルパスです。", "リンク取得失敗時の原因調査に利用されます。")

            ' Tab 2: OS登録・データ管理
            AddTip(d, "btnRegContextMenu", "フォルダの右クリックメニューへ「被写体プロパティ」を登録します（管理者権限不要・HKCU）。", "エクスプローラーから直接 PhotoTools の編集・ワークフローを起動できます。")
            AddTip(d, "btnUnregContextMenu", "フォルダ右クリックメニューから「被写体プロパティ」の登録を解除します。")
            AddTip(d, "btnRegProtocol", "Excel 管理台帳のリンクをクリックして PhotoTools を直接起動する phototools:// プロトコルを登録します。")
            AddTip(d, "btnRegSendTo", "エクスプローラーの「送る (SendTo)」メニューへギガファイル便アップローダーを登録します。")
            AddTip(d, "btnRunFirstSetup", "OS 連携（右クリック・送る・プロトコル・自動起動）をまとめて設定するセットアップ画面を開きます。")
            AddTip(d, "btnUnregAllOs", "登録済みの全 OS 連携・ショートカット・Windows 自動起動を一括解除します。", "アプリを手動削除・移行する前の後片付けに推奨されます。")
            AddTip(d, "btnRemoveLegacyMemo", "旧バージョンで登録されていた右クリックメニュー「被写体情報メモを作成」を検索して削除します。", "管理者領域にある場合は確認のうえ UAC 昇格で削除します。")
            AddTip(d, "chkEnableFolderInfoTip", "ON にすると写真情報.txt／scene.txt 保存時に desktop.ini へフォルダ説明を書き込みます。", "エクスプローラー上でフォルダにマウスを乗せた際にモデル名やイベント名がポップアップ表示されます。")
            AddTip(d, "btnSyncFolderInfoTips", "既存の全管理フォルダを走査し、写真情報.txt／scene.txt の内容を desktop.ini へ一括反映します。", "フォルダ説明機能を有効にした初回に1度実行すると全過去フォルダへ反映されます。")
            AddTip(d, "btnOpenDataFolder", "SQLite DB・定型文・履歴ファイルが保存されている data フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnOpenLogFolder", "PhotoTools の動作ログ・エラーログが保存されている logs フォルダをエクスプローラーで開きます。")
            AddTip(d, "chkEnableResidentMode", "ON にするとウィンドウを閉じてもシステムトレイに常駐し、次回の起動や自動更新を高速化します。", "トレイアイコンの右クリックメニューからいつでも完全終了できます。")
            AddTip(d, "chkStartWithWindows", "ON にすると Windows ログイン時にトレイ常駐状態で自動起動します（管理者権限不要）。", "常駐モードが ON の時に設定できます。")
            AddTip(d, "chkShowTrayBalloon", "ウィンドウを閉じてシステムトレイへ格納した際、通知バルーンを表示します。")
            AddTip(d, "numWorkingRefreshCooldown", "メイン画面の自動更新を実行した後、連続再スキャンを抑止する待機インターバル（秒）を設定します。", "大量ファイル書き込み中の高負荷を防ぎ、待機中の変化は終了後にまとめて1回反映します。")

            ' Tab 3: 定型文・MEGAコメント
            AddTip(d, "lstTemplates", "登録されている送付メッセージ定型文の一覧です（★ は撮影区分の既定テンプレート）。", "クリックして右側の編集欄へ読み込みます。")
            AddTip(d, "btnAddTemplate", "新しい送付メッセージ定型文を追加します。", "追加後、右側で名前・区分・本文を入力して「この定型文を反映」または「すべて保存」を押してください。")
            AddTip(d, "btnDupTemplate", "現在選択中の定型文を複製して新しいテンプレートを作成します。", "既存文面をベースに別イベント用・別用途の定型文を作る時に便利です。")
            AddTip(d, "btnDeleteTemplate", "現在選択中の定型文を削除します（確認メッセージあり）。")
            AddTip(d, "btnRestoreDefaultTemplates", "初期テンプレートのうち不足しているものだけを安全に補完します。", "ご自身で追加・編集済みのテンプレートは消去されません。")
            AddTip(d, "txtTplName", "定型文の識別名（例: イベント撮影・通常送付）を入力します。")
            AddTip(d, "cmbTplCategory", "この定型文を紐付ける撮影区分（イベント / スタジオ / 併せ / 共通など）を選択します。", "送付メッセージ作成時に同じ区分の既定テンプレートが自動選択されます。")
            AddTip(d, "chkTplDefault", "ON にすると、選択した撮影区分でメッセージを作成する際に最初に選ばれる既定テンプレートになります。")
            AddTip(d, "txtTplBody", "送付メッセージ本文のテンプレートです。", "上のトークンボタンを押すと {相手名}・{撮影日}・{イベント名}・{データリンク}・{撮影者名} 等をカーソル位置へ挿入できます。")
            AddTip(d, "btnSaveTemplateItem", "右側の編集内容を一覧の選択中テンプレートへ一時反映します。", "最終的に画面右下の「すべて保存」を押すとファイルへ確定保存されます。")
            AddTip(d, "cmbDefaultMegaPreset", "編集・選択する MEGA コメントパターンを切り替えます（★既定 が初期選択パターン）。")
            AddTip(d, "btnAddMegaPreset", "新しい MEGA コメントパターンを追加します。")
            AddTip(d, "btnDeleteMegaPreset", "現在選択中の MEGA コメントパターンを削除します。")
            AddTip(d, "chkMegaPresetDefault", "ON にすると、送付メッセージ作成時にこの MEGA コメントパターンが初期選択されます。")
            AddTip(d, "txtMegaPresetName", "MEGA コメントパターンの名前を入力します。")
            AddTip(d, "txtMegaPresetBody", "MEGA リンク選択時に {MEGAコメント} へ差し込まれる説明文を入力します。", "本文に {MEGAコメント} が無い場合は {データリンク} の直下へ自動付与されます。")

            ' Tab 4: AIキャラ名検索
            AddTip(d, "txtGeminiApiKey", "AI キャラ名検索で使用する Gemini API キーを入力します。", "入力して右の「暗号化保存」を押すと Windows DPAPI で安全に暗号化保存されます。")
            AddTip(d, "btnSaveApiKey", "入力された Gemini API キーを Windows ユーザー専用の DPAPI 暗号化ファイルへ保存します。", "平文では保存されません。")
            AddTip(d, "btnDeleteApiKey", "保存済みの暗号化 Gemini API キーファイルを削除します。")
            AddTip(d, "cmbAiModel", "AI キャラ名検索に使用する Gemini モデル名を選択または入力します。", "「モデル一覧取得」を押すと現在の API キーで利用可能な最新モデル一覧を取得できます。")
            AddTip(d, "btnFetchAiModels", "登録済みの API キーで Gemini API へ問い合わせ、利用可能なモデル一覧を取得して候補へ反映します。")
            AddTip(d, "btnTestAiConnection", "現在の API キーとモデル設定で Gemini API への疎通確認を行います。", "指定モデルが利用不可の場合は推奨モデルへ自動切替して案内します。")
            AddTip(d, "chkPaidTierConfirmed", "ご利用の Gemini API アカウントが有料枠（入力データがモデル学習に使用されない契約）であることを確認済みにします。", "被写体保護のため、確認チェックがない場合は AI 検索を実行できない安全設計になっています。")
            AddTip(d, "numMaxEdge", "AI 検索時に送信する縮小画像の最大長辺サイズ（ピクセル）を指定します。", "小さいほど送信データ量とプライバシーリスクを抑えられます（推奨: 640px 前後）。")
            AddTip(d, "numJpegQuality", "AI 検索用に一時生成する JPEG 画像の圧縮品質（40〜95）を指定します。", "Exif 情報は自動除去され、送信後の一時データは残りません。")
            AddTip(d, "cmbDefaultMaskStyle", "AI キャラ検索画面で顔マスクを描く際の初期方式（Black: 黒塗り / Mosaic: モザイク）を選択します。")
            AddTip(d, "cmbDefaultOutputFmt", "AI 検索で見つかった候補を衣装／キャラ欄へ反映する際の表記フォーマットを選択します。", "例: キャラ名 (作品名) / キャラ名のみ / 作品名 / キャラ名")

            ' Tab 5: SQLite DB管理
            AddTip(d, "txtDbStatusInfo", "SQLite データベースのファイルパス・サイズ・各テーブル登録件数・バックアップ世代数を表示します。")
            AddTip(d, "btnRefreshDbStatus", "SQLite データベースの最新状態と登録件数を再読込して上の表示を更新します。")
            AddTip(d, "btnDbManualBackup", "現在の SQLite データベースのスナップショットバックアップを今すぐ作成します。", "自動の1日1回・7世代バックアップとは別に、大きな作業前の退避に便利です。")
            AddTip(d, "btnDbRestoreBackup", "過去のバックアップ (.db) を選択して SQLite DB を復元します。", "復元前に整合性チェックを実施し、現行 DB も自動退避するため安全にやり直せます。")
            AddTip(d, "btnDbOpenBackupFolder", "SQLite バックアップファイルが保管されているフォルダをエクスプローラーで開きます。")
            AddTip(d, "btnDbRescanAll", "全ルートおよび既存 Excel・JSON を再スキャンし、SQLite DB と写真枚数キャッシュを最新化します。", "外付け HDD 未接続時の過去レコードは削除せず未接続フラグで保全されます。")
            AddTip(d, "btnDbSyncToExcel", "SQLite DB の最新データから Excel 管理台帳（写真管理一覧.xlsx）を再生成・同期します。", "Excel で台帳を開いている場合は閉じてから実行してください。")
            AddTip(d, "btnDbOpenModelManager", "モデル管理画面（プロフィール編集・名寄せ統合・旧名管理・撮影／送付履歴）を開きます。")

            ' Tab 6: Discord・完了監視
            AddTip(d, "numExportSoundSettle", "Luminar のエクスポート完了音を検知してから最終確定とみなすまでの待機秒数です。", "最後のファイル書き込み完了を確実に待つための猶予時間です。")
            AddTip(d, "numExportIdleFallback", "完了音が鳴らない・無音環境の場合に CPU / GPU / 書込 I/O の低負荷状態から完了判定する秒数です。")
            AddTip(d, "numExportPowerCountdown", "エクスポート完了後にスリープ／シャットダウンを実行する前のキャンセル猶予カウントダウン秒数です。")
            AddTip(d, "chkExportAbortOnUnsorted", "ON にすると未振分・保留ファイルが残っている場合はスリープ／シャットダウンを自動中止します。", "データ未整理のまま PC 電源が切れるのを防ぐ安全ガードです。")
            AddTip(d, "chkDiscordEnabled", "ON にすると、エクスポート完了時に Discord へ通知を送り、スマホのボタンから PC 電源操作を受け付けます。")
            AddTip(d, "txtDiscordBotToken", "Discord Developer Portal で発行した Bot トークンを入力します。", "右の「暗号化保存」を押すと Windows DPAPI で暗号化保存されます。")
            AddTip(d, "btnSaveDiscordToken", "入力した Discord Bot トークンを Windows DPAPI で暗号化保存します。")
            AddTip(d, "btnDeleteDiscordToken", "保存済みの Discord Bot トークンを削除します。")
            AddTip(d, "txtDiscordChannelId", "完了通知と操作ボタンを送信する Discord テキストチャンネルの ID を入力します。", "Discord の開発者モードを ON にし、チャンネル右クリック「IDをコピー」で取得できます。")
            AddTip(d, "txtDiscordAllowedUserId", "Discord 上のボタン操作を許可するご自身のユーザー ID（必須）を入力します。", "指定したユーザー以外のタップは無視されるため、第三者からの誤操作を防ぎます。")
            AddTip(d, "numDiscordRemoteTimeout", "完了通知送信後、Discord からのボタン操作を待機するタイムアウト時間（分）を設定します。")
            AddTip(d, "btnVerifyDiscordBot", "登録済み Bot トークンの有効性を確認し、専用サーバーへの Bot 招待 URL をクリップボードへコピーします。")
            AddTip(d, "btnTestDiscordNotify", "Discord へテスト通知を送信し、60秒以内にボタン応答が正しく受信できるか疎通テストを行います。")

            ' Tab 7: 機能ON/OFF・モード
            AddTip(d, "txtPhotographerName",
                   "ご自身の撮影者名・ハンドルネームを入力します。",
                   "送付メッセージ定型文に {撮影者名} がある場合に自動で差し込まれます（空欄時は省略）。")
            AddTip(d, "chkEnableUiToolTips",
                   "全画面のボタン・タブ・入力項目にマウスを置いた時の詳細説明ツールチップ表示を ON / OFF します（既定 ON）。",
                   "「すべて保存」を押すと現在開いている全画面へ即座に反映されます。操作に慣れたら OFF にできます。")
            AddTip(d, "cmbFeaturePreset",
                   "RAW・現像・アーカイブの3機能を一括設定できるかんたんプリセットを選択します。",
                   "選択後も下のチェックボックスで個別に調整でき、既存パスや履歴データは消去されません。")
            AddTip(d, "btnOpenFeatureWizard",
                   "初回起動時と同じ「機能選択＆初期フォルダ設定ウィザード」をいつでも再実行できます。",
                   "基準フォルダからの一括パス提案や機能構成の見直しに便利です。")
            AddTip(d, "chkEnableRaw",
                   "ON にすると RAW 分離保存（Step 3）・RAW フォルダ管理・RAW アーカイブ機能を有効にします。",
                   "OFF 時は配布モードでは非表示・通常版では無効化されますが、設定済みの RAW パスは削除されず保持されます。")
            AddTip(d, "chkEnableDevelop",
                   "ON にすると現像後フォルダ管理・Step 5 振分・Step 6 比較削除を有効にします。",
                   "OFF にすると取込フォルダをそのまま管理・送付・サムネイル・台帳の主対象としてシンプルに運用できます。")
            AddTip(d, "chkEnableArchive",
                   "ON にすると長期アーカイブ段階・Step 7 アーカイブ移動・年\期整理機能を有効にします。",
                   "OFF 時は配布モードでは非表示・通常版では無効化されますが、既存のアーカイブ設定値はそのまま保持されます。")
            AddTip(d, "chkThirdPartyMode",
                   "通常版で配布モードの表示・動作をテストするための切替スイッチです。",
                   "ON にするとタイトル末尾に [配布モード] が付き、MEGA・Luminar および OFF 機能の UI を非表示にします（既存の設定・リンク・定型文・Luminarパスは一切消去されません）。")

            ' Tab 8: Googleドライブ連携（rclone）
            AddTip(d, "chkGoogleDriveEnabled",
                   "Google ドライブ共有リンク自動取得機能（rclone 連携）の ON / OFF を切り替えます（通常モード・配布モード両対応 / 既定 OFF）。",
                   "OFF にしても設定値や保存済みの Google ドライブ URL は消去されずそのまま保持されます。")
            AddTip(d, "txtRcloneExePath",
                   "rclone.exe のフルパスを指定します（空欄時は PATH や一般的なインストール先から自動検出）。")
            AddTip(d, "btnBrowseRcloneExe",
                   "PC 内の rclone.exe ファイルをファイル選択ダイアログから指定します。")
            AddTip(d, "btnDetectRcloneExe",
                   "環境変数 PATH や WinGet / Scoop / Chocolatey 等の配置先から rclone.exe を自動検出します。")
            AddTip(d, "cmbGoogleDriveRemote",
                   "rclone config で作成した Google ドライブ用リモート名（例: gdrive:）を選択または入力します。")
            AddTip(d, "btnDetectGoogleDriveRemotes",
                   "rclone listremotes を実行し、登録済みのリモート一覧をコンボボックスへ自動読み込みします。")
            AddTip(d, "btnLaunchRcloneConfig",
                   "コマンドプロンプトで `rclone config` を開き、ブラウザ認証による Google ドライブの初期設定を行います。")
            AddTip(d, "txtGoogleDriveLocalRoot",
                   "Google ドライブへ同期しているローカル基準フォルダを指定します（空欄時は現像後／取込ルートを自動使用）。")
            AddTip(d, "btnBrowseGoogleDriveLocalRoot",
                   "Google ドライブ同期先のローカル基準フォルダを参照選択します。")
            AddTip(d, "txtGoogleDriveRemoteRoot",
                   "Google ドライブ上の対応ルートパス（例: 写真/現像後）を指定します（空欄時はマイドライブ直下）。")
            AddTip(d, "btnTestGoogleDriveConnection",
                   "指定された rclone リモートとルートパスへ接続テスト（rclone lsd）を実行し疎通を確認します。")
            AddTip(d, "btnOpenRcloneDownload",
                   "rclone 公式ダウンロードページ（https://rclone.org/downloads/）を既定ブラウザで開きます。")
            AddTip(d, "btnOpenGoogleDriveHelp",
                   "rclone の導入手順・初期設定ウィザード・パス対応ルールをまとめた内蔵ヘルプを開きます。")

            ' Tab 9: 撮影データ分析（ExifTool）
            AddTip(d, "chkPhotoStatsEnabled",
                   "撮影データ分析・EXIF集計機能（ExifTool 連携）の ON / OFF を切り替えます（通常モード・配布モード両対応 / 既定 OFF）。",
                   "OFF にしても exiftool.exe パスや SQLite に蓄積済みの撮影データは消去されず保全されます。")
            AddTip(d, "txtExifToolExePath",
                   "exiftool.exe のフルパスを指定します（空欄時は PATH・アプリ配下 tools\\exiftool\\ 等から自動検出）。",
                   "Windows 版の exiftool(-k).exe は必ず exiftool.exe へリネームしてご利用ください。")
            AddTip(d, "btnBrowseExifToolExe",
                   "PC 内の exiftool.exe をファイル選択ダイアログから指定します。")
            AddTip(d, "btnDetectExifToolExe",
                   "環境変数 PATH や標準配置先から exiftool.exe を自動検出して入力欄へセットします。")
            AddTip(d, "chkPhotoStatsAutoImport",
                   "ON にすると、取込仕分け（ImportSort）確定時に移動した写真をバックグラウンドで自動的に DB 登録します。")
            AddTip(d, "chkPhotoStatsAutoDevelop",
                   "ON にすると、現像後の自動仕分け（Step 5）完了時に書き出し画像をバックグラウンドで自動的に DB 登録します。")
            AddTip(d, "chkPhotoStatsIncludeRaw",
                   "ON にすると RAW ファイル（.CR3 / .CR2 等）もスキャン・自動登録対象に含めます（Canon 固有タグ取得に推奨）。")
            AddTip(d, "btnTestExifTool",
                   "指定された exiftool.exe を実行してバージョン番号と正常動作を確認します。")
            AddTip(d, "btnOpenExifToolDownload",
                   "ExifTool 公式サイト（https://exiftool.org/）を既定ブラウザで開きます。")
            AddTip(d, "btnOpenPhotoStatsHelp",
                   "ExifTool の導入手順・リネーム注意点・集計機能の使い方をまとめた内蔵ヘルプを開きます。")

            ' 下部ボタン
            AddTip(d, "btnSaveAll",
                   "全タブの設定変更を settings.ini・定型文・AI設定へまとめて保存し、開いている画面へ即時反映します。",
                   "無効・非表示になっている項目の既存設定値は上書きせず安全に保全されます。")
            AddTip(d, "btnClose",
                   "設定エディタを閉じます（未保存の変更は破棄されます）。")
        End Sub
    End Class

End Namespace
