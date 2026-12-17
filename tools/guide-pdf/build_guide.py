"""產生給玩家看的「仿生石入門指南」PDF。

用法：python build_guide.py --version 0.5.0-tc.9 --output 仿生石入門指南.pdf
需要：Python 3.9 以上、requirements.txt 的套件、Microsoft Edge（或 Chrome）、微軟正黑體。
收錄哪些頁面見 CHAPTERS；首頁目錄表裡沒收錄的頁面會列在「可以練習的副本」。
"""
import argparse
import datetime
import html
import logging
import os
import shutil
import sys
import tempfile
from typing import Dict, List, Optional

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from guide_md import (INDEX_PAGE, AnchorMap, Chapter, collect_headings, convert_chapter, parse_index,  # noqa: E402
                      practice_markdown, strip_web_footer)
from guide_pdf import (GuideError, check_fonts, destination_pages, embedded_fonts, find_browser,  # noqa: E402
                       page_count, print_pdf, verify_toc_pages)

# 正文章節（照 PDF 裡的順序）。新增使用說明頁面時，要收錄就加在這裡；沒加的會列在「可以練習的副本」。
CHAPTERS = [
    "使用說明/01-安裝與連線.md",
    "使用說明/02-基本操作.md",
    "使用說明/05-失誤與陣亡.md",
    "使用說明/06-設定.md",
    "使用說明/07-重播.md",
    "使用說明/08-疑難排解.md",
]
INTRO_SECTIONS = ["這是什麼", "使用前請先知道"]
LICENSE_SECTION = "授權"
PRACTICE_TITLE = "可以練習的副本"

log = logging.getLogger("guide")


class Part:
    """PDF 裡的一章：number 是顯示的章節編號（None 表示不編號）。"""

    def __init__(self, chapter: Chapter, number: Optional[int]):
        self.chapter = chapter
        self.number = number


def read_text(docs: str, path: str) -> str:
    full = os.path.join(docs, path)
    if not os.path.isfile(full):
        raise GuideError("找不到 docs/%s。" % path)
    with open(full, encoding="utf-8-sig") as f:
        return f.read()


def build_parts(docs: str):
    index_text = read_text(docs, INDEX_PAGE)
    index = parse_index(index_text)
    for name in INTRO_SECTIONS + [LICENSE_SECTION]:
        if name not in index.sections:
            raise GuideError("docs/使用說明.md 沒有「## %s」這一節。" % name)
    if not index.pages:
        raise GuideError("docs/使用說明.md 的「目錄」表讀不到任何頁面。")

    intro_md = "# 關於仿生石\n\n" + "".join("## %s\n\n%s\n\n" % (n, index.sections[n]) for n in INTRO_SECTIONS)
    license_md = "# %s\n\n%s\n" % (LICENSE_SECTION, index.sections[LICENSE_SECTION])
    practice_md = "# %s\n\n%s" % (PRACTICE_TITLE, practice_markdown(index.pages, set(CHAPTERS)))
    texts = {path: strip_web_footer(read_text(docs, path)) for path in CHAPTERS}

    # 首頁的內容分成「關於仿生石」與「授權」兩章，錨點都算在 使用說明.md 底下。
    anchors: AnchorMap = {INDEX_PAGE: {"": "intro"}}
    for h in collect_headings(intro_md, "intro"):
        if h.level > 1:
            anchors[INDEX_PAGE][h.slug] = h.id
    anchors[INDEX_PAGE][LICENSE_SECTION] = "license"
    keys = {}
    for n, path in enumerate(CHAPTERS, 1):
        key = "ch%d" % n
        keys[path] = key
        anchors[path] = {h.slug: h.id for h in collect_headings(texts[path], key) if h.level > 1}
        anchors[path][""] = key

    parts = [Part(convert_chapter(intro_md, INDEX_PAGE, "intro", anchors), None)]
    for n, path in enumerate(CHAPTERS, 1):
        parts.append(Part(convert_chapter(texts[path], path, keys[path], anchors), n))
    practice_number = len(CHAPTERS) + 1
    parts.append(Part(convert_chapter(practice_md, INDEX_PAGE, "ch%d" % practice_number, anchors), practice_number))
    parts.append(Part(convert_chapter(license_md, INDEX_PAGE, "license", anchors), None))
    return index, parts


def toc_entries(parts: List[Part]):
    """目錄項目：(id, 層級, 編號文字, 標題)。"""
    entries = []
    for part in parts:
        label = "第 %d 章" % part.number if part.number else ""
        entries.append((part.chapter.key, 1, label, part.chapter.title))
        for h in part.chapter.headings:
            if h.level == 2:
                entries.append((h.id, 2, "", h.text))
    return entries


