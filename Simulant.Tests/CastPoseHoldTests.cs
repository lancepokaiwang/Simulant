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
            Assert.True(CastPoseHold.ShouldHold(true, 0));
            Assert.False(CastPoseHold.ShouldHold(false, 0));
            Assert.False(CastPoseHold.ShouldHold(true, 0.5f));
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
        public void Targetability_and_tethers_do_not_release_the_held_pose()
        {
            Assert.False(CastPoseHold.ReleasesOn(ActorControlCategory.Targetable));
            Assert.False(CastPoseHold.ReleasesOn(ActorControlCategory.Tether));
        }
    }
}
