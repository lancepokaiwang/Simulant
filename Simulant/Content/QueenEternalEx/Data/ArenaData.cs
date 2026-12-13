using System;
using System.Numerics;

namespace Simulant.Content.QueenEternalEx.Data
{
    /// <summary>場地的形狀（繁中服分支新增）。</summary>
    internal enum ArenaShape
    {
        /// <summary>平常的正方形場地（邊長 40）。</summary>
        Normal,
        /// <summary>風之虛景：北、南兩個平台，加上兩條斜的通道。</summary>
        Wind,
        /// <summary>土之虛景：東西兩個平台，其餘地方大家飄在空中（重力異常），範圍同正方形場地。</summary>
        Earth,
        /// <summary>二階段的土平台：只有東西兩個平台，其他地方會摔落。〔BossMod〕</summary>
        EarthPlatforms,
        /// <summary>二階段的冰平台：東、西兩條長平台與中間的窄平台。〔BossMod〕</summary>
        Ice,
    }

    /// <summary>
    /// 極 永恆女王殲滅戰的場地範圍（繁中服分支新增）。走出場地會摔落陣亡。
    /// 形狀取自 BossMod 的 Ex3Sphene 模組（〔BossMod〕），以場地中心 (100, 100) 為原點，北為 −Y。
    /// </summary>
    internal static class ArenaData
    {
        /// <summary>正方形場地的半邊長。〔BossMod〕</summary>
        internal const float HalfSize = 20;
        /// <summary>隊員空閒時隨意走動，離場地邊緣至少這麼遠。</summary>
        internal const float IdleEdgeMargin = 1.5f;

        // 風之虛景〔BossMod〕：北平台 x −12.5～12.5、y −20～−15；南平台 x −12.5～12.5、y 0～5；
        // 兩條斜通道連接北平台與南平台，在 (0, −7.5) 附近交叉。
        private static readonly Vector2[] WindDiagonal1 = { new Vector2(-11, -15), new Vector2(-3.5f, -15), new Vector2(11, 0), new Vector2(3.5f, 0) };
        private static readonly Vector2[] WindDiagonal2 = { new Vector2(3.5f, -15), new Vector2(11, -15), new Vector2(-3.5f, 0), new Vector2(-11, 0) };
        internal const float WindPlatformHalfWidth = 12.5f;
        internal const float WindNorthTop = -20, WindNorthBottom = -15, WindSouthTop = 0, WindSouthBottom = 5;

        /// <summary>offset（相對場地中心）是否在場地內，而且離邊緣至少 margin。</summary>
        internal static bool Contains(ArenaShape shape, Vector2 offset, float margin = 0)
        {
            if (margin <= 0)
                return ContainsPoint(shape, offset);
            // 往四個方向各偏 margin 都還在場地內，才算離邊緣夠遠（只用於隊員空閒時的走動範圍）。
            return ContainsPoint(shape, offset) && ContainsPoint(shape, offset + new Vector2(margin, 0)) && ContainsPoint(shape, offset - new Vector2(margin, 0))
                && ContainsPoint(shape, offset + new Vector2(0, margin)) && ContainsPoint(shape, offset - new Vector2(0, margin));
        }

        private static bool ContainsPoint(ArenaShape shape, Vector2 p)
        {
            switch (shape)
            {
                case ArenaShape.Wind:
                    return InRect(p, -WindPlatformHalfWidth, WindPlatformHalfWidth, WindNorthTop, WindNorthBottom)
                        || InRect(p, -WindPlatformHalfWidth, WindPlatformHalfWidth, WindSouthTop, WindSouthBottom)
                        || InConvex(p, WindDiagonal1) || InConvex(p, WindDiagonal2);
                case ArenaShape.Earth:
                    // 土之虛景：沒有浮空的人只能站在平台上；浮空的人由 QueenPreset 改用正方形判定。
                case ArenaShape.EarthPlatforms:
                    return OnEarthPlatform(p);
                case ArenaShape.Ice:
                    // 〔BossMod〕西、東平台 x ±8～±16、y −20～10；中間 x −2～2、y −10～10。
                    return (Math.Abs(p.X) >= 8 && Math.Abs(p.X) <= 16 && p.Y >= -20 && p.Y <= 10) || InRect(p, -2, 2, -10, 10);
                default:
                    return Math.Abs(p.X) <= HalfSize && Math.Abs(p.Y) <= HalfSize;
            }
        }

        /// <summary>土之虛景的平台：東西各一個，中心 (±8, −6)、半寬 4、半高 8。〔BossMod〕</summary>
        internal static bool OnEarthPlatform(Vector2 offset)
            => Math.Abs(Math.Abs(offset.X) - 8) <= 4 && Math.Abs(offset.Y + 6) <= 8;

        /// <summary>
        /// 土之虛景平台上的重力井（使用者稱「浮空裝置」）：踩進去浮空，再踩一次落地。
        /// 〔推論〕位置與半徑由記錄檔裡切換浮空的瞬間各人的位置推得：中心在兩個平台的中央 (±8, −6)，切換時離中心約 1～3 米，取半徑 2.5。
        /// </summary>
        internal static readonly Vector2[] GravityWells = { new Vector2(-8, -6), new Vector2(8, -6) };
        internal const float GravityWellRadius = 2.5f;

        /// <summary>offset 所在的重力井編號（0 西、1 東），不在井裡為 −1。</summary>
        internal static int GravityWellAt(Vector2 offset)
        {
            for (var i = 0; i < GravityWells.Length; i++)
                if (Vector2.Distance(offset, GravityWells[i]) <= GravityWellRadius)
                    return i;
            return -1;
        }

        private static bool InRect(Vector2 p, float x0, float x1, float y0, float y1) => p.X >= x0 && p.X <= x1 && p.Y >= y0 && p.Y <= y1;

        /// <summary>凸多邊形（頂點依序排列，順時針或逆時針皆可）是否包含 p（含邊界）。</summary>
        internal static bool InConvex(Vector2 p, Vector2[] polygon)
        {
            var sign = 0;
            for (var i = 0; i < polygon.Length; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Length];
                var cross = (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
                if (Math.Abs(cross) < 1e-6f)
                    continue;
                var s = cross > 0 ? 1 : -1;
                if (sign == 0)
                    sign = s;
                else if (s != sign)
                    return false;
            }
            return true;
        }
    }
}
