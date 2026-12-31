using Simulant.Content.M12S.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class M12SLordTests
    {
        private const float Speed = 6;
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        private static readonly bool[] Both = { false, true };
        private static float Gap(Vector2 a, Vector2 b) => Vector2.Distance(a, b);
        private static double Heading(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);

        /// <summary>離扇形邊緣幾公尺，在裡面是負的。</summary>
        private static double Clear(Vector2 spot, Vector2 origin, double heading, float degrees)
        {
            var off = Math.Abs(Math.IEEERemainder(Heading(origin, spot) - heading, Math.PI * 2)) - degrees * Math.PI / 360;
            return Gap(spot, origin) * Math.Sin(Math.Max(-Math.PI / 2, Math.Min(Math.PI / 2, off)));
        }

        private static void Inside(Vector2 spot, float margin = 0.8f, LordArena arena = LordArena.Circle)
            => Assert.True(LordData.Contains(arena, spot, margin), $"{spot} 不在場地裡");

        private static void Far(Vector2 a, Vector2 b, float distance) => Assert.True(Gap(a, b) >= distance, $"{a} 與 {b} 相距 {Gap(a, b)}，要 {distance}");
        private static void Near(Vector2 a, Vector2 b, float distance) => Assert.True(Gap(a, b) <= distance, $"{a} 與 {b} 相距 {Gap(a, b)}，要在 {distance} 內");
        private static void Reach(Vector2 a, Vector2 b, double seconds) => Assert.True(Gap(a, b) <= seconds * Speed, $"{a} 到 {b} 要 {Gap(a, b) / Speed:0.0} 秒，只有 {seconds:0.0}");

        [Fact]
        public void Sections_are_ordered()
        {
            Assert.Equal(Enum.GetValues(typeof(LordSection)).Length, LordSchedule.SectionStarts.Length);
            for (var i = 1; i < LordSchedule.SectionStarts.Length; i++)
                Assert.True(LordSchedule.SectionStarts[i] > LordSchedule.SectionStarts[i - 1]);
            Assert.True(LordSchedule.BattleEnd > LordSchedule.EnrageHit);
        }

        [Fact]
        public void Replication_first_wave_hits_the_right_pairs()
        {
            foreach (var axis in Both)
                foreach (var vertical in Both)
                    foreach (var fireFirst in Both)
                    {
                        var clones = LordData.FirstClones(axis, fireFirst);
                        // 腳下被預兆蓋住的兩種組合，近戰橫挪；另外兩種站原位。
                        var spots = Slots.Select(slot => FirstStand(slot, axis, vertical)).ToArray();
                        foreach (var slot in Slots)
                            if (Gap(LordData.FirstSpot(slot), spots[slot]) > 0)
                                Assert.Contains(clones.Skip(2), clone => new[] { 0, Math.PI }.Any(turn => Clear(LordData.FirstSpot(slot), clone, (vertical ? 0 : Math.PI / 2) + turn, 30) < 0));
                        // 還沒橫挪時，遠程是離分身最近的人。
                        foreach (var clone in clones.Take(2))
                            Assert.All(Slots.OrderBy(slot => Gap(LordData.FirstSpot(slot), clone)).Take(2), slot => Assert.True(slot == 2 || slot == 3 || slot > 5));
                        foreach (var spot in spots)
                        {
                            Inside(spot);
                            foreach (var clone in clones.Skip(2))
                                foreach (var turn in new[] { 0, Math.PI })
                                    Assert.True(Clear(spot, clone, (vertical ? 0 : Math.PI / 2) + turn, 30) > 0.5);
                        }
                        var fire = Slots.OrderBy(slot => Gap(spots[slot], clones[0])).ToArray();
                        var dark = Slots.OrderBy(slot => Gap(spots[slot], clones[1])).ToArray();
                        Assert.Equal(2, spots.Count(spot => Gap(spot, spots[fire[0]]) < 5));
                        var burnt = Slots.Where(slot => Gap(spots[slot], spots[dark[0]]) < 5 || Gap(spots[slot], spots[dark[1]]) < 5).ToArray();
                        Assert.Equal(4, burnt.Length);
                        // 吃到暗的四人一定是坦、補、近戰、遠程各一。
                        Assert.Equal(4, burnt.Select(slot => slot / 2).Distinct().Count());
                        // 近的那位要明顯比較近，走位有誤差也不會變成同一組兩個人。
                        // 第二近與第三近至少差 0.8 公尺：隊友站位的散佈約 0.2 公尺，點名的人不會換。
                        Assert.True(Gap(spots[dark[2]], clones[1]) - Gap(spots[dark[1]], clones[1]) > 0.8);
                    }
        }

        private static Vector2 FirstStand(int slot, bool axis, bool vertical)
            => LordData.FirstCovered(axis, vertical) && (slot < 2 || slot == 4 || slot == 5) ? LordData.FirstDodge(slot, axis) : LordData.FirstSpot(slot);

        [Fact]
        public void Replication_second_wave_hits_the_right_people()
        {
            foreach (var axis in Both)
                foreach (var fireFirst in Both)
                {
                    var clones = LordData.FirstClones(axis, fireFirst);
                    foreach (var vertical in Both)
                    {
                        var first = Slots.Select(slot => FirstStand(slot, axis, vertical)).ToArray();
                        var near = Slots.OrderBy(slot => Gap(first[slot], clones[1])).Take(2).ToArray();
                        var burnt = Slots.Select(slot => near.Any(target => Gap(first[slot], first[target]) < 5)).ToArray();
                        foreach (var east in Both)
                            foreach (var south in Both)
                            {
                                var second = LordData.SecondClones(east, south);
                                var spots = Slots.Select(slot => LordData.SecondSpot(slot, burnt[slot], vertical, east, south)).ToArray();
                                foreach (var spot in spots)
                                {
                                    Inside(spot);
                                    foreach (var clone in second.Skip(4))
                                        foreach (var turn in new[] { 0, Math.PI })
                                            Assert.True(Clear(spot, clone, (vertical ? 0 : Math.PI / 2) + turn, 30) > 0.3, $"{spot} 被 {clone} 的扇形打到");
                                }
                                foreach (var clone in new[] { 0, 1 })
                                {
                                    var target = Slots.OrderBy(slot => Gap(spots[slot], second[clone])).First();
                                    var hit = Slots.Where(slot => Gap(spots[slot], spots[target]) < 5.5).ToArray();
                                    Assert.Equal(2, hit.Length);
                                    Assert.All(hit, slot => Assert.True(burnt[slot]));
                                }
                                var dark = new List<int>();
                                foreach (var clone in new[] { 2, 3 })
                                    dark.AddRange(Slots.OrderBy(slot => Gap(spots[slot], second[clone])).Take(2));
                                Assert.Equal(4, dark.Distinct().Count());
                                foreach (var target in dark)
                                {
                                    Assert.False(burnt[target]);
                                    foreach (var other in Slots.Where(slot => slot != target))
                                        Far(spots[target], spots[other], 5.3f);
                                }
                            }
                    }
                }
        }

        [Fact]
        public void Sobat_spots_are_behind_and_apart()
        {
            for (var turn = 0; turn < 4; turn++)
            {
                var heading = turn * Math.PI / 2;
                var spots = Slots.Select(slot => LordData.SobatSpot(slot, heading)).ToArray();
                Far(spots[0], spots[1], 20.8f);
                foreach (var slot in Slots)
                {
                    Inside(spots[slot]);
                    Assert.True(Clear(spots[slot], LordData.Center, heading, 180) > 0.8);
                    if (slot > 1)
                    {
                        Far(spots[slot], spots[0], 10.8f);
                        Far(spots[slot], spots[1], 10.8f);
                    }
                }
            }
        }

        [Fact]
        public void Staging_lines_are_shared_out_one_each()
        {
            foreach (var eastUp in Both)
                for (var seed = 0; seed < 300; seed++)
                {
                    var six = LordBranches.Roll(new Random(seed)).Six;
                    var takers = LordData.SixTakers(six, eastUp);
                    Assert.Equal(6, takers.Distinct().Count());
                    for (var i = 0; i < 6; i++)
                        Assert.Equal(six[i], LordData.Wanted(eastUp)[takers[i]]);
                }
        }

        [Fact]
        public void Staging_waves_and_slams_are_safe()
        {
            foreach (var eastUp in Both)
            {
                var wanted = LordData.Wanted(eastUp);
                var spots = Slots.Select(direction => LordData.WaveSpot(direction, eastUp)).ToArray();
                Assert.All(spots, spot => Inside(spot));
                var jump = Array.IndexOf(wanted, LordLine.Boss);
                var waves = Slots.Where(i => i != jump).OrderBy(i => Gap(spots[i], spots[jump])).Take(4).ToArray();
                Assert.All(waves, i => Assert.True(wanted[i] == LordLine.Fan || wanted[i] == LordLine.Slam));
                foreach (var i in Slots.Where(i => i != jump))
                {
                    Far(spots[i], spots[jump], 5.8f);
                    foreach (var wave in waves.Where(wave => wave != i))
                        Assert.True(Clear(spots[i], spots[jump], Heading(spots[jump], spots[wave]), 10) > 0.8);
                }
                foreach (var burst in Slots.Where(i => wanted[i] == LordLine.Burst || wanted[i] == LordLine.None))
                    foreach (var other in Slots.Where(i => i != burst))
                        Far(spots[burst], spots[other], 20.8f);
                var slams = Slots.Where(i => wanted[i] == LordLine.Slam).ToArray();
                foreach (var slam in slams)
                    Assert.Equal(4, Slots.Count(i => Gap(LordData.PartySlamSpot(i, eastUp), LordData.PartySlamSpot(slam, eastUp)) < 4));
                Far(LordData.PartySlamSpot(slams[0], eastUp), LordData.PartySlamSpot(slams[1], eastUp), 11);
                foreach (var i in Slots)
                {
                    // 分攤半徑 5，進到 4 公尺內就算到。
                    Reach(spots[i], LordData.PartySlamSpot(i, eastUp), LordSchedule.Slam - LordSchedule.Burst + 0.5);
                    if (wanted[i] == LordLine.Fan)
                        foreach (var other in Slots.Where(j => j != i))
                            Assert.True(Clear(wanted[other] == LordLine.Fan ? LordData.FanSpot(other, eastUp) : LordData.AfterSlamSpot(other, eastUp),
                                LordData.FanSpot(i, eastUp), LordData.FanHeading(i, eastUp), 50) > 1.5);
                }
            }
        }

        [Fact]
        public void Reenactment_spots_avoid_every_replay()
        {
            foreach (var eastUp in Both)
            {
                var wanted = LordData.Wanted(eastUp);
                var random = new Random(3);
                for (var seed = 0; seed < 200; seed++)
                {
                    var directions = Slots.OrderBy(_ => random.Next()).ToArray();
                    var landing = Array.IndexOf(wanted, LordLine.Boss);
                    var waved = Slots.Where(i => i != landing).OrderBy(i => Gap(LordData.WaveSpot(i, eastUp), LordData.WaveSpot(landing, eastUp))).Take(4).ToArray();
                    for (var group = 0; group < 4; group++)
                    {
                        var spots = Slots.Select(slot => LordData.ReplaySpot(group, slot, directions[slot], eastUp)).ToArray();
                        Assert.All(spots, spot => Inside(spot, 0.6f));
                        if (group > 0)
                            foreach (var slot in Slots)
                                Reach(LordData.ReplaySpot(group - 1, slot, directions[slot], eastUp), spots[slot], 4);
                        foreach (var direction in new[] { group, group + 4 })
                        {
                            var origin = LordData.Direction(direction, LordData.DoubleRadius);
                            foreach (var slot in Slots)
                                switch (wanted[direction])
                                {
                                    case LordLine.Boss:
                                        Far(spots[slot], origin, 5.6f);
                                        foreach (var other in Slots.Where(other => other != slot && waved.Contains(directions[other])))
                                            Assert.True(Clear(spots[slot], origin, Heading(origin, spots[other]), 10) > 0.6);
                                        break;
                                    case LordLine.Fan:
                                        Assert.True(Clear(spots[slot], origin, Heading(origin, LordData.Center), 45) > 1, $"{eastUp} {group} {spots[slot]}");
                                        break;
                                    case LordLine.Slam:
                                        var inside = Slots.Count(i => Gap(spots[i], origin) < 4);
                                        Assert.Equal(4, inside);
                                        Assert.True(Gap(spots[slot], origin) < 4 || Gap(spots[slot], origin) > 5.8);
                                        break;
                                    default:
                                        Far(spots[slot], origin, 20.8f);
                                        break;
                                }
                        }
                        if (group > 0)
                            continue;
                        // 近界、遠界陰怒都要剛好兩組各兩人。
                        var order = Slots.OrderBy(slot => Gap(spots[slot], LordData.LandingSpot(eastUp))).ToArray();
                        foreach (var pair in new[] { order.Take(2), order.Skip(6) })
                            foreach (var target in pair)
                                Assert.Equal(2, spots.Count(spot => Gap(spot, spots[target]) < 6.4));
                        Assert.True(Gap(spots[order[2]], LordData.LandingSpot(eastUp)) - Gap(spots[order[1]], LordData.LandingSpot(eastUp)) > 0.7);
                        Assert.True(Gap(spots[order[6]], LordData.LandingSpot(eastUp)) - Gap(spots[order[5]], LordData.LandingSpot(eastUp)) > 0.5);
                    }
                }
            }
        }

        [Fact]
        public void Spheres_leave_one_safe_hole_each_round()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var rolled = LordBranches.Roll(new Random(seed));
                Assert.Equal(4, rolled.Beta.Count(value => value));
                var spheres = LordData.RollSpheres(rolled);
                Assert.Equal(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, spheres.Select(sphere => sphere.Kind).OrderBy(kind => kind));
                Assert.Equal(2, spheres.Count(sphere => sphere.Near));
                var hit = LordData.SpheresToHit(spheres);
                Assert.Equal(2, hit.Length);
                foreach (var index in hit)
                {
                    Inside(LordData.SphereSpot(spheres[index]), 1.5f);
                    Reach(LordData.Center, LordData.SphereSpot(spheres[index]), LordSchedule.SphereLive - LordSchedule.Spheres - 2.5);
                    Far(LordData.SphereSpot(spheres[index]), LordData.Center, 7);
                    foreach (var other in Enumerable.Range(0, 8).Where(i => i != index))
                        Far(LordData.SphereSpot(spheres[index]), spheres[other].Position, 2.5f);
                }
                Far(LordData.SphereSpot(spheres[hit[0]]), LordData.SphereSpot(spheres[hit[1]]), 10);

                // 依吸收時間排出每個黑洞的兩輪，第一輪與第二輪的綠球都要在安全的那一側。
                double Arrive(int i) => LordSchedule.SphereMove + (hit.Contains(i) ? LordSchedule.SphereDelay : 0)
                    + Gap(spheres[i].Position, LordData.Hole(spheres[i].East)) / LordSchedule.SphereSpeed;
                var first = LordData.FirstHoleEast(rolled);
                foreach (var east in Both)
                {
                    var queue = Enumerable.Range(0, 8).Where(i => spheres[i].East == east).OrderBy(Arrive).ToArray();
                    Assert.True(Arrive(queue[3]) < LordSchedule.WakeCast);
                    Assert.Equal(east == first, spheres[queue[0]].Green);
                    Assert.Equal(spheres[queue[0]].Green, spheres[queue[1]].Green);
                    Assert.Equal(east != first, spheres[queue[2]].Green);
                    Assert.Equal(spheres[queue[2]].Green, spheres[queue[3]].Green);
                }
            }
        }

        [Fact]
        public void Sphere_poppers_walk_back_behind_the_other_ball()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var spheres = LordData.RollSpheres(LordBranches.Roll(new Random(seed)));
                var hits = LordData.SpheresToHit(spheres);
                foreach (var index in hits)
                    foreach (var delay in new[] { 0.0, 1, 2 })
                    {
                        var at = LordData.SphereSpot(spheres[index]);
                        var now = LordSchedule.SphereLive + 0.6 + delay;
                        foreach (var next in LordData.SphereReturn(spheres, index).Concat(new[] { LordData.Center }))
                            while (Gap(at, next) > 0.4)
                            {
                                at += Vector2.Normalize(next - at) * 0.3f;
                                now += 0.05;
                                foreach (var other in Enumerable.Range(0, 8).Where(i => !hits.Contains(i)))
                                {
                                    var hole = LordData.Hole(spheres[other].East);
                                    var moved = (float)(Math.Max(0, now - LordSchedule.SphereMove) * LordSchedule.SphereSpeed);
                                    if (moved < Gap(spheres[other].Position, hole))
                                        Far(at, spheres[other].Position + Vector2.Normalize(hole - spheres[other].Position) * moved, LordData.SphereTouch + 0.8f);
                                }
                            }
                    }
            }
        }

        [Fact]
        public void Hole_spots_are_safe_and_reachable()
        {
            foreach (var east in Both)
                foreach (var slot in Slots)
                {
                    var spot = LordData.HoleSpot(slot, east);
                    Vector2 green = LordData.Hole(east), blue = LordData.Hole(!east);
                    Near(spot, green, 4.2f);
                    Far(spot, blue, 9);
                    foreach (var side in new[] { Math.PI / 2, -Math.PI / 2 })
                        Assert.True(Clear(spot, green, side, 120) > 1);
                    foreach (var side in new[] { 0, Math.PI })
                        Assert.True(Clear(spot, blue, side, 120) > 1);
                    Reach(spot, LordData.HoleSpot(slot, !east), LordSchedule.HoleSecond - LordSchedule.HoleFirst - 1);
                }
            foreach (var near in Both)
            {
                Vector2 beta = LordData.NetherSpot(true, near), alpha = LordData.NetherSpot(false, near);
                Far(beta, alpha, 7);
                Assert.Equal(near, Gap(beta, LordData.Center) + 1 < Gap(alpha, LordData.Center));
                // 離首領遠的那一組站在首領正面（北）〔攻略：MMW〕。
                Assert.True((near ? alpha : beta).Y < 92.5f);
            }
        }

        [Fact]
        public void Dream_lines_match_the_colour_pairs()
        {
            foreach (var slam in Both)
            {
                var sources = Slots.Select(direction => LordData.EightSource(direction, slam)).ToArray();
                Assert.Equal(8, sources.Distinct().Count());
                for (var direction = 0; direction < 8; direction++)
                {
                    Assert.Equal(direction / 2, sources[direction] / 2);
                    Assert.Equal(LordData.TakesSlam(direction) ? LordLine.Slam : LordLine.Burst, LordData.EightLine(sources[direction], slam));
                }
                // 每一拍兩條同種的線一定一條在東北組、一條在西北組。
                foreach (var pair in LordData.EightOrder)
                {
                    var owners = pair.Select(source => Array.IndexOf(sources, source)).ToArray();
                    Assert.Single(pair.Select(source => LordData.EightLine(source, slam)).Distinct());
                    Assert.NotEqual(owners[0] <= 3, owners[1] <= 3);
                }
            }
            foreach (var east in new[] { 0, 7 })
                foreach (var other in new[] { 0, 7 })
                {
                    Inside(LordData.BeatSpot(east, true), 0.6f);
                    Far(LordData.BeatSpot(east, true), LordData.BeatSpot(other, false), 20.8f);
                    Far(LordData.BeatSpot(east, true), LordData.BeatAside(other), 22.5f);
                }
            Far(LordData.BeatSpot(0, true), LordData.BeatSpot(7, true), 20.8f);
            Far(LordData.BeatSpot(0, false), LordData.BeatSpot(7, false), 12);
        }

        [Fact]
        public void Stored_cuts_have_a_safe_corner()
        {
            foreach (var vertical in Both)
                foreach (var slot in Slots)
                {
                    var spot = LordData.StoredCutSpot(slot, vertical);
                    Inside(spot);
                    Far(spot, LordData.Kicker, 11);
                    foreach (var (origin, upDown) in new[] { (LordData.NorthCutter, vertical), (LordData.SouthCutter, !vertical) })
                        foreach (var turn in new[] { 0, Math.PI })
                            Assert.True(Clear(spot, origin, (upDown ? 0 : Math.PI / 2) + turn, 90) > 1);
                }
        }

        [Fact]
        public void Towers_portents_and_stones_work_for_every_branch()
        {
            foreach (var type in Both)
                foreach (var light in Both)
                {
                    var towers = Slots.Select(slot => LordData.TowerOf(slot, type, light)).ToArray();
                    Assert.Equal(8, towers.Distinct().Count());
                    var elements = towers.Select(tower => LordData.TowerElement(tower, type)).ToArray();
                    Assert.All(Slots, slot => Assert.True(slot < 4 != light || elements[slot] == LordElement.Fire || elements[slot] == LordElement.Stone));
                    var spots = towers.Select(tower => LordData.TowerSpot(tower, type)).ToArray();
                    var after = spots.ToArray();
                    foreach (var slot in Slots)
                    {
                        Assert.Equal(LordData.WestGroup(slot), towers[slot] < 4);
                        Near(spots[slot], LordData.Tower(towers[slot]), 2.6f);
                        Inside(spots[slot], 0.4f, LordArena.Platforms);
                        if (elements[slot] != LordElement.Wind)
                            continue;
                        after[slot] = spots[slot] + Vector2.Normalize(spots[slot] - LordData.Tower(towers[slot])) * LordData.WindKnockback;
                        Inside(after[slot], 1.5f, LordArena.Platforms);
                        Assert.NotEqual(spots[slot].X < 100, after[slot].X < 100);
                    }
                    foreach (var slot in Slots.Where(slot => elements[slot] == LordElement.Dark))
                    {
                        var origin = LordData.Tower(towers[slot]);
                        var forward = Vector2.Normalize(spots[slot] - origin);
                        foreach (var other in Slots.Where(other => other != slot))
                        {
                            var offset = after[other] - origin;
                            var along = Vector2.Dot(offset, forward);
                            var across = Math.Abs(offset.X * forward.Y - offset.Y * forward.X);
                            Assert.True(along < -0.8 || across > 5.8, $"暗塔的直線打到 {other}");
                        }
                    }
                    var portents = towers.Select(tower => LordData.PortentSpot(tower, type)).ToArray();
                    var struck = new List<int>();
                    foreach (var slot in Slots)
                    {
                        Inside(portents[slot], 1, LordArena.Platforms);
                        Assert.Equal(after[slot].X < 100, portents[slot].X < 100);
                        if (elements[slot] != LordElement.Wind && elements[slot] != LordElement.Dark)
                            continue;
                        var others = Slots.Where(other => other != slot).OrderBy(other => Gap(portents[other], portents[slot])).ToArray();
                        var target = elements[slot] == LordElement.Dark ? others[0] : others[6];
                        var next = elements[slot] == LordElement.Dark ? others[1] : others[5];
                        Assert.True(Math.Abs(Gap(portents[next], portents[slot]) - Gap(portents[target], portents[slot])) > 1.2);
                        Assert.True(elements[target] == LordElement.Fire || elements[target] == LordElement.Stone);
                        struck.Add(target);
                        foreach (var other in others.Where(other => other != target))
                            Assert.True(Clear(portents[other], portents[slot], Heading(portents[slot], portents[target]), 30) > 0.8, $"{slot} 的扇形打到 {other}");
                    }
                    Assert.Equal(4, struck.Distinct().Count());
                }
        }

        [Fact]
        public void Dream_replays_and_last_cuts_are_safe()
        {
            foreach (var cardinal in Both)
                foreach (var slot in Slots)
                {
                    var spot = LordData.DreamReplaySpot(slot, cardinal);
                    Inside(spot);
                    var slams = 0;
                    for (var direction = cardinal ? 0 : 1; direction < 8; direction += 2)
                    {
                        var origin = LordData.Direction(direction, LordData.DoubleRadius);
                        if (LordData.TakesSlam(direction))
                            slams += Gap(spot, origin) < 4 ? 1 : 0;
                        else
                            Far(spot, origin, 20.8f);
                    }
                    Assert.Equal(1, slams);
                }
            foreach (var vertical in Both)
                foreach (var east in Both)
                    foreach (var slot in Slots)
                    {
                        Vector2 spot = LordData.PlatformCutSpot(slot, east, vertical), last = LordData.LastCutSpot(east, vertical);
                        Inside(spot, 1, LordArena.Platforms);
                        Far(spot, LordData.Platform(!east), 11);
                        foreach (var turn in new[] { 0, Math.PI })
                        {
                            Assert.True(Clear(spot, LordData.Platform(east), (vertical ? 0 : Math.PI / 2) + turn, 90) > 1.5);
                            Assert.True(Clear(last, LordData.LastCutter, (vertical ? 0 : Math.PI / 2) + turn, 90) > 1.5);
                        }
                    }
        }

        // 趕路時最快是一般速度的 1.3 倍。
        private const float Rush = 1.3f;
        private static void Dash(Vector2 a, Vector2 b, double seconds, string what)
            => Assert.True(Gap(a, b) <= seconds * Speed * Rush, $"{what}：{a} 到 {b} 趕路要 {Gap(a, b) / Speed / Rush:0.0} 秒，只有 {seconds:0.0}");

        [Fact]
        public void Staging_moves_fit_between_the_hits()
        {
            foreach (var eastUp in Both)
            {
                var wanted = LordData.Wanted(eastUp);
                foreach (var direction in Slots)
                {
                    // 分身在哪裡是隨機的，以最遠的那一個算。
                    for (var i = 0; i < 6; i++)
                        if (wanted[direction] != LordLine.None && wanted[direction] != LordLine.Boss)
                            Dash(LordData.Center + (LordData.SixSpot(i) - LordData.Center) * 0.7f, LordData.WaveSpot(direction, eastUp), LordSchedule.Firefall - LordSchedule.LinesLock - 0.2, "接完線去引小扇");
                    var fan = wanted[direction] == LordLine.Fan ? LordData.FanSpot(direction, eastUp) : LordData.AfterSlamSpot(direction, eastUp);
                    Dash(LordData.PartySlamSpot(direction, eastUp), fan, LordSchedule.FanSnapshot - LordSchedule.Slam - 0.4, "分攤後排扇形");
                    Dash(fan, LordData.LandingSpot(eastUp), LordSchedule.SecondKickHit - LordSchedule.FanHit - 0.5, "躲蛇踢");
                }
                for (var group = 1; group < 4; group++)
                {
                    var lines = new[] { wanted[group], wanted[group + 4] };
                    var first = lines.Min(line => line == LordLine.Boss ? 0 : line == LordLine.Slam ? LordSchedule.ReplaySlam : line == LordLine.Fan ? LordSchedule.ReplayFan : LordSchedule.ReplayBurst);
                    var seconds = LordSchedule.Replay[group] + first - LordSchedule.Replay[group - 1] - LordSchedule.ReplayFan - 0.2;
                    foreach (var slot in Slots)
                        foreach (var direction in Slots)
                            Dash(LordData.ReplaySpot(group - 1, slot, direction, eastUp), LordData.ReplaySpot(group, slot, direction, eastUp), seconds, $"重播第 {group + 1} 組");
                }
            }
        }

        [Theory]
        [InlineData(340, false, false)]
        [InlineData(348.5, true, false)]
        [InlineData(352, true, true)]
        [InlineData(366.05, false, false)]
        [InlineData(390, false, false)]
        [InlineData(396.55, true, false)]
        [InlineData(396.61, true, true)]
        [InlineData(399.7, true, false)]
        [InlineData(432.55, false, false)]
        [InlineData(448, true, false)]
        [InlineData(455.35, false, false)]
        public void Dream_replay_restores_platforms_and_towers_independently(double at, bool platforms, bool towers)
        {
            Assert.Equal(platforms, LordSchedule.PlatformsVisible(at));
            Assert.Equal(towers, LordSchedule.TowersVisible(at));
            Assert.False(towers && !platforms);
        }

        [Fact]
        public void Dream_moves_fit_between_the_hits()
        {
            foreach (var direction in Slots)
            {
                // 圈的人比攤晚 1.3 秒，下一拍的分攤要趕回來；進到 4 公尺內就算到。
                var back = LordData.BeatSpot(direction, false);
                var away = LordData.BeatSpot(direction, true);
                Dash(back, away, LordSchedule.Beats[1] + LordSchedule.BeatBurst - LordSchedule.Beats[0] - 0.3, "去放大圈");
                Dash(away, back + Vector2.Normalize(away - back) * 4, LordSchedule.Beats[1] - LordSchedule.Beats[0] - LordSchedule.BeatBurst - 0.3, "放完圈回來分攤");
            }
            foreach (var slot in Slots)
                foreach (var one in Both)
                {
                    for (var source = 0; source < 8; source++)
                        Dash(LordData.Direction(source, 7), LordData.StoredCutSpot(slot, one), LordSchedule.CutKick - LordSchedule.EightLock - 0.3, "接完線躲存刀");
                    Reach(LordData.StoredCutSpot(slot, one), LordData.Platform(!LordData.WestGroup(slot)), LordSchedule.PlatformsFirst - LordSchedule.CutFans - 1.5);
                    foreach (var light in Both)
                        Dash(LordData.Tower(LordData.TowerOf(slot, one, light)), LordData.TowerSpot(LordData.TowerOf(slot, one, light), one), LordSchedule.TowerHit - LordSchedule.Vision[4] - LordSchedule.VisionSwitch - 0.8, "踩塔");
                    foreach (var east in Both)
                        foreach (var vertical in Both)
                        {
                            Dash(LordData.DreamReplaySpot(slot, one), LordData.PlatformCutSpot(slot, east, vertical), LordSchedule.Vision[6] + LordSchedule.VisionSwitch - LordSchedule.DreamReplay[0] - LordSchedule.ReplaySlam - 0.4, "去扇形平台");
                            Dash(LordData.PlatformCutSpot(slot, east, vertical), LordData.DreamReplaySpot(slot, one), LordSchedule.DreamReplay[1] + LordSchedule.ReplayBurst - LordSchedule.Vision[7] - LordSchedule.VisionSwitch - 0.4, "第二輪重播");
                            var from = LordData.DreamReplaySpot(slot, one);
                            var west = Math.Abs(from.X - 100) < 1 ? LordData.WestGroup(slot) : from.X < 100;
                            Dash(from, LordData.LastCutSpot(west, vertical), LordSchedule.LastCut - LordSchedule.DreamReplay[1] - LordSchedule.ReplaySlam - 0.4, "躲最後一刀");
                        }
                }
        }

        [Fact]
        public void Fire_tower_players_can_wait_out_the_fever()
        {
            foreach (var type in Both)
                foreach (var light in Both)
                    foreach (var slot in Slots)
                    {
                        var tower = LordData.TowerOf(slot, type, light);
                        var fire = LordData.TowerElement(tower, type) == LordElement.Fire;
                        if (LordData.TowerElement(tower, type) != LordElement.Wind)
                            Dash(LordData.TowerSpot(tower, type), LordData.PortentSpot(tower, type),
                                LordSchedule.Portent - LordSchedule.TowerEffect - (fire ? LordSchedule.HotSeconds + 0.5 : 2), "踩完塔去引扇");
                    }
        }

        /// <summary>遠近扇的站位只看職責，不看塔型：影片 2174 秒的圖。</summary>
        [Fact]
        public void Portent_spots_follow_the_duty_not_the_tower_layout()
        {
            foreach (var type in Both)
                for (var tower = 0; tower < 8; tower++)
                {
                    var spot = LordData.PortentSpot(tower, type) - LordData.Center;
                    var west = tower < 4;
                    switch (LordData.TowerElement(tower, type))
                    {
                        // 風塔的人被吹到對面平台：東平台站北、西平台站南。
                        case LordElement.Wind: Assert.True(west ? spot.X > 5 && spot.Y < -3 : spot.X < -5 && spot.Y > 3, $"{type} {tower} {spot}"); break;
                        case LordElement.Dark: Assert.True(Math.Abs(spot.Y) < 0.5 && Math.Abs(spot.X) < 6 && spot.X < 0 == west, $"{type} {tower} {spot}"); break;
                        default:
                            // 外側的塔是遠程：西平台北緣、東平台南緣；內側的塔是近戰，站中線。
                            Assert.True(tower % 2 == 0 ? west ? spot.X < -14 && spot.Y < -8 : spot.X > 14 && spot.Y > 8 : Math.Abs(spot.Y) < 0.5 && Math.Abs(spot.X) > 7 && spot.X < 0 == west,
                                $"{type} {tower} {spot}");
                            break;
                    }
                }
        }
    }
}
