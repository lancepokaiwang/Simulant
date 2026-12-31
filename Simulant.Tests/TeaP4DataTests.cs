using Simulant.Content.U5a.Data;
using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Xunit;
using static Simulant.Content.U5a.Data.TeaP4Data;

namespace Simulant.Tests
{
    /// <summary>絕 亞歷山大殲滅戰 P4（完美亞歷山大）的站位與分配規則（繁中服分支新增；數值來源〔記錄檔〕使用者的一場 ACT 記錄）。</summary>
    public class TeaP4DataTests
    {
        [Fact]
        public void Perfect_and_its_clones_park_below_the_arena_only_while_hidden()
        {
            var parking = new Vector2(100, -200);
            var hidden = ActorPosition(11349, parking, parking);
            Assert.True(hidden.Z < -300);
            Assert.Equal(parking, new Vector2(hidden.X, hidden.Y));
            Assert.Equal(hidden, ActorPosition(11423, parking, parking));
            Assert.Equal(new Vector3(Center, 0), ActorPosition(11349, Center, parking));
            Assert.Equal(new Vector3(parking, 0), ActorPosition(11421, parking, parking));
        }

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

        [Theory]
        [InlineData(0f, 0f, 7.5f)]
        [InlineData(5f, 4f, 8f)]
        [InlineData(-4f, -6f, 10f)]
        public void Perfect_pull_aims_for_the_center_with_the_actual_hitbox(float x, float y, float radius)
        {
            var boss = Center + new Vector2(x, y);
            var guide = PerfectPullSpot(boss, radius);
            Assert.True(InsideArena(guide));
            Assert.Equal(radius + 2.5f, Vector2.Distance(Center, guide), 4);
            var stop = guide - Vector2.Normalize(guide - boss) * (radius + 2.5f);
            Assert.InRange(Vector2.Distance(Center, stop), 0f, 0.001f);
        }

        [Fact]
        public void Punishment_tracks_the_tank_not_the_arena_center()
        {
            var boss = Center + new Vector2(6, 2);
            var lead = PunishmentLead(boss, 7.5f);
            Assert.Equal(boss - Vector2.UnitY * 7.5f, lead);
            Assert.NotEqual(HeadingTo(Center, lead), HeadingTo(boss, lead));
            foreach (var tank in new[] { lead, Center, Center + Vector2.UnitY * 10, Compass(75, 19.5), Compass(270, 19.5) })
            {
                var stack = PunishmentPartner(boss, tank, 7.5f, false);
                var aside = PunishmentPartner(boss, tank, 7.5f, true);
                Assert.True(InsideArena(stack) && InsideArena(aside));
                Assert.True(Vector2.Distance(tank, stack) + 0.4f < PunishmentStackRadius);
                Assert.True(Vector2.Distance(tank, aside) - 0.5f > PunishmentBusterRadius);
                for (int slot = 2; slot < PartySize; slot++)
                {
                    var point = PunishmentPartySpot(slot, tank);
                    Assert.True(InsideArena(point));
                    Assert.True(Vector2.Distance(tank, point) > PunishmentBusterRadius + 0.7f);
                }
            }
        }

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
            // 強制移動開始時橘色誘導在 A 定身；隊員在集合點附近 0.6 米內任一點、紫色誘導 0.2 米內任一點。
            foreach (var start in Around(VerdictCrowdSpot, 0.6f))
            {
                foreach (var purpleBait in Around(VerdictPurpleBaitSpot, 0.2f))
                {
                    var purpleEnd = MarchEnd(start, purpleBait, false);
                    Assert.True(InsideArena(purpleEnd), $"紫色走到 {purpleEnd}");
                    Assert.True(purpleEnd.Y < 100, "紫色往北走");
                }
                foreach (var orangeBait in Around(VerdictOrangeBaitSpot, 0.4f))
                {
                    Assert.True(InsideArena(MarchEnd(start, orangeBait, true)));
                    Assert.False(MarchFailed(Vector2.Distance(start, orangeBait), true, MarchSeconds));
                }
            }
            // 兩者重疊時往北。
            Assert.Equal(Math.PI, MarchHeading(VerdictCrowdSpot, VerdictCrowdSpot, true), 3);
        }

