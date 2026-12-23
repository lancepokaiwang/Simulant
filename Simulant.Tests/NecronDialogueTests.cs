using Simulant.Content.NecronEx.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class NecronDialogueTests
    {
        [Fact]
        public void FullFightUsesOnlyRecordedDirectorSubrows()
        {
            var cues = NecronDialogue.Between(0, NecronSchedule.EndingEndsAt, t => t).ToArray();
            Assert.Equal(new uint[] { 0, 2, 3, 1, 10, 4, 5, 14, 7, 6, 11, 9, 15, 13, 1, 10, 17 },
                cues.Select(c => c.Row).ToArray());
            Assert.Equal(cues.Select(c => c.At).OrderBy(x => x), cues.Select(c => c.At));
            Assert.Equal(0x80000027u, NecronDialogue.Command);
            Assert.Equal(2u, NecronDialogue.NameKind);
            Assert.Equal(0x360Du, NecronDialogue.NameId);
            Assert.Equal(NecronSchedule.Neutron2 - 2.11, cues[15].At, 3);
        }

        [Fact]
        public void CastOwnsEarlyLineAcrossAddHoldAndPersonalRoomSkip()
        {
            var skip = NecronSchedule.PersonalArenaTo - NecronSchedule.PersonalArenaFrom - NecronSchedule.PersonalArenaPause;
            var cues = NecronDialogue.Between(0, NecronSchedule.EndingEndsAt,
                t => t >= NecronSchedule.PersonalArenaFrom ? t - skip : t).ToArray();
            var held = cues.First(c => c.Anchor >= NecronSchedule.EternalDarkness);
            Assert.Equal(5u, held.Row);
            Assert.Equal(NecronSchedule.EternalDarkness - 0.09, held.At, 3);
            Assert.Equal(NecronSchedule.Grasp1 - 0.09 - skip, cues.Single(c => c.Row == 7).At, 3);
        }

        [Fact]
        public void SoloAndHalfPracticeNeverReplayUnrelatedLines()
        {
            var front = NecronDialogue.Between(0, NecronSchedule.GrandCross - 2, t => t);
            Assert.Equal(new uint[] { 0, 2, 3 }, front.Select(c => c.Row).ToArray());
            var back = NecronDialogue.Between(NecronSchedule.Grasp1, NecronSchedule.EndingEndsAt,
                t => t - NecronSchedule.Grasp1).ToArray();
            Assert.Equal(0d, back.First().At);
            Assert.Equal(7u, back.First().Row);
            var cross = NecronDialogue.Between(NecronSchedule.GrandCross, NecronSchedule.Neutron1,
                t => t - NecronSchedule.GrandCross).Single();
            Assert.Equal(1u, cross.Row);
            Assert.Equal(0d, cross.At);
            var neutron = NecronDialogue.Between(NecronSchedule.Neutron1, NecronSchedule.Neutron1 + 0.01,
                t => t - NecronSchedule.Neutron1);
            Assert.Equal(new uint[] { 10, 4 }, neutron.Select(c => c.Row).ToArray());
        }
    }
}
