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
            internal ReplayControlModel Model;
        }

        /// <summary>目前（或最近一場）重播的會話；浮動視窗在自己的執行緒上讀。</summary>
        private sealed class ReplayRun
        {
            internal SimSession Session;
            internal ReplayPlayback Playback;
            internal ReplaySegment Start;
        }

        private void ShowReplayList()
        {
            if (_host == null)
                return;

            try
            {
                var territory = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                string path;
                ReplaySummary summary;
                ReplaySegment start;
                SimReplayRecord record;
                ReplayControlModel model;
                using (var dialog = new ReplayListForm(_host.ResolveReplayDirectory(), territory, LoadReplayForList))
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                        return;
                    path = dialog.SelectedPath;
                    summary = dialog.SelectedSummary;
                    start = dialog.SelectedStart;
                    record = dialog.SelectedRecord;
                    model = dialog.SelectedModel;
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
                    record = ReadReplayRecord(path);
                    model = BuildReplayModel(record, summary);
                    start = null;
                }

                _replayLaunch = new ReplayLaunch
                {
                    Path = path,
                    FileName = System.IO.Path.GetFileName(path),
                    Record = record,
                    RootType = rootType,
                    Model = model
                };
                // 從清單直接選段落時，和浮動視窗的「從這段開始」一樣先把場地恢復成該段落預設的開場狀態。
                _ = StartReplayAsync(start, retry: start != null);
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
            var choices = new List<ReplaySegmentChoice> { new ReplaySegmentChoice { Label = "從頭" } };
            foreach (var segment in segments.Where(segment => segment.IsEntryPoint))
            {
                var label = names.TryGetValue(segment.Key, out var name) && name != null ? name : segment.Key;
                if (segment.Occurrence > 0)
                    label += string.Format(CultureInfo.InvariantCulture, " 第 {0} 次", segment.Occurrence + 1);
                label += "（" + ReplaySummary.LengthText(segment.RecordedOrigin) + "）";
                choices.Add(new ReplaySegmentChoice { Segment = segment, Label = label });
            }

            var partySize = int.TryParse(summary.Get("partySize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ? size : 8;
            var markers = new List<ReplayMarker>();
            foreach (var life in record.Lives.Where(life => life.Died))
                markers.Add(new ReplayMarker { T = life.T, Text = "紀錄：" + ReplayRoles.Slot(life.Slot, partySize) + " 陣亡", Color = WorkbenchTheme.PaleRed });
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
                Choices = choices,
                RecordedMarkers = markers,
                RecordedEnd = record.End?.T ?? (record.Party.Count > 0 ? record.Party[record.Party.Count - 1].T : 0)
            };
        }

        /// <summary>從頭（start 為 null）或從某個段落開始重播；retry 時先把場地恢復成該預設的開場狀態。</summary>
        private async Task StartReplayAsync(ReplaySegment start, bool retry)
        {
            var launch = _replayLaunch;
            if (_host == null || launch == null)
                return;

            try
            {
                var blocked = GetStartBlockReason();
                if (blocked != null)
                {
                    _host.LogWarning(blocked);
                    return;
                }

                var type = start == null ? launch.RootType : FindPresetType(start.Key);
                if (type == null)
                {
                    _host.LogWarning("重播：找不到段落「" + (start?.Key ?? launch.Record.Header.FirstOrDefault(pair => pair.Key == "preset").Value) + "」的預設。");
                    return;
                }

                // 段落選錯時（2026-12-13 選 P1-2 卻開始 P1-1）只能從日誌回推，所以記下浮動視窗或清單送來的是哪一段。
                _host.LogSim("重播：起點「" + launch.Model.LabelOf(start) + "」。");

                // 用新建立的預設實例：重播的選項照紀錄，不讀也不改介面上的預設。
                var preset = CreatePreset(type);
                var world = _host.WorldGeneration;
                var currentTerritoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                if (currentTerritoryId != preset.TerritoryId)
                {
                    _host.LogWarning($"當前區域為 {currentTerritoryId}，重播需要區域 {preset.TerritoryId}，請先載入對應區域。");
                    return;
                }

                CancelLoop();
                StopCurrentSession();
                if (_session != null || !await PrepareNextStart(preset, retry))
                    return;

                if (IsDisposed || Disposing || !ReferenceEquals(_replayLaunch, launch) ||
                    _host.WorldGeneration != world || GetStartBlockReason() != null)
                    return;

                // 暫時沿用舊做法（之後改成起點計畫）：從段落開始用單獨的段落預設。
                var playback = new ReplayPlayback(_host, launch.Record, launch.FileName,
                    start == null ? null : new ReplayStartPlan { Start = start, Target = start.RecordedOrigin },
                    ReplayLaunchMode.Standalone);
                var session = preset.CreateReplaySession(_host, playback);
                _session = session;
                _replayStart = start;
                _lastWasReplay = true;
                Volatile.Write(ref _replayRun, new ReplayRun { Session = session, Playback = playback, Start = start });
                session.Start();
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
        }

        /// <summary>浮動視窗在自己的執行緒上呼叫：只讀可以跨執行緒讀的狀態。</summary>
        private ReplayViewState ReadReplayState()
        {
            var run = Volatile.Read(ref _replayRun);
            if (run == null)
                return ReplayViewState.Idle;

            try
            {
                var running = run.Session.IsRunning;
                return new ReplayViewState
                {
                    Running = running,
                    Paused = running && run.Session.IsPaused,
                    Aligned = run.Playback.StartAligned,
                    Now = run.Playback.RecordedNow,
                    Start = run.Start,
                    Diffs = run.Playback.Diffs
                };
            }
            catch (Exception)
            {
                return new ReplayViewState { Start = run.Start };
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
                    segment => PostQuickControlAction(() => _ = StartReplayAsync(segment, retry: true)),
                    () => PostQuickControlAction(PlayReplay),
                    () => PostQuickControlAction(() => _session?.Pause()),
                    link.Guard(() => PostQuickControlAction(() =>
                    {
                        if (link.IsDetached)
                            return;
                        CancelLoop();
                        StopCurrentSession();
                    }))),
                error => host.LogError("重播視窗出錯：" + error.Message),
                form => form.Show());
        }

        private ReplayLaunch _replayControlsLaunch;
        private ReplayWindowLink _replayControlsLink;

        /// <summary>播放：暫停中就恢復；已經結束就從同一個起點重新開始。</summary>
        private void PlayReplay()
        {
            var run = Volatile.Read(ref _replayRun);
            if (run != null && ReferenceEquals(_session, run.Session) && run.Session.IsRunning)
            {
                run.Session.Resume();
                return;
            }

            _ = StartReplayAsync(_replayStart, retry: true);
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
