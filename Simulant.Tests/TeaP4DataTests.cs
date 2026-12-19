using Simulant.Content.U5a.Data;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using static Simulant.Content.U5a.Data.TeaP4Data;

namespace Simulant.Tests
{
    /// <summary>絕亞 P4（完美亞歷山大）的站位與分配規則（繁中服分支新增；數值來源〔記錄檔〕使用者的一場 ACT 記錄）。</summary>
    public class TeaP4DataTests
    {
        private const float ArenaLimit = 19.5f;

        private static bool InsideArena(Vector2 position) => Vector2.Distance(position, Center) <= ArenaLimit;

        /// <summary>以 position 為中心、半徑 radius 的圓周與中心上的取樣點。</summary>
        private static IEnumerable<Vector2> Around(Vector2 position, float radius)
        {
            yield return position;
            for (var i = 0; i < 16; i++)
            {
                var angle = i * Math.PI / 8;
                yield return position + new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * radius;
            }
        }

        private static void AssertNear(Vector2 expected, Vector2 actual, float tolerance)
            => Assert.True(Vector2.Distance(expected, actual) <= tolerance, $"預期 {expected}，實際 {actual}（容許 {tolerance}）。");

        [Fact]
        public void Compass_and_bearing_follow_the_project_convention()
        {
            AssertNear(new Vector2(100, 90), Compass(0, 10), 0.001f);
            AssertNear(new Vector2(110, 100), Compass(90, 10), 0.001f);
            AssertNear(new Vector2(100, 110), Compass(180, 10), 0.001f);
            Assert.Equal(90, BearingOf(new Vector2(110, 100)), 3);
            Assert.Equal(270, BearingOf(new Vector2(90, 100)), 3);
            AssertNear(new Vector2(110, 100), Rotate(new Vector2(100, 90), 90), 0.001f);
            // 面向：0 南、π/2 東。
            Assert.Equal(0, HeadingTo(Center, new Vector2(100, 110)), 3);
            Assert.Equal(Math.PI / 2, HeadingTo(Center, new Vector2(110, 100)), 3);
        }

        [Fact]
        public void Shuffle_is_a_permutation()
        {
            var random = new Random(7);
            for (var i = 0; i < 50; i++)
                Assert.Equal(Enumerable.Range(0, PartySize), Shuffle(random, PartySize).OrderBy(x => x));
        }

        [Fact]
        public void Standing_spots_are_inside_the_arena()
        {
            Assert.All(OpeningSpots.Concat(UptimeSpots).Concat(GuidanceSpreadSpots).Concat(PrisonCells), spot => Assert.True(InsideArena(spot)));
            Assert.Equal(PartySize, OpeningSpots.Length);
            Assert.Equal(PartySize, UptimeSpots.Length);
        }

        // ── 終審判決 ──

        [Fact]
        public void Verdict_roles_are_one_one_three_three()
        {
            var random = new Random(1);
            for (var i = 0; i < 100; i++)
            {
                var roles = VerdictRoles(random);
                Assert.Equal(1, roles.Count(role => role == VerdictRole.OrangeBait));
                Assert.Equal(1, roles.Count(role => role == VerdictRole.PurpleBait));
                Assert.Equal(3, roles.Count(role => role == VerdictRole.Orange));
                Assert.Equal(3, roles.Count(role => role == VerdictRole.Purple));
            }
        }

        [Fact]
        public void Verdict_march_ends_in_the_north_without_touching_the_orange_bait()
        {
            // 強制移動開始時橘色誘導在 A，並往北退到 (100, 82)；隊員在集合點附近 0.6 米內任一點、紫色誘導 0.2 米內任一點。
            foreach (var start in Around(VerdictCrowdSpot, 0.6f))
            {
                foreach (var purpleBait in Around(VerdictPurpleBaitSpot, 0.2f))
                {
                    var purpleEnd = MarchEnd(start, purpleBait, false);
                    Assert.True(InsideArena(purpleEnd), $"紫色走到 {purpleEnd}");
                    Assert.True(purpleEnd.Y < 100, "紫色往北走");
                }
                var orangeEnd = MarchEnd(start, VerdictOrangeBaitSpot, true);
                Assert.True(InsideArena(orangeEnd));
                Assert.True(Vector2.Distance(orangeEnd, VerdictOrangeBaitRetreat) > ContactDistance + 6, $"橘色走到 {orangeEnd}");
            }
            // 兩者重疊時往北。
            Assert.Equal(Math.PI, MarchHeading(VerdictCrowdSpot, VerdictCrowdSpot, true), 3);
        }

