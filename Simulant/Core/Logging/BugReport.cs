using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Simulant.Core.Logging
{
    /// <summary>錯誤回報要附上的一個檔案（繁中服分支新增，錯誤回報）。用屬性而不是欄位：主專案裡只由視窗以物件初始設定式指定。</summary>
    internal sealed class BugReportAttachment
    {
        /// <summary>來源檔的完整路徑。</summary>
        internal string Path { get; set; }
        /// <summary>壓縮檔裡的資料夾："logs" 或 "replays"。</summary>
        internal string Folder { get; set; }
        /// <summary>附在 report.txt 清單後面的說明（重播檔的開始時間、預設、結果）；可為 null。</summary>
        internal string Note { get; set; }
    }

    /// <summary>一份錯誤回報的內容（繁中服分支新增，錯誤回報）。</summary>
    internal sealed class BugReportContent
    {
        internal DateTime CreatedAt;
        /// <summary>發生了什麼事（必填）。</summary>
        internal string Description;
        /// <summary>怎麼重現／原本預期會怎樣；可為 null 或空白。</summary>
        internal string Steps;
        /// <summary>環境資訊，每項一行。</summary>
        internal IReadOnlyList<string> Environment;
        /// <summary>目前的區域、預設、選項等；null＝使用者沒有勾選。</summary>
        internal IReadOnlyList<string> State;
        internal IReadOnlyList<BugReportAttachment> Attachments;
        /// <summary>
        /// 使用者個人資料夾；report.txt 裡出現時換成 %USERPROFILE%（同日誌檔的規則）。
        /// 玩家可能把執行日誌頁上沒有遮蔽的錯誤訊息貼進描述，選項值也可能是檔案路徑。null 時不遮蔽。
        /// </summary>
        internal string UserProfile;
    }

    /// <summary>
    /// 錯誤回報（繁中服分支新增）：把使用者寫的說明、日誌與重播檔包成 SimulantLogs\Reports\Report-時間.zip，
    /// 讓玩家一次給齊開發者需要的資料。只處理檔案，不碰 WinForms，方便單元測試；視窗在 UI/BugReportForm.cs。
    /// 檔名與壓縮檔裡的路徑只用英數字。
    /// </summary>
    internal static class BugReport
    {
        internal const string FolderName = "Reports";
        /// <summary>只保留最近幾個回報檔。</summary>
        internal const int Keep = 20;
        internal const string FilePrefix = "Report-";
        internal const string Extension = ".zip";
        internal const string TextEntryName = "report.txt";

        private const string NewLine = "\r\n";

        /// <summary>「Report-建立時間.zip」，例如 Report-20261213-213012.zip。</summary>
        internal static string FileName(DateTime createdAt)
            => FilePrefix + createdAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + Extension;

        /// <summary>目前這次啟動的所有日誌分檔，依分檔序號排序。currentFileName 為 null（日誌檔關閉）時回傳空清單。</summary>
        internal static IReadOnlyList<string> CurrentRunLogs(IEnumerable<string> fileNames, string currentFileName)
            => TryParseLog(currentFileName, out var run, out _) ? PartsOf(ParseLogs(fileNames), run) : Array.Empty<string>();

        /// <summary>
        /// 目前這次之前最新一次啟動的所有日誌分檔（ACT 當掉重開後，有用的是這一份）。
        /// currentFileName 為 null 時，回傳資料夾裡最新一次啟動的分檔。
        /// </summary>
        internal static IReadOnlyList<string> PreviousRunLogs(IEnumerable<string> fileNames, string currentFileName)
        {
            var logs = ParseLogs(fileNames);
            var current = TryParseLog(currentFileName, out var run, out _) ? run : null;
            var previous = logs.Select(log => log.Run)
                .Where(name => current == null || string.Compare(name, current, StringComparison.OrdinalIgnoreCase) < 0)
                .OrderByDescending(name => name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
            return previous == null ? Array.Empty<string>() : PartsOf(logs, previous);
        }

        /// <summary>
        /// 日誌檔名拆成「同一次啟動」的識別與分檔序號：Simulant-時間.log 是第 1 個，Simulant-時間.N.log 是第 N 個
        /// （<see cref="LogFileFormat.FileName"/>）。
        /// </summary>
        private static bool TryParseLog(string name, out string run, out int part)
        {
            run = null;
            part = 0;
            if (!LogFileFormat.IsLogFileName(name))
                return false;

            var stem = name.Substring(0, name.Length - LogFileFormat.FileExtension.Length);
            var dot = stem.IndexOf('.', LogFileFormat.FilePrefix.Length);
            if (dot < 0)
            {
                run = stem;
                part = 1;
                return true;
            }

            if (!int.TryParse(stem.Substring(dot + 1), NumberStyles.None, CultureInfo.InvariantCulture, out part) || part < 2)
                return false;
            run = stem.Substring(0, dot);
            return true;
        }

        private static List<(string Name, string Run, int Part)> ParseLogs(IEnumerable<string> fileNames)
        {
            var logs = new List<(string Name, string Run, int Part)>();
            foreach (var name in fileNames ?? Enumerable.Empty<string>())
                if (TryParseLog(name, out var run, out var part))
                    logs.Add((name, run, part));
            return logs;
        }

        private static IReadOnlyList<string> PartsOf(List<(string Name, string Run, int Part)> logs, string run)
            => logs.Where(log => string.Equals(log.Run, run, StringComparison.OrdinalIgnoreCase))
                .OrderBy(log => log.Part)
                .Select(log => log.Name)
                .ToArray();

        /// <summary>report.txt 的全文。換行一律 \r\n。skipped 是打包時讀不到的附檔（「資料夾/檔名（原因）」）。</summary>
        internal static string ComposeText(BugReportContent content, IReadOnlyList<string> skipped)
        {
            if (content == null)
                throw new ArgumentNullException(nameof(content));

            var text = new StringBuilder();
            void Line(string value = "") => text.Append(value).Append(NewLine);
            string Clean(string value) => LogFileFormat.Redact(Normalize(value), content.UserProfile);

            Line("Simulant 問題回報");
            Line("建立時間：" + content.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            Line();
            Line("== 發生了什麼事 ==");
            Line(Clean(content.Description));
            Line();
            Line("== 怎麼重現／原本預期會怎樣 ==");
            Line(string.IsNullOrWhiteSpace(content.Steps) ? "（未填寫）" : Clean(content.Steps));
            Line();
            Line("== 環境 ==");
            foreach (var item in content.Environment ?? Array.Empty<string>())
                Line(Clean(item));

            if (content.State != null)
            {
                Line();
                Line("== 目前狀態 ==");
                foreach (var item in content.State)
                    Line(Clean(item));
            }

            Line();
            Line("== 附上的檔案 ==");
            var attachments = (content.Attachments ?? Array.Empty<BugReportAttachment>()).Where(item => item?.Path != null).ToList();
            var names = EntryNames(attachments);
            if (attachments.Count == 0)
                Line("（沒有）");
            for (var i = 0; i < attachments.Count; i++)
                Line(string.IsNullOrEmpty(attachments[i].Note) ? names[i] : names[i] + "　" + Clean(attachments[i].Note));
            foreach (var item in skipped ?? Array.Empty<string>())
                Line("無法附上：" + item);

            return text.ToString();
        }

        /// <summary>
        /// 在 reportsDirectory 建立回報檔，回傳它的路徑。同一秒已有同名檔時檔名加 _2、_3……，不覆蓋。
        /// 附檔用共用讀取開啟（模擬進行中日誌與重播檔仍在寫入）；讀不到的略過，記在 report.txt。
        /// 建立失敗時刪掉寫到一半的檔案再丟出例外。
        /// </summary>
        internal static string Create(BugReportContent content, string reportsDirectory)
        {
            if (content == null)
                throw new ArgumentNullException(nameof(content));

            Directory.CreateDirectory(reportsDirectory);
            var path = SimReplayFiles.UniquePath(reportsDirectory, FileName(content.CreatedAt));
            try
            {
                var included = new List<BugReportAttachment>();
                var skipped = new List<string>();
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var archive = new ZipArchive(file, ZipArchiveMode.Create))
                {
                    foreach (var attachment in content.Attachments ?? Array.Empty<BugReportAttachment>())
                    {
                        if (attachment?.Path == null)
                            continue;

                        var reason = TryAdd(archive, attachment, EntryNames(included.Concat(new[] { attachment }).ToList()).Last());
                        if (reason == null)
                            included.Add(attachment);
                        else
                            skipped.Add(DisplayName(attachment) + "（" + reason + "）");
                    }

                    var copy = new BugReportContent
                    {
                        CreatedAt = content.CreatedAt,
                        Description = content.Description,
                        Steps = content.Steps,
                        Environment = content.Environment,
                        State = content.State,
                        Attachments = included,
                        UserProfile = content.UserProfile
                    };
                    var report = archive.CreateEntry(TextEntryName, CompressionLevel.Optimal);
                    using (var writer = new StreamWriter(report.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
                        writer.Write(ComposeText(copy, skipped));
                }

                return path;
            }
            catch
            {
                try
                {
                    File.Delete(path);
                }
                catch
                { /* 刪不掉就留著，不蓋過原本的錯誤。 */
                }
                throw;
            }
        }

        /// <summary>
        /// 把一個附檔寫進壓縮檔；成功回傳 null，失敗回傳原因。
        /// 原因用固定的說明，不用例外訊息：例外訊息含本機的完整路徑，不該跟著回報檔送出去。
        /// </summary>
        private static string TryAdd(ZipArchive archive, BugReportAttachment attachment, string entryName)
        {
            try
            {
                using (var source = new FileStream(attachment.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                    using (var target = entry.Open())
                        source.CopyTo(target);
                }

                return null;
            }
            catch (FileNotFoundException)
            {
                return "找不到檔案";
            }
            catch (DirectoryNotFoundException)
            {
                return "找不到檔案";
            }
            catch (UnauthorizedAccessException)
            {
                return "沒有讀取權限";
            }
            catch (IOException)
            {
                return "無法讀取，可能正被其他程式占用";
            }
        }

        private static string DisplayName(BugReportAttachment attachment)
            => attachment.Folder + "/" + System.IO.Path.GetFileName(attachment.Path);

        /// <summary>壓縮檔裡每個附檔的路徑「資料夾/檔名」；同一個資料夾裡檔名重複時，第二個起加 _2、_3……</summary>
        private static IReadOnlyList<string> EntryNames(IReadOnlyList<BugReportAttachment> attachments)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names = new List<string>(attachments.Count);
            foreach (var attachment in attachments)
            {
                var name = DisplayName(attachment);
                if (!used.Add(name))
                {
                    var fileName = System.IO.Path.GetFileName(attachment.Path);
                    var stem = System.IO.Path.GetFileNameWithoutExtension(fileName);
                    var extension = System.IO.Path.GetExtension(fileName);
                    for (var counter = 2; !used.Add(name = string.Format(CultureInfo.InvariantCulture, "{0}/{1}_{2}{3}",
                        attachment.Folder, stem, counter, extension)); counter++)
                    {
                    }
                }

                names.Add(name);
            }

            return names;
        }

        /// <summary>換行統一成 \r\n，去掉結尾的空白。</summary>
        private static string Normalize(string text)
            => string.IsNullOrEmpty(text) ? string.Empty
                : text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", NewLine).TrimEnd();

        /// <summary>依檔名（開頭是時間）刪掉最舊的回報檔，直到剩 keep 個；其他檔案不動。回傳刪除數。</summary>
        internal static int Prune(string reportsDirectory, int keep)
        {
            if (!Directory.Exists(reportsDirectory))
                return 0;

            var files = Directory.GetFiles(reportsDirectory, FilePrefix + "*" + Extension)
                .Where(path =>
                {
                    var name = System.IO.Path.GetFileName(path);
                    return name.StartsWith(FilePrefix, StringComparison.OrdinalIgnoreCase) &&
                        name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);
                })
                .OrderBy(path => System.IO.Path.GetFileName(path), StringComparer.Ordinal)
                .ToArray();

            var deleted = 0;
            for (var i = 0; i < files.Length - Math.Max(0, keep); i++)
            {
                try
                {
                    File.Delete(files[i]);
                    deleted++;
                }
                catch (IOException)
                { /* 被占用的檔案留到下次。 */
                }
                catch (UnauthorizedAccessException)
                { /* 同上。 */
                }
            }

            return deleted;
        }
    }
}
