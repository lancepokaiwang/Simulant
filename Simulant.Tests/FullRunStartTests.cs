using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>「P1～P5 全程」的起始階段（繁中服分支，2026-12-17）。</summary>
    public class FullRunStartTests
    {
        [Fact]
        public void DefaultIsP1SoOldReplaysStartFromP1()
            => Assert.Equal(FruStartPhase.P1, default(FruStartPhase));

        [Theory]
        [InlineData("P1", -1)]
        [InlineData("P2", 0)]
        [InlineData("P3", 1)]
        [InlineData("P4", 2)]
        [InlineData("P5", 3)]
        public void PhaseIndexMatchesFullRunPhaseNames(string start, int index)
            => Assert.Equal(index, FullRunStart.PhaseIndex((FruStartPhase)System.Enum.Parse(typeof(FruStartPhase), start)));

        [Theory]
        [InlineData(0, 4)]
        [InlineData(3, 4)]
        [InlineData(10, 10)]
        public void LeadInLeavesTimeForBossesToSpawn(int countdown, double expected)
            => Assert.Equal(expected, FullRunStart.LeadIn(countdown));

        [Theory]
        [InlineData(0, new int[0])]
        [InlineData(1, new int[0])]
        [InlineData(3, new[] { 2, 1 })]
        [InlineData(5, new[] { 4, 3, 2, 1 })]
        [InlineData(10, new[] { 9, 8, 7, 6, 5, 4, 3, 2, 1 })]
        public void CountdownTicksCoverEveryIntermediateSecond(int countdown, int[] expected)
            => Assert.Equal(expected, Simulant.Simulation.Timeline.OpeningCountdown.Ticks(countdown));
    }
}
