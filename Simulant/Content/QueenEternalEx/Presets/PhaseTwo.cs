using Simulant.Content.QueenEternalEx.Data;
using Simulant.Core.Entity;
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
    // 極 永恆女王殲滅戰：二階段（繁中服分支新增）。時間與站位取自 ACT 記錄檔（第二次通關），範圍形狀參考 BossMod。
    [PhaseSelectionOrder(5)]
    internal sealed class PhaseTwo : QueenPreset
    {
        public override string Name => "5 二階段";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增。時間與站位取自實戰的 ACT 記錄檔（兩次通關），從永恆君權之後到打倒首領。\n\n" +
            "激進切換（兩次）：場地左右兩側預告兩種平台（風、土、冰），讀條中再預告往左或往右轉，讀完場地就變成那一種平台，站在平台外會摔落。" +
            "同時每個人身上半徑 5 的分散，在新平台上散開。MT 組在西半邊、ST 組在東半邊。\n\n" +
            "空間扭曲：北邊五排地火（半徑 6）往南推進，先兩排、2 秒後三排，在排與排之間閃。\n\n" +
            "女王之手：北半場被打，西南與東南各一座坦克塔（MT 先、ST 後），其他人在南邊中間。之後連續全體傷害，" +
            "最後放逐射線：全隊站在一起，從首領朝被點名的人連續放直線分攤（寬 10），大家都要站在直線上。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
        };

        internal override double StartAt => 337.2;
        protected override double OpeningLeadIn => 2;

        private const double SpawnAt = 337.2, IntermissionEndAt = 346.77, TargetableAt = 361.77;
        private static readonly double[] ShiftCastAt = { 365.97, 385.13 };
        private const double ShiftOptionsDelay = 4.51, ShiftRotationDelay = 5.54, ShiftEndDelay = 10.99, SpreadCastDelay = 6.16, SpreadDelay = 16.12;
        private const float SpreadRadius = 5;
        private const double ShatterCastAt = 404.29, ShatterAt = 409.24, NormalAt = 410.36;
        private const double DistortionCastAt = 416.48;
        private static readonly (double CastAt, float[] Columns)[] ExaflareWaves =
        {
            (416.48, new[] { -8.5f, 8.5f }),
            (418.49, new[] { -17f, 0f, 17f }),
        };
        private const double ExaflareFirstDelay = 4.97, ExaflareStep = 1.1;
        private const float ExaflareRadius = 6, ExaflareAdvance = 8.5f, ExaflareStartY = -18;
        private const int ExaflareCount = 5;
        private const double GraspCastAt = 426.67, GraspAt = 431.62, Tower1At = 432.83, Tower2At = 435.55;
        private static readonly Vector2 Tower1 = new Vector2(-13, 2), Tower2 = new Vector2(13, 2);
        private const float TowerRadius = 4;
        private const double MemoryAt = 436.76, MemoryStep = 1.115;
        private const int MemoryHits = 8;
        private const double BanishCastAt = 447.71, BanishFirstAt = 453.47, BanishStep = 1.01;
        private const int BanishHits = 9;
        private const float BanishWidth = 10, BanishLength = 60;
        private const double VictoryAt = 465.67;
        private static readonly Vector2 MemoryBossPosition = new Vector2(100, 90);

        private SimActor _queen;
        private readonly ArenaShape[][] _options = new ArenaShape[2][];
        private readonly bool[] _turnLeft = new bool[2];
        private int _banishTarget;

        // 輔助施法者：0～7 分散、8～12 地火、13～14 坦克塔、15 半場、16 放逐射線。
        public PhaseTwo() : base(17)
        {
        }

        protected override void PrepareExercise()
        {
            // 兩次激進切換：從目前以外的平台中選兩種放在左右，再隨機往左或往右。〔BossMod：記錄檔兩次通關都是土、冰〕
            var current = ArenaShape.Normal;
            for (var i = 0; i < 2; i++)
            {
                var choices = new[] { ArenaShape.Wind, ArenaShape.EarthPlatforms, ArenaShape.Ice }.Where(shape => shape != current).OrderBy(_ => Random.Next()).Take(2).ToArray();
                _options[i] = choices;
                _turnLeft[i] = Random.Next(2) == 0;
                current = _turnLeft[i] ? choices[0] : choices[1];
            }
            // 〔記錄檔〕放逐射線瞄準 ST。〔推論：兩次通關都是坦克〕
            _banishTarget = 1;
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            if (Embedded && Root.QueenP2 != null)
            {
                _queen = Root.QueenP2;
                ready();
                return;
            }
            Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 18040,
                BNpcNameId = 13611,
                MaxHealthPoints = 18_112_577,
                Level = 100,
                Pos = new Vector3(ParkedPosition, 0),
                Heading = 0,
                Targetable = false,
            }, actor =>
            {
                _queen = actor;
                Root.QueenP2 = actor;
                ready();
            });
        }

        protected override void SchedulePrelude() => ScheduleAtOrNow(-2, SetOpeningEnmity, "開場仇恨");

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(slot % 2 == 0 ? -1.5f : 1.5f, slot < 2 ? -4 : 0), 1);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    // 〔記錄檔〕一階段的首領變成不能選中，二階段的首領在同一個位置出現。
                    Boss.SetTargetable(false);
                    _queen.ActorSetPos(new Vector3(Scene.BossPosition.X, Scene.BossPosition.Y, 0), 0);
                    ReplaceBoss(_queen);
                    AutoAttackAction = ActionId.普攻_二階段;
                    MoveAll(slot => InitialPartyPosition(slot), 2, R(TargetableAt));
                }, "二階段的首領出現")
                .At(R(337.94), () => MapEffect(3, 0x00020001), "二階段的場地效果")
                .At(R(340.97), () =>
                {
                    MapEffect(1, 0x00020001);
                    MapEffect(0x0C, 0x00020001);
                    MapEffect(8, 0x00020001);
                    MapEffect(0, 0x00020001);
                }, "二階段的場地")
                .At(R(IntermissionEndAt), () => Boss.ExecuteActionEffect(ActionId.二階段開始, Boss, null, null, 1, 0.1f), "二階段開始")
                .At(R(TargetableAt), () =>
                {
                    Boss.SetTargetable(true);
                    Arena.SetCombatTarget(Boss);
                }, "二階段的首領可以選中");
            ScheduleAutoAttacks(timeline, R(361.81), R(ShiftCastAt[0]));
            for (var i = 0; i < 2; i++)
                AddRadicalShift(timeline, i);
            timeline.At(R(ShatterCastAt), () =>
            {
                CastBoss(ActionId.世界破碎_二階段, 4.7f);
                MoveAll(slot => Spot(Center + new Vector2(slot % 2 == 0 ? -1.5f : 1.5f, -17), 0.5f), R(DistortionCastAt) + 1, R(DistortionCastAt) + 4.5);
            }, "世界破碎讀條")
                .At(R(ShatterAt), () => Raidwide(ActionId.世界破碎_二階段), "世界破碎")
                .At(R(NormalAt), () =>
                {
                    ChangeArena(ArenaShape.Normal);
                    foreach (uint slot in new uint[] { 4, 5, 6, 7 })
                        MapEffect(slot, 0x00080004);
                    MapEffect(0x0B, 0x00040004);
                    MapEffect(8, 0x00020001);
                }, "場地恢復原狀");
            ScheduleAutoAttacks(timeline, R(412.32), R(DistortionCastAt));
            AddDistortion(timeline);
            AddGrasp(timeline);
            for (var i = 0; i < MemoryHits; i++)
                timeline.At(R(MemoryAt + i * MemoryStep), () => Raidwide(ActionId.垂死的記憶), "垂死的記憶");
            timeline.At(R(MemoryAt + MemoryHits * MemoryStep), () => Raidwide(ActionId.垂死的記憶_最後), "垂死的記憶（最後一下）");
            AddBanishment(timeline);
            timeline.At(R(VictoryAt), () =>
            {
                foreach (uint slot in new uint[] { 9, 0x0B, 0x0D, 0x1C, 0x0A })
                    MapEffect(slot, 0x00040004);
                MapEffect(8, 0x00010001);
                MapEffect(0x0C, 0x00400001);
                _host.LogSim("記錄檔的這一場在這時打倒首領。");
                Complete();
            }, "打倒首領");
            return timeline;
        }

        // ── 激進切換 ──

        private static uint ShapeSlot(ArenaShape shape) => shape == ArenaShape.Wind ? 9u : shape == ArenaShape.EarthPlatforms ? 0x0Au : 0x0Bu;

        private static string ShapeName(ArenaShape shape) => shape == ArenaShape.Wind ? "風" : shape == ArenaShape.EarthPlatforms ? "土" : "冰";

        private void AddRadicalShift(SimTimeline timeline, int index)
        {
            var castAt = ShiftCastAt[index];
            timeline.At(R(castAt), () =>
            {
                CastBoss(ActionId.激進切換, 10.7f);
                MapEffect(0x1C, 0x00020001);
            }, "激進切換讀條")
                .At(R(castAt + 3.48), () => MapEffect(0x1C, 0x00200010), "激進切換的場地效果")
                .At(R(castAt + ShiftOptionsDelay), () =>
                {
                    // 〔記錄檔／BossMod〕左邊的平台是 0x00200010，右邊是 0x00020001。
                    MapEffect(ShapeSlot(_options[index][0]), 0x00200010);
                    MapEffect(ShapeSlot(_options[index][1]), 0x00020001);
                    MapEffect(0x0D, _turnLeft[index] ? 0x20001000u : 0x08000400u);
                }, "預告兩種平台")
                .At(R(castAt + ShiftRotationDelay), () =>
                {
                    MapEffect(0x0C, _turnLeft[index] ? 0x01000080u : 0x08000400u);
                    var next = Next(index);
                    _host.LogSim($"激進切換第 {index + 1} 次：左{ShapeName(_options[index][0])}、右{ShapeName(_options[index][1])}，往{(_turnLeft[index] ? "左" : "右")}轉，變成{ShapeName(next)}。");
                    // 先在目前的平台上走到最靠近新位置的地方，讀完再過去。
                    var current = Shape;
                    MoveAll(slot => Spot(ClosestInside(current, PlatformSpot(next, slot).Pos), 0.2f), R(castAt + ShiftEndDelay) - 0.6, R(castAt + ShiftEndDelay) + 0.05, urgent: true);
                }, "預告往哪邊轉")
                .At(R(castAt + SpreadCastDelay), CastSpreads, "激進切換的分散")
                .At(R(castAt + ShiftEndDelay), () =>
                {
                    Boss.ExecuteActionEffect(ActionId.激進切換, Boss, null, AliveParty, 8, 0.1f);
                    MapEffect(0x1C, 0x00080004);
                    MapEffect(0x0D, 0x00080004);
                    // 〔推論〕記錄檔中副本控制器在讀完 1.38 秒後才換場地，期間有人從舊平台走到新平台；這段時間不判定摔落。
                    SuspendFalls();
                    MoveAll(slot => PlatformSpot(Next(index), slot), R(castAt + ShiftEndDelay) + 1.3, R(castAt + SpreadDelay) + 0.5, urgent: true);
                }, "激進切換讀完")
                .At(R(castAt + ShiftEndDelay + 1.38), () =>
                {
                    ChangeArena(Next(index));
                    MapEffect(0x0C, _turnLeft[index] ? 0x02000001u : 0x10000001u);
                    MapEffect(ShapeSlot(Next(index)), _turnLeft[index] ? 0x00800008u : 0x00400008u);
                    var other = _turnLeft[index] ? _options[index][1] : _options[index][0];
                    MapEffect(ShapeSlot(other), _turnLeft[index] ? 0x01000004u : 0x02000004u);
                }, "激進切換的場地效果")
                .At(R(castAt + SpreadDelay), ResolveSpreads, "激進切換的分散結算");
        }

        private ArenaShape Next(int index) => _turnLeft[index] ? _options[index][0] : _options[index][1];

        /// <summary>shape 範圍內離 target 最近的點（離邊緣至少 0.8 米），以 0.5 米的格子搜尋。</summary>
        private static Vector2 ClosestInside(ArenaShape shape, Vector2 target)
        {
            if (ArenaData.Contains(shape, target - Center, 0.8f))
                return target;
            var best = target;
            var bestDistance = float.MaxValue;
            for (var x = -20f; x <= 20f; x += 0.5f)
                for (var y = -20f; y <= 20f; y += 0.5f)
                {
                    var offset = new Vector2(x, y);
                    if (!ArenaData.Contains(shape, offset, 0.8f))
                        continue;
                    var distance = Vector2.DistanceSquared(Center + offset, target);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = Center + offset;
                    }
                }
            return best;
        }

        /// <summary>各平台上八個人的分散位置（彼此至少隔 5 米以上；MT 組在西、ST 組在東）。</summary>
        private static SimPosition PlatformSpot(ArenaShape shape, int slot)
        {
            Vector2[] spots;
            switch (shape)
            {
                case ArenaShape.Wind:
                    spots = new[]
                    {
                        new Vector2(-10, -17.5f), new Vector2(10, -17.5f), new Vector2(-4, 2.5f), new Vector2(4, 2.5f),
                        new Vector2(-4, -17.5f), new Vector2(4, -17.5f), new Vector2(-10, 2.5f), new Vector2(10, 2.5f),
                    };
                    break;
                case ArenaShape.EarthPlatforms:
                    // 〔記錄檔〕第一次通關的位置。
                    spots = new[]
                    {
                        new Vector2(-8.5f, -13), new Vector2(8.5f, -13), new Vector2(-5, -5.5f), new Vector2(5, -5.5f),
                        new Vector2(-11, -6.5f), new Vector2(11, -6.5f), new Vector2(-11, 1.3f), new Vector2(11, 1.3f),
                    };
                    break;
                default:
                    spots = new[]
                    {
                        new Vector2(-12, -17), new Vector2(12, -17), new Vector2(0, -6), new Vector2(0, 2),
                        new Vector2(-12, -9), new Vector2(12, -9), new Vector2(-12, -1), new Vector2(12, -1),
                    };
                    break;
            }
            return Spot(Center + spots[slot], 0.3f);
        }

        private void CastSpreads()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                Marker(slot, 0x22C);
                Helper(slot, Center).Cast(ActionId.激進切換_分散, target: Arena.Party[slot], castTime: 9.7f, executeOnFinish: false);
            }
        }

        private void ResolveSpreads()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hitBy = new int[8];
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var hits = snapshot.InArea(ActionArea.Circle(SpreadRadius), snapshot.Get(slot).Position, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Helpers[slot].ExecuteActionEffect(ActionId.激進切換_分散, Arena.Party[slot], null, hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits.Where(member => member.Slot != slot))
                    hitBy[member.Slot]++;
            }
            for (var slot = 0; slot < 8; slot++)
                if (hitBy[slot] > 0)
                    PunishHit(slot, "激進切換的分散", "離別人的分散太近（半徑 5）。", Boss, lethal: hitBy[slot] >= 2);
        }

        // ── 空間扭曲 ──

        private void AddDistortion(SimTimeline timeline)
        {
            timeline.At(R(DistortionCastAt), () => CastBoss(ActionId.空間扭曲, 3.7f), "空間扭曲讀條")
                .At(R(DistortionCastAt + 3.97), () => Boss.ExecuteActionEffect(ActionId.空間扭曲, Boss, null, null, 1, 0.1f), "空間扭曲");
            var helper = 8;
            foreach (var (castAt, columns) in ExaflareWaves)
            {
                foreach (var column in columns)
                {
                    var index = helper++;
                    var x = column;
                    timeline.At(R(castAt), () => Helper(index, Center + new Vector2(x, ExaflareStartY))
                        .Cast(ActionId.空間扭曲_第一下, target: null, castTime: 4.7f, omenPosition: new Vector3(Center + new Vector2(x, ExaflareStartY), 0), executeOnFinish: false), "地火讀條");
                    for (var k = 0; k < ExaflareCount; k++)
                    {
                        var step = k;
                        timeline.At(R(castAt + ExaflareFirstDelay + step * ExaflareStep), () => Explode(index, x, step), "地火");
                    }
                }
            }
            // 〔記錄檔〕先站在北邊中間（第一波兩排之間），第一波往南後移到西邊第一排剛走過的位置，等第二波過去再回到中間偏南。
            timeline.At(R(DistortionCastAt) + 0.5, () => MoveAll(slot => Spot(Center + new Vector2((slot % 4 - 1.5f) * 0.5f, -17.5f), 0.2f),
                R(416.48 + ExaflareFirstDelay) - 0.5, R(416.48 + ExaflareFirstDelay) + 0.2, urgent: true), "地火：站在第一波兩排之間")
                .At(R(416.48 + ExaflareFirstDelay) + 0.15, () => MoveAll(slot => Spot(Center + new Vector2(-8.5f + (slot % 4 - 1.5f) * 0.5f, -17.5f), 0.2f),
                    R(418.49 + ExaflareFirstDelay) - 0.4, R(418.49 + ExaflareFirstDelay + 2 * ExaflareStep), urgent: true), "地火：移到第一排走過的地方")
                .At(R(418.49 + ExaflareFirstDelay + 2 * ExaflareStep) + 0.1, () => MoveAll(slot => Spot(Center + new Vector2(-8.5f + (slot % 4 - 1.5f) * 0.5f, -12), 0.2f),
                    R(GraspCastAt), R(GraspCastAt) + 1), "地火結束");
        }

        private void Explode(int helper, float x, int step)
        {
            var center = Center + new Vector2(x, ExaflareStartY + step * ExaflareAdvance);
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hits = snapshot.InArea(ActionArea.Circle(ExaflareRadius), center, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
            var actor = Helper(helper, center);
            actor.ExecuteActionEffect(step == 0 ? ActionId.空間扭曲_第一下 : ActionId.空間扭曲_推進, actor, null, hits.Select(member => member.Actor), 8, 0.1f);
            foreach (var member in hits)
                PunishHit(member.Slot, "空間扭曲", "被地火打到。", Boss);
        }

        // ── 女王之手 ──

        private void AddGrasp(SimTimeline timeline)
        {
            timeline.At(R(GraspCastAt), () =>
            {
                Boss.Cast(ActionId.女王之手, target: null, castTime: 4.7f, omenPosition: new Vector3(MemoryBossPosition, 0), executeOnFinish: false);
                Helper(15, new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y)).Cast(ActionId.女王之手_半場, target: Helpers[15], castTime: 4.7f, omenHeading: 0, executeOnFinish: false);
                Helper(13, Center + Tower1).Cast(ActionId.女王之手_塔一, target: Helpers[13], castTime: 5.9f, executeOnFinish: false);
                Helper(14, Center + Tower2).Cast(ActionId.女王之手_塔二, target: Helpers[14], castTime: 8.6f, executeOnFinish: false);
                // 〔記錄檔〕MT 去西南的塔、ST 去東南的塔，其他人在南邊中間。
                MoveAll(slot => slot == 0 ? Spot(Center + Tower1, 0.5f) : slot == 1 ? Spot(Center + Tower2, 0.5f)
                    : Spot(Center + new Vector2((slot % 3 - 1) * 0.8f, 2.5f + (slot / 5) * 0.6f), 0.2f), R(GraspAt) - 0.6, R(BanishFirstAt) + 9, urgent: true);
            }, "女王之手讀條")
                .At(R(GraspAt), () =>
                {
                    Boss.ExecuteActionEffect(ActionId.女王之手, Boss, null, null, 1, 0.1f);
                    MapEffect(8, 0x01000080);
                    Run(new AreaMechanic("女王之手（北半場）", ActionArea.Rectangle(20, 40), new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y))
                    {
                        MaxPlayers = 0,
                        FailureSeverity = MechanicFailureSeverity.Fatal,
                        Visual = result => Helpers[15].ExecuteActionEffect(ActionId.女王之手_半場, Helpers[15], 0, result.HitActors, 8, 0.1f),
                        Failed = result => Report(MechanicError.Fixed("女王之手", Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                            .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                    });
                }, "女王之手：北半場")
                .At(R(Tower1At), () => ResolveTower(13, Tower1, ActionId.女王之手_塔一), "西南的坦克塔")
                .At(R(Tower2At), () => ResolveTower(14, Tower2, ActionId.女王之手_塔二), "東南的坦克塔")
                .At(R(MemoryAt) - 0.3, () => Boss.ActorSetPos(new Vector3(MemoryBossPosition, 0), 0), "首領移到場地北邊內側");
        }

        /// <summary>坦克塔（半徑 4）：要剛好一名坦克踩；沒人踩全隊受罰，坦克以外的人踩進去陣亡（傷害遠超過血量）。〔BossMod〕</summary>
        private void ResolveTower(int helper, Vector2 offset, ActionId action)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var inside = snapshot.InArea(ActionArea.Circle(TowerRadius), Center + offset, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
            Helpers[helper].ExecuteActionEffect(action, Helpers[helper], null, inside.Length == 0 ? AliveParty : inside.Select(member => member.Actor), 8, 0.1f);
            if (inside.Length == 0)
            {
                foreach (var slot in Enumerable.Range(0, 8).Where(IsAlive))
                    PunishHit(slot, "女王之手的坦克塔", "坦克塔沒人踩。", Boss);
                return;
            }
            foreach (var member in inside.Where(member => member.Slot > 1))
                PunishHit(member.Slot, "女王之手的坦克塔", "坦克以外的人踩進坦克塔。", Boss, lethal: true);
            var tanks = inside.Where(member => member.Slot <= 1).ToArray();
            foreach (var member in tanks.Skip(1))
                PunishHit(member.Slot, "女王之手的坦克塔", "坦克塔只能一個人踩。", Boss);
        }

        // ── 放逐射線 ──

        private void AddBanishment(SimTimeline timeline)
        {
            timeline.At(R(BanishCastAt) - 0.1, () =>
            {
                if (IsAlive(_banishTarget))
                    Marker(_banishTarget, 0x23C);
                // 〔記錄檔〕全隊集合在被點名的人旁邊（南邊中間），之後都站在直線上。
                MoveAll(slot => Spot(Center + new Vector2((slot % 4 - 1.5f) * 0.4f, 2.4f + (slot / 4) * 0.5f), 0.15f), R(BanishFirstAt) - 1, R(VictoryAt), urgent: true);
            }, "放逐射線點名")
                .At(R(BanishCastAt), () => Boss.Cast(ActionId.放逐射線, target: null, castTime: 4.7f, executeOnFinish: false), "放逐射線讀條");
            for (var i = 0; i < BanishHits; i++)
            {
                var hit = i;
                timeline.At(R(BanishFirstAt + hit * BanishStep), () => ResolveBanish(hit == BanishHits - 1), "放逐射線");
            }
        }

        /// <summary>從首領朝被點名的人放直線分攤（寬 10、長 60），所有還活著的人都要在直線上。〔BossMod〕〔推論：記錄檔中全隊都在直線上〕</summary>
        private void ResolveBanish(bool last)
        {
            var target = IsAlive(_banishTarget) ? _banishTarget : Enumerable.Range(0, 8).FirstOrDefault(IsAlive);
            if (!IsAlive(target))
                return;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var origin = new Vector2(Boss.Pos.X, Boss.Pos.Y);
            var heading = (float)origin.HeadingTo(snapshot.Get(target).Position);
            var inside = snapshot.InArea(ActionArea.Rectangle(BanishLength, BanishWidth), origin, heading).Where(member => !PartySnapshot.IsDead(member)).ToArray();
            var helper = Helper(16, origin, heading);
            helper.ExecuteActionEffect(last ? ActionId.放逐射線_最後 : ActionId.放逐射線_直線, Arena.Party[target], heading, inside.Select(member => member.Actor), 8, 0.1f);
            var alive = Enumerable.Range(0, 8).Count(IsAlive);
            if (inside.Length < alive)
                foreach (var member in inside)
                    PunishHit(member.Slot, "放逐射線", "直線分攤的人數不夠（全隊都要站在直線上）。", Boss);
        }
    }
}
