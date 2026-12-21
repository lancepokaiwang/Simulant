using Simulant.SimReplay;
using Simulant.Simulation.Runtime;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class ReplaySeekRegressionTests
    {
        private static PartyFrame Frame(double t, uint hp)
            => new PartyFrame
            {
                T = t,
                Members = new[]
                {
                    new ActorSample(0, 0, 0, 0, hp, 100, hp > 0),
                    new ActorSample(1, 0, 0, 0, 100, 100, true)
                }
            };

        [Fact]
        public void Rewind_across_raise_restores_life_cast_status_and_boss_order()
        {
            var record = new SimReplayRecord();
            record.Party.Add(Frame(0, 100));
            record.Party.Add(Frame(4, 0));
            record.Party.Add(Frame(8, 25));
            record.Party.Add(Frame(14, 100));
            record.Enmity.Add(new EnmityEvent { T = 4, Boss = "e1", Order = new[] { "p1" } });
            record.Enmity.Add(new EnmityEvent { T = 10, Boss = "e1", Order = new[] { "p0", "p1" } });
            record.Enmity.Add(new EnmityEvent { T = 10, Boss = "e2", Order = new[] { "p1" } });
            record.Statuses.Add(new StatusEvent
            {
                T = 8, Adding = true, Target = "p0", Source = "p1", StatusId = 43, Seconds = 5
            });
            record.LocalActions.Add(new LocalActionEvent
            {
                T = 9, End = 11, Kind = LocalPlayerActionKind.Cast, ActionId = 25871
            });
            var cast = Assert.Single(ReplayEvents.Practitioner(record, 0, false)).LocalAction;
            var chapters = new[]
            {
                new ReplaySegment { Key = "early", RecordedOrigin = 6, IsEntryPoint = true },
                new ReplaySegment { Key = "late", RecordedOrigin = 10, IsEntryPoint = true }
            };

            // 同場跳轉兩次，中間倒退到復活前。
            foreach (var target in new[] { 10d, 6d, 10d })
            {
                var plan = ReplaySeek.PlanFor(record, chapters, target, 0);
                Assert.NotNull(plan.Start);
                var t = plan.Start.RecordedOrigin;
                Assert.Equal(target, t);
                var state = ReplayState.ForSeek(record, t);
                var member = state.Party[0].Value;
                if (target == 6)
                {
                    Assert.False(member.Flag);
                    Assert.Equal(0u, member.Hp);
                    Assert.Empty(state.Statuses);
                    Assert.False(ReplayEvents.InProgressAt(cast, t));
                    Assert.Equal(new[] { "p1" }, ReplayEnmity.OrderAt(record, "e1", t));
                }
                else
                {
                    Assert.True(member.Flag);
                    Assert.Equal(25u, member.Hp);
                    Assert.Equal(3d, Assert.Single(state.Statuses).Remaining);
                    Assert.True(ReplayEvents.InProgressAt(cast, t));
                    Assert.Equal((1d, 3d), ReplayEvents.MapLocalAction(cast, t, 2));
                    Assert.Equal(new[] { "p0", "p1" }, ReplayEnmity.OrderAt(record, "e1", t));
                }
            }
        }

        [Theory]
        [InlineData(9.99)]
        [InlineData(10.00)]
        [InlineData(10.01)]
        public void Player_status_add_has_one_owner_across_seek_boundary(double addedAt)
        {
            const double cut = 10;
            var record = new SimReplayRecord();
            record.Party.Add(Frame(cut, 100));
            var add = new StatusEvent
            {
                T = addedAt, Target = "p0", Source = "p0", StatusId = 1,
                Adding = true, Seconds = 5, FromPlayerActions = true
            };
            record.Statuses.Add(add);

            // 還原與待播事件合計，同一筆新增狀態只能套用一次。
            var restored = ReplayState.ForSeek(record, cut).Statuses.Select(s => s.Event);
            var pending = ReplayEvents.Practitioner(record, 0, false)
                .Where(e => e.T >= cut && e.Kind == ReplayEventKind.StatusAdd)
                .Select(e => e.Status);
            Assert.Same(add, Assert.Single(restored.Concat(pending)));
        }

        [Fact]
        public void Exact_refresh_suppresses_previous_buff_but_preserves_encounter_status()
        {
            var record = new SimReplayRecord();
            foreach (var at in new[] { 8d, 10d })
                record.Statuses.Add(new StatusEvent { T = at, Target = "p0", Source = "p1",
                    StatusId = 42, Adding = true, Seconds = 5, FromPlayerActions = true });
            var encounter = new StatusEvent { T = 10, Target = "p0", Source = "e1",
                StatusId = 43, Adding = true, Seconds = 3 };
            record.Statuses.Add(encounter);
            Assert.Equal(2, ReplayState.At(record, 10).Statuses.Count);
            Assert.Same(encounter, Assert.Single(ReplayState.ForSeek(record, 10).Statuses).Event);
            Assert.Equal(2, ReplayState.ForSeek(record, 10.01).Statuses.Count);
        }
    }
}
