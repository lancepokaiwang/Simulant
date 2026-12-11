using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「暗黑死腕」的資料（繁中服分支新增）。時間單位為秒，以首領開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10，四場共 9 次暗黑死腕）；〔遊戲資料〕繁中服客戶端的技能表；
    /// 〔攻略〕xivstrat.cn 的攻略頁；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class ColdGripData
    {
        // ── 時間 ──〔記錄檔〕9 次彼此相差不到 0.03 秒
        /// <summary>首領讀條列顯示的秒數。</summary>
        internal const float CastShown = 4.7f;
        /// <summary>首領讀條結束時自己的動作。</summary>
        internal const double CastEffectAt = 4.96;
        /// <summary>兩翼的讀條列顯示秒數（與首領同時開始讀條）。</summary>
        internal const float WingsCastShown = 5.7f;
        /// <summary>兩翼結算。</summary>
        internal const double WingsAt = 5.99;
        /// <summary>半場刀開始讀條。</summary>
        internal const double CleaveCastAt = 6.57;
        /// <summary>半場刀的讀條列顯示秒數。</summary>
        internal const float CleaveCastShown = 0.7f;
        /// <summary>半場刀結算。兩翼結算後只有約 1.6 秒可以移動到安全的三分之一。</summary>
        internal const double CleaveAt = 7.56;

        // ── 範圍 ──範圍都是從起點往南（面向 0）的長方形
        /// <summary>長方形的長度。〔遊戲資料〕AE44、AE0B 的 EffectRange 都是 100，足以涵蓋整個場地的南北向。</summary>
        internal const float Length = 100;
        /// <summary>兩翼每一條的寬度。〔遊戲資料〕AE44：XAxisModifier 12。</summary>
        internal const float WingWidth = 12;
        /// <summary>半場刀的寬度。〔遊戲資料〕AE0B：XAxisModifier 24。</summary>
        internal const float CleaveWidth = 24;
        /// <summary>兩翼的起點：西側直條與東側直條。〔記錄檔〕9 次都相同。</summary>
        internal static readonly Vector2 WestWing = new Vector2(88, 85);
        internal static readonly Vector2 EastWing = new Vector2(112, 85);
        /// <summary>東側安全時半場刀的起點（涵蓋 X 82 到 106）。〔記錄檔〕讀條為 AE0A 的 7 次都是這個位置。</summary>
        internal static readonly Vector2 CleaveWhenEastSafe = new Vector2(94, 85);
        /// <summary>西側安全時半場刀的起點（涵蓋 X 94 到 118）。〔記錄檔〕讀條為 AE09 的 2 次都是這個位置。</summary>
        internal static readonly Vector2 CleaveWhenWestSafe = new Vector2(106, 85);

        internal static Vector2 CleaveOrigin(bool eastSafe) => eastSafe ? CleaveWhenEastSafe : CleaveWhenWestSafe;

        // ── 站位 ──〔自訂〕依〔攻略〕：先在中間躲兩翼，再去沒有暗紫色特效的那一側躲半場刀
        /// <summary>躲兩翼時站在中間直條裡靠安全側的位置（X 座標）。</summary>
        internal static float WaitX(bool eastSafe) => eastSafe ? 103.5f : 96.5f;
        /// <summary>躲半場刀時站的位置（X 座標），在安全的三分之一裡。</summary>
        internal static float SafeX(bool eastSafe) => eastSafe ? 108.5f : 91.5f;
        /// <summary>站位的隨機取點半徑。</summary>
        internal const float SpotRadius = 1;
        /// <summary>每個小隊位置各站一排，避免擠在同一點：Y = FirstRowY + 位置編號 × RowSpacing。</summary>
        internal const float FirstRowY = 89;
        internal const float RowSpacing = 3.2f;

        internal static Vector2 WaitPosition(int slot, bool eastSafe) => new Vector2(WaitX(eastSafe), FirstRowY + slot * RowSpacing);
        internal static Vector2 SafePosition(int slot, bool eastSafe) => new Vector2(SafeX(eastSafe), FirstRowY + slot * RowSpacing);

        /// <summary>位置是否在以 origin 為起點、往南的長方形範圍內。</summary>
        internal static bool InStrip(Vector2 origin, float width, Vector2 position)
            => position.Y >= origin.Y && position.Y <= origin.Y + Length
                && position.X >= origin.X - width / 2 && position.X <= origin.X + width / 2;
    }
}
