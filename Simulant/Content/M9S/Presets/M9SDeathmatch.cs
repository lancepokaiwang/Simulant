using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Entity;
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
    /// <summary>繁中服分支：不死者死鬥。四人一塔接上蝙蝠連線，跟著蝙蝠繞場，同時躲血腥抓撓。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class M9SDeathmatch : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.UndeadDeathmatch;
        public override string Name => "11 不死者死鬥、血腥抓撓";
        public override string Description => "兩座塔各四個人踩，MT 組北或西、ST 組南或東，踩完和塔上的蝙蝠連線，離蝙蝠超過 10 公尺會爆炸。" +
            "蝙蝠繞半圈到對面，這段時間首領連續五下血腥抓撓，每下的扇形轉 22.5 度，要在空隙間換位並跟上蝙蝠。\n" +
            "最後兩隻蝙蝠一隻放圓形、一隻放月環：自己的蝙蝠放圓形就站中央偏自己這一側，放月環就貼到蝙蝠身上。整套做兩次。\n\n" +
            "蝙蝠每次繞的方向、哪一隻放圓形是隨機的。蝙蝠的速度由紀錄中的隊員位置反推。踩完塔後每隻蝙蝠連最近的四個人，站錯塔的人會連到對面的蝙蝠而立刻爆炸。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(BatSide), "第一次兩隻蝙蝠從哪裡開始", "北與南", "西與東"),
            Branch(nameof(BatTurn1), "第一次蝙蝠繞的方向", "順時針", "逆時針"),
            ScratchOption(nameof(ScratchStart1), "第一次血腥抓撓"),
            Branch(nameof(Donut1), "第一次哪一隻放月環", "MT 組跟的那一隻", "ST 組跟的那一隻"),
            Branch(nameof(BatTurn2), "第二次蝙蝠繞的方向", "順時針", "逆時針"),
            ScratchOption(nameof(ScratchStart2), "第二次血腥抓撓"),
            Branch(nameof(Donut2), "第二次哪一隻放月環", "MT 組跟的那一隻", "ST 組跟的那一隻")
        };

        [SimOption] public int BatSide { get; set; }
        [SimOption] public int BatTurn1 { get; set; }
        [SimOption] public int ScratchStart1 { get; set; }
        [SimOption] public int Donut1 { get; set; }
        [SimOption] public int BatTurn2 { get; set; }
        [SimOption] public int ScratchStart2 { get; set; }
        [SimOption] public int Donut2 { get; set; }

        protected override bool NeedsBats => true;

        private const uint NearTether = 353, FarTether = 354;
        private const ushort BatLookStatus = 2056, CircleLook = 0x426, DonutLook = 0x427;
        private const double BurstInterval = 3;

        // MT 組的塔：0 是北，270 是西；ST 組在對面。
        private int _firstBearing;
        private readonly int[] _direction = new int[2];
        private readonly bool[] _shifted = new bool[2];
        // 每次由哪一組的蝙蝠放月環。
        private readonly int[] _donutGroup = new int[2];
        private readonly double[][][] _paths = new double[2][][];
        // 每個人連到哪一隻蝙蝠，沒有連線時是 -1。
        private readonly int[] _batOf = new int[8];
        private readonly double[] _nextBurst = new double[8];
        private readonly bool[] _stretched = new bool[8];

        protected override void PrepareExercise()
        {
            _firstBearing = Fix(BatSide, Random.Next(2) == 0) ? 0 : 270;
            for (var set = 0; set < 2; set++)
            {
                _direction[set] = Fix(set == 0 ? BatTurn1 : BatTurn2, Random.Next(2) == 0) ? 1 : -1;
                _shifted[set] = Fix(set == 0 ? ScratchStart1 : ScratchStart2, Random.Next(2) == 0);
                _donutGroup[set] = Fix(set == 0 ? Donut1 : Donut2, Random.Next(2));
                _paths[set] = Enumerable.Range(0, 2).Select(group => DeathmatchData.Solve(StartBearing(set, group), _direction[set], _shifted[set])).ToArray();
            }
            for (var slot = 0; slot < 8; slot++)
                _batOf[slot] = -1;
        }

        /// <summary>跟著哪一隻蝙蝠走：連線之後跟連到的那一隻。</summary>
        private int GroupOf(int slot) => _batOf[slot] >= 0 ? _batOf[slot] : slot % 2;

        private double StartBearing(int set, int group) => (_firstBearing + (set + group) * 180) % 360;

        /// <summary>蝙蝠這一刻的位置，time 是這一段的秒數。</summary>
        private Vector2 BatPosition(int group, double time)
        {
            var set = time < T(M9SSchedule.Scratch[1]) ? 0 : 1;
            return DeathmatchData.BatPosition(StartBearing(set, group), _direction[set], time - T(M9SSchedule.Scratch[set]));
        }

        protected override void Build(SimTimeline timeline)
        {
            AddTowers(timeline);
            for (var i = 0; i < 2; i++)
            {
                var set = i;
                var cast = T(M9SSchedule.Scratch[set]);
                AddScratch(timeline, cast, _shifted[set], (slot, index) => CellData.At(_paths[set][GroupOf(slot)][index], DeathmatchData.StandDistance));
                timeline.At(cast + DeathmatchData.BatDepart, () => Poll(0.2, () => FlyBats(cast), "蝙蝠繞場"), "蝙蝠出發");
                AddBurst(timeline, set);
            }
        }

        private void AddTowers(SimTimeline timeline)
        {
            var cast = T(M9SSchedule.Deathmatch);
            var hit = T(M9SSchedule.DeathmatchHit);
            var tower = Define(45985, ActionArea.Circle(DeathmatchData.TowerRadius));
            var casters = new SimActor[2];
            timeline.At(cast, () =>
            {
                BossCast(Plain(45984));
                for (var group = 0; group < 2; group++)
                {
                    casters[group] = Helper(BatPosition(group, cast));
                    casters[group].BeginCast(tower);
                }
                MoveAll(slot => Spot(CellData.At(StartBearing(0, slot % 2), 9), 1), (cast + 1.5, hit - 0.8), T(M9SSchedule.Scratch[0]) + 1);
            }, "不死者死鬥讀條");
            timeline.At(hit, () => Scene.Run(new[] { 0, 1 }.Select(group => new AreaCheck("不死者死鬥的塔", tower, BatPosition(group, cast))
            {
                MinPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => casters[group].Execute(tower, result: result),
                Succeeded = result =>
                {
                    var absent = AliveSlots.Where(slot => slot % 2 == group).Except(Slots(result)).ToArray();
                    if (absent.Length > 0)
                        Report(MechanicError.Fixed("不死者死鬥的塔", AliveSlots.Where(slot => slot % 2 == group).ToArray(), Slots(result), "有人沒踩自己那一組的塔")
                            .WithAttribution(absent), result);
                },
                Failed = result =>
                {
                    // 整座塔沒人踩的紀錄沒有看過，用全體傷害〔推論〕。
                    Report(MechanicError.Fixed("不死者死鬥的塔", Array.Empty<int>(), Array.Empty<int>(), "塔沒有人踩"), result);
                    Raidwide(45986);
                }
            }).ToArray()), "不死者死鬥的塔判定");
            timeline.At(hit + DeathmatchData.TetherAt, () =>
            {
                // 每隻蝙蝠連最近的四個人；人數不平均時不會全滅，多出來的人連到對面的蝙蝠〔攻略：Consolegameswiki、Eorzean Tavern〕。
                DeathmatchData.AssignBats(Enumerable.Range(0, 8).Select(slot => IsAlive(slot) ? Scene.Party[slot].JudgementPosition : (Vector2?)null).ToArray(),
                    new[] { BatPosition(0, Now), BatPosition(1, Now) }).CopyTo(_batOf, 0);
                for (var group = 0; group < 2; group++)
                {
                    LandBat(group, BatPosition(group, Now), Facing(group, Now));
                    // 一出現就有繞圈的狀態，參數 75，三場相同〔FF Logs〕。
                    Bats[group].SetStatus(BatOrbitStatus, 0, 75, Bats[group]);
                }
                foreach (var slot in AliveSlots.Where(slot => _batOf[slot] >= 0))
                    Scene.Party[slot].DynamicTetherTo(Bats[_batOf[slot]], NearTether, FarTether, DeathmatchData.TetherLimit);
                Poll(0.1, CheckTethers, "蝙蝠連線距離");
            }, "蝙蝠出現並連線");
        }

        /// <summary>面向行進方向。</summary>
        private double Facing(int group, double time)
        {
            var set = time < T(M9SSchedule.Scratch[1]) ? 0 : 1;
            return M9SArena.HeadingOf(BatPosition(group, time)) - _direction[set] * Math.PI / 2;
        }

        private bool FlyBats(double cast)
        {
            var end = cast + DeathmatchData.BatDepart + DeathmatchData.BatTravel;
            if (Now >= end + 0.2)
                return false;
            for (var group = 0; group < 2; group++)
                Bats[group].FollowNetworkTo(BatPosition(group, Math.Min(end, Now + 0.3)), 32);
            return true;
        }

        /// <summary>
        /// 離自己的蝙蝠太遠就爆炸。紀錄中超過之後一秒多才拉回來也只炸一次；回到範圍內再跑遠會再炸，
        /// 一直不回來時每 3 秒炸一次〔推論〕。炸過又被打到的人沒有陣亡〔FF Logs〕。
        /// </summary>
        private bool CheckTethers()
        {
            if (Now >= T(M9SSchedule.BatBurst[1]))
                return false;
            foreach (var slot in AliveSlots.Where(slot => _batOf[slot] >= 0).ToArray())
            {
                var before = _stretched[slot];
                _stretched[slot] = Vector2.Distance(Scene.Party[slot].JudgementPosition, BatPosition(_batOf[slot], Now)) > DeathmatchData.TetherLimit;
                if (!_stretched[slot] || before && Now < _nextBurst[slot])
                    continue;
                _nextBurst[slot] = Now + BurstInterval;
                Helper(Scene.Party[slot].Pos).Execute(Plain(45987), Scene.Party[slot], hits: new[] { Scene.Party[slot] });
                Punish(MechanicError.Rule("蝙蝠連線", new[] { slot }, "離自己的蝙蝠超過 10 公尺").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.RepeatableDamageDown);
            }
            return true;
        }

        private void AddBurst(SimTimeline timeline, int set)
        {
            var burst = T(M9SSchedule.BatBurst[set]);
            var last = T(M9SSchedule.Scratch[set]) + DeathmatchData.HitAt(DeathmatchData.Scratches - 1);
            var actions = Enumerable.Range(0, 2).Select(group => _donutGroup[set] == group
                ? Define(set == 0 ? 45993u : 45995u, ActionArea.Donut(DeathmatchData.DonutInner, DeathmatchData.DonutOuter))
                : Define(set == 0 ? 45992u : 45994u, ActionArea.Circle(DeathmatchData.CircleRadius))).ToArray();

            // 爆炸前約 5 秒，蝙蝠的外觀會先變成圓形或月環的樣子〔FF Logs、BossMod〕。
            timeline.At(burst - 5.08, () =>
            {
                for (var group = 0; group < 2; group++)
                    Bats[group].SetStatus(BatLookStatus, 4, _donutGroup[set] == group ? DonutLook : CircleLook, Bats[group]);
            }, "蝙蝠顯示爆炸的形狀");
            timeline.At(last + 0.12, () => MoveAll(slot => Spot(DeathmatchData.BurstSpot(StartBearing(set, GroupOf(slot)) + 180, _donutGroup[set] == GroupOf(slot)), 0.4f),
                burst - 0.5, set == 0 ? T(M9SSchedule.Scratch[1]) + 0.95 : burst + 0.2, urgent: true), "躲蝙蝠爆炸");
            timeline.At(burst - 0.98, () =>
            {
                for (var group = 0; group < 2; group++)
                {
                    Teleport(Bats[group], BatPosition(group, Now), Facing(group, Now));
                    Bats[group].BeginCast(actions[group]);
                }
            }, "蝙蝠讀條");
            timeline.At(burst, () =>
            {
                Scene.Run(new[] { 0, 1 }.Select(group => Dodge(_donutGroup[set] == group ? "蝙蝠月環" : "蝙蝠圓形", actions[group],
                    BatPosition(group, burst - 0.98), 0, Bats[group],
                    // 紀錄中兩個人被炸到都沒有陣亡，其中一人身上還有傷害降低；首領增加一層滿足〔FF Logs〕。
                    HitPenalty.RepeatableDamageDown, result => AddSatiety(result.Participants.Count))).ToArray());
                if (set == 1)
                    for (var slot = 0; slot < 8; slot++)
                        if (_batOf[slot] >= 0 && Scene.Party[slot].IsActive)
                            Scene.Party[slot].CancelTether();
            }, "蝙蝠爆炸");
            if (set == 1)
                timeline.At(burst + 0.9, () =>
                {
                    for (var group = 0; group < 2; group++)
                        RenewBat(group);
                }, "收走蝙蝠");
        }
    }
}
