using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>舊版（tc.6）「連鎖爆印銘刻：讀條中換 T」勾選轉成處理方式的對應（繁中服分支，模擬重播）。</summary>
    public class PowderMarkLegacyTests
    {
        [Fact]
        public void Legacy_tank_swap_true_means_tank_swap()
            => Assert.Equal(PowderMarkHandling.TankSwap, PowderMarkData.FromLegacyTankSwap(true));

        [Fact]
        public void Legacy_tank_swap_false_means_solo()
            => Assert.Equal(PowderMarkHandling.Solo, PowderMarkData.FromLegacyTankSwap(false));
    }
}
