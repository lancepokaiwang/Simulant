# 入門指南 PDF 指令稿的單元測試。
# 執行：release/pyenv/Scripts/python -m unittest discover -s tools/guide-pdf -v
import os
import re
import sys
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
DOCS = os.path.normpath(os.path.join(HERE, "..", "..", "docs"))

from guide_md import (DOCS_BASE, collect_headings, convert_chapter, github_slug,  # noqa: E402
                      parse_index, practice_markdown, rewrite_link, strip_web_footer)
from guide_pdf import GuideError, check_fonts, print_pdf, verify_toc_pages  # noqa: E402
import build_guide  # noqa: E402
import tempfile  # noqa: E402
import time  # noqa: E402

# 段落裡出現「換行＋清單記號」表示清單被併進段落（GitHub 會把它當成清單）。
LIST_IN_PARAGRAPH = re.compile(r"<p>(?:(?!</p>).)*\n\s*(?:\d+\.|[-*+])\s", re.S)

ANCH = {"使用說明.md": {"": "intro", "授權": "intro-3"},
        "使用說明/07-重播.md": {"": "ch5", "差異": "ch5-1"},
        "使用說明/08-疑難排解.md": {"": "ch6", "回報問題": "ch6-2"}}

INCLUDED = ["使用說明/01-安裝與連線.md", "使用說明/02-基本操作.md", "使用說明/05-失誤與陣亡.md",
            "使用說明/06-設定.md", "使用說明/07-重播.md", "使用說明/08-疑難排解.md"]


def read_doc(path):
    with open(os.path.join(DOCS, path), encoding="utf-8-sig") as f:
        return f.read()


