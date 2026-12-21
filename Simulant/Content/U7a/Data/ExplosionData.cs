using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「連鎖爆印銘刻＋踩塔」的資料（繁中服分支新增）。時間單位為秒，以連鎖爆印銘刻開始讀條為零點。
    /// <para>來源代號：〔FFLogs〕公開記錄 RrMJFhDNnHYkVfL1 第 3 場；〔使用者〕使用者說明；〔攻略圖〕使用者提供的攻略影片截圖量得；
    /// 〔自訂〕為了讓模擬隊友站位而定的數值；〔未記錄〕當初沒有留下來源。</para>
    /// </summary>
    internal static class ExplosionData
    {
        // 繁中 ACT：火、雷各有一組塔讀條及未踩滿的爆炸。雷四人塔由本機 Action 表補齊。
        internal static uint TowerActionId(bool fire, int count, bool filled = true)
        {
            if (count < 1 || count > 4)
                throw new System.ArgumentOutOfRangeException(nameof(count));
            if (!filled)
                return fire ? 40132u : 40136u;
            switch (count)
            {
                case 1: return fire ? 40131u : 40135u;
                case 2: return fire ? 40122u : 40125u;
                case 3: return fire ? 40123u : 40126u;
                default: return fire ? 40124u : 40127u;
            }
        }

        internal static float WideCast(bool fire) => fire ? 8.2f : 7.9f;

        // ── 時間 ──〔FFLogs〕（連鎖爆印銘刻 125.571 開始讀條；135.59 塔出現、首領開始讀燃燒擊）
        /// <summary>連鎖爆印銘刻的讀條秒數。</summary>
        internal const float TankbusterCast = 5;
        /// <summary>三座塔出現，首領開始讀直線。</summary>
        internal const double TowersAppearAt = TankbusterCast + 5.02;
        /// <summary>塔的讀條秒數（讀條列顯示 10.2）。</summary>
        internal const float TowerCast = 10.5f;
        /// <summary>直線的讀條秒數（讀條列顯示 6.2）。</summary>
        internal const float LineCast = 6.5f;
        /// <summary>直線第一段結算。</summary>
        internal const double LineAt = TowersAppearAt + LineCast;
        /// <summary>雷：直線擴寬結算。</summary>
        internal const double WideAt = LineAt + 1.7;
        /// <summary>火：向兩側擊退。</summary>
        internal const double KnockbackAt = LineAt + 2;
        /// <summary>三座塔結算。</summary>
        internal const double TowersAt = TowersAppearAt + TowerCast;
        /// <summary>連鎖爆印引爆。</summary>
        internal const double BurnMarksAt = TowersAt + 0.5;

        // ── 塔 ──
        /// <summary>塔的半徑；量測塔位時以它為比例尺。〔攻略圖〕</summary>
        internal const float TowerRadius = 4;
        /// <summary>
        /// 北、中、南三座塔相對場中的位置（塔在東側時；西側時 X 取負）：三座塔都離場中 16，北、南兩座偏離東西線 35 度。
        /// 〔九場〕FF Logs 紀錄裡拖到踩塔的五場都相同（原本依〔攻略圖〕量得 (14, ±11)、(17.5, 0)）。
        /// </summary>
        internal static readonly Vector2[] TowerOffsets = { new Vector2(13.1f, -9.2f), new Vector2(16, 0), new Vector2(13.1f, 9.2f) };
        /// <summary>
        /// 三座塔（北、中、南）各需要幾人：2-2-2、1-2-3 的六種排列、1-1-4 的三種排列，合計一定是六人。
        /// 〔九場〕五場踩塔分別是 3-1-2、2-2-2、1-1-4、1-1-4、3-2-1，都在這些組合裡（人數由塔的技能編號得知，依 BossMod）。
        /// </summary>
        internal static readonly int[][] Patterns =
        {
            new[] { 2, 2, 2 },
            new[] { 1, 2, 3 }, new[] { 1, 3, 2 }, new[] { 2, 1, 3 }, new[] { 2, 3, 1 }, new[] { 3, 1, 2 }, new[] { 3, 2, 1 },
            new[] { 1, 1, 4 }, new[] { 1, 4, 1 }, new[] { 4, 1, 1 }
        };

        // ── 直線 ──
        /// <summary>首領回到場中面向北放直線；判定從南側場邊往北涵蓋整條中線。〔使用者〕</summary>
        internal static readonly Vector2 LineOrigin = new Vector2(0, 20);
        /// <summary>火直線擊退的距離。〔未記錄〕；使用者說明：塔的位置約等於被擊退後的落點。</summary>
        internal const float KnockbackDistance = 15;

        // ── 站位 ──〔自訂〕
        /// <summary>坦克在沒有塔的一側等待時離南北中線的距離。</summary>
        internal const float TowerDistance = 15;
        /// <summary>兩名坦克南北錯開的距離（MT 北、ST 南）。</summary>
        internal const float TowerSpacing = 7.5f;
        /// <summary>火：等直線第一段時離南北中線的距離。</summary>
        internal const float WaitDistance = 7;
        /// <summary>火：準備被擊退時離南北中線的距離。</summary>
        internal const float KnockbackWait = 0.8f;
        /// <summary>塔出現後，隊友過這麼久才開始就位（反應時間）。</summary>
        internal const double ReactionDelay = 0.8;
    }
}
