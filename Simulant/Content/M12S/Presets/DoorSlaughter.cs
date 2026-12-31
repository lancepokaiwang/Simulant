using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>最後的狂暴要怎麼結束。</summary>
    public enum DoorEnding { Kill, Wipe }

    /// <summary>繁中服分支：喋血三輪與狂暴。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class DoorSlaughter : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Slaughter;
        public override string Name => "門神 7 喋血三輪與狂暴";
        public override string Description => "三輪內容相同，每輪約 29 秒，隨機的部分重新抽。\n\n" +
            "・喋血：全體攻擊，接著首領長出兩隻手，記住哪一隻先長出來。\n" +
            "・坦補或輸出其中一整組分散、另一組四人分攤。五塊肉裡位置會變的那一塊在東邊時，分散去西北、分攤去東北；在西邊時相反。\n" +
            "・分散位置：D1（MT）、D2（ST）在內側的北、南，D3（H1）、D4（H2）在外側的北、南。\n" +
            "・爪子：從西北或東北擊退 30 公尺，兩隻手依序各一次。貼著爪子內側站，會被推到另一邊的場內；開防擊退也可以。\n" +
            "・蛇頭：兩隻手依序各噴半個場地，先躲第一下再換邊。\n" +
            "三輪之後是狂暴讀條。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            new ComboBoxOption<DoorEnding>(nameof(Ending), "狂暴怎麼結束（沒有勾依輸出扣血時）", DoorEnding.Kill, new Map<DoorEnding>
            {
                [DoorEnding.Kill] = "狂暴讀條中擊倒首領", [DoorEnding.Wipe] = "狂暴讀完，全滅"
            }),
            TransitionOption(nameof(Transition), false),
            Branch(nameof(MyBurst), "我這一組（三輪都一樣）", "分散", "分攤"),
            Branch(nameof(FleshSide), "位置會變的肉塊（三輪都一樣）", "東邊（分散去西北）", "西邊（分散去東北）"),
            Branch(nameof(Hands), "長出來的手（三輪都一樣）", "爪子（擊退）", "蛇頭（半場吐息）"),
            Branch(nameof(HandOrder), "先出手的那一邊（三輪都一樣）", "西邊", "東邊")
        };

        [SimOption] public int MyBurst { get; set; }
        [SimOption] public int FleshSide { get; set; }
        [SimOption] public int Hands { get; set; }
        [SimOption] public int HandOrder { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            for (var round = 0; round < 3; round++)
            {
                Rolled.SlaughterSpreadSupport[round] = FixMine(MyBurst, Rolled.SlaughterSpreadSupport[round]);
                Rolled.SlaughterFleshEast[round] = Fix(FleshSide, Rolled.SlaughterFleshEast[round]);
                Rolled.SlaughterKnock[round] = Fix(Hands, Rolled.SlaughterKnock[round]);
                Rolled.SlaughterWestFirst[round] = Fix(HandOrder, Rolled.SlaughterWestFirst[round]);
            }
        }

        [SimOption] public DoorEnding Ending { get; set; }
        [SimOption(IsOptional = true)] public bool Transition { get; set; }
        protected override bool PlaysTransition => Transition;

        protected override void Build(SimTimeline timeline)
        {
            // 坦補偏左、輸出偏右，三輪讀條前都這樣站〔攻略〕MMW。
            var opening = T(DoorSchedule.Slaughter[0]);
            timeline.At(opening - 3.5, () => MoveAll(Ready, (opening - 2, opening - 0.5), opening + 1), "喋血前站位");
            for (var round = 0; round < 3; round++)
                AddRound(timeline, round);
            timeline.At(T(DoorSchedule.Enrage), () => BossCast(46392), "狂暴讀條");
            if (!DamageActive && Ending == DoorEnding.Kill)
                timeline.At(T(DoorSchedule.Killed), DefeatBoss, "擊倒首領");
            else
                timeline.At(T(DoorSchedule.EnrageHit), () =>
                {
                    if (Finished)
                        return;
                    Raidwide(46394);
                    Kill(AliveSlots.ToArray(), "過癒過傷（狂暴）");
                }, "狂暴");
        }

        private void AddRound(SimTimeline timeline, int round)
        {
            var start = T(DoorSchedule.Slaughter[round]);
            bool knock = Rolled.SlaughterKnock[round], westFirst = Rolled.SlaughterWestFirst[round], east = Rolled.SlaughterFleshEast[round],
                spreadSupport = Rolled.SlaughterSpreadSupport[round];
            var stackTarget = -1;
            bool Spreads(int slot) => DoorData.IsSupport(slot) == spreadSupport;
            var name = $"喋血第 {round + 1} 輪";
            double spread = start + DoorSchedule.SlaughterSpread, first = start + DoorSchedule.FirstHand, second = start + DoorSchedule.SecondHand;

            // 先拆掉現在的手臂再長出新的：46275 拆龍臂、46278 拆人形的手〔遊戲資料〕，三場紀錄都和上一輪的手一致〔FF Logs〕。
            var dragon = round > 0 && !Rolled.SlaughterKnock[round - 1];
            timeline.At(start, () => BossCast(dragon ? 46275u : 46278u), name + "讀條");
            timeline.At(start + 6, () => SetParts(0, DoorSchedule.NoArms), name + "手臂拆掉");
            timeline.At(start + DoorSchedule.SlaughterHands + 0.15, () => SetParts(0, knock ? DoorSchedule.HumanArms : DoorSchedule.DragonArms), name + "換手臂");
            timeline.At(start + DoorSchedule.SlaughterRaid, () => Raidwide(44489), name + "全體攻擊");
            timeline.At(start + DoorSchedule.SlaughterHands, () => BossGesture(knock ? westFirst ? 46284u : 46286u : westFirst ? 46283u : 46285u), name + (knock ? "長出爪子" : "長出蛇頭"));
            timeline.At(start + DoorSchedule.SlaughterMark, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.Where(Spreads).ToArray())
                    Icon(slot, 375);
                var others = AliveSlots.Where(slot => !Spreads(slot)).ToArray();
                stackTarget = others.Length == 0 ? -1 : others[Random.Next(others.Length)];
                if (stackTarget >= 0)
                    Icon(stackTarget, 317);
                MoveAll(slot => Spreads(slot) ? Spot(DoorData.SlaughterSpread(east, slot % 4), 0.1f) : Spot(DoorData.SlaughterStack(east), 0.3f),
                    (start + 11, spread - 1), start + DoorSchedule.SlaughterFlesh + 0.05, urgent: true);
            }, name + "分散分攤點名");
            // 四人分攤的傷害約是血量的 83%，三個人時約 111%，有減傷才撐得住；兩個人以下當作陣亡〔推論，由 FF Logs 換算〕。
            timeline.At(spread, () => SpreadAndStack("喋血", 46292, 46293, AliveSlots.Where(Spreads).ToArray(), stackTarget, 3), name + "分散分攤判定");
            AddFlesh(timeline, start + DoorSchedule.SlaughterFlesh, () => DoorData.SlaughterFlesh(east));

            timeline.At(start + DoorSchedule.SlaughterFlesh + 0.1, () => MoveAll(slot => Hand(knock, westFirst, slot), (start + 17, first - 0.25), first + 0.05, urgent: true), name + "第一隻手站位");
            AddHand(timeline, name + "第一隻手", first, knock, westFirst);
            timeline.At(first + (knock ? 1.15 : 0.15), () => MoveAll(slot => Hand(knock, !westFirst, slot), (first + 1.8, second - 0.8), second + 0.05, urgent: true), name + "第二隻手站位");
            AddHand(timeline, name + "第二隻手", second, knock, !westFirst);
            timeline.At(second + (knock ? 1.2 : 0.3), () => MoveAll(Ready, (second + 2, second + 4),
                round < 2 ? start + DoorSchedule.Slaughter[1] - DoorSchedule.Slaughter[0] + 1 : T(DoorSchedule.Enrage)), name + "回場中");
        }

        private static SimPosition Ready(int slot) => Spot(new Vector2(slot < 4 ? 97 : 103, 93 + slot % 4 * 2), 0.6f);

        private static SimPosition Hand(bool knock, bool west, int slot)
            => knock ? Spot(DoorData.ClawStand(west), 0.12f) : Spot(DoorData.BreathStand(west) + new Vector2(0, (slot % 4 - 1.5f) * 1.2f), 0.2f);

        private void AddHand(SimTimeline timeline, string name, double hit, bool knock, bool west)
        {
            if (knock)
            {
                timeline.At(hit - 0.8, () => BossGesture(west ? 46287u : 46288u), name + "揮爪");
                timeline.At(hit, () =>
                {
                    if (Finished)
                        return;
                    var claw = DoorData.Claw(west);
                    Helper(claw).ExecuteUntargeted(Plain(47559), hits: AliveParty);
                    MarkAirborne(AliveSlots.ToArray(), 2);
                    SimKnockback.Resolve(Scheduler, AliveParty, KnockbackEffect.Radial(claw, DoorData.ClawDistance, 0.9f), name: "爪子擊退");
                }, name + "擊退");
                return;
            }
            // 吐息比擊退晚 0.2 秒判定。
            var origin = DoorData.BreathOrigin(west);
            AddAreas(timeline, "蛇頭吐息", hit + 0.15, 1, Define(47548, ActionArea.Rectangle(DoorData.BreathLength, DoorData.BreathWidth)), () => new[] { (origin, 0d) },
                (spot, place, heading) => InBeam(spot, place, heading, DoorData.BreathLength, DoorData.BreathWidth));
            timeline.At(hit - 0.9, () => BossGesture(west ? 46289u : 46290u), name + "吐息演出");
        }
    }
}
