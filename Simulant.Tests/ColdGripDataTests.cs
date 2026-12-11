using Simulant.Content.NecronEx.Data;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class ColdGripDataTests
    {
        private static readonly Vector2[] Offsets =
        {
            new Vector2(0, 0), new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1)
        };

        private static bool InWings(Vector2 position)
            => ColdGripData.InStrip(ColdGripData.WestWing, ColdGripData.WingWidth, position)
                || ColdGripData.InStrip(ColdGripData.EastWing, ColdGripData.WingWidth, position);

        private static bool InCleave(Vector2 position, bool eastSafe)
            => ColdGripData.InStrip(ColdGripData.CleaveOrigin(eastSafe), ColdGripData.CleaveWidth, position);

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(ColdGripData.CastEffectAt < ColdGripData.WingsAt);
            Assert.True(ColdGripData.WingsAt < ColdGripData.CleaveCastAt);
            Assert.True(ColdGripData.CleaveCastAt + ColdGripData.CleaveCastShown < ColdGripData.CleaveAt);
        }

        [Fact]
        public void Wings_and_cleave_divide_the_arena_into_thirds()
        {
            // 兩翼各佔東、西三分之一，中間三分之一安全。
            Assert.Equal(ArenaData.MinX, ColdGripData.WestWing.X - ColdGripData.WingWidth / 2);
            Assert.Equal(ArenaData.MaxX, ColdGripData.EastWing.X + ColdGripData.WingWidth / 2);
            Assert.False(InWings(new Vector2(100, 100)));
            // 半場刀從場地一側的邊緣開始，佔三分之二。
            Assert.Equal(ArenaData.MinX, ColdGripData.CleaveWhenEastSafe.X - ColdGripData.CleaveWidth / 2);
            Assert.Equal(ArenaData.MaxX, ColdGripData.CleaveWhenWestSafe.X + ColdGripData.CleaveWidth / 2);
            Assert.Equal(ArenaData.MinY, ColdGripData.WestWing.Y);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Cleave_leaves_only_the_named_side_safe(bool eastSafe)
        {
            var east = new Vector2(112, 100);
            var west = new Vector2(88, 100);
            Assert.Equal(!eastSafe, InCleave(east, eastSafe));
            Assert.Equal(eastSafe, InCleave(west, eastSafe));
            Assert.True(InCleave(new Vector2(100, 100), eastSafe));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Party_positions_dodge_both_hits_and_stay_in_the_arena(bool eastSafe)
        {
            for (var slot = 0; slot < 8; slot++)
                foreach (var offset in Offsets)
                {
                    var wait = ColdGripData.WaitPosition(slot, eastSafe) + offset * ColdGripData.SpotRadius;
                    var safe = ColdGripData.SafePosition(slot, eastSafe) + offset * ColdGripData.SpotRadius;
                    Assert.False(InWings(wait), $"位置 {slot} 躲兩翼的站位 {wait} 在兩翼範圍內");
                    Assert.False(InCleave(safe, eastSafe), $"位置 {slot} 躲半場刀的站位 {safe} 在半場刀範圍內");
                    Assert.True(ArenaData.Contains(wait, 0.5f));
                    Assert.True(ArenaData.Contains(safe, 0.5f));
                }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Move_from_wait_to_safe_is_short(bool eastSafe)
        {
            // 兩翼到半場刀只有約 1.6 秒，從等待位置到安全位置不能太遠。
            for (var slot = 0; slot < 8; slot++)
                Assert.InRange(Vector2.Distance(ColdGripData.WaitPosition(slot, eastSafe), ColdGripData.SafePosition(slot, eastSafe)), 0, 5.5f);
        }
    }
}
