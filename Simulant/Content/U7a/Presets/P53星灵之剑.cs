using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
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
    internal enum PolarizingOrder
    {
        TMRH,
        THMR,
        TMRT
    }

    [PhaseSelectionOrder(5.3)]
    internal sealed class P53星灵之剑 : U7aPreset
    {
        private const PolarizingOrder DefaultOrder = PolarizingOrder.TMRH;

        public override PhaseData Phase => Scene.P5;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PreparePandora(ready);

        public override string Name => "P5-3 星靈之劍";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "星靈之劍的四輪左右分攤。按所選順序擋槍，回中躲開光暗餘波，擋槍者受到耐性降低需要換邊。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            U7aExerciseOptions.Direction(nameof(Facing), "潘多拉朝向"),
            new ComboBoxOption<PolarizingOrder>(nameof(Order), "擋槍職能順序", DefaultOrder, new Map<PolarizingOrder>
            {
                [PolarizingOrder.TMRH] = "T → 近 → 遠 → H",
                [PolarizingOrder.THMR] = "T → H → 近 → 遠",
                [PolarizingOrder.TMRT] = "T → 近 → 遠 → T"
            })
        };

        internal static PolarizingOrder ConfiguredOrder(Configuration configuration)
            => configuration.OptionsFor<P53星灵之剑>().Read(nameof(Order), DefaultOrder);

        [SimOption] public ExerciseDirection Facing { get; set; }
        [SimOption] public PolarizingOrder Order { get; set; }
        /// <summary>第幾輪（1～2，不是介面選項；繁中服分支新增，模擬重播）。</summary>
        internal int RoundOccurrence { get; set; } = 1;
        /// <summary>從 P5 完整的某一輪開始重播時，那一輪實際用的潘多拉面向（弧度；不是介面選項，繁中服分支新增）。</summary>
        internal float? RoundFacing { get; set; }

        private Round _round;

        public P53星灵之剑() : base(PandoraAutoAttack.NextHelperIndex, 9707)
        {
        }

        protected override void PrepareExercise()
            => _round = new Round(this, 0, RoundOccurrence, Order, RoundFacing ?? (float)Facing.DirToRad(8));

        protected override SimPosition InitialPartyPosition(int slot) => _round.InitialPartyPosition(slot);

        protected override SimTimeline BuildExercise()
        {
            var timeline = _round.Build();
            timeline.At(27.1, Complete, "星靈之劍結束");
            return timeline;
        }

        internal sealed class Round : Simulant.SimReplay.IReplaySegmentOwner
        {
            private const int RoundCount = 4;
            private const double RoundInterval = 4.645;
            private static double BossCastAt(int round) => round == 0 ? 0 : 8.675 + RoundInterval * (round - 1);
            private static double BossHitAt(int round) => 6.514 + RoundInterval * round;
            private static double BeamCastAt(int round) => 6.598 + RoundInterval * round;
            private static double BeamHitAt(int round) => 7.096 + RoundInterval * round;
            private static double AftershockAt(int round) => 9.204 + RoundInterval * round;
            private static readonly ActionId[] BeamActions = { ActionId.光之波涛_直线, ActionId.暗之波涛_直线 };
            private static readonly ActionId[] AftershockActions = { ActionId.光之波涛_余波, ActionId.暗之波涛_余波 };
            private static readonly StatusId[] ResistanceDown = { StatusId.光属性耐性大幅降低, StatusId.暗属性耐性大幅降低 };
            private static readonly string[] Colors = { "光", "暗" };

            private readonly U7aPreset _preset;
            private readonly Scene _scene;
            private readonly double _offset;
            private readonly int _occurrence;
            // 繁中服分支（重播跳轉）：這一輪的段落（P5 完整裡才有）；Build 的節點包上段落閘門，重播從之後接續時整輪不執行。
            private readonly Simulant.Simulation.SegmentStreams _segment;
            private readonly float? _startFacing;
            private readonly PolarizingOrder _order;
            private float _facing;
            private readonly ActionArea _beamArea;
            private readonly int?[] _bait = new int?[2];
            private readonly float[] _beamHeading = new float[2];

            private volatile bool _facingDecided;

            internal Round(U7aPreset preset, double offset, int occurrence, PolarizingOrder order, float? facing = null)
            {
                _preset = preset;
                _scene = preset.Scene;
                _offset = offset;
                _occurrence = occurrence;
                _order = order;
                _startFacing = facing;
                _beamArea = ActionArea.FromAction(BeamActions[0]);
                _facing = facing.GetValueOrDefault();
                // 繁中服分支（模擬重播，使用者決定 2026-12-13）：P5 完整裡每一輪星靈之劍是自己的段落（鍵是單獨預設的類別全名）。
                // 這一輪沒有抽籤，段落用來對齊時間與從這一輪開始重播。
                if (!(preset is P53星灵之剑))
                    _segment = preset.IssueRoundSegment(this, typeof(P53星灵之剑), preset.Origin + offset);
            }

            /// <summary>單獨預設的選項值，加上實際用的潘多拉面向（這一輪開始後才知道）。</summary>
            IReadOnlyList<KeyValuePair<string, string>> Simulant.SimReplay.IReplaySegmentOwner.DescribeOptionValues()
            {
                var values = new List<KeyValuePair<string, string>>
                {
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(Order), _order),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(RoundOccurrence), _occurrence)
                };
                if (_facingDecided)
                    values.Add(Simulant.SimReplay.ReplayOptionValue.Of(nameof(RoundFacing), (float?)_facing));
                return values;
            }

            internal SimPosition InitialPartyPosition(int slot) => Stack(0, slot);

            internal SimTimeline Build()
                => _segment == null ? BuildRound() : Simulant.Simulation.SegmentGate.Wrap(BuildRound(), _segment);

            private SimTimeline BuildRound()
            {
                var timeline = new SimTimeline();
                timeline.At(0, () =>
                {
                    _facing = _startFacing ?? _scene.PandoraHeading;
                    _facingDecided = true;
                    _scene.LockPandoraFacing();
                    if (_startFacing.HasValue)
                    {
                        _scene.FacePandora(_facing);
                        GameMarkers.PlaceWaymarks(WaymarkLayout.Center(100, 100).Rotate(_facing)
                            .At("A", -5, 5).At("1", -7, 7).At("3", -9, 9)
                            .At("B", 5, 5).At("2", 7, 7).At("4", 9, 9)
                            .At("C", 0, 8).At("D", 0, 10.5));
                    }
                    MoveAll(slot => Stack(0, slot), BeamCastAt(0) - 0.35, BeamHitAt(0));
                }, "就位並放置擋槍標點");

                for (var round = 0; round < RoundCount; round++)
                    AddRound(timeline, round);

                if (_occurrence == 1)
                {
                    timeline.At(19.279, () => _scene.ShowDialogue(_preset.Self, 41, Scene.GaiaNameId), "蓋婭的星靈之劍臺詞");
                    timeline.At(24.286, () => _scene.ShowDialogue(_preset.Self, 42, Scene.RyneNameId), "琳的星靈之劍臺詞");
                    PandoraAutoAttack.Add(timeline, _scene, 25.784, 26.463, _preset);
                }
                PandoraAutoAttack.Add(timeline, _scene, 22.599, 23.292, _preset);
                timeline.At(22.78, () => _scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "星靈之劍結束後跟隨一仇轉向");
                return timeline;
            }

            private void AddRound(SimTimeline timeline, int round)
            {
                var action = round == 0 ? ActionId.星灵之剑_首轮 : ActionId.星灵之剑_后续;
                timeline.At(BossCastAt(round), () => CastFrom(_scene.Pandora, action, round == 0 ? 6.2f : 2.2f, _scene.PandoraHeading), $"第 {round + 1} 輪星靈之劍讀條");
                timeline.At(BossHitAt(round), () =>
                {
                    _scene.Pandora.ExecuteActionEffect(action, _scene.Pandora, _scene.PandoraHeading, null, 1, 2.1f);
                    var snapshot = PartySnapshot.Capture(_scene.Party);
                    for (var side = 0; side < BeamActions.Length; side++)
                        _scene.PlaceHelper(HelperIndex(round, side), Center, SelectBeam(snapshot, side));
                }, $"第 {round + 1} 輪星靈之劍結算");
                timeline.At(BeamCastAt(round), () => CastBeams(round), $"第 {round + 1} 輪光暗分攤鎖定及讀條");
                var aftershock = AftershockAt(round);
                timeline.At(BeamHitAt(round), () =>
                {
                    ResolveBeams(round);
                    MoveAll(Dodge, aftershock - 0.25, aftershock, true);
                }, $"第 {round + 1} 輪光暗分攤結算");
                timeline.At(aftershock, () =>
                {
                    ResolveAftershocks(round);
                    if (round + 1 < RoundCount)
                        MoveAll(slot => Stack(round + 1, slot), BeamCastAt(round + 1) - 0.28, BeamHitAt(round + 1), true);
                }, $"第 {round + 1} 輪光暗無目標餘波");
            }

            private void CastBeams(int round)
            {
                var snapshot = PartySnapshot.Capture(_scene.Party);
                for (var side = 0; side < BeamActions.Length; side++)
                {
                    _beamHeading[side] = SelectBeam(snapshot, side);
                    var helper = _scene.PlaceHelper(HelperIndex(round, side), Center, _beamHeading[side]);
                    helper.Cast(BeamActions[side], target: helper, castTime: 0.2f, omenHeading: _beamHeading[side], executeOnFinish: false);
                }
            }

            private float SelectBeam(PartySnapshot snapshot, int side)
            {
                var closest = snapshot.Members.Where(member => Side(member.Position) == side)
                    .OrderBy(member => Vector2.DistanceSquared(member.Position, Center)).Select(member => (PartyMemberSnapshot?)member)
                    .FirstOrDefault();
                _bait[side] = closest?.Slot;
                return closest.HasValue && closest.Value.Position != Center
                    ? (float)Center.HeadingTo(closest.Value.Position) : (float)LineHeading(side);
            }

            private void ResolveBeams(int round)
            {
                var snapshot = PartySnapshot.Capture(_scene.Party);
                _scene.Run(new[] { Stack(round, 0, snapshot), Stack(round, 1, snapshot) });
            }

            private AreaMechanic Stack(int round, int side, PartySnapshot snapshot)
            {
                var name = $"第 {round + 1} 輪{Colors[side]}之波濤";
                var front = Front(round, side);
                var target = _bait[side];
                var heading = _beamHeading[side];
                var opposite = _beamHeading[1 - side];
                var expected = Enumerable.Range(0, 8).Where(slot => Side(round, slot) == side).ToArray();
                var blocked = snapshot.Members.Where(member => member.Actor.Entity.HasStatus(ResistanceDown[side]))
                    .Select(member => member.Slot).ToArray();
                bool DoubleHit(PartyMemberSnapshot member) => _beamArea.Contains(member.Position, Center, opposite);

                return new AreaMechanic(name, _beamArea, Center)
                {
                    Heading = heading,
                    LockedSnapshot = snapshot,
                    RequiredPlayers = 4,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Check = members =>
                    {
                        if (members.Any(DoubleHit))
                            return "有隊員同時站在光暗兩道直線內。";
                        if (members.Any(member => blocked.Contains(member.Slot)))
                            return "有隊員帶著同屬性耐性降低參加分攤。";
                        return target == front ? null : "本輪最前方應由指定職能擋槍。";
                    },
                    Visual = result =>
                    {
                        var helper = _scene.Helpers[HelperIndex(round, side)];
                        helper.ExecuteActionEffect(BeamActions[side], helper, heading, result.HitActors, 8, 2.1f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕光之波濤（直線）40317、暗之波濤（直線）40318（資料每輪一次，78.51～92.42、190.76～204.66 秒各四輪），每道約四人。
                        _preset.IncomingHit(BeamActions[side], result.HitActors);
                        _preset.RefreshStatus(result, StatusId.魔法受伤加重, 1, helper);
                        if (target.HasValue && result.Participants.Any(member => member.Slot == target))
                        {
                            var slot = target.Value;
                            _preset.Scheduler.ScheduleRelativeToNode(0.60, () => _preset.RefreshStatus(slot, ResistanceDown[side], Data.FruFailureRules.ResistanceSeconds, helper), "擋槍者獲得耐性降低");
                        }
                    },
                    Failed = result =>
                    {
                        var inLine = result.Participants.Any(member => member.Slot == _preset.Self);
                        var ownBait = target != front && (target == _preset.Self || front == _preset.Self);
                        var ownPosition = inLine
                            ? blocked.Contains(_preset.Self) || DoubleHit(snapshot.Get(_preset.Self)) || !expected.Contains(_preset.Self) && result.Participants.Count > 4
                            : expected.Contains(_preset.Self) && result.Participants.Count < 4;
                        _preset.Report(result.DescribeBaitFailure(name, expected, front, target)
                            .WithAttribution(ownBait || ownPosition ? new[] { _preset.Self } : Array.Empty<int>()), result);
                    }
                };
            }

            private void ResolveAftershocks(int round)
            {
                var snapshot = PartySnapshot.Capture(_scene.Party);
                _scene.Run(Enumerable.Range(0, AftershockActions.Length).Select(side =>
                {
                    var name = $"第 {round + 1} 輪{Colors[side]}之波濤餘波";
                    var heading = _beamHeading[side];
                    var helper = _scene.PlaceHelper(HelperIndex(round, side), Center, heading);
                    return new AreaMechanic(name, _beamArea, Center)
                    {
                        Heading = heading,
                        LockedSnapshot = snapshot,
                        MaxPlayers = 0,
                        FailureSeverity = MechanicFailureSeverity.Warning,
                        Visual = result =>
                        {
                            var action = AftershockActions[side];
                            helper.ExecuteActionEffect(action, helper, heading, result.HitActors, 8, 2.1f);
                            if (DeathOnFailure)
                                _preset.RefreshStatus(result, Data.FruFailureRules.WaveResistance(action), Data.FruFailureRules.ResistanceSeconds, helper);
                        },
                        Failed = result => _preset.Report(result.DescribeFailure(name, Array.Empty<int>())
                            .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                    };
                }));
            }

            private void MoveAll(Func<int, SimPosition> positions, double arrive, double hold, bool urgent = false)
                => _preset.MoveAll(positions, _offset + arrive, _offset + hold, urgent);

            private static int HelperIndex(int round, int side) => (round % 2) * 2 + side;

            internal int Side(int round, int slot)
            {
                var first = FirstBait(slot);
                return (slot & 1) ^ (round > first ? 1 : 0);
            }

            internal int Front(int round, int side)
                => Enumerable.Range(0, 8).First(slot => Side(round, slot) == side &&
                    (FirstBait(slot) == round || (_order == PolarizingOrder.TMRT && round == 3 && slot < 2)));

            internal int Side(Vector2 position)
                => (position - Center).Project(_facing).Right < 0 ? 0 : 1;

            internal double LineHeading(int side) => _facing + (side == 0 ? 135 : -135).Deg();

            internal SimPosition Stack(int round, int slot)
            {
                var side = Side(round, slot);
                var front = Front(round, side) == slot;
                // 两个径向区间不相交。最外侧队员与挡枪者角度最多相差 14°，仍在宽 6 米的直线内。
                return SimPosition.AnnularSector(Center, front ? 5.65f : 9.9f, LineHeading(side), front ? 0.65f : 1.1f, 7.Deg());
            }

            internal SimPosition Dodge(int slot)
                => SimPosition.AnnularSector(Center, slot < 4 ? 8.3f : 10.5f, _facing + π, 1.1f, 9.Deg());

            private int FirstBait(int slot)
            {
                var role = slot / 2;
                if (_order == PolarizingOrder.THMR || role == 0)
                    return role;
                if (role == 1)
                    return _order == PolarizingOrder.TMRT ? 4 : 3;
                return role - 1;
            }

        }
    }
}
