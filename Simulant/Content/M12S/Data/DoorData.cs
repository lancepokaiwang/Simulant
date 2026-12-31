using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Data
{
    /// <summary>門神的場地形狀。</summary>
    internal enum DoorArena { Full, CardinalPlatforms, DiagonalPlatforms, Cross, Saltire }

    /// <summary>
    /// 繁中服分支：第四層門神的幾何與站位。範圍取自〔BossMod〕，物件的位置取自〔FF Logs〕三場與〔cactbot〕，
    /// 站位照〔攻略〕MMW，只有輸出那一側的圖就左右鏡像、坦補依 MT、ST、H1、H2 套用〔推論〕。
    /// </summary>
    internal static class DoorData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100), BossSpot = new Vector2(100, 85);

        internal static bool IsSupport(int slot) => slot < 4;

        internal static Vector2 Mirror(Vector2 spot) => new Vector2(200 - spot.X, spot.Y);

        private static Vector2 Side(Vector2 west, bool isWest) => isWest ? west : Mirror(west);

        // ── 場地 ──

        internal static bool Contains(DoorArena arena, Vector2 position, float margin)
        {
            float x = Math.Abs(position.X - 100), y = Math.Abs(position.Y - 100);
            if (x > 20 - margin || y > 15 - margin)
                return false;
            switch (arena)
            {
                case DoorArena.CardinalPlatforms: return x <= 5 - margin && y >= 5 + margin || x >= 10 + margin && y <= 5 - margin;
                case DoorArena.DiagonalPlatforms: return x >= 10 + margin && y >= 5 + margin;
                case DoorArena.Cross: return x <= 10 - margin || y <= 5 - margin;
                case DoorArena.Saltire: return !(x < 5 + margin && y > 5 - margin) && !(x > 10 - margin && y < 5 + margin);
                default: return true;
            }
        }

        // 十字與 X 場地的內側轉角，繞過洞時經過這裡。
        private static readonly Vector2[] Inner = { new Vector2(92, 96.4f), new Vector2(108, 96.4f), new Vector2(92, 103.6f), new Vector2(108, 103.6f),
            // X 場地從斜點平台外側進來時，先靠到洞角外面。
            new Vector2(88.5f, 93), new Vector2(111.5f, 93), new Vector2(88.5f, 107), new Vector2(111.5f, 107) };

        /// <summary>有洞的場地上從一點走到另一點要經過的轉角；直線走得過去時是空的。</summary>
        internal static Vector2[] Route(DoorArena arena, Vector2 from, Vector2 to)
        {
            bool Clear(Vector2 a, Vector2 b)
            {
                var steps = Math.Max(1, (int)(Vector2.Distance(a, b) * 2));
                return Enumerable.Range(1, steps - 1).All(step => Contains(arena, Vector2.Lerp(a, b, (float)step / steps), 0.25f));
            }

            if (Clear(from, to))
                return Array.Empty<Vector2>();
            var corners = Inner.Where(corner => Contains(arena, corner, 0.25f)).ToArray();
            var paths = corners.Where(corner => Clear(from, corner)).Select(corner => new[] { corner }).ToList();
            var found = new List<Vector2[]>();
            for (var turns = 1; turns <= 4; turns++)
            {
                found.AddRange(paths.Where(path => Clear(path[path.Length - 1], to)));
                paths = paths.SelectMany(path => corners.Where(next => !path.Contains(next) && Clear(path[path.Length - 1], next)).Select(next => path.Concat(new[] { next }).ToArray())).ToList();
            }
            return found.OrderBy(path => Length(from, path, to)).FirstOrDefault() ?? Array.Empty<Vector2>();
        }

        // ── 致命災變 ──

        internal const float OrbRadius = 6;

        private static readonly Vector2[] OrbSpots = { new Vector2(84.8f, 70.1f), new Vector2(84.8f, 66.9f), new Vector2(90.2f, 69), new Vector2(94.8f, 71.6f) },
            SecondOrbSpots = { new Vector2(85.2f, 69.6f), new Vector2(85.9f, 67.2f), new Vector2(93.6f, 72.7f), new Vector2(91.5f, 67.8f) };

        internal static Vector2 OrbSpot(MortalOrb orb) => Side((orb.Second ? SecondOrbSpots : OrbSpots)[orb.Round], orb.West);

        /// <summary>輪流進：排在前面的人先進目標圈。同時兩顆時第二人站遠一點。</summary>
        internal static Vector2 OrbStand(bool west, bool second) => Side(second ? new Vector2(92.5f, 94.5f) : new Vector2(94.5f, 87.5f), west);

        private static readonly Vector2[] QueueSpots = { new Vector2(92.5f, 98.5f), new Vector2(91, 102.5f), new Vector2(89.5f, 106), new Vector2(88, 109) };

        internal static Vector2 OrbQueue(bool west, int place) => Side(QueueSpots[place], west);

        /// <summary>接完球往外側離開。</summary>
        internal static Vector2 OrbExit(bool west, int order) => Side(new Vector2(83 - order * 0.6f, 89 + order * 1.5f), west);

        /// <summary>
        /// 每顆球由誰接。坦補去紫球側：MT、ST 依序接紫，H1、H2 依序接綠；另一側 D1 到 D4 依序。
        /// 換組（swapped）：MT、ST 接紫，D1、D2 接綠；另一側依序 D3、H1、H2、D4〔攻略〕MMW。
        /// </summary>
        internal static int[] OrbSlots(IReadOnlyList<MortalOrb> orbs, bool swapped)
        {
            var purpleWest = orbs.First(orb => orb.Purple).West;
            var greens = new Queue<int>(swapped ? new[] { 4, 5 } : new[] { 2, 3 });
            var others = new Queue<int>(swapped ? new[] { 6, 2, 3, 7 } : new[] { 4, 5, 6, 7 });
            var tank = 0;
            return orbs.Select(orb => orb.West != purpleWest ? others.Dequeue() : orb.Purple ? tank++ : greens.Dequeue()).ToArray();
        }

        // 固定式：四個點剛好在離首領由近到遠的四圈上，範圍互相碰不到〔攻略〕MMW，座標由影片 345 秒的圖量出，貼北緣的往內 0.4 公尺。
        private static readonly Vector2[] FixedOrbSpots = { new Vector2(95.4f, 85.6f), new Vector2(96.4f, 92.9f), new Vector2(87.4f, 85.6f), new Vector2(89, 95.1f) };
        // 接完後退出目標圈：1 號往 4 號球的方向繞出去，其他人往外〔攻略〕MMW；停在哪裡由影片 375 秒的圖量出。
        private static readonly Vector2[] FixedOrbExits = { new Vector2(95.5f, 100.7f), new Vector2(97.5f, 102), new Vector2(83.6f, 86), new Vector2(86, 100) };

        /// <summary>固定式的站位，order 是自己那一側的第幾顆球（0～3）。1 號接完後 2 號要往內移幾步（inward），才不會打到正在離開的 1 號。</summary>
        internal static Vector2 FixedOrbSpot(bool west, int order, bool inward = false) => Side(order == 1 && inward ? new Vector2(96.2f, 89.4f) : FixedOrbSpots[order], west);
        internal static Vector2 FixedOrbExit(bool west, int order) => Side(FixedOrbExits[order], west);
        /// <summary>1 號離開時先往 4 號球的方向走。</summary>
        internal static Vector2 FixedOrbVia(bool west) => Side(new Vector2(92, 92.5f), west);

        // ── 早期 ──

        internal const float PuddleRadius = 5, FleshRadius = 12, SpreadRadius = 6, FeralLength = 35, FeralDegrees = 120, WaveDegrees = 30, WaveLength = 60;

        /// <summary>四輪腳下圈的位置：在北側集合，逆時針放（北、西、南、東）〔攻略〕MMW，座標由速覽圖量出。</summary>
        internal static readonly Vector2[] EarlyPath = { new Vector2(100, 87.8f), new Vector2(92.4f, 87.8f), new Vector2(92.4f, 93.4f), new Vector2(100, 93.4f) };

        internal static Vector2 FeralOrigin(bool westSafe) => new Vector2(westSafe ? 90 : 110, 100);

        internal static double FeralHeading(bool westSafe) => westSafe ? Math.PI / 2 : -Math.PI / 2;

        private static readonly Vector2[] EarlySpreads = { new Vector2(96.1f, 86.3f), new Vector2(90.2f, 95.1f), new Vector2(82.1f, 100.8f), new Vector2(89.1f, 108) };
        // 噴出去的扇形要朝場外：由北到南依序朝北、東、西、南；東邊那半場已經沒有人。
        private static readonly double[] EarlyWaves = { Math.PI, Math.PI / 2, -Math.PI / 2, 0 };

        /// <summary>早期分散與分攤的位置，order 是在自己那一組的第幾人。分攤的四人沿北邊並排，扇形才不會打到彼此。</summary>
        internal static Vector2 EarlySpot(bool westSafe, bool spread, int order)
            => Side(spread ? EarlySpreads[order] : new Vector2(82.6f + order * 1.4f, 86.1f), westSafe);

        /// <summary>扇形要朝的方向。</summary>
        internal static double EarlyWave(bool westSafe, bool spread, int order)
            => !spread ? Math.PI : westSafe ? EarlyWaves[order] : -EarlyWaves[order];

        /// <summary>觸手方向換成相對角色面向的角度：0 前、1 右、2 後、3 左。</summary>
        internal static double TentacleOffset(int tentacle) => -tentacle * Math.PI / 2;

        internal static readonly Vector2[][] EarlyFlesh =
        {
            new[] { new Vector2(112.5f, 88.63f), new Vector2(95.93f, 91.36f), new Vector2(89.93f, 100.13f), new Vector2(109.18f, 109.63f), new Vector2(90.67f, 112.13f) },
            new[] { new Vector2(88.42f, 89.19f), new Vector2(107.02f, 92.19f), new Vector2(112.5f, 105.69f), new Vector2(94.02f, 108.53f), new Vector2(82.34f, 113.53f) }
        };

        /// <summary>早期肉塊的安全區，由圓 12 算出〔推論〕。</summary>
        internal static Vector2 EarlySafe(int flesh, bool west)
            => flesh == 0 ? west ? new Vector2(81.4f, 86.6f) : new Vector2(119.2f, 100.6f) : west ? new Vector2(80.9f, 99.8f) : new Vector2(118.8f, 87);

        // ── 中期 ──

        internal const float TowerRadius = 3, BreakRadius = 4, ConstrictorRadius = 13, CoilInner = 9, CoilOuter = 13.5f;
        /// <summary>連線拉到多遠會斷。三場拉斷時的距離中期約 18.5～22、末期約 24～30〔FF Logs〕，取下緣〔推論〕。</summary>
        internal const float MiddleBreak = 18.5f, FinalBreak = 23;

        /// <summary>場地塔 1～4：前兩座在內場，後兩座在外場〔cactbot〕，三場〔FF Logs〕相符。</summary>
        internal static readonly Vector2[][] FieldTowers =
        {
            new[] { new Vector2(104, 104), new Vector2(96, 96), new Vector2(85, 110), new Vector2(115, 90) },
            new[] { new Vector2(104, 96), new Vector2(96, 104), new Vector2(85, 90), new Vector2(115, 110) },
            new[] { new Vector2(96, 96), new Vector2(104, 104), new Vector2(115, 90), new Vector2(85, 110) },
            new[] { new Vector2(96, 104), new Vector2(104, 96), new Vector2(115, 110), new Vector2(85, 90) }
        };

        /// <summary>塔 1、2、3、4 依序給順位 3、4、1、2，場地塔由 α、連線塔由 β 踩〔攻略〕。</summary>
        internal static int TowerOrder(int tower) => (tower + 2) % 4 + 1;

        /// <summary>缺口的面向，0 南、1 東、2 北、3 西。</summary>
        internal static double GapHeading(int gap) => gap % 4 * Math.PI / 2;

        private static Vector2 Direction(double heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));

        /// <summary>第 pair 對（0～3）連線時的缺口：蛻鱗兩次之後開始，每 5 秒再轉一次。</summary>
        internal static int GapOfPair(int startGap, int pair) => (startGap + 2 + pair) % 4;

        /// <summary>α 從缺口跑出蛇圈的位置。</summary>
        internal static Vector2 AlphaOut(int gap)
            => Center + Direction(GapHeading(gap)) * (gap % 2 == 0 ? 14.35f : 15.5f);

        /// <summary>β 往缺口的反方向拉，留在蛇圈裡。</summary>
        internal static Vector2 BetaPull(int gap) => Center - Direction(GapHeading(gap)) * 7.6f;

        /// <summary>從蛇圈外的一點貼著蛇圈走弧線到另一點，傳回中途要經過的點。一律順時針：逆時針方向有下一對連線的出口〔攻略〕MMW。</summary>
        internal static Vector2[] OuterPath(Vector2 from, Vector2 to)
        {
            // 順時針角度：北 0、東 90、南 180、西 270。
            double Bearing(Vector2 spot) => (Math.Atan2(spot.X - 100, 100 - spot.Y) * 180 / Math.PI + 360) % 360;
            double start = Bearing(from), travel = (Bearing(to) - start + 360) % 360;
            return Enumerable.Range(1, 24).Select(step => step * 15d).Where(angle => angle < travel - 15)
                .Select(angle => Center + Direction(Math.PI - (start + angle) * Math.PI / 180) * 14.35f).ToArray();
        }

        internal static float Length(Vector2 from, IEnumerable<Vector2> path, Vector2 to)
        {
            var total = 0f;
            foreach (var spot in path.Concat(new[] { to }))
            {
                total += Vector2.Distance(from, spot);
                from = spot;
            }
            return total;
        }

        // ── 晚期 ──

        internal const float LateRadius = 9;

        // 觸手方位 0 北、1 東、2 南、3 西。東西方向飛 30、南北方向飛 20〔BossMod〕，所以要站在觸手指向場中的那一塊。
        internal static readonly Vector2[] Launch = { new Vector2(0, -20), new Vector2(30, 0), new Vector2(0, 20), new Vector2(-30, 0) };

        private static readonly Vector2[] CardinalSupport = { new Vector2(96.6f, 113.2f), new Vector2(81.6f, 96.5f), new Vector2(96.6f, 93.3f), new Vector2(111.4f, 96.4f) },
            CardinalDps = { new Vector2(103.4f, 106.6f), new Vector2(88.7f, 103.2f), new Vector2(103.4f, 86.6f), new Vector2(118.5f, 103.3f) },
            DiagonalSupport = { new Vector2(81.5f, 106.4f), new Vector2(81.4f, 86.2f), new Vector2(111.1f, 86.2f), new Vector2(111.3f, 106.3f) },
            DiagonalDps = { new Vector2(88.4f, 113.4f), new Vector2(88.6f, 93.5f), new Vector2(118.5f, 93.5f), new Vector2(118.6f, 113.5f) };

        internal static Vector2 PlatformSpot(bool cardinal, bool support, int side)
            => (cardinal ? support ? CardinalSupport : CardinalDps : support ? DiagonalSupport : DiagonalDps)[side];

        /// <summary>地上的蛇跳起來的位置與落下的位置，依出現順序〔FF Logs〕。第三條是 19197，其他兩種平台各用一種〔BossMod〕。</summary>
        internal static (Vector2 From, Vector2 To, bool Common)[] FloorSnakes(bool cardinal) => cardinal
            ? new[]
            {
                (new Vector2(82.5f, 87.5f), new Vector2(92.5f, 92.5f), false), (new Vector2(107.5f, 87.5f), new Vector2(117.5f, 92.5f), false),
                (new Vector2(107.5f, 97.5f), new Vector2(92.5f, 102.5f), true), (new Vector2(82.5f, 107.5f), new Vector2(92.5f, 112.5f), false),
                (new Vector2(107.5f, 107.5f), new Vector2(117.5f, 112.5f), false)
            }
            : new[]
            {
                (new Vector2(92.5f, 87.5f), new Vector2(107.5f, 92.5f), true), (new Vector2(82.5f, 97.5f), new Vector2(87.5f, 102.5f), false),
                (new Vector2(92.5f, 97.5f), new Vector2(107.5f, 102.5f), true), (new Vector2(112.5f, 97.5f), new Vector2(117.5f, 102.5f), false),
                (new Vector2(92.5f, 107.5f), new Vector2(107.5f, 112.5f), true)
            };

        internal static readonly (Vector2 Origin, float Width)[] CardinalQuakes =
        {
            (new Vector2(100, 95), 20), (new Vector2(87.5f, 85), 15), (new Vector2(112.5f, 85), 15), (new Vector2(87.5f, 105), 15), (new Vector2(112.5f, 105), 15)
        };
        internal static readonly (Vector2 Origin, float Width)[] DiagonalQuakes =
        {
            (new Vector2(100, 85), 20), (new Vector2(100, 95), 20), (new Vector2(100, 105), 20), (new Vector2(85, 95), 10), (new Vector2(115, 95), 10)
        };

        internal static Vector2 Head(bool cross, bool west) => new Vector2(west ? 85 : 115, cross ? 90 : 100);

        private static readonly Vector2[] CrossBuster =
        {
            new Vector2(91.4f, 96.6f), new Vector2(108.6f, 96.6f), new Vector2(81.4f, 103.3f), new Vector2(118.6f, 103.3f),
            new Vector2(98.2f, 86.6f), new Vector2(101.6f, 86.6f), new Vector2(84, 102.7f), new Vector2(116.1f, 102.5f)
        }, SaltireBuster =
        {
            new Vector2(91.3f, 93.7f), new Vector2(108.8f, 93.7f), new Vector2(91.3f, 113.4f), new Vector2(108.7f, 113.4f),
            new Vector2(81.6f, 86.6f), new Vector2(118.2f, 86.7f), new Vector2(81.6f, 113.4f), new Vector2(118.6f, 113.3f)
        }, CrossDrops =
        {
            new Vector2(98.4f, 99.6f), new Vector2(101.6f, 99.6f), new Vector2(81.4f, 103.3f), new Vector2(118.6f, 103.3f),
            new Vector2(91.6f, 86.6f), new Vector2(108.4f, 86.6f), new Vector2(81.4f, 96.3f), new Vector2(118.6f, 96.3f)
        }, SaltireDrops =
        {
            new Vector2(98.4f, 99.6f), new Vector2(101.6f, 99.6f), new Vector2(91.3f, 113.4f), new Vector2(108.7f, 113.4f),
            new Vector2(81.6f, 86.6f), new Vector2(118.2f, 86.7f), new Vector2(81.6f, 113.4f), new Vector2(118.6f, 113.3f)
        };

        /// <summary>分裂災變的站位：坦克在蛇頭附近，其他六人遠離蛇頭〔攻略〕MMW。</summary>
        internal static Vector2 BusterSpot(bool cross, int slot) => (cross ? CrossBuster : SaltireBuster)[slot];

        /// <summary>滴液災變的站位〔攻略〕MMW，座標由速覽圖量出：坦克回場中；十字場 D1、D2 往左右、D3、D4 往北分開，補師不動；X 場六個人都不動。</summary>
        internal static Vector2 DropSpot(bool cross, int slot) => (cross ? CrossDrops : SaltireDrops)[slot];

        // ── 末期 ──

        /// <summary>最後一圈落地前先站在圈外、離目的地近的地方。目的地本來就在圈外時不用。</summary>
        internal static Vector2 BesidePuddle(DoorArena arena, Vector2 puddle, Vector2 goal)
        {
            const float clear = PuddleRadius + 1.2f;
            return Vector2.Distance(goal, puddle) >= clear ? goal
                : Enumerable.Range(0, 36).Select(i => puddle + Direction(i * Math.PI / 18) * clear).Where(spot => Contains(arena, spot, 1)).OrderBy(spot => Vector2.Distance(spot, goal)).First();
        }

        /// <summary>五輪腳下圈。〔攻略〕MMW：十字場走 L 字；X 場從左上的目標圈標記沿目標圈斜向放三圈，再沿中央地板的北緣放兩圈，空出南側。</summary>
        internal static readonly Vector2[] CrossPath = { new Vector2(91.1f, 86), new Vector2(91.1f, 92.4f), new Vector2(91.1f, 98.3f), new Vector2(97.2f, 98.3f), new Vector2(103.5f, 98.3f) },
            SaltirePath = { new Vector2(87.8f, 85.8f), new Vector2(90.1f, 90.9f), new Vector2(93.1f, 96.5f), new Vector2(99.6f, 96.6f), new Vector2(106.1f, 96.6f) };

        private static readonly Vector2[] FinalSafe = { new Vector2(93.3f, 86.5f), new Vector2(90.6f, 95.3f), new Vector2(90.6f, 104.5f), new Vector2(93.3f, 113.2f) },
            FinalBitten = { new Vector2(106.8f, 86.5f), new Vector2(109.4f, 95.3f), new Vector2(109.4f, 104.5f), new Vector2(106.8f, 113.2f) };

        /// <summary>引爆（黃）去安全側，致死（紫）去被蛇咬的那一側。</summary>
        internal static Vector2 FinalSpot(bool westSafe, bool rotting, int order) => Side((rotting ? FinalBitten : FinalSafe)[order], westSafe);

        /// <summary>拉線：坦補去西邊、輸出去東邊。</summary>
        internal static Vector2 FinalPull(int slot)
            => new Vector2(slot < 4 ? 81.2f : 118.8f, 85.9f + slot % 4 * 9.2f);

        /// <summary>連線前在場中集合的位置：先照散開的順序排好，往外拉時相鄰兩人才不會太近而互炸〔自訂〕。</summary>
        internal static Vector2 FinalGather(int slot) => new Vector2(slot < 4 ? 99.4f : 100.6f, 100 + (slot % 4 - 1.5f) * 2);

        internal static readonly Vector2[][] FinalFlesh =
        {
            new[] { new Vector2(110, 87), new Vector2(85, 100), new Vector2(100, 100), new Vector2(115, 100), new Vector2(91, 113) },
            new[] { new Vector2(91, 87), new Vector2(85, 100), new Vector2(100, 100), new Vector2(115, 100), new Vector2(109, 113) }
        };

        /// <summary>
        /// 拉斷後就近去安全區，近戰（坦克與 D1、D2）固定去北邊；安全區在東北與西南時 D3 也去北邊，其他人去南邊〔攻略〕MMW。
        /// 安全區在西北與東南時攻略沒有畫人的位置，照「就近」是 H1 去北邊〔推論〕。座標由圓 12 算出〔推論〕。
        /// </summary>
        internal static Vector2 FinalFleshSafe(int flesh, int slot)
        {
            var north = slot < 2 || slot == 4 || slot == 5 || slot == (flesh == 0 ? 2 : 6);
            var spot = flesh == 0 ? north ? new Vector2(92.5f, 86) : new Vector2(108, 114) : north ? new Vector2(108, 86) : new Vector2(92.2f, 114);
            return spot + new Vector2((slot % 2 - 0.5f) * 1.2f, 0);
        }

        // ── 喋血 ──

        internal const float ClawDistance = 30, BreathLength = 30, BreathWidth = 20;

        internal static Vector2[] SlaughterFlesh(bool east) => new[]
        {
            new Vector2(100.8f, 92), new Vector2(86.5f, 105.9f), new Vector2(102.5f, 106.4f), new Vector2(118.5f, 106.16f), east ? new Vector2(110.75f, 96.5f) : new Vector2(89.25f, 96.4f)
        };

        private static readonly Vector2[] SlaughterWest = { new Vector2(88.8f, 85.7f), new Vector2(88.2f, 92.6f), new Vector2(81, 85.7f), new Vector2(80.9f, 93.1f) },
            SlaughterEast = { new Vector2(111.3f, 85.5f), new Vector2(113.15f, 91.9f), new Vector2(119.1f, 85.5f), new Vector2(119.5f, 93.7f) };

        /// <summary>分散組站的四個位置；MMW 的外側兩點離肉塊太近，往外移了約 0.5〔自訂〕。</summary>
        internal static Vector2 SlaughterSpread(bool west, int order) => (west ? SlaughterWest : SlaughterEast)[order];

        internal static Vector2 SlaughterStack(bool spreadWest) => spreadWest ? new Vector2(119, 85.7f) : new Vector2(81.2f, 85.7f);

        internal static Vector2 Claw(bool west) => new Vector2(west ? 82 : 118, 89);

        /// <summary>貼著爪子內側，會被推到另一邊的場內〔BossMod〕。</summary>
        internal static Vector2 ClawStand(bool west) => Side(new Vector2(85.1f, 90.1f), west);

        internal static Vector2 BreathOrigin(bool west) => new Vector2(west ? 90 : 110, 85);

        /// <summary>打西半場時站中線東邊〔WTFDIG〕。</summary>
        internal static Vector2 BreathStand(bool hitsWest) => new Vector2(hitsWest ? 102.8f : 97.2f, 96.5f);
    }
}
