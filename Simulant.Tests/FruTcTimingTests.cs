using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    // 繁中 ACT 的同場相對時間，不依賴私人日誌或玩家資料。
    public class FruTcTimingTests
    {
        [Fact]
        public void DirectorLinesFollowTheirLocalCastAnchors()
        {
            Assert.InRange(P1Schedule.OpeningCastAt - P1Schedule.OpeningLineAt, 7.103, 7.114);
            Assert.Equal(0.089, P1Schedule.UtopianSkyAt - P1Schedule.UtopianLineAt, 3);
            Assert.Equal(0.089, P1Schedule.EnrageAt - P1Schedule.EnrageLineAt, 3);
            Assert.Equal(6.254, P2Schedule.SlapAt - P2Schedule.EntranceLineAt, 3);
            Assert.InRange(P2Schedule.ArmorLineAt, 32.912, 33.006);
            Assert.Equal(0.089, P2Schedule.SwordCastAt - P2Schedule.SwordYellAt(false), 3);
            Assert.Equal(41.020, P2Schedule.SwordYellAt(true));
        }

        [Fact]
        public void PositionUpdatesStayInsideRecordedTimingRanges()
        {
            Assert.InRange(P1Schedule.CenterUpdateDelay, 0.893, 0.896);
            Assert.InRange(P2Schedule.SouthUpdateDelay, 0.714, 0.716);
        }

        [Fact]
        public void DisplayedBarsAndDamageDoNotShareOneDeadline()
        {
            Assert.Equal(9.97, P1Schedule.EnrageHitAt - P1Schedule.EnrageAt, 3);
            Assert.Equal(9.7f, P1Schedule.EnrageCast);
            Assert.Equal(9.257, UtopianSkyData.LineCastAt);
            Assert.True(UtopianSkyData.LinesAt < UtopianSkyData.LineCastAt + UtopianSkyData.LineCastDuration);
            Assert.Equal(6.032, TurnOfHeavensData.FireCastAt);
            Assert.Equal(9.7f, TurnOfHeavensData.BlastburnCast);
            Assert.Equal(9.4f, TurnOfHeavensData.BurnoutCast);
            Assert.Equal(7.7f, TurnOfHeavensData.HaloCast);
            Assert.InRange(TurnOfHeavensData.KnockbackAt - TurnOfHeavensData.FireCastAt - TurnOfHeavensData.BlastburnCast, 0.25, 0.35);
            Assert.InRange(TurnOfHeavensData.FireLineAt - TurnOfHeavensData.FireCastAt - TurnOfHeavensData.LineCastDuration, 0.25, 0.35);
        }

        [Theory]
        [InlineData(true, 8.2f, 0x9CC4, 0x9CC3, 0x9CBA, 0x9CBB, 0x9CBC)]
        [InlineData(false, 7.9f, 0x9CC8, 0x9CC7, 0x9CBD, 0x9CBE, 0x9CBF)]
        public void TowerActionsUseElementAndCapacity(bool fire, float bar, int failure, params int[] success)
        {
            Assert.Equal(bar, ExplosionData.WideCast(fire));
            for (int count = 1; count <= 4; count++)
            {
                Assert.Equal((uint)success[count - 1], ExplosionData.TowerActionId(fire, count));
                Assert.Equal((uint)failure, ExplosionData.TowerActionId(fire, count, false));
            }
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ExplosionData.TowerActionId(fire, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ExplosionData.TowerActionId(fire, 5));
        }

        [Fact]
        public void SlapHitsOccurAfterEachCastBar()
        {
            Assert.Equal(4.7f, P2Schedule.FirstSlapCast);
            Assert.InRange(P2Schedule.FirstSlapHitAt, 4.954, 5.000);
            Assert.InRange(P2Schedule.SecondSlapAt, 6.605, 6.651);
            Assert.Equal(2.2f, P2Schedule.SecondSlapCast);
            Assert.InRange(P2Schedule.SecondSlapHitAt, 9.063, 9.149);
        }

        [Theory]
        [InlineData(true, 0.268, 6.253, 7.058)]
        [InlineData(false, 0.000, 5.986, 6.791)]
        public void KicksUseFirstIcicleAsAnchor(bool axe, double cast, double hit, double cones)
        {
            Assert.Equal(cast, P2Schedule.KickCastAt(axe) - P2Schedule.FirstIcicleAt, 3);
            Assert.Equal(hit, P2Schedule.KickHitAt(axe) - P2Schedule.FirstIcicleAt, 3);
            Assert.Equal(cones, P2Schedule.TsunamiAt(axe) - P2Schedule.FirstIcicleAt, 3);
        }
    }
}
