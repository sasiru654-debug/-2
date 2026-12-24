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

## v1.9.8.0

### 管理台帳ビューアでの Picolin URL 表示・絞り込み・起動／コピー対応
- **管理台帳ビューアに「Picolinリンク」列・詳細項目・操作ボタンを追加**: SQLite DB（`folders.picolin_url`）の Picolin 共有 URL を `LedgerRow.PicolinLink` として読み込み、管理台帳ツリービューアの一覧列（ギガファイル便リンクの隣）・下部詳細パネル（全23項目）・TSV コピー・横断キーワード検索に反映。
- **Picolin 絞り込み・ブラウザ起動・ワンクリックコピーに対応**: リンク絞り込みコンボに「Picolinあり」を追加し、下部アクションバーの「Picolin開く」「Picolinコピー」ボタンおよび右クリックメニュー「Picolinリンク をブラウザで開く」から直接確認・コピーできるよう改善（複数 URL 記録時は先頭の有効 URL を起動）。

---

## v1.9.7.0

### X 最新 DOM（data-testid 廃止）対応による DM ボタン遷移修正＆診断スナップショット精度強化
- **X プロフィール画面から DM／チャット画面へ遷移できなくなっていた不具合を修正**: X 側で `data-testid="primaryColumn"` や `data-testid="sendDMFromProfile"`、`data-testid="SideNav_AccountSwitcher_Button"` 等の `data-testid` 属性が削除された新 DOM に対応し、`main` 領域内の `aria-label`（メッセージ／Message／チャット／Chat／ダイレクトメッセージ等）および `/messages/compose`・`/i/chat/` リンクからプロフィール DM ボタンを確実に検出しつつ、左サイドバー（`header`／`nav`）の誤クリックを防止する方式へ修正。
- **ログイン状態・チャット画面判定と診断レポートの取得精度を改善**: `button[aria-label="アカウントメニュー"]` 等によるログイン判定および通話ボタン等による新 X チャット判定を追加。さらに診断スナップショットで画面外の過去ポストが混入しないよう画面下部 160px の可視領域のみへ絞り込み、プロフィール上部の操作ボタン一覧（`actionBtns`）も併せて出力するように改善。

---

## v1.9.6.0

### X DM 自動貼り付けの診断解析レポート機能＆別プロセス iframe（OOPIF）対応
- **失敗時にワンクリックで解析レポートを確認・コピーできる診断ダイアログを追加**: X DM 自動貼り付けが未検出または貼付失敗となった場合、送付メッセージのクリップボード内容を保持したまま、CDP ターゲット一覧・実行ステップトレース・JS 例外・iframe・入力候補・画面下部140pxの可視要素構造を表示する診断ダイアログ（`診断レポートをコピー`／`現在のX画面を再解析`）を表示。
- **別プロセス iframe（OOPIF）自動追従＆プロフィール内 DM ボタン誤爆防止**: `/json/list` から `page` に加えて `iframe` ターゲットも検索対象に含め、さらにプロフィール画面の DM ボタン探索を `primaryColumn` 内に限定して左サイドバー誤クリックを防止。

---

## v1.9.5.0

### 新 X Chat UI の DM 入力欄検出・自動貼り付け対応
- **新 X Chat 画面でメッセージ入力欄がタイムアウト未検出になる不具合を修正**: X の新しいチャット UI（通話・ビデオ通話アイコン付き／下部「メッセージ」入力バー）に対応するため、`XBrowserDmService` の入力欄探索ロジックを共通化し、`textarea`・`input`・`contenteditable`（`role="textbox"` 無しや `plaintext-only` を含む）・Shadow DOM・同一オリジン iframe・プレースホルダー「メッセージ」クリック起動まで幅広くスコア探索する方式へ刷新。
- **貼付実行・貼付確認・別タブ切替・誤判定防止を強化**: 貼付後確認（`CheckComposerHasTextAsync`）および JS フォールバック貼付（`PasteMessageIntoComposerAsync`）も同じ新探索ロジックへ統一し、`contenteditable` 向け `execCommand('insertText')` 補完・DM ボタン押下後の別タブ自動切替・チャット画面上での誤ログイン判定防止を追加。

