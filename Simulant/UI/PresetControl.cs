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
        private int _loopTotal;
        private int _loopRemaining;
        private DateTime? _loopNextAt;
        private const double LoopRestartDelaySeconds = 3;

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
            _loopRemaining = 0;
            _loopNextAt = null;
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
            var shared = _host?.Configuration.SharedOptions;
            _optionEditor.Build(preset.AllOptions, option =>
            {
                // 繁中服分支新增：同一個副本的其他預設選過同一個選項時，優先採用那次的選擇。
                // 這個預設不支援那個值時（例如只開放部分職能），改用它自己記住的值。
                var sharedValue = SharedOptionStore.Find(shared, preset.TerritoryId, option.ShareKey);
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
            _loopTotal = (int)_numRepeat.Value;
            _loopRemaining = _loopTotal - 1;
            _loopNextAt = null;
            if (_loopTotal > 1)
                _host?.LogSim($"連續練習：共 {_loopTotal} 輪，現在是第 1 輪。");
            StartCurrentSession();
        }

        private void CancelLoop()
        {
            _loopRemaining = 0;
            _loopNextAt = null;
        }

        private void TickLoop()
        {
            if (_loopRemaining <= 0 || _preparingStart || _session?.ExerciseCompleted != true)
                return;

            if (_loopNextAt == null)
            {
                _loopNextAt = DateTime.UtcNow.AddSeconds(LoopRestartDelaySeconds);
                return;
            }

            if (DateTime.UtcNow < _loopNextAt.Value)
                return;

            _loopNextAt = null;
            _loopRemaining--;
            _host?.LogSim($"連續練習：開始第 {_loopTotal - _loopRemaining} / {_loopTotal} 輪。");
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
                if (_session != null || !await PrepareNextStart(preset, retry))
                    return;

                if (IsDisposed || Disposing || !ReferenceEquals(_preset, preset) ||
                    _host.WorldGeneration != world || GetStartBlockReason() != null)
                    return;

                _session = preset.CreateSimSession(_host, seed);
                _session.Start();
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

        private async Task<bool> PrepareNextStart(SimPresetBase preset, bool retry)
        {
            var restartNotBefore = _restartNotBefore;
            if (!retry && SimSession.DelayMillisecondsUntil(restartNotBefore) == 0)
                return true;

            var version = Volatile.Read(ref _stopVersion);
            _preparingStart = true;
            try
            {
                UpdateButtons();
                if (retry && !await _host.ZoneService.PreparePhase(preset.Phase, applyMapEffects: false))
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
            CancelLoop();
            StopAndRestoreZone();
            UpdateButtons();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者要求）：使用者按「停止模擬」時，預設要求的話（<see cref="SimPresetBase.ReloadZoneAfterStop"/>）
        /// 在清理完成後重新載入區域並進入預設開始的階段，同「載入區域」按鈕。只用在使用者的停止，開始、重複上場、換預設時不做。
        /// </summary>
        private void StopAndRestoreZone()
        {
            var preset = _session?.Preset;
            StopCurrentSession();
            if (preset != null && _session == null && preset.ReloadZoneAfterStop)
                ReloadZoneAfterStop(preset);
        }

        private async void ReloadZoneAfterStop(SimPresetBase preset)
        {
            try
            {
                if (_host == null || _host.Disposed || !_host.ZoneService.IsInSimulatedTerritory ||
                    GameMain.Instance.CurrentTerritoryTypeId != preset.TerritoryId)
                    return;
                _host.LogSim($"停止後重新載入場地，恢復成「{preset.Phase.Name}」開始時的樣子。");
                if (_host.ZoneService.TryEnterTerritory(preset.TerritoryId))
                    await _host.ZoneService.EnterPhase(preset.Phase);
            }
            catch (Exception error)
            {
                _host?.LogWarning("停止後重新載入場地失敗，可以按「載入區域」手動重新載入：" + error.Message);
            }
            finally
            {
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
                    _session = null;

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

            if (_host.IsSwitchingTerritory || _host.ZoneService.IsApplyingPhase || _preparingStart)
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
            btnEnd.Enabled = hasHost && (isRunning || hasPendingCleanup || _preparingStart);
            _btnReplay.Enabled = hasHost && _displayedReadyToStart;
            lblRunState.Text = !hasPreset ? string.Empty : _preparingStart ? "準備下一輪" :
                isRunning ? "模擬中" : hasPendingCleanup ? "等待清理" : btnStart.Enabled ? "可開始" : "等待就緒";
            lblRunState.ForeColor = _preparingStart ? WorkbenchTheme.Muted :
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
            Action<QuickControlForm> update = form => form.UpdateState(canStart, canRetry, canStop);
            if (_quickControls?.TryPost(update) == true)
                return;

            var host = _host;
            var location = host.Configuration.QuickControlsLocation;
            _quickControls = FormEx.ShowOnSta(() =>
            {
                var form = new QuickControlForm(
                    () => PostQuickControlAction(StartCurrentSession),
                    () => PostQuickControlAction(RetryCurrentSession),
                    () => PostQuickControlAction(StopAndRestoreZone),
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
