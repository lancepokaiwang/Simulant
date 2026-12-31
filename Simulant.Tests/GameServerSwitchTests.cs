using Simulant.Core;
using System;
using System.Windows.Forms;
using Xunit;

namespace Simulant.Tests
{
    public class GameServerSwitchTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 31);
        private static readonly GameClientInfo Tc = new GameClientInfo(200, Day, "tc", true);
        private static readonly GameClientInfo Global = new GameClientInfo(100, Day, "global", false);

        [Theory]
        [InlineData(GameServerChoice.Global, 200, 100, "Global")]
        [InlineData(GameServerChoice.Tc, 100, 200, "繁體中文")]
        [InlineData(GameServerChoice.Tc, 200, 200, "繁體中文")]
        [InlineData(GameServerChoice.Tc, 0, 200, "繁體中文")]
        public void Chosen_server_gets_its_process_and_region(GameServerChoice choice, int bound, int pid, string region)
        {
            var plan = GameServerSwitch.Plan(new[] { Tc, Global }, bound, choice);

            Assert.True(plan.Found);
            Assert.Equal(pid, plan.ProcessId);
            Assert.Equal(region, plan.Region);
        }

        [Fact]
        public void Two_clients_of_the_same_server_keep_the_bound_one_or_take_the_latest()
        {
            var later = new GameClientInfo(50, Day.AddHours(1), "tc", true);

            Assert.Equal(200, GameServerSwitch.Plan(new[] { later, Tc }, 200, GameServerChoice.Tc).ProcessId);
            Assert.Equal(50, GameServerSwitch.Plan(new[] { Tc, later, Global }, 100, GameServerChoice.Tc).ProcessId);
        }

        [Fact]
        public void Missing_server_releases_the_process_and_matches_the_region_of_the_remaining_client()
        {
            var plan = GameServerSwitch.Plan(new[] { Tc }, 0, GameServerChoice.Global);

            Assert.False(plan.Found);
            Assert.Null(plan.ProcessId);
            Assert.Equal("繁體中文", plan.Region);
            Assert.Null(GameServerSwitch.Plan(new GameClientInfo[0], 0, GameServerChoice.Global).Region);
        }

        [Fact]
        public void Client_with_unreadable_version_is_never_chosen()
        {
            var unknown = new GameClientInfo(300, Day, null);

            Assert.False(GameServerSwitch.Plan(new[] { unknown }, 300, GameServerChoice.Global).Found);
            Assert.False(GameServerSwitch.Plan(new[] { unknown }, 300, GameServerChoice.Tc).Found);
        }

        [Fact]
        public void Auto_does_not_touch_the_region()
        {
            var plan = GameServerSwitch.Plan(new[] { Tc, Global }, 200, GameServerChoice.Auto);

            Assert.Null(plan.ProcessId);
            Assert.Null(plan.Region);
        }

        [Fact]
        public void Key_changes_with_choice_clients_and_version_but_not_with_order()
        {
            var key = GameServerSwitch.Key(new[] { Tc, Global }, GameServerChoice.Tc);

            Assert.Equal(key, GameServerSwitch.Key(new[] { Global, Tc }, GameServerChoice.Tc));
            Assert.NotEqual(key, GameServerSwitch.Key(new[] { Global, Tc }, GameServerChoice.Global));
            Assert.NotEqual(key, GameServerSwitch.Key(new[] { Tc }, GameServerChoice.Tc));
            Assert.NotEqual(key, GameServerSwitch.Key(new[] { Tc, new GameClientInfo(100, Day, null) }, GameServerChoice.Tc));
        }

        private static Control Page(out ComboBox region, out ComboBox process)
        {
            region = new ComboBox { Name = "cboRegion", DropDownStyle = ComboBoxStyle.DropDownList };
            region.Items.AddRange(new object[] { "Global", "中文", "???", "繁體中文" });
            region.SelectedIndex = 3;
            process = new ComboBox { Name = "cboProcessID", DropDownStyle = ComboBoxStyle.DropDownList };
            process.Items.AddRange(new object[] { "Automatic", "200" });
            process.SelectedIndex = 0;
            var page = new Panel();
            var group = new GroupBox();
            group.Controls.Add(region);
            group.Controls.Add(process);
            page.Controls.Add(group);
            return page;
        }

        [Fact]
        public void Page_selects_region_and_an_unlisted_process_with_one_event_each()
        {
            using (var page = Page(out var region, out var process))
            {
                var events = "";
                region.SelectedIndexChanged += (_, __) => events += "R" + region.SelectedItem + ";";
                process.SelectedIndexChanged += (_, __) => events += "P" + process.SelectedItem + ";";

                Assert.Null(ParserSettingsPage.Apply(page, 100, "Global", false, out var changed));
                Assert.True(changed);
                Assert.Equal("RGlobal;P100;", events);

                Assert.Null(ParserSettingsPage.Apply(page, 100, "Global", true, out changed));
                Assert.False(changed);

                Assert.Null(ParserSettingsPage.Apply(page, null, null, false, out changed));
                Assert.Equal("RGlobal;P100;PAutomatic;", events);
            }
        }

        [Fact]
        public void Page_only_fixes_the_region_when_automatic_already_found_the_client()
        {
            using (var page = Page(out var region, out var process))
            {
                Assert.Null(ParserSettingsPage.Apply(page, 100, "Global", true, out var changed));
                Assert.True(changed);
                Assert.Equal("Global", region.SelectedItem);
                Assert.Equal("Automatic", process.SelectedItem);
            }
        }

        [Fact]
        public void Page_reports_a_problem_and_changes_nothing_when_the_parser_differs()
        {
            Assert.NotNull(ParserSettingsPage.Apply(null, 100, "Global", false, out _));
            using (var empty = new Panel())
                Assert.NotNull(ParserSettingsPage.Apply(empty, 100, "Global", false, out _));
            using (var page = Page(out var region, out var process))
            {
                Assert.NotNull(ParserSettingsPage.Apply(page, 100, "沒有的地區", false, out var changed));
                Assert.False(changed);
                Assert.Equal(3, region.SelectedIndex);
                Assert.Equal("Automatic", process.SelectedItem);
            }
        }
    }
}
