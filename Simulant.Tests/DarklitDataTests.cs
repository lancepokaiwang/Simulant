using Simulant.Content.U7a.Data;
using System.Numerics;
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

        [Theory]
        [InlineData(false, 7, -7, -7, -7)] // 希瓦在 A：隊伍 1 標點、MT 4 標點〔記錄檔〕
        [InlineData(true, -7, 7, 7, 7)]    // 希瓦在 C：隊伍 3 標點、MT 2 標點
        public void Party_and_main_tank_stand_on_the_two_markers_beside_Shiva(bool south, float px, float py, float mx, float my)
        {
            Assert.Equal(new Vector2(px, py), DarklitData.AkhRhaiStack(south, false));
            Assert.Equal(new Vector2(mx, my), DarklitData.AkhRhaiStack(south, true));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Escapes_leave_both_groups_of_puddles(bool south)
        {
            // 圓圈半徑 4 米；站位散布最多 0.8 米、離開位置散布最多 1.5 米。
            foreach (var tank in new[] { false, true })
                foreach (var puddleTank in new[] { false, true })
                    Assert.True(Vector2.Distance(DarklitData.AkhRhaiEscape(south, tank), DarklitData.AkhRhaiStack(south, puddleTank)) > 4 + 0.8f + 1.5f);
        }

        [Fact]
        public void Tether_ends_before_the_first_dance()
        {
            // 〔FF Logs〕9 場的光之束縛都是 14.0 秒；真夜舞蹈（最遠）在 27.78 秒。
            Assert.Equal(26.76, DarklitData.TetherEndsAt, 2);
        }

        [Theory]
        [InlineData(5.3f, "距離過近")] // 改版前假隊友在轉換當下的距離
        [InlineData(7.9f, "距離過近")]
        [InlineData(8f, null)]
        [InlineData(25.5f, null)] // 〔記錄檔〕沒拉斷的最長距離
        [InlineData(26f, null)]
        [InlineData(30.9f, "距離過遠")] // 〔記錄檔〕2026-12-25 拉斷的那次
        public void Tether_breaks_when_too_close_or_too_far(float distance, string expected)
            => Assert.Equal(expected, DarklitData.TetherFault(distance));

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void Simulated_positions_keep_every_tether_intact(int side)
        {
            // 連線都是北塔的人連南塔的人。位置照 P41 的 TowerOrBait、Spread、Stack、FirstBait，散布取最大值。
            void Check(Vector2[] north, Vector2[] south, float scatter)
            {
                foreach (var n in north)
                    foreach (var s in south)
                    {
                        Assert.Null(DarklitData.TetherFault(Vector2.Distance(n, s) - 2 * scatter));
                        Assert.Null(DarklitData.TetherFault(Vector2.Distance(n, s) + 2 * scatter));
                    }
            }
            Check(new[] { new Vector2(-2, -10), new Vector2(2, -10) }, new[] { new Vector2(-2, 10), new Vector2(2, 10) }, 0.45f);
            Check(new[] { new Vector2(-3.4f, -7.1f), new Vector2(3.4f, -7.1f) }, new[] { new Vector2(-3.4f, 8.2f), new Vector2(3.4f, 8.2f) }, 0.25f);
            var northStack = new[] { new Vector2(1 * side, -9), new Vector2(5 * side, -8) };
            var southStack = new[] { new Vector2(2.5f * side, 11), new Vector2(4.5f * side, 9), new Vector2(0.5f * side, 9), new Vector2(2.5f * side, 7) };
            Check(northStack, southStack, 0);
            // 引導最遠死刑的坦克先走到正東或正西，這時連線還在。
            var tank = new[] { DarklitData.FarBait(side > 0) };
            Check(tank, southStack, 0.45f);
            Check(northStack, tank, 0.45f);
        }

        [Fact]
        public void Chained_players_are_in_place_before_the_tether_can_break()
            => Assert.True(DarklitData.ChainedInPlaceAt < DarklitData.TetherAt);

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Far_bait_stays_farthest_while_the_others_wait_at_the_stacks(bool rightSafe)
        {
            // 暗之巫女由 (0, 5) 跳向碎靈一擊的目標，停在目標前；其他人還在南北兩處分攤的位置（最外側）。
            var side = rightSafe ? 1 : -1;
            var others = new[] { new Vector2(2.5f * side, 11), new Vector2(4.5f * side, 9), new Vector2(1 * side, -9), new Vector2(5 * side, -8) };
            var origin = new Vector2(0, 5);
            foreach (var target in new[] { new Vector2(8.2f, 3.4f), new Vector2(-8.2f, 3.4f), new Vector2(8.2f, -3.4f), new Vector2(-8.2f, -3.4f),
                new Vector2(3.4f, 8.2f), new Vector2(-3.4f, 8.2f), new Vector2(3.4f, -7.1f), new Vector2(-3.4f, -7.1f) })
            {
                var toTarget = target - origin;
                var boss = origin + toTarget * System.Math.Max(0, 1 - 5 / toTarget.Length());
                var tank = Vector2.Distance(boss, DarklitData.FarBait(rightSafe));
                Assert.All(others, other => Assert.True(tank > Vector2.Distance(boss, other) + 0.45f, $"{target}: {tank}"));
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
