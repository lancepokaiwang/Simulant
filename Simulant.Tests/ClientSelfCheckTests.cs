using Simulant.Core;
using Xunit;

namespace Simulant.Tests
{
    public class ClientSelfCheckTests
    {
        private static ClientSelfCheck.Sample Player() => new ClientSelfCheck.Sample
        {
            Id = 0x1000ABCD,
            Hp = 150000,
            MaxHp = 180000,
            Level = 100,
            Job = 32,
            X = 100,
            Y = 115,
            Z = 0
        };

        [Fact]
        public void Identical_samples_pass()
            => Assert.Empty(ClientSelfCheck.Compare(Player(), Player()));

        [Fact]
        public void Current_hp_may_differ_between_the_two_reads()
        {
            var reference = Player();
            reference.Hp = 120000;
            Assert.Empty(ClientSelfCheck.Compare(Player(), reference));
        }

        [Fact]
        public void A_small_position_difference_is_tolerated_but_a_large_one_is_reported()
        {
            var near = Player();
            near.X += 2;
            Assert.Empty(ClientSelfCheck.Compare(Player(), near));

            var far = Player();
            far.Y += ClientSelfCheck.PositionTolerance + 1;
            Assert.Single(ClientSelfCheck.Compare(Player(), far));
        }

        [Fact]
        public void Each_mismatching_field_is_reported_separately()
        {
            var ours = Player();
            ours.Id = 0;
            ours.MaxHp = 5;
            ours.Hp = 9;
            ours.Level = 0;
            ours.Job = 0;
            ours.X = float.NaN;

            // 角色編號、血量上限、當前血量超過上限、等級、職業、座標。
            Assert.Equal(6, ClientSelfCheck.Compare(ours, Player()).Count);
        }

        [Fact]
        public void A_zero_max_hp_is_reported_even_if_both_sides_agree()
        {
            var ours = Player();
            var reference = Player();
            ours.MaxHp = reference.MaxHp = 0;
            ours.Hp = reference.Hp = 0;
            Assert.Single(ClientSelfCheck.Compare(ours, reference));
        }
    }
}