---

## v1.9.4.0

### 送付メッセージのイベント名補完修正＆X DM ブラウザログイン改善
- **送付メッセージで `{イベント名}` が空欄になる不具合を修正**: `MessageComposerForm.ReadComposerRecord` で `SceneService.ResolveForFolder` が常に非 `Nothing` を返すために取込元・他ルート側へフォールバックされていなかった不具合を解消。新設した `SceneService.ResolveForFolderPair`（現像後／対象／取込元／RAW および各日付ルートの `scene.txt` 横断解決）・対向ルートの `写真情報.txt` 参照・SQLite 台帳（`folders` / `shoots`）のフォールバック補完、さらに `MessageTemplateService.BuildMessage` での複数フォルダ横断解決と未設定時の空括弧整形を実装（`PhotoInfoEditorForm` にも適用）。
- **X DM 連携ブラウザの未ログイン検出精度と操作導線を改善**: X（`x.com`）の最新 DOM で未ログイン状態のまま公開プロフィールが表示された場合も即座に未ログインとして検出し、自動でログイン画面（`https://x.com/i/flow/login`）へ遷移して最大 5 分間待機（初回ログイン完了後は自動続行・次回以降も保持）するように改善。
- **送付メッセージ画面に「Xログイン」ボタンを追加＆既定ブラウザフォールバック対応**: メッセージ作成画面の「X DMに貼り付け」ボタンの左横に、X 連携専用プロファイルで直接ログイン確認できる「Xログイン」ボタンを追加。また専用ブラウザで未ログインのまま終了した場合は、クリップボードにコピー済みの状態で普段の既定ブラウザからプロフィールを開ける案内ダイアログを表示。

---

## v1.9.3.0

### 撮影データ分析の重複除外強化＆Canon固有タグ補完
- **RAW / JPEG / 現像後リネームの二重カウント防止を強化**: `PhotoExifRepository.BuildCutDedupKey` に `CanonNameNormalizer.GetCoreImageName` と先頭日付プレフィックス除去を導入し、`IMG_2650.CR3`・`IMG_2650.JPG`・`IMG_2650_1.jpg`・`20261220_IMG_2650.jpg` などの同一カットおよびステージ移動（作業用→作業完了→長期アーカイブ）による重複を確実に 1 カットへ集約。
- **同一カット間の Canon 固有タグ＆台帳情報の自動補完**: 1 カットへ集約する際、現像後 JPEG で欠落したピクチャースタイル・WB補正値・ドライブモード・ストロボ調光補正・撮影モード（Fv 等）を同一カットの RAW / 取込元レコードから自動補完し、台帳の区分・イベント・モデル情報も相互補完したうえで絞り込み集計を実行。
- **カット数とファイル総数の明示**: 分析画面ヘッダーに `DB登録済: ○○ カット（ファイル総数: ○○ 件）`、サマリーバーに `集計対象: ○○ カット（重複除外済）` を表示し、重複カウントしていないことが一目で確認できるように改善。

---

## v1.9.2.0

### UIレイアウト修正
- **撮影データ分析画面（`PhotoStatsForm`）および EXIF 一括スキャンダイアログ（`PhotoExifScanDialog`）の右寄せボタンが画面外へずれていた不具合を修正**: ドッキングパネル（ヘッダー／ツールバー／フッター）の初期幅確定前に `AnchorStyles.Right` 座標計算を行っていたことで、右上の「一括スキャン実行...」「最新化」「CSV出力」「? ヘルプ」「閉じる」や詳細タブのタグ検索欄が右方向へ画面外に押し出されていた問題を修正し、`DockStyle.Right` の `FlowLayoutPanel` および `Dock` 配置へ統一。

---

## v1.9.1.0

### 表示仕様の統一・修正
- **マスター画面「年 / 期」列の表示統一（キャッシュ表示と実スキャン表示の一致）**: SQLite キャッシュ読込時（`SqliteDbService`）でも「期（1期〜4期）」は **長期アーカイブ段階のみ** 表示するように統一し、作業用・作業完了後ではキャッシュ表示・実スキャン後ともに「年」のみ（例: `2026年`）が表示されるように修正。長期アーカイブ時は実フォルダパス上の期フォルダ名を優先表示。

