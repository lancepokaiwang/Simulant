using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「大十字」的資料與站位（繁中服分支新增）。時間單位為秒，以大十字開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10，四場都有這一段）；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class GrandCrossData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 6.7f;
        /// <summary>全體傷害與月環結算。</summary>
        internal const double CastEffectAt = 6.97;
        /// <summary>場地外圈被破壞（副本控制器的指令與首領的模型狀態）。</summary>
        internal const double ArenaBreaksAt = 8.09;
        /// <summary>四個青之魂塊出現在場地外。</summary>
        internal const double OrbsAppearAt = 8.78;
        /// <summary>兩批黃圈開始讀條（各四個人腳下，讀條列顯示 2.7 秒），讀條開始 3 秒後結算。開頭兩批、結尾兩批。</summary>
        internal static readonly double[] PuddleCastAt = { 12.15, 14.17, 36.34, 38.35 };
        internal const float PuddleCastShown = 2.7f;
        internal const double PuddleDelay = 3.0;
        /// <summary>兩輪「分散＋踩塔」：點名與塔出現的時間、結算的時間。</summary>
        internal static readonly double[] RoundStartAt = { 16.18, 27.27 };
        internal static readonly double[] RoundAt = { 21.14, 32.23 };
        internal const float TowerCastShown = 4.7f;
        /// <summary>最後的十字：讀條 3.7 秒，結算。</summary>
        internal const double CrossCastAt = 37.10;
        internal const float CrossCastShown = 3.7f;
        internal const double CrossAt = 41.08;
        /// <summary>分散點名的標記。</summary>
        internal const uint SpreadMarker = 0x263;
        /// <summary>分散圈與塔附帶的魔法受傷加重秒數。〔自訂〕記錄檔沒有逐一核對，取和其他機制相同的短時間。</summary>
        internal const float VulnerabilityDuration = 1;

        // ── 場地 ──
        /// <summary>
        /// 破壞後剩下的圓形場地半徑。〔遊戲資料〕圓形表面模型的半徑為 9，月環技能表的範圍提示名稱是 gl_sircle_6009at（外徑 60、內徑 9），
        /// 記錄檔中這段期間所有人離場地中心都在 8.75 以內。
        /// </summary>
        internal const float ArenaRadius = 9;
        internal const float DonutOuterRadius = 60;
        /// <summary>副本控制器指令：場地破壞與復原。〔記錄檔〕指令 0x8000000D，破壞時依序送出參數 0、2，復原時依序送出 0、1。</summary>
        internal const uint ArenaCommand = 0x8000000D;
        internal static readonly uint[] BreakArguments = { 0, 2 };
        internal static readonly uint[] RestoreArguments = { 0, 1 };
        /// <summary>場地破壞時首領的模型狀態。〔記錄檔〕</summary>
        internal const uint BossModelState = 4;
        internal const uint RestoredBossModelState = 0;

        // TC Action 0xAE3C: type 10, effect range 60, inner radius 9.
        internal const string FloorOmen = "gl_sircle_6009at";
        internal static Vector3 FloorScale => new Vector3(60, 60, 1);

        internal static bool InArena(Vector2 position, float margin = 0) => Vector2.Distance(position, Center) <= ArenaRadius - margin;

        // ── 範圍 ──〔遊戲資料〕
        internal const float PuddleRadius = 3;
        internal const float SpreadRadius = 3;
        internal const float TowerRadius = 3;
        internal const float LaserLength = 100;
        internal const float LaserWidth = 4;
        /// <summary>塔離場地中心的距離。〔記錄檔〕斜點 (±3.89, ±3.89)、正點 (±5.5, 0)(0, ±5.5)，都是 5.5。</summary>
        internal const float TowerDistance = 5.5f;
        /// <summary>
        /// 最後的十字：離橫向或縱向的中線這麼近就算被打到。〔推論〕技能表的範圍是整個場地，攻略說離十字越遠傷害越低、要到斜點貼邊；
        /// 記錄檔中所有人離兩條中線都在 5 以上。這個數值不確定。
        /// </summary>
        internal const float CrossHalfWidth = 4;
        /// <summary>
        /// 最後的十字的兩個施法者。〔記錄檔〕讀條前被放到 &lt;100, 88&gt;（面向南）與 &lt;88, 100&gt;（面向東），在那裡對自己讀條 3.7 秒，
        /// 結算時八個人不論站哪裡都會被打到。〔使用者說明〕傷害隨距離衰減，所以要躲到角落。
        /// （2026-12-10 前誤用了記錄檔另一行的座標，把施法者放在場外 50 遠的地方，畫面上看不到動畫也聽不到音效。）
        /// </summary>
        internal static readonly Vector2[] CrossCasters = { new Vector2(100, 88), new Vector2(88, 100) };
        internal static readonly float[] CrossHeadings = { 0, (float)(Math.PI / 2) };
        /// <summary>判定用的長條起點：沿著場地中線、長 100 的長條。〔自訂〕離中線 CrossHalfWidth 以內視為站得太近。</summary>
        internal static readonly Vector2[] CrossBandOrigins = { new Vector2(100, 38), new Vector2(38, 100) };

        // ── 方位 ──
        // 角度一律以場地中心為原點、用度表示：0 為正東、90 為正南、180 為正西、-90 為正北；數值增加是順時針（從上方看）。
        internal static Vector2 At(double degrees, double distance)
        {
            var radians = degrees * Math.PI / 180;
            return Center + new Vector2((float)(Math.Cos(radians) * distance), (float)(Math.Sin(radians) * distance));
        }

        /// <summary>
        /// 每個小隊位置固定的方位。〔記錄檔〕坦克與治療在正點（MT 北、ST 東、H1 西、H2 南），DPS 在斜點（D1 西北、D2 東北、D3 西南、D4 東南）；
        /// 輪到自己那一組踩塔時站進塔裡，輪到分散時站在同一個方位靠外的位置。
        /// </summary>
        internal static readonly double[] HomeAngle = { -90, 0, 180, 90, -135, -45, 135, 45 };
        internal static bool IsSupport(int slot) => slot < 4;
        /// <summary>分散時離場地中心的距離。〔記錄檔〕實際站在 7.2 到 7.9。</summary>
        internal const float SpreadDistance = 7.6f;
        /// <summary>還不知道這一輪是踩塔還是分散時先站的距離。〔自訂〕</summary>
        internal const float NeutralDistance = 6.5f;
        /// <summary>最後躲十字時站的距離（斜點貼邊）。〔記錄檔〕實際站在 7.6 到 8.5。</summary>
        internal const float CornerDistance = 8.0f;
        /// <summary>最後躲十字時每個小隊位置去的斜點：DPS 去自己的，MT 西北、ST 東北、H1 西南、H2 東南。〔自訂〕</summary>
        internal static readonly double[] CornerAngle = { -135, -45, 135, 45, -135, -45, 135, 45 };

        /// <summary>
        /// 這一輪塔的方位：輪到 DPS 踩時在斜點，輪到坦克與治療踩時在正點。〔記錄檔〕四場都是「沒被點名的那一組的方位上出現塔」。
        /// </summary>
        internal static Vector2[] Towers(bool supportsSoak)
            => Enumerable.Range(0, 8).Where(slot => IsSupport(slot) == supportsSoak).Select(slot => At(HomeAngle[slot], TowerDistance)).ToArray();

        // ── 旋轉的雷射 ──
        /// <summary>魂塊繞行的半徑。〔記錄檔〕約 11.7 到 12。</summary>
        internal const float OrbDistance = 12;
        /// <summary>兩對魂塊各自的連線編號（連線就是雷射的預告線）。〔記錄檔〕</summary>
        internal const uint TetherA = 0x158;
        internal const uint TetherB = 0x157;
        /// <summary>第一次連線（開始旋轉）的時間。</summary>
        internal const double FirstTetherAt = 12.02;

        /// <summary>一對雷射的運動：每一輪從連線開始順時針轉一個固定的角度後停住，接著發射，之後再連線開始下一輪。〔記錄檔〕</summary>
        internal struct Pair
        {
            /// <summary>每一輪轉的角度（度）。</summary>
            internal double Sweep;
            /// <summary>轉完所需的秒數。</summary>
            internal double SweepSeconds;
            /// <summary>連線後多久發射。</summary>
            internal double FireDelay;
            /// <summary>兩輪之間相隔的秒數。</summary>
            internal double Period;
            /// <summary>發射的次數。</summary>
            internal int Fires;
        }

        /// <summary>第一對（實體 18708）：每輪轉 150 度、5.25 秒轉完、連線後 5.59 秒發射、每 6.66 秒一輪，共三次。</summary>
        // 魂塊移動的封包（記錄檔的 270 行）：大約每 0.31 秒一個，位置是沿著圓周的下一個點；
        // 第一對移動時的速度參數是 0x4A、停下時 0x46，第二對是 0x7D、0x78。客戶端收到後自己把魂塊平順地移過去。
        internal const double OrbMoveInterval = 0.3;
        internal const byte OrbMoveSpeedA = 0x4A;
        internal const byte OrbStopSpeedA = 0x46;
        internal const byte OrbMoveSpeedB = 0x7D;
        internal const byte OrbStopSpeedB = 0x78;

        internal static readonly Pair PairA = new Pair { Sweep = 150, SweepSeconds = 5.25, FireDelay = 5.59, Period = 6.66, Fires = 3 };
        /// <summary>第二對（實體 18761）：轉得比較快，每輪轉 315 度、6.9 秒轉完、連線後 7.60 秒發射、每 8.68 秒一輪，共兩次。</summary>
        internal static readonly Pair PairB = new Pair { Sweep = 315, SweepSeconds = 6.9, FireDelay = 7.60, Period = 8.68, Fires = 2 };

        /// <summary>
        /// 兩對魂塊一開始的方位（每對的第一個魂塊；第二個在正對面）。〔記錄檔〕四場只出現兩種，彼此相差 90 度：
        /// 打完的那一場是第一對 -151.6、第二對 -67.7；另外三場是第一對 118.4、第二對 -157.5。
        /// </summary>
        internal static double StartAngle(bool pairA, bool rotated)
            => pairA ? (rotated ? 118.4 : -151.6) : (rotated ? -157.5 : -67.7);

        /// <summary>某一對的第一個魂塊在時間 time 的方位。</summary>
        internal static double OrbAngle(Pair pair, double startAngle, double time)
        {
            var elapsed = time - FirstTetherAt;
            if (elapsed <= 0)
                return startAngle;
            var cycle = Math.Min((int)(elapsed / pair.Period), pair.Fires);
            var within = elapsed - cycle * pair.Period;
            // 最後一次發射之後繼續照同樣的速度轉（只是外觀）。
            var fraction = cycle >= pair.Fires ? within / pair.SweepSeconds : Math.Min(within, pair.SweepSeconds) / pair.SweepSeconds;
            return startAngle + pair.Sweep * (cycle + fraction);
        }

        internal static double FireTime(Pair pair, int index) => FirstTetherAt + pair.Period * index + pair.FireDelay;
        internal static double TetherTime(Pair pair, int index) => FirstTetherAt + pair.Period * index;
        /// <summary>第 index 次發射時雷射那條線的方位（穿過場地中心，所以方位差 180 度是同一條線）。</summary>
        internal static double FireAngle(Pair pair, double startAngle, int index) => startAngle + pair.Sweep * (index + 1);

        /// <summary>位置到「穿過場地中心、方位為 degrees 的直線」的有號距離。</summary>
        internal static float SignedDistanceToLine(Vector2 position, double degrees)
        {
            var radians = degrees * Math.PI / 180;
            var offset = position - Center;
            return (float)(offset.Y * Math.Cos(radians) - offset.X * Math.Sin(radians));
        }

        internal static bool InLaser(Vector2 position, double degrees) => Math.Abs(SignedDistanceToLine(position, degrees)) <= LaserWidth / 2;

        /// <summary>躲雷射時離那條線至少這麼遠。〔自訂〕雷射半寬 2。</summary>
        internal const float LaserClearance = 3.0f;
        /// <summary>雷射發射前多久開始讓開、發射後多久回去。〔自訂〕</summary>
        internal const double DodgeLead = 1.4;
        internal const double DodgeTail = 0.15;

        /// <summary>
        /// 原本要站在 anchor，但有一條方位為 degrees 的雷射要發射時改站的位置：往離線比較遠的那一側橫移到距離 LaserClearance。
        /// 剛好在線上時依 preferPositive 決定往哪一側。已經夠遠就不動。移動後超出場地時往場地中心拉回來。
        /// </summary>
        internal static Vector2 Dodge(Vector2 anchor, double degrees, bool preferPositive)
        {
            var distance = SignedDistanceToLine(anchor, degrees);
            if (Math.Abs(distance) >= LaserClearance)
                return anchor;

            var radians = degrees * Math.PI / 180;
            var normal = new Vector2((float)-Math.Sin(radians), (float)Math.Cos(radians));
            var side = Math.Abs(distance) < 0.05f ? (preferPositive ? 1 : -1) : Math.Sign(distance);
            var moved = anchor + normal * (side * LaserClearance - distance);
            var limit = ArenaRadius - 0.6f;
            var fromCenter = moved - Center;
            if (fromCenter.Length() <= limit)
                return moved;

            // 沿著線的方向往中心滑，保持離線的距離不變。
            var along = new Vector2((float)Math.Cos(radians), (float)Math.Sin(radians));
            var alongDistance = Vector2.Dot(fromCenter, along);
            var maxAlong = (float)Math.Sqrt(Math.Max(0, limit * limit - LaserClearance * LaserClearance));
            return Center + normal * (side * LaserClearance) + along * Math.Max(-maxAlong, Math.Min(maxAlong, alongDistance));
        }

        /// <summary>所有雷射的發射時間與方位，依時間排序。</summary>
        internal static List<KeyValuePair<double, double>> Fires(bool rotated)
        {
            var fires = new List<KeyValuePair<double, double>>();
            for (var i = 0; i < PairA.Fires; i++)
                fires.Add(new KeyValuePair<double, double>(FireTime(PairA, i), FireAngle(PairA, StartAngle(true, rotated), i)));
            for (var i = 0; i < PairB.Fires; i++)
                fires.Add(new KeyValuePair<double, double>(FireTime(PairB, i), FireAngle(PairB, StartAngle(false, rotated), i)));
            return fires.OrderBy(fire => fire.Key).ToList();
        }

        // ── 站位 ──
        /// <summary>
        /// 某個小隊位置在時間 time 原本要站的位置（還沒考慮雷射）。supportsMarkedFirst 為第一輪是否點名坦克與治療；
        /// firstPuddleSupports 為開頭與結尾的第一批黃圈是否點坦克與治療。
        /// </summary>
        internal static Vector2 Anchor(int slot, double time, bool supportsMarkedFirst, bool firstPuddleSupports)
        {
            var support = IsSupport(slot);
            // 開頭：在場地中間引導黃圈，自己那一批開始讀條後就離開。
            var openingLeave = PuddleCastAt[support == firstPuddleSupports ? 0 : 1] + 0.15;
            if (time < openingLeave)
                return Center;
            if (time < RoundStartAt[0])
                return At(HomeAngle[slot], NeutralDistance);
            for (var round = 0; round < 2; round++)
            {
                if (time >= RoundAt[round] + 0.15)
                    continue;
                if (time < RoundStartAt[round])
                    return At(HomeAngle[slot], NeutralDistance);
                var marked = support == (round == 0 ? supportsMarkedFirst : !supportsMarkedFirst);
                return At(HomeAngle[slot], marked ? SpreadDistance : TowerDistance);
            }

            // 結尾：回場地中間引導黃圈，自己那一批開始讀條後去斜點貼邊。
            var closingLeave = PuddleCastAt[support == firstPuddleSupports ? 2 : 3] + 0.15;
            return time < closingLeave ? Center : At(CornerAngle[slot], CornerDistance);
        }

        /// <summary>某個小隊位置在時間 time 實際要站的位置：原本的位置，加上對即將發射的雷射的閃避。</summary>
        internal static Vector2 Position(int slot, double time, bool supportsMarkedFirst, bool firstPuddleSupports, bool rotated)
        {
            var position = Anchor(slot, time, supportsMarkedFirst, firstPuddleSupports);
            foreach (var fire in Fires(rotated))
                if (time >= fire.Key - DodgeLead && time <= fire.Key + DodgeTail)
                    position = Dodge(position, fire.Value, slot % 2 == 0);
            return position;
        }

        internal static bool InCross(Vector2 position)
            => Math.Abs(position.X - Center.X) < CrossHalfWidth || Math.Abs(position.Y - Center.Y) < CrossHalfWidth;
    }
}
