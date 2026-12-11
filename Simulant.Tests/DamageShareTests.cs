using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class DamageShareTests
    {
        private const double End = 610;

        [Fact]
        public void 全隊對首領的累計傷害等於首領的總血量()
        {
            Assert.Equal(0, DamageShare.BossTotal(0));
            Assert.InRange(DamageShare.BossTotal(End), DamageLogData.BossMaxHp - 8.0, DamageLogData.BossMaxHp + 8.0);
            Assert.InRange(DamageShare.BossTotal(End + 100), DamageLogData.BossMaxHp - 8.0, DamageLogData.BossMaxHp + 8.0);
        }

        [Fact]
        public void 累計傷害不會減少()
        {
            for (var slot = 0; slot < 8; slot++)
                for (var time = 0.0; time < End; time += 2.5)
                {
                    Assert.True(DamageShare.BossDirect(slot, time + 2.5) >= DamageShare.BossDirect(slot, time));
                    Assert.True(DamageShare.BossAuto(slot, time + 2.5) >= DamageShare.BossAuto(slot, time));
                }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(7)]
        public void 自動扣的部分加上練習者要打的部分等於全隊的傷害(int self)
        {
            foreach (var time in new[] { 30.0, 131.0, 400.0, End })
                Assert.Equal(DamageShare.BossTotal(time), DamageShare.BossScripted(self, time) + DamageShare.BossDirect(self, time), 3);
        }

        [Fact]
        public void 兩個時間點之間用內插()
        {
            var a = DamageLogData.BossDirect[4][10];
            var b = DamageLogData.BossDirect[4][11];
            Assert.Equal((a + b) / 2.0, DamageShare.BossDirect(4, 10.5 * DamageLogData.BucketSeconds), 3);
        }

        [Fact]
        public void 小怪階段與個人場地期間首領打不到()
        {
            Assert.True(DamageShare.BossHittable(100));
            Assert.False(DamageShare.BossHittable(222));
            Assert.False(DamageShare.BossHittable(285));
            Assert.True(DamageShare.BossHittable(330));
        }

        [Fact]
        public void 記錄檔結束之後首領一直打得到()
        {
            // 練習者還沒打完自己的份時會繼續打到狂暴（約 670 秒）。
            Assert.Equal(610, DamageShare.LogEndsAt);
            foreach (var time in new[] { 606.0, 610.0, 616.0, 640.0, 669.0 })
                Assert.True(DamageShare.BossHittable(time));
        }

        [Fact]
        public void 技能傷害依序查技能_職業平均_位置平均()
        {
            var job = DamageLogData.ActionDamage.Keys.First();
            var action = DamageLogData.ActionDamage[job].Keys.First();
            Assert.Equal((uint)DamageLogData.ActionDamage[job][action], DamageShare.DamageFor(job, 0, action));
            Assert.Equal((uint)DamageLogData.JobAverage[job], DamageShare.DamageFor(job, 0, 0xFFFFFF));
            Assert.Equal((uint)DamageLogData.SlotAverage[5], DamageShare.DamageFor(0xFFFF, 5, action));
        }

        [Fact]
        public void 每個職業都有平均傷害()
        {
            foreach (var job in DamageLogData.ActionDamage.Keys)
                Assert.True(DamageLogData.JobAverage[job] > 0);
            Assert.Equal(8, DamageLogData.SlotAverage.Length);
            Assert.All(DamageLogData.SlotAverage, value => Assert.True(value > 0));
        }

        [Fact]
        public void 小怪的傷害比例加起來是全部血量()
        {
            Assert.Equal(10, DamageShare.AddCount);
            var direct = Enumerable.Range(0, 8).Sum(slot => DamageShare.AddPlayerShare(slot));
            var auto = DamageLogData.AddAuto.SelectMany(wave => wave).Sum(add => add.Sum(value => (double)value))
                / (DamageShare.AddCount * (double)DamageLogData.AddMaxHp);
            Assert.InRange(direct + auto, 0.9999, 1.0001);
            for (var slot = 0; slot < 8; slot++)
                Assert.InRange(DamageShare.AddPlayerShare(slot), 0.05, 0.25);
        }

        [Fact]
        public void 計量槽全滿的時間由記錄檔的速度推算()
        {
            Assert.Equal(0, NeutronData.GaugeAt(NeutronData.GaugeStartsAt - 1));
            Assert.InRange(NeutronData.GaugeAt(NeutronData.GaugeStartsAt + 42.99), 85.5, 86.5);
            Assert.Equal(100, NeutronData.GaugeAt(NeutronData.GaugeFullAt + 5));
            Assert.InRange(NeutronData.GaugeFullAt, 69.0, 69.2);
            Assert.True(NeutronData.GaugeFullAt > NeutronData.EndsAt);
        }
    }
}
