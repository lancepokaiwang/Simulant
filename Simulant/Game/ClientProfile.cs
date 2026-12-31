using System;
using System.Collections.Generic;

namespace Simulant.Game
{
    /// <summary>設定檔裡儲存的客戶端版本選擇。Auto 表示跟隨自動偵測。</summary>
    public enum ClientProfileChoice
    {
        Auto,
        Global758,
        Tc73
    }

    /// <summary>
    /// 一種受支援的客戶端版本（繁中服分支新增）。目前的差異只有一項：記憶體結構與封包是否為 7.3x 分支。
    /// 之後新增版本時在 <see cref="All"/> 加一筆，並讓 <see cref="ClientLayout.V(int, int)"/> 之類的取值依這裡的欄位判斷。
    /// 這個類別不碰遊戲記憶體，選擇規則都是純函式，方便單元測試。
    /// </summary>
    internal sealed class ClientProfile
    {
        internal ClientProfileChoice Choice { get; }
        /// <summary>顯示在設定頁與紀錄裡的名稱。</summary>
        internal string DisplayName { get; }
        /// <summary>記憶體結構與封包格式是否採用 7.3x 分支的版型。</summary>
        internal bool Legacy73 { get; }

        private ClientProfile(ClientProfileChoice choice, string displayName, bool legacy73)
        {
            Choice = choice;
            DisplayName = displayName;
            Legacy73 = legacy73;
        }

        internal static readonly ClientProfile Global758 = new ClientProfile(ClientProfileChoice.Global758, "國服／國際服（7.58）", false);
        internal static readonly ClientProfile Tc73 = new ClientProfile(ClientProfileChoice.Tc73, "繁中服（7.3x）", true);

        /// <summary>設定頁下拉選單的選項，依顯示順序。</summary>
        internal static readonly IReadOnlyList<ClientProfile> All = new[] { Global758, Tc73 };

        internal static ClientProfile Of(ClientProfileChoice choice)
        {
            foreach (var profile in All)
                if (profile.Choice == choice)
                    return profile;

            throw new ArgumentOutOfRangeException(nameof(choice), "沒有對應的客戶端版本。");
        }

        /// <summary>由掃描遊戲 EXE 的結果判斷版本。</summary>
        internal static ClientProfile Detect(bool legacy73Signature) => legacy73Signature ? Tc73 : Global758;

        /// <summary>實際採用的版本：使用者指定時以指定為準，否則採用偵測結果。</summary>
        internal static ClientProfile Resolve(ClientProfileChoice stored, ClientProfile detected)
        {
            if (detected == null)
                throw new ArgumentNullException(nameof(detected));

            return stored == ClientProfileChoice.Auto ? detected : Of(stored);
        }

        /// <summary>
        /// 儲存設定後要不要重新連線：目前連線採用的版本和設定應採用的版本不同才需要。
        /// 比對實際採用的版本而不是設定有沒有改動，先前改了卻沒有重新連線的情況也會補上。
        /// 還沒連線過（沒有偵測結果）時不需要，連線時自然會用新的設定。
        /// </summary>
        internal static bool NeedsReconnect(ClientProfileChoice stored, ClientProfile detected, ClientProfile active)
            => detected != null && !ReferenceEquals(Resolve(stored, detected), active);

        /// <summary>
        /// 設定頁一開啟時下拉選單應該選中的項目：有手動指定就顯示指定值；否則顯示偵測結果；
        /// 還沒連線、無從偵測時先顯示第一項。
        /// </summary>
        internal static ClientProfileChoice Shown(ClientProfileChoice stored, ClientProfile detected)
            => stored != ClientProfileChoice.Auto ? stored : (detected ?? All[0]).Choice;

        /// <summary>
        /// 使用者按下儲存時，要寫進設定檔的值。
        /// 已偵測到版本：選的和偵測結果相同就存 Auto（之後繼續跟隨偵測），不同才存成手動指定。
        /// 尚未偵測：沒有改動下拉選單就維持原設定，有改動才存成手動指定。
        /// </summary>
        internal static ClientProfileChoice ToStore(ClientProfileChoice chosen, ClientProfileChoice shown,
            ClientProfileChoice stored, ClientProfile detected)
        {
            if (detected != null)
                return chosen == detected.Choice ? ClientProfileChoice.Auto : chosen;

            return chosen == shown ? stored : chosen;
        }
    }
}
