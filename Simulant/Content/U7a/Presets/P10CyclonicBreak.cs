using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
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
    internal enum CyclonicBreakVariant
    {
        Any, Stack, Spread
    }

    internal enum CyclonicBreakStackRole
    {
        Any, Supports, Dps
    }

    // 繁中服移植時新增。原作者沒有這段機制的預設；時間、技能編號與範圍取自公開資料，沒有實戰回放可對照：
    // BossMod FRUStates.P1CyclonicBreakPowderMarkTrail、P1CyclonicBreak.cs、FRUEnums.cs，以及 cactbot futures_rewritten.txt。
    // 讀條 6.5 秒；讀條結束後約 0.7 秒第一發扇形瞄準每名玩家，之後每 2 秒一發，共四發。
    // 第二發落在第一發的原方向，第三、四發各再順時針轉 22.5°；分攤或分散與第二發同時結算。
    // 第三發後 0.8 秒開始連鎖爆印刻的 5 秒讀條。
    [PhaseSelectionOrder(1.0)]
    internal sealed class P10旋风破 : U7aPreset
    {
        public override string Name => "P1-0 暴風破";
        public override string Author => "Claude（依 BossMod、cactbot 資料）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照，演出細節可能與實戰有出入。\n\n" +
            "開場的暴風破（四發扇形連發），接連鎖爆印銘刻。第一發瞄準每名玩家，先在自己的方位引導；第二發打在同一位置，並同時結算雙人分攤或八人分散；" +
            "第三、四發各順時針再轉半格。走位為「原位引導 → 半格 → 回原位 → 半格」。\n\n" +
            "站位：MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北。" +
            "分攤時 DPS 順時針、坦克與治療逆時針各走半格會合（MT+D3、H2+D4、ST+D2、H1+D1）；分散時全員順時針走半格並站遠。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<CyclonicBreakVariant>(nameof(Variant), "分攤或分散", CyclonicBreakVariant.Any, new Map<CyclonicBreakVariant>
            {
                [CyclonicBreakVariant.Any] = "隨機",
                [CyclonicBreakVariant.Stack] = "雙人分攤",
                [CyclonicBreakVariant.Spread] = "八人分散"
            }),
            new ComboBoxOption<CyclonicBreakStackRole>(nameof(StackRole), "分攤點名對象", CyclonicBreakStackRole.Any, new Map<CyclonicBreakStackRole>
            {
                [CyclonicBreakStackRole.Any] = "隨機",
                [CyclonicBreakStackRole.Supports] = "坦克與治療",
                [CyclonicBreakStackRole.Dps] = "DPS"
            })
        };

        private const int ConeHelperStart = 8;
        // 以下時間依公開 FFLogs 記錄（RrMJFhDNnHYkVfL1 fight 3）校正：開怪後 7.179 秒開始讀條（顯示 6.2 秒）、14.262 秒第一發、每發間隔 2.05 秒；
        // 19.249 秒開始讀連鎖爆印銘刻（顯示 4.7 秒）、24.246 秒附加連鎖爆印（16 秒）。
        // 數值集中在 Data/CyclonicBreakData.cs（與分身版共用，含各項來源）；這裡保留原本的名稱。
        private const float CastDuration = CyclonicBreakData.BossCastDuration;
        private const double FirstConeAt = CyclonicBreakData.BossFirstConeAt;
        private const double ConeInterval = CyclonicBreakData.ConeInterval;
        private const float ConeRange = CyclonicBreakData.ConeRange;
        private const float ConeAngle = CyclonicBreakData.ConeAngle;
        private const float SpotRadius = CyclonicBreakData.SpotRadius;
        private const float PairRadius = CyclonicBreakData.PairRadius;
        private const float SpreadRadius = CyclonicBreakData.SpreadRadius;
        private const double TankbusterCastAt = CyclonicBreakData.BossTankbusterCastAt;
        private const float TankbusterCastDuration = CyclonicBreakData.TankbusterCastDuration;
        private const float PowderMarkDuration = CyclonicBreakData.PowderMarkDuration;
        private static readonly double HalfStep = CyclonicBreakData.HalfStep;
        private static readonly double[] SpotHeadings = CyclonicBreakData.SpotHeadings;
        private static readonly int[] Partners = CyclonicBreakData.Partners;

        private readonly float[] _coneHeadings = new float[8];
        private readonly bool[] _coneActive = new bool[8];
        private bool _stack;
        private bool _stackOnSupports;

        [SimOption] public CyclonicBreakVariant Variant { get; set; }
        [SimOption] public CyclonicBreakStackRole StackRole { get; set; }
        protected override double OpeningLeadIn => 4;
        /// <summary>串接執行且有開場倒數時，倒數結束前首領不普攻。</summary>
        internal bool SkipOpeningAttacks;

        public P10旋风破() : base(16, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _stack = Variant == CyclonicBreakVariant.Any ? Random.Next(2) == 0 : Variant == CyclonicBreakVariant.Stack;
            _stackOnSupports = StackRole == CyclonicBreakStackRole.Any ? Random.Next(2) == 0 : StackRole == CyclonicBreakStackRole.Supports;
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(SpotPosition(slot), 0.3f);

        private static Vector2 SpotPosition(int slot) => Center + SpotRadius * UnitVector(SpotHeadings[slot]);

        private Vector2 HalfStepPosition(int slot)
        {
            // 分攤時 DPS 順時針、坦克與治療逆時針，兩人在中間會合；分散時全員順時針並站遠。
            var clockwise = !_stack || slot >= 4;
            var heading = SpotHeadings[slot] + (clockwise ? -HalfStep : HalfStep);
            return Center + (_stack ? PairRadius : SpreadRadius) * UnitVector(heading);
        }

        protected override void SchedulePrelude()
        {
            // 完整流程自行安排開怪時的仇恨與普攻。
            if (SkipOpeningAttacks)
                return;
            BeforeOpening(-4, () => FaceTopEnmity(Boss), "絕命戰士仇恨");
            foreach (var time in new[] { -3.5, -0.5 })
                BeforeOpening(time, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
        }

        protected override SimTimeline BuildExercise()
        {
            var castAction = _stack ? ActionId.旋风破_分摊读条 : ActionId.旋风破_分散读条;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    CastFrom(Boss, castAction, CastDuration);
                    MoveAll(slot => Spot(SpotPosition(slot), 0.3f), 1, FirstConeAt + 0.05, urgent: true);
                }, "扇形連發讀條，全隊就引導位")
                .At(CastDuration + 0.3, () => Boss.ExecuteActionEffect(castAction, Boss, null, null, 1, 0.6f), "扇形連發讀條結算")
                .At(FirstConeAt, FirstCones, "第一發扇形：瞄準每名玩家")
                .At(FirstConeAt + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + 1.4, FirstConeAt + ConeInterval + 0.1, urgent: true), "走半格，準備分攤或分散")
                .At(FirstConeAt + ConeInterval, () =>
                {
                    FollowUpCones("第二發扇形", 0);
                    ResolveStackOrSpread();
                }, "第二發扇形與分攤/分散結算")
                .At(FirstConeAt + ConeInterval + 0.1, () => MoveAll(slot => Spot(SpotPosition(slot), 0.3f),
                    FirstConeAt + ConeInterval + 1.4, FirstConeAt + ConeInterval * 2 + 0.1, urgent: true), "回原位")
                .At(FirstConeAt + ConeInterval * 2, () => FollowUpCones("第三發扇形", 1), "第三發扇形")
                .At(FirstConeAt + ConeInterval * 2 + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + ConeInterval * 2 + 1.4, FirstConeAt + ConeInterval * 3 + 0.1, urgent: true), "再走半格")
                .At(TankbusterCastAt, StartTankbuster, "連鎖爆印銘刻讀條")
                .At(FirstConeAt + ConeInterval * 3, () => FollowUpCones("第四發扇形", 2), "第四發扇形")
                .At(TankbusterCastAt + 5.0, ResolveTankbuster, "連鎖爆印銘刻結算")
                .At(TankbusterCastAt + 6.5, Complete, "暴風破結束");
            return timeline;
        }

        private void FirstCones()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var origin = Boss.Pos;
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                var slot = i;
                // 扇形只瞄準還活著的人；沒有被瞄準的人，後續三發也不存在。
                _coneActive[slot] = IsAlive(slot);
                if (!_coneActive[slot])
                    continue;
                var heading = (float)origin.HeadingTo(snapshot.Get(slot).Position);
                _coneHeadings[slot] = heading;
                var cone = HitArea("第一發扇形引導", ActionArea.Cone(ConeRange, ConeAngle), origin, heading, result =>
                {
                    var helper = Helper(ConeHelperStart + slot, origin, heading);
                    helper.ExecuteActionEffect(ActionId.旋风破_首发, helper, heading, result.HitActors, 1, 0.6f);
                }, new[] { slot });
                cone.LockedSnapshot = snapshot;
                cones.Add(cone);
            }
            Run(cones);
        }

        private void FollowUpCones(string name, int steps)
        {
            var origin = Boss.Pos;
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                if (!_coneActive[i])
                    continue;
                var heading = (float)(_coneHeadings[i] - steps * HalfStep);
                cones.Add(Avoid(name, ActionId.旋风破_后续, origin, ConeHelperStart + i, ActionArea.Cone(ConeRange, ConeAngle), heading,
                    MechanicFailureSeverity.Fatal));
            }
            Run(cones);
        }

        private void ResolveStackOrSpread()
        {
            var mechanics = new List<SimMechanic>();
            if (_stack)
            {
                for (var i = 0; i < 4; i++)
                {
                    var original = _stackOnSupports ? i : i + 4;
                    var pair = new[] { original, Partners[original] };
                    // 點名的人已陣亡時改點別人（使用者說明）。改點誰沒有資料，這裡選他的搭檔，兩人原本的站位才仍然成立。
                    var target = RetargetIfDead(original, slot => pair.Contains(slot));
                    if (target < 0)
                        continue;
                    var stack = Stack("雙人分攤", target, 2, pair, ActionId.旋风破_双人分摊);
                    stack.MaxPlayers = 2;
                    mechanics.Add(stack);
                }
            }
            else
            {
                for (var slot = 0; slot < 8; slot++)
                    mechanics.Add(Spread("八人分散", slot, ActionId.旋风破_分散, protectCrystal: false));
            }
            Run(mechanics);
        }

        private SimActor TopEnmity() => Eden.EntityManager.GetPartyEnmityOrder(Boss).FirstOrDefault() ?? Eden.Party[0];

        private void StartTankbuster()
            => Boss.Cast(ActionId.连锁爆印刻, target: TopEnmity(), castTime: TankbusterCastDuration, executeOnFinish: false);

        private void ResolveTankbuster()
        {
            var tank = TopEnmity();
            // 仇恨列表已排除陣亡者；全員陣亡時沒有目標。
            if (!tank.IsActive || tank.Entity.HP == 0)
                return;
            Boss.ExecuteActionEffect(ActionId.连锁爆印刻, tank, null, null, 1, 0.6f);
            // 實戰中這個狀態會在樂園絕技期間引爆（坦克與最近的一人各吃一個圓形範圍），本預設只演到上狀態為止。
            tank.SetStatus(StatusId.连锁爆印, PowderMarkDuration, 0, Boss);
        }
    }
}
