using System.Collections.Generic;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播仇恨還原的「哪些首領已還原過」（繁中服分支新增）：段落開始時還原過的首領，以及中途才出現、第一次成為戰鬥目標時補還原的首領，
    /// 每個首領最多還原一次。以物件參照判斷同一個首領。純邏輯，不引用遊戲型別。
    /// </summary>
    internal sealed class ReplayEnmityRestoreSet
    {
        private readonly HashSet<object> _restored = new HashSet<object>(ReferenceEqualityComparer.Instance);

        /// <summary>段落開始時已處理過這個首領（不論有沒有找到紀錄），之後不再還原。</summary>
        internal void MarkRestored(object boss)
        {
            if (boss != null)
                _restored.Add(boss);
        }

        /// <summary>這個首領是否需要還原；第一次回傳 true 並記下，之後回傳 false。null 一律 false。</summary>
        internal bool NeedsRestore(object boss) => boss != null && _restored.Add(boss);

        /// <summary>
        /// 首領成為戰鬥目標時是否要補還原：只有重播中、首領在場（作用中）、且還沒還原過才要；
        /// 不在重播或首領不在場時不消耗「還原一次」的額度。
        /// </summary>
        internal bool NeedsRestoreWhenTargeted(object boss, bool replaying, bool active)
            => replaying && active && NeedsRestore(boss);

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceEqualityComparer Instance = new ReferenceEqualityComparer();

            bool IEqualityComparer<object>.Equals(object x, object y) => ReferenceEquals(x, y);

            int IEqualityComparer<object>.GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
