# PhotoTools 更新履歴（CHANGELOG）

## バージョン番号ルール（Major.Minor.Build.Revision）

PhotoTools（VB.NET版）のバージョンは **4桁（`A.B.C.D`）** で管理し、**ZIP を更新した際は必ず番号を上げます**。

| 桁 | 意味 | 上げるタイミング |
|---|---|---|
| 1桁目（`A`） | Major | ユーザーから明示的に指示があった時 |
| 2桁目（`B`） | Minor | 大きな仕様追加・新機能追加があった時 |
| 3桁目（`C`） | Build | 修正を含む小さな追加・改善があった時 |
| 4桁目（`D`） | Revision | ビルド失敗やエラー対処のみを行った時（※更新履歴には原則記載しない） |

---

## v1.5.1.0

### 機能追加・改善
- **JPEG が無いフォルダでの RAW サムネイル・拡大プレビュー表示に対応**
  - 写真サムネイル一覧（`PhotoThumbnailGalleryDialog`）および被写体プロパティのサンプル表示（`PhotoInfoEditorForm`）にて、JPEG 等の通常画像がある場合は従来どおり通常画像のみを表示し、**通常画像が無い場合のみ RAW ファイルを自動で一覧・プレビュー表示**するように対応（ボタン・タイトル・ビューアに `RAW` バッジを表示）。
  - RAW ファイル内の内蔵プレビュー JPEG を直接・非ロックで抽出するデコーダーを `SampleImageService` に追加（ARW / CR2 / CR3 / NEF / NRW / DNG / RAF / ORF / RW2 / PEF / SRW 等の主要形式＋EXIF向き自動補正に対応）。Windows の「RAW 画像拡張機能」が未導入の環境でも高速にサムネイル・拡大表示が可能（未対応形式のみ Windows シェルサムネイルへフォールバック）。
  - 取込・仕分け画面（`ImportSortDialog`）の RAW 専用ショットのサムネイルおよびプレビュー表示にも同じ内蔵 JPEG 抽出を適用。

---

## v1.5.0.0

### 大きな仕様追加
- **Picolin 配布連携機能（第2のギガファイル便扱い・B案実装）**
  - `PhotoInfoDocument`・`写真情報.txt`（`【Picolinリンク】` / `【Picolinパスワード】` / `【Picolin保持期限】`）・SQLite DB（`folders` テーブルへ `picolin_url` / `picolin_password` / `picolin_expiry` 列を自動マイグレーション追加、スキーマ v3）に Picolin 配布項目を正式追加。
  - **Picolin 連携・URL 自動取込画面（`PicolinAssistDialog`）** を新設。
    - **「Picolin とフォルダを開く (D&D準備)」** ボタンで `https://picolin.jp/` と対象フォルダを選択状態で同時に開き、フォルダ単位のドラッグ＆ドロップを補助。
    - 画面表示中はクリップボードを監視し、Picolin の共有URL（および任意のパスワード・保持期限を含むテキスト）をコピーした瞬間に `写真情報.txt` と SQLite へ自動保存。複数フォルダ時は次の未登録フォルダへ自動移動。
  - **送付メッセージ作成画面（`MessageComposerForm`）** に **「Picolin追加」** チェックボックス・**「Picolin連携・取込」** ボタン・一覧の `Picolin` 状況列を追加。`{データリンク}` へ MEGA／ギガファイル便と並べて `Picolin：` ブロック（URL・パスワード・保持期間）を出力し、未登録・期限切れフォルダがある場合は登録画面へ案内。送付履歴ログ（`delivery_logs`）にも対応。
  - **被写体プロパティ（`PhotoInfoEditorForm`）** に Picolin リンク欄・`Picolin連携`・`コピー`・`開く` ボタンを追加。
  - **日次ワークフロー（`DailyWorkflowForm`）** の下部操作バーおよび右クリックメニューに **「Picolin連携」** を追加。

---

## v1.4.1.1