class MarkdownTests(unittest.TestCase):
    def test_slug_github_rules(self):
        self.assertEqual(github_slug("示範（旁觀自己位子的走位）"), "示範旁觀自己位子的走位")
        self.assertEqual(github_slug("版本更新說明（2026-12-16 起，尚未實測）"), "版本更新說明2026-12-16-起尚未實測")
        self.assertEqual(github_slug("Hello World"), "hello-world")
        self.assertEqual(github_slug("`sim` 指令"), "sim-指令")

    def test_collect_headings_ids_and_duplicates(self):
        hs = collect_headings("# 7. 重播\n\n## 差異\n\n### 差異\n\n## 浮動視窗\n", "ch5")
        self.assertEqual([(h.level, h.slug, h.id) for h in hs],
                         [(1, "7-重播", "ch5"), (2, "差異", "ch5-1"), (3, "差異-1", "ch5-2"), (2, "浮動視窗", "ch5-3")])

    def test_rewrite_same_page_anchor(self):
        self.assertEqual(rewrite_link("#差異", "使用說明/07-重播.md", ANCH), "#ch5-1")

    def test_rewrite_other_included_page(self):
        self.assertEqual(rewrite_link("08-疑難排解.md#回報問題", "使用說明/07-重播.md", ANCH), "#ch6-2")
        self.assertEqual(rewrite_link("使用說明/08-疑難排解.md", "使用說明.md", ANCH), "#ch6")

    def test_rewrite_index_goes_to_toc(self):
        self.assertEqual(rewrite_link("../使用說明.md", "使用說明/07-重播.md", ANCH), "#toc")

    def test_rewrite_not_included_goes_to_github(self):
        self.assertEqual(rewrite_link("03-絕%20光暗未來殲滅戰.md#依輸出扣血", "使用說明/01-安裝與連線.md", ANCH),
                         DOCS_BASE + "使用說明/03-絕%20光暗未來殲滅戰.md#依輸出扣血")
        self.assertEqual(rewrite_link("更新紀錄.md", "使用說明.md", ANCH), DOCS_BASE + "更新紀錄.md")

    def test_rewrite_external_unchanged(self):
        self.assertEqual(rewrite_link("https://x.y/z", "使用說明.md", ANCH), "https://x.y/z")

    def test_rewrite_missing_anchor_falls_back_to_chapter(self):
        with self.assertLogs("guide", level="WARNING"):
            self.assertEqual(rewrite_link("07-重播.md#不存在", "使用說明/08-疑難排解.md", ANCH), "#ch5")

    def test_nested_lists_github_indent(self):
        html = convert_chapter("# 1. T\n\n- a\n  - b\n    - c\n\n1. x\n   - y\n", "使用說明/x.md", "ch9",
                               {"使用說明/x.md": {"": "ch9"}}).html
        self.assertEqual(html.count("<ul>"), 4)   # a、b、c 三層，加上 x 底下 y 那層
        self.assertRegex(html, r"<li>x\s*<ul>\s*<li>y</li>")
        self.assertNotIn("<pre>", html)

    def test_convert_sets_ids_and_strips_number(self):
        ch = convert_chapter("# 7. 重播\n\n## 差異\n\n見[差異](#差異)。\n", "使用說明/07-重播.md", "ch5", ANCH)
        self.assertEqual(ch.title, "重播")
        self.assertIn('id="ch5"', ch.html)
        self.assertIn('id="ch5-1"', ch.html)
        self.assertIn('href="#ch5-1"', ch.html)

    def test_parse_index(self):
        idx = parse_index("# T\n\n適用版本：X\n適用客戶端：FFXIV 繁體中文版 7.3x\n\n## 這是什麼\n\n內容\n\n## 目錄\n\n"
                          "| 頁面 | 內容 |\n|---|---|\n| [3. 絕 光暗未來殲滅戰](使用說明/03-絕%20光暗未來殲滅戰.md) | 區域 1238 |\n")
        self.assertEqual(idx.meta["適用客戶端"], "FFXIV 繁體中文版 7.3x")
        self.assertEqual(idx.sections["這是什麼"].strip(), "內容")
        self.assertEqual(idx.pages, [("使用說明/03-絕 光暗未來殲滅戰.md", "3. 絕 光暗未來殲滅戰", "區域 1238")])

    def test_practice_lists_only_missing_pages(self):
        md = practice_markdown([("使用說明/03-絕 光暗未來殲滅戰.md", "3. 絕 光暗未來殲滅戰", "區域 1238"), ("使用說明/07-重播.md", "7. 重播", "x")],
                               {"使用說明/07-重播.md"})
        self.assertIn("**[絕 光暗未來殲滅戰](使用說明/03-絕%20光暗未來殲滅戰.md)**：區域 1238", md)
        self.assertNotIn("重播", md)

    def test_real_docs_convert(self):
        index = read_doc("使用說明.md")
        # 目錄必須完整列出每個編號章節，新增副本不應只靠修改篇數來通過。
        listed = [path for path, _, _ in parse_index(index).pages]
        chapters = ["使用說明/" + name for name in os.listdir(os.path.join(DOCS, "使用說明"))
                    if re.fullmatch(r"\d{2}-.+\.md", name)]
        self.assertEqual(listed, sorted(chapters))
        self.assertIn("使用說明/09-絕 亞歷山大殲滅戰.md", listed)
        texts = {path: read_doc(path) for path in INCLUDED}
        anchors = {"使用說明.md": {h.slug: h.id for h in collect_headings(index, "intro")}}
        anchors["使用說明.md"][""] = "intro"
        for n, path in enumerate(INCLUDED, 1):
            anchors[path] = {h.slug: h.id for h in collect_headings(texts[path], "ch%d" % n)}
            anchors[path][""] = "ch%d" % n
        for n, path in enumerate(INCLUDED, 1):
            html = convert_chapter(texts[path], path, "ch%d" % n, anchors).html
            bad = [h for h in re.findall(r'href="([^"]*)"', html) if not h.startswith(("#", "http"))]
            self.assertEqual(bad, [], path)
            self.assertIsNone(LIST_IN_PARAGRAPH.search(html), path)

    def test_list_after_paragraph_without_blank_line(self):
        # 08「回報問題」：第 3 步底下縮排的段落之後，第 4 步沒有空行就接上。
        html = convert_chapter("# 1. T\n\n1. 一\n\n   說明\n2. 二\n3. 三\n\n文字\n- 項目\n", "使用說明/x.md", "ch9",
                               {"使用說明/x.md": {"": "ch9"}}).html
        self.assertEqual(html.count("<li>"), 4)
        self.assertIn("<ul>", html)
        self.assertIsNone(LIST_IN_PARAGRAPH.search(html))

    def test_strip_web_footer(self):
        self.assertEqual(strip_web_footer("內容\n\n---\n\n下一頁：[2. 基本操作](02-基本操作.md)\n"), "內容\n")
        self.assertEqual(strip_web_footer("內容\r\n\r\n---\r\n\r\n下一頁：[x](y.md)\r\n"), "內容\n")
        self.assertEqual(strip_web_footer("內容\n\n---\n\n其他\n"), "內容\n\n---\n\n其他\n")

    def test_practice_chapter_links_to_tea(self):
        _, parts = build_guide.build_parts(DOCS)
        practice = parts[-2].chapter.html
        self.assertIn('href="' + DOCS_BASE + '使用說明/09-絕%20亞歷山大殲滅戰.md"', practice)
        self.assertIn("區域 887", practice)

    def test_built_chapters_have_no_web_navigation(self):
        _, parts = build_guide.build_parts(DOCS)
        for part in parts:
            self.assertNotIn("下一頁", part.chapter.html, part.chapter.source)


class PdfCheckTests(unittest.TestCase):
    def test_check_fonts_requires_jhenghei(self):
        check_fonts({"MicrosoftJhengHeiUIRegular", "Consolas"})
        with self.assertRaises(GuideError):
            check_fonts({"SimSun", "Arial"})

    def test_verify_toc_pages_detects_drift(self):
        verify_toc_pages({"ch1": 3, "ch1-1": 4}, {"ch1": 3, "ch1-1": 4, "x": 9})
        with self.assertRaises(GuideError):
            verify_toc_pages({"ch1": 3, "ch1-1": 4}, {"ch1": 3, "ch1-1": 5})
        with self.assertRaises(GuideError):
            verify_toc_pages({"ch1": 3}, {})

    def test_print_pdf_reports_browser_failure(self):
        # 用 Python 假裝成瀏覽器：它不認得 --headless，馬上以非零結束碼結束並寫錯誤輸出。
        work = tempfile.mkdtemp()
        html_path = os.path.join(work, "a.html")
        with open(html_path, "w", encoding="utf-8") as f:
            f.write("<p>x</p>")
        start = time.time()
        with self.assertRaises(GuideError) as caught:
            print_pdf(sys.executable, html_path, os.path.join(work, "a.pdf"), timeout=60)
        self.assertLess(time.time() - start, 15)
        self.assertIn("結束碼", str(caught.exception))
        self.assertIn("headless", str(caught.exception))


if __name__ == "__main__":
    unittest.main()
