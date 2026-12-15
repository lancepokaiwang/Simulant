using System.Collections.Generic;
using System.Globalization;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 紀錄裡的仇恨順序查詢與換算（繁中服分支新增）：重播從段落開始時，用來還原首領當時的仇恨順序。
    /// 純邏輯，不引用遊戲型別。
    /// </summary>
    internal static class ReplayEnmity
    {
        /// <summary>
        /// 該首領在 t 秒（含）以前最後一次的仇恨順序；同一時間有多筆時取檔案裡最後一筆。沒有時回傳 null。
        /// </summary>
        internal static string[] OrderAt(SimReplayRecord record, string bossReference, double t)
        {
            string[] result = null;
            foreach (var change in record.Enmity)
                if (change.Boss == bossReference && change.T <= t)
                    result = change.Order;
            return result;
        }

        /// <summary>
        /// 把仇恨順序換成各隊員位子的仇恨百分比：名次 0 為 100、名次 1 為 85、名次 k（k ≥ 2）為 30 - 2(k - 2)，
        /// 其他位子為 0。紀錄只有順序，沒有實際數值，這些數值〔自訂〕。
        /// 只算 p&lt;位子&gt; 且位子在隊伍人數內的參照；重複的只算第一次；me、-、敵人參照略過，名次只算有效的隊員參照。
        /// </summary>
        internal static int[] Percentages(IReadOnlyList<string> order, int partySize)
        {
            var result = new int[partySize];
            var seen = new HashSet<int>();
            var rank = 0;
            foreach (var reference in order)
            {
                if (reference == null || reference.Length < 2 || reference[0] != 'p'
                    || !int.TryParse(reference.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out var slot)
                    || slot < 0 || slot >= partySize || !seen.Add(slot))
                    continue;
                result[slot] = rank == 0 ? 100 : rank == 1 ? 85 : 30 - 2 * (rank - 2);
                rank++;
            }
            return result;
        }
    }
}
