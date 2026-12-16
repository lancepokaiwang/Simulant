using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Data
{
    /// <summary>蒸氣戰輪的兩個位置（場地的一條直徑）。〔記錄檔〕看到東北／西南、西北／東南、東／西三種；南／北是〔推論〕。</summary>
    internal enum ChakramLayout
    {
        NortheastSouthwest,
        NorthwestSoutheast,
        EastWest,
        NorthSouth,
    }

    /// <summary>
    /// 絕亞 P2（殘暴正義號＋巡航驅逐者）每輪開始時隨機決定的內容（繁中服分支新增，2026-12-16）。
    /// 字母編號：0 α、1 β、2 γ、3 δ。小隊位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
    /// </summary>
    internal sealed class TeaP2Plan
    {
        internal ChakramLayout Chakrams;
        /// <summary>兩個蒸氣戰輪的面向偏離正對中心的弧度〔推論〕。</summary>
        internal float[] ChakramJitter = new float[2];
        /// <summary>非判決一開始給四名坦補（true）或四名 DPS（false）。</summary>
        internal bool NisiOnSupports;
        /// <summary>一開始的非判決字母；沒有的是 -1。</summary>
        internal int[] InitialNisi = Enumerable.Repeat(-1, 8).ToArray();
        /// <summary>終審判決的字母（每種字母一名坦補、一名 DPS）。</summary>
        internal int[] Judgment = new int[8];
        internal int WaterStart;
        internal int ThunderStart;
        /// <summary>三次水、雷分攤時，水分攤的成員站哪個點（打亂順序，誰最靠近持有者就接下一個水）。</summary>
        internal int[][] WaterOrder = { new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 } };
        internal int IceTank;
        internal int[] Enumeration = new int[2];
    }

    /// <summary>一次水、雷分攤的成員（第一個是持有者）。</summary>
    internal sealed class TeaP2WaterThunder
    {
        internal int[] Water = Array.Empty<int>();
        internal int[] Thunder = Array.Empty<int>();
        internal readonly Dictionary<int, Vector2> Spots = new Dictionary<int, Vector2>();
        internal int NextWater = -1;
        internal int NextThunder = -1;
    }

    /// <summary>建立一段走位時的狀況。預設值是預定的站位（單元測試用）；模擬時由實際的狀態與位置填入。</summary>
    internal sealed class TeaP2Context
    {
        internal TeaP2Context(TeaP2Plan plan)
        {
            Plan = plan;
            Rounds = TeaP2Data.PlannedWaterThunder(plan);
            TeaP2Data.EnumerationGroups(plan.Enumeration[0], plan.Enumeration[1], out NorthOther, out SouthOther);
            Holding = TeaP2Data.HoldingAfterPass2(plan, NorthOther, SouthOther);
        }

        internal TeaP2Plan Plan;
        internal TeaP2WaterThunder[] Rounds;
        internal int NorthOther, SouthOther;
        /// <summary>目前身上的非判決字母（-1 為沒有）。第 3 次傳遞用。</summary>
        internal int[] Holding;
        internal Vector2 LiquidRage1 = TeaP2Data.WaterSpots[0][0];
        internal Vector2 LiquidRage2 = TeaP2Data.WaterSpots[1][0];
        internal Vector2 Prison = TeaP2Data.WaterSpots[0][0];
        internal Vector2 BruteJustice = new Vector2(106.55f, 90.84f);
        internal Vector2 CruiseChaserHide = new Vector2(87.30f, 105.97f);
        internal Vector2[] Mines = { TeaP2Data.MineD3, TeaP2Data.MineD4 };
        internal Vector2 JumpLanding = TeaP2Data.SuperJumpBait;
        internal Func<int, Vector2> Position = slot => TeaP2Data.Center;
        internal Func<int, bool> Alive = slot => true;
    }

    /// <summary>一段走位：每個要走的人的目標與途經點。</summary>
    internal sealed class TeaP2Stage
    {
        internal TeaP2Stage(int id, string name, double start, double arrive)
        {
            Id = id;
            Name = name;
            Start = start;
            Arrive = arrive;
        }

        internal int Id { get; }
        internal string Name { get; }
        internal double Start { get; }
        internal double Arrive { get; }
        internal readonly Dictionary<int, Vector2> Targets = new Dictionary<int, Vector2>();
        internal readonly Dictionary<int, List<Vector2>> Waypoints = new Dictionary<int, List<Vector2>>();
        /// <summary>坦補先走到這裡（排的內側），再走進自己的排。</summary>
        internal readonly Dictionary<int, Vector2> Approach = new Dictionary<int, Vector2>();
        /// <summary>這一段可以互相靠近的人（傳遞非判決的配對、身上是同一字母的人）。</summary>
        internal readonly HashSet<int> ExemptPairs = new HashSet<int>();
        /// <summary>為 true 時，要走的人照另一組（坦補／DPS）不動的人繞路。</summary>
        internal bool Routed;
        /// <summary>比這一段的開始時間晚出發的人與出發時間（例如等大地飛彈落下才走）。</summary>
        internal readonly Dictionary<int, double> Depart = new Dictionary<int, double>();

        /// <summary>這個人在這一段什麼時候出發（不早於這一段的開始時間）。</summary>
        internal double DepartOf(int slot) => Depart.TryGetValue(slot, out var time) ? Math.Max(time, Start) : Start;

        internal void Exempt(int a, int b) => ExemptPairs.Add(Math.Min(a, b) * 8 + Math.Max(a, b));
        internal bool IsExempt(int a, int b) => ExemptPairs.Contains(Math.Min(a, b) * 8 + Math.Max(a, b));

        internal void Via(int slot, Vector2 point)
        {
            if (!Waypoints.TryGetValue(slot, out var list))
                Waypoints[slot] = list = new List<Vector2>();
            list.Add(point);
        }

        /// <summary>從 from 出發的完整路線（起點、途經點、終點）。</summary>
        internal List<Vector2> Path(int slot, Vector2 from)
        {
            var path = new List<Vector2> { from };
            if (Waypoints.TryGetValue(slot, out var list))
                path.AddRange(list);
            path.Add(Targets[slot]);
            return path;
        }
    }

    /// <summary>
    /// 絕亞 P2 的時間、範圍與模擬隊員的站位規則（繁中服分支新增，2026-12-16）。不依賴遊戲，單元測試直接編譯這個檔案。
    /// 時間以 P2 的零點（殘暴正義號的正義飛踢，TeaSchedule.P2）為 0，單位秒。
    /// <para>來源：〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔（第 6 次是完整的 P2，第 3 次也完整，第 1、2、4、7 次是滅團或部分）；
    /// 〔遊戲資料〕國際服 Action 表；〔BossMod〕awgil/ffxiv_bossmod 的 TEA 模組；〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊員站位而定。</para>
    /// </summary>
    internal static class TeaP2Data
    {
        internal const int MT = 0, ST = 1, H1 = 2, H2 = 3, D1 = 4, D2 = 5, D3 = 6, D4 = 7;
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly string[] LetterNames = { "α", "β", "γ", "δ" };

        internal static bool IsSupport(int slot) => slot >= 0 && slot < 4;
        internal static bool IsTank(int slot) => slot == MT || slot == ST;
        internal static bool IsHealer(int slot) => slot == H1 || slot == H2;
        internal static bool IsDps(int slot) => slot >= D1 && slot <= D4;

        // ── 時間〔記錄檔〕第 6 次（各次換算成 P2 秒後相差 ±0.16 秒內）──

        internal const double BossesTargetable = 3.04;
        /// <summary>第一下普攻，之後每 3.04 秒（讀條與移動時暫停）。殘暴正義號打 MT、巡航驅逐者打 ST。</summary>
        internal const double FirstAutoAttack = 8.05, AutoAttackInterval = 3.04;
        /// <summary>龍捲風（巡航驅逐者讀條 3.7 秒，讀條開始後 3.98 秒全場傷害）。</summary>
        internal static readonly double[] TornadoCast = { 8.14, 97.90, 165.51 };
        internal const float TornadoCastTime = 3.7f;
        internal const double TornadoDelay = 3.98;
        internal const double NisiCast = 11.18, NisiGiven = 15.96;
        internal const float NisiCastTime = 3.7f;
        /// <summary>非判決的持續時間（每次複製都是新的 36 秒）。</summary>
        internal const double NisiSeconds = 36;
        internal const double LinkUpCast = 18.32;
        internal const float LinkUpCastTime = 2.7f;
        /// <summary>水、雷壓縮與頭標、蒸氣戰輪出現。</summary>
        internal const double CompressionGiven = 22.11;
        internal const double CompressionSeconds = 29;
        /// <summary>水、雷壓縮引爆（取得後 29 秒），之後 0.63 秒活水之怒出現、0.67 秒給下一組壓縮。</summary>
        internal static readonly double[] CompressionBurst = { 51.18, 80.94, 110.69 };
        internal const double LiquidRageDelay = 0.63, NextCompressionDelay = 0.67;
        /// <summary>耐性大幅降低的秒數。</summary>
        internal const double ResistanceDownSeconds = 31;
        internal const double ChakramCast = 24.21, ChakramEffect = 30.20, ChakramsVanish = 32.12;
        internal const float ChakramCastTime = 5.7f;
        internal const double GuidanceCast = 27.30;
        internal const float GuidanceCastTime = 1.7f;
        internal const double HawkCast = 29.48, HawkEffect = 34.48;
        internal const float HawkCastTime = 4.7f;
        internal static readonly double[] PhotonCast = { 33.41, 138.32 };
        internal static readonly double[] PhotonHit = { 36.76, 141.67 };
        internal const float PhotonCastTime = 2.7f;
        internal const double SpinKickCast = 43.59, SpinKickEffect = 46.58;
        internal const float SpinKickCastTime = 2.7f;
        internal const double MissileCommandCast = 55.52;
        internal const float MissileCommandCastTime = 2.7f;
        internal const double EarthMissileCast = 59.67, EarthMissileEffect = 62.66;
        internal const float EarthMissileCastTime = 2.7f;
        internal const double MarkersGiven = 61.59;
        internal const double MineCast = 61.68, MinesArmed = 64.68;
        internal const float MineCastTime = 2.7f;
        /// <summary>計數與寒冰飛彈同時生效；冰牢 2.17 秒後出現。</summary>
        internal const double EnumerationEffect = 66.69, IcePrisonAppears = 68.86;
        /// <summary>沒有人踩的地雷爆炸（地雷大爆炸，全場＋傷害降低）〔記錄檔〕第 2 次 +73.92。</summary>
        internal const double MinesDetonate = 73.92;
        internal const double FinalModeLine = 78.62;
        internal const double JudgmentCast = 78.71, JudgmentsGiven = 83.48;
        internal const float JudgmentCastTime = 3.7f;
        internal const double LimiterCutCast = 85.76, InvincibleFrom = 88.35, InvincibleUntil = 93.08;
        internal const float LimiterCutCastTime = 1.7f;
        internal const double FlamethrowerCast = 85.85, FlamethrowerEffect = 90.05;
        internal const float FlamethrowerCastTime = 3.6f;
        internal const double FireResistanceSeconds = 5.96;
        /// <summary>活水之怒②被大火炎放射消除、電漿護盾出現；護盾〔記錄檔〕在 +92.28～92.46 被打破，+96.49 消失。</summary>
        internal const double ShieldAppears = 90.88, ShieldBroken = 92.40, ShieldGone = 96.49;
        internal const double PropellerCast = 123.06, PropellerEffect = 129.04;
        internal const float PropellerCastTime = 5.7f;
        internal const double VerdictCast = 126.18, VerdictEffect = 131.18;
        internal const float VerdictCastTime = 4.7f;
        internal const double PrisonGone = 133.05, StatusesCleared = 133.23;
        internal const double RocketPunchCast = 145.38, RocketPunchEffect = 149.35;
        internal const float RocketPunchCastTime = 3.7f;
        internal const double SuperJumpCast = 152.53, SuperJumpEffect = 156.81;
        internal const float SuperJumpCastTime = 3.6f;
        internal const double ApocalypseLock = 159.18;
        internal static readonly double[] ApocalypseHits = { 159.80, 160.87, 161.94, 163.01, 164.09 };
        /// <summary>首領擊破〔記錄檔〕：巡航驅逐者 +172.57 不可選中，1.25 秒後殘暴正義號讀死刑判決（7.7 秒），+174.35 殘暴正義號倒下。</summary>
        internal const double CruiseChaserDefeated = 172.57, DeathSentenceDelay = 1.25, BruteJusticeDefeated = 174.35;
        internal const float DeathSentenceCastTime = 7.7f;
        /// <summary>退場動作（ActionTimeline 1E39）在不可選中後約 0.09 秒。</summary>
        internal const double ExitAnimationDelay = 0.09;
        internal const double P3FloorEffect = 175.51, AlexanderLine = 177.52, AlexanderAppears = 178.60;

        // ── 範圍〔遊戲資料〕〔BossMod〕〔推論〕──

        internal const float BruteJusticeHitbox = 5.4f, CruiseChaserHitbox = 4.998f;
        internal const float ChakramDistance = 21.5f;
        /// <summary>雷射戰輪：從戰輪沿面向的長方形，長 70＋目標圈 3，寬 6。</summary>
        internal const float ChakramLength = 73, ChakramHalfWidth = 3;
        internal const float HawkRadius = 10;
        /// <summary>迴旋碎踢：正面扇形，半徑 5＋目標圈；角度表裡沒有，〔BossMod〕用 90 度。</summary>
        internal const float SpinKickRadius = 5 + CruiseChaserHitbox, SpinKickAngle = 90;
        internal const float CompressionRadius = 8;
        /// <summary>水分攤至少 3 人〔推論〕（記錄檔是 3、3、4 人）；雷分攤恰好 2 人〔BossMod〕〔記錄檔〕。</summary>
        internal const int WaterMinimum = 3, ThunderPlayers = 2;
        internal const float EarthMissileRadius = 5, MineRadius = 5;
        /// <summary>踩地雷的距離〔推論〕：記錄檔生效時踩雷的人離地雷 3.9～5.8 米，但位置取樣有延遲（跑速約 6 米/秒）。</summary>
        internal const float MineTriggerRadius = 3;
        internal const float IceMissileRadius = 6;
        /// <summary>寒冰飛彈的冰圈長到半徑 10〔BossMod〕；活水之怒在這個距離內才會被凍成冰牢〔推論〕（記錄檔 9.26～9.76 米都成功）。</summary>
        internal const float FreezeRadius = 10;
        internal const float EnumerationRadius = 5;
        internal const int EnumerationPlayers = 3;
        /// <summary>活水之怒的吸取〔BossMod〕8 米；〔記錄檔〕第 7 次出現後約 3.9 秒連線到 5.9 米外的 H1（145,120 傷害），第 6 次所有人至少 9 米。</summary>
        internal const float DrainRadius = 8;
        internal const double DrainArmDelay = 3.9;
        internal const float PrisonRadius = 2.88f;
        /// <summary>大火炎放射：朝殘暴正義號目標的扇形，射程 100；角度〔BossMod〕90 度（記錄檔偏 13 度的活水之怒有被消除）。</summary>
        internal const float FlamethrowerRadius = 100, FlamethrowerAngle = 90;
        internal const float RocketPunchRadius = 3;
        internal const int RocketPunchPlayers = 2;
        internal const float SuperJumpRadius = 10;
        /// <summary>
        /// 末世宣言：扇形 90 度〔BossMod〕。射程〔推論〕25.5（25＋輔助施法者的目標圈）：用 25＋殘暴正義號目標圈的 30.4 時，
        /// 記錄檔第 6 次 29.5 米外的 H2 會被打到，但記錄檔 0 人命中。
        /// </summary>
        internal const float ApocalypseRadius = 25.5f, ApocalypseAngle = 90;
        /// <summary>非判決的複製距離〔推論〕：記錄檔傳遞時兩人的取樣距離 0.2～2.9 米，2.1～2.5 米有多次沒有傳遞。</summary>
        internal const float NisiPassRadius = 2;

        // ── 首領位置〔記錄檔〕第 6 次（坦克把首領拉到的位置；模擬裡由時間軸移動）──

        internal static readonly Vector2 BruteJusticeStart = new Vector2(94, 100), CruiseChaserStart = new Vector2(104, 100);
        internal static readonly Vector2 AlexanderPrimePosition = new Vector2(100, 88);

        /// <summary>首領的移動：從 Start 秒開始走，到 Arrive 秒到達 Position。</summary>
        internal struct BossMove
        {
            internal BossMove(double start, double arrive, float x, float y)
            {
                Start = start;
                Arrive = arrive;
                Position = new Vector2(x, y);
            }

            internal double Start;
            internal double Arrive;
            internal Vector2 Position;
        }

        /// <summary>殘暴正義號（MT 拉）。超級跳躍跳到最遠的人身上（位置由當時決定），之後再走回西南。</summary>
        internal static readonly BossMove[] BruteJusticeMoves =
        {
            new BossMove(3.5, 6.5, 99.44f, 99.90f),
            new BossMove(24.0, 26.5, 96.36f, 90.75f),
            new BossMove(40.0, 43.0, 90.87f, 92.03f),
            new BossMove(72.0, 75.0, 106.55f, 90.84f),
            new BossMove(103.0, 105.0, 102.77f, 87.02f),
            new BossMove(105.0, 107.5, 95.23f, 86.87f),
            new BossMove(107.5, 109.0, 91.33f, 90.01f),
            new BossMove(113.0, 114.5, 94.13f, 88.94f),
            new BossMove(124.0, 125.0, 92.85f, 90.59f),
            new BossMove(133.3, 137.0, 89.04f, 99.14f),
            new BossMove(166.5, 170.5, 91.81f, 103.62f),
        };

        /// <summary>巡航驅逐者（ST 拉）。</summary>
        internal static readonly BossMove[] CruiseChaserMoves =
        {
            new BossMove(3.5, 6.5, 100.11f, 99.87f),
            new BossMove(25.5, 27.2, 102.40f, 107.68f),
            new BossMove(40.0, 43.0, 101.03f, 111.16f),
            new BossMove(64.5, 66.0, 95.47f, 111.11f),
            new BossMove(66.0, 67.5, 93.37f, 111.01f),
            new BossMove(69.0, 71.0, 100.91f, 114.09f),
            new BossMove(76.0, 79.0, 96.21f, 113.15f),
            new BossMove(113.0, 115.5, 87.30f, 105.97f),
            new BossMove(133.3, 137.0, 86.78f, 97.80f),
        };

        /// <summary>某個時刻首領照時間軸應該在的位置（從段落中途開始時用）。超級跳躍之後的殘暴正義號不在這裡處理。</summary>
        internal static Vector2 BossPositionAt(BossMove[] moves, Vector2 start, double time)
        {
            var position = start;
            foreach (var move in moves)
            {
                if (time <= move.Start)
                    break;
                if (time >= move.Arrive)
                {
                    position = move.Position;
                    continue;
                }
                var t = (float)((time - move.Start) / (move.Arrive - move.Start));
                return Vector2.Lerp(position, move.Position, t);
            }
            return position;
        }

        /// <summary>巡航驅逐者限制器減檔時的面向〔記錄檔〕（朝北，電漿護盾出現在正面 4.27 米）。</summary>
        internal const float LimiterCutHeading = -3.04f;
        internal const float ShieldDistance = 4.27f, ShieldHeading = -3.07f;

        // ── 幾何 ──

        /// <summary>以北為 0 度、順時針的方位角（度）與距離中心的距離換算成座標（x 往東、y 往南）。</summary>
        internal static Vector2 Compass(double degrees, float radius)
        {
            var radians = degrees * Math.PI / 180;
            return Center + new Vector2((float)(radius * Math.Sin(radians)), (float)(-radius * Math.Cos(radians)));
        }

        /// <summary>遊戲的面向（0 南、π/2 東）。</summary>
        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);

        internal static Vector2 Forward(float heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));

        internal static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var lengthSquared = ab.LengthSquared();
            if (lengthSquared < 1e-9f)
                return Vector2.Distance(point, a);
            var t = Math.Max(0, Math.Min(1, Vector2.Dot(point - a, ab) / lengthSquared));
            return Vector2.Distance(point, a + ab * t);
        }

        /// <summary>兩條線段之間的最短距離。</summary>
        internal static float SegmentDistance(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
        {
            if (SegmentsIntersect(a1, a2, b1, b2))
                return 0;
            return Math.Min(Math.Min(DistanceToSegment(a1, b1, b2), DistanceToSegment(a2, b1, b2)),
                Math.Min(DistanceToSegment(b1, a1, a2), DistanceToSegment(b2, a1, a2)));
        }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        private static bool SegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            var d1 = Cross(q2 - q1, p1 - q1);
            var d2 = Cross(q2 - q1, p2 - q1);
            var d3 = Cross(p2 - p1, q1 - p1);
            var d4 = Cross(p2 - p1, q2 - p1);
            return (d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0) && d1 != 0 && d2 != 0 && d3 != 0 && d4 != 0;
        }

        /// <summary>折線（起點、途經點、終點）之間的最短距離。</summary>
        internal static float PathDistance(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
        {
            var best = float.MaxValue;
            for (var i = 0; i < Math.Max(1, a.Count - 1); i++)
                for (var j = 0; j < Math.Max(1, b.Count - 1); j++)
                {
                    var a2 = a[Math.Min(i + 1, a.Count - 1)];
                    var b2 = b[Math.Min(j + 1, b.Count - 1)];
                    best = Math.Min(best, SegmentDistance(a[i], a2, b[j], b2));
                }
            return best;
        }

        internal static float PathDistance(IReadOnlyList<Vector2> path, Vector2 point)
        {
            var best = Vector2.Distance(path[0], point);
            for (var i = 0; i + 1 < path.Count; i++)
                best = Math.Min(best, DistanceToSegment(point, path[i], path[i + 1]));
            return best;
        }

        /// <summary>扇形判定：angle 是全角（度）。</summary>
        internal static bool InCone(Vector2 origin, float heading, float radius, float angle, Vector2 point)
        {
            var offset = point - origin;
            var distance = offset.Length();
            if (distance > radius)
                return false;
            if (distance < 1e-4f)
                return true;
            var cos = Vector2.Dot(offset / distance, Forward(heading));
            return cos >= Math.Cos(angle / 2 * Math.PI / 180) - 1e-6;
        }

        /// <summary>從 origin 沿面向的長方形。</summary>
        internal static bool InRectangle(Vector2 origin, float heading, float length, float halfWidth, Vector2 point)
        {
            var forward = Forward(heading);
            var offset = point - origin;
            var along = Vector2.Dot(offset, forward);
            var across = Math.Abs(Cross(forward, offset));
            return along >= 0 && along <= length && across <= halfWidth;
        }

        /// <summary>
        /// 冰牢遮蔽〔推論〕：從 source（巡航驅逐者）到 point 的線段穿過冰牢（圓），而且 point 在冰牢的另一側，才算躲在冰牢後面。
        /// 記錄檔第 6 次全員站在這個範圍內，0 人被螺旋槳強風打到。
        /// </summary>
        internal static bool Shadowed(Vector2 source, Vector2 blocker, float blockerRadius, Vector2 point)
        {
            var toBlocker = Vector2.Distance(source, blocker);
            if (Vector2.Distance(source, point) <= toBlocker)
                return false;
            return DistanceToSegment(blocker, source, point) <= blockerRadius;
        }

        /// <summary>
        /// 從 from 走到 to，避開 obstacles（距離至少 clearance）的途經點〔自訂〕。直線可以就回傳空的清單；找不到時回傳 null。
        /// 途經點一律在場地半徑 18 米內。
        /// </summary>
        internal static List<Vector2> Route(Vector2 from, Vector2 to, IReadOnlyCollection<Vector2> obstacles, float clearance)
        {
            var best = RouteCore(from, to, obstacles, clearance, 3);
            return best;
        }

        private static List<Vector2> RouteCore(Vector2 from, Vector2 to, IReadOnlyCollection<Vector2> obstacles, float clearance, int depth)
        {
            var blocking = obstacles.Where(o => DistanceToSegment(o, from, to) < clearance)
                .OrderBy(o => Vector2.Distance(from, o)).ToList();
            if (blocking.Count == 0)
                return new List<Vector2>();
            if (depth == 0)
                return null;
            var obstacle = blocking[0];
            if (Vector2.Distance(obstacle, to) < clearance || Vector2.Distance(obstacle, from) < clearance * 0.5f)
                return null;
            var direction = Vector2.Normalize(to - from);
            var normal = new Vector2(-direction.Y, direction.X);
            List<Vector2> chosen = null;
            var chosenLength = float.MaxValue;
            foreach (var side in new[] { 1f, -1f })
                foreach (var extra in new[] { 0.8f, 1.6f, 2.6f })
                {
                    var detour = obstacle + normal * side * (clearance + extra);
                    if (Vector2.Distance(detour, Center) > 18)
                        continue;
                    var first = RouteCore(from, detour, obstacles, clearance, depth - 1);
                    if (first == null)
                        continue;
                    var second = RouteCore(detour, to, obstacles, clearance, depth - 1);
                    if (second == null)
                        continue;
                    var path = new List<Vector2>(first) { detour };
                    path.AddRange(second);
                    var length = PathLength(from, path, to);
                    if (length < chosenLength)
                    {
                        chosen = path;
                        chosenLength = length;
                    }
                    break;
                }
            return chosen;
        }

        internal static float PathLength(Vector2 from, IReadOnlyList<Vector2> waypoints, Vector2 to)
        {
            var length = 0f;
            var current = from;
            foreach (var point in waypoints)
            {
                length += Vector2.Distance(current, point);
                current = point;
            }
            return length + Vector2.Distance(current, to);
        }

        // ── 蒸氣戰輪與散開〔記錄檔〕──

        /// <summary>兩個戰輪的方位角（度）。</summary>
        internal static double[] ChakramAngles(ChakramLayout layout)
        {
            switch (layout)
            {
                case ChakramLayout.NortheastSouthwest: return new double[] { 45, 225 };
                case ChakramLayout.NorthwestSoutheast: return new double[] { 315, 135 };
                case ChakramLayout.EastWest: return new double[] { 90, 270 };
                default: return new double[] { 0, 180 };
            }
        }

        internal static Vector2 ChakramPosition(ChakramLayout layout, int index) => Compass(ChakramAngles(layout)[index], ChakramDistance);

        /// <summary>戰輪的面向：正對中心再偏 jitter 弧度〔記錄檔〕偏差 0～0.14 弧度（第 1 次有一個 0.52）。</summary>
        internal static float ChakramHeading(ChakramLayout layout, int index, float jitter)
            => HeadingTo(ChakramPosition(layout, index), Center) + jitter;

        /// <summary>每組（坦補＋DPS）原本的方向：MT＋D2 北、H2＋D4 東、ST＋D1 南、H1＋D3 西〔記錄檔〕。</summary>
        internal static double PairHome(int slot)
        {
            switch (slot)
            {
                case MT: case D2: return 0;
                case H2: case D4: return 90;
                case ST: case D1: return 180;
                default: return 270;
            }
        }

        /// <summary>
        /// 散開的方向（度）〔記錄檔〕第 1～7 次：雷射戰輪在斜線時，每組從原本的方向往遠離較近那一道雷射的一側轉 22.5 度；
        /// 雷射穿過原本的方向時順時針轉 45 度；和雷射垂直時不動。南／北的雷射沒有出現過（〔推論〕照同一規則）。
        /// </summary>
        internal static double SpreadAngle(int slot, ChakramLayout layout)
        {
            var home = PairHome(slot);
            var rays = ChakramAngles(layout);
            var nearest = rays.Select(ray => SignedDifference(ray, home)).OrderBy(Math.Abs).First();
            double angle;
            if (Math.Abs(nearest) < 1)
                angle = home + 45;
            else if (Math.Abs(Math.Abs(nearest) - 90) < 1)
                angle = home;
            else
                angle = home + Math.Sign(nearest) * 22.5;
            return Normalize(angle);
        }

        /// <summary>從 from 轉到 to 的角度差（度，−180～180）。</summary>
        internal static double SignedDifference(double from, double to) => Normalize(to - from + 180) - 180;

        internal static double Normalize(double degrees)
        {
            degrees %= 360;
            return degrees < 0 ? degrees + 360 : degrees;
        }

        /// <summary>散開的半徑〔記錄檔〕16～19 米，取 17.5。同一組的坦補在逆時針側、DPS 在順時針側，各偏 10 度。</summary>
        internal const float SpreadRadius = 17.5f;

        /// <summary>
        /// 雷射戰輪時的散開位置。戰輪的面向有偏差時，離雷射中線不到 4.5 米就沿圓周往外推〔自訂〕。
        /// </summary>
        internal static Vector2 SpreadSpot(int slot, TeaP2Plan plan)
        {
            var angle = SpreadAngle(slot, plan.Chakrams) + (IsSupport(slot) ? -10 : 10);
            for (var step = 0; step < 15; step++)
            {
                var spot = Compass(angle, SpreadRadius);
                var nearest = Enumerable.Range(0, 2)
                    .Select(i => new { Index = i, Distance = LaserDistance(plan, i, spot) })
                    .OrderBy(x => x.Distance).First();
                if (nearest.Distance >= 4.5f)
                    return spot;
                // 往遠離這道雷射的方向轉。
                var origin = ChakramPosition(plan.Chakrams, nearest.Index);
                var forward = Forward(ChakramHeading(plan.Chakrams, nearest.Index, plan.ChakramJitter[nearest.Index]));
                var side = Cross(forward, spot - origin);
                var ahead = Cross(forward, Compass(angle + 2, SpreadRadius) - origin);
                angle += Math.Abs(ahead) > Math.Abs(side) ? 2 : -2;
            }
            return Compass(angle, SpreadRadius);
        }

        /// <summary>某點離一道雷射中線的距離。</summary>
        internal static float LaserDistance(TeaP2Plan plan, int chakram, Vector2 point)
        {
            var origin = ChakramPosition(plan.Chakrams, chakram);
            var forward = Forward(ChakramHeading(plan.Chakrams, chakram, plan.ChakramJitter[chakram]));
            return DistanceToSegment(point, origin, origin + forward * ChakramLength);
        }

        // ── 環狀站位〔自訂〕：開場與鷹式破壞砲時，每人照組別的方向站一圈，相鄰 45 度 ──

        internal static readonly double[] RingAngle = { 337.5, 157.5, 247.5, 67.5, 202.5, 22.5, 292.5, 112.5 };

        internal static Vector2 RingSpot(int slot, float radius) => Compass(RingAngle[slot], radius);

        /// <summary>開場（正義飛踢到雷射戰輪前）的半徑，首領在中心（目標圈 5.4）。</summary>
        internal const float OpeningRadius = 7;
        /// <summary>躲鷹式破壞砲時回到中心的半徑（離各自的落點至少 12.5 米）。</summary>
        internal const float HawkRadiusSafe = 5;

        // ── 非判決（Nisi）〔記錄檔，由 38 行狀態清單驗證〕──

        /// <summary>第 1 次傳遞的固定配對：MT↔D2、ST↔D1、H1↔D3、H2↔D4（第 2、3、4、6、7 次相同）。</summary>
        internal static int Partner(int slot)
        {
            switch (slot)
            {
                case MT: return D2;
                case D2: return MT;
                case ST: return D1;
                case D1: return ST;
                case H1: return D3;
                case D3: return H1;
                case H2: return D4;
                default: return H2;
            }
        }

        /// <summary>第 1 次傳遞（+37～47）會合的位置〔自訂〕，依記錄檔第 6 次的大致位置。ST 與 D1 在迴旋碎踢之後另外會合。</summary>
        internal static Vector2 Pass1Spot(int slot)
        {
            switch (slot)
            {
                case MT: return new Vector2(96.5f, 93.0f);
                case D2: return new Vector2(97.4f, 93.5f);
                case H1: return new Vector2(95.0f, 100.0f);
                case D3: return new Vector2(95.2f, 101.0f);
                case H2: return new Vector2(105.0f, 100.0f);
                case D4: return new Vector2(105.2f, 101.0f);
                case ST: return new Vector2(100.5f, 117.5f);
                default: return new Vector2(96.0f, 106.5f);
            }
        }

        /// <summary>迴旋碎踢時 ST 側閃到巡航驅逐者西側，之後 D1 過來會合（第 6 次 D1 在 +47.07 拿到）。</summary>
        internal static readonly Vector2 SpinKickTankSpot = new Vector2(95.5f, 111.0f), SpinKickPartnerSpot = new Vector2(95.6f, 110.0f);

        /// <summary>
        /// 計數的分組〔記錄檔〕：北組 H1＋D2＋D3、南組 H2＋D1＋D4；兩個計數頭標在同一組時 D3 與 D4 對調（第 3 次頭標 D2、D3）。
        /// 回傳北組、南組的「另一名 DPS」（不是 D2、D1 的那一位）。
        /// </summary>
        internal static void EnumerationGroups(int markerA, int markerB, out int northOther, out int southOther)
        {
            northOther = D3;
            southOther = D4;
            bool North(int slot) => slot == D2 || slot == D3;
            if (North(markerA) == North(markerB))
            {
                northOther = D4;
                southOther = D3;
            }
        }

        internal static int[] NorthGroup(int northOther) => new[] { H1, D2, northOther };
        internal static int[] SouthGroup(int southOther) => new[] { H2, D1, southOther };

        /// <summary>計數的站位〔記錄檔〕第 6 次北組在 (100,93.5) 附近、南組在 (100.5,104) 附近；彼此至少 3.3 米（避免非判決被複製）〔自訂〕。</summary>
        internal static readonly Vector2 NorthHealer = new Vector2(99.0f, 97.4f), NorthD2 = new Vector2(100.0f, 93.8f), NorthOther = new Vector2(102.5f, 97.0f);
        internal static readonly Vector2 SouthHealer = new Vector2(99.0f, 102.6f), SouthD1 = new Vector2(100.0f, 106.2f), SouthOther = new Vector2(102.5f, 103.0f);

        /// <summary>第 2 次傳遞（+68～72）的配對：MT↔D2、ST↔D1、H1↔北組另一名 DPS、H2↔南組另一名 DPS。</summary>
        internal static int Pass2Partner(int slot, int northOther, int southOther)
        {
            switch (slot)
            {
                case MT: return D2;
                case D2: return MT;
                case ST: return D1;
                case D1: return ST;
                case H1: return northOther;
                case H2: return southOther;
                default: return slot == northOther ? H1 : H2;
            }
        }

        /// <summary>
        /// 第 3 次傳遞（+96～100）：非判決在坦補身上時，DPS 走到「持有自己判決字母」的坦補旁邊；
        /// 在 DPS 身上時，走到「判決是自己持有字母」的坦補旁邊（第 7 次的方向）。找不到時回傳 -1。
        /// </summary>
        internal static int Pass3Target(int dps, int[] holding, int[] judgment)
        {
            if (holding[dps] >= 0)
                return Enumerable.Range(0, 4).Where(t => judgment[t] == holding[dps]).DefaultIfEmpty(-1).First();
            return Enumerable.Range(0, 4).Where(t => holding[t] >= 0 && holding[t] == judgment[dps]).DefaultIfEmpty(-1).First();
        }

        /// <summary>
        /// 終審閉庭〔記錄檔〕第 4 次一人沒拿到就全滅：每個活著的人身上的非判決字母都要和自己的判決相同。回傳不符合的人。
        /// </summary>
        internal static int[] VerdictFailures(int[] holding, int[] judgment, Func<int, bool> alive)
            => Enumerable.Range(0, holding.Length).Where(slot => alive(slot) && judgment[slot] >= 0 && holding[slot] != judgment[slot]).ToArray();

        /// <summary>躲螺旋槳強風時一字排開的順序（離冰牢由近到遠）〔記錄檔〕第 3、4、6 次都是 α、β、δ、γ。</summary>
        internal static readonly int[] RowOfLetter = { 0, 1, 3, 2 };

        /// <summary>
        /// 躲螺旋槳強風的四排位置〔自訂〕：沿巡航驅逐者經過冰牢的方向排在冰牢後面，同一排是同一字母的坦補與 DPS（互相傳非判決）。
        /// 排的方向在冰牢遮蔽範圍內往場地中心轉，讓四排都在場地半徑 17 米內。回傳各排中心與指向場地中心那一側的單位向量。
        /// </summary>
        internal static Vector2[] HideRows(Vector2 cruiseChaser, Vector2 prison, out Vector2 inward)
        {
            var toPrison = prison - cruiseChaser;
            var distance = toPrison.Length();
            var baseHeading = HeadingTo(cruiseChaser, prison);
            var half = Math.Asin(Math.Min(1, PrisonRadius / Math.Max(PrisonRadius, distance)));
            // 留 0.9 米的餘裕：排的中心線離冰牢邊緣至少這麼多。
            var limit = Math.Max(0, half - Math.Atan2(0.9, distance));
            Vector2[] rows = null;
            var chosenInward = Vector2.UnitX;
            // 先找全部在半徑 17 米內的排法，找不到再放寬到 18.5 米（電網在 20 米）。
            foreach (var arena in new[] { 17f, 18.5f })
            {
                foreach (var (gap, spacing) in new[] { (1.2f, 2.9f), (1.2f, 2.6f), (0.8f, 2.5f), (0.6f, 2.4f) })
                {
                    for (var step = 0; step <= 40 && rows == null; step++)
                    {
                        foreach (var sign in step == 0 ? new[] { 1 } : new[] { 1, -1 })
                        {
                            var offset = sign * step * Math.PI / 180;
                            if (Math.Abs(offset) > limit)
                                continue;
                            var heading = (float)(baseHeading + offset);
                            var forward = Forward(heading);
                            var candidate = Enumerable.Range(0, 4)
                                .Select(k => cruiseChaser + forward * (distance + PrisonRadius + gap + spacing * k)).ToArray();
                            var normal = new Vector2(-forward.Y, forward.X);
                            if (Vector2.Dot(normal, Center - candidate[1]) < 0)
                                normal = -normal;
                            if (candidate.All(row => Vector2.Distance(row + normal * 1.0f, Center) <= arena && Vector2.Distance(row - normal * 1.0f, Center) <= arena)
                                && candidate.All(row => Shadowed(cruiseChaser, prison, PrisonRadius, row - normal * 0.6f)
                                    && Shadowed(cruiseChaser, prison, PrisonRadius, row + normal * 0.6f)))
                            {
                                rows = candidate;
                                chosenInward = normal;
                                break;
                            }
                        }
                    }
                    if (rows != null)
                        break;
                }
                if (rows != null)
                    break;
            }
            if (rows == null)
            {
                var forward = Forward(baseHeading);
                rows = Enumerable.Range(0, 4).Select(k => cruiseChaser + forward * (distance + PrisonRadius + 0.6f + 2.4f * k)).ToArray();
                chosenInward = new Vector2(-forward.Y, forward.X);
                if (Vector2.Dot(chosenInward, Center - rows[1]) < 0)
                    chosenInward = -chosenInward;
            }
            inward = chosenInward;
            return rows;
        }

        /// <summary>同一排裡坦補站內側、DPS 站外側，相距 0.9 米（在 2 米內，會互相傳非判決）。</summary>
        internal const float RowHalfGap = 0.45f;
        /// <summary>坦補走進排之前先在內側 4 米等〔自訂〕（離其他排的 DPS 至少 4.9 米）。</summary>
        internal const float RowApproach = 4f;

        // ── 水、雷壓縮〔記錄檔〕第 2、3、4、6、7 次 ──

        /// <summary>
        /// 一次水、雷分攤的成員。round 為 1～3。規則〔推論，記錄檔第 3、4、6 次一致〕：
        /// 雷＝雷持有者＋（第 1 次）沒有水的補師／（第 2、3 次）上一個水持有者；
        /// 水＝水持有者＋（第 1、2 次）D1 與雷的人以外的 DPS／（第 3 次）雷的人以外的所有非坦克。坦克不參加；D1 第 1、2 次跟著 ST。
        /// </summary>
        internal static TeaP2WaterThunder WaterThunderGroups(int round, int waterHolder, int thunderHolder, int previousWaterHolder, Func<int, bool> alive)
        {
            var result = new TeaP2WaterThunder();
            var partner = round == 1
                ? (waterHolder == H1 ? H2 : waterHolder == H2 ? H1 : -1)
                : previousWaterHolder;
            var thunder = new List<int>();
            if (thunderHolder >= 0)
                thunder.Add(thunderHolder);
            if (partner >= 0 && partner != thunderHolder && partner != waterHolder && alive(partner))
                thunder.Add(partner);
            var water = new List<int>();
            if (waterHolder >= 0)
                water.Add(waterHolder);
            var pool = round == 3 ? new[] { H1, H2, D1, D2, D3, D4 } : new[] { D2, D3, D4 };
            if (round != 3 && waterHolder == D1)
                pool = new[] { D1, D2, D3, D4 };
            foreach (var slot in pool)
                if (!water.Contains(slot) && !thunder.Contains(slot) && alive(slot))
                    water.Add(slot);
            result.Water = water.ToArray();
            result.Thunder = thunder.ToArray();
            return result;
        }

        /// <summary>水分攤的位置〔記錄檔〕第 6 次：第 1 次在西、第 2、3 次在東邊場邊。第一個是持有者。</summary>
        internal static readonly Vector2[][] WaterSpots =
        {
            new[] { new Vector2(86.0f, 100.0f), new Vector2(87.1f, 96.2f), new Vector2(90.3f, 100.5f), new Vector2(86.8f, 105.5f) },
            new[] { new Vector2(117.4f, 100.0f), new Vector2(117.4f, 102.9f), new Vector2(113.4f, 102.2f), new Vector2(113.6f, 97.0f) },
            new[] { new Vector2(117.8f, 99.8f), new Vector2(113.3f, 96.4f), new Vector2(112.0f, 99.6f), new Vector2(112.8f, 103.2f) },
        };

        /// <summary>雷分攤的位置〔記錄檔〕第 6 次：第 1 次在中央偏東、第 2 次在中央、第 3 次在西。第一個是持有者。</summary>
        internal static readonly Vector2[][] ThunderSpots =
        {
            new[] { new Vector2(104.5f, 99.5f), new Vector2(100.5f, 99.8f) },
            new[] { new Vector2(99.8f, 97.3f), new Vector2(99.8f, 102.0f) },
            new[] { new Vector2(89.6f, 100.3f), new Vector2(91.3f, 96.2f) },
        };

        /// <summary>不參加分攤的人的位置。</summary>
        internal static Vector2 OutsideSpot(int round, int slot)
        {
            switch (round)
            {
                case 1:
                    // D1 離開 ST 3 米以上：+51.96 起始持有者的非判決到期，之後再靠近會太早複製到〔自訂〕。
                    return slot == MT ? new Vector2(91.5f, 88.5f) : slot == ST ? SpinKickTankSpot : new Vector2(98.6f, 108.6f);
                case 2:
                    return slot == MT ? new Vector2(104.7f, 85.0f) : slot == ST ? new Vector2(90.9f, 112.8f) : new Vector2(101.5f, 111.0f);
                default:
                    return slot == MT ? new Vector2(93.2f, 84.5f) : new Vector2(91.1f, 112.5f);
            }
        }

        /// <summary>依打亂的順序把水分攤的其他成員放到各點，雷分攤照持有者、搭檔。</summary>
        internal static void AssignSpots(TeaP2WaterThunder groups, int round, int[] order)
        {
            var water = WaterSpots[round - 1];
            if (groups.Water.Length > 0)
                groups.Spots[groups.Water[0]] = water[0];
            var others = groups.Water.Skip(1).ToArray();
            // 4 人時三個點都用；3 人時用打亂後的前兩個點。
            var slots = order.Where(i => i < 3).ToArray();
            for (var i = 0; i < others.Length && i < slots.Length; i++)
                groups.Spots[others[i]] = water[1 + slots[i]];
            var thunder = ThunderSpots[round - 1];
            for (var i = 0; i < groups.Thunder.Length && i < thunder.Length; i++)
                groups.Spots[groups.Thunder[i]] = thunder[i];
        }

        /// <summary>
        /// 下一個水持有者：被打到的其他人裡離持有者最近的（〔記錄檔〕11 次中 8 次符合，〔自訂〕一律用最近）；
        /// 下一個雷持有者：雷分攤裡的另一個人（雷分攤恰好 2 人）。
        /// </summary>
        internal static int Nearest(int holder, IEnumerable<int> hit, Func<int, Vector2> position)
            => hit.Where(slot => slot != holder).OrderBy(slot => Vector2.DistanceSquared(position(slot), position(holder))).DefaultIfEmpty(-1).First();

        /// <summary>照預定的站位推算三次水、雷分攤的成員與接手的人（從段落中途開始時設定狀態用）。</summary>
        internal static TeaP2WaterThunder[] PlannedWaterThunder(TeaP2Plan plan)
        {
            var rounds = new TeaP2WaterThunder[3];
            var water = plan.WaterStart;
            var thunder = plan.ThunderStart;
            var previous = -1;
            for (var round = 1; round <= 3; round++)
            {
                var groups = WaterThunderGroups(round, water, thunder, previous, _ => true);
                AssignSpots(groups, round, plan.WaterOrder[round - 1]);
                groups.NextWater = Nearest(water, groups.Water, slot => groups.Spots[slot]);
                groups.NextThunder = groups.Thunder.Where(slot => slot != thunder).DefaultIfEmpty(-1).First();
                rounds[round - 1] = groups;
                previous = water;
                water = groups.NextWater;
                thunder = groups.NextThunder;
            }
            return rounds;
        }

        // ── 其他站位〔記錄檔〕第 6 次與〔自訂〕──

        /// <summary>大地飛彈的兩個目標（離殘暴正義號最遠的兩人，記錄檔一律是 D3、D4）站的位置，以及之後往外閃的位置（地雷放在這裡）。</summary>
        internal static readonly Vector2 MissileD3 = new Vector2(113.0f, 113.0f), MissileD4 = new Vector2(99.2f, 118.9f);
        internal static readonly Vector2 MineD3 = new Vector2(108.6f, 116.4f), MineD4 = new Vector2(104.8f, 117.9f);
        /// <summary>D3、D4 從地雷那裡回到計數位置時，北組的人先繞到東邊再往北（不穿過南組）〔自訂〕。</summary>
        internal static readonly Vector2 NorthReturnWaypoint = new Vector2(108.5f, 103.0f);
        /// <summary>
        /// D3、D4 等大地飛彈落下（+62.66）才從地雷那裡回去集合〔記錄檔〕第 6 次：D3 在 +62.66 還在閃開的位置，
        /// +63.72 已經往北 5.8 米（約 +62.75 出發）。
        /// </summary>
        internal const double MissileReturnDepart = 62.75;

        /// <summary>
        /// 飛彈齊發時 ST 在巡航驅逐者南邊（比 D3、D4 近殘暴正義號，不會被大地飛彈選中）〔記錄檔〕第 6 次 +58.7～+62.66 在 (95.5,111.4)。
        /// 原本是 (95.5,116.5)，離 D4 的落點只有 4.4 米（範圍 5 米），只靠 +61.8 走開才沒被打到（2026-12-16 改回記錄檔的位置）。
        /// </summary>
        internal static readonly Vector2 MissileTankSouth = new Vector2(95.5f, 111.4f);
        /// <summary>寒冰飛彈的位置：ST 在活水之怒①西南 9.3 米、MT 在北 9.4 米〔記錄檔〕；不是寒冰的 MT 在西北等〔記錄檔〕9.0 米。</summary>
        internal static Vector2 IceSpot(int tank, Vector2 liquidRage)
            => tank == ST ? liquidRage + new Vector2(0.4f, 9.3f) : liquidRage + new Vector2(0.0f, -9.4f);
        internal static Vector2 MainTankWait(Vector2 liquidRage) => liquidRage + new Vector2(-0.3f, -9.1f);
        /// <summary>不是寒冰的 ST 在巡航驅逐者附近等，之後踩地雷。</summary>
        internal static readonly Vector2 OffTankMineWait = new Vector2(99.0f, 112.0f);

        /// <summary>第 2 次傳遞：MT 沿 y≈90.5 往東走，D2 過去會合；ST 踩完地雷後在東南等 D1〔記錄檔〕+70.57、+72.23。</summary>
        internal static readonly Vector2 Pass2MainTank = new Vector2(97.0f, 90.4f), Pass2D2 = new Vector2(97.6f, 91.2f);
        internal static readonly Vector2 Pass2OffTank = new Vector2(105.5f, 113.5f), Pass2D1 = new Vector2(105.0f, 112.6f);

        /// <summary>大火炎放射：MT 站在殘暴正義號往活水之怒②方向 3.4 米處〔記錄檔〕(109.59,92.40)，讓扇形蓋到活水之怒②。</summary>
        internal static Vector2 FlamethrowerTankSpot(Vector2 bruteJustice, Vector2 liquidRage)
        {
            var direction = liquidRage - bruteJustice;
            return direction.LengthSquared() < 1e-6f ? bruteJustice + new Vector2(3.4f, 0) : bruteJustice + Vector2.Normalize(direction) * 3.4f;
        }

        /// <summary>水、雷②之後 DPS 在南邊等（D1、D4 從北側打電漿護盾），避開大火炎放射的扇形〔自訂〕。</summary>
        internal static Vector2 DpsWaitSpot(int slot)
        {
            switch (slot)
            {
                case D1: return new Vector2(96.0f, 105.8f);
                case D4: return new Vector2(98.2f, 106.4f);
                case D2: return new Vector2(101.0f, 107.0f);
                default: return new Vector2(103.2f, 106.2f);
            }
        }

        /// <summary>水、雷③之後，原本在東邊水分攤的補師先到東南等（離活水之怒③超過 8 米，不擋 DPS 的路）〔自訂〕。</summary>
        internal static readonly Vector2 SupportStaging = new Vector2(105.5f, 108.5f);

        /// <summary>終審閉庭之後：MT、ST 在西南分攤雙重火箭拳擊〔記錄檔〕，其他人在西北。</summary>
        internal static Vector2 AfterVerdictSpot(int slot)
        {
            switch (slot)
            {
                case MT: return new Vector2(85.8f, 104.8f);
                case ST: return new Vector2(84.9f, 104.7f);
                case H1: return new Vector2(87.0f, 91.0f);
                case H2: return new Vector2(88.5f, 93.5f);
                case D1: return new Vector2(85.0f, 93.0f);
                case D2: return new Vector2(86.5f, 95.5f);
                case D3: return new Vector2(89.0f, 90.5f);
                default: return new Vector2(85.5f, 90.0f);
            }
        }

        /// <summary>超級跳躍：D3 跑到東邊當最遠的人〔記錄檔〕第 3、6 次都是 D3；末世宣言時站到首領南側 5.4 米。</summary>
        internal static readonly Vector2 SuperJumpBait = new Vector2(115.65f, 101.88f);
        internal const float ApocalypseSideStep = 5.4f;

        /// <summary>擊破之後全員回到中央〔自訂〕。</summary>
        internal const float EndRadius = 3;

        // ── 非判決的預定持有（從段落中途開始時設定狀態、單元測試用）──

        /// <summary>第 1 次傳遞後：起始持有者保留自己的，配對的另一人拿到同一字母。</summary>
        internal static int[] HoldingAfterPass1(TeaP2Plan plan)
        {
            var holding = (int[])plan.InitialNisi.Clone();
            for (var slot = 0; slot < 8; slot++)
                if (plan.InitialNisi[slot] < 0)
                    holding[slot] = plan.InitialNisi[Partner(slot)];
            return holding;
        }

        /// <summary>第 2 次傳遞後：起始持有者（的舊非判決已到期）從計數分組的搭檔拿回一份；另一組身上的是第 1 次拿到的。</summary>
        internal static int[] HoldingAfterPass2(TeaP2Plan plan, int northOther, int southOther)
        {
            var pass1 = HoldingAfterPass1(plan);
            var holding = (int[])pass1.Clone();
            for (var slot = 0; slot < 8; slot++)
                if (plan.InitialNisi[slot] >= 0)
                    holding[slot] = pass1[Pass2Partner(slot, northOther, southOther)];
            return holding;
        }

        /// <summary>起始持有者那一組（第 2 次傳遞後持有、第 3 次傳遞時給出）。</summary>
        internal static bool InStartingGroup(TeaP2Plan plan, int slot) => plan.InitialNisi[slot] >= 0;

        // ── 模擬隊員的走位（依時間排列的各段）〔自訂〕──
        //
        // 非判決只要靠近就會複製，所以在「只有一組身上有非判決」的時段（坦補與 DPS 輪流）兩組人不能互相靠近：
        // 這些段落讓一組先走、另一組不動，走的人照不動的那一組繞路（距離至少 RouteClearance）。

        internal const float RouteClearance = 2.8f;

        /// <summary>各段的編號、名稱、開始走與到位的時間。</summary>
        internal static readonly (string Name, double Start, double Arrive)[] Stages =
        {
            ("開場站位", 0.0, 3.0),
            ("雷射戰輪散開", 23.0, 28.0),
            ("鷹式破壞砲回中", 30.3, 33.8),
            ("非判決傳遞①", 37.0, 39.5),
            ("迴旋碎踢側閃", 44.2, 45.8),
            ("非判決傳遞①：D1 與 ST", 46.7, 47.5),
            ("水雷①", 47.8, 50.6),
            ("活水之怒①：DPS 先走", 51.3, 53.6),
            ("活水之怒①：坦補再走", 53.7, 56.0),
            ("大地飛彈閃避", 59.9, 61.4),
            ("計數集合與寒冰", 61.8, 65.8),
            ("非判決傳遞②：補師", 66.9, 67.8),
            ("踩地雷與 MT 東移", 66.9, 70.6),
            ("非判決傳遞②：D2 與 MT", 69.6, 70.5),
            ("非判決傳遞②：D1 與 ST", 70.9, 72.2),
            ("水雷②：DPS 先走", 72.5, 76.4),
            ("水雷②：坦補再走", 76.5, 79.6),
            ("活水之怒②閃避", 81.3, 84.0),
            ("大火炎放射：MT 對準活水之怒②", 82.4, 84.5),
            ("非判決傳遞③", 96.0, 98.5),
            ("水雷③：DPS 先走", 101.0, 104.4),
            ("水雷③：坦補再走", 104.5, 109.6),
            ("活水之怒③：補師先離開", 110.8, 112.6),
            ("躲冰牢：DPS 排隊", 112.7, 118.5),
            ("躲冰牢：坦補入列（非判決傳遞④）", 119.2, 124.5),
            ("雙重火箭拳擊站位", 133.4, 137.5),
            ("超級跳躍：D3 跑到最遠", 150.5, 154.5),
            ("末世宣言：D3 側閃", 157.0, 158.8),
            ("回到西邊", 164.6, 168.5),
            ("收尾", 175.6, 178.5),
        };

        internal const int StageOpening = 0, StageSpread = 1, StageHawk = 2, StagePass1 = 3, StageSpinKick = 4, StagePass1OffTank = 5,
            StageWater1 = 6, StageRage1Dps = 7, StageRage1Support = 8, StageEarthMissile = 9, StageEnumeration = 10,
            StagePass2Healers = 11, StageMines = 12, StagePass2MainTank = 13, StagePass2OffTank = 14, StageWater2Dps = 15,
            StageWater2Support = 16, StageRage2 = 17, StageFlamethrower = 18, StagePass3 = 19, StageWater3Dps = 20,
            StageWater3Support = 21, StageRage3 = 22, StageRowsDps = 23, StageRowsSupport = 24, StageRocketPunch = 25,
            StageSuperJump = 26, StageApocalypse = 27, StageReturn = 28, StageEnd = 29;

        /// <summary>
        /// 建立一段走位：目標位置與途經點。context 提供當下的狀況（水雷的持有者、活水之怒與冰牢的位置、非判決的持有、隊員現在的位置）。
        /// 已陣亡的人不在清單裡。
        /// </summary>
        internal static TeaP2Stage BuildStage(int id, TeaP2Context context)
        {
            var plan = context.Plan;
            var stage = new TeaP2Stage(id, Stages[id].Name, Stages[id].Start, Stages[id].Arrive);
            void Set(int slot, Vector2 target)
            {
                if (context.Alive(slot))
                    stage.Targets[slot] = target;
            }
            void All(Func<int, Vector2> target)
            {
                for (var slot = 0; slot < 8; slot++)
                    Set(slot, target(slot));
            }
            var rounds = context.Rounds;
            switch (id)
            {
                case StageOpening:
                    All(slot => RingSpot(slot, OpeningRadius));
                    break;
                case StageSpread:
                    All(slot => SpreadSpot(slot, plan));
                    break;
                case StageHawk:
                    All(slot => RingSpot(slot, HawkRadiusSafe));
                    break;
                case StagePass1:
                    All(Pass1Spot);
                    stage.Exempt(MT, D2);
                    stage.Exempt(H1, D3);
                    stage.Exempt(H2, D4);
                    break;
                case StageSpinKick:
                    Set(ST, SpinKickTankSpot);
                    break;
                case StagePass1OffTank:
                    Set(D1, SpinKickPartnerSpot);
                    stage.Exempt(ST, D1);
                    break;
                case StageWater1:
                    WaterThunderTargets(stage, rounds[0], 1, context);
                    break;
                case StageRage1Dps:
                    Set(D1, SouthD1);
                    Set(D2, NorthD2);
                    Set(D3, MissileD3);
                    Set(D4, MissileD4);
                    stage.Routed = true;
                    break;
                case StageRage1Support:
                    Set(H1, NorthHealer);
                    Set(H2, SouthHealer);
                    Set(MT, OutsideSpot(1, MT));
                    Set(ST, MissileTankSouth);
                    stage.Routed = true;
                    break;
                case StageEarthMissile:
                    Set(D3, MineD3);
                    Set(D4, MineD4);
                    break;
                case StageEnumeration:
                    Set(context.NorthOther, NorthOther);
                    stage.Via(context.NorthOther, NorthReturnWaypoint);
                    Set(context.SouthOther, SouthOther);
                    // 北組、南組的另一名 DPS 就是大地飛彈的兩個目標（D3、D4），回來的路線會穿過自己的落點，
                    // 要等飛彈落下才走（2026-12-16 使用者回報：示範模式 D3 提早出發被大地飛彈打到）。
                    stage.Depart[context.NorthOther] = MissileReturnDepart;
                    stage.Depart[context.SouthOther] = MissileReturnDepart;
                    Set(plan.IceTank, IceSpot(plan.IceTank, context.LiquidRage1));
                    if (plan.IceTank == ST)
                        Set(MT, MainTankWait(context.LiquidRage1));
                    else
                        Set(ST, OffTankMineWait);
                    break;
                case StagePass2Healers:
                    Set(H1, NorthOther + new Vector2(-0.9f, 0.1f));
                    Set(H2, SouthOther + new Vector2(-0.9f, -0.1f));
                    stage.Exempt(H1, context.NorthOther);
                    stage.Exempt(H2, context.SouthOther);
                    break;
                case StageMines:
                    Set(MT, Pass2MainTank);
                    if (context.Alive(ST))
                    {
                        var from = context.Position(ST);
                        var mines = context.Mines.OrderBy(m => Vector2.Distance(from, m)).ToArray();
                        Set(ST, Pass2OffTank);
                        foreach (var mine in mines)
                            stage.Via(ST, mine);
                    }
                    break;
                case StagePass2MainTank:
                    Set(D2, Pass2D2);
                    stage.Exempt(MT, D2);
                    break;
                case StagePass2OffTank:
                    Set(D1, Pass2D1);
                    stage.Exempt(ST, D1);
                    break;
                case StageWater2Dps:
                    WaterThunderTargets(stage, rounds[1], 2, context, dps: true);
                    stage.Routed = true;
                    ExemptPass2(stage, context);
                    break;
                case StageWater2Support:
                    WaterThunderTargets(stage, rounds[1], 2, context, dps: false);
                    stage.Routed = true;
                    break;
                case StageRage2:
                    foreach (var slot in new[] { D1, D2, D3, D4 })
                        Set(slot, DpsWaitSpot(slot));
                    stage.Routed = true;
                    break;
                case StageFlamethrower:
                    Set(MT, FlamethrowerTankSpot(context.BruteJustice, context.LiquidRage2));
                    break;
                case StagePass3:
                    foreach (var dps in new[] { D1, D2, D3, D4 })
                    {
                        if (!context.Alive(dps))
                            continue;
                        var target = Pass3Target(dps, context.Holding, plan.Judgment);
                        if (target < 0 || !context.Alive(target))
                            continue;
                        var at = context.Position(target);
                        var from = context.Position(dps);
                        var away = from - at;
                        Set(dps, at + (away.LengthSquared() < 1e-4f ? new Vector2(0, 1) : Vector2.Normalize(away)) * 1.0f);
                        stage.Exempt(dps, target);
                    }
                    stage.Routed = true;
                    break;
                case StageWater3Dps:
                    WaterThunderTargets(stage, rounds[2], 3, context, dps: true);
                    stage.Routed = true;
                    foreach (var dps in new[] { D1, D2, D3, D4 })
                    {
                        var target = Pass3Target(dps, context.Holding, plan.Judgment);
                        if (target >= 0)
                            stage.Exempt(dps, target);
                    }
                    break;
                case StageWater3Support:
                    WaterThunderTargets(stage, rounds[2], 3, context, dps: false);
                    stage.Routed = true;
                    break;
                case StageRage3:
                    foreach (var slot in new[] { H1, H2 })
                    {
                        if (rounds[2].Water.Contains(slot))
                            Set(slot, SupportStaging);
                        else if (rounds[2].Thunder.Contains(slot))
                            Set(slot, ThunderSupportStaging);
                    }
                    stage.Routed = true;
                    break;
                case StageRowsDps:
                case StageRowsSupport:
                {
                    var rows = HideRows(context.CruiseChaserHide, context.Prison, out var inward);
                    var supports = id == StageRowsSupport;
                    for (var slot = supports ? 0 : 4; slot < (supports ? 4 : 8); slot++)
                    {
                        var letter = plan.Judgment[slot];
                        var row = rows[RowOfLetter[letter]];
                        if (supports)
                        {
                            Set(slot, row + inward * RowHalfGap);
                            stage.Approach[slot] = row + inward * RowApproach;
                            var partner = Enumerable.Range(4, 4).First(d => plan.Judgment[d] == letter);
                            stage.Exempt(slot, partner);
                        }
                        else
                            Set(slot, row - inward * RowHalfGap);
                    }
                    stage.Routed = true;
                    break;
                }
                case StageRocketPunch:
                    All(AfterVerdictSpot);
                    break;
                case StageSuperJump:
                    Set(D3, SuperJumpBait);
                    break;
                case StageApocalypse:
                    Set(D3, context.JumpLanding + new Vector2(0, ApocalypseSideStep));
                    break;
                case StageReturn:
                    Set(D3, AfterVerdictSpot(D3));
                    Set(MT, new Vector2(86.5f, 104.0f));
                    break;
                case StageEnd:
                    All(slot => RingSpot(slot, EndRadius));
                    break;
            }
            if (stage.Routed)
                RouteStage(stage, context);
            return stage;
        }

        /// <summary>水雷③之後，雷分攤的補師先往中央挪開（讓 DPS 走到冰牢後面排隊）〔自訂〕。</summary>
        internal static readonly Vector2 ThunderSupportStaging = new Vector2(95.5f, 101.0f);

        private static void ExemptPass2(TeaP2Stage stage, TeaP2Context context)
        {
            stage.Exempt(MT, D2);
            stage.Exempt(ST, D1);
            stage.Exempt(H1, context.NorthOther);
            stage.Exempt(H2, context.SouthOther);
        }

        /// <summary>一次水雷的站位：分攤的成員到各自的點，沒參加的人到 OutsideSpot。dps 有值時只排 DPS（true）或坦補（false）。</summary>
        private static void WaterThunderTargets(TeaP2Stage stage, TeaP2WaterThunder groups, int round, TeaP2Context context, bool? dps = null)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!context.Alive(slot) || dps.HasValue && dps.Value != IsDps(slot))
                    continue;
                if (groups.Spots.TryGetValue(slot, out var spot))
                    stage.Targets[slot] = spot;
                else if (IsTank(slot) || slot == D1)
                    stage.Targets[slot] = OutsideSpot(round, slot);
            }
        }

        /// <summary>依「另一組不動」的規則替這一段要走的人找途經點。</summary>
        private static void RouteStage(TeaP2Stage stage, TeaP2Context context)
        {
            foreach (var slot in stage.Targets.Keys.ToArray())
            {
                var obstacles = Enumerable.Range(0, 8)
                    .Where(other => context.Alive(other) && IsSupport(other) != IsSupport(slot) && !stage.Targets.ContainsKey(other)
                        && !stage.IsExempt(slot, other))
                    .Select(context.Position).ToList();
                var from = context.Position(slot);
                var goal = stage.Approach.TryGetValue(slot, out var approach) ? approach : stage.Targets[slot];
                var route = Route(from, goal, obstacles, RouteClearance) ?? new List<Vector2>();
                if (stage.Approach.ContainsKey(slot))
                    route.Add(approach);
                stage.Waypoints[slot] = route;
            }
        }

        /// <summary>產生一輪的隨機內容。</summary>
        internal static TeaP2Plan CreatePlan(Random random)
        {
            var plan = new TeaP2Plan
            {
                Chakrams = (ChakramLayout)random.Next(4),
                NisiOnSupports = random.Next(2) == 0,
                WaterStart = random.Next(2) == 0 ? H1 : H2,
                ThunderStart = D1 + random.Next(4),
                IceTank = random.Next(2) == 0 ? MT : ST,
            };
            for (var i = 0; i < 2; i++)
                plan.ChakramJitter[i] = (float)((random.NextDouble() * 2 - 1) * 0.10);
            var group = plan.NisiOnSupports ? new[] { MT, ST, H1, H2 } : new[] { D1, D2, D3, D4 };
            var letters = Shuffle(random, new[] { 0, 1, 2, 3 });
            for (var i = 0; i < 4; i++)
                plan.InitialNisi[group[i]] = letters[i];
            var supportLetters = Shuffle(random, new[] { 0, 1, 2, 3 });
            var dpsLetters = Shuffle(random, new[] { 0, 1, 2, 3 });
            for (var i = 0; i < 4; i++)
            {
                plan.Judgment[i] = supportLetters[i];
                plan.Judgment[4 + i] = dpsLetters[i];
            }
            for (var round = 0; round < 3; round++)
                plan.WaterOrder[round] = Shuffle(random, new[] { 0, 1, 2 });
            var dps = Shuffle(random, new[] { D1, D2, D3, D4 });
            plan.Enumeration[0] = dps[0];
            plan.Enumeration[1] = dps[1];
            return plan;
        }

        internal static int[] Shuffle(Random random, int[] items)
        {
            for (var i = items.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = items[i];
                items[i] = items[j];
                items[j] = swap;
            }
            return items;
        }
    }
}
