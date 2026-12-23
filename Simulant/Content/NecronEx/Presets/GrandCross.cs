using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum GrandCrossFirst
    {
        Any, Supports, Dps
    }

    // 極 永恆黑暗殲滅戰的「大十字」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/GrandCrossData.cs。
    [PhaseSelectionOrder(16)]
    internal sealed class GrandCross : NecronPreset
    {
        public override string Name => "16 大十字";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "時間、塔與雷射的位置取自實戰的 ACT 記錄檔（四場）。\n\n" +
            "首領讀大十字（全體傷害），同時場地外圈出現月環；讀完後外圈被破壞，只剩中間半徑約 9 的圓形場地，走出去會摔落。\n" +
            "1. 全員先在場地中間引導黃圈（分兩批、各四人），自己那一批開始讀條後離開。\n" +
            "2. 場外有兩對青之魂塊順時針旋轉，每一對之間的連線就是雷射的預告；轉到定位後沿著連線發射，穿過場地中心。兩對的速度不同，共發射五次。\n" +
            "3. 兩輪「分散＋踩塔」：一輪點名坦克與治療、另一輪點名 DPS（先後隨機）。沒被點名的那一組各踩一座塔，被點名的人身上有分散圈，不能進塔。\n" +
            "   站位固定：MT 北、ST 東、H1 西、H2 南、D1 西北、D2 東北、D3 西南、D4 東南；踩塔時站進塔裡，分散時站同一個方位靠外。\n" +
            "4. 兩輪結束後回場地中間再引導兩批黃圈，然後到斜點貼邊應付最後的十字：橫向與縱向各一道，全員都會被打到，" +
            "實戰的傷害隨距離衰減；模擬器不算傷害量，離場地中線 4 以內記一次警告。\n\n" +
            "推論或不確定的部分：最後十字算「太近」的距離、黃圈兩批各點哪四個人（這裡是坦克與治療一批、DPS 一批）。" +
            "大十字期間以月環標示半徑 9 的場地邊界，長方形地板仍會保留；魂塊的旋轉是每 0.1 秒更新一次位置，可能不如實戰平順。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<GrandCrossFirst>(nameof(First), "第一輪點名（分散）的是", GrandCrossFirst.Any, new Map<GrandCrossFirst>
            {
                [GrandCrossFirst.Any] = "隨機",
                [GrandCrossFirst.Supports] = "坦克與治療（DPS 先踩塔）",
                [GrandCrossFirst.Dps] = "DPS（坦克與治療先踩塔）"
            })
        };

        [SimOption] public GrandCrossFirst First { get; set; }

        // 輔助施法者的分配。同一個施法者同時只能有一個讀條，所以讀條時間重疊的技能要用不同的施法者
        // （記錄檔中兩批黃圈、塔、雷射也是各用各的）：
        // 0–3 第一、三批黃圈與分散圈；4–7 塔、最後的十字、月環；8–11 第二、四批黃圈；12 雷射。
        private const int FirstTowerHelper = 4;
        private const int DonutHelper = 7;
        private const int SecondPuddleHelper = 8;
        private const int LaserHelper = 12;
        private const int HelperCount = 13;
        private const double PollSeconds = 0.15;
        private const double OrbsLeaveAt = 36.0;
        private const double RestoreAt = 43.5;
        private bool _supportsFirst;
        private bool _firstPuddleSupports;
        private bool _rotated;
        /// <summary>四個魂塊：第一對的兩個、第二對的兩個。</summary>
        private SimActor[] _orbs = new SimActor[4];
        /// <summary>各個魂塊上一次送出的目的地，以及是否已經送過停下的封包。</summary>
        private readonly Vector2?[] _orbSent = new Vector2?[4];
        private readonly bool[] _orbStopped = new bool[4];
        private readonly Vector2?[] _target = new Vector2?[8];
        private readonly Vector2[][] _puddles = new Vector2[4][];

        /// <summary>串接時場地由後面的中子環恢復，這裡不恢復。</summary>
        internal bool KeepArenaBroken;

        protected override double OpeningLeadIn => 3;

        public GrandCross() : base(HelperCount)
        {
        }

        protected override void PrepareExercise()
        {
            _supportsFirst = First == GrandCrossFirst.Any ? Random.Next(2) == 0 : First == GrandCrossFirst.Supports;
            _firstPuddleSupports = Random.Next(2) == 0;
            _rotated = Random.Next(2) == 0;
            Array.Clear(_target, 0, _target.Length);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(GrandCrossData.Center, 2.5f);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static float HeadingToCenter(Vector2 from) => (float)from.HeadingTo(GrandCrossData.Center);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim($"大十字：第一輪點名{(_supportsFirst ? "坦克與治療" : " DPS")}；第一批黃圈點{(_firstPuddleSupports ? "坦克與治療" : " DPS")}；" +
                        $"雷射的起始方位為第 {(_rotated ? 2 : 1)} 種。");
                    CastBoss(ActionId.大十字, GrandCrossData.CastShown);
                    CastGround(DonutHelper, ActionId.大十字_月環, GrandCrossData.Center, GrandCrossData.CastShown);
                    MoveAll(slot => Spot(GrandCrossData.Center, 1.5f), 5.5, 6.2, urgent: true);
                }, "大十字讀條，全員到場地中間")
                .At(GrandCrossData.CastEffectAt, () =>
                {
                    Raidwide(ActionId.大十字);
                    Run(Avoid("大十字的月環", ActionId.大十字_月環, GrandCrossData.Center, DonutHelper,
                        ActionArea.Donut(GrandCrossData.ArenaRadius, GrandCrossData.DonutOuterRadius), severity: MechanicFailureSeverity.Warning));
                }, "大十字全體傷害與月環結算")
                .At(GrandCrossData.ArenaBreaksAt, BreakArena, "場地外圈被破壞")
                .At(GrandCrossData.OrbsAppearAt - 0.3, SpawnOrbs, "生成青之魂塊")
                .At(OrbsLeaveAt, RemoveOrbs, "青之魂塊消失")
                .At(GrandCrossData.CrossCastAt, () =>
                {
                    for (var i = 0; i < GrandCrossData.CrossCasters.Length; i++)
                        CastFromHelper(FirstTowerHelper + i, ActionId.大十字_十字, GrandCrossData.CrossCasters[i], GrandCrossData.CrossHeadings[i],
                            GrandCrossData.CrossCastShown);
                }, "最後的十字讀條")
                .At(GrandCrossData.CrossAt, ResolveCross, "最後的十字結算")
                .At(RestoreAt, () =>
                {
                    if (!KeepArenaBroken)
                        RestoreArena();
                }, "場地恢復")
                .At(RestoreAt + 1, Complete, "大十字結束");

            for (var i = 0; i < GrandCrossData.PuddleCastAt.Length; i++)
            {
                var index = i;
                timeline
                    .At(GrandCrossData.PuddleCastAt[index], () => CastPuddles(index), $"第 {index + 1} 批黃圈讀條")
                    .At(GrandCrossData.PuddleCastAt[index] + GrandCrossData.PuddleDelay, () => ResolvePuddles(index), $"第 {index + 1} 批黃圈結算");
            }

            for (var i = 0; i < 2; i++)
            {
                var round = i;
                timeline
                    .At(GrandCrossData.RoundStartAt[round], () => StartRound(round), $"第 {round + 1} 輪：點名分散，塔出現")
                    .At(GrandCrossData.RoundAt[round], () => ResolveRound(round), $"第 {round + 1} 輪：分散與踩塔結算");
            }

            AddLasers(timeline, GrandCrossData.PairA, true);
            AddLasers(timeline, GrandCrossData.PairB, false);

            for (var time = GrandCrossData.FirstTetherAt - GrandCrossData.OrbMoveInterval; time < OrbsLeaveAt; time += GrandCrossData.OrbMoveInterval)
                timeline.At(time, UpdateOrbs, "青之魂塊移動");
            for (var time = 6.3; time < GrandCrossData.CrossAt; time += PollSeconds)
                timeline.At(time, Direct, "大十字走位");
            return timeline;
        }

        // ── 場地 ──

        /// <summary>重播從之後的段落接續、場地還是被破壞的狀態時，由流程補上（繁中服分支，重播跳轉）。</summary>
        internal void BreakArenaForReplaySeek() => BreakArena();

        private void BreakArena()
        {
            ArenaBroken = true;
            OverrideArena(position => !GrandCrossData.InArena(position, -ArenaData.FallTolerance),
                position => GrandCrossData.InArena(position, ArenaData.IdleEdgeMargin));
            // 〔記錄檔〕先收到副本指令 0、2，接著才是首領模型狀態 4。
            SendDirector(GrandCrossData.ArenaCommand, GrandCrossData.BreakArguments);
            Boss.ActorControl(ActorControlCategory.SetModelState, GrandCrossData.BossModelState);
            SetGrandCrossFloor(true);
        }


        // ── 旋轉的雷射 ──

        private void SpawnOrbs()
        {
            _orbs = new SimActor[4];
            Array.Clear(_orbSent, 0, _orbSent.Length);
            Array.Clear(_orbStopped, 0, _orbStopped.Length);
            var orbs = _orbs;
            for (var i = 0; i < orbs.Length; i++)
            {
                var index = i;
                var position = OrbPosition(index, GrandCrossData.OrbsAppearAt);
                SpawnMechanicActor(index < 2 ? Scene.LaserOrbBaseIdA : Scene.LaserOrbBaseIdB, Scene.SoulOrbNameId, position,
                    HeadingToCenter(position), actor => orbs[index] = actor);
            }
        }

        /// <summary>第 index 個魂塊（0、1 為第一對，2、3 為第二對；每對的第二個在第一個的正對面）在時間 time 的位置。</summary>
        private Vector2 OrbPosition(int index, double time)
        {
            var pairA = index < 2;
            var angle = GrandCrossData.OrbAngle(pairA ? GrandCrossData.PairA : GrandCrossData.PairB,
                GrandCrossData.StartAngle(pairA, _rotated), time) + (index % 2 == 0 ? 0 : 180);
            return GrandCrossData.At(angle, GrandCrossData.OrbDistance);
        }

        /// <summary>
        /// 送出魂塊的移動封包，做法同記錄檔：每隔一小段時間告訴客戶端下一個位置，由客戶端平順地移過去。
        /// （原本每 0.1 秒直接改位置，畫面上是一格一格跳。）目的地取下一次送封包時應該在的位置，魂塊才不會落後。
        /// </summary>
        private void UpdateOrbs()
        {
            for (var i = 0; i < _orbs.Length; i++)
            {
                var actor = _orbs[i];
                if (actor == null || !actor.IsActive)
                    continue;

                var pairA = i < 2;
                var position = OrbPosition(i, Now + GrandCrossData.OrbMoveInterval);
                var from = _orbSent[i] ?? OrbPosition(i, Now);
                if (Vector2.Distance(from, position) < 0.02f)
                {
                    // 停下來時送一次停止的封包，之後不重複送。
                    if (_orbSent[i].HasValue && !_orbStopped[i])
                        actor.ActorMove(new Vector3(position, 0), HeadingToCenter(position),
                            pairA ? GrandCrossData.OrbStopSpeedA : GrandCrossData.OrbStopSpeedB);
                    _orbStopped[i] = true;
                    continue;
                }

                _orbSent[i] = position;
                _orbStopped[i] = false;
                actor.ActorMove(new Vector3(position, 0), (float)from.HeadingTo(position),
                    pairA ? GrandCrossData.OrbMoveSpeedA : GrandCrossData.OrbMoveSpeedB);
            }
        }

        private void RemoveOrbs()
        {
            for (var i = 0; i < _orbs.Length; i++)
            {
                var actor = _orbs[i];
                _orbs[i] = null;
                if (actor != null && actor.IsActive)
                    Arena.EntityManager.Delete(actor);
            }
        }

        private void AddLasers(SimTimeline timeline, GrandCrossData.Pair pair, bool pairA)
        {
            var first = pairA ? 0 : 2;
            var tether = pairA ? GrandCrossData.TetherA : GrandCrossData.TetherB;
            for (var i = 0; i < pair.Fires; i++)
            {
                var index = i;
                timeline
                    .At(GrandCrossData.TetherTime(pair, index), () =>
                    {
                        // 兩個魂塊之間的連線就是雷射的預告線，每一輪開始旋轉時重新連一次。
                        if (_orbs[first] != null && _orbs[first + 1] != null)
                            _orbs[first + 1].TetherTo(_orbs[first], tether);
                    }, $"{(pairA ? "第一對" : "第二對")}魂塊連線並開始旋轉")
                    .At(GrandCrossData.FireTime(pair, index), () => ResolveLaser(pairA, index), $"{(pairA ? "第一對" : "第二對")}雷射發射");
            }
        }

        private void ResolveLaser(bool pairA, int index)
        {
            var pair = pairA ? GrandCrossData.PairA : GrandCrossData.PairB;
            var angle = GrandCrossData.FireAngle(pair, GrandCrossData.StartAngle(pairA, _rotated), index);
            var origin = GrandCrossData.At(angle, GrandCrossData.OrbDistance);
            Run(Avoid($"{(pairA ? "第一對" : "第二對")}雷射第 {index + 1} 次", ActionId.大十字_雷射, origin, LaserHelper,
                ActionArea.Rectangle(GrandCrossData.LaserLength, GrandCrossData.LaserWidth), HeadingToCenter(origin), MechanicFailureSeverity.Warning));
        }

        // ── 黃圈 ──

        private IEnumerable<int> Group(bool supports)
            => Enumerable.Range(0, Arena.Party.Count).Where(slot => GrandCrossData.IsSupport(slot) == supports && IsAlive(slot));

        private void CastPuddles(int index)
        {
            // 四批依序是：開頭兩批、結尾兩批；每一階段先點一組、再點另一組。
            var supports = (index % 2 == 0) == _firstPuddleSupports;
            var targets = Group(supports).ToArray();
            _puddles[index] = targets.Select(slot => Arena.Party[slot].Pos).ToArray();
            for (var i = 0; i < _puddles[index].Length; i++)
                CastGround(PuddleHelper(index) + i, ActionId.大十字_黃圈, _puddles[index][i], GrandCrossData.PuddleCastShown);
        }

        /// <summary>每一階段的兩批黃圈讀條時間重疊（相隔 2 秒、各讀 2.7 秒），所以各用一組施法者。</summary>
        private static int PuddleHelper(int index) => index % 2 == 0 ? 0 : SecondPuddleHelper;

        private void ResolvePuddles(int index)
        {
            var positions = _puddles[index] ?? Array.Empty<Vector2>();
            Run(positions.Select((position, i) => (SimMechanic)Avoid($"第 {index + 1} 批黃圈", ActionId.大十字_黃圈, position, PuddleHelper(index) + i,
                ActionArea.Circle(GrandCrossData.PuddleRadius), severity: MechanicFailureSeverity.Warning)));
        }

        // ── 分散＋踩塔 ──

        private bool SupportsMarked(int round) => round == 0 ? _supportsFirst : !_supportsFirst;

        private void StartRound(int round)
        {
            var supportsMarked = SupportsMarked(round);
            foreach (var slot in Group(supportsMarked))
                Marker(slot, GrandCrossData.SpreadMarker);
            var towers = GrandCrossData.Towers(!supportsMarked);
            for (var i = 0; i < towers.Length; i++)
                CastGround(FirstTowerHelper + i, ActionId.放電, towers[i], GrandCrossData.TowerCastShown);
        }

        private void ResolveRound(int round)
        {
            var supportsMarked = SupportsMarked(round);
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var mechanics = new List<SimMechanic>();
            var marked = Group(supportsMarked).ToArray();
            for (var i = 0; i < marked.Length; i++)
            {
                var circle = Spread("大十字的分散圈", ActionId.大十字_分散, marked[i], GrandCrossData.SpreadRadius, i);
                circle.LockedSnapshot = snapshot;
                mechanics.Add(circle);
            }

            var towers = GrandCrossData.Towers(!supportsMarked);
            for (var i = 0; i < towers.Length; i++)
            {
                var index = i;
                var tower = towers[index];
                var name = $"放電的塔 <{tower.X:0.#}, {tower.Y:0.#}>";
                mechanics.Add(new AreaMechanic(name, ActionArea.Circle(GrandCrossData.TowerRadius), tower)
                {
                    LockedSnapshot = snapshot,
                    MinPlayers = 1,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        var helper = Helper(FirstTowerHelper + index, tower);
                        Strike(helper, ActionId.放電, helper, null, result.HitActors, 8, 0.6f);
                    },
                    Failed = result => Report(MechanicError.Rule(name, Array.Empty<int>(), "這座塔沒有人踩。"), result)
                });
            }
            Run(mechanics);
            foreach (var actor in AliveParty)
                actor.SetStatus(StatusId.魔法受傷加重, GrandCrossData.VulnerabilityDuration, 0, Boss);
        }

        // ── 最後的十字 ──

        private void ResolveCross()
        {
            // 實戰這一下全員都會被打到，傷害隨距離衰減（使用者說明）；演出照記錄檔由兩個施法者各打全員一次。
            // 模擬器不算傷害量，判定改成：離場地中線太近的人記一次警告。
            var band = ActionArea.Rectangle(100, GrandCrossData.CrossHalfWidth * 2);
            var mechanics = new List<SimMechanic>();
            for (var i = 0; i < GrandCrossData.CrossCasters.Length; i++)
            {
                var index = i;
                var name = index == 0 ? "最後的十字（縱向，離中線太近）" : "最後的十字（橫向，離中線太近）";
                mechanics.Add(new AreaMechanic(name, band, GrandCrossData.CrossBandOrigins[index])
                {
                    Heading = GrandCrossData.CrossHeadings[index],
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        var actor = Helper(FirstTowerHelper + index, GrandCrossData.CrossCasters[index], GrandCrossData.CrossHeadings[index]);
                        Strike(actor, ActionId.大十字_十字, actor, GrandCrossData.CrossHeadings[index], AliveParty, 8, 0.6f);
                    },
                    Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                        .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }
            Run(mechanics);
        }

        // ── 隊友的走位 ──

        private void Direct()
        {
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsSimulated(slot) || !IsAlive(slot))
                    continue;

                var destination = GrandCrossData.Position(slot, Now + 0.1, _supportsFirst, _firstPuddleSupports, _rotated);
                if (_target[slot].HasValue && Vector2.Distance(_target[slot].Value, destination) < 0.05f)
                    continue;
                _target[slot] = destination;
                Move(slot, Spot(destination, 0.25f), Now + 1.2, GrandCrossData.CrossAt + 1.5, urgent: true);
            }
        }
    }
}
