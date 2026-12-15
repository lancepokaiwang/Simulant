using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayEnmityRestoreSetTests
    {
        [Fact]
        public void Same_boss_needs_restore_only_once()
        {
            var set = new ReplayEnmityRestoreSet();
            var boss = new object();
            Assert.True(set.NeedsRestore(boss));
            Assert.False(set.NeedsRestore(boss));
            Assert.False(set.NeedsRestore(boss));
        }

        [Fact]
        public void Boss_marked_at_segment_start_is_not_reported_later()
        {
            var set = new ReplayEnmityRestoreSet();
            var boss = new object();
            set.MarkRestored(boss);
            Assert.False(set.NeedsRestore(boss));
        }

        [Fact]
        public void Different_bosses_are_tracked_separately()
        {
            var set = new ReplayEnmityRestoreSet();
            var restoredAtStart = new object();
            var late = new object();
            set.MarkRestored(restoredAtStart);
            Assert.True(set.NeedsRestore(late));
            Assert.False(set.NeedsRestore(restoredAtStart));
            Assert.False(set.NeedsRestore(late));
        }

        [Fact]
        public void Null_boss_never_needs_restore()
        {
            Assert.False(new ReplayEnmityRestoreSet().NeedsRestore(null));
        }

        [Fact]
        public void Targeting_outside_replay_or_while_inactive_does_not_use_up_the_restore()
        {
            var set = new ReplayEnmityRestoreSet();
            var boss = new object();
            Assert.False(set.NeedsRestoreWhenTargeted(boss, replaying: false, active: true));
            Assert.False(set.NeedsRestoreWhenTargeted(boss, replaying: true, active: false));
            Assert.True(set.NeedsRestoreWhenTargeted(boss, replaying: true, active: true));
            Assert.False(set.NeedsRestoreWhenTargeted(boss, replaying: true, active: true));
        }

        [Fact]
        public void Targeting_a_boss_restored_at_segment_start_is_not_restored_again()
        {
            var set = new ReplayEnmityRestoreSet();
            var boss = new object();
            set.MarkRestored(boss);
            Assert.False(set.NeedsRestoreWhenTargeted(boss, replaying: true, active: true));
        }
    }
}
