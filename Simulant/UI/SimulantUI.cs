#pragma warning disable IDE1006
using Simulant.Core;
using Simulant.Core.Changelog;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.System.Framework;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.UI
{
    public partial class SimulantUI : UserControlEx
    {
        private readonly PluginHost _host;
        private ToolStripMenuItem _addEntityMenuItem;
        private ToolStripMenuItem _debugMenuItem;
        private ToolStripMenuItem _actionResourceMenuItem;
        private FormEx.StaWindow<ActionListForm> _actionListForm;
        private ToolStripMenuItem _exdResourceMenuItem;
        private FormEx.StaWindow<ExdBrowserForm> _exdBrowserForm;
        private FormEx.StaWindow<EnvironmentEditorForm> _environmentEditorForm;
        private FormEx.StaWindow<GreenScreenForm> _greenScreenForm;
        private Form _resizeHost;
        // 繁中服分支（版本更新說明）：第一次使用新版時的彈出視窗、更新紀錄頁面。
        private WhatsNewForm _whatsNewForm;
        private ChangelogForm _changelogForm;
        private bool _whatsNewChecked;
        private bool _resizeLayoutSuspended;

        public SimulantUI()
        {
            InitializeComponent();
            // 繁中服分支：在標題旁顯示繁中版編號，方便分辨載入的是不是繁中版。
            lblBrandEnglish.Text = "SIMULANT · 繁中版 " + TcBuild.Label(typeof(SimulantUI).Assembly.GetName().Version) + " " + TcBuild.Build;
            // 繁中服分支：精簡主視窗的按鈕（見 SimulantUI.Compact.cs）。
            ApplyCompactLayout();
            // 繁中服分支新增：執行日誌摺起來時調整上下分隔位置（見 SimulantUI.LogCollapse.cs）。
            ApplyLogCollapse();
            // 繁中服分支（2026-12-15）：場地與測試項目按住 Alt 才列出（見 SimulantUI.PhaseList.cs）。
            BindPhaseListFilter();
            // 繁中服分支：主面板共用副本背景，介面建好後只綁定一次。
            BindDutyBackground();
            UpdateFirewallButton(false);
        }

        internal SimulantUI(PluginHost host) : this()
        {
            _host = host;
            ConfigureMainMenu();
            BindGroundTeleport();
            var actionRequestTimer = new Timer(components) { Interval = 20 };
            actionRequestTimer.Tick += (_, __) => _host.PollActionRequests();
            // 繁中服分支：倒數共用原有的介面更新週期，沒有倒數時不檢查視窗或建立計時器。
            actionRequestTimer.Tick += (_, __) => UpdateCountdown();
            actionRequestTimer.Start();
            var toolTip = new ToolTip(components);
            toolTip.SetToolTip(btnInitPlugin, "外掛會自動連線遊戲。需要重試時，請先關閉防火牆並完成清理。");
            toolTip.SetToolTip(lblSpawnPoint, "候選來自遊戲當前所在的地圖，第一項為推薦出生點。");
            logView.Bind(_host); // would RefreshLogView
            // 繁中服分支新增（錯誤回報）：執行日誌的右鍵選單也能開回報視窗。
            logView.BugReportRequested += OpenBugReport;
            presetControl.Bind(_host);
            // 繁中服分支（2026-12-19）：模擬面板自動重新載入場地時，和「載入區域」按鈕一樣鎖住區域面板（SimulantUI.Territory.cs）。
            presetControl.BindZoneSwitch(TryBeginAutomaticZoneSwitch, EndAutomaticZoneSwitch);
            UpdateControlStates();
            Disposed += (_, __) => CloseToolWindows();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            AttachResizeHost(FindForm());
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AttachResizeHost(FindForm());
            // 繁中服分支（版本更新說明）：主畫面第一次建立好之後，檢查要不要跳出這一版的更新說明。
            if (_host != null && !_whatsNewChecked)
            {
                _whatsNewChecked = true;
                BeginInvoke((Action)ShowWhatsNewIfNeeded);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            AttachResizeHost(null);
            base.OnHandleDestroyed(e);
        }

        private void AttachResizeHost(Form host)
        {
            if (ReferenceEquals(_resizeHost, host))
                return;

            if (_resizeHost != null)
            {
                _resizeHost.ResizeBegin -= HostResizeBegin;
                _resizeHost.ResizeEnd -= HostResizeEnd;
                ResumeResizeLayout();
            }

            _resizeHost = host;
            if (host != null)
            {
                host.ResizeBegin += HostResizeBegin;
                host.ResizeEnd += HostResizeEnd;
            }
        }

        private void HostResizeBegin(object sender, EventArgs e)
        {
            if (_resizeLayoutSuspended)
                return;

            // The host can keep resizing the tab. Hold the child layout until the final bounds are known.
            _resizeLayoutSuspended = true;
            SuspendLayout();
        }

        private void HostResizeEnd(object sender, EventArgs e)
            => ResumeResizeLayout();

        private void ResumeResizeLayout()
        {
            if (!_resizeLayoutSuspended)
                return;

            _resizeLayoutSuspended = false;
            ResumeLayout(!IsDisposed && !Disposing);
            if (!IsDisposed && !Disposing)
                Invalidate(true);
        }

        private void btnInitPlugin_Click(object sender, EventArgs e)
            => _host.RetryGameConnection();

        private void btnConfiguration_Click(object sender, EventArgs e)
        {
            using (var form = new ConfigurationForm(_host))
                form.ShowDialog(this);
        }

        /// <summary>開啟錯誤回報視窗（繁中服分支新增）。目前的預設與選項在開視窗的這一刻讀取。</summary>
        private static string CurrentChangelogLabel => TcBuild.Label(typeof(SimulantUI).Assembly.GetName().Version);

        /// <summary>繁中服分支（版本更新說明）：目前版本和已看過的不同、而且更新紀錄裡有這一版時，跳出這一版的說明；使用者關掉才記為已看過。</summary>
        private void ShowWhatsNewIfNeeded()
        {
            try
            {
                if (IsDisposed || _host.Disposed)
                    return;
                var label = CurrentChangelogLabel;
                var document = ChangelogResource.Load();
                if (!ChangelogDocument.ShouldShowPopup(_host.Configuration.LastSeenChangelog, label, document))
                    return;

                var form = new WhatsNewForm(label, document.Find(label), OpenChangelog);
                form.FormClosed += (_, e) =>
                {
                    _whatsNewForm = null;
                    // 關掉外掛時一起被關掉的不算看過。
                    if (e.CloseReason == CloseReason.UserClosing)
                        _host.SaveLastSeenChangelog(label);
                };
                _whatsNewForm = form;
                form.Show(FindForm());
            }
            catch (Exception error)
            {
                _host.LogWarning("顯示更新說明失敗：" + error.Message);
            }
        }

        /// <summary>繁中服分支（版本更新說明）：更新紀錄頁面；已經開著就帶到前面。</summary>
        internal void OpenChangelog()
        {
            try
            {
                if (_changelogForm != null && !_changelogForm.IsDisposed)
                {
                    if (_changelogForm.WindowState == FormWindowState.Minimized)
                        _changelogForm.WindowState = FormWindowState.Normal;
                    _changelogForm.Activate();
                    return;
                }

                var document = ChangelogResource.Load();
                if (document == null || document.Sections.Count == 0)
                {
                    _host.LogWarning("找不到更新紀錄。");
                    return;
                }

                var form = new ChangelogForm(document, CurrentChangelogLabel);
                form.FormClosed += (_, __) => _changelogForm = null;
                _changelogForm = form;
                form.Show(FindForm());
            }
            catch (Exception error)
            {
                _host.LogWarning("開啟更新紀錄失敗：" + error.Message);
            }
        }

        internal void OpenBugReport()
        {
            using (var form = new BugReportForm(_host, presetControl.DescribeForReport()))
                form.ShowDialog(this);
        }

        private void btnResetPlayerConditions_Click(object sender, EventArgs e)
            => _host.ResetPlayerConditions();

        private void btnMenu_Click(object sender, EventArgs e)
            => btnMenu.ContextMenuStrip.Show(btnMenu, 0, btnMenu.Height);

        private void ConfigureMainMenu()
        {
            var menu = new ContextMenuStripEx(components) { ShowImageMargin = false };
            // 繁中服分支：選單第一項顯示版本，僅供查看。
            menu.Items.Add(new ToolStripMenuItem(TcBuild.Describe(typeof(SimulantUI).Assembly.GetName().Version)) { Enabled = false });
            menu.Items.Add("配置", null, btnConfiguration_Click);
            menu.Items.Add("預覽開場倒數（5 秒）", null, (_, __) => PreviewCountdown());
            // 繁中服分支新增（錯誤回報）：打包日誌、重播檔與目前狀態，方便玩家回報問題。
            menu.Items.Add("回報問題…", null, (_, __) => OpenBugReport());
            var update = new ToolStripMenuItem("更新");
            update.DropDownItems.Add("檢查更新", null, async (_, __) => await _host.Updater.CheckAsync());
            update.DropDownItems.Add("安裝更新", null, async (_, __) => await _host.Updater.InstallAsync());
            var reload = new ToolStripMenuItem("重新載入以完成更新", null, (_, __) => _host.ReloadAfterUpdate());
            update.DropDownItems.Add(reload);
            menu.Opening += (_, __) => reload.Visible = _host.Updater.ReloadPending;
            update.DropDownItems.Add("開啟發布頁面", null, (_, __) => _host.OpenReleasePage());
            // 繁中服分支（版本更新說明）：所有版本的更新內容。
            update.DropDownItems.Add("更新紀錄…", null, (_, __) => OpenChangelog());

            menu.Items.Add(update);
            var debug = new ToolStripMenuItem("除錯功能");
            _addEntityMenuItem = new ToolStripMenuItem("新增實體")
            {
                ToolTipText = "單擊生成網路 NPC 或場景物件；右鍵可生成玩家、使用本地備用方式或清理實體。未開啟開發者模式時，生成實體需要啟用防火牆。"
            };
            _debugMenuItem = new ToolStripMenuItem("除錯")
            {
                ToolTipText = "單擊測試網路 NPC；右鍵選擇網路玩家、小佇列表或本地三實體測試。執行時再次點選停止。"
            };
            debug.DropDownItems.AddRange(new ToolStripItem[]
            {
                _addEntityMenuItem, _debugMenuItem
            });
            var resources = new ToolStripMenuItem("遊戲資源");

            _exdResourceMenuItem = new ToolStripMenuItem("通用 exd", null, (_, __) => OpenExdBrowser());

            resources.DropDownItems.Add(_exdResourceMenuItem);

            _actionResourceMenuItem = new ToolStripMenuItem("Action", null, (_, __) => OpenActionList());

            resources.DropDownItems.Add(_actionResourceMenuItem);
            menu.Items.Add(resources);
            menu.Items.Add("綠幕控制", null, (_, __) => OpenGreenScreen());
            debug.DropDown.ShowItemToolTips = true;
            menu.Items.Add(debug);
            BindDebugMenuItem(menu, _addEntityMenuItem, ConfigureNetworkEntityMenu(), btnAddBNpc_Click);
            BindDebugMenuItem(menu, _debugMenuItem, ConfigureEntityTestMenu(), btnDebug_Click);
            menu.Opening += (_, __) => UpdateControlStates();
            btnMenu.ContextMenuStrip = menu;
        }

        // 菜单项沿用旧按钮的左键操作和右键选项；右键不能同时触发生成或测试。
        private static void BindDebugMenuItem(ContextMenuStrip menu, ToolStripMenuItem item,
            ContextMenuStrip options, EventHandler command)
        {
            var rightClick = false;
            menu.Opening += (_, __) => rightClick = false;
            item.MouseDown += (_, e) => rightClick = e.Button == MouseButtons.Right;

            item.Click += (sender, e) =>
            {
                if (!rightClick)
                    command(sender, e);
            };

            item.MouseUp += (_, e) =>
            {
                if (e.Button != MouseButtons.Right)
                    return;

                var position = Cursor.Position;
                menu.Close();
                options.Show(position);
            };
        }

        /// <summary>繁中服分支新增（更新功能）：正在模擬、重播或準備開始，不適合重新載入外掛。</summary>
        internal bool IsPracticeBusy => _switchingTerritory || presetControl.IsPracticeBusy;

        /// <summary>繁中服分支新增（切換伺服器）：正在模擬、重播、準備開始或換區域，不能換連線的遊戲。</summary>
        internal bool IsSessionActive => _switchingTerritory || presetControl.IsSessionActive;

        internal void StopCurrentSession()
            => presetControl.StopCurrentSession();

        internal void ReceiveSimulationCommand(string command)
        {
            System.Action action;
            switch (command?.Trim().ToLowerInvariant())
            {
                case "logout":
                    action = () => Framework.Instance.UIModule.AgentModule.Lobby.LogoutCallbackInterface.OnLogout();
                    break;
                case "start":
                    action = presetControl.StartCurrentSession;
                    break;
                case "stop":
                    // 繁中服分支（2026-12-19）：聊天指令的停止是使用者的停止，和「停止模擬」按鈕一樣需要時重新載入場地；
                    // 換區域、解除安裝、關防火牆等清理仍用 StopCurrentSession（不重新載入）。
                    // 審查第二輪：和原本一樣不中斷連續練習（原本這裡只呼叫 StopCurrentSession）。
                    action = () => presetControl.StopByUser("聊天指令 /e sim stop", cancelLoop: false);
                    break;
                case "retry":
                    action = presetControl.RetryCurrentSession;
                    break;
                case "fix":
                    action = _host.ResetPlayerConditions;
                    break;
                case "a":
                case "action":
                    action = OpenActionList;
                    break;
                case "exd":
                    action = OpenExdBrowser;
                    break;
                case "env":
                    action = OpenEnvironmentEditor;
                    break;
                default:
                    var arguments = command?.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (arguments?.Length != 2 || !Enum.TryParse<Job>(arguments[0], true, out var job) ||
                        !string.Equals(arguments[0], job.ToString(), StringComparison.OrdinalIgnoreCase))
                        return;

                    action = () =>
                    {
                        if (!byte.TryParse(arguments[1], out var level))
                            throw new InvalidOperationException("職業切換命令需要有效的等級，例如 /e sim pld 100。");

                        _host.ChangeSimPlayerJob(job, level);
                    };
                    break;
            }

            if (IsDisposed || Disposing || _host.Disposed || !IsHandleCreated)
                return;

            // 日志线程只投递命令，与按钮操作共用界面线程，串行完成停止和重开。
            BeginInvoke(new System.Action(() =>
            {
                if (IsDisposed || Disposing || _host.Disposed)
                    return;

                try
                {
                    action();
                }
                catch (Exception error)
                {
                    _host.LogError("執行模擬命令失敗：" + error);
                }
            }));
        }

        internal void OnEntityWorldChanged()
        {
            if (IsDisposed || Disposing || _host.Disposed)
                return;

            if (InvokeRequired)
            {
                if (IsHandleCreated)
                    BeginInvoke(new System.Action(OnEntityWorldChanged));

                return;
            }

            StopCurrentSession();
            _host.StopDebugEntities();
            _host.CompleteEntityWorldChange();
            _environmentEditorForm?.TryPost(form => form.RefreshStudioState());
            UpdateControlStates();
        }

        internal void UpdateControlStates()
        {
            if (IsDisposed || Disposing || _host.Disposed)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new System.Action(UpdateControlStates));
                return;
            }

            var gameDataReady = GameDataAvailable;
            if (gameDataReady)
                RestoreTerritorySelection();

            var pluginReady = _host.PluginReady && !_host.IsInitializing;
            var firewallEnabled = _host.FirewallEnabled;
            var firewallReady = pluginReady && firewallEnabled;
            var firewallPending = _host.FirewallService?.HasPendingCleanup == true || _host.ZoneService?.HasOfflinePractice == true;
            lblConnection.ForeColor = pluginReady ? WorkbenchTheme.Accent : WorkbenchTheme.Muted;

            // 连接中或仍需清理防火墙时禁用手动重试。
            btnInitPlugin.Enabled = !_host.IsInitializing && !_switchingTerritory && !firewallPending;
            // 繁中服分支：「重試連線」併進連線狀態，可以重試時狀態後面加「↻」（SimulantUI.Compact.cs）。
            UpdateConnectionChip(_host.IsInitializing ? "正在連線" : pluginReady
                ? Core.GameClientNotice.ConnectedState(_host.GameClientCount, _host.ConnectedClientName) : "未連線");

            // 游戏数据加载完：允许选地图、输入区域 ID、选择阶段
            btnSelectTerritory.Enabled = gameDataReady && !_switchingTerritory;
            lblTerritoryId.Enabled = gameDataReady;
            numTerritoryId.Enabled = gameDataReady && !_switchingTerritory;
            lblTerritory.Enabled = gameDataReady;
            cbxPhase.Enabled = gameDataReady && !_switchingTerritory;

            // 插件初始化完成：允许防火墙和调试
            chkToggleFirewall.Enabled = !_host.IsInitializing && !_switchingTerritory && (pluginReady || firewallPending);
            // 保留清理入口，状态文字以防火墙实际启用状态为准。
            SetFirewallToggleChecked(firewallPending);
            UpdateFirewallButton(firewallEnabled);
            _debugMenuItem.Enabled = _host.CanRunDebug || _host.DebugTest?.HasPendingEntityTestCleanup == true;
            _addEntityMenuItem.Enabled = _host.CanRunDebug || _host.HasPendingDebugEntityCleanup;
            _actionResourceMenuItem.Enabled = gameDataReady;
            _exdResourceMenuItem.Enabled = gameDataReady;

            // 防火墙开启：允许加载区域、退出模拟
            btnSimEnter.Enabled = firewallReady && !_switchingTerritory;
            btnSimExit.Enabled = firewallReady && !_switchingTerritory;
            UpdateSpawnPointPicker(firewallReady && gameDataReady, !_switchingTerritory);
            presetControl.UpdateQuickControls();
        }

        #region Firewall
        private bool _updatingFirewallToggle;

        private async void chkToggleFirewall_CheckedChanged(object sender, EventArgs e)
        {
            if (_updatingFirewallToggle)
                return;

            if (chkToggleFirewall.Checked)
            {
                await TryEnableFirewallAsync();
            }
            else
            {
                TryDisableFirewall();
            }
        }

        private async Task TryEnableFirewallAsync()
        {
            var firewall = _host.FirewallService;
            var zone = _host.ZoneService;
            var fromTitle = false;
            try
            {
                if (zone.IsAtTitle())
                {
                    var connection = GameInterop.Connection;
                    _switchingTerritory = true;
                    try
                    {
                        UpdateControlStates();
                        if (await zone.CanEnterOfflinePracticeFromTitleAsync(connection))
                        {
                            var choice = MessageBox.Show(this,
                                "讀入最近儲存的角色配置？\n選擇「否」將繼續使用虛擬角色自己的配置。",
                                "進入離線練習", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                            if (choice == DialogResult.Cancel || connection != GameInterop.Connection)
                                return;

                            fromTitle = true;
                            _host.LogSim("正在從標題介面進入離線練習……");
                            if (!await zone.EnterOfflinePracticeAsync(choice == DialogResult.Yes))
                                return;
                        }
                    }
                    finally
                    {
                        _switchingTerritory = false;
                    }
                }

                // 進入模擬前再核對一次客戶端版本（連線當下可能還沒登入角色）。
                _host.RunClientSelfCheck();
                firewall.Enable();
                _host.LogSim("防火牆已成功開啟。");
            }
            catch (Exception ex)
            {
                _host.LogError("防火牆開啟失敗：" + ex.Message);
                if (fromTitle && zone.HasOfflinePractice)
                {
                    try
                    {
                        firewall.Disable();
                    }
                    catch (Exception cleanupError)
                    {
                        _host.LogError("離線進場失敗後未能返回標題，請重試關閉防火牆：" + cleanupError.Message);
                    }
                }
            }
            finally
            {
                UpdateControlStates();
            }
        }

        private void TryDisableFirewall()
        {
            void TryCleanup(string description, System.Action cleanup)
            {
                try
                {
                    cleanup();
                }
                catch (Exception ex)
                {
                    _host.LogWarning(description + "：" + ex.Message + "；繼續退出模擬並關閉防火牆。");
                }
            }

            try
            {
                TryCleanup("取消階段等待失敗", _host.ZoneService.CancelPendingPhase);
                TryCleanup("停止模擬失敗", StopCurrentSession);
                TryCleanup("停止除錯失敗", _host.StopDebugEntities);
                TryCleanup("恢復小隊失敗", () => _host.PartyService?.RestoreAll());
                TryCleanup("回收模擬實體失敗", _host.EntitySpawner.Clear);

                _host.FirewallService.Disable();
                _host.LogSim("防火牆已成功關閉。");
                SetFirewallToggleChecked(false);
                ShowZoneDisconnectNotice();
            }
            catch (Exception ex)
            {
                if (_host.FirewallService.TryResetExitedProcess())
                    _host.LogWarning("關閉防火牆的清理失敗，但原繫結的 FF14 程序已退出，防火牆已重置：" + ex.Message);
                else
                    _host.LogError("防火牆關閉失敗：" + ex.Message);
                SetFirewallToggleChecked(_host.FirewallService.HasPendingCleanup);
            }
            finally
            {
                UpdateControlStates();
            }
        }

        private void ShowZoneDisconnectNotice()
        {
            try
            {
                // 已回到大厅时 ZoneClient 也为空，只提示仍留在游戏里的角色。
                if (_host.EntityProvider.GetMyself() == null)
                    return;

                var network = Framework.Instance.NetworkModuleProxy.NetworkModule;
                if (network.ZoneClient.Get().IsZero())
                {
                    new TraySliderForm("伺服器連線斷開",
                        "當前已處於離線狀態，但防火牆攔截了返回標題介面，角色仍可保留在遊戲中。\n\n" +
                        "離線的原因可能是網路波動、伺服器關閉、外掛故障等。\n\n" +
                        "你可以嘗試重新開啟防火牆使用模擬功能；如果要恢復聯網，請關閉防火牆並返回角色介面，或重啟遊戲。", "確認")
                        .Show(FindForm());
                }
            }
            catch (Exception error)
            {
                _host.LogWarning("顯示區域連線提示失敗：" + error.Message);
            }
        }

        private void SetFirewallToggleChecked(bool value)
        {
            _updatingFirewallToggle = true;
            chkToggleFirewall.Checked = value;
            _updatingFirewallToggle = false;
        }

        private void UpdateFirewallButton(bool enabled)
        {
            // 繁中服分支（2026-12-13）：防火牆改成小開關（SimulantUI.Compact.cs），文字縮短、開啟時用強調色，未開啟仍是紅字。
            chkToggleFirewall.Text = enabled ? "防火牆 已開" : "防火牆 未開";
            chkToggleFirewall.BackColor = WorkbenchTheme.Surface;
            chkToggleFirewall.ForeColor = enabled ? WorkbenchTheme.Accent : WorkbenchTheme.PaleRed;
        }

        #endregion Firewall
        private bool GameDataAvailable => _host.GameDataReady && !_host.GameDataLoading;

        private void OpenActionList()
            => ShowResourceWindow(ref _actionListForm, () => new ActionListForm(_host));

        private void OpenExdBrowser()
            => ShowResourceWindow(ref _exdBrowserForm, () => new ExdBrowserForm());

        private void OpenGreenScreen()
            => ShowToolWindow(ref _greenScreenForm, () => new GreenScreenForm(_host));

        private void ShowResourceWindow<T>(ref FormEx.StaWindow<T> window, Func<T> create) where T : FormEx
        {
            if (!GameDataAvailable)
            {
                _host.LogWarning("遊戲資料尚未就緒，請等待載入完成後再開啟檢索視窗。");
                return;
            }

            ShowToolWindow(ref window, create);
        }

        private void btnEnvironment_Click(object sender, EventArgs e) => OpenEnvironmentEditor();

        private void OpenEnvironmentEditor()
        {
            if (_host != null)
                ShowToolWindow(ref _environmentEditorForm, () => new EnvironmentEditorForm(_host));
        }

        private void ShowToolWindow<T>(ref FormEx.StaWindow<T> window, Func<T> create) where T : FormEx
        {
            if (window?.TryPost(form => form.ShowInForeground()) != true)
            {
                window = FormEx.ShowOnSta(() =>
                {
                    var form = create();
                    form.ShowInTaskbar = true;
                    return form;
                }, error => _host.LogError("工具視窗出錯：" + error.Message));
            }
        }

        internal void CloseToolWindows()
        {
            List<Exception> failures = null;
            TryClose(() => _actionListForm?.Dispose());
            TryClose(() => _exdBrowserForm?.Dispose());
            TryClose(() => _environmentEditorForm?.Dispose());
            TryClose(() => _greenScreenForm?.Dispose());
            // 繁中服分支（版本更新說明）。
            TryClose(() => _whatsNewForm?.Dispose());
            TryClose(() => _changelogForm?.Dispose());
            TryClose(presetControl.CloseQuickControls);
            TryClose(CloseCountdown);

            if (failures != null)
                throw new AggregateException(failures);

            void TryClose(System.Action close)
            {
                try { close(); }
                catch (Exception error) { (failures ?? (failures = new List<Exception>())).Add(error); }
            }
        }

        internal void RefreshLogView()
            => logView.RefreshLogView();

        private async void btnDebug_Click(object sender, EventArgs e)
            => await RunEntityTest((ModifierKeys & Keys.Shift) != 0
                ? Test.EntityTestKind.LocalEntities : Test.EntityTestKind.NetworkNpc);

        private ContextMenuStrip ConfigureEntityTestMenu()
        {
            var menu = new ContextMenuStripEx(components);
            menu.Items.Add("網路 NPC 測試", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkNpc));
            menu.Items.Add("網路玩家測試（職業套裝與複製外觀）", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkPlayer));
            menu.Items.Add("小佇列表測試（血量、狀態與仇恨）", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.NetworkParty));
            menu.Items.Add("本地三實體測試", null, async (_, __) => await RunEntityTest(Test.EntityTestKind.LocalEntities));
            return menu;
        }

        private async Task RunEntityTest(Test.EntityTestKind kind)
        {
            try
            {
                await _host.DebugTest.Run(kind);
            }
            catch (Exception ex)
            {
                _host.LogError("測試執行出現異常：" + ex);
            }
        }

        string _addBNpcInputCache = null;
        private void btnAddBNpc_Click(object sender, EventArgs e)
            => SpawnManualEntity(false);

        private void SpawnManualEntity(bool local)
        {
            if (!_host.PluginReady || _host.IsInitializing)
            {
                _host.LogWarning("外掛尚未完成初始化；如有未回收實體，請右鍵選擇清理後再重試初始化。");
                return;
            }

            try
            {
                _host.EnsureDebugAllowed();
                string result;

                using (var form = new SimpleInputForm(
                    "輸入實體資料",

                    "BattleNpc:\n　引數 1：BaseID (uint)\n　　對於 BNpc 應為 1-999999\n　引數 2（可選）：NameID (uint)\n　引數 3（可選）：等級 (byte)\n\n" +
                    "EventObject: \n　引數 1：BaseID (uint)\n　　對於 EObj 應為 2000001-2999999\n　引數 2（可選）：當前動畫狀態 (ushort)\n　　預設 1，通常為 2^n\n　引數 3（可選）：EObj 實體表索引\n　　預設 39，僅允許 0-39，重複時會覆蓋已有實體",

                    _addBNpcInputCache ?? "17839, 13561, 100"))
                {
                    result = form.GetInput();
                }

                if (result == null)
                    return;

                _addBNpcInputCache = result;

                var (baseId, a2, a3) = result.ParseArgs<uint, uint?, uint?>((1, null), (2, null));

                if (baseId > 0 && baseId < 1000000) // BattleNpc
                {
                    var nameId = a2 ?? 0;
                    var level = checked((byte)(a3 ?? 1));

                    if (local)
                    {
                        var me = _host.EntityProvider.GetMyself() ?? throw new InvalidOperationException("當前無法獲取玩家實體。");
                        var bnpc = _host.DebugEntities.SpawnBNpc(baseId, nameId, level);
                        bnpc.Pos3D = me.Pos3D;
                        bnpc.Heading = me.Heading;
                        bnpc.SetReadyToDraw();
                        bnpc.EnableDraw();

                        _host.LogSim($"已生成 BNpc: ID={bnpc.Id:X8}, BaseID={baseId}, NameID={nameId}, Index={bnpc.Entity.Identity.Slot}, Ptr={bnpc.Address.Hex()}");
                    }
                    else
                    {
                        var me = GetManualSpawnSource();
                        _host.DebugEntities.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                        {
                            BNpcBaseId = baseId,
                            BNpcNameId = nameId,
                            Level = level,
                            Pos = me.Pos3D,
                            Heading = me.Heading
                        }, LogManualNetworkEntity);
                    }
                }

                else if (baseId > 2000000 && baseId < 3000000) // EventObject
                {
                    var timelineState = checked((ushort)(a2 ?? 1));
                    var objectIndex = checked((byte)(a3 ?? 39));

                    var me = _host.EntityProvider.GetMyself() ?? throw new InvalidOperationException("當前無法獲取玩家實體。");
                    var data = new EventObjectSpawnSpec
                    {
                        Index = objectIndex,
                        BaseId = baseId,
                        Pos = me.Pos3D,
                        Heading = me.Heading,
                        SharedTimelineState = timelineState,
                    };
                    var eobj = _host.DebugEntities.SpawnEObj(data);

                    _host.LogSim($"已生成 EObj: ID={eobj.Id:X8}, BaseID={baseId}, TimelineState={timelineState}, Index={eobj.Identity.Slot} ({data.Index}), Ptr={eobj.Address.Hex()}");
                }
                else
                    throw new ArgumentOutOfRangeException(nameof(baseId), baseId, "BaseID 不屬於 BattleNpc / EventObject 的有效範圍。");
            }
            catch (Exception ex)
            {
                _host.LogError("生成實體失敗：" + ex);
            }
        }
    }
}
#pragma warning restore IDE1006
