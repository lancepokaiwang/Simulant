using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：火蛇／水蛇奪浪的站位。座標以「浪尖轉體在北、大浪從南來」為準，相反時南北鏡像。
    /// 打法與各職能的位置照〔攻略〕MMW：火組在東側（B）貼邊放第一輪火圈，火坦把火紅拉到西側角落；
    /// 座標由攻略影片的俯視圖換算（標點離中心 13），圖上沒有的（浪從側邊衝時的位置、最後的安全區）是〔自訂〕。
    /// 各組的索引（rank）：0 坦克、1 補師、2 近戰、3 遠程。
    /// </summary>
    internal static class SnakingData
    {
        internal const float SteamRadius = 9, JumpRadius = 6, FireRadius = 5;
        internal const double DiveDegrees = 120;

        internal static Vector2 Flip(Vector2 position, bool diveNorth) => diveNorth ? position : new Vector2(position.X, 200 - position.Y);

        internal static readonly Vector2 DiveOrigin = new Vector2(100, 80);
        internal static readonly Vector2 RedEast = new Vector2(110, 100);
        /// <summary>第一輪旋水時深藍在西側場邊；南北各出現過〔FF Logs〕。</summary>
        internal static Vector2 SpinOrigin(bool north) => new Vector2(80, north ? 90 : 110);

        /// <summary>由北到南：遠程、近戰、坦克、補師〔攻略〕MMW。</summary>
        internal static readonly Vector2[] FirstFire = { new Vector2(119, 103), new Vector2(119, 109), new Vector2(119, 97), new Vector2(119, 91) };
        // 由北到南的順序，和上面相同。
        private static readonly int[] FireOrder = { 2, 3, 1, 0 };

        // 深藍貼著西側場邊。坦克一個人在靠場中的那一側，近戰、遠程、補師往外側的角落緊排，中間空出來給第二下躲〔攻略〕MMW。
        // 角度以深藍偏北為準（0 是南、90 是東），偏南時上下鏡像。
        private static readonly double[] SpinHeadings = { 8, 122, 172, 147 };
        private const double SpinGap = 65;
        private static Vector2 AroundBlue(Vector2 blue, double heading, float distance)
            => blue + WaveData.Direction((blue.Y < 100 ? heading : 180 - heading) * Math.PI / 180) * distance;
        internal static Vector2 SpinSpot(Vector2 blue, int rank) => AroundBlue(blue, SpinHeadings[rank], 6);
        internal static Vector2 SpinDodge(Vector2 blue) => AroundBlue(blue, SpinGap, 5);

        /// <summary>火組離開第一輪火圈後等旋水第二下的位置：深藍正東方偏場中，兩種旋水都打不到。</summary>
        internal static Vector2 FireBetweenSpins(bool north, int rank) => new Vector2(112, (north ? 95 : 102) + FireOrder[rank]);

        /// <summary>第二輪火圈的位置，也是躲浪尖轉體的位置。由西到東：坦克、近戰、補師、遠程〔攻略〕MMW。</summary>
        internal static readonly Vector2[] SecondFire = { new Vector2(81, 81), new Vector2(106.6f, 81), new Vector2(87, 81), new Vector2(113, 81) };
        internal static readonly Vector2 WaterWait = new Vector2(82, 87);
        private static readonly Vector2[] AerialSpread = { new Vector2(81, 87), new Vector2(81, 96.5f), new Vector2(87, 87), new Vector2(87, 96.5f) };
        // 分攤站在數字點上〔攻略〕MMW。
        private static readonly Vector2 AerialStack = new Vector2(87, 88.5f);
        internal static Vector2 Aerial(int rank, bool spread) => spread ? AerialSpread[rank] : AerialStack;

        /// <summary>放完第二輪火圈先退出來。東邊兩人要等第一輪火圈的蒸氣爆發結束才能往東走。</summary>
        internal static readonly Vector2[] LeaveSecondFire = { new Vector2(81, 88), new Vector2(106.6f, 88), new Vector2(87, 88), new Vector2(109.6f, 88) };
        /// <summary>騰火踏浪的等待位置：坦克貼邊對齊數字、近戰踩 1（或 4）、補師踩 2（或 3）、遠程踩 B，依序跳坦克、遠程、近戰、補師。
        /// 水組的坦克、遠程、近戰和火組同職能的人疊在一起分攤，水補在 D 點旁，火補自己承受〔攻略〕MMW。</summary>
        internal static readonly Vector2[] JumpWait = { new Vector2(80.8f, 87), new Vector2(112.5f, 87.5f), new Vector2(87.7f, 87), new Vector2(113, 100) };
        internal static readonly int[] JumpOrder = { 0, 3, 2, 1 };
        internal static readonly Vector2[] JumpSafe = { new Vector2(91.2f, 95), new Vector2(97, 95), new Vector2(92.5f, 92.5f), new Vector2(94.5f, 95.1f) };
        internal static readonly Vector2 WaterDuringJumps = new Vector2(88, 96.5f);

        // ── 乘浪：水坦以外的人開防擊退，一開始就站在分散或分攤的位置；水坦被推過去，擊退前往南 10 公尺〔攻略〕MMW ──
        /// <summary>火組（火補除外）在火紅腳下。</summary>
        internal static Vector2 FireLand(int lane) => lane == 0 ? new Vector2(91.3f, 103.3f) : new Vector2(105, 103.3f);
        /// <summary>火補吃完最後一跳，留在東側等深藍衝過去〔攻略〕MMW。</summary>
        internal static readonly Vector2 HealerWait = new Vector2(108.6f, 92.6f);
        /// <summary>深藍衝過去之後，火補先靠近引導火浪回切的位置，離開水組的分散範圍〔自訂〕。</summary>
        internal static Vector2 HealerApproach(int lane) => lane == 0 ? new Vector2(96.5f, 94) : HealerWait;
        /// <summary>
        /// 水組的位置。分攤時和火組一起在火紅腳下。分散時以深藍衝鋒的方向為前：坦克左前、近戰右前、補師左後、遠程右後〔攻略〕MMW；
        /// 往南衝時整個場地上下鏡像，左右要再換回來。
        /// </summary>
        internal static Vector2 WaterLand(int rank, int lane, bool spread, bool diveNorth)
        {
            if (spread && !diveNorth)
                rank = new[] { 2, 3, 0, 1 }[rank];
            if (!spread)
                return FireLand(lane);
            return lane == 0
                ? new[] { new Vector2(81.4f, 97), new Vector2(81.4f, 112), new Vector2(90.4f, 97.1f), new Vector2(90.4f, 111.8f) }[rank]
                : new[] { new Vector2(95, 97), new Vector2(95, 112), new Vector2(104.4f, 97.1f), new Vector2(104.4f, 111.8f) }[rank];
        }

        // ── 火浪回切與深海衝擊 ──
        internal static Vector2 RedStop(int lane) => lane == 0 ? new Vector2(88, 104) : new Vector2(104, 104);
        /// <summary>
        /// 火補一個人站到衝鋒正前方、火紅的圈外，當最遠的火組引導火浪回切；其他人進火紅腳下。沒有火的縫因此在衝鋒的反方向〔攻略〕MMW。
        /// </summary>
        internal static Vector2 CutbackBait(int lane) => RedStop(lane) + new Vector2(0, -7);
        internal static Vector2 UnderRed(int lane) => RedStop(lane) + new Vector2(0, -0.8f);
        internal static Vector2 Channel(int lane, float distance) => RedStop(lane) + new Vector2(0, distance);

        internal static bool InDive(Vector2 position) => WaveData.InCone(position, DiveOrigin, 0, DiveDegrees);

        /// <summary>
        /// 把拿到同一種狀態的人排成坦克、補師、近戰、遠程。組成不是一坦一補兩輸出時，多出來的人補到空位。
        /// </summary>
        internal static int[] Arrange(IEnumerable<int> slots)
        {
            var rest = slots.OrderBy(slot => slot).ToList();
            var result = new[] { -1, -1, -1, -1 };
            for (var rank = 0; rank < 4; rank++)
            {
                var index = rest.FindIndex(slot => slot / 2 == rank);
                if (index < 0)
                    continue;
                result[rank] = rest[index];
                rest.RemoveAt(index);
            }
            for (var rank = 0; rank < 4 && rest.Count > 0; rank++)
                if (result[rank] < 0)
                {
                    result[rank] = rest[0];
                    rest.RemoveAt(0);
                }
            return result;
        }
    }
}
