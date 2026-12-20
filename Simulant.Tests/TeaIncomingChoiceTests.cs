// 繁中服分支新增（2026-12-19）：絕亞首領傷害的「假隊友配置」選項文字、配置挑選與段落選擇（TeaIncomingChoice）。
// 繁中服分支（2026-12-19）：首領傷害延伸到 P2～P4，段落從兩段（P1A、P1B）變成五段，加上 P2～P4 的段落選擇與起點略過。
using System;
using System.Linq;
using Simulant.Content.U5a.Data;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingChoiceTests
    {
        [Fact]
        public void LineupLabelsMatchData()
        {
            // 選項文字由資料產生：職業簡稱照 MT ST／H1 H2／D1～D4，和 TeaIncomingData.Lineups 的職業一致。
            var lineups = TeaIncomingData.Lineups;
            Assert.Equal(new[] { "A", "B", "C", "D", "E" }, lineups.Select(lineup => lineup.Name).ToArray());
            Assert.Equal("A：暗騎 戰士／占星 賢者／武士 奪魂 舞者 赤魔", TeaIncomingChoice.LineupLabel(lineups[0]));
            foreach (var lineup in lineups)
            {
                var label = TeaIncomingChoice.LineupLabel(lineup);
                var parts = label.Substring(lineup.Name.Length + 1).Split('／');
                Assert.Equal(3, parts.Length);
                var names = parts.SelectMany(part => part.Split(' ')).ToArray();
                Assert.Equal(lineup.Jobs.Select(TeaIncomingChoice.JobName).ToArray(), names);
                Assert.DoesNotContain(names, name => name.StartsWith("職業 ", StringComparison.Ordinal));
            }
        }

        [Fact]
        public void ChoiceLabelsCoverAllChoices()
        {
            var lineups = TeaIncomingData.Lineups;
            Assert.Equal(TeaIncomingChoice.AutoLabel, TeaIncomingChoice.ChoiceLabel(lineups, TeaIncomingLineupChoice.Auto));
            foreach (TeaIncomingLineupChoice choice in Enum.GetValues(typeof(TeaIncomingLineupChoice)))
            {
                if (choice == TeaIncomingLineupChoice.Auto)
                    continue;
                var lineup = TeaLineups.Find(lineups, choice.ToString());
                Assert.NotNull(lineup);
                Assert.Equal(TeaIncomingChoice.LineupLabel(lineup), TeaIncomingChoice.ChoiceLabel(lineups, choice));
            }
        }

        [Fact]
        public void ResolvePicksNamedOrAuto()
        {
            var lineups = TeaIncomingData.Lineups;
            // 指定：不管職業。
            Assert.Equal("C", TeaIncomingChoice.Resolve(lineups, TeaIncomingLineupChoice.C, 0, 32).Name);
            // 自動：MT 戰士（21）→ 第一個 MT 是戰士的配置（C）。
            Assert.Equal("C", TeaIncomingChoice.Resolve(lineups, TeaIncomingLineupChoice.Auto, 0, 21).Name);
            // 自動：MT 暗騎（32）→ A。
            Assert.Equal("A", TeaIncomingChoice.Resolve(lineups, TeaIncomingLineupChoice.Auto, 0, 32).Name);
            // 自動：D1 武僧（20）→ E。
            Assert.Equal("E", TeaIncomingChoice.Resolve(lineups, TeaIncomingLineupChoice.Auto, 4, 20).Name);
            // 自動：沒有同職業的（機工 31 在 D3）→ A。
            Assert.Equal("A", TeaIncomingChoice.Resolve(lineups, TeaIncomingLineupChoice.Auto, 6, 31).Name);
        }

        [Fact]
        public void SegmentsSplitAtLimitCut()
        {
            Assert.Equal(TeaIncomingSegment.P1A, TeaIncomingChoice.SegmentAt(0));
            Assert.Equal(TeaIncomingSegment.P1A, TeaIncomingChoice.SegmentAt(65.0));
            Assert.Equal(TeaIncomingSegment.P1B, TeaIncomingChoice.SegmentAt(TeaP1Data.LimitCutAt));
            Assert.Equal(TeaIncomingSegment.P1B, TeaIncomingChoice.SegmentAt(80));
            Assert.Equal(0, TeaIncomingChoice.SegmentZero(TeaIncomingSegment.P1A));
            Assert.Equal(TeaP1Data.LimitCutAt, TeaIncomingChoice.SegmentZero(TeaIncomingSegment.P1B));
        }

        [Fact]
        public void CutSkipsPlanBeforeSectionStart()
        {
            // 從頭開始：不略過。
            Assert.Equal(0, TeaIncomingChoice.Cut(TeaIncomingSegment.P1A, 0));
            // 從「萬變水波」段落（P1 時間 19.4）開始：P1A 略過 19.4 秒之前的計畫。
            Assert.Equal(19.4, TeaIncomingChoice.Cut(TeaIncomingSegment.P1A, 19.4), 6);
            // P1B 從限制器減檔開始，P1 時間 65 開始時 P1B 不略過。
            Assert.Equal(0, TeaIncomingChoice.Cut(TeaIncomingSegment.P1B, 65.0));
            // 假設段落從限制器減檔之後開始：P1B 略過到那一刻。
            Assert.Equal(80 - TeaP1Data.LimitCutAt, TeaIncomingChoice.Cut(TeaIncomingSegment.P1B, 80), 6);
        }

        [Fact]
        public void SegmentDataMatchesLineup()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Same(lineup.P1A, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P1A));
                Assert.Same(lineup.P1B, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P1B));
            }
        }

        /// <summary>五段各回傳配置裡的那一段，日誌用的名稱各不相同（P2～P4 以前是二選一的三元運算式，新段落會拿到 P1A 的資料）。</summary>
        [Fact]
        public void SegmentData_returns_each_phase()
        {
            var segments = (TeaIncomingSegment[])Enum.GetValues(typeof(TeaIncomingSegment));
            Assert.Equal(new[] { TeaIncomingSegment.P1A, TeaIncomingSegment.P1B, TeaIncomingSegment.P2, TeaIncomingSegment.P3, TeaIncomingSegment.P4 }, segments);
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Same(lineup.P1A, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P1A));
                Assert.Same(lineup.P1B, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P1B));
                Assert.Same(lineup.P2, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P2));
                Assert.Same(lineup.P3, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P3));
                Assert.Same(lineup.P4, TeaIncomingChoice.SegmentData(lineup, TeaIncomingSegment.P4));
            }
            var labels = segments.Select(TeaIncomingChoice.SegmentLabel).ToArray();
            Assert.Equal(5, labels.Distinct().Count());
            Assert.All(labels, label => Assert.False(string.IsNullOrEmpty(label)));
            Assert.StartsWith("P2", TeaIncomingChoice.SegmentLabel(TeaIncomingSegment.P2), StringComparison.Ordinal);
            Assert.StartsWith("P3", TeaIncomingChoice.SegmentLabel(TeaIncomingSegment.P3), StringComparison.Ordinal);
            Assert.StartsWith("P4", TeaIncomingChoice.SegmentLabel(TeaIncomingSegment.P4), StringComparison.Ordinal);
        }

        /// <summary>
        /// P2～P4 以該階段預設的 Origin 為零點（SegmentZero 0），從「從哪裡開始」的後面段落開始時，起點之前的計畫略過（起點就是略過的秒數）。
        /// </summary>
        [Fact]
        public void Cut_skips_plan_before_section_start()
        {
            foreach (var segment in new[] { TeaIncomingSegment.P2, TeaIncomingSegment.P3, TeaIncomingSegment.P4 })
            {
                Assert.Equal(0, TeaIncomingChoice.SegmentZero(segment));
                Assert.Equal(0, TeaIncomingChoice.Cut(segment, 0));
                Assert.Equal(120.5, TeaIncomingChoice.Cut(segment, 120.5), 6);
            }
            // P1 的兩段照舊（SegmentAt 只給 P1 用）。
            Assert.Equal(TeaP1Data.LimitCutAt, TeaIncomingChoice.SegmentZero(TeaIncomingSegment.P1B));
            Assert.Equal(TeaIncomingSegment.P1B, TeaIncomingChoice.SegmentAt(80));
        }

        [Fact]
        public void P1CallSiteAbilitiesPresent()
        {
            // TeaP1 呼叫 IncomingHit 的招式都要在資料裡（沒有的會被略過、不扣血）。
            uint[] used = { 18808, 18809, 18864, 18470, 18476, 18870, 18871, 18462, 18477, 18484, 19279 };
            foreach (var id in used)
                Assert.True(TeaIncomingData.Abilities.ContainsKey(id), "缺少招式 " + id);
        }
    }
}
