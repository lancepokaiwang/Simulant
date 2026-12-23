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
            Assert.Equal("0.5.0-tc." + TcBuild.Number(TcBuild.Revision, TcBuild.Patch), TcBuild.Label(new Version(0, 5, 0, 0)));
        }

        [Theory]
        [InlineData(15, 0, "15")]
        [InlineData(15, 1, "15.1")]
        public void Number_adds_the_patch_only_for_small_releases(int revision, int patch, string expected)
            => Assert.Equal(expected, TcBuild.Number(revision, patch));

        [Fact]
        public void Label_keeps_a_non_zero_fourth_part()
        {
            Assert.Equal("0.4.1.2-tc." + TcBuild.Number(TcBuild.Revision, TcBuild.Patch), TcBuild.Label(new Version(0, 4, 1, 2)));
        }

        [Fact]
        public void Describe_names_both_the_tc_label_and_the_upstream_version()
        {
            var text = TcBuild.Describe(new Version(0, 5, 0, 0));
            Assert.Contains(TcBuild.Label(new Version(0, 5, 0, 0)), text);
            Assert.Contains("0.5.0.0", text);
            Assert.StartsWith("繁中版", text);
        }

        [Theory]
        [InlineData("1018", null, "build 1018")]
        [InlineData("1018", "1222-1435", "build 1018+1222-1435")]
        [InlineData(null, null, "build 不明")]
        [InlineData("", "1222-1435", "build 不明")]
        public void FormatBuild_shows_the_commit_count_and_the_time_of_uncommitted_builds(string number, string stamp, string expected)
        {
            Assert.Equal(expected, TcBuild.FormatBuild(number, stamp));
        }

        [Theory]
        [InlineData("9b8dd3f", "build 1018，9b8dd3f")]
        [InlineData(null, "build 1018")]
        public void AppendCommit_adds_the_commit_when_known(string commit, string expected)
        {
            Assert.Equal(expected, TcBuild.AppendCommit("build 1018", commit));
        }

        [Fact]
        public void Describe_includes_the_build_but_the_release_label_does_not()
        {
            var version = new Version(0, 5, 0, 0);
            Assert.Contains(TcBuild.Label(version) + " " + TcBuild.Build, TcBuild.Describe(version));
            Assert.DoesNotContain("build", TcBuild.Label(version));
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
