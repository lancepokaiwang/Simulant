using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using static Simulant.Content.U5a.Data.TeaP2Data;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P2 的規則與模擬隊員的站位（繁中服分支新增，2026-12-16）。
    /// 〔記錄檔〕的座標與結果取自使用者 2026-12-15 繁中服 ACT 記錄檔（第 3、4、6 次）；隊員只用職能稱呼。
    /// </summary>
    public class TeaP2DataTests
    {
        private static Vector2 V(float x, float y) => new Vector2(x, y);

        [Theory]
        [InlineData(1.01f, false)]
        [InlineData(1f, true)]
        [InlineData(1.9f, false)]
        public void D3_distinct_letters_require_contact_but_pass_still_works(float gap, bool lethal)
        {
            var letters = Enumerable.Repeat(-1, 8).ToArray();
            letters[MT] = 0;
            letters[D3] = 1;
            var until = Enumerable.Repeat(100d, 8).ToArray();
            var clashes = new List<(int, int)>();
            void Tick() => StepNisi(letters, until, 30, i => i == MT ? Center : Center + V(gap, 0),
                i => i == MT || i == D3, clashes, null);
            Tick();
            Assert.Equal(lethal, clashes.Count == 1);
            letters[D3] = -1;
            Tick();
            Assert.Equal(0, letters[D3]);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void D3_as_player_can_stop_or_cross_the_path_of_a_carrier(int speed)
        {
            var points = Enumerable.Repeat(Center, 8).ToArray();
            points[MT] = V(91, 100);
            points[D3] = V(100, 100 - speed);
            var motion = new TeaP2Motion(points, 23);
            var stage = new TeaP2Stage(StageHawk, "D3", 23, 27, 29);
            stage.Targets[MT] = V(109, 100);
            motion.Add(MT, 23, 27, new[] { stage.Targets[MT] });
            points[MT] = motion.PositionAt(MT, 24);
            var context = new TeaP2Context(CreatePlan(new Random(1)))
            {
                Motion = motion, Position = i => points[i], Alive = i => i == MT || i == D3,
                Directed = i => i != D3
            };
            context.Nisi[MT] = 0;
            context.Nisi[D3] = 1;
            context.NisiUntil[MT] = context.NisiUntil[D3] = 40;
            var route = AvoidPlayer(context, stage, MT, D3, 24, V(0, speed));
            Assert.NotNull(route);
            Assert.Equal(stage.Targets[MT], route.Last());
            for (var tick = 0; tick <= 200; tick++)
                Assert.True(Vector2.Distance(motion.PositionAt(MT, 24 + tick * 0.02),
                    points[D3] + V(0, speed * tick * 0.02f)) > NisiPassRadius);
        }

        [Fact]
        public void Ice_line_always_uses_actual_carriers_and_fixed_south_to_north_order()
        {
            foreach (var plan in Plans(91, 32))
            foreach (var supports in new[] { true, false })
            {
                var context = new TeaP2Context(plan) { Prison = V(86, 100), CruiseChaserHide = V(87.3f, 105.97f) };
                var holders = Enumerable.Range(supports ? 0 : 4, 4).ToArray();
                foreach (var slot in holders)
                    context.Nisi[slot] = plan.Judgment[slot];
                var first = BuildStage(StageRowsDps, context);
                var second = BuildStage(StageRowsSupport, context);
                var rows = new[] { 0, 1, 3, 2 }.Select(letter =>
                {
                    var holder = holders.Single(slot => plan.Judgment[slot] == letter);
                    var other = Enumerable.Range(0, 8).Single(slot => slot != holder && plan.Judgment[slot] == letter);
                    var row = first.Targets[holder];
                    Assert.Equal(row, second.Targets[other]);
                    if (first.Targets.TryGetValue(other, out var waiting))
                        Assert.True(Vector2.Distance(row, waiting) > NisiClearance);
                    return row;
                }).ToArray();
                Assert.All(rows, row => Assert.Equal(rows[0].X, row.X));
                for (var k = 1; k < 4; k++)
                    Assert.True(rows[k - 1].Y - rows[k].Y > NisiClearance);
            }
        }

        [Theory]
        [InlineData(-1, false)]
        [InlineData(1, false)]
        [InlineData(-1, true)]
        public void Moving_Nisi_carrier_avoids_a_stopped_player_except_for_planned_passes(int playerLetter, bool passing)
        {
            // MT 預測往北走，實際停在場心。D3 已往東跑了 3 米，沿原路再跑 1 秒就會碰到 MT。
            const double start = 23, now = start + 1;
            var positions = Enumerable.Repeat(Center, 8).ToArray();
            positions[D3] = V(91, 100);
            var motion = new TeaP2Motion(positions, start);
            var stage = new TeaP2Stage(StageHawk, "非判決途中停步", start, start + 4, start + 5);
            stage.Targets[D3] = V(109, 100);
            motion.Add(MT, start, stage.Arrive, new[] { V(100, 88) });
            motion.Add(D3, start, stage.Arrive, new[] { stage.Targets[D3] });
            positions[D3] = motion.PositionAt(D3, now) - V(0.4f, 0);
            var context = new TeaP2Context(CreatePlan(new Random(42)))
            {
                Motion = motion, Position = i => positions[i], Alive = i => i == MT || i == D3,
                Directed = i => i != MT, JudgementLag = i => i == MT ? 0.35 : 0
            };
            context.Nisi[D3] = 0;
            context.Nisi[MT] = playerLetter;
            context.NisiUntil[D3] = context.NisiUntil[MT] = NisiGiven + NisiSeconds;
            if (passing)
                motion.Exemptions.Add((MT, D3, stage.Arrive));
            Assert.Equal(Center, motion.PositionAt(D3, now + 1));
            var route = AvoidPlayer(context, stage, D3, MT, now);
            Assert.Equal(V(100, 88), motion.PositionAt(MT, stage.Deadline));
            if (passing)
            {
                Assert.Null(route);
                Assert.Equal(Center, motion.PositionAt(D3, now + 1));
                return;
            }
            Assert.NotNull(route);
            Assert.Equal(positions[D3], motion.PositionAt(D3, now));
            Assert.Equal(stage.Targets[D3], route.Last());
            Assert.True(motion.EndOf(D3) <= stage.Deadline);
            for (var time = now; time <= stage.Deadline; time += 0.02)
                Assert.True(Vector2.Distance(Center, motion.PositionAt(D3, time)) > NisiPassRadius);
            Assert.Null(AvoidPlayer(context, stage, D3, MT, now + 0.1));
        }

        [Fact]
        public void Near_wall_prison_keeps_all_DPS_separated_in_MT_practice()
        {
            // MT 練習，P2 起點 110.309。冰牢偏西，CC 尚在移動。
            // 舊直排被場邊壓縮，D1 δ 找不到路，途中撞上 D3 β。
            var points = new[]
            {
                new Vector2(93.1868f, 84.4891f), new Vector2(83.7872f, 108.5068f),
                new Vector2(89.5857f, 100.2975f), new Vector2(113.2982f, 96.3912f),
                new Vector2(112.8099f, 103.1967f), new Vector2(91.2947f, 96.2081f),
                new Vector2(111.986f, 99.5956f), new Vector2(117.8148f, 99.8092f)
            };
            var motion = new TeaP2Motion(points, Stages[StageRage3].Start);
            var context = new TeaP2Context(CreatePlan(new Random(1467965851)))
            {
                Position = slot => points[slot], Directed = slot => slot != MT,
                GuideCruise = true, CruiseChaserHide = new Vector2(91.0811f, 110.3379f),
                Prison = new Vector2(86.015f, 99.9923f), Motion = motion,
                Nisi = new[] { -1, -1, -1, -1, 3, 0, 1, 2 },
                NisiUntil = new[] { 0, 0, 0, 0, 134.0851, 134.461, 133.8565, 135.2848 }
            };
            BuildStage(StageRage3, context);
            // 222.0134 畫面，規劃時坦補仍在走上一段。
            points[ST] = new Vector2(83.3142f, 105.6733f);
            points[H1] = new Vector2(92.4387f, 100.6369f);
            points[H2] = new Vector2(110.029f, 97.7951f);
            var start = Stages[StageRowsDps].Start;
            points = SyncPositions(motion, points, _ => true, context.Alive, context.Directed, 222.032 - 110.309, start);
            context.CruiseChaserHide = new Vector2(90.6106f, 110.1113f);
            var stage = BuildStage(StageRowsDps, context);
            Assert.Empty(stage.Unresolved);
            Assert.Empty(stage.Tight);
            Assert.Empty(stage.Narrow);

            var lags = new[] { TeaP2Motion.StartLag - TimingSlack, TeaP2Motion.StartLag, TeaP2Motion.StartLag + TimingSlack };
            for (var i = D1; i <= D4; i++)
            {
                var target = stage.Targets[i];
                Assert.True(Vector2.Distance(target, Center) <= 18.501f);
                Assert.True(Shadowed(context.CruiseChaserHide, context.Prison, PrisonRadius, target));
                Assert.True(motion.EndOf(i) <= Stages[StageRowsDps].Deadline);
                for (var j = i + 1; j <= D4; j++)
                {
                    var minimum = float.MaxValue;
                    foreach (var a in lags)
                        foreach (var b in lags)
                            for (var t = start; t <= Stages[StageRowsSupport].Start; t += 0.01)
                                minimum = Math.Min(minimum, Vector2.Distance(motion.PositionAt(i, t, a), motion.PositionAt(j, t, b)));
                    Assert.True(minimum >= NisiClearance, $"D{i - D1 + 1}/D{j - D1 + 1}: {minimum:F3} m");
                }
            }
        }

        [Fact]
        public void Flame_cast_rechecks_the_stopped_boss_and_keeps_D3_clear()
        {
            var points = new[] { V(99.9618f, 91.3252f), V(90.8979f, 112.8099f), V(99.8092f, 97.3066f), V(99.8092f, 102.0066f),
                V(95.5977f, 105.6077f), V(101.3046f, 107.2861f), V(104.2039f, 106.4011f), V(98.4054f, 106.6147f) };
            var boss = V(97.3066f, 90.0435f);
            var context = new TeaP2Context(CreatePlan(new Random(814435721)))
            {
                BruteJustice = boss, LiquidRage2 = V(117.3876f, 99.9923f), Position = slot => points[slot],
                GuideBrute = true, Directed = slot => slot != MT,
            };
            bool Hit(Vector2 point) => InCone(boss, HeadingTo(boss, points[MT]), FlamethrowerRadius, FlamethrowerAngle, point);
            Assert.True(Hit(points[D3]));
            Assert.Null(AdjustFlameAtCast(context));
            context.Directed = slot => true;
            context.GuideBrute = false;
            Assert.Null(AdjustFlameAtCast(context));
            context.GuideBrute = true;
            var fix = AdjustFlameAtCast(context);
            Assert.True(fix.HasValue);
            points[MT] = fix.Value;
            Assert.True(Hit(context.LiquidRage2));
            Assert.DoesNotContain(points.Skip(1), Hit);
            Assert.Null(AdjustFlameAtCast(context));
        }

        [Fact]
        public void Rows_recheck_a_displaced_source_without_moving_the_practitioner()
        {
            var plan = CreatePlan(new Random(11));
            var context = new TeaP2Context(plan)
            {
                GuideCruise = true, CheckRowPositions = true,
                CruiseChaserHide = V(87, 106), Prison = V(86, 100),
                Position = slot => Center, Directed = slot => slot != D1,
            };
            var stage = BuildStage(StageRowsSupport, context);
            Assert.Equal(PropellerCast, stage.DepartOf(ST), 6);
            Assert.False(stage.Targets.ContainsKey(D1));
            foreach (var slot in new[] { D2, D3, D4 })
            {
                var partner = Enumerable.Range(0, 4).Single(i => plan.Judgment[i] == plan.Judgment[slot]);
                var spot = stage.Targets[slot];
                Assert.True(Shadowed(context.CruiseChaserHide, context.Prison, PrisonRadius, spot));
                Assert.True(Vector2.Distance(spot, stage.Targets[partner]) < NisiPassRadius);
                Assert.True(Vector2.Distance(spot, Center) <= 18.501f);
            }
        }

        [Fact]
        public void Return_pulls_back_from_landing_after_last_cone()
        {
            var context = new TeaP2Context(CreatePlan(new Random(7)))
            {
                GuideBrute = true, BruteJustice = SuperJumpBait,
            };
            var tank = BuildStage(StageReturn, context).Targets[MT];
            var destination = BruteJusticeMoves.Last().Position;
            Assert.True(Stages[StageReturn].Start > ApocalypseHits.Last());
            Assert.True(Vector2.Distance(SuperJumpBait, tank) > Vector2.Distance(SuperJumpBait, destination));
            Assert.Equal(BruteJusticeHitbox + 2.5f, Vector2.Distance(tank, destination), 4);
            Assert.True(Vector2.Distance(tank, Center) < 18.5f);
        }

        [Theory]
        [InlineData(5.4f)]
        [InlineData(4.998f)]
        [InlineData(3f)]
        public void Pull_uses_actual_hitbox_and_never_orders_tank_outside(float radius)
        {
            var boss = V(94, 100);
            var spot = PullSpot(boss, Center, radius);
            Assert.Equal(100 + radius + 2.5f, spot.X, 4);
            Assert.Equal(100f, spot.Y);
            Assert.Equal(Center, PullSpot(Center, Center, radius));
            var edge = PullSpot(Center, V(116, 100), radius);
            Assert.Equal(18.5f, Vector2.Distance(edge, Center), 4);
            Assert.True(BossPlanStale(null, boss));
            Assert.False(BossPlanStale(boss, boss + V(0.25f, 0)));
            Assert.True(BossPlanStale(boss, boss + V(0, 0.26f)));
        }

        [Fact]
        public void Opening_guides_only_directed_tanks_with_enmity()
        {
            var context = new TeaP2Context(CreatePlan(new Random(5)))
            {
                BruteJustice = BruteJusticeStart, CruiseChaserHide = CruiseChaserStart,
                GuideBrute = true, GuideCruise = true, Directed = slot => slot != MT,
            };
            var first = BuildStage(StageOpening, context);
            Assert.Equal(RingSpot(MT, OpeningRadius), first.Targets[MT]);
            Assert.Equal(CruiseChaserHitbox + 2.5f,
                Vector2.Distance(first.Targets[ST], CruiseChaserMoves[0].Position), 4);
            context.GuideCruise = false;
            context.Directed = slot => true;
            var second = BuildStage(StageOpening, context);
            Assert.Equal(RingSpot(ST, OpeningRadius), second.Targets[ST]);
            Assert.Equal(BruteJusticeHitbox + 2.5f,
                Vector2.Distance(second.Targets[MT], BruteJusticeMoves[0].Position), 4);
        }

        [Fact]
        public void Spin_kick_uses_locked_direction_and_keeps_the_transfer_pair()
        {
            var origin = V(100, 111);
            var heading = HeadingTo(origin, SpinKickTankSpot);
            Assert.True(InCone(origin, heading, SpinKickRadius, SpinKickAngle, SpinKickTankSpot));
            Assert.True(PlanTime(StageSpinKick) > SpinKickCast);
            var context = new TeaP2Context(CreatePlan(new Random(8)))
            {
                KickOrigin = origin, KickHeading = heading, CruiseChaserHide = Center,
            };
            var dodge = BuildStage(StageSpinKick, context).Targets[ST];
            var meet = BuildStage(StagePass1OffTank, context).Targets[D1];
            Assert.False(InCone(origin, heading, SpinKickRadius, SpinKickAngle, dodge));
            Assert.True(Vector2.Distance(dodge, meet) < NisiPassRadius);
            Assert.True(Vector2.Distance(dodge, Center) <= 18.501f);
        }

        [Fact]
        public void P2_exit_must_not_hide_bosses_after_the_P3_prelude_takes_over()
        {
            // P3 的時間停止轉場早於 P2 結束。檢查執行時刻，含排程卡頓後才執行的退場。
            Assert.Equal(178.60, AlexanderAppears, 6);
            Assert.True(CanExitP2Boss(true, CruiseChaserDefeated + 1));
            Assert.True(CanExitP2Boss(true, BruteJusticeDefeated + 1));
            Assert.True(CanExitP2Boss(true, 178.59));
            Assert.False(CanExitP2Boss(true, 178.60));
            Assert.False(CanExitP2Boss(true, 178.61));
            Assert.False(CanExitP2Boss(true, TeaSchedule.P3 - TeaSchedule.P2));
            Assert.True(CanExitP2Boss(false, 178.61)); // 單段 P2 沒有 P3 接手。
        }

        // ── 水、雷壓縮 ──

        /// <summary>依記錄檔每次分攤被打到的人推出下一個持有者：水＝離持有者最近、雷＝另一人。</summary>
        private static void AssertChain(int water0, int thunder0, int[] waterChain, int[] thunderChain, int[] firstRoundSpotsOrder = null)
        {
            var water = water0;
            var thunder = thunder0;
            var previous = -1;
            for (var round = 1; round <= 3; round++)
            {
                var groups = WaterThunderGroups(round, water, thunder, previous, _ => true);
                Assert.Equal(water, groups.Water[0]);
                Assert.Equal(thunder, groups.Thunder[0]);
                Assert.Equal(2, groups.Thunder.Length);
                Assert.Contains(waterChain[round], groups.Water);
                Assert.Contains(thunderChain[round], groups.Thunder);
                previous = water;
                water = waterChain[round];
                thunder = thunderChain[round];
            }
        }

        [Fact]
        public void Water_and_thunder_groups_match_pull_6()
        {
            // 〔記錄檔〕第 6 次：水 H2→D2→D3→D1、雷 D3→H1→H2→D2。
            AssertChain(H2, D3, new[] { H2, D2, D3, D1 }, new[] { D3, H1, H2, D2 });
            var round1 = WaterThunderGroups(1, H2, D3, -1, _ => true);
            Assert.Equal(new[] { H2, D2, D4 }, round1.Water);
            Assert.Equal(new[] { D3, H1 }, round1.Thunder);
            var round2 = WaterThunderGroups(2, D2, H1, H2, _ => true);
            Assert.Equal(new[] { D2, D3, D4 }, round2.Water);
            Assert.Equal(new[] { H1, H2 }, round2.Thunder);
            var round3 = WaterThunderGroups(3, D3, H2, D2, _ => true);
            Assert.Equal(new[] { H2, D2 }, round3.Thunder);
            Assert.Equal(new[] { D3, H1, D1, D4 }.OrderBy(x => x), round3.Water.OrderBy(x => x));
        }

        [Fact]
        public void Water_and_thunder_groups_match_pull_3()
        {
            // 〔記錄檔〕第 3 次：水 H1→D3→D2→H2、雷 D4→H2→H1→D3。
            AssertChain(H1, D4, new[] { H1, D3, D2, H2 }, new[] { D4, H2, H1, D3 });
        }

        [Fact]
        public void Nobody_takes_a_stack_of_the_element_they_are_weak_to()
        {
            var random = new Random(7);
            for (var i = 0; i < 500; i++)
            {
                var plan = CreatePlan(random);
                var rounds = PlannedWaterThunder(plan);
                var waterWeak = new HashSet<int>();
                var thunderWeak = new HashSet<int>();
                foreach (var round in rounds)
                {
                    Assert.True(round.Water.Length >= WaterMinimum);
                    Assert.Equal(ThunderPlayers, round.Thunder.Length);
                    foreach (var slot in round.Water)
                        Assert.DoesNotContain(slot, waterWeak);
                    foreach (var slot in round.Thunder)
                        Assert.DoesNotContain(slot, thunderWeak);
                    Assert.DoesNotContain(MT, round.Water.Concat(round.Thunder));
                    Assert.DoesNotContain(ST, round.Water.Concat(round.Thunder));
                    // 耐性降低 31 秒：只影響下一次。
                    waterWeak = new HashSet<int> { round.Water[0] };
                    thunderWeak = new HashSet<int> { round.Thunder[0] };
                }
            }
        }

        // ── 計數 ──

        [Fact]
        public void Enumeration_groups_swap_d3_and_d4_when_both_markers_share_a_group()
        {
            // 〔記錄檔〕第 6 次頭標 D2、D4：北組 H1＋D2＋D3、南組 H2＋D1＋D4。
            EnumerationGroups(D2, D4, out var north, out var south);
            Assert.Equal(D3, north);
            Assert.Equal(D4, south);
            // 〔記錄檔〕第 3 次頭標 D2、D3（同在北組）：D3、D4 對調。
            EnumerationGroups(D2, D3, out north, out south);
            Assert.Equal(D4, north);
            Assert.Equal(D3, south);
            EnumerationGroups(D1, D4, out north, out south);
            Assert.Equal(D4, north);
            // 〔記錄檔〕第 2 次 D2、D1；第 7 次 D4、D3：各組一個。
            EnumerationGroups(D1, D2, out north, out south);
            Assert.Equal(D3, north);
            EnumerationGroups(D4, D3, out north, out south);
            Assert.Equal(D3, north);
        }

        // ── 非判決 ──

        [Fact]
        public void Nisi_passes_reproduce_pull_6()
        {
            // 〔記錄檔〕第 6 次：起始 α H2、β H1、γ ST、δ MT；判決 α D2/MT、β D3/H2、γ D4/ST、δ D1/H1；計數頭標 D2、D4。
            var plan = new TeaP2Plan { NisiOnSupports = true };
            plan.InitialNisi = new[] { 3, 2, 1, 0, -1, -1, -1, -1 };
            plan.Judgment = new[] { 0, 2, 3, 1, 3, 0, 1, 2 };
            plan.Enumeration = new[] { D2, D4 };
            var pass1 = HoldingAfterPass1(plan);
            // 第 1 次：D4 拿 α（H2）、D2 拿 δ（MT）、D3 拿 β（H1）、D1 拿 γ（ST）。
            Assert.Equal(new[] { 3, 2, 1, 0, 2, 3, 1, 0 }, pass1);
            var pass2 = HoldingAfterPass2(plan, D3, D4);
            Assert.Equal(new[] { 3, 2, 1, 0 }, pass2.Take(4));
            // 第 3 次：D1（判決 δ）找持有 δ 的 MT〔記錄檔〕+100.1 D1 在 MT 旁邊。
            var empty = pass2.Select((letter, slot) => slot >= 4 ? -1 : letter).ToArray();
            Assert.Equal(MT, Pass3Target(D1, empty, plan.Judgment));
            Assert.Equal(H2, Pass3Target(D2, empty, plan.Judgment));
            Assert.Equal(H1, Pass3Target(D3, empty, plan.Judgment));
            Assert.Equal(ST, Pass3Target(D4, empty, plan.Judgment));
            // 全部傳完：每個人身上的字母等於判決。
            Assert.Empty(VerdictFailures(plan.Judgment, plan.Judgment, _ => true));
        }

        [Fact]
        public void Verdict_fails_when_one_player_misses_a_letter()
        {
            // 〔記錄檔〕第 4 次：ST 沒有把 β 交給 D1，MT 與 D1 都缺 β。
            var judgment = new[] { 1, 0, 2, 3, 1, 3, 2, 0 };
            var holding = (int[])judgment.Clone();
            holding[D1] = -1;
            Assert.Equal(new[] { D1 }, VerdictFailures(holding, judgment, _ => true));
            // 陣亡的人不判定。
            Assert.Empty(VerdictFailures(holding, judgment, slot => slot != D1));
        }

        [Fact]
        public void Pass3_works_when_dps_start_with_the_nisi()
        {
            // 〔記錄檔〕第 7 次起始持有者是四名 DPS：第 3 次傳遞改成「持有 X 的 DPS 找判決 X 的坦補」。
            var holding = new[] { -1, -1, -1, -1, 0, 1, 2, 3 };
            var judgment = new[] { 3, 2, 1, 0, 0, 1, 2, 3 };
            Assert.Equal(H2, Pass3Target(D1, holding, judgment));
            Assert.Equal(MT, Pass3Target(D4, holding, judgment));
        }

        [Fact]
        public void Line_order_is_alpha_beta_delta_gamma_from_the_prison()
        {
            Assert.Equal(0, RowOfLetter[0]);
            Assert.Equal(1, RowOfLetter[1]);
            Assert.Equal(2, RowOfLetter[3]);
            Assert.Equal(3, RowOfLetter[2]);
        }

        // ── 範圍 ──

        [Fact]
        public void Logged_line_behind_the_ice_prison_is_shadowed()
        {
            // 〔記錄檔〕第 6 次 +129.04：巡航驅逐者 (87.30,105.97)、冰牢 (86.02,99.90)，全員 0 人命中。
            var cc = V(87.30f, 105.97f);
            var prison = V(86.02f, 99.90f);
            var logged = new[] { V(87.24f, 96.15f), V(88.52f, 88.18f), V(87.51f, 90.96f), V(86.90f, 93.28f),
                V(87.39f, 90.78f), V(86.59f, 96.15f), V(86.75f, 93.40f), V(88.46f, 88.21f) };
            Assert.All(logged, p => Assert.True(Shadowed(cc, prison, PrisonRadius, p)));
            Assert.False(Shadowed(cc, prison, PrisonRadius, V(95, 95)));
            Assert.False(Shadowed(cc, prison, PrisonRadius, V(86.5f, 103f)));
        }

        [Fact]
        public void Hide_rows_are_shadowed_and_inside_the_arena()
        {
            var cc = V(87.30f, 105.97f);
            // 冰牢在水分攤①持有者的位置（站位 (86,100) 附近，實際位置有誤差）。
            foreach (var prison in new[] { V(86.02f, 99.90f), V(86.5f, 100.5f), V(85.2f, 99.0f), V(87.0f, 101.0f), V(86.0f, 98.6f) })
            {
                var rows = HideRows(cc, prison, out var inward);
                foreach (var row in rows)
                    foreach (var side in new[] { RowHalfGap, -RowHalfGap })
                    {
                        var spot = row + inward * side;
                        Assert.True(Shadowed(cc, prison, PrisonRadius, spot), $"{prison} {spot}");
                        Assert.True(Vector2.Distance(spot, Center) <= 18.5f, $"{prison} {spot}");
                    }
                for (var k = 0; k + 1 < rows.Length; k++)
                    Assert.InRange(Vector2.Distance(rows[k], rows[k + 1]), 2.35f, 3.0f);
            }
        }

        [Fact]
        public void Hide_rows_stay_inside_the_fence_when_the_cruise_chaser_is_pulled_north()
        {
            // 〔使用者日誌 2026-12-22〕練習者挑釁巡航驅逐者，把牠拉到冰牢東北方；直排放不下，ST 被送到 (80.28,109.00) 踩電網。
            var cc = V(92.21f, 90.26f);
            var prison = V(86.0f, 100.0f);
            var rows = HideRows(cc, prison, out _);
            Assert.Equal(4, rows.Length);
            Assert.All(rows, row => Assert.True(Vector2.Distance(row, Center) <= 18.51f, $"{row} 出界"));
            Assert.All(rows, row => Assert.True(Shadowed(cc, prison, PrisonRadius, row), $"{row} 不在冰牢後面"));
            for (var a = 0; a < 4; a++)
                for (var b = a + 1; b < 4; b++)
                    Assert.True(Vector2.Distance(rows[a], rows[b]) >= NisiClearance, $"{rows[a]} 與 {rows[b]} 太近");
        }

        [Fact]
        public void Hide_rows_never_leave_the_fence_wherever_the_cruise_chaser_is()
        {
            foreach (var prison in new[] { V(86, 100), V(85.2f, 99), V(87, 101), V(83, 104), V(100, 85) })
                for (var x = 82; x <= 118; x += 2)
                    for (var y = 82; y <= 118; y += 2)
                    {
                        var cc = V(x, y);
                        if (Vector2.Distance(cc, Center) > 19)
                            continue;
                        var rows = HideRows(cc, prison, out var inward);
                        Assert.Equal(4, rows.Length);
                        Assert.True(Math.Abs(inward.Length() - 1) < 0.01f, $"{cc} {prison} {inward}");
                        Assert.All(rows, row => Assert.True(Vector2.Distance(row, Center) <= 18.51f, $"巡航驅逐者 {cc}、冰牢 {prison}：{row} 出界"));
                    }
        }

        [Fact]
        public void Apocalypse_range_is_consistent_with_the_log()
        {
            // 〔記錄檔〕第 6 次：殘暴正義號 (115.65,101.88)，面向 −1.52；+159.8～164.1 的位置 0 人命中。
            var bj = V(115.65f, 101.88f);
            const float heading = -1.52f;
            var logged = new[] { V(82.69f, 103.64f), V(84.93f, 104.74f), V(86.4f, 91.9f), V(86.2f, 94.8f), V(87.5f, 90.6f),
                V(86.6f, 96.1f), V(115.62f, 107.26f), V(87.7f, 92.7f) };
            Assert.All(logged, p => Assert.False(InCone(bj, heading, ApocalypseRadius, ApocalypseAngle, p)));
            // 用 25＋殘暴正義號目標圈（30.4）時，29.5 米外的人會被打到，和記錄檔不符。
            Assert.True(InCone(bj, heading, 25 + BruteJusticeHitbox, ApocalypseAngle, bj + Forward(heading) * 29.5f));
        }

        [Fact]
        public void Logged_flamethrower_covers_liquid_rage_two_only()
        {
            // 〔記錄檔〕第 6 次 +90.05：殘暴正義號 (106.55,90.84) 打 MT (109.59,92.40)，活水之怒② (117.37,100.01) 被消除。
            var bj = V(106.55f, 90.84f);
            var heading = HeadingTo(bj, V(109.59f, 92.40f));
            Assert.True(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, V(117.37f, 100.01f)));
            foreach (var other in new[] { V(99.8f, 96.6f), V(99.8f, 102.0f), V(98.2f, 105.5f), V(103.3f, 102.2f), V(91.0f, 113.2f), V(99.2f, 91.9f) })
                Assert.False(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, other), other.ToString());
            // 模擬的 MT 站位一樣蓋得到。
            var spot = FlamethrowerTankSpot(bj, V(117.4f, 100f));
            Assert.True(InCone(bj, HeadingTo(bj, spot), FlamethrowerRadius, FlamethrowerAngle, V(117.4f, 100f)));
        }

        [Fact]
        public void Spread_angles_follow_the_logged_layouts()
        {
            // 〔記錄檔〕各組的中心方向：東北／西南 341、112、166、297；西北／東南 32、85、200、262；東／西 10、140、186、326。
            void Check(ChakramLayout layout, double north, double east, double south, double west)
            {
                Assert.InRange(Math.Abs(SignedDifference(SpreadAngle(MT, layout), north)), 0, 15);
                Assert.InRange(Math.Abs(SignedDifference(SpreadAngle(H2, layout), east)), 0, 18);
                Assert.InRange(Math.Abs(SignedDifference(SpreadAngle(ST, layout), south)), 0, 15);
                Assert.InRange(Math.Abs(SignedDifference(SpreadAngle(H1, layout), west)), 0, 18);
            }
            Check(ChakramLayout.NortheastSouthwest, 341, 112, 166, 297);
            Check(ChakramLayout.NorthwestSoutheast, 32, 85, 200, 262);
            Check(ChakramLayout.EastWest, 10, 140, 186, 326);
        }

        [Fact]
        public void Spread_spots_avoid_both_lasers_and_each_other()
        {
            var random = new Random(3);
            for (var i = 0; i < 400; i++)
            {
                var plan = CreatePlan(random);
                var spots = Enumerable.Range(0, 8).Select(slot => SpreadSpot(slot, plan)).ToArray();
                for (var slot = 0; slot < 8; slot++)
                {
                    for (var chakram = 0; chakram < 2; chakram++)
                    {
                        var origin = ChakramPosition(plan.Chakrams, chakram);
                        var heading = ChakramHeading(plan.Chakrams, chakram, plan.ChakramJitter[chakram]);
                        Assert.False(InRectangle(origin, heading, ChakramLength, ChakramHalfWidth + 1, spots[slot]), $"{plan.Chakrams} {slot}");
                    }
                    for (var other = slot + 1; other < 8; other++)
                        Assert.True(Vector2.Distance(spots[slot], spots[other]) > 3, $"{plan.Chakrams} {slot} {other}");
                    // 鷹式破壞砲落在散開的位置，回中心的位置離每一個落點都超過 10 米。
                    for (var other = 0; other < 8; other++)
                        Assert.True(Vector2.Distance(RingSpot(other, HawkRadiusSafe), spots[slot]) > HawkRadius + 1);
                }
            }
        }

        // ── 整套走位（隨機的各種組合）──

        private sealed class Run
        {
            internal TeaP2Plan Plan;
            internal TeaP2Context Context;
            internal TeaP2Motion Motion;
            internal readonly Dictionary<int, Vector2[]> After = new Dictionary<int, Vector2[]>();
            internal bool Practice;
            internal readonly Dictionary<int, TeaP2Stage> Built = new Dictionary<int, TeaP2Stage>();
            /// <summary>不同字母的兩人進入傳遞距離（模擬時兩人都會陣亡）。</summary>
            internal readonly List<string> Clashes = new List<string>();
            /// <summary>走位規劃找不到完全避開的路線的人。</summary>
            internal readonly List<string> Unresolved = new List<string>();
            /// <summary>非判決（同 TeaP2.TickNisi：從 NisiGiven 起每 0.1 秒判定一次）。</summary>
            internal readonly int[] Nisi = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly double[] NisiUntil = new double[8];
            internal int NisiStep;
            /// <summary>終審閉庭生效時（最後一次判定）每個人身上的字母。</summary>
            internal readonly int[] AtVerdict = Enumerable.Repeat(-1, 8).ToArray();

            /// <summary>
            /// 某人在某個時間的位置（同 TeaP2Motion：跑速 6 米／秒，來不及到位時衝刺 7.8 米／秒）。
            /// 模擬隊員（含示範模式的替身）的判定位置就是實際位置；只有本人操作的角色有判定延遲。
            /// </summary>
            internal Vector2 PositionAt(int slot, double time) => Motion.PositionAt(slot, time, slot % 2 == 1 && !double.IsNaN(OddLag) ? OddLag : Lag);

            /// <summary>
            /// 實際執行的起步延遲（2026-12-18）：規劃用 TeaP2Motion.StartLag，驗證時改用別的延遲，
            /// 確認實際移動比預測早或晚一點時仍不會碰到（重播量到 0.40～0.51 秒）。
            /// </summary>
            internal double Lag = TeaP2Motion.StartLag;

            /// <summary>
            /// 單數 slot（ST、H2、D2、D4）的起步延遲；NaN 時和 Lag 相同（2026-12-18）。
            /// 用來驗證每個人起步早晚不一樣時（相向交錯的兩人一個早、一個晚）仍不會碰到。
            /// </summary>
            internal double OddLag = double.NaN;
        }

        /// <summary>把非判決推進到 before 之前的最後一次判定（同 TeaP2.StartNisi 與 TickNisi；+133.23 全部清除）。</summary>
        private static void AdvanceNisi(Run run, double before)
        {
            while (true)
            {
                var time = NisiGiven + run.NisiStep * 0.1;
                if (time >= before - 1e-6 || time >= StatusesCleared)
                    break;
                if (run.NisiStep == 0)
                    for (var slot = 0; slot < 8; slot++)
                        if (run.Plan.InitialNisi[slot] >= 0)
                        {
                            run.Nisi[slot] = run.Plan.InitialNisi[slot];
                            run.NisiUntil[slot] = time + NisiSeconds;
                        }
                var clashes = new List<(int A, int B)>();
                Func<int, int, bool> filter = null;
                if (run.Practice)
                    filter = (a, b) => PracticeContact(a, b, time, run.Nisi, run.Plan.Judgment, i => i != D3,
                        id => run.Built.TryGetValue(id, out var stage) ? stage : null);
                StepNisi(run.Nisi, run.NisiUntil, time, slot => run.PositionAt(slot, time), _ => true, clashes, null, filter);
                foreach (var (a, b) in clashes)
                    run.Clashes.Add($"{Stages.Last(s => s.Start <= time + 1e-6).Name}：slot {a} 與 slot {b}（不同字母）");
                if (time <= VerdictEffect + 1e-6)
                    Array.Copy(run.Nisi, run.AtVerdict, 8);
                run.NisiStep++;
            }
            if (before >= StatusesCleared)
                for (var slot = 0; slot < 8; slot++)
                    run.Nisi[slot] = -1;
        }

        private const float Separation = 2.3f;

        [Fact]
        public void Practice_NPC_contact_never_kills_or_steals_a_letter()
        {
            var plan = CreatePlan(new Random(1));
            var stages = new TeaP2Stage[Stages.Length];
            var pass = new TeaP2Stage(StagePass1, "H1 D3", 37, 39.5, 41);
            stages[StagePass1] = pass;
            pass.Exempt(H1, D3);
            foreach (var player in Enumerable.Range(-1, 9))
            foreach (var a in Enumerable.Range(0, 8))
            foreach (var b in Enumerable.Range(a + 1, 7 - a))
            {
                var letters = Enumerable.Repeat(-1, 8).ToArray();
                var until = Enumerable.Repeat(55d, 8).ToArray();
                var clashes = new List<(int, int)>();
                void Touch(double now) => StepNisi(letters, until, now, i => Center, i => i == a || i == b, clashes, null,
                    (left, right) => PracticeContact(left, right, now, letters, plan.Judgment, i => i != player, id => stages[id]));
                letters[a] = 0;
                letters[b] = 1;
                Touch(39);
                Assert.Empty(clashes);
                letters[b] = -1;
                Touch(30);
                Assert.Equal(-1, letters[b]);
                Touch(39);
                Assert.Equal(a == H1 && b == D3 ? 0 : -1, letters[b]);
            }
        }

        [Fact]
        public void Practice_D3_all_four_intended_handoffs_still_work()
        {
            foreach (var plan in Plans(308, 24))
            {
                var run = Simulate(plan, practice: true);
                Assert.Empty(run.Clashes);
                Assert.Equal(plan.Judgment, run.AtVerdict);
            }
        }


        /// <summary>照時間軸跑完整個 P2 的走位（同 TeaP2.RunStage：每段開始時用當下的非判決與位置建立、規劃）。</summary>
        private static Run Simulate(TeaP2Plan plan, double lag = TeaP2Motion.StartLag, double oddLag = double.NaN, bool practice = false)
        {
            var run = new Run { Plan = plan, Context = new TeaP2Context(plan), Lag = lag, OddLag = oddLag, Practice = practice };
            var context = run.Context;
            context.LiquidRage1 = context.Prison = context.Rounds[0].Spots[context.Rounds[0].Water[0]];
            context.LiquidRage2 = context.Rounds[1].Spots[context.Rounds[1].Water[0]];
            context.LiquidRage3 = context.Rounds[2].Spots[context.Rounds[2].Water[0]];
            var positions = Enumerable.Range(0, 8).Select(slot => RingSpot(slot, OpeningRadius)).ToArray();
            run.Motion = context.Motion = new TeaP2Motion(positions, 0);
            var now = 0.0;
            context.Position = slot => run.PositionAt(slot, now);
            for (var id = 0; id < Stages.Length; id++)
            {
                now = Stages[id].Start;
                AdvanceNisi(run, now);
                context.Nisi = (int[])run.Nisi.Clone();
                context.NisiUntil = (double[])run.NisiUntil.Clone();
                if (id == StagePass3 || id == StageWater3Dps)
                    context.Holding = Enumerable.Range(0, 8).Select(slot => InStartingGroup(plan, slot) ? run.Nisi[slot] : -1).ToArray();
                if (id == StageFlamethrower)
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, Stages[id].Start);
                var stage = BuildStage(id, context);
                run.Built[id] = stage;
                foreach (var slot in stage.Unresolved)
                    run.Unresolved.Add($"{stage.Name}：slot {slot} 找不到路線");
                foreach (var pair in stage.Targets)
                    positions[pair.Key] = pair.Value;
                run.After[id] = (Vector2[])positions.Clone();
            }
            AdvanceNisi(run, VerdictEffect + 0.05);
            return run;
        }

        private static IEnumerable<TeaP2Plan> Plans(int seed, int count)
        {
            var random = new Random(seed);
            for (var i = 0; i < count; i++)
                yield return CreatePlan(random);
        }

        [Fact]
        public void Stacks_have_the_right_players()
        {
            foreach (var plan in Plans(12, 300))
            {
                var run = Simulate(plan);
                for (var round = 1; round <= 3; round++)
                {
                    var stage = round == 1 ? StageWater1 : round == 2 ? StageWater2Support : StageWater3Support;
                    var positions = run.After[stage];
                    var groups = run.Context.Rounds[round - 1];
                    var waterCenter = positions[groups.Water[0]];
                    var thunderCenter = positions[groups.Thunder[0]];
                    var waterHit = Enumerable.Range(0, 8).Where(s => Vector2.Distance(positions[s], waterCenter) <= CompressionRadius).ToArray();
                    var thunderHit = Enumerable.Range(0, 8).Where(s => Vector2.Distance(positions[s], thunderCenter) <= CompressionRadius).ToArray();
                    Assert.Equal(groups.Thunder.OrderBy(x => x), thunderHit);
                    Assert.Equal(groups.Water.OrderBy(x => x), waterHit);
                }
            }
        }

        [Fact]
        public void Enumeration_has_exactly_three_in_each_circle_and_missiles_hit_d3_d4()
        {
            foreach (var plan in Plans(13, 300))
            {
                var run = Simulate(plan);
                var bj = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, EarthMissileCast);
                var missile = run.After[StageRage1Support];
                var farthest = Enumerable.Range(0, 8).OrderByDescending(s => Vector2.Distance(missile[s], bj)).Take(2).OrderBy(x => x);
                Assert.Equal(new[] { D3, D4 }, farthest);
                var positions = run.After[StageEnumeration];
                foreach (var marker in plan.Enumeration)
                {
                    var inside = Enumerable.Range(0, 8).Count(s => Vector2.Distance(positions[s], positions[marker]) <= EnumerationRadius);
                    Assert.Equal(EnumerationPlayers, inside);
                }
                var ice = positions[plan.IceTank];
                var rage = run.Context.LiquidRage1;
                Assert.InRange(Vector2.Distance(ice, rage), DrainRadius + 0.5f, FreezeRadius - 0.3f);
                Assert.Equal(1, Enumerable.Range(0, 8).Count(s => Vector2.Distance(positions[s], ice) <= IceMissileRadius));
                // 地雷：ST 以外的人不會踩到（地雷在 +64.68 開始有效）。
                foreach (var id in new[] { StageEnumeration, StagePass2Healers, StageMines, StagePass2MainTank, StagePass2OffTank })
                    foreach (var mine in run.Context.Mines)
                        for (var slot = 0; slot < 8; slot++)
                            if (slot != ST)
                                Assert.True(Vector2.Distance(run.After[id][slot], mine) > MineTriggerRadius + 0.5f, $"{id} {slot}");
            }
        }

        /// <summary>
        /// 大地飛彈落下時（含判定延遲，往前看 0.6 秒）沒有人在落點範圍內：D3、D4 閃開後要等飛彈落下才回去集合，
        /// 走回去的路線會穿過自己的落點（2026-12-16 使用者回報：示範模式 D3 被大地飛彈打到）。
        /// </summary>
        [Fact]
        public void Nobody_walks_into_earth_missiles_before_they_land()
        {
            foreach (var plan in Plans(15, 300))
            {
                var run = Simulate(plan);
                var centers = new[] { D3, D4 }.Select(slot => run.PositionAt(slot, EarthMissileCast)).ToArray();
                for (var slot = 0; slot < 8; slot++)
                    for (var time = EarthMissileEffect - 0.6; time <= EarthMissileEffect + 1e-6; time += 0.05)
                        foreach (var center in centers)
                        {
                            var distance = Vector2.Distance(run.PositionAt(slot, time), center);
                            Assert.True(distance > EarthMissileRadius + 0.3f,
                                FormattableString.Invariant($"slot {slot} 在 {time:0.00} 秒離落點 {distance:0.00} 米"));
                        }
            }
        }

        /// <summary>地雷生效期間（+64.68～+73.92）只有 ST 會碰到地雷，其他人走位的途中也不會經過（不只看到位後的位置）。</summary>
        [Fact]
        public void Only_the_off_tank_passes_over_mines_while_they_are_armed()
        {
            foreach (var plan in Plans(16, 300))
            {
                var run = Simulate(plan);
                var mines = new[] { D3, D4 }.Select(slot => run.PositionAt(slot, MineCast)).ToArray();
                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot == ST)
                        continue;
                    for (var time = MinesArmed; time <= MinesDetonate; time += 0.05)
                        foreach (var mine in mines)
                        {
                            var distance = Vector2.Distance(run.PositionAt(slot, time), mine);
                            Assert.True(distance > MineTriggerRadius + 0.3f,
                                FormattableString.Invariant($"slot {slot} 在 {time:0.00} 秒離地雷 {distance:0.00} 米"));
                        }
                }
            }
        }

        [Fact]
        public void Everyone_stays_out_of_liquid_rage_drain_range()
        {
            foreach (var plan in Plans(14, 300))
            {
                var run = Simulate(plan);
                Assert.All(run.After[StageRage1Support], p => Assert.True(Vector2.Distance(p, run.Context.LiquidRage1) > DrainRadius + 0.5f));
                Assert.All(run.After[StageEnumeration], p => Assert.True(Vector2.Distance(p, run.Context.LiquidRage1) > DrainRadius + 0.5f));
                Assert.All(run.After[StageRage2], p => Assert.True(Vector2.Distance(p, run.Context.LiquidRage2) > DrainRadius + 0.5f));
                var rage3 = run.Context.Rounds[2].Spots[run.Context.Rounds[2].Water[0]];
                Assert.All(run.After[StageRowsDps], p => Assert.True(Vector2.Distance(p, rage3) > DrainRadius + 0.5f));
            }
        }

        [Fact]
        public void Flamethrower_hits_only_the_main_tank_and_liquid_rage()
        {
            foreach (var plan in Plans(15, 200))
            {
                var run = Simulate(plan);
                var positions = run.After[StageFlamethrower];
                var bj = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, FlamethrowerEffect);
                var heading = HeadingTo(bj, positions[MT]);
                Assert.True(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, run.Context.LiquidRage2));
                for (var slot = 1; slot < 8; slot++)
                    Assert.False(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, positions[slot]), slot.ToString());
            }
        }

        [Fact]
        public void Everyone_hides_behind_the_prison_and_pairs_meet_in_rows()
        {
            foreach (var plan in Plans(16, 300))
            {
                var run = Simulate(plan);
                var positions = run.After[StageRowsSupport];
                for (var slot = 0; slot < 8; slot++)
                    Assert.True(Shadowed(run.Context.CruiseChaserHide, run.Context.Prison, PrisonRadius, positions[slot]), slot.ToString());
                for (var a = 0; a < 4; a++)
                    for (var b = 4; b < 8; b++)
                    {
                        var distance = Vector2.Distance(positions[a], positions[b]);
                        if (plan.Judgment[a] == plan.Judgment[b])
                            Assert.True(distance <= NisiPassRadius - 0.5f);
                        else
                            Assert.True(distance >= Separation);
                    }
            }
        }

        [Fact]
        public void Pass_contacts_happen_in_each_round()
        {
            foreach (var plan in Plans(17, 200))
            {
                var run = Simulate(plan);
                bool Touch(int stage, int a, int b) => Vector2.Distance(run.After[stage][a], run.After[stage][b]) <= NisiPassRadius - 0.5f;
                Assert.True(Touch(StagePass1, MT, D2));
                Assert.True(Touch(StagePass1, H1, D3));
                Assert.True(Touch(StagePass1, H2, D4));
                Assert.True(Touch(StagePass1OffTank, ST, D1));
                Assert.True(Touch(StagePass2Healers, H1, run.Context.NorthOther));
                Assert.True(Touch(StagePass2Healers, H2, run.Context.SouthOther));
                Assert.True(Touch(StagePass2MainTank, MT, D2));
                Assert.True(Touch(StagePass2OffTank, ST, D1));
                var holding = HoldingAfterPass2(plan, run.Context.NorthOther, run.Context.SouthOther)
                    .Select((letter, slot) => InStartingGroup(plan, slot) ? letter : -1).ToArray();
                foreach (var dps in new[] { D1, D2, D3, D4 })
                    Assert.True(Touch(StagePass3, dps, Pass3Target(dps, holding, plan.Judgment)));
            }
        }

        /// <summary>
        /// 照走位途中的位置模擬整段非判決（每 0.1 秒，同 TeaP2.TickNisi）：不同字母的兩人不會靠到傳遞距離內
        /// （〔攻略〕不同非判決的兩人碰到會一起陣亡），走位規劃都找得到路線，終審閉庭時每個人的非判決都和判決相同。
        /// </summary>
        [Theory]
        [InlineData(TeaP2Motion.StartLag)]
        // 2026-12-18 使用者回報水雷①時 H2 與 D3 碰到陣亡：實際起步比預測晚。重播量到的等效延遲 0.40～0.51 秒，前後各多驗一點。
        [InlineData(0.35)]
        [InlineData(0.40)]
        [InlineData(0.45)]
        [InlineData(0.55)]
        // 2026-12-18 使用者回報水雷①時 H1 與 D4 相向交錯陣亡：每個人的起步早晚不一樣也要安全。
        // 重播量到的延遲 0.40～0.51 秒，這裡驗一半人早 0.05 秒、一半人晚 0.05 秒（差 0.1 秒時約 5% 的組合會碰到，見 TeaP2Data.TimingSlack）。
        [InlineData(0.45, 0.55)]
        [InlineData(0.55, 0.45)]
        public void Different_nisi_never_meet_and_everyone_ends_with_their_judgment(double lag, double oddLag = double.NaN)
        {
            var problems = new List<string>();
            foreach (var plan in Plans(19, 200))
            {
                var run = Simulate(plan, lag, oddLag);
                problems.AddRange(run.Clashes);
                problems.AddRange(run.Unresolved);
                for (var slot = 0; slot < 8; slot++)
                    if (run.AtVerdict[slot] != plan.Judgment[slot])
                        problems.Add($"終審閉庭：slot {slot} 非判決和判決不同");
            }
            var distinct = problems.GroupBy(p => p).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} ×{g.Count()}").Take(60).ToArray();
            Assert.True(distinct.Length == 0, string.Join("\n", distinct));
        }

        /// <summary>
        /// 走位途中（不只看到位後的位置）不同字母、或有與沒有非判決的兩人至少相距 NisiPassRadius + 0.2 米（傳遞的配對除外）。
        /// </summary>
        [Fact]
        public void Nisi_holders_keep_their_distance_while_walking()
        {
            var problems = new List<string>();
            foreach (var plan in Plans(11, 200))
            {
                var run = Simulate(plan);
                var replay = new Run { Plan = plan, Motion = run.Motion };
                for (var id = 0; id < Stages.Length; id++)
                {
                    var stage = run.Built[id];
                    var end = id + 1 < Stages.Length ? Stages[id + 1].Start : stage.Arrive + 2;
                    for (var time = Math.Max(stage.Start, NisiGiven + 0.05); time < Math.Min(end, VerdictEffect); time += 0.1)
                    {
                        AdvanceNisi(replay, time);
                        for (var a = 0; a < 8; a++)
                            for (var b = a + 1; b < 8; b++)
                            {
                                if (replay.Nisi[a] == replay.Nisi[b] || stage.IsExempt(a, b) || id > 0 && run.Built[id - 1].IsExempt(a, b))
                                    continue;
                                var distance = Vector2.Distance(run.PositionAt(a, time), run.PositionAt(b, time));
                                if (distance < NisiPassRadius + 0.2f)
                                    problems.Add($"{stage.Name}：slot {a} 與 slot {b}");
                            }
                    }
                }
            }
            var distinct = problems.GroupBy(p => p).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} ×{g.Count()}").Take(60).ToArray();
            Assert.True(distinct.Length == 0, string.Join("\n", distinct));
        }

        /// <summary>活水之怒出現 3.9 秒後（吸取生效）到消失前，走位途中沒有人進到 8 米內。</summary>
        [Fact]
        public void Nobody_walks_into_liquid_rage_drain_range_while_it_is_armed()
        {
            foreach (var plan in Plans(20, 200))
            {
                var run = Simulate(plan);
                var rages = new[] { run.Context.LiquidRage1, run.Context.LiquidRage2, run.Context.LiquidRage3 };
                for (var k = 0; k < 3; k++)
                    for (var time = CompressionBurst[k] + LiquidRageDelay + DrainArmDelay; time <= RageGoneAt[k]; time += 0.1)
                        for (var slot = 0; slot < 8; slot++)
                        {
                            var distance = Vector2.Distance(run.PositionAt(slot, time), rages[k]);
                            Assert.True(distance > DrainRadius + 0.2f,
                                FormattableString.Invariant($"活水之怒{k + 1}：slot {slot} 在 {time:0.00} 秒離 {distance:0.00} 米"));
                        }
            }
        }

        [Fact]
        public void Spin_kick_rocket_punch_super_jump_and_apocalypse_positions_are_safe()
        {
            var run = Simulate(CreatePlan(new Random(18)));
            // 迴旋碎踢：巡航驅逐者在讀條開始時面向 ST（南），ST 側閃到西側。
            var cc = BossPositionAt(CruiseChaserMoves, CruiseChaserStart, SpinKickCast);
            var heading = HeadingTo(cc, Pass1Spot(ST));
            Assert.All(run.After[StageSpinKick], p => Assert.False(InCone(cc, heading, SpinKickRadius, SpinKickAngle, p)));
            // 雙重火箭拳擊：只有兩名坦克在 MT 的 3 米內。
            var punch = run.After[StageRocketPunch];
            Assert.Equal(new[] { MT, ST }, Enumerable.Range(0, 8).Where(s => Vector2.Distance(punch[s], punch[MT]) <= RocketPunchRadius));
            // 超級跳躍：D3 最遠，其他人離 D3 超過 10 米。
            var jump = run.After[StageSuperJump];
            var bj = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, SuperJumpEffect);
            Assert.Equal(D3, Enumerable.Range(0, 8).OrderByDescending(s => Vector2.Distance(jump[s], bj)).First());
            Assert.Equal(1, Enumerable.Range(0, 8).Count(s => Vector2.Distance(jump[s], jump[D3]) <= SuperJumpRadius));
            // 末世宣言：朝 MT 的扇形 25.5 米內沒有人。
            var apocalypse = run.After[StageApocalypse];
            var facing = HeadingTo(SuperJumpBait, apocalypse[MT]);
            Assert.All(apocalypse, p => Assert.False(InCone(SuperJumpBait, facing, ApocalypseRadius, ApocalypseAngle, p)));
        }

        /// <summary>
        /// 2026-12-18 使用者回報的那一輪（蒸氣戰輪西北／東南；非判決 D1β、D2γ、D3δ、D4α；水 H2、雷 D1）：
        /// 水雷①時 H1（δ）往東、D4（α）往西，原本的規劃讓兩人相距 2.44 米擦身而過，實際切彎後碰到而陣亡。
        /// 現在兩人最近的距離要留出 TimingSlack 與 PathSlack 的餘裕，起步早晚不同時也不會碰到。
        /// </summary>
        [Fact]
        public void Reported_water_one_crossing_keeps_a_margin()
        {
            var plan = new TeaP2Plan { Chakrams = ChakramLayout.NorthwestSoutheast, NisiOnSupports = false, WaterStart = H2, ThunderStart = D1, IceTank = ST };
            plan.InitialNisi = new[] { -1, -1, -1, -1, 1, 2, 3, 0 };
            plan.Judgment = new[] { 0, 3, 2, 1, 0, 3, 2, 1 };
            plan.Enumeration = new[] { D3, D1 };
            plan.WaterOrder = new[] { new[] { 1, 2, 0 }, new[] { 1, 2, 0 }, new[] { 1, 2, 0 } };
            var run = Simulate(plan);
            var water1 = run.Built[StageWater1];
            // 這一輪的水雷①站位和使用者那次的外掛日誌相同。
            Assert.Equal(V(87.1f, 96.2f), water1.Targets[D4]);
            Assert.Equal(V(100.5f, 99.8f), water1.Targets[H1]);
            var closest = float.MaxValue;
            for (var time = Stages[StageWater1].Start; time < Stages[StageWater1].Deadline + 1; time += 0.02)
                closest = Math.Min(closest, Vector2.Distance(run.PositionAt(H1, time), run.PositionAt(D4, time)));
            Assert.True(closest >= NisiClearance + 0.5f, FormattableString.Invariant($"H1 與 D4 最近 {closest:0.00} 米"));
            foreach (var (early, late) in new[] { (0.45, 0.55), (0.55, 0.45), (0.4, 0.6), (0.6, 0.4) })
                Assert.Empty(Simulate(plan, early, late).Clashes);
        }

        // ── 光子砲前後首領不普攻（繁中服分支，2026-12-19，首領傷害；審查修正：光子砲①之前的停頓照記錄檔，兩隻首領分開）──

        /// <summary>
        /// 光子砲把血量打到 1 之後，首領要過一段時間才恢復普攻：〔記錄檔〕光子砲①（36.76）之後第一下在 43.40～43.47 秒、
        /// 光子砲②（141.67）之後在 151.41～151.48 秒；〔FF Logs〕15 場是 44.01～44.11、151.88～152.03 秒。
        /// 光子砲①之前兩隻首領也早就停手：〔記錄檔〕第 1～5 次巡航驅逐者最後一下在 24.21～24.28 秒、殘暴正義號在 30.27～30.32 秒
        /// 〔FF Logs：15 場 24.15～25.25、29.23～31.31 秒〕；光子砲②讀條（138.32）前兩隻都還在打（138.39～138.41）。
        /// 勾選首領傷害時這段時間不普攻（否則坦克在 1 血時會被普攻直接打死，光子砲前也會多吃幾下）。
        /// 普攻的節拍（+8.05 起每 3.04 秒）上：光子砲①之前最後一下不晚於紀錄的最後一下、也不早超過一拍；光子砲之後第一下不早於恢復的時間、也不晚超過一拍。
        /// </summary>
        [Fact]
        public void Auto_attacks_pause_around_photon_like_the_log()
        {
            Assert.Equal(PhotonCast.Length, PhotonAutoResume.Length);
            Assert.InRange(CruiseLastAutoBeforePhoton, 24.2, 24.3);
            Assert.InRange(BruteLastAutoBeforePhoton, 30.2, 30.4);
            Assert.InRange(PhotonAutoResume[0], 43.3, 44.2);
            Assert.InRange(PhotonAutoResume[1], 151.3, 152.1);
            var ticks = Enumerable.Range(0, 60).Select(n => FirstAutoAttack + n * AutoAttackInterval).ToArray();
            foreach (var cruise in new[] { true, false })
            {
                var last = cruise ? CruiseLastAutoBeforePhoton : BruteLastAutoBeforePhoton;
                Assert.True(last < PhotonCast[0]);
                Assert.False(PhotonPausesAutoAttack(last, cruise));
                Assert.True(PhotonPausesAutoAttack(last + 0.01, cruise));
                Assert.False(PhotonPausesAutoAttack(PhotonCast[1] - 0.01, cruise));
                for (var k = 0; k < PhotonCast.Length; k++)
                {
                    Assert.True(PhotonPausesAutoAttack(PhotonCast[k], cruise));
                    Assert.True(PhotonPausesAutoAttack(PhotonHit[k] + 0.01, cruise));
                    Assert.True(PhotonPausesAutoAttack(PhotonAutoResume[k] - 0.01, cruise));
                    Assert.False(PhotonPausesAutoAttack(PhotonAutoResume[k], cruise));
                    Assert.True(PhotonAutoResume[k] > PhotonHit[k] + 6);
                }
                Assert.False(PhotonPausesAutoAttack(FirstAutoAttack, cruise));
                Assert.False(PhotonPausesAutoAttack(100, cruise));
                var lastTick = ticks.Last(at => at < PhotonCast[0] && !PhotonPausesAutoAttack(at, cruise));
                Assert.InRange(lastTick, last - AutoAttackInterval, last);
                for (var k = 0; k < PhotonHit.Length; k++)
                {
                    var first = ticks.First(at => at > PhotonHit[k] && !PhotonPausesAutoAttack(at, cruise));
                    Assert.InRange(first, PhotonAutoResume[k], PhotonAutoResume[k] + AutoAttackInterval);
                }
            }
            // 節拍上被停掉的：巡航驅逐者 26.29、29.33、32.37 三下，殘暴正義號 32.37 一下（光子砲讀條 33.41 之前）。
            Assert.Equal(3, ticks.Count(at => at < PhotonCast[0] && PhotonPausesAutoAttack(at, true)));
            Assert.Equal(1, ticks.Count(at => at < PhotonCast[0] && PhotonPausesAutoAttack(at, false)));
        }

        [Fact]
        public void Boss_positions_follow_the_moves()
        {
            Assert.Equal(BruteJusticeStart, BossPositionAt(BruteJusticeMoves, BruteJusticeStart, 0));
            Assert.Equal(V(90.87f, 92.03f), BossPositionAt(BruteJusticeMoves, BruteJusticeStart, 50));
            Assert.Equal(V(96.21f, 113.15f), BossPositionAt(CruiseChaserMoves, CruiseChaserStart, 100));
            Assert.Equal(V(87.30f, 105.97f), BossPositionAt(CruiseChaserMoves, CruiseChaserStart, 120));
        }
    }
}
