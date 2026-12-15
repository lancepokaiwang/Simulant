// 繁中服分支新增（2026-12-15）：首領傷害（P1）產生的資料的基本檢查。
using System.Linq;
using Simulant.Content.U7a.Data;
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

        [Fact]
        public void PlanStatusesAreKnown()
        {
            Assert.NotEmpty(FruIncomingData.P1Statuses);
            foreach (var s in FruIncomingData.P1Statuses)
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
            AssertSorted(FruIncomingData.P1Statuses.Select(s => s.At).ToArray());
            AssertSorted(FruIncomingData.P1Casts.Select(s => s.At).ToArray());
            AssertSorted(FruIncomingData.P1Heals.Select(s => s.At).ToArray());
        }

        [Fact]
        public void TwoBusterSets()
        {
            Assert.True(FruIncomingData.P1Statuses.Count(s => s.Buster == 1) > 0);
            Assert.True(FruIncomingData.P1Statuses.Count(s => s.Buster == 2) > 0);
            Assert.Equal(new[] { 0, 1 }, FruIncomingData.BusterTarget);
            Assert.Equal(2, FruIncomingData.BusterHitAt.Length);
        }

        [Fact]
        public void BusterSetsAreSingleTargetOnly()
        {
            // 全隊技能（同一施放者、同一狀態、±0.5 秒內也給了別的位置）不標死刑組，留在一般的時間軸。
            var all = FruIncomingData.P1Statuses;
            foreach (var b in all.Where(s => s.Buster != 0))
                Assert.False(all.Any(o => o.Target != b.Target && o.Source == b.Source && o.Status == b.Status && System.Math.Abs(o.At - b.At) <= 0.5),
                    "死刑組裡有全隊技能：狀態 " + b.Status + "，時間 " + b.At);
        }

        [Fact]
        public void NoCombinedHots()
        {
            // FF Logs 的 Combined HoTs 是重複的加總，產生器不收（Source −2 不該出現）。
            Assert.DoesNotContain(FruIncomingData.P1Heals, h => h.Source == -2);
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

        private static void AssertSorted(double[] at)
        {
            for (int i = 1; i < at.Length; i++)
                Assert.True(at[i - 1] <= at[i], "第 " + i + " 筆的時間比前一筆早");
        }
    }
}
