using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using Simulant.Content.M10S.Data;
using Xunit;

namespace Simulant.Tests
{
    public class M10SDataTests
    {
        [Fact]
        public void Sections_are_in_order_and_split_no_mechanic()
        {
            Assert.Equal(Enum.GetValues(typeof(M10SSection)).Length, M10SSchedule.SectionStarts.Length);
            Assert.Equal(M10SSchedule.SectionStarts.OrderBy(at => at), M10SSchedule.SectionStarts);
            // 讀條與判定要在同一段。
            void Same(double[] casts, double[] hits)
            {
                for (var i = 0; i < casts.Length; i++)
                    Assert.True(SectionOf(casts[i]) == SectionOf(hits[i]), $"{casts[i]} 與 {hits[i]} 不在同一段");
            }
            Same(M10SSchedule.Inferno, M10SSchedule.InfernoHit);
            Same(M10SSchedule.Cutback, M10SSchedule.CutbackHit);
            Same(M10SSchedule.WaveCast, M10SSchedule.WaveHit);
            Same(M10SSchedule.Spin, M10SSchedule.SpinHit);
            Same(M10SSchedule.DeepImpact, M10SSchedule.DeepImpactHit);
            Same(M10SSchedule.InsaneAir, M10SSchedule.InsaneAirHit);
            Same(M10SSchedule.XtremeWave, M10SSchedule.XtremeWaveHit);
            Same(M10SSchedule.XtremeAir, M10SSchedule.XtremeAirHit);
        }

        private static int SectionOf(double at) => Array.FindLastIndex(M10SSchedule.SectionStarts, start => start <= at);

        [Fact]
        public void Bosses_are_targetable_when_the_log_says()
        {
            Assert.True(M10SSchedule.TargetableAt(true, 0));
            Assert.False(M10SSchedule.TargetableAt(false, 0));
            Assert.False(M10SSchedule.TargetableAt(true, 100));
            Assert.True(M10SSchedule.TargetableAt(false, 100));
            // 兩隻一起放機制的段落，兩隻都打得到。
            foreach (var at in new[] { 200, 250, 325, 460, 530.0 })
                Assert.True(M10SSchedule.TargetableAt(true, at) && M10SSchedule.TargetableAt(false, at));
            // 水牢期間兩隻都打不到。
            Assert.False(M10SSchedule.TargetableAt(true, 360) || M10SSchedule.TargetableAt(false, 360));
        }

        [Fact]
        public void Every_logged_branch_can_be_rolled()
        {
            var rolls = Enumerable.Range(0, 400).Select(seed => M10SBranches.Roll(new Random(seed))).ToArray();
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(2, rolls.Select(roll => roll.Spread[i]).Distinct().Count());
                Assert.Equal(M10SBranches.ObservedLanes[i], rolls.Select(roll => roll.Lanes[i]).Distinct().OrderBy(lane => lane));
                Assert.Equal(2, rolls.Select(roll => roll.Waves[i]).Distinct().Count());
            }
            for (var i = 0; i < 4; i++)
                Assert.Equal(2, rolls.Select(roll => roll.DoubleDip[i]).Distinct().Count());
            Assert.All(rolls, roll => Assert.False(roll.Spread[3]));
            Assert.All(rolls, roll => Assert.True(roll.Waves[0] >= WaveDirection.South && roll.Waves[2] <= WaveDirection.West));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Flame_floater_baits_stretch_the_tether_and_spare_everyone_else(int side)
        {
            for (var order = 0; order < 4; order++)
            {
                var from = FlameFloaterData.DashFrom(order, side);
                var bait = FlameFloaterData.Bait(order, side);
                Assert.True(System.Numerics.Vector2.Distance(from, bait) > FlameFloaterData.SafeTether + 1, $"第 {order + 1} 次的連線太短");
                Assert.True(Math.Abs(bait.X - 100) <= 19.5 && Math.Abs(bait.Y - 100) <= 19.5, "引導位置太靠近場邊");
                for (var other = 0; other < 4; other++)
                    Assert.False(FlameFloaterData.Hits(FlameFloaterData.Wait(other, side), from, bait, 0.5f), $"第 {order + 1} 次打到待命的 {other + 1}");
                // 引導的人站上去時，前面留下的火帶都不能在腳下。
                for (var earlier = 0; earlier < order; earlier++)
                    Assert.False(FlameFloaterData.OnFire(bait, FlameFloaterData.DashFrom(earlier, side), FlameFloaterData.Bait(earlier, side)),
                        $"第 {order + 1} 位站在第 {earlier + 1} 條火帶上");
            }
        }

        [Fact]
        public void Flame_floater_baiters_have_time_to_step_in_and_out()
        {
            for (var order = 0; order < 4; order++)
            {
                var walk = System.Numerics.Vector2.Distance(FlameFloaterData.Wait(order, 0), FlameFloaterData.Bait(order, 0)) / 6;
                // 前一次判定後才進場，判定前 1 秒要站定；引導完要在下一次判定前 1 秒離開。
                var before = M10SSchedule.FlameHit[order] - (order == 0 ? M10SSchedule.FlameFloater : M10SSchedule.FlameHit[order - 1]);
                Assert.True(walk + 1 <= before, $"第 {order + 1} 位來不及進場：走 {walk:0.0} 秒，只有 {before - 1:0.0} 秒");
                if (order < 3)
                    Assert.True(walk + 1 <= M10SSchedule.FlameHit[order + 1] - M10SSchedule.FlameHit[order], $"第 {order + 1} 位來不及離開");
            }
        }

