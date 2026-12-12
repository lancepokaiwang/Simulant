using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Simulant.Core
{
    /// <summary>
    /// 同一個副本裡各預設共用的選項值（繁中服分支新增）。
    /// 每個預設原本各自記住自己的選項；職能、示範、倒數這類多個預設都有的選項，換預設時要重選一次。
    /// 這裡另外以「區域＋選項識別」記住最後一次的選擇，切到同副本的其他預設時優先採用。
    /// 選項識別由屬性名稱、選項型別與顯示文字組成，三者都相同才視為同一個設定。
    /// </summary>
    public sealed class SharedOptionConfiguration
    {
        [XmlAttribute]
        public int Territory { get; set; }

        [XmlAttribute]
        public string Key { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    internal static class SharedOptionStore
    {
        internal static string Key(string propertyName, string optionType, string label)
            => propertyName + "|" + optionType + "|" + label;

        /// <summary>取得某個區域裡這個選項最後一次的選擇；沒有記錄時為 null。</summary>
        internal static string Find(IEnumerable<SharedOptionConfiguration> shared, int territory, string key)
            => shared?.FirstOrDefault(item => item.Territory == territory && item.Key == key)?.Value;

        /// <summary>寫入一批選項值，傳回內容是否有變。值為 null 的項目略過（沒有值可記的選項，例如純說明文字）。</summary>
        internal static bool Update(List<SharedOptionConfiguration> shared, int territory, IEnumerable<KeyValuePair<string, string>> values)
        {
            var changed = false;
            foreach (var value in values)
            {
                if (string.IsNullOrEmpty(value.Key) || value.Value == null)
                    continue;

                var existing = shared.Find(item => item.Territory == territory && item.Key == value.Key);
                if (existing == null)
                {
                    shared.Add(new SharedOptionConfiguration { Territory = territory, Key = value.Key, Value = value.Value });
                    changed = true;
                }
                else if (existing.Value != value.Value)
                {
                    existing.Value = value.Value;
                    changed = true;
                }
            }

            return changed;
        }

        internal static List<SharedOptionConfiguration> Copy(IEnumerable<SharedOptionConfiguration> shared)
            => (shared ?? Enumerable.Empty<SharedOptionConfiguration>())
                .Where(item => !string.IsNullOrEmpty(item.Key) && item.Value != null)
                .Select(item => new SharedOptionConfiguration { Territory = item.Territory, Key = item.Key, Value = item.Value })
                .ToList();
    }
}
