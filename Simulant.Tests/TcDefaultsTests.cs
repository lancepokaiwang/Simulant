using Simulant.Core;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    // 繁中服常用打法的預設選項（繁中服分支新增）。
    public class TcDefaultsTests
    {
        [Fact]
        public void Listed_option_returns_its_value()
            => Assert.Equal("JP", TcDefaults.Find("P31时间压缩绝", "Solution"));

        [Fact]
        public void Unlisted_option_or_preset_keeps_the_original_default()
        {
            Assert.Null(TcDefaults.Find("P31时间压缩绝", "Initial"));
            Assert.Null(TcDefaults.Find("沒有這個預設", "Solution"));
            Assert.Null(TcDefaults.Find(null, "Solution"));
        }

        [Fact]
        public void Every_key_is_a_preset_name_and_a_property_name()
            => Assert.All(TcDefaults.Keys, key => Assert.Equal(2, key.Split('.').Length));

        [Fact]
        public void Red_priority_for_crystallize_time_is_the_eight_slot_order()
        {
            var value = TcDefaults.Find("P42时间结晶", "RedPriority");
            Assert.Equal("12345678", new string(value.OrderBy(c => c).ToArray()));
        }
    }
}
