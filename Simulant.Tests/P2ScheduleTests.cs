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
    }
}
