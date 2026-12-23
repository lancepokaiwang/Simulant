// 繁中服分支新增（2026-12-19）：絕 亞歷山大殲滅戰首領傷害的「假隊友配置」選項文字、配置挑選與段落選擇（TeaIncomingChoice）。
// 繁中服分支（2026-12-19）：首領傷害延伸到 P2～P4，段落從兩段（P1A、P1B）變成五段，加上 P2～P4 的段落選擇與起點略過。
// 繁中服分支（2026-12-19，審查修正）：起點略過改用執行時共用的判斷（SkippedByCut）檢查實際的計畫；只放圖示的狀態要留空的狀態槽。
// 繁中服分支（2026-12-19）：P2～P4 執行時共用的純邏輯：零點時已生效的狀態接續上一段時不重放、分攤人數、第二個首領的計畫對象、
// 非最終審判的持續傷害每一跳的量。
// 繁中服分支（2026-12-19，P2 審查修正）：階段專用的招式比例（TryGetAbility、SegmentAbilities：超級跳躍在 P2 只有非坦克的樣本）；
// P2 呼叫點的測試改用呼叫點實際用的 ActionId（連結 U5a 的 Enums.cs）；P2 看不見的輔助角色只讀殘暴正義號身上的（拿掉兩隻首領的聯集）。
// 繁中服分支（2026-12-20，整合）：出招前的血量（FindHpCheckpoint、HpCheckpointFraction、HpCheckpointHealer、HpCheckpointTopUp）。
using System;
using System.Linq;
using Simulant.Simulation.Incoming;
using Simulant.Content.U5a;
using Simulant.Content.U5a.Data;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingChoiceTests
    {
        [Theory]
        [InlineData(18470, false, true, false, false, true)]
        [InlineData(18470, false, false, true, false, false)]
        [InlineData(18484, false, false, true, false, true)]
        [InlineData(18484, false, true, false, false, false)]
        [InlineData(18531, true, false, false, false, true)]
        [InlineData(19080, false, true, false, false, true)]
        [InlineData(19080, false, false, false, false, false)]
        [InlineData(19080, true, true, true, true, false)]
        [InlineData(0, true, true, true, false, false)]
        public void Repeat_damage_requires_active_matching_vulnerability(int id, bool general, bool magic, bool physical, bool immune, bool lethal)
            => Assert.Equal(lethal, TeaIncomingChoice.LethalRepeat((uint)id, general, magic, physical, immune));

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
        /// 用執行時同一個判斷（SkippedByCut，ScheduleIncomingPlan 與綁定項目都用它）檢查每組配置的實際計畫：起點之前的都略過、之後的都照放，
        /// 而且起點之後還有計畫（從中途開始時隊友照樣放減傷與治療）。
        /// </summary>
        [Fact]
        public void Cut_skips_plan_before_section_start()
        {
            foreach (var segment in new[] { TeaIncomingSegment.P2, TeaIncomingSegment.P3, TeaIncomingSegment.P4 })
            {
                Assert.Equal(0, TeaIncomingChoice.SegmentZero(segment));
                Assert.Equal(0, TeaIncomingChoice.Cut(segment, 0));
                Assert.Equal(120.5, TeaIncomingChoice.Cut(segment, 120.5), 6);
                foreach (var lineup in TeaIncomingData.Lineups)
                {
                    var phase = TeaIncomingChoice.SegmentData(lineup, segment);
                    var cut = TeaIncomingChoice.Cut(segment, 120.5);
                    var times = phase.Statuses.Select(s => s.At).Concat(phase.Casts.Select(c => c.At)).Concat(phase.Heals.Select(h => h.At)).ToArray();
                    Assert.Contains(times, at => at < cut);
                    Assert.Contains(times, at => at >= cut);
                    Assert.All(times, at => Assert.Equal(at < 120.5, TeaIncomingChoice.SkippedByCut(at, cut)));
                    // 從頭開始（起點 0）時一項都不略過。
                    Assert.All(times, at => Assert.False(TeaIncomingChoice.SkippedByCut(at, TeaIncomingChoice.Cut(segment, 0))));
                }
            }
            // P1 的兩段照舊（SegmentAt 只給 P1 用）。
            Assert.Equal(TeaP1Data.LimitCutAt, TeaIncomingChoice.SegmentZero(TeaIncomingSegment.P1B));
            Assert.Equal(TeaIncomingSegment.P1B, TeaIncomingChoice.SegmentAt(80));
        }

        /// <summary>
        /// 只放圖示的狀態（團輔、持續回復）要留空的狀態槽：遊戲的狀態表前 30 格滿了會丟例外，機制的減益與真正的減傷要放得上去。
        /// 空格少於 IconStatusMinFreeSlots 時不放新的圖示；同一來源的同一個狀態已經在身上時是刷新，不佔新的格子，照放。
        /// </summary>
        [Fact]
        public void IconStatusesNeedFreeSlots()
        {
            Assert.True(TeaIncomingChoice.IsIconOnlyStatus(1878));   // 占卜
            Assert.True(TeaIncomingChoice.IsIconOnlyStatus(1912));   // 庇護所（範圍內隊員）
            Assert.True(TeaIncomingChoice.IsIconOnlyStatus(3254));   // 背刺（首領身上）
            Assert.False(TeaIncomingChoice.IsIconOnlyStatus(1193));  // 雪仇（減傷）
            Assert.False(TeaIncomingChoice.IsIconOnlyStatus(2609));  // 均衡預後（護盾）
            Assert.InRange(TeaIncomingChoice.IconStatusMinFreeSlots, 4, 10);
            Assert.True(TeaIncomingChoice.PlaceIconStatus(TeaIncomingChoice.IconStatusMinFreeSlots, false));
            Assert.True(TeaIncomingChoice.PlaceIconStatus(30, false));
            Assert.False(TeaIncomingChoice.PlaceIconStatus(TeaIncomingChoice.IconStatusMinFreeSlots - 1, false));
            Assert.False(TeaIncomingChoice.PlaceIconStatus(0, false));
            Assert.True(TeaIncomingChoice.PlaceIconStatus(0, true));
        }

        /// <summary>
        /// 零點時已生效的狀態（carried，計畫的前 CarriedCount 項）：接續上一段（全程換階段、P1A → P1B）時不重放——上一段已經放過，
        /// 重放會把剩餘的護盾重設成滿的（ShieldLedger.Add）——只補上一段沒放到的；
        /// 單獨練習這一段、從頭開始時照放；從中途開始（起點 ＞ 0）時零點在起點之前，照 SkippedByCut 略過（同其他起點之前的項目）。
        /// 執行時的接線：ScheduleIncomingPlan 用 ReplayCarried 決定這一段要不要照放，再用 CarriedOnlyIfMissing 決定第 index 項是不是「只補上一段沒放到的」。
        /// </summary>
        [Fact]
        public void Continuing_segment_does_not_replay_carried_statuses()
        {
            Assert.False(TeaIncomingChoice.ReplayCarried(true, 0));
            Assert.True(TeaIncomingChoice.ReplayCarried(false, 0));
            Assert.False(TeaIncomingChoice.ReplayCarried(false, 120.5));
            Assert.False(TeaIncomingChoice.ReplayCarried(true, 120.5));

            // 索引邊界：前 carried 項（0～carried−1）才是零點時已生效的；照放時（replay）全部照一般的項目放。
            const int carriedCount = 5;
            Assert.True(TeaIncomingChoice.CarriedOnlyIfMissing(0, carriedCount, false));
            Assert.True(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount - 1, carriedCount, false));
            Assert.False(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount, carriedCount, false));
            Assert.False(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount - 1, carriedCount, true));
            Assert.False(TeaIncomingChoice.CarriedOnlyIfMissing(0, 0, false));

            // 三種情況（同 BeginIncomingSegment → ScheduleIncomingPlan 的接線）：
            // 單獨練習、從頭開始：carried 照一般的項目放（身上沒有上一段的狀態）。
            var replay = TeaIncomingChoice.ReplayCarried(false, 0);
            Assert.False(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount - 1, carriedCount, replay));
            Assert.False(TeaIncomingChoice.SkippedByCut(0, 0));
            // 接續上一段（全程換階段）：carried 只補上一段沒放到的，後面的項目照放。
            replay = TeaIncomingChoice.ReplayCarried(true, 0);
            Assert.True(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount - 1, carriedCount, replay));
            Assert.False(TeaIncomingChoice.CarriedOnlyIfMissing(carriedCount, carriedCount, replay));
            // 從中途開始：零點的 carried 在起點之前，整個不排（SkippedByCut），不會在開始那一刻放出來。
            Assert.True(TeaIncomingChoice.SkippedByCut(0, TeaIncomingChoice.Cut(TeaIncomingSegment.P3, 120.5)));

            // 只補上一段沒放到的：身上還有同一來源的同一個狀態就不放；身上沒有、但這一輪的計畫放過而且照持續時間還沒到期
            // （護盾在模擬裡被打破、減傷被別人的蓋掉）也不放——是同一次施放，不能把打破的護盾補成滿的；沒放過、或放過但已經到期才補。
            const double now = 300;
            Assert.False(TeaIncomingChoice.PlaceCarried(true, double.NegativeInfinity, now));
            Assert.False(TeaIncomingChoice.PlaceCarried(true, now + 10, now));
            Assert.False(TeaIncomingChoice.PlaceCarried(false, now + 0.5, now));
            Assert.False(TeaIncomingChoice.PlaceCarried(false, double.PositiveInfinity, now));
            Assert.True(TeaIncomingChoice.PlaceCarried(false, double.NegativeInfinity, now));
            Assert.True(TeaIncomingChoice.PlaceCarried(false, now - 0.5, now));
            Assert.True(TeaIncomingChoice.PlaceCarried(false, now, now));
            // 放過的到期時間：持續秒數 0 是常駐。
            Assert.Equal(now + 30, TeaIncomingChoice.PlacedUntil(now, 30), 6);
            Assert.Equal(double.PositiveInfinity, TeaIncomingChoice.PlacedUntil(now, 0));
            // 資料：P1B～P4 的 carried 都在 0 秒（排在最前面），從中途開始時都在起點之前（被略過，不會在開始那一刻放出來）。
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Equal(0, TeaIncomingData.CarriedCount(lineup.P1A));
                foreach (var segment in new[] { TeaIncomingSegment.P1B, TeaIncomingSegment.P2, TeaIncomingSegment.P3, TeaIncomingSegment.P4 })
                {
                    var phase = TeaIncomingChoice.SegmentData(lineup, segment);
                    var carried = phase.Statuses.Take(TeaIncomingData.CarriedCount(phase)).ToArray();
                    Assert.All(carried, status => Assert.Equal(0, status.At));
                    Assert.All(carried, status => Assert.True(TeaIncomingChoice.SkippedByCut(status.At, TeaIncomingChoice.Cut(segment, 120.5))));
                }
            }
        }

        /// <summary>
        /// 分攤的人數：呼叫端標 shared，或招式在 SharedAbilities 裡（資料的比例是一個人單吃的量，忘了標 shared 時每人會吃到整份，
        /// 例如株連約 10 倍血量）都照被打到的人數分；sharers（同一個分攤裡活著的人，含失誤另外處罰的人）比打到的人多時用 sharers。
        /// 一般招式不分（1）。人數至少 1。
        /// </summary>
        [Fact]
        public void Shared_abilities_always_split()
        {
            Assert.Equal(4, TeaIncomingChoice.ShareCount(18580, false, 4));   // 株連：沒標 shared 也分
            Assert.Equal(4, TeaIncomingChoice.ShareCount(18580, true, 4));
            Assert.Equal(1, TeaIncomingChoice.ShareCount(18580, false, 0));
            Assert.Equal(2, TeaIncomingChoice.ShareCount(18503, false, 2));   // 雙重火箭拳擊：兩位坦克一起吃
            Assert.Equal(1, TeaIncomingChoice.ShareCount(18808, false, 4));   // 普攻：不分
            Assert.Equal(3, TeaIncomingChoice.ShareCount(18808, true, 3));    // 呼叫端標 shared：照人數分
            Assert.Equal(4, TeaIncomingChoice.ShareCount(18573, true, 3, 4)); // 群體斷罪：一組 4 人，其中 1 人失誤另外處罰，仍算 4 人分
            Assert.Equal(3, TeaIncomingChoice.ShareCount(18573, true, 3, 0)); // sharers 0＝照打到的人數
            Assert.Equal(1, TeaIncomingChoice.ShareCount(18808, false, 3, 4)); // 一般招式不看 sharers
            foreach (var id in TeaIncomingData.SharedAbilities)
                Assert.Equal(8, TeaIncomingChoice.ShareCount(id, false, 8));
        }

        /// <summary>
        /// 第二個首領和主要首領共用計畫裡首領方的減傷（Target −1）嗎：P1A 的資料把活水之手合併進 −1（手的招式兩隻身上的都算）；
        /// P2 的巡航驅逐者有自己的 −2（殘暴正義號的雪仇不會減輕巡航驅逐者的招式）。和產生器的首領對象一致：只有 P2 的計畫有 −2。
        /// </summary>
        [Fact]
        public void Second_boss_has_own_plan_target_only_in_P2()
        {
            Assert.True(TeaIncomingChoice.SecondBossSharesPlan(TeaIncomingSegment.P1A));
            Assert.True(TeaIncomingChoice.SecondBossSharesPlan(TeaIncomingSegment.P1B));
            Assert.False(TeaIncomingChoice.SecondBossSharesPlan(TeaIncomingSegment.P2));
            Assert.True(TeaIncomingChoice.SecondBossSharesPlan(TeaIncomingSegment.P3));
            Assert.True(TeaIncomingChoice.SecondBossSharesPlan(TeaIncomingSegment.P4));
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                foreach (TeaIncomingSegment segment in Enum.GetValues(typeof(TeaIncomingSegment)))
                {
                    var phase = TeaIncomingChoice.SegmentData(lineup, segment);
                    var hasSecond = phase.Statuses.Any(status => status.Target == -2);
                    if (TeaIncomingChoice.SecondBossSharesPlan(segment))
                        Assert.False(hasSecond, "配置 " + lineup.Name + " 的 " + segment + " 有第二個首領的計畫，但執行時會合併進主要首領");
                    else
                        Assert.True(hasSecond, "配置 " + lineup.Name + " 的 " + segment + " 沒有第二個首領的計畫");
                }
            }
        }

        /// <summary>
        /// 非最終審判的持續傷害：資料是已減傷的實際量（FF Logs 每一跳的中位數坦克 680、非坦克 676），
        /// 所以五組配置每個位置算出來的絕對值都在 600～760 之間（坦克與非坦克的比例沒有放反、血量單位一致）。
        /// </summary>
        [Fact]
        public void Nisi_dot_is_a_fixed_amount_every_three_seconds()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
                for (var slot = 0; slot < 8; slot++)
                    Assert.InRange(TeaIncomingChoice.NisiDotDamage(slot, lineup.MaxHp[slot]), 600, 760);
        }

        /// <summary>
        /// 持續傷害只在目標身上還有那個狀態時才跳（狀態是唯一的依據）：非判決自然到期、傳給別人、被清除時，下一跳就停，
        /// 呼叫端不必在每一種移除路徑上另外呼叫 StopIncomingDot。沒有指定狀態時不檢查（只靠 StopIncomingDot 停）。
        /// </summary>
        [Fact]
        public void Dot_ticks_only_while_status_is_held()
        {
            ushort[] nisi = { 0x8AE, 0x8AF, 0x859, 0x85A };   // 最終判決α、β、γ、δ（StatusId）
            Assert.True(TeaIncomingChoice.DotHeld(nisi, id => id == 0x859));
            Assert.False(TeaIncomingChoice.DotHeld(nisi, id => false));
            Assert.False(TeaIncomingChoice.DotHeld(nisi, id => id == 1193));
            Assert.True(TeaIncomingChoice.DotHeld(new ushort[0], id => false));
            Assert.True(TeaIncomingChoice.DotHeld(null, id => false));
        }

        /// <summary>
        /// P3 的首領方減傷：產生器把至尊亞歷山大、殘暴正義號、巡航驅逐者、真心身上的雪仇、牽制、昏亂都合併成 −1（放在主要首領身上），
        /// 所以 P3 任何一隻敵人出招都要讀主要首領身上的（加上它自己身上的）；時間停止時殘暴正義號與巡航驅逐者輪流出手，第二個首領只有一個位子，不夠用。
        /// P1 照舊（龍捲、人偶只讀自己身上的），P2 的巡航驅逐者有自己的 −2，P4 只有一隻。
        /// </summary>
        [Fact]
        public void Every_P3_enemy_reads_merged_boss_plan()
        {
            Assert.False(TeaIncomingChoice.AnyEnemySharesPlan(TeaIncomingSegment.P1A));
            Assert.False(TeaIncomingChoice.AnyEnemySharesPlan(TeaIncomingSegment.P1B));
            Assert.False(TeaIncomingChoice.AnyEnemySharesPlan(TeaIncomingSegment.P2));
            Assert.True(TeaIncomingChoice.AnyEnemySharesPlan(TeaIncomingSegment.P3));
            Assert.False(TeaIncomingChoice.AnyEnemySharesPlan(TeaIncomingSegment.P4));
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.DoesNotContain(lineup.P3.Statuses, status => status.Target == -2);
                Assert.Contains(lineup.P3.Statuses, status => status.Target == -1);
            }
        }

        /// <summary>
        /// P2 的計畫裡首領方的減傷分成兩個對象：−1 殘暴正義號、−2 巡航驅逐者（產生器的 SEG_ENEMY；巡航驅逐者自己的招式〔龍捲風、普攻〕只讀 −2）。
        /// 看不見的輔助角色打的（衝擊波、衝擊雷、寒冰飛彈、地雷爆炸，都是殘暴正義號的機制）呼叫端不給 source，執行時讀主要首領（殘暴正義號）身上的：
        /// 〔FF Logs〕15 場這四招 281 筆的倍率，只看殘暴正義號身上的 96.1% 在 ±0.03 以內，兩隻的聯集 87.2%、不看首領 80.4%、只看巡航驅逐者 71.5%
        /// （審查修正 2026-12-19：以前讀兩隻的聯集，產生器驗證時也用聯集）。
        /// </summary>
        [Fact]
        public void P2_plans_have_a_plan_for_each_boss()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Contains(lineup.P2.Statuses, status => status.Target == -1);
                Assert.Contains(lineup.P2.Statuses, status => status.Target == -2);
            }
        }

        [Fact]
        public void P2CallSiteAbilitiesPresent()
        {
            // TeaP2 呼叫首領傷害的招式（呼叫點實際用的 ActionId）都要在 P2 的資料裡（沒有的會被略過、不扣血，只寫詳細日誌）：正義飛踢、
            // 兩隻首領的普攻、龍捲風、衝擊波、衝擊雷、寒冰飛彈、地雷爆炸、大火炎放射、終審閉庭、雙重火箭拳擊、超級跳躍。
            // 衝擊波與雙重火箭拳擊是分攤（一個人單吃的量），衝擊雷是每人的量。光子砲不在資料裡：模擬自己把血量打到 1（TeaP2.Photon）。
            ActionId[] used =
            {
                ActionId.正義飛踢, ActionId.未命名_497A, ActionId.未命名_497B, ActionId.龍捲風, ActionId.衝擊波, ActionId.衝擊雷, ActionId.寒冰飛彈,
                ActionId.地雷爆炸, ActionId.大火炎放射_4846, ActionId.終審閉庭, ActionId.雙重火箭拳擊, ActionId.超級跳躍_484A,
            };
            foreach (var action in used)
            {
                var id = (uint)action;
                Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P2, id, out var ability), "缺少招式 " + action + "（" + id + "）");
                Assert.True(ability.NonTank > 0 && ability.Tank > 0, "招式 " + action + " 的比例不是正數");
                Assert.True(TeaIncomingData.Names.ContainsKey(id), "缺少招式名稱 " + action);
            }
            Assert.Contains((uint)ActionId.衝擊波, TeaIncomingData.SharedAbilities);
            Assert.Contains((uint)ActionId.雙重火箭拳擊, TeaIncomingData.SharedAbilities);
            Assert.DoesNotContain((uint)ActionId.衝擊雷, TeaIncomingData.SharedAbilities);
            Assert.False(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P2, (uint)ActionId.光子砲_4837, out _));
        }

        /// <summary>
        /// 超級跳躍（18506）在 P2 和 P3 都有：〔FF Logs〕P2 只有 5 場打到、5 筆都是非坦克（被跳的是離殘暴正義號最遠的人，記錄檔是 D3），
        /// P3 是坦克引導（坦克 16 筆、非坦克 13 筆）。招式表合併兩個階段，坦克值（約 0.60）全部來自 P3；P2 改用 P2 自己的樣本，
        /// 坦克照非坦克 ÷ 非坦克÷坦克的比例推論〔推論〕。P3 照招式表。
        /// 繁中服分支（2026-12-20，合併 P2、P3）：P3 把時空潛行由 ST 引導的那一下（坦克 14 筆）分出來成 InceptionSuperJump，
        /// 招式表的 18506 只剩 P2 與次元斷絕（坦克 2 筆，照非坦克推論），P2 不必再用階段專用的比例；要守的仍是「P2 的坦克值不借坦克引導的量」。
        /// </summary>
        [Fact]
        public void Super_jump_in_P2_uses_P2_samples()
        {
            var id = (uint)ActionId.超級跳躍_484A;
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P2, id, out var p2));
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, id, out var p3));
            var merged = TeaIncomingData.Abilities[id];
            Assert.InRange(p2.NonTank, 0.20, 0.30);
            Assert.InRange(p2.NonTank / p2.Tank, 2.2, 2.4);
            Assert.True(p2.Tank < 0.2, "P2 的坦克值不能借 P3 坦克引導的量");
            Assert.Equal(merged.Kind, p2.Kind);
            Assert.True(TeaIncomingData.InceptionSuperJump.Tank > 0.5, "P3 時空潛行是坦克引導");
            Assert.True(merged.Tank < 0.2, "招式表不含時空潛行坦克引導的樣本");
            Assert.Equal(merged.Tank, p3.Tank);
            Assert.Equal(merged.NonTank, p3.NonTank);
        }

        /// <summary>
        /// 階段專用的比例只用在 P2～P4、只細分招式表已有的招式（類型相同）；沒有階段專用值的照招式表，資料裡沒有的招式查不到。
        /// 繁中服分支（2026-12-20，合併 P2、P3）：時空潛行的超級跳躍分出去之後，目前沒有招式需要階段專用的比例（表是空的，產生器的規則保留）。
        /// </summary>
        [Fact]
        public void Segment_abilities_refine_existing_abilities()
        {
            foreach (var pair in TeaIncomingData.SegmentAbilities)
            {
                Assert.NotEqual(TeaIncomingSegment.P1A, pair.Key);
                Assert.NotEqual(TeaIncomingSegment.P1B, pair.Key);
                Assert.NotEmpty(pair.Value);
                foreach (var entry in pair.Value)
                {
                    Assert.True(TeaIncomingData.Abilities.TryGetValue(entry.Key, out var merged), "階段專用的招式 " + entry.Key + " 不在招式表");
                    Assert.Equal(merged.Kind, entry.Value.Kind);
                    Assert.Equal(merged.IgnoresBossMitigation, entry.Value.IgnoresBossMitigation);
                    Assert.True(entry.Value.NonTank > 0 && entry.Value.Tank > 0);
                    Assert.True(TeaIncomingChoice.TryGetAbility(pair.Key, entry.Key, out var used));
                    Assert.Equal(entry.Value.NonTank, used.NonTank);
                    Assert.Equal(entry.Value.Tank, used.Tank);
                }
            }
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P2, (uint)ActionId.龍捲風, out var tornado));
            Assert.Equal(TeaIncomingData.Abilities[(uint)ActionId.龍捲風].NonTank, tornado.NonTank);
            Assert.True(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P1A, 18808, out var liquidAuto));
            Assert.Equal(TeaIncomingData.Abilities[18808].Tank, liquidAuto.Tank);
            Assert.False(TeaIncomingChoice.TryGetAbility(TeaIncomingSegment.P3, 18487, out _));
        }

        /// <summary>出招前的血量：同一招、段落時間差在 HpCheckpointWindow 秒內最近的一下；其他招、太遠、沒有資料時 null。</summary>
        [Fact]
        public void FindHpCheckpointPicksClosestSameAbility()
        {
            var list = new[]
            {
                new TeaHpCheckpoint(100, 10.0, 0.9, 0.8),
                new TeaHpCheckpoint(200, 11.0, 0.5, 0.5),
                new TeaHpCheckpoint(100, 13.0, 0.7, 0.6),
            };
            Assert.Equal(10.0, TeaIncomingChoice.FindHpCheckpoint(list, 100, 11.4).Value.At);
            Assert.Equal(13.0, TeaIncomingChoice.FindHpCheckpoint(list, 100, 11.6).Value.At);
            Assert.Equal(13.0, TeaIncomingChoice.FindHpCheckpoint(list, 100, 13.0 + TeaIncomingChoice.HpCheckpointWindow).Value.At);
            Assert.Null(TeaIncomingChoice.FindHpCheckpoint(list, 100, 13.01 + TeaIncomingChoice.HpCheckpointWindow));
            Assert.Null(TeaIncomingChoice.FindHpCheckpoint(list, 100, 10.0 - TeaIncomingChoice.HpCheckpointWindow - 0.01));
            Assert.Equal(11.0, TeaIncomingChoice.FindHpCheckpoint(list, 200, 10.0).Value.At);
            Assert.Null(TeaIncomingChoice.FindHpCheckpoint(list, 300, 10.0));
            Assert.Null(TeaIncomingChoice.FindHpCheckpoint(new TeaHpCheckpoint[0], 100, 10.0));
            Assert.Null(TeaIncomingChoice.FindHpCheckpoint(null, 100, 10.0));
        }

        /// <summary>坦克（0、1）用 Tank、其他用 NonTank；那一類沒有（NaN）時用另一類，兩類都沒有時 NaN。</summary>
        [Fact]
        public void HpCheckpointFractionFallsBackToOtherRole()
        {
            var both = new TeaHpCheckpoint(1, 0, 0.9, 0.7);
            Assert.Equal(0.9, TeaIncomingChoice.HpCheckpointFraction(both, 0));
            Assert.Equal(0.9, TeaIncomingChoice.HpCheckpointFraction(both, 1));
            for (var slot = 2; slot < 8; slot++)
                Assert.Equal(0.7, TeaIncomingChoice.HpCheckpointFraction(both, slot));
            var tankOnly = new TeaHpCheckpoint(1, 0, 0.6, double.NaN);
            Assert.Equal(0.6, TeaIncomingChoice.HpCheckpointFraction(tankOnly, 5));
            var nonTankOnly = new TeaHpCheckpoint(1, 0, double.NaN, 0.4);
            Assert.Equal(0.4, TeaIncomingChoice.HpCheckpointFraction(nonTankOnly, 0));
            Assert.True(double.IsNaN(TeaIncomingChoice.HpCheckpointFraction(new TeaHpCheckpoint(1, 0, double.NaN, double.NaN), 3)));
        }

        /// <summary>
        /// MT、H1、D1、D3 由 H1 補，ST、H2、D2、D4 由 H2 補；練習者是那位補師（不是示範模式）時不補（IncomingTopUp.Acts）：
        /// 練 H1 時 MT 不會被代補（使用者 2026-12-20：練補師不補血時坦克要會死）。
        /// </summary>
        [Fact]
        public void HpCheckpointHealerSplitsTheParty()
        {
            Assert.Equal(new[] { 2, 3, 2, 3, 2, 3, 2, 3 }, Enumerable.Range(0, 8).Select(TeaIncomingChoice.HpCheckpointHealer).ToArray());
            Assert.False(IncomingTopUp.Acts(TeaIncomingChoice.HpCheckpointHealer(0), 2, false));
            Assert.True(IncomingTopUp.Acts(TeaIncomingChoice.HpCheckpointHealer(1), 2, false));
            Assert.False(IncomingTopUp.Acts(TeaIncomingChoice.HpCheckpointHealer(7), 3, false));
            Assert.True(IncomingTopUp.Acts(TeaIncomingChoice.HpCheckpointHealer(0), 2, true));
            Assert.True(IncomingTopUp.Acts(TeaIncomingChoice.HpCheckpointHealer(4), 0, false));
        }

        /// <summary>補到 fraction × 血量上限（四捨五入），已經夠或沒有資料時 0；只補不扣，比例超出 0～1 時夾住。</summary>
        [Fact]
        public void HpCheckpointTopUpOnlyRaises()
        {
            Assert.Equal(30, TeaIncomingChoice.HpCheckpointTopUp(50, 100, 0.8));
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(90, 100, 0.8));
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(80, 100, 0.8));
            Assert.Equal(1, TeaIncomingChoice.HpCheckpointTopUp(80000, 100000, 0.800006));
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(50, 100, double.NaN));
            Assert.Equal(50, TeaIncomingChoice.HpCheckpointTopUp(50, 100, 1.2));
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(50, 100, -0.5));
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(0, 0, 1));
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
