using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.3)]
    internal sealed class P73十亿核爆剑 : U6aPreset
    {
        private const int TankHp = 100000;
        private const int NonTankHp = 65000;

        public override string Name => "P7-3 十億核爆劍（核爆）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 21);
        public override string Description => "核爆只在聊天欄提示自身承受的裸傷。坦克超過自身血量上限的 100%、其他職能超過 120% 記為失誤。自身血量指的是實際副本中應有的血量，與模擬中的血量無關。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            BaitPairOption(Role8.H1)
        };

        protected override int HelperCount => 4;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // 繁中服分支（2026-12-23）：讀條開始時的首領面向決定整組機制的正面。坦克空檔會走到正北帶著首領轉向，先留在起始位置。
            timeline.At(0, () => HoldTanks(3.1), "讀條前坦克保持起始站位");
            timeline.At(3, BuildMechanic(2, 30.19 - 3));
            timeline.At(36, Complete, "十億核爆劍結束");
            return timeline;
        }

        internal SimTimeline BuildMechanic(int group, double firstHit)
        {
            var occurrence = group / 3 + 1;
            var timeline = new SimTimeline();
            timeline.At(0, () => Play(BuildFlares(occurrence, firstHit)), $"第 {occurrence} 輪十億核爆劍");
            timeline.At(firstHit - TrinityLead, BuildTrinity(group));
            return timeline;
        }

        private SimTimeline BuildFlares(int occurrence, double firstHit)
        {
            var heading = Scene.ThordanP7.Heading;
            var timeline = new SimTimeline();
            var ice = Random.Next(2) == 0;
            var turn = Random.Next(2) == 0 ? -1 : 1;
            var directions = P7SwordDirections(UnitVector(heading));
            SwordOrigins = directions.Select(direction => (Center + direction * 14, 0f)).ToArray();
            var first = Random.Next(directions.Length);
            var name = $"第 {occurrence} 輪十億核爆劍";
            var (maxHp, minimumRatio) = Self < 2 ? (TankHp, 0.45) : (NonTankHp, 1.0);
            var actions = new[] { Actions.十亿核爆剑_第一击, Actions.十亿核爆剑_第二击, Actions.十亿核爆剑_第三击 };
            var omenDelays = new[] { 1.8f, 3.6f, 5.4f };
            var prepareTrinity = firstHit - TrinityLead;
            timeline.At(0, () => Scene.ThordanP7.Cast(Actions.十亿核爆剑_读条, heading: heading), name + "本體讀條");
            timeline.At(0, 阿斯卡隆冰焰.Build(this, 9.12, ice, heading, name));
            for (var i = 0; i < 3; i++)
            {
                var round = i;
                var sword = Mod(first + round * turn, directions.Length);
                var direction = directions[sword];
                var impact = SwordOrigins[sword].Point;
                var cast = actions[round];
                var hit = 8.99 + round * 4;
                var moveStart = round == 0 ? 0.95 : hit - (round == 1 ? 3.7 : 3.85);
                var safe = SwordSector(-direction, round == 0 && ice, 20.Deg());
                var hold = round == 2 ? prepareTrinity : hit + 0.22;
                timeline.At(0, () => Scene.NextDummy(impact).Cast(cast, omenDelay: omenDelays[round])
                    .OnHit(ResolveFlare), name + $"第 {round + 1} 顆核爆讀條");
                timeline.At(moveStart, () => MoveAll(safe, hit - 0.15, hold, urgent: round != 0),
                    name + $"遠離第 {round + 1} 顆核爆");

                void ResolveFlare(ActionResult result)
                {
                    var self = result.Hits.FirstOrDefault(member => member.Slot == Self);
                    if (self.Actor != null)
                    {
                        var distance = Vector2.Distance(self.Position, impact);
                        // 21 米外伤害固定，向内每约 2.37 米增加一份最低伤害（数据源：宝宝椅触发器）。
                        var damage = (int)Math.Round(maxHp * minimumRatio * (1 + Math.Max(0, 21 - distance) / 2.37));
                        ReportFlareDamage(name + $"／第 {round + 1} 顆核爆", damage, maxHp);
                    }

                    if (round == 2)
                        CrossCenter();
                }
            }
            return timeline;

            void CrossCenter()
            {
                var firstTank = Scene.EnmitySlots().First;
                var opposite = Scene.Party[firstTank].Pos.HeadingTo(Center).RadToDir4().Dir4ToRad();
                Move(firstTank, OutsideHitbox(Scene.ThordanP7.Entity.HitboxRadius, opposite),
                    prepareTrinity - 0.12, prepareTrinity, urgent: true);
            }
        }
    }
}
