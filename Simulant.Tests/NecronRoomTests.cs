using System.Numerics;
using Simulant.Content.NecronEx.Data;
using Xunit;

namespace Simulant.Tests
{
    public class NecronRoomTests
    {
        [Theory]
        [InlineData(-410, true, false)]
        [InlineData(-410.01f, true, false)]
        [InlineData(0, false, false)]
        [InlineData(-413, false, true)]
        [InlineData(-387, false, false)]
        public void EntryChecksObservedHeight(float z, bool landed, bool fell)
        {
            Assert.Equal(landed, NecronRoom.AtEntryHeight(z));
            Assert.Equal(fell, NecronRoom.BelowRoom(z));
        }

        [Fact]
        public void RouteRequiresMovementAndCorrectHeight()
        {
            Assert.False(NecronRoom.OnPad(0, NecronRoom.Entry));
            for (int i = 0; i < NecronRoom.Pads.Length; i++)
            {
                var pad = NecronRoom.Pads[i];
                Assert.True(NecronRoom.OnPad(i, pad));
                Assert.False(NecronRoom.OnPad(i, pad + Vector3.UnitZ * 3));
                if (i < 4) Assert.False(NecronRoom.OnPad(i, NecronRoom.Landings[i]));
                if (i < 3) Assert.False(NecronRoom.OnPad(i+1, NecronRoom.Landings[i]));
            }
            Assert.True(NecronRoom.OnPad(4, NecronRoom.Landings[3]));
            Assert.False(NecronRoom.OnPad(5, NecronRoom.Return));
        }
    }
}
