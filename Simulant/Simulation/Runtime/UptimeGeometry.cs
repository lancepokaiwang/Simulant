using System;
using System.Collections.Generic;
using System.Numerics;
using Simulant.Utils;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）：模擬隊員在空檔的站位幾何。只算座標，不讀遊戲記憶體。

    /// <summary>近戰技能要求的身位；<see cref="None"/> 表示只要不在正面即可。</summary>
    internal enum AttackSide { None, Flank, Rear }

    internal static class UptimeGeometry
    {
        internal const float FollowOffset = 2.5f;   // 同 BossStopOffset
        internal const float StandOffset = 2f;      // 碰撞圈外 2 米，小於 FollowOffset，首領不會被帶走
        internal const double DragDeadZone = 1;     // 〔自訂〕

        private const double HalfPi = Math.PI / 2;

        /// <summary>首領正北（y 較小）的坦克站位。</summary>
        internal static Vector2 North(Vector2 boss, float hitbox)
            => new Vector2(boss.X, boss.Y - (hitbox + StandOffset));

        /// <summary>
        /// 近戰站位。<paramref name="left"/>：站在首領自己的左手邊（面向＋90 度那一側）。
        /// None 為 ±135 度，Flank ±120 度，Rear ±150 度。〔自訂〕
        /// </summary>
        internal static Vector2 Melee(Vector2 boss, double bossHeading, float hitbox, bool left, AttackSide side)
        {
            var degrees = side == AttackSide.Flank ? 120 : side == AttackSide.Rear ? 150 : 135;
            var offset = degrees * Math.PI / 180;
            return boss + Maths.Polar(hitbox + StandOffset, bossHeading + (left ? offset : -offset));
        }

        /// <summary>該點是否符合身位；None 只要不在正面 90 度就算對。</summary>
        internal static bool InSide(Vector2 point, Vector2 boss, double bossHeading, AttackSide side)
        {
            var quadrant = Quadrant(point, boss, bossHeading);
            switch (side)
            {
                case AttackSide.Flank: return quadrant == 1 || quadrant == 3;
                case AttackSide.Rear: return quadrant == 2;
                default: return quadrant != 0;
            }
        }

        /// <summary>首領正面 90 度。</summary>
        internal static bool InFront(Vector2 point, Vector2 boss, double bossHeading)
            => Quadrant(point, boss, bossHeading) == 0;

        internal static bool IsLeft(Vector2 point, Vector2 boss, double bossHeading)
            => RelativeAngle(point, boss, bossHeading) > 0;

        /// <summary>
        /// 坦克把首領拉回場中要站的位置：在「首領→場中」延長線上、過場中 hitbox＋FollowOffset。
        /// 首領離場中 <see cref="DragDeadZone"/> 以內傳回 false。
        /// </summary>
        internal static bool TryDragSpot(Vector2 boss, Vector2 center, float hitbox, out Vector2 tank)
        {
            var toCenter = center - boss;
            var distance = toCenter.Length();
            if (distance <= DragDeadZone)
            {
                tank = default(Vector2);
                return false;
            }
            tank = center + toCenter / distance * (hitbox + FollowOffset);
            return true;
        }

        /// <summary>
        /// 從 <paramref name="from"/> 繞首領到 <paramref name="to"/>，不穿過正面 90 度；
        /// 直線不經過正面時傳回只有 to 的一點。起點或終點本身在正面時，只有離開或抵達的那一段會在正面。
        /// </summary>
        internal static IReadOnlyList<Vector2> RouteAround(Vector2 from, Vector2 to, Vector2 boss, double bossHeading, float hitbox)
        {
            var start = RelativeAngle(from, boss, bossHeading);
            var end = RelativeAngle(to, boss, bossHeading);
            var side = start != 0 ? Math.Sign(start) : (end < 0 ? -1 : 1);
            // 兩點分在左右兩側且夾角（經正面）不超過 180 度時，直線會切過正面或穿過首領中心
            var crossesFront = side * end < 0 && Math.Abs(start) + Math.Abs(end) < Math.PI + 0.01;
            if (!crossesFront)
                return new[] { to };

            var radius = hitbox + StandOffset;
            Vector2 At(double relative) => boss + Maths.Polar(radius, bossHeading + relative);

            var route = new List<Vector2>(4);
            if (Math.Abs(start) < HalfPi)
                route.Add(At(side * HalfPi));
            route.Add(At(Math.PI));
            if (Math.Abs(end) < HalfPi)
                route.Add(At(-side * HalfPi));
            route.Add(to);
            return route;
        }

        /// <summary>相對首領面向的角度，正值在首領左手邊。</summary>
        private static double RelativeAngle(Vector2 point, Vector2 boss, double bossHeading)
            => bossHeading.RelAngleTo(boss.HeadingTo(point));

        /// <summary>0 正面、2 背面、1 與 3 側面；界線與 PlayerActionRules.GetPositional 相同。</summary>
        private static int Quadrant(Vector2 point, Vector2 boss, double bossHeading)
            => boss.HeadingTo(point).ToRelativeHeading(bossHeading).RadToDir4();
    }

    /// <summary>身位換位的防抖：首領不停轉向時不連續小碎步。</summary>
    internal struct SideDebounce
    {
        private const double Delay = 1;   // 〔自訂〕秒
        private double? _outSince;

        /// <summary>連續不在位滿 1 秒才傳回 true；回到位置就重新計時。</summary>
        internal bool ShouldMove(bool inPlace, double now)
        {
            if (inPlace)
            {
                _outSince = null;
                return false;
            }
            if (_outSince == null)
                _outSince = now;
            return now - _outSince.Value >= Delay;
        }
    }
}
