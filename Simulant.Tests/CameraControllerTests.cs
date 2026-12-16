using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 鏡頭控制（繁中服分支，2026-12-15，P4→P5 鏡頭演出）。遊戲鏡頭的水平角、垂直角和實際方位的對應（零點、正負方向）沒有資料，
    /// CameraController 在執行時從鏡頭位置校正；這裡用不同對應的假鏡頭驗證都能轉到要求的方位與仰角。
    /// </summary>
    public class CameraControllerTests
    {
        /// <summary>假鏡頭：方位角＝offset＋signH×DirH，仰角＝elevationOffset＋signV×DirV；鏡頭繞注視點 LookAt 轉（遊戲座標 X 東、Y 上、Z 南）。</summary>
        private sealed class FakeRig : ICameraRig
        {
            internal float DirH, DirV, Distance = 6, FoV = 0.78f, MinFoV = 0.69f, MaxFoV = 0.78f, MinDistance = 1.5f, MaxDistance = 20f;
            internal float Offset, SignH = 1, SignV = -1, ElevationOffset;
            internal Vector3 LookAt = new Vector3(100, 1.5f, 114);
            internal bool Broken;
            internal int Writes;
            internal Vector3? PositionOverride;

            /// <summary>
            /// 讀到的注視點比鏡頭繞的中心高 LookAtRise×距離（遊戲實測：距離 20 時注視點比角色高約 3.5 米）；
            /// 這時鏡頭實際的仰角和垂直角不再是固定差值。
            /// </summary>
            internal float LookAtRise;

            private Vector3 Position
            {
                get
                {
                    var orbit = Offset + SignH * DirH;
                    var elevation = ElevationOffset + SignV * DirV;
                    return LookAt + Distance * new Vector3(
                        (float)(Math.Cos(elevation) * Math.Sin(orbit)), (float)Math.Sin(elevation), (float)(Math.Cos(elevation) * Math.Cos(orbit)));
                }
            }

            private Vector3 ReportedLookAt => LookAt + new Vector3(0, LookAtRise * Distance, 0);

            public bool TryRead(out CameraSample sample)
            {
                sample = default;
                if (Broken)
                    return false;
                sample = new CameraSample
                {
                    DirH = DirH, DirV = DirV, Distance = Distance, FoV = FoV, MinFoV = MinFoV, MaxFoV = MaxFoV,
                    MinDistance = MinDistance, MaxDistance = MaxDistance, DirVMin = -1.48f, DirVMax = 0.78f,
                    Position = PositionOverride ?? Position, LookAt = ReportedLookAt
                };
                return true;
            }

            /// <summary>從鏡頭位置與讀到的注視點量出的仰角（畫面實際的俯仰）。</summary>
            internal float MeasuredElevation => CameraMath.ElevationOf(Position, ReportedLookAt);

            public void Write(float dirH, float dirV, float distance, float fov)
            {
                DirH = dirH;
                DirV = dirV;
                Distance = distance;
                FoV = fov;
                Writes++;
            }

            public void WriteLimits(CameraLimits limits)
            {
                MinFoV = limits.MinFoV;
                MaxFoV = limits.MaxFoV;
                MinDistance = limits.MinDistance;
                MaxDistance = limits.MaxDistance;
                Writes++;
            }

            internal float Orbit => CameraMath.Normalize(Offset + SignH * DirH);
            internal float Elevation => ElevationOffset + SignV * DirV;
        }

        private static readonly CameraLimits Wide = new CameraLimits { MinFoV = 0.1f, MaxFoV = 1.0f, MinDistance = 1f, MaxDistance = 30f };

        private static CameraPose Pose(float azimuth, float elevation, float distance = 5, float fov = 0.6f)
            => new CameraPose { Azimuth = azimuth, Elevation = elevation, Distance = distance, FoV = fov };

        private static void ApplyRepeatedly(CameraController controller, CameraPose pose, int ticks = 5)
        {
            for (var i = 0; i < ticks; i++)
                controller.Apply(_ => pose);
        }

        [Theory]
        [InlineData(1f, 0f, 0.3f, 0f)]
        [InlineData(1f, (float)Math.PI, -2.0f, 1.2f)]
        [InlineData(-1f, 0.3f, 1.0f, 0f)]
        [InlineData(-1f, (float)Math.PI, 2.5f, -2.8f)]
        [InlineData(-1f, -1.0f, 0.4f, 0.5f)]
        public void Apply_turns_the_camera_to_the_requested_azimuth(float signH, float offset, float startDirH, float azimuth)
        {
            var rig = new FakeRig { SignH = signH, Offset = offset, DirH = startDirH, DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(azimuth, 0.3f));
            Assert.Equal(azimuth, rig.Orbit, 3);
        }

        [Theory]
        [InlineData(-1f, 0f, -0.3f, 0.05f)]
        [InlineData(1f, 0f, 0.4f, -0.3f)]
        [InlineData(-1f, 0f, 0f, 0.9f)]
        [InlineData(1f, 0.5f, -0.2f, 0.05f)]
        [InlineData(-1f, 0.2f, -0.3f, -0.4f)]
        public void Apply_tilts_the_camera_to_the_requested_elevation(float signV, float elevationOffset, float startDirV, float elevation)
        {
            var rig = new FakeRig { SignV = signV, ElevationOffset = elevationOffset, DirV = startDirV };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(0, elevation));
            Assert.Equal(elevation, rig.Elevation, 3);
        }

        [Fact]
        public void Apply_writes_the_distance_and_field_of_view()
        {
            var rig = new FakeRig { DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(0, 0.3f, 12, 0.15f));
            Assert.Equal(12, rig.Distance, 3);
            Assert.Equal(0.15, rig.FoV, 3);
        }

        [Fact]
        public void Apply_keeps_the_vertical_angle_inside_the_game_limits()
        {
            // 仰角＝−DirV，DirV 下限 −1.48：最多只能從 1.48 弧度高往下看。
            var rig = new FakeRig { DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(0, 1.55f));
            Assert.Equal(-1.48, rig.DirV, 3);
        }

        [Fact]
        public void Apply_passes_the_current_look_at_point_to_the_pose()
        {
            var rig = new FakeRig { DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            rig.LookAt = new Vector3(101, 2, 113);
            var seen = Vector3.Zero;
            controller.Apply(lookAt =>
            {
                seen = lookAt;
                return Pose(0, 0.3f);
            });
            Assert.Equal(new Vector3(101, 2, 113), seen);
        }

        [Fact]
        public void Original_pose_describes_the_camera_when_it_began()
        {
            var rig = new FakeRig { Offset = 0.5f, DirH = 0.25f, DirV = -0.3f, Distance = 8, FoV = 0.7f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            Assert.Equal(0.75, controller.OriginalPose.Azimuth, 3);
            Assert.Equal(0.3, controller.OriginalPose.Elevation, 3);
            Assert.Equal(8, controller.OriginalPose.Distance, 3);
            Assert.Equal(0.7, controller.OriginalPose.FoV, 3);
        }

        [Fact]
        public void Begin_widens_the_limits_and_finish_restores_the_view_and_limits_but_keeps_the_direction()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8, FoV = 0.78f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            Assert.Equal(0.1, rig.MinFoV, 3);
            Assert.Equal(1.0, rig.MaxFoV, 3);
            Assert.Equal(1, rig.MinDistance, 3);
            Assert.Equal(30, rig.MaxDistance, 3);
            ApplyRepeatedly(controller, Pose(2.0f, 0.8f, 20, 0.2f));
            var turned = rig.Orbit;
            controller.Finish();
            Assert.False(controller.Active);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(0.78, rig.FoV, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
            Assert.Equal(0.78, rig.MaxFoV, 3);
            Assert.Equal(1.5, rig.MinDistance, 3);
            Assert.Equal(20, rig.MaxDistance, 3);
            Assert.Equal(turned, rig.Orbit, 3);
        }

        [Fact]
        public void Begin_never_narrows_limits_that_are_already_wider()
        {
            var rig = new FakeRig { DirV = -0.3f, MinFoV = 0.05f, MaxFoV = 1.5f, MinDistance = 0.5f, MaxDistance = 40f };
            Assert.True(new CameraController(rig).Begin(Wide));
            Assert.Equal(0.05, rig.MinFoV, 3);
            Assert.Equal(1.5, rig.MaxFoV, 3);
            Assert.Equal(0.5, rig.MinDistance, 3);
            Assert.Equal(40, rig.MaxDistance, 3);
        }

        [Fact]
        public void Abort_restores_the_original_view_including_the_direction()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8 };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(-2.0f, 0.8f, 20, 0.2f));
            controller.Abort();
            Assert.False(controller.Active);
            Assert.Equal(1.2, rig.DirH, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
            Assert.Equal(20, rig.MaxDistance, 3);
        }

        [Fact]
        public void Begin_fails_without_a_readable_camera_and_nothing_is_written()
        {
            var rig = new FakeRig { Broken = true };
            var controller = new CameraController(rig);
            Assert.False(controller.Begin(Wide));
            controller.Apply(_ => Pose(1, 0.3f));
            controller.Finish();
            controller.Abort();
            Assert.Equal(0, rig.Writes);
        }

        [Fact]
        public void Implausible_camera_values_are_rejected()
        {
            var rig = new FakeRig { Distance = float.NaN };
            Assert.False(new CameraController(rig).Begin(Wide));
            Assert.Equal(0, rig.Writes);
        }

        [Fact]
        public void Begin_rejects_a_look_at_point_that_does_not_match_the_camera_distance()
        {
            // 注視點離鏡頭遠超過鏡頭距離：表示讀到的不是注視點（偏移錯了），不動鏡頭。
            var rig = new FakeRig { PositionOverride = new Vector3(0.3f, 0.2f, 0.9f) };
            Assert.False(new CameraController(rig).Begin(Wide));
            Assert.Equal(0, rig.Writes);
        }

        // 審查意見（2026-12-15）：讀取失敗一次就放棄控制的話，鏡頭會停在特寫、上下限也不還原。改成這一次不寫、之後繼續，結束與中止一定還原。
        [Fact]
        public void Apply_skips_a_tick_while_the_camera_is_unreadable_and_keeps_control()
        {
            var rig = new FakeRig { DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            rig.Broken = true;
            var writes = rig.Writes;
            Assert.False(controller.Apply(_ => Pose(1, 0.3f)));
            Assert.True(controller.Active);
            Assert.Equal(writes, rig.Writes);
            rig.Broken = false;
            Assert.True(controller.Apply(_ => Pose(1, 0.3f)));
            Assert.True(rig.Writes > writes);
        }

        [Fact]
        public void Finish_restores_the_view_even_when_the_camera_cannot_be_read()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8 };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(-2.0f, 0.8f, 20, 0.2f));
            var turned = rig.DirH;
            rig.Broken = true;
            controller.Finish();
            Assert.False(controller.Active);
            Assert.Equal(turned, rig.DirH, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(0.78, rig.FoV, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
            Assert.Equal(20, rig.MaxDistance, 3);
        }

        [Fact]
        public void Abort_restores_the_original_view_even_when_the_camera_cannot_be_read()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8 };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            ApplyRepeatedly(controller, Pose(-2.0f, 0.8f, 20, 0.2f));
            rig.Broken = true;
            controller.Abort();
            Assert.False(controller.Active);
            Assert.Equal(1.2, rig.DirH, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(0.78, rig.FoV, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
            Assert.Equal(20, rig.MaxDistance, 3);
        }

        [Theory]
        [InlineData(1.1)]
        [InlineData(0.4)]
        [InlineData(-0.2)]
        public void Apply_converges_on_the_requested_elevation_when_the_look_at_point_sits_above_the_pivot(double elevation)
        {
            // 遊戲實測的起點：垂直角 −0.291、距離 20、量到仰角 0.113（日誌 2026-12-15）。固定差值只在起點附近準，
            // 要靠實際量到的仰角修正（否則仰角 1.1 時會差約 0.1 弧度）。
            var rig = new FakeRig { DirV = -0.291f, Distance = 20, LookAtRise = 0.178f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            Assert.Equal(0.113, controller.OriginalPose.Elevation, 2);
            ApplyRepeatedly(controller, Pose(0, (float)elevation, 5), 60);
            Assert.Equal(elevation, rig.MeasuredElevation, 2);
        }

        [Fact]
        public void Elevation_correction_ignores_samples_where_the_camera_is_pushed_toward_the_look_at_point()
        {
            // 鏡頭被地面或牆推近時，量到的仰角不代表垂直角的對應，不能拿來修正（否則會越修越偏）。
            var rig = new FakeRig { DirV = -0.3f };
            var controller = new CameraController(rig);
            Assert.True(controller.Begin(Wide));
            rig.PositionOverride = rig.LookAt + new Vector3(0, 0.3f, 0.8f);
            ApplyRepeatedly(controller, Pose(0, 0.3f, 5), 30);
            Assert.Equal(-0.3, rig.DirV, 3);
        }
    }

    public class CameraMathTests
    {
        [Fact]
        public void Through_puts_the_camera_on_the_far_side_of_the_look_at_point()
        {
            // 注視點在 (100, 1.5, 114)，目標在北邊 14 米、高 7.5 米：鏡頭在注視點南邊（方位 0）、比注視點低，往上看。
            var pose = CameraMath.Through(new Vector3(100, 1.5f, 114), new Vector3(100, 7.5f, 100), 3, 0.2f);
            Assert.Equal(0, pose.Azimuth, 3);
            Assert.Equal(Math.Atan2(-6, 14), pose.Elevation, 3);
            Assert.Equal(3, pose.Distance, 3);
            Assert.Equal(0.2, pose.FoV, 3);
        }

        [Fact]
        public void Through_a_target_to_the_east_puts_the_camera_to_the_west()
        {
            var pose = CameraMath.Through(new Vector3(100, 1.5f, 100), new Vector3(110, 1.5f, 100), 3, 0.5f);
            Assert.Equal(-Math.PI / 2, pose.Azimuth, 3);
            Assert.Equal(0, pose.Elevation, 3);
        }

        [Fact]
        public void Facing_uses_the_horizontal_direction_and_the_given_elevation()
        {
            var pose = CameraMath.Facing(new Vector3(100, 1.5f, 114), new Vector3(100, 30, 100), 1.1f, 20, 1.0f);
            Assert.Equal(0, pose.Azimuth, 3);
            Assert.Equal(1.1, pose.Elevation, 3);
            Assert.Equal(20, pose.Distance, 3);
        }

        [Fact]
        public void Blend_takes_the_short_way_round()
        {
            var a = new CameraPose { Azimuth = 3.0f, Elevation = 0, Distance = 4, FoV = 0.2f };
            var b = new CameraPose { Azimuth = -3.0f, Elevation = 1, Distance = 8, FoV = 0.6f };
            var mid = CameraMath.Blend(a, b, 0.5);
            Assert.Equal(Math.PI, Math.Abs(CameraMath.Normalize(mid.Azimuth)), 2);
            Assert.Equal(0.5, mid.Elevation, 3);
            Assert.Equal(6, mid.Distance, 3);
            Assert.Equal(0.4, mid.FoV, 3);
        }

        [Theory]
        [InlineData(4.0, 4.0 - 2 * Math.PI)]
        [InlineData(-4.0, -4.0 + 2 * Math.PI)]
        [InlineData(1.0, 1.0)]
        public void Normalize_wraps_into_minus_pi_to_pi(double angle, double expected)
            => Assert.Equal(expected, CameraMath.Normalize((float)angle), 4);

        [Fact]
        public void Choose_sign_picks_the_mapping_that_explains_the_movement()
        {
            Assert.Equal(1, CameraMath.ChooseSign(0f, 1f, 0.3f, 1.3f));
            Assert.Equal(-1, CameraMath.ChooseSign(0f, 1f, 0.3f, 0.7f));
            Assert.Equal(-1, CameraMath.ChooseSign(3.0f, -3.0f, 3.2f, 3.08f));
        }

        [Theory]
        [InlineData(0.0, 0.0)]
        [InlineData(0.5, 0.5)]
        [InlineData(1.0, 1.0)]
        [InlineData(-1.0, 0.0)]
        [InlineData(2.0, 1.0)]
        public void Smooth_step_eases_between_zero_and_one(double t, double expected)
            => Assert.Equal(expected, CameraMath.SmoothStep(t), 4);
    }
}
