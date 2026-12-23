using Simulant.Content.NecronEx;
using Simulant.Content.NecronEx.Data;
using Xunit;

namespace Simulant.Tests
{
    public class NecronIncomingTests
    {
        [Theory]
        [InlineData(0xAE47, false)]
        [InlineData(0xAE31, false)]
        [InlineData(0xAE22, true)]
        [InlineData(0xAE2B, true)]
        [InlineData(0xAE08, true)]
        public void PhysicalSchoolMatchesHitFlags(int id, bool physical)
        {
            Assert.Equal(physical, NecronIncoming.Physical((uint)id));
            Assert.True(NecronIncoming.Fraction((uint)id, true, 1) > 0);
        }

        [Theory]
        [InlineData(0xAE30)]
        [InlineData(0xAE32)]
        [InlineData(0xAE24)]
        [InlineData(0xAE45)]
        [InlineData(0xAE34)]
        [InlineData(0xFFFF)]
        public void AnimationAndScriptedWipeDoNotDoubleHit(int id)
            => Assert.Equal(0, NecronIncoming.Fraction((uint)id, false, 8));

        [Theory]
        [InlineData(0xAE0F, 4)]
        [InlineData(0xAE10, 2)]
        public void FewerStackParticipantsIncreaseDamage(int id, int count)
        {
            var normal = NecronIncoming.Fraction((uint)id, false, count);
            Assert.Equal(normal * 2, NecronIncoming.Fraction((uint)id, false, count / 2), 6);
            Assert.Equal(0, NecronIncoming.Fraction((uint)id, false, 0));
        }

        [Fact]
        public void BothCrossDirectionsAndCorrectTowerSurvive()
        {
            double Hit(ActionId action) => NecronIncoming.Fraction((uint)action, false, 8);
            Assert.InRange(Hit(ActionId.大十字_十字) * 2, .01, .99);
            Assert.InRange(Hit(ActionId.放電), .01, .99);
            Assert.InRange(Hit(ActionId.大十字_分散), .01, .99);
            Assert.InRange(Hit(ActionId.永世黑暗_全體), .01, .99);
        }

        [Fact]
        public void LethalDamageAndRecoveryRespectDeathAndHpFloor()
        {
            Assert.Equal(99u, NecronIncoming.Loss(140, 100, true));
            Assert.Equal(100u, NecronIncoming.Loss(140, 100, false));
            Assert.Equal(0u, NecronIncoming.Loss(140, 0, true));
            Assert.Equal(0u, NecronIncoming.Loss(-1, 100, false));
            Assert.Equal(0u, NecronIncoming.Heal(0, 100, 2, false));
            Assert.Equal(0u, NecronIncoming.Heal(10, 100, 0, true));
            Assert.Equal(5u, NecronIncoming.Heal(95, 100, 2, true));
            Assert.Equal(12u, NecronIncoming.Heal(10, 100, 1, true));
        }

        [Theory]
        [InlineData(0xAE47, true, 1)]
        [InlineData(0xAE3A, false, 1)]
        [InlineData(0xAE3A, true, 3)]
        [InlineData(0xAE31, true, 3)]
        [InlineData(0xAE08, true, 1)]
        public void DebuffDoesNotAmplifyItsOwnHitOrAuto(int id, bool previous, double expected)
        {
            Assert.Equal(expected, NecronIncoming.Vulnerability((uint)id, false, true, previous));
            Assert.Equal(expected * 1.3, NecronIncoming.Vulnerability((uint)id, true, true, previous));
        }

        [Fact]
        public void Level100PartyUsesRecordedSlotHpAndSurvivesSpread()
        {
            Assert.Equal(8, NecronIncoming.PartyHp.Count);
            for (int slot = 0; slot < 8; slot++)
            {
                var hp = NecronIncoming.PartyHp[slot];
                Assert.InRange(hp, slot < 2 ? 250000u : 160000u, slot < 2 ? 280000u : 190000u);
                var loss = NecronIncoming.Loss(hp * NecronIncoming.Fraction(0xAE3A, slot < 2, 1), hp, false);
                Assert.InRange((double)loss / hp, slot < 2 ? .299 : .499, slot < 2 ? .301 : .501);
                Assert.True(NecronIncoming.Heal(hp - loss, hp, 2, slot < 2) > 10000);
            }
        }

        [Fact]
        public void SuccessfulEightWaySpreadSurvivesItsOwnStatus()
        {
            for (int slot = 0; slot < 8; slot++)
            {
                var raw = 10000 * NecronIncoming.Fraction(0xAE3A, slot < 2, 1);
                Assert.Equal(slot < 2 ? 3000u : 5000u, NecronIncoming.Loss(raw *
                    NecronIncoming.Vulnerability(0xAE3A, false, true, false), 10000, false));
            }
        }

        [Fact]
        public void CorrectOpeningTankSwapSurvivesAutoAttacks()
        {
            uint[] hp = { 10000, 10000 };
            for (int tick = 0; tick <= 2250; tick++)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    if (tick > 0 && tick % 250 == 0)
                        hp[slot] += NecronIncoming.Heal(hp[slot], 10000, 2, true);
                    foreach (var at in NecronSchedule.FrontAutoAttacks)
                        if (tick == (int)System.Math.Round(100 * at) && slot == (tick < 1500 ? 0 : 1))
                            hp[slot] -= NecronIncoming.Loss(10000 * NecronIncoming.Fraction(0xAE47, true, 1) * NecronIncoming.Vulnerability(0xAE47, false, tick >= 1852, true), hp[slot], false);
                    if (tick == (slot == 0 ? 1441 : 1852))
                        hp[slot] -= NecronIncoming.Loss(10000 * NecronIncoming.Fraction(0xAE31, true, 1), hp[slot], false);
                    Assert.True(hp[slot] > 0);
                }
            }
        }
    }
}
