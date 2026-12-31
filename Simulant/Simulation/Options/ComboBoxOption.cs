using Simulant.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Simulant.Simulation.Options
{
    public class ComboBoxOption<T> : SimOption<T>
    {
        private readonly (T Value, string Label)[] _options;

        public ComboBoxOption(string propName, string labelText, T defaultValue, (T Value, string Label)[] options, string hint = null)
            : base(propName, labelText, defaultValue, hint)
        {
            _options = options;
        }

        /// <summary>繁中服分支：保留原作者移除的 Map 寫法，給自己維護的副本使用。</summary>
        public ComboBoxOption(string propName, string labelText, T defaultValue, Map<T> options, string hint = null)
            : this(propName, labelText, defaultValue, options.Keys.Select(key => (key, options[key])).ToArray(), hint)
        {
        }

        internal override bool StartsRandom => _options.Length > 0 && _options[0].Label == "隨機";

        // 繁中服分支：串接時沒有控制項，不會經過 SetValue 的檢查；隨機分支的值拿去查表會越界，所以先擋下來，改用隨機。
        internal override void RestoreValue(string value)
        {
            if (Control == null && StartsRandom && IndexOf(DeserializeValue(value)) < 0)
                throw new ArgumentException($"選項「{_labelText}」已不支援配置中的取值。");
            base.RestoreValue(value);
        }

        private int IndexOf(T value)
            => Array.FindIndex(_options, option => EqualityComparer<T>.Default.Equals(option.Value, value));

        protected override Control CreateControl(OptionEditor editor)
        {
            var index = IndexOf(_default);
            if (index < 0)
                throw new KeyNotFoundException($"選項「{_labelText}」不包含預設值「{_default}」。");

            var comboBox = new ComboBoxEx();
            comboBox.AccessibleName = _labelText;
            editor.ApplyStyle(comboBox);
            comboBox.Items.AddRange(_options.Select(option => " " + option.Label).ToArray());
            comboBox.SelectedIndex = index;
            return comboBox;
        }

        internal override T GetValue()
            => Control is ComboBox comboBox && comboBox.SelectedIndex >= 0 ? _options[comboBox.SelectedIndex].Value : _default;

        protected override void SetValue(T value)
        {
            var index = IndexOf(value);
            if (index < 0)
                throw new ArgumentException($"選項「{_labelText}」已不支援配置中的取值。");

            ((ComboBox)Control).SelectedIndex = index;
        }
    }
}
