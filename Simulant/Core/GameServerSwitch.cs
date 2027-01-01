using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Core
{
    /// <summary>設定頁「伺服器」的選擇（繁中服分支新增）。Auto 表示不碰 FFXIV 解析外掛的設定。</summary>
    public enum GameServerChoice
    {
        Auto,
        Global,
        Tc
    }

    /// <summary>
    /// 依使用者選的伺服器決定 FFXIV 解析外掛要接哪一個遊戲、用哪個地區
    /// （繁中服分支新增，2026-12-31 使用者要求在仿生石裡就能切換）。
    /// 這個類別不碰程序與介面，方便單元測試；實際修改在 <see cref="ParserSettingsPage"/>。
    /// </summary>
    internal sealed class GameServerSwitch
    {
        /// <summary>要接的遊戲；null 表示交給解析外掛自動選。</summary>
        internal int? ProcessId { get; private set; }
        /// <summary>解析外掛地區選單的文字；null 表示不改。</summary>
        internal string Region { get; private set; }
        /// <summary>有沒有找到使用者選的伺服器的遊戲。</summary>
        internal bool Found { get; private set; }

        internal static string DisplayName(GameServerChoice choice)
            => choice == GameServerChoice.Tc ? "繁中服" : choice == GameServerChoice.Global ? "國際服" : "自動";

        /// <summary>解析外掛 3.0.3.7 地區選單裡的文字（反編譯確認）。</summary>
        private static string RegionOf(bool? legacy73)
            => legacy73 == null ? null : legacy73.Value ? "繁體中文" : "Global";

        /// <param name="clients">正在執行的遊戲。</param>
        /// <param name="boundId">解析外掛目前接到的程序編號；沒有時為 0。</param>
        internal static GameServerSwitch Plan(IReadOnlyCollection<GameClientInfo> clients, int boundId, GameServerChoice choice)
        {
            // 自動：只把先前指定的 PID 放掉，地區不動。
            if (choice == GameServerChoice.Auto)
                return new GameServerSwitch();

            // 已經接到對的就不換；同一個伺服器開了好幾個時接最後開的。
            var target = clients.Where(client => client.Legacy73 == (choice == GameServerChoice.Tc))
                .OrderByDescending(client => client.Id == boundId)
                .ThenByDescending(client => client.Started ?? DateTime.MinValue)
                .FirstOrDefault();
            if (target != null)
                return new GameServerSwitch { ProcessId = target.Id, Region = RegionOf(target.Legacy73), Found = true };

            // 沒有開：讓解析外掛自動選，地區跟著它會接到的那一個。不放掉的話，它會一直等已經關掉的 PID。
            var fallback = clients.FirstOrDefault(client => client.Id == boundId)
                ?? (clients.Count == 1 ? clients.First() : null);
            return new GameServerSwitch { Region = RegionOf(fallback?.Legacy73) };
        }

        /// <summary>
        /// 同一個選擇、同一組遊戲只套用一次，使用者之後自己到解析外掛改了也不會一直被改回來。
        /// 遊戲剛啟動時可能還讀不到版本，讀到之後要再套用，所以版本也算在內。
        /// </summary>
        internal static string Key(IEnumerable<GameClientInfo> clients, GameServerChoice choice)
            => choice + "|" + string.Join(",", clients.OrderBy(client => client.Id).Select(client => client.Id + ":" + client.Legacy73));
    }
}
