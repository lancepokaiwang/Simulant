using Simulant.Content.U7a.Data;
using System;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P4 完整的時間表對照測試（數值來源〔FF Logs〕9 場公開紀錄）。改數值時必須同時改這裡。</summary>
    public class P4ScheduleTests
    {
        [Fact]
        public void Wyrm_follows_after_armor_without_overriding_scripted_jumps()
        {
            var times = P4Schedule.WyrmFollowTimes(14.33).ToArray();
            Assert.Equal(14.43, times.First(), 6);
            Assert.Contains(14.83, times);
            Assert.Contains(25.33, times);
            Assert.Equal(64.35, times.Last(), 6);
            Assert.All(times, t => Assert.Contains(P4Schedule.ShivaMovableWindows, w => t > w.Start && t <= w.End));
            Assert.Equal(times.OrderBy(t => t).Distinct(), times);
            Assert.Empty(P4Schedule.WyrmFollowTimes(P4Schedule.OracleJumpAt));
        }

        [Fact]
        public void Shiva_window_matches_the_logs()
        {
            // 場數依序 4、2、4 場；第三段在 27.65 起的「不跟隨」期間，結束後回到不跟隨（HoldAfter）。
            Assert.Equal(new[] { (11.60, 14.83, false), (22.79, 25.33, false), (63.25, 64.39, true) }, P4Schedule.ShivaMovableWindows);
        }

        [Fact]
        public void Last_window_ends_exactly_at_the_oracle_jump()
        {
            // 第三段的結束就是冰巫女跳到西側的那一刻，P4Full 用同一個常數排「首領回到場中」的跳躍；兩者必須相同。
            Assert.Equal(64.39, P4Schedule.OracleJumpAt);
            Assert.Equal(P4Schedule.OracleJumpAt, P4Schedule.ShivaMovableWindows[P4Schedule.ShivaMovableWindows.Length - 1].End);
        }

        [Fact]
        public void Shiva_windows_are_ordered_and_do_not_overlap()
        {
            var windows = P4Schedule.ShivaMovableWindows;
            Assert.All(windows, window => Assert.True(window.End > window.Start));
            for (var i = 1; i < windows.Length; i++)
                Assert.True(windows[i].Start > windows[i - 1].End);
        }

        [Fact]
        public void Shiva_does_not_turn_while_transforming()
        {
            // 〔記錄檔〕14.35 變身，22.44 才第一次轉向。第一段空檔在變身中結束，第二段在變身後才開始。
            const double armorAt = 5.23 + 9.10;
            Assert.True(P4Schedule.Transforming(P4Schedule.ShivaMovableWindows[0].End, armorAt));
            Assert.False(P4Schedule.Transforming(P4Schedule.TransformEndsAt, armorAt));
            Assert.InRange(P4Schedule.TransformEndsAt, P4Schedule.ShivaAutoAttacks[0], P4Schedule.ShivaMovableWindows[1].Start);
        }

        [Fact]
        public void Shiva_auto_attacks_match_the_logs()
        {
            Assert.Equal(new[] { 22.39, 25.42, 28.45, 63.27 }, P4Schedule.ShivaAutoAttacks);
        }

        // 〔FF Logs〕9 場中位數：P4 完整的時間（賦形開始讀條往前 5.23 秒為 0）與 P4-2 單獨的時間（逐場以時間結晶開始讀條為 0）。
        // 串接時 P4-2 的零點是 P4 完整的 85.37（P4Full.CrystallizeAt）。
        private const double CrystallizeAt = 85.37;

        [Theory]
        // 可選中、死亡輪迴讀條、讀條結束、四次分攤、無盡頓悟讀條、讀條結束、分攤（相對死亡輪迴或無盡頓悟讀條的位移照原作者的間隔，分攤間隔照紀錄 1.07）。
        [InlineData("可選中", -0.1, 148.30, 62.71)]
        [InlineData("死亡輪迴讀條", 0, 148.39, 62.80)]
        [InlineData("死亡輪迴讀條結束", 4, 152.35, 66.76)]
        [InlineData("死亡輪迴第 1 次分攤", 4.9, 153.24, 67.66)]
        [InlineData("死亡輪迴第 2 次分攤", 4.9 + 1.07, 154.31, 68.73)]
        [InlineData("死亡輪迴第 3 次分攤", 4.9 + 2 * 1.07, 155.38, 69.81)]
        [InlineData("死亡輪迴第 4 次分攤", 4.9 + 3 * 1.07, 156.44, 70.88)]
        public void Crystal_akh_morn_is_within_0_2_s_embedded_and_alone(string row, double offset, double embeddedMedian, double aloneMedian)
        {
            var time = P4Schedule.CrystalAkhMornCastAt + offset;
            Assert.True(Math.Abs(CrystallizeAt + time - embeddedMedian) <= 0.2, $"{row}：P4 完整 {CrystallizeAt + time:0.00}，紀錄 {embeddedMedian}");
            Assert.True(Math.Abs(time - aloneMedian) <= 0.2, $"{row}：P4-2 單獨 {time:0.00}，紀錄 {aloneMedian}");
        }

        [Theory]
        [InlineData("無盡頓悟讀條", 0, 156.53, 70.97)]
        [InlineData("無盡頓悟讀條結束", 6, 162.49, 76.96)]
        [InlineData("無盡頓悟分攤", 6.9, 163.38, 77.85)]
        public void Crystal_morn_afah_is_within_0_2_s_embedded_and_alone(string row, double offset, double embeddedMedian, double aloneMedian)
        {
            var time = P4Schedule.CrystalMornAfahCastAt + offset;
            Assert.True(Math.Abs(CrystallizeAt + time - embeddedMedian) <= 0.2, $"{row}：P4 完整 {CrystallizeAt + time:0.00}，紀錄 {embeddedMedian}");
            Assert.True(Math.Abs(time - aloneMedian) <= 0.2, $"{row}：P4-2 單獨 {time:0.00}，紀錄 {aloneMedian}");
        }

        [Fact]
        public void Crystal_akh_morn_ends_before_morn_afah_starts()
        {
            Assert.Equal(1.07, P4Schedule.CrystalAkhMornInterval, 3);
            var lastHit = P4Schedule.CrystalAkhMornCastAt + 4.9 + 3 * P4Schedule.CrystalAkhMornInterval;
            Assert.True(lastHit < P4Schedule.CrystalMornAfahCastAt);
        }

        [Fact]
        public void Enrage_starts_at_the_two_log_median()
        {
            Assert.Equal(165.48, P4Schedule.EnrageCastAt, 3);
        }

        [Theory]
        // 只有依輸出扣血、還沒結束、兩位首領沒有都歸零時才讀狂暴。不扣血時照紀錄在 165.66 打倒，不讀狂暴（和改之前相同）。
        [InlineData(false, true, false, true)]
        [InlineData(false, true, true, false)]
        [InlineData(false, false, false, false)]
        [InlineData(false, false, true, false)]
        [InlineData(true, true, false, false)]
        [InlineData(true, false, false, false)]
        public void Enrage_cast_starts_only_when_damage_is_on_and_a_boss_is_still_up(bool ended, bool damageActive, bool bothZeroed, bool expected)
        {
            Assert.Equal(expected, P4Schedule.EnrageCastStarts(ended, damageActive, bothZeroed));
        }

        [Theory]
        // 〔記錄檔〕開始讀條時的血量（希瓦、暗之巫女）與有沒有連線、哪一種。
        [InlineData(32.75, 38.10, 1u)]
        [InlineData(35.98, 49.82, 1u)]
        [InlineData(16.87, 7.70, 2u)]
        [InlineData(9.26, 3.07, 2u)]
        [InlineData(20.62, 16.91, 0u)]
        [InlineData(29.46, 31.69, 0u)]
        // 剛好 5% 不算超過；都打倒時不連線。
        [InlineData(20, 15, 0u)]
        [InlineData(0, 0, 0u)]
        public void Morn_afah_tethers_the_bosses_when_hp_differs_too_much(double shiva, double oracle, uint tether)
        {
            Assert.Equal(tether, P4Schedule.MornAfahTether(shiva, oracle));
            Assert.Equal(tether != 0, P4Schedule.MornAfahFails(shiva, oracle));
        }

        [Fact]
        public void Morn_afah_is_judged_after_the_tether_and_before_the_hit()
        {
            Assert.True(P4Schedule.MornAfahTetherDelay < P4Schedule.MornAfahJudgeDelay);
            Assert.True(P4Schedule.MornAfahJudgeDelay < P4Schedule.MornAfahHitDelay);
        }

        [Fact]
        public void Auto_attacks_are_in_order()
        {
            Assert.Equal(P4Schedule.ShivaAutoAttacks.OrderBy(time => time), P4Schedule.ShivaAutoAttacks);
        }
    }
}
