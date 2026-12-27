using System;
using System.Numerics;

namespace Simulant.Content.M12S
{
    /// <summary>繁中服分支（試作）：第四層後半試作的站位〔自訂〕；重演範圍來自〔BossMod〕。</summary>
    internal static class M12SPrototypeData
    {
        internal const float RecordRadius = 14;
        internal const float SplashRadius = 5;
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly Vector2 Safe = new Vector2(100, 104);

        /// <summary>八人平均站在半徑 14 公尺的圓上，從北開始順時針。</summary>
        internal static Vector2 Record(int slot)
        {
            var angle = slot * Math.PI / 4;
            return Center + new Vector2((float)Math.Sin(angle), -(float)Math.Cos(angle)) * RecordRadius;
        }
    }
}
