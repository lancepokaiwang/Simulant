using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Data
{
    /// <summary>本體的場地：整圈，或四運的兩個圓形平台。</summary>
    internal enum LordArena { Circle, Platforms }

    /// <summary>四運的塔。</summary>
    internal enum LordElement { Wind, Stone, Fire, Dark }

    /// <summary>三運的一顆魔力球。</summary>
    internal struct LordSphere
    {
        /// <summary>0 藍（圓）、1 紫（南北扇）、2 綠（月環）、3 橘（東西扇）。</summary>
        internal int Kind;
        internal bool East, Near;
        internal Vector2 Position;
        internal bool Green => Kind >= 2;
    }

    /// <summary>
    /// 繁中服分支：第四層本體的幾何與站位。座標主要取自〔FF Logs〕三場紀錄的施放位置，範圍大小取自〔BossMod〕，
    /// 站位取自〔攻略〕MMW；攻略沒給座標的地方照紀錄或自己計算，並標明〔推論〕。不依賴遊戲，測試專案直接連結這個檔案。
    /// 槽位 0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。方位 0 起依序是 A、1、B、2、C、3、D、4（從正北順時針）。
    /// </summary>
    internal static class LordData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float ArenaRadius = 20, PlatformRadius = 10, PlatformOffset = 14;

        internal static Vector2 Platform(bool east) => new Vector2(east ? 100 + PlatformOffset : 100 - PlatformOffset, 100);

        internal static bool Contains(LordArena arena, Vector2 position, float margin) => arena == LordArena.Circle
            ? Vector2.Distance(position, Center) <= ArenaRadius - margin
            : Math.Min(Vector2.Distance(position, Platform(false)), Vector2.Distance(position, Platform(true))) <= PlatformRadius - margin;

        /// <summary>從正北順時針 <paramref name="degrees"/> 度、離場中 <paramref name="radius"/> 公尺的位置。</summary>
        internal static Vector2 Polar(double degrees, float radius)
            => Center + new Vector2((float)Math.Sin(degrees * Math.PI / 180), -(float)Math.Cos(degrees * Math.PI / 180)) * radius;

        internal static Vector2 Direction(int index, float radius) => Polar(index * 45, radius);

        internal static readonly string[] DirectionNames = { "A", "1", "B", "2", "C", "3", "D", "4" };

        internal static double HeadingTo(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);

        internal static bool IsSupport(int slot) => slot < 4;
        private static bool IsClose(int slot) => slot < 2 || slot == 4 || slot == 5;

        // ── 範圍 ──
        internal const float SlamRadius = 5, MagicRadius = 5, ScourgeLength = 50, ScourgeDegrees = 30, RoomRadius = 40, FinisherRadius = 10, FirefallRadius = 5,
            WaveLength = 50, WaveDegrees = 10, BurstRadius = 20, FanLength = 50, FanDegrees = 45, SpiteRadius = 6, SphereRadius = 5, WaterRadius = 8, AeroInner = 5, AeroOuter = 60,
            HoleLength = 40, HoleDegrees = 120, WailRadius = 6, CutLength = 60, CutDegrees = 90, KickRadius = 10, ArcanumRadius = 6, TowerRadius = 3, StoneRadius = 4,
            DarkLength = 50, DarkWidth = 10, WindKnockback = 23.5f, ThunderLength = 60, ThunderDegrees = 30;

        // ── 一運 ──
        internal const float FirstCloneRadius = 14;

        /// <summary>第一次的四個分身，順序是火、暗、扇、扇。</summary>
        internal static Vector2[] FirstClones(bool scourgeOnNorthSouth, bool fireFirst)
        {
            // 火暗在扇形的另一條軸上。
            var first = scourgeOnNorthSouth ? 6 : 0;
            var opposite = scourgeOnNorthSouth ? 2 : 4;
            var scourge = scourgeOnNorthSouth ? 0 : 6;
            return new[]
            {
                Direction(fireFirst ? first : opposite, FirstCloneRadius), Direction(fireFirst ? opposite : first, FirstCloneRadius),
                Direction(scourge, FirstCloneRadius), Direction(scourge == 0 ? 4 : 2, FirstCloneRadius)
            };
        }

        /// <summary>
        /// 第一次：西北 MT／D3、東北 D2／H2、西南 D1／H1、東南 ST／D4，每組一近一遠。遠程站地板花紋的中點，是離分身最近的人；
        /// 近戰站斜點方向的目標圈上〔攻略：MMW，座標由速覽圖量出〕。
        /// </summary>
        internal static Vector2 FirstSpot(int slot)
        {
            var reach = IsClose(slot) ? 4 : 7;
            return FirstCorner(slot, reach, reach);
        }

        /// <summary>扇形的方向和扇形分身所在的軸相同時，預兆會蓋住近戰的位置，要往火暗分身的方向橫挪；另外兩種組合不用動〔攻略：MMW〕。</summary>
        internal static bool FirstCovered(bool scourgeOnNorthSouth, bool scourgeVertical) => scourgeOnNorthSouth == scourgeVertical;

        /// <summary>近戰橫挪之後的位置，距離由扇形的角度算出。</summary>
        internal static Vector2 FirstDodge(int slot, bool scourgeOnNorthSouth)
            => scourgeOnNorthSouth ? FirstCorner(slot, 6.1f, 4) : FirstCorner(slot, 4, 6.1f);

        private static Vector2 FirstCorner(int slot, float x, float y)
        {
            bool west = slot == 0 || slot == 6 || slot == 4 || slot == 2, north = slot == 0 || slot == 6 || slot == 5 || slot == 3;
            return Center + new Vector2(west ? -x : x, north ? -y : y);
        }

        /// <summary>第二次的八個分身，順序是火內、火外、暗內、暗外、扇四個。火內與暗外同一角，暗內與火外在對角。</summary>
        internal static Vector2[] SecondClones(bool fireEast, bool fireSouth)
        {
            var corner = Corner(fireEast, fireSouth);
            var other = new Vector2(-corner.X, corner.Y);
            return new[]
            {
                Center + corner * 5, Center - corner * 10, Center - corner * 5, Center + corner * 10,
                Center + other * 5, Center - other * 5, Center + other * 10, Center - other * 10
            };
        }

        private static Vector2 Corner(bool east, bool south) => new Vector2(east ? 1 : -1, south ? 1 : -1);

        /// <summary>
        /// 第二次的站位。<paramref name="fire"/> 是這次要吃火的人（第一次吃到暗的人）。攻略圖上的 A、C 點位剛好壓在扇形邊緣，往內收約 1 公尺〔推論〕。
        /// </summary>
        internal static Vector2 SecondSpot(int slot, bool fire, bool vertical, bool fireEast, bool fireSouth)
        {
            var c = Corner(fireEast, fireSouth);
            Vector2 At(float x, float y) => Center + new Vector2(c.X * x, c.Y * y);
            // 遠程走扇形沒打的軸：扇形往東西噴就站南北，往南北噴就站東西。
            Vector2 Axis(float along, float side) => vertical ? At(along, side) : At(side, along);
            if (fire)
                return IsClose(slot) ? At(-1.5f, 6.8f) : Axis(-16.6f, -8.7f);
            switch (slot)
            {
                case 0: case 1: return At(1.5f, -6.8f);
                case 4: case 5: return vertical ? At(-6.8f, 1.7f) : At(-7.6f, -0.6f);
                case 2: case 3: return Axis(16.4f, 9.4f);
                default: return Axis(15.5f, 3.4f);
            }
        }

        // ── 雙重飛踢 ──
        /// <summary>第二刀與雙圈的站位：六人在新面向的背後，坦克在兩側〔推論〕，座標由王的半徑與雙圈半徑算出。</summary>
        internal static Vector2 SobatSpot(int slot, double heading)
        {
            Vector2 forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)), side = new Vector2(forward.Y, -forward.X);
            return slot < 2 ? Center + side * (slot == 0 ? -10.8f : 10.8f) - forward * 1.4f : Center - forward * 8;
        }

        // ── 二運 ──
        /// <summary>偽人與技能線的兩種打法。</summary>
        internal static LordLine[] Wanted(bool eastUp) => eastUp
            ? new[] { LordLine.Fan, LordLine.Slam, LordLine.Boss, LordLine.Slam, LordLine.Fan, LordLine.Burst, LordLine.None, LordLine.Burst }
            : new[] { LordLine.Boss, LordLine.Fan, LordLine.Slam, LordLine.Burst, LordLine.None, LordLine.Burst, LordLine.Slam, LordLine.Fan };

        internal const float SixRadius = 10, EightRadius = 10, DoubleRadius = 14;
        internal static Vector2 SixSpot(int index) => Polar(index * 60, SixRadius);

        /// <summary>
        /// 六個分身各由哪個方位的人接：從朝上的標點順時針找到的第一條給順時針那邊的人，另一條給逆時針那邊的人〔攻略〕。
        /// </summary>
        internal static int[] SixTakers(LordLine[] six, bool eastUp)
        {
            var wanted = Wanted(eastUp);
            var up = eastUp ? 2 : 0;
            var takers = new int[6];
            foreach (var line in new[] { LordLine.Fan, LordLine.Burst, LordLine.Slam })
            {
                var sources = Enumerable.Range(0, 6).Where(i => six[i] == line).OrderBy(i => (i * 60 - up * 45 + 360) % 360).ToArray();
                var people = Enumerable.Range(0, 8).Where(i => wanted[i] == line).OrderBy(i => (i - up + 8) % 8).ToArray();
                takers[sources[0]] = people[0];
                takers[sources[1]] = people[1];
            }
            return takers;
        }

        private static readonly Vector2[] NorthWave = Points(99.9f, 89.1f, 103.3f, 81.3f, 106.9f, 83.4f, 118.9f, 101.5f, 100, 118.9f, 81.1f, 101.5f, 92.5f, 83.5f, 96.5f, 81.3f);
        // うしこ式的座標。接本體線的 B 與放大圈的 3 由攻略畫面量出〔攻略：MMW〕，其他和攻略相差不到 1 公尺，沿用三場紀錄的位置〔FF Logs〕。
        private static readonly Vector2[] EastWave = Points(117.2f, 93.9f, 118.5f, 98.2f, 112.8f, 100, 118.5f, 101.8f, 117.2f, 106.1f, 96.8f, 118.6f, 81, 100, 97, 81.5f);

        /// <summary>落火飛濺、炎波與大圈的站位，依偽人的方位。</summary>
        internal static Vector2 WaveSpot(int direction, bool eastUp) => (eastUp ? EastWave : NorthWave)[direction];

        /// <summary>兩組四人分攤的位置〔攻略：MMW〕。</summary>
        internal static Vector2 PartySlamSpot(int direction, bool eastUp)
        {
            if (eastUp)
                return direction == 6 || direction == 7 || direction <= 1 ? new Vector2(112, 92.4f) : new Vector2(112.3f, 109.2f);
            return new Vector2(direction <= 3 ? 108.1f : 91.8f, 91.9f);
        }

        /// <summary>兩個扇形的人往外站一步、朝外面〔攻略〕，其他人留在原地往場中靠。</summary>
        internal static Vector2 FanSpot(int direction, bool eastUp)
        {
            if (eastUp)
                return new Vector2(114.5f, PartySlamSpot(direction, true).Y < 100 ? 89.5f : 110.9f);
            return new Vector2(direction <= 3 ? 111 : 89, 89);
        }

        internal static double FanHeading(int direction, bool eastUp)
        {
            var east = eastUp || direction <= 3;
            var north = !eastUp || PartySlamSpot(direction, true).Y < 100;
            return HeadingTo(Vector2.Zero, new Vector2(east ? 1 : -1, north ? -1 : 1));
        }

        internal static Vector2 AfterSlamSpot(int direction, bool eastUp)
        {
            var spot = PartySlamSpot(direction, eastUp);
            return spot + Vector2.Normalize(Center - spot) * 2;
        }

        // 常規的重播第一組〔攻略〕，之後兩組與第四組改看職能。
        private static readonly Vector2[] NorthReplay = Points(105.4f, 91.9f, 103.3f, 81.3f, 106.9f, 83.4f, 109.2f, 92.8f, 94.5f, 91.9f, 90.7f, 93, 92.5f, 83.5f, 96.5f, 81.3f);

        /// <summary>時空重現四組的站位。<paramref name="direction"/> 是自己偽人的方位。</summary>
        internal static Vector2 ReplaySpot(int group, int slot, int direction, bool eastUp)
        {
            if (!eastUp)
            {
                if (group == 0)
                    return NorthReplay[direction];
                var close = IsClose(slot);
                switch (group)
                {
                    case 1: return close ? new Vector2(110.7f, 97.6f) : new Vector2(90.5f, 86.5f);
                    case 2: return close ? new Vector2(113.4f, 100) : new Vector2(86.6f, 100);
                    // 近戰組把首領往北帶，站在 A 標點外側；遠程留在西側〔攻略：MMW〕。
                    default: return close ? new Vector2(101.6f, 85) : new Vector2(86.2f, 99);
                }
            }
            // B、D、3、4 四人一組，站在首領目標圈上靠場中的一側；A、1、2、C 是引小扇的人〔攻略：MMW〕。
            var pack = direction == 2 || direction >= 5;
            if (pack)
                switch (group)
                {
                    case 0: return new Vector2(107.5f, 100);
                    case 1: return new Vector2(110.2f, 91.8f);
                    // 影片 1283～1296 秒：繞著目標圈到 2 點，不進圈內、也不靠近 D 側〔攻略：MMW〕；兩組只隔 2 秒，停在來得及走到的地方，比影片少走約 2 公尺〔推論〕。
                    case 2: return new Vector2(109.8f, 106.8f);
                    default: return new Vector2(110.2f, 108.2f);
                }
            var south = direction >= 3;
            var outer = direction == 0 || direction == 4;
            if (group == 0)
                return new Vector2(outer ? 114.7f : 113.2f, 100 + (outer ? 6.4f : 3.5f) * (south ? 1 : -1));
            return new Vector2(outer ? 117.2f : 118.5f, 100 + (outer ? 7 : 4.6f) * (south ? 1 : -1));
        }

        /// <summary>落火飛濺之後首領停在接線人的位置旁邊〔FF Logs〕。</summary>
        internal static Vector2 LandingSpot(bool eastUp) => eastUp ? new Vector2(112.8f, 100) : new Vector2(100, 89);

        // ── 三運 ──
        internal static Vector2 Hole(bool east) => new Vector2(east ? 110 : 90, 100);

        /// <summary>
        /// 八顆球。每側藍紫在西北與東南、綠橘在東北與西南；較近的一對離黑洞 6 公尺，其他離 12 公尺〔FF Logs〕〔攻略〕。
        /// </summary>
        internal static LordSphere[] RollSpheres(LordBranches rolled)
        {
            var spheres = new List<LordSphere>();
            for (var pair = 0; pair < 4; pair++)
            {
                bool east = pair >= 2, green = pair % 2 == 1, near = east == rolled.NearEast && green == rolled.NearGreen;
                var offset = near ? new Vector2(3.5f, 5) : new Vector2(5.2f, 11);
                if (green)
                    offset.X = -offset.X;
                for (var i = 0; i < 2; i++)
                    spheres.Add(new LordSphere
                    {
                        Kind = (green ? 2 : 0) + (i == 1 ^ rolled.SphereFlip[pair] ? 1 : 0),
                        East = east,
                        Near = near,
                        Position = Hole(east) + (i == 0 ? -offset : offset)
                    });
            }
            return spheres.ToArray();
        }

        /// <summary>要去撞的兩顆：較近那對的對側、同一款。北邊的在前。</summary>
        internal static int[] SpheresToHit(LordSphere[] spheres)
        {
            var near = spheres.First(sphere => sphere.Near);
            return Enumerable.Range(0, spheres.Length).Where(i => spheres[i].East != near.East && spheres[i].Green == near.Green)
                .OrderBy(i => spheres[i].Position.Y).ToArray();
        }

        /// <summary>撞球前站在球靠場中的一側。</summary>
        internal static Vector2 SphereSpot(LordSphere sphere)
            => sphere.Position + Vector2.Normalize(Center - sphere.Position) * 1.1f;

        /// <summary>
        /// 撞完球回場中要繞的點：撞外側那顆的人直線走會從另一款球的前方切過去，改從它的後方繞〔攻略：MMW〕，座標是算出來的〔推論〕。
        /// 撞內側那顆的人直線回來就在球的後方。
        /// </summary>
        internal static Vector2[] SphereReturn(LordSphere[] spheres, int hit)
        {
            var own = spheres[hit];
            if (Math.Abs(own.Position.X - Center.X) < 10)
                return Array.Empty<Vector2>();
            var south = own.Position.Y > Center.Y;
            var other = spheres.First(sphere => sphere.East == own.East && sphere.Green != own.Green && sphere.Position.Y > Center.Y == south);
            return new[] { other.Position + new Vector2(0, south ? 2 : -2) };
        }

        internal const float SphereTouch = 2;

        /// <summary>黑洞第一輪的安全側：較近的一對有綠球就在那一側，沒有就在對面〔攻略〕。</summary>
        internal static bool FirstHoleEast(LordBranches rolled) => rolled.NearGreen ? rolled.NearEast : !rolled.NearEast;

        internal static Vector2 HoleSpot(int slot, bool east) => Hole(east) + new Vector2(0, IsClose(slot) ? -3 : 3);

        /// <summary>陰界近景：β 在王腳下、α 在王的正面；遠景相反〔攻略：MMW，座標由畫面量出〕。</summary>
        internal static Vector2 NetherSpot(bool beta, bool near)
            => near ? new Vector2(100, beta ? 99.5f : 91.5f) : new Vector2(100, beta ? 91.3f : 100.5f);

        // ── 四運 ──
        /// <summary>存下來的三個分身：北、南兩個扇形，以及中間偏南的鋼鐵〔FF Logs〕。</summary>
        internal static readonly Vector2 NorthCutter = new Vector2(100, 88), SouthCutter = new Vector2(100, 112), Kicker = new Vector2(100, 104), LastCutter = new Vector2(100, 92);

        internal static Vector2 StoredCutSpot(int slot, bool northCutsVertical)
            => new Vector2(WestGroup(slot) ? 88 : 112, northCutsVertical ? 90 : 110);

        internal static bool WestGroup(int slot) => slot % 2 == 0;

        /// <summary>分身的線依出現順序：南北、東北西南、東西、東南西北〔FF Logs〕。</summary>
        internal static readonly int[][] EightOrder = { new[] { 0, 4 }, new[] { 1, 5 }, new[] { 2, 6 }, new[] { 3, 7 } };

        internal static LordLine EightLine(int source, bool cardinalSlam) => source % 2 == 0 == cardinalSlam ? LordLine.Slam : LordLine.Burst;

        /// <summary>同色對 A1、B2、C3、D4。偽人在 A、B、3、4 的接攤，在 C、D、1、2 的接圈〔攻略〕。</summary>
        internal static bool TakesSlam(int direction) => direction == 0 || direction == 2 || direction == 5 || direction == 7;

        /// <summary>方位 <paramref name="direction"/> 的人要接哪個方位的分身。</summary>
        internal static int EightSource(int direction, bool cardinalSlam)
        {
            var cardinal = TakesSlam(direction) == cardinalSlam;
            return direction / 2 * 2 + (cardinal ? 0 : 1);
        }

        /// <summary>四拍：A、1、B、2 在東北集合，C、3、D、4 在西北；輪到大圈的人往南貼邊〔攻略〕。</summary>
        internal static Vector2 BeatSpot(int direction, bool burst)
        {
            var east = direction <= 3;
            return burst ? new Vector2(east ? 113.6f : 86.4f, 113.7f) : new Vector2(east ? 107.8f : 92.2f, 93.5f);
        }

        /// <summary>別人放大圈的那兩拍，留在集合點的人往 A 走一步〔攻略：MMW〕，2.5 公尺是自訂的〔自訂〕。</summary>
        internal static Vector2 BeatAside(int direction) => BeatSpot(direction, false) + new Vector2(0, -2.5f);

        /// <summary>塔的位置：0～3 是西平台的外北、內北、外南、內南，4～7 是東平台的外北、內北、外南、內南。</summary>
        internal static Vector2 Tower(int index)
        {
            var x = index % 2 == 0 ? 18.24f : 9.76f;
            return new Vector2(100 + (index < 4 ? -x : x), index % 4 < 2 ? 95.76f : 104.24f);
        }

        internal static LordElement TowerElement(int index, bool stoneNorthWest)
        {
            var north = index % 4 < 2;
            // 每個平台靠西的那一排：西平台是外側，東平台是內側。
            var westSide = index < 4 == (index % 2 == 0);
            if (stoneNorthWest)
                return north ? westSide ? LordElement.Stone : LordElement.Wind : westSide ? LordElement.Dark : LordElement.Fire;
            return north ? westSide ? LordElement.Wind : LordElement.Stone : westSide ? LordElement.Fire : LordElement.Dark;
        }

        // MT 西內北、ST 東內南、H1 西外北、H2 東外南、D1 西內南、D2 東內北、D3 西外南、D4 東外北〔攻略〕。
        private static readonly int[] TowerHome = { 1, 7, 0, 6, 3, 5, 2, 4 };

        /// <summary>
        /// 自己要踩的塔。中了光的人只能踩火或土；面前是風或暗時和同一距離的南北鄰居換。每一對恰好一人有光，一定換得成〔推論〕。
        /// </summary>
        internal static int TowerOf(int slot, bool stoneNorthWest, bool lightSupport)
        {
            var home = TowerHome[slot];
            var element = TowerElement(home, stoneNorthWest);
            var single = element == LordElement.Stone || element == LordElement.Fire;
            return single == (IsSupport(slot) == lightSupport) ? home : home ^ 2;
        }

        /// <summary>兩位補師都在時，<paramref name="slot"/> 的死亡宣告由誰解。<paramref name="doomed"/> 是踩暗塔的人。</summary>
        internal static int DispelHealer(int slot, int[] doomed)
        {
            if (slot == 2 || slot == 3)
                return slot;
            foreach (var healer in new[] { 2, 3 })
                if (doomed.Contains(healer))
                    return 5 - healer;
            return doomed.Length > 0 && slot == doomed.Min() ? 2 : 3;
        }

        internal static Vector2 TowerWaitSpot(int slot) => Tower(TowerHome[slot]);

        /// <summary>看完塔之後往前貼近首領，在自己平台的內緣等場地切換〔攻略：MMW〕。</summary>
        internal static Vector2 TowerGather(int slot)
            => Center + new Vector2(WestGroup(slot) ? -6.3f : 6.3f, IsSupport(slot) ? -1.2f : 1.2f);

        /// <summary>踩塔的站位：風塔站靠對岸那邊，暗塔站朝外那邊，其他站中間〔攻略〕。</summary>
        internal static Vector2 TowerSpot(int index, bool stoneNorthWest)
        {
            var tower = Tower(index);
            var west = index < 4;
            switch (TowerElement(index, stoneNorthWest))
            {
                case LordElement.Wind: return tower + new Vector2(west ? 2.3f : -2.3f, 0.25f);
                case LordElement.Dark: return tower + new Vector2(index % 2 == 0 == west ? -1.3f : 1.3f, 1.5f);
                default: return tower;
            }
        }

        // 塔型是「西北風、東北土」時的遠近扇站位，離平台邊緣太近的往內收〔推論〕。
        // 攻略影片 2174 秒只分職責、不分塔型：火土遠程在西平台北緣與東平台南緣，風塔落地後在西平台南、東平台北，暗塔與火土近戰在中線〔攻略〕MMW。
        // 2507～2520 秒的實戰是「西北土」，西平台遠程一樣走到北緣。
        private static readonly Vector2[] PortentSpots = Points(106.9f, 95.6f, 91.8f, 100, 84.5f, 91.3f, 94.6f, 100, 114.8f, 108.9f, 93.2f, 104.4f, 105.2f, 100.1f, 108, 100.1f);

        /// <summary>踩完塔之後引遠近扇的位置。</summary>
        internal static Vector2 PortentSpot(int tower, bool stoneNorthWest)
        {
            return PortentSpots[stoneNorthWest ? SameDuty[tower] : tower];
        }

        // 「西北土」的每座塔，對應到「西北風」時同一平台、同一種職責的塔。
        private static readonly int[] SameDuty = { 2, 0, 3, 1, 5, 7, 4, 6 };

        /// <summary>引扇的位置還在延遲土的範圍裡，要等石柱冒完才能過去。</summary>
        internal static bool PortentUnderStone(int tower, bool stoneNorthWest)
            => Enumerable.Range(0, 8).Any(other => TowerElement(other, stoneNorthWest) == LordElement.Stone
                && Vector2.Distance(Tower(other), PortentSpot(tower, stoneNorthWest)) < StoneRadius + 0.4f);

        /// <summary>重播時四人都站在自己那個偽人的外側：MT 組 A 或 4，ST 組 B 或 3〔攻略〕。</summary>
        internal static Vector2 DreamReplaySpot(int slot, bool cardinal)
        {
            var west = WestGroup(slot);
            if (cardinal)
                return west ? new Vector2(100, 84) : new Vector2(116.6f, 100);
            return new Vector2(87.8f, west ? 91.9f : 108.1f);
        }

        /// <summary>平台上躲剩下的扇形：打南北時站靠場中的一側，打東西時站分身的南北側。</summary>
        internal static Vector2 PlatformCutSpot(int slot, bool east, bool vertical)
            => Platform(east) + (vertical ? new Vector2(east ? -6.3f : 6.3f, 0) : new Vector2(0, WestGroup(slot) ? -6.5f : 6.5f));

        /// <summary>最後躲被吸走的扇形，原點是 (100, 92)〔FF Logs〕。</summary>
        internal static Vector2 LastCutSpot(bool west, bool vertical)
            => vertical ? LastCutter + new Vector2(west ? -8 : 8, 0) : LastCutter + new Vector2(0, 5.5f);

        // ── 終盤 ──
        internal static readonly (Vector2 Position, double Heading)[] FourClones = Enumerable.Range(0, 4)
            .Select(i => (Direction(i * 2, 10), HeadingTo(Direction(i * 2, 10), Center))).ToArray();

        internal static readonly (Vector2 Position, double Heading)[] EightClones = new[] { 0, 1, 2, 3 }
            .SelectMany(i => new[] { -5, 5 }.Select(side =>
            {
                var forward = Direction(i * 2, 10) - Center;
                return (Center + forward + new Vector2(forward.Y, -forward.X) * side / 10, HeadingTo(forward, Vector2.Zero));
            })).ToArray();

        /// <summary>
        /// 狂暴前八個分身再各自分裂：先轉 45°，再往左右分開，成為十六個〔實戰影片：由畫面上的位移方向量出，四個方向都相同〕。
        /// 依序對應 <see cref="EightClones"/>，每個給兩個位置。
        /// </summary>
        internal static readonly (Vector2 First, Vector2 Second, double Heading)[] SixteenClones = EightClones.Select((clone, i) =>
        {
            var outward = Vector2.Normalize(Direction(i / 2 * 2, 10) - Center);
            var side = new Vector2(outward.Y, -outward.X);
            var shift = Vector2.Normalize(side - outward) * 5;
            return (clone.Position + shift, clone.Position - shift, HeadingTo(side + outward, Vector2.Zero));
        }).ToArray();

        private static Vector2[] Points(params float[] values) => Enumerable.Range(0, values.Length / 2).Select(i => new Vector2(values[i * 2], values[i * 2 + 1])).ToArray();
    }
}
