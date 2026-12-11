using Simulant.Content.NecronEx.Data;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class NecronArenaDataTests
    {
        [Fact]
        public void Arena_is_36_by_30_around_the_centre()
        {
            Assert.Equal(36, ArenaData.MaxX - ArenaData.MinX);
            Assert.Equal(30, ArenaData.MaxY - ArenaData.MinY);
            Assert.Equal(100, (ArenaData.MinX + ArenaData.MaxX) / 2);
            Assert.Equal(100, (ArenaData.MinY + ArenaData.MaxY) / 2);
        }

        [Theory]
        [InlineData(100, 100)]
        [InlineData(82.41f, 100)]    // 記錄檔中玩家站過的最西、最東、最北、最南位置
        [InlineData(118.1f, 100)]
        [InlineData(100, 85.54f)]
        [InlineData(100, 115.01f)]
        public void Positions_players_stood_on_in_the_log_do_not_count_as_fallen(float x, float y)
        {
            Assert.False(ArenaData.HasFallen(new Vector2(x, y)));
        }

        [Theory]
        [InlineData(81, 100)]
        [InlineData(119, 100)]
        [InlineData(100, 84)]
        [InlineData(100, 116)]
        [InlineData(100, 78)]        // 首領的位置在場地之外
        public void Positions_past_the_edge_count_as_fallen(float x, float y)
        {
            Assert.True(ArenaData.HasFallen(new Vector2(x, y)));
        }

        [Fact]
        public void Blue_shockwave_spots_are_inside_the_arena()
        {
            Assert.True(ArenaData.Contains(BlueShockwaveData.FirstTankSpot, 1));
            Assert.True(ArenaData.Contains(BlueShockwaveData.SecondTankSpot, 1));
            Assert.True(ArenaData.Contains(BlueShockwaveData.PartySpot, BlueShockwaveData.PartySpotRadius + 1));
        }
    }
}
