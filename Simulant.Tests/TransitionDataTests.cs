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
            Assert.Equal(76.85, TransitionData.KnockdownEndsAt, 3);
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
        public void Waymarks_hide_from_the_pull_and_come_back_when_the_party_stands_up()
        {
            Assert.Equal(TransitionData.PullInAt, TransitionData.WaymarksHiddenAt, 3);
            Assert.Equal(TransitionData.KnockdownEndsAt, TransitionData.WaymarksBackAt, 3);
            Assert.True(TransitionData.WaymarksHiddenAt < TransitionData.PullInAt + TransitionData.PullStartDelay);
            Assert.True(TransitionData.WaymarksHiddenAt < TransitionData.CameraStartAt);
            Assert.True(TransitionData.CameraFinishAt <= TransitionData.WaymarksBackAt);
        }

        [Fact]
        public void Pull_in_starts_after_the_logged_delay_and_ends_before_the_first_close_up()
        {
            // 〔FF Logs〕0.31～0.58 秒時被拉的人還在原位，0.89 秒起在移動；從場中拉 14 米約 1.5 秒內到。
            Assert.InRange(TransitionData.PullStartDelay, 0.58, 0.89);
            Assert.InRange(TransitionData.PullStartDelay + 14 / TransitionData.PullSpeed, 1.3, 1.55);
            var farthest = TransitionData.PullInAt + TransitionData.PullStartDelay + 20 / TransitionData.PullSpeed;
            Assert.True(farthest < TransitionData.P4ToP5Camera[1].At, "拉人要在第一個特寫之前結束");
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

        [Fact]
        public void Usurper_and_oracle_glow_turn_into_orbs_and_pandora_appears_after_they_meet()
        {
            Assert.Equal(105.5f, TransitionData.OracleJoinPosition.X, 3);
            Assert.Equal(100f, TransitionData.OracleJoinPosition.Y, 3);
            Assert.Equal(14.0, TransitionData.UsurperGlowAt, 3);
            Assert.Equal(15.0, TransitionData.OracleGlowAt, 3);
            Assert.Equal(3202u, TransitionData.GlowTimeline);
            Assert.Equal(12.0, TransitionData.OrbSpawnAt, 3);
            Assert.Equal(17.0, TransitionData.BossesBecomeOrbsAt, 3);
            Assert.Equal(22.2, TransitionData.OrbsCollideAt, 3);
            Assert.Equal(34.5, TransitionData.PandoraAppearsAt, 3);
            Assert.Equal(11.0, TransitionData.PandoraSpawnAt, 3);
            Assert.True(TransitionData.PullInAt < TransitionData.UsurperGlowAt);
            Assert.True(TransitionData.UsurperGlowAt < TransitionData.OracleGlowAt);
            Assert.True(TransitionData.OracleGlowAt < TransitionData.BossesBecomeOrbsAt);
            Assert.True(TransitionData.BossesBecomeOrbsAt < TransitionData.OrbsCollideAt);
            Assert.True(TransitionData.OrbsCollideAt < TransitionData.PandoraAppearsAt);
            // 生成約需 1 秒（FullRun.SpawnLead 的說明），留 2 秒以上。
            Assert.True(TransitionData.OrbSpawnAt + 2 <= TransitionData.BossesBecomeOrbsAt);
            Assert.True(TransitionData.PandoraSpawnAt + 2 <= TransitionData.PandoraAppearsAt);
        }

        [Fact]
        public void Pandora_poses_before_the_knockdown_ends()
        {
            Assert.Equal(59.0, TransitionData.PandoraBurstAt, 3);
            Assert.Equal(66.8, TransitionData.PandoraSwordsAt, 3);
            Assert.Equal(3208u, TransitionData.PandoraBurstTimeline);
            Assert.Equal(3206u, TransitionData.PandoraSwordsTimeline);
            // 潘多拉在隱藏中提早移到場中（光球相撞之後、出現之前），出現後核對模型位置。
            Assert.InRange(TransitionData.PandoraAppearsAt - TransitionData.PandoraPlaceLead, TransitionData.OrbsCollideAt, TransitionData.PandoraAppearsAt - 0.1);
            Assert.True(TransitionData.PandoraModelCheckDelay > 0);
            Assert.True(TransitionData.PandoraAppearsAt < TransitionData.PandoraBurstAt);
            Assert.True(TransitionData.PandoraBurstAt < TransitionData.PandoraSwordsAt);
            Assert.True(TransitionData.PandoraSwordsAt < TransitionData.KnockdownEndsAt);
        }

        // 繁中服分支（2026-12-16，使用者回報潘多拉在北邊很遠的地方看得到、出現時沒有瞬移特效）。
        [Fact]
        public void Waiting_actors_stand_behind_the_camera_south_of_the_party()
        {
            var wait = TransitionData.BehindCameraPosition;
            Assert.Equal(100f, wait.X, 3);
            // 分鏡都從被拉到南邊的玩家背後往北看；鏡頭最多離玩家 MaxDistance 米。
            var player = TransitionData.PullTarget(new Vector2(100, 100));
            Assert.True(wait.Y > player.Y + TransitionData.CameraLimits.MaxDistance + 100);
            // 網路移動封包的座標範圍是 ±1000。
            Assert.True(wait.Y < 1000);
        }

        [Fact]
        public void Pandora_waits_behind_the_camera_soon_after_spawning_and_appears_in_the_core_flash()
        {
            Assert.InRange(TransitionData.PandoraWaitAt, TransitionData.PandoraSpawnAt + 0.5, TransitionData.PandoraSpawnAt + 1.5);
            Assert.True(TransitionData.PandoraWaitAt < TransitionData.PandoraAppearsAt - TransitionData.PandoraPlaceLead);
            Assert.InRange(TransitionData.PandoraRevealAfterFlash, 0.0, 0.3);
            // 光核炸開後過一下才回收，免得閃光的特效跟著實體一起消失；這時潘多拉已經出現。
            Assert.True(TransitionData.CoreDespawnAfterFlash > TransitionData.PandoraRevealAfterFlash);
            Assert.True(TransitionData.CoreDespawnAfterFlash <= 1.0);
        }

        [Fact]
        public void Orbs_start_where_the_bosses_stand_and_meet_at_the_center()
        {
            var start = TransitionData.BossesBecomeOrbsAt;
            var end = TransitionData.OrbsCollideAt;
            Assert.Equal(TransitionData.UsurperVisualPosition, TransitionData.OrbPosition(0, start));
            Assert.Equal(TransitionData.OracleJoinPosition, TransitionData.OrbPosition(1, start));
            var center = new System.Numerics.Vector2(100, 100);
            Assert.True((TransitionData.OrbPosition(0, end) - center).Length() < 0.01f);
            Assert.True((TransitionData.OrbPosition(1, end) - center).Length() < 0.01f);
            Assert.True((TransitionData.OrbPosition(0, end + 5) - center).Length() < 0.01f);
        }

        [Fact]
        public void Orb_packets_aim_ahead_of_the_orbit_so_the_orbs_never_stop_between_packets()
        {
            // 使用者回報光球繞場「幀率很低」：原本每 0.2 秒重新下一次移動指令，每次都先停下再起步。
            // 改成每 OrbPacketSeconds 送一次軌道前方 OrbLeadSeconds 的位置，客戶端一路追著跑。
            Assert.True(TransitionData.OrbPacketSeconds < TransitionData.OrbLeadSeconds);
            for (var t = TransitionData.BossesBecomeOrbsAt; t < TransitionData.OrbsCollideAt; t += 0.05)
                for (var orb = 0; orb < 2; orb++)
                {
                    var target = TransitionData.OrbPacketTarget(orb, t);
                    Assert.Equal(TransitionData.OrbPosition(orb, t + TransitionData.OrbLeadSeconds), target);
                    var speed = TransitionData.OrbSpeedParam(orb, t);
                    Assert.InRange(speed, (byte)1, (byte)255);
                    var actual = (TransitionData.OrbPosition(orb, t + 0.01) - TransitionData.OrbPosition(orb, t - 0.01)).Length() / 0.02;
                    Assert.InRange(speed / 10.0, Math.Min(25.5, actual) - 0.15, Math.Max(0.1, actual) + 0.15);
                }
        }

        [Fact]
        public void Camera_model_heights_come_from_the_model_chara_rows()
        {
            // 〔遊戲資料〕ModelChara 的 Unknown1（推論是縮放 1 時的模型高度）：
            // 希瓦·米特隆 BNpcBase 17833 → 4375、暗之巫女 17835 → 3057、潘多拉 17839 → 4293。
            Assert.Equal(2.25455, TransitionData.UsurperModelHeight, 3);
            Assert.Equal(2.3899, TransitionData.OracleModelHeight, 3);
            Assert.Equal(2.28399, TransitionData.PandoraModelHeight, 3);
        }

        [Theory]
        [InlineData(3.5f, 2.28399f, 7.99)]
        [InlineData(3.2f, 2.3899f, 7.65)]
        [InlineData(1f, 2f, 2.0)]
        public void Camera_subjects_are_as_tall_as_their_scale_times_the_model_height(float scale, float model, double expected)
            => Assert.Equal(expected, TransitionData.CameraSubjectHeight(scale, model), 2);

        [Theory]
        [InlineData(0f)]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(100f)]
        public void Camera_subject_height_falls_back_when_the_scale_is_not_plausible(float scale)
            => Assert.Equal(TransitionData.CameraDefaultHeight, TransitionData.CameraSubjectHeight(scale, TransitionData.PandoraModelHeight));

        [Fact]
        public void The_default_height_is_a_scale_three_and_a_half_boss()
            // 使用者實測（2026-12-15）：瞄 4.8～5.2 米時特寫對到潘多拉的腰，推論實際身高約 8 米。
            => Assert.InRange(TransitionData.CameraDefaultHeight, 7.5f, 8.5f);

        [Fact]
        public void Orbs_circle_counterclockwise_seen_from_above_and_stay_opposite()
        {
            var start = TransitionData.BossesBecomeOrbsAt;
            // 北在上時逆時針：西邊的光球先往南（y 變大）。
            Assert.True(TransitionData.OrbPosition(0, start + 0.1).Y > 100);
            var center = new System.Numerics.Vector2(100, 100);
            for (var t = start; t <= TransitionData.OrbsCollideAt; t += 0.25)
            {
                var sum = TransitionData.OrbPosition(0, t) + TransitionData.OrbPosition(1, t);
                Assert.True((sum - 2 * center).Length() < 0.01f);
            }
            var peak = TransitionData.OrbPosition(0, TransitionData.OrbitPeakAt);
            Assert.Equal(TransitionData.OrbitMaxRadius, (peak - center).Length(), 2);
        }

        [Fact]
        public void P4_to_p5_lines_follow_the_video()
        {
            Assert.Equal(12.3, TransitionData.Line55At, 3);
            Assert.Equal(24.5, TransitionData.Line56At, 3);
            Assert.Equal(30.0, TransitionData.Line57At, 3);
            Assert.Equal(43.0, TransitionData.Line58At, 3);
            Assert.Equal(47.0, TransitionData.Line59At, 3);
            Assert.Equal(51.0, TransitionData.Line60At, 3);
            Assert.Equal(59.0, TransitionData.Line61At, 3);
            Assert.Equal(69.0, TransitionData.Line33At, 3);
            var lines = new[]
            {
                TransitionData.Line55At, TransitionData.Line56At, TransitionData.Line57At, TransitionData.Line58At,
                TransitionData.Line59At, TransitionData.Line60At, TransitionData.Line61At, TransitionData.Line33At
            };
            for (var i = 1; i < lines.Length; i++)
                Assert.True(lines[i - 1] + 4 <= lines[i]);
            Assert.True(TransitionData.PullInAt < lines[0]);
            Assert.True(lines[lines.Length - 1] + 5 <= TransitionData.KnockdownEndsAt);
            // 55 號由希瓦·米特隆發聲，要在她化為光球前；56、57 號由場中的光核發聲，要在潘多拉出現前。
            Assert.True(TransitionData.Line55At + 4 <= TransitionData.BossesBecomeOrbsAt);
            Assert.True(TransitionData.OrbsCollideAt < TransitionData.Line56At);
            Assert.True(TransitionData.Line57At + 4 <= TransitionData.PandoraAppearsAt);
        }

        [Fact]
        public void P4_to_p5_camera_cues_are_in_order_and_do_not_overlap()
        {
            var cues = TransitionData.P4ToP5Camera;
            Assert.True(cues.Length >= 20);
            for (var i = 1; i < cues.Length; i++)
                Assert.True(cues[i - 1].At + cues[i - 1].Blend <= cues[i].At + 1e-9, "分鏡 " + i + " 和上一個重疊");
            Assert.True(TransitionData.PullInAt < TransitionData.CameraStartAt);
            Assert.True(TransitionData.CameraStartAt <= cues[0].At);
            var last = cues[cues.Length - 1];
            Assert.True(last.OriginalView);
            Assert.Equal(TransitionData.CameraSubjectPandora, last.Subject);
            Assert.True(last.At + last.Blend <= TransitionData.CameraFinishAt);
            Assert.True(TransitionData.CameraFinishAt <= TransitionData.KnockdownEndsAt);
            // 對象位置的快照陣列要涵蓋每個分鏡的對象（FullRun.StartTransitionCamera）。
            Assert.All(cues, cue => Assert.InRange(cue.Subject, 0, TransitionData.CameraSubjectCount - 1));
            Assert.Equal(TransitionData.CameraSubjectPandora + 1, TransitionData.CameraSubjectCount);
        }

        [Fact]
        public void P4_to_p5_camera_only_looks_at_actors_while_they_are_on_stage()
        {
            foreach (var cue in TransitionData.P4ToP5Camera)
            {
                if (cue.Subject == TransitionData.CameraSubjectUsurper || cue.Subject == TransitionData.CameraSubjectOracle
                    || cue.Subject == TransitionData.CameraSubjectBossPair)
                    Assert.True(cue.At + cue.Blend <= TransitionData.BossesBecomeOrbsAt, "分鏡 " + cue.At + " 看的首領已經離場");
                if (cue.Subject == TransitionData.CameraSubjectPandora)
                    Assert.True(cue.At >= TransitionData.PandoraAppearsAt, "分鏡 " + cue.At + " 看的潘多拉還沒出現");
            }
        }

        [Fact]
        public void P4_to_p5_camera_stays_inside_the_widened_limits()
        {
            var limits = TransitionData.CameraLimits;
            Assert.Equal(0.1f, limits.MinFoV, 3);
            Assert.Equal(1.0f, limits.MaxFoV, 3);
            Assert.Equal(1.0f, limits.MinDistance, 3);
            Assert.Equal(30f, limits.MaxDistance, 3);
            foreach (var cue in TransitionData.P4ToP5Camera)
            {
                if (cue.OriginalView)
                    continue;
                Assert.InRange(cue.FoV, limits.MinFoV, limits.MaxFoV);
                Assert.InRange(cue.Distance, limits.MinDistance, limits.MaxDistance);
                Assert.InRange(cue.HeightRatio, 0f, 1f);
                if (cue.Elevation.HasValue)
                    Assert.InRange(cue.Elevation.Value, -0.7f, 1.3f);
            }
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
