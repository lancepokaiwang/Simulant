using Simulant.Core.Environment;
using Simulant.Simulation;
using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 繁中服分支（2026-12-15，使用者要求）：選擇階段的清單項目太多，只出現場地的項目（PhaseData）與測試用的預設（TestPreset）
    // 預設不列出，按住 Alt 打開下拉選單時才列出（PhaseListFilter）。關上清單後又收起來；選中的項目一律保留。
    public partial class SimulantUI
    {
        /// <summary>目前副本的全部項目（場地與預設，照原本的順序），清單裡只放看得到的。</summary>
        private object[] _phaseItems = new object[0];

        private void BindPhaseListFilter()
        {
            cbxPhase.DropDown += (_, __) => ShowPhaseItems((ModifierKeys & Keys.Alt) != 0);
            // 收起來要等選擇變更事件處理完（審查意見：用滑鼠點選時兩個通知的順序不一定，先重排清單可能蓋掉剛點的項目）。
            cbxPhase.DropDownClosed += (_, __) => BeginInvoke(new Action(() =>
            {
                if (!IsDisposed && !cbxPhase.DroppedDown)
                    ShowPhaseItems(false);
            }));
        }

        internal static bool IsHiddenPhaseItem(object item)
            => item is PhaseData || (item is SimPresetBase preset && preset.GetType().GetCustomAttribute<TestPresetAttribute>() != null);

        /// <summary>沒有存下的選擇時預設選的項目（第一個看得到的）。</summary>
        private object DefaultPhaseItem() => PhaseListFilter.DefaultSelection(_phaseItems, IsHiddenPhaseItem);

        /// <summary>依目前選中的項目重新放清單；selected 為 null 時保留目前選中的項目。不觸發選擇變更。</summary>
        private void ShowPhaseItems(bool showHidden, object selected = null)
        {
            selected = selected ?? cbxPhase.SelectedItem;
            var visible = PhaseListFilter.Visible(_phaseItems, IsHiddenPhaseItem, showHidden, selected);
            if (visible.SequenceEqual(cbxPhase.Items.Cast<object>()) && ReferenceEquals(cbxPhase.SelectedItem, selected))
                return;

            var updating = _updatingPhaseSelection;
            _updatingPhaseSelection = true;
            cbxPhase.BeginUpdate();
            try
            {
                cbxPhase.Items.Clear();
                cbxPhase.Items.AddRange(visible.ToArray());
                cbxPhase.SelectedItem = selected != null && visible.Contains(selected) ? selected : null;
            }
            finally
            {
                cbxPhase.EndUpdate();
                _updatingPhaseSelection = updating;
            }
        }
    }
}
