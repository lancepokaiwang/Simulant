using Advanced_Combat_Tracker;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Simulant.Core
{
    // 依設定的「伺服器」切換 FFXIV 解析外掛接的遊戲（繁中服分支新增）。判斷在 GameServerSwitch。
    public sealed partial class PluginHost
    {
        private Stopwatch _gameServerScanAge;
        private string _appliedGameServerKey;
        private object _appliedGameServerParser;
        private bool _parserProcessChosen;
        private string _gameServerWarning;

        /// <summary>代改解析外掛的設定失敗，提示要改寫手動步驟。</summary>
        private bool _gameServerSwitchFailed;

        /// <summary>還不能切換的原因；可以切換時為 null。</summary>
        internal string GameServerSwitchBlocker
            => FirewallService?.HasPendingCleanup == true || ZoneService?.HasOfflinePractice == true ? "防火牆還開著"
                : _ui?.IsSessionActive == true ? "模擬或重播還在進行"
                : null;

        /// <summary>儲存設定或手動重試時呼叫：下一輪重新套用。</summary>
        private void RequestGameServerSwitch()
        {
            _appliedGameServerKey = null;
            _gameServerScanAge = null;
            _gameServerWarning = null;
        }

        /// <summary>
        /// 由 WatchGameProcessAsync 在介面執行緒呼叫，每 5 秒檢查一次；放在讀取程序之前，ACT 剛啟動時不會先連到另一個遊戲。
        /// </summary>
        private async Task ApplyGameServerAsync()
        {
            var parser = _subscribedXivPlugin;
            if (Disposed || parser == null)
                return;
            // 解析外掛重新載入後，PID 會回到 Automatic，要重新套用。
            if (!ReferenceEquals(_appliedGameServerParser, parser))
            {
                _appliedGameServerParser = parser;
                _parserProcessChosen = false;
                RequestGameServerSwitch();
            }

            if (Configuration.GameServer == GameServerChoice.Auto && !_parserProcessChosen)
            {
                _gameServerSwitchFailed = false;
                return;
            }

            if (_gameServerScanAge != null && _gameServerScanAge.ElapsedMilliseconds < GameClientScanMs)
                return;

            try
            {
                var clients = await Task.Run(() => ReadGameClients(true));
                // 等待期間設定、解析外掛或防火牆都可能改變，從這裡開始重新讀，到改完為止不再等待。
                _gameServerScanAge = Stopwatch.StartNew();
                var choice = Configuration.GameServer;
                if (Disposed || !ReferenceEquals(parser, _subscribedXivPlugin))
                    return;
                var key = GameServerSwitch.Key(clients, choice);
                if (key == _appliedGameServerKey)
                    return;

                var boundId = GetProcessIdentity(ReadGameProcess())?.Id ?? 0;
                var name = GameServerSwitch.DisplayName(choice);
                var plan = GameServerSwitch.Plan(clients, boundId, choice);
                var blocker = GameServerSwitchBlocker;
                if (blocker != null)
                {
                    // 不記下這一次，結束後再套用。已經接到對的遊戲、或要接的還沒開時不用提醒。
                    if (plan.Found && plan.ProcessId != boundId)
                        WarnGameServer("「伺服器」設定是「" + name + "」，但" + blocker + "，暫時不切換遊戲；停止模擬並關閉防火牆之後會自動連過去。");
                    return;
                }

                var page = ActGlobals.oFormActMain?.ActPlugins
                    .FirstOrDefault(entry => ReferenceEquals(entry.pluginObj, parser))?.tpPluginSpace;
                var problem = ParserSettingsPage.Apply(page, plan.ProcessId, plan.Region,
                    plan.ProcessId == boundId, out var changed);
                _appliedGameServerKey = key;
                _gameServerSwitchFailed = problem != null;
                _gameClientScanAge = null;
                if (problem != null)
                {
                    WarnGameServer("無法自動切換到「" + name + "」：" + problem + "。" + System.Environment.NewLine
                        + GameClientNotice.ManualSteps);
                    return;
                }

                _parserProcessChosen = plan.ProcessId.HasValue;
                if (choice != GameServerChoice.Auto && !plan.Found)
                    WarnGameServer("「伺服器」設定是「" + name + "」，但沒有找到正在執行的" + name + "，開啟後會自動連過去。"
                        + (clients.Any(client => client.Legacy73 == null)
                            ? "有遊戲讀不到版本，請確認 ACT 是用系統管理員身分執行。" : string.Empty));
                else
                    _gameServerWarning = null;

                if (changed)
                    LogRuntime("已依「伺服器」設定（" + name + "）更改 FFXIV 解析外掛：遊戲 "
                        + (plan.ProcessId.HasValue ? "PID " + plan.ProcessId : "自動選擇")
                        + (plan.Region == null ? string.Empty : "，地區 " + plan.Region) + "。");
            }
            catch (Exception error)
            {
                _gameServerScanAge = Stopwatch.StartNew();
                if (!Disposed)
                    WarnGameServer("依「伺服器」設定切換遊戲失敗：" + error.Message);
            }
        }

        /// <summary>同樣的內容只寫一次。</summary>
        private void WarnGameServer(string message)
        {
            if (_gameServerWarning != message)
                LogWarning(message);
            _gameServerWarning = message;
        }
    }
}
