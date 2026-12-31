using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class M11SDataTests
    {
        private const float Speed = 6;
        private static float Gap(Vector2 a, Vector2 b) => Vector2.Distance(a, b);
        private static bool Inside(Vector2 spot, float margin = 0.8f) => Math.Abs(spot.X - 100) <= 20 - margin && Math.Abs(spot.Y - 100) <= 20 - margin;

        [Fact]
        public void Sections_are_ordered()
        {
            Assert.Equal(Enum.GetValues(typeof(M11SSection)).Length, M11SSchedule.SectionStarts.Length);
            for (var i = 1; i < M11SSchedule.SectionStarts.Length; i++)
                Assert.True(M11SSchedule.SectionStarts[i] > M11SSchedule.SectionStarts[i - 1]);
            Assert.True(M11SSchedule.BattleEnd > M11SSchedule.EnrageHit);
        }

        [Fact]
        public void Weapon_stands_are_safe_and_reachable()
        {
            for (var seed = 0; seed < 400; seed++)
            {
                var rolled = M11SBranches.Roll(new Random(seed));
                for (var set = 0; set < 3; set++)
                {
                    var from = WeaponData.Center;
                    Vector2[] before = null;
                    for (var i = 0; i < rolled.Weapons[set].Length; i++)
                    {
                        var kind = rolled.Weapons[set][i];
                        var weapon = rolled.Positions[set][i];
                        var heading = WeaponData.Heading(from, weapon);
                        var stands = Enumerable.Range(0, 8).Select(slot => WeaponData.Stand(kind, weapon, heading, slot)).ToArray();
                        for (var slot = 0; slot < 8; slot++)
                        {
                            Assert.True(Inside(stands[slot], 0.5f), $"{seed} {set} {i} {kind} {stands[slot]}");
                            Assert.False(WeaponData.Hits(kind, weapon, heading, stands[slot]), $"{kind} 打到 {slot}");
                            for (var vortex = 2; set == 2 && vortex < i; vortex++)
                                Assert.True(Gap(stands[slot], rolled.Positions[2][vortex]) > 4.8, $"{i} {kind} 踩到第 {vortex} 個漩渦");
                            // 上一把的範圍打完到下一把的隊伍機制有 4.93 秒，留 0.48 秒。
                            if (before != null)
                                Assert.True(Gap(before[slot], stands[slot]) / Speed < 4.45, $"{set} {i} {kind} {rolled.Weapons[set][i - 1]} {slot} 來不及 {Gap(before[slot], stands[slot]) / Speed}");
                        }
                        if (kind == WeaponKind.Scythe)
                            for (var slot = 0; slot < 8; slot++)
                            {
                                var mine = WeaponData.Heading(weapon, stands[slot]);
                                Assert.Equal(1, stands.Count(other => Math.Abs(Math.IEEERemainder(WeaponData.Heading(weapon, other) - mine, Math.PI * 2)) < 15.5 * Math.PI / 180));
                            }
                        before = stands;
                        from = weapon;
                    }
                }
            }
        }

        [Fact]
        public void Gust_pairs_do_not_overlap()
        {
            for (var a = 0; a < 8; a++)
            {
                var spot = WeaponData.Gust(a);
                Assert.True(Inside(spot, 0.5f));
                var nearest = Enumerable.Range(2, 4).OrderBy(i => Gap(WeaponData.Ultimate[i], spot)).First();
                Assert.True(Enumerable.Range(2, 4).All(i => Gap(WeaponData.Ultimate[i], spot) > 5));
                var heading = WeaponData.Heading(WeaponData.Ultimate[nearest], spot);
                for (var b = 0; b < 8; b++)
                    if (b != a)
                        Assert.True(Math.Abs(Math.IEEERemainder(WeaponData.Heading(WeaponData.Ultimate[nearest], WeaponData.Gust(b)) - heading, Math.PI * 2)) > 47 * Math.PI / 180, $"{a} 打到 {b}");
            }
        }

        [Fact]
        public void Cometite_trails_are_walkable()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var spots = Enumerable.Range(0, 3).Select(round => WeaponData.Cometite(slot, round)).ToArray();
                for (var round = 1; round < 3; round++)
                {
                    Assert.True(Gap(spots[round], spots[round - 1]) / Speed < 1.8, $"{slot} {round} 太遠");
                    for (var other = 0; other < 8; other++)
                        Assert.True(Gap(spots[round], WeaponData.Cometite(other, round - 1)) > 6.6, $"{slot} 第 {round} 圈踩到 {other}");
                }
                foreach (var last in new[] { WeaponData.CometStack, WeaponData.CometSpread[slot] })
                {
                    Assert.True(Gap(spots[2], last) / Speed < 3.2 && Inside(last), $"{slot} {last} 太遠");
                    WaitsOutside(spots[2], last, Enumerable.Range(0, 8).Select(other => WeaponData.Cometite(other, 2)).ToArray(), $"第一次 {slot}");
                }
            }
            Apart(WeaponData.CometSpread);
            foreach (var turned in new[] { true, false })
                foreach (var weapon in WeaponData.Triangle(0, turned))
                {
                    Apart(Enumerable.Range(0, 8).Select(slot => WeaponData.RingSpread(weapon, slot)).ToArray());
                    var third = Enumerable.Range(0, 8).Select(slot => WeaponData.Ring(weapon, slot, 2)).ToArray();
                    for (var slot = 0; slot < 8; slot++)
                    {
                        for (var round = 0; round < 3; round++)
                        {
                            var spot = WeaponData.Ring(weapon, slot, round);
                            Assert.True(Inside(spot, 0.5f));
                            for (var other = 0; round > 0 && other < 8; other++)
                                for (var before = 0; before < round; before++)
                                    Assert.True(Gap(spot, WeaponData.Ring(weapon, other, before)) > 6.6, $"{slot} 第 {round} 圈踩到 {other} 第 {before} 圈");
                        }
                        foreach (var goal in new[] { WeaponData.RingStack(weapon), WeaponData.RingSpread(weapon, slot) })
                        {
                            Assert.True(Inside(goal, 0.5f), $"{slot} {goal} 出界");
                            WaitsOutside(third[slot], goal, third, $"第二次 {slot}");
                        }
                    }
                }

            void Apart(Vector2[] layout)
            {
                for (var a = 0; a < 8; a++)
                    for (var b = 0; b < a; b++)
                        Assert.True(Gap(layout[a], layout[b]) > 6.7, $"{a} {b} 只有 {Gap(layout[a], layout[b])}");
            }
            // 第三圈還沒爆時先停在圈外，兩秒內到得了，爆炸後再走到目標。
            void WaitsOutside(Vector2 from, Vector2 goal, Vector2[] third, string who)
            {
                var wait = WeaponData.Outside(goal, third, 6.7f);
                Assert.True(Inside(wait, 0.5f) && third.All(center => Gap(center, wait) > 6.65), $"{who}：{goal} 沒有地方等");
                if (wait != goal)
                    Assert.True(Gap(from, wait) / 7.8 < 1.75 && Gap(wait, goal) / Speed < 1.5, $"{who}：{from} → {wait} → {goal}");
            }
        }

        [Fact]
        public void Domination_and_raw_steel_stands()
        {
            for (var lone = 0; lone < 4; lone++)
                for (var slot = 0; slot < 8; slot++)
                {
                    var spot = WeaponData.HurricaneStand(slot, lone);
                    Assert.True(Inside(spot));
                    foreach (var shift in new[] { new Vector2(0.4f, 0), new Vector2(-0.4f, 0), new Vector2(0, 0.4f), new Vector2(0, -0.4f) })
                        Assert.DoesNotContain(WeaponData.Slashes(lone), slash => WeaponData.InSlash(spot + shift, slash));
                    Assert.Equal(2, Enumerable.Range(0, 8).Count(other => Gap(spot, WeaponData.HurricaneStand(other, lone)) < 7));
                }
            for (var a = 2; a < 8; a++)
                for (var b = 0; b < a; b++)
                    Assert.True(Gap(WeaponData.AxeStand[a], WeaponData.AxeStand[b]) > 6.7, $"{a} {b}");
        }

        [Fact]
        public void Orbital_path_is_safe()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var rolled = M11SBranches.Roll(new Random(seed));
                int[] rows = rolled.Rows[0], columns = rolled.Columns[0];
                var spots = WeaponData.Orbital(rows, columns, Math.PI);
                Assert.True(!WeaponData.InLines(spots[0], rows[0], columns[0], 0.6f) && !WeaponData.InFrontOrBack(spots[0], Math.PI, 0.6f));
                Assert.True(Gap(spots[0], spots[1]) / Speed < 0.75, $"{seed}：{spots[0]} → {spots[1]}");
                for (var i = 1; i < 4; i++)
                    Assert.False(WeaponData.InLines(spots[1], rows[i], columns[i], 0.6f));
            }
        }

        [Fact]
        public void Meteorain_layout_has_room()
        {
            var stones = MeteorData.KissSpots.SelectMany(pair => pair).ToArray();
            for (var a = 0; a < 6; a++)
                for (var b = 0; b < a; b++)
                    if (!(b == 1 && a == 5)) // 第一顆東北石在第三輪落下前已經爆掉
                        Assert.True(Gap(stones[a], stones[b]) > 6.5, $"{a} {b}");
            Assert.All(MeteorData.KissWait, spot => Assert.True(Gap(spot, stones[1]) > 8.6));
            for (var round = 1; round < 3; round++)
                for (var i = 0; i < 2; i++)
                    Assert.True(Gap(MeteorData.KissSpots[round][i], stones[(round - 1) * 2 + 1]) > 8.4 || round == 2 && i == 1 && Gap(MeteorData.KissSpots[2][1], stones[3]) > 8.4);
            // 衝擊波：三顆石頭在西南對角線上，躲在最後面。
            var left = new List<Vector2> { stones[0], stones[2], stones[4] };
            while (left.Count > 0)
            {
                Assert.True(MeteorData.Covered(MeteorData.ShockwaveSpot, left));
                left.Remove(left.OrderBy(stone => Gap(stone, WeaponData.Center)).First());
            }
        }

        [Fact]
        public void Majestic_lines_cross_without_hitting_others()
        {
            foreach (var outerWest in new[] { true, false })
                foreach (var rainWest in new[] { true, false })
                {
                    var sources = MeteorData.Sources(outerWest);
                    var people = new List<(Vector2 Spot, Vector2? Source)>();
                    foreach (var west in new[] { true, false })
                        foreach (var north in new[] { true, false })
                        {
                            // 來源在對岸；來源在北就去南。
                            people.Add((MeteorData.Final(west, north, true, rainWest), sources[(west ? 2 : 0) + (north ? 1 : 0)]));
                            people.Add((MeteorData.Final(west, north, false, rainWest), null));
                        }
                    foreach (var (spot, source) in people)
                    {
                        Assert.True(MeteorData.OnPlatform(spot, spot.X < 100, 0.5f) && !MeteorData.InRain(spot, rainWest), $"{spot}");
                        if (source.HasValue)
                            Assert.True(Gap(spot, source.Value) > MeteorData.SafeTether + 1, $"{Gap(spot, source.Value)}");
                        Assert.DoesNotContain(people, other => other.Spot != spot && MeteorData.OnRay(other.Spot, source ?? WeaponData.Center, spot, source.HasValue ? 5.3f : 3.3f));
                    }
                }
        }

        [Fact]
        public void Majestic_trail_and_towers()
        {
            foreach (var west in new[] { true, false })
                foreach (var north in new[] { true, false })
                {
                    for (var round = 1; round < 3; round++)
                        foreach (var otherNorth in new[] { true, false })
                        {
                            Assert.True(Gap(MeteorData.Trail(west, north, round), MeteorData.Trail(west, otherNorth, round - 1)) > 6.6);
                            Assert.True(Gap(MeteorData.Trail(west, north, round), MeteorData.Trail(west, north, round - 1)) / Speed < 1.4);
                        }
                    foreach (var rainWest in new[] { true, false })
                        foreach (var tethered in new[] { true, false })
                        {
                            var final = MeteorData.Final(west, north, tethered, rainWest);
                            Assert.True(Gap(final, MeteorData.Trail(west, north, 2)) > 6.5, $"{final}");
                            Assert.True(Gap(final, MeteorData.Trail(west, north, 2)) / Speed < 1.9, $"{final}");
                        }
                    foreach (var fly in new[] { true, false })
                    {
                        var stand = MeteorData.TowerStand(west, north, fly);
                        Assert.True(MeteorData.OnPlatform(MeteorData.TowerLanding(stand, west, north), fly ? !west : west, 0.9f));
                        if (!fly)
                            continue;
                        // 沒有連線的人直接落進對岸首領的目標圈〔攻略〕。
                        stand = MeteorData.TowerStand(west, north, true, true);
                        Assert.True(Gap(stand, MeteorData.Tower(west, north)) < 3.5);
                        Assert.True(Gap(MeteorData.TowerLanding(stand, west, north), MeteorData.Massive(!west)) < 3);
                    }
                }
            foreach (var east in new[] { true, false })
                foreach (var safeNorth in new[] { true, false })
                {
                    var safe = MeteorData.AvalancheSafe(east, safeNorth);
                    Assert.True(MeteorData.OnPlatform(safe, !east, 1) && !MeteorData.InAvalanche(safe, east, safeNorth));
                    Assert.True(Enumerable.Range(0, 8).All(i => !MeteorData.InAvalanche(safe + new Vector2((float)Math.Sin(i), (float)Math.Cos(i)), east, safeNorth)));
                    Assert.True(MeteorData.InAvalanche(MeteorData.AvalancheSafe(east, !safeNorth), east, safeNorth));
                }
        }

        [Fact]
        public void Stampede_spots_are_clear()
        {
            foreach (var northEast in new[] { true, false })
            {
                var fires = new[] { true, false }.SelectMany(north => Enumerable.Range(0, 6).Select(i => MeteorData.Fire(north, northEast, i))).ToArray();
                foreach (var north in new[] { true, false })
                    for (var i = 1; i < 6; i++)
                    {
                        Assert.True(Gap(MeteorData.Fire(north, northEast, i), MeteorData.Fire(north, northEast, i - 1)) / Speed < 1.3);
                        for (var j = 0; j < i; j++)
                            Assert.True(Gap(MeteorData.Fire(north, northEast, i), MeteorData.Fire(north, northEast, j)) > 5.7, $"{i} {j}");
                    }
                foreach (var mammoth in new[] { new Vector2(northEast ? 115 : 85, 85), new Vector2(northEast ? 85 : 115, 115) })
                    Assert.All(new[] { MeteorData.Fire(true, northEast, 0), MeteorData.Fire(false, northEast, 0), WeaponData.Center }, spot => Assert.True(Gap(spot, mammoth) > MeteorData.MammothDanger + 0.5));
                var spots = MeteorData.Laps.Concat(MeteorData.StretchCorners).Concat(MeteorData.StretchCorners.Select(MeteorData.StretchVia)).Concat(MeteorData.Inner)
                    .Concat(MeteorData.StretchCorners.Select(MeteorData.FourWayOuter)).Concat(MeteorData.TwoWayInner)
                    .Concat(MeteorData.StretchCorners.Select(MeteorData.TwoWayOuter)).Concat(Enumerable.Range(0, 4).SelectMany(i => new[] { MeteorData.TowerSpot(i, true), MeteorData.TowerSpot(i, false) }));
                foreach (var spot in spots)
                    Assert.All(fires, fire => Assert.True(Gap(spot, fire) > 5.2, $"{northEast} {spot} 在 {fire} 的火圈裡"));
            }
            for (var i = 1; i < 7; i++)
                Assert.True(Gap(MeteorData.Laps[i], MeteorData.Laps[i - 1]) > 6.5 && Gap(MeteorData.Laps[i], MeteorData.Laps[i - 1]) / Speed < 1.4);
            for (var tower = 0; tower < 4; tower++)
                Assert.True(Gap(MeteorData.TowerSpot(tower, true), MeteorData.Towers[tower]) < 3.6 && Gap(MeteorData.TowerSpot(tower, false), MeteorData.Towers[tower]) < 3.6);
        }

        [Fact]
        public void Stampede_lines_and_fireballs()
        {
            for (var magnet = 0; magnet < 4; magnet++)
            {
                var corner = MeteorData.StretchCorners[magnet];
                Assert.True(Gap(MeteorData.Magnets[magnet], corner) > 42);
                Assert.All(MeteorData.Inner.Concat(MeteorData.StretchCorners.Where(other => other != corner)),
                    spot => Assert.False(MeteorData.OnRay(spot, MeteorData.Magnets[magnet], corner, 5.3f), $"{magnet} 打到 {spot}"));
            }
            // 四向：最近的四人各帶一條，每條剛好兩人。
            var outer = MeteorData.StretchCorners.Select(MeteorData.FourWayOuter).ToArray();
            Assert.All(MeteorData.Inner, inner => Assert.Equal(1, outer.Count(spot => MeteorData.OnRay(spot, WeaponData.Center, inner, 2.4f))));
            Assert.All(MeteorData.StretchCorners, corner => Assert.True((Gap(corner, new Vector2(corner.X, 100 + Math.Sign(corner.Y - 100) * 9)) + 12) / Speed < 3.6));
            foreach (var single in new[] { new[] { true, true, false, false }, new[] { false, true, false, true } })
            {
                var towers = MeteorData.TowerSlots(single, new[] { 6, 3 });
                Assert.Equal(new[] { 0, 1, 2, 4, 5, 7 }, towers.SelectMany(slots => slots).OrderBy(slot => slot));
                for (var i = 0; i < 4; i++)
                    Assert.Equal(single[i] ? 1 : 2, towers[i].Length);
            }
        }

        [Fact]
        public void Detour_goes_around_circles()
        {
            bool Inside(Vector2 spot) => Math.Abs(spot.X - 100) < 19.2f && Math.Abs(spot.Y - 100) < 19.2f;
            for (var seed = 0; seed < 300; seed++)
            {
                var random = new Random(seed);
                Vector2 Any() => new Vector2(82 + (float)random.NextDouble() * 36, 82 + (float)random.NextDouble() * 36);
                var circles = WeaponData.Ultimate.Skip(2).Select(center => (center, 4.6f)).ToArray();
                Vector2 from = Any(), to = Any();
                if (circles.Any(circle => Gap(circle.center, from) < 4.7 || Gap(circle.center, to) < 4.7))
                    continue;
                var path = new[] { from }.Concat(Detour.Plan(from, to, circles, Inside)).Concat(new[] { to }).ToArray();
                for (var i = 1; i < path.Length; i++)
                    Assert.All(circles, circle => Assert.True(Detour.SegmentDistance(circle.center, path[i - 1], path[i]) > 4.55, $"{seed}"));
            }
        }

        [Fact]
        public void Combat_data_matches_the_boss()
        {
            Assert.Equal(8, M11SCombat.Data.Jobs.Length);
            Assert.Equal(8, M11SCombat.Data.MaxHp.Length);
            Assert.All(M11SCombat.Data.Shared.Keys, action => Assert.True(M11SCombat.Data.Hits.ContainsKey(action), $"{action}"));
        }

        private static float PathGap(Vector2 point, Vector2 from, Vector2 to) => Detour.SegmentDistance(point, from, to);

        [Fact]
        public void Meteorain_blasts_can_be_escaped()
        {
            // 每次大火後，躲在石頭後面的人要在 3.8 秒內離開 8 公尺，而且不能走進下一批落石。
            var covers = new[] { MeteorData.KissSpots[0][1], MeteorData.KissSpots[1][1], MeteorData.KissSpots[2][1] };
            for (var i = 0; i < 3; i++)
            {
                var from = MeteorData.Behind(covers[i]);
                var flee = MeteorData.BlastFlee[i];
                Assert.True(Inside(flee) && Gap(flee, covers[i]) > MeteorData.StoneBlast + 0.5, $"{i} 離爆炸太近");
                Assert.True(Gap(from, flee) / Speed < 2.9, $"{i} 太遠");
                if (i < 2)
                {
                    Assert.All(MeteorData.KissSpots[i + 1], kiss => Assert.True(Gap(flee, kiss) > MeteorData.KissRadius + 0.5, $"{i} 站在落石裡"));
                    var next = MeteorData.Behind(covers[i + 1]);
                    double left = M11SSchedule.FireballHit[i + 2] - M11SSchedule.FireballHit[i + 1] - M11SSchedule.StoneBlastDelay - 0.05 - 1.2;
                    Assert.True(Gap(flee, next) / Speed < left, $"{i} 來不及到下一顆石頭後面");
                    Assert.True(Gap(next, covers[i]) > MeteorData.StoneBlast + 0.5);
                }
            }
            // 第三輪放石頭的兩人原地等前一顆石頭爆炸。
            Assert.All(MeteorData.KissSpots[2], spot => Assert.True(Gap(spot, covers[1]) > MeteorData.StoneBlast + 0.3));
            Assert.True(Gap(MeteorData.BlastFlee[2], MeteorData.ShockwaveSpot) / Speed < M11SSchedule.Shockwave[0] - M11SSchedule.FireballHit[3] - M11SSchedule.StoneBlastDelay - 1.5);
        }

        [Fact]
        public void Stampede_laps_and_towers_avoid_puddles()
        {
            const float radius = 6, fastest = 7.8f;
            // 走到下一圈的路上，前一圈會在出發約 1 秒後爆炸。
            for (var i = 1; i < 6; i++)
                Assert.True(PathGap(MeteorData.Laps[i - 1], MeteorData.Laps[i], MeteorData.Laps[i + 1]) > radius + 0.8, $"{i} 經過前一圈");
            double last = M11SSchedule.StampedeMeteor[5] + 3;
            for (var tower = 0; tower < 4; tower++)
                foreach (var melee in new[] { true, false })
                {
                    var spot = MeteorData.TowerSpot(tower, melee);
                    if (Gap(spot, MeteorData.Laps[5]) < 6.3f)
                    {
                        Assert.Equal(2, tower);
                        Assert.True(last + 0.05 + Gap(MeteorData.Laps[6], spot) / fastest < M11SSchedule.ImpactHit - 0.5, "西南塔來不及");
                        continue;
                    }
                    var path = Detour.Plan(MeteorData.Laps[6], spot, new[] { (MeteorData.Laps[5], 6.3f) }, position => Inside(position));
                    var route = new[] { MeteorData.Laps[6] }.Concat(path).Concat(new[] { spot }).ToArray();
                    var length = 0f;
                    for (var i = 1; i < route.Length; i++)
                    {
                        length += Gap(route[i - 1], route[i]);
                        Assert.True(PathGap(MeteorData.Laps[5], route[i - 1], route[i]) > radius + 0.2, $"塔 {tower} 經過黃圈");
                    }
                    Assert.True(M11SSchedule.ImpactCast + 0.6 + length / fastest < M11SSchedule.ImpactHit - 0.5, $"塔 {tower} 太遠");
                }
        }

        [Fact]
        public void Stampede_towers_skip_marked_and_dead()
        {
            var single = new[] { false, true, false, true };
            foreach (var marked in new[] { new[] { 4, 2 }, new[] { 4, 5 }, new[] { 3, 7 }, new[] { 0, 6 } })
            {
                var towers = MeteorData.TowerSlots(single, marked);
                var used = towers.SelectMany(slots => slots).ToArray();
                Assert.Empty(used.Intersect(marked));
                Assert.Equal(used.Length, used.Distinct().Count());
                Assert.All(new[] { 0, 2 }, tower => Assert.Equal(2, towers[tower].Length));
                Assert.All(new[] { 1, 3 }, tower => Assert.True(towers[tower].All(slot => slot < 2)));
            }
            Assert.DoesNotContain(1, MeteorData.TowerSlots(single, new[] { 6, 3 }, slot => slot != 1).SelectMany(slots => slots));
        }

        [Fact]
        public void Cometites_leave_after_the_second_ring()
        {
            // 第二圈爆炸後才出發，第三圈爆炸前要離開 6 公尺，彗星判定前要到位。
            double leave = M11SSchedule.CometiteStep + M11SSchedule.CometiteSeconds + 0.05, third = 2 * M11SSchedule.CometiteStep + M11SSchedule.CometiteSeconds,
                comet = M11SSchedule.CometDelay + M11SSchedule.CometSeconds;
            Assert.True((third - leave) * 7.8 > 7);
            for (var slot = 0; slot < 8; slot++)
                foreach (var goal in new[] { WeaponData.CometStack, WeaponData.CometSpread[slot] })
                    Assert.True(leave + Gap(WeaponData.Cometite(slot, 2), goal) / 7.8 < comet - 0.3, $"{slot} 來不及");
            foreach (var turned in new[] { true, false })
                foreach (var weapon in WeaponData.Triangle(0, turned))
                    for (var slot = 0; slot < 8; slot++)
                        foreach (var goal in new[] { WeaponData.RingStack(weapon), WeaponData.RingSpread(weapon, slot) })
                            Assert.True(leave + Gap(WeaponData.Ring(weapon, slot, 2), goal) / 7.8 < comet - 0.3, $"第二次 {slot} 來不及");
        }

        [Fact]
        public void Fire_wall_spot_is_off_the_second_line()
        {
            var spot = new Vector2(100, 93);
            Vector2 Line(double degrees) => new Vector2((float)Math.Sin(degrees * Math.PI / 180), -(float)Math.Cos(degrees * Math.PI / 180));
            Assert.False(MeteorData.OnRay(spot, WeaponData.Center, WeaponData.Center + Line(-42), 4));
        }

        /// <summary>坦克在首領旁邊接奪命鏈：影片 1059～1068 秒 MT 約 (-5.5,-5.9)、ST 約 (0,5.6)。</summary>
        [Fact]
        public void Tanks_take_the_deadly_tethers_next_to_the_boss()
        {
            var main = MeteorData.Intercept(MeteorData.Magnets[0], MeteorData.KissSpots[1][0], _ => 9);
            var off = MeteorData.Intercept(MeteorData.Magnets[2], MeteorData.KissSpots[1][1], _ => 9);
            Assert.True(Gap(main, new Vector2(94.5f, 94.1f)) < 1.5, $"MT {main}");
            Assert.True(Gap(off, new Vector2(100, 105.6f)) < 4, $"ST {off}");
        }

        /// <summary>影片 1012 秒西連西南、東連東北；1056 秒北連西南、南連東南。第一、三輪的其餘組合照擊殺紀錄，第二輪的其餘組合是推論。</summary>
        [Theory]
        [InlineData(0, 3, 1)] [InlineData(0, 1, 0)] [InlineData(0, 2, 1)] [InlineData(0, 2, 3)] [InlineData(2, 1, 0)] [InlineData(2, 2, 0)] [InlineData(2, 3, 0)]
        [InlineData(1, 0, 2)] [InlineData(1, 2, 1)] [InlineData(1, 3, 2)]
        public void Deadly_tethers_connect_the_expected_stones(int round, int southWest, int other)
        {
            Assert.Equal(new[] { southWest, other }, MeteorData.ChainMagnets(new[] { southWest, other }, round));
            Assert.Equal(new[] { southWest, other }, MeteorData.ChainMagnets(new[] { other, southWest }, round));
        }

        /// <summary>三輪的六種魔法陣組合，兩條線都不交叉，坦克最後都能貼在首領旁邊、靠自己的魔法陣那一側。</summary>
        [Fact]
        public void Deadly_tethers_never_cross_and_are_held_next_to_the_boss()
        {
            var stones = new[]
            {
                new[] { MeteorData.KissSpots[0][0], MeteorData.KissSpots[0][1] }, new[] { MeteorData.KissSpots[1][0], MeteorData.KissSpots[1][1] },
                new[] { MeteorData.KissSpots[2][0], MeteorData.KissSpots[2][1] }
            };
            float Side(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            for (var round = 0; round < 3; round++)
                foreach (var pair in M11SBranches.Pairs)
                {
                    var order = MeteorData.ChainMagnets(pair, round);
                    Vector2 a = MeteorData.Magnets[order[0]], b = stones[round][0], c = MeteorData.Magnets[order[1]], d = stones[round][1];
                    Assert.False(Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0, $"第 {round + 1} 輪 {order[0]}、{order[1]} 交叉");
                    foreach (var magnet in order)
                    {
                        var hold = MeteorData.HoldNearBoss(MeteorData.Magnets[magnet], _ => 9);
                        Assert.True(Gap(hold, WeaponData.Center) < MeteorData.InterceptFar);
                        Assert.True(Vector2.Dot(hold - WeaponData.Center, MeteorData.Magnets[magnet] - WeaponData.Center) > 0);
                    }
                }
        }
    }
}
