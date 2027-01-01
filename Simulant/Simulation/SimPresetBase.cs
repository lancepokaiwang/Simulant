using Simulant.ACT;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using static Simulant.Utils.Maths;

namespace Simulant.Simulation
{
    /// <summary>八人队的位置，数值对应从 1 开始的小队序号。</summary>
    public enum Role8
    {
        MT = 1, ST, H1, H2, D1, D2, D3, D4
    }

    /// <summary>四人队的位置，数值对应从 1 开始的小队序号。</summary>
    public enum Role4
    {
        T = 1, H, D1, D2
    }

    /// <summary>练习的场地、选项和时间轴入口。每轮使用独立实例执行，界面实例保留选项。</summary>
    public abstract class SimPresetBase : Simulant.SimReplay.IReplaySegmentOwner
    {
        public abstract int TerritoryId { get; }
        public abstract string Name { get; }
        public abstract string Author { get; }
        public abstract DateTime LastUpdated { get; }
        public abstract PhaseData Phase { get; }
        /// <summary>启动和停止模拟时应用的场地效果，默认取对应阶段；空槽位跳过。</summary>
        public virtual IReadOnlyList<ushort?> InitialMapEffects => Phase.MapEffectFlags;
        /// <summary>繁中服分支：副本專用技能在 ContentExAction 表的列號，0 是沒有。</summary>
        public virtual byte DutyAction => 0;
        /// <summary>开场模拟公开场地标点，按设置生成 ACT 日志。停止时本地清除，无标点时保持 null。</summary>
        public virtual WaymarkLayout Waymarks => null;
        public abstract string Description { get; }
        protected const string ManualStartHint = "需要手動開怪的預設使用戰鬥倒計時觸發開怪，如 /cd 10。";
        /// <summary>占位预设设为 false，保留展示信息但禁止创建模拟会话。</summary>
        public virtual bool IsImplemented => true;
        /// <summary>默认布置好场地后立即开战。设为 true 时，由玩家发起倒计时，归零时开战。</summary>
        public virtual bool ManualStart { get; internal set; }
        /// <summary>开战到机制开始的间隔，单位为秒。</summary>
        protected virtual double StartDelay => 2;
        /// <summary>开启 ACT 日志时，进战 0.5 秒后向 Triggernometry 单独发送初始化日志 <c>SimulantInit:此内容</c>，用于不方便拆分初始化的机制。</summary>
        /// <remarks>预设需预留至少 1 秒开场时间。作为子预设运行时不生效。</remarks>
        protected virtual string TriggernometryInitLog => null;

        /// <summary>
        /// 繁中服分支（2026-12-19）：這一輪停止後，介面要重新載入區域並進入預設開始的階段（<see cref="Phase"/>）。
        /// 用在模擬中換過場地、只靠還原場地效果回不去的預設（絕 亞歷山大殲滅戰從 P3、P4 停止時地板與背景都不見）。預設 false，其他預設的行為不變。
        /// 只有執行那一輪的實例（<see cref="CreateRun"/> 建立的）會跑 Prepare／Start，所以要在那個實例上回答；
        /// 會話清理時在 run.Stop() 之前讀一次並記下（<see cref="Runtime.SimSession.ReloadZoneAfterStop"/>），介面上的模板不會被讀。
        /// 介面在使用者停止（按鈕、快捷控制、/e sim stop、重播視窗）後立刻重新載入；沒有先停止就開始下一輪
        /// （開始模擬、重複上場、連續練習的下一輪、重播開始與跳轉）時，在開始之前重新載入。
        /// </summary>
        internal virtual bool ReloadZoneAfterStop => false;

        /// <summary> 全部 Option，包括纯 Label 这种仅用于显示 UI 的假 Option。</summary>
        public abstract List<SimOptionBase> Options { get; }

        /// <summary>介面實際顯示與儲存的選項：預設自己的 Options，加上共用基底自動附加的選項（繁中服分支新增，例如「示範」）。</summary>
        internal virtual IReadOnlyList<SimOptionBase> AllOptions => Options;

        /// <summary>按零基小队下标取得八人队的职能简称。</summary>
        internal static IReadOnlyList<string> Roles => SimPartyNames.Names8;
        internal static readonly int[] AllSlots = Enumerable.Range(0, 8).ToArray();

        /// <summary>按列出顺序显示选项，配置保存对应的值。</summary>
        internal static ComboBoxOption<T> Choice<T>(string property, string label, T defaultValue,
            params (T Value, string Label)[] options)
            => new ComboBoxOption<T>(property, label, defaultValue, options);

        internal static ComboBoxOption<T> Choice<T>(string property, string label, T defaultValue, string hint,
            params (T Value, string Label)[] options)
            => new ComboBoxOption<T>(property, label, defaultValue, options, hint);

        /// <summary>按职能顺序生成下拉选项，默认选中第一项。可指定本机制允许的位置，例如仅 MT、ST。</summary>
        protected static ComboBoxOption<T> RoleOption<T>(string propertyName, string label = "自身職能", params T[] roles)
            where T : struct, Enum
        {
            if (roles.Length == 0)
                roles = (T[])Enum.GetValues(typeof(T));
            return Choice(propertyName, label, roles[0], roles.Select(role => (role, role.ToString())).ToArray());
        }

        /// <summary>开始模拟时应用到本机角色的等级。</summary>
        public abstract int Level { get; }

        // 完整阶段与每次机制共用同一场战斗。各次点名、走位和临时物件留在对应的子预设实例中。
        private protected sealed class RunState
        {
            internal PluginHost Host;
            internal int World;
            internal SimPresetBase Preset;
            internal SimScheduler Scheduler;
            internal Random Random;
            internal Random MovementRandom;
            internal Role8 PlayerSlot = Role8.MT;
            internal double TimelineStartedAt;
            internal double Origin;
            internal bool WeatherChanged;
            internal bool BgmChanged;
            // 繁中服分支：本輪固定過畫面的時刻。
            internal bool TimeFrozen;
            internal bool IsComplete;
            // 以下由繁中服分支新增。完整階段的子預設和父預設共用同一份 RunState，這些也要一起共用。
            internal Action FinishTimeline;
            internal Action ExerciseCompleted;
            internal SegmentRandomSource RandomSource;
            internal SegmentStreams Segment;
            internal SimPresetBase SegmentOwner;
            internal Random OpeningRandom;
            internal bool DemoMode;
            internal readonly Dictionary<Type, PresetConfiguration> SubPresetOptions = new Dictionary<Type, PresetConfiguration>();
            internal int Mistakes;
            internal readonly HashSet<EntityIdentity> MarkedWrong = new HashSet<EntityIdentity>();
        }

        private protected RunState _state = new RunState();

        protected PluginHost _host => _state.Host;
        /// <summary>界面选中的预设，子预设报告整场练习的名称时也使用它。</summary>
        protected SimPresetBase _preset => _state.Preset;

        protected bool IsCurrentWorld => _state.World == _host.WorldGeneration;
        internal bool IsComplete => _state.IsComplete;
        internal SimScheduler Scheduler
        {
            get => _state.Scheduler;
            set => _state.Scheduler = value;
        }

        /// <summary>正常结束时间轴，并由会话统一回收实体和复原场地。</summary>
        internal Action FinishTimeline
        {
            get => _state.FinishTimeline;
            set => _state.FinishTimeline = value;
        }

        /// <summary>本輪練習演完時通知會話，供連續練習判斷何時開始下一輪（繁中服移植新增）。</summary>
        internal Action ExerciseCompleted
        {
            get => _state.ExerciseCompleted;
            set => _state.ExerciseCompleted = value;
        }

        protected void NotifyExerciseCompleted() => ExerciseCompleted?.Invoke();

        /// <summary>
        /// 把另一個預設當成子段落執行時，讓它共用本輪的宿主、排程與亂數（繁中服移植新增）。場景由泛型子類別接手。
        /// 和原作者的 CreateSubPreset 不同：子段落保留自己的 RunState，零點、失誤與段落亂數都和父預設分開。
        /// </summary>
        private protected void AdoptRuntimeCore(SimPresetBase parent)
        {
            _state.Host = parent._host;
            _state.Preset = parent._preset;
            Scheduler = parent.Scheduler;
            // 繁中服分支（模擬重播）：子段落改用自己的段落亂數，單獨重跑這一段時點名、火雷才會和全程相同。
            // 同一個實例重複 AdoptRuntime（例如先 EmbedWithSavedOptions 再 Embed）會拿到同一組，不會多算出現次數。
            if (parent.RandomSource != null)
                UseSegmentRandom(parent.RandomSource, parent.Segment);
            else
                Random = parent.Random;
            // 走位亂數不影響點名，段落之間共用同一條就好。
            MovementRandom = parent.MovementRandom;
            FinishTimeline = parent.FinishTimeline;
            _state.World = parent._state.World;
        }

        /// <summary>整场共享的机制随机源，用于选项、点名、分组和技能变化。</summary>
        protected internal Random Random
        {
            get => _state.Random;
            internal set => _state.Random = value;
        }

