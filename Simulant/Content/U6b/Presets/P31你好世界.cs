using Simulant.Content.U6b.ActionDefs;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>
    /// 「你好，世界」的四轮塔、传毒和断线，最后由「严重错误」检查全员的大圈疫苗。
    /// </summary>
    /// <remarks>
    /// <see cref="BuildMechanic"/> 编排读条和塔。<see cref="ApplyHelloWorld"/> 施加初始状态，
    /// <see cref="BuildRegression"/> 安排连线，两者都由状态到期触发后续结算。
    /// <see cref="BuildMovement"/> 只指挥假队员，交接结果取决于实际命中和接触。
    /// </remarks>
    [PhaseSelectionOrder(3.1)]
    internal sealed partial class P31你好世界 : U6bPreset
    {
        /// <summary>枚举值按轮换顺序排列。每轮前进一项，近线的下一轮为大圈。</summary>
        internal enum Group
        {
            [RandomEnum(大圈, 远线, 分摊, 近线)]
            Random = -1,
            大圈, 远线, 分摊, 近线
        }

        /// <summary>大圈组的塔色与毒色。分摊组取另一色，四轮不变。</summary>
        internal enum Color
        {
            [RandomEnum(Red, Blue)]
            Random, Red, Blue
        }

        public override PhaseData Phase => Scene.P3;
        public override string Name => "P3-1 你好，世界";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "交規：大圈走目標圈外，分攤走目標圈上，其他人走內部。\n" +
            "暫未確認紅藍毒互撞的團滅技能。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(FirstGroup), "自身首輪分工", Group.Random,
                (Group.Random, "隨機"), (Group.大圈, "大圈"), (Group.分摊, "分攤"), (Group.近线, "近線"), (Group.远线, "遠線")),
            Choice(nameof(大圈Color), "大圈顏色", Color.Random,
                (Color.Random, "隨機"), (Color.Red, "紅大圈，藍分攤"), (Color.Blue, "藍大圈，紅分攤"))
        };

        internal Group FirstGroup { get; set; }
        internal Color 大圈Color { get; set; }
        private bool IsRed大圈 => 大圈Color == Color.Red;

        // 每轮四座塔、四次大圈或分摊、两组各两次补丁、四次红蓝毒爆炸。
        protected override int HelperCount => 16;
        protected override double StartDelay => 4.1;

        private const int RoundCount = 4;
        private const int RoundInterval = 21; // 相邻两轮塔判定及连线激活的间隔，单位为秒。
        private static readonly double[] AutoAttackTimes =
        {
            8.1, 11.1, 14.1, 17.1,
            29.2, 33.2, 36.2, 39.3,
            54.3, 57.4, 60.4,
            74.5, 77.5, 80.5,
            92.5, 95.6, 98.6, 101.6, 104.6
        };

        // 每对队员按首轮分工索引。各轮以两座大圈塔的中间方向为相对北。
        private int[][] _pairs;
        private readonly int[] _大圈Dir8s = new int[RoundCount];

        /// <summary>单练从场中可选中的三阶段欧米茄开始。</summary>
        protected override void PrepareBosses() => Scene.PrepareP3Omega();

        /// <summary>建立仇恨，假队员在入场对白期间留在各自的随机出生点。</summary>
        protected override void SetOpeningEnmity()
        {
            Scene.StartP34Combat();
            Scene.OmegaP34.BattleTalk(35808, 4000);
            MoveAll(slot => Scene.Party[slot].Pos, Now, Now + StartDelay);
        }

        /// <summary>完整阶段中独立抽取玩家的首轮分工和大圈颜色。</summary>
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            FirstGroup = Group.Random.ResolveRandom(Random);
            大圈Color = Color.Random.ResolveRandom(Random);
        }

        /// <summary>单练在严重错误结算并恢复天气后结束，子预设由外层决定何时结束。</summary>
        internal override SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(114.5, Complete, "你好，世界結束");
            return timeline;
        }

        /// <summary>按当前分工倒推首轮分组，搭档按小队顺序排列。轮次从 0 起算。</summary>
        private int[] Members(int round, Group group) => _pairs[Mod((int)group - round, _pairs.Length)];

        /// <summary>本轮四座塔的判定时刻，以「你好，世界」起读为零点，单位为秒。</summary>
        private static double TowerAt(int round) => 29.1 + RoundInterval * round;

        /// <summary>按首轮分工抽取四对搭档，再抽取各轮塔向。连线与走位共用这份分组。</summary>
        private void DrawAssignments()
        {
            var pool = new[] { Group.大圈, Group.大圈, Group.远线, Group.远线, Group.分摊, Group.分摊, Group.近线, Group.近线 };
            var groups = AssignmentRandom.EqualDraw(pool, Random, Self, group => group == FirstGroup);
            _pairs = AllSlots.GroupBy(slot => groups[slot]).OrderBy(pair => pair.Key).Select(pair => pair.ToArray()).ToArray();
            for (var round = 0; round < RoundCount; round++)
                _大圈Dir8s[round] = Random.Next(8);
        }

        /// <summary>以「你好，世界」起读为零点，编排单练和完整阶段共用的四轮机制。</summary>
        internal SimTimeline BuildMechanic()
        {
            DrawAssignments();
            var timeline = new SimTimeline();
            // 繁中服分支：紅藍毒碰到就全滅，這段不讓近戰為了打身位穿過人群。
            timeline.At(0, () => Scene.EntityManager.UptimePaused = true, "暫停身位走位");
            timeline.At(0, StartHelloWorld, "你好，世界讀條");
            timeline.At(5, () => SetWeather(176, 1), "你好，世界天氣變化");
            for (var round = 0; round < RoundCount; round++)
            {
                BuildRegression(timeline, round, Group.近线);
                BuildRegression(timeline, round, Group.远线);
            }
            timeline.AtEach(Enumerable.Range(0, RoundCount), round => TowerAt(round) - 10,
                CastTowers, round => $"第 {round + 1} 輪潛在錯誤讀條");
            BuildMovement(timeline);
            foreach (var time in AutoAttackTimes)
                timeline.At(time, AutoAttackP3, "歐米茄普攻");
            timeline.At(105.5, () => Scene.OmegaP34.Cast(Actions.严重错误).OnHit(ResolveCriticalError), "嚴重錯誤讀條");
            timeline.At(113.5, () => SetWeather(Phase.Weather, 1), "恢復 P3 天氣");
            timeline.At(113.5, () => Scene.EntityManager.UptimePaused = false, "恢復身位走位");
            return timeline;
        }

        /// <summary>起读时播放对白，读条结算后按命中名单施加首轮状态。</summary>
        private void StartHelloWorld()
        {
            Scene.OmegaP34.BattleTalk(35809, 6000);
            Scene.OmegaP34.Cast(Actions.你好世界).OnHit(ApplyHelloWorld);
        }

        /// <summary>以本轮相对北为基准，大圈塔在左右 45°，分摊塔在左右 135°。</summary>
        private void CastTowers(int round)
        {
            Scene.OmegaP34.Cast(Actions.潜在错误);
            var dir8 = _大圈Dir8s[round];
            CastTower(round, dir8 + 1, IsRed大圈);
            CastTower(round, dir8 - 1, IsRed大圈);
            CastTower(round, dir8 + 3, !IsRed大圈);
            CastTower(round, dir8 - 3, !IsRed大圈);
        }

        /// <summary>在距场中 14 米的塔心独立读条，由这座塔的技能结算确定踩塔者。</summary>
        private void CastTower(int round, int dir8, bool red)
        {
            var point = Center + PolarDir8(14, dir8);
            Scene.NextDummy(point, (float)point.HeadingTo(Center)).Cast(TowerAction(red))
                .OnHit(hit => ResolveTower(round, red, hit));
        }

        /// <summary>每塔必须恰好命中一人。空塔在塔心额外释放同色漏塔技能。</summary>
        private void ResolveTower(int round, bool red, ActionResult hit)
        {
            var color = red ? "紅" : "藍";
            var dir8 = Center.HeadingTo(hit.Center).RadToDir8();
            var name = $"第 {round + 1} 輪 {WaymarkOrder[dir8]} 點{color}塔";
            // 左右分塔只指导走位。塔色是否正确由踩塔后获得的潜在错误判定。
            var check = new AreaCheck(name, hit)
            {
                RequiredPlayers = 1,
                Failed = result => Report(MechanicError.Rule(name, result.Participants.Select(member => member.Slot), result.Reason), result)
            };
            if (hit.Hits.Count == 0)
                Scene.NextDummy(hit.Center).Execute(red ? Actions.潜在错误_下溢漏塔 : Actions.潜在错误_性能漏塔);
            Scene.Run(check);
        }
    }
}
