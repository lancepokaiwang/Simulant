using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Content.M9S.Data;
using Simulant.Simulation.Geometry;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>繁中服分支：阿卡狄亞零式登天鬥技場 重量級1 後半場的站位解法，窮舉所有隨機結果。</summary>
    public class M9SSecondHalfTests
    {
        private const float Slack = 0.4f;

        public static IEnumerable<object[]> FlailPatterns() => Enumerable.Range(0, FlailData.Patterns).Select(pattern => new object[] { pattern });

        [Theory]
        [MemberData(nameof(FlailPatterns))]
        public void Flail_routes_avoid_every_hit_and_reach_the_towers(int pattern)
        {
            var waves = FlailData.Build(pattern);
            var routes = FlailData.Solve(pattern);
            for (var slot = 0; slot < 8; slot++)
            {
                foreach (var stop in routes[slot])
                    Assert.True(M9SArena.Contains(stop.Position, M9SArenaShape.Narrow, 0.9f));
                for (var hit = 0; hit < FlailData.SawHits; hit++)
                {
                    var time = FlailData.SawFirst + hit * FlailData.SawInterval;
                    // 隊友收到指令後晚一點才動也要躲得過。
                    foreach (var delay in new[] { 0, 0.15, 0.3 })
                    {
                        var position = PositionAt(routes[slot], time - delay);
                        foreach (var saw in FlailData.Saws)
                        {
                            var (origin, heading) = saw.At(time);
                            Assert.False(ActionArea.Rectangle(saw.Length, FlailData.SawWidth).Contains(position, origin, (float)heading),
                                $"{slot} 在 {time:0.00} 秒站在 {position}，被 {origin} 的電鋸打到");
                        }
                    }
                }
                for (var wave = 0; wave < FlailData.Waves; wave++)
                {
                    var hit = M9SSchedule.TowerHit[wave];
                    var position = PositionAt(routes[slot], hit);
                    if (slot < 2)
                        Assert.True(Vector2.Distance(position, waves[wave].Tower(slot)) < FlailData.TowerRadius - Slack, $"{slot} 第 {wave} 波站在 {position}：{string.Join(" ", routes[slot].Where(stop => Math.Abs(stop.Depart - hit) < 8).Select(stop => $"{stop.Depart}{stop.Position}"))}");
                    else
                        Assert.True(Vector2.Distance(position, waves[wave].North) > FlailData.TowerRadius + 0.2f
                            && Vector2.Distance(position, waves[wave].South) > FlailData.TowerRadius + 0.2f, $"{slot} 第 {wave} 波誤踩塔 {position}");
                    for (var time = hit; time < FlailData.DoornailDown[wave]; time += 0.1)
                        Assert.True(Vector2.Distance(PositionAt(routes[slot], time), waves[wave].Doornail) > FlailData.LeakRadius(wave, time), $"{slot} 在 {time:0.00} 秒踩到漏電 {PositionAt(routes[slot], time)}");
                }
            }
        }

        private static Vector2 PositionAt(FlailData.Stop[] stops, double time)
        {
            var position = stops[0].Position;
            for (var i = 1; i < stops.Length && stops[i].Depart <= time; i++)
            {
                var end = i + 1 < stops.Length ? Math.Min(time, stops[i + 1].Depart) : time;
                var travel = stops[i].Position - position;
                var part = Math.Min(1, (float)(end - stops[i].Depart) * 6 / travel.Length());
                position += travel * part;
            }
            return position;
        }

        [Fact]
        public void Flail_saws_follow_the_recorded_positions()
        {
            AssertNear(FlailData.Saws[0], 298.71, new Vector2(107.5f, 104.5f));
            AssertNear(FlailData.Saws[0], 313.7, new Vector2(102.5f, 97.5f));
            AssertNear(FlailData.Saws[0], 344.7, new Vector2(102.5f, 98.7f));
            AssertNear(FlailData.Saws[2], 293.36, new Vector2(105.3f, 110));
            AssertNear(FlailData.Saws[2], 311.3, new Vector2(107.5f, 110));
            AssertNear(FlailData.Saws[3], 304.86, new Vector2(114.9f, 90));

            void AssertNear(FlailData.Saw saw, double time, Vector2 logged)
                => Assert.True(Vector2.Distance(saw.At(time).Position, logged) < 4, $"{time}：{saw.At(time).Position}");
        }

        [Fact]
        public void Flail_places_match_the_map_effect_slots()
        {
            Assert.Equal(0u, FlailData.PlaceOf(new Vector2(95, 84)));
            Assert.Equal(3u, FlailData.PlaceOf(new Vector2(95, 116)));
            Assert.Equal(4u, FlailData.PlaceOf(new Vector2(105, 84)));
            foreach (var pattern in Enumerable.Range(0, FlailData.Patterns))
                foreach (var wave in FlailData.Build(pattern))
                    Assert.Equal(3, new[] { wave.Doornail, wave.North, wave.South }.Select(FlailData.PlaceOf).Where(place => place < 8).Distinct().Count());
        }

        public static IEnumerable<object[]> Turns() => Enumerable.Range(0, CellData.Patterns).Select(turn => new object[] { turn });

        [Theory]
        [MemberData(nameof(Turns))]
        public void Cell_spots_hit_only_the_intended_people(int turn)
        {
            var sets = CellData.Build(turn);
            Assert.Equal(Enumerable.Range(0, 8), sets.SelectMany(set => set).OrderBy(place => place));
            for (var set = 0; set < CellData.Sets; set++)
            {
                Assert.Equal(Enumerable.Range(0, 8).Where(slot => CellData.IsOnTowers(slot, set)),
                    Enumerable.Range(0, 4).Select(order => CellData.SlotOf(set, order)));
                var places = sets[set];
                var spots = Enumerable.Range(0, 8).Select(slot => CellData.IsOnTowers(slot, set)
                    ? CellData.TowerSpot(places, slot / 2) : CellData.SonicSpot(places, slot, false)).ToArray();
                for (var order = 0; order < CellData.PerSet; order++)
                    Assert.True(Vector2.Distance(CellData.TowerSpot(places, order), CellData.Tower(places[order])) < CellData.TowerRadius - 1);
                // 不會四正或四斜，也不會連續三個〔攻略：MMW〕。
                Assert.False(places.All(place => place % 2 == places[0] % 2));
                Assert.DoesNotContain(places, place => places.Contains((place + 1) % 8) && places.Contains((place + 2) % 8));
                var tank = 1 - set;
                Assert.Equal(new[] { tank }, Hit(spots, tank, CellData.WideCone));
                Assert.Equal(new[] { tank + 2 }, Hit(spots, tank + 2, CellData.NarrowCone));
                Assert.Equal(new[] { tank + 4, tank + 6 }, Hit(spots, tank + 4, CellData.NarrowCone));

                foreach (var slot in Enumerable.Range(0, 8).Where(slot => !CellData.IsOnTowers(slot, set)))
                    spots[slot] = CellData.SonicSpot(places, slot, true);
                Assert.Equal(new[] { tank, tank + 2, tank + 4, tank + 6 }, Hit(spots, tank, CellData.WideCone));
            }
        }

        private static int[] Hit(Vector2[] spots, int target, float angle)
            => Enumerable.Range(0, 8).Where(slot => ActionArea.Cone(CellData.ConeLength, angle)
                .Contains(spots[slot], M9SArena.Center, (float)M9SArena.HeadingOf(spots[target]))).ToArray();

        [Fact]
        public void First_cells_match_the_log()
        {
            var sets = CellData.Build(0);
            Assert.True(Vector2.Distance(CellData.Tower(sets[0][0]), new Vector2(108.5f, 91.5f)) < 0.1f);
            Assert.True(Vector2.Distance(CellData.Tower(sets[1][3]), new Vector2(88, 100)) < 0.1f);
            Assert.Equal(247.5, CellData.WideGap(sets[0]));
            // 三場紀錄的第一組塔都排得出來。
            foreach (var logged in new[] { new[] { 1, 3, 4, 7 }, new[] { 1, 2, 4, 7 }, new[] { 1, 4, 6, 7 } })
                Assert.Contains(Enumerable.Range(0, CellData.Patterns), pattern => CellData.Build(pattern)[0].SequenceEqual(logged));
            Assert.Equal(CellData.Patterns, Enumerable.Range(0, CellData.Patterns).Select(CellData.FirstSetName).Distinct().Count());
        }

        /// <summary>攻略圖：塔在北、東南、西南、西北時，十二點是東偏北，補師在西，輸出在南〔攻略：MMW〕。</summary>
        [Fact]
        public void Spread_sonic_puts_healers_left_and_damage_right()
        {
            var places = new[] { 0, 3, 5, 7 };
            Assert.Contains(Enumerable.Range(0, CellData.Patterns), pattern => CellData.Build(pattern).Any(set => set.SequenceEqual(places)));
            Assert.Equal(67.5, CellData.WideGap(places));
            Assert.Equal(270, CellData.SpreadGap(places, 3));
            Assert.Equal(180, CellData.SpreadGap(places, 5));
        }

        public static IEnumerable<object[]> ScratchCases()
            => from start in new[] { 0, 90, 180, 270 } from direction in new[] { 1, -1 } from shifted in new[] { false, true }
               select new object[] { start, direction, shifted };

        [Theory]
        [MemberData(nameof(ScratchCases))]
        public void Scratch_path_is_safe_and_stays_near_the_bat(int start, int direction, bool shifted)
        {
            var path = DeathmatchData.Solve(start, direction, shifted);
            Assert.NotNull(path);
            for (var time = DeathmatchData.HitAt(0) - 0.5; time < DeathmatchData.HitAt(4) + 0.1; time += 0.05)
                Assert.True(Vector2.Distance(ScratchPosition(path, time), DeathmatchData.BatPosition(start, direction, time)) < DeathmatchData.TetherLimit - 0.3f,
                    $"{time:0.00} 秒離蝙蝠 {Vector2.Distance(ScratchPosition(path, time), DeathmatchData.BatPosition(start, direction, time)):0.0} 公尺");
            AssertSafe(path, shifted);

            // 爆炸時：自己的蝙蝠放圓形或月環都站得住，也躲得過正對面那一隻。
            var own = CellData.At(start + 180, DeathmatchData.BatDistance);
            var other = CellData.At(start, DeathmatchData.BatDistance);
            var circle = ActionArea.Circle(DeathmatchData.CircleRadius);
            var donut = ActionArea.Donut(DeathmatchData.DonutInner, DeathmatchData.DonutOuter);
            var nearCircle = DeathmatchData.BurstSpot(start + 180, false);
            Assert.False(circle.Contains(nearCircle, own, 0) || donut.Contains(nearCircle, other, 0));
            Assert.True(Vector2.Distance(nearCircle, own) < DeathmatchData.TetherLimit - Slack);
            var nearDonut = DeathmatchData.BurstSpot(start + 180, true);
            Assert.False(donut.Contains(nearDonut, own, 0) || circle.Contains(nearDonut, other, 0));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Final_scratch_has_a_path_without_bats(bool shifted) => AssertSafe(DeathmatchData.Solve(180, null, shifted), shifted);

        private static void AssertSafe(double[] path, bool shifted)
        {
            for (var index = 0; index < DeathmatchData.Scratches; index++)
            {
                var spot = CellData.At(path[index], DeathmatchData.StandDistance);
                Assert.Equal(path[index] % 360, DeathmatchData.Bearing(spot), 2);
                Assert.False(DeathmatchData.InCone(spot, DeathmatchData.ConeOffset(index, shifted), Slack));
                for (var cone = 0; cone < DeathmatchData.Cones; cone++)
                    Assert.False(ActionArea.Cone(DeathmatchData.ConeLength, DeathmatchData.ConeAngle).Contains(spot, M9SArena.Center,
                        (float)(Math.PI - (DeathmatchData.ConeOffset(index, shifted) + cone * 45) * Math.PI / 180)));
            }
        }

        private static Vector2 ScratchPosition(double[] path, double time)
        {
            var position = CellData.At(path[0], DeathmatchData.StandDistance);
            for (var index = 1; index < path.Length; index++)
            {
                var elapsed = time - DeathmatchData.HitAt(index - 1) - 0.15;
                if (elapsed <= 0)
                    break;
                var travel = CellData.At(path[index], DeathmatchData.StandDistance) - position;
                position += travel * Math.Min(1, (float)elapsed * 6 / travel.Length());
            }
            return position;
        }

        [Fact]
        public void Section_start_states_follow_the_battle()
        {
            Assert.Equal(M9SArenaShape.Circle, M9SSchedule.ShapeAt(M9SSection.SecondBats));
            Assert.Equal(M9SArenaShape.Square, M9SSchedule.ShapeAt(M9SSection.Flails));
            Assert.Equal(M9SArenaShape.Circle, M9SSchedule.ShapeAt(M9SSection.HellInACell));
            Assert.Equal(0, M9SSchedule.SatietyAt(M9SSection.MassSlaughter));
            Assert.Equal(4, M9SSchedule.SatietyAt(M9SSection.SecondSlaughter));
            Assert.Equal(8, M9SSchedule.SatietyAt(M9SSection.HellInACell));
            Assert.Equal(M9SSchedule.FrontHalfEnd, M9SSchedule.StartOf(M9SSection.Flails));
            Assert.Equal(Enumerable.Range(0, 25), M9SSchedule.Dialogue.Select(line => (int)line.Row).OrderBy(row => row));
        }

        [Fact]
        public void Coffinmaker_advance_stops_at_the_new_north_edge()
        {
            // 紀錄中第一次前進時有人站在 y=91 沒被打到。
            for (var round = 0; round < CoffinData.Rounds; round++)
                Assert.Equal(M9SArena.NorthEdge(CoffinData.Shapes[round]), CoffinData.AdvanceOriginY[round] + CoffinData.AdvanceLength);
        }
    }
}