### 新機能追加
- **X DM 自動貼り付け機能（Google Chrome / Microsoft Edge 対応）**
  - 送付メッセージ作成画面（`MessageComposerForm`）に **「X DMに貼り付け」** ボタンを追加。
  - Chrome / Edge の実ブラウザを自動操作（CDP）し、送信先アカウントの X プロフィール → DM ボタン → DM 入力欄へメッセージを自動貼り付け。
  - 誤送信防止のため送信ボタン押下や Enter 送信は一切行わず、貼り付け完了状態でブラウザを前面表示して終了。
  - 設定画面（`SettingsForm`）の「フォルダ・台帳パス」タブに、連携ブラウザ選択（自動検出：Chrome 優先 → Edge／Google Chrome／Microsoft Edge）、任意 `.exe` 指定、および **「Xログイン確認」** ボタンを追加。Chrome・Edge それぞれ独立した専用プロファイルでログイン状態を保持。

### 機能強化・改善
- **Luminar 現像完了監視への GPU 使用率監視追加**
  - 監視対象を CPU のみから **CPU＋GPU（PDH GPU Engine counters・子プロセス含む）** へ拡張。GPU 高負荷時に CPU 負荷が一時低下しても現像完了と誤判定しないように改善。
  - `Step3MonitorDialog` 上に GPU 使用率（%）を表示し、完了通知の安定待機判定にも GPU 負荷を反映。
- **4桁バージョン管理の統一・ZIP ファイル名連動**
  - 全プロジェクト（`Core` / `App` / `GigaFile` / `LegacyScanner` / `Installer`）および画面タイトル・ログ・ZIP ファイル名（`PhotoTools_Net_v1.4.1.1.zip`）を 4桁表記へ統一。

---

## v1.3.15.0

### 機能改善・不具合修正
- **Excel 台帳更新のバックグラウンド非同期化（保存レスポンス高速化）**
  - 被写体情報保存・送付済み更新時は `写真情報.txt` と SQLite DB のみ即時反映し、時間のかかる Excel 管理台帳（`写真管理一覧.xlsx`）および閲覧用コピーの更新は直列化されたバックグラウンドワーカーへ自動委譲（連続保存の自動まとめ・ロック時リトライ・終了時フラッシュ対応）。
- **マスター画面「再スキャン（最新化）」時の SQLite 同期漏れ修正**
  - マスター画面でフォルダを再スキャンした際に、検出された最新の日付フォルダ構成・枚数キャッシュを SQLite DB へも同期反映し、タブ切替後も最新一覧が保持されるように修正。
- **日次ワークフロー画面の下部ボタン文字かぶり修正**
  - 日次ワークフロー画面（`DailyWorkflowForm`）下部の操作ボタン群およびステータス表示の重なりを解消し、視認性を改善。

---

## v1.3.0.0

### 大きな仕様追加
- **SQLite ローカルデータベース化（ハイブリッド同期基盤）**
  - `phototools.db`（WAL モード）を中核としたローカル DB を導入し、既存の `写真情報.txt`・`scene.txt`・Excel 管理台帳（22列）とハイブリッド同期。
  - 初回起動時の非破壊自動移行、1日1回の自動バックアップ（7世代保持）、`PRAGMA integrity_check` 付き復元、未接続ドライブデータの保全に対応。
- **モデル管理・名寄せ統合・送付履歴ログ**
  - `ModelManagerForm` を新設し、モデルの旧名義・別名管理、同一人物の名寄せ統合、X アカウント横断検索に対応。
  - メッセージコピー／X DM 貼り付け時の送付履歴（`delivery_logs`）を自動記録。
- **マスター画面 SQLite 高速起動・写真枚数キャッシュ・進捗フィルタ**
  - SQLite キャッシュによる即座の一覧表示、取込／RAW／現像後の写真枚数表示、進捗絞り込み（未送付あり／現像待ち／フォルダ名ズレあり）を実装。
- **GitHub Releases 連携アップデート確認・アプリ内ヘルプ／完全マニュアル**
  - `AboutDialog` に GitHub 最新リリース確認・ワンクリックインストーラー更新機能を追加（設定は `github_update.json` へ分離保存）。
  - `HelpCenterForm` / `HelpContentService` による各画面 F1 コンテキストヘルプと HTML マニュアル出力を追加。
- **MEGA リンクバックグラウンド自動補完キュー**
  - `MegaBackgroundQueueService` により、未取得フォルダの MEGA 共有リンクを空き時間に自動取得して一覧へ反映。

---

## v1.2.0.0

