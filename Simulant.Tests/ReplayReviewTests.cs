using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using Simulant.SimReplay;
using Simulant.Simulation.Timeline;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayReviewTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(9.99, 0)]
        [InlineData(10, 0)]
        [InlineData(128.75, 118.75)]
        public void Death_review_clamps_at_start(double death, double expected)
            => Assert.Equal(expected, ReplayReview.BeforeDeath(death));

        [Fact]
        public void Named_casts_round_trip_and_failures_survive_without_an_end_marker()
        {
            var line = SimReplayLines.BossCast(10.25, 4811, "神聖審判");
            var record = SimReplayReader.Read(new StringReader(SimReplayLines.Header() + "\n" + line + "\n" + line));
            record.Lives.Add(new LifeEvent { T = 11, Died = true, Slot = 6 });
            record.Lives.Add(new LifeEvent { T = 12, Died = false, Slot = 6 });
            record.Judgements.Add(new JudgementEvent { T = 11, Outcome = "fatal", Name = "判定", Slots = new[] { 6 } });
            record.Judgements.Add(new JudgementEvent { T = 12, Outcome = "warn", Name = "警告" });
            record.Judgements.Add(new JudgementEvent { T = 14, Outcome = "ok", Name = "通過" });
            record.LimitBreaks.Add(new LimitBreakEvent { T = 9, Level = 3 });
            var events = ReplayReview.Events(record, 8, Array.Empty<ReplayChapter>()).ToList();
            Assert.Equal(5, events.Count);
            Assert.Contains(events, x => x.Time == 10.25 && x.Label.Contains("神聖審判"));
            Assert.Contains(events, x => x.DeathSlot == 6 && x.Label.Contains("D3"));
            Assert.Contains(events, x => x.Label.Contains("LB3"));
            Assert.Equal(2, events.Count(x => x.Failure));
        }

        [Fact]
        public void Old_records_fall_back_to_mechanics_and_keep_failures_once()
        {
            var record = new SimReplayRecord();
            record.Judgements.Add(new JudgementEvent { T = 5, Name = "A", Outcome = "warn" });
            var items = ReplayReview.Events(record, 4, new[] {
                new ReplayChapter { Target = 5, Name = "A", IsMechanic = true },
                new ReplayChapter { Target = 6, Name = "B", IsMechanic = true },
                new ReplayChapter { Target = 8, Name = "P2" }
            }).ToArray();
            Assert.Equal(2, items.Length);
            Assert.True(items[0].Failure);
            Assert.Equal("B", items[1].Label);
        }

        [Theory]
        [InlineData(0.25, 15)]
        [InlineData(0.5, 30)]
        [InlineData(1, 60)]
        [InlineData(2, 120)]
        public void Playback_rates_scale_walk_speed_and_simulation_time(double rate, int speed)
        {
            var motion = ReplayMotion.Plan(Vector3.Zero, new Vector3(0.6f, 0, 0), 0.1, rate);
            Assert.Equal(speed, (int)motion.SpeedParam);
            Assert.Equal(MotionKind.Teleport, ReplayMotion.Plan(Vector3.Zero, new Vector3(8, 0, 0), 0.1, rate).Kind);
            using (var clock = new SimScheduler())
            {
                Assert.Equal(1, clock.ReplayRate);
                clock.ReplayRate = rate;
                clock.Start();
                var start = clock.ElapsedSeconds;
                var elapsed = Stopwatch.StartNew();
                Thread.Sleep(100);
                clock.Pause();
                elapsed.Stop();
                var frozen = clock.ElapsedSeconds;
                Assert.InRange(Math.Abs(frozen - start - elapsed.Elapsed.TotalSeconds * rate), 0, 0.06);
                clock.ReplayRate = 1;
                Assert.Equal(frozen, clock.ElapsedSeconds, 6);
                Assert.Throws<ArgumentOutOfRangeException>(() => clock.ReplayRate = 0);
            }
        }

        [Fact]
        public void Rate_change_wakes_a_waiting_scheduler()
        {
            using (var clock = new SimScheduler())
            using (var fired = new ManualResetEventSlim())
            {
                clock.ReplayRate = 0.25;
                clock.ScheduleAfter(0.4, fired.Set);
                clock.Start();
                Assert.False(fired.Wait(60));
                clock.ReplayRate = 2;
                Assert.True(fired.Wait(1200));
            }
        }
    }
}
