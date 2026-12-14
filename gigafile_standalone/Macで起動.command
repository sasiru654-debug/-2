#!/bin/bash
set -u
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
cd "$SCRIPT_DIR" || exit 1

find_python_with_tk() {
  local candidates=(
    "/Library/Frameworks/Python.framework/Versions/Current/bin/python3"
    "/Library/Frameworks/Python.framework/Versions/3.13/bin/python3"
    "/Library/Frameworks/Python.framework/Versions/3.12/bin/python3"
    "/Library/Frameworks/Python.framework/Versions/3.11/bin/python3"
    "/opt/homebrew/bin/python3"
    "/usr/local/bin/python3"
    "$(command -v python3 2>/dev/null || true)"
  )
  for py in "${candidates[@]}"; do
    if [ -n "$py" ] && [ -x "$py" ]; then
      if "$py" -c "import tkinter" >/dev/null 2>&1; then
        echo "$py"
        return 0
      fi
    fi
  done
  return 1
}

PY_BIN="$(find_python_with_tk || true)"

if [ -z "$PY_BIN" ]; then
  echo "============================================================"
  echo " ギガファイル便 かんたん送信ツール（Mac 初回セットアップ）"
  echo "============================================================"
  echo ""
  echo "このツールを動かすための Python 3（画面表示機能付き）が"
  echo "まだインストールされていません。"
  echo ""
  read -r -p "今すぐ自動セットアップを開始しますか？ [Y/n]: " ans
  case "${ans:-Y}" in
    [Yy]*)
      bash "$SCRIPT_DIR/install/Mac_自動セットアップ.command"
      PY_BIN="$(find_python_with_tk || true)"
      if [ -z "$PY_BIN" ]; then
        echo ""
        echo "インストール完了後、もう一度「Macで起動.command」を開いてください。"
        read -r -p "Enterキーで閉じます..." _
        exit 0
      fi
      ;;
    *)
      echo "キャンセルしました。"
      exit 1
      ;;
  esac
fi

exec "$PY_BIN" "$SCRIPT_DIR/gigafile_uploader.py" "$@"
