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
    [PhaseSelectionOrder(7.3)]
    internal sealed class P73十亿核爆剑 : U6aPreset
    {
        public override string Name => "P7-3 十億核爆劍（核爆）";
        public override string Description => "練習鋼鐵或月環與三輪距離衰減，之後接兩次三劍一體。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            BaitOrderOption()
        };

        public P73十亿核爆剑() : base(4)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            const double start = 3;
            var timeline = new SimTimeline();
            timeline.At(start, () => Play(new Round(this, start, 1, MainTankDirection).Build()), "第 1 輪十億核爆劍");
            Trinity.Add(timeline, 2, 30.19);
            Finish(timeline, 36);
            return timeline;
        }

        internal sealed class Round
        {
            private readonly U6aPreset _fight;
            private readonly double _offset;
            private readonly int _occurrence;
            private readonly Vector2 _front;

            internal Round(U6aPreset fight, double offset, int occurrence, Vector2 front)
            {
                _fight = fight;
                _offset = offset;
                _occurrence = occurrence;
                _front = front;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var ice = _fight.Random.Next(2) == 0;
                var turn = _fight.Random.Next(2) == 0 ? -1 : 1;
                var centers = P72死亡轮回剑.TowerCenters(_front);
                var first = _fight.Random.Next(centers.Length);
                var name = $"第 {_occurrence} 輪十億核爆劍";
                var actions = new[] { ActionId.十亿核爆剑_第一击, ActionId.十亿核爆剑_第二击, ActionId.十亿核爆剑_第三击 };
                timeline.At(0, () => _fight.CastBoss(ActionId.十亿核爆剑_读条, 7.7f, _front), name + "本體讀條");
                timeline.At(7.96, () => _fight.BossEffect(ActionId.十亿核爆剑_读条, _front), name + "讀條結算");
                阿斯卡隆冰焰.Add(timeline, _fight, 0.933, 9.12, ice, _front, name);
                for (var i = 0; i < 3; i++)
                {
                    var round = i;
                    var helper = (first + round * turn + centers.Length) % centers.Length;
                    var direction = Vector2.Normalize(centers[helper] - Center);
                    var impact = Center + direction * 14;
                    var cast = actions[round];
                    var hit = 8.99 + round * 4;
                    var moveStart = round == 0 ? 0.95 : hit - (round == 1 ? 3.7 : 3.85);
                    var safeRadius = round == 0 && ice ? 7.65f : 11;
                    var safe = Center - direction * safeRadius;
                    timeline.At(0, () => _fight.CastAt(helper, cast, impact, 0, 8.7f + round * 4), name + $"第 {round + 1} 顆核爆讀條");
                    timeline.At(moveStart, () =>
                    {
                        foreach (var slot in Slots)
                            _fight.Move(slot, safe, _offset + hit - 0.15, _offset + hit + 0.22, round == 0 && ice ? 0.15f : 0.35f, urgent: round != 0);
                    }, name + $"遠離第 {round + 1} 顆核爆");
                    timeline.At(hit, () =>
                    {
                        var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
                        _fight.PointEffect(helper, cast, impact, snapshot.Members.Select(member => member.Actor));
                        // 宝宝椅以距核爆中心 21 米作为衰减后伤害的常数段。
                        var unsafeArea = ActionArea.Circle(21);
                        var tooClose = snapshot.InArea(unsafeArea, impact).Select(member => member.Slot).ToArray();
                        if (tooClose.Length == 0)
                            return;
                        var label = name + $"／第 {round + 1} 顆核爆";
                        _fight.Report(MechanicError.Rule(label, tooClose, "距離爆點不足 21 米。").WithAttribution(tooClose));
                        throw new SimMechanicFailedException(label, null, true);
                    }, name + $"第 {round + 1} 顆核爆結算");
                }
                return timeline;
            }
        }
    }
}
