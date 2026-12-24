using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>NPC 坦克會拖動首領的時段（場數見設計文件與 NpcPulls 的註解）。</summary>
    public class NpcPullWindowTests
    {
        [Fact]
        public void Only_three_windows_let_npcs_pull()
        {
            Assert.Equal(new[] { 152.23, 161.53 }, P3Schedule.MovableWindows.Select(w => w.Start).Where(P3Schedule.NpcPulls));
            Assert.Equal(new[] { 22.79 }, P4Schedule.ShivaMovableWindows.Select(w => w.Start).Where(P4Schedule.NpcPulls));
        }

        /// <summary>空閒的坦克要在時段開始前就位，並停留到時段結束；啟示段的集合（到 P3-2 的 49.1 秒）要先結束。</summary>
        [Fact]
        public void Idle_tank_is_in_place_for_the_whole_last_window()
        {
            var window = P3Schedule.MovableWindows.Last();
            Assert.True(P3Schedule.LastDragMoveAt >= P3Schedule.ApocalypseAt + 49.1 - 1e-6);
            Assert.InRange(P3Schedule.LastDragArriveBy, P3Schedule.LastDragMoveAt + 2, window.Start);
        }
    }
}