        // ── 段落亂數（繁中服分支新增，模擬重播用）──
        /// <summary>本場模擬的段落亂數來源；由會話建立，子段落沿用父預設的來源。</summary>
        internal SegmentRandomSource RandomSource => _state.RandomSource;
        /// <summary>這個段落實例拿到的亂數。</summary>
        internal SegmentStreams Segment => _state.Segment;
        /// <summary>段落的識別：預設的類別全名。</summary>
        internal string SegmentKey => GetType().FullName;
        /// <summary>只在單獨執行時才跑的開場抽籤（選項的隨機值、開場擺位）用這條，不消耗段落亂數。</summary>
        protected internal Random OpeningRandom => _state.OpeningRandom;

        /// <summary>從來源取得這個段落實例的亂數：機制用 Random，開場用 OpeningRandom。</summary>
        /// <param name="parent">串接時父預設的段落；根段落為 null。重播用它算出每個段落在哪裡結束。</param>
        internal void UseSegmentRandom(SegmentRandomSource source, SegmentStreams parent = null)
        {
            _state.RandomSource = source ?? throw new ArgumentNullException(nameof(source));
            var previous = Segment;
            _state.SegmentOwner = this;
            _state.Segment = source.Issue(this, SegmentKey, parent);
            Random = Segment.Exercise;
            _state.OpeningRandom = Segment.Opening;
            if (!ReferenceEquals(previous, Segment))
                Simulant.SimReplay.ReplayCapture.Current?.Segment(Segment);
        }

        /// <summary>
        /// 段落讀取全域設定或其他預設存下的值時經過這裡（繁中服分支新增，模擬重播）：
        /// 記錄時寫進重播檔並傳回目前的值；重播時傳回紀錄裡的值（紀錄沒有時用目前的值），重播結果才會和當時相同。
        /// </summary>
        /// <param name="name">設定名稱，同一段落內不重複。</param>
        /// <param name="liveValue">目前設定的值（不變文化字串）。</param>
        internal string ReplayableSetting(string name, string liveValue)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null)
                return replay.TryGetSetting(SegmentKey, Segment?.Occurrence ?? 0, name, out var recorded) ? recorded : liveValue;

