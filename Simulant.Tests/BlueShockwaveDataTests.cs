using Simulant.Content.NecronEx.Data;
using System;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class BlueShockwaveDataTests
    {
        // 從首領看出去，兩個位置之間的夾角（度）。
        private static double AngleBetween(Vector2 a, Vector2 b)
        {
            var origin = BlueShockwaveData.BossPosition;
            var first = Math.Atan2(a.X - origin.X, a.Y - origin.Y);
            var second = Math.Atan2(b.X - origin.X, b.Y - origin.Y);
            var difference = Math.Abs(first - second) % (2 * Math.PI);
            return (difference > Math.PI ? 2 * Math.PI - difference : difference) * 180 / Math.PI;
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(BlueShockwaveData.CastShown < BlueShockwaveData.CastEffectAt);
            Assert.True(BlueShockwaveData.CastEffectAt < BlueShockwaveData.FirstHitAt);
            Assert.True(BlueShockwaveData.FirstHitAt < BlueShockwaveData.SecondEffectAt);
            Assert.True(BlueShockwaveData.SecondEffectAt < BlueShockwaveData.SecondHitAt);
        }

        [Fact]
        public void First_vulnerability_is_still_active_when_the_second_cone_lands()
        {
            // 這是「同一個人不能連吃兩段」的依據。
            Assert.True(BlueShockwaveData.FirstHitAt + BlueShockwaveData.VulnerabilityDuration > BlueShockwaveData.SecondHitAt);
        }

        [Fact]
        public void Party_spot_is_outside_both_cones_with_margin()
        {
            var half = BlueShockwaveData.ConeAngle / 2;
            // 集合點連同隨機取點的範圍，都要在兩段扇形之外。
            foreach (var tank in new[] { BlueShockwaveData.FirstTankSpot, BlueShockwaveData.SecondTankSpot })
            {
                foreach (var offset in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                {
                    var edge = BlueShockwaveData.PartySpot + offset * BlueShockwaveData.PartySpotRadius;
                    Assert.True(AngleBetween(tank, edge) > half + 5,
                        $"集合點邊緣 {edge} 離瞄準 {tank} 的扇形太近：{AngleBetween(tank, edge):0.0} 度");
                }
            }
        }

        [Fact]
        public void Tank_spots_are_outside_each_others_cone()
        {
            Assert.True(AngleBetween(BlueShockwaveData.FirstTankSpot, BlueShockwaveData.SecondTankSpot) > BlueShockwaveData.ConeAngle / 2 + 5);
        }

        [Fact]
        public void Tank_spots_mirror_each_other_across_the_north_south_line()
        {
            Assert.True(BlueShockwaveData.FirstTankSpot.X < BlueShockwaveData.BossPosition.X);
            Assert.True(BlueShockwaveData.SecondTankSpot.X > BlueShockwaveData.BossPosition.X);
            Assert.InRange(Math.Abs((BlueShockwaveData.BossPosition.X - BlueShockwaveData.FirstTankSpot.X)
                - (BlueShockwaveData.SecondTankSpot.X - BlueShockwaveData.BossPosition.X)), 0, 1);
        }
    }
}
