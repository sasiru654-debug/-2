#!/usr/bin/env bash
set -euo pipefail

echo "============================================================"
echo " ギガファイル便 かんたん送信ツール - Linux用 自動セットアップ"
echo "============================================================"
echo ""
echo "[1/2] Python 3 と画面表示用パッケージ（Tkinter）を確認しています..."
if python3 -c "import tkinter" >/dev/null 2>&1; then
  echo "Python 3 と Tkinter はすでに導入済みです。"
else
  echo "途中でパスワード（sudo）の入力を求められる場合があります。"
  echo ""
  if command -v apt-get >/dev/null 2>&1; then
    echo "検出した環境: Ubuntu / Debian 系 (apt)"
    sudo apt-get update
    sudo apt-get install -y python3 python3-tk
  elif command -v dnf >/dev/null 2>&1; then
    echo "検出した環境: Fedora / RHEL 系 (dnf)"
    sudo dnf install -y python3 python3-tkinter
  elif command -v yum >/dev/null 2>&1; then
    echo "検出した環境: CentOS / RHEL 系 (yum)"
    sudo yum install -y python3 python3-tkinter
  elif command -v pacman >/dev/null 2>&1; then
    echo "検出した環境: Arch Linux 系 (pacman)"
    sudo pacman -Sy --noconfirm python tk
  elif command -v zypper >/dev/null 2>&1; then
    echo "検出した環境: openSUSE 系 (zypper)"
    sudo zypper install -y python3 python3-tk
  else
    echo "お使いの Linux ディストリビューションのパッケージ管理を自動判別できませんでした。"
    echo "手動で python3 と python3-tk (または tk) をインストールしてください。"
    exit 1
  fi
fi

echo ""
echo "[2/2] アプリケーションメニューへのランチャー登録（任意）"
SCRIPT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
LAUNCHER_SCRIPT="$SCRIPT_DIR/Linuxで起動.sh"
DESKTOP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
DESKTOP_FILE="$DESKTOP_DIR/gigafile-uploader.desktop"

read -r -p "アプリケーション一覧にショートカットを追加しますか？ [Y/n]: " ADD_LAUNCHER
if [[ ! "$ADD_LAUNCHER" =~ ^[Nn]$ ]]; then
  mkdir -p "$DESKTOP_DIR"
  cat > "$DESKTOP_FILE" <<EOF
[Desktop Entry]
Type=Application
Name=ギガファイル便 かんたん送信ツール
Comment=ギガファイル便へフォルダやファイルを簡単アップロード
Exec=/usr/bin/env bash "$LAUNCHER_SCRIPT" %F
Path=$SCRIPT_DIR
Terminal=false
Categories=Utility;Network;
EOF
  chmod +x "$LAUNCHER_SCRIPT" "$DESKTOP_FILE"
  echo "ランチャーを作成しました: $DESKTOP_FILE"
  echo "※削除したい場合は上記の .desktop ファイルを削除してください。"
fi

echo ""
echo "セットアップが完了しました。"
