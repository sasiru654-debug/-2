# PhotoTools VB.NET版（標準版 / .NET 11.0 / Visual Studio 2026 対応）

**PhotoTools の標準版**（Windows Forms / VB.NET）ソリューションです。旧 PowerShell 版（`D:\PhotoTools\`）のデータ・設定・ログ配置と **100% 互換** を保ちつつ、高速起動・黒画面ゼロ・単独インストーラー統合導入・動作／エラーログ基盤を備えています。
Visual Studio 2026 の **`.NET 11.0 (net11.0-windows)`** をターゲットにし、外部 NuGet パッケージを一切使用しないため、`PhotoTools.sln` を開いてすぐに復元・ビルド・フォームデザイナー編集・デバッグ実行できます。

## プロジェクト構成

- **`PhotoTools.Core`** (`net11.0-windows` クラスライブラリ)
  - `settings.ini`、`写真情報.txt`、`scene.txt`、エクスプローラー フォルダ説明（`desktop.ini` InfoTip 自動反映＆一括反映）、各種履歴・定型文 JSON、DPAPI APIキー（`crypt32.dll` 直結）、22列 OpenXML Excel台帳（`HYPERLINK`・`readOnlyRecommended`・OS名前付きMutex・閲覧用コピー・全8ルート補完＆リンク修復）、Step 1〜6 ワークフロー（Step 3 Luminar Neo 起動補助・Step 4 固定現像出力先の自動移動連動＆一括移動）、フォルダ一括リネーム、MEGA、ギガファイル便、Gemini AIキャラ判定、単独インストーラー管理、PS互換ロガー（`AppLogger`）、コピー可能エラーダイアログ（`ErrorReportDialog`）の全業務ロジック。
- **`PhotoTools.App`** (`PhotoTools.exe` / WinExe)
  - 全画面（`MasterForm`, `DailyWorkflowForm`, `Step3MonitorDialog`, `Step4CompareDialog`, `PhotoInfoEditorForm`, `FolderRenameDialog`, `MessageComposerForm`, `CharacterLookupDialog`, `SettingsForm`, `MegaProgressDialog`, `XHistorySearchDialog`, `RelatedFoldersDialog`, `FirstRunSetupDialog`, `LogViewerDialog`）を搭載。
  - すべての画面を `.vb` と `.Designer.vb` に分離しており、Visual Studio の Windows フォームデザイナーでそのまま開いて編集可能です。
- **`PhotoTools.GigaFile`** (`GigaFileUploader.exe` / WinExe)
  - 単独起動・ドラッグ＆ドロップ・「送る（SendTo）」に対応した独立ギガファイル便送信アプリ（`GigaFileUploadForm.vb` + `.Designer.vb`）。
- **`PhotoTools.Installer`** (`PhotoTools_Setup.exe` / `GigaFileUploader_Setup.exe`)
  - 単一EXEインストーラーウィザード。既定で **`D:\PhotoTools`** へ本体・ギガ便単体の両方を安全に統合配置します。
- **`PhotoTools.Tests`** (コンソール自動テストランナー / ゼロNuGet)
  - サンドボックス上で設定・写真情報・22列Excel台帳・8ルート補完・Step 1〜6（固定現像出力先移動＆2段パイプライン・Luminar Neo 起動補助含む）・desktop.ini フォルダ説明反映＆ZIP除外・Canon 8文字正規化・MEGA URL抽出・定型文展開・DPAPI暗号化・D:\PhotoTools共存インストーラー・非ロックサムネイル・フォルダ一括リネーム・PS互換ログ＆30日自動清掃の全18テストを一括検証します。

## 統一インストール先（`D:\PhotoTools`）とデータ保護

- **既定インストール先**: `PhotoTools.exe`（本体）・`GigaFileUploader.exe`（ギガ便単体）ともに既定で **`D:\PhotoTools`** へ統合配置されます（`D:\` ドライブが存在しない環境のみ `%LocalAppData%\Programs\PhotoTools` へフォールバック）。
- **安全な共存と保護**:
  - アプリ別の導入マニフェスト（`install_manifest_PhotoTools_Net.json` / `install_manifest_PhotoTools_GigaFile.json`）で管理するため、片方のアップデートやアンインストール時にもう片方の実行ファイルは削除されません。
  - 既存の `settings.ini`、`data\`（ログ・履歴・定型文・APIキー等）、および旧 PowerShell 版のスクリプト資産（`*.ps1`, `*.bat`, `common\`, `editor\`, `workflow\` 等）は一切削除・上書きせず保護します。
- **インストーラーの出力**: ルートの **`publish_single_installer.bat`**（または **`StartUpdater.bat`**）を実行すると、`publish\SingleInstaller\PhotoTools_Setup.exe` および `GigaFileUploader_Setup.exe` を生成します。

## 動作ログ・エラーログ（旧PS版と同一配置）

- **出力先**: `D:\PhotoTools\data\logs\`（インストール先配下の `data\logs\`）
- **ログファイル**:
  - `process_yyyyMMdd.log` — 起動・設定保存・Step 1〜6・被写体保存・フォルダ一括リネーム・ギガ便送信・インストールなどの動作ログ（`INFO` / `WARN` / `ERROR`）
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
   - ※.NET 10.0 / 8.0 SDK 環境で開く場合は、各 `.vbproj` および `ClickOnceProfile.pubxml` の `<TargetFramework>net11.0-windows</TargetFramework>` を `net10.0-windows` または `net8.0-windows` に変更してください。

## 自動更新・ビルド・インストーラー生成ツール

- **起動方法**: ルートの **`StartUpdater.bat`**（または `updater\StartPhotoToolsNetUpdater.vbs`）をダブルクリック。
- **自動処理の流れ**:
  1. ダウンロードフォルダ（または GitHub リリース）から最新の **`PhotoTools_Net_*.zip`** を自動検出。
  2. 更新前のソース一式を `backup\` に自動バックアップ（最新5世代を保持）。
  3. ユーザー設定・作業ディレクトリを保護しつつ新ファイルを展開・Zone.Identifier 解除。
  4. `dotnet restore -r win-x64` → ビルド／単一EXEインストーラー生成（または ClickOnce 発行）と自動テストを実行。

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

