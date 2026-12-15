using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P3 完整的時間表對照測試（數值來源〔FF Logs〕9 場公開紀錄）。改數值時必須同時改這裡。</summary>
    public class P3ScheduleTests
    {
        [Fact]
        public void Windows_match_the_logs()
        {
            Assert.Equal(new[] { (100.97, 102.56), (152.23, 153.95), (161.53, 162.68) }, P3Schedule.MovableWindows);
        }

        [Fact]
        public void Windows_are_ordered_and_do_not_overlap()
        {
            var windows = P3Schedule.MovableWindows;
            Assert.All(windows, window => Assert.True(window.End > window.Start));
            for (var i = 1; i < windows.Length; i++)
                Assert.True(windows[i].Start > windows[i - 1].End);
        }

        [Fact]
        public void Apocalypse_starts_at_the_nine_log_median()
        {
            Assert.Equal(109.63, P3Schedule.ApocalypseAt, 3);
        }

        [Fact]
        public void Auto_attacks_match_the_logs()
        {
            Assert.Equal(new[] { 83.81, 91.88, 99.94, 102.97, 108.02, 160.37 }, P3Schedule.AutoAttacks);
            Assert.Equal(new[] { 6.47, 13.52, 42.69 }, P3Schedule.ApocalypseAutoAttacks);
        }

        [Fact]
        public void Full_phase_and_apocalypse_auto_attacks_do_not_repeat_when_embedded()
        {
            // 串接時 P3 完整放自己的普攻、P3-2 放它段內的普攻；P3 完整的不能落在 P3-2 那幾次之間。
            var apocalypse = P3Schedule.ApocalypseAutoAttacks.Select(time => P3Schedule.ApocalypseAt + time).ToArray();
            Assert.All(P3Schedule.AutoAttacks, time => Assert.True(time < P3Schedule.ApocalypseAt || time > apocalypse.Last()));
            // 合起來由早到晚，相鄰兩次至少隔 2.5 秒（紀錄裡普攻約 3 秒一次，沒有重複的）。
            var merged = P3Schedule.AutoAttacks.Concat(apocalypse).OrderBy(time => time).ToArray();
            for (var i = 1; i < merged.Length; i++)
                Assert.True(merged[i] - merged[i - 1] > 2.5, $"第 {i} 與第 {i + 1} 次普攻太近：{merged[i - 1]}、{merged[i]}");
            Assert.Equal(9, merged.Length);
        }

        [Fact]
        public void Auto_attacks_are_in_order()
        {
            Assert.Equal(P3Schedule.AutoAttacks.OrderBy(time => time), P3Schedule.AutoAttacks);
            Assert.Equal(P3Schedule.ApocalypseAutoAttacks.OrderBy(time => time), P3Schedule.ApocalypseAutoAttacks);
        }
    }
}
