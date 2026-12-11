using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「黑暗巨腕＋拖入」的資料與站位（繁中服分支新增）。時間單位為秒，以黑暗巨腕開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class GraspData
    {
        // ── 時間 ──〔記錄檔〕
        /// <summary>巨手出現在場邊並與首領連線（讀條開始前一點點）。</summary>
        internal const double AppearAt = -0.09;
        internal const float CastShown = 4.7f;
        internal const double CastEffectAt = 4.96;
        /// <summary>拖入開始讀條（巨手 4 秒、第二段 4.7 秒）。</summary>
        internal const double DragCastAt = 7.15;
        internal const float DragCastShown = 4.0f;
        internal const float SecondCastShown = 4.7f;
        /// <summary>拖入結算。</summary>
        internal const double DragAt = 11.44;
        /// <summary>拖入第二段結算。</summary>
        internal const double SecondAt = 12.11;
        /// <summary>巨手與首領的連線編號。</summary>
        internal const uint TetherId = 0x66;

        // ── 範圍 ──
        /// <summary>
        /// 場地由北到南分成三排，巨手站在其中一排的東緣或西緣。〔記錄檔〕巨手的 Y 座標只出現過 90、100、110；
        /// 〔遊戲資料〕拖入長 36、寬 10，剛好是一整排。
        /// </summary>
        internal static readonly float[] RowY = { 90, 100, 110 };
        internal const float WestX = 82;
        internal const float EastX = 118;
        internal const float Length = 36;
        internal const float Width = 10;

        /// <summary>巨手的位置：east 為 true 時在東緣。</summary>
        internal static Vector2 HandPosition(int row, bool east) => new Vector2(east ? EastX : WestX, RowY[row]);
        /// <summary>巨手的面向：在東緣時朝西（−π/2），在西緣時朝東（π/2）。〔記錄檔〕</summary>
        internal static float HandHeading(bool east) => (float)(east ? -Math.PI / 2 : Math.PI / 2);

        internal static bool InRow(int row, Vector2 position) => Math.Abs(position.Y - RowY[row]) <= Width / 2;

        /// <summary>
        /// 模擬隊友要站的安全排：沒有巨手的那幾排裡，優先選中間，其次北邊。〔自訂〕
        /// 兩隻巨手時只剩一排安全，沒有選擇。
        /// </summary>
        internal static int SafeRow(int[] dangerRows)
        {
            foreach (var row in new[] { 1, 0, 2 })
                if (!dangerRows.Contains(row))
                    return row;
            throw new ArgumentException("三排都有巨手。", nameof(dangerRows));
        }

        // ── 站位 ──
        /// <summary>
        /// 在安全排裡的站位，相對於那一排的中心（X 為絕對座標、Y 為相對那一排中心的偏移），索引為小隊位置。
        /// 〔記錄檔〕第一次黑暗巨腕時全隊在安全排分成東西兩群、每群兩列兩行，彼此相隔約 5，接著直接在這裡放引導之翼的觸手。
        /// 坦克與治療在外側、DPS 在內側；MT、H1、D1、D3 在西側。
        /// </summary>
        private static readonly Vector2[] RowOffsets =
        {
            new Vector2(86.6f, -2.6f), new Vector2(114.6f, -2.6f),
            new Vector2(86.4f, 2.4f), new Vector2(114.3f, 2.6f),
            new Vector2(91.8f, -2.6f), new Vector2(109.8f, -2.8f),
            new Vector2(91.2f, 2.0f), new Vector2(109.4f, 2.4f)
        };
        internal const float SpotRadius = 0.4f;

        internal static Vector2 RowPosition(int slot, int row) => new Vector2(RowOffsets[slot].X, RowY[row] + RowOffsets[slot].Y);

        /// <summary>
        /// 觸手長出來後的引導位置：留在原本那一列（Y 不變），走到場地中間，讓觸手的直線沿著這一排橫向打。
        /// 〔記錄檔〕兩場的觸手直線都是東西向。X 座標為〔自訂〕。
        /// </summary>
        internal static Vector2 BaitPosition(int slot, Vector2 hand)
        {
            var west = slot % 2 == 0;
            var inner = slot >= 4;
            return new Vector2(west ? (inner ? 98.6f : 97.2f) : (inner ? 101.4f : 102.8f), hand.Y);
        }

        /// <summary>
        /// 觸手直線鎖定後離開這一排時的 Y 座標，索引為小隊位置。〔自訂〕每人錯開，避免擠在同一點。
        /// 安全排在北邊時往南走，在南邊時往北走，在中間時坦克與治療往北、DPS 往南。
        /// </summary>
        internal static float LeaveRowY(int slot, int safeRow)
        {
            switch (safeRow)
            {
                case 0: return 98.5f + slot * 1.8f;
                case 2: return 101.5f - slot * 1.8f;
                default: return slot < 4 ? 92.0f - slot * 1.5f : 108.0f + (slot - 4) * 1.5f;
            }
        }
    }
}
