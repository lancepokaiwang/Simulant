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
    // 極 永恆黑暗殲滅戰的「引導之翼」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/EndsEmbraceData.cs。
    [PhaseSelectionOrder(6)]
    internal sealed class EndsEmbrace : NecronPreset
    {
        public override string Name => "6 引導之翼";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與放置觸手的位置取自實戰的 ACT 記錄檔。\n\n" +
            "全員被點名小圈分散（半徑 3），結算時每個人腳下長出一隻觸手。約 3 秒後每隻觸手朝離它最近的人鎖定方向並開始讀條，再過 3 秒放出直線（長 24、寬 6）。" +
            "和死之恐懼不同的是這次直線有讀條，方向鎖定後可以走開。\n\n" +
            "站位：放置觸手時坦克與治療在外側、DPS 在內側（和死之恐懼相同）。觸手長出來後站到自己觸手的正南方讓直線朝南，方向鎖定後再躲開。\n\n" +
            "小圈重疊的人會陣亡；被直線打到會附加受傷加重。隊友躲避的走法是我自己訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        private const double DropAt = EndsEmbraceData.DropAt;
        private const double LinesCastAt = EndsEmbraceData.LinesCastAt;
        private const double LinesAt = EndsEmbraceData.LinesAt;
        private readonly SimActor[] _hands = new SimActor[8];
        private readonly Vector2?[] _handPositions = new Vector2?[8];
        private readonly float[] _headings = new float[8];
        /// <summary>串接時指定放置觸手的位置（索引為小隊位置）；沒有指定時用記錄檔的平均位置。</summary>
        internal Func<int, Vector2> DropLayout;
        /// <summary>串接時指定引導的位置（小隊位置、自己觸手的位置）；沒有指定時站到觸手正南方。</summary>
        internal Func<int, Vector2, Vector2> BaitLayout;
        /// <summary>串接時直線鎖定後的躲避由後面的段落負責。</summary>
        internal bool SkipDodge;

        protected override double OpeningLeadIn => 3;

        // 八個輔助施法者負責八個小圈。
        public EndsEmbrace() : base(8)
        {
        }

        // 觸手先放在場外遠處，要用時才移到位置上。
        protected override void PrepareAdditionalActors(Action ready) => AcquireHands(_hands, ready);

        protected override SimPosition InitialPartyPosition(int slot) => DropSpot(slot);

        private SimPosition DropSpot(int slot)
            => Spot(DropLayout?.Invoke(slot) ?? EndsEmbraceData.DropPositions[slot], EndsEmbraceData.DropSpotRadius);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static ActionArea Line => ActionArea.Rectangle(EndsEmbraceData.LineLength, EndsEmbraceData.LineWidth);

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () =>
                {
                    CastBoss(ActionId.引導之翼, EndsEmbraceData.CastShown);
                    for (var slot = 0; slot < Arena.Party.Count; slot++)
                        Marker(slot, EndsEmbraceData.SpreadMarker);
                    MoveAll(DropSpot, 3, DropAt + 0.1, urgent: true);
                }, "引導之翼讀條，全員被點名並散開")
                .At(EndsEmbraceData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.引導之翼, Boss, null, null, 1, 0.6f), "引導之翼讀條結算")
                .At(DropAt, ResolveDrops, "小圈結算，腳下長出觸手")
                .At(DropAt + 0.3, () =>
                {
                    for (var slot = 0; slot < Arena.Party.Count; slot++)
                        if (_handPositions[slot].HasValue)
                            Move(slot, Spot(BaitLayout?.Invoke(slot, _handPositions[slot].Value)
                                ?? EndsEmbraceData.BaitPosition(_handPositions[slot].Value), 0.3f), LinesCastAt - 0.6, LinesCastAt + 0.1, urgent: true);
                }, "站到自己觸手的南方準備引導")
                .At(LinesCastAt, LockLines, "觸手鎖定方向並開始讀條")
                .At(LinesAt, ResolveLines, "觸手直線結算")
                .At(LinesAt + 1.2, () =>
                {
                    foreach (var hand in _hands)
                        hand.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                }, "觸手消失")
                .At(LinesAt + 1.8, Complete, "引導之翼結束");

        private void ResolveDrops()
        {
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var circles = new List<SimMechanic>();
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (snapshot.IsDead(slot))
                    continue;

                // 觸手長在小圈結算當下每個人的位置；已陣亡的人沒有觸手。
                var position = snapshot.Get(slot).Position;
                _handPositions[slot] = position;
                _hands[slot].ActorSetPos(new Vector3(position, 0), 0);
                var circle = Spread("引導之翼（小圈分散）", ActionId.引導之翼_小圈, slot, EndsEmbraceData.DropRadius, slot);
                circle.LockedSnapshot = snapshot;
                circles.Add(circle);
            }
            Run(circles);
            foreach (var actor in AliveParty)
                actor.SetStatus(StatusId.魔法受傷加重, EndsEmbraceData.VulnerabilityDuration, 0, Boss);
        }

        private void LockLines()
        {
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var origins = new List<Vector2>();
            var headings = new List<float>();
            for (var slot = 0; slot < _hands.Length; slot++)
            {
                if (!_handPositions[slot].HasValue)
                    continue;

                var origin = _handPositions[slot].Value;
                // 朝當下離這隻觸手最近、還活著的人；沒有活人時朝南。
                var nearest = snapshot.Nearest(origin);
                _headings[slot] = nearest.HasValue ? (float)origin.HeadingTo(nearest.Value.Position) : 0;
                _hands[slot].ActorSetPos(new Vector3(origin, 0), _headings[slot]);
                _hands[slot].Cast(ActionId.壓潰_場中, target: _hands[slot], castTime: EndsEmbraceData.LinesCastShown,
                    omenHeading: _headings[slot], executeOnFinish: false);
                origins.Add(origin);
                headings.Add(_headings[slot]);
            }

            // 方向鎖定後，隊友各自找一個不會被任何直線蓋到的位置。
            if (!SkipDodge)
                MoveAll(slot => Spot(EndsEmbraceData.ChooseDodge(slot, origins, headings, 0.9f), 0.3f), LinesAt - 0.8, LinesAt + 0.3, urgent: true);
        }

        private void ResolveLines()
        {
            var lines = new List<SimMechanic>();
            for (var i = 0; i < _hands.Length; i++)
            {
                if (!_handPositions[i].HasValue)
                    continue;

                var slot = i;
                var hand = _hands[slot];
                var heading = _headings[slot];
                var name = $"觸手直線（{Roles[slot]} 放置的觸手）";
                lines.Add(new AreaMechanic(name, Line, _handPositions[slot].Value)
                {
                    Heading = heading,
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => hand.ExecuteActionEffect(ActionId.壓潰_場中, hand, heading, result.HitActors, 8, 0.6f),
                    Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                        .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }
            Run(lines);
        }
    }
}
