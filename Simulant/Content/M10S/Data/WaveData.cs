using System;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：乘浪、浪花飛濺／浪濤翻湧、旋水與深海衝擊的站位。
    /// 打法照〔攻略〕MMW：把浪當北，避開深藍那一道，MT 組偏左、ST 組偏右，分散時每組排成一直列；確切座標參考〔FF Logs〕隊員的位置排的〔自訂〕。
    /// </summary>
    internal static class WaveData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        // 〔BossMod〕那一道寬 15；擊退 10；分散半徑 5；分攤半徑 6、每組 4 人。擊退距離與〔FF Logs〕隊員的位移相同。
        internal const float LaneHalfWidth = 7.5f, Knockback = 10, SplashRadius = 5, SlabRadius = 6;
        /// <summary>深藍回場的位置〔FF Logs〕。</summary>
        internal static readonly Vector2 BlueReturn = new Vector2(100, 92.5f);

        internal static Vector2 Push(WaveDirection wave)
        {
            switch (wave)
            {
                case WaveDirection.East: return new Vector2(1, 0);
                case WaveDirection.West: return new Vector2(-1, 0);
                case WaveDirection.South: return new Vector2(0, 1);
                default: return new Vector2(0, -1);
            }
        }

        /// <summary>那一道往哪個方向偏。南北向的浪偏東西，東西向的浪偏南北。</summary>
        internal static Vector2 Across(WaveDirection wave) => wave <= WaveDirection.West ? new Vector2(0, 1) : new Vector2(1, 0);

        internal static Vector2 LaneCenter(WaveDirection wave, int lane) => Center + Across(wave) * lane;
        internal static bool InLane(Vector2 position, WaveDirection wave, int lane)
            => Math.Abs(Vector2.Dot(position - Center, Across(wave)) - lane) <= LaneHalfWidth;

        /// <summary>浪從這一側來。</summary>
        internal static Vector2 Source(WaveDirection wave) => Center - Push(wave) * 20;

        /// <summary>面向浪來的方向，由左到右的各欄（離中線多遠）。</summary>
        private static float[] Columns(int lane) => lane == 0 ? new[] { -13.5f, 13.5f } : new[] { 0f, -13.5f * Math.Sign(lane) };

        /// <summary>擊退前的站位；被推 10 公尺後就是分散或分攤的位置。</summary>
        internal static Vector2 Stand(int slot, WaveDirection wave, int lane, bool spread)
        {
            var push = Push(wave);
            var across = Across(wave);
            // 面向浪（-push）時的右手邊。
            var right = new Vector2(push.Y, -push.X);
            var columns = Columns(lane);
            Array.Sort(columns);
            if (Vector2.Dot(right, across) < 0)
                Array.Reverse(columns);
            var group = slot % 2; // MT 組偏左
            if (!spread)
                // 站在靠浪那一側的標點上（標點離中心 13），被推到中線附近分攤〔攻略〕MMW。
                return Center + across * columns[group] - push * 13;
            // 每組一直列，由浪往內是遠程、坦克、近戰、補師，間隔 6.3 公尺（浪花半徑 5）〔攻略〕。
            var order = new[] { 1, 3, 2, 0 }[slot / 2];
            return Center + across * columns[group] + push * (-18.9f + 6.3f * order);
        }

        // ── 旋水 ──
        // 〔BossMod〕第一下每人一道 30 度；雙重再打同樣的角度，反向打原角度正負 22.5 度各一道 15 度。
        internal const float SpinDegrees = 30, SpinStep = 22.5f, ReverseDegrees = 15;
        internal const float SpinDistance = 7;

        // 面向首領看的方向：MT 正面、ST 背面、H1 左、H2 右、D1 左後、D2 右後、D3 左前、D4 右前〔攻略〕。
        private static readonly int[] ClockSteps = { 0, 4, 6, 2, 5, 3, 7, 1 };

        /// <summary>以首領為中心的八方位置。heading 是首領的面向，turn 是再轉幾度。</summary>
        internal static Vector2 Clock(Vector2 boss, double heading, int slot, float distance = SpinDistance, double turn = 0)
            => boss + Direction(heading - (ClockSteps[slot] * 45 + turn) * Math.PI / 180) * distance;

        /// <summary>場地八方貼著場邊的位置：正方位在邊的中央、斜角在角落〔攻略〕MMW。turn 是再轉幾度，同樣貼著邊。</summary>
        internal static Vector2 EdgeClock(int slot, double turn = 0)
        {
            var direction = Direction(Math.PI - (ClockSteps[slot] * 45 + turn) * Math.PI / 180);
            return Center + direction * (18.3f / Math.Max(Math.Abs(direction.X), Math.Abs(direction.Y)));
        }

        internal static Vector2 Direction(double heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));

        internal static bool InCone(Vector2 position, Vector2 origin, double heading, double degrees)
        {
            var offset = position - origin;
            if (offset.LengthSquared() < 1e-4f)
                return true;
            var angle = Math.Atan2(offset.X, offset.Y) - heading;
            angle = Math.Abs(Math.IEEERemainder(angle, Math.PI * 2));
            return angle <= degrees / 2 * Math.PI / 180;
        }

        // ── 深海衝擊 ──
        internal const float ImpactRadius = 6, ImpactKnockback = 10;
    }
}
