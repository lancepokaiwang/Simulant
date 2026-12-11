using Simulant.Content.NecronEx.Data;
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

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的「中子環＋小怪階段」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/NeutronData.cs。
    [PhaseSelectionOrder(17)]
    internal sealed class NeutronPhase : NecronPreset
    {
        public override string Name => "17 中子環＋小怪階段";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。小怪出現的時間、位置與技能取自實戰的 ACT 記錄檔（打完的那一場）。\n\n" +
            "首領讀中子環（全體傷害，被大十字破壞的場地在這時恢復），接著分三波出現觸手小怪，每一隻出現的位置會先有一個小圈：\n" +
            "・招死之手（小觸手）每隔約 10 秒朝牠的仇恨第一位放一條直線，可以躲。\n" +
            "・邀死之手（大觸手）會對牠的仇恨第一位放帶死刑標記的直線，其他人不要站在線上；所以實戰由坦克去接大觸手。\n\n" +
            "實戰這是輸出檢測：計量槽滿之前要打完所有小怪。模擬器裡的小怪打不死，這裡照記錄檔那一場的時間讓牠們消失，計量槽也沒有顯示；" +
            "所以這個預設只能練躲技能。\n\n" +
            "仇恨：每隻小怪有自己的仇恨表。第一隻大觸手一開始在 ST 身上、第二隻在 MT 身上（同記錄檔），小觸手由兩位坦克輪流；" +
            "隊友不會搶仇恨，你是坦克時可以用挑釁把小怪拉到自己身上。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        private const int BusterHelper = 7;
        private const double PollSeconds = 0.2;
        private readonly List<NeutronLine> _lines = new List<NeutronLine>();
        private readonly Vector2?[] _target = new Vector2?[8];
        private readonly Dictionary<int, SimActor> _adds = new Dictionary<int, SimActor>();

        protected override double OpeningLeadIn => 3;

        public NeutronPhase() : base(8)
        {
        }

        protected override void PrepareExercise()
        {
            _lines.Clear();
            _adds.Clear();
            Array.Clear(_target, 0, _target.Length);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(NeutronData.Anchors[slot], NeutronData.AnchorRadius);

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3, SetOpeningEnmity, "開場仇恨");
            BeforeOpening(-2, AttackTopEnmity, "首領普攻");
        }

        private static int Key(int wave, int index) => wave * 10 + index;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    CastBoss(ActionId.中子環, NeutronData.CastShown);
                    MoveAll(slot => Spot(NeutronData.Anchors[slot], NeutronData.AnchorRadius), 4, 6, urgent: true);
                }, "中子環讀條")
                .At(NeutronData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.中子環, Boss, null, null, 1, 0.6f), "中子環讀條結算")
                .At(NeutronData.ArenaRestoresAt, RestoreArena, "場地恢復")
                .At(NeutronData.RaidwideAt, () => Raidwide(ActionId.中子環_全體), "中子環全體傷害")
                .At(NeutronData.EndsAt + 0.5, Complete, "小怪階段結束");

            for (var w = 0; w < NeutronData.Waves.Length; w++)
            {
                var wave = w;
                var adds = NeutronData.Waves[wave];
                var start = NeutronData.WaveAt[wave];
                timeline
                    .At(start - 0.25, () => SpawnWave(wave), $"第 {wave + 1} 波小怪出現")
                    .At(start, () =>
                    {
                        for (var i = 0; i < adds.Length; i++)
                            CastGround(i, ActionId.死之恐懼_小怪, adds[i].Position, NeutronData.CircleCastShown);
                    }, $"第 {wave + 1} 波小圈讀條")
                    .At(start + NeutronData.CircleDelay, () => Run(adds.Select((add, i) => (SimMechanic)Avoid($"第 {wave + 1} 波的小圈",
                        ActionId.死之恐懼_小怪, add.Position, i, ActionArea.Circle(NeutronData.CircleRadius),
                        severity: MechanicFailureSeverity.Warning))), $"第 {wave + 1} 波小圈結算");

                for (var i = 0; i < adds.Length; i++)
                {
                    var index = i;
                    var add = adds[index];
                    var dies = Math.Min(start + add.DiesAfter, NeutronData.EndsAt - 0.3);
                    timeline.At(dies, () => RemoveAdd(wave, index), "小怪倒下");
                    if (add.Big)
                    {
                        var cast = start + NeutronData.BigCast;
                        if (cast < dies)
                            timeline.At(cast, () => CastLine(wave, index, dies), "邀死之手讀條死刑");
                        continue;
                    }

                    for (var cast = start + NeutronData.SmallFirstCast; cast < dies && cast < NeutronData.EndsAt - 3.5; cast += NeutronData.SmallCastInterval)
                    {
                        var at = cast;
                        timeline.At(at, () => CastLine(wave, index, dies), "招死之手讀條直線");
                    }
                }
            }

            for (var time = 6.2; time < NeutronData.EndsAt; time += PollSeconds)
                timeline.At(time, Direct, "小怪階段走位");
            return timeline;
        }

        private void SpawnWave(int wave)
        {
            var adds = NeutronData.Waves[wave];
            for (var i = 0; i < adds.Length; i++)
            {
                var index = i;
                var add = adds[index];
                // 小怪可以選中、會出現在敵人列表，但模擬器裡打不掉牠的血。
                Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = add.Big ? Scene.BigAddBaseId : Scene.SmallAddBaseId,
                    BNpcNameId = add.Big ? Scene.BigAddNameId : Scene.HandNameId,
                    MaxHealthPoints = Scene.AddMaxHp,
                    Pos = new Vector3(add.Position, 0),
                    Heading = 0,
                    Level = 100,
                    Targetable = true,
                    EnemyListVisibility = true
                }, actor =>
                {
                    _adds[Key(wave, index)] = actor;
                    // 每隻小怪有自己的仇恨表；不改變隊友共同攻擊的目標。
                    Arena.EntityManager.SetPartyEnmity(actor, false, NeutronData.InitialEnmity(wave, index));
                });
            }
        }

        private SimActor Add(int wave, int index)
            => _adds.TryGetValue(Key(wave, index), out var actor) && actor != null && actor.IsActive ? actor : null;

        private void RemoveAdd(int wave, int index)
        {
            var actor = Add(wave, index);
            _adds.Remove(Key(wave, index));
            if (actor != null)
                Arena.EntityManager.Delete(actor);
        }

        /// <summary>小怪開始讀條直線：方向在這時鎖定，瞄準這隻小怪當下的仇恨第一位（不一定是坦克）。</summary>
        private void CastLine(int wave, int index, double dies)
        {
            var actor = Add(wave, index);
            if (actor == null)
                return;

            var add = NeutronData.Waves[wave][index];
            var top = Arena.EntityManager.GetPartyEnmityOrder(actor).FirstOrDefault(member => member.IsActive && member.Entity.HP != 0)
                ?? AliveParty.FirstOrDefault();
            var target = top == null ? -1 : Arena.Party.IndexOf(top);
            if (target < 0)
                return;

            var heading = (float)add.Position.HeadingTo(Arena.Party[target].Pos);
            var action = add.Big ? ActionId.擊潰 : ActionId.壓潰_小怪;
            actor.ActorSetPos(new Vector3(add.Position, 0), heading);
            actor.Cast(action, target: add.Big ? Arena.Party[target] : actor, castTime: NeutronData.LineCastShown, omenHeading: heading,
                executeOnFinish: false);
            if (add.Big)
                Arena.Party[target].ActorControl(ActorControlCategory.TargetIcon, NeutronData.BusterMarker, Arena.Party[target].Id);

            var line = new NeutronLine
            {
                Origin = add.Position,
                Heading = heading,
                Length = add.Big ? NeutronData.BigLineLength : NeutronData.SmallLineLength,
                Target = add.Big ? target : -1,
                At = Now + NeutronData.LineDelay
            };
            _lines.Add(line);
            Scheduler.Schedule(Origin + line.At, () => ResolveLine(wave, index, line, action), "小怪的直線結算");
        }

        private void ResolveLine(int wave, int index, NeutronLine line, ActionId action)
        {
            _lines.Remove(line);
            // 讀條期間被打倒的話就沒有這一下。
            var actor = Add(wave, index);
            if (actor == null)
                return;

            var name = line.Target >= 0 ? "邀死之手的死刑直線" : "招死之手的直線";
            var target = line.Target >= 0 ? Arena.Party[line.Target] : null;
            Run(new AreaMechanic(name, ActionArea.Rectangle(line.Length, NeutronData.LineWidth), line.Origin)
            {
                Heading = line.Heading,
                Exclude = target,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result =>
                {
                    var hits = target != null && IsAlive(line.Target) && NeutronData.InLine(line, target.JudgementPosition)
                        ? new[] { target }.Concat(result.HitActors)
                        : result.HitActors;
                    actor.ExecuteActionEffect(action, target ?? actor, line.Heading, hits, 8, 0.6f);
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        /// <summary>隊友平常站在固定的位置；有直線在讀條時，站在線上的人讓開（死刑的目標留在原地承受）。</summary>
        private void Direct()
        {
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (slot == Self || !IsAlive(slot))
                    continue;

                var destination = NeutronData.Evade(slot, NeutronData.Anchors[slot], _lines);
                if (_target[slot].HasValue && Vector2.Distance(_target[slot].Value, destination) < 0.05f)
                    continue;
                _target[slot] = destination;
                Move(slot, Spot(destination, NeutronData.AnchorRadius), Now + 1.2, NeutronData.EndsAt + 1, urgent: true);
            }
        }
    }
}
