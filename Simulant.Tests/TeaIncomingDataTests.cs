// 繁中服分支新增（2026-12-19）：絕 亞歷山大殲滅戰首領傷害產生的資料的基本檢查。資料由 tools/fflogs/gen_tea_incoming.py 產生。
// 繁中服分支（2026-12-19）：首領傷害延伸到 P2～P4：五段的計畫、P2～P4 的招式與名稱、團輔與持續回復只放圖示（不在減傷表）。
// 繁中服分支（2026-12-19，審查修正）：群體斷罪的分攤量、雙重火箭拳擊改成分攤、P4 分段對齊（第三次加重誅罰前的無敵）、
// P2 段尾空窗借用配置 A 的治療、只放圖示的狀態合併、P1 去掉圖示後的資料不變、非最終審判持續傷害的性質。
// 繁中服分支（2026-12-19）：坦克三級極限技的狀態在減傷表裡（P3 神聖審判用）。
// 繁中服分支（2026-12-20，P3 審查修正）：超級跳躍把時空潛行由 ST 引導的那一下分開、P3 正義衝擊狂潮的空窗借用治療。
// 繁中服分支（2026-12-20，整合）：出招前的血量（HpCheckpoints）的範圍與內容。
using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Content.U5a.Data;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingDataTests
    {
        [Fact]
        public void StaticInitializerDoesNotInlineAllTwentyFivePlans()
        {
            // 繁中服分支：原本 25 段合併為 2,020,421 位元組的初始化方法，ACT 載入時堆疊溢位。
            // 只檢查編譯結果，不在測試執行緒上故意觸發無法攔截的 StackOverflowException。
            var bytes = typeof(TeaIncomingData).TypeInitializer.GetMethodBody().GetILAsByteArray().Length;
            Assert.True(bytes < 65536, $"絕 亞歷山大殲滅戰傷害表的靜態初始化過大（{bytes} bytes），請將各階段拆到獨立方法。");
        }

        /// <summary>只放圖示的狀態（團輔、持續回復）。</summary>
        private static bool IsIcon(ushort status)
            => TeaIncomingData.RaidBuffStatuses.Contains(status) || TeaIncomingData.RegenStatuses.Contains(status);

        // 職業編號
        private const uint PLD = 19, MNK = 20, WAR = 21, DRG = 22, WHM = 24, BLM = 25, SMN = 27, SCH = 28, NIN = 30, MCH = 31,
            DRK = 32, AST = 33, SAM = 34, RDM = 35, GNB = 37, DNC = 38, RPR = 39, SGE = 40, VPR = 41, PCT = 42;

        /// <summary>設計文件〈五組配置〉：MT ST H1 H2 D1 D2 D3 D4。</summary>
        private static readonly uint[][] ExpectedJobs =
        {
            new[] { DRK, WAR, AST, SGE, SAM, RPR, DNC, RDM },
            new[] { DRK, PLD, WHM, SGE, SAM, DNC, BLM, SMN },
            new[] { WAR, GNB, WHM, SCH, DRG, NIN, DNC, SMN },
            new[] { WAR, PLD, AST, SCH, NIN, SAM, DNC, BLM },
            new[] { GNB, DRK, WHM, SCH, MNK, DNC, BLM, PCT },
        };

        /// <summary>設計文件〈執行時〉的呼叫點。</summary>
        private static readonly uint[] P1Abilities =
        {
            18808, 18809, 19278, 18864, 18470, 18476, 18869, 18870, 18871, 18462, 18477, 18484, 19279,
        };

        /// <summary>
        /// P2～P4 計畫的時間上限（模擬的秒數）：P2、P3 到下一階段的零點（TeaSchedule 的起點相減，181.85、303.05），
        /// P4 到記錄檔結束（P4 時間切，417.20；FF Logs 的 15 場都在這之前打倒）。
        /// </summary>
        private static readonly double P2Length = TeaSchedule.P3 - TeaSchedule.P2, P3Length = TeaSchedule.P4 - TeaSchedule.P3,
            P4Length = TeaSchedule.LogEnd - TeaSchedule.P4;

        /// <summary>計畫裡的狀態要在其中一張表：減傷、護盾，或只放圖示的團輔與持續回復。</summary>
        private static bool IsKnownStatus(ushort status)
            => TeaIncomingData.Mitigations.ContainsKey(status) || TeaIncomingData.ShieldSize.ContainsKey(status)
               || TeaIncomingData.RaidBuffStatuses.Contains(status) || TeaIncomingData.RegenStatuses.Contains(status);

        private static void AssertSorted(double[] values, string what)
        {
            for (var i = 1; i < values.Length; i++)
                Assert.True(values[i - 1] <= values[i], what + " 沒有依時間排序：" + values[i - 1] + " > " + values[i]);
        }

        [Fact]
        public void FiveLineupsWithExpectedJobs()
        {
            var lineups = TeaIncomingData.Lineups;
            Assert.Equal(new[] { "A", "B", "C", "D", "E" }, lineups.Select(l => l.Name).ToArray());
            for (var i = 0; i < 5; i++)
            {
                Assert.Equal(ExpectedJobs[i], lineups[i].Jobs);
                Assert.NotNull(lineups[i].P1A);
                Assert.NotNull(lineups[i].P1B);
            }
        }

        /// <summary>每組配置都有 P2、P3、P4；段落編號 P1A 1、P1B 2、P2 3、P3 4、P4 5；P2～P4 先不綁定（HitStarts 空），計畫依時間排序且在 0～段長之間。</summary>
        [Fact]
        public void FiveLineupsHaveAllPhases()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Equal(1, lineup.P1A.Number);
                Assert.Equal(2, lineup.P1B.Number);
                foreach (var (phase, number, length, autos, label) in new[]
                {
                    (lineup.P2, 3, P2Length, new uint[] { 18810, 18811 }, "P2"),
                    (lineup.P3, 4, P3Length, new uint[] { 18812 }, "P3"),
                    (lineup.P4, 5, P4Length, new uint[] { 19083 }, "P4"),
                })
                {
                    var what = "配置 " + lineup.Name + " " + label;
                    Assert.NotNull(phase);
                    Assert.Equal(number, phase.Number);
                    Assert.Empty(phase.HitStarts);
                    Assert.Equal(autos, phase.Autos);
                    Assert.NotEmpty(phase.Statuses);
                    Assert.NotEmpty(phase.Heals);
                    AssertSorted(phase.Statuses.Select(s => s.At).ToArray(), what + " 狀態");
                    AssertSorted(phase.Casts.Select(c => c.At).ToArray(), what + " 演出");
                    AssertSorted(phase.Heals.Select(h => h.At).ToArray(), what + " 治療");
                    Assert.All(phase.Statuses, s => Assert.InRange(s.At, 0, length));
                    Assert.All(phase.Casts, c => Assert.InRange(c.At, 0, length));
                    Assert.All(phase.Heals, h => Assert.InRange(h.At, 0, length));
                    Assert.All(phase.Statuses, s => Assert.Equal(0, s.Anchor.Hit));
                    Assert.All(phase.Heals, h => Assert.Equal(0, h.Anchor.Hit));
                }
                // 零點時已生效的狀態（上一段留下來的）排在最前面、At 都是 0；P1A 沒有（開怪時已有的狀態照紀錄放）。
                Assert.Equal(0, TeaIncomingData.CarriedCount(lineup.P1A));
                foreach (var phase in new[] { lineup.P1B, lineup.P2, lineup.P3, lineup.P4 })
                {
                    var carried = TeaIncomingData.CarriedCount(phase);
                    Assert.InRange(carried, 0, phase.Statuses.Length);
                    Assert.All(phase.Statuses.Take(carried), s => Assert.Equal(0, s.At));
                }
                foreach (var phase in new[] { lineup.P2, lineup.P3, lineup.P4 })
                    Assert.True(TeaIncomingData.CarriedCount(phase) > 0, "配置 " + lineup.Name + " 的段落沒有零點時已生效的狀態");
            }
            Assert.Equal(0, TeaIncomingData.CarriedCount(null));
        }

        [Fact]
        public void MaxHpIsLevel80()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Equal(8, lineup.MaxHp.Length);
                for (var slot = 0; slot < 2; slot++)
                    Assert.InRange(lineup.MaxHp[slot], 40000, 55000);
                for (var slot = 2; slot < 8; slot++)
                {
                    Assert.InRange(lineup.MaxHp[slot], 25000, 35000);
                    Assert.True(lineup.MaxHp[slot] < lineup.MaxHp[0] && lineup.MaxHp[slot] < lineup.MaxHp[1], "配置 " + lineup.Name + " 的非坦克血量比坦克多");
                }
            }
        }

        [Fact]
        public void AllP1AbilitiesPresent()
        {
            foreach (var id in P1Abilities)
                Assert.True(TeaIncomingData.Abilities.ContainsKey(id), "缺少招式 " + id);
            // 慢場才有的招式不收（設計文件）。
            foreach (var id in new uint[] { 18469, 18866, 18471, 18464 })
                Assert.False(TeaIncomingData.Abilities.ContainsKey(id), "收了慢場的招式 " + id);
            foreach (var a in TeaIncomingData.Abilities.Values)
            {
                Assert.True(a.NonTank > 0);
                Assert.True(a.Tank > 0);
            }
        }

        /// <summary>P2～P4 的首領普攻都有資料，每一招都有中文名稱（日誌與死亡說明用）。只有失誤才會打到的招式、0 傷害的命令判定、光子砲（模擬直接設成 1 血）不收。</summary>
        [Fact]
        public void AbilitiesCoverPhaseAutos()
        {
            foreach (var id in new uint[] { 18810, 18811, 18812, 19083 })
                Assert.True(TeaIncomingData.Abilities.ContainsKey(id), "缺少普攻 " + id);
            // 設計文件提到的招式：正義飛踢、龍捲風、神聖審判、正義衝擊狂潮與分攤類（株連、群體斷罪、淨化射線、連帶神判）。
            foreach (var id in new uint[] { 18516, 18882, 18554, 18551, 18580, 18573, 19025, 18530 })
                Assert.True(TeaIncomingData.Abilities.ContainsKey(id), "缺少招式 " + id);
            foreach (var id in new uint[] { 18487, 19039, 19040, 18560, 18561, 18576, 18519, 18569, 18508, 18517 })
                Assert.False(TeaIncomingData.Abilities.ContainsKey(id), "收了只有失誤（或 0 傷害、模擬另外處理）的招式 " + id);
            foreach (var id in TeaIncomingData.Abilities.Keys)
                Assert.True(TeaIncomingData.Names.TryGetValue(id, out var name) && !string.IsNullOrEmpty(name), "招式 " + id + " 沒有名稱");
            Assert.Equal("流體擺動", TeaIncomingData.Names[18864]);
            // 分攤類：資料的比例是一個人單吃的量（執行時 IncomingHit 的 shared 每人扣 1/n）。
            Assert.Subset(new System.Collections.Generic.HashSet<uint>(TeaIncomingData.Abilities.Keys), TeaIncomingData.SharedAbilities);
            foreach (var id in new uint[] { 18580, 18573, 19025, 18530 })
                Assert.Contains(id, TeaIncomingData.SharedAbilities);
        }

        /// <summary>
        /// 正義衝擊狂潮每一下的增幅、非最終審判的持續傷害：數值要在合理範圍（FF Logs 中位數）。
        /// 非最終審判的持續傷害是實際扣的血（已含當時的減傷，含被護盾吸收的），坦克與非坦克的絕對值差不多，比例不同只是血量上限不同。
        /// </summary>
        [Fact]
        public void SpecialAbilityData()
        {
            Assert.InRange(TeaIncomingData.CrashingWaveStep, 0.1, 0.3);
            Assert.InRange(TeaIncomingData.NisiDotFraction, 0.005, 0.05);
            Assert.True(TeaIncomingData.NisiDot.Tank > 0 && TeaIncomingData.NisiDot.Tank < TeaIncomingData.NisiDot.NonTank);
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                var tank = TeaIncomingData.NisiDot.Tank * lineup.MaxHp[0];
                var nonTank = TeaIncomingData.NisiDot.NonTank * lineup.MaxHp[4];
                Assert.InRange(tank / nonTank, 0.8, 1.25);
            }
            // 神聖審判：未減傷約坦克 2.1 倍、非坦克 5 倍血量（設計文件），沒有坦克三級極限技一定會死。
            Assert.InRange(TeaIncomingData.Abilities[18554].Tank, 1.5, 3.0);
            Assert.InRange(TeaIncomingData.Abilities[18554].NonTank, 4.0, 6.0);
        }

        /// <summary>
        /// 群體斷罪（18573）是兩組各 4 人同時分攤（FF Logs 同一下有兩個 packetID，各打一組）：單吃量要用一組的人數算，
        /// ÷ 4 要接近個體斷罪（18572，同一招式組的單人版）每人吃的量（±25%）。以前把兩組當成 8 人一起分，多算一倍。
        /// </summary>
        [Fact]
        public void GroupJudgmentIsPerStack()
        {
            var group = TeaIncomingData.Abilities[18573];
            var single = TeaIncomingData.Abilities[18572];
            Assert.Contains(18573u, TeaIncomingData.SharedAbilities);
            Assert.DoesNotContain(18572u, TeaIncomingData.SharedAbilities);
            Assert.InRange(group.NonTank / 4, single.NonTank * 0.75, single.NonTank * 1.25);
            Assert.InRange(group.Tank / 4, single.Tank * 0.75, single.Tank * 1.25);
        }

        /// <summary>雙重火箭拳擊（18503）是兩位坦克一起吃的分攤（FF Logs 每次 2 位坦克、同一個 packetID）：資料是一位坦克單吃的量（約 1.8 倍血量）。</summary>
        [Fact]
        public void DoubleRocketPunchIsShared()
        {
            Assert.Contains(18503u, TeaIncomingData.SharedAbilities);
            Assert.InRange(TeaIncomingData.Abilities[18503].Tank, 1.5, 2.2);
        }

        /// <summary>
        /// P4 分段對齊：模擬（使用者的記錄檔）在神聖大審判第一次到第二次之間比 FF Logs 早 3～6 秒，產生器用每一場自己的神聖大審判、
        /// 第三次加重誅罰讀條分段對齊。配置 A、D、E 的 MT 用無敵（行屍走肉 810、死鬥 409、超火流星 1836）吃第三次加重誅罰，
        /// 無敵要在模擬的第一下分攤之前放上（以前只用一個零點，晚了 2.7～4.1 秒）。
        /// </summary>
        [Fact]
        public void P4TankInvulnBeforeThirdPunishmentStack()
        {
            var firstStack = TeaP4Data.PunishmentAt[2] + TeaP4Data.PunishmentStackDelays[0];
            var after = TeaP4Data.PunishmentAt[1] + TeaP4Data.PunishmentBusterDelay;
            var before = TeaP4Data.PunishmentAt[2] + TeaP4Data.PunishmentBusterDelay;
            foreach (var name in new[] { "A", "D", "E" })
            {
                var p4 = TeaLineups.Find(TeaIncomingData.Lineups, name).P4;
                var invuln = p4.Statuses.Where(s => s.Target == 0 && (s.Status == 810 || s.Status == 409 || s.Status == 1836) && s.At > after && s.At < before).ToArray();
                Assert.True(invuln.Length > 0, "配置 " + name + " 的 P4 找不到 MT 吃第三次加重誅罰的無敵");
                foreach (var s in invuln)
                    Assert.True(s.At < firstStack, "配置 " + name + " 的 MT 無敵 " + s.Status + " 在 " + s.At + " 秒，晚於模擬的第一下分攤 " + firstStack);
            }
        }

        /// <summary>
        /// P2 段尾：第二發光子砲之後模擬還有雙重火箭拳擊、超級跳躍、第三次龍捲風（使用者的記錄檔），打得快的配置（B～E）紀錄裡首領已經倒了，
        /// 產生器借用配置 A 那一場同一段（治療從第二發光子砲起）〔推論〕。每組配置在這幾招之後 8 秒內都要有治療（不含自然回復）。
        /// </summary>
        [Fact]
        public void P2TailMechanicsHaveHeals()
        {
            var hits = new[] { TeaP2Data.PhotonHit[1], TeaP2Data.RocketPunchEffect, TeaP2Data.SuperJumpEffect, TeaP2Data.TornadoCast[2] + TeaP2Data.TornadoDelay };
            foreach (var lineup in TeaIncomingData.Lineups)
                foreach (var at in hits)
                {
                    var heals = lineup.P2.Heals.Count(h => h.At > at && h.At <= at + 8 && h.Ability != TeaIncomingData.RegenerationAbility);
                    Assert.True(heals >= 3, "配置 " + lineup.Name + " 的 P2 在 " + at + " 秒之後 8 秒內只有 " + heals + " 筆治療");
                }
        }

        /// <summary>只放圖示的狀態：同一來源、同一對象、同一狀態接連施加的已經合併成一筆（下一筆在上一筆結束後 1 秒以上才開始），減少佔用狀態槽。</summary>
        [Fact]
        public void IconStatusesAreMerged()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
                foreach (var phase in new[] { lineup.P1A, lineup.P1B, lineup.P2, lineup.P3, lineup.P4 })
                {
                    var carried = TeaIncomingData.CarriedCount(phase);
                    var groups = phase.Statuses.Skip(carried).Where(s => IsIcon(s.Status)).GroupBy(s => (s.Source, s.Target, s.Status));
                    foreach (var group in groups)
                    {
                        var list = group.OrderBy(s => s.At).ToArray();
                        // 產生器以 1 秒為界合併；資料檔的秒數只留一位小數，這裡留 0.1 秒的誤差。
                        for (var i = 1; i < list.Length; i++)
                            Assert.True(list[i].At > list[i - 1].At + list[i - 1].Seconds + 0.9,
                                "配置 " + lineup.Name + " 段落 " + phase.Number + " 的圖示狀態 " + group.Key.Status + " 沒有合併：" + list[i - 1].At + "、" + list[i].At);
                    }
                }
        }

        /// <summary>
        /// P1 的資料在延伸到 P2～P4 時不變（只多了只放圖示的狀態與團輔的演出）：各配置 P1A、P1B 去掉圖示後的狀態數與治療數，
        /// 和延伸之前（P1 版）的資料相同。
        /// </summary>
        [Fact]
        public void P1PlansUnchangedApartFromIcons()
        {
            // 配置 → P1A 狀態、P1A 治療、P1B 狀態、P1B 治療
            var expected = new Dictionary<string, int[]>
            {
                ["A"] = new[] { 131, 454, 30, 173 },
                ["B"] = new[] { 203, 903, 46, 125 },
                ["C"] = new[] { 409, 927, 51, 150 },
                ["D"] = new[] { 358, 914, 47, 152 },
                ["E"] = new[] { 309, 787, 42, 144 },
            };
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                var e = expected[lineup.Name];
                Assert.Equal(e[0], lineup.P1A.Statuses.Count(s => !IsIcon(s.Status)));
                Assert.Equal(e[1], lineup.P1A.Heals.Length);
                Assert.Equal(e[2], lineup.P1B.Statuses.Count(s => !IsIcon(s.Status)));
                Assert.Equal(e[3], lineup.P1B.Heals.Length);
            }
        }

        [Fact]
        public void AbilityKinds()
        {
            foreach (var id in new uint[] { 18808, 18809, 19278, 18864, 18871, 18484, 19279 })
                Assert.Equal(DamageKind.Physical, TeaIncomingData.Abilities[id].Kind);
            foreach (var id in new uint[] { 18470, 18476, 18870, 18462, 18477 })
                Assert.Equal(DamageKind.Magical, TeaIncomingData.Abilities[id].Kind);
        }

        /// <summary>流體擺動（死刑）坦克約半管血；看不見的萬變水波的坦克值不含水屬性耐性降低（模擬自己處理）。</summary>
        [Fact]
        public void BusterAndProteanRatios()
        {
            Assert.InRange(TeaIncomingData.Abilities[18864].Tank, 0.4, 0.7);
            Assert.InRange(TeaIncomingData.Abilities[18870].Tank, 0.1, 0.5);
            Assert.InRange(TeaIncomingData.Abilities[18470].NonTank, 0.7, 1.1);
        }

        [Fact]
        public void Level80Mitigations()
        {
            var m = TeaIncomingData.Mitigations;
            Assert.Equal(0.30, m[74].Physical, 3);    // 預警
            Assert.Equal(0.30, m[89].Physical, 3);    // 復仇
            Assert.Equal(0.30, m[747].Magical, 3);    // 暗影牆
            Assert.Equal(0.30, m[1834].Physical, 3);  // 星雲
            Assert.Equal(0.15, m[1840].Magical, 3);   // 石之心
            Assert.Equal(0.15, m[1856].Physical, 3);  // 盾陣
            Assert.Equal(0.10, m[735].Physical, 3);   // 原初的直覺
            Assert.Equal(0.10, m[1232].Physical, 3);  // 心眼
            Assert.Equal(0.10, m[1826].Magical, 3);   // 防守之桑巴（等級 80）
            Assert.Equal(0.10, m[1934].Magical, 3);   // 行吟（等級 80）
            Assert.Equal(0.0, m[1219].Magical, 3);    // 全大赦（等級 80 沒有減傷）
            Assert.True(m[1193].OnSource);
            Assert.True(m[1195].OnSource);
            Assert.True(m[1203].OnSource);
            Assert.Equal(MitigationSpecial.HpFloor, m[810].Special);
            Assert.Equal(MitigationSpecial.HpFloor, m[409].Special);
            Assert.Equal(MitigationSpecial.Invulnerable, m[1836].Special);
        }

        /// <summary>
        /// 坦克三級極限技（終極堡壘 196、大地神的抒情戀歌 863、暗黑之力 864、援護之魂 1931）在減傷表裡是 80%〔攻略〕，套在隊員身上（不是首領）。
        /// P3 神聖審判未減傷約坦克 2.1 倍、非坦克 5 倍血量，執行時讀隊員身上的狀態套用。
        /// 繁中服分支（2026-12-20，P3 審查修正）：只靠容許期間算有的人當作身上還有其中一個（找不到時用 196），四種要一樣，用哪一個結果都相同。
        /// </summary>
        [Fact]
        public void TankLimitBreakMitigates80()
        {
            foreach (ushort status in new ushort[] { 196, 863, 864, 1931 })
            {
                Assert.True(TeaIncomingData.Mitigations.TryGetValue(status, out var entry), "減傷表缺少坦克三級極限技 " + status);
                Assert.Equal(0.80, entry.Physical, 3);
                Assert.Equal(0.80, entry.Magical, 3);
                Assert.False(entry.OnSource);
                Assert.Equal(MitigationSpecial.None, entry.Special);
                Assert.False(TeaIncomingData.ShieldSize.ContainsKey(status));
            }
        }

        [Fact]
        public void ShieldSizesAreAbsoluteAmounts()
        {
            Assert.NotEmpty(TeaIncomingData.ShieldSize);
            foreach (var kv in TeaIncomingData.ShieldSize)
                Assert.True(kv.Value >= 500 && kv.Value <= 60000, "護盾 " + kv.Key + " 的量不像等級 80 的絕對值：" + kv.Value);
            Assert.True(TeaIncomingData.ShieldSize.ContainsKey(1178)); // 至黑之夜
            Assert.True(TeaIncomingData.ShieldSize.ContainsKey(2609)); // 均衡預後
        }

        [Fact]
        public void PlayerHealHasNoTinyAverages()
        {
            Assert.NotEmpty(TeaIncomingData.PlayerHeal);
            foreach (var job in TeaIncomingData.PlayerHeal.Values)
                foreach (var v in job.Values)
                    Assert.True(v >= 100);
        }

        [Fact]
        public void PlansSortedAndInRange()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                // 繁中服分支（2026-12-19）：加上 P2～P4。段落編號改成 P1A 1、P1B 2、P2 3、P3 4、P4 5；
                // P2～P4 先不綁定，HitStarts 可以是空的（有綁定的項目時才要求有出招）；只有 P2 有第二個首領（Target −2＝巡航驅逐者）。
                foreach (var (phase, label, number, min, max, minTarget) in new[]
                {
                    (lineup.P1A, "P1A", 1, -5.0, 200.0, -1),
                    (lineup.P1B, "P1B", 2, -5.0, 40.0, -1),
                    (lineup.P2, "P2", 3, 0.0, P2Length, -2),
                    (lineup.P3, "P3", 4, 0.0, P3Length, -1),
                    (lineup.P4, "P4", 5, 0.0, P4Length, -1),
                })
                {
                    var what = "配置 " + lineup.Name + " " + label;
                    Assert.Equal(number, phase.Number);
                    AssertSorted(phase.Statuses.Select(s => s.At).ToArray(), what + " 狀態");
                    AssertSorted(phase.Casts.Select(c => c.At).ToArray(), what + " 演出");
                    AssertSorted(phase.Heals.Select(h => h.At).ToArray(), what + " 治療");
                    AssertSorted(phase.HitStarts, what + " 出招");
                    Assert.NotEmpty(phase.Statuses);
                    Assert.NotEmpty(phase.Heals);
                    if (label.StartsWith("P1", StringComparison.Ordinal))
                        Assert.NotEmpty(phase.HitStarts);
                    foreach (var s in phase.Statuses)
                    {
                        Assert.InRange(s.At, min, max);
                        Assert.InRange(s.Source, 0, 7);
                        Assert.InRange(s.Target, minTarget, 7);
                        Assert.True(s.Seconds > 0, what + " 狀態秒數不是正的：" + s.Status);
                        Assert.Equal(0, s.Buster);
                        Assert.True(IsKnownStatus(s.Status), what + " 計畫裡的狀態不在減傷表、護盾表或只放圖示的表：" + s.Status);
                        // 放在首領身上的只有雪仇、牽制、昏亂這類（OnSource），或只放圖示的團輔（連環計、背刺、毒盛）。
                        if (s.Target < 0)
                            Assert.True((TeaIncomingData.Mitigations.TryGetValue(s.Status, out var e) && e.OnSource) || TeaIncomingData.RaidBuffStatuses.Contains(s.Status),
                                what + " 首領身上的狀態不是 OnSource 也不是團輔：" + s.Status);
                        Assert.InRange(s.Anchor.Hit, 0, phase.HitStarts.Length);
                    }
                    foreach (var c in phase.Casts)
                    {
                        Assert.InRange(c.At, min, max);
                        Assert.InRange(c.Source, 0, 7);
                        Assert.InRange(c.Target, -1, 7);
                    }
                    foreach (var h in phase.Heals)
                    {
                        Assert.InRange(h.At, min, max);
                        Assert.InRange(h.Source, -1, 7);
                        Assert.InRange(h.Target, 0, 7);
                        Assert.True(h.Amount >= 0);
                        Assert.InRange(h.Anchor.Hit, 0, phase.HitStarts.Length);
                    }
                }
            }
        }

        /// <summary>出招：P1A 第一次是流體擺動（對齊在 11.25），普攻不算；P1B 是四組阿爾法之劍＋超級摧毀者衝擊。</summary>
        [Fact]
        public void HitsAndAutos()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Equal(11.25, lineup.P1A.HitStarts[0], 2);
                // 模擬範圍（限制器減檔 68.69 之前）裡 15 場都是 6 次。
                Assert.Equal(6, lineup.P1A.HitStarts.Count(t => t < TeaP1Data.LimitCutAt));
                foreach (var id in new uint[] { 18808, 18809, 19278 })
                    Assert.Contains(id, lineup.P1A.Autos);
                Assert.Empty(lineup.P1B.Autos);
                Assert.Equal(4, lineup.P1B.HitStarts.Length);
                Assert.All(lineup.P1B.HitStarts, t => Assert.InRange(t, 5, 28.09));
            }
        }

        [Fact]
        public void NoCombinedHots()
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                foreach (var phase in new[] { lineup.P1A, lineup.P1B, lineup.P2, lineup.P3, lineup.P4 })
                    Assert.DoesNotContain(phase.Heals, h => h.Source == -2);
            }
        }

        /// <summary>
        /// 團輔（占卜、技巧舞步、神秘環、鼓勵、連環計、背刺等）與持續回復的狀態只放圖示：不在減傷表、也不是護盾，不影響傷害。
        /// 每組配置在 P2～P4 都有團輔的施放（演出）。背刺是狀態 3254（7.3 的紀錄裡沒有 638）。
        /// </summary>
        [Fact]
        public void RaidBuffsAreNotMitigation()
        {
            Assert.NotEmpty(TeaIncomingData.RaidBuffCasts);
            Assert.NotEmpty(TeaIncomingData.RaidBuffStatuses);
            Assert.NotEmpty(TeaIncomingData.RegenStatuses);
            foreach (var status in TeaIncomingData.RaidBuffStatuses.Concat(TeaIncomingData.RegenStatuses))
            {
                Assert.False(TeaIncomingData.Mitigations.ContainsKey(status), "只放圖示的狀態在減傷表裡：" + status);
                Assert.False(TeaIncomingData.ShieldSize.ContainsKey(status), "只放圖示的狀態在護盾表裡：" + status);
            }
            foreach (ushort status in new ushort[] { 1878, 1822, 2599, 1297, 786, 1185, 141, 2703, 3685, 3887, 3889, 1221, 3254 })
                Assert.Contains(status, TeaIncomingData.RaidBuffStatuses);
            Assert.DoesNotContain((ushort)638, TeaIncomingData.RaidBuffStatuses);
            foreach (uint action in new uint[] { 16552, 16196, 24405, 7520, 3557, 7396, 118, 25801, 34675, 7436, 2258 })
                Assert.Contains(action, TeaIncomingData.RaidBuffCasts);
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                var casts = new[] { lineup.P2, lineup.P3, lineup.P4 }.SelectMany(phase => phase.Casts);
                Assert.Contains(casts, c => TeaIncomingData.RaidBuffCasts.Contains(c.Action));
                var statuses = new[] { lineup.P2, lineup.P3, lineup.P4 }.SelectMany(phase => phase.Statuses);
                Assert.Contains(statuses, s => TeaIncomingData.RaidBuffStatuses.Contains(s.Status));
            }
        }

        [Fact]
        public void AutoPicksMatchingLineup()
        {
            var lineups = TeaIncomingData.Lineups;
            // MT 戰士：第一個 MT 是戰士的是 C。
            Assert.Equal("C", TeaLineups.Auto(lineups, 0, WAR).Name);
            Assert.Equal("A", TeaLineups.Auto(lineups, 0, DRK).Name);
            Assert.Equal("E", TeaLineups.Auto(lineups, 0, GNB).Name);
            Assert.Equal("B", TeaLineups.Auto(lineups, 1, PLD).Name);
            Assert.Equal("B", TeaLineups.Auto(lineups, 2, WHM).Name);
            Assert.Equal("C", TeaLineups.Auto(lineups, 3, SCH).Name);
            Assert.Equal("E", TeaLineups.Auto(lineups, 4, MNK).Name);
            Assert.Equal("E", TeaLineups.Auto(lineups, 7, PCT).Name);
            // 15 場沒有機工與蝰蛇：用 A。
            Assert.Equal("A", TeaLineups.Auto(lineups, 6, MCH).Name);
            Assert.Equal("A", TeaLineups.Auto(lineups, 4, VPR).Name);
            // 位置不對（例如 D1 選坦克）也用 A。
            Assert.Equal("A", TeaLineups.Auto(lineups, 4, WAR).Name);
            Assert.Equal("D", TeaLineups.Find(lineups, "d").Name);
            Assert.Null(TeaLineups.Find(lineups, "F"));
        }

        /// <summary>
        /// 超級跳躍（18506）同一個編號有兩種〔FF Logs〕：P2 與次元斷絕打最遠的人（非坦克約 0.24 倍血量；次元斷絕被跳的是坦克時 2 筆約 0.10），
        /// 時空潛行由 ST 在最東邊引導的那一下坦克約 0.60 倍（14 筆）。以前兩種的樣本合在一起，招式表的坦克用到時空潛行的量，
        /// 次元斷絕被跳的人是坦克時多扣約 6 倍。招式表改成不含時空潛行的樣本，時空潛行另外是 InceptionSuperJump。
        /// </summary>
        [Fact]
        public void SuperJumpSeparatesInceptionBait()
        {
            var jump = TeaIncomingData.Abilities[18506];
            Assert.InRange(jump.NonTank, 0.20, 0.28);
            Assert.InRange(jump.Tank, 0.08, 0.13);
            var bait = TeaIncomingData.InceptionSuperJump;
            Assert.Equal(DamageKind.Physical, bait.Kind);
            Assert.InRange(bait.Tank, 0.55, 0.65);
            // 非坦克沒有樣本〔推論〕＝坦克 × 非坦克÷坦克的比例：非坦克被時空潛行的超級跳躍跳到要吃 1 倍以上的血量。
            Assert.True(bait.NonTank > 1.0, "InceptionSuperJump.NonTank = " + bait.NonTank);
        }

        /// <summary>
        /// 出招前的血量（HpCheckpoints）：P1 沒有；每組配置的 P2～P4 都有，依時間排序、在段落之內，比例在 0～1 之間（NaN＝那一類沒被打到，
        /// 兩類不會都是 NaN），招式都查得到（TryGetAbility）而且不是普攻。淨化射線（P3）每組都有，非坦克那一場結算前至少 0.9（使用者的紀錄幾乎都滿血）。
        /// </summary>
        [Fact]
        public void HpCheckpointsCoverP2ToP4()
        {
            Assert.Empty(TeaIncomingData.HpCheckpoints(null));
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                Assert.Empty(TeaIncomingData.HpCheckpoints(lineup.P1A));
                Assert.Empty(TeaIncomingData.HpCheckpoints(lineup.P1B));
                foreach (var (phase, segment, length) in new[]
                {
                    (lineup.P2, TeaIncomingSegment.P2, P2Length),
                    (lineup.P3, TeaIncomingSegment.P3, P3Length),
                    (lineup.P4, TeaIncomingSegment.P4, P4Length),
                })
                {
                    var what = "配置 " + lineup.Name + " " + segment;
                    var list = TeaIncomingData.HpCheckpoints(phase);
                    Assert.NotEmpty(list);
                    AssertSorted(list.Select(c => c.At).ToArray(), what + " 出招前的血量");
                    foreach (var checkpoint in list)
                    {
                        var at = what + " " + checkpoint.Ability + " @" + checkpoint.At;
                        Assert.InRange(checkpoint.At, 0, length);
                        Assert.False(double.IsNaN(checkpoint.Tank) && double.IsNaN(checkpoint.NonTank), at);
                        if (!double.IsNaN(checkpoint.Tank))
                            Assert.InRange(checkpoint.Tank, 0, 1);
                        if (!double.IsNaN(checkpoint.NonTank))
                            Assert.InRange(checkpoint.NonTank, 0, 1);
                        Assert.True(TeaIncomingChoice.TryGetAbility(segment, checkpoint.Ability, out _), at + " 查不到招式");
                        Assert.DoesNotContain(checkpoint.Ability, phase.Autos);
                    }
                }
                var ray = TeaIncomingData.HpCheckpoints(lineup.P3).Where(c => c.Ability == 19025).ToArray();
                Assert.NotEmpty(ray);
                Assert.All(ray, c => Assert.True(c.NonTank >= 0.9, "配置 " + lineup.Name + " 淨化射線 " + c.NonTank));
            }
        }

        /// <summary>
        /// P3 正義衝擊狂潮：模擬沒開依輸出扣血時固定打 8 下（TeaP3Data.CrashingWaveAt）。紀錄裡殘暴正義號在第 8 下之前倒下的配置
        /// （A 6 下、D 7 下），倒下之後沒有為後面幾下放的減傷、護盾與治療，產生器借用另一組打滿 8 下的配置同一段〔推論〕。
        /// 每組配置在第 7 下之後到第 8 下後一個間隔內，給非坦克的治療合計至少是非坦克血量上限合計的 45%
        /// （第 7、8 下未減傷各約 0.59、0.64 倍血量；借用之前配置 A 只有約 27%）。
        /// </summary>
        [Fact]
        public void P3CrashingWavesHaveHeals()
        {
            var from = TeaP3Data.CrashingWaveAt(7);
            var to = TeaP3Data.CrashingWaveAt(8) + TeaP3Data.CrashingWaveInterval;
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                var healed = lineup.P3.Heals.Where(h => h.Target >= 2 && h.At > from && h.At <= to && h.Ability != TeaIncomingData.RegenerationAbility)
                    .Sum(h => (double)h.Amount);
                var maxHp = Enumerable.Range(2, 6).Sum(slot => lineup.MaxHp[slot]);
                Assert.True(healed >= 0.45 * maxHp, "配置 " + lineup.Name + " 的 P3 在第 7、8 下正義衝擊狂潮之後只補了非坦克血量上限合計的 " + (healed / maxHp).ToString("P0"));
            }
        }
    }
}
