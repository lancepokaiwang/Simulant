using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Simulant.Core.Changelog
{
    /// <summary>更新紀錄裡的一段：一個版本，或最後的「更早的版本」（繁中服分支新增，版本更新說明）。</summary>
    internal sealed class ChangelogSection
    {
        /// <summary>標題去掉日期，例如「0.5.0-tc.8」或「更早的版本」。</summary>
        internal string Label;
        /// <summary>標題括號裡的日期；沒有時為 null。</summary>
        internal string Date;
        /// <summary>標題之後到下一個 <c>## </c> 之前的 Markdown，去掉頭尾空行。</summary>
        internal string Body;
        /// <summary>Label 是繁中版的版本編號（不是「更早的版本」這類說明段落）。</summary>
        internal bool IsVersion;
    }

    /// <summary>
    /// docs/更新紀錄.md 切成的段落（繁中服分支新增，版本更新說明）。切法和發布流程（.github/workflows/release.yml）取 Release 說明相同：
    /// 「## 」開頭的行開始一段，到下一個「## 」之前；第一個「## 」之前的標題與說明不算任何一段。
    /// </summary>
    internal sealed class ChangelogDocument
    {
        private static readonly Regex VersionLabel = new Regex(@"^\d+(\.\d+){2,3}-tc\.\d+(\.\d+)?$", RegexOptions.CultureInvariant);
        // 「## 0.5.0-tc.8（2026-12-16）」或半形括號「## 0.5.0-tc.8 (2026-12-16)」。
        private static readonly Regex Heading = new Regex(@"^##\s+(?<label>.+?)\s*(?:[（(](?<date>[^）)]*)[）)])?\s*$", RegexOptions.CultureInvariant);

        private ChangelogDocument(IReadOnlyList<ChangelogSection> sections) => Sections = sections;

        /// <summary>檔案順序（新的版本在前）。</summary>
        internal IReadOnlyList<ChangelogSection> Sections { get; }

        internal static ChangelogDocument Parse(string markdown)
        {
            var sections = new List<ChangelogSection>();
            ChangelogSection current = null;
            var body = new List<string>();

            void Close()
            {
                if (current == null)
                    return;
                var start = body.FindIndex(line => line.Trim().Length != 0);
                var end = body.FindLastIndex(line => line.Trim().Length != 0);
                current.Body = start < 0 ? string.Empty : string.Join("\n", body.Skip(start).Take(end - start + 1));
                sections.Add(current);
            }

            foreach (var raw in (markdown ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                var match = line.StartsWith("## ", StringComparison.Ordinal) ? Heading.Match(line) : Match.Empty;
                if (match.Success)
                {
                    Close();
                    var label = match.Groups["label"].Value.Trim();
                    var date = match.Groups["date"].Success ? match.Groups["date"].Value.Trim() : null;
                    current = new ChangelogSection
                    {
                        Label = label,
                        Date = string.IsNullOrEmpty(date) ? null : date,
                        IsVersion = VersionLabel.IsMatch(label)
                    };
                    body.Clear();
                }
                else if (current != null)
                    body.Add(line);
            }

            Close();
            return new ChangelogDocument(sections);
        }

        /// <summary>Label 相同的段落；找不到時為 null。</summary>
        internal ChangelogSection Find(string label)
            => Sections.FirstOrDefault(section => string.Equals(section.Label, label, StringComparison.Ordinal));

        /// <summary>
        /// 要不要跳出這一版的更新說明：目前版本和已看過的不同（沒有記錄也算），而且更新紀錄裡有這一版的段落
        /// （開發中把版本加一、還沒寫段落時不跳）。
        /// </summary>
        internal static bool ShouldShowPopup(string lastSeen, string currentLabel, ChangelogDocument document)
            => document != null && !string.IsNullOrEmpty(currentLabel) &&
               !string.Equals(lastSeen, currentLabel, StringComparison.Ordinal) &&
               !string.IsNullOrWhiteSpace(document.Find(currentLabel)?.Body);
    }
}
