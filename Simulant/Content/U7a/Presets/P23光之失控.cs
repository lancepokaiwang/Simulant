using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum LightRampantStrategy
    {
        GreyNine,
        Mmw,
        // 繁中服分支新增：日野主流（Lily Doll 巨集）。
        Jp
    }

    internal enum LightRampantAssignment
    {
        // 八人有两名光锤点名，自身全随机时仍保留四分之一的概率。
        [RandomEnum(Hammer, Chain, Chain, Chain)]
        Random,
        Hammer,
        Chain
    }

    [PhaseSelectionOrder(2.3)]
    internal sealed class P23光之失控 : U7aPreset
    {
        private readonly IcePuddles _icePuddles = new IcePuddles();

        public override PhaseData Phase => Scene.P2;
        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(_initialBossPosition, InitialBossHeading, lightForm: true, ready: ready);

        public override string Name => "P2-3 光之失控";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description =>
            "從鏡中奇遇的分散分攤開始，Boss 跳回場中，八方預站位時需站在目標圈上。\n" +
            "光分攤不應主動迎接其他人，所有點名應該均有能力在無衝刺的情況下就位。\n" +
            "無連線兩人分開放圈，連線六人踩塔。四人分攤並躲兩輪光球，2 層光踩中央塔，再處理放逐和光之波動。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<LightRampantStrategy>(nameof(Strategy), "光之暴走解法",
                LightRampantStrategy.GreyNine, new Map<LightRampantStrategy>
                {
                    [LightRampantStrategy.GreyNine] = "斜向六角星　（MMW / 灰九）",
                    [LightRampantStrategy.Mmw] = "南北向六角星（MMW，THD）",
                    [LightRampantStrategy.Jp] = "日野（南北向六角星，踩塔 153／426）"
                }, hint:
                    "· 斜向六角星（灰九）\n" +
                    "　初始正八方站位，以正北為起點，順時針為 MT、D4、ST、D2、H2、D1、H1、D3\n" +
                    "　六名連線玩家依次踩 C、1、2、4、3、A\n\n" +
                    "· 南北向六角星（THD）\n" +
                    "　初始斜八方站位，以西偏北為起點，順時針為 MT、ST、H1、H2、D4、D3、D2、D1\n" +
                    "　六名連線玩家依次踩 1、C、2、4、A、3\n\n" +
                    "· 日野（繁中版新增，依 Lily Doll 巨集）\n" +
                    "　初始繞首領站一圈，北半西到東為 H1、H2、MT、ST，南半西到東為 D1、D2、D3、D4\n" +
                    "　連線的六人依 H1、H2、MT、ST、D4、D3、D2、D1 的順序編為 1 到 6 號，依次踩西北、南、東北、西南、北、東南的塔\n" +
                    "　（塔由西到東：北排 1、5、3，南排 4、2、6；塔的位置與南北向六角星相同）\n" +
                    "　放光圈的兩人依 H1 H2 MT ST D1 D2 D3 D4 的優先順序，前面的在 1 號點（東北）前、後面的在 3 號點（西南）前放第一個光圈（離場中約 3.5 米）\n" +
                    "　第二個往場外貼著第一個圈放，第三、四個順時針貼著前面的圈盡量靠內，第五個稍微往外，再往 A／C 附近的集合點走\n" +
                    "　第二次強放逐的分攤在 DPS 的斜點：MT／D3 西北、H2／D4 東北、H1／D1 西南、ST／D2 東南"),
            new ComboBoxOption<LightRampantAssignment>(nameof(Assignment), "初始點名",
                LightRampantAssignment.Random, new Map<LightRampantAssignment>
                {
                    [LightRampantAssignment.Random] = "隨機",
                    [LightRampantAssignment.Hammer] = "放光圈",
                    [LightRampantAssignment.Chain] = "連線"
                })
        };

        private Vector2 _initialBossPosition;
        private Func<int, SimPosition> _initialPartyPositions;

        [SimOption] public LightRampantStrategy Strategy { get; set; }
        [SimOption] public LightRampantAssignment Assignment { get; set; }
        protected override double OpeningLeadIn => 1.19;

        // 繁中服分支：串接在「P2 完整」裡時，首領實際停在鏡中奇遇結束的位置，回場的面向以當時的位置為準。
        private float InitialBossHeading => Embedded && Vector2.Distance(Scene.Shiva.Pos, Center) > 0.5f
            ? (float)Scene.Shiva.Pos.HeadingTo(Center)
            : (float)_initialBossPosition.HeadingTo(Center);

        public P23光之失控() : base(8, 9707)
        {
        }

        protected override void PrepareExercise()
        {
            AssignPositions(Random, Strategy);
            _spread = Random.Next(2) == 0;
            var mirrors = new MirrorLayout(Random, ExerciseDirection.Random, RedMirrorAssignment.RangedLeft);
            _initialBossPosition = Vector2.Lerp(Center, MirrorLayout.MirrorPosition(mirrors.NearRed), 0.6f);
            _initialPartyPositions = mirrors.BanishPositions(强放逐.Partners, _initialBossPosition, 0);
        }

        // 单独练习时没有上一轮的首领状态，取近红镜方向的代表位置，并使用分散的最小间距。
        protected override SimPosition InitialPartyPosition(int slot)
            => ArenaArea(Center, _initialPartyPositions(slot).Midpoint());

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-1.19, () =>
            {
                Scene.SetTankTarget(Scene.Shiva);
                var hold = Math.Max(0, -Now);
                for (var slot = 0; slot < Scene.Party.Count; slot++)
                    if (IsSimulated(slot))
                        Scene.Party[slot].SuspendBehavior(hold);
            }, "冰巫女仇恨及放逐站位");
            // 先播放冰巫女的回场动作，再于读条前 0.542 秒同步落点。
            ScheduleAtOrNow(-1.182, () => ShivaActions.StartJump(Scene.Shiva, Center, InitialBossHeading), "冰巫女跳回場中");
            ScheduleAtOrNow(-0.542, () => ShivaActions.FinishJump(Scene.Shiva, Center, InitialBossHeading), "冰巫女回場落地");
            ScheduleAtOrNow(-0.238, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
        }

        protected override void OnStop()
        {
            try
            {
                CancelChains();
                // 繁中服分支（2026-12-20）：中途停止時也結束光錘的換對象（全程的下一個階段另有 token 檢查）。
                ClearIncomingTargetSwap();
            }
            finally
            {
                base.OnStop();
            }
        }

        internal const float PositionTolerance = 2;
        internal const float DefaultOpeningRadius = 6;
        internal const float HammerTolerance = 1;
        internal const float StackTolerance = 1;
        internal const float PuddleRadius = 6;
        private const float OuterTowerRadius = 16;
        private const float ArenaLimit = 19.95f;
        // 半径六米时离线核算的容差，最近的非邻边仍比最长的邻边多约 0.15 米。
        private const float OpeningRadialTolerance = 1.05f;
        private static readonly double OpeningAngularTolerance = 6.2.Deg();
        internal static readonly int[] PartySlots = Enumerable.Range(0, 8).ToArray();
        private static readonly int[] GreyNineInitDir16 = P2SpreadDir8.Select(dir8 => 2 * dir8).ToArray();
        private static readonly int[] MmwInitDir16 = { 3, 1, 15, 13, 5, 7, 9, 11 };
        private static readonly int[] GreyNineChainPrio = { 0, 7, 1, 5, 3, 4, 2, 6 };
        private static readonly int[] MmwChainPrio = { 0, 1, 2, 3, 7, 6, 5, 4 };
        private static readonly int[] GreyNineHammerPrio = { 4, 8, 1, 5, 3, 7, 2, 6 };
        private static readonly int[] MmwHammerPriority = { 4, 6, 8, 7, 2, 1, 3, 5 };
        private static readonly int[] GreyNineTowerOrder = { 5, 1, 3, 0, 4, 2 };
        private static readonly int[] MmwTowerOrder = { 4, 0, 3, 1, 5, 2 };
        // ── 日野（繁中服分支新增）──
        // 依日野巨集與其中文解說：「固定踩塔順序 153／426，H1 固定 1 號，從 H1→H2→MT 開始編號，如此 D1 固定 6 號」。
        // 編號順序 H1 H2 MT ST D4 D3 D2 D1 就是繞場一圈的順序，塔的對應（1 西北、2 南、3 東北、4 西南、5 北、6 東南）
        // 和上面的南北向六角星完全相同，所以塔的表沿用 MmwTowerOrder，只有 TH 的先後不同。
        // 初始站位：北半西到東 H1 H2 MT ST，南半西到東 D1 D2 D3 D4（解說頁建議繞首領站成一圈）。
        private static readonly int[] JpInitDir16 = { 15, 13, 3, 1, 5, 7, 9, 11 };
        private static readonly int[] JpChainPrio = { 2, 3, 0, 1, 7, 6, 5, 4 };
        // 放光圈的兩人「根據優先級在南北待機」，優先級取巨集的「北／西← H1 H2 MT ST D1 D2 D3 D4 →南／東」。
        private static readonly int[] JpHammerPrio = { 3, 4, 1, 2, 5, 6, 7, 8 };
        // 第二次強放逐：巨集「X 字分攤 MT／D3、H2／D4、H1／D1、ST／D2」，在 DPS 所在的斜點處理。
        private static readonly int[] JpBanishPartners = { 6, 5, 4, 7, 2, 1, 0, 3 };
        // 日野的基本散開：MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北。
        private static readonly int[] JpSpreadDir8 = { 0, 4, 2, 6, 3, 5, 1, 7 };
        private bool _jp;
        private static readonly Vector2[] Trail =
        {
            new Vector2(-8, 0), new Vector2(-5, -6), new Vector2(1.33f, -8),
            new Vector2(7.66f, -10), new Vector2(14, -12)
        };
        // 日野：使用者說明的放法（1、3 號點前起跑，第二個貼著第一個圈往外，之後順時針貼著前面的圈盡量靠內），
        // 路線與數值來源見 LightRampantData（使用者回報，2026-12-12、2026-12-13）。原作者路線起點在北北東／南南西，與 1、3 號點差 15 度。
        private static readonly Vector2[] JpTrail = LightRampantData.JpTrail;
        private int[] _initialDir16;
        private int[] _chainPriority;
        private int[] _hammerPriority;
        private int[] _towerOrder;
        private readonly int[] _sides = new int[8];
        private int _rotationSteps;

        internal int[] Baits { get; private set; }
        internal int[] Chain { get; private set; }
        internal int[] TowerPlayers { get; private set; }
        internal int[] Weights { get; private set; }
        internal int[] InitialStacks { get; private set; }
        internal int[] CenterPlayers { get; private set; }
        internal int FirstOrbParity { get; private set; }

        internal void AssignPositions(Random random, LightRampantStrategy strategy = LightRampantStrategy.GreyNine)
        {
            _jp = strategy == LightRampantStrategy.Jp;
            var mmw = strategy == LightRampantStrategy.Mmw || _jp;
            _initialDir16 = _jp ? JpInitDir16 : mmw ? MmwInitDir16 : GreyNineInitDir16;
            _rotationSteps = mmw ? 1 : 0;
            _chainPriority = _jp ? JpChainPrio : mmw ? MmwChainPrio : GreyNineChainPrio;
            _hammerPriority = _jp ? JpHammerPrio : mmw ? MmwHammerPriority : GreyNineHammerPrio;
            _towerOrder = mmw ? MmwTowerOrder : GreyNineTowerOrder;
            FirstOrbParity = random.Next(2) ^ _rotationSteps;
        }

        internal (int Slot, int Other, int Previous, int Next)? AssignOpening(PartySnapshot snapshot, Vector2 center,
            Random random, int self, LightRampantAssignment assignment)
        {
            var positions = PartySlots.Select(slot => snapshot.Get(slot).Position).ToArray();
            // 从攻略首位的扇区边界开始按实际角度顺时针排八人，首尾也是相邻的一对。
            var startHeading = (_initialDir16[_chainPriority[0]] + 1).Dir16ToRad();
            var order = PartySlots.OrderBy(slot => Mod(startHeading - center.HeadingTo(positions[slot]), π2)).ToArray();

            var error = FindOpeningError(order, positions);
            if (error.HasValue)
            {
                // 先保留导致纠正的 A → B，再从 B 起每一步选最近的未入环者。等距时沿用原八方顺序。
                var (slot, other, _, _) = error.Value;
                var remaining = order.Where(member => member != slot && member != other).ToList();
                order[0] = slot;
                order[1] = other;
                for (var i = 2; i < order.Length; i++)
                {
                    var previous = positions[order[i - 1]];
                    var next = remaining.OrderBy(member => Vector2.DistanceSquared(previous, positions[member])).First();
                    order[i] = next;
                    remaining.Remove(next);
                }
            }

            // 八人顺序确定后才抽光锤。自身设置只约束是否被抽中，其他名额仍在剩余玩家中随机。
            assignment = assignment.ResolveRandom(random);
            var available = order.Where(slot => slot != self).ToList();
            var baits = new List<int>(2);
            if (assignment == LightRampantAssignment.Hammer)
                baits.Add(self);
            while (baits.Count < 2)
            {
                var index = random.Next(available.Count);
                baits.Add(available[index]);
                available.RemoveAt(index);
            }
            Baits = baits.OrderBy(slot => _hammerPriority[slot]).ToArray();
            // 日野：優先級高的在 1 號點（東北）起跑、低的在 3 號點（西南）起跑（使用者提供的攻略圖，2026-12-12）。
            // 第一個起跑點（JpTrail[0] 轉 60 度）在西南，所以日野反過來排。原本優先級高的在 3 號點，反了。
            if (_jp)
                Baits = Baits.Reverse().ToArray();
            Chain = order.Where(slot => !baits.Contains(slot)).ToArray();

            // 实际连线和重负沿重排后的顺序分配，队友踩塔和分组继续按配置的攻略优先级执行。
            var strategyChain = _chainPriority.Except(Baits).ToArray();
            TowerPlayers = _towerOrder.Select(index => strategyChain[index]).ToArray();
            for (var i = 0; i < strategyChain.Length; i++)
                _sides[strategyChain[i]] = ChainSide(i);
            for (var i = 0; i < Baits.Length; i++)
                _sides[Baits[i]] = i ^ 1;
            var weightIndex = random.Next(Chain.Length);
            Weights = new[] { Chain[weightIndex], Chain[(weightIndex + 1) % Chain.Length] }.OrderBy(Side).ToArray();

            InitialStacks = new int[8];
            foreach (var slot in Baits)
                InitialStacks[slot] = random.Next(1, 3);
            var remainingStacks = 6 - InitialStacks.Sum();
            foreach (var slot in Chain.OrderBy(_ => random.Next()).Take(remainingStacks))
                InitialStacks[slot] = 1;
            CenterPlayers = PartySlots.Where(slot => InitialStacks[slot] + (Chain.Contains(slot) ? 1 : 0) == 1).ToArray();
            return error;
        }

        internal int Side(int slot) => _sides[slot];

        private static int ChainSide(int index) => (index & 1) ^ 1;

        internal Vector2 InitialOffset(int slot) => PolarDir16(DefaultOpeningRadius, _initialDir16[slot]);

        internal SimPosition OpeningArea(Vector2 center, int slot, float radius)
        {
            var radial = OpeningRadialTolerance * Math.Min(1, radius / DefaultOpeningRadius);
            return SimPosition.AnnularSector(center, radius, _initialDir16[slot].Dir16ToRad(), radial, OpeningAngularTolerance);
        }

        internal (double Degrees, float Metres)? CheckSelfOpening(Vector2 center, Vector2 position, int slot, float radius)
        {
            var degrees = AngleBetween(_initialDir16[slot].Dir16ToRad(), center.HeadingTo(position)).ToDeg();
            var metres = Distance(center, position) - radius;
            if (degrees > 22.5 || Math.Abs(metres) > PositionTolerance)
                return (degrees, metres);
            return null;
        }

        private static (int Slot, int Other, int Previous, int Next)? FindOpeningError(int[] order, Vector2[] positions)
        {
            for (var i = 0; i < order.Length; i++)
            {
                var slot = order[i];
                var previous = order[(i + order.Length - 1) % order.Length];
                var next = order[(i + 1) % order.Length];
                var origin = positions[slot];
                var other = -1;
                var nearest = float.PositiveInfinity;
                foreach (var member in order)
                {
                    if (member == slot || member == previous || member == next)
                        continue;
                    var distance = Vector2.DistanceSquared(origin, positions[member]);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        other = member;
                    }
                }
                // 与任一八方邻位的距离相比更短就纠正。按角度顺序检查，以首个违规者的最近非邻位为起点。
                var longerEdge = Math.Max(Vector2.DistanceSquared(origin, positions[previous]), Vector2.DistanceSquared(origin, positions[next]));
                if (nearest < longerEdge)
                    return (slot, other, previous, next);
            }
            return null;
        }

        internal static Vector2 TowerOffset(int dir6) => PolarDir6(OuterTowerRadius, dir6);

        private int TowerSide(int tower) => ChainSide(_towerOrder[tower]);

        internal int? StackViaTower(int tower)
        {
            // 放圈轴线两端的远塔先经过分摊同侧的相邻塔。
            if ((tower - _rotationSteps) % 3 != 0)
                return null;

            var adjacent = (tower + 1) % 6;
            return TowerSide(tower) == TowerSide(adjacent) ? adjacent : (tower + 5) % 6;
        }

        internal SimPosition OuterTowerArea(Vector2 center, int tower)
        {
            var heading = tower.Dir6ToRad();
            var stack = StackOffset(TowerSide(tower));
            var turn = Math.Sign(heading.RelAngleTo(stack.Heading()));
            // 沿场心半径 15.5 至 16 米的圆弧，朝分摊方向偏 12°，留 ±1.5° 容差。
            return SimPosition.AnnularSector(center, OuterTowerRadius - 0.25f, heading + turn * 12.Deg(),
                0.25f, 1.5.Deg());
        }

        internal Vector2 Rotate(Vector2 offset) => offset.RotateDir(_rotationSteps, 6);

        internal Vector2 HammerOffset(int side, int wave) => Rotate((_jp ? JpTrail : Trail)[wave] * (side == 0 ? 1 : -1));
        private Vector2 StackOffset(int side) => Rotate(new Vector2(side == 0 ? -18 : 18,
            FirstOrbParity == _rotationSteps ? -3.8f : 3.8f));

        internal SimPosition OrbSafeArea(Vector2 center, int side, bool afterFirst)
        {
            if (!afterFirst)
                return SimPosition.Ellipse(center + StackOffset(side), StackTolerance);

            var lateral = side == 0 ? -1 : 1;
            var south = FirstOrbParity == _rotationSteps;
            var depth = south ? 1 : -1;
            // 以东南侧为模板，在场边与光球的夹角略往内取圆心，向场内开 0–2 米的扇形。
            // 扇形离场心最多约 19.85 米，离第二波光球至少约 11.12 米。
            var origin = center + Rotate(new Vector2(lateral * 19.8f, depth * 1.4f));
            var dir12 = (south ? 6 : 0) - lateral * depth + 2 * _rotationSteps;
            return SimPosition.AnnularSector(origin, 1, dir12.Dir12ToRad(), 1, π / 12);
        }

        internal static SimPosition ArenaArea(Vector2 center, Vector2 position, float tolerance = PositionTolerance)
        {
            var limit = ArenaLimit - tolerance;
            if (Vector2.DistanceSquared(center, position) > limit * limit)
                position = center + Polar(limit, center.HeadingTo(position));
            return SimPosition.Ellipse(position, tolerance);
        }

        internal static Vector2 PuddleWaypoint(Vector2 start, Vector2 destination,
            IReadOnlyList<(Vector2 Center, float Radius)> circles)
        {
            if (Clear(start, destination, allowExit: true))
                return destination;

            var waypoint = start;
            var bestDistance = float.PositiveInfinity;
            foreach (var circle in circles)
                for (var dir16 = 8; dir16 < 8 + 16; dir16++)
                {
                    Consider(circle.Center + PolarDir16(circle.Radius + 1, dir16));
                    Consider(circle.Center + PolarDir16(circle.Radius + 3, dir16));
                }
            if (bestDistance < float.PositiveInfinity)
                return waypoint;

            // 暂时过不去时先走到圈外，残留消退后再继续。
            var direct = destination - start;
            var distanceLeft = direct.Length();
            if (distanceLeft == 0)
                return start;

            var directionToDestination = direct / distanceLeft;
            foreach (var circle in circles)
            {
                var offset = circle.Center - start;
                var projection = Vector2.Dot(offset, directionToDestination);
                var discriminant = circle.Radius * circle.Radius - offset.LengthSquared() + projection * projection;
                if (discriminant < 0)
                    continue;
                var halfChord = (float)Math.Sqrt(discriminant);
                if (projection + halfChord >= 0)
                    distanceLeft = Math.Min(distanceLeft, projection - halfChord - 0.05f);
            }
            return start + directionToDestination * Math.Max(0, distanceLeft);

            void Consider(Vector2 point)
            {
                var distance = Distance(start, point) + Distance(point, destination);
                if (distance >= bestDistance || point.LengthSquared() > ArenaLimit * ArenaLimit ||
                    !Clear(start, point, allowExit: true) || !Clear(point, destination, allowExit: false))
                    return;
                waypoint = point;
                bestDistance = distance;
            }

            bool Clear(Vector2 from, Vector2 to, bool allowExit)
            {
                var travel = to - from;
                var lengthSquared = travel.LengthSquared();
                foreach (var circle in circles)
                {
                    var offset = from - circle.Center;
                    var radiusSquared = circle.Radius * circle.Radius;
                    var outward = Vector2.Dot(offset, travel);
                    if (allowExit && offset.LengthSquared() < radiusSquared && outward >= 0 &&
                        Vector2.DistanceSquared(to, circle.Center) > radiusSquared)
                        continue;

                    var fraction = lengthSquared > 0 ? Math.Max(0, Math.Min(1, -outward / lengthSquared)) : 0;
                    if ((offset + travel * fraction).LengthSquared() <= radiusSquared)
                        return false;
                }
                return true;
            }
        }

        private const double AssignLightAt = 5.825;
        // 繁中服分支（2026-12-20）：首領傷害參考那一場（FruIncomingData 的計畫）光錘的兩人：MT（0）、H2（3）。
        // 〔FF Logs〕五下光流侵蝕都打在血量上限 236,295（MT）與 143,683（H2）的人身上；H2 光爆後剩 56,361，中央塔時補回約 14.4 萬。
        private static readonly int[] ReferenceHammerTargets = { 0, 3 };
        private const double FirstTowerHit = 16.154;
        private const double PowerfulLightAt = 21.883;
        private const double CenterTowerHit = 30.906;
        private const double CurseAt = 15.797;
        private const double LinksEnd = 24.821;
        // 两套解法共用这个距离阈值判定连线是否拉开。
        private const float ChainBreakDistance = 12;
        // 中央塔后强放逐：A 为 MT/D3，B 为 ST/D4，C 为 H2/D2，D 为 H1/D1。
        private static readonly int[] LightBanishPartners = { 6, 7, 4, 5, 2, 3, 0, 1 };
        private const int HammerRounds = 5;
        private static double HammerAt(int wave) => 12.873 + 1.553 * wave;
        private static double PuddleSpawnAt(int wave) => wave == HammerRounds - 1 ? 19.783 : 13.774 + 1.595 * wave;
        private static double PuddleFadeAt(int wave) => 23.537 + 1.545 * wave;
        private static double PuddleRemovalAt(int wave) => 26.548 + 1.599 * wave;
        private static readonly ActionArea TowerArea = ActionArea.Circle(4);
        private readonly SimActor[] _orbs = new SimActor[6];
        private readonly int[] _stacks = new int[8];
        private readonly Dictionary<uint, int> _towerCounts = new Dictionary<uint, int>();
        private bool _spread;
        private bool _chainsVisible;
        private int _chainWorld;
        private float _openingRadius;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddHammersAndOuterTowers(timeline);
            AddStacksAndOrbs(timeline);
            AddCenterTowerAndBanish(timeline);
            AddFinalWaves(timeline);
            timeline.At(44.5, Complete, "光之失控結束");
            return timeline;
        }

        private void AddOpening(SimTimeline timeline)
        {
            foreach (var time in new[] { 7.769, 37.136 })
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, πf, 90);
                CastFrom(Scene.Shiva, ActionId.光之失控, 4.7f, πf);
                Voice(Scene.Shiva, 8205524);
                var radius = Scene.Shiva.Entity.HitboxRadius;
                _openingRadius = radius >= 1.5f && !float.IsInfinity(radius) ? radius : DefaultOpeningRadius;
                MoveAll(slot => OpeningArea(Center, slot, _openingRadius), 4.7, AssignLightAt, urgent: true);
            }, "光之失控讀條及語音");
            timeline.At(4.971, () =>
            {
                Scene.Shiva.ExecuteActionEffect(ActionId.光之失控, Scene.Shiva, null, Scene.Party, 8, 3.1f);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                IncomingHit(ActionId.光之失控, AliveParty);
            }, "光之失控全屏傷害");
            timeline.At(AssignLightAt, AssignLight, "連線、光之錘、光之重負與初始層數");
            timeline.At(8.045, OpenOuterTowers, "外圈六塔出現");
            timeline.At(8.124, () => Play(Scene.Shiva, 4581), "冰巫女隱去");
        }

        private void AddHammersAndOuterTowers(SimTimeline timeline)
        {
            for (var i = 0; i < HammerRounds; i++)
            {
                var wave = i;
                timeline.At(HammerAt(wave), () => ResolveHammer(wave), "光錘點名及冰圈落點");
            }
            timeline.At(CurseAt, ActivateCurse, "連線轉為無盡光之束縛");
            timeline.At(16.064, () =>
            {
                for (var tower = 0; tower < 6; tower++)
                    Scene.PlayMapEffect(TowerMap(tower), 8, 4);
            }, "關閉六座外圈塔");
            timeline.At(FirstTowerHit, ResolveOuterTowers, "外圈六塔結算");
        }

        private void AddStacksAndOrbs(SimTimeline timeline)
        {
            timeline.At(16.549, () => SpawnOrbs(FirstOrbParity), "第一批三顆光球出現");
            timeline.At(19.353, () =>
            {
                CastOrbs(FirstOrbParity);
                SpawnOrbs(1 - FirstOrbParity);
            }, "第一批光球詠唱，第二批出現");
            timeline.At(PowerfulLightAt, ResolvePowerfulLight, "兩組四人光之重負分攤");
            timeline.At(22.398, () => CastOrbs(1 - FirstOrbParity), "第二批光球詠唱");
            timeline.At(24.327, () => ResolveOrbs(FirstOrbParity), "第一批光球爆炸");
            timeline.At(24.51, () => MoveAll(slot => OrbArea(slot, true), 26.8, 27.35, straight: true), "移動至第二批光球的貼邊安全區");
            timeline.At(LinksEnd, CancelChains, "詛咒連線消失");
            timeline.At(PuddleRemovalAt(0), () => DeleteOrbs(FirstOrbParity), "回收第一批光球");
            timeline.At(26.898, () => Play(Scene.Shiva, 7747), "冰巫女重新出現");
            timeline.At(27.341, () => ResolveOrbs(1 - FirstOrbParity), "第二批光球爆炸");
            timeline.At(27.38, MoveToCenterTower, "按實際層數進中央塔或在外待命");
            timeline.At(PuddleRemovalAt(2), () => DeleteOrbs(1 - FirstOrbParity), "回收第二批光球");
        }

        private void AddCenterTowerAndBanish(SimTimeline timeline)
        {
            timeline.At(22.829, () =>
            {
                Scene.PlayMapEffect(21, 2, 1);
                Scene.PlayMapEffect(22, 1, 4);
                WatchTower(21, Center, 30.824);
            }, "中央四人塔出現");
            timeline.At(30.824, () => Scene.PlayMapEffect(21, 8, 4), "關閉中央塔");
            timeline.At(CenterTowerHit, ResolveCenterTower, "中央四人塔結算");
            强放逐.Add(timeline, this, _spread, castAt: 29.116, effectAt: 34.093, circlesAt: 34.154,
                move: MoveForBanish, moveAt: 30.97, partners: Strategy == LightRampantStrategy.Jp ? JpBanishPartners : LightBanishPartners);
        }

        private void AddFinalWaves(SimTimeline timeline)
        {
            timeline.At(35.0, () => MoveAll(slot => Spot(Center + BanishOffset(slot, true), PositionTolerance), 40, 43.3), "八方分散準備光之波動");
            timeline.At(37.13, () => Scene.Shiva.SetTargetable(true), "冰巫女恢復可選中");
            timeline.At(37.223, () => CastFrom(Scene.Shiva, ActionId.光之海啸_读条, 4.7f), "光之波動讀條");
            timeline.At(42.208, () => Scene.Shiva.ExecuteActionEffect(ActionId.光之海啸_读条, Scene.Shiva, null, null, 1, 3.1f), "光之海嘯讀條結算");
            timeline.At(43.119, () =>
                Scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(Scene.Party), Center, 0, PartySlots, ActionId.光之海啸_失控扇形, (result, source) =>
                {
                    GrantStacks(result, source);
                    // 繁中服分支（2026-12-23）：〔記錄檔〕最後這八道也附加魔法受傷加重 1.96 秒（原本漏掉）。
                    RefreshStatus(result, StatusId.魔法受伤加重, 1.956f, source);
                })),
                "最後八道光之波動及光層");
            timeline.At(44.5, () =>
            {
                // 繁中服分支（2026-12-23）：〔記錄檔〕過量光留到 36 秒自然結束（絕對零度中途），原本在這裡就清掉。
                // 繁中服分支（2026-12-20）：光錘的換對象到這裡結束（見 AssignLight）。
                ClearIncomingTargetSwap();
            }, "光之失控結束");
        }

        private void AssignLight()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var error = AssignOpening(snapshot, Center, Random, Self, Assignment);
            Array.Copy(InitialStacks, _stacks, _stacks.Length);
            _chainsVisible = true;
            _chainWorld = _host.WorldGeneration;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                Scene.Party[slot].TetherTo(Scene.Party[Chain[(i + 1) % Chain.Length]], 110);
                Status(slot, StatusId.无尽光之锁, 10);
            }
            for (var slot = 0; slot < 8; slot++)
                if (_stacks[slot] != 0)
                    Status(slot, StatusId.过量光, 36, (ushort)_stacks[slot]);
            foreach (var target in Weights)
                Status(target, StatusId.强光之兆, 16);
            foreach (var slot in Baits)
                Icon(slot, 375);
            // 繁中服分支（2026-12-20，朋友回報 D4 被點光錘後在中央塔被打死）：首領傷害的假隊友照紀錄的對象補血，
            // 紀錄裡光錘是 MT、H2；把給他們的治療與護盾換給這一場實際被點的人（沒勾選首領傷害時不做事）。到「光之失控結束」為止。
            SwapIncomingTargets("光之暴走光錘", ReferenceHammerTargets, Baits);

            var self = Self;
            var deviation = CheckSelfOpening(Center, snapshot.Get(self).Position, self, _openingRadius);
            if (deviation.HasValue)
            {
                var (degrees, metres) = deviation.Value;
                SendOpeningMessage(FormattableString.Invariant(
                    $"自身初始站位不準確：\n角度偏差 {degrees:0}°，距目標圈 {metres:0.0} m"));
                MarkOffender(self);
            }
            if (error.HasValue)
            {
                // 先发完重排后的头标和连线，再进入现有的两秒失败保留。
                var (slot, other, previous, next) = error.Value;
                var reason = $"{Roles[slot]}與{Roles[other]}的距離小於{Roles[slot]}與八方鄰近者{Roles[previous]}和{Roles[next]}的距離";
                SendOpeningMessage("初始站位處理錯誤：\n" + reason);
                throw new SimMechanicFailedException("初始站位處理錯誤", reason, alreadyReported: true);
            }
            for (var side = 0; side < 2; side++)
                Move(Baits[side], HammerArea(side, 0), 12.2, HammerAt(0), urgent: true);
            Poll(0.15, WatchChains, "檢查永恆光連線距離");
        }

        private void SendOpeningMessage(string message)
        {
            _host.LogWarning(message);
            try
            {
                GameChat.SendEcho(message, playSound: true);
            }
            catch (Exception error)
            {
                _host.LogWarning("初始站位的聊天提示傳送失敗：" + error.Message);
            }
        }

        private static uint TowerMap(int tower) => (uint)(9 + (tower + 5) % 6);
        private static Vector2 TowerPosition(int tower) => Center + TowerOffset(tower);

        private void OpenOuterTowers()
        {
            Scene.Shiva.SetTargetable(false);
            for (var tower = 0; tower < 6; tower++)
            {
                var map = TowerMap(tower);
                var center = TowerPosition(tower);
                Scene.PlayMapEffect(map, 2, 1);
                Scene.PlayMapEffect(map + 6, 1, 4);
                Move(TowerPlayers[tower], OuterTowerArea(Center, tower), 10.7, FirstTowerHit);
                WatchTower(map, center, 16.064);
            }
        }

        private void WatchTower(uint map, Vector2 position, double until)
        {
            Poll(0.12, () =>
            {
                if (Now >= until)
                    return false;
                var count = Math.Min(4, PartySnapshot.Capture(Scene.Party).InArea(TowerArea, position).Count);
                if (_towerCounts.TryGetValue(map, out var previous) ? count != previous : count > 0)
                {
                    var low = count == 0 ? 1 : 1 << (count * 2 + 2);
                    Scene.PlayMapEffect(map, (ushort)(low * 2), (ushort)low);
                }
                _towerCounts[map] = count;
                return true;
            }, "重新整理塔內人數");
        }

        private void ResolveHammer(int wave)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var name = $"第 {wave + 1} 輪光錘引導";
            var area = ActionArea.Circle(PuddleRadius);
            Scene.Run(Baits.Select((slot, side) =>
            {
                var position = snapshot.Get(slot).Position;
                return new AreaCheck(name, area, position)
                {
                    LockedSnapshot = snapshot,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    // 两个圈半径相同，只需从一侧检查两名放圈者是否互相命中。
                    Rule = members => side == 0 && members.Any(member => member.Slot == Baits[1])
                        ? "兩名光錘點名玩家站得過近，互相吃到了對方的圈。" : null,
                    Failed = result => Report(MechanicError.Rule(name, Baits, result.Reason), result),
                    Visual = result =>
                    {
                        var helper = Scene.PlaceHelper(side + 6, position);
                        helper.ExecuteActionEffect(ActionId.光流侵蚀, Scene.Party[slot], 0, result.HitActors, 8, 1.6f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                        IncomingHit(ActionId.光流侵蚀, result.HitActors);
                        RefreshStatus(result, StatusId.魔法受伤加重, 0.956f, helper);
                        _icePuddles.Add(this, wave * 2 + side, position, PuddleRadius,
                            PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                    }
                };
            }));
            for (var side = 0; side < 2; side++)
            {
                var last = wave == HammerRounds - 1;
                var position = last ? OrbArea(Baits[side], false) : HammerArea(side, wave + 1);
                var next = last ? PowerfulLightAt : HammerAt(wave + 1);
                if (last && _jp)
                    MoveToStackViaEdge(side, position, next - 0.1, 24.49);
                else
                    Move(Baits[side], position, next - 0.1, last ? 24.49 : next, urgent: true);
            }
        }

        private void ActivateCurse()
        {
            if (!_chainsVisible)
                return;
            for (var i = 0; i < Chain.Length; i++)
            {
                var slot = Chain[i];
                ClearStatus(slot, StatusId.无尽光之锁);
                Status(slot, StatusId.无尽光之束缚, 9);
                Scene.Party[slot].TetherTo(Scene.Party[Chain[(i + 1) % Chain.Length]], 111);
            }
        }

        private bool WatchChains()
        {
            if (Now >= LinksEnd || !_chainsVisible)
                return false;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < Chain.Length; i++)
            {
                var first = Chain[i];
                var second = Chain[(i + 1) % Chain.Length];
                var dead = Scene.Party[first].Entity.Hp == 0 || Scene.Party[second].Entity.Hp == 0;
                if (!dead && (Now < CurseAt || Vector2.DistanceSquared(snapshot.Get(first).Position, snapshot.Get(second).Position)
                    >= ChainBreakDistance * ChainBreakDistance))
                    continue;
                Scene.GroundEffect(6, ActionId.光之束缚, snapshot.Get(first).Position, Scene.Party);
                ApplyDamageDown(PartySlots, Scene.Helpers[6]);
                CancelChains();
                Report(MechanicError.Rule("無盡光連線", new[] { first, second },
                    dead ? "連線玩家倒下，觸發光之束縛。" : "兩名相連玩家距離過近，觸發光之束縛。"));
                return false;
            }
            return true;
        }

        internal void CancelChains()
        {
            if (!_chainsVisible || _chainWorld != _host.WorldGeneration)
                return;
            foreach (var slot in Chain)
            {
                if (Scene.Party[slot].IsActive)
                    Scene.Party[slot].CancelTether();
                ClearStatus(slot, StatusId.无尽光之锁);
                ClearStatus(slot, StatusId.无尽光之束缚);
            }
            _chainsVisible = false;
        }

        private void ResolveOuterTowers()
        {
            Scene.Run(Enumerable.Range(0, 6).Select(tower =>
                ResolveTower(tower, TowerPosition(tower), new[] { TowerPlayers[tower] })));
            var hitAt = Origin + PowerfulLightAt;
            for (var tower = 0; tower < 6; tower++)
            {
                var slot = TowerPlayers[tower];
                if (!IsSimulated(slot))
                    continue;
                var destination = OrbArea(slot, false);
                var via = StackViaTower(tower);
                if (via.HasValue)
                    Scene.Party[slot].MoveForMechanic(destination, new[] { StackViaPoint(via.Value) }, hitAt, hitAt + 0.04);
                else
                    Move(slot, destination, PowerfulLightAt, PowerfulLightAt + 0.04, urgent: true);
            }
        }

        // 繁中服分支：日野的第五個圈在北、南附近（離場中 10.5 米），第五輪光錘（19.085 秒）時西北、東南塔的人正經過北、南塔，
        // 經過塔中心（16 米）會被擦到（模擬重播量到 5.5 米）。日野改經過同方向、離場中 18 米的場邊（見 LightRampantData）。
        private Vector2 StackViaPoint(int tower)
            => _jp ? Center + TowerOffset(tower) * (LightRampantData.JpSoakerViaRadius / OuterTowerRadius) : TowerPosition(tower);

        private AreaCheck ResolveTower(int helperIndex, Vector2 center, int[] expected)
        {
            var tower = HitArea(expected.Length == 1 ? "外圈光塔" : "中央四人塔", TowerArea, center, 0, result =>
            {
                Scene.GroundEffect(helperIndex, ActionId.侵蚀光, center, result.HitActors);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。外圈六塔與中央四人塔都是侵蝕光（40213）。
                IncomingHit(ActionId.侵蚀光, result.HitActors);
                if (result.Participants.Count < expected.Length)
                {
                    Scene.GroundEffect(helperIndex, ActionId.曝露光, center, Scene.Party);
                    if (!DeathOnFailure)
                        ApplyDamageDown(PartySlots, Scene.Helpers[helperIndex]);
                }
                GrantStacks(result, Scene.Helpers[helperIndex]);
            }, expected);
            // 漏塔已觸發曝露光，不能再當作四人分攤疊刻印。
            var failed = tower.Failed;
            tower.Failed = result =>
            {
                if (DeathOnFailure && result.Participants.Count < expected.Length)
                    ReportTowerFailure(result.DescribeFailure(tower.Name, expected)
                        .WithAttribution(expected.Except(result.Participants.Select(m => m.Slot))
                            .Concat(result.Participants.Select(m => m.Slot).Except(expected))), result, Scene.Helpers[helperIndex]);
                else
                    failed(result);
            };
            return tower;
        }

        private void GrantStacks(CheckResult result, SimActor source)
        {
            foreach (var player in result.Participants)
            {
                if (_stacks[player.Slot] >= 5)
                    continue;
                var stacks = ++_stacks[player.Slot];
                RefreshStatus(player.Slot, StatusId.过量光, 36, source, (ushort)stacks);
                if (stacks == 5)
                    ResolveLightsteep(player, source);
            }
        }

        private void ResolveLightsteep(PartyMemberSnapshot player, SimActor source)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hits = snapshot.InArea(ActionArea.FromAction(ActionId.过量光), player.Position);
            // 在层数增加的同刻将辅助施法者移到玩家脚下，随后以该玩家为主目标结算。
            Scene.Dummy(new Vector3(player.Position, 0), 0, actor =>
            {
                actor.ExecuteActionEffect(ActionId.过量光, player.Actor, 0, hits.Select(hit => hit.Actor), 8, 2.1f);
                actor.Despawn(2.1, "回收過量光輔助施法者");
            }, HelperNameId);
            ApplyDamageDown(hits.Select(hit => hit.Slot), source);
            Report(MechanicError.Rule("過量光", new[] { player.Slot }, "過量光疊到五層，以該玩家為中心爆炸。"));
        }

        // 繁中服分支：日野的圈一個貼著一個放，第一輪兩人也只相距 7 米，用較小的誤差（見 LightRampantData）。
        private SimPosition HammerArea(int side, int wave)
            => Spot(Center + HammerOffset(side, wave), _jp ? LightRampantData.JpDropTolerance : HammerTolerance);

        // 繁中服分支：日野放完最後一個圈，先經過場邊（A／C 附近）再去分攤，免得穿過對面那人第二個圈留下的冰圈（見 LightRampantData）。
        private void MoveToStackViaEdge(int side, SimPosition stack, double arrive, double hold)
        {
            var slot = Baits[side];
            if (IsSolo || !IsSimulated(slot) || !CanDirect(slot))
                return;
            var waypoint = Center + Rotate(LightRampantData.JpStackWaypointOffset * (side == 0 ? 1 : -1));
            Scene.Party[slot].MoveForMechanic(stack, new[] { waypoint }, Origin + arrive, Origin + hold);
        }

        private SimPosition OrbArea(int slot, bool afterFirst) => OrbSafeArea(Center, Side(slot), afterFirst);

        private void ResolvePowerfulLight()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            Scene.Run(Weights.Select(slot =>
            {
                var side = Side(slot);
                var position = snapshot.Get(slot).Position;
                var expected = Enumerable.Range(0, 8).Where(player => Side(player) == side).ToArray();
                var mechanic = HitArea("光之重負四人分攤", ActionArea.Circle(5), position, 0, result =>
                {
                    var helper = Scene.PlaceHelper(side + 6, position);
                    helper.ExecuteActionEffect(ActionId.光爆, Scene.Party[slot], 0, result.HitActors, 8, 2.1f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    IncomingHit(ActionId.光爆, result.HitActors);
                    死亡刻印.ApplyIfUnderfilled(result, 4, Scene.Shiva);
                    ClearStatus(slot, StatusId.强光之兆);
                    GrantStacks(result, helper);
                }, expected);
                mechanic.LockedSnapshot = snapshot;
                return (SimCheck)mechanic;
            }));
        }

        private void SpawnOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
            {
                var index = tower;
                var point = TowerPosition(index);
                Scene.SpawnMechanicActor(17826, 9318, 4355, 0xA55BFA, point, 0, actor => _orbs[index] = actor, visibleInEnemyList: true);
            }
        }

        private void CastOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                CastFrom(_orbs[tower], ActionId.爆炸_光球, 4.7f);
        }

        private void ResolveOrbs(int parity)
        {
            Scene.Run(Enumerable.Range(0, 6).Where(tower => tower % 2 == parity).Select(tower =>
            {
                var orb = _orbs[tower];
                return HitArea("光球爆炸", ActionArea.Circle(11), TowerPosition(tower), 0, result =>
                    orb.ExecuteActionEffect(ActionId.爆炸_光球, orb, 0, result.HitActors, 8, 2.1f), Array.Empty<int>());
            }));
        }

        private void DeleteOrbs(int parity)
        {
            for (var tower = parity; tower < 6; tower += 2)
                // 繁中服分支：淡出後再回收，不要瞬間消失。
                _orbs[tower].FadeAndDespawn();
        }

        private void MoveToCenterTower()
        {
            foreach (var slot in PartySlots)
            {
                var offset = _stacks[slot] == 2
                    ? BanishOffset(slot, true) * 0.17f
                    : new Vector2(Side(slot) == 0 ? -6.2f : 6.2f, (slot % 4 - 1.5f) * 0.8f);
                var position = Spot(Center + Rotate(offset), PositionTolerance);
                MoveAvoidingPuddles(slot, position, CenterTowerHit + 0.04, centerTower: _stacks[slot] == 2);
            }
        }

        private void MoveAvoidingPuddles(int slot, SimPosition area, double until, bool centerTower)
        {
            if (!IsSimulated(slot) || !Scene.Party[slot].IsActive || until <= Now)
                return;

            var actor = Scene.Party[slot];
            var destination = area.Sample(Random) - Center;
            // 繁中服分支（2026-12-17 使用者回報）：進塔的人落點被冰圈蓋住時，原本會在圈外等冰圈消失而趕不上，改站塔內沒被蓋住的地方
            // （見 LightRampantData.ClearTowerSpot）。在抽籤之後才換，不影響段落亂數的順序。
            if (centerTower)
                destination = LightRampantData.ClearTowerSpot(destination, _icePuddles.Active(Now)
                    .Select(puddle => (puddle.Center - Center, puddle.Radius + 0.15f)).ToArray());
            if (_jp && MoveAroundPuddle(slot, destination, until))
                return;
            actor.FollowForMechanic(() =>
            {
                var now = Now;
                var circles = _icePuddles.Active(now)
                    .Select(puddle => (puddle.Center - Center, puddle.Radius + 0.15f)).ToArray();

                return Center + PuddleWaypoint(actor.Pos - Center, destination, circles);
            }, Origin + until);
        }

        // 繁中服分支：日野的第五個圈在北、南附近（離場中 10.5 米，見 LightRampantData），從場邊去中央塔的其中一組直走會穿過它。
        // 上面的跟隨每一刻重新選繞路點，NPC 走到繞路點會先停下再起步（模擬重播量到約 0.4 秒），衝刺也只看到繞路點為止的距離；
        // 重播裡最晚 30.74 秒才進塔（30.906 秒結算）。出發時就有繞路點、而且從那裡能直走到終點的話，改用指定途經點的走位一次走完：
        // 轉彎不停，也按全程判斷要不要衝刺。這時冰圈都已出現、之後只會消失，所以出發時算好的路線一直有效。
        // 可以直走、或暫時過不去（要在圈外等）時照原作者的跟隨。
        private bool MoveAroundPuddle(int slot, Vector2 destination, double until)
        {
            if (IsSolo || !CanDirect(slot))
                return false;

            // 和上面的跟隨相同：圈加大 0.15 米。
            var circles = _icePuddles.Active(Now)
                .Select(puddle => (puddle.Center - Center, puddle.Radius + 0.15f)).ToArray();
            var waypoint = PuddleWaypoint(Scene.Party[slot].Pos - Center, destination, circles);
            if (!LightRampantData.IsDetour(waypoint, destination, circles))
                return false;

            Scene.Party[slot].MoveForMechanic(Center + destination, new[] { Center + waypoint }, Origin + until, Origin + until);
            return true;
        }

        private Vector2 BanishOffset(int slot, bool spread)
            => PolarDir8(spread ? 9.5f : 8, (_jp ? JpSpreadDir8 : P2SpreadDir8)[slot]);

        private void MoveForBanish(double arrive, double hold)
        {
            MoveAll(slot =>
            {
                // 國服：DPS 去搭檔 TH 的方位；日野：TH 去搭檔 DPS 的斜點。
                var target = _spread ? slot
                    : _jp ? (slot >= 4 ? slot : JpBanishPartners[slot])
                    : slot < 4 ? slot : LightBanishPartners[slot];
                var offset = BanishOffset(target, _spread);
                // 八人各有两米浮动，分散的相邻取样区域之间仍须留够五米。
                return Spot(Center + (_spread ? offset * (12 / 9.5f) : offset), PositionTolerance);
            }, arrive, hold, urgent: true);
        }

        private void ResolveCenterTower() => Scene.Run(ResolveTower(7, Center, CenterPlayers));
    }
}
