using Simulant.Content.U6a.EntityDefs;
using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : U6aPreset
    {
        public override string Name => "P7-2 死亡輪迴劍（三塔）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override string Description => "1/1/6 時，背後單踩塔的坦克需要開無敵覆蓋全部連擊。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(TowerMode), "本輪踩塔方式", BackTower.Shared,
                "1/1/6 時人群踩左塔。",
                (BackTower.Shared, "3/3/2"),
                (BackTower.MT, "1/1/6（MT 背後無敵）"),
                (BackTower.ST, "1/1/6（ST 背後無敵）")),
            BaitPairOption(Role8.D3)
        };

        public BackTower TowerMode { get; set; }

        protected override int HelperCount => 6;

        // 托尔丹在读条前 0.1 秒举剑。
        internal const double RaiseLead = 0.1;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // 繁中服分支（2026-12-23）：讀條開始時的首領面向決定整組機制的正面。坦克空檔會走到正北帶著首領轉向，先留在起始位置。
            timeline.At(0, () => HoldTanks(3.1), "讀條前坦克保持起始站位");
            timeline.At(3 - RaiseLead, BuildMechanic(1, 21.49 - 3));
            timeline.At(27.3, Complete, "死亡輪迴劍結束");
            return timeline;
        }

        internal SimTimeline BuildMechanic(int group, double firstHit)
        {
            var occurrence = group / 3 + 1;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.ThordanP7.SetModelState(Npcs.托尔丹举剑), $"第 {occurrence} 輪死亡輪迴劍舉劍");
            timeline.At(RaiseLead, () => Play(BuildTowers(occurrence, firstHit - TrinityLead)), $"第 {occurrence} 輪死亡輪迴劍");
            timeline.At(RaiseLead + firstHit - TrinityLead, BuildTrinity(group));
            return timeline;
        }

        /// <param name="trinityAt">
        /// 繁中服分支（2026-12-23）新增：接下來的三劍一體開始的時間（從這裡的讀條起算）。它用當時的首領面向決定正面，
        /// 所以坦克在塔裡留到那時，不走到正北。
        /// </param>
        private SimTimeline BuildTowers(int occurrence, double trinityAt)
        {
            var heading = Scene.ThordanP7.Heading;
            var timeline = new SimTimeline();
            var ice = Random.Next(2) == 0;
            var directions = P7SwordDirections(UnitVector(heading));
            var centers = directions.Select(SwordCenter).ToArray();
            SwordOrigins = centers.Select(point => (point, 0f)).ToArray();
            var soloTank = TowerMode == BackTower.Shared ? (int?)null : TowerMode == BackTower.MT ? 0 : 1;
            var assignments = soloTank.HasValue ? new[]
            {
                new[] { 2, 3, 4, 5, 6, 7 }, new[] { 1 - soloTank.Value }, new[] { soloTank.Value }
            } : new[]
            {
                new[] { 2, 4, 6 }, new[] { 3, 5, 7 }, new[] { 0, 1 }
            };
            var casts = new[] { Actions.死亡轮回剑_左塔, Actions.死亡轮回剑_右塔, Actions.死亡轮回剑_后塔 };
            var name = $"第 {occurrence} 輪死亡輪迴劍";
            var count = 4 + occurrence;
            double HitAt(int pulse) => 6.67 + 2.18 + (pulse - 1) * 1.073;
            timeline.At(0, () =>
            {
                // 连续挥剑期间不随换坦转向，三塔末击后仍受本体最后一击的动画锁限制。
                Scene.ThordanP7.SuspendBehavior(HitAt(count - 1));
                Scene.ThordanP7.Cast(Actions.死亡轮回剑_读条, heading: heading);
                for (var i = 0; i < centers.Length; i++)
                    Scene.NextDummy(centers[i]).BeginCast(casts[i], omenDelay: TowerOmenDelays[i]);
            }, name + "本體與三塔讀條");
            timeline.At(0.94, () =>
            {
                for (var i = 0; i < centers.Length; i++)
                {
                    var safe = TowerPosition(directions[i], ice);
                    // 繁中服分支（2026-12-23）：坦克至少留到三劍一體開始後 0.1 秒（見 trinityAt）。
                    foreach (var slot in assignments[i])
                        Move(slot, safe, 6.47, Math.Max(6.75 + count * 1.07, slot < 2 ? trinityAt + 0.1 : 0));
                }
            }, name + "分組進入安全半側塔");
            if (soloTank.HasValue && IsSimulated(soloTank.Value)) // 繁中服分支：示範模式下自己的替身也要開無敵
                timeline.At(6.2, () => Scene.Party[soloTank.Value].UseInvulnerability(), name + "單踩後塔的假坦開無敵");
            timeline.At(6.67, () => ResolveTowers(name, centers, assignments, casts), name + "三塔首次結算");
            timeline.At(0, 阿斯卡隆冰焰.Build(this, 6.79, ice, heading, name));
            timeline.At(HitAt(count - 1) - 0.85, () => Scene.ThordanP7.SetModelState(Npcs.龙威骑神托尔丹.ModelState),
                name + "末擊前恢復姿態");
            var followups = new[] { Actions.死亡轮回剑_左右塔连击, Actions.死亡轮回剑_左右塔连击, Actions.死亡轮回剑_后塔连击 };
            for (var i = 1; i < count; i++)
            {
                var pulse = i;
                var swing = pulse == count - 1 ? Actions.死亡轮回剑_最后一击 : Actions.死亡轮回剑_挥剑;
                timeline.At(HitAt(pulse) - 0.80, () => Scene.ThordanP7.Execute(swing, heading: heading), name + "連續揮劍");
                timeline.At(HitAt(pulse), () => ResolveTowers($"{name}／第 {pulse + 1} 擊", centers, assignments,
                    followups), name + "連續分攤");
            }
            return timeline;
        }

        private void ResolveTowers(string name, Vector2[] centers, int[][] assignments, ActionDef[] actions)
        {
            for (var i = 0; i < centers.Length; i++)
                Scene.Run(CreateTower(centers[i], i));

            AreaCheck CreateTower(Vector2 point, int index)
            {
                var expected = assignments[index];
                var label = name + (index == 0 ? "／左塔" : index == 1 ? "／右塔" : "／後塔");
                var tower = new AreaCheck(label, actions[index], point)
                {
                    Visual = PlayTower
                }.RequireSlots(expected);
                if (index != 2 || expected.Length != 1)
                    return tower.ReportTo(this);

                var tank = expected[0];
                tower.Rule = members => members.Any(member => member.Slot == tank && !member.Actor.JudgementInvulnerable)
                    ? $"{Roles[tank]} 單踩後塔時，無敵未覆蓋本次判定。" : null;
                tower.Failed = ReportSoloTower;
                return tower;

                void ReportSoloTower(CheckResult result)
                {
                    var error = result.DescribeFailure(label, expected);
                    if (error.Missing.Count == 0 && error.Extra.Count == 0)
                        error.WithAttribution(expected, "自身無敵未覆蓋本次後塔判定");
                    Report(error, result);
                }

                void PlayTower(CheckResult result)
                {
                    Scene.NextDummy(point).Execute(actions[index], result: result);
                    if (result.Participants.Count == 0)
                        Scheduler.ScheduleRelativeToNode(1.1, () => Scene.NextDummy(point).Execute(Actions.死亡轮回剑_漏塔),
                            label + "漏塔爆炸", finishOnMechanicFailure: true);
                }
            }
        }
    }

    internal enum BackTower
    {
        Shared,
        MT,
        ST
    }
}
