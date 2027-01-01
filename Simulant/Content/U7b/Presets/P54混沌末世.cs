using Simulant.Content.U7b.ActionDefs;
using Simulant.Core;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.4)]
    internal sealed class P54混沌末世 : U7bPreset
    {
        public override string Name => "P5-4 混沌末世（地火）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 23);
        public override PhaseData Phase => Scene.P5;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(EnableAuxiliaryLines), "開啟斜向輔助線", false),
            ExaflareOrderOption(nameof(LeftExaFlareOrder), "左上"),
            ExaflareOrderOption(nameof(RightExaFlareOrder), "右上"),
            new CheckBoxOption(nameof(UseSpreadDummies), "生成模擬小隊", true)
        };

        private static ComboBoxOption<ExaFlareOrder> ExaflareOrderOption(string property, string direction)
            => Choice(property, direction + "三輪地火出現順序（面向源頭）", ExaFlareOrder.Random,
                (ExaFlareOrder.Random, "隨機"),
                (ExaFlareOrder.Line14_25_36, "1/4列 - 2/5列 - 3/6列"),
                (ExaFlareOrder.Line14_36_25, "1/4列 - 3/6列 - 2/5列"),
                (ExaFlareOrder.Line25_14_36, "2/5列 - 1/4列 - 3/6列"),
                (ExaFlareOrder.Line25_36_14, "2/5列 - 3/6列 - 1/4列"),
                (ExaFlareOrder.Line36_14_25, "3/6列 - 1/4列 - 2/5列"),
                (ExaFlareOrder.Line36_25_14, "3/6列 - 2/5列 - 1/4列"));

        private static readonly (ExaFlareOrder Order, (int First, int Second)[] Rounds)[] Patterns =
        {
            (ExaFlareOrder.Line14_25_36, new[] { (1, 4), (2, 5), (3, 6) }),
            (ExaFlareOrder.Line14_36_25, new[] { (1, 4), (3, 6), (2, 5) }),
            (ExaFlareOrder.Line25_14_36, new[] { (2, 5), (1, 4), (3, 6) }),
            (ExaFlareOrder.Line25_36_14, new[] { (2, 5), (3, 6), (1, 4) }),
            (ExaFlareOrder.Line36_14_25, new[] { (3, 6), (1, 4), (2, 5) }),
            (ExaFlareOrder.Line36_25_14, new[] { (3, 6), (2, 5), (1, 4) }),
        };

        internal static (int First, int Second)[] RoundsFor(ExaFlareOrder order)
            => Patterns.FirstOrDefault(pattern => pattern.Order == order).Rounds
                ?? throw new ArgumentException("地火列順序無效：" + order);

        public ExaFlareOrder LeftExaFlareOrder { get; set; }
        public ExaFlareOrder RightExaFlareOrder { get; set; }
        public bool EnableAuxiliaryLines { get; set; }
        public bool UseSpreadDummies { get; set; } = true;

        internal override bool IsSolo => !UseSpreadDummies;

        // 地火读条 3.7 秒内，两组预兆和十对地火结算共取用 24 次。
        protected override int HelperCount => 24;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            // 繁中服分支：採用機制選項裡選的順序，沒有選時隨機。先左後右抽籤，順序不能改。
            LeftExaFlareOrder = options.Read(nameof(LeftExaFlareOrder), ExaFlareOrder.Random).ResolveRandom(Random);
            RightExaFlareOrder = options.Read(nameof(RightExaFlareOrder), ExaFlareOrder.Random).ResolveRandom(Random);
            EnableAuxiliaryLines = options.Read(nameof(EnableAuxiliaryLines), false);
        }

        protected override void OnStart() => StartP5(BuildExercise);

        private SimTimeline BuildExercise()
        {
            var timeline = BuildMechanic();
            timeline.At(0, BuildAuxiliaryLines());
            timeline.At(24, Complete, "混沌末世結束");
            return timeline;
        }

        /// <summary>繁中服分支：完整階段也可以依本預設的設定顯示斜向輔助線（上游的完整階段固定關閉），預設關閉。</summary>
        internal SimTimeline BuildAuxiliaryLines()
        {
            var timeline = new SimTimeline();
            if (EnableAuxiliaryLines)
            {
                timeline.At(0, CreateAuxiliaryLines, "顯示地火輔助線");
                timeline.At(VortexHit, () => VfxManager.Remove(this), "移除地火輔助線");
            }
            return timeline;
        }

        protected override void OnStop() => VfxManager.Remove(this);

        private const double VortexHit = 22.02;
        private const double Interval = 0.25;
        private const int LastTick = 87;
        private const int Span = 8;
        private const float RadiusWithMargin = 6.35f;
        // 换点时给起步和位置同步留 0.5 秒，规划到达时间和检查途中地火共用这段余量。
        private const double MoveDelay = 0.5;
        internal const double WaveInterval = 2.5;

        internal static double BlastAt(int wave, int step)
            => wave * WaveInterval + (step == 0 ? 3.97 : 4.069 + step * 0.513);

        internal static Vector2 LineStart(int line, bool left)
        {
            var offset = 5 * line;
            return left ? new Vector2(65 + offset, 100 - offset) : new Vector2(100 + offset, 65 + offset);
        }

        internal static IReadOnlyList<ExaflareLeg> Find(IReadOnlyList<ExaflareBlast> blasts, Vector2 preference, Vector2 spread, Random random)
        {
            // 随机扰动整组候选点。保证完整取样区安全后，只向队员提交目的范围和截止时间。
            var center = new Vector2(100, 100);
            var offset = new Vector2((float)(random.NextDouble() - 0.5), (float)(random.NextDouble() - 0.5)) * 0.4f;
            var positions = (from x in Enumerable.Range(-3, 7)
                             from y in Enumerable.Range(-3, 7)
                             let point = center + new Vector2(5 * x, 5 * y) + offset
                             where Vector2.DistanceSquared(center, point) < 19.5f * 19.5f
                             select point).Append(spread).ToArray();
            var end = positions.Length - 1;
            var cost = new float[LastTick + 1, positions.Length];
            var predecessor = new (int Time, int Point)[LastTick + 1, positions.Length];
            for (var tick = 0; tick <= LastTick; tick++)
                for (var point = 0; point < positions.Length; point++)
                    cost[tick, point] = float.PositiveInfinity;

            var nearbyBlasts = Enumerable.Range(0, LastTick + 1)
                .Select(tick => blasts.Where(blast => blast.At >= tick * Interval && blast.At <= (tick + Span) * Interval)
                    .OrderBy(blast => blast.At).ToArray())
                .ToArray();
            const int initialTick = 15;
            for (var point = 0; point < end; point++)
            {
                cost[initialTick, point] = Distance(positions[point], preference) * 0.4f;
                predecessor[initialTick, point] = (-1, -1);
            }

            for (var tick = initialTick; tick < LastTick; tick++)
            {
                var start = tick * Interval;
                for (var from = 0; from < positions.Length; from++)
                {
                    if (float.IsPositiveInfinity(cost[tick, from]))
                        continue;
                    var source = positions[from];
                    for (var to = 0; to < positions.Length; to++)
                    {
                        var target = positions[to];
                        var length = Distance(source, target);
                        var steps = from == to ? 1 : (int)Math.Ceiling((length / 6 + MoveDelay) / Interval);
                        if (steps > Span || tick + steps > LastTick)
                            continue;

                        var arrival = tick + steps;
                        var distanceCost = arrival < 73 ? Distance(target, preference) * 0.025f * steps : 0;
                        var nextCost = cost[tick, from] + distanceCost + (from == to ? 0 : 0.8f + length * 0.08f);
                        if (nextCost >= cost[arrival, to] || !SafeDuring(nearbyBlasts[tick], source, target, start, arrival * Interval))
                            continue;
                        cost[arrival, to] = nextCost;
                        predecessor[arrival, to] = (tick, from);
                    }
                }
            }

            if (float.IsPositiveInfinity(cost[LastTick, end]))
                throw new InvalidOperationException("無法為模擬隊員找到可在混沌渦旋結算前到達的地火安全路線。");

            var route = new List<ExaflareLeg>();
            var endTick = LastTick;
            var endPoint = end;
            while (true)
            {
                var previous = predecessor[endTick, endPoint];
                if (previous.Time < 0)
                    break;
                if (previous.Point != endPoint)
                    route.Add(new ExaflareLeg(previous.Time * Interval, endTick * Interval, positions[endPoint]));
                endTick = previous.Time;
                endPoint = previous.Point;
            }
            route.Add(new ExaflareLeg(0, route.Count == 0 ? LastTick * Interval : route[route.Count - 1].Start, positions[endPoint]));
            route.Reverse();
            return route;
        }

        private static bool SafeDuring(ExaflareBlast[] blasts, Vector2 source, Vector2 target, double start, double end)
        {
            var vector = target - source;
            var length = vector.Length();
            foreach (var blast in blasts)
            {
                if (blast.At > end)
                    break;

                var closest = source;
                if (length > 0)
                {
                    // 以普通跑动至冲刺的进度区间检查，涵盖位置同步和移动启动的余量。
                    var elapsed = blast.At - start;
                    var low = Math.Max(0, Math.Min(1, (elapsed - MoveDelay) * 6 / length));
                    var high = Math.Max(low, Math.Min(1, (elapsed + 0.08) * 7.8 / length));
                    var projection = Vector2.Dot(blast.Position - source, vector) / (length * length);
                    closest += vector * (float)Math.Max(low, Math.Min(high, projection));
                }
                if (Vector2.DistanceSquared(blast.Position, closest) <= RadiusWithMargin * RadiusWithMargin)
                    return false;
            }
            return true;
        }

        private void CreateAuxiliaryLines()
        {
            var scale = new Vector3(0.03f, 35 * (float)Math.Sqrt(2), 0.05f);
            var color = new Vector4(1, 1, 1, 0.5f);
            for (var line = 1; line <= 6; line++)
            {
                VfxManager.ShowOmen("m131om_setu0f", new Vector3(LineStart(line, true), 0),
                    πf / 4, scale, 22, this, color);
                VfxManager.ShowOmen("m131om_setu0f", new Vector3(LineStart(line, false), 0),
                    -πf / 4, scale, 22, this, color);
            }
        }

        private static readonly Vector2[] PartyOffsets =
        {
            Vector2.Zero, Vector2.Zero, new Vector2(-10, 0), new Vector2(10, 0),
            Vector2.Zero, Vector2.Zero, new Vector2(0, -10), new Vector2(0, 10)
        };

        internal SimTimeline BuildMechanic()
        {
            var timeline = new SimTimeline();
            var blasts = new List<ExaflareBlast>();
            var left = RoundsFor(LeftExaFlareOrder);
            var right = RoundsFor(RightExaFlareOrder);
            timeline.At(0, () =>
            {
                Scene.KefkaP5.FollowTopEnmity = EnmityFollowMode.Disabled;
                Scene.KefkaP5.Cast(Actions.混沌末世_读条);
            }, "混沌末世讀條");

            for (var i = 0; i < 6; i++)
            {
                var wave = i;
                var isLeft = wave % 2 == 0;
                var pair = (isLeft ? left : right)[wave / 2];
                var heading = isLeft ? πf / 4 : -πf / 4;
                var offset = new Vector2(isLeft ? 5 : -5, 5);
                var lineA = LineStart(pair.First, isLeft);
                var lineB = LineStart(pair.Second, isLeft);
                var at = WaveInterval * wave;
                timeline.At(at, () =>
                {
                    Scene.NextDummy(lineA, heading).BeginCast(Actions.混沌末世_地火预兆);
                    Scene.NextDummy(lineB, heading).BeginCast(Actions.混沌末世_地火预兆);
                }, $"第 {wave + 1} 組地火預兆");
                for (var j = 0; j < 7; j++)
                {
                    var step = j;
                    var time = BlastAt(wave, step);
                    var originA = lineA + step * offset;
                    var originB = lineB + step * offset;
                    var action = step == 0 ? Actions.混沌末世_地火预兆 : Actions.混沌末世_地火;
                    var effectHeading = step == 0 ? heading : 0;
                    blasts.Add(new ExaflareBlast(time, originA));
                    blasts.Add(new ExaflareBlast(time, originB));
                    var label = $"地火第 {wave + 1} 組第 {step + 1} 次";
                    timeline.At(time, ResolveBlasts, $"第 {wave + 1} 組第 {step + 1} 次地火結算");

                    void ResolveBlasts()
                    {
                        Scene.Run(Avoid($"{label}（{pair.First} 列）", action, originA, effectHeading));
                        Scene.Run(Avoid($"{label}（{pair.Second} 列）", action, originB, effectHeading));
                    }
                }
            }

            if (!IsSolo)
            {
                foreach (var member in AllSlots.Where(i => IsSimulated(i)))
                {
                    var preferred = Center + PartyOffsets[member];
                    var spread = ExaflareSpread(member);
                    var route = Find(blasts, preferred, spread, MovementRandom);
                    var first = route[0];
                    timeline.At(0, () => Move(member, SimPosition.Ellipse(first.Position, 0.14f), (1.8, 3.2), first.Arrival),
                        "假隊員進入各職能地火安全區");
                    for (var i = 1; i < route.Count; i++)
                    {
                        var leg = route[i];
                        var until = i + 1 < route.Count ? route[i + 1].Start : 21.97;
                        timeline.At(leg.Start, () => Move(member, SimPosition.Ellipse(leg.Position, 0.14f),
                            leg.Arrival, until, urgent: true), "假隊員轉移到下一處安全區");
                    }
                }
            }

            timeline.At(16.16, () =>
            {
                Scene.KefkaP5.Cast(Actions.混沌涡旋_读条);
                Scene.KefkaP5.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                Scene.KefkaP5.NpcYell(19495);
                Scene.KefkaP5.PlayVoice(8206500);
            }, "混沌渦旋讀條");
            timeline.At(VortexHit, () =>
            {
                // 分散从最后一组地火的后四跳共八处落点发出。
                for (var slot = 0; slot < Scene.Party.Count; slot++)
                {
                    var origin = blasts[blasts.Count - 8 + slot].Position;
                    Scene.Run(Targeted("混沌渦旋／八方分散", Actions.混沌涡旋_分散, slot, origin: origin, heading: 0,
                        severity: MechanicFailureSeverity.Warning));
                }
            }, "混沌渦旋結算");
            return timeline;
        }

        private static Vector2 ExaflareSpread(int slot)
        {
            switch (slot)
            {
                case 0:
                    return Center + new Vector2(0, -4.4f);
                case 1:
                    return Center + new Vector2(0, 4.4f);
                case 4:
                    return Center + new Vector2(-4.4f, 0);
                case 5:
                    return Center + new Vector2(4.4f, 0);
                default:
                    return Center + PartyOffsets[slot] * 1.35f;
            }
        }
    }

    internal enum ExaFlareOrder
    {
        [RandomEnum(Line14_25_36, Line14_36_25, Line25_14_36, Line25_36_14, Line36_14_25, Line36_25_14)]
        Random,
        Line14_25_36,
        Line14_36_25,
        Line25_14_36,
        Line25_36_14,
        Line36_14_25,
        Line36_25_14
    }

    internal readonly struct ExaflareBlast
    {
        internal readonly double At;
        internal readonly Vector2 Position;

        internal ExaflareBlast(double at, Vector2 position)
        {
            At = at;
            Position = position;
        }
    }

    internal readonly struct ExaflareLeg
    {
        internal readonly double Start;
        internal readonly double Arrival;
        internal readonly Vector2 Position;

        internal ExaflareLeg(double start, double arrival, Vector2 position)
        {
            Start = start;
            Arrival = arrival;
            Position = position;
        }
    }
}
