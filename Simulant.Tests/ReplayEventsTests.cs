using Simulant.SimReplay;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayEventsTests
    {
        private static SimReplayRecord Record()
        {
            var record = new SimReplayRecord();
            record.Actions.Add(new ActionEvent { T = 5, ActionId = 100, FromPlayerActions = true });
            record.Actions.Add(new ActionEvent { T = 3, ActionId = ReplayEvents.ProvokeAction, FromPlayerActions = false });
            record.Actions.Add(new ActionEvent { T = 4, ActionId = ReplayEvents.ShirkAction, FromPlayerActions = false });
            record.Actions.Add(new ActionEvent { T = 6, ActionId = 4240, FromPlayerActions = false });
            record.LimitBreaks.Add(new LimitBreakEvent { T = 7, Reference = "p0", Level = 3 });
            record.LimitBreaks.Add(new LimitBreakEvent { T = 8, Reference = "p5", Level = 1 });
            record.Statuses.Add(new StatusEvent { T = 2, Adding = true, StatusId = 1, FromPlayerActions = true });
            record.Statuses.Add(new StatusEvent { T = 9, Adding = false, StatusId = 1, FromPlayerActions = true });
            record.Statuses.Add(new StatusEvent { T = 1, Adding = true, StatusId = 2, FromPlayerActions = false });
            return record;
        }

        [Fact]
        public void Practitioner_events_are_selected_and_sorted()
        {
            var events = ReplayEvents.Practitioner(Record(), self: 0, demo: false);
            Assert.Equal(new[]
            {
                ReplayEventKind.StatusAdd, ReplayEventKind.Provoke, ReplayEventKind.Shirk, ReplayEventKind.Action,
                ReplayEventKind.LimitBreak, ReplayEventKind.StatusRemove
            }, events.Select(e => e.Kind).ToArray());
            Assert.Equal(100u, events.Single(e => e.Kind == ReplayEventKind.Action).Action.ActionId);
            Assert.Equal(3, events.Single(e => e.Kind == ReplayEventKind.LimitBreak).LimitBreak.Level);
        }

        [Fact]
        public void Demo_recordings_have_no_practitioner_limit_break()
        {
            var events = ReplayEvents.Practitioner(Record(), self: 0, demo: true);
            Assert.DoesNotContain(events, e => e.Kind == ReplayEventKind.LimitBreak);
        }

        [Fact]
        public void Local_player_actions_are_replayed_in_time_order()
        {
            // 繁中服分支（2026-12-19）：練習者本人的出手紀錄（LA 行）。讀條的行在讀條結束時才寫，所以檔案裡排在後面。
            var record = Record();
            record.LocalActions.Add(new LocalActionEvent { T = 5.5, End = 5.5, ActionId = 3543, Kind = Simulant.Simulation.Runtime.LocalPlayerActionKind.Instant });
            record.LocalActions.Add(new LocalActionEvent { T = 3.5, End = 5.2, ActionId = 25871, Kind = Simulant.Simulation.Runtime.LocalPlayerActionKind.Cast });

            var events = ReplayEvents.Practitioner(record, self: 0, demo: false);
            var local = events.Where(e => e.Kind == ReplayEventKind.LocalAction).ToArray();
            Assert.Equal(new[] { 25871u, 3543u }, local.Select(e => e.LocalAction.ActionId).ToArray());
            Assert.Equal(new[] { 3.5, 5.5 }, local.Select(e => e.T).ToArray());
            Assert.Equal(events.OrderBy(e => e.T).Select(e => e.T).ToArray(), events.Select(e => e.T).ToArray());
        }

        [Fact]
        public void Demo_recordings_have_no_practitioner_local_actions()
        {
            var record = Record();
            record.LocalActions.Add(new LocalActionEvent { T = 5.5, End = 5.5, ActionId = 3543 });
            Assert.DoesNotContain(ReplayEvents.Practitioner(record, self: 0, demo: true), e => e.Kind == ReplayEventKind.LocalAction);
        }

        [Fact]
        public void Empty_record_has_no_events()
            => Assert.Empty(ReplayEvents.Practitioner(new SimReplayRecord(), 0, false));
    }
}
