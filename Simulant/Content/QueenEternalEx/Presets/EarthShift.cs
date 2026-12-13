using Simulant.Content.QueenEternalEx.Data;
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

namespace Simulant.Content.QueenEternalEx.Presets
{
    // 極 永恆女王殲滅戰：土之虛景（繁中服分支新增）。時間與站位取自 ACT 記錄檔（第二次通關），範圍形狀參考 BossMod。
    [PhaseSelectionOrder(3)]
    internal sealed class EarthShift : QueenPreset
    {
        public override string Name => "3 土之虛景";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增。時間與站位取自實戰的 ACT 記錄檔（兩次通關），從虛景切換（土）到世界破碎。\n\n" +
            "場地變成東西兩個平台，其他地方大家飄在空中。MT 組在西平台、ST 組在東平台。\n\n" +
            "八座塔（半徑 2）：一人一座，沒人踩的塔會大爆炸滅團。踩塔前先躲合法武力的兩段半場。\n\n" +
            "重力帝國：每組一人被連線（從首領朝他放扇形，到平台北邊的角落）、一人被點大圈（半徑 10，到南邊的角落），另外兩人踩自己平台的兩座塔。\n\n" +
            "隕石：兩輪，每個人頭上都有隕石。坦克與近戰把隕石放在自己平台的角落（落在平台上會留下岩石，半徑 4 內不能有別人），治療與遠程到中間空中放掉。" +
            "岩石超過八顆會滅團。\n\n" +
            "重力炸裂：北邊兩顆重力球分四波衝擊，每一波各打掉自己那一側離它最近的一顆岩石；整組躲在那顆岩石後面（球和自己之間要隔著岩石）。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<LegitimateForceOrder>(nameof(ForceOrder), "合法武力", LegitimateForceOrder.Random, new Map<LegitimateForceOrder>
            {
                [LegitimateForceOrder.Random] = "隨機",
                [LegitimateForceOrder.EastFirst] = "先打東半場",
                [LegitimateForceOrder.WestFirst] = "先打西半場",
            })
        };

        [SimOption] public LegitimateForceOrder ForceOrder { get; set; }

        internal override double StartAt => 150;
        protected override double OpeningLeadIn => 2;

        private const double ShiftCastAt = 154.14, ShiftAt = 159.10, ArenaAt = 160.62, SecondMapAt = 162.18;
        private const double LawsCastAt = 164.28, LawsAt = 168.26, LawsMapAt = 169.38;
        private const double ForceCastAt = 171.43, ForceFirstAt = 179.43, ForceSecondAt = 182.56;
        private const double TowersAppearAt = 176.35, TowersClearAt = 187.39, TowersAt = 187.48;
        private const double EmpireMapAt = 190.38, EmpireMarkAt = 192.62, EmpireCastAt = 192.71, EmpireAt = 199.69;
        private const double PillarAt = 200.67, RayAt = 200.71, Towers2ClearAt = 201.43, Towers2At = 201.52;
        private const double MeteorCastAt = 205.90;
        private static readonly double[] MeteorMarkAt = { 207.02, 214.17 };
        private static readonly double[] MeteorFallAt = { 213.10, 220.25 };
        private const double BlowCastAt = 222.22, BlowAt = 227.18;
        private static readonly double[] WaveAt = { 227.27, 230.40, 233.53, 236.66 };
        private const double ShatterCastAt = 237.38, ShatterAt = 242.33, NormalAt = 243.85, EndAt = 245;

        // 〔BossMod／記錄檔〕第一組八座塔：MT 組在西平台、ST 組在東平台；坦克與治療在內側、近戰與遠程在外側；北邊是坦克與近戰。
        private static readonly Vector2[] TowerSpots =
        {
            new Vector2(-6, -12), new Vector2(6, -12), new Vector2(-6, 0), new Vector2(6, 0),
            new Vector2(-10, -12), new Vector2(10, -12), new Vector2(-10, 0), new Vector2(10, 0),
        };
        private const float TowerRadius = 2;
        // 第二組四座塔〔BossMod〕：西平台北、南，東平台北、南。
        private static readonly Vector2[] Tower2Spots = { new Vector2(-8, -11), new Vector2(-8, -1), new Vector2(8, -11), new Vector2(8, -1) };
        // 〔記錄檔〕連線（扇形）與大圈的人站的角落。
        private static readonly Vector2[] RaySpots = { new Vector2(-11, -19.5f), new Vector2(13, -19) };
        private static readonly Vector2[] PillarSpots = { new Vector2(-11.5f, 11.5f), new Vector2(11, 11.5f) };
        private const float PillarRadius = 10, RayRadius = 50, RayAngle = 60;
        // 〔記錄檔〕放隕石的角落（兩輪）：D1、MT、D2、ST。治療與遠程在中間空中放掉。
        private static readonly int[] Placers = { 4, 0, 5, 1 };
        private static readonly Vector2[][] MeteorSpots =
        {
            new[] { new Vector2(-11, -13), new Vector2(-5, -5), new Vector2(5, -13), new Vector2(5, -6) },
            new[] { new Vector2(-5, -13), new Vector2(-11, -5), new Vector2(11, -13), new Vector2(11, -5.5f) },
        };
        private const float MeteorRadius = 4;
        private const int MaxBoulders = 8;
        private static readonly Vector2[] OrbPositions = { new Vector2(92, 79.5f), new Vector2(108, 79.5f) };
        private const float BlowHalfWidth = 1.5f;

        private static readonly int[][] Groups = WindOpening.Groups;
        private bool _eastFirst;
        private readonly int[] _ray = new int[2];
        private readonly int[] _pillar = new int[2];
        private readonly int[] _tower2 = new int[4];
        private readonly SimActor[] _boulderActors = new SimActor[MaxBoulders];
        private readonly List<(Vector2 Position, SimActor Actor)> _boulders = new List<(Vector2, SimActor)>();
        private readonly SimActor[] _orbs = new SimActor[2];
        private int _boulderCount;

        // 輔助施法者：0～7 塔、8～9 大圈、10 扇形的連線對象、11～12 扇形。
        public EarthShift() : base(13)
        {
        }

        protected override void PrepareExercise()
        {
            _eastFirst = ForceOrder == LegitimateForceOrder.Random ? Random.Next(2) == 0 : ForceOrder == LegitimateForceOrder.EastFirst;
            // 〔記錄檔〕每組一人扇形、一人大圈，誰被點到每場不同；剩下兩人踩塔，編號小的踩北邊。
            for (var g = 0; g < 2; g++)
            {
                var members = Groups[g].OrderBy(_ => Random.Next()).ToArray();
                _ray[g] = members[0];
                _pillar[g] = members[1];
                var rest = members.Skip(2).OrderBy(slot => slot).ToArray();
                _tower2[g * 2] = rest[0];
                _tower2[g * 2 + 1] = rest[1];
            }
            _boulders.Clear();
            _boulderCount = 0;
        }

        protected override void PrepareAdditionalActors(Action ready)
            => AcquireShared("boulder", MaxBoulders, 18045, 13613, boulders =>
            {
                Array.Copy(boulders, _boulderActors, MaxBoulders);
                AcquireShared("gravity-orb", 2, 18046, 13614, orbs =>
                {
                    Array.Copy(orbs, _orbs, 2);
                    ready();
                });
            });

        protected override void SchedulePrelude() => ScheduleAtOrNow(-2, SetOpeningEnmity, "開場仇恨");

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(slot % 2 == 0 ? -2 : 2, slot < 2 ? -3 : 0), 1);

        private static int GroupOf(int slot) => Groups[0].Contains(slot) ? 0 : 1;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => MoveAll(slot => InitialPartyPosition(slot), 2, R(ForceCastAt)), "首領前面")
                .At(R(ShiftCastAt), () => CastBoss(ActionId.虛景切換_土, 4.7f), "虛景切換（土）讀條")
                .At(R(ShiftAt), () => Raidwide(ActionId.虛景切換_土), "虛景切換（土）")
                .At(R(ArenaAt), () => ChangeArena(ArenaShape.Earth), "場地變成土之虛景")
                .At(R(SecondMapAt), () =>
                {
                    MapEffect(0x0E, 0x00020001);
                    MapEffect(0x0F, 0x00020001);
                }, "土之虛景的平台")
                .At(R(LawsCastAt), () => CastBoss(ActionId.土之律法, 3.7f), "土之律法讀條")
                .At(R(LawsAt), () => Boss.ExecuteActionEffect(ActionId.土之律法, Boss, null, null, 1, 0.1f), "土之律法")
                .At(R(LawsMapAt), () => MapEffect(2, 0x00200010), "土之律法的場地效果")
                .At(R(ForceCastAt), () =>
                {
                    CastLegitimateForce(_eastFirst);
                    MoveAll(slot => Spot(Center + new Vector2((_eastFirst ? -3 : 3) + (slot % 4 - 1.5f) * 0.6f, -5.5f), 0.3f),
                        R(ForceFirstAt) - 1, R(ForceFirstAt) + 0.1, urgent: true);
                }, "合法武力讀條")
                .At(R(TowersAppearAt), () =>
                {
                    for (uint slot = 0x10; slot <= 0x17; slot++)
                        MapEffect(slot, 0x00020001);
                }, "八座塔出現")
                .At(R(ForceFirstAt), () => ResolveLegitimateForce(true, _eastFirst), "合法武力第一段")
                .At(R(ForceFirstAt) + 0.15, () => MoveAll(slot => Spot(Center + new Vector2((_eastFirst ? 3 : -3) + (slot % 4 - 1.5f) * 0.6f, -5.5f), 0.3f),
                    R(ForceSecondAt) - 0.6, R(ForceSecondAt) + 0.1, urgent: true), "躲合法武力第二段")
                .At(R(ForceSecondAt), () => ResolveLegitimateForce(false, _eastFirst), "合法武力第二段")
                .At(R(ForceSecondAt) + 0.15, () => MoveAll(slot => Spot(Center + TowerSpots[slot], 0.3f), R(TowersAt) - 1, R(TowersAt) + 0.2, urgent: true), "各自踩塔")
                .At(R(TowersClearAt), () =>
                {
                    for (uint slot = 0x10; slot <= 0x17; slot++)
                        MapEffect(slot, 0x01000004);
                }, "塔消失")
                .At(R(TowersAt), () => ResolveTowers(TowerSpots, 0, null), "八座塔")
                .At(R(EmpireMapAt), () =>
                {
                    for (uint slot = 0x18; slot <= 0x1B; slot++)
                        MapEffect(slot, 0x00020001);
                }, "四座塔出現")
                .At(R(EmpireMarkAt), MarkEmpire, "重力帝國的連線與大圈")
                .At(R(EmpireCastAt), () => CastBoss(ActionId.重力帝國, 6.7f), "重力帝國讀條")
                .At(R(EmpireAt), () => Boss.ExecuteActionEffect(ActionId.重力帝國, Boss, null, null, 1, 0.1f), "重力帝國")
                .At(R(PillarAt), ResolvePillars, "重力之柱")
                .At(R(RayAt), ResolveRays, "重力射線")
                .At(R(Towers2ClearAt), () =>
                {
                    for (uint slot = 0x18; slot <= 0x1B; slot++)
                        MapEffect(slot, 0x01000004);
                }, "四座塔消失")
                .At(R(Towers2At), () => ResolveTowers(Tower2Spots, 0, _ray.Concat(_pillar).ToArray()), "四座塔")
                .At(R(MeteorCastAt), () => Boss.ExecuteActionEffect(ActionId.隕石衝擊, Boss, null, null, 1, 0.1f), "隕石衝擊");
            for (var r = 0; r < 2; r++)
            {
                var round = r;
                timeline.At(R(MeteorMarkAt[round]), () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Marker(slot, 0x22F);
                    MoveAll(slot => MeteorSpot(slot, round), R(MeteorFallAt[round]) - 0.8, R(MeteorFallAt[round]) + 0.3, urgent: true);
                }, "隕石點名")
                    .At(R(MeteorFallAt[round]), () => ResolveMeteors(round), "隕石落下");
            }
            timeline.At(R(BlowCastAt), () =>
            {
                CastBoss(ActionId.重力炸裂, 4.7f);
                for (var i = 0; i < 2; i++)
                    _orbs[i]?.ActorSetPos(new Vector3(OrbPositions[i], 0), 0);
                MoveBehindBoulders(R(WaveAt[0]) - 0.6);
            }, "重力炸裂讀條")
                .At(R(BlowAt), () => Boss.ExecuteActionEffect(ActionId.重力炸裂, Boss, null, null, 1, 0.1f), "重力炸裂");
            for (var w = 0; w < WaveAt.Length; w++)
            {
                var wave = w;
                timeline.At(R(WaveAt[wave]), ResolveWave, "重力球衝擊")
                    .At(R(WaveAt[wave]) + 0.49, () =>
                    {
                        DestroyNearest();
                        if (wave + 1 < WaveAt.Length)
                            MoveBehindBoulders(R(WaveAt[wave + 1]) - 0.6);
                    }, "岩石碎裂");
            }
            timeline.At(R(ShatterCastAt), () =>
            {
                CastBoss(ActionId.世界破碎, 4.7f);
                foreach (var orb in _orbs)
                    orb?.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                MoveAll(slot => Spot(Center + new Vector2(slot % 2 == 0 ? -1.5f : 1.5f, slot < 2 ? -3 : 0), 1), R(ShatterAt), R(EndAt));
            }, "世界破碎讀條")
                .At(R(ShatterAt), () => Raidwide(ActionId.世界破碎), "世界破碎")
                .At(R(NormalAt), () =>
                {
                    ChangeArena(ArenaShape.Normal);
                    foreach (var boulder in _boulderActors)
                        boulder?.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                    _boulders.Clear();
                }, "場地恢復原狀")
                .At(R(EndAt), Complete, "土之虛景結束");
            return timeline;
        }

        /// <summary>塔：一人一座，沒人踩就大爆炸（全員陣亡）；不該踩的人或第二個人踩進去受罰。</summary>
        private void ResolveTowers(Vector2[] spots, int firstHelper, int[] forbidden)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var empty = false;
            for (var i = 0; i < spots.Length; i++)
            {
                var center = Center + spots[i];
                var inside = snapshot.InArea(ActionArea.Circle(TowerRadius), center, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                var helper = Helper(firstHelper + i, center);
                helper.ExecuteActionEffect(inside.Length == 0 ? ActionId.大爆炸 : ActionId.爆炸, helper, null, inside.Length == 0 ? AliveParty : inside.Select(member => member.Actor), 8, 0.1f);
                if (inside.Length == 0)
                {
                    empty = true;
                    continue;
                }
                foreach (var member in inside.Skip(1))
                    PunishHit(member.Slot, "土之律法的塔", "一座塔只能一個人踩。", Boss);
                if (forbidden != null)
                    foreach (var member in inside.Where(member => forbidden.Contains(member.Slot)))
                        PunishHit(member.Slot, "土之律法的塔", "被點扇形或大圈的人不能踩塔。", Boss);
            }
            if (empty)
            {
                Report(MechanicError.Rule("土之律法的塔", Enumerable.Range(0, 8).Where(IsAlive).ToArray(), "有塔沒人踩，大爆炸滅團。"));
                Kill(Enumerable.Range(0, 8), "大爆炸");
            }
        }

        private void MarkEmpire()
        {
            var tetherTarget = Helper(10, new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y));
            for (var g = 0; g < 2; g++)
            {
                var ray = _ray[g];
                var pillar = _pillar[g];
                if (IsAlive(ray))
                {
                    Marker(ray, 0xDB);
                    Arena.Party[ray].TetherTo(tetherTarget, 0x11);
                }
                if (IsAlive(pillar))
                {
                    Marker(pillar, 0x174);
                    Helper(8 + g, new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y))
                        .Cast(ActionId.重力之柱, target: Arena.Party[pillar], castTime: 7.7f, executeOnFinish: false);
                }
                Move(ray, Spot(Center + RaySpots[g], 0.4f), R(RayAt) - 1.5, R(RayAt) + 0.2, urgent: true);
                Move(pillar, Spot(Center + PillarSpots[g], 0.4f), R(PillarAt) - 1.5, R(PillarAt) + 0.2, urgent: true);
                Move(_tower2[g * 2], Spot(Center + Tower2Spots[g * 2], 0.3f), R(Towers2At) - 2, R(Towers2At) + 0.2, urgent: true);
                Move(_tower2[g * 2 + 1], Spot(Center + Tower2Spots[g * 2 + 1], 0.3f), R(Towers2At) - 2, R(Towers2At) + 0.2, urgent: true);
            }
            _host.LogSim("重力帝國：扇形 " + string.Join("、", _ray.Select(slot => Roles[slot])) + "；大圈 " + string.Join("、", _pillar.Select(slot => Roles[slot])));
        }

        /// <summary>重力之柱：以被點名的人為中心、半徑 10 的大圈，打到別人就陣亡（傷害遠超過血量）。〔BossMod〕</summary>
        private void ResolvePillars()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var g = 0; g < 2; g++)
            {
                var target = _pillar[g];
                if (!IsAlive(target))
                    continue;
                var center = snapshot.Get(target).Position;
                var hits = snapshot.InArea(ActionArea.Circle(PillarRadius), center, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Helpers[8 + g].ExecuteActionEffect(ActionId.重力之柱, Arena.Party[target], null, hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits.Where(member => member.Slot != target))
                    PunishHit(member.Slot, "重力之柱", $"站在 {Roles[target]} 的大圈裡。", Boss, lethal: true);
            }
        }

        /// <summary>重力射線：從首領朝連線的人放扇形（長 50、張角 60 度）〔BossMod〕，打到別人受罰。</summary>
        private void ResolveRays()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var origin = new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y);
            for (var g = 0; g < 2; g++)
            {
                var target = _ray[g];
                if (Arena.Party[target].IsActive)
                    Arena.Party[target].CancelTether();
                if (!IsAlive(target))
                    continue;
                var heading = (float)origin.HeadingTo(snapshot.Get(target).Position);
                var area = ActionArea.Cone(RayRadius, RayAngle);
                var hits = snapshot.InArea(area, origin, heading).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                var helper = Helper(11 + g, origin, heading);
                helper.ExecuteActionEffect(ActionId.重力射線, Arena.Party[target], heading, hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits.Where(member => member.Slot != target))
                    PunishHit(member.Slot, "重力射線", $"站在 {Roles[target]} 引導的扇形裡。", Boss);
            }
        }

        private static SimPosition MeteorSpot(int slot, int round)
        {
            var index = Array.IndexOf(Placers, slot);
            if (index >= 0)
                return Spot(Center + MeteorSpots[round][index], 0.3f);
            // 治療與遠程：中間空中（不在平台上），縱向排開。〔記錄檔：x 約 0、y −10～−4〕
            var order = new[] { 2, 3, 6, 7 };
            return Spot(Center + new Vector2(0, -9 + Array.IndexOf(order, slot) * 1.6f), 0.3f);
        }

        /// <summary>
        /// 隕石落下：落在平台上的留下岩石（半徑 4 內的其他人受罰），落在平台外的只打被點名的人。〔BossMod〕
        /// 岩石超過八顆滅團。
        /// </summary>
        private void ResolveMeteors(int round)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var placed = new List<int>();
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var position = snapshot.Get(slot).Position;
                if (!ArenaData.OnEarthPlatform(position - Center))
                {
                    Arena.Party[slot].ExecuteActionEffect(ActionId.隕石衝擊_落下, Arena.Party[slot], null, new[] { Arena.Party[slot] }, 1, 0.1f);
                    continue;
                }
                placed.Add(slot);
                var hits = snapshot.InArea(ActionArea.Circle(MeteorRadius), position, 0).Where(member => !PartySnapshot.IsDead(member) && member.Slot != slot).ToArray();
                foreach (var member in hits)
                    PunishHit(member.Slot, "隕石衝擊", $"站在 {Roles[slot]} 放在平台上的隕石旁邊（半徑 4）。", Boss);
                if (_boulderCount < MaxBoulders)
                {
                    var actor = _boulderActors[_boulderCount++];
                    actor?.ActorSetPos(new Vector3(position, 0), 0);
                    actor?.ExecuteActionEffect(ActionId.隕石衝擊_平台, actor, null, hits.Select(member => member.Actor), 8, 0.1f);
                    _boulders.Add((position, actor));
                }
                else
                {
                    Report(MechanicError.Rule("隕石衝擊", placed.ToArray(), "平台上的岩石超過八顆，滅團。"));
                    Kill(Enumerable.Range(0, 8), "隕石衝擊");
                    return;
                }
            }
            _host.LogSim($"隕石第 {round + 1} 輪：放在平台上的有 " + string.Join("、", placed.Select(slot => Roles[slot])) + $"，目前岩石 {_boulders.Count} 顆。");
        }

        private static int SideOf(Vector2 position) => position.X < Scene.Center.X ? 0 : 1;

        /// <summary>每一側離重力球最近、還沒被打掉的岩石（這一波會被打掉的那顆）。</summary>
        private (Vector2 Position, SimActor Actor)? Nearest(int side)
        {
            var list = _boulders.Where(b => SideOf(b.Position) == side).OrderBy(b => Vector2.Distance(b.Position, OrbPositions[side])).ToList();
            return list.Count == 0 ? ((Vector2, SimActor)?)null : list[0];
        }

        /// <summary>整組躲到自己那一側這一波會被打掉的岩石後面（從重力球看過去，岩石後面 3 米）。</summary>
        private void MoveBehindBoulders(double arrive)
        {
            for (var g = 0; g < 2; g++)
            {
                var target = Nearest(g);
                if (!target.HasValue)
                    continue;
                var boulder = target.Value.Position;
                var away = Vector2.Normalize(boulder - OrbPositions[g]);
                var lateral = new Vector2(-away.Y, away.X);
                var members = Groups[g];
                for (var i = 0; i < members.Length; i++)
                    Move(members[i], Spot(boulder + away * 2.6f + lateral * ((i - 1.5f) * 0.35f), 0.15f), arrive, arrive + 1.2, urgent: true);
            }
        }

        /// <summary>重力球衝擊：每個人自己那一側的重力球到他之間要隔著岩石（寬 1.5 內有岩石），否則陣亡。〔BossMod〕</summary>
        private void ResolveWave()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var side = 0; side < 2; side++)
            {
                var orb = _orbs[side];
                var target = Nearest(side);
                if (orb != null && target.HasValue)
                    orb.ExecuteActionEffect(ActionId.重力炸裂_衝擊, target.Value.Actor ?? orb, null, null, 1, 0.1f);
            }
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var position = snapshot.Get(slot).Position;
                var origin = OrbPositions[SideOf(position)];
                var offset = position - origin;
                var length = offset.Length();
                var direction = length > 0.01f ? offset / length : Vector2.UnitY;
                var covered = _boulders.Any(b =>
                {
                    var relative = b.Position - origin;
                    var along = Vector2.Dot(relative, direction);
                    var across = Math.Abs(relative.X * direction.Y - relative.Y * direction.X);
                    return along >= 0 && along <= length && across <= BlowHalfWidth;
                });
                if (!covered)
                    PunishHit(slot, "重力炸裂", "沒有躲在岩石後面。", Boss, lethal: true);
            }
        }

        private void DestroyNearest()
        {
            for (var side = 0; side < 2; side++)
            {
                var target = Nearest(side);
                if (!target.HasValue)
                    continue;
                _boulders.Remove(target.Value);
                var actor = target.Value.Actor;
                if (actor != null && actor.IsActive)
                {
                    actor.ExecuteActionEffect(ActionId.岩石碎裂, actor, null, null, 1, 0.1f);
                    actor.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                }
            }
        }
    }
}
