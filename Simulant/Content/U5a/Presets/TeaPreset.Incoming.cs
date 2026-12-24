// 繁中服分支新增（2026-12-19）：絕 亞歷山大殲滅戰首領傷害（實驗性，先做 P1）的執行時元件。
// 照絕 光暗未來殲滅戰 U7a/Presets/U7aPreset.Incoming.cs 移植（護盾帳本、減傷相乘、出招計數與綁定、假隊友的狀態／演出／治療、坦克補滿、
// 護盾條、死亡說明、練習者治療量、同一個減傷不疊加、停止時清理），資料改讀 Data/TeaIncomingData.cs 與選到的那一組配置（TeaLineup）。
// 型別沿用 Simulant.Content.U7a.Data 的 IncomingPhase／IncomingAbility／PlannedStatus 等，純邏輯沿用 Simulation/Incoming。
// 設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md。
//
// 和絕 光暗未來殲滅戰不同的地方（繁中服分支，2026-12-19）：
// - 以「段落」為單位：P1A（開怪 → 限制器減檔）、P1B（限制器減檔 → P2），零點各自不同（TeaIncomingChoice.SegmentZero），
//   兩段各自數出招與綁定。絕 光暗未來殲滅戰的計畫一律從呼叫者的零點（Origin）排，這裡從段落的零點（IncomingState.Zero，排程器的絕對秒數）排。
// - 配置有五組（A～E），血量上限、職業、計畫都跟著選到的那一組；HpScale、示範替身的職業比對改讀那一組。
// - 不移植的：連鎖爆印銘刻的死刑那一組（IncomingBuster，絕 光暗未來殲滅戰 P1 專用）、光焰圓光的出血（IncomingBleed，絕 光暗未來殲滅戰 P1 專用）、
//   復樂園的隊友支援（WingSupportData，絕 光暗未來殲滅戰 P5 專用）、重播從段落接續的 SeekCut（絕 亞歷山大殲滅戰不支援重播接續；改用「從哪裡開始」的段落，見 Cut）。
// - 資料裡沒有的招式（只有失誤才會打到、0 傷害的招式，產生器不收）不扣血也不算出招，只在詳細日誌記一次（絕 光暗未來殲滅戰是記在模擬日誌）。
// - 被首領傷害打死時不經過 Kill 的「失誤致死關閉時中斷模擬」：血量歸零是真的被打死，不是機制失誤（同絕 光暗未來殲滅戰的 Kill，見 KillByIncoming）。
//
// 繁中服分支（2026-12-19，審查修正）：資料多了只放圖示的狀態（團輔、持續回復），P1 勾選首領傷害時也會放。圖示會佔遊戲的狀態槽
// （前 30 格滿了 Character.SetStatus 會丟例外，機制的減益與真正的減傷就放不上去），所以放圖示之前先看空格（PlayIncomingStatus、
// TeaIncomingChoice.PlaceIconStatus），不夠就略過那一筆（只記一次）。起點之前略過的判斷改用 TeaIncomingChoice.SkippedByCut（行為不變）。
//
// 繁中服分支（2026-12-19）：延伸到 P2～P4 與全程（docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md），這裡是各階段共用的部分：
// - 換段不中斷：各階段的 OnStop／階段結束改呼叫 StopIncomingOnEnd（串接在全程裡時不關，由 TeaFullRun.OnStop 最後關），
//   下一個階段在它第 0 秒的「設定：」節點呼叫 StartIncoming 換段落，護盾帳本、護盾條、假補師延續。
// - 零點時已生效的狀態（carried）：接續上一段時不重放（剩餘的護盾不會被重設成滿的），只補上一段沒放到的（TeaIncomingChoice.ReplayCarried、PlaceCarried）。
// - JudgeHits 從 TeaP1 搬來共用（多了 shared）；IncomingAutoAttack 給各階段的首領普攻；StartIncomingDot／StopIncomingDot 是非最終審判的持續傷害。
// - 分攤：招式在 SharedAbilities 裡時一定照人數分（TeaIncomingChoice.ShareCount），呼叫端忘了標 shared 也不會每人吃整份。
// - 第二個首領：P1A 的活水之手和主要首領共用計畫的 −1；P2 的巡航驅逐者有自己的 −2，只讀它自己身上的減傷（TeaIncomingChoice.SecondBossSharesPlan）。
// - 招式名稱先查 TeaIncomingData.Names（普攻在技能表沒有名稱，以前日誌寫「未命名_4978」）。
// 繁中服分支（2026-12-19，審查修正）：
// - P3 任何一隻敵人出招都讀主要首領身上的（合併的 −1）加上它自己身上的（TeaIncomingChoice.AnyEnemySharesPlan；第二個首領只有一個位子不夠用）。
// - 零點時已生效的狀態：這一輪的計畫放過、照持續時間還沒到期的也不補（模擬裡打破的護盾不會被補成滿的；IncomingState.PlacedStatuses）。
// - 持續傷害以狀態為唯一依據：開始時給讓它持續的狀態，每一跳先看身上還有沒有（TeaIncomingChoice.DotHeld）。
// - JudgeHits 的位置先去重（分攤人數不會多算）。
// 繁中服分支（2026-12-19，P2 首領傷害）：
// - IncomingAfterJudged：機制原本的處罰做完之後再扣首領傷害（分攤結束的回呼等，原本的處罰程式不動），分的人數含被處罰的人。
// 繁中服分支（2026-12-19，P2 審查修正）：
// - 招式的比例先查階段專用的（TeaIncomingChoice.TryGetAbility；超級跳躍在 P2 的坦克值不借 P3 坦克引導的量）。
// - P2 看不見的輔助角色打的（不給 source）照一般規則只讀主要首領（殘暴正義號）身上的，拿掉兩隻首領的聯集：
//   〔FF Logs〕衝擊波、衝擊雷、寒冰飛彈、地雷爆炸 281 筆的倍率，只看殘暴正義號 96.1% 在 ±0.03 以內、聯集 87.2%（產生器的 SEG_MAIN 也改了）。
// - 分攤的人數統一是「判定前在範圍內還活著的人」（JudgeHits 和 IncomingAfterJudged 相同；被處罰打死的人也分走一份）〔推論〕。
// - IncomingRunning：首領傷害實際在跑（開啟失敗時 IncomingMode 仍是 true，但不扣血、不放計畫），光子砲要不要補滿看它。
// 繁中服分支（2026-12-20，P3 審查修正）：
// - IncomingHitAdjusted：這一下是資料的幾倍（scale：正義衝擊狂潮第 n 下）、或當作目標身上有某個減傷（assumedStatus：
//   神聖審判時只靠容許期間算有坦克三級極限技的人）。刻意用不同的名稱，IncomingHit 的兩個多載維持 tea-inc 原本的參數
//   （其他分支照 6 個參數 IncomingHit(…, shared, sharers) 呼叫時意思不變，int 不會被當成 scale）；
//   JudgeHits 多一個 scale（時空潛行的超級跳躍，TeaP3Data.SuperJumpScale）。
// - P3 單獨從頭開始時，StartIncoming 提前到 BeforeMainTimeline（開場倒數期間），見 StartIncoming 的說明。
//   繁中服分支（2026-12-20，最終審查修正）：P2 單獨從頭開始時也一樣（TeaP2.BeforeMainTimeline）。
//
// 執行緒與鎖：同絕 光暗未來殲滅戰（見 U7aPreset.Incoming.cs 開頭的說明）。IncomingHit 與計畫播放在副本的排程執行緒；
// StatusApplied 的訂閱者只算護盾量並寫入帳本，不呼叫管理器；換段落時 token 加一，舊段落排好的動作看到 token 不同就不放。
// 繁中服分支（2026-12-20）：保底與責任歸屬（見 TeaIncomingDuty）。模擬隊員（含示範模式的替身）被首領傷害打死時，
// 只有「練習者照紀錄做好自己那一份也會死」才保底留 1 點血並記警告；差在練習者（沒補血、沒放減傷或護盾、沒進分攤）時照樣陣亡，
// 陣亡說明寫出照計畫的話還會剩多少血。練習者本人（非示範）照常會被打死。使用者 2026-12-20 決定。〔自訂〕
using Simulant.Content.U5a.Data;
using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using ActionRow = Lumina.Excel.Sheets.Action;
using CharacterEntity = Simulant.Core.Entity.Character;
using JobId = Simulant.Game.FFCS.Client.Game.Character.Job;
using StatusRow = Lumina.Excel.Sheets.Status;

namespace Simulant.Content.U5a.Presets
{
    internal abstract partial class TeaPreset
    {
        /// <summary>首領傷害（實驗性）。由最上層的預設決定，串接的子段落跟著最上層（同 DamageMode）；選項在 P1～P4 完整與全程（繁中服分支，2026-12-19：P2～P4 由各階段加上）。</summary>
        [SimOption(IsOptional = true)]
        public bool IncomingMode { get; set; }

        /// <summary>首領傷害的假隊友配置（自動或 A～E）。由最上層的預設決定。</summary>
        [SimOption(IsOptional = true)]
        public TeaIncomingLineupChoice IncomingLineup { get; set; }

        /// <summary>首領傷害是否開啟（由最上層決定，同 DamageActive）。</summary>
        protected bool IncomingActive => Root.IncomingMode;

        /// <summary>
        /// 首領傷害是否實際在跑：選項勾了、已經開始、而且沒有被關掉（<see cref="StartIncoming"/> 或換段落失敗時會整個關掉，這時 IncomingMode 仍是 true，
        /// 但不扣血、不放計畫裡的治療）。要靠計畫的治療補血的地方（光子砲之後不自動補滿）看這個，不看 IncomingActive。
        /// 繁中服分支（2026-12-19，P2 審查修正）。
        /// </summary>
        protected bool IncomingRunning => Incoming != null;

        protected static CheckBoxOption IncomingOption()
            => new CheckBoxOption(nameof(IncomingMode), "首領傷害（要自己開減傷，實驗性）", false,
                "勾選時，首領每一招照公開通關紀錄（FF Logs，7.3 版本）的數值扣隊員的血，減傷、護盾照狀態生效，血量歸零就陣亡。" +
                "假隊友照「假隊友配置」那一場的時間開減傷、上護盾、補血；你那個位置的減傷與治療要自己按（示範模式由替身照紀錄放）。" +
                "勾選時假隊友的職業與血量上限固定成那一場的值。P1～P4 都有資料，全程從 P1 一路扣到 P4（換階段時護盾與假補師延續）。" +
                "隊友的團輔（占卜、技巧舞步、神秘環等）照紀錄放，只有動作與狀態圖示，不影響傷害。" +
                // 繁中服分支（2026-12-20，最終審查修正與責任帳）：說明出招前的血量（和實戰不同）與失誤的後果。
                "和實戰不同：P2～P4 首領每一招打到人之前，被打到的人血量比紀錄那一場同一招結算前少時，假補師補到那個比例（模擬的點名、分工和紀錄不同，紀錄的治療常補到別人身上）；" +
                "你那個位置在紀錄裡的減傷、護盾、治療你沒做到（或做得比紀錄少）造成的缺口不補，隊員因此被打死就照樣陣亡，你練補師時你那一組也不補" +
                "（示範模式由替身照紀錄放，全部照補）。不是你造成的致命傷害（模擬和紀錄的落差）保留 1 血，日誌記警告。" +
                "你的職業和紀錄不同時，照紀錄那個職業的減傷與治療量算，用你職業的同類技能補上（數值不會完全相同）。" +
                "等級 80 的部分減傷技能（例如暗影牆）外掛可能還認不得，你按了不一定有效果。" +
                "實驗性功能，尚未在遊戲內實測，數值是推論與統計，和實戰會有落差。");

        protected static ComboBoxOption<TeaIncomingLineupChoice> IncomingLineupOption()
        {
            var map = new Map<TeaIncomingLineupChoice>();
            foreach (TeaIncomingLineupChoice choice in Enum.GetValues(typeof(TeaIncomingLineupChoice)))
                map[choice] = TeaIncomingChoice.ChoiceLabel(TeaIncomingData.Lineups, choice);
            return new ComboBoxOption<TeaIncomingLineupChoice>(nameof(IncomingLineup), "假隊友配置", TeaIncomingLineupChoice.Auto, map,
                "首領傷害用的假隊友職業、血量上限與減傷、治療、團輔計畫（P1～P4），各取自 FF Logs 一場 7.3 版本的通關紀錄（坦克／補師／DPS，位置照 MT ST H1 H2 D1～D4）。" +
                "「自動」：你的職業和哪一組同位置的職業相同就用那一組，都不同時用 A。沒勾選「首領傷害」時沒有作用。");
        }

        /// <summary>
        /// 勾選首領傷害時，隊員的職業固定成選到的那一組（自己那一格永遠是本機角色的職業，由 GeneratePartyMembers 處理）；沒勾選時 null（行為不變）。
        /// 用 IncomingActive（由最上層決定），給 P1 完整與全程的 PartyRoles 覆寫用（同絕 光暗未來殲滅戰 P1 完整）。
        /// </summary>
        protected IReadOnlyList<AutoRole> IncomingPartyRoles()
            => IncomingActive ? IncomingLineupForRun().Jobs.Select(job => AutoRole.Fixed((JobId)job)).ToArray() : null;

        /// <summary>勾選首領傷害時，生成的隊員（含示範替身）的血量上限用那一組的值；練習者本人不是生成的，血量照遊戲裡的角色。沒勾選時 null。</summary>
        protected IReadOnlyList<uint> IncomingPartyMaxHp()
            => IncomingActive ? IncomingLineupForRun().MaxHp.Select(hp => (uint)Math.Round(hp)).ToArray() : null;

        /// <summary>
        /// 這一輪用的配置：最上層的「假隊友配置」；自動時看練習位置（PlayerSlot）與練習者的職業（重播時照紀錄的職業，同 GeneratePartyMembers）。
        /// 同一輪的輸入不變，所以建立小隊時與開始首領傷害時選到的是同一組。
        /// </summary>
        private TeaLineup IncomingLineupForRun()
        {
            var job = Simulant.SimReplay.ReplayPlayback.Current?.Job ?? _host?.EntityProvider?.GetMyself()?.Job;
            return TeaIncomingChoice.Resolve(TeaIncomingData.Lineups, Root.IncomingLineup, Self, job.HasValue ? (uint)job.Value : 0u);
        }

        // 狀態只放在最上層的預設上（串接的子段落經由 Root 共用同一份）。
        private IncomingState _incoming;

        private IncomingState Incoming
        {
            get
            {
                if (!IncomingActive)
                    return null;
                var state = Root._incoming;
                return state != null && state.Active ? state : null;
            }
        }

        /// <summary>
        /// 開始 segment 這一段的首領傷害（呼叫者是 P1 完整，段落的零點＝呼叫者的 Origin＋SegmentZero）。沒勾選時不做事；同一段重複呼叫不做事。
        /// cut：這一段計畫裡起點之前要略過的秒數（段落的時間；從「從哪裡開始」的後面段落開始時，見 TeaIncomingChoice.Cut），一般是 0。
        /// 第一次呼叫時開啟：設定掛鉤（護盾定量吸收、護盾登記、練習者的治療量）、建立護盾帳本、開始每秒的護盾條更新與假補師補坦克。
        /// 之後呼叫只換段落：新的 token（上一段還沒放的計畫不放）、出招計數與綁定重設、死亡回報的「計畫裡應該有」換成新的一段。
        /// 繁中服分支（2026-12-19）：換段落（接續上一段）時，零點時已生效的狀態不重放，只補上一段沒放到的（見 TeaIncomingChoice.ReplayCarried、PlaceCarried）。
        /// P2～P4 在各自第 0 秒的「設定：」節點呼叫（不能放在 BeforeMainTimeline：全程的 EmbedPreludeAhead 會在上一個階段中途就執行它）。
        /// 繁中服分支（2026-12-20）：P3 單獨從頭開始時（不是串接）另外在 BeforeMainTimeline 先呼叫一次（開場倒數期間的護盾也進帳本），設定節點那一次不做事。
        /// P2 也一樣（繁中服分支，2026-12-20，最終審查修正）。
        /// </summary>
        protected void StartIncoming(TeaIncomingSegment segment, double cut = 0)
        {
            if (!IncomingActive)
                return;
            var root = Root;
            var existing = root._incoming;
            if (existing != null && existing.HasSegment && existing.Segment == segment)
                return;

            if (existing != null)
            {
                try
                {
                    BeginIncomingSegment(existing, segment, cut, true);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"【首領傷害】{TeaIncomingChoice.SegmentLabel(segment)} 開始失敗：{error.Message}");
                    // 同開啟失敗：不留在半套用的狀態，整個關掉。
                    try
                    {
                        StopIncoming();
                    }
                    catch (Exception cleanup)
                    {
                        _host.LogWarning("【首領傷害】開始段落失敗後的清理也失敗：" + cleanup.Message);
                    }
                }
                return;
            }

