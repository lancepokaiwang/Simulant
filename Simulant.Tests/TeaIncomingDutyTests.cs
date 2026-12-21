// 繁中服分支新增（2026-12-20）：絕 亞歷山大殲滅戰首領傷害的保底與責任歸屬（TeaIncomingDuty）。
// 使用者 2026-12-20 決定：保底只擋「練習者照紀錄做好也會死」的情況；差在練習者（沒補血、沒減傷、沒進分攤）時照樣陣亡。
using Simulant.Content.U5a.Data;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingDutyTests
    {
        private const double Max = 100000;

        [Fact]
        public void Demo_lethal_hit_is_always_floored()
        {
            var duty = new TeaIncomingDuty();
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(0, false, true, 1000, Max, 5000, 5000, out _));
            // 示範模式的替身（練習位置）也一樣。
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(2, true, true, 1000, Max, 5000, 5000, out _));
        }

        [Fact]
        public void Practice_player_dies_normally()
        {
            var duty = new TeaIncomingDuty();
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(2, true, false, 1000, Max, 5000, 5000, out _));
        }

        [Fact]
        public void Npc_is_floored_when_correct_play_would_also_die()
        {
            var duty = new TeaIncomingDuty();
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(0, false, false, 50000, Max, 60000, 60000, out var ideal));
            Assert.Equal(-10000, ideal, 3);
        }

        [Fact]
        public void Npc_dies_when_the_practice_healer_skipped_planned_heals()
        {
            var duty = new TeaIncomingDuty();
            // 練習者是補師：紀錄裡那一格補坦克 3 萬，沒有補。
            duty.Owe(0, 30000, 50000, Max);
            Assert.Equal(30000, duty.Gap(0, 50000, Max), 3);
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(0, false, false, 50000, Max, 60000, 60000, out var ideal));
            Assert.Equal(20000, ideal, 3);
        }

        [Fact]
        public void Checkpoint_top_up_by_npc_healer_keeps_the_gap_when_ideal_is_also_below_the_goal()
        {
            var duty = new TeaIncomingDuty();
            // 實際 4 萬、欠 1 萬（照計畫 5 萬）；假補師補到 9 萬：照計畫也補到 9 萬，欠量歸零。
            duty.Mark(3, 40000, Max);
            duty.Owe(3, 10000, 40000, Max);
            duty.Sync(3, 40000, Max);
            duty.Mark(3, 90000, Max);
            duty.TopUpTo(3, 90000, 40000, 90000, Max);
            Assert.Equal(0, duty.Gap(3, 90000, Max), 3);
        }

        [Fact]
        public void Checkpoint_top_up_keeps_the_ideal_when_it_is_already_above_the_goal()
        {
            var duty = new TeaIncomingDuty();
            // 實際 4 萬、照計畫 95000；補到 9 萬：照計畫的 95000 不動，欠 5000。
            duty.Owe(3, 55000, 40000, Max);
            duty.TopUpTo(3, 90000, 40000, 90000, Max);
            Assert.Equal(5000, duty.Gap(3, 90000, Max), 3);
        }

        [Fact]
        public void Checkpoint_skipped_by_practice_healer_becomes_the_gap()
        {
            var duty = new TeaIncomingDuty();
            // 練習者是補師、沒補：實際仍 4 萬，照計畫補到 9 萬，欠 5 萬；接著吃 6 萬，照計畫剩 3 萬，算練習者的。
            duty.Mark(4, 40000, Max);
            duty.TopUpTo(4, 90000, 40000, 40000, Max);
            Assert.Equal(50000, duty.Gap(4, 40000, Max), 3);
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(4, false, false, 40000, Max, 60000, 60000, out var ideal));
            Assert.Equal(30000, ideal, 3);
        }

        [Fact]
        public void After_a_fault_death_later_lethal_hits_are_not_floored()
        {
            var duty = new TeaIncomingDuty();
            Assert.False(duty.Faulted);
            // 照計畫也會死：保底。
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(5, false, false, 50000, Max, 60000, 60000, out _));
            Assert.False(duty.Faulted);
            // 練習者沒補，D1 被打死（練習者的責任）。
            duty.Owe(4, 30000, 50000, Max);
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(4, false, false, 50000, Max, 60000, 60000, out _));
            Assert.True(duty.Faulted);
            // 之後照計畫也會死的一下（少了 D1 的那一份）也照常陣亡（連帶），不保底。
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(5, false, false, 50000, Max, 60000, 60000, out var ideal));
            Assert.True(ideal < 1);
            // 練習者本人陣亡（首領傷害打死的、或呼叫端發現陣亡時 MarkFaulted）也一樣；示範模式不受影響；新的一輪清掉。
            var other = new TeaIncomingDuty();
            Assert.Equal(TeaDutyVerdict.Die, other.Settle(2, true, false, 1000, Max, 5000, 5000, out _));
            Assert.True(other.Faulted);
            Assert.Equal(TeaDutyVerdict.Die, other.Settle(1, false, false, 50000, Max, 60000, 60000, out _));
            var third = new TeaIncomingDuty();
            third.MarkFaulted();
            Assert.Equal(TeaDutyVerdict.Die, third.Settle(1, false, false, 50000, Max, 60000, 60000, out _));
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(6, false, true, 1000, Max, 5000, 5000, out _));
            duty.Reset();
            Assert.False(duty.Faulted);
        }

        [Fact]
        public void Practice_heals_found_by_sync_repay_what_was_owed()
        {
            var duty = new TeaIncomingDuty();
            duty.Mark(0, 50000, Max);
            duty.Owe(0, 30000, 50000, Max);
            // 練習者自己補了 3 萬（不經過首領傷害這一邊，下次結算前 Sync 時發現血量變多）。
            duty.Sync(0, 80000, Max);
            Assert.Equal(0, duty.Gap(0, 80000, Max), 3);
            // 照計畫也只剩 8 萬：吃 9 萬照計畫也會死，保底。
            Assert.Equal(TeaDutyVerdict.Floor, duty.Settle(0, false, false, 80000, Max, 90000, 90000, out _));
        }

        [Fact]
        public void Early_practice_heals_count_against_later_planned_heals()
        {
            var duty = new TeaIncomingDuty();
            duty.Mark(0, 50000, Max);
            // 練習者比紀錄早補了 1 萬，紀錄的 3 萬之後才到：還欠 2 萬。
            duty.Sync(0, 60000, Max);
            Assert.Equal(-10000, duty.Gap(0, 60000, Max), 3);
            duty.Owe(0, 30000, 60000, Max);
            Assert.Equal(20000, duty.Gap(0, 60000, Max), 3);
        }

        [Fact]
        public void Hp_lost_outside_boss_damage_does_not_change_the_gap()
        {
            var duty = new TeaIncomingDuty();
            duty.Mark(0, 80000, Max);
            duty.Owe(0, 10000, 80000, Max);
            // 機制處罰扣了 3 萬（理想血量也一樣扣）。
            duty.Sync(0, 50000, Max);
            Assert.Equal(10000, duty.Gap(0, 50000, Max), 3);
        }

        [Fact]
        public void Simulated_teammate_heals_marked_are_not_counted_as_practice_heals()
        {
            var duty = new TeaIncomingDuty();
            duty.Mark(0, 50000, Max);
            duty.Owe(0, 20000, 50000, Max);
            // 假補師補了 2 萬（Mark 登記）：欠量不變。
            duty.Sync(0, 50000, Max);
            duty.Mark(0, 70000, Max);
            duty.Sync(0, 70000, Max);
            Assert.Equal(20000, duty.Gap(0, 70000, Max), 3);
        }

        [Fact]
        public void Extra_damage_from_missing_mitigation_accumulates()
        {
            var duty = new TeaIncomingDuty();
            // 第一下：練習者沒放減傷，實際 4 萬、照計畫 3 萬。
            Assert.Equal(TeaDutyVerdict.Survive, duty.Settle(4, false, false, Max, Max, 40000, 30000, out _));
            Assert.Equal(10000, duty.Gap(4, 60000, Max), 3);
            // 第二下：一樣大，剩 6 萬吃 6.5 萬；照計畫會剩 7 萬 − 6.5 萬＝5 千，差在練習者。
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(4, false, false, 60000, Max, 65000, 65000, out var ideal));
            Assert.Equal(5000, ideal, 3);
        }

        [Fact]
        public void Better_than_planned_play_lowers_the_gap()
        {
            var duty = new TeaIncomingDuty();
            duty.Owe(4, 10000, 50000, Max);
            // 練習者多放了減傷：實際 2 萬、照計畫 3 萬。
            Assert.Equal(TeaDutyVerdict.Survive, duty.Settle(4, false, false, 50000, Max, 20000, 30000, out _));
            Assert.Equal(0, duty.Gap(4, 30000, Max), 3);
        }

        [Fact]
        public void Gap_never_exceeds_missing_hp()
        {
            var duty = new TeaIncomingDuty();
            duty.Owe(1, 50000, 90000, Max);
            Assert.Equal(10000, duty.Gap(1, 90000, Max), 3);
            // 假補師把他補滿：欠量歸零，之後再掉血也不會冒回來。
            duty.Mark(1, Max, Max);
            Assert.Equal(0, duty.Gap(1, 40000, Max), 3);
            // 理想血量不低於 0：欠量不低於 −目前血量。
            duty.Mark(1, 30000, Max);
            duty.Sync(1, 90000, Max);
            Assert.Equal(-60000, duty.Gap(1, 90000, Max), 3);
            Assert.Equal(-20000, duty.Gap(1, 20000, Max), 3);
        }

        [Fact]
        public void Clear_and_reset_forget_the_gap()
        {
            var duty = new TeaIncomingDuty();
            duty.Owe(3, 20000, 50000, Max);
            duty.Clear(3, 1);
            Assert.Equal(0, duty.Gap(3, 50000, Max), 3);
            // Clear 也登記血量：之後補回來的算練習者的。
            duty.Sync(3, 11, Max);
            Assert.Equal(-10, duty.Gap(3, 11, Max), 3);
            duty.Owe(3, 20000, 50000, Max);
            duty.AddPlanned(new TeaDutyStatus(0, 10, 3, 1191, 0));
            duty.Reset();
            Assert.Equal(0, duty.Gap(3, 50000, Max), 3);
            Assert.Empty(duty.ActivePlanned(5, 3));
        }

        [Fact]
        public void Lethal_hit_clears_the_gap_either_way()
        {
            var duty = new TeaIncomingDuty();
            duty.Owe(0, 30000, 50000, Max);
            duty.Settle(0, false, false, 50000, Max, 60000, 60000, out _);
            Assert.Equal(0, duty.Gap(0, 1, Max), 3);
        }

        [Fact]
        public void Invalid_slots_are_ignored()
        {
            var duty = new TeaIncomingDuty();
            duty.Owe(-1, 1000, 0, Max);
            duty.Owe(8, 1000, 0, Max);
            Assert.Equal(0, duty.Gap(-1, 0, Max), 3);
            Assert.Equal(TeaDutyVerdict.Die, duty.Settle(9, false, false, 100, Max, 200, 200, out _));
            Assert.Equal(TeaDutyVerdict.Survive, duty.Settle(9, false, false, 300, Max, 200, 200, out _));
        }

        [Fact]
        public void Ideal_share_counts_the_missing_practice_player()
        {
            // 群體斷罪一組 4 人，練習者沒進來只有 3 人：照計畫是 4 份。
            Assert.Equal(4, TeaIncomingDuty.IdealShare(18573, 3, false, false));
            // 練習者在這一組、示範模式、或呼叫端說練習者本來就不在這一組：照實際。
            Assert.Equal(3, TeaIncomingDuty.IdealShare(18573, 3, true, false));
            Assert.Equal(3, TeaIncomingDuty.IdealShare(18573, 3, false, true));
            Assert.Equal(3, TeaIncomingDuty.IdealShare(18573, 3, false, false, -1));
            // 人數已經夠：照實際。
            Assert.Equal(4, TeaIncomingDuty.IdealShare(18573, 4, false, false));
            // 呼叫端給的本來人數優先。
            Assert.Equal(3, TeaIncomingDuty.IdealShare(18496, 2, false, false, 3));
            // 不是分攤：照實際（至少 1）。
            Assert.Equal(1, TeaIncomingDuty.IdealShare(18497, 1, false, false));
            Assert.Equal(1, TeaIncomingDuty.IdealShare(18497, 0, false, false));
        }

        [Fact]
        public void Stack_sizes_cover_every_shared_ability()
        {
            foreach (var ability in TeaIncomingData.SharedAbilities)
                Assert.True(TeaIncomingDuty.StackSize.ContainsKey(ability), $"分攤 {ability} 沒有正確人數");
            foreach (var entry in TeaIncomingDuty.StackSize)
                Assert.InRange(entry.Value, 1, 8);
        }

        [Fact]
        public void Planned_statuses_are_active_only_in_their_window_and_target()
        {
            var duty = new TeaIncomingDuty();
            duty.AddPlanned(new TeaDutyStatus(10, 20, 0, 1191, 0));
            duty.AddPlanned(new TeaDutyStatus(10, 20, -1, 1193, 0));
            Assert.Empty(duty.ActivePlanned(5, 0));
            Assert.Equal(new ushort[] { 1191 }, duty.ActivePlanned(15, 0).ToArray());
            Assert.Equal(new ushort[] { 1193 }, duty.ActivePlanned(15, -1).ToArray());
            Assert.Empty(duty.ActivePlanned(15, 1));
            Assert.Empty(duty.ActivePlanned(25, 0));
        }

        [Fact]
        public void Changing_segment_forgets_planned_statuses_on_the_old_boss()
        {
            var duty = new TeaIncomingDuty();
            duty.AddPlanned(new TeaDutyStatus(0, 10, -1, 1193, 0));
            duty.AddPlanned(new TeaDutyStatus(0, 10, 0, 1191, 0));
            duty.ClearBossPlanned();
            Assert.Empty(duty.ActivePlanned(5, -1));
            Assert.Equal(new ushort[] { 1191 }, duty.ActivePlanned(5, 0));
        }

        [Fact]
        public void Carried_status_is_not_refreshed_while_the_old_one_has_not_expired()
        {
            var duty = new TeaIncomingDuty();
            duty.AddPlanned(new TeaDutyStatus(0, 30, 4, 1362, 10000));
            Assert.Equal(10000, duty.AbsorbPlanned(5, 4, 20000), 3);
            // 換段時零點已生效（只補上一段沒放到的）：舊的護盾用完了但還沒到期，不補成滿的。
            duty.AddPlanned(new TeaDutyStatus(10, 40, 4, 1362, 10000), onlyIfMissing: true);
            Assert.Equal(0, duty.AbsorbPlanned(11, 4, 20000), 3);
            // 到期之後才補。
            duty.AddPlanned(new TeaDutyStatus(31, 60, 4, 1362, 10000), onlyIfMissing: true);
            Assert.Equal(10000, duty.AbsorbPlanned(32, 4, 20000), 3);
        }

        [Fact]
        public void Set_ideal_overrides_the_gap_within_bounds()
        {
            var duty = new TeaIncomingDuty();
            duty.Mark(0, 1, Max);
            duty.SetIdeal(0, 30001, 1, Max);
            Assert.Equal(30000, duty.Gap(0, 1, Max), 3);
            duty.SetIdeal(0, Max * 2, 1, Max);
            Assert.Equal(Max - 1, duty.Gap(0, 1, Max), 3);
            duty.SetIdeal(0, 1, 1, Max);
            Assert.Equal(0, duty.Gap(0, 1, Max), 3);
        }

        [Fact]
        public void Re_adding_the_same_status_replaces_the_old_one()
        {
            var duty = new TeaIncomingDuty();
            duty.AddPlanned(new TeaDutyStatus(0, 10, 0, 297, 5000));
            duty.AddPlanned(new TeaDutyStatus(5, 15, 0, 297, 2000));
            Assert.Equal(2000, duty.AbsorbPlanned(6, 0, 9000), 3);
        }

        [Fact]
        public void Planned_shields_absorb_until_used_up()
        {
            var duty = new TeaIncomingDuty();
            duty.AddPlanned(new TeaDutyStatus(0, 30, 0, 297, 3000));
            Assert.Equal(new ushort[] { 297 }, duty.ActivePlanned(1, 0).ToArray());
            Assert.Equal(3000, duty.AbsorbPlanned(1, 0, 5000), 3);
            Assert.Empty(duty.ActivePlanned(2, 0));
            Assert.Equal(0, duty.AbsorbPlanned(2, 0, 5000), 3);
            // 還沒放、已經過期、別人身上的不吸收。
            duty.AddPlanned(new TeaDutyStatus(10, 20, 1, 1917, 4000));
            Assert.Equal(0, duty.AbsorbPlanned(5, 1, 1000), 3);
            Assert.Equal(0, duty.AbsorbPlanned(25, 1, 1000), 3);
            Assert.Equal(0, duty.AbsorbPlanned(15, 0, 1000), 3);
            Assert.Equal(1000, duty.AbsorbPlanned(15, 1, 1000), 3);
        }
    }
}
