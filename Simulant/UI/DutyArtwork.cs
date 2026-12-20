using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Simulant.UI
{
    // 繁中服分支：主面板只持有目前副本的一張圖。換圖時先清掉舊圖，讀圖失敗也不會顯示上一個副本。
    internal sealed class DutyArtwork : IDisposable
    {
        private Bitmap _image;

        internal int ImageId { get; private set; }

        internal void Select(uint imageId, Func<int, Bitmap> load)
        {
            if (imageId == ImageId)
                return;

            Dispose();
            if (imageId == 0 || imageId > int.MaxValue)
                return;

            var image = load((int)imageId);
            if (image == null)
                return;

            try
            {
                // 只在換圖時疊一次深色漸層。上方保留文字對比，下方露出副本場景。
                var bounds = new Rectangle(Point.Empty, image.Size);
                using (var graphics = Graphics.FromImage(image))
                using (var shade = new LinearGradientBrush(bounds, Color.FromArgb(205, 10, 17, 30),
                    Color.FromArgb(128, 10, 17, 30), LinearGradientMode.Vertical))
                    graphics.FillRectangle(shade, bounds);

                _image = image;
                ImageId = (int)imageId;
            }
            catch
            {
                image.Dispose();
                throw;
            }
        }

        // 各控制項共用主面板的置中等比裁切，不在每張卡片上重複縮放整張圖。
        internal static RectangleF Crop(Size source, Size viewport, Rectangle tile)
        {
            var scale = Math.Min((float)source.Width / viewport.Width, (float)source.Height / viewport.Height);
            return new RectangleF((source.Width - viewport.Width * scale) / 2 + tile.X * scale,
                (source.Height - viewport.Height * scale) / 2 + tile.Y * scale,
                tile.Width * scale, tile.Height * scale);
        }

        internal void Draw(Graphics graphics, Size viewport, Rectangle tile)
        {
            if (_image == null || viewport.Width <= 0 || viewport.Height <= 0 || tile.Width <= 0 || tile.Height <= 0)
                return;

            var source = Crop(_image.Size, viewport, tile);
            graphics.DrawImage(_image, new Rectangle(Point.Empty, tile.Size), source.X, source.Y,
                source.Width, source.Height, GraphicsUnit.Pixel);
        }

        public void Dispose()
        {
            _image?.Dispose();
            _image = null;
            ImageId = 0;
        }
    }
}
