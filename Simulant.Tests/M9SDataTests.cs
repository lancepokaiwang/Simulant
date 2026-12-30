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
    /// <summary>繁中服分支：登天鬥祭場零式第一層前半場的站位解法，窮舉所有隨機結果。</summary>
    public class M9SDataTests
    {
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        // 走位容許的誤差，和預設裡 Spot 的半徑相同。
        private const float Slack = 0.4f;

        public static IEnumerable<object[]> BatCases()
            => from log in new[] { 0, 1 } from turn in new[] { 0, 1, 2, 3 } select new object[] { log, turn };

        [Theory]
        [MemberData(nameof(BatCases))]
        public void Bat_solution_never_overlaps_any_blast(int log, int turn)
        {
            var bats = BatPatternData.Build(log, turn);
            Assert.Equal(BatPatternData.BatCount, bats.Length);
            var spots = BatPatternData.Solve(bats);
            Assert.NotNull(spots);

            var safe = BatPatternData.BlastRadius + 2 * Slack / 2;
            foreach (var slot in Slots)
            {
                Assert.True(M9SArena.Contains(spots[slot], M9SArenaShape.Square, 1) && M9SArena.Contains(spots[slot], M9SArenaShape.Circle, 1));
                Assert.True(Vector2.Distance(spots[slot], M9SArena.Center) > BatPatternData.StompRadius + Slack);
                // 內圈爆炸時全員都在引爆位置。
                AssertClearOfBats(spots[slot], 0);
                var retreat = BatPatternData.Retreat(slot, spots[slot]);
                if (BatPatternData.IsNear(slot))
                    AssertClearOfBats(retreat, 1);
                else
                    AssertClearOfBats(spots[slot], 1);
                AssertClearOfBats(retreat, 2);
            }

            // 近組引爆時全員在引爆位置；遠組引爆時近組已經在中間。
            foreach (var source in Slots.Where(BatPatternData.IsNear))
                foreach (var other in Slots.Where(slot => slot != source))
                    Assert.True(Vector2.Distance(spots[source], spots[other]) >= safe);
            foreach (var source in Slots.Where(slot => !BatPatternData.IsNear(slot)))
                foreach (var other in Slots.Where(slot => slot != source))
                    Assert.True(Vector2.Distance(spots[source], BatPatternData.IsNear(other)
                        ? BatPatternData.Retreat(other, spots[other]) : spots[other]) >= safe);

            void AssertClearOfBats(Vector2 position, int ring)
            {
                foreach (var bat in bats.Where(bat => bat.Ring == ring))
                    Assert.True(Vector2.Distance(position, bat.BlastPosition) >= safe,
                        $"圈 {ring} 距離 {Vector2.Distance(position, bat.BlastPosition)}");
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
        public void Ring_reaches_each_group_at_the_logged_time()
        {
            Assert.Equal(10.67, BatPatternData.NearBlast, 2);
            Assert.Equal(14.42, BatPatternData.FarBlast, 2);
        }

        public static IEnumerable<object[]> CoffinCases()
            => from round in new[] { 0, 1, 2, 3 } from left in new[] { true, false } from large in new[] { true, false }
               from saws in new[] { 0, 1, 2, 3 } select new object[] { round, left, large, saws };

        [Theory]
        [MemberData(nameof(CoffinCases))]
        public void Half_moon_with_saws_always_has_two_reachable_spots(int round, bool left, bool large, int sawPattern)
        {
            // 第四次半月斬和第三次同位置，沒有電鋸。
            var place = Math.Min(round, 2);
            var shape = CoffinData.Shapes[place];
            var saws = round == 3 ? null : CoffinData.FirstSaws[sawPattern];
            var boss = CoffinData.BossSpots[place];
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
            for (var step = 0; step < AetherDrainData.Steps; step++)
            {
                var fan = AetherDrainData.FanHeading(step, start, clockwise);
                var spots = Slots.Select(slot => AetherDrainData.StandPosition(slot, fan)).ToArray();
                foreach (var slot in Slots)
                {
                    foreach (var heading in new[] { fan, fan + Math.PI })
                        Assert.False(ActionArea.Cone(AetherDrainData.FanRadius, AetherDrainData.FanAngle)
                            .Contains(spots[slot], M9SArena.Center, (float)heading));
                    Assert.False(AetherDrainData.InFan(M9SArena.HeadingOf(spots[slot]), fan, 5));
                    foreach (var other in Slots.Where(other => other != slot))
                        Assert.True(Vector2.Distance(spots[slot], spots[other]) > AetherDrainData.SpreadRadius + 2 * Slack);
                }
            }
        }

        [Fact]
        public void Crosses_always_leave_a_reachable_safe_spot()
        {
            // 分散時每個人站在哪一組扇形的閃避位置、誰和誰一組、十字的角度都是隨機的。
            var random = new Random(1);
            var worst = 0f;
            for (var round = 0; round < 200; round++)
            {
                var start = random.Next(4);
                var clockwise = random.Next(2) == 0;
                var order = Slots.OrderBy(_ => random.Next()).ToArray();
                var groups = Enumerable.Range(0, AetherDrainData.Steps).Select(step => order.Skip(step * 2).Take(2).Select(slot => (
                    AetherDrainData.StandPosition(slot, AetherDrainData.FanHeading(Math.Min(step + 1, AetherDrainData.Steps - 1), start, clockwise)),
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
