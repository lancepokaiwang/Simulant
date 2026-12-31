using Simulant.Content.M10S.Data;
using Simulant.Content.M11S.Data;
using Simulant.Content.M9S.Data;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>登天鬥隨機分支選項用到的純計算。</summary>
    public class HeavyweightBranchTests
    {
        private static IEnumerable<int[]> Orders(int[] items)
            => items.Length == 1 ? new[] { items } : items.SelectMany(first => Orders(items.Where(item => item != first).ToArray()).Select(rest => new[] { first }.Concat(rest).ToArray()));

        [Fact]
        public void 固定星軌鏈第一輪之後_第二輪仍在內側兩條()
        {
            foreach (var rolled in Orders(new[] { 0, 1, 2, 3 }).Where(lines => lines[1] == 1 || lines[1] == 2))
                for (var first = 0; first < 4; first++)
                {
                    var lines = rolled.ToArray();
                    M11SBranches.StartWith(lines, first);
                    Assert.Equal(first, lines[0]);
                    Assert.Contains(lines[1], new[] { 1, 2 });
                    Assert.Equal(new[] { 0, 1, 2, 3 }, lines.OrderBy(line => line));
                    if (rolled[0] == first)
                        Assert.Equal(rolled, lines);
                }
        }

        [Fact]
        public void 連枷的四種選項_涵蓋全部六種圖形()
        {
            string Key(int pattern) => string.Join("|", FlailData.Build(pattern).Select(wave => $"{wave.Doornail}{wave.North}{wave.South}"));
            var offered = FlailData.Distinct.Select(Key).ToArray();
            Assert.Equal(4, offered.Distinct().Count());
            Assert.All(Enumerable.Range(0, FlailData.Patterns), pattern => Assert.Contains(Key(pattern), offered));
            Assert.Equal(4, FlailData.DistinctNames.Distinct().Count());
        }

        [Fact]
        public void 選項的名稱不重複()
        {
            Assert.Equal(3, InsaneAirData.FirstNames.Distinct().Count());
            Assert.Equal(6, InsaneAirData.SecondNames.Distinct().Count());
            Assert.Equal(8, Enumerable.Range(0, 8).Select(CellData.FirstSetName).Distinct().Count());
            Assert.Equal(6, M11SBranches.Orders.Select(order => string.Join("", order)).Distinct().Count());
            Assert.Equal(6, M11SBranches.Pairs.Select(pair => string.Join("", pair)).Distinct().Count());
        }
    }
}
