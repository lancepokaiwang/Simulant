using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰主場地的範圍（繁中服分支新增）。走出範圍會摔落陣亡（使用者說明）。
    /// <para>〔推論〕場地是東西 36、南北 30 的長方形，依據有二：
    /// 一是技能的範圍——暗黑死腕把場地東西向分成三條各寬 12 的直條（X 82 到 118），拖入把南北向分成三排各寬 10 的橫排（Y 85 到 115）；
    /// 二是記錄檔中四場、九千多筆玩家位置，X 落在 82.4 到 118.1，Y 落在 85.5 到 115.0。邊界的確切位置沒有直接資料。</para>
    /// </summary>
    internal static class ArenaData
    {
        internal const float MinX = 82;
        internal const float MaxX = 118;
        internal const float MinY = 85;
        internal const float MaxY = 115;
        /// <summary>判定摔落時放寬的距離：記錄檔中有玩家站到 X 118.1、Y 115.0 而沒有摔落。〔自訂〕</summary>
        internal const float FallTolerance = 0.3f;
        /// <summary>模擬隊友的站位至少離邊緣這麼遠。〔自訂〕記錄檔中玩家靠邊時多半離邊緣 1.2 到 1.5。</summary>
        internal const float EdgeMargin = 1.2f;

        /// <summary>位置是否在場地內；margin 為正時要求離邊緣至少這麼遠，為負時放寬。</summary>
        /// <summary>模擬隊員空閒走動時離場地邊緣的最小距離。〔自訂〕</summary>
        internal const float IdleEdgeMargin = 0.6f;

        internal static bool Contains(Vector2 position, float margin = 0)
            => position.X >= MinX + margin && position.X <= MaxX - margin
                && position.Y >= MinY + margin && position.Y <= MaxY - margin;

        /// <summary>是否已經走出場地（含放寬的距離）。</summary>
        internal static bool HasFallen(Vector2 position) => !Contains(position, -FallTolerance);
    }
}
