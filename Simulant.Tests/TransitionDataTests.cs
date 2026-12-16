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
        public void Frozen_shiva_faces_gaia_and_gaia_cracks_the_ice_before_the_crystals()
        {
            Assert.Equal(0.0, TransitionData.ShivaFrozenHeading, 3);
            Assert.Equal(1.0, TransitionData.GaiaCracksIceBeforeCrystals, 3);
            Assert.Equal(8205558u, TransitionData.GaiaIcecrusherVoice);
        }

        [Fact]
        public void Gaia_stays_kneeling_after_her_strikes()
        {
            Assert.Equal(1u, TransitionData.GaiaKneelModelState);
            Assert.Equal(1.0, TransitionData.GaiaKneelAfterStrike, 3);
            // 第一次敲冰到水晶出現之間就要跪下。
            Assert.True(TransitionData.GaiaKneelAfterStrike < TransitionData.GaiaCracksIceBeforeCrystals + 1.5);
        }

        [Fact]
        public void Junction_casts_on_gaia_then_she_becomes_the_oracle()
        {
            Assert.Equal(40179u, TransitionData.JunctionCastAction);
            Assert.Equal(1u, TransitionData.JunctionTether);
            Assert.Equal(3f, TransitionData.JunctionCastSeconds, 3);
            Assert.Equal(3.0, TransitionData.GaiaBecomesOracleAt, 3);
            Assert.Equal(4.0, TransitionData.UsurperLeavesAt, 3);
            Assert.True(TransitionData.JunctionCastSeconds <= TransitionData.GaiaBecomesOracleAt);
            Assert.True(TransitionData.GaiaBecomesOracleAt < TransitionData.UsurperLeavesAt);
            // P3 完整：暗之巫女 14.26 秒可以選中〔FF Logs〕，變身要在那之前。
            Assert.True(TransitionData.UsurperLeavesAt + TransitionData.LeaveDespawnDelay < 14.26);
        }

        [Fact]
        public void Usurper_and_oracle_merge_before_pandora_appears()
        {
            Assert.Equal(105.5f, TransitionData.OracleJoinPosition.X, 3);
            Assert.Equal(100f, TransitionData.OracleJoinPosition.Y, 3);
            Assert.Equal(11.5, TransitionData.MergeMoveAt, 3);
            Assert.Equal(13.5, TransitionData.MergeLeaveAt, 3);
            Assert.Equal(14.5, TransitionData.PandoraAppearsAt, 3);
            Assert.Equal(11.0, TransitionData.PandoraSpawnAt, 3);
            Assert.True(TransitionData.PullInAt < TransitionData.MergeMoveAt);
            Assert.True(TransitionData.MergeMoveAt < TransitionData.MergeLeaveAt);
            Assert.True(TransitionData.MergeLeaveAt < TransitionData.PandoraAppearsAt);
            // 生成約需 1 秒（FullRun.SpawnLead 的說明），留 2 秒以上。
            Assert.True(TransitionData.PandoraSpawnAt + 2 <= TransitionData.PandoraAppearsAt);
        }

        [Fact]
        public void Transition_camera_turns_after_the_knockdown_and_is_aimed_before_the_merge()
        {
            Assert.Equal(10.0, TransitionData.CameraAimAt, 3);
            Assert.Equal(2.5, TransitionData.CameraMoveSeconds, 3);
            // 全員擊倒之後才轉（玩家不會再走動），兩位首領合體離場前轉好。
            Assert.True(TransitionData.PullInAt < TransitionData.CameraAimAt);
            Assert.True(TransitionData.CameraAimAt + TransitionData.CameraMoveSeconds <= TransitionData.MergeLeaveAt);
        }

        [Fact]
        public void Transition_camera_is_restored_before_the_knockdown_ends()
        {
            Assert.Equal(72.0, TransitionData.CameraReleaseAt, 3);
            Assert.True(TransitionData.CameraReleaseAt + TransitionData.CameraMoveSeconds <= TransitionData.KnockdownEndsAt);
        }

        [Fact]
        public void Transition_camera_pulls_in_close_and_level()
        {
            Assert.Equal(0.05f, TransitionData.CameraElevation, 3);
            Assert.Equal(5f, TransitionData.CameraDistance, 3);
            Assert.Equal(0.6f, TransitionData.CameraFov, 3);
            Assert.Equal(1 / 30.0, TransitionData.CameraTickSeconds, 4);
        }

        [Theory]
        [InlineData(55u, 8205536u)]
        [InlineData(56u, 8205537u)]
        [InlineData(57u, 8205561u)]
        [InlineData(58u, 8205538u)]
        [InlineData(59u, 8205562u)]
        [InlineData(60u, 8205511u)]
        [InlineData(61u, 8205539u)]
        public void P4_to_p5_lines_without_table_voice_get_the_matched_voice(uint line, uint voice)
        {
            Assert.Equal(voice, TransitionData.P4ToP5VoiceOf(line));
        }

        [Theory]
        [InlineData(54u)]
        [InlineData(33u)]
        [InlineData(23u)]
        public void Lines_with_a_table_voice_get_no_extra_voice(uint line)
        {
            Assert.Equal(0u, TransitionData.P4ToP5VoiceOf(line));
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
