// 繁中服分支新增（2026-12-20，整合）：絕 亞歷山大殲滅戰首領傷害的離線存活估計（TeaIncomingSurvival）與出招前的血量（HpCheckpoints）的測試。
using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰首領傷害的離線存活估計（繁中服分支新增，2026-12-20；實作計畫 docs/superpowers/plans/2026-12-19-tea-incoming-p2-p4.md 的 Task 6）：
    /// 示範模式（假隊友與替身照紀錄放減傷、護盾、治療）、機制全部處理正確時，五組配置在 P1A、P1B、P2、P3、P4 與全程都不會被首領傷害打死。
    /// 結算照執行時 TeaPreset.Incoming.cs（TeaIncomingSurvival 的說明）；隨機的分配與假補師的相位用固定的種子跑多次，取最差的結果。
    /// 失敗時列出配置、段落、種子、位置、時間與招式，方便對照資料（不能靠調低門檻過關：要修資料、產生器或計算）。
    /// </summary>
    public class TeaIncomingSurvivalTests
    {
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };

        [Fact]
        public void Every_lineup_survives_correct_play()
        {
            var failures = new List<string>();
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                foreach (var segment in TeaIncomingSurvival.Segments)
                {
                    for (var seed = 0; seed < TeaIncomingSurvival.Seeds; seed++)
                    {
                        var result = TeaIncomingSurvival.SimulateSegment(lineup, segment, seed);
                        foreach (var death in result.Deaths)
                            failures.Add(Describe(lineup, seed, death));
                    }
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var lowest = TeaIncomingSurvival.LowestHpFraction(lineup, segment, slot);
                        if (!(lowest > 0))
                            failures.Add(FormattableString.Invariant(
                                $"配置 {lineup.Name} {TeaIncomingChoice.SegmentLabel(segment)}：{Roles[slot]} 最低血量 {lowest:0.000}"));
                    }
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }

        [Fact]
        public void Every_lineup_survives_the_full_run()
        {
            // 全程從 P1 一路扣到 P4：血量、狀態、護盾帳本與假補師跨段延續，零點時已生效的狀態只補上一段沒放到的（同 TeaFullRun）。
            var failures = new List<string>();
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                for (var seed = 0; seed < TeaIncomingSurvival.Seeds; seed++)
                {
                    var result = TeaIncomingSurvival.SimulateFullRun(lineup, seed);
                    foreach (var death in result.Deaths)
                        failures.Add(Describe(lineup, seed, death));
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }

        [Fact]
        public void Lowest_hp_reports_the_hit_that_caused_it()
        {
            // 最低血量要記下是哪一招、哪一段、幾秒，失敗訊息才對得上資料。每個位置在 P3 至少被打過一次（全隊的百萬神聖）。
            var lineup = TeaIncomingData.Lineups[0];
            var result = TeaIncomingSurvival.SimulateSegment(lineup, TeaIncomingSegment.P3, 0);
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.True(result.Lowest[slot] < 1, Roles[slot]);
                Assert.False(string.IsNullOrEmpty(result.LowestLabel[slot]), Roles[slot]);
                Assert.Equal(TeaIncomingSegment.P3, result.LowestSegment[slot]);
            }
        }

        [Fact]
        public void Killing_damage_is_reported_as_a_death()
        {
            // 傷害大於等於目前血量、沒有保命狀態時算陣亡（同執行時 ResolveIncoming），不會停在 0 血還活著。
            var lineup = TeaIncomingData.Lineups[0];
            var script = new TeaSurvivalScript(TeaIncomingSegment.P4, 10);
            script.Hits.Add(new TeaSurvivalHit(1, 18577, new[] { 4 }, label: "測試：非坦克吃誅罰"));
            var result = TeaIncomingSurvival.Simulate(lineup, script, 0, includePlan: false);
            Assert.Single(result.Deaths);
            Assert.Equal(4, result.Deaths[0].Slot);
            Assert.Equal(0, result.Lowest[4]);
            Assert.Equal(1, result.Lowest[0]);
        }

        [Fact]
        public void Hp_floor_keeps_one_hp_and_invulnerability_takes_nothing()
        {
            // 行屍走肉（810，保命）扣到剩 1；神聖領域（82，無敵）不扣（同執行時 ResolveIncoming）。
            var lineup = TeaIncomingData.Lineups[0];
            var script = new TeaSurvivalScript(TeaIncomingSegment.P4, 10);
            script.Statuses.Add(new TeaSurvivalStatus(0.5, 0, 810, 10, 0));
            script.Statuses.Add(new TeaSurvivalStatus(0.5, 1, 82, 10, 1));
            script.Hits.Add(new TeaSurvivalHit(1, 18580, new[] { 0 }, label: "測試：MT 單吃株連"));
            script.Hits.Add(new TeaSurvivalHit(1, 18580, new[] { 1 }, label: "測試：ST 單吃株連"));
            var result = TeaIncomingSurvival.Simulate(lineup, script, 0, includePlan: false);
            Assert.Empty(result.Deaths);
            Assert.Equal(1 / lineup.MaxHp[0], result.Lowest[0], 6);
            Assert.Equal(1, result.Lowest[1]);
        }

        [Fact]
        public void Shared_hits_split_by_the_people_hit()
        {
            // 分攤（SharedAbilities）照被打到的活人數分：兩位坦克分攤加重誅罰，每人扣單吃的一半（沒有減傷時）。
            var lineup = TeaIncomingData.Lineups[0];
            var script = new TeaSurvivalScript(TeaIncomingSegment.P4, 10);
            script.Hits.Add(new TeaSurvivalHit(1, 18579, new[] { 0, 1 }, label: "測試：加重誅罰"));
            var result = TeaIncomingSurvival.Simulate(lineup, script, 0, includePlan: false);
            var ratio = TeaIncomingData.Abilities[18579].Tank / 2;
            // 傷害取整數（ResolveIncoming 的 Math.Round），比例差不到千分之一。
            Assert.InRange(result.Lowest[0], 1 - ratio - 0.001, 1 - ratio + 0.001);
            Assert.InRange(result.Lowest[1], 1 - ratio - 0.001, 1 - ratio + 0.001);
        }

        /// <summary>
        /// 出招前的血量（同執行時 ApplyHpCheckpoints）：一招結算前，被打到的人比紀錄那一場同一招的血量少時，同一組的假補師補到那個比例；
        /// 那位補師陣亡時不補（被打到的人照扣，血不夠就死）。用配置 A 的 P3 第一個「非坦克那一場結算前至少 0.95、不分攤、
        /// 一下 0.3～0.9 倍血量」的招式（目前是阿爾法之劍）：光子砲把 D1 變成 1 血之後吃這一下，H1 活著時補回來活下來，H1 先死時 D1 被打死。
        /// </summary>
        [Fact]
        public void Hp_checkpoints_top_up_before_the_hit_unless_the_healer_is_dead()
        {
            var lineup = TeaIncomingData.Lineups[0];
            var checkpoint = TeaIncomingData.HpCheckpoints(lineup.P3).First(c =>
                !TeaIncomingData.SharedAbilities.Contains(c.Ability) && !double.IsNaN(c.NonTank) && c.NonTank >= 0.95 &&
                TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, c.Ability, out var a) && a.NonTank > 0.3 && a.NonTank < 0.9);
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, checkpoint.Ability, out var ability));
            var fraction = TeaIncomingChoice.HpCheckpointFraction(checkpoint, 4);

            TeaSurvivalScript Script(bool killHealer)
            {
                var script = new TeaSurvivalScript(TeaIncomingSegment.P3, checkpoint.At + 1);
                if (killHealer)
                    script.Hits.Add(new TeaSurvivalHit(checkpoint.At - 5, checkpoint.Ability, new[] { 2 }, scale: 100, label: "測試：H1 陣亡"));
                script.Hits.Add(new TeaSurvivalHit(checkpoint.At - 1, checkpoint.Ability, new[] { 4 }, label: "測試：光子砲") { HpToOne = true });
                script.Hits.Add(new TeaSurvivalHit(checkpoint.At, checkpoint.Ability, new[] { 4 }, label: "測試：出招"));
                return script;
            }

            var healed = TeaIncomingSurvival.Simulate(lineup, Script(false), 0, includePlan: false);
            Assert.Empty(healed.Deaths);
            Assert.InRange(healed.Lowest[4], fraction - ability.NonTank - 0.001, fraction - ability.NonTank + 0.001);

            var unhealed = TeaIncomingSurvival.Simulate(lineup, Script(true), 0, includePlan: false);
            Assert.Contains(unhealed.Deaths, death => death.Slot == 2);
            Assert.Contains(unhealed.Deaths, death => death.Slot == 4 && death.Label == "測試：出招");
        }

        /// <summary>出招前的血量只補不扣：滿血吃一下時照滿血扣（紀錄那一場的比例比較低也一樣）。P1 沒有資料，不補。</summary>
        [Fact]
        public void Hp_checkpoints_never_lower_hp_and_skip_p1()
        {
            var lineup = TeaIncomingData.Lineups[0];
            var low = TeaIncomingData.HpCheckpoints(lineup.P3)
                .Where(c => !double.IsNaN(c.NonTank) && c.NonTank < 0.95 && TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, c.Ability, out var a) && a.NonTank < 0.5)
                .First();
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, low.Ability, out var ability));
            var script = new TeaSurvivalScript(TeaIncomingSegment.P3, low.At + 1);
            script.Hits.Add(new TeaSurvivalHit(low.At, low.Ability, new[] { 4 }, label: "測試：滿血"));
            var result = TeaIncomingSurvival.Simulate(lineup, script, 0, includePlan: false);
            Assert.Empty(result.Deaths);
            Assert.InRange(result.Lowest[4], 1 - ability.NonTank - 0.001, 1 - ability.NonTank + 0.001);

            // P1：光子砲之後吃一下不會被補（P1 沒有出招前的血量）。
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P1A, 18808, out _));
            var p1 = new TeaSurvivalScript(TeaIncomingSegment.P1A, 10);
            p1.Hits.Add(new TeaSurvivalHit(4, 18808, new[] { 4 }, label: "測試：光子砲") { HpToOne = true });
            p1.Hits.Add(new TeaSurvivalHit(5, 18808, new[] { 4 }, label: "測試：P1 一下"));
            var p1Result = TeaIncomingSurvival.Simulate(lineup, p1, 0, includePlan: false);
            Assert.Contains(p1Result.Deaths, death => death.Slot == 4);
        }

        [Fact]
        public void Every_segment_script_ends_at_the_next_segment()
        {
            // 各段的結束時間：P1A 到限制器減檔、P1B 到 P2、P2 到 P3、P3 到 P4（全程的排程 TeaSchedule），P4 到時間牢獄。
            Assert.Equal(TeaP1Data.LimitCutAt, TeaIncomingSurvival.SegmentEnd(TeaIncomingSegment.P1A), 6);
            Assert.Equal(TeaSchedule.P2 - TeaSchedule.P1 - TeaP1Data.LimitCutAt, TeaIncomingSurvival.SegmentEnd(TeaIncomingSegment.P1B), 6);
            Assert.Equal(TeaSchedule.P3 - TeaSchedule.P2, TeaIncomingSurvival.SegmentEnd(TeaIncomingSegment.P2), 6);
            Assert.Equal(TeaSchedule.P4 - TeaSchedule.P3, TeaIncomingSurvival.SegmentEnd(TeaIncomingSegment.P3), 6);
            Assert.Equal(TeaP4Data.PrisonHitAt, TeaIncomingSurvival.SegmentEnd(TeaIncomingSegment.P4), 6);
            foreach (var segment in TeaIncomingSurvival.Segments)
            {
                var script = TeaIncomingSurvival.Script(segment, new Random(0));
                Assert.NotEmpty(script.Hits);
                Assert.All(script.Hits, hit => Assert.InRange(hit.At, 0, script.End));
                // 每一招都在招式表裡（光子砲除外：它不是招式表的傷害），不會因為查不到而少扣。
                Assert.All(script.Hits.Where(hit => !hit.HpToOne), hit => Assert.True(
                    TeaIncomingChoice.TryGetAbility(segment, hit.Ability, out _), FormattableString.Invariant($"{segment} {hit.Ability} {hit.Label}")));
            }
        }

        private static string Describe(TeaLineup lineup, int seed, TeaSurvivalDeath death)
            => string.Format(CultureInfo.InvariantCulture, "配置 {0} {1} 種子 {2}：{3} 在 {4:0.00} 秒被「{5}」打死（扣血前 {6:0.000}，這一下 {7:0.000} 倍血量）",
                lineup.Name, TeaIncomingChoice.SegmentLabel(death.Segment), seed, Roles[death.Slot], death.At, death.Label, death.HpBefore, death.Damage);

        private static string Summary(List<string> failures)
        {
            if (failures.Count == 0)
                return string.Empty;
            // 同一個原因（配置、段落、位置、招式）在很多種子重複出現時只列第一筆，附上次數。
            string Key(string line)
            {
                var key = Regex.Replace(line, @"種子 \d+", "種子 *");
                key = Regex.Replace(key, @"在 [\d.]+ 秒", "在 * 秒");
                var cut = key.IndexOf("（扣血前", StringComparison.Ordinal);
                return cut >= 0 ? key.Substring(0, cut) : key;
            }
            var grouped = failures.GroupBy(Key)
                .Select(group => group.First() + FormattableString.Invariant($"〔{group.Count()} 次〕"))
                .ToList();
            return FormattableString.Invariant($"共 {failures.Count} 筆：") + Environment.NewLine + string.Join(Environment.NewLine, grouped.Take(60));
        }
    }
}
