using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「青藍衝擊」的資料（繁中服分支新增）。時間單位為秒，以首領開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10，四場共 10 次青藍衝擊）；〔遊戲資料〕繁中服客戶端的技能表；
    /// 〔攻略〕xivstrat.cn 的攻略頁；〔推論〕由記錄檔的命中結果推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class BlueShockwaveData
    {
        // ── 時間 ──〔記錄檔〕10 次讀條的各項時間彼此相差不到 0.03 秒
        /// <summary>讀條列顯示的秒數。</summary>
        internal const float CastShown = 5.7f;
        /// <summary>讀條結束時首領自己的動作。</summary>
        internal const double CastEffectAt = 5.99;
        /// <summary>第一段扇形命中。</summary>
        internal const double FirstHitAt = 7.15;
        /// <summary>第二段之前首領自己的動作。</summary>
        internal const double SecondEffectAt = 10.10;
        /// <summary>第二段扇形命中。</summary>
        internal const double SecondHitAt = 11.26;
        /// <summary>每段命中附加的魔法受傷加重持續秒數；第一段的易傷在第二段命中時還沒結束。</summary>
        internal const float VulnerabilityDuration = 4.96f;
        /// <summary>讀條開始時掛在首領身上、指向仇恨第一位的標記編號，畫面上是跟著目標移動的紅色扇形提示。〔記錄檔〕10 次讀條都有；〔使用者〕確認外觀。</summary>
        internal const uint BossMarker = 0x267;
        /// <summary>首領沒有讀條時的普攻間隔。</summary>
        internal const double AutoAttackInterval = 3.04;

        // ── 範圍 ──
        /// <summary>扇形的長度。〔遊戲資料〕技能 AE31：CastType 13、EffectRange 100。</summary>
        internal const float ConeRange = 100;
        /// <summary>
        /// 扇形的完整張角（度）。遊戲資料沒有記載角度。〔推論〕22 筆命中紀錄中，被波及的人偏離扇形中線最多 43.6 度，
        /// 沒被波及的人最少 47.9 度，介於兩者之間的常見角度只有 90 度（半角 45 度）。
        /// </summary>
        internal const float ConeAngle = 90;

        // ── 位置 ──
        /// <summary>首領的位置，扇形由此發出。〔記錄檔〕</summary>
        internal static readonly Vector2 BossPosition = new Vector2(100, 78);
        /// <summary>第一段的坦克站位（西北角）。〔記錄檔〕10 次的平均位置；〔攻略〕MT 去西北角。</summary>
        internal static readonly Vector2 FirstTankSpot = new Vector2(83.3f, 86.3f);
        /// <summary>第二段的坦克站位（東北角）。〔記錄檔〕〔攻略〕ST 去東北角。</summary>
        internal static readonly Vector2 SecondTankSpot = new Vector2(116.5f, 86.5f);
        /// <summary>其他人在場中集合的位置。〔攻略〕在場中躲避；〔記錄檔〕實際多站在場地中心略偏南。</summary>
        internal static readonly Vector2 PartySpot = new Vector2(100, 102);
        /// <summary>其他人集合位置的隨機取點半徑。〔自訂〕</summary>
        internal const float PartySpotRadius = 3;
    }
}
