using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Simulation.Geometry;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>繁中服分支：阿卡狄亞零式登天鬥技場 重量級1 前半場的站位解法，窮舉所有隨機結果。</summary>
    public class M9SDataTests
    {
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        // 走位容許的誤差，和預設裡 Spot 的半徑相同。
        private const float Slack = 0.4f;

        public static IEnumerable<object[]> BatCases()
            => from log in new[] { 0, 1 } from turn in new[] { 0, 1, 2, 3 } select new object[] { log, turn };

        /// <summary>用隊友的跑速把整套走位跑一遍：踐踏、三圈蝙蝠、每個人撞圈的時間，以及誰會被誰的爆炸打到。</summary>
        [Theory]
        [MemberData(nameof(BatCases))]
        public void Bat_plan_survives_every_blast(int log, int turn)
        {
            foreach (var square in new[] { true, false })
                foreach (var delay in new[] { 0.05, 0.25 })
                    foreach (var bossRadius in new[] { 0d, 2.7, 3.5 })
                        Run(square, delay, bossRadius);

            void Run(bool square, double delay, double bossRadius)
            {
                var bats = BatPatternData.Build(log, turn);
                Assert.Equal(BatPatternData.BatCount, bats.Length);
                var plan = BatPatternData.Solve(bats, square);
                Assert.NotNull(plan);
                // 內圈蝙蝠的刷新點就是安全點：坦克在 A、1、B、2 那半場，近戰在對面。
                Assert.InRange(M9SArena.AngleDifference(M9SArena.HeadingOf(plan.Wait[0]), Math.PI * 7 / 8), -1.35, 1.35);
                Assert.Contains(bats.Where(bat => bat.Ring == 0), bat => Vector2.Distance(plan.Wait[0], bat.PositionAt(0)) < 6);

                var position = plan.Wait.ToArray();
                var cursed = Enumerable.Repeat(true, 8).ToArray();
                var vulnerable = new double[8];
                var hits = new int[8];
                const double step = 0.02;
                for (var time = BatPatternData.StompHit; time < 17; time += step)
                {
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var travel = Target(slot, time - delay) - position[slot];
                        position[slot] += travel * (float)Math.Min(1, 6 * step / Math.Max(travel.Length(), 1e-3));
                    }
                    if (time < BatPatternData.StompHit + step)
                        Assert.All(position, spot => Assert.True(Vector2.Distance(spot, M9SArena.Center) > BatPatternData.StompRadius + Slack));
                    for (var ring = 0; ring < 3; ring++)
                        if (time <= BatPatternData.BatBlast[ring] && time + step > BatPatternData.BatBlast[ring])
                            foreach (var bat in bats.Where(bat => bat.Ring == ring))
                                for (var slot = 0; slot < 8; slot++)
                                    Assert.True(Vector2.Distance(position[slot], bat.BlastPosition) > BatPatternData.BlastRadius + 0.3f,
                                        $"{slot} 離第 {ring} 圈蝙蝠 {Vector2.Distance(position[slot], bat.BlastPosition)}");
                    for (var slot = 0; slot < 8; slot++)
                    {
                        if (!cursed[slot] || Vector2.Distance(position[slot], M9SArena.Center) > BatPatternData.RingRadius(time))
                            continue;
                        cursed[slot] = false;
                        for (var other = 0; other < 8; other++)
                        {
                            var distance = Vector2.Distance(position[slot], position[other]);
                            // ST 引爆時 MT 就在旁邊，那時 MT 的易傷已經消失；除此之外誰都不能被別人打到。
                            if (slot != 1 || other != 0)
                                Assert.True(other == slot || distance > BatPatternData.BlastRadius + 0.3f, $"{time:0.00} 秒 {slot} 炸到 {other}（{distance}）");
                            if (distance > BatPatternData.BlastRadius)
                                continue;
                            Assert.True(time >= vulnerable[other], $"{time:0.00} 秒 {other} 在易傷中又被 {slot} 炸到");
                            vulnerable[other] = time + BatPatternData.MagicVulnerability + 0.2;
                            hits[other]++;
                        }
                    }
                }
                Assert.All(cursed, Assert.False);

                Vector2 Target(int slot, double time)
                {
                    if (slot == 0)
                        return time < BatPatternData.MainTankRun ? plan.Wait[0] : time < BatPatternData.MainTankBack ? plan.Blast[0]
                            : time < BatPatternData.TanksIn ? plan.Retreat[0] : BatPatternData.TankRetreat(M9SArena.HeadingOf(plan.Wait[0]), M9SArena.Polar(M9SArena.HeadingOf(plan.Wait[0]), bossRadius));
                    if (slot == 1)
                        return time < BatPatternData.MainTankBack ? plan.Wait[1] : time < BatPatternData.TanksIn ? plan.Blast[1] : plan.Retreat[1];
                    if (BatPatternData.IsNear(slot))
                        return time < BatPatternData.MeleeRun ? plan.Wait[slot] : time < BatPatternData.MeleeIn ? plan.Blast[slot] : plan.Retreat[slot];
                    return time < BatPatternData.FarRun ? plan.Wait[slot] : plan.Blast[slot];
                }
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1.5)]
        [InlineData(2.7)]
        [InlineData(3.2)]
        public void Main_tank_never_stands_inside_the_boss_after_the_bats(double bossRadius)
        {
            // 站進首領正中心時，首領的面向由幾公分決定，半月斬會朝著沒道理的方向。
            for (var heading = -3.0; heading < 3.2; heading += 0.5)
            {
                var boss = M9SArena.Polar(heading, bossRadius);
                var spot = BatPatternData.TankRetreat(heading, boss);
                Assert.True(Vector2.Distance(spot, boss) >= 0.95f, $"離首領 {Vector2.Distance(spot, boss)}");
                Assert.True(Vector2.Distance(spot, M9SArena.Center) <= BatPatternData.TankRetreatLimit + 0.01);
            }
        }

        [Theory]
        [MemberData(nameof(BatCases))]
        public void Bats_reach_their_blast_position_when_the_cast_begins(int log, int turn)
        {
            foreach (var bat in BatPatternData.Build(log, turn))
            {
                var arrive = BatPatternData.BatBlast[bat.Ring] - BatPatternData.BatCast;
                Assert.True(Vector2.Distance(bat.PositionAt(arrive), bat.BlastPosition) < 0.01f);
                var start = bat.PositionAt(0) - M9SArena.Center;
                Assert.True(Math.Abs(Vector2.Dot(start, bat.BlastPosition - M9SArena.Center)) < 0.05f);
            }
        }

        [Fact]
        public void Bats_fly_the_way_the_log_shows()
        {
            // 紀錄中 (104, 95.5) 的蝙蝠爆炸時面向 0.92，(111.2, 93.6) 面向 -2.64。
            var bats = BatPatternData.Build(0, 0);
            AssertDirection(bats[0], 0.92);
            AssertDirection(bats[2], -2.64);

            void AssertDirection(BatPatternData.Bat bat, double heading)
            {
                var arrive = BatPatternData.BatBlast[bat.Ring] - BatPatternData.BatCast;
                var travel = Vector2.Normalize(bat.PositionAt(arrive) - bat.PositionAt(arrive - 0.1));
                Assert.True(Vector2.Dot(travel, M9SArena.Direction(heading)) > 0.95f);
            }
        }

        [Fact]
        public void Pulse_circles_never_overlap_and_always_leave_a_close_gap()
        {
            var random = new Random(3);
            for (var round = 0; round < 300; round++)
            {
                var places = PulseData.Place(round % 2 == 0 ? PulseData.Few : PulseData.Many, random);
                foreach (var place in places)
                    Assert.True(places.Count(other => Vector2.Distance(place, other) < 9.99f) == 1 && M9SArena.Contains(place, M9SArenaShape.Circle));
                var from = M9SArena.Polar(random.NextDouble() * 7, random.NextDouble() * 12);
                var safe = PulseData.SafeSpot(from, places);
                Assert.NotNull(safe);
                Assert.All(places, place => Assert.True(Vector2.Distance(place, safe.Value) >= PulseData.Radius + 0.3f));
                Assert.True(Vector2.Distance(from, safe.Value) < 9, $"要走 {Vector2.Distance(from, safe.Value)} 公尺");
            }
        }

        public static IEnumerable<object[]> CoffinCases()
            => from round in new[] { 0, 1, 2, 3 } from left in new[] { true, false } from large in new[] { true, false }
               from saws in new[] { 0, 1, 2, 3 } from east in new[] { true, false } select new object[] { round, left, large, saws, east };

        [Theory]
        [MemberData(nameof(CoffinCases))]
        public void Half_moon_with_saws_always_has_two_reachable_spots(int round, bool left, bool large, int sawPattern, bool eastFirst)
        {
            // 第四次半月斬和第三次同位置，沒有電鋸。
            var place = Math.Min(round, 2);
            var shape = CoffinData.Shapes[place];
            var saws = round == 3 ? null : CoffinData.FirstSaws[sawPattern];
            var boss = CoffinData.BossSpot(place, eastFirst);
            var solution = CoffinData.Solve(new Vector2(100, 112), shape, boss.Position, boss.Heading, left, large, saws);
            Assert.NotNull(solution);
            var (first, second) = solution.Value;
            foreach (var (spot, cut, lanes) in new[] { (first, true, saws), (second, false, saws == null ? null : CoffinData.OtherSaws(saws)) })
            {
                Assert.True(M9SArena.Contains(spot, shape));
                var heading = CoffinData.CleaveHeading(boss.Heading, left, cut);
                var area = ActionArea.Cone(CoffinData.HalfMoonRadius, 180);
                Assert.False(area.Contains(spot, CoffinData.CleaveOrigin(boss.Position, heading, large), (float)heading));
                if (lanes != null)
                    Assert.All(lanes, lane => Assert.False(ActionArea.Rectangle(CoffinData.SawLength[place], CoffinData.LaneWidth)
                        .Contains(spot, new Vector2(CoffinData.LaneX[lane], CoffinData.SawOriginY(place)), 0)));
            }
            // 兩刀隔 3 秒，留 0.6 秒反應，隊員每秒走 6 公尺。
            Assert.True(Vector2.Distance(first, second) <= 2.3f * 6, $"{first} → {second}");
        }

        [Fact]
        public void Logged_half_moon_ids_and_sides_match()
        {
            Assert.Equal(new uint[] { 45943, 45944, 45947, 45948 }, new[]
            {
                CoffinData.CleaveAction(true, true, false), CoffinData.CleaveAction(true, false, false),
                CoffinData.CleaveAction(false, true, false), CoffinData.CleaveAction(false, false, false)
            });
            Assert.Equal(new uint[] { 45945, 45946, 45949, 45950 }, new[]
            {
                CoffinData.CleaveAction(true, true, true), CoffinData.CleaveAction(true, false, true),
                CoffinData.CleaveAction(false, true, true), CoffinData.CleaveAction(false, false, true)
            });
            // 面向北時左邊是西。
            Assert.True(M9SArena.Direction(CoffinData.CleaveHeading(Math.PI, true, true)).X < -0.9f);
        }

        public static IEnumerable<object[]> DrainCases()
            => from start in Enumerable.Range(0, 4) from clockwise in new[] { true, false } select new object[] { start, clockwise };

        [Theory]
        [MemberData(nameof(DrainCases))]
        public void Aether_drain_positions_avoid_fans_and_each_other(int start, bool clockwise)
        {
            // 被點名的人貼場邊，其他人在內側；兩種距離都要躲得過，也不能被旁邊的人的範圍打到。
            for (var step = 0; step < AetherDrainData.Steps; step++)
            {
                var fan = AetherDrainData.FanHeading(step, start, clockwise);
                foreach (var slot in Slots)
                    foreach (var edge in new[] { true, false })
                    {
                        var spot = AetherDrainData.StandPosition(slot, fan, edge);
                        foreach (var heading in new[] { fan, fan + Math.PI })
                            Assert.False(ActionArea.Cone(AetherDrainData.FanRadius, AetherDrainData.FanAngle).Contains(spot, M9SArena.Center, (float)heading));
                        // 離扇形邊緣至少 2.5 度，在 18 公尺處是 0.8 公尺；隊友站位的散佈約 0.2 公尺。
                        Assert.False(AetherDrainData.InFan(M9SArena.HeadingOf(spot), fan, 2.5));
                        if (edge)
                            foreach (var other in Slots.Where(other => other != slot))
                                foreach (var otherEdge in new[] { true, false })
                                    Assert.True(Vector2.Distance(spot, AetherDrainData.StandPosition(other, fan, otherEdge)) > AetherDrainData.SpreadRadius + 2 * Slack);
                    }
            }
        }

        [Fact]
        public void Center_is_safe_from_every_cross_when_nobody_misplaces()
        {
            // 分散時每個人站在哪一組扇形的閃避位置、十字的角度都是隨機的，全部窮舉。
            foreach (var start in Enumerable.Range(0, 4))
                foreach (var clockwise in new[] { true, false })
                    foreach (var step in Enumerable.Range(0, AetherDrainData.Steps))
                        foreach (var slot in Slots)
                            foreach (var heading in new[] { 0, Math.PI / 4 })
                            {
                                var place = AetherDrainData.StandPosition(slot, AetherDrainData.FanHeading(step, start, clockwise), true);
                                Assert.False(AetherDrainData.InCross(M9SArena.Center, place, heading, 1));
                                var group = new[] { (place, heading) };
                                Assert.All(AetherDrainData.SolveCrosses(M9SArena.Center, new[] { group, group, group, group }), spot => Assert.Equal(M9SArena.Center, spot));
                            }
        }

        [Fact]
        public void Misplaced_crosses_still_leave_a_reachable_safe_spot()
        {
            // 有一個人放在離場中 10 公尺的隨機位置，十字會蓋到場中。
            var random = new Random(1);
            var worst = 0f;
            for (var round = 0; round < 200; round++)
            {
                var start = random.Next(4);
                var clockwise = random.Next(2) == 0;
                var order = Slots.OrderBy(_ => random.Next()).ToArray();
                var bad = random.Next(8);
                var groups = Enumerable.Range(0, AetherDrainData.Steps).Select(step => order.Skip(step * 2).Take(2).Select(slot => (
                    slot == bad ? M9SArena.Polar(random.Next(8) * Math.PI / 4, 10)
                        : AetherDrainData.StandPosition(slot, AetherDrainData.FanHeading(Math.Min(step + 1, AetherDrainData.Steps - 1), start, clockwise), true),
                    random.Next(2) * Math.PI / 4)).ToArray()).ToArray();
                var path = AetherDrainData.SolveCrosses(M9SArena.Center, groups);
                Assert.NotNull(path);
                for (var step = 0; step < AetherDrainData.Steps; step++)
                {
                    foreach (var (center, heading) in groups[step])
                        Assert.False(ActionArea.Cross(AetherDrainData.CrossLength, AetherDrainData.CrossWidth)
                            .Contains(path[step], center, (float)heading));
                    if (step > 0)
                        worst = Math.Max(worst, Vector2.Distance(path[step - 1], path[step]));
                }
            }
            Assert.True(worst <= 1.75f * 6, $"最遠要走 {worst} 公尺");
        }

        [Fact]
        public void Sections_cover_the_schedule_in_order()
        {
            Assert.Equal(Enum.GetValues(typeof(M9SSection)).Length, M9SSchedule.SectionStarts.Length);
            Assert.Equal(M9SSchedule.SectionStarts.OrderBy(at => at), M9SSchedule.SectionStarts);
            var sections = Enum.GetValues(typeof(M9SSection)).Cast<M9SSection>().ToArray();
            Assert.Equal(M9SSchedule.AutosBetween(0, M9SSchedule.BattleEnd),
                sections.SelectMany(section => M9SSchedule.AutosBetween(M9SSchedule.StartOf(section), M9SSchedule.EndOf(section))));
            Assert.Equal(3, M9SSchedule.RainHits(0));
            Assert.Equal(4, M9SSchedule.RainHits(4));
        }

        [Fact]
        public void Saws_use_a_different_effect_each_round()
        {
            Assert.Equal(CoffinData.Rounds, CoffinData.SawMove.Select(item => item.Play).Distinct().Count());
            Assert.Equal(CoffinData.Rounds, CoffinData.SawPush.Select(item => item.Play).Distinct().Count());
            // 推出後要停在同一輪的位置。
            for (var round = 0; round < CoffinData.Rounds; round++)
                Assert.Equal(CoffinData.SawMove[round].Save, CoffinData.SawPush[round].Save);
        }

        [Fact]
        public void Only_removed_ground_makes_players_fall()
        {
            Assert.True(M9SArena.Falls(new Vector2(115, 100), M9SArenaShape.Narrow));
            Assert.True(M9SArena.Falls(new Vector2(115, 100), M9SArenaShape.Coffin2));
            Assert.False(M9SArena.Falls(new Vector2(100, 95), M9SArenaShape.Coffin2));
            Assert.False(M9SArena.Contains(new Vector2(100, 95), M9SArenaShape.Coffin2));
            Assert.False(M9SArena.Falls(new Vector2(118, 118), M9SArenaShape.Circle));
            Assert.True(M9SArena.Falls(new Vector2(121, 100), M9SArenaShape.Circle));
        }

        [Fact]
        public void Every_dialogue_line_plays_once()
        {
            Assert.Equal(Enumerable.Range(0, 25).Select(row => (uint)row), M9SSchedule.Dialogue.Select(line => line.Row).OrderBy(row => row));
            Assert.All(M9SSchedule.Dialogue, line => Assert.InRange(line.At, 0, M9SSchedule.BattleEnd));
        }

        /// <summary>首領釘在原地時用遠距離的普攻，會追坦克時用一般普攻〔FF Logs〕。</summary>
        [Fact]
        public void Boss_uses_ranged_autos_exactly_while_rooted()
        {
            bool Rooted(double at) => M9SSchedule.Rooted.Any(window => at >= window.From && at < window.To);
            foreach (var (at, action) in M9SSchedule.AutosBetween(0, M9SSchedule.BattleEnd))
                Assert.True(Rooted(at) == (action == M9SSchedule.RangedAutoAction), $"{at} 秒的普攻 {action}");
            Assert.Equal(M9SSchedule.Recenter.OrderBy(at => at), M9SSchedule.Recenter);
            Assert.All(M9SSchedule.Rooted, window => Assert.True(window.From < window.To));
        }

        [Fact]
        public void Finder_reports_when_nothing_is_safe()
        {
            Assert.Null(SafeSpotFinder.Nearest(Vector2.Zero, Vector2.Zero, 5, _ => false));
            Assert.Null(SafeSpotFinder.NearestPair(Vector2.Zero, Vector2.Zero, 5, _ => true, _ => false));
        }
    }
}
