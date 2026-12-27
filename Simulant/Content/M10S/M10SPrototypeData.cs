using System.Numerics;

namespace Simulant.Content.M10S
{
    /// <summary>繁中服分支（試作）：第二層試作的分組與站位〔自訂〕。</summary>
    internal static class M10SPrototypeData
    {
        /// <summary>MT 組是 MT／H1／D1／D3（編號為偶數），ST 組是 ST／H2／D2／D4。</summary>
        internal static bool IsRedGroup(int slot) => slot % 2 == 0;

        internal static Vector2 Split(int slot)
        {
            var side = IsRedGroup(slot) ? -1 : 1;
            return slot < 2 ? new Vector2(100 + side * 13, 97) : new Vector2(100 + side * 8, slot < 4 ? 109 : 105);
        }

        /// <summary>兩名坦克在西北分攤，其他人離開 6 公尺以上。</summary>
        internal static Vector2 Stack(int slot) => slot < 2 ? new Vector2(87, 95) : Split(slot);
    }
}
