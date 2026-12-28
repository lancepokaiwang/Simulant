using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayEnemyMapTests
    {
        private static EnemyEntry Enemy(double t, string reference, uint baseId, uint nameId = 1)
            => new EnemyEntry { T = t, Reference = reference, BaseId = baseId, NameId = nameId };

        [Fact]
        public void Same_kind_enemies_pair_in_order_of_appearance()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10), Enemy(1, "eB", 10) });
            Assert.Equal("eA", map.Match(500, 10, 1));
            Assert.Equal("eB", map.Match(501, 10, 1));
            Assert.Null(map.Match(502, 10, 1));
        }

        [Fact]
        public void Peers_are_the_other_enemies_of_the_same_kind()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10), Enemy(0, "eB", 10), Enemy(0, "eC", 20), Enemy(0, "eD", 10, 2) });
            Assert.Equal(new[] { "eB" }, map.Peers("eA"));
            Assert.Empty(map.Peers("eC"));
        }

        [Fact]
        public void Different_kinds_are_matched_separately()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10), Enemy(0, "eB", 20), Enemy(0, "eC", 10, 2) });
            Assert.Equal("eB", map.Match(500, 20, 1));
            Assert.Equal("eC", map.Match(501, 10, 2));
            Assert.Equal("eA", map.Match(502, 10, 1));
        }

        [Fact]
        public void Candidate_filter_skips_enemies_that_are_already_gone()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10), Enemy(50, "eB", 10) });
            Assert.Equal("eB", map.Match(500, 10, 1, reference => reference != "eA"));
        }

        [Fact]
        public void Matching_the_same_live_enemy_again_returns_the_same_reference()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10), Enemy(1, "eB", 10) });
            Assert.Equal("eA", map.Match(500, 10, 1));
            Assert.Equal("eA", map.Match(500, 10, 1));
            Assert.True(map.TryLive("eA", out var live));
            Assert.Equal(500u, live);
            Assert.False(map.TryLive("eB", out _));
        }

        [Fact]
        public void Matched_live_enemy_can_be_looked_up_without_matching()
        {
            var map = new ReplayEnemyMap(new[] { Enemy(0, "eA", 10) });
            Assert.False(map.TryReference(500, out _));
            map.Match(500, 10, 1);
            Assert.True(map.TryReference(500, out var reference));
            Assert.Equal("eA", reference);
        }
    }
}
