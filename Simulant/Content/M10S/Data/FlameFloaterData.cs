using System;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：浪頂熾火（四連衝）的幾何與站位。火紅先跳到場邊，再依麻將順序朝四個人各衝一次，
    /// 每次衝到那個人的位置，下一次從那裡出發。
    /// 站位取自〔攻略〕MMW 影片的俯視圖（標點離中心 13 換算），四場〔FF Logs〕裡有兩場的落點相同。
    /// </summary>
    internal static class FlameFloaterData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float HalfArena = 20;
        // 〔BossMod〕矩形長 60、寬 8；連線超過約 13.5 才變成安全。
        internal const float Length = 60, HalfWidth = 4, SafeTether = 13.5f;

        /// <summary>
        /// 火紅可能跳到的場邊，以「首領在北」為 0，每 90 度一格順時針。〔FF Logs〕四場看到北兩次、西兩次；
        /// 沒看到的東與南不抽。
        /// </summary>
        internal static readonly int[] ObservedSides = { 0, 3 };

        private static readonly Vector2 BossNorth = new Vector2(100, 80);
        // 面向王：1 在左邊角落、2 在王腳下、3 貼著第一條火帶、4 在中軸貼著火帶。
        private static readonly Vector2[] BaitNorth =
        {
            new Vector2(80.6f, 80.8f), new Vector2(100.7f, 80.6f), new Vector2(80.6f, 85.8f), new Vector2(100, 86.2f)
        };
        // 還沒輪到或已經引導完的位置：火帶內側〔自訂〕，走到引導位置都在 2 秒內。
        private static readonly Vector2[] WaitNorth =
        {
            new Vector2(83, 93.5f), new Vector2(99, 92.5f), new Vector2(83, 96), new Vector2(101.5f, 95)
        };

        internal static Vector2 Rotate(Vector2 northPosition, int side)
        {
            var offset = northPosition - Center;
            for (var i = 0; i < side; i++)
                offset = new Vector2(-offset.Y, offset.X);
            return Center + offset;
        }

        internal static Vector2 Boss(int side) => Rotate(BossNorth, side);
        internal static Vector2 Bait(int order, int side) => Rotate(BaitNorth[order], side);
        internal static Vector2 Wait(int order, int side) => Rotate(WaitNorth[order], side);
        /// <summary>第 order 次衝刺的起點。</summary>
        internal static Vector2 DashFrom(int order, int side) => order == 0 ? Boss(side) : Bait(order - 1, side);

        /// <summary>這個位置會不會被第 order 次衝刺打到。</summary>
        internal static bool Hits(Vector2 position, Vector2 from, Vector2 target, float margin = 0)
        {
            var direction = Vector2.Normalize(target - from);
            var offset = position - from;
            var along = Vector2.Dot(offset, direction);
            var side = Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
            return along >= -margin && along <= Length + margin && side <= HalfWidth + margin;
        }

        /// <summary>這個位置在不在衝刺留下的火帶上。火帶從起點到落點。</summary>
        internal static bool OnFire(Vector2 position, Vector2 from, Vector2 target)
        {
            var direction = Vector2.Normalize(target - from);
            var offset = position - from;
            var along = Vector2.Dot(offset, direction);
            return along >= 0 && along <= Vector2.Distance(from, target) && Math.Abs(offset.X * direction.Y - offset.Y * direction.X) <= HalfWidth;
        }
    }
}