        [Fact]
        public void Flame_floater_sides_match_the_logged_landing_spots()
        {
            // 〔FF Logs〕火紅跳到西邊那場：第 1 次衝到西南角、第 3 次從正西附近出發；跳到北邊那場衝到西北角。
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Boss(3), new System.Numerics.Vector2(80, 100)) < 0.1);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(0, 3), new System.Numerics.Vector2(80.8f, 119.2f)) < 1.5);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(2, 3), new System.Numerics.Vector2(85.6f, 119.4f)) < 1.5);
            Assert.True(System.Numerics.Vector2.Distance(FlameFloaterData.Bait(0, 0), new System.Numerics.Vector2(81.2f, 81.8f)) < 1.5);
        }

        private static float Gap(System.Numerics.Vector2 a, System.Numerics.Vector2 b) => System.Numerics.Vector2.Distance(a, b);

        /// <summary>從 a 走到 b 的路上離 center 最近的距離。</summary>
        private static float Closest(System.Numerics.Vector2 a, System.Numerics.Vector2 b, System.Numerics.Vector2 center)
            => Enumerable.Range(0, 41).Min(i => Gap(System.Numerics.Vector2.Lerp(a, b, i / 40f), center));

        private static bool OnFlame(System.Numerics.Vector2 position)
            => Enumerable.Range(0, 4).Any(order => FlameFloaterData.OnFire(position, FlameFloaterData.DashFrom(order, 0), FlameFloaterData.Bait(order, 0)));

        [Fact]
        public void Inferno_spots_do_not_overlap_and_avoid_the_flames()
        {
            for (var a = 0; a < 8; a++)
            {
                Assert.False(OnFlame(RedHotData.Inferno[a]), $"{a} 站在火帶上");
                Assert.True(Scene(RedHotData.Inferno[a], 1));
                for (var b = 0; b < 8; b++)
                    if (a != b)
                        Assert.True(Gap(RedHotData.Inferno[a], RedHotData.Inferno[b]) > RedHotData.InfernoRadius + 0.8, $"{a} 與 {b} 太近");
            }
        }

        private static bool Scene(System.Numerics.Vector2 position, float margin)
            => Math.Abs(position.X - 100) <= 20 - margin && Math.Abs(position.Y - 100) <= 20 - margin;

        [Fact]
        public void Everyone_leaves_the_inferno_without_crossing_another_ring()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var exit = RedHotData.Exit[slot];
                // MT 接著去拉火紅，路線在 The_tank_pulls_red_hot_to_the_planned_spot 檢查。
                var next = slot == 0 ? exit : RedHotData.Pocket;
                Assert.True(Gap(RedHotData.Inferno[slot], exit) > RedHotData.InfernoRadius + 0.5, $"{slot} 還在自己的火圈裡");
                // 走出自己的火圈要在火圈開始有傷害之前（1.8 秒，扣掉起步與判定延遲）。
                Assert.True(RedHotData.InfernoRadius / 6 + 0.15 + 0.5 < 1.8);
                for (var other = 0; other < 8; other++)
                {
                    if (other != slot)
                        Assert.True(Closest(RedHotData.Inferno[slot], exit, RedHotData.Inferno[other]) > RedHotData.InfernoRadius + 0.3, $"{slot} 離開時穿過 {other} 的火圈");
                    Assert.True(Closest(exit, next, RedHotData.Inferno[other]) > RedHotData.InfernoRadius + 0.3, $"{slot} 集合時穿過 {other} 的火圈");
                }
                Assert.False(OnFlame(exit));
            }
        }

        [Fact]
        public void The_channel_is_free_of_every_fire_even_when_the_aim_is_slightly_off()
        {
            // 火紅停的位置、最遠的人站的位置都有誤差。
            var random = new Random(1);
            for (var trial = 0; trial < 500; trial++)
            {
                System.Numerics.Vector2 Shake(System.Numerics.Vector2 at, double radius)
                {
                    var angle = random.NextDouble() * Math.PI * 2;
                    var distance = random.NextDouble() * radius;
                    return at + new System.Numerics.Vector2((float)(Math.Cos(angle) * distance), (float)(Math.Sin(angle) * distance));
                }
                var boss = Shake(RedHotData.BossGoal, 0.5);
                var farthest = Shake(RedHotData.Pocket, 0.4);
                var steps = RedHotData.ChannelSteps.Select(step => RedHotData.Channel(boss, farthest, step)).ToArray();
                for (var i = 0; i < steps.Length; i++)
                {
                    var spot = Shake(steps[i], 0.3);
                    Assert.True(Scene(spot, 0.5f));
                    Assert.False(RedHotData.OnCutbackFire(spot, boss, farthest), $"第 {i + 1} 步在火裡");
                    Assert.False(OnFlame(spot));
                    Assert.All(RedHotData.Inferno, ring => Assert.True(Gap(spot, ring) > RedHotData.InfernoRadius));
                    // 每一步都離開前一個火圈。
                    if (i > 0)
                        Assert.True(Gap(steps[i], steps[i - 1]) > RedHotData.PyrotationRadius, $"第 {i + 1} 步沒有離開火圈");
                }
            }
        }

        /// <summary>火紅起讀時停在哪裡，MT 都能把牠拉到定點；去程與回角落的路都不穿過火圈。</summary>
        [Theory]
        [InlineData(86.3f, 96.2f)]
        [InlineData(89, 95.5f)]
        [InlineData(93, 92.5f)]
        [InlineData(100, 86.2f)]
        public void The_tank_pulls_red_hot_to_the_planned_spot(float x, float y)
        {
            var start = new Vector2(x, y);
            var tank = RedHotData.PullSpot(start, RedHotData.Exit[0], RedHotData.BossGoal);
            var boss = RedHotData.Pursue(start, RedHotData.Exit[0], tank);
            Assert.True(Gap(boss, RedHotData.BossGoal) < 0.1, $"停在 {boss}");
            Assert.All(RedHotData.Inferno, ring => Assert.True(Closest(RedHotData.Exit[0], tank, ring) > RedHotData.InfernoRadius + 0.3
                && Closest(tank, RedHotData.Pocket, ring) > RedHotData.InfernoRadius + 0.3));
            // 坦克回到角落時不會再把火紅拉走。
            Assert.True(Gap(boss, RedHotData.Pocket) < RedHotData.BossStop - 0.5);
        }

        [Fact]
        public void Everyone_avoids_the_lane_and_lands_ready_for_the_splash()
        {
            foreach (WaveDirection wave in Enum.GetValues(typeof(WaveDirection)))
                foreach (var lane in new[] { -15, 0, 15 })
                    foreach (var spread in new[] { true, false })
                    {
                        var stand = Enumerable.Range(0, 8).Select(slot => WaveData.Stand(slot, wave, lane, spread)).ToArray();
                        var land = stand.Select(position => position + WaveData.Push(wave) * WaveData.Knockback).ToArray();
                        for (var a = 0; a < 8; a++)
                        {
                            Assert.True(Scene(stand[a], 1) && Scene(land[a], 1), $"{wave} {lane} {spread}：{a} 出場");
                            Assert.False(WaveData.InLane(stand[a], wave, lane), $"{wave} {lane} {spread}：{a} 在深藍那一道");
                            for (var b = 0; b < a; b++)
                            {
                                var gap = Gap(land[a], land[b]);
                                if (spread)
                                    Assert.True(gap > WaveData.SplashRadius + 1, $"{wave} {lane}：{a}、{b} 只隔 {gap}");
                                else if (a % 2 != b % 2)
                                    Assert.True(gap > WaveData.SlabRadius + 1);
                                else
                                    Assert.True(gap < 1);
                            }
                        }
                    }
        }

        [Fact]
        public void The_main_tank_group_stands_on_the_left_when_facing_the_wave()
        {
            // 浪從北邊來（往南推），面向北時左邊是西。
            Assert.True(WaveData.Stand(0, WaveDirection.South, 0, false).X < 100);
            Assert.True(WaveData.Stand(0, WaveDirection.North, 0, false).X > 100);
            Assert.True(WaveData.Stand(0, WaveDirection.West, 0, false).Y < 100); // 往西推，浪從東邊來；面向東時左邊是北
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Spin_spots_are_hit_once_and_dodge_the_second_volley(bool twice)
        {
            var boss = WaveData.BlueReturn;
            var spots = Enumerable.Range(0, 8).Select(slot => WaveData.Clock(boss, Math.PI, slot)).ToArray();
            var headings = spots.Select(spot => Math.Atan2(spot.X - boss.X, spot.Y - boss.Y)).ToArray();
            foreach (var spot in spots)
                Assert.Equal(1, headings.Count(heading => WaveData.InCone(spot, boss, heading, WaveData.SpinDegrees)));
            var second = twice ? headings : headings.SelectMany(value => new[] { value - Math.PI / 8, value + Math.PI / 8 }).ToArray();
            for (var slot = 0; slot < 8; slot++)
            {
                var stay = WaveData.Clock(boss, Math.PI, slot, turn: twice ? WaveData.SpinStep : 0);
                Assert.True(Scene(stay, 0.5f));
                Assert.DoesNotContain(second, heading => WaveData.InCone(stay, boss, heading, twice ? WaveData.SpinDegrees : WaveData.ReverseDegrees));
                Assert.True(Gap(stay, spots[slot]) / 6 < 1.6);
            }
        }

        /// <summary>滑板路線：四種場地都從上一個標記接著滑、停在這一次的標記上，中間沒有瞬移；兩隻首領互為對稱。</summary>
        [Theory]
        [InlineData(true, false)]
        [InlineData(true, true)]
        [InlineData(false, false)]
        [InlineData(false, true)]
        public void Board_glides_end_on_the_marker_without_jumps(bool redCentered, bool other)
        {
            foreach (var red in new[] { true, false })
                for (var round = 0; round < 4; round++)
                {
                    var (path, heading) = InsaneAirData.Glide(red, round, redCentered, other);
                    var label = $"{red} 第 {round + 1} 次";
                    Assert.Equal(8, path.Length);
                    Assert.Equal(InsaneAirData.Marker(red, round, redCentered == red), path.Last());
                    var from = round == 0 ? path[0] : InsaneAirData.Marker(red, round - 1, redCentered == red);
                    foreach (var point in path)
                    {
                        Assert.True(Scene(point, 0), label + " 出場");
                        Assert.True(Gap(from, point) < 8.5, $"{label} 一步 {Gap(from, point):F1} 公尺");
                        from = point;
                    }
                    Assert.False(double.IsNaN(heading));
                }
            // 同一個場地上兩隻首領走不同的軌跡，起點面向不會一樣。
            Assert.NotEqual(InsaneAirData.StartHeading(true, redCentered, other), InsaneAirData.StartHeading(false, redCentered, other));
        }

        /// <summary>照站位走完四次標記：只有該打到的人被打到，站的位置與走過去的路都沒有火。</summary>
        [Fact]
        public void Every_board_pattern_can_be_solved_without_standing_in_fire()
        {
            foreach (var pattern in InsaneAirData.First.Concat(InsaneAirData.Second))
            {
                var fires = new System.Collections.Generic.List<Func<System.Numerics.Vector2, bool>>();
                var label = string.Join("", pattern.Blue) + "/" + string.Join("", pattern.Red) + pattern.RedCentered;
                for (var round = 0; round < 4; round++)
                {
                    var stands = new System.Numerics.Vector2[8];
                    foreach (var red in new[] { true, false })
                        for (var rank = 0; rank < 4; rank++)
                            stands[rank * 2 + (red ? 0 : 1)] = InsaneAirData.Stand(red, round, pattern.RedCentered == red, (red ? pattern.Red : pattern.Blue)[round], rank);
                    for (var i = 0; i < 8; i++)
                    {
                        Assert.True(Scene(stands[i], 0.6f), $"{label} 第 {round + 1} 次 {i} 出場");
                        Assert.False(fires.Any(fire => fire(stands[i])), $"{label} 第 {round + 1} 次 {i} 站在火上 {stands[i]}");
                        if (round == 0)
                            continue;
                        var isRed = i % 2 == 0;
                        var from = InsaneAirData.StepBack(isRed, round - 1, pattern.RedCentered == isRed);
                        for (var step = 0; step <= 30; step++)
                            Assert.False(fires.Any(fire => fire(System.Numerics.Vector2.Lerp(from, stands[i], step / 30f))), $"{label} 第 {round + 1} 次 {i} 走過火");
                        Assert.True(Gap(from, stands[i]) / 6 < 3.5, $"{label} 第 {round + 1} 次 {i} 太遠");
                    }
                    foreach (var red in new[] { true, false })
                    {
                        var mechanic = (red ? pattern.Red : pattern.Blue)[round];
                        var marker = InsaneAirData.Marker(red, round, pattern.RedCentered == red);
                        var near = Enumerable.Range(0, 8).OrderBy(i => Gap(stands[i], marker)).ToArray();
                        var own = red ? 0 : 1;
                        if (mechanic == BoardMechanic.Buster)
                        {
                            Assert.Equal(own, near[0]);
                            Assert.All(Enumerable.Range(0, 8).Where(i => i != own), i => Assert.True(Gap(stands[i], stands[own]) > 6.8, $"{label} 第 {round + 1} 次 {i} 會吃到死刑"));
                            if (red)
                            {
                                var center = stands[own];
                                fires.Add(position => Gap(position, center) <= 6);
                            }
                            continue;
                        }
                        var baiters = near.Take(mechanic == BoardMechanic.Spread ? 4 : 1).ToArray();
                        Assert.All(baiters, i => Assert.Equal(own, i % 2));
                        var headings = InsaneAirData.Baited(marker, baiters.Select(i => stands[i]));
                        for (var i = 0; i < 8; i++)
                            Assert.True(headings.Count(heading => WaveData.InCone(stands[i], marker, heading, 45)) == (i % 2 == own ? 1 : 0), $"{label} 第 {round + 1} 次 {i} 被打到的次數不對");
                        if (red)
                            foreach (var heading in headings)
                                fires.Add(position => InsaneAirData.OnConeFire(position, marker, heading) && Gap(position, marker) > 0.5);
                    }
                }
            }
        }

        [Fact]
        public void Snaking_first_round_spreads_without_overlap()
        {
            foreach (var north in new[] { true, false })
            {
                var blue = SnakingData.SpinOrigin(north);
                var spots = Enumerable.Range(0, 4).Select(rank => SnakingData.SpinSpot(blue, rank)).ToArray();
                var headings = spots.Select(spot => Math.Atan2(spot.X - blue.X, spot.Y - blue.Y)).ToArray();
                Assert.All(spots, spot => Assert.True(Scene(spot, 0.5f)));
                Assert.All(spots, spot => Assert.Equal(1, headings.Count(value => WaveData.InCone(spot, blue, value, 30))));
                var dodge = SnakingData.SpinDodge(blue);
                Assert.All(headings, value => Assert.False(WaveData.InCone(dodge, blue, value, 34) || WaveData.InCone(dodge, blue, value - Math.PI / 8, 19) || WaveData.InCone(dodge, blue, value + Math.PI / 8, 19)));
                Assert.All(spots, spot => Assert.True(Gap(spot, dodge) / 6 < 1.7));
            }
            foreach (var set in new[] { SnakingData.FirstFire, SnakingData.SecondFire })
                for (var a = 0; a < 4; a++)
                    for (var b = 0; b < a; b++)
                        Assert.True(Gap(set[a], set[b]) > SnakingData.FireRadius + 0.7);
        }

        /// <summary>分攤時站在靠浪那一側的標點上（標點離中心 13）〔攻略〕MMW。</summary>
        [Fact]
        public void Deep_blue_stacks_wait_on_the_markers_facing_the_wave()
        {
            foreach (var slot in Enumerable.Range(0, 8))
                Assert.Equal(87, WaveData.Stand(slot, WaveDirection.South, 0, false).Y, 1); // 浪從北邊來
        }

        /// <summary>坦克一個人在靠場中的一側，其他三人往外側角落緊排〔攻略〕MMW。</summary>
        [Fact]
        public void Snaking_spin_leaves_the_tank_alone_on_the_inner_side()
        {
            foreach (var north in new[] { true, false })
            {
                var blue = SnakingData.SpinOrigin(north);
                Assert.True(Math.Abs(SnakingData.SpinSpot(blue, 0).Y - 100) < Math.Abs(blue.Y - 100));
                for (var rank = 1; rank < 4; rank++)
                    Assert.True(Math.Abs(SnakingData.SpinSpot(blue, rank).Y - 100) > Math.Abs(blue.Y - 100));
            }
        }

        [Fact]
        public void Second_fire_runs_tank_melee_healer_ranged_from_the_west()
            => Assert.Equal(new[] { 0, 2, 1, 3 }, Enumerable.Range(0, 4).OrderBy(rank => SnakingData.SecondFire[rank].X).ToArray());

        /// <summary>最後的旋水：八方貼著場邊，斜角站到角落；雙重時沿著場邊逆時針移到縫裡，兩下都不重疊。</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Last_spin_uses_the_arena_edge(bool twice)
        {
            var spots = Enumerable.Range(0, 8).Select(slot => WaveData.EdgeClock(slot)).ToArray();
            double Heading(Vector2 spot) => Math.Atan2(spot.X - 100, spot.Y - 100);
            var headings = spots.Select(Heading).ToArray();
            Assert.True(Gap(spots[4], new Vector2(81.7f, 118.3f)) < 0.1); // D1 在西南角
            var second = twice ? headings : headings.SelectMany(value => new[] { value - Math.PI / 8, value + Math.PI / 8 }).ToArray();
            var stay = Enumerable.Range(0, 8).Select(slot => WaveData.EdgeClock(slot, twice ? -WaveData.SpinStep : 0)).ToArray();
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.True(Scene(spots[slot], 1) && Scene(stay[slot], 1));
                Assert.Equal(1, headings.Count(value => WaveData.InCone(spots[slot], WaveData.Center, value, WaveData.SpinDegrees)));
                Assert.DoesNotContain(second, value => WaveData.InCone(stay[slot], WaveData.Center, value, (twice ? WaveData.SpinDegrees : WaveData.ReverseDegrees) + 2));
                Assert.True(Gap(spots[slot], stay[slot]) / 7.8 < 1.5);
                for (var other = 0; other < slot; other++)
                    Assert.True(Gap(stay[slot], stay[other]) > RedHotData.InfernoRadius + 1);
                // 放完火圈到場中，蒸氣（半徑 9）打不到。
                Assert.True(Gap(stay[slot], WaveData.Center) > SnakingData.SteamRadius + 2);
            }
        }

        [Fact]
        public void Snaking_dive_and_aerial_splash_have_room()
        {
            Assert.All(SnakingData.SecondFire, spot => Assert.False(WaveData.InCone(spot, SnakingData.DiveOrigin, 0, 124)));
            Assert.False(WaveData.InCone(SnakingData.WaterWait, SnakingData.DiveOrigin, 0, 128));
            for (var a = 0; a < 4; a++)
            {
                var spot = SnakingData.Aerial(a, true);
                Assert.True(Gap(SnakingData.WaterWait, spot) / 6 < 1.8);
                Assert.All(SnakingData.SecondFire, fire => Assert.True(Gap(fire, spot) > 5.6));
                for (var b = 0; b < a; b++)
                    Assert.True(Gap(spot, SnakingData.Aerial(b, true)) > 5.6);
            }
            Assert.All(SnakingData.SecondFire, fire => Assert.True(Gap(fire, SnakingData.Aerial(0, false)) > 6.5));
            // 第一輪火圈的蒸氣爆發時，火組不在範圍裡。
            Assert.All(SnakingData.LeaveSecondFire, spot => Assert.All(SnakingData.FirstFire, fire => Assert.True(Gap(fire, spot) > SnakingData.SteamRadius + 0.4)));
            for (var rank = 0; rank < 4; rank++)
                Assert.True(Gap(SnakingData.LeaveSecondFire[rank], SnakingData.SecondFire[rank]) > SnakingData.FireRadius + 0.5);
        }

        [Fact]
        public void Flame_jumps_go_tank_ranged_melee_healer()
        {
            var at = SnakingData.JumpWait.ToArray();
            var red = new System.Numerics.Vector2(100, 100);
            for (var jump = 0; jump < 4; jump++)
            {
                var order = Enumerable.Range(0, 4).OrderByDescending(rank => Gap(at[rank], red)).ToArray();
                Assert.Equal(SnakingData.JumpOrder[jump], order[0]);
                Assert.True(Gap(at[order[0]], red) > Gap(at[order[1]], red) + 0.8, $"第 {jump + 1} 跳差距太小");
                var center = at[order[0]];
                // 水組的坦克、遠程、近戰和同職能的火組疊在一起，位置與退路都相同。
                Assert.All(order.Skip(1), rank => Assert.True(Gap(at[rank], center) > SnakingData.JumpRadius - 0.01, $"第 {jump + 1} 跳打到 {rank}"));
                Assert.True(Gap(SnakingData.WaterDuringJumps, center) > SnakingData.JumpRadius + 0.6);
                red = center;
                at[order[0]] = SnakingData.JumpSafe[order[0]];
            }
        }

        [Fact]
        public void Snaking_wave_and_cutback_have_room()
        {
            var puddles = SnakingData.FirstFire.Concat(SnakingData.SecondFire).Concat(SnakingData.JumpWait).ToArray();
            foreach (var lane in new[] { -15, 0 })
            {
                foreach (var (spread, dive) in new[] { (true, true), (true, false), (false, true) })
                {
                    var land = Enumerable.Range(0, 4).Select(rank => SnakingData.WaterLand(rank, lane, spread, dive)).ToArray();
                    var fire = SnakingData.FireLand(lane);
                    foreach (var spot in land.Concat(new[] { fire, SnakingData.HealerWait, SnakingData.HealerApproach(lane) }))
                    {
                        // 水坦被推過來，起點往南 10 公尺；其他人站定。
                        var start = spot == land[0] ? spot + new System.Numerics.Vector2(0, 10) : spot;
                        Assert.True(Scene(start, 0.9f) && (spot == SnakingData.HealerApproach(lane) || !WaveData.InLane(start, WaveDirection.North, lane)), $"{lane} {spot}");
                        Assert.All(SnakingData.FirstFire.Concat(SnakingData.SecondFire), center => Assert.True(Gap(center, spot) > 5.3 && Gap(center, start) > 5.3));
                        Assert.All(SnakingData.JumpWait, center => Assert.True(Gap(center, spot) > 6.3 && Gap(center, start) > 6.3, $"{lane} {spot} 踩到 {center}"));
                    }
                    // 分散不能打到火組；分攤時火補以外的火組一起分〔攻略〕MMW。
                    Assert.All(land, spot => Assert.True(spread ? Gap(spot, fire) > 5.8 : Gap(spot, fire) < 0.1, $"{lane} {spread} 水組與火組的距離不對"));
                    Assert.All(land, spot => Assert.True(Gap(spot, SnakingData.HealerApproach(lane)) > 5.9 && Gap(spot, SnakingData.HealerWait) > 5.9, $"{lane} {spread} 打到火補"));
                    if (spread)
                        for (var a = 0; a < 4; a++)
                            for (var b = 0; b < a; b++)
                                Assert.True(Gap(land[a], land[b]) > 5.8);
                    // 火補最後才離開，趕得到乘浪的位置。
                    Assert.True(Gap(SnakingData.JumpWait[1], SnakingData.HealerWait) / 7.8 < 3.6); // 趕路 1.3 倍，有 4 秒
                    Assert.True(Gap(SnakingData.HealerWait, SnakingData.HealerApproach(lane)) / 7.8 < 2);
                    Assert.True(Gap(SnakingData.HealerApproach(lane), SnakingData.CutbackBait(lane)) / 7.8 < 1.4);
                }
                var red = SnakingData.RedStop(lane);
                System.Numerics.Vector2 bait = SnakingData.CutbackBait(lane), under = SnakingData.UnderRed(lane);
                foreach (var spot in new[] { bait, under })
                    Assert.All(puddles, center => Assert.True(Gap(center, spot) > SnakingData.SteamRadius + 0.4, $"{lane} {center} 的蒸氣"));
                // 火補在圈外（半徑 4）、是最遠的人，而且在衝鋒的正前方。
                Assert.True(Gap(red, bait) > 6 && Gap(red, bait) > Gap(red, under) + 3 && bait.X == red.X && bait.Y < red.Y);
                // 回切後火區約 2.6 秒才有傷害，火補要穿過火紅走進縫裡。
                Assert.True(Gap(bait, SnakingData.Channel(lane, 5)) / 7.8 < 2.2);
                foreach (var distance in new[] { 5f, 12.5f })
                {
                    var spot = SnakingData.Channel(lane, distance);
                    Assert.False(RedHotData.OnCutbackFire(spot, red, bait));
                    Assert.All(SnakingData.FirstFire.Concat(SnakingData.SecondFire), center => Assert.True(Gap(center, spot) > 5.3));
                    Assert.All(SnakingData.JumpWait, center => Assert.True(Gap(center, spot) > 6.3));
                }
                // 水坦站在縫的底端，被推就會出場，所以要開防擊退〔攻略〕。
                Assert.True(Scene(SnakingData.Channel(lane, 12.5f), 1) && !Scene(SnakingData.Channel(lane, 22.5f), 0));
                Assert.True(Gap(SnakingData.Channel(lane, 5), SnakingData.Channel(lane, 12.5f)) > 6.8);
            }
        }

        [Theory]
        [InlineData(new[] { 0, 2, 4, 6 }, new[] { 0, 2, 4, 6 })]
        [InlineData(new[] { 7, 1, 5, 3 }, new[] { 1, 3, 5, 7 })]
        [InlineData(new[] { 0, 4, 5, 6 }, new[] { 0, 5, 4, 6 })]
        public void Snake_teams_are_arranged_by_role(int[] slots, int[] expected) => Assert.Equal(expected, SnakingData.Arrange(slots));

        [Fact]
        public void Snake_team_with_two_tanks_fills_the_gap()
        {
            Assert.Equal(new[] { 0, 1, 4, 6 }, SnakingData.Arrange(new[] { 0, 1, 4, 6 }));
        }

        [Fact]
        public void Grave_lines_cross_or_spare_the_cage()
        {
            System.Numerics.Vector2 red = GraveData.RedStart, blue = GraveData.BlueStart;
            for (var round = 0; round < 6; round++)
            {
                System.Numerics.Vector2 toRed = GraveData.RedLine(round), toBlue = GraveData.BlueLine(round), others = GraveData.Others(round);
                Assert.True(GraveData.DistanceToLine(GraveData.Center, red, toRed) < 7, $"第 {round + 1} 輪火線沒有穿過水牢");
                Assert.True(GraveData.DistanceToLine(GraveData.Center, blue, toBlue) > 8.8, $"第 {round + 1} 輪水線碰到水牢");
                Assert.True(Gap(red, toRed) > GraveData.SafeTether && Gap(blue, toBlue) > GraveData.SafeTether + 0.2);
                Assert.True(GraveData.DistanceToLine(toBlue, red, toRed) > 5 && GraveData.DistanceToLine(toRed, blue, toBlue) > 5, $"第 {round + 1} 輪兩條線互相打到");
                Assert.True(GraveData.DistanceToLine(others, red, toRed) > 5 && GraveData.DistanceToLine(others, blue, toBlue) > 5, $"第 {round + 1} 輪打到沒有線的人");
                foreach (var spot in new[] { toRed, toBlue, others })
                    Assert.True(Gap(spot, GraveData.Center) < 19.5);
                red = toRed;
                blue = toBlue;
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Split_arena_spin_can_be_dodged(bool twice)
        {
            var blue = GraveData.BlueEast;
            var spots = new System.Collections.Generic.List<(System.Numerics.Vector2 First, System.Numerics.Vector2 Second)>();
            foreach (var far in new[] { true, false })
                for (var rank = 0; rank < 4; rank++)
                    spots.Add((GraveData.Spin(far, rank), GraveData.SpinDodge(far, rank, twice)));
            double Heading(System.Numerics.Vector2 to) => Math.Atan2(to.X - blue.X, to.Y - blue.Y);
            var random = new Random(3);
            for (var trial = 0; trial < 300; trial++)
            {
                System.Numerics.Vector2 Shake(System.Numerics.Vector2 at) => at + new System.Numerics.Vector2((float)(random.NextDouble() - 0.5) * 0.16f, (float)(random.NextDouble() - 0.5) * 0.16f);
                var first = spots.Select(item => Shake(item.First)).ToArray();
                var headings = first.Select(Heading).ToArray();
                Assert.All(first, spot => Assert.Equal(1, headings.Count(value => WaveData.InCone(spot, blue, value, 30))));
                var second = twice ? headings : headings.SelectMany(value => new[] { value - Math.PI / 8, value + Math.PI / 8 }).ToArray();
                for (var i = 0; i < 8; i++)
                {
                    var spot = Shake(spots[i].Second);
                    Assert.True(Math.Abs(spot.X - 100) > 4.6 && Scene(spot, 0.6f));
                    Assert.False(second.Any(value => WaveData.InCone(spot, blue, value, twice ? 30 : 15)), $"{i} 被第二下打到");
                    Assert.True(Gap(spots[i].First, spots[i].Second) / 6 < 1.7, $"{i} 太遠");
                }
            }
        }

        [Fact]
        public void Split_arena_steam_pairs_and_wave_have_room()
        {
            var corners = GraveData.CornerFire.Concat(GraveData.CornerFire.Select(spot => GraveData.Mirror(spot, true))).ToArray();
            for (var a = 0; a < 4; a++)
                for (var b = 0; b < a; b++)
                    Assert.True(Gap(GraveData.CornerFire[a], GraveData.CornerFire[b]) > 5.7);
            var headings = Enumerable.Range(0, 4).SelectMany(rank => new[] { GraveData.Spin(true, rank), GraveData.Spin(false, rank) })
                .Select(spot => Math.Atan2(spot.X - 112, spot.Y - 100)).ToArray();
            var band = GraveData.BandHits(GraveData.BlueEast, headings).ToArray();
            Assert.Equal(4, band.Length);
            foreach (var north in new[] { true, false })
            {
                // 蒸氣的位置隨旋水左右鏡像，兩個半場都要安全。
                Assert.All(corners.Concat(band), center => Assert.True(Gap(GraveData.AfterSpin(north), center) > 9.2, $"{north} {center}"));
                Assert.All(corners, center => Assert.True(Gap(GraveData.Pair(north), center) > 5.7));
                Assert.True(Gap(GraveData.AfterSpin(north), GraveData.Pair(north)) / 6 < 2.4);
            }
            foreach (var lane in new[] { -15, 0, 15 })
                foreach (var east in new[] { true, false })
                {
                    // MT 讓浪推，其他人開防擊退站定。
                    var start = GraveData.WaveStart(lane, east);
                    var land = start + new System.Numerics.Vector2(east ? 10 : -10, 0);
                    var stand = GraveData.WaveStand(lane);
                    Assert.False(WaveData.InLane(start, WaveDirection.East, lane) || WaveData.InLane(stand, WaveDirection.East, lane));
                    Assert.True(Gap(land, stand) / 7.8 < 1);
                    foreach (var spot in new[] { start, land, stand })
                    {
                        Assert.True(spot.X > 81 && spot.X < 95.5);
                        Assert.All(corners, center => Assert.True(Gap(spot, center) > 5.05, $"{lane} {east} {spot}"));
                        Assert.True(Gap(spot, GraveData.Pair(true)) > 6.5 && Gap(spot, GraveData.Pair(false)) > 6.5);
                    }
                    Assert.True(Gap(stand, GraveData.AfterWave) / 6 < 1.6);
                }
            Assert.All(corners.Concat(new[] { GraveData.Pair(true), GraveData.Pair(false), GraveData.Center, new System.Numerics.Vector2(100, 85), new System.Numerics.Vector2(100, 115) }),
                center => Assert.True(Gap(GraveData.AfterWave, center) > 9.3, $"{center}"));
        }

        [Fact]
        public void Fire_team_waits_between_spins()
        {
            foreach (var north in new[] { true, false })
            {
                var blue = SnakingData.SpinOrigin(north);
                var headings = Enumerable.Range(0, 4).Select(rank => SnakingData.SpinSpot(blue, rank)).Select(spot => Math.Atan2(spot.X - blue.X, spot.Y - blue.Y)).ToArray();
                for (var rank = 0; rank < 4; rank++)
                {
                    var spot = SnakingData.FireBetweenSpins(north, rank);
                    Assert.All(SnakingData.FirstFire, fire => Assert.True(Gap(spot, fire) > SnakingData.FireRadius + 0.5, $"{north} {rank} 在火裡"));
                    Assert.True(Gap(spot, SnakingData.FirstFire[rank]) / 7.8 < 2.4, $"{north} {rank} 太遠");
                    foreach (var heading in headings)
                    {
                        Assert.False(WaveData.InCone(spot, blue, heading, WaveData.SpinDegrees + 2), $"{north} {rank} 雙重");
                        foreach (var side in new[] { -1, 1 })
                            Assert.False(WaveData.InCone(spot, blue, heading + side * WaveData.SpinStep * Math.PI / 180, WaveData.ReverseDegrees + 2), $"{north} {rank} 反向");
                    }
                }
            }
        }

        [Fact]
        public void Gather_after_insane_air_is_not_on_fire()
        {
            foreach (var pattern in InsaneAirData.First.Concat(InsaneAirData.Second))
            {
                var fires = new List<Func<Vector2, bool>>();
                for (var round = 0; round < 4; round++)
                {
                    var centered = pattern.RedCentered;
                    var marker = InsaneAirData.Marker(true, round, centered);
                    var mechanic = pattern.Red[round];
                    var stands = Enumerable.Range(0, 4).Select(rank => InsaneAirData.Stand(true, round, centered, mechanic, rank)).ToArray();
                    if (mechanic == BoardMechanic.Buster)
                        fires.Add(spot => Gap(spot, stands[0]) <= InsaneAirData.BusterRadius);
                    else
                        foreach (var heading in InsaneAirData.Baited(marker, mechanic == BoardMechanic.Spread ? stands : stands.Take(1)))
                            fires.Add(spot => InsaneAirData.OnConeFire(spot, marker, heading));
                }
                bool Burning(Vector2 spot) => fires.Any(fire => fire(spot));
                bool Near(Vector2 spot) => Burning(spot) || Enumerable.Range(0, 4).Any(side => Burning(spot + WaveData.Direction(side * 90)));
                // 偶數位是火紅那一組，第四次判定後各自退到標記內側再集合。
                Vector2 From(int slot) => InsaneAirData.StepBack(slot % 2 == 0, 3, slot % 2 == 0 ? pattern.RedCentered : !pattern.RedCentered);
                var shift = new Vector2(InsaneAirData.GatherShift(Near, From), 0);
                for (var slot = 0; slot < 8; slot++)
                    for (var step = 1; step < 20; step++)
                        Assert.False(Burning(Vector2.Lerp(From(slot), InsaneAirData.Gather(slot) + shift, step / 20f)), $"{slot} 走過去會踩到火（折回中央的是火紅：{pattern.RedCentered}）");
                for (var slot = 0; slot < 8; slot++)
                    for (var turn = 0; turn < 8; turn++)
                        Assert.False(Burning(InsaneAirData.Gather(slot) + shift + WaveData.Direction(turn * Math.PI / 4) * (slot < 2 ? 0.5f : 1.5f)), $"{slot} 站在火裡");
            }
        }

        /// <summary>解除後的大圈半徑 15，只能炸到自己這一隊。</summary>
        [Fact]
        public void Cleansed_player_does_not_reach_the_other_team()
        {
            foreach (var pattern in InsaneAirData.Second)
                for (var round = 2; round < 4; round++)
                {
                    var from = InsaneAirData.StepBack(true, round, pattern.RedCentered);
                    for (var rank = 0; rank < 4; rank++)
                        Assert.True(Gap(from, InsaneAirData.Stand(false, round, !pattern.RedCentered, pattern.Blue[round], rank)) > 15,
                            $"第 {round + 1} 次 {pattern.Blue[round]} 水組 {rank} 被火組的大圈炸到");
                }
        }
    }
}