---

## v1.9.0.0

### 大きな機能追加
- **撮影データ分析・EXIF 集計機能（ExifTool 連携 / 通常・配布両モード対応 / ON・OFF 切替）**
  - **ExifTool バッチ読取＆全タグ SQLite 保存**: `PhotoExifToolService` により `exiftool.exe`（UTF-8 `-@` 引数ファイル・バッチ JSON モード）と連携し、ファイル名日付・F値（絞り）・シャッタースピード・ISO感度・露出補正量・測光モード・撮影モード（`M / Av / Tv / P / Fv / Bulb` 等）・ドライブモード・ホワイトバランス（色温度・WB補正値 AB/GM 含む）・ピクチャースタイル・ストロボ発光／発光モード／調光補正・カメラ／レンズ／焦点距離の主要項目を正規化抽出するとともに、ExifTool が取得した **すべてのタグを `raw_tags_json` として SQLite DB（スキーマ v5：`photo_exif_records` テーブル＆11インデックス）へ完全保存**。
  - **手動一括スキャン＋自動バックグラウンド登録**:
    - `PhotoExifScanDialog` から「全管理フォルダ」「全管理フォルダ＋長期アーカイブ」「指定撮影日フォルダ」「任意フォルダ」を選択して一括登録可能（既定はファイルサイズ＋更新日時で差分スキップ、強制再スキャンにも対応）。
    - 取込仕分け（`ImportSortDialog`）の確定移動時、および Step 5 現像後自動仕分け（`Step3MonitorDialog`）の完了時に、画面操作をブロックしない低負荷バックグラウンドキュー（`PhotoExifBackgroundService`）で自動登録。
  - **撮影データ分析画面（`PhotoStatsForm`）**:
    - 期間（From/To）・年・撮影区分・イベント・モデル/キャラ・カメラ・レンズ・撮影モード・ストロボ・集計単位（1カット1件現像後優先／取込元優先／現像後のみ／取込元のみ／RAWのみ／全件）・キーワードの共通絞り込みバーと主要傾向サマリーバナーを搭載。
    - **タブ1「項目別ランキング＆分布」**: 全22集計軸の順位・枚数・構成比・分布バー・平均ISO・平均F値を一覧表示。
    - **タブ2「クロス集計（2軸）」**: 任意の2軸クロス集計表＋定番プリセット5種（`撮影モード×ISO帯`、`レンズ×F値`、`撮影区分×ストロボ`、`ピクチャースタイル×WB`、`年月×撮影モード`）。
    - **タブ3「写真明細＆全タグ確認」**: 明細グリッド（エクスプローラー表示対応）と、選択写真の全 `raw_tags_json` タグをリアルタイム検索できる全タグインスペクタを搭載。
    - **UTF-8 BOM CSV 出力**: 分布表・クロス集計・写真明細のすべてを Excel で文字化けせずそのまま開ける CSV で出力可能。
  - **通常モード・配布モード両対応＆非破壊 ON/OFF**: 設定画面へ新タブ **「撮影データ分析」**（`[PhotoStats] EnablePhotoStats` 既定 OFF・自動検出・`exiftool(-k).exe` リネーム注意ガイド・動作テスト・ヘルプ直結）を追加。OFF 時はヘッダーボタン非表示＆自動登録停止しつつ、設定値と蓄積済み SQLite データを非破壊保全。

### 不具合修正
- `MessageTemplateService.vb` の文字列リスト比較で `StringComparison.OrdinalIgnoreCase` を渡していた箇所を `StringComparer.OrdinalIgnoreCase` へ修正し、Release 単一ファイルビルド時のコンパイルエラー（`BC30311`）を解消。

---

## v1.8.0.0

