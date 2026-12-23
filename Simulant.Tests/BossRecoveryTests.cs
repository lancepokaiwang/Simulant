using System.Numerics;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    public class BossRecoveryTests
    {
        [Fact]
        public void Recovery_expires_on_simulation_clock_and_only_extends()
        {
            var boss = new BossRecovery();
            var other = new BossRecovery();
            Assert.False(boss.Active(-10));
            boss.Start(1);
            Assert.True(boss.Active(1.59));
            Assert.False(other.Active(1.59));
            boss.Start(1.5);
            boss.Start(1.1);
            Assert.True(boss.Active(2.09));
            Assert.False(boss.Active(2.1));
        }

        [Theory]
        [InlineData(100, 100, true)]
        [InlineData(100.3f, 100.3f, true)]
        [InlineData(100, 100.51f, false)]
        [InlineData(100, 95, false)]
        public void Center_tolerates_small_position_error(float x, float y, bool expected)
            => Assert.Equal(expected, BossRecovery.AtCenter(new Vector2(x, y)));
    }
}
