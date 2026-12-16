using System.IO;
using System.Text;

namespace Simulant.Core.Changelog
{
    /// <summary>
    /// 內嵌在外掛裡的 docs/更新紀錄.md（繁中服分支新增，版本更新說明）。發布流程本來就要寫這份檔案（GitHub Release 的說明），
    /// 外掛的更新說明視窗與更新紀錄頁面讀同一份，內容只維護一處。
    /// </summary>
    internal static class ChangelogResource
    {
        internal const string ResourceName = "Simulant.Docs.Changelog.md";

        /// <summary>讀取並切成段落；沒有這個資源時傳回 null。</summary>
        internal static ChangelogDocument Load()
        {
            using (var stream = typeof(ChangelogResource).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    return null;
                using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                    return ChangelogDocument.Parse(reader.ReadToEnd());
            }
        }
    }
}