        // ── 制導 ──

        [Fact]
        public void Guidance_spread_spots_are_far_enough_apart()
        {
            for (var a = 0; a < PartySize; a++)
                for (var b = a + 1; b < PartySize; b++)
                    Assert.True(Vector2.Distance(GuidanceSpreadSpots[a], GuidanceSpreadSpots[b]) > GuidanceRadius + 0.8f, $"{a} 和 {b} 太近");
        }

        [Fact]
        public void Guidance_stack_groups_are_four_and_four_with_one_target_each()
        {
            for (var first = 0; first < PartySize; first++)
            {
                for (var second = 0; second < PartySize; second++)
                {
                    if (first == second)
                        continue;
                    var north = GuidanceStackNorth(first, second);
                    Assert.Equal(4, north.Count(x => x));
                    Assert.NotEqual(north[first], north[second]);
                }
            }
            // 〔記錄檔〕點名 ST、D4：坦克與治療在北、DPS 在南，不用換。
            Assert.Equal(new[] { true, true, true, true, false, false, false, false }, GuidanceStackNorth(ST, D4));
            Assert.True(Vector2.Distance(GuidanceNorthStack, GuidanceSouthStack) > 2 * GuidanceRadius + 1.6f);
        }

        // ── 未來觀測α ──

        [Fact]
        public void Alpha_roles_are_one_one_three_three()
        {
            var random = new Random(2);
            for (var i = 0; i < 100; i++)
            {
                var roles = AlphaRoles(random);
                Assert.Equal(1, roles.Count(role => role == AlphaRole.Solidarity));
                Assert.Equal(1, roles.Count(role => role == AlphaRole.Defamation));
                Assert.Equal(3, roles.Count(role => role == AlphaRole.Severity));
                Assert.Equal(3, roles.Count(role => role == AlphaRole.None));
            }
        }

        [Fact]
        public void Alpha_spots_match_the_record()
        {
            // 〔記錄檔〕729.54：安全的是北偏西；污名 (92.97, 83.91)、重罰組 (103.83, 117.69)、連帶與無 (108.1, 115.9) 附近。
            AssertNear(new Vector2(92.97f, 83.91f), AlphaSpot(AlphaRole.Defamation, CloneSpot.NorthNorthWest, AlphaLayout.Record), 0.6f);
            AssertNear(new Vector2(103.83f, 117.69f), AlphaSpot(AlphaRole.Severity, CloneSpot.NorthNorthWest, AlphaLayout.Record), 0.6f);
            AssertNear(new Vector2(108.1f, 115.9f), AlphaSpot(AlphaRole.None, CloneSpot.NorthNorthWest, AlphaLayout.Record), 0.6f);
            Assert.Equal(AlphaSpot(AlphaRole.None, CloneSpot.NorthNorthWest, AlphaLayout.Record),
                AlphaSpot(AlphaRole.Solidarity, CloneSpot.NorthNorthWest, AlphaLayout.Record));
            // 照攻略時兩組左右對調。
            Assert.True(AlphaSpot(AlphaRole.Severity, CloneSpot.NorthNorthWest, AlphaLayout.Guide).X
                > AlphaSpot(AlphaRole.None, CloneSpot.NorthNorthWest, AlphaLayout.Guide).X);
        }

        [Fact]
        public void Alpha_cross_order_goes_west_to_east_without_the_safe_clone()
        {
            Assert.Equal(new[] { CloneSpot.WestNorthWest, CloneSpot.NorthNorthEast, CloneSpot.EastNorthEast }, AlphaCrossOrder(CloneSpot.NorthNorthWest));
            Assert.Equal(new[] { CloneSpot.WestNorthWest, CloneSpot.NorthNorthWest, CloneSpot.EastNorthEast }, AlphaCrossOrder(CloneSpot.NorthNorthEast));
        }

