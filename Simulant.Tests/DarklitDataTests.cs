using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P4-1 光與暗的龍詩：兩個暗水同排時誰和誰換（繁中服分支新增）。
    /// 期望值取自使用者提供的攻略 PDF（ぬけまる P4，第 5 頁「例　換塔後兩個水都在北排」）。
    /// 隊員編號 MT 0、ST 1、H1 2、H2 3、D1 4、D2 5、D3 6、D4 7；四個位置依左上、右上、左下、右下排列。
    /// </summary>
    public class DarklitDataTests
    {
        // 連線 H1、MT、D1、D3（蝴蝶結：北塔 H1＋MT、南塔 D1＋D3）；無線 H2、ST、D2、D4。
        private static readonly int[] Soakers = { 2, 0, 4, 6 };
        private static readonly int[] Baiters = { 3, 1, 5, 7 };

        [Fact]
        public void Both_waters_north_swaps_unchained_water_with_the_south_neighbour_on_the_same_side()
        {
            // PDF：北塔有線補帶水、北側引扇的無線坦也帶水 → 北側無線坦和偏東的南側無線 DPS 交換。
            var result = DarklitData.SwapWater(Baiters, Soakers, chainedWater: 2, unchainedWater: 1);
            Assert.Equal(new[] { 3, 7, 5, 1 }, result);
        }

        [Fact]
        public void Both_waters_south_swaps_with_the_north_neighbour()
        {
            // 有線水 D1 在南塔、無線水 D2 在左下 → 和左上的 H2 交換。
            var result = DarklitData.SwapWater(Baiters, Soakers, chainedWater: 4, unchainedWater: 5);
            Assert.Equal(new[] { 5, 1, 3, 7 }, result);
        }

        [Fact]
        public void Waters_in_different_rows_keep_the_original_rows()
        {
            // 有線水 D1 在南塔、無線水 ST 在右上 → 不換。
            var result = DarklitData.SwapWater(Baiters, Soakers, chainedWater: 4, unchainedWater: 1);
            Assert.Equal(Baiters, result);
        }

        [Fact]
        public void Swap_returns_a_new_array()
        {
            var result = DarklitData.SwapWater(Baiters, Soakers, chainedWater: 2, unchainedWater: 1);
            Assert.NotSame(Baiters, result);
            Assert.Equal(new[] { 3, 1, 5, 7 }, Baiters);
        }
    }
}
