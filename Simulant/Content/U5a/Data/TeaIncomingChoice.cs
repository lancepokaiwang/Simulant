// 繁中服分支新增（2026-12-19）：絕亞首領傷害（P1）的選項與段落的純邏輯（不依賴遊戲，單元測試直接連結這個檔）。
// 「假隊友配置」選項的文字、配置的挑選、P1 兩段（P1A／P1B）的選擇與起點之前的計畫要略過多少秒。
// 設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md。
// 繁中服分支（2026-12-19）：延伸到 P2～P4（docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md）。段落多了 P2、P3、P4，
// SegmentZero／SegmentLabel／SegmentData 原本是二選一的三元運算式（新段落會拿到 P1A 的資料），改成涵蓋五段的 switch。
// 繁中服分支（2026-12-19，審查修正）：起點之前略過的判斷（SkippedByCut）抽出來給執行時與測試共用；
// 只放圖示的狀態（團輔、持續回復）放之前要留空的狀態槽（IsIconOnlyStatus、PlaceIconStatus）。
// 繁中服分支（2026-12-19）：P2～P4 執行時共用的純邏輯（TeaPreset.Incoming.cs 用）：零點時已生效的狀態接續上一段時不重放
// （ReplayCarried、PlaceCarried）、分攤人數（ShareCount）、第二個首領的計畫對象（SecondBossSharesPlan）、非最終審判的持續傷害（NisiDotDamage）。
// 繁中服分支（2026-12-19，審查修正）：P3 任何一隻敵人都讀合併的首領方計畫（AnyEnemySharesPlan）；零點時已生效的狀態，這一輪放過、
// 照持續時間還沒到期的不補（打破的護盾不會被補成滿的，PlaceCarried、PlacedUntil、CarriedOnlyIfMissing）；持續傷害以狀態為唯一依據（DotHeld）。
// 繁中服分支（2026-12-19，P2 審查修正）：招式的比例先查階段專用的（TryGetAbility、TeaIncomingData.SegmentAbilities：超級跳躍在 P2 由非坦克引導，
// 坦克值不能借 P3 坦克引導的量）。拿掉 HelperReadsBothBosses：P2 看不見的輔助角色只讀殘暴正義號身上的〔FF Logs 驗證，見 TeaPreset.IncomingHit〕。
// 繁中服分支（2026-12-20，整合；離線存活推算 TeaIncomingSurvival 找到的問題）：出招前的血量（FindHpCheckpoint、HpCheckpointFraction、
// HpCheckpointHealer、HpCheckpointTopUp）。模擬的分配（號碼、判決、分工）是隨機的，紀錄的治療補的是「那一場」被打的人；模擬裡被打的是別人時，
// 被打的人補不滿，下一個全體攻擊（P3 淨化射線：非坦克未減傷約 0.9 倍血量，15 場結算前幾乎都滿血）就死（配置 B、C、D 的 P3 在部分號碼下，全程時再連帶到 P4）。
// 繁中服分支（2026-12-20，最終審查修正）：練習者造成的缺口（TracksShortfall、PracticeOwes、PlannedStatusIds、PlannedDealt、ShortfallAfterHit、
// ShortfallAfterPlannedHeal、ShortfallAfterPracticeHeal、NormalizeShortfall、HpCheckpointTopUp 的 5 個參數版）。出招前的血量原本把被打到的人一律補到
// 紀錄的比例，連練習者沒開減傷、沒上盾、沒補血多掉的血也補回來（也會補練習者本人），違反使用者的規則「保底只擋模擬或資料錯誤；沒補血、沒減傷、
// 沒進分攤照樣死」。改成只補模擬造成的缺口，練習者造成的不補。示範模式與重播不算（替身照紀錄放），行為不變。〔自訂〕
using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U5a.Data
{
    /// <summary>「假隊友配置」選項的值：自動（依練習者的職業）或指定 A～E。</summary>
    internal enum TeaIncomingLineupChoice
    {
        Auto,
        A,
        B,
        C,
        D,
        E,
    }

    /// <summary>
    /// 絕亞首領傷害的段落：P1A 開怪 → 限制器減檔（零點＝開怪），P1B 限制器減檔 → P2（零點＝限制器減檔第一個點名，P1 時間 <see cref="TeaP1Data.LimitCutAt"/>），
    /// P2、P3、P4 各是一整個階段（零點＝該階段預設的零點）。各段各自數出招、各自綁定計畫（同絕伊甸的階段，見 TeaLineup）。
    /// </summary>
    internal enum TeaIncomingSegment
    {
        P1A,
        P1B,
        P2,
        P3,
        P4,
    }

    internal static class TeaIncomingChoice
    {
        /// <summary>
        /// 職業簡稱（臺灣繁體，ClassJob 編號為索引）。內容同 Simulation/Runtime/SimPartyNames 的繁中表（那個檔依賴遊戲資料，單元測試連結不到，所以另抄一份）。
        /// </summary>
        private static readonly string[] JobNames =
        {
            "冒險者", "劍術", "格鬥", "斧術", "槍術", "弓箭", "幻術", "咒術", "刻木", "鍛鐵", "鑄甲", "雕金", "製革", "裁衣", "鍊金", "烹調",
            "採礦", "園藝", "捕魚", "騎士", "武僧", "戰士", "龍騎", "詩人", "白魔", "黑魔", "秘術", "召喚", "學者", "雙劍", "忍者", "機工",
            "暗騎", "占星", "武士", "赤魔", "青魔", "絕槍", "舞者", "奪魂", "賢者", "毒蛇", "繪靈",
        };

        /// <summary>職業簡稱；表裡沒有的寫「職業 編號」。</summary>
        internal static string JobName(uint job)
            => job < JobNames.Length ? JobNames[job] : FormattableString.Invariant($"職業 {job}");

        /// <summary>選項裡一組配置的文字，例如「A：暗騎 戰士／占星 賢者／武士 奪魂 舞者 赤魔」（坦克／補師／DPS，照位置 MT ST H1 H2 D1～D4）。</summary>
        internal static string LineupLabel(TeaLineup lineup)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            string Names(int from, int count) => string.Join(" ", lineup.Jobs.Skip(from).Take(count).Select(JobName));
            return lineup.Name + "：" + Names(0, 2) + "／" + Names(2, 2) + "／" + Names(4, 4);
        }

        /// <summary>「自動」那一項的文字。</summary>
        internal const string AutoLabel = "自動（依你的職業）";

        /// <summary>選項裡這個值的文字：自動是 <see cref="AutoLabel"/>，A～E 是那一組的 <see cref="LineupLabel"/>（資料裡沒有那一組時只寫名稱）。</summary>
        internal static string ChoiceLabel(TeaLineup[] lineups, TeaIncomingLineupChoice choice)
        {
            if (choice == TeaIncomingLineupChoice.Auto)
                return AutoLabel;
            var lineup = TeaLineups.Find(lineups, choice.ToString());
            return lineup == null ? choice + "（沒有資料）" : LineupLabel(lineup);
        }

        /// <summary>
        /// 這一輪用哪一組：指定 A～E 時用那一組（資料裡沒有時退回自動）；自動時照 <see cref="TeaLineups.Auto"/>（練習位置的職業相同的第一組，否則第一組）。
        /// </summary>
        internal static TeaLineup Resolve(TeaLineup[] lineups, TeaIncomingLineupChoice choice, int slot, uint job)
        {
            if (lineups == null || lineups.Length == 0)
                throw new ArgumentException("沒有任何假隊友配置。", nameof(lineups));
            if (choice != TeaIncomingLineupChoice.Auto)
            {
                var named = TeaLineups.Find(lineups, choice.ToString());
                if (named != null)
                    return named;
            }
            return TeaLineups.Auto(lineups, slot, job);
        }

        /// <summary>段落的零點：P1A、P1B 是 P1 時間（P1B＝限制器減檔），P2～P4 是 0（以開始這一段的階段預設的 Origin 為零點）。</summary>
        internal static double SegmentZero(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return 0;
                case TeaIncomingSegment.P1B:
                    return TeaP1Data.LimitCutAt;
                case TeaIncomingSegment.P2:
                case TeaIncomingSegment.P3:
                case TeaIncomingSegment.P4:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>P1 時間 p1Time 屬於哪一段（限制器減檔第一個點名之前是 P1A，之後是 P1B）。</summary>
        internal static TeaIncomingSegment SegmentAt(double p1Time)
            => p1Time < TeaP1Data.LimitCutAt - 1e-6 ? TeaIncomingSegment.P1A : TeaIncomingSegment.P1B;

        /// <summary>
        /// 從段落中途開始（「從哪裡開始」選了後面的段落，起點 p1Start）時，這一段計畫裡起點之前要略過的秒數（段落的時間）。
        /// p1Start 是呼叫者的時間軸秒數：P1A、P1B 是 P1 時間，P2～P4 是該階段的時間（零點 0，所以略過的秒數就是起點）。
        /// 這些機制不會發生，計畫裡在那之前的減傷、治療也不放，否則會在開始那一刻一次全部放出來（同絕伊甸重播接續的 SeekCut）。〔自訂〕
        /// </summary>
        internal static double Cut(TeaIncomingSegment segment, double p1Start)
            => Math.Max(0, p1Start - SegmentZero(segment));

        /// <summary>計畫裡 at 秒（段落的時間）的項目在起點 cut（<see cref="Cut"/>）之前、要略過。執行時排程與綁定項目都用這個判斷。</summary>
        internal static bool SkippedByCut(double at, double cut) => at < cut;

        /// <summary>
        /// 只放圖示的狀態（團輔、持續回復）放上去時至少要留幾格空的狀態槽。遊戲的狀態表前 30 格滿了，模擬再加狀態會丟例外
        /// （Character.SetStatus），機制的減益與真正的減傷、護盾就放不上去。審查時算過計畫裡同一個人同時最多 20 個狀態（其中 8 個是圖示）。〔自訂〕
        /// </summary>
        internal const int IconStatusMinFreeSlots = 6;

        /// <summary>這個狀態在計畫裡只放圖示（團輔或持續回復，不影響傷害）。</summary>
        internal static bool IsIconOnlyStatus(ushort status)
            => TeaIncomingData.RaidBuffStatuses.Contains(status) || TeaIncomingData.RegenStatuses.Contains(status);

        /// <summary>
        /// 只放圖示的狀態要不要放：同一來源的同一個狀態已經在身上（refresh）時只是刷新、不佔新的格子，照放；
        /// 否則空的狀態槽（前 30 格）至少要有 <see cref="IconStatusMinFreeSlots"/> 格才放。
        /// </summary>
        internal static bool PlaceIconStatus(int freeSlots, bool refresh) => refresh || freeSlots >= IconStatusMinFreeSlots;

        /// <summary>
        /// 零點時已生效的狀態（carried：計畫的前 <see cref="TeaIncomingData.CarriedCount"/> 項，At 0，上一段留下來的）要不要照放。
        /// 單獨練習這一段、從頭開始（不是接續上一段，起點 0）時照放：上一段沒有跑，身上沒有這些狀態。
        /// 接續上一段（continuing：全程換階段、P1A → P1B）時不照放：上一段的計畫已經放過，再放一次會把剩餘的護盾重設成滿的
        /// （ShieldLedger.Add 覆寫剩餘量），只補上一段沒放到的（見 <see cref="CarriedOnlyIfMissing"/>、<see cref="PlaceCarried"/>）。
        /// 從中途開始（起點 cut ＞ 0）時零點在起點之前，照 <see cref="SkippedByCut"/> 略過（同其他起點之前的項目），這裡也回傳 false。〔自訂〕
        /// </summary>
        internal static bool ReplayCarried(bool continuing, double cut) => !continuing && !SkippedByCut(0, cut);

        /// <summary>
        /// 計畫的第 index 項（狀態）是不是「只補上一段沒放到的」（<see cref="PlaceCarried"/>）：前 carried 項（零點時已生效的）
        /// 而且這一段不照放（replay＝<see cref="ReplayCarried"/> 為 false）時是；其他照一般的項目放。ScheduleIncomingPlan 用。
        /// </summary>
        internal static bool CarriedOnlyIfMissing(int index, int carried, bool replay) => index < carried && !replay;

        /// <summary>
        /// 一項「只補上一段沒放到的」零點時已生效的狀態要不要放（接續上一段時，見 <see cref="CarriedOnlyIfMissing"/>）。
        /// present：目標身上還有同一來源的同一個狀態（上一段放的還在）→ 不放。
        /// placedUntil：這一輪的計畫最後一次放同一目標、同一來源、同一個狀態時，照持續時間算的到期時間（排程器秒數；沒放過是負無限大，
        /// 見 <see cref="PlacedUntil"/>）。身上沒有、但照持續時間還沒到期（placedUntil ＞ now）→ 也不放：那是同一次施放，在模擬裡被打破了
        /// （護盾被傷害吃光、BreakShields 移除）或被別人的同一個減傷蓋掉（ApplyIncomingOverwrites），補上去會把打破的護盾補成滿的
        /// （比紀錄多出護盾），或讓被蓋掉的減傷反過來蓋掉別人的。結果也不會因為同一刻先結算招式還是先換段而不同。
        /// 沒放過、或放過但已經到期 → 補：上一段沒放到的情況〔FF Logs〕：模擬的上一段比紀錄短，後面的計畫被截掉（P1A 的最後幾秒）；
        /// 從上一段中途開始而略過；段尾對齊時沒收的項目（P3 的護盾）；模擬的上一段比紀錄長，那一次已經到期。〔自訂〕
        /// 繁中服分支（2026-12-19，審查修正）：原本只看 present，模擬裡已經打破的護盾會在換段時被補成滿的。
        /// </summary>
        internal static bool PlaceCarried(bool present, double placedUntil, double now) => !present && !(placedUntil > now);

        /// <summary>計畫在 now 放一個持續 seconds 秒的狀態，照持續時間算的到期時間（給 <see cref="PlaceCarried"/>）；0 秒是常駐（正無限大）。</summary>
        internal static double PlacedUntil(double now, double seconds) => seconds > 0 ? now + seconds : double.PositiveInfinity;

        /// <summary>
        /// 一招首領傷害每人分幾份：呼叫端標 shared，或招式在 <see cref="TeaIncomingData.SharedAbilities"/> 裡（資料的比例是一個人單吃的量，
        /// 忘了標 shared 時每人會吃到整份，例如株連約 10 倍血量）時，照被打到的活人數 aliveHit 分；sharers（同一個分攤裡活著的人，
        /// 含失誤另外處罰、不扣首領傷害的人，0＝沒有給）比 aliveHit 多時用 sharers（失誤的人也站在分攤裡，一樣分走一份）。一般招式 1。至少 1。
        /// </summary>
        internal static int ShareCount(uint abilityId, bool shared, int aliveHit, int sharers = 0)
            => shared || TeaIncomingData.SharedAbilities.Contains(abilityId) ? Math.Max(1, Math.Max(aliveHit, sharers)) : 1;

        /// <summary>
        /// 第二個首領和主要首領共用計畫裡首領方的減傷（Target −1）嗎（第二個首領出招時兩隻身上的都算）。
        /// 產生器的首領對象（SEG_ENEMY）：P1 把活水、手、人偶、龍捲、巡航驅逐者都合併成 −1，P3 把殘暴正義號、巡航驅逐者、真心合併進 −1〔自訂〕，
        /// 所以是 true；P2 的殘暴正義號是 −1、巡航驅逐者是自己的 −2（殘暴正義號身上的雪仇不減輕巡航驅逐者的招式），是 false。P4 沒有第二個首領。
        /// P3 的第二個首領只有一個位子不夠用（殘暴正義號與巡航驅逐者都會出招），P3 其他敵人見 <see cref="AnyEnemySharesPlan"/>。
        /// </summary>
        internal static bool SecondBossSharesPlan(TeaIncomingSegment segment) => segment != TeaIncomingSegment.P2;

        /// <summary>
        /// 這一段任何一隻敵人（不只主要首領與第二個首領）出招時，都讀計畫裡首領方的減傷（Target −1，放在主要首領身上）加上它自己身上的嗎。
        /// 只有 P3：產生器的 SEG_ENEMY 把至尊亞歷山大、殘暴正義號、巡航驅逐者、真心都合併成 −1〔自訂〕，驗證看不見的輔助角色的傷害時也用四隻的聯集；
        /// 時間停止時殘暴正義號（大火炎放射）與巡航驅逐者（阿爾法之劍）輪流出手（時空潛行、次元斷絕也都有它們的招式），第二個首領只有一個位子，不夠用。
        /// P1 照舊（龍捲、人偶只讀它自己身上的，P1 的行為不變）；P2 的巡航驅逐者有自己的 −2；P4 只有一隻。
        /// 繁中服分支（2026-12-19，審查修正）。
        /// </summary>
        internal static bool AnyEnemySharesPlan(TeaIncomingSegment segment) => segment == TeaIncomingSegment.P3;

        /// <summary>
        /// segment 這一段的 abilityId 這一招的比例：先查階段專用的 <see cref="TeaIncomingData.SegmentAbilities"/>，沒有時用招式表
        /// <see cref="TeaIncomingData.Abilities"/>；兩邊都沒有（只有失誤才會打到、0 傷害的招式）時回傳 false。
        /// 招式表合併各階段的樣本；某一階段一邊（坦克或非坦克）沒有自己的樣本時，招式表那一邊的值來自別的階段，那一階段另有專用的比例
        /// （超級跳躍：〔FF Logs〕P2 只有非坦克被跳，招式表的坦克值全部來自 P3 的坦克引導，P2 的坦克值改照非坦克推論〔推論〕）。
        /// 繁中服分支（2026-12-19，P2 審查修正）。
        /// </summary>
        internal static bool TryGetAbility(TeaIncomingSegment segment, uint abilityId, out IncomingAbility ability)
        {
            if (TeaIncomingData.SegmentAbilities.TryGetValue(segment, out var overrides) && overrides.TryGetValue(abilityId, out ability))
                return true;
            return TeaIncomingData.Abilities.TryGetValue(abilityId, out ability);
        }

        /// <summary>模擬的一招和紀錄的同一招相差在這麼多秒內才算同一下（取最近的一下）〔自訂〕。P2～P4 的時間軸照紀錄的秒數排（P3 核對過，差約 0.3 秒內）。</summary>
        internal const double HpCheckpointWindow = 2.0;

        /// <summary>
        /// 出招前的血量：list（TeaIncomingData.HpCheckpoints，依時間排序）裡和 ability 同一招、段落時間和 at 最接近而且相差不超過
        /// <see cref="HpCheckpointWindow"/> 秒的那一下；沒有時 null（P1、資料裡沒有這一招、紀錄那一場沒打到）。
        /// </summary>
        internal static TeaHpCheckpoint? FindHpCheckpoint(TeaHpCheckpoint[] list, uint ability, double at)
        {
            if (list == null)
                return null;
            TeaHpCheckpoint? best = null;
            var bestGap = double.MaxValue;
            foreach (var checkpoint in list)
            {
                if (checkpoint.Ability != ability)
                    continue;
                var gap = Math.Abs(checkpoint.At - at);
                if (gap <= HpCheckpointWindow && gap < bestGap)
                {
                    best = checkpoint;
                    bestGap = gap;
                }
            }
            return best;
        }

        /// <summary>
        /// slot 被這一下打到之前要有的血量比例：坦克（位置 0、1）用 Tank、其他用 NonTank；紀錄那一下沒有打到這一類（NaN）時用另一類的，
        /// 兩類都沒有時 NaN（不補）。
        /// </summary>
        internal static double HpCheckpointFraction(TeaHpCheckpoint checkpoint, int slot)
        {
            var own = slot == 0 || slot == 1 ? checkpoint.Tank : checkpoint.NonTank;
            var other = slot == 0 || slot == 1 ? checkpoint.NonTank : checkpoint.Tank;
            return double.IsNaN(own) ? other : own;
        }

        /// <summary>
        /// 出招前補 slot 的假補師：MT、H1、D1、D3（位置 0、2、4、6）由 H1（2）補，ST、H2、D2、D4 由 H2（3）補〔自訂，同絕伊甸的兩組〕。
        /// 這位補師陣亡、或是練習者本人（不是示範模式，IncomingTopUp.Acts）時不補：你練補師時，你那一組要自己補。
        /// </summary>
        internal static int HpCheckpointHealer(int slot) => slot % 2 == 0 ? 2 : 3;

        /// <summary>出招前要補多少：補到 fraction × maxHp（四捨五入），已經有這麼多（或 fraction 是 NaN）時 0。只補不扣。</summary>
        internal static double HpCheckpointTopUp(double hp, double maxHp, double fraction)
        {
            if (double.IsNaN(fraction) || maxHp <= 0)
                return 0;
            var target = Math.Round(Math.Min(1, Math.Max(0, fraction)) * maxHp);
            return Math.Max(0, target - hp);
        }

        // ── 練習者造成的缺口（繁中服分支，2026-12-20，最終審查修正；見檔頭）──
        // 缺口（shortfall）＝「練習者那個位置照紀錄做時，這個人會有的血量」−「實際血量」，每個人一個，執行時由 TeaPreset.Incoming.cs 記：
        // - 首領的一招打到人：加上「實際扣的 − 照紀錄做會扣的」（ShortfallAfterHit）。照紀錄做＝這個人與首領身上只有練習者放的狀態換成
        //   紀錄裡那個位置這時應該在的（PlannedStatusIds），練習者的護盾換成紀錄的護盾（PlannedDealt）。你做得比紀錄好時是負的。
        // - 紀錄裡練習者那個位置的一筆治療（不代放）：照紀錄做的那個世界補到的量算進缺口（ShortfallAfterPlannedHeal）；
        //   練習者自己補的從缺口扣掉（ShortfallAfterPracticeHeal，比紀錄先補也不會被算成沒補）。
        // - 別人的治療（假補師、坦克補滿、出招前的血量）兩個世界都有：缺口不超過實際的缺血就夠了（NormalizeShortfall，見說明）。
        // - 出招前的血量補到「紀錄的比例 − 缺口」（HpCheckpointTopUp 的 5 個參數版）。
        // 沒算進去的（對練習者寬鬆）：持續傷害、機制失誤的處罰、首領傷害以外的扣血；綁定在出招上的項目照紀錄的時間算。

        /// <summary>要不要算練習者造成的缺口：非示範（示範模式由替身照紀錄放，沒有練習者的失誤）、不是重播（重播的那一格由替身重現，練習者的治療不經過掛鉤）。</summary>
        internal static bool TracksShortfall(bool demo, bool replay) => !demo && !replay;

        /// <summary>
        /// 紀錄裡練習者那個位置的這個狀態算不算練習者該放的：練習者的職業和紀錄那個位置相同時都算；不同時只算職能技能
        /// （鐵壁、雪仇、牽制、昏亂，同示範替身職業不同時的規則 IncomingPlan.RoleActionStatuses）。職業不同時紀錄的治療也不算（呼叫端）。
        /// </summary>
        internal static bool PracticeOwes(ushort status, bool jobMatches)
            => jobMatches || Array.IndexOf(IncomingPlan.RoleActionStatuses, status) >= 0;

        /// <summary>
        /// 練習者那個位置照紀錄做時，目標（或首領）身上的狀態編號：實際的（ids；pairs 是狀態與施放者）去掉只有練習者（practiceId）放的
        /// （別人也放了同一個的照留；沒有施放者、當作在身上的狀態照留），再加上紀錄裡那個位置這時應該在的（planned）。
        /// 練習者放了紀錄以外的減傷時拿掉、換成紀錄那一份比：放得比紀錄多不會被算成缺口，放得少才會。
        /// </summary>
        internal static HashSet<ushort> PlannedStatusIds(IEnumerable<ushort> ids, IEnumerable<(ushort Status, uint Source)> pairs, uint practiceId,
            IEnumerable<ushort> planned)
        {
            var fromOthers = new HashSet<ushort>();
            var fromPractice = new HashSet<ushort>();
            foreach (var pair in pairs)
                (pair.Source == practiceId ? fromPractice : fromOthers).Add(pair.Status);
            var result = new HashSet<ushort>(ids.Where(id => fromOthers.Contains(id) || !fromPractice.Contains(id)));
            result.UnionWith(planned);
            return result;
        }

        /// <summary>
        /// 練習者那個位置照紀錄做時這一下會扣多少：raw × plannedMultiplier（照紀錄做的減傷乘數，無敵是 0），先由別人的護盾吸收
        /// （absorbedOthers：這一下別人的護盾實際吸收的量；實際有剩下傷害時別人的護盾已經全部打破，容量就是這個量），
        /// 再由紀錄裡練習者的護盾（plannedShield：照紀錄做的那個世界還剩的量）吸收；plannedShieldUsed 是紀錄的護盾這一下用掉的量。
        /// </summary>
        internal static double PlannedDealt(double raw, double plannedMultiplier, double absorbedOthers, double plannedShield, out double plannedShieldUsed)
        {
            var afterOthers = Math.Max(0, raw * Math.Max(0, plannedMultiplier) - Math.Max(0, absorbedOthers));
            plannedShieldUsed = Math.Min(Math.Max(0, plannedShield), afterOthers);
            return afterOthers - plannedShieldUsed;
        }

        /// <summary>一招打到之後的缺口：加上 dealt（實際扣的）− plannedDealt（照紀錄做會扣的，<see cref="PlannedDealt"/>），hp 是扣完的血量（陣亡是 0）。</summary>
        internal static double ShortfallAfterHit(double shortfall, double dealt, double plannedDealt, double hp, double maxHp)
            => NormalizeShortfall(shortfall + dealt - plannedDealt, hp, maxHp);

        /// <summary>
        /// 紀錄裡練習者那個位置的一筆治療（amount，已換成這個人的血量單位）：照紀錄做的那個世界補到 min(amount, 那個世界的缺血)，
        /// 實際沒有補（不代放），缺口加上這個量。hp 是現在的實際血量。
        /// </summary>
        internal static double ShortfallAfterPlannedHeal(double shortfall, double amount, double hp, double maxHp)
        {
            var missing = Math.Max(0, maxHp - hp);
            var plannedMissing = Math.Max(0, missing - shortfall);
            return NormalizeShortfall(shortfall + Math.Min(Math.Max(0, amount), plannedMissing), hp, maxHp);
        }

        /// <summary>
        /// 練習者自己補的一筆（hp 是補之前的血量）：實際補到的 min(amount, 缺血) 從缺口扣掉。可以變成負的：比紀錄先補時，
        /// 之後紀錄的那一筆（<see cref="ShortfallAfterPlannedHeal"/>）再加回來，結果是 0，不會被算成沒補。
        /// </summary>
        internal static double ShortfallAfterPracticeHeal(double shortfall, double amount, double hp, double maxHp)
        {
            var healed = Math.Min(Math.Max(0, amount), Math.Max(0, maxHp - hp));
            return NormalizeShortfall(shortfall - healed, hp + healed, maxHp);
        }

        /// <summary>
        /// 缺口的範圍：不超過實際的缺血、不低於 −hp（照紀錄做的血量不低於 0）；實際滿血或陣亡時 0。
        /// 別人的治療兩個世界都有：照紀錄做的那個世界缺得比較少，同一筆治療在那邊溢出、在實際這邊補到的部分剛好讓缺口變小，
        /// 結果等於「缺口不超過補完之後的實際缺血」，所以不必逐筆記別人的治療（缺口為正時是精確的；為負時滿血就歸零，近似）。
        /// </summary>
        internal static double NormalizeShortfall(double shortfall, double hp, double maxHp)
        {
            if (hp <= 0 || maxHp <= 0 || hp >= maxHp || double.IsNaN(shortfall))
                return 0;
            return Math.Max(-hp, Math.Min(maxHp - hp, shortfall));
        }

        /// <summary>
        /// 出招前要補多少，練習者造成的缺口不補：照紀錄做的血量是 hp + shortfall，兩個世界都補到 fraction × maxHp（四捨五入），
        /// 實際補的量是 fraction × maxHp − max(hp, 照紀錄做的血量)（缺口為正時少補那麼多；為負時照一般補）。
        /// newShortfall 是補完之後的缺口。shortfall 是 0 時同 3 個參數的版本；fraction 是 NaN 時不補、缺口不變。
        /// </summary>
        internal static double HpCheckpointTopUp(double hp, double maxHp, double fraction, double shortfall, out double newShortfall)
        {
            newShortfall = shortfall;
            if (double.IsNaN(fraction) || maxHp <= 0)
                return 0;
            shortfall = NormalizeShortfall(shortfall, hp, maxHp);
            var target = Math.Round(Math.Min(1, Math.Max(0, fraction)) * maxHp);
            var planned = hp + shortfall;
            var amount = Math.Max(0, target - Math.Max(hp, planned));
            newShortfall = NormalizeShortfall(Math.Max(planned, target) - (hp + amount), hp + amount, maxHp);
            return amount;
        }

        /// <summary>持續傷害每一跳的間隔（秒）。〔FF Logs〕非最終審判的持續傷害每 3 秒一跳。</summary>
        internal const double DotInterval = 3.0;

        /// <summary>
        /// 持續傷害這一跳還要不要扣：holds 是讓它持續的狀態（例如非判決 α～δ，任一個在身上就算），has(狀態) 是目標身上有沒有。
        /// 狀態是唯一的依據：自然到期、傳給別人、被清除時下一跳就停，呼叫端不必在每一種移除路徑上呼叫 StopIncomingDot。
        /// holds 是空的或 null 時不檢查（只靠 StopIncomingDot 停）。繁中服分支（2026-12-19，審查修正）。
        /// </summary>
        internal static bool DotHeld(ushort[] holds, Func<ushort, bool> has)
            => holds == null || holds.Length == 0 || holds.Any(has);

        /// <summary>
        /// 非最終審判（P2）的持續傷害每一跳的量：坦克（位置 0、1）<c>NisiDot.Tank</c>、其他 <c>NisiDot.NonTank</c> × 目標血量上限。
        /// 這是已經減傷後的實際量（FF Logs 每一跳的中位數坦克 680、非坦克 676），執行時不再套減傷表，只讓護盾吸收（見 TeaIncomingData.NisiDot）。
        /// </summary>
        internal static double NisiDotDamage(int slot, double maxHp)
            => (slot == 0 || slot == 1 ? TeaIncomingData.NisiDot.Tank : TeaIncomingData.NisiDot.NonTank) * maxHp;

        /// <summary>日誌用的段落名稱。</summary>
        internal static string SegmentLabel(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return "P1A（開怪 → 限制器減檔）";
                case TeaIncomingSegment.P1B:
                    return "P1B（限制器減檔 → P2）";
                case TeaIncomingSegment.P2:
                    return "P2（殘暴正義號與巡航驅逐者）";
                case TeaIncomingSegment.P3:
                    return "P3（至尊亞歷山大）";
                case TeaIncomingSegment.P4:
                    return "P4（完美亞歷山大）";
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>這一組配置的這一段資料。</summary>
        internal static Simulant.Content.U7a.Data.IncomingPhase SegmentData(TeaLineup lineup, TeaIncomingSegment segment)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return lineup.P1A;
                case TeaIncomingSegment.P1B:
                    return lineup.P1B;
                case TeaIncomingSegment.P2:
                    return lineup.P2;
                case TeaIncomingSegment.P3:
                    return lineup.P3;
                case TeaIncomingSegment.P4:
                    return lineup.P4;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }
    }
}
