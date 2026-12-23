using Simulant.Core;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 模擬重播的介面流程（繁中服分支新增）：重播清單 → 開始前檢查 → 從頭或某個段落開始 → 浮動視窗。
    public partial class PresetControl
    {
        /// <summary>選好的重播檔：整個讀進來的紀錄、最上層的預設型別與浮動視窗要用的資訊。</summary>
        private sealed class ReplayLaunch
        {
            internal string Path;
            internal string FileName;
            internal SimReplayRecord Record;
            internal Type RootType;
            internal double Rate = 1;
            internal ReplayControlModel Model;
        }

        /// <summary>目前（或最近一場）重播的會話；浮動視窗在自己的執行緒上讀。</summary>
        private sealed class ReplayRun
        {
            internal SimSession Session;
            internal ReplayPlayback Playback;
            internal ReplayStartPlan Plan;
        }

        private bool _readingReplay;

        private async void ShowReplayList(bool lastDeath = false)
        {
            if (_host == null || _readingReplay || _startingReplay)
                return;

            try
            {
                var territory = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                string path;
                ReplaySummary summary;
                ReplayStartPlan plan;
                SimReplayRecord record;
                ReplayControlModel model;
                Task<(SimReplayRecord Record, ReplayControlModel Model)> pending;
                if (lastDeath)
                {
                    var directory = _host.ResolveReplayDirectory();
                    var version = Volatile.Read(ref _stopVersion);
                    var world = _host.WorldGeneration;
                    var previous = _session;
                    _readingReplay = true;
                    try
                    {
                        summary = await Task.Run(() => ReplayReview.LatestDeath(directory, territory,
                            () => Volatile.Read(ref _stopVersion) != version));
                        if (IsDisposed || _host.Disposed || _host.WorldGeneration != world ||
                            _session != previous || Volatile.Read(ref _stopVersion) != version) return;
                        if (summary == null)
                        {
                            _host.LogWarning("此副本尚無自己的陣亡錄影。");
                            return;
                        }
                    }
                    finally { _readingReplay = false; }
                    path = summary.Path;
                    record = null;
                    model = null;
                    pending = null;
                    plan = null;
                }
                else using (var dialog = new ReplayListForm(_host.ResolveReplayDirectory(), territory, LoadReplayForList))
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                        return;
                    path = dialog.SelectedPath;
                    summary = dialog.SelectedSummary;
                    plan = dialog.SelectedPlan;
                    record = dialog.SelectedRecord;
                    model = dialog.SelectedModel;
                    pending = dialog.SelectedRead;
                }

                var rootType = FindPresetType(summary.Get("preset"));
                var partySize = int.TryParse(summary.Get("partySize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ? size : 8;
                var check = ReplayPreflight.Check(summary, territory, CurrentPlugin, rootType != null, partySize < 2);
                if (!check.CanStart)
                {
                    MessageBox.Show(FindForm(), string.Join("\n", check.Errors), "不能重播", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (check.Warnings.Count > 0 &&
                    MessageBox.Show(FindForm(), string.Join("\n", check.Warnings) + "\n\n仍然要重播嗎？", "重播",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                if (record == null || model == null)
                {
                    var version = Volatile.Read(ref _stopVersion);
                    var world = _host.WorldGeneration;
                    _readingReplay = true;
                    try
                    {
                        var loaded = await (pending ?? Task.Run(() => LoadReplayForList(path, summary)));
                        if (IsDisposed || _host.Disposed || _host.WorldGeneration != world ||
                            Volatile.Read(ref _stopVersion) != version)
                            return;
                        record = loaded.Record;
                        model = loaded.Model;
                        plan = null;
                    }
                    finally
                    {
                        _readingReplay = false;
                    }
                }

                if (lastDeath)
                {
                    if (_session?.IsRunning == true || !int.TryParse(summary.Get("self"), out int slot)) return;
                    var death = record.Lives.LastOrDefault(life => life.Died && life.Slot == slot);
                    if (death == null) return;
                    plan = ReplaySeek.PlanFor(record, model.Segments, ReplayReview.BeforeDeath(death.T), 0, "陣亡前");
                }

                _replayLaunch = new ReplayLaunch
                {
                    Path = path,
                    FileName = System.IO.Path.GetFileName(path),
                    Record = record,
                    RootType = rootType,
                    Model = model
                };
                Volatile.Write(ref _seekTarget, plan);
                // 從清單直接選段落時，和浮動視窗跳轉一樣先把場地恢復成該預設的開場狀態。
                _ = StartReplayAsync(plan, retry: plan?.Start != null);
            }
            catch (Exception error)
            {
                _host.LogError("開啟重播失敗：" + error);
            }
        }

        private static string CurrentPlugin => TcBuild.Describe(typeof(PluginMain).Assembly.GetName().Version);

        private static SimReplayRecord ReadReplayRecord(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                return SimReplayReader.Read(reader);
        }

        /// <summary>重播清單選中一場時在背景呼叫：讀出整個紀錄並算好段落選單。</summary>
        private (SimReplayRecord Record, ReplayControlModel Model) LoadReplayForList(string path, ReplaySummary summary)
        {
            var record = ReadReplayRecord(path);
            return (record, BuildReplayModel(record, summary));
        }

        /// <summary>依類別全名找預設型別（非抽象、有無參數建構子）；找不到時為 null。</summary>
        private static Type FindPresetType(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
                return null;
            var type = typeof(SimPresetBase).Assembly.GetType(fullName, throwOnError: false);
            return type != null && typeof(SimPresetBase).IsAssignableFrom(type) && !type.IsAbstract &&
                type.GetConstructor(Type.EmptyTypes) != null ? type : null;
        }

        private static SimPresetBase CreatePreset(Type type) => (SimPresetBase)Activator.CreateInstance(type);

        private ReplayControlModel BuildReplayModel(SimReplayRecord record, ReplaySummary summary)
        {
            // 段落鍵是單獨預設的類別全名：有那個預設（而且已經實作）才能當進入點。
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            bool Standalone(string key)
            {
                if (names.ContainsKey(key))
                    return names[key] != null;
                string name = null;
                try
                {
                    var type = FindPresetType(key);
                    if (type != null)
                    {
                        var preset = CreatePreset(type);
                        if (preset.IsImplemented)
                            name = preset.Name;
                    }
                }
                catch (Exception)
                { /* 建立不了的預設不能當進入點。 */
                }
                names[key] = name;
                return name != null;
            }

            var segments = ReplaySegments.Build(record, Standalone);
            string NameOf(ReplaySegment segment)
            {
                if (names.TryGetValue(segment.Key, out var name) && name != null)
                    return name;
                var dot = segment.Key?.LastIndexOf('.') ?? -1;
                return dot >= 0 ? segment.Key.Substring(dot + 1) : segment.Key;
            }
            // 繁中服分支（重播跳轉）：選單分段落與段落裡的小機制兩層（ReplayChapters）；進度條畫最上層之下第一層段落的分界。
            var chapters = ReplayChapters.Build(record, segments, NameOf);
            var roots = new HashSet<(string, int)>(segments.Where(segment => segment.ParentKey == null)
                .Select(segment => (segment.Key, segment.Occurrence)));
            var boundaries = segments.Where(segment => segment.ParentKey != null && roots.Contains((segment.ParentKey, segment.ParentOccurrence)))
                .OrderBy(segment => segment.RecordedOrigin)
                .Select(segment => (segment.RecordedOrigin, NameOf(segment)))
                .ToArray();

            var partySize = int.TryParse(summary.Get("partySize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ? size : 8;
            var markers = ReplayReview.Events(record, partySize, chapters).Select(item => new ReplayMarker
            {
                T = item.Time, Text = item.Label, DeathSlot = item.DeathSlot,
                Color = item.DeathSlot >= 0 ? WorkbenchTheme.PaleRed : item.Failure ? WorkbenchTheme.Red : WorkbenchTheme.Blue,
                Skill = item.DeathSlot < 0 && !item.Failure
            }).ToList();
            if (record.End != null && record.End.Result == "failed")
            {
                var reason = record.End.Reason ?? string.Empty;
                var newline = reason.IndexOfAny(new[] { '\r', '\n' });
                markers.Add(new ReplayMarker
                {
                    T = record.End.T,
                    Text = "紀錄在這裡失敗：" + (newline < 0 ? reason : reason.Substring(0, newline)),
                    Color = WorkbenchTheme.Red
                });
            }

            var row = summary.Describe();
            return new ReplayControlModel
            {
                Title = string.Format(CultureInfo.InvariantCulture, "{0}　{1}　{2}　{3}模式", row.Preset, row.Started, row.Role, row.Mode),
                Record = record,
                Segments = segments,
                Chapters = chapters,
                Boundaries = boundaries,
                RecordedMarkers = markers.OrderBy(marker => marker.T).ToArray(),
                RecordedEnd = ReplaySeek.RecordedEnd(record)
            };
        }

        // 控制器在獨立 STA，載入狀態由 ACT 執行緒發布。
        private volatile bool _startingReplay;
        internal bool ReplayLoading
        {
            get
            {
                var run = Volatile.Read(ref _replayRun);
                return _readingReplay || _startingReplay || (run != null && ReferenceEquals(run.Session, _session) &&
                    run.Session.IsRunning && !run.Session.IsPaused && !run.Playback.StartAligned);
            }
        }

        /// <summary>
        /// 照起點計畫開始重播（plan 為 null 或沒有起點段落時從頭）；retry 時先把場地恢復成該預設的開場狀態。
        /// 繁中服分支（重播跳轉）：最上層預設支援從段落接續時用最上層預設播到紀錄結束（RootSeek），
        /// 不支援的維持舊做法（段落自己的單獨預設，播到段落結尾）。
        /// 恢復場地期間又呼叫時不另外開始：交給進行中的那次，只用最後一次的計畫（<see cref="ReplayStartQueue{T}"/>）。
        /// </summary>
        private async Task StartReplayAsync(ReplayStartPlan plan, bool retry)
        {
            if (!_replayStarts.TryBegin((plan, retry)))
                return;
            _startingReplay = true;
            try
            {
                (ReplayStartPlan Plan, bool Retry)? request = (plan, retry);
                while (request.HasValue)
                    request = await StartReplayOnceAsync(request.Value.Plan, request.Value.Retry);
            }
            finally
            {
                _replayStarts.End();
                _startingReplay = false;
            }
        }

        /// <summary>開始一次重播；恢復場地期間收到需要換預設的新請求時不開始，傳回那個請求讓呼叫端重來。</summary>
        private async Task<(ReplayStartPlan Plan, bool Retry)?> StartReplayOnceAsync(ReplayStartPlan plan, bool retry)
        {
            var launch = _replayLaunch;
            if (_host == null || launch == null)
                return null;

            try
            {
                var blocked = GetStartBlockReason();
                if (blocked != null)
                {
                    _host.LogWarning(blocked);
                    return null;
                }

                var root = launch.RootType == null ? null : CreatePreset(launch.RootType);
                var (mode, type) = ResolveReplayStart(launch, plan, root);
                if (type == null)
                {
                    _host.LogWarning("重播：找不到段落「" + (plan?.Start?.Key ?? launch.Record.Header.FirstOrDefault(pair => pair.Key == "preset").Value) + "」的預設。");
                    return null;
                }

                // 用新建立的預設實例：重播的選項照紀錄，不讀也不改介面上的預設。
                var preset = mode == ReplayLaunchMode.Standalone || root == null ? CreatePreset(type) : root;
                var world = _host.WorldGeneration;
                var currentTerritoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                if (currentTerritoryId != preset.TerritoryId)
                {
                    _host.LogWarning($"當前區域為 {currentTerritoryId}，重播需要區域 {preset.TerritoryId}，請先載入對應區域。");
                    return null;
                }

                CancelLoop();
                StopCurrentSession();
                if (_session != null)
                    return null;
                // 繁中服分支（2026-12-19，使用者選 B）：上一輪要求停止後重新載入場地、而且還沒做時，重播開始或跳轉之前先重新載入
                // （例如絕 亞歷山大殲滅戰全程從 P4 往回跳到 P1 的段落）。順序的理由見 ReloadZoneBeforeStartAsync；做完重新讀 world，
                // 否則下面的世界序號檢查會默默取消這次重播。
                var reload = await ReloadZoneBeforeStartAsync(preset, "重播開始");
                if (!reload.Proceed)
                    return null;
                if (reload.PhaseReady)
                    world = _host.WorldGeneration;
                if (!await PrepareNextStart(preset, retry, reload.PhaseReady))
                    return null;

                // 恢復場地期間又按播放或跳轉：用最後一次的計畫。同一個預設類型不用再恢復一次場地；不同就重來。
                if (_replayStarts.TakePending(out var newer))
                {
                    var (newerMode, newerType) = ResolveReplayStart(launch, newer.Plan, root);
                    if (newerType != type)
                        return newer;
                    plan = newer.Plan;
                    mode = newerMode;
                }

                if (IsDisposed || Disposing || !ReferenceEquals(_replayLaunch, launch) ||
                    _host.WorldGeneration != world || GetStartBlockReason() != null)
                    return null;

                // 段落選錯時（2026-12-13 選 P1-2 卻開始 P1-1）只能從日誌回推，所以記下浮動視窗或清單送來的是哪一段與目標點。
                _host.LogSim(string.Format(CultureInfo.InvariantCulture, "重播：起點「{0}」，目標 {1}{2}（{3}）。",
                    launch.Model.LabelOf(plan?.Start), ReplaySummary.LengthText(plan?.Target ?? 0),
                    string.IsNullOrEmpty(plan?.TargetLabel) ? string.Empty : "「" + plan.TargetLabel + "」",
                    mode == ReplayLaunchMode.RootSeek ? "最上層預設接續到紀錄結束"
                        : mode == ReplayLaunchMode.Standalone ? "段落的單獨預設，播到段落結尾" : "從頭"));

                var playback = new ReplayPlayback(_host, launch.Record, launch.FileName, plan, mode, launch.Model.Track);
                launch.Model.Track = playback.Track;
                foreach (var marker in launch.Model.RecordedMarkers.Where(m => !m.Replay && !m.Skill && m.DeathSlot < 0))
                {
                    var image = ReplayPictures.Picture(launch.Path, marker.T);
                    marker.Picture = File.Exists(image) ? image : null;
                }
                var session = preset.CreateReplaySession(_host, playback);
                _session = session;
                _replayPlan = plan;
                _lastWasReplay = true;
                Volatile.Write(ref _replayRun, new ReplayRun { Session = session, Playback = playback, Plan = plan });
                session.Start();
                session.SetReplayRate(launch.Rate);
                _lastAttempt = (world, session.RandomSeed);
                ShowReplayControls(launch);
            }
            catch (Exception ex)
            {
                StopCurrentSession();
                _host.LogError("重播啟動失敗：" + ex);
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    UpdateButtons();
            }

            return null;
        }

        /// <summary>計畫用哪種方式開始、跑哪個預設類型（找不到時 Type 為 null）。</summary>
        private static (ReplayLaunchMode Mode, Type Type) ResolveReplayStart(ReplayLaunch launch, ReplayStartPlan plan, SimPresetBase root)
        {
            var start = plan?.Start;
            var mode = start == null ? ReplayLaunchMode.FromStart
                : root != null && root.SupportsReplayStartAtSegment ? ReplayLaunchMode.RootSeek
                : ReplayLaunchMode.Standalone;
            return (mode, mode == ReplayLaunchMode.Standalone ? FindPresetType(start.Key) : launch.RootType);
        }

        /// <summary>浮動視窗在自己的執行緒上呼叫：只讀可以跨執行緒讀的狀態。</summary>
        private ReplayViewState ReadReplayState()
        {
            var seek = Volatile.Read(ref _seekTarget);
            var run = Volatile.Read(ref _replayRun);
            if (_startingReplay)
                return new ReplayViewState { Loading = true, Target = seek?.Target ?? 0 };
            if (run == null)
                return new ReplayViewState { Target = seek?.Target ?? 0 };

            try
            {
                var running = run.Session.IsRunning;
                return new ReplayViewState
                {
                    Running = running,
                    Paused = running && run.Session.IsPaused,
                    Aligned = run.Playback.StartAligned,
                    Now = run.Playback.RecordedNow,
                    // 沒有在播時游標停在使用者選的目標點。
                    Target = running ? run.Playback.Target : seek?.Target ?? run.Playback.Target,
                    PauseAt = run.Playback.PauseAt,
                    TargetLabel = run.Playback.TargetLabel,
                    Diffs = run.Playback.Diffs
                };
            }
            catch (Exception)
            {
                return new ReplayViewState { Target = seek?.Target ?? 0 };
            }
        }

        private void ShowReplayControls(ReplayLaunch launch)
        {
            if (_replayControls?.TryPost(form => { }) == true && ReferenceEquals(_replayControlsLaunch, launch))
                return;

            CloseReplayControls();
            var host = _host;
            _replayControlsLaunch = launch;
            // 最終審查 I-1：外掛自己關掉這個視窗（開始下一場、換一個重播）時先斷開連結，視窗送出的停止就不會停掉新的模擬。
            var link = new ReplayWindowLink();
            _replayControlsLink = link;
            _replayControls = FormEx.ShowOnSta(() => new ReplayControlForm(launch.Model, ReadReplayState,
                    (target, pauseLead, label, playNow) => PostQuickControlAction(() =>
                    {
                        if (!link.IsDetached) SeekReplay(target, pauseLead, label, playNow);
                    }),
                    () => PostQuickControlAction(PlayReplay),
                    () => PostQuickControlAction(() => _session?.Pause()),
                    rate => PostQuickControlAction(() =>
                    {
                        if (link.IsDetached || !ReferenceEquals(_replayLaunch, launch)) return;
                        launch.Rate = rate;
                        _session?.SetReplayRate(rate);
                    }),
                    link.Guard(() => PostQuickControlAction(() =>
                    {
                        if (link.IsDetached)
                            return;
                        // 繁中服分支（2026-12-19）：重播視窗的停止也是使用者的停止（原本 CancelLoop＋StopCurrentSession），
                        // 改用 StopByUser，這一輪要求的話停止後重新載入場地。
                        StopByUser("重播視窗");
                    }))),
                error => host.LogError("重播視窗出錯：" + error.Message),
                form => form.Show());
        }

        private ReplayLaunch _replayControlsLaunch;
        private ReplayWindowLink _replayControlsLink;

        /// <summary>播放：暫停中就繼續；沒有在播就從進度條的游標（使用者選的目標點；沒有選過時從頭）開始。</summary>
        private void PlayReplay()
        {
            var run = Volatile.Read(ref _replayRun);
            if (run != null && ReferenceEquals(_session, run.Session) && run.Session.IsRunning)
            {
                run.Session.Resume();
                return;
            }

            _ = StartReplayAsync(Volatile.Read(ref _seekTarget), retry: true);
        }

        /// <summary>
        /// 浮動視窗跳轉（繁中服分支，重播跳轉）：算出起點計畫。正在播（含暫停、正在恢復場地）就立刻從那裡重新開始；
        /// 沒有在播就只記下來、移動游標，按播放才開始。
        /// </summary>
        private void SeekReplay(double target, double pauseLead, string label, bool playNow)
        {
            var launch = _replayLaunch;
            if (launch == null)
                return;
            var plan = ReplaySeek.PlanFor(launch.Record, launch.Model.Segments, target, pauseLead, label);
            Volatile.Write(ref _seekTarget, plan);
            var run = Volatile.Read(ref _replayRun);
            // 正在恢復場地（上一次跳轉還沒開始）也算在播：交給進行中的那次，用這次的計畫。
            if (playNow || _replayStarts.IsBusy || run != null && ReferenceEquals(_session, run.Session) && run.Session.IsRunning)
                _ = StartReplayAsync(plan, retry: true);
        }

        private void CloseReplayControls()
        {
            var controls = _replayControls;
            _replayControls = null;
            _replayControlsLaunch = null;
            // 由這裡關閉時不要再要求停止：在關閉之前、同一個執行緒上斷開（不能用 TryPost，關閉中送出的動作會被略過）。
            _replayControlsLink?.Detach();
            _replayControlsLink = null;
            if (controls == null)
                return;

            try
            {
                controls.Dispose();
            }
            catch (Exception error)
            {
                _host?.LogWarning("關閉重播視窗失敗：" + error.Message);
            }
        }
    }
}
