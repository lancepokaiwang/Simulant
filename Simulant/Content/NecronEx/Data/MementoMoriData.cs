using System;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「死亡警告＋黑暗一擊」的資料與站位規則（繁中服分支新增）。時間單位為秒，以首領開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10，四場共 7 次死亡警告，其中 5 次有分散結算）；
    /// 〔遊戲資料〕繁中服客戶端的技能表；〔使用者〕使用者確認的站法；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class MementoMoriData
    {
        // ── 時間 ──〔記錄檔〕7 次彼此相差不到 0.05 秒
        /// <summary>死亡警告讀條列顯示的秒數。</summary>
        internal const float CastShown = 4.7f;
        /// <summary>辣尾結算：場地中間的直條。之後中間留下持續傷害的區域。</summary>
        internal const double TailAt = 4.96;
        /// <summary>黑暗一擊開始讀條，八個人頭上出現分散標記。</summary>
        internal const double SpreadCastAt = 8.13;
        /// <summary>黑暗一擊讀條列顯示的秒數。</summary>
        internal const float SpreadCastShown = 3.7f;
        /// <summary>五隻觸手開始讀條。</summary>
        internal const double LinesCastAt = 8.22;
        /// <summary>觸手讀條列顯示的秒數。</summary>
        internal const float LinesCastShown = 2.7f;
        /// <summary>五條橫向直線結算。</summary>
        internal const double LinesAt = 11.22;
        /// <summary>八人大圈分散結算。</summary>
        internal const double SpreadAt = 12.11;
        /// <summary>大圈附帶的魔法受傷加重持續秒數。</summary>
        internal const float SpreadVulnerabilityDuration = 1;
        /// <summary>場中的紫色區域出現（場地效果啟動）。〔記錄檔〕7 次都在讀條後 6.08 到 6.09 秒。</summary>
        internal const double ZoneAppearsAt = 6.08;
        /// <summary>場中的紫色區域消失。〔記錄檔〕讀條後 16.04 到 16.06 秒，也就是大圈結算後還會留約 4 秒。</summary>
        internal const double ZoneEndsAt = 16.04;
        /// <summary>紫色區域使用的場地效果槽位，以及啟動、關閉時送出的數值。〔記錄檔〕</summary>
        internal const uint ZoneMapEffectSlot = 0x18;
        internal const ushort ZoneMapEffectOn = 0x2;
        internal const ushort ZoneMapEffectOff = 0x8;
        /// <summary>場中持續傷害狀態的秒數。</summary>
        internal const float DotDuration = 15;
        /// <summary>分散標記的編號。</summary>
        internal const uint SpreadMarker = 0x264;

        // ── 範圍 ──〔遊戲資料〕
        /// <summary>辣尾：從首領位置往南的長方形（AE15／AE16：EffectRange 100、XAxisModifier 12），涵蓋 X 94 到 106。</summary>
        internal const float TailLength = 100;
        internal const float TailWidth = 12;
        /// <summary>觸手直線（AE17：EffectRange 24、XAxisModifier 6）。</summary>
        internal const float LineLength = 24;
        internal const float LineWidth = 6;
        /// <summary>分散大圈的半徑（AE3A：EffectRange 10）。</summary>
        internal const float SpreadRadius = 10;
        /// <summary>場中紫色區域（持續傷害）的東西邊界，與辣尾的範圍相同。</summary>
        internal const float StripMinX = 94;
        internal const float StripMaxX = 106;

        // ── 觸手 ──〔記錄檔〕
        /// <summary>五隻觸手由北到南的 Y 座標，每排相隔 6，剛好是直線的寬度。</summary>
        internal static readonly float[] RowY = { 88, 94, 100, 106, 112 };
        /// <summary>朝東放直線的觸手站在 X 103，朝西的站在 X 97。</summary>
        internal const float EastFacingX = 103;
        internal const float WestFacingX = 97;
        /// <summary>反向的那隻觸手只會在第 2、3、4 排（RowY 的索引 1、2、3）。7 次中出現過 94、100、106 三種。</summary>
        internal static readonly int[] OddRows = { 1, 2, 3 };

        /// <summary>第 row 排的觸手是否朝東放直線。四線側（暗紫色側）的四隻朝四線側，反向的那隻朝另一側。</summary>
        internal static bool FacesEast(bool eastHasFourLines, int oddRow, int row)
            => row == oddRow ? !eastHasFourLines : eastHasFourLines;

        internal static Vector2 HandPosition(bool eastHasFourLines, int oddRow, int row)
            => new Vector2(FacesEast(eastHasFourLines, oddRow, row) ? EastFacingX : WestFacingX, RowY[row]);

        // ── 站位 ──〔使用者〕依記錄檔中那一隊的做法，使用者確認
        // 兩個坦克去四線側，站在唯一安全的那一排；其他六人去另一側：D1、D2 最北，D3、D4 最南，治療在中間避開危險的那一排。
        // 每一對都是一個靠西、一個靠東：MT、H1、D1、D3 站該側偏西的位置，ST、H2、D2、D4 站偏東的位置。
        /// <summary>每一側偏西、偏東兩個站位的 X 座標。〔記錄檔〕玩家實際站在 82.5 到 83.2、92.8 到 93.5、106.4 到 107.0、116.5 到 117.9。</summary>
        internal const float WestSideWestX = 82.5f;
        internal const float WestSideEastX = 93.3f;
        internal const float EastSideWestX = 106.7f;
        internal const float EastSideEastX = 117.5f;
        /// <summary>D1、D2 與 D3、D4 的 Y 座標。〔記錄檔〕約 86.0 到 86.6 與 114.1 到 114.6。</summary>
        internal const float NorthRowY = 86.0f;
        internal const float SouthRowY = 114.2f;
        /// <summary>站位的隨機取點半徑。兩人之間只比大圈半徑多 0.6 到 0.8，所以要很小。〔自訂〕</summary>
        internal const float SpotRadius = 0.2f;

        /// <summary>隊員最後站在哪一側：坦克（位置 0、1）在四線側，其他人在另一側。</summary>
        internal static bool StandsOnEast(int slot, bool eastHasFourLines) => slot < 2 ? eastHasFourLines : !eastHasFourLines;

        private static float SpotX(int slot, bool eastHasFourLines)
        {
            var east = StandsOnEast(slot, eastHasFourLines);
            // 偶數位置（MT、H1、D1、D3）站該側偏西，奇數位置站偏東。
            var westSpot = slot % 2 == 0;
            return east ? (westSpot ? EastSideWestX : EastSideEastX) : (westSpot ? WestSideWestX : WestSideEastX);
        }

        /// <summary>分散時的站位。oddRow 為反向觸手所在的排（RowY 的索引 1、2 或 3）。</summary>
        internal static Vector2 SpreadPosition(int slot, bool eastHasFourLines, int oddRow)
        {
            if (slot < 0 || slot > 7)
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (Array.IndexOf(OddRows, oddRow) < 0)
                throw new ArgumentOutOfRangeException(nameof(oddRow));

            var x = SpotX(slot, eastHasFourLines);
            float y;
            if (slot < 2)
                y = RowY[oddRow];                       // 坦克：四線側唯一安全的那一排
            else if (slot == 4 || slot == 5)
                y = NorthRowY;                          // D1、D2
            else if (slot == 6 || slot == 7)
                y = SouthRowY;                          // D3、D4
            else if (oddRow == 1)
                y = slot == 2 ? 101.5f : 103.0f;        // 危險排在第 2 排：治療在其南方〔記錄檔〕約 100.7 到 103.5
            else if (oddRow == 3)
                y = 98.2f;                              // 危險排在第 4 排：治療在其北方〔記錄檔〕約 98.1 到 98.2
            else
                y = slot == 2 ? 96.6f : 103.6f;         // 危險排在正中間：H1 在北、H2 在南〔記錄檔〕96.7 與 103.7
            return new Vector2(x, y);
        }

        /// <summary>觸手出現前的預備站位：先離開場地中間的直條並到自己要去的那一側；坦克與治療暫時站在正中間那一排。</summary>
        internal static Vector2 StagingPosition(int slot, bool eastHasFourLines)
        {
            var x = SpotX(slot, eastHasFourLines);
            if (slot == 4 || slot == 5)
                return new Vector2(x, NorthRowY);
            if (slot == 6 || slot == 7)
                return new Vector2(x, SouthRowY);
            return new Vector2(x, RowY[2]);
        }

        /// <summary>位置是否在第 row 排觸手的直線範圍內。</summary>
        internal static bool InLine(bool eastHasFourLines, int oddRow, int row, Vector2 position)
        {
            var hand = HandPosition(eastHasFourLines, oddRow, row);
            var along = FacesEast(eastHasFourLines, oddRow, row) ? position.X - hand.X : hand.X - position.X;
            return along >= 0 && along <= LineLength && Math.Abs(position.Y - hand.Y) <= LineWidth / 2;
        }

        /// <summary>位置是否在場中的直條（辣尾與之後的持續傷害區域）裡。</summary>
        internal static bool InStrip(Vector2 position) => position.X >= StripMinX && position.X <= StripMaxX;
    }
}
