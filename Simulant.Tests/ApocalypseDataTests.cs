using Simulant.Content.U7a.Data;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P3-2 啟示的繁中服打法（繁中服分支新增）：換組、Z 字位子、兩種基準的安全點與跳劈端點。
    /// 期望值取自使用者提供的攻略 PDF（Nukemaru 兩套解法）。
    /// 隊員順序 MT ST H1 H2 D1 D2 D3 D4；點名種類 0 無水、1 短水、2 中水、3 長水；組別 0 TH 組、1 DPS 組；
    /// 位子 0 內左、1 內右、2 外左、3 外右。dir8：A 0、4 1、D 2、3 3、C 4、2 5、B 6、1 7（以北為 0、逆時針）。
    /// </summary>
    public class ApocalypseDataTests
    {
        // 「東北至正西為 MT 組」：TH 組取 1、A、4、D（dir8 -1～2）。
        private const int NortheastToWest = -1;

        public static IEnumerable<object[]> PdfScenarios => new[]
        {
            // 情境一：無重複，全員留下。
            new object[] { new[] { 1, 2, 3, 0, 3, 0, 1, 2 }, new[] { 0, 0, 0, 0, 1, 1, 1, 1 }, new[] { 0, 1, 2, 3, 0, 1, 2, 3 } },
            // 情境二：MT 和 D1 互換；DPS 組 D2 內左、MT 內右。
            new object[] { new[] { 1, 1, 2, 0, 3, 2, 3, 0 }, new[] { 1, 0, 0, 0, 0, 1, 1, 1 }, new[] { 1, 1, 2, 3, 0, 0, 2, 3 } },
            // 情境三：MT、H1 和 D1、D3 互換。
            new object[] { new[] { 1, 1, 0, 0, 3, 3, 2, 2 }, new[] { 1, 0, 1, 0, 0, 1, 0, 1 }, new[] { 1, 1, 2, 3, 0, 0, 2, 3 } }
        };

        [Theory]
        [MemberData(nameof(PdfScenarios))]
        public void Pdf_scenarios_swap_and_seat(int[] kinds, int[] groups, int[] seats)
        {
            var actualGroups = ApocalypseData.Groups(kinds, ApocalypseData.TcSwapPriority);
            Assert.Equal(groups, actualGroups);
            Assert.Equal(seats, ApocalypseData.ZSeats(actualGroups));
        }

        [Fact]
        public void Z_order_example_from_pdf()
        {
            // PDF 第 5 頁：TH 組留下 MT、H2，換進 D1、D2 → D1、D2、MT、H2。
            var seats = ApocalypseData.ZSeats(new[] { 0, 1, 1, 0, 0, 0, 1, 1 });
            Assert.Equal(0, seats[4]);
            Assert.Equal(1, seats[5]);
            Assert.Equal(2, seats[0]);
            Assert.Equal(3, seats[3]);
        }

        [Fact]
        public void All_2520_assignments_match_pdf_seat_table()
        {
            var seen = Enumerable.Range(0, 8).Select(_ => new SortedSet<int>()).ToArray();
            var count = 0;
            foreach (var kinds in Assignments(new int[8], 0, new[] { 2, 2, 2, 2 }))
            {
                count++;
                var groups = ApocalypseData.Groups(kinds, ApocalypseData.TcSwapPriority);
                for (var group = 0; group < 2; group++)
                    Assert.Equal(new[] { 0, 1, 2, 3 },
                        Enumerable.Range(0, 8).Where(slot => groups[slot] == group).Select(slot => kinds[slot]).OrderBy(k => k));
                var seats = ApocalypseData.ZSeats(groups);
                for (var slot = 0; slot < 8; slot++)
                    seen[slot].Add(seats[slot]);
            }

            Assert.Equal(2520, count);
            // PDF 第 5 頁「嚴格依序站位時，各職位有哪些可能」。
            Assert.Equal(new[] { 0, 1, 2 }, seen[0]); // MT
            Assert.Equal(new[] { 0, 1, 2 }, seen[1]); // ST
            Assert.Equal(new[] { 2 }, seen[2]);       // H1
            Assert.Equal(new[] { 3 }, seen[3]);       // H2
            Assert.Equal(new[] { 0 }, seen[4]);       // D1
            Assert.Equal(new[] { 0, 1 }, seen[5]);    // D2
            Assert.Equal(new[] { 1, 2 }, seen[6]);    // D3
            Assert.Equal(new[] { 3 }, seen[7]);       // D4
        }

        private static IEnumerable<int[]> Assignments(int[] kinds, int slot, int[] remaining)
        {
            if (slot == kinds.Length)
            {
                yield return kinds.ToArray();
                yield break;
            }
            for (var kind = 0; kind < remaining.Length; kind++)
            {
                if (remaining[kind] == 0)
                    continue;
                kinds[slot] = kind;
                remaining[kind]--;
                foreach (var result in Assignments(kinds, slot + 1, remaining))
                    yield return result;
                remaining[kind]++;
            }
        }

        // PDF 第 7 頁「兩種基準，八種型態」：起點、轉向（順 +1）、安地基準 TH、啟示基準 TH、跳劈軸的一端。
        [Theory]
        [InlineData("AC 順", 0, 1, 1, 1, 2)]
        [InlineData("AC 逆", 0, -1, 7, 7, 2)]
        [InlineData("24 順", 5, 1, 2, 2, 3)]
        [InlineData("24 逆", 5, -1, 0, 0, 3)]
        [InlineData("BD 順", 2, 1, 7, 3, 0)]
        [InlineData("BD 逆", 2, -1, 1, 1, 0)]
        [InlineData("13 順", 7, 1, 0, 0, 1)]
        [InlineData("13 逆", 7, -1, 2, 6, 1)]
        public void Safe_spot_table_matches_pdf(string pattern, int first, int turn, int groupSafeTh, int firstFireTh, int baitAxis)
        {
            Assert.NotNull(pattern);
            foreach (var start in new[] { first, first + 4 })
            {
                var groupSafe = Maths.Mod(ApocalypseData.GroupSafeDir8(start, turn, NortheastToWest), 8);
                var firstFire = Maths.Mod(ApocalypseData.FirstFireDir8(start, turn, NortheastToWest), 8);
                Assert.Equal(groupSafeTh, groupSafe);
                Assert.Equal(firstFireTh, firstFire);
                foreach (var th in new[] { groupSafe, firstFire })
                {
                    var thBait = ApocalypseData.BaitDir8(th, turn, 0);
                    var dpsBait = ApocalypseData.BaitDir8(th, turn, 1);
                    Assert.Equal(baitAxis, thBait % 4);
                    Assert.Equal(Maths.Mod(thBait + 4, 8), dpsBait);
                }
            }
        }

        [Fact]
        public void St_bait_end_follows_new_group()
        {
            // 使用者說明（2026-12-13）：AC 順時針，TH 地火在 4、DPS 在 2；ST 沒換組跑 D，換到 DPS 組跑 B。
            Assert.Equal(2, ApocalypseData.BaitDir8(1, 1, 0));
            Assert.Equal(6, ApocalypseData.BaitDir8(1, 1, 1));
        }

        [Fact]
        public void Tc_frame_puts_th_between_a_and_4()
        {
            var axis = ApocalypseData.TcFrame(new Vector2(-8, 0)).Heading().RadToDir(8, null);
            Assert.Equal(0.5, axis, 4);

            // 原作者單分組的內左點（0 組在西、面朝東時的左前方）轉過去後，面向王的左邊靠 A。
            var d = (float)(1.5 / Math.Sqrt(2));
            var innerLeft = ApocalypseData.TcFrame(new Vector2(-8 + d, -d)).Heading().RadToDir(8, null);
            Assert.InRange(innerLeft, 0, 0.5);
        }

        // 至黑之舞的落點（繁中服分支，2026-12-16）。數值取自 ST 回報那一場的重播（P3-2 單獨，ST 練習）：
        // 程式算的落點 (92.55,100.14)，遊戲的跳躍動畫把首領帶到 (88.61,99.87) 附近，相差約 4 米。
        [Fact]
        public void Dance_landing_uses_the_on_screen_position_after_the_jump()
        {
            var start = new Vector2(100, 100);
            var computed = new Vector2(92.55f, 100.14f);
            var onScreen = new Vector2(88.61f, 99.87f);
            Assert.Equal(onScreen, ApocalypseData.AdoptDanceLanding(computed, start, onScreen));
        }

        [Fact]
        public void Dance_landing_keeps_the_computed_point_when_the_boss_did_not_jump()
        {
            var start = new Vector2(100, 100);
            var computed = new Vector2(92.55f, 100.14f);
            Assert.Equal(computed, ApocalypseData.AdoptDanceLanding(computed, start, new Vector2(99.5f, 100)));
        }

        [Fact]
        public void Dance_landing_keeps_the_computed_point_when_the_screen_is_too_far_off()
        {
            var start = new Vector2(100, 100);
            var computed = new Vector2(92.55f, 100.14f);
            Assert.Equal(computed, ApocalypseData.AdoptDanceLanding(computed, start, new Vector2(82, 100)));
            Assert.Equal(computed, ApocalypseData.AdoptDanceLanding(computed, start, new Vector2(float.NaN, 100)));
        }

        [Fact]
        public void Dance_landing_adopts_the_screen_when_the_target_was_inside_the_hitbox()
        {
            // 目標離首領不到一個判定半徑時程式算的落點就是原地，畫面位置在附近就照畫面。
            var start = new Vector2(100, 100);
            Assert.Equal(new Vector2(100.5f, 100), ApocalypseData.AdoptDanceLanding(start, start, new Vector2(100.5f, 100)));
        }

        [Fact]
        public void Dance_invulnerability_skips_only_the_bait_tanks_own_mitigation_in_the_reference_plan()
        {
            // 繁中服分支（2026-12-18）：ST 引導（slot 1）開無敵時，參考那一場 P3 計畫裡要略過的是 ST 自己的鐵壁、極致防禦（含 3830）、聖盾陣、騎士的堅守。
            var skipped = FruIncomingData.P3.Statuses
                .Where(p => ApocalypseData.IsDanceSelfMitigation(p.At, p.Source, p.Target, 1, p.Status))
                .Select(p => p.Status).OrderBy(s => s).ToArray();
            Assert.Equal(new ushort[] { 1191, 2674, 2675, 3829, 3830 }, skipped);
            var casts = FruIncomingData.P3.Casts
                .Where(c => ApocalypseData.IsDanceSelfMitigationCast(c.At, c.Source, c.Target, 1, c.Action))
                .Select(c => c.Action).OrderBy(a => a).ToArray();
            Assert.Equal(new uint[] { 7531, 25746, 36920 }, casts);
            // MT 給 ST 的獻奉（143.47）不略過。
            Assert.False(ApocalypseData.IsDanceSelfMitigation(143.47, 0, 1, 1, 2682));
            // 死刑之後（P3 結尾）的聖光幕簾、時段外的鐵壁都不略過。
            Assert.False(ApocalypseData.IsDanceSelfMitigation(157.95, 1, 1, 1, 1362));
            Assert.False(ApocalypseData.IsDanceSelfMitigation(120.0, 1, 1, 1, 1191));
        }

        [Fact]
        public void Dance_invulnerability_skips_nothing_when_mt_baits()
        {
            // MT 引導時（slot 0），參考那一場 MT 在這段沒有這些狀態，什麼都不略過。
            Assert.DoesNotContain(FruIncomingData.P3.Statuses,
                p => ApocalypseData.IsDanceSelfMitigation(p.At, p.Source, p.Target, 0, p.Status));
        }
    }
}
