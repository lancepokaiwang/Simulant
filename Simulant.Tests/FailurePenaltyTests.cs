using Simulant.Simulation.Mechanics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>失誤懲罰規則（依使用者說明）。</summary>
    public class FailurePenaltyTests
    {
        [Fact]
        public void Success_is_never_punished()
            => Assert.Equal(PenaltyKind.None, FailurePenalty.Decide(true, false, true, 4, 4));

        [Fact]
        public void A_mechanic_skipped_because_its_target_is_dead_is_not_punished()
            => Assert.Equal(PenaltyKind.None, FailurePenalty.Decide(false, true, true, 4, 0));

        [Theory]
        [InlineData(null, 2)]   // 分散重疊：兩人都陣亡
        [InlineData(0, 1)]      // 不該有人被打到的範圍
        [InlineData(4, 3)]      // 致命的塔或分攤
        public void Fatal_failures_kill(int? minimum, int participants)
            => Assert.Equal(PenaltyKind.Death, FailurePenalty.Decide(false, false, true, minimum, participants));

        [Theory]
        [InlineData(4, 3)]
        [InlineData(2, 1)]
        [InlineData(8, 0)]
        public void An_underfilled_stack_gives_the_mark_and_no_damage_down(int minimum, int participants)
            => Assert.Equal(PenaltyKind.MortalityMark, FailurePenalty.Decide(false, false, false, minimum, participants));

        [Theory]
        [InlineData(4, 4)]      // 人數足夠但站錯組
        [InlineData(4, 5)]      // 多了一個人
        public void A_filled_stack_with_the_wrong_people_is_only_a_warning(int minimum, int participants)
            => Assert.Equal(PenaltyKind.None, FailurePenalty.Decide(false, false, false, minimum, participants));

        [Theory]
        [InlineData(null, 2)]   // 沒有人數要求的範圍
        [InlineData(1, 2)]      // 指定一人的引導被別人吃到
        [InlineData(0, 1)]
        public void Non_fatal_single_target_failures_give_damage_down(int? minimum, int participants)
            => Assert.Equal(PenaltyKind.DamageDown, FailurePenalty.Decide(false, false, false, minimum, participants));

        [Fact]
        public void The_second_mark_is_fatal()
        {
            Assert.False(FailurePenalty.MarkIsFatal(1));
            Assert.True(FailurePenalty.MarkIsFatal(2));
            Assert.True(FailurePenalty.MarkIsFatal(3));
        }
    }
}