### 大きな機能追加
- **Google ドライブ共有フォルダリンク自動取得機能（rclone 連携 / ON・OFF 切替対応）**
  - **通常モード・配布モード両対応＆独立 ON/OFF**: 設定画面へ新タブ **「Googleドライブ連携」** を追加し、チェックボックス（`[GoogleDrive] EnableGoogleDriveIntegration`、既定 OFF）でいつでも ON / OFF 切替可能に。OFF 時は全画面から Google ドライブ関連 UI を非表示にしつつ、保存済みの設定値および既存の共有リンク URL を非破壊で保全。
  - **GCP 設定不要の `rclone` 連携エンジン（`GoogleDriveRcloneService`）**: `rclone.exe` の自動検出（PATH・WinGet・Scoop・Chocolatey 等）、`rclone listremotes` によるリモート自動検出、`rclone config` の対話ウィザード起動、`rclone lsd` による接続テスト、ローカル同期ルート／Google ドライブ側ルートからのパス解決、`rclone link` による共有 URL 自動取得（直列実行・キャンセル・タイムアウト・日本語エラー診断付き）を実装。認証情報は利用者 PC の `rclone.conf` のみに保存され配布物には一切非同梱。
  - **独立フィールドでの永続化と検索**: `写真情報.txt` に **`【Googleドライブリンク】`** 欄を追加し、SQLite DB（スキーマ v4：`folders.google_drive_url`）への自動マイグレーション・台帳検索フィルタ（「Googleドライブあり」）・`desktop.ini` フォルダ説明バッジ（「Gドライブ」）へ対応。
  - **被写体プロパティ＆送付メッセージ作成への統合**:
    - `PhotoInfoEditorForm` へ Google ドライブ URL 行（入力欄・`Gドライブ取得`・コピー・ブラウザで開く）を追加し、MEGA／Google ドライブの 4 パターン ON/OFF に合わせた動的縦レイアウト調整を実装。
    - `MessageComposerForm` へ「Googleドライブ追加」チェックボックス・「Gドライブ一括取得」ボタン・一覧の「Gドライブ」列・作成時の未取得フォルダ自動取得確認・送付履歴ログ（`delivery_logs`）記録を追加。
    - 定型文差し込み変数へ **`{GoogleドライブURL}`** を追加し、統一 **`{データリンク}`** 内でも複数サービス併用時に「Googleドライブ：」ラベル付きで自動展開。
  - **ヘルプ・ツールチップ・ドキュメント拡充**: 内蔵ヘルプ／HTML マニュアルへ「8-2. Googleドライブ連携（rclone）」章を新設し、全画面の新規コントロールへ詳細ツールチップを登録。

---

## v1.7.1.0

### 動作仕様の改善・整理
- **通常モードの常時フル機能化と設定項目・初回ウィザードの非表示化**
  - 通常モード（配布モード OFF）時は、`settings.ini` の `[Features]` 設定値に関係なく常にフル機能（RAW・現像・アーカイブ・3段階ステージ・MEGA・Luminar・Discord・Gemini AI すべて ON）で動作するように変更。
  - 通常モード時は設定画面の「利用する機能の ON / OFF」枠を非表示にし、起動時の初回機能選択ウィザードもスキップするように変更（保存済みの `[Features]` 設定は非破壊で保持され、配布モードテスト時のみ有効化・編集可能）。
- **配布モードの管理段階統合（単一の「管理中」＋任意「長期アーカイブ」）**
  - 配布モードでは作業中（ルート2）と作業完了後の2段階管理を廃止し、単一の **「管理中」** フォルダ＋任意の **「長期アーカイブ」**（アーカイブ機能 ON 時のみ）へ統合。
  - メイン画面の「作業中」「作業完了後」ステージ切替ボタン・作業完了後への移動ボタン、設定画面の作業中ルート2（`ImportRoot2` / `RawSaveRoot2`）入力欄、および日次ワークフローの作業完了後移動ステップを配布モードでは非表示・対象外に整理（既存パス設定は非破壊保全）。
- **配布モードでの Discord・Gemini AI 非表示化およびメイン画面の自動整理**
  - 配布モードでは MEGA・Luminar に加えて **Discord 遠隔連携タブ** および **Gemini AI キャラ判定（AI連携タブ・キャラ判定ボタン）** も完全非表示・停止（APIキー・Token 等は非破壊保全）。
  - 配布モードかつアーカイブ OFF 時はメイン画面のステージ選択ラジオ自体を非表示にし、進捗フィルタ・写真枚数表記（`取/R/現`）・監視ルート表示・タブ見出しも有効機能に合わせて自動整理。

