using Simulant.ACT;
using Simulant.Game;
using System;
using System.Linq;

namespace Simulant.Core
{
    // 客戶端版本的紀錄與連線後的自我檢查（繁中服分支新增）。
    public sealed partial class PluginHost
    {
        private bool _selfCheckDone;

        /// <summary>
        /// 儲存設定後呼叫：讀取格式（客戶端版本）和目前連線採用的不同時，自動重新連線。
        /// 以前只存檔、不重新連線也不提醒，使用者改對了設定，外掛仍然用舊版本讀記憶體（2026-12-28 使用者回報）。
        /// </summary>
        /// <returns>防火牆還開著或還沒清理完，不能重新連線時傳回 false，由呼叫端提醒使用者。</returns>
        internal bool ReconnectIfClientProfileChanged()
        {
            var detected = ClientLayout.Detected;
            if (Disposed || !ClientProfile.NeedsReconnect(Configuration.ClientProfile, detected, ClientLayout.Active))
                return true;

            var name = ClientProfile.Resolve(Configuration.ClientProfile, detected).DisplayName;
            // 條件和主畫面的手動重試相同（SimulantUI.UpdateControlStates 的 firewallPending）。
            if (FirewallService?.HasPendingCleanup == true || ZoneService?.HasOfflinePractice == true)
            {
                LogWarning("讀取格式已改成「" + name + "」，但防火牆還開著，尚未生效。請先關閉防火牆，再點主畫面上方的連線狀態重新連線。");
                return false;
            }

            LogRuntime("讀取格式已改成「" + name + "」，正在重新連線。");
            RetryGameConnection();
            return true;
        }

        /// <summary>連上遊戲後記下採用的客戶端版本，回報問題時不必再問使用者是哪個伺服器。</summary>
        private void LogClientLayout()
        {
            _selfCheckDone = false;
            var active = ClientLayout.Active;
            var source = ClientLayout.Overridden
                ? "手動指定；自動偵測結果為 " + ClientLayout.Detected.DisplayName
                : "自動偵測";
            LogRuntime("客戶端版本：" + active.DisplayName + "（" + source + "），遊戲資料語言："
                + (_gameData?.Language.ToString() ?? "尚未載入"));

            if (ClientLayout.Overridden)
                LogWarning("目前使用手動指定的客戶端版本，和自動偵測的結果不同。版本選錯會讀到錯誤的資料，嚴重時可能讓遊戲當掉；"
                    + "如果不是偵測有誤，請到設定頁把「讀取格式」改回偵測到的版本。");
        }

        /// <summary>EXE 掃描後列出沒有定位到的位址名稱；全部定位到時不輸出。</summary>
        private void LogMissingAddresses(GameImageScan image)
        {
            try
            {
                var missing = image.Addresses.Where(address => !address.Value.HasValue)
                    .Select(address => address.Key.DeclaringType?.Name + "." + address.Key.Name).ToArray();
                if (missing.Length != 0)
                    LogWarning("EXE 掃描有 " + missing.Length + " 個位址沒有定位到，相關功能可能無法使用：" + string.Join("、", missing));
            }
            catch (Exception error)
            {
                LogVerbose("列出未定位的位址失敗：" + error.Message);
            }
        }

        /// <summary>
        /// 用外掛自己的版型讀出本機角色，和 FFXIV 解析外掛讀到的同一個角色比對。
        /// 連線後與開啟防火牆前各嘗試一次，成功比對過一次就不再重複；任何失敗都只留下紀錄，不影響其他功能。
        /// </summary>
        internal void RunClientSelfCheck()
        {
            if (_selfCheckDone)
                return;

            try
            {
                var repository = XivPluginInterop.plugin?.DataRepository;
                var player = EntityProvider?.GetMyself();
                if (repository == null || player == null || !player.IsAlive)
                {
                    LogVerbose("自我檢查略過：尚未取得本機角色。");
                    return;
                }

                var playerId = repository.GetCurrentPlayerID();
                var reference = repository.GetCombatantList().FirstOrDefault(combatant => combatant != null && combatant.ID == playerId);
                if (reference == null)
                {
                    LogVerbose("自我檢查略過：解析外掛的角色列表裡找不到本機角色。");
                    return;
                }

                var position = player.Pos3D;
                var ours = new ClientSelfCheck.Sample
                {
                    Id = player.Id,
                    Hp = player.Hp,
                    MaxHp = player.MaxHp,
                    Level = player.Level,
                    Job = (int)player.Job,
                    X = position.X,
                    Y = position.Y,
                    Z = position.Z
                };
                var theirs = new ClientSelfCheck.Sample
                {
                    Id = Convert.ToUInt32(reference.ID),
                    Hp = Convert.ToUInt32(reference.CurrentHP),
                    MaxHp = Convert.ToUInt32(reference.MaxHP),
                    Level = Convert.ToInt32(reference.Level),
                    Job = Convert.ToInt32(reference.Job),
                    X = Convert.ToSingle(reference.PosX),
                    Y = Convert.ToSingle(reference.PosY),
                    Z = Convert.ToSingle(reference.PosZ)
                };

                var problems = ClientSelfCheck.Compare(ours, theirs);
                _selfCheckDone = true;
                if (problems.Count == 0)
                    LogRuntime("自我檢查通過：角色編號、血量上限、等級、職業、座標都和解析外掛一致（客戶端版本 "
                        + ClientLayout.Active.DisplayName + "）。");
                else
                    LogWarning("自我檢查有 " + problems.Count + " 項對不上，目前的客戶端版本（" + ClientLayout.Active.DisplayName
                        + "）可能不正確：" + System.Environment.NewLine + string.Join(System.Environment.NewLine, problems)
                        + System.Environment.NewLine + "請到設定頁確認「讀取格式」選項；若選項正確仍出現，請回報並附上日誌檔。");
            }
            catch (Exception error)
            {
                LogWarning("自我檢查沒有完成：" + error.Message);
            }
        }
    }
}
