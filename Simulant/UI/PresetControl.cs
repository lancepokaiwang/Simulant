using Simulant.Core;
using Simulant.Simulation;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation.Runtime;
using System;
using System.Globalization;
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

        public PresetControl()
        {
            InitializeComponent();
            toolTip.SetToolTip(btnRetry, "清理當前模擬，恢復本階段場地和出生點，使用上一場的種子再次開始。");
            _optionEditor = new OptionEditor(tableOptions, toolTip);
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
            };

            Disposed += (sender, e) =>
            {
                CloseQuickControls();
                StopCurrentSession();
            };
            ClearPreset();
        }

        internal void Bind(PluginHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _sessionStateTimer.Start();
            UpdateButtons();
        }

        internal void LoadPreset(SimPresetBase preset)
        {
            StopCurrentSession();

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
            StopCurrentSession();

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
            _optionEditor.Build(preset.Options, option =>
            {
                var value = saved?.Options.Find(item => item.Name == option.PropertyName);
                if (value == null)
                    return;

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
            => StartCurrentSession();

        private void btnRetry_Click(object sender, EventArgs e)
            => RetryCurrentSession();

        internal async void StartCurrentSession()
            => await StartCurrentSessionAsync(retry: false);

        internal async void RetryCurrentSession()
            => await StartCurrentSessionAsync(retry: true);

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

                // 只在实际启动时读取原生区域编号，状态轮询不访问游戏内存。
                var currentTerritoryId = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get();

                if (currentTerritoryId != preset.TerritoryId)
                {
                    _host.LogWarning($"當前區域為 {currentTerritoryId}，預設需要區域 {preset.TerritoryId}，請先載入對應區域。");
                    return;
                }

                StopCurrentSession();
                if (_session != null || !await PrepareNextStart(preset, retry))
                    return;

                if (IsDisposed || Disposing || !ReferenceEquals(_preset, preset) ||
                    _host.WorldGeneration != world || GetStartBlockReason() != null)
                    return;

                _session = preset.CreateSimSession(_host, seed);
                _session.Start();
                _lastAttempt = (world, _session.RandomSeed);
                _host.LogSim(FormattableString.Invariant($"本場模擬種子：{_session.RandomSeed}"));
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
            StopCurrentSession();
            UpdateButtons();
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
                    () => PostQuickControlAction(StopCurrentSession),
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