        [Fact]
        public void Clones_stand_on_the_ring_and_face_the_center()
        {
            foreach (CloneSpot spot in Enum.GetValues(typeof(CloneSpot)))
            {
                Assert.Equal(CloneRadius, Vector2.Distance(ClonePosition(spot), Center), 3);
                var facing = ClonePosition(spot) + new Vector2((float)Math.Sin(CloneHeading(spot)), (float)Math.Cos(CloneHeading(spot))) * (float)CloneRadius;
                AssertNear(Center, facing, 0.01f);
            }
            // 〔記錄檔〕東北偏東的分身在 (121.71, 91.01)、北偏西在 (91.01, 78.29)。
            AssertNear(new Vector2(121.71f, 91.01f), ClonePosition(CloneSpot.EastNorthEast), 0.05f);
            AssertNear(new Vector2(91.01f, 78.29f), ClonePosition(CloneSpot.NorthNorthWest), 0.05f);
        }

        [Fact]
        public void Alpha_spots_are_safe()
        {
            foreach (var safe in AlphaSafeCandidates)
                foreach (var layout in new[] { AlphaLayout.Record, AlphaLayout.Guide })
                    AssertAlphaSpotsSafe(safe, layout);
        }

        private static void AssertAlphaSpotsSafe(CloneSpot safe, AlphaLayout layout)
        {
            var cross = ActionArea.Cross(CrossLength, CrossWidth);
            var roles = new[] { AlphaRole.Solidarity, AlphaRole.Defamation, AlphaRole.Severity, AlphaRole.None };
            foreach (var role in roles)
            {
                var spot = AlphaSpot(role, safe, layout);
                Assert.True(InsideArena(spot));
                var inward = Vector2.Normalize(Center - spot);
                // 隨機偏移之內、以及照攻略踏出 1 米時，都不在三道十字裡。
                foreach (var point in Around(spot, AlphaJitter).Concat(Around(spot + inward * MotionStep, AlphaJitter)))
                    foreach (var clone in AlphaCrossOrder(safe))
                        Assert.False(cross.Contains(point, ClonePosition(clone), CloneHeading(clone)), $"{role} 的 {point} 在 {clone} 的十字裡");
            }

            // 污名（30 米）打不到其他人。
            var defamation = AlphaSpot(AlphaRole.Defamation, safe, layout);
            foreach (var role in new[] { AlphaRole.Solidarity, AlphaRole.Severity, AlphaRole.None })
                Assert.True(Vector2.Distance(defamation, AlphaSpot(role, safe, layout)) > DefamationRadius + 2 * AlphaJitter);

            // 重罰組在連帶（4 米）外。
            Assert.True(Vector2.Distance(AlphaSpot(AlphaRole.Severity, safe, layout), AlphaSpot(AlphaRole.Solidarity, safe, layout))
                > SolidarityRadius + 2 * AlphaJitter);
        }

        // ── 未來觀測β ──

        private static Vector2 BetaMarchEnd(int role)
        {
            if (role == BetaPurpleBait || role == BetaOrangeBait)
                return BetaStartSpot(role);
            var toward = !IsPurple(role);
            var source = BetaStartSpot(toward ? BetaOrangeBait : BetaPurpleBait);
            return MarchEnd(BetaStartSpot(role), source, toward);
        }

