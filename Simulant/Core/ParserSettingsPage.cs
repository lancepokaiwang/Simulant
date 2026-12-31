using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.Core
{
    /// <summary>
    /// 代替使用者操作 FFXIV 解析外掛設定頁的地區與 PID 選單（繁中服分支新增）。
    /// 解析外掛沒有公開的切換方法；它的選單一改就會立刻套用（反編譯 3.0.3.7 確認），所以用控制項名稱找到選單來選。
    /// 必須在 ACT 的介面執行緒呼叫。
    /// </summary>
    internal static class ParserSettingsPage
    {
        private const string Automatic = "Automatic";

        /// <param name="page">解析外掛在 ACT 裡的分頁。</param>
        /// <param name="processId">要接的 PID；null 表示「Automatic」。</param>
        /// <param name="region">地區選單的文字；null 表示不改。</param>
        /// <param name="alreadyBound">解析外掛已經接到這個 PID。選單是「Automatic」時就不必再指定。</param>
        /// <param name="changed">有沒有真的改到選單。</param>
        /// <returns>做不到時傳回原因，而且什麼都不改；成功時為 null。</returns>
        internal static string Apply(Control page, int? processId, string region, bool alreadyBound, out bool changed)
        {
            changed = false;
            var regions = Find(page, "cboRegion");
            var processes = Find(page, "cboProcessID");
            if (regions == null || processes == null)
                return "在解析外掛的設定頁找不到地區或 PID 的選單";
            if (processes.Items.IndexOf(Automatic) < 0)
                return "解析外掛的 PID 選單沒有「" + Automatic + "」";
            var regionIndex = region == null ? regions.SelectedIndex : regions.Items.IndexOf(region);
            if (region != null && regionIndex < 0)
                return "解析外掛的地區選單沒有「" + region + "」";

            // 先改地區再換遊戲，和手動操作的順序相同。
            if (regions.SelectedIndex != regionIndex)
            {
                regions.SelectedIndex = regionIndex;
                changed = true;
            }

            var process = processId?.ToString(CultureInfo.InvariantCulture) ?? Automatic;
            var current = processes.SelectedItem as string;
            if (current == process || alreadyBound && current == Automatic)
                return null;

            // 不按「Refresh List」：它會先清空選單，解析外掛會多重啟幾次。解析外掛只讀選到的數字，直接加進去就可以。
            if (processes.Items.IndexOf(process) < 0)
                processes.Items.Add(process);
            processes.SelectedItem = process;
            changed = true;
            return null;
        }

        private static ComboBox Find(Control page, string name)
            => page?.Controls.Find(name, true).OfType<ComboBox>().FirstOrDefault();
    }
}
