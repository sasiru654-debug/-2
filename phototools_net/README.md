# PhotoTools（Windows Forms / VB.NET / .NET 11.0 / Visual Studio 2026 対応）

**PhotoTools**（Windows Forms / VB.NET）ソリューションです。高速起動・単一インストーラー統合導入（通常版 / 配布版）・動作／エラーログ基盤・SQLite＋Excel台帳連携を備えています。
Visual Studio 2026 の **`.NET 11.0 (net11.0-windows)`** をターゲットにしており、`PhotoTools.sln` を開いて `dotnet restore` 後にそのままビルド・フォームデザイナー編集・デバッグ実行できます。

## プロジェクト構成

- **`PhotoTools.Core`** (`net11.0-windows` クラスライブラリ)
  - `settings.ini`、`写真情報.txt`、`scene.txt`、エクスプローラー フォルダ説明（`desktop.ini` InfoTip 自動反映＆一括反映）、各種履歴・定型文 JSON、DPAPI APIキー（`crypt32.dll` 直結）、22列 OpenXML Excel台帳（`HYPERLINK`・`readOnlyRecommended`・OS名前付きMutex・閲覧用コピー・全8ルート補完＆リンク修復）、Step 1〜7 ワークフロー、フォルダ一括リネーム、MEGA、Googleドライブ（rclone連携）、撮影データ分析・EXIF集計（ExifTool連携＋SQLite全タグ保存）、ギガファイル便、Picolin、Gemini AIキャラ判定、単独インストーラー管理、ロガー（`AppLogger`）、コピー可能エラーダイアログ（`ErrorReportDialog`）の全業務ロジック。
- **`PhotoTools.App`** (`PhotoTools.exe` / WinExe)
  - 全画面（`MasterForm`, `DailyWorkflowForm`, `Step3MonitorDialog`, `Step4CompareDialog`, `PhotoInfoEditorForm`, `FolderRenameDialog`, `MessageComposerForm`, `CharacterLookupDialog`, `SettingsForm`, `MegaProgressDialog`, `GoogleDriveProgressDialog`, `PhotoStatsForm`, `PhotoExifScanDialog`, `XHistorySearchDialog`, `RelatedFoldersDialog`, `FirstRunSetupDialog`, `LogViewerDialog`, `FeatureSetupWizardDialog`, `HelpCenterForm`, `AboutDialog` 等）を搭載。
  - すべての画面を `.vb` と `.Designer.vb` に分離しており、Visual Studio の Windows フォームデザイナーでそのまま開いて編集可能です。
- **`PhotoTools.GigaFile`** (`GigaFileUploader.exe` / WinExe)
  - 単独起動・ドラッグ＆ドロップ・「送る（SendTo）」に対応した独立ギガファイル便送信アプリ（`GigaFileUploadForm.vb` + `.Designer.vb`）。
