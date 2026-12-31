using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Simulant.Core
{
    // 同時開著兩個以上遊戲時的提示（繁中服分支新增）。文字在 GameClientNotice。
    public sealed partial class PluginHost
    {
        private const int GameClientScanMs = 5000;

        /// <summary>距離上次檢查多久；null 表示下一輪馬上檢查。</summary>
        private Stopwatch _gameClientScanAge;
        private string _loggedGameClientNotice;
        private string _gameClientScanError;

        /// <summary>正在執行的遊戲數量，最近一次檢查的結果。</summary>
        internal int GameClientCount { get; private set; }

        /// <summary>同時開著兩個以上遊戲時的提示；只開一個時為 null。</summary>
        internal string GameClientNoticeText { get; private set; }

        /// <summary>連線中的遊戲的客戶端版本。用偵測結果而不是實際採用的版本：手動指定錯誤時也要寫出真正接到的是哪一個。</summary>
        internal string ConnectedClientName => PluginReady ? ClientLayout.Detected?.DisplayName : null;

        /// <summary>
        /// 每 5 秒數一次正在執行的遊戲。內容和上次寫進日誌的不同時（多開一個、換了連線的遊戲）才寫一次，不會洗版。
        /// 由 WatchGameProcessAsync 在介面執行緒呼叫；列舉程序在執行緒集區做，不卡介面。
        /// </summary>
        private async Task RefreshGameClientsAsync()
        {
            if (_gameClientScanAge != null && _gameClientScanAge.ElapsedMilliseconds < GameClientScanMs)
                return;

            try
            {
                var clients = await Task.Run(() => ReadGameClients());
                if (Disposed)
                    return;

                var notice = GameClientNotice.Build(clients, GameProcessId, ConnectedClientName);
                if (notice != null && notice != _loggedGameClientNotice)
                    LogWarning(notice);
                _loggedGameClientNotice = notice;

                if (GameClientCount != clients.Count || GameClientNoticeText != notice)
                {
                    GameClientCount = clients.Count;
                    GameClientNoticeText = notice;
                    _ui?.UpdateControlStates();
                }

                _gameClientScanError = null;
            }
            catch (Exception error)
            {
                // 只影響提示，不影響連線。
                if (!Disposed && _gameClientScanError != error.Message)
                    LogVerbose("檢查正在執行的遊戲失敗：" + error.Message);
                _gameClientScanError = error.Message;
            }
            finally
            {
                _gameClientScanAge = Stopwatch.StartNew();
            }
        }

        private static List<GameClientInfo> ReadGameClients()
        {
            var clients = new List<GameClientInfo>();
            // 和 FFXIV 解析外掛用同一個程序名稱。
            foreach (var process in Process.GetProcessesByName("ffxiv_dx11"))
            {
                using (process)
                    clients.Add(new GameClientInfo(process.Id,
                        TryRead(() => (DateTime?)process.StartTime), TryRead(() => process.MainModule?.FileName)));
            }

            return clients;
        }

        /// <summary>權限不足或程序剛好結束時讀不到，傳回 null。</summary>
        private static T TryRead<T>(Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception || error is InvalidOperationException)
            {
                return default(T);
            }
        }
    }
}
