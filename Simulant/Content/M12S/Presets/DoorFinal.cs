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
    /// <summary>繁中服分支：細胞附身・末期（四運，致死細胞與全員連線）。</summary>
    [PhaseSelectionOrder(5)]
    internal sealed class DoorFinal : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Final;
        public override string Name => "門神 5 細胞附身・末期";
        public override string Description => "場地沿用上一個機制的形狀：十字或 X，單獨練習時隨機。\n\n" +
            "・五輪腳下圈：十字場從北側左上往南排三圈，再往東排兩圈；X 場從左上沿目標圈斜向放三圈，再沿中央地板的北緣放兩圈，空出南側。\n" +
            "・坦補或輸出其中一整組是致死細胞（紫），要去被蛇頭咬的那半場，被咬到才能活；另一組是引爆細胞（黃），去安全的半場。兩組都由北到南散開。\n" +
            "・場地恢復後全員在場中集合，坦補與輸出隨機兩兩連線；坦補往西、輸出往東拉斷。\n" +
            "・五塊肉爆炸前進對角的安全區：坦克與 D1、D2 去北邊；安全區在東北與西南時 D3 也去北邊，在西北與東南時是 H1，其他人去南邊。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            SoloBranch(nameof(Field), "場地", "十字", "X"),
            Branch(nameof(MyCell), "我的細胞", "致死細胞（要被蛇頭咬）", "引爆細胞（要躲蛇頭）"),
            Branch(nameof(FeralSafe), "極餓伸展的安全側", "西邊", "東邊"),
            Branch(nameof(Flesh), "肉塊的安全區", "西北與東南", "東北與西南"),
            Branch(nameof(MyPartner), "我和誰連線", "MT／D1", "ST／D2", "H1／D3", "H2／D4")
        };

        [SimOption] public int Field { get; set; }
        [SimOption] public int MyCell { get; set; }
        [SimOption] public int FeralSafe { get; set; }
        [SimOption] public int Flesh { get; set; }
        [SimOption] public int MyPartner { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            if (!Embedded)
                Rolled.CardinalSafe = Fix(Field, Rolled.CardinalSafe);
            Rolled.RottingSupport = FixMine(MyCell, Rolled.RottingSupport);
            Rolled.FinalWestSafe = Fix(FeralSafe, Rolled.FinalWestSafe);
            Rolled.FinalFlesh = Fix(Flesh, Rolled.FinalFlesh);
            // FinalPair 是第 i 位坦補連到第幾位輸出。
            if (Self < 4)
                FixOwn(MyPartner, Rolled.FinalPair, Self);
            else if (MyPartner > 0)
                Trade(MyPartner, Rolled.FinalPair, MyPartner - 1, Self - 4);
        }

        private bool Rotting(int slot) => DoorData.IsSupport(slot) == Rolled.RottingSupport;

        protected override void Build(SimTimeline timeline)
        {
            var west = Rolled.FinalWestSafe;
            double burst = T(DoorSchedule.FinalBurst), feral = T(DoorSchedule.FinalFeralHit), tether = T(DoorSchedule.FinalTether);
            timeline.At(T(DoorSchedule.FinalCast), () => BossCast(48832), "細胞附身・末期讀條");
            timeline.At(T(DoorSchedule.FinalStatus), () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.ToArray())
                {
                    Scene.Party[slot].SetStatus(4752, 19, 0, Boss);
                    Scene.Party[slot].SetStatus(Rotting(slot) ? (ushort)4763 : (ushort)4761, Rotting(slot) ? 16 : 14, 0, Boss); // 〔FF Logs〕
                }
            }, "附加細胞");
            AddPuddleRounds(timeline, DoorSchedule.FinalPuddles, () => Rolled.CardinalSafe ? DoorData.CrossPath : DoorData.SaltirePath);
            AddFeral(timeline, T(DoorSchedule.FinalFeralCast), feral, west, hit =>
            {
                // 致死細胞被蛇頭咬掉就消失〔FF Logs〕。
                foreach (var slot in hit.Where(slot => IsAlive(slot) && Rotting(slot)))
                    Scene.Party[slot].RemoveStatus(4763, Boss);
                PunishStruck("極餓伸展", hit.Where(slot => !Rotting(slot)), HitPenalty.DamageDown, "引爆細胞的人被蛇頭咬到");
                PunishStruck("細胞死亡", AliveSlots.Where(Rotting).Except(hit).ToArray(), HitPenalty.Death, "致死細胞的人沒有被蛇頭咬到");
            });
            // 第四圈落地後才穿過去；目的地被第五圈蓋到的人，先在圈外等它落地。
            double fourth = T(DoorSchedule.FinalPuddles[3]) + DoorSchedule.PuddleCast + 0.1, fifth = T(DoorSchedule.FinalPuddles[4]) + DoorSchedule.PuddleCast;
            timeline.At(fourth, () =>
            {
                var last = (Rolled.CardinalSafe ? DoorData.CrossPath : DoorData.SaltirePath)[4];
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, DoorData.BesidePuddle(Arena, last, DoorData.FinalSpot(west, Rotting(slot), slot % 4)), 0.1f, (fourth + 0.8, fifth - 0.5), burst + 0.05);
            }, "離開最後兩圈");
            timeline.At(fifth + 0.1, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, DoorData.FinalSpot(west, Rotting(slot), slot % 4), 0.1f, (fifth + 0.8, feral - 0.9), burst + 0.05);
            }, "分邊散開");
            timeline.At(burst, () =>
            {
                if (!Finished)
                    Protean("引爆細胞", AliveSlots.ToArray().Select(slot => (slot, BurstOn(Rotting(slot) ? 46252u : 46250u, slot, DoorData.SpreadRadius))));
            }, "分散判定");
            timeline.At(burst + 0.3, () => ChangeArena(DoorArena.Full), "場地完全恢復");
            timeline.At(burst + 0.7, () => MoveAll(slot => Spot(DoorData.FinalGather(slot), 0.15f), (tether - 2.5, tether - 0.8), tether + PullDelay + 0.1), "場中集合等連線");
            timeline.At(tether, () =>
            {
                for (var i = 0; i < 4; i++)
                {
                    int support = i, dps = 4 + Rolled.FinalPair[i];
                    Connect(support, dps, 4753, 4753, DoorData.FinalBreak, () =>
                    {
                        foreach (var slot in new[] { support, dps })
                            Move(slot, Spot(DoorData.FinalPull(slot), 0.2f), (tether + 2, tether + 3.6), tether + 5, urgent: true);
                    }, () => Scheduler.ScheduleAfter(0.5, () =>
                    {
                        // 練習者很晚才拉斷時，剩下的時間可能不到 1 秒。
                        var latest = Math.Max(Now + 1, T(DoorSchedule.FinalFlesh) - 0.8);
                        foreach (var slot in new[] { support, dps })
                            Move(slot, Spot(DoorData.FinalFleshSafe(Rolled.FinalFlesh, slot), 0.2f), (Math.Min(Now + 1, latest), latest), Math.Max(latest, T(DoorSchedule.FinalFlesh)) + 0.1, urgent: true);
                    }, "拉斷後進安全區"));
                }
            }, "四對連線");
            AddFlesh(timeline, T(DoorSchedule.FinalFlesh), () => DoorData.FinalFlesh[Rolled.FinalFlesh]);
            AddSplatter(timeline, 47555, DoorSchedule.FinalSplatter);
            timeline.At(T(DoorSchedule.HumanArmsGrow), () => BossGesture(46284), "長回人形的手");
        }
    }
}