        [Fact]
        public void Beta_march_ends_inside_the_arena()
        {
            for (var role = 2; role < PartySize; role++)
            {
                var toward = !IsPurple(role);
                var source = BetaStartSpot(toward ? BetaOrangeBait : BetaPurpleBait);
                var jitter = IsPurple(role) ? BetaPurpleJitter : 0.3f;
                foreach (var start in Around(BetaStartSpot(role), jitter))
                {
                    foreach (var bait in Around(source, IsPurple(role) ? BetaPurpleJitter : 0.3f))
                    {
                        var end = MarchEnd(start, bait, toward);
                        Assert.True(InsideArena(end), $"分工 {role} 走到 {end}");
                        if (toward)
                            Assert.True(Vector2.Distance(end, bait) > ContactDistance + 2, $"分工 {role} 走到 {end}，碰到橘色誘導");
                    }
                }
            }
            // 〔記錄檔〕紫色無連線往西、紫色禁止接近往西南、紫色強制接近往西北。
            Assert.True(BetaMarchEnd(2).X < 100 && Math.Abs(BetaMarchEnd(2).Y - 100) < 2);
            Assert.True(BetaMarchEnd(6).Y > 110);
            Assert.True(BetaMarchEnd(4).Y < 90);
        }

        [Fact]
        public void Beta_pairs_and_stack_after_the_march()
        {
            Assert.True(Vector2.Distance(BetaAfterMarchSpot(4), BetaAfterMarchSpot(5)) + 1.2f <= NearPairDistance);
            Assert.True(Vector2.Distance(BetaAfterMarchSpot(6), BetaAfterMarchSpot(7)) - 1.0f >= FarPairDistance);
            foreach (var role in BetaStackRoles)
                Assert.True(Vector2.Distance(BetaAfterMarchSpot(role), BetaAfterMarchSpot(BetaSolidarity)) + 1.2f <= SolidarityRadius);
            foreach (var role in BetaJumpRoles)
                Assert.True(Vector2.Distance(BetaAfterMarchSpot(role), BetaAfterMarchSpot(BetaSolidarity)) > SolidarityRadius + 1);
            Assert.All(Enumerable.Range(0, PartySize), role => Assert.True(InsideArena(BetaAfterMarchSpot(role))));
        }

        [Fact]
        public void Beta_jumps_go_to_the_record_targets_and_hit_nobody_else()
        {
            var positions = Enumerable.Range(0, PartySize).Select(role => (Vector2?)BetaAfterMarchSpot(role)).ToArray();
            // 〔記錄檔〕東北偏東→西邊（分工 2）、北偏西→南邊（分工 6）、西北偏西→東邊（紫色誘導）。
            var targets = BetaJumpers.Select(jumper => Farthest(ClonePosition(jumper), positions)).ToArray();
            Assert.Equal(new[] { 2, 6, 0 }, targets);
            foreach (var target in targets)
                for (var other = 0; other < PartySize; other++)
                    if (other != target)
                        Assert.True(Vector2.Distance(positions[target].Value, positions[other].Value) > JumpRadius + 1.2f, $"跳 {target} 會波及 {other}");
            // 陣亡的人不算。
            positions[2] = null;
            Assert.NotEqual(2, Farthest(ClonePosition(CloneSpot.EastNorthEast), positions));
            Assert.Equal(-1, Farthest(Center, new Vector2?[PartySize]));
        }

        [Fact]
        public void Beta_spread_reproduces_the_record_when_the_donut_lands_east()
        {
            var jumps = BetaJumpRoles.ToDictionary(role => role, BetaAfterMarchSpot);
            var landing = BetaAfterMarchSpot(BetaPurpleBait);
            var spots = BetaSpreadSpots(landing, BetaPurpleBait, jumps);
            for (var role = 0; role < PartySize; role++)
                AssertNear(BetaSpreadRecord[role], spots[role], 0.2f);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(6)]
        [InlineData(-1)]
        public void Beta_spread_spots_are_far_enough_apart(int donutRole)
        {
            var jumps = BetaJumpRoles.ToDictionary(role => role, BetaAfterMarchSpot);
            var landings = donutRole >= 0 ? new[] { BetaAfterMarchSpot(donutRole) } : BetaJumpers.Select(BetaFutureDonutSpot).ToArray();
            foreach (var landing in landings)
            {
                var spots = BetaSpreadSpots(landing, donutRole, jumps);
                for (var a = 0; a < PartySize; a++)
                {
                    Assert.True(InsideArena(spots[a]), $"{a} 在 {spots[a]}");
                    for (var b = a + 1; b < PartySize; b++)
                        Assert.True(Vector2.Distance(spots[a], spots[b]) > GuidanceRadius + 0.8f, $"落點 {landing}：{a} 和 {b} 太近");
                }
                if (donutRole >= 0)
                    Assert.Equal(landing, spots[donutRole]);
            }
        }

