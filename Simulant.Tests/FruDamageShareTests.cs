using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class FruDamageShareTests
    {
        [Fact]
        public void 永久冰晶的全隊傷害不含蓋婭且加上蓋婭的五成剛好打倒()
        {
            // 蓋婭的碎冰擊固定打血量上限的 50%（九場紀錄），由 P24 自己演出，不在全隊的累計傷害裡。
            var veil = FruDamageData.IceVeil;
            var party = FruDamageShare.Total(veil, veil.LogEndsAt + 10);
            Assert.True(party < veil.MaxHp);
            Assert.True(party + veil.MaxHp * 0.5 >= veil.MaxHp);
        }

        [Fact]
        public void 照紀錄每半秒扣血到紀錄結束時血量剛好歸零()
        {
            // 2026-12-12 示範模式全程：P1 首領顯示 0.0% 卻沒有被打倒。分段扣的浮點誤差會留下比 1 點還少的血量。
            // 只測紀錄裡被打倒的目標（P2 希瓦、P3 在紀錄裡血量沒有歸零就換階段）。
            foreach (var target in new[] { FruDamageData.P1, FruDamageData.P4Usurper, FruDamageData.P4Oracle, FruDamageData.P5 })
            {
                for (var start = 0.0; start < 0.5; start += 0.0137)
                {
                    var hp = FruDamageShare.Subtract(target.MaxHp, FruDamageShare.Total(target, start));
                    var from = start;
                    for (var now = start + 0.5; now < target.LogEndsAt + 10; now += 0.5 + start / 50)
                    {
                        hp = FruDamageShare.Subtract(hp, FruDamageShare.Total(target, now) - FruDamageShare.Total(target, from));
                        from = now;
                    }
                    Assert.Equal(0, hp);
                }
            }
        }

        [Fact]
        public void 扣到剩不到一點血就算歸零()
        {
            Assert.Equal(0, FruDamageShare.Subtract(100, 99.6));
            Assert.Equal(0, FruDamageShare.Subtract(100, 150));
            Assert.Equal(2, FruDamageShare.Subtract(100, 98), 6);
            Assert.Equal(100, FruDamageShare.Subtract(100, -5));
        }

        [Fact]
        public void 打倒的首領累計傷害等於血量上限()
        {
            foreach (var target in new[] { FruDamageData.P1, FruDamageData.P4Usurper, FruDamageData.P4Oracle, FruDamageData.P5 })
            {
                Assert.Equal(0, FruDamageShare.Total(target, 0));
                Assert.Equal(target.MaxHp, FruDamageShare.Total(target, target.LogEndsAt + 10), 0);
            }
        }

        [Fact]
        public void 累計傷害不會減少且直接傷害不超過全隊()
        {
            foreach (var target in FruDamageShare.All)
            {
                for (var i = 1; i < target.Total.Length; i++)
                    Assert.True(target.Total[i] >= target.Total[i - 1]);
                for (var slot = 0; slot < 8; slot++)
                {
                    Assert.Equal(target.Total.Length, target.Direct[slot].Length);
                    for (var i = 1; i < target.Direct[slot].Length; i++)
                        Assert.True(target.Direct[slot][i] >= target.Direct[slot][i - 1]);
                }
                var direct = Enumerable.Range(0, 8).Sum(slot => (double)target.Direct[slot].Last());
                Assert.True(direct <= target.Total.Last());
            }
        }

        [Fact]
        public void 自動扣的加上練習者的份等於全隊()
        {
            var target = FruDamageData.P3;
            for (var time = 0.0; time < target.LogEndsAt; time += 7.3)
                for (var slot = 0; slot < 8; slot++)
                    Assert.Equal(FruDamageShare.Total(target, time),
                        FruDamageShare.Scripted(target, slot, time) + FruDamageShare.Direct(target, slot, time), 3);
            Assert.Equal(FruDamageShare.Total(target, 50), FruDamageShare.Scripted(target, -1, 50), 3);
        }

        [Fact]
        public void 首領消失的時段打不到()
        {
            // 紀錄裡絕命戰士在 35.6 到 80.8 秒消失。
            Assert.True(FruDamageShare.Hittable(FruDamageData.P1, 20));
            Assert.False(FruDamageShare.Hittable(FruDamageData.P1, 55));
            Assert.True(FruDamageShare.Hittable(FruDamageData.P1, 100));
            Assert.True(FruDamageShare.Hittable(FruDamageData.P1, FruDamageData.P1.LogEndsAt + 30));
        }

        [Fact]
        public void 職業不在紀錄裡時用位置的平均()
        {
            const uint blueMage = 36;
            Assert.False(FruDamageData.ActionDamage.ContainsKey(blueMage));
            Assert.Equal((uint)FruDamageData.SlotAverage[0], FruDamageShare.DamageFor(blueMage, 0, 7));
            var samurai = FruDamageData.ActionDamage[34];
            var action = samurai.Keys.First();
            Assert.Equal((uint)samurai[action], FruDamageShare.DamageFor(34, 4, action));
            Assert.Equal((uint)FruDamageData.JobAverage[34], FruDamageShare.DamageFor(34, 4, 0xFFFFFF));
        }
    }
}
