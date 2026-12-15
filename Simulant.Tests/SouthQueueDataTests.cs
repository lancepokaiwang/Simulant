using Simulant.Content.U7a.Data;
using Simulant.Simulation;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P1-3 罪壤斷南邊排隊的隨機偏移（自訂，使用者 2026-12-14：實戰排隊會歪歪扭扭）。</summary>
    public class SouthQueueDataTests
    {
        [Fact]
        public void Base_offsets_match_the_old_line()
        {
            // 與原公式逐位元相同；字面值 -7.7f 與 (-3.5f * 2.2f) 在單精度差 1 ulp，所以用原公式比對。
            Assert.Equal(new Vector2((0 - 3.5f) * 2.2f, 8), SouthQueueData.Offset(0));
            Assert.Equal(new Vector2((7 - 3.5f) * 2.2f, 8), SouthQueueData.Offset(7));
        }

        [Fact]
        public void Jitter_stays_inside_the_limits_and_keeps_the_order()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var jitter = SouthQueueData.Jitter(new Random(seed));
                Assert.Equal(8, jitter.Length);
                for (var i = 0; i < 8; i++)
                {
                    Assert.InRange(jitter[i].Shift.X, -0.3f, 0.3f);
                    Assert.InRange(jitter[i].Shift.Y, -0.8f, 0.8f);
                    Assert.InRange(jitter[i].Delay, 0, 0.5);
                    if (i > 0)
                        Assert.True(SouthQueueData.Offset(i).X + jitter[i].Shift.X - (SouthQueueData.Offset(i - 1).X + jitter[i - 1].Shift.X) >= 1.6f - 1e-4f);
                }
            }
        }

        [Fact]
        public void Same_seed_gives_the_same_jitter()
            => Assert.Equal(SouthQueueData.Jitter(new Random(7)), SouthQueueData.Jitter(new Random(7)));

        [Fact]
        public void Jitter_pins_the_draw_order_for_a_known_seed()
        {
            var jitter = SouthQueueData.Jitter(new Random(12345));
            Near(-0.25995186, jitter[0].Shift.X);
            Near(-0.68774480, jitter[0].Shift.Y);
            Near(0.38738257, jitter[0].Delay);
            Near(0.01774983, jitter[7].Shift.X);
            Near(-0.22599198, jitter[7].Shift.Y);
            Near(0.35375274, jitter[7].Delay);
        }

        private static void Near(double expected, double actual)
            => Assert.True(Math.Abs(expected - actual) < 1e-5, $"期望 {expected}，實際 {actual}");

        [Fact]
        public void Jitter_draws_exactly_24_numbers()
        {
            var used = new Random(5);
            SouthQueueData.Jitter(used);
            var expected = new Random(5);
            for (var i = 0; i < 24; i++)
                expected.NextDouble();
            Assert.Equal(expected.Next(), used.Next());
        }

        [Fact]
        public void Seed_comes_from_the_south_queue_stream()
        {
            Assert.Equal(SegmentSeeds.Derive(12345, "P13", 3, 2), SouthQueueData.SeedFor(12345, "P13", 3));
            Assert.NotEqual(SegmentSeeds.Derive(12345, "P13", 3, SegmentSeeds.ExerciseStream), SouthQueueData.SeedFor(12345, "P13", 3));
            Assert.NotEqual(SegmentSeeds.Derive(12345, "P13", 3, SegmentSeeds.OpeningStream), SouthQueueData.SeedFor(12345, "P13", 3));
        }
    }
}
