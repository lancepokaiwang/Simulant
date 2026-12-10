using Simulant.Core.Logging;
using Xunit;

namespace Simulant.Tests
{
    public class NodeTraceFilterTests
    {
        [Fact]
        public void The_first_occurrences_of_a_name_are_all_logged()
        {
            var filter = new NodeTraceFilter(burst: 3, interval: 5);
            for (var i = 0; i < 3; i++)
            {
                Assert.True(filter.ShouldLog("電網檢查", i * 0.1, out var suppressed));
                Assert.Equal(0, suppressed);
            }
        }

        [Fact]
        public void After_the_burst_a_name_is_logged_once_per_interval_with_the_skipped_count()
        {
            var filter = new NodeTraceFilter(burst: 2, interval: 5);
            Assert.True(filter.ShouldLog("電網檢查", 0.0, out _));
            Assert.True(filter.ShouldLog("電網檢查", 0.1, out _));

            Assert.False(filter.ShouldLog("電網檢查", 0.2, out _));
            Assert.False(filter.ShouldLog("電網檢查", 3.0, out _));

            Assert.True(filter.ShouldLog("電網檢查", 5.2, out var suppressed));
            Assert.Equal(2, suppressed);
            Assert.False(filter.ShouldLog("電網檢查", 5.3, out _));
        }

        [Fact]
        public void Different_names_are_counted_separately()
        {
            var filter = new NodeTraceFilter(burst: 1, interval: 5);
            Assert.True(filter.ShouldLog("甲", 0, out _));
            Assert.False(filter.ShouldLog("甲", 0.1, out _));
            Assert.True(filter.ShouldLog("乙", 0.1, out _));
            Assert.True(filter.ShouldLog(null, 0.1, out _));
        }
    }
}
