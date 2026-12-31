using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从协作程序 LB 起读到宇宙记忆结算。</summary>
    [PhaseSelectionOrder(2.2)]
    internal sealed partial class P22协作程序LB : U6bPreset
    {
        public override string Name => "P2-2 協作程式 LB";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description => "協作程式 LB 至宇宙記憶 AoE。北側集合引導直條，MT 接北線，ST 接南線。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        protected override int HelperCount => 10;
        private const double EndAt = 44.5;

        /// <summary>保护期间每次以 F 为主目标的主动攻击都提醒，平 A 和攻击 M 时的溅射不计。</summary>
        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            // 武装戍卫使 F 受到零伤害。防护程序使攻击无效，由完整阶段单独提醒。
            if (result.IsAutoAttack || result.PrimaryAttackResolution != PlayerAbilityResolution.ZeroDamage ||
                result.PrimaryAttackTarget?.Identity != Scene.OmegaM2F.Entity.Identity)
                return;

            var self = new[] { Self };
            Report(MechanicError.Rule("歐米茄武裝戍衛", self, "歐米茄 F 受到保護，請攻擊歐米茄 M。")
                .WithAttribution(self, "自身攻擊了受保護的 F"));
        }

        protected override void PrepareBosses()
            => Scene.PrepareLandedTwins(SimPosition.Ellipse(Center, 5).Sample(MovementRandom), transition: false);

        internal override SimPosition InitialPartyPosition(int slot) => ArrowBait;

        internal void Announce() => Scene.EntityManager.BattleTalk(7634, 35804, 6000, actorId: Scene.OmegaM2F.Id);

        internal override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () => Scene.StartP2Combat(true), "雙子可選中")
                .At(0, Announce, "協作程式 LB 對白")
                .At(0, BuildMechanic())
                .At(EndAt, Scene.OmegaM2F.StopCasting, "單練結束，取消鐳射驟雨")
                .At(EndAt, Complete, "二運結束");

        /// <summary>双子归位后 M 展翼、F 读激光骤雨。七个分身依次处理刀光剑舞、天箭、陨石、盾击与宇宙记忆。</summary>
        internal SimTimeline BuildMechanic()
        {
            var male = Scene.OmegaF2M;
            var female = Scene.OmegaM2F;
            var timeline = new SimTimeline();
            timeline.At(0, () => male.Cast(Actions.协作程序LB_M), "協作程式 LB（M）");
            timeline.At(0, () => female.Cast(Actions.协作程序LB_F), "協作程式 LB（F）");
            timeline.At(0, () => MoveAll(ArrowBait, (2.5, 4.3), 14.7), "北側集合引導射手天箭");
            timeline.At(0.1, SpawnLimitlessClones, "生成七個協作程式 LB 分身");
            timeline.At(8.1, RevealLimitlessClones, "北側眼睛與五個場外分身登場");
            timeline.At(8.1, () => ReturnTwin(male, Actions.双子归位M, Center), "M 跳回場中");
            timeline.At(8.1, () => ReturnTwin(female, Actions.双子归位F, FemaleLanding), "F 跳回北側");
            timeline.At(9.2, () => male.ActorMove(male.Pos3D, 0, 90), "M 落地後轉向南");
            timeline.Repeat(9.2, 0.3, 4, TurnFemale, "F 落地後轉向南");
            timeline.At(9.9, () => female.SetStatus(Statuses.无敌_P2), "F 無敵");
            timeline.At(10, () => male.Execute(Actions.欧米茄武装戍卫), "歐米茄武裝戍衛");
            timeline.At(10, () => female.Cast(Actions.激光骤雨, heading: 0), "鐳射驟雨狂暴讀條");
            timeline.At(10.15, LinkBlades, "刀光劍舞連線");
            timeline.At(10.25, () => _arrowHeading = OmegaMF.SagittariusArrow(this, _archerM, Scene.Party[Self]), "射手天箭鎖定本機方向");
            timeline.At(10.3, () => OmegaMF.EquipShield(this, _shieldM), "分身合成盾");
            timeline.At(10.7, CollectBlades, "坦克接線");

            // 展翼动作与持续特效同时生效，554 指定武装戍卫的状态特效。
            timeline.At(11.4, () => male.SetModelState(31), "M 展翼");
            timeline.At(11.4, () => male.SetStatus(Statuses.武装戍卫, 554, male), "M 武裝戍衛特效");
            timeline.At(14.15, MoveBlades, "坦克拉線至場邊");
            timeline.At(14.7, AvoidArrow, "人群躲射手天箭和刀光劍舞");
            timeline.At(18.85, BaitShield, "盾連擊 S 引導與人群回中");

            timeline.At(23.55, () => DismissClones(2.2, _bladeF, _bladeM), "刀光劍舞分身退場");
            timeline.At(24.15, () => OmegaMF.Meteors(this, _meteorF), "三人獵物與隕石頭標");
            timeline.At(24.45, () => OmegaMF.ShieldCombo(this, _shieldM, AllSlots, ResolveShield), "盾連擊 S 讀條");
            timeline.At(28.55, () => DismissClones(2.35, _archerM), "射手天箭分身退場");
            timeline.At(31.1, RevealMemory, "宇宙記憶分身登場");
            timeline.At(33.05, () => MoveAll(SimPosition.Ellipse(Center, 4), (34.5, 36.5), 43), "分攤後回中");

            timeline.At(35.8, () => DismissClones(2.35, _shieldM), "盾連擊 S 分身退場");
            timeline.At(36.2, () => OmegaMF.CosmoMemory(this, _memoryF, _memoryM), "宇宙記憶眼睛發光");
            timeline.At(37.4, () => DismissClones(2.35, _meteorF), "隕石流星分身退場");
            timeline.At(44.4, () => DismissClones(2.2, _memoryF, _memoryM), "宇宙記憶分身退場");
            return timeline;
        }

        private static readonly Vector2 FemaleLanding = new Vector2(100, 90);

        /// <summary>归位动作朝向落点，先原地转身，0.8 秒后仍保持跳跃方向落地。</summary>
        private void ReturnTwin(SimActor twin, ActionDef action, Vector2 destination)
        {
            twin.FollowTopEnmity = EnmityFollowMode.Disabled;
            var heading = (float)twin.JudgementPosition.HeadingTo(destination);
            var landing = new Vector3(destination, 0);
            twin.ExecuteAt(action, landing, heading, hits: new[] { twin });
            Scheduler.ScheduleRelativeToNode(0.1, () => twin.ActorMove(twin.Pos3D, heading, 90), "雙子轉向落點");
            Scheduler.ScheduleRelativeToNode(0.8, () => FinishJump(twin, destination, heading), "雙子落地");
        }

        private void TurnFemale(int step)
        {
            // F 从北经西转向南，每次最多转过 75°。最后一次转向前起读激光骤雨。
            var heading = (float)Math.Min(0, -170 + 75 * step).Deg();
            Scene.OmegaM2F.ActorMove(new Vector3(FemaleLanding, 0), heading, 90);
        }
    }
}
