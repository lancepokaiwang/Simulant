using System;
using System.Numerics;

namespace Simulant.Content.M9S
{
    /// <summary>繁中服分支（試作）：第一層試作的場地範圍與站位。場地尺寸來自〔BossMod〕，站位是〔自訂〕。</summary>
    internal static class M9SPrototypeData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        /// <summary>一般場地半寬 20；變窄後東西半寬 10〔BossMod〕。</summary>
        internal const float HalfSize = 20;
        internal const float NarrowHalfWidth = 10;

        /// <summary>位置是否在場地裡，<paramref name="margin"/> 是離邊緣保留的距離。</summary>
        internal static bool Contains(Vector2 position, bool narrow, float margin = 0)
            => Math.Abs(position.X - Center.X) <= (narrow ? NarrowHalfWidth : HalfSize) - margin
               && Math.Abs(position.Y - Center.Y) <= HalfSize - margin;

        internal static uint HalfMoonId(bool leftFirst, bool first)
            => leftFirst ? (first ? 45943u : 45944u) : (first ? 45947u : 45948u);

        /// <summary>扇形朝向。首領面向北：左（西）是 -π/2，右（東）是 π/2。</summary>
        internal static float HalfMoonHeading(bool leftFirst, bool first)
            => (float)(leftFirst == first ? -Math.PI / 2 : Math.PI / 2);

        /// <summary>站在這一刀的另一邊，離中線 3 公尺，換邊距離短。</summary>
        internal static Vector2 HalfMoonSafe(int slot, bool leftFirst, bool first)
            => Center + new Vector2(leftFirst == first ? 3 : -3, slot * 1.6f - 5.6f);

        internal static Vector2 Buster(int slot)
            => slot == 0 ? new Vector2(100, 90) : slot == 1 ? new Vector2(100, 111) : new Vector2(90, 100);

        internal static Vector2 Narrow(int slot)
            => slot == 0 ? new Vector2(100, 93) : new Vector2(slot % 2 == 0 ? 96 : 104, 106);
    }
}
