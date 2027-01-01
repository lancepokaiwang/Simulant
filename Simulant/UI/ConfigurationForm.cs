using Simulant.Core;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.UI
{
    internal sealed class ConfigurationForm : FormEx
    {
        private readonly IContainer _components = new Container();
        private readonly PluginHost _host;
        private readonly Configuration _draft;
        private readonly List<SimOptionBase> _partyOptions;
        private readonly List<SimOptionBase> _miscOptions;
        // 讀取格式（客戶端版本）下拉選單：開啟視窗時原本儲存的值、當下顯示的值與偵測結果（繁中服分支新增）。
        private readonly ClientProfileChoice _storedProfile;
        private readonly ClientProfileChoice _shownProfile;
        private readonly ClientProfile _detectedProfile;

        internal ConfigurationForm(PluginHost host)
        {
            _host = host;
            _draft = host.Configuration.Copy();
            Text = "仿生石配置";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Font;

            var tabs = new TabControlEx
            {
                Dock = DockStyle.Fill
            };
            var partyTab = new TabPageEx
            {
                Text = "模擬隊員",
                AutoScroll = true,
                Padding = new Padding(14)
            };
            var table = new TableLayoutPanel();
            var toolTip = new ToolTip(_components)
            {
                AutoPopDelay = 60000,
                ToolTipTitle = "說明",
                ToolTipIcon = ToolTipIcon.Info
            };
            _partyOptions = CreatePartyOptions(_draft.SimulatedParty);
            partyTab.Controls.Add(table);
            new OptionEditor(table, toolTip).Build(_partyOptions);
            tabs.TabPages.Add(partyTab);

            var miscTab = new TabPageEx
            {
                Text = "雜項",
                AutoScroll = true,
                Padding = new Padding(14)
            };
            var miscTable = new TableLayoutPanel();
            var developerMode = new CheckBoxOption(nameof(Configuration.DeveloperMode), "開發者模式", _draft.DeveloperMode,
                "允許在任意地圖啟用防火牆，並在未啟用防火牆時使用除錯功能。");
            _storedProfile = _draft.ClientProfile;
            _detectedProfile = host.PluginReady ? ClientLayout.Detected : null;
            _shownProfile = ClientProfile.Shown(_storedProfile, _detectedProfile);
            var profileNames = new Map<ClientProfileChoice>();
            foreach (var profile in ClientProfile.All)
                profileNames[profile.Choice] = profile.DisplayName;
            var parserLog = new CheckBoxOption(nameof(Configuration.GenerateParserLogs), "解析額外日誌", _draft.GenerateParserLogs,
                "與模擬功能無關，正常使用無需開啟。\n解析實際收到的網路包並按篩選結果生成 ACT 日誌。\n當前支援 ActorControl、ActorControlSelf、ActorControlTarget，對應 FF00-FF02。");
            _miscOptions = new List<SimOptionBase>
            {
                // 繁中服分支新增：在這裡就能切換國際服與繁中服（2026-12-31 使用者要求）。
                new ComboBoxOption<Core.GameServerChoice>(nameof(Configuration.GameServer), "伺服器", _draft.GameServer,
                    new[]
                    {
                        (Core.GameServerChoice.Auto, "自動（跟隨 FFXIV 解析外掛）"),
                        (Core.GameServerChoice.Global, "國際服"),
                        (Core.GameServerChoice.Tc, "繁中服")
                    },
                    "同時開著國際服和繁中服時，在這裡選要連線哪一個，儲存後自動連過去，不用到 ACT 改設定。" +
                    "\n選擇會記住：重新開 ACT 或遊戲之後也會連到選的伺服器；還沒開的話，開啟後自動連過去。" +
                    "\n做法是代替你更改 FFXIV 解析外掛的地區與 PID，所以其他用到解析外掛的功能也會一起換到那個遊戲。" +
                    "\n模擬中或防火牆開著時不會切換，結束後才會。國服請選「自動」。"),
                new ComboBoxOption<ClientProfileChoice>(nameof(Configuration.ClientProfile), "讀取格式（偵測錯誤時才改）", _shownProfile, profileNames,
                    (_detectedProfile != null
                        ? "已自動偵測到：" + _detectedProfile.DisplayName + "。"
                        : "尚未連線遊戲，連線後會自動偵測並選好。") +
                    "\n這裡只決定用哪個版本的格式讀取遊戲資料。要換連線的遊戲，請用上面的「伺服器」；更改「伺服器」時，這一項會改回自動偵測。" +
                    "\n一般不需要更改；只有偵測結果不對時才手動指定。選錯版本會讀到錯誤的資料，嚴重時可能讓遊戲當掉。" +
                    "\n更改並儲存後會自動重新連線。防火牆開著時不會，請先關閉防火牆，再點主畫面上方的連線狀態。"),
                new FilePathOption(nameof(Configuration.FfxivPath), "FFXIV 安裝路徑", _draft.FfxivPath,
                    "FFXIV 客戶端|ffxiv_dx11.exe",
                    "用於在遊戲啟動前預掃 EXE 和讀取遊戲資源。連線時以 FFXIV 解析外掛繫結的客戶端為準。首次成功連線後會自動儲存尚未設定的路徑。"),
                new ComboBoxOption<GameDataLanguage>(nameof(Configuration.GameDataLanguage), "遊戲資料語言", _draft.GameDataLanguage,
                    new[]
                    {
                        (GameDataLanguage.Auto, "自動"),
                        (GameDataLanguage.CHS, "簡體中文（國服）"),
                        (GameDataLanguage.EN, "英語（國際服）"),
                        (GameDataLanguage.CHT, "繁體中文（繁中服）"),
                        (GameDataLanguage.KR, "韓語（韓服）"),
                        (GameDataLanguage.JP, "日語（國際服）"),
                        (GameDataLanguage.DE, "德語（國際服）"),
                        (GameDataLanguage.FR, "法語（國際服）")
                    }, "儲存後重新載入外掛生效。"),
                new CheckBoxOption(nameof(Configuration.CheckUpdatesOnStartup), "啟動時檢查更新", _draft.CheckUpdatesOnStartup,
                    "載入外掛時到繁中版的 GitHub 發布頁面查有沒有新版。有新版只會通知，按「下載並安裝」才會更新。關閉後仍可從「選單 → 更新」手動檢查。"),
                new CheckBoxOption(nameof(Configuration.QuickControlsEnabled), "模擬期間啟用快捷控制懸浮窗", _draft.QuickControlsEnabled,
                    "選中模擬預設並進入副本後，顯示置頂的模擬控制與衝刺、防擊退按鈕。單擊圖示執行操作，按住拖動移動視窗，拖動邊緣調整大小；退出副本後自動關閉。"),
                new CheckBoxOption(nameof(Configuration.CaptureReplayFailures), "機制失誤時截圖（僅存本機）", _draft.CaptureReplayFailures,
                    "僅限一般練習，遊戲在前景時擷取遊戲視窗，可能包含聊天或角色名稱。圖片另存於重播旁的同名資料夾，從重播事件開啟。"),
                new ComboBoxOption<Keys>(nameof(Configuration.GroundTeleportKey), "滑鼠傳送快捷鍵", _draft.GroundTeleportKey,
                    CreateGroundTeleportKeys(), "開啟防火牆後，按鍵傳送到滑鼠指向的地面。"),
                // 繁中服分支：原說明寫「防擊退狀態」，程式只回頭查位置、面向與無敵（防擊退看當下狀態），照程式改寫；並說明是底值。
                new DecimalOption(nameof(Configuration.SimLatency), "模擬判定延遲（秒）", _draft.SimLatency, 1, 0, 2,
                    "判定時採用你這麼久以前的位置、面向與無敵狀態，模擬伺服器提前判定；防擊退與減傷看當下狀態。不影響假隊員、演出和報錯時間。" +
                    "設為 0 完全關閉（也不加網路延遲），下次模擬生效。\n" +
                    "這是底值：開啟「自動加上網路延遲」時，實際值是這個加上量到的網路來回時間。原版建議不低於 0.30 秒。"),
                new CheckBoxOption(nameof(Configuration.AutoNetworkLatency), "自動加上網路延遲", _draft.AutoNetworkLatency,
                    DescribeNetworkLatency(host)),
                new DecimalOption(nameof(Configuration.SlidecastWindow), "本機滑步視窗（秒）", _draft.SlidecastWindow,
                    max: 1, decimalPlaces: 2, hint: "防火牆開啟時，讀條剩餘時間在此範圍內的走動可以保留讀條。設為 0 時，讀條期間的走動都會打斷。"),
                new CheckBoxOption(nameof(Configuration.GenerateActLogs), "生成 ACT 日誌（實驗性）", _draft.GenerateActLogs,
                    "開啟後生成 ACT 及網路日誌，供觸發器等外掛使用，需要 OverlayPlugin。\n" +
                    "開始模擬時會先等 OverlayPlugin 寫出進戰日誌（最多約 2 秒）；等不到時顯示警告，模擬照常開始。"),
                new CheckBoxOption(nameof(Configuration.DeathOnFailure), "失誤致死（絕 光暗未來殲滅戰）", _draft.DeathOnFailure,
                    "開啟：致命失誤時吃到的人與造成失誤的人陣亡；分攤人數不足附加刻印，第二層陣亡；單體類的非致命失誤附加傷害降低。" +
                    "模擬會繼續，全員陣亡才結束，首領的機制不會對陣亡者使用。\n" +
                    "關閉：恢復原作者的行為，致命失誤直接中斷模擬並保留現場。\n" +
                    "儲存後從下一次判定開始生效。"),
                new CheckBoxOption(nameof(Configuration.WriteLogFile), "輸出日誌檔（.log）", _draft.WriteLogFile,
                    "把執行日誌另外寫進外掛 DLL 所在資料夾底下的 " + Core.PluginHost.LogFolderName + " 資料夾，回報問題時可以附上。\n" +
                    "每次啟動外掛一個檔案，只保留最近 20 個；在執行日誌頁按右鍵可以開啟資料夾。\n" +
                    "檔案內容可能包含遊戲安裝路徑，公開分享前請先看過。"),
                parserLog,
                developerMode
            };
            miscTab.Controls.Add(miscTable);
            new OptionEditor(miscTable, toolTip).Build(_miscOptions);
            var filter = new ButtonEx { Text = "篩選", AutoSize = true };
            filter.Click += (_, __) =>
            {
                using (var dialog = new ParserLogFilterForm(_draft))
                    dialog.ShowDialog(this);
            };
            var parserLogRow = miscTable.GetRow(parserLog.Control);
            var parserLogPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Left,
                Margin = Padding.Empty,
                WrapContents = false
            };
            parserLogPanel.Controls.Add(parserLog.Control);
            parserLogPanel.Controls.Add(filter);
            miscTable.Controls.Add(parserLogPanel, 1, parserLogRow);

            var developerCheckBox = (CheckBox)developerMode.Control;
            developerCheckBox.CheckedChanged += (_, __) =>
            {
                if (developerCheckBox.Checked && MessageBox.Show(this,
                    "該選項開啟後不會限制非預期的危險操作，可能會將異常資料傳送至伺服器。",
                    "開啟開發者模式", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    developerCheckBox.Checked = false;
            };
            tabs.TabPages.Add(miscTab);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };
            var cancel = new ButtonEx
            {
                Text = "取消",
                AutoSize = true,
                DialogResult = DialogResult.Cancel
            };
            var save = new ButtonEx
            {
                Text = "儲存",
                Tone = ButtonTone.Primary,
                AutoSize = true
            };
            save.Click += Save;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(tabs);
            Controls.Add(buttons);
            AcceptButton = save;
            CancelButton = cancel;

            Load += (_, __) =>
            {
                // 按实际字体测量路径和两个选项页，切换标签时保持窗口大小。
                foreach (var path in _miscOptions.OfType<FilePathOption>())
                    path.FitPathWidth();
                foreach (var combo in miscTable.Controls.OfType<ComboBoxEx>())
                    combo.Width = combo.PreferredFieldWidth;
                var pages = tabs.TabPages.Cast<TabPage>()
                    .Select(page => page.Controls[0].GetPreferredSize(Size.Empty) + page.Padding.Size).ToArray();
                var tabFrame = tabs.Size - tabs.DisplayRectangle.Size;
                var footer = buttons.GetPreferredSize(Size.Empty);
                var desired = SizeFromClientSize(new Size(
                    Math.Max(pages.Max(page => page.Width) + tabFrame.Width, footer.Width),
                    pages.Max(page => page.Height) + tabFrame.Height + footer.Height));
                var area = Screen.FromControl(Owner ?? this).WorkingArea;
                Size = new Size(Math.Min(desired.Width, area.Width), Math.Min(desired.Height, area.Height));
                CenterToParent();
            };
        }

        /// <summary>「自動加上網路延遲」的說明：目前量到的值與實際採用的秒數（繁中服分支新增）。</summary>
        private static string DescribeNetworkLatency(Core.PluginHost host)
        {
            var config = host.Configuration;
            var roundTrip = Core.Latency.LatencyMath.Normalize(config.LastRoundTripMs);
            var measured = roundTrip == null
                ? "還沒量到過網路來回時間。"
                : (host.RoundTripMeasuredThisRun ? "這次量到" : "上次量到（這次還沒量完）") + $"的網路來回時間是 {roundTrip} 毫秒。";
            var effective = roundTrip == null || config.SimLatency <= 0
                ? ""
                : FormattableString.Invariant(
                    $"\n{(config.AutoNetworkLatency ? "目前" : "開啟時")}判定延遲＝{config.SimLatency:0.00}＋{roundTrip.Value / 1000.0:0.000}＝{Core.Latency.LatencyMath.Effective(config.SimLatency, true, roundTrip):0.000} 秒（上限 1 秒）") +
                (config.AutoNetworkLatency ? "。" : FormattableString.Invariant($"；目前關閉，判定延遲 {config.SimLatency:0.00} 秒。"));
            return "連上遊戲後從心跳封包量一次網路來回時間（約 1～3 分鐘，取最小值），加到模擬判定延遲上；儲存後下一次模擬生效。\n" +
                measured + effective + "\n關閉時只用模擬判定延遲，和以前相同。";
        }

        private static List<SimOptionBase> CreatePartyOptions(SimActorBehaviorOptions value) => new List<SimOptionBase>
        {
            new LabelOption("用於所有預設的模擬隊員，不接管自己的角色。\r\n儲存後從下一次模擬開始生效。"),
            new CheckBoxOption(nameof(value.AttackTarget), "保持攻擊 Boss", value.AttackTarget, "僅作為演出效果"),
            new DecimalOption(nameof(value.IdleRadius), "空閒走動半徑範圍（米）", value.IdleRadius, 3, 0, 1,
                "沒有機制站位約束時，原地小範圍隨機走動的半徑，僅作為演出效果。\n戰鬥中只有遠程物理職業會走動；首領不可選中或沒有目標時全員都會"),
            new DecimalOption(nameof(value.RouteAngleDegrees), "繞路角度範圍（°）", value.RouteAngleDegrees, 90, 0, 0,
                "時間允許時，走位過程中隨機加入的小幅轉折，僅作為演出效果"),
            new CheckBoxOption(nameof(value.DelayArrival), "延遲到達安全位置", value.DelayArrival,
                "防止模擬實體過早到達正確位置，干擾判斷機制"),
        };

        private static (Keys Value, string Label)[] CreateGroundTeleportKeys()
        {
            var keys = new List<(Keys Value, string Label)>
            {
                (Keys.None, "禁用"),
                (Keys.OemSemicolon, "分號（;）"),
                (Keys.Oemtilde, "`"),
                (Keys.OemMinus, "-"),
                (Keys.Oemplus, "="),
                (Keys.OemOpenBrackets, "["),
                (Keys.OemCloseBrackets, "]"),
                (Keys.OemPipe, "\\"),
                (Keys.OemQuotes, "'"),
                (Keys.Oemcomma, ","),
                (Keys.OemPeriod, "."),
                (Keys.OemQuestion, "/")
            };
            var converter = new KeysConverter();
            foreach (var key in Enum.GetValues(typeof(Keys)).Cast<Keys>().Distinct())
            {
                if (key >= Keys.D0 && key <= Keys.D9 || key >= Keys.A && key <= Keys.Z ||
                    key >= Keys.NumPad0 && key <= Keys.F12)
                    keys.Add((key, converter.ConvertToString(key)));
            }
            return keys.ToArray();
        }

        private void Save(object sender, EventArgs e)
        {
            try
            {
                foreach (var option in _partyOptions)
                    option.ApplyTo(_draft.SimulatedParty);

                foreach (var option in _miscOptions)
                    option.ApplyTo(_draft);

                // 下拉選單顯示的是「實際採用的版本」；和偵測結果相同就存成自動，不同才存成手動指定。
                var chosen = _draft.ClientProfile;
                var toStore = ClientProfile.ToStore(chosen, _shownProfile, _storedProfile, _detectedProfile);
                var serverChanged = _draft.GameServer != _host.Configuration.GameServer;
                if (!serverChanged && toStore != ClientProfileChoice.Auto && toStore != _storedProfile && _detectedProfile != null &&
                    MessageBox.Show(this,
                        "自動偵測到的客戶端是「" + _detectedProfile.DisplayName + "」，你選的是「" + ClientProfile.Of(chosen).DisplayName + "」。\n" +
                        "版本選錯會讀到錯誤的資料，嚴重時可能讓遊戲當掉。確定要手動指定嗎？",
                        "手動指定客戶端版本", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
                // 換伺服器時，為前一個遊戲指定的讀取格式不能留下來，否則會用錯的格式讀新的遊戲。
                _draft.ClientProfile = serverChanged ? ClientProfileChoice.Auto : toStore;

                _host.SaveConfiguration(_draft);
                // 已經接到選的伺服器時不用切換，也就不用提醒。
                var needsSwitch = serverChanged && _draft.GameServer != Core.GameServerChoice.Auto &&
                    _detectedProfile?.Legacy73 != (_draft.GameServer == Core.GameServerChoice.Tc);
                var blocker = needsSwitch ? _host.GameServerSwitchBlocker : null;
                var reconnected = _host.ReconnectIfClientProfileChanged();
                if (blocker != null)
                    MessageBox.Show(this,
                        "設定已儲存，但" + blocker + "，現在不能切換遊戲。\n停止模擬並關閉防火牆之後，會自動連到" +
                        Core.GameServerSwitch.DisplayName(_draft.GameServer) + "；那個遊戲還沒開的話，開啟後再連。",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                else if (!reconnected)
                    MessageBox.Show(this,
                        "設定已儲存，但防火牆還開著，讀取格式的更改尚未生效。\n" +
                        "請先關閉防火牆，再點主畫面上方的連線狀態（顯示「↻」時可以點）重新連線。",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
            }
            catch (Exception error)
            {
                _host.LogError("儲存全域性配置失敗：" + error);
                MessageBox.Show(this, "配置儲存失敗：" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _components.Dispose();

            base.Dispose(disposing);
        }
    }
}
