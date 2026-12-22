using Simulant.Content.U7a;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests
{
    public class FruFailureRulesTests
    {
        [Fact]
        public void GazeOnlyHitsViewersAndNeverTheSource()
        {
            Assert.False(FruFailureRules.GazeHits(1, 1, true));
            Assert.False(FruFailureRules.GazeHits(1, 4, false));
            Assert.True(FruFailureRules.GazeHits(1, 5, true));
        }

        [Theory]
        [InlineData(1, 0, true)]
        [InlineData(2, 0, true)]
        [InlineData(2, 1, true)]
        [InlineData(2, 2, false)]
        [InlineData(2, 3, false)]
        [InlineData(3, 2, true)]
        [InlineData(4, 3, true)]
        [InlineData(4, 4, false)]
        public void OnlyShortTowersExplode(int minimum, int present, bool expected)
            => Assert.Equal(expected, FruFailureRules.TowerExplodes(minimum, present));

        [Theory]
        [InlineData(40307, 4164)]
        [InlineData(40308, 4164)]
        [InlineData(40119, 4164)]
        [InlineData(40118, 3323)]
        [InlineData(40309, 3323)]
        [InlineData(40120, 3323)]
        public void GroundWavesAndAftershocksMatchElement(int id, int status)
            => Assert.Equal((StatusId)status, FruFailureRules.WaveResistance((ActionId)id));

        [Fact]
        public void SharedBeamDoesNotApplyResistanceToWholeParty()
        {
            foreach (var action in new[] { ActionId.光之波涛_直线, ActionId.暗之波涛_直线 })
                Assert.Throws<System.ArgumentOutOfRangeException>(() => FruFailureRules.WaveResistance(action));
        }

        [Fact]
        public void OnlyP1MissesUseExplosionEstimate()
        {
            foreach (uint id in new uint[] { 40132, 40136 })
            {
                Assert.True(FruFailureRules.TryEstimateExplosion(id, out var hit));
                Assert.Equal(DamageKind.Magical, hit.Kind);
                Assert.Equal(0.9504, hit.NonTank, 4);
                Assert.InRange(hit.Tank, 0.39, 0.40);
            }
            foreach (uint id in new uint[] { 40135, 40320, 40321 })
                Assert.False(FruFailureRules.TryEstimateExplosion(id, out _));
        }

        [Fact]
        public void StatusDurationsInSeconds()
        {
            Assert.Equal(180, FruFailureRules.PenaltySeconds);
            Assert.Equal(16, FruFailureRules.ResistanceSeconds);
            Assert.Equal(2, FruFailureRules.SplitVulnerabilitySeconds);
        }
    }
}