- **`PhotoTools.Installer`** (`PhotoTools_Setup.exe` / `PhotoTools_Public_Setup.exe` / `GigaFileUploader_Setup.exe`)
  - 単一EXEインストーラーウィザード。通常版・ギガ便単体は既定で **`D:\PhotoTools`**（`D:\` 未存在時は `%LocalAppData%\Programs\PhotoTools`）、配布版は **`%LocalAppData%\Programs\PhotoTools_Public`** へ安全に配置します。
- **`PhotoTools.Tests`** (コンソール自動テストランナー / ゼロNuGet)
  - サンドボックス上で設定・写真情報・22列Excel台帳・8ルート補完・Step 1〜7・desktop.ini フォルダ説明反映＆ZIP除外・Canon 8文字正規化・MEGA URL抽出・定型文展開・DPAPI暗号化・共存インストーラー・非ロックサムネイル・フォルダ一括リネーム・ログ＆30日自動清掃の全テストを一括検証します。

## 通常版と配布版（配布モード）の違い

- **通常版 (`PhotoTools_Setup.exe`)**: 通常モードは設定値に関わらず常にフル機能（RAW・現像・アーカイブ・3段階管理・MEGA・Luminar・Discord・Gemini AIキャラ検索すべてON）で動作し、設定画面の機能ON/OFF欄と初回ウィザードは非表示です。設定画面「プロフィール・モード」タブでテスト用に **配布モード** を ON にすると、機能ON/OFF設定が有効化され各画面のタイトル末尾に **`[配布モード]`** が表記されます（既存のパス・APIキー・トークン・MEGA設定・リンクは一切消去されません）。
- **配布版 (`PhotoTools_Public_Setup.exe`)**: 配布モード専用パッケージです（タイトルに `[配布モード]` は付かず通常タイトルのまま動作します）。
- **配布モード時の UI・構成**: 管理段階を単一の「管理中」フォルダ＋任意で「長期アーカイブ（アーカイブON時のみ）」の最大2段階へ統合し、**MEGA・Luminar・Discord（タブごと）・Gemini AIキャラ検索（ボタン＆タブごと）・作業用ルート2**、および機能設定で OFF にした **RAW・現像・アーカイブ** 関連のボタン・入力欄・絞込選択肢・枚数項目をすべて非表示・自動整理します。
- **Google ドライブ連携（rclone / 通常モード・配布モード両対応）**: 設定画面「Googleドライブ連携」タブから独立して ON / OFF 切替可能（既定 OFF）。GCP プロジェクト作成や API キー発行は不要で、各自の PC で導入した `rclone`（`rclone config` でブラウザ認証済み）経由の `rclone link` により共有リンクを自動取得・保存（`写真情報.txt` の `【Googleドライブリンク】`・SQLite `folders.google_drive_url`）・送付メッセージ反映（`{データリンク}` / `{GoogleドライブURL}`）を行えます。OFF 時は関連 UI を非表示にしつつ保存済み設定・URL を非破壊で保持します。
- **撮影データ分析・EXIF集計（ExifTool / 通常モード・配布モード両対応）**: 設定画面「撮影データ分析」タブから独立して ON / OFF 切替可能（既定 OFF）。`exiftool.exe` により写真の EXIF・Canon 固有 MakerNotes（F値・SS・ISO・露出補正・測光・撮影モード `Fv` 含む・ドライブ・WB補正・ピクチャースタイル・ストロボ調光補正等）を含む全タグを SQLite DB（`photo_exif_records`）へ自動／手動一括登録し、22軸ランキング＆分布表・2軸クロス集計・全タグインスペクタ・UTF-8 BOM CSV 出力を行えます。

## 統一インストール先とデータ保護

- **既定インストール先**: `PhotoTools.exe`（通常版）・`GigaFileUploader.exe`（ギガ便単体）は既定で **`D:\PhotoTools`**（`D:\` ドライブが存在しない環境は `%LocalAppData%\Programs\PhotoTools`）、配布版は `%LocalAppData%\Programs\PhotoTools_Public` へ配置されます。
- **安全な共存と保護**:
  - アプリ別の導入マニフェスト（`install_manifest_PhotoTools_Net.json` / `install_manifest_PhotoTools_Public.json` / `install_manifest_PhotoTools_GigaFile.json`）で管理するため、片方のアップデートやアンインストール時にもう片方の実行ファイルは削除されません。
  - 既存の `settings.ini` や `data\`（ログ・履歴・定型文・SQLite DB・APIキー等）は一切削除・上書きせず保護します。
- **インストーラーの出力**: ルートの **`publish_installer.bat`**（通常版＋ギガ便単体）、**`publish_public_installer.bat`**（配布版）、または **`StartUpdater.bat`** を実行すると、`publish\Installer\` へ単一ファイルインストーラーを生成します。

## 動作ログ・エラーログ

- **出力先**: `D:\PhotoTools\data\logs\`（インストール先またはデータディレクトリ配下の `data\logs\`）
- **ログファイル**:
  - `process_yyyyMMdd.log` — 起動・設定保存・Step 1〜7・被写体保存・フォルダ一括リネーム・ギガ便送信・インストールなどの動作ログ（`INFO` / `WARN` / `ERROR`）
  - `error_yyyyMMdd.log` — エラー発生時のサマリー一覧
  - `debug_error_yyyyMMdd_HHmmss_fff.log` — 例外型・スタックトレース・実行環境・内部例外を含む詳細ダンプ
- **自動クリーンアップ**: 起動時に古いログを自動削除します（既定 **30日保持**、`settings.ini` の `[Logging] LogRetentionDays` で変更可能、`0` で自動削除無効）。
- **マスター画面からのログ確認 UI**: `MasterForm` 右上の **「ログ確認」** ボタン（当日エラーがある場合は件数バッジ表示）から `LogViewerDialog` を開き、最新エラー・詳細ダンプ・本日の動作ログの閲覧、キーワード／レベル絞り込み、コピー、ログフォルダを開く操作が行えます。
- **コピー可能エラーダイアログ**: 予期しない例外や主要処理の失敗時には、**「エラー内容をコピー」** ボタンおよび **「ログフォルダを開く」** ボタン付きのダイアログが表示されます。

## Visual Studio 2026 での開き方・ビルド手順

1. Visual Studio 2026 を閉じた状態で、`build_check.bat` をダブルクリックしてキャッシュ初期化・事前復元・ビルド検証を行います。
2. `PhotoTools.sln` を Visual Studio 2026 で開きます。
3. スタートアッププロジェクトを **`PhotoTools.App`** に設定します。
4. ソリューションエクスプローラーで `Forms\*.vb` をダブルクリックすると、Windows フォームデザイナーが開きます。
5. `Ctrl + Shift + B` でソリューション全体をビルドし、`F5` で起動します。
   - ※.NET 10.0 / 8.0 SDK 環境で開く場合は、各 `.vbproj` の `<TargetFramework>net11.0-windows</TargetFramework>` を `net10.0-windows` または `net8.0-windows` に変更してください。

## 自動更新・ビルド・インストーラー生成ツール（PowerShell アップデータ）

- **起動方法**: ルートの **`StartUpdater.bat`**（または `updater\StartPhotoToolsNetUpdater.vbs`）をダブルクリック。
- **自動処理の流れ**:
  1. ダウンロードフォルダ（または GitHub リリース）から最新の **`PhotoTools_Net_*.zip`** を自動検出。
  2. 更新前のソース一式を `backup\` に自動バックアップ（最新5世代を保持）。
  3. ユーザー設定・作業ディレクトリを保護しつつ新ファイルを展開・Zone.Identifier 解除。
  4. `dotnet restore -r win-x64` → ビルド／単一EXEインストーラー生成（通常版 / 配布版 / ギガ便単体）と自動テストを実行。

## コマンドライン引数・起動ルート

| 用途 | 実行例 |
|---|---|
| 総合マスター管理 | `PhotoTools.exe` |
| フォルダ自動分岐（日付→日次 / 撮影子→被写体プロパティ） | `PhotoTools.exe --open "G:\写真\現像後\2026_11_28"` |
| 日次ワークフロー直接起動 | `PhotoTools.exe --workflow "G:\写真\現像後\2026_11_28"` |
| 被写体プロパティ強制起動（1日1人直下対応） | `PhotoTools.exe --editor "G:\写真\現像後\2026_11_28" --force-editor` |
| 設定画面 | `PhotoTools.exe --settings` |
| 初回セットアップ画面を再実行 | `PhotoTools.exe --setup` |
| 統合ギガファイル便アップローダー | `PhotoTools.exe --gigafile "G:\写真\現像後\2026_11_28\01"` |
| カスタムプロトコル (`phototools://`) | `PhotoTools.exe --protocol "phototools://open?path=..."` |
| 台帳全ルート補完＆リンク修復 | `PhotoTools.exe --sync-excel` |
| 単独ギガファイル便 | `GigaFileUploader.exe "G:\写真\現像後\2026_11_28\01"` |
| 単独ギガファイル便 OS連携セットアップ | `GigaFileUploader.exe --setup` |
| アンインストール（OS連携解除含む） | `PhotoTools.exe --uninstall` / `GigaFileUploader.exe --uninstall` |

