import { useEffect, useMemo, useState } from 'react';
import {
  AlertTriangle,
  ArrowRight,
  Check,
  CheckCircle2,
  Circle,
  ClipboardCopy,
  Database,
  Download,
  FileCode2,
  RotateCcw,
  Terminal,
} from 'lucide-react';
import SqliteDbPlanSection from './SqliteDbPlanSection';

export type VerificationStatus = 'pending' | 'passed' | 'issue';

interface FeatureCheckItem {
  id: string;
  number: string;
  categoryKey: 'master' | 'async' | 'sync' | 'giga' | 'msg' | 'ai';
  categoryLabel: string;
  title: string;
  targetFile: string;
  launchCommand: string;
  steps: string[];
  expected: string;
}

interface SavedItemRecord {
  status: VerificationStatus;
  memo: string;
  updatedAt: string;
}

type SavedStateMap = Record<string, SavedItemRecord>;

interface VerificationChecklistTabProps {
  onSelectFile: (filePath: string) => void;
}

const STORAGE_KEY = 'phototools_roadmap_verification_v1';

const FEATURE_ITEMS: FeatureCheckItem[] = [
  {
    id: 'master-01',
    number: '01',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '単独起動・日本語コンソール表示・下部リアルタイム実行ログ表示',
    targetFile: 'PhotoToolsMaster.ps1',
    launchCommand: 'D:\\PhotoTools\\StartPhotoToolsMaster.bat',
    steps: [
      'D:\\PhotoTools\\StartPhotoToolsMaster.bat をダブルクリックして起動します。',
      '上部ヘッダー・3つのタブ・下部常設の「実行ログ（リアルタイム）」パネルおよび処理中のマーキー進捗バー表示を確認します。',
    ],
    expected:
      '構文エラーや文字化けが発生せず、初期スキャンを含む各処理の開始〜進捗〜完了がタイムスタンプ付きで下部ログ欄に逐次表示され、画面がフリーズ（応答なし）にならないこと。',
  },
  {
    id: 'master-02',
    number: '02',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '3段階切替ビュー（H: / G:※H:除外 / J:, L:）の非同期スキャン＆段階移動・戻す操作',
    targetFile: 'PhotoToolsMaster.ps1',
    launchCommand: 'タブ1「フォルダ構造 & 段階移動・ワークフロー呼出」内ラジオボタン＆移動ボタン',
    steps: [
      '「作業用 (H:)」「作業完了後 (G:)」「長期アーカイブ (J:, L:)」を順番に切り替え、画面が固まらずに下部ログへ走査進捗が表示されること、作業完了後には作業用(H:)の日付が表示されないことを確認します。',
      '任意の日付行を選択し、下部フルパス詳細バーの「開く」ボタンと、段階移動ボタン（作業完了後 G: へ移動 / 長期アーカイブへ移動 / 前の段階へ戻す）の事前確認プレビューおよび非同期移動中のコピー進捗ログ・Excel台帳追従を確認します。',
    ],
    expected:
      '作業完了後(G:)から作業用(H:)の作業中項目が自動除外され、切替スキャンや段階移動・戻す操作中もウィンドウ移動が可能でコピー進捗がリアルタイム表示され、台帳パスが自動追従すること。',
  },
  {
    id: 'master-03',
    number: '03',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '日付スコープ選択からの DailyWorkflow 直接起動（手動フォルダ名変更含む）',
    targetFile: 'PhotoToolsMaster.ps1',
    launchCommand: '一覧の日付行を選択 →「選択した日付で DailyWorkflow を起動」',
    steps: [
      '日付フォルダ一覧から確認したい撮影日の行を1つクリックして選択します。',
      '右下の「選択した日付で DailyWorkflow を起動」（または行のダブルクリック）を押します。',
    ],
    expected:
      '選択した日付フォルダが自動的に読み込まれた状態で DailyWorkflow ウィンドウが黒画面を出さずに起動し、必要に応じて子フォルダの手動名変更やStep1〜5を実行できること。',
  },
  {
    id: 'master-04',
    number: '04',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '3項目横断診断（重複・現像後最優先の名ズレ同期・既存アーカイブ年\\期一括整理）',
    targetFile: 'common/MasterStageHelper.ps1',
    launchCommand: 'タブ2「不整合・名ズレ・アーカイブ年\\期診断を実行」→「一括自動同期」／「アーカイブ年\\期仕分けを一括整理」',
    steps: [
      '「不整合チェック・診断」タブで診断ボタンを押し、画面がフリーズせず逐次ログが流れながら①ステージ跨ぎ重複・②3ルート間子フォルダ名ズレ（常に現像後フォルダ名を最優先基準）・③既存アーカイブ全3ルートの直下未分類／期ズレ一覧が出力されることを確認します。',
      'フォルダ名ズレ同期ボタン、または「アーカイブ年\\期仕分けを一括整理」ボタンを押し、プレビュー確認画面で変更先（YYYY年\\N期\\）や衝突スキップを確認のうえ実行します。',
    ],
    expected:
      '診断・名ズレ同期・アーカイブ年\\期一括整理のすべてが非同期実行＆リアルタイムログ表示で動作し、現像後優先同期および既存アーカイブ整理（衝突保護・空フォルダ清掃・台帳追従）が安全に完了すること。',
  },
  {
    id: 'master-05',
    number: '05',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'Excel台帳の非同期自動補完・仮登録行の自動正規化（セルフヒーリング）',
    targetFile: 'PhotoToolsMaster.ps1',
    launchCommand: 'タブ3「台帳自動補完・セルフヒーリング」→「台帳の自動補完・同期を実行」',
    steps: [
      '写真管理一覧.xlsx を Excel で開いている場合は一旦閉じます。',
      '「台帳自動補完・セルフヒーリング」タブで「台帳の自動補完・同期を実行」ボタンを押し、実行中のスキャン進捗ログと画面の応答性を確認します。',
    ],
    expected:
      '全対象フォルダが非同期でスキャンされフリーズせずに進捗ログが流れ、未登録フォルダの追加および 写真情報.txt 入力済みデータの正式行への反映が完了ログとともに記録されること。',
  },
  {
    id: 'async-06',
    number: '06',
    categoryKey: 'async',
    categoryLabel: '2. 非同期・安全制御',
    title: 'バックグラウンド非同期実行による UI フリーズ防止',
    targetFile: 'phototools_net/src/PhotoTools.App/Forms/DailyWorkflowForm.vb',
    launchCommand: 'PhotoTools.exe → 日次ワークフロー「Step3 RAW分離移動」または「Step7 次段階移動」',
    steps: [
      '日次ワークフローを開き、対象日付を選択した状態で RAW 分離移動（または次段階移動）を実行します。',
      '実行中にウィンドウをドラッグ移動したりログ欄を確認したりします。',
    ],
    expected:
      '実ファイル移動処理がバックグラウンド非同期処理で実行され、UIが「応答なし」で固まることなく完了後に移動件数ログが出力されること。',
  },
  {
    id: 'async-07',
    number: '07',
    categoryKey: 'async',
    categoryLabel: '2. 非同期・安全制御',
    title: 'MEGA共有リンク非同期取得 ＆ ポップアップ内リアルタイム処理ログ表示',
    targetFile: 'common/MegaHelper.ps1',
    launchCommand: 'PhotoInfoEditor（被写体プロパティ）→ MEGA欄「リンク取得/診断」',
    steps: [
      '任意の子フォルダで PhotoInfoEditor（被写体プロパティ）を開きます。',
      'MEGAリンク欄の「リンク取得/診断」ボタンを押し、表示されるポップアップ内の「実行処理ログ」欄を確認します。',
    ],
    expected:
      'ポップアップ内のログ欄に MEGAcmd 検出・リモートパス候補算出・mega-export 実行・応答結果がリアルタイムで表示され、取得完了ダイアログまでエラーなく進むこと。',
  },
  {
    id: 'async-08',
    number: '08',
    categoryKey: 'async',
    categoryLabel: '2. 非同期・安全制御',
    title: '処理中クローズ警告（閉じガード）と PhotoInfoEditor「閉じる / ×」ボタン動作',
    targetFile: 'editor/PhotoInfoEditor.ps1',
    launchCommand: 'MEGA通信中またはStep実行中の「×」押下 / PhotoInfoEditorの「閉じる」押下',
    steps: [
      'MEGAリンク取得ポップアップの通信中（または DailyWorkflow の Step 実行中）にウィンドウ右上の「×」を押して確認警告が出るか試します。',
      'PhotoInfoEditor で未変更のまま「閉じる」「×」を押した場合と、文字を入力してから「閉じる」「×」を押した場合の両方を試します。',
    ],
    expected:
      '通信・処理中は強制終了確認ダイアログが表示されて誤終了を防げること。また PhotoInfoEditor の「閉じる」「×」が確実に反応し、未保存変更時のみ確認が出ること。',
  },
  {
    id: 'sync-09',
    number: '09',
    categoryKey: 'sync',
    categoryLabel: '3. 子フォルダ名同期',
    title: 'DailyWorkflow からの子フォルダ名変更（取込・現像後・RAW 3ルート一括同期）',
    targetFile: 'workflow/DailyWorkflow.ps1',
    launchCommand: 'DailyWorkflow ツリーで子フォルダ選択 →「フォルダ名変更(3同期)」または右クリック',
    steps: [
      'DailyWorkflow のフォルダ構成ツリーで子フォルダ（例: 01）を選択します。',
      '「フォルダ名変更(3同期)」ボタン（または右クリックメニュー）を押し、新しい名前（例: 01_モデル名）を入力して確定します。',
    ],
    expected:
      '取込元・現像後・RAW の存在する全ルートで該当フォルダが一括リネームされ、画面ツリーと下部ログに同期完了が表示されること。',
  },
  {
    id: 'sync-10',
    number: '10',
    categoryKey: 'sync',
    categoryLabel: '3. 子フォルダ名同期',
    title: 'エクスプローラー変更時のリネーム自動追従（取込後・現像後どちらの変更もRAWまで連動）',
    targetFile: 'workflow/DailyWorkflow.ps1',
    launchCommand: 'エクスプローラーで片方のフォルダ名を変更 → DailyWorkflow「更新」ボタン',
    steps: [
      'エクスプローラー上で「現像後」または「取込元」のどちらか片方の子フォルダ名だけを変更します（例: 02 → 02_スタジオ名）。',
      'DailyWorkflow 画面上部の「更新」ボタンを押します（または Step3 / Step4 を起動します）。',
    ],
    expected:
      '連番プレフィックスまたは内部写真ファイル名の一致によりリネームが自動検出され、他ルートおよび RAW フォルダ側も同一名へ自動同期されること。',
  },
  {
    id: 'sync-11',
    number: '11',
    categoryKey: 'sync',
    categoryLabel: '3. 子フォルダ名同期',
    title: 'リネーム後の Excel 管理台帳パス保護 ＆ Step3 / Step4 維持確認',
    targetFile: 'common/ExcelHelper.ps1',
    launchCommand: '子フォルダ名変更後に 写真管理一覧.xlsx および Step3 / Step4 を確認',
    steps: [
      '既に台帳登録済みの子フォルダを「フォルダ名変更(3同期)」でリネームした後、写真管理一覧.xlsx を開いてパス列を確認します。',
      '続けて同日付で「Step3 現像後振分」または「Step4 重複JPG削除」を開きます。',
    ],
    expected:
      'Excel台帳の「相対パス」「フォルダ名」「取込フォルダ」「現像後フォルダ」列が新フォルダ名に更新されており、Step3 / Step4 もパス切れなく正常動作すること。',
  },
  {
    id: 'giga-12',
    number: '12',
    categoryKey: 'giga',
    categoryLabel: '4. ギガファイル便拡張',
    title: 'ギガファイル便 GUI コントロールの重なり（かぶり）解消確認',
    targetFile: 'gigafile/send_to_gigafile.ps1',
    launchCommand: 'フォルダ右クリック「送る」→ ギガファイル便 または「ギガファイル便で送る」',
    steps: [
      '任意のフォルダを対象にギガファイル便アップロードツールを起動します。',
      '「2. アップロード設定」枠内の「保持期限」「DLパスワード」「出力ファイル名（任意）：」および下部チェックボックスの配置を確認します。',
    ],
    expected:
      '「出力ファイル名（任意）：」ラベルとテキスト入力欄を含め、すべての文字や枠線が一切重ならず整然と表示されること。',
  },
  {
    id: 'giga-13',
    number: '13',
    categoryKey: 'giga',
    categoryLabel: '4. ギガファイル便拡張',
    title: '自動命名ZIP（写真情報.txt 解析による 日付_イベント_名前.zip 自動提案）',
    targetFile: 'gigafile/send_to_gigafile.ps1',
    launchCommand: '写真情報.txt 登録済みフォルダでギガファイル便ツールを起動',
    steps: [
      '撮影日・イベント名・モデル名が登録された 写真情報.txt を含む子フォルダでギガファイル便ツールを開きます。',
      '「出力ファイル名（任意）：」欄に初期表示されているファイル名を確認し、そのままアップロードを実行します。',
    ],
    expected:
      '起動時点で「日付_イベント名_モデル名.zip」形式のファイル名が自動セットされており、そのZIP名でアップロードされること。',
  },
  {
    id: 'giga-14',
    number: '14',
    categoryKey: 'giga',
    categoryLabel: '4. ギガファイル便拡張',
    title: '子フォルダ一括分割アップロード ＆ 全URL一覧リスト自動出力',
    targetFile: 'gigafile/send_to_gigafile.ps1',
    launchCommand: '日付親フォルダを選択 →「子フォルダごとに個別分割してアップロード…」にチェック',
    steps: [
      '複数の子フォルダ（01, 02 等）が入った「日付親フォルダ」を選択してギガファイル便ツールを起動します。',
      '「子フォルダごとに個別分割してアップロードし、全URL一覧リストを出力する」にチェックを入れて「アップロード開始」を押します。',
    ],
    expected:
      '子フォルダごとに個別ZIP化・アップロードが行われ、完了時に全フォルダ分のURL・削除キー一覧テキストがメモ帳で自動表示＆クリップボードへコピーされること。',
  },
  {
    id: 'giga-15',
    number: '15',
    categoryKey: 'giga',
    categoryLabel: '4. ギガファイル便拡張',
    title: 'アップロード完了後の URL・DLパスワード・保持期限自動記録 ＆「送付済み」更新',
    targetFile: 'gigafile/send_to_gigafile.ps1',
    launchCommand: 'アップロード完了後に対象フォルダの 写真情報.txt / 完了画面を確認',
    steps: [
      'PhotoInfoEditor・DailyWorkflow・または子フォルダ一括モードから保持期限・DLパスワード（任意）を設定してアップロードを完了させます。',
      '対象子フォルダ内の 写真情報.txt を開き、【ギガファイル便URL】【DLパスワード】【保持期限】（yyyy/MM/ddまで）と【データ送付状況】を確認します。',
      '完了画面に「送付メッセージ作成」ボタンが表示され、押下するとURL・パスワード・保持期限を引き継いだメッセージ作成画面が開くことを確認します。',
    ],
    expected:
      '発行されたURL・DLパスワード（設定時）・保持期限が 写真情報.txt へ自動記録され、送付状況が「送付済み」へ更新されること。また完了画面からそのまま送付メッセージ作成画面へ遷移できること。',
  },
  {
    id: 'sync-16',
    number: '16',
    categoryKey: 'sync',
    categoryLabel: '3. 子フォルダ名同期',
    title: '1日1人対応：日付フォルダ直下への 写真情報.txt 設定・表示・ギガファイル便送信',
    targetFile: 'workflow/DailyWorkflow.ps1',
    launchCommand: 'DailyWorkflow で日付フォルダ（ルート行）をダブルクリック → PhotoInfoEditor で保存',
    steps: [
      'DailyWorkflow で日付フォルダを開き、上部の「scene.txt を保存」で日付直下に scene.txt を保存します。',
      'フォルダ構成ツリーの一番上にある「日付フォルダ行」をダブルクリック（または選択して「被写体プロパティを開く」）し、モデル名・衣装を入力して保存します。',
      'ツリーの日付行にモデル名・衣装・送付状況が表示されること、また日付行を選択してギガファイル便送信や Excel台帳同期（SyncExcelFromTxt / PhotoToolsMaster）が動作することを確認します。',
    ],
    expected:
      '子フォルダを作らなくても日付フォルダ直下に 写真情報.txt が保存・ペア同期され、DailyWorkflow ツリー・PhotoToolsMaster・Excel台帳・ギガファイル便自動命名ZIPのすべてで正常に扱われること。',
  },
  {
    id: 'master-17',
    number: '17',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'Master からの設定編集画面（settings.ini・履歴JSON・定型文・AIキャラ判定5タブ／即時反映）',
    targetFile: 'editor/SettingsEditor.ps1',
    launchCommand: 'PhotoToolsMaster 右上「設定編集 (settings.ini 等)」ボタン',
    steps: [
      'StartPhotoToolsMaster.bat を起動し、ヘッダー右上の「設定編集 (settings.ini 等)」ボタンを押します。',
      '5つのタブ（「フォルダ・パス設定」「期分け・拡張子・MEGA」「関連ファイル編集・OS登録」「メッセージ定型文」「AIキャラ判定」）がすべて正常に表示されることを確認します。',
      '「メッセージ定型文」タブで変数挿入・MEGA共通コメント5種が保存でき、「AIキャラ判定」タブでAPIキーのDPAPI暗号化保存・Google Cloud有料枠確認チェック・0トークン接続テスト・AI設定保存が機能することを確認します。',
      '「settings.ini を保存して反映」で settings.ini.bak の自動作成と Master 側の即時再読込を確認します。',
    ],
    expected:
      'GUI上から settings.ini・関連JSON・message_templates.json・ai_character_settings.json・DPAPI暗号化キーを安全に編集・保存でき、保存直後に反映されること。',
  },
  {
    id: 'master-18',
    number: '18',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '単独更新支援ツール（ZIP最新自動選択・GitHub取得・バックアップ・保護上書き・不要ファイル削除確認）',
    targetFile: 'updater/PhotoToolsUpdater.ps1',
    launchCommand: 'updater\\StartPhotoToolsUpdater.vbs をダブルクリック（別フォルダへ単体コピーしての実行も可）',
    steps: [
      'updater\\StartPhotoToolsUpdater.vbs をダブルクリックし、黒画面が出ずに更新支援GUIが起動することを確認します。',
      'ZIP保存フォルダ・対象ファイル名（既定: PhotoTools*.zip / *部分が空白の PhotoTools.zip やタイムスタンプ付き PhotoTools_YYYYMMDD_HHMM.zip、(1)(2) 等すべて対象）・更新先フォルダを指定し、「選択 (最新を自動選択)」で最も新しいZIPが自動選択されることを確認します。',
      '「指定フォルダへ更新を実行」を押し、backup\\ への事前退避、settings.ini の設定値維持（新規キーのみ追記）、data\\（message_templates.json・AI設定等含む）保護、ブロック解除、および不要ファイル確認ダイアログが正常に動作することを確認します。',
    ],
    expected:
      '本体に依存せず単独で起動・更新でき、既存設定・履歴・定型文データを壊さずに最新ZIPの上書き・バックアップ・不要ファイル整理まで一括完了できること。',
  },
  {
    id: 'sync-19',
    number: '19',
    categoryKey: 'sync',
    categoryLabel: '3. 子フォルダ名同期',
    title: '写真情報.txt の【X】（アカウント名）と【X_URL】（URL）分離 ＆ 既存データ自動修正',
    targetFile: 'common/PhotoInfoHelper.ps1',
    launchCommand: 'PhotoInfoEditor で新規保存、または既存の 写真情報.txt があるフォルダへ DailyWorkflow / PhotoInfoEditor / SyncExcel でアクセス',
    steps: [
      'PhotoInfoEditor でXアカウント（例: @sample_user または https://x.com/sample_user）を入力して保存し、作成された 写真情報.txt を開きます。',
      '【X】に @sample_user、新設された【X_URL】に https://x.com/sample_user が記録されていることを確認します。',
      '既に作成済みの【X】https://x.com/... 形式の 写真情報.txt があるフォルダを DailyWorkflow や PhotoInfoEditor（または SyncExcelFromTxt）で開き、ファイル内容が自動的に【X】アカウント名＋【X_URL】URL 形式へ書き換わっていることを確認します。',
    ],
    expected:
      '新規保存時は【X】にアカウント名・【X_URL】にURLが記載され、既存の旧形式データもアクセス時に元の最終更新日時を維持したまま自動修正されること。',
  },
  {
    id: 'msg-20',
    number: '20',
    categoryKey: 'msg',
    categoryLabel: '5. 送付メッセージ作成',
    title: '送付メッセージ作成（単体／まとめ起動・初期空欄・ギガ/MEGA切替・複数人/共演者表記）',
    targetFile: 'editor/MessageComposerDialog.ps1',
    launchCommand: 'PhotoInfoEditor「メッセージ作成」 / DailyWorkflow「メッセージ作成(まとめ可)」 / ギガファイル便完了後ボタン',
    steps: [
      'SettingsEditor「メッセージ定型文」タブで撮影区分（イベント／個撮／併せ等）に紐づく定型文を1件以上登録します。',
      'PhotoInfoEditor または DailyWorkflow（同一モデルの複数フォルダがある日）からメッセージ作成画面を開き、初期状態の本文欄が空欄のまま開くことを確認します。',
      '「ギガファイル便」または「MEGA」ラジオボタンを選び（MEGA時は画面上で共通コメント種別も切替可）、「メッセージを作成」を押します。',
      '複数リンク／複数人フォルダ選択時に「個撮リンク１」「複数リンク１＋次行に名前（キャラ名）（3名以上は、区切り）」、ギガファイル便のDLパスワード（入力時のみ）・保持期間（yyyy/MM/ddまで）が正しく整形されることを確認します。',
    ],
    expected:
      '初期表示では自動生成やMEGA通信を行わず、「メッセージを作成」押下時のみ選択方式に応じたメッセージが仕様通りの書式で生成されること。',
  },
  {
    id: 'msg-21',
    number: '21',
    categoryKey: 'msg',
    categoryLabel: '5. 送付メッセージ作成',
    title: 'MEGA未取得確認→取得書き戻し ＆ コピー後の「送付済み」一括更新連動',
    targetFile: 'editor/MessageComposerDialog.ps1',
    launchCommand: 'メッセージ作成画面 → MEGA選択「メッセージを作成」 →「クリップボードにコピー」',
    steps: [
      'MEGAリンク未取得のフォルダをチェックした状態で「MEGA」を選択し、「メッセージを作成」を押します。',
      '未取得フォルダ一覧付きの確認ダイアログ（はい：取得して作成／いいえ：取得せず作成／キャンセル）が表示され、「はい」で MegaHelper 経由の取得＋写真情報.txt＆Excel台帳への自動書き戻しが行われることを確認します。',
      '「コピー後にステータスを『送付済み』へ更新する」（初期ON）にチェックが入った状態で「クリップボードにコピー」を押し、対象フォルダの 写真情報.txt（ペア含む）および Excel台帳が「送付済み」へ更新されることを確認します。',
    ],
    expected:
      'MEGA未取得時のみ安全に確認取得でき、コピー操作と連動してチェック済みフォルダの送付ステータスが 写真情報.txt・Excel台帳・呼び出し元画面へ即座に反映されること。',
  },
  {
    id: 'ai-22',
    number: '22',
    categoryKey: 'ai',
    categoryLabel: '6. AIキャラ判定',
    title: '写真からAIキャラクター名検索（顔マスク・未設定警告・Exif除去縮小・モデル自動検出・キャラ名（作品名）反映）',
    targetFile: 'editor/CharacterLookupDialog.ps1',
    launchCommand: 'PhotoInfoEditor「写真からキャラ検索」 / SettingsEditor「AIキャラ判定」タブ',
    steps: [
      'SettingsEditor の「AIキャラ判定」タブで有料枠（学習不使用）確認チェックをONにし、「モデル一覧を取得」または「接続テスト」で利用可能な最新モデル（gemini-4-hydrogen 等）への接続（旧モデル設定時は自動切替・保存）を確認します。',
      'PhotoInfoEditor で衣装・キャラ欄横の「写真からキャラ検索」ボタンを押し、フォルダ内写真を選択してマウスドラッグで顔・背景マスク（黒塗り／モザイク・1つ戻す・全消去）が適用できることを確認します。',
      'マスク0箇所のまま「この画像でキャラ判定を実行」を押した際に未設定の確認警告ダイアログが表示されること、および判定後に候補一覧（確信度・根拠メモ付き）から既定書式「キャラ名（作品名）」（ほか2書式へ切替可）で衣装・キャラ欄へ反映されることを確認します。',
    ],
    expected:
      'Exif/メタデータ完全除去＋長辺縮小（メモリ上処理・一時ファイル非生成）・個人情報未送信の6層漏洩対策のもと、旧モデル設定が残っている環境でも404エラーにならず自動で利用可能モデルへ切り替わり、選択候補が「キャラ名（作品名）」形式で衣装・キャラ欄へ反映されること。',
  },
  {
    id: 'master-23',
    number: '23',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'D:\\PhotoTools 統合インストール（本体・ギガ便共存 ＆ 設定/data保護）',
    targetFile: 'phototools_net/src/PhotoTools.Core/Infrastructure/SingleFileInstallerService.vb',
    launchCommand: 'PhotoTools_Setup.exe / GigaFileUploader_Setup.exe → 既定配置先 D:\\PhotoTools',
    steps: [
      'PhotoTools_Setup.exe（本体）と GigaFileUploader_Setup.exe（ギガ便単体）の初期インストール先がどちらも D:\\PhotoTools になっていることを確認します。',
      '両方を D:\\PhotoTools へ導入・上書き更新し、既存の settings.ini・data\\ が消えず、PhotoTools.exe と GigaFileUploader.exe が個別マニフェストで安全に共存することを確認します。',
    ],
    expected:
      '本体とギガ便単体を同一フォルダ D:\\PhotoTools へ統合配置しても設定やデータが一切失われず、片方の更新・アンインストール時にもう片方のEXEが誤削除されないこと。',
  },
  {
    id: 'master-24',
    number: '24',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '動作/エラーログ記録（D:\\PhotoTools\\data\\logs）・ログ確認UI・エラーコピーダイアログ',
    targetFile: 'phototools_net/src/PhotoTools.Core/Infrastructure/AppLogger.vb',
    launchCommand: 'PhotoTools.exe 上部ヘッダー「ログ確認」ボタン / D:\\PhotoTools\\data\\logs\\',
    steps: [
      'PhotoTools.exe を起動し、主要操作（設定保存・Step1〜7・被写体保存・フォルダ名変更等）を実行したあと、上部ヘッダーの「ログ確認」ボタンを押します。',
      'D:\\PhotoTools\\data\\logs\\ 配下に process_yyyyMMdd.log / error_yyyyMMdd.log / debug_error_*.log が生成され、ログ確認画面でフィルタ・コピー・フォルダを開く動作ができること、およびエラー発生時に「エラー内容をコピー」付きダイアログが出ることを確認します。',
    ],
    expected:
      'D:\\PhotoTools\\data\\logs\\ に動作ログとエラーログが記録され、30日超の古いログが起動時に自動整理され、マスター画面から最新エラーの確認・コピーが即座に行えること。',
  },
  {
    id: 'master-25',
    number: '25',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'Step 3: 現像（Luminar Neo）起動・対象日付フォルダ自動コピー ＆ Step 1〜6 連番シフト',
    targetFile: 'phototools_net/src/PhotoTools.Core/Services/LuminarNeoLauncherService.vb',
    launchCommand: 'DailyWorkflowForm「Step3: 現像(Luminar)」ボタン / SettingsForm「Luminar Neo (.exe)」',
    steps: [
      '日次ワークフローで撮影日を選択し、Step 1〜6（Step3: 現像(Luminar) / Step4: JPEG振分・監視 / Step5: 現像比較・削除 / Step6: アーカイブ移動）の順でボタンが並ぶことを確認します。',
      '「Step3: 現像(Luminar)」ボタンを押し、RAW日付フォルダ（未存在時は取込元日付フォルダ）のパスを引数に Luminar Neo.exe が起動し、同時に同じパスがクリップボードへ自動コピーされることを確認します。',
      'Luminar Neo が既定先以外にある場合は設定画面の「フォルダ・台帳パス」タブから「Luminar Neo (.exe)」を指定し、起動できることを確認します。',
    ],
    expected:
      '既定インストール先または設定パスから Luminar Neo が起動し、対象日付フォルダパスがクリップボードに自動コピーされてそのままカタログ追加・現像作業へ進めること。',
  },
  {
    id: 'master-26',
    number: '26',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'Step 4: 固定現像出力先からの自動移動監視（ON/OFF）＆ 一括移動ボタン',
    targetFile: 'phototools_net/src/PhotoTools.App/Forms/Step3MonitorDialog.vb',
    launchCommand: 'SettingsForm「固定現像出力先 (Step4監視)」設定 → DailyWorkflowForm「Step4: JPEG振分・監視」',
    steps: [
      '設定画面の「フォルダ・台帳パス」タブで「固定現像出力先 (Step4監視)」を指定して保存します。',
      '日次ワークフローから「Step4: JPEG振分・監視」を開き、チェックOFF時は従来通り現像後フォルダ直下の仕分けのみ動作し、「固定出力先→現像後へ一括移動」ボタンで固定出力先直下の対象画像のみを一括移動できることを確認します。',
      '「固定現像出力先から現在日付の現像後へ自動移動を連動」をONにして監視または「今すぐ1回振分」を実行し、固定出力先→現像後直下→RAW照合子フォルダの2段連動で仕分けされることを確認します。',
    ],
    expected:
      '固定現像出力先からの移動ON/OFFが設定に保持され、OFF時は従来の仕分け機能のみ、ON時は移動→仕分けが連動し、書き出し中ロックファイル保護・非画像除外・一括移動ボタンが安全に機能すること。',
  },
  {
    id: 'master-27',
    number: '27',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'エクスプローラー フォルダポップアップ説明（desktop.ini InfoTip）自動反映 ＆ 一括反映',
    targetFile: 'phototools_net/src/PhotoTools.Core/Services/FolderInfoTipService.vb',
    launchCommand: '被写体プロパティ保存 / 設定画面「OS登録・データ管理」タブ「既存フォルダへ説明を一括反映」',
    steps: [
      '被写体プロパティでモデル名・衣装・送付状況などを保存し、Windows エクスプローラーで対象フォルダ（現像後・取込元）にマウスカーソルを乗せます。',
      'ツールチップにモデル名・衣装・送付状況・イベント名が文字化けせず表示されることを確認します。',
      '設定画面「OS登録・データ管理」タブのチェックボックスON/OFFと「既存フォルダへ説明を一括反映」ボタンが動作し、ギガファイル便ZIP作成時に desktop.ini が含まれないことを確認します。',
    ],
    expected:
      '保存時および一括反映時に UTF-16 LE BOM 形式で desktop.ini (InfoTip) が安全に生成され、既存カスタムアイコン設定を壊さずエクスプローラーのホバー表示に即時反映され、ZIP送信やドライブ跨ぎ移動にも影響しないこと。',
  },
  {
    id: 'master-28',
    number: '28',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'システムトレイ常駐・Windows 起動時自動起動（--tray）・常駐 ON/OFF 即時切替',
    targetFile: 'phototools_net/src/PhotoTools.App/Infrastructure/AppWindowManager.vb',
    launchCommand: 'PhotoTools.exe / PhotoTools.exe --tray / 設定画面「OS登録・データ管理」タブ',
    steps: [
      'PhotoTools.exe を通常起動したあと、マスター画面の「×」ボタンを押して閉じ、Windows 通知領域（システムトレイ）にアイコンが残ることを確認します。',
      'トレイアイコンを左クリック（または PhotoTools.exe を再起動）して二重起動せずマスター画面が前面復帰すること、右クリックメニューから各画面の起動・常駐モードON/OFF・自動起動ON/OFF・完全終了ができることを確認します。',
      '設定画面「OS登録・データ管理」タブの「システムトレイ常駐・Windows 自動起動」枠で常駐OFFや自動起動OFFを切り替えて保存し、再起動なしで即座に反映されること、また PC 再起動時に --tray で静かにトレイ常駐起動することを確認します。',
    ],
    expected:
      'サービス化不要・管理者権限不要（HKCU Run 登録）で PC 起動時にトレイ常駐でき、トレイ右クリックや設定画面からいつでも常駐OFF・自動起動解除・完全終了ができ、将来の常駐機能向けバックグラウンド基盤（ResidentBackgroundHost）も安全に稼働・停止すること。',
  },
  {
    id: 'master-29',
    number: '29',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: '同日フォルダ切替ナビゲーション（前後・ドロップダウン・未保存確認）＆「保存して閉じる」3ボタン構成',
    targetFile: 'phototools_net/src/PhotoTools.App/Forms/PhotoInfoEditorForm.vb',
    launchCommand: 'フォルダ右クリック「被写体プロパティ」 / 日次ワークフローから対象フォルダを開く',
    steps: [
      '複数の子・孫フォルダがある撮影日のフォルダで被写体プロパティを開き、上部の「◀ 前」「次 ▶」（または Alt+← / Alt+→）およびフォルダ一覧ドロップダウンで同じ撮影日の別フォルダへ切り替えられることを確認します。',
      'モデル名やコメントを編集した未保存の状態で別フォルダへ移動しようとした際、「はい（保存して移動）／いいえ（保存せず移動）／キャンセル（移動中止）」の確認ダイアログが表示され、キャンセル時はドロップダウン選択も元に戻ることを確認します。',
      '画面下部の「保存」「保存して閉じる」「閉じる」の3ボタンを確認し、「保存」は画面を開いたまま保存＆一覧ステータス更新、「保存して閉じる」は完了ポップアップなしで保存後にそのまま閉じることを確認します。',
    ],
    expected:
      '現像後・取込元の両ルートを自然順・子孫階層順で統合表示し、未保存確認や別ウィンドウ重複編集ガード付きで安全にフォルダ切替でき、「保存して閉じる」でワンクリック終了できること。',
  },
  {
    id: 'master-30',
    number: '30',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'SQLite ローカルDB基盤・初回非破壊移行・1日1回/7世代バックアップ・整合性検証付き復元・ハイブリッド同期',
    targetFile: 'phototools_net/src/PhotoTools.Core/Services/SqliteDbService.vb',
    launchCommand: 'PhotoTools.exe 起動 / 設定画面「SQLite DB管理」タブ',
    steps: [
      'PhotoTools.exe を起動し、data\\phototools.db と data\\db_backups\\phototools_YYYYMMDD.db が自動生成され、既存の 写真情報.txt・写真管理一覧.xlsx・message_templates.json が削除されず保持されていることを確認します。',
      '設定画面の「SQLite DB管理」タブを開き、全7テーブルの件数サマリー、手動バックアップ作成、バックアップからの復元（整合性チェック＋現行DB事前退避）、「全ルート再スキャン＆DB同期」「SQLite → Excel台帳へ再同期」が動作することを確認します。',
      '写真管理一覧.xlsx を Excel で開いてロックした状態で被写体プロパティを保存し、SQLite・写真情報.txt がエラーなく保存され保留フラグが立つこと、Excel を閉じた後の再同期で自動反映されることを確認します。',
    ],
    expected:
      'SQLite (WAL) へ既存資産が非破壊で自動取り込みされ、外付けHDD未接続の過去レコードも削除されず保護され、Excelロック中でも作業が止まらず安全にバックアップ・復元できること。',
  },
  {
    id: 'master-31',
    number: '31',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'SQLite 高速横断検索（旧名義・期間フィルタ）・モデル管理＆名寄せ統合・送付履歴ログ自動記録',
    targetFile: 'phototools_net/src/PhotoTools.App/Forms/ModelManagerForm.vb',
    launchCommand: 'マスター画面「モデル管理」「台帳ビューア」 / トレイ右クリック「モデル管理を開く」',
    steps: [
      'モデル管理画面を開き、モデルごとの総撮影回数・初回/最新撮影日・過去撮影/衣装履歴・個別メモ編集・別名義/旧Xアカウント追加および「別モデルをこのモデルへ名寄せ統合...」が動作することを確認します。',
      '台帳ツリービューア（既定: SQLite DBモード）で、統合した旧名義・旧Xアカウント・衣装名・期間（開始日〜終了日）で瞬時に横断検索できること、また「Excelを開く」「DBモードへ戻す」切替が動作することを確認します。',
      'ギガファイル便送信完了時およびメッセージ作成のクリップボードコピー時に delivery_logs へURL・パスワード・期限・日時が自動記録され、モデル管理画面の「送付履歴ログ」タブから確認・コピーできることを確認します。',
    ],
    expected:
      '改名・Xアカウント変更後も名寄せ統合により1名のモデルとして撮影回数と全過去履歴が一元管理され、旧名義でも横断検索でき、送付履歴も漏れなく自動記録されること。',
  },
  {
    id: 'master-32',
    number: '32',
    categoryKey: 'master',
    categoryLabel: '1. PhotoTools Master',
    title: 'マスター画面 SQLite キャッシュ高速読込・RAW/現像後写真枚数表示・進捗フィルタ（未送付/現像待ち）',
    targetFile: 'phototools_net/src/PhotoTools.App/Forms/MasterForm.vb',
    launchCommand: 'PhotoTools.exe マスター画面 タブ1（進捗フィルタ・RAW/現像列・未送付列）',
    steps: [
      'マスター画面を起動・ステージ切替し、SQLite キャッシュから一覧が即座に表示され、「RAW / 現像」枚数列と「未送付」件数列が表示されることを確認します。',
      '進捗フィルタで「すべて」「未送付あり」「現像待ち (RAWあり/現像0)」「フォルダ名ズレあり」を切り替え、一覧が即座に絞り込まれることを確認します。',
      '「最新の状態に更新」またはタブ3の「全ルート再スキャン＆DB/Excel同期」を実行し、実フォルダ上の追加変更や写真枚数が SQLite と Excel 台帳へ反映されることを確認します。',
    ],
    expected:
      '毎回の全フォルダ再走査待ちなしに一覧が高速表示され、RAW枚数と現像後枚数の差分・未送付件数を一目で把握しながら進捗フィルタで処理待ち案件を即抽出できること。',
  },
];

