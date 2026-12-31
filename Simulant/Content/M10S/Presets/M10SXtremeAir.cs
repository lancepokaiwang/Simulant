using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：第二次狂浪騰空，每輪各換一人解除火蛇與水蛇。</summary>
    [PhaseSelectionOrder(8)]
    internal sealed class M10SXtremeAir : M10SPreset
    {
        internal override M10SSection Section => M10SSection.XtremeAir;
        public override string Name => "8 狂浪騰空（二）換組解色";
        public override string Description => "全隊拿到極限火蛇或極限水蛇，再處理四次滑板標記，兩隻每次的內容相同。\n\n" +
            "被異色的攻擊打到會解除自己的蛇，1.5 秒後以自己為中心炸 15 公尺，所以每輪每邊只能換一人。\n" +
            "死刑那一輪雙坦互換；其他三輪依序是補師、近戰、遠程互換。沒輪到的人繼續吃同色，解完留在新的那組。\n" +
            "四次結束還沒解除的人陣亡是推論（狀態 51 秒到期）。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(SnakingTargets), "誰拿火蛇（其他人拿水蛇）", "離火紅最近的四人", "離火紅最遠的四人"),
            Branch(nameof(Contents), "四次的內容（兩隻相同）", InsaneAirData.SecondNames)
        };

        [SimOption] public int SnakingTargets { get; set; }
        [SimOption] public int Contents { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            // 選的是這一次的結果，不是和第一次比：單項練習沒有第一次可以對照。
            if (SnakingTargets > 0)
                Rolled.SnakingSwapped = Rolled.SnakingNearest != (SnakingTargets == 1);
            if (Contents > 0)
                Rolled.InsaneAir2 = InsaneAirData.Second[Contents - 1];
        }

        // 各輪在火紅與深藍那邊的人，依坦克、補師、遠程、近戰排。
        private readonly int[][] _redGroups = new int[4][], _blueGroups = new int[4][];
        private static readonly int[] Idle = { -1, -1, -1, -1 };

        private void PlanGroups()
        {
            int[] red = { FireTeam[0], FireTeam[1], FireTeam[3], FireTeam[2] }, blue = { WaterTeam[0], WaterTeam[1], WaterTeam[3], WaterTeam[2] };
            // 死刑輪換坦克（0），其餘依序換補師（1）、近戰（3）、遠程（2）〔攻略〕，四場〔FF Logs〕的解除順序相符。
            var others = new Queue<int>(new[] { 1, 3, 2 });
            for (var round = 0; round < 4; round++)
            {
                var swap = Rolled.InsaneAir2.Red[round] == BoardMechanic.Buster ? 0 : others.Dequeue();
                (red[swap], blue[swap]) = (blue[swap], red[swap]);
                _redGroups[round] = red.ToArray();
                _blueGroups[round] = blue.ToArray();
            }
        }

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            timeline.At(T(457.3), () => GatherBosses(T(457.3), T(460.5)), "合拉兩隻");
            timeline.At(T(460.7), () =>
            {
                Jump(Red, 46456, new Vector2(105, 100), 0, EnmityFollowMode.MoveAndFace);
                Jump(Blue, 46457, new Vector2(95, 100), 0, EnmityFollowMode.MoveAndFace);
                MoveAll(slot => Spot(new Vector2(slot % 2 == 0 ? 109 : 91, 97 + slot / 2 * 2), 0.5f), (T(462.5), T(464.5)), T(M10SSchedule.XtremeSnakingHit) + 0.6);
            }, "兩組各站一邊");
            timeline.At(T(M10SSchedule.BrotherlyLove[4]), BrotherlyLove, "兄弟同心");
            AddSnaking(timeline, T(M10SSchedule.XtremeSnaking), 46510, 46511, XtremeFireSnake, XtremeWaterSnake, () => Rolled.SnakingNearest != Rolled.SnakingSwapped);
            timeline.At(T(471), PlanGroups, "決定換組順序");
            timeline.At(T(475.5), () =>
            {
                JumpOntoBoard(Red, 46456, new Vector2(113, 113), Math.PI * 1.25);
                JumpOntoBoard(Blue, 46457, new Vector2(87, 87), Math.PI * 0.25);
            }, "兩隻跳到斜角");
            var hits = M10SSchedule.XtremeAirHit;
            for (var i = 0; i < 4; i++)
            {
                var round = i;
                AddBoardRound(timeline, Rolled.InsaneAir2, round, T(M10SSchedule.XtremeAir[round]), T(hits[round]), 6.9,
                    round == 0 ? 46566u : 46568u, round == 0 ? 46567u : 46569u, () => _redGroups[round] ?? Idle, () => _blueGroups[round] ?? Idle,
                    round == 3 ? T(hits[3]) + 2.5 : T(hits[round + 1]), Rolled.OtherTrack[1], (red, slots, _) => Cleanse(red, slots, T(M10SSchedule.BailoutHit[round])), blueStays: true);
            }
            timeline.At(T(521.4), () =>
            {
                // 狀態 51 秒，差不多在這時到期；沒解除的後果查不到，陣亡是〔推論〕。
                var left = AliveSlots.Where(slot => Has(slot, XtremeFireSnake) || Has(slot, XtremeWaterSnake)).ToArray();
                if (left.Length > 0 && !Finished)
                    Punish(MechanicError.Rule("極限火蛇／水蛇", left, "沒有被異色的攻擊解除").WithAttribution(left), left, HitPenalty.Death);
                GatherBosses(T(521.4), T(M10SSchedule.DiversDareHit[6]) + 0.8);
            }, "合拉兩隻");
            timeline.At(T(523.6), () =>
            {
                BossCast(46520);
                BossCast(46521, boss: Blue);
            }, "鬥志昂揚讀條");
            timeline.At(T(M10SSchedule.DiversDareHit[6]) + 0.3, ClearFires, "鬥志昂揚清掉火");
            timeline.At(T(529.4), ResetTeams, "回到原本的分組");
        }

        private bool Has(int slot, ushort status) => Scene.Party[slot].HasStatus(new StatusDef(status));

        /// <summary>被異色的攻擊打到：解除蛇，之後以自己為中心炸 15 公尺。</summary>
        private void Cleanse(bool red, int[] slots, double at)
        {
            ushort opposite = red ? XtremeWaterSnake : XtremeFireSnake;
            var released = slots.Where(slot => IsAlive(slot) && Has(slot, opposite)).ToArray();
            foreach (var slot in released)
                Scene.Party[slot].RemoveStatus(opposite);
            if (released.Length == 0)
                return;
            // 每邊只能換一人〔攻略〕。
            Scheduler.ScheduleAfter(Math.Max(0.1, at - Now), () =>
            {
                if (Finished)
                    return;
                var action = Define(red ? 46513u : 46512u, ActionArea.Circle(15));
                var count = new int[8];
                foreach (var slot in released.Where(IsAlive))
                {
                    var center = Scene.Party[slot].JudgementPosition;
                    var hit = AliveSlots.Where(other => Vector2.Distance(Scene.Party[other].JudgementPosition, center) <= 15).ToArray();
                    Helper(center).Execute(action, Scene.Party[slot], hits: hit.Select(other => Scene.Party[other]).ToArray());
                    foreach (var other in hit)
                        count[other]++;
                }
                // 炸到人是正常的；同一邊兩人以上解除時被炸兩次，身上還有魔法易傷，陣亡（規則 2）。
                var twice = AliveSlots.Where(slot => count[slot] > 1).ToArray();
                if (twice.Length > 0)
                    Punish(MechanicError.Fixed("救生", released, twice, "同一邊有兩人以上解除").WithAttribution(released), twice, HitPenalty.Death);
            }, "解除後的大圈");
        }
    }

    public enum M10SEnding { Kill, Wipe }

    /// <summary>繁中服分支：最後的八方旋水、三次分攤到狂暴。</summary>
    [PhaseSelectionOrder(9)]
    internal sealed class M10SEnrage : M10SPreset
    {
        internal override M10SSection Section => M10SSection.Enrage;
        public override string Name => "9 最後的旋水到狂暴";
        public override string Description => "最後一次兄弟同心後，依場地八方往外引旋水，同時在原地放空中旋火。\n\n" +
            "反向留在原位放火，雙重往逆時針轉到縫裡放火；放完立刻進中間躲蒸氣爆發。\n" +
            "旋繞巨火三次分攤：中間、右下、左下。MT 不跟分攤，到北側空地接深海衝擊（站最遠，記得開防擊退）。\n" +
            "兩次雙鬥志昂揚後讀無歸浪捲，讀完全滅。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new ComboBoxOption<M10SEnding>(nameof(Ending), "結局", M10SEnding.Kill, new Map<M10SEnding>
            {
                [M10SEnding.Kill] = "狂暴讀條中擊倒首領", [M10SEnding.Wipe] = "狂暴讀完，全滅"
            }),
            Branch(nameof(Spin), "旋水", "雙重", "反向")
        };

        [SimOption] public int Spin { get; set; }
        [SimOption] public M10SEnding Ending { get; set; }

        private readonly List<Vector2> _puddles = new List<Vector2>();
        internal static readonly Vector2[] StackSpots = { new Vector2(100, 100), new Vector2(104.5f, 107), new Vector2(95.5f, 107), new Vector2(90.5f, 99.5f) };

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.DoubleDip[3] = Fix(Spin, Rolled.DoubleDip[3]);
            _puddles.Clear();
        }

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            var twice = Rolled.DoubleDip[3];
            double spin = T(M10SSchedule.SpinHit[3]), inferno = T(M10SSchedule.InfernoHit[4]);
            timeline.At(T(M10SSchedule.BrotherlyLove[5]), BrotherlyLove, "兄弟同心");
            timeline.At(T(536.8), () => JumpOntoBoard(Blue, 46457, Scene.Center, Math.PI), "深藍跳到中央");
            timeline.At(T(537.3), () =>
            {
                Slide(Red, new Vector2(100, 97), 0.8, Math.PI);
                MoveAll(slot => Spot(WaveData.Clock(Scene.Center, Math.PI, slot, 17), 0.2f), (T(539.5), spin - 1.5), spin + 0.1);
            }, "依場地八方散開");
            AddSpin(timeline, 3, () => AliveSlots.ToArray(), again =>
                MoveAll(slot => Spot(WaveData.Clock(Scene.Center, Math.PI, slot, 17, again ? -WaveData.SpinStep : 0), 0.15f), (spin + 0.8, spin + 1.5), spin + 2.62, urgent: true));
            // 兩隻放完招就各自跟著坦克走〔FF Logs：四場〕。
            timeline.At(T(538.3), () => FaceTank(Red), "火紅恢復跟著坦克");
            timeline.At(spin + 2.7, () => FaceTank(Blue), "深藍恢復跟著坦克");
            AddInfernoOn(timeline, T(542), inferno, () => AliveSlots.ToArray(), _puddles);
            timeline.At(spin + 2.7, () => MoveAll(_ => Spot(Scene.Center, 1.2f), (spin + 4.5, spin + 6.5), T(552.1), urgent: true), "放完火進中間");
            AddSteam(timeline, T(549), () => _puddles.ToArray());

            var hits = M10SSchedule.PyrotationHits[1].Select(T).ToArray();
            double impact = T(M10SSchedule.DeepImpactHit[2]);
            var action = Define(46531, ActionArea.Circle(6));
            int healer = -1, soaker = 0;
            timeline.At(T(M10SSchedule.Pyrotation[1]), () =>
            {
                BossCast(46530);
                healer = new[] { 2, 3 }.Where(IsAlive).OrderBy(_ => Random.Next()).Concat(AliveSlots).DefaultIfEmpty(-1).First();
                if (healer >= 0)
                    Icon(healer, 666);
            }, "旋繞巨火讀條");
            timeline.At(T(552.15), () =>
            {
                // 火圈在正八方時站北邊偏東的縫，火圈轉過縫時站正北。
                // MT 陣亡時換 ST〔推論〕。
                soaker = IsAlive(0) || !IsAlive(1) ? 0 : 1;
                Move(soaker, Spot(WaveData.Clock(Scene.Center, Math.PI, 0, 16.5f, twice ? 0 : WaveData.SpinStep), 0.2f), (T(554), impact - 0.9), impact + 0.1);
                foreach (var slot in AliveSlots.Where(slot => slot != soaker).ToArray())
                    Move(slot, Spot(StackSpots[0], 0.4f), (T(553), T(554.5)), hits[0] + 0.1);
            }, "MT 到北側接死刑");
            AddDeepImpact(timeline, 2, () => AliveSlots.ToArray());
            for (var i = 0; i < 3; i++)
            {
                var step = i;
                timeline.At(hits[step], () =>
                {
                    if (healer < 0 || !IsAlive(healer) || Finished)
                        return;
                    var center = Scene.Party[healer].JudgementPosition;
                    Scene.Run(Stack("旋繞巨火", action, healer, 6, Helper(center), reportAbsent: false));
                    AddFire("旋繞巨火", 0x1EBF32, center, 0, 2.1, position => Vector2.Distance(position, center) <= 6);
                    foreach (var slot in AliveSlots.Where(slot => slot != soaker).ToArray())
                        Move(slot, Spot(StackSpots[step + 1], 0.3f), (hits[step] + 1.3, hits[step] + 1.6), step < 2 ? hits[step + 1] + 0.1 : T(564), urgent: true);
                }, $"旋繞巨火第 {step + 1} 次");
            }
            AddDiversDare(timeline, 6, red: true, blue: true);
            timeline.At(T(M10SSchedule.DiversDareHit[7]) + 0.6, () => GatherBosses(T(M10SSchedule.DiversDareHit[7]) + 0.6, T(600)), "合拉兩隻");
            AddDiversDare(timeline, 7, red: true, blue: true);

            timeline.At(T(585.9), () =>
            {
                Jump(Red, 46456, new Vector2(102.5f, 100), Math.PI, EnmityFollowMode.MoveAndFace);
                Jump(Blue, 46457, new Vector2(97.5f, 100), Math.PI, EnmityFollowMode.MoveAndFace);
            }, "兩隻跳回場中");
            timeline.At(T(587.4), () =>
            {
                BossCast(46588);
                BossCast(46589, boss: Blue);
            }, "無歸浪捲讀條");
            if (!DamageActive && Ending == M10SEnding.Kill)
                timeline.At(T(595.5), () =>
                {
                    _host.LogSim("兩隻首領在狂暴讀條中被擊倒。");
                    foreach (var boss in new[] { Red, Blue })
                    {
                        boss.StopCasting();
                        boss.SetTargetable(false);
                        boss.TakeDamage(uint.MaxValue);
                    }
                    Victory();
                }, "擊倒首領");
            else
                timeline.At(T(596.6) + (DamageActive ? 3.8 : 0), () =>
                {
                    // 基準場次在 600.1 秒擊倒，全隊當時還活著；依輸出扣血時照那一場留到 600.4 秒。
                    if (!Finished)
                        Kill(AliveSlots.ToArray(), "無歸浪捲");
                }, "狂暴");
        }
    }
}
