using Simulant.Content.U7a.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P3-1 時間壓縮·絕「依巨集標記」（繁中服分支新增）：點名 → 標記 → 方位，以及同點名兩人依按巨集的順序分左右。
    /// 期望值取自 ぽにこね 的巨集與跡部王國改站位圖（見 RelativityMacroData 的註解）。
    /// 點名代碼 0 TH 短火、1 TH 冰、2 TH 中火、3／4 TH 長火、5／6 DPS 短火、7 DPS 中火、8 DPS 長火、9 DPS 冰；
    /// dir8 以黃色沙漏三角形的頂點為北（0）、逆時針（1 西北、2 西、3 西南、4 南、5 東南、6 東、7 東北）。
    /// </summary>
    public class RelativityMacroDataTests
    {
        /// <summary>所有合法的點名組合：冰在 TH 組（TH 冰中長長、DPS 短短中長）或冰在 DPS 組（TH 短中長長、DPS 短短中冰）。</summary>
        public static IEnumerable<object[]> LegalCodeSets => new[]
        {
            new object[] { new[] { 1, 2, 3, 4, 5, 6, 7, 8 } },
            new object[] { new[] { 0, 2, 3, 4, 5, 6, 7, 9 } }
        };

        [Theory]
        [MemberData(nameof(LegalCodeSets))]
        public void EveryoneHasADistinctMarkerAndPosition(int[] codes)
        {
            Assert.Equal(8, codes.Select(RelativityMacroData.Marker).Distinct().Count());
            Assert.Equal(8, codes.Select(code => RelativityMacroData.Dir8[code]).Distinct().Count());
        }

        [Theory]
        [InlineData(0, (int)MarkerType.Attack3, 4, "正下")]
        [InlineData(1, (int)MarkerType.Attack3, 4, "正下")]
        [InlineData(2, (int)MarkerType.Stop1, 2, "左中")]
        [InlineData(3, (int)MarkerType.Bind1, 3, "左下")]
        [InlineData(4, (int)MarkerType.Bind2, 5, "右下")]
        [InlineData(5, (int)MarkerType.Attack1, 1, "左上")]
        [InlineData(6, (int)MarkerType.Attack2, 7, "右上")]
        [InlineData(7, (int)MarkerType.Stop2, 6, "右中")]
        [InlineData(8, (int)MarkerType.Bind3, 0, "正上")]
        [InlineData(9, (int)MarkerType.Bind3, 0, "正上")]
        public void MarkerMatchesTheGrid(int code, int marker, int dir8, string position)
        {
            // MarkerType 是內部型別，公開的測試方法參數用 int。
            Assert.Equal((MarkerType)marker, RelativityMacroData.Marker(code));
            Assert.Equal(dir8, RelativityMacroData.Dir8[code]);
            Assert.Equal(position, RelativityMacroData.PositionName(code));
        }

        [Fact]
        public void NumberOneIsLeftAndNumberTwoIsRight()
        {
            // 面向頂點時左邊是 dir8 1～3（西側），右邊是 5～7（東側）。
            foreach (var code in Enumerable.Range(0, 10))
            {
                var marker = RelativityMacroData.Marker(code);
                var dir8 = RelativityMacroData.Dir8[code];
                if (marker == MarkerType.Attack1 || marker == MarkerType.Bind1 || marker == MarkerType.Stop1)
                    Assert.InRange(dir8, 1, 3);
                if (marker == MarkerType.Attack2 || marker == MarkerType.Bind2 || marker == MarkerType.Stop2)
                    Assert.InRange(dir8, 5, 7);
            }
        }

        [Theory]
        [MemberData(nameof(LegalCodeSets))]
        public void PressOrderOnlySwapsTheSameDebuffPairs(int[] codes)
        {
            var seen = new HashSet<string>();
            for (var seed = 0; seed < 50; seed++)
            {
                var assigned = (int[])codes.Clone();
                RelativityMacroData.AssignByPressOrder(assigned, new Random(seed));

                // 每組仍是同一批點名，只有 3／4、5／6 可能互換。
                for (var slot = 0; slot < 8; slot++)
                {
                    if (codes[slot] == 3 || codes[slot] == 4)
                        Assert.Contains(assigned[slot], new[] { 3, 4 });
                    else if (codes[slot] == 5 || codes[slot] == 6)
                        Assert.Contains(assigned[slot], new[] { 5, 6 });
                    else
                        Assert.Equal(codes[slot], assigned[slot]);
                }
                Assert.Single(assigned, 3);
                Assert.Single(assigned, 4);
                Assert.Single(assigned, 5);
                Assert.Single(assigned, 6);
                seen.Add(string.Join(",", assigned));
            }

            // 兩組各兩種先後，50 場裡四種組合都要出現。
            Assert.Equal(4, seen.Count);
        }

        [Fact]
        public void PressOrderRejectsBrokenAssignments()
        {
            Assert.Throws<InvalidOperationException>(() =>
                RelativityMacroData.AssignByPressOrder(new[] { 0, 2, 3, 3, 3, 6, 7, 9 }, new Random(0)));
        }
    }
}
