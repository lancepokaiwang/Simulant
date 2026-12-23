using Simulant.Core.Changelog;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>更新紀錄的段落與「要不要跳出更新說明」（繁中服分支新增）。</summary>
    public class ChangelogDocumentTests
    {
        private const string Sample =
            "# 標題\n\n開頭說明 `## <版本>`。\n\n" +
            "## 0.5.0-tc.9（2026-12-17）\n\n### 新增\n\n- x\n\n" +
            "## 0.5.0-tc.8 (2026-12-16)\n\n- y\n\n" +
            "## 更早的版本\n\n- z\n";

        private static ChangelogDocument Doc() => ChangelogDocument.Parse(Sample);

        [Fact]
        public void Parse_SplitsVersionSections()
        {
            var sections = Doc().Sections;
            Assert.Equal(3, sections.Count);
            Assert.Equal("0.5.0-tc.9", sections[0].Label);
            Assert.Equal("2026-12-17", sections[0].Date);
            Assert.True(sections[0].IsVersion);
            Assert.StartsWith("### 新增", sections[0].Body);
            Assert.DoesNotContain("0.5.0-tc.8", sections[0].Body);
            Assert.DoesNotContain("開頭說明", sections[0].Body);
        }

        [Fact]
        public void Parse_HalfWidthParentheses()
        {
            var section = Doc().Sections[1];
            Assert.Equal("0.5.0-tc.8", section.Label);
            Assert.Equal("2026-12-16", section.Date);
        }

        [Fact]
        public void Parse_OlderSectionIsNotVersion()
        {
            var section = Doc().Sections[2];
            Assert.Equal("更早的版本", section.Label);
            Assert.False(section.IsVersion);
            Assert.Null(section.Date);
            Assert.Equal("- z", section.Body);
        }

        [Fact]
        public void Parse_CrLfLineEndings()
            => Assert.Equal("- y", ChangelogDocument.Parse(Sample.Replace("\n", "\r\n")).Find("0.5.0-tc.8").Body);

        [Fact]
        public void Find_ByLabel()
        {
            Assert.Equal("- y", Doc().Find("0.5.0-tc.8").Body);
            Assert.Null(Doc().Find("0.5.0-tc.1"));
        }

        [Fact]
        public void ShouldShow_FirstInstall()
        {
            Assert.True(ChangelogDocument.ShouldShowPopup(null, "0.5.0-tc.9", Doc()));
            Assert.True(ChangelogDocument.ShouldShowPopup("", "0.5.0-tc.9", Doc()));
        }

        [Fact]
        public void ShouldShow_FalseWhenAlreadySeen()
            => Assert.False(ChangelogDocument.ShouldShowPopup("0.5.0-tc.9", "0.5.0-tc.9", Doc()));

        [Fact]
        public void ShouldShow_TrueAfterUpdate()
            => Assert.True(ChangelogDocument.ShouldShowPopup("0.5.0-tc.8", "0.5.0-tc.9", Doc()));

        // 實際的 docs/更新紀錄.md（測試專案用同一個名稱內嵌同一個檔案）。
        [Fact]
        public void Resource_RealChangelogParses()
        {
            var document = ChangelogResource.Load();
            Assert.NotNull(document);
            Assert.True(document.Sections[0].IsVersion);
            var tc8 = document.Find("0.5.0-tc.8");
            Assert.NotNull(tc8);
            Assert.Contains("### 新增", tc8.Body);
            var last = document.Sections[document.Sections.Count - 1];
            Assert.Equal("更早的版本", last.Label);
            for (var i = 0; i < document.Sections.Count - 1; i++)
                Assert.True(document.Sections[i].IsVersion, document.Sections[i].Label);
        }

        [Fact]
        public void ShouldShow_FalseWhenCurrentVersionMissing()
        {
            Assert.False(ChangelogDocument.ShouldShowPopup("0.5.0-tc.9", "0.5.0-tc.10", Doc()));
            Assert.False(ChangelogDocument.ShouldShowPopup(null, "0.5.0-tc.9", null));
        }

        // 開發中先加了這一版的標題、還沒寫內容：不跳空白視窗，也不會因此被記為看過。
        [Fact]
        public void ShouldShow_FalseWhenCurrentSectionEmpty()
        {
            var document = ChangelogDocument.Parse("## 0.5.0-tc.9（2026-12-20）\n\n  \n## 0.5.0-tc.8（2026-12-16）\n- 舊的\n");
            Assert.NotNull(document.Find("0.5.0-tc.9"));
            Assert.False(ChangelogDocument.ShouldShowPopup("0.5.0-tc.8", "0.5.0-tc.9", document));
        }

        [Fact]
        public void Small_releases_have_their_own_section()
        {
            var document = ChangelogDocument.Parse("## 0.5.0-tc.15.1（2026-12-23）\n- 小版本\n\n## 0.5.0-tc.15（2026-12-22）\n- 舊的\n");
            Assert.Equal("- 小版本", document.Find("0.5.0-tc.15.1").Body);
            Assert.Equal("- 舊的", document.Find("0.5.0-tc.15").Body);
            Assert.True(ChangelogDocument.ShouldShowPopup("0.5.0-tc.15", "0.5.0-tc.15.1", document));
        }
    }
}