def render_html(index, parts: List[Part], version: str, pages: Optional[Dict[str, int]]) -> str:
    e = html.escape
    with open(os.path.join(HERE, "guide.css"), encoding="utf-8") as f:
        css = f.read().replace("{{VERSION}}", version.replace("\\", "").replace('"', ""))
    client = index.meta.get("適用客戶端", "")
    today = datetime.date.today().isoformat()

    out = ['<!DOCTYPE html><html lang="zh-Hant"><head><meta charset="utf-8">',
           "<title>仿生石繁中版 入門指南 %s</title><style>%s</style></head><body>" % (e(version), css)]
    out.append(
        '<section class="cover"><div class="cover-ring"><span class="wm wm-a">A</span><span class="wm wm-b">B</span>'
        '<span class="wm wm-c">C</span><span class="wm wm-d">D</span></div>'
        '<div class="cover-body"><div class="cover-kicker">FFXIV 副本模擬器</div>'
        '<div class="cover-title">仿生石</div><div class="cover-sub">Simulant 繁中版</div>'
        '<div class="cover-rule"></div><div class="cover-guide">入門指南</div>'
        '<div class="cover-desc">從安裝、連線、練習、重播到疑難排解</div></div>'
        '<dl class="cover-meta"><dt>版本</dt><dd>%s</dd><dt>適用客戶端</dt><dd>%s</dd><dt>產生日期</dt><dd>%s</dd></dl>'
        "</section>" % (e(version), e(client), today))

    out.append('<nav id="toc" class="toc"><h1 class="toc-title">目錄</h1><ul>')
    for hid, level, label, title in toc_entries(parts):
        number = str(pages[hid]) if pages else "000"
        num = '<span class="toc-num">%s</span>' % e(label) if level == 1 else ""
        out.append('<li class="toc-l%d"><a href="#%s">%s<span class="toc-text">%s</span>'
                   '<span class="toc-dots"></span><span class="toc-page">%s</span></a></li>'
                   % (level, hid, num, e(title), number))
    out.append("</ul></nav>")

    for part in parts:
        cls = "chapter" + ("" if part.number else " unnumbered")
        label = '<div class="chapter-label">第 %d 章</div>' % part.number if part.number else ""
        out.append('<section class="%s">%s%s</section>' % (cls, label, part.chapter.html))
    out.append("</body></html>")
    return "\n".join(out)


def build(docs: str, version: str, output: str, keep_html: bool = False) -> None:
    index, parts = build_parts(docs)
    browser = find_browser()
    work = tempfile.mkdtemp(prefix="guide-")
    try:
        html_path = os.path.join(work, "guide.html")
        draft = os.path.join(work, "draft.pdf")

        # 第一次：目錄頁碼是佔位，輸出後讀每個項目實際在第幾頁。
        with open(html_path, "w", encoding="utf-8") as f:
            f.write(render_html(index, parts, version, None))
        print_pdf(browser, html_path, draft)
        found = destination_pages(draft)
        ids = [entry[0] for entry in toc_entries(parts)]
        missing = [i for i in ids if i not in found]
        if missing:
            raise GuideError("PDF 裡找不到這些目錄項目的位置：%s" % "、".join(missing))
        pages = {i: found[i] for i in ids}

        # 第二次：填入頁碼，再確認填完後頁碼沒有移動。
        with open(html_path, "w", encoding="utf-8") as f:
            f.write(render_html(index, parts, version, pages))
        os.makedirs(os.path.dirname(os.path.abspath(output)), exist_ok=True)
        print_pdf(browser, html_path, output)
        verify_toc_pages(pages, destination_pages(output))
        fonts = embedded_fonts(output)
        check_fonts(fonts)
        if keep_html:
            shutil.copyfile(html_path, os.path.splitext(output)[0] + ".html")
        print("入門指南 PDF：%s（%d 頁；字型：%s）" % (os.path.basename(output), page_count(output), "、".join(sorted(fonts))))
    finally:
        shutil.rmtree(work, ignore_errors=True)


def main(argv: List[str]) -> int:
    parser = argparse.ArgumentParser(description="產生仿生石繁中版入門指南 PDF。")
    parser.add_argument("--version", required=True, help="繁中版編號，例如 0.5.0-tc.9")
    parser.add_argument("--output", required=True, help="輸出的 PDF 路徑")
    parser.add_argument("--docs", default=os.path.normpath(os.path.join(HERE, "..", "..", "docs")))
    parser.add_argument("--keep-html", action="store_true", help="除錯用：在 PDF 旁邊留下 HTML")
    args = parser.parse_args(argv)
    logging.basicConfig(level=logging.WARNING, format="注意：%(message)s")
    try:
        build(args.docs, args.version, args.output, args.keep_html)
        return 0
    except GuideError as error:
        print("入門指南 PDF 產生失敗：%s" % error)
        return 1


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
        sys.stderr.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