            Simulant.SimReplay.ReplayCapture.Current?.Setting(this, name, liveValue);
            return liveValue;
        }

        /// <summary><see cref="ReplayableSetting(string, string)"/> 的型別版本：值用不變文化字串記錄與取回。</summary>
        internal T ReplayableSetting<T>(string name, T liveValue)
        {
            var converter = System.ComponentModel.TypeDescriptor.GetConverter(typeof(T));
            var text = ReplayableSetting(name, converter.ConvertToInvariantString(liveValue));
            try
            {
                return (T)converter.ConvertFromInvariantString(text);
            }
            catch (Exception)
            {
                // 紀錄的值在這個版本已經不存在（例如列舉改名）：用目前的值。
                return liveValue;
            }
        }

        /// <summary>
        /// 串接時拆成獨立段落的回合（不是預設，例如 P5 完整裡的光塵之劍）索取自己的段落亂數（繁中服分支新增，模擬重播）。
        /// 段落鍵用單獨預設的類別全名，所以從這一輪開始重播時，單獨的預設拿到的亂數和當時相同。
        /// </summary>
        /// <param name="owner">回合本身；結尾記錄選項值時用（實作 IReplaySegmentOwner 時）。</param>
        /// <param name="standalone">這種回合的單獨預設型別。</param>
        /// <param name="origin">這一輪的零點（排程器的絕對秒數）。</param>
        /// <returns>沒有段落亂數來源（舊流程）時為 null。</returns>
        internal SegmentStreams IssueRoundSegment(object owner, Type standalone, double origin)
        {
            if (RandomSource == null)
                return null;

            var streams = RandomSource.Issue(owner, standalone.FullName, Segment);
            Simulant.SimReplay.ReplayCapture.Current?.Segment(streams);
            Simulant.SimReplay.ReplayCapture.Current?.Anchor(streams, origin);
            Simulant.SimReplay.ReplayPlayback.Current?.OnAnchor(streams.Key, streams.Occurrence, origin);
            return streams;
        }

        IReadOnlyList<KeyValuePair<string, string>> Simulant.SimReplay.IReplaySegmentOwner.DescribeOptionValues() => DescribeOptionValues();

        /// <summary>本段落目前每個選項屬性的值（屬性名稱、不變文化字串），重播檔結尾記錄用（繁中服分支新增，模擬重播）。</summary>
        internal IReadOnlyList<KeyValuePair<string, string>> DescribeOptionValues()
            => GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0 &&
                    (property.GetCustomAttribute<SimOptionAttribute>() != null ||
                        // 繁中服分支：原作者的副本不再標記屬性，改看選項清單有沒有列出它。
                        AllOptions.Any(option => option.PropertyName == property.Name)))
                .Select(property =>
                {
                    var value = property.GetValue(this);
                    return new KeyValuePair<string, string>(property.Name, value == null ? null :
                        System.ComponentModel.TypeDescriptor.GetConverter(property.PropertyType).ConvertToInvariantString(value));
                })
                .ToArray();

        /// <summary>
        /// 從段落開始重播時，把這個段落結尾時每個選項屬性的實際值（OV 行）逐一以屬性名稱設定（繁中服分支新增，模擬重播）。
        /// 不只標了 SimOption 的屬性，例如 P5 各輪的 RoundOccurrence。找不到或轉換失敗的只警告。
        /// </summary>
        private protected void ApplyRecordedOptionValues(Simulant.SimReplay.ReplayPlayback replay)
        {
            if (!replay.TryGetOptionValues(SegmentKey, Segment?.Occurrence ?? 0, out var values))
            {
                _host.LogWarning($"重播：紀錄裡沒有「{Name}」結尾時的選項值，用紀錄開頭的選項。");
                return;
            }

            foreach (var pair in values)
            {
                var property = GetType().GetProperty(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (property == null || !property.CanWrite || property.GetIndexParameters().Length != 0)
                {
                    _host.LogWarning($"重播：「{Name}」沒有可以設定的屬性「{pair.Key}」（插件版本不同？），略過。");
                    continue;
                }

                SetRecordedProperty(property, pair.Value, "選項", "屬性");
            }
        }

        /// <summary>
        /// 把紀錄裡的字串值轉成屬性型別並設定，成功與失敗各記一行日誌（失敗只警告）；
        /// <see cref="ApplyRecordedOptionValues"/> 與 <see cref="ApplyLegacyRecordedOptions"/> 共用。
        /// </summary>
        /// <param name="successLabel">成功日誌裡屬性名稱前的字，例如「選項」。</param>
        /// <param name="failureLabel">失敗日誌裡屬性名稱前的字，例如「屬性」。</param>
        private void SetRecordedProperty(PropertyInfo property, string raw, string successLabel, string failureLabel)
        {
            try
            {
                var value = raw == null ? null
                    : System.ComponentModel.TypeDescriptor.GetConverter(property.PropertyType).ConvertFromInvariantString(raw);
                property.SetValue(this, value);
                _host.LogSim(FormattableString.Invariant($"重播：{successLabel} {property.Name} = {value}（紀錄當時的值）"));
            }
            catch (Exception error)
            {
                _host.LogWarning($"重播：「{Name}」的{failureLabel}「{property.Name}」無法設成「{raw}」：{error.Message}");
            }
        }

        /// <summary>
        /// 從段落開始重播、還原當時已陣亡的隊員（繁中服分支新增，模擬重播）。
        /// 預設直接讓那個人倒下；有自己陣亡處理的副本（絕 光暗未來殲滅戰、極 永恆黑暗殲滅戰）覆寫成同一套處理。
        /// </summary>
        internal virtual void ReplayRestoreDeath(int slot)
        {
            var party = ReplayParty;
            if (party == null || slot < 0 || slot >= party.Count)
                return;
            var actor = party[slot];
            if (actor != null && actor.IsActive && actor.Entity.Hp != 0)
                actor.TakeDamage(actor.Entity.Hp);
        }

        /// <summary>
        /// 由流程最上層的預設決定、串接的子段落跟著最上層的選項屬性名稱（繁中服分支新增，模擬重播，最終審查 I-3），
        /// 例如依輸出扣血。從段落開始重播時，單獨的預設自己就是最上層，這些屬性要照紀錄裡最上層預設當時的值。
        /// </summary>
        internal virtual IEnumerable<string> RootGovernedOptions => Array.Empty<string>();

        /// <summary>從段落開始重播時，把 <see cref="RootGovernedOptions"/> 設成紀錄最上層預設結尾時的值；紀錄沒有時不動。</summary>
        private protected void ApplyRootGovernedOptions(Simulant.SimReplay.ReplayPlayback replay)
        {
            foreach (var name in RootGovernedOptions)
            {
                if (!replay.Record.TryGetRootOptionValue(name, out var raw))
                    continue;

                var property = GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (property == null || !property.CanWrite || property.GetIndexParameters().Length != 0)
                    continue;

                try
                {
                    var value = raw == null ? null
                        : System.ComponentModel.TypeDescriptor.GetConverter(property.PropertyType).ConvertFromInvariantString(raw);
                    property.SetValue(this, value);
                    _host.LogSim(FormattableString.Invariant($"重播：選項 {name} = {value}（照紀錄最上層預設當時的值）"));
                }
                catch (Exception error)
                {
                    _host.LogWarning($"重播：「{Name}」的屬性「{name}」無法設成最上層的「{raw}」：{error.Message}");
                }
            }
        }

        // ── 重播記錄需要的資訊（繁中服分支新增）；由有場景的子類別提供 ──
        /// <summary>練習者在小隊中的位子（0 起算）；沒有小隊時為 -1。</summary>
        internal virtual int ReplaySelf => -1;
        /// <summary>本輪是否為示範模式。</summary>
        internal virtual bool ReplayDemo => false;
        internal virtual bool DemoSelected => false;
        /// <summary>依位子排列的小隊。</summary>
        internal virtual IReadOnlyList<SimActor> ReplayParty => Array.Empty<SimActor>();
        /// <summary>本機角色。</summary>
        internal virtual SimActor ReplayLocalPlayer => null;
        /// <summary>要記錄軌跡的敵人：本輪的角色扣掉小隊、本機角色與技能假人。</summary>
        internal virtual IEnumerable<SimActor> ReplayEnemies => Enumerable.Empty<SimActor>();

        /// <summary>整场共享的走位随机源，用于落点、路线、面向和假队员的行动时机。</summary>
        protected internal Random MovementRandom
        {
            get => _state.MovementRandom;
            internal set => _state.MovementRandom = value;
        }

        /// <summary>为会话创建独立的执行实例，界面保存的选项在每轮开始时读入。</summary>
        internal SimPresetBase CreateRun(PluginHost host)
        {
            var run = (SimPresetBase)Activator.CreateInstance(GetType());
            run._state.Host = host ?? throw new ArgumentNullException(nameof(host));
            run._state.World = host.WorldGeneration;
            run._state.Preset = this;
            return run;
        }

        public override string ToString() => $"[模擬] {Name}";

        public SimSession CreateSimSession(PluginHost host)
            => CreateSimSession(host, null);

        public SimSession CreateSimSession(PluginHost host, int? randomSeed)
        {
            if (!IsImplemented)
                throw new InvalidOperationException($"預設「{Name}」尚未實現，暫不能開始模擬。");

            return new SimSession(host, this, randomSeed);
        }

        /// <summary>重播用的會話（繁中服分支新增）：種子照紀錄。呼叫端應該傳入新建立的預設實例，不要用介面上的那一個。</summary>
        internal SimSession CreateReplaySession(PluginHost host, Simulant.SimReplay.ReplayPlayback replay)
        {
            if (!IsImplemented)
                throw new InvalidOperationException($"預設「{Name}」尚未實現，不能重播。");
            if (replay == null)
                throw new ArgumentNullException(nameof(replay));

            return new SimSession(host, this, replay.Seed, replay);
        }

        internal abstract void Prepare(SimEntityManager entities);
        internal abstract void Start(Action onPartyReady = null);

        internal void Stop()
        {
            _host.LogSim($"正在停止模擬：{_preset.Name}（{_preset.Phase.Name}）");
            TryStop(OnStop);
            TryStop(AfterStop);
            if (_state.WeatherChanged && IsCurrentWorld)
                TryStop(() => _host.EnvironmentService.SetWeather(Phase.Weather, 0));
            if (_state.BgmChanged && IsCurrentWorld)
                TryStop(() => _host.EnvironmentService.SetBgm(Phase.BGM));
            // 時刻是整個客戶端共用的，換了區域也要還原。
            if (_state.TimeFrozen)
                TryStop(() => _host.EnvironmentService.FreezeTime(null));
        }

        // 个别恢复步骤失败时，仍需继续恢复其余项目。
        private void TryStop(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _host.LogError($"模擬停止失敗：{ex}");
            }
        }

        /// <summary>在调度线程上布置实体，通过 StartCombat 指定开战后执行的步骤。</summary>
        protected virtual void OnStart()
        {
            // 繁中服分支：自有副本仍由 BuildTimeline 排出時間軸，實體在節點裡非同步準備、由就緒回呼接續。
            var timeline = new SimTimeline();
            BuildTimeline(timeline);
            Scheduler.ScheduleAfter(0, () => Play(timeline), "開始時間軸");
        }

        /// <summary>繁中服分支：保留原作者改成 OnStart 之前的入口；兩者擇一覆寫。</summary>
        protected virtual void BuildTimeline(SimTimeline timeline)
            => throw new NotSupportedException("本預設沒有定義開場流程。");

        /// <summary>进战后在副本时间轴接收本机技能结算。平 A 可用 IsAutoAttack 区分，子预设由完整阶段按需转发。</summary>
        internal virtual void OnPlayerAbility(PlayerActionResult result)
        {
        }

        protected virtual void OnStop()
        {
        }

        /// <summary>
        /// 歸還演出借用的介面與鏡頭（繁中服分支新增）。模擬出錯時由會話立刻呼叫，之後停止時 OnStop 還會再跑一次，所以要能重複呼叫。
        /// 演出會隱藏介面或移動鏡頭的預設要覆寫。
        /// </summary>
        internal virtual void ReturnScreen()
        {
        }

        /// <summary>
        /// 暫停（true）與恢復（false）時由會話呼叫（繁中服分支新增）：暫停時歸還借用的介面與鏡頭，恢復之前不能再借。
        /// 呼叫的執行緒不是排程執行緒，暫停那一刻可能還有節點在執行，覆寫時要自己防止同時進出演出。
        /// </summary>
        internal virtual void HoldScreen(bool held)
        {
            if (held)
                ReturnScreen();
        }

        /// <summary>共用基底自己的收尾，在預設的 OnStop 之後執行（繁中服分支新增）。</summary>
        private protected virtual void AfterStop()
        {
        }

        /// <summary>临时切换天气和音乐，停止时只还原本轮改动过的项目。</summary>
        protected void SetEnvironment(PhaseData phase, float transition = 0)
        {
            SetWeather(phase.Weather, transition);
            SetBgm(phase.BGM);
        }

        protected void SetWeather(byte weather, float transition)
        {
            _state.WeatherChanged = weather != Phase.Weather;
            _host.EnvironmentService.SetWeather(weather, transition);
        }

        /// <summary>繁中服分支：固定畫面的時刻（一天中的第幾秒），停止時還原。</summary>
        protected void FreezeTime(long secondOfDay)
        {
            if (_host.EnvironmentService.FreezeTime(secondOfDay))
                _state.TimeFrozen = true;
        }

        /// <summary>繁中服分支：允許動作檔裡的鏡頭軌接管鏡頭。停止、暫停、出錯時由 <see cref="SimSession"/> 還原。</summary>
        protected void AllowTimelineCamera() => _host.EnvironmentService.AllowTimelineCamera();

        /// <summary>繁中服分支：整個畫面轉白。停止、暫停、出錯時會立刻退掉。</summary>
        protected void WhiteOut(float seconds) => _host.EnvironmentService.WhiteOut(seconds);

        /// <summary>繁中服分支：從 <see cref="WhiteOut"/> 的全白退回來。</summary>
        protected void WhiteIn(float seconds) => _host.EnvironmentService.WhiteIn(seconds);

        protected void SetBgm(ushort bgm)
        {
            _state.BgmChanged = bgm != Phase.BGM;
            _host.EnvironmentService.SetBgm(bgm);
        }

        /// <summary>子轴以当前节点的计划时间为原点，因此父节点迟到不会逐层积累漂移。</summary>
        protected void Play(SimTimeline timeline, double delaySeconds = 0)
            => Scheduler.Play(timeline, delaySeconds);

        /// <summary>默认立即初检。指定激活延迟时从实际时刻起等待，此后每次从检查结束时计时。</summary>
        internal void Poll(double interval, Func<bool> update, string name, double firstDelay = 0)
        {
            void Check()
            {
                if (!IsComplete && update())
                    Scheduler.ScheduleAfter(interval, Check, name);
            }
            if (firstDelay == 0)
                Check();
            else
                Scheduler.ScheduleAfter(firstDelay, Check, name);
        }

        // 繁中服分支：串接執行的子段落需要把零點設成父時間軸上的位置，因此開放給組件內設定。
        // 繁中服分支（模擬重播）：每次設定零點都記進重播檔，重播時用來對齊各段的時間。
        internal double Origin
        {
            get => _state.Origin;
            set
            {
                _state.Origin = value;
                Simulant.SimReplay.ReplayCapture.Current?.Anchor(this, value);
                // 重播時用同一段落第幾次設定零點對上紀錄，把軌跡、技能、血量平移到現在的零點。
                Simulant.SimReplay.ReplayPlayback.Current?.OnAnchor(SegmentKey, Segment?.Occurrence ?? 0, value);
            }
        }

        internal volatile QuickProgress QuickPhase;
        internal virtual int QuickSection => -1;

        /// <summary>
        /// 繁中服分支：<see cref="Now"/> 與 Move 是否以目前機制子軸的起點計時（原作者的新做法）。
        /// 沿用 BuildTimeline 開場、用 EmbedInto 串接的副本自己設定 Origin，設為 false 維持以 Origin 計時。
        /// </summary>
        private protected virtual bool ClockFollowsSubTimeline => true;

        /// <summary>整轮练习的经过时间，用于比较跨机制的时间戳。</summary>
        internal double Elapsed => Scheduler.ElapsedSeconds - Origin;
        internal double TimelineOrigin => (ClockFollowsSubTimeline ? Scheduler.CurrentTimelineOrigin : null) ?? Origin;
        /// <summary>当前机制子轴的经过时间，与 Move 的到达时刻共用一个起点。</summary>
        internal double Now => Scheduler.ElapsedSeconds - TimelineOrigin;

        /// <summary>记录时间轴的实际起点，快进和开场演出通过偏移量共用这个零点。</summary>
        protected void BeginTimeline(double offset = 0)
        {
            _state.TimelineStartedAt = Scheduler.ElapsedSeconds;
            Origin = _state.TimelineStartedAt + offset;
            Scheduler.CurrentTimelineOrigin = Origin;
        }

        // ── 繁中服分支（重播跳轉）：最上層預設從某個段落接續播到紀錄結束 ──

        /// <summary>
        /// 這個最上層預設支援重播時從子段落接續（零點往前平移、略過起點之前的段落）。
        /// 不支援的維持舊做法：用段落自己的單獨預設、播到段落結尾。
        /// </summary>
        internal virtual bool SupportsReplayStartAtSegment => false;

        /// <summary>這場是重播，而且最上層預設從段落接續。</summary>
        internal bool IsReplaySeek => Simulant.SimReplay.ReplayPlayback.Current?.Mode == Simulant.SimReplay.ReplayLaunchMode.RootSeek;

        /// <summary>
        /// 最上層接續時，這條時間軸（擁有者為 <paramref name="timelineOwner"/>，null 表示這個預設自己）要從第幾秒開始：
        /// 起點的零點減去擁有者在紀錄裡第一次的零點（紀錄時間）。擁有者不是起點的祖先、沒有錨點或不是接續時傳回 0。
        /// </summary>
        internal double ReplaySeekCut(SegmentStreams timelineOwner)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay == null || replay.Mode != Simulant.SimReplay.ReplayLaunchMode.RootSeek || replay.StartSegment == null)
                return 0;

            var key = timelineOwner?.Key ?? SegmentKey;
            var occurrence = timelineOwner?.Occurrence ?? Segment?.Occurrence ?? 0;
            if (!replay.IsAncestorOfStart(key, occurrence))
                return 0;
            var ownerOrigin = replay.RecordedOrigin(key, occurrence);
            return ownerOrigin == null ? 0 : Math.Max(0, replay.StartSegment.RecordedOrigin - ownerOrigin.Value - ReplaySeekCutTolerance);
        }

        /// <summary>
        /// 紀錄時間的差和時間軸上的段落起點可能有些微誤差（紀錄到小數 4 位）；cut 少算這麼多，
        /// 和起點同一刻的上層節點（例如起點的臺詞）仍會執行。〔自訂〕
        /// </summary>
        internal const double ReplaySeekCutTolerance = 0.05;

        /// <summary>
        /// 最上層接續時，最內層段落為 <paramref name="owner"/> 的節點在 cut 之前是否保留：
        /// 最上層（null）與起點的祖先不保留，被略過的段落不保留，其餘（起點、子孫、之後的段落）保留。
        /// </summary>
        internal bool KeepsEarlyNodesForReplaySeek(SegmentStreams owner)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay == null || replay.Mode != Simulant.SimReplay.ReplayLaunchMode.RootSeek)
                return true;
            if (owner == null || replay.IsAncestorOfStart(owner.Key, owner.Occurrence))
                return false;
            return !replay.IsSkipped(owner);
        }

        /// <summary>純函式版本，見 <see cref="SegmentGate.FilterForReplaySeek"/>。</summary>
        internal static SimTimeline FilterForReplaySeek(SimTimeline timeline, double cut, Func<SegmentStreams, bool> isSkipped,
            Func<SegmentStreams, bool> keepsEarlyNodes)
            => SegmentGate.FilterForReplaySeek(timeline, cut, isSkipped, keepsEarlyNodes);

        /// <summary>
        /// 最上層接續時過濾這條時間軸（擁有者為 <paramref name="timelineOwner"/>）；不是接續時原樣傳回。
        /// 傳回 cut，呼叫端用它把零點往前平移。
        /// </summary>
        internal SimTimeline FilterForReplaySeek(SimTimeline timeline, SegmentStreams timelineOwner, out double cut)
        {
            cut = ReplaySeekCut(timelineOwner);
            return FilterForReplaySeek(timeline, cut);
        }

        /// <summary>同上，cut 由呼叫端決定（例如全程從後面的階段開始時，最上層不切）。</summary>
        internal SimTimeline FilterForReplaySeek(SimTimeline timeline, double cut)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay == null || replay.Mode != Simulant.SimReplay.ReplayLaunchMode.RootSeek)
                return timeline;
            return SegmentGate.FilterForReplaySeek(timeline, cut, replay.IsSkipped, KeepsEarlyNodesForReplaySeek);
        }

        /// <summary>
        /// 最上層接續時，在主時間軸開始之前補上起點之前的段落留下的狀態（例如首領的可否選中、場地）。
        /// 預設什麼都不做；各串接預設依稽核覆寫。
        /// </summary>
        private protected virtual void PrepareReplaySeek(Simulant.SimReplay.ReplaySegment start)
        {
        }

        /// <summary>按本轮零点排入节点；快进跳过的时段在实际开场时按原顺序处理。</summary>
        internal void PlayFromOrigin(SimTimeline timeline)
            => Scheduler.PlayAt(timeline, Origin, _state.TimelineStartedAt);

        // 繁中服分支：進戰需要場景，實作在 SimPresetBase<TScene>。
        private protected virtual void WaitForPull()
        {
        }

        internal virtual void EnterCombat()
        {
        }

        /// <summary>
        /// 繁中服分支：自有副本在時間軸的第一個節點才非同步生成小隊（見 PrepareParty(Action)），由 EnterCombatUnlessCountingDown 進戰；
        /// 原作者的副本由 Start 先建好小隊。和 <see cref="ClockFollowsSubTimeline"/> 是同一批預設。
        /// </summary>
        private protected virtual bool PreparesOwnParty => !ClockFollowsSubTimeline;

        /// <summary>
        /// 繁中服分支：開場時要不要先進戰並等 OverlayPlugin 的進戰日誌（104），觸發器才來得及初始化。
        /// 手動開怪、重播與自有副本各有自己的進戰時機，不等。
        /// </summary>
        internal bool WaitsForCombatLog => !ManualStart && !PreparesOwnParty && Simulant.SimReplay.ReplayPlayback.Current == null;

        /// <summary>繁中服分支：沿用原本的倒數起點，先記下本段零點，串接後不能讀到下一段的零點。</summary>
        protected void ScheduleOpeningCountdown(int countdown, string what = "戰鬥", Action onPull = null)
        {
            if (countdown <= 0 || IsReplaySeek) return;
            var pullTime = Origin;
            // 串接時由子段落排倒數，所以記在共用的實體管理器上。
            WaitForPull();
            ScheduleAtOrNow(-countdown, () =>
            {
                _host?.ShowOpeningCountdown(new OpeningCountdown(Scheduler, countdown, pullTime));
                GameChat.SendEcho($"{what}開始倒數 {countdown} 秒。", OpeningCountdown.BoundarySound);
            }, "開場倒數");
            foreach (int remaining in OpeningCountdown.Ticks(countdown))
                ScheduleAtOrNow(-remaining, () => GameChat.SendEcho($"{remaining}", OpeningCountdown.TickSound), "開場倒數");
            ScheduleAtOrNow(0, () =>
            {
                EnterCombat();
                onPull?.Invoke();
                GameChat.SendEcho($"{what}開始！", OpeningCountdown.BoundarySound);
            }, "開場倒數結束");
        }

        /// <summary>按机制零点安排一个步骤。开场前可用负偏移，已到期的步骤从当前实际时刻入队。</summary>
        protected void ScheduleAtOrNow(double relativeTime, Action action, string name)
            => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, Origin + relativeTime), action, name);

        /// <summary>在开场节点中展开子轴，保留它与已经入队的同刻节点的顺序。</summary>
        protected void QueueFromOrigin(SimTimeline timeline, string name)
            => Scheduler.Schedule(Origin, () => Play(timeline), name);

        /// <summary>从实体实际就绪或到达时刻起等待，再开始播放机制。</summary>
        protected void PlayAfterReady(SimTimeline timeline, double delaySeconds, string name)
            => Scheduler.ScheduleAfter(delaySeconds, () => Play(timeline), name);

        /// <summary>繁中服分支：自有副本用；全部實體就緒後先套用開場狀態，再從那一刻起等待入場演出。</summary>
        protected Action WhenActorsReady(int count, double delaySeconds, Action begin, string name, Action onAllReady = null)
            => SimScene.WhenAllActorsReady(count, () =>
            {
                onAllReady?.Invoke();
                Scheduler.ScheduleAfter(delaySeconds, begin, name);
            });

        /// <summary>
        /// 串接執行時，讓子段落採用使用者單獨練習該預設時的選項（繁中服分支新增）。
        /// 順序與介面相同：同副本共用的選擇 → 該預設存過的值 → 繁中服預設值（TcDefaults）→ 選項本身的預設值。
        /// 職能與示範模式由呼叫端在之後改回父預設的值。
        /// </summary>
        internal void LoadSavedOptions()
        {
            var saved = _host.Configuration.Presets.Find(item => item.Id == GetType().FullName);
            // 繁中服分支（模擬重播）：重播時改用紀錄裡這個段落當時套用的原始值，不讀使用者現在存下的選項。
            IReadOnlyDictionary<string, string> recorded = null;
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null && !replay.TryGetSavedOptions(SegmentKey, Segment?.Occurrence ?? 0, out recorded))
                _host.LogWarning($"重播：紀錄裡沒有「{Name}」的選項，改用目前存下的選項，結果可能和當時不同。");
            foreach (var option in AllOptions)
            {
                if (string.IsNullOrEmpty(option.PropertyName))
                    continue;

                try
                {
                    var value = recorded != null
                        ? (recorded.TryGetValue(option.PropertyName, out var raw) ? raw : null)
                        : option.SharedValue(_host.Configuration, TerritoryId)
                        ?? saved?.Options.Find(item => item.Name == option.PropertyName)?.Value
                        ?? TcDefaults.Find(GetType().Name, option.PropertyName);
                    if (value != null)
                        option.RestoreValue(value);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"串接「{Name}」時選項「{option.PropertyName}」無法還原，改用預設值：{error.Message}");
                }
            }
            LoadOptionsFrom(AllOptions);
            if (recorded != null)
                ApplyLegacyRecordedOptions(recorded);
        }

        /// <summary>
        /// 重播時，把舊版紀錄裡已不存在的選項（例如 tc.6 的 TankSwap 勾選）設給同名的 <see cref="ReplayLegacyOptionAttribute"/> 屬性
        /// （繁中服分支，模擬重播：舊重播檔的「不換 T」不能變成換 T）。轉換方式與 ApplyRecordedOptionValues 相同；失敗只警告。
        /// </summary>
        private void ApplyLegacyRecordedOptions(IReadOnlyDictionary<string, string> recorded)
        {
            var current = new HashSet<string>(AllOptions.Where(o => !string.IsNullOrEmpty(o.PropertyName)).Select(o => o.PropertyName));
            foreach (var pair in recorded)
            {
                if (current.Contains(pair.Key))
                    continue;
                var property = GetType().GetProperty(pair.Key, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (property == null || !property.CanWrite || property.GetIndexParameters().Length != 0
                    || property.GetCustomAttribute<ReplayLegacyOptionAttribute>() == null)
                    continue;

                SetRecordedProperty(property, pair.Value, "舊版選項", "舊版選項");
            }
        }

        /// <summary>按属性顺序解析随机值，调整界面顺序不改变抽签结果。</summary>
        internal void LoadOptionsFrom(IEnumerable<SimOptionBase> source)
        {
            var options = (source ?? Enumerable.Empty<SimOptionBase>())
                .Where(option => !string.IsNullOrEmpty(option.PropertyName))
                .ToDictionary(option => option.PropertyName);
            foreach (var property in GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (!options.TryGetValue(property.Name, out var option))
                {
                    // 繁中服分支：自有副本用 SimOption 標記屬性，漏列選項時要立刻發現。
                    if (property.GetCustomAttribute<SimOptionAttribute>()?.IsOptional == false)
                        throw new InvalidOperationException($"配置選項 {GetType().Name} 的標記屬性 {property.Name} 在介面中未找到對應選項。");
                    continue;
                }

                // 繁中服分支（模擬重播）：選項的隨機值用開場亂數，單獨執行與串接時都不消耗段落亂數。
                option.ApplyValue(this, property, OpeningRandom ?? Random);
                options.Remove(property.Name);

                var optionValue = property.GetValue(this);
                _host.LogSim(FormattableString.Invariant($"應用當前模擬選項：{property.Name} = {optionValue}"));
                // 繁中服分支（模擬重播）：記下選項的原始值與實際套用的值（隨機選項抽出的結果）。
                // 值的轉換在記錄器的保護範圍內做，轉換失敗只停止記錄，不影響載入選項。
                Simulant.SimReplay.ReplayCapture.Current?.Option(this, property, option, optionValue);
            }

            // 繁中服分支：連動選項由子段落自己讀取，最上層的預設本來就沒有對應的屬性。
            var missing = options.Keys.Where(name => !name.StartsWith(MechanicOptions.LinkedPrefix, StringComparison.Ordinal)).ToArray();
            if (missing.Length != 0)
                throw new InvalidOperationException($"{GetType().Name} 未定義選項對應的屬性：{string.Join("、", missing)}。");
        }
    }

    /// <summary>由预设声明本轮场景类型，创建的同一实例供时间轴和机制使用。</summary>
    public abstract partial class SimPresetBase<TScene> : SimPresetBase where TScene : SimScene
    {
        /// <summary>本轮练习共享的场景，在加载预设选项前创建。</summary>
        internal TScene Scene { get; private set; }

        /// <summary>把另一個預設當成子段落執行時，讓它共用本輪的宿主、場景、排程與亂數（繁中服移植新增）。</summary>
        internal void AdoptRuntime(SimPresetBase<TScene> parent)
        {
            AdoptRuntimeCore(parent);
            Scene = parent.Scene;
            PlayerSlot = parent.PlayerSlot;
            DemoMode = parent.DemoMode;
        }

        /// <summary>這個位子的隊員目前是否接受走位指揮；副本可覆寫（例如已陣亡的人不走位）。繁中服分支新增。</summary>
        protected internal virtual bool CanDirect(int slot) => true;

        /// <summary>在当前场景中为一次机制创建独立实例，只读取本轮解法，不重复布置小队、开怪或启动时间轴。</summary>
        protected T CreateSubPreset<T>() where T : SimPresetBase<TScene>, new()
        {
            var child = new T
            {
                _state = _state,
                Scene = Scene
            };
            // 繁中服分支：選項經過機制選項的共用值與重播紀錄，不直接讀設定檔。
            child.LoadSubPresetOptions(SubPresetOptions(child));
            return child;
        }

        /// <summary>
        /// 繁中服分支：子預設沿用的選項。順序是同副本共用的選擇、單獨練習存下的值，都沒有時由子預設自己決定。
        /// 每個值都寫進重播檔，重播時改用紀錄的值。沒有這些紀錄的舊錄影沿用單獨練習存下的值。
        /// 同一種子預設在一場裡可以建立多次，只讀取與記錄一次。
        /// </summary>
        private PresetConfiguration SubPresetOptions(SimPresetBase child)
        {
            if (_state.SubPresetOptions.TryGetValue(child.GetType(), out var known))
                return known;

            var saved = _host.Configuration.Presets.Find(item => item.Id == child.GetType().FullName);
            var result = new PresetConfiguration { Id = child.GetType().FullName };
            foreach (var option in child.Options)
            {
                // 職能由整輪共用，不從單獨練習的設定讀。
                if (string.IsNullOrEmpty(option.PropertyName) || option.PropertyName == nameof(PlayerSlot))
                    continue;

                var value = (IsReplay ? null : option.SharedValue(_host.Configuration, child.TerritoryId))
                    ?? saved?.Options.Find(item => item.Name == option.PropertyName)?.Value;
                // 選項清單是共用機制的實例，名稱沿用改架構前的「類別.屬性」。
                value = (_state.SegmentOwner ?? this).ReplayableSetting(child.GetType().Name + "." + option.PropertyName, value ?? string.Empty);
                if (!string.IsNullOrEmpty(value))
                    result.Options.Add(new PresetOptionConfiguration { Name = option.PropertyName, Value = value });
            }
            return _state.SubPresetOptions[child.GetType()] = result;
        }

        /// <summary>完整阶段复用单练的解法时，在这里选择沿用的选项及本轮独立随机的条件。</summary>
        protected virtual void LoadSubPresetOptions(PresetConfiguration options)
        {
        }

        /// <summary>副本需要声明的假实体的数量。需要确保足够假实体轮换使用。</summary>
        protected virtual int HelperCount => 0;

        /// <summary>八人队练习选择的职能。预设在 Options 中加入 Role8Option() 时才显示。</summary>
        public Role8 PlayerSlot
        {
            get => _state.PlayerSlot;
            set => _state.PlayerSlot = value;
        }

        protected static ComboBoxOption<Role8> Role8Option() => RoleOption<Role8>(nameof(PlayerSlot));

        // ── 示範模式（繁中服分支新增）──
        /// <summary>示範：自己的位子由替身照模擬隊員的走位跑，本人旁觀，不受機制判定。選項由 AllOptions 自動附加在職能選項後面。</summary>
        [SimOption(IsOptional = true)]
        public bool DemoMode
        {
            get => _state.DemoMode;
            set => _state.DemoMode = value;
        }

        /// <summary>本輪是否為示範模式。單人練習沒有模擬隊員，不適用。</summary>
        internal bool IsDemo => DemoMode && !IsSolo;

        /// <summary>
        /// 這一場是重播（繁中服分支新增）。機制邏輯照紀錄的模式（IsDemo、IsSimulated 不變），
        /// 但練習者那一格一律由替身站位，本人旁觀。
        /// </summary>
        internal bool IsReplay => Simulant.SimReplay.ReplayPlayback.Current != null;

        /// <summary>本人是否旁觀（示範或重播）：自己的位子由替身站位，本人不受判定、不能用技能。</summary>
        internal bool IsSpectating => IsDemo || IsReplay && !IsSolo;

        /// <summary>這個位子是否由模擬隊員（或示範替身）站位，也就是可以由時間軸指揮走位。自己的位子只有在示範模式下才是。</summary>
        internal bool IsSimulated(int slot) => slot != Self || IsDemo;

        /// <summary>本機角色。只有本機才看得到的演出（副本控制器指令、定點特效、獲得物品）要送給它；示範模式下它不在小隊名單裡。</summary>
        internal SimActor Me => Scene.LocalPlayer ?? Scene.Party[Self];

        internal override int ReplaySelf => IsSolo ? 0 : Self;
        internal override bool ReplayDemo => IsDemo;

        // 建立檔案在 Prepare 套用選項之前，從原預設讀取已勾選的示範開關。
        internal override bool DemoSelected => AllOptions.OfType<CheckBoxOption>()
            .Any(option => option.PropertyName == nameof(DemoMode) && option.GetValue());
        internal override IReadOnlyList<SimActor> ReplayParty => Scene?.Party;
        internal override SimActor ReplayLocalPlayer => Scene?.LocalPlayer;

        internal override IEnumerable<SimActor> ReplayEnemies
        {
            get
            {
                var scene = Scene;
                if (scene == null)
                    return Enumerable.Empty<SimActor>();

                var excluded = new HashSet<SimActor>(scene.Party);
                if (scene.LocalPlayer != null)
                    excluded.Add(scene.LocalPlayer);
                foreach (var helper in scene.HiddenCasters)
                    if (helper != null)
                        excluded.Add(helper);
                return scene.EntityManager.SnapshotActors().Where(actor => !excluded.Contains(actor)).ToArray();
            }
        }

        private List<SimOptionBase> _allOptions;

        internal sealed override IReadOnlyList<SimOptionBase> AllOptions
        {
            get
            {
                if (_allOptions != null)
                    return _allOptions;

                var options = new List<SimOptionBase>(Options);
                var role = options.FindIndex(option => option.PropertyName == nameof(PlayerSlot));
                // 只有讓使用者選職能的預設才有模擬隊員可以示範。
                if (role >= 0 && !options.Exists(option => option.PropertyName == nameof(DemoMode)))
                    options.Insert(role + 1, new CheckBoxOption(nameof(DemoMode), "示範（旁觀）", false,
                        "勾選後，上面所選職能的位子由一位替身照模擬隊員的走位跑完整段，替身的名字開頭是「示範」。" +
                        "你本人不在小隊裡，不會被點名，也不做失誤判定，不能使用技能，可以自由走動觀看。示範僅留除錯軌跡，不加入重播清單。" +
                        "小隊列表上仍顯示你自己（遊戲的列表必須包含本人）。"));
                MechanicOptions.Bind(this, options);
                return _allOptions = options;
            }
        }

        private void AnnounceDemo()
        {
            if (!IsSpectating || Scene.StandIn == null)
                return;

            // 本人只旁觀：技能一律退回，避免打到首領或小怪。
            Scene.EntityManager.PlayerActionsBlocked = true;
            // 繁中服分支（模擬重播）：重播時同樣旁觀，訊息不同。
            var message = IsReplay
                ? $"【重播】{Roles[Self]} 的位子由替身（名字開頭是「{Scene.StandInLabel}」）照紀錄站位與施放技能；你本人不受機制判定，也不能使用技能。"
                : $"【示範模式】{Roles[Self]} 的位子由替身（名字開頭是「{Scene.StandInLabel}」）示範走位；你本人不受機制判定，也不能使用技能。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
            ApplySpectatorStatuses();
            // 替身剛生成時還不一定能被選中，稍後再標。
            Scheduler.ScheduleAfter(1.5, () => ToggleStandInMark(marking: true), "標記示範替身");
        }

        // 狀態編號查自繁中服客戶端的 Status 表（2026-12-11）：
        // 626「無法發動技能」鎖技能、不鎖移動；616「無形」的旗標和忍者的隱遁完全相同（隱形類狀態共有的旗標）。
        // 原本半透明用的是 3708「正在觀戰」，使用者實測有變半透明、不能用技能，但之後回報整個操作卡死（不能轉視角、按鍵都沒反應，
        // 關掉防火牆也一樣，2026-12-11）。原因沒有查明；3708 比其他隱形類狀態多一個和 1268「過場劇情中」相同的旗標，所以先換掉。
        // 兩個狀態都是常駐，模擬結束時移除。
        private const ushort SpectatorNoActionStatus = 626;
        private const ushort SpectatorTransparentStatus = 616;

        private void ApplySpectatorStatuses()
        {
            _spectating = true;
            foreach (var status in new[] { SpectatorNoActionStatus, SpectatorTransparentStatus })
            {
                try
                {
                    Me.SetStatus(status, 0, 0, Me);
                }
                catch (Exception ex)
                {
                    _host.LogWarning($"示範模式：旁觀狀態 {status} 沒有附加成功：{ex.Message}");
                }
            }
        }

        // 替身頭上的標記（攻擊1）。繁中服要把目標放在另一個參數位置才設得上，見 GameMarkers.Mark。
        private const MarkerType DemoMarker = MarkerType.Attack1;
        private int _demoMarkWorld = -1;

        private void ToggleStandInMark(bool marking)
        {
            var standIn = Scene?.StandIn;
            if (standIn == null || !standIn.IsActive)
                return;

            try
            {
                if (marking)
                {
                    _demoMarkWorld = _host.WorldGeneration;
                    Scene.StandInMarkWorld = _demoMarkWorld;
                    Scene.Mark(DemoMarker, standIn);
                }
                else
                {
                    Scene.StandInMarkWorld = -1;
                    Scene.ClearMark(DemoMarker);
                }
            }
            catch (Exception ex)
            {
                _host.LogWarning($"示範替身的標記沒有成功：{ex.Message}");
            }

            if (marking)
                FocusStandIn(standIn);
        }

        /// <summary>
        /// 繁中服分支（使用者要求 2026-12-13）：機制清掉自己放的頭上標記後，把攻擊 1 放回替身頭上。
        /// 例如時間結晶的藍色點名用攻擊 1～4，會把替身的攻擊 1 移走。只在示範或重播、而且本場標過替身時才放；
        /// 串接的子段落也可以呼叫（標過與否記在共用的場景上）。焦點目標不受頭上標記影響，不重設。
        /// </summary>
        protected internal void RestoreStandInMark()
        {
            var standIn = Scene?.StandIn;
            if (standIn == null || !standIn.IsActive || Scene.StandInMarkWorld < 0 || Scene.StandInMarkWorld != _host.WorldGeneration)
                return;

            try
            {
                Scene.Mark(DemoMarker, standIn);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"示範替身的標記沒有放回：{ex.Message}");
            }
        }

        // ── 替身設為焦點目標（繁中服分支，使用者要求 2026-12-13）──
        // 只有頭上標記時看不到替身身上的狀態；使用者手動用 /focustarget 設成焦點目標後可以看到。
        // 做法：直接寫遊戲 TargetSystem 的焦點目標欄位（位移見 TargetSystem.FocusTarget）。模擬結束時若焦點還是替身就清掉。
        private IntPtr _focusedStandIn;

        private void FocusStandIn(SimActor standIn)
        {
            try
            {
                if (Simulant.Game.FFCS.Client.Game.Control.TargetSystem.InstancePtr == IntPtr.Zero)
                {
                    _host.LogWarning("示範替身沒有設成焦點目標：找不到遊戲的目標系統。");
                    return;
                }

                var targets = Simulant.Game.FFCS.Client.Game.Control.TargetSystem.Instance();
                targets.FocusTarget.Set(standIn.Address);
                _focusedStandIn = standIn.Address;
                _host.LogVerbose("示範替身已設為焦點目標。");
            }
            catch (Exception ex)
            {
                _host.LogWarning($"示範替身沒有設成焦點目標：{ex.Message}");
            }
        }

        private void ClearStandInFocus()
        {
            var focused = _focusedStandIn;
            _focusedStandIn = IntPtr.Zero;
            if (focused == IntPtr.Zero)
                return;

            try
            {
                if (Simulant.Game.FFCS.Client.Game.Control.TargetSystem.InstancePtr == IntPtr.Zero)
                    return;
                var targets = Simulant.Game.FFCS.Client.Game.Control.TargetSystem.Instance();
                // 使用者中途自己換了焦點目標就不動。
                if (targets.FocusTarget.Get() == focused)
                    targets.FocusTarget.Set(IntPtr.Zero);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"清除焦點目標失敗：{ex.Message}");
            }
        }

        private bool _spectating;

        private protected override void AfterStop()
        {
            if (_spectating)
            {
                _spectating = false;
                RemoveSpectatorStatuses();
            }

            // 繁中服分支：替身被回收前先清掉指向它的焦點目標。
            ClearStandInFocus();

            if (_demoMarkWorld < 0 || _demoMarkWorld != _host.WorldGeneration)
                return;

            _demoMarkWorld = -1;
            ToggleStandInMark(marking: false);
        }

        // 模擬結束時會話會清掉自己附加的狀態；這裡先明確移除一次，不依賴之後的清理順序。
        private void RemoveSpectatorStatuses()
        {
            foreach (var status in new[] { SpectatorNoActionStatus, SpectatorTransparentStatus })
            {
                try
                {
                    var me = Scene?.LocalPlayer;
                    if (me != null && me.IsActive)
                        me.RemoveStatus(status);
                }
                catch (Exception ex)
                {
                    _host.LogWarning($"示範模式：旁觀狀態 {status} 沒有移除成功：{ex.Message}");
                }
            }
        }

        /// <summary>
        /// 重播：八個位子只由重播驅動移動（繁中服分支新增）。一般模式的紀錄，練習者當時的技能由重播照紀錄施放，
        /// 所以替身不自動攻擊；示範模式的紀錄當時替身就會自動攻擊，照舊。
        /// </summary>
        private void TakeOverPartyForReplay()
        {
            foreach (var member in Scene.Party)
                if (member != null)
                    member.ReplayDriven = true;

            var standIn = Scene.StandIn;
            if (!IsDemo && standIn?.BehaviorOptions != null)
            {
                var options = standIn.BehaviorOptions.Copy();
                options.AttackTarget = false;
                standIn.BehaviorOptions = options;
            }
        }

        internal virtual bool IsSolo => false;
        /// <summary>本机在本轮小队中的下标；八人练习切换单练时，所选职能仍保存在 PlayerSlot。</summary>
        internal int Self => IsSolo ? 0 : (int)PlayerSlot - 1;

        /// <summary>
        /// 每一格隊員的職業（繁中服分支 2026-12-15 新增，首領傷害模式要照紀錄固定職業）。
        /// null 為照原本的方式依職能分配；自己那一格永遠是本機角色（或重播紀錄）的職業。
        /// </summary>
        protected virtual IReadOnlyList<AutoRole> PartyRoles => null;

        /// <summary>
        /// 每一格生成的隊員（含示範替身）的血量上限（繁中服分支 2026-12-15 新增，首領傷害模式照紀錄的血量）。null 為原本的 10000。
        /// </summary>
        protected virtual IReadOnlyList<uint> PartyMaxHp => null;

        /// <summary>
        /// 显示已有角色的 ContentDirectorBattleTalk 对白框，语音来源实体为指定的 speaker。
        /// ACT 日志: Director 0x21，子命令为 0x80000027。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal void ShowDialogue(uint textIndex, SimActor speaker)
            => ShowDialogue(textIndex, speaker.BNpcNameId, speaker.Id);

        /// <summary>
        /// 显示场外角色的 ContentDirectorBattleTalk 对白框，语音来源实体为空（E0000000）。
        /// ACT 日志: Director 0x21，子命令为 0x80000027。
        /// 客户端会自动生成聊天日志 ChatLog 00:0044。
        /// </summary>
        internal void ShowDialogue(uint textIndex, EntityDef speaker)
            => ShowDialogue(textIndex, speaker.BNpcNameId, SimCombatLog.NoTarget);

        private void ShowDialogue(uint textIndex, uint nameId, uint speakerId)
            // 繁中服分支：對白只有本機看得到，示範模式下也要送給本機角色，不是替身。
            => Me.ActorControlSelf(ActorControlCategory.DirectorUpdate,
                Scene.EntityManager.DirectorId, (uint)DirectorCommand.ShowDialogue, textIndex, 2, nameId, speakerId);

        /// <summary>开战时立即设置仇恨并播放开场演出，经过 StartDelay 秒后开始机制。</summary>
        protected void StartCombat(Action onCombat, Action startMechanic = null)
        {
            if (ManualStart)
                Scene.EntityManager.StartAfterCountdown = Begin;
            else
                Begin();

            void Begin()
            {
                var initLog = TriggernometryInitLog;
                if (initLog != null && StartDelay < 1)
                    throw new InvalidOperationException($"指定 {nameof(TriggernometryInitLog)} 的預設必須將 {nameof(StartDelay)} 設為至少 1 秒。");

                // 繁中服分支：示範模式下自己的位子是替身，進戰固定用本機角色（見 EnterCombat）。
                EnterCombat();
                Scene.EntityManager.PlayerAbility = OnPlayerAbility;
                // 繁中服分支：重播不寫 ACT 的戰鬥紀錄，也不初始化觸發器。
                if (initLog != null && !IsReplay && _host.Configuration.GenerateActLogs)
                    Scheduler.ScheduleAfter(0.5, () => TriggernometryInterop.QueueInitLog(initLog), "初始化 Triggernometry");
                onCombat();
                if (startMechanic != null)
                    Scheduler.ScheduleAfter(StartDelay, startMechanic, "開始階段機制");
            }
        }

        /// <summary>
        /// 繁中服分支：讓本機角色進入戰鬥並開始 ACT 的戰鬥紀錄；同一輪只做一次。
        /// 示範模式下自己的位子是替身，所以固定用本機角色。重播不開新的 ACT 戰鬥紀錄（使用者決定，2026-12-23）。
        /// </summary>
        internal override void EnterCombat()
        {
            var player = _host.EntityProvider.GetMyself();
            if (player == null || !player.IsAlive)
                throw new InvalidOperationException("無法取得目前玩家以進入模擬戰鬥。");
            Scene.EntityManager.EnterCombat(player, startEncounter: !IsReplay);
        }

        private protected override void WaitForPull() => Scene.EntityManager.CombatWaitsForPull = true;

        /// <summary>
        /// 繁中服分支：自有副本用，在開場流程與時間軸都排好之後呼叫。
        /// 有開場倒數時等開怪的節點才進戰（見 ScheduleOpeningCountdown），沒有倒數時立即進戰。
        /// </summary>
        protected void EnterCombatUnlessCountingDown()
        {
            if (!Scene.EntityManager.CombatWaitsForPull)
                EnterCombat();
        }

        /// <summary>按职能生成模拟队员，单练只借用本机角色。</summary>
        private void PrepareParty()
        {
            if (IsSolo)
                Scene.PrepareSoloParty();
            else
            {
                // 繁中服分支：示範與重播時自己的位子由替身站位；職業與血量照副本或紀錄指定。
                Scene.GeneratePartyMembers((int)PlayerSlot, checked((byte)Level), PartyRoles, IsSpectating, StandInNamePrefix,
                    Simulant.SimReplay.ReplayPlayback.Current?.Job, PartyMaxHp);
                AfterPartyReady();
            }
        }

        /// <summary>开场只放置假队员，保留本机角色的位置和面向。</summary>
        protected virtual bool KeepPlayerPosition => false;

        /// <summary>开场实体生成完毕后放置队员，默认朝北。单人模式跳过放置。</summary>
        protected void PositionParty(Func<int, SimPosition> destination, Vector2? faceTowards = null)
        {
            if (IsSolo)
                return;

            PlaceParty(destination, faceTowards);
        }

        /// <summary>
        /// 繁中服分支：自有副本用的非同步版本，可以在時間軸節點裡呼叫，隊員就緒後繼續開場。
        /// </summary>
        protected void PrepareParty(Action ready)
        {
            if (IsSolo)
            {
                Scene.PrepareSoloParty();
                ready();
                return;
            }

            Scene.GeneratePartyMembers((int)PlayerSlot, checked((byte)Level), () =>
            {
                AfterPartyReady();
                ready();
            }, PartyRoles, IsSpectating, StandInNamePrefix, Simulant.SimReplay.ReplayPlayback.Current?.Job, PartyMaxHp);
        }

        // 繁中服分支（模擬重播）：重播時替身名字開頭改成「重播」；null 為「示範」。
        private string StandInNamePrefix => IsReplay ? Simulant.SimReplay.ReplayPlayback.StandInPrefix : null;

        private void AfterPartyReady()
        {
            if (IsReplay)
                TakeOverPartyForReplay();
            AnnounceDemo();
        }

        /// <summary>繁中服分支：小隊就緒後擺到開場位置，預設朝北。</summary>
        protected void PlaceParty(Func<int, SimPosition> destination, Vector2? faceTowards = null)
        {
            if (IsSolo)
                return;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (KeepPlayerPosition && slot == Self)
                    continue;

                var actor = Scene.Party[slot];
                // 繁中服分支（模擬重播）：開場擺位只在單獨執行時發生，改用開場亂數。
                actor.Pos = destination(slot).Sample(OpeningRandom ?? Random);
                actor.Heading = faceTowards.HasValue ? (float)actor.Pos.HeadingTo(faceTowards.Value) : πf;
            }
        }

        /// <summary>
        /// 按本轮相对时间指定到达时限或（最早，最晚）区间，每名假队员独立安排到位并保持至 hold。
        /// straight 只限制路线，不要求立即出发。
        /// </summary>
        internal void Move(int slot, SimPosition position, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
        {
            if (!IsSolo && IsSimulated(slot) && CanDirect(slot))
            {
                var origin = TimelineOrigin;
                Scene.Party[slot].MoveForMechanic(position, arrive.FromOrigin(origin), origin + hold, urgent, northHeading, gapClose, straight);
            }
        }

        internal void MoveAll(SimPosition destination, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
            => MoveAll(_ => destination, arrive, hold, urgent, gapClose, northHeading, straight);

        internal void MoveAll(IReadOnlyList<SimPosition> destinations, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
            => MoveAll(slot => destinations[slot], arrive, hold, urgent, gapClose, northHeading, straight);

        internal void MoveAll(Func<int, SimPosition> destination, ArrivalWindow arrive, double hold, bool urgent = false,
            bool gapClose = false, double northHeading = π, bool straight = false)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose, northHeading, straight);
        }

        /// <summary>判定全员躲避。指定施法者时将它移到范围起点，否则轮换假人。</summary>
        internal AreaCheck Avoid(string name, ActionDef action, Vector2 center, float heading = 0,
            SimActor caster = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
        {
            var check = AvoidArea(name, action, center, heading, severity);
            if (caster == null)
                return check.FromDummy(Scene);
            check.Visual = result =>
            {
                caster.ActorSetPos(new Vector3(center, 0), heading);
                caster.Execute(action, heading: heading, result: result);
            };
            return check;
        }

        /// <summary>判定全员躲避地面技能，保留指定施法者的位置。</summary>
        internal AreaCheck AvoidGround(string name, ActionDef action, Vector2 center, float heading = 0,
            SimActor caster = null, MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
        {
            var check = AvoidArea(name, action, center, heading, severity);
            check.Visual = result => (caster ?? Scene.NextDummy(center, heading))
                .ExecuteAt(action, new Vector3(center, 0), heading, result: result);
            return check;
        }

        /// <summary>创建全员躲避判定，施法点和判定中心不同时另行指定演出。</summary>
        internal AreaCheck AvoidArea(string name, ActionDef action, Vector2 center, float heading, MechanicFailureSeverity severity)
            => new AreaCheck(name, action, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Failed = result => Report(result.DescribeFailure(name, Array.Empty<int>())
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        protected int Mistakes => _state.Mistakes;
        protected int MarkedCount => _state.MarkedWrong.Count;
        protected virtual bool Passed => Mistakes == 0;

        /// <summary>繁中服分支：結束後讓演出再播幾秒，才結束錄影並停住場面。</summary>
        internal const double CompletedHoldSeconds = 3;

        /// <summary>标记本轮完成并提示本人结果，后续演出再播几秒后结束录影，场地保留到停止。</summary>
        protected void Complete()
        {
            // 严重失败后仍会执行两秒内的判定，期间到达结束节点也不能提示成功。
            if (Scheduler.HasFailed)
                return;

            _state.IsComplete = true;
            Scene.EntityManager.EndCombat();
            Scheduler.ScheduleRoundEnd();
            if (Passed)
                MarkCorrect(Scene.Party[Self]);
            _host.LogSim($"本輪機制已結束，記錄 {Mistakes} 項失誤，已標記 {MarkedCount} 名隊員。{CompletedHoldSeconds:0} 秒後結束錄影。");
            // 繁中服分支：使用者決定（2026-12-31）演完只結束錄影，不清場（見 SimSession.RetainCompletedScene）；
            // 錄影以「完成」結束，連續練習也會接著開始。重播時由重播自己的終點收尾。
            Scheduler.ScheduleAfter(CompletedHoldSeconds, NotifyExerciseCompleted, "本輪完成，結束錄影");
        }

        /// <summary>每次失误都计数，只有机制明确归责的角色才画叉。</summary>
        protected string RecordMistake(MechanicError error)
        {
            _state.Mistakes++;
            foreach (var slot in error.Offenders)
                MarkWrong(Scene.Party[slot]);
            return FormatFailure(error);
        }

        private string RoleName(int slot) => Roles[IsSolo ? (int)PlayerSlot - 1 : slot];

        protected virtual string FormatFailure(MechanicError error) => error.Format(Self, RoleName);

        protected string TimedFailure(string name, MechanicError error)
            => FormattableString.Invariant($"[{name}] {Elapsed:0.000} 秒：") + error.Format(Self, RoleName);

        /// <summary>中断机制，由会话统一发送完整报告，避免先后发出两次提示。</summary>
        internal void Fail(MechanicError error)
            => throw new SimMechanicFailedException(RecordMistake(error));

        /// <summary>聊天不可用时保留日志，由判定的失败等级决定是否继续。</summary>
        internal void Report(MechanicError error, CheckResult result = null)
        {
            var message = RecordMistake(error);
            _host.LogWarning(message);
            try
            {
                GameChat.SendEcho(message, playSound: true);
                if (result != null)
                    result.FailureReported = true;
            }
            catch (Exception ex)
            {
                _host.LogWarning($"[{Name}] 默語提示傳送失敗：" + ex.Message);
            }
        }

        /// <summary>显示机制点名头标，第二个参数为被点名者的实体编号。</summary>
        internal void Icon(int slot, uint icon)
        {
            var actor = Scene.Party[slot];
            actor.ActorControl(ActorControlCategory.TargetIcon, icon, actor.Id);
        }

        /// <summary>在指定实体头顶显示对号。</summary>
        protected void MarkCorrect(SimActor actor)
        {
            if (actor?.IsActive == true)
                ShowMarker(actor, "m0489trg_a0c");
        }

        protected void MarkCorrect(uint entityId) => MarkCorrect(Scene.EntityManager.FindActor(entityId));

        /// <summary>在指定实体头顶显示错号，同一轮练习中每个实体只标记一次。</summary>
        protected void MarkWrong(SimActor actor)
        {
            if (actor?.IsActive == true && _state.MarkedWrong.Add(actor.Entity.Identity))
                ShowMarker(actor, "m0489trg_b0c");
        }

        protected void MarkWrong(uint entityId) => MarkWrong(Scene.EntityManager.FindActor(entityId));

        protected bool WasMarkedWrong(SimActor actor) => _state.MarkedWrong.Contains(actor.Entity.Identity);

        private void ShowMarker(SimActor actor, string marker)
        {
            try
            {
                VfxManager.ShowLockOn(actor.Address, marker);
            }
            catch (Exception ex)
            {
                _host.LogWarning($"[{Name}] 結果提示特效顯示失敗：" + ex.Message);
            }
        }

        /// <summary>繁中服分支：把一次判定接入子時間軸（自有副本用）。</summary>
        protected SimTimeline Mechanic(SimCheck check)
        {
            if (check == null)
                throw new ArgumentNullException(nameof(check));

            return new SimTimeline().At(0, () => Scene.Run(check), check.Name);
        }

        /// <summary>有专用场景的副本在每轮开始时创建自己的实例。</summary>
        protected abstract TScene CreateScene(SimEntityManager entities);

        internal sealed override void Prepare(SimEntityManager entities)
        {
            _host.LogSim($"正在開始模擬：{_preset.Name}（{_preset.Phase.Name}）");
            _host.EnvironmentService.LogBgmState("開始模擬");
            Scene = CreateScene(entities);
            // 繁中服分支（模擬重播）：重播時選項照紀錄，不讀、也不改動介面上的選項。
            if (IsReplay)
                LoadReplayOptions(Simulant.SimReplay.ReplayPlayback.Current);
            else
                LoadOptionsFrom(_preset.AllOptions);
        }

        /// <summary>
        /// 重播時的選項（繁中服分支新增）：先用紀錄開頭這個段落套用的原始值（O 行，隨機選項用同一條開場亂數抽，結果相同）；
        /// 從段落開始時再用該段落結尾時的實際值（OV 行）覆蓋，串接時父預設改掉的值也會相同；最後職能與示範模式用紀錄的開頭。
        /// 選項物件是這一輪自己的（CreateRun 建立的新實例），不影響介面與存下的選項。
        /// </summary>
        private void LoadReplayOptions(Simulant.SimReplay.ReplayPlayback replay)
        {
            var hasRaw = replay.TryGetSavedOptions(SegmentKey, Segment?.Occurrence ?? 0, out _);
            // 繁中服分支（重播跳轉）：只有用單獨的段落預設時才照段落結尾的值；最上層接續時照從頭的方式載入。
            var fromSegment = replay.IsStandaloneStart;
            if (hasRaw || !fromSegment)
                LoadSavedOptions();
            else
                // P5 的各輪在紀錄裡只有結尾的值（不是單獨載入的預設）：先用選項的預設值，下面再整個覆蓋。
                LoadOptionsFrom(AllOptions);

            if (fromSegment)
            {
                ApplyRecordedOptionValues(replay);
                ApplyRootGovernedOptions(replay);
            }

            PlayerSlot = (Role8)(replay.Self + 1);
            DemoMode = replay.Demo;
            _host.LogSim($"重播：職能 {PlayerSlot}、{(DemoMode ? "示範" : "一般")}模式（紀錄當時）。");
        }

        internal sealed override void Start(Action onPartyReady = null)
        {
            // 触发器收到 104 时会逐个查找队员实体，自动开怪须在队员就绪后、生成木人和首领前确认进战。
            // 繁中服分支：自有副本在自己的時間軸裡生成小隊與進戰。
            if (!PreparesOwnParty)
            {
                PrepareParty();
                onPartyReady?.Invoke();
            }

            if (HelperCount > 0)
                Scene.SpawnHelpers(HelperCount);
            if (ManualStart)
                Scene.EntityManager.DeferEnemyCombat();
            OnStart();
            _host.LogSim("模擬已開始。");
        }
    }

    /// <summary>繁中服分支：原作者改成只看選項清單後已移除；自有副本仍用它標記屬性，漏列選項時立刻報錯，重播檔也用它找出要記錄的值。</summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class SimOptionAttribute : Attribute
    {
        public bool IsOptional { get; set; }
    }

    /// <summary>
    /// 標記只供舊重播檔還原用的屬性（繁中服分支，模擬重播）：選項改名或改型別後，舊紀錄裡的值還能設到新的選項上。
    /// 屬性只有 setter、沒有 <see cref="SimOptionAttribute"/>，所以不會出現在介面，也不會被新的紀錄記下。
    /// 重播載入時，紀錄裡不是任何選項名稱、但本預設有同名的標記屬性的值，會設給它（見 SimPresetBase.LoadSavedOptions）。
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    internal sealed class ReplayLegacyOptionAttribute : Attribute
    {
    }
}
