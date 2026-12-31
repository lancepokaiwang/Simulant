using Simulant.SimReplay;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayStateTests
    {
        private static ActorSample At(float x, float y, uint hp = 100, bool flag = true) => new ActorSample(x, y, 0, 0, hp, 100, flag);

        private static SimReplayRecord Record()
        {
            var record = new SimReplayRecord();
            record.Party.Add(new PartyFrame { T = 0, Members = new[] { At(100, 100), At(90, 90) } });
            record.Party.Add(new PartyFrame { T = 10, Members = new[] { At(110, 100), At(90, 90, 0, false) } });
            record.EnemyFrames.Add(new EnemyFrame { T = 0, Reference = "eBoss", Sample = At(100, 80) });
            record.EnemyFrames.Add(new EnemyFrame { T = 10, Reference = "eBoss", Sample = At(100, 90, 50) });
            record.EnemyFrames.Add(new EnemyFrame { T = 1, Reference = "eAdd", Sample = At(80, 80) });
            record.EnemyFrames.Add(new EnemyFrame { T = 8, Reference = "eLate", Sample = At(70, 70) });
            return record;
        }

        private static StatusEvent Status(double t, bool adding, ushort id, string target, float seconds, bool fromPlayer = false,
            double? expiresAt = null)
            => new StatusEvent
            {
                T = t, Adding = adding, StatusId = id, Target = target, Source = "eBoss", Seconds = seconds,
                FromPlayerActions = fromPlayer,
                Detail = adding ? new StatusDetail(0, false, 0, false, 0, false, expiresAt) : (StatusDetail?)null
            };

        [Fact]
        public void Party_positions_and_life_at_a_time()
        {
            var state = ReplayState.At(Record(), 5);
            Assert.Equal(105, state.Party[0].Value.Position.X, 3);
            Assert.True(state.Party[1].Value.Flag);
            var later = ReplayState.At(Record(), 10);
            Assert.False(later.Party[1].Value.Flag);
        }

        [Fact]
        public void Enemies_that_appear_later_or_are_gone_are_not_included()
        {
            var state = ReplayState.At(Record(), 5);
            var references = state.Enemies.Select(enemy => enemy.Key).ToArray();
            Assert.Contains("eBoss", references);
            Assert.DoesNotContain("eLate", references);
            Assert.DoesNotContain("eAdd", references);
        }

        [Fact]
        public void Enemy_takes_the_latest_sample_before_the_time()
        {
            var state = ReplayState.At(Record(), 10);
            var boss = state.Enemies.Single(enemy => enemy.Key == "eBoss").Value;
            Assert.Equal(50u, boss.Hp);
        }

        [Fact]
        public void Active_statuses_have_their_remaining_time()
        {
            var record = Record();
            record.Statuses.Add(Status(2, true, 1, "p0", 10));
            record.Statuses.Add(Status(3, true, 2, "p1", 0));
            record.Statuses.Add(Status(1, true, 3, "p0", 3));
            record.Statuses.Add(Status(1, true, 4, "p0", 30));
            record.Statuses.Add(Status(4, false, 4, "p0", 0));
            var state = ReplayState.At(record, 5);
            var byId = state.Statuses.ToDictionary(status => status.Event.StatusId);
            Assert.Equal(7, byId[1].Remaining, 3);
            Assert.Equal(0, byId[2].Remaining, 3);
            Assert.False(byId.ContainsKey(3));
            Assert.False(byId.ContainsKey(4));
        }

        [Fact]
        public void Reapplied_status_uses_the_latest_application()
        {
            var record = Record();
            record.Statuses.Add(Status(1, true, 1, "p0", 5));
            record.Statuses.Add(Status(4, true, 1, "p0", 5));
            var state = ReplayState.At(record, 5);
            Assert.Equal(4, state.Statuses.Single().Remaining, 3);
        }

        /// <summary>沒有期限的狀態紀錄成無限大，要當成常駐（0），不能算出無限大的剩餘時間。</summary>
        [Fact]
        public void Status_without_an_end_is_restored_as_permanent()
        {
            var record = Record();
            record.Statuses.Add(Status(1, true, 1, "p0", 0, expiresAt: double.PositiveInfinity));
            Assert.Equal(0, ReplayState.At(record, 5).Statuses.Single().Remaining);
        }

        [Fact]
        public void Encounter_status_with_an_explicit_expiry_uses_it()
        {
            var record = Record();
            record.Statuses.Add(Status(1, true, 1, "p0", 99, expiresAt: 8));
            var state = ReplayState.At(record, 5);
            Assert.Equal(3, state.Statuses.Single().Remaining, 3);
        }

        [Fact]
        public void Empty_record_gives_an_empty_state()
        {
            var state = ReplayState.At(new SimReplayRecord(), 5);
            Assert.Empty(state.Party);
            Assert.Empty(state.Enemies);
            Assert.Empty(state.Statuses);
        }
    }
}