        [Fact]
        public void Beta_stack_groups_are_apart_and_inside()
        {
            foreach (var role in BetaJumpRoles)
            {
                var (purple, orange) = BetaStackSpots(BetaAfterMarchSpot(role));
                Assert.True(Vector2.Distance(purple, orange) > GuidanceRadius + 1.4f);
                Assert.True(InsideArena(purple) && InsideArena(orange));
            }
        }

        [Fact]
        public void Beta_future_donut_is_opposite_the_clone()
        {
            // 〔記錄檔〕西北偏西的分身在未來裡出現在 (117.5, 107.3)。
            AssertNear(new Vector2(117.5f, 107.3f), BetaFutureDonutSpot(CloneSpot.WestNorthWest), 0.3f);
        }

        // ── 神聖大審判 ──

        [Fact]
        public void Judgment_layout_has_three_groups()
        {
            Assert.Equal(9, JudgmentGroup('左').Length);
            Assert.Equal(8, JudgmentGroup('中').Length);
            Assert.Equal(8, JudgmentGroup('右').Length);
        }

        [Fact]
        public void Judgment_route_matches_the_record()
        {
            var first = JudgmentRoute("左右中");
            AssertNear(new Vector2(100, 108), first.Start, 0.01f);
            AssertNear(new Vector2(92, 108), first.Then, 0.01f);
            // 記錄只有上面兩種；四角在電網外，左中右時不走 (116,116)。
            var corner = JudgmentRoute("左中右");
            AssertNear(new Vector2(108, 108), corner.Start, 0.01f);
            AssertNear(new Vector2(108, 100), corner.Then, 0.01f);
            var second = JudgmentRoute("右中左");
            AssertNear(new Vector2(108, 100), second.Start, 0.01f);
            AssertNear(new Vector2(108, 108), second.Then, 0.01f);
        }

        [Fact]
        public void Judgment_routes_are_safe_for_every_order()
        {
            foreach (var order in JudgmentOrders)
            {
                var route = JudgmentRoute(order);
                Assert.Contains(route.Start, JudgmentGroup(order[2]));
                Assert.Contains(route.Then, JudgmentGroup(order[0]));
                Assert.Equal(8, Vector2.Distance(route.Start, route.Then), 3);
                Assert.True(InsideArena(route.Start) && InsideArena(route.Then));
                // 站在 Start 時第一、二組爆炸打不到；站在 Then 時第二、三組打不到（隊員在格子 0.8 米內）。
                foreach (var cell in JudgmentGroup(order[0]).Concat(JudgmentGroup(order[1])))
                    Assert.True(Vector2.Distance(route.Start, cell) > BlastRadius + 0.8f, $"{order}：Start 會被 {cell} 打到");
                foreach (var cell in JudgmentGroup(order[1]).Concat(JudgmentGroup(order[2])))
                    Assert.True(Vector2.Distance(route.Then, cell) > BlastRadius + 0.8f, $"{order}：Then 會被 {cell} 打到");
            }
        }

        // ── 時間牢獄 ──

        [Fact]
        public void Prison_cells_follow_the_record()
        {
            Assert.Equal(Enumerable.Range(0, PartySize), PrisonOrder.OrderBy(x => x));
            Assert.Equal(PartySize, PrisonCells.Length);
            Assert.Equal(PartySize, PrisonCellNames.Length);
            for (var a = 0; a < PartySize; a++)
                for (var b = a + 1; b < PartySize; b++)
                    Assert.True(Vector2.Distance(PrisonCells[a], PrisonCells[b]) > 2 * PrisonCellRadius);
            Assert.Equal(PrisonActivateAt.Length, PrisonFreezeAt.Length);
            for (var i = 0; i < PrisonFreezeAt.Length; i++)
                Assert.InRange(PrisonFreezeAt[i] - PrisonActivateAt[i], 8.0, 8.05);
            Assert.True(PrisonFreezeAt.Last() < PrisonHitAt);
            // 〔記錄檔〕東北 H1 先、北 D4 最後。
            Assert.Equal(0, PrisonCellOf(H1));
            Assert.Equal(7, PrisonCellOf(D4));
        }

