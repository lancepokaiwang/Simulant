using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>分鏡表求值（繁中服分支，2026-12-15，P4→P5 鏡頭演出）：每一刻的鏡頭姿勢由目前的分鏡與上一個分鏡混合而成。</summary>
    public class CameraSequenceTests
    {
        private static readonly Vector3 LookAt = new Vector3(100, 1.5f, 114);
        private static readonly CameraPose Original = new CameraPose { Azimuth = 1, Elevation = 0.3f, Distance = 8, FoV = 0.78f };
        private const int Boss = 1, Missing = 2;

        private static CameraSubject? Resolve(int subject)
            => subject == Boss ? new CameraSubject { Ground = new Vector3(100, 0, 100), Height = 10 } : (CameraSubject?)null;

        private static CameraCue Through(double at, double blend, float ratio, float distance, float fov, int subject = Boss)
            => new CameraCue { At = at, Blend = blend, Subject = subject, HeightRatio = ratio, Distance = distance, FoV = fov };

        private static CameraPose Evaluate(CameraSequence sequence, double t)
            => sequence.Evaluate(t, LookAt, Original, Resolve);

        [Fact]
        public void Before_the_first_cue_the_camera_keeps_its_original_pose()
        {
            var sequence = new CameraSequence(new[] { Through(10, 1, 0.6f, 3, 0.2f) });
            var pose = Evaluate(sequence, 9.9);
            Assert.Equal(Original.Azimuth, pose.Azimuth, 4);
            Assert.Equal(Original.Distance, pose.Distance, 4);
        }

        [Fact]
        public void A_cue_aims_through_the_look_at_point_at_its_height_ratio()
        {
            var sequence = new CameraSequence(new[] { Through(10, 1, 0.6f, 3, 0.2f) });
            var pose = Evaluate(sequence, 12);
            // 目標高 6 米（10 × 0.6），在注視點北邊 14 米。
            Assert.Equal(0, pose.Azimuth, 3);
            Assert.Equal(Math.Atan2(1.5 - 6, 14), pose.Elevation, 3);
            Assert.Equal(3, pose.Distance, 3);
            Assert.Equal(0.2, pose.FoV, 3);
        }

        [Fact]
        public void A_cue_blends_from_the_previous_pose()
        {
            var sequence = new CameraSequence(new[] { Through(10, 0, 0.15f, 4, 0.8f), Through(20, 2, 0.15f, 8, 0.4f) });
            var half = Evaluate(sequence, 21);
            Assert.Equal(6, half.Distance, 3);
            Assert.Equal(0.6, half.FoV, 3);
            var done = Evaluate(sequence, 22.5);
            Assert.Equal(8, done.Distance, 3);
        }

        [Fact]
        public void The_first_cue_blends_from_the_original_pose()
        {
            var sequence = new CameraSequence(new[] { Through(10, 2, 0.15f, 4, 0.38f) });
            var half = Evaluate(sequence, 11);
            Assert.Equal(6, half.Distance, 3);
            Assert.Equal(0.58, half.FoV, 3);
        }

        [Fact]
        public void A_cut_switches_at_once()
        {
            var sequence = new CameraSequence(new[] { Through(10, 0, 0.15f, 4, 0.8f), Through(20, 0, 0.15f, 8, 0.4f) });
            Assert.Equal(4, Evaluate(sequence, 19.99).Distance, 3);
            Assert.Equal(8, Evaluate(sequence, 20).Distance, 3);
        }

        [Fact]
        public void A_cue_with_an_elevation_faces_the_subject_from_that_height()
        {
            var cue = new CameraCue { At = 10, Subject = Boss, Elevation = 1.1f, Distance = 20, FoV = 1.0f };
            var pose = Evaluate(new CameraSequence(new[] { cue }), 11);
            Assert.Equal(0, pose.Azimuth, 3);
            Assert.Equal(1.1, pose.Elevation, 3);
            Assert.Equal(20, pose.Distance, 3);
        }

        [Fact]
        public void The_original_view_cue_faces_the_subject_with_the_original_framing()
        {
            var cue = new CameraCue { At = 10, Subject = Boss, OriginalView = true };
            var pose = Evaluate(new CameraSequence(new[] { cue }), 11);
            Assert.Equal(0, pose.Azimuth, 3);
            Assert.Equal(Original.Elevation, pose.Elevation, 3);
            Assert.Equal(Original.Distance, pose.Distance, 3);
            Assert.Equal(Original.FoV, pose.FoV, 3);
        }

        [Fact]
        public void An_unavailable_subject_keeps_the_previous_pose()
        {
            var sequence = new CameraSequence(new[] { Through(10, 0, 0.15f, 4, 0.8f), Through(20, 1, 0.5f, 8, 0.4f, Missing) });
            var pose = Evaluate(sequence, 20.5);
            Assert.Equal(4, pose.Distance, 3);
            Assert.Equal(0.8, pose.FoV, 3);
        }

        // 審查意見（2026-12-15）：示範模式下本人可以走到對象正上方，水平距離接近 0 時方位角沒有意義、會亂跳，改成沿用前一個分鏡。
        [Fact]
        public void A_subject_right_under_the_look_at_point_keeps_the_previous_pose()
        {
            CameraSubject? Underfoot(int subject)
                => subject == Boss ? new CameraSubject { Ground = new Vector3(100.2f, 0, 113.8f), Height = 10 } : (CameraSubject?)null;
            var sequence = new CameraSequence(new[] { Through(10, 0, 0.6f, 3, 0.2f) });
            var pose = sequence.Evaluate(11, LookAt, Original, Underfoot);
            Assert.Equal(Original.Azimuth, pose.Azimuth, 4);
            Assert.Equal(Original.Elevation, pose.Elevation, 4);
            Assert.Equal(Original.Distance, pose.Distance, 4);
        }

        [Fact]
        public void Cues_must_be_in_time_order()
            => Assert.Throws<ArgumentException>(() => new CameraSequence(new[] { Through(20, 0, 0, 4, 0.8f), Through(10, 0, 0, 4, 0.8f) }));
    }
}
