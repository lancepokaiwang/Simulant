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
        /// <summary>大觸手一開始瞄準的坦克（小隊位置：0 為 MT、1 為 ST）。小觸手不使用。</summary>
        internal int BigTarget;
    }

    /// <summary>讀條中的小圈（死之恐懼）。At 與直線用同一個零點（繁中服分支，2026-12-22）。</summary>
    internal sealed class NeutronCircle
    {
        internal Vector2 Center;
        internal double At;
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
        /// <summary>
        /// 〔記錄檔〕首領在中子環讀條後 24.13 秒變成不能選中（第一波小怪出現後 1.3 秒），小怪全部倒下後（62.38 秒）才恢復。
        /// 〔使用者說明〕所有小怪被打倒之前首領都不能選中。
        /// </summary>
        internal const double BossUntargetableAt = 24.13;
        internal const double BossTargetableAt = 62.38;
        /// <summary>
        /// 〔記錄檔，六場〕最後一隻小怪血量歸零的同時首領恢復成可以選中，0.09 秒後開始讀永世黑暗
        /// （死亡行比血量歸零晚 1.96 秒，所以看起來像是首領先恢復、小怪才死）。
        /// 依輸出扣血時，小怪什麼時候打完，這兩件事就跟著什麼時候發生。
        /// </summary>
        internal const double TargetableAfterAddsDown = 0.02;
        internal const double CastAfterAddsDown = 0.11;
        /// <summary>小怪血量歸零後多久從場上移除（記錄檔的死亡行）。</summary>
        internal const double RemovedAfterDown = 1.96;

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

        // ── 小怪 ──
        // 〔使用者說明〕哪一個洞出哪一種手是隨機的；大手每場剛好兩隻，唯一的限制是同一波不會出兩隻；
        //               洞的位置基本上就是那些，同一場出過洞的位置不會再出。
        // 〔記錄檔〕2026-12-10 三場（其中一場只打到第一波）＋ 2026-12-11 五場，共七場完整的小怪階段：
        //   ・每一波的數量固定是 3、4、3，十個洞都不重複。總共只出現過 12 個位置，分成三組，每組四個：
        //       甲：<89,108>、<96,97>、<104,100>、<114,106>
        //       乙：<89,91>、<97,106>、<105,91>、<111,97>
        //       丙：<88,99>、<97,89>、<106,108>、<112,89>
        //   ・第二波七場都是丙的四個洞。第一波與第三波各用甲、乙其中一組的三個洞（四個裡少一個，少哪個每場不同），
        //     兩波一定是不同的組；八場的第一波：甲三次、乙五次。
        //   ・大手：七場都是兩隻、在不同的波：第一＋二波兩場、第二＋三波三場、第一＋三波兩場；出現的洞每場不同。
        // 這裡照上面的規律抽：第一、三波隨機分到甲、乙，各自隨機少一個洞；大手隨機落在三波中的兩波、該波隨機一個洞。
        private static readonly Vector2[] HolesA = { new Vector2(89, 108), new Vector2(96, 97), new Vector2(104, 100), new Vector2(114, 106) };
        private static readonly Vector2[] HolesB = { new Vector2(89, 91), new Vector2(97, 106), new Vector2(105, 91), new Vector2(111, 97) };
        private static readonly Vector2[] HolesC = { new Vector2(112, 89), new Vector2(106, 108), new Vector2(88, 99), new Vector2(97, 89) };

        /// <summary>甲、乙兩組（第一、三波用）與丙組（第二波用）。</summary>
        internal static readonly Vector2[][] HoleGroups = { HolesA, HolesB, HolesC };

        /// <summary>記錄檔中出現過的全部 12 個洞。</summary>
        internal static readonly Vector2[] AllHoles = HolesA.Concat(HolesB).Concat(HolesC).ToArray();
        /// <summary>每場大手的數量。</summary>
        internal const int BigHands = 2;

        /// <summary>
        /// 抽出這一輪的小怪配置。被打倒的時間沿用記錄檔那一場同一波的時間：大手用最短的那個（記錄檔中大手都是該波最早倒下的），
        /// 小手依序用其餘的（這些時間只在不依輸出扣血、以及隊友自動扣血的速度上用到）。
        /// 大手瞄準的坦克：這一場的第一隻打 ST、第二隻打 MT（同記錄檔）。
        /// </summary>
        internal static NeutronAdd[][] Layout(Random random)
        {
            var skipA = random.Next(HolesA.Length);
            var skipB = random.Next(HolesB.Length);
            var groupA = HolesA.Where((hole, index) => index != skipA).ToArray();
            var groupB = HolesB.Where((hole, index) => index != skipB).ToArray();
            var holes = random.Next(2) == 0 ? new[] { groupA, HolesC, groupB } : new[] { groupB, HolesC, groupA };
            var noBigWave = random.Next(holes.Length);
            var bigOrder = 0;

            var layout = new NeutronAdd[holes.Length][];
            for (var wave = 0; wave < holes.Length; wave++)
            {
                var big = wave == noBigWave ? -1 : random.Next(holes[wave].Length);
                var times = new Queue<double>(Waves[wave].Select(add => add.DiesAfter).OrderBy(time => time));
                var bigTime = big >= 0 ? times.Dequeue() : 0;
                var target = big >= 0 ? (bigOrder++ == 0 ? 1 : 0) : 0;
                layout[wave] = holes[wave].Select((position, index) => new NeutronAdd
                {
                    Position = position,
                    Big = index == big,
                    BigTarget = target,
                    DiesAfter = index == big ? bigTime : times.Dequeue()
                }).ToArray();
            }
            return layout;
        }

        /// <summary>
        /// 〔記錄檔〕2026-12-10 打完的那一場的位置與被打倒的時間（出現後幾秒血量歸零）。
        /// 記錄檔的「死亡」那一行比血量歸零晚 1.96 秒（六場都是：首領在最後一隻的死亡行之前 1.96 秒恢復成可以選中），這裡已經扣掉。
        /// </summary>
        internal static readonly NeutronAdd[][] Waves =
        {
            new[]
            {
                new NeutronAdd { Position = new Vector2(111, 97), DiesAfter = 17.50 },
                new NeutronAdd { Position = new Vector2(97, 106), DiesAfter = 20.85 },
                new NeutronAdd { Position = new Vector2(105, 91), Big = true, BigTarget = 1, DiesAfter = 11.42 }
            },
            new[]
            {
                new NeutronAdd { Position = new Vector2(112, 89), DiesAfter = 21.43 },
                new NeutronAdd { Position = new Vector2(106, 108), DiesAfter = 22.10 },
                new NeutronAdd { Position = new Vector2(88, 99), DiesAfter = 32.33 },
                new NeutronAdd { Position = new Vector2(97, 89), Big = true, DiesAfter = 14.33 }
            },
            new[]
            {
                new NeutronAdd { Position = new Vector2(104, 100), DiesAfter = 21.55 },
                new NeutronAdd { Position = new Vector2(96, 97), DiesAfter = 22.27 },
                // 最後一隻血量歸零的同時首領恢復成可以選中（62.38 秒）。
                new NeutronAdd { Position = new Vector2(89, 108), DiesAfter = 27.13 }
            }
        };

        /// <summary>
        /// 小怪出現時仇恨第一位是誰（小隊位置）。小觸手與大觸手的直線都是打那隻小怪的仇恨第一位，不一定是坦克（使用者說明）；
        /// 因為大觸手的直線帶死刑標記，所以實戰預設由坦克去接大觸手。
        /// 〔記錄檔〕第一隻大觸手打的是 ST、第二隻打的是 MT。
        /// 小觸手：這裡只是出現時的初始值（兩位坦克輪流）；實際每次讀條前會重新抽一個人（見 NeutronPhase.CastLine）。
        /// 〔記錄檔〕兩場裡能從方向辨認出目標的 20 次小觸手直線：坦克 7 次（MT 1、ST 6）、治療 5 次、DPS 8 次，同一隻連續兩次多半瞄準不同的人。
        /// 原本固定由兩位坦克輪流，使用者實測當坦克時一直被瞄準（2026-12-10），與記錄檔不符。
        /// 你是坦克時可以用挑釁把小怪拉到自己身上，之後那隻就一直瞄準你。
        /// </summary>
        internal static int InitialTopEnmity(int wave, int index) => InitialTopEnmity(wave, index, Waves[wave][index]);

        internal static int InitialTopEnmity(int wave, int index, NeutronAdd add) => add.Big ? add.BigTarget : (wave + index) % 2;

        /// <summary>小怪出現時的仇恨表（百分比），索引為小隊位置：第一位 100、另一位坦克 60、其他人 20。〔自訂〕</summary>
        internal static int[] InitialEnmity(int wave, int index) => InitialEnmity(wave, index, Waves[wave][index]);

        internal static int[] InitialEnmity(int wave, int index, NeutronAdd add)
        {
            var top = InitialTopEnmity(wave, index, add);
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

        // ── 考慮時間的躲法（2026-12-10：使用者實測時隊友被打到，改用這個）──
        // 原本的 Evade 把所有讀條中的直線一視同仁、每次都從固定站位重新找安全點：新的直線一出現，隊友就離開原本安全的位置，
        // 穿過另一條快要結算的直線而被打到。這裡改成依每條線結算的時間推算自己屆時會在哪裡，必要時先等舊的線結算再走。
        /// <summary>推算隊友走路速度的下限與上限（每秒），以及開始移動前的延遲。〔自訂〕模擬日誌中隊友的速度約每秒 4.5 到 6。</summary>
        internal const float DodgeSlowSpeed = 4.0f;
        internal const float DodgeFastSpeed = 6.3f;
        internal const double DodgeStartDelay = 0.4;
        /// <summary>走在路上時離線的範圍至少這麼遠。</summary>
        internal const float PathMargin = 0.4f;

        private static readonly Vector2[] DodgeRing = Enumerable.Range(0, 64).Select(i =>
        {
            var radius = 2.5f * (i / 16 + 1);
            var angle = (i % 16) * Math.PI / 8;
            return new Vector2((float)(radius * Math.Sin(angle)), (float)(radius * Math.Cos(angle)));
        }).ToArray();

        /// <summary>一個會在 At 結算的範圍，直線或小圈（繁中服分支，2026-12-22：原本只考慮直線，隊友會躲進小圈裡）。</summary>
        private struct Threat
        {
            internal NeutronLine Line;
            internal NeutronCircle Circle;
            internal double At;

            internal bool Contains(Vector2 position, float margin)
                => Circle != null ? Vector2.Distance(position, Circle.Center) <= CircleRadius + margin : InLine(Line, position, margin);
        }

        /// <summary>
        /// 目前在 current 的人，先等 wait 秒再走向 to，會被幾個範圍打到。每個範圍結算時他可能在的位置依速度的上下限取一段，整段都要在範圍外。
        /// </summary>
        private static int ThreatsHit(Vector2 current, Vector2 to, double wait, IReadOnlyList<Threat> threats, double now)
        {
            var distance = Vector2.Distance(current, to);
            var hit = 0;
            foreach (var threat in threats)
            {
                var time = threat.At - now;
                if (time <= wait + 0.05)
                {
                    if (threat.Contains(current, PathMargin))
                        hit++;
                    continue;
                }

                time -= wait;
                var low = Math.Min(distance, Math.Max(0, DodgeSlowSpeed * (time - DodgeStartDelay)));
                var high = Math.Min(distance, DodgeFastSpeed * time);
                var inside = false;
                for (var step = 0; step <= 5 && !inside; step++)
                {
                    var travelled = (float)(low + (high - low) * step / 5);
                    var arrived = travelled >= distance - 0.01f;
                    var position = distance < 0.01f ? current : current + (to - current) / distance * travelled;
                    inside = threat.Contains(position, arrived ? SafetyMargin : PathMargin);
                }
                if (inside)
                    hit++;
            }
            return hit;
        }

        /// <summary>
        /// 第 slot 位隊員現在要往哪裡走。current 為目前的位置，held 為上一次決定的目的地，now 與各條線、各個小圈的結算時間用同一個零點。
        /// 沒有直線與小圈時回固定站位；原本的目的地或固定站位走得到又不會被打就維持；否則在附近找最近、不會被任何直線或小圈打到的點，
        /// 找不到立刻能走的就留在原地等最早的範圍結算（傳回目前的位置）。自己是死刑目標的那條線不躲。
        /// </summary>
        internal static Vector2 Dodge(int slot, Vector2 current, Vector2? held, IReadOnlyList<NeutronLine> lines, double now,
            IReadOnlyList<NeutronCircle> circles = null)
        {
            var anchor = Anchors[slot];
            var threats = lines.Where(line => line.Target != slot).Select(line => new Threat { Line = line, At = line.At })
                .Concat((circles ?? Array.Empty<NeutronCircle>()).Select(circle => new Threat { Circle = circle, At = circle.At })).ToArray();
            if (threats.Length == 0)
                return anchor;
            if (held.HasValue && ArenaData.Contains(held.Value, 1) && ThreatsHit(current, held.Value, 0, threats, now) == 0)
                return held.Value;
            if (ThreatsHit(current, anchor, 0, threats, now) == 0)
                return anchor;

            var waits = new List<double> { 0 };
            waits.AddRange(threats.Select(threat => threat.At - now + 0.15).Where(wait => wait > 0.15 && wait < 2.15).OrderBy(wait => wait));
            var candidates = new List<Vector2> { current };
            candidates.AddRange(DodgeRing.Select(offset => current + offset));
            candidates.AddRange(Anchors);
            candidates.AddRange(Fallbacks);

            var found = false;
            var best = current;
            var bestHit = int.MaxValue;
            var bestWait = double.MaxValue;
            var bestDistance = float.MaxValue;
            foreach (var candidate in candidates)
            {
                if (!ArenaData.Contains(candidate, 1))
                    continue;
                var distance = Vector2.Distance(current, candidate);
                foreach (var wait in waits)
                {
                    var hit = ThreatsHit(current, candidate, wait, threats, now);
                    if (found && (hit > bestHit || hit == bestHit && (wait > bestWait || wait == bestWait && distance >= bestDistance)))
                        continue;
                    found = true;
                    best = candidate;
                    bestHit = hit;
                    bestWait = wait;
                    bestDistance = distance;
                }
            }
            return found && bestWait <= 0 ? best : current;
        }

        /// <summary>直線太多時依序嘗試的其他位置。〔自訂〕</summary>
        internal static readonly Vector2[] Fallbacks =
        {
            new Vector2(100, 112), new Vector2(92, 104), new Vector2(108, 104), new Vector2(100, 94), new Vector2(92, 92),
            new Vector2(108, 94), new Vector2(86, 112), new Vector2(114, 112), new Vector2(86, 88), new Vector2(114, 104)
        };
    }
}