        // ── 時間 ──

        [Fact]
        public void Timeline_is_in_order()
        {
            var times = new[]
            {
                TargetableAt, VerdictCastAt, VerdictCommand1At, VerdictMarchAt, VerdictCommand2At, Guidance1At, Guidance2At,
                AlphaCastAt, AlphaCommand1At, AlphaCrossAt[2], PunishmentAt[0], BetaCastAt, BetaMarchAt, BetaPairsAt, BetaJumpAt,
                BetaGuidanceAt, BetaDonutAt, PunishmentAt[1], GrandJudgmentAt[0], PunishmentAt[2], GrandJudgmentAt[1], Prison4895At, PrisonHitAt,
            };
            for (var i = 1; i < times.Length; i++)
                Assert.True(times[i] > times[i - 1], $"第 {i} 個時間 {times[i]} 不在 {times[i - 1]} 之後");
            // 每個機制要在下一個之前結束。
            Assert.True(PunishmentAt[0] + PunishmentBusterDelay < Beta4895At);
            Assert.True(PunishmentAt[1] + PunishmentBusterDelay < GrandJudgmentAt[0]);
            Assert.True(GrandJudgmentAt[0] + BindingDelay < PunishmentAt[2]);
            Assert.True(PunishmentAt[2] + PunishmentBusterDelay < GrandJudgmentAt[1]);
            Assert.True(GrandJudgmentAt[1] + BindingDelay < Prison4895At);
        }

        [Fact]
        public void Alpha_shadow_paths_follow_the_future_role()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var roles = AlphaRoles(new Random(seed));
                var assignment = AlphaShadowAssignment(roles);
                Assert.Equal(Enumerable.Range(0, PartySize), assignment.OrderBy(index => index));
                for (var slot = 0; slot < PartySize; slot++)
                    Assert.Equal(roles[slot], AlphaShadowRoles[assignment[slot]]);
            }
            // 和記錄檔同樣的分配時每人走自己那一條。
            Assert.Equal(Enumerable.Range(0, PartySize), AlphaShadowAssignment(AlphaShadowRoles));
        }

        [Fact]
        public void Shadow_paths_end_before_the_future_ends()
        {
            foreach (var (paths, tether, fade) in new[] { (AlphaShadowPaths, AlphaTetherAt, AlphaClonesFadeAt), (BetaShadowPaths, BetaTetherAt, BetaClonesFadeAt) })
            {
                Assert.Equal(PartySize, paths.Length);
                foreach (var path in paths)
                {
                    Assert.Equal(path.Points.Length, path.Arrive.Length);
                    Assert.True(path.Arrive[0] > tether);
                    for (var leg = 1; leg < path.Arrive.Length; leg++)
                        Assert.True(path.Arrive[leg] > path.Arrive[leg - 1]);
                    // 使用者：未來確定讀完之前影子都會被未來的機制打死。
                    Assert.True(path.DeathAt >= path.Arrive.Last() - 0.01 && path.DeathAt < fade);
                    Assert.InRange(path.RemoveAt - path.DeathAt, 9.3, 9.7);
                    Assert.All(path.Points, point => Assert.InRange(Vector2.Distance(point, Center), 0, 20));
                }
            }
        }

        [Fact]
        public void Shadow_departure_is_derived_from_the_logged_arrival()
        {
            var path = new ShadowPath(10, 19.5, (5.0, 112f, 100f), (6.0, 100f, 100f));
            Assert.Equal(3.0, path.DepartAt(0, new Vector2(100, 100)), 3);
            // 第二段只要 2 秒，但不早於第一段到達。
            Assert.Equal(5.0, path.DepartAt(1, path.Points[0]), 3);
        }
    }
}
