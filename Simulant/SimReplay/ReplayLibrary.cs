using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Simulant.SimReplay
{
    /// <summary>重播清單裡的一個檔案（繁中服分支新增）。</summary>
    internal sealed class ReplayFileEntry
    {
        internal string Path;
        /// <summary>放在 Kept 子資料夾：永久保留，自動清理不會刪。</summary>
        internal bool Kept;
        internal string FileName => System.IO.Path.GetFileName(Path);
    }

    /// <summary>重播清單的篩選條件（繁中服分支新增）。</summary>
    internal sealed class ReplayListFilter
    {
        internal bool OnlyFailed;
        internal bool OnlyKept;
        /// <summary>false 時只列出目前所在區域的重播檔。</summary>
        internal bool AllTerritories;
    }

    /// <summary>
    /// 重播檔的整理（繁中服分支新增）：永久保留＝移到 Replays\Kept\。
    /// 自動清理（<see cref="SimReplayFiles.Prune"/>）只看 Replays 本層，所以 Kept 裡的檔案不會被刪，也不算在保留數量裡。
    /// </summary>
    internal static class ReplayLibrary
    {
        internal const string KeptFolderName = "Kept";

        internal static string KeptDirectory(string directory) => System.IO.Path.Combine(directory, KeptFolderName);

        internal static bool IsKept(string directory, string path)
            => string.Equals(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)).TrimEnd('\\', '/'),
                System.IO.Path.GetFullPath(KeptDirectory(directory)).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

        /// <summary>Replays 本層與 Kept 裡的重播檔；檔名開頭是開始時間，新的在上。</summary>
        internal static IReadOnlyList<ReplayFileEntry> List(string directory)
        {
            var entries = new List<ReplayFileEntry>();
            Collect(directory, false, entries);
            Collect(KeptDirectory(directory), true, entries);
            return entries.OrderByDescending(entry => entry.FileName, StringComparer.Ordinal).ToList();
        }

        private static void Collect(string directory, bool kept, List<ReplayFileEntry> entries)
        {
            if (!Directory.Exists(directory))
                return;
            foreach (var path in Directory.GetFiles(directory, "*" + SimReplayFiles.Extension))
                if (string.Equals(System.IO.Path.GetExtension(path), SimReplayFiles.Extension, StringComparison.OrdinalIgnoreCase))
                    entries.Add(new ReplayFileEntry { Path = path, Kept = kept });
        }

        /// <summary>移到 Kept（同名時加 _2、_3……）；已經在 Kept 裡就不動。回傳新的路徑。</summary>
        internal static string Keep(string directory, string path)
        {
            if (IsKept(directory, path))
                return path;
            var kept = KeptDirectory(directory);
            Directory.CreateDirectory(kept);
            var target = SimReplayFiles.UniquePath(kept, System.IO.Path.GetFileName(path));
            ReplayPictures.Move(path, target);
            return target;
        }

        /// <summary>從 Kept 移回 Replays 本層（之後會照一般規則被自動清理）。回傳新的路徑。</summary>
        internal static string Unkeep(string directory, string path)
        {
            if (!IsKept(directory, path))
                return path;
            Directory.CreateDirectory(directory);
            var target = SimReplayFiles.UniquePath(directory, System.IO.Path.GetFileName(path));
            ReplayPictures.Move(path, target);
            return target;
        }

        /// <summary>這個重播檔要不要出現在清單裡。</summary>
        internal static bool Matches(ReplaySummary summary, bool kept, ReplayListFilter filter, uint territory)
        {
            if (summary == null)
                return false;
            filter = filter ?? new ReplayListFilter();
            if (!filter.AllTerritories && summary.Get("territory") != territory.ToString(CultureInfo.InvariantCulture))
                return false;
            if (filter.OnlyKept && !kept)
                return false;
            if (filter.OnlyFailed && summary.End?.Result != "failed")
                return false;
            return true;
        }
    }

    /// <summary>
    /// 重播檔的備註（繁中服分支新增）：存在 Replays\notes.txt，一行一筆「檔名 Tab 備註」，UTF-8 帶 BOM。
    /// 用檔名當鍵，檔案移到 Kept 或移回來時備註跟著走。
    /// </summary>
    internal sealed class ReplayNotes
    {
        internal const string FileName = "notes.txt";

        private readonly Dictionary<string, string> _notes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal static ReplayNotes Load(string directory)
        {
            var notes = new ReplayNotes();
            var path = System.IO.Path.Combine(directory, FileName);
            if (!File.Exists(path))
                return notes;

            foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
            {
                var tab = line.IndexOf('\t');
                if (tab <= 0)
                    continue;
                var note = Sanitize(line.Substring(tab + 1));
                if (note.Length > 0)
                    notes._notes[line.Substring(0, tab)] = note;
            }

            return notes;
        }

        internal string Get(string fileName)
            => fileName != null && _notes.TryGetValue(fileName, out var note) ? note : null;

        /// <summary>空白的備註等於刪除。</summary>
        internal void Set(string fileName, string note)
        {
            if (string.IsNullOrEmpty(fileName))
                return;
            note = Sanitize(note);
            if (note.Length == 0)
                _notes.Remove(fileName);
            else
                _notes[fileName] = note;
        }

        /// <summary>寫回 notes.txt；existingFileNames 以外（已經刪掉的重播檔）的備註一併清掉。</summary>
        internal void Save(string directory, IEnumerable<string> existingFileNames)
        {
            var existing = new HashSet<string>(existingFileNames ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var orphan in _notes.Keys.Where(name => !existing.Contains(name)).ToList())
                _notes.Remove(orphan);

            Directory.CreateDirectory(directory);
            var lines = _notes.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "\t" + pair.Value);
            File.WriteAllLines(System.IO.Path.Combine(directory, FileName), lines, new UTF8Encoding(true));
        }

        /// <summary>Tab 與換行換成空白、去掉前後空白，避免破壞一行一筆的格式。</summary>
        internal static string Sanitize(string note)
        {
            if (string.IsNullOrEmpty(note))
                return string.Empty;
            var builder = new StringBuilder(note.Length);
            var lastWasSpace = false;
            foreach (var c in note)
            {
                var space = c == '\t' || c == '\r' || c == '\n';
                if (space)
                {
                    if (!lastWasSpace)
                        builder.Append(' ');
                    lastWasSpace = true;
                    continue;
                }
                builder.Append(c);
                lastWasSpace = c == ' ';
            }

            return builder.ToString().Trim();
        }
    }
}
