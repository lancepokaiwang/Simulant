using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class PositionalActionsTests
    {
        // AttackSide 是 internal，公開的理論參數用 int 傳再轉型。
        [Theory] // 〔遊戲資料〕繁中服 ActionTransient，2026-12-23
        [InlineData(56, (int)AttackSide.Flank)]
        [InlineData(66, (int)AttackSide.Rear)]
        [InlineData(3554, (int)AttackSide.Flank)]
        [InlineData(88, (int)AttackSide.Rear)]
        [InlineData(3556, (int)AttackSide.Rear)]
        [InlineData(2255, (int)AttackSide.Rear)]
        [InlineData(3563, (int)AttackSide.Flank)]
        [InlineData(7481, (int)AttackSide.Rear)]
        [InlineData(7482, (int)AttackSide.Flank)]
        [InlineData(24382, (int)AttackSide.Flank)]
        [InlineData(24383, (int)AttackSide.Rear)]
        [InlineData(34610, (int)AttackSide.Flank)]
        [InlineData(34612, (int)AttackSide.Rear)]
        [InlineData(75, (int)AttackSide.None)]
        [InlineData(0, (int)AttackSide.None)]
        public void Side_table(uint id, int side) => Assert.Equal((AttackSide)side, PositionalActions.SideOf(id));

        [Theory]
        [InlineData(10, 7.4, 13, false, true)]
        [InlineData(10, 7.6, 13, false, false)]   // 才離開 2.4 秒
        [InlineData(10, 7.5, 13, false, false)]   // 剛好 2.5 秒不算
        [InlineData(10, 7.0, 12.5, false, false)] // 剛好再待 2.5 秒不算
        [InlineData(10, 7.0, 12.6, false, true)]
        [InlineData(10, 7.0, 12.4, false, false)] // 只再待 2.4 秒
        [InlineData(10, 5.0, 20, true, false)]    // 正在跑回去
        [InlineData(10, double.PositiveInfinity, 20, false, false)] // 在近戰範圍內
        public void Distant_rule(double now, double since, double stay, bool returning, bool expected)
            => Assert.Equal(expected, PositionalActions.UseDistant(now, since, stay, returning));

        // 走位的目的地就在近戰範圍內時，等於馬上要回到範圍，不能放遠程攻擊
        [Fact]
        public void Stay_outside_ends_now_without_a_plan_or_when_heading_into_range()
        {
            Assert.Equal(10, PositionalActions.StayOutsideUntil(10, null, 0));
            Assert.Equal(10, PositionalActions.StayOutsideUntil(10, 30, 3));
            Assert.Equal(30, PositionalActions.StayOutsideUntil(10, 30, 3.1));
        }
    }
}
