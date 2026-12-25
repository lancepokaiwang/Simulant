// 繁中服分支新增（2026-12-20）：絕 亞歷山大殲滅戰首領傷害的離線存活估計（純邏輯，不依賴遊戲記憶體；只給單元測試 TeaIncomingSurvivalTests 用，外掛本身不呼叫）。
// 繁中服分支（2026-12-20，最終審查修正）：從 Simulant/Content/U5a/Data 搬到測試專案（原本會一起編進 ACT 載入的外掛 DLL），內容不變。
// 示範模式之外也模擬練習者照做、不補血、掛機（TeaPracticePlay），責任帳（TeaIncomingDuty）照執行時的規則算（見 TeaIncomingDutySurvivalTests）。
// 設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md〈驗證〉、實作計畫 docs/superpowers/plans/2026-12-19-tea-incoming-p2-p4.md 的 Task 6：
// 示範模式（假隊友與替身照紀錄放減傷、護盾、治療）、機制全部處理正確時，五組配置在 P1A、P1B、P2、P3、P4 與全程都不會被首領傷害打死。
//
// 結算照執行時 TeaPreset.Incoming.cs，共用同一套純邏輯：
// - 一招（IncomingHitCore）：TeaIncomingChoice.TryGetAbility 查比例、ShareCount 分攤、IncomingAbility.TankRatio、IncomingMath.Mitigate 減傷相乘、
//   首領方的減傷照段落的規則讀主要首領（−1）、第二個首領（−2）或出招者自己（TeaSurvivalBoss）、ShieldLedger 定量吸收、用完的護盾移除、
//   傷害大於等於目前血量時有保命狀態扣到剩 1、否則陣亡（ResolveIncoming）。
// - 計畫（ScheduleIncomingPlan、PlayIncomingStatus、PlayIncomingHeal）：示範模式全部照放；施放者或目標陣亡時不放；護盾寫入帳本
//   （紀錄裡這一次的實際大小，沒有時用 ShieldSize）；同一個減傷被別人施放時蓋掉前一位的（ApplyIncomingOverwrites）；只放圖示的狀態不影響傷害，不放；
//   零點時已生效的狀態：單獨練習照放，接續上一段時只補上一段沒放到的（TeaIncomingChoice.ReplayCarried、CarriedOnlyIfMissing、PlaceCarried）。
// - 綁定在首領出招上的項目（AddAnchored、RunAnchoredBefore、ScheduleAnchoredAfter，用 IncomingHitCounter 數出招，普攻不算）。
// - 假補師補坦克（IncomingTopUp：每 1.25 秒 H1、H2 輪流補血量比例最低的坦克）；非最終審判的持續傷害（每 3 秒一跳、全隊共用一個時鐘，
//   只看無敵與保命、護盾吸收，NisiDotDamage）；光子砲把血量變成 1（不經過護盾）。
// - 出招前的血量（P2～P4，ApplyHpCheckpoints、TeaIncomingData.HpCheckpoints）：一招結算前，被打到的人比紀錄那一場同一招的血量少時，
//   同一組的假補師補到那個比例。沒有這一步時，隨機的分配和紀錄那一場不同，紀錄的治療補到別人身上，P3 淨化射線在配置 B、C、D 的部分號碼下打死人
//   （這個測試找到的，2026-12-20）。
// 同一刻的先後：時間軸的節點（招式、模擬自己開的無敵）在預設開始時就排進排程器，比段落開始時才排的計畫早，所以同一刻先結算招式再放計畫；
// P2 的正義飛踢例外（TeaP2.Opening 用 ScheduleAtOrNow 排在同一刻的計畫之後，TeaSurvivalHit.AfterPlan）。
//
// 時間軸照各階段預設的節點與 TeaP1Data～TeaP4Data 的常數（下面各段的註解寫明出處）；只有處理正確時會扣首領傷害的招式才放進來
// （失誤的處罰、只有失誤才會打到的招式不放）。隨機的分配（P1 的號碼、P2 的計畫、P3 的判決與號碼、P4 的分工）用各階段資料的同一套抽法，
// 假補師補坦克的相位與先後也隨機（全程或倒數開始的時間不同時相位不同）；每個種子跑一次，LowestHpFraction 取全部種子裡最差的。
// 和實際模擬的差別：位置相關的命中照預定的打法（例如 P1 污染蒸氣照外掛日誌打到的三人、P2 踩地雷的時間〔推論〕），首領普攻不檢查距離，
// 練習者本人的自然回復與外掛自己的治療不算（比實際嚴格）。
//
// 繁中服分支（2026-12-20，保底與責任；使用者決定）：練習某一格（非示範）時的責任帳（TeaIncomingDuty）照執行時一起跑（TeaPracticePlay）：
// 練習者那一格的計畫不自動放，改成「照計畫」的帳（減傷、護盾登記、治療與補坦克記成欠量、出招前的血量照計畫照補）；練習者照做（Plays）時
// 由「練習者」在同一刻放同樣的東西（不經過 Mark，下一次 Sync 時算成練習者補的）；致命的一下照 Settle 判定陣亡（練習者的責任）或保底。
// 練習者的位置與機制照預定的打法（只看治療、減傷的責任）。時間軸上模擬自己放的狀態（無敵、坦克三級極限技）來源是練習者時由練習者放（Afk 不放）。
using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U5a.Data
{
    /// <summary>一下首領傷害讀哪一邊的首領方減傷（雪仇、牽制、昏亂、武裝解除），規則同執行時 IncomingHitCore。</summary>
    internal enum TeaSurvivalBoss
    {
        /// <summary>主要首領身上的（計畫的 Target −1）：主要首領出招、看不見的輔助角色（P2 不給 source）、P3 的任何敵人（AnyEnemySharesPlan）。</summary>
        Main,
        /// <summary>和主要首領共用計畫的第二個首領出招（P1A 的活水之手）：主要首領與第二個首領身上的聯集。</summary>
        SecondShared,
        /// <summary>第二個首領自己的（Target −2）：P2 的巡航驅逐者（SecondBossSharesPlan 為 false）。</summary>
        Second,
        /// <summary>出招者自己身上的（計畫不會放，等於沒有）：P1 的龍捲、人偶，P4 的分身。</summary>
        Own,
    }

    /// <summary>時間軸上的一下首領傷害（段落的時間）。</summary>
    internal sealed class TeaSurvivalHit
    {
        internal TeaSurvivalHit(double at, uint ability, int[] slots, TeaSurvivalBoss boss = TeaSurvivalBoss.Main, bool shared = false, double scale = 1,
            string label = null)
        {
            At = at;
            Ability = ability;
            Slots = slots ?? throw new ArgumentNullException(nameof(slots));
            Boss = boss;
            Shared = shared;
            Scale = scale;
            Label = label;
        }

        internal readonly double At;
        internal readonly uint Ability;
        /// <summary>被打到的位置（處理正確時該吃這一下的人）。</summary>
        internal readonly int[] Slots;
        internal readonly TeaSurvivalBoss Boss;
        /// <summary>分攤（招式在 SharedAbilities 裡時不標也會分，同 TeaIncomingChoice.ShareCount）。</summary>
        internal readonly bool Shared;
        /// <summary>這一下是資料的量的幾倍（正義衝擊狂潮第 n 下、時空潛行的超級跳躍），一般是 1。</summary>
        internal readonly double Scale;
        /// <summary>日誌用的名稱；null 時用 TeaIncomingData.Names。</summary>
        internal readonly string Label;
        /// <summary>光子砲：把血量變成 1（不經過護盾、不致死、不是招式表的傷害），同 TeaPreset.SetHpToOne。</summary>
        internal bool HpToOne;
        /// <summary>神聖火焰：目標身上有無敵或保命狀態時才扣（TeaP3.HolyFlame；沒有時模擬照機制判死，處理正確時不會發生）。</summary>
        internal bool OnlyWhenProtected;
        /// <summary>神聖審判：當作每個人身上都有坦克三級極限技的減傷（TeaP3.FinalJudgment 的 assumedStatus）。</summary>
        internal bool AssumeTankLimitBreak;
        /// <summary>排在同一刻的計畫之後（P2 的正義飛踢，見檔頭）。</summary>
        internal bool AfterPlan;
        /// <summary>Slots 是模擬預定的分攤成員（P2 水分攤，IncomingAfterJudged 的 planned）：照計畫分幾份照這一組（繁中服分支 2026-12-20，保底與責任）。</summary>
        internal bool PlannedGroup;
    }

    /// <summary>
    /// 模擬自己放的狀態（不是計畫裡的）：模擬坦克的無敵、坦克三級極限技。Status 是 <see cref="JobInvulnerability"/> 或 <see cref="JobTankLimitBreak"/> 時
    /// 照施放者（Source）在這一組配置的職業換成實際的狀態（SimEntityManager.GetInvulnerability、TeaP3 的 TankLimitBreakStatuses）。
    /// </summary>
    internal struct TeaSurvivalStatus
    {
        internal TeaSurvivalStatus(double at, int target, ushort status, float seconds, int source)
        {
            At = at;
            Target = target;
            Status = status;
            Seconds = seconds;
            Source = source;
        }

        /// <summary>施放者這個職業的無敵（騎士 82、戰士 409、暗騎 810、絕槍 1836）。</summary>
        internal const ushort JobInvulnerability = 0xFFFF;
        /// <summary>施放者這個職業的坦克三級極限技（騎士 196、戰士 863、暗騎 864、絕槍 1931）。</summary>
        internal const ushort JobTankLimitBreak = 0xFFFE;

        internal double At;
        internal int Target;
        internal ushort Status;
        internal float Seconds;
        internal int Source;
    }

    /// <summary>P2 一份非判決：拿到的時間與到期時間（段落的時間）；持續傷害照這些區間判斷身上有沒有（TeaIncomingChoice.DotHeld 的依據是狀態）。</summary>
    internal struct TeaSurvivalNisi
    {
        internal TeaSurvivalNisi(int slot, double from, double until)
        {
            Slot = slot;
            From = from;
            Until = until;
        }

        internal int Slot;
        internal double From;
        internal double Until;
    }

    /// <summary>一段的時間軸：處理正確時的首領傷害、模擬自己放的狀態、非判決，與這一段的長度。</summary>
    internal sealed class TeaSurvivalScript
    {
        internal TeaSurvivalScript(TeaIncomingSegment segment, double end)
        {
            Segment = segment;
            End = end;
        }

        internal readonly TeaIncomingSegment Segment;
        /// <summary>這一段的長度（段落的時間；全程時下一段在這一刻開始）。</summary>
        internal readonly double End;
        internal readonly List<TeaSurvivalHit> Hits = new List<TeaSurvivalHit>();
        internal readonly List<TeaSurvivalStatus> Statuses = new List<TeaSurvivalStatus>();
        internal readonly List<TeaSurvivalNisi> Nisi = new List<TeaSurvivalNisi>();
        /// <summary>非判決全部清除的時間（P2 的 StatusesCleared）；沒有非判決的段落是正無限大。</summary>
        internal double NisiCleared = double.PositiveInfinity;
        /// <summary>第二個首領在場的期間（計畫裡 Target −2 的狀態只在這段期間放得上去）；沒有第二個首領時都是 NaN。</summary>
        internal double SecondBossFrom = double.NaN, SecondBossUntil = double.NaN;
    }

    /// <summary>一次陣亡：位置、段落的時間、招式、扣血前的血量與這一下的傷害（都是血量上限的倍數）。</summary>
    internal struct TeaSurvivalDeath
    {
        internal TeaSurvivalDeath(int slot, double at, string label, TeaIncomingSegment segment, double hpBefore, double damage, bool fault = false,
            double idealAfter = double.NaN)
        {
            Slot = slot;
            At = at;
            Label = label;
            Segment = segment;
            HpBefore = hpBefore;
            Damage = damage;
            Fault = fault;
            IdealAfter = idealAfter;
        }

        internal int Slot;
        internal double At;
        internal string Label;
        internal TeaIncomingSegment Segment;
        internal double HpBefore;
        internal double Damage;
        /// <summary>練習某一格（非示範）時，模擬隊員被打死而且照計畫會活（TeaIncomingDuty.Settle 判定陣亡，練習者的責任）。</summary>
        internal bool Fault;
        /// <summary>照計畫時這一下後的血量（血量上限的倍數；示範模式 NaN）。</summary>
        internal double IdealAfter;
    }

    /// <summary>練習某一格（非示範）時練習者怎麼做（繁中服分支 2026-12-20，保底與責任）。</summary>
    internal enum TeaPracticePlay
    {
        /// <summary>照紀錄做好自己那一格：減傷、護盾、治療、補坦克、出招前的血量都由練習者在同一刻放。</summary>
        Plays,
        /// <summary>減傷、護盾照放，完全不補血（治療、補坦克、出招前的血量都沒做）。</summary>
        NoHeals,
        /// <summary>什麼都不放（減傷、護盾、治療都沒有；機制的位置照預定）。</summary>
        Afk,
    }

    /// <summary>一次估計的結果：每個位置被打之後的最低血量比例（陣亡是 0）與那一下的時間、名稱、段落，以及陣亡的清單。</summary>
    internal sealed class TeaSurvivalResult
    {
        internal readonly double[] Lowest = Enumerable.Repeat(1.0, 8).ToArray();
        internal readonly double[] LowestAt = new double[8];
        internal readonly string[] LowestLabel = new string[8];
        internal readonly TeaIncomingSegment[] LowestSegment = new TeaIncomingSegment[8];
        internal readonly List<TeaSurvivalDeath> Deaths = new List<TeaSurvivalDeath>();
        /// <summary>練習某一格時保底的次數（TeaIncomingDuty.Settle 判定保底：照計畫也會死，留 1 點血）。</summary>
        internal readonly List<TeaSurvivalDeath> Floors = new List<TeaSurvivalDeath>();
        /// <summary>練習某一格時，每一下結算前模擬隊員的欠量（血量上限的倍數）的最大值與最小值（照做時應該接近 0）。</summary>
        internal readonly double[] MaxGap = new double[8];
        internal readonly double[] MinGap = new double[8];
        internal readonly string[] MaxGapLabel = new string[8];
        internal readonly string[] MinGapLabel = new string[8];
        /// <summary>練習某一格時，模擬隊員每一下「實際傷害 − 照計畫的傷害」（血量上限的倍數）的最大值與最小值（照做時應該是 0）。</summary>
        internal readonly double[] MaxDamageDiff = new double[8];
        internal readonly double[] MinDamageDiff = new double[8];
        internal readonly string[] MaxDamageDiffLabel = new string[8];
        internal readonly string[] MinDamageDiffLabel = new string[8];
    }

    internal static class TeaIncomingSurvival
    {
        /// <summary>每一段（與全程）跑幾個種子。〔自訂〕</summary>
        internal const int Seeds = 64;

        internal static readonly TeaIncomingSegment[] Segments =
        {
            TeaIncomingSegment.P1A, TeaIncomingSegment.P1B, TeaIncomingSegment.P2, TeaIncomingSegment.P3, TeaIncomingSegment.P4,
        };

        private static readonly int[] Everyone = { 0, 1, 2, 3, 4, 5, 6, 7 };

        /// <summary>
        /// 這一段的長度：P1A 到限制器減檔第一個點名（P1B 在這一刻開始），P1B、P2、P3 到下一階段的零點（全程的排程 TeaSchedule），
        /// P4 到時間牢獄結算（TeaP4Data.PrisonHitAt，之後是全滅或結束）。
        /// </summary>
        internal static double SegmentEnd(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return TeaP1Data.LimitCutAt;
                case TeaIncomingSegment.P1B:
                    return TeaSchedule.P2 - TeaSchedule.P1 - TeaP1Data.LimitCutAt;
                case TeaIncomingSegment.P2:
                    return TeaSchedule.P3 - TeaSchedule.P2;
                case TeaIncomingSegment.P3:
                    return TeaSchedule.P4 - TeaSchedule.P3;
                case TeaIncomingSegment.P4:
                    return TeaP4Data.PrisonHitAt;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>全程裡這一段的零點（從開怪起算的秒數）。</summary>
        internal static double FullRunZero(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return 0;
                case TeaIncomingSegment.P1B:
                    return TeaP1Data.LimitCutAt;
                case TeaIncomingSegment.P2:
                    return TeaSchedule.P2 - TeaSchedule.P1;
                case TeaIncomingSegment.P3:
                    return TeaSchedule.P3 - TeaSchedule.P1;
                case TeaIncomingSegment.P4:
                    return TeaSchedule.P4 - TeaSchedule.P1;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>
        /// 單獨練習這一段（從頭開始、滿血）時 slot 被打之後的最低血量比例，取 <see cref="Seeds"/> 個種子裡最差的；陣亡是 0。
        /// 光子砲把血量變成 1 不算（不是傷害，模擬照紀錄由假隊友補回來），之後的傷害照算。
        /// </summary>
        internal static double LowestHpFraction(TeaLineup lineup, TeaIncomingSegment segment, int slot)
        {
            if (slot < 0 || slot >= 8)
                throw new ArgumentOutOfRangeException(nameof(slot));
            var lowest = 1.0;
            for (var seed = 0; seed < Seeds; seed++)
                lowest = Math.Min(lowest, SimulateSegment(lineup, segment, seed).Lowest[slot]);
            return lowest;
        }

        /// <summary>單獨練習這一段（從頭開始、滿血、零點時已生效的狀態照放）一次。</summary>
        internal static TeaSurvivalResult SimulateSegment(TeaLineup lineup, TeaIncomingSegment segment, int seed)
        {
            var random = new Random(seed);
            return Simulate(lineup, Script(segment, random), seed, true);
        }

        /// <summary>
        /// 練習 practice 那一格（非示範，0～7）單獨練習這一段一次，練習者照 play 做（繁中服分支 2026-12-20，保底與責任）。
        /// 種子相同時隨機的分配與假補師的相位和 SimulateSegment 相同。
        /// </summary>
        internal static TeaSurvivalResult SimulatePractice(TeaLineup lineup, TeaIncomingSegment segment, int seed, int practice, TeaPracticePlay play)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            if (practice < 0 || practice >= 8)
                throw new ArgumentOutOfRangeException(nameof(practice));
            var random = new Random(seed);
            var script = Script(segment, random);
            var engine = new Engine(lineup, practice, play);
            var phase = new Random(unchecked(seed * 7919 + 17));
            engine.StartTopUp(phase.NextDouble() * IncomingTopUp.Interval / 2, phase.Next(IncomingTopUp.HealerSlots.Length));
            engine.Begin(script, 0, false, true);
            engine.RunUntil(script.End);
            return engine.Result;
        }

        /// <summary>
        /// 照 script 跑一段（單獨練習）。includePlan 為 false 時不放配置的計畫（只有時間軸的招式與模擬自己放的狀態，測試結算規則用）。
        /// 假補師的相位照 seed 抽（單獨練習時首領傷害在設定節點或開場倒數開始，相位不固定）。
        /// </summary>
        internal static TeaSurvivalResult Simulate(TeaLineup lineup, TeaSurvivalScript script, int seed, bool includePlan)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            if (script == null)
                throw new ArgumentNullException(nameof(script));
            var engine = new Engine(lineup, -1, TeaPracticePlay.Plays);
            var phase = new Random(unchecked(seed * 7919 + 17));
            engine.StartTopUp(phase.NextDouble() * IncomingTopUp.Interval / 2, phase.Next(IncomingTopUp.HealerSlots.Length));
            engine.Begin(script, 0, false, includePlan);
            engine.RunUntil(script.End);
            return engine.Result;
        }

        /// <summary>
        /// 全程（TeaFullRun）一次：P1A → P1B → P2 → P3 → P4 一路接下去，血量、狀態、護盾帳本、假補師跨段延續；
        /// 換段時上一段還沒放的計畫不放（token），零點時已生效的狀態只補上一段沒放到的。
        /// </summary>
        internal static TeaSurvivalResult SimulateFullRun(TeaLineup lineup, int seed) => SimulateFullRun(lineup, seed, -1, TeaPracticePlay.Plays);

        /// <summary>全程一次；practice ≥ 0 時練習那一格（非示範），練習者照 play 做（繁中服分支 2026-12-20，保底與責任）。</summary>
        internal static TeaSurvivalResult SimulateFullRun(TeaLineup lineup, int seed, int practice, TeaPracticePlay play)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            var random = new Random(seed);
            var engine = new Engine(lineup, practice, play);
            var phase = new Random(unchecked(seed * 7919 + 17));
            engine.StartTopUp(phase.NextDouble() * IncomingTopUp.Interval / 2, phase.Next(IncomingTopUp.HealerSlots.Length));
            for (var i = 0; i < Segments.Length; i++)
            {
                var segment = Segments[i];
                var script = Script(segment, random);
                var zero = FullRunZero(segment);
                engine.Begin(script, zero, i > 0, true);
                engine.RunUntil(i + 1 < Segments.Length ? FullRunZero(Segments[i + 1]) : zero + script.End);
            }
            return engine.Result;
        }

        /// <summary>這一段處理正確時的時間軸；random 抽這一輪的隨機分配（同各階段預設的抽法）。</summary>
        internal static TeaSurvivalScript Script(TeaIncomingSegment segment, Random random)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return P1AScript();
                case TeaIncomingSegment.P1B:
                    return P1BScript(random);
                case TeaIncomingSegment.P2:
                    return P2Script(random);
                case TeaIncomingSegment.P3:
                    return P3Script(random);
                case TeaIncomingSegment.P4:
                    return P4Script(random);
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        // ── P1A（開怪 → 限制器減檔；TeaP1 的時間軸，主要首領有生命活水、第二個首領活水之手）──

        private static TeaSurvivalScript P1AScript()
        {
            var script = new TeaSurvivalScript(TeaIncomingSegment.P1A, SegmentEnd(TeaIncomingSegment.P1A))
            {
                // 活水之手在分裂（TeaP1Data.SplitAt）出現，之後一直在場。
                SecondBossFrom = TeaP1Data.SplitAt,
                SecondBossUntil = double.PositiveInfinity,
            };
            var hits = script.Hits;
            // 有生命活水的普攻（4978）一律打 MT；流體擺動打 MT。
            foreach (var at in TeaP1Data.LiquidAutoAttacks)
                hits.Add(new TeaSurvivalHit(at, 18808, new[] { 0 }));
            foreach (var at in TeaP1Data.FluidSwingAt)
                hits.Add(new TeaSurvivalHit(at, 18864, new[] { 0 }));
            // 活水之手的普攻（4979）與流體強襲打手的仇恨目標（ST 挑釁 → MT 挑釁 → ST 再挑釁，TeaP1Data 的挑釁時間）。
            foreach (var at in TeaP1Data.HandAutoAttacks)
                hits.Add(new TeaSurvivalHit(at, 18809, new[] { HandTarget(at) }, TeaSurvivalBoss.SecondShared));
            foreach (var at in TeaP1Data.FluidStrikeAt)
                hits.Add(new TeaSurvivalHit(at, 18871, new[] { HandTarget(at) }, TeaSurvivalBoss.SecondShared));
            hits.Add(new TeaSurvivalHit(TeaP1Data.DownpourAt, 18470, Everyone));
            hits.Add(new TeaSurvivalHit(TeaP1Data.HandOfPartingAt, 18476, Everyone, TeaSurvivalBoss.SecondShared));
            // 看不見的萬變水波（49B6，龍捲）：打法是整組一起吃、MT 開無敵硬吃〔記錄檔〕；外掛日誌 8 人都被打到〔日誌〕。龍捲只讀它自己身上的。
            hits.Add(new TeaSurvivalHit(TeaP1Data.HiddenCascadeAt, 18870, Everyone, TeaSurvivalBoss.Own));
            // 污染蒸氣（人偶）：照預定站位只有第一次打到人，外掛日誌是 H2、D1、D3〔日誌〕；後兩次沒打到人。人偶只讀它自己身上的。
            hits.Add(new TeaSurvivalHit(TeaP1Data.VaporAt[0], 18462, new[] { 3, 4, 6 }, TeaSurvivalBoss.Own));
            hits.Add(new TeaSurvivalHit(TeaP1Data.HandOfPainAt, 18477, Everyone, TeaSurvivalBoss.SecondShared));
            // 模擬的 MT 在 TeaP1Data.MtInvulnerabilityAt 開無敵（10 秒，示範模式 MT 是替身）。
            script.Statuses.Add(new TeaSurvivalStatus(TeaP1Data.MtInvulnerabilityAt, 0, TeaSurvivalStatus.JobInvulnerability, 10, 0));
            return script;
        }

        /// <summary>活水之手在 at 秒的仇恨目標（第一下普攻在 ST 挑釁之後）。</summary>
        private static int HandTarget(double at)
            => at < TeaP1Data.MtProvokeHandAt ? 1 : at < TeaP1Data.StProvokeHand2At ? 0 : 1;

        // ── P1B（限制器減檔 → P2；零點＝TeaP1Data.LimitCutAt，主要首領巡航驅逐者）──

        private static TeaSurvivalScript P1BScript(Random random)
        {
            var script = new TeaSurvivalScript(TeaIncomingSegment.P1B, SegmentEnd(TeaIncomingSegment.P1B));
            // 1～8 號隨機（TeaP1 的 _numberSlots，和職能無關）：單數號阿爾法之劍、雙數號超級摧毀者衝擊，只扣該號碼的人。
            var numbers = Shuffle(random, Everyone);
            for (var pair = 0; pair < 4; pair++)
            {
                script.Hits.Add(new TeaSurvivalHit(TeaP1Data.SwordAt[pair], 18484, new[] { numbers[pair * 2] }));
                script.Hits.Add(new TeaSurvivalHit(TeaP1Data.BlasstyAt[pair], 19279, new[] { numbers[pair * 2 + 1] }));
            }
            return script;
        }

        // ── P2（殘暴正義號 −1、巡航驅逐者 −2；TeaP2 的時間軸）──

        /// <summary>踩地雷的時間〔推論〕：ST 在 StageMines（+66.9 起）從等待點跑過兩顆地雷，約 0.9、1.5 秒後踩到（跑速 6 米／秒、踩雷距離 3 米）。</summary>
        private static readonly double[] MineSteps = { 68.3, 68.9 };

        private static TeaSurvivalScript P2Script(Random random)
        {
            var plan = TeaP2Data.CreatePlan(random);
            var script = new TeaSurvivalScript(TeaIncomingSegment.P2, SegmentEnd(TeaIncomingSegment.P2))
            {
                SecondBossFrom = 0,
                SecondBossUntil = TeaP2Data.CruiseChaserDefeated,
                NisiCleared = TeaP2Data.StatusesCleared,
            };
            var hits = script.Hits;
            hits.Add(new TeaSurvivalHit(0, 18516, Everyone) { AfterPlan = true });
            foreach (var cast in TeaP2Data.TornadoCast)
                hits.Add(new TeaSurvivalHit(cast + TeaP2Data.TornadoDelay, 18882, Everyone, TeaSurvivalBoss.Second));
            AddP2AutoAttacks(hits);
            // 光子砲①打全員、②打兩隻首領的一仇（MT、ST）。
            hits.Add(new TeaSurvivalHit(TeaP2Data.PhotonHit[0], 0, Everyone, label: "光子砲①") { HpToOne = true });
            hits.Add(new TeaSurvivalHit(TeaP2Data.PhotonHit[1], 0, new[] { 0, 1 }, label: "光子砲②") { HpToOne = true });
            // 水雷：衝擊波（分攤，看不見的輔助角色 → 讀殘暴正義號身上的）與衝擊雷（兩人各吃一份），成員照預定站位（PlannedWaterThunder）。
            var rounds = TeaP2Data.PlannedWaterThunder(plan);
            for (var round = 0; round < rounds.Length; round++)
            {
                hits.Add(new TeaSurvivalHit(TeaP2Data.CompressionBurst[round], 18496, rounds[round].Water, shared: true) { PlannedGroup = true });
                hits.Add(new TeaSurvivalHit(TeaP2Data.CompressionBurst[round], 18497, rounds[round].Thunder));
            }
            hits.Add(new TeaSurvivalHit(TeaP2Data.EnumerationEffect, 18511, new[] { plan.IceTank }));
            foreach (var at in MineSteps)
                hits.Add(new TeaSurvivalHit(at, 18514, new[] { 1 }));
            hits.Add(new TeaSurvivalHit(TeaP2Data.FlamethrowerEffect, 18502, new[] { 0 }));
            hits.Add(new TeaSurvivalHit(TeaP2Data.VerdictEffect, 18492, Everyone));
            hits.Add(new TeaSurvivalHit(TeaP2Data.RocketPunchEffect, 18503, new[] { 0, 1 }, shared: true));
            // 超級跳躍：D3 跑到最遠引導（TeaP2Data.Stages「超級跳躍：D3 跑到最遠」）。
            hits.Add(new TeaSurvivalHit(TeaP2Data.SuperJumpEffect, 18506, new[] { 6 }));
            AddP2Nisi(script, plan);
            return script;
        }

        /// <summary>
        /// 首領普攻（TeaP2.AutoAttacks）：+8.05 起每 3.04 秒輪詢，殘暴正義號打 MT、巡航驅逐者打 ST；光子砲前後（PhotonPausesAutoAttack）、
        /// 超級跳躍到末世宣言、限制器減檔到無敵解除、讀條中（HasPendingAction）、倒下之後不打。距離檢查不算（比實際嚴格）。
        /// </summary>
        private static void AddP2AutoAttacks(List<TeaSurvivalHit> hits)
        {
            var bruteCasts = new[]
            {
                (TeaP2Data.NisiCast, (double)TeaP2Data.NisiCastTime), (TeaP2Data.LinkUpCast, TeaP2Data.LinkUpCastTime),
                (TeaP2Data.MissileCommandCast, TeaP2Data.MissileCommandCastTime), (TeaP2Data.JudgmentCast, TeaP2Data.JudgmentCastTime),
                (TeaP2Data.FlamethrowerCast, TeaP2Data.FlamethrowerCastTime), (TeaP2Data.VerdictCast, TeaP2Data.VerdictCastTime),
                (TeaP2Data.RocketPunchCast, TeaP2Data.RocketPunchCastTime), (TeaP2Data.SuperJumpCast, TeaP2Data.SuperJumpCastTime),
            };
            var cruiseCasts = TeaP2Data.TornadoCast.Select(at => (at, (double)TeaP2Data.TornadoCastTime))
                .Concat(TeaP2Data.PhotonCast.Select(at => (at, (double)TeaP2Data.PhotonCastTime)))
                .Concat(new[]
                {
                    (TeaP2Data.GuidanceCast, (double)TeaP2Data.GuidanceCastTime), (TeaP2Data.SpinKickCast, TeaP2Data.SpinKickCastTime),
                    (TeaP2Data.LimiterCutCast, TeaP2Data.LimiterCutCastTime), (TeaP2Data.PropellerCast, TeaP2Data.PropellerCastTime),
                }).ToArray();
            bool Casting(IEnumerable<(double At, double Seconds)> casts, double now) => casts.Any(cast => now >= cast.At && now < cast.At + cast.Seconds);
            var end = SegmentEnd(TeaIncomingSegment.P2);
            for (var k = 0; ; k++)
            {
                var now = TeaP2Data.FirstAutoAttack + TeaP2Data.AutoAttackInterval * k;
                if (now >= end)
                    break;
                var bruteBusy = TeaP2Data.PhotonPausesAutoAttack(now, cruise: false)
                    || (now >= TeaP2Data.SuperJumpCast && now < TeaP2Data.ApocalypseHits[4] + 0.5) || Casting(bruteCasts, now)
                    || now >= TeaP2Data.BruteJusticeDefeated;
                var cruiseBusy = TeaP2Data.PhotonPausesAutoAttack(now, cruise: true)
                    || (now >= TeaP2Data.LimiterCutCast && now < TeaP2Data.InvincibleUntil) || Casting(cruiseCasts, now)
                    || now >= TeaP2Data.CruiseChaserDefeated;
                if (!bruteBusy)
                    hits.Add(new TeaSurvivalHit(now, 18811, new[] { 0 }));
                if (!cruiseBusy)
                    hits.Add(new TeaSurvivalHit(now, 18810, new[] { 1 }, TeaSurvivalBoss.Second));
            }
        }

        /// <summary>
        /// 非判決的持有者（TeaP2.PlannedNisi 的預定傳遞）：一開始的四人 +15.96 起 36 秒、第 ② 次傳遞再拿一份；另外四人第 ①、③ 次傳遞各拿一份。
        /// 傳遞的時間取各段走位到位的時間（同 PlannedNisi）。一開始的四人在「躲冰牢：坦補入列（非判決傳遞④）」再拿一份〔推論：走位階段的名稱；
        /// PlannedNisi 沒有這一次，從中途開始時不會補上〕，持續傷害比只算 ①～③ 多（比較嚴格）。全部在 StatusesCleared 清除。
        /// </summary>
        private static void AddP2Nisi(TeaSurvivalScript script, TeaP2Plan plan)
        {
            var stages = TeaP2Data.Stages;
            const double seconds = TeaP2Data.NisiSeconds;
            for (var slot = 0; slot < 8; slot++)
            {
                if (TeaP2Data.InStartingGroup(plan, slot))
                {
                    script.Nisi.Add(new TeaSurvivalNisi(slot, TeaP2Data.NisiGiven, TeaP2Data.NisiGiven + seconds));
                    var t2 = slot == 0 || slot == 5 ? stages[TeaP2Data.StagePass2MainTank].Arrive
                        : slot == 1 || slot == 4 ? stages[TeaP2Data.StagePass2OffTank].Arrive : stages[TeaP2Data.StagePass2Healers].Arrive;
                    script.Nisi.Add(new TeaSurvivalNisi(slot, t2, t2 + seconds));
                    var t4 = stages[TeaP2Data.StageRowsSupport].Arrive;
                    script.Nisi.Add(new TeaSurvivalNisi(slot, t4, t4 + seconds));
                }
                else
                {
                    var t1 = slot == 1 || slot == 4 ? stages[TeaP2Data.StagePass1OffTank].Arrive : stages[TeaP2Data.StagePass1].Arrive;
                    script.Nisi.Add(new TeaSurvivalNisi(slot, t1, t1 + seconds));
                    var t3 = stages[TeaP2Data.StagePass3].Arrive;
                    script.Nisi.Add(new TeaSurvivalNisi(slot, t3, t3 + seconds));
                }
            }
            script.Nisi.Sort((a, b) => a.From.CompareTo(b.From));
        }

        // ── P3（至尊亞歷山大；任何敵人都讀合併的 −1，TeaP3 的時間軸）──

        /// <summary>至尊亞歷山大的普攻時間（同 TeaP3.AutoAttackTimes〔記錄檔〕）。</summary>
        private static readonly double[] P3AutoAttacks =
            { 31.50, 38.83, 41.87, 109.81, 112.85, 120.89, 123.92, 130.26, 133.30, 183.05, 186.09, 193.14, 200.19, 203.23 };

        /// <summary>P3 的一仇：第一輪神罰射線 ST 挑釁（+21.18）到 MT 接回（+37.49），第二輪結束 ST 接回（+129.19）之後是 ST（TeaP3.BeamRound）。</summary>
        private static int P3Top(double at) => at < 37.49 ? 1 : at < 129.19 ? 0 : 1;

        private static TeaSurvivalScript P3Script(Random random)
        {
            var script = new TeaSurvivalScript(TeaIncomingSegment.P3, SegmentEnd(TeaIncomingSegment.P3));
            var hits = script.Hits;
            foreach (var at in P3AutoAttacks)
                hits.Add(new TeaSurvivalHit(at, 18812, new[] { P3Top(at) }));

            // 時間停止（TeaP3.TemporalStasis）：判決照 TeaP3Data.TemporalVerdicts；+11.02 禁止接近、強制接近的連線兩人各吃誓約神判，加重罪各吃重罰神判；
            // CC 的三刀打強制接近兩人與禁止接近的 DPS、BJ 的兩次大火炎放射打沒有判決的兩人（TemporalSpot 的站法）。
            var temporal = TeaP3Data.TemporalVerdicts(random);
            int[] With(TeaP3Data.Verdict[] verdicts, TeaP3Data.Verdict verdict) => Everyone.Where(slot => verdicts[slot] == verdict).ToArray();
            hits.Add(new TeaSurvivalHit(11.02, 18531, With(temporal, TeaP3Data.Verdict.Restraining)));
            hits.Add(new TeaSurvivalHit(11.02, 18531, With(temporal, TeaP3Data.Verdict.HouseArrest)));
            foreach (var slot in With(temporal, TeaP3Data.Verdict.Aggravated))
                hits.Add(new TeaSurvivalHit(11.02, 18529, new[] { slot }));
            var blades = With(temporal, TeaP3Data.Verdict.HouseArrest).Concat(With(temporal, TeaP3Data.Verdict.Restraining).Where(slot => slot >= 4)).ToArray();
            var bladeTimes = new[] { 13.02, 14.09, 15.16 };
            for (var i = 0; i < bladeTimes.Length && i < blades.Length; i++)
                hits.Add(new TeaSurvivalHit(bladeTimes[i], 18539, new[] { blades[i] }));
            var none = With(temporal, TeaP3Data.Verdict.None);
            var flameTimes = new[] { 13.29, 15.60 };
            for (var i = 0; i < flameTimes.Length && i < none.Length; i++)
                hits.Add(new TeaSurvivalHit(flameTimes[i], 18540, new[] { none[i] }));

            // 神罰射線＋神聖火焰：第一輪 ST、第二輪 MT；模擬的坦克在 EarlyInvulnerabilityAt 開無敵（10 秒，蓋住命中與三下神聖火焰）。
            for (var round = 0; round < 2; round++)
            {
                var tank = round == 0 ? 1 : 0;
                script.Statuses.Add(new TeaSurvivalStatus(TeaP3Data.EarlyInvulnerabilityAt(round), tank, TeaSurvivalStatus.JobInvulnerability,
                    (float)TeaP3Data.InvulnerabilitySeconds, tank));
                hits.Add(new TeaSurvivalHit(TeaP3Data.BeamHitAt[round], 19072, new[] { tank }));
                foreach (var at in TeaP3Data.HolyFlameAt[round])
                    hits.Add(new TeaSurvivalHit(at, 19074, new[] { tank }) { OnlyWhenProtected = true });
            }

            // 時空潛行（TeaP3.Inception）：審判結晶（+66.24）與乙太炸彈（電漿球約 +68.9 撞到目標〔日誌〕）各四人，誰拿哪一種隨機；
            // 四顆結晶被真心吸收，+72.05、+72.99 各破碎兩顆（每顆全場一下）。
            var order = Shuffle(random, Everyone);
            foreach (var slot in order.Skip(4))
                hits.Add(new TeaSurvivalHit(66.24, 18524, new[] { slot }));
            foreach (var slot in order.Take(4))
                hits.Add(new TeaSurvivalHit(68.9, 18546, new[] { slot }));
            foreach (var at in new[] { 72.05, 72.05, 72.99, 72.99 })
                hits.Add(new TeaSurvivalHit(at, 19080, Everyone));
            // 大火炎放射：前兩下打 MT、ST，第三下打人群（其他六人各吃一份）。
            hits.Add(new TeaSurvivalHit(77.55, 18540, new[] { 0 }));
            hits.Add(new TeaSurvivalHit(79.69, 18540, new[] { 1 }));
            hits.Add(new TeaSurvivalHit(81.93, 18540, new[] { 2, 3, 4, 5, 6, 7 }));
            // +97.19 判決：禁止接近（坦克＋DPS）誓約神判、集團罪與兩位坦克三人分攤連帶神判、加重罪兩人重罰神判（InceptionVerdicts、WithRestrainingTank）。
            var inception = TeaP3Data.WithRestrainingTank(TeaP3Data.InceptionVerdicts(random), random.Next(2));
            hits.Add(new TeaSurvivalHit(97.19, 18531, With(inception, TeaP3Data.Verdict.Restraining)));
            var sharer = With(inception, TeaP3Data.Verdict.Shared)[0];
            hits.Add(new TeaSurvivalHit(97.19, 18530, new[] { sharer, 0, 1 }, shared: true) { PlannedGroup = true });
            foreach (var slot in With(inception, TeaP3Data.Verdict.Aggravated))
                hits.Add(new TeaSurvivalHit(97.19, 18529, new[] { slot }));
            // CC 在中心的三刀：H1、H2 與禁止接近的 DPS；BJ 的超級跳躍由 ST 在最東邊引導（時空潛行的量，SuperJumpScale）。
            var restrainingDps = With(inception, TeaP3Data.Verdict.Restraining).First(slot => slot >= 4);
            var centerBlades = new[] { 2, 3, restrainingDps };
            var centerTimes = new[] { 103.47, 104.55, 105.61 };
            for (var i = 0; i < centerTimes.Length; i++)
                hits.Add(new TeaSurvivalHit(centerTimes[i], 18539, new[] { centerBlades[i] }));
            hits.Add(new TeaSurvivalHit(106.68, TeaP3Data.SuperJumpAbility, new[] { TeaP3Data.InceptionSuperJumpTank },
                scale: TeaP3Data.SuperJumpScale(true, true), label: "超級跳躍（時空潛行）"));

            // 次元斷絕（TeaP3.Wormhole）：1～8 號隨機；CC 單數號阿爾法之劍、雙數號超級摧毀者衝擊；BJ 的超級跳躍打 4 號，BJ 在東北時打 3 號（招式表的量；左右用抽到的 1 號決定，不多抽一次）；
            // 三輪罪惡感各由兩人踩（5、6 → 7、8 → 1、2，ConfessionSoaker）；淨化射線全員分攤。
            var numbers = Shuffle(random, Everyone);
            for (var n = 1; n <= 8; n++)
                hits.Add(new TeaSurvivalHit(TeaP3Data.CruiseChaserHits[n - 1], n % 2 == 1 ? 18484u : 18883u, new[] { numbers[n - 1] }));
            hits.Add(new TeaSurvivalHit(TeaP3Data.CruiseChaserHits[0], TeaP3Data.SuperJumpAbility,
                new[] { numbers[TeaP3Data.WormholeJumpNumber(numbers[0] % 2 == 0) - 1] }));
            var confessions = new uint[] { 18537, 18536, 18535 };
            for (var round = 0; round < 3; round++)
            {
                hits.Add(new TeaSurvivalHit(TeaP3Data.ConfessionTimes[round], confessions[round], new[] { numbers[TeaP3Data.ConfessionSoaker(round, true) - 1] }));
                hits.Add(new TeaSurvivalHit(TeaP3Data.ConfessionTimes[round], confessions[round], new[] { numbers[TeaP3Data.ConfessionSoaker(round, false) - 1] }));
            }
            hits.Add(new TeaSurvivalHit(178.18, 19025, Everyone, shared: true));
            hits.Add(new TeaSurvivalHit(191.13, 19075, Everyone));
            hits.Add(new TeaSurvivalHit(198.27, 19075, Everyone));
            hits.Add(new TeaSurvivalHit(214.11, 18550, Everyone));
            for (var n = 1; n <= TeaP3Data.CrashingWaveCount; n++)
                hits.Add(new TeaSurvivalHit(TeaP3Data.CrashingWaveAt(n), 18551, Everyone, scale: TeaP3Data.CrashingWaveScale(n),
                    label: FormattableStringInvariant("正義衝擊狂潮（第 {0} 下）", n)));
            // 神聖審判：模擬的 MT 在 +288.39 開坦克三級極限技（8 秒，示範模式由替身開），落下時全員當作有那個減傷（容許期間）。
            script.Statuses.AddRange(Everyone.Select(slot => new TeaSurvivalStatus(288.39, slot, TeaSurvivalStatus.JobTankLimitBreak, 8, 0)));
            hits.Add(new TeaSurvivalHit(296.99, 18554, Everyone) { AssumeTankLimitBreak = true });
            return script;
        }

        // ── P4（完美亞歷山大；TeaP4 的時間軸）──

        /// <summary>P4 的一仇：MT 起手，每次誅罰的挑釁（PunishmentAt + PunishmentProvokeDelay）換一次坦。</summary>
        private static int P4Top(double at) => TeaP4Data.ExpectedTankAt(at);

        private static TeaSurvivalScript P4Script(Random random)
        {
            var script = new TeaSurvivalScript(TeaIncomingSegment.P4, SegmentEnd(TeaIncomingSegment.P4));
            var hits = script.Hits;
            foreach (var at in TeaP4Data.AutoAttackAt)
                hits.Add(new TeaSurvivalHit(at, 19083, new[] { P4Top(at) }));
            // 制導兩次：一次分散（個體斷罪每人一份）、一次兩組分攤（群體斷罪，分組照 GuidanceStackNorth），先後隨機（TeaP4 的 _guidanceSpreadFirst）。
            var spreadFirst = random.Next(2) == 0;
            AddGuidance(hits, TeaP4Data.Guidance1At, spreadFirst, random);
            AddGuidance(hits, TeaP4Data.Guidance2At, !spreadFirst, random);
            // 未來觀測α：污名神判一人、連帶神判（連帶＋三名無）四人分攤、重罰神判三人各一份（AlphaRoles）。
            var alpha = TeaP4Data.AlphaRoles(random);
            int[] Alpha(TeaP4Data.AlphaRole role) => Everyone.Where(slot => alpha[slot] == role).ToArray();
            hits.Add(new TeaSurvivalHit(TeaP4Data.AlphaDefamationAt, 18528, Alpha(TeaP4Data.AlphaRole.Defamation)));
            hits.Add(new TeaSurvivalHit(TeaP4Data.AlphaSolidarityAt, 18530,
                Alpha(TeaP4Data.AlphaRole.Solidarity).Concat(Alpha(TeaP4Data.AlphaRole.None)).ToArray(), shared: true));
            foreach (var slot in Alpha(TeaP4Data.AlphaRole.Severity))
                hits.Add(new TeaSurvivalHit(TeaP4Data.AlphaSeverityAt, 18529, new[] { slot }));
            // 未來觀測β：連帶神判五人分攤、正義之躍三人各一份（分身出招，只讀分身身上的）、制導分散或兩組（紫、橘）分攤（_betaSpread）。
            var beta = TeaP4Data.BetaRoles(random);
            hits.Add(new TeaSurvivalHit(TeaP4Data.BetaPairsAt, 18530, Everyone.Where(slot => TeaP4Data.BetaStackRoles.Contains(beta[slot])).ToArray(), shared: true));
            foreach (var slot in Everyone.Where(slot => TeaP4Data.BetaJumpRoles.Contains(beta[slot])))
                hits.Add(new TeaSurvivalHit(TeaP4Data.BetaJumpAt, 18565, new[] { slot }, TeaSurvivalBoss.Own));
            if (random.Next(2) == 0)
                hits.Add(new TeaSurvivalHit(TeaP4Data.BetaGuidanceAt, 18572, Everyone));
            else
            {
                hits.Add(new TeaSurvivalHit(TeaP4Data.BetaGuidanceAt, 18573, Everyone.Where(slot => TeaP4Data.IsPurple(beta[slot])).ToArray(), shared: true));
                hits.Add(new TeaSurvivalHit(TeaP4Data.BetaGuidanceAt, 18573, Everyone.Where(slot => !TeaP4Data.IsPurple(beta[slot])).ToArray(), shared: true));
            }
            // 三輪依序為雙坦、ST、MT。最後一下誅罰在換坦之前已經鎖定目標。
            for (var round = 0; round < TeaP4Data.PunishmentAt.Length; round++)
            {
                var punishment = TeaP4Data.PunishmentAt[round];
                var solo = TeaP4Data.SoloTank(round);
                if (solo >= 0)
                    script.Statuses.Add(new TeaSurvivalStatus(punishment + TeaP4Data.PunishmentInvulnerabilityDelay,
                        solo, TeaSurvivalStatus.JobInvulnerability, 10, solo));
                foreach (var delay in TeaP4Data.PunishmentStackDelays)
                    hits.Add(new TeaSurvivalHit(punishment + delay, 18579, solo < 0 ? new[] { 0, 1 } : new[] { solo }, shared: true));
                hits.Add(new TeaSurvivalHit(punishment + TeaP4Data.PunishmentBusterDelay, 18577, new[] { P4Top(punishment + 0.01) }));
            }
            // 神聖大審判兩次：株連全員分攤。
            foreach (var judgment in TeaP4Data.GrandJudgmentAt)
                hits.Add(new TeaSurvivalHit(judgment + TeaP4Data.BindingDelay, 18580, Everyone, shared: true));
            return script;
        }

        private static void AddGuidance(List<TeaSurvivalHit> hits, double at, bool spread, Random random)
        {
            if (spread)
            {
                // 分散：每人一個範圍，同一刻合成一組（每人各吃一份，不分攤）。
                hits.Add(new TeaSurvivalHit(at, 18572, Everyone));
                return;
            }
            var first = random.Next(8);
            var second = (first + 1 + random.Next(7)) % 8;
            var north = TeaP4Data.GuidanceStackNorth(first, second);
            hits.Add(new TeaSurvivalHit(at, 18573, Everyone.Where(slot => north[slot]).ToArray(), shared: true));
            hits.Add(new TeaSurvivalHit(at, 18573, Everyone.Where(slot => !north[slot]).ToArray(), shared: true));
        }

        private static int[] Shuffle(Random random, int[] items)
        {
            var result = (int[])items.Clone();
            for (var i = result.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = result[i];
                result[i] = result[j];
                result[j] = swap;
            }
            return result;
        }

        private static string FormattableStringInvariant(string format, params object[] args)
            => string.Format(System.Globalization.CultureInfo.InvariantCulture, format, args);

        /// <summary>職業的無敵狀態（同 SimEntityManager.GetInvulnerability）：騎士 82、戰士 409、暗騎 810、絕槍 1836；其他職業 0（模擬開不了）。</summary>
        internal static ushort InvulnerabilityStatus(uint job)
        {
            switch (job)
            {
                case 19:
                    return 82;
                case 21:
                    return 409;
                case 32:
                    return 810;
                case 37:
                    return 1836;
                default:
                    return 0;
            }
        }

        /// <summary>職業的坦克三級極限技狀態（同 TeaP3 的 TankLimitBreakStatuses）：騎士 196、戰士 863、暗騎 864、絕槍 1931；其他職業 0。</summary>
        internal static ushort TankLimitBreakStatus(uint job)
        {
            switch (job)
            {
                case 19:
                    return 196;
                case 21:
                    return 863;
                case 32:
                    return 864;
                case 37:
                    return 1931;
                default:
                    return 0;
            }
        }

        private static readonly ushort[] TankLimitBreaks = { 196, 863, 864, 1931 };

        // ── 結算（照執行時 TeaPreset.Incoming.cs）──

        private sealed class Engine
        {
            private struct Entry
            {
                internal ushort Status;
                internal int Source;
                internal double Until;
                internal bool Shield;
            }

            private sealed class Item
            {
                internal double At;
                internal int Priority;
                internal long Sequence;
                internal Action Run;
            }

            private sealed class Anchored
            {
                internal double At;
                internal double Offset;
                internal int Token;
                internal int State;
                internal Action Run;
            }

            /// <summary>同一刻的先後：時間軸的節點 → 計畫與動態排的動作 → 排在計畫之後的（見檔頭）。</summary>
            private const int TimelinePriority = 0, PlanPriority = 1, AfterPlanPriority = 2;
            /// <summary>同執行時 IncomingAnchorTolerance。</summary>
            private const double AnchorTolerance = 3.0;
            private const int Waiting = 0, Scheduled = 1, Done = 2;

            private readonly TeaLineup _lineup;
            private readonly double[] _max = new double[8];
            private readonly double[] _hp = new double[8];
            private readonly bool[] _alive = new bool[8];
            /// <summary>0～7 是隊員，−1、−2 是這一段的主要首領與第二個首領（換段時換成新的首領，清空）。</summary>
            private readonly Dictionary<int, List<Entry>> _statuses = new Dictionary<int, List<Entry>>();
            private readonly ShieldLedger _ledger = new ShieldLedger();
            /// <summary>同執行時 IncomingState.PlacedStatuses：這一輪的計畫放過的狀態照持續時間算的到期時間（PlaceCarried 用）。</summary>
            private readonly Dictionary<(int Target, ushort Status, int Source), double> _placed = new Dictionary<(int Target, ushort Status, int Source), double>();
            private readonly List<Item> _heap = new List<Item>();
            private long _sequence;
            private double _now = double.NegativeInfinity;

            private int _token;
            private TeaSurvivalScript _script;
            private IncomingPhase _data;
            private double _zero;
            private IncomingHitCounter _hits = new IncomingHitCounter(1);
            private Dictionary<int, List<Anchored>> _anchors = new Dictionary<int, List<Anchored>>();
            private readonly Dictionary<int, int> _dots = new Dictionary<int, int>();
            private bool _dotTicking;
            private readonly List<(int Slot, double From, double Until)> _nisi = new List<(int Slot, double From, double Until)>();
            private double _nisiCleared = double.PositiveInfinity;
            private ushort _limitBreak;
            /// <summary>練習的那一格（−1＝示範模式）、練習者怎麼做、責任帳（繁中服分支 2026-12-20，保底與責任）。</summary>
            private readonly int _practice;
            private readonly TeaPracticePlay _play;
            private readonly TeaIncomingDuty _duty = new TeaIncomingDuty();

            internal readonly TeaSurvivalResult Result = new TeaSurvivalResult();

            private bool Demo => _practice < 0;

            /// <summary>練習者這時會不會自己放減傷、護盾（照做或只是不補血）。</summary>
            private bool PlayerMitigates => !Demo && _play != TeaPracticePlay.Afk;

            /// <summary>練習者這時會不會自己補血。</summary>
            private bool PlayerHeals => !Demo && _play == TeaPracticePlay.Plays;

            internal Engine(TeaLineup lineup, int practice, TeaPracticePlay play)
            {
                _practice = practice < 0 ? -1 : practice;
                _play = play;
                _lineup = lineup;
                for (var slot = 0; slot < 8; slot++)
                {
                    _max[slot] = lineup.MaxHp[slot];
                    _hp[slot] = lineup.MaxHp[slot];
                    _alive[slot] = true;
                    _statuses[slot] = new List<Entry>();
                }
                _statuses[-1] = new List<Entry>();
                _statuses[-2] = new List<Entry>();
            }

            /// <summary>假補師補坦克（ScheduleTankTopUp）：第一次在 firstAt，之後每 IncomingTopUp.Interval ÷ 2 秒輪到下一位補師。</summary>
            internal void StartTopUp(double firstAt, int healerIndex) => Schedule(firstAt, PlanPriority, () => TopUp(healerIndex));

            /// <summary>開始一段（BeginIncomingSegment）：token 加一、出招計數與綁定重設、首領換成這一段的，排這一段的計畫與時間軸。</summary>
            internal void Begin(TeaSurvivalScript script, double zero, bool continuing, bool includePlan)
            {
                _now = Math.Max(_now, zero);
                var token = ++_token;
                _script = script;
                _zero = zero;
                _data = TeaIncomingChoice.SegmentData(_lineup, script.Segment);
                _hits = new IncomingHitCounter(_data.HitGap);
                _anchors = new Dictionary<int, List<Anchored>>();
                _statuses[-1].Clear();
                _statuses[-2].Clear();
                foreach (var key in _placed.Keys.Where(key => key.Target < 0).ToList())
                    _placed.Remove(key);
                _duty.ClearBossPlanned();
                _nisiCleared = zero + script.NisiCleared;
                if (includePlan)
                    SchedulePlan(token, continuing);
                foreach (var hit in script.Hits)
                {
                    var copy = hit;
                    Schedule(zero + hit.At, hit.AfterPlan ? AfterPlanPriority : TimelinePriority, () =>
                    {
                        if (_token == token)
                            Hit(copy);
                    });
                }
                foreach (var status in script.Statuses)
                {
                    var copy = status;
                    Schedule(zero + status.At, TimelinePriority, () =>
                    {
                        if (_token == token)
                            ScriptStatus(copy);
                    });
                }
                foreach (var nisi in script.Nisi)
                {
                    var copy = nisi;
                    Schedule(zero + nisi.From, TimelinePriority, () =>
                    {
                        if (_token == token)
                            GiveNisi(copy, token);
                    });
                }
            }

            /// <summary>依時間（同一刻依先後）執行到 end 之前的動作。</summary>
            internal void RunUntil(double end)
            {
                while (_heap.Count > 0 && _heap[0].At < end - 1e-9)
                {
                    var item = Pop();
                    _now = Math.Max(_now, item.At);
                    item.Run();
                }
                _now = Math.Max(_now, end);
            }

            // ── 計畫 ──

            private void SchedulePlan(int token, bool continuing)
            {
                var data = _data;
                var byTime = new SortedDictionary<double, List<Action>>();
                void Add(double at, Action action)
                {
                    if (!byTime.TryGetValue(at, out var list))
                        byTime[at] = list = new List<Action>();
                    list.Add(action);
                }

                var carried = TeaIncomingData.CarriedCount(data);
                data = TeaIncomingChoice.PlaybackPlan(data);
                var replay = TeaIncomingChoice.ReplayCarried(continuing, 0);
                for (var index = 0; index < data.Statuses.Length; index++)
                {
                    var planned = data.Statuses[index];
                    if (_script.Segment == TeaIncomingSegment.P4 && TeaP4Data.ReplacesTankStatus(planned.At, planned.Status))
                        continue;
                    if (planned.Buster != 0)
                        continue;
                    var onlyIfMissing = TeaIncomingChoice.CarriedOnlyIfMissing(index, carried, replay);
                    var copy = planned;
                    // 示範模式：替身的職業就是配置的職業，IncomingPlan.Regular 全部照放（死刑那一組 Buster ≠ 0 絕 亞歷山大殲滅戰沒有）。
                    // 練習某一格（非示範）：練習者那一格的不自動放，同一刻登記到責任帳（RecordDutyStatus）；練習者照做時由練習者放（同一刻）。
                    if (!IncomingPlan.Regular(new[] { new PlanItem(planned.At, planned.Source, planned.Target, planned.Status, planned.Buster) }, _practice, Demo, true).Any())
                    {
                        if (Demo || planned.Source != _practice)
                            continue;
                        Action ghost = () =>
                        {
                            RecordDutyStatus(copy, onlyIfMissing);
                            if (PlayerMitigates)
                                PlayStatus(copy, onlyIfMissing);
                        };
                        if (planned.Anchor.Hit > 0)
                            AddAnchored(token, planned.At, planned.Anchor, ghost);
                        else
                            Add(planned.At, ghost);
                        continue;
                    }
                    if (planned.Anchor.Hit > 0)
                        AddAnchored(token, planned.At, planned.Anchor, () => PlayStatus(copy, onlyIfMissing));
                    else
                        Add(planned.At, () => PlayStatus(copy, onlyIfMissing));
                }
                foreach (var heal in data.Heals)
                {
                    var copy = heal;
                    Action action = () => PlayHeal(copy);
                    // 練習某一格（非示範）：練習者那一格的治療不自動放（ScheduleIncomingPlan 的 Allowed）。補別人的（不是自然回復）記成欠量（OweDutyHeal），
                    // 練習者照做時由練習者補（同一刻、不登記）；練習者本人的自然回復由外掛自己的自然回復補（同樣不登記）。
                    if (!Demo && heal.Source == _practice)
                    {
                        var regeneration = heal.Ability == TeaIncomingData.RegenerationAbility;
                        if (!regeneration && heal.Target != _practice)
                            action = () =>
                            {
                                OweDutyHeal(copy);
                                if (PlayerHeals)
                                    PlayerHeal(copy);
                            };
                        else if (regeneration || PlayerHeals)
                            action = () => PlayerHeal(copy);
                        else
                            continue;
                    }
                    if (copy.Anchor.Hit > 0)
                        AddAnchored(token, copy.At, copy.Anchor, action);
                    else
                        Add(copy.At, action);
                }
                foreach (var entry in byTime)
                {
                    if (TeaIncomingChoice.SkippedByCut(entry.Key, 0))
                        continue;
                    var actions = entry.Value;
                    Schedule(_zero + entry.Key, PlanPriority, () =>
                    {
                        foreach (var action in actions)
                        {
                            if (_token != token)
                                return;
                            action();
                        }
                    });
                }
            }

            /// <summary>PlayIncomingStatus（示範模式、HpScale 1）。</summary>
            private void PlayStatus(PlannedStatus planned, bool onlyIfMissing)
            {
                if (planned.Source < 0 || planned.Source >= 8 || !_alive[planned.Source])
                    return;
                var target = planned.Target;
                if (target < 0)
                {
                    if (target != -1 && target != -2)
                        return;
                    if (target == -2 && !SecondBossPresent())
                        return;
                }
                else if (target >= 8 || !_alive[target])
                    return;
                var key = (target, planned.Status, planned.Source);
                if (onlyIfMissing)
                {
                    var present = HasPair(target, planned.Status, planned.Source);
                    var placedUntil = _placed.TryGetValue(key, out var until) ? until : double.NegativeInfinity;
                    if (!TeaIncomingChoice.PlaceCarried(present, placedUntil, _now))
                        return;
                }
                if (target >= 0 && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
                {
                    SetStatus(target, planned.Status, planned.Source, planned.Seconds, shield: true);
                    _placed[key] = TeaIncomingChoice.PlacedUntil(_now, planned.Seconds);
                    _ledger.Add((uint)target, planned.Status, (uint)planned.Source, planned.Shield > 0 ? planned.Shield : size);
                    return;
                }
                // 只放圖示的狀態（團輔、持續回復）不影響傷害（持續回復的量在治療清單裡）。
                if (TeaIncomingChoice.IsIconOnlyStatus(planned.Status))
                    return;
                SetStatus(target, planned.Status, planned.Source, planned.Seconds, shield: false);
                _placed[key] = TeaIncomingChoice.PlacedUntil(_now, planned.Seconds);
            }

            /// <summary>PlayIncomingHeal（示範模式：全部照放，HealFactor 1、HpScale 1）。</summary>
            private void PlayHeal(PlannedHeal heal)
            {
                if (heal.Source >= 0 && (heal.Source >= 8 || !_alive[heal.Source]))
                    return;
                if (heal.Target < 0 || heal.Target >= 8 || !_alive[heal.Target])
                    return;
                // 練習者本人的自然回復（來源不是練習者那一格的也一樣）由外掛自己的自然回復補，不登記（PlayIncomingHeal）。
                if (!Demo && heal.Ability == TeaIncomingData.RegenerationAbility && heal.Target == _practice)
                {
                    PlayerHeal(heal);
                    return;
                }
                var amount = Math.Max(0, Math.Round(heal.Amount * IncomingPlan.HealFactor(heal.Source, _practice, Demo)));
                if (amount <= 0)
                    return;
                _duty.Sync(heal.Target, _hp[heal.Target], _max[heal.Target]);
                Restore(heal.Target, amount);
                _duty.Mark(heal.Target, _hp[heal.Target], _max[heal.Target]);
            }

            /// <summary>練習者補的（或外掛自己的自然回復）：直接加血、不登記，下一次 Sync 時算成練習者補的。</summary>
            private void PlayerHeal(PlannedHeal heal)
            {
                if (heal.Source >= 0 && (heal.Source >= 8 || !_alive[heal.Source]))
                    return;
                if (heal.Target < 0 || heal.Target >= 8 || !_alive[heal.Target])
                    return;
                var amount = Math.Max(0, Math.Round(heal.Amount));
                if (amount > 0)
                    Restore(heal.Target, amount);
            }

            /// <summary>OweDutyHeal：練習者那一格在紀錄裡這時補別人的量，記成欠量。</summary>
            private void OweDutyHeal(PlannedHeal heal)
            {
                if (heal.Target < 0 || heal.Target >= 8 || !_alive[heal.Target])
                    return;
                _duty.Sync(heal.Target, _hp[heal.Target], _max[heal.Target]);
                _duty.Owe(heal.Target, heal.Amount, _hp[heal.Target], _max[heal.Target]);
            }

            /// <summary>RecordDutyStatus：練習者那一格在紀錄裡這時放的減傷、護盾登記到責任帳（HpScale 1）。</summary>
            private void RecordDutyStatus(PlannedStatus planned, bool onlyIfMissing)
            {
                var shield = 0.0;
                if (planned.Target >= 0 && planned.Target < 8 && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
                    shield = planned.Shield > 0 ? planned.Shield : size;
                _duty.AddPlanned(new TeaDutyStatus(_now, TeaIncomingChoice.PlacedUntil(_now, planned.Seconds), planned.Target, planned.Status, shield), onlyIfMissing);
            }

            private void TopUp(int healerIndex)
            {
                var healer = IncomingTopUp.HealerSlots[healerIndex];
                var acts = IncomingTopUp.Acts(healer, _practice, Demo);
                if (!acts)
                {
                    // OweTopUp：照計畫時的坦克血量（實際 ＋ 欠量）挑坦克與量，記成欠量（練習者已陣亡也一樣）。
                    var ideal = IncomingTopUp.TankSlots.Select(slot =>
                    {
                        if (!_alive[slot])
                            return new TankHp(slot, false, 0, 0);
                        _duty.Sync(slot, _hp[slot], _max[slot]);
                        return new TankHp(slot, true, _hp[slot] + _duty.Gap(slot, _hp[slot], _max[slot]), _max[slot]);
                    }).ToList();
                    var owed = IncomingTopUp.PickTank(ideal);
                    if (owed >= 0)
                    {
                        var tank = ideal.First(entry => entry.Slot == owed);
                        _duty.Owe(owed, IncomingTopUp.Amount(tank.Hp, tank.MaxHp), _hp[owed], _max[owed]);
                    }
                }
                if (_alive[healer] && (acts || PlayerHeals))
                {
                    var tanks = IncomingTopUp.TankSlots
                        .Select(slot => new TankHp(slot, _alive[slot], _alive[slot] ? _hp[slot] : 0, _alive[slot] ? _max[slot] : 0)).ToList();
                    var picked = IncomingTopUp.PickTank(tanks);
                    if (picked >= 0)
                    {
                        var amount = Math.Round(IncomingTopUp.Amount(_hp[picked], _max[picked]));
                        if (amount > 0)
                        {
                            // 模擬的補師補的前後登記；練習者照做時練習者補的不登記。
                            if (acts)
                                _duty.Sync(picked, _hp[picked], _max[picked]);
                            Restore(picked, amount);
                            if (acts)
                                _duty.Mark(picked, _hp[picked], _max[picked]);
                        }
                    }
                }
                Schedule(_now + IncomingTopUp.Interval / 2, PlanPriority, () => TopUp((healerIndex + 1) % IncomingTopUp.HealerSlots.Length));
            }

            private void ScriptStatus(TeaSurvivalStatus status)
            {
                if (status.Target < 0 || status.Target >= 8 || !_alive[status.Target])
                    return;
                if (status.Source >= 0 && status.Source < 8 && !_alive[status.Source])
                    return;
                // 練習者自己的無敵、極限技由練習者放：什麼都不做（Afk）時沒有。
                if (!Demo && status.Source == _practice && !PlayerMitigates)
                    return;
                var id = status.Status;
                var job = status.Source >= 0 && status.Source < 8 ? _lineup.Jobs[status.Source] : 0u;
                if (id == TeaSurvivalStatus.JobInvulnerability)
                    id = InvulnerabilityStatus(job);
                else if (id == TeaSurvivalStatus.JobTankLimitBreak)
                    id = TankLimitBreakStatus(job);
                if (id == 0)
                    return;
                if (Array.IndexOf(TankLimitBreaks, id) >= 0)
                    _limitBreak = id;
                SetStatus(status.Target, id, status.Source, status.Seconds, shield: false);
            }

            // ── 一招（IncomingHitCore、ResolveIncoming）──

            private void Hit(TeaSurvivalHit hit)
            {
                var label = hit.Label ?? (TeaIncomingData.Names.TryGetValue(hit.Ability, out var name) ? name : hit.Ability.ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (hit.HpToOne)
                {
                    foreach (var slot in hit.Slots.Distinct())
                        if (_alive[slot] && _hp[slot] > 1)
                        {
                            _hp[slot] = 1;
                            _duty.Clear(slot, 1);
                        }
                    return;
                }
                if (!TeaIncomingChoice.TryGetAbility(_script.Segment, hit.Ability, out var ability))
                    return;
                var slots = hit.Slots.Distinct().Where(slot => slot >= 0 && slot < 8 && _alive[slot]).ToArray();
                // P4 普攻及加重誅罰每一下都重取活著的一仇。單吃者已倒時不能把之後的攻擊略過。
                // 誅罰本身（18577）讀條時就鎖定目標，維持原判定。
                if (_script.Segment == TeaIncomingSegment.P4 && slots.Length == 0
                    && (hit.Ability == 19083 || hit.Ability == 18579))
                    slots = new[] { 0, 1 }.Where(tank => _alive[tank]).Take(1).ToArray();
                if (hit.OnlyWhenProtected)
                    slots = slots.Where(Protected).ToArray();
                if (slots.Length == 0)
                    return;
                var isAuto = _data.Autos != null && Array.IndexOf(_data.Autos, hit.Ability) >= 0;
                var number = _hits.Register(_now, isAuto);
                if (number > 0)
                {
                    ScheduleAnchoredAfter(number, _now);
                    RunAnchoredBefore(number);
                }
                // 出招前的血量（P2～P4，同執行時 ApplyHpCheckpoints）。
                ApplyHpCheckpoints(hit.Ability, slots);
                var bossKind = ability.IgnoresBossMitigation ? TeaSurvivalBoss.Own : hit.Boss;
                var bossIds = BossStatuses(bossKind);
                var share = TeaIncomingChoice.ShareCount(hit.Ability, hit.Shared, slots.Length, slots.Length);
                // 照計畫時分幾份與計畫裡首領方減傷的對象（IncomingHitCore）。
                var practiceInHit = !Demo && slots.Contains(_practice);
                var expected = !hit.PlannedGroup || Demo ? 0 : hit.Slots.Contains(_practice) ? hit.Slots.Distinct().Count() : -1;
                var idealShare = hit.Shared || TeaIncomingData.SharedAbilities.Contains(hit.Ability)
                    ? TeaIncomingDuty.IdealShare(hit.Ability, share, practiceInHit, Demo, expected) : share;
                var bossPlanTarget = hit.Boss == TeaSurvivalBoss.Second ? -2 : hit.Boss == TeaSurvivalBoss.Own ? int.MinValue : -1;
                var tankRatio = ability.TankRatio(slots.Any(slot => slot >= 2), slots.Count(slot => slot < 2));
                var assumed = hit.AssumeTankLimitBreak ? AssumedLimitBreak(slots) : (ushort)0;
                foreach (var slot in slots)
                {
                    if (!_alive[slot])
                        continue;
                    var ids = Ids(slot);
                    if (assumed != 0 && !ids.Contains(assumed))
                        ids.Add(assumed);
                    var raw = (slot < 2 ? tankRatio : ability.NonTank) * _max[slot] / share * hit.Scale;
                    var mitigation = IncomingMath.Mitigate(ability.Kind, ids, bossIds, TeaIncomingData.Mitigations);
                    Resolve(slot, raw, mitigation, label, new Ideal
                    {
                        Raw = raw * share / idealShare,
                        Kind = ability.Kind,
                        Boss = bossKind,
                        BossPlanTarget = bossPlanTarget,
                        IgnoresBoss = ability.IgnoresBossMitigation,
                        Assumed = assumed,
                    });
                }
            }

            /// <summary>
            /// 出招前的血量（同執行時 TeaPreset.ApplyHpCheckpoints）：紀錄那一場同一招（段落時間相差 TeaIncomingChoice.HpCheckpointWindow 秒內最近的一下）
            /// 被打到的人結算前的血量比例，被打到的人比這個少時由同一組的假補師（HpCheckpointHealer，活著、IncomingTopUp.Acts）補到這個比例。
            /// </summary>
            private void ApplyHpCheckpoints(uint ability, int[] slots)
            {
                var checkpoint = TeaIncomingChoice.FindHpCheckpoint(TeaIncomingData.HpCheckpoints(_data), ability, _now - _zero);
                if (checkpoint == null)
                    return;
                foreach (var slot in slots)
                {
                    var healer = TeaIncomingChoice.HpCheckpointHealer(slot);
                    if (!_alive[slot])
                        continue;
                    var acts = IncomingTopUp.Acts(healer, _practice, Demo);
                    if (acts && !_alive[healer])
                        continue;
                    var fraction = TeaIncomingChoice.HpCheckpointFraction(checkpoint.Value, slot);
                    if (double.IsNaN(fraction))
                        continue;
                    var max = _max[slot];
                    var before = _hp[slot];
                    _duty.Sync(slot, before, max);
                    var goal = TeaIncomingChoice.HpCheckpointTopUp(0, max, fraction);
                    // 練習者本人（非示範）從照計畫的血量算要補多少（自己的欠量留著）。
                    var own = !Demo && slot == _practice ? Math.Min(max, before + _duty.Gap(slot, before, max)) : before;
                    var amount = acts ? TeaIncomingChoice.HpCheckpointTopUp(own, max, fraction) : 0;
                    if (amount > 0)
                        Restore(slot, amount);
                    _duty.Mark(slot, _hp[slot], max);
                    _duty.TopUpTo(slot, goal, before, _hp[slot], max);
                    // 練習者照做：練習者自己補到同一比例（不登記）。
                    if (!acts && PlayerHeals && _alive[healer])
                    {
                        var player = TeaIncomingChoice.HpCheckpointTopUp(_hp[slot], max, fraction);
                        if (player > 0)
                            Restore(slot, player);
                    }
                }
            }

            /// <summary>神聖審判的減傷：現在有人身上有的坦克三級極限技（一次極限技全隊同一個），沒有時用模擬開的，再沒有時用終極堡壘（196）。</summary>
            private ushort AssumedLimitBreak(IEnumerable<int> slots)
            {
                foreach (var slot in slots)
                    foreach (var id in Ids(slot))
                        if (Array.IndexOf(TankLimitBreaks, id) >= 0)
                            return id;
                return _limitBreak != 0 ? _limitBreak : TankLimitBreaks[0];
            }

            /// <summary>照計畫的傷害要用的資料（IncomingIdeal）。</summary>
            private struct Ideal
            {
                internal double Raw;
                internal DamageKind Kind;
                internal TeaSurvivalBoss Boss;
                internal int BossPlanTarget;
                internal bool IgnoresBoss;
                internal bool Fixed;
                internal ushort Assumed;
            }

            private void Resolve(int slot, double raw, MitigationResult mitigation, string label, Ideal ideal)
            {
                var before = _hp[slot];
                if (mitigation.Invulnerable)
                {
                    Track(slot, label);
                    return;
                }
                _duty.Sync(slot, _hp[slot], _max[slot]);
                var mitigated = raw * mitigation.Multiplier;
                var report = new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
                var left = _ledger.Absorb((uint)slot, mitigated, (status, source) => HasPair(slot, status, (int)source), report);
                // 用完的護盾移除（BreakShields：同一個狀態編號的護盾都移除）。
                foreach (var status in report.Where(entry => entry.Depleted).Select(entry => entry.Status).Distinct().ToList())
                    _statuses[slot].RemoveAll(entry => entry.Shield && entry.Status == status);
                var damage = Math.Max(0, Math.Round(left));
                if (Demo)
                {
                    // 示範模式：致命的一下照記成陣亡（執行時是保底＋警告，這裡當成要修的錯誤）。
                    if (damage >= _hp[slot] && _hp[slot] != 0)
                    {
                        if (mitigation.HpFloor)
                            _hp[slot] = 1;
                        else
                        {
                            Kill(slot, label, before, damage, false, double.NaN);
                            return;
                        }
                    }
                    else
                        _hp[slot] -= damage;
                    Track(slot, label);
                    return;
                }

                // 練習某一格（ResolveIncoming）：保命狀態先；之後照 TeaIncomingDuty.Settle 判定。
                var hp = _hp[slot];
                var max = _max[slot];
                var absorbed = Math.Max(0, mitigated - left);
                if (damage >= hp && hp != 0 && mitigation.HpFloor)
                {
                    // 照計畫的那一下也要算（吃掉照計畫的護盾），照計畫的血量不低於 1（同 ResolveIncoming）。
                    var gapBefore = _duty.Gap(slot, hp, max);
                    var idealFloored = IdealDamage(slot, ideal, absorbed, report);
                    _hp[slot] = 1;
                    _duty.Mark(slot, 1, max);
                    _duty.SetIdeal(slot, Math.Max(1, Math.Min(max, hp + gapBefore) - idealFloored), 1, max);
                    Track(slot, label);
                    return;
                }
                var idealDamage = IdealDamage(slot, ideal, absorbed, report);
                var practice = slot == _practice;
                if (!practice && !_alive[_practice])
                    _duty.MarkFaulted();
                if (!practice)
                {
                    var diff = (damage - idealDamage) / max;
                    if (diff > Result.MaxDamageDiff[slot])
                    {
                        Result.MaxDamageDiff[slot] = diff;
                        Result.MaxDamageDiffLabel[slot] = Where(label);
                    }
                    if (diff < Result.MinDamageDiff[slot])
                    {
                        Result.MinDamageDiff[slot] = diff;
                        Result.MinDamageDiffLabel[slot] = Where(label);
                    }
                    var gap = _duty.Gap(slot, hp, max) / max;
                    if (gap > Result.MaxGap[slot])
                    {
                        Result.MaxGap[slot] = gap;
                        Result.MaxGapLabel[slot] = Where(label);
                    }
                    if (gap < Result.MinGap[slot])
                    {
                        Result.MinGap[slot] = gap;
                        Result.MinGapLabel[slot] = Where(label);
                    }
                }
                var verdict = _duty.Settle(slot, practice, false, hp, max, damage, idealDamage, out var idealAfter);
                switch (verdict)
                {
                    case TeaDutyVerdict.Floor:
                        Result.Floors.Add(new TeaSurvivalDeath(slot, _now - _zero, label, _script.Segment, hp / max, damage / max, false, idealAfter / max));
                        if (hp > 1)
                            _hp[slot] = 1;
                        _duty.Mark(slot, _hp[slot], max);
                        Track(slot, label);
                        return;
                    case TeaDutyVerdict.Die:
                        _duty.Clear(slot, 0);
                        Kill(slot, label, before, damage, !practice, idealAfter / max);
                        return;
                    default:
                        _hp[slot] -= damage;
                        _duty.Mark(slot, _hp[slot], max);
                        Track(slot, label);
                        return;
                }
            }

            private string Where(string label)
                => FormattableString.Invariant($"{_script.Segment} {_now - _zero:0.0} 秒 {label}");

            /// <summary>
            /// IdealIncomingDamage：目標與首領身上去掉只由練習者放的狀態、加上責任帳裡生效的；護盾去掉練習者的、加上責任帳的。
            /// </summary>
            private double IdealDamage(int slot, Ideal ideal, double absorbed, List<(ushort Status, uint Source, double Absorbed, bool Depleted)> report)
            {
                var targetIds = IdsWithoutPractice(slot);
                if (ideal.Assumed != 0 && !Ids(slot).Contains(ideal.Assumed) && !targetIds.Contains(ideal.Assumed))
                    targetIds.Add(ideal.Assumed);
                targetIds.AddRange(_duty.ActivePlanned(_now, slot));
                var bossIds = new List<ushort>();
                if (!ideal.IgnoresBoss)
                {
                    switch (ideal.Boss)
                    {
                        case TeaSurvivalBoss.Main:
                            bossIds = IdsWithoutPractice(-1);
                            break;
                        case TeaSurvivalBoss.SecondShared:
                            bossIds = IdsWithoutPractice(-1).Union(IdsWithoutPractice(-2)).ToList();
                            break;
                        case TeaSurvivalBoss.Second:
                            bossIds = IdsWithoutPractice(-2);
                            break;
                    }
                    if (ideal.BossPlanTarget != int.MinValue)
                        bossIds.AddRange(_duty.ActivePlanned(_now, ideal.BossPlanTarget));
                }
                var mitigation = IncomingMath.Mitigate(ideal.Kind, targetIds, bossIds, TeaIncomingData.Mitigations);
                if (mitigation.Invulnerable)
                    return 0;
                var multiplier = ideal.Fixed ? 1 : mitigation.Multiplier;
                var practiceAbsorbed = report.Where(entry => entry.Source == (uint)_practice).Sum(entry => entry.Absorbed);
                var left = Math.Max(0, ideal.Raw * multiplier - Math.Max(0, absorbed - practiceAbsorbed));
                left -= _duty.AbsorbPlanned(_now, slot, left);
                return Math.Max(0, Math.Round(left));
            }

            /// <summary>WithoutPracticeStatuses：去掉只由練習者放的狀態編號（同一個編號也有別人放的就留著）。</summary>
            private List<ushort> IdsWithoutPractice(int target)
            {
                var live = _statuses[target].Where(entry => entry.Until > _now).ToList();
                var practiceOnly = new HashSet<ushort>(live.Where(entry => entry.Source == _practice).Select(entry => entry.Status));
                practiceOnly.ExceptWith(live.Where(entry => entry.Source != _practice).Select(entry => entry.Status));
                return live.Select(entry => entry.Status).Distinct().Where(id => !practiceOnly.Contains(id)).ToList();
            }

            private void Kill(int slot, string label, double before, double damage, bool fault, double idealAfter)
            {
                _alive[slot] = false;
                _hp[slot] = 0;
                _statuses[slot].Clear();
                Result.Deaths.Add(new TeaSurvivalDeath(slot, _now - _zero, label, _script.Segment, before / _max[slot], damage / _max[slot], fault, idealAfter));
                Record(slot, 0, label);
            }

            private void Track(int slot, string label)
            {
                var fraction = _hp[slot] / _max[slot];
                if (fraction < Result.Lowest[slot])
                    Record(slot, fraction, label);
            }

            private void Record(int slot, double fraction, string label)
            {
                Result.Lowest[slot] = fraction;
                Result.LowestAt[slot] = _now - _zero;
                Result.LowestLabel[slot] = label;
                Result.LowestSegment[slot] = _script.Segment;
            }

            // ── 非判決的持續傷害（StartIncomingDot、ScheduleIncomingDots、IncomingDotTick）──

            private void GiveNisi(TeaSurvivalNisi nisi, int token)
            {
                if (!_alive[nisi.Slot])
                    return;
                _nisi.Add((nisi.Slot, _zero + nisi.From, _zero + nisi.Until));
                _dots[nisi.Slot] = token;
                if (_dotTicking)
                    return;
                _dotTicking = true;
                Schedule(_now + TeaIncomingChoice.DotInterval, PlanPriority, DotTick);
            }

            private void DotTick()
            {
                foreach (var stale in _dots.Where(entry => entry.Value != _token).Select(entry => entry.Key).ToList())
                    _dots.Remove(stale);
                if (_dots.Count == 0)
                {
                    _dotTicking = false;
                    return;
                }
                foreach (var slot in _dots.Keys.OrderBy(slot => slot).ToList())
                {
                    if (!_alive[slot] || !HoldsNisi(slot))
                    {
                        _dots.Remove(slot);
                        continue;
                    }
                    var now = IncomingMath.Mitigate(TeaIncomingData.NisiDot.Kind, Ids(slot), null, TeaIncomingData.Mitigations);
                    var mitigation = new MitigationResult
                    {
                        Multiplier = now.Invulnerable ? 0 : 1,
                        Applied = Array.Empty<(ushort, double)>(),
                        Invulnerable = now.Invulnerable,
                        HpFloor = now.HpFloor,
                    };
                    var dot = TeaIncomingChoice.NisiDotDamage(slot, _max[slot]);
                    Resolve(slot, dot, mitigation, "非判決（持續傷害）", new Ideal
                    {
                        Raw = dot,
                        Kind = TeaIncomingData.NisiDot.Kind,
                        Boss = TeaSurvivalBoss.Own,
                        BossPlanTarget = int.MinValue,
                        IgnoresBoss = true,
                        Fixed = true,
                    });
                }
                Schedule(_now + TeaIncomingChoice.DotInterval, PlanPriority, DotTick);
            }

            /// <summary>身上有沒有非判決：拿到之後、到期之前（到期那一刻還算有，比較嚴格），而且還沒全部清除。</summary>
            private bool HoldsNisi(int slot)
                => _now < _nisiCleared && _nisi.Any(nisi => nisi.Slot == slot && nisi.From <= _now + 1e-9 && _now <= nisi.Until + 1e-9);

            // ── 綁定在首領出招上的項目（AddAnchored、RunAnchoredBefore、ScheduleAnchoredAfter、RunAnchored）──

            private void AddAnchored(int token, double at, IncomingAnchor anchor, Action run)
            {
                if (TeaIncomingChoice.SkippedByCut(at, 0))
                    return;
                var item = new Anchored { At = _zero + at, Offset = anchor.Offset, Token = token, Run = run };
                if (!_anchors.TryGetValue(anchor.Hit, out var list))
                    _anchors[anchor.Hit] = list = new List<Anchored>();
                list.Add(item);
                Schedule(_zero + at, PlanPriority, () =>
                {
                    if (_token != token)
                        return;
                    if (anchor.Offset <= 0)
                    {
                        RunAnchored(item);
                        return;
                    }
                    if (_hits.Count >= anchor.Hit)
                    {
                        if (item.State == Waiting)
                            RunAnchored(item);
                        return;
                    }
                    Schedule(_now + AnchorTolerance, PlanPriority, () =>
                    {
                        if (item.State == Waiting)
                            RunAnchored(item);
                    });
                });
            }

            private void RunAnchoredBefore(int hit)
            {
                if (!_anchors.TryGetValue(hit, out var list))
                    return;
                foreach (var item in list.ToList())
                    if (item.Offset <= 0 && Math.Abs(item.At - item.Offset - _now) <= AnchorTolerance)
                        RunAnchored(item);
            }

            private void ScheduleAnchoredAfter(int hit, double first)
            {
                if (!_anchors.TryGetValue(hit, out var list))
                    return;
                foreach (var item in list)
                {
                    if (item.Offset <= 0 || Math.Abs(item.At - item.Offset - first) > AnchorTolerance || item.State != Waiting)
                        continue;
                    item.State = Scheduled;
                    var target = item;
                    Schedule(first + item.Offset, PlanPriority, () => RunAnchored(target));
                }
            }

            private void RunAnchored(Anchored item)
            {
                if (_token != item.Token || item.State == Done)
                    return;
                item.State = Done;
                item.Run();
            }

            // ── 狀態 ──

            private void SetStatus(int target, ushort status, int source, double seconds, bool shield)
            {
                var list = _statuses[target];
                list.RemoveAll(entry => entry.Status == status && entry.Source == source);
                list.Add(new Entry { Status = status, Source = source, Until = seconds > 0 ? _now + seconds : double.PositiveInfinity, Shield = shield });
                // 同一個減傷不疊加（ApplyIncomingOverwrites）：減傷表裡、不是護盾的狀態，別人施放的同一個狀態被蓋掉。
                if (!shield && TeaIncomingData.Mitigations.ContainsKey(status))
                    list.RemoveAll(entry => entry.Status == status && entry.Source != source);
            }

            private bool HasPair(int target, ushort status, int source)
                => _statuses.TryGetValue(target, out var list) && list.Any(entry => entry.Status == status && entry.Source == source && entry.Until > _now);

            private List<ushort> Ids(int target)
                => _statuses[target].Where(entry => entry.Until > _now).Select(entry => entry.Status).Distinct().ToList();

            /// <summary>身上有無敵或保命狀態（減傷表的 Special）。</summary>
            private bool Protected(int slot)
                => Ids(slot).Any(id => TeaIncomingData.Mitigations.TryGetValue(id, out var entry) && entry.Special != MitigationSpecial.None);

            private List<ushort> BossStatuses(TeaSurvivalBoss boss)
            {
                switch (boss)
                {
                    case TeaSurvivalBoss.Main:
                        return Ids(-1);
                    case TeaSurvivalBoss.SecondShared:
                        return Ids(-1).Union(Ids(-2)).ToList();
                    case TeaSurvivalBoss.Second:
                        return Ids(-2);
                    default:
                        return new List<ushort>();
                }
            }

            private bool SecondBossPresent()
            {
                var from = _script.SecondBossFrom;
                var until = _script.SecondBossUntil;
                if (double.IsNaN(from) || double.IsNaN(until))
                    return false;
                var at = _now - _zero;
                return at >= from && at < until;
            }

            private void Restore(int slot, double amount) => _hp[slot] = Math.Min(_max[slot], _hp[slot] + amount);

            // ── 排程（同一刻依優先與先後）──

            private void Schedule(double at, int priority, Action run)
            {
                var item = new Item { At = Math.Max(at, _now), Priority = priority, Sequence = _sequence++, Run = run };
                _heap.Add(item);
                var index = _heap.Count - 1;
                while (index > 0)
                {
                    var parent = (index - 1) / 2;
                    if (!Before(_heap[index], _heap[parent]))
                        break;
                    var swap = _heap[index];
                    _heap[index] = _heap[parent];
                    _heap[parent] = swap;
                    index = parent;
                }
            }

            private Item Pop()
            {
                var top = _heap[0];
                var last = _heap[_heap.Count - 1];
                _heap.RemoveAt(_heap.Count - 1);
                if (_heap.Count == 0)
                    return top;
                _heap[0] = last;
                var index = 0;
                while (true)
                {
                    var left = index * 2 + 1;
                    var right = left + 1;
                    var smallest = index;
                    if (left < _heap.Count && Before(_heap[left], _heap[smallest]))
                        smallest = left;
                    if (right < _heap.Count && Before(_heap[right], _heap[smallest]))
                        smallest = right;
                    if (smallest == index)
                        break;
                    var swap = _heap[index];
                    _heap[index] = _heap[smallest];
                    _heap[smallest] = swap;
                    index = smallest;
                }
                return top;
            }

            private static bool Before(Item a, Item b)
            {
                if (a.At != b.At)
                    return a.At < b.At;
                if (a.Priority != b.Priority)
                    return a.Priority < b.Priority;
                return a.Sequence < b.Sequence;
            }
        }
    }
}
