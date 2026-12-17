"""入門指南 PDF：用 Edge（或 Chrome）無介面模式輸出 PDF，讀具名目的地、檢查字型與目錄頁碼。"""
import os
import re
import shutil
import subprocess
import tempfile
import time
from pathlib import Path
from typing import Dict, Iterable, Set

from pypdf import PdfReader


class GuideError(Exception):
    pass


def find_browser() -> str:
    roots = [os.environ.get("ProgramFiles(x86)"), os.environ.get("ProgramFiles"), os.environ.get("LOCALAPPDATA")]
    names = [os.path.join("Microsoft", "Edge", "Application", "msedge.exe"),
             os.path.join("Google", "Chrome", "Application", "chrome.exe")]
    for name in names:
        for root in roots:
            if root and os.path.isfile(os.path.join(root, name)):
                return os.path.join(root, name)
    raise GuideError("找不到 Microsoft Edge 或 Chrome，無法產生入門指南 PDF。")


def print_pdf(browser: str, html_path: str, pdf_path: str, timeout: float = 120) -> None:
    if os.path.exists(pdf_path):
        os.remove(pdf_path)
    # 獨立的使用者資料夾：使用者自己開著 Edge 時，不會把工作交給那個 Edge 而立刻返回。
    profile = tempfile.mkdtemp(prefix="guide-edge-")
    try:
        args = [browser, "--headless", "--disable-gpu", "--no-pdf-header-footer", "--no-first-run",
                "--no-default-browser-check", "--user-data-dir=" + profile,
                "--print-to-pdf=" + os.path.abspath(pdf_path), Path(os.path.abspath(html_path)).as_uri()]
        try:
            subprocess.run(args, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=timeout)
        except subprocess.TimeoutExpired:
            raise GuideError("瀏覽器輸出 PDF 超過 %d 秒沒有結束。" % timeout)
        deadline = time.time() + timeout
        last = -1
        while time.time() < deadline:
            size = os.path.getsize(pdf_path) if os.path.exists(pdf_path) else -1
            if size > 0 and size == last:
                return
            last = size
            time.sleep(0.5)
        raise GuideError("瀏覽器沒有產生 PDF（%s）。" % os.path.basename(pdf_path))
    finally:
        shutil.rmtree(profile, ignore_errors=True)


def destination_pages(pdf_path: str) -> Dict[str, int]:
    reader = PdfReader(pdf_path)
    pages = {}
    for name, dest in reader.named_destinations.items():
        number = reader.get_destination_page_number(dest)
        if number is not None and number >= 0:
            pages[name.lstrip("/")] = number + 1
    return pages


def page_count(pdf_path: str) -> int:
    return len(PdfReader(pdf_path).pages)


def embedded_fonts(pdf_path: str) -> Set[str]:
    fonts = set()
    for page in PdfReader(pdf_path).pages:
        resources = page.get("/Resources")
        if resources is None:
            continue
        font_dict = resources.get_object().get("/Font")
        if font_dict is None:
            continue
        for ref in font_dict.get_object().values():
            base = ref.get_object().get("/BaseFont")
            if base:
                fonts.add(re.sub(r"^[A-Z]{6}\+", "", str(base).lstrip("/")))
    return fonts


def check_fonts(font_names: Iterable[str]) -> None:
    names = sorted(set(font_names))
    if not any("MicrosoftJhengHei" in n for n in names):
        raise GuideError("PDF 沒有用到微軟正黑體（實際字型：%s），這台電腦可能沒有這個字型。" % ("、".join(names) or "無"))


def verify_toc_pages(expected: Dict[str, int], actual: Dict[str, int]) -> None:
    for key, page in expected.items():
        if actual.get(key) != page:
            raise GuideError("目錄頁碼對不上：%s 目錄寫第 %d 頁，實際是 %s。" % (key, page, actual.get(key, "找不到")))
