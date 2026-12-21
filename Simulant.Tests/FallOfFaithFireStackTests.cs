using Simulant.Simulation.Geometry;
using Simulant.Utils;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1 罪壤斷的火線四人分攤（扇形 60 米、90 度，判定只看角色中心點）。
    /// 站位取自使用者回報的外掛日誌（種子 908425887，第 2 道火線判定時站位）：
    /// 被連線的 MT 比拘束時鎖定的頂點往後偏 0.01 米，就被算成沒參與自己的分攤。
    /// </summary>
    public class FallOfFaithFireStackTests
    {
        private const int MT = 0, ST = 1, H1 = 2, H2 = 3, D1 = 4, D2 = 5, D3 = 6, D4 = 7;
        private static readonly ActionArea FireStack = ActionArea.Cone(60, 90);

        private static readonly Dictionary<int, Vector2> Logged = new Dictionary<int, Vector2>
        {
            [MT] = new Vector2(95.02f, 99.87f),
            [ST] = new Vector2(92.69f, 100.14f),
            [H1] = new Vector2(90.87f, 100.63f),
            [H2] = new Vector2(91.08f, 99.35f),
            [D1] = new Vector2(108.08f, 99.96f),
            [D2] = new Vector2(105.00f, 100.05f),
            [D3] = new Vector2(105.99f, 97.77f),
            [D4] = new Vector2(106.02f, 102.12f),
        };

        // 和 P13罪壤断.ResolveHit 相同：扇形從頂點朝離被連線者（MT）最近的人發射。
        private static int[] Hit(Vector2 origin)
        {
            var nearest = Logged.Where(pair => pair.Key != MT)
                .OrderBy(pair => Vector2.DistanceSquared(pair.Value, origin)).First().Value;
            var heading = (float)origin.HeadingTo(nearest);
            return Logged.Where(pair => FireStack.Contains(pair.Value, origin, heading))
                .Select(pair => pair.Key).OrderBy(slot => slot).ToArray();
        }

        [Fact]
        public void Locked_apex_slightly_ahead_of_the_target_drops_the_target()
        {
            // 舊做法：頂點是拘束時鎖定的位置，被連線者在它後方 0.01 米（日誌：中心 95.01、MT 95.02）。
            Assert.Equal(new[] { ST, H1, H2 }, Hit(new Vector2(95.01f, 99.87f)));
        }

        [Fact]
        public void Apex_at_the_target_position_always_includes_the_target()
        {
            // 新做法：頂點用被連線者在判定快照裡的位置。
            Assert.Equal(new[] { MT, ST, H1, H2 }, Hit(Logged[MT]));
        }
    }
}