            try
            {
                var lineup = IncomingLineupForRun();
                var party = Scene.Party.ToArray();
                var slotById = new Dictionary<uint, int>();
                for (var slot = 0; slot < party.Length; slot++)
                    if (party[slot] != null && party[slot].IsActive)
                        slotById[party[slot].Id] = slot;

                var demo = IsDemo;
                var self = Self;
                var standInJob = demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;
                var standInJobMatches = demo && self >= 0 && self < lineup.Jobs.Length && standInJob == lineup.Jobs[self];
                var practiceJob = !demo && self < party.Length && party[self] != null && party[self].IsActive
                    ? (uint)party[self].Entity.Job : 0u;

                var state = new IncomingState
                {
                    Owner = PluginHost.Instance?.PlayerActions.EncounterEntities ?? Scene.EntityManager,
                    Lineup = lineup,
                    SlotById = slotById,
                    PracticeSlot = self,
                    Demo = demo,
                    Replay = IsReplay,
                    StandInJobMatches = standInJobMatches,
                    PracticeJob = practiceJob,
                    PracticeId = !demo && self >= 0 && self < party.Length && party[self] != null && party[self].IsActive ? party[self].Id : 0u,
                };
                // 繁中服分支（2026-12-23）：騎士開翅膀的演出。改版前錄的重播沒有，不建立。
                if (Scene.EntityManager.PlayerBehavior.UptimePositioning)
                    state.Wings = new WingPlayback(Scene.EntityManager, TeaP1Data.Center, _host.LogSim, _host.LogWarning);
                root._incoming = state;

                // 掛鉤設在副本那一邊的管理器上（讀取端照 damageOwner 的寫法讀 EncounterEntities ?? this）。
                var owner = state.Owner;
                owner.ShieldsAbsorbByAmount = true;
                owner.StatusApplied = (actor, statusId, source, breaksOnDamage) => OnIncomingStatusApplied(state, actor, statusId, source, breaksOnDamage);

                if (!demo)
                {
                    TeaIncomingData.PlayerHeal.TryGetValue(practiceJob, out var heals);
                    state.PracticeHeals = heals;
                    owner.PlayerHealResolver = (source, actionId, recipient, original) => ResolvePracticeHeal(state, actionId, recipient);
                    owner.PeriodicHealResolver = (source, target, statusId, original) => ResolvePracticeHeal(state, 1000000u + statusId, target);
                }

                ScheduleShieldBars(state);
                var choice = Root.IncomingLineup == TeaIncomingLineupChoice.Auto
                    ? "自動" + (lineup == TeaIncomingData.Lineups[0] && lineup.Jobs[self] != (demo ? standInJob : practiceJob)
                        ? "，沒有和你同職業的配置，用第一組" : "，和你同職業")
                    : "指定";
                _host.LogSim($"【首領傷害】假隊友配置 {TeaIncomingChoice.LineupLabel(lineup)}（{choice}）。");
                var practice = demo
                    ? "示範模式：替身照紀錄放" + (standInJobMatches ? "。" : FormattableString.Invariant($"，但替身職業（{standInJob}）和紀錄（{lineup.Jobs[self]}）不同，替身只放職能技能（鐵壁、雪仇、牽制、昏亂）。"))
                    : FormattableString.Invariant($"練習者職業編號 {practiceJob}，你那個位置的減傷與治療要自己按；") +
                      (state.PracticeHeals != null ? "治療量改用紀錄裡這個職業的平均。" : "紀錄裡沒有這個職業的治療量，維持外掛原本的量。");
                _host.LogSim("【首領傷害】開啟（實驗性）。" + practice);
                // 假補師在紀錄的治療之外盡量把坦克補滿（同絕 光暗未來殲滅戰，使用者 2026-12-16 決定）。
                ScheduleTankTopUp(state, 0);
                _host.LogSim(FormattableString.Invariant(
                    $"【首領傷害】假補師（H1、H2{(demo ? string.Empty : "，你那一格除外")}）在紀錄的治療之外，每 {IncomingTopUp.Interval / 2:0.##} 秒輪流補一次血量比例最低、沒滿血的坦克，每次最多補最大血量的 {IncomingTopUp.Fraction:0%}（自訂）。"));
                // 繁中服分支（2026-12-20，整合）：出招前的血量（見 ApplyHpCheckpoints）。
                _host.LogSim("【首領傷害】P2～P4 首領每一招打到人之前，被打到的人血量比紀錄那一場同一招少時，假補師補到那個比例（MT、H1、D1、D3 由 H1 補，ST、H2、D2、D4 由 H2 補，自訂" +
                    (demo || (self != 2 && self != 3) ? "）。" : FormattableString.Invariant($"；你是 {Roles[self]}，你那一組要自己補）。")));
                BeginIncomingSegment(state, segment, cut, false);
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】開啟失敗：" + error.Message);
                // 失敗時帳本、掛鉤、部分計畫可能已經設好，整個關掉，不留在半啟動的狀態（已排程的計畫看 state.Active，關掉後不再執行）。
                try
                {
                    StopIncoming();
                }
                catch (Exception cleanup)
                {
                    _host.LogWarning("【首領傷害】開啟失敗後的清理也失敗：" + cleanup.Message);
                }
            }
        }

        /// <summary>
        /// 換到 segment 這一段（StartIncoming 用；呼叫者是這一段的預設）：token 加一，段落資料、零點、出招計數（用這一段的 HitGap）、
        /// 綁定與死亡回報的「計畫裡應該有」換成新的，再排這一段的計畫並寫日誌。
        /// continuing：接續上一段（首領傷害已經開著，換段落）；零點時已生效的狀態只補上一段沒放到的（繁中服分支，2026-12-19）。
        /// </summary>
        protected virtual double IncomingDelay(TeaIncomingSegment segment) => 0;

        private void BeginIncomingSegment(IncomingState state, TeaIncomingSegment segment, double cut, bool continuing)
        {
            var data = TeaIncomingChoice.SegmentData(state.Lineup, segment);
            if (data == null)
                throw new InvalidOperationException($"配置 {state.Lineup.Name} 沒有 {TeaIncomingChoice.SegmentLabel(segment)} 的資料。");
            int token;
            lock (state.AnchorGate)
            {
                token = ++state.Token;
                state.Segment = segment;
                state.HasSegment = true;
                state.PhaseData = data;
                state.PhasePreset = this;
                state.Zero = Origin + TeaIncomingChoice.SegmentZero(segment) + IncomingDelay(segment);
                state.Cut = cut;
                state.ReplayCarried = TeaIncomingChoice.ReplayCarried(continuing, cut);
                state.Hits = new IncomingHitCounter(data.HitGap);
                state.Anchors = new Dictionary<int, List<AnchoredItem>>();
                state.AnchoredCount = 0;
            }
            lock (state.Expected)
                state.Expected.Clear();
            // 繁中服分支（2026-12-20，保底與責任）：換段落時首領換了，責任帳裡練習者那一格放在上一段首領身上的（雪仇、牽制、昏亂）不再算。
            state.Duty.ClearBossPlanned();

            BeginWings(state, segment, data);
            var anchors = new Dictionary<int, List<AnchoredItem>>();
            var counts = ScheduleIncomingPlan(state, data, token, anchors);
            lock (state.AnchorGate)
            {
                if (state.Token == token)
                {
                    state.Anchors = anchors;
                    state.AnchoredCount = counts.Anchored;
                }
            }
            var carried = TeaIncomingData.CarriedCount(data);
            _host.LogSim($"【首領傷害】{TeaIncomingChoice.SegmentLabel(segment)} 開始：" + FormattableString.Invariant(
                $"假隊友計畫：狀態 {counts.Statuses}、演出 {counts.Casts}、治療 {counts.Heals}（其中 {counts.Anchored} 項綁在首領出招上）") +
                (cut > 0 ? FormattableString.Invariant($"；從中途開始，這一段 {cut:0.0} 秒之前的計畫不放") : string.Empty) +
                (carried > 0 && continuing && !TeaIncomingChoice.SkippedByCut(0, cut)
                    ? FormattableString.Invariant($"；零點時已生效的狀態 {carried} 項接續上一段，上一段放過的不重放（只補上一段沒放到的）")
                    : string.Empty) + "。");
            if (counts.SkippedSummary.Length != 0)
                _host.LogSim("【首領傷害】替身職業和紀錄不同，略過：" + counts.SkippedSummary);
        }

        /// <summary>關閉首領傷害：清掉掛鉤與帳本，已排程的計畫不再執行。P1 結束與 OnStop 呼叫；沒有開啟時不做事（重複呼叫安全）。</summary>
        protected void StopIncoming()
        {
            var root = Root;
            var state = root._incoming;
            if (state == null)
                return;
            state.Active = false;
            root._incoming = null;
            state.Wings?.Stop();
            try
            {
                ClearIncomingHooks(state.Owner);
                if (!ReferenceEquals(Scene?.EntityManager, state.Owner))
                    ClearIncomingHooks(Scene?.EntityManager);
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】清除掛鉤失敗：" + error.Message);
            }
            state.Ledger.Clear();
            ClearShieldBars(state);
        }

        /// <summary>
        /// 各階段「完整」預設在階段結束與 OnStop 用：單獨練習時關閉首領傷害；串接在全程裡時不關（狀態在最上層，要跨階段沿用，
        /// 由下一個階段換段落、TeaFullRun.OnStop 最後關），否則換階段時帳本、掛鉤、護盾條會被清掉重建。
        /// 繁中服分支（2026-12-19），同絕 光暗未來殲滅戰 U7aPreset.StopIncomingOnEnd。
        /// </summary>
        protected void StopIncomingOnEnd()
        {
            if (!Embedded)
                StopIncoming();
        }

        private static void ClearIncomingHooks(SimEntityManager manager)
        {
            if (manager == null)
                return;
            manager.ShieldsAbsorbByAmount = false;
            manager.StatusApplied = null;
            manager.PlayerHealResolver = null;
            manager.PeriodicHealResolver = null;
        }

        /// <summary>首領的一招打到 hit 裡的人。沒勾選、還沒開始、或資料裡沒有這一招時不做事。名稱用遊戲的技能表。source 見另一個多載。</summary>
        internal void IncomingHit(ActionId action, IEnumerable<SimActor> hit, SimActor source = null, bool shared = false)
        {
            if (Incoming == null)
                return;
            IncomingHit((uint)action, IncomingActionName((uint)action, action.ToString()), hit, source, shared);
        }

