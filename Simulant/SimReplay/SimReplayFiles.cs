using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>重播檔的資料夾、檔名與保留數量（繁中服分支新增）。資料夾與檔名只用英數字。</summary>
    internal static class SimReplayFiles
    {
        /// <summary>建立在日誌資料夾（SimulantLogs）底下。</summary>
        internal const string FolderName = "Replays";
        internal const string Extension = ".simrec";
        /// <summary>只保留最近幾個重播檔。</summary>
        internal const int Keep = 50;
        private static bool Available(string path) => !File.Exists(path) &&
            (!string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase) ||
             !Directory.Exists(ReplayPictures.Folder(path)) && !File.Exists(ReplayPictures.Folder(path)));

        internal const string DebugFolder = "DemoDiagnostics";
        internal const string DebugExtension = ".simdebug";
        internal const int DebugKeep = 5;

        /// <summary>「開始時間_區域編號_種子.simrec」，例如 20261213-111336_1238_1366135771.simrec。</summary>
        internal static string FileName(DateTime startedAt, int territoryId, int seed)
            => string.Format(CultureInfo.InvariantCulture, "{0:yyyyMMdd-HHmmss}_{1}_{2}{3}", startedAt, territoryId, seed, Extension);

        /// <summary>同名檔案已存在時，在副檔名前加 _2、_3……</summary>
        internal static string UniquePath(string directory, string fileName)
        {
            var path = Path.Combine(directory, fileName);
            if (Available(path))
                return path;

            var stem = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            for (var counter = 2; ; counter++)
            {
                path = Path.Combine(directory, string.Format(CultureInfo.InvariantCulture, "{0}_{1}{2}", stem, counter, extension));
                if (Available(path))
                    return path;
            }
        }

        /// <summary>依檔名（開頭是時間）排序，刪掉最舊的重播檔直到剩 keep 個；其他檔案不動。回傳刪除數。</summary>
        internal static int Prune(string directory, int keep)
            => PruneFiles(directory, keep, Extension);

        internal static int PruneDiagnostics(string directory)
            => PruneFiles(directory, DebugKeep - 1, DebugExtension);

        private static int PruneFiles(string directory, int keep, string extension)
        {
            if (!Directory.Exists(directory))
                return 0;

            var files = Directory.GetFiles(directory, "*" + extension)
                .Where(path => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToArray();

            var deleted = 0;
            for (var i = 0; i < files.Length - Math.Max(0, keep); i++)
            {
                try
                {
                    File.Delete(files[i]);
                    deleted++;
                    if (extension == Extension)
                        ReplayPictures.Remove(files[i], File.Delete);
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
