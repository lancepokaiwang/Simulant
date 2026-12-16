using Simulant.Game;
using Simulant.Simulation.Runtime;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>讀條條結束後保持詠唱姿勢的規則（繁中服分支，讀條後的停頓）。</summary>
    public class CastPoseHoldTests
    {
        [Fact]
        public void Holds_only_when_enabled_and_there_is_no_extra_cast_time()
        {
            Assert.True(CastPoseHold.ShouldHold(true, 0, true));
            Assert.False(CastPoseHold.ShouldHold(false, 0, true));
            Assert.False(CastPoseHold.ShouldHold(true, 0.5f, true));
        }

        [Fact]
        public void Invisible_helpers_never_hold_so_their_omens_clear_at_the_cast_end()
        {
            Assert.False(CastPoseHold.ShouldHold(true, 0, false));
        }

        [Fact]
        public void Fallback_is_one_second_unless_the_automatic_effect_comes_later()
        {
            Assert.Equal(1.0, CastPoseHold.FallbackSeconds(null), 3);
            Assert.Equal(1.0, CastPoseHold.FallbackSeconds(0.3), 3);
            Assert.Equal(2.1, CastPoseHold.FallbackSeconds(2.0), 3);
        }

        [Fact]
        public void Animation_related_actor_controls_release_the_held_pose()
        {
            Assert.True(CastPoseHold.ReleasesOn(ActorControlCategory.PlayActionTimeline));
            Assert.True(CastPoseHold.ReleasesOn(ActorControlCategory.SetRenderVisibility));
            Assert.True(CastPoseHold.ReleasesOn(ActorControlCategory.CancelCast));
        }

        [Fact]
        public void Self_effect_follows_the_cast_bar_like_the_logs()
        {
            // 〔FF Logs 9 場〕92 種讀條結束後，施放者本人出招的中位數都在 0.26～0.29 秒。
            Assert.Equal(0.28, CastPoseHold.SelfEffectAfterBar, 3);
        }

        [Fact]
        public void Self_effect_plays_only_while_holding_the_same_cast()
        {
            Assert.True(CastPoseHold.ShouldPlaySelfEffect(40246u, 40246u));
            Assert.False(CastPoseHold.ShouldPlaySelfEffect(null, 40246u));
            Assert.False(CastPoseHold.ShouldPlaySelfEffect(40269u, 40246u));
        }

        [Fact]
        public void Targetability_and_tethers_do_not_release_the_held_pose()
        {
            Assert.False(CastPoseHold.ReleasesOn(ActorControlCategory.Targetable));
            Assert.False(CastPoseHold.ReleasesOn(ActorControlCategory.Tether));
        }
    }
}
