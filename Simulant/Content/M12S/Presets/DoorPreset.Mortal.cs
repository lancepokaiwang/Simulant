using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    // 繁中服分支：致命災變。站位用攻略的「輪流進」。
    internal abstract partial class DoorPreset
    {
        protected const string MortalText = "致命災變：八顆球分四輪、每 3 秒一輪打下來，東西各四顆，每顆打該半場離首領最近的人。\n" +
            "・兩顆紫球一定在同一側，只能給坦克；綠球給其他人。每人只能接一顆。\n" +
            "・紫球側：MT、ST 依序接紫，H1、H2 依序接綠。另一側：D1、D2、D3、D4 依序接。\n" +
            "・輪到才進到首領身邊，接完往外側離開。同一側同時兩顆時，前兩人一起進、一近一遠。\n";

        protected void AddMortal(SimTimeline timeline, int index)
        {
            var orbs = Rolled.Orbs[index];
            var slots = DoorData.OrbSlots(orbs);
            var actors = new SimActor[8];
            double cast = T(DoorSchedule.MortalCast[index]), first = T(DoorSchedule.MortalHit[index]);
            double HitOf(int round) => first + round * DoorSchedule.MortalInterval;

            timeline.At(T(DoorSchedule.MortalPrepare[index]), () => BossGesture(47044), "致命災變準備");
            timeline.At(cast, () => BossCast(46229), "致命災變讀條");
            Brace(timeline, first);
            timeline.At(T(DoorSchedule.MortalEnd[index]), () => BossGesture(47045), "致命災變結束");
            for (var i = 0; i < 8; i++)
            {
                var orb = i;
                var purple = orbs.Take(i).Count(item => item.Purple);
                timeline.At(HitOf(orbs[i].Round) - DoorSchedule.OrbLead, () =>
                {
                    if (Finished)
                        return;
                    var actor = actors[orb] = Scene.Orbs[orbs[orb].Purple ? purple : 2 + orb - purple];
                    Teleport(actor, DoorData.OrbSpot(orbs[orb]));
                    actor.EnableDraw();
                }, $"第 {orbs[i].Round + 1} 輪{(orbs[i].Purple ? "紫" : "綠")}球出現（{(orbs[i].West ? "西" : "東")}）");
            }
            for (var round = 0; round <= 4; round++)
            {
                var step = round;
                timeline.At(round == 0 ? cast + 1.6 : HitOf(round - 1) + 0.15, () => Line(step), round < 4 ? $"第 {round + 1} 輪接球站位" : "接完離開");
            }
            for (var round = 0; round < 4; round++)
            {
                var step = round;
                timeline.At(HitOf(round), () => Resolve(step), $"第 {round + 1} 輪球判定");
            }

            void Line(int round)
            {
                var hit = round < 4 ? HitOf(round) : HitOf(3) + 3;
                (double, double) arrive = round == 0 ? (hit - 5, hit - 1.5) : (hit - 1.6, hit - 0.75);
                foreach (var west in new[] { true, false })
                {
                    var queue = Enumerable.Range(0, 8).Where(i => orbs[i].West == west).ToArray();
                    var done = queue.Count(i => orbs[i].Round < round);
                    var now = queue.Count(i => orbs[i].Round == round);
                    for (var place = 0; place < queue.Length; place++)
                    {
                        var slot = slots[queue[place]];
                        if (place < done)
                        {
                            if (orbs[queue[place]].Round == round - 1)
                                Move(slot, Spot(DoorData.OrbExit(west, place), 0.3f), (hit - 1.5, hit - 0.6), HitOf(3) + 0.3, urgent: true);
                            continue;
                        }
                        var order = place - done;
                        Move(slot, Spot(order < now ? DoorData.OrbStand(west, order == 1) : DoorData.OrbQueue(west, order - (now == 1 ? 1 : 0)), 0.2f), arrive, hit + 0.1, urgent: true);
                    }
                }
            }

            void Resolve(int round)
            {
                if (Finished)
                    return;
                var shots = new List<(int Orb, int Target)>();
                foreach (var west in new[] { true, false })
                {
                    var side = Enumerable.Range(0, 8).Where(i => orbs[i].Round == round && orbs[i].West == west).ToArray();
                    // 打自己那半場離首領最近的人〔BossMod〕，和三場紀錄相符；該半場沒有人時改打最近的人〔推論〕。
                    var near = ByDistance(AliveSlots.Where(slot => Scene.Party[slot].JudgementPosition.X < 100 == west), DoorData.BossSpot);
                    if (near.Length < side.Length)
                        near = near.Concat(ByDistance(AliveSlots.Except(near).ToArray(), DoorData.BossSpot)).ToArray();
                    for (var i = 0; i < side.Length && i < near.Length; i++)
                        shots.Add((side[i], near[i]));
                }
                var hits = shots.Select(shot => (shot.Orb, Hit: BurstOn(orbs[shot.Orb].Purple ? 46232u : 46230u, shot.Target, DoorData.OrbRadius, actors[shot.Orb]))).ToArray();
                // 毒霧由球本身施放、約 1 秒散掉〔實戰影片〕；球收得太早，毒霧會跟著斷掉。
                // 即使存活人數不足、這輪有球沒找到目標，也要一併收走。
                var retiring = actors.Where((actor, i) => actor != null && orbs[i].Round == round).ToArray();
                Scheduler.ScheduleAfter(1.5, () =>
                {
                    foreach (var actor in retiring)
                    {
                        if (!actor.IsActive)
                            continue;
                        actor.Conceal();
                        // 第二次致命災變還要用。
                        if (index == 0)
                            Scene.RenewOrb(actor);
                    }
                }, $"第 {round + 1} 輪球退場");
                foreach (var (orb, hit) in hits)
                {
                    if (orbs[orb].Purple)
                        PunishStruck("致命災變（紫球）", hit.Where(slot => slot > 1), HitPenalty.Death, "坦克以外的人吃到紫球");
                    foreach (var slot in hit)
                        Poison("致命災變", slot, 12);
                }
            }
        }
    }

    /// <summary>繁中服分支：開場與第一次致命災變。</summary>
    [PhaseSelectionOrder(1)]
    internal sealed class DoorOpening : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Opening;
        public override string Name => "門神 1 開場與致命災變";
        public override string Description => "補天之手：全體攻擊。\n" + MortalText + "\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            PurpleOption(nameof(PurpleSide)),
            OrbOption(nameof(OrbLayout))
        };

        [SimOption] public int PurpleSide { get; set; }
        [SimOption] public int OrbLayout { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixOrbs(0, PurpleSide, OrbLayout);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddMortal(timeline, 0);
            timeline.At(T(DoorSchedule.FirstDragonArm), () => BossGesture(47579), "右手換成龍頭");
        }
    }

    /// <summary>繁中服分支：第二次致命災變。</summary>
    [PhaseSelectionOrder(6)]
    internal sealed class DoorRavenous : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Ravenous;
        public override string Name => "門神 6 致命災變（二）";
        public override string Description => "和第一次相同，球的左右重新抽。\n" + MortalText + "\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            PurpleOption(nameof(PurpleSide)),
            OrbOption(nameof(OrbLayout))
        };

        [SimOption] public int PurpleSide { get; set; }
        [SimOption] public int OrbLayout { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixOrbs(1, PurpleSide, OrbLayout);
        }

        protected override void Build(SimTimeline timeline) => AddMortal(timeline, 1);
    }
}
