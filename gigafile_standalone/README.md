# ギガファイル便 かんたん送信ツール（Mac / Linux / Windows 配布用パッケージ）

PhotoTools 本体（PowerShell版 / VB.NET版）とは完全に独立した、**Mac / Linux / Windows 共通のデスクトップアプリ版**ギガファイル便アップローダーです。

- **ブラウザ不要・URL不要・内部サーバー不要**：Python 3 標準ライブラリの Tkinter で通常のデスクトップウィンドウとして直接起動します。
- **外部パッケージ（pip）不要**：Python 標準機能のみで ZIP 圧縮・50MB 分割送信・DLパスワード設定・履歴保存を行います。
- **自動インストール機能付き**：Python 3 / Tkinter 未導入の環境でも、起動スクリプトから公式インストーラ／OSパッケージ管理を自動起動して導入できます。

## 同梱ファイル一覧

| ファイル | 役割 |
|---|---|
| `はじめにお読みください_かんたん使い方ガイド.txt` | 配布先（ITに詳しくない方）向けの3ステップ説明書 |
| `Macで起動.command` | macOS 用ダブルクリック起動（未導入時は自動セットアップ起動） |
| `Linuxで起動.sh` | Linux 用起動スクリプト（未導入時は自動セットアップ起動） |
| `Windowsで起動.bat` | Windows 用ダブルクリック起動（未導入時は自動セットアップ起動・D&D起動対応） |
| `gigafile_uploader.py` | 3OS共通デスクトップアプリ本体 |
| `install/Mac_自動セットアップ.command` | macOS 公式 Python 3（Tk内蔵ユニバーサル版）自動導入 |
| `install/Linux_自動セットアップ.sh` | Linux 主要ディストリ自動導入 ＋ アプリメニュー（`.desktop`）登録 |
| `install/Windows_自動セットアップ.bat` | Windows `winget` による Python 3 自動導入 ＋ デスクトップ／スタートメニュー／「送る」登録 |
| `install/Windows_ショートカット解除.bat` | Windows で作成したショートカット・「送る」登録を一括解除 |

## 導入とショートカット登録（推奨）

- **Windows**: `install\Windows_自動セットアップ.bat` を実行すると、Python 3 の自動確認・導入に加えて **デスクトップショートカット・スタートメニュー・右クリック「送る (SendTo)」** まで一括登録できます。削除時は `install\Windows_ショートカット解除.bat` を実行してからフォルダを削除してください。
- **Mac**: `install/Mac_自動セットアップ.command` で公式 Python 3 を導入後、`Macで起動.command` を Dock やデスクトップのエイリアスへ置くとワンクリック起動できます。
- **Linux**: `./install/Linux_自動セットアップ.sh` を実行すると、`python3` / `python3-tk` の導入後にアプリケーションメニュー用ランチャー（`~/.local/share/applications/gigafile-uploader.desktop`）も作成できます。

## 配布方法
このフォルダ一式（`GigaFileUploader_CrossOS.zip`）をそのまま相手へ渡してください。
ZIP 内の `.command` / `.sh` / `.py` には実行権限（`755`）が付与済みのため、Mac / Linux で展開後すぐに起動できます。

## コマンドライン起動（上級者向け）
```bash
python3 gigafile_uploader.py "/path/to/folder1" "/path/to/file2.jpg"
```
引数でフォルダ・ファイルを渡して起動すると、対象が選択済みの状態でウィンドウが開きます。
