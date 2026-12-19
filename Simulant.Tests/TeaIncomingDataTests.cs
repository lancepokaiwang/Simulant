// 繁中服分支新增（2026-12-19）：絕亞首領傷害（P1）產生的資料的基本檢查。資料由 tools/fflogs/gen_tea_incoming.py 產生。
using System;
using System.Linq;
using Simulant.Content.U5a.Data;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingDataTests
    {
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
                foreach (var (phase, label, min, max) in new[]
                {
                    (lineup.P1A, "P1A", -5.0, 200.0),
                    (lineup.P1B, "P1B", -5.0, 40.0),
                })
                {
                    var what = "配置 " + lineup.Name + " " + label;
                    Assert.Equal(1, phase.Number);
                    AssertSorted(phase.Statuses.Select(s => s.At).ToArray(), what + " 狀態");
                    AssertSorted(phase.Casts.Select(c => c.At).ToArray(), what + " 演出");
                    AssertSorted(phase.Heals.Select(h => h.At).ToArray(), what + " 治療");
                    AssertSorted(phase.HitStarts, what + " 出招");
                    Assert.NotEmpty(phase.Statuses);
                    Assert.NotEmpty(phase.Heals);
                    Assert.NotEmpty(phase.HitStarts);
                    foreach (var s in phase.Statuses)
                    {
                        Assert.InRange(s.At, min, max);
                        Assert.InRange(s.Source, 0, 7);
                        Assert.InRange(s.Target, -1, 7);
                        Assert.True(s.Seconds > 0, what + " 狀態秒數不是正的：" + s.Status);
                        Assert.Equal(0, s.Buster);
                        Assert.True(TeaIncomingData.Mitigations.ContainsKey(s.Status) || TeaIncomingData.ShieldSize.ContainsKey(s.Status),
                            what + " 計畫裡的狀態不在減傷表或護盾表：" + s.Status);
                        // 放在首領身上的只有雪仇、牽制、昏亂這類（OnSource）。
                        if (s.Target == -1)
                            Assert.True(TeaIncomingData.Mitigations.TryGetValue(s.Status, out var e) && e.OnSource, what + " 首領身上的狀態不是 OnSource：" + s.Status);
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
                Assert.DoesNotContain(lineup.P1A.Heals, h => h.Source == -2);
                Assert.DoesNotContain(lineup.P1B.Heals, h => h.Source == -2);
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
    }
}
