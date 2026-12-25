using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using static Simulant.Content.U5a.Data.TeaP3Data;

namespace Simulant.Tests
{
    /// <summary>絕 亞歷山大殲滅戰 P3 的分配、站位與範圍規則（繁中服分支新增）：檢查規則能重現記錄檔第 6 次（及第 3 次）的結果。</summary>
    public class TeaP3DataTests
    {
        [Fact]
        public void Surviving_justice_continues_after_record_until_judgment()
        {
            Assert.True(CanContinueWaves(9));
            Assert.True(CrashingWaveAt(10) > 244.61);
            Assert.True(CanContinueWaves(10));
            Assert.True(CrashingWaveScale(10) > CrashingWaveScale(8));
            Assert.True(CanContinueWaves(24));
            Assert.False(CanContinueWaves(25));
            Assert.Equal(289.97, DivineJudgmentCastEnd);
        }

        private static readonly Vector2 Center = new Vector2(100, 100);
        private static Vector2 Rel(float x, float y) => new Vector2(x, y) - Center;
        private static Vector2 Offset(double heading, float distance)
            => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * distance;

        // ── 時間停止 ──

        [Fact]
        public void Temporal_verdicts_give_each_kind_to_one_tank_healer_and_one_dps()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var verdicts = TemporalVerdicts(new Random(seed));
                foreach (var kind in new[] { Verdict.Restraining, Verdict.HouseArrest, Verdict.Aggravated, Verdict.None })
                {
                    Assert.Equal(1, Enumerable.Range(0, 4).Count(slot => verdicts[slot] == kind));
                    Assert.Equal(1, Enumerable.Range(4, 4).Count(slot => verdicts[slot] == kind));
                }
            }
        }

        [Fact]
        public void Temporal_spots_reproduce_the_log_and_satisfy_the_tethers()
        {
            // 〔記錄檔〕第 6 次（CC 在東）：禁止接近 MT (81.29,100.10)、D2 (115.95,100.02)；強制接近 H1 (106.13,99.14)、D1 (106.34,102.01)；
            // 無判決 H2 (93.89,98.68)、D4 (94.07,101.98)；加重罪 ST (81.04,99.29)、D3 (81.83,99.90)。
            Assert.True(Vector2.Distance(TemporalCruiseChaser(true), Rel(106f, 100f)) < 0.1f);
            Assert.True(Vector2.Distance(TemporalBruteJustice(true), Rel(93.98f, 99.99f)) < 0.1f);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.Restraining, true, true), Rel(81.29f, 100.10f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.Restraining, false, true), Rel(115.95f, 100.02f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.HouseArrest, true, true), Rel(106.13f, 99.14f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.HouseArrest, false, true), Rel(106.34f, 102.01f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.None, true, true), Rel(93.89f, 98.68f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.None, false, true), Rel(94.07f, 101.98f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.Aggravated, true, true), Rel(81.04f, 99.29f)) < 1);
            Assert.True(Vector2.Distance(TemporalSpot(Verdict.Aggravated, false, true), Rel(81.83f, 99.90f)) < 1);

            foreach (var east in new[] { true, false })
            {
                Assert.True(TetherSatisfied(Verdict.Restraining,
                    Vector2.Distance(TemporalSpot(Verdict.Restraining, true, east), TemporalSpot(Verdict.Restraining, false, east))));
                Assert.True(TetherSatisfied(Verdict.HouseArrest,
                    Vector2.Distance(TemporalSpot(Verdict.HouseArrest, true, east), TemporalSpot(Verdict.HouseArrest, false, east))));
            }
            Assert.False(TetherSatisfied(Verdict.HouseArrest, 5.34f));
            Assert.True(TetherSatisfied(Verdict.HouseArrest, 4.93f));
            Assert.False(TetherSatisfied(Verdict.Restraining, 25.45f));
            Assert.True(TetherSatisfied(Verdict.Restraining, 31.25f));
        }

        [Fact]
        public void Temporal_inner_pairs_stay_in_place_and_outer_players_follow_the_bosses()
        {
            Assert.Equal(new Vector2(-6, 0), TemporalCruiseChaser(false));
            Assert.Equal(new Vector2(6, 0), TemporalBruteJustice(false));
            foreach (var tankHealer in new[] { true, false })
            {
                foreach (var verdict in new[] { Verdict.None, Verdict.HouseArrest })
                    Assert.Equal(TemporalSpot(verdict, tankHealer, true), TemporalSpot(verdict, tankHealer, false));
                foreach (var verdict in new[] { Verdict.Restraining, Verdict.Aggravated })
                {
                    var east = TemporalSpot(verdict, tankHealer, true);
                    Assert.Equal(new Vector2(-east.X, east.Y), TemporalSpot(verdict, tankHealer, false));
                }
            }
        }

        [Fact]
        public void Temporal_baits_hit_only_the_pair_on_each_boss_and_the_restraining_dps()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var verdicts = TemporalVerdicts(new Random(seed));
                foreach (var east in new[] { true, false })
                {
                    var cc = TemporalCruiseChaser(east);
                    var bj = TemporalBruteJustice(east);
                    var positions = Enumerable.Range(0, 8).Select(slot => (Vector2?)TemporalSpot(verdicts[slot], IsTankHealer(slot), east)).ToArray();

                    var blades = Enumerable.Range(0, 3).Select(rank => NearestEligible(positions, cc, null, rank)).ToArray();
                    var swordPair = east ? Verdict.HouseArrest : Verdict.None;
                    Assert.Equal(swordPair, verdicts[blades[0]]);
                    Assert.Equal(swordPair, verdicts[blades[1]]);
                    Assert.True(IsTankHealer(blades[0]));
                    Assert.True(IsDps(blades[1]));
                    Assert.Equal(Verdict.Restraining, verdicts[blades[2]]);
                    Assert.True(IsDps(blades[2]));
                    for (var i = 0; i < 3; i++)
                    {
                        var target = blades[i];
                        var heading = HeadingTo(cc, positions[target].Value);
                        var hit = Enumerable.Range(0, 8).Where(slot => AlphaSwordArea.Contains(positions[slot].Value, cc, heading));
                        Assert.Equal(new[] { target }, hit);
                    }
                    var firePair = east ? Verdict.None : Verdict.HouseArrest;
                    var burned = new List<int>();
                    for (var i = 0; i < 2; i++)
                    {
                        var target = NearestEligible(positions, bj, burned.Contains);
                        Assert.Equal(firePair, verdicts[target]);
                        Assert.Equal(i == 0, IsTankHealer(target));
                        var heading = HeadingTo(bj, positions[target].Value);
                        var hit = Enumerable.Range(0, 8).Where(slot => FlamethrowerArea.Contains(positions[slot].Value, bj, heading));
                        Assert.Equal(new[] { target }, hit);
                        burned.Add(target);
                    }
                }
            }
        }

        [Fact]
        public void Frozen_statuses_count_from_the_end_of_the_stop()
        {
            // 〔記錄檔〕+11.02 重罰神判：472 4 秒 → +22.12 消失、2B7 11 秒 → +29.1；+15.16 CC 第三刀 5 秒 → +23.10。
            Assert.Equal(22.10, 11.02 + FrozenSeconds(4, 11.02), 2);
            Assert.Equal(29.10, 11.02 + FrozenSeconds(11, 11.02), 2);
            Assert.Equal(23.10, 15.16 + FrozenSeconds(5, 15.16), 2);
            Assert.Equal(10, FrozenSeconds(10, 29.45), 3);
        }

        // ── 易傷致死的例外 ──

        [Fact]
        public void Lethality_follows_the_log_evidence()
        {
            // CC 的刀與衝擊：只有 472 存活（第 6 次），帶 2B7 或 1BC 死亡（第 3 次）。
            Assert.False(IsLethal(HitKind.CruiseChaser, true, false, false));
            Assert.True(IsLethal(HitKind.CruiseChaser, true, true, false));
            Assert.True(IsLethal(HitKind.CruiseChaser, true, false, true));
            // 罪惡感：只有 2B7 存活（第 6 次），帶 472 死亡（第 3 次）。
            Assert.False(IsLethal(HitKind.Confession, false, true, false));
            Assert.True(IsLethal(HitKind.Confession, true, true, false));
            // 超級跳躍：只有 2B7 存活（兩次）。
            Assert.False(IsLethal(HitKind.SuperJump, false, true, false));
            // 其他機制照規則 2：任何易傷都致死。
            Assert.True(IsLethal(HitKind.Default, true, false, false));
            Assert.True(IsLethal(HitKind.Default, false, true, false));
            Assert.False(IsLethal(HitKind.Default, false, false, false));
            Assert.True(IsLethal(HitKind.Flamethrower, false, false, false, fireVulnerable: true));
        }

        // ── 時空潛行 ──

        [Fact]
        public void Sphere_destinations_reproduce_both_runs()
        {
            // 第 6 次（AP 北）：(79.37,93.62)→東北 (111.98,87.25)、(80.90,89.92)→東 (117.56,99.69)、
            // (119.10,110.08)→西北 (87.78,87.32)、(120.63,106.38)→西 (82.00,99.86)。
            AssertSphere(true, Rel(79.37f, 93.62f), Rel(111.98f, 87.25f));
            AssertSphere(true, Rel(80.90f, 89.92f), Rel(117.56f, 99.69f));
            AssertSphere(true, Rel(119.10f, 110.08f), Rel(87.78f, 87.32f));
            AssertSphere(true, Rel(120.63f, 106.38f), Rel(82.00f, 99.86f));
            // 第 3 次（AP 南）：(79.37,106.38)→東南 (112.72,112.85)、(80.90,110.08)→東 (117.54,100.19)、
            // (119.10,89.92)→西南 (87.38,112.76)、(120.63,93.62)→西 (82.67,100.00)。
            AssertSphere(false, Rel(79.37f, 106.38f), Rel(112.72f, 112.85f));
            AssertSphere(false, Rel(80.90f, 110.08f), Rel(117.54f, 100.19f));
            AssertSphere(false, Rel(119.10f, 89.92f), Rel(87.38f, 112.76f));
            AssertSphere(false, Rel(120.63f, 93.62f), Rel(82.67f, 100.00f));
        }

        private static void AssertSphere(bool alexanderNorth, Vector2 sphere, Vector2 explosion)
        {
            var spheres = Plasmaspheres(alexanderNorth);
            var index = Array.FindIndex(spheres, s => Vector2.Distance(s, sphere) < 0.05f);
            Assert.True(index >= 0, $"找不到球 {sphere}");
            Assert.True(Vector2.Distance(SphereDestination(index, alexanderNorth), explosion) < 1.5f,
                $"球 {index} 的爆炸點 {SphereDestination(index, alexanderNorth)} 和記錄 {explosion} 差太多");
        }

        [Fact]
        public void Sphere_explosions_and_crystal_drops_do_not_overlap()
        {
            foreach (var north in new[] { true, false })
            {
                var spots = Enumerable.Range(0, 4).Select(i => SphereDestination(i, north)).ToArray();
                for (var i = 0; i < 4; i++)
                    for (var j = i + 1; j < 4; j++)
                        Assert.True(Vector2.Distance(spots[i], spots[j]) > 12);
                var crystals = Enumerable.Range(0, 4).Select(i => CrystalSpot(i, north)).ToArray();
                for (var i = 0; i < 4; i++)
                {
                    Assert.True(crystals[i].Length() < 19.5f);
                    for (var j = i + 1; j < 4; j++)
                        Assert.True(Vector2.Distance(crystals[i], crystals[j]) > 5);
                    foreach (var spot in spots)
                        Assert.True(Vector2.Distance(crystals[i], spot) > 6);
                }
            }
            // 〔記錄檔〕第 6 次（夏諾雅在南）結晶落點 (94.93,107.74)、(105.29,107.73)、(94.95,118.11)、(105.45,117.93)。
            Assert.True(Vector2.Distance(CrystalSpot(0, true), Rel(94.93f, 107.74f)) < 0.6f);
            Assert.True(Vector2.Distance(CrystalSpot(1, true), Rel(105.29f, 107.73f)) < 0.6f);
            Assert.True(Vector2.Distance(CrystalSpot(2, true), Rel(94.95f, 118.11f)) < 0.6f);
            Assert.True(Vector2.Distance(CrystalSpot(3, true), Rel(105.45f, 117.93f)) < 0.6f);
        }

        [Theory]
        [InlineData(260)]
        [InlineData(281.53)]
        [InlineData(289.969)]
        [InlineData(DivineJudgmentCastEnd)]
        public void Zero_starts_the_whole_judgment_sequence_once(double zero)
        {
            var finale = new JudgmentFinale();
            Assert.False(finale.TryResolve(zero - 0.01, true, false));
            Assert.True(finale.TryResolve(zero, true, true));
            Assert.False(finale.Enraged);
            Assert.Equal(zero + 15.46, finale.Impact, 5);
            Assert.Equal(zero + 21.52, finale.End, 5);
            Assert.False(finale.TryResolve(DivineJudgmentCastEnd, true, false));
            Assert.False(finale.Enraged);
        }

        [Fact]
        public void Surviving_the_cast_wipes_and_cannot_start_the_transition()
        {
            var finale = new JudgmentFinale();
            Assert.False(finale.TryResolve(281.53, true, false));
            Assert.False(finale.TryResolve(289.96, false, true));
            Assert.True(finale.TryResolve(DivineJudgmentCastEnd, true, false));
            Assert.True(finale.Enraged);
            Assert.False(finale.TryResolve(290, true, true));
        }

        [Fact]
        public void Crystal_assignment_preserves_the_shuffled_order_for_every_party()
        {
            var seen = new HashSet<string>();
            for (var a = 0; a < 8; a++)
            for (var b = 0; b < 8; b++)
            for (var c = 0; c < 8; c++)
            for (var d = 0; d < 8; d++)
            {
                var slots = new[] { a, b, c, d };
                if (slots.Distinct().Count() != 4) continue;
                var cells = AssignCrystals(slots);
                for (var slot = 0; slot < 8; slot++)
                    Assert.Equal(Array.IndexOf(slots, slot), cells[slot]);
                seen.Add(string.Join(",", cells));
            }
            Assert.Equal(70 * 24, seen.Count);
        }

        [Fact]
        public void Flamethrowers_hit_mt_then_st_then_the_group()
        {
            foreach (var north in new[] { true, false })
            {
                var positions = new Vector2?[8];
                var others = 0;
                for (var slot = 0; slot < 8; slot++)
                    positions[slot] = FlamethrowerSpot(slot, north, slot < 2 ? 0 : others++);
                var burned = new HashSet<int>();
                var expected = new[] { new[] { 0 }, new[] { 1 }, new[] { 2, 3, 4, 5, 6, 7 } };
                for (var i = 0; i < 3; i++)
                {
                    var target = NearestEligible(positions, InceptionBruteJustice, burned.Contains);
                    var heading = HeadingTo(InceptionBruteJustice, positions[target].Value);
                    var hit = Enumerable.Range(0, 8).Where(slot => FlamethrowerArea.Contains(positions[slot].Value, InceptionBruteJustice, heading)).ToArray();
                    Assert.Equal(expected[i], hit);
                    // 被打到的人都還沒有火屬性耐性降低。
                    Assert.DoesNotContain(hit, burned.Contains);
                    foreach (var slot in hit)
                        burned.Add(slot);
                }
            }
        }

        [Fact]
        public void Inception_verdicts_match_both_runs()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var verdicts = InceptionVerdicts(new Random(seed));
                Assert.Equal(Verdict.None, verdicts[0]);
                Assert.Equal(Verdict.Restraining, verdicts[1]);
                Assert.Equal(Verdict.None, verdicts[2]);
                Assert.Equal(Verdict.None, verdicts[3]);
                var dps = Enumerable.Range(4, 4).Select(slot => verdicts[slot]).ToArray();
                Assert.Equal(1, dps.Count(v => v == Verdict.Restraining));
                Assert.Equal(1, dps.Count(v => v == Verdict.Shared));
                Assert.Equal(2, dps.Count(v => v == Verdict.Aggravated));
            }
        }

        [Fact]
        public void Inception_pockets_reproduce_the_log_and_avoid_the_sacrament()
        {
            // 第 6 次：AP 北、西北出現，集團罪組 (90.4,115.7)、其他 (108.6,84)。第 3 次：AP 南、東北出現，(94.6,82.5)、(100.3,116.5)。
            Assert.True(Vector2.Distance(InceptionPocket(false, true), Rel(90.4f, 115.7f)) < 2);
            Assert.True(Vector2.Distance(InceptionPocket(false, false), Rel(108.6f, 84f)) < 3.5f);
            Assert.True(Vector2.Distance(InceptionPocket(true, true), Rel(94.6f, 82.5f)) < 2);
            Assert.True(Vector2.Distance(InceptionPocket(true, false), Rel(100.3f, 116.5f)) < 8.5f);
            Assert.Equal(1.18, InceptionAppearHeading(false), 2);
            Assert.Equal(-1.18, InceptionAppearHeading(true), 2);

            foreach (var east in new[] { true, false })
            {
                var origin = InceptionAppearPoint(east);
                var heading = InceptionAppearHeading(east);
                var shared = InceptionPocket(east, true);
                var other = InceptionPocket(east, false);
                Assert.False(SacramentArea.Contains(shared, origin, heading));
                Assert.False(SacramentArea.Contains(other, origin, heading));
                Assert.True(TetherSatisfied(Verdict.Restraining, Vector2.Distance(shared, other)));
                Assert.True(shared.Length() <= 18.3f && other.Length() <= 18.3f);
                // 從中心看向真心消失點，東北時左側在北半，西北時左側在南半。
                Assert.True(shared.Y * (east ? -1 : 1) > 15);
                Assert.True(other.Y * (east ? 1 : -1) > 15);
            }
        }

        [Fact]
        public void Inception_restraining_tank_can_be_either_tank()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var original = InceptionVerdicts(new Random(seed));
                foreach (var tank in new[] { 0, 1 })
                {
                    var verdicts = WithRestrainingTank(original, tank);
                    Assert.Equal(tank, RestrainingTank(verdicts));
                    Assert.Equal(Verdict.None, verdicts[1 - tank]);
                    Assert.Equal(2, verdicts.Count(v => v == Verdict.Restraining));
                    Assert.Equal(original.Skip(2), verdicts.Skip(2));
                }
                Assert.Equal(Verdict.Restraining, original[1]);
            }
        }

        [Fact]
        public void Inception_blades_and_super_jump_hit_only_the_planned_players()
        {
            // 繁中服分支（2026-12-19）：使用者決定。不管哪名坦克拿禁止接近，超級跳躍都由 ST 引導；吃第三刀的是禁止接近的 DPS。
            // 繁中服分支（2026-12-19，審查修正）：原本只測一種判決排列（禁止接近的 DPS 固定是 D1），改成逐一檢查 20 個種子 × 兩名坦克。
            for (var seed = 0; seed < 20; seed++)
                foreach (var tank in new[] { 0, 1 })
                {
                    var context = $"種子 {seed}、禁止接近的坦克 {tank}";
                    var verdicts = WithRestrainingTank(InceptionVerdicts(new Random(seed)), tank);
                    Assert.Equal(tank, RestrainingTank(verdicts));
                    var restrainingDps = Enumerable.Range(4, 4).Single(slot => verdicts[slot] == Verdict.Restraining);
                    // 東邊 7 米那一排：ST、H1、H2、禁止接近的 DPS 以外的 4 人（MT、集團罪、兩名加重罪），依小隊位置排列（這裡獨立算一次）。
                    var expectedOthers = Enumerable.Range(0, 8)
                        .Where(slot => slot != 1 && slot != 2 && slot != 3 && slot != restrainingDps)
                        .ToArray();
                    var others = InceptionBladeOthers(verdicts);
                    Assert.True(expectedOthers.SequenceEqual(others), $"{context}：東邊那一排是 {string.Join(",", others)}");
                    Assert.Equal(4, others.Count);
                    Assert.Contains(0, others);
                    var positions = Enumerable.Range(0, 8)
                        .Select(slot => (Vector2?)InceptionBladeSpot(slot, verdicts[slot], Math.Max(0, others.IndexOf(slot))))
                        .ToArray();
                    for (var a = 0; a < 8; a++)
                        for (var b = a + 1; b < 8; b++)
                            Assert.True(Vector2.Distance(positions[a].Value, positions[b].Value) > 1, $"{context}：{a} 與 {b} 站在同一點");

                    // 三刀只打 H1、H2 與禁止接近的 DPS，每刀只打到目標一人。
                    var blades = Enumerable.Range(0, 3).Select(rank => NearestEligible(positions, Vector2.Zero, null, rank)).ToArray();
                    Assert.True(new[] { 2, 3, restrainingDps }.OrderBy(s => s).SequenceEqual(blades.OrderBy(s => s)),
                        $"{context}：三刀打到 {string.Join(",", blades)}");
                    foreach (var target in blades)
                    {
                        var heading = HeadingTo(Vector2.Zero, positions[target].Value);
                        var hit = Enumerable.Range(0, 8).Where(slot => AlphaSwordArea.Contains(positions[slot].Value, Vector2.Zero, heading)).ToArray();
                        Assert.True(hit.SequenceEqual(new[] { target }), $"{context}：打 {target} 的刀打到 {string.Join(",", hit)}");
                        // MT（拿禁止接近時也一樣）帶著連帶神判的物理受傷加重，不能在任何一刀的範圍裡。
                        Assert.DoesNotContain(0, hit);
                    }
                    // 超級跳躍只跳 ST。
                    var jumped = Farthest(positions, InceptionBruteJustice);
                    Assert.Equal(InceptionSuperJumpTank, jumped);
                    Assert.Equal(1, jumped);
                    Assert.Equal(new[] { 1 }, Enumerable.Range(0, 8).Where(slot => SuperJumpArea.Contains(positions[slot].Value, positions[jumped].Value, 0)));
                }
        }

        // ── 次元斷絕 ──

        [Fact]
        public void Wormhole_numbers_are_a_permutation()
        {
            var numbers = WormholeNumbers(new Random(3));
            Assert.Equal(Enumerable.Range(1, 8), numbers.OrderBy(n => n));
        }

        [Fact]
        public void Confession_soak_order_matches_the_log()
        {
            Assert.Equal(5, ConfessionSoaker(0, true));
            Assert.Equal(6, ConfessionSoaker(0, false));
            Assert.Equal(7, ConfessionSoaker(1, true));
            Assert.Equal(8, ConfessionSoaker(1, false));
            Assert.Equal(1, ConfessionSoaker(2, true));
            Assert.Equal(2, ConfessionSoaker(2, false));
            // 〔記錄檔〕第 6 次西池 (88.91,104.59)、東池 (111.09,95.41)。
            Assert.True(Vector2.Distance(ConfessionPool(true, true), Rel(88.91f, 104.59f)) < 0.05f);
            Assert.True(Vector2.Distance(ConfessionPool(false, true), Rel(111.09f, 95.41f)) < 0.05f);
        }

        [Fact]
        public void Cruise_chaser_teleports_two_metres_inside_the_target()
        {
            // 〔記錄檔〕第 6 次 1 號 D2 在 (86.6,86.6)，CC 出現在 (88.15,87.85)。
            Assert.True(Vector2.Distance(CruiseChaserSpot(Rel(86.6f, 86.6f)), Rel(88.15f, 87.85f)) < 0.5f);
        }

        [Theory]
        [InlineData(true, false, 0.0)]
        [InlineData(true, true, 0.0)]
        [InlineData(false, false, 0.0)]
        [InlineData(false, true, 0.0)]
        [InlineData(true, false, 0.25)]
        [InlineData(true, true, 0.25)]
        [InlineData(false, false, 0.25)]
        [InlineData(false, true, 0.25)]
        [InlineData(true, false, 0.5)]
        [InlineData(true, true, 0.5)]
        [InlineData(false, false, 0.5)]
        [InlineData(false, true, 0.5)]
        [InlineData(true, false, 0.75)]
        [InlineData(true, true, 0.75)]
        [InlineData(false, false, 0.75)]
        [InlineData(false, true, 0.75)]
        [InlineData(true, false, 1.0)]
        [InlineData(true, true, 1.0)]
        [InlineData(false, false, 1.0)]
        [InlineData(false, true, 1.0)]
        [InlineData(true, false, 1.25)]
        [InlineData(true, true, 1.25)]
        [InlineData(false, false, 1.25)]
        [InlineData(false, true, 1.25)]
        [InlineData(true, false, 1.5)]
        [InlineData(true, true, 1.5)]
        [InlineData(false, false, 1.5)]
        [InlineData(false, true, 1.5)]
        public void Wormhole_plan_is_hit_only_by_the_intended_mechanics(bool westPoolSouth, bool bruteJusticeEast, double lag)
        {
            // 繁中服分支（2026-12-19，使用者回報全程裡 D4 在次元斷絕暴斃）：模擬隊員出發比計畫晚約 0.4～0.5 秒（日誌與重播），
            // 判定又用約 0.57 秒前的位置（P1 量到的判定延遲），所以判定時的位置約是計畫 1 秒前的位置。lag 0～1.5 秒都要只打到該打的人。
            var plans = Enumerable.Range(1, 8).ToDictionary(n => n, n => WormholePlan(n, westPoolSouth, bruteJusticeEast));
            // 繁中服分支（2026-12-25）：BJ 在東北時由 3 號被跳、2 號引導末世宣言。
            var jumper = WormholeJumpNumber(bruteJusticeEast);
            var baiter = WormholeRayNumber(bruteJusticeEast);
            var bruteJustice = WormholeBruteJustice(bruteJusticeEast);
            float SpotRadius(int number) => WormholeSpotRadius(number, bruteJusticeEast);
            Vector2 At(int number, double time) => PlannedPosition(plans[number], time - lag, Vector2.Zero);
            IEnumerable<int> Numbers() => Enumerable.Range(1, 8);

            // 走位來得及：每一段都在下一段出發前到達（中心分攤前至少 1 秒）。
            foreach (var number in Numbers())
            {
                var plan = plans[number];
                for (var i = 1; i < plan.Count; i++)
                {
                    var from = PlannedPosition(plan, plan[i].At, Vector2.Zero);
                    var arrive = plan[i].At + Vector2.Distance(from, plan[i].Spot) / RunSpeed;
                    var deadline = i + 1 < plan.Count ? plan[i + 1].At : 177.2;
                    Assert.True(arrive <= deadline + 1e-6, $"{number} 號第 {i} 段 {arrive:0.00} 秒才到，來不及（{deadline}）");
                }
                // 第一段（看到編號後）在雷射戰輪前到。
                Assert.True(Vector2.Distance(PlannedPosition(plan, 157.0 - lag, Vector2.Zero), plan[0].Spot) < 0.01f, $"{number} 號在 +157 還沒到等待位置");
            }

            // 雷射戰輪（+157.75）：沒有人。
            foreach (var (position, heading) in SteamChakrams)
                Assert.False(Numbers().Any(n => LaserArea.Contains(At(n, 157.75), position, heading)), "雷射戰輪打到人");

            // 超級跳躍（+159.13）：跳離 BJ（西北）最遠的 4 號，落點只打到 4 號。
            // 繁中服分支（2026-12-19）：4 號要比第二遠的人遠 0.3 米以上，扣掉兩人走位目的地的隨機範圍（WormholeSpotRadius）之後仍成立。
            var jumpTime = 159.13;
            var byDistance = Numbers().OrderByDescending(n => Vector2.Distance(At(n, jumpTime), bruteJustice)).ToArray();
            Assert.Equal(jumper, byDistance[0]);
            var jumpMargin = Vector2.Distance(At(jumper, jumpTime), bruteJustice) - Vector2.Distance(At(byDistance[1], jumpTime), bruteJustice);
            Assert.True(jumpMargin - SpotRadius(jumper) - SpotRadius(byDistance[1]) >= 0.3f,
                $"{jumper} 號只比 {byDistance[1]} 號遠 {jumpMargin:0.00} 米");
            var landing = At(jumper, jumpTime);
            Assert.True(Vector2.Distance(landing, WormholeJumpBait(bruteJusticeEast)) < 0.01f, $"{jumper} 號不在引導點被跳");
            var jumped = Numbers().Where(n => SuperJumpArea.Contains(At(n, jumpTime), landing, 0)).ToArray();
            Assert.True(new[] { jumper }.SequenceEqual(jumped), $"超級跳躍打到 [{string.Join(",", jumped)}]");

            // 末世宣言五下：繁中服分支（2026-12-19，使用者決定）朝 +161.54 時離落點最遠的人（照計畫是西北角的 1 號），方向固定，沒有人被打到。
            // 落點（扇形頂點）也在範圍內（不再排除落點 1.5 米內）：4 號靠退到 BJ 身後躲開。
            var rayTime = 161.54;
            var byRayDistance = Numbers().OrderByDescending(n => Vector2.Distance(At(n, rayTime), landing)).ToArray();
            Assert.Equal(baiter, byRayDistance[0]);
            var rayMargin = Vector2.Distance(At(baiter, rayTime), landing) - Vector2.Distance(At(byRayDistance[1], rayTime), landing);
            Assert.True(rayMargin - SpotRadius(baiter) - SpotRadius(byRayDistance[1]) >= 0.3f,
                $"{baiter} 號只比 {byRayDistance[1]} 號遠 {rayMargin:0.00} 米");
            var rayHeading = ApocalypticRayHeading(landing, At(baiter, rayTime));
            var rayDirection = new Vector2((float)Math.Sin(rayHeading), (float)Math.Cos(rayHeading));
            foreach (var time in ApocalypticRayTimes)
            {
                var hit = Numbers().Where(n => ApocalypticRayArea.Contains(At(n, time), landing, rayHeading)).ToArray();
                Assert.True(hit.Length == 0, $"末世宣言 {time} 打到 [{string.Join(",", hit)}]");
                Assert.Equal(hit, Numbers().Where(n => ApocalypticRayHits(At(n, time), landing, rayHeading)).ToArray());
            }
            // 前三下（4 號還沒離開，+164.66 才走）時 4 號在落點後方至少 1 米（不靠排除落點）。
            foreach (var time in ApocalypticRayTimes.Take(3))
            {
                var front = Vector2.Dot(At(jumper, time) - landing, rayDirection);
                Assert.True(front <= -1f, $"末世宣言 {time} 時 {jumper} 號在落點前方 {front:0.00} 米");
            }

            // CC：單數號阿爾法之劍、雙數號超級摧毀者衝擊，每一下只打到該編號。
            var cruiseChaser = WormholeCruiseChaser(bruteJusticeEast);
            for (var number = 1; number <= 8; number++)
            {
                var time = CruiseChaserHits[number - 1];
                var target = At(number, time);
                IEnumerable<int> hit;
                if (number % 2 == 1)
                {
                    cruiseChaser = CruiseChaserSpot(At(number, time - CruiseChaserTeleportLead));
                    var heading = HeadingTo(cruiseChaser, target);
                    hit = Numbers().Where(n => AlphaSwordArea.Contains(At(n, time), cruiseChaser, heading));
                }
                else
                {
                    var heading = HeadingTo(cruiseChaser, target);
                    hit = Numbers().Where(n => ShockwaveArea.Contains(At(n, time), cruiseChaser, heading));
                }
                Assert.True(new[] { number }.SequenceEqual(hit), $"{number} 號的 CC 打到 [{string.Join(",", hit)}]");
            }

            // 十字聖禮（+166.00）：至尊亞歷山大在南、面向北，沒有人被打到。
            Assert.False(Numbers().Any(n => SacramentArea.Contains(At(n, 166.00), WormholeAlexander, WormholeAlexanderHeading)), "十字聖禮打到人");

            // 懺悔水池：三輪依序 5、6 → 7、8 → 1、2，單數西池、雙數東池，其他人不在池裡。
            for (var round = 0; round < 3; round++)
            {
                var time = ConfessionTimes[round];
                var area = Simulant.Simulation.Geometry.ActionArea.Circle(ConfessionRadius[round]);
                foreach (var west in new[] { true, false })
                {
                    var pool = ConfessionPool(west, westPoolSouth);
                    var soaked = Numbers().Where(n => area.Contains(At(n, time), pool, 0)).ToArray();
                    Assert.True(new[] { ConfessionSoaker(round, west) }.SequenceEqual(soaked), $"第 {round + 1} 輪{(west ? "西" : "東")}池是 [{string.Join(",", soaked)}]");
                }
            }

            // 淨化射線（+178.18）：全員在中心 5 米內。
            Assert.All(Numbers(), n => Assert.True(At(n, 178.18).Length() < 3));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Apocalyptic_ray_spares_the_party_when_the_baiter_leaves_the_corner_early(bool bruteJusticeEast)
        {
            // 繁中服分支（2026-12-25，使用者回報）：練習者當引導的人，被 CC 打完就沿場邊往南走，+161.54 時在 (−17.9,−4.1)，
            // 扇形往南偏約 9 度，原本掃到對角的隊友。從角落到中線附近的任何位置，隊友都不能被掃到。
            var side = bruteJusticeEast ? 1f : -1f;
            var baiter = WormholeRayNumber(bruteJusticeEast);
            var landing = WormholeJumpBait(bruteJusticeEast);
            foreach (var westPoolSouth in new[] { true, false })
                for (var step = 0; step <= 10; step++)
                {
                    var aim = Vector2.Lerp(new Vector2(13.4f * side, -13.4f), new Vector2(18.1f * side, -2.4f), step / 10f);
                    var heading = ApocalypticRayHeading(landing, aim);
                    foreach (var lag in new[] { 0.0, 0.5, 1.0, 1.5 })
                        foreach (var time in ApocalypticRayTimes)
                            for (var number = 1; number <= 8; number++)
                            {
                                if (number == baiter)
                                    continue;
                                var position = PlannedPosition(WormholePlan(number, westPoolSouth, bruteJusticeEast), time - lag, Vector2.Zero);
                                Assert.False(ApocalypticRayHits(position, landing, heading),
                                    $"西池偏南 {westPoolSouth}、延遲 {lag}、引導者在 {aim}：{time} 打到 {number} 號 {position}");
                            }
                }
        }

        [Fact]
        public void Swap_into_gives_the_wanted_number_and_keeps_a_permutation()
        {
            for (var seed = 0; seed < 5; seed++)
                for (var slot = 0; slot < 8; slot++)
                    for (var number = 1; number <= 8; number++)
                    {
                        var numbers = WormholeNumbers(new Random(seed));
                        SwapInto(numbers, slot, number);
                        Assert.Equal(number, numbers[slot]);
                        Assert.Equal(Enumerable.Range(1, 8), numbers.OrderBy(n => n));
                    }
        }

        [Fact]
        public void Wormhole_bosses_take_opposite_north_corners()
        {
            Assert.Equal(new Vector2(-15.2f, -15.2f), WormholeBruteJustice(false));
            Assert.Equal(new Vector2(15.2f, -15.2f), WormholeCruiseChaser(false));
            Assert.Equal(new Vector2(15.2f, -15.2f), WormholeBruteJustice(true));
            Assert.Equal(new Vector2(-15.2f, -15.2f), WormholeCruiseChaser(true));
        }

        [Fact]
        public void Apocalyptic_ray_hits_the_landing_spot_but_not_behind_the_jump()
        {
            // 繁中服分支（2026-12-19，使用者：「要留退路，不然會被掃到」）：站在落點上會被打到，退到 BJ 身後才安全（原本落點 1.5 米內排除）。
            var landing = new Vector2(11.41f, 11.83f);
            var heading = ApocalypticRayHeading(landing);
            Assert.Equal(-2.36, heading, 1);
            Assert.True(ApocalypticRayHits(landing, landing, heading));
            Assert.True(ApocalypticRayHits(landing + Offset(heading, 0.5f), landing, heading));
            Assert.True(ApocalypticRayHits(Vector2.Zero, landing, heading));
            // 〔記錄檔〕第 6 次 MT 第 2～5 下時在 (113.13,113.23)，在 484C 施法點 (111.42,111.86) 後方 2.18 米，沒被打到。
            Assert.False(ApocalypticRayHits(Rel(113.13f, 113.23f), Rel(111.42f, 111.86f), -2.3644f));
            // 走位計畫的退路：引導點後方約 1.41 米。
            Assert.False(ApocalypticRayHits(WormholeCorner(4, false), WormholeJumpBait(false), ApocalypticRayHeading(WormholeJumpBait(false), WormholeCorner(1, false))));
            // 〔記錄檔〕第 6 次 +161.54 時最遠的 1 號在 (86.56,86.59)：朝他的方向 −2.364，實際 −2.3644（朝中心 −2.3746）。
            Assert.Equal(-2.3644, ApocalypticRayHeading(Rel(111.41f, 111.83f), Rel(86.56f, 86.59f)), 2);
            // 照走位計畫，引導點與 1 號的角落都在對角線上，朝最遠的人和朝中心相同。
            Assert.Equal(ApocalypticRayHeading(WormholeJumpBait(false)), ApocalypticRayHeading(WormholeJumpBait(false), WormholeCorner(1, false)), 4);
            // 〔記錄檔〕第 6 次 H2 在 (86.78,113.24)，和施法方向差 48.4°，沒被打到。
            Assert.False(ApocalypticRayHits(Rel(86.78f, 113.24f), landing, heading));
            // 〔記錄檔〕第 3 次 D4 在 25.4 米外、和施法方向差 43° 被打到（第 3 次的落點記錄裡沒有，這裡用相對角度驗證）。
            Assert.True(ApocalypticRayHits(landing + Offset(heading + 43 * Math.PI / 180, 25.4f), landing, heading));
            Assert.False(ApocalypticRayHits(landing + Offset(heading + 48.4 * Math.PI / 180, 20f), landing, heading));
        }

        [Fact]
        public void Repentance_pools_follow_the_log_order_and_use_separate_slots()
        {
            // 繁中服分支（2026-12-19）：懺悔水池改用場地物件 1EA1DF → 1EA1E0 → 1EA1E1〔記錄檔＋遊戲資料〕。
            Assert.Equal(new uint[] { 0x1EA1DF, 0x1EA1E0, 0x1EA1E1 }, RepentancePoolBases);
            var stages = RepentancePoolBases.Length;
            Assert.Equal(stages, ConfessionTimes.Length);
            foreach (var times in new[] { RepentancePoolSpawnTimes, RepentancePoolLightTimes, RepentancePoolDimTimes, RepentancePoolRemoveTimes })
                Assert.Equal(stages, times.Length);
            // 第 1 階段在懺悔區讀完（+148.87 起讀 2.7 秒）之後生成。
            Assert.True(RepentancePoolSpawnTimes[0] > 148.87 + 2.7);
            for (var s = 0; s < stages; s++)
            {
                Assert.True(RepentancePoolSpawnTimes[s] < RepentancePoolLightTimes[s]);
                Assert.True(RepentancePoolLightTimes[s] < RepentancePoolDimTimes[s]);
                Assert.True(RepentancePoolDimTimes[s] < RepentancePoolRemoveTimes[s]);
                // 該輪罪惡感前至少 3 秒已經亮起；熄滅比罪惡感早 0.2 秒內；罪惡感之後才刪除。
                Assert.True(RepentancePoolLightTimes[s] < ConfessionTimes[s] - 3);
                Assert.InRange(ConfessionTimes[s] - RepentancePoolDimTimes[s], 0, 0.2);
                Assert.True(RepentancePoolRemoveTimes[s] > ConfessionTimes[s]);
                if (s == 0)
                    continue;
                // 下一階段在前一輪罪惡感前 0.3 秒內生成、罪惡感之後才亮起；前一階段在下一階段生成之後才刪除（兩者同時存在）。
                Assert.InRange(ConfessionTimes[s - 1] - RepentancePoolSpawnTimes[s], 0, 0.3);
                Assert.True(RepentancePoolLightTimes[s] > ConfessionTimes[s - 1]);
                Assert.True(RepentancePoolRemoveTimes[s - 1] > RepentancePoolSpawnTimes[s]);
            }

            // 槽位：同時存在的水池不能用同一個槽位（同一槽位再生成會先刪掉舊的）；不能和 P1 的水窪、P4 的籠子重疊。
            var pools = Enumerable.Range(0, stages)
                .SelectMany(s => new[] { true, false }.Select(west => (Stage: s, Slot: (int)RepentancePoolSlot(s, west))))
                .ToArray();
            for (var a = 0; a < pools.Length; a++)
                for (var b = a + 1; b < pools.Length; b++)
                {
                    var overlap = RepentancePoolSpawnTimes[pools[a].Stage] <= RepentancePoolRemoveTimes[pools[b].Stage]
                        && RepentancePoolSpawnTimes[pools[b].Stage] <= RepentancePoolRemoveTimes[pools[a].Stage];
                    if (overlap)
                        Assert.NotEqual(pools[a].Slot, pools[b].Slot);
                }
            // 繁中服分支（2026-12-19）：審查時把 P4 籠子的槽位（TeaP4Data.PrisonCageEObjIndex）與 P1 水窪的數量（TeaP1Data.PuddleCount）
            // 搬到資料類別，這裡直接引用（原本寫死 30 與 3）。
            var puddles = Enumerable.Range(TeaP1Data.PuddleEObjIndex, TeaP1Data.PuddleCount).ToArray();
            var cages = Enumerable.Range(TeaP4Data.PrisonCageEObjIndex, TeaP4Data.PrisonCells.Length).ToArray();
            foreach (var slot in puddles.Concat(cages))
                Assert.InRange(slot, 0, 39);
            Assert.Empty(puddles.Intersect(cages));
            foreach (var (_, slot) in pools)
            {
                Assert.InRange(slot, 0, 39);
                Assert.False(puddles.Contains(slot), $"槽位 {slot} 和 P1 的水窪重疊");
                Assert.False(cages.Contains(slot), $"槽位 {slot} 和 P4 的籠子重疊");
            }
        }

        [Fact]
        public void Incinerating_heat_kills_non_tanks_when_three_or_fewer_share()
        {
            Assert.True(IncineratingHeatLethal(3, false));
            Assert.False(IncineratingHeatLethal(3, true));
            Assert.False(IncineratingHeatLethal(8, false));
            Assert.False(IncineratingHeatLethal(4, false));
        }

        [Fact]
        public void Enumeration_spots_put_exactly_three_in_each_circle()
        {
            foreach (var marked in new[] { new[] { 5, 6 }, new[] { 4, 5 }, new[] { 7, 4 } })
            {
                var positions = Enumerable.Range(0, 8).Select(slot => EnumerationSpot(slot, marked)).ToArray();
                foreach (var target in marked)
                {
                    var count = positions.Count(p => EnumerationArea.Contains(p, positions[target], 0));
                    Assert.Equal(EnumerationCount, count);
                }
            }
            // 第 6 次：D2、D3 點名 → D2＋MT＋ST 在北、D3＋H1＋H2 在南、D1、D4 在西。
            var run6 = new[] { 5, 6 };
            Assert.True(EnumerationSpot(5, run6).Y < 0);
            Assert.True(EnumerationSpot(6, run6).Y > 0);
            Assert.True(EnumerationSpot(4, run6).X < -5);
            Assert.True(EnumerationSpot(7, run6).X < -5);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Beam_spots_keep_everyone_else_out_of_the_holy_flames(int beamTank)
        {
            var positions = Enumerable.Range(0, 8).Select(slot => BeamSpot(slot, beamTank)).ToArray();
            var tank = positions[beamTank];
            var heading = HeadingTo(Vector2.Zero, tank);
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.True(positions[slot].Length() < 19);
                if (slot == beamTank)
                {
                    Assert.True(DivineSpearArea.Contains(positions[slot], Vector2.Zero, heading));
                    continue;
                }
                Assert.False(DivineSpearArea.Contains(positions[slot], Vector2.Zero, heading), $"{slot} 在神聖火焰裡");
                Assert.False(ChasteningHeatArea.Contains(positions[slot], tank, 0), $"{slot} 在神罰射線裡");
            }
        }

        [Theory]
        [InlineData(0, 7.2f)]
        [InlineData(1, 5.0f)]
        public void Prime_pull_keeps_the_cone_and_heat_on_the_beam_tank(int tank, float radius)
        {
            var boss = new Vector2(6, -2);
            var lead = PrimeBeamSpot(tank, tank, radius, boss);
            Assert.Equal(radius + 2.5f, Vector2.Distance(boss, lead), 4);
            var heading = HeadingTo(boss, lead);
            for (int slot = 0; slot < 8; slot++)
            {
                var point = PrimeBeamSpot(slot, tank, radius, boss);
                Assert.Equal(slot == tank, DivineSpearArea.Contains(point, boss, heading));
                Assert.Equal(slot == tank, ChasteningHeatArea.Contains(point, lead, 0));
            }

            // 站在被拉動的首領背後，若錯從場中沿同朝向判定就會被掃到。
            var moved = new Vector2(0, -6);
            var behind = new Vector2(0, -3);
            Assert.False(DivineSpearArea.Contains(behind, moved, heading));
            Assert.True(DivineSpearArea.Contains(behind, Vector2.Zero, heading));
        }

        [Fact]
        public void Prime_tank_can_pull_a_displaced_boss_back_to_center()
        {
            var boss = new Vector2(3, 4);
            var spot = PrimePullSpot(7.2f, boss);
            Assert.InRange((spot + Vector2.Normalize(boss) * 9.7f).Length(), 0f, 0.001f);
        }

        [Fact]
        public void Prime_beam_spots_leave_room_for_movement_jitter_at_the_edge()
        {
            foreach (var boss in new[] { new Vector2(0, -13), new Vector2(13, 6), new Vector2(-11, 8) })
                for (int slot = 0; slot < 8; slot++)
                    Assert.InRange(PrimeBeamSpot(slot, 1, 7.2f, boss).Length(), 0f, 19.01f);
        }

        [Fact]
        public void Judgment_spots_stay_inside_the_arena_and_apart_from_each_other()
        {
            for (var stage = 0; stage < 3; stage++)
            {
                var positions = Enumerable.Range(0, 8).Select(slot => JudgmentSpot(slot, stage)).ToArray();
                Assert.All(positions, p => Assert.True(p.Length() < 18));
                for (var a = 0; a < 8; a++)
                    for (var b = a + 1; b < 8; b++)
                        Assert.True(Vector2.Distance(positions[a], positions[b]) > 0.5f, $"第 {stage} 段 {a} 與 {b} 重疊");
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Plasmaspheres_reach_their_targets_in_the_logged_window_without_hitting_anyone_else(bool alexanderNorth)
        {
            // 預設的電漿球：+59.4 起以 4 米／秒追向目標（目標站在 SphereDestination），碰到（半徑＋0.5）就爆炸。
            // 〔記錄檔〕第 6 次 +68.03～+70.39 爆炸；爆炸（圓 6）不能波及其他球的目標與放結晶的人。
            var starts = Plasmaspheres(alexanderNorth);
            var others = Enumerable.Range(0, 4).Select(i => SphereDestination(i, alexanderNorth))
                .Concat(Enumerable.Range(0, 4).Select(i => CrystalSpot(i, alexanderNorth)))
                .ToArray();
            for (var i = 0; i < 4; i++)
            {
                var target = SphereDestination(i, alexanderNorth);
                var position = starts[i];
                var time = 59.4;
                while (Vector2.Distance(position, target) > SphereRadius(time) + 0.5f)
                {
                    var offset = target - position;
                    position += offset / offset.Length() * Math.Min(4 * 0.2f, offset.Length());
                    time += 0.2;
                    Assert.True(time < 71.5, $"第 {i} 顆球到 +71.5 還沒追到");
                }
                Assert.InRange(time, 66.0, 71.5);
                foreach (var spot in others.Where(spot => spot != target))
                    Assert.False(AetheroplasmArea.Contains(spot, position, 0), $"第 {i} 顆球炸到 {spot}");
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Plasmasphere_bombs_do_not_overlap_when_everyone_stands_on_the_planned_spots(bool alexanderNorth)
        {
            // 繁中服分支（2026-12-19，稽核）：兩個乙太炸彈的範圍重疊是超電磁爆發（團滅）。照預設的走位，四顆爆炸的中心兩兩相距至少 12 米。
            var starts = Plasmaspheres(alexanderNorth);
            var centers = new Vector2[4];
            for (var i = 0; i < 4; i++)
            {
                var target = SphereDestination(i, alexanderNorth);
                var position = starts[i];
                var time = 59.4;
                while (Vector2.Distance(position, target) > SphereRadius(time) + 0.5f)
                {
                    var offset = target - position;
                    position += offset / offset.Length() * Math.Min(4 * 0.2f, offset.Length());
                    time += 0.2;
                }
                centers[i] = position;
            }
            for (var a = 0; a < 4; a++)
                for (var b = a + 1; b < 4; b++)
                    Assert.True(Vector2.Distance(centers[a], centers[b]) >= AetheroplasmOverlapDistance,
                        $"第 {a} 與第 {b} 顆的乙太炸彈相距 {Vector2.Distance(centers[a], centers[b])} 米");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Crystals_on_the_planned_spots_are_all_absorbed(bool alexanderNorth)
        {
            var spots = Enumerable.Range(0, 4).Select(i => (Vector2?)CrystalSpot(i, alexanderNorth)).ToArray();
            var fates = JudgeCrystals(spots, alexanderNorth, InceptionAlexander(alexanderNorth), 5);
            Assert.All(fates, fate => Assert.Equal(CrystalFate.Absorbed, fate));
            Assert.True(CanSeeFutureSelf(fates.Count(fate => fate == CrystalFate.Absorbed)));
        }

        [Fact]
        public void Crystals_fail_when_overlapping_touching_alexander_off_path_or_missing()
        {
            const bool north = true;
            var spots = Enumerable.Range(0, 4).Select(i => (Vector2?)CrystalSpot(i, north)).ToArray();

            var overlap = (Vector2?[])spots.Clone();
            overlap[1] = spots[0].Value + new Vector2(3, 0);
            var fates = JudgeCrystals(overlap, north, InceptionAlexander(north), 5);
            Assert.Equal(CrystalFate.Overlap, fates[0]);
            Assert.Equal(CrystalFate.Overlap, fates[1]);
            Assert.Equal(CrystalFate.Absorbed, fates[2]);

            var alexander = (Vector2?[])spots.Clone();
            alexander[2] = InceptionAlexander(north) + new Vector2(0, 3);
            Assert.Equal(CrystalFate.TouchedAlexander, JudgeCrystals(alexander, north, InceptionAlexander(north), 5)[2]);

            var offPath = (Vector2?[])spots.Clone();
            offPath[3] = new Vector2(15, spots[3].Value.Y);
            var failed = JudgeCrystals(offPath, north, InceptionAlexander(north), 5);
            Assert.Equal(CrystalFate.OffPath, failed[3]);
            Assert.False(CanSeeFutureSelf(failed.Count(fate => fate == CrystalFate.Absorbed)));

            var missing = (Vector2?[])spots.Clone();
            missing[0] = null;
            Assert.Equal(CrystalFate.Missing, JudgeCrystals(missing, north, InceptionAlexander(north), 5)[0]);
        }

        [Fact]
        public void Failed_crystals_do_not_hide_future_selves_in_a_new_practice()
        {
            for (var absorbed = 0; absorbed < 4; absorbed++)
                Assert.False(CanSeeFutureSelf(absorbed));
            Assert.True(CanSeeFutureSelf(null));
            Assert.True(CanSeeFutureSelf(4));
        }

        // ── 臺詞 ──

        [Fact]
        public void Countdown_dialogue_boxes_last_one_second_and_other_lines_four()
        {
            // 〔記錄檔〕第 6 次的 267 行：24007（還有 10 秒）4000 毫秒；24008～24012（5、4、3、2、1 秒）各 1000 毫秒；其他列 4000 毫秒。
            Assert.Equal(4f, TeaSchedule.DialogueSeconds(TeaSchedule.LineCountdown10));
            for (uint row = 24008; row <= 24012; row++)
                Assert.Equal(1f, TeaSchedule.DialogueSeconds(row));
            foreach (var row in new uint[] { 24000, 24001, 24002, 24003, 24005, 24006, 24013, 24014, 24015, 24016, 24017, 24018 })
                Assert.Equal(4f, TeaSchedule.DialogueSeconds(row));
        }

        [Fact]
        public void Plasmasphere_radius_shrinks_with_each_stack()
        {
            var times = new[] { 60.0, 62.0, 64.0, 66.0, 68.0 };
            var radii = times.Select(SphereRadius).ToArray();
            for (var i = 1; i < radii.Length; i++)
                Assert.True(radii[i] < radii[i - 1]);
            Assert.Equal(1.20f, SphereRadius(70));
            Assert.Equal(1f, SphereScale(59));
            Assert.Equal(0.4f, SphereScale(70), 4);
            Assert.Equal(new byte[] { 20, 21, 22, 23 }, Enumerable.Range(0, 4).Select(AetherFieldSlot));
            Assert.Equal(0x1EA1C9u, AetherFieldBase);
            Assert.True(AetherFieldEnd > 79.5);
        }

        // ── 首領傷害（繁中服分支，2026-12-19）──

        [Fact]
        public void Crashing_wave_grows_by_the_data_step_for_each_later_hit()
        {
            // 〔FF Logs〕第 n 下＝第一下 × (1 + CrashingWaveStep × (n − 1))，CrashingWaveStep 由資料產生器算出（0.19）。
            Assert.Equal(1.0, CrashingWaveScale(1), 10);
            Assert.Equal(1 + TeaIncomingData.CrashingWaveStep, CrashingWaveScale(2), 10);
            Assert.Equal(1 + 7 * TeaIncomingData.CrashingWaveStep, CrashingWaveScale(8), 10);
            for (var n = 2; n <= 8; n++)
                Assert.True(CrashingWaveScale(n) > CrashingWaveScale(n - 1));
        }

        [Fact]
        public void Crashing_wave_numbers_below_one_count_as_the_first_hit()
        {
            Assert.Equal(1.0, CrashingWaveScale(0), 10);
            Assert.Equal(1.0, CrashingWaveScale(-3), 10);
        }

        // ── 首領傷害（繁中服分支，2026-12-20，審查修正）──

        [Fact]
        public void Crashing_wave_scale_matches_the_FF_Logs_hits()
        {
            // 〔FF Logs〕15 場各下的中位數 ÷ 第一下：坦克／非坦克第 2 下 1.19／1.18、第 8 下 2.36／2.41（和資料無關的期望值，
            // 產生器算出的增幅跑掉時這裡會失敗）。第一下的量（招式表的 18551）非坦克約 0.276 倍血量。
            Assert.InRange(TeaIncomingData.CrashingWaveStep, 0.15, 0.25);
            Assert.InRange(CrashingWaveScale(2), 1.15, 1.25);
            Assert.InRange(CrashingWaveScale(8), 2.25, 2.45);
            Assert.InRange(TeaIncomingData.Abilities[18551].NonTank, 0.25, 0.30);
        }

        [Fact]
        public void Crashing_waves_come_every_interval_from_the_first_hit()
        {
            // 〔記錄檔〕+219.25 起每 3.04 秒一下，共 8 下。
            Assert.Equal(8, CrashingWaveCount);
            Assert.Equal(219.25, CrashingWaveAt(1), 6);
            Assert.Equal(219.25 + 7 * 3.04, CrashingWaveAt(8), 6);
        }

        [Fact]
        public void Super_jump_scale_turns_the_table_value_into_the_inception_bait()
        {
            // 次元斷絕（和 P2）照招式表的 18506；時空潛行由 ST 引導的那一下換成 InceptionSuperJump 的量（坦克、非坦克各自的倍數）。
            var table = TeaIncomingData.Abilities[18506];
            var bait = TeaIncomingData.InceptionSuperJump;
            Assert.Equal(1.0, SuperJumpScale(inception: false, tank: true), 10);
            Assert.Equal(1.0, SuperJumpScale(inception: false, tank: false), 10);
            Assert.Equal(bait.Tank, table.Tank * SuperJumpScale(inception: true, tank: true), 10);
            Assert.Equal(bait.NonTank, table.NonTank * SuperJumpScale(inception: true, tank: false), 10);
        }

        [Fact]
        public void Early_invulnerability_covers_the_beam_and_all_three_flames()
        {
            // 首領傷害時模擬坦克在神罰射線命中前開無敵（10 秒）：要蓋住命中與三下神聖火焰，兩邊都留 0.25 秒以上。
            Assert.Equal(2, BeamHitAt.Length);
            for (var round = 0; round < 2; round++)
            {
                var at = EarlyInvulnerabilityAt(round);
                Assert.True(at < BeamHitAt[round] - 0.25, $"第 {round + 1} 輪 {at} 太晚（命中 {BeamHitAt[round]}）");
                Assert.Equal(3, HolyFlameAt[round].Length);
                foreach (var flame in HolyFlameAt[round])
                    Assert.True(at + InvulnerabilitySeconds > flame + 0.25, $"第 {round + 1} 輪 {at} 開的無敵蓋不到 {flame} 的神聖火焰");
            }
        }
    }
}
