using System;
using System.Numerics;
using System.Threading;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Timeline;
using Xunit;

namespace Simulant.Tests
{
    public class CrystalWaveRouteTests
    {
        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public void SouthPuddleClearsFirstWaveWithSamplingAndContactDelay(int sign)
        {
            // 22:48 D2 的白圈位置附近，含左右鏡像。取進場、白圈及撤離的取樣邊界。
            for (int i = 0; i < 32; i++)
            for (int j = 0; j < 32; j++)
            for (int k = 0; k < 32; k++)
            {
                var center = new Vector2(100 + sign * 7.1f, 110.9f) + Offset(i, 0.9f);
                var wait = new Vector2(100 - sign * 0.65f, 107.6f);
                var from = wait + Offset(j, 0.2f);
                var entry = CrystalWaveRoute.Approach(wait, center) + Offset(k, 0.12f);
                Assert.True(Vector2.Distance(entry, center) < 1);
                var exit = CrystalWaveRoute.SouthExit(entry);
                Assert.True(Math.Abs(exit.X - 100) < 10);
                Assert.True(exit.Y < 109);
                var distance = Vector2.Distance(from, entry) + Math.Max(0, entry.Y - 109) + 0.15;
                Assert.True(35.5 + distance / 7.8 + 0.25 < 37.723);
            }
        }

        [Theory]
        [InlineData(109.8191f, 105.1194f, 92.07f)]
        [InlineData(90.1809f, 105.1194f, 107.93f)]
        [InlineData(111f, 105f, 85.5f)]
        [InlineData(89f, 105f, 114.5f)]
        public void SouthSecondWaveClearsBeforeCrossingToRewind(float x, float y, float rewindX)
        {
            // 23:01:48 ST 跑了約 12.3 米時仍在危險區。測試只給 11.5 米。
            var from = new Vector2(x, y);
            for (int i = 0; i < 32; i++)
            {
                var stage = CrystalWaveRoute.SouthStage + Offset(i, CrystalWaveRoute.SouthStageRadius);
                var distance = Vector2.Distance(from, stage);
                var atHit = Vector2.Lerp(from, stage, Math.Min(1f, 11.5f / distance));
                Assert.True(atHit.Y > 111f);
                Assert.True(Vector2.Distance(stage, new Vector2(100, 100)) < 20);
                // 39.92 起才去回返，43.759 記錄，預留 0.5 秒反應及 2 米取樣。
                Assert.True(Vector2.Distance(atHit, new Vector2(rewindX, 109)) + 2 < (43.759 - 39.92 - 0.5) * 6);
            }
        }

        private static Vector2 Offset(int i, float radius)
            => new Vector2((float)Math.Cos(i * Math.PI / 16), (float)Math.Sin(i * Math.PI / 16)) * radius;

        [Fact]
        public void LateContactDoesNotIssueExpiredDeadline()
        {
            var point = new Vector2(92.62f, 111.15f);
            Assert.True(CrystalWaveRoute.ExitArrival(37.328) > 37.328);
            Assert.Equal(37.25, CrystalWaveRoute.ExitArrival(36.8));
            Assert.Equal(new Vector2(92.62f, 106), CrystalWaveRoute.SouthExit(point));
        }

        [Fact]
        public void StallDoesNotConsumeNextMovementWindow()
        {
            using (var scheduler = new SimScheduler())
            using (var done = new ManualResetEventSlim())
            {
                double before = 0, after = 0, hit = 0;
                scheduler.Schedule(0.01, () =>
                {
                    scheduler.LimitBacklogUntil(0.5);
                    before = scheduler.ElapsedSeconds;
                    Thread.Sleep(400);
                    after = scheduler.ElapsedSeconds;
                });
                scheduler.Schedule(0.35, () =>
                {
                    hit = scheduler.ElapsedSeconds;
                    done.Set();
                });
                scheduler.Start();
                Assert.True(done.Wait(4000));
                Assert.True(after >= before);
                Assert.True(hit - after > 0.18);
                Assert.True(hit >= 0.35);
            }
        }
    }
}
