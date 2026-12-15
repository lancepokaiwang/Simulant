using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayEnmityTests
    {
        private readonly SimReplayRecord record = new SimReplayRecord();

        public ReplayEnmityTests()
        {
            record.Enmity.Add(new EnmityEvent { T = 5, Boss = "e1", Order = new[] { "p0", "p1", "p2" } });
            record.Enmity.Add(new EnmityEvent { T = 20, Boss = "e1", Order = new[] { "p1", "p0", "p2" } });
            record.Enmity.Add(new EnmityEvent { T = 20, Boss = "e2", Order = new[] { "p3" } });
        }

        [Fact]
        public void Order_is_the_last_change_at_or_before_the_time()
        {
            Assert.Equal(new[] { "p0", "p1", "p2" }, ReplayEnmity.OrderAt(record, "e1", 19.9));
            Assert.Equal(new[] { "p1", "p0", "p2" }, ReplayEnmity.OrderAt(record, "e1", 20));
            Assert.Equal(new[] { "p1", "p0", "p2" }, ReplayEnmity.OrderAt(record, "e1", 500));
        }

        [Fact]
        public void Order_is_null_before_the_first_change()
        {
            Assert.Null(ReplayEnmity.OrderAt(record, "e1", 4.9));
            Assert.Null(ReplayEnmity.OrderAt(record, "e3", 500));
            Assert.Null(ReplayEnmity.OrderAt(new SimReplayRecord(), "e1", 10));
        }

        [Fact]
        public void Order_belongs_to_the_asked_boss()
            => Assert.Equal(new[] { "p3" }, ReplayEnmity.OrderAt(record, "e2", 20));

        [Fact]
        public void Percentages_follow_the_order()
            => Assert.Equal(new[] { 85, 100, 30, 28, 0, 0, 0, 0 }, ReplayEnmity.Percentages(new[] { "p1", "p0", "p2", "p3" }, 8));

        [Fact]
        public void Percentages_ignore_references_outside_the_party()
            => Assert.Equal(new[] { 0, 0, 100, 0, 0, 0, 0, 0 }, ReplayEnmity.Percentages(new[] { "me", "p9", "p2", "-", "p2" }, 8));
    }
}
