using Simulant.Core;
using System;
using Xunit;

namespace Simulant.Tests
{
    public class TcBuildTests
    {
        [Fact]
        public void Label_appends_the_tc_revision_to_the_upstream_version()
        {
            Assert.Equal("0.5.0-tc." + TcBuild.Revision, TcBuild.Label(new Version(0, 5, 0, 0)));
        }

        [Fact]
        public void Label_keeps_a_non_zero_fourth_part()
        {
            Assert.Equal("0.4.1.2-tc." + TcBuild.Revision, TcBuild.Label(new Version(0, 4, 1, 2)));
        }

        [Fact]
        public void Describe_names_both_the_tc_label_and_the_upstream_version()
        {
            var text = TcBuild.Describe(new Version(0, 5, 0, 0));
            Assert.Contains(TcBuild.Label(new Version(0, 5, 0, 0)), text);
            Assert.Contains("0.5.0.0", text);
            Assert.StartsWith("繁中版", text);
        }

        [Fact]
        public void Label_rejects_a_missing_version()
        {
            Assert.Throws<ArgumentNullException>(() => TcBuild.Label(null));
        }

        [Fact]
        public void Releases_page_is_the_fork_not_upstream()
        {
            Assert.Contains("lancepokaiwang", TcBuild.ReleasesUrl);
            Assert.DoesNotContain("MnFeN", TcBuild.ReleasesUrl);
        }
    }
}
