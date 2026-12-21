"""入門指南 PDF：Markdown 轉換的純邏輯（錨點、連結改寫、章節轉 HTML、首頁解析）。

標題的 id 一律用英數字（章的 key 加流水號），避免中文 id 在 PDF 具名目的地裡的編碼問題；
原檔裡照 GitHub 規則寫的 #錨點 透過 AnchorMap 對應到這些 id。
"""
import logging
import posixpath
import re
from dataclasses import dataclass, field
from typing import Dict, List, Optional, Set, Tuple
from urllib.parse import unquote

import markdown
from markdown.extensions import Extension
from markdown.treeprocessors import Treeprocessor

DOCS_BASE = "https://github.com/lancepokaiwang/Simulant/blob/tc-main/docs/"
INDEX_PAGE = "使用說明.md"

log = logging.getLogger("guide")

# docs 內的路徑 → {GitHub 錨點: id, "": 章的 id}
AnchorMap = Dict[str, Dict[str, str]]


@dataclass
class Heading:
    level: int
    text: str
    slug: str
    id: str


@dataclass
class Chapter:
    key: str
    source: str
    title: str
    html: str
    headings: List[Heading] = field(default_factory=list)


@dataclass
class IndexPage:
    meta: Dict[str, str]
    sections: Dict[str, str]
    pages: List[Tuple[str, str, str]]


_LINK = re.compile(r"\[([^\]]*)\]\([^)]*\)")
_HEADING = re.compile(r"^(#{1,6})\s+(.*?)\s*#*\s*$")
_FENCE = re.compile(r"^\s*(```|~~~)")
_NUMBER = re.compile(r"^\d+\.\s*")
_LIST_ITEM = re.compile(r"^\s*(?:[-*+]|\d+\.)\s+\S")
# 線上文件每頁結尾的「---」加「上一頁／下一頁：…」導覽。
_WEB_FOOTER = re.compile(r"\n\s*-{3,}\s*\n(?:\s*\n)*(?:\s*(?:上一頁|下一頁)：[^\n]*\n?)+\s*\Z")


def strip_web_footer(markdown_text: str) -> str:
    """拿掉頁尾的線上導覽（「下一頁：…」）：PDF 的章節順序和編號不同，留著會指錯。"""
    text = markdown_text.replace("\r\n", "\n")
    stripped = _WEB_FOOTER.sub("", text)
    return stripped.rstrip() + "\n" if stripped != text else text


def separate_lists(markdown_text: str) -> str:
    """在「緊接在文字後面的清單項目」前補一個空行。

    GitHub（CommonMark）的清單不需要前面空一行，Python-Markdown 卻會把它當成上一段的延續，
    例如 08「回報問題」第 3 步底下的段落後面直接接「4. …」。表格列與程式碼區塊不動。
    """
    out = []
    in_fence = False
    prev = ""
    for line in markdown_text.replace("\r\n", "\n").split("\n"):
        if _FENCE.match(line):
            in_fence = not in_fence
        elif (not in_fence and _LIST_ITEM.match(line) and prev.strip()
              and not _LIST_ITEM.match(prev) and not prev.lstrip().startswith(("|", "#"))):
            out.append("")
        out.append(line)
        prev = line
    return "\n".join(out)


def strip_inline(text: str) -> str:
    """去掉 Markdown 行內記號，只留顯示的文字。"""
    return _LINK.sub(r"\1", text).replace("`", "").replace("*", "").strip()


def github_slug(text: str) -> str:
    """GitHub 產生標題錨點的規則：小寫，只留字母、數字、空白、-、_，空白換成 -。"""
    text = strip_inline(text).lower()
    kept = "".join(ch for ch in text if ch.isalnum() or ch in " -_")
    return kept.replace(" ", "-")


def collect_headings(markdown_text: str, key: str) -> List[Heading]:
    headings = []
    seen: Dict[str, int] = {}
    in_fence = False
    counter = 0
    for line in markdown_text.splitlines():
        if _FENCE.match(line):
            in_fence = not in_fence
            continue
        if in_fence:
            continue
        m = _HEADING.match(line)
        if not m:
            continue
        level = len(m.group(1))
        text = strip_inline(m.group(2))
        base = github_slug(m.group(2))
        count = seen.get(base, 0)
        seen[base] = count + 1
        slug = base if count == 0 else "%s-%d" % (base, count)
        if level == 1:
            hid = key
        else:
            counter += 1
            hid = "%s-%d" % (key, counter)
        headings.append(Heading(level, text, slug, hid))
    return headings


