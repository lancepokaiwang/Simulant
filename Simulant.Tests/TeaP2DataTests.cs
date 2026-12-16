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
    /// 絕亞 P2 的規則與模擬隊員的站位（繁中服分支新增，2026-12-16）。
    /// 〔記錄檔〕的座標與結果取自使用者 2026-12-15 繁中服 ACT 記錄檔（第 3、4、6 次）；隊員只用職能稱呼。
    /// </summary>
    public class TeaP2DataTests
    {
        private static Vector2 V(float x, float y) => new Vector2(x, y);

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

        [Fact]
        public void Router_keeps_clear_of_obstacles()
        {
            var obstacles = new[] { V(100, 100), V(103, 100) };
            var route = Route(V(90, 100), V(110, 100), obstacles, RouteClearance);
            Assert.NotNull(route);
            var path = new List<Vector2> { V(90, 100) };
            path.AddRange(route);
            path.Add(V(110, 100));
            Assert.All(obstacles, o => Assert.True(PathDistance(path, o) >= RouteClearance - 1e-3f));
            Assert.Empty(Route(V(90, 90), V(110, 90), obstacles, RouteClearance));
        }

        // ── 整套走位（隨機的各種組合）──

        private sealed class Run
        {
            internal TeaP2Plan Plan;
            internal TeaP2Context Context;
            internal readonly Dictionary<int, Vector2[]> After = new Dictionary<int, Vector2[]>();
            internal readonly List<string> Problems = new List<string>();
            internal Vector2[] Start;
            /// <summary>每一次走位：誰、什麼時候出發、預定到位的時間、路線（起點、途經點、終點）。</summary>
            internal readonly List<(int Slot, double Depart, double Arrive, List<Vector2> Path)> Moves
                = new List<(int Slot, double Depart, double Arrive, List<Vector2> Path)>();

            /// <summary>
            /// 某人在某個時間的位置：出發後沿路線以跑速 6 米／秒前進，來不及到位時以衝刺 7.8 米／秒
            /// （同 SimActorBehaviorController 的 RunSpeed 與 TrySprint）。
            /// </summary>
            internal Vector2 PositionAt(int slot, double time)
            {
                var position = Start[slot];
                foreach (var move in Moves.Where(m => m.Slot == slot && m.Depart <= time).OrderBy(m => m.Depart))
                {
                    var length = Length(move.Path);
                    var speed = length / 6 > move.Arrive - move.Depart ? 7.8 : 6.0;
                    position = Along(move.Path, (float)((time - move.Depart) * speed));
                }
                return position;
            }

            private static float Length(IReadOnlyList<Vector2> path)
            {
                var total = 0f;
                for (var i = 1; i < path.Count; i++)
                    total += Vector2.Distance(path[i - 1], path[i]);
                return total;
            }

            private static Vector2 Along(IReadOnlyList<Vector2> path, float distance)
            {
                for (var i = 1; i < path.Count; i++)
                {
                    var leg = Vector2.Distance(path[i - 1], path[i]);
                    if (distance <= leg)
                        return leg <= 0 ? path[i] : Vector2.Lerp(path[i - 1], path[i], distance / leg);
                    distance -= leg;
                }
                return path[path.Count - 1];
            }
        }

        /// <summary>這個人在這一段什麼時候出發。</summary>
        private static double Depart(TeaP2Stage stage, int slot) => stage.DepartOf(slot);

        /// <summary>坦補與 DPS 之中只有一組身上有非判決的時段（開始時間）〔記錄檔〕推得。</summary>
        private static bool Risky(double time)
            => time >= NisiGiven && time < 47.6 || time >= 51.3 && time < 98.6 || time >= 101.0 && time < 124.6;

        private const float Separation = 2.3f;

        private static Run Simulate(TeaP2Plan plan)
        {
            var run = new Run { Plan = plan, Context = new TeaP2Context(plan) };
            var context = run.Context;
            context.LiquidRage1 = context.Prison = context.Rounds[0].Spots[context.Rounds[0].Water[0]];
            context.LiquidRage2 = context.Rounds[1].Spots[context.Rounds[1].Water[0]];
            var positions = Enumerable.Range(0, 8).Select(slot => RingSpot(slot, OpeningRadius)).ToArray();
            run.Start = (Vector2[])positions.Clone();
            context.Position = slot => positions[slot];
            var lastPath = new Dictionary<int, List<Vector2>>();
            var lastEnd = new double[8];
            for (var id = 0; id < Stages.Length; id++)
            {
                if (id == StagePass3 || id == StageWater3Dps)
                    context.Holding = HoldingAfterPass2(plan, context.NorthOther, context.SouthOther)
                        .Select((letter, slot) => InStartingGroup(plan, slot) ? letter : -1).ToArray();
                if (id == StageFlamethrower)
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, Stages[id].Start);
                var stage = BuildStage(id, context);
                var paths = stage.Targets.Keys.ToDictionary(slot => slot, slot => stage.Path(slot, positions[slot]));
                if (stage.Routed)
                    foreach (var slot in stage.Targets.Keys)
                        if (stage.Waypoints[slot].Count > 4)
                            run.Problems.Add($"{stage.Name}：{slot} 繞路太多");
                if (Risky(stage.Start))
                {
                    for (var a = 0; a < 4; a++)
                        for (var b = 4; b < 8; b++)
                        {
                            if (!paths.ContainsKey(a) && !paths.ContainsKey(b) || stage.IsExempt(a, b))
                                continue;
                            IReadOnlyList<Vector2> PathOf(int slot)
                                => paths.TryGetValue(slot, out var path) ? path
                                    : lastEnd[slot] > stage.Start && lastPath.ContainsKey(slot) ? lastPath[slot]
                                    : (IReadOnlyList<Vector2>)new[] { positions[slot] };
                            var distance = PathDistance(PathOf(a), PathOf(b));
                            if (distance < Separation)
                                run.Problems.Add($"{stage.Name}：{a} 與 {b} 相距 {distance:0.00}");
                        }
                }
                foreach (var pair in paths)
                {
                    run.Moves.Add((pair.Key, Depart(stage, pair.Key), stage.Arrive, pair.Value));
                    lastPath[pair.Key] = pair.Value;
                    lastEnd[pair.Key] = stage.Arrive;
                    positions[pair.Key] = stage.Targets[pair.Key];
                }
                run.After[id] = (Vector2[])positions.Clone();
            }
            return run;
        }

        private static IEnumerable<TeaP2Plan> Plans(int seed, int count)
        {
            var random = new Random(seed);
            for (var i = 0; i < count; i++)
                yield return CreatePlan(random);
        }

        [Fact]
        public void Nisi_holders_and_empty_players_never_touch_by_accident()
        {
            var problems = Plans(11, 400).SelectMany(plan => Simulate(plan).Problems).Distinct().Take(30).ToArray();
            Assert.True(problems.Length == 0, string.Join("\n", problems));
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
