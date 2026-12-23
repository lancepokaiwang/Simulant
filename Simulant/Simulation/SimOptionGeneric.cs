using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace Simulant.Simulation
{
    public abstract class SimOption<T> : SimOptionBase
    {
        protected T _default;

        protected SimOption()
        {
        }

        protected SimOption(string propName, string labelText, T defaultValue, string hint)
        {
            PropertyName = propName;
            _labelText = labelText;
            _default = defaultValue;
            _hint = hint;
        }

        internal abstract T GetValue();
        protected abstract void SetValue(T value);

        internal override string SerializeValue()
        {
            var value = GetValue();
            return EqualityComparer<T>.Default.Equals(value, _default) ? null :
                TypeDescriptor.GetConverter(typeof(T)).ConvertToInvariantString(value);
        }

        internal override string SerializeCurrentDefault()
            => TypeDescriptor.GetConverter(typeof(T)).ConvertToInvariantString(_default);

        internal override string SerializeCurrentValue()
            => TypeDescriptor.GetConverter(typeof(T)).ConvertToInvariantString(GetValue());

        // 繁中服分支（模擬重播）：和 ApplyTo 取同一個值。
        internal override string SerializeAppliedValue()
            => TypeDescriptor.GetConverter(typeof(T)).ConvertToInvariantString(Control == null && _hasRestored ? _restored : GetValue());

        // 繁中服分支（2026-12-12）：串接子段落時選項沒有介面控制項，SetValue 會因為沒有控制項失敗，
        // 存過的值全部「無法還原」。沒有控制項時先記下來，套用到預設時用它。有控制項時行為不變。
        private bool _hasRestored;
        private T _restored;

        internal override void RestoreValue(string value)
        {
            var restored = (T)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(value);
            if (Control == null)
            {
                _restored = restored;
                _hasRestored = true;
                return;
            }
            SetValue(restored);
        }

        internal override void ApplyTo(object target, Random random = null)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            if (string.IsNullOrEmpty(PropertyName))
                return;

            var property = target.GetType().GetProperty(PropertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"Property '{PropertyName}' was not found on {target.GetType().FullName}.");

            if (!property.CanWrite)
                throw new InvalidOperationException($"Property '{PropertyName}' on {target.GetType().FullName} is not writable.");

            if (property.PropertyType != typeof(T))
                throw new InvalidOperationException($"Option type mismatch: Option type = SimOption<{typeof(T).Name}>, {PropertyName} type = {property.PropertyType.Name}.");

            var value = Control == null && _hasRestored ? _restored : GetValue();

            if (typeof(T).IsEnum)
                value = value.ResolveRandom(random);

            property.SetValue(target, value, null);
        }
    }

}
