using System;

namespace Simulant.UI
{
    /// <summary>
    /// 重播浮動視窗進度條的座標換算（繁中服分支新增，重播跳轉）：進度條從 left 開始、寬 width 像素，代表紀錄的 0～end 秒。
    /// 超出範圍的一律夾到兩端。
    /// </summary>
    internal static class ReplayTimelineGeometry
    {
        /// <summary>進度條上 x 像素對應的紀錄時間。</summary>
        internal static double TimeAt(int x, int left, int width, double end)
        {
            if (width <= 0 || end <= 0)
                return 0;
            var fraction = Math.Max(0, Math.Min(1, (double)(x - left) / width));
            return fraction * end;
        }

        /// <summary>紀錄時間 t 在進度條上的 x 像素。</summary>
        internal static int XAt(double t, int left, int width, double end)
        {
            if (width <= 0 || end <= 0)
                return left;
            var fraction = Math.Max(0, Math.Min(1, t / end));
            return left + (int)Math.Round(fraction * width);
        }
    }
}
