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
        public void 永久冰晶練習者少打一些時碎冰擊後隊伍在無盡冰河讀完前補完()
        {
            // 2026-12-16 使用者回報（ST 暗騎，P2-4 單獨）：直接傷害 145416，紀錄同位置 174584；碎冰擊後剩 0.0～1.0% 卻判定全滅。
            // 模擬時間：碎冰擊命中 74.84、無盡冰河讀完 76.75，紀錄時間比模擬多約 1.3 秒（模擬的光水晶比紀錄早倒，見 StartIceVeilHealth）。
            var veil = FruDamageData.IceVeil;
            const double shortfall = 174584 - 145416;
            var gaiaHit = veil.MaxHp * 0.5;
            // 最壞情況：碎冰擊剛好在紀錄結束那一刻命中，之後只剩 1.9 秒。
            var beforeEnrage = FruDamageShare.Total(veil, veil.LogEndsAt + 1.9) - shortfall + gaiaHit;
            Assert.True(beforeEnrage >= veil.MaxHp);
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
        public void 打倒的首領累計傷害在紀錄結束時等於血量上限()
        {
            // 2026-12-14：終值放在紀錄結束的時間（LogEndsAt），不是最後一格的邊界（P1 原本要到 160 秒才扣完，紀錄是 156.55 秒）。
            foreach (var target in new[] { FruDamageData.P1, FruDamageData.P4Usurper, FruDamageData.P4Oracle, FruDamageData.P5 })
            {
                Assert.Equal(0, FruDamageShare.Total(target, 0));
                Assert.Equal(target.MaxHp, FruDamageShare.Total(target, target.LogEndsAt), 0);
                Assert.True(FruDamageShare.Total(target, target.LogEndsAt - 0.5) < target.MaxHp);
                for (var slot = 0; slot < 8; slot++)
                    Assert.Equal(target.Direct[slot].Last(), FruDamageShare.Direct(target, slot, target.LogEndsAt), 3);
            }
        }

        [Fact]
        public void 紀錄的首領倒下後模擬隊員照倒下前的速度繼續打()
        {
            // 2026-12-14 使用者要求：練習者的份不夠時首領晚一點倒（同實戰），不是紀錄一結束其他人就停手。
            // 2026-12-16：永久冰晶（紀錄裡被蓋婭的碎冰擊打碎）也延續，否則碎冰擊後只剩練習者在打（使用者回報剩 0～1% 還是全滅）。
            foreach (var target in new[] { FruDamageData.P1, FruDamageData.P4Usurper, FruDamageData.P4Oracle, FruDamageData.P5, FruDamageData.IceVeil })
            {
                Assert.True(target.TailTotal > 0);
                Assert.True(target.TailDirect.Sum() <= target.TailTotal);
                Assert.Equal(4 * target.TailTotal, FruDamageShare.Total(target, target.LogEndsAt + 4) - FruDamageShare.Total(target, target.LogEndsAt), 3);
                for (var slot = 0; slot < 8; slot++)
                    Assert.Equal(4 * target.TailDirect[slot],
                        FruDamageShare.Direct(target, slot, target.LogEndsAt + 4) - FruDamageShare.Direct(target, slot, target.LogEndsAt), 3);
            }
            // 沒有被打倒的不延續：P2 冰巫女、P3 換階段時還有血。
            foreach (var target in new[] { FruDamageData.P2, FruDamageData.P3 })
            {
                Assert.Equal(0, target.TailTotal);
                Assert.Equal(FruDamageShare.Total(target, target.LogEndsAt), FruDamageShare.Total(target, target.LogEndsAt + 10), 3);
            }
        }

        [Fact]
        public void P1的ST打到九成五也能在狂暴讀完前打倒()
        {
            // 2026-12-14 ST 回報：打到紀錄的 94～96%，原本模擬隊員在紀錄的 156.55 秒後停手，首領剩 0.4～0.6% 全滅。
            // 首領的血量＝上限 −（全隊 − ST 的直接傷害）− ST 自己打的；照 BossHealth.Drain 的算法（沒有人陣亡、沒有減益）。
            var p1 = FruDamageData.P1;
            double LeftAt(double time, double share)
                => p1.MaxHp - (FruDamageShare.Total(p1, time) - FruDamageShare.Direct(p1, 1, time)) - share * FruDamageShare.Direct(p1, 1, p1.LogEndsAt);
            var enrageEnds = P1Schedule.EnrageAt + P1Schedule.EnrageCast;
            Assert.True(LeftAt(enrageEnds, 0.95) <= 0);
            Assert.True(LeftAt(p1.LogEndsAt, 0.95) > 0);
            // 太少還是打不倒：ST 只打到六成。
            Assert.True(LeftAt(enrageEnds, 0.6) > 0);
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
        public void 開怪前兩秒內的命中算得到且紀錄的傷害還沒開始()
        {
            // P1 完整從開怪前 2 秒開始扣血（倒數詠唱的第一發）：這時打得到，但模擬隊員還沒有傷害。
            foreach (var time in new[] { -2.0, -0.5 })
            {
                Assert.True(FruDamageShare.Hittable(FruDamageData.P1, time));
                Assert.Equal(0, FruDamageShare.Total(FruDamageData.P1, time));
                for (var slot = 0; slot < 8; slot++)
                    Assert.Equal(0, FruDamageShare.Direct(FruDamageData.P1, slot, time));
            }
        }

        [Fact]
        public void 職業不在紀錄裡時用位置的平均()
        {
            const uint blueMage = 36;
            Assert.False(FruDamageData.ActionDamage.ContainsKey(blueMage));
            Assert.Equal((uint)FruDamageData.SlotAverage[0], FruDamageShare.DamageFor(FruDamageData.P1, blueMage, 0, 7));
            var samurai = FruDamageData.ActionDamage[34];
            var action = samurai.Keys.First(key => !FruDamageData.P1.ActionDamage[34].ContainsKey(key));
            Assert.Equal((uint)samurai[action], FruDamageShare.DamageFor(FruDamageData.P1, 34, 4, action));
            Assert.Equal((uint)FruDamageData.JobAverage[34], FruDamageShare.DamageFor(FruDamageData.P1, 34, 4, 0xFFFFFF));
        }

        [Fact]
        public void 每一下先用同一個首領的平均()
        {
            // 2026-12-14 ST 回報 P1 傷害永遠不達標：全部首領合計的平均比 P1 低，照抄紀錄那位騎士的 109 下只算到 96.5%。
            // 悔罪（0x6493）在 P1 是團輔期間用的，同一個首領的平均要比全部首領合計高。
            const uint paladin = 19, expiacion = 0x6493;
            var p1 = FruDamageData.P1.ActionDamage[paladin][expiacion];
            Assert.True(p1 > FruDamageData.ActionDamage[paladin][expiacion]);
            Assert.Equal((uint)p1, FruDamageShare.DamageFor(FruDamageData.P1, paladin, 1, expiacion));
            // 沒有指定首領時（不在任何階段）照全部首領合計。
            Assert.Equal((uint)FruDamageData.ActionDamage[paladin][expiacion], FruDamageShare.DamageFor(null, paladin, 1, expiacion));
        }

        [Fact]
        public void 每個首領都有各職業的技能平均()
        {
            foreach (var target in FruDamageShare.All)
            {
                Assert.NotNull(target.ActionDamage);
                Assert.True(target.ActionDamage.Count >= 8);
                foreach (var job in target.ActionDamage)
                    Assert.True(FruDamageData.ActionDamage.ContainsKey(job.Key));
            }
        }
    }
}
