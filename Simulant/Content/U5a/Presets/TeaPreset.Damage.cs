using Simulant.Simulation;

namespace Simulant.Content.U5a.Presets
{
    // 依輸出扣血（繁中服分支新增，2026-12-16）。
    internal abstract partial class TeaPreset
    {
        /// <summary>依輸出扣血。由最上層的預設決定，串接的子段落跟著最上層。</summary>
        [SimOption(IsOptional = true)]
        public bool DamageMode { get; set; }

        protected bool DamageActive => Root.DamageMode;
    }
}
