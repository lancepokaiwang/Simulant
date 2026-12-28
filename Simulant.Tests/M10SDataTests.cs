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
    }
}
