using Simulant.Core.Changelog;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>更新紀錄的 Markdown 轉網頁（繁中服分支新增，版本更新說明）。</summary>
    public class ChangelogHtmlTests
    {
        private static string Html(string markdown)
            => ChangelogHtml.ToHtmlFragment(markdown).Replace("\r", string.Empty).Replace("\n", string.Empty);

        [Fact]
        public void Html_Heading()
            => Assert.Equal("<h3>新增</h3>", Html("### 新增"));

        [Fact]
        public void Html_NestedList()
            => Assert.Equal("<ul><li>a<ul><li>b<ul><li>c</li></ul></li></ul></li><li>d</li></ul>",
                Html("- a\n  - b\n    - c\n- d"));

        [Fact]
        public void Html_IndentedParagraphStaysInItem()
            => Assert.Equal("<ul><li>a<ul><li>b<p>note</p></li></ul></li><li>c</li></ul>",
                Html("- a\n  - b\n\n    note\n- c"));

        [Fact]
        public void Html_BlankLineBetweenItemsKeepsList()
            => Assert.Equal("<ul><li>a</li><li>b</li></ul>", Html("- a\n\n- b"));

        [Fact]
        public void Html_Paragraph()
        {
            Assert.Equal("<p>一段文字</p>", Html("一段文字"));
            Assert.Equal("<ul><li>a</li></ul><p>文字</p>", Html("- a\n\n文字"));
        }

        [Fact]
        public void Html_EscapesSpecialCharacters()
            => Assert.Contains("P4→P5 &lt;版本&gt; &amp; x", Html("P4→P5 <版本> & x"));

        [Fact]
        public void Html_BoldAndCode()
        {
            Assert.Equal("<p><strong>粗</strong> <code>碼</code></p>", Html("**粗** `碼`"));
            Assert.Contains("<code>**x**</code>", Html("`**x**`"));
            Assert.Contains("<code>&lt;a&gt;</code>", Html("`<a>`"));
        }

        [Fact]
        public void Html_Link()
            => Assert.Contains("<a href=\"https://github.com/lancepokaiwang/Simulant/blob/tc-main/docs/使用說明.md\">使用說明</a>",
                Html("[使用說明](使用說明.md)"));

        [Fact]
        public void ResolveLink_Cases()
        {
            Assert.Equal("https://x.y/z", ChangelogHtml.ResolveLink("https://x.y/z"));
            Assert.Equal(ChangelogHtml.DocsBaseUrl + "使用說明/07-重播.md", ChangelogHtml.ResolveLink("使用說明/07-重播.md"));
            Assert.Equal(ChangelogHtml.DocsBaseUrl + "06-設定.md#為什麼停用自動更新", ChangelogHtml.ResolveLink("06-設定.md#為什麼停用自動更新"));
        }

        [Fact]
        public void Page_HasEncodingAndEdgeMode()
        {
            var page = ChangelogHtml.ToPage("A<B", "- x", ChangelogStyle.Default);
            Assert.Contains("<meta charset=\"utf-8\">", page);
            Assert.Contains("<meta http-equiv=\"X-UA-Compatible\" content=\"IE=edge\">", page);
            Assert.Contains("<title>A&lt;B</title>", page);
            Assert.Contains("<li>x</li>", page);
        }
    }
}