def rewrite_link(href: str, source: str, anchors: AnchorMap) -> str:
    if re.match(r"^[a-z][a-z0-9+.-]*:", href, re.IGNORECASE):
        return href
    path, _, frag = href.partition("#")
    path, frag = unquote(path), unquote(frag)
    target = source if not path else posixpath.normpath(posixpath.join(posixpath.dirname(source), path))
    if target == INDEX_PAGE and not frag:
        return "#toc"
    if target in anchors:
        ids = anchors[target]
        if not frag:
            return "#" + ids[""]
        if frag in ids:
            return "#" + ids[frag]
        log.warning("找不到錨點 %s#%s（來自 %s），改連到該章開頭。", target, frag, source)
        return "#" + ids[""]
    return DOCS_BASE + target.replace(" ", "%20") + ("#" + frag if frag else "")


class _GuideTreeprocessor(Treeprocessor):
    def __init__(self, md, owner):
        super().__init__(md)
        self.owner = owner

    def run(self, root):
        o = self.owner
        heads = [el for el in root.iter() if el.tag in ("h1", "h2", "h3", "h4", "h5", "h6")]
        if len(heads) != len(o.headings):
            raise ValueError("%s 的標題數量對不上（%d／%d）" % (o.source, len(heads), len(o.headings)))
        for el, h in zip(heads, o.headings):
            el.set("id", h.id)
            if h.level == 1:
                for child in list(el):
                    el.remove(child)
                el.text = o.title
        for a in root.iter("a"):
            href = a.get("href")
            if href is not None:
                a.set("href", rewrite_link(href, o.source, o.anchors))


class _GuideExtension(Extension):
    def __init__(self, owner):
        super().__init__()
        self.owner = owner

    def extendMarkdown(self, md):
        # inline（20）之後連結才存在；prettify（10）之前。
        md.treeprocessors.register(_GuideTreeprocessor(md, self.owner), "guide", 15)


class _Owner:
    def __init__(self, source, anchors, headings, title):
        self.source = source
        self.anchors = anchors
        self.headings = headings
        self.title = title


def convert_chapter(markdown_text: str, source: str, key: str, anchors: AnchorMap,
                    title: Optional[str] = None) -> Chapter:
    headings = collect_headings(markdown_text, key)
    if title is None:
        h1 = next((h for h in headings if h.level == 1), None)
        title = _NUMBER.sub("", h1.text) if h1 else ""
    owner = _Owner(source, anchors, headings, title)
    md = markdown.Markdown(extensions=["tables", "fenced_code", "sane_lists", _GuideExtension(owner)], tab_length=2)
    html = md.convert(separate_lists(markdown_text))
    for h in headings:
        if h.level == 1:
            h.text = title
    return Chapter(key, source, title, html, headings)


def parse_index(markdown_text: str) -> IndexPage:
    meta: Dict[str, str] = {}
    sections: Dict[str, str] = {}
    current = None
    lines: List[str] = []
    for line in markdown_text.splitlines():
        m = re.match(r"^##\s+(.+?)\s*$", line)
        if m:
            if current is not None:
                sections[current] = "\n".join(lines)
            current, lines = m.group(1), []
            continue
        if current is None:
            mm = re.match(r"^([^\s：#|]+)：(.+)$", line)
            if mm:
                meta[mm.group(1)] = mm.group(2).strip()
        else:
            lines.append(line)
    if current is not None:
        sections[current] = "\n".join(lines)
    pages = []
    for line in sections.get("目錄", "").splitlines():
        m = re.match(r"^\|\s*\[(.+?)\]\((.+?)\)\s*\|\s*(.*?)\s*\|\s*$", line)
        if m:
            pages.append((unquote(m.group(2)), m.group(1), m.group(3)))
    return IndexPage(meta, sections, pages)


def practice_markdown(pages: List[Tuple[str, str, str]], included: Set[str]) -> str:
    """首頁目錄表裡沒收錄進 PDF 的頁面（副本），連結寫成相對 docs 的路徑，給 convert_chapter 以首頁為來源改寫。"""
    out = ["下面這些副本的練習內容、各個預設的處理方式與選項，請看線上的完整說明（點名稱開啟）：", ""]
    for link, label, desc in pages:
        if link in included:
            continue
        out.append("- **[%s](%s)**：%s" % (_NUMBER.sub("", label), link.replace(" ", "%20"), desc))
    return "\n".join(out) + "\n"

