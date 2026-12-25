using Simulant.Simulation.Runtime;
using Simulant.SimReplay;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>重播播放速度與讀條長度的換算（繁中服分支）。</summary>
    public class ReplayCastTimeTests
    {
        [Theory]
        [InlineData(0.25, 18.8)]
        [InlineData(0.5, 9.4)]
        [InlineData(1, 4.7)]
        [InlineData(2, 2.35)]
        public void Packet_time_follows_the_playback_rate(double rate, double expected)
            => Assert.Equal(expected, ReplayCastTime.PacketSeconds(4.7f, 0, rate), 3);

        [Theory]
        [InlineData(0.25)]
        [InlineData(0.5)]
        [InlineData(1)]
        [InlineData(2)]
        public void Client_total_is_right_after_it_adds_the_extra_cast_time(double rate)
            => Assert.Equal((4 + 1.5) / rate, ReplayCastTime.PacketSeconds(4, 1.5f, rate) + 1.5, 3);

        [Fact]
        public void Instant_stays_instant_and_a_cast_never_becomes_instant()
        {
            Assert.Equal(0, ReplayCastTime.PacketSeconds(0, 0, 2));
            Assert.True(ReplayCastTime.PacketSeconds(1, 5, 2) > 0);
        }

        [Theory]
        [InlineData(0.25)]
        [InlineData(0.5)]
        [InlineData(1)]
        [InlineData(2)]
        public void Rate_change_keeps_the_progress_and_ends_with_the_schedule(double rate)
        {
            var (current, total) = ReplayCastTime.Progress(5, 1, 2, rate);
            Assert.Equal(0.5, current / total, 3);
            Assert.Equal((2 + 1) / rate, total - current, 3);
        }

        [Fact]
        public void Rate_change_during_the_extra_cast_keeps_counting()
        {
            var (current, total) = ReplayCastTime.Progress(5, 1, -0.5, 2);
            Assert.Equal(2.75, current, 3);
            Assert.Equal(3, total, 3);
        }

        [Theory]
        [InlineData(60, 0.25, 15)]
        [InlineData(60, 1, 60)]
        [InlineData(60, 2, 120)]
        [InlineData(200, 2, 255)]
        [InlineData(1, 0.25, 1)]
        [InlineData(0, 2, 0)]
        public void Boss_move_speed_follows_the_playback_rate(byte speed, double rate, byte expected)
            => Assert.Equal(expected, ReplayMotion.ScaleSpeed(speed, rate));

        [Fact]
        public void Boss_catches_up_only_when_faster_than_normal_and_behind_for_a_while()
        {
            Assert.True(ReplayMotion.NeedsCatchUp(2, 1.5f, 0.3));
            Assert.False(ReplayMotion.NeedsCatchUp(2, 1.5f, 0.1));
            Assert.False(ReplayMotion.NeedsCatchUp(2, 0.9f, 5));
            Assert.False(ReplayMotion.NeedsCatchUp(1, 7, 5));
            Assert.False(ReplayMotion.NeedsCatchUp(0.5, 7, 5));
        }

        /// <summary>實例：2 倍速的鏡中奇遇，首領停在離紀錄 0.64 米的地方，月環多打到 D2。</summary>
        [Fact]
        public void Standing_boss_settles_on_the_recorded_position()
        {
            var recorded = new Vector3(100.0533f, 90.1655f, 0);
            Assert.True(ReplayMotion.NeedsSettle(2, 0.64f, recorded, recorded, recorded));
            Assert.True(ReplayMotion.NeedsSettle(0.5, 0.64f, recorded, recorded, recorded));
            Assert.False(ReplayMotion.NeedsSettle(1, 0.64f, recorded, recorded, recorded));
            Assert.False(ReplayMotion.NeedsSettle(2, 0.03f, recorded, recorded, recorded));
            var moving = recorded + new Vector3(0, 0.5f, 0);
            Assert.False(ReplayMotion.NeedsSettle(2, 0.64f, moving, recorded, recorded));
            Assert.False(ReplayMotion.NeedsSettle(2, 0.64f, recorded, recorded, moving));
        }
    }
}
