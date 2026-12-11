using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「引導之翼」的資料與站位（繁中服分支新增）。時間單位為秒，以首領開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）；〔遊戲資料〕繁中服客戶端的技能表；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class EndsEmbraceData
    {
        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 3.7f;
        internal const double CastEffectAt = 3.98;
        /// <summary>每個人腳下的小圈結算，並在當下的位置長出觸手。</summary>
        internal const double DropAt = 4.07;
        /// <summary>觸手開始讀條，直線的方向在這時鎖定（朝當時離它最近的人）。</summary>
        internal const double LinesCastAt = 7.15;
        internal const float LinesCastShown = 2.7f;
        /// <summary>觸手直線結算。和死之恐懼不同，這次有 3 秒的讀條可以躲開。</summary>
        internal const double LinesAt = 10.15;
        /// <summary>小圈附帶的魔法受傷加重秒數。</summary>
        internal const float VulnerabilityDuration = 0.96f;
        /// <summary>分散標記的編號。</summary>
        internal const uint SpreadMarker = 0x266;

        // ── 範圍 ──〔遊戲資料〕
        /// <summary>小圈半徑（AE36：EffectRange 3）。</summary>
        internal const float DropRadius = 3;
        /// <summary>觸手直線（AE17：EffectRange 24、XAxisModifier 6）。</summary>
        internal const float LineLength = 24;
        internal const float LineWidth = 6;

        // ── 站位 ──
        /// <summary>
        /// 放置觸手（小圈結算）時的站位，索引為小隊位置。〔記錄檔〕前三次引導之翼中各職能實際位置的平均：
        /// 坦克與治療在外側、DPS 在內側，和死之恐懼的分配相同。
        /// </summary>
        internal static readonly Vector2[] DropPositions =
        {
            new Vector2(90, 96), new Vector2(112.5f, 92),
            new Vector2(88.4f, 107), new Vector2(116.5f, 105.2f),
            new Vector2(95.2f, 88.8f), new Vector2(105, 93),
            new Vector2(95.3f, 105.5f), new Vector2(106.2f, 110.2f)
        };
        /// <summary>放置觸手時的隨機取點半徑。</summary>
        internal const float DropSpotRadius = 0.4f;
        /// <summary>
        /// 觸手長出來後，站到自己觸手正南方這麼遠的地方，讓直線朝南。〔記錄檔〕多數觸手的直線朝南（面向 0）。〔自訂〕距離。
        /// </summary>
        internal const float BaitDistance = 3.5f;

        /// <summary>引導時的站位：自己觸手的正南方；太靠近南緣時改站到場地內。</summary>
        internal static Vector2 BaitPosition(Vector2 hand)
            => new Vector2(hand.X, Math.Min(hand.Y + BaitDistance, ArenaData.MaxY - ArenaData.EdgeMargin));

        /// <summary>
        /// 直線鎖定後的躲避位置，索引為小隊位置。〔自訂〕前提是八隻觸手都在 DropPositions、直線都朝南：
        /// 北邊四人退到自己觸手的北邊（直線只往南延伸），H1 往西、D3 與 D4 往場地中線、H2 往北偏東。
        /// 實際模擬時會先檢查這個位置有沒有被任何一條直線蓋到，有的話改用 FallbackPositions。
        /// </summary>
        internal static readonly Vector2[] DodgePositions =
        {
            new Vector2(90, 93), new Vector2(112.5f, 89.5f),
            new Vector2(83.8f, 110.5f), new Vector2(116.8f, 101.5f),
            new Vector2(95.2f, 86.5f), new Vector2(105, 90.5f),
            new Vector2(100.2f, 109), new Vector2(100.5f, 113)
        };

        /// <summary>預設的躲避位置被直線蓋到時，依序嘗試的其他位置：場地中線由南到北，再來是北緣。〔自訂〕</summary>
        internal static readonly Vector2[] FallbackPositions =
        {
            new Vector2(100, 112), new Vector2(100, 106), new Vector2(100, 100), new Vector2(100, 94), new Vector2(100, 88),
            new Vector2(91, 86.5f), new Vector2(109, 86.5f), new Vector2(84, 100), new Vector2(116, 100)
        };

        /// <summary>位置是否在一條直線的範圍內。heading 為直線的方向（0 朝南、π/2 朝東）；margin 為額外放寬的距離。</summary>
        internal static bool InLine(Vector2 origin, float heading, Vector2 position, float margin = 0)
        {
            var direction = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            var offset = position - origin;
            var along = Vector2.Dot(offset, direction);
            var across = Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
            return along >= -margin && along <= LineLength + margin && across <= LineWidth / 2 + margin;
        }

        /// <summary>
        /// 在已鎖定的直線之間挑一個躲避位置：先用該位置預設的，再依序試其他位置。全部都被蓋到時回傳預設位置。
        /// </summary>
        internal static Vector2 ChooseDodge(int slot, IReadOnlyList<Vector2> origins, IReadOnlyList<float> headings, float margin)
        {
            bool Safe(Vector2 candidate)
            {
                for (var i = 0; i < origins.Count; i++)
                    if (InLine(origins[i], headings[i], candidate, margin))
                        return false;
                return ArenaData.Contains(candidate, 0.8f);
            }

            if (Safe(DodgePositions[slot]))
                return DodgePositions[slot];
            foreach (var candidate in FallbackPositions)
                if (Safe(candidate))
                    return candidate;
            return DodgePositions[slot];
        }
    }
}
