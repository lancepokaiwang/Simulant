using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Simulant.Simulation.Mechanics;

namespace Simulant.Core.Logging
{
    /// <summary>
    /// 只寫進日誌檔的追蹤訊息入口。模擬核心（排程、機制判定）不持有插件宿主，
    /// 透過這個靜態入口輸出；沒有啟用日誌檔時 <see cref="Enabled"/> 為 false，呼叫端可略過組字串的成本。
    /// 任何例外都不會傳回呼叫端。
    /// </summary>
    internal static class SimTrace
    {
        private static volatile Action<string> _sink;

        internal static bool Enabled => _sink != null;

        internal static void Attach(Action<string> sink) => _sink = sink;

        internal static void Detach(Action<string> sink)
        {
            if (ReferenceEquals(_sink, sink))
                _sink = null;
        }

        internal static void Write(string message)
        {
            try
            {
                _sink?.Invoke(message);
            }
            catch
            { /* 追蹤失敗不能影響模擬。 */
            }
        }

        /// <summary>時間軸節點開始執行。due 是排定時間，actual 是實際開始時間（秒，以排程啟動為零點）。</summary>
        internal static string DescribeNode(string name, double due, double actual, int suppressed)
        {
            var text = string.Format(CultureInfo.InvariantCulture, "[節點] t={0:0.000}（排定 {1:0.000}，延遲 {2:+0.000;-0.000}）{3}",
                actual, due, actual - due, string.IsNullOrEmpty(name) ? "未命名" : name);
            return suppressed > 0
                ? text + string.Format(CultureInfo.InvariantCulture, "（期間略過同名節點 {0} 次）", suppressed)
                : text;
        }

        /// <summary>
        /// 一次機制判定的結果。成功時只記名單；失敗時另外記下判定當下全員的座標，
        /// 事後不必重現就能看出是誰站錯。只用隊伍序號，不記角色名稱。
        /// </summary>
        internal static string DescribeMechanic(string name, MechanicResult result)
        {
            if (result == null)
                return "[判定] " + name + "：沒有結果";

            if (result.Skipped)
                return "[判定] " + (string.IsNullOrEmpty(name) ? "未命名" : name) + "：略過（目標已陣亡）";

            var builder = new StringBuilder(160);
            builder.Append("[判定] ").Append(string.IsNullOrEmpty(name) ? "未命名" : name).Append("：");
            builder.Append(result.Success ? "成功" : result.FailureSeverity == MechanicFailureSeverity.Fatal ? "失敗（致命）" : "失敗（警告）");
            builder.Append("，命中 [").Append(string.Join(",", result.Participants.Select(member => SlotName(member.Slot)))).Append(']');
            builder.Append(string.Format(CultureInfo.InvariantCulture, "，中心 ({0:0.00}, {1:0.00})", result.Center.X, result.Center.Y));

            if (result.Success)
                return builder.ToString();

            if (!string.IsNullOrEmpty(result.Reason))
                builder.Append("，原因：").Append(result.Reason);

            builder.Append(System.Environment.NewLine).Append("判定時站位：");
            builder.Append(string.Join("　", result.Snapshot.Members.Select(member => string.Format(CultureInfo.InvariantCulture,
                "{0} ({1:0.00}, {2:0.00})", SlotName(member.Slot), member.Position.X, member.Position.Y))));
            return builder.ToString();
        }

        private static readonly string[] Names8 = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        private static readonly string[] Names4 = { "T", "H", "D1", "D2" };
        private static volatile string[] _slotNames = Names8;

        /// <summary>產生模擬小隊時告知人數，讓追蹤訊息用對應的職能簡稱。</summary>
        internal static void SetPartySize(int size) => _slotNames = size == 4 ? Names4 : Names8;

        private static string SlotName(int slot)
        {
            var names = _slotNames;
            return slot >= 0 && slot < names.Length ? names[slot] : "#" + slot.ToString(CultureInfo.InvariantCulture);
        }
    }
}
