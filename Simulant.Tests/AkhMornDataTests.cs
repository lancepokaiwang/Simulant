using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P4 死亡輪迴（四連分攤）的兩種分組（繁中服分支新增）。
    /// 期望值取自使用者提供的攻略 PDF（ぬけまる P4，第 6 頁）：4＋4 是 MT、H1、D1、D3 一組；1＋7 是第一次 MT 單吃、第二次 ST 單吃。
    /// 隊員編號 MT 0、ST 1、H1 2、H2 3、D1 4、D2 5、D3 6、D4 7；側別 0＝希瓦（MT 接）、1＝暗之巫女（ST 接）。
    /// </summary>
    public class AkhMornDataTests
    {
        private static int[] Sides(bool oneSeven, int occurrence)
            => Enumerable.Range(0, 8).Select(slot => AkhMornData.Side(slot, oneSeven, occurrence)).ToArray();

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void Four_four_keeps_the_mt_group_with_shiva(int occurrence)
            => Assert.Equal(new[] { 0, 1, 0, 1, 0, 1, 0, 1 }, Sides(false, occurrence));

        [Fact]
        public void One_seven_first_time_mt_takes_shiva_alone()
            => Assert.Equal(new[] { 0, 1, 1, 1, 1, 1, 1, 1 }, Sides(true, 1));

        [Fact]
        public void One_seven_second_time_st_takes_the_oracle_alone()
            => Assert.Equal(new[] { 0, 1, 0, 0, 0, 0, 0, 0 }, Sides(true, 2));
    }
}
