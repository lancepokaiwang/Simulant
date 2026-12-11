using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>小怪階段的一隻小怪。</summary>
    internal struct NeutronAdd
    {
        internal Vector2 Position;
        /// <summary>true 為邀死之手（大觸手，對坦克放死刑直線），false 為招死之手（小觸手，朝一名坦克放可以躲的直線）。</summary>
        internal bool Big;
        /// <summary>出現後多久被打倒（記錄檔那一場的實際時間）。模擬器裡小怪打不死，時間到就消失。</summary>
        internal double DiesAfter;
    }

    /// <summary>一條直線攻擊：起點、方向（0 朝南、π/2 朝東）、長度。寬度固定 6。</summary>
    internal struct NeutronLine
    {
        internal Vector2 Origin;
        internal float Heading;
        internal float Length;
        /// <summary>被瞄準、要留在線上承受的人（大觸手的死刑）；沒有時為 -1。</summary>
        internal int Target;
        /// <summary>結算的時間。</summary>
        internal double At;
    }

    /// <summary>
    /// 極 永恆黑暗殲滅戰「中子環＋小怪階段」的資料與站位（繁中服分支新增）。時間單位為秒，以中子環開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）打完的那一場；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class NeutronData
    {
        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 6.7f;
        internal const double CastEffectAt = 6.97;
        /// <summary>場地恢復（副本控制器指令）。</summary>
        internal const double ArenaRestoresAt = 9.47;
        /// <summary>中子環的全體傷害。</summary>
        internal const double RaidwideAt = 9.56;
        /// <summary>三波小怪出現的時間（同時地上出現小圈，讀條列顯示 2.7 秒，3 秒後結算）。</summary>
        internal static readonly double[] WaveAt = { 19.21, 27.21, 35.25 };
        internal const float CircleCastShown = 2.7f;
        internal const double CircleDelay = 2.99;
        /// <summary>小觸手出現後多久第一次讀條直線，之後每隔多久再讀一次。</summary>
        internal const double SmallFirstCast = 7.2;
        internal const double SmallCastInterval = 10.14;
        /// <summary>大觸手出現後多久對坦克讀條死刑。</summary>
        internal const double BigCast = 11.25;
        internal const float LineCastShown = 2.7f;
        internal const double LineDelay = 2.99;
        /// <summary>下一個機制（永世黑暗）開始讀條的時間，也就是這個階段的長度。</summary>
        internal const double EndsAt = 62.47;

        // ── 計量槽（依輸出扣血時用來判定時限）──
        // 記錄檔：副本控制器指令 0x8000000C、參數 0x57 的數值，中子環讀條後 19.12 秒從 0 開始，每 0.49 秒送一次。
        // 打完的那一場 42.99 秒後停在 8606，另一場 41.47 秒後停在 8303，兩場都是每秒約 200.2。
        /// <summary>計量槽開始累積的時間（以中子環讀條為零點）。</summary>
        internal const double GaugeStartsAt = 19.12;
        internal const double GaugePerSecond = 200.2;
        /// <summary>
        /// 計量槽全滿的數值。推論：攻略寫「計量槽滿 100 前沒有打完全部小怪則團滅」，記錄檔的數值最高只到 8606（沒有滿過），
        /// 這裡假設 100 對應 10000。
        /// </summary>
        internal const double GaugeFull = 10000;
        internal const double GaugeFullAt = GaugeStartsAt + GaugeFull / GaugePerSecond;
        /// <summary>打完的那一場最後停下的計量槽數值。</summary>
        internal const double LoggedGauge = 8606;

        /// <summary>某個時間點（以中子環讀條為零點）計量槽的數值，換算成 0 到 100。</summary>
        internal static double GaugeAt(double time)
            => Math.Max(0, Math.Min(GaugeFull, (time - GaugeStartsAt) * GaugePerSecond)) / (GaugeFull / 100);
        /// <summary>大觸手死刑的點名標記。</summary>
        internal const uint BusterMarker = 0x17D;

        // ── 範圍 ──〔遊戲資料〕
        internal const float CircleRadius = 3;
        internal const float SmallLineLength = 24;
        internal const float BigLineLength = 40;
        internal const float LineWidth = 6;

        // ── 小怪 ──〔記錄檔〕位置與被打倒的時間
        internal static readonly NeutronAdd[][] Waves =
        {
            new[]
            {
                new NeutronAdd { Position = new Vector2(111, 97), DiesAfter = 19.46 },
                new NeutronAdd { Position = new Vector2(97, 106), DiesAfter = 22.81 },
                new NeutronAdd { Position = new Vector2(105, 91), Big = true, DiesAfter = 13.38 }
            },
            new[]
            {
                new NeutronAdd { Position = new Vector2(112, 89), DiesAfter = 23.39 },
                new NeutronAdd { Position = new Vector2(106, 108), DiesAfter = 24.06 },
                new NeutronAdd { Position = new Vector2(88, 99), DiesAfter = 34.29 },
                new NeutronAdd { Position = new Vector2(97, 89), Big = true, DiesAfter = 16.29 }
            },
            new[]
            {
                new NeutronAdd { Position = new Vector2(104, 100), DiesAfter = 23.51 },
                new NeutronAdd { Position = new Vector2(96, 97), DiesAfter = 24.23 },
                // 記錄檔中最後一隻在永世黑暗開始讀條後才倒下；這裡讓它在階段結束前消失。
                new NeutronAdd { Position = new Vector2(89, 108), DiesAfter = 26.6 }
            }
        };

        /// <summary>
        /// 小怪出現時仇恨第一位是誰（小隊位置）。小觸手與大觸手的直線都是打那隻小怪的仇恨第一位，不一定是坦克（使用者說明）；
        /// 因為大觸手的直線帶死刑標記，所以實戰預設由坦克去接大觸手。
        /// 〔記錄檔〕第一隻大觸手打的是 ST、第二隻打的是 MT。小觸手一開始由誰接沒有資料，〔自訂〕由兩位坦克輪流。
        /// 模擬器裡隊友不會搶仇恨；你是坦克時可以用挑釁把小怪拉到自己身上。
        /// </summary>
        internal static int InitialTopEnmity(int wave, int index)
            => Waves[wave][index].Big ? (wave == 0 ? 1 : 0) : (wave + index) % 2;

        /// <summary>小怪出現時的仇恨表（百分比），索引為小隊位置：第一位 100、另一位坦克 60、其他人 20。〔自訂〕</summary>
        internal static int[] InitialEnmity(int wave, int index)
        {
            var top = InitialTopEnmity(wave, index);
            return Enumerable.Range(0, 8).Select(slot => slot == top ? 100 : slot < 2 ? 60 : 20).ToArray();
        }

        // ── 站位 ──
        /// <summary>
        /// 隊友平常站的位置，索引為小隊位置。〔自訂〕靠近場地中心（大十字的圓形場地恢復前也站得住），
        /// 而且離十個小怪出現的位置都在 4 以上，不會被小圈打到。
        /// </summary>
        internal static readonly Vector2[] Anchors =
        {
            new Vector2(100, 99.5f), new Vector2(99, 100.5f), new Vector2(99, 102.5f), new Vector2(100.5f, 103),
            new Vector2(100, 101.5f), new Vector2(98, 101.5f), new Vector2(102, 103.5f), new Vector2(101, 104.5f)
        };
        internal const float AnchorRadius = 0.3f;

        /// <summary>位置是否在一條直線的範圍內；margin 為額外放寬的距離。</summary>
        internal static bool InLine(NeutronLine line, Vector2 position, float margin = 0)
        {
            var direction = new Vector2((float)Math.Sin(line.Heading), (float)Math.Cos(line.Heading));
            var offset = position - line.Origin;
            var along = Vector2.Dot(offset, direction);
            var across = Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
            return along >= -margin && along <= line.Length + margin && across <= LineWidth / 2 + margin;
        }

        /// <summary>躲直線時離線的中心至少這麼遠。〔自訂〕直線半寬 3。</summary>
        internal const float Clearance = 4.2f;
        internal const float SafetyMargin = 0.8f;

        /// <summary>
        /// 原本站在 position 的第 slot 位隊員，面對這些直線時要站的位置：不在任何一條線裡就不動；
        /// 否則往線的兩側橫移，或改站其他位置，找第一個不在任何線裡、也在場地內的點。自己是死刑目標的那條線不躲。
        /// </summary>
        internal static Vector2 Evade(int slot, Vector2 position, IReadOnlyList<NeutronLine> lines)
        {
            var threats = lines.Where(line => line.Target != slot).ToArray();
            bool Safe(Vector2 candidate) => ArenaData.Contains(candidate, 1) && !threats.Any(line => InLine(line, candidate, SafetyMargin));
            if (Safe(position))
                return position;

            var candidates = new List<Vector2>();
            foreach (var line in threats.Where(line => InLine(line, position, SafetyMargin)))
            {
                var direction = new Vector2((float)Math.Sin(line.Heading), (float)Math.Cos(line.Heading));
                var normal = new Vector2(direction.Y, -direction.X);
                var offset = position - line.Origin;
                var foot = line.Origin + direction * Vector2.Dot(offset, direction);
                var side = Vector2.Dot(offset, normal) >= 0 ? 1 : -1;
                candidates.Add(foot + normal * (side * Clearance));
                candidates.Add(foot - normal * (side * Clearance));
                candidates.Add(foot + normal * (side * (Clearance + 3)));
                candidates.Add(foot - normal * (side * (Clearance + 3)));
            }
            candidates.AddRange(Anchors);
            candidates.AddRange(Fallbacks);
            foreach (var candidate in candidates)
                if (Safe(candidate))
                    return candidate;
            return position;
        }

        /// <summary>直線太多時依序嘗試的其他位置。〔自訂〕</summary>
        internal static readonly Vector2[] Fallbacks =
        {
            new Vector2(100, 112), new Vector2(92, 104), new Vector2(108, 104), new Vector2(100, 94), new Vector2(92, 92),
            new Vector2(108, 94), new Vector2(86, 112), new Vector2(114, 112), new Vector2(86, 88), new Vector2(114, 104)
        };
    }
}
