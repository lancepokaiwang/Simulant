using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P2 絕對零度光水晶的攻擊目標規則與血量計算（繁中服分支新增）。</summary>
    public class LightCrystalDataTests
    {
        private static bool[] AllAlive => new[] { true, true, true, true };

        [Fact]
        public void 光水晶在最後一下就倒下_死亡紀錄晚約兩秒()
        {
            // 〔FF Logs〕九場紀錄：所有敵人的死亡事件都在最後一下後 2.04～2.09 秒，光水晶在這段時間沒有施放任何技能。
            Assert.InRange(LightCrystalData.LogDeathLag, 2.04, 2.09);
            var logged = FruDamageData.LightCrystal.RecordLastDeathAt;
            Assert.Equal(logged - LightCrystalData.LogDeathLag, LightCrystalData.KilledAt(logged), 6);
        }

        [Fact]
        public void 永久冰晶的紀錄從最後一個光水晶實際倒下時才開始扣()
        {
            // 隊伍在最後一下後約 1 秒才開始打永久冰晶，比死亡事件早：用死亡事件對照會從扣到一半的地方開始。
            var logged = FruDamageData.LightCrystal.RecordLastDeathAt;
            var atKill = FruDamageShare.Total(FruDamageData.IceVeil, LightCrystalData.KilledAt(logged));
            var atLogged = FruDamageShare.Total(FruDamageData.IceVeil, logged);
            Assert.True(atLogged > 0);
            Assert.True(atKill < atLogged / 20, $"倒下時 {atKill:0}，死亡事件時 {atLogged:0}");
        }

        [Fact]
        public void Cardinals_hit_their_own_crystal_and_intercardinals_the_clockwise_one()
        {
            // 光水晶 i 在 Dir8 2i（0 北、逆時針）：0 北、1 西、2 南、3 東。斜點打順時針 45 度那個正點的光水晶。
            Assert.Equal(0, LightCrystalData.TargetOf(0, AllAlive));
            Assert.Equal(1, LightCrystalData.TargetOf(2, AllAlive));
            Assert.Equal(2, LightCrystalData.TargetOf(4, AllAlive));
            Assert.Equal(3, LightCrystalData.TargetOf(6, AllAlive));
            Assert.Equal(0, LightCrystalData.TargetOf(1, AllAlive)); // 西北 → 北
            Assert.Equal(1, LightCrystalData.TargetOf(3, AllAlive)); // 西南 → 西
            Assert.Equal(2, LightCrystalData.TargetOf(5, AllAlive)); // 東南 → 南
            Assert.Equal(3, LightCrystalData.TargetOf(7, AllAlive)); // 東北 → 東
        }

        [Fact]
        public void Dead_target_moves_to_the_next_alive_crystal()
        {
            Assert.Equal(1, LightCrystalData.TargetOf(0, new[] { false, true, true, true }));
            Assert.Equal(1, LightCrystalData.TargetOf(1, new[] { false, true, true, true }));
            Assert.Equal(3, LightCrystalData.TargetOf(2, new[] { true, false, false, true }));
            // 從最後一顆繞回第一顆。
            Assert.Equal(0, LightCrystalData.TargetOf(6, new[] { true, false, false, false }));
            Assert.Equal(0, LightCrystalData.TargetOf(7, new[] { true, false, false, false }));
        }

        [Fact]
        public void All_dead_returns_minus_one()
        {
            for (var dir8 = 0; dir8 < 8; dir8++)
                Assert.Equal(-1, LightCrystalData.TargetOf(dir8, new[] { false, false, false, false }));
        }

        [Fact]
        public void Assigned_target_is_the_own_crystal_while_alive_and_minus_one_after_it_dies()
        {
            // 控制者裁定（2026-12-14）：模擬隊員只打一開始分到的那顆，倒了就不再打光水晶（紀錄裡 MT、D3 是這樣）。
            for (var dir8 = 0; dir8 < 8; dir8++)
                Assert.Equal(LightCrystalData.TargetOf(dir8, AllAlive), LightCrystalData.AssignedTarget(dir8, AllAlive));
            Assert.Equal(-1, LightCrystalData.AssignedTarget(0, new[] { false, true, true, true }));
            Assert.Equal(-1, LightCrystalData.AssignedTarget(1, new[] { false, true, true, true }));
            Assert.Equal(1, LightCrystalData.AssignedTarget(2, new[] { false, true, true, true }));
            Assert.Equal(-1, LightCrystalData.AssignedTarget(7, new[] { true, true, true, false }));
            Assert.Equal(2, LightCrystalData.AssignedTarget(5, new[] { false, false, true, false }));
        }

        [Fact]
        public void Advance_applies_rates_and_reports_each_death_once()
        {
            var health = new LightCrystalHealth(100);
            var targets = new[] { 0, 1, -1, -1, -1, -1, -1, -1 };
            var rates = new[] { 60.0, 100, 0, 0, 0, 0, 0, 0 };
            // 第二個位置的輸出倍率是 0（例如練習者本人），不會自動扣。
            var factors = new[] { 1.0, 0, 1, 1, 1, 1, 1, 1 };

            Assert.Empty(health.Advance(1, targets, rates, factors, 0));
            Assert.Equal(40, health.Hp[0], 6);
            Assert.Equal(100, health.Hp[1], 6);
            Assert.True(health.Alive[0]);

            Assert.Equal(new[] { 0 }, health.Advance(1, targets, rates, factors, 0).ToArray());
            Assert.Equal(0, health.Hp[0]);
            Assert.False(health.Alive[0]);
            Assert.True(health.Alive[1]);

            Assert.Empty(health.Advance(1, targets, rates, factors, 0));
        }

        [Fact]
        public void Advance_scales_by_output_factor_and_skips_minus_one()
        {
            var health = new LightCrystalHealth(100);
            var targets = new[] { 2, -1, -1, -1, -1, -1, -1, -1 };
            var rates = new[] { 50.0, 999, 999, 999, 999, 999, 999, 999 };
            var factors = new[] { 0.1, 1, 1, 1, 1, 1, 1, 1 };
            health.Advance(2, targets, rates, factors, 0);
            Assert.Equal(90, health.Hp[2], 6);
            Assert.Equal(100, health.Hp[0], 6);
            Assert.Equal(100, health.Hp[1], 6);
            Assert.Equal(100, health.Hp[3], 6);
        }

        [Fact]
        public void Hit_to_zero_marks_dead_and_is_reported_by_the_next_advance()
        {
            var health = new LightCrystalHealth(100);
            var none = Enumerable.Repeat(-1, 8).ToArray();
            var zero = new double[8];
            var one = Enumerable.Repeat(1.0, 8).ToArray();

            health.Hit(2, 30);
            Assert.Equal(70, health.Hp[2], 6);
            Assert.True(health.Alive[2]);
            // 剩不到 1 點就算歸零（同 FruDamageShare.Subtract）。
            health.Hit(2, 69.5);
            Assert.Equal(0, health.Hp[2]);
            Assert.False(health.Alive[2]);
            // 已經倒下再打不會變。
            health.Hit(2, 10);
            Assert.Equal(0, health.Hp[2]);

            Assert.Equal(new[] { 2 }, health.Advance(0.5, none, zero, one, 0).ToArray());
            Assert.Empty(health.Advance(0.5, none, zero, one, 0));
        }

        [Fact]
        public void Deaths_from_hit_and_advance_are_reported_together_in_index_order()
        {
            var health = new LightCrystalHealth(100);
            health.Hit(3, 100);
            var targets = new[] { 1, -1, -1, -1, -1, -1, -1, -1 };
            var rates = new[] { 200.0, 0, 0, 0, 0, 0, 0, 0 };
            var one = Enumerable.Repeat(1.0, 8).ToArray();
            Assert.Equal(new[] { 1, 3 }, health.Advance(1, targets, rates, one, 0).ToArray());
        }

        [Fact]
        public void Other_rate_hits_every_alive_crystal()
        {
            var health = new LightCrystalHealth(100);
            health.Hit(3, 100);
            var none = Enumerable.Repeat(-1, 8).ToArray();
            var zero = new double[8];
            var one = Enumerable.Repeat(1.0, 8).ToArray();

            Assert.Equal(new[] { 3 }, health.Advance(2, none, zero, one, 10).ToArray());
            for (var i = 0; i < 3; i++)
            {
                Assert.Equal(80, health.Hp[i], 6);
                Assert.True(health.Alive[i]);
            }
            Assert.Equal(0, health.Hp[3]);

            Assert.Equal(new[] { 0, 1, 2 }, health.Advance(8, none, zero, one, 10).ToArray());
            Assert.All(health.Alive, alive => Assert.False(alive));
        }

        [Fact]
        public void Generated_light_crystal_data_is_sane()
        {
            var crystal = FruDamageData.LightCrystal;
            // 〔FF Logs〕九場紀錄的光水晶血量上限都是 1,628,795。
            Assert.Equal(1628795u, crystal.MaxHp);
            Assert.Equal(8, crystal.SlotRate.Length);
            Assert.All(crystal.SlotRate, rate => Assert.True(rate >= 0));
            Assert.True(crystal.SlotRate.Sum() > 0);
            Assert.True(crystal.OtherRate >= 0);
            Assert.True(crystal.RecordLastDeathAt > crystal.LogAbsoluteZeroAt);
            Assert.NotEmpty(crystal.ActionDamage);
        }

        [Fact]
        public void Slot_start_is_after_the_crystals_appear()
        {
            // SlotStart 是 P24 的時間（絕對零度開始讀條為 0）；光水晶在 32.16 秒出現〔FF Logs〕。
            var start = FruDamageData.LightCrystal.SlotStart;
            Assert.Equal(8, start.Length);
            Assert.All(start, time => Assert.InRange(time, 32.16, 59.999));
        }

        [Fact]
        public void Lookup_uses_light_crystal_averages_then_falls_back()
        {
            var crystal = FruDamageData.LightCrystal;
            Assert.Same(crystal.ActionDamage, crystal.Lookup.ActionDamage);
            var job = crystal.ActionDamage.Keys.First();
            var action = crystal.ActionDamage[job].Keys.First();
            Assert.Equal((uint)crystal.ActionDamage[job][action], FruDamageShare.DamageFor(crystal.Lookup, job, 0, action));
            // 光水晶沒有的技能照全部首領合計的平均（FruDamageShare.DamageFor 的退回順序）。
            Assert.Equal((uint)FruDamageData.JobAverage[job], FruDamageShare.DamageFor(crystal.Lookup, job, 0, 0xFFFFFF));
            // 查表物件沒有傷害曲線，誤用時不會丟例外。
            Assert.Equal(0, FruDamageShare.Total(crystal.Lookup, 30));
            Assert.True(FruDamageShare.Hittable(crystal.Lookup, 30));
        }

        [Fact]
        public void Record_deaths_are_ordered_and_end_at_the_last_death()
        {
            var crystals = FruDamageData.LightCrystal;
            Assert.Equal(LightCrystalData.Count, crystals.RecordDeathsAt.Length);
            for (var i = 1; i < crystals.RecordDeathsAt.Length; i++)
                Assert.True(crystals.RecordDeathsAt[i] >= crystals.RecordDeathsAt[i - 1]);
            Assert.Equal(crystals.RecordLastDeathAt, crystals.RecordDeathsAt[crystals.RecordDeathsAt.Length - 1]);
        }

        [Fact]
        public void Slot_factor_is_zero_when_interval_ends_before_slot_start()
        {
            // 區間 10～12 全在 SlotStart（15）之前：這個位置還沒開始打，比例 0。
            Assert.Equal(0, LightCrystalData.SlotOutputFactor(1.0, 10, 12, 15), 9);
        }

        [Fact]
        public void Slot_factor_counts_only_the_part_after_slot_start_when_crossing()
        {
            // 區間 10～14（4 秒）、SlotStart 12：只有後 2 秒有打，比例 = 0.9 * 2 / 4。
            Assert.Equal(0.45, LightCrystalData.SlotOutputFactor(0.9, 10, 14, 12), 9);
        }

        [Fact]
        public void Slot_factor_is_full_when_interval_is_after_slot_start()
        {
            Assert.Equal(0.9, LightCrystalData.SlotOutputFactor(0.9, 10, 14, 5), 9);
        }
    }
}
