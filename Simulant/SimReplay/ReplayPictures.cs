using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Simulant.SimReplay
{
    // 只用已開啟的本機檔案路徑與判定時間，絕不從錄影內容讀取檔案路徑。
    internal static class ReplayPictures
    {
        private const string Prefix = "Simulant-failure-";
        internal static string Folder(string replay) => Path.ChangeExtension(replay, null);
        internal static string Picture(string replay, double seconds)
            => Path.Combine(Folder(replay), Prefix + SimReplayFormat.Num(seconds) + ".jpg");

        internal static bool Plain(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

        private static string[] Images(string folder)
        {
            if (!Directory.Exists(folder) || !Plain(folder)) return Array.Empty<string>();
            return Directory.GetFiles(folder, Prefix + "*.jpg").Where(path =>
            {
                var name = Path.GetFileNameWithoutExtension(path).Substring(Prefix.Length);
                return double.TryParse(name, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var t) && !double.IsNaN(t) && !double.IsInfinity(t) &&
                    string.Equals(Path.GetFileName(path), Prefix + SimReplayFormat.Num(t) + ".jpg", StringComparison.Ordinal) && Plain(path);
            }).ToArray();
        }

        internal static void Remove(string replay, Action<string> remove)
        {
            var folder = Folder(replay);
            var images = Images(folder);
            foreach (var image in images) remove(image);
            if (images.Length > 0 && !Directory.EnumerateFileSystemEntries(folder).Any())
                Directory.Delete(folder, false);
        }

        internal static void Move(string source, string target)
        {
            var from = Folder(source);
            var to = Folder(target);
            var images = Images(from);
            File.Move(source, target);
            if (images.Length == 0) return;
            var moved = 0;
            try
            {
                Directory.CreateDirectory(to);
                if (!Plain(to)) throw new IOException("截圖目的地不可為連結。");
                foreach (var image in images)
                {
                    File.Move(image, Path.Combine(to, Path.GetFileName(image)));
                    moved++;
                }
            }
            catch
            {
                for (var i = moved - 1; i >= 0; i--)
                    File.Move(Path.Combine(to, Path.GetFileName(images[i])), images[i]);
                File.Move(target, source);
                throw;
            }
            try { Directory.Delete(from, false); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
