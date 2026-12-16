using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.UI
{
    /// <summary>
    /// 選擇階段清單的過濾（繁中服分支，2026-12-15，使用者要求）：場地與測試項目預設不列出，按住 Alt 打開時才列出。
    /// 目前選中的項目一律列出；整個清單都是隱藏項目時（例如沒有預設的副本）全部列出。純邏輯，不碰介面。
    /// </summary>
    internal static class PhaseListFilter
    {
        internal static List<T> Visible<T>(IReadOnlyList<T> items, Func<T, bool> hidden, bool showHidden, T keep) where T : class
        {
            if (showHidden || items.All(hidden))
                return items.ToList();
            return items.Where(item => !hidden(item) || (keep != null && ReferenceEquals(item, keep))).ToList();
        }

        /// <summary>沒有存下的選擇時預設選的項目：第一個不隱藏的項目；全部都隱藏時是第一個；清單是空的時是 null。</summary>
        internal static T DefaultSelection<T>(IReadOnlyList<T> items, Func<T, bool> hidden) where T : class
            => items.FirstOrDefault(item => !hidden(item)) ?? items.FirstOrDefault();
    }
}
