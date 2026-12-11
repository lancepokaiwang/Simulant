using System;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「青藍之魂＋青藍二重波／四重波」的資料與站位（繁中服分支新增）。時間單位為秒，以青藍之魂開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn 的攻略頁；
    /// 〔推論〕由記錄檔推得；〔自訂〕記錄檔沒有、為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class SoulReapingData
    {
        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 3.7f;
        /// <summary>首領身上出現代表儲存內容的標記。</summary>
        internal const double MarkerAt = 0.94;
        internal const double CastEffectAt = 3.98;
        /// <summary>二重波／四重波開始讀條。</summary>
        internal const double WaveCastAt = 7.15;
        internal const float WaveCastShown = 4.7f;
        internal const double WaveEffectAt = 12.11;
        /// <summary>儲存的技能開始讀條（讀條列顯示 0.7 秒）。</summary>
        internal const double StoredCastAt = 12.34;
        internal const float StoredCastShown = 0.7f;
        /// <summary>儲存的技能結算。</summary>
        internal const double StoredAt = 13.32;
        /// <summary>分攤扇形結算。</summary>
        internal const double WavesAt = 13.50;
        /// <summary>分攤扇形附帶的魔法受傷加重秒數。</summary>
        internal const float VulnerabilityDuration = 0.96f;

        // ── 標記 ──
        /// <summary>儲存兩翼時首領身上的標記。〔記錄檔〕出現這個標記的 3 次，之後放的都是兩翼。</summary>
        internal const uint WingsMarker = 0x25E;
        /// <summary>儲存辣尾時首領身上的標記。〔推論〕第二次青藍之魂都是這個標記，而第二次儲存的一定與第一次相反（攻略）。</summary>
        internal const uint TailMarker = 0x25F;

        // ── 範圍 ──
        /// <summary>儲存的兩翼與暗黑死腕的兩翼位置相同；辣尾從首領位置往南，涵蓋 X 94 到 106。〔記錄檔〕〔遊戲資料〕寬 12。</summary>
        internal static readonly Vector2 TailOrigin = new Vector2(100, 78);
        internal const float StripLength = 100;
        internal const float StripWidth = 12;
        /// <summary>分攤扇形的長度。〔遊戲資料〕EffectRange 100。扇形從首領位置發出。</summary>
        internal const float ConeRange = 100;
        /// <summary>
        /// 分攤扇形的完整張角（度）。遊戲資料沒有記載。〔推論〕攻略稱為「窄扇形」；記錄檔中四重波相鄰兩組從首領看出去只差約 17 度而互不波及，
        /// 所以半角小於 17 度，常見的角度裡 20 度與 30 度都符合，這裡取 20 度。這個數值不確定。
        /// </summary>
        internal const float ConeAngle = 20;

        // ── 分組 ──〔記錄檔〕〔攻略〕兩者一致
        /// <summary>二重波的兩組（各四人）：MT、H1、D1、D3 與 ST、H2、D2、D4。</summary>
        internal static readonly int[][] GroupsOfFour = { new[] { 0, 2, 4, 6 }, new[] { 1, 3, 5, 7 } };
        /// <summary>四重波的四組（各兩人）：MT＋D1、H1＋D3、ST＋D2、H2＋D4。</summary>
        internal static readonly int[][] GroupsOfTwo = { new[] { 0, 4 }, new[] { 2, 6 }, new[] { 1, 5 }, new[] { 3, 7 } };

        internal static int[][] Groups(bool four) => four ? GroupsOfTwo : GroupsOfFour;

        // ── 站位 ──
        /// <summary>站位的隨機取點半徑。</summary>
        internal const float SpotRadius = 0.4f;

        /// <summary>
        /// 各組的站位。wings 為 true 表示儲存的是兩翼（站中間），false 表示辣尾（站兩側）；four 為 true 表示四重波。
        /// 兩翼＋二重、兩翼＋四重、辣尾＋二重取自〔記錄檔〕玩家實際位置的平均；辣尾＋四重在記錄檔沒有出現過，是〔自訂〕。
        /// </summary>
        internal static Vector2 GroupPosition(bool wings, bool four, int group)
        {
            if (!four)
            {
                if (wings)
                    return group == 0 ? new Vector2(97.4f, 92.5f) : new Vector2(102.6f, 92.8f);
                return group == 0 ? new Vector2(92.6f, 98.2f) : new Vector2(107.3f, 98.5f);
            }

            switch (group)
            {
                case 0: return wings ? new Vector2(95.0f, 86.9f) : new Vector2(92.5f, 87);      // MT＋D1
                case 1: return wings ? new Vector2(97.4f, 92.8f) : new Vector2(92.5f, 108);     // H1＋D3
                case 2: return wings ? new Vector2(105.0f, 86.9f) : new Vector2(107.5f, 87);    // ST＋D2
                case 3: return wings ? new Vector2(102.6f, 92.9f) : new Vector2(107.5f, 108);   // H2＋D4
                default: throw new ArgumentOutOfRangeException(nameof(group));
            }
        }

        /// <summary>隊員屬於哪一組。</summary>
        internal static int GroupOf(int slot, bool four)
        {
            var groups = Groups(four);
            for (var i = 0; i < groups.Length; i++)
                if (Array.IndexOf(groups[i], slot) >= 0)
                    return i;
            throw new ArgumentOutOfRangeException(nameof(slot));
        }

        internal static Vector2 Position(int slot, bool wings, bool four) => GroupPosition(wings, four, GroupOf(slot, four));

        /// <summary>從首領位置看某個位置的方位角（度）：正南為 0，往東為正。</summary>
        internal static double BearingFromBoss(Vector2 position)
            => Math.Atan2(position.X - TailOrigin.X, position.Y - TailOrigin.Y) * 180 / Math.PI;

        /// <summary>位置是否在儲存技能的範圍內。</summary>
        internal static bool InStored(bool wings, Vector2 position)
            => wings
                ? ColdGripData.InStrip(ColdGripData.WestWing, StripWidth, position) || ColdGripData.InStrip(ColdGripData.EastWing, StripWidth, position)
                : ColdGripData.InStrip(TailOrigin, StripWidth, position);
    }
}
