using Simulant.Content.M10S.Data;
using Simulant.Content.M11S.Data;
using Simulant.Content.M12S.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class HeavyweightPresentationTests
    {
        [Fact]
        public void BrothersHaveDialogueAfterTheFirstThreeMinutes()
        {
            var lines = M10SSchedule.Dialogue;
            Assert.Equal(Enumerable.Range(0, 32), lines.Select(line => (int)line.Row));
            Assert.All(lines, line => Assert.InRange(line.At, 0, M10SSchedule.BattleEnd));
            Assert.True(lines.Last().At > M10SSchedule.SectionStarts.Last());
            Assert.Equal(new uint[] { 0, 2, 4, 5, 8, 10, 13, 18, 21, 23 },
                lines.Where(line => line.Commentator).Select(line => line.Row));
        }

        [Fact]
        public void TyrantHasBothOpeningAnnouncementsAndAllBattleLines()
        {
            Assert.Equal(Enumerable.Range(0, 30), M11SSchedule.Dialogue.Select(line => (int)line.Row).OrderBy(row => row));
            Assert.True(M11SSchedule.Dialogue.Single(line => line.Row == 1).Commentator);
        }

        [Theory]
        [InlineData(174, 0)]
        [InlineData(180.4, 0)]
        [InlineData(200, 2)]
        [InlineData(286, 8)]
        [InlineData(357, 32)]
        public void BackgroundBeforeSectionExcludesEventsAtStart(double at, int play)
        {
            Assert.Equal(play, (int)M11SSchedule.BackgroundBefore(at).Play);
        }

        [Fact]
        public void DoorVenomLineIsInLateSection()
        {
            var line = DoorSchedule.Dialogue.Single(item => item.Row == 14);
            Assert.InRange(line.At, DoorSchedule.VenomousScourge, DoorSchedule.FinalCast);
        }
    }
}
