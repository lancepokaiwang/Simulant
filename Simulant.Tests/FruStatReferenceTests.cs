using Simulant.Content.U7a.Data;
using Simulant.Simulation.Stats;
using System;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>絕 光暗未來殲滅戰依輸出扣血的參考屬性（〔FF Logs〕九場通關紀錄的上傳者；〔遊戲資料〕ilvl 735 的上限）。</summary>
    public class FruStatReferenceTests
    {
        [Fact]
        public void Full_cap_main_stat_is_the_sum_of_the_ilvl_735_slot_caps()
        {
            // ItemLevel 735 的主屬性修正 4485；部位：雙手 140、頭 85、身 135、手 85、腿 135、腳 85、耳 67、頸 67、腕 67、戒指 67 × 2。
            var slots = new[] { 140, 85, 135, 85, 135, 85, 67, 67, 67, 67, 67 };
            Assert.Equal(FruStatReference.FullCapGearMain, slots.Sum(percent => CombatStatMath.StatCap(4485, 100, percent)));
            // 騎士的單手 + 盾：449 + 179，和雙手相同。
            Assert.Equal(CombatStatMath.StatCap(4485, 100, 140), CombatStatMath.StatCap(4485, 100, 100) + 179);
        }

        [Fact]
        public void Weapon_damage_is_the_ilvl_735_cap()
            => Assert.Equal(FruStatReference.ReferenceWeaponDamage, CombatStatMath.StatCap(146, 100, 1000));

        [Theory]
        // (職業係數, 紀錄上傳者的主屬性)：武僧 ×2、龍騎、詩人、黑魔、暗騎、武士、繪靈（暗騎另一位吃了爆發藥，不列）。
        [InlineData(110, 5170, false)]
        [InlineData(110, 5173, false)]
        [InlineData(115, 5180, false)]
        [InlineData(115, 5185, false)]
        [InlineData(115, 5193, false)]
        [InlineData(105, 5118, true)]
        [InlineData(112, 5111, false)]
        [InlineData(115, 5167, false)]
        public void Reference_main_stat_is_close_to_the_record_uploaders(int jobModifier, int recordMain, bool tank)
        {
            var reference = FruStatReference.Profile(jobModifier, tank);
            Assert.InRange(reference.Main - recordMain, -60, 60);
        }

        [Fact]
        public void A_full_ilvl_735_set_is_slightly_above_the_record()
        {
            var reference = FruStatReference.Profile(115, false);
            var full = CombatStatMath.WithPartyBonus(CombatStatMath.BaseMainStat(115) + FruStatReference.FullCapGearMain);
            var ratio = CombatStatMath.MainStatMultiplier(full, false) / CombatStatMath.MainStatMultiplier(reference.Main, false);
            Assert.InRange(ratio, 1.0, 1.02);
        }

        [Fact]
        public void Tanks_and_others_use_their_own_substats()
        {
            var tank = FruStatReference.Profile(105, true);
            var dps = FruStatReference.Profile(115, false);
            Assert.True(tank.Tank);
            Assert.Equal(903, tank.Tenacity);
            Assert.Equal(879, tank.DirectHit);
            Assert.Equal(420, dps.Tenacity);
            Assert.Equal(2110, dps.DirectHit);
            Assert.Equal(2184, dps.Determination);
            Assert.Equal(2929, dps.Crit);
        }

        [Fact]
        public void Reference_expected_multiplier_is_within_the_record_spread()
        {
            // 七位非坦克上傳者的 信念 × 暴擊直擊期望值 在 1.305～1.354 之間。
            var dps = FruStatReference.Profile(115, false);
            var value = CombatStatMath.DeterminationMultiplier(dps.Determination) * CombatStatMath.ExpectedCritDirectHit(dps.Crit, dps.DirectHit);
            Assert.InRange(value, 1.305, 1.354);
        }
    }
}
