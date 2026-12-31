using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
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

namespace Simulant.Content.M9S.Presets
{
    internal enum M9SBatPattern
    {
        Any, First, Second
    }

    /// <summary>
    /// 繁中服分支：蝙蝠踐踏。全員帶詛咒，圓環碰到人就以他為中心爆炸，同時要躲三圈蝙蝠。
    /// 兩次的內容相同，由子類別決定時間與後面接的機制。
    /// </summary>
    internal abstract class M9SBats : M9SSectionPreset
    {
        private const ushort CurseStatus = 4729;
        private const ushort VulnerabilityStatus = 2941;
        private const double RingPollInterval = 0.05;

        protected static ComboBoxOption<M9SBatPattern> PatternOption(string property)
            => new ComboBoxOption<M9SBatPattern>(property, "蝙蝠的圖形", M9SBatPattern.Any, new Map<M9SBatPattern>
            {
                [M9SBatPattern.Any] = "隨機",
                [M9SBatPattern.First] = "中圈和內外圈反方向",
                [M9SBatPattern.Second] = "三圈同方向"
            }, "紀錄裡出現過這兩種圖形。整個圖形每次再隨機旋轉 90 度的倍數（旋轉是推論）。");

        protected static ComboBoxOption<int> TurnOption(string property)
            => Branch(property, "蝙蝠圖形的方向", "原本的方向", "逆時針轉 90 度", "轉 180 度", "順時針轉 90 度");

        protected abstract M9SBatPattern SelectedPattern { get; }
        protected abstract int SelectedTurn { get; }
        protected abstract double Stomp { get; }
        protected sealed override bool NeedsBats => true;

        private BatPatternData.Bat[] _pattern;
        private BatPatternData.Plan _plan;
        private readonly bool[] _cursed = new bool[8];
        private readonly double[] _vulnerableUntil = new double[8];

        protected override void PrepareExercise()
        {
            var log = SelectedPattern == M9SBatPattern.Any ? Random.Next(2) : SelectedPattern == M9SBatPattern.First ? 0 : 1;
            _pattern = BatPatternData.Build(log, Fix(SelectedTurn, Random.Next(4)));
        }

