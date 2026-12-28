using System;
using System.Linq;
using Simulant.Content.M10S.Data;
using Xunit;

namespace Simulant.Tests
{
    public class M10SDataTests
    {
        [Fact]
        public void Sections_are_in_order_and_split_no_mechanic()
        {
            Assert.Equal(Enum.GetValues(typeof(M10SSection)).Length, M10SSchedule.SectionStarts.Length);
            Assert.Equal(M10SSchedule.SectionStarts.OrderBy(at => at), M10SSchedule.SectionStarts);
            // 讀條與判定要在同一段。
            void Same(double[] casts, double[] hits)
            {
                for (var i = 0; i < casts.Length; i++)
                    Assert.True(SectionOf(casts[i]) == SectionOf(hits[i]), $"{casts[i]} 與 {hits[i]} 不在同一段");
            }
            Same(M10SSchedule.Inferno, M10SSchedule.InfernoHit);
            Same(M10SSchedule.Cutback, M10SSchedule.CutbackHit);
            Same(M10SSchedule.WaveCast, M10SSchedule.WaveHit);
            Same(M10SSchedule.Spin, M10SSchedule.SpinHit);
            Same(M10SSchedule.DeepImpact, M10SSchedule.DeepImpactHit);
            Same(M10SSchedule.InsaneAir, M10SSchedule.InsaneAirHit);
            Same(M10SSchedule.XtremeWave, M10SSchedule.XtremeWaveHit);
            Same(M10SSchedule.XtremeAir, M10SSchedule.XtremeAirHit);
        }

        private static int SectionOf(double at) => Array.FindLastIndex(M10SSchedule.SectionStarts, start => start <= at);

        [Fact]
        public void Bosses_are_targetable_when_the_log_says()
        {
            Assert.True(M10SSchedule.TargetableAt(true, 0));
            Assert.False(M10SSchedule.TargetableAt(false, 0));
            Assert.False(M10SSchedule.TargetableAt(true, 100));
            Assert.True(M10SSchedule.TargetableAt(false, 100));
            // 兩隻一起放機制的段落，兩隻都打得到。
            foreach (var at in new[] { 200, 250, 325, 460, 530.0 })
                Assert.True(M10SSchedule.TargetableAt(true, at) && M10SSchedule.TargetableAt(false, at));
            // 水牢期間兩隻都打不到。
            Assert.False(M10SSchedule.TargetableAt(true, 360) || M10SSchedule.TargetableAt(false, 360));
        }

        [Fact]
        public void Every_logged_branch_can_be_rolled()
        {
            var rolls = Enumerable.Range(0, 400).Select(seed => M10SBranches.Roll(new Random(seed))).ToArray();
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(2, rolls.Select(roll => roll.Spread[i]).Distinct().Count());
                Assert.Equal(M10SBranches.ObservedLanes[i], rolls.Select(roll => roll.Lanes[i]).Distinct().OrderBy(lane => lane));
                Assert.Equal(2, rolls.Select(roll => roll.Waves[i]).Distinct().Count());
            }
            for (var i = 0; i < 4; i++)
                Assert.Equal(2, rolls.Select(roll => roll.DoubleDip[i]).Distinct().Count());
            Assert.All(rolls, roll => Assert.False(roll.Spread[3]));
            Assert.All(rolls, roll => Assert.True(roll.Waves[0] <= WaveDirection.West && roll.Waves[2] >= WaveDirection.South));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Flame_floater_baits_stretch_the_tether_and_spare_everyone_else(int side)
        {
            for (var order = 0; order < 4; order++)
            {
                var from = FlameFloaterData.DashFrom(order, side);
                var bait = FlameFloaterData.Bait(order, side);
                Assert.True(System.Numerics.Vector2.Distance(from, bait) > FlameFloaterData.SafeTether + 1, $"第 {order + 1} 次的連線太短");
                Assert.True(Math.Abs(bait.X - 100) <= 19.5 && Math.Abs(bait.Y - 100) <= 19.5, "引導位置太靠近場邊");
                for (var other = 0; other < 4; other++)
                    Assert.False(FlameFloaterData.Hits(FlameFloaterData.Wait(other, side), from, bait, 0.5f), $"第 {order + 1} 次打到待命的 {other + 1}");
                // 引導的人站上去時，前面留下的火帶都不能在腳下。
                for (var earlier = 0; earlier < order; earlier++)
                    Assert.False(FlameFloaterData.OnFire(bait, FlameFloaterData.DashFrom(earlier, side), FlameFloaterData.Bait(earlier, side)),
                        $"第 {order + 1} 位站在第 {earlier + 1} 條火帶上");
            }
        }

        [Fact]
        public void Flame_floater_baiters_have_time_to_step_in_and_out()
        {
            for (var order = 0; order < 4; order++)
            {
                var walk = System.Numerics.Vector2.Distance(FlameFloaterData.Wait(order, 0), FlameFloaterData.Bait(order, 0)) / 6;
                // 前一次判定後才進場，判定前 1 秒要站定；引導完要在下一次判定前 1 秒離開。
                var before = M10SSchedule.FlameHit[order] - (order == 0 ? M10SSchedule.FlameFloater : M10SSchedule.FlameHit[order - 1]);
                Assert.True(walk + 1 <= before, $"第 {order + 1} 位來不及進場：走 {walk:0.0} 秒，只有 {before - 1:0.0} 秒");
                if (order < 3)
                    Assert.True(walk + 1 <= M10SSchedule.FlameHit[order + 1] - M10SSchedule.FlameHit[order], $"第 {order + 1} 位來不及離開");
            }
        }

        [Fact]
        public void Flame_floater_sides_match_the_logged_landing_spots()
        {
            // 〔FF Logs〕火紅跳到西邊那場：第 1 次衝到西南角、第 3 次從正西附近出發；跳到北邊那場衝到西北角。
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Boss(3), new System.Numerics.Vector2(80, 100)) < 0.1);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(0, 3), new System.Numerics.Vector2(80.8f, 119.2f)) < 1.5);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(2, 3), new System.Numerics.Vector2(85.6f, 119.4f)) < 1.5);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(0, 0), new System.Numerics.Vector2(81.2f, 81.8f)) < 1.5);
        }
    }
}
