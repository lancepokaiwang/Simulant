using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class MechanicHoldTests
    {
        private const double Delay = 1; // 同 SimActorBehaviorController.UptimeDelay

        [Fact]
        public void Interrupted_mechanic_hold_still_counts()
        {
            Assert.Equal(21.6, UptimeHold.AfterInterrupt(UptimeHold.None, 21.6));
            // 第二次中斷時計畫已經不在，不能忘記
            Assert.Equal(21.6, UptimeHold.AfterInterrupt(21.6, null));
            // 新的機制走位取代舊的
            Assert.Equal(15, UptimeHold.AfterInterrupt(21.6, 15));
        }

        [Fact]
        public void Reposition_waits_for_the_remembered_hold()
        {
            Assert.Equal(11, UptimeHold.RepositionFrom(10, UptimeHold.None, Delay));
            Assert.Equal(11, UptimeHold.RepositionFrom(10, 5, Delay));
            Assert.Equal(22.6, UptimeHold.RepositionFrom(10, 21.6, Delay), 6);
        }

        // 第 3 條線（索引 2）點到一仇坦克、第 4 條線（索引 3）是雷：拘束解除後不能在最後的扇形之前離開
        [Fact]
        public void Third_line_target_stays_until_the_last_cones()
        {
            var locked = FallOfFaithTiming.CastAt(2) + FallOfFaithTiming.Lock;
            var released = locked + FallOfFaithTiming.FettersDuration;
            var lastCones = FallOfFaithTiming.CastAt(3) + FallOfFaithTiming.Cones;
            Assert.Equal(15.18, locked, 2);
            Assert.Equal(21.445, lastCones, 3);

            // 沒有記住停留時，會在扇形之前開始換位（這是原本的問題）
            Assert.True(UptimeHold.RepositionFrom(released, UptimeHold.None, Delay) < lastCones);

            var remembered = UptimeHold.AfterInterrupt(UptimeHold.None, FallOfFaithTiming.LastWaveHold);
            Assert.True(UptimeHold.RepositionFrom(released, remembered, Delay) >= FallOfFaithTiming.LastWaveHold);
        }

        [Fact]
        public void Fall_of_faith_hold_covers_every_line()
            => Assert.All(Enumerable.Range(0, 4), wave =>
                Assert.True(FallOfFaithTiming.LastWaveHold >= FallOfFaithTiming.CastAt(wave) + FallOfFaithTiming.Cones));

        // 前兩輪：旋轉鐳射開始時已經在走下一次走位；停留接得上，中間沒有空檔
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Laser_hold_reaches_the_next_move(int round)
        {
            var nextMove = RelativityTiming.LaserHits[round] + RelativityTiming.NextMoveDelay;
            Assert.True(RelativityTiming.HoldUntil(round) >= nextMove);
            Assert.True(nextMove < RelativityTiming.LaserHits[round] + RelativityTiming.SpinDelay);
        }

        // 第 3 輪：旋轉鐳射到約 58.5 秒，停留接到眩暈結束後的下一次走位（54.74 秒）
        [Fact]
        public void Last_laser_hold_reaches_the_move_after_the_stun()
        {
            var lastSpin = RelativityTiming.LaserHits[2] + RelativityTiming.SpinDelay + (RelativityTiming.SpinSteps - 1) * RelativityTiming.SpinInterval;
            Assert.Equal(58.5, lastSpin, 1);
            Assert.Equal(RelativityTiming.StunEnds, RelativityTiming.HoldUntil(2));
        }

        [Fact]
        public void Second_stack_hold_covers_the_last_explosion()
            => Assert.True(ApocalypseTiming.SecondStackHold >= ApocalypseTiming.ExplosionAt(ApocalypseTiming.ExplosionCount - 1));
    }
}
