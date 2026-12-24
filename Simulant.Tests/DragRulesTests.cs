using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class DragRulesTests
    {
        [Theory]
        [InlineData(0, false, false, true)]
        [InlineData(0, false, true, true)]
        [InlineData(1, true, true, true)]
        [InlineData(5, false, false, true)]  // 練習者不是坦克但拿了一仇，照舊拉得動
        [InlineData(5, true, true, true)]
        public void Practitioner_always_pulls(int self, bool npcWindow, bool uptime, bool expected)
            => Assert.Equal(expected, DragRules.MayPull(self, self, false, npcWindow, uptime));

        [Theory]
        [InlineData(0, true, true, true)]
        [InlineData(1, true, true, true)]
        [InlineData(2, true, true, false)]   // 坦克以外的位子
        [InlineData(7, true, true, false)]
        [InlineData(-1, true, true, false)]  // 一仇不在小隊裡
        [InlineData(0, false, true, false)]  // 只有練習者拉得動的空檔
        [InlineData(0, true, false, false)]  // 改版前錄的重播
        public void Simulated_tanks_pull_only_in_their_windows(int slot, bool npcWindow, bool uptime, bool expected)
            => Assert.Equal(expected, DragRules.MayPull(slot, 3, false, npcWindow, uptime));

        // 示範模式：練習者的位子是替身，照模擬隊員處理
        [Theory]
        [InlineData(0, false, false)]
        [InlineData(0, true, true)]
        [InlineData(5, true, false)]
        public void Demo_seat_counts_as_simulated(int self, bool npcWindow, bool expected)
            => Assert.Equal(expected, DragRules.MayPull(self, self, true, npcWindow, true));

        [Fact]
        public void Nobody_pulls_without_a_slot() => Assert.False(DragRules.MayPull(-1, -1, false, false, true));
    }
}
