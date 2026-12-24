Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 UiToolTipCatalog.SubForms.vb
'   サブ画面・ダイアログ・付属ツール・インストーラー（全28画面）の詳細日本語ツールチップ辞書。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Infrastructure

    ''' <summary>
    ''' 全画面・全ダイアログのボタン・タブ・入力項目・列ヘッダー用 詳細ツールチップ文言カタログ（サブ画面・独立ツール・インストーラー）。
    ''' </summary>
    Partial Public NotInheritable Class UiToolTipCatalog

        ''' <summary>
        ''' 全28のサブ画面・ダイアログ・付属ツールのツールチップ辞書をまとめて登録する。
        ''' </summary>
        Private Shared Sub PopulateSubForms(cat As Dictionary(Of String, Dictionary(Of String, String)))
            PopulateImportSortDialog(AddForm(cat, "ImportSortDialog"))
            PopulatePhotoThumbnailGalleryDialog(AddForm(cat, "PhotoThumbnailGalleryDialog"))
            PopulateSampleImageViewerDialog(AddForm(cat, "SampleImageViewerDialog"))
            PopulateStep3MonitorDialog(AddForm(cat, "Step3MonitorDialog"))
            PopulateStep4CompareDialog(AddForm(cat, "Step4CompareDialog"))
            PopulatePowerActionCountdownDialog(AddForm(cat, "PowerActionCountdownDialog"))
            PopulateArchiveMoveProgressDialog(AddForm(cat, "ArchiveMoveProgressDialog"))
            PopulateMegaProgressDialog(AddForm(cat, "MegaProgressDialog"))
            PopulateGoogleDriveProgressDialog(AddForm(cat, "GoogleDriveProgressDialog"))
            PopulatePhotoStatsForm(AddForm(cat, "PhotoStatsForm"))
            PopulatePhotoExifScanDialog(AddForm(cat, "PhotoExifScanDialog"))
            PopulatePicolinAssistDialog(AddForm(cat, "PicolinAssistDialog"))
            PopulateFolderRenameDialog(AddForm(cat, "FolderRenameDialog"))
            PopulateRelatedFoldersDialog(AddForm(cat, "RelatedFoldersDialog"))
            PopulateLedgerViewerForm(AddForm(cat, "LedgerViewerForm"))
            PopulateModelManagerForm(AddForm(cat, "ModelManagerForm"))
            PopulateCharacterLookupDialog(AddForm(cat, "CharacterLookupDialog"))
            PopulateXHistorySearchDialog(AddForm(cat, "XHistorySearchDialog"))
            PopulateFeatureSetupWizardDialog(AddForm(cat, "FeatureSetupWizardDialog"))
            PopulateFirstRunSetupDialog(AddForm(cat, "FirstRunSetupDialog"))
            PopulateHelpCenterForm(AddForm(cat, "HelpCenterForm"))
            PopulateLogViewerDialog(AddForm(cat, "LogViewerDialog"))
            PopulateAboutDialog(AddForm(cat, "AboutDialog"))
            PopulateErrorReportDialog(AddForm(cat, "ErrorReportDialog"))
            PopulateUninstallConfirmDialog(AddForm(cat, "UninstallConfirmDialog"))
            PopulateGigaFileUploadForm(AddForm(cat, "GigaFileUploadForm"))
            PopulateGigaFileFirstRunSetupDialog(AddForm(cat, "GigaFileFirstRunSetupDialog"))
            PopulateMainScannerForm(AddForm(cat, "MainScannerForm"))
            PopulateDecisionPromptDialog(AddForm(cat, "DecisionPromptDialog"))
            PopulateApplyPreviewDialog(AddForm(cat, "ApplyPreviewDialog"))
            PopulateInstallerWizardForm(AddForm(cat, "InstallerWizardForm"))
        End Sub

        ''' <summary>
        ''' ImportSortDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateImportSortDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnReload", "対象フォルダのファイル・フォルダ構造を再スキャンして最新状態へ更新します。", "未確定の割当予定がある場合は確認後に再読込します。")
            AddTip(d, "btnStagingUndo", "直前に行ったフォルダ割当・削除予定マークを1手元に戻します（Ctrl + Z）。", "まだ実際のファイル移動前なので何度でも安全にやり直せます。")
            AddTip(d, "btnRealFileUndo", "直前に「仕分け確定・一括実行」で移動した実ファイルを元の場所へ戻します。", "確定実行直後の取り消しに使えます。")
            AddTip(d, "btnExecuteMove", "割り当てた移動予定・削除予定（ごみ箱へ移動）を実際のファイルへ一括適用します。", "RAW 同名ファイルも自動でペア移動・削除されます。確定前までは元ファイルは動きません。")
            AddTip(d, "btnClose", "仕分け支援画面を閉じます（未確定の割当がある場合は確認します）。")
            AddTip(d, "btnAddSeqFolder", "選択中フォルダ配下へ次の連番サブフォルダ（01, 02...）を素早く追加します（N キー）。")
            AddTip(d, "btnAddNamedFolder", "選択中フォルダ配下へ任意の名前を付けた新しい仕分け先フォルダを作成します。")
            AddTip(d, "btnRenameFolder", "左ツリーで選択中の仕分け先フォルダ名を変更します（F2 キー）。")
            AddTip(d, "btnDeleteVirtualFolder", "左ツリーで選択中のフォルダを削除（ごみ箱へ移動）します。", "まだ確定前の仮想フォルダの場合は即座に取り消されます。")
            AddTip(d, "tvFolders", "仕分け先フォルダの階層ツリーです（クリックで表示切替、1〜9キーで高速割当に対応）。", "右クリックメニューから新規作成・改名・切り取り貼り付け・エクスプローラー表示も行えます。")
            AddTip(d, "btnGoUp", "現在表示しているフォルダの1つ上の親フォルダへ移動します。")
            AddTip(d, "chkShowOriginalView", "ON にすると、移動予定を割り当てた写真も元のフォルダ一覧へ予定バッジ付きで残して表示します。", "OFF にすると未割当の写真だけが残り、残り枚数を把握しやすくなります。")
            AddTip(d, "cmbThumbSize", "サムネイル一覧の表示サイズ（小 / 中 / 大 / 特大）を切り替えます。")
            AddTip(d, "btnCutSelected", "選択中の写真を移動元として切り取り状態にします（Ctrl + X）。", "次に移動先フォルダで「貼付 (Ctrl+V)」を押すと移動予定が割り当てられます。")
            AddTip(d, "btnPasteHere", "切り取り状態の写真を現在表示中のフォルダへ移動予定として割り当てます（Ctrl + V）。")
            AddTip(d, "btnRangeAssign", "先頭または開始位置から現在選択中の写真までをまとめて指定フォルダへ一括割当します。", "衣装やモデルごとに連続して撮影したカットを一気に仕分ける時に非常に便利です。")
            AddTip(d, "btnDeleteSelected", "選択中の写真に「削除予定」マークを付けます（Del キー）。", "確定実行時に Windows のごみ箱へ安全に移動されます（同名 RAW も連動）。")
            AddTip(d, "btnResetSelected", "選択中の写真の移動予定・削除予定マークを解除して元の場所へ戻します（0 / BackSpace）。")
            AddTip(d, "chkAutoAdvance", "ON にすると、数字キー（1〜9）で仕分け先を割り当てた直後に自動で次の写真へフォーカスが進みます。", "キーボードだけで連続仕分けする際の効率が上がります。")
            AddTip(d, "lvShots", "フォルダ内の撮影ショット一覧（JPEG＋同名RAWを1ショットとして表示）です。", "Space で拡大プレビュー、1〜9 でフォルダ割当、Del で削除予定マークを付けられます。")
            AddTip(d, "btnOpenLightbox", "選択中の写真を大きなライトボックス画面で拡大表示します（Space キー）。", "拡大画面からそのまま Del で削除予定マークを付けることもできます。")
            AddTip(d, "picPreview", "選択中ショットの拡大確認プレビューです（ダブルクリックでさらに拡大表示）。")
            AddTip(d, "txtPairedFiles", "選択中ショットに含まれる実ファイル一覧（JPEG および同名 RAW ファイル）と割当状態です。")
            AddTip(d, "mnuTreePaste", "切り取り中の写真をこのフォルダへ移動予定として貼り付けます（Ctrl + V）。")
            AddTip(d, "mnuTreeAddSeq", "このフォルダ配下へ次の連番サブフォルダを追加します（N）。")
            AddTip(d, "mnuTreeAddNamed", "このフォルダ配下へ任意の名前のサブフォルダを追加します。")
            AddTip(d, "mnuTreeRename", "このフォルダの名前を変更します（F2）。")
            AddTip(d, "mnuTreeDeleteVirtual", "このフォルダを削除（ごみ箱へ移動）します。")
            AddTip(d, "mnuTreeOpenExplorer", "このフォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "mnuShotMoveTo", "選択ショットの移動先フォルダをメニューから指定します。")
            AddTip(d, "mnuShotCut", "選択ショットを切り取り状態にします（Ctrl + X）。")
            AddTip(d, "mnuShotMarkDelete", "選択ショットに削除予定マークを付けます（確定時にごみ箱へ移動 / Del）。")
            AddTip(d, "mnuShotDeleteNow", "確定を待たず、選択ショット（ペアRAW含む）を今すぐごみ箱へ削除します（Shift + Del）。")
            AddTip(d, "mnuShotReset", "選択ショットの移動・削除予定を解除して元へ戻します（0 / BackSpace）。")
            AddTip(d, "mnuShotLightbox", "選択ショットを拡大プレビュー画面で開きます（Space）。")
            AddTip(d, "mnuShotRevealExplorer", "このショットの実ファイルをエクスプローラーで選択表示します。")
        End Sub

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePhotoThumbnailGalleryDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnSourceDev", "「現像後」フォルダ内の写真一覧へ表示を切り替えます。", "現像ワークフロー OFF 時は無効（配布モード時は非表示）になり、取込元のみを表示します。")
            AddTip(d, "btnSourceImport", "「取込元」フォルダ内の写真一覧へ表示を切り替えます。", "JPEG 等の通常画像が無い場合は RAW 内蔵プレビューを自動表示します。")
            AddTip(d, "cmbThumbSize", "タイル表示するサムネイルの大きさ（小・中・大・特大）を切り替えます。")
            AddTip(d, "btnRefresh", "現在表示中のフォルダを再スキャンしてサムネイル一覧を最新化します。")
            AddTip(d, "btnOpenFolder", "現在表示中の写真フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "btnClose", "写真サムネイル一覧を閉じます（Esc キーでも閉じられます）。")
            AddTip(d, "lvThumbs", "フォルダ内の写真サムネイル一覧です。", "ダブルクリックまたは Enter で大きな拡大プレビュー画面を開きます。")
            AddTip(d, "cmbFolderTarget", "同じ撮影日内の別フォルダへサムネイル一覧を直接切り替えます。", "複数フォルダの写真を連続で確認したい時に便利です。")
            AddTip(d, "btnPrevFolder", "同日内の前のフォルダへ切り替えます。")
            AddTip(d, "btnNextFolder", "同日内の次のフォルダへ切り替えます。")
        End Sub

        ''' <summary>
        ''' SampleImageViewerDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateSampleImageViewerDialog(d As Dictionary(Of String, String))
            AddTip(d, "picViewer", "拡大プレビュー表示領域です（← / → キーで前後移動、Esc キーで閉じます）。")
            AddTip(d, "btnPrev", "1つ前の写真へ切り替えます（← キー）。")
            AddTip(d, "btnNext", "1つ次の写真へ切り替えます（→ キー）。")
            AddTip(d, "btnOpenExternal", "表示中の写真ファイルを Windows の既定画像ビューア（フォト等）で開きます。")
            AddTip(d, "btnDeleteCurrent", "表示中の写真に「削除予定」マークを付けます（Del キー・仕分け支援から開いた時用）。", "確定実行時にごみ箱へ移動されます。")
            AddTip(d, "btnClose", "拡大プレビュー画面を閉じます（Esc キー）。")
        End Sub

        ''' <summary>
        ''' Step3MonitorDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateStep3MonitorDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnToggleMonitor", "現像出力フォルダのリアルタイム自動監視・振分の ON / OFF を切り替えます。", "ON の間は出力された JPEG を自動で該当被写体フォルダへ振り分けます。")
            AddTip(d, "btnRunOnce", "現在出力フォルダに溜まっている JPEG を今すぐ1回まとめて自動振分します。")
            AddTip(d, "chkOverwrite", "ON にすると振分先に同名ファイルが既に存在する場合でも新しいファイルで上書きします。", "再現像して差し替える場合は ON、誤上書きを防ぎたい場合は OFF にしてください。")
            AddTip(d, "chkAutoMoveOutput", "ON にすると、設定された固定現像出力先へ書き出されたファイルを自動でこの撮影日の現像後フォルダへ移動・連動振分します。")
            AddTip(d, "btnMoveOutputNow", "固定現像出力先フォルダにあるファイルを、今すぐこの撮影日の現像後フォルダへ一括移動します。")
            AddTip(d, "btnOpenOutput", "固定現像出力先フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "btnFilterAll", "振分済み・未振分・保留を含めた全ファイルの処理状況を表示します。")
            AddTip(d, "btnFilterUnsorted", "一致先が見つからず保留・未振分になっているファイルのみを絞り込み表示します。")
            AddTip(d, "btnFilterSorted", "正常に振分が完了したファイルのみを絞り込み表示します。")
            AddTip(d, "lvHold", "現像出力ファイルの振分ステータス一覧です（固定出力 → 現像後 → 振分先・保留理由を確認できます）。")
            AddTip(d, "txtLog", "Step 5 自動振分・完了監視の実行ログが時系列で表示されます。")
            AddTip(d, "btnClearHoldCache", "保留キャッシュをクリアし、保留中ファイルをもう一度振分判定し直せる状態にします。", "フォルダ構成を修正した後に押すと再振分されます。")
            AddTip(d, "btnOpenDev", "この撮影日の現像後フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "btnClose", "現像振分・監視画面を閉じます（監視中の場合は停止して終了します）。")
            AddTip(d, "cmbAfterExportAction", "Luminar のエクスポート完了を自動検知した後に実行するアクションを選択します。", "通知のみ・スリープ・シャットダウン・Discord リモート待機から選べます。")
            AddTip(d, "chkSendDiscordOnComplete", "ON にすると、エクスポート完了検知時に設定済みの Discord チャンネルへ完了通知を送信します。")
            AddTip(d, "chkAbortOnUnsorted", "ON にすると、未振分・保留ファイルが残っている場合は電源操作（スリープ／シャットダウン）を安全のため自動中止します。")
            AddTip(d, "btnCancelRemoteWait", "Discord からのリモート指示待機を今すぐ中止して通常状態へ戻します。")
        End Sub

        ''' <summary>
        ''' Step4CompareDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateStep4CompareDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnOpenImp", "比較元の「取込元」フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "btnOpenDev", "比較先の「現像後」フォルダを Windows エクスプローラーで開きます。")
            AddTip(d, "btnOpenBoth", "取込元と現像後の両方のフォルダを並べて確認できるよう同時にエクスプローラーで開きます。")
            AddTip(d, "btnRescan", "取込元と現像後フォルダを再スキャンし、重複・未現像の比較結果を最新化します。")
            AddTip(d, "tvCompare", "取込元と現像後のファイル比較ツリーです。", "削除してよい重複取込ファイルにチェックを入れて下の削除ボタンを実行します。")
            AddTip(d, "btnSelectAll", "削除候補として検出された重複取込ファイルすべてにチェックを入れます。")
            AddTip(d, "btnUnselectAll", "すべてのチェックを一括解除します。")
            AddTip(d, "btnDeleteChecked", "チェックを入れた重複取込ファイルを Windows のごみ箱へ安全に削除します。", "※現像後フォルダ側のファイルは削除されません。")
            AddTip(d, "btnClose", "現像比較・削除画面を閉じます。")
        End Sub

        ''' <summary>
        ''' PowerActionCountdownDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePowerActionCountdownDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnExecuteNow", "カウントダウン終了を待たず、指定された電源操作（スリープ／シャットダウン等）を今すぐ実行します。")
            AddTip(d, "btnCancel", "予定されている電源操作を中止してこの画面を閉じます（Esc キー）。")
        End Sub

        ''' <summary>
        ''' ArchiveMoveProgressDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateArchiveMoveProgressDialog(d As Dictionary(Of String, String))
            AddTip(d, "txtLog", "アーカイブ／段階移動のファイルコピー・検証・切替処理の進行ログです。", "エラーやスキップが発生した場合はここに詳細が記録されます。")
            AddTip(d, "btnCancelOrClose", "処理中は安全な区切りで移動を中止し、完了後はこの進捗画面を閉じます。")
        End Sub

        ''' <summary>
        ''' MegaProgressDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateMegaProgressDialog(d As Dictionary(Of String, String))
            AddTip(d, "txtLog", "MEGAcmd の実行コマンドと応答・診断ログが表示されます。", "リンク取得が失敗した際の詳細確認に利用できます。")
            AddTip(d, "btnCancelOp", "実行中の MEGA リンク取得を中止、または完了後にこの画面を閉じます。")
        End Sub

        ''' <summary>
        ''' GoogleDriveProgressDialog 画面の各コントロールに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateGoogleDriveProgressDialog(d As Dictionary(Of String, String))
            AddTip(d, "txtLog", "rclone link の実行コマンドと応答・診断ログが表示されます。", "リモート設定やパス対応に問題がある際の原因確認に利用できます。")
            AddTip(d, "btnCancelOp", "実行中の Google ドライブ共有リンク取得を中止、または完了後にこの画面を閉じます。")
        End Sub

        ''' <summary>
        ''' PhotoStatsForm 画面の各コントロールに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePhotoStatsForm(d As Dictionary(Of String, String))
            AddTip(d, "btnPhotoStatsBulkScan", "管理フォルダ・指定撮影日・任意フォルダの写真を ExifTool で一括スキャンし SQLite へ登録します。", "2回目以降は更新のないファイルを自動スキップして高速処理します。")
            AddTip(d, "btnPhotoStatsRefresh", "DB の最新登録件数・候補一覧・集計結果を再読み込みします。")
            AddTip(d, "btnPhotoStatsExportCsv", "現在表示中のタブ（分布表・クロス集計・写真明細）を UTF-8 BOM CSV 形式で出力します。")
            AddTip(d, "btnPhotoStatsClose", "撮影データ分析画面を閉じます。")
            AddTip(d, "dtpPhotoStatsFrom", "集計対象とする撮影日の開始日を指定します（チェックボックスで有効化）。")
            AddTip(d, "dtpPhotoStatsTo", "集計対象とする撮影日の終了日を指定します（チェックボックスで有効化）。")
            AddTip(d, "cmbPhotoStatsYear", "指定した撮影年で対象写真を絞り込みます。")
            AddTip(d, "cmbPhotoStatsCategory", "台帳（scene.txt / SQLite）の撮影区分で絞り込みます。")
            AddTip(d, "cmbPhotoStatsEvent", "台帳のイベント・スタジオ名で絞り込みます。")
            AddTip(d, "txtPhotoStatsModel", "被写体モデル名・キャラ名・X ID の部分一致で絞り込みます。")
            AddTip(d, "cmbPhotoStatsCamera", "使用カメラ機種で絞り込みます。")
            AddTip(d, "cmbPhotoStatsLens", "使用レンズ名で絞り込みます。")
            AddTip(d, "cmbPhotoStatsShootMode", "撮影モード（M / Av / Tv / P / Fv 等）で絞り込みます。")
            AddTip(d, "cmbPhotoStatsFlash", "ストロボの発光・非発光で絞り込みます。")
            AddTip(d, "cmbPhotoStatsDedupMode", "現像後・取込元・RAW で同一カットが存在する場合の集計単位を選択します。", "通常は「1カット1件 (現像後優先)」を推奨します。")
            AddTip(d, "txtPhotoStatsKeyword", "ファイル名・レンズ・WB・ピクチャースタイル等のキーワードで絞り込みます（Enter で更新）。")
            AddTip(d, "btnPhotoStatsApply", "現在の絞り込み条件でランキング＆分布・クロス集計・写真明細を再集計します。")
            AddTip(d, "btnPhotoStatsReset", "すべての絞り込み条件を初期状態へリセットします。")
            AddTip(d, "lstPhotoStatsDimensions", "ランキング＆分布表を表示したい集計軸（F値・SS・ISO・露出補正・測光・撮影モード・ドライブ・WB・WB補正・ピクチャースタイル・ストロボ等 全22軸）を選択します。")
            AddTip(d, "btnExportDistCsv", "現在表示中の項目別ランキング＆分布表を CSV 出力します。")
            AddTip(d, "cmbCrossRow", "クロス集計の行（縦軸）に使用する項目を選択します。")
            AddTip(d, "cmbCrossCol", "クロス集計の列（横軸）に使用する項目を選択します。")
            AddTip(d, "btnRunCrossTab", "選択した行軸 × 列軸でクロス集計表を更新します。")
            AddTip(d, "btnExportCrossCsv", "現在表示中のクロス集計表を CSV 出力します。")
            AddTip(d, "btnOpenSelectedPhotoFolder", "選択中の写真ファイルをエクスプローラーで選択表示します。")
            AddTip(d, "btnExportDetailCsv", "絞り込み結果の全写真明細（EXIF・Canon固有項目・台帳情報）を CSV 出力します。")
            AddTip(d, "txtPhotoStatsTagSearch", "右ペインに表示中の全 ExifTool タグ（raw_tags_json）をタグ名・値でリアルタイム絞り込みします。")
        End Sub

        ''' <summary>
        ''' PhotoExifScanDialog 画面の各コントロールに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePhotoExifScanDialog(d As Dictionary(Of String, String))
            AddTip(d, "rdoScanManagedAll", "設定済みの現像後・取込元・RAW の全管理フォルダをまとめてスキャンします。")
            AddTip(d, "rdoScanManagedPlusArchive", "通常の管理フォルダに加え、長期アーカイブフォルダ配下も一括スキャンします。")
            AddTip(d, "rdoScanSpecificDate", "指定した撮影日（YYYY_MM_DD）のフォルダだけを対象に素早くスキャンします。")
            AddTip(d, "txtScanSpecificDate", "スキャン対象の撮影日を YYYY_MM_DD 形式で入力します。")
            AddTip(d, "rdoScanCustomFolder", "管理ルート外の任意のフォルダを指定して EXIF スキャンします。")
            AddTip(d, "btnBrowseScanCustomFolder", "スキャン対象のフォルダを参照選択します。")
            AddTip(d, "chkScanIncludeImages", "JPG / PNG / WebP 等の画像ファイルをスキャン対象に含めます。")
            AddTip(d, "chkScanIncludeRaw", "CR3 / CR2 等の RAW ファイルをスキャン対象に含めます（Canon 固有タグの完全取得に推奨）。")
            AddTip(d, "chkScanForceRescan", "ON にすると、ファイルサイズ・更新日時が変わっていない既登録ファイルも強制的に ExifTool で再読み取りします。")
            AddTip(d, "btnStartPhotoExifScan", "指定した条件で ExifTool バッチスキャン＆SQLite 登録を開始します。")
            AddTip(d, "btnCancelPhotoExifScan", "実行中のスキャン処理を現在のバッチ完了後に安全中断します。")
            AddTip(d, "btnClosePhotoExifScan", "スキャンダイアログを閉じます。")
        End Sub

        ''' <summary>
        ''' PicolinAssistDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulatePicolinAssistDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnOpenBoth", "Picolin の Web ページ（https://picolin.jp/）と選択中フォルダを同時に開きます。", "そのままエクスプローラーから Picolin 画面へドラッグ＆ドロップして共有URLを発行できます。")
            AddTip(d, "btnOpenWebOnly", "Picolin の Web サイトのみを既定のブラウザで開きます。")
            AddTip(d, "btnOpenFolderOnly", "選択中の写真フォルダをエクスプローラーで選択状態表示します。")
            AddTip(d, "chkAutoCapture", "ON の間はクリップボードを監視し、Picolin の共有 URL をコピーした瞬間に自動で取り込んで保存します。", "複数フォルダがある場合は保存後に自動で次の未登録フォルダへ進みます。")
            AddTip(d, "lvTargets", "Picolin 共有 URL を登録・管理する対象フォルダ一覧です。", "クリックで対象フォルダを切り替え、登録状況・URL・期限を確認できます。")
            AddTip(d, "txtUrl", "選択中フォルダの Picolin 共有 URL です（手動貼り付け・編集も可能）。")
            AddTip(d, "btnPasteClip", "クリップボード内のテキストから Picolin URL・パスワード・保持期限を解析して入力欄へ取り込みます。")
            AddTip(d, "btnOpenUrl", "入力されている Picolin 共有 URL を既定のブラウザで開いて確認します。")
            AddTip(d, "txtPassword", "Picolin で設定したダウンロードパスワード（任意）を記録します。", "送付メッセージ作成時に自動で本文へ出力されます。")
            AddTip(d, "txtExpiry", "Picolin のダウンロード保持期限（例: 7日間 / 2026/05/01 まで）を記録します。")
            AddTip(d, "btnSaveRow", "入力した Picolin URL・パスワード・期限を写真情報.txt（ペア同期）と SQLite DB へ保存します。")
            AddTip(d, "btnCopyUrl", "入力されている Picolin 共有 URL をクリップボードへコピーします。")
            AddTip(d, "btnOpenComposer", "登録が完了したフォルダを対象に送付メッセージ作成画面へ進みます。")
            AddTip(d, "btnClose", "Picolin 連携画面を閉じます。")
        End Sub

        ''' <summary>
        ''' FolderRenameDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateFolderRenameDialog(d As Dictionary(Of String, String))
            AddTip(d, "cmbPattern", "フォルダ名自動生成の命名パターン（名前＋キャラ名 / 名前のみ / キャラ名のみ等）を選択します。", "切り替えると下の変更案プレビューへ反映されます。")
            AddTip(d, "cmbMultiPersonMode", "1フォルダに複数人が登録されている場合の命名方法（1人目のみ / 全員連結等）を選択します。")
            AddTip(d, "chkKeepNumberPrefix", "ON にすると元フォルダ名の先頭連番（例: 01_）を残したまま後ろへ名前／キャラ名を付与します。")
            AddTip(d, "chkUseEventNameForChild", "ON にすると、scene.txt でイベント名が設定されている子フォルダにはイベント名を優先適用します。")
            AddTip(d, "btnReapplyAll", "現在選択している命名ルールで全行の変更後フォルダ名案を再生成します。")
            AddTip(d, "btnSelectReady", "変更可能な行すべてに実行チェックを一括で入れます。")
            AddTip(d, "btnUnselectAll", "すべての行の実行チェックを一括解除します。")
            AddTip(d, "dgvPlans", "フォルダ名変更の事前プレビュー一覧です。", "「変更後フォルダ名」列のセルは直接ダブルクリックして任意の名称へ手修正できます。")
            AddTip(d, "colSelect", "チェックを入れたフォルダのみリネームを実行します。")
            AddTip(d, "colLevel", "対象フォルダの階層（子フォルダ / 孫フォルダ）を表示します。")
            AddTip(d, "colCurrentRel", "変更前の現在のフォルダ相対パスです。")
            AddTip(d, "colProposedLeaf", "変更後の新しいフォルダ名です（セルをクリックして個別に編集できます）。")
            AddTip(d, "colPersons", "フォルダに登録されているモデル名・キャラ名・イベント名の参照情報です。")
            AddTip(d, "colRoots", "連動して同時に改名されるルート（取込 / 現像後 / RAW）を表示します。")
            AddTip(d, "colStatus", "変更可否や重複エラー・同名スキップ等の事前チェック結果を表示します。")
            AddTip(d, "btnExecute", "チェックを入れたフォルダをすべての有効ルート・SQLite DB・Excel 台帳で連動リネームします。", "※実行前に全行の変更後名称をご確認ください。")
            AddTip(d, "btnCancel", "フォルダ名を変更せずにこの画面を閉じます。")
        End Sub

        ''' <summary>
        ''' RelatedFoldersDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateRelatedFoldersDialog(d As Dictionary(Of String, String))
            AddTip(d, "lvRelated", "同じ撮影日内で同一モデル名が登録されている関連フォルダの一覧です。", "ダブルクリックまたは選択して下のボタンで即座に編集対象を切り替えられます。")
            AddTip(d, "btnSwitch", "選択した関連フォルダへ被写体プロパティ編集画面を切り替えます。")
            AddTip(d, "btnClose", "関連フォルダ一覧を閉じます。")
        End Sub

        ''' <summary>
        ''' LedgerViewerForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateLedgerViewerForm(d As Dictionary(Of String, String))
            AddTip(d, "btnOpenModelManager", "モデル管理画面（名寄せ・旧名・別名・撮影履歴）を開きます。")
            AddTip(d, "btnUseDbMode", "別 Excel 参照モードから通常のローカル SQLite DB モードへ戻します。")
            AddTip(d, "btnSelectExcel", "任意の Excel 台帳ファイル (.xlsx) を選択して閲覧専用で読み込みます。")
            AddTip(d, "btnReload", "台帳データを最新状態へ再読込します（F5 キー）。")
            AddTip(d, "btnOpenExcelExternal", "Excel 管理台帳の安全な閲覧用コピーを Excel で開きます（原本ロックを回避）。")
            AddTip(d, "txtSearch", "モデル名・キャラ名・イベント名・Xアカウント・メモ・パスなど全項目を横断検索します。", "スペース区切りで複数キーワードによる絞り込みもできます。")
            AddTip(d, "cmbYear", "撮影年で台帳一覧を絞り込みます。")
            AddTip(d, "cmbCategory", "撮影区分（イベント / スタジオ / 併せ等）で台帳一覧を絞り込みます。")
            AddTip(d, "cmbSent", "データ送付状況（すべて / 送付済み / 未送付）で絞り込みます。")
            AddTip(d, "cmbLinkFilter", "配布リンク（MEGA / ギガファイル便 / Picolin 等）の有無で絞り込みます。")
            AddTip(d, "btnClearFilter", "検索キーワード・年・区分・送付状況・日付範囲のフィルタ条件をすべて初期状態へ戻します。")
            AddTip(d, "dtpDateFrom", "絞り込み対象とする撮影日の開始日を指定します（チェック ON で有効）。")
            AddTip(d, "dtpDateTo", "絞り込み対象とする撮影日の終了日を指定します（チェック ON で有効）。")
            AddTip(d, "btnExpandAll", "一覧の撮影日ノードをすべて展開して子フォルダ・全人物を表示します。")
            AddTip(d, "btnCollapseAll", "一覧の撮影日ノードをすべて折りたたんで日付単位で見やすくします。")
            AddTip(d, "dgvLedger", "撮影日・フォルダ・被写体の階層ツリー台帳です。", "選択すると下部に全23項目（Picolinリンク含む）の詳細を表示し、右クリックや下部ボタンから各フォルダ・URLを起動できます。")
            AddTip(d, "btnOpenDev", "選択行の「現像後」フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnOpenImport", "選択行の「取込元」フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnOpenRaw", "選択行の「RAW」フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnOpenX", "選択行の被写体 X プロフィールをブラウザで開きます。")
            AddTip(d, "btnCopyX", "選択行の X アカウント／URL をクリップボードへコピーします。")
            AddTip(d, "btnOpenMega", "選択行の MEGA 共有リンクをブラウザで開きます。")
            AddTip(d, "btnCopyMega", "選択行の MEGA 共有リンクをクリップボードへコピーします。")
            AddTip(d, "btnOpenGiga", "選択行のギガファイル便リンクをブラウザで開きます。")
            AddTip(d, "btnCopyGiga", "選択行のギガファイル便リンクをクリップボードへコピーします。")
            AddTip(d, "btnOpenPicolin", "選択行の Picolin 共有リンクをブラウザで開きます。")
            AddTip(d, "btnCopyPicolin", "選択行の Picolin 共有リンクをクリップボードへコピーします。")
            AddTip(d, "btnLaunchEditor", "選択行のフォルダを被写体プロパティ編集画面で開きます。")
            AddTip(d, "btnLaunchComposer", "選択行のフォルダを送付メッセージ作成画面で開きます。")
            AddTip(d, "btnLaunchWorkflow", "選択行の撮影日を日次ワークフロー画面で開きます。")
            AddTip(d, "btnCopyCell", "現在選択しているセルのテキストをクリップボードへコピーします。")
            AddTip(d, "btnCopyRow", "選択行の全23項目（Picolinリンク含む）をタブ区切り（TSV）でコピーします（Excel 等へそのまま貼り付け可）。")
            AddTip(d, "btnCopyFiltered", "現在絞り込み表示中の全行をタブ区切り（TSV）でまとめてコピーします。")
            AddTip(d, "dgvDetailLeft", "選択行の詳細プロパティ（前半項目：撮影情報・被写体・MEGA/ギガファイル便リンク等）です。")
            AddTip(d, "dgvDetailRight", "選択行の詳細プロパティ（後半項目：Picolinリンク・フォルダパス・更新日時等）です。")
        End Sub

        ''' <summary>
        ''' ModelManagerForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateModelManagerForm(d As Dictionary(Of String, String))
            AddTip(d, "tpProfile", "【プロフィール・名寄せタブ】", "選択モデルの代表名・現行Xアカウント・メモの編集と、旧名・別名義の登録管理を行います。")
            AddTip(d, "tpHistory", "【過去撮影・衣装履歴タブ】", "このモデルを過去に撮影した日付・イベント・衣装／キャラ・フォルダ一覧を時系列で確認できます。")
            AddTip(d, "tpDeliveryLogs", "【送付履歴ログタブ】", "このモデルへ過去に送付した日時・配布サービス・URL の履歴を確認できます。")
            AddTip(d, "btnNewModel", "新しいモデル（被写体）マスタを新規登録します。")
            AddTip(d, "btnMergeModels", "重複して登録された複数モデルを1つへ名寄せ統合します。", "過去の撮影履歴・別名義・送付ログも統合先へ安全に集約されます。")
            AddTip(d, "btnReload", "モデル一覧と撮影・送付履歴を SQLite DB から再読込します（F5 キー）。")
            AddTip(d, "txtSearch", "モデル名・旧名・別名・Xアカウント・メモからモデル一覧をリアルタイム検索します。")
            AddTip(d, "btnClearSearch", "検索キーワードをクリアして全モデルを表示します。")
            AddTip(d, "dgvModels", "登録されているモデルマスタの一覧です（選択すると右側にプロフィール・履歴が表示されます）。")
            AddTip(d, "txtEditName", "このモデルの現在の代表名（ハンドルネーム）を入力します。")
            AddTip(d, "txtEditX", "このモデルの現在の X アカウント（@ID）を入力します。")
            AddTip(d, "btnOpenModelX", "入力されている X アカウントのプロフィールをブラウザで開いて確認します。")
            AddTip(d, "txtEditNotes", "このモデルに関する個人メモ・撮影時の傾向・連絡事項などを記録します。")
            AddTip(d, "chkAutoRecordAlias", "ON にすると代表名や X アカウントを変更して保存した際、変更前の情報を自動で「別名義」履歴へ残します。", "過去のフォルダ検索や名寄せ精度を保つため通常は ON を推奨します。")
            AddTip(d, "btnSaveProfile", "編集したプロフィール情報を SQLite DB へ保存します。")
            AddTip(d, "txtAliasName", "追加する旧名・別活動名・表記ゆれ名を入力します。")
            AddTip(d, "txtAliasX", "追加する旧 X アカウント（サブ垢・変更前 ID）を入力します。")
            AddTip(d, "btnAddAlias", "入力した旧名／旧 X アカウントをこのモデルの別名義として追加登録します。")
            AddTip(d, "btnDeleteAlias", "一覧で選択中の別名義エントリを削除します。")
            AddTip(d, "dgvAliases", "このモデルに紐付けられた旧名・別名・旧 X アカウントの一覧です。")
            AddTip(d, "btnHistOpenDev", "選択中の過去撮影履歴の現像後フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnHistOpenImport", "選択中の過去撮影履歴の取込元フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnHistLaunchEditor", "選択中の過去撮影フォルダを被写体プロパティ編集画面で開きます。")
            AddTip(d, "btnHistLaunchComposer", "選択中の過去撮影フォルダを送付メッセージ作成画面で開きます。")
            AddTip(d, "dgvHistory", "このモデルの過去撮影日・イベント・キャラ／衣装の一覧です。")
            AddTip(d, "btnLogCopyUrl", "選択中の送付履歴に記録された共有 URL をクリップボードへコピーします。")
            AddTip(d, "btnLogOpenUrl", "選択中の送付履歴に記録された共有 URL をブラウザで開きます。")
            AddTip(d, "dgvDeliveryLogs", "このモデルへのデータ送付履歴一覧（送付日時・サービス・URL）です。")
        End Sub

        ''' <summary>
        ''' CharacterLookupDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateCharacterLookupDialog(d As Dictionary(Of String, String))
            AddTip(d, "lstImages", "AI キャラ検索の対象として選択できるフォルダ内の写真一覧です。", "衣装や小物が分かりやすいカットを選ぶと候補精度が上がります。")
            AddTip(d, "picPreview", "選択写真のプレビューです。顔の部分をマウスでドラッグしてマスクを掛けてから AI 検索を実行します。", "※被写体保護のため、顔マスクを1箇所以上設定することが必須です。")
            AddTip(d, "rdoMaskBlack", "ドラッグ範囲を完全な黒塗りで隠すマスク方式を選択します。")
            AddTip(d, "rdoMaskMosaic", "ドラッグ範囲へ強いモザイクを掛けるマスク方式を選択します。")
            AddTip(d, "btnUndoMask", "直前に描いた顔マスクを1つ元に戻します。")
            AddTip(d, "btnClearMasks", "この写真に設定した顔マスクをすべて解除して描き直します。")
            AddTip(d, "chkPaidTier", "Gemini API の有料枠（学習不使用ポリシー適用アカウント）であることを確認したチェックです。", "プライバシー保護のため ON の場合のみ AI 検索を実行できます。")
            AddTip(d, "btnAnalyze", "顔マスク＋縮小＋Exif 除去を適用した保護画像で Gemini AI へ問い合わせ、キャラ名・作品名候補を取得します。")
            AddTip(d, "lvCandidates", "AI が提案したキャラクター名・作品名・信頼度の候補一覧です（クリックして選択）。")
            AddTip(d, "cmbFormat", "衣装／キャラ欄へ反映する際の出力書式（キャラ名(作品名) / キャラ名のみ / 作品名/キャラ名）を選択します。")
            AddTip(d, "btnApply", "選択した候補を指定書式で被写体プロパティの「衣装／キャラ」欄へ反映して閉じます。")
            AddTip(d, "btnCancel", "候補を反映せずに AI キャラ名検索画面を閉じます。")
        End Sub

        ''' <summary>
        ''' XHistorySearchDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateXHistorySearchDialog(d As Dictionary(Of String, String))
            AddTip(d, "txtQuery", "名前・Xアカウント・キャラ名・イベント名の一部を入力して過去履歴を絞り込みます。")
            AddTip(d, "chkSameDate", "ON にすると、同じ撮影日に登録された履歴のみへ絞り込みます。")
            AddTip(d, "lvHistory", "過去の X アカウント登録履歴一覧です（ダブルクリックでも即座に反映できます）。")
            AddTip(d, "btnSelect", "選択中の履歴からモデル名・Xアカウントを被写体プロパティへ反映します。")
            AddTip(d, "btnCancel", "反映せずに履歴検索画面を閉じます。")
        End Sub

        ''' <summary>
        ''' FeatureSetupWizardDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateFeatureSetupWizardDialog(d As Dictionary(Of String, String))
            AddTip(d, "radPresetJpegOnly", "JPEG のみでシンプルに写真管理・送付を行いたい方向けのプリセットです（RAW・現像・アーカイブすべて OFF）。")
            AddTip(d, "radPresetRawDev", "RAW 撮影＋現像は行うが、外付け HDD 等への長期アーカイブ仕分けは使わない方向けのプリセットです。")
            AddTip(d, "radPresetFull", "RAW 管理・現像ワークフロー・長期アーカイブのすべての機能を有効にする標準フル構成です。")
            AddTip(d, "radPresetCustom", "下の3つのチェックボックスで必要な機能だけを自由に組み合わせるカスタム構成です。")
            AddTip(d, "chkEnableRaw", "RAW データの分離保存・RAW フォルダ管理・仕分け時の RAW 連動を有効にします。", "JPEG のみ運用の方は OFF にすると関連ボタンが無効化されスッキリ使えます。")
            AddTip(d, "chkEnableDevelop", "現像後フォルダへの振分・比較削除を有効にします。", "OFF にすると取込フォルダをそのまま管理・送付・サムネイル・台帳の主対象として扱います。")
            AddTip(d, "chkEnableArchive", "長期アーカイブ段階・年\期フォルダへの自動退避機能を有効にします。", "アーカイブ運用をしない場合は OFF にしてください。")
            AddTip(d, "txtPhotographerName", "ご自身の撮影者名・ハンドルネーム（任意）を入力します。", "送付メッセージ定型文の {撮影者名} に自動差し込みされます。")
            AddTip(d, "txtBaseFolder", "写真や台帳をまとめて管理したい基準フォルダ（例: D:\Photos）を指定します。", "右の「有効フォルダを自動セット」を押すと、有効な機能に必要なサブフォルダパスを一括提案します。")
            AddTip(d, "btnAutoSuggest", "上の基準フォルダ配下に「取込写真」「RAW」「現像後」「アーカイブ」「写真管理一覧.xlsx」等のパスを自動入力します。", "※既に入力済みのパスがある環境では確認のうえ反映します。")
            AddTip(d, "txtImportRoot1", "カメラから取り込んだ写真を入れる「取込写真フォルダ」のパスです（必須）。")
            AddTip(d, "txtRawSaveRoot", "RAW データの保存先フォルダです（RAW管理 ON の時のみ使用）。")
            AddTip(d, "txtDevelopedRoot", "現像済み写真の保存先フォルダです（現像機能 ON の時のみ使用）。")
            AddTip(d, "txtImportArchiveRoot", "長期アーカイブ退避先フォルダです（アーカイブ機能 ON の時のみ使用）。")
            AddTip(d, "txtExcelPath", "自動更新される Excel 管理台帳（写真管理一覧.xlsx）の保存先ファイルパスです。")
            AddTip(d, "btnStart", "選択した機能構成とフォルダ設定を settings.ini へ保存して PhotoTools を開始します。", "設定は後からいつでも設定画面「機能ON/OFF・モード」タブで変更できます。")
            AddTip(d, "btnSkip", "現在の設定のままウィザードを閉じてアプリを起動します（後から設定画面で変更可能）。")
        End Sub

        ''' <summary>
        ''' FirstRunSetupDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateFirstRunSetupDialog(d As Dictionary(Of String, String))
            AddTip(d, "chkContextMenu", "フォルダの右クリックメニューへ「被写体プロパティ」を登録します（管理者権限不要）。")
            AddTip(d, "chkSendTo", "エクスプローラーの「送る (SendTo)」へギガファイル便アップローダーを登録します。")
            AddTip(d, "chkGigaFileContextMenu", "フォルダおよびファイルの右クリックメニューへ「ギガファイル便で送る」を登録します。")
            AddTip(d, "chkGigaFileShortcuts", "ギガファイル便アップローダーのデスクトップ＆スタートメニューショートカットを作成します。")
            AddTip(d, "chkProtocol", "Excel 台帳のハイパーリンクから PhotoTools を起動するための phototools:// プロトコルを登録します。")
            AddTip(d, "chkWindowsStartup", "Windows 起動時にトレイ常駐で自動起動するよう登録します（設定やトレイからいつでも OFF 可能）。")
            AddTip(d, "btnApply", "チェックした Windows OS 連携項目を一括登録して PhotoTools を起動します。")
            AddTip(d, "btnSkip", "OS 連携の登録をスキップして起動します（後から設定画面で個別に登録できます）。")
        End Sub

        ''' <summary>
        ''' HelpCenterForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateHelpCenterForm(d As Dictionary(Of String, String))
            AddTip(d, "_tpQuick", "【簡易ヘルプタブ】", "各画面の要点・最短手順・よくある操作をコンパクトに確認できます。")
            AddTip(d, "_tpDetail", "【詳細マニュアルタブ】", "仕様の背景・詳細な設定項目・注意点まで網羅した完全説明書を表示します。")
            AddTip(d, "txtSearch", "ヘルプ全文からキーワード検索して左のトピック一覧を絞り込みます。", "知りたい機能名やエラー語句を入力してください。")
            AddTip(d, "btnClearSearch", "検索ボックスをクリアして全ヘルプトピックを表示します。")
            AddTip(d, "lstTopics", "ヘルプのトピック一覧です。クリックすると右側に該当ページを表示します。")
            AddTip(d, "rtbQuick", "選択トピックの簡易ヘルプ本文です（文字選択・Ctrl+C コピー可能）。")
            AddTip(d, "rtbDetail", "選択トピックの詳細マニュアル本文です（文字選択・Ctrl+C コピー可能）。")
            AddTip(d, "btnToggleMode", "「簡易ヘルプ」と「詳細マニュアル」タブをワンクリックで切り替えます。")
            AddTip(d, "btnOpenHtml", "全トピックをまとめた完全マニュアルを HTML 形式で生成し、ブラウザで開きます。", "ブラウザの印刷機能や PDF 保存にも利用できます。")
            AddTip(d, "btnClose", "ヘルプセンターを閉じます（Esc キーでも閉じられます）。")
        End Sub

        ''' <summary>
        ''' LogViewerDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateLogViewerDialog(d As Dictionary(Of String, String))
            AddTip(d, "btnTodayError", "本日発生したエラーログファイルへ素早く切り替えます。")
            AddTip(d, "btnLatestDebug", "直近の例外・エラーダンプファイルを表示します（不具合報告時に役立ちます）。")
            AddTip(d, "btnTodayProcess", "本日の通常動作ログファイルへ切り替えます。")
            AddTip(d, "cmbLogFiles", "過去のログファイル一覧から閲覧するファイルを選択します。")
            AddTip(d, "cmbLevel", "表示するログレベル（すべて / INFO / WARN / ERROR 等）で絞り込みます。")
            AddTip(d, "txtKeyword", "指定したキーワードを含むログ行のみをリアルタイムに絞り込みます。")
            AddTip(d, "btnRefresh", "ログファイルを最新状態へ再読込します。")
            AddTip(d, "txtLogContent", "選択中のログ内容です（選択してコピー可能）。")
            AddTip(d, "btnCopyLog", "現在表示中のログ全文をクリップボードへコピーします。")
            AddTip(d, "btnOpenLogFolder", "ログファイルが保存されている logs フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnClose", "ログビューアを閉じます。")
        End Sub

        ''' <summary>
        ''' AboutDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateAboutDialog(d As Dictionary(Of String, String))
            AddTip(d, "lnkContact", "制作者・サポート連絡先のリンクを開きます。")
            AddTip(d, "btnCopyHandle", "連絡先アカウント／ハンドル名をクリップボードへコピーします。")
            AddTip(d, "txtRepo", "更新確認先となる GitHub リポジトリ（例: owner/repo）を指定します。")
            AddTip(d, "btnSaveRepo", "入力した GitHub リポジトリ設定を保存します。")
            AddTip(d, "lnkReleasePage", "GitHub のリリース一覧ページをブラウザで開きます。")
            AddTip(d, "txtReleaseNotes", "最新バージョンのリリースノート・変更点が表示されます。")
            AddTip(d, "txtLicenseInfo", "無償配布に関する免責事項、個人情報・APIキーの保護方針、および使用しているオープンソースライブラリ（MIT / Apache 2.0 等）のライセンス表記です。", "スクロールして全文を確認できます。")
            AddTip(d, "btnCheckUpdate", "GitHub Releases へ問い合わせて新しいバージョンが公開されているか確認します。")
            AddTip(d, "btnApplyUpdate", "検出された最新バージョンのインストーラーをダウンロードしてアップデートを開始します。")
            AddTip(d, "btnHelp", "ヘルプセンターを開きます。")
            AddTip(d, "btnCopyInfo", "バージョン番号・実行環境などの診断情報をクリップボードへコピーします。")
            AddTip(d, "btnClose", "バージョン情報画面を閉じます。")
        End Sub

        ''' <summary>
        ''' ErrorReportDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateErrorReportDialog(d As Dictionary(Of String, String))
            AddTip(d, "txtDetails", "発生したエラーの詳細メッセージとスタックトレースです。")
            AddTip(d, "btnCopy", "エラー詳細全文をクリップボードへコピーします（お問い合わせ時の貼り付けに便利です）。")
            AddTip(d, "btnOpenLogDir", "エラーダンプ・動作ログが保存されている logs フォルダをエクスプローラーで開きます。")
            AddTip(d, "btnClose", "エラー報告ダイアログを閉じます。")
        End Sub

        ''' <summary>
        ''' UninstallConfirmDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateUninstallConfirmDialog(d As Dictionary(Of String, String))
            AddTip(d, "chkRemoveUserData", "ON にするとアプリ本体の削除に合わせて設定・履歴フォルダも削除します。", "※写真データ本体や D:\PhotoTools 配下の既存データフォルダは削除されません。")
            AddTip(d, "btnUninstall", "OS 連携解除・ショートカット削除・プログラムファイルのアンインストールを実行します。")
            AddTip(d, "btnCancel", "アンインストールを中止して閉じます。")
        End Sub

        ''' <summary>
        ''' GigaFileUploadForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateGigaFileUploadForm(d As Dictionary(Of String, String))
            AddTip(d, "btnOsSetup", "ギガファイル便アップローダーの OS 連携（送る・右クリックメニュー）設定画面を開きます。")
            AddTip(d, "lstTargets", "アップロード対象のフォルダ・ファイル一覧です（エクスプローラーからのドラッグ＆ドロップ追加にも対応）。")
            AddTip(d, "btnAddFolder", "アップロードするフォルダを選択してリストへ追加します。")
            AddTip(d, "btnAddFile", "アップロードする個別ファイルを選択してリストへ追加します。")
            AddTip(d, "btnClearTargets", "アップロード対象リストをすべてクリアします。")
            AddTip(d, "txtZipName", "作成する ZIP ファイルの名前を指定します（空欄時は対象フォルダ名等から自動命名）。")
            AddTip(d, "cmbRetention", "ギガファイル便でのファイル保持期間（3日〜100日）を選択します。")
            AddTip(d, "txtPassword", "ダウンロード時に要求する任意のパスワード（任意・空欄時はパスワードなし）を指定します。")
            AddTip(d, "chkBatchSubFolders", "ON にすると、親フォルダ配下の子フォルダごとに個別 ZIP を作成して連続アップロードします。", "1日分の複数被写体フォルダをまとめて送りたい時に便利です。")
            AddTip(d, "chkAutoRecord", "ON にすると、アップロード完了後に発行された URL・パスワード・保持期限を写真情報.txt と台帳へ自動記録します。")
            AddTip(d, "chkMarkSent", "ON にすると、アップロード完了時点で対象フォルダを「送付済み」へ自動更新します。", "DM 送付後に送付済みにしたい場合は OFF にしてください。")
            AddTip(d, "btnUpload", "対象を ZIP 圧縮してギガファイル便へアップロードを開始します。")
            AddTip(d, "btnCancel", "現在実行中の圧縮・アップロード処理を安全に中止します。")
            AddTip(d, "txtResultUrl", "アップロード完了後に発行されたダウンロード URL が表示されます。")
            AddTip(d, "btnCopyUrl", "発行されたダウンロード URL をクリップボードへコピーします。")
            AddTip(d, "btnOpenBrowser", "発行されたダウンロード URL をブラウザで開いて動作確認します。")
            AddTip(d, "txtDeleteKey", "アップロードしたファイルを期限前に削除するための削除キーが表示されます。")
            AddTip(d, "btnCopyDeleteKey", "表示されている削除キーをクリップボードへコピーします。")
            AddTip(d, "btnOpenMessageComposer", "アップロードしたフォルダと発行 URL・パスワード・期限を引き継いで送付メッセージ作成画面を開きます。")
            AddTip(d, "txtLog", "ZIP 圧縮・アップロード進捗・発行結果のログが表示されます。")
        End Sub

        ''' <summary>
        ''' GigaFileFirstRunSetupDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateGigaFileFirstRunSetupDialog(d As Dictionary(Of String, String))
            AddTip(d, "chkSendTo", "エクスプローラーの「送る (SendTo)」へギガファイル便アップローダーを登録します。")
            AddTip(d, "chkContextMenu", "フォルダ／ファイルの右クリックメニューへ「ギガファイル便で送る」を登録します。")
            AddTip(d, "btnUnregisterAll", "ギガファイル便アップローダー単体の OS 連携登録をすべて解除します。")
            AddTip(d, "btnApply", "チェック内容に従って OS 連携を登録・更新します。")
            AddTip(d, "btnClose", "OS 連携設定画面を閉じます。")
        End Sub

        ''' <summary>
        ''' MainScannerForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateMainScannerForm(d As Dictionary(Of String, String))
            AddTip(d, "tpFolders", "【① フォルダ別候補タブ】", "過去フォルダごとに発掘された X アカウント・モデル名候補の一覧を確認します。")
            AddTip(d, "tpNonPhotos", "【② 非写真ファイル全件タブ】", "フォルダ内から見つかったテキスト・メモ・ショートカット等の非写真ファイルを一覧表示します。")
            AddTip(d, "tpImages", "【③ 候補画像・読取不可タブ】", "名刺・スマホ画面・スケッチブック・QR コード等の候補画像や OCR 読取不可画像を確認・再OCR します。")
            AddTip(d, "tpDecisions", "【④ 要判断キュータブ】", "既存 DB と競合している項目や複数候補があり人の確認が必要なフォルダを一覧表示します。")
            AddTip(d, "btnStartScan", "チェックしたルートフォルダを走査し、過去データから X アカウント・モデル名候補を発掘します。")
            AddTip(d, "btnCancelWork", "実行中のスキャンまたはオンライン名前取得処理を安全に中断します。")
            AddTip(d, "btnFetchAllOnlineNames", "発掘された X アカウント一覧に対して、X の表示名をオンラインで一括取得・補完します。")
            AddTip(d, "btnOpenDecisionWizard", "確認・判断が必要なフォルダを1件ずつプレビュー付きでサクサク振り分ける対話ウィザードを開きます。")
            AddTip(d, "btnOpenApplyDialog", "確定した候補を SQLite DB・写真情報.txt へ安全に一括反映するプレビュー確認画面を開きます。")
            AddTip(d, "btnExportCsv", "スキャン結果・候補一覧を CSV ファイルへ出力します。")
            AddTip(d, "btnSaveSession", "現在のスキャン結果・除外学習・判断途中状態を作業セッションとして保存します。", "次回起動時に続きから再開できます。")
            AddTip(d, "chkRootImp1", "取込後1ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootImp2", "取込後2（作業用）ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootImpArc", "取込後アーカイブ（長期保管）ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootDev", "現像後ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootDevArc", "現像後アーカイブルートをスキャン対象に含めます。")
            AddTip(d, "chkRootRaw1", "RAW1 ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootRaw2", "RAW2（作業用）ルートをスキャン対象に含めます。")
            AddTip(d, "chkRootRawArc", "RAW アーカイブルートをスキャン対象に含めます。")
            AddTip(d, "cboScanDepth", "サブフォルダを何階層目まで探索するか（スキャン深度）を指定します。")
            AddTip(d, "nudSensitivity", "名刺・スマホ・QR 等の候補画像抽出感度を指定します（数値が高いほど広く拾います）。")
            AddTip(d, "txtDateFrom", "スキャン対象とする撮影日の開始日（例: 2023-01-01・空欄時は制限なし）を指定します。")
            AddTip(d, "txtDateTo", "スキャン対象とする撮影日の終了日（例: 2025-12-31・空欄時は制限なし）を指定します。")
            AddTip(d, "chkOnlyMissingDb", "ON にすると、まだ SQLite DB に X アカウント等が未登録のフォルダのみを効率よくスキャンします。")
            AddTip(d, "chkOnlyUnresolved", "ON にすると、前回のスキャンで未解決だったフォルダのみを再試行します。")
            AddTip(d, "chkScanImages", "ON にすると写真内の名刺・スマホ画面・スケッチブック・QR コードも OCR / QR 解析します。")
            AddTip(d, "chkAutoFetchOnline", "ON にするとスキャン完了後に X アカウントの表示名を自動でオンライン取得します。")
            AddTip(d, "chkIncludePhotoInfo", "ON にすると既存の 写真情報.txt も非写真ファイル一覧タブへ含めて表示します。")
            AddTip(d, "txtSearch", "表示中タブの一覧をフォルダ名・アカウント・ファイル名でリアルタイム検索します。")
            AddTip(d, "btnClearSearch", "検索条件をクリアして全件表示へ戻します。")
            AddTip(d, "chkOnlyUnreadableImages", "ON にすると OCR で文字を読み取れなかった画像のみへ絞り込みます。")
            AddTip(d, "cboBatchReOcrPreset", "読取不可画像をまとめて再解析する際の画像補正プリセット（回転・コントラスト強調等）を選択します。")
            AddTip(d, "btnBatchReOcrUnreadable", "読取不可と判定された画像に対し、選択した補正プリセットで一括再 OCR を実行します。")
            AddTip(d, "picInspector", "選択した候補画像の確認プレビューです（下の回転・反転ボタンで見やすく調整できます）。")
            AddTip(d, "btnRotLeft", "プレビュー画像を左へ 90° 回転します（横向き名刺やスマホ画面の確認・再OCR に有効）。")
            AddTip(d, "btnRotRight", "プレビュー画像を右へ 90° 回転します。")
            AddTip(d, "chkInvertPreview", "白黒反転・コントラスト強調表示に切り替えて暗い画面の ID を読みやすくします。")
            AddTip(d, "btnOpenSelFile", "選択中の候補元ファイルを既定アプリで開いて確認します。")
            AddTip(d, "btnOpenSelFolder", "選択中の対象フォルダをエクスプローラーで開きます。")
            AddTip(d, "cboSingleOcrPreset", "選択中の1枚の画像へ適用する再 OCR 補正プリセットを選択します。")
            AddTip(d, "btnRunSingleReOcr", "選択中の画像に対し、指定した補正プリセット・回転状態で再 OCR 解析を実行します。")
            AddTip(d, "btnExcludeSelected", "選択項目を無関係ファイルとして除外学習リストへ登録し、次回以降候補に出ないようにします。")
            AddTip(d, "txtInspectorDetail", "選択項目から抽出されたテキスト・OCR結果・ファイル詳細情報が表示されます。")
            AddTip(d, "txtEditHandle", "このフォルダへ確定登録する X アカウント（@ID）を編集・入力します。")
            AddTip(d, "btnSingleOnlineName", "入力された X アカウントの表示名をオンライン取得して名前欄へ補完します。")
            AddTip(d, "txtEditName", "このフォルダへ確定登録するモデル名を入力します。")
            AddTip(d, "btnAssignToFolder", "入力した X アカウント・モデル名をこのフォルダの確定候補として登録します。")
            AddTip(d, "btnOpenXProfile", "入力中の X アカウントのプロフィールページをブラウザで開いて本人確認します。")
            AddTip(d, "btnIgnoreHandle", "入力中の誤検出 ID（公式アカウント・ノイズ文字列等）を除外学習リストへ登録します。")
            AddTip(d, "txtMainLog", "過去アカウント発掘ツールのスキャン・解析・反映ログが表示されます。")
        End Sub

        ''' <summary>
        ''' DecisionPromptDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateDecisionPromptDialog(d As Dictionary(Of String, String))
            AddTip(d, "clbCandidates", "このフォルダから検出された X アカウント候補一覧です。正しい候補にチェックを入れて確定します。")
            AddTip(d, "txtManualHandle", "自動候補に無い正しい X アカウント（@ID）を手動入力します。")
            AddTip(d, "txtManualName", "手動入力したアカウントに対応するモデル名を入力します。")
            AddTip(d, "btnFetchOnlineName", "手動入力した X アカウントからオンラインで表示名を取得して補完します。")
            AddTip(d, "btnAddManualCand", "手動入力したアカウント・名前を上の候補リストへ追加（または更新）します。")
            AddTip(d, "btnOpenFolder", "対象フォルダをエクスプローラーで開いて中身を確認します。")
            AddTip(d, "btnOpenSourceFile", "候補抽出元の画像・テキストファイルを既定アプリで大きく開きます。")
            AddTip(d, "btnOpenXBrowser", "選択中候補の X プロフィールをブラウザで開いて本人確認します。")
            AddTip(d, "picPreview", "候補抽出元画像のプレビュー表示です。")
            AddTip(d, "txtSnippet", "候補抽出元のテキスト抜粋・OCR 認識テキスト・既存 DB 情報が表示されます。")
            AddTip(d, "btnMergeApprove", "チェックした候補を既存情報へ追記する形で確定し、次の要判断フォルダへ進みます。")
            AddTip(d, "btnOverwriteApprove", "既存の DB 登録内容を、チェックした候補で上書き確定して次へ進みます。")
            AddTip(d, "btnAliasApprove", "検出されたアカウントを既存モデルの旧 ID・別名義として紐付け確定します。")
            AddTip(d, "btnKeepExisting", "既存の DB 登録内容を維持し、今回の候補は適用せずに次へ進みます。")
            AddTip(d, "btnExcludeItem", "この候補を誤検出・無関係として除外学習リストへ登録し、次へ進みます。")
            AddTip(d, "btnSkipNext", "判断を保留してそのまま次のフォルダへ進みます（後から再判断できます）。")
            AddTip(d, "btnCloseWizard", "対話判断ウィザードを閉じてメイン画面へ戻ります（ここまでの確定内容は保持されます）。")
        End Sub

        ''' <summary>
        ''' ApplyPreviewDialog 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateApplyPreviewDialog(d As Dictionary(Of String, String))
            AddTip(d, "chkWritePhotoInfoTxt", "ON にすると、SQLite DB だけでなく各対象フォルダ内の 写真情報.txt にも確定内容を書き戻します。")
            AddTip(d, "chkSyncAllStageTxt", "ON にすると、取込後フォルダと現像後フォルダの両方が存在する場合に両方へ 写真情報.txt を同期します。")
            AddTip(d, "btnSelectAll", "反映予定一覧のすべての行にチェックを入れます。")
            AddTip(d, "btnClearAll", "反映予定一覧のチェックをすべて解除します。")
            AddTip(d, "lvPreview", "SQLite DB および 写真情報.txt へ反映される変更内容の事前プレビュー一覧です。")
            AddTip(d, "txtLog", "一括反映処理のバックアップ取得および書き込みログが表示されます。")
            AddTip(d, "btnExecuteApply", "安全のため SQLite DB の自動バックアップを取得してから、チェック済み項目を一括反映します。")
            AddTip(d, "btnClose", "反映プレビュー画面を閉じます。")
        End Sub

        ''' <summary>
        ''' InstallerWizardForm 画面の各コントロール・タブ・メニューに対する詳細日本語ツールチップを登録する。
        ''' </summary>
        Private Shared Sub PopulateInstallerWizardForm(d As Dictionary(Of String, String))
            AddTip(d, "txtInstallDir", "アプリケーションを配置するインストール先フォルダです（管理者権限不要のユーザー領域推奨）。", "既存設定ファイル（settings.ini）や写真データはこの操作で消去されません。")
            AddTip(d, "btnBrowseDir", "インストール先フォルダを参照ダイアログから選択します。")
            AddTip(d, "chkUnlockDir", "既導入先とは別のフォルダへ配置先を変更したい場合のみ ON にしてください。", "通常の上書きアップデート時は OFF のままで問題ありません。")
            AddTip(d, "chkDesktopShortcut", "デスクトップへ起動用ショートカット (.lnk) を作成します。")
            AddTip(d, "chkStartMenuShortcut", "Windows スタートメニュー（PhotoTools）へショートカットを作成します。")
            AddTip(d, "chkOverwriteOsReg", "アップデート時に OS 連携設定を下のチェック状態へ上書き再登録します。", "OFF の場合は現在の OS 連携設定を保ったまま新パスへ自動再同期します。")
            AddTip(d, "chkContextMenu", "フォルダの右クリックメニューへ「被写体プロパティ」を登録します。")
            AddTip(d, "chkSendTo", "エクスプローラーの「送る (SendTo)」へギガファイル便アップローダーを登録します。")
            AddTip(d, "chkGigaContextMenu", "フォルダ／ファイルの右クリックメニューへ「ギガファイル便で送る」を登録します。")
            AddTip(d, "chkGigaShortcuts", "ギガファイル便アップローダーのショートカットも同時作成します。")
            AddTip(d, "chkProtocol", "Excel 管理台帳リンクから PhotoTools を起動するための phototools:// プロトコルを登録します。")
            AddTip(d, "chkWindowsStartup", "Windows 起動時にトレイ常駐で自動起動します（設定やトレイからいつでも OFF 可能）。")
            AddTip(d, "txtLog", "展開・配置・ショートカット作成・OS 連携のリアルタイム実行ログです。")
            AddTip(d, "chkLaunchAfter", "ON にするとインストール／アップデート完了後に自動でアプリを起動します。")
            AddTip(d, "btnAction", "インストールまたはアップデート処理を開始します（失敗時は自動でロールバック復元されます）。")
            AddTip(d, "btnClose", "インストーラーを閉じます。")
        End Sub
    End Class

End Namespace
