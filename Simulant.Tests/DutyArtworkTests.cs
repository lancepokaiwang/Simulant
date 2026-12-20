using System;
using System.Drawing;
using Simulant.UI;
using Xunit;

namespace Simulant.Tests
{
    public class DutyArtworkTests
    {
        [Fact]
        public void SameImageIsReusedAndSwitchingReleasesTheOldBitmap()
        {
            using (var image = new DutyArtwork())
            {
                int loads = 0;
                Bitmap last = null;
                Bitmap Load(int id) { ++loads; return last = new Bitmap(94, 30); }

                image.Select(112587, Load);
                var first = last;
                image.Select(112587, Load);
                Assert.Equal(1, loads);
                Assert.Equal(112587, image.ImageId);
                image.Select(112613, Load);
                Assert.Equal(2, loads);
                Assert.Equal(112613, image.ImageId);
                Assert.Throws<ArgumentException>(() => first.Width);
                image.Select(0, Load);
                Assert.Equal(0, image.ImageId);
                Assert.Equal(2, loads);
                Assert.Throws<ArgumentException>(() => last.Width);
            }
        }

        [Fact]
        public void UnknownOrUnreadableImageNeverLeavesThePreviousDutyVisible()
        {
            using (var image = new DutyArtwork())
            {
                image.Select(10, _ => new Bitmap(100, 32));
                image.Select(11, _ => null);
                Assert.Equal(0, image.ImageId);
                image.Select(10, _ => new Bitmap(100, 32));
                Assert.Throws<InvalidOperationException>(() => image.Select(12, _ => throw new InvalidOperationException()));
                Assert.Equal(0, image.ImageId);
                image.Select(uint.MaxValue, _ => throw new InvalidOperationException());
                Assert.Equal(0, image.ImageId);
                image.Select(12, _ => new Bitmap(100, 32));
                Assert.Equal(12, image.ImageId);
            }
        }

        [Fact]
        public void ClosingThePanelReleasesItsLastImage()
        {
            var bitmap = new Bitmap(24, 8);
            var image = new DutyArtwork();
            image.Select(1, _ => bitmap);
            image.Dispose();
            image.Dispose();
            Assert.Equal(0, image.ImageId);
            Assert.Throws<ArgumentException>(() => bitmap.Width);
        }

        [Theory]
        [InlineData(1180, 760)]
        [InlineData(852, 542)]
        [InlineData(2560, 600)]
        [InlineData(400, 800)]
        [InlineData(1, 1)]
        public void AdjacentPanelsUseTheSameUndistortedScene(int width, int height)
        {
            var size = new Size(width, height);
            var source = new Size(1128, 360);
            var all = DutyArtwork.Crop(source, size, new Rectangle(Point.Empty, size));
            Assert.InRange(all.X, -0.001f, source.Width);
            Assert.InRange(all.Y, -0.001f, source.Height);
            Assert.InRange(all.Right, 0, source.Width + 0.001f);
            Assert.InRange(all.Bottom, 0, source.Height + 0.001f);
            Assert.Equal(all.Width / width, all.Height / height, 4);
            Assert.True(Math.Abs(all.Height - source.Height) < 0.001 || Math.Abs(all.Width - source.Width) < 0.001);
            int split = width / 3;
            var a = DutyArtwork.Crop(source, size, new Rectangle(0, 0, split, height));
            var b = DutyArtwork.Crop(source, size, new Rectangle(split, 0, width - split, height));
            Assert.InRange(Math.Abs(a.Right - b.Left), 0, 0.001f);
            Assert.InRange(Math.Abs(b.Right - all.Right), 0, 0.001f);
        }
    }
}