---

## 免責事項（無償配布について）

本ソフトウェアは無償（フリーウェア）で配布しています。

> **本ソフトの利用によって生じた損害について作者は一切の責任を負いません。**

- ファイルの移動・リネーム・削除・外部サービス連携などを実行する際は、大切な写真データのバックアップを取ったうえで自己責任にてご利用ください。
- 外部サービス（ギガファイル便 / Picolin / X / Discord / Google Gemini / GitHub 等）の仕様変更や停止により、一部機能が予告なく利用できなくなる場合があります。

## 個人情報・APIキーの取り扱い

- 配布用インストーラー（`PhotoTools_Public_Setup.exe` / `PhotoTools_Setup.exe` 等）およびプログラム本体には、**APIキー・Botトークン・`settings.ini`・SQLite データベース・撮影履歴などの個人データは一切含まれません**。
- 利用者が設定画面から入力した Gemini APIキーや Discord Botトークンは、利用者自身の PC のローカルデータフォルダ（例：`%LocalAppData%\PhotoTools_Public\data\`）に **Windows DPAPI（現在ユーザー専用暗号化）** で保存されます。
- 利用者が明示的に実行した外部連携（AIキャラ検索・Discord通知・ギガファイル便アップロード・GitHub更新確認等）を除き、作者側へ個人データや設定情報が送信されることはありません。

## ライセンス・使用オープンソースライブラリ

### 本ソフトウェア本体
- 著作権は作者（さーしる）に帰属します。個人・非商用の範囲で無償利用できます（無断での商用再販・作者偽称はご遠慮ください）。
- クレジット：考案 さーしる / 開発 Google AI Studio / お問合せ X (`@sa__siru`)

### 使用オープンソースライブラリ（OSS）
本ソフトウェアのビルド・配布物には以下のオープンソースライブラリを使用しています。各ライブラリの権利およびライセンス条件は各著作権者に帰属します。

| ライブラリ / ランタイム | ライセンス | 用途・備考 |
|---|---|---|
| **Microsoft.Data.Sqlite** (v9.0.0) | MIT License | `PhotoTools.Core` の SQLite DB 接続（Copyright © .NET Foundation and Contributors） |
| **SQLitePCLRaw.bundle_e_sqlite3** | Apache License 2.0 | `Microsoft.Data.Sqlite` 経由で同梱される SQLite ネイティブバインディング（Copyright © Eric Sink / SourceGear, LLC） |
| **SQLite** | Public Domain | ローカル管理台帳・履歴データベースエンジン |
| **.NET Desktop Runtime** | MIT License | 実行ランタイム（別途導入・Copyright © .NET Foundation and Contributors） |
| **ZXing.Net** (v0.16.11) / **ZXing.Net.Bindings.Windows.Compatibility** (v0.16.12) | Apache License 2.0 | 過去フォルダ Xアカウント発掘ツール（`PhotoTools.LegacyScanner`）での QR コード読取（Copyright © Michael Jahn / ZXing Authors） |

### サードパーティ商標・外部サービス
Windows / Microsoft Excel / .NET / Google Drive / Google Gemini / rclone / GitHub / Discord / X / ギガファイル便 / Picolin / Luminar Neo / MEGA 等の名称・商標は各権利者に帰属します。各外部連携機能は各サービスの利用規約に従ってご利用ください。
