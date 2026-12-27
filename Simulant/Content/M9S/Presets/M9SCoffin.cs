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
            "棺材機固定在紀錄中的時間（開怪後 115.7 秒）倒下，還沒有依輸出計算，也沒有做「來不及打倒就全滅」。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new CheckBoxOption(nameof(Large), "大範圍半月斬", false, "首領的滿足到 8 層以上時，半月斬會多蓋過中線 4 公尺。只影響單項練習。")
        };

        [SimOption] public bool Large { get; set; }
        internal override int StartSatiety => Large ? M9SSchedule.LargeSatiety : 0;
        protected override bool NeedsCoffin => true;

        private readonly bool[] _leftFirst = new bool[4];
        private readonly int[][] _saws = new int[CoffinData.Rounds][];

        protected override void PrepareExercise()
        {
            for (var i = 0; i < _leftFirst.Length; i++)
                _leftFirst[i] = Random.Next(2) == 0;
            for (var i = 0; i < _saws.Length; i++)
                _saws[i] = CoffinData.FirstSaws[Random.Next(CoffinData.FirstSaws.Length)];
        }

        protected override void Build(SimTimeline timeline)
        {
            var screech = T(M9SSchedule.Screech1);
            var narrow = T(M9SSchedule.Screech1Hit);
            timeline.At(screech, () =>
            {
                MarkArenaChanged();
                Scene.PlayMapEffect(0x0F, 2, 1);
                Boss.Cast(new ActionDef(45875));
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (screech + 1.5, screech + 4), narrow + 0.5);
            }, "淒厲尖嘯讀條");
            timeline.At(narrow, () =>
            {
                Raidwide(45926);
                SetShape(M9SArenaShape.Narrow);
                Teleport(Coffinmaker, new Vector2(M9SArena.Center.X, CoffinData.MachineY[0]));
            }, "淒厲尖嘯，場地變窄");

            for (var i = 0; i < CoffinData.Rounds; i++)
                AddRound(timeline, i);

            timeline.At(T(M9SSchedule.BossUntargetable), () => Boss.SetTargetable(false), "首領不可選中");
            timeline.At(T(M9SSchedule.CoffinTargetable), () =>
            {
                Coffinmaker.SetTargetable(true);
                Scene.SetCombatTarget(Coffinmaker);
            }, "棺材機可以選中");
            timeline.At(T(M9SSchedule.CoffinDown), () =>
            {
                Coffinmaker.SetTargetable(false);
                Coffinmaker.TakeDamage(uint.MaxValue);
                Boss.SetTargetable(true);
                // 電鋸跟著棺材機一起收掉；收掉的時間是〔推論〕。
                for (uint lane = 0; lane < 4; lane++)
                    PlaySaw(lane, CoffinData.SawOffAfterLastRound);
                Scene.SetCombatTarget(Boss);
            }, "棺材機被打倒");
            timeline.At(T(M9SSchedule.CoffinDown) + 3, () => Teleport(Coffinmaker, Scene.Parked), "收走棺材機");

            var last = CoffinData.BossSpots[2];
            AddHalfMoon(timeline, T(M9SSchedule.HalfMoon[3]), last.Position, last.Heading, _leftFirst[3], null);

            // 首領站在場外的 y=121.8，隊友留在場內等到首領回中央。
            timeline.At(T(M9SSchedule.HalfMoon[3]) + M9SSchedule.HalfMoonSecond + 0.2, () => MoveAll(
                slot => Spot(new Vector2(96 + slot % 4 * 2.6f, 113.5f + slot / 4 * 2)),
                (T(M9SSchedule.HalfMoon[3]) + 9.5, T(M9SSchedule.HalfMoon[3]) + 12), T(M9SSchedule.BossToCenter) + 0.7), "半月斬後在場內集合");
            timeline.At(T(M9SSchedule.BossToCenter), () => Boss.ExecuteAt(new ActionDef(45874), new Vector3(Center, 0), (float)Math.PI,
                hits: Array.Empty<SimActor>()), "首領跳回中央");
            timeline.At(T(M9SSchedule.BossToCenter) + 0.6, () =>
            {
                PlaceBoss(Center, Math.PI);
                Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            }, "首領落在中央");

            timeline.At(T(M9SSchedule.Screech2), () => Boss.Cast(new ActionDef(45875)), "第二次淒厲尖嘯讀條");
            timeline.At(T(M9SSchedule.Screech2Hit), () =>
            {
                Raidwide(45926);
                SetShape(M9SArenaShape.Square);
            }, "第二次淒厲尖嘯，場地恢復");
        }

        private void PlaySaw(uint lane, (ushort Play, ushort Save) effect)
            => Scene.PlayMapEffect(CoffinData.FirstSawSlot + lane, effect.Play, effect.Save);

        private void AddRound(SimTimeline timeline, int round)
        {
            var hit = T(M9SSchedule.AdvanceHit[round]);
            var origin = new Vector2(M9SArena.Center.X, CoffinData.AdvanceOriginY[round]);
            var boss = CoffinData.BossSpots[round];

            timeline.At(T(M9SSchedule.Advance[round]), () =>
            {
                Coffinmaker.Cast(new ActionDef(46853));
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
                for (uint lane = 0; lane < 4; lane++)
                    PlaySaw(lane, CoffinData.SawMove[round]);
            }, "棺材機前進，場地縮短");
            timeline.At(T(M9SSchedule.BossJump[round]), () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                Boss.ExecuteAt(new ActionDef(45874), new Vector3(boss.Position, 0), (float)boss.Heading, hits: Array.Empty<SimActor>());
            }, "首領跳到場邊");
            timeline.At(T(M9SSchedule.BossJump[round]) + 0.6, () => PlaceBoss(boss.Position, boss.Heading), "首領落在場邊");

            var cast = T(M9SSchedule.HalfMoon[round]);
            timeline.At(cast, () => Coffinmaker.Cast(new ActionDef(46854)), "電鋸讀條");
            var saw = Define(CoffinData.SawAction[round], ActionArea.Rectangle(CoffinData.SawLength[round], CoffinData.LaneWidth));
            AddSaws(_saws[round], cast + M9SSchedule.HalfMoonFirst);
            AddSaws(CoffinData.OtherSaws(_saws[round]), cast + 8.0);
            AddHalfMoon(timeline, cast, boss.Position, boss.Heading, _leftFirst[round], _saws[round]);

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
