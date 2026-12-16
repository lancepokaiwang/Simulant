using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 鏡頭演出（繁中服分支，2026-12-15，P4→P5 方案 B）。遊戲鏡頭的水平角、垂直角和實際方位的對應（零點、正負方向）沒有資料，
    /// CameraShot 在執行時從鏡頭位置校正；這裡用不同對應的假鏡頭驗證都能轉到正確方向。
    /// </summary>
    public class CameraShotTests
    {
        /// <summary>假鏡頭：實際方位角＝offset＋signH×DirH，仰角＝signV×DirV；鏡頭繞注視點 LookAt 轉（遊戲座標 X 東、Y 上、Z 南）。</summary>
        private sealed class FakeRig : ICameraRig
        {
            internal float DirH, DirV, Distance = 6, FoV = 0.78f, MinFoV = 0.69f;
            internal float Offset, SignH = 1, SignV = -1;
            internal Vector3 LookAt = new Vector3(100, 0.5f, 115);
            internal bool Broken;
            internal int Writes;
            internal Vector3? PositionOverride;

            public bool TryRead(out CameraSample sample)
            {
                sample = default;
                if (Broken)
                    return false;
                var orbit = Offset + SignH * DirH;
                var elevation = SignV * DirV;
                var position = LookAt + Distance * new Vector3(
                    (float)(Math.Cos(elevation) * Math.Sin(orbit)), (float)Math.Sin(elevation), (float)(Math.Cos(elevation) * Math.Cos(orbit)));
                sample = new CameraSample
                {
                    DirH = DirH, DirV = DirV, Distance = Distance, FoV = FoV, MinFoV = MinFoV,
                    DirVMin = -1.48f, DirVMax = 0.78f, Position = PositionOverride ?? position, LookAt = LookAt
                };
                return true;
            }

            public void Write(float dirH, float dirV, float distance, float fov)
            {
                DirH = dirH;
                DirV = dirV;
                Distance = distance;
                FoV = fov;
                Writes++;
            }

            public void WriteMinFoV(float minFoV) => MinFoV = minFoV;

            internal float Orbit => CameraShot.Normalize(Offset + SignH * DirH);
            internal float Elevation => SignV * DirV;
        }

        private static readonly Vector2 Center = new Vector2(100, 100);

        private static void AimFully(CameraShot shot)
        {
            // 照時間一步步轉，讓方向校正有機會發生（同遊戲裡每 1/30 秒一次）。
            for (var i = 0; i <= 60; i++)
                shot.Aim(i / 60.0);
            for (var i = 0; i < 5; i++)
                shot.Aim(1);
        }

        [Theory]
        [InlineData(1f, 0f, 0.3f)]
        [InlineData(1f, (float)Math.PI, -2.0f)]
        [InlineData(-1f, 0.3f, 1.0f)]
        [InlineData(-1f, (float)Math.PI, 2.5f)]
        public void Aim_puts_the_camera_behind_the_player_facing_the_target(float signH, float offset, float startDirH)
        {
            var rig = new FakeRig { SignH = signH, Offset = offset, DirH = startDirH, DirV = -0.3f };
            var shot = new CameraShot(rig);
            Assert.True(shot.Begin(Center, 0.05f, 5, 0.6f));
            AimFully(shot);
            // 注視點在 (100, 115)，目標在北邊 (100, 100)：鏡頭要在注視點的南邊（方位角 0），往北看。
            Assert.Equal(0, rig.Orbit, 2);
        }

        [Theory]
        [InlineData(-1f, -0.3f)]
        [InlineData(1f, 0.4f)]
        [InlineData(-1f, 0f)]
        public void Aim_levels_the_camera_to_the_requested_elevation(float signV, float startDirV)
        {
            var rig = new FakeRig { SignV = signV, DirV = startDirV };
            var shot = new CameraShot(rig);
            Assert.True(shot.Begin(Center, 0.05f, 5, 0.6f));
            AimFully(shot);
            Assert.Equal(0.05, rig.Elevation, 2);
            Assert.Equal(5, rig.Distance, 3);
            Assert.Equal(0.6, rig.FoV, 3);
        }

        [Fact]
        public void Begin_lowers_the_minimum_fov_and_release_restores_everything_but_the_direction()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8, FoV = 0.78f, MinFoV = 0.69f };
            var shot = new CameraShot(rig);
            Assert.True(shot.Begin(Center, 0.05f, 5, 0.6f));
            Assert.Equal(0.6, rig.MinFoV, 3);
            AimFully(shot);
            var aimedOrbit = rig.Orbit;
            for (var i = 0; i <= 30; i++)
                shot.Release(i / 30.0);
            Assert.False(shot.Active);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(0.78, rig.FoV, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
            Assert.Equal(aimedOrbit, rig.Orbit, 3);
        }

        [Fact]
        public void Abort_restores_the_original_view()
        {
            var rig = new FakeRig { DirH = 1.2f, DirV = -0.3f, Distance = 8 };
            var shot = new CameraShot(rig);
            Assert.True(shot.Begin(Center, 0.05f, 5, 0.6f));
            shot.Aim(0.5);
            shot.Abort();
            Assert.False(shot.Active);
            Assert.Equal(8, rig.Distance, 3);
            Assert.Equal(-0.3, rig.DirV, 3);
            Assert.Equal(0.69, rig.MinFoV, 3);
        }

        [Fact]
        public void Begin_fails_without_a_readable_camera_and_nothing_is_written()
        {
            var rig = new FakeRig { Broken = true };
            var shot = new CameraShot(rig);
            Assert.False(shot.Begin(Center, 0.05f, 5, 0.6f));
            shot.Aim(1);
            shot.Release(1);
            shot.Abort();
            Assert.Equal(0, rig.Writes);
        }

        [Fact]
        public void Implausible_camera_values_are_rejected()
        {
            var rig = new FakeRig { Distance = float.NaN };
            Assert.False(new CameraShot(rig).Begin(Center, 0.05f, 5, 0.6f));
            Assert.Equal(0, rig.Writes);
        }

        [Fact]
        public void Begin_rejects_a_look_at_point_that_does_not_match_the_camera_distance()
        {
            // 注視點離鏡頭遠超過鏡頭距離：表示讀到的不是注視點（偏移錯了），不動鏡頭。
            var rig = new FakeRig { PositionOverride = new Vector3(0.3f, 0.2f, 0.9f) };
            Assert.False(new CameraShot(rig).Begin(Center, 0.05f, 5, 0.6f));
            Assert.Equal(0, rig.Writes);
            Assert.Equal(0.69, rig.MinFoV, 3);
        }

        [Fact]
        public void Aim_stops_when_the_camera_becomes_unreadable()
        {
            var rig = new FakeRig { DirV = -0.3f };
            var shot = new CameraShot(rig);
            Assert.True(shot.Begin(Center, 0.05f, 5, 0.6f));
            rig.Broken = true;
            shot.Aim(0.5);
            Assert.False(shot.Active);
        }

        [Theory]
        [InlineData(4.0, 4.0 - 2 * Math.PI)]
        [InlineData(-4.0, -4.0 + 2 * Math.PI)]
        [InlineData(1.0, 1.0)]
        public void Normalize_wraps_into_minus_pi_to_pi(double angle, double expected)
            => Assert.Equal(expected, CameraShot.Normalize((float)angle), 4);

        [Fact]
        public void Choose_sign_picks_the_mapping_that_explains_the_movement()
        {
            Assert.Equal(1, CameraShot.ChooseSign(0f, 1f, 0.3f, 1.3f));
            Assert.Equal(-1, CameraShot.ChooseSign(0f, 1f, 0.3f, 0.7f));
            Assert.Equal(-1, CameraShot.ChooseSign(3.0f, -3.0f, 3.2f, 3.08f));
        }
    }
}
