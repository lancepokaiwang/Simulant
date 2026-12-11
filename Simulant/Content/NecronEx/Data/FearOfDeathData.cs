using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰「死之恐懼」的資料與分配規則（繁中服分支新增）。時間單位為秒，以首領開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10，四場共 9 次死之恐懼）；〔遊戲資料〕繁中服客戶端的技能表；
    /// 〔使用者〕使用者的決定；〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class FearOfDeathData
    {
        // ── 時間 ──〔記錄檔〕9 次彼此相差不到 0.05 秒
        /// <summary>讀條列顯示的秒數。</summary>
        internal const float CastShown = 4.7f;
        /// <summary>全體傷害。</summary>
        internal const double RaidwideAt = 4.96;
        /// <summary>八個觸手位置開始顯示圓形範圍。</summary>
        internal const double CirclesAppearAt = 5.04;
        /// <summary>圓形範圍的讀條列顯示秒數。</summary>
        internal const float CircleCastShown = 2.7f;
        /// <summary>圓形範圍結算，觸手出現。</summary>
        internal const double CirclesAt = 8.05;
        /// <summary>八隻觸手各自朝最近的人放直線。</summary>
        internal const double LinesAt = 10.82;

        // ── 範圍 ──〔遊戲資料〕
        /// <summary>觸手位置的圓形範圍半徑（技能 AE07：EffectRange 3）。</summary>
        internal const float CircleRadius = 3;
        /// <summary>觸手直線的長度（技能 AE08：EffectRange 24）。</summary>
        internal const float LineLength = 24;
        /// <summary>觸手直線的寬度（技能 AE08：XAxisModifier 6）。</summary>
        internal const float LineWidth = 6;

        // ── 觸手的排法 ──〔記錄檔〕
        /// <summary>
        /// 記錄檔中出現過的三種排法，每種八個位置。前兩種各出現 4 次，第三種只出現 1 次。
        /// 是否還有其他排法、各自的機率，都沒有資料；模擬時從這三種裡等機率選一種。
        /// </summary>
        internal static readonly Vector2[][] Patterns =
        {
            new[]
            {
                new Vector2(88, 95), new Vector2(88, 109), new Vector2(96, 90), new Vector2(96, 104),
                new Vector2(104, 95), new Vector2(104, 109), new Vector2(112, 90), new Vector2(112, 104)
            },
            new[]
            {
                new Vector2(88, 90), new Vector2(88, 104), new Vector2(96, 95), new Vector2(96, 109),
                new Vector2(104, 90), new Vector2(104, 104), new Vector2(112, 95), new Vector2(112, 109)
            },
            new[]
            {
                new Vector2(88, 96), new Vector2(88, 110), new Vector2(94, 89), new Vector2(94, 103),
                new Vector2(106, 96), new Vector2(106, 110), new Vector2(112, 89), new Vector2(112, 103)
            }
        };

        /// <summary>南北中線的 X 座標，用來分左右半場。</summary>
        internal const float MiddleX = 100;

        // ── 站位 ──〔自訂〕方向依記錄檔中實際玩家的站法：外側直排往場外橫移，內側直排的北邊往北、南邊往南
        /// <summary>外側直排的人離自己觸手的距離。記錄檔中約 3.5 到 4.7。</summary>
        internal const float OuterBaitDistance = 4.2f;
        /// <summary>內側直排的人離自己觸手的距離。記錄檔中約 4.0 到 5.3。</summary>
        internal const float InnerBaitDistance = 4.5f;

        /// <summary>
        /// 讀條期間的預備站位，索引為小隊位置（0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4）。
        /// 外側直排的人在觸手的場外側，內側直排的人在北邊或南邊靠外側的角落。
        /// 這樣圓形範圍出現後只要微調幾公尺，走位途中不會穿過任何圓形範圍，也不會走出場地。三種排法都適用（有單元測試）。
        /// 〔自訂〕參考記錄檔中全體傷害當下玩家的位置。
        /// </summary>
        internal static readonly Vector2[] PrePositions =
        {
            new Vector2(84, 92.5f), new Vector2(116, 92.5f),
            new Vector2(84, 106.5f), new Vector2(116, 106.5f),
            // 場地南北只有 30，內側直排的觸手離南北邊緣最近只有 4，正北或正南沒有夠大的安全位置，所以在靠外側的角落待命。
            new Vector2(91, 86.5f), new Vector2(109, 86.5f),
            new Vector2(91, 113.5f), new Vector2(109, 113.5f)
        };
        /// <summary>預備站位的隨機取點半徑。</summary>
        internal const float PrePositionRadius = 0.5f;
        /// <summary>觸手直線附帶的物理受傷加重持續秒數。〔記錄檔〕72 次命中都是 0.96 秒。</summary>
        internal const float LineVulnerabilityDuration = 0.96f;

        /// <summary>
        /// 每隻觸手由哪個隊員引導，回傳值的索引對應 hands 的索引，值為小隊位置（0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4）。
        /// 〔使用者〕依記錄檔中那一隊的做法：每個半場有兩個直排，坦克與治療在外側、DPS 在內側；同一直排裡北邊是坦克或 D1／D2，南邊是治療或 D3／D4。
        /// 左半場是 MT、H1、D1、D3，右半場是 ST、H2、D2、D4。記錄檔那一隊的 D1、D2 是近戰，D3、D4 是遠程。
        /// </summary>
        internal static int[] AssignSlots(Vector2[] hands)
        {
            if (hands == null || hands.Length != 8)
                throw new ArgumentException("觸手必須是八隻。", nameof(hands));

            var slots = new int[8];
            foreach (var left in new[] { true, false })
            {
                var half = Enumerable.Range(0, 8).Where(i => (hands[i].X < MiddleX) == left).ToArray();
                if (half.Length != 4)
                    throw new ArgumentException("每個半場必須有四隻觸手。", nameof(hands));

                // 離中線較遠的兩隻是外側直排。
                var byDistance = half.OrderByDescending(i => Math.Abs(hands[i].X - MiddleX)).ToArray();
                var outer = byDistance.Take(2).OrderBy(i => hands[i].Y).ToArray();
                var inner = byDistance.Skip(2).OrderBy(i => hands[i].Y).ToArray();
                slots[outer[0]] = left ? 0 : 1;
                slots[outer[1]] = left ? 2 : 3;
                slots[inner[0]] = left ? 4 : 5;
                slots[inner[1]] = left ? 6 : 7;
            }
            return slots;
        }

        /// <summary>引導 hands[index] 這隻觸手時的站位。</summary>
        internal static Vector2 BaitPosition(Vector2[] hands, int index)
        {
            var slot = AssignSlots(hands)[index];
            var hand = hands[index];
            var left = hand.X < MiddleX;
            // 坦克與治療（位置 0 到 3）在外側直排，往場外橫移。
            if (slot < 4)
                return hand + new Vector2(left ? -OuterBaitDistance : OuterBaitDistance, 0);
            // D1、D2 在內側直排的北邊，往北；D3、D4 在南邊，往南。
            // 靠近場地邊緣時不能再往北或往南，改成往場外側斜站，仍然和觸手保持同樣的距離。
            // 記錄檔中玩家引導 Y 90 的觸手時也是站在西北或東北（例如觸手 (96, 90)，玩家在 (93.4, 86.5)）。
            var y = slot < 6 ? hand.Y - InnerBaitDistance : hand.Y + InnerBaitDistance;
            y = Math.Max(ArenaData.MinY + ArenaData.EdgeMargin, Math.Min(ArenaData.MaxY - ArenaData.EdgeMargin, y));
            var vertical = Math.Abs(y - hand.Y);
            var sideways = (float)Math.Sqrt(Math.Max(0, InnerBaitDistance * InnerBaitDistance - vertical * vertical));
            return new Vector2(hand.X + (left ? -sideways : sideways), y);
        }
    }
}
