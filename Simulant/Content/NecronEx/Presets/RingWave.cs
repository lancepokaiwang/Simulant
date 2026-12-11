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
    // 極 永恆黑暗殲滅戰的「青藍環波」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/RingData.cs。
    [PhaseSelectionOrder(11)]
    internal sealed class RingWave : NecronPreset
    {
        public override string Name => "11 青藍環波（五個月環）";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與魂塊的位置取自實戰的 ACT 記錄檔。\n\n" +
            "場地的四個角落與中心各出現一個青之魂塊，每隔 5 秒依序開始讀條（6.7 秒），讀完時放出月環：靠近魂塊的地方安全。" +
            "要連續躲五個，看哪一個魂塊在讀條就走過去站在它旁邊。\n\n" +
            "被月環打到會附加受傷加重。月環安全區的半徑（6）與順序的規則（同一側兩個 → 中間 → 另一側兩個）是由兩場記錄推得的，不確定。" +
            "魂塊的外觀與讀條的特效沒有實測過。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        /// <summary>串接時巨手要掃的那一排（0 北、1 中、2 南）；沒有巨手時為 -1。</summary>
        internal int SweepRow = -1;
        /// <summary>串接時巨手掃完的時間（以青藍環波讀條為零點）。</summary>
        internal double SweepEndsAt;
        private Vector2[] _order = Array.Empty<Vector2>();
        private SimActor[] _orbs = Array.Empty<SimActor>();
        internal Vector2 LastRing => _order[_order.Length - 1];

        protected override double OpeningLeadIn => 3;

        public RingWave() : base(1)
        {
        }

        protected override void PrepareExercise()
            => _order = RingData.Order(Random.Next(2) == 0, Random.Next(2) == 0, Random.Next(2) == 0);

        protected override void PrepareAdditionalActors(Action ready)
            => AcquireShared("青之魂塊", RingData.Positions.Length, Scene.SoulOrbBaseId, Scene.SoulOrbNameId, actors =>
            {
                _orbs = actors;
                ready();
            });

        protected override SimPosition InitialPartyPosition(int slot) => Spot(RingData.Middle, 2.5f);

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3, SetOpeningEnmity, "開場仇恨");
            BeforeOpening(-2, AttackTopEnmity, "首領普攻");
        }

        private static SimPosition Near(Vector2 orb) => Spot(orb, RingData.StandRadius);
        private static string Describe(Vector2 orb)
            => orb == RingData.Middle ? "中間" : (orb.X > 100 ? "東" : "西") + (orb.Y < 100 ? "北" : "南");

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim("青藍環波：順序 " + string.Join(" → ", _order.Select(Describe)) + "。");
                    CastBoss(ActionId.青藍環波, RingData.CastShown);
                }, "青藍環波讀條")
                .At(RingData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍環波, Boss, null, null, 1, 0.6f), "青藍環波讀條結算")
                .At(RingData.OrbsAppearAt, () =>
                {
                    for (var i = 0; i < _order.Length; i++)
                        _orbs[i].ActorSetPos(new Vector3(_order[i], 0), 0);
                    // 還不知道第一個是哪一個，先在場地中間等。
                    MoveAll(slot => Spot(RingData.Middle, 2), RingData.RingCastAt[0], RingData.RingCastAt[0] + 0.3, urgent: true);
                }, "青之魂塊出現")
                .At(RingData.RingCastAt[0] + 0.3, () => MoveAll(slot => Near(_order[0]), RingData.RingAt(0) - 1.5, RingData.RingAt(0) + 0.1, urgent: true),
                    "走到第一個讀條的魂塊旁邊")
                .At(RingData.RingAt(_order.Length - 1) + 2, Complete, "青藍環波結束");

            for (var i = 0; i < _order.Length; i++)
            {
                var index = i;
                var orb = _order[index];
                timeline
                    .At(RingData.RingCastAt[index], () => _orbs[index].Cast(ActionId.青藍環波_月環, target: _orbs[index],
                        castTime: RingData.RingCastShown, executeOnFinish: false), $"第 {index + 1} 個月環讀條")
                    .At(RingData.RingAt(index), () => ResolveRing(index), $"第 {index + 1} 個月環結算")
                    .At(RingData.RingAt(index) + RingData.OrbFadeDelay, () => _orbs[index].ActorSetPos(new Vector3(ParkedPosition, 0), 0),
                        $"第 {index + 1} 個魂塊消失");
                if (index + 1 < _order.Length)
                    timeline.At(RingData.RingAt(index) + 0.1, () => MoveToNext(index), $"走向第 {index + 2} 個月環");
            }
            return timeline;
        }

        /// <summary>
        /// 上一個月環結算後走向下一個。巨手要掃的是下一個魂塊所在的那一排、而且會在下一個月環結算前掃完時，
        /// 先在那一排外面等巨手掃完再進去。
        /// </summary>
        private void MoveToNext(int index)
        {
            var from = _order[index];
            var to = _order[index + 1];
            var nextAt = RingData.RingAt(index + 1);
            var sweepPending = SweepRow >= 0 && Now < SweepEndsAt && SweepEndsAt < nextAt;
            if (sweepPending && RingData.RowOf(to) == SweepRow && SweepRow == 1 && RingData.RowOf(from) != 1)
            {
                var wait = RingData.WaitOutsideMiddleRow(from, to);
                var resume = SweepEndsAt + 0.1;
                MoveAll(slot => Spot(wait, 1), resume - 0.6, resume, urgent: true);
                Scheduler.Schedule(Origin + resume, () => MoveAll(slot => Near(to), nextAt - 0.4, nextAt + 0.1, urgent: true),
                    "巨手掃完，進中排躲月環");
                return;
            }

            MoveAll(slot => Near(to), nextAt - 1.5, nextAt + 0.1, urgent: true);
        }

        private void ResolveRing(int index)
        {
            var orb = _order[index];
            var actor = _orbs[index];
            var name = $"青藍環波第 {index + 1} 個月環（{Describe(orb)}）";
            Run(new AreaMechanic(name, ActionArea.Donut(RingData.InnerRadius, RingData.OuterRadius), orb)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => actor.ExecuteActionEffect(ActionId.青藍環波_月環, actor, 0, result.HitActors, 8, 0.6f),
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot),
                    "沒有站在魂塊旁邊。").WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        protected override void OnStop()
        {
            base.OnStop();
            foreach (var orb in _orbs)
                if (orb != null && orb.IsActive)
                    orb.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
        }
    }
}
