#!/bin/bash
set -euo pipefail

echo "============================================================"
echo " ギガファイル便 かんたん送信ツール - Mac用 自動セットアップ"
echo "============================================================"
echo ""
echo "公式の Python 3（macOS ユニバーサル版・画面表示機能内蔵）を"
echo "ダウンロードしてインストーラを起動します。"
echo ""

PKG_URL="https://www.python.org/ftp/python/3.12.8/python-3.12.8-macos11.pkg"
TMP_DIR="$(mktemp -d)"
PKG_PATH="$TMP_DIR/python-3.12.8-macos11.pkg"

cleanup() {
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT

echo "[1/2] 公式インストーラをダウンロードしています..."
curl -fL --progress-bar "$PKG_URL" -o "$PKG_PATH"

echo ""
echo "[2/2] macOS インストーラを開きます。"
echo "      画面の案内にそって「続ける」→「インストール」を押してください。"
echo "      完了したら、この画面に戻って Enter キーを押してください。"
echo ""
open "$PKG_PATH"

read -r -p "インストールが完了したら Enter キーを押してください..." _
echo "セットアップが完了しました。"
