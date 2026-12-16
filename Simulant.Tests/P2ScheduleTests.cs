using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P2 完整的時間表對照測試（數值來源〔FF Logs〕9 場公開紀錄）。</summary>
    public class P2ScheduleTests
    {
        [Fact]
        public void Light_rampant_starts_at_the_nine_log_median()
        {
            Assert.Equal(127.82, P2Schedule.LightRampantAt, 3);
        }

        [Fact]
        public void Moved_offsets_keep_their_values()
        {
            Assert.Equal(12.2, P2Schedule.FirstAutoAfterSlap, 3);
            Assert.Equal(new[] { 6.33, 3.30 }, P2Schedule.AutosBeforeAbsoluteZero);
            Assert.Equal(2.94, P2Schedule.InPlaceJumpBeforeAbsoluteZero, 3);
            Assert.Equal(52.409, P2Schedule.TakeBackAfterDiamondDust, 3);
        }

        [Fact]
        public void Autos_before_absolute_zero_are_in_descending_order_and_before_the_jump()
        {
            var autos = P2Schedule.AutosBeforeAbsoluteZero;
            Assert.All(autos, a => Assert.True(a > P2Schedule.InPlaceJumpBeforeAbsoluteZero));
            Assert.Equal(autos.OrderByDescending(a => a).ToArray(), autos);
        }

        [Theory]
        [InlineData(20.0, true)]
        [InlineData(20.6, true)]
        [InlineData(19.99, false)]
        [InlineData(14.1, false)]
        public void Absolute_zero_wipes_unless_shiva_is_below_twenty_percent(double percent, bool wipes)
        {
            Assert.Equal(wipes, P2Schedule.AbsoluteZeroWipes(percent));
        }

        [Fact]
        public void Every_logged_kill_was_below_the_absolute_zero_limit()
        {
            // 〔FF Logs〕9 場通關紀錄在絕對零度開始讀條時冰巫女的剩餘血量。
            foreach (var percent in new[] { 14.86, 11.2, 11.66, 15.6, 10.52, 12.04, 15.38, 10.85, 14.06 })
                Assert.False(P2Schedule.AbsoluteZeroWipes(percent));
        }
    }
}
