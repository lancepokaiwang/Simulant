using System;

namespace Simulant.Core.Environment
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class SimTerritoryAttribute : Attribute
    {
        public int TerritoryId { get; }

        public SimTerritoryAttribute(int territoryId)
        {
            TerritoryId = territoryId;
        }
    }

    /// <summary>在阶段选择列表中隐藏标记的阶段字段或预设类。预设仍可作为子预设使用。</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class IgnoreAttribute : Attribute
    {
    }

    /// <summary>在选择阶段的界面中指定“阶段”或“模拟”的显示顺序。</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class PhaseSelectionOrderAttribute : Attribute
    {
        public double SortIndex { get; }

        public PhaseSelectionOrderAttribute(double sortIndex)
        {
            SortIndex = sortIndex;
        }
    }

    /// <summary>
    /// 測試或工具用的預設（繁中服分支，2026-12-15，使用者要求）：選擇階段的清單預設不列出，按住 Alt 打開下拉選單時才列出
    /// （見 PhaseListFilter）。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class TestPresetAttribute : Attribute
    {
    }
}
