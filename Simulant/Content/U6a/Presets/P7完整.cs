using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.9)]
    internal sealed class P7完整 : U6aPreset
    {
        public override string Name => "P7 完整階段";
        public override string Description => "連續練習 P7 完整機制。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(BaitOrder), "三劍一體接刀順序", TrinityOrder.MeleeRangedHealers,
                (TrinityOrder.MeleeRangedHealers, "輪流：D12 - D34 - H12"),
                (TrinityOrder.HealersMeleeRanged, "輪流：H12 - D12 - D34"),
                (TrinityOrder.MeleeRanged, "輪流：D12 - D34")),
            Choice(nameof(TowerOrder), "三塔輪次", BackTower.MT,
                "後兩輪選擇 116 時，雙 T 按所選順序輪流開無敵單踩後塔。",
                (BackTower.MT, "332 - 116 - 116（MT 先無敵）"),
                (BackTower.ST, "332 - 116 - 116（ST 先無敵）"),
                (BackTower.Shared, "每輪 332")),
            new CheckBoxOption(nameof(SkipTransition), "跳過 P6 轉場", true, "跳過轉場時會從異史終結判定前開始，否則播放完整轉場。\n（異史終結需要保留為時間軸起點，不可再縮短）"),
            new CheckBoxOption(nameof(PlayEnrage), "直至無盡頓悟劍狂暴結算", false)
        };

        private const uint TotemItemId = 36810;

        // 本体血量曲线以异史终结结算为零点。
        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, Npcs.龙威骑神托尔丹.MaxHp), (9.970, 12175509), (21.977, 11321577), (33.991, 10623101),
            (46.029, 10061470), (58.155, 9390511), (70.181, 8935917), (82.256, 7953291),
            (94.281, 6728817), (106.391, 6166753), (118.752, 5671416), (130.877, 5101518),
            (143.000, 4522207), (155.104, 3954732), (167.116, 3351555), (179.289, 2715641),
            (191.332, 2191144), (203.357, 1213326), (215.450, 373061), (222.554, 8005));

        public TrinityOrder BaitOrder { get; set; }
        public BackTower TowerOrder { get; set; }
        public bool SkipTransition { get; set; } = true;
        public bool PlayEnrage { get; set; }

        private static readonly Vector2 InitialBossPosition = Center + new Vector2(0, -12);

        protected override (int MT, int ST) InitialTankEnmity => (99, 100);
        protected override int HelperCount => 12;

        // 以异史终结为零点，两条转场动作同时起播。
        private const double TransitionStart = -24.738;
        private const ushort ThordanP7Timeline = 0x11DD;
        private const ushort PreviousThordanTimeline = 0x11DE;

        protected override void OnStart()
        {
            var previous = Scene.PrepareThordanTransition(InitialBossPosition);

            // 由于碎屏动画属于一段 30 多秒动作，所以正常模拟时通过时间轴调度器调节，只播放最后两秒
            // 此外也支持完整转场的时间轴，用于衔接其他阶段
            if (SkipTransition)
            {
                PreparePhase(π);
                // 在旧形态第 725 帧和新形态第 738 帧的斩击特效之前接入。
                var startFrame = (float)((Elapsed - TransitionStart) * 30);
                Scene.ThordanP7.PlayTimelineFromFrame(ThordanP7Timeline, startFrame);
                previous.PlayTimelineFromFrame(PreviousThordanTimeline, startFrame);
            }
            else
            {
                SetEnvironment(Scene.P6);
                var (alphinaud, estinien, leftEye, rightEye) = Scene.PrepareDragonEyes();
                PreparePhase(π, 26.690);
                PlayTransition(previous, alphinaud, estinien, leftEye, rightEye);
            }
            ScheduleAtOrNow(-1.166, () => SetBgm(1), "異史終結前音樂停止");
            ScheduleAtOrNow(6.192, previous.Despawn, "騎神托爾丹退場");
        }

        private void PlayTransition(SimActor previous, SimActor alphinaud, SimActor estinien, SimActor leftEye, SimActor rightEye)
        {
            leftEye.TetherTo(estinien, 0xB2);
            rightEye.TetherTo(estinien, 0xB3);
            alphinaud.BeginCast(Actions.阿尔菲诺_龙眼, target: leftEye, omenPosition: leftEye.Pos3D);
            ScheduleAtOrNow(TransitionStart, () =>
            {
                // 双人动作由客户端同时起播，不额外生成两条单人动作日志。
                Scene.ThordanP7.Entity.PlayBlendTimeline(ThordanP7Timeline);
                previous.Entity.PlayBlendTimeline(PreviousThordanTimeline);
                alphinaud.Execute(Actions.阿尔菲诺_龙眼, leftEye);
            }, "騎神托爾丹開始轉場");
            ScheduleAtOrNow(-22.418, () => alphinaud.FaceNetwork(-157.6f.Deg()), "阿爾菲諾轉身");
            ScheduleAtOrNow(-22.136, () => alphinaud.FaceNetwork(-138.8f.Deg()), "阿爾菲諾面向騎神");
            ScheduleAtOrNow(-21.635, () => previous.BattleTalk(0x7F67, 4000), "BattleTalk 騎神托爾丹：哈哈哈哈！見證吧！畏懼吧！獲得了所有龍眼的永恆之神將降臨於此！");
            ScheduleAtOrNow(-19.616, () => alphinaud.NpcYell(0x3513), "NpcYell 阿爾菲諾：那是……教皇托爾丹！難道他打算吸收所有的龍眼？！");
            ScheduleAtOrNow(-19.432, () => alphinaud.PlayTimeline(0x296A), "阿爾菲諾轉場動作");
            ScheduleAtOrNow(-15.828, () =>
            {
                SetWeather(Scene.P6转场.Weather, 3);
                alphinaud.SetModelState(Npcs.阿尔菲诺受冲击);
                estinien.SetModelState(Npcs.埃斯蒂尼安受冲击);
            }, "衝擊波前切換轉場天氣");
            ScheduleAtOrNow(-15.729, () =>
            {
                Scene.NextDummy(InitialBossPosition).Execute(Actions.冲击波);
                estinien.PlayTimeline(0x290C);
                alphinaud.PlayTimeline(0x22FC);
            }, "衝擊波");
            AbsorbEyes(previous, leftEye, rightEye);
            ScheduleAtOrNow(-14.261, () => alphinaud.NpcYell(0x3517), "NpcYell 阿爾菲諾：這樣人類與龍族的融合之路就……");
            ScheduleAtOrNow(-12.179, () =>
            {
                alphinaud.Entity.PlayBlendTimeline(0x1E42);
                estinien.Entity.PlayBlendTimeline(0x1E39);
            }, "阿爾菲諾與埃斯蒂尼安轉場動作");
            ScheduleAtOrNow(-10.146, () => alphinaud.NpcYell(0x351D), "NpcYell 阿爾菲諾：得趕快將埃斯蒂尼安閣下送到安全的地方！");
            ScheduleAtOrNow(0.932, () => SetWeather(Phase.Weather, 0), "切換至 P7 天氣");
            ScheduleAtOrNow(2.168, alphinaud.Despawn, "阿爾菲諾退場");
            ScheduleAtOrNow(2.168, estinien.Despawn, "埃斯蒂尼安退場");
        }

        private void AbsorbEyes(SimActor previous, SimActor leftEye, SimActor rightEye)
        {
            ScheduleAtOrNow(-15.462, () =>
            {
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.龙眼_转场.At(new Vector2(104, 122), πf),
                    eye => Absorb(eye, Actions.龙眼吸收_第二颗, πf, -13.645, -10.063, -9.028));
                Scene.EntityManager.SpawnNetworkBNpc(Npcs.龙眼_转场.At(new Vector2(105, 120.5f), πf),
                    eye => Absorb(eye, Actions.龙眼吸收_第一颗, πf, -13.729, -10.329, -9.028));
            }, "場南龍眼出現");
            ScheduleAtOrNow(-15.012, () => leftEye.FaceNetwork(-64.4f.Deg()), "邪龍左眼轉身");
            ScheduleAtOrNow(-15.012, () => rightEye.FaceNetwork(64.1f.Deg()), "邪龍右眼轉身");
            ScheduleAtOrNow(-14.095, () => leftEye.FaceNetwork(-96.8f.Deg()), "邪龍左眼轉向騎神");
            ScheduleAtOrNow(-14.012, () => leftEye.CancelTether(), "邪龍左眼斷線");
            ScheduleAtOrNow(-13.828, () => rightEye.FaceNetwork(127.5f.Deg()), "邪龍右眼轉向騎神");
            ScheduleAtOrNow(-13.729, () => rightEye.CancelTether(), "邪龍右眼斷線");
            ScheduleAtOrNow(-13.729, () => leftEye.FaceNetwork(-140.2f.Deg()), "邪龍左眼面向騎神");
            ScheduleAtOrNow(-13.545, () => rightEye.FaceNetwork(140.2f.Deg()), "邪龍右眼面向騎神");
            Absorb(leftEye, Actions.邪龙之眼吸收, -140.2f.Deg(), -13.929, -10.945, -9.862);
            Absorb(rightEye, Actions.邪龙之眼吸收, 140.2f.Deg(), -13.729, -10.713, -9.411);

            void Absorb(SimActor eye, ActionDef action, float heading, double hit, double fade, double exit)
            {
                ScheduleAtOrNow(hit, () => eye.Execute(action, previous, heading), "騎神吸收龍眼");
                ScheduleAtOrNow(fade, () => eye.ActorControl(ActorControlCategory.ActorVisualControl, eye.Id, 1, 0, 100), "龍眼淡出");
                ScheduleAtOrNow(exit, eye.Despawn, "龍眼退場");
            }
        }

        internal override int BaitSlot(int group)
        {
            switch (BaitOrder)
            {
                case TrinityOrder.HealersMeleeRanged:
                    return 2 + 2 * (group % 3);
                case TrinityOrder.MeleeRanged:
                    return group % 2 == 0 ? 4 : 6;
                default:
                    return 2 + 2 * ((group + 1) % 3);
            }
        }

        private BackTower TowerForRound(int occurrence)
        {
            if (occurrence == 1 || TowerOrder == BackTower.Shared)
                return BackTower.Shared;
            if (occurrence == 2)
                return TowerOrder;
            return TowerOrder == BackTower.MT ? BackTower.ST : BackTower.MT;
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            if (!PlayEnrage)
                timeline.At(0, () => HpTrack.Play(Scene.ThordanP7, Origin), "開始回放本體血量");

            timeline.At(0, () => Scene.NextDummy(InitialBossPosition).Execute(Actions.异史终结), "異史終結");
            // 0x11DD 在第 820 帧隐去本体，第 860 帧继续播放碎屏特效。回中时保留动作自身的显隐。
            timeline.At(4.939, () => Scene.ThordanP7.ActorSetPos(new Vector3(Center, 0), 0), "龍威騎神托爾丹回中");
            timeline.At(5.991, () => Scene.EntityManager.BattleTalk(0x118E, 0x7F72, 5000, style: 7), "BattleTalk 異國的詩人：以邪龍與聖龍的生命為祭品，新的永恆之神降臨了。高呼其名吧——龍威騎神托爾丹！");
            const double targetableAt = 8.992;
            timeline.At(targetableAt, () => Scene.ThordanP7.SetTargetable(true), "龍威騎神托爾丹可選中");
            timeline.At(9.074, () => Scene.ThordanP7.PlayTimeline(0x1E43), "階段開場演出");
            if (IsSimulated(0)) // 繁中服分支：示範模式下自己的替身也要挑釁
                timeline.At(targetableAt + 1, () => Scene.MT.Provoke(Scene.ThordanP7), "開場 MT 挑釁");
            timeline.At(12.059, () => SetBgm(Phase.BGM), "切換至 P7 戰鬥音樂");
            timeline.At(13.208, () => Scene.ThordanP7.BattleTalk(0x7F69, 4000), "BattleTalk 龍威騎神托爾丹：吞噬龍眼的聖劍啊！用你悲嘆的光輝，燒盡光之使徒！");
            timeline.At(34.321, () => Scene.ThordanP7.BattleTalk(0x7F6A, 4000), "BattleTalk 龍威騎神托爾丹：吞噬龍眼的聖劍啊！用你怨念的光輝，將光之使徒打入死亡深淵！");
            timeline.At(58.865, () => Scene.ThordanP7.BattleTalk(0x7F6B, 4000), "BattleTalk 龍威騎神托爾丹：吞噬龍眼的聖劍啊！用你悔恨的光輝，將光之使徒連同大地一起化為焦土！");
            timeline.At(219.727, () => Scene.ThordanP7.BattleTalk(0x7F6C, 4000), "BattleTalk 龍威騎神托爾丹：該結束了！所有的龍眼啊，帶來永恆的死亡吧！");

            var starts = new[] { 13.275, 34.404, 58.966, 92.133, 113.388, 138.839, 172.075, 193.222 };
            var trinity = new[] { 28.461, 52.980, 86.118, 107.314, 132.849, 165.985, 187.217, 213.755 };
            const double enrage = 219.828;
            timeline.At(0, () =>
            {
                var north = OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius, π);
                MoveAll(slot => slot < 2 ? north : Scene.Party[slot].Pos, 0, starts[0], urgent: true);
            }, "保持地火起始站位");
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var occurrence = i / 3 + 1;
                var nextCast = i + 1 < starts.Length ? starts[i + 1] : enrage;
                var nextTank = 0;
                timeline.At(trinity[i] + 三剑一体.SecondHitDelay + 0.12, HoldCardinal, $"第 {i + 1} 組三劍一體後保持正點");
                if (i + 1 < starts.Length)
                    timeline.At(nextCast + 0.1, SwapTanks, $"第 {i + 1} 組三劍一體後換坦");

                void HoldCardinal()
                {
                    var order = Scene.EnmitySlots();
                    nextTank = order.Second;
                    var heading = Center.HeadingTo(Scene.Party[order.First].Pos).RadToDir4().Dir4ToRad();
                    Move(order.First, OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius, heading),
                        nextCast - 0.12, nextCast, urgent: true);
                }

                void SwapTanks()
                {
                    // 等下一轮读条锁定正面，再由上一组的二仇挑衅。已经换过仇恨时保持现状。
                    if (nextTank < 2 && IsSimulated(nextTank) && Scene.EnmitySlots().Second == nextTank)
                        Scene.Party[nextTank].Provoke(Scene.ThordanP7);
                }

                switch (i % 3)
                {
                    case 0:
                        var group = i;
                        timeline.At(start, () => Play(P71百京核爆剑.Build(this, group, trinity[group] - start)),
                            $"第 {occurrence} 輪百京核爆劍");
                        continue;
                    case 1:
                        timeline.At(start - 0.1, () => Scene.ThordanP7.SetModelState(Npcs.托尔丹举剑),
                            $"第 {occurrence} 輪死亡輪迴劍舉劍");
                        // 繁中服分支（2026-12-23）：接下來的三劍一體開始的時間，坦克在塔裡留到那時，不改變首領面向。
                        var trinityAt = trinity[i] - 三剑一体.Lead - start;
                        timeline.At(start, () => Play(P72死亡轮回剑.Build(this, occurrence, TowerForRound(occurrence), trinityAt)),
                            $"第 {occurrence} 輪死亡輪迴劍");
                        break;
                    case 2:
                        var firstHit = trinity[i] - start;
                        timeline.At(start, () => Play(P73十亿核爆剑.Build(this, occurrence, firstHit)),
                            $"第 {occurrence} 輪十億核爆劍");
                        break;
                }
                timeline.At(trinity[i] - 三剑一体.Lead, 三剑一体.Build(this, i));
            }

            timeline.At(enrage, () => Play(BuildEnrage()), "無盡頓悟劍");
            if (PlayEnrage)
                return timeline;
            timeline.At(222.722, () => Scene.DefeatBoss(Scene.ThordanP7), "擊敗龍威騎神托爾丹");
            timeline.At(222.775, Scene.LogDutyComplete, "記錄過本");
            timeline.At(222.821, () => SetEnvironment(Scene.Complete, 2), "切換至過本場景");
            const double completeAt = 224;
            timeline.At(completeAt, Complete, "完成練習");
            timeline.At(completeAt + 1, () => Me.ShowItemGain(TotemItemId, 1), "獲得龍詩圖騰");
            timeline.At(230.807, () => Scene.ThordanP7.ActorControl(ActorControlCategory.DeadFadeOut), "龍威騎神托爾丹死亡淡出");
            timeline.At(232.343, () => Scene.ThordanP7.Despawn(), "回收龍威騎神托爾丹");
            return timeline;
        }

        private SimTimeline BuildEnrage()
        {
            var timeline = new SimTimeline();
            var heading = Scene.ThordanP7.Heading;
            var directions = P7SwordDirections(UnitVector(heading));
            var centers = directions.Select(SwordCenter).ToArray();
            var actions = new[] { Actions.无尽顿悟剑_左塔, Actions.无尽顿悟剑_右塔, Actions.无尽顿悟剑_后塔 };
            timeline.At(0, () =>
            {
                Scene.ThordanP7.BeginCast(Actions.无尽顿悟剑_读条, heading);
                for (var i = 0; i < 3; i++)
                    Scene.NextDummy(centers[i]).BeginCast(actions[i], omenDelay: TowerOmenDelays[i]);
            }, "無盡頓悟劍讀條");
            if (!PlayEnrage)
                return timeline;

            var positions = directions.Select(direction => TowerPosition(direction, inside: true)).ToArray();
            var firstSoakers = new[] { 2, 3, 4 };
            var secondSoakers = new[] { 5, 6, 7 };
            var spent = new HashSet<SimActor>();

            timeline.At(0.93, () =>
            {
                for (var i = 0; i < firstSoakers.Length; i++)
                    Move(firstSoakers[i], positions[i], 10.44, 10.90);
                foreach (var slot in AllSlots.Except(firstSoakers))
                    Move(slot, SimPosition.Ellipse(Center, 0.22f), 10.44, 13.92);
            }, "無盡頓悟劍安排三座單人塔");
            timeline.At(9.99, () => Scene.ThordanP7.Execute(Actions.无尽顿悟剑_读条, heading: heading), "無盡頓悟劍起手");
            timeline.At(10.69, () =>
            {
                var snapshot = Survivors();
                for (var i = 0; i < centers.Length; i++)
                    HitEnrageTower(snapshot, i, actions[i]);
            }, "無盡頓悟劍三塔結算");
            timeline.At(10.8, () =>
            {
                for (var i = 0; i < secondSoakers.Length; i++)
                    Move(secondSoakers[i], positions[i], 13.68, 13.98);
            }, "無盡頓悟劍安排後續踩塔");
            var pulses = new[] { (Swing: 13.11, Hit: 13.92, Blast: 14.99), (Swing: 16.16, Hit: 16.97, Blast: 18.05) };
            for (var pulse = 0; pulse < pulses.Length; pulse++)
            {
                var timing = pulses[pulse];
                var final = pulse == pulses.Length - 1;
                var empty = new List<int>();
                timeline.At(timing.Swing, () => Scene.ThordanP7.Execute(Actions.无尽顿悟剑_挥剑, heading: heading), "無盡頓悟劍揮劍");
                timeline.At(timing.Hit, () =>
                {
                    var snapshot = Survivors();
                    for (var i = 0; i < centers.Length; i++)
                        if (!HitEnrageTower(snapshot, i, Actions.无尽顿悟剑_塔内攻击))
                            empty.Add(i);
                }, "無盡頓悟劍塔內攻擊");
                timeline.At(timing.Blast, ResolveMissedTowers, "無盡頓悟劍漏塔結算");

                void ResolveMissedTowers()
                {
                    if (empty.Count != 0)
                    {
                        var snapshot = Survivors();
                        foreach (var i in empty)
                            HitEnrageTower(snapshot, i, Actions.无尽顿悟剑_狂暴);
                    }
                    if (final)
                        throw new SimMechanicFailedException("無盡頓悟劍狂暴");
                }
            }
            return timeline;

            // 倒下的队员不计入后续波次，保留其他队员原有的槽位。
            PartySnapshot Survivors()
                => PartySnapshot.Capture(Scene.Party.Select(actor => spent.Contains(actor) ? null : actor));

            bool HitEnrageTower(PartySnapshot snapshot, int tower, ActionDef action)
            {
                var result = Scene.NextDummy(centers[tower]).Execute(action, snapshot: snapshot);
                spent.UnionWith(result.HitActors.Where(actor => !actor.JudgementInvulnerable));
                return result.Hits.Count != 0;
            }
        }
    }

    internal enum TrinityOrder
    {
        MeleeRangedHealers,
        HealersMeleeRanged,
        MeleeRanged
    }
}
