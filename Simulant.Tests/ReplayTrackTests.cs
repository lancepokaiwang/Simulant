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

        [Theory]
        [InlineData(null, -1)]
        [InlineData("P32", 0)]
        public void Exact_input_round_trips_without_applying_latency_twice(string key, int occurrence)
        {
            var position = new Vector2(109.98765f, 91.123456f);
            var points = new System.Collections.Generic.Dictionary<int, Vector2> { [4] = position };
            var line = SimReplayLines.Judgement(33.3, "啟示地火", "ok", new int[0], key, occurrence, points);
            var record = SimReplayReader.Read(new System.IO.StringReader(SimReplayLines.Header() + "\n" + line));
            var compare = new ReplayJudgements(record.Judgements);
            var j = compare.TakeInput("啟示地火", 33.31, key, occurrence);
            Assert.NotNull(j);
            Assert.Equal(position, ReplayJudgements.Position(j, 4, null, 4, false, 0.568, Vector2.Zero));
            Assert.Equal(Vector2.One, ReplayJudgements.Position(j, -1, null, 4, false, 0, Vector2.One));
            Assert.NotNull(compare.Observe(33.31, "啟示地火", "fail", new[] { 4 }));
        }

        [Fact]
        public void Farthest_target_uses_recorded_positions_with_latency_only_for_the_player()
        {
            // 2026-12-23 回報的龍詩最遠死刑：練習者（0 號）往外走、隊友（1 號）往場中走，暗之巫女在 (102.3, 108.5)。
            // 照紀錄的位置練習者最遠；延遲只扣練習者，示範模式不扣。
            var track = new ReplayTrack(new[]
            {
                Frame(63.00, At(87.9f, 105.0f), At(98.56f, 92.79f)),
                Frame(63.20, At(86.68f, 104.5f), At(98.54f, 92.79f)),
                Frame(63.78, At(83.3f, 102.9f), At(98.23f, 95.45f))
            }, null);
            const double now = 63.78, latency = 0.58;
            Assert.True(track.TryParty(0, ReplayTrack.JudgementTime(now, 0, 0, false, latency), out var self));
            Assert.True(track.TryParty(1, ReplayTrack.JudgementTime(now, 1, 0, false, latency), out var other));
            Assert.Equal(86.68f, self.Position.X, 2);
            Assert.Equal(95.45f, other.Position.Y, 2);
            var boss = new Vector3(102.3f, 108.5f, 0);
            Assert.True(Vector3.Distance(self.Position, boss) > Vector3.Distance(other.Position, boss) + 2);
            Assert.Equal(now, ReplayTrack.JudgementTime(now, 0, 0, true, latency));
        }

        [Fact]
        public void Legacy_input_is_sampled_at_judgement_time_not_display_time()
        {
            var track = new ReplayTrack(new[] { Frame(32, At(0, 0)), Frame(33, At(10, 0)) }, null);
            var j = new JudgementEvent { T = 32.75 };
            Assert.Equal(7.5f, ReplayJudgements.Position(j, 0, track, 4, false, 0.5, Vector2.Zero).X);
            Assert.Equal(2.5f, ReplayJudgements.Position(j, 0, track, 0, false, 0.5, Vector2.Zero).X);
            Assert.Equal(7.5f, ReplayJudgements.Position(j, 0, track, 0, true, 0.5, Vector2.Zero).X);
        }

        [Theory]
        [InlineData("碎靈一擊分散", 21.7214, 0.934, 93.949707f, 97.5814209f)]
        [InlineData("至黑之舞死刑", 40.0838, 0, 82.2984772f, 99.970192f)]
        public void Target_lock_uses_recorded_center_before_damage_without_consuming_next_hit(
            string name, double time, double lead, float x, float y)
        {
            var line = SimReplayLines.Judgement(time, name, "ok", new[] { 1 },
                positions: new System.Collections.Generic.Dictionary<int, Vector2> { [1] = new Vector2(x, y) });
            var j = SimReplayReader.Read(new System.IO.StringReader(SimReplayLines.Header() + "\n" + line)).Judgements[0];
            var next = new JudgementEvent { Name = name, T = time + 3 };
            var c = new ReplayJudgements(new[] { j, next });
            var input = c.TakeInput(name, time - lead + lead, null, -1, consume: false);
            Assert.Same(j, input);
            Assert.Equal(new Vector2(x, y), ReplayJudgements.Position(input, 1, null, 0, false, 0.567, Vector2.One, lead));
            Assert.Same(j, c.TakeInput(name, time, null, -1));
            Assert.Same(next, c.TakeInput(name, time + 3, null, -1));
        }

        [Fact]
        public void Legacy_delayed_lock_samples_before_the_animation()
        {
            var track = new ReplayTrack(new[] { Frame(10, At(0, 0)), Frame(12, At(20, 0)) }, null);
            var j = new JudgementEvent { T = 11.934 };
            Assert.Equal(10f, ReplayJudgements.Position(j, 0, track, 1, false, 0.5, Vector2.One, 0.934).X, 4);
            Assert.Equal(5f, ReplayJudgements.Position(j, 0, track, 0, false, 0.5, Vector2.One, 0.934).X, 4);
        }

        [Fact]
        public void Grouped_inputs_are_reserved_before_results_and_respect_seek()
        {
            var a = new JudgementEvent { T = 33, Name = "火", SegmentKey = "p", SegmentOccurrence = 1 };
            var b = new JudgementEvent { T = 33, Name = "火", SegmentKey = "p", SegmentOccurrence = 1 };
            var c = new ReplayJudgements(new[] { new JudgementEvent { T = 10, Name = "火" }, a, b }, 30);
            Assert.Null(c.TakeInput("火", 33, "p", 0));
            Assert.Same(a, c.TakeInput("火", 33, "p", 1));
            Assert.Same(b, c.TakeInput("火", 33, "p", 1));
            Assert.Null(c.TakeInput("火", 33, "p", 1));
            Assert.Null(new ReplayJudgements(new[] { a }).TakeInput("火", 50, "p", 1));
        }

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