---

## v1.7.0.0

### 大きな仕様変更・改善
- **配布モード時のタイトル表記＆非対応・OFF機能UIの完全非表示化**
  - 通常版（`PhotoTools_Setup.exe`）でテスト用に配布モードを ON にしている時のみ、各主要画面（マスター画面・日次ワークフロー・被写体プロパティ・送付メッセージ作成・設定・台帳ビューア・モデル管理・写真サムネイル一覧・初回ウィザード・ヘルプ・バージョン情報）のタイトル末尾に **`[配布モード]`** を表記するように対応（配布専用インストーラー `PhotoTools_Public_Setup.exe` で固定起動した場合は通常タイトルのまま表示）。
  - 配布モード動作時は、MEGA・Luminar の非対応 UI に加え、機能設定で OFF にした **RAW・現像・アーカイブ** 関連のボタン・ステージ切替・詳細欄・ステップボタン・設定項目も画面上から非表示（`Visible = False`）にして余白・位置を詰める制御へ刷新（既存の設定値・リンク・定型文・過去履歴は非破壊で保全）。
  - 設定画面・ヘルプ・HTMLマニュアル・ツールチップ・インストーラー・アップデータ・README 内の「第三者モード」「公開版」表記を **「配布モード」「配布版」** へ統一（`settings.ini` および `edition_mode.json` の内部キー名は後方互換を維持）。
- **ClickOnce 関連ファイル・コードの完全撤去**
  - 使用しなくなった ClickOnce 発行プロファイル（`ClickOnceProfile.pubxml`）、発行バッチ（`publish_clickonce.bat`）、`ClickOnceUpdateService.vb`、および関連 PowerShell 補助スクリプト・アップデータUI・ドキュメント記載をすべて削除し、単一ファイルインストーラー方式へ一本化。
- **旧 PowerShell 版 PhotoTools 本体の完全削除**
  - 旧 PowerShell 版アプリ一式（`phototools/`）、`PsLauncherService.vb`、旧PSファイル整理UI、および Web 配布スタジオ上の旧PS版タブ・API・ドキュメント記載を完全削除（ZIP 適用・更新・単一インストーラー生成用の PowerShell アップデータツール `StartUpdater.bat` / `updater/*.ps1` および独立ツールはそのまま維持）。

---

## v1.6.2.0

### 機能追加・改善
- **無償配布に伴う免責事項・OSSライセンス・個人情報保護方針の明記**
  - **バージョン情報画面（`AboutDialog`）** に「免責事項・ライセンス（無償配布）」パネルを追加し、「本ソフトの利用によって生じた損害について作者は一切の責任を負いません。」の免責表記、APIキー等のローカル DPAPI 保護・配布物非同梱の説明、および使用オープンソースライブラリ（`Microsoft.Data.Sqlite` MIT / `SQLitePCLRaw.bundle_e_sqlite3` Apache 2.0 / `SQLite` Public Domain / `.NET Desktop Runtime` MIT / `ZXing.Net` Apache 2.0）とサードパーティ商標表記を記載。
  - **アプリ内ヘルプ＆完全版HTMLマニュアル（`HelpContentService`）** の第11章およびHTMLフッターへ同一の免責事項・個人情報／APIキー取り扱い方針・OSSライセンス表記を追加。
  - **`phototools_net/README.md`** にも免責事項・個人情報保護方針・OSSライセンス一覧テーブルを追記（あわせて NuGet 構成説明を最新化）。

---

## v1.6.1.0

