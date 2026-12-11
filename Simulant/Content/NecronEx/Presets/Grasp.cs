using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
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

namespace Simulant.Content.NecronEx.Presets
{
    internal enum GraspPattern
    {
        Any, TwoAny, OneAny, MiddleSouth, NorthSouth, NorthMiddle, North, Middle, South
    }

    // 極 永恆黑暗殲滅戰的「黑暗巨腕＋拖入」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/GraspData.cs。
    [PhaseSelectionOrder(8)]
    internal sealed class Grasp : NecronPreset
    {
        public override string Name => "8 黑暗巨腕（拖入）";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與巨手的位置取自實戰的 ACT 記錄檔。\n\n" +
            "場地由北到南分成三排。一隻或兩隻巨手出現在場邊並與首領連線，約 11.4 秒後橫掃自己所在的那一整排，共兩段、相隔約 0.7 秒。" +
            "實戰中被第二段掃到會被抓進異空間，要打死裡面的小怪才能回來；模擬器沒有重現異空間，被第二段掃到視為陣亡。只被第一段掃到沒有後果。\n\n" +
            "記錄檔中兩隻巨手出現過「中排＋南排」與「北排＋南排」，一隻巨手出現過北排、中排、南排。" +
            "巨手的模型與連線的外觀沒有實測過，可能和實戰不同。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<GraspPattern>(nameof(Pattern), "巨手的位置", GraspPattern.Any, new Map<GraspPattern>
            {
                [GraspPattern.Any] = "隨機",
                [GraspPattern.TwoAny] = "兩隻（隨機）",
                [GraspPattern.OneAny] = "一隻（隨機）",
                [GraspPattern.MiddleSouth] = "兩隻：中排＋南排（北排安全）",
                [GraspPattern.NorthSouth] = "兩隻：北排＋南排（中排安全）",
                [GraspPattern.NorthMiddle] = "兩隻：北排＋中排（南排安全）",
                [GraspPattern.North] = "一隻：北排",
                [GraspPattern.Middle] = "一隻：中排",
                [GraspPattern.South] = "一隻：南排"
            })
        };

        [SimOption] public GraspPattern Pattern { get; set; }

        /// <summary>串接時由別的段落負責走位（例如同時在躲月環）。</summary>
        internal bool SkipMoves;
        private const int FirstSecondHelper = 0;
        private int[] _rows = Array.Empty<int>();
        private bool[] _east = Array.Empty<bool>();
        // 每隻巨手兩個實體：連線用的與施放拖入的。最多兩隻。
        private readonly SimActor[] _tetherActors = new SimActor[2];
        private readonly SimActor[] _handActors = new SimActor[2];

        /// <summary>有巨手的排（0 北、1 中、2 南）。</summary>
        internal int[] DangerRows => _rows;
        internal int SafeRow => GraspData.SafeRow(_rows);

        protected override double OpeningLeadIn => 3;

        // 兩個輔助施法者負責拖入的第二段。
        public Grasp() : base(2)
        {
        }

        protected override void PrepareExercise()
        {
            var pattern = Pattern;
            if (pattern == GraspPattern.Any)
                pattern = Random.Next(2) == 0 ? GraspPattern.TwoAny : GraspPattern.OneAny;
            if (pattern == GraspPattern.TwoAny)
                pattern = new[] { GraspPattern.MiddleSouth, GraspPattern.NorthSouth, GraspPattern.NorthMiddle }[Random.Next(3)];
            if (pattern == GraspPattern.OneAny)
                pattern = new[] { GraspPattern.North, GraspPattern.Middle, GraspPattern.South }[Random.Next(3)];
            switch (pattern)
            {
                case GraspPattern.MiddleSouth: _rows = new[] { 1, 2 }; break;
                case GraspPattern.NorthSouth: _rows = new[] { 0, 2 }; break;
                case GraspPattern.NorthMiddle: _rows = new[] { 0, 1 }; break;
                case GraspPattern.North: _rows = new[] { 0 }; break;
                case GraspPattern.Middle: _rows = new[] { 1 }; break;
                default: _rows = new[] { 2 }; break;
            }

            // 巨手在東緣或西緣是隨機的；兩隻時一東一西（記錄檔的三次都是如此）。
            var firstEast = Random.Next(2) == 0;
            _east = _rows.Select((row, index) => index == 0 ? firstEast : !firstEast).ToArray();
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 串接時整個流程共用同一組巨手。
            var shared = Embedded ? SharedGraspActors : null;
            if (shared != null)
            {
                Array.Copy(shared, 0, _tetherActors, 0, 2);
                Array.Copy(shared, 2, _handActors, 0, 2);
                ready();
                return;
            }

            var actorReady = SimScene.WhenAllActorsReady(4, () =>
            {
                if (Embedded)
                    SharedGraspActors = _tetherActors.Concat(_handActors).ToArray();
                ready();
            });
            for (var i = 0; i < 2; i++)
            {
                var index = i;
                SpawnMechanicActor(Scene.GraspTetherBaseId, Scene.GraspNameId, ParkedPosition, 0, actor =>
                {
                    _tetherActors[index] = actor;
                    actorReady();
                });
                SpawnMechanicActor(Scene.GraspHandBaseId, Scene.GraspNameId, ParkedPosition, 0, actor =>
                {
                    _handActors[index] = actor;
                    actorReady();
                });
            }
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 92 + slot * 2.2f), 2);

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3, SetOpeningEnmity, "開場仇恨");
            BeforeOpening(-2, AttackTopEnmity, "首領普攻");
        }

        private static readonly string[] RowNames = { "北排", "中排", "南排" };
        private static ActionArea Sweep => ActionArea.Rectangle(GraspData.Length, GraspData.Width);

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(GraspData.AppearAt, () =>
                {
                    _host.LogSim("黑暗巨腕：巨手在" + string.Join("、", _rows.Select((row, index) => RowNames[row] + (_east[index] ? "東緣" : "西緣"))) +
                        "，安全的是" + string.Join("、", Enumerable.Range(0, 3).Where(row => !_rows.Contains(row)).Select(row => RowNames[row])) + "。");
                    for (var i = 0; i < _rows.Length; i++)
                    {
                        var position = new Vector3(GraspData.HandPosition(_rows[i], _east[i]), 0);
                        var heading = GraspData.HandHeading(_east[i]);
                        _tetherActors[i].ActorSetPos(position, heading);
                        _handActors[i].ActorSetPos(position, heading);
                        _tetherActors[i].TetherTo(Boss, GraspData.TetherId);
                    }
                }, "巨手出現在場邊並與首領連線")
                .At(0, () => CastBoss(ActionId.黑暗巨腕, GraspData.CastShown), "黑暗巨腕讀條")
                .At(1.2, () =>
                {
                    if (!SkipMoves)
                        MoveAll(slot => Spot(GraspData.RowPosition(slot, SafeRow), GraspData.SpotRadius), 7, GraspData.SecondAt + 0.2, urgent: true);
                }, "到沒有巨手的那一排")
                .At(GraspData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.黑暗巨腕, Boss, null, null, 1, 0.6f), "黑暗巨腕讀條結算")
                .At(GraspData.DragCastAt, () =>
                {
                    for (var i = 0; i < _rows.Length; i++)
                    {
                        var heading = GraspData.HandHeading(_east[i]);
                        _handActors[i].Cast(ActionId.拖入, target: _handActors[i], castTime: GraspData.DragCastShown, omenHeading: heading,
                            executeOnFinish: false);
                        CastFromHelper(FirstSecondHelper + i, ActionId.拖入_第二段, GraspData.HandPosition(_rows[i], _east[i]), heading,
                            GraspData.SecondCastShown);
                    }
                }, "拖入讀條")
                .At(GraspData.DragAt, () => Resolve(first: true), "拖入結算")
                .At(GraspData.SecondAt, () => Resolve(first: false), "拖入第二段結算")
                .At(GraspData.SecondAt + 0.6, Hide, "巨手消失")
                .At(GraspData.SecondAt + 1.8, Complete, "黑暗巨腕結束");

        /// <summary>
        /// 拖入的兩段都是同一排。〔記錄檔〕只被第一段打到、第二段前離開的人沒有任何後果（三人次）；
        /// 被第二段打到的人會被抓進異空間（兩人次）。所以第一段只播放演出，第二段才判定。
        /// </summary>
        private void Resolve(bool first)
        {
            if (first)
            {
                var snapshot = PartySnapshot.Capture(Arena.Party);
                for (var i = 0; i < _rows.Length; i++)
                {
                    var heading = GraspData.HandHeading(_east[i]);
                    var hit = snapshot.InArea(Sweep, GraspData.HandPosition(_rows[i], _east[i]), heading)
                        .Where(member => !PartySnapshot.IsDead(member)).Select(member => member.Actor).ToArray();
                    _handActors[i].ExecuteActionEffect(ActionId.拖入, _handActors[i], heading, hit, 8, 0.6f);
                }
                return;
            }

            var sweeps = new List<SimMechanic>();
            for (var i = 0; i < _rows.Length; i++)
            {
                var index = i;
                var origin = GraspData.HandPosition(_rows[index], _east[index]);
                var heading = GraspData.HandHeading(_east[index]);
                var name = "拖入（" + RowNames[_rows[index]] + "）";
                sweeps.Add(new AreaMechanic(name, Sweep, origin)
                {
                    Heading = heading,
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Fatal,
                    Visual = result =>
                    {
                        var helper = Helper(FirstSecondHelper + index, origin, heading);
                        helper.ExecuteActionEffect(ActionId.拖入_第二段, helper, heading, result.HitActors, 8, 0.6f);
                    },
                    Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot),
                        "被巨手抓走（實戰中會被抓進異空間）。").WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }
            Run(sweeps);
        }

        private void Hide()
        {
            for (var i = 0; i < _rows.Length; i++)
            {
                _tetherActors[i].CancelTether();
                _tetherActors[i].ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                _handActors[i].ActorSetPos(new Vector3(ParkedPosition, 0), 0);
            }
        }

        protected override void OnStop()
        {
            base.OnStop();
            foreach (var actor in _tetherActors)
                if (actor != null && actor.IsActive)
                    actor.CancelTether();
        }
    }
}