interface SetupStep {
  step: string;
  title: string;
  command?: string;
  detail: string;
}

const SETUP_STEPS: SetupStep[] = [
  {
    step: '01',
    title: 'PhotoTools 本体 ZIPの取得と単一インストーラー生成・更新適用',
    command: 'StartUpdater.bat  または  publish_installer.bat / publish_public_installer.bat',
    detail:
      '右上の「PhotoTools ZIP」から最新の PhotoTools_Net_*.zip を取得します。既存の作業フォルダがある場合は StartUpdater.bat（PowerShell アップデータ）でバックアップ・展開・ビルドを自動実行でき、publish_installer.bat / publish_public_installer.bat で通常版・配布版・ギガ便単体の単一インストーラーを生成できます。',
  },
  {
    step: '02',
    title: '統合インストール（既存設定・data\\ 保護）',
    command: 'PhotoTools_Setup.exe  /  PhotoTools_Public_Setup.exe  /  GigaFileUploader_Setup.exe',
    detail:
      '通常版・ギガ便単体の既定のインストール先は D:\\PhotoTools（Dドライブが無いPCは %LocalAppData%\\Programs\\PhotoTools）、配布版は %LocalAppData%\\Programs\\PhotoTools_Public です。既存の settings.ini・data\\ はすべて保護され、アプリ別マニフェストにより安全に共存します。',
  },
  {
    step: '03',
    title: '自動テストスイート（全23項目）のサンドボックス検証',
    command: 'dotnet run --project tests\\PhotoTools.Tests\\PhotoTools.Tests.vbproj',
    detail:
      '本番データやExcel台帳を一切触らず、一時サンドボックス上で設定・写真情報・22列Excel台帳・Step1〜6・desktop.ini・トレイ常駐・同日フォルダ切替・インストーラー・フォルダ一括リネーム・ログ清掃に加え、SQLite全7テーブル・自動バックアップ/整合性検証復元・非破壊移行/オフライン保護・モデル名寄せ/横断検索/送付履歴ログまで全23テストを一括検証できます。',
  },
  {
    step: '04',
    title: '初回セットアップ・OS連携・ログ確認（D:\\PhotoTools\\data\\logs）',
    command: 'D:\\PhotoTools\\PhotoTools.exe',
    detail:
      '初回起動時のセットアップ画面（または設定画面のOS連携タブ）から右クリックメニュー・SendTo・phototools:// を一括登録できます。運用中の動作ログとエラーログは D:\\PhotoTools\\data\\logs\\ に自動保存され、マスター画面右上の「ログ確認」からいつでも確認・コピーできます。',
  },
];

