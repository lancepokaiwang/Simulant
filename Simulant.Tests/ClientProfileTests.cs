using Simulant.Game;
using Xunit;

namespace Simulant.Tests
{
    public class ClientProfileTests
    {
        [Fact]
        public void Detect_maps_the_73_signature_to_the_traditional_chinese_client()
        {
            Assert.Same(ClientProfile.Tc73, ClientProfile.Detect(true));
            Assert.Same(ClientProfile.Global758, ClientProfile.Detect(false));
            Assert.True(ClientProfile.Tc73.Legacy73);
            Assert.False(ClientProfile.Global758.Legacy73);
        }

        [Fact]
        public void Every_profile_can_be_looked_up_by_its_choice()
        {
            foreach (var profile in ClientProfile.All)
                Assert.Same(profile, ClientProfile.Of(profile.Choice));
        }

        [Fact]
        public void Resolve_follows_detection_unless_the_user_forced_a_profile()
        {
            Assert.Same(ClientProfile.Tc73, ClientProfile.Resolve(ClientProfileChoice.Auto, ClientProfile.Tc73));
            Assert.Same(ClientProfile.Global758, ClientProfile.Resolve(ClientProfileChoice.Global758, ClientProfile.Tc73));
            Assert.Same(ClientProfile.Tc73, ClientProfile.Resolve(ClientProfileChoice.Tc73, ClientProfile.Global758));
        }

        [Theory]
        // 連線時手動指定國際服，改回自動（偵測到繁中服）→ 要重新連線。
        [InlineData(ClientProfileChoice.Auto, true, false, true)]
        // 採用的版本沒有變 → 不重新連線。
        [InlineData(ClientProfileChoice.Auto, true, true, false)]
        [InlineData(ClientProfileChoice.Tc73, true, true, false)]
        [InlineData(ClientProfileChoice.Global758, true, false, false)]
        // 改成手動指定另一個版本 → 要重新連線。
        [InlineData(ClientProfileChoice.Global758, true, true, true)]
        [InlineData(ClientProfileChoice.Tc73, false, false, true)]
        public void Saving_reconnects_only_when_the_active_profile_would_change(ClientProfileChoice stored,
            bool detectedTc, bool activeTc, bool expected)
            => Assert.Equal(expected, ClientProfile.NeedsReconnect(stored,
                detectedTc ? ClientProfile.Tc73 : ClientProfile.Global758,
                activeTc ? ClientProfile.Tc73 : ClientProfile.Global758));

        [Fact]
        public void Saving_before_the_first_connection_does_not_reconnect()
            => Assert.False(ClientProfile.NeedsReconnect(ClientProfileChoice.Tc73, null, ClientProfile.Global758));

        [Fact]
        public void The_dropdown_shows_the_detected_profile_when_nothing_is_forced()
        {
            Assert.Equal(ClientProfileChoice.Tc73, ClientProfile.Shown(ClientProfileChoice.Auto, ClientProfile.Tc73));
            Assert.Equal(ClientProfileChoice.Global758, ClientProfile.Shown(ClientProfileChoice.Global758, ClientProfile.Tc73));
            // 尚未連線：顯示第一項。
            Assert.Equal(ClientProfile.All[0].Choice, ClientProfile.Shown(ClientProfileChoice.Auto, null));
        }

        [Theory]
        // 已偵測到繁中服：選繁中服 → 交回自動；選另一個 → 手動指定。
        [InlineData(ClientProfileChoice.Tc73, ClientProfileChoice.Tc73, ClientProfileChoice.Auto, true, ClientProfileChoice.Auto)]
        [InlineData(ClientProfileChoice.Global758, ClientProfileChoice.Tc73, ClientProfileChoice.Auto, true, ClientProfileChoice.Global758)]
        // 原本手動指定了國際服，改回偵測到的繁中服 → 恢復自動。
        [InlineData(ClientProfileChoice.Tc73, ClientProfileChoice.Global758, ClientProfileChoice.Global758, true, ClientProfileChoice.Auto)]
        // 尚未連線：沒動下拉選單 → 維持原設定；有改動 → 手動指定。
        [InlineData(ClientProfileChoice.Global758, ClientProfileChoice.Global758, ClientProfileChoice.Auto, false, ClientProfileChoice.Auto)]
        [InlineData(ClientProfileChoice.Tc73, ClientProfileChoice.Global758, ClientProfileChoice.Auto, false, ClientProfileChoice.Tc73)]
        [InlineData(ClientProfileChoice.Tc73, ClientProfileChoice.Tc73, ClientProfileChoice.Tc73, false, ClientProfileChoice.Tc73)]
        public void Saving_stores_auto_whenever_the_choice_matches_detection(ClientProfileChoice chosen, ClientProfileChoice shown,
            ClientProfileChoice stored, bool detectedTc, ClientProfileChoice expected)
            => Assert.Equal(expected, ClientProfile.ToStore(chosen, shown, stored, detectedTc ? ClientProfile.Tc73 : null));
    }
}
