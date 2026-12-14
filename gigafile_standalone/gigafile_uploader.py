#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
ギガファイル便 かんたん送信ツール（Mac / Linux / Windows 共通デスクトップ版）
- Python 3 標準ライブラリ + Tkinter のみ（外部パッケージ不要・ブラウザ不要・内部サーバー不要）
- フォルダ自動ZIP化 / 子フォルダ一括URLリスト出力 / 50MB分割送信 / DLパスワード / 案内文コピー / 履歴保存
"""

from __future__ import annotations

import datetime
import http.client
import http.cookiejar
import json
import mimetypes
import os
import platform
import queue
import re
import shutil
import ssl
import subprocess
import sys
import tempfile
import threading
import traceback
import urllib.parse
import urllib.request
import uuid
import webbrowser
import zipfile
from pathlib import Path
from typing import Any, Callable, Dict, List, Optional, Tuple

APP_TITLE = "ギガファイル便 かんたん送信ツール"
APP_VERSION = "1.0"
CHUNK_SIZE = 50 * 1024 * 1024  # 50MB per chunk
STREAM_SLICE = 256 * 1024      # 256KB socket slices for responsive progress & cancel
ALLOWED_DAYS = [3, 5, 7, 14, 30, 60, 100]
DAY_LABELS = [
    ("3日", 3),
    ("5日", 5),
    ("7日", 7),
    ("14日", 14),
    ("30日（おすすめ）", 30),
    ("60日", 60),
    ("100日", 100),
]
USER_AGENT = (
    "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) "
    "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36"
)
SERVER_HOST_RE = re.compile(r"^[0-9]{1,4}\.gigafile\.nu$")
SAFE_GIGA_URL_RE = re.compile(r"^https://([0-9]{1,4}\.)?gigafile\.nu/[^\s\"<>]+$")


# ==============================================================================
# ユーティリティ & データ保存パス
# ==============================================================================
def get_app_base_dir() -> Path:
    if getattr(sys, "frozen", False):
        return Path(sys.executable).resolve().parent
    return Path(__file__).resolve().parent


def ensure_data_dirs(base_dir: Path) -> Dict[str, Path]:
    history_dir = base_dir / "履歴"
    error_dir = base_dir / "エラーログ"
    data_dir = base_dir / "data"
    for d in (history_dir, error_dir, data_dir):
        d.mkdir(parents=True, exist_ok=True)
    return {
        "base": base_dir,
        "history": history_dir,
        "errors": error_dir,
        "data": data_dir,
        "history_json": data_dir / "history.json",
        "process_log": base_dir / "process_log.txt",
    }


def sanitize_filename(name: str, fallback: str = "upload") -> str:
    cleaned = re.sub(r'[\\/:*?"<>|\r\n\t;]+', "_", (name or "").strip())
    cleaned = cleaned.strip(". ")
    return cleaned or fallback


def format_size(num_bytes: int) -> str:
    val = float(max(0, num_bytes))
    for unit in ("B", "KB", "MB", "GB", "TB"):
        if val < 1024.0 or unit == "TB":
            return f"{int(val)} {unit}" if unit == "B" else f"{val:.2f} {unit}"
        val /= 1024.0
    return f"{num_bytes} B"


def count_path_stats(path_obj: Path) -> Tuple[int, int, int]:
    """(file_count, total_bytes, direct_subfolder_count) を返す。"""
    if path_obj.is_file():
        try:
            return 1, path_obj.stat().st_size, 0
        except OSError:
            return 1, 0, 0
    if not path_obj.is_dir():
        return 0, 0, 0

    files = 0
    total = 0
    subfolders = 0
    try:
        for child in path_obj.iterdir():
            if not child.name.startswith(".") and child.is_dir():
                subfolders += 1
    except OSError:
        pass

    for root, dirs, filenames in os.walk(path_obj):
        dirs[:] = [d for d in dirs if not d.startswith(".")]
        for fn in filenames:
            if fn.startswith(".") or fn in ("Thumbs.db", "Desktop.ini"):
                continue
            files += 1
            try:
                total += (Path(root) / fn).stat().st_size
            except OSError:
                pass
    return files, total, subfolders


def suggest_zip_name(paths: List[Path]) -> str:
    today = datetime.date.today().strftime("%Y_%m_%d")
    if not paths:
        return f"{today}_files.zip"
    first = paths[0]
    if len(paths) == 1:
        stem = first.name if first.is_dir() else first.stem
        return f"{sanitize_filename(stem, today)}.zip"
    return f"{today}_{sanitize_filename(first.stem, 'files')}_ほか{len(paths)}件.zip"


def create_zip_archive(
    source_paths: List[Path],
    dest_zip: Path,
    on_status: Optional[Callable[[str], None]] = None,
    cancel_event: Optional[threading.Event] = None,
) -> int:
    """複数のファイル・フォルダを UTF-8 パスで1つの ZIP に圧縮する。"""
    if dest_zip.exists():
        dest_zip.unlink()

    added = 0
    used_roots: set[str] = set()
    with zipfile.ZipFile(dest_zip, "w", compression=zipfile.ZIP_DEFLATED, allowZip64=True) as zf:
        for src in source_paths:
            if cancel_event and cancel_event.is_set():
                raise InterruptedError("アップロードを中止しました。")
            if not src.exists():
                continue

            base_name = sanitize_filename(src.name, "item")
            entry_root = base_name
            idx = 2
            while entry_root.lower() in used_roots:
                if src.is_dir():
                    entry_root = f"{base_name}_{idx}"
                else:
                    p = Path(base_name)
                    entry_root = f"{p.stem}_{idx}{p.suffix}"
                idx += 1
            used_roots.add(entry_root.lower())

            if src.is_file():
                if on_status:
                    on_status(f"ZIPにまとめています: {src.name}")
                zf.write(src, arcname=entry_root)
                added += 1
            elif src.is_dir():
                for root, dirs, filenames in os.walk(src):
                    if cancel_event and cancel_event.is_set():
                        raise InterruptedError("アップロードを中止しました。")
                    dirs[:] = sorted(d for d in dirs if not d.startswith("."))
                    rel_dir = Path(root).relative_to(src)
                    for fn in sorted(filenames):
                        if fn.startswith(".") or fn in ("Thumbs.db", "Desktop.ini"):
                            continue
                        if cancel_event and cancel_event.is_set():
                            raise InterruptedError("アップロードを中止しました。")
                        full_file = Path(root) / fn
                        arc_rel = Path(entry_root) / rel_dir / fn
                        if on_status:
                            on_status(f"ZIPにまとめています: {fn}")
                        zf.write(full_file, arcname=arc_rel.as_posix())
                        added += 1
    return added


def build_friendly_message(results: List[Dict[str, Any]], password: str = "") -> str:
    if not results:
        return ""
    if len(results) == 1:
        r = results[0]
        lines = [
            "データをお送りします。以下のURLからダウンロードをお願いいたします。",
            "",
            f"ダウンロードURL：{r['url']}",
            f"ダウンロード期限：{r['expiryDate']} まで",
        ]
        if password:
            lines.append(f"パスワード：{password}")
        lines.extend(["", "よろしくお願いいたします。"])
        return "\n".join(lines)

    lines = [
        "データをお送りします。該当フォルダのURLからダウンロードをお願いいたします。",
        "",
    ]
    for r in results:
        lines.append(f"■ {r['targetName']}")
        lines.append(r["url"])
    lines.append("")
    lines.append(f"ダウンロード期限：{results[0]['expiryDate']} まで")
    if password:
        lines.append(f"パスワード（共通）：{password}")
    lines.extend(["", "よろしくお願いいたします。"])
    return "\n".join(lines)


def write_process_log(log_path: Path, message: str, level: str = "INFO") -> None:
    try:
        ts = datetime.datetime.now().strftime("%Y/%m/%d %H:%M:%S")
        with log_path.open("a", encoding="utf-8") as f:
            f.write(f"[{ts}] [{level}] {message}\n")
    except Exception:
        pass


def save_history(dirs: Dict[str, Path], results: List[Dict[str, Any]], lifetime_days: int, password: str) -> Path:
    now = datetime.datetime.now()
    ts_disp = now.strftime("%Y/%m/%d %H:%M")
    ts_file = now.strftime("%Y%m%d_%H%M%S")

    # JSON 履歴
    history: List[Dict[str, Any]] = []
    if dirs["history_json"].exists():
        try:
            loaded = json.loads(dirs["history_json"].read_text(encoding="utf-8"))
            if isinstance(loaded, list):
                history = loaded
        except Exception:
            history = []

    for r in results:
        history.insert(
            0,
            {
                "uploadedAt": ts_disp,
                "targetName": r["targetName"],
                "fileName": r["fileName"],
                "url": r["url"],
                "delkey": r["delkey"],
                "expiryDate": r["expiryDate"],
                "lifetimeDays": lifetime_days,
                "password": password,
                "sizeText": r["sizeText"],
            },
        )
    history = history[:200]
    dirs["history_json"].write_text(json.dumps(history, ensure_ascii=False, indent=2), encoding="utf-8")

    # テキスト履歴（メモ帳等ですぐ開ける形式）
    lines = [
        "==================================================",
        f"ギガファイル便 送信履歴 ({ts_disp})",
        "==================================================",
        "",
    ]
    for r in results:
        lines.append(f"対象      : {r['targetName']} ({r['sizeText']})")
        lines.append(f"共有URL   : {r['url']}")
        lines.append(f"期限      : {r['expiryDate']} まで（{lifetime_days}日間）")
        if password:
            lines.append(f"パスワード: {password}")
        if r.get("delkey"):
            lines.append(f"削除キー  : {r['delkey']}")
        lines.append("")
    lines.extend(
        [
            "--------------------------------------------------",
            "【相手への案内文（そのままコピーして使えます）】",
            "--------------------------------------------------",
            build_friendly_message(results, password),
        ]
    )
    txt_path = dirs["history"] / f"history_{ts_file}.txt"
    txt_path.write_text("\n".join(lines), encoding="utf-8-sig")
    return txt_path


def save_error_report(dirs: Dict[str, Path], err: Exception, condition: str, targets: List[Path]) -> Path:
    now = datetime.datetime.now()
    err_path = dirs["errors"] / f"error_log_{now.strftime('%Y%m%d_%H%M%S')}.txt"
    content = "\n".join(
        [
            "==================================================",
            f"{APP_TITLE} エラーレポート",
            "==================================================",
            f"発生日時  : {now.strftime('%Y/%m/%d %H:%M:%S')}",
            f"OS        : {platform.system()} {platform.release()}",
            f"Python    : {platform.python_version()}",
            f"エラー内容: {err}",
            "",
            f"実行条件  : {condition}",
            "対象パス  : " + ", ".join(str(p) for p in targets),
            "",
            "【詳細情報】",
            traceback.format_exc(),
            "==================================================",
        ]
    )
    err_path.write_text(content, encoding="utf-8-sig")
    return err_path


def open_local_folder(folder_path: Path) -> None:
    system = platform.system()
    target = str(folder_path)
    try:
        if system == "Darwin":
            subprocess.Popen(["open", target])
        elif system == "Windows":
            os.startfile(target)  # type: ignore[attr-defined]
        else:
            if shutil.which("xdg-open"):
                subprocess.Popen(["xdg-open", target])
    except Exception:
        pass


def open_safe_giga_url(url: str) -> bool:
    if not SAFE_GIGA_URL_RE.match((url or "").strip()):
        return False
    webbrowser.open(url.strip())
    return True


# ==============================================================================
# GigaFile.nu 通信クライアント（Python 標準ライブラリのみ）
# ==============================================================================
class GigaFileClient:
    def __init__(self, base_url: str = "https://gigafile.nu/") -> None:
        self.base_url = base_url
        self.cookie_jar = http.cookiejar.CookieJar()
        self.ssl_context = ssl.create_default_context()
        self.opener = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self.cookie_jar),
            urllib.request.HTTPSHandler(context=self.ssl_context),
        )

    def _cookie_header_for(self, url: str) -> str:
        dummy_req = urllib.request.Request(url)
        self.cookie_jar.add_cookie_header(dummy_req)
        return dummy_req.get_header("Cookie") or ""

    def discover_server(self) -> str:
        req = urllib.request.Request(self.base_url, headers={"User-Agent": USER_AGENT})
        with self.opener.open(req, timeout=30) as resp:
            html = resp.read().decode("utf-8", errors="ignore")

        m = re.search(r'var\s+server\s*=\s*"([^"]+)"', html)
        if not m:
            m = re.search(r"([0-9]{1,4}\.gigafile\.nu)", html)
        if not m:
            raise RuntimeError("ギガファイル便のサーバーを取得できませんでした。インターネット接続を確認してください。")

        server_host = m.group(1).strip()
        if not SERVER_HOST_RE.match(server_host):
            raise RuntimeError(f"想定外のサーバーホスト名です: {server_host}")

        init_req = urllib.request.Request(f"https://{server_host}/", headers={"User-Agent": USER_AGENT})
        with self.opener.open(init_req, timeout=30) as resp:
            resp.read()
        return server_host

    def upload_file_chunked(
        self,
        file_path: Path,
        display_name: str,
        server_host: str,
        lifetime_days: int,
        dl_password: str = "",
        on_progress: Optional[Callable[[int, int, int, int], None]] = None,
        cancel_event: Optional[threading.Event] = None,
    ) -> Dict[str, Any]:
        if not SERVER_HOST_RE.match(server_host):
            raise ValueError("無効なサーバーホスト名です。")

        total_size = file_path.stat().st_size
        if total_size <= 0:
            raise ValueError(f"ファイルサイズが 0 バイトのため送信できません: {display_name}")

        lifetime = lifetime_days if lifetime_days in ALLOWED_DAYS else 30
        safe_name = sanitize_filename(display_name, file_path.name)
        total_chunks = max(1, (total_size + CHUNK_SIZE - 1) // CHUNK_SIZE)
        upload_id = uuid.uuid4().hex
        upload_url = f"https://{server_host}/upload_chunk.php"

        final_json: Optional[Dict[str, Any]] = None
        sent_overall = 0

        with file_path.open("rb") as fp:
            for chunk_idx in range(total_chunks):
                if cancel_event and cancel_event.is_set():
                    raise InterruptedError("アップロードを中止しました。")

                chunk_bytes = min(CHUNK_SIZE, total_size - (chunk_idx * CHUNK_SIZE))
                boundary = f"----GigaBoundary{uuid.uuid4().hex}"

                fields = [
                    ("id", upload_id),
                    ("name", safe_name),
                    ("chunk", str(chunk_idx)),
                    ("chunks", str(total_chunks)),
                    ("lifetime", str(lifetime)),
                ]
                parts: List[bytes] = []
                for key, val in fields:
                    parts.append(
                        (
                            f"--{boundary}\r\n"
                            f'Content-Disposition: form-data; name="{key}"\r\n\r\n'
                            f"{val}\r\n"
                        ).encode("utf-8")
                    )

                mime_type = mimetypes.guess_type(safe_name)[0] or "application/octet-stream"
                parts.append(
                    (
                        f"--{boundary}\r\n"
                        f'Content-Disposition: form-data; name="file"; filename="{safe_name}"\r\n'
                        f"Content-Type: {mime_type}\r\n\r\n"
                    ).encode("utf-8")
                )
                preamble = b"".join(parts)
                epilogue = f"\r\n--{boundary}--\r\n".encode("utf-8")
                content_length = len(preamble) + chunk_bytes + len(epilogue)

                conn = http.client.HTTPSConnection(server_host, timeout=300, context=self.ssl_context)
                try:
                    headers = {
                        "Host": server_host,
                        "User-Agent": USER_AGENT,
                        "Referer": f"https://{server_host}/",
                        "Origin": f"https://{server_host}",
                        "Content-Type": f"multipart/form-data; boundary={boundary}",
                        "Content-Length": str(content_length),
                    }
                    cookie_hdr = self._cookie_header_for(upload_url)
                    if cookie_hdr:
                        headers["Cookie"] = cookie_hdr

                    conn.putrequest("POST", "/upload_chunk.php")
                    for hk, hv in headers.items():
                        conn.putheader(hk, hv)
                    conn.endheaders()

                    conn.send(preamble)
                    remaining = chunk_bytes
                    while remaining > 0:
                        if cancel_event and cancel_event.is_set():
                            conn.close()
                            raise InterruptedError("アップロードを中止しました。")
                        piece = fp.read(min(STREAM_SLICE, remaining))
                        if not piece:
                            break
                        conn.send(piece)
                        remaining -= len(piece)
                        sent_overall += len(piece)
                        if on_progress:
                            on_progress(sent_overall, total_size, chunk_idx + 1, total_chunks)
                    conn.send(epilogue)

                    resp = conn.getresponse()
                    raw_body = resp.read().decode("utf-8", errors="ignore").strip()

                    class _RespAdapter:
                        def __init__(self, msg: Any) -> None:
                            self._msg = msg

                        def info(self) -> Any:
                            return self._msg

                    self.cookie_jar.extract_cookies(_RespAdapter(resp.msg), urllib.request.Request(upload_url))

                    if resp.status < 200 or resp.status >= 300:
                        raise RuntimeError(f"アップロードに失敗しました (HTTP {resp.status})")
                    if not raw_body:
                        raise RuntimeError(f"分割パート {chunk_idx + 1}/{total_chunks} の応答が空でした。")

                    data = json.loads(raw_body)
                    if data.get("status") is not None and int(data["status"]) != 0:
                        raise RuntimeError(f"サーバーエラー (status={data['status']})")
                    if chunk_idx == total_chunks - 1:
                        final_json = data
                finally:
                    conn.close()

        if not final_json or not final_json.get("url"):
            raise RuntimeError("アップロード完了後にURLを取得できませんでした。")

        url = str(final_json["url"]).strip()
        if not SAFE_GIGA_URL_RE.match(url):
            raise RuntimeError(f"想定外のURLが返されました: {url}")

        delkey = str(final_json.get("delkey", "")).strip()
        file_id = url.rstrip("/").split("/")[-1]
        clean_pass = (dl_password or "").strip()
        pw_ok = False
        if clean_pass and file_id:
            pw_ok = self.set_download_password(server_host, file_id, clean_pass, delkey)

        expiry_date = (datetime.date.today() + datetime.timedelta(days=lifetime)).strftime("%Y/%m/%d")
        return {
            "url": url,
            "delkey": delkey,
            "fileId": file_id,
            "fileName": safe_name,
            "sizeBytes": total_size,
            "sizeText": format_size(total_size),
            "lifetimeDays": lifetime,
            "expiryDate": expiry_date,
            "password": clean_pass if pw_ok else "",
        }

    def set_download_password(self, server_host: str, file_id: str, password: str, delkey: str = "") -> bool:
        if not SERVER_HOST_RE.match(server_host):
            return False
        form_data = urllib.parse.urlencode({"file": file_id, "password": password}).encode("utf-8")
        req = urllib.request.Request(
            f"https://{server_host}/set_password.php",
            data=form_data,
            headers={
                "User-Agent": USER_AGENT,
                "Referer": f"https://{server_host}/",
                "Origin": f"https://{server_host}",
                "Content-Type": "application/x-www-form-urlencoded",
            },
            method="POST",
        )
        try:
            with self.opener.open(req, timeout=30) as resp:
                if 200 <= resp.status < 300:
                    return True
        except Exception:
            pass

        if delkey:
            qs = urllib.parse.urlencode({"file": file_id, "dlkey": password, "delkey": delkey})
            req2 = urllib.request.Request(
                f"https://{server_host}/set_dlkey.php?{qs}",
                headers={"User-Agent": USER_AGENT, "Referer": f"https://{server_host}/"},
            )
            try:
                with self.opener.open(req2, timeout=30) as resp:
                    return 200 <= resp.status < 300
            except Exception:
                return False
        return False


# ==============================================================================
# 純粋デスクトップ GUI（Tkinter / URLなし・ブラウザなし）
# ==============================================================================
def run_desktop_gui(initial_paths: List[Path]) -> int:
    try:
        import tkinter as tk
        from tkinter import filedialog, messagebox, scrolledtext, ttk
    except ImportError:
        print("エラー: Tkinter（画面表示モジュール）が見つかりません。", file=sys.stderr)
        print("同梱の自動セットアップを実行して Python / Tkinter を導入してください。", file=sys.stderr)
        return 1

    dirs = ensure_data_dirs(get_app_base_dir())
    sys_name = platform.system()
    if sys_name == "Darwin":
        ui_font = ("Hiragino Sans", 12)
        ui_font_bold = ("Hiragino Sans", 12, "bold")
        title_font = ("Hiragino Sans", 15, "bold")
        mono_font = ("Menlo", 11)
    elif sys_name == "Windows":
        ui_font = ("Yu Gothic UI", 10)
        ui_font_bold = ("Yu Gothic UI", 10, "bold")
        title_font = ("Yu Gothic UI", 13, "bold")
        mono_font = ("Consolas", 9)
    else:
        ui_font = ("Sans", 10)
        ui_font_bold = ("Sans", 10, "bold")
        title_font = ("Sans", 13, "bold")
        mono_font = ("Monospace", 9)

    BG_CANVAS = "#F4F6F9"
    BG_CARD = "#FFFFFF"
    FG_MAIN = "#0F172A"
    FG_MUTED = "#475569"
    ACCENT = "#0F766E"
    ACCENT_ACTIVE = "#0D625B"
    BORDER = "#CBD5E1"

    root = tk.Tk()
    root.title(APP_TITLE)
    root.geometry("820x820")
    root.minsize(740, 720)
    root.configure(bg=BG_CANVAS)

    style = ttk.Style()
    try:
        style.theme_use("clam")
    except Exception:
        pass
    style.configure("TProgressbar", troughcolor="#E2E8F0", background=ACCENT, thickness=14)
    style.configure("TCombobox", font=ui_font)

    selected_paths: List[Path] = []
    last_results: List[Dict[str, Any]] = []
    last_password: str = ""
    cancel_event = threading.Event()
    ui_queue: "queue.Queue[Tuple[str, Any]]" = queue.Queue()
    is_uploading = False

    # --- ヘッダー ---
    header = tk.Frame(root, bg="#0F172A", height=54)
    header.pack(fill=tk.X)
    header.pack_propagate(False)

    tk.Label(
        header,
        text=APP_TITLE,
        bg="#0F172A",
        fg="#FFFFFF",
        font=title_font,
    ).pack(side=tk.LEFT, padx=18)

    header_right = tk.Frame(header, bg="#0F172A")
    header_right.pack(side=tk.RIGHT, padx=14)

    def show_guide_dialog() -> None:
        win = tk.Toplevel(root)
        win.title("かんたん使い方ガイド")
        win.geometry("580x440")
        win.configure(bg=BG_CARD)
        win.transient(root)

        guide_text = (
            "【3ステップで完了します】\n\n"
            "ステップ 1：送りたいフォルダ・ファイルを選ぶ\n"
            "  「フォルダを選ぶ」または「ファイルを選ぶ」ボタンから選択してください。\n"
            "  フォルダや複数ファイルは、自動で1つのZIPファイルにまとまります。\n\n"
            "ステップ 2：保存期間を選ぶ（初期設定は 30日）\n"
            "  ダウンロードパスワードが必要なときだけ入力してください（空欄でもOK）。\n"
            "  ※親フォルダの中に複数の子フォルダがある場合は、\n"
            "   「子フォルダごとに別々のURLを発行する」にチェックすると一括送信できます。\n\n"
            "ステップ 3：「アップロードを開始する」を押す\n"
            "  完了すると共有URLが表示されます。\n"
            "  「相手への案内文をコピー」を押せば、そのままメールやLINEに貼り付けられます。\n\n"
            "【安心ポイント】\n"
            "・このパソコンからギガファイル便（gigafile.nu）へ直接送信されます。\n"
            "・送信履歴は自動的に「履歴」フォルダへテキスト保存されます。"
        )
        txt = scrolledtext.ScrolledText(
            win, wrap=tk.WORD, font=ui_font, bg=BG_CARD, fg=FG_MAIN, relief=tk.FLAT, padx=16, pady=14
        )
        txt.insert("1.0", guide_text)
        txt.configure(state=tk.DISABLED)
        txt.pack(fill=tk.BOTH, expand=True)

        tk.Button(
            win, text="閉じる", command=win.destroy, font=ui_font_bold, bg="#E2E8F0", fg=FG_MAIN, padx=20, pady=6, relief=tk.FLAT
        ).pack(pady=10)

    def show_history_dialog() -> None:
        win = tk.Toplevel(root)
        win.title("送信履歴")
        win.geometry("700x480")
        win.configure(bg=BG_CANVAS)
        win.transient(root)

        history: List[Dict[str, Any]] = []
        if dirs["history_json"].exists():
            try:
                loaded = json.loads(dirs["history_json"].read_text(encoding="utf-8"))
                if isinstance(loaded, list):
                    history = loaded
            except Exception:
                history = []

        top_bar = tk.Frame(win, bg=BG_CANVAS)
        top_bar.pack(fill=tk.X, padx=14, pady=(12, 6))
        tk.Label(top_bar, text=f"これまでの送信履歴（最新 {len(history)} 件）", bg=BG_CANVAS, fg=FG_MAIN, font=ui_font_bold).pack(side=tk.LEFT)
        tk.Button(
            top_bar,
            text="履歴フォルダを開く",
            command=lambda: open_local_folder(dirs["history"]),
            font=ui_font,
            bg=BG_CARD,
            fg=FG_MAIN,
            relief=tk.SOLID,
            bd=1,
            padx=10,
            pady=3,
        ).pack(side=tk.RIGHT)

        lb_frame = tk.Frame(win, bg=BG_CARD, highlightbackground=BORDER, highlightthickness=1)
        lb_frame.pack(fill=tk.BOTH, expand=True, padx=14, pady=6)

        lb = tk.Listbox(lb_frame, font=ui_font, bg=BG_CARD, fg=FG_MAIN, relief=tk.FLAT, activestyle="none")
        sb = tk.Scrollbar(lb_frame, orient=tk.VERTICAL, command=lb.yview)
        lb.configure(yscrollcommand=sb.set)
        lb.pack(side=tk.LEFT, fill=tk.BOTH, expand=True, padx=6, pady=6)
        sb.pack(side=tk.RIGHT, fill=tk.Y)

        for item in history:
            lb.insert(
                tk.END,
                f"[{item.get('uploadedAt', '')}] {item.get('targetName', '')} ({item.get('sizeText', '')})  |  {item.get('url', '')}",
            )

        btn_bar = tk.Frame(win, bg=BG_CANVAS)
        btn_bar.pack(fill=tk.X, padx=14, pady=(4, 12))

        def _copy_selected(as_msg: bool) -> None:
            sel = lb.curselection()
            if not sel:
                messagebox.showinfo("確認", "コピーする履歴を一覧から選んでください。", parent=win)
                return
            rec = history[sel[0]]
            text = build_friendly_message([rec], rec.get("password", "")) if as_msg else rec.get("url", "")
            root.clipboard_clear()
            root.clipboard_append(text)
            root.update()
            messagebox.showinfo("コピー完了", "クリップボードにコピーしました。", parent=win)

        tk.Button(
            btn_bar, text="選択したURLをコピー", command=lambda: _copy_selected(False), font=ui_font_bold, bg=ACCENT, fg="#FFFFFF", relief=tk.FLAT, padx=14, pady=6
        ).pack(side=tk.LEFT, padx=(0, 8))
        tk.Button(
            btn_bar, text="案内文をコピー", command=lambda: _copy_selected(True), font=ui_font, bg=BG_CARD, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=14, pady=6
        ).pack(side=tk.LEFT)
        tk.Button(
            btn_bar, text="閉じる", command=win.destroy, font=ui_font, bg="#E2E8F0", fg=FG_MAIN, relief=tk.FLAT, padx=16, pady=6
        ).pack(side=tk.RIGHT)

    tk.Button(
        header_right, text="送信履歴", command=show_history_dialog, font=ui_font, bg="#1E293B", fg="#FFFFFF", activebackground="#334155", activeforeground="#FFFFFF", relief=tk.FLAT, padx=12, pady=5
    ).pack(side=tk.LEFT, padx=(0, 8))
    tk.Button(
        header_right, text="使い方", command=show_guide_dialog, font=ui_font, bg="#1E293B", fg="#FFFFFF", activebackground="#334155", activeforeground="#FFFFFF", relief=tk.FLAT, padx=12, pady=5
    ).pack(side=tk.LEFT)

    # --- メイン領域 ---
    main = tk.Frame(root, bg=BG_CANVAS)
    main.pack(fill=tk.BOTH, expand=True, padx=16, pady=12)

    def make_section(parent: tk.Widget, title: str) -> tk.Frame:
        box = tk.Frame(parent, bg=BG_CARD, highlightbackground=BORDER, highlightthickness=1)
        box.pack(fill=tk.X, pady=(0, 10))
        tk.Label(box, text=title, bg=BG_CARD, fg=FG_MAIN, font=ui_font_bold, anchor="w").pack(fill=tk.X, padx=14, pady=(10, 4))
        inner = tk.Frame(box, bg=BG_CARD)
        inner.pack(fill=tk.BOTH, expand=True, padx=14, pady=(0, 12))
        return inner

    # 1. ファイル・フォルダ選択
    sec1 = make_section(main, "1. 送りたいファイル・フォルダを選ぶ（複数選択・フォルダ自動ZIP対応）")

    sec1_btns = tk.Frame(sec1, bg=BG_CARD)
    sec1_btns.pack(fill=tk.X, pady=(2, 8))

    btn_add_folder = tk.Button(
        sec1_btns, text="フォルダを選ぶ", font=ui_font_bold, bg=ACCENT, fg="#FFFFFF", activebackground=ACCENT_ACTIVE, activeforeground="#FFFFFF", relief=tk.FLAT, padx=14, pady=6
    )
    btn_add_folder.pack(side=tk.LEFT, padx=(0, 8))

    btn_add_file = tk.Button(
        sec1_btns, text="ファイルを選ぶ", font=ui_font, bg=BG_CANVAS, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=14, pady=5
    )
    btn_add_file.pack(side=tk.LEFT, padx=(0, 8))

    btn_remove_sel = tk.Button(
        sec1_btns, text="選択を外す", font=ui_font, bg=BG_CARD, fg=FG_MUTED, relief=tk.SOLID, bd=1, padx=10, pady=5
    )
    btn_remove_sel.pack(side=tk.LEFT, padx=(0, 8))

    btn_clear = tk.Button(
        sec1_btns, text="すべてクリア", font=ui_font, bg=BG_CARD, fg=FG_MUTED, relief=tk.SOLID, bd=1, padx=10, pady=5
    )
    btn_clear.pack(side=tk.LEFT)

    lbl_summary = tk.Label(sec1_btns, text="未選択", bg=BG_CARD, fg=FG_MUTED, font=ui_font)
    lbl_summary.pack(side=tk.RIGHT)

    list_wrap = tk.Frame(sec1, bg=BG_CARD, highlightbackground=BORDER, highlightthickness=1)
    list_wrap.pack(fill=tk.X)
    lst_targets = tk.Listbox(list_wrap, height=4, font=ui_font, bg="#FFFFFF", fg=FG_MAIN, relief=tk.FLAT, selectmode=tk.EXTENDED)
    sb_targets = tk.Scrollbar(list_wrap, orient=tk.VERTICAL, command=lst_targets.yview)
    lst_targets.configure(yscrollcommand=sb_targets.set)
    lst_targets.pack(side=tk.LEFT, fill=tk.BOTH, expand=True, padx=4, pady=4)
    sb_targets.pack(side=tk.RIGHT, fill=tk.Y)

    # 2. 設定エリア
    sec2 = make_section(main, "2. 保存期間とパスワードの設定（初期設定は 30日・パスワードなし）")

    row2a = tk.Frame(sec2, bg=BG_CARD)
    row2a.pack(fill=tk.X, pady=(2, 8))

    tk.Label(row2a, text="ダウンロード期限：", bg=BG_CARD, fg=FG_MAIN, font=ui_font).pack(side=tk.LEFT)
    var_days = tk.StringVar(value="30日（おすすめ）")
    cmb_days = ttk.Combobox(row2a, textvariable=var_days, values=[lbl for lbl, _ in DAY_LABELS], state="readonly", width=18)
    cmb_days.pack(side=tk.LEFT, padx=(4, 18))

    tk.Label(row2a, text="パスワード（任意）：", bg=BG_CARD, fg=FG_MAIN, font=ui_font).pack(side=tk.LEFT)
    var_pass = tk.StringVar()
    ent_pass = tk.Entry(row2a, textvariable=var_pass, font=ui_font, width=22, relief=tk.SOLID, bd=1)
    ent_pass.pack(side=tk.LEFT, padx=(4, 0))

    row2b = tk.Frame(sec2, bg=BG_CARD)
    row2b.pack(fill=tk.X, pady=(0, 6))
    tk.Label(row2b, text="ZIPファイル名（任意）：", bg=BG_CARD, fg=FG_MAIN, font=ui_font).pack(side=tk.LEFT)
    var_zip_name = tk.StringVar()
    ent_zip_name = tk.Entry(row2b, textvariable=var_zip_name, font=ui_font, relief=tk.SOLID, bd=1)
    ent_zip_name.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(4, 0))

    var_batch = tk.BooleanVar(value=False)
    chk_batch = tk.Checkbutton(
        sec2,
        text="中の子フォルダごとに別々のURLを発行する（親フォルダ1つ選択時に有効）",
        variable=var_batch,
        bg=BG_CARD,
        fg=FG_MAIN,
        activebackground=BG_CARD,
        font=ui_font,
        state=tk.DISABLED,
    )
    chk_batch.pack(anchor="w")

    # 3. 実行＆進捗エリア
    sec3 = make_section(main, "3. アップロード実行と進行状況")

    row3_btn = tk.Frame(sec3, bg=BG_CARD)
    row3_btn.pack(fill=tk.X, pady=(2, 8))

    btn_start = tk.Button(
        row3_btn,
        text="アップロードを開始する",
        font=ui_font_bold,
        bg=ACCENT,
        fg="#FFFFFF",
        activebackground=ACCENT_ACTIVE,
        activeforeground="#FFFFFF",
        relief=tk.FLAT,
        padx=24,
        pady=9,
    )
    btn_start.pack(side=tk.LEFT, padx=(0, 10))

    btn_cancel = tk.Button(
        row3_btn,
        text="中止する",
        font=ui_font,
        bg="#FEE2E2",
        fg="#B91C1C",
        relief=tk.FLAT,
        padx=14,
        pady=9,
        state=tk.DISABLED,
    )
    btn_cancel.pack(side=tk.LEFT)

    lbl_status = tk.Label(row3_btn, text="待機中：フォルダまたはファイルを選んでください。", bg=BG_CARD, fg=FG_MUTED, font=ui_font, anchor="w")
    lbl_status.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(14, 0))

    prg_bar = ttk.Progressbar(sec3, mode="determinate", maximum=100, value=0)
    prg_bar.pack(fill=tk.X, pady=(0, 8))

    txt_log = scrolledtext.ScrolledText(sec3, height=6, font=mono_font, bg="#F8FAFC", fg=FG_MAIN, relief=tk.SOLID, bd=1)
    txt_log.configure(state=tk.DISABLED)
    txt_log.pack(fill=tk.X)

    # 4. 結果エリア
    sec4 = make_section(main, "4. 発行されたURL（完了後はワンクリックでコピーできます）")

    row4_url = tk.Frame(sec4, bg=BG_CARD)
    row4_url.pack(fill=tk.X, pady=(2, 6))
    tk.Label(row4_url, text="共有URL：", bg=BG_CARD, fg=FG_MAIN, font=ui_font, width=10, anchor="w").pack(side=tk.LEFT)
    var_url = tk.StringVar()
    ent_url = tk.Entry(row4_url, textvariable=var_url, font=mono_font, state="readonly", readonlybackground="#F8FAFC", relief=tk.SOLID, bd=1)
    ent_url.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(0, 8))

    btn_copy_url = tk.Button(row4_url, text="URLをコピー", font=ui_font_bold, bg=ACCENT, fg="#FFFFFF", relief=tk.FLAT, padx=12, pady=5, state=tk.DISABLED)
    btn_copy_url.pack(side=tk.LEFT, padx=(0, 6))

    btn_open_url = tk.Button(row4_url, text="確認ページ", font=ui_font, bg=BG_CANVAS, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=10, pady=4, state=tk.DISABLED)
    btn_open_url.pack(side=tk.LEFT)

    row4_del = tk.Frame(sec4, bg=BG_CARD)
    row4_del.pack(fill=tk.X, pady=(0, 8))
    tk.Label(row4_del, text="削除キー：", bg=BG_CARD, fg=FG_MAIN, font=ui_font, width=10, anchor="w").pack(side=tk.LEFT)
    var_delkey = tk.StringVar()
    ent_delkey = tk.Entry(row4_del, textvariable=var_delkey, font=mono_font, width=18, state="readonly", readonlybackground="#F8FAFC", relief=tk.SOLID, bd=1)
    ent_delkey.pack(side=tk.LEFT, padx=(0, 8))

    btn_copy_del = tk.Button(row4_del, text="削除キーコピー", font=ui_font, bg=BG_CANVAS, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=10, pady=4, state=tk.DISABLED)
    btn_copy_del.pack(side=tk.LEFT, padx=(0, 10))

    btn_copy_msg = tk.Button(
        row4_del,
        text="相手への案内文をコピー（メール・LINE用）",
        font=ui_font_bold,
        bg="#0F172A",
        fg="#FFFFFF",
        relief=tk.FLAT,
        padx=14,
        pady=5,
        state=tk.DISABLED,
    )
    btn_copy_msg.pack(side=tk.LEFT)

    # フッター
    footer = tk.Frame(main, bg=BG_CANVAS)
    footer.pack(fill=tk.X, pady=(2, 0))
    tk.Button(
        footer, text="履歴フォルダを開く", command=lambda: open_local_folder(dirs["history"]), font=ui_font, bg=BG_CARD, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=12, pady=5
    ).pack(side=tk.LEFT, padx=(0, 8))
    tk.Button(
        footer, text="エラーログを開く", command=lambda: open_local_folder(dirs["errors"]), font=ui_font, bg=BG_CARD, fg=FG_MAIN, relief=tk.SOLID, bd=1, padx=12, pady=5
    ).pack(side=tk.LEFT)
    tk.Button(
        footer, text="終了する", command=root.destroy, font=ui_font, bg="#E2E8F0", fg=FG_MAIN, relief=tk.FLAT, padx=16, pady=5
    ).pack(side=tk.RIGHT)

    # --- UI ヘルパー ---
    def append_log(msg: str) -> None:
        ts = datetime.datetime.now().strftime("%H:%M:%S")
        txt_log.configure(state=tk.NORMAL)
        txt_log.insert(tk.END, f"[{ts}] {msg}\n")
        txt_log.see(tk.END)
        txt_log.configure(state=tk.DISABLED)

    def refresh_target_list() -> None:
        lst_targets.delete(0, tk.END)
        total_files = 0
        total_bytes = 0
        sub_count = 0

        for p in selected_paths:
            fc, sz, sc = count_path_stats(p)
            total_files += fc
            total_bytes += sz
            if len(selected_paths) == 1 and p.is_dir():
                sub_count = sc
            kind = "[フォルダ]" if p.is_dir() else "[ファイル]"
            extra = f"（{fc}個・{format_size(sz)}）" if p.is_dir() else f"（{format_size(sz)}）"
            lst_targets.insert(tk.END, f"{kind} {p.name} {extra}")

        if not selected_paths:
            lbl_summary.configure(text="未選択")
            var_batch.set(False)
            chk_batch.configure(state=tk.DISABLED, text="中の子フォルダごとに別々のURLを発行する（親フォルダ1つ選択時に有効）")
        else:
            lbl_summary.configure(text=f"選択: {len(selected_paths)}件 / 合計 {total_files}ファイル ({format_size(total_bytes)})")
            if not var_zip_name.get().strip():
                var_zip_name.set(suggest_zip_name(selected_paths))
            if len(selected_paths) == 1 and selected_paths[0].is_dir() and sub_count > 0:
                chk_batch.configure(
                    state=tk.NORMAL,
                    text=f"中の子フォルダ（{sub_count}個）ごとに別々のURLを発行する（一括モード）",
                )
            else:
                var_batch.set(False)
                chk_batch.configure(state=tk.DISABLED, text="中の子フォルダごとに別々のURLを発行する（親フォルダ1つ選択時に有効）")

    def add_paths(new_paths: List[Path]) -> None:
        existing = {p.resolve() for p in selected_paths}
        changed = False
        for p in new_paths:
            if p.exists():
                rp = p.resolve()
                if rp not in existing:
                    selected_paths.append(rp)
                    existing.add(rp)
                    changed = True
        if changed:
            var_zip_name.set("")
            refresh_target_list()

    def on_pick_folder() -> None:
        if is_uploading:
            return
        chosen = filedialog.askdirectory(title="アップロードするフォルダを選んでください")
        if chosen:
            add_paths([Path(chosen)])

    def on_pick_files() -> None:
        if is_uploading:
            return
        chosen = filedialog.askopenfilenames(title="アップロードするファイルを選んでください（複数選択可）")
        if chosen:
            add_paths([Path(c) for c in chosen])

    def on_remove_selected() -> None:
        if is_uploading:
            return
        indices = list(lst_targets.curselection())
        if not indices:
            return
        for idx in reversed(indices):
            if 0 <= idx < len(selected_paths):
                selected_paths.pop(idx)
        var_zip_name.set("")
        refresh_target_list()

    def on_clear_targets() -> None:
        if is_uploading:
            return
        selected_paths.clear()
        var_zip_name.set("")
        refresh_target_list()

    def copy_to_clipboard(text: str, title: str) -> None:
        if not text:
            return
        root.clipboard_clear()
        root.clipboard_append(text)
        root.update()
        lbl_status.configure(text=f"{title}をクリップボードにコピーしました。")

    def set_controls_busy(busy: bool) -> None:
        nonlocal is_uploading
        is_uploading = busy
        st = tk.DISABLED if busy else tk.NORMAL
        btn_start.configure(state=st)
        btn_add_folder.configure(state=st)
        btn_add_file.configure(state=st)
        btn_remove_sel.configure(state=st)
        btn_clear.configure(state=st)
        ent_pass.configure(state=st)
        ent_zip_name.configure(state=st)
        cmb_days.configure(state=tk.DISABLED if busy else "readonly")
        btn_cancel.configure(state=tk.NORMAL if busy else tk.DISABLED)
        if not busy:
            refresh_target_list()
        else:
            chk_batch.configure(state=tk.DISABLED)

    def get_selected_days() -> int:
        cur = var_days.get()
        for lbl, val in DAY_LABELS:
            if lbl == cur:
                return val
        return 30

    def upload_worker(
        targets: List[Path],
        days: int,
        password: str,
        custom_zip: str,
        batch_sub: bool,
    ) -> None:
        work_dir = Path(tempfile.mkdtemp(prefix="gigafile_work_"))
        cond = f"期限: {days}日 / パスワード: {'あり' if password else 'なし'} / 子フォルダ一括: {'ON' if batch_sub else 'OFF'}"
        write_process_log(dirs["process_log"], f"送信開始 ({cond})")
        try:
            queue_items: List[Tuple[str, Path, str]] = []
            subfolders: List[Path] = []
            if batch_sub and len(targets) == 1 and targets[0].is_dir():
                subfolders = sorted(
                    [p for p in targets[0].iterdir() if p.is_dir() and not p.name.startswith(".")],
                    key=lambda p: p.name.lower(),
                )

            if subfolders:
                ui_queue.put(("log", f"子フォルダ一括モード: {len(subfolders)} 個のフォルダを圧縮します。"))
                for idx, sub in enumerate(subfolders, start=1):
                    if cancel_event.is_set():
                        raise InterruptedError("アップロードを中止しました。")
                    zname = f"{sanitize_filename(sub.name, f'folder_{idx}')}.zip"
                    zpath = work_dir / f"{idx:03d}_{zname}"
                    ui_queue.put(("status", (f"ZIP作成中 ({idx}/{len(subfolders)}): {sub.name}", int((idx / max(1, len(subfolders))) * 15))))
                    added = create_zip_archive([sub], zpath, cancel_event=cancel_event)
                    if added == 0:
                        ui_queue.put(("log", f"空フォルダのためスキップ: {sub.name}"))
                        continue
                    queue_items.append((sub.name, zpath, zname))
            else:
                if len(targets) == 1 and targets[0].is_file() and (not custom_zip or custom_zip == targets[0].name):
                    queue_items.append((targets[0].name, targets[0], targets[0].name))
                else:
                    raw_name = custom_zip or suggest_zip_name(targets)
                    stem = re.sub(r"\.zip$", "", raw_name, flags=re.IGNORECASE)
                    zname = f"{sanitize_filename(stem, 'files')}.zip"
                    zpath = work_dir / zname
                    ui_queue.put(("log", f"ZIPファイルを作成しています: {zname}"))
                    ui_queue.put(("status", (f"ZIPファイル作成中: {zname}", 10)))
                    added = create_zip_archive(
                        targets,
                        zpath,
                        on_status=lambda m: ui_queue.put(("status", (m, 12))),
                        cancel_event=cancel_event,
                    )
                    if added == 0:
                        raise ValueError("選択されたフォルダ内に送信可能なファイルが見つかりませんでした。")
                    queue_items.append((stem, zpath, zname))

            if not queue_items:
                raise ValueError("送信可能なファイルが見つかりませんでした。")

            ui_queue.put(("log", "ギガファイル便のサーバーに接続しています..."))
            ui_queue.put(("status", ("サーバー接続中...", 18)))
            client = GigaFileClient()
            server_host = client.discover_server()
            ui_queue.put(("log", f"送信先サーバー確定: {server_host}"))

            results: List[Dict[str, Any]] = []
            total_items = len(queue_items)
            for idx, (label, fpath, dname) in enumerate(queue_items, start=1):
                if cancel_event.is_set():
                    raise InterruptedError("アップロードを中止しました。")
                ui_queue.put(("log", f"送信開始 ({idx}/{total_items}): {dname} ({format_size(fpath.stat().st_size)})"))

                def _on_prog(sent: int, total: int, part: int, parts: int) -> None:
                    ratio = sent / max(1, total)
                    pct = 20 + int(((idx - 1 + ratio) / total_items) * 78)
                    ui_queue.put(
                        (
                            "status",
                            (
                                f"送信中 ({idx}/{total_items}) {dname} — {int(ratio * 100)}% ({format_size(sent)} / {format_size(total)})",
                                min(98, pct),
                            ),
                        )
                    )

                res = client.upload_file_chunked(
                    file_path=fpath,
                    display_name=dname,
                    server_host=server_host,
                    lifetime_days=days,
                    dl_password=password,
                    on_progress=_on_prog,
                    cancel_event=cancel_event,
                )
                res["targetName"] = label
                results.append(res)
                ui_queue.put(("log", f"完了 ({idx}/{total_items}): {res['url']}"))

            hist_path = save_history(dirs, results, days, password)
            write_process_log(dirs["process_log"], f"送信完了 ({len(results)}件) 履歴: {hist_path}")
            ui_queue.put(("done", (results, password, hist_path)))
        except InterruptedError as ex:
            write_process_log(dirs["process_log"], str(ex), "WARN")
            ui_queue.put(("cancelled", str(ex)))
        except Exception as ex:
            err_file = save_error_report(dirs, ex, cond, targets)
            write_process_log(dirs["process_log"], f"エラー: {ex}", "ERROR")
            ui_queue.put(("error", (str(ex), err_file)))
        finally:
            shutil.rmtree(work_dir, ignore_errors=True)

    def on_start_upload() -> None:
        if is_uploading:
            return
        if not selected_paths:
            messagebox.showwarning("対象未選択", "アップロードするフォルダまたはファイルを選んでください。")
            return

        cancel_event.clear()
        var_url.set("")
        var_delkey.set("")
        btn_copy_url.configure(state=tk.DISABLED)
        btn_open_url.configure(state=tk.DISABLED)
        btn_copy_del.configure(state=tk.DISABLED)
        btn_copy_msg.configure(state=tk.DISABLED)
        prg_bar.configure(value=2)
        set_controls_busy(True)

        days = get_selected_days()
        pw = var_pass.get().strip()
        zname = var_zip_name.get().strip()
        batch_sub = var_batch.get()
        targets_copy = list(selected_paths)

        append_log(f"処理開始（期限: {days}日 / パスワード: {'あり' if pw else 'なし'}）")
        lbl_status.configure(text="アップロードの準備をしています...")

        threading.Thread(
            target=upload_worker,
            args=(targets_copy, days, pw, zname, batch_sub),
            daemon=True,
        ).start()

    def on_cancel_upload() -> None:
        if is_uploading:
            cancel_event.set()
            lbl_status.configure(text="中止しています...")

    def poll_ui_queue() -> None:
        nonlocal last_results, last_password
        try:
            while True:
                kind, payload = ui_queue.get_nowait()
                if kind == "log":
                    append_log(str(payload))
                elif kind == "status":
                    text, pct = payload
                    lbl_status.configure(text=text)
                    prg_bar.configure(value=pct)
                elif kind == "done":
                    results, pw, hist_path = payload
                    last_results = results
                    last_password = pw
                    set_controls_busy(False)
                    prg_bar.configure(value=100)
                    first_url = results[0]["url"]
                    first_del = results[0].get("delkey", "")
                    var_url.set(first_url if len(results) == 1 else f"{first_url} （ほか {len(results) - 1} 件）")
                    var_delkey.set(first_del)
                    btn_copy_url.configure(state=tk.NORMAL)
                    btn_open_url.configure(state=tk.NORMAL)
                    btn_copy_msg.configure(state=tk.NORMAL)
                    if first_del:
                        btn_copy_del.configure(state=tk.NORMAL)

                    # 完了時に自動で案内文をクリップボードへコピー
                    msg_text = build_friendly_message(results, pw)
                    root.clipboard_clear()
                    root.clipboard_append(msg_text)
                    root.update()

                    lbl_status.configure(text=f"完了しました！（{len(results)}件）相手への案内文を自動コピー済みです。")
                    append_log(f"履歴ファイルを保存しました: {hist_path.name}")
                    messagebox.showinfo(
                        "アップロード完了",
                        f"アップロードが完了しました（{len(results)}件）。\n\n"
                        "相手へ送る案内文（URL・期限入り）をクリップボードへ自動コピーしました。\n"
                        "メールや LINE にそのまま貼り付けて送信できます。",
                    )
                elif kind == "cancelled":
                    set_controls_busy(False)
                    prg_bar.configure(value=0)
                    lbl_status.configure(text="アップロードを中止しました。")
                    append_log(str(payload))
                elif kind == "error":
                    err_msg, err_file = payload
                    set_controls_busy(False)
                    prg_bar.configure(value=0)
                    lbl_status.configure(text="エラーが発生しました。")
                    append_log(f"エラー: {err_msg}")
                    messagebox.showerror(
                        "アップロードエラー",
                        f"アップロードに失敗しました。\n\n内容: {err_msg}\n\nエラーレポートを保存しました:\n{err_file.name}",
                    )
        except queue.Empty:
            pass
        root.after(80, poll_ui_queue)

    # ボタンイベント接続
    btn_add_folder.configure(command=on_pick_folder)
    btn_add_file.configure(command=on_pick_files)
    btn_remove_sel.configure(command=on_remove_selected)
    btn_clear.configure(command=on_clear_targets)
    btn_start.configure(command=on_start_upload)
    btn_cancel.configure(command=on_cancel_upload)
    btn_copy_url.configure(command=lambda: copy_to_clipboard("\n".join(r["url"] for r in last_results), "URL"))
    btn_copy_del.configure(command=lambda: copy_to_clipboard(var_delkey.get(), "削除キー"))
    btn_copy_msg.configure(command=lambda: copy_to_clipboard(build_friendly_message(last_results, last_password), "相手への案内文"))
    btn_open_url.configure(command=lambda: open_safe_giga_url(last_results[0]["url"]) if last_results else None)

    if initial_paths:
        add_paths(initial_paths)

    append_log(f"{APP_TITLE} を起動しました（OS: {platform.system()}）")
    root.after(80, poll_ui_queue)
    root.mainloop()
    return 0


def main(argv: Optional[List[str]] = None) -> int:
    args = argv if argv is not None else sys.argv[1:]
    paths = [Path(a) for a in args if a and not a.startswith("-")]
    return run_desktop_gui(paths)


if __name__ == "__main__":
    raise SystemExit(main())
