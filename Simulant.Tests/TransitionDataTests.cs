using Simulant.Content.U7a.Data;
using System;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>絕伊甸轉場演出的時間表對照測試（數值來源〔FF Logs〕9 場公開紀錄的中位數，推論值另外註明）。</summary>
    public class TransitionDataTests
    {
        [Fact]
        public void Absolute_zero_timings_match_the_nine_log_medians()
        {
            Assert.Equal(9.7f, TransitionData.AbsoluteZeroCastSeconds, 3);
            Assert.Equal(9.97, TransitionData.AbsoluteZeroResolveAt, 3);
            Assert.Equal(33.65, TransitionData.GaiaTetherAt, 3);
            Assert.Equal(35.74, TransitionData.CrystalTethersAt, 3);
        }

        [Fact]
        public void Gaia_appears_after_the_freeze_by_the_inferred_delay()
        {
            Assert.Equal(2.5, TransitionData.GaiaAppearsAfterFreeze, 3);
        }

        [Fact]
        public void Gaia_stands_south_of_center_facing_north()
        {
            Assert.Equal(100f, TransitionData.GaiaPosition.X, 3);
            Assert.Equal(110f, TransitionData.GaiaPosition.Y, 3);
            Assert.Equal(Math.PI, TransitionData.GaiaHeading, 3);
        }

        [Fact]
        public void Tether_ids_come_from_the_game_data()
        {
            Assert.Equal(112u, TransitionData.GaiaTether);
            Assert.Equal(8u, TransitionData.IceTether);
            Assert.Equal(37u, TransitionData.DarkCrystalTether);
        }

        [Fact]
        public void P4_to_p5_timings_match_the_nine_log_medians()
        {
            Assert.Equal(8.74, TransitionData.UsurperVisualAt, 3);
            Assert.Equal(94.5f, TransitionData.UsurperVisualPosition.X, 3);
            Assert.Equal(100f, TransitionData.UsurperVisualPosition.Y, 3);
            Assert.Equal(0.0, TransitionData.UsurperVisualHeading, 3);
            Assert.Equal(9.64, TransitionData.PullInAt, 3);
            Assert.Equal(100f, TransitionData.PullInPosition.X, 3);
            Assert.Equal(115f, TransitionData.PullInPosition.Y, 3);
            Assert.Equal(Math.PI, TransitionData.PullInHeading, 3);
            Assert.Equal(76.85, TransitionData.KnockdownEndsAt, 3);
            Assert.Equal(0x9D27u, TransitionData.UsurperVisual);
            Assert.Equal(0x9D28u, TransitionData.PullIn);
        }

        [Fact]
        public void Utopian_sky_vanish_uses_the_no_motion_warp_after_the_inferred_delay()
        {
            Assert.Equal((ushort)7740, TransitionData.UtopianSkyVanishTimeline);
            Assert.Equal(2.0, TransitionData.UtopianSkyVanishDelay, 3);
        }

        [Fact]
        public void Other_transition_values_match_the_nine_log_medians()
        {
            Assert.Equal((ushort)2056, TransitionData.ShivaFrozenStatus);
            Assert.Equal(26.11, TransitionData.ShivaFrozenStatusAt, 3);
            Assert.Equal(0.09, TransitionData.MemorysEndSelfBeforeRaidwide, 3);
        }

        [Fact]
        public void Appear_and_leave_timelines_follow_the_original_author()
        {
            Assert.Equal((ushort)7747, TransitionData.AppearTimeline);
            Assert.Equal((ushort)7737, TransitionData.LeaveTimeline);
            Assert.Equal(0.3, TransitionData.DefeatFadeOutAfter, 3);
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(TransitionData.AbsoluteZeroCastSeconds < TransitionData.AbsoluteZeroResolveAt);
            Assert.True(TransitionData.GaiaTetherAt < TransitionData.CrystalTethersAt);
            Assert.True(TransitionData.UsurperVisualAt < TransitionData.PullInAt);
            Assert.True(TransitionData.PullInAt < TransitionData.KnockdownEndsAt);
            // P4完整.TransitionToP5（P4 結束到 P5 零點）是 77.1 秒；擊倒要在那之前解除。
            Assert.True(TransitionData.KnockdownEndsAt < 77.1);
        }
    }
}
