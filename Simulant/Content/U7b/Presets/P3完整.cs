using Simulant.Content.U7b.ActionDefs;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(3.9)]
    internal sealed class P3完整 : U7bPreset
    {
        public override string Name => "P3 完整階段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P34;
        public override string Description => "沿用 P3 各階段的攻略選項，即暴雷順序、麻將引導、黑洞分配方式與標點、踩塔路線。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new DecimalOption(nameof(SecondLead), "擊殺 Boss 2 相比狂暴判定提前秒數", 5, max: 10,
                hint: "艾克斯迪司起讀隕石流星後 10 秒判定狂暴。數值越小擊殺越晚。")
        };

        public double SecondLead { get; set; } = 5;

        protected override int HelperCount => 20;
        protected override string FormatFailure(MechanicError error) => TimedFailure("P3", error);

        protected override void OnStart()
        {
            var first = CreateSubPreset<P31一运>();
            var second = CreateSubPreset<P32二运>();
            var towers = CreateSubPreset<P33踩塔>();
            StartP3(first, BeginExercise);

            void BeginExercise()
            {
                BeginTimeline();
                var timeline = first.BuildMechanic();
                timeline.At(119.05, Regroup, "第二輪暴雷後按決戰分組");
                timeline.At(119.69, () => Scene.ChaosP3.Execute(Actions.AutoAttack_通用, Scene.ChaosP3.GetPartyEnmityOrder()[0]), "卡奧斯普攻");
                timeline.At(119.84, () => Scene.ExdeathP3.Execute(Actions.AutoAttack_艾, Scene.ExdeathP3.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");
                timeline.At(120.81, second.BuildMechanic());
                timeline.At(270.94, towers.BuildMechanic(second.StompNorthDir8));
                AddDefeats(timeline);
                PlayFromOrigin(timeline);
            }
        }

        private void Regroup()
        {
            // 暴雷结束先赶路，卡奥斯仍会追仇。决战起读锁位后再核对距离。
            var targets = new Vector2?[8];
            Position();
            Scheduler.ScheduleRelativeToNode(2, Position, "決戰起讀後校正分組站位");

            void Position()
            {
                var chaos = Scene.ChaosP3.Pos;
                var alpha = SimPosition.Ellipse(chaos, 3, padding: 0.1f);
                foreach (var slot in AllSlots)
                {
                    var point = Scene.Party[slot].Pos;
                    if (Array.IndexOf(DuelAlphaSlots, slot) >= 0)
                    {
                        point = targets[slot] ?? point;
                        if (Vector2.Distance(point, chaos) > 3)
                            point = alpha.Sample(MovementRandom);
                    }
                    else if (Vector2.Distance(point, chaos) <= 6)
                        point = chaos + Polar(6.1, chaos.HeadingTo(point));

                    if (targets[slot] == point)
                        continue;
                    targets[slot] = point;
                    Move(slot, point, (122, 123.2), 128.16, straight: true);
                }
            }
        }

        private void AddDefeats(SimTimeline timeline)
        {
            const double firstAt = 299;
            const double castAt = firstAt + 0.08;
            var secondAt = castAt + (10 - SecondLead);
            var chaos = Scene.ChaosP3;
            var exdeath = Scene.ExdeathP3;

            timeline.At(7, () =>
            {
                new SimHpTrack((7, chaos.Entity.MaxHp), (firstAt, 1)).Play(chaos, Origin);
                new SimHpTrack((7, exdeath.Entity.MaxHp), (secondAt, 1)).Play(exdeath, Origin);
            }, "雙首領血量");
            timeline.At(297.08, () => chaos.Execute(Actions.AutoAttack_通用, chaos.GetPartyEnmityOrder()[0]), "卡奧斯普攻");
            timeline.At(297.47, () => exdeath.Execute(Actions.AutoAttack_艾, exdeath.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");
            timeline.At(firstAt, () =>
            {
                chaos.FollowTopEnmity = EnmityFollowMode.Disabled;
                chaos.SetTargetable(false);
                EndDuel(exdeath);
            }, "卡奧斯戰敗，解除決戰並轉火艾克斯迪司");
            timeline.At(castAt, () => chaos.PlayTimeline(0x1E39), "卡奧斯退場");

            // 陨石流星显示 9.7 秒，起读后 10 秒判定。提前 0 秒时同刻击杀优先，不结算狂暴。
            if (SecondLead < 10)
                timeline.At(castAt, () => exdeath.BeginCast(Actions.陨石流星_狂暴), "隕石流星讀條");
            timeline.At(secondAt, () =>
            {
                exdeath.StopCasting();
                exdeath.FollowTopEnmity = EnmityFollowMode.Disabled;
                exdeath.SetTargetable(false);
                Scene.SetCombatTarget(null);
            }, "艾克斯迪司戰敗，取消隕石流星");
            timeline.At(secondAt + 0.08, () => exdeath.PlayTimeline(0x11DD), "艾克斯迪司退場");
            timeline.At(secondAt + 0.08, Complete, "P3 結束");
        }
    }
}
