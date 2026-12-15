using Simulant.Content.U7a.Data;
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
    /// <summary>四劍斬的處理方式（繁中服分支 2026-12-12，使用者說明：繁中打法通常 MT 開無敵單吃，也有隊伍換 T）。</summary>
    internal enum QuadrupleSlapHandling
    {
        MtInvulnerable,
        TankSwap
    }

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
            "處理方式（選項）：「MT 無敵單吃」時模擬的 MT 在第一擊前開無敵、兩擊都自己吃（繁中打法通常這樣）；「換 T」時隊友坦克在第一擊後自動挑釁，你是副坦時要自己挑釁。\n" +
            "同一人吃兩擊時只會提示，不會判定死亡（易傷狀態的持續時間查不到，沒有模擬）。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<QuadrupleSlapHandling>(nameof(Handling), "處理方式", QuadrupleSlapHandling.MtInvulnerable, new Map<QuadrupleSlapHandling>
            {
                [QuadrupleSlapHandling.MtInvulnerable] = "MT 無敵單吃（繁中打法常見）",
                [QuadrupleSlapHandling.TankSwap] = "換 T（副坦挑釁）"
            })
        };

        [SimOption(IsOptional = true)] public QuadrupleSlapHandling Handling { get; set; }

        // 坦克無敵：職業 → （技能, 狀態），編號已和繁中客戶端核對（2026-12-12）。
        private static readonly Dictionary<uint, (uint Action, ushort Status)> Invulnerability = new Dictionary<uint, (uint, ushort)>
        {
            [19] = (30, 82),       // 騎士：神聖領域
            [21] = (43, 409),      // 戰士：死鬥
            [32] = (3638, 810),    // 暗黑騎士：行屍走肉
            [37] = (16152, 1836)   // 絕槍戰士：超火流星
        };
        private static readonly ushort[] InvulnerabilityStatuses = { 82, 409, 810, 811, 1836 };

        private void UseInvulnerability()
        {
            // 繁中服分支：開無敵的是第一擊讀條鎖定的人。
            var tank = LockedCastTarget(_firstCastTarget, TopEnmity);
            var slot = Scene.Party.IndexOf(tank);
            if (slot < 0 || !IsSimulated(slot) || !Invulnerability.TryGetValue((uint)tank.Entity.Job, out var invulnerable))
                return;
            tank.ExecuteAction(invulnerable.Action, tank);
            tank.SetStatus(invulnerable.Status, 10, 0, tank);
        }

        private const float FirstCast = 5;
        // 繁中服分支（2026-12-15）：〔FF Logs〕四劍斬第一擊給坦克的物理受傷加重（4162）持續 15 秒。
        private const float SlapVulnerabilitySeconds = 15;
        private const double SecondCastAt = FirstCast + 1.7;
        private const float SecondCast = 2.5f;
        private SimActor _firstTarget;
        // 繁中服分支：兩擊各自在讀條開始時鎖定目標，結算打同一人（見 U7aPreset.LockedCastTarget）。
        private SimActor _firstCastTarget, _secondCastTarget;

        protected override double OpeningLeadIn => 4;

        public P20四剑斩() : base(8, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, 0, lightForm: false, ready: ready);

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-4, () => Scene.SetTankTarget(Scene.Shiva), "冰巫女仇恨");
            // 繁中服分支（2026-12-14）：串接執行（P2 完整、全程）時不放開場前的兩次普攻。
            // 〔FF Logs〕9 場公開通關紀錄裡，冰巫女可以選中（P2 +4.06）到四劍斬（+10.30）之間都沒有普攻，
            // 第一次普攻在四劍斬開始讀條後 12.2 秒（+22.50），由 P2 完整安排。單獨練習時照舊。
            if (Embedded)
                return;
            foreach (var time in new[] { -3.5, -0.5 })
                ScheduleAtOrNow(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
        }

        private SimActor TopEnmity() => Scene.Shiva.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0];

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () =>
                {
                    _firstCastTarget = TopEnmity();
                    Scene.Shiva.Cast(ActionId.四剑斩_第一击, target: _firstCastTarget, castTime: FirstCast, executeOnFinish: false);
                    ShowHeadMarker(_firstCastTarget, HeadMarkerData.TankBuster); // 繁中服分支：〔FF Logs〕第一擊讀條開始時死刑標記（第二擊紀錄沒有）
                }, "四劍斬第一擊讀條")
                .At(FirstCast - 1.5, () =>
                {
                    if (Handling == QuadrupleSlapHandling.MtInvulnerable)
                        UseInvulnerability();
                }, "MT 開無敵")
                .At(FirstCast, () =>
                {
                    _firstTarget = LockedCastTarget(_firstCastTarget, TopEnmity);
                    Scene.Shiva.ExecuteActionEffect(ActionId.四剑斩_第一击, _firstTarget, null, null, 1, 0.6f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕四劍斬第一擊打中的坦克同時得到物理受傷加重（4162，15 秒），
                    // 先結算這一擊，再上狀態（第一擊自己不吃加倍；第二擊與期間的普攻吃）。沒勾選時不附加（維持原本只提示的行為）。
                    IncomingHit(ActionId.四剑斩_第一击, new[] { _firstTarget });
                    if (IncomingActive)
                        _firstTarget.SetStatus(StatusId.物理受伤加重_四剑斩, SlapVulnerabilitySeconds, 0, Scene.Shiva);
                }, "四劍斬第一擊")
                .At(FirstCast + 0.5, () =>
                {
                    if (Handling == QuadrupleSlapHandling.MtInvulnerable)
                        return;
                    // 另一位坦克挑釁；那位坦克是玩家本人時由玩家自己處理。
                    for (var slot = 0; slot < 2 && slot < Scene.Party.Count; slot++)
                    {
                        var tank = Scene.Party[slot];
                        if (!ReferenceEquals(tank, _firstTarget) && IsSimulated(slot))
                            Scene.EntityManager.UsePartyEnmityAction(tank, true, Scene.Shiva);
                    }
                }, "隊友坦克挑釁")
                .At(SecondCastAt, () =>
                {
                    _secondCastTarget = TopEnmity();
                    Scene.Shiva.Cast(ActionId.四剑斩_第二击, target: _secondCastTarget, castTime: SecondCast, executeOnFinish: false);
                }, "四劍斬第二擊讀條")
                .At(SecondCastAt + SecondCast, () =>
                {
                    var target = LockedCastTarget(_secondCastTarget, TopEnmity);
                    Scene.Shiva.ExecuteActionEffect(ActionId.四剑斩_第二击, target, null, null, 1, 0.6f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。同一人吃兩擊時，第一擊的物理受傷加重讓這一擊加倍（減傷表 4162）。
                    IncomingHit(ActionId.四剑斩_第二击, new[] { target });
                    if (ReferenceEquals(target, _firstTarget) && !InvulnerabilityStatuses.Any(status => target.Entity.HasStatus(status)))
                        _host.LogSim("四劍斬兩擊都打在同一人身上：實戰需要無敵，否則會因易傷死亡。");
                }, "四劍斬第二擊")
                .At(SecondCastAt + SecondCast + 2, Complete, "四劍斬結束");
    }
}
