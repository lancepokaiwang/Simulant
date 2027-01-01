using Simulant.Core;
using System;
using Xunit;

namespace Simulant.Tests
{
    public class GameClientNoticeTests
    {
        private static readonly GameClientInfo Tc = new GameClientInfo(200, new DateTime(2026, 12, 30, 20, 32, 54), @"C:\TC\game\ffxiv_dx11.exe");
        private static readonly GameClientInfo Global = new GameClientInfo(100, new DateTime(2026, 12, 30, 21, 52, 8), @"C:\Global\game\ffxiv_dx11.exe");

        private static string[] Lines(string notice) => notice.Split(new[] { Environment.NewLine }, StringSplitOptions.None);

        [Fact]
        public void No_notice_with_zero_or_one_client()
        {
            Assert.Null(GameClientNotice.Build(null, 0, null));
            Assert.Null(GameClientNotice.Build(new GameClientInfo[0], 0, null));
            Assert.Null(GameClientNotice.Build(new[] { Tc }, 200, "繁中服（7.3x）"));
        }

        [Fact]
        public void Connected_client_is_listed_first_and_the_other_is_marked_as_not_connected()
        {
            var lines = Lines(GameClientNotice.Build(new[] { Global, Tc }, 200, "繁中服（7.3x）"));

            Assert.StartsWith("同時開著 2 個遊戲", lines[0]);
            Assert.Equal(@"● 目前連線（繁中服（7.3x））：PID 200，12-30 20:32:54 啟動，C:\TC\game\ffxiv_dx11.exe", lines[1]);
            Assert.Equal(@"○ 沒有連線：PID 100，12-30 21:52:08 啟動，C:\Global\game\ffxiv_dx11.exe", lines[2]);
        }

        [Fact]
        public void Text_does_not_depend_on_enumeration_order_but_changes_with_the_connected_client()
        {
            var first = GameClientNotice.Build(new[] { Global, Tc }, 200, "繁中服（7.3x）");

            Assert.Equal(first, GameClientNotice.Build(new[] { Tc, Global }, 200, "繁中服（7.3x）"));
            Assert.NotEqual(first, GameClientNotice.Build(new[] { Tc, Global }, 100, "國服／國際服（7.58）"));
        }

        [Fact]
        public void Bound_but_not_connected_is_not_reported_as_connected()
        {
            var notice = GameClientNotice.Build(new[] { Tc, Global }, 200, null);

            Assert.DoesNotContain("目前連線", notice);
            Assert.StartsWith("● 解析外掛選到，但還沒有連線成功：PID 200", Lines(notice)[1]);
        }

        [Fact]
        public void Nothing_bound_marks_every_client_as_not_connected()
        {
            var notice = GameClientNotice.Build(new[] { Tc, Global }, 0, null);

            Assert.DoesNotContain("●", notice);
            Assert.Contains("○ 沒有連線：PID 100", notice);
            Assert.Contains("○ 沒有連線：PID 200", notice);
        }

        [Fact]
        public void Unreadable_fields_are_left_out_or_named()
        {
            var notice = GameClientNotice.Build(new[] { Tc, new GameClientInfo(300, null, null) }, 200, "繁中服（7.3x）");

            Assert.Contains("○ 沒有連線：PID 300，讀不到安裝路徑", notice);
        }

        [Fact]
        public void Notice_tells_how_to_switch()
        {
            var notice = GameClientNotice.Build(new[] { Tc, Global }, 200, "繁中服（7.3x）");

            Assert.Contains("關閉防火牆", notice);
            Assert.Contains("「伺服器」選國際服或繁中服", notice);
            Assert.DoesNotContain("Refresh List", notice);
        }

        [Fact]
        public void Notice_falls_back_to_manual_steps_when_switching_failed()
        {
            // 地區和 PID 兩項都要改，少一項解析外掛就會用錯地區或接錯遊戲。
            var notice = GameClientNotice.Build(new[] { Tc, Global }, 200, "繁中服（7.3x）", manual: true);

            Assert.Contains("關閉防火牆", notice);
            Assert.Contains("FFXIV Game Region", notice);
            Assert.Contains("Refresh List", notice);
            Assert.Contains("FFXIV Process ID", notice);
        }

        [Fact]
        public void Unconnected_client_shows_its_server_when_known()
        {
            var notice = GameClientNotice.Build(new[] { Tc, new GameClientInfo(300, null, null, false), new GameClientInfo(400, null, null, true) }, 200, "繁中服（7.3x）");

            Assert.Contains("○ 沒有連線（國服／國際服）：PID 300", notice);
            Assert.Contains("○ 沒有連線（繁中服）：PID 400", notice);
        }

        [Fact]
        public void Log_key_changes_only_with_the_clients_or_the_connection()
        {
            var key = GameClientNotice.LogKey(new[] { Tc, Global }, 200, "繁中服（7.3x）");

            // 列舉順序不同、剛啟動還讀不到路徑：同樣的狀況，不再寫一次。
            Assert.Equal(key, GameClientNotice.LogKey(new[] { new GameClientInfo(100, null, null), Tc }, 200, "繁中服（7.3x）"));
            Assert.NotEqual(key, GameClientNotice.LogKey(new[] { Tc, Global }, 100, "國服／國際服（7.58）"));
            Assert.NotEqual(key, GameClientNotice.LogKey(new[] { Tc, Global }, 200, null));
            Assert.NotEqual(key, GameClientNotice.LogKey(new[] { Tc, Global, new GameClientInfo(300, null, null) }, 200, "繁中服（7.3x）"));
        }

        [Fact]
        public void Nothing_is_logged_with_one_client_or_before_the_parser_picks_one()
        {
            Assert.Null(GameClientNotice.LogKey(new[] { Tc }, 200, "繁中服（7.3x）"));
            Assert.Null(GameClientNotice.LogKey(new[] { Tc, Global }, 0, null));
        }

        [Theory]
        [InlineData(0, "繁中服（7.3x）", "遊戲已連線")]
        [InlineData(1, "繁中服（7.3x）", "遊戲已連線")]
        [InlineData(2, null, "遊戲已連線")]
        [InlineData(2, "繁中服（7.3x）", "繁中服（7.3x），共開 2 個")]
        public void Connected_state_names_the_client_only_with_several_clients(int count, string name, string expected)
            => Assert.Equal(expected, GameClientNotice.ConnectedState(count, name));
    }
}
