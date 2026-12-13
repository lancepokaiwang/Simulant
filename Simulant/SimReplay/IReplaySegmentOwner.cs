using System.Collections.Generic;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 擁有一組段落亂數的段落（繁中服分支新增，模擬重播）：預設本身，或串接時拆成段落的回合（例如 P5 的光塵之劍）。
    /// 重播檔結尾用它記下段落實際用的選項值（OV），從段落開始重播時照這些值設定單獨的預設。
    /// </summary>
    internal interface IReplaySegmentOwner
    {
        /// <summary>單獨預設的屬性名稱與值（不變文化字串）。</summary>
        IReadOnlyList<KeyValuePair<string, string>> DescribeOptionValues();
    }

    /// <summary>把選項值寫成重播檔用的字串（和預設的 DescribeOptionValues 相同的轉換）。</summary>
    internal static class ReplayOptionValue
    {
        internal static KeyValuePair<string, string> Of<T>(string property, T value)
            => new KeyValuePair<string, string>(property, value == null ? null :
                System.ComponentModel.TypeDescriptor.GetConverter(typeof(T)).ConvertToInvariantString(value));
    }
}
