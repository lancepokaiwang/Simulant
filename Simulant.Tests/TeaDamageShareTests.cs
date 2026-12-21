using Simulant.Content.U5a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class TeaDamageShareTests
    {
        [Fact]
        public void TwoBossEnrageDoesNotUseEitherLogOrTheScheduledP3Start()
        {
            var phase = new TeaP2Data.Finale();
            Assert.True(phase.CanTornado);
            foreach (var at in new[] {170.92, 172.92, 173.32, 174.22, 176.22, 177.74, 181.85, 185.97})
            {
                Assert.False(phase.TryStart(at));
                Assert.False(phase.TryWipe(at));
                Assert.False(phase.BothDown);
            }
            Assert.True(phase.TryStart(185.98));
            Assert.False(phase.CanTornado);
            Assert.False(phase.TryWipe(193.67));
            Assert.True(phase.TryWipe(193.68));
            Assert.False(phase.TryWipe(193.69));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void EitherSurvivorKeepsTheRunningCastWhenOtherBossDies(bool bruteFirst)
        {
            var phase = new TeaP2Data.Finale();
            Assert.True(phase.TryStart(185.98));
            phase.Defeat(bruteFirst, 187);
            Assert.False(phase.TryStart(188.25));
            Assert.True(phase.TryWipe(193.68));
            phase.Defeat(!bruteFirst, 194);
            Assert.False(phase.BothDown);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void LastBossCanDieDuringItsOwnCastAndShiftP3(bool bruteFirst)
        {
            var phase = new TeaP2Data.Finale();
            phase.Defeat(bruteFirst, 180);
            Assert.False(phase.TryStart(181.24));
            Assert.True(phase.TryStart(181.25));
            Assert.False(phase.TryWipe(188.94));
            phase.Defeat(!bruteFirst, 188.94);
            Assert.True(phase.BothDown);
            Assert.False(phase.TryWipe(188.96));
            Assert.Equal(188.94 + 7.50, TeaSchedule.P3 - TeaSchedule.P2 + phase.Shift, 5);
            Assert.True(TeaP2Data.CanExitP2Boss(true, 189.94 - phase.Shift));
        }

        [Fact]
        public void SecondWhirlwindFinishesBeforeSurvivingCruiseStartsEnrage()
        {
            var phase = new TeaP2Data.Finale();
            phase.Defeat(true, 174.22);
            Assert.True(phase.CanTornado);
            Assert.False(phase.TryStart(175.47));
            Assert.True(phase.TryStart(177.74));
            Assert.False(phase.TryWipe(185.43));
            Assert.True(phase.TryWipe(185.44));
        }

        [Fact]
        public void RecordedClearAndLastMomentClearCancelPendingChecks()
        {
            var phase = new TeaP2Data.Finale();
            phase.Defeat(false, 172.57);
            Assert.True(phase.TryStart(173.82));
            phase.Defeat(true, 174.35);
            Assert.Equal(0, phase.Shift);
            Assert.False(phase.TryWipe(181.52));
            Assert.False(phase.TryStart(185.98));
            var late = new TeaP2Data.Finale();
            late.Defeat(true, 185.9);
            Assert.True(late.TryStart(185.98));
            late.Defeat(false, 193.67);
            Assert.False(late.TryWipe(193.68));
            Assert.True(late.BothDown);
        }

        [Fact]
        public void CruiseWith520HpGetsRealNpcDamageAfterRecordedOutputEnds()
        {
            var cc = TeaDamageData.CruiseChaser;
            Assert.Equal(170.92, cc.LogEndsAt);
            Assert.Equal(TeaDamageShare.Total(cc, 170.92), TeaDamageShare.Total(cc, 173.32));
            double Npcs(double from, double to) => Enumerable.Range(0, 8)
                .Sum(i => TeaDamageShare.ContinuedDirect(cc, i, 0, from, to, 1));
            Assert.Equal(0, Npcs(169, 170.92));
            Assert.True(Npcs(170.92, 171.42) > 520);
            Assert.Equal(Npcs(170.92, 173.32), Npcs(170.70, 171.42) + Npcs(171.42, 173.32), 6);
        }

        [Fact]
        public void ContinuedDamageHonoursDeathsDamageDownAndPlayerControl()
        {
            foreach (var target in All)
            {
                var start = target.RecordedThrough;
                double Hit(int slot, int self, double factor)
                    => TeaDamageShare.ContinuedDirect(target, slot, self, start, start + 1, factor);
                Assert.True(Enumerable.Range(0, 8).Sum(i => Hit(i, -1, 1)) > 0);
                for (int slot = 0; slot < 8; slot++)
                {
                    Assert.Equal(0, Hit(slot, slot, 1));
                    Assert.Equal(0, Hit(slot, -1, 0));
                    Assert.Equal(0.1 * Hit(slot, -1, 1), Hit(slot, -1, 0.1), 6);
                }
            }
        }

        private static readonly TeaDamageTarget[] All =
        {
            TeaDamageData.LivingLiquid, TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser, TeaDamageData.AlexanderPrime,
            TeaDamageData.BruteJusticeP3, TeaDamageData.CruiseChaserP3, TeaDamageData.PerfectAlexanderLog, TeaDamageData.PerfectAlexander
        };

        [Fact]
        public void Cumulative_damage_never_decreases()
        {
            foreach (var target in All)
            {
                Assert.True(target.Total.Zip(target.Total.Skip(1), (a, b) => b >= a).All(x => x), target.Key);
                foreach (var slot in target.Direct)
                    Assert.True(slot.Zip(slot.Skip(1), (a, b) => b >= a).All(x => x), target.Key);
            }
        }

        [Fact]
        public void Every_slot_has_data_and_direct_damage_fits_in_total()
        {
            foreach (var target in All)
            {
                Assert.Equal(8, target.Direct.Length);
                // 直接傷害加總不會超過全隊的總傷害太多（血量更新與命中的時間差、最後一擊的溢傷）。
                Assert.InRange(TeaDamageShare.DirectShare(target), 0.5, 1.05);
            }
        }

        [Fact]
        public void Bosses_killed_in_the_log_reach_zero()
        {
            // 〔記錄檔〕P2 的兩隻、P3 的至尊亞歷山大打到見底；P4 完美亞歷山大在時間切時還剩約 1.3%（不勾依輸出扣血時照這個播放）。
            foreach (var target in new[] { TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser, TeaDamageData.AlexanderPrime })
                Assert.InRange(target.Total[target.Total.Length - 1] / (double)target.MaxHp, 0.99, 1.0);
            var log = TeaDamageData.PerfectAlexanderLog;
            Assert.InRange(log.Total[log.Total.Length - 1] / (double)log.MaxHp, 0.97, 0.995);
        }

        [Fact]
        public void Perfect_alexander_dies_before_the_time_cut()
        {
            // 繁中服分支（2026-12-19）：記錄檔那一場在時間切時還剩約 1.3%，勾選依輸出扣血時 P4 改用 FF Logs 通關紀錄的平均。
            // 沒有人失誤時要在時間牢獄讀完前見底，而且不早於最快的通關紀錄（可選中後 313 秒）。
            var pa = TeaDamageData.PerfectAlexander;
            Assert.Equal((double)pa.MaxHp, pa.Total[pa.Total.Length - 1]);
            var zeroAt = Enumerable.Range(0, pa.Total.Length).First(i => pa.Total[i] >= pa.MaxHp);
            Assert.InRange(zeroAt, TeaP4Data.TargetableAt + 313, TeaP4Data.PrisonHitAt - 10);
            Assert.InRange(pa.LogEndsAt, zeroAt - 1, zeroAt);
            Assert.Equal("FF Logs 通關紀錄同職能同一段時間的平均", pa.Source);
            Assert.Equal("記錄檔同位置同一段時間", TeaDamageData.AlexanderPrime.Source);
        }

        [Fact]
        public void Incremental_drain_reaches_zero_without_a_residual()
        {
            // 繁中服分支（2026-12-20，使用者回報 P4 卡在 0.1% 打不死）：依輸出扣血每 0.5 秒扣一段（Total(now) − Total(上次)），
            // 一段一段相減會留下 1e-9 這種浮點殘差，顯示時無條件進位成 1 點血，首領一直打不死。剩不到 1 點血要算見底。
            var pa = TeaDamageData.PerfectAlexander;
            for (var offset = 0; offset < 20; offset++)
            {
                var step = 0.5 + offset * 0.0013;
                var last = TeaP4Data.TargetableAt + offset * 0.017;
                var hp = TeaDamageShare.Subtract(pa.MaxHp, TeaDamageShare.Total(pa, last));
                for (var now = last + step; now < TeaP4Data.PrisonHitAt; now += step)
                {
                    hp = TeaDamageShare.Subtract(hp, TeaDamageShare.Total(pa, now) - TeaDamageShare.Total(pa, last));
                    last = now;
                }
                Assert.True(TeaDamageShare.Depleted(hp, 0), $"offset {offset}: 剩 {hp}");
            }
            Assert.False(TeaDamageShare.Depleted(1.5, 0));
            Assert.True(TeaDamageShare.Depleted(0.4, 0));
            Assert.True(TeaDamageShare.Depleted(90000, 100000));
        }

        [Fact]
        public void Perfect_alexander_cannot_be_hit_while_untargetable()
        {
            // 〔FF Logs〕各場的完美亞歷山大在可選中後 92～106 秒、180～206 秒不可選中（未來觀測α、β）；平均曲線在這兩段要是平的。
            var pa = TeaDamageData.PerfectAlexander;
            var t = TeaP4Data.TargetableAt;
            Assert.False(TeaDamageShare.Hittable(pa, t + 99));
            Assert.False(TeaDamageShare.Hittable(pa, t + 192));
            Assert.True(TeaDamageShare.Hittable(pa, t + 60));
            Assert.True(TeaDamageShare.Hittable(pa, t + 150));
        }

        [Fact]
        public void P2_log_remainder_is_tiny()
        {
            // TeaP2 用「打到記錄檔最後剩的血量就算打倒」（logRemainderCountsAsZero）：倒下的那一下沒記到，剩的量要很小，
            // 否則依輸出扣血時會比記錄檔早很多倒下。〔記錄檔〕巡航驅逐者剩 1、殘暴正義號剩 1049。
            foreach (var target in new[] { TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser })
            {
                var remainder = target.MaxHp - target.Total[target.Total.Length - 1];
                Assert.InRange(remainder, 0, target.MaxHp * 0.001);
            }
        }

        [Fact]
        public void Living_liquid_damage_plus_split_reaches_zero()
        {
            // 有生命活水在活水之手出現時（21.9 秒）分一半血給它；分血不算傷害，傷害加上分掉的血等於血量上限。
            var ll = TeaDamageData.LivingLiquid;
            var beforeSplit = TeaDamageShare.Total(ll, 21);
            var split = (ll.MaxHp - beforeSplit) / 2;
            Assert.InRange((ll.Total[ll.Total.Length - 1] + split) / ll.MaxHp, 0.98, 1.01);
        }

        [Fact]
        public void Slot_jobs_follow_the_logged_party()
        {
            // 〔記錄檔〕MT 暗騎、ST 騎士、H1 占星、H2 賢者、D1 武士、D2 鐮刀、D3 機工、D4 黑魔。
            Assert.Equal(new uint[] { 32, 19, 33, 40, 34, 39, 31, 25 }, TeaDamageData.SlotJob);
        }

        [Fact]
        public void Damage_for_falls_back_to_job_then_slot_average()
        {
            var job = TeaDamageData.SlotJob[0];
            var known = TeaDamageData.ActionDamage[job].First();
            Assert.Equal((uint)known.Value, TeaDamageShare.DamageFor(job, 0, known.Key));
            Assert.Equal((uint)TeaDamageData.JobAverage[job], TeaDamageShare.DamageFor(job, 0, 999999));
            // 記錄檔沒有的職業（例如槍刃 37）用該位置的職業平均。
            Assert.Equal((uint)TeaDamageData.JobAverage[TeaDamageData.SlotJob[1]], TeaDamageShare.DamageFor(37, 1, 16137));
        }

        [Fact]
        public void Boss_is_not_hittable_before_the_first_hit()
        {
            var pa = TeaDamageData.PerfectAlexander;
            Assert.False(TeaDamageShare.Hittable(pa, pa.FirstHit - 5));
            Assert.True(TeaDamageShare.Hittable(pa, pa.FirstHit + 10));
        }
    }
}
