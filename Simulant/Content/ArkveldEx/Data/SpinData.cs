using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：迴旋鎖刃（半場）＋八散、甩尾突刺、鎖刃下揮（單分攤）。
    /// 編號與範圍〔BossMod〕，時間、左右與甩尾的方向〔FF Logs〕：甩尾打的是首領背後。
    /// </summary>
    internal static class SpinData
    {
        internal static uint Visual(bool left, bool late) => late ? left ? 45105u : 45106u : left ? 43915u : 43917u;
        internal static uint Half(bool left, bool late) => late ? left ? 45107u : 45108u : left ? 43916u : 43918u;
        internal static double BossHit(bool late) => late ? 4.98 : 5.97;
        internal static double HalfHit(bool late) => late ? 5.97 : 7.0;
        /// <summary>八散的標記比迴旋先出現。</summary>
        internal static double SpreadCast(bool late) => late ? -1.78 : -0.80;
        internal static double SpreadHit(bool late) => late ? 6.19 : 7.17;
        internal const float SpreadRadius = 6;
        /// <summary>半場範圍判定前約 1.2 秒才亮，之前只能看首領的動作〔實戰影片量測，誤差 0.2 秒〕。</summary>
        internal const double OmenLead = 1.2;

        /// <summary>跳回場中後的面向：0～7 是北起順時針的八方〔FF Logs〕。</summary>
        internal static double Facing(int site) => ArkveldArena.HeadingOf(ArkveldArena.Center, ArkveldArena.Edge(site));

        internal static double HalfHeading(double heading, bool left) => heading + (left ? Math.PI / 2 : -Math.PI / 2);
        internal static Strike HalfStrike(Vector2 boss, double heading, bool left, bool late)
            => Strike.Fan("迴旋鎖刃", Half(left, late), 0, HalfHit(late), boss, HalfHeading(heading, left), 40, 180).Lit(OmenLead);

        // 安全半場裡的位置：離安全方向幾度（正的靠首領前方）、離首領多遠。MT 與 D1 貼近首領。
        private static readonly (float Degrees, float Distance)[] Fanned =
        {
            (42, 7), (-75, 16.5f), (15, 16.5f), (-15, 16.5f), (-42, 7), (75, 16.5f), (45, 16.5f), (-45, 16.5f)
        };

        internal static Vector2 Spread(double heading, bool left, int slot)
        {
            var (degrees, distance) = Fanned[slot];
            var safe = HalfHeading(heading, !left);
            var toFront = left ? 1 : -1;
            return ArkveldArena.Center + ArkveldArena.Toward(safe + toFront * degrees * Math.PI / 180, distance);
        }

        // ── 甩尾突刺 ──
        internal static uint TailVisual(bool late) => late ? 45109u : 43949u;
        internal static uint Tail(bool late) => late ? 44806u : 44805u;
        internal static double TailBossHit(bool late) => late ? 2.98 : 3.96;
        internal static double TailHit(bool late) => late ? 3.57 : 4.63;
        internal static Strike TailStrike(Vector2 boss, double heading, bool late)
            => Strike.Rect("甩尾突刺", Tail(late), 0.04, TailHit(late), boss, heading + Math.PI, 60, 6);

        private static readonly (float Degrees, float Distance)[] Front =
        {
            (0, 5), (35, 6), (-70, 9), (70, 9), (-55, 5), (60, 5), (-95, 11), (95, 11)
        };

        /// <summary>首領前方與兩側，離開正後方。</summary>
        internal static Vector2 AwayFromTail(Vector2 boss, double heading, int slot)
        {
            var (degrees, distance) = Front[slot];
            var spot = boss + ArkveldArena.Toward(heading + degrees * Math.PI / 180, distance);
            var offset = spot - ArkveldArena.Center;
            return offset.Length() > ArkveldArena.Radius - 2 ? ArkveldArena.Center + offset * ((ArkveldArena.Radius - 2) / offset.Length()) : spot;
        }

        // ── 鎖刃下揮 ──
        internal const double ChargeBoss = 5.97, ChargeJump = 6.28, ChargeHit = 8.42, AfterCast = 8.40, AfterHit = 13.32;
        internal const float ChargeRadius = 6, AfterRadius = 12;

        /// <summary>
        /// 轉場後分攤原地會追加半徑 12 的圓。圓還沒炸，下一次鎖刃敲打就開始讀條，首領會轉向 MT，
        /// 所以 MT 組站首領正前方、ST 組站正後方，看到先打哪一側再往旁邊走〔自訂〕。
        /// </summary>
        internal static Vector2 LeaveCircle(Vector2 landing, int slot)
        {
            var middle = landing - ArkveldArena.Center;
            var away = middle.Length() < 1 ? 0 : ArkveldArena.HeadingOf(landing, ArkveldArena.Center);
            // 離落點 14 公尺的一圈上，挑在場內、最靠近自己方位的點。
            var wanted = away + (slot % 2 == 0 ? 0 : Math.PI) + new[] { 0, 0.2, -0.2, 0.4 }[slot / 2];
            return Enumerable.Range(0, 72).Select(i => wanted + (i % 2 == 0 ? 1 : -1) * (i / 2) * Math.PI / 36)
                .Select(turn => landing + ArkveldArena.Toward(turn, 14)).First(spot => ArkveldArena.Contains(spot, 1.5f));
        }
    }
}
