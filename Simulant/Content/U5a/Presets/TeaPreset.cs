using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰（絕 亞歷山大殲滅戰）依使用者記錄檔重現的各預設共用的基底（繁中服分支新增，2026-12-16）。
    /// 做法比照絕 光暗未來殲滅戰的 U7aPreset 與極 永恆黑暗殲滅戰的 NecronPreset：
    /// 每個階段一個「完整」預設，時間軸的零點是該階段在記錄檔裡的起點（Data/TeaSchedule.cs），全程把各階段依記錄檔的時間串起來。
    /// 共用的規則：易傷時再被打到陣亡、傷害遠超過血量直接陣亡、全員陣亡判定全滅、狂暴（時間切）全員陣亡、示範模式下替身一樣判定。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔（開場到 P4 時間切，第 6 次開怪是完整的一場）。
    /// </summary>
    internal abstract partial class TeaPreset : SimPresetBase<Scene>
    {
        // 繁中服分支：零點由 BeginTimeline／EmbedInto 設定，Now 與 Move 一律以它計時，不跟著子時間軸。
        private protected override bool ClockFollowsSubTimeline => false;

        public sealed override int TerritoryId => Scene.TerritoryId;
        public sealed override int Level => 80;
        public override WaymarkLayout Waymarks => Scene.TcWaymarks;
        public override string Author => "Claude（依 ACT 記錄檔）";
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        protected static Vector2 Center => Scene.Center;
        private readonly int _helperCount;
        private readonly HashSet<int> _marked = new HashSet<int>();
        private bool _failedSelf;
        private bool _wipeScheduled;
        private bool _complete;

        /// <param name="helperCount">本預設最多同時用到幾個輔助施法者（承載技能演出的假人）。串接時用最上層的數量。</param>
        protected TeaPreset(int helperCount = 16)
        {
            _helperCount = helperCount;
        }

        // ── 串接（全程把各階段串起來）──

        /// <summary>為 true 時本預設由另一個預設串接執行，不自行準備場景，也不自行結束本輪。</summary>
        internal bool Embedded { get; private set; }
        internal bool DirectEntry { get; set; }
        protected bool FromPreviousPhase => Embedded && !DirectEntry;
        private TeaPreset _root;
        /// <summary>串接流程最上層的預設；單獨執行時是自己。失誤紀錄、全滅判斷、共用的實體都記在這裡。</summary>
        protected TeaPreset Root => _root ?? this;
        private bool _embedCancelled;

        /// <summary>
        /// 當成子段落執行：先採用使用者單獨練習本預設時存下的選項，再把職能與示範模式改回父預設的值。
        /// 子段落一律從頭開始（不使用「從哪裡開始」的選項）。
        /// </summary>
        internal void Embed(TeaPreset parent)
        {
            AdoptRuntime(parent);
            LoadSavedOptions();
            AdoptRuntime(parent);
            Embedded = true;
            _root = parent.Root;
            StartSection = 0;
            PrepareExercise();
        }

        /// <summary>把子段落排進父時間軸：offset 為子段落零點相對父零點的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, TeaPreset parent, double offset)
        {
            Origin = parent.Origin + offset;
            timeline.At(offset, Guard(BuildExercise(), () => !_embedCancelled));
        }

        internal void EmbedPrepareActors(Action ready) => PrepareActors(ready);

        /// <summary>全程開場用：本階段從頭開始時隊員的位置。</summary>
        internal SimPosition EmbedInitialPosition(int slot) => InitialPartyPosition(slot, 0);

        /// <summary>全程開場用：以 origin 為零點執行本階段零點前的動作（開怪前的處理）。開場倒數由全程自己做。</summary>
        internal void EmbedPrelude(double origin)
        {
            Origin = origin;
            BeforeMainTimeline();
        }

        /// <summary>
        /// 串接時，從現在（排程器的絕對秒數 origin）開始播放本階段（全程在上一個階段結束時呼叫）。
        /// 本階段結束時呼叫 <see cref="PhaseFinished"/>（見 <see cref="FinishPhase"/>）。
        /// </summary>
        internal void EmbedStart(double origin)
        {
            // 預先排好的轉場要對得上實際的零點；上一個階段提早結束時取消還沒執行的轉場，由本階段在零點自己補（PreludePlayed 為 false）。
            if (_preludeAhead && Math.Abs(origin - _preludeOrigin) > PreludeTolerance)
            {
                _preludeCancelled = true;
                _host.LogWarning($"{Name}：實際開始的時間和預計差 {origin - _preludeOrigin:0.00} 秒，取消預先排好的轉場。");
            }
            PreludePlayed = _preludeAhead && !_preludeCancelled;
            Origin = origin;
            Scheduler.PlayAt(Guard(BuildExercise(), () => !_embedCancelled && !_phaseFinished), Origin, Scheduler.ElapsedSeconds);
        }

        /// <summary>
        /// 全程用：上一個階段開始時，先以本階段預計的零點（排程器的絕對秒數）排好零點前的動作（<see cref="BeforeMainTimeline"/>，轉場演出），
        /// 讓串接時的轉場和單獨練習一樣照記錄檔的時間播放。
        /// </summary>
        internal void EmbedPreludeAhead(double plannedOrigin)
        {
            _preludeAhead = true;
            _preludeOrigin = plannedOrigin;
            _schedulingPrelude = true;
            try
            {
                EmbedPrelude(plannedOrigin);
            }
            finally
            {
                _schedulingPrelude = false;
            }
        }

        /// <summary>
        /// 串接時本階段零點前的轉場已經照預計的時間播過（見 <see cref="EmbedPreludeAhead"/>）。
        /// 為 false 時（第一個階段以外沒有預先排轉場，或上一個階段提早結束），本階段要在零點自己補上必要的演出。
        /// </summary>
        protected bool PreludePlayed { get; private set; }

        private bool _preludeAhead, _preludeCancelled, _schedulingPrelude;
        private double _preludeOrigin;
        /// <summary>預計和實際零點可以差多少秒（〔自訂〕P1 在 J 飛踢後 0.01 秒才結束）。</summary>
        private const double PreludeTolerance = 0.5;

        /// <summary>
        /// 繁中服分支：同 <see cref="SimPresetBase{TScene}"/> 的 ScheduleAtOrNow；預先排好的轉場（<see cref="EmbedPreludeAhead"/>）
        /// 在本階段被取消或實際零點和預計不符時不執行。
        /// </summary>
        protected new void ScheduleAtOrNow(double relativeTime, Action action, string name)
        {
            if (!_schedulingPrelude)
            {
                base.ScheduleAtOrNow(relativeTime, action, name);
                return;
            }
            base.ScheduleAtOrNow(relativeTime, () =>
            {
                if (!_embedCancelled && !_preludeCancelled)
                    action();
            }, name);
        }

        internal void EmbedStop()
        {
            _embedCancelled = true;
            OnStop();
        }

        /// <summary>串接時本階段結束的通知（全程用來開始下一個階段）。</summary>
        internal Action<TeaPreset> PhaseFinished { get; set; }

        /// <summary>
        /// 本階段結束：單獨執行時結束本輪（<see cref="Complete"/>）；串接時通知全程開始下一個階段。
        /// 每個階段在時間軸的最後（下一個階段的零點，〔記錄檔〕TeaSchedule）呼叫一次；依輸出扣血時可以提早呼叫。
        /// </summary>
        protected void FinishPhase()
        {
            if (_phaseFinished)
                return;
            _phaseFinished = true;
            if (Embedded)
                PhaseFinished?.Invoke(this);
            else
                Complete();
        }

        private bool _phaseFinished;
        protected bool PhaseEnded => _phaseFinished || _embedCancelled;

        /// <summary>讓時間軸的節點在 active 回傳 false 之後不再執行。</summary>
        internal static SimTimeline Guard(SimTimeline timeline, Func<bool> active)
        {
            var guarded = new SimTimeline();
            foreach (var node in timeline.Snapshot())
            {
                var action = node.Action;
                guarded.At(node.Seconds, () =>
                {
                    if (active())
                        action();
                }, node.Name);
            }
            return guarded;
        }

        /// <summary>本階段從零點到結束（下一個階段的零點）的秒數。</summary>
        internal virtual double EmbedDuration => 0;

        // ── 開場 ──

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () => PrepareParty(PrepareScene), "準備模擬小隊和場景");
        }

        /// <summary>每輪開始時決定隨機結果（點名等）。</summary>
        protected virtual void PrepareExercise()
        {
        }

        /// <summary>本預設的時間軸，零點是本階段在記錄檔裡的起點。</summary>
        protected abstract SimTimeline BuildExercise();

        /// <summary>生成本預設需要的首領與機制實體（用 <see cref="Acquire"/>，串接時同一個實體只生成一次），全部就緒後呼叫 ready。</summary>
        protected abstract void PrepareActors(Action ready);

        /// <summary>開場時隊員的位置。section 是「從哪裡開始」選的段落（0 為從頭）。</summary>
        protected virtual SimPosition InitialPartyPosition(int slot, int section) => Spot(Center + new Vector2(0, 3), 3);

        /// <summary>零點前要準備的秒數（開場倒數、讓實體就定位）。</summary>
        /// <remarks>審查修正（2026-12-16）：從中途的段落開始時沒有倒數，不等倒數的秒數。</remarks>
        protected virtual double OpeningLeadIn => StartSection > 0 ? 2 : Math.Max(2, CountdownSeconds);

        /// <summary>時間軸零點前要做的事（開場倒數等），用 ScheduleAtOrNow 排負的時間。只在單獨執行時呼叫。</summary>
        protected virtual void BeforeMainTimeline()
        {
        }

        protected virtual void BeforePartyPlacement() { }

        private void PrepareScene()
        {
            // 〔記錄檔〕場地是半徑約 20 米的圓（電網），隊員空閒時的隨意走動限制在 18 米內。
            Scene.EntityManager.IdleAreaFilter = position => Vector2.DistanceSquared(position, Center) <= 18 * 18;
            var section = StartSection;
            BeforePartyPlacement();
            PlaceParty(slot => InitialPartyPosition(slot, section));

            var actorReady = SimScene.WhenAllActorsReady(_helperCount + 1,
                () => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制"));
            PrepareActors(actorReady);
            Scene.SpawnHelpers(_helperCount, new Vector3(Center, 0), actorReady, Scene.AlexanderName);
            KeepParkedActorsHidden();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：使用者在 P3、P4 看到北邊遠處的完美亞歷山大與 P1 的水龍捲（停放點是場中往北 300 米）。
        /// 停放的實體在生成時就 DisableDraw，但絕 光暗未來殲滅戰潘多拉的日誌顯示生成時的隱藏會被客戶端蓋掉
        /// （生成後 1 秒繪製旗標是 0x0，再隱藏一次才是 0x800）。所以每秒檢查一次還停在場外的實體：
        /// 模型已載入卻沒有隱藏旗標（0x800）時再 DisableDraw 一次。只在最上層的預設執行（串接時共用實體表）。
        /// 繁中服分支（2026-12-19，問題 17：使用者回報活水之手、至尊亞歷山大一直在場外很遠的地方）：原本每個實體只在第一次補隱藏時記日誌，
        /// 測試日誌只有開場那一批，之後停到場外的模型有沒有藏住無法判斷。改成每次停放各記一次（實體離開停放點就清掉紀錄，下次停放重新記）。
        /// 另外每次停放約 1 秒後不看旗標再隱藏一次〔自訂：只是保險，「旗標有設、模型卻還看得到」沒有證據〕。
        /// 對已經隱藏的實體再 DisableDraw 在現有程式裡本來就常發生（例如 HideBoss 隱藏已經隱藏的首領）。不刪除實體。
        /// </summary>
        private void KeepParkedActorsHidden()
        {
            var parked = new Dictionary<SimActor, ParkWatch>();
            var failed = false;
            Poll(1, () =>
            {
                try
                {
                    foreach (var pair in Root._actors.ToArray())
                        RehideIfParked(pair.Key, pair.Value, parked);
                }
                catch (Exception error)
                {
                    if (!failed)
                        _host.LogWarning($"檢查停放實體的顯示狀態失敗（之後不再記錄）：{error.Message}");
                    failed = true;
                }
                return true;
            }, "停放在場外的實體保持隱藏");
        }

        /// <summary>GameObject 繪製旗標裡 DisableDraw 設的位元（日誌觀察：隱藏後是 0x800，EnableDraw 後回到 0）。</summary>
        private const ulong HiddenDrawFlag = 0x800;

        /// <summary>
        /// 第一次看到停放後過多久不看繪製旗標再隱藏一次（秒）〔自訂〕。每秒檢查一次，所以是第二次看到它還停著的時候
        /// （留 0.1 秒餘裕，排程的誤差不會讓它多等一輪）。繁中服分支（2026-12-19，問題 17）。
        /// </summary>
        private const double ParkRehideDelay = 0.9;

        /// <summary>一個實體這一次停放的紀錄（繁中服分支 2026-12-19，問題 17）；離開停放點就丟掉。</summary>
        private sealed class ParkWatch
        {
            /// <summary>第一次看到它停在場外的時間（排程器的秒數）。</summary>
            internal double Since;
            /// <summary>這次停放已經記過「沒有隱藏」的日誌。</summary>
            internal bool Reported;
            /// <summary>這次停放已經補過停放約 1 秒後的隱藏。</summary>
            internal bool Rehidden;
        }

        private void RehideIfParked(string key, SimActor actor, Dictionary<SimActor, ParkWatch> parked)
        {
            if (actor == null)
                return;
            if (!actor.IsActive || Vector2.Distance(actor.Pos, Scene.ParkedPosition) > 5)
            {
                // 繁中服分支（2026-12-19，問題 17）：離開停放點（出場）或已經不在了，下次停放重新記錄。
                parked.Remove(actor);
                return;
            }
            var now = Scheduler.ElapsedSeconds;
            if (!parked.TryGetValue(actor, out var watch))
                parked[actor] = watch = new ParkWatch { Since = now };
            var native = actor.Entity.Native;
            if (native.DrawObject.IsNull())
                return;
            var flags = (ulong)native.RenderFlags.Get();
            if ((flags & HiddenDrawFlag) == 0)
            {
                actor.Entity.DisableDraw();
                if (!watch.Reported)
                {
                    watch.Reported = true;
                    _host.LogVerbose($"停放在場外的「{key}」沒有隱藏（繪製旗標 0x{flags:X}），再隱藏一次。");
                }
                return;
            }
            if (!watch.Rehidden && now - watch.Since >= ParkRehideDelay)
            {
                watch.Rehidden = true;
                actor.Entity.DisableDraw();
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者：停止模擬後「場上沒有任何東西，沒有背景，沒有場地」）：機制開始後停止時，
        /// 重新載入區域並進入開始的階段（全程是 P1）。原本只還原場地效果，從 P3、P4 切回 P1 的效果回不去，天氣也沒還原。
        /// </summary>
        internal override bool ReloadZoneAfterStop => _exerciseBegan;
        private bool _exerciseBegan;

        private void BeginExercise()
        {
            _exerciseBegan = true;
            var start = SectionStartTime(StartSection);
            BeginTimeline(OpeningLeadIn - start);
            Poll(0.1, CheckArena, "電網檢查");
            if (StartSection == 0)
                BeforeMainTimeline();
            // 本階段提早結束（例如依輸出扣血時提早打倒首領）後，剩下的節點不再執行。
            var exercise = Guard(SkipBefore(BuildExercise(), start), () => !_phaseFinished);
            EnterCombatUnlessCountingDown();
            PlayFromOrigin(exercise);
        }

        /// <summary>
        /// 從段落中途開始時，略過 start 之前的節點；名稱以「設定：」開頭的節點（首領位置、顯示、音樂等）仍然執行
        /// （在開始的那一刻依原順序執行）。
        /// </summary>
        private static SimTimeline SkipBefore(SimTimeline timeline, double start)
        {
            if (start <= 0)
                return timeline;
            var result = new SimTimeline();
            foreach (var node in timeline.Snapshot())
                if (node.Seconds >= start - 1e-6 || (node.Name != null && node.Name.StartsWith(SetupPrefix, StringComparison.Ordinal)))
                    result.At(node.Seconds, node.Action, node.Name);
            return result;
        }

        /// <summary>時間軸節點名稱的前綴：從段落中途開始時，這種節點仍要執行（用來把首領放到正確的位置、顯示等）。</summary>
        protected const string SetupPrefix = "設定：";

        // ── 從哪裡開始（單獨練習某個機制）──

        /// <summary>「從哪裡開始」選的段落；0 為從頭。串接時一律為 0。</summary>
        [SimOption(IsOptional = true)]
        public int StartSection { get; set; }

        /// <summary>本預設可以選擇開始的段落：名稱與段落開始的時間（本預設的時間軸秒數）。第一個必須是從頭（0 秒）。</summary>
        protected virtual IReadOnlyList<(string Name, double At)> Sections => new[] { ("從頭開始", 0.0) };

        /// <summary>「從哪裡開始」選的段落實際開始的時間（本預設的時間軸秒數）；從頭開始或串接時是 0。繁中服分支（2026-12-19，首領傷害用）。</summary>
        internal override int QuickSection => QuickProgress.CurrentSection(Sections, Now, StartSection);

        protected double StartSectionTime => Embedded ? 0 : SectionStartTime(StartSection);

        private double SectionStartTime(int section)
        {
            var sections = Sections;
            if (section <= 0 || section >= sections.Count)
                return 0;
            // 段落開始前留幾秒讓隊員就定位。
            return Math.Max(0, sections[section].At - SectionLeadIn);
        }

        /// <summary>從段落中途開始時，比段落的時間提早幾秒開始（讓隊員就定位）。</summary>
        protected virtual double SectionLeadIn => 3;

        /// <summary>「從哪裡開始」的選項，列出 sections 的名稱。</summary>
        protected static ComboBoxOption<int> SectionOption(params string[] names)
        {
            var map = new Map<int>();
            for (var i = 0; i < names.Length; i++)
                map[i] = names[i];
            return new ComboBoxOption<int>(nameof(StartSection), "從哪裡開始", 0, map,
                "可以直接從某個機制前幾秒開始練習；之前的機制不會發生（首領位置、場地照當時的狀態）。全程串接時一律從頭開始。");
        }

        /// <summary>「我的號碼」的選項（單獨練習限制器減檔、次元斷絕）。繁中服分支，2026-12-25。</summary>
        protected static ComboBoxOption<int> NumberOption(string property)
        {
            var map = new Map<int> { [0] = "隨機" };
            for (var number = 1; number <= 8; number++)
                map[number] = $"{number} 號";
            return new ComboBoxOption<int>(property, "我的號碼", 0, map, "只指定你的號碼，其他人隨機。示範模式時是替身的號碼。");
        }

        // ── 開場倒數（規則 7：從開怪開始的預設都要有）──

        /// <summary>開場倒數的秒數；只有從開怪開始的預設會用到（覆寫並接到選項）。</summary>
        protected virtual int CountdownSeconds => 0;

        protected static IEnumerable<SimOptionBase> CountdownOptions() => new SimOptionBase[]
        {
            new IntegerOption("Countdown", "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。仿生石在遊戲視窗上方顯示本機倒數，保留聊天提示與音效。倒數期間隊友不會動手，首領在倒數結束後才開始普攻與讀條。"),
        };

        /// <summary>排開場倒數（做法同絕 光暗未來殲滅戰 P1 完整）：零點前用聊天訊息倒數，零點「戰鬥開始！」。</summary>
        protected void ScheduleCountdown()
        {
            // 串接時由全程自己倒數。
            var countdown = CountdownSeconds;
            if (countdown <= 0 || Embedded)
                return;
            ScheduleOpeningCountdown(countdown);
        }

        // ── 實體 ──

        /// <summary>承載技能演出的假人（整個流程共用場景上的同一批）。</summary>
        internal IReadOnlyList<SimActor> Helpers => Scene.Helpers;

        private readonly Dictionary<string, SimActor> _actors = new Dictionary<string, SimActor>();

        /// <summary>依名稱取得已生成的實體（首領、機制實體）；沒有時為 null。串接時整個流程共用。</summary>
        protected SimActor Actor(string key) => Root._actors.TryGetValue(key, out var actor) ? actor : null;

        /// <summary>
        /// 取得一個實體：已經生成過（串接時前面的階段生成的）就直接用，否則用 spawn 生成（spawn 把生成好的實體交給它收到的回呼）。
        /// 每個 Acquire 都要呼叫一次 ready（生成完成或已有）。
        /// </summary>
        protected void Acquire(string key, Action<Action<SimActor>> spawn, Action ready)
        {
            if (Root._actors.TryGetValue(key, out var existing) && existing != null && existing.IsActive)
            {
                ready();
                return;
            }
            spawn(actor =>
            {
                Root._actors[key] = actor;
                ready();
            });
        }

        /// <summary>一次取得數個實體，全部就緒後呼叫 ready。</summary>
        protected void AcquireAll(Action ready, params (string Key, Action<Action<SimActor>> Spawn)[] actors)
        {
            if (actors.Length == 0)
            {
                ready();
                return;
            }
            var actorReady = SimScene.WhenAllActorsReady(actors.Length, ready);
            foreach (var (key, spawn) in actors)
                Acquire(key, spawn, actorReady);
        }

        /// <summary>生成首領的 Acquire 用法：一開始停在場外、不可選中、隱藏，到出場時再用 <see cref="ShowBoss"/>。</summary>
        protected (string, Action<Action<SimActor>>) Boss(string key, uint baseId, uint nameId, uint maxHp)
            => (key, done => Scene.SpawnBoss(baseId, nameId, maxHp, Center, 0, done, parked: true));

        /// <summary>生成機制實體的 Acquire 用法：停在場外、不可選中、不顯示在敵人列表。</summary>
        protected (string, Action<Action<SimActor>>) Mechanic(string key, uint baseId, uint nameId, uint? maxHp = null, bool enemyList = false)
            => (key, done => Scene.SpawnMechanicActor(baseId, nameId, Scene.ParkedPosition, 0, actor =>
            {
                actor.Entity.DisableDraw();
                done(actor);
            }, enemyList, maxHp));

        /// <summary>首領出場：移到位置、顯示；targetable 為 true 時可以選中並列入敵人列表。</summary>
        /// <remarks>
        /// 繁中服分支（2026-12-19，問題 17）：原本只設可否選中，列入敵人列表靠共用規則（沒有指定時，可以選中過一次就列入）。
        /// <see cref="HideBoss"/> 改成會移出敵人列表，所以這裡要明確列回（經由 <see cref="SetBossTargetable"/>）；
        /// targetable 為 false 時不動敵人列表，之後可以選中時再用 SetBossTargetable 列回。
        /// </remarks>
        protected static void ShowBoss(SimActor boss, Vector2 position, float heading, bool targetable = true)
        {
            if (boss == null || !boss.IsActive)
                return;
            Scene.Reveal(boss, position, heading);
            SetBossTargetable(boss, targetable);
        }

        /// <summary>
        /// 首領可否選中；可以選中時同時列入敵人列表。不可選中時不動敵人列表（共用規則：已經列入的留在列表）。
        /// 繁中服分支（2026-12-19，問題 17）新增：被 <see cref="HideBoss"/> 移出敵人列表的首領，重新可以選中時要靠這裡列回，
        /// 所以會被 HideBoss 隱藏過的首領，可以選中一律用這個，不要直接 SetTargetable(true)。
        /// </summary>
        protected static void SetBossTargetable(SimActor boss, bool targetable)
        {
            if (boss == null || !boss.IsActive)
                return;
            boss.SetTargetable(targetable);
            if (targetable)
                SetEnemyListed(boss, true);
        }

        /// <summary>首領離場：不可選中、隱藏、停到場外，並移出敵人列表。</summary>
        /// <remarks>
        /// 繁中服分支（2026-12-19，問題 17：使用者回報活水之手、至尊亞歷山大停在場外很遠的地方，敵人列表上卻一直有它們）：
        /// 共用的敵人列表規則（SimEntityManager，原作者的設計，不改）是沒有指定的實體可以選中過一次就一直列著，直到血量歸零或明確移出。
        /// 原本這裡只隱藏、停到場外，所以 P1 結束時還有血的活水之手、P3 結尾剩 1 血的至尊亞歷山大之後一直留在列表
        /// 〔記錄檔：活水之手 P1 +66.70 被刪除；至尊亞歷山大 P3 +285.32 隱藏、P4 +49.52 刪除〕。
        /// 改成離場時移出（做法同原作者絕 光暗未來殲滅戰 P1 首領離場）；使用者決定暫時消失（例如時空潛行）也一樣移出〔自訂〕，
        /// 再出場而且可以選中時由 <see cref="ShowBoss"/>、<see cref="SetBossTargetable"/> 列回。
        /// 停到場外後再隱藏一次（<see cref="ParkActor"/>；使用者也回報看到遠處的模型）。
        /// </remarks>
        protected static void HideBoss(SimActor boss)
        {
            if (boss == null || !boss.IsActive)
                return;
            boss.StopCasting();
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Scene.Conceal(boss);
            SetEnemyListed(boss, false);
            ParkActor(boss);
        }

        /// <summary>
        /// 移到場外的停放點，移過去之後再 DisableDraw 一次。繁中服分支（2026-12-19，問題 17）：原本只在移動前隱藏
        /// （Scene.Conceal），使用者回報看到停在遠處的模型；停放後約 1 秒還會由 <see cref="KeepParkedActorsHidden"/> 再補一次。
        /// </summary>
        protected static void ParkActor(SimActor actor)
        {
            actor.ActorSetPos(Data.TeaP4Data.ActorPosition(actor.BNpcBaseId, Scene.ParkedPosition, Scene.ParkedPosition), 0);
            actor.Entity.DisableDraw();
        }

        /// <summary>
        /// 設定是否列在敵人列表（繁中服分支 2026-12-19，問題 17）。實體管理已經不接受操作時（停止模擬，或生成失敗後只允許清理）
        /// SetEnemyListVisibility 會丟 InvalidOperationException。正常停止時排程器先關閉，時間軸的節點不會再執行，這裡只是保險，
        /// 不讓這種時候的首領離場中斷節點。
        /// </summary>
        private static void SetEnemyListed(SimActor actor, bool listed)
        {
            try
            {
                actor.SetEnemyListVisibility(listed);
            }
            catch (InvalidOperationException)
            {
            }
        }

        /// <summary>讓輔助施法者到指定位置（播放瞬間的特效前先同步位置與面向）。</summary>
        protected SimActor Helper(int index, Vector2 position, float heading = 0) => Scene.PlaceHelper(index, position, heading);

        // ── 首領 ──

        /// <summary>設定開場仇恨（MT 第一、ST 第二）並讓首領面向一仇；串接時沿用首領現有的仇恨。</summary>
        protected void Engage(SimActor boss, EnmityFollowMode follow = EnmityFollowMode.FacingOnly)
        {
            if (boss == null || !boss.IsActive)
                return;
            Scene.SetTankTarget(boss);
            boss.FollowTopEnmity = follow;
        }

        /// <summary>仇恨第一位、而且還活著的隊員；沒有時為 null。</summary>
        protected SimActor TopEnmity(SimActor boss)
            => boss == null || !boss.IsActive ? null
                : boss.GetPartyEnmityOrder().FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0);

        /// <summary>首領對一仇普攻（只有演出；坦克的血量不計算）。回傳打到的人（沒有時 null）。</summary>
        /// <remarks>繁中服分支（2026-12-19）：改成回傳打到的人，給首領傷害用（P1 的普攻）；原本的呼叫端不受影響。</remarks>
        protected SimActor AutoAttack(SimActor boss, ActionId action)
        {
            var target = TopEnmity(boss);
            if (target != null)
                boss.ExecuteActionEffect((uint)action, target, null, null, 1, 0.1f);
            return target;
        }

        /// <summary>首領讀條（只顯示讀條列，結算由時間軸另外安排）。ground 有值時讀條的預兆畫在地面。</summary>
        internal static void CastFrom(SimActor actor, ActionId action, float duration, float? heading = null, Vector2? ground = null, SimActor target = null)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.Cast((uint)action, target: ground.HasValue ? null : target ?? actor, castTime: duration, omenHeading: heading,
                omenPosition: ground.HasValue ? new Vector3(ground.Value, 0) : (Vector3?)null, executeOnFinish: false);
        }

        /// <summary>首領對全隊的傷害演出（沒有判定；陣亡的人不在命中名單）。</summary>
        protected void Raidwide(SimActor source, ActionId action)
        {
            if (source != null && source.IsActive)
            {
                source.ExecuteActionEffect((uint)action, source, null, AliveParty, 8, 0.6f);
                CheckRepeatDamage(action, AliveSlots, source);
            }
        }

        protected void CheckRepeatDamage(ActionId action, IEnumerable<int> targets, SimActor source)
        {
            foreach (var slot in targets.ToArray())
                if (IsAlive(slot) && Data.TeaIncomingChoice.LethalRepeat((uint)action,
                    HasStatus(slot, StatusId.受傷加重), HasStatus(slot, StatusId.魔法受傷加重),
                    HasStatus(slot, StatusId.物理受傷加重), Scene.Party[slot].JudgementInvulnerable))
                    PunishHit(slot, action.ToString(), "易傷尚未結束又受到對應傷害。", source, lethal: true);
        }

        protected static void Play(SimActor actor, uint timeline)
        {
            if (actor != null && actor.IsActive)
                actor.ActorControl(ActorControlCategory.PlayActionTimeline, timeline);
        }

        // ── 隊員 ──

        protected static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        /// <summary>以場地中心為原點的位置（x 往東、y 往南）。</summary>
        protected static Vector2 At(float x, float y) => Center + new Vector2(x, y);

        /// <summary>已陣亡的隊員不受走位指揮。</summary>
        protected internal override bool CanDirect(int slot) => IsAlive(slot);

        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Scene.Party.Count && Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0;

        protected IEnumerable<SimActor> AliveParty => Scene.Party.Where(actor => actor.IsActive && actor.Entity.Hp != 0);

        protected IEnumerable<int> AliveSlots => Enumerable.Range(0, Scene.Party.Count).Where(IsAlive);

        /// <summary>坦克（MT、ST）的小隊位置。</summary>
        protected static bool IsTank(int slot) => slot == 0 || slot == 1;
        protected static bool IsHealer(int slot) => slot == 2 || slot == 3;
        protected static bool IsDps(int slot) => slot >= 4;

        /// <summary>
        /// 點名在開場就決定好；輪到這個機制時原定目標若已陣亡，從還活著、符合條件的人裡隨機改選一位。沒有人可選時回傳 -1。
        /// </summary>
        protected int RetargetIfDead(int slot, Func<int, bool> eligible = null)
        {
            if (IsAlive(slot))
                return slot;
            var candidates = AliveSlots.Where(candidate => eligible == null || eligible(candidate)).ToArray();
            var chosen = candidates.Length == 0 ? -1 : candidates[Random.Next(candidates.Length)];
            _host.LogSim(chosen < 0
                ? $"原定點名的 {Roles[slot]} 已陣亡，沒有其他人可以改選，取消這個點名。"
                : $"原定點名的 {Roles[slot]} 已陣亡，改為點名 {Roles[chosen]}。");
            return chosen;
        }

        /// <summary>附加狀態（已陣亡的人不會被附加）。</summary>
        protected void Status(int slot, StatusId status, float seconds, SimActor source, ushort param = 0)
        {
            if (IsAlive(slot))
                Scene.Party[slot].SetStatus(status, seconds, param, source ?? Scene.Party[slot]);
        }

        protected void ClearStatus(int slot, StatusId status)
        {
            if (slot >= 0 && slot < Scene.Party.Count && Scene.Party[slot].IsActive)
                Scene.Party[slot].RemoveStatus(status);
        }

        protected bool HasStatus(int slot, StatusId status)
            => IsAlive(slot) && Scene.Party[slot].Entity.HasStatus(status);

        /// <summary>頭上的點名標記（TargetIcon 的編號，〔記錄檔〕27 行）。已陣亡的人不會被點名。</summary>
        protected new void Icon(int slot, uint icon)
        {
            if (IsAlive(slot))
                Scene.Party[slot].ActorControl(ActorControlCategory.TargetIcon, icon, Scene.Party[slot].Id);
        }

        /// <summary>隊員之間的連線（〔記錄檔〕35 行的連線編號）。</summary>
        protected void Tether(SimActor from, SimActor to, uint tetherId)
        {
            if (from != null && from.IsActive && to != null && to.IsActive)
                from.TetherTo(to, tetherId);
        }

        protected static void Untether(SimActor actor)
        {
            if (actor != null && actor.IsActive)
                actor.CancelTether();
        }

        // ── 判定 ──

        internal void Run(SimCheck mechanic) => Scene.EntityManager.RunCheck(mechanic);

        internal void Run(IEnumerable<SimCheck> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimCheck> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new CheckGroup(group));
        }

        /// <summary>要躲開的範圍：範圍內有人就是致命失誤（被打到的人陣亡）。visual 播放演出（可為 null）。</summary>
        protected internal AreaCheck Avoid(string name, ActionArea area, Vector2 center, float heading, Action<CheckResult> visual,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaCheck(name, area, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = visual,
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(p => p.Slot))
                    .WithAttribution(result.Participants.Select(p => p.Slot)), result)
            };

        /// <summary>要躲開的範圍，演出由輔助施法者在範圍中心放 action。</summary>
        protected internal AreaCheck Avoid(string name, ActionId action, Vector2 center, int helper, ActionArea? area = null, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => Avoid(name, area ?? ActionArea.FromAction((uint)action), center, heading,
                result => Scene.PointEffect(helper, action, center, heading, result.HitActors), severity);

        /// <summary>
        /// 以某位隊員為中心的分攤：至少 minimum 人（含自己）。人數不足是非致命失誤（被打到的人附加易傷與傷害降低，
        /// 已有易傷的人陣亡，見 <see cref="Report"/>）。target 已陣亡時不發生。
        /// </summary>
        protected internal AreaCheck Stack(string name, ActionId action, int target, int minimum, IEnumerable<int> expected,
            ActionArea? area = null, int helper = -1)
        {
            var list = expected?.ToArray() ?? Array.Empty<int>();
            var mechanic = new AreaCheck(name, area ?? ActionArea.FromAction((uint)action), centerSlot: target)
            {
                MinPlayers = minimum,
                FailureSeverity = MechanicFailureSeverity.Warning,
            };
            mechanic.Visual = result => Scene.TargetEffect(action, target, result.HitActors, helper);
            mechanic.Failed = result => Report(result.DescribeFailure(name, list, target)
                .WithAttribution(Responsible(result, list, target), target == Self ? "可能是自身站歪了" : null), result);
            return mechanic;
        }

        /// <summary>以某位隊員為中心的分散：範圍內只能有他自己，重疊時被波及的人照處罰規則（易傷、已有易傷陣亡）。</summary>
        protected internal AreaCheck Spread(string name, ActionId action, int target, ActionArea? area = null, int helper = -1,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
        {
            var mechanic = new AreaCheck(name, area ?? ActionArea.FromAction((uint)action), centerSlot: target)
            {
                MaxPlayers = 1,
                FailureSeverity = severity,
            };
            mechanic.Visual = result => Scene.TargetEffect(action, target, result.HitActors, helper);
            mechanic.Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                .WithAttribution(Responsible(result, new[] { target }, target), "可能是自身站歪了"), result);
            return mechanic;
        }

        /// <summary>指定的人要在範圍內（例如踩塔）：expected 以外的人進去、或 expected 的人不在都算失誤。</summary>
        internal AreaCheck HitArea(string name, ActionArea area, Vector2 position, float heading, Action<CheckResult> visual,
            int[] expected, MechanicFailureSeverity severity = MechanicFailureSeverity.Warning)
            => new AreaCheck(name, area, position)
            {
                Heading = heading,
                RequiredPlayers = expected.Length,
                FailureSeverity = severity,
                Rule = players => AreaCheck.CheckPartyAssignment(players, expected),
                Visual = visual,
                Failed = result => Report(result.DescribeFailure(name, expected)
                    .WithAttribution(expected.Except(result.Participants.Select(p => p.Slot))
                        .Concat(result.Participants.Select(p => p.Slot).Except(expected))), result)
            };

        private int[] Responsible(CheckResult result, IEnumerable<int> expected, int target)
            => target == Self || expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                ? new[] { Self } : Array.Empty<int>();

        /// <summary>
        /// 對單一隊員的坦克死刑：打到的人不是坦克就直接陣亡（規則 3，傷害遠超過血量），是坦克時照易傷規則處罰（已有易傷陣亡）。
        /// 打到的坦克附加 seconds 秒的易傷（〔記錄檔〕各死刑附加的易傷秒數，由呼叫端給）。
        /// </summary>
        protected void TankBuster(string name, SimActor source, int slot, StatusId vulnerability, float seconds)
        {
            if (!IsAlive(slot))
                return;
            if (!IsTank(slot))
            {
                PunishHit(slot, name, "非坦克吃到坦克死刑。", source, lethal: true);
                return;
            }
            if (HasVulnerability(slot))
            {
                PunishHit(slot, name, "坦克身上還有易傷又吃到死刑。", source);
                return;
            }
            Status(slot, vulnerability, seconds, source);
        }

        // ── 失誤與處罰 ──

        /// <summary>易傷的狀態（〔記錄檔〕絕 亞歷山大殲滅戰的機制附加的易傷）：身上有任何一個時再被機制打到就陣亡。</summary>
        protected static readonly StatusId[] Vulnerabilities = { StatusId.魔法受傷加重, StatusId.物理受傷加重, StatusId.受傷加重 };

        protected bool HasVulnerability(int slot) => IsAlive(slot) && Vulnerabilities.Any(status => Scene.Party[slot].Entity.HasStatus(status));

        /// <summary>傷害降低（〔記錄檔〕0x82C，180 秒）。</summary>
        protected const StatusId DamageDown = StatusId.傷害降低_82C;
        protected const float DamageDownSeconds = 180;
        /// <summary>處罰附加的易傷秒數〔記錄檔〕：P2 之後機制最常附加的魔法受傷加重是 9.96 秒，取 10 秒。</summary>
        protected const float PunishVulnerabilitySeconds = 10;

        /// <summary>
        /// 被機制打到的處罰（規則 2、3，做法同絕 光暗未來殲滅戰 U7aPreset.PunishHit）：身上已有易傷再被打到、或 lethal 為 true 就陣亡；
        /// 否則附加易傷與傷害降低。關閉「失誤致死」時照原作者的行為：致命的直接中斷模擬，非致命的只提示。
        /// </summary>
        protected void PunishHit(int slot, string mechanic, string reason, SimActor source, bool lethal = false)
        {
            if (!IsAlive(slot))
                return;
            var vulnerable = HasVulnerability(slot);
            var fatal = lethal || vulnerable;
            var why = vulnerable && !lethal ? reason + "身上還有易傷又被打中。" : reason;
            Report(MechanicError.Rule(mechanic, new[] { slot }, why).WithAttribution(new[] { slot }));
            if (!DeathOnFailure)
            {
                if (fatal)
                    throw new SimMechanicFailedException(mechanic, why, alreadyReported: true);
                return;
            }
            if (fatal)
            {
                Kill(new[] { slot });
                return;
            }
            ApplyVulnerability(slot, source);
            ApplyDamageDown(new[] { slot }, source);
        }

        private void ApplyVulnerability(int slot, SimActor source)
        {
            if (IsAlive(slot))
                Scene.Party[slot].SetStatus(StatusId.魔法受傷加重, PunishVulnerabilitySeconds, 0, source ?? Scene.Party[slot]);
        }

        protected void ApplyDamageDown(IEnumerable<int> slots, SimActor source)
        {
            foreach (var slot in slots)
            {
                if (!IsAlive(slot))
                    continue;
                Scene.Party[slot].RemoveStatus(DamageDown);
                Scene.Party[slot].SetStatus(DamageDown, DamageDownSeconds, 0, source ?? Scene.Party[slot]);
            }
        }

        /// <summary>
        /// 全場的懲罰傷害（懲戒波、懲戒雷、地雷大爆炸、強制告解、逃逸之罪）：身上有易傷的人陣亡（規則 2），其他人附加傷害降低
        /// 〔攻略：灰機，這幾招都是全場傷害＋3 分鐘 50% 傷害降低〕。vulnerable 決定什麼算易傷（P4 只看同種的受傷加重）；null 為任何易傷。
        /// 繁中服分支（2026-12-18）：原本是 P2 私有的方法，搬到共用基底給 P3、P4 用。
        /// </summary>
        protected void PenaltyRaidwide(IEnumerable<int> hit, SimActor source, Func<int, bool> vulnerable = null)
        {
            var slots = hit.Where(IsAlive).Distinct().ToArray();
            Kill(slots.Where(vulnerable ?? HasVulnerability).ToArray());
            ApplyDamageDown(slots.Where(IsAlive).ToArray(), source);
        }

        /// <summary>
        /// 回報一次失誤並執行處罰（規則同絕 光暗未來殲滅戰 U7aPreset.Report）：
        /// 致命失誤——被打到的人與造成失誤的人陣亡，模擬繼續，全員陣亡才結束；
        /// 非致命失誤——被打到的人身上已有易傷就陣亡，否則附加易傷與傷害降低（規則 2）。
        /// 「失誤致死」關閉時恢復原作者的行為：致命失誤直接中斷模擬。
        /// </summary>
        internal new void Report(MechanicError error, CheckResult result = null)
        {
            foreach (var slot in error.Offenders)
                MarkOffender(slot);
            var message = FormattableString.Invariant($"[{(Embedded ? Name : _preset.Name)}] {Root.Now:0.000} 秒：") + error.Format(Self, s => Roles[s]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result == null)
                return;
            result.FailureReported = true;
            if (!DeathOnFailure || result.Success)
                return;

            switch (FailurePenalty.Decide(result.Success, result.Skipped, result.FailureSeverity == MechanicFailureSeverity.Fatal,
                result.MinimumPlayers, result.Participants.Count))
            {
                case PenaltyKind.Death:
                    Kill(result.Participants.Select(member => member.Slot).Concat(error.Offenders).Distinct());
                    result.ContinueAfterFatal = true;
                    break;
                case PenaltyKind.MortalityMark:
                case PenaltyKind.DamageDown:
                    // 絕 亞歷山大殲滅戰沒有破滅刻印：人數不足的分攤與其他非致命失誤一律照易傷規則。
                    var hit = result.Participants.Select(member => member.Slot).Where(IsAlive).ToArray();
                    var vulnerable = hit.Where(HasVulnerability).ToArray();
                    Kill(vulnerable);
                    foreach (var slot in hit.Except(vulnerable))
                        ApplyVulnerability(slot, null);
                    ApplyDamageDown(hit.Except(vulnerable), null);
                    break;
            }
        }

        // 繁中服分支（模擬重播）：重播時用紀錄當時的設定。
        internal static bool DeathOnFailure => ReplayPlayback.Current?.DeathOnFailure
            ?? PluginHost.Instance?.Configuration.DeathOnFailure ?? true;

        private void MarkOffender(int slot)
        {
            Root._failedSelf |= slot == Self;
            if (slot >= 0 && slot < Scene.Party.Count && Root._marked.Add(slot))
            {
                try
                {
                    VfxManager.ShowLockOn(Scene.Party[slot].Address, "m0489trg_b0c");
                }
                catch (Exception ex)
                {
                    _host.LogWarning($"{Roles[slot]} 的失誤標記無法顯示：{ex.Message}");
                }
            }
        }

        /// <summary>模擬重播從段落開始時，紀錄裡已陣亡的隊員走同一套陣亡處理。</summary>
        internal override void ReplayRestoreDeath(int slot)
        {
            if (DeathOnFailure)
                Kill(new[] { slot });
            else
                base.ReplayRestoreDeath(slot);
        }

        /// <summary>依輸出扣血由最上層決定（各預設的選項屬性都叫 DamageMode）。</summary>
        /// <remarks>繁中服分支（2026-12-19）：首領傷害與假隊友配置（IncomingMode、IncomingLineup）同樣由最上層決定，從段落開始重播時一起照紀錄最上層的值。</remarks>
        internal override IEnumerable<string> RootGovernedOptions => new[] { nameof(DamageMode), nameof(NpcTargetSwap), nameof(IncomingMode), nameof(IncomingLineup) };

        /// <summary>讓指定的隊員陣亡（清掉身上的狀態）。失誤致死關閉時改為中斷模擬。全員陣亡時 1.5 秒後判定全滅。</summary>
        protected void Kill(IEnumerable<int> slots)
        {
            var targets = slots.Where(IsAlive).Distinct().ToArray();
            if (targets.Length == 0)
                return;
            if (!DeathOnFailure)
                throw new SimMechanicFailedException("失誤", "有人受到致命傷害。", alreadyReported: true);
            KillNow(targets);
        }

        /// <summary>
        /// 陣亡處理本身（清狀態、日誌、全滅檢查），不看「失誤致死」的設定。
        /// 繁中服分支（2026-12-19）：從 Kill 拆出來（行為不變），給首領傷害的血量歸零用（TeaPreset.Incoming.cs 的 KillByIncoming）。
        /// </summary>
        private void KillNow(int[] targets)
        {
            foreach (var slot in targets)
            {
                var actor = Scene.Party[slot];
                actor.TakeDamage(actor.Entity.Hp);
                try
                {
                    Scene.EntityManager.ClearStatusesOnDeath(actor);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"{Roles[slot]} 陣亡時清除狀態失敗：{error.Message}");
                }
                var isMe = slot == Self && !IsDemo;
                _host.LogSim($"{Roles[slot]} 陣亡。" + (isMe ? "（你已陣亡，模擬會繼續進行，可按「停止模擬」結束。）" : string.Empty));
                if (isMe)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            if (Root._wipeScheduled || AliveParty.Any())
                return;
            Root._wipeScheduled = true;
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }

        /// <summary>
        /// 團滅級傷害（繁中服分支，2026-12-19 使用者決定「依照正式副本處理」）：例如離別之手沒疊好、碰到栓塞〔攻略：灰機、MR、CGW〕。
        /// 回報一次失誤（責任在 offenders），全場身上沒有無敵的人陣亡（正式副本的團滅級傷害無敵撐得住）。
        /// 關閉「失誤致死」時照原作者的行為中斷模擬。
        /// </summary>
        protected void WipeLevelHit(string mechanic, string reason, IEnumerable<int> offenders)
        {
            var hit = AliveSlots.ToArray();
            Report(MechanicError.Rule(mechanic, hit, reason + "（團滅級傷害）").WithAttribution(offenders));
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanic, reason, alreadyReported: true);
            Kill(hit.Where(slot => !Scene.Party[slot].JudgementInvulnerable).ToArray());
        }

        /// <summary>狂暴（時間切）或 DPS 檢查沒過：全員陣亡，1.5 秒後判定全滅（規則 1）。</summary>
        protected void EnrageWipe(string mechanic, string reason)
        {
            var message = $"【{mechanic}】{reason}全員陣亡。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: true);
            Kill(Enumerable.Range(0, Scene.Party.Count));
        }

        /// <summary>〔記錄檔〕場地外圈是電網，半徑約 20 米；碰到的人陣亡。</summary>
        private bool CheckArena()
        {
            if (Root._complete)
                return false;
            var outside = AliveSlots.Where(slot => Vector2.DistanceSquared(Scene.Party[slot].JudgementPosition, Center) > ArenaRadius * ArenaRadius).ToArray();
            foreach (var slot in outside)
                Report(MechanicError.Boundary("電網", slot));
            if (outside.Length != 0)
            {
                if (!DeathOnFailure)
                    throw new SimMechanicFailedException("電網", "有人觸碰了場外電網。", alreadyReported: true);
                Kill(outside);
            }
            return true;
        }

        /// <summary>電網的半徑〔推論〕：記錄檔裡隊員最遠站到離中心約 19.5 米，原作者絕 光暗未來殲滅戰的電網也是 20 米。</summary>
        protected virtual float ArenaRadius => 20;

        /// <summary>本輪結束：沒有失誤的話在練習者頭上顯示成功標記。</summary>
        protected new void Complete()
        {
            if (Embedded)
                return;
            _complete = true;
            if (!_failedSelf && IsAlive(Self))
                VfxManager.ShowLockOn(Scene.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本輪機制已結束。");
            NotifyExerciseCompleted();
        }

        // ── 演出 ──

        /// <summary>播放場地效果（〔記錄檔〕257 行的槽位與數值）。</summary>
        protected void MapEffect(uint slot, ushort value) => Scene.PlayMapEffect(slot, value);

        /// <summary>
        /// 首領臺詞（規則 8：一律播放）。row 是 InstanceContentTextData 的列（24000～24018），
        /// 時機〔記錄檔〕267 行（BattleTalk）的時間。用遊戲的對話框顯示文字（沒有語音，實戰也沒有）。
        /// </summary>
        protected void Say(uint row, uint nameId, SimActor speaker = null) => Scene.ShowDialogue(Self, row, nameId, speaker);

        /// <summary>換背景音樂（〔記錄檔〕33 行副本控制器換音樂的時間；編號同原作者 Scene 的各階段）。失敗時只記警告。</summary>
        protected void Bgm(ushort bgm)
        {
            try
            {
                _host.EnvironmentService.SetBgm(bgm);
            }
            catch (Exception error)
            {
                _host.LogWarning($"切換音樂 {bgm:X} 失敗，機制仍會繼續：{error.Message}");
            }
        }

        /// <summary>換天氣（編號同原作者 Scene 的各階段）。失敗時只記警告。</summary>
        protected void Weather(byte weather)
        {
            try
            {
                _host.EnvironmentService.SetWeather(weather);
            }
            catch (Exception error)
            {
                _host.LogWarning($"切換天氣 {weather} 失敗，機制仍會繼續：{error.Message}");
            }
        }

        /// <summary>
        /// 換到另一個階段的場地（地板、背景、天氣、音樂；資料在原作者 Scene 的 P1～P4）。做法同絕 光暗未來殲滅戰全程的 SwitchEnvironment。
        /// 失敗時只記警告，機制繼續。
        /// </summary>
        protected void SwitchEnvironment(PhaseData next, bool music = true)
        {
            try
            {
                var effects = next.MapEffectFlags;
                for (var slot = 0; slot < effects.Count; slot++)
                    if (effects[slot] is ushort mask)
                        Scene.PlayMapEffect((uint)slot, mask);
                _host.EnvironmentService.SetWeather(next.Weather);
                if (music)
                    _host.EnvironmentService.SetBgm(next.BGM);
            }
            catch (Exception error)
            {
                _host.LogWarning($"切換到 {next.Name} 的場地失敗，機制仍會繼續：{error.Message}");
            }
        }
    }
}
