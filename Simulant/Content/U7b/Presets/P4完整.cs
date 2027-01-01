using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Content.U7b.Mechanics;
using Simulant.Content.U7b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(4.9)]
    internal sealed partial class P4完整 : U7bPreset
    {
        internal enum Element
        {
            [RandomEnum(ShortLightning, LongLightning, ShortWater, LongWater)]
            Random,
            ShortLightning, LongLightning, ShortWater, LongWater
        }

        internal enum Bomb
        {
            [RandomEnum(Short, Long)]
            Random,
            Short, Long
        }

        internal enum EyeMotion
        {
            [RandomEnum(RealEye, FakeEye, NoEyeStill, NoEyeMoving)]
            Random,
            RealEye, FakeEye, NoEyeStill, NoEyeMoving
        }

        internal enum Chaos
        {
            [RandomEnum(Steel, Donut)]
            Random,
            Steel, Donut
        }

        internal enum Direction
        {
            [RandomEnum(N, NW, W, SW, S, SE, E, NE)]
            Random = -1,
            N, NW, W, SW, S, SE, E, NE
        }

        public override string Name => "P4 完整階段";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 29);
        public override PhaseData Phase => Scene.P34;
        public override string Description => "國服野隊解法。第一輪石化眼在場中雷安全區的對稱軸方向處理，第二輪在正南處理；石化眼點名 TH 在左 DPS 在右（面向 Boss）。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(SelfElement), "自身雷水", Element.Random,
                "短雷水在第一輪結算，長雷水在第二輪結算。分散或分攤由獲得雷水時的大十字真假決定。",
                (Element.Random, "隨機"), (Element.ShortLightning, "短雷"), (Element.LongLightning, "長雷"),
                (Element.ShortWater, "短水"), (Element.LongWater, "長水")),
            Choice(nameof(SelfBomb), "自身炸彈", Bomb.Random,
                "短炸彈在第一輪結算，長炸彈在第二輪結算。有眼時，石化眼與炸彈在同一輪結算。",
                (Bomb.Random, "隨機"), (Bomb.Short, "短炸彈"), (Bomb.Long, "長炸彈")),
            Choice(nameof(SelfEyeMotion), "自身石化眼與動靜", EyeMotion.Random,
                "真眼背對，假眼面對。動靜指自身加速度炸彈的要求，無眼時仍需觀察隊友的石化眼。",
                (EyeMotion.Random, "隨機"), (EyeMotion.RealEye, "真眼＋靜"), (EyeMotion.FakeEye, "假眼＋動"),
                (EyeMotion.NoEyeStill, "無眼＋靜"), (EyeMotion.NoEyeMoving, "無眼＋動")),
            Choice(nameof(FirstChaos), "第一次鋼鐵/月環（混沌之炎）", Chaos.Random,
                (Chaos.Random, "隨機"), (Chaos.Steel, "鋼鐵"), (Chaos.Donut, "月環")),
            Choice(nameof(SecondChaos), "第二次鋼鐵/月環（混沌之水）", Chaos.Random,
                (Chaos.Random, "隨機"), (Chaos.Steel, "鋼鐵"), (Chaos.Donut, "月環")),
            Choice(nameof(ExdeathDirection), "無之氾濫時艾克斯迪司的位置", Direction.Random,
                "艾克斯迪司在西南時，以他為北，左半場向中線偏移 1 米。中線右側 1–2 米也會同時命中兩色。",
                (Direction.Random, "隨機"), (Direction.N, "北"), (Direction.NW, "西北"),
                (Direction.W, "西"), (Direction.SW, "西南"), (Direction.S, "南"),
                (Direction.SE, "東南"), (Direction.E, "東"), (Direction.NE, "東北"))
        };

        public Element SelfElement { get; set; }
        public Bomb SelfBomb { get; set; }
        public EyeMotion SelfEyeMotion { get; set; }
        public Chaos FirstChaos { get; set; }
        public Chaos SecondChaos { get; set; }
        public Direction ExdeathDirection { get; set; } = Direction.Random;

        // 以闹哄哄魂击起读为机制时间轴零点。
        protected override double StartDelay => 8.23;

        // 魔法放出时，八个水圈和最多八个冰雷读条重叠。
        protected override int HelperCount => 16;

        private static readonly SimHpTrack HpTrack = new SimHpTrack(
            (0, 40330366), (9.812, 35879316), (18.759, 33147418), (30.727, 29090694),
            (39.707, 26575744), (48.678, 24812663), (60.582, 22201142), (69.521, 19948756),
            (80.208, 18026054), (90.217, 15687516), (99.513, 14014816), (109.539, 11919522),
            (120.422, 7360251), (125.685, 5726346));

        private 真假机制 _magic;

        // 前三组同时施放，第四组分开储存，第五组按魔法放出的头标反转或保留储存的真假。
        private readonly int[] _iceDir8 = new int[5];
        private readonly int[] _outerBoltDirN4 = new int[5];
        private readonly bool[] _iceReal = new bool[5];
        private readonly bool[] _boltReal = new bool[5];

        protected override string FormatFailure(MechanicError error) => TimedFailure("P4", error);

        protected override void OnStart()
        {
            Scene.KefkaP4 = Scene.SpawnEnemy(Npcs.凯夫卡_真假魔法, Center, πf);
            _magic = new 真假机制(this);
            PositionParty(InitialPosition, Scene.Center);
            StartCombat(Opening, BeginExercise);
        }

        private void Opening()
        {
            const double targetableAt = 3.05;
            var timeline = new SimTimeline();
            timeline.At(0.92, () => ShowDialogue(0x2E, Scene.KefkaP4), "凱夫卡登場對白");
            timeline.At(1, () => Scene.KefkaP4.PlayTimeline(0x1E43), "凱夫卡在場中顯現");
            timeline.At(1.16, Scene.SpawnMagicCasters, "生成艾克斯迪司和卡奧斯");
            timeline.At(targetableAt, Engage, "凱夫卡可選中");
            timeline.At(3.86, () => Scene.KefkaP4.FollowTopEnmity = EnmityFollowMode.FacingOnly, "凱夫卡面向一仇");
            timeline.At(5.12, AutoAttack, "凱夫卡普攻");
            timeline.At(8.15, () => ShowDialogue(0x1F, Scene.KefkaP4), "魂擊前對白");
            timeline.At(8.15, AutoAttack, "凱夫卡普攻");
            Play(timeline);

            void Engage()
            {
                Scene.KefkaP4.SetTargetable(true);
                Scene.KefkaP4.SetPartyEnmity(100, 90, 30, 30, 50, 50, 50, 50);
                new SimHpTrack((0, Npcs.凯夫卡_真假魔法.MaxHp), (StartDelay - targetableAt, HpTrack.HpAt(0)))
                    .Play(Scene.KefkaP4, Scheduler.ElapsedSeconds);
            }
        }

        private void BeginExercise()
        {
            for (var i = 0; i < 5; i++)
            {
                _iceDir8[i] = Random.Next(2) * 2 + 1;
                _outerBoltDirN4[i] = Random.Next(4);
                _iceReal[i] = Random.Next(2) == 0;
                _boltReal[i] = Random.Next(2) == 0;
            }
            AssignCrosses();
            BeginTimeline();
            var timeline = BuildExercise();
            BuildMovement(timeline);
            PlayFromOrigin(timeline);
        }

        private SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => HpTrack.Play(Scene.KefkaP4, Origin), "凱夫卡血量");
            timeline.At(0, () => Scene.KefkaP4.Cast(Actions.闹哄哄魂击), "鬧哄哄魂擊");
            timeline.At(4.92, () => MoveToEdge(Scene.ExdeathP4, 7, 20), "艾克斯迪司移至東北");
            timeline.At(4.94, () => MoveToEdge(Scene.ChaosP4, 1, 18), "卡奧斯移至西北");
            timeline.At(5.02, () => Scene.ExdeathP4.PlayTimeline(0x11D1), "艾克斯迪司登場");
            timeline.At(5.02, () => Scene.ChaosP4.PlayTimeline(0x1E43), "卡奧斯登場");
            timeline.At(8.15, Recenter, "凱夫卡回場中");
            Combined(0, 9.59);
            GrandCross(0, 9.97, 18.93, 20.35);
            StoreChaos(0, 15.08);
            Combined(1, 24.54);
            GrandCross(1, 24.95, 33.91, 35.30);
            StoreChaos(1, 30.02);
            Combined(2, 39.70);
            GrandCross(2, 39.91, 50.29, 50.29);
            timeline.At(42.08, () => Scene.ChaosP4.PlayTimeline(0x1E39), "卡奧斯退場");

            timeline.At(47.85, () => CastNorth(Actions.真假魔法_隐身), "凱夫卡切換形態");
            timeline.At(51.64, () => Scene.KefkaP4.SetModelState(4), "凱夫卡形態 4");
            timeline.At(51.95, () => Scene.ExdeathP4.PlayTimeline(0x1E39), "艾克斯迪司退場");
            timeline.At(53.91, () => MoveToEdge(Scene.ExdeathP4, _potDir8, 20), "艾克斯迪司移至無之氾濫位置");
            timeline.At(54, () => Scene.ExdeathP4.PlayTimeline(0x11D1), "艾克斯迪司在場邊重新出現");
            timeline.At(55.95, () => Scene.ExdeathP4.SetStatus(_exReal[3] ? Statuses.真艾 : Statuses.假艾), "無之氾濫真假");
            timeline.At(56.05, () => _magic.无之泛滥(Scene.ExdeathP4, _potDir8, _exReal[3], _purpleLeft, ResolveHalf), "無之氾濫");
            timeline.At(61.68, () => Scene.ExdeathP4.RemoveStatus(Statuses.真假特效), "無之氾濫特效結束");
            timeline.At(64.18, () => Scene.ExdeathP4.PlayTimeline(0x1E39), "艾克斯迪司退場");
            timeline.At(64.70, () => Scene.KefkaP4.Execute(Actions.真假魔法_现身), "凱夫卡恢復形態");
            timeline.At(65.26, ResolveFields, "清除生死狀態，鎖定亞拉戈領域");
            timeline.At(65.50, () => Scene.KefkaP4.SetModelState(0), "凱夫卡形態復原");

            timeline.At(66.79, () => Scene.KefkaP4.Cast(Actions.魔法储存), "魔法儲存");
            ResolveCross(0, 70, 79);
            timeline.At(72.93, () =>
            {
                Scene.KefkaP4.SetStatus(Statuses.储存暴雷);
                BoltIcon(3);
            }, "儲存暴雷");
            timeline.At(73, () =>
            {
                CastNorth(Actions.劈啪啪暴雷_本体);
                _magic.雷(_outerBoltDirN4[3], _boltReal[3]);
            }, "劈啪啪暴雷");
            timeline.At(83.18, () => Scene.KefkaP4.Cast(Actions.扑腾腾究极), "第一次撲騰騰究極");
            timeline.At(85.88, () => _magic.水火(true, FirstChaos == Chaos.Steel), "混沌之炎鎖定腳下");
            timeline.At(90.92, () =>
            {
                Scene.KefkaP4.SetStatus(Statuses.储存冰封);
                IceIcon(3);
            }, "儲存冰封");
            timeline.At(91, () =>
            {
                CastNorth(Actions.扩大大冰封_本体);
                _magic.冰(_iceDir8[3] == 1, _iceReal[3]);
            }, "擴大大冰封");
            ResolveCross(1, 95, 103);
            timeline.At(96.75, () => Scene.KefkaP4.RemoveStatus(Statuses.魔法储存), "儲存結束，保留冰封和暴雷");
            timeline.At(102.31, () => ShowIcons(4), "魔法放出頭標");
            timeline.At(102.42, () => CastNorth(Actions.魔法放出), "魔法放出");
            timeline.At(108.70, () => _magic.水火(false, SecondChaos == Chaos.Donut), "混沌之水鎖定腳下");
            timeline.At(109.45, () =>
            {
                _magic.雷(_outerBoltDirN4[4], _boltReal[3] == _boltReal[4]);
                _magic.冰(_iceDir8[4] == 1, _iceReal[3] == _iceReal[4]);
            }, "按儲存與放出的兩次真假結算冰雷");
            timeline.At(110.20, () =>
            {
                Scene.KefkaP4.RemoveStatus(Statuses.储存冰封);
                Scene.KefkaP4.RemoveStatus(Statuses.储存暴雷);
            }, "消耗冰封和暴雷");
            timeline.At(120.77, Recenter, "凱夫卡回場中");
            timeline.At(122.21, () => Scene.KefkaP4.Cast(Actions.扑腾腾究极).OnHit(Finish), "第二次撲騰騰究極");

            foreach (var time in new[] { 7.99, 16.04, 19.07, 22.10, 30.15, 33.20, 36.21, 39.24, 47.31,
                66.69, 72.75, 80.82, 88.88, 96.93, 99.97, 110.00, 113.04, 116.08, 119.12 })
                timeline.At(time, AutoAttack, "凱夫卡普攻");
            return timeline;

            void Combined(int round, double cast)
            {
                timeline.At(cast - 0.1, () => ShowIcons(round), "玄乎乎魔法頭標");
                timeline.At(cast, () =>
                {
                    CastNorth(Actions.玄乎乎魔法);
                    _magic.雷(_outerBoltDirN4[round], _boltReal[round]);
                    _magic.冰(_iceDir8[round] == 1, _iceReal[round]);
                }, $"第 {round + 1} 次玄乎乎魔法");
            }

            void GrandCross(int wave, double cast, double apply, double clear)
            {
                timeline.At(cast - 0.08, () => Scene.ExdeathP4.SetStatus(_exReal[wave] ? Statuses.真艾 : Statuses.假艾), "大十字真假");
                timeline.At(cast, () => Scene.ExdeathP4.Cast(Actions.大十字), $"第 {wave + 1} 次大十字");
                timeline.At(apply, () => ApplyCross(wave), $"第 {wave + 1} 次大十字附加狀態");
                timeline.At(clear, () => Scene.ExdeathP4.RemoveStatus(Statuses.真假特效), "大十字特效結束");
            }

            void StoreChaos(int wave, double cast)
            {
                var fire = (wave == 0) == _fireFirst;
                var real = fire ? FirstChaos == Chaos.Steel : SecondChaos == Chaos.Donut;
                timeline.At(cast - 0.1, () => Scene.ChaosP4.SetStatus(real ? Statuses.真卡 : Statuses.假卡), "卡奧斯真假");
                timeline.At(cast, () =>
                {
                    Scene.ChaosP4.Cast(fire ? Actions.烈焰_读条 : Actions.海啸_读条);
                    Scene.NextDummy(Scene.Center).Cast(fire ? Actions.烈焰_伤害 : Actions.海啸_伤害);
                }, fire ? "烈焰" : "海嘯");
                timeline.At(cast + 9.8, () => Scene.ChaosP4.RemoveStatus(Statuses.真假特效), "卡奧斯特效結束");
                var status = fire ? Statuses.混沌之炎_P4 : Statuses.混沌之水_P4;
                var seconds = fire ? (wave == 0 ? 60 : 45) : (wave == 0 ? 84 : 69);
                timeline.At((fire ? 85.8 : 108.62) - seconds, () =>
                {
                    foreach (var actor in Scene.Party)
                        actor.SetStatus(status.Duration(seconds));
                }, "全員儲存" + (fire ? "混沌之炎" : "混沌之水"));
            }

            void ResolveCross(int round, double spread, double gaze)
            {
                timeline.At(0, () => CheckBombs(round, spread), $"第 {round + 1} 輪加速度炸彈判定");
                foreach (var slot in _elements[round])
                    timeline.At(spread, () => ResolveElement(round, slot), $"第 {round + 1} 輪雷水");
                foreach (var slot in _eyes[round])
                    timeline.At(gaze, () => _magic.死亡尖叫(round, slot, !_faceEyes[round]), $"第 {round + 1} 輪死亡尖叫");
            }
        }

        private static void MoveToEdge(SimActor actor, int dir8, float radius)
        {
            var position = Scene.Center + PolarDir8(radius, dir8);
            actor.ActorSetPos(new Vector3(position, 0), (float)(dir8 + 4).DirToRad(8));
        }

        private void IceIcon(int round)
            => Scene.KefkaP4.ActorControl(ActorControlCategory.TargetIcon, _iceReal[round] ? 0x2A4u : 0x2A3u, Scene.KefkaP4.Id);

        private void BoltIcon(int round)
            => Scene.KefkaP4.ActorControl(ActorControlCategory.TargetIcon, _boltReal[round] ? 0x2A6u : 0x2A5u, Scene.KefkaP4.Id);

        private void ShowIcons(int round)
        {
            IceIcon(round);
            BoltIcon(round);
        }

        private void CastNorth(ActionDef action)
        {
            Scene.KefkaP4.ActorMove(Scene.KefkaP4.Pos3D, πf, 0);
            Scene.KefkaP4.Cast(action, heading: πf);
        }

        private void Recenter() => Scene.KefkaP4.ExecuteAt(Actions.真假魔法_归中, new Vector3(Scene.Center, 0), Scene.KefkaP4.Heading);

        private void AutoAttack() => Scene.KefkaP4.Execute(Actions.AutoAttack_通用, Scene.KefkaP4.GetPartyEnmityOrder()[0]);

        private void Finish(ActionResult hit)
        {
            Scene.KefkaP4.SetTargetable(false);
            Complete();
        }
    }
}
