using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Simulant.Core
{
    /// <summary>正在執行的一個遊戲程序。讀不到的欄位為 null（例如遊戲用系統管理員身分執行、ACT 沒有）。</summary>
    internal sealed class GameClientInfo
    {
        internal int Id { get; }
        internal DateTime? Started { get; }
        internal string Path { get; }
        /// <summary>是不是繁中服（7.3x）；沒有檢查或讀不到時為 null。</summary>
        internal bool? Legacy73 { get; }

        internal GameClientInfo(int id, DateTime? started, string path, bool? legacy73 = null)
        {
            Id = id;
            Started = started;
            Path = path;
            Legacy73 = legacy73;
        }
    }

    /// <summary>
    /// 同時開著兩個以上遊戲時的提示文字（繁中服分支新增，2026-12-30 使用者同時開繁中服與國際服，不知道接到哪一個）。
    /// 外掛只連線 FFXIV 解析外掛選到的程序，所以提示要寫清楚去哪裡切換。
    /// 這個類別不碰程序與介面，方便單元測試。
    /// </summary>
    internal static class GameClientNotice
    {
        /// <param name="clients">正在執行的遊戲。</param>
        /// <param name="boundId">解析外掛選到的程序編號；沒有時為 0。</param>
        /// <param name="connectedName">已連線遊戲的客戶端版本（自動偵測的結果）；還沒連線成功時為 null。</param>
        /// <param name="manual">代改解析外掛的設定失敗，改寫手動步驟。</param>
        /// <returns>提示文字；只開一個遊戲（或沒有開）時為 null。</returns>
        internal static string Build(IReadOnlyCollection<GameClientInfo> clients, int boundId, string connectedName, bool manual = false)
        {
            if (clients == null || clients.Count < 2)
                return null;

            var lines = new List<string>
            {
                "同時開著 " + clients.Count + " 個遊戲，外掛只會連線 FFXIV 解析外掛選到的那一個："
            };
            // 選到的排第一，其餘依編號，順序不受列舉順序影響。
            foreach (var client in clients.OrderBy(client => client.Id == boundId ? 0 : 1).ThenBy(client => client.Id))
            {
                var state = client.Id != boundId ? "○ 沒有連線" + (client.Legacy73 == null ? string.Empty : client.Legacy73.Value ? "（繁中服）" : "（國服／國際服）")
                    : connectedName != null ? "● 目前連線（" + connectedName + "）"
                    : "● 解析外掛選到，但還沒有連線成功";
                lines.Add(state + "：PID " + client.Id
                    + (client.Started.HasValue
                        ? "，" + client.Started.Value.ToString("MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " 啟動"
                        : string.Empty)
                    + "，" + (client.Path ?? "讀不到安裝路徑"));
            }

            lines.Add(manual ? ManualSteps
                : "要換成另一個：先停止模擬並關閉防火牆，再到「選單 → 配置 → 雜項」的「伺服器」選國際服或繁中服，儲存後會自動連過去。");
            return string.Join(System.Environment.NewLine, lines);
        }

        /// <summary>沒辦法代替使用者切換時的手動步驟。</summary>
        internal static readonly string ManualSteps = string.Join(System.Environment.NewLine,
            "請手動切換：先停止模擬並關閉防火牆，再到 ACT 的 FFXIV 解析外掛設定頁依序操作：",
            "　1.「FFXIV Game Region」改成那個遊戲的伺服器（國際服選 Global，繁中服選 繁體中文）",
            "　2. 按「Refresh List」",
            "　3. 在「FFXIV Process ID」選那個遊戲的 PID");

        /// <summary>
        /// 用來判斷要不要再寫一次日誌：同一組遊戲、選到同一個、同一種客戶端就算同樣的狀況。
        /// 不比對整段文字：遊戲剛啟動時可能還讀不到路徑，讀到之後不必再寫一次。
        /// 還沒有選到任何一個時傳回 null（不寫日誌）：ACT 剛啟動時解析外掛會晚幾秒才選到，等選到再寫。
        /// </summary>
        internal static string LogKey(IReadOnlyCollection<GameClientInfo> clients, int boundId, string connectedName)
            => clients == null || clients.Count < 2 || boundId == 0
                ? null
                : string.Join(",", clients.Select(client => client.Id).OrderBy(id => id)) + "|" + boundId + "|" + connectedName;

        /// <summary>主畫面的連線狀態文字：只開一個遊戲時維持原樣，兩個以上時寫出接到的是哪一種客戶端。</summary>
        internal static string ConnectedState(int clientCount, string connectedName)
            => clientCount < 2 || connectedName == null
                ? "遊戲已連線"
                : connectedName + "，共開 " + clientCount + " 個";
    }
}
