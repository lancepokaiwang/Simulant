using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Simulant.Core
{
    // 同時開著兩個以上遊戲時的提示（繁中服分支新增）。文字在 GameClientNotice。
    public sealed partial class PluginHost
    {
        private const int GameClientScanMs = 5000;

        /// <summary>距離上次檢查多久；null 表示下一輪馬上檢查。</summary>
        private Stopwatch _gameClientScanAge;
        private string _loggedGameClientKey;
        private string _gameClientScanError;

        /// <summary>正在執行的遊戲數量，最近一次檢查的結果。</summary>
        internal int GameClientCount { get; private set; }

        /// <summary>同時開著兩個以上遊戲時的提示；只開一個時為 null。</summary>
        internal string GameClientNoticeText { get; private set; }

        /// <summary>連線中的遊戲的客戶端版本。用偵測結果而不是實際採用的版本：手動指定錯誤時也要寫出真正接到的是哪一個。</summary>
        internal string ConnectedClientName => PluginReady ? ClientLayout.Detected?.DisplayName : null;

        /// <summary>
        /// 每 5 秒數一次正在執行的遊戲。狀況和上次寫進日誌的不同時（多開一個、換了連線的遊戲）才寫一次，不會洗版。
        /// 由 WatchGameProcessAsync 在介面執行緒呼叫；列舉程序在執行緒集區做，不卡介面。
        /// </summary>
        private async Task RefreshGameClientsAsync()
        {
            if (_gameClientScanAge != null && _gameClientScanAge.ElapsedMilliseconds < GameClientScanMs)
                return;

            try
            {
                var clients = await Task.Run(() => ReadGameClients(false));
                if (Disposed)
                    return;

                var notice = GameClientNotice.Build(clients, GameProcessId, ConnectedClientName, _gameServerSwitchFailed);
                var key = GameClientNotice.LogKey(clients, GameProcessId, ConnectedClientName);
                if (key != null && key != _loggedGameClientKey)
                    LogWarning(notice);
                if (key != null || clients.Count < 2)
                    _loggedGameClientKey = key;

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

        /// <summary>換了遊戲或手動重試時呼叫：清掉舊的提示，連線處理完馬上重新檢查，避免連線途中還寫著舊的遊戲。</summary>
        private void ResetGameClientNotice()
        {
            _gameClientScanAge = null;
            if (GameClientNoticeText == null)
                return;

            GameClientCount = 0;
            GameClientNoticeText = null;
            // 兩個遊戲同時關掉時，接下來的檢查看不出變化、不會更新畫面，所以在這裡更新。
            _ui?.UpdateControlStates();
        }

        private static List<GameClientInfo> ReadGameClients(bool always)
        {
            var clients = new List<GameClientInfo>();
            // 和 FFXIV 解析外掛用同一個程序名稱。
            var processes = Process.GetProcessesByName("ffxiv_dx11");
            // 只有一個遊戲時不會顯示提示，不用讀啟動時間、路徑與版本；要依「伺服器」設定切換時一律要讀。
            var detailed = always || processes.Length > 1;
            foreach (var process in processes)
            {
                using (process)
                {
                    var path = detailed ? TryRead(() => process.MainModule?.FileName) : null;
                    clients.Add(new GameClientInfo(process.Id,
                        detailed ? TryRead(() => (DateTime?)process.StartTime) : null, path, ReadLegacy73(path)));
                }
            }

            return clients;
        }

        private static readonly Dictionary<string, bool?> Legacy73Cache = new Dictionary<string, bool?>(StringComparer.OrdinalIgnoreCase);

        /// <summary>由遊戲 EXE 判斷是不是繁中服；同一個檔案只掃一次，更新過（大小或時間改變）才重掃。讀不到時為 null，下次再試。</summary>
        private static bool? ReadLegacy73(string path)
        {
            if (path == null)
                return null;

            try
            {
                var file = new FileInfo(path);
                var key = path + "|" + file.Length + "|" + file.LastWriteTimeUtc.Ticks;
                lock (Legacy73Cache)
                {
                    if (!Legacy73Cache.TryGetValue(key, out var legacy73))
                        Legacy73Cache[key] = legacy73 = GameImageScanner.DetectLegacy73(path);
                    return legacy73;
                }
            }
            catch (Exception)
            {
                return null;
            }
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
