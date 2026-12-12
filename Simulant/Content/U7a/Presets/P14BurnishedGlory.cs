using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服移植時新增。原作者沒有這段機制的預設；資料取自 BossMod FRUStates.P1BurnishedGlory 與 FRUEnums.cs：
    // 絕命戰士對自身讀條 5 秒，半徑 40 的全體攻擊並附帶流血。流血狀態的編號在公開資料中查不到，本預設不附加。
    [PhaseSelectionOrder(1.4)]
    internal sealed class P14光焰圆光 : U7aPreset
    {
        public override string Name => "P1-4 光焰圓光";
        public override string Author => "Claude（依 BossMod 資料）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照。\n\n" +
            "絕命戰士讀條 5 秒的全體攻擊。實戰會附帶流血，流血狀態的編號查不到，本預設只演傷害本身。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot))
        };

        private const float CastDuration = 5;
        protected override double OpeningLeadIn => 4;

        public P14光焰圆光() : base(8, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-4, () => FaceTopEnmity(Boss), "絕命戰士仇恨");
            foreach (var time in new[] { -3.5, -0.5 })
                ScheduleAtOrNow(time, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
        }

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () => CastFrom(Boss, ActionId.光焰圆光, CastDuration), "光焰圓光讀條")
                .At(CastDuration, () => Boss.ExecuteActionEffect(ActionId.光焰圆光, Boss, null, Scene.Party, 8, 0.8f), "光焰圓光全體傷害")
                .At(CastDuration + 2.5, Complete, "光焰圓光結束");
    }
}
