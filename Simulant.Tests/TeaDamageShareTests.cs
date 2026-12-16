using Simulant.Content.U5a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class TeaDamageShareTests
    {
        private static readonly TeaDamageTarget[] All =
        {
            TeaDamageData.LivingLiquid, TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser, TeaDamageData.AlexanderPrime,
            TeaDamageData.BruteJusticeP3, TeaDamageData.CruiseChaserP3, TeaDamageData.PerfectAlexander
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
            // 〔記錄檔〕P2 的兩隻、P3 的至尊亞歷山大打到見底；P4 完美亞歷山大在時間切時還剩約 1.5%。
            foreach (var target in new[] { TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser, TeaDamageData.AlexanderPrime })
                Assert.InRange(target.Total[target.Total.Length - 1] / (double)target.MaxHp, 0.99, 1.0);
            var pa = TeaDamageData.PerfectAlexander;
            Assert.InRange(pa.Total[pa.Total.Length - 1] / (double)pa.MaxHp, 0.97, 0.995);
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
