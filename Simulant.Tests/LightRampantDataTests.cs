using Simulant.Content.U7a.Data;
using Simulant.Utils;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>P2-3 光之失控「日野」放光圈路線的規則（繁中服分支新增）。</summary>
    public class LightRampantDataTests
    {
        // 日野與南北向六角星把整條路線轉 60 度（P23光之失控.Rotate：RotateDir(1, 6)）。
        private static Vector2 Rotated(int wave, bool mirrored)
            => LightRampantData.JpTrail[wave].RotateDir(1, 6) * (mirrored ? -1 : 1);

        // 方位：北 0、順時針（東 90）。座標 x 往東、y 往南。
        private static double CompassDegrees(Vector2 offset)
            => (Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI + 360) % 360;

        [Fact]
        public void Values_match_the_chosen_data()
        {
            Assert.Equal(3.5f, LightRampantData.JpFirstDropRadius);
            Assert.Equal(0.25f, LightRampantData.JpFirstDropTolerance);
            Assert.Equal(5, LightRampantData.JpTrail.Length);
            Assert.Equal(3.5f, LightRampantData.JpTrail[0].Length(), 3);
            Assert.Equal(8.9f, LightRampantData.JpTrail[1].Length(), 3);
        }

        [Fact]
        public void The_first_drops_are_in_front_of_waymarks_1_and_3()
        {
            // 沒鏡射的那一側在 3 號點（西南）前，鏡射的在 1 號點（東北）前；標點離場中 10 米。
            Assert.InRange(CompassDegrees(Rotated(0, false)), 224, 226);
            Assert.InRange(CompassDegrees(Rotated(0, true)), 44, 46);
            Assert.True(LightRampantData.JpFirstDropRadius < 10);
        }

        [Fact]
        public void The_first_drop_is_close_to_the_fflogs_distance()
        {
            // 〔FF Logs〕實戰的第一輪落點離場中 3.35／3.37 米。
            Assert.InRange(LightRampantData.JpFirstDropRadius, 3.35f, 3.6f);
        }

        [Fact]
        public void The_two_first_drops_do_not_hit_each_other()
        {
            // 兩人點對稱，各自在誤差範圍內最靠近時，仍要在對方的光圈外。
            var closest = Vector2.Distance(Rotated(0, false), Rotated(0, true)) - 2 * LightRampantData.JpFirstDropTolerance;
            Assert.True(closest > LightRampantData.HammerRadius, $"最近只有 {closest:0.00} 米");
        }

        [Fact]
        public void No_step_is_longer_than_the_original_route()
        {
            // 原作者路線每一步 6.64～6.71 米，NPC 在兩輪之間（1.553 秒）跑得到。
            for (var wave = 1; wave < LightRampantData.JpTrail.Length; wave++)
            {
                var step = Vector2.Distance(LightRampantData.JpTrail[wave - 1], LightRampantData.JpTrail[wave]);
                Assert.True(step <= 6.73f, $"第 {wave} 到第 {wave + 1} 個落點相距 {step:0.00} 米");
            }
        }

        [Fact]
        public void The_later_drops_follow_the_original_route()
        {
            Assert.Equal(new Vector2(1.33f, -8), LightRampantData.JpTrail[2]);
            Assert.Equal(new Vector2(7.66f, -10), LightRampantData.JpTrail[3]);
            Assert.Equal(new Vector2(14, -12), LightRampantData.JpTrail[4]);
        }
    }
}
