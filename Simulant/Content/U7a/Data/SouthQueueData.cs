using Simulant.Simulation;
using System;
using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1-3「罪壤斷」南邊排隊的站位資料（繁中服分支新增）。
    /// 原本八人排成筆直的一列、同時到位；實戰排隊會歪歪扭扭，所以每人加一點前後左右偏移與到位時間差。
    /// <para>〔自訂〕下列所有數值（間距、偏移上限、到位延遲）都是使用者 2026-12-14 要求「排隊要不整齊」後自訂的，
    /// 不是紀錄或攻略的數據。只影響排隊，不影響之後的機制站位。</para>
    /// </summary>
    internal static class SouthQueueData
    {
        /// <summary>相鄰兩人的左右間距（公尺）。〔自訂〕沿用原本的排隊公式。</summary>
        internal const float Spacing = 2.2f;

        /// <summary>隊伍在場地中心南邊多遠（公尺）。〔自訂〕沿用原本的排隊公式。</summary>
        internal const float Row = 8f;

        /// <summary>左右偏移上限（公尺）。〔自訂〕上限 0.3 使相鄰兩人至少仍相隔 1.6。</summary>
        internal const float MaxSideJitter = 0.3f;

        /// <summary>前後偏移上限（公尺）。〔自訂〕</summary>
        internal const float MaxDepthJitter = 0.8f;

        /// <summary>到位時間的最大延遲（秒）。〔自訂〕</summary>
        internal const double MaxArrivalDelay = 0.5;

        /// <summary>
        /// 南邊排隊偏移用的亂數種子：從種子、段落類別全名、第幾次出現導出，走獨立串流（<see cref="SegmentSeeds.SouthQueueStream"/>），
        /// 不碰段落亂數。抽成函式是為了測試它和其他串流的種子不同。
        /// </summary>
        internal static int SeedFor(int sessionSeed, string segmentKey, int occurrence)
            => SegmentSeeds.Derive(sessionSeed, segmentKey, occurrence, SegmentSeeds.SouthQueueStream);

        /// <summary>第 index 位（0～7，由西到東）的基準位置，相對於場地中心。</summary>
        internal static Vector2 Offset(int index) => new Vector2((index - 3.5f) * Spacing, Row);

        /// <summary>
        /// 依 index 0→7 各抽一組偏移與延遲，每人依序抽左右、前後、延遲，共抽 24 次。
        /// 只能用該預設的段落亂數，並且接在既有抽籤之後（重播與種子碼依賴抽籤順序）。
        /// </summary>
        internal static (Vector2 Shift, double Delay)[] Jitter(Random random)
        {
            var result = new (Vector2 Shift, double Delay)[8];
            for (var i = 0; i < result.Length; i++)
            {
                var side = (float)((random.NextDouble() * 2 - 1) * MaxSideJitter);
                var depth = (float)((random.NextDouble() * 2 - 1) * MaxDepthJitter);
                var delay = random.NextDouble() * MaxArrivalDelay;
                result[i] = (new Vector2(side, depth), delay);
            }
            return result;
        }
    }
}
