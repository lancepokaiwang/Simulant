using Simulant.Core;
using Simulant.Simulation;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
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
    public partial class PresetControl : UserControlEx
    {
        private PluginHost _host;
        private SimPresetBase _preset;
        private SimSession _session;
        private (int World, int Seed)? _lastAttempt;
        private long _restartNotBefore;
        private volatile bool _preparingStart;
        private int _stopVersion;
        // 繁中服分支（2026-12-19）：上一輪要求停止後重新載入場地、但還沒做（見 SimPresetBase.ReloadZoneAfterStop）。
        // World 是那一輪開始時的世界序號；之後區域重新載入過或換過區域（世界序號變了）就不用再做。
        // 用參考型別整個換掉：PluginHost 的清理可能在別的執行緒呼叫 StopCurrentSession。
        private Tuple<SimPresetBase, int> _pendingZoneReload;
        // 繁中服分支（2026-12-19）：正在自動重新載入場地（停止後，或下一輪開始前）；期間不能開始模擬。
        private bool _reloadingZone;
        // 繁中服分支（2026-12-19，審查）：正在為了開始下一輪而重新載入場地（ReloadZoneBeforeStartAsync）。
        // 期間「停止模擬」按鈕與快捷控制的停止可以按，用來取消這次開始（和 _preparingStart 一致）；停止後的那次重新載入沒有東西可停，不算。
        private bool _reloadingForStart;
        // 繁中服分支（2026-12-19）：自動重新載入期間由主介面鎖住區域面板（同「載入區域」按鈕），見 BindZoneSwitch。
        private Func<bool> _tryBeginZoneSwitch;
        private Action _endZoneSwitch;
        private readonly System.Windows.Forms.Timer _sessionStateTimer;
        private readonly OptionEditor _optionEditor;
        private FormEx.StaWindow<QuickControlForm> _quickControls;
        private bool _displayedRunning;
        private bool _displayedPendingCleanup;
        private bool _displayedReadyToStart;
        private bool _displayedReadyToRetry;
        // 連續練習（繁中服移植新增）：一輪演完後自動再開始，直到達到指定次數。
        private readonly NumericTextBoxEx _numRepeat;
        // 指定種子（繁中服移植新增）：填入紀錄裡的「本場模擬種子」即可重現同一場的隨機結果。
        private readonly TextBoxEx _txtSeed;
        // 種子欄有數字時才顯示的清除鈕（繁中服分支新增，2026-12-17）：使用者貼了種子後忘記清掉，之後每場的隨機結果都一樣。
        private readonly ButtonEx _btnClearSeed;
        // 模擬重播（繁中服分支新增）。
        private readonly ButtonEx _btnReplay;
        private ReplayLaunch _replayLaunch;
        private ReplayRun _replayRun;
        // 繁中服分支（重播跳轉）：上一次開始用的起點計畫（「重複上次」用）、浮動視窗或清單選的目標點（沒有在播時按播放從這裡開始），
        // 以及每次開始重播時加一的版本（連續快速跳轉時只有最後一次生效）。
        private ReplayStartPlan _replayPlan;
        private ReplayStartPlan _seekTarget;
        private readonly ReplayStartQueue<(ReplayStartPlan Plan, bool Retry)> _replayStarts =
            new ReplayStartQueue<(ReplayStartPlan Plan, bool Retry)>();
        private bool _lastWasReplay;
        private FormEx.StaWindow<ReplayControlForm> _replayControls;
        private readonly PracticeLoop _loop = new PracticeLoop();

        public PresetControl()
        {
            InitializeComponent();
            toolTip.SetToolTip(btnRetry, "清理當前模擬，恢復本階段場地和出生點，使用上一場的種子再次開始。");
            _optionEditor = new OptionEditor(tableOptions, toolTip);
            _numRepeat = new NumericTextBoxEx
            {
                Minimum = 1,
                Maximum = 99,
                Value = 1,
                Width = 26,
                Anchor = AnchorStyles.None,
                Margin = new Padding(2, 0, 2, 0),
                TextAlign = HorizontalAlignment.Center,
                Font = WorkbenchTheme.BodyFont,
                AccessibleName = "連續練習輪數"
            };
            // 與按鈕同高的深色欄位：「連續 [n] 輪」。
            var repeatBox = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 6, 2),
                Padding = new Padding(8, 0, 8, 0),
                BackColor = WorkbenchTheme.Field
            };
            repeatBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            repeatBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            repeatBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            repeatBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            repeatBox.Paint += (sender, e) =>
            {
                using (var pen = new System.Drawing.Pen(WorkbenchTheme.Stroke))
                    e.Graphics.DrawRectangle(pen, 0, 0, repeatBox.Width - 1, repeatBox.Height - 1);
            };
            Label RepeatCaption(string text) => new Label
            {
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.None,
                Margin = Padding.Empty,
                Font = WorkbenchTheme.SmallFont,
                ForeColor = WorkbenchTheme.Muted,
                BackColor = WorkbenchTheme.Field
            };
            repeatBox.Controls.Add(RepeatCaption("連續"), 0, 0);
            repeatBox.Controls.Add(_numRepeat, 1, 0);
            repeatBox.Controls.Add(RepeatCaption("輪"), 2, 0);
            toolTip.SetToolTip(repeatBox, "連續練習輪數。大於 1 時，每輪演完後會自動開始下一輪，按「停止模擬」可中斷。");
            toolTip.SetToolTip(_numRepeat, "連續練習輪數。大於 1 時，每輪演完後會自動開始下一輪，按「停止模擬」可中斷。");

            _txtSeed = new TextBoxEx
            {
                BorderStyle = BorderStyle.None,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(4, 0, 0, 0),
                MaxLength = 10,
                ImeMode = ImeMode.Disable,
                Font = WorkbenchTheme.BodyFont,
                AccessibleName = "指定種子"
            };
            _btnClearSeed = new ButtonEx
            {
                // 用「×」而不是「清除」：預設寬度下放兩個字，10 位數的種子會顯示不全。
                Text = "×",
                Anchor = AnchorStyles.None,
                Size = new System.Drawing.Size(20, 20),
                Margin = new Padding(2, 0, 0, 0),
                Tone = ButtonTone.Repeat,
                Font = WorkbenchTheme.SmallFont,
                Visible = false,
                AccessibleName = "清除種子"
            };
            toolTip.SetToolTip(_btnClearSeed, "清空種子欄，恢復每場隨機。");
            var seedBox = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 6, 2),
                Padding = new Padding(8, 0, 8, 0),
                BackColor = WorkbenchTheme.Field
            };
            seedBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            seedBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            seedBox.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            seedBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            seedBox.Paint += (sender, e) =>
            {
                using (var pen = new System.Drawing.Pen(SeedSpecified ? WorkbenchTheme.Yellow : WorkbenchTheme.Stroke))
                    e.Graphics.DrawRectangle(pen, 0, 0, seedBox.Width - 1, seedBox.Height - 1);
            };
            var seedCaption = RepeatCaption("種子");
            seedBox.Controls.Add(seedCaption, 0, 0);
            seedBox.Controls.Add(_txtSeed, 1, 0);
            seedBox.Controls.Add(_btnClearSeed, 2, 0);
            _btnClearSeed.Click += (sender, e) =>
            {
                _txtSeed.Clear();
                _txtSeed.Focus();
            };
            // 有數字時整欄用黃色標出來，提醒每場都會用同一個種子。
            _txtSeed.TextChanged += (sender, e) =>
            {
                var specified = SeedSpecified;
                _btnClearSeed.Visible = specified;
                _txtSeed.ForeColor = specified ? WorkbenchTheme.Yellow : WorkbenchTheme.Text;
                seedCaption.ForeColor = specified ? WorkbenchTheme.Yellow : WorkbenchTheme.Muted;
                seedBox.Invalidate();
            };
            const string seedTip = "指定隨機種子。填入紀錄裡「本場模擬種子」的數字，就會重現那一場的點名、火雷等隨機結果；留空則每場隨機。" +
                "填了不會自動清掉，之後每場都用同一個種子，按右邊的「×」清空就恢復隨機。" +
                "選項不同或插件更新後，同一個種子的結果可能不同。";
            toolTip.SetToolTip(seedBox, seedTip);
            toolTip.SetToolTip(_txtSeed, seedTip);

            // 繁中服分支新增：重播以前的場次（模擬重播）。
            _btnReplay = new ButtonEx
            {
                Text = "重播…",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 2),
                Tone = ButtonTone.Primary,
                Font = WorkbenchTheme.SmallFont,
                AccessibleName = "重播"
            };
            _btnReplay.Click += (sender, e) => ShowReplayList();
            toolTip.SetToolTip(_btnReplay, "選一個以前的場次重播：照當時的模式、選項與種子重跑，八個位子照紀錄走位，你本人旁觀。");

            // 繁中服分支（2026-12-13）：按鈕改成兩排、高 28。原本六個欄位擠在同一排，
            // 預設頁不夠寬時「開始模擬／重複上場／停止模擬」被擠成細條。上排三顆等寬，下排是連續 n 輪、種子與重播。
            overview.RowStyles[4] = new RowStyle(SizeType.Absolute, 62F);
            actions.RowCount = 2;
            actions.RowStyles.Clear();
            actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            btnStart.Margin = new Padding(0, 0, 6, 4);
            btnRetry.Margin = new Padding(0, 0, 6, 4);
            btnEnd.Margin = new Padding(0, 0, 0, 4);
            var extras = new TableLayoutPanel
            {
                ColumnCount = 3,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            extras.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            extras.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            extras.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            extras.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            extras.Controls.Add(repeatBox, 0, 0);
            extras.Controls.Add(seedBox, 1, 0);
            extras.Controls.Add(_btnReplay, 2, 0);
            actions.Controls.Add(extras, 0, 1);
            actions.SetColumnSpan(extras, 3);
            optionsScroll.SetContent(optionsContent);
            _optionEditor.ValueChanged += SavePresetOptions;
            _sessionStateTimer = new System.Windows.Forms.Timer(components)
            {
                Interval = 500
            };

            _sessionStateTimer.Tick += (sender, e) =>
            {
                if ((_session?.IsRunning == true) != _displayedRunning ||
                    (_session?.HasPendingCleanup == true) != _displayedPendingCleanup ||
                    (GetStartBlockReason() == null) != _displayedReadyToStart ||
                    CanRetry != _displayedReadyToRetry)
                    UpdateButtons();

                UpdateQuickControls();
                TickLoop();
            };

            Disposed += (sender, e) =>
            {
                CloseQuickControls();
                CloseReplayControls();
                StopCurrentSession();
            };
            ClearPreset();
        }

        internal void Bind(PluginHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            // 繁中服分支新增：還原並記住「連續 n 輪」。
            _numRepeat.Value = Math.Max(_numRepeat.Minimum, Math.Min(_numRepeat.Maximum, host.Configuration.RepeatCount));
            _numRepeat.ValueChanged += (sender, e) =>
            {
                try
                {
                    _host.SaveRepeatCount((int)_numRepeat.Value);
                }
                catch (Exception error)
                {
                    _host.LogWarning("儲存連續練習輪數失敗：" + error.Message);
                }
            };
            _sessionStateTimer.Start();
            UpdateButtons();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：主介面提供鎖住與解鎖區域面板的方法。自動重新載入場地時和「載入區域」按鈕一樣鎖住，
        /// 期間不能再按「載入區域」或換階段（會取消進行中的進入階段），也不能開始模擬。tryBegin 在正在切換區域時傳回 false。
        /// </summary>
        internal void BindZoneSwitch(Func<bool> tryBegin, Action end)
        {
            _tryBeginZoneSwitch = tryBegin;
            _endZoneSwitch = end;
        }

        internal void LoadPreset(SimPresetBase preset)
        {
            CancelLoop();
            StopCurrentSession();
            CloseReplayControls();

            if (!ReferenceEquals(_preset, preset))
                _lastAttempt = null;

            _preset = preset;

            if (preset == null)
            {
                ClearPreset();
                return;
            }

            lblPreset.Text = preset.Name;
            toolTip.SetToolTip(lblPreset, preset.Name);
            lblAuthor.Text = "作者 " + preset.Author;
            lblLastChanged.Text = preset.LastUpdated.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            rtbInfo.Text = preset.Description?.Trim() ?? string.Empty;
            if (!preset.IsImplemented)
                rtbInfo.AppendText(System.Environment.NewLine + "該預設尚未實現，暫不能開始模擬。");
            rtbInfo.Visible = !string.IsNullOrWhiteSpace(rtbInfo.Text);

            RebuildOptions(preset);
            UpdateButtons();
        }

        internal void ClearPreset()
        {
            CancelLoop();
            StopCurrentSession();
            CloseReplayControls();

            _preset = null;
            _lastAttempt = null;

            lblPreset.Text = "選擇模擬";
            toolTip.SetToolTip(lblPreset, null);
            lblAuthor.Text = string.Empty;
            lblLastChanged.Text = string.Empty;
            rtbInfo.Clear();
            rtbInfo.Visible = false;

            ClearOptions();
            lblNoOptions.Text = "選擇模擬後可調整引數";
            lblNoOptions.Visible = true;
            optionsScroll.ResetScroll();
            UpdateButtons();
        }

        private void RebuildOptions(SimPresetBase preset)
        {
            var saved = _host?.Configuration.Presets.Find(item => item.Id == preset.GetType().FullName);
            _optionEditor.Build(preset.AllOptions, option =>
            {
                // 繁中服分支新增：同一個副本的其他預設選過同一個選項時，優先採用那次的選擇。
                // 這個預設不支援那個值時（例如只開放部分職能），改用它自己記住的值。
                var sharedValue = option.SharedValue(_host?.Configuration, preset.TerritoryId);
                if (sharedValue != null)
                {
                    try
                    {
                        option.RestoreValue(sharedValue);
                        return;
                    }
                    catch (Exception)
                    {
                    }
                }

                var value = saved?.Options.Find(item => item.Name == option.PropertyName);
                if (value == null)
                {
                    // 繁中服分支新增：使用者沒有選過時，套用繁中服常用打法的預設值（見 Core/TcDefaults.cs）。
                    var tcDefault = TcDefaults.Find(preset.GetType().Name, option.PropertyName);
                    if (tcDefault != null)
                    {
                        try
                        {
                            option.RestoreValue(tcDefault);
                        }
                        catch (Exception error)
                        {
                            _host.LogWarning($"預設「{preset.Name}」的選項「{option.PropertyName}」無法套用繁中服預設值：{error.Message}");
                        }
                    }
                    return;
                }

                try
                {
                    option.RestoreValue(value.Value ?? string.Empty);
                }
                catch (Exception error)
                {
                    _host.LogWarning($"預設「{preset.Name}」的選項「{option.PropertyName}」無法恢復，使用預設值：{error.Message}");
                }
            });
            lblNoOptions.Text = "此預設沒有可調引數";
            lblNoOptions.Visible = tableOptions.Controls.Count == 0;
            optionsScroll.ResetScroll();
        }

        private void SavePresetOptions()
        {
            if (_host == null || _preset == null)
                return;

            try
            {
                _host.SavePresetOptions(_preset);
            }
            catch (Exception error)
            {
                _host.LogError($"儲存預設「{_preset.Name}」的選項失敗：{error}");
            }
        }

        private void ClearOptions()
            => _optionEditor.Clear();

        private void btnStart_Click(object sender, EventArgs e)
        {
            _loop.Begin((int)_numRepeat.Value);
            if (_loop.Total > 1)
                _host?.LogSim($"連續練習：共 {_loop.Total} 輪，現在是第 1 輪。");
            StartCurrentSession();
        }

        private void CancelLoop() => _loop.Cancel();

        /// <summary>繁中服分支新增（更新功能）：有還沒結束的模擬、重播、連續練習，或正在準備開始。</summary>
        internal bool IsPracticeBusy => IsSessionActive || _loop.HasNextRound;

        /// <summary>
        /// 繁中服分支新增（切換伺服器）：有還沒結束的模擬或重播，或正在準備開始。不含連續練習的「還有下一輪」：
        /// 連續練習中途關閉防火牆或用聊天指令停止時，那個狀態會一直留著，但沒有東西在執行。兩輪之間 _session 還在，不會漏掉。
        /// </summary>
        internal bool IsSessionActive => _session != null || _preparingStart || _reloadingZone || _readingReplay || _startingReplay;

        private void TickLoop()
        {
            // 重播播完時自動停止並復原；一般練習演完後保留場地，由使用者停止或下一輪開始時釋放。
            if (!_preparingStart && !_reloadingZone && !_loop.HasNextRound && _session?.TakeCompletedStop() == true)
            {
                StopAndRestoreZone();
                UpdateButtons();
                return;
            }
            if (!_loop.TryAdvance(DateTime.UtcNow, _preparingStart, _session?.ExerciseCompleted == true))
                return;
            _host?.LogSim($"連續練習：開始第 {_loop.Round} / {_loop.Total} 輪。");
            StartCurrentSession();
        }

        private void btnRetry_Click(object sender, EventArgs e)
            => RetryCurrentSession();

        internal async void StartCurrentSession()
            => await StartCurrentSessionAsync(retry: false);

        internal async void RetryCurrentSession()
        {
            // 繁中服分支（模擬重播）：上一場是重播時，「重複上次」用同一個起點再重播。
            if (_lastWasReplay && _replayLaunch != null)
            {
                await StartReplayAsync(_replayPlan, retry: true);
                return;
            }

            await StartCurrentSessionAsync(retry: true);
        }

        // 種子欄有沒有填東西（繁中服分支新增）。
        private bool SeedSpecified => _txtSeed.Text.Trim().Length != 0;

        private bool CanRetry => _lastAttempt?.World == _host?.WorldGeneration &&
            _host?.ZoneService?.IsInSimulatedTerritory == true;

        private async Task StartCurrentSessionAsync(bool retry)
        {
            var preset = _preset;
            if (_host == null || preset?.IsImplemented != true)
                return;

            try
            {
                var blocked = GetStartBlockReason();

                if (blocked != null)
                {
                    _host.LogWarning(blocked);
                    return;
                }

                var world = _host.WorldGeneration;
                int? seed = null;
                if (retry)
                {
                    var attempt = _lastAttempt;
                    if (attempt?.World != world || _host.ZoneService?.IsInSimulatedTerritory != true)
                    {
                        _host.LogWarning("請先在當前區域開始一次該預設，再重複上次。");
                        return;
                    }

                    seed = attempt.Value.Seed;
                }

                if (!retry)
                {
                    var text = _txtSeed.Text.Trim();
                    if (text.Length != 0)
                    {
                        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var manual))
                        {
                            CancelLoop();
                            _host.LogWarning($"種子「{text}」不是有效的數字（0 到 2147483647），請修正或清空後再開始。");
                            return;
                        }

                        seed = manual;
                    }
                }

                // 只在实际启动时读取原生区域编号，状态轮询不访问游戏内存。
                var currentTerritoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();

                if (currentTerritoryId != preset.TerritoryId)
                {
                    _host.LogWarning($"當前區域為 {currentTerritoryId}，預設需要區域 {preset.TerritoryId}，請先載入對應區域。");
                    return;
                }

                StopCurrentSession();
                // 繁中服分支（模擬重播）：開始一般的模擬時，重播的浮動視窗關掉。
                if (_lastWasReplay || _replayControls != null)
                {
                    _lastWasReplay = false;
                    CloseReplayControls();
                }
                if (_session != null)
                    return;
                // 繁中服分支（2026-12-19，使用者選 B）：上一輪要求停止後重新載入場地、而且還沒做時，先重新載入再開始
                // （一輪結束後直接按開始、重複上場、連續練習的下一輪）。順序的理由見 ReloadZoneBeforeStartAsync；
                // 重新載入讓世界序號加一，所以做完要重新讀 world（重複上場的種子在上面已經取好）。
                var reload = await ReloadZoneBeforeStartAsync(preset, retry ? "重複上場" : "開始模擬");
                if (!reload.Proceed)
                    return;
                if (reload.PhaseReady)
                    world = _host.WorldGeneration;
                if (!await PrepareNextStart(preset, retry, reload.PhaseReady))
                    return;

                if (IsDisposed || Disposing || !ReferenceEquals(_preset, preset) ||
                    _host.WorldGeneration != world || GetStartBlockReason() != null)
                    return;

                _session = preset.CreateSimSession(_host, seed);
                _session.Start();
                _loop.SessionStarted();
                _lastAttempt = (world, _session.RandomSeed);
                _host.LogSim(FormattableString.Invariant($"本場模擬種子：{_session.RandomSeed}（{(retry ? "重複上場，沿用上一場" : seed.HasValue ? "種子欄指定" : "隨機")}）"));
            }
            catch (Exception ex)
            {
                StopCurrentSession();
                _host.LogError("模擬啟動失敗：" + ex);
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    UpdateButtons();
            }
        }

        /// <param name="phaseReady">
        /// 繁中服分支（2026-12-19）：開始前已經重新載入場地並進入了 preset.Phase（ReloadZoneBeforeStartAsync），重複上場時不用再準備一次階段。
        /// </param>
        private async Task<bool> PrepareNextStart(SimPresetBase preset, bool retry, bool phaseReady = false)
        {
            var restartNotBefore = _restartNotBefore;
            if (!retry && SimSession.DelayMillisecondsUntil(restartNotBefore) == 0)
                return true;

            var version = Volatile.Read(ref _stopVersion);
            _preparingStart = true;
            try
            {
                UpdateButtons();
                if (retry && !phaseReady && !await _host.ZoneService.PreparePhase(preset.Phase, applyMapEffects: false))
                    return false;

                int delay;
                while ((delay = SimSession.DelayMillisecondsUntil(restartNotBefore)) > 0)
                    await Task.Delay(delay);

                // 停止或离开区域后，取消仍在等待启动的请求。
                return Volatile.Read(ref _stopVersion) == version;
            }
            finally
            {
                _preparingStart = false;
            }
        }

        private void btnEnd_Click(object sender, EventArgs e)
        {
            _host?.LogVerbose("點選 btnEnd");
            // 繁中服分支（2026-12-19）：和快捷控制、/e sim stop、重播視窗共用 StopByUser（停止、需要時重新載入場地）；
            // 這個按鈕原本就中斷連續練習（cancelLoop 預設 true）。
            StopByUser("「停止模擬」按鈕");
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：使用者要求停止模擬（「停止模擬」按鈕、快捷控制、聊天指令 /e sim stop、重播視窗的停止）：
        /// 停止並清理，這一輪要求的話再重新載入場地（<see cref="StopAndRestoreZone"/>）。
        /// 換區域、解除安裝、關防火牆等清理用的停止仍呼叫 <see cref="StopCurrentSession"/>，不重新載入。
        /// </summary>
        /// <param name="cancelLoop">
        /// 繁中服分支（2026-12-19）審查第二輪：要不要中斷連續練習，照各入口原本的做法：「停止模擬」按鈕與重播視窗原本就中斷（true），
        /// 快捷控制與 /e sim stop 原本不中斷（false，剩下的輪數會在之後用快捷控制或 /e sim start 開始時接著跑）。
        /// 第一輪曾統一改成中斷，但那會改變所有預設的行為（重新載入場地只和絕 亞歷山大殲滅戰有關），所以改回原本的做法；要不要統一中斷另外問使用者。
        /// </param>
        internal void StopByUser(string source, bool cancelLoop = true)
        {
            _host?.LogVerbose($"使用者停止模擬（{source}）");
            if (cancelLoop)
                CancelLoop();
            StopAndRestoreZone();
            UpdateButtons();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者要求）：停止並清理後，這一輪要求的話（<see cref="SimSession.ReloadZoneAfterStop"/>）
        /// 重新載入區域並進入預設開始的階段，同「載入區域」按鈕。每一種沒有重新載入的原因都記進日誌。
        /// 8ffaf63 的版本讀的是 SimSession.Preset（介面上的模板，從來不執行），ReloadZoneAfterStop 永遠是 false，所以從來沒有重新載入；
        /// 現在改由會話在清理時從執行實例記下，StopCurrentSession 收進 _pendingZoneReload。
        /// </summary>
        private void StopAndRestoreZone()
        {
            var session = _session;
            StopCurrentSession();
            if (_session != null)
            {
                _host?.LogWarning("模擬的清理還沒完成，這次不重新載入場地；請再停止一次，清理完成後會重新載入。");
                return;
            }

            var pending = TakePendingZoneReload();
            if (pending != null)
            {
                // 繁中服分支（2026-12-19，審查）：停止前沒有會話時，要求是之前換預設（LoadPreset）等清理記下的，介面上可能已經換成別的預設
                // （例如全程打完沒停止就改選單獨的 P3，再下 /e sim stop）。這時載入到介面上的預設，否則會載入到舊預設的階段、和介面不一致；
                // 介面上沒有同區域的預設時這次不載入，把要求放回去留給下一次開始前處理。判斷見 ZoneReloadRules.ChooseStopTarget。
                var requestedBy = pending.Item1;
                var selected = _preset;
                switch (ZoneReloadRules.ChooseStopTarget(session != null, requestedBy.TerritoryId, selected?.TerritoryId))
                {
                    case StopReloadTarget.RequestingPreset:
                        ReloadZoneAfterStop(requestedBy, requestedBy);
                        break;
                    case StopReloadTarget.SelectedPreset:
                        ReloadZoneAfterStop(selected, requestedBy);
                        break;
                    default:
                        Interlocked.CompareExchange(ref _pendingZoneReload, pending, null);
                        _host?.LogWarning($"停止模擬：沒有進行中的模擬，介面上也沒有選同一個區域的預設，這次不重新載入場地（上一輪「{requestedBy.Name}」要求的）；" +
                            "下一次開始模擬前會先重新載入，或" + ZoneReloadHint);
                        break;
                }

                return;
            }

            if (session == null)
                _host?.LogVerbose("停止模擬：沒有進行中的模擬，不需要重新載入場地。");
            else if (!session.ReloadZoneAfterStop)
                _host?.LogVerbose($"停止模擬：預設「{session.Preset.Name}」（{session.Preset.GetType().Name}）這一輪沒有要求重新載入場地。");
        }

        /// <summary>繁中服分支（2026-12-19）：使用者停止後重新載入 preset 的區域並進入它的開始階段（不等完成）；requestedBy 是要求的那一輪的預設（日誌用）。</summary>
        private async void ReloadZoneAfterStop(SimPresetBase preset, SimPresetBase requestedBy)
        {
            try
            {
                await ReloadZoneAsync(preset, "停止後", requestedBy, forStart: false);
            }
            catch (Exception error)
            {
                _host?.LogWarning("停止後重新載入場地失敗：" + error.Message + "。" + ZoneReloadHint);
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者選 B）：上一輪要求停止後重新載入場地、而且還沒做時（一輪結束後沒有先按停止，
        /// 直接按開始、重複上場、連續練習自動開始下一輪、重播開始或跳轉），開始之前先重新載入區域並進入這次要開始的預設的開始階段。
        /// 呼叫端必須在停止舊會話之後、PrepareNextStart 記下停止版本與設定 _preparingStart 之前呼叫，做完再重新讀世界序號：
        /// 重新載入會經過 PluginHost.PrepareEntityWorldChange → StopCurrentSession（停止版本加一，_preparingStart 時還會取消進入階段），
        /// 並讓世界序號加一；順序反過來的話，開始會在 PrepareNextStart 的停止版本檢查或之後的世界序號檢查被默默取消。
        /// Proceed＝可以繼續開始；PhaseReady＝已經重新載入並進入 preset.Phase（不用再準備階段，世界序號要重新讀）。
        /// 沒有要求時直接傳回 (true, false)，行為和原本相同。
        /// </summary>
        private async Task<(bool Proceed, bool PhaseReady)> ReloadZoneBeforeStartAsync(SimPresetBase preset, string purpose)
        {
            var pending = TakePendingZoneReload();
            if (pending == null)
                return (true, false);

            // 繁中服分支（2026-12-19，審查）：結果怎麼對應到要不要開始抽成 ZoneReloadRules.DecideStart（有單元測試）；
            // Skipped（沒有動到區域，原因已經記成警告）照原本的做法開始，Cancelled、Failed 取消這次開始。
            var result = await ReloadZoneAsync(preset, purpose + "前", pending.Item1, forStart: true);
            if (result == ZoneReloadResult.Cancelled)
                _host.LogSim($"重新載入場地期間模擬被停止或換了預設，這次{purpose}取消。");
            else if (result == ZoneReloadResult.Failed)
            {
                CancelLoop();
                _host.LogWarning($"重新載入場地沒有完成，這次{purpose}取消；請按「載入區域」後再開始。");
            }

            return ZoneReloadRules.DecideStart(result);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：取出並清掉還沒做的重新載入要求（要求的那一輪的預設、那一輪開始時的世界序號）；
        /// 之後區域已經重新載入過（世界序號變了）就傳回 null。
        /// </summary>
        private Tuple<SimPresetBase, int> TakePendingZoneReload()
        {
            var pending = Interlocked.Exchange(ref _pendingZoneReload, null);
            if (pending == null || _host == null)
                return null;

            var world = _host.WorldGeneration;
            if (!ZoneReloadRules.IsPendingCurrent(pending.Item2, world))
            {
                _host.LogVerbose(FormattableString.Invariant(
                    $"「{pending.Item1.Name}」要求的重新載入場地已經不需要：之後區域已經重新載入或換過區域（世界序號 {pending.Item2} → {world}）。"));
                return null;
            }

            return pending;
        }

        // 繁中服分支（2026-12-19）：自動重新載入場地的結果 ZoneReloadResult 已移到 ZoneReloadRules.cs（審查建議抽出來做單元測試）。

        private const string ZoneReloadHint = "可以按「載入區域」手動重新載入。";

        /// <summary>
        /// 繁中服分支（2026-12-19）：重新載入 preset 的區域並進入它的開始階段，同「載入區域」按鈕
        /// （ZoneService.TryEnterTerritory 同一個區域也會整個重新載入：副本控制器、版面、天氣、音樂、場地效果都回到初始）。
        /// 期間鎖住區域面板（BindZoneSwitch）並擋住開始模擬。重新載入區域成功後，把「重複上場」的上一場（_lastAttempt）帶到新的世界序號，
        /// 否則 CanRetry 會因為世界序號加一而變灰。沒有重新載入或沒有完成的原因都記成警告，並提示可以按「載入區域」。
        /// </summary>
        /// <param name="when">日誌用的時機，例如「停止後」「開始模擬前」。</param>
        /// <param name="requestedBy">要求重新載入的那一輪的預設（日誌用）。</param>
        /// <param name="forStart">為了開始下一輪而重新載入（期間可以按停止取消這次開始，見 _reloadingForStart）。</param>
        private async Task<ZoneReloadResult> ReloadZoneAsync(SimPresetBase preset, string when, SimPresetBase requestedBy, bool forStart)
        {
            var host = _host;
            if (host == null || host.Disposed || IsDisposed || Disposing)
                return ZoneReloadResult.Skipped;

            try
            {
                if (_reloadingZone)
                {
                    host.LogWarning($"{when}沒有重新載入場地：上一次重新載入還沒完成。{ZoneReloadHint}");
                    return ZoneReloadResult.Skipped;
                }

                if (host.ZoneService?.IsInSimulatedTerritory != true)
                {
                    host.LogWarning($"{when}沒有重新載入場地：目前不在模擬區域。{ZoneReloadHint}");
                    return ZoneReloadResult.Skipped;
                }

                var currentTerritoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();
                if (currentTerritoryId != preset.TerritoryId)
                {
                    host.LogWarning($"{when}沒有重新載入場地：目前區域是 {currentTerritoryId}，預設「{preset.Name}」的區域是 {preset.TerritoryId}。{ZoneReloadHint}");
                    return ZoneReloadResult.Skipped;
                }

                if (host.IsSwitchingTerritory || host.ZoneService.IsApplyingPhase || _tryBeginZoneSwitch?.Invoke() == false)
                {
                    host.LogWarning($"{when}沒有重新載入場地：區域正在切換或階段正在準備。{ZoneReloadHint}");
                    return ZoneReloadResult.Skipped;
                }
            }
            catch (Exception error)
            {
                host.LogWarning($"{when}沒有重新載入場地：檢查目前區域失敗（{error.Message}）。{ZoneReloadHint}");
                return ZoneReloadResult.Skipped;
            }

            // 到這裡主介面的區域面板已經鎖住（有設定 BindZoneSwitch 時），finally 一定要解鎖。
            _reloadingZone = true;
            _reloadingForStart = forStart;
            try
            {
                UpdateButtons();
                var attempt = _lastAttempt;
                var worldBefore = host.WorldGeneration;
                host.LogSim(ReferenceEquals(requestedBy, preset)
                    ? $"{when}重新載入場地，恢復成「{preset.Phase.Name}」開始時的樣子。"
                    : $"{when}重新載入場地（上一輪「{requestedBy.Name}」要求），進入「{preset.Phase.Name}」開始時的樣子。");
                if (!host.ZoneService.TryEnterTerritory(preset.TerritoryId))
                {
                    host.LogWarning($"{when}重新載入區域 {preset.TerritoryId} 失敗。{ZoneReloadHint}");
                    return ZoneReloadResult.Failed;
                }

                var carried = ZoneReloadRules.CarryAttempt(attempt, worldBefore, host.WorldGeneration);
                if (!Nullable.Equals(carried, attempt))
                    _lastAttempt = carried;

                // 重新載入本身會經過 StopCurrentSession（停止版本加一），所以在這之後才記下停止版本。
                var version = Volatile.Read(ref _stopVersion);
                if (!await host.ZoneService.EnterPhase(preset.Phase))
                {
                    host.LogWarning($"{when}重新載入區域後，進入階段「{preset.Phase.Name}」沒有完成（可能被換區域、換階段或「載入區域」取消）。{ZoneReloadHint}");
                    return ZoneReloadResult.Failed;
                }

                return Volatile.Read(ref _stopVersion) == version ? ZoneReloadResult.Reloaded : ZoneReloadResult.Cancelled;
            }
            catch (Exception error)
            {
                host.LogWarning($"{when}重新載入場地失敗：{error.Message}。{ZoneReloadHint}");
                return ZoneReloadResult.Failed;
            }
            finally
            {
                _reloadingZone = false;
                _reloadingForStart = false;
                try
                {
                    _endZoneSwitch?.Invoke();
                }
                catch (Exception error)
                {
                    host.LogWarning("重新載入場地後更新介面失敗：" + error.Message);
                }

                if (!IsDisposed && !Disposing)
                    UpdateButtons();
            }
        }

        internal void StopCurrentSession()
        {
            var session = _session;
            try
            {
                Interlocked.Increment(ref _stopVersion);
                if (_preparingStart)
                    _host.ZoneService.CancelPendingPhase();

                session?.Dispose();
            }
            finally
            {
                if (session != null)
                    _restartNotBefore = Math.Max(_restartNotBefore, session.RestartNotBefore);

                if (_session?.HasPendingCleanup == true)
                    _host?.LogError("模擬實體或場地尚未完全清理，已保留會話。請再次點選“停止”重試；清理完成前不能開始新模擬。");
                else
                {
                    _session = null;
                    // 繁中服分支（2026-12-19）：這一輪要求停止後重新載入場地時記下來，由 StopAndRestoreZone（使用者停止）
                    // 或下一輪開始前（ReloadZoneBeforeStartAsync）處理。這個方法本身不重新載入：換區域、解除安裝、關防火牆等清理也呼叫它，
                    // 那些情況區域本來就會換掉（世界序號加一），記下的要求自然失效。
                    if (session?.ReloadZoneAfterStop == true)
                        Volatile.Write(ref _pendingZoneReload, Tuple.Create(session.Preset, session.StartedWorld));
                }

                if (!IsDisposed && !Disposing)
                    UpdateButtons();
            }
        }

        private string GetStartBlockReason()
        {
            if (_host == null || !_host.PluginReady || _host.IsInitializing || _host.Disposed)
                return "外掛尚未就緒，請先完成初始化。";

            if (!_host.GameDataReady || _host.GameDataLoading)
                return "資料尚未載入完成，請稍後開始模擬。";

            // 繁中服分支（2026-12-19）：自動重新載入場地期間（_reloadingZone）也不能開始。
            if (_host.IsSwitchingTerritory || _host.ZoneService.IsApplyingPhase || _preparingStart || _reloadingZone)
                return "區域或模擬正在準備，請等待就緒後再開始。";

            if (!_host.FirewallEnabled)
                return "預設使用網路模擬實體，請先開啟防火牆。";

            return null;
        }

        private void UpdateButtons()
        {
            var hasHost = _host != null;
            var hasPreset = _preset != null;
            var isRunning = _session?.IsRunning == true;
            var hasPendingCleanup = _session?.HasPendingCleanup == true;
            _displayedRunning = isRunning;
            _displayedPendingCleanup = hasPendingCleanup;
            _displayedReadyToStart = GetStartBlockReason() == null;
            _displayedReadyToRetry = CanRetry;

            _host?.LogVerbose($"UpdateButtons: hasHost = {hasHost}, hasPreset = {hasPreset}, isRunning = {isRunning}");
            btnStart.Enabled = hasHost && hasPreset && _preset.IsImplemented && _displayedReadyToStart;
            btnRetry.Enabled = btnStart.Enabled && _displayedReadyToRetry;
            // 繁中服分支（2026-12-19，審查）：開始前重新載入場地期間（_reloadingForStart）也可以按停止取消這次開始，和 _preparingStart 一致；
            // 原本這段期間只能用 /e sim stop 取消。快捷控制的停止跟著這個按鈕。
            btnEnd.Enabled = hasHost && (isRunning || hasPendingCleanup || _preparingStart || _reloadingForStart);
            _btnReplay.Enabled = hasHost && _displayedReadyToStart;
            // 繁中服分支（2026-12-19）：自動重新載入場地時顯示「重新載入場地」。
            lblRunState.Text = !hasPreset ? string.Empty : _reloadingZone ? "重新載入場地" : _preparingStart ? "準備下一輪" :
                isRunning ? "模擬中" : hasPendingCleanup ? (_session.ExerciseCompleted ? "已結束" : "等待清理") : btnStart.Enabled ? "可開始" : "等待就緒";
            lblRunState.ForeColor = _preparingStart || _reloadingZone ? WorkbenchTheme.Muted :
                hasPendingCleanup ? WorkbenchTheme.Yellow :
                isRunning || btnStart.Enabled ? WorkbenchTheme.Accent : WorkbenchTheme.Muted;
            UpdateQuickControls();
        }

        internal void UpdateQuickControls()
        {
            var show = !IsDisposed && !Disposing && _host != null && !_host.Disposed &&
                _host.PluginReady && _host.FirewallEnabled && _host.Configuration.QuickControlsEnabled &&
                _preset?.IsImplemented == true;

            if (!show)
            {
                CloseQuickControls();
                return;
            }

            var canStart = btnStart.Enabled;
            var canRetry = btnRetry.Enabled;
            var canStop = btnEnd.Enabled;
            var session = _session;
            var preset = _preset;
            var running = session?.IsRunning == true;
            var paused = running && session.IsPaused;
            var run = running ? session.QuickRun : null;
            var phase = run?.QuickPhase;
            var status = run == null ? (preset.DemoSelected ? "示範模式" : lblRunState.Text) : QuickProgress.Label(
                phase == null ? run.Phase.Name : $"P{phase.Phase}",
                phase == null ? run.Now : run.Scheduler.ElapsedSeconds - phase.Origin);
            var actions = new List<(string Label, Action Run)>();
            Action Guard(Action command) => () => PostQuickControlAction(() =>
            {
                if (session == _session && preset == _preset && running == (_session?.IsRunning == true)
                    && !_preparingStart && !_reloadingZone && !_readingReplay && !_startingReplay)
                    command();
            });
            var primary = Guard(() =>
            {
                if (!running) StartCurrentSession();
                else if (paused) session.Resume();
                else session.Pause();
            });

            Control Option(string name) => preset.AllOptions.FirstOrDefault(o => o.PropertyName == name)?.Control;
            void AddJump(string label, ComboBox box, int index)
            {
                Action jump = null;
                if (box == null || index < 0 || index >= box.Items.Count) return;
                if (canRetry)
                    jump = Guard(() =>
                    {
                        if (!CanRetry || GetStartBlockReason() != null || box.IsDisposed || run.QuickPhase != phase) return;
                        box.SelectedIndex = index;
                        RetryCurrentSession();
                    });
                actions.Add((label, jump));
            }

            if (run != null && session.Replay == null && !_lastWasReplay)
            {
                var stages = Option("StartPhase") as ComboBox;
                var sections = Option("StartSection") as ComboBox;
                if (stages != null && phase != null)
                {
                    AddJump($"從 P{phase.Phase} 重來", stages, phase.Phase - 1);
                    AddJump("上一階段", stages, phase.Phase - 2);
                    AddJump("下一階段", stages, phase.Phase);
                }
                else if (sections != null && run.QuickSection is int index && index >= 0)
                {
                    AddJump("從本階段重來", sections, 0);
                    if (index > 1 && index < sections.Items.Count)
                        AddJump($"上一個機制　{sections.Items[index - 1].ToString().Trim()}", sections, index - 1);
                    if (index + 1 < sections.Items.Count)
                        AddJump($"下一個機制　{sections.Items[index + 1].ToString().Trim()}", sections, index + 1);
                }
                else if (stages == null)
                    actions.Add(("重來本練習", canRetry ? Guard(RetryCurrentSession) : null));
            }
            if (canStop)
                actions.Add((Option("DemoMode") is CheckBox ? "停止後可切換示範或回看陣亡" : "停止後可回看陣亡", null));
            else if (Option("DemoMode") is CheckBox demo)
                actions.Add((demo.Checked ? "關閉示範模式" : "開啟示範模式", demo.Enabled
                    ? Guard(() => { if (!demo.IsDisposed && demo.Enabled) demo.Checked = !demo.Checked; }) : null));
            if (!canStop) actions.Add(("回看上次陣亡（前 10 秒）", canStart
                ? Guard(() => ShowReplayList(lastDeath: true)) : null));
            var menu = actions.ToArray();
            Action<QuickControlForm> update = form => form.UpdateState(running || canStart, canRetry, canStop,
                running && !paused, paused, _lastWasReplay, status, primary, menu);
            if (_quickControls?.TryPost(update) == true)
                return;

            var host = _host;
            var location = host.Configuration.QuickControlsLocation;
            _quickControls = FormEx.ShowOnSta(() =>
            {
                var form = new QuickControlForm(
                    () => PostQuickControlAction(RetryCurrentSession),
                    // 繁中服分支（2026-12-19）：快捷控制的停止是使用者的停止（StopByUser：需要時重新載入場地）。
                    // 審查第二輪：和原本一樣不中斷連續練習（原本這裡只呼叫 StopCurrentSession）。
                    () => PostQuickControlAction(() => StopByUser("快捷控制", cancelLoop: false)),
                    job => PostQuickControlAction(() =>
                    {
                        var player = host.EntityProvider.GetMyself()
                            ?? throw new InvalidOperationException("無法獲取玩家實體，不能切換職業。");
                        if (player.Job != job)
                            host.ChangeSimPlayerJob(job, player.Level);
                    }))
                {
                    IsGameForeground = () => host.IsGameForeground
                };
                if (location.HasValue)
                    form.RestoreLocation(location.Value);
                form.LocationCommitted += host.SaveQuickControlsLocation;
                return form;
            }, error => host.LogError("快捷控制視窗出錯：" + error.Message), update);
        }

        internal void CloseQuickControls()
        {
            _quickControls?.Dispose();
            _quickControls = null;
        }

        private void PostQuickControlAction(Action action)
        {
            if (IsDisposed || Disposing || _host.Disposed || !IsHandleCreated)
                return;

            BeginInvoke((Action)(() =>
            {
                if (IsDisposed || Disposing || _host.Disposed)
                    return;
                try { action(); }
                catch (Exception error) { _host.LogWarning("執行快捷控制失敗：" + error.Message); }
            }));
        }
    }
}
