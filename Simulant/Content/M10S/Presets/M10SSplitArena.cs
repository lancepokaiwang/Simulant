using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：場地分割。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class M10SSplitArena : M10SPreset
    {
        internal override M10SSection Section => M10SSection.SplitArena;
        public override string Name => "7 場地分割";
        public override string Description => "火紅從北側衝過中央，火帶把場地分成兩半，MT 組在西、ST 組在東。\n\n" +
            "空中旋火：每人往場邊的角落放火圈，坦克與遠程在北、補師與近戰在南。\n" +
            "旋水：深藍在哪一半，那一半就是近組。雙重鑽進兩道扇形之間的縫，反向時遠組的坦克與近戰對齊中線、其他人不動。\n" +
            "旋水掃過火會爆出 9 公尺的蒸氣，先到各自半場中間。\n" +
            "異常旋繞巨火：每半場北邊坦克配遠程、南邊補師配近戰，剛好兩人。\n" +
            "乘浪從東或西來：深藍衝中間就站北邊，否則站中間，開防擊退不被推；接著各半場四人分攤。MT 的防擊退要留給最後的深海衝擊，這次讓浪推再走回去。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(BlueSide), "旋水時深藍在哪一邊", "東邊", "西邊"),
            Branch(nameof(Spin), "旋水", "雙重", "反向"),
            WaveOption(nameof(Wave), true),
            LaneOption(nameof(Lane), 2)
        };

        [SimOption] public int BlueSide { get; set; }
        [SimOption] public int Spin { get; set; }
        [SimOption] public int Wave { get; set; }
        [SimOption] public int Lane { get; set; }

        private bool _blueEast;
        private readonly List<Vector2> _puddles = new List<Vector2>();
        private Vector2[] _bandHits = Array.Empty<Vector2>();
        private int[] _pairTargets = Array.Empty<int>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _blueEast = Fix(BlueSide, Random.Next(2) == 0); // 〔FF Logs〕東西各兩場
            _puddles.Clear();
            Rolled.DoubleDip[2] = Fix(Spin, Rolled.DoubleDip[2]);
            FixWave(2, Wave, Lane);
        }

        // 每個隊伍位置在自己半場的順位：0 坦克、1 補師、2 近戰、3 遠程。
        private static int Rank(int slot) => slot / 2;
        private static bool East(int slot) => slot % 2 == 1;
        private static bool North(int slot) => Rank(slot) == 0 || Rank(slot) == 3;
        private static Vector2 Half(int slot, Vector2 west) => GraveData.Mirror(west, East(slot));
        private bool Far(int slot) => East(slot) != _blueEast;
        private Vector2 BluePosition => GraveData.Mirror(GraveData.BlueEast, !_blueEast);

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            timeline.At(T(404.2), () => GatherBosses(T(404.2), T(410.5)), "合拉兩隻");
            timeline.At(T(M10SSchedule.BrotherlyLove[3]), BrotherlyLove, "兄弟同心");
            AddBand(timeline);
            AddCorners(timeline);
            AddSpinAndPairs(timeline);
            AddLastWave(timeline);
            AddDiversDare(timeline, 5, red: true, blue: true);
        }

        private void AddBand(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.FlameFloater2), hit = T(416.9);
            timeline.At(T(409.4), () => JumpOntoBoard(Red, 46456, new Vector2(100, 80), 0), "火紅跳到北側");
            timeline.At(cast, () =>
            {
                BossCast(46548);
                MoveAll(slot => Spot(Half(slot, new Vector2(89, North(slot) ? 95 : 105)), 1), (cast + 1.5, hit - 1.2), hit + 0.2);
            }, "浪頂熾火讀條");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                var action = Define(46527, ActionArea.Rectangle(60, 8));
                var origin = new Vector2(100, 80);
                var struck = AliveSlots.Where(slot => Math.Abs(Scene.Party[slot].JudgementPosition.X - 100) <= GraveData.BandHalfWidth).ToArray();
                Red.ExecuteUntargeted(action, 0, hits: struck.Select(slot => Scene.Party[slot]).ToArray());
                if (struck.Length > 0) // 〔FF Logs〕打到人給傷害降低 30 秒
                    Punish(MechanicError.Fixed("浪頂熾火", Array.Empty<int>(), struck).WithAttribution(struck), struck, HitPenalty.DamageDown);
                AddFire("浪頂熾火", 0x1EBF30, origin, 0, 1.5, position => Math.Abs(position.X - 100) <= GraveData.BandHalfWidth);
            }, "浪頂熾火把場地切成兩半");
            timeline.At(hit + 0.05, () => Slide(Red, Scene.Center, 0.6, 0), "火紅衝到中央");
            timeline.At(T(419.9), () => Gesture(Red, 46460), "火紅收起滑板");
            // 之後釘在場中，只轉向：一仇離 20 公尺以上也不追，火帶消失才會走〔FF Logs：四場〕。
            timeline.At(T(418.2), () => Red.FollowTopEnmity = EnmityFollowMode.FacingOnly, "火紅在場中面向坦克");
        }

        private void AddCorners(SimTimeline timeline)
        {
            double hit = T(M10SSchedule.InfernoHit[3]);
            timeline.At(T(417.4), () => MoveAll(slot => Spot(Half(slot, GraveData.CornerFire[Rank(slot)]), 0.2f), (T(420.5), hit - 1.5), hit + 0.1), "往場邊角落散開");
            AddInfernoOn(timeline, T(M10SSchedule.Inferno[3]), hit, () => AliveSlots.ToArray(), _puddles);
            timeline.At(T(423.6), () => JumpOntoBoard(Blue, 46457, BluePosition, _blueEast ? -Math.PI / 2 : Math.PI / 2), "深藍跳到半場中間");
        }

        private void AddSpinAndPairs(SimTimeline timeline)
        {
            double inferno = T(M10SSchedule.InfernoHit[3]), spin = T(M10SSchedule.SpinHit[2]);
            Vector2 Side(int slot, Vector2 position) => GraveData.Mirror(position, !_blueEast);
            timeline.At(inferno + 0.15, () => MoveAll(slot => Spot(Side(slot, GraveData.Spin(Far(slot), Rank(slot))), 0.08f), (inferno + 1.8, spin - 1.3), spin + 0.1, urgent: true), "旋水站位");
            var headings = new double[0];
            AddSpin(timeline, 2, () => AliveSlots.ToArray(), twice =>
            {
                headings = AliveSlots.Select(slot => Heading(BluePosition, Scene.Party[slot].JudgementPosition)).ToArray();
                _bandHits = GraveData.BandHits(BluePosition, headings).ToArray();
                MoveAll(slot => Spot(Side(slot, GraveData.SpinDodge(Far(slot), Rank(slot), twice)), 0.08f), (spin + 0.8, spin + 1.8), spin + 2.7, urgent: true);
            });
            // 旋水掃過火：第一下打到所有火圈與火帶，第二下再打到火帶。
            AddSteam(timeline, spin + 1.6, () => _puddles.Concat(_bandHits).ToArray());
            AddSteam(timeline, spin + 4.2, () =>
            {
                var twice = Rolled.DoubleDip[2];
                return GraveData.BandHits(BluePosition, twice ? headings : headings.SelectMany(value => new[] { value - Math.PI / 8, value + Math.PI / 8 })).ToArray();
            });
            timeline.At(spin + 2.75, () => MoveAll(slot => Spot(Half(slot, GraveData.AfterSpin(North(slot))), 0.15f), (spin + 3.3, spin + 4), spin + 4.65, urgent: true), "躲蒸氣爆發");

            double cast = T(M10SSchedule.FreakyPyrotation), hit = T(M10SSchedule.FreakyPyrotationHit);
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                BossCast(46486);
                // 每一組兩人裡隨機點一人。
                _pairTargets = AliveSlots.GroupBy(slot => (East(slot), North(slot))).Select(pair => pair.OrderBy(_ => Random.Next()).First()).ToArray();
                foreach (var slot in _pairTargets)
                    Icon(slot, 659);
            }, "異常旋繞巨火讀條");
            timeline.At(spin + 4.7, () => MoveAll(slot => Spot(Half(slot, GraveData.Pair(North(slot))), 0.2f), (spin + 5.8, hit - 0.8), hit + 0.1, urgent: true), "兩人一組");
            timeline.At(hit, () =>
            {
                var action = Define(46487, ActionArea.Circle(6));
                foreach (var target in _pairTargets.Where(IsAlive))
                {
                    var center = Scene.Party[target].JudgementPosition;
                    var slot = target;
                    Scene.Run(new AreaCheck("異常旋繞巨火", action, slot)
                    {
                        MinPlayers = 2,
                        MaxPlayers = 2,
                        FailureSeverity = MechanicFailureSeverity.Warning,
                        Visual = result => Helper(center).Execute(action, Scene.Party[slot], result: result),
                        // 人數不對的後果查不到；人數不足陣亡、太多給傷害降低是〔推論〕。
                        Failed = result => Punish(MechanicError.Targeted("異常旋繞巨火", new[] { slot }, Slots(result), slot).WithAttribution(Slots(result)),
                            Slots(result), Slots(result).Length < 2 ? HitPenalty.Death : HitPenalty.DamageDown, result)
                    });
                    AddFire("異常旋繞巨火", 0x1EBF32, center, 0, 2.1, position => Vector2.Distance(position, center) <= 6);
                    _puddles.Add(center);
                }
            }, "異常旋繞巨火判定");
        }

        private static double Heading(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);

        private void AddLastWave(SimTimeline timeline)
        {
            var wave = Rolled.Waves[2];
            var lane = Rolled.Lanes[2];
            // 只有最後要接深海衝擊的坦克不開防擊退：西半場往東推時靠場邊站，東半場相反。
            int Saver() => IsAlive(0) || !IsAlive(1) ? 0 : 1;
            bool Braced(int slot) => slot != Saver();
            Vector2 Settle(int slot) => Half(slot, GraveData.WaveStand(lane));
            Vector2 Stand(int slot) => Braced(slot) ? Settle(slot) : Half(slot, GraveData.WaveStart(lane, pushEast: (wave == WaveDirection.East) != East(slot)));
            double pairs = T(M10SSchedule.FreakyPyrotationHit), hit = T(M10SSchedule.WaveHit[2]), splash = T(M10SSchedule.SplashOrSlab[3]);
            AddWave(timeline, 2, 3, stand: Stand, braced: Braced, settle: Settle);
            timeline.At(pairs + 0.15, () => MoveAll(slot => Spot(Half(slot, GraveData.AfterWave), 0.3f), (pairs + 1.2, pairs + 3.3), T(442.5), urgent: true), "離開火圈");
            timeline.At(T(442.6), () =>
            {
                foreach (var slot in AliveSlots.ToArray())
                    Move(slot, Spot(Stand(slot), 0.15f), (T(444), hit - 1.1), Braced(slot) ? splash + 0.1 : hit + 0.05);
            }, "乘浪站位");
            AddSteam(timeline, T(448.4), () => _puddles.Concat(new[] { Scene.Center, new Vector2(100, 100 + lane) }).ToArray());
            timeline.At(splash + 0.1, () => MoveAll(slot => Spot(Half(slot, GraveData.AfterWave), 0.15f), (splash + 0.9, splash + 1.65), T(M10SSchedule.DiversDareHit[5]) + 0.3, urgent: true), "躲蒸氣爆發");
            timeline.At(T(454.8), () =>
            {
                Red.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                GatherBosses(T(454.8), T(456.9));
            }, "火帶消失，合拉兩隻");
        }
    }
}
