using System.Linq;
using System.Numerics;
using Simulant.Content.U5a.Data;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    // 繁中服分支（2026-12-23）：模擬騎士開翅膀的時段。時間直接從產生的紀錄表算，資料重新產生而時段變了，這裡會失敗。
    public class WingScheduleTests
    {
        private const double P2End = 267.59; // P2 零點到 P3 零點（P2完整.EmbedNextPhaseAt）
        private const double P1BEnd = 28.09; // 限制器減檔到 P2 零點（TeaSchedule.P2 − TeaP1Data.LimitCutAt）

        private static double[] Times(IncomingPhase phase)
            => phase.Statuses.Where(s => s.Status == WingGather.AllyStatus).Select(s => s.At).ToArray();

        private static (double, double)[] Fru(int phase)
            => WingSchedule.Build(Times(FruIncomingData.Phase(phase)), 0, at => FruWings.WingNeedsPosition(phase, at))
                .Select(e => (System.Math.Round(e.Open, 2), System.Math.Round(e.Close, 2))).ToArray();

        [Fact]
        public void Fru_episodes_come_from_the_recorded_mitigation()
        {
            Assert.Empty(Fru(1));
            Assert.Equal(new[] { (81.79, 82.79), (257.88, 265.63) }, Fru(2));
            Assert.Equal(new[] { (0.0, 7.22) }, Fru(3));
            Assert.Empty(Fru(4));
            Assert.Equal(new[] { (214.20, 215.20) }, Fru(5));
        }

        [Theory]
        [InlineData(2, 81.79, false)] // 光之暴走，每個人都有站位，不能集合
        [InlineData(2, 257.88, true)]
        [InlineData(2, 264.63, true)]
        [InlineData(3, 0.22, true)]
        [InlineData(5, 214.20, true)]
        public void Fru_position_is_required_only_when_everyone_can_gather(int phase, double at, bool needed)
            => Assert.Equal(needed, FruWings.WingNeedsPosition(phase, at));

        [Fact]
        public void Wings_carry_over_from_p2_to_p3_without_closing()
        {
            const double origin = 1000;
            var p2 = WingSchedule.Build(Times(FruIncomingData.Phase(2)), origin, at => FruWings.WingNeedsPosition(2, at), 0,
                Times(FruIncomingData.Phase(3)), P2End);
            Assert.False(p2[0].Continues);
            Assert.True(p2[1].Continues);
            Assert.Equal(origin + P2End + 7.22, p2[1].Close, 2);

            var p3 = WingSchedule.Build(Times(FruIncomingData.Phase(3)), origin + P2End, at => FruWings.WingNeedsPosition(3, at));
            Assert.True(WingSchedule.Joins(p2[1], p3[0]));
            Assert.False(WingSchedule.Joins(p2[0], p3[0]));
        }

        [Fact]
        public void Starting_late_skips_closed_wings_but_keeps_open_ones()
        {
            var times = Times(FruIncomingData.Phase(2));
            Assert.Equal(257.88, Assert.Single(WingSchedule.Build(times, 0, _ => true, 82.79)).Open);
            Assert.Equal(257.88, Assert.Single(WingSchedule.Build(times, 0, _ => true, 260)).Open);
            Assert.Empty(WingSchedule.Build(times, 0, _ => true, 266));
        }

        // 絕 亞歷山大殲滅戰：每一段都有人在走機制站位（表在 docs/開發說明/10-絕 亞歷山大殲滅戰.md），只演出，不要求站位。
        [Theory]
        [InlineData("B", TeaIncomingSegment.P1B, 27.64, 28.64)]
        [InlineData("B", TeaIncomingSegment.P2, 0.00, 1.00)]
        [InlineData("B", TeaIncomingSegment.P3, 245.30, 246.30)]
        [InlineData("B", TeaIncomingSegment.P4, 345.15, 348.78)]
        [InlineData("D", TeaIncomingSegment.P2, 0.04, 1.04)]
        [InlineData("D", TeaIncomingSegment.P3, 288.41, 297.45)]
        public void Tea_episode_is_show_only(string lineup, object segment, double open, double close)
        {
            var part = (TeaIncomingSegment)segment;
            var episode = Assert.Single(Tea(lineup, part));
            Assert.Equal(open, episode.Open, 2);
            Assert.Equal(close, episode.Close, 2);
            Assert.False(TeaWings.WingNeedsPosition(part, open));
            Assert.False(episode.Gathers);
        }

        [Fact]
        public void Tea_table_lists_every_episode()
            => Assert.Equal(6, TeaIncomingData.Lineups.Sum(lineup => System.Enum.GetValues(typeof(TeaIncomingSegment))
                .Cast<TeaIncomingSegment>().Sum(segment => Tea(lineup.Name, segment).Length)));

        [Fact]
        public void Tea_lineup_b_carries_over_from_limit_cut_to_p2()
        {
            var lineup = TeaLineups.Find(TeaIncomingData.Lineups, "B");
            var first = WingSchedule.Build(Times(TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P1B)), 0, _ => false, 0,
                Times(TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P2)), P1BEnd);
            Assert.True(Assert.Single(first).Continues);
            Assert.Equal(P1BEnd + 1, first[0].Close, 2);
        }

        // 重播的騎士在開翅膀那一刻還沒轉身，讀到的面向是舊的，只有位置照紀錄。判定用的面向不能受它影響。
        [Theory]
        [InlineData(110f, 100f)] // 可選中的首領
        [InlineData(null, null)] // 沒有首領，面向場中央
        public void Live_and_replay_judge_the_cone_with_the_same_facing(float? bossX, float? bossY)
        {
            var center = new Vector2(100, 100);
            var paladin = new Vector2(100, 108);
            var boss = bossX.HasValue ? new Vector2(bossX.Value, bossY.Value) : (Vector2?)null;
            var live = WingSchedule.Facing(true, paladin, boss, center, System.Math.PI / 2);
            var replay = WingSchedule.Facing(true, paladin, boss, center, -System.Math.PI / 2);
            Assert.Equal(live, replay);

            for (var degrees = 0; degrees < 360; degrees++)
            {
                var angle = degrees * System.Math.PI / 180;
                var member = paladin + 5 * new Vector2((float)System.Math.Sin(angle), (float)System.Math.Cos(angle));
                Assert.Equal(WingGather.Covers(member, paladin, live, 8), WingGather.Covers(member, paladin, replay, 8));
            }
        }

        [Fact]
        public void Facing_points_at_the_target()
        {
            var center = new Vector2(100, 100);
            Assert.Equal(System.Math.PI / 2, WingSchedule.Facing(true, center, new Vector2(110, 100), center, 0), 3);
            Assert.Equal(System.Math.PI, System.Math.Abs(WingSchedule.Facing(true, new Vector2(100, 108), null, center, 0)), 3);
            // 站在目標上時方向沒有意義，固定面向南。
            Assert.Equal(0, WingSchedule.Facing(true, new Vector2(100.1f, 100), null, center, 2));
            // 只演出時不轉身。
            Assert.Equal(2, WingSchedule.Facing(false, new Vector2(100, 108), null, center, 2));
        }

        [Theory]
        [InlineData(false, 3, true, false, true)]   // 練習者在範圍外
        [InlineData(false, 3, true, true, false)]   // 練習者在範圍內
        [InlineData(true, 3, true, false, false)]   // 示範模式的替身
        [InlineData(false, 4, true, false, false)]  // 模擬隊員
        [InlineData(false, 3, false, false, false)] // 不要求站位的時段
        public void Only_the_practitioner_outside_required_wings_loses_mitigation(bool demo, int slot, bool needed, bool covered, bool denied)
            => Assert.Equal(denied, WingSchedule.DeniesMitigation(demo, slot, 3, needed, () => covered));

        [Theory]
        [InlineData(true, 3, true)]
        [InlineData(false, 4, true)]
        [InlineData(false, 3, false)]
        public void Range_is_not_checked_when_it_cannot_matter(bool demo, int slot, bool needed)
            => Assert.False(WingSchedule.DeniesMitigation(demo, slot, 3, needed, () => throw new System.InvalidOperationException("不需要計算範圍")));

        private static WingEpisode[] Tea(string lineup, TeaIncomingSegment segment)
        {
            var data = TeaIncomingChoice.SegmentData(TeaLineups.Find(TeaIncomingData.Lineups, lineup), segment);
            return data == null ? new WingEpisode[0]
                : WingSchedule.Build(Times(data), 0, at => TeaWings.WingNeedsPosition(segment, at)).ToArray();
        }
    }
}
