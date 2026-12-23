using System;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「暴風破」的資料（繁中服分支新增）。本體版（開場）與分身版（光輪召喚前）共用同一套扇形與站位，
    /// 只有讀條時間不同。時間單位為秒，以各自開始讀條為零點。
    /// <para>來源代號：〔FFLogs〕公開記錄 RrMJFhDNnHYkVfL1 第 3 場；〔BossMod〕FRU 模組的技能範圍；〔自訂〕為了讓模擬隊友站得開而定的數值，沒有實戰資料。</para>
    /// </summary>
    internal static class CyclonicBreakData
    {
        // ── 扇形 ──
        /// <summary>相鄰兩發扇形的間隔。〔FFLogs〕</summary>
        internal const double ConeInterval = 2.05;
        /// <summary>扇形長度。〔BossMod〕</summary>
        internal const float ConeRange = 60;
        /// <summary>扇形角度（度）。〔BossMod〕</summary>
        internal const float ConeAngle = 22.5f;
        /// <summary>後續每一發扇形順時針偏移的角度，等於走位時的「半格」。</summary>
        internal static readonly double HalfStep = Math.PI / 8;

        // ── 站位 ──
        /// <summary>引導第一發扇形時離場中的距離。〔自訂〕</summary>
        internal const float SpotRadius = 8;
        /// <summary>雙人分攤時兩人會合處離場中的距離。〔自訂〕</summary>
        internal const float PairRadius = 7;
        /// <summary>八人分散時離場中的距離。〔自訂〕</summary>
        internal const float SpreadRadius = 9.5f;
        /// <summary>
        /// 引導位的朝向，依 MT、ST、H1、H2、D1、D2、D3、D4 的順序。朝向 π 為北、π/2 為東、0 為南，數值減少為順時針。
        /// </summary>
        internal static readonly double[] SpotHeadings =
        {
            Math.PI, 0, Math.PI * 1.5, Math.PI * 0.5, -Math.PI * 0.25, Math.PI * 0.25, Math.PI * 1.25, Math.PI * 0.75
        };
        /// <summary>雙人分攤的搭檔：每位坦補配相鄰方位的一位 DPS。</summary>
        internal static readonly int[] Partners = { 6, 5, 4, 7, 2, 1, 0, 3 };

        // ── 本體版（開場）〔FFLogs〕：開怪後 7.179 秒開始讀條（顯示 6.2 秒）、14.262 秒第一發 ──
        internal const float BossCastDuration = 6.2f;
        internal const double BossFirstConeAt = 7.08;
        /// <summary>連鎖爆印銘刻開始讀條（19.249 − 7.179）。〔FFLogs〕</summary>
        internal const double BossTankbusterCastAt = BossFirstConeAt + ConeInterval * 2 + 0.89;
        /// <summary>連鎖爆印銘刻讀條列顯示的秒數。〔FFLogs〕</summary>
        internal const float TankbusterCastDuration = 4.7f;
        /// <summary>〔FF Logs〕19.249 開始讀條、24.246 附加連鎖爆印。結算與減傷都以段落零點為準。</summary>
        internal const double TankbusterHitAt = BossTankbusterCastAt + 5.0;
        /// <summary>
        /// 死刑命中後 0.8 秒，被打的坦克得到物理受傷加重（2940）14 秒；P1 兩次死刑都有。
        /// 〔記錄檔〕使用者的 ACT 記錄檔三場一致（繁中服分支，2026-12-23）。
        /// </summary>
        internal const float TankbusterVulnerabilitySeconds = 14;
        internal const double TankbusterVulnerabilityDelay = 0.8;
        /// <summary>連鎖爆印狀態的持續時間。〔FFLogs〕</summary>
        internal const float PowderMarkDuration = 16;

        // ── 分身版〔FFLogs〕：48.895 秒開始讀條（顯示 6.7 秒）、56.480 秒第一發 ──
        internal const float ImageCastDuration = 6.7f;
        internal const double ImageFirstConeAt = 7.585;
        /// <summary>光輪召喚開始讀條的時間（56.924 − 48.895）。〔FFLogs〕</summary>
        internal const double TurnOfHeavensCastAt = 8.03;
    }
}
