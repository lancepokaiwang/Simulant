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
    /// <summary>繁中服分支：場地變窄、棺材機三次前進、電鋸加半月斬。</summary>
    [PhaseSelectionOrder(3)]
    internal sealed class M9SCoffin : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.Coffin;
        public override string Name => "3 棺材機、電鋸、半月斬";
        public override string Description => "淒厲尖嘯後東西兩側消失。棺材機從北邊前進三次，場地一次比一次短；每次前進後同時躲電鋸和半月斬，" +
            "電鋸先打兩條、3 秒後打另外兩條，半月斬也是先後打兩邊。最後再一次沒有電鋸的半月斬。\n\n" +
            "沒有勾選「依傷害輸出扣血」時，棺材機固定在紀錄中的時間（開怪後 115.7 秒）倒下。勾選時要打完才會倒：來不及時最後一次半月斬也有電鋸，再拖就把全員推出場地。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new CheckBoxOption(nameof(Large), "大範圍半月斬", false, "首領的滿足到 8 層以上時，半月斬會多蓋過中線 4 公尺。只影響單項練習。"),
            HalfMoonOption(nameof(HalfMoon), "半月斬（四次都一樣）"),
            Branch(nameof(BossSide), "首領前兩輪跳到哪一側", "先東後西", "先西後東"),
            Branch(nameof(Saws), "先出現的兩條電鋸（每輪都一樣）", "最外側兩條", "中間兩條", "西邊數來第 1、3 條", "西邊數來第 2、4 條")
        };

        [SimOption] public int HalfMoon { get; set; }
        [SimOption] public int Saws { get; set; }
        [SimOption] public int BossSide { get; set; }
        [SimOption] public bool Large { get; set; }
        internal override int StartSatiety => Large ? M9SSchedule.LargeSatiety : 0;
        protected override bool NeedsCoffin => true;

        private readonly bool[] _leftFirst = new bool[4];
        private bool _eastFirst;
        private readonly int[][] _saws = new int[CoffinData.Rounds + 1][];

        protected override void PrepareExercise()
        {
            _eastFirst = Fix(BossSide, Random.Next(2) == 0);
            for (var i = 0; i < _leftFirst.Length; i++)
                _leftFirst[i] = Fix(HalfMoon, Random.Next(2) == 0);
            for (var i = 0; i < _saws.Length; i++)
                _saws[i] = CoffinData.FirstSaws[Fix(Saws, Random.Next(CoffinData.FirstSaws.Length))];
        }

        protected override void Build(SimTimeline timeline)
        {
            var screech = T(M9SSchedule.Screech1);
            var narrow = T(M9SSchedule.Screech1Hit);
            AddScreech(timeline, screech, narrow, narrow: true);
            timeline.At(narrow, () =>
            {
                Teleport(Coffinmaker, new Vector2(M9SArena.Center.X, CoffinData.MachineY[0]));
                PlaySaws(CoffinData.SawAppear);
            }, "棺材機就位");

            for (var i = 0; i < CoffinData.Rounds; i++)
                AddRound(timeline, i);

            timeline.At(T(M9SSchedule.BossUntargetable), () => Boss.SetTargetable(false), "首領不可選中");
            timeline.At(T(M9SSchedule.CoffinTargetable), () =>
            {
                Coffinmaker.SetTargetable(true);
                Scene.SetCombatTarget(Coffinmaker);
                if (DamageActive)
                    FightAdd("棺材機", Coffinmaker, M9SCombatData.Coffinmaker, M9SCombatData.Coffinmaker.MaxHp, CoffinDowned, M9SCombat.CoffinFloor);
            }, "棺材機可以選中");
            if (DamageActive)
                AddLateCoffin(timeline);
            else
                timeline.At(T(M9SSchedule.CoffinDown), CoffinDowned, "棺材機被打倒");

            var last = CoffinData.BossSpot(2, _eastFirst);
            AddHalfMoon(timeline, T(M9SSchedule.HalfMoon[3]), last, _leftFirst[3], DamageActive ? _saws[CoffinData.Rounds] : null);

            // 首領站在場外的 y=121.8，隊友留在場內等到首領回中央。
            timeline.At(T(M9SSchedule.HalfMoon[3]) + M9SSchedule.HalfMoonSecond + 0.2, () => MoveAll(
                slot => Spot(new Vector2(96 + slot % 4 * 2.6f, 113.5f + slot / 4 * 2)),
                (T(M9SSchedule.HalfMoon[3]) + 9.5, T(M9SSchedule.HalfMoon[3]) + 12), T(M9SSchedule.BossToCenter) + 0.7), "半月斬後在場內集合");
            // 之後先在場邊轉向坦克，140.4 秒起走回場內〔FF Logs〕。
            timeline.At(T(M9SSchedule.HalfMoon[3]) + M9SSchedule.HalfMoonSecond + 1, () => FaceTank(), "首領恢復跟著坦克");

            AddScreech(timeline, T(M9SSchedule.Screech2), T(M9SSchedule.Screech2Hit), narrow: false);
        }

        private readonly List<SimActor> _lateSaws = new List<SimActor>();

        private void CoffinDowned()
        {
            Coffinmaker.StopCasting();
            Coffinmaker.SetTargetable(false);
            Coffinmaker.TakeDamage(uint.MaxValue);
            Boss.SetTargetable(true);
            // 棺材機一倒，讀條中的電鋸就取消〔FF Logs〕；場地效果跟著收掉的時間是〔推論〕。
            foreach (var saw in _lateSaws)
                saw.StopCasting();
            _lateSaws.Clear();
            for (uint lane = 0; lane < 4; lane++)
                PlaySaw(lane, CoffinData.SawOffAfterLastRound);
            Scene.SetCombatTarget(Boss);
            Scheduler.ScheduleAfter(2, () => FadeAway(Coffinmaker, () => Teleport(Coffinmaker, Scene.Parked)), "棺材機淡出");
        }

        /// <summary>棺材機還沒倒：最後一次半月斬照樣有電鋸〔FF Logs〕，再沒打倒就把全員推出場地〔cactbot〕。</summary>
        private void AddLateCoffin(SimTimeline timeline)
        {
            const int round = CoffinData.Rounds - 1;
            var cast = T(M9SSchedule.HalfMoon[CoffinData.Rounds]);
            var saw = Define(CoffinData.SawAction[round], ActionArea.Rectangle(CoffinData.SawLength[round], CoffinData.LaneWidth));
            saw.OmenDelay = CoffinData.OmenDelay;
            timeline.At(cast, () =>
            {
                if (IsFighting(Coffinmaker))
                    Coffinmaker.Cast(Plain(46854));
            }, "棺材機還沒倒，電鋸讀條");
            Add(_saws[CoffinData.Rounds], cast + M9SSchedule.HalfMoonFirst);
            Add(CoffinData.OtherSaws(_saws[CoffinData.Rounds]), cast + 8.0);

            timeline.At(T(M9SCombat.CoffinPush), () =>
            {
                if (IsFighting(Coffinmaker))
                    Coffinmaker.Cast(Plain(46853));
            }, "棺材機還沒倒，最後一次前進");
            timeline.At(T(M9SCombat.CoffinPushHit), () =>
            {
                if (!Survived(Coffinmaker))
                    return;
                AbandonFight(Coffinmaker);
                Kill(AliveSlots.ToArray(), "棺材機沒有打倒，被推出場地");
            }, "棺材機把全員推出場地");

            void Add(int[] lanes, double at)
            {
                foreach (var lane in lanes)
                {
                    var origin = new Vector2(CoffinData.LaneX[lane], CoffinData.SawOriginY(round));
                    SimActor caster = null;
                    timeline.At(at - 4.98, () =>
                    {
                        if (!IsFighting(Coffinmaker))
                            return;
                        PlaySaw((uint)lane, CoffinData.SawPush[round]);
                        caster = Helper(origin);
                        caster.BeginCast(saw, heading: 0);
                        _lateSaws.Add(caster);
                    }, "電鋸往前推");
                    timeline.At(at, () =>
                    {
                        if (caster == null || !IsFighting(Coffinmaker))
                            return;
                        _lateSaws.Remove(caster);
                        Scene.Run(Dodge("電鋸", saw, origin, 0, caster));
                    }, "電鋸判定");
                }
            }
        }

        private void PlaySaws((ushort Play, ushort Save) effect)
        {
            for (uint lane = 0; lane < CoffinData.LaneX.Length; lane++)
                PlaySaw(lane, effect);
        }

        private void PlaySaw(uint lane, (ushort Play, ushort Save) effect)
            => Scene.PlayMapEffect(CoffinData.FirstSawSlot + lane, effect.Play, effect.Save);

        private void AddRound(SimTimeline timeline, int round)
        {
            var hit = T(M9SSchedule.AdvanceHit[round]);
            var origin = new Vector2(M9SArena.Center.X, CoffinData.AdvanceOriginY[round]);
            var boss = CoffinData.BossSpot(round, _eastFirst);

            timeline.At(T(M9SSchedule.Advance[round]), () =>
            {
                Coffinmaker.Cast(Plain(46853));
                PlaySaws(CoffinData.SawMove[round]);
                // 前進打到的範圍是 y 起點往南 10 公尺，隊友退到更南邊。
                var safeY = origin.Y + CoffinData.AdvanceLength;
                MoveAll(slot => Spot(new Vector2(98 + slot % 4 * 1.3f, Math.Min(safeY + 2 + slot / 4, 118.5f))),
                    // 停到半月斬起讀：提早放開的話，坦克與近戰會追著棺材機跑出縮短後的場地。
                    (T(M9SSchedule.Advance[round]) + 1.2, hit - 1), T(M9SSchedule.HalfMoon[round]) + 0.1);
            }, "棺材機前進讀條");
            AddDodge(timeline, "棺材機前進", Define(45927, ActionArea.Rectangle(CoffinData.AdvanceLength, CoffinData.AdvanceWidth)),
                hit, 4.99, () => origin, penalty: HitPenalty.Death);
            timeline.At(hit + 0.05, () =>
            {
                Coffinmaker.MoveNetworkTo(new Vector2(M9SArena.Center.X, CoffinData.MachineY[round] + 10), 100);
                SetShape(CoffinData.Shapes[round]);
            }, "棺材機前進，場地縮短");
            timeline.At(T(M9SSchedule.BossJump[round]), () => Jump(Boss, 45874, boss.Position, boss.Heading), "首領跳到場邊");

            var cast = T(M9SSchedule.HalfMoon[round]);
            timeline.At(cast, () => Coffinmaker.Cast(Plain(46854)), "電鋸讀條");
            var saw = Define(CoffinData.SawAction[round], ActionArea.Rectangle(CoffinData.SawLength[round], CoffinData.LaneWidth));
            saw.OmenDelay = CoffinData.OmenDelay;
            AddSaws(_saws[round], cast + M9SSchedule.HalfMoonFirst);
            AddSaws(CoffinData.OtherSaws(_saws[round]), cast + 8.0);
            AddHalfMoon(timeline, cast, boss, _leftFirst[round], _saws[round]);

            void AddSaws(int[] lanes, double at)
            {
                foreach (var lane in lanes)
                {
                    timeline.At(at - 4.98, () => PlaySaw((uint)lane, CoffinData.SawPush[round]), "電鋸往前推");
                    AddDodge(timeline, "電鋸", saw, at, 4.98, () => new Vector2(CoffinData.LaneX[lane], CoffinData.SawOriginY(round)));
                }
            }
        }
    }
}