function formatNowTimestamp(): string {
  const d = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}/${pad(d.getMonth() + 1)}/${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export default function VerificationChecklistTab({ onSelectFile }: VerificationChecklistTabProps) {
  const [subView, setSubView] = useState<'roadmap' | 'onhold' | 'setup'>('roadmap');
  const [statusFilter, setStatusFilter] = useState<'all' | VerificationStatus>('all');
  const [categoryFilter, setCategoryFilter] = useState<'all' | FeatureCheckItem['categoryKey']>('all');
  const [records, setRecords] = useState<SavedStateMap>(() => {
    try {
      const raw = window.localStorage.getItem(STORAGE_KEY);
      if (!raw) return {};
      const parsed = JSON.parse(raw) as SavedStateMap;
      return parsed && typeof parsed === 'object' ? parsed : {};
    } catch {
      return {};
    }
  });
  const [copiedReport, setCopiedReport] = useState(false);
  const [confirmingReset, setConfirmingReset] = useState(false);

  useEffect(() => {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(records));
    } catch {
      // ignore storage quota errors
    }
  }, [records]);

  const getRecord = (id: string): SavedItemRecord => {
    return (
      records[id] ?? {
        status: 'pending',
        memo: '',
        updatedAt: '',
      }
    );
  };

  const handleStatusChange = (id: string, nextStatus: VerificationStatus) => {
    setRecords((prev) => {
      const cur = prev[id] ?? { status: 'pending', memo: '', updatedAt: '' };
      return {
        ...prev,
        [id]: {
          ...cur,
          status: nextStatus,
          updatedAt: formatNowTimestamp(),
        },
      };
    });
  };

  const handleMemoChange = (id: string, nextMemo: string) => {
    setRecords((prev) => {
      const cur = prev[id] ?? { status: 'pending', memo: '', updatedAt: '' };
      return {
        ...prev,
        [id]: {
          ...cur,
          memo: nextMemo,
          updatedAt: formatNowTimestamp(),
        },
      };
    });
  };

  const stats = useMemo(() => {
    let passed = 0;
    let issue = 0;
    let pending = 0;
    let withMemo = 0;
    for (const item of FEATURE_ITEMS) {
      const rec = records[item.id];
      const st = rec?.status ?? 'pending';
      if (st === 'passed') passed++;
      else if (st === 'issue') issue++;
      else pending++;
      if (rec?.memo && rec.memo.trim().length > 0) withMemo++;
    }
    const total = FEATURE_ITEMS.length;
    const pct = total > 0 ? Math.round((passed / total) * 100) : 0;
    const byCategory = {
      master: FEATURE_ITEMS.filter((i) => i.categoryKey === 'master').length,
      async: FEATURE_ITEMS.filter((i) => i.categoryKey === 'async').length,
      sync: FEATURE_ITEMS.filter((i) => i.categoryKey === 'sync').length,
      giga: FEATURE_ITEMS.filter((i) => i.categoryKey === 'giga').length,
      msg: FEATURE_ITEMS.filter((i) => i.categoryKey === 'msg').length,
      ai: FEATURE_ITEMS.filter((i) => i.categoryKey === 'ai').length,
    };
    return { total, passed, issue, pending, withMemo, pct, byCategory };
  }, [records]);

  const filteredItems = useMemo(() => {
    return FEATURE_ITEMS.filter((item) => {
      if (categoryFilter !== 'all' && item.categoryKey !== categoryFilter) return false;
      const st = records[item.id]?.status ?? 'pending';
      if (statusFilter !== 'all' && st !== statusFilter) return false;
      return true;
    });
  }, [categoryFilter, statusFilter, records]);

  const buildPlainTextReport = (): string => {
    const lines: string[] = [
      `PhotoTools Master & 拡張機能 動作確認メモ (${formatNowTimestamp()})`,
      `進捗: 確認OK ${stats.passed}/${stats.total}件 / 要再確認 ${stats.issue}件 / 未確認 ${stats.pending}件`,
      '================================================================',
      '',
    ];
    for (const item of FEATURE_ITEMS) {
      const rec = getRecord(item.id);
      const statusLabel =
        rec.status === 'passed' ? '[確認OK]' : rec.status === 'issue' ? '[要再確認]' : '[未確認]';
      lines.push(`${statusLabel} ${item.number}. ${item.title} (${item.categoryLabel})`);
      if (rec.updatedAt) {
        lines.push(`  更新日時: ${rec.updatedAt}`);
      }
      if (rec.memo.trim().length > 0) {
        lines.push(`  メモ: ${rec.memo.trim().replace(/\r?\n/g, ' / ')}`);
      }
      lines.push('');
    }
    lines.push('================================================================');
    lines.push('【SQLite ローカルDB化 (v1.3.0 実装完了)】');
    lines.push('[完了] SQLite ローカルDB化（Phase 1〜3 一括実装済）');
    lines.push('  - DB: D:\\PhotoTools\\data\\phototools.db (Microsoft.Data.Sqlite v9.0.0 / WAL / 起動時1日1回・直近7世代自動バックアップ)');
    lines.push('  - 同期: 写真情報.txt・scene.txt ハイブリッド / 撮影台帳.xlsx DB正・保存時自動同期 / 定型文テンプレートDB移行');
    lines.push('  - テーブル: 全7テーブル (shoots / folders / models / model_aliases / folder_persons / delivery_logs / message_templates)');
    lines.push('  - UI: ModelManagerForm（名寄せ・履歴・送付ログ）・LedgerViewerForm（SQLite横断検索）・MasterForm（枚数キャッシュ・進捗フィルタ）・SettingsForm（DB管理タブ）');
    return lines.join('\r\n');
  };

  const handleCopyReport = async () => {
    try {
      await navigator.clipboard.writeText(buildPlainTextReport());
      setCopiedReport(true);
      window.setTimeout(() => setCopiedReport(false), 2500);
    } catch {
      // ignore clipboard errors
    }
  };

  const handleDownloadReport = () => {
    const content = buildPlainTextReport();
    const blob = new Blob([content], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    const now = new Date();
    const pad = (n: number) => String(n).padStart(2, '0');
    a.href = url;
    a.download = `PhotoTools_確認メモ_${now.getFullYear()}${pad(now.getMonth() + 1)}${pad(now.getDate())}.txt`;
    document.body.appendChild(a);
    a.click();
    window.setTimeout(() => {
      a.remove();
      URL.revokeObjectURL(url);
    }, 5000);
  };

  const handleResetAll = () => {
    setRecords({});
    setConfirmingReset(false);
  };

  return (
    <div className="space-y-6">
      {/* Top Workspace Mode Bar */}
      <section className="bg-white border border-slate-200 p-5 space-y-4">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
          <div className="space-y-1">
            <h1 className="text-base font-bold text-slate-900">
              PhotoTools Master & 拡張ロードマップ機能 動作確認シート
            </h1>
            <p className="text-xs text-slate-600">
              実装済みの全{stats.total}機能を1つずつ実機で確認し、判定ステータスと気づき・エラー内容をメモできます（ブラウザに自動保存されます）。
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-1 p-1 bg-slate-100 self-start shrink-0">
            <button
              type="button"
              onClick={() => setSubView('roadmap')}
              className={`px-3 py-1.5 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                subView === 'roadmap'
                  ? 'bg-white text-slate-900 font-semibold shadow-2xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              追加機能チェック・メモ ({stats.total}項目)
            </button>
            <button
              type="button"
              onClick={() => setSubView('onhold')}
              className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                subView === 'onhold'
                  ? 'bg-white text-emerald-900 font-semibold shadow-2xs'
                  : 'text-emerald-800 hover:text-emerald-950'
              }`}
            >
              <Database className="w-3.5 h-3.5 shrink-0" />
              <span>SQLite DB化仕様 (v1.3.0 完了)</span>
            </button>
            <button
              type="button"
              onClick={() => setSubView('setup')}
              className={`px-3 py-1.5 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                subView === 'setup'
                  ? 'bg-white text-slate-900 font-semibold shadow-2xs'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              展開・初期セットアップ手順
            </button>
          </div>
        </div>

        {subView === 'roadmap' && (
          <>
            {/* Progress & Export Strip */}
            <div className="pt-3 border-t border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-4">
              <div className="flex-1 space-y-2">
                <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-600 font-mono tabular-nums">
                  <span className="font-semibold text-slate-900">
                    確認OK: {stats.passed} / {stats.total} ({stats.pct}%)
                  </span>
                  <span aria-hidden="true">·</span>
                  <span className="text-amber-700">要再確認: {stats.issue}</span>
                  <span aria-hidden="true">·</span>
                  <span>未確認: {stats.pending}</span>
                  <span aria-hidden="true">·</span>
                  <span>メモ記入済: {stats.withMemo}</span>
                </div>
                <div className="h-2 w-full bg-slate-100 overflow-hidden">
                  <div
                    className="h-full bg-emerald-600 transition-transform duration-150 origin-left"
                    style={{ transform: `scaleX(${stats.total > 0 ? stats.passed / stats.total : 0})` }}
                  />
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2 shrink-0">
                <button
                  type="button"
                  onClick={handleCopyReport}
                  className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border border-slate-300 bg-white text-slate-800 hover:bg-slate-50 whitespace-nowrap shrink-0 transition-colors"
                >
                  {copiedReport ? (
                    <>
                      <Check className="w-3.5 h-3.5 text-emerald-600" />
                      <span>結果をコピーしました</span>
                    </>
                  ) : (
                    <>
                      <ClipboardCopy className="w-3.5 h-3.5 text-slate-500" />
                      <span>確認結果・メモをコピー</span>
                    </>
                  )}
                </button>

                <button
                  type="button"
                  onClick={handleDownloadReport}
                  className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border border-slate-300 bg-white text-slate-800 hover:bg-slate-50 whitespace-nowrap shrink-0 transition-colors"
                >
                  <Download className="w-3.5 h-3.5 text-slate-500" />
                  <span>メモをTXT保存</span>
                </button>

                {!confirmingReset ? (
                  <button
                    type="button"
                    onClick={() => setConfirmingReset(true)}
                    className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border border-slate-200 text-slate-600 hover:text-slate-900 hover:bg-slate-50 whitespace-nowrap shrink-0 transition-colors"
                  >
                    <RotateCcw className="w-3.5 h-3.5" />
                    <span>リセット</span>
                  </button>
                ) : (
                  <div className="inline-flex items-center gap-1.5">
                    <button
                      type="button"
                      onClick={handleResetAll}
                      className="px-2.5 py-1.5 text-xs font-semibold bg-red-600 text-white hover:bg-red-700 whitespace-nowrap shrink-0 transition-colors"
                    >
                      全消去する
                    </button>
                    <button
                      type="button"
                      onClick={() => setConfirmingReset(false)}
                      className="px-2.5 py-1.5 text-xs font-medium border border-slate-300 bg-white text-slate-700 hover:bg-slate-50 whitespace-nowrap shrink-0 transition-colors"
                    >
                      キャンセル
                    </button>
                  </div>
                )}
              </div>
            </div>

            {/* Category & Status Filters */}
            <div className="pt-3 border-t border-slate-200 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-1">
                {(
                  [
                    { id: 'all', label: `全カテゴリ (${stats.total})` },
                    { id: 'master', label: `1. Master・設定・更新 (${stats.byCategory.master})` },
                    { id: 'async', label: `2. 非同期・MEGAログ (${stats.byCategory.async})` },
                    { id: 'sync', label: `3. フォルダ同期・X分離 (${stats.byCategory.sync})` },
                    { id: 'giga', label: `4. ギガファイル便 (${stats.byCategory.giga})` },
                    { id: 'msg', label: `5. 送付メッセージ (${stats.byCategory.msg})` },
                    { id: 'ai', label: `6. AIキャラ判定 (${stats.byCategory.ai})` },
                  ] as const
                ).map((cat) => (
                  <button
                    key={cat.id}
                    type="button"
                    onClick={() => setCategoryFilter(cat.id)}
                    className={`px-2.5 py-1 text-xs font-medium whitespace-nowrap shrink-0 transition-colors ${
                      categoryFilter === cat.id
                        ? 'bg-slate-900 text-white'
                        : 'bg-slate-100 text-slate-600 hover:text-slate-900'
                    }`}
                  >
                    {cat.label}
                  </button>
                ))}
              </div>

              <div className="flex items-center gap-1 self-start">
                {(
                  [
                    { id: 'all', label: 'すべて' },
                    { id: 'pending', label: '未確認のみ' },
                    { id: 'passed', label: '確認OK' },
                    { id: 'issue', label: '要再確認' },
                  ] as const
                ).map((st) => (
                  <button
                    key={st.id}
                    type="button"
                    onClick={() => setStatusFilter(st.id)}
                    className={`px-2.5 py-1 text-xs font-medium whitespace-nowrap shrink-0 border transition-colors ${
                      statusFilter === st.id
                        ? 'border-slate-900 bg-slate-900 text-white'
                        : 'border-slate-200 bg-white text-slate-600 hover:text-slate-900'
                    }`}
                  >
                    {st.label}
                  </button>
                ))}
              </div>
            </div>
          </>
        )}
      </section>

      {subView === 'roadmap' && (
        <section className="bg-emerald-50/70 border border-emerald-300 px-5 py-3.5 flex flex-col md:flex-row md:items-center justify-between gap-3">
          <div className="space-y-0.5 min-w-0">
            <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs">
              <span className="inline-flex items-center gap-1 font-bold text-emerald-900">
                <CheckCircle2 className="w-3.5 h-3.5 shrink-0" />
                <span>v1.3.0 実装完了</span>
              </span>
              <span className="text-emerald-400" aria-hidden="true">·</span>
              <span className="font-semibold text-slate-900">
                SQLite ローカルDB化（Phase 1〜3 一括反映済）
              </span>
            </div>
            <p className="text-xs text-slate-700 leading-relaxed">
              全7テーブル・txtハイブリッド＆Excel自動同期・起動時1日1回/7世代バックアップ・モデル管理＆名寄せ・送付履歴自動記録・RAW/現像後枚数キャッシュを実装済みです（項目30〜32で確認可能）。
            </p>
          </div>

          <button
            type="button"
            onClick={() => setSubView('onhold')}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-semibold bg-slate-900 text-white hover:bg-slate-800 whitespace-nowrap shrink-0 self-start md:self-center transition-colors"
          >
            <span>DB仕様書を見る</span>
            <ArrowRight className="w-3.5 h-3.5" />
          </button>
        </section>
      )}

      {subView === 'onhold' ? (
        <SqliteDbPlanSection />
      ) : subView === 'roadmap' ? (
        filteredItems.length === 0 ? (
          <section className="bg-white border border-slate-200 p-8 text-center space-y-3">
            <p className="text-sm font-medium text-slate-800">
              現在の絞り込み条件に一致する確認項目はありません。
            </p>
            <button
              type="button"
              onClick={() => {
                setCategoryFilter('all');
                setStatusFilter('all');
              }}
              className="px-3.5 py-1.5 text-xs font-medium bg-slate-900 text-white hover:bg-slate-800 transition-colors"
            >
              フィルタを解除して全項目を表示
            </button>
          </section>
        ) : (
          <section className="bg-white border border-slate-200 divide-y divide-slate-200">
            {filteredItems.map((item) => {
              const rec = getRecord(item.id);
              return (
                <article key={item.id} className="p-5 space-y-4">
                  {/* Row 1: Title, Metadata & Status Selector */}
                  <div className="flex flex-col lg:flex-row lg:items-start justify-between gap-4">
                    <div className="space-y-1 min-w-0">
                      <div className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs text-slate-500">
                        <span className="font-mono font-semibold text-slate-700 tabular-nums">
                          項目 {item.number}
                        </span>
                        <span aria-hidden="true">·</span>
                        <span>{item.categoryLabel}</span>
                        <span aria-hidden="true">·</span>
                        <button
                          type="button"
                          onClick={() => onSelectFile(item.targetFile)}
                          className="inline-flex items-center gap-1 font-mono text-slate-700 hover:text-slate-950 underline underline-offset-2"
                        >
                          <FileCode2 className="w-3.5 h-3.5 shrink-0" />
                          <span>{item.targetFile}</span>
                        </button>
                        {rec.updatedAt && (
                          <>
                            <span aria-hidden="true">·</span>
                            <span className="font-mono tabular-nums">記録: {rec.updatedAt}</span>
                          </>
                        )}
                      </div>
                      <h2 className="text-sm font-bold text-slate-900">{item.title}</h2>
                    </div>

                    {/* Interactive Status Buttons */}
                    <div className="flex items-center gap-1.5 shrink-0 self-start">
                      <button
                        type="button"
                        onClick={() => handleStatusChange(item.id, 'pending')}
                        className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border whitespace-nowrap shrink-0 transition-colors ${
                          rec.status === 'pending'
                            ? 'border-slate-800 bg-slate-800 text-white'
                            : 'border-slate-200 bg-white text-slate-600 hover:text-slate-900'
                        }`}
                      >
                        <Circle className="w-3.5 h-3.5" />
                        <span>未確認</span>
                      </button>

                      <button
                        type="button"
                        onClick={() => handleStatusChange(item.id, 'passed')}
                        className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border whitespace-nowrap shrink-0 transition-colors ${
                          rec.status === 'passed'
                            ? 'border-emerald-700 bg-emerald-700 text-white'
                            : 'border-slate-200 bg-white text-slate-600 hover:text-emerald-800'
                        }`}
                      >
                        <CheckCircle2 className="w-3.5 h-3.5" />
                        <span>確認OK</span>
                      </button>

                      <button
                        type="button"
                        onClick={() => handleStatusChange(item.id, 'issue')}
                        className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium border whitespace-nowrap shrink-0 transition-colors ${
                          rec.status === 'issue'
                            ? 'border-amber-700 bg-amber-700 text-white'
                            : 'border-slate-200 bg-white text-slate-600 hover:text-amber-800'
                        }`}
                      >
                        <AlertTriangle className="w-3.5 h-3.5" />
                        <span>要再確認</span>
                      </button>
                    </div>
                  </div>

                  {/* Row 2: Two-column Procedure + Memo */}
                  <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 pt-1">
                    <div className="lg:col-span-7 space-y-2.5">
                      <div className="inline-flex items-center gap-2 px-2.5 py-1 bg-slate-950 text-slate-100 font-mono text-xs max-w-full">
                        <Terminal className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                        <span className="truncate">{item.launchCommand}</span>
                      </div>

                      <div className="space-y-1">
                        <div className="text-xs font-semibold text-slate-800">確認手順:</div>
                        <ol className="list-decimal list-inside space-y-1 text-xs text-slate-700 leading-relaxed">
                          {item.steps.map((st, i) => (
                            <li key={i}>{st}</li>
                          ))}
                        </ol>
                      </div>

                      <div className="text-xs text-slate-600 leading-relaxed pt-0.5">
                        <span className="font-semibold text-slate-800">期待される動作: </span>
                        {item.expected}
                      </div>
                    </div>

                    <div className="lg:col-span-5 flex flex-col space-y-1.5">
                      <label
                        htmlFor={`memo-${item.id}`}
                        className="text-xs font-semibold text-slate-700 flex items-center justify-between"
                      >
                        <span>確認メモ（結果・気になった挙動・エラー内容など）</span>
                        {rec.memo.trim().length > 0 && (
                          <span className="font-normal text-[11px] text-emerald-700">自動保存済</span>
                        )}
                      </label>
                      <textarea
                        id={`memo-${item.id}`}
                        rows={4}
                        value={rec.memo}
                        onChange={(e) => handleMemoChange(item.id, e.target.value)}
                        placeholder="例: 正常に起動・表示された / 〇〇のボタンを押した時に△△になった 等"
                        className="w-full flex-1 px-3 py-2 text-xs text-slate-900 bg-slate-50 border border-slate-200 focus:bg-white focus:border-slate-900 focus:outline-none leading-relaxed resize-y"
                      />
                    </div>
                  </div>
                </article>
              );
            })}
          </section>
        )
      ) : (
        <section className="bg-white border border-slate-200">
          <div className="px-5 py-4 border-b border-slate-200">
            <h2 className="text-sm font-bold text-slate-900">Windows 実機への展開・初期セットアップ手順</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              最新ZIPをダウンロード後、以下の手順で D:\PhotoTools\ へ展開・更新してから全{stats.total}項目の動作確認を行ってください。
            </p>
          </div>
          <div className="divide-y divide-slate-200">
            {SETUP_STEPS.map((s) => (
              <div key={s.step} className="p-5 flex flex-col md:flex-row gap-4">
                <div className="w-16 shrink-0">
                  <span className="font-mono text-xs font-bold text-slate-900 tabular-nums">
                    STEP {s.step}
                  </span>
                </div>
                <div className="flex-1 space-y-2">
                  <h3 className="text-sm font-semibold text-slate-900">{s.title}</h3>
                  <p className="text-xs text-slate-600 leading-relaxed">{s.detail}</p>
                  {s.command && (
                    <div className="inline-flex items-center gap-2 px-3 py-1.5 bg-slate-950 text-slate-100 font-mono text-xs">
                      <Terminal className="w-3.5 h-3.5 text-slate-400 shrink-0" />
                      <span>{s.command}</span>
                    </div>
                  )}
                </div>
              </div>
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