        protected void AddBats(SimTimeline timeline)
        {
            var zero = T(Stomp);
            var stomp = Define(45940, ActionArea.Circle(BatPatternData.StompRadius));
            timeline.At(zero, () =>
            {
                _plan = BatPatternData.Solve(_pattern, Shape == M9SArenaShape.Square);
                BossCast(Plain(45898));
                foreach (var slot in AliveSlots.ToArray())
                {
                    _cursed[slot] = true;
                    Scene.Party[slot].SetStatus(CurseStatus, 0, 0, Boss);
                }
                MoveAll(slot => Spot(BatPatternData.StartPosition(slot, Shape == M9SArenaShape.Square)), (zero + 2, zero + BatPatternData.StompHit - 1), zero + BatPatternData.StompHit);
            }, "蝙蝠踐踏讀條");
            AddDodge(timeline, "蝙蝠踐踏", stomp, zero + BatPatternData.StompHit, 4.98, () => Center);

            timeline.At(zero + BatPatternData.RingStart, () =>
            {
                Helper(Center).Execute(Plain(45900), hits: Array.Empty<SimActor>());
                Poll(RingPollInterval, ExpandRing, "圓環擴大");
            }, "圓環出現");

            timeline.At(zero + BatPatternData.BatsAppear, () =>
            {
                for (var i = 0; i < _pattern.Length; i++)
                {
                    var start = _pattern[i].PositionAt(0);
                    LandBat(i, start, HeadingOf(start, _pattern[i].PositionAt(BatPatternData.BatsDepart + 0.1)));
                }
            }, "蝙蝠出現");
            timeline.At(zero + BatPatternData.BatsDepart, () =>
            {
                if (Finished)
                    return;
                for (var i = 0; i < _pattern.Length; i++)
                    Bats[i].SetStatus(BatOrbitStatus, 0, BatPatternData.BatRingParam[_pattern[i].Ring], Bats[i]);
                Poll(0.2, FlyBats, "蝙蝠飛行", 0.2);
            }, "蝙蝠起飛");
            // 內圈蝙蝠的刷新點就是安全點，落地就能站好。判定用的是約 0.45 秒前的位置，至少提早 0.7 秒到。
            timeline.At(zero + BatPatternData.Adjust, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, Spot(_plan.Wait[slot]), (zero + 2.5, zero + BatPatternData.StompHit - 0.7), zero + (BatPatternData.IsNear(slot) ? BatPatternData.BatBlast[0] : BatPatternData.BatBlast[1]), urgent: true);
            }, "依內圈蝙蝠的刷新點站位");
            timeline.At(zero + BatPatternData.MainTankRun, () => Move(0, Spot(_plan.Blast[0], 0.2f), zero + 6.4, zero + BatPatternData.MainTankBack, urgent: true), "MT 進場中撞圈");
            timeline.At(zero + BatPatternData.MainTankBack, () =>
            {
                Move(0, Spot(_plan.Retreat[0]), zero + 8.4, zero + BatPatternData.BatBlast[0] + 0.6, urgent: true);
                Move(1, Spot(_plan.Blast[1], 0.2f), zero + 8.4, zero + BatPatternData.BatBlast[0] + 0.6);
            }, "MT 退回安全點，ST 等圈");
            timeline.At(zero + BatPatternData.MeleeRun, () =>
            {
                foreach (var slot in new[] { 4, 5 })
                    Move(slot, Spot(_plan.Blast[slot], 0.3f), zero + 10.6, zero + 11.1, urgent: true);
            }, "D1、D2 左右分開撞圈");
            // 內圈爆完、圈也過去了，近戰與坦克往場內走，躲中圈蝙蝠。
            timeline.At(zero + BatPatternData.TanksIn, () => MoveIn(0, 1), "坦克往場內");
            timeline.At(zero + BatPatternData.MeleeIn, () => MoveIn(4, 5), "近戰往場內");
            timeline.At(zero + BatPatternData.FarRun, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (!BatPatternData.IsNear(slot))
                        Move(slot, Spot(_plan.Blast[slot]), zero + BatPatternData.BatBlast[2] - 0.6, zero + BatPatternData.BatBlast[2] + 0.1, urgent: true);
            }, "遠程穿過圈往場內");

            for (var i = 0; i < _pattern.Length; i++)
            {
                var index = i;
                var bat = _pattern[i];
                var blast = zero + BatPatternData.BatBlast[bat.Ring];
                var action = Define(45941, ActionArea.Circle(BatPatternData.BlastRadius));
                timeline.At(blast - BatPatternData.BatCast, () =>
                {
                    Teleport(Bats[index], bat.BlastPosition, Bats[index].Heading);
                    Bats[index].BeginCast(action);
                }, "蝙蝠讀條");
                timeline.At(blast, () => Scene.Run(Dodge("蝙蝠爆炸", action, bat.BlastPosition, 0, Bats[index], HitPenalty.Death)), "蝙蝠爆炸");
                timeline.At(blast + 0.8, () => RenewBat(index), "收走蝙蝠");
            }

            void MoveIn(params int[] slots)
            {
                foreach (var slot in slots)
                {
                    var heading = M9SArena.HeadingOf(slot < 2 ? _plan.Wait[slot] : _plan.Blast[slot]);
                    Move(slot, Spot(slot == 0 ? BatPatternData.TankRetreat(heading, Boss.Pos) : M9SArena.Polar(heading, BatPatternData.NearRetreatRadius)),
                        zero + BatPatternData.BatBlast[1] - 0.3, zero + BatPatternData.BatBlast[2] + 0.1, urgent: true);
                }
            }

            bool FlyBats()
            {
                var now = Now - zero;
                var flying = false;
                for (var i = 0; i < _pattern.Length; i++)
                {
                    if (now >= BatPatternData.BatBlast[_pattern[i].Ring] - BatPatternData.BatCast - 0.05)
                        continue;
                    flying = true;
                    Bats[i].FollowNetworkTo(_pattern[i].PositionAt(now + 0.3), 32);
                }
                return flying;
            }
        }

        /// <summary>圓環擴大到帶詛咒的人身上時引爆。全部引爆或超出場地後停止。</summary>
        private bool ExpandRing()
        {
            var radius = BatPatternData.RingRadius(Now - T(Stomp));
            var snapshot = Scene.Snapshot();
            foreach (var member in snapshot.Members)
                if (_cursed[member.Slot] && IsAlive(member.Slot) && Vector2.Distance(member.Position, Center) <= radius)
                    Detonate(member.Slot, snapshot);
            return radius < 30 && AliveSlots.Any(slot => _cursed[slot]);
        }

        private void Detonate(int target, PartySnapshot snapshot)
        {
            _cursed[target] = false;
            Scene.Party[target].RemoveStatus(CurseStatus, Boss);
            var action = Define(45942, ActionArea.Circle(BatPatternData.BlastRadius));
            var hits = snapshot.InArea(action.Area, snapshot.Get(target).Position).Select(member => member.Slot).Where(IsAlive).ToArray();
            Helper(snapshot.Get(target).Position).Execute(action, Scene.Party[target], hits: hits.Select(slot => Scene.Party[slot]).ToArray());

            // 帶著魔法傷害增加再被打到會死，坦克也一樣；紀錄中兩位坦克各中一次，陣亡一人，活著的那位開著無敵〔FF Logs〕。
            var doubled = hits.Where(slot => Now < _vulnerableUntil[slot]).ToArray();
            var dead = doubled.Where(slot => !Invulnerable(slot)).ToArray();
            foreach (var slot in hits.Except(dead))
            {
                _vulnerableUntil[slot] = Now + BatPatternData.MagicVulnerability;
                Afflict(slot, VulnerabilityStatus, BatPatternData.MagicVulnerability);
            }
            if (doubled.Length > 0)
                Punish(MechanicError.Targeted("詛咒爆炸重疊", new[] { target }, hits, target)
                    .WithAttribution(doubled.Contains(Self) || target == Self ? new[] { Self } : Array.Empty<int>(), "可能是自身站得太近"),
                    dead, HitPenalty.Death);
        }
    }

    /// <summary>繁中服分支：第一次蝙蝠踐踏與殘暴之雨。</summary>
    [PhaseSelectionOrder(2)]
    internal sealed class M9SFirstBats : M9SBats
    {
        internal override M9SSection Section => M9SSection.FirstBats;
        public override string Name => "2 蝙蝠踐踏、殘暴之雨";
        public override string Description => "全員帶詛咒，圓環由內往外擴大，碰到人就以他為中心爆炸（半徑 8）。同時要躲內、中、外三圈蝙蝠。\n" +
            "內圈蝙蝠的刷新點就是安全點：坦克站 A、1、B、2 半場那一隻，近戰站 C、3、D、4 半場那一隻，遠程在自己的角落。" +
            "MT 躲完踐踏立刻進場中撞圈再退回來，ST 在原地等圈；D1、D2 等內圈蝙蝠爆完，往左右相鄰的標點撞圈；遠程等中圈蝙蝠爆完，穿過圈進場中。之後在場中集合分攤殘暴之雨。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            PatternOption(nameof(Pattern)),
            TurnOption(nameof(Turn))
        };

        [SimOption] public int Turn { get; set; }
        [SimOption] public M9SBatPattern Pattern { get; set; }
        protected override M9SBatPattern SelectedPattern => Pattern;
        protected override int SelectedTurn => Turn;
        protected override double Stomp => M9SSchedule.VampStomp1;

        protected override void Build(SimTimeline timeline)
        {
            AddBats(timeline);
            // 這一次打完不轉頭，直接接跳回場中〔FF Logs：三場〕。
            AddBrutalRain(timeline, T(M9SSchedule.Rain1), T(M9SSchedule.Rain1Hit), settle: 3.1);
        }
    }

    /// <summary>繁中服分支：圓形場地的第二次蝙蝠踐踏、半月斬、殘暴之雨、貪渴。</summary>
    [PhaseSelectionOrder(6)]
    internal sealed class M9SSecondBats : M9SBats
    {
        internal override M9SSection Section => M9SSection.SecondBats;
        public override string Name => "6 圓形場地的蝙蝠踐踏、半月斬、貪渴";
        public override string Description => "在圓形場地再做一次蝙蝠踐踏，接著半月斬與殘暴之雨，最後貪渴把場地恢復成方形。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            PatternOption(nameof(Pattern)),
            new CheckBoxOption(nameof(Large), "大範圍半月斬", false, "首領的滿足到 8 層以上時，半月斬會多蓋過中線 4 公尺。只影響單項練習。"),
            TurnOption(nameof(Turn)),
            HalfMoonOption(nameof(HalfMoon))
        };

        [SimOption] public int Turn { get; set; }
        [SimOption] public int HalfMoon { get; set; }
        [SimOption] public M9SBatPattern Pattern { get; set; }
        [SimOption] public bool Large { get; set; }
        protected override M9SBatPattern SelectedPattern => Pattern;
        protected override int SelectedTurn => Turn;
        protected override double Stomp => M9SSchedule.VampStomp2;
        internal override M9SArenaShape StartShape => M9SArenaShape.Circle;
        internal override int StartSatiety => Large ? M9SSchedule.LargeSatiety : M9SSchedule.MassSlaughterSatiety;

        private bool _leftFirst;

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _leftFirst = Fix(HalfMoon, Random.Next(2) == 0);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddBats(timeline);
            // 外圈蝙蝠爆炸和半月斬起讀是同一刻。
            AddHalfMoon(timeline, T(M9SSchedule.HalfMoon5), null, _leftFirst, null);
            AddBrutalRain(timeline, T(M9SSchedule.Rain2), T(M9SSchedule.Rain2Hit), settle: 2.8);
            AddThirst(timeline, T(M9SSchedule.Thirst), T(M9SSchedule.ThirstHit));
        }
    }
}
