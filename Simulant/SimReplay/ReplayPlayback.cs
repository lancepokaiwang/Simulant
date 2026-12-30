using Simulant.Core;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace Simulant.SimReplay
{
    /// <summary>重播中和紀錄不同的一項（繁中服分支新增）。</summary>
    internal sealed class ReplayDiff
    {
        /// <summary>紀錄的時鐘上的時間。</summary>
        internal double T;
        internal string Text;
    }

    /// <summary>判定結果的簡寫，記錄與重播共用。</summary>
    internal static class ReplayOutcome
    {
        internal static string Of(CheckResult result)
            => result.Skipped ? "skip"
                : result.Success ? "ok"
                : result.FailureSeverity == MechanicFailureSeverity.Fatal ? "fatal" : "warn";

        internal static int[] Slots(CheckResult result)
            => (result.Participants ?? Array.Empty<PartyMemberSnapshot>()).Select(member => member.Slot).ToArray();
    }

    /// <summary>重播怎麼開始（繁中服分支，重播跳轉）。</summary>
    internal enum ReplayLaunchMode
    {
        /// <summary>從頭，用最上層預設。</summary>
        FromStart,
        /// <summary>從段落開始，用段落自己的單獨預設，播到段落結尾就停（還沒支援接續的最上層預設用）。</summary>
        Standalone,
        /// <summary>從段落開始，用最上層預設接著跑到紀錄結尾。</summary>
        RootSeek
    }

    /// <summary>
    /// 一場重播（繁中服分支新增）。和 <see cref="ReplayCapture"/> 同樣的模式：各處掛勾只要一行
    /// <c>ReplayPlayback.Current?.X(...)</c>。同一時間只有一場模擬，所以同一時間最多一場重播。
    /// 重播時練習者那一格由替身站位，機制邏輯照紀錄的模式；八個位子只由重播驅動移動，敵人血量照紀錄。
    /// </summary>
    internal sealed class ReplayPlayback
    {
        internal const string StandInPrefix = "重播";

        private static ReplayPlayback _current;

        internal static ReplayPlayback Current => Volatile.Read(ref _current);

        internal static void Attach(ReplayPlayback playback)
        {
            Volatile.Write(ref _current, playback);
            // 重播跳轉：最上層接續時，被略過的段落的節點不執行（見 SegmentGate）。
            SegmentGate.IsSkipped = playback?.Mode == ReplayLaunchMode.RootSeek ? playback.IsSkipped : (Func<SegmentStreams, bool>)null;
        }

        /// <summary>只有目前掛著的是同一場重播時才清掉。</summary>
        internal static void Detach(ReplayPlayback playback)
        {
            if (Interlocked.CompareExchange(ref _current, null, playback) == playback)
                SegmentGate.IsSkipped = null;
        }

        private readonly PluginHost _host;
        private readonly object _gate = new object();
        private readonly List<ReplayDiff> _diffs = new List<ReplayDiff>();
        private readonly Dictionary<(string, int), Dictionary<string, string>> _options = new Dictionary<(string, int), Dictionary<string, string>>();
        private readonly Dictionary<(string, int, string), string> _settings = new Dictionary<(string, int, string), string>();
        private readonly Dictionary<(string, int), List<KeyValuePair<string, string>>> _optionValues =
            new Dictionary<(string, int), List<KeyValuePair<string, string>>>();
        private Func<double> _clock = () => 0;
        private volatile bool _paused;
        private int _startAligned;
        private int _finished;
        // 判定可能剛好在結束的那一刻還沒做完；比結束早這麼久的才算「沒有出現」。
        private const double UnmatchedMargin = 1;
        // 失敗時間和紀錄相差這麼多以內，算是同一次失敗。
        private const double SameFailureWindow = 2;

        /// <param name="plan">從哪裡開始、到哪裡自動暫停；null 表示從頭、不暫停。</param>
        /// <param name="mode">plan.Start 為 null 時一律當成從頭。</param>
        internal ReplayPlayback(PluginHost host, SimReplayRecord record, string fileName, ReplayStartPlan plan, ReplayLaunchMode mode, ReplayTrack track = null)
        {
            _host = host;
            Record = record ?? throw new ArgumentNullException(nameof(record));
            FileName = fileName;
            var start = plan?.Start;
            StartSegment = start;
            Mode = start == null ? ReplayLaunchMode.FromStart : mode;
            PauseAt = plan?.PauseAt;
            Target = plan?.Target ?? 0;
            TargetLabel = plan?.TargetLabel;
            var segments = ReplaySegments.Build(record, _ => false);
            if (Mode == ReplayLaunchMode.RootSeek)
            {
                _skipped = ReplaySeek.Skipped(segments, start);
                _ancestors = ReplaySeek.Ancestors(segments, start);
            }

            Self = HeaderInt("self", 0);
            Demo = Header("demo") == "1";
            Seed = HeaderInt("seed", 0);
            PartySize = HeaderInt("partySize", 8);
            Latency = HeaderDouble("latency", 0);
            var death = Header("deathOnFailure");
            DeathOnFailure = death == null ? (bool?)null : death != "0";
            if (uint.TryParse(Header("job"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var job) && job <= byte.MaxValue)
                Job = (Job)job;

            foreach (var option in record.Options)
            {
                var key = (option.SegmentKey, option.Occurrence);
                if (!_options.TryGetValue(key, out var values))
                    _options[key] = values = new Dictionary<string, string>(StringComparer.Ordinal);
                values[option.Property] = option.Raw;
            }

            foreach (var value in record.OptionValues)
            {
                var key = (value.SegmentKey, value.Occurrence);
                if (!_optionValues.TryGetValue(key, out var values))
                    _optionValues[key] = values = new List<KeyValuePair<string, string>>();
                values.Add(new KeyValuePair<string, string>(value.Property, value.Value));
            }

            foreach (var setting in record.Settings)
                _settings[(setting.SegmentKey, setting.Occurrence, setting.Name)] = setting.Value;

            Track = track ?? new ReplayTrack(record.Party, record.EnemyFrames);
            Enemies = new ReplayEnemyMap(record.Enemies);
            // 繁中服分支（重播跳轉）：起點段落在紀錄裡被重設過零點時（極 永恆黑暗殲滅戰小怪打完後），重播不會再重設，對最後一次的錨點。
            UsesLastAnchors = ReplaySegments.UsesLastAnchors(record, start);
            TimeMap = new ReplayTimeMap(record.Anchors, lastAnchorsOnly: UsesLastAnchors);
            Judgements = new ReplayJudgements(record.Judgements, start?.RecordedOrigin ?? double.NegativeInfinity, PartySize,
                Mode == ReplayLaunchMode.RootSeek ? ReplaySeek.ExcludedJudgements(record, segments, start) : null);
            Events = ReplayEvents.Practitioner(record, Self, Demo);
            // 單獨的段落預設要拿到紀錄裡第 N 次的段落亂數；最上層接續時段落亂數照從頭的順序發。
            if (Mode == ReplayLaunchMode.Standalone)
                FirstOccurrence = new Dictionary<string, int> { [start.Key] = start.Occurrence };
        }

        private readonly ISet<(string Key, int Occurrence)> _skipped = new HashSet<(string, int)>();
        private readonly ISet<(string Key, int Occurrence)> _ancestors = new HashSet<(string, int)>();

        /// <summary>重播怎麼開始。</summary>
        internal ReplayLaunchMode Mode { get; }
        /// <summary>播到這個紀錄時間自動暫停；null 表示不暫停。</summary>
        internal double? PauseAt { get; }
        /// <summary>使用者選的點（紀錄時間）。</summary>
        internal double Target { get; }
        /// <summary>浮動視窗「前往 …」用的名稱；可為 null。</summary>
        internal string TargetLabel { get; }
        /// <summary>從段落開始、用段落自己的單獨預設（舊做法）。</summary>
        internal bool IsStandaloneStart => Mode == ReplayLaunchMode.Standalone;

        /// <summary>最上層接續時，這個段落是否整個不執行（零點在起點之前、不是起點的祖先）。</summary>
        internal bool IsSkipped(SegmentStreams segment)
            => segment != null && _skipped.Contains((segment.Key, segment.Occurrence));

        /// <summary>最上層接續時，這個段落是不是起點的祖先（包含最上層）。</summary>
        internal bool IsAncestorOfStart(string key, int occurrence) => _ancestors.Contains((key, occurrence));

        /// <summary>
        /// 紀錄裡這個段落的零點（紀錄時間）：第一次設定的；起點段落被重設過零點時用最後一次的（和時間對齊一致）。沒有錨點時為 null。
        /// </summary>
        internal double? RecordedOrigin(string key, int occurrence)
            => ReplaySegments.AnchorOrigin(Record, key, occurrence, UsesLastAnchors);

        /// <summary>時間對齊與上層零點用紀錄裡最後一次的錨點（見 <see cref="ReplaySegments.UsesLastAnchors"/>）。</summary>
        internal bool UsesLastAnchors { get; }

        internal SimReplayRecord Record { get; }
        internal string FileName { get; }
        /// <summary>從這個段落開始；從頭時為 null。</summary>
        internal ReplaySegment StartSegment { get; }
        internal int Self { get; }
        internal bool Demo { get; }
        internal int Seed { get; }
        internal int PartySize { get; }
        /// <summary>當時的判定延遲（秒）。一般模式的紀錄，練習者那一格的軌跡要延後這麼久播放。</summary>
        internal double Latency { get; }
        /// <summary>當時的「失誤致死」；舊的紀錄沒有時為 null（用目前的設定）。</summary>
        internal bool? DeathOnFailure { get; }
        /// <summary>當時練習者的職業；舊的紀錄沒有時為 null（用本機角色目前的職業）。</summary>
        internal Job? Job { get; }
        /// <summary>從段落開始時，段落亂數從紀錄的第幾次開始。</summary>
        internal IReadOnlyDictionary<string, int> FirstOccurrence { get; }

        internal ReplayTrack Track { get; }
        internal ReplayEnemyMap Enemies { get; }
        internal ReplayTimeMap TimeMap { get; }
        internal ReplayJudgements Judgements { get; }
        internal Func<IReadOnlyList<SimActor>> PartyForJudgement { get; set; }

        // 在決定引導者、跳躍位置和範圍中心之前還原快照。延遲結算的舊檔要回推鎖定時間。
        internal static PartySnapshot CaptureLock(string name, IReadOnlyList<SimActor> candidates, double lockLead = 0)
        {
            var snapshot = PartySnapshot.Capture(candidates);
            return Current?.JudgementInput(name, SegmentScope.Current, snapshot, lockLead) ?? snapshot;
        }

        internal PartySnapshot JudgementInput(string name, SegmentStreams segment, PartySnapshot snapshot, double? lockLead = null)
        {
            var lead = lockLead ?? 0;
            var input = Judgements.TakeInput(name, RecordedNow + lead, segment?.Key, segment?.Occurrence ?? -1,
                consume: !lockLead.HasValue);
            var party = PartyForJudgement?.Invoke();
            if (input == null || party == null)
                return snapshot;
            // 只還原座標，候選人、機制範圍和結果仍由模擬器判定。
            return new PartySnapshot(snapshot.Members.Select(member =>
            {
                var slot = PartySnapshot.PartySlot(party, member.Actor);
                var position = ReplayJudgements.Position(input, slot, Track, Self, Demo, Latency, member.Position, lead);
                return new PartyMemberSnapshot(member.Actor, position, member.Slot);
            }));
        }
        internal IReadOnlyList<ReplayEvent> Events { get; }

        /// <summary>重播是否暫停中（暫停時驅動不動、時鐘不走）。</summary>
        internal bool Paused
        {
            get => _paused;
            set => _paused = value;
        }

        /// <summary>目前排程器的秒數；由會話開始時設定。</summary>
        internal double Now => _clock();

        /// <summary>目前對應到紀錄裡的時間。</summary>
        internal double RecordedNow => TimeMap.ToRecorded(Now);

        internal IReadOnlyList<ReplayDiff> Diffs
        {
            get
            {
                lock (_gate)
                    return _diffs.ToArray();
            }
        }

        internal void BindClock(Func<double> clock) => _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        internal string Header(string key) => Record.Header.TryGetValue(key, out var value) ? value : null;

        private int HeaderInt(string key, int fallback)
            => int.TryParse(Header(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

        private double HeaderDouble(string key, double fallback)
            => double.TryParse(Header(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;

        /// <summary>
        /// 當時的隊員行為設定（攻擊、走動半徑、繞路角度、延遲到位）；紀錄沒有的項目用目前的設定。
        /// 「延遲到位」會影響機制的抽籤（例如光塵之劍穿地火的時間差），一定要和當時相同。
        /// </summary>
        internal SimActorBehaviorOptions Behavior(SimActorBehaviorOptions current)
        {
            var options = current.Copy();
            var text = Header("behavior");
            // 繁中服分支（2026-12-23）：要在空標頭返回之前設定，沒有標頭的舊紀錄也沿用舊規則。
            options.UptimePositioning = SimActorBehaviorOptions.ParseUptime(text);
            options.LightTetherRange = SimActorBehaviorOptions.ParseLightTether(text);
            options.MornAfahHpCheck = SimActorBehaviorOptions.ParseMornAfahHpCheck(text);
            options.RandomExaflareLight = SimActorBehaviorOptions.ParseRandomExaflareLight(text);
            if (string.IsNullOrEmpty(text))
                return options;

            foreach (var part in text.Split(';'))
            {
                var pair = part.Split(new[] { '=' }, 2);
                if (pair.Length != 2)
                    continue;

                switch (pair[0])
                {
                    case "attack" when bool.TryParse(pair[1], out var attack):
                        options.AttackTarget = attack;
                        break;
                    case "idleRadius" when double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var radius):
                        options.IdleRadius = Math.Max(0, Math.Min(3, radius));
                        break;
                    case "routeAngle" when double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var angle):
                        options.RouteAngleDegrees = Math.Max(0, Math.Min(90, angle));
                        break;
                    case "delayArrival" when bool.TryParse(pair[1], out var delay):
                        options.DelayArrival = delay;
                        break;
                }
            }

            return options;
        }

        /// <summary>段落當時讀到的全域設定或其他預設存下的值（見 SimPresetBase.ReplayableSetting）。</summary>
        internal bool TryGetSetting(string segmentKey, int occurrence, string name, out string value)
            => _settings.TryGetValue((segmentKey, occurrence, name), out value);

        /// <summary>段落當時套用的選項原始值（O 行），依屬性名稱；串接子段落讀「存下的選項」時改讀這裡。</summary>
        internal bool TryGetSavedOptions(string segmentKey, int occurrence, out IReadOnlyDictionary<string, string> values)
        {
            var found = _options.TryGetValue((segmentKey, occurrence), out var dictionary);
            values = dictionary;
            return found;
        }

        /// <summary>段落結尾時每個選項屬性的實際值（OV 行），依紀錄順序；從段落開始時逐一以屬性名稱設定。</summary>
        internal bool TryGetOptionValues(string segmentKey, int occurrence, out IReadOnlyList<KeyValuePair<string, string>> values)
        {
            var found = _optionValues.TryGetValue((segmentKey, occurrence), out var list);
            values = list;
            return found;
        }

        /// <summary>從段落開始時，該段落的零點已經對上紀錄（之前驅動不動）；從頭重播時一律為 true。</summary>
        internal bool StartAligned => StartSegment == null || Volatile.Read(ref _startAligned) != 0;

        /// <summary>從段落開始、該段落的零點對上紀錄的那一刻呼叫（在排程執行緒上），用來還原當時的狀態。</summary>
        internal Action StartReached { get; set; }

        private double? _completedAt;

        /// <summary>從段落開始時，單獨的預設自己演完的時間（紀錄的時鐘）；還沒演完或從頭重播時為 null。</summary>
        internal double? CompletedAt
        {
            get
            {
                lock (_gate)
                    return _completedAt;
            }
        }

        /// <summary>
        /// 單獨的預設演完（NotifyExerciseCompleted，最終審查 I-2）：從段落開始時記下時間，驅動在這之後不久結束重播，
        /// 結束時也不拿之後（屬於父預設）的判定與失敗比對。只記第一次。
        /// </summary>
        internal void OnExerciseCompleted()
        {
            if (Mode != ReplayLaunchMode.Standalone || !StartAligned)
                return;

            var now = RecordedNow;
            lock (_gate)
            {
                if (_completedAt.HasValue)
                    return;
                _completedAt = now;
            }

            _host?.LogSim(string.Format(CultureInfo.InvariantCulture, "重播：段落「{0}」在紀錄第 {1:0.0} 秒演完，稍後結束重播。",
                StartSegment.Key, now));
        }

        /// <summary>重播中某段落設定了零點：對齊紀錄的時間；是起點段落的第一次時還原當時的狀態。</summary>
        internal void OnAnchor(string segmentKey, int occurrence, double liveOrigin)
        {
            if (!TimeMap.OnLiveAnchor(segmentKey, occurrence, liveOrigin))
                return;

            var start = StartSegment;
            if (start == null || segmentKey != start.Key || occurrence != start.Occurrence ||
                Interlocked.Exchange(ref _startAligned, 1) != 0)
                return;

            try
            {
                StartReached?.Invoke();
            }
            catch (Exception error)
            {
                _host?.LogWarning("重播：還原段落開始時的狀態失敗：" + error.Message);
            }
        }

        /// <summary>重播中做了一次判定：和紀錄比對，不同時列為差異。</summary>
        /// <param name="segment">判定所屬的段落；最上層為 null。</param>
        internal void OnJudgement(string name, CheckResult result, SegmentStreams segment)
        {
            if (result == null)
                return;

            var recordedTime = RecordedNow;
            var difference = Judgements.Observe(recordedTime, name, ReplayOutcome.Of(result), ReplayOutcome.Slots(result));
            if (difference != null)
                AddDiff(recordedTime, difference);
        }

        /// <summary>這個角色的血量由重播照紀錄設定（已經配對到紀錄的敵人）；其他地方不要再寫它的血量。</summary>
        internal bool ControlsHp(SimActor actor)
        {
            try
            {
                return actor != null && actor.IsActive && actor.BNpcBaseId != 0 && Enemies.TryReference(actor.Entity.Id, out _);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>繁中服分支新增：紀錄裡這個敵人現在的位置與面向。</summary>
        internal bool RecordedPosition(SimActor actor, out System.Numerics.Vector2 position, out double heading)
        {
            position = default;
            heading = 0;
            if (actor == null || !actor.IsActive || !Enemies.TryReference(actor.Entity.Id, out var reference) || !Track.TryEnemy(reference, RecordedNow, out var point))
                return false;
            position = new System.Numerics.Vector2(point.Position.X, point.Position.Y);
            heading = point.Heading;
            return true;
        }

        /// <summary>這個敵人在紀錄裡目前的血量比例（0～1）；沒有配對或紀錄沒有時傳回 false。</summary>
        internal bool RecordedHpFraction(SimActor actor, out double fraction)
        {
            fraction = 0;
            try
            {
                if (actor == null || !actor.IsActive || !Enemies.TryReference(actor.Entity.Id, out var reference))
                    return false;
                if (!Track.TryEnemy(reference, RecordedNow, out var point) || point.MaxHp == 0)
                    return false;

                fraction = Math.Max(0, Math.Min(1, (double)point.Hp / point.MaxHp));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>記下一項差異：寫日誌、在遊戲聊天欄提示一次，並留給浮動視窗標記。</summary>
        internal void AddDiff(double recordedTime, string text)
        {
            lock (_gate)
                _diffs.Add(new ReplayDiff { T = recordedTime, Text = text });

            var message = "[重播差異] " + text;
            _host?.LogWarning(message);
            try
            {
                GameChat.SendEcho(message, playSound: false);
            }
            catch (Exception)
            { /* 聊天欄送不出去不影響重播。 */
            }
        }

        /// <summary>
        /// 重播結束（只有第一次有效）：補上紀錄有、重播沒出現的判定與全滅時間的差異，寫一則總結。
        /// </summary>
        /// <param name="result">completed、failed、error 或 stopped。</param>
        internal void Finish(string result, string reason)
        {
            if (Interlocked.Exchange(ref _finished, 1) != 0)
                return;

            var now = RecordedNow;
            // 段落結尾，以及單獨的預設演完的時間（之後是父預設的內容，重播不會出現）。
            var completedAt = CompletedAt;
            var toRecordEnd = Mode != ReplayLaunchMode.Standalone;
            var end = ReplaySegments.ComparisonEnd(double.PositiveInfinity, StartSegment, completedAt, toRecordEnd);
            var compareUntil = ReplaySegments.ComparisonEnd(now, StartSegment, completedAt, toRecordEnd);
            foreach (var missing in Judgements.Unmatched(Math.Min(compareUntil, now - UnmatchedMargin)))
                AddDiff(compareUntil, missing);

            var recorded = Record.End;
            var recordedFailure = recorded != null && recorded.Result == "failed" && recorded.T <= end ? recorded : null;
            if (result == "failed")
            {
                if (recordedFailure == null || Math.Abs(recordedFailure.T - now) > SameFailureWindow)
                    AddDiff(now, string.Format(CultureInfo.InvariantCulture, "重播在紀錄第 {0:0} 秒失敗（{1}），當時{2}",
                        now, FirstLine(reason), recordedFailure == null ? "沒有在這裡失敗"
                            : string.Format(CultureInfo.InvariantCulture, "在第 {0:0} 秒失敗", recordedFailure.T)));
            }
            else if (recordedFailure != null && now >= recordedFailure.T + SameFailureWindow)
                AddDiff(recordedFailure.T, string.Format(CultureInfo.InvariantCulture, "紀錄在第 {0:0} 秒失敗（{1}），重播沒有",
                    recordedFailure.T, FirstLine(recordedFailure.Reason)));

            var count = Diffs.Count;
            var extra = Judgements.ExtraCount;
            var summary = "【重播結束】" + (count == 0 ? "和紀錄相同，沒有差異。" : $"共 {count} 項差異，請看日誌裡的「[重播差異]」。") +
                (extra > 0 ? $"另有 {extra} 次判定是紀錄裡沒有的（可能是插件版本不同）。" : string.Empty);
            _host?.LogSim(summary);
            try
            {
                GameChat.SendEcho(summary, playSound: false);
            }
            catch (Exception)
            { /* 聊天欄送不出去不影響重播。 */
            }
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "沒有原因";
            var end = text.IndexOfAny(new[] { '\r', '\n' });
            return end < 0 ? text : text.Substring(0, end);
        }

        /// <summary>開始重播時的日誌：檔名、原本的時間、種子、起點與插件版本比對。</summary>
        internal string DescribeStart(string currentPlugin)
        {
            var origin = StartSegment == null
                ? "從頭"
                : string.Format(CultureInfo.InvariantCulture, "從 {0}（第 {1} 次，紀錄第 {2:0} 秒）",
                    StartSegment.Key, StartSegment.Occurrence + 1, StartSegment.RecordedOrigin);
            if (StartSegment != null)
                origin += Mode == ReplayLaunchMode.Standalone ? "，播到這一段結束" : "，播到紀錄結尾";
            if (PauseAt.HasValue)
                origin += string.Format(CultureInfo.InvariantCulture, "，紀錄第 {0:0.0} 秒自動暫停", PauseAt.Value);
            var plugin = Header("plugin");
            var version = string.Equals(plugin, currentPlugin, StringComparison.Ordinal)
                ? "插件版本相同"
                : "插件版本不同（紀錄 " + (plugin ?? "不明") + "，目前 " + currentPlugin + "），結果可能和當時不同";
            return string.Format(CultureInfo.InvariantCulture, "重播：{0}（原本 {1}，種子 {2}，起點 {3}；{4}；{5}模式）",
                FileName, Header("started") ?? "不明", Seed, origin, version, Demo ? "示範" : "一般");
        }
    }
}
