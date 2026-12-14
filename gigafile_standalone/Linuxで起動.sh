#!/usr/bin/env bash
set -u
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR" || exit 1

has_python_tk() {
  command -v python3 >/dev/null 2>&1 && python3 -c "import tkinter" >/dev/null 2>&1
}

if ! has_python_tk; then
  echo "============================================================"
  echo " ギガファイル便 かんたん送信ツール（Linux 初回セットアップ）"
  echo "============================================================"
  echo ""
  echo "Python 3 または画面表示モジュール（python3-tk）が見つかりません。"
  echo ""
  read -r -p "自動インストールを実行しますか？ [Y/n]: " ans
  case "${ans:-Y}" in
    [Yy]*)
      bash "$SCRIPT_DIR/install/Linux_自動セットアップ.sh"
      if ! has_python_tk; then
        echo "セットアップが完了しませんでした。エラー内容を確認してください。"
        exit 1
      fi
      ;;
    *)
      echo "キャンセルしました。"
      exit 1
      ;;
  esac
fi

exec python3 "$SCRIPT_DIR/gigafile_uploader.py" "$@"
