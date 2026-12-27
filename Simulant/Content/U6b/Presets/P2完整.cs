using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从双子进场到六手退场。子预设共享场上的本体、血量和小队。</summary>
    [PhaseSelectionOrder(2.9)]
    internal sealed class P2完整 : U6bPreset
    {
        public override string Name => "P2 完整階段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description => "完整練習 P2 開場至 P2.5 結束。沿用單獨練習的解法設定。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(InitialMaleTank), "雙 T 拉怪", 0, "面向正北，M 在西側，F 在東側。",
                (0, "MT 初始在左側（M）"),
                (1, "MT 初始在右側（F）"))
        };

        internal int InitialMaleTank { get; set; }
        protected override int HelperCount => 20;

        private const double SynergyAt = 27.75;
        private const double LandingAt = SynergyAt + P21协作程序PT.EndAt;
        private const double LimitlessAt = LandingAt + 15.5;

        private P22协作程序LB _limitless;

        /// <summary>每次主动攻击的主目标被防护程序屏蔽时都提醒，武装戍卫由二运预设处理。</summary>
        internal override void OnPlayerAbility(PlayerActionResult result)
        {
            _limitless?.OnPlayerAbility(result);
            // 双子会交换形态，按结算时的主目标结果判断，避免通知到达时防护程序已经解除。
            if (result.IsAutoAttack || result.PrimaryAttackResolution != PlayerAbilityResolution.Ineffective)
                return;

            var self = new[] { Self };
            Report(MechanicError.Rule("防護程式", self, "本次攻擊無效，請切換到另一名歐米茄。")
                .WithAttribution(self, "自身攻擊了防護程式遮蔽的目標"));
        }

        protected override void PrepareBosses() => Scene.PrepareTwins(entrance: true);

        internal override SimPosition InitialPartyPosition(int slot) => P21协作程序PT.TwinPosition(slot, InitialMaleTank);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
            => InitialMaleTank = options.Read(nameof(InitialMaleTank), 0);

        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic(out var endAt);
            return timeline.At(endAt, Complete, "P2 結束");
        }

        /// <summary>双子的击破时刻各抽一次。F 退场即为步进环形零点，返回的结束时刻相对本段开场。</summary>
        internal SimTimeline BuildMechanic(out double endAt)
        {
            var maleAt = 113.6 - 2 + 8 * Random.NextDouble();
            var femaleAt = 136.05 + 5 * Random.NextDouble();
            var timeline = BuildTwinOpening();
            timeline.At(0, () => PlayTwinHp(maleAt, femaleAt), "雙子血量");
            timeline.At(SynergyAt, CreateSubPreset<P21协作程序PT>().BuildMechanic());
            _limitless = CreateSubPreset<P22协作程序LB>();
            var rings = CreateSubPreset<P25分散分摊>();
            timeline.At(LandingAt, BuildLandedTwins());
            timeline.At(LimitlessAt - 0.4, _limitless.Announce, "協作程式 LB 對白");
            timeline.At(LimitlessAt, _limitless.BuildMechanic());
            timeline.At(maleAt, BuildMaleDefeat());
            timeline.At(122.4, () => MoveAll(GatherAtFemale, (123.9, 126.4), femaleAt), "宇宙記憶後靠近 F");
            timeline.At(femaleAt, DefeatFemale, "打斷鐳射驟雨");
            timeline.At(femaleAt, rings.BuildMechanic());
            endAt = femaleAt + P25分散分摊.EndAt;
            return timeline;

            // F 位于北侧集合圆的北端。近战取以 F 为北端的小圆，最远距目标圈 2.5 米。
            SimPosition GatherAtFemale(int slot)
            {
                if (!IsMelee(slot))
                    return rings.InitialPartyPosition(slot);

                var female = Scene.OmegaM2F;
                var radius = (female.Entity.HitboxRadius + 2.5f) / 2;
                return SimPosition.Ellipse(female.Pos + new Vector2(0, radius), radius);
            }
        }

        /// <summary>双子初次登场，分组处理防御程序和两发太阳射线。</summary>
        private SimTimeline BuildTwinOpening()
        {
            var male = Scene.OmegaM2F;
            var female = Scene.OmegaF2M;
            var timeline = new SimTimeline();
            timeline.At(0, OpeningTwins, "雙子登場，保持開場分組");
            timeline.At(0.95, () => male.PlayTimeline(7747), "西側 M 登場");
            timeline.At(0.95, () => female.PlayTimeline(7747), "東側 F 登場");
            timeline.At(2.05, () => Scene.StartP2Combat(false, InitialMaleTank), "雙子可選中");
            timeline.At(3.25, () => male.BeginCast(Actions.防御程序M), "防禦程式 M");
            timeline.At(3.25, () => female.BeginCast(Actions.防御程序F), "防禦程式 F");
            timeline.At(6.25, ResolveProtection, "雙子各對四人施加防護程式");
            timeline.At(9.4, () => OmegaMF.SolarRay(this, male, Actions.太阳射线M, "太陽射線 M"), "太陽射線 M");
            timeline.At(9.4, () => OmegaMF.SolarRay(this, female, Actions.太阳射线F, "太陽射線 F"), "太陽射線 F");
            timeline.At(14.7, () => MoveAll(InitialPartyPosition, (16, 19), SynergyAt), "太陽射線後在各自一側調整站位");
            timeline.Repeat(19, 3.05, 3, _ => AutoAttackTwin(male, Actions.AutoAttack_P2M), "M 普攻");
            timeline.Repeat(19, 3.05, 3, _ => AutoAttackTwin(female, Actions.AutoAttack_P2F), "F 普攻");
            timeline.At(27.7, () => Scene.EntityManager.BattleTalk(7634, 35803, 6000, actorId: female.Id), "協作程式 PT 對白");
            timeline.At(SynergyAt + 2, () => Provoke(1 - InitialMaleTank, male), "東側坦克挑釁即將變為 F 的 M");
            timeline.At(SynergyAt + 3.15, () => Provoke(InitialMaleTank, female), "西側坦克挑釁即將變為 M 的 F");
            return timeline;

            void Provoke(int slot, SimActor target)
            {
                if (IsSimulated(slot)) // 繁中服分支：示範模式下自己的替身也要照做
                    Scene.Party[slot].Provoke(target);
            }
        }

        private void OpeningTwins()
        {
            // 会话已经应用了 P2 的音乐，补记入场时的切歌事件，供宝宝椅初始化一运。
            Scene.EntityManager.LogDirector(DirectorCommand.SetBaseBgm, Scene.P2.BGM);
            Scene.EntityManager.BattleTalk(7633, 35802, 6000, actorId: Scene.OmegaM2F.Id);
            MoveAll(slot => Scene.Party[slot].Pos, 0, 14.7, urgent: true);
        }

        /// <summary>血量跟随原实体。F 在 M 退场解除无敌后才继续掉血，双子各自提前 50 毫秒降至 1，供退场技能记录。</summary>
        private void PlayTwinHp(double maleAt, double femaleAt)
        {
            new SimHpTrack(
                (0, Npcs.欧米茄F2M.MaxHp), (7.88, 3755062), (17.84, 3098227), (26.88, 2600712),
                (33.85, 2286662), (LandingAt, 2286662), (65.83, 2270909), (74.85, 1974824),
                (83.91, 1681385), (93.8, 1206173), (104.87, 539840), (maleAt - 0.05, 1))
                .Play(Scene.OmegaF2M, TimelineOrigin);
            new SimHpTrack(
                (0, Npcs.欧米茄M2F.MaxHp), (5.83, 4052128), (14.87, 3551684), (26.88, 3173947),
                (33.85, 2978039), (LandingAt, 2978039), (71.85, 2577258), (83.91, 2000602),
                (87.8, 1768090), (maleAt, 1768090), (femaleAt - 0.05, 1))
                .Play(Scene.OmegaM2F, TimelineOrigin);
        }

        /// <summary>防御程序从 M 开始交替选取离各自最远、尚未分组的队员，每人只会命中一次。</summary>
        private void ResolveProtection()
        {
            var male = Scene.OmegaM2F;
            var female = Scene.OmegaF2M;
            var malePosition = male.Pos;
            var femalePosition = female.Pos;
            var remaining = Scene.Snapshot().Members.ToList();
            var maleHits = new SimActor[4];
            var femaleHits = new SimActor[4];
            for (var i = 0; i < 4; i++)
            {
                maleHits[i] = TakeFarthest(malePosition);
                femaleHits[i] = TakeFarthest(femalePosition);
            }

            // 防护程序没有施加者，按技能命中名单延迟生效，不在生效时重新选人。
            foreach (var actor in male.Execute(Actions.防御程序M, hits: maleHits).HitActors)
                actor.SetStatus(Statuses.防护程序M.Delay(0.75));
            foreach (var actor in female.Execute(Actions.防御程序F, hits: femaleHits).HitActors)
                actor.SetStatus(Statuses.防护程序F.Delay(0.75));

            SimActor TakeFarthest(Vector2 center)
            {
                var target = remaining.OrderByDescending(member => Vector2.DistanceSquared(member.Position, center)).First();
                remaining.Remove(target);
                return target.Actor;
            }
        }

        /// <summary>从一运落地计时。两具本体保留上天前的仇恨，各自追随当前一仇。</summary>
        private SimTimeline BuildLandedTwins()
        {
            var male = Scene.OmegaF2M;
            var female = Scene.OmegaM2F;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.StartP2Combat(landed: true, maleTank: null), "雙子交換形態後落地");
            timeline.At(0, PullTwins, "將 M 拉回場中");
            timeline.Repeat(3, 3.04, 5, _ => AutoAttackTwin(female, Actions.AutoAttack_P2F), "F 普攻");
            timeline.Repeat(4.05, 3.02, 2, _ => AutoAttackTwin(male, Actions.AutoAttack_P2M), "M 普攻");
            timeline.At(5, CheckTankSwap, "檢查換 T");
            timeline.At(9.2, () => OmegaMF.EquipShield(this, male), "本體 M 合成盾");
            timeline.At(20.45, ClearProtection, "防護程式解除");
            return timeline;
        }

        /// <summary>M 的一仇穿过场中，在对侧距目标圈 2.5 米处停下，使 M 追到场中。双子同仇时优先拉 M。</summary>
        private void PullTwins()
        {
            var male = Scene.OmegaF2M;
            var tankM = male.GetPartyEnmityOrder()[0];
            var tankF = Scene.OmegaM2F.GetPartyEnmityOrder()[0];
            var pull = Center + Vector2.Normalize(Center - male.Pos) * (male.Entity.HitboxRadius + 2.5f);
            Move(Scene.Party.IndexOf(tankM), SimPosition.Ellipse(pull, 0.75f), (1, 2), 15.7);
            if (tankF != tankM)
                Move(Scene.Party.IndexOf(tankF), SimPosition.Ellipse(Center + new Vector2(0, 5), 1), (2.0, 3.8), 15.7);
        }

        private void CheckTankSwap()
        {
            if ((PlayerSlot == Role8.MT || PlayerSlot == Role8.ST) &&
                Scene.OmegaF2M.GetPartyEnmityOrder()[0] == Scene.OmegaM2F.GetPartyEnmityOrder()[0])
                GameChat.SendEcho("未完成換 T");
        }

        private void ClearProtection()
        {
            foreach (var actor in Scene.Party)
            {
                actor.RemoveStatus(Statuses.防护程序M);
                actor.RemoveStatus(Statuses.防护程序F);
            }
        }

        /// <summary>M 退场后解除 F 的无敌，液化演出从本轮 M 的击破时刻起算。</summary>
        private SimTimeline BuildMaleDefeat()
        {
            var male = Scene.OmegaF2M;
            return new SimTimeline()
                .At(0, DefeatMale, "M 退場，F 解除無敵")
                .At(1.05, () => Scene.NextDummy(male.Pos).Execute(Actions.变形演出1), "M 液化特效")
                .At(1.15, () => OmegaMF.Liquid(male, true), "M 液化")
                .At(2.2, () => male.Execute(Actions.变形演出2), "M 液化動作")
                .At(2.75, () => male.SetModelState(11), "M 液態待機");
        }

        private void DefeatMale()
        {
            var male = Scene.OmegaF2M;
            HideTwin(male);
            male.RemoveStatus(Statuses.武装戍卫);
            male.Execute(Actions.双子退场M);
            Scene.OmegaM2F.RemoveStatus(Statuses.无敌_P2);
            Scene.EntityManager.SetCombatTarget(Scene.OmegaM2F);

            // M 的击破时刻不固定，提前解除近战的回中指令，让其追击 F。关闭自动攻击时继续回中。
            foreach (var slot in AllSlots)
                if (IsSimulated(slot) && IsMelee(slot) && Scene.Party[slot].BehaviorOptions.AttackTarget)
                    Scene.Party[slot].StopMoving();
        }

        private bool IsMelee(int slot) => SimJobActions.For(Scene.Party[slot].Job)?.Melee == true;

        private void DefeatFemale()
        {
            var female = Scene.OmegaM2F;
            female.StopCasting();
            HideTwin(female);
            female.Execute(Actions.双子退场F);
        }
    }
}
