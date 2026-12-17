// 繁中服分支新增（2026-12-15）：首領傷害產生的資料的基本檢查（P1～P5 階段表，2026-12-15 延伸）。
using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests
{
    public class FruIncomingDataTests
    {
        // P1 會用到的招式（實作計畫 Task 2 的清單）；40159 和 40160 至少要有一個，出血另外看 BleedAbility。
        private static readonly uint[] P1Abilities =
        {
            40116, 40145, 40147, 40149, 40167, 40168, 40169, 40170, 40156, 40142, 40143, 40124, 40125, 40126, 40135,
        };

        [Fact]
        public void MaxHpLooksRight()
        {
            var hp = FruIncomingData.MaxHp;
            Assert.Equal(8, hp.Length);
            Assert.True(hp[0] > 200000);
            Assert.True(hp[1] > 200000);
            for (int i = 2; i < 8; i++)
                Assert.InRange(hp[i], 120000, 200000);
        }

        [Fact]
        public void AllP1AbilitiesPresent()
        {
            foreach (uint id in P1Abilities)
                Assert.True(FruIncomingData.Abilities.ContainsKey(id), "缺少招式 " + id);
            Assert.True(FruIncomingData.Abilities.ContainsKey(40159) || FruIncomingData.Abilities.ContainsKey(40160));
            Assert.True(FruIncomingData.Abilities.ContainsKey(FruIncomingData.BleedAbility));
            foreach (var a in FruIncomingData.Abilities.Values)
            {
                Assert.True(a.NonTank > 0);
                Assert.True(a.Tank > 0);
            }
        }

        /// <summary>死亡輪迴：坦克單吃比和隊員一起吃痛得多；只有坦克時依坦克人數平分；其他招式不分開（2026-12-15）。</summary>
        [Fact]
        public void AkhMornTankRatioDependsOnGroup()
        {
            foreach (uint id in new uint[] { 40248, 40303 })
            {
                var a = FruIncomingData.Abilities[id];
                Assert.False(double.IsNaN(a.TankWithParty));
                Assert.InRange(a.TankRatio(false, 1), 0.6, 0.9);
                Assert.InRange(a.TankRatio(true, 1), 0.05, 0.2);
                Assert.Equal(a.Tank / 2, a.TankRatio(false, 2), 6);
            }
            var others = FruIncomingData.Abilities.Where(kv => kv.Key != 40248 && kv.Key != 40303).Select(kv => kv.Value).ToArray();
            Assert.All(others, a => Assert.True(double.IsNaN(a.TankWithParty)));
            Assert.All(others, a => Assert.Equal(a.Tank, a.TankRatio(true, 2)));
        }

        /// <summary>
        /// 真夜舞蹈（最近）40285：沒有受傷加重的坦克吃到約 1.2 倍血量（FF Logs 換手吃第二下的 6 筆），不是一擊必死；
        /// 同一個坦克帶著第一下的物理受傷加重（2940）再吃就超過血量，要開無敵（2026-12-16 使用者回報 ST 吃到 860 萬）。
        /// </summary>
        [Fact]
        public void SomberDanceSecondHitIsANormalTankBuster()
        {
            var second = FruIncomingData.Abilities[40285];
            Assert.Equal(DamageKind.Physical, second.Kind);
            Assert.InRange(second.Tank, 1.0, 1.5);
            var vuln = FruIncomingData.Mitigations[2940];
            Assert.True(second.Tank * (1 - vuln.Physical) > 2.5);
        }

        [Fact]
        public void PlanStatusesAreKnown()
        {
            Assert.NotEmpty(FruIncomingData.P1.Statuses);
            foreach (var s in FruIncomingData.P1.Statuses)
                Assert.True(FruIncomingData.Mitigations.ContainsKey(s.Status) || FruIncomingData.ShieldSize.ContainsKey(s.Status),
                    "計畫裡的狀態不在減傷表或護盾表：" + s.Status);
        }

        [Fact]
        public void ShieldSizesAreAbsoluteAmounts()
        {
            // 護盾量是紀錄的血量（絕對值，p90），不是比例。
            Assert.NotEmpty(FruIncomingData.ShieldSize);
            foreach (var kv in FruIncomingData.ShieldSize)
                Assert.True(kv.Value >= 1000 && kv.Value <= 200000, "護盾 " + kv.Key + " 的量不像絕對值：" + kv.Value);
        }

        [Fact]
        public void PlansSorted()
        {
            AssertSorted(FruIncomingData.P1.Statuses.Select(s => s.At).ToArray());
            AssertSorted(FruIncomingData.P1.Casts.Select(s => s.At).ToArray());
            AssertSorted(FruIncomingData.P1.Heals.Select(s => s.At).ToArray());
        }

        [Fact]
        public void TwoBusterSets()
        {
            Assert.True(FruIncomingData.P1.Statuses.Count(s => s.Buster == 1) > 0);
            Assert.True(FruIncomingData.P1.Statuses.Count(s => s.Buster == 2) > 0);
            Assert.Equal(new[] { 0, 1 }, FruIncomingData.BusterTarget);
            Assert.Equal(2, FruIncomingData.BusterHitAt.Length);
        }

        [Fact]
        public void BusterSetsAreSingleTargetOnly()
        {
            // 全隊技能（同一施放者、同一狀態、±0.5 秒內也給了別的位置）不標死刑組，留在一般的時間軸。
            var all = FruIncomingData.P1.Statuses;
            foreach (var b in all.Where(s => s.Buster != 0))
                Assert.False(all.Any(o => o.Target != b.Target && o.Source == b.Source && o.Status == b.Status && System.Math.Abs(o.At - b.At) <= 0.5),
                    "死刑組裡有全隊技能：狀態 " + b.Status + "，時間 " + b.At);
        }

        [Fact]
        public void NoCombinedHots()
        {
            // FF Logs 的 Combined HoTs 是重複的加總，產生器不收（Source −2 不該出現）。
            Assert.DoesNotContain(FruIncomingData.P1.Heals, h => h.Source == -2);
        }

        [Fact]
        public void PlayerHealHasNoTinyAverages()
        {
            foreach (var job in FruIncomingData.PlayerHeal.Values)
                foreach (double v in job.Values)
                    Assert.True(v >= 100);
        }

        [Fact]
        public void BleedHasFiveTicks()
        {
            Assert.Equal(5, FruIncomingData.BleedOffsets.Length);
            foreach (double t in FruIncomingData.BleedOffsets)
                Assert.InRange(t, 0, 16);
        }

        [Fact]
        public void FivePhases()
        {
            for (var n = 1; n <= 5; n++)
            {
                Assert.NotNull(FruIncomingData.Phase(n));
                Assert.Equal(n, FruIncomingData.Phase(n).Number);
            }
            Assert.Null(FruIncomingData.Phase(0));
            Assert.Null(FruIncomingData.Phase(6));
        }

        [Fact]
        public void SecondBossOnlyInP4()
        {
            // Target −2＝第二個首領，只有 P4 的暗之巫女（17835）。
            for (var n = 1; n <= 5; n++)
                Assert.Equal(n == 4, FruIncomingData.Phase(n).Statuses.Any(s => s.Target == -2));
        }

        [Fact]
        public void PhasePlansSortedAndInRange()
        {
            for (var n = 1; n <= 5; n++)
            {
                var phase = FruIncomingData.Phase(n);
                AssertSorted(phase.Statuses.Select(s => s.At).ToArray());
                AssertSorted(phase.Casts.Select(s => s.At).ToArray());
                AssertSorted(phase.Heals.Select(s => s.At).ToArray());
                AssertSorted(phase.HitStarts);
                foreach (var s in phase.Statuses)
                {
                    Assert.InRange(s.Target, -2, 7);
                    Assert.InRange(s.Source, 0, 7);
                    Assert.True(s.At >= 0, "P" + n + " 的狀態時間小於 0：" + s.At);
                    Assert.True(FruIncomingData.Mitigations.ContainsKey(s.Status) || FruIncomingData.ShieldSize.ContainsKey(s.Status),
                        "P" + n + " 計畫裡的狀態不在減傷表或護盾表：" + s.Status);
                }
                foreach (var c in phase.Casts)
                {
                    Assert.InRange(c.Source, 0, 7);
                    Assert.InRange(c.Target, -1, 7);
                }
                foreach (var h in phase.Heals)
                {
                    Assert.InRange(h.Source, -1, 7);
                    Assert.InRange(h.Target, 0, 7);
                }
                // 死刑組（Buster）只在 P1。
                if (n != 1)
                    Assert.DoesNotContain(phase.Statuses, s => s.Buster != 0);
            }
        }

        [Fact]
        public void EveryPhaseHasHitsAndAutos()
        {
            for (var n = 1; n <= 5; n++)
            {
                var phase = FruIncomingData.Phase(n);
                Assert.True(phase.HitStarts.Length > 0, "P" + n + " 沒有出招");
                Assert.True(phase.Autos.Length > 0, "P" + n + " 沒有普攻");
                Assert.NotEmpty(phase.Statuses);
                Assert.NotEmpty(phase.Heals);
                foreach (var auto in phase.Autos)
                    Assert.True(FruIncomingData.Abilities.ContainsKey(auto), "P" + n + " 的普攻不在招式表：" + auto);
            }
        }

        [Fact]
        public void P1AutoIsFatebreakerAttack()
        {
            Assert.Contains(40116u, FruIncomingData.P1.Autos);
        }

        [Fact]
        public void HitGapsInRange()
        {
            // P1 固定 1.0（用使用者的日誌核對過）；其他階段由產生器從紀錄的間隔算出來，要在合理的範圍。
            Assert.Equal(1.0, FruIncomingData.P1.HitGap);
            for (var n = 1; n <= 5; n++)
                Assert.InRange(FruIncomingData.Phase(n).HitGap, 0.5, 3.0);
        }

        [Fact]
        public void VulnerabilitiesAreNegative()
        {
            // 易傷（P2 的 4162、P4 的 2940）在減傷表裡是負的比例（−1.00＝×2），只影響物理。
            foreach (ushort id in new ushort[] { 4162, 2940 })
            {
                Assert.True(FruIncomingData.Mitigations.ContainsKey(id), "減傷表沒有易傷 " + id);
                Assert.True(FruIncomingData.Mitigations[id].Physical < 0, "易傷 " + id + " 的物理不是負的");
            }
        }

        [Fact]
        public void P1HitsMatchUserLogs()
        {
            // P1 的出招 16 次（2026-12-15 用使用者的兩場日誌核對，見開發說明 09〈計畫項目綁在首領出招上〉）。
            Assert.Equal(16, FruIncomingData.P1.HitStarts.Length);
        }

        [Fact]
        public void AnchoredItemsPointAtExistingHits()
        {
            for (var n = 1; n <= 5; n++)
            {
                var phase = FruIncomingData.Phase(n);
                foreach (var s in phase.Statuses)
                    Assert.InRange(s.Anchor.Hit, 0, phase.HitStarts.Length);
                foreach (var h in phase.Heals)
                    Assert.InRange(h.Anchor.Hit, 0, phase.HitStarts.Length);
            }
        }

        private static void AssertSorted(double[] at)
        {
            for (int i = 1; i < at.Length; i++)
                Assert.True(at[i - 1] <= at[i], "第 " + i + " 筆的時間比前一筆早");
        }
    }
}
