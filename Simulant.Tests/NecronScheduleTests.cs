using Simulant.Content.NecronEx.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class NecronScheduleTests
    {
        [Fact]
        public void PersonalArenaPreservesFullDoomWindowAndBossReturnOrder()
        {
            var start = NecronSchedule.PersonalArenaStart;
            var end = start + NecronSchedule.PersonalArenaDuration;
            var delay = NecronSchedule.PersonalArenaExtension;
            Assert.True(start > NecronSchedule.BossHidden);
            Assert.Equal(50d, end - start, 6);
            Assert.True(end < NecronSchedule.BossVisibleAgain + delay);
            Assert.True(NecronSchedule.BossVisibleAgain < NecronSchedule.BossReappears);
            Assert.True(NecronSchedule.BossReappears < NecronSchedule.BossTargetableAgain);
            Assert.True(NecronSchedule.BossTargetableAgain < NecronSchedule.Grasp1);
            Assert.DoesNotContain(NecronSchedule.AutoAttacks, t => t >= start && t < NecronSchedule.BossTargetableAgain);
            Assert.Equal(485814u, NecronSchedule.PersonalTankHp);
            Assert.InRange(NecronSchedule.PersonalInterruptAt + 4.7, 9.8, 10.1);
            Assert.InRange(NecronSchedule.PersonalBusterAt + 5.05, 17.2, 17.6);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        [InlineData(2, 1)]
        [InlineData(3, 1)]
        [InlineData(4, 2)]
        [InlineData(5, 2)]
        [InlineData(6, 2)]
        [InlineData(7, 2)]
        public void PersonalArenaRequiresEveryHandAndGateBeforeDoom(int slot, int count)
        {
            Assert.Equal(count, NecronSchedule.PersonalHandCount(slot));
            Assert.False(NecronSchedule.PersonalCanExit(count - 1, slot, 3, 25));
            Assert.False(NecronSchedule.PersonalCanExit(count, slot, 2, 30));
            Assert.True(NecronSchedule.PersonalCanExit(count, slot, 3, 49.99));
            Assert.False(NecronSchedule.PersonalCanExit(count, slot, 3, 50));
        }

        [Fact]
        public void ExtendedRoomFreezesRecordedTimeAndKeepsLegacyTimelines()
        {
            var at = NecronSchedule.BossVisibleAgain;
            double Clock(double now) => NecronSchedule.RecordedTime(now, at, -NecronSchedule.PersonalArenaExtension);
            Assert.Equal(at - .01, Clock(at - .01), 5);
            Assert.Equal(at, Clock(at + 6), 5);
            Assert.Equal(at, Clock(at + 13), 5);
            Assert.Equal(at + 1, Clock(at + 14), 5);
            Assert.Equal(310, NecronSchedule.RecordedTime(310, 265.5, 0));
            Assert.Equal(311, NecronSchedule.RecordedTime(276.5, 265.5, 34.5));
        }

        [Fact]
        public void Ending_follows_the_log_of_the_enrage_pull()
        {
            // 2026-12-11 最後一場：大十字 592.47 → 中子環 636.72 → 狂暴 655.91。
            Assert.Equal(636.72 - 592.47, NecronSchedule.Neutron2 - NecronSchedule.GrandCross2, 2);
            Assert.Equal(655.91 - 636.72, NecronSchedule.Enrage - NecronSchedule.Neutron2, 2);
            // 兩次大十字到中子環的間隔相同。
            Assert.Equal(NecronSchedule.Neutron1 - NecronSchedule.GrandCross, NecronSchedule.Neutron2 - NecronSchedule.GrandCross2, 2);
            // 狂暴的結算取自 cactbot：中子環讀完後 22.3 秒，大約是開始讀條後 10 秒。
            Assert.InRange(NecronSchedule.EnrageEffect - NecronSchedule.Enrage, 9.9, 10.2);
            Assert.True(NecronSchedule.LoggedKill < NecronSchedule.Neutron2);
            Assert.True(NecronSchedule.EndingEndsAt > NecronSchedule.EnrageEffect);
            // 首領的普攻排到最後的中子環之後、狂暴讀條之前（記錄檔中最後一下在狂暴讀條前 2.1 秒），而且是遞增的。
            Assert.InRange(NecronSchedule.AutoAttacks.Last(), NecronSchedule.Neutron2 + 9.6, NecronSchedule.Enrage);
            Assert.Equal(NecronSchedule.AutoAttacks.OrderBy(time => time), NecronSchedule.AutoAttacks);
        }

        [Fact]
        public void Front_half_casts_are_in_order()
        {
            var casts = new[]
            {
                NecronSchedule.BlueShockwave1, NecronSchedule.FearOfDeath1, NecronSchedule.ColdGrip1, NecronSchedule.MementoMori1,
                NecronSchedule.SoulReaping1, NecronSchedule.SoulReaping2, NecronSchedule.FearOfDeath2, NecronSchedule.EndsEmbrace1,
                NecronSchedule.BlueShockwave2, NecronSchedule.Blight2, NecronSchedule.GrandCross
            };
            Assert.Equal(casts.OrderBy(time => time), casts);
        }

        [Fact]
        public void Each_front_half_mechanic_resolves_before_the_next_one_needs_the_party()
        {
            // 青藍衝擊第二段之後才是死之恐懼。
            Assert.True(NecronSchedule.BlueShockwave1 + BlueShockwaveData.SecondHitAt < NecronSchedule.FearOfDeath1);
            // 死之恐懼的直線結算後，暗黑死腕的走位（讀條後 1.5 秒）才開始。
            Assert.True(NecronSchedule.FearOfDeath1 + FearOfDeathData.LinesAt < NecronSchedule.ColdGrip1 + 1.5);
            Assert.True(NecronSchedule.ColdGrip1 + ColdGripData.CleaveAt < NecronSchedule.MementoMori1);
            Assert.True(NecronSchedule.MementoMori1 + MementoMoriData.ZoneEndsAt < NecronSchedule.SoulReaping1);
            Assert.True(NecronSchedule.SoulReaping1 + SoulReapingData.WavesAt < NecronSchedule.SoulReaping2);
            Assert.True(NecronSchedule.FearOfDeath2 + FearOfDeathData.LinesAt < NecronSchedule.EndsEmbrace1 + EndsEmbraceData.DropAt);
            // 引導之翼的直線在第二次青藍衝擊讀條開始後才結算，但早於第一段扇形。
            Assert.True(NecronSchedule.EndsEmbrace1 + EndsEmbraceData.LinesAt > NecronSchedule.BlueShockwave2);
            Assert.True(NecronSchedule.EndsEmbrace1 + EndsEmbraceData.LinesAt < NecronSchedule.BlueShockwave2 + 2.2);
            Assert.True(NecronSchedule.BlueShockwave2 + BlueShockwaveData.SecondHitAt < NecronSchedule.Blight2);
            // 放出儲存技能的扇形在大十字讀條前結算。
            Assert.True(NecronSchedule.Blight2 + SoulReapingData.WavesAt - SoulReapingData.WaveCastAt < NecronSchedule.GrandCross);
        }

        [Fact]
        public void Middle_parts_follow_each_other_and_the_personal_arena_gap_is_empty()
        {
            // 前半最後的扇形結算後才讀大十字；大十字最後的十字結算後才讀中子環；小怪階段結束時剛好讀永世黑暗。
            Assert.True(NecronSchedule.Blight2 + SoulReapingData.WavesAt - SoulReapingData.WaveCastAt < NecronSchedule.GrandCross);
            Assert.True(NecronSchedule.GrandCross + GrandCrossData.CrossAt < NecronSchedule.Neutron1);
            Assert.InRange(NecronSchedule.Neutron1 + NeutronData.EndsAt, NecronSchedule.EternalDarkness - 0.06, NecronSchedule.EternalDarkness + 0.06);
            // 中子環恢復場地的時間在大十字之後。
            Assert.True(NecronSchedule.Neutron1 + NeutronData.ArenaRestoresAt > NecronSchedule.GrandCross + GrandCrossData.CrossAt);
            // 略過的那一段裡沒有任何機制與普攻：在永世黑暗的全體傷害之後、第一次黑暗巨腕出現之前。
            Assert.True(NecronSchedule.PersonalArenaFrom > NecronSchedule.EternalDarknessEffect);
            Assert.True(NecronSchedule.PersonalArenaTo < NecronSchedule.Grasp1 + GraspData.AppearAt);
            Assert.DoesNotContain(NecronSchedule.AutoAttacks, time => time >= NecronSchedule.PersonalArenaFrom && time <= NecronSchedule.PersonalArenaTo);
            Assert.True(NecronSchedule.PersonalArenaTo - NecronSchedule.PersonalArenaFrom > NecronSchedule.PersonalArenaPause);
        }

        [Fact]
        public void Back_half_parts_do_not_overlap()
        {
            // 每一段結束（最後一個判定）後，下一段才開始讀條。
            Assert.True(NecronSchedule.ColdGrip2 + ColdGripData.CleaveAt < NecronSchedule.SoulChain1);
            Assert.True(NecronSchedule.SoulChain1 + SoulChainData.ClearAt < NecronSchedule.RingWave1);
            Assert.True(NecronSchedule.Blight3 + SoulReapingData.WavesAt - SoulReapingData.WaveCastAt < NecronSchedule.MassPanic1);
            Assert.True(NecronSchedule.MassPanic1 + MassPanicData.Deadline < NecronSchedule.ColdGrip3 + 1.5);
            Assert.True(NecronSchedule.BlueShockwave3 + BlueShockwaveData.SecondHitAt < NecronSchedule.ColdGrip3);
            Assert.True(NecronSchedule.ColdGrip3 + ColdGripData.CleaveAt < NecronSchedule.SoulChain2);
            Assert.True(NecronSchedule.SoulChain2 + SoulChainData.ClearAt < NecronSchedule.FearOfDeath3 + 3.5);
            Assert.True(NecronSchedule.FearOfDeath3 + FearOfDeathData.LinesAt < NecronSchedule.RingWave2 + RingData.OrbsAppearAt);
            Assert.True(NecronSchedule.RingWave2 + RingData.RingAt(3) < NecronSchedule.MementoMori3);
            Assert.True(NecronSchedule.MementoMori3 + MementoMoriData.SpreadAt < NecronSchedule.ColdGrip4 + 1.5);
            Assert.True(NecronSchedule.ColdGrip4 + ColdGripData.CleaveAt < NecronSchedule.GrandCross2);
        }

        [Fact]
        public void The_second_soul_matches_the_log_timing()
        {
            // 記錄檔：二重波讀條 118.92，儲存的技能 125.08，扇形 125.26。
            var shift = NecronSchedule.Blight2 - NecronSchedule.SoulReaping2 - SoulReapingData.WaveCastAt;
            Assert.Equal(125.08, NecronSchedule.SoulReaping2 + SoulReapingData.StoredAt + shift, 1);
            Assert.Equal(125.26, NecronSchedule.SoulReaping2 + SoulReapingData.WavesAt + shift, 1);
        }

        [Fact]
        public void Auto_attacks_are_sorted_and_never_land_during_a_tank_buster()
        {
            Assert.Equal(NecronSchedule.FrontAutoAttacks.OrderBy(time => time), NecronSchedule.FrontAutoAttacks);
            foreach (var start in new[] { NecronSchedule.BlueShockwave1, NecronSchedule.BlueShockwave2 })
                Assert.DoesNotContain(NecronSchedule.FrontAutoAttacks, time => time > start && time < start + BlueShockwaveData.SecondHitAt);
        }
    }
}
