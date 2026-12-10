using Simulant.Content.U6a.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.2)]
    internal sealed class P72死亡轮回剑 : U6aPreset
    {
        public override string Name => "P7-2 死亡輪迴劍（三塔）";
        public override string Description => "練習鋼鐵或月環中進入三塔，保持站位分攤連擊，之後接兩次三劍一體。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            TowerGroupsOption(),
            new ComboBoxOption<int>(nameof(TowerOccurrence), "死亡輪迴劍輪次", 1,
                new Map<int>
                {
                    [1] = "第一輪（5 擊）",
                    [2] = "第二輪（6 擊）",
                    [3] = "第三輪（7 擊）"
                }),
            BaitOrderOption()
        };

        internal static ComboBoxOption<AkhMornGroups> TowerGroupsOption()
            => new ComboBoxOption<AkhMornGroups>(nameof(TowerGroups), "三塔分攤",
                AkhMornGroups.FirstSharedThenSolo, new Map<AkhMornGroups>
                {
                    [AkhMornGroups.FirstSharedThenSolo] = "首輪 3/3/2，之後 6/1/1",
                    [AkhMornGroups.ThreeThreeTwo] = "每輪 3/3/2",
                    [AkhMornGroups.SixOneOne] = "每輪 6/1/1"
                }, "3/3/2 由雙坦踩藍塔。6/1/1 由雙坦按輪次輪流單踩藍塔。");

        [SimOption] public AkhMornGroups TowerGroups { get; set; }
        [SimOption] public int TowerOccurrence { get; set; } = 1;

        public P72死亡轮回剑() : base(6)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(new Round(this, start, TowerOccurrence, MainTankDirection, TowerGroups).Build()),
                $"第 {TowerOccurrence} 輪死亡輪迴劍");
            var firstTrinity = 21.49 + (TowerOccurrence - 1) * 1.073;
            Trinity.Add(timeline, 1 + (TowerOccurrence - 1) * 3, firstTrinity);
            Finish(timeline, firstTrinity + 5.81);
            return timeline;
        }

        internal static Vector2[] TowerCenters(Vector2 front) => new[]
        {
            Relative(front, -6.928203f, 4), Relative(front, 6.928203f, 4), Relative(front, 0, -8)
        };

        internal sealed class Round
        {
            private readonly U6aPreset _fight;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly Vector2 _front;
            private readonly AkhMornGroups _groups;

            internal Round(U6aPreset fight, double offset, int occurrence, Vector2 front, AkhMornGroups groups)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _front = front;
                _groups = groups;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var ice = _fight.Random.Next(2) == 0;
                var centers = TowerCenters(_front);
                var shared = _groups == AkhMornGroups.ThreeThreeTwo ||
                    _groups == AkhMornGroups.FirstSharedThenSolo && _occurrence == 1;
                var blueTank = _groups == AkhMornGroups.FirstSharedThenSolo
                    ? (_occurrence == 2 ? 1 : 0) : _occurrence % 2;
                var assignments = shared ? new[]
                {
                    new[] { 2, 4, 6 }, new[] { 3, 5, 7 }, new[] { 0, 1 }
                } : new[]
                {
                    new[] { 2, 3, 4, 5, 6, 7 }, new[] { 1 - blueTank }, new[] { blueTank }
                };
                var casts = new[] { ActionId.死亡轮回剑_左红塔, ActionId.死亡轮回剑_右红塔, ActionId.死亡轮回剑_蓝塔 };
                var name = $"第 {_occurrence} 輪死亡輪迴劍";
                var count = 4 + _occurrence;
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.死亡轮回剑_读条, 5.7f, _front);
                    for (var i = 0; i < centers.Length; i++)
                        _fight.CastAt(i, casts[i], centers[i], 0, 6.4f);
                }, name + "本體與三塔讀條");
                timeline.At(0.94, () =>
                {
                    for (var i = 0; i < centers.Length; i++)
                    {
                        var direction = Vector2.Normalize(centers[i] - Center);
                        var safe = centers[i] + (ice ? -1.35f : 1.35f) * direction;
                        foreach (var slot in assignments[i])
                            _fight.Move(slot, safe, _offset + 6.47, _offset + 6.75 + count * 1.07, 0.45f);
                    }
                }, name + "分組進入安全半側塔");
                timeline.At(5.99, () => _fight.BossEffect(ActionId.死亡轮回剑_读条, _front), name + "讀條結算");
                if (!shared)
                {
                    timeline.At(6.2, () =>
                    {
                        if (blueTank != _fight.PlayerIndex)
                            _fight.Arena.EntityManager.UseInvulnerability(_fight.Arena.Party[blueTank]);
                    }, "假隊員藍塔坦使用無敵");
                }
                timeline.At(6.67, () => ResolveTowers(name, centers, assignments, casts), name + "三塔首次結算");
                阿斯卡隆冰焰.Add(timeline, _fight, 0.933, 6.79, ice, _front, name);
                for (var i = 1; i < count; i++)
                {
                    var pulse = i;
                    var hit = 6.67 + 2.18 + (i - 1) * 1.073;
                    timeline.At(hit - 0.80, () => _fight.BossEffect(pulse == count - 1 ? ActionId.死亡轮回剑_最后一击 : ActionId.死亡轮回剑_挥剑), name + "連續揮劍");
                    timeline.At(hit, () => ResolveTowers($"{name}／第 {pulse + 1} 擊", centers, assignments,
                        new[] { ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_红塔连击, ActionId.死亡轮回剑_蓝塔连击 },
                        alternate: pulse % 2 == 0), name + "連續分攤");
                }
                return timeline;
            }

            private void ResolveTowers(string name, Vector2[] centers, int[][] assignments, ActionId[] actions, bool alternate = false)
            {
                // 另一组的蓝塔由刚刚演出钢铁或月环的实体负责。
                var helpers = alternate ? new[] { 5, 4, 3 } : new[] { 0, 1, 2 };
                _fight.Resolve(centers.Select((point, index) =>
                {
                    var expected = assignments[index];
                    var label = name + (index == 0 ? "／左紅塔" : index == 1 ? "／右紅塔" : "／藍塔");
                    return new AreaMechanic(label, ActionArea.FromAction(actions[index]), point)
                    {
                        RequiredPlayers = expected.Length,
                        Check = participants => AreaMechanic.CheckPartyAssignment(participants, expected),
                        Visual = result => _fight.PointEffect(helpers[index], result.Participants.Count == 0 ? ActionId.死亡轮回剑_漏塔 : actions[index],
                            point, result.Participants.Count == 0 ? _fight.Arena.Party : result.HitActors),
                        Failed = result => _fight.Report(result.DescribeFailure(label, expected), result)
                    };
                }));
            }
        }
    }

    internal enum AkhMornGroups
    {
        FirstSharedThenSolo,
        ThreeThreeTwo,
        SixOneOne
    }
}
