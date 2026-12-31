using Simulant.Content.M12S.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class M12SDoorTests
    {
        private const float Speed = 6;
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        private static float Gap(Vector2 a, Vector2 b) => Vector2.Distance(a, b);
        private static bool Inside(Vector2 spot, float margin = 0.5f) => DoorData.Contains(DoorArena.Full, spot, margin);
        private static double Heading(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);
        private static bool InFan(Vector2 spot, Vector2 origin, double heading, float radius, float degrees)
            => Gap(spot, origin) <= radius && Math.Abs(Math.IEEERemainder(Heading(origin, spot) - heading, Math.PI * 2)) <= degrees * Math.PI / 360;
        private static float Along(Vector2 spot, Vector2 origin, double heading) => Vector2.Dot(spot - origin, new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)));
        private static float Across(Vector2 spot, Vector2 origin, double heading)
            => Math.Abs((spot - origin).X * (float)Math.Cos(heading) - (spot - origin).Y * (float)Math.Sin(heading));

        [Fact]
        public void Sections_are_ordered()
        {
            Assert.Equal(Enum.GetValues(typeof(DoorSection)).Length, DoorSchedule.SectionStarts.Length);
            for (var i = 1; i < DoorSchedule.SectionStarts.Length; i++)
                Assert.True(DoorSchedule.SectionStarts[i] > DoorSchedule.SectionStarts[i - 1]);
            Assert.True(DoorSchedule.BattleEnd > DoorSchedule.EnrageHit);
        }

        [Fact]
        public void Mortal_orbs_are_balanced_and_assigned_to_the_right_roles()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var orbs = DoorBranches.RollOrbs(new Random(seed));
                Assert.Equal(4, orbs.Count(orb => orb.West));
                Assert.Equal(2, orbs.Count(orb => orb.Purple));
                Assert.Single(orbs.Where(orb => orb.Purple).Select(orb => orb.West).Distinct());
                foreach (var swapped in new[] { true, false })
                {
                    var slots = DoorData.OrbSlots(orbs, swapped);
                    Assert.Equal(Slots, slots.OrderBy(slot => slot));
                    var purpleWest = orbs.First(orb => orb.Purple).West;
                    for (var i = 0; i < 8; i++)
                    {
                        Assert.True(!orbs[i].Purple || slots[i] < 2);
                        Assert.Equal(orbs[i].West == purpleWest, swapped ? new[] { 0, 1, 4, 5 }.Contains(slots[i]) : slots[i] < 4);
                    }
                }
            }
        }

        [Fact]
        public void Fixed_orb_spots_always_make_the_right_player_the_nearest()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var orbs = DoorBranches.RollOrbs(new Random(seed));
                foreach (var west in new[] { true, false })
                {
                    var side = orbs.Where(orb => orb.West == west).ToArray();
                    for (var round = 0; round < 4; round++)
                    {
                        var spots = Enumerable.Range(0, 4).Select(order => side[order].Round < round
                            ? DoorData.FixedOrbExit(west, order) : DoorData.FixedOrbSpot(west, order, side[0].Round < round)).ToArray();
                        var due = Enumerable.Range(0, 4).Where(order => side[order].Round == round).ToArray();
                        Assert.Equal(due, Enumerable.Range(0, 4).OrderBy(order => Gap(spots[order], DoorData.BossSpot)).Take(due.Length));
                        foreach (var order in due)
                            for (var other = 0; other < 4; other++)
                                Assert.True(other == order || Gap(spots[order], spots[other]) > DoorData.OrbRadius + 0.6f, $"{seed} 第 {round} 輪 {order} 打到 {other}：{Gap(spots[order], spots[other])}");
                        Assert.All(spots, spot => Assert.True(Inside(spot) && spot.X < 100 == west));
                    }
                }
            }
            foreach (var west in new[] { true, false })
                Assert.True((Gap(DoorData.FixedOrbSpot(west, 0), DoorData.FixedOrbVia(west)) + Gap(DoorData.FixedOrbVia(west), DoorData.FixedOrbExit(west, 0))) / 7.8 < 2.4);
        }

        [Fact]
        public void Orb_stands_make_the_intended_player_the_nearest()
        {
            foreach (var west in new[] { true, false })
            {
                Vector2 first = DoorData.OrbStand(west, false), second = DoorData.OrbStand(west, true);
                Assert.True(Gap(first, second) > DoorData.OrbRadius + 0.8f);
                Assert.True(Gap(first, DoorData.BossSpot) + 3 < Gap(second, DoorData.BossSpot));
                for (var i = 0; i < 4; i++)
                {
                    foreach (var other in new[] { DoorData.OrbQueue(west, i), DoorData.OrbExit(west, i) })
                    {
                        Assert.True(Inside(other));
                        Assert.True(Gap(other, first) > DoorData.OrbRadius + 0.8f);
                        Assert.True(Gap(other, DoorData.BossSpot) > Gap(second, DoorData.BossSpot) + 1);
                    }
                    // 同時兩顆時，前兩人都已經離開排隊的位置。
                    if (i >= 2)
                        Assert.True(Gap(DoorData.OrbQueue(west, i), second) > DoorData.OrbRadius + 0.8f);
                    Assert.True(Gap(DoorData.OrbExit(west, i), second) > DoorData.OrbRadius + 0.8f);
                }
                Assert.True(Gap(DoorData.OrbQueue(west, 0), first) / Speed < 2.2);
                Assert.True(Gap(DoorData.OrbQueue(west, 1), second) / Speed < 2.2);
            }
        }

        [Fact]
        public void Puddle_paths_step_out_of_the_previous_circle()
        {
            foreach (var path in new[] { DoorData.EarlyPath, DoorData.CrossPath, DoorData.SaltirePath })
                for (var i = 0; i < path.Length; i++)
                {
                    Assert.True(DoorData.Contains(path == DoorData.CrossPath ? DoorArena.Cross : path == DoorData.SaltirePath ? DoorArena.Saltire : DoorArena.Full, path[i], 0.5f), $"{path[i]}");
                    if (i > 0)
                        Assert.InRange(Gap(path[i], path[i - 1]), DoorData.PuddleRadius + 0.5f, Speed * 1.6f);
                    if (i > 1)
                        Assert.True(Gap(path[i], path[i - 2]) > DoorData.PuddleRadius + 0.5f);
                }
        }

        [Fact]
        public void Early_spreads_do_not_overlap_and_the_waves_miss_everyone()
        {
            foreach (var west in new[] { true, false })
            {
                var spots = Slots.Select(slot => DoorData.EarlySpot(west, slot < 4, slot % 4)).ToArray();
                foreach (var spot in spots)
                {
                    Assert.True(Inside(spot));
                    Assert.False(InFan(spot, DoorData.FeralOrigin(west), DoorData.FeralHeading(west), DoorData.FeralLength, DoorData.FeralDegrees + 6), $"{spot}");
                    Assert.True(Gap(spot, DoorData.EarlyPath[3]) > DoorData.PuddleRadius + 0.5f || Gap(spot, DoorData.EarlyPath[3]) / Speed < 2);
                }
                for (var i = 0; i < 8; i++)
                    for (var j = 0; j < 8; j++)
                    {
                        if (i == j)
                            continue;
                        if (i < 4)
                            Assert.True(Gap(spots[i], spots[j]) > DoorData.SpreadRadius + 0.6f, $"{i} {j}");
                        Assert.False(InFan(spots[j], spots[i], DoorData.EarlyWave(west, i < 4, i % 4), DoorData.WaveLength, DoorData.WaveDegrees + 10), $"{west} {i} {j}");
                    }
                Assert.True(Gap(spots[4], spots[7]) < DoorData.SpreadRadius - 1);
            }
        }

        [Fact]
        public void Flesh_safe_spots_are_safe()
        {
            for (var flesh = 0; flesh < 2; flesh++)
            {
                foreach (var west in new[] { true, false })
                    Check(DoorData.EarlySafe(flesh, west), DoorData.EarlyFlesh[flesh]);
                foreach (var slot in Slots)
                    Check(DoorData.FinalFleshSafe(flesh, slot), DoorData.FinalFlesh[flesh]);
            }
            foreach (var east in new[] { true, false })
            {
                for (var i = 0; i < 4; i++)
                {
                    Check(DoorData.SlaughterSpread(east, i), DoorData.SlaughterFlesh(east));
                    for (var j = 0; j < i; j++)
                        Assert.True(Gap(DoorData.SlaughterSpread(east, i), DoorData.SlaughterSpread(east, j)) > DoorData.SpreadRadius + 0.5f, $"{east} {i} {j}");
                    Assert.True(Gap(DoorData.SlaughterSpread(east, i), DoorData.SlaughterStack(east)) > DoorData.SpreadRadius * 2);
                }
                Check(DoorData.SlaughterStack(east), DoorData.SlaughterFlesh(east));
            }

            void Check(Vector2 spot, Vector2[] flesh)
            {
                Assert.True(Inside(spot), $"{spot}");
                foreach (var center in flesh)
                    Assert.True(Gap(spot, center) > DoorData.FleshRadius + 0.3f, $"{spot} {center} {Gap(spot, center)}");
            }
        }

        [Fact]
        public void Tethers_break_inside_the_window()
        {
            for (var gap = 0; gap < 4; gap++)
            {
                Vector2 alpha = DoorData.AlphaOut(gap), beta = DoorData.BetaPull(gap);
                Assert.True(Inside(alpha, 0.4f));
                Assert.True(Gap(alpha, beta) > DoorData.MiddleBreak + 2);
                Assert.True(Gap(alpha, DoorData.Center) > DoorData.CoilOuter + 0.6f);
                Assert.True(Gap(beta, DoorData.Center) < DoorData.CoilInner - 1);
                // 連線塔只能一個人踩，留在場中的人不能站在裡面。
                Assert.True(Gap(beta, DoorData.Center) > DoorData.TowerRadius + 1.5f);
                // 跑出去的路在蛻鱗判定之前走完。
                Assert.True(Gap(alpha, DoorData.Center) / Speed < DoorSchedule.Slough[2] - DoorSchedule.MiddleTether[0] - 0.7);
            }
            for (var type = 0; type < 4; type++)
            {
                var towers = DoorData.FieldTowers[type];
                Assert.True(Gap(towers[0], DoorData.Center) < DoorData.CoilInner - DoorData.TowerRadius);
                Assert.True(Gap(towers[2], DoorData.Center) > DoorData.CoilOuter + DoorData.TowerRadius);
            }
        }

        [Fact]
        public void Alphas_reach_the_outer_towers_in_time()
        {
            for (var type = 0; type < 4; type++)
                for (var start = 0; start < 4; start++)
                    for (var pair = 0; pair < 2; pair++)
                    {
                        Vector2 from = DoorData.AlphaOut(DoorData.GapOfPair(start, pair)), to = DoorData.FieldTowers[type][pair + 2];
                        var path = DoorData.OuterPath(from, to);
                        var previous = from;
                        foreach (var spot in path.Concat(new[] { to }))
                        {
                            for (var step = 0; step <= 20; step++)
                                Assert.True(Gap(Vector2.Lerp(previous, spot, step / 20f), DoorData.Center) > DoorData.CoilOuter + 0.3f);
                            previous = spot;
                        }
                        // 一律順時針。最遠要繞 300 度以上，要開衝刺（每秒 7.8 公尺）才到得了。
                        double Clockwise(Vector2 spot) => Math.Atan2(spot.X - 100, 100 - spot.Y);
                        previous = from;
                        foreach (var spot in path.Concat(new[] { to }))
                        {
                            Assert.InRange(Math.IEEERemainder(Clockwise(spot) - Clockwise(previous), Math.PI * 2), 0, Math.PI / 4);
                            previous = spot;
                        }
                        var available = DoorSchedule.FieldTower[pair + 2] - DoorSchedule.MiddleTether[pair] - 3.4 - 0.5;
                        Assert.True(DoorData.Length(from, path, to) / 7.8 < available, $"{type} {start} {pair} {DoorData.Length(from, path, to)}");
                    }
        }

        [Fact]
        public void Platform_spots_are_safe_and_the_towers_land_on_a_partner()
        {
            foreach (var cardinal in new[] { true, false })
            {
                var arena = cardinal ? DoorArena.CardinalPlatforms : DoorArena.DiagonalPlatforms;
                var spots = Slots.Select(i => DoorData.PlatformSpot(cardinal, i < 4, i % 4)).ToArray();
                foreach (var spot in spots)
                {
                    Assert.True(DoorData.Contains(arena, spot, 0.5f), $"{spot}");
                    foreach (var (from, to, _) in DoorData.FloorSnakes(cardinal))
                        Assert.True(Gap(spot, from) > 2.8 && Gap(spot, to) > 2.8, $"{spot} {from} {to}");
                    foreach (var (origin, width) in cardinal ? DoorData.CardinalQuakes : DoorData.DiagonalQuakes)
                        Assert.False(spot.Y >= origin.Y && spot.Y <= origin.Y + 10 && Math.Abs(spot.X - origin.X) <= width / 2, $"{spot} {origin}");
                }
                for (var i = 0; i < 8; i++)
                    for (var j = 0; j < i; j++)
                        Assert.True(Gap(spots[i], spots[j]) > DoorData.LateRadius + 0.2f, $"{i} {j} {Gap(spots[i], spots[j])}");
                var towers = Slots.Select(i => spots[i] + DoorData.Launch[i % 4]).ToArray();
                foreach (var spot in spots)
                    Assert.Equal(1, towers.Count(tower => Gap(tower, spot) < DoorData.TowerRadius - 1));
            }
        }

        [Fact]
        public void Heads_bite_the_tanks_and_drops_do_not_overlap()
        {
            foreach (var cross in new[] { true, false })
            {
                var arena = cross ? DoorArena.Cross : DoorArena.Saltire;
                var spots = Slots.Select(slot => DoorData.BusterSpot(cross, slot)).ToArray();
                foreach (var west in new[] { true, false })
                {
                    var head = DoorData.Head(cross, west);
                    Assert.Equal(west ? 0 : 1, Slots.OrderBy(slot => Gap(spots[slot], head)).First());
                    var heading = Heading(head, spots[west ? 0 : 1]);
                    foreach (var slot in Slots.Where(slot => slot > 1))
                        Assert.False(Along(spots[slot], head, heading) >= 0 && Across(spots[slot], head, heading) <= 6, $"{cross} {west} {slot}");
                }
                var drops = Slots.Select(slot => DoorData.DropSpot(cross, slot)).ToArray();
                var targets = new[] { true, false }.SelectMany(west => Slots.OrderByDescending(slot => Gap(drops[slot], DoorData.Head(cross, west))).Take(3)).ToArray();
                Assert.Equal(new[] { 2, 3, 4, 5, 6, 7 }, targets.OrderBy(slot => slot));
                foreach (var slot in Slots)
                {
                    Assert.True(DoorData.Contains(arena, spots[slot], 0.4f), $"{spots[slot]}");
                    Assert.True(DoorData.Contains(arena, drops[slot], 0.3f), $"{drops[slot]}");
                    Assert.True(Gap(spots[slot], drops[slot]) / Speed < 1.75, $"{slot} {Gap(spots[slot], drops[slot])}");
                    foreach (var target in targets.Where(target => target != slot))
                        Assert.True(Gap(drops[slot], drops[target]) > DoorData.PuddleRadius + 0.5f);
                }
            }
        }

        [Fact]
        public void Final_spots_split_between_the_snake_and_safety()
        {
            foreach (var west in new[] { true, false })
            {
                var spots = Slots.Select(i => DoorData.FinalSpot(west, i < 4, i % 4)).ToArray();
                for (var i = 0; i < 8; i++)
                {
                    foreach (var arena in new[] { DoorArena.Cross, DoorArena.Saltire })
                        Assert.True(DoorData.Contains(arena, spots[i], 0.3f), $"{arena} {spots[i]}");
                    Assert.Equal(i < 4, InFan(spots[i], DoorData.FeralOrigin(west), DoorData.FeralHeading(west), DoorData.FeralLength, DoorData.FeralDegrees + (i < 4 ? -6 : 6)));
                    for (var j = 0; j < i; j++)
                        Assert.True(Gap(spots[i], spots[j]) > DoorData.SpreadRadius + 0.6f, $"{i} {j}");
                }
            }
            for (var i = 0; i < 4; i++)
                for (var j = 4; j < 8; j++)
                    Assert.True(Gap(DoorData.FinalPull(i), DoorData.FinalPull(j)) > DoorData.FinalBreak + 5);
        }

        [Fact]
        public void Claws_push_into_the_arena()
        {
            foreach (var west in new[] { true, false })
            {
                Vector2 stand = DoorData.ClawStand(west), claw = DoorData.Claw(west);
                var land = stand + Vector2.Normalize(stand - claw) * DoorData.ClawDistance;
                Assert.True(Inside(land, 3), $"{land}");
                Assert.True(Gap(land, DoorData.ClawStand(!west)) / Speed < DoorSchedule.SecondHand - DoorSchedule.FirstHand - 2.4, $"{Gap(land, DoorData.ClawStand(!west))}");
            }
        }

        private static Vector2[] FullPath(DoorArena arena, Vector2 from, Vector2 to)
        {
            var path = new[] { from }.Concat(DoorData.Route(arena, from, to)).Concat(new[] { to }).ToArray();
            for (var i = 1; i < path.Length; i++)
                for (var step = 0; step <= 40; step++)
                    Assert.True(DoorData.Contains(arena, Vector2.Lerp(path[i - 1], path[i], step / 40f), 0.1f), $"{arena} {from} 到 {to} 會走進洞裡（{path[i - 1]} 到 {path[i]}）");
            return path;
        }

        private static Vector2 Along(Vector2[] path, double meters)
        {
            for (var i = 1; i < path.Length; i++)
            {
                var length = Gap(path[i - 1], path[i]);
                if (meters <= length)
                    return length < 0.01f ? path[i] : Vector2.Lerp(path[i - 1], path[i], (float)(meters / length));
                meters -= length;
            }
            return path[path.Length - 1];
        }

        [Fact]
        public void Late_players_always_find_a_way_around_the_holes()
        {
            foreach (var cross in new[] { true, false })
            {
                var arena = cross ? DoorArena.Cross : DoorArena.Saltire;
                foreach (var slot in Slots)
                {
                    for (var side = 0; side < 4; side++)
                        FullPath(arena, DoorData.PlatformSpot(cross, slot < 4, side), DoorData.BusterSpot(cross, slot));
                    FullPath(arena, DoorData.BusterSpot(cross, slot), DoorData.DropSpot(cross, slot));
                    FullPath(arena, DoorData.DropSpot(cross, slot), DoorData.Center + new Vector2((slot % 4 - 1.5f) * 2, slot < 4 ? -1.5f : 1.5f));
                }
            }
        }

        [Fact]
        public void Final_players_leave_the_last_puddles_without_stepping_back_in()
        {
            const float speed = 6;
            foreach (var cross in new[] { true, false })
            {
                var arena = cross ? DoorArena.Cross : DoorArena.Saltire;
                var puddle = (cross ? DoorData.CrossPath : DoorData.SaltirePath)[4];
                double leave = DoorSchedule.FinalPuddles[3] + DoorSchedule.PuddleCast + 0.1, land = DoorSchedule.FinalPuddles[4] + DoorSchedule.PuddleCast;
                foreach (var west in new[] { true, false })
                    foreach (var rotting in new[] { true, false })
                        for (var order = 0; order < 4; order++)
                        {
                            var goal = DoorData.FinalSpot(west, rotting, order);
                            var beside = DoorData.BesidePuddle(arena, puddle, goal);
                            var now = Along(FullPath(arena, puddle, beside), (land - leave - 0.4) * speed);
                            Assert.True(Gap(now, puddle) > DoorData.PuddleRadius + 0.3f, $"{arena} {goal} 第五圈落地時在 {now}");
                            var path = FullPath(arena, beside, goal);
                            Assert.True(Gap(Along(path, (DoorSchedule.FinalFeralHit - land - 0.9) * speed), goal) < 0.1f, $"{goal} 來不及");
                        }
            }
        }

        [Fact]
        public void Early_players_wait_for_the_third_puddle_and_still_leave_the_fourth()
        {
            double leave = DoorSchedule.EarlyPuddles[2] + DoorSchedule.PuddleCast + 0.1, land = DoorSchedule.EarlyPuddles[3] + DoorSchedule.PuddleCast;
            Assert.True(Gap(DoorData.EarlyPath[2], DoorData.EarlyPath[3]) > DoorData.PuddleRadius + 0.3f);
            foreach (var west in new[] { true, false })
                foreach (var spreads in new[] { true, false })
                    for (var order = 0; order < 4; order++)
                    {
                        var goal = DoorData.EarlySpot(west, spreads, order);
                        Assert.True(Gap(Along(new[] { DoorData.EarlyPath[3], goal }, (land - leave - 0.4) * 6), DoorData.EarlyPath[3]) > DoorData.PuddleRadius + 0.3f, $"{goal}");
                        Assert.True(Gap(DoorData.EarlyPath[3], goal) < (DoorSchedule.FeralHit - leave - 1) * 6);
                    }
        }

        /// <summary>末期四對連線從場中往外拉，先斷的人炸到旁邊的隊友就會失誤：斷的那一刻相鄰兩人要離得夠遠。</summary>
        [Fact]
        public void Final_tethers_break_far_enough_from_neighbours()
        {
            for (var support = 0; support < 4; support++)
                for (var dps = 4; dps < 8; dps++)
                {
                    System.Numerics.Vector2 At(int slot, float part) => System.Numerics.Vector2.Lerp(DoorData.FinalGather(slot), DoorData.FinalPull(slot), part);
                    var broken = Enumerable.Range(0, 101).Select(i => i / 100f).First(part => System.Numerics.Vector2.Distance(At(support, part), At(dps, part)) >= DoorData.FinalBreak);
                    foreach (var center in new[] { support, dps })
                        foreach (var other in Enumerable.Range(center < 4 ? 0 : 4, 4).Where(slot => slot != center))
                            Assert.True(System.Numerics.Vector2.Distance(At(center, broken), At(other, broken)) > DoorData.BreakRadius + 1, $"{support}-{dps} 斷線時 {center} 炸到 {other}");
                }
        }
    }
}
