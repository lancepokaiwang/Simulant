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
    public enum LordStrategy { NorthUp, EastUp }

    /// <summary>繁中服分支：本體二運。偽人連線、六條技能線，之後偽人依序重播。</summary>
    [PhaseSelectionOrder(13)]
    internal sealed class LordStaging : LordPreset
    {
        internal override LordSection Section => LordSection.Staging;
        public override string Name => "本體 2 二運";
        public override string Description => "模仿細胞與時空重現。每個人連到一個偽人，偽人的方位決定要接哪一條線。\n\n" +
            "・常規（A 朝上）：偽人在 A 接首領本體，C 不接；1、B、2 從 A 順時針找扇、攤、圈，4、D、3 從 A 逆時針找扇、攤、圈。\n" +
            "・うしこ式（B 朝上）：偽人在 B 接首領本體，D 不接；從 B 逆時針 1、A、4 接攤、扇、圈，順時針 2、C、3 接攤、扇、圈。\n" +
            "・線在鎖定前可以搶：站到線上就會轉過來。鎖定後才離開來源。沒有線的人會吃到一個大圈。\n" +
            "・首領跳到接本體線的人身上，朝最近的 4 人放小扇，三個大圈要拉遠；接著兩組四人分攤，扇形的人朝外面噴，再躲蛇踢。\n" +
            "・時空重現：偽人依 AC、13、BD、24 的順序重播，扇形一律朝場中。近界或遠界陰怒打最近或最遠的兩人，各要兩人分攤。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            new ComboBoxOption<LordStrategy>(nameof(Strategy), "二運打法", LordStrategy.NorthUp, new Map<LordStrategy>
            {
                [LordStrategy.NorthUp] = "常規（A 朝上）", [LordStrategy.EastUp] = "うしこ式（B 朝上）"
            }),
            Branch(nameof(MyDouble), "我的偽人在哪個方位", LordData.DirectionNames),
            Branch(nameof(Wrath), "陰怒", "近界（打最近的兩人）", "遠界（打最遠的兩人）")
        };

        [SimOption] public int MyDouble { get; set; }
        [SimOption] public int Wrath { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixOwn(MyDouble, Rolled.Double, Self);
            Rolled.WrathNear = Fix(Wrath, Rolled.WrathNear);
        }

        [SimOption] public LordStrategy Strategy { get; set; }
        private bool EastUp => Strategy == LordStrategy.EastUp;

        private List<LordLine>[] _held;
        private int[] _waved = Array.Empty<int>();
        private Vector2 _landing;

        private int DirectionOf(int slot) => Rolled.Double[slot];
        private int SlotAt(int direction) => Array.IndexOf(Rolled.Double, direction);
        private int[] Holding(LordLine line) => Enumerable.Range(0, 8).Where(slot => IsAlive(slot) && _held[slot].Contains(line)).ToArray();
        private int[] Bursting => Enumerable.Range(0, 8).Where(slot => IsAlive(slot) && (_held[slot].Count == 0 || _held[slot].Contains(LordLine.Burst))).ToArray();

        /// <summary>方位 <paramref name="direction"/> 的偽人要重播什麼。沒有線的人吃到大圈，重播也是大圈。</summary>
        private IEnumerable<LordLine> Replays(int direction)
        {
            var held = _held[SlotAt(direction)];
            return held.Count == 0 ? new List<LordLine> { LordLine.Burst } : held;
        }

        protected override void Build(SimTimeline timeline)
        {
            var wanted = LordData.Wanted(EastUp);
            // 從中間接續重播時沒有接線的過程，先照打法填好。
            _held = Enumerable.Range(0, 8).Select(slot => wanted[DirectionOf(slot)]).Select(line => line == LordLine.None ? new List<LordLine>() : new List<LordLine> { line }).ToArray();
            _landing = LordData.LandingSpot(EastUp);
            _waved = Enumerable.Range(0, 8).Where(slot => wanted[DirectionOf(slot)] == LordLine.Fan || wanted[DirectionOf(slot)] == LordLine.Slam).ToArray();

            timeline.At(T(LordSchedule.StagingCast), () => BossCast(46305), "模仿細胞讀條");
            AddDoubles(timeline, () => Rolled.Double, () => LordData.EightOrder, T(LordSchedule.DoublesAppear), LordSchedule.DoublesInterval,
                T(LordSchedule.DoublesLock), T(LordSchedule.DoublesLock) + 3, LordWorld.Any);
            timeline.At(T(LordSchedule.SixCast), () => BossCast(46296), "自我複製讀條");
            timeline.At(T(LordSchedule.SixCast) + 1, () => MoveAll(slot => Spot(LordData.Direction(DirectionOf(slot), 6), 0.5f),
                (T(LordSchedule.SixCast) + 3, T(LordSchedule.LinesAppear) - 2), T(LordSchedule.LinesAppear)), "站到自己偽人的方向");
            timeline.At(T(LordSchedule.SixAppear), () =>
            {
                for (var i = 0; i < 6; i++)
                    SummonClone(8 + i, LordData.SixSpot(i), HeadingOf(LordData.SixSpot(i), LordData.Center));
            }, "六個分身出現");
            timeline.At(T(LordSchedule.LinesAppear), () =>
            {
                if (Finished)
                    return;
                var takers = LordData.SixTakers(Rolled.Six, EastUp);
                OpenLines(Enumerable.Range(0, 6).Select(i => (Scene.Clones[8 + i], Rolled.Six[i], Rolled.SixHolder[i], SlotAt(takers[i])))
                    .Concat(new[] { (Boss, LordLine.Boss, Rolled.SixHolder[6], SlotAt(Array.IndexOf(wanted, LordLine.Boss))) }), T(LordSchedule.LinesLock));
                // 不接線的人先離開，免得擋到別人的線。
                var spare = SlotAt(Array.IndexOf(wanted, LordLine.None));
                Move(spare, Spot(LordData.WaveSpot(DirectionOf(spare), EastUp), 0.3f), (Now + 1.5, T(LordSchedule.LinesLock) - 1), T(LordSchedule.LinesLock));
            }, "技能線出現");
            timeline.At(T(LordSchedule.LinesLock), () =>
            {
                if (Finished)
                    return;
                _held = LockLines();
                MoveAll(slot => Spot(LordData.WaveSpot(DirectionOf(slot), EastUp), 0.2f), (Now + 2, T(LordSchedule.Firefall) - 0.9), T(LordSchedule.Burst) + 0.05, urgent: true);
            }, "技能線鎖定");
            AddFirefall(timeline);
            AddSlams(timeline, wanted);
            AddReenactment(timeline);
        }

        /// <summary>六個分身裡放這種線的那幾個。</summary>
        private IEnumerable<SimActor> Casting(LordLine line) => Enumerable.Range(0, 6).Where(i => Rolled.Six[i] == line).Select(i => Scene.Clones[8 + i]);

        private void AddFirefall(SimTimeline timeline)
        {
            var target = -1;
            timeline.At(T(LordSchedule.FirefallCast), () => BossCast(46307), "落火飛濺讀條");
            timeline.At(T(LordSchedule.FirefallCast) + 1.5, () =>
            {
                DropLines();
            }, "技能線收起");
            // 分身留在場上，照自己的線放出大圈、分攤與扇形之後才消失〔FF Logs〕。
            // 三種分身各自在出招後融化〔實戰影片〕。
            void Melt(double at, LordLine line, string name) => timeline.At(T(at), () => MeltClones(Enumerable.Range(0, 6).Where(i => Rolled.Six[i] == line).Select(i => 8 + i)), name);
            Melt(LordSchedule.Burst + 1.8, LordLine.Burst, "大圈分身融化");
            Melt(LordSchedule.Slam + 2.6, LordLine.Slam, "分攤分身融化");
            Melt(LordSchedule.Slam + 3.9, LordLine.Fan, "扇形分身融化");
            timeline.At(T(LordSchedule.Firefall), () =>
            {
                if (Finished)
                    return;
                target = Holding(LordLine.Boss).DefaultIfEmpty(-1).First();
                if (target < 0)
                    return;
                _landing = Scene.Party[target].JudgementPosition;
                Slide(Boss, _landing, 0.35, HeadingOf(_landing, LordData.Center));
                var hit = BurstOn(46308, target, LordData.FirefallRadius, Boss);
                Strike("落火飛濺", new[] { (target, hit) }, 4.96f);
            }, "落火飛濺判定");
            timeline.At(T(LordSchedule.Waves), () =>
            {
                if (Finished || target < 0)
                    return;
                // 最近的四人，不含首領跳過去的那位。
                _waved = ByDistance(AliveSlots.Where(slot => slot != target), _landing).Take(4).ToArray();
                Strike("炎波", _waved.Select(wave => (wave, Fan(46309, _landing, HeadingOf(_landing, Scene.Party[wave].JudgementPosition), LordData.WaveLength, LordData.WaveDegrees, except: target))).ToArray(), 4.96f);
            }, "炎波判定");
            timeline.At(T(129.5), () =>
            {
                Gesture(Boss, 46310);
                foreach (var clone in Casting(LordLine.Burst))
                    Gesture(clone, 46310);
            }, "首領與大圈分身起手");
            timeline.At(T(LordSchedule.Burst), () => BurstsOn("魔力爆發", 46311, Bursting), "魔力爆發判定");
        }

        private void AddSlams(SimTimeline timeline, LordLine[] wanted)
        {
            timeline.At(T(LordSchedule.Burst) + 0.15, () => MoveAll(slot => Spot(LordData.PartySlamSpot(DirectionOf(slot), EastUp), 0.5f),
                (Now + 1.5, T(LordSchedule.Slam) - 0.9), T(LordSchedule.Slam) + 0.05, urgent: true), "兩組分攤");
            timeline.At(T(LordSchedule.Slam), () =>
            {
                if (Finished)
                    return;
                var slams = Casting(LordLine.Slam).ToArray();
                SlamOn("重猛擊", 46312, Holding(LordLine.Slam).Select((slot, i) => (i < slams.Length ? slams[i] : null, slot)));
                foreach (var clone in Casting(LordLine.Fan))
                    Gesture(clone, 46313);
                MoveAll(slot => Spot(_held[slot].Contains(LordLine.Fan) ? LordData.FanSpot(DirectionOf(slot), EastUp) : LordData.AfterSlamSpot(DirectionOf(slot), EastUp), 0.15f),
                    (Now + 0.3, Now + 0.8), T(LordSchedule.FanHit) + 0.05, urgent: true);
            }, "重猛擊判定");
            timeline.At(T(LordSchedule.FanSnapshot) - 0.4, () =>
            {
                foreach (var slot in Holding(LordLine.Fan))
                    FaceMember(slot, LordData.FanHeading(DirectionOf(slot), EastUp), 0.6);
            }, "扇形朝外");
            var shots = new List<(int Target, Vector2 Origin, double Heading)>();
            timeline.At(T(LordSchedule.FanSnapshot), () =>
            {
                shots.Clear();
                if (Finished)
                    return;
                foreach (var slot in Holding(LordLine.Fan))
                {
                    shots.Add((slot, Scene.Party[slot].JudgementPosition, Scene.Party[slot].JudgementHeading));
                    Helper(Scene.Party[slot].JudgementPosition, Scene.Party[slot].JudgementHeading).ExecuteUntargeted(Plain(46314), hits: Array.Empty<SimActor>());
                }
            }, "扇形記下面向");
            timeline.At(T(LordSchedule.FanHit), () =>
            {
                if (!Finished)
                    // 紀錄的角度比 45° 寬，用 50° 判定〔FF Logs〕。
                    PunishStruck("出血投射", shots.SelectMany(shot => Fan(46315, shot.Origin, shot.Heading, LordData.FanLength, 50, except: shot.Target)).ToArray());
            }, "出血投射判定");
            AddKick(timeline, T(LordSchedule.SecondKick), T(LordSchedule.SecondKickHit), T(LordSchedule.FanHit) + 0.15, () => _landing);
        }

        private void AddReenactment(SimTimeline timeline)
        {
            var near = Rolled.WrathNear;
            timeline.At(T(LordSchedule.ReenactCast), () => BossCast(46316), "時空重現讀條");
            timeline.At(T(LordSchedule.ReenactCast) + LordSchedule.ReenactWind, WindDoubles, "偽人腳下出現時鐘");
            timeline.At(T(LordSchedule.WrathCast), () => BossCast(near ? 46382u : 46383u), near ? "近界陰怒讀條" : "遠界陰怒讀條");
            for (var i = 0; i < 4; i++)
            {
                var group = i;
                var at = T(LordSchedule.Replay[group]);
                var leave = group == 0 ? T(LordSchedule.ReenactCast) - 4 : T(LordSchedule.Replay[group - 1]) + LordSchedule.ReplayFan + 0.1;
                timeline.At(leave, () => MoveAll(slot => Spot(LordData.ReplaySpot(group, slot, DirectionOf(slot), EastUp), 0.15f),
                    group == 0 ? (at - 6, at - 1) : (leave + 0.8, at + (Replays(group).Concat(Replays(group + 4)).Contains(LordLine.Boss) ? -0.2 : 0.6)),
                    at + LordSchedule.ReplayFan + 0.05, urgent: true), $"重播第 {group + 1} 組站位");
                AddReplay(timeline, $"重播第 {group + 1} 組", at, () => new[] { group, group + 4 }, Replays, group * 2, () => _waved);
                AddDoubleLeave(timeline, at, $"第 {group + 1} 組", () => new[] { SlotAt(group), SlotAt(group + 4) }, slot => Replays(DirectionOf(slot)).Contains(LordLine.Slam));
            }
            timeline.At(T(LordSchedule.Spite), () =>
            {
                if (Finished)
                    return;
                var order = ByDistance(AliveSlots, Boss.Pos);
                if (!near)
                    Array.Reverse(order);
                var shots = order.Take(2).Select(target => BurstOn(46384, target, LordData.SpiteRadius)).ToArray();
                foreach (var hit in shots)
                    RequireShare("陰怒", hit, 2);
                PunishStruck("陰怒", shots.SelectMany(hit => hit).GroupBy(slot => slot).Where(group => group.Count() > 1 && !Invulnerable(group.Key)).Select(group => group.Key),
                    HitPenalty.Death, "兩個圈重疊，同時吃到兩發"); // 〔推論〕比照第二、三層與門神的紀錄。
                Wound("陰怒", shots.SelectMany(hit => hit), 5.96f);
            }, "陰怒判定");
            timeline.At(T(LordSchedule.Replay[3]) + LordSchedule.ReplayFan + 0.2, Gather, "回到場中");
            timeline.At(T(LordSchedule.BossReturn), () =>
            {
                if (Finished)
                    return;
                Jump(Boss, 46297, LordData.Center, Boss.Heading, FollowMode);
            }, "首領回場中");
        }
    }
}
