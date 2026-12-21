using System.Linq;
using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    public class WyrmFollowScheduleTests
    {
        // P4Full：賦形起讀 5.23 秒，9.10 秒後變身。檢查每個時點，避免漏掉中間取樣。
        [Fact]
        public void Every_follow_sample_is_present_in_all_three_windows()
        {
            var times = P4Schedule.WyrmFollowTimes(5.23 + 9.10).ToArray();
            Assert.Equal(42, times.Length);
            AssertTicks(times, 0, 5, 14430);
            AssertTicks(times, 5, 25, 22890);
            Assert.Equal(25.33, times[30], 6); // 最後 40 ms 仍需補停點
            AssertTicks(times, 31, 11, 63350);
            Assert.Equal(0.04, P4Schedule.OracleJumpAt - times.Last(), 6);
        }

        private static void AssertTicks(double[] times, int offset, int count, int firstMs)
        {
            for (int i = 0; i < count; ++i)
                Assert.Equal((firstMs + i * 100) / 1000.0, times[offset + i], 6);
        }

        // 人工變身時間只用來測試邊界。變身當下已對齊，不應補先前的取樣。
        [Theory]
        [InlineData(14.73, 14.83, 38)] // 恰剩一個週期，停點不可重複
        [InlineData(14.82, 14.83, 38)] // 不足一個週期，仍補停點
        [InlineData(14.83, 22.89, 37)]
        [InlineData(25.32, 25.33, 12)]
        [InlineData(25.33, 63.35, 11)]
        [InlineData(64.28, 64.38, 1)]
        public void Late_armor_only_samples_remaining_windows(double armor, double first, int count)
        {
            var times = P4Schedule.WyrmFollowTimes(armor).ToArray();
            Assert.Equal(count, times.Length);
            Assert.Equal(first, times[0], 6);
            Assert.All(times, t => Assert.True(t > armor && t < P4Schedule.OracleJumpAt));
        }

        [Theory]
        [InlineData(64.29)]
        [InlineData(64.38)]
        public void Last_partial_tick_yields_to_the_scripted_jump(double armor)
        {
            Assert.Empty(P4Schedule.WyrmFollowTimes(armor));
        }
    }
}
