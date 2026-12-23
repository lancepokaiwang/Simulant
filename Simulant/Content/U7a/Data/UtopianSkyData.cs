using System;
using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「樂園絕技」的資料（繁中服分支新增）。時間單位為秒，以開始讀條為零點。
    /// <para>來源代號：〔BossMod〕FRUStates.P1UtopianSky、P1UtopianSky.cs；〔cactbot〕futures_rewritten.txt；
    /// 〔自訂〕為了讓模擬隊友站位而定的數值，沒有實戰資料。這個機制沒有實戰回放可逐項對照。</para>
    /// </summary>
    internal static class UtopianSkyData
    {
        // ── 時間 ──〔BossMod〕〔cactbot〕
        /// <summary>讀條列顯示的秒數（FF Logs 記錄 3.7 秒）；首領消失與結算改看 <see cref="ResolveAt"/>。</summary>
        internal const float CastDuration = 4;
        /// <summary>
        /// 樂園絕技結算（〔FF Logs〕 9 場讀條開始到結算 3.96～4.00 秒，中位數 3.97），同一刻無法選中（3 場查過）。
        /// 繁中服分支：原本結算與首領消失為 4.3、4.5 秒，與實戰紀錄不符，改為同一刻（3.97 秒）。
        /// </summary>
        internal const double ResolveAt = 3.97;
        /// <summary>
        /// 八個分身出現。繁中服分支（2026-12-23）：〔記錄檔〕使用者的 ACT 記錄檔三場都是讀條開始後 7.10 秒（原本照 BossMod 推得 5.0）。
        /// </summary>
        internal const double ImagesAppearAt = 7.10;
        /// <summary>
        /// 八個分身隱去（繁中服分支，2026-12-23）。〔記錄檔〕三場都是 12.29 秒：舉手的播 4576、其餘播 4575
        /// （〔遊戲資料〕mon_sp/[SKL_ID]/hide/mon_sp004、mon_sp003）。結算直線前舉手的三個再現形。
        /// </summary>
        internal const double ImagesLeaveAt = 12.29;
        internal const uint RaisedImageLeaveTimeline = 4576, ImageLeaveTimeline = 4575;
        /// <summary>隱去的動作播多久後停到場外。〔推論〕</summary>
        internal const double ImageLeaveSeconds = 1.0;
        /// <summary>三個分身舉手。</summary>
        internal const double ArmsRaisedAt = CastDuration + 5.2;
        // 繁中 ACT：三個同時起讀的 9CDE 和直線傷害 9CDD 是不同事件。
        internal const double LineCastAt = 9.257;
        internal const float LineCastDuration = 9.7f;
        /// <summary>連鎖爆印引爆（持有者與離他最近的一人）。</summary>
        internal const double BurnMarkAt = ArmsRaisedAt + 0.2;
        /// <summary>三條直線結算。</summary>
        internal const double LinesAt = BurnMarkAt + 8.9;
        /// <summary>四人分攤或八人分散結算。</summary>
        internal const double StackSpreadAt = LinesAt + 0.8;

        // ── 範圍 ──〔BossMod〕
        /// <summary>直線的長度。</summary>
        internal const float LineLength = 50;
        /// <summary>直線的寬度。</summary>
        internal const float LineWidth = 16;
        /// <summary>分身離場中的距離。</summary>
        internal const float ImageRadius = 20;

        // ── 站位 ──〔自訂〕
        /// <summary>隊友在場邊就位時離場中的距離。</summary>
        internal const float EdgeRadius = 19;
        /// <summary>四人分攤時離場中的距離。</summary>
        internal const float StackDistance = 16;
        /// <summary>ST 開場先靠近 MT 的角度偏移，用來吃第二個連鎖爆印。</summary>
        internal static readonly double StInitialOffset = 38 * Math.PI / 180;
        /// <summary>
        /// 各人負責的方位，依 MT、ST、H1、H2、D1、D2、D3、D4 的順序；方位編號 0 為北，順時針遞增。
        /// ST 與 D4 互換：ST 在東北靠近 MT，D4 去南。
        /// </summary>
        internal static readonly int[] ClockSpots = { 0, 1, 6, 2, 5, 3, 7, 4 };
        /// <summary>分散時在安全線一端的四個點（沿線距離、橫向偏移），依坦克、治療、DPS、DPS 的順序。</summary>
        internal static readonly Vector2[] SpreadOffsets =
        {
            new Vector2(19, 0), new Vector2(13.5f, 0), new Vector2(19, 5.5f), new Vector2(19, -5.5f)
        };
        /// <summary>安全線兩端的兩組人：MT 組（MT、H1、D1、D3）與 ST 組（ST、H2、D2、D4）。</summary>
        internal static readonly int[][] Groups = { new[] { 0, 2, 4, 6 }, new[] { 1, 3, 5, 7 } };

        // ── 霧中的分身顯示 ──〔自訂〕
        /// <summary>霧中只看得到這個距離內的分身（相鄰方位的分身距離約 15，自己身後的約 1）。</summary>
        internal const float ImageVisibleRange = 9;
        /// <summary>依距離更新分身顯示的間隔。</summary>
        internal const double VisibilityInterval = 0.25;
    }
}
