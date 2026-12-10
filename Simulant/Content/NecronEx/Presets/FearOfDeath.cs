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
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum FearOfDeathPattern
    {
        Any, First, Second, Third
    }

    // 極 永恆黑暗殲滅戰的「死之恐懼」（繁中服分支新增）。
    // 時間、觸手位置取自使用者提供的 ACT 記錄檔，數值、來源與分配規則在 Data/FearOfDeathData.cs。
    [PhaseSelectionOrder(2)]
    internal sealed class FearOfDeath : NecronPreset
    {
        public override string Name => "2 死之恐懼";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增。時間與觸手位置取自實戰的 ACT 記錄檔。\n\n" +
            "首領讀條後全體傷害，接著場上八個位置出現圓形範圍，圓形結算後各長出一隻觸手。" +
            "每隻觸手會朝離它最近的人放一條直線（長 24、寬 6）。每個人各引導一隻，把直線帶向場外。\n\n" +
            "不要站在圓形範圍裡（會被附加受傷加重）。被兩條以上的直線打到會陣亡。\n\n" +
            "分配：八隻觸手分成四個直排。坦克與治療引導外側直排，DPS 引導內側直排；同一直排北邊是坦克或 D1／D2，南邊是治療或 D3／D4。" +
            "左半場是 MT、H1、D1、D3，右半場是 ST、H2、D2、D4。外側的人站到觸手的場外側，內側北邊的人站到觸手北邊，內側南邊的人站到觸手南邊。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<FearOfDeathPattern>(nameof(Pattern), "觸手排法", FearOfDeathPattern.Any, new Map<FearOfDeathPattern>
            {
                [FearOfDeathPattern.Any] = "隨機",
                [FearOfDeathPattern.First] = "排法一：外側偏南、內側偏北",
                [FearOfDeathPattern.Second] = "排法二：外側偏北、內側偏南",
                [FearOfDeathPattern.Third] = "排法三：記錄檔只出現過一次的排法"
            })
        };

        [SimOption] public FearOfDeathPattern Pattern { get; set; }

        private const double CirclesAppearAt = FearOfDeathData.CirclesAppearAt;
        private const double CirclesAt = FearOfDeathData.CirclesAt;
        private const double LinesAt = FearOfDeathData.LinesAt;
        private readonly SimActor[] _hands = new SimActor[8];
        private Vector2[] _spots;
        private int[] _assigned;

        protected override double OpeningLeadIn => 3;

        // 八個輔助施法者負責八個圓形範圍。
        public FearOfDeath() : base(8)
        {
        }

        protected override void PrepareExercise()
        {
            var index = Pattern == FearOfDeathPattern.Any ? Random.Next(FearOfDeathData.Patterns.Length) : (int)Pattern - 1;
            _spots = FearOfDeathData.Patterns[index];
            _assigned = FearOfDeathData.AssignSlots(_spots);
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 觸手先生成在場外遠處，圓形範圍結算時才移到位置上。
            var actorReady = SimScene.WhenAllActorsReady(_hands.Length, ready);
            for (var i = 0; i < _hands.Length; i++)
            {
                var index = i;
                SpawnMechanicActor(Scene.HandBaseId, Scene.HandNameId, ParkedPosition, 0, actor =>
                {
                    _hands[index] = actor;
                    actorReady();
                });
            }
        }

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3, SetOpeningEnmity, "開場仇恨");
            BeforeOpening(-2, AttackTopEnmity, "首領普攻");
        }

        protected override SimPosition InitialPartyPosition(int slot) => PreSpot(slot);

        private static SimPosition PreSpot(int slot)
            => Spot(FearOfDeathData.PrePositions[slot], FearOfDeathData.PrePositionRadius);

        private SimPosition BaitSpot(int slot)
            => Spot(FearOfDeathData.BaitPosition(_spots, Array.IndexOf(_assigned, slot)), 0.4f);

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () =>
                {
                    CastBoss(ActionId.死之恐懼, FearOfDeathData.CastShown);
                    MoveAll(PreSpot, 3.5, CirclesAppearAt + 0.4, urgent: true);
                }, "死之恐懼讀條，各自到預備站位")
                .At(FearOfDeathData.RaidwideAt, () => Raidwide(ActionId.死之恐懼), "死之恐懼全體傷害")
                .At(CirclesAppearAt, () =>
                {
                    _host.LogSim("死之恐懼：觸手位置 " + string.Join("、", _spots.Select((spot, i) =>
                        FormattableString.Invariant($"({spot.X:0},{spot.Y:0})→{Roles[_assigned[i]]}"))));
                    for (var i = 0; i < _spots.Length; i++)
                        CastGround(i, ActionId.死之恐懼_圓, _spots[i], FearOfDeathData.CircleCastShown);
                }, "觸手位置顯示圓形範圍")
                // 圓形範圍結算前就要站定，不能在走位途中被圓形打到。
                .At(CirclesAppearAt + 0.4, () => MoveAll(BaitSpot, CirclesAt - 0.6, LinesAt + 0.2, urgent: true), "各自到觸手旁準備引導")
                .At(CirclesAt, () =>
                {
                    Run(_spots.Select((spot, i) => (SimMechanic)Avoid("觸手位置的圓形範圍", ActionId.死之恐懼_圓, spot, i,
                        ActionArea.Circle(FearOfDeathData.CircleRadius), severity: MechanicFailureSeverity.Warning)));
                    for (var i = 0; i < _hands.Length; i++)
                        _hands[i].ActorSetPos(new Vector3(_spots[i], 0), 0);
                }, "圓形範圍結算，觸手出現")
                .At(LinesAt, ResolveLines, "觸手直線")
                .At(LinesAt + 1.6, () =>
                {
                    foreach (var hand in _hands)
                        hand.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                }, "觸手消失")
                .At(LinesAt + 2.2, Complete, "死之恐懼結束");

        private void ResolveLines()
        {
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var line = ActionArea.Rectangle(FearOfDeathData.LineLength, FearOfDeathData.LineWidth);
            var hits = new int[Arena.Party.Count];
            var lines = new List<SimMechanic>();
            for (var i = 0; i < _spots.Length; i++)
            {
                var index = i;
                var origin = _spots[index];
                // 每隻觸手瞄準離它最近、還活著的人；全員陣亡時不發動。
                var nearest = snapshot.Nearest(origin);
                if (!nearest.HasValue)
                    continue;

                var target = nearest.Value;
                var heading = (float)origin.HeadingTo(target.Position);
                foreach (var member in snapshot.InArea(line, origin, heading))
                    if (!PartySnapshot.IsDead(member))
                        hits[member.Slot]++;

                if (target.Slot != _assigned[index])
                    Report(MechanicError.Rule("觸手引導", new[] { target.Slot },
                        $"這隻觸手原本由 {Roles[_assigned[index]]} 引導，實際瞄準了 {Roles[target.Slot]}。")
                        .WithAttribution(target.Slot == Self || _assigned[index] == Self ? new[] { Self } : Array.Empty<int>()));

                // 直線本身只負責演出與紀錄；被打到幾條在下面統一判定。
                lines.Add(new AreaMechanic($"觸手直線（{Roles[_assigned[index]]}）", line, origin)
                {
                    LockedSnapshot = snapshot,
                    Heading = heading,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        var hand = _hands[index];
                        hand.ActorSetPos(new Vector3(origin, 0), heading);
                        hand.ExecuteActionEffect(ActionId.壓潰_引導, hand, heading, result.HitActors, 8, 0.6f);
                        // 實戰中每次命中都附加短暫的物理受傷加重。
                        foreach (var member in result.Participants)
                            if (IsAlive(member.Slot))
                                member.Actor.SetStatus(StatusId.物理受傷加重, FearOfDeathData.LineVulnerabilityDuration, 0, Boss);
                    }
                });
            }
            Run(lines);

            // 每條直線附帶短時間的物理受傷加重；同時被兩條以上打到視為陣亡。〔推論〕依據：記錄檔中每次命中都附加 0.96 秒的物理受傷加重。
            var doubled = Enumerable.Range(0, hits.Length).Where(slot => hits[slot] >= 2).ToArray();
            if (doubled.Length != 0)
            {
                Report(MechanicError.Rule("觸手直線", doubled, "同時被兩條以上的直線打到。").WithAttribution(doubled));
                Kill(doubled, "觸手直線");
            }
        }
    }
}