        /// <summary>
        /// 首領的一招打到 hit 裡的人（已陣亡、不在小隊裡的略過）。沒勾選、還沒開始、或資料裡沒有這一招時不做事；不會拋出例外。
        /// 沒有任何活著的隊員被打到時不算出招（紀錄裡沒有打到人就沒有傷害事件，產生器也不會算這一次）〔推論〕。
        /// source：出這一招的敵人，讀它身上的狀態當首領方的減傷（雪仇、牽制、昏亂…）；沒給時用目前段落的主要首領（第二個首領的規則見函式內的註解）。
        /// shared：分攤的招式。資料的比例是一個人單吃的量，被打到的（存活的）人數是 n 時每人扣 1/n。
        /// 繁中服分支（2026-12-19）：招式在 TeaIncomingData.SharedAbilities 裡時不管 shared 都照人數分（TeaIncomingChoice.ShareCount）。
        /// </summary>
        internal void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source = null, bool shared = false)
            => IncomingHit(abilityId, label, hit, source, shared, 0);

        /// <summary>
        /// 同上；sharers：同一個分攤裡活著的人數（含失誤另外處罰、不在 hit 裡的人，JudgeHits 用），0＝照 hit 裡活著的人數。見 TeaIncomingChoice.ShareCount。
        /// </summary>
        private void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source, bool shared, int sharers, int expected = 0)
            => IncomingHitCore(abilityId, label, hit, source, shared, sharers, 1, 0, expected);

        /// <summary>
        /// 首領的一招打到 hit 裡的人，另外調整（繁中服分支，2026-12-20，P3 審查修正；不分攤，其他同 IncomingHit）：
        /// scale：這一下是資料的量的幾倍（P3 正義衝擊狂潮第 n 下用 TeaP3Data.CrashingWaveScale），一般是 1；
        /// assumedStatus：當作每個目標身上都有的狀態（0＝沒有），照減傷表算（P3 神聖審判：只靠容許期間算有坦克三級極限技的人，當作身上還有那個減傷）。
        /// 目標身上本來就有同一個狀態時只算一次（IncomingMath.Mitigate 同一個編號只算一次）；死亡回報也當作有這個狀態。
        /// 名稱刻意和 IncomingHit 不同：其他分支照 6 個參數的 IncomingHit(…, shared, sharers) 呼叫時，int 不會被靜靜當成 scale。
        /// </summary>
        internal void IncomingHitAdjusted(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source, double scale, ushort assumedStatus = 0)
            => IncomingHitCore(abilityId, label, hit, source, false, 0, scale, assumedStatus);

        /// <summary>IncomingHit 與 IncomingHitAdjusted 共用的結算（參數見兩者的說明）。繁中服分支（2026-12-20）：原本是 IncomingHit 的私有多載。</summary>
        private void IncomingHitCore(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source, bool shared, int sharers, double scale,
            ushort assumedStatus, int expected = 0)
        {
            var state = Incoming;
            if (state == null || hit == null)
                return;
            try
            {
                // 繁中服分支（2026-12-19，P2 審查修正）：先查階段專用的比例（TeaIncomingData.SegmentAbilities），沒有時用招式表。
                if (!TeaIncomingChoice.TryGetAbility(state.Segment, abilityId, out var ability))
                {
                    // 資料裡沒有的招式（只有失誤才會打到、0 傷害的招式）不扣血也不算出招，只在詳細日誌記一次。
                    if (state.UnknownAbilities.TryAdd(abilityId, 0))
                        _host.LogVerbose(FormattableString.Invariant($"【首領傷害】資料裡沒有技能 {abilityId}（{label}），不扣血。"));
                    return;
                }

                var targets = hit.Where(actor => actor != null).Distinct().ToArray();
                var aliveSlots = targets.Select(IncomingSlotOf).Where(s => s >= 0 && IsAlive(s)).ToArray();
                if (aliveSlots.Length == 0)
                    return;

                var hitNumber = CountIncomingHit(state, abilityId);
                if (hitNumber > 0)
                    RunAnchoredBefore(state, hitNumber);
                // 繁中服分支（2026-12-20，整合）：出招前的血量（P2～P4；綁定在這一下之前的計畫放完之後、結算之前）。
                ApplyHpCheckpoints(state, abilityId, aliveSlots);
                ApplyIncomingOverwrites(state);
                var main = PhaseBoss(state);
                var second = PhaseSecondBoss(state);
                var boss = source ?? main;
                // 繁中服分支（2026-12-19）：絕 亞歷山大殲滅戰的資料把首領方的減傷（雪仇、牽制、昏亂）合成一個對象（Target −1＝P1 的敵人），計畫放在主要首領身上。
                // 出招的是主要首領、或和它共用計畫的第二個首領（P1A 的活水之手）時，兩隻身上的都算〔推論：雪仇是範圍技能，記錄檔的打法活水與手疊在一起〕；
                // 其他敵人（龍捲、人偶）只看它自己身上的，死亡回報也不列計畫裡首領身上的減傷（BossTarget 不是 −1）。
                // 繁中服分支（2026-12-19）：P2 的巡航驅逐者有自己的計畫對象（−2，TeaIncomingChoice.SecondBossSharesPlan 為 false），
                // 它出招時只讀它自己身上的（同絕 光暗未來殲滅戰的第二個首領），死亡回報列 −2 的計畫；P1A 照舊和主要首領合併。
                // 繁中服分支（2026-12-19，審查修正）：P3 的資料把四隻敵人身上的都合併成 −1（TeaIncomingChoice.AnyEnemySharesPlan），
                // 任何一隻出招（時間停止時殘暴正義號與巡航驅逐者輪流出手）都讀主要首領身上的加上它自己身上的，死亡回報列 −1 的計畫。
                var isMain = source == null || (main != null && source.Id == main.Id);
                var isSecond = !isMain && second != null && source.Id == second.Id;
                var secondShares = TeaIncomingChoice.SecondBossSharesPlan(state.Segment);
                var sharesPlan = isMain || (isSecond && secondShares) || TeaIncomingChoice.AnyEnemySharesPlan(state.Segment);
                var bossTarget = sharesPlan ? -1 : isSecond ? -2 : int.MinValue;
                // 繁中服分支（2026-12-19，P2 審查修正）：看不見的輔助角色打的（呼叫端不給 source：P2 的衝擊波、衝擊雷、寒冰飛彈、地雷爆炸）
                // 照上面的規則只讀主要首領（P2 是殘暴正義號）身上的，死亡回報列 −1 的計畫。〔FF Logs〕這四招 15 場 281 筆的倍率在 ±0.03 以內的比例：
                // 只看殘暴正義號 96.1%、殘暴正義號＋巡航驅逐者的聯集 87.2%、不看首領 80.4%、只看巡航驅逐者 71.5%（以前讀兩隻的聯集）。
                IncomingStatusSnapshot bossStatuses;
                if (ability.IgnoresBossMitigation)
                    bossStatuses = IncomingStatusSnapshot.Empty;
                else if (sharesPlan && main != null && boss != null && boss.Id != main.Id)
                    bossStatuses = IncomingStatusSnapshot.Union(ReadIncomingStatuses(state, main), ReadIncomingStatuses(state, boss));
                else
                    bossStatuses = ReadIncomingStatuses(state, boss);
                var outcomes = new List<IncomingOutcome>();
                var share = TeaIncomingChoice.ShareCount(abilityId, shared, aliveSlots.Length, sharers);
                // 繁中服分支（2026-12-20）：照計畫時分幾份（練習者沒進分攤時算上練習者那一份），與計畫裡首領方減傷的對象（見 TeaIncomingDuty）。
                var practiceInHit = !state.Demo && aliveSlots.Contains(state.PracticeSlot);
                var idealShare = shared || TeaIncomingData.SharedAbilities.Contains(abilityId)
                    ? TeaIncomingDuty.IdealShare(abilityId, share, practiceInHit, state.Demo, expected) : share;
                var tankRatio = ability.TankRatio(aliveSlots.Any(s => s >= 2), aliveSlots.Count(s => s < 2));
                foreach (var actor in targets)
                {
                    var slot = IncomingSlotOf(actor);
                    if (slot < 0 || !IsAlive(slot))
                        continue;
                    try
                    {
                        var statuses = ReadIncomingStatuses(state, actor);
                        if (assumedStatus != 0 && !statuses.Ids.Contains(assumedStatus))
                            statuses = IncomingStatusSnapshot.WithAssumed(statuses, assumedStatus);
                        var raw = (slot < 2 ? tankRatio : ability.NonTank) * actor.Entity.MaxHp / share * scale;
                        var mitigation = HitMitigation(ability.Kind, actor, statuses, bossStatuses);
                        var outcome = ResolveIncoming(state, actor, slot, raw, mitigation, statuses, bossStatuses, 0, boss,
                            new IncomingIdeal(label, ability.Kind, raw * share / idealShare, bossTarget, ability.IgnoresBossMitigation));
                        outcome.BossTarget = bossTarget;
                        outcomes.Add(outcome);
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning($"【首領傷害】{label}：{Roles[slot]} 結算失敗：{error.Message}");
                    }
                }
                ReportIncoming(state, label, ability.Kind, outcomes, ability.IgnoresBossMitigation);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【首領傷害】{label} 結算失敗：{error.Message}");
            }
        }

        /// <summary>
        /// 首領普攻打到 target（<see cref="AutoAttack"/> 的回傳值）：勾選首領傷害時扣 target 的血（普攻不算出招，見資料的 Autos）。
        /// 沒勾選、target 是 null 或已陣亡時不做事。繁中服分支（2026-12-19）：P1～P4 的首領普攻共用。
        /// </summary>
        protected void IncomingAutoAttack(SimActor boss, ActionId action, SimActor target)
        {
            if (!IncomingActive || target == null || !target.IsActive || target.Entity.Hp == 0)
                return;
            IncomingHit(action, new[] { target }, boss);
        }

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-19；從 TeaP1 搬來給 P1～P4 共用，行為不變，多了 shared）：一招打到 slots 裡的人的共通處理。
        /// judge(slot) 是機制原本的判定（回傳之後還活著沒有，見 <see cref="Hit"/>）；incoming(slot) 決定這個人要不要扣首領傷害；
        /// after(slot) 是這一招打到後附加的狀態（401、光性爆雷、號碼的易傷）。
        /// 失誤被打到的人照機制處罰，不另外扣首領傷害（同絕 光暗未來殲滅戰的設計：機制判定失敗本來就會處罰的，照舊處罰，不重複扣血）；
        /// 機制判定時已陣亡的不扣（IncomingHit 略過陣亡的人）。
        /// 沒勾選首領傷害時照原本的順序（每個人判定完馬上附加狀態），行為不變；勾選時全部判定完、扣首領傷害，再附加狀態
        /// （這一招自己給的狀態不影響這一招的傷害）。
        /// shared：分攤的招式（株連、群體斷罪、淨化射線、連帶神判等；招式在 SharedAbilities 裡時不標也會分）。分的人數是判定前還活著的人
        /// （含 incoming 為 false、另外處罰的人，也含這一下被機制判定打死的人：他們也站在分攤裡，一樣分走一份〔推論：遊戲的分攤照範圍內的人數分〕），
        /// 扣血的只有判定後還活著、incoming 為 true 的人（見 TeaIncomingChoice.ShareCount）。
        /// 繁中服分支（2026-12-19，P2 審查修正）：以前是判定後還活著的人數，和 <see cref="IncomingAfterJudged"/>（判定前）不同，統一成判定前。
        /// 群體斷罪這種同一下有兩組分攤的，每組各呼叫一次。一個分攤要一次呼叫、整組傳入（逐人呼叫時每人都會吃整份）。
        /// slots 裡重複的位置只算一次（繁中服分支，2026-12-19，審查修正：重複時分攤的人數會多算、每人扣的變少；P1 的呼叫點本來就沒有重複）。
        /// scale：這一下是資料的量的幾倍（繁中服分支，2026-12-20，P3 時空潛行的超級跳躍用 TeaP3Data.SuperJumpScale），一般是 1。
        /// </summary>
        /// 繁中服分支（2026-12-20，保底與責任）：planned：這個分攤預定的成員（同 <see cref="IncomingAfterJudged"/>；null＝照 TeaIncomingDuty.StackSize）。
        protected void JudgeHits(IEnumerable<int> slots, Func<int, bool> judge, Func<int, bool> incoming, Action<int> after, ActionId action, SimActor source,
            bool shared = false, double scale = 1, int[] planned = null)
        {
            slots = slots.Distinct().ToArray();
            if (!IncomingActive)
            {
                foreach (var slot in slots)
                    if (judge(slot))
                        after?.Invoke(slot);
                return;
            }
            // 分攤的人數：判定前還活著的人（繁中服分支，2026-12-19，P2 審查修正；見上方說明）。
            var present = slots.Count(IsAlive);
            var survivors = new List<int>();
            foreach (var slot in slots)
                if (judge(slot))
                    survivors.Add(slot);
            var hit = survivors.Where(slot => incoming(slot) && IsAlive(slot)).Select(slot => Scene.Party[slot]).ToArray();
            var state = Incoming;
            if (state != null)
                IncomingHitCore((uint)action, IncomingActionName((uint)action, action.ToString()), hit, source, shared, present, scale, 0,
                    PlannedShare(state, planned));
            foreach (var slot in survivors)
                after?.Invoke(slot);
        }

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-19，P2 加上）：機制原本的判定與處罰做完之後，這一招打到 present 裡的人的首領傷害。
        /// 給判定和處罰交錯、整組一起判的地方用（分攤結束的回呼、要看整組人數的判定），原本的處罰程式不動；沒勾選時不做事（行為不變）。
        /// present：這一下打到、判定前還活著的人（呼叫端要在處罰之前取）；ok(slot)：這個人沒有失誤（沒有被這一下另外處罰），扣首領傷害。
        /// 失誤的照機制處罰、不另外扣，已陣亡的略過（同 <see cref="JudgeHits"/>）。
        /// shared：分攤的招式（招式在 SharedAbilities 裡時不標也會分）。分的人數是 present 的人數：被處罰的人（含這一下被處罰打死的）也站在分攤裡
        /// 〔推論：遊戲的分攤照範圍內的人數分〕；和 <see cref="JudgeHits"/> 相同（繁中服分支，2026-12-19，審查修正：兩者統一成判定前的人數）。
        /// 繁中服分支（2026-12-20，保底與責任）：planned：這個分攤預定的成員（模擬的規劃，例如 P2 水分攤 TeaP2Data.PlannedWaterThunder；null＝不知道，
        /// 照 TeaIncomingDuty.StackSize）。照計畫分幾份用它：練習者預定在這一組裡時是這一組的人數（練習者沒進來，少的那一份算練習者的），
        /// 練習者不在這一組時照實際的人數（表裡的人數是 FF Logs 的中位數，和模擬預定的組不一定相同：P2 水分攤持有者在 D2～D4 時一組 3 人）。
        /// </summary>
        protected void IncomingAfterJudged(IEnumerable<int> present, Func<int, bool> ok, ActionId action, SimActor source, bool shared = false,
            int[] planned = null)
        {
            var state = Incoming;
            if (state == null || present == null)
                return;
            var slots = present.Distinct().ToArray();
            var hit = slots.Where(slot => IsAlive(slot) && ok(slot)).Select(slot => Scene.Party[slot]).ToArray();
            IncomingHit((uint)action, IncomingActionName((uint)action, action.ToString()), hit, source, shared, slots.Length, PlannedShare(state, planned));
        }

        /// <summary>
        /// 預定成員 planned 給 TeaIncomingDuty.IdealShare 的 expected（繁中服分支 2026-12-20，保底與責任）：沒給或示範模式 0（照表）；
        /// 練習者預定在這一組裡時是這一組的人數；不在時 −1（照實際的人數）。
        /// </summary>
        private static int PlannedShare(IncomingState state, int[] planned)
            => planned == null || state.Demo ? 0 : planned.Contains(state.PracticeSlot) ? planned.Distinct().Count() : -1;

        // ── 持續傷害（非最終審判，繁中服分支 2026-12-19）──
        // 數值是 FF Logs 每一跳實際扣的血（已含減傷），見 TeaIncomingData.NisiDot、TeaIncomingChoice.NisiDotDamage：不套減傷表，只讓護盾吸收；
        // 無敵扣 0、保命狀態扣到剩 1（照當時身上的狀態）。全隊共用一個每 3 秒的跳數時鐘（遊戲的持續傷害也是固定的伺服器跳數）〔推論〕；
        // 不算出招（不經過 IncomingHit）。換段落（token 不同）或關閉後不再跳。
        // 繁中服分支（2026-12-19，審查修正）：開始時給讓它持續的狀態（holds，非判決 α～δ），每一跳先看身上還有沒有，沒有就結束、不扣：
        // 狀態是唯一的依據（自然到期、傳給別人、被清除、陣亡清狀態都不必另外呼叫 StopIncomingDot，見 TeaIncomingChoice.DotHeld）。
        // 跳字用狀態編號 0（遊戲把首領的持續傷害合併成一個跳數，FF Logs 也記成 Combined DoTs）。

        /// <summary>
        /// slot 開始受到持續傷害（P2 非最終審判的持有者）：之後每 TeaIncomingChoice.DotInterval 秒（全隊共用的時鐘）扣 NisiDotDamage。
        /// 同一個位置重複呼叫只換名稱、來源與狀態。label：日誌與陣亡說明用的名稱；source：施加的首領（跳字的來源）；
        /// holds：讓它持續的狀態（任一個在身上就繼續跳；非判決傳 α～δ 四個），每一跳先檢查，都不在身上時這一格結束、不扣
        /// （狀態要在同一個排程動作裡放上去，先放狀態或先呼叫這裡都可以：跳數是另一個排程動作，不會插在中間）；
        /// 不給時不檢查，要呼叫端在移除時呼叫 <see cref="StopIncomingDot"/>。沒勾選或還沒開始時不做事；不會拋出例外。
        /// </summary>
        protected void StartIncomingDot(int slot, string label, SimActor source, params ushort[] holds)
        {
            var state = Incoming;
            if (state == null || slot < 0 || slot >= Scene.Party.Count)
                return;
            try
            {
                bool start;
                lock (state.Dots)
                {
                    state.Dots[slot] = new IncomingDot { Label = label, Source = source, Holds = holds ?? Array.Empty<ushort>(), Token = state.Token };
                    start = !state.DotTicking;
                    state.DotTicking = true;
                }
                if (start)
                    ScheduleIncomingDots(state);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【首領傷害】{label}（持續傷害）開始失敗：{error.Message}");
            }
        }

        /// <summary>slot 的持續傷害結束（開始時沒給 holds 的，由呼叫端在移除時呼叫；給了 holds 的不必呼叫）。沒有開始過、或首領傷害沒開時不做事。</summary>
        protected void StopIncomingDot(int slot)
        {
            var state = Root._incoming;
            if (state == null)
                return;
            lock (state.Dots)
                state.Dots.Remove(slot);
        }

        /// <summary>每 DotInterval 秒跳一次；沒有持續傷害、或關閉後不再排下一次（下一次 StartIncomingDot 重新開始）。</summary>
        private void ScheduleIncomingDots(IncomingState state)
        {
            Scheduler.Schedule(Scheduler.ElapsedSeconds + TeaIncomingChoice.DotInterval, () =>
            {
                if (!state.Active)
                    return;
                KeyValuePair<int, IncomingDot>[] due;
                lock (state.Dots)
                {
                    // 換段落之前開始的不再跳（P2 的非最終審判不會帶進 P3）。
                    foreach (var stale in state.Dots.Where(entry => entry.Value.Token != state.Token).Select(entry => entry.Key).ToArray())
                        state.Dots.Remove(stale);
                    if (state.Dots.Count == 0)
                    {
                        state.DotTicking = false;
                        return;
                    }
                    due = state.Dots.OrderBy(entry => entry.Key).ToArray();
                }
                try
                {
                    IncomingDotTick(state, due);
                }
                catch (Exception error)
                {
                    if (state.DotWarned.TryAdd(0, 0))
                        _host.LogWarning("【首領傷害】持續傷害結算失敗（只記一次）：" + error.Message);
                }
                ScheduleIncomingDots(state);
            }, "首領傷害：持續傷害");
        }

        private void IncomingDotTick(IncomingState state, KeyValuePair<int, IncomingDot>[] due)
        {
            var kind = TeaIncomingData.NisiDot.Kind;
            foreach (var group in due.GroupBy(entry => entry.Value.Label))
            {
                var label = group.Key + "（持續傷害）";
                var outcomes = new List<IncomingOutcome>();
                foreach (var entry in group)
                {
                    var slot = entry.Key;
                    if (!IsAlive(slot))
                    {
                        // 陣亡時狀態已清掉（給了 holds 的照規則結束；沒給的也不再跳，時鐘才停得下來）。
                        EndIncomingDot(state, slot, entry.Value);
                        continue;
                    }
                    try
                    {
                        var actor = Scene.Party[slot];
                        var statuses = ReadIncomingStatuses(state, actor);
                        // 繁中服分支（2026-12-19，審查修正）：讓它持續的狀態都不在身上（到期、傳走、清除）時結束、不扣。
                        if (!TeaIncomingChoice.DotHeld(entry.Value.Holds, statuses.Ids.Contains))
                        {
                            EndIncomingDot(state, slot, entry.Value);
                            continue;
                        }
                        // 只看無敵與保命（減傷已經算在資料的量裡）。
                        var now = IncomingMath.Mitigate(kind, statuses.Ids, null, TeaIncomingData.Mitigations);
                        var mitigation = new MitigationResult
                        {
                            Multiplier = now.Invulnerable ? 0 : 1,
                            Applied = Array.Empty<(ushort, double)>(),
                            Invulnerable = now.Invulnerable,
                            HpFloor = now.HpFloor,
                        };
                        var raw = TeaIncomingChoice.NisiDotDamage(slot, actor.Entity.MaxHp);
                        var outcome = ResolveIncoming(state, actor, slot, raw, mitigation, statuses, IncomingStatusSnapshot.Empty, 0, entry.Value.Source,
                            new IncomingIdeal(label, kind, raw, int.MinValue, true, fixedAmount: true));
                        outcome.BossTarget = int.MinValue;
                        outcome.Fixed = true;
                        outcomes.Add(outcome);
                    }
                    catch (Exception error)
                    {
                        _host.LogWarning($"【首領傷害】{label}：{Roles[slot]} 結算失敗：{error.Message}");
                    }
                }
                ReportIncoming(state, label, kind, outcomes, ignoresBoss: true, fixedAmount: true);
            }
        }

        /// <summary>這一跳結算時發現 slot 的持續傷害已經結束：移除（只移除這一份，中途重新開始的不動）。在排程器的執行緒呼叫。</summary>
        private void EndIncomingDot(IncomingState state, int slot, IncomingDot dot)
        {
            lock (state.Dots)
            {
                if (state.Dots.TryGetValue(slot, out var current) && ReferenceEquals(current, dot))
                    state.Dots.Remove(slot);
            }
            _host.LogVerbose($"【首領傷害】{dot.Label}（持續傷害）：{Roles[slot]} 已陣亡或身上沒有那個狀態，不再跳。");
        }

        // ── 結算 ──

        /// <summary>
        /// 對一個活著的目標結算一次傷害：無敵扣 0；其餘先由護盾帳本吸收（isActive 只查快照），用完的護盾在兩邊管理器打破；
        /// 剩下的傷害大於等於目前血量時，有保命狀態（HpFloor）扣到剩 1；否則看責任歸屬（TeaIncomingDuty.Settle）：
        /// 差在練習者或打到練習者本人時陣亡（KillByIncoming），照計畫也會死時保底留 1 點血並記警告。小於時照扣。
        /// ideal：照計畫的傷害要用的資料（見 IncomingIdeal）。
        /// </summary>
        private IncomingOutcome ResolveIncoming(IncomingState state, SimActor actor, int slot, double raw, MitigationResult mitigation,
            IncomingStatusSnapshot statuses, IncomingStatusSnapshot bossStatuses, ushort flyTextStatus, SimActor boss, IncomingIdeal ideal)
        {
            var outcome = new IncomingOutcome
            {
                Slot = slot,
                Raw = raw,
                Mitigation = mitigation,
                TargetStatuses = statuses,
                BossStatuses = bossStatuses,
                MaxHp = actor.Entity.MaxHp,
            };
            if (mitigation.Invulnerable)
            {
                outcome.HpAfter = actor.Entity.Hp;
                return outcome;
            }

            var maxHp = actor.Entity.MaxHp;
            state.Duty.Sync(slot, actor.Entity.Hp, maxHp);
            var mitigated = raw * mitigation.Multiplier;
            var report = new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
            var pairs = statuses.Pairs;
            var left = state.Ledger.Absorb(actor.Id, mitigated, (status, source) => pairs.Contains((status, source)), report);
            outcome.Absorbed = Math.Max(0, mitigated - left);

            // 帳本的鎖已放開，才可以呼叫管理器。同一個狀態編號只打破一次。
            foreach (var status in report.Where(entry => entry.Depleted).Select(entry => entry.Status).Distinct())
                BreakIncomingShield(actor, status);
            RefreshShieldBar(state, actor, statuses);

            var damage = (uint)Math.Max(0, Math.Round(left));
            var hp = actor.Entity.Hp;
            ShowIncomingNumber(state, actor, flyTextStatus, false, damage, boss?.Id ?? actor.Id);
            if (damage >= hp && hp != 0 && mitigation.HpFloor)
            {
                // 繁中服分支（2026-12-20，離線推算找到的）：照計畫的那一下也要算，否則照計畫的護盾（練習者那一格的）沒被吃掉，
                // 之後幾下照計畫的傷害比實際少（練習者被多算責任）。照計畫的血量同樣不會低於 1（保命狀態是被打的人自己的，照計畫也有）。
                var idealHp = 0.0;
                if (!state.Demo)
                {
                    var gapBefore = state.Duty.Gap(slot, hp, maxHp);
                    var idealFloored = IdealIncomingDamage(state, slot, ideal, statuses, bossStatuses, outcome.Absorbed, report);
                    idealHp = Math.Max(1, Math.Min(maxHp, hp + gapBefore) - idealFloored);
                }
                outcome.Dealt = hp - 1;
                if (hp > 1)
                    actor.TakeDamage(hp - 1);
                outcome.Floored = true;
                outcome.HpAfter = actor.Entity.Hp;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
                if (!state.Demo)
                    state.Duty.SetIdeal(slot, idealHp, outcome.HpAfter, maxHp);
                return outcome;
            }

            var idealDamage = state.Demo ? damage : IdealIncomingDamage(state, slot, ideal, statuses, bossStatuses, outcome.Absorbed, report);
            var practice = slot == state.PracticeSlot;
            // 繁中服分支（2026-12-20，連帶）：練習者已經陣亡（不管怎麼死的）之後，模擬隊員的致命傷害不再保底（TeaIncomingDuty.Faulted）。
            if (!state.Demo && !practice && state.PracticeSlot >= 0 && !IsAlive(state.PracticeSlot))
                state.Duty.MarkFaulted();
            var verdict = state.Duty.Settle(slot, practice, state.Demo, hp, maxHp, damage, idealDamage, out var idealAfter);
            outcome.IdealHpAfter = idealAfter;
            if (verdict == TeaDutyVerdict.Floor)
            {
                outcome.Dealt = hp > 1 ? hp - 1 : 0;
                if (hp > 1)
                    actor.TakeDamage(hp - 1);
                outcome.DutyFloored = true;
                outcome.HpAfter = actor.Entity.Hp;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
                _host.LogWarning($"【首領傷害】保底：「{ideal.Label}」會打死 {Roles[slot]}（剩 {IncomingNumber(hp)}、這一下 {IncomingNumber(damage)}；" +
                    $"照計畫打的話這一下後剩 {IncomingNumber(idealAfter)}，也會死），改成留 1 點血。這是資料或模擬的誤差，請回報這一行。");
            }
            else if (verdict == TeaDutyVerdict.Die)
            {
                outcome.Dealt = hp;
                outcome.Died = true;
                outcome.PracticeFault = !practice && !state.Demo;
                state.Duty.Clear(slot, 0);
                KillByIncoming(slot);
            }
            else
            {
                outcome.Dealt = damage > 0 ? actor.TakeDamage(damage) : 0;
                outcome.HpAfter = actor.Entity.Hp;
                state.Duty.Mark(slot, outcome.HpAfter, maxHp);
            }
            return outcome;
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者照紀錄做好時這一下要扣的血（見 TeaIncomingDuty）：
        /// 分攤照計畫的人數（ideal.Raw）；目標與首領身上去掉練習者本人放的狀態，加上練習者那一格在紀錄裡這時應該有的；
        /// 護盾去掉練習者本人的、加上練習者那一格在紀錄裡應該有的（從那些護盾剩下的量扣）。別人的護盾照實際吸收的量算〔推論：差異只在練習者那一格〕。
        /// </summary>
        private double IdealIncomingDamage(IncomingState state, int slot, IncomingIdeal ideal, IncomingStatusSnapshot statuses,
            IncomingStatusSnapshot bossStatuses, double absorbed, List<(ushort Status, uint Source, double Absorbed, bool Depleted)> report)
        {
            var now = Scheduler.ElapsedSeconds;
            var practiceId = state.PracticeId;
            var targetIds = WithoutPracticeStatuses(statuses, practiceId);
            targetIds.AddRange(state.Duty.ActivePlanned(now, slot));
            var bossIds = new List<ushort>();
            if (!ideal.IgnoresBoss)
            {
                bossIds = WithoutPracticeStatuses(bossStatuses, practiceId);
                if (ideal.BossPlanTarget != int.MinValue)
                    bossIds.AddRange(state.Duty.ActivePlanned(now, ideal.BossPlanTarget));
            }
            var mitigation = IncomingMath.Mitigate(ideal.Kind, targetIds, bossIds, TeaIncomingData.Mitigations);
            if (mitigation.Invulnerable)
                return 0;
            // 已含減傷的固定量（持續傷害）只看無敵，同 IncomingDotTick。
            var multiplier = ideal.Fixed ? 1 : mitigation.Multiplier;
            var practiceAbsorbed = practiceId == 0 ? 0 : report.Where(entry => entry.Source == practiceId).Sum(entry => entry.Absorbed);
            var left = Math.Max(0, ideal.Raw * multiplier - Math.Max(0, absorbed - practiceAbsorbed));
            left -= state.Duty.AbsorbPlanned(now, slot, left);
            return Math.Max(0, Math.Round(left));
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：狀態編號去掉只由練習者本人放的（同一個編號也有別人放的就留著）。
        /// 從 Ids 拿，不從 Pairs 拿：當作有的狀態（IncomingHitAdjusted 的 assumedStatus，P3 神聖審判的坦克三級極限技）只在 Ids、沒有來源，要留著。
        /// </summary>
        private static List<ushort> WithoutPracticeStatuses(IncomingStatusSnapshot statuses, uint practiceId)
        {
            if (practiceId == 0)
                return statuses.Ids.ToList();
            var practiceOnly = new HashSet<ushort>(statuses.Pairs.Where(pair => pair.Item2 == practiceId).Select(pair => pair.Item1));
            practiceOnly.ExceptWith(statuses.Pairs.Where(pair => pair.Item2 != practiceId).Select(pair => pair.Item1));
            return statuses.Ids.Where(id => !practiceOnly.Contains(id)).ToList();
        }

        /// <summary>
        /// 照計畫的傷害要用的資料：招式名稱（保底的警告用）、物理或魔法、照計畫分攤後的未減傷量、計畫裡首領方減傷的對象
        /// （−1 主要首領、−2 第二個首領、int.MinValue 不看計畫）、這一招是否不受首領身上的減傷影響、是否為已含減傷的固定量（持續傷害）。
        /// </summary>
        private sealed class IncomingIdeal
        {
            internal IncomingIdeal(string label, DamageKind kind, double raw, int bossPlanTarget, bool ignoresBoss, bool fixedAmount = false)
            {
                Label = label;
                Kind = kind;
                Raw = raw;
                BossPlanTarget = bossPlanTarget;
                IgnoresBoss = ignoresBoss;
                Fixed = fixedAmount;
            }

            internal readonly bool Fixed;

            internal readonly string Label;
            internal readonly DamageKind Kind;
            internal readonly double Raw;
            internal readonly int BossPlanTarget;
            internal readonly bool IgnoresBoss;
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：機制直接設定隊員的血量（光子砲設成 1、之後補滿）後呼叫：理想血量也一樣被設定，欠量清掉（見 TeaIncomingDuty）。
        /// 沒開首領傷害時不做事。
        /// </summary>
        protected void IncomingHpSet(int slot)
        {
            var state = Incoming;
            if (state == null || slot < 0 || slot >= Scene.Party.Count || Scene.Party[slot] == null)
                return;
            state.Duty.Clear(slot, Scene.Party[slot].Entity.Hp);
        }

        /// <summary>
        /// 被首領傷害打死：和 Kill 相同的陣亡處理（清狀態、日誌、全滅檢查），但不管「失誤致死」的設定——血量歸零是真的被打死，不是機制失誤，
        /// 不能照 Kill 在設定關閉時丟出例外（IncomingHit 會把例外當成結算失敗吞掉，人也不會死）。同絕 光暗未來殲滅戰 U7aPreset.Kill（不看設定）。〔自訂〕
        /// </summary>
        private void KillByIncoming(int slot) => KillNow(new[] { slot });

        private void BreakIncomingShield(SimActor actor, ushort status)
        {
            var encounter = Scene.EntityManager;
            try
            {
                encounter.BreakShields(actor.Entity, status);
            }
            catch (Exception error)
            {
                _host.LogWarning(FormattableString.Invariant($"【首領傷害】打破護盾 {status} 失敗：{error.Message}"));
            }
            var playerActions = PluginHost.Instance?.PlayerActions.Entities;
            if (playerActions == null || ReferenceEquals(playerActions, encounter))
                return;
            try
            {
                playerActions.BreakShields(actor.Entity, status);
            }
            catch (Exception error)
            {
                _host.LogWarning(FormattableString.Invariant($"【首領傷害】打破練習者的護盾 {status} 失敗：{error.Message}"));
            }
        }

        // ── 同一個減傷不疊加（同絕 光暗未來殲滅戰 ApplyIncomingOverwrites）──

        /// <summary>
        /// 同一個減傷狀態被另一位玩家施放時，蓋掉前一位玩家的（例如兩位坦克的雪仇）。〔FF Logs〕絕 光暗未來殲滅戰 9 場紀錄裡沒有同時存在的情況，絕 亞歷山大殲滅戰照同一個規則。
        /// 範圍：減傷表裡、不是護盾的狀態。StatusApplied 記下每一次施加；這裡在副本的排程執行緒依順序處理，同一個目標與狀態只看最後一次施放的人。
        /// </summary>
        private void ApplyIncomingOverwrites(IncomingState state)
        {
            if (state.PendingOverwrites.IsEmpty)
                return;
            var latest = new Dictionary<(uint Target, ushort Status), uint>();
            while (state.PendingOverwrites.TryDequeue(out var entry))
                latest[(entry.Target, entry.Status)] = entry.Source;
            if (!state.Active)
                return;
            // 目前段落的兩個首領都要找（P1A 對活水之手的雪仇也會互相蓋掉）。
            var boss = PhaseBoss(state);
            var second = PhaseSecondBoss(state);
            foreach (var pair in latest)
            {
                try
                {
                    SimActor target = null;
                    if (state.SlotById.TryGetValue(pair.Key.Target, out var slot) && slot < Scene.Party.Count)
                        target = Scene.Party[slot];
                    else if (boss != null && boss.Id == pair.Key.Target)
                        target = boss;
                    else if (second != null && second.Id == pair.Key.Target)
                        target = second;
                    if (target == null || !target.IsActive)
                        continue;
                    var statuses = ReadIncomingStatuses(state, target);
                    var status = pair.Key.Status;
                    var keep = pair.Value;
                    if (!statuses.Pairs.Contains((status, keep)))
                        continue;
                    var others = statuses.Pairs.Where(p => p.Status == status && p.Source != keep).Select(p => p.Source).Distinct().ToArray();
                    foreach (var other in others)
                    {
                        Scene.EntityManager.RemoveStatus(target.Entity, status, other);
                        var playerActions = PluginHost.Instance?.PlayerActions.Entities;
                        if (playerActions != null && !ReferenceEquals(playerActions, Scene.EntityManager))
                            playerActions.ReconcileCancelledStatus(target.Entity, status, other);
                        _host.LogSim(FormattableString.Invariant(
                            $"【首領傷害】{IncomingStatusName(status)}：{IncomingActorLabel(state, keep)} 的蓋掉 {IncomingActorLabel(state, other)} 的（同一個減傷不疊加）。"));
                    }
                }
                catch (Exception error)
                {
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】移除重複的減傷 {pair.Key.Status} 失敗：{error.Message}"));
                }
            }
        }

        /// <summary>日誌用的位置名稱（MT、ST…），不在小隊裡的寫實體編號。</summary>
        private static string IncomingActorLabel(IncomingState state, uint id)
            => state.SlotById.TryGetValue(id, out var slot) && slot >= 0 && slot < IncomingSlotLabels.Length
                ? IncomingSlotLabels[slot] : FormattableString.Invariant($"0x{id:X8}");

        private static readonly string[] IncomingSlotLabels = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };

        // ── 隊伍列表的護盾條（同絕 光暗未來殲滅戰 RefreshShieldBar）──

        /// <summary>
        /// 把目標還有效的護盾剩餘量（帳本）換成「占血量上限的百分比」送給遊戲，隊伍列表的血條上才會有黃色的護盾條。
        /// ActorControl 0x05FA（SetShieldPercent）〔推論：遊戲收到後會更新護盾條〕。只在副本的排程執行緒呼叫；和上次送的值相同就不送。
        /// </summary>
        private void RefreshShieldBar(IncomingState state, SimActor actor, IncomingStatusSnapshot statuses)
        {
            if (actor == null || !actor.IsActive)
                return;
            try
            {
                var maxHp = actor.Entity.MaxHp;
                var pairs = statuses.Pairs;
                var remaining = actor.Entity.Hp == 0 ? 0 : state.Ledger.Remaining(actor.Id, (status, source) => pairs.Contains((status, source)));
                var percent = maxHp == 0 ? (byte)0 : (byte)Math.Max(0, Math.Min(100, Math.Round(remaining * 100.0 / maxHp)));
                if (state.ShieldBars.TryGetValue(actor.Id, out var last) ? last == percent : percent == 0)
                    return;
                actor.ActorControl(ActorControlCategory.SetShieldPercent, percent);
                state.ShieldBars[actor.Id] = percent;
            }
            catch (Exception error)
            {
                if (state.ShieldBarWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】更新護盾條失敗（只記一次）：" + error.Message);
            }
        }

        /// <summary>每秒更新一次全隊的護盾條（護盾到期、練習者自己開的盾都靠這裡反映）；關閉後不再排下一次。</summary>
        private void ScheduleShieldBars(IncomingState state)
        {
            Scheduler.Schedule(Scheduler.ElapsedSeconds + 1.0, () =>
            {
                if (!state.Active)
                    return;
                try
                {
                    ApplyIncomingOverwrites(state);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】處理重複的減傷失敗：" + error.Message);
                }
                foreach (var slot in state.SlotById.Values)
                {
                    var actor = slot < Scene.Party.Count ? Scene.Party[slot] : null;
                    if (actor != null && actor.IsActive)
                        RefreshShieldBar(state, actor, ReadIncomingStatuses(state, actor));
                }
                ScheduleShieldBars(state);
            }, "首領傷害：護盾條");
        }

        /// <summary>關閉時把送過護盾條的隊員歸零（不留黃條）。</summary>
        private void ClearShieldBars(IncomingState state)
        {
            foreach (var entry in state.ShieldBars)
            {
                if (entry.Value == 0)
                    continue;
                try
                {
                    var actor = Scene?.Party?.FirstOrDefault(member => member != null && member.Id == entry.Key);
                    if (actor != null && actor.IsActive)
                        actor.ActorControl(ActorControlCategory.SetShieldPercent, 0);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】清除護盾條失敗：" + error.Message);
                    return;
                }
            }
            state.ShieldBars.Clear();
        }

        /// <summary>跳字：用持續傷害／治療的 ActorControl（只顯示數字，不播技能動作）。〔推論〕狀態編號 0 和遊戲的合併持續效果相同。失敗只記一次警告。</summary>
        private void ShowIncomingNumber(IncomingState state, SimActor actor, ushort status, bool healing, uint amount, uint sourceId)
        {
            if (amount == 0)
                return;
            try
            {
                actor.Entity.ActorControl(ActorControlCategory.HotDot, status, healing ? 4u : 3u, amount, sourceId);
            }
            catch (Exception error)
            {
                if (state.FlyTextWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】顯示傷害數字失敗（只記一次）：" + error.Message);
            }
        }

        // ── 回報 ──

        /// <summary>寫一行結算日誌，被打死的人送陣亡說明。fixedAmount：已含減傷的固定量（持續傷害），日誌與陣亡說明不列減傷（繁中服分支，2026-12-19）。</summary>
        private void ReportIncoming(IncomingState state, string label, DamageKind kind, List<IncomingOutcome> outcomes, bool ignoresBoss, bool fixedAmount = false)
        {
            if (outcomes.Count == 0)
                return;
            var parts = outcomes.Select(FormatOutcome);
            _host.LogSim($"【首領傷害】{label}（{(fixedAmount ? "已含減傷的固定量" : IncomingKindName(kind))}）：" + string.Join("；", parts));
            foreach (var outcome in outcomes.Where(o => o.Died))
            {
                try
                {
                    DamageMessage(fixedAmount ? FixedDeathMessage(state, label, outcome) : DeathMessage(state, label, outcome, ignoresBoss), echo: true);
                }
                catch (Exception error)
                {
                    _host.LogWarning("【首領傷害】送出陣亡說明失敗：" + error.Message);
                }
            }
        }

        private static string IncomingKindName(DamageKind kind) => kind == DamageKind.Physical ? "物理" : "魔法";

        private static string IncomingNumber(double value) => Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);

        private string FormatOutcome(IncomingOutcome outcome)
        {
            // 繁中服分支（2026-12-19）：持續傷害（Fixed）是已含減傷的量，寫「這一跳」、不列減傷。
            var text = $"{Roles[outcome.Slot]} {(outcome.Fixed ? "這一跳" : "未減傷")} {IncomingNumber(outcome.Raw)}、";
            if (outcome.Mitigation.Invulnerable)
                return text + $"無敵、扣 0、剩 {IncomingNumber(outcome.HpAfter)}／{IncomingNumber(outcome.MaxHp)}";
            if (!outcome.Fixed)
            {
                var vulnerability = VulnerabilityText(outcome.Mitigation);
                text += FormattableString.Invariant($"減傷 {(1 - MitigationProduct(outcome.Mitigation, false)) * 100:0}%") + AppliedList(outcome.Mitigation, "（", "）") +
                    (vulnerability.Length == 0 ? string.Empty : "、" + vulnerability) + "、";
            }
            text += $"護盾 {IncomingNumber(outcome.Absorbed)}、扣 {IncomingNumber(outcome.Dealt)}、";
            if (outcome.Died)
                return text + "陣亡";
            return text + $"剩 {IncomingNumber(outcome.HpAfter)}／{IncomingNumber(outcome.MaxHp)}" + (outcome.Floored ? "（保命狀態，剩 1）" : string.Empty) +
                (outcome.DutyFloored ? FormattableString.Invariant($"（保底：照計畫打也會死，剩 1）") : string.Empty);
        }

        // 減傷表裡的易傷是負的比例（IncomingMath 照 1 − 比例相乘，所以加重傷害），日誌分開寫成「易傷 +100%（名稱）」。〔自訂〕（同絕 光暗未來殲滅戰）

        /// <summary>減傷（vulnerability＝false，比例 ＞ 0）或易傷（true，比例 ＜ 0）各自的倍率乘積。</summary>
        private static double MitigationProduct(MitigationResult mitigation, bool vulnerability)
        {
            var product = 1.0;
            if (mitigation.Applied != null)
                foreach (var applied in mitigation.Applied)
                    if ((applied.Percent < 0) == vulnerability)
                        product *= 1 - applied.Percent;
            return product;
        }

        /// <summary>生效的減傷（不含易傷）：「名稱 10%、名稱 20%」，沒有時回傳空字串。</summary>
        private string AppliedList(MitigationResult mitigation, string open, string close)
        {
            if (mitigation.Applied == null || !mitigation.Applied.Any(applied => applied.Percent > 0))
                return string.Empty;
            return open + string.Join("、", mitigation.Applied.Where(applied => applied.Percent > 0).Select(applied =>
                IncomingStatusName(applied.Status) + FormattableString.Invariant($" {applied.Percent * 100:0}%"))) + close;
        }

        /// <summary>生效的易傷：「易傷 +100%（名稱）」（加重的合計，名稱用遊戲的狀態表），沒有時回傳空字串。</summary>
        private string VulnerabilityText(MitigationResult mitigation)
        {
            if (mitigation.Applied == null || !mitigation.Applied.Any(applied => applied.Percent < 0))
                return string.Empty;
            var names = string.Join("、", mitigation.Applied.Where(applied => applied.Percent < 0).Select(applied => IncomingStatusName(applied.Status)));
            return FormattableString.Invariant($"易傷 +{(MitigationProduct(mitigation, true) - 1) * 100:0}%（{names}）");
        }

        /// <summary>被首領傷害打死時的說明：誰、哪一招、未減傷、生效的減傷（與易傷）、計畫裡這時應該在但目標或首領身上沒有的減傷。</summary>
        private string DeathMessage(IncomingState state, string label, IncomingOutcome outcome, bool ignoresBoss)
        {
            var who = Roles[outcome.Slot] + (outcome.Slot == state.PracticeSlot && !state.Demo ? "（你）" : string.Empty);
            var applied = AppliedList(outcome.Mitigation, string.Empty, string.Empty);
            var vulnerability = VulnerabilityText(outcome.Mitigation);
            var missing = MissingMitigations(state, outcome, ignoresBoss);
            return $"【首領傷害】{who}被「{label}」打死：未減傷 {IncomingNumber(outcome.Raw)}，生效的減傷 {(applied.Length == 0 ? "無" : applied)}" +
                (vulnerability.Length == 0 ? string.Empty : "，" + vulnerability) + "，" +
                $"護盾吸收 {IncomingNumber(outcome.Absorbed)}；計畫裡這時應該有但沒有：{(missing.Count == 0 ? "無" : string.Join("、", missing))}。" +
                FaultText(outcome);
        }

        /// <summary>繁中服分支（2026-12-20，保底與責任）：模擬隊員因為練習者而陣亡時，死亡說明後面加的一句。</summary>
        private static string FaultText(IncomingOutcome outcome)
            => !outcome.PracticeFault ? string.Empty
                : outcome.IdealHpAfter >= 1
                    ? $"照紀錄做好你那一格（治療、減傷、護盾、分攤）的話，這一下後還會剩 {IncomingNumber(outcome.IdealHpAfter)} 點血。"
                    : "前面你或其他隊員已經因為你那一格（治療、減傷、護盾、分攤、機制）沒做好而陣亡，之後被連帶打死的不再保底。";

        /// <summary>被持續傷害（已含減傷的固定量）打死時的說明：減傷不影響這種傷害，所以不列「計畫裡應該有」。</summary>
        private string FixedDeathMessage(IncomingState state, string label, IncomingOutcome outcome)
        {
            var who = Roles[outcome.Slot] + (outcome.Slot == state.PracticeSlot && !state.Demo ? "（你）" : string.Empty);
            return $"【首領傷害】{who}被「{label}」打死：這一跳 {IncomingNumber(outcome.Raw)}（已含減傷的固定量，減傷不影響），護盾吸收 {IncomingNumber(outcome.Absorbed)}。" +
                FaultText(outcome);
        }

        private List<string> MissingMitigations(IncomingState state, IncomingOutcome outcome, bool ignoresBoss)
        {
            var now = Scheduler.ElapsedSeconds;
            var missing = new List<ushort>();
            lock (state.Expected)
            {
                foreach (var window in state.Expected)
                {
                    if (now < window.Start || now >= window.End)
                        continue;
                    // 首領身上的（雪仇、牽制、昏亂）看出這一招的那一個首領（−1 主要、−2 第二個）的計畫；這一招不受首領身上的減傷影響時不列。
                    var covered = window.Target < 0
                        ? window.Target != outcome.BossTarget || ignoresBoss || outcome.BossStatuses.Ids.Contains(window.Status)
                        : window.Target != outcome.Slot || outcome.TargetStatuses.Ids.Contains(window.Status);
                    if (!covered && !missing.Contains(window.Status))
                        missing.Add(window.Status);
                }
            }
            var names = missing.Select(IncomingStatusName).ToList();
            // 聊天欄一行有長度限制，只列前幾項。
            return names.Count > 8 ? names.Take(8).Concat(new[] { "等" }).ToList() : names;
        }

        // ── 掛鉤 ──

        /// <summary>
        /// StatusApplied 的訂閱者（同絕 光暗未來殲滅戰）：只收受傷就會打破的護盾，算出量寫入帳本，不做其他事（可能在管理器的鎖內執行）。
        /// 量＝ShieldSize × HpScale(目標)；表裡沒有的用目標血量上限的 10%〔自訂〕並記一次警告。
        /// 不是護盾、但受傷就消失的減傷狀態（在減傷表、不在護盾量表）登記量 0、不記警告。
        /// </summary>
        private void OnIncomingStatusApplied(IncomingState state, CharacterEntity actor, ushort statusId, CharacterEntity source, bool breaksOnDamage)
        {
            if (!state.Active || actor == null || source == null)
                return;
            // 同一個減傷不疊加：先記下，由排程執行緒的 ApplyIncomingOverwrites 移除別人施加的同一個狀態（這裡可能在管理器的鎖內，不能呼叫管理器）。
            if (!breaksOnDamage && TeaIncomingData.Mitigations.ContainsKey(statusId))
                state.PendingOverwrites.Enqueue((actor.Id, statusId, source.Id));
            if (!breaksOnDamage)
                return;
            if (!state.SlotById.TryGetValue(actor.Id, out var slot))
                return;
            double amount;
            if (TeaIncomingData.ShieldSize.TryGetValue(statusId, out var size))
                amount = size * HpScale(state, actor.MaxHp, slot);
            else if (TeaIncomingData.Mitigations.ContainsKey(statusId))
                amount = 0;
            else
            {
                amount = 0.10 * actor.MaxHp;
                if (state.WarnedShields.TryAdd(statusId, 0))
                    _host.LogWarning(FormattableString.Invariant($"【首領傷害】護盾量表裡沒有狀態 {statusId}，改用目標血量上限的 10%〔自訂〕。"));
            }
            state.Ledger.Add(actor.Id, statusId, source.Id, amount);
        }

        /// <summary>練習者本人的治療量：PlayerHeal[職業][鍵] × HpScale(受治療者)。鍵：直接治療是技能編號，持續回復是 1000000＋狀態編號。找不到時回傳 null（保留原本的量）。</summary>
        private static uint? ResolvePracticeHeal(IncomingState state, uint key, CharacterEntity recipient)
        {
            if (!state.Active || state.PracticeHeals == null || recipient == null || recipient.Hp == 0)
                return null;
            if (!state.SlotById.TryGetValue(recipient.Id, out var slot) || !state.PracticeHeals.TryGetValue(key, out var amount))
                return null;
            return (uint)Math.Max(0, Math.Round(amount * HpScale(state, recipient.MaxHp, slot)));
        }

        /// <summary>目標的血量上限 ÷ 選到的那一組該位置的血量上限（資料的量都是那一場紀錄的血量單位）。</summary>
        private static double HpScale(IncomingState state, double maxHp, int slot)
        {
            var reference = state.Lineup.MaxHp;
            return slot >= 0 && slot < reference.Length && reference[slot] > 0 && maxHp > 0 ? maxHp / reference[slot] : 1;
        }

        // ── 假隊友的計畫 ──

        private struct PlanCounts
        {
            internal int Statuses, Casts, Heals, Anchored;
            internal string SkippedSummary;
        }

        /// <summary>
        /// 用 IncomingPlan.Regular 挑出這一段要放的狀態、演出、治療，同一時間的合成一個節點排程（段落的零點）。死亡回報用的「計畫裡應該有」也在這裡記下。
        /// 綁定項目登記在 anchors（由 BeginIncomingSegment 放進狀態）。每個排程的動作都帶著 token，執行時 token 已經換掉（換段落了）就不放。
        /// 繁中服分支（2026-12-19）：零點時已生效的狀態（前 CarriedCount 項）在接續上一段時（state.ReplayCarried 為 false）只補上一段沒放到的（TeaIncomingChoice.CarriedOnlyIfMissing、PlaceCarried）。
        /// </summary>
        private PlanCounts ScheduleIncomingPlan(IncomingState state, IncomingPhase phase, int token, Dictionary<int, List<AnchoredItem>> anchors)
        {
            var counts = new PlanCounts { SkippedSummary = string.Empty };
            var byTime = new SortedDictionary<double, List<Action>>();
            var skipped = new List<string>();
            var zero = state.Zero;
            // 從段落中途開始時，起點之前的計畫不放（見 TeaIncomingChoice.Cut）。從頭開始是 0。
            var cut = state.Cut;

            void Add(double at, Action action)
            {
                if (!byTime.TryGetValue(at, out var list))
                    byTime[at] = list = new List<Action>();
                list.Add(action);
            }

            // 不放時 skippedByJob 表示「示範替身職業和紀錄不同」而略過（要寫日誌）；練習者本人的（非示範）不算。
            bool Allowed(PlanItem item, bool jobIndependent, out bool skippedByJob)
            {
                skippedByJob = false;
                if (IncomingPlan.Regular(new[] { item }, state.PracticeSlot, state.Demo, state.StandInJobMatches || jobIndependent).Any())
                    return true;
                skippedByJob = state.Demo && IncomingPlan.Regular(new[] { item }, state.PracticeSlot, true, true).Any();
                return false;
            }

            var carried = TeaIncomingData.CarriedCount(phase);
            phase = TeaIncomingChoice.PlaybackPlan(phase);
            var replayCarried = state.ReplayCarried;
            for (var index = 0; index < phase.Statuses.Length; index++)
            {
                var planned = phase.Statuses[index];
                // 死刑那一組（Buster ≠ 0）是絕 光暗未來殲滅戰 P1 專用，絕 亞歷山大殲滅戰的資料沒有（有的話不放）。
                if (planned.Buster != 0)
                    continue;
                var onlyIfMissing = TeaIncomingChoice.CarriedOnlyIfMissing(index, carried, replayCarried);
                if (SkipPlannedStatus(phase, planned))
                    continue;
                AddExpected(state, zero + planned.At, planned.Seconds, planned.Target, planned.Status);
                if (!Allowed(ToPlanItem(planned), false, out var skippedStatus))
                {
                    if (skippedStatus)
                        skipped.Add(IncomingStatusName(planned.Status));
                    // 繁中服分支（2026-12-20）：練習者那一格（非示範）的減傷、護盾不放，但在同一時間登記到責任帳，算「照計畫」的傷害用。
                    if (!state.Demo && planned.Source == state.PracticeSlot)
                    {
                        var ghost = planned;
                        var ghostOnlyIfMissing = onlyIfMissing;
                        if (planned.Anchor.Hit > 0)
                            AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => RecordDutyStatus(state, ghost, ghostOnlyIfMissing));
                        else
                            Add(planned.At, () => RecordDutyStatus(state, ghost, ghostOnlyIfMissing));
                    }
                    continue;
                }
                var copy = planned;
                if (planned.Anchor.Hit > 0)
                    AddAnchored(state, anchors, token, planned.At, planned.Anchor, () => PlayIncomingStatus(state, copy, onlyIfMissing));
                else
                    Add(planned.At, () => PlayIncomingStatus(state, copy, onlyIfMissing));
                counts.Statuses++;
            }

            foreach (var cast in phase.Casts)
            {
                // 職能技能的演出對應到它的狀態，替身職業不同時照樣放。
                if (SkipPlannedCast(phase, cast))
                    continue;
                var item = new PlanItem(cast.At, cast.Source, cast.Target, RoleActionStatus(cast.Action), 0);
                if (!Allowed(item, false, out var skippedCast))
                {
                    if (skippedCast)
                        skipped.Add(IncomingActionName(cast.Action, FormattableString.Invariant($"技能 {cast.Action}")));
                    continue;
                }
                var copy = cast;
                Add(cast.At, () => PlayIncomingCast(state, copy));
                counts.Casts++;
            }

            var skippedHeals = 0;
            foreach (var heal in phase.Heals)
            {
                // 自然回復不是職業技能，示範替身的職業和紀錄不同時也照放（練習者本人的在 PlayIncomingHeal 排除）。
                var item = new PlanItem(heal.At, heal.Source, heal.Target, 0, 0);
                if (!IsReplayPracticeRegeneration(state, heal) && !Allowed(item, heal.Ability == TeaIncomingData.RegenerationAbility, out var skippedHeal))
                {
                    if (skippedHeal)
                        skippedHeals++;
                    // 繁中服分支（2026-12-20）：練習者那一格（非示範）補別人的治療不放，在同一時間記成練習者欠那位隊員的血（見 TeaIncomingDuty）。
                    if (!state.Demo && heal.Source == state.PracticeSlot && heal.Target != state.PracticeSlot && heal.Ability != TeaIncomingData.RegenerationAbility)
                    {
                        var ghost = heal;
                        if (heal.Anchor.Hit > 0)
                            AddAnchored(state, anchors, token, heal.At, heal.Anchor, () => OweDutyHeal(state, ghost));
                        else
                            Add(heal.At, () => OweDutyHeal(state, ghost));
                    }
                    continue;
                }
                var copy = heal;
                if (heal.Anchor.Hit > 0)
                    AddAnchored(state, anchors, token, heal.At, heal.Anchor, () => PlayIncomingHeal(state, copy));
                else
                    Add(heal.At, () => PlayIncomingHeal(state, copy));
                counts.Heals++;
            }

            foreach (var entry in byTime)
            {
                if (TeaIncomingChoice.SkippedByCut(entry.Key, cut))
                    continue;
                var actions = entry.Value;
                ScheduleInSegment(state, entry.Key, () =>
                {
                    foreach (var action in actions)
                    {
                        if (!state.Active || state.Token != token)
                            return;
                        try
                        {
                            action();
                        }
                        catch (Exception error)
                        {
                            _host.LogWarning("【首領傷害】假隊友計畫執行失敗：" + error.Message);
                        }
                    }
                }, "首領傷害：假隊友計畫");
            }

            var summary = Summarize(skipped);
            if (skippedHeals != 0)
                summary += (summary.Length == 0 ? string.Empty : "；") + FormattableString.Invariant($"治療 {skippedHeals} 筆");
            counts.SkippedSummary = summary;
            counts.Anchored = anchors.Values.Sum(list => list.Count);
            return counts;
        }

        /// <summary>在這一段的 at 秒（段落的時間）執行；已經過了就現在執行（同 ScheduleAtOrNow，但零點是段落的零點）。</summary>
        private void ScheduleInSegment(IncomingState state, double at, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, state.Zero + at), action, name);

        /// <summary>假隊友計畫裡這個預設決定不放的狀態（同絕 光暗未來殲滅戰的 SkipPlannedStatus）。呼叫 StartIncoming 的預設覆寫；預設全部照放。</summary>
        protected virtual bool SkipPlannedStatus(IncomingPhase phase, PlannedStatus planned) => false;

        /// <summary>假隊友計畫裡這個預設決定不放的技能演出，見 <see cref="SkipPlannedStatus"/>。</summary>
        protected virtual bool SkipPlannedCast(IncomingPhase phase, PlannedCast cast) => false;

        // ── 假補師把坦克補滿（同絕 光暗未來殲滅戰，使用者 2026-12-16 決定）──
        // 在紀錄的治療之外另外補，不分段落，一直跑到關閉；練習者本人是補師（不是示範模式）時那一位不代補。規則與數值見 IncomingTopUp（〔自訂〕）。

        /// <summary>每 IncomingTopUp.Interval ÷ 2 秒輪到下一位補師（H1、H2 交替），補血量比例最低、沒滿血的坦克；關閉後不再排下一次。</summary>
        private void ScheduleTankTopUp(IncomingState state, int healerIndex)
        {
            Scheduler.Schedule(Scheduler.ElapsedSeconds + IncomingTopUp.Interval / 2, () =>
            {
                if (!state.Active)
                    return;
                try
                {
                    TopUpTank(state, IncomingTopUp.HealerSlots[healerIndex]);
                }
                catch (Exception error)
                {
                    if (state.TopUpWarned.TryAdd(0, 0))
                        _host.LogWarning("【首領傷害】假補師補坦克失敗（只記一次）：" + error.Message);
                }
                ScheduleTankTopUp(state, (healerIndex + 1) % IncomingTopUp.HealerSlots.Length);
            }, "首領傷害：假補師補坦克");
        }

        private void TopUpTank(IncomingState state, int healer)
        {
            if (!IncomingTopUp.Acts(healer, state.PracticeSlot, state.Demo))
            {
                OweTopUp(state);
                return;
            }
            if (!IsAlive(healer))
                return;
            var tanks = new List<TankHp>();
            foreach (var slot in IncomingTopUp.TankSlots)
            {
                var alive = IsAlive(slot);
                var entity = alive ? Scene.Party[slot].Entity : null;
                tanks.Add(new TankHp(slot, alive, alive ? entity.Hp : 0, alive ? entity.MaxHp : 0));
            }
            var picked = IncomingTopUp.PickTank(tanks);
            if (picked < 0)
                return;
            var target = Scene.Party[picked];
            var amount = (uint)Math.Round(IncomingTopUp.Amount(target.Entity.Hp, target.Entity.MaxHp));
            if (amount == 0)
                return;
            state.Duty.Sync(picked, target.Entity.Hp, target.Entity.MaxHp);
            PlayerActionRules.RestoreHp(target.Entity, amount);
            state.Duty.Mark(picked, target.Entity.Hp, target.Entity.MaxHp);
            ShowIncomingNumber(state, target, 0, true, amount, Scene.Party[healer].Id);
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者是補師（非示範）、輪到練習者那一位補坦克時，不代補，改記成練習者欠那位坦克的血：
        /// 照計畫時的坦克血量（實際 ＋ 欠量）挑要補的坦克與量，規則同 TopUpTank（見 TeaIncomingDuty）。練習者已陣亡也一樣記。
        /// </summary>
        private void OweTopUp(IncomingState state)
        {
            var tanks = new List<TankHp>();
            foreach (var slot in IncomingTopUp.TankSlots)
            {
                var alive = IsAlive(slot);
                var entity = alive ? Scene.Party[slot].Entity : null;
                if (!alive)
                {
                    tanks.Add(new TankHp(slot, false, 0, 0));
                    continue;
                }
                state.Duty.Sync(slot, entity.Hp, entity.MaxHp);
                tanks.Add(new TankHp(slot, true, entity.Hp + state.Duty.Gap(slot, entity.Hp, entity.MaxHp), entity.MaxHp));
            }
            var picked = IncomingTopUp.PickTank(tanks);
            if (picked < 0)
                return;
            var tank = tanks.First(entry => entry.Slot == picked);
            var target = Scene.Party[picked].Entity;
            state.Duty.Owe(picked, IncomingTopUp.Amount(tank.Hp, tank.MaxHp), target.Hp, target.MaxHp);
        }

        /// <summary>繁中服分支（2026-12-20）：練習者那一格在紀錄裡這時補別人的量，記成練習者欠那位隊員的血（見 TeaIncomingDuty）。</summary>
        private void OweDutyHeal(IncomingState state, PlannedHeal heal)
        {
            if (!state.Active || !IsAlive(heal.Target))
                return;
            var target = Scene.Party[heal.Target].Entity;
            state.Duty.Sync(heal.Target, target.Hp, target.MaxHp);
            state.Duty.Owe(heal.Target, heal.Amount * HpScale(state, target.MaxHp, heal.Target), target.Hp, target.MaxHp);
        }

        /// <summary>
        /// 繁中服分支（2026-12-20）：練習者那一格在紀錄裡這時放的減傷、護盾登記到責任帳（不放在任何人身上），算「照計畫」的傷害用。
        /// 護盾的量同 PlayIncomingStatus：紀錄裡這一次的大小（沒有時用中位數）× HpScale(目標)。
        /// </summary>
        private void RecordDutyStatus(IncomingState state, PlannedStatus planned, bool onlyIfMissing)
        {
            if (!state.Active)
                return;
            var now = Scheduler.ElapsedSeconds;
            var shield = 0.0;
            if (planned.Target >= 0 && planned.Target < Scene.Party.Count && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
            {
                var maxHp = Scene.Party[planned.Target]?.Entity?.MaxHp ?? 0;
                shield = (planned.Shield > 0 ? planned.Shield : size) * HpScale(state, maxHp, planned.Target);
            }
            // 持續 0 秒是常駐（同 TeaIncomingChoice.PlacedUntil）；零點已生效的照 PlaceCarried 的規則（onlyIfMissing，見 TeaIncomingDuty.AddPlanned）。
            state.Duty.AddPlanned(new TeaDutyStatus(now, TeaIncomingChoice.PlacedUntil(now, planned.Seconds), planned.Target, planned.Status, shield), onlyIfMissing);
        }

        /// <summary>
        /// 出招前的血量（繁中服分支，2026-12-20，整合；離線存活推算 TeaIncomingSurvival 找到的問題）：P2～P4 首領的一招結算前，
        /// 查紀錄那一場同一招（段落時間相差 TeaIncomingChoice.HpCheckpointWindow 秒內最近的一下）被打到的人結算前的血量比例〔FF Logs〕
        /// （TeaIncomingData.HpCheckpoints），被打到的人比這個少時，同一組的假補師（TeaIncomingChoice.HpCheckpointHealer：MT、H1、D1、D3 由 H1 補，
        /// ST、H2、D2、D4 由 H2 補〔自訂〕）補到這個比例（只補不扣）。補師陣亡、或補師是練習者本人（不是示範模式，IncomingTopUp.Acts）時不補：
        /// 你練補師時你那一組要自己補，不補就會死。
        /// 原因：模擬的分配（號碼、判決、分工）是隨機的，紀錄的治療補的是那一場被打的人；換了人時被打的人補不滿，處理正確也會被下一個全體攻擊打死
        /// （P3 淨化射線：非坦克未減傷約 0.9 倍血量，15 場結算前幾乎都滿血）。P1 沒有資料（綁定出招次數），不做事。失敗只記一次警告，不影響結算。
        /// 繁中服分支（2026-12-20，保底與責任）：每一位都先 Sync、補完 Mark（這段補血不算練習者的），再把「照計畫」的血量也補到同一個比例
        /// （TeaIncomingDuty.TopUpTo）。補師是練習者本人（非示範）時不真的補，但照計畫的血量照補：沒補到的部分算練習者欠的；練習者已陣亡也一樣
        /// （同 OweTopUp）。模擬的補師陣亡時兩邊都不補（陣亡本身已經是後果，之後被連帶打死的照保底規則判定）。
        /// 繁中服分支（2026-12-20，最終審查：出招前的血量也會補練習者本人，前一招沒開減傷多吃的傷害會被補回來）：練習者本人（非示範）
        /// 只補到「照計畫的血量補到這個比例後，再扣掉練習者自己的欠量」：照做時欠量約 0（離線推算驗證），補法和以前相同；
        /// 自己沒開減傷、沒補自己多吃的傷害，留到下一招（欠量不被這一步抹掉）。模擬隊員照舊補到這個比例（照計畫的血量也補到這個比例）。
        /// </summary>
        private void ApplyHpCheckpoints(IncomingState state, uint abilityId, int[] slots)
        {
            try
            {
                IncomingPhase data;
                double at;
                lock (state.AnchorGate)
                {
                    data = state.PhaseData;
                    at = Scheduler.ElapsedSeconds - state.Zero;
                }
                var checkpoint = TeaIncomingChoice.FindHpCheckpoint(TeaIncomingData.HpCheckpoints(data), abilityId, at);
                if (checkpoint == null)
                    return;
                foreach (var slot in slots)
                {
                    var healer = TeaIncomingChoice.HpCheckpointHealer(slot);
                    if (!IsAlive(slot))
                        continue;
                    var acts = IncomingTopUp.Acts(healer, state.PracticeSlot, state.Demo);
                    if (acts && !IsAlive(healer))
                        continue;
                    var target = Scene.Party[slot];
                    var fraction = TeaIncomingChoice.HpCheckpointFraction(checkpoint.Value, slot);
                    if (double.IsNaN(fraction))
                        continue;
                    var maxHp = target.Entity.MaxHp;
                    var before = target.Entity.Hp;
                    state.Duty.Sync(slot, before, maxHp);
                    // 這個比例對應的血量（從 0 補起的量就是目標血量）。
                    var goal = TeaIncomingChoice.HpCheckpointTopUp(0, maxHp, fraction);
                    // 練習者本人（非示範）從照計畫的血量（實際 ＋ 自己的欠量）算要補多少，補完欠量不變。
                    var from = !state.Demo && slot == state.PracticeSlot ? Math.Min(maxHp, before + state.Duty.Gap(slot, before, maxHp)) : before;
                    var amount = acts ? (uint)TeaIncomingChoice.HpCheckpointTopUp(from, maxHp, fraction) : 0u;
                    if (amount > 0)
                        PlayerActionRules.RestoreHp(target.Entity, amount);
                    state.Duty.Mark(slot, target.Entity.Hp, maxHp);
                    state.Duty.TopUpTo(slot, goal, before, target.Entity.Hp, maxHp);
                    if (amount == 0)
                        continue;
                    ShowIncomingNumber(state, target, 0, true, amount, Scene.Party[healer].Id);
                    _host.LogVerbose(FormattableString.Invariant(
                        $"【首領傷害】出招前的血量：{Roles[healer]} 把 {Roles[slot]} 補到 {fraction:0%}（紀錄 {checkpoint.Value.At:0.0} 秒同一招，補 {amount}）。"));
                }
            }
            catch (Exception error)
            {
                if (state.HpCheckpointWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】出招前的血量補不上（只記一次）：" + error.Message);
            }
        }

        // ── 綁定在首領出招上的計畫項目（同絕 光暗未來殲滅戰）──
        // 產生器把紀錄裡離某一次出招 2 秒內的狀態與治療綁在那一次上（IncomingAnchor），執行時看模擬實際打下來的那一次，不看秒數。
        // 出招的算法（不含普攻、不分技能、相隔超過 HitGap 秒算下一次）兩邊相同（IncomingHitCounter）；P1A、P1B 各自從 1 數起。〔自訂〕

        /// <summary>模擬的出招和紀錄的時間差超過這麼多秒時不信綁定（次數對不上），照紀錄的時間放。〔自訂〕</summary>
        private const double IncomingAnchorTolerance = 3.0;

        /// <summary>算這一下是第幾次出招：開始新的一次時回傳次數，同一次的後續、目前段落的普攻回傳 0。</summary>
        private int CountIncomingHit(IncomingState state, uint abilityId)
        {
            lock (state.AnchorGate)
            {
                var autos = state.PhaseData?.Autos;
                var isAuto = autos != null && Array.IndexOf(autos, abilityId) >= 0;
                var now = Scheduler.ElapsedSeconds;
                var hit = state.Hits.Register(now, isAuto);
                if (hit > 0)
                    ScheduleAnchoredAfter(state, hit, now);
                return hit;
            }
        }

        /// <summary>
        /// 登記一個綁定項目到 anchors（token：登記時的段落）。Offset ≤ 0：照紀錄的時間排一次（沒放過才放），第 Hit 次出招的第一下結算前再補放。
        /// Offset ＞ 0：等第 Hit 次出招；到紀錄的時間那一次還沒來就再等 IncomingAnchorTolerance 秒，之後照樣放。
        /// </summary>
        private void AddAnchored(IncomingState state, Dictionary<int, List<AnchoredItem>> anchors, int token, double at, IncomingAnchor anchor, Action run)
        {
            // 起點之前的不登記也不放（同 ScheduleIncomingPlan）。
            if (TeaIncomingChoice.SkippedByCut(at, state.Cut))
                return;
            var item = new AnchoredItem { Run = run, At = state.Zero + at, Offset = anchor.Offset, Token = token };
            if (!anchors.TryGetValue(anchor.Hit, out var list))
                anchors[anchor.Hit] = list = new List<AnchoredItem>();
            list.Add(item);
            ScheduleInSegment(state, at, () =>
            {
                if (state.Token != token)
                    return;
                if (anchor.Offset <= 0)
                {
                    RunAnchored(state, item);
                    return;
                }
                bool came;
                lock (state.AnchorGate)
                    came = state.Token == token && state.Hits.Count >= anchor.Hit;
                if (came)
                {
                    // 那一次已經來了：時間差在容許內時已經排好，這裡不做事；超過容許（次數對不上）就照紀錄的時間放。
                    if (Volatile.Read(ref item.State) == AnchoredItem.Waiting)
                        RunAnchored(state, item);
                    return;
                }
                Scheduler.Schedule(Scheduler.ElapsedSeconds + IncomingAnchorTolerance, () =>
                {
                    if (Volatile.Read(ref item.State) == AnchoredItem.Waiting)
                        RunAnchored(state, item);
                }, "首領傷害：假隊友計畫（等不到出招）");
            }, "首領傷害：假隊友計畫（綁定）");
        }

        /// <summary>第 hit 次出招的第一下結算前：放還沒放的「之前」項目（時間差在容許內的）。在排程器的執行緒呼叫。</summary>
        private void RunAnchoredBefore(IncomingState state, int hit)
        {
            if (!state.Anchors.TryGetValue(hit, out var list))
                return;
            var now = Scheduler.ElapsedSeconds;
            foreach (var item in list)
            {
                if (item.Offset <= 0 && Math.Abs(item.At - item.Offset - now) <= IncomingAnchorTolerance)
                    RunAnchored(state, item);
            }
        }

        /// <summary>第 hit 次出招的第一下在 first 打下來：把「之後」項目排在 first + Offset（時間差在容許內的）。呼叫端持有 AnchorGate。</summary>
        private void ScheduleAnchoredAfter(IncomingState state, int hit, double first)
        {
            if (!state.Anchors.TryGetValue(hit, out var list))
                return;
            foreach (var item in list)
            {
                if (item.Offset <= 0 || Math.Abs(item.At - item.Offset - first) > IncomingAnchorTolerance)
                    continue;
                if (Interlocked.CompareExchange(ref item.State, AnchoredItem.Scheduled, AnchoredItem.Waiting) != AnchoredItem.Waiting)
                    continue;
                var target = item;
                // token 由 RunAnchored 檢查（item.Token）：排好之後換了段落就不放。
                Scheduler.Schedule(first + item.Offset, () => RunAnchored(state, target), "首領傷害：假隊友計畫（出招後）");
            }
        }

        /// <summary>放一個綁定項目，每個只放一次；登記它的段落已經換掉（token 不同）時不放。</summary>
        private void RunAnchored(IncomingState state, AnchoredItem item)
        {
            if (!state.Active || state.Token != item.Token || Interlocked.Exchange(ref item.State, AnchoredItem.Done) == AnchoredItem.Done)
                return;
            try
            {
                item.Run();
            }
            catch (Exception error)
            {
                _host.LogWarning("【首領傷害】假隊友計畫執行失敗：" + error.Message);
            }
        }

        /// <summary>
        /// 放計畫裡的一個狀態。onlyIfMissing：接續上一段時零點已生效的狀態，只補上一段沒放到的——目標身上還有同一來源的同一個狀態，
        /// 或這一輪的計畫放過、照持續時間還沒到期（在模擬裡被打破的護盾、被蓋掉的減傷）都不放，不把剩餘或打破的護盾重設成滿的、
        /// 持續時間也不重算（繁中服分支，2026-12-19；審查修正：原本只看身上有沒有，見 TeaIncomingChoice.PlaceCarried）。
        /// 每次放成功都記下到期時間（IncomingState.PlacedStatuses），給之後的段落判斷。
        /// </summary>
        private void PlayIncomingStatus(IncomingState state, PlannedStatus planned, bool onlyIfMissing = false)
        {
            if (!state.Active || !IsAlive(planned.Source))
                return;
            SimActor target;
            if (planned.Target < 0)
            {
                // −1＝目前段落的主要首領，−2＝第二個首領；這一段沒有第二個首領時略過，每一段只記一次。
                target = planned.Target == -2 ? PhaseSecondBoss(state) : PhaseBoss(state);
                if (target == null && planned.Target == -2)
                {
                    if (state.SecondBossWarnedToken != state.Token)
                    {
                        state.SecondBossWarnedToken = state.Token;
                        _host.LogSim($"【首領傷害】{TeaIncomingChoice.SegmentLabel(state.Segment)} 沒有第二個首領，略過計畫裡對第二個首領的減傷。");
                    }
                    return;
                }
                if (target == null || !target.IsActive || target.Entity.Hp == 0)
                    return;
            }
            else
            {
                if (!IsAlive(planned.Target))
                    return;
                target = Scene.Party[planned.Target];
            }
            var source = Scene.Party[planned.Source];
            var key = (target.Id, planned.Status, source.Id);
            if (onlyIfMissing)
            {
                var present = ReadIncomingStatuses(state, target).Pairs.Contains((planned.Status, source.Id));
                var placedUntil = state.PlacedStatuses.TryGetValue(key, out var until) ? until : double.NegativeInfinity;
                if (!TeaIncomingChoice.PlaceCarried(present, placedUntil, Scheduler.ElapsedSeconds))
                    return;
            }
            if (planned.Target >= 0 && TeaIncomingData.ShieldSize.TryGetValue(planned.Status, out var size))
            {
                // 護盾用 SetShieldStatus（受傷就會打破的狀態），帳本吸收完時 BreakShields 才移除得掉。
                // StatusApplied 會先用中位數登記；這裡再寫一次，改成紀錄裡這一次的實際大小（有的話）。
                Scene.EntityManager.SetShieldStatus(target, planned.Status, planned.Seconds, IncomingStatusParam(planned.Status), source);
                state.PlacedStatuses[key] = TeaIncomingChoice.PlacedUntil(Scheduler.ElapsedSeconds, planned.Seconds);
                var amount = planned.Shield > 0 ? planned.Shield : size;
                state.Ledger.Add(target.Id, planned.Status, source.Id, amount * HpScale(state, target.Entity.MaxHp, planned.Target));
                RefreshShieldBar(state, target, ReadIncomingStatuses(state, target));
            }
            else
            {
                // 繁中服分支（2026-12-19，審查修正）：只放圖示的狀態（團輔、持續回復）先看狀態槽的空格，不夠時不放（見檔頭）。
                if (TeaIncomingChoice.IsIconOnlyStatus(planned.Status) && !IconStatusFits(state, target, planned.Status, source))
                    return;
                target.SetStatus(planned.Status, planned.Seconds, 0, source ?? target);
                state.PlacedStatuses[key] = TeaIncomingChoice.PlacedUntil(Scheduler.ElapsedSeconds, planned.Seconds);
                ApplyIncomingOverwrites(state);
            }
        }

        /// <summary>
        /// 只放圖示的狀態放得下嗎：同一來源的同一個狀態已經在身上（刷新，不佔新的格子），或前 30 格（Character.SetStatus 用的範圍）
        /// 至少還有 TeaIncomingChoice.IconStatusMinFreeSlots 格空的。讀不到狀態表時不放。放不下時記一次（每一輪首領傷害只記一次）。
        /// </summary>
        private bool IconStatusFits(IncomingState state, SimActor target, ushort status, SimActor source)
        {
            int free;
            bool refresh;
            try
            {
                var table = target.Entity.Native.StatusManager.ReadStatusTable();
                if (table == null)
                    return false;
                var size = Simulant.Game.FFCS.Client.Game.StatusManager.StatusSize;
                var slots = Math.Min(30, table.Length / size);
                free = 0;
                refresh = false;
                for (var slot = 0; slot < slots; slot++)
                {
                    var offset = slot * size;
                    var id = Simulant.Game.FFCS.Client.Game.StatusManager.ReadStatusId(table, offset);
                    if (id == 0)
                        free++;
                    else if (id == status && BitConverter.ToUInt32(table, offset + 8) == source.Id)
                        refresh = true;
                }
            }
            catch (Exception)
            {
                return false;
            }
            if (TeaIncomingChoice.PlaceIconStatus(free, refresh))
                return true;
            if (state.IconSkipWarned.TryAdd(0, 0))
            {
                var slot = IncomingSlotOf(target);
                var who = slot >= 0 ? Roles[slot] : "首領";
                _host.LogSim(FormattableString.Invariant($"【首領傷害】{who} 的狀態槽只剩 {free} 格，略過計畫裡只放圖示的狀態（團輔、持續回復），留給機制與減傷（之後不再記）。"));
            }
            return false;
        }

        /// <summary>假隊友加上狀態時的參數：血印（2642）、泛血印（2643）給 5 層（同絕 光暗未來殲滅戰〔記錄檔〕），其他給 0。</summary>
        private static ushort IncomingStatusParam(ushort status)
            => status == 2642 || status == 2643 ? (ushort)5 : (ushort)0;

        private void PlayIncomingCast(IncomingState state, PlannedCast cast)
        {
            if (!state.Active || !IsAlive(cast.Source))
                return;
            var source = Scene.Party[cast.Source];
            // 繁中服分支（2026-12-19）議題 12：隊員在停手時段（SimActor.HoldStill，P4 靜止命令前後）內不放計畫裡的技能。
            // 這裡直接 ExecuteActionEffect，不經過隊員的自動攻擊，停手時段擋不到，所以自己檢查（瞬發，讀條秒數 0）。
            // 繁中服分支（2026-12-19）：P2～P4 也有隊友施放計畫了，靜止命令前後的施放會略過（狀態與減傷照計畫另外附加，不受影響）。
            // 繁中服分支（2026-12-23）：騎士開著翅膀時也不攻擊。翅膀不再使用停手時段（提前收起時要能單獨解除），所以另外檢查。
            if (source.HoldStillBlocksAction() || state.Wings?.IsOpen(source) == true)
                return;
            SimActor target;
            if (cast.Target < 0)
            {
                // 紀錄的對象是首領或範圍技能：能對敵人用的朝首領（目前段落的主要首領）放，其他（團隊減傷等）對自己放。
                var boss = PhaseBoss(state);
                target = IsHostileAction(cast.Action) && boss != null && boss.IsActive ? boss : source;
            }
            else
            {
                if (!IsAlive(cast.Target))
                    return;
                target = Scene.Party[cast.Target];
            }
            source.ExecuteActionEffect(cast.Action, target);
        }

        private void PlayIncomingHeal(IncomingState state, PlannedHeal heal)
        {
            if (!state.Active || (heal.Source >= 0 && !IsAlive(heal.Source)) || !IsAlive(heal.Target))
                return;
            // 練習者本人的自然回復不放：練習者用外掛自己的自然回復（同絕 光暗未來殲滅戰）。重播時例外，見 IsReplayPracticeRegeneration。
            var replayRegeneration = IsReplayPracticeRegeneration(state, heal);
            if (!replayRegeneration && heal.Ability == TeaIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot && !state.Demo)
                return;
            var factor = replayRegeneration ? 1 : IncomingPlan.HealFactor(heal.Source, state.PracticeSlot, state.Demo);
            if (factor == 0)
                return;
            var target = Scene.Party[heal.Target];
            var amount = (uint)Math.Max(0, Math.Round(heal.Amount * factor * HpScale(state, target.Entity.MaxHp, heal.Target)));
            if (amount == 0)
                return;
            // 繁中服分支（2026-12-20）：模擬隊員的治療前後登記血量，這段變化不算練習者補的（見 TeaIncomingDuty）。
            state.Duty.Sync(heal.Target, target.Entity.Hp, target.Entity.MaxHp);
            PlayerActionRules.RestoreHp(target.Entity, amount);
            state.Duty.Mark(heal.Target, target.Entity.Hp, target.Entity.MaxHp);
            var status = heal.Tick && heal.Ability >= 1000000 ? (ushort)(heal.Ability - 1000000) : (ushort)0;
            ShowIncomingNumber(state, target, status, true, amount, heal.Source >= 0 ? Scene.Party[heal.Source].Id : target.Id);
        }

        /// <summary>
        /// 重播一場非示範的紀錄時，練習者那一格的自然回復照紀錄放（同絕 光暗未來殲滅戰）：重播時那一格由替身站位，外掛自己的自然回復只作用在本機角色。
        /// </summary>
        private static bool IsReplayPracticeRegeneration(IncomingState state, PlannedHeal heal)
            => state.Replay && !state.Demo && heal.Ability == TeaIncomingData.RegenerationAbility && heal.Target == state.PracticeSlot;

        private static PlanItem ToPlanItem(PlannedStatus planned)
            => new PlanItem(planned.At, planned.Source, planned.Target, planned.Status, planned.Buster);

        /// <summary>職能技能（鐵壁、雪仇、牽制、昏亂）的技能編號對應到它的狀態，其他回傳 0。</summary>
        private static ushort RoleActionStatus(uint action)
        {
            switch (action)
            {
                case 7531: return 1191; // 鐵壁
                case 7535: return 1193; // 雪仇
                case 7549: return 1195; // 牽制
                case 7560: return 1203; // 昏亂
                default: return 0;
            }
        }

        /// <summary>記下計畫裡應該有的減傷（只收減傷表裡的；護盾常常已經吸收完，列出來會誤導）。start 是排程器的絕對秒數。</summary>
        private static void AddExpected(IncomingState state, double start, float seconds, int target, ushort status)
        {
            if (!TeaIncomingData.Mitigations.ContainsKey(status))
                return;
            lock (state.Expected)
                state.Expected.Add(new IncomingWindow
                {
                    Start = start,
                    End = seconds > 0 ? start + seconds : double.PositiveInfinity,
                    Target = target,
                    Status = status,
                });
        }

        private static string Summarize(IEnumerable<string> names)
            => string.Join("、", names.Where(name => !string.IsNullOrEmpty(name)).GroupBy(name => name)
                .Select(group => group.Count() > 1 ? FormattableString.Invariant($"{group.Key}×{group.Count()}") : group.Key));

        // ── 狀態、名稱 ──

        /// <summary>首領傷害的主要首領（Target −1 的計畫、IncomingHit 沒給 source 時讀首領方減傷的對象）。呼叫 StartIncoming 的預設依段落覆寫；預設 null。</summary>
        protected virtual SimActor IncomingBoss => null;

        /// <summary>
        /// 首領傷害的第二個首領：P1A（活水之手）和主要首領共用計畫裡首領方的減傷（Target −1），它出招時兩隻身上的都算；
        /// P2（巡航驅逐者）有自己的 Target −2，計畫的 −2 放在它身上，它出招時只讀它自己身上的（見 IncomingHit、TeaIncomingChoice.SecondBossSharesPlan）。沒有時 null。
        /// </summary>
        protected virtual SimActor IncomingSecondBoss => null;

        /// <summary>目前段落的主要首領：開始這一段的預設（PhasePreset）的 IncomingBoss；還沒有時用自己的。</summary>
        private SimActor PhaseBoss(IncomingState state) => state.PhasePreset?.IncomingBoss ?? IncomingBoss;

        /// <summary>目前段落的第二個首領（PhasePreset 的 IncomingSecondBoss）；沒有時 null。</summary>
        private static SimActor PhaseSecondBoss(IncomingState state) => state.PhasePreset?.IncomingSecondBoss;

        /// <summary>小隊裡的位置；不在小隊裡（例如示範模式的本人）回傳 -1。</summary>
        private int IncomingSlotOf(SimActor actor)
        {
            if (actor == null)
                return -1;
            var party = Scene.Party;
            var slot = party.IndexOf(actor);
            if (slot >= 0)
                return slot;
            for (var i = 0; i < party.Count; i++)
                if (party[i] != null && party[i].Id == actor.Id)
                    return i;
            return -1;
        }

        private MitigationResult HitMitigation(DamageKind kind, SimActor actor, IncomingStatusSnapshot statuses, IncomingStatusSnapshot boss)
            => HitMitigationRules.Resolve(kind, actor, Scene.Party, statuses.Ids, statuses.Pairs, boss.Ids, TeaIncomingData.Mitigations);

        /// <summary>讀目標身上全部的狀態（不分哪個管理器加的）：狀態編號與施放者。直接讀遊戲的狀態表，不取任何管理器的鎖。讀不到時當成沒有狀態，並記一次警告。</summary>
        private IncomingStatusSnapshot ReadIncomingStatuses(IncomingState state, SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return IncomingStatusSnapshot.Empty;
            try
            {
                var table = actor.Entity.Native.StatusManager.ReadStatusTable();
                if (table == null)
                    return IncomingStatusSnapshot.Empty;
                var snapshot = new IncomingStatusSnapshot();
                var size = Simulant.Game.FFCS.Client.Game.StatusManager.StatusSize;
                for (var offset = 0; offset + size <= table.Length; offset += size)
                {
                    var id = Simulant.Game.FFCS.Client.Game.StatusManager.ReadStatusId(table, offset);
                    if (id == 0)
                        continue;
                    snapshot.Ids.Add(id);
                    snapshot.Pairs.Add((id, BitConverter.ToUInt32(table, offset + 8)));
                }
                return snapshot;
            }
            catch (Exception error)
            {
                if (state.StatusReadWarned.TryAdd(0, 0))
                    _host.LogWarning("【首領傷害】讀取狀態失敗（只記一次），當成沒有減傷：" + error.Message);
                return IncomingStatusSnapshot.Empty;
            }
        }

        private static readonly ConcurrentDictionary<uint, string> IncomingActionNames = new ConcurrentDictionary<uint, string>();
        private static readonly ConcurrentDictionary<ushort, string> IncomingStatusNames = new ConcurrentDictionary<ushort, string>();
        private static readonly ConcurrentDictionary<uint, bool> IncomingHostileActions = new ConcurrentDictionary<uint, bool>();

        /// <summary>
        /// 技能名稱：首領的招式先用資料的名稱（TeaIncomingData.Names，產生器的中文名稱，同一招在不同場合用括號區分；
        /// 普攻在技能表沒有名稱，以前日誌會寫成「未命名_4978」，繁中服分支 2026-12-19），其他用遊戲的技能表（繁中客戶端）；查不到時用 fallback。
        /// </summary>
        private static string IncomingActionName(uint id, string fallback)
            => TeaIncomingData.Names.TryGetValue(id, out var known) && !string.IsNullOrEmpty(known) ? known : IncomingActionNames.GetOrAdd(id, key =>
            {
                try
                {
                    if (GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(key, out var row))
                    {
                        var name = row.Name.ExtractText();
                        if (!string.IsNullOrEmpty(name))
                            return name;
                    }
                }
                catch (Exception)
                { /* 查不到名稱時用備用名稱。 */
                }
                return fallback;
            });

        /// <summary>狀態名稱（遊戲的 Status 表，繁中客戶端）；查不到時用「狀態 編號」。</summary>
        private static string IncomingStatusName(ushort id)
            => IncomingStatusNames.GetOrAdd(id, key =>
            {
                try
                {
                    if (GameDataService.Instance.GetSheet<StatusRow>().TryGetRow(key, out var row))
                    {
                        var name = row.Name.ExtractText();
                        if (!string.IsNullOrEmpty(name))
                            return name;
                    }
                }
                catch (Exception)
                { /* 查不到名稱時用編號。 */
                }
                return FormattableString.Invariant($"狀態 {key}");
            });

        private static bool IsHostileAction(uint id)
            => IncomingHostileActions.GetOrAdd(id, key =>
            {
                try
                {
                    return GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(key, out var row) && row.CanTargetHostile;
                }
                catch (Exception)
                {
                    return false;
                }
            });

        // ── 資料型別 ──

        private sealed class IncomingState
        {
            /// <summary>模擬騎士開翅膀（繁中服分支，2026-12-23）；null＝改版前錄的重播。</summary>
            internal WingPlayback Wings;
            internal volatile bool Active = true;
            internal readonly ShieldLedger Ledger = new ShieldLedger();
            internal SimEntityManager Owner;
            /// <summary>這一輪的配置（開啟時決定，之後不變）。</summary>
            internal TeaLineup Lineup;
            /// <summary>小隊成員的實體編號 → 位置（開始時記下，之後不變，可以在任何執行緒讀）。</summary>
            internal IReadOnlyDictionary<uint, int> SlotById;
            internal int PracticeSlot;
            internal bool Demo;
            /// <summary>這一場是重播（開始時記下）。</summary>
            internal bool Replay;
            internal bool StandInJobMatches;
            internal uint PracticeJob;
            internal Dictionary<uint, double> PracticeHeals;
            /// <summary>繁中服分支（2026-12-20）：練習者本人的角色編號（非示範；示範模式 0），分辨狀態與護盾是不是練習者放的。</summary>
            internal uint PracticeId;
            /// <summary>繁中服分支（2026-12-20）：保底與責任歸屬（見 TeaIncomingDuty）。</summary>
            internal readonly TeaIncomingDuty Duty = new TeaIncomingDuty();
            internal readonly ConcurrentDictionary<ushort, byte> WarnedShields = new ConcurrentDictionary<ushort, byte>();
            internal readonly ConcurrentDictionary<uint, byte> UnknownAbilities = new ConcurrentDictionary<uint, byte>();
            internal readonly ConcurrentDictionary<int, byte> StatusReadWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> FlyTextWarned = new ConcurrentDictionary<int, byte>();
            internal readonly ConcurrentDictionary<int, byte> ShieldBarWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>每個隊員上次送出的護盾百分比（實體編號 → 0～100）。</summary>
            internal readonly ConcurrentDictionary<uint, byte> ShieldBars = new ConcurrentDictionary<uint, byte>();
            /// <summary>StatusApplied 記下的減傷施加（目標、狀態、施放者），依順序由 ApplyIncomingOverwrites 處理。</summary>
            internal readonly ConcurrentQueue<(uint Target, ushort Status, uint Source)> PendingOverwrites = new ConcurrentQueue<(uint Target, ushort Status, uint Source)>();
            /// <summary>目前段落的計畫裡應該有的減傷與護盾（排程器的絕對秒數），死亡回報用；包含練習者自己該開的。換段落時清掉。</summary>
            internal readonly List<IncomingWindow> Expected = new List<IncomingWindow>();
            // ── 目前的段落：由 BeginIncomingSegment 在 AnchorGate 內換掉 ──
            /// <summary>段落的編號：每次開始一段加一。排程的計畫與綁定記下排程時的值，執行時不同就不放。</summary>
            internal volatile int Token;
            internal volatile bool HasSegment;
            internal TeaIncomingSegment Segment;
            internal volatile IncomingPhase PhaseData;
            /// <summary>呼叫 StartIncoming 開始目前段落的預設（用來找首領）。</summary>
            internal volatile TeaPreset PhasePreset;
            /// <summary>目前段落的零點（排程器的絕對秒數）。</summary>
            internal double Zero;
            /// <summary>目前段落起點之前要略過的秒數（段落的時間），見 TeaIncomingChoice.Cut。</summary>
            internal double Cut;
            /// <summary>綁定在目前段落第幾次出招上的計畫項目（每一段建好一份再整份換上，之後只讀）。</summary>
            internal volatile Dictionary<int, List<AnchoredItem>> Anchors = new Dictionary<int, List<AnchoredItem>>();
            internal int AnchoredCount;
            internal readonly object AnchorGate = new object();
            /// <summary>目前段落的出招計數（用該段的 HitGap），由 AnchorGate 保護。</summary>
            internal IncomingHitCounter Hits = new IncomingHitCounter(1.0);
            /// <summary>已經寫過「沒有第二個首領」的段落 token（每一段只記一次；只在排程器的執行緒讀寫）。</summary>
            internal int SecondBossWarnedToken;
            /// <summary>假補師補坦克失敗的警告只記一次。</summary>
            internal readonly ConcurrentDictionary<int, byte> TopUpWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>出招前的血量（ApplyHpCheckpoints）失敗的警告只記一次。繁中服分支（2026-12-20，整合）。</summary>
            internal readonly ConcurrentDictionary<int, byte> HpCheckpointWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>狀態槽不夠、略過只放圖示的狀態，只記一次。</summary>
            internal readonly ConcurrentDictionary<int, byte> IconSkipWarned = new ConcurrentDictionary<int, byte>();
            /// <summary>目前段落零點時已生效的狀態要不要照放（TeaIncomingChoice.ReplayCarried；BeginIncomingSegment 設定）。</summary>
            internal volatile bool ReplayCarried = true;
            /// <summary>
            /// 這一輪的計畫放過的狀態（目標、狀態、施放者的實體編號）→ 最後一次照持續時間算的到期時間（排程器秒數），跨段落保留；
            /// 接續上一段時判斷零點時已生效的狀態要不要補（TeaIncomingChoice.PlaceCarried）。繁中服分支（2026-12-19，審查修正）。
            /// </summary>
            internal readonly ConcurrentDictionary<(uint Target, ushort Status, uint Source), double> PlacedStatuses =
                new ConcurrentDictionary<(uint Target, ushort Status, uint Source), double>();
            /// <summary>持續傷害中的位置（StartIncomingDot／StopIncomingDot），以自己為鎖。</summary>
            internal readonly Dictionary<int, IncomingDot> Dots = new Dictionary<int, IncomingDot>();
            /// <summary>持續傷害的時鐘在跑（由 Dots 的鎖保護）。</summary>
            internal bool DotTicking;
            /// <summary>持續傷害結算失敗的警告只記一次。</summary>
            internal readonly ConcurrentDictionary<int, byte> DotWarned = new ConcurrentDictionary<int, byte>();
        }

        /// <summary>一個位置的持續傷害（繁中服分支，2026-12-19）。</summary>
        private sealed class IncomingDot
        {
            internal string Label;
            internal SimActor Source;
            /// <summary>讓它持續的狀態（任一個在身上就繼續跳；空的＝不檢查），見 TeaIncomingChoice.DotHeld。</summary>
            internal ushort[] Holds;
            /// <summary>開始時的段落 token；和 IncomingState.Token 不同時不再跳。</summary>
            internal int Token;
        }

        private sealed class AnchoredItem
        {
            internal const int Waiting = 0, Scheduled = 1, Done = 2;
            internal Action Run;
            /// <summary>紀錄的時間（排程器的絕對秒數）。</summary>
            internal double At;
            internal double Offset;
            internal int State;
            /// <summary>登記時的段落 token；和 IncomingState.Token 不同時不放。</summary>
            internal int Token;
        }

        private struct IncomingWindow
        {
            internal double Start, End;
            internal int Target;
            internal ushort Status;
        }

        private sealed class IncomingStatusSnapshot
        {
            internal static readonly IncomingStatusSnapshot Empty = new IncomingStatusSnapshot();
            internal readonly HashSet<ushort> Ids = new HashSet<ushort>();
            internal readonly HashSet<(ushort Status, uint Source)> Pairs = new HashSet<(ushort Status, uint Source)>();

            /// <summary>兩隻首領身上的狀態合起來（首領方的減傷用；同一個狀態編號只算一次，IncomingMath 照 Ids 算）。</summary>
            internal static IncomingStatusSnapshot Union(IncomingStatusSnapshot a, IncomingStatusSnapshot b)
            {
                var union = new IncomingStatusSnapshot();
                union.Ids.UnionWith(a.Ids);
                union.Ids.UnionWith(b.Ids);
                union.Pairs.UnionWith(a.Pairs);
                union.Pairs.UnionWith(b.Pairs);
                return union;
            }

            /// <summary>
            /// 多一個當作在身上的狀態編號（IncomingHitAdjusted 的 assumedStatus，繁中服分支 2026-12-20）：只加在 Ids（減傷與死亡回報），
            /// 不加在 Pairs（護盾帳本照實際的來源）。回傳新的快照，不改原本的（Empty 是共用的）。
            /// </summary>
            internal static IncomingStatusSnapshot WithAssumed(IncomingStatusSnapshot statuses, ushort status)
            {
                var copy = new IncomingStatusSnapshot();
                copy.Ids.UnionWith(statuses.Ids);
                copy.Ids.Add(status);
                copy.Pairs.UnionWith(statuses.Pairs);
                return copy;
            }
        }

        private sealed class IncomingOutcome
        {
            internal int Slot;
            internal double Raw;
            internal MitigationResult Mitigation;
            internal IncomingStatusSnapshot TargetStatuses;
            internal IncomingStatusSnapshot BossStatuses;
            internal double Absorbed;
            internal uint Dealt;
            internal uint HpAfter;
            internal uint MaxHp;
            internal bool Died;
            internal bool Floored;
            /// <summary>出這一招的首領：−1 主要、−2 第二個（死亡回報只列那一個首領身上該有的減傷）。</summary>
            internal int BossTarget = -1;
            /// <summary>已含減傷的固定量（持續傷害）：日誌寫「這一跳」、不列減傷（繁中服分支，2026-12-19）。</summary>
            internal bool Fixed;
            /// <summary>繁中服分支（2026-12-20）：保底留 1 點血（照計畫打也會死，見 TeaIncomingDuty）。</summary>
            internal bool DutyFloored;
            /// <summary>繁中服分支（2026-12-20）：模擬隊員陣亡、照計畫的話會活著（差在練習者）。</summary>
            internal bool PracticeFault;
            /// <summary>繁中服分支（2026-12-20）：照計畫的話這一下後的血量。</summary>
            internal double IdealHpAfter = double.NaN;
        }
    }
}
