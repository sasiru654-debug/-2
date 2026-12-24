export interface TestModuleSpec {
  id: string;
  name: string;
  scope: string;
}

export interface SettingsFieldSpec {
  section: 'Paths' | 'ArchivePeriod' | 'Extensions' | 'Mega';
  key: string;
  label: string;
  hint: string;
  defaultValue: string;
}

export interface RepairHistoryItem {
  rev: string;
  phase: string;
  target: string;
  summary: string;
  files: string[];
  status: '検証済' | '確認待ち' | '確認・調整中';
}

export const REPAIR_HISTORY: RepairHistoryItem[] = [
  {
    rev: 'v1.9.8.0',
    phase: '管理台帳ビューアでの Picolin URL 表示・絞り込み・起動／コピー対応',
    target: '管理台帳ツリービューアの一覧・詳細パネル・リンク絞り込み・アクションボタンで Picolin の共有 URL を表示・操作できるようにする。',
    summary:
      'LedgerRow に PicolinLink を追加し、SqliteDbService.QueryLedgerRows で folders.picolin_url を取得・キーワード検索対象へ追加。LedgerViewerForm（Designer含む）の一覧グリッド（ギガファイル便リンクの隣）と下部詳細パネル（全23項目）、TSVコピーに「Picolinリンク」を追加し、リンク絞り込みの「Picolinあり」、下部アクションバーの「Picolin開く」「Picolinコピー」ボタンおよび右クリックメニュー起動を実装。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/LedgerModels.vb',
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.App/Forms/LedgerViewerForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/LedgerViewerForm.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.SubForms.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.7.0',
    phase: 'X 最新 DOM（data-testid 廃止）対応による DM ボタン遷移修正＆診断スナップショット精度強化',
    target: 'X 側の DOM 変更（primaryColumn・sendDMFromProfile 等の data-testid 削除）によりプロフィールから DM 画面へ遷移できなくなっていた不具合を修正し、診断スナップショットも画面下部の可視要素と操作ボタンを正確に収集できるようにする。',
    summary:
      'XBrowserDmService.ProbeXPageStateAsync で data-testid に依存せず <main> 配下の aria-label（メッセージ／Message／チャット／Chat／ダイレクトメッセージ等）および /messages/compose・/i/chat/ リンクから DM ボタンを探索しつつ header/nav/article を除外する findProfileDmBtn を実装。アカウントメニュー aria-label によるログイン判定・通話ボタンによる新 X チャット判定も追加し、CollectDomDiagnosticJsonAsync では画面外要素の混入を防いで下部 160px の可視要素と actionBtns を正確に取得するよう改善。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/XBrowserDmService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.6.0',
    phase: 'X DM 自動貼り付けの診断解析レポートダイアログ＆OOPIF iframe 自動追従対応',
    target: '新 X チャット画面で自動貼り付けが失敗する原因を 1 クリックで正確に解析・共有できる仕組みを追加し、あわせて別プロセス iframe（OOPIF）や左サイドバー誤クリックにも対応する。',
    summary:
      'XBrowserDmService に CDP 全ターゲット（page/iframe）一覧・ステップトレース・JS 例外・iframe・入力候補・画面下部140px DOM 構造を収集する BuildDiagnosticReportAsync および CaptureCurrentBrowserDiagnosticAsync を実装。MessageComposerForm に「診断レポートをコピー」「現在のX画面を再解析」付きの診断ダイアログを追加し、送付文のクリップボードを維持したまま解析情報を共有できるように改善。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/XBrowserDmService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.5.0',
    phase: '新 X Chat UI の DM メッセージ入力欄検出・自動貼り付け対応',
    target: 'X の新チャット画面が開いて「メッセージ」入力欄が表示されているのに「DM 入力欄を時間内に検出できませんでした」とタイムアウトする不具合を解消する。',
    summary:
      'XBrowserDmService に共通の入力欄探索ヘルパー（BuildFindComposerJsHelpers）を導入し、従来の data-testid や main textarea だけでなく、新 X Chat の contenteditable・input・textarea・Shadow DOM・同一オリジン iframe・画面下部「メッセージ」プレースホルダー要素までスコア判定で確実に捕捉できるように刷新。貼付実行（PasteMessageIntoComposerAsync）と貼付確認（CheckComposerHasTextAsync）も共通探索へ統一し、別タブ自動切替・チャット画面での誤ログイン判定防止・タイムアウト時 DOM 診断ログも追加。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/XBrowserDmService.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.4.0',
    phase: '送付メッセージのイベント名未反映修正＆X DM 専用ブラウザの未ログイン検出・導線改善',
    target: '送付メッセージ生成時に {イベント名} が空欄になる不具合を解消し、X DM 自動貼り付け時に専用ブラウザが未ログインの場合でも即座にログイン画面へ誘導・ログイン確認できるようにする。',
    summary:
      'SceneService.ResolveForFolder が常に非 Nothing を返すために取込元等へのフォールバックが機能していなかった問題を修正し、SceneService.ResolveForFolderPair（全ルート横断解決）・対向ルート 写真情報.txt・SQLite 台帳（SqliteDbService.FindSceneForFolderOrDate）の多段フォールバックと BuildMessage の複数フォルダ横断解決を実装。XBrowserDmService では x.com 公開プロフィール上の未ログイン状態を即座に検知して /i/flow/login へ自動遷移・最大5分待機する方式へ改善し、MessageComposerForm に「Xログイン」ボタンと既定ブラウザ手動起動フォールバックを追加。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/SceneService.vb',
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MessageTemplateService.vb',
      'phototools_net/src/PhotoTools.Core/Services/XBrowserDmService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.3.0',
    phase: '撮影データ分析の重複カウント防止強化（Canonコア名正規化＋RAW固有タグ自動補完）',
    target: 'RAW と JPEG の両方を DB へ読み込んでも、同一カット（現像後リネームやステージ移動を含む）が二重カウントされないようにし、かつ現像後 JPEG で欠落した Canon 固有タグを RAW から補完して正確に集計する。',
    summary:
      'PhotoExifRepository.BuildCutDedupKey に CanonNameNormalizer.GetCoreImageName と先頭日付プレフィックス除去を適用し、同一カットの RAW/取込元/現像後（IMG_2650.CR3 / IMG_2650.JPG / IMG_2650_1.jpg 等）を確実に1件へ集約。集約時に欠落した Canon 固有タグ（ピクチャースタイル・WB補正・ドライブモード・ストロボ調光補正・Fv等）と台帳情報を兄弟レコードから自動補完してから属性絞り込みを実行する方式へ刷新し、分析画面ヘッダーでも重複除外後のカット数とファイル総数を併記。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/PhotoExifRepository.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoStatsForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.2.0',
    phase: '撮影データ分析画面・EXIF 一括スキャン画面のヘッダー右寄せボタン表示修正',
    target: '撮影データ分析画面（PhotoStatsForm）右上の「一括スキャン実行...」等のボタン群および EXIF 一括スキャンダイアログ（PhotoExifScanDialog）の右寄せボタンが画面外へずれて見えない不具合を解消する。',
    summary:
      'ドッキングパネルの幅確定前に AnchorStyles.Right と Me.ClientSize.Width 基準座標を併用していたため、パネル伸長時にボタンが右方向へ押し出されていた。PhotoStatsForm（ヘッダー・分布タブ・明細タブ・タグ検索欄）および PhotoExifScanDialog（ヘッダー・フッター）を DockStyle.Right の FlowLayoutPanel と Dock 配置へ全面刷新し、画面幅・DPI に関わらず確実に表示されるよう修正。',
    files: [
      'phototools_net/src/PhotoTools.App/Forms/PhotoStatsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoExifScanDialog.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.1.0',
    phase: 'マスター画面「年 / 期」表示の統一（長期アーカイブ時のみ期を表示）',
    target: 'SQLite キャッシュ表示と実スキャン後で「年 / 期」列の表示（2026年 4期 ⇔ 2026年）が食い違っていた不整合を解消し、長期アーカイブ段階のみ期を表示する仕様へ統一する。',
    summary:
      'SqliteDbService.LoadStageDateRecords の PeriodText 算出を PhotoStage.Archive 段階のみに限定（実フォルダパス上の N期 フォルダ名を優先抽出し、未取得時のみ撮影月から算出）。作業用・作業完了後ではキャッシュ表示・実スキャン後ともに「年」のみ表示されるように統一。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.9.0.0',
    phase: '撮影データ分析・EXIF 集計機能（ExifTool 連携・全タグ SQLite 保存・通常/配布両モード ON/OFF 対応）＋ BC30311 修正',
    target: 'ExifTool と連携してファイル名日付・F値・SS・ISO・露出補正・測光・撮影モード（Fv含む）・ドライブ・WB（WB補正含む）・ピクチャースタイル・ストロボ発光/調光補正など取得可能な全タグを SQLite DB へ自動・手動一括登録し、絞り込み・22軸ランキング＆分布表・2軸クロス集計・全タグインスペクタ・CSV出力を提供する（通常/配布両モード対応・既定 OFF）。併せて MessageTemplateService.vb の BC30311 ビルドエラーを解消する。',
    summary:
      '① MessageTemplateService.vb(632) の StringComparison を StringComparer.OrdinalIgnoreCase へ修正し BC30311 を解消。② AppConfig / ConfigService へ [PhotoStats] 設定群（EnablePhotoStats 既定 OFF・ExifToolExePath・AutoScanOnImport・AutoScanOnDevelop・IncludeRaw）を追加。③ PhotoExifModels・PhotoExifToolService（UTF-8 -@ 引数ファイル・バッチJSON読取・exiftool(-k).exe 検知・Canon Fv/WB補正/ピクチャースタイル正規化・raw_tags_json 全タグ保存）を新設。④ SqliteDbService スキーマ v5（photo_exif_records＋11インデックス）・PhotoExifRepository（手動一括/差分スキャン・22軸分布・2軸クロス集計・重複整理・UTF-8 BOM CSV出力）・PhotoExifBackgroundService（ImportSortDialog / Step3MonitorDialog 完了時の非同期自動登録）を実装。⑤ SettingsForm「撮影データ分析」タブ・PhotoExifScanDialog・PhotoStatsForm・MasterForm/DailyWorkflowForm 起動ボタン（ON時のみ表示）・内蔵ヘルプ（TopicPhotoStats）・ツールチップ・README・CHANGELOG を整備し v1.9.0.0 へ更新。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/MessageTemplateService.vb',
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.Core/Services/ConfigService.vb',
      'phototools_net/src/PhotoTools.Core/Models/PhotoExifModels.vb',
      'phototools_net/src/PhotoTools.Core/Services/PhotoExifToolService.vb',
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.Core/Services/PhotoExifRepository.vb',
      'phototools_net/src/PhotoTools.Core/Services/PhotoExifBackgroundService.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/ImportSortDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/Step3MonitorDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoExifScanDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoStatsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.CoreForms.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.SubForms.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.8.0.0',
    phase: 'Google ドライブ共有フォルダリンク自動取得（rclone 連携・ON/OFF 切替対応・通常/配布両モード対応）',
    target: 'GCP 設定不要の rclone（rclone link）連携により、通常モード・配布モードのどちらでも Google ドライブの共有フォルダリンクを自動取得・独立保存・送付メッセージ反映できるようにし、設定画面で独立して ON / OFF 切替（既定 OFF・非破壊保全）を可能にする。',
    summary:
      '① AppConfig / ConfigService へ [GoogleDrive] 設定群（EnableGoogleDriveIntegration 既定 OFF・RcloneExePath・Remote・LocalSyncRoot・RemoteRoot）と IsGoogleDriveEnabled を追加。② GoogleDriveRcloneService（rclone 自動検出・listremotes・config起動・接続テスト・パス変換・rclone link 実行）と GoogleDriveProgressDialog を新設。③ PhotoInfoDocument / PhotoInfoService（【Googleドライブリンク】）・SqliteDbService（スキーマ v4: folders.google_drive_url・検索フィルタ）・DbMigrationService・FolderInfoTipService（Gドライブバッジ）・MessageTemplateService（{データリンク} 統合＆独立変数 {GoogleドライブURL}）を拡張。④ SettingsForm へ「Googleドライブ連携」タブ（ON/OFF・自動検出・ウィザード起動・接続テスト・ヘルプ直結）を追加。⑤ PhotoInfoEditorForm（独立行＆4パターン動的レイアウト）および MessageComposerForm（Googleドライブ追加・一括取得・Gドライブ列・送付履歴ログ記録）へ統合。⑥ 内蔵ヘルプ（TopicGoogleDrive）・ツールチップ・README・CHANGELOG・全プロジェクトのバージョンを v1.8.0.0 へ更新。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.Core/Models/WorkflowModels.vb',
      'phototools_net/src/PhotoTools.Core/Models/PhotoInfoDocument.vb',
      'phototools_net/src/PhotoTools.Core/Services/ConfigService.vb',
      'phototools_net/src/PhotoTools.Core/Services/GoogleDriveRcloneService.vb',
      'phototools_net/src/PhotoTools.Core/Services/PhotoInfoService.vb',
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.Core/Services/DbMigrationService.vb',
      'phototools_net/src/PhotoTools.Core/Services/FolderInfoTipService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MessageTemplateService.vb',
      'phototools_net/src/PhotoTools.App/Forms/GoogleDriveProgressDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.CoreForms.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.SubForms.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.7.1.0',
    phase: '通常モードの常時フル機能化・配布モード管理段階統合（管理中＋任意アーカイブ）・Discord/Gemini非表示・メイン画面自動整理',
    target: '通常モードは設定値に関係なく常にフル機能で動作し機能ON/OFF設定と初回ウィザードを非表示化（配布モードテスト時のみ有効）。配布モードは作業中/作業完了後の2段階を廃止して単一「管理中」＋任意「長期アーカイブ」へ統合し、Discordタブ・Gemini AIキャラ判定も非表示にしたうえでメイン画面のステージ欄・進捗フィルタ・枚数表記を有効機能に合わせて自動整理。',
    summary:
      '① AppConfig へ SavedEnableRawWorkflow / SavedEnableDevelopWorkflow / SavedEnableArchiveWorkflow と IsWorkingStageEnabled / IsDiscordEnabled / IsGeminiAiEnabled を追加し、通常モード時は常にフル機能・設定保存時は [Features] を非破壊保持。② Program.vb で初回機能選択ウィザードを配布モード限定化。③ MasterStageService / FolderPairService / ExcelLedgerService で作業中ステージ（ImportRoot2 / RawSaveRoot2）を IsWorkingStageEnabled で制御。④ MasterForm でステージバー・タブ見出し・進捗フィルタ・枚数表記・監視ルート表示を有効機能とモードに応じて動的再構成し、不要な作業完了後移動ボタンと監視を整理。⑤ SettingsForm / DailyWorkflowForm / PhotoInfoEditorForm / FeatureSetupWizardDialog で通常モード時の機能切替枠非表示、配布モード時のルート2・Discordタブ・AI連携タブ・キャラ判定ボタン非表示と設定値の非破壊保全を実装。⑥ ヘルプ・README・CHANGELOG・全プロジェクトのバージョンを v1.7.1.0 へ更新。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.Core/Services/ConfigService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MasterStageService.vb',
      'phototools_net/src/PhotoTools.Core/Services/FolderPairService.vb',
      'phototools_net/src/PhotoTools.Core/Services/ExcelLedgerService.vb',
      'phototools_net/src/PhotoTools.App/Program.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/FeatureSetupWizardDialog.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.7.0.0',
    phase: '配布モード時のタイトル表記＆非対応・OFF機能UIの完全非表示化・名称統一・ClickOnceおよび旧PS版アプリ完全撤去',
    target: '通常版で配布モードをテスト起動している時のみ全主要画面タイトルへ [配布モード] を表記し、配布モード動作時はMEGA・LuminarおよびOFFにしたRAW・現像・アーカイブUIをすべて非表示化。あわせて表記を「配布モード／配布版」へ統一し、不要となったClickOnceおよび旧PS版アプリ一式を完全削除（PowerShell製アップデータツールは維持）。',
    summary:
      '① AppConfig へ IsDistributionMode / IsDistributionTestMode / FormatWindowTitle を追加し、通常版テスト切替時のみ全11主要画面のタイトル末尾へ [配布モード] を表記。② MasterForm / DailyWorkflowForm / SettingsForm / PhotoThumbnailGalleryDialog / Step3MonitorDialog で配布モード時に非対応UIおよびOFF機能UIを非表示・レイアウト詰めする制御を実装（既存設定は非破壊保全）。③ UI・ヘルプ・ツールチップ・インストーラー・アップデータ・READMEの表記を「配布モード／配布版」へ統一。④ ClickOnce関連ファイル・コードと旧PS版アプリ（phototools/）・PsLauncherService・Web配布スタジオの旧PS版タブ／APIを完全削除（StartUpdater.bat 等のPowerShell製アップデータツール一式は維持）。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
      'phototools_net/updater/PhotoToolsNetUpdater.ps1',
      'phototools_net/updater/BuildSingleFileInstaller.ps1',
      'server.ts',
      'src/App.tsx',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.6.2.0',
    phase: '無償配布に伴う免責事項・OSSライセンス表記・個人情報／APIキー保護方針の追記（バージョン情報・ヘルプ・README）',
    target: '無償配布における免責事項（「本ソフトの利用によって生じた損害について作者は一切の責任を負いません。」）、APIキー等の配布物非同梱・ローカルDPAPI保護方針、および使用OSSライブラリ（Microsoft.Data.Sqlite / SQLitePCLRaw / SQLite / .NET Runtime / ZXing.Net）のライセンス表記をバージョン情報画面・ヘルプ・READMEの3箇所へ統一記載。',
    summary:
      '① AboutDialog に「免責事項・ライセンス（無償配布）」セクションを新設し、免責文言・APIキー非同梱ポリシー・OSSライセンスおよび商標表記をスクロール閲覧可能に表示（ツールチップ辞書も追加）。② HelpContentService の第11章「バージョン情報・アップデート・免責事項・ライセンス」および完全版HTMLマニュアルのフッターへ同内容を追記。③ phototools_net/README.md へ免責事項・個人情報保護・OSSライセンス一覧表を追記し、NuGet 構成記述も現状に合わせて更新。',
    files: [
      'phototools_net/src/PhotoTools.App/Forms/AboutDialog.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.SubForms.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
      'phototools_net/README.md',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.6.1.0',
    phase: '全33画面・全ダイアログの詳細ホバーツールチップ対応＆設定ON/OFF切替・無効ボタン非表示制御',
    target: 'ボタン・タブ・入力項目・表ヘッダー・メニュー項目にマウスを置いた際、使い方や注意点まで丁寧に説明する詳細ツールチップを全33画面へ網羅実装し、既定ON（設定画面からOFF切替＆起動中全画面へ即時反映）および無効コントロールでの完全非表示を実現。',
    summary:
      '① AppConfig / ConfigService に [UI] EnableUiToolTips（既定 True）を追加し、読込・保存時に UiToolTipService.SetGlobalEnabled() を即時同期。② UiToolTipService を新設し、リフレクションによるフィールド名解決・ラベルと入力欄の自動ペアリング・TabPage見出し・DataGridView列ヘッダー・ToolStrip/ContextMenu項目・既存Designer ToolTipとの二重表示抑止・Popupフックによる無効コントロール（Enabled=False）および無効入力欄ペアのラベル上での完全非表示を実装。③ UiToolTipCatalog.CoreForms.vb / UiToolTipCatalog.SubForms.vb に全33フォームの詳細日本語ガイドを収録し、PhotoTools.App（25画面）・PhotoTools.Core（4画面）・PhotoTools.LegacyScanner（3画面）・PhotoTools.Installer（1画面）すべてへ UiToolTipService.Attach(Me) を接続。④ SettingsForm の「機能ON/OFF・モード」タブに詳細ツールチップ表示ON/OFFチェックを追加し、MasterForm / DailyWorkflowForm / SettingsForm / PhotoThumbnailGalleryDialog にあった旧 _featureToolTip の無効理由表示を撤去。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.Core/Services/ConfigService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.CoreForms.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/UiToolTipCatalog.SubForms.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoThumbnailGalleryDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/*.vb (全25画面)',
      'phototools_net/src/PhotoTools.Core/Forms/*.vb (全4画面)',
      'phototools_net/src/PhotoTools.LegacyScanner/Forms/*.vb (全3画面)',
      'phototools_net/src/PhotoTools.Installer/Forms/InstallerWizardForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.6.0.0',
    phase: '公開版（第三者モード）・機能別ON/OFF（RAW / 現像 / アーカイブ）・初回機能選択ウィザード・専用インストーラー対応',
    target: 'RAWデータ・現像・アーカイブの3機能を初回起動時および設定画面から独立してON/OFF可能にし、第三者向けモード（MEGA非表示・Luminar無効化・個人パス排除）と公開版専用インストーラー（PhotoTools_Public_Setup.exe）、および通常版での既存データ非破壊テスト切替を実装。',
    summary:
      '① AppConfig / ConfigService に EnableRawWorkflow / EnableDevelopWorkflow / EnableArchiveWorkflow / FeatureProfileInitialized / ThirdPartyMode / IsEditionLockedThirdParty（edition_mode.json検出）/ PhotographerName を追加し、新規インストール時の個人パス自動投入を廃止（既存環境は保全）。② 初回起動ウィザード FeatureSetupWizardDialog を新設し、プリセット（フル機能 / RAW+現像 / JPEGのみ / カスタム）＋3項目個別チェック＋影響プレビュー＋撮影者名＋基準フォルダ一括提案を初回起動時に表示。③ 現像 OFF 時は取込フォルダをそのまま管理・送付・プレビュー・写真情報.txt・Excel台帳の主対象とし、OFF 機能および第三者モードの Luminar 関連コントロールは既存レイアウトを維持したまま無効化＋ツールチップ案内。④ 第三者モードでは全画面で MEGA 関連UIを非表示・バックグラウンド監視および送付文出力を完全停止し、通常版の設定画面「機能ON/OFF・モード」タブから既存データ（パス・MEGA設定/リンク・Luminarパス・定型文）を一切破壊せずテスト切替可能に。⑤ BuildSingleFileInstaller.ps1 / SingleFileInstallerService / InstallerWizardForm / publish_public_installer.bat に PublicApp ターゲットを追加し、PhotoTools_Public_Setup.exe（%LocalAppData%\\Programs\\PhotoTools 既定導入・PhotoTools_Public 独立保存領域）を生成可能に。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/AppConfig.vb',
      'phototools_net/src/PhotoTools.Core/Services/ConfigService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MessageTemplateService.vb',
      'phototools_net/src/PhotoTools.Core/Services/FolderPairService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MasterStageService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MegaBackgroundQueueService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MegaService.vb',
      'phototools_net/src/PhotoTools.Core/Services/LuminarNeoLauncherService.vb',
      'phototools_net/src/PhotoTools.Core/Services/ExcelLedgerService.vb',
      'phototools_net/src/PhotoTools.Core/Services/ImportSortService.vb',
      'phototools_net/src/PhotoTools.Core/Services/WorkflowStepsService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/SingleFileInstallerService.vb',
      'phototools_net/src/PhotoTools.App/Forms/FeatureSetupWizardDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/Step3MonitorDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoThumbnailGalleryDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.App/Program.vb',
      'phototools_net/src/PhotoTools.Installer/Forms/InstallerWizardForm.vb',
      'phototools_net/src/PhotoTools.Installer/Program.vb',
      'phototools_net/updater/BuildSingleFileInstaller.ps1',
      'phototools_net/publish_installer.bat',
      'phototools_net/publish_public_installer.bat',
      'phototools_net/CHANGELOG.md',
    ],
    status: '確認待ち',
  },
  {
    rev: 'v1.5.1.0',
    phase: 'JPEG なしフォルダでの RAW サムネイル・拡大プレビュー表示（RAW内蔵JPEG直接抽出対応）',
    target: 'JPEG 等の通常画像が存在しないフォルダに限り、写真サムネイル一覧・被写体プロパティ・拡大ビューアで RAW ファイルの中身を表示できるように拡張。',
    summary:
      '① SampleImageService.ResolveBothSources / CollectImagesInDirectory を拡張し、JPEG/PNG 等の通常画像がある場合は通常画像のみを表示（既定ソースも通常画像ありを最優先）、通常画像が 0 枚のフォルダに限り RAW ファイルをフォールバック一覧対象（IsRawFallback = True）とする仕様を実装。② TIFF 系 RAW（ARW / CR2 / NEF / NRW / DNG / ORF / RW2 / PEF / SRW）、Fujifilm RAF、Canon CR3、および JPEG マーカー走査フォールバックによる RAW 内蔵プレビュー JPEG の高速・非ロック直接抽出と EXIF 向き自動補正を追加し、Windows の RAW 画像拡張機能が未導入の環境でもサムネイル・拡大表示が可能に（未対応形式のみ Windows シェルサムネイルへフォールバック）。③ PhotoThumbnailGalleryDialog・PhotoInfoEditorForm・SampleImageViewerDialog に RAW 表示バッジ・ツールチップ・読込失敗時プレースホルダーを追加。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/SampleImageService.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoThumbnailGalleryDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/SampleImageViewerDialog.vb',
      'phototools_net/CHANGELOG.md',
    ],
    status: '確認待ち',
  },
  {
    rev: 'v1.5.0.0',
    phase: 'Picolin 配布連携機能（第2のギガファイル便扱い・ワンクリック起動＆URL自動取込）',
    target: '写真配布サービス「Picolin（picolin.jp）」をギガファイル便に並ぶ第2の配布チャネルとして PhotoTools 全体（写真情報.txt・SQLite・被写体プロパティ・日次ワークフロー・送付メッセージ作成・X DM自動貼り付け）へ正式統合。',
    summary:
      '① PhotoInfoDocument・PhotoInfoService（【Picolinリンク】/【Picolinパスワード】/【Picolin保持期限】）・SqliteDbService（スキーマ v3 自動マイグレーションで picolin_url / picolin_password / picolin_expiry 追加）・DbMigrationService に Picolin 配布項目を正式対応。② PicolinService と PicolinAssistDialog を新設し、Picolin Web画面と対象フォルダ（/select 選択状態）をワンクリック同時起動してドラッグ＆ドロップを補助しつつ、発行された共有URL（およびパスワード・期限）をコピーした瞬間にクリップボード監視で自動保存・次フォルダへ自動進行する仕組みを実装。③ MessageTemplateService・MessageComposerForm に「Picolin追加」チェック・Picolin状況列・「Picolin連携・取込」ボタン・未登録/期限切れ時の登録フェーズ移行・送付履歴ログ記録を追加。④ PhotoInfoEditorForm に Picolin リンク入力＆連携/コピー/開くボタン、DailyWorkflowForm に「Picolin連携」ボタン・右クリックメニューを追加。',
    files: [
      'phototools_net/src/PhotoTools.Core/Models/PhotoInfoDocument.vb',
      'phototools_net/src/PhotoTools.Core/Services/PhotoInfoService.vb',
      'phototools_net/src/PhotoTools.Core/Services/PicolinService.vb',
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.Core/Services/DbMigrationService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MessageTemplateService.vb',
      'phototools_net/src/PhotoTools.App/Forms/PicolinAssistDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
      'phototools_net/CHANGELOG.md',
    ],
    status: '確認待ち',
  },
  {
    rev: 'v1.4.1.1',
    phase: 'X DM 自動貼り付け機能（Chrome / Edge 対応）・Luminar GPU 監視追加・4桁バージョン管理統一',
    target: '送付メッセージ作成画面から X の DM 入力欄へメッセージを自動貼り付けするブラウザ連携機能（Google Chrome / Microsoft Edge 対応）を新設し、Luminar 現像監視への GPU 使用率判定追加と 4桁バージョン運用（ZIP更新時必須インクリメント）を整備。',
    summary:
      '① PhotoTools.Core に XBrowserDmService を新設し、外部 NuGet なしの Chrome DevTools Protocol (CDP) 経由で Google Chrome / Microsoft Edge の実ブラウザを自動操作。対象アカウントの X プロフィール → DM ボタンクリック → DM 入力欄フォーカス → 自動貼り付けまでを実行し、誤送信防止のため送信ボタン押下や Enter 送信は一切行わずブラウザを前面表示して終了。② SettingsForm に連携ブラウザ選択（自動検出：Chrome 優先 → Edge／Google Chrome／Microsoft Edge）、任意 .exe 指定、「Xログイン確認」ボタンを追加（Chrome / Edge ごとに専用プロファイル・別ポートで独立保持）。③ LuminarExportMonitorService / Step3MonitorDialog に Windows PDH GPU Engine カウンター（子プロセス含む）を追加し、GPU 高負荷時の CPU 負荷低下による完了誤判定を防止。④ 全プロジェクト・画面タイトル・ログ・ZIP ファイル名（PhotoTools_Net_v1.4.1.1.zip）を 4桁バージョン表記へ統一し、CHANGELOG.md へバージョン採番ルールと過去履歴を整備。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/XBrowserDmService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/MessageComposerForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/SettingsForm.vb',
      'phototools_net/src/PhotoTools.Core/Services/LuminarExportMonitorService.vb',
      'phototools_net/src/PhotoTools.App/Forms/Step3MonitorDialog.vb',
      'phototools_net/CHANGELOG.md',
      'server.ts',
      'src/App.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'v1.3.15.0',
    phase: 'Excel 台帳更新のバックグラウンド非同期化・マスター再スキャン時 SQLite 同期修正・日次ワークフロー下部レイアウト修正',
    target: '保存時の Excel 書き出しによる待機時間を解消するため保存処理は SQLite＋写真情報.txt のみ即時確定し Excel 更新をバックグラウンド化するとともに、マスター画面の SQLite 更新漏れと日次ワークフロー下部の文字かぶりを修正。',
    summary:
      '① HybridSyncService に直列化・連続保存まとめ・ロック耐性リトライ・アプリ終了時フラッシュ対応のバックグラウンド Excel 同期ワーカーを実装し、被写体保存や送付済み更新の体感速度を大幅に高速化。② MasterForm の再スキャン（最新化）実行時に取得した最新日付フォルダ一覧・写真枚数キャッシュを SQLite DB へ確実に反映するよう修正し、タブ切替後も最新状態が維持されるように改善。③ DailyWorkflowForm 下部の操作ボタン・ステータス表示のレイアウトを調整し、文字かぶりを解消。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/HybridSyncService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Infrastructure/AppWindowManager.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.3.0.0',
    phase: 'SQLite ローカルDB化（ハイブリッド同期）・モデル管理＆名寄せ・送付履歴ログ・GitHub 自動更新・完全マニュアル＆MEGA自動補完',
    target: '大量フォルダ管理の高速化と履歴の一貫管理を実現するため SQLite ローカルDB基盤を中核に据え、モデル名寄せ統合・送付履歴記録・GitHub Releases 連携更新・アプリ内ヘルプ／マニュアル・MEGA 自動取得キューを一括導入。',
    summary:
      '① SqliteDbService / DbMigrationService / SqliteBackupService / HybridSyncService を実装し、phototools.db（WAL モード）と既存 写真情報.txt・scene.txt・Excel 台帳をハイブリッド同期。初回非破壊移行・1日1回/7世代自動バックアップ・PRAGMA integrity_check 付き復元・外付け未接続ドライブ保全に対応。② ModelRepository / ModelManagerForm・DeliveryLogRepository を新設し、旧名義・別名管理、同一人物の名寄せ統合、送付履歴ログ自動記録を実現。③ MasterForm の SQLite 高速キャッシュ読込、取込/RAW/現像後写真枚数表示、進捗フィルタ（未送付/現像待ち/フォルダ名ズレ）を実装。④ GitHubUpdateService / AboutDialog（github_update.json 分離設定）、HelpContentService / HelpCenterForm（F1 コンテキストヘルプ＆HTML マニュアル出力）、MegaBackgroundQueueService（空き時間 MEGA リンク自動補完）を追加。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
      'phototools_net/src/PhotoTools.Core/Services/HybridSyncService.vb',
      'phototools_net/src/PhotoTools.Core/Services/ModelRepository.vb',
      'phototools_net/src/PhotoTools.Core/Services/DeliveryLogRepository.vb',
      'phototools_net/src/PhotoTools.Core/Services/GitHubUpdateService.vb',
      'phototools_net/src/PhotoTools.Core/Services/HelpContentService.vb',
      'phototools_net/src/PhotoTools.Core/Services/MegaBackgroundQueueService.vb',
      'phototools_net/src/PhotoTools.App/Forms/ModelManagerForm.vb',
      'phototools_net/src/PhotoTools.App/Forms/AboutDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/HelpCenterForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.2.0.0',
    phase: '日次ワークフロー Step 1〜7 拡張・Luminar 連携＆現像完了監視・Discord リモート通知・写真タイルギャラリー・旧アカウント発掘ツール',
    target: '現像工程の自動化（Luminar 起動・完了監視・固定出力先自動移動・完了後シャットダウン／Discord 遠隔指示）と、写真確認ギャラリー・同日フォルダ連続編集・過去フォルダの X アカウント発掘ツールを一括追加。',
    summary:
      '① Step 2 仕分け支援（ImportSortDialog / ImportSortService）、Step 4 Luminar 起動補助（LuminarNeoLauncherService）＆現像完了監視（LuminarExportMonitorService / Step3MonitorDialog）、Step 5 固定現像出力先の自動移動連動＆一括移動、Step 7 長期アーカイブ移動プログレス（ArchiveMoveProgressDialog）を実装。② 現像完了後の電源操作カウントダウン（PowerActionCountdownDialog）および DiscordRemoteService（Bot 通知＋外出先からのボタン応答によるシャットダウン／スリープ制御）を追加。③ PhotoThumbnailGalleryDialog・SampleImageViewerDialog・PhotoInfoEditorForm の同日フォルダ切替ナビ＆「保存して閉じる」3ボタン構成、MessageComposerForm のメンバー一覧＆撮影区分別定型文自動選択を実装。④ QR コード・画像・テキストから過去の X アカウントを発掘・適用する PhotoTools.LegacyScanner を新設。',
    files: [
      'phototools_net/src/PhotoTools.Core/Services/LuminarNeoLauncherService.vb',
      'phototools_net/src/PhotoTools.Core/Services/LuminarExportMonitorService.vb',
      'phototools_net/src/PhotoTools.Core/Services/DiscordRemoteService.vb',
      'phototools_net/src/PhotoTools.Core/Services/ImportSortService.vb',
      'phototools_net/src/PhotoTools.App/Forms/Step3MonitorDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoThumbnailGalleryDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/ImportSortDialog.vb',
      'phototools_net/src/PhotoTools.LegacyScanner/Program.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'v1.1.0.0',
    phase: '単一EXEインストーラー＆D:\\PhotoTools統合導入・トレイ常駐・desktop.ini フォルダ説明・動作/エラーログ基盤＆一括リネーム',
    target: '導入・運用の安定性を高めるため、単一ファイルインストーラーによる D:\\PhotoTools 統合配置、システムトレイ常駐、エクスプローラーのフォルダ説明自動反映、動作/エラーログ確認 UI、フォルダ一括リネーム・台帳ビューアを整備。',
    summary:
      '① PhotoTools.Installer（PhotoTools_Setup.exe / GigaFileUploader_Setup.exe）と SingleFileInstallerService を実装し、既存設定・data\\・旧PS資産を保護した安全な統合インストール＆共存更新を実現。② タスクトレイ常駐（--tray）・Windows 自動起動・OS 右クリック／SendTo／phototools:// プロトコル登録解除と FirstRunSetupDialog を整備。③ FolderInfoTipService による desktop.ini InfoTip 自動反映＆一括反映（ギガ便 ZIP 除外対応）、AppLogger（30日自動清掃・詳細ダンプ）・LogViewerDialog・ErrorReportDialog、FolderRenameDialog・LedgerViewerForm を追加。',
    files: [
      'phototools_net/src/PhotoTools.Installer/PhotoTools.Installer.vbproj',
      'phototools_net/src/PhotoTools.Core/Infrastructure/SingleFileInstallerService.vb',
      'phototools_net/src/PhotoTools.Core/Infrastructure/AppLogger.vb',
      'phototools_net/src/PhotoTools.Core/Services/FolderInfoTipService.vb',
      'phototools_net/src/PhotoTools.Core/Services/FolderRenameService.vb',
      'phototools_net/src/PhotoTools.App/Forms/LogViewerDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/FirstRunSetupDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/FolderRenameDialog.vb',
      'phototools_net/src/PhotoTools.App/Forms/LedgerViewerForm.vb',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-69',
    phase: 'VB.NET Windows Forms 並行版（Visual Studio 2026 / .NET 8.0 LTS / ゼロNuGet / 全10画面 Designer分離）一括実装＆Webプレビュー切替・個別ZIP出力対応',
    target: '現行 PowerShell 版（phototools/）をそのまま維持して並行更新できる体制を保ちつつ、Visual Studio 2026 のフォームデザイナーで直接編集・即ビルド可能な VB.NET 版（phototools_net/）を全機能一括で実装し、プレビュー画面でPS版/VB.NET版を切替・個別ZIPダウンロードできるように整備。',
    summary:
      '① phototools_net/ 配下に PhotoTools.sln（VS 2026 Format 12.00 / 18.0.0.0）および 4 プロジェクト（PhotoTools.Core / PhotoTools.App / PhotoTools.GigaFile / PhotoTools.Tests）を外部NuGetパッケージ一切なし（.NET 8.0 LTS 標準ライブラリ＋Win32 crypt32.dll DPAPI P/Invoke）で構築。② PhotoTools.Core に ConfigService / PhotoInfoService / SceneService / XHistoryService / FolderPairService / ExcelLedgerService（22列OpenXML・HYPERLINK・readOnlyRecommended・PS版同一名Mutex・閲覧用コピー自動出力・全8ルート横断補完＆リンク切れ修復）/ MasterStageService / WorkflowStepsService / MegaService / GigaFileService / MessageTemplateService / GeminiCharacterService（6層漏洩対策・同一DPAPI Entropy）を完全実装。③ 全10画面（MasterForm / DailyWorkflowForm / Step3MonitorDialog / Step4CompareDialog / PhotoInfoEditorForm / MessageComposerForm / CharacterLookupDialog / SettingsForm / MegaProgressDialog / GigaFileUploadForm）をすべて *.Designer.vb ＋ *.vb 分離＋.vbproj の <SubType>Form</SubType>/<DependentUpon> 設定付きで生成し、MEGA「開く」ボタン（REV-68）も含め全機能を移植。④ server.ts・App.tsx・FileExplorerTab.tsx に PS版/VB.NET版 切替UIと個別ZIP出力（PhotoTools.zip / PhotoTools_Net.zip）を追加。',
    files: [
      'phototools_net/PhotoTools.sln',
      'phototools_net/src/PhotoTools.Core/Services/ExcelLedgerService.vb',
      'phototools_net/src/PhotoTools.App/Forms/MasterForm.Designer.vb',
      'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.Designer.vb',
      'phototools_net/src/PhotoTools.GigaFile/Forms/GigaFileUploadForm.Designer.vb',
      'phototools_net/tests/PhotoTools.Tests/Program.vb',
      'server.ts',
      'src/App.tsx',
      'src/components/FileExplorerTab.tsx',
      'src/components/VbNetMigrationPlanSection.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-68',
    phase: 'MEGAリンクをブラウザで直接開くボタンの追加（被写体プロパティ＆メッセージ作成ダイアログ）',
    target: '設定済みのMEGA共有リンクをURLコピー＆手貼りせずにワンクリックで既定ブラウザから開いて確認できるよう、被写体プロパティと送付メッセージ作成ダイアログへリンク起動ボタンを追加。',
    summary:
      '① editor/PhotoInfoEditor.ps1 のMEGAリンク行へ「開く」ボタン（$btnOpenMega）を「コピー」の右隣に配置し、未入力チェック・http/https プロトコル検証のうえ Start-Process で既定ブラウザを起動する処理を実装。② editor/MessageComposerDialog.ps1 の操作ボタン行へ「MEGAリンクを開く」ボタン（$btnOpenSelectedMega）を追加し、フォルダ一覧で選択中の行（未選択時はチェック済みの先頭MEGAリンク）をブラウザで直接開けるように対応。③ tests/ModuleTestCases.ps1（08. PhotoInfoEditor）へ両ボタンの存在確認および MessageComposerDialog.ps1 の構文チェックを追加し、プレビュー仕様画面も同期。',
    files: [
      'editor/PhotoInfoEditor.ps1',
      'editor/MessageComposerDialog.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-67',
    phase: '全8ルート横断・台帳自動補完＆リンク切れ自動修復（セルフヒーリング）とExcel同時アクセス安全化（Mutex・ロック待機リトライ・読み取り専用推奨・閲覧用コピー自動出力）',
    target: '台帳自動補完において現像後以外の取込元・RAWの抜け（未現像フォルダやアーカイブ年\\期ズレ、既存行の空欄・リンク切れ）も一括補完・修復できるようにするとともに、Excel閲覧とPhotoTools更新が競合しない同時アクセス安全機構を実装。',
    summary:
      '① common/ExcelHelper.ps1 に Build-PhotoToolsAllRootsIndex / Invoke-PhotoLedgerFullBackfillAndHeal を新設。現像後(G:/J:)・取込元(H:/G:/J:)・RAW(H:/G:/L:)の全8ルートを日付フォルダ基準で安全スキャンし、未現像（取込元のみ・RAWのみ）フォルダの補完登録と、既存台帳全行の O/P/Q 空欄補完および移動・期ズレによるリンク切れパスの実在フォルダ自動修復を一括実行（オフラインドライブ等で未発見時は既存パスを消去せず保全）。② Write-XlsxRows の xl/workbook.xml へ <fileSharing readOnlyRecommended="1"/> を標準出力し、ツール間競合を防ぐ OS名前付きMutex（Invoke-WithPhotoLedgerLock）＋指数バックオフ自動リトライ（最大10回）＋更新成功時の「写真管理一覧_閲覧用.xlsx」自動ミラー出力（Sync-PhotoLedgerViewerCopy、閲覧用ロック時は本体成功を維持し安全スキップ）を実装。③ PhotoToolsMaster.ps1 タブ3を全ルート自動補完・リンク修復実行へ刷新し、「閲覧用Excelを開く（安全閲覧）」ボタンと件数内訳サマリーログを追加。④ tests/ModuleTestCases.ps1（06/10）へ全ルート補完・リンク切れ修復・未接続保全・readOnlyRecommended・閲覧用コピーロック耐性の回帰テストを追加し、プレビュー仕様画面も同期。',
    files: [
      'common/ExcelHelper.ps1',
      'PhotoToolsMaster.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/PhotoLedgerSchemaSection.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-66',
    phase: '写真管理一覧.xlsx 全22列化（ベースフォルダ分離・RAWフォルダ追加・取込/現像後/RAW HYPERLINK数式列の新設＆旧18列自動移行）',
    target: '取込フォルダ・現像後フォルダから相対パス部分を分離し、直後にRAWフォルダを追加。さらに最終更新日時の後に各フォルダと相対パスを結合したクリック可能なハイパーリンク3列（取込リンク・現像後リンク・RAWリンク）を新設。',
    summary:
      '① common/ExcelHelper.ps1 を全面刷新（OpenXML高速エンジン PhotoToolsFastXlsxV3）し、写真管理一覧.xlsx を全22列（A〜V列）へ拡張。O列(取込フォルダ)・P列(現像後フォルダ)・Q列(RAWフォルダ)は相対パスを含まないベースフォルダのみ格納（長期アーカイブの YYYY年\\N期 はベース側に含め、M列の相対パスを全段階共通に維持）。② 最終更新日時(S列)の後に T列(取込リンク)・U列(現像後リンク)・V列(RAWリンク)を新設し、=IF(AND(ベース列<>"",M列<>""),HYPERLINK(...),"") 数式と青字下線スタイル(s="3")・結合パスキャッシュ値を自動出力。③ 既存の旧18列フルパス台帳も次回更新・同期時に自動で22列形式へ安全移行。④ Update-PhotoLedgerPathsAfterMoveBatch / Update-PhotoLedgerAfterSubFolderRenameBatch を Import / Developed / RAW の3系統対応へ統一し、common/PhotoEditorLogic.ps1・editor/MessageComposerDialog.ps1・workflow/DailyWorkflow.ps1・common/MasterStageHelper.ps1 で RAWフォルダ解決＆同期を連動。⑤ tests/ModuleTestCases.ps1（06. ExcelHelper）に22列・ベース分離・RAWアーカイブ移動・HYPERLINK XML検査・旧18列自動移行テストを追加し、プレビュー仕様画面も22列構成へ同期。',
    files: [
      'common/ExcelHelper.ps1',
      'common/PhotoEditorLogic.ps1',
      'editor/MessageComposerDialog.ps1',
      'workflow/DailyWorkflow.ps1',
      'common/MasterStageHelper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/PhotoLedgerSchemaSection.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-65',
    phase: 'MEGA共有リンク取得（MegaHelper）のURL末尾「)」混入修正・リモートパス最優先化・UTF-8文字化け解消＆応答高速化',
    target: 'MEGAcmd の既存共有リンク照会出力（... link: https://mega.nz/... )）から抽出したURL末尾に閉じ括弧「)」が混入してリンクが無効になる不具合、およびローカルパス先試行による無駄待ち・UTF-8/Shift-JIS文字化け・NativeCommandErrorノイズを一括解消。',
    summary:
      '① common/MegaHelper.ps1 に Extract-MegaShareUrl を新設し、MEGAcmd 応答の括弧付きフォーマット（... folder link: https://mega.nz/...）から末尾の「)」や記号を完全に除外して正確な共有URLのみ抽出するよう修正。② Resolve-MegaRemoteTargetCandidates を新設し、DevelopedRoot / MegaSyncRootPath から変換した MEGA リモートパス（/写真1/現像後/...）を最優先で直接照会（リモートパス解決時はローカルドライブパスへの無駄な問い合わせを廃止）。③ Start-Job + `& mega-export.bat` を廃止し、System.Diagnostics.Process（ProcessStartInfo + UTF-8 標準出力/標準エラー明示指定 + ReadLineAsync 行単位リアルタイム回収 + 標準入力即クローズ + 終了後450msハンドル継承ハング防止 + 60秒タイムアウト/即時キャンセル強制終了）へ全面刷新して文字化けと NativeCommandError ノイズを完全除去。④ tests/ModuleTestCases.ps1（08. PhotoInfoEditor）に MegaHelper.ps1 の構文・リモートパス優先解決・URL末尾「)」除外テストを追加。',
    files: [
      'common/MegaHelper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-64',
    phase: 'PhotoToolsMaster アーカイブ移動・長期アーカイブ年別絞込・日次ワークフロー連携＆レイアウト修正、DailyWorkflow 起動エラー修正＆Step5 2段階移動対応',
    target: 'PhotoToolsMaster のタブ下部ボタン見切れを解消し、複数選択一括アーカイブ移動・長期アーカイブ年別絞込・単一選択時のみ押せる日次ワークフロー起動ボタンを実装。さらに作業完了後/長期アーカイブからの DailyWorkflow 起動時「Count」例外を修正し、Step5 を作業用→作業完了後→長期アーカイブの2段階移動へ拡張、PhotoInfoEditor 等の表記を「日次ワークフロー」に統一。',
    summary:
      '① PhotoToolsMaster.ps1 のタブ1〜3内部を Dock パネル構成（Top / Bottom / Fill）へ全面刷新し、画面解像度や DPI に依存した下部操作ボタン（アーカイブ移動・前の段階へ戻す・日次ワークフローを開く・3パス詳細欄）の見切れを解消。② 一覧の複数選択（MultiSelect）と共通バッチ移動エンジン common/MasterStageHelper.ps1（Invoke-StageMoveBatchExecution / Resolve-PhotoStageForPaths）を実装し、「アーカイブ移動」（作業用H:→作業完了後G: / 作業完了後G:→長期アーカイブJ:,L: / 長期アーカイブ表示時は無効化）および「← 前の段階へ戻す」を選択全日付一括＋Excel台帳1回一括更新で実行可能に。③ 長期アーカイブ表示時専用の「表示年」選択ボックス（既定「すべて」、取得年を降順表示・即時絞込）と、1件選択時のみ有効化される「日次ワークフローを開く」ボタンを実装。④ workflow/DailyWorkflow.ps1 の Get-DirFileStemSet をパイプライン展開されない Hashtable（@{}）へ変更し Sync-ExternalRenamedSubFolders の Count 例外を解消するとともに、長期アーカイブ配下（YYYY年\\N期\\）の3ルート解決（Find-DateFolderInArchiveRoot）に対応。⑤ workflow/WorkflowStep5Helper.ps1 と DailyWorkflow.ps1 の Step5 を作業用→作業完了後／作業完了後→長期アーカイブの2段階移動（既アーカイブ時は無効化）へ拡張。⑥ editor/PhotoInfoEditor.ps1 のボタン表記を「日次ワークフローで変更」へ統一し、tests/ModuleTestCases.ps1（07/08/10）へ回帰テストを追加。',
    files: [
      'PhotoToolsMaster.ps1',
      'common/MasterStageHelper.ps1',
      'workflow/DailyWorkflow.ps1',
      'workflow/WorkflowStep5Helper.ps1',
      'editor/PhotoInfoEditor.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-63',
    phase: 'Excel台帳書込時の「サロゲート ペアが無効です」例外修正 ＆ 5,000件超一括同期の高速化',
    target: '大量フォルダ（5,498件等）を Excel 台帳へ同期・書込した際に、写真情報やモデル名等に含まれる孤立サロゲート文字（壊れた絵文字断片）で PhotoToolsFastXlsx.WriteRows が「サロゲート ペアが無効です。下位サロゲート文字がありません。」例外で失敗する不具合を解消。',
    summary:
      '① common/ExcelHelper.ps1 の高速 OpenXML エンジン（PhotoToolsFastXlsxV2）および PowerShell フォールバック（Escape-XmlText）の文字サニタイズ処理を強化し、正常な絵文字サロゲートペアはそのまま保持しつつ、XML/UTF-8 エンコード例外の原因となる孤立上位サロゲート・孤立下位サロゲートおよび 0xFFFE/0xFFFF・不正制御文字を安全に除去（UTF8Encoding(false, false) の二重保護付）。② Update-PhotoExcelLedger のレコード項目取得を辞書直接参照へ最適化し、5,000件超同期時の PowerShell 関数呼び出しオーバーヘッドを大幅削減。③ tests/ModuleTestCases.ps1（06. ExcelHelper）に孤立上位/下位サロゲート・末尾孤立サロゲート・正常絵文字混在データの往復テストを追加。',
    files: [
      'common/ExcelHelper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-62',
    phase: 'Excel台帳（写真管理一覧.xlsx）OpenXML高速ストリーミング化 ＆ 複数フォルダ移動・同期時の台帳1回一括更新',
    target: 'PhotoToolsMaster のアーカイブ年\\期一括整理・段階移動・名ズレ同期・Step5 実行時に「Excel台帳パス (Developed) を追従更新中...」の待ち時間が長大化していた問題を抜本的に高速化。',
    summary:
      '① common/ExcelHelper.ps1 に C# 5.0 コンパイル済みの高速 OpenXML ストリーミングエンジン（PhotoToolsFastXlsx: XmlReader/XmlWriter + ZipArchive Fastest圧縮・ふりがな <rPh> 適切スキップ・FileShare.ReadWrite 対応、失敗時は PowerShell 実装へ自動フォールバック）を導入し、従来の DOM/XPath＋正規表現ループによる全セル読書きボトルネックを解消。さらに Update-PhotoExcelLedger の既存行検索を O(1) 辞書化。② 複数フォルダの移動・リネームを台帳1回の読書きでまとめて反映する Update-PhotoLedgerPathsAfterMoveBatch / Update-PhotoLedgerAfterSubFolderRenameBatch を新設（台帳に存在しない RAW 列のみの更新は即スキップ）。③ common/MasterStageHelper.ps1（Invoke-ArchivePeriodNormalization / Invoke-StageMoveExecution / Invoke-SubFolderNameAutoSync）および workflow/WorkflowStep5Helper.ps1 のループ内個別Excel更新を廃止し、全フォルダ移動・リネーム完了後に1回だけ一括更新する方式へ全面切替。④ tests/ModuleTestCases.ps1（06. ExcelHelper）に一括移動・一括リネーム・往復読書き検証テストを追加。',
    files: [
      'common/ExcelHelper.ps1',
      'common/MasterStageHelper.ps1',
      'workflow/WorkflowStep5Helper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-61',
    phase: 'PhotoToolsMaster 全処理リアルタイム実行ログ表示 ＆ 非同期バックグラウンド化によるフリーズ対策',
    target: 'StartPhotoToolsMaster.bat（PhotoToolsMaster.ps1）でステージ切替・再スキャン・段階移動・名ズレ同期・横断診断・アーカイブ年\\期整理・Excel台帳同期の実行中に画面がフリーズ（応答なし）になる問題と、進行状況が見えない問題を解消。',
    summary:
      '① PhotoToolsMaster.ps1 のウィンドウ下部へ常設の「実行ログ（リアルタイム）」コンソールパネル（タイムスタンプ付き自動スクロール＆ログクリアボタン）およびステータスバー右端のマーキー進捗バーを新設。② タブ1〜3の重量処理（ステージ3ルートスキャン・段階移動/戻す・単日/一括名ズレ同期・3段階横断診断・アーカイブ年\\期一括整理・Excel台帳自動補完同期）をすべて共通の非同期バックグラウンド子プロセス実行ランナー（-EncodedCommand + UTF-8進捗ログファイル逐次テーリング + 80msポーリング／DoEvents）へ統一し、UIスレッドのブロッキングによる「応答なし」フリーズを完全解消。③ common/MasterStageHelper.ps1 の各スキャン・コピー・検証・同期・整理・診断関数へパイプライン安全な -OnProgress コールバックを追加し、ファイルコピー進捗やフォルダ走査状況をリアルタイム表示（診断時の作業完了後G:二重スキャンも最適化）。④ tests/ModuleTestCases.ps1（10. PhotoToolsMaster）に -OnProgress コールバックが戻り値を汚染せず進捗通知することを検証するテストを追加。',
    files: [
      'common/MasterStageHelper.ps1',
      'PhotoToolsMaster.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/components/ToolFlowchartDiagram.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-60',
    phase: 'PhotoToolsMaster 作業完了後からの作業用除外・現像後絶対最優先ズレ同期・既存アーカイブ年度/期仕分け一括整理の実装',
    target: '作業完了後(G:)一覧から作業用(H:)にある作業中項目を非表示化し、3ルート間の子フォルダ名ズレ判定を常に「現像後フォルダ最優先」へ統一。さらに既存アーカイブ（J:取込元・L:RAW・J:現像後）の直下未分類／期ズレを診断しプレビュー確認後に一括整理する機能を追加。',
    summary:
      '① common/MasterStageHelper.ps1 の Find-MasterStageDateFolders にて、作業用(H:)の取込元またはRAWに存在する撮影日付を作業完了後(G:)一覧から自動除外（ステージ跨ぎ重複診断用のみ -IncludeWorkOverlap で真の重複を検出）。② Find-SubFolderNameMismatchesForDate の採用名優先順位を「常に現像後(Dev)絶対最優先 → 取込元(Imp) → RAW(Raw)」へ変更し、現像後側が番号のみ（01等）の場合でも現像後フォルダ名を正として統一するよう仕様統一。③ 既存アーカイブ全3ルート（J:取込元・L:RAW・J:現像後）の直下未分類および設定期分け（Q1〜Q4）不一致を検出・一括移動する Find-ArchivePeriodMismatches / Invoke-ArchivePeriodNormalization（同名衝突スキップ・移動後空フォルダ自動清掃・Excel台帳パス自動追従）を実装。④ PhotoToolsMaster.ps1 の不整合チェックタブへ3項目横断診断と「アーカイブ年\\期仕分けを一括整理」ボタン・専用プレビュー確認ダイアログ・別プロセス非同期実行を追加し、tests/ModuleTestCases.ps1（10. PhotoToolsMaster）に回帰テストを追加。',
    files: [
      'common/MasterStageHelper.ps1',
      'PhotoToolsMaster.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/components/ToolFlowchartDiagram.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-59',
    phase: 'PhotoToolsMaster 作業完了後・アーカイブ切替時の「プロパティ Count が見つかりません」エラー修正',
    target: 'PhotoToolsMaster.ps1 で「作業完了後 (G:)」や「長期アーカイブ (J:, L:)」を選択した際に「フォルダスキャンに失敗しました: このオブジェクトにプロパティ \'Count\' が見つかりません」エラーが発生する不具合を解消。',
    summary:
      '① common/MasterStageHelper.ps1 の Get-MasterDirFileStemSet が HashSet[string] をそのまま return していたため、PowerShell 5.1 のパイプライン展開仕様により写真0枚フォルダで $null・写真1枚フォルダで単一文字列（[string]）へ展開され、Set-StrictMode 下の .Count 参照で例外が発生していた根本原因を特定。② 戻り値をパイプライン展開されない大文字小文字無視の Hashtable（@{}）へ変更し、フォルダ単位のステムキャッシュと $null 安全ガードを追加。③ PhotoToolsMaster.ps1 のスキャン例外表示へ発生ファイル名・行番号とログ出力を追加し、tests/ModuleTestCases.ps1（10. PhotoToolsMaster）に写真0枚・1枚の非連番サブフォルダ回帰テストを追加。',
    files: [
      'common/MasterStageHelper.ps1',
      'PhotoToolsMaster.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-58',
    phase: 'PhotoToolsMaster 3段階×3パス完全表示・アーカイブ年\\期再帰スキャン・段階移動＆戻す・3ルート子フォルダ名ズレ自動同期の実装',
    target: 'PhotoToolsMaster.ps1 で「作業完了後」「長期アーカイブ」を選んでも一覧が表示されない不具合を解消し、取込元・RAW・現像後の全3パス表示、3段階（H: ⇄ G: ⇄ J:, L:）の安全移動＆戻す操作、および3ルート間の子フォルダ名ズレ検出＆確認付き自動同期を実装。',
    summary:
      '① 共通エンジン common/MasterStageHelper.ps1 を新設し、3段階ルート定義（作業用=H: ImportRoot2/RawSaveRoot2＋G:現像後共有表示、作業完了後=G: ImportRoot1/RawSaveRoot/DevelopedRoot、長期アーカイブ=J: ImportArchiveRoot/DevelopedArchiveRoot＋L: RawArchiveRoot）およびアーカイブ配下の「YYYY年\\N期\\YYYY_MM_DD」最大3階層再帰スキャンを実装。② PhotoToolsMaster.ps1 を全3パス常時表示（一覧7列＋下部フルパス詳細バー＆エクスプローラー「開く」ボタン）へ刷新。③ 選択日付の段階移動（作業用H:→作業完了後G:→長期アーカイブJ:,L:）と逆方向へ戻す操作を別プロセス非同期（-EncodedCommand）＆事前衝突チェック＆異なるドライブ間コピー＋全ファイルサイズ検証後削除（Move-DirectoryCrossVolumeSafe）＋Excel台帳パス自動追従で実装（workflow/WorkflowStep5Helper.ps1 のクロスボリューム移動も同様に安全化）。④ 3ルート間の子フォルダ名ズレ検出と確認プレビュー付き自動同期（単日／全ステージ一括）を PhotoToolsMaster へ組み込み、手動リネームは DailyWorkflow.ps1 に分離統一。⑤ tests/ModuleTestCases.ps1（10. PhotoToolsMaster）に3段階スキャン・年\\期再帰・ズレ自動同期・往復移動・衝突ガード・横断診断のサンドボックス検証を追加。',
    files: [
      'common/MasterStageHelper.ps1',
      'PhotoToolsMaster.ps1',
      'workflow/WorkflowStep5Helper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/data/repairData.ts',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/components/ToolFlowchartDiagram.tsx',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-57',
    phase: 'DailyWorkflow Step2 / Step5 の未定義変数 $ScriptDir エラー修正 ＆ 非同期子プロセス実行の堅牢化',
    target: 'DailyWorkflow.ps1 で Step2（および Step5）を実行した際に「変数 \'$ScriptDir\' は、設定されていないために取得できません」エラーで停止する不具合を解消。',
    summary:
      '① workflow/DailyWorkflow.ps1 では作業フォルダ変数名が $WorkflowDir で定義されていたにもかかわらず、Step2・Step5 の別プロセス非同期実行ブロック内で未定義の $ScriptDir を参照していたため Set-StrictMode 下で例外が発生していた問題を修正（$ScriptDir = $WorkflowDir を明示定義し、Step2/Step5 ともに $WorkflowDir を参照するよう統一）。② 日本語パス・空白・引用符を含むフォルダ名でも引数崩れが起きないよう、別プロセス起動を -Command 文字列連結から UTF-16LE Base64 の -EncodedCommand 方式へ刷新し、子プロセス内でのロガー初期化・例外JSON返却・エラー原因の画面表示を追加。③ workflow/WorkflowStep2Helper.ps1 を日付フォルダ直下 RAW／写真情報.txt（1日1人撮影）および StrictMode 安全な配列ラップへ補強し、tests/ModuleTestCases.ps1（07. WorkflowHelpers）に検証を追加。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'workflow/WorkflowStep2Helper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-56',
    phase: '更新ツールの2次元配列返却不具合解消 ＆ テストケース 03 / 04 / 10 のエラー修正',
    target: 'TestManager.ps1 実行時に検出された 03. PhotoInfoHelper・04. SceneHelper・10. PhotoToolsMaster の3件のエラーおよび PhotoToolsUpdater.ps1 の単項カンマ返却による2次元配列化不具合を修正。',
    summary:
      '① updater/PhotoToolsUpdater.ps1 の Find-MatchingZipFiles・Merge-SettingsIniFile・Show-ObsoleteFileDeleteDialog が単項カンマ（return ,$sorted / return ,@()）で返却していたため、呼び出し側の @(...) ラップと重なって常に要素数1の2次元配列となり複数ZIP時の最新選択や0件判定が狂っていた問題をフラット配列返却へ修正。② common/SceneHelper.ps1 の Read-SceneFileRaw / Save-SceneFile に FolderPath・SceneFilePath エイリアスおよびファイル直接指定サポートを追加し、tests/ModuleTestCases.ps1 の引数名を正規化。③ tests/ModuleTestCases.ps1（03. PhotoInfoHelper）で空欄時は省略される仕様の【メモ】タグ検証用に Notes 初期値を設定して書込・読込双方を検証するよう修正。',
    files: [
      'updater/PhotoToolsUpdater.ps1',
      'common/SceneHelper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-55',
    phase: 'scene.txt 読込不具合（イベント名へのタグ混入）の根本修正 ＆ 更新ツール PhotoTools*.zip 最新自動選択対応',
    target: 'DailyWorkflow 等で scene.txt（【撮影区分】イベント／【催事・場所名】...）を読み込んだ際にイベント名へ「【撮影区分】イベント」が入ってしまう不具合、および PhotoToolsUpdater.ps1 で PhotoTools*.zip の最新ファイルが自動選択されない不具合を修正。',
    summary:
      '① common/SceneHelper.ps1 のタグ定義にあった文字コード誤記（撮=0x64AE が 0x64EE、所=0x6240 が 0x6245 になっていた問題）と【催事・場所名】タグの読込漏れ、および UTF-8 BOM（U+FEFF）除去漏れを修正。1行目フォールバック時にも【...】タグ行をイベント名へ誤代入しないガードと、旧文字コードで出力された既存 scene.txt の読込互換・自動修復を実装（DailyWorkflow.ps1 の撮影区分単独読込も改善）。あわせて common/PhotoInfoHelper.ps1 に潜在していた同種のタグ文字コード誤記も正規化＆旧タグ互換読込・自動修復を追加。② updater/PhotoToolsUpdater.ps1 の対象ファイル既定値・検索仕様を「PhotoTools*.zip（*部分が空白の PhotoTools.zip からタイムスタンプ・枝番・(1) 付きまで全て対象）」へ刷新し、旧設定（PhotoTools.zip）保存済み環境も自動で PhotoTools*.zip 検索へ移行して更新日時／作成日時の最も新しいZIPを確実に先頭選択するよう修正。③ tests/ModuleTestCases.ps1（03 / 04 / 10）に回帰テストを追加。',
    files: [
      'common/SceneHelper.ps1',
      'workflow/DailyWorkflow.ps1',
      'common/PhotoInfoHelper.ps1',
      'updater/PhotoToolsUpdater.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-54',
    phase: 'AIキャラ名判定の HTTP 404 モデル未検出エラー解消（利用可能モデル自動探索・フォールバック自己修復・WebException 展開修正）',
    target: 'CharacterLookupDialog.ps1 で「この画像でキャラ判定を実行」押下時に発生した (404) 見つかりません エラー（廃止モデル指定および MethodInvocationException ラップによるエラー詳細欠落）を根本修正。',
    summary:
      '① 既定モデルを現役推奨マルチモーダルモデル（gemini-4-hydrogen）へ刷新したうえで、既に data/ai_character_settings.json に旧モデル名（gemini-2.5-flash 等）が保存されている環境でも即座に動作するよう、404 応答時に GET /v1beta/models（0トークン・画像非送信）から利用可能な generateContent 対応モデルを優先順で自動検出し、再試行および ai_character_settings.json のモデル名を自動修復する機構を common/GeminiCharacterHelper.ps1 と editor/CharacterLookupDialog.ps1 に実装。② PowerShell 5.1 の GetResponse() 呼び出し時に WebException が MethodInvocationException.InnerException へ格納される仕様に対応（Resolve-WebExceptionFromError / Get-GeminiWebErrorInfo）し、「"0" 個の引数を指定して "GetResponse"...」の代わりに日本語の原因案内と API エラー詳細を表示するよう改善。③ editor/SettingsEditor.ps1 の「AIキャラ判定」タブに「モデル一覧を取得」ボタンを追加し、接続テスト時の 404 自動切替・保存にも対応。④ tests/ModuleTestCases.ps1（12. GeminiCharacterHelper）にモデル名正規化・例外展開・優先モデル選別の単体テストを追加。',
    files: [
      'common/GeminiCharacterHelper.ps1',
      'editor/CharacterLookupDialog.ps1',
      'editor/SettingsEditor.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-53',
    phase: 'テストケース 12. GeminiCharacterHelper の EXIF 除去検証における GDI+ JPEG 量子化テーブル除外修正',
    target: 'TestManager.ps1 の 12. GeminiCharacterHelper で GDI+ 標準の JPEG 量子化テーブル（0x5090 / 0x5091）が PropertyItems に含まれることにより発生したアサーション失敗（ModuleTestCases.ps1: 行489）を修正。',
    summary:
      'Windows GDI+ は全 JPEG 画像の PropertyItems に JPEG 圧縮用の量子化テーブル（0x5090: LuminanceTable / 0x5091: ChrominanceTable）を自動列挙するため、tests/ModuleTestCases.ps1 の EXIF 除去検証を「0x5090 / 0x5091 以外の EXIF/メタデータ ID が 0 件」かつ「出力 JPEG バイナリ内に Exif APP1 ヘッダが含まれないこと」の厳密検証へ修正。',
    files: [
      'tests/ModuleTestCases.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-52',
    phase: 'テストケース 11. MessageTemplateHelper の関数名・引数名不一致エラー修正および StrictMode 補強',
    target: 'TestManager.ps1 実行時に 11. MessageTemplateHelper で発生した Read-MessageTemplateStore 未定義エラー（ModuleTestCases.ps1: 行333）を解消。',
    summary:
      '① tests/ModuleTestCases.ps1 の 11. MessageTemplateHelper テストケースで誤記されていた関数名・引数名・キー名（Read-MessageTemplateStore → Get-MessageTemplateStore、-StorePath → -FilePath、MegaComments → MegaCommentPresets、ExpiryDate → GigaFileExpiry、Render-DeliveryMessage の -RecipientName / -RecipientXAccount / -RecipientXUrl / -MegaCommentText 引数）を common/MessageTemplateHelper.ps1 の実定義に合わせて全面修正。② common/GeminiCharacterHelper.ps1 の API 応答解析部を Set-StrictMode -Version Latest 下でも安全な PSObject.Properties 判定へ補強。',
    files: [
      'tests/ModuleTestCases.ps1',
      'common/GeminiCharacterHelper.ps1',
      'src/components/RepairReportTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-51',
    phase: '写真からのAIキャラクター名検索機能（6層漏洩対策・顔マスク・DPAPI暗号化キー保存・キャラ名（作品名）反映）の実装およびプレビュー全体最新同期',
    target: '被写体プロパティ（PhotoInfoEditor）から写真のキャラクター名・作品名を安全に調査・反映できるAIキャラ検索ダイアログと、SettingsEditor の「AIキャラ判定」設定タブ（5タブ構成）を新規実装。あわせて Web プレビューの全タブ・仕様書・フローチャート・確認項目を REV-51 へ完全同期。',
    summary:
      '① common/GeminiCharacterHelper.ps1 と editor/CharacterLookupDialog.ps1 を新規実装。事前プレビュー上でマウスドラッグによる顔・背景マスク（黒塗り／モザイク・1つ戻す・全消去）に対応し、マスク0箇所時は送信前に確認警告ダイアログを表示（後ろ姿や衣装アップ等で続行可）。② 送信前にメモリ上のみで Exif 向き補正＋新規24bppビットマップ再描画によるメタデータ（Exif/IPTC/XMP）完全除去と長辺縮小（既定640px・JPEG品質75）を実施し、一時ファイルをディスクへ一切書き出さない設計（個人情報・撮影日・Xアカウント・フォルダ名・ファイル名も一切未送信）。③ APIキーは Windows DPAPI（CurrentUser）で暗号化して data/gemini_api_key.dat へ保存（settings.ini・ZIP配布対象外、マスク入力、ログ非出力、x-goog-api-key ヘッダー送信）。editor/SettingsEditor.ps1 に5つ目の「AIキャラ判定」タブを追加し、Google Cloud 有料枠（学習不使用規約）確認チェック必須化・モデル選択・縮小サイズ・既定マスク種別・既定反映書式・0トークン接続テストを実装。④ editor/PhotoInfoEditor.ps1 の衣装・キャラ欄横に「写真からキャラ検索」ボタンを追加し、候補一覧（確度・根拠付き）から既定書式「キャラ名（作品名）」（ほか「キャラ名のみ」「作品名 / キャラ名」へ随時切替可）で反映可能に統合。⑤ tests/ModuleTestCases.ps1 に「12. GeminiCharacterHelper」オフライン自動テストを追加し、プレビュー全画面を最新化。',
    files: [
      'common/GeminiCharacterHelper.ps1',
      'editor/CharacterLookupDialog.ps1',
      'editor/SettingsEditor.ps1',
      'editor/PhotoInfoEditor.ps1',
      'tests/ModuleTestCases.ps1',
      'server.ts',
      'src/components/VerificationChecklistTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/ToolFlowchartDiagram.tsx',
      'src/components/VbNetMigrationPlanSection.tsx',
      'src/components/RepairReportTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-50',
    phase: '送付メッセージ作成機能（定型文・MEGAコメント・まとめ送付・送付済み連動）の実装およびプレビュー全体最新同期',
    target: '被写体プロパティ・日次ワークフロー・ギガファイル便完了画面の3箇所から起動できる送付メッセージ作成ダイアログと、SettingsEditor の「メッセージ定型文」設定タブを新規実装。あわせてWebプレビューの全タブ・件数・フローチャート・仕様書を最新構成へ完全同期。',
    summary:
      '① common/MessageTemplateHelper.ps1 と editor/MessageComposerDialog.ps1 を新規実装。初期本文は空欄で開き、ギガファイル便／MEGA のどちらか一方を選択して「メッセージを作成」押下で生成。MEGA選択時に未取得フォルダがあれば確認ダイアログ→MegaHelper実行→写真情報.txt＆Excel台帳へ書き戻しに対応。② {データリンク} は単一1人時は見出しなし、複数リンク／複数人時は「個撮リンク１」「複数リンク１＋次行に名前（キャラ名）（3名以上は、区切り）」で出力し、ギガファイル便はDLパスワード（入力時のみ）と保持期間（yyyy/MM/ddまで）を整形。③ MEGA選択時専用の共通コメント（長文・バランス・やわらかめ・最小限・なしの5プリセット＋自由編集）を搭載し、コピー後の「送付済み」一括更新（既定ON）を実装。④ editor/SettingsEditor.ps1 に4つ目の「メッセージ定型文」タブ（初期定型文リスト空・変数ボタン挿入・MEGAコメント管理）を追加し、data/message_templates.json を保護対象へ統合。⑤ PhotoInfoHelper（【DLパスワード】【保持期限】対応）・PhotoEditorLogic・GigaFileHelper・PhotoInfoEditor・DailyWorkflow・send_to_gigafile・ModuleTestCases（01〜11）およびプレビュー全画面を最新化。',
    files: [
      'common/MessageTemplateHelper.ps1',
      'editor/MessageComposerDialog.ps1',
      'editor/SettingsEditor.ps1',
      'editor/PhotoInfoEditor.ps1',
      'workflow/DailyWorkflow.ps1',
      'gigafile/send_to_gigafile.ps1',
      'common/PhotoInfoHelper.ps1',
      'common/PhotoEditorLogic.ps1',
      'common/GigaFileHelper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/VerificationChecklistTab.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/components/ToolFlowchartDiagram.tsx',
      'src/components/VbNetMigrationPlanSection.tsx',
      'src/components/FileExplorerTab.tsx',
      'src/components/RepairReportTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-49',
    phase: '写真情報.txt の【X】（アカウント名）と【X_URL】（URL）分離および既存データのアクセス時自動修正',
    target: 'これまで【X】欄にURLが出力されていた仕様を改訂し、【X】にはアカウント名（@ID）、新設の【X_URL】にURL（https://x.com/ID）を記載。既存ファイルもアクセス時に自動変換するよう対応。',
    summary:
      '① common/PhotoInfoHelper.ps1 の Write-PhotoInfoTxt を修正し、人物ブロックへ【X】(@アカウント名) と【X_URL】(https://x.com/...) を分離出力するよう変更。② Read-PhotoInfoTxt に【X_URL】読込と自動マイグレーションを実装し、既存の【X】にURLが記載されているファイルや【X_URL】未記載ファイルへ DailyWorkflow / PhotoInfoEditor / PhotoToolsMaster / SyncExcelFromTxt 等からアクセスしたタイミングで、元の最終更新日時を維持したまま新形式へ自動修正（読み取り専用時はスキップ安全継続）。③ gigafile/send_to_gigafile.ps1 にもアクセス時自動修正を追加し、ExcelHelper.ps1・ModuleTestCases.ps1・仕様書・確認項目(#19)を更新。',
    files: [
      'common/PhotoInfoHelper.ps1',
      'common/ExcelHelper.ps1',
      'gigafile/send_to_gigafile.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/SystemSpecTab.tsx',
      'src/components/VerificationChecklistTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-48',
    phase: '単独起動の PhotoTools 自動更新支援ツール（PhotoToolsUpdater.ps1 / StartPhotoToolsUpdater.vbs）の新規実装',
    target: 'ZIPダウンロード後の解凍・上書き・ブロック解除・不要ファイル整理を自動化する、本体非依存の単独更新支援 GUI ツールを新規作成。',
    summary:
      '① 完全自己完結型の WinForms GUI ツール updater/PhotoToolsUpdater.ps1 および黒画面ゼロ・ASCII専用ランチャー updater/StartPhotoToolsUpdater.vbs を新規実装（本体や common\\*.ps1 非依存のため別フォルダへ単体コピーしても動作）。② ブラウザ連番 (1)(2)... を同一ファイル名として認識し更新日時最新のZIPを自動選択する「選択」機能、GitHub リポジトリからの最新ブランチZIP自動取得（公開／PAT非公開両対応）、ZIP内パッケージルート自動判定（PhotoTools.zip / GitHub archive 両対応）、更新前の自動バックアップ（backup\\ 直近5世代保持）、settings.ini の既存値維持＋新規キー追記マージ／完全スキップ切替、data\\・backup\\・updater_settings.json 完全保護、自動ブロック解除（Unblock-File）、および不要ファイルのチェックボックス確認削除ダイアログを搭載。',
    files: [
      'updater/PhotoToolsUpdater.ps1',
      'updater/StartPhotoToolsUpdater.vbs',
      'src/components/VerificationChecklistTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '確認待ち',
  },
  {
    rev: 'REV-47',
    phase: '.NET 10（VB.NET）移行設計案の更新：ギガファイル便送信ツールの単独 EXE 分離',
    target: 'ギガファイル便送信を単独でも利用できるよう、PhotoTools 本体（PhotoTools.exe）とは独立した実行プロジェクト（PhotoTools.GigaFile → GigaFileUploader.exe）へ分離する設計へ改訂。',
    summary:
      'VbNetMigrationPlanSection.tsx のソリューション構成・CLI起動ルーティング・Phase 3 モジュール対応表を更新し、PhotoTools.GigaFile（GigaFileUploader.exe）を独立プロジェクトとして定義。PhotoTools 本体や settings.ini が無い環境でも汎用送信でき、対象フォルダに 写真情報.txt がある場合のみ自動命名・URL自動記録が連動する設計へ整理。',
    files: [
      'src/components/VbNetMigrationPlanSection.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-46',
    phase: '.NET 10（VB.NET / Windows Forms）移行設計・構成案の策定とプレビュー掲載',
    target: '現行 PowerShell 版（phototools/）には一切触れず、並行検討用の .NET 10（VB.NET）移行設計書（ソリューション構成・単一EXE起動ルーティング・データ互換方針・3段階移行ロードマップ）を作成。',
    summary:
      '① Core / App / Tests の3層分離ソリューション構成（PhotoTools.Core / PhotoTools.App / PhotoTools.Core.Tests）、BAT・VBS・黒画面を撤廃する単一 PhotoTools.exe のCLI引数ルーティング設計、settings.ini・写真情報.txt・履歴JSON・Excel台帳（OpenXML）の100%データ互換方針、およびPhase 1〜3の段階的移行対応表を VbNetMigrationPlanSection.tsx として実装。② 「全体仕様・図解」タブ上部に切替ボタンを追加し、現行仕様・フローチャートと .NET 10 (VB.NET) 移行設計案を切り替え閲覧可能に統合。',
    files: [
      'src/components/VbNetMigrationPlanSection.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-45',
    phase: '修復レポートの整理（不具合解析・修復一覧の削除）および変更履歴 REV-41〜REV-45 の最新化',
    target: '「修復レポート」タブから不要な「不具合解析・修復一覧」を削除し、修正箇所・変更履歴を最新リビジョンまで完全同期。',
    summary:
      '① 修復レポート画面（RepairReportTab.tsx）から「不具合解析・修復一覧」セクションおよび未使用の REPAIR_ITEMS データを削除し、キーワード絞り込み検索ボックスを「修正箇所・変更履歴」ヘッダーへ移設。② REV-40 で停止していた変更履歴に REV-41〜REV-45 を追記し、レポート上部のリビジョン表記も最新履歴へ自動連動するよう改修。',
    files: [
      'src/components/RepairReportTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-44',
    phase: 'ツール関係性フローチャート図解の実装および配布フォルダ名の phototools への統一',
    target: 'プレビュー「全体仕様・図解」タブに全ツールの連携関係を示すインタラクティブなフローチャートを追加し、作業・配布フォルダ名を phototools_fixed から phototools へ統一。',
    summary:
      '① 5層構造のSVGフローチャート（ToolFlowchartDiagram.tsx）を新規実装し、用途別フォーカス切替（全体・日常撮影〜アーカイブ・Master/設定/テスト・MEGA/ギガファイル便/台帳）、ノード選択時の呼び出し元／呼び出し先ハイライト、および対象ソースコードへの直接ジャンプ機能を追加。② フォルダ名を phototools_fixed から phototools へリネームし、server.ts のAPIルート・ZIPファイル名（PhotoTools.zip）・各種参照および不要スクリプトを整理。',
    files: [
      'src/components/ToolFlowchartDiagram.tsx',
      'src/components/SystemSpecTab.tsx',
      'src/App.tsx',
      'server.ts',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-43',
    phase: '設定ファイル編集GUI（SettingsEditor.ps1）の実装および PhotoTools Master からの起動連携',
    target: 'settings.ini および各種履歴JSONを画面上から安全に編集できるGUIツールを新規作成し、Master画面からワンクリックで呼び出せるよう統合。',
    summary:
      '① common/ConfigHelper.ps1 に settings.ini 保存関数 Save-PhotoToolsSettingsIni を追加。② 3タブ構成の WinForms 設定編集画面（editor/SettingsEditor.ps1：フォルダ／ファイル参照＋存在チェック付きパス設定、アーカイブ期分け・拡張子・MEGA設定、settings.ini／scene_history.json／x_history.json 直接編集＋OS登録ランチャー）を実装。③ PhotoToolsMaster.ps1 ヘッダーに「設定編集 (settings.ini 等)」ボタンを配置し、編集終了後に最新設定を即時再読込するよう連携。テストおよび確認項目（#17）も追加。',
    files: [
      'common/ConfigHelper.ps1',
      'editor/SettingsEditor.ps1',
      'PhotoToolsMaster.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/VerificationChecklistTab.tsx',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-42',
    phase: '開発サーバーのプレビューアクセス許可設定（Vite 8 allowedHosts 対応）',
    target: 'Vite 8 環境におけるプレビューURLからのアクセスブロック（HTTP 403）を解消。',
    summary:
      'vite.config.ts（allowedHosts: true as const）および server.ts（allowedHosts: true）を設定し、プレビュー用ホストからのアクセスが正常に HTTP 200 で応答するよう修正。',
    files: [
      'vite.config.ts',
      'server.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-41',
    phase: '1日1人撮影時の「日付フォルダ直下 写真情報.txt」対応および周辺不具合の修正',
    target: 'サブフォルダを切らずに1日1人分を撮影した場合に、日付フォルダ（YYYY_MM_DD）直下へ直接 写真情報.txt を設定・運用できるよう全面対応。',
    summary:
      '① DailyWorkflow.ps1・PhotoInfoEditor.ps1・OpenFromProtocol.ps1・PhotoToolsMaster.ps1・SyncExcelFromTxt.ps1・ExcelHelper.ps1・send_to_gigafile.ps1 を拡張し、日付フォルダ直下の 写真情報.txt の編集・ツリー表示・Excel台帳同期・ギガファイル便送信に対応。② あわせて WorkflowStep3Helper.ps1 のメタデータtxt誤移動除外、ExcelHelper.ps1 の RelPath 日付二重化と Persons プロパティ判定バグ、send_to_gigafile.ps1 のファイル名生成時の日付重複を修正し、テストおよび確認項目（#16）を追加。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'editor/PhotoInfoEditor.ps1',
      'common/OpenFromProtocol.ps1',
      'common/ExcelHelper.ps1',
      'workflow/SyncExcelFromTxt.ps1',
      'PhotoToolsMaster.ps1',
      'gigafile/send_to_gigafile.ps1',
      'workflow/WorkflowStep3Helper.ps1',
      'tests/ModuleTestCases.ps1',
      'src/components/VerificationChecklistTab.tsx',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-40',
    phase: 'PhotoTools Master 総合マスター管理ツール（PhotoToolsMaster.ps1 & StartPhotoToolsMaster.bat）の実装完了',
    target: '相談終了に伴い、上位マスター管理ツール「PhotoTools Master」のバックエンド実ファイル（PhotoToolsMaster.ps1）および専用ランチャー（StartPhotoToolsMaster.bat）を新規実装。',
    summary:
      '① 独立したマスター司令塔として動作する PhotoTools Master（PhotoToolsMaster.ps1）を実装。作業用・完了後・アーカイブのタブ切替式オンデマンドスキャン、日付スコープ選択からの DailyWorkflow 起動、複数ルート間の不整合診断チェッカー、および ExcelHelper.ps1 による台帳セルフヒーリング（自動補完・仮登録行の自動正規化）を完全網羅。② 起動用バッチ StartPhotoToolsMaster.bat を追加。',
    files: [
      'phototools/PhotoToolsMaster.ps1',
      'phototools/StartPhotoToolsMaster.bat',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-39',
    phase: '「取込後」「現像後」の子フォルダ名変更に対応する「子フォルダ名・構造の同期化（リネーム追従）」機能の設計仕様策定・追加',
    target: 'Step 2 以降にモデル名やスタジオ名等に合わせてサブフォルダ名（01 ➔ 01_モデル名等）を変更した際、取込後・現像後・RAWフォルダ間で名前を自動で同期・リネームする仕組みの設計仕様を PhotoTools Master & 将来拡張ロードマップへ統合。',
    summary:
      '① ステップ2以降の運用において、取込後または現像後フォルダ側で子フォルダ名が変更された場合に、他のルート（RAWフォルダやもう片方のフォルダ）の対応サブフォルダ名も自動追従して一括リネーム・同期する「子フォルダ名・構造の同期化（リネーム追従）」の設計仕様を策定。② プレフィックス番号（01, 02...）または内部マニフェストによる紐づけにより、Step 3 の自動振分や Step 4 の統合比較がフォルダ名変更後も一切破綻しない堅牢な設計へ統合。',
    files: [
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-38',
    phase: 'ギガファイル便ツールのカスタムファイル名入力追加および今後の検討・保留機能（写真情報.txt連携・子フォルダ一括リスト出力）の仕様策定・記載',
    target: 'send_to_gigafile.ps1 に出力ファイル名（任意）入力テキストボックスを実装。さらにユーザー要望に基づく今後の検討・保留機能（写真情報.txtからの命名規則自動化、子フォルダ一括分割アップロード＆リスト出力、写真情報.txtへのURL自動記録、チェックボックスによる有効無効選択）を仕様書（SystemSpecTab.tsx）および履歴レポートへ明記。',
    summary:
      '① ギガファイル便自動アップロードツール（send_to_gigafile.ps1）に任意のカスタムファイル名入力欄を追加し、入力時はその名前（.zip）でアップロード・ZIP生成を行う仕様へ拡張。② ユーザー様よりご提案いただいた「写真情報.txt連携による自動命名（日付_イベント名_名前_キャラ名）」「子フォルダごとの一括分割＆リスト出力」「写真情報.txtへのURL自動記録」「各機能のチェックボックス選択式」についての将来的な検討・保留仕様を SystemSpecTab.tsx および repairData.ts に正式記載。',
    files: [
      'phototools/gigafile/send_to_gigafile.ps1',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-37',
    phase: 'Step4 フォルダ別ファイル比較ダイアログへの取込元・現像側ファイルパス表示および「フォルダを開く」ボタンの追加',
    target: 'WorkflowStep4Helper.ps1 の Show-WorkflowStep4Dialog に、取込元フォルダフルパス（$ImportDateFolder）および現像側フォルダフルパス（$devDir）の表示ラベルと、その右側にそれぞれのフォルダをエクスプローラで開くボタン（「取込元を開く」「現像側を開く」）を追加。',
    summary:
      '① Step4 ダイアログの上部に「取込元フォルダ：」および「現像側フォルダ：」のフルパスラベルを配置。② 各パスの右隣に「取込元を開く」「現像側を開く」ボタンを配置し、ワンクリックで該当フォルダ（存在しない場合は自動作成して）をエクスプローラでオープンできるように改善。③ TreeView や他のコントロールの配置座標も自動調整。',
    files: [
      'phototools/workflow/WorkflowStep4Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-36',
    phase: 'Step4 キャノンカメラ命名規則（8文字ベース名一致）対応および全 .ps1 スクリプトの UTF-8 BOM + CRLF 再正規化',
    target: 'WorkflowStep4Helper.ps1 の Get-CoreImageName 関数を拡張し、キャノンカメラのファイル命名規則（例: IMG_2650.JPG とカメラ内現像の IMG_2650_1.JPG 等、先頭8文字が一致するものを同一写真とみなす）に対応。また phototools 配下の全 .ps1 スクリプトファイルを UTF-8 BOM付き + CRLF へ一括再正規化し、モジバケおよびパーサエラーを完全解消。',
    summary:
      '① キャノンカメラの場合、元画像が IMG_2650.JPG、カメラ内現像によるコピーが IMG_2650_1.JPG のように連番が付くため、WorkflowStep4Helper.ps1 の Get-CoreImageName で先頭8文字（Length >= 8 の場合 Substring(0, 8)）をベース写真名として正規化するように改善。これにより「重複なし」となってしまっていたケースを解消し、正しく現像済み重複として一括削除対象に認定。② 全 .ps1 ファイルの文字コードを UTF-8 BOM（\uFEFF）＋ CRLF（\r\n）に再エンコードし、ログやパーサにおけるモジバケ・構文エラーの懸念を完全に払拭。',
    files: [
      'phototools/workflow/WorkflowStep4Helper.ps1',
      'src/components/SystemSpecTab.tsx',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-35',
    phase: 'Step3 監視モードにおける保留ファイルの重複チェック抑制および保留理由の明記',
    target: 'WorkflowStep3Helper.ps1 の FileCache に保留ステータスと理由（RAW参照なし、同名ファイル存在など）を保持させ、未変更ファイルの重複チェック・ログスパムを完全に抑制。また保留リスト出力時に詳細な保留理由を記載。',
    summary:
      '① 監視モード時、未変更のまま保留となっているファイルが1秒ごとに繰り返しチェック・ログ出力されてしまう問題を解消するため、FileCache にステータス（Pending/Sorted）および保留理由をキャッシュし、変更がない限り再チェックをスキップ。② 保留リスト出力時に具体的な保留理由（「RAW参照なし」や「移送先に同名ファイルが存在するためスキップ（上書きオフ）」等）を明確に記載。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-34',
    phase: 'Step3 現像済みJPEG自動振分における「同名ファイル上書き」チェックボックスの追加および起動時監視OFFのデフォルト化',
    target: 'WorkflowStep3Helper.ps1 に「移動先に同名ファイルがある場合上書きする」チェックボックス（$chkOverwrite）を追加し、ダイアログ起動時のデフォルト状態を「監視 OFF」に変更',
    summary:
      '① Step3 進捗GUI内に「移動先に同名ファイルがある場合上書きする」チェックボックスを配置（デフォルト有効）。② チェック状態に応じて自動/手動振分時の上書き有無を切り替え可能に。③ ダイアログ起動時のデフォルト初期状態を「監視 OFF」に変更し、誤動作を防止。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-33',
    phase: 'Step3 現像済みJPEG自動振分における既存ファイル上書き移動および保留（未振分）ファイル管理機能の実装',
    target: 'WorkflowStep3Helper.ps1 の振分処理で移動先にファイルが存在する場合も -Force で強制上書きするように変更し、自動/手動振分時の未振分ファイルを「保留」として1ファイル1行でログ出力・解除管理',
    summary:
      '① 移送先に既にファイルが存在する場合でもスキップせず -Force で強制上書き移動するように改善。② 自動振分（監視モード）時、RAW参照が見つからず未振分となったファイルを「保留」として蓄積。③ 「監視 OFF」ボタン押下時に保留されていたすべてのファイルを1ファイル1行ずつ詳細にログ表示してクリア。④ 「今すぐ振分を実行」時も同様に処理完了後に未振分・保留ファイルを1ファイル1行ずつログ出力。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-32',
    phase: 'Step3 現像済みJPEG自動振分における詳細チェックログおよびフルパス表示の追加',
    target: 'WorkflowStep3Helper.ps1 の自動振分・監視ロジックに個別ファイルのRAW参照検索結果・移動元→移送先詳細ログおよびダイアログ上部のフルパス表示を追加',
    summary:
      '① Step3 ダイアログ上部の「対象日付フォルダ」の下に「振分対象フォルダフルパス：」および「比較先RAWフォルダフルパス：」の2行を追加。② JPGファイルごとにRAW参照の有無や発見場所を詳細にログ出力。③ 移動実行時に「対象ファイル：（ファイル名）　移動元：（移動元フォルダ）→移送先：（移送先フォルダ）」形式（日付以降の相対パス表記）でウィンドウ内ログに明確に出力。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-31',
    phase: 'Step4 フォルダ別ファイル比較・統合リスト表示 ＆ 現像済み取込ファイル一括削除機能の刷新',
    target: 'WorkflowStep4Helper.ps1 の TreeView 比較表示を「現像側 vs 取込元」の統合行形式（現像側：ファイル名 ➔ 取込元：ファイル名）へ高度化',
    summary:
      '① 左右別々に分かれていたツリーノードを、ファイル名一致で「現像側：ファイル名 ➔ 取込元：ファイル名」形式へ統合（片側のみの場合は「なし」と表示）。② ファイル名の最後に「_1」等の連番やスペースが伴う場合もコア名が同一なら同一ファイルとみなす正規化（Get-CoreImageName）を導入。③ 全体集計および各フォルダ単位での現像側・取込元・重複件数を明示。④ 現像済み重複判定となった取込元側ファイルのみを一括削除可能とし、MessageBox の文字列引数による System.Object[] エラーを Show-MsgBox ラッパーにより完全解消。',
    files: [
      'workflow/WorkflowStep4Helper.ps1',
      'common/LogHelper.ps1',
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-30',
    phase: 'Step4 重複JPG削除ダイアログの「フォルダ別ツリー比較（現像側 vs 取込元）」への高度化',
    target: 'WorkflowStep4Helper.ps1 に TreeView 比較表示（現像側ファイル群 ＆ 取込元ファイル群の対比・重複自動チェック）を実装',
    summary:
      '① Step4（重複JPG削除）のダイアログを従来のシンプルリストから、フォルダごとの「TreeView 比較表示」へ大幅アップグレード。② 各フォルダ階層の下に「[現像側]」ファイル群（現像済み）と「[取込元]」ファイル群（取込データ）を並べて表示。③ 現像側とファイル名が一致する重複JPGは取込元側で自動的にチェックボックスがオンになり、ワンクリックで重複する取込元ファイルを安全に選択削除可能。',
    files: [
      'workflow/WorkflowStep4Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-29',
    phase: 'Step3 実行成功確認',
    target: 'ユーザーによる実機での Step3（GUI・1秒監視モード・移動ファイルログ表示・ON/OFFボタン）の正常動作確認',
    summary:
      '実機にて DailyWorkflow の Step3（現像後自動振分GUI・1秒監視モード・個別ON/OFFボタン・リアルタイム移動ログ表示）がエラーなく完全に正常動作することを確認。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-28',
    phase: 'Step3 監視モード実行中における移動ファイル詳細のウィンドウ内リアルタイムログ表示の実装',
    target: 'WorkflowStep3Helper.ps1 の1秒監視タイマーの Invoke-WorkflowStep3 呼び出しに LogCallback ($script:AddLog) を連携',
    summary:
      'Step3 の1秒自動振分タイマー処理（監視モード）において、これまで `$null` を渡して抑制していたログコールバックを `$script:AddLog` へ変更。これにより、監視モード中の1秒おきの自動振分によってファイルが移動された際にも、移動したファイル名や完了件数がウィンドウ内の進捗ログ（ListBox）へリアルタイムで表示されるように改善。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-27',
    phase: 'Step3 1秒おき自動振分・個別「監視ON」「監視OFF」ボタン（状態による有効/無効制御）の実装',
    target: 'WorkflowStep3Helper.ps1 の監視タイマーを1秒おきの自動振分実行に刷新し、個別ON/OFFボタンと排他制御を追加',
    summary:
      '① Step3 進捗GUI内に個別の「監視 ON」ボタンと「監視 OFF」ボタンを配置。② 状態に応じてアクティブな方のボタンを無効化（Enabled = $false）し、直感的なON/OFF状態を明示。③ 監視モードON時は1秒ごとに定期的に自動振分処理（Invoke-WorkflowStep3）を実行し、状態切り替え時および振分実行時はウィンドウ内ログリストへリアルタイムにフィードバック出力。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-26',
    phase: 'Step3 監視モードのボタン式 ON/OFF 切替（1秒間隔監視）およびログ通知の実装',
    target: 'WorkflowStep3Helper.ps1 に監視モード切り替えボタンを追加し、1秒タイマー（1000ms）とウィンドウ内ログ表示を実装',
    summary:
      '① Step3 進捗GUI内に「監視モード: ON / OFF」を切り替えるトグルボタンを配置。② 監視間隔を1秒単位（1000ms）へ設定し、新着ファイルを高速に検知。③ 監視モードの有効化・無効化（ON/OFF）が切り替わった際に、ウィンドウ内の進捗ログ（ListBox）へ状態変更メッセージがリアルタイムで表示されるよう実装。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-25',
    phase: 'PowerShell 5.1 BeginInvoke デリゲート構文エラーの解消',
    target: 'WorkflowStep3Helper.ps1 の BeginInvoke 呼び出しを汎用非ジェネリック [Action] デリゲートへ修正',
    summary:
      'Step3 GUI 起動時に発生していた BeginInvoke のジェネリック構文エラー（「関数パラメータ一覧に \")\" が存在しません」）を解消するため、WorkflowStep3Helper.ps1 内の UI スレッドディスパッチ処理を PowerShell 5.1 完全互換の [Action] デリゲート呼び出しへ修正。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-24',
    phase: 'Step3 現像後振分 の専用GUI化・進捗リスト表示・監視モード（Watch Mode）の実装',
    target: 'WorkflowStep3Helper.ps1 に Show-WorkflowStep3Dialog GUI（リアルタイムログ表示・監視モードトグル）を追加',
    summary:
      '① Step3（現像済みJPEG自動振分）を実行した際に、コンソール処理ではなく専用の進捗確認GUI（Show-WorkflowStep3Dialog）が起動するよう改修。② GUI内には振分・監視の進捗がリアルタイムで流れるスクロール対応ログリスト（ListBox）を配置。③ ファイルシステム監視（FileSystemWatcher）による「ファイル監視モード」を有効化し、現像後フォルダに新着JPEG画像が追加された際に自動検知してリアルタイムに自動振分を実行する機能を追加。',
    files: [
      'workflow/WorkflowStep3Helper.ps1',
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-23',
    phase: 'Step2 実行成功確認',
    target: 'ユーザーによる実機での Step2（RAW複製移動）の正常動作確認',
    summary:
      '実機にて DailyWorkflow の Step2（RAW複製移動）がエラーなく正常に完了したことを確認。',
    files: [
      'workflow/WorkflowStep2Helper.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-22',
    phase: 'Step1 実行成功確認・エクセルファイル確認フェーズへ移行',
    target: 'ユーザーによる実機での Step1 仕分けフォルダ作成の正常動作確認',
    summary:
      '実機にて DailyWorkflow の Step1（仕分けフォルダ作成）がエラーなく正常に完了したことを確認。次はご要望の「エクセルファイルの確認」フェーズへ移行。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-21',
    phase: 'GUI起動時の黒いコマンド画面（黒い枠）の完全非表示化',
    target: 'StartDailyWorkflow.bat および MakePhotoInfo.bat を LaunchHidden.vbs（wscript経由・STA+Hidden）へ移行',
    summary:
      'DailyWorkflow 起動時に黒いコンソール枠（コマンドプロンプト画面）が残留していた問題に対し、既存の LaunchHidden.vbs（wscript.exe 経由で -STA および -WindowStyle Hidden を付与して非表示起動するVBScriptヘルパー）を経由するようバッチランチャーを修正。これにより、バックグラウンドでの黒い枠の残留を完全に解消しつつ、WinForms 必須の -STA スレッドモデルを維持。',
    files: [
      'StartDailyWorkflow.bat',
      'MakePhotoInfo.bat',
      'common/LaunchHidden.vbs',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-20',
    phase: 'DailyWorkflow パス判定時の正規表現エスケープエラー解消',
    target: 'DailyWorkflow.ps1 の -imatch 文字列リトルのバックスラッシュ不正エスケープ（\写 等）を Test-IsSameOrSubPath および -like へ変更',
    summary:
      'DailyWorkflow.ps1 起動時に発生していた「認識されないエスケープ シーケンス \\写 です」エラー（PowerShell の -imatch がバックラッシュを含むパス文字列 "J:\\写真2\\現像後" を正規表現として誤解釈し不正エスケープ扱いしていた問題）を解消するため、当該箇所を Test-IsSameOrSubPath 関数および -like 演算子による安全なパス比較へ全面修正。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-19',
    phase: '全 .ps1 / .ini ファイルの UTF-8 BOM付き + CRLF 再正規化（構文エラー・文字化け完全解消）',
    target: 'phototools 配下の全スクリプトファイルの文字コード・改行コード一括正規化',
    summary:
      'DailyWorkflow.ps1 編集時に発生した文字コードの不一致による PowerShell 5.1 パーサ構文エラー（「メソッド呼び出し内に \")\" が存在しません」および日本語文字化け）を解消するため、phototools 配下のすべての .ps1 および .ini ファイルを明示的な UTF-8 BOM（\\uFEFF）付き ＋ CRLF（\\r\\n）へ一括再正規化。これにより TestManager によるテストスイートも全て正常にパス。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-18',
    phase: 'PowerShell 5.1 WinForms 必須 -STA スレッドモデルの導入とサイレント終了対策',
    target: '全バッチランチャー（.bat）への -STA フラグ追加および pause 追加',
    summary:
      '① Windows PowerShell 5.1 環境での Windows Forms GUI（DailyWorkflow / PhotoInfoEditor 等）起動時にマルチスレッドアパートメント（MTA）モードによるサイレント終了（ログもエラーも出ずに即終了）が発生していた原因を特定し、全バッチランチャー（StartDailyWorkflow.bat 等）に -STA （Single Threaded Apartment）フラグを明示追加。② バッチ末尾に pause を追加し、万一のエラー時にもコマンドプロンプトが保持されてエラー内容や出力ログを確認できるように改善。',
    files: [
      'StartDailyWorkflow.bat',
      'SyncExcelFromTxt.bat',
      'RunTestManager.bat',
      'MakePhotoInfo.bat',
      'RegisterContextMenu.bat',
      'RegisterProtocol.bat',
      'UnblockFiles.bat',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-17',
    phase: 'DailyWorkflow 起動時サイレント終了防止・例外ハンドリング強化',
    target: 'DailyWorkflow.ps1 グローバル try-catch ブロック実装（起動時エラーのダイアログ表示化）',
    summary:
      '① DailyWorkflow.ps1 の全初期化・起動プロセスをグローバル try-catch で包括し、万一のパス解決・Config読込・WinForms起動時の例外発生時にもスクリプトがサイレント終了（何も表示されず終了）せず、エラーメッセージ・発生行番号・スタックトレースが詳細にポップアップ表示されるよう改善。② パス解決フォールバックを強化。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-16',
    phase: '実機表示改善・GUIかぶり解消＆RAWフォルダ状態同期完了',
    target: 'DailyWorkflow GUI 垂直座標の再配置（かぶり完全解消）、TxtRawFolder 状態同期実装',
    summary:
      '① DailyWorkflow.ps1 のコントロール垂直座標（対象日付 Y=12、カメラ取り込み元 Y=44、RAWフォルダ Y=76、現像後フォルダ Y=108、バッジ Y=140、シーン設定 Y=166、ツリー Y=310、アクションボタン Y=518、Stepボタン Y=558、ログ Y=604）を完全に再計算し、表示かぶりや項目消失を完全解消。② Refresh-LinkedFoldersUIState 内に TxtRawFolder の状態反映（実在時は実パス、未存在時は削減済メッセージ）を実装。③ 修正進捗レポート（repairData.ts）へ進捗を常時明記。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'src/data/repairData.ts',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-15',
    phase: '実機表示改善・RAW探索ルーティング最適化',
    target: 'DailyWorkflow GUI 座標調整（表示かぶり解消）、変更ボタン撤去＆RAWフォルダ常時表示、現像後パス連動RAW探索切替',
    summary:
      '① DailyWorkflow.ps1 のコントロール配置座標を調整し、対象日付ヘッダーとカメラ取り込み元テキストボックスの表示かぶりを完全解消。② 不要となった「取込元変更…」「現像後変更…」ボタンを撤去し、新たに「RAWフォルダ」表示欄（TxtRawFolder）を追加。③ 現像後フォルダのパス（G:\写真\現像後 vs J:\写真2\現像後）に応じて、RAWデータの探索先（H:\写真作業用\作業用RAW または G:\写真raw vs L:\ / RawArchiveRoot）を自動切り替えるスマート探索ロジックを実装。',
    files: [
      'workflow/DailyWorkflow.ps1',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-14',
    phase: '新規改修・テスト強化・実機確認完了',
    target: 'RawSaveRoot2・ImportArchiveRoot 導入、Excelハイパーリンク化、テストログ自動保存、ZIPタイムスタンプ、全.ps1 UTF-8 BOM化',
    summary:
      '① RawSaveRoot2（H:\\写真作業用\\作業用RAW）および ImportArchiveRoot（J:\\写真2\\eos）を ConfigHelper / settings.ini に完全統合し仕分け元に応じた動的切替を実装。② Excel管理台帳（写真管理一覧.xlsx）の「取込フォルダ」「RAWフォルダ」「現像後フォルダ」列を通常・アーカイブ実在パスに基づくハイパーリンク式へ対応。③ ZIPダウンロードに発行日時（PhotoTools_Fixed_YYYYMMDD_HHMMSS.zip）を自動付与。④ TestManager.ps1 実行時に test_run_*.log / test_error_*.log を data\\logs\\ へ自動保存。⑤ 全 .ps1 ファイルを UTF-8 BOM付き + CRLF へ再エンコードし PowerShell 5.1 パーサ構文エラーを完全解消。',
    files: [
      'common/ConfigHelper.ps1',
      'common/ExcelHelper.ps1',
      'workflow/WorkflowStep2Helper.ps1',
      'workflow/WorkflowStep5Helper.ps1',
      'tests/TestManager.ps1',
      'server.ts',
      'settings.ini',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-13',
    phase: '新規改修・実機確認完了（DailyWorkflow）',
    target: '取込元・現像後の両フォルダ選択＆日付自動紐づけ／データ削減（取込・RAW無し）対応',
    summary:
      'DailyWorkflow の画面上部で「カメラ取り込み元」と「現像後フォルダ」を両方個別に選択・表示できるよう改修（同一日付キー YYYY-MM-DD による自動紐づけ）。TreeView による日付階層表示、scene.txt A/Bパターン設定、ダブルクリックでの被写体プロパティ起動、および取込・RAWデータが存在しない削減環境下でも現像後基準で安全に動作するフォールバックを実装。',
    files: [
      'workflow/DailyWorkflow.ps1',
      'workflow/WorkflowStep3Helper.ps1',
      'workflow/WorkflowStep4Helper.ps1',
      'workflow/WorkflowStep5Helper.ps1',
      'common/PhotoEditorLogic.ps1',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-12',
    phase: '実機確認完了（PhotoInfoEditor）',
    target: 'X名前取得の StrictMode .Count 対策＆デバッグファイル検証・画面直接表示',
    summary:
      'Set-StrictMode -Version Latest 下で配列/スカラー混在や非コレクション参照時に発生していた「プロパティ Count が見つかりません」エラー対策として、PhotoInfoEditor（Ensure-PersonsList 導入・RelatedFolders / RemainingArgs の @(...).Count 統一）、XHelper / SceneHelper / PhotoInfoHelper / PhotoEditorLogic の全配列 .Count・IDictionary 判定を全面補強。併せて LogHelper にディレクトリ強制生成・書込実在チェック（[System.IO.File]::Exists）および %TEMP%\\PhotoTools_logs フォールバックを追加し、さらにエラー発生時はログファイルを開く前でも原因箇所が即特定できるよう「発生箇所（ファイル:行番号）・コード・スタック」をエラーダイアログ本体へ直接表示するよう改善。',
    files: [
      'common/LogHelper.ps1',
      'common/XHelper.ps1',
      'common/SceneHelper.ps1',
      'common/PhotoInfoHelper.ps1',
      'common/PhotoEditorLogic.ps1',
      'editor/PhotoInfoEditor.ps1',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-11',
    phase: '実機確認完了（DailyWorkflow / PhotoInfoEditor）',
    target: 'scene.txt 2パターン対応・PhotoInfoEditor ReadOnly化・DailyWorkflow 階層TreeView化 & x_history自動生成',
    summary:
      '① SceneHelper / PhotoEditorLogic：深階層サブフォルダからも日付直下（パターンA）または子フォルダ直下（パターンB）の scene.txt のみを参照するよう修正（エディタ保存時の自動 scene.txt 作成を廃止）。② PhotoInfoEditor：イベント/併せ/スタジオ/場所欄を ReadOnly（選択コピー可・入力不可）へ変更し、scene.txt 未登録時は DailyWorkflow を呼び出す制御を追加。③ DailyWorkflow：取り込み元コンボを廃止して選択フォルダから自動判定（Step1・2はカメラ取り込み元1/2のみ実行可）、開いた日付以下の階層TreeView（写真情報有＝名前・キャラ名・送付済みか／複数人は階層表示／無＝フォルダ名のみ／ダブルクリックで被写体プロパティ起動）、および日付直下／子直下 scene.txt 配置設定・登録を実装。④ XHelper / パッケージ構成：x_history.json を配布パッケージから除外し、未存在時は空配列 [] で自動生成するよう修正。',
    files: [
      'common/SceneHelper.ps1',
      'common/PhotoEditorLogic.ps1',
      'common/XHelper.ps1',
      'editor/PhotoInfoEditor.ps1',
      'workflow/DailyWorkflow.ps1',
      'workflow/WorkflowStep1Helper.ps1',
      'workflow/WorkflowStep2Helper.ps1',
      'common/ConfigHelper.ps1',
      'settings.ini',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-10',
    phase: '実機確認対応',
    target: '「データ送付済み」チェック・Excel同期＆黒画面の完全非表示化',
    summary:
      '写真情報.txt の【データ送付状況】に明示された「未送付」がギガファイル便URL存在時に「送付済」へ自動上書きされてしまう不具合を修正し、テキスト・Excel台帳（データ送付状況列）ともに表記を「送付済み／未送付」へ統一（既存Excel列名の別名移行対応含む）。さらに Windows 11 ターミナル対策として LaunchHidden.vbs（wscript経由）および CreateNoWindow=$true 起動を導入し、プロパティ表示中の黒いコマンド画面を完全に非表示化。',
    files: [
      'editor/PhotoInfoEditor.ps1',
      'common/PhotoInfoHelper.ps1',
      'common/PhotoEditorLogic.ps1',
      'common/ExcelHelper.ps1',
      'common/LaunchHidden.vbs',
      'MakePhotoInfo.bat',
      'RegisterContextMenu.bat',
      'workflow/DailyWorkflow.ps1',
      'common/OpenFromProtocol.ps1',
    ],
    status: '検証済',
  },
  {
    rev: 'REV-09',
    phase: '実機確認対応',
    target: 'X表示名取得時の文字化け（UTF-8デコード修正）',
    summary:
      'PowerShell 5.1 の Invoke-RestMethod / Invoke-WebRequest が charset 未指定の JSON 応答を ISO-8859-1 として解釈し日本語名が文字化けしていた問題を修正。XHelper.ps1 に HttpWebRequest＋UTF-8 StreamReader（gzip/deflate展開対応）の Invoke-XUtf8Get を追加し全4段階の取得処理をUTF-8明示デコードへ統一。',
    files: ['common/XHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-08',
    phase: '実機確認対応',
    target: '日付フォルダ右クリック起動の分岐修正',
    summary:
      '日付フォルダ（YYYY_MM_DD 等、かつ親が日付フォルダでない場合）で「被写体プロパティ」を起動した際に PhotoInfoEditor ではなく DailyWorkflow.ps1（対象日付を自動選択）を開くよう分岐を追加。DailyWorkflow 側の「被写体プロパティを開く」には -ForceEditor を付与。',
    files: ['editor/PhotoInfoEditor.ps1', 'workflow/DailyWorkflow.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-07',
    phase: '実ファイルテスト',
    target: 'ギガファイル便 ドラッグ＆ドロップ / 送る起動',
    summary:
      'send_to_gigafile.ps1 に [CmdletBinding(PositionalBinding = $false)] を追加し、第1引数が $CallbackResultFile に誤バインドされず $RemainingPaths に入るよう修正。launch_gigafile.bat でも -CallbackResultFile "" %* を明示指定。',
    files: ['gigafile/send_to_gigafile.ps1', 'gigafile/launch_gigafile.bat'],
    status: '検証済',
  },
  {
    rev: 'REV-06',
    phase: '単体・結合テスト (08)',
    target: '08. PhotoInfoEditor 衣装自動補完・書込空欄',
    summary:
      'Save-AllPhotoInfoAndLedger・Write-PhotoInfoTxt・Find-SameDayCostumeForModel で List[hashtable] を IDictionary / IEnumerable 判定＋ArrayList でフラット展開し、写真情報.txt の【名前】【衣装・キャラ】が空欄になる不具合と ArrayList.Add の戻り値漏れを解消。',
    files: ['common/PhotoEditorLogic.ps1', 'common/PhotoInfoHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-05',
    phase: '単体・結合テスト (06)',
    target: '06. ExcelHelper PS 5.1 型不一致・行数倍増',
    summary:
      'Write-XlsxRows・Read-XlsxRows・Update-PhotoExcelLedger を ArrayList＋[object[]] ベースへ変更して DLR 型不一致を解消し、すべての ArrayList.Add() に [void] を付与して出力行数倍増（2行→4行）を修正。',
    files: ['common/ExcelHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-04',
    phase: '単体・結合テスト (05)',
    target: '05. XHelper dates 配列マージ失敗',
    summary:
      'Read-XHistoryList の単項カンマ（,）返却による2次元配列化を解消し、Show-XHistoryDialog 側の呼び出しと合わせてフラット配列に統一。',
    files: ['common/XHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-03',
    phase: '単体・結合テスト (04)',
    target: '04. SceneHelper PS 5.1 引数型不一致・履歴取得失敗',
    summary:
      'Get-SceneCandidates の .ToArray() 引数エラーを Get-ScenePropStr＋引数なし .ToArray() で解消し、Read-SceneHistory / Find-SameModelFoldersOnDate の単項カンマ返却による2次元配列化を修正。',
    files: ['common/SceneHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-02',
    phase: 'テスト基盤修正',
    target: 'TestManager 例外ログ可視化・サンドボックスパス残留',
    summary:
      'テスト例外時に WinForms 未処理例外ポップアップで隠れる前に [EXCP] と [TRCE]（行番号・スタック）を出力するよう改善。LogHelper テスト後のログ出力先復元と Write-PhotoLogLineInternal の親ディレクトリ作成を追加。',
    files: ['tests/TestManager.ps1', 'tests/ModuleTestCases.ps1', 'common/LogHelper.ps1'],
    status: '検証済',
  },
  {
    rev: 'REV-01',
    phase: '初期一括修復',
    target: '全モジュール関数整合・文字コード統一・テスト刷新',
    summary:
      '全ワークフロー・共通ヘルパーの未定義関数・Configキー不整合・写真情報.txt 書式分裂を解消。.bat=CP932+CRLF / .ps1,.ini,.json=UTF-8 BOM+CRLF へ統一し、9モジュールの実IOサンドボックス検証を実装。',
    files: [
      'common/ConfigHelper.ps1',
      'common/PhotoInfoHelper.ps1',
      'workflow/DailyWorkflow.ps1',
      'workflow/SyncExcelFromTxt.ps1',
      'UnblockFiles.bat',
      'settings.ini',
    ],
    status: '検証済',
  },
];

export const TEST_MODULES: TestModuleSpec[] = [
  { id: 'LogHelper', name: '01. LogHelper', scope: 'INFO/ERRORログ出力・パス解決検証' },
  { id: 'ConfigHelper', name: '02. ConfigHelper', scope: 'settings.ini 読込・保存・互換キー・期分け計算検証' },
  { id: 'PhotoInfoHelper', name: '03. PhotoInfoHelper', scope: '写真情報.txt 正規タグ書込/読込・【X】/【X_URL】自動移行・DLパスワード/保持期限検証' },
  { id: 'SceneHelper', name: '04. SceneHelper', scope: 'scene.txt(UTF-8 BOM/【撮影区分】/【催事・場所名】)読込・履歴保存・同一モデル検索検証' },
  { id: 'XHelper', name: '05. XHelper', scope: 'X正規化・名前クリーニング・dates配列JSON読込/保存検証' },
  { id: 'ExcelHelper', name: '06. ExcelHelper', scope: 'OpenXML xlsx生成・同一キー上書き・移動追従検証' },
  { id: 'WorkflowHelpers', name: '07. WorkflowHelpers', scope: 'DailyWorkflow・SyncExcel・Step1〜5 サンドボックス結合検証' },
  { id: 'PhotoInfoEditor', name: '08. PhotoInfoEditor', scope: 'ペア解決・日付直下(1日1人)・双方向同期・台帳保存検証' },
  { id: 'GigaFileHelper', name: '09. GigaFileHelper', scope: 'GigaFileHelper / send_to_gigafile / OpenFromProtocol 検証' },
  { id: 'PhotoToolsMaster', name: '10. PhotoToolsMaster', scope: 'MasterStageHelper(3段階表示分離/現像後最優先名ズレ同期/既存アーカイブ年\\期一括整理/往復移動)・SettingsEditor・更新ツール検証' },
  { id: 'MessageTemplateHelper', name: '11. MessageTemplateHelper', scope: '送付メッセージ定型文・複数リンク/共演者整形・MEGAコメント切替検証' },
  { id: 'GeminiCharacterHelper', name: '12. GeminiCharacterHelper', scope: 'DPAPI暗号化キー保護・Exif除去・縮小/マスク・モデル優先選別/404例外展開検証' },
];

export const SETTINGS_FIELDS: SettingsFieldSpec[] = [
  {
    section: 'Paths',
    key: 'ImportRoot1',
    label: 'カメラ取り込み元 1',
    hint: 'Step1・Step2を実行できる取り込みフォルダ 1',
    defaultValue: 'G:\\写真\\eos',
  },
  {
    section: 'Paths',
    key: 'ImportRoot2',
    label: 'カメラ取り込み元 2 (作業用)',
    hint: 'Step1・Step2を実行できる取り込みフォルダ 2（サブ作業用ドライブ等）',
    defaultValue: 'H:\\写真作業用\\eos',
  },
  {
    section: 'Paths',
    key: 'RawSaveRoot',
    label: 'RAW現像作業ルート',
    hint: '仕分け直後のRAWファイル配置先',
    defaultValue: 'G:\\写真raw',
  },
  {
    section: 'Paths',
    key: 'DevelopedRoot',
    label: '現像後フォルダルート',
    hint: 'JPG等の現像済みデータと写真情報.txtの格納ルート',
    defaultValue: 'G:\\写真\\現像後',
  },
  {
    section: 'Paths',
    key: 'RawArchiveRoot',
    label: 'RAW長期アーカイブ先',
    hint: 'Step4完了後にRAWを移動する大容量HDD等',
    defaultValue: 'L:\\',
  },
  {
    section: 'Paths',
    key: 'DevelopedArchiveRoot',
    label: '現像後長期アーカイブ先',
    hint: '現像済みデータの長期保管アーカイブ先',
    defaultValue: 'J:\\写真2\\現像後',
  },
  {
    section: 'Paths',
    key: 'ImportArchiveRoot',
    label: '写真アーカイブ先 (取込 eos)',
    hint: 'Step5完了時にカメラ取り込み元2等を移動するアーカイブ先',
    defaultValue: 'J:\\写真2\\eos',
  },
  {
    section: 'Paths',
    key: 'DataDir',
    label: 'JSON/ログ保存ディレクトリ',
    hint: '履歴JSON・テスト状態・ログの出力先',
    defaultValue: 'D:\\PhotoTools\\data',
  },
  {
    section: 'Paths',
    key: 'LedgerFileName',
    label: 'Excel管理台帳ファイル名',
    hint: '現像後ルート配下の管理台帳ファイル名',
    defaultValue: '写真管理一覧.xlsx',
  },
  {
    section: 'Paths',
    key: 'ExcelPath',
    label: 'Excel管理台帳 フルパス',
    hint: '台帳Excelファイルの直接指定パス',
    defaultValue: 'G:\\写真\\現像後\\写真管理一覧.xlsx',
  },
  {
    section: 'Paths',
    key: 'XHistoryPath',
    label: 'Xアカウント履歴 JSONパス',
    hint: 'XHelperが読み書きする履歴JSONファイル',
    defaultValue: 'D:\\PhotoTools\\data\\x_history.json',
  },
  {
    section: 'Paths',
    key: 'SceneHistoryPath',
    label: '撮影シーン履歴 JSONパス',
    hint: 'SceneHelperが読み書きする履歴JSONファイル',
    defaultValue: 'D:\\PhotoTools\\data\\scene_history.json',
  },
  {
    section: 'Paths',
    key: 'GigaFileScriptPath',
    label: 'GigaFile送信スクリプト',
    hint: 'GigaFileアップロード実処理スクリプトパス',
    defaultValue: 'D:\\PhotoTools\\gigafile\\send_to_gigafile.ps1',
  },
  {
    section: 'Paths',
    key: 'MegaSyncRootPath',
    label: 'MEGA同期ローカルルート',
    hint: 'ローカル同期フォルダを使う場合のみ指定（任意）',
    defaultValue: '',
  },
  {
    section: 'ArchivePeriod',
    key: 'Q1_Months',
    label: '1〜3月期 アーカイブ月',
    hint: '四半期フォルダ分類用（カンマ区切り）',
    defaultValue: '1,2,3',
  },
  {
    section: 'ArchivePeriod',
    key: 'Q2_Months',
    label: '4〜6月期 アーカイブ月',
    hint: '四半期フォルダ分類用（カンマ区切り）',
    defaultValue: '4,5,6',
  },
  {
    section: 'ArchivePeriod',
    key: 'Q3_Months',
    label: '7〜9月期 アーカイブ月',
    hint: '四半期フォルダ分類用（カンマ区切り）',
    defaultValue: '7,8,9',
  },
  {
    section: 'ArchivePeriod',
    key: 'Q4_Months',
    label: '10〜12月期 アーカイブ月',
    hint: '四半期フォルダ分類用（カンマ区切り）',
    defaultValue: '10,11,12',
  },
  {
    section: 'Extensions',
    key: 'RawExtensions',
    label: 'RAW拡張子一覧',
    hint: 'カンマ区切り・先頭ドット付き',
    defaultValue: '.ARW,.CR2,.CR3,.NEF,.RAF,.ORF,.RW2,.DNG',
  },
  {
    section: 'Extensions',
    key: 'ImageExtensions',
    label: '画像拡張子一覧',
    hint: 'カンマ区切り・先頭ドット付き',
    defaultValue: '.JPG,.JPEG,.PNG,.TIF,.TIFF',
  },
  {
    section: 'Mega',
    key: 'MegaCmdPath',
    label: 'MEGAcmd 実行フォルダ/EXE',
    hint: '空欄時は標準インストール先を自動検索',
    defaultValue: '',
  },
  {
    section: 'Mega',
    key: 'MegaRemoteRoot',
    label: 'MEGA リモート基準パス',
    hint: 'MEGA上の写真ルートフォルダ',
    defaultValue: '/写真1/現像後',
  },
  {
    section: 'Mega',
    key: 'MegaLogPath',
    label: 'MEGAデバッグログ出力先',
    hint: 'MEGAcmd 実行時の診断ログファイル',
    defaultValue: 'D:\\PhotoTools\\data\\logs\\mega_debug.log',
  },
];

export function parseIniToRecord(iniText: string): Record<string, string> {
  const result: Record<string, string> = {};
  let currentSection = '';
  for (const rawLine of iniText.split(/\r\n|\r|\n/)) {
    const line = rawLine.trim();
    if (!line || line.startsWith(';') || line.startsWith('#')) continue;
    if (line.startsWith('[') && line.endsWith(']')) {
      currentSection = line.slice(1, -1).trim();
      continue;
    }
    const eqIdx = line.indexOf('=');
    if (eqIdx > 0 && currentSection) {
      const key = line.slice(0, eqIdx).trim();
      const val = line.slice(eqIdx + 1).trim();
      result[`${currentSection}.${key}`] = val;
    }
  }
  return result;
}

export function serializeRecordToIni(values: Record<string, string>): string {
  const sections: Array<'Paths' | 'ArchivePeriod' | 'Extensions' | 'Mega'> = [
    'Paths',
    'ArchivePeriod',
    'Extensions',
    'Mega',
  ];
  const blocks: string[] = [];
  for (const sec of sections) {
    const lines = [`[${sec}]`];
    for (const field of SETTINGS_FIELDS) {
      if (field.section === sec) {
        const val = values[`${sec}.${field.key}`] ?? field.defaultValue;
        lines.push(`${field.key}=${val}`);
      }
    }
    blocks.push(lines.join('\r\n'));
  }
  return blocks.join('\r\n\r\n') + '\r\n';
}