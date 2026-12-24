using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Utils;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）：模擬隊員在空檔的站位幾何。只算座標，不讀遊戲記憶體。

    /// <summary>近戰技能要求的身位；<see cref="None"/> 表示只要不在正面即可。</summary>
    internal enum AttackSide { None, Flank, Rear }

    /// <summary>
    /// 拿一仇的坦克下一步：不動、走到正北、先走最近的路回到首領旁（首領正追著他跑時，這樣首領被帶走的距離最短）。
    /// </summary>
    internal enum TankStep { Stay, GoNorth, Approach }

    internal static class UptimeGeometry
    {
        internal const float FollowOffset = 2.5f;   // 同 BossStopOffset
        internal const float StandOffset = 2f;      // 〔自訂〕碰撞圈外 2 米，小於 FollowOffset，首領不會被帶走
        internal const double DragDeadZone = 1;     // 〔自訂〕

        internal const float MeleeReach = 3;        // 碰撞圈外 3 米內不必回近戰，同 UpdateMeleeReturn
        internal const float NorthTolerance = 0.5f; // 〔自訂〕
        internal const float RangedFrontReach = 8;  // 〔自訂〕遠程、補師在碰撞圈外這個距離內才避開正面
        internal const float RangedSpacing = 2;     // 〔自訂〕
        internal const float DefaultArenaRadius = 19;   // 〔自訂〕沒有設定走動範圍的場地：中心 (100, 100)、半徑約 20 米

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

        internal static bool InReach(Vector2 point, Vector2 boss, float hitbox)
            => Vector2.Distance(point, boss) <= hitbox + MeleeReach;

        /// <param name="chases">首領現在會追這位坦克（跟隨並移動，而且沒有被拉動篩選擋下）。</param>
        internal static TankStep NextTankStep(Vector2 tank, Vector2 boss, float hitbox, bool chases, bool bossMoving)
        {
            if (Vector2.Distance(tank, North(boss, hitbox)) <= NorthTolerance)
                return TankStep.Stay;
            if (InReach(tank, boss, hitbox))
                return bossMoving ? TankStep.Stay : TankStep.GoNorth;
            return chases ? TankStep.Approach : TankStep.GoNorth;
        }

        /// <summary>
        /// 坦克沿首領外圍走較短的一側到 <paramref name="to"/>。首領一直面向他，沒有「正面」可以避開，
        /// 所以不用 <see cref="RouteAround"/>；沿圈走才不會從首領身上穿過去，也不會離開追擊距離。
        /// </summary>
        internal static IReadOnlyList<Vector2> OrbitRoute(Vector2 from, Vector2 to, Vector2 boss, float hitbox)
        {
            var start = boss.HeadingTo(from);
            var turn = start.RelAngleTo(boss.HeadingTo(to));
            var route = new List<Vector2>(4);
            if (Math.Abs(turn) > HalfPi)
            {
                var steps = (int)Math.Ceiling(Math.Abs(turn) / (Math.PI / 3));
                for (var i = 1; i < steps; i++)
                    route.Add(boss + Maths.Polar(hitbox + StandOffset, start + turn * i / steps));
            }
            route.Add(to);
            return route;
        }

        /// <summary>
        /// 近戰站首領的左邊或右邊。<paramref name="order"/>：這位在活著的模擬近戰 DPS 裡排第幾（坦克傳 -1）；
        /// 練習者是近戰 DPS 時站他的另一側，兩名近戰一左一右，其他情況選離自己近的一側。
        /// </summary>
        internal static bool StandsLeft(Vector2 self, Vector2 boss, double bossHeading, int order, int count, Vector2? practitioner)
        {
            if (order < 0)
                return IsLeft(self, boss, bossHeading);
            if (practitioner.HasValue)
                return !IsLeft(practitioner.Value, boss, bossHeading);
            return count >= 2 && order < 2 ? order == 0 : IsLeft(self, boss, bossHeading);
        }

        /// <summary>遠程、補師站在首領近處的正面。</summary>
        internal static bool CrowdsFront(Vector2 point, Vector2 boss, double bossHeading, float hitbox)
            => Vector2.Distance(point, boss) <= hitbox + RangedFrontReach && InFront(point, boss, bossHeading);

        /// <summary>
        /// 遠程、補師離開正面：同距離、較近那一側的 60 度方向；離其他人不到 2 米或不能站時，每次再往後 15 度，到 120 度為止，再試另一側。
        /// 都不行時傳回 false。
        /// </summary>
        internal static bool TryLeaveFront(Vector2 self, Vector2 boss, double bossHeading, IReadOnlyList<Vector2> others,
            Func<Vector2, bool> allowed, out Vector2 spot)
        {
            var distance = Vector2.Distance(self, boss);
            var near = IsLeft(self, boss, bossHeading) ? 1 : -1;
            foreach (var side in new[] { near, -near })
                for (var degrees = 60; degrees <= 120; degrees += 15)
                {
                    var point = boss + Maths.Polar(distance, bossHeading + side * degrees * Math.PI / 180);
                    if (!allowed(point) || others.Any(other => Vector2.Distance(other, point) < RangedSpacing))
                        continue;
                    spot = point;
                    return true;
                }
            spot = self;
            return false;
        }

        /// <summary>
        /// 副本沒有設定走動範圍時的保底：不從場內走到場外（首領靠近或超出場邊時，牠的正北、背後可能在場外）。
        /// 自己不在這個範圍內時（場地中心不是 (100, 100)）不限制。
        /// </summary>
        internal static bool InDefaultArena(Vector2 point, Vector2 self)
        {
            var center = new Vector2(100, 100);
            return Vector2.Distance(point, center) <= DefaultArenaRadius || Vector2.Distance(self, center) > DefaultArenaRadius;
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
        private AttackSide _side;

        /// <summary>同 <see cref="ShouldMove(bool, double)"/>，但下一招要的身位換了的那一刻不等待：不在位就立刻換。</summary>
        internal bool ShouldMove(bool inPlace, AttackSide side, double now)
        {
            var changed = side != _side;
            _side = side;
            if (!changed)
                return ShouldMove(inPlace, now);
            Reset();
            return !inPlace;
        }

        /// <summary>開始走動時呼叫，走完後重新計時。</summary>
        internal void Reset() => _outSince = null;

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