### 機能追加・改善
- **全33画面・全ダイアログの詳細ホバーツールチップ対応（`UiToolTipService`）**
  - PhotoTools 本体・ギガファイル便アップローダー・旧フォルダ移行スキャナー・インストーラーを含む **全33フォーム／ダイアログ** のボタン・タブ見出し・入力項目・見出しラベル・チェックボックス・ラジオボタン・コンボボックス・数値欄・一覧／表ヘッダー・右クリックメニュー項目へ、用途・使い方・注意点・ショートカットまで丁寧に説明する詳細ツールチップを一元実装（`UiToolTipService`・`UiToolTipCatalog.CoreForms.vb`・`UiToolTipCatalog.SubForms.vb`）。
  - **設定画面でのグローバル ON / OFF 切替に対応**：既定は ON（`settings.ini` `[UI] EnableUiToolTips=1`）。設定画面「機能ON/OFF・モード」タブのチェックボックスからいつでも ON / OFF 切替でき、保存時に起動中の全フォームへ即時反映。
  - **無効コントロールでのツールチップ非表示を徹底**：機能 OFF や未選択状態などで無効化（`Enabled = False`）されているボタン・入力欄・ペアの見出しラベル上ではツールチップを一切表示しない仕様に統一（既存の `_featureToolTip` による無効理由表示も撤去し、既存 Designer `ToolTip` との二重表示も自動抑止）。

---

## v1.6.0.0

### 大きな仕様追加
- **公開用バージョン対応：RAW・現像・アーカイブの独立 ON/OFF と初回機能選択ウィザード**
  - `RAWデータ管理`（`EnableRawWorkflow`）・`現像ワークフロー`（`EnableDevelopWorkflow`）・`アーカイブ機能`（`EnableArchiveWorkflow`）の3機能を個別に ON/OFF できる仕組みを導入。
  - **初回起動ウィザード（`FeatureSetupWizardDialog`）** を新設。プリセット選択（フル機能 / RAW+現像 / JPEGのみ / カスタム）と3項目の個別チェック、撮影者名（`{撮影者名}`）、および新規環境向けの基準フォルダ一括提案を初回起動時（既存設定ファイルがある環境でも未設定なら一度だけ）に表示。
  - **現像 OFF モード対応**：現像機能を OFF にした場合、取込フォルダをそのまま管理・送付（ギガファイル便 / Picolin / MEGA）・サムネイル/プレビュー・`写真情報.txt`・Excel管理台帳の主対象として運用可能に。
  - **既存レイアウト維持での無効化制御**：OFF になった機能に関連するボタン・チェックボックス・ステージ切替・設定欄は画面レイアウトを崩さず残したまま無効ボタン（`Enabled = False`＋説明ツールチップ）として表示。
- **第三者向けモード（公開版）と専用インストーラー（`PhotoTools_Public_Setup.exe`）**
  - **MEGA 関連機能の非表示化**：第三者モードでは全画面（メイン・日次ワークフロー・被写体プロパティ・送付メッセージ作成・設定画面）から MEGA 関連 UI を非表示にし、MEGA バックグラウンド監視・リンク取得・定型文への MEGA リンク／`{MEGAコメント}` 出力も完全停止。
  - **Luminar 関連機能の無効化**：第三者モードでは現像 ON 時でも Luminar 起動（Step 4）・Luminar 完了監視（Step 5）・設定画面の Luminar パス／監視設定を無効化。
  - **専用インストーラー生成に対応**：`BuildSingleFileInstaller.ps1 -Target PublicApp` および `publish_public_installer.bat` により、第三者モード固定マーカー（`edition_mode.json`）同梱・ユーザー領域（`%LocalAppData%\Programs\PhotoTools`）既定導入・独立設定領域（`PhotoTools_Public`）の公開版専用インストーラー `PhotoTools_Public_Setup.exe` を生成可能に。
  - **通常版での非破壊テスト切替**：通常版（`PhotoTools_Setup.exe`）の設定画面「機能ON/OFF・モード」タブから第三者モードをテスト用に ON/OFF 切替可能（切替中はメイン画面タイトルに `[第三者モード・テスト中]` を表示）。既存のフォルダパス・MEGA設定／MEGAリンク（`写真情報.txt`・SQLite）・定型文・Luminar パスなどの既存データは一切消去・上書きせずに保全。
  - **第三者向け汎用化**：新規インストール時に個人ドライブパス（`G:` / `H:` / `J:` / `L:` / `D:\PhotoTools` 等）を自動投入しないように改善し、ステージ表示ラベルのドライブ文字固定表記を廃止、定型文に `{撮影者名}` トークンを追加。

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