        [Theory]
        [InlineData(11f, false, 0, false)]
        [InlineData(11f, false, 4.75, false)]
        [InlineData(11f, false, 4.8, true)]
        [InlineData(10f, false, 5, false)]
        [InlineData(10f, false, 6, false)]
        [InlineData(10.01f, false, 5, true)]
        [InlineData(1f, true, 0, true)]
        [InlineData(9f, true, 1.99, false)]
        [InlineData(9f, true, 2, true)]
        [InlineData(9f, true, 5, true)]
        [InlineData(21.1f, true, 6, false)]
        public void March_only_checks_the_path_already_traveled(float distance, bool toward, double elapsed, bool failed)
            => Assert.Equal(failed, MarchFailed(distance, toward, elapsed));

        [Fact]
        public void Beta_march_ends_before_the_west_jumper_leaves_dark_range()
        {
            for (var role = 2; role < PartySize; role++)
            {
                var toward = !IsPurple(role);
                var bait = BetaStartSpot(toward ? BetaOrangeBait : BetaPurpleBait);
                var distance = Vector2.Distance(BetaStartSpot(role), bait);
                Assert.False(MarchFailed(distance, toward, BetaJumpAt - BetaMarchAt));
            }
            Assert.True(Vector2.Distance(BetaAfterMarchSpot(2), BetaStartSpot(BetaPurpleBait)) > EscapeMaxDistance);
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
                // 隨機偏移之內，以及行動命令踏步的整段路線上（繁中服分支（2026-12-19）議題 12：不管選項都會踏步，第二道命令的踏步和十字同時），
                // 都不在三道十字裡。審查後踏步改從隊員現在的位置（偏移圈內任一點）出發、往中心 1 米再回來（MotionStepOrigin），
                // 所以每個起點各自算踏出去的點，沿整段路線取樣，再多留 0.05 米。
                foreach (var origin in Around(spot, AlphaJitter / 2).Concat(Around(spot, AlphaJitter)))
                {
                    Assert.Equal(origin, MotionStepOrigin(origin, spot));
                    var step = MotionStepTarget(origin);
                    var path = Enumerable.Range(0, 5).Select(i => Vector2.Lerp(origin, step, i / 4f));
                    foreach (var point in path.SelectMany(center => Around(center, 0.05f)))
                        foreach (var clone in AlphaCrossOrder(safe))
                            Assert.False(cross.Contains(point, ClonePosition(clone), CloneHeading(clone)), $"{role} 從 {origin} 踏步時的 {point} 在 {clone} 的十字裡");
                }
            }

            // 污名（30 米）打不到其他人。
            var defamation = AlphaSpot(AlphaRole.Defamation, safe, layout);
            foreach (var role in new[] { AlphaRole.Solidarity, AlphaRole.Severity, AlphaRole.None })
                Assert.True(Vector2.Distance(defamation, AlphaSpot(role, safe, layout)) > DefamationRadius + 2 * AlphaJitter);