### 大きな仕様追加
- **日次ワークフロー Step 1〜7 拡張・Luminar 連携・完了監視＆Discord リモート通知**
  - Step 2 仕分け支援（`ImportSortDialog`）、Step 3 RAW 移動・複製、Step 4 Luminar 現像起動補助（`LuminarNeoLauncherService`）＆現像完了監視（`Step3MonitorDialog` / `LuminarExportMonitorService`）、Step 5 固定現像出力先からの自動移動監視＆一括移動、Step 6 現像比較・削除（`Step4CompareDialog`）、Step 7 長期アーカイブ移動プログレス（`ArchiveMoveProgressDialog`）を整備。
  - 現像完了後の PC シャットダウン／スリープカウントダウン（`PowerActionCountdownDialog`）および Discord Bot による外出先スマートフォンからのリモート操作・完了通知（`DiscordRemoteService`）を実装。
- **写真タイルギャラリー・サンプル画像ビューア・同日フォルダ切替ナビ**
  - `PhotoThumbnailGalleryDialog`（非ロック高速サムネイル一覧・送付前の写真確認）および `SampleImageViewerDialog` を実装。
  - 被写体プロパティ画面（`PhotoInfoEditorForm`）に同日フォルダの前後切替・ドロップダウン切替・未保存確認・「保存して閉じる」3ボタン構成を追加。
- **過去フォルダ X アカウント発掘ツール（`PhotoTools.LegacyScanner`）**
  - 過去フォルダ内の QR コード・画像・テキストから X アカウントを検出し、確認プレビュー付きで一括適用できる独立ツールを追加。
- **送付メッセージ作成の高度化（メンバー一覧・同日まとめ送付・撮影区分別定型文）**
  - 左ペインのメンバー一覧から対象フォルダを一括チェックできる UI、撮影区分（イベント／併せ／個撮等）に応じた定型文自動選択、MEGA コメントプリセット管理を実装。

---

## v1.1.0.0

### 大きな仕様追加
- **単一 EXE インストーラー＆`D:\PhotoTools` 統合導入（`PhotoTools.Installer`）**
  - `PhotoTools_Setup.exe` / `GigaFileUploader_Setup.exe` の単一ファイルインストーラー生成スクリプトと導入マニフェスト共存機構を実装。既存の `settings.ini`・`data\`・旧 PowerShell 資産を保護して安全に更新・アンインストール可能に。
- **システムトレイ常駐・Windows 自動起動・OS 連携セットアップ**
  - タスクトレイ常駐（`--tray`）、Windows 起動時自動起動、フォルダ右クリックメニュー・送る（SendTo）・`phototools://` カスタムプロトコルの一括登録／全解除と初回セットアップウィザード（`FirstRunSetupDialog`）を実装。
- **エクスプローラー フォルダ説明（`desktop.ini` InfoTip）自動反映**
  - `写真情報.txt` / `scene.txt` 保存時にエクスプローラーのポップアップ説明へ自動反映し、設定画面から全フォルダ一括反映にも対応（ギガファイル便 ZIP 圧縮時は自動除外）。
- **動作ログ・エラーログ基盤＆ログ確認ビューア**
  - `AppLogger`（30日自動ローテーション・詳細ダンプ出力）、`LogViewerDialog`（マスター画面右上の異常件数バッジ付き）、コピー可能な `ErrorReportDialog` を実装。
- **フォルダ一括リネーム・台帳ツリービューア**
  - `FolderRenameDialog`（取込・現像後・RAW 3ルート一括同期リネーム）および `LedgerViewerForm` を追加。

---

## v1.0.0.0（REV-69）

### 初期リリース（VB.NET Windows Forms 並行版）
- PowerShell 版の全機能を VB.NET Windows Forms（`PhotoTools.Core` / `PhotoTools.App` / `PhotoTools.GigaFile` / `PhotoTools.Tests`）へ完全移植。
- 22列 OpenXML Excel 台帳（`HYPERLINK`・`readOnlyRecommended`・OS 名前付き Mutex・閲覧用コピー・全8ルート自動補完＆リンク修復）、MEGA 連携、ギガファイル便アップローダー、Gemini AI キャラ名検索（DPAPI 暗号化・顔マスク）を搭載。
