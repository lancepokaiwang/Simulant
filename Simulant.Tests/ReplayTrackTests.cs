using Simulant.SimReplay;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayTrackTests
    {
        private static ActorSample At(float x, float y, float heading = 0, uint hp = 100, bool alive = true)
            => new ActorSample(x, y, 0, heading, hp, 100, alive);

        private static PartyFrame Frame(double t, params ActorSample[] members) => new PartyFrame { T = t, Members = members };

        [Fact]
        public void Party_position_is_interpolated_between_frames()
        {
            var track = new ReplayTrack(new[] { Frame(0, At(100, 100)), Frame(1, At(110, 90)) }, new EnemyFrame[0]);
            Assert.True(track.TryParty(0, 0.5, out var point));
            Assert.Equal(105, point.Position.X, 3);
            Assert.Equal(95, point.Position.Y, 3);
        }

        [Fact]
        public void Heading_takes_the_short_way_across_pi()
        {
            var a = (float)(Math.PI - 0.1);
            var b = (float)(-Math.PI + 0.1);
            var track = new ReplayTrack(new[] { Frame(0, At(0, 0, a)), Frame(1, At(0, 0, b)) }, new EnemyFrame[0]);
            Assert.True(track.TryParty(0, 0.5, out var point));
            Assert.True(Math.Abs(Math.Abs(point.Heading) - Math.PI) < 0.01);
        }

        [Fact]
        public void Times_outside_the_recording_use_the_end_points()
        {
            var track = new ReplayTrack(new[] { Frame(1, At(100, 100)), Frame(2, At(110, 100)) }, new EnemyFrame[0]);
            Assert.True(track.TryParty(0, 0, out var before));
            Assert.Equal(100, before.Position.X, 3);
            Assert.True(track.TryParty(0, 9, out var after));
            Assert.Equal(110, after.Position.X, 3);
        }

        [Fact]
        public void Life_and_hp_come_from_the_previous_frame()
        {
            var track = new ReplayTrack(new[] { Frame(0, At(0, 0, hp: 80)), Frame(1, At(0, 0, hp: 0, alive: false)) }, new EnemyFrame[0]);
            Assert.True(track.TryParty(0, 0.9, out var point));
            Assert.True(point.Flag);
            Assert.Equal(80u, point.Hp);
            Assert.True(track.TryParty(0, 1, out var dead));
            Assert.False(dead.Flag);
        }

        [Fact]
        public void Missing_slot_or_inactive_samples_are_not_a_track()
        {
            var inactive = new ActorSample(0, 0, 0, 0, 0, 0, false);
            var track = new ReplayTrack(new[] { Frame(0, At(5, 5), inactive), Frame(1, At(5, 5), inactive) }, new EnemyFrame[0]);
            Assert.False(track.TryParty(1, 0.5, out _));
            Assert.False(track.TryParty(7, 0.5, out _));
        }

        [Fact]
        public void Inactive_samples_are_skipped_inside_a_track()
        {
            var inactive = new ActorSample(0, 0, 0, 0, 0, 0, false);
            var track = new ReplayTrack(new[] { Frame(0, At(100, 100)), Frame(1, inactive), Frame(2, At(102, 100)) }, new EnemyFrame[0]);
            Assert.True(track.TryParty(0, 1, out var point));
            Assert.Equal(101, point.Position.X, 3);
        }

        [Fact]
        public void Enemy_track_is_interpolated_by_reference()
        {
            var enemies = new[]
            {
                new EnemyFrame { T = 0, Reference = "e1", Sample = At(100, 80) },
                new EnemyFrame { T = 0, Reference = "e2", Sample = At(0, 0) },
                new EnemyFrame { T = 2, Reference = "e1", Sample = At(100, 100) },
            };
            var track = new ReplayTrack(new PartyFrame[0], enemies);
            Assert.True(track.TryEnemy("e1", 1, out var point));
            Assert.Equal(90, point.Position.Y, 3);
            Assert.False(track.TryEnemy("e9", 1, out _));
        }

        [Fact]
        public void Close_targets_stay()
        {
            var plan = ReplayMotion.Plan(new Vector3(100, 100, 0), new Vector3(100.01f, 100, 0), 0.1);
            Assert.Equal(MotionKind.Stay, plan.Kind);
        }

        [Fact]
        public void Walking_speed_becomes_the_speed_parameter()
        {
            var plan = ReplayMotion.Plan(new Vector3(100, 100, 0), new Vector3(100.6f, 100, 0), 0.1);
            Assert.Equal(MotionKind.Walk, plan.Kind);
            Assert.Equal(60, plan.SpeedParam);
        }

        [Fact]
        public void Slow_walking_is_at_least_one()
        {
            var plan = ReplayMotion.Plan(new Vector3(100, 100, 0), new Vector3(100.03f, 100, 0), 1);
            Assert.Equal(MotionKind.Walk, plan.Kind);
            Assert.Equal(1, plan.SpeedParam);
        }

        [Fact]
        public void Long_or_fast_moves_teleport()
        {
            Assert.Equal(MotionKind.Teleport, ReplayMotion.Plan(new Vector3(100, 100, 0), new Vector3(107, 100, 0), 2).Kind);
            Assert.Equal(MotionKind.Teleport, ReplayMotion.Plan(new Vector3(100, 100, 0), new Vector3(105, 100, 0), 0.1).Kind);
        }
    }
}
