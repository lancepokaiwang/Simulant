using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class EndsEmbraceDataTests
    {
        // 假設八隻觸手都在預設位置、每個人都站在自己觸手的正南方時，各條直線的起點與方向。
        private static Vector2[] Origins => EndsEmbraceData.DropPositions;
        private static float[] Headings()
        {
            var headings = new float[8];
            for (var slot = 0; slot < 8; slot++)
            {
                var bait = EndsEmbraceData.BaitPosition(Origins[slot]);
                headings[slot] = (float)Math.Atan2(bait.X - Origins[slot].X, bait.Y - Origins[slot].Y);
            }
            return headings;
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(EndsEmbraceData.CastEffectAt < EndsEmbraceData.DropAt);
            Assert.True(EndsEmbraceData.DropAt < EndsEmbraceData.LinesCastAt);
            Assert.True(EndsEmbraceData.LinesCastAt + EndsEmbraceData.LinesCastShown < EndsEmbraceData.LinesAt);
        }

        [Fact]
        public void Drop_positions_do_not_overlap_and_stay_in_the_arena()
        {
            var required = 2 * EndsEmbraceData.DropRadius - EndsEmbraceData.DropRadius + 2 * EndsEmbraceData.DropSpotRadius + 0.2f;
            for (var a = 0; a < 8; a++)
            {
                Assert.True(ArenaData.Contains(EndsEmbraceData.DropPositions[a], 1));
                for (var b = a + 1; b < 8; b++)
                    Assert.True(Vector2.Distance(EndsEmbraceData.DropPositions[a], EndsEmbraceData.DropPositions[b]) > required,
                        $"位置 {a} 與 {b} 放置觸手時太近");
            }
        }

        [Fact]
        public void Drop_positions_keep_the_mt_group_west_and_tanks_and_healers_outside()
        {
            for (var slot = 0; slot < 8; slot++)
                Assert.Equal(slot % 2 == 0, EndsEmbraceData.DropPositions[slot].X < 100);
            foreach (var side in new[] { 0, 1 })
            {
                var dps = Math.Min(Math.Abs(EndsEmbraceData.DropPositions[4 + side].X - 100), Math.Abs(EndsEmbraceData.DropPositions[6 + side].X - 100));
                Assert.True(Math.Abs(EndsEmbraceData.DropPositions[side].X - 100) > dps);
                Assert.True(Math.Abs(EndsEmbraceData.DropPositions[2 + side].X - 100) > dps);
            }
        }

        [Fact]
        public void Each_member_baiting_south_is_the_nearest_to_their_own_hand()
        {
            var baits = Origins.Select(EndsEmbraceData.BaitPosition).ToArray();
            for (var hand = 0; hand < 8; hand++)
            {
                Assert.True(ArenaData.Contains(baits[hand], 1));
                var nearest = Enumerable.Range(0, 8).OrderBy(slot => Vector2.Distance(baits[slot], Origins[hand])).First();
                Assert.Equal(hand, nearest);
            }
        }

        [Fact]
        public void Default_dodge_positions_are_clear_of_every_line()
        {
            var headings = Headings();
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.True(ArenaData.Contains(EndsEmbraceData.DodgePositions[slot], 0.8f));
                for (var line = 0; line < 8; line++)
                    Assert.False(EndsEmbraceData.InLine(Origins[line], headings[line], EndsEmbraceData.DodgePositions[slot], 0.9f),
                        $"位置 {slot} 的躲避位置在第 {line} 條直線裡");
                Assert.Equal(EndsEmbraceData.DodgePositions[slot], EndsEmbraceData.ChooseDodge(slot, Origins, headings, 0.9f));
            }
        }

        [Fact]
        public void Dodge_falls_back_when_the_default_position_is_covered()
        {
            // 一條從西緣朝東、蓋住 MT 預設躲避位置的直線。
            var origins = new[] { new Vector2(83, 93) };
            var headings = new[] { (float)(Math.PI / 2) };
            Assert.True(EndsEmbraceData.InLine(origins[0], headings[0], EndsEmbraceData.DodgePositions[0], 0.9f));
            var chosen = EndsEmbraceData.ChooseDodge(0, origins, headings, 0.9f);
            Assert.NotEqual(EndsEmbraceData.DodgePositions[0], chosen);
            Assert.False(EndsEmbraceData.InLine(origins[0], headings[0], chosen, 0.9f));
        }

        [Theory]
        [InlineData(0, 100, 110, true)]     // 朝南：正南方 10 公尺
        [InlineData(0, 100, 95, false)]     // 朝南：北邊不在範圍內
        [InlineData(0, 104, 110, false)]    // 朝南：偏東超過半寬
        [InlineData(1.5708f, 110, 100, true)]   // 朝東
        [InlineData(-1.5708f, 90, 100, true)]   // 朝西
        [InlineData(3.14159f, 100, 90, true)]   // 朝北
        public void Line_geometry_follows_the_heading_convention(float heading, float x, float y, bool expected)
        {
            Assert.Equal(expected, EndsEmbraceData.InLine(new Vector2(100, 100), heading, new Vector2(x, y)));
        }
    }
}
