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
    /// <summary>繁中服分支：乙太流失的扇形、兩人一組的分散與十字，接硬核與第二次粉碎脈衝。</summary>
    [PhaseSelectionOrder(5)]
    internal sealed class M9SAetherDrain : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.AetherDrain;
        public override string Name => "5 乙太流失、硬核、粉碎脈衝";
        public override string Description => "成對的扇形每 2 秒轉 45 度，共四組。同時每 2 秒點名一位坦克或補師加一位輸出，5 秒後在各自位置放半徑 6 公尺的範圍並留下十字。" +
            "八個人各站一個扇形交界：北邊 MT 左 ST 右，西邊 D3 上 H1 下，東邊 D4 上 H2 下，南邊 D1 左 D2 右。扇形來時往旁邊挪一點，被點名的人貼著場邊放。" +
            "放完後全員回首領腳下集合，沒有人放歪的話場中不會被十字打到。再接硬核與粉碎脈衝。\n\n" +
            "扇形的起點與旋轉方向、點名的分組是隨機的（推論，紀錄只有一次實例）。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new CheckBoxOption(nameof(Large), "大範圍硬核", false, "首領的滿足到 8 層以上時，硬核的半徑從 6 公尺變成 15 公尺。只影響單項練習。"),
            Branch(nameof(FanStart), "第一組扇形的方向", "南與北", "東南與西北", "東與西", "東北與西南"),
            Branch(nameof(FanTurn), "扇形旋轉的方向", "順時針", "逆時針"),
            Branch(nameof(MyGroup), "我的分散是第幾組", "第 1 組", "第 2 組", "第 3 組", "第 4 組"),
            Branch(nameof(CrossShape), "十字的方向（全部一樣）", "正十字", "斜十字")
        };

        [SimOption] public int FanStart { get; set; }
        [SimOption] public int FanTurn { get; set; }
        [SimOption] public int MyGroup { get; set; }
        [SimOption] public int CrossShape { get; set; }
        [SimOption] public bool Large { get; set; }
        internal override M9SArenaShape StartShape => M9SArenaShape.Circle;
        internal override int StartSatiety => Large ? M9SSchedule.LargeSatiety : M9SSchedule.MassSlaughterSatiety;

        private int _startEighth;
        private bool _clockwise;
        private int[] _order;
        private double[] _crossHeadings;
        private readonly (Vector2 Center, double Heading)?[] _crosses = new (Vector2, double)?[8];

        protected override void PrepareExercise()
        {
            _startEighth = Fix(FanStart, Random.Next(4));
            _clockwise = Fix(FanTurn, Random.Next(2) == 0);
            // 每組一位坦克或補師、一位輸出〔攻略：MMW〕。
            var order = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            var supports = order.Where(slot => slot < 4).ToArray();
            var damage = order.Where(slot => slot > 3).ToArray();
            _order = Enumerable.Range(0, 8).Select(index => index % 2 == 0 ? supports[index / 2] : damage[index / 2]).ToArray();
            _crossHeadings = _order.Select(_ => Fix(CrossShape, Random.Next(2)) * Math.PI / 4).ToArray();
            Trade(MyGroup, _order, (MyGroup - 1) * 2 + Self / 4, Self);
        }

        private int GroupOf(int slot) => Array.IndexOf(_order, slot) / 2;
        private double Fan(int step) => AetherDrainData.FanHeading(step, _startEighth, _clockwise);

        protected override void Build(SimTimeline timeline)
        {
            var zero = T(M9SSchedule.AetherDrain);
            timeline.At(zero, () =>
            {
                BossCast(Plain(45967));
                MoveAll(slot => Spot(AetherDrainData.StandPosition(slot, null, false)), (zero + 3, zero + 7), zero + AetherDrainData.FanHit[0] - 3);
            }, "乙太流失讀條");
            // 讀條後三次的首領動作〔FF Logs〕。
            foreach (var pose in new[] { 193.17, 195.18, 197.18 })
                timeline.At(T(pose), () => Gesture(Boss, 45968), "乙太流失的動作");

            var fan = Define(45969, ActionArea.Cone(AetherDrainData.FanRadius, AetherDrainData.FanAngle));
            for (var i = 0; i < AetherDrainData.Steps; i++)
            {
                var step = i;
                var hit = zero + AetherDrainData.FanHit[step];
                foreach (var opposite in new[] { 0, Math.PI })
                    AddDodge(timeline, "乙太流失的扇形", fan, hit, AetherDrainData.FanCast, () => Center, () => Fan(step) + opposite);
                var moveAt = step == 0 ? hit - 2.8 : zero + AetherDrainData.FanHit[step - 1] + 0.15;
                timeline.At(moveAt, () => MoveAll(slot => Spot(AetherDrainData.StandPosition(slot, Fan(step), AetherDrainData.AtEdge(GroupOf(slot), step)), 0.2f), hit - 0.4,
                    // 最後一組扇形之後還有一組分散，要站到放完為止。
                    step == AetherDrainData.Steps - 1 ? zero + AetherDrainData.SpreadHit[step] + 0.8 : hit + 0.1, urgent: step > 0),
                    "依扇形微調位置");
                AddSpread(timeline, zero, step);
            }

            timeline.At(zero + AetherDrainData.FanHit[AetherDrainData.Steps - 1] + 0.2, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (GroupOf(slot) < AetherDrainData.Steps - 1)
                        Move(slot, Spot(Center), (Now + 1.5, zero + AetherDrainData.SpreadHit[3] + 0.8), zero + AetherDrainData.CrossHit[0]);
            }, "放完的人回場中集合");
            timeline.At(zero + AetherDrainData.SpreadHit[3] + 0.8, DodgeCrosses, "開始躲十字");
            AddHardcore(timeline, T(M9SSchedule.Hardcore2), T(M9SSchedule.Hardcore2Hit));
            AddPulse(timeline, T(M9SSchedule.Pulse2), PulseData.Few);
        }

        private void AddSpread(SimTimeline timeline, double zero, int step)
        {
            var spread = Define(45970, ActionArea.Circle(AetherDrainData.SpreadRadius));
            var cross = Define(45971, ActionArea.Cross(AetherDrainData.CrossLength, AetherDrainData.CrossWidth));
            for (var i = step * 2; i < step * 2 + 2; i++)
            {
                var index = i;
                var target = _order[index];
                SimActor caster = null;
                timeline.At(zero + AetherDrainData.SpreadMark[step], () =>
                {
                    if (!IsAlive(target))
                        return;
                    Icon(target, 652);
                    caster = Helper(Center);
                    caster.BeginCast(spread, Scene.Party[target]);
                }, "乙太流失點名");
                timeline.At(zero + AetherDrainData.SpreadHit[step], () =>
                {
                    if (caster == null || !IsAlive(target))
                        return;
                    _crosses[index] = (Scene.Snapshot().Get(target).Position, _crossHeadings[index]);
                    Scene.Run(Spread($"乙太流失（{Roles[target]}）", spread, target, caster, HitPenalty.DamageDown));
                }, "乙太流失分散");

                SimActor crossCaster = null;
                timeline.At(zero + AetherDrainData.SpreadHit[step] + AetherDrainData.CrossCastAfterSpread, () =>
                {
                    if (!(_crosses[index] is ValueTuple<Vector2, double> placed))
                        return;
                    crossCaster = Helper(placed.Item1, placed.Item2);
                    crossCaster.BeginCast(cross, heading: (float)placed.Item2);
                }, "十字讀條");
                timeline.At(zero + AetherDrainData.CrossHit[step], () =>
                {
                    if (crossCaster != null && _crosses[index] is ValueTuple<Vector2, double> placed)
                        Scene.Run(Dodge("乙太流失的十字", cross, placed.Item1, (float)placed.Item2, crossCaster));
                }, "十字判定");
            }
        }

        private void DodgeCrosses()
        {
            var zero = T(M9SSchedule.AetherDrain);
            var groups = Enumerable.Range(0, AetherDrainData.Steps).Select(step => _crosses.Skip(step * 2).Take(2)
                .Where(cross => cross.HasValue).Select(cross => cross.Value).ToArray()).ToArray();
            var path = AetherDrainData.SolveCrosses(Center, groups);
            if (path == null)
            {
                _host.LogWarning("乙太流失：找不到能躲過十字的位置，隊友留在原地。");
                return;
            }

            for (var i = 0; i < path.Length; i++)
            {
                var step = i;
                var hit = zero + AetherDrainData.CrossHit[step];
                if (step == 0)
                    MoveAll(_ => Spot(path[0]), (Now + 2, hit - 2), hit + 0.1);
                else
                    ScheduleAtOrNow(zero + AetherDrainData.CrossHit[step - 1] + 0.12,
                        () => MoveAll(_ => Spot(path[step]), hit - 0.05, hit + 0.1, urgent: true), "躲下一組十字");
            }
        }
    }
}
