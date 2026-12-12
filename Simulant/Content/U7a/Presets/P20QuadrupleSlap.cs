using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服移植時新增。原作者沒有這段機制的預設；資料取自 BossMod FRUStates.P2QuadrupleSlap、FRU.cs、FRUEnums.cs：
    // 第一擊對仇恨第一位讀條 5 秒（附加易傷），1.7 秒後第二擊讀條 2.5 秒，兩擊相隔 4.1 秒。
    // cactbot 記錄第一擊會附加狀態 0x1042，但持續時間查不到，本預設不附加狀態，改為同一人吃兩擊時提示。
    [PhaseSelectionOrder(2.0)]
    internal sealed class P20四剑斩 : U7aPreset
    {
        public override PhaseData Phase => Scene.P2;
        public override string Name => "P2-0 四劍斬";
        public override string Author => "Claude（依 BossMod、cactbot 資料）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照。\n\n" +
            "兩段式死刑：第一擊讀條 5 秒並附加易傷，4.1 秒後第二擊。兩擊之間要換坦，或由同一人開無敵吃兩擊。\n\n" +
            "隊友坦克會在第一擊後自動挑釁。你是副坦時要自己挑釁；同一人吃兩擊時只會提示，不會判定死亡（易傷狀態的持續時間查不到，沒有模擬）。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        private const float FirstCast = 5;
        private const double SecondCastAt = FirstCast + 1.7;
        private const float SecondCast = 2.5f;
        private SimActor _firstTarget;

        protected override double OpeningLeadIn => 4;

        public P20四剑斩() : base(8, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, 0, lightForm: false, ready: ready);

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-4, () => Scene.SetTankTarget(Scene.Shiva), "冰巫女仇恨");
            foreach (var time in new[] { -3.5, -0.5 })
                ScheduleAtOrNow(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
        }

        private SimActor TopEnmity() => Scene.Shiva.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0];

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () => Scene.Shiva.Cast(ActionId.四剑斩_第一击, target: TopEnmity(), castTime: FirstCast, executeOnFinish: false), "四劍斬第一擊讀條")
                .At(FirstCast, () =>
                {
                    _firstTarget = TopEnmity();
                    Scene.Shiva.ExecuteActionEffect(ActionId.四剑斩_第一击, _firstTarget, null, null, 1, 0.6f);
                }, "四劍斬第一擊")
                .At(FirstCast + 0.5, () =>
                {
                    // 另一位坦克挑釁；那位坦克是玩家本人時由玩家自己處理。
                    for (var slot = 0; slot < 2 && slot < Scene.Party.Count; slot++)
                    {
                        var tank = Scene.Party[slot];
                        if (!ReferenceEquals(tank, _firstTarget) && IsSimulated(slot))
                            Scene.EntityManager.UsePartyEnmityAction(tank, true, Scene.Shiva);
                    }
                }, "隊友坦克挑釁")
                .At(SecondCastAt, () => Scene.Shiva.Cast(ActionId.四剑斩_第二击, target: TopEnmity(), castTime: SecondCast, executeOnFinish: false), "四劍斬第二擊讀條")
                .At(SecondCastAt + SecondCast, () =>
                {
                    var target = TopEnmity();
                    Scene.Shiva.ExecuteActionEffect(ActionId.四剑斩_第二击, target, null, null, 1, 0.6f);
                    if (ReferenceEquals(target, _firstTarget))
                        _host.LogSim("四劍斬兩擊都打在同一人身上：實戰需要無敵，否則會因易傷死亡。");
                }, "四劍斬第二擊")
                .At(SecondCastAt + SecondCast + 2, Complete, "四劍斬結束");
    }
}
