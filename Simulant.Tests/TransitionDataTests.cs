using Simulant.Content.U7a.Data;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>絕 光暗未來殲滅戰轉場演出的時間表對照測試（數值來源〔FF Logs〕9 場公開紀錄的中位數，推論值另外註明）。</summary>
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

        // 使用者的 ACT 記錄檔（2026-12-23），零點是絕對零度開始讀條。
        [Fact]
        public void Gaia_poses_follow_the_log_in_order()
        {
            Assert.Equal(12.57, TransitionData.GaiaAppearsAt, 3);
            Assert.True(TransitionData.GaiaAppearsAt < TransitionData.ShivaFrozenStatusAt);
            Assert.True(TransitionData.GaiaTetherAt < TransitionData.GaiaTetherPoseAt);
            Assert.True(TransitionData.GaiaTetherPoseAt < TransitionData.GaiaHoldPoseAt);
            Assert.True(TransitionData.GaiaHoldPoseAt < TransitionData.GaiaReleasePoseAt);
            Assert.Equal(0xAB, TransitionData.ShivaFrozenStatusParam);
        }

        [Fact]
        public void Absolute_zero_lines_are_in_order_after_the_opening_line()
        {
            var lines = TransitionData.AbsoluteZeroLines;
            Assert.True(TransitionData.UsurperTakesLightLineAt < 0);
            for (var i = 0; i < lines.Length; i++)
            {
                Assert.Equal((uint)(17 + i), lines[i].Index);
                Assert.True(lines[i].At > (i == 0 ? 0 : lines[i - 1].At));
            }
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
            Assert.InRange(TransitionData.KnockdownEndsAt, 76.75, 76.9);
            Assert.Equal(0x9D27u, TransitionData.UsurperVisual);
            Assert.Equal(0x9D28u, TransitionData.PullIn);
        }

        // 0x9D28 會把全員吸到南邊（繁中服分支 2026-12-16，使用者回報轉場前沒有拉人，鏡頭會怪）。
        [Fact]
        public void Pull_in_stops_one_metre_short_of_the_caster_on_the_line_from_the_start()
        {
            // 〔FF Logs〕10 場 80 人：拉完都離 (100, 115) 1.00～1.03 米。
            Assert.Equal(1f, TransitionData.PullStopDistance, 3);
            var fromCenter = TransitionData.PullTarget(new Vector2(100, 100));
            Assert.Equal(100f, fromCenter.X, 3);
            Assert.Equal(114f, fromCenter.Y, 3);

            var start = new Vector2(102, 101);
            var end = TransitionData.PullTarget(start);
            Assert.Equal(1f, Vector2.Distance(end, TransitionData.PullInPosition), 3);
            var a = start - TransitionData.PullInPosition;
            var b = end - TransitionData.PullInPosition;
            Assert.Equal(0f, a.X * b.Y - a.Y * b.X, 3);
            Assert.True(Vector2.Dot(a, b) > 0);

            Assert.Equal(116f, TransitionData.PullTarget(new Vector2(100, 120)).Y, 3);
        }

        [Fact]
        public void Pull_in_leaves_actors_already_within_reach_where_they_are()
        {
            var near = new Vector2(100.5f, 114.8f);
            Assert.Equal(near, TransitionData.PullTarget(near));
            Assert.Equal(TransitionData.PullInPosition, TransitionData.PullTarget(TransitionData.PullInPosition));
        }

        [Fact]
        public void Pull_in_starts_after_the_logged_delay_and_ends_soon_after_the_scene_starts()
        {
            // 〔FF Logs〕0.31～0.58 秒時被拉的人還在原位，0.89 秒起在移動；從場中拉 14 米約 1.5 秒內到。
            Assert.InRange(TransitionData.PullStartDelay, 0.58, 0.89);
            Assert.InRange(TransitionData.PullStartDelay + 14 / TransitionData.PullSpeed, 1.3, 1.55);
            var farthest = TransitionData.PullInAt + TransitionData.PullStartDelay + 20 / TransitionData.PullSpeed;
            Assert.True(farthest < TransitionData.SceneStartAt + 1, "拉人要在演出開頭就結束");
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
        public void Frozen_shiva_faces_gaia_and_gaia_hammer_lands_when_the_outer_ice_breaks()
        {
            Assert.Equal(0.0, TransitionData.ShivaFrozenHeading, 3);
            // 槌子在動作開始後 1.87 秒落下（56 格），落下的那一刻外層的冰碎掉、冰巫女加上狀態 2056。
            Assert.Equal(56 / 30.0, TransitionData.GaiaHammerLandsAfter, 2);
            Assert.Equal(TransitionData.ShivaFrozenStatusAt, TransitionData.GaiaCracksIceAt + TransitionData.GaiaHammerLandsAfter, 3);
            // 動作要在她開始連線永久冰晶之前播完（全長 7.2 秒），不然會被切掉。
            Assert.True(TransitionData.GaiaCracksIceAt + 7.2 < TransitionData.GaiaTetherAt);
            Assert.Equal(35.77, TransitionData.IceVeilMusicAt, 3);
            // 第二次搥冰（72.84 秒）要等槌子落下，才在冰破時換成跪姿。
            Assert.True(74.96 - 72.84 > TransitionData.GaiaHammerLandsAfter);
            Assert.Equal(8205558u, TransitionData.GaiaIcecrusherVoice);
        }

        [Fact]
        public void Gaia_and_usurper_hold_their_logged_poses_until_the_junction()
        {
            Assert.Equal(0x21u, TransitionData.GaiaKneelModelState);
            Assert.Equal(0x1Fu, TransitionData.UsurperRaisedModelState);
            Assert.Equal(3239u, TransitionData.UsurperRaiseTimeline);
            Assert.True(TransitionData.UsurperLowersHandAt < 0);
            Assert.True(TransitionData.UsurperRaisesHandAt < TransitionData.JunctionAfterAbsoluteZero - TransitionData.IceShardsClearBeforeJunction);
        }

        // 變身的一對動作各 450 格＝15 秒；起訖與記錄檔的顯示（−2.4）、隱去（12.6）相符。
        [Fact]
        public void Gaia_transforms_into_the_oracle_over_fifteen_seconds()
        {
            Assert.Equal(4574u, TransitionData.GaiaTransformTimeline);
            Assert.Equal(4563u, TransitionData.OracleTransformTimeline);
            Assert.Equal(15.0, TransitionData.TransformSeconds, 3);
            Assert.InRange(TransitionData.GaiaBecomesOracleAt, 12.55, 12.62);
            // 暗之巫女先在場外載入模型，再開始演出。
            Assert.True(TransitionData.OracleLoadAt < TransitionData.TransformAt);
            Assert.True(TransitionData.TransformAt + TransitionData.OracleMoveDelay < TransitionData.UsurperLowersHandAt);
            Assert.True(TransitionData.UsurperLeavesAt < TransitionData.GaiaBecomesOracleAt);
            Assert.True(TransitionData.GaiaBecomesOracleAt < TransitionData.UsurperGoneAt);
            // P3 完整：暗之巫女 14.26 秒可以選中〔FF Logs〕，變身、離場、換地板都要在那之前。
            Assert.True(TransitionData.UsurperGoneAt < TransitionData.P3FloorAt);
            Assert.True(TransitionData.P3FloorAt < 14.26);
        }

        // P4→P5 原生演出（繁中服分支，2026-12-30）：時間是使用者 2026-12-26 兩次實戰的記錄檔，零點是兩位首領無法選中。
        // 記錄檔以 0x9D28 為準量測，換算成零點要加 9.64；下列各項兩次相差不到 0.1 秒。
        [Theory]
        [InlineData(-9.553, TransitionData.P4BossesHideAt)]
        [InlineData(-6.339, TransitionData.P4BossesPlacedAt)]
        [InlineData(-6.116, TransitionData.P4BossesReturnAt)]
        [InlineData(-4.015, TransitionData.UsurperLineAt)]
        [InlineData(-0.893, TransitionData.UsurperVisualAt)]
        [InlineData(1.115, TransitionData.SceneStartAt)]
        [InlineData(16.133, TransitionData.SceneSilenceAt)]
        [InlineData(55.673, TransitionData.SceneMusicAt)]
        [InlineData(67.155, TransitionData.SceneEndAt)]
        public void P4_to_p5_scene_follows_the_two_logged_pulls(double sincePull, double actual)
            => Assert.InRange(actual, sincePull + TransitionData.PullInAt - 0.05, sincePull + TransitionData.PullInAt + 0.05);

        [Fact]
        public void P4_to_p5_scene_plays_one_sixty_five_second_timeline_per_boss()
        {
            // 〔遊戲資料〕ActionTimeline：4561＝show/mon_sp001、4578＝hide/mon_sp006、4573＝hide/mon_sp001，各 1950 格。
            Assert.Equal(4561u, TransitionData.PandoraSceneTimeline);
            Assert.Equal(4578u, TransitionData.UsurperSceneTimeline);
            Assert.Equal(4573u, TransitionData.OracleSceneTimeline);
            Assert.Equal(1950 / 30.0, TransitionData.SceneSeconds, 3);
            // 舊首領在自己的動作播完前就回收；演出介面在動作播完後才退出。
            var ends = TransitionData.SceneStartAt + TransitionData.SceneSeconds;
            Assert.True(TransitionData.P4BossesGoneAt < ends);
            Assert.True(ends < TransitionData.SceneEndAt);
        }

        [Fact]
        public void P4_to_p5_floor_changes_while_the_screen_is_white()
        {
            // 〔遊戲資料〕潘多拉在動作的第 650～680 格淡入；影片裡那前後畫面全白。
            var fadeIn = TransitionData.SceneStartAt + 650 / 30.0;
            var fadedIn = TransitionData.SceneStartAt + 680 / 30.0;
            Assert.InRange(TransitionData.SceneWeatherAt, fadeIn, fadedIn);
            Assert.Equal(4, TransitionData.SceneMapEffects.Length);
            Assert.Equal((uint)0x2E, TransitionData.SceneMapEffects[0].Slot);
            for (var i = 1; i < TransitionData.SceneMapEffects.Length; i++)
                Assert.Equal(TransitionData.SceneWeatherAt, TransitionData.SceneMapEffects[i].At, 3);
        }

        [Fact]
        public void Pandora_waits_hidden_before_the_scene_starts()
        {
            // 生成約需 1 秒（FullRun.SpawnLead 的說明），留 5 秒以上。
            Assert.True(TransitionData.PandoraSpawnAt + 5 <= TransitionData.SceneStartAt);
        }

        [Fact]
        public void Limit_break_gauge_fills_while_the_interface_is_hidden()
        {
            // 量表從零漲到滿約 5 秒〔遊戲內錄影〕，要在介面回來前漲完。
            Assert.InRange(TransitionData.LimitBreakFilledAt, TransitionData.SceneStartAt + 1, TransitionData.SceneEndAt - 6);
        }

        [Fact]
        public void Crystal_and_phantoms_leave_at_the_logged_times()
        {
            // 〔記錄檔〕兩次實戰，以 0x9D28 為準：水晶 −6.48／−6.24 秒，兩個幻影 3.05／2.91 秒。
            Assert.InRange(TransitionData.CrystalGoneAt - TransitionData.PullInAt, -6.48, -6.24);
            Assert.InRange(TransitionData.PhantomsGoneAt - TransitionData.PullInAt, 2.91, 3.05);
            // 鏡頭在 4 秒時已經拉到兩位首領臉上，幻影在那之前離開。
            Assert.InRange(TransitionData.PhantomsGoneAt, TransitionData.SceneStartAt + 1, TransitionData.SceneStartAt + 4);
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(TransitionData.AbsoluteZeroCastSeconds < TransitionData.AbsoluteZeroResolveAt);
            Assert.True(TransitionData.GaiaTetherAt < TransitionData.CrystalTethersAt);
            Assert.True(TransitionData.UsurperVisualAt < TransitionData.PullInAt);
            Assert.True(TransitionData.PullInAt < TransitionData.SceneStartAt);
            Assert.True(TransitionData.SceneStartAt < TransitionData.SceneSilenceAt);
            Assert.True(TransitionData.SceneSilenceAt < TransitionData.SceneMusicAt);
            Assert.True(TransitionData.SceneMusicAt < TransitionData.KnockdownEndsAt);
            // P4完整.TransitionToP5（P4 結束到 P5 零點）是 77.1 秒；擊倒要在那之前解除。
            Assert.True(TransitionData.KnockdownEndsAt < 77.1);
        }
    }
}
