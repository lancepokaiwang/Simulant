using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「青藍環波」的資料與站位（繁中服分支新增）。時間單位為秒，以青藍環波開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    /// <summary>青藍環波期間巨手的一次橫掃（時間以青藍環波讀條為零點）。</summary>
    internal struct RingSweep
    {
        /// <summary>被掃的排（0 北、1 中、2 南）。</summary>
        internal int[] Rows;
        /// <summary>拖入第一段結算。</summary>
        internal double From;
        /// <summary>拖入第二段結算。</summary>
        internal double To;
    }

    internal static class RingData
    {
        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 3.7f;
        internal const double CastEffectAt = 3.97;
        /// <summary>青之魂塊同時出現在各自的位置。</summary>
        internal const double OrbsAppearAt = 4.09;
        /// <summary>各個魂塊依序開始讀條的時間，相隔 5 秒。</summary>
        internal static readonly double[] RingCastAt = { 7.10, 12.06, 17.06, 22.07, 27.07 };
        internal const float RingCastShown = 6.7f;
        /// <summary>讀條開始到月環結算。</summary>
        internal const double RingDelay = 6.97;
        /// <summary>生成魂塊的指令比出現的時間提早多久送出（生成需要一點時間）。〔自訂〕</summary>
        internal const double SpawnLead = 0.3;
        /// <summary>
        /// 月環提示（往內縮的大圈）的動畫狀態：ActorControl 0x3E，第一組（0）、索引 1。〔記錄檔〕每個魂塊讀條前 0.09 秒收到。
        /// </summary>
        internal const uint ShrinkAnimationGroup = 0;
        internal const uint ShrinkAnimationIndex = 1;
        /// <summary>月環結算後魂塊消失。</summary>
        internal const double OrbFadeDelay = 1.1;

        internal static double RingAt(int index) => RingCastAt[index] + RingDelay;

        // ── 範圍 ──
        /// <summary>月環的外徑。〔遊戲資料〕AE38：EffectRange 50。</summary>
        internal const float OuterRadius = 50;
        /// <summary>
        /// 月環內側安全區的半徑。遊戲資料沒有記載。〔推論〕記錄檔中月環結算時，離魂塊 5.4 以內的人都沒有被打到，
        /// 所以安全區半徑不小於 5.4，這裡取 6。實際數值可能更大，這個數值不確定。
        /// </summary>
        internal const float InnerRadius = 6;

        // ── 位置 ──〔記錄檔〕
        /// <summary>五個魂塊的位置：四個角落與場地中心。兩場的位置相同。</summary>
        internal static readonly Vector2 NorthEast = new Vector2(112, 90);
        internal static readonly Vector2 SouthEast = new Vector2(112, 110);
        internal static readonly Vector2 Middle = new Vector2(100, 100);
        internal static readonly Vector2 NorthWest = new Vector2(88, 90);
        internal static readonly Vector2 SouthWest = new Vector2(88, 110);
        internal static readonly Vector2[] Positions = { NorthEast, SouthEast, Middle, NorthWest, SouthWest };

        /// <summary>
        /// 月環的順序。〔記錄檔〕兩場分別是「東北 → 東南 → 中 → 西北 → 西南」與「西南 → 西北 → 中 → 東北 → 東南」。
        /// 〔推論〕先放同一側的兩個，第三個固定是中間，再放另一側的兩個；先放哪一側、每一側先北先南是隨機的。只有兩場記錄，這個規則不確定。
        /// </summary>
        internal static Vector2[] Order(bool eastFirst, bool firstSideNorthFirst, bool secondSideNorthFirst)
        {
            Vector2[] Side(bool east, bool northFirst)
            {
                var north = east ? NorthEast : NorthWest;
                var south = east ? SouthEast : SouthWest;
                return northFirst ? new[] { north, south } : new[] { south, north };
            }

            return Side(eastFirst, firstSideNorthFirst).Concat(new[] { Middle }).Concat(Side(!eastFirst, secondSideNorthFirst)).ToArray();
        }

        // ── 四個月環的版本 ──〔記錄檔〕後半第二次青藍環波，只有打完的那一場有記錄
        /// <summary>四個魂塊的位置：場地中心四周，剛好在三排的分界線上（Y 95 與 105）。</summary>
        internal static readonly Vector2[] FourPositions =
        {
            new Vector2(106, 95), new Vector2(94, 95), new Vector2(94, 105), new Vector2(106, 105)
        };

        /// <summary>
        /// 四個月環的順序。〔記錄檔〕唯一的一次是「東北 → 西北 → 西南 → 東南」。
        /// 〔推論〕從某一個開始繞一圈；起點與方向是否隨機沒有資料，這裡當作隨機。
        /// </summary>
        internal static Vector2[] FourOrder(int start, bool forward)
            => Enumerable.Range(0, 4).Select(index => FourPositions[((start + (forward ? index : -index)) % 4 + 4) % 4]).ToArray();

        /// <summary>
        /// 魂塊在兩排的分界線上時，站在分界線的哪一邊：北邊（-1）或南邊（+1），離分界線 StandOffset。
        /// 這個月環結算前後有巨手要掃其中一排時站另一排；都沒有時站靠場地中心的那一排。
        /// sweptRows 為這段時間內會被掃的排。
        /// </summary>
        internal static Vector2 StandBeside(Vector2 orb, int[] sweptRows)
        {
            var northRow = RowOf(new Vector2(orb.X, orb.Y - 1));
            var southRow = RowOf(new Vector2(orb.X, orb.Y + 1));
            if (northRow == southRow)
                return orb;

            var preferNorth = orb.Y > 100;
            var northSwept = sweptRows.Contains(northRow);
            var southSwept = sweptRows.Contains(southRow);
            var north = northSwept == southSwept ? preferNorth : southSwept;
            return new Vector2(orb.X, orb.Y + (north ? -StandOffset : StandOffset));
        }

        /// <summary>站在分界線旁邊時離分界線的距離：要在月環的安全區（半徑 6）裡，也要明確在某一排裡。〔自訂〕</summary>
        internal const float StandOffset = 2.5f;

        /// <summary>位置在哪一排（0 北、1 中、2 南），和黑暗巨腕的三排相同。</summary>
        internal static int RowOf(Vector2 position) => position.Y < 95 ? 0 : position.Y <= 105 ? 1 : 2;

        // ── 站位 ──
        /// <summary>站在魂塊旁邊的隨機取點半徑。〔記錄檔〕實戰的隊伍都站在離魂塊 2 以內。</summary>
        internal const float StandRadius = 1.3f;

        /// <summary>
        /// 巨手要掃中排、而下一個月環在中排時，先在上一個月環那一側、中排外面等巨手掃完的位置：
        /// 從上一個魂塊往下一個魂塊的連線上，離中排邊界 1.2 的地方。〔自訂〕依〔攻略〕「不要急著躲第 3 個月環」。
        /// </summary>
        internal static Vector2 WaitOutsideMiddleRow(Vector2 from, Vector2 to)
        {
            var targetY = from.Y < to.Y ? 95 - 1.2f : 105 + 1.2f;
            var t = (targetY - from.Y) / (to.Y - from.Y);
            return new Vector2(from.X + (to.X - from.X) * t, targetY);
        }

        internal static bool InRing(Vector2 orb, Vector2 position)
        {
            var distance = Vector2.Distance(orb, position);
            return distance >= InnerRadius && distance <= OuterRadius;
        }
    }
}
