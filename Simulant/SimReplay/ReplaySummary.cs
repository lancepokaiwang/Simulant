using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Simulant.SimReplay
{
    /// <summary>位子編號轉職能簡稱（繁中服分支新增）；和日誌的稱呼相同。</summary>
    internal static class ReplayRoles
    {
        private static readonly string[] Names8 = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        private static readonly string[] Names4 = { "T", "H", "D1", "D2" };

        internal static string Slot(int slot, int partySize = 8)
        {
            var names = partySize == 4 ? Names4 : Names8;
            return slot >= 0 && slot < names.Length ? names[slot] : "#" + slot.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>重播清單的一列（繁中服分支新增）。</summary>
    internal sealed class ReplayListRow
    {
        internal string Started, Preset, Role, Mode, Seed, Result, Length, Plugin, FileName;
    }

    /// <summary>
    /// 不讀整個重播檔就取得清單要顯示的資訊（繁中服分支新增）：開頭的 H 行，以及檔尾 8 KB 裡的 END 與最後一筆軌跡。
    /// </summary>
    internal sealed class ReplaySummary
    {
        private const int HeadLineLimit = 20000;
        private const int TailBytes = 8192;

        internal string Path { get; private set; }
        internal string FileName => System.IO.Path.GetFileName(Path);
        internal IReadOnlyDictionary<string, string> Header { get; private set; } = new Dictionary<string, string>();
        /// <summary>沒有 END 行時為 null（檔案不完整）。</summary>
        internal EndEntry End { get; private set; }
        internal bool HasTrack { get; private set; }
        /// <summary>檔尾最後一筆隊員取樣的時間；沒有時為 null。</summary>
        internal double? LastSampleTime { get; private set; }

        internal string Get(string key) => Header.TryGetValue(key, out var value) ? value : null;

        internal static ReplaySummary Read(string path)
        {
            var summary = new ReplaySummary { Path = path };
            var text = new StringBuilder();
            string endLine = null, lastParty = null;

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                using (var reader = new StreamReader(stream, Encoding.UTF8, true, 4096, leaveOpen: true))
                {
                    var first = reader.ReadLine() ?? throw new FormatException("重播檔是空的。");
                    text.AppendLine(first);
                    string line;
                    for (var count = 0; count < HeadLineLimit && (line = reader.ReadLine()) != null; count++)
                    {
                        if (line.StartsWith(SimReplayLines.HeaderKind + "\t", StringComparison.Ordinal))
                            text.AppendLine(line);
                        else if (line.StartsWith(SimReplayLines.PartyKind + "\t", StringComparison.Ordinal))
                        {
                            summary.HasTrack = true;
                            break;
                        }
                    }
                }

                var length = stream.Length;
                var start = Math.Max(0, length - TailBytes);
                stream.Seek(start, SeekOrigin.Begin);
                var buffer = new byte[length - start];
                var read = 0;
                while (read < buffer.Length)
                {
                    var n = stream.Read(buffer, read, buffer.Length - read);
                    if (n <= 0)
                        break;
                    read += n;
                }

                var tail = Encoding.UTF8.GetString(buffer, 0, read);
                var lines = tail.Split('\n');
                // 第一段可能是被切斷的一行；最後一段沒有換行時是寫到一半的行。
                var from = start > 0 ? 1 : 0;
                var to = tail.EndsWith("\n", StringComparison.Ordinal) ? lines.Length : lines.Length - 1;
                for (var i = from; i < to; i++)
                {
                    var line = lines[i].TrimEnd('\r');
                    if (line.StartsWith(SimReplayLines.EndKind + "\t", StringComparison.Ordinal))
                        endLine = line;
                    else if (line.StartsWith(SimReplayLines.PartyKind + "\t", StringComparison.Ordinal))
                        lastParty = line;
                }
            }

            if (endLine != null)
                text.AppendLine(endLine);

            var record = SimReplayReader.Read(new StringReader(text.ToString()));
            summary.Header = record.Header;
            summary.End = record.End;
            if (lastParty != null)
            {
                summary.HasTrack = true;
                var fields = lastParty.Split('\t');
                if (fields.Length > 1 && double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var t))
                    summary.LastSampleTime = t;
            }

            return summary;
        }

        /// <summary>
        /// 重播清單右鍵「複製種子碼」用（繁中服分支新增，2026-12-14，使用者要求）：貼到主畫面種子欄的文字。
        /// 種子欄只接受 0 到 2147483647 的數字（PresetControl 用 NumberStyles.None 解析），不符合時是 null。
        /// </summary>
        internal string SeedForCopy()
        {
            var text = Get("seed")?.Trim();
            return text != null && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seed)
                ? seed.ToString(CultureInfo.InvariantCulture) : null;
        }

        internal ReplayListRow Describe()
        {
            var partySize = int.TryParse(Get("partySize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var size) ? size : 8;
            var role = int.TryParse(Get("self"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var self)
                ? ReplayRoles.Slot(self, partySize) : "？";
            return new ReplayListRow
            {
                Started = Get("started") ?? string.Empty,
                Preset = Get("presetName") ?? Get("preset") ?? string.Empty,
                Role = role,
                Mode = Get("demo") == "1" ? "示範" : "一般",
                Seed = Get("seed") ?? string.Empty,
                Result = ResultText(),
                Length = LengthText(End?.T ?? LastSampleTime),
                Plugin = Get("plugin") ?? string.Empty,
                FileName = FileName
            };
        }

        private string ResultText()
        {
            if (End == null)
                return "不完整";

            var at = string.Format(CultureInfo.InvariantCulture, "（第 {0:0} 秒）", Math.Floor(End.T));
            var reason = FirstLine(End.Reason);
            switch (End.Result)
            {
                case "completed": return "完成";
                case "failed": return "失敗" + at + (reason.Length > 0 ? "：" + reason : string.Empty);
                case "error": return "錯誤" + at + (reason.Length > 0 ? "：" + reason : string.Empty);
                case "stopped": return "中途停止" + at;
                default: return End.Result + at;
            }
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            var end = text.IndexOfAny(new[] { '\r', '\n' });
            return end < 0 ? text : text.Substring(0, end);
        }

        internal static string LengthText(double? seconds)
        {
            if (!seconds.HasValue)
                return "—";
            var total = (int)Math.Floor(Math.Max(0, seconds.Value));
            return total >= 3600
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", total / 3600, total / 60 % 60, total % 60)
                : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", total / 60, total % 60);
        }
    }

    internal sealed class ReplayPreflightResult
    {
        internal readonly List<string> Errors = new List<string>();
        internal readonly List<string> Warnings = new List<string>();
        internal bool CanStart => Errors.Count == 0;
    }

    /// <summary>開始重播前的檢查（繁中服分支新增）：錯誤不能開始；警告讓使用者決定要不要繼續。</summary>
    internal static class ReplayPreflight
    {
        internal static ReplayPreflightResult Check(ReplaySummary summary, uint currentTerritory, string currentPlugin,
            bool presetExists, bool presetIsSolo)
        {
            var result = new ReplayPreflightResult();
            var territory = summary.Get("territory");
            if (!uint.TryParse(territory, NumberStyles.Integer, CultureInfo.InvariantCulture, out var recorded) || recorded != currentTerritory)
                result.Errors.Add("目前所在的區域和紀錄不同（紀錄的區域編號 " + (territory ?? "不明") + "），請先進入同一個區域再重播。");
            if (!presetExists)
                result.Errors.Add("找不到紀錄的預設「" + (summary.Get("presetName") ?? summary.Get("preset") ?? "不明") + "」，可能已經改名或移除。");
            if (presetIsSolo)
                result.Errors.Add("單人練習的預設不支援重播。");
            if (!summary.HasTrack)
                result.Errors.Add("重播檔裡沒有走位軌跡（模擬開始後很快就結束了）。");

            var plugin = summary.Get("plugin");
            if (!string.Equals(plugin, currentPlugin, StringComparison.Ordinal))
                result.Warnings.Add("插件版本不同（紀錄 " + (plugin ?? "不明") + "，目前 " + currentPlugin + "）：機制可能已經改過，結果可能和當時不同。");
            if (summary.End == null)
                result.Warnings.Add("重播檔不完整（記錄途中插件或遊戲結束了），只能播到檔案結束的地方。");
            return result;
        }
    }
}
