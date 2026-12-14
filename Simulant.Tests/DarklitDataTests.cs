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

        // ── 「暗水位置」選項（繁中服分支新增，讓使用者能指定要不要換位）──

        [Fact]
        public void Same_row_compares_the_chained_tower_row_with_the_unchained_bait_row()
        {
            Assert.True(DarklitData.SameRow(Soakers, Baiters, chainedWater: 2, unchainedWater: 1));   // 北塔、北排
            Assert.True(DarklitData.SameRow(Soakers, Baiters, chainedWater: 4, unchainedWater: 5));   // 南塔、南排
            Assert.False(DarklitData.SameRow(Soakers, Baiters, chainedWater: 4, unchainedWater: 1));  // 南塔、北排
        }

        [Fact]
        public void Random_rows_keep_the_drawn_waters()
        {
            var waters = new[] { 4, 1 };
            Assert.Equal(waters, DarklitData.ArrangeWaters(waters, Soakers, Baiters, null, self: 0, random: new System.Random(1)));
        }

        [Fact]
        public void Waters_already_in_the_wanted_rows_are_kept()
        {
            Assert.Equal(new[] { 2, 1 }, DarklitData.ArrangeWaters(new[] { 2, 1 }, Soakers, Baiters, true, self: 7, random: new System.Random(1)));
            Assert.Equal(new[] { 4, 1 }, DarklitData.ArrangeWaters(new[] { 4, 1 }, Soakers, Baiters, false, self: 7, random: new System.Random(1)));
        }

        [Fact]
        public void Same_row_moves_the_unchained_water_into_the_chained_row()
        {
            // 有線水 D1 在南塔、無線水 ST 在北排 → 無線水改給南排的 D2 或 D4。
            for (var seed = 0; seed < 50; seed++)
            {
                var result = DarklitData.ArrangeWaters(new[] { 4, 1 }, Soakers, Baiters, true, self: 0, random: new System.Random(seed));
                Assert.Equal(4, result[0]);
                Assert.Contains(result[1], new[] { 5, 7 });
            }
        }

        [Fact]
        public void Different_rows_moves_the_unchained_water_out_of_the_chained_row()
        {
            // 有線水 H1 在北塔、無線水 ST 在北排 → 無線水改給南排的 D2 或 D4。
            for (var seed = 0; seed < 50; seed++)
            {
                var result = DarklitData.ArrangeWaters(new[] { 2, 1 }, Soakers, Baiters, false, self: 0, random: new System.Random(seed));
                Assert.Equal(2, result[0]);
                Assert.Contains(result[1], new[] { 5, 7 });
            }
        }

        [Fact]
        public void The_player_without_water_never_receives_one()
        {
            // 練習者 D2（南排無線、初始點名沒有水）→ 南排只能給 D4。
            for (var seed = 0; seed < 50; seed++)
            {
                var result = DarklitData.ArrangeWaters(new[] { 4, 1 }, Soakers, Baiters, true, self: 5, random: new System.Random(seed));
                Assert.Equal(new[] { 4, 7 }, result);
            }
        }

        [Fact]
        public void The_players_own_unchained_water_stays_and_the_chained_water_moves()
        {
            // 練習者 ST 帶無線水（北排）、有線水 D1 在南塔 → 有線水改給北塔的 H1 或 MT。
            for (var seed = 0; seed < 50; seed++)
            {
                var result = DarklitData.ArrangeWaters(new[] { 4, 1 }, Soakers, Baiters, true, self: 1, random: new System.Random(seed));
                Assert.Equal(1, result[1]);
                Assert.Contains(result[0], new[] { 2, 0 });
            }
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
