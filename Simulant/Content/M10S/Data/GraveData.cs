using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：水牢（極限浪波拉線）與場地分割的站位。以「兩隻首領從南邊開始」為準，從北邊開始時南北鏡像。
    /// 打法照〔攻略〕MMW：水線走西側、火線在 A 點旁與首領起始的數字點之間來回，每次都穿過中央的水牢；〔FF Logs〕四場的首領起點與這個打法相符。
    /// </summary>
    internal static class GraveData
    {
        // 〔BossMod〕線寬 8、水牢半徑 4、連線要超過約 30。
        internal const float LineHalfWidth = 4, GraveRadius = 4, SafeTether = 30, TowerRadius = 6;
        internal static readonly Vector2 Center = new Vector2(100, 100);

        internal static Vector2 Flip(Vector2 position, bool startSouth) => startSouth ? position : new Vector2(position.X, 200 - position.Y);

        internal static readonly Vector2 RedStart = new Vector2(114.1f, 114.1f), BlueStart = new Vector2(85.9f, 114.1f);
        /// <summary>第 round 輪拉線的人站的位置，兩側輪流。</summary>
        internal static Vector2 RedLine(int round) => round % 2 == 0 ? new Vector2(95, 81.4f) : new Vector2(113.4f, 113.4f);
        internal static Vector2 BlueLine(int round) => round % 2 == 0 ? new Vector2(89.5f, 83.9f) : new Vector2(89.5f, 116.1f);
        /// <summary>沒有線的人：在兩隻首領起始位置的中間，也就是水牢前面〔攻略〕MMW。</summary>
        internal static Vector2 Others(int round) => round == 0 ? new Vector2(99, 110) : new Vector2(100.5f, 105.8f);

        internal static float DistanceToLine(Vector2 position, Vector2 from, Vector2 target)
        {
            var direction = Vector2.Normalize(target - from);
            var offset = position - from;
            return Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
        }
        internal static bool OnLine(Vector2 position, Vector2 from, Vector2 target)
            => Vector2.Dot(position - from, target - from) >= 0 && DistanceToLine(position, from, target) <= LineHalfWidth;
        internal static bool HitsGrave(Vector2 from, Vector2 target) => DistanceToLine(Center, from, target) <= LineHalfWidth + GraveRadius;

        // ── 場地分割 ──
        internal const float BandHalfWidth = 4;
        internal static Vector2 Mirror(Vector2 position, bool mirror) => mirror ? new Vector2(200 - position.X, position.Y) : position;

        /// <summary>空中旋火放在場邊兩角。rank：0 坦克、1 補師、2 近戰、3 遠程；坦克與遠程在北、補師與近戰在南〔攻略〕。以西半場為準。</summary>
        internal static readonly Vector2[] CornerFire = { new Vector2(81, 87), new Vector2(81, 119), new Vector2(81, 113), new Vector2(81, 81) };

        // 旋水：深藍在東側 (112,100) 時，西半是遠組、東半是近組。
        internal static readonly Vector2 BlueEast = new Vector2(112, 100);
        private static readonly Vector2[] FarSpin = { new Vector2(94.5f, 96.3f), new Vector2(94.5f, 119), new Vector2(94.5f, 103.7f), new Vector2(94.5f, 81) };
        private static readonly Vector2[] NearSpin = { new Vector2(116, 98), new Vector2(113, 105), new Vector2(116, 102), new Vector2(113, 95) };
        internal static Vector2 Spin(bool far, int rank) => (far ? FarSpin : NearSpin)[rank];

        /// <summary>
        /// 第二下要站的位置。雙重：兩組都鑽進坦克與遠程（近戰與補師）兩道扇形之間的縫；
        /// 反向：遠組坦克與近戰對齊中線，其他人不動〔攻略〕。
        /// </summary>
        internal static Vector2 SpinDodge(bool far, int rank, bool twice)
        {
            if (!twice)
                return far && (rank == 0 || rank == 2) ? new Vector2(94.5f, 100) : Spin(far, rank);
            var north = rank == 0 || rank == 3;
            if (far)
                return Between(FarSpin[north ? 0 : 2], FarSpin[north ? 3 : 1], 20.5f);
            return Between(NearSpin[north ? 0 : 2], NearSpin[north ? 3 : 1], 5);
        }

        private static Vector2 Between(Vector2 a, Vector2 b, float distance)
            => BlueEast + Vector2.Normalize(Vector2.Normalize(a - BlueEast) + Vector2.Normalize(b - BlueEast)) * distance;

        /// <summary>旋水掃過火圈與火帶會爆出圓 9 的蒸氣，先到這裡。西半場，北邊兩人與南邊兩人。</summary>
        internal static Vector2 AfterSpin(bool north) => new Vector2(90.8f, north ? 95.8f : 103.5f);
        /// <summary>兩人分攤異常旋繞巨火的位置，貼著南北場邊，西半場〔攻略〕MMW。</summary>
        internal static Vector2 Pair(bool north) => new Vector2(89.5f, north ? 83 : 117);

        /// <summary>乘浪與分攤的位置，西半場。衝中間那一道時站北邊，否則站中間；開防擊退，不會被推〔攻略〕MMW。</summary>
        internal static Vector2 WaveStand(int lane) => new Vector2(89.5f, lane == 0 ? 90.7f : 100);
        /// <summary>
        /// MT 擊退前的位置，西半場。防擊退冷卻 120 秒，MT 要留給 109 秒後的深海衝擊；四場紀錄接那一下的坦克這次都沒開〔FF Logs〕。
        /// </summary>
        internal static Vector2 WaveStart(int lane, bool pushEast) => new Vector2(pushEast ? 85 : 95, lane == 0 ? 90.7f : 100);
        /// <summary>分攤後躲蒸氣的位置，西半場。</summary>
        internal static readonly Vector2 AfterWave = new Vector2(89.5f, 100);

        /// <summary>扇形掃過中間火帶的位置（扇形中線和火帶的交點）。〔FF Logs〕蒸氣的圓心和這個算法相差 1 公尺內。</summary>
        internal static IEnumerable<Vector2> BandHits(Vector2 origin, IEnumerable<double> headings)
        {
            foreach (var heading in headings)
            {
                var direction = WaveData.Direction(heading);
                if (Math.Abs(direction.X) < 0.01f)
                    continue;
                var along = (100 - origin.X) / direction.X;
                var y = origin.Y + direction.Y * along;
                if (along > 0 && y >= 80 && y <= 120)
                    yield return new Vector2(100, y);
            }
        }
    }
}
