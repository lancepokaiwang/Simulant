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

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的「青藍環波」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/RingData.cs。
    [PhaseSelectionOrder(11)]
    internal sealed class RingWave : NecronPreset
    {
        public override string Name => "11 青藍環波（月環）";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與魂塊的位置取自實戰的 ACT 記錄檔。\n\n" +
            "場地的四個角落與中心各出現一個青之魂塊，每隔 5 秒依序開始讀條（6.7 秒），讀完時放出月環：靠近魂塊的地方安全。" +
            "要連續躲五個，看哪一個魂塊在讀條就走過去站在它旁邊。\n\n" +
            "後半第二次是四個月環的版本：魂塊在場地中心四周，同樣每隔 5 秒一個。\n\n" +
            "被月環打到會附加受傷加重。月環安全區的半徑（6）與順序的規則（同一側兩個 → 中間 → 另一側兩個）是由兩場記錄推得的，不確定。" +
            "月環的提示是魂塊身上往內縮的大圈，縮到最小時結算。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new CheckBoxOption(nameof(Four), "四個月環的版本（後半第二次）", false,
                "勾選時改為四個月環：魂塊在場地中心四周。記錄檔只有一次，順序的規則（從某一個開始繞一圈）是推論。")
        };

        [SimOption(IsOptional = true)] public bool Four { get => FourRings; set => FourRings = value; }

        /// <summary>串接時巨手的橫掃：哪幾排、什麼時候開始與掃完（以青藍環波讀條為零點）。</summary>
        internal readonly List<RingSweep> Sweeps = new List<RingSweep>();
        /// <summary>四個月環的版本（後半第二次）。魂塊在場地中心四周、三排的分界線上。</summary>
        internal bool FourRings;
        private Vector2[] _order = Array.Empty<Vector2>();
        private SimActor[] _orbs = Array.Empty<SimActor>();
        internal Vector2 LastRing => _order[_order.Length - 1];

        protected override double OpeningLeadIn => 3;

        public RingWave() : base(1)
        {
        }

        protected override void PrepareExercise()
            => _order = FourRings
                ? RingData.FourOrder(Random.Next(4), Random.Next(2) == 0)
                : RingData.Order(Random.Next(2) == 0, Random.Next(2) == 0, Random.Next(2) == 0);

        protected override SimPosition InitialPartyPosition(int slot) => Spot(RingData.Middle, 2.5f);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static string Describe(Vector2 orb)
            => orb == RingData.Middle ? "中間" : (orb.X > 100 ? "東" : "西") + (orb.Y < 100 ? "北" : "南");

        /// <summary>
        /// 躲第 index 個月環時站的位置。魂塊在兩排的分界線上時（四個月環的版本），避開這個月環結算前後會被巨手掃的那一排。
        /// </summary>
        private SimPosition Near(int index)
        {
            var at = RingData.RingAt(index);
            var swept = Sweeps.Where(sweep => sweep.To > at - 5 && sweep.From < at + 1).SelectMany(sweep => sweep.Rows).Distinct().ToArray();
            var position = RingData.StandBeside(_order[index], swept);
            return Spot(position, position == _order[index] ? RingData.StandRadius : 0.8f);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim("青藍環波：順序 " + string.Join(" → ", _order.Select(Describe)) + "。");
                    CastBoss(ActionId.青藍環波, RingData.CastShown);
                }, "青藍環波讀條")
                .At(RingData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍環波, Boss, null, null, 1, 0.6f), "青藍環波讀條結算")
                // 魂塊每次都是新生成的（記錄檔：讀條結算後約 0.1 秒全部同時出現，各自的月環結算後消失並移除）。
                // 先前改用同一批實體搬來搬去，第二次青藍環波時就不會出現（使用者實測）。生成需要一點時間，所以提早一點送出。
                .At(RingData.OrbsAppearAt - RingData.SpawnLead, () =>
                {
                    _orbs = new SimActor[_order.Length];
                    for (var i = 0; i < _order.Length; i++)
                    {
                        var index = i;
                        var orbs = _orbs;
                        SpawnMechanicActor(Scene.SoulOrbBaseId, Scene.SoulOrbNameId, _order[index], 0, actor => orbs[index] = actor);
                    }
                }, "生成青之魂塊")
                .At(RingData.OrbsAppearAt, () =>
                {
                    // 還不知道第一個是哪一個，先在場地中間等。
                    MoveAll(slot => Spot(RingData.Middle, 2), RingData.RingCastAt[0], RingData.RingCastAt[0] + 0.3, urgent: true);
                }, "青之魂塊出現")
                .At(RingData.RingCastAt[0] + 0.3, () => MoveAll(slot => Near(0), RingData.RingAt(0) - 1.5, RingData.RingAt(0) + 0.1, urgent: true),
                    "走到第一個讀條的魂塊旁邊")
                .At(RingData.RingAt(_order.Length - 1) + 2, Complete, "青藍環波結束");

            for (var i = 0; i < _order.Length; i++)
            {
                var index = i;
                var orb = _order[index];
                timeline
                    .At(RingData.RingCastAt[index], () =>
                    {
                        var actor = _orbs[index];
                        if (actor == null)
                            return;
                        // 記錄檔：讀條前魂塊收到動畫狀態（第一組、索引 1），也就是月環的提示——往內縮的大圈，縮到最小時結算。
                        actor.ActorControl(ActorControlCategory.SetAnimationState, RingData.ShrinkAnimationGroup, RingData.ShrinkAnimationIndex);
                        actor.Cast(ActionId.青藍環波_月環, target: actor, castTime: RingData.RingCastShown, executeOnFinish: false);
                    }, $"第 {index + 1} 個月環讀條")
                    .At(RingData.RingAt(index), () => ResolveRing(index), $"第 {index + 1} 個月環結算")
                    .At(RingData.RingAt(index) + RingData.OrbFadeDelay, () =>
                    {
                        var actor = _orbs[index];
                        _orbs[index] = null;
                        if (actor != null && actor.IsActive)
                            Arena.EntityManager.Delete(actor);
                    }, $"第 {index + 1} 個魂塊消失");
                if (index + 1 < _order.Length)
                    timeline.At(RingData.RingAt(index) + 0.1, () => MoveToNext(index), $"走向第 {index + 2} 個月環");
            }
            return timeline;
        }

        /// <summary>
        /// 上一個月環結算後走向下一個。五個月環的版本裡，巨手要掃中排、下一個魂塊又在中排、而且會在下一個月環結算前掃完時，
        /// 先在中排外面等巨手掃完再進去。
        /// </summary>
        private void MoveToNext(int index)
        {
            var from = _order[index];
            var to = _order[index + 1];
            var nextAt = RingData.RingAt(index + 1);
            var pending = Sweeps.Where(sweep => Now < sweep.To && sweep.To < nextAt && sweep.Rows.Contains(1)).ToArray();
            if (!FourRings && pending.Length != 0 && RingData.RowOf(to) == 1 && RingData.RowOf(from) != 1)
            {
                var wait = RingData.WaitOutsideMiddleRow(from, to);
                var resume = pending.Max(sweep => sweep.To) + 0.1;
                MoveAll(slot => Spot(wait, 1), resume - 0.6, resume, urgent: true);
                Scheduler.Schedule(Origin + resume, () => MoveAll(slot => Near(index + 1), nextAt - 0.4, nextAt + 0.1, urgent: true),
                    "巨手掃完，進中排躲月環");
                return;
            }

            MoveAll(slot => Near(index + 1), nextAt - 1.5, nextAt + 0.1, urgent: true);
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
                Visual = result =>
                {
                    if (actor != null && actor.IsActive)
                        actor.ExecuteActionEffect(ActionId.青藍環波_月環, actor, 0, result.HitActors, 8, 0.6f);
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot),
                    "沒有站在魂塊旁邊。").WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }
    }
}
