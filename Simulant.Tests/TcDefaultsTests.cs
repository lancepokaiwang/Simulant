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
        public void Apocalypse_uses_tc_grouping_and_st_bait()
        {
            // P3-2 啟示：繁中服打法（攻略 PDF）與 ST 引導（使用者說明 2026-12-13）。
            Assert.Equal("SingleTcZ", TcDefaults.Find("P32启示", "Solution"));
            Assert.Equal("ST", TcDefaults.Find("P32启示", "BaitTank"));
            // 使用者決定（2026-12-18）：至黑之舞的模擬引導坦克預設開無敵；全程同名選項同一個值。
            Assert.Equal("True", TcDefaults.Find("P32启示", "DanceInvulnerable"));
            Assert.Equal("True", TcDefaults.Find("全程", "P3DanceInvulnerable"));
        }

        [Fact]
        public void Darklit_follows_the_p4_guide()
        {
            // P4-1 龍詩：攻略 PDF（ぬけまる P4）隨機圓後換水、雙坦接力（MT 最遠 → ST 最近）。全程的同名選項同一個值。
            Assert.Equal("AfterSpiritTaker", TcDefaults.Find("P41光与暗的龙诗", "WaterSwap"));
            Assert.Equal("MTThenST", TcDefaults.Find("P41光与暗的龙诗", "TankBait"));
            Assert.Equal("AfterSpiritTaker", TcDefaults.Find("全程", "P4WaterSwap"));
            Assert.Equal("MTThenST", TcDefaults.Find("全程", "P4TankBait"));
        }

        [Fact]
        public void Paradise_regained_waits_in_the_safe_tower()
        {
            // P5-2 復樂園：攻略 PDF（ぬけまる P5）DPS 四人先站安全側的塔。
            Assert.Equal("SafeTower", TcDefaults.Find("P52复乐园", "Wait"));
            Assert.Equal("SafeTower", TcDefaults.Find("全程", "P5Wait"));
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