            // 重罰組在連帶（4 米）外。
            Assert.True(Vector2.Distance(AlphaSpot(AlphaRole.Severity, safe, layout), AlphaSpot(AlphaRole.Solidarity, safe, layout))
                > SolidarityRadius + 2 * AlphaJitter);
        }

        // ── 行動命令與靜止命令（繁中服分支（2026-12-19）新增，議題 12）──

        private static CommandSample Sample(float x, float y, float z = 0, float heading = 0) => new CommandSample(new Vector3(x, y, z), heading);

        private static CommandSample[] StandingStill(int count = 6)
            => Enumerable.Range(0, count).Select(_ => Sample(100, 112, 0, 3.1f)).ToArray();

        [Fact]
        public void Motion_step_goes_one_metre_toward_the_centre()
        {
            AssertNear(new Vector2(100, 113), MotionStepTarget(new Vector2(100, 114)), 0.001f);
            AssertNear(new Vector2(100, 87), MotionStepTarget(new Vector2(100, 86)), 0.001f);
            // 離中心 3 米內時往北。
            AssertNear(new Vector2(101, 99), MotionStepTarget(new Vector2(101, 100)), 0.001f);
        }

        [Fact]
        public void Motion_step_starts_where_the_member_stands()
        {
            // 繁中服分支（2026-12-19）議題 12 審查後：同一職責的隊員站在各自的隨機偏移上，踏步從那裡出發、回到那裡，不會收到同一點。
            var home = VerdictCrowdSpot;
            var a = home + new Vector2(0.5f, 0);
            var b = home + new Vector2(-0.3f, 0.3f);
            Assert.Equal(a, MotionStepOrigin(a, home));
            Assert.Equal(b, MotionStepOrigin(b, home));
            Assert.NotEqual(MotionStepTarget(MotionStepOrigin(a, home)), MotionStepTarget(MotionStepOrigin(b, home)));
            // 還在路上（離站位超過 1 米）時照舊從站位出發。
            Assert.Equal(home, MotionStepOrigin(home + new Vector2(0, 3), home));
            // 最大的隨機偏移（終審判決集合點 0.6 米、α 0.45 米）都在範圍內。
            Assert.True(MotionStepOriginRadius > 0.6f);
            Assert.True(MotionStepOriginRadius > AlphaJitter);
        }

        [Fact]
        public void Standing_still_shows_no_activity()
        {
            var observation = ObserveCommand(StandingStill());
            Assert.Equal(CommandActivity.None, observation.Activity);
            Assert.False(CommandFailed(false, observation.Activity));
            Assert.True(CommandFailed(true, observation.Activity));
        }

        [Fact]
        public void Round_trip_counts_as_moving_even_if_it_ends_where_it_started()
        {
            // 判定窗內往中心踏 1 米又走回原位：第一筆和最後一筆相同，但中間的取樣看得出來（舊版只比兩筆會漏掉）。
            var samples = new[] { 0f, 0.3f, 0.8f, 1.0f, 0.5f, 0f }.Select(d => Sample(100, 112 - d)).ToArray();
            var observation = ObserveCommand(samples);
            Assert.Equal(CommandActivity.Moved, observation.Activity);
            Assert.Equal(1.0f, observation.Distance, 3);
            Assert.False(CommandFailed(true, observation.Activity));
            Assert.True(CommandFailed(false, observation.Activity));
        }

        [Fact]
        public void Jumping_counts_through_the_height()
        {
            // 〔記錄檔〕行動命令判定時在空中的人 z 1.47～1.79；原地跳水平位置不變。
            var samples = new[] { 0f, 0.6f, 1.2f, 1.5f, 1.4f, 1.0f }.Select(z => Sample(100, 112, z)).ToArray();
            var observation = ObserveCommand(samples);
            Assert.Equal(CommandActivity.Jumped, observation.Activity);
            Assert.False(CommandFailed(true, observation.Activity));
            Assert.True(CommandFailed(false, observation.Activity));
        }

        [Fact]
        public void Turning_counts_and_wraps_around_south()
        {
            // 〔記錄檔〕D4 面向從 3.13 轉到 0.00。
            var turned = ObserveCommand(new[] { Sample(100, 112, 0, 3.13f), Sample(100, 112, 0, 1.5f), Sample(100, 112, 0, 0f) });
            Assert.Equal(CommandActivity.Turned, turned.Activity);
            Assert.Equal(3.13f, turned.Turn, 2);
            // 3.13 和 −3.13 只差約 0.026 弧度（跨過 ±π），不算轉身。
            var wrapped = ObserveCommand(new[] { Sample(100, 112, 0, 3.13f), Sample(100, 112, 0, -3.13f) });
            Assert.Equal(CommandActivity.None, wrapped.Activity);
            Assert.InRange(wrapped.Turn, 0.02f, 0.03f);
        }

        [Fact]
        public void Thresholds_ignore_tiny_changes()
        {
            var tiny = ObserveCommand(new[]
            {
                Sample(100, 112, 0, 1f),
                Sample(100 + CommandMoveThreshold * 0.9f, 112, CommandJumpThreshold * 0.9f, 1f + CommandTurnThreshold * 0.9f),
            });
            Assert.Equal(CommandActivity.None, tiny.Activity);
            var over = ObserveCommand(new[] { Sample(100, 112), Sample(100, 112 + CommandMoveThreshold * 1.2f) });
            Assert.Equal(CommandActivity.Moved, over.Activity);
        }

        [Fact]
        public void Motion_accepts_moving_jumping_turning_or_casting_only()
        {
            foreach (var activity in new[] { CommandActivity.Moved, CommandActivity.Jumped, CommandActivity.Turned, CommandActivity.Casting })
                Assert.False(CommandFailed(true, activity), activity.ToString());
            // 瞬發技能與普攻本身不算行動命令的動作（攻略沒有寫，推論）。
            Assert.True(CommandFailed(true, CommandActivity.None));
            Assert.True(CommandFailed(true, CommandActivity.UsedAction));
            Assert.True(CommandFailed(true, CommandActivity.AutoAttacked));
            Assert.False(CommandFailed(true, CommandActivity.UsedAction | CommandActivity.Turned));
        }

        [Fact]
        public void Stillness_fails_on_any_activity()
        {
            Assert.False(CommandFailed(false, CommandActivity.None));
            foreach (CommandActivity activity in Enum.GetValues(typeof(CommandActivity)))
                if (activity != CommandActivity.None)
                    Assert.True(CommandFailed(false, activity), activity.ToString());
        }

        [Fact]
        public void Extra_activity_from_casts_and_actions_is_kept()
        {
            var observation = ObserveCommand(StandingStill(), CommandActivity.AutoAttacked);
            Assert.Equal(CommandActivity.AutoAttacked, observation.Activity);
            Assert.True(CommandFailed(false, observation.Activity));
            // 沒有取樣時只看另外查到的動作。
            Assert.Equal(CommandActivity.Casting, ObserveCommand(new CommandSample[0], CommandActivity.Casting).Activity);
            Assert.Equal(CommandActivity.None, ObserveCommand(null).Activity);
        }

        [Fact]
        public void Failure_texts_say_exactly_why()
        {
            var still = new CommandObservation
            {
                Activity = CommandActivity.Moved | CommandActivity.UsedAction | CommandActivity.AutoAttacked,
                Distance = 0.35f,
            };
            var text = CommandFailureText(false, still);
            Assert.StartsWith("靜止命令時移動了（0.35 米）", text);
            Assert.Contains("使用了技能", text);
            Assert.Contains("普攻", text);
            Assert.Contains("在讀條", CommandFailureText(false, new CommandObservation { Activity = CommandActivity.Casting }));
            Assert.Contains("跳了", CommandFailureText(false, new CommandObservation { Activity = CommandActivity.Jumped, Rise = 1.5f }));
            Assert.Contains("轉身了（90 度）", CommandFailureText(false, new CommandObservation { Activity = CommandActivity.Turned, Turn = (float)(Math.PI / 2) }));
            Assert.StartsWith("行動命令時沒有動作", CommandFailureText(true, new CommandObservation()));
            Assert.StartsWith("靜止命令時移動了（0.20 米）", LegacyCommandFailureText(false, 0.2f));
            Assert.Contains("判定前 0.25 秒內", text);

            // 繁中服分支（2026-12-19）議題 12 審查後：練習者本人有判定延遲時，說明看的是畫面上判定前哪一段時間（使用者那一場延遲 0.569 秒）。
            var motionLagged = CommandFailureText(true, new CommandObservation(), 0.569);
            Assert.Contains("判定延遲 0.57 秒", motionLagged);
            Assert.Contains("判定前 0.57～1.07 秒", motionLagged);
            Assert.Contains("提早 0.57 秒", motionLagged);
            var stillLagged = CommandFailureText(false, still, 0.569);
            Assert.StartsWith("靜止命令時移動了（0.35 米）", stillLagged);
            Assert.Contains("判定前 0.57～0.82 秒", stillLagged);
            Assert.Contains("停下來", stillLagged);
            Assert.Contains("判定前 0.57～0.82 秒", LegacyCommandFailureText(false, 0.2f, 0.569));
            // 沒有延遲（模擬隊員、示範替身）時不加。
            Assert.DoesNotContain("判定延遲", text);
            Assert.DoesNotContain("判定延遲", CommandFailureText(true, new CommandObservation(), 0.001));
            Assert.DoesNotContain("判定延遲", LegacyCommandFailureText(true, null));
        }

        [Fact]
        public void Legacy_motion_rule_names_stay_for_old_replays()
        {
            // 繁中服分支（2026-12-19）議題 12 審查後：舊重播檔的 O 行、OV 行記著「MotionRule Record」，還原時用 TypeDescriptor 的轉換器
            // 把名稱轉回列舉（SimPresetBase.SetRecordedProperty）。名稱改了，舊重播會在沒有人發現的情況下改用新的照攻略判定。
            Assert.Equal(new[] { "Record", "Guide" }, Enum.GetNames(typeof(TeaP4MotionRule)));
            var converter = TypeDescriptor.GetConverter(typeof(TeaP4MotionRule));
            Assert.Equal(TeaP4MotionRule.Record, converter.ConvertFromInvariantString("Record"));
            Assert.Equal(TeaP4MotionRule.Guide, converter.ConvertFromInvariantString("Guide"));
            Assert.Equal("Record", converter.ConvertToInvariantString(TeaP4MotionRule.Record));
        }

        [Fact]
        public void Legacy_motion_rule_property_stays_restorable()
        {
            // TeaP4 依賴遊戲記憶體，沒有連結進測試專案，不能用反射；改讀原始碼確認舊重播檔還原用的屬性還在：
            // 名稱 MotionRule、型別 TeaP4MotionRule、有 ReplayLegacyOption 標記、有 setter（SimPresetBase.ApplyLegacyRecordedOptions 的條件），
            // 而且沒有 SimOption 標記（有的話會出現在介面、被新的紀錄記下）。
            var source = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaP4.cs"));
            var declaration = new Regex(@"((?:\[[^\]\r\n]*\]\s*)*)internal\s+TeaP4MotionRule\s+MotionRule\s*\{\s*set\b");
            var matches = declaration.Matches(source);
            Assert.Single(matches.Cast<Match>());
            var attributes = matches[0].Groups[1].Value;
            Assert.Contains("[ReplayLegacyOption]", attributes);
            Assert.DoesNotContain("SimOption", attributes);
            Assert.DoesNotContain("nameof(MotionRule)", source);
        }

        /// <summary>
        /// 往上找版本庫裡的檔案（測試在版本庫的建置輸出裡執行；CI 也一樣）。xUnit 可能把測試組件複製到暫存資料夾執行（Assembly.Location 在暫存區），
        /// 所以從組件原本的位置（CodeBase）、應用程式的基底資料夾和目前資料夾各往上找。
        /// </summary>
        private static string FindRepositoryFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            var starts = new List<string> { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() };
            var codeBase = typeof(TeaP4DataTests).Assembly.CodeBase;
            if (Uri.TryCreate(codeBase, UriKind.Absolute, out var uri) && uri.IsFile)
                starts.Insert(0, Path.GetDirectoryName(uri.LocalPath));
            foreach (var start in starts.Where(start => !string.IsNullOrEmpty(start)))
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var candidate = Path.Combine(directory.FullName, relative);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            throw new FileNotFoundException("往上找不到版本庫裡的檔案。", relative);
        }

        [Fact]
        public void Old_replays_keep_the_old_judgment()
        {
            // 一般練習（沒有舊選項）照選項。
            Assert.Equal(CommandJudging.Guide, ResolveCommandJudging(TeaP4CommandRule.Guide, null));
            Assert.Equal(CommandJudging.Lenient, ResolveCommandJudging(TeaP4CommandRule.Lenient, null));
            // 舊紀錄的 MotionRule：照記錄（Record）＝寬鬆，照攻略（Guide）＝舊的照攻略；不管新選項是什麼。
            foreach (var rule in new[] { TeaP4CommandRule.Guide, TeaP4CommandRule.Lenient })
            {
                Assert.Equal(CommandJudging.Lenient, ResolveCommandJudging(rule, false));
                Assert.Equal(CommandJudging.LegacyGuide, ResolveCommandJudging(rule, true));
            }
        }

        [Fact]
        public void Legacy_judgment_is_unchanged()
        {
            // 舊版：靜止命令移動超過 0.1 米才失敗；行動命令只有舊的照攻略時，沒移動才失敗；判定前 0.25 秒沒有取樣當成沒移動。
            Assert.True(LegacyCommandFailed(false, false, 0.2f));
            Assert.False(LegacyCommandFailed(false, false, 0.1f));
            Assert.False(LegacyCommandFailed(false, true, null));
            Assert.False(LegacyCommandFailed(true, false, 0f));
            Assert.False(LegacyCommandFailed(true, false, null));
            Assert.True(LegacyCommandFailed(true, true, 0.05f));
            Assert.True(LegacyCommandFailed(true, true, null));
            Assert.False(LegacyCommandFailed(true, true, 0.5f));
            Assert.Equal(0.25, LegacyMotionWindow);
        }

        [Fact]
        public void Command_timing_keeps_members_still_or_moving_at_the_judgment()
        {
            // 停手時段蓋住靜止命令的判定窗，判定後也還停一下。
            Assert.True(StillnessHoldBefore > StillnessCommandWindow);
            Assert.True(StillnessHoldAfter > 0);
            // 停手前一刻才開始的最長讀條加出招動作，也在停手時段開始前結束（不會被打斷）。
            Assert.True(CommandHoldLead - StillnessHoldBefore >= LongestMemberCast + MemberActionTail);
            // 終審判決的走位（一般走位最晚約在到位時間才到，留 0.5 秒遲到的餘裕）在停手時段開始前走完。
            Assert.True(VerdictSettleLead - StillnessHoldBefore >= 0.5);
            Assert.True(VerdictCommand1At - VerdictSettleLead > VerdictStatusAt + 2.5);
            // 踏步在判定那一刻還在走（每秒 6 米），而且在行動命令的判定窗內開始。
            Assert.True(MotionStepLead < MotionStepPath / 6.0);
            Assert.True(MotionStepLead < MotionCommandWindow);
            // 目標時間夠長，不會開衝刺：共用程式預估路程是距離÷每秒 6 米＋每個轉折 0.2 秒＋0.2 秒
            // （踏步從現在的位置出發，路程就是 4 米；0.6 米是餘裕）。
            Assert.True(MotionStepLead + MotionStepArrive >= (MotionStepPath + 0.6) / 6.0 + 0.2 * 4 + 0.2);
            // 終審判決第一道是行動命令時，踏步（最晚目標時間）在強制移動前走完，強制移動從各自的位置出發（ForcedMarch 用現在的位置）。
            Assert.True(VerdictCommand1At + MotionStepArrive < VerdictMarchAt);
            // α第二道命令的踏步晚於連帶神判，重罰組不會被帶進分攤圈；第一道的踏步在污名之前走完。
            Assert.True(AlphaCommand2At - MotionStepLead > AlphaSolidarityAt);
            Assert.True(AlphaCommand1At - MotionStepLead + MotionStepPath / 6.0 + 1 < AlphaDefamationAt);
            // 同一輪兩道命令都是靜止時，第二道的停手在第一道判定之後才呼叫。
            Assert.True(AlphaCommand2At - CommandHoldLead > AlphaCommand1At);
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

        /// <summary>模擬隊員的跑速（米／秒，同其他階段的 RunSpeed）。</summary>
        private const float RunSpeed = 6;

        [Fact]
        public void Beta_stack_groups_are_apart_and_inside()
        {
            // 繁中服分支（2026-12-19，使用者）：橘色（光）組在北、紫色（暗）組在南。
            Assert.True(BetaLightStack.Y < Center.Y, $"光組在 {BetaLightStack}");
            Assert.True(BetaDarkStack.Y > Center.Y, $"暗組在 {BetaDarkStack}");
            for (var role = 0; role < PartySize; role++)
                Assert.Equal(IsPurple(role) ? BetaDarkStack : BetaLightStack, BetaGuidanceStackSpot(role));
            // 每一組的人（站在分攤點 0.7 米內）都在另一組的分攤圈外。
            Assert.True(Vector2.Distance(BetaLightStack, BetaDarkStack) > GuidanceRadius + 2 * 0.7f);
            Assert.True(InsideArena(BetaLightStack) && InsideArena(BetaDarkStack));

            // 正義之躍之後（到制導位置的指令在 BetaJumpAt＋0.12）要在群體斷罪前 0.5 秒走到自己那一組的分攤點。
            var toStack = (float)(BetaGuidanceAt - 0.5 - (BetaJumpAt + 0.12)) * RunSpeed;
            for (var role = 0; role < PartySize; role++)
            {
                var distance = Vector2.Distance(BetaAfterMarchSpot(role), BetaGuidanceStackSpot(role)) + 0.7f;
                Assert.True(distance <= toStack, $"分工 {role} 要走 {distance:0.0} 米（{toStack:0.0} 米內）");
            }

            // 群體斷罪後（進月環的指令在 +0.1）要在拜火聖禮前 0.4 秒走到月環的聚集點：分身可能落在三位被跳的人身上，或沒有目標時的未來位置。
            var toDonut = (float)(BetaDonutAt - 0.4 - (BetaGuidanceAt + 0.1)) * RunSpeed;
            var landings = BetaJumpRoles.Select(BetaAfterMarchSpot).Concat(BetaJumpers.Select(BetaFutureDonutSpot));
            foreach (var landing in landings)
            {
                var gather = DonutGatherPoint(landing);
                Assert.True(InsideArena(gather));
                foreach (var stack in new[] { BetaLightStack, BetaDarkStack })
                {
                    var distance = Vector2.Distance(stack, gather) + 0.7f + 1.5f;
                    Assert.True(distance <= toDonut, $"從 {stack} 到聚集點 {gather} 要走 {distance:0.0} 米（{toDonut:0.0} 米內）");
                }
            }
        }

        [Fact]
        public void Donut_gather_point_stays_inside_the_donut()
        {
            // 落點在 17 米內不動；在場邊時沿半徑往內收到 17 米，仍在月環內圈（6 米）裡。
            AssertNear(new Vector2(110, 100), DonutGatherPoint(new Vector2(110, 100)), 0.001f);
            var edge = new Vector2(100.5f, 118.5f);
            var gather = DonutGatherPoint(edge);
            Assert.Equal(17, Vector2.Distance(gather, Center), 3);
            Assert.True(Vector2.Distance(gather, edge) + 1.5f < DonutInner);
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

        [Theory]
        [InlineData(7.5f, 0f, 0f)]
        [InlineData(10.75f, 0f, -0.3f)]
        [InlineData(10.75f, 0.7f, -1.5f)]
        [InlineData(10.75f, 4f, 1f)]
        [InlineData(10.75f, -6f, -2f)]
        public void Punishment_handoff_stays_on_the_ring_and_returns_north(float radius, float x, float y)
        {
            var boss = Center + new Vector2(x, y);
            var north = PunishmentLead(boss, radius);
            AssertNear(boss - Vector2.UnitY * radius, north, 0.001f);
            var aside = PunishmentPartner(boss, north, radius, true);
            Assert.Equal(radius, Vector2.Distance(boss, aside), 3);
            Assert.True(InsideArena(aside));
            Assert.True(Vector2.Distance(aside, north) > PunishmentBusterRadius + 0.5f);
            var shared = PunishmentPartner(boss, north, radius, false);
            Assert.True(Vector2.Distance(shared, north) < PunishmentStackRadius - 0.4f);
            // 第三下後才拆分，走到圈上挑釁，誅罰結算後才回正北。全程都在追擊距離內。
            var available = PunishmentProvokeDelay - (PunishmentStackDelays[2] + 0.1);
            Assert.True(Vector2.Distance(shared, aside) + 0.4 < 6 * available);
            for (int i = 0; i <= 20; i++)
            {
                Assert.True(Vector2.Distance(boss, Vector2.Lerp(shared, aside, i / 20f)) < radius + 2.5f);
                Assert.True(Vector2.Distance(boss, Vector2.Lerp(aside, north, i / 20f)) < radius + 2.5f);
            }
        }

        [Fact]
        public void Judgment_tanks_have_time_to_stage_south_before_the_first_omen()
        {
            // 22:22 示範起讀時兩坦仍在北側，左中右要走到 (108,108)。
            var tanks = new[] { new Vector2(100.02f, 86.75f), new Vector2(100.79f, 89.89f) };
            var firstBlast = GrandJudgmentBlastDelays[0];
            Assert.True(Vector2.Distance(tanks[0], JudgmentRoute("左中右").Start) > 7.8 * (firstBlast - 11.4));
            Assert.True(JudgmentReference.Y > Center.Y);
            Assert.True(JudgmentTankReadyDelay < GrandJudgmentOmenDelays[0]);
            Assert.True(JudgmentMoveDelay >= GrandJudgmentOmenDelays[2]);
            foreach (var tank in tanks)
                Assert.True((Vector2.Distance(tank, JudgmentReference) + 0.3) / 6 + 0.5 < JudgmentTankReadyDelay);
            foreach (var order in JudgmentOrders)
            {
                var route = JudgmentRoute(order);
                var distance = Vector2.Distance(JudgmentReference, route.Start) + 0.3 + 0.8;
                Assert.True(JudgmentMoveDelay + distance / 6 + 0.5 < firstBlast - 0.4, order);
            }
        }

        [Fact]
        public void Judgment_routes_are_safe_for_every_order()
        {
            foreach (var order in JudgmentOrders)
            {
                var route = JudgmentRoute(order);
                var allowed = new[] { new Vector2(92, 108), new Vector2(100, 108), new Vector2(108, 108), new Vector2(108, 100) };
                Assert.Contains(route.Start, allowed);
                Assert.Contains(route.Then, allowed);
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
        public void Prison_cells_follow_the_strategy()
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
            // 繁中服分支（2026-12-19，使用者指定）〔攻略：MR、CGW〕補 → 坦 → 遠 → 近：
            // 東北 H1、東 H2、東南 ST、南 MT、西南 D3、西 D4、西北 D1、北 D2（記錄那一場是 H1 ST H2 MT D3 D1 D2 D4）。
            Assert.Equal(new[] { H1, H2, ST, MT, D3, D4, D1, D2 }, PrisonOrder);
            Assert.Equal(0, PrisonCellOf(H1));
            Assert.Equal(1, PrisonCellOf(H2));
            Assert.Equal(2, PrisonCellOf(ST));
            Assert.Equal(3, PrisonCellOf(MT));
            Assert.Equal(4, PrisonCellOf(D3));
            Assert.Equal(5, PrisonCellOf(D4));
            Assert.Equal(6, PrisonCellOf(D1));
            Assert.Equal(7, PrisonCellOf(D2));
        }

        [Fact]
        public void Prison_last_member_is_frozen_before_the_wipe()
        {
            // 前七格依次亮起並凍結。北格在時間牢獄命中後才關閉，最後才判全滅。
            Assert.Equal(PrisonCells.Length - 1, PrisonFreezeAt.Length);
            Assert.True(PrisonFreezeAt.Last() < PrisonHitAt);
            Assert.Equal(1.12, PrisonLastCageDelay, 2);
            Assert.Equal(1.47, PrisonLastFreezeDelay, 2);
            Assert.True(PrisonLastCageDelay < PrisonLastFreezeDelay);
            Assert.True(PrisonLastFreezeDelay < PrisonWipeDelay);
            Assert.Equal(3.0, PrisonWipeDelay, 2);
        }

        [Fact]
        public void Prison_cages_bind_to_their_shared_groups()
        {
            // 〔遊戲資料〕八個籠子 EObj 依序綁到 bg.lgb boss4 的共享組 0x7C5C3E～0x7C5C45（順序同格子）。
            Assert.Equal(PrisonCells.Length, PrisonCageLayouts.Length);
            Assert.Equal(PrisonCells.Length, PrisonCageGroups.Length);
            for (var cell = 0; cell < PrisonCageGroups.Length; cell++)
                Assert.Equal(0x7C5C3Eu + (uint)cell, PrisonCageGroups[cell]);
            Assert.Equal(PrisonCageLayouts.Length, PrisonCageLayouts.Distinct().Count());
            Assert.DoesNotContain(PrisonCenterEffectGroup, PrisonCageGroups);
        }

        [Fact]
        public void Prison_freeze_statuses_are_time_stop_and_808()
        {
            // 〔記錄檔〕凍結時附加時間停止（0x875）與 0x808；打倒首領時兩個都要移除。
            // 凍結（FreezeCell）照索引取用：[0] 是時間停止，[1] 是帶參數的 808，順序不能換。
            Assert.Equal(new ushort[] { 0x875, 0x808 }, PrisonFreezeStatuses);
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
        public void Beta_shadow_marks_match_the_recorded_players_and_follow_shuffled_roles()
        {
            // ACT 35 將本人配到影子。38 的高 16 位是參數，26 的 BF0/BEF 與 BF2/BF1 確認光暗。
            int[] recorded = { 0, 3, 1, 7, 6, 4, 5, 2 }; // MT ST H1 H2 D1 D2 D3 D4
            ushort[] expected = { 0x85, 0x84, 0x84, 0x84, 0x85, 0x85, 0x84, 0x85 };
            Assert.Equal(0x893, (int)BetaShadowStatus);
            Assert.Equal(expected, recorded.Select(BetaShadowParam).ToArray());
            var random = new Random(4915);
            for (int i = 0; i < 128; i++)
            {
                var roles = BetaRoles(random);
                var marks = roles.Select(BetaShadowParam).ToArray();
                Assert.Equal(4, marks.Count(x => x == 0x84));
                Assert.Equal(4, marks.Count(x => x == 0x85));
                for (int slot = 0; slot < PartySize; slot++)
                    Assert.Equal(expected[Array.IndexOf(recorded, roles[slot])], marks[slot]);
            }
        }

        [Fact]
        public void Beta_shadow_marks_expire_together_and_never_restart_after_death()
        {
            Assert.Equal(203.58, BetaFutureTetherAt);
            foreach (var role in Enumerable.Range(0, PartySize))
            {
                var death = BetaShadowPaths[role].DeathAt;
                Assert.Equal(4f, BetaShadowRemaining(role, BetaFutureTetherAt));
                Assert.Equal(2.5f, BetaShadowRemaining(role, BetaFutureTetherAt + 1.5));
                Assert.Equal(0f, BetaShadowRemaining(role, death));
                Assert.Equal(0f, BetaShadowRemaining(role, 207.58));
                Assert.Equal(0f, BetaShadowRemaining(role, 216.66));
            }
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
