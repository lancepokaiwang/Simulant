using System.Numerics;
using System.Linq;
using Simulant.Content.HeavyweightShared;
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

        /// <summary>登天鬥每一招出手後都要停，而且比固定的 0.6 秒久；普攻不能停，否則首領追不上坦克。</summary>
        [Fact]
        public void Every_heavyweight_action_holds_the_boss_but_auto_attacks_are_not_listed()
        {
            Assert.All(BossLocks.Seconds, pair => Assert.InRange(pair.Value, 1.1f, 18f));
            Assert.DoesNotContain(BossLocks.Seconds.Keys, id => new uint[] { 48039, 47048, 48639, 48640, 46085, 46291, 46367 }.Contains(id));
            Assert.Equal(BossLocks.Usual, BossLocks.Of(1));
        }

        /// <summary>抽幾招核對 FF Logs 量到的秒數：各層的全體攻擊、硬核、兩段死刑、停到下一招讀條的幾招。</summary>
        [Theory]
        [InlineData(45956, 2.12)]
        [InlineData(46086, 2.1)]
        [InlineData(46520, 2.1)]
        [InlineData(45914, 4.1)]
        [InlineData(46403, 5.28)]
        [InlineData(46460, 1.36)]
        [InlineData(46541, 11.49)]
        [InlineData(46554, 17.93)]
        public void Holds_match_the_logs(uint action, double seconds) => Assert.Equal(seconds, BossLocks.Of(action), 2);
    }
}
