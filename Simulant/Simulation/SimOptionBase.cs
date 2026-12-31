using Simulant.UI;
using System;
using System.Reflection;
using System.Windows.Forms;

namespace Simulant.Simulation
{
    public abstract class SimOptionBase
    {
        public string PropertyName { get; protected set; }

        protected string _labelText;
        protected string _hint;

        public Label Label { get; protected set; }
        public Control Control { get; protected set; }

        protected virtual Label CreateLabel(OptionEditor editor)
        {
            var label = new Label
            {
                Text = _labelText,
            };
            editor.ApplyStyle(label);
            return label;
        }

        protected abstract Control CreateControl(OptionEditor editor);

        // ── 繁中服分支新增（2026-12-12）：複製選項、依另一個選項鎖定 ──

        /// <summary>複製這個選項（選項清單、預設值與說明相同），改用另一個屬性名稱與標籤。介面控制項不複製。</summary>
        internal SimOptionBase CloneAs(string propertyName, string labelText)
        {
            var copy = (SimOptionBase)MemberwiseClone();
            copy.PropertyName = propertyName;
            copy._labelText = labelText;
            copy.Label = null;
            copy.Control = null;
            copy.LockController = null;
            return copy;
        }

        /// <summary>控制本選項鎖定與否的選項；沒有時為 null。</summary>
        internal SimOptionBase LockController { get; private set; }
        private Func<bool> _lockWhen;
        private string _lockValue;

        /// <summary>controller 的值使 when 成立時，本選項固定為 value（序列化後的值）且不能修改。只影響介面，執行時的值由預設自己確保。</summary>
        internal SimOptionBase LockWhen(SimOptionBase controller, Func<bool> when, string value)
        {
            LockController = controller;
            _lockWhen = when;
            _lockValue = value;
            return this;
        }

        internal void ApplyLock()
        {
            if (LockController == null || Control == null)
                return;
            var locked = _lockWhen();
            if (locked)
                RestoreValue(_lockValue);
            Control.Enabled = !locked;
        }

        internal virtual void CreateUI(OptionEditor editor, ToolTip toolTip)
        {
            Label = CreateLabel(editor);
            Control = CreateControl(editor);

            var table = editor.Table;
            table.RowCount += 1;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(Label, 0, table.RowCount - 1);

            if (Control != null)
            {
                table.Controls.Add(Control, 1, table.RowCount - 1);
            }
            else
            {
                table.SetColumnSpan(Label, 2);
            }

            SetToolTipSafe(toolTip, Label, _hint);
            SetToolTipSafe(toolTip, Control, _hint);
        }

        private static void SetToolTipSafe(ToolTip toolTip, Control control, string hint)
        {
            if (string.IsNullOrEmpty(hint) || toolTip == null || control == null)
                return;

            toolTip.SetToolTip(control, hint);
            control.Cursor = Cursors.Help;
        }

        public virtual T GetValue<T>()
        {
            var genericOption = this as SimOption<T> ?? throw new System.Exception($"Option '{PropertyName}' is not of type {typeof(T).Name}");
            return genericOption.GetValue();
        }

        /// <summary>默认值和纯说明不写入配置；保存原始选择，不解析随机枚举。</summary>
        internal virtual string SerializeValue() => null;

        internal virtual void RestoreValue(string value)
        {
        }

        /// <summary>目前的值，和預設值相同時也照樣傳回（繁中服分支新增，跨預設共用選項時使用）。純說明沒有值，傳回 null。</summary>
        internal virtual string SerializeCurrentValue() => null;

        /// <summary>
        /// 套用到預設時實際用的值（沒有介面控制項時是還原的值，見 ApplyTo），隨機選項保留抽籤前的原始選擇。
        /// 繁中服分支新增：重播檔記錄串接子預設的選項用；SerializeCurrentValue 在沒有控制項時只會傳回預設值。
        /// </summary>
        internal virtual string SerializeAppliedValue() => SerializeCurrentValue();

        /// <summary>跨預設共用選項時的識別：屬性名稱、選項型別、顯示文字都相同才視為同一個設定（繁中服分支新增）。</summary>
        internal string Caption => _labelText;
        internal string Section { get; set; }
        internal string Page { get; set; }
        internal string LinkedKey { get; set; }
        /// <summary>第一項是「隨機」的下拉選單，也就是固定隨機分支用的選項（繁中服分支新增）。</summary>
        internal virtual bool StartsRandom => false;
        internal bool LegacyOnly { get; set; }
        internal Func<Configuration, int, string> LegacyValue { get; set; }
        internal virtual string SerializeCurrentDefault() => null;
        internal string SharedValue(Configuration config, int territory)
            => config == null ? null : Core.SharedOptionStore.Find(config.SharedOptions, territory, ShareKey)
                ?? LegacyValue?.Invoke(config, territory);

        internal string ShareKey => LinkedKey ?? OriginalKey;
        private string OriginalKey => string.IsNullOrEmpty(PropertyName) ? null
            : Simulant.Core.SharedOptionStore.Key(PropertyName, GetType().ToString(), _labelText);

        internal void ApplyTo(object target, Random random = null)
        {
            if (string.IsNullOrEmpty(PropertyName))
                return;
            var property = target.GetType().GetProperty(PropertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"{target.GetType().Name} 未定義選項對應的屬性 {PropertyName}。");
            ApplyValue(target, property, random);
        }

        internal virtual void ApplyValue(object target, PropertyInfo property, Random random)
        {
        }
    }
}
