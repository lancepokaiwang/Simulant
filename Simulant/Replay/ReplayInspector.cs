using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Simulant.Replay
{
    /// <summary>离线导出回放包清单；不连接客户端，也不执行记录中的任何动作。</summary>
    public static class ReplayInspector
    {
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        private sealed class PacketGroup
        {
            internal ushort Opcode;
            internal int Length;
            internal long Count;
            internal uint FirstMs, LastMs;
            internal ReplayPacketClassification Classification;
        }

        internal static string ValidateOutputDirectory(string input, string outputDirectory)
        {
            var output = Path.GetFullPath(outputDirectory);
            var comparedOutput = output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var sourceDirectory = Path.GetDirectoryName(input).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (string.Equals(comparedOutput, sourceDirectory, StringComparison.OrdinalIgnoreCase) ||
                comparedOutput.StartsWith(sourceDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("輸出目錄不能位於原始回放目錄內。", nameof(outputDirectory));

            if (Directory.Exists(output) || File.Exists(output))
                throw new IOException("輸出目錄已存在，請指定新目錄，避免覆蓋已有結果。");

            for (var ancestor = new DirectoryInfo(output); ancestor != null; ancestor = ancestor.Parent)
                if (ancestor.Exists && (ancestor.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("輸出路徑經過目錄連結，無法保證避開原始回放目錄，請使用實際目錄。");

            return output;
        }

        public static ReplayInspectionResult Export(string inputPath, string outputDirectory, string profile = null)
        {
            if (string.IsNullOrWhiteSpace(inputPath))
                throw new ArgumentException("請指定回放檔案。", nameof(inputPath));

            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ArgumentException("請指定輸出目錄。", nameof(outputDirectory));

            var input = Path.GetFullPath(inputPath);
            var output = ValidateOutputDirectory(input, outputDirectory);

            // 提前检查参数，避免无效版本选项留下输出文件。
            ReplayPacketCatalog.Classify(0, 0, 0, profile);

            // 同一个只读句柄负责摘要和解析，导出期间不允许文件被写入或替换。
            using (var stream = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                string hash;

                using (var sha = SHA256.Create())
                    hash = Hex(sha.ComputeHash(stream));

                stream.Position = 0;

                using (var reader = new ReplayReader(stream, true))
                {
                    Directory.CreateDirectory(output);
                    var result = new ReplayInspectionResult
                    {
                        OutputDirectory = output,
                        Sha256 = hash
                    };
                    var groups = new Dictionary<string, PacketGroup>();
                    var classifications = new Dictionary<ReplayPacketConfidence, long>();
                    var objects = new HashSet<uint>();
                    var chapterBoundaries = new HashSet<uint>();
                    var chapterOffsets = new HashSet<uint>(reader.Chapters.Select(c => c.Offset));
                    uint previousMs = 0;
                    long backwards = 0;
                    var files = new[]
                    {
                        "packets.csv",
                        "opcodes.csv",
                        "chapters.csv",
                        "summary.md"
                    };

                    try
                    {
                        using (var writer = NewWriter(Path.Combine(output, "packets.csv.partial")))
                        {
                            Csv(writer, "序號", "檔案偏移", "時間毫秒", "時間", "物件ID", "opcode", "負載位元組數", "型別", "識別等級", "候選型別", "依據", "負載前32位元組");

                            foreach (var packet in reader.ReadPackets())
                            {
                                var key = packet.Opcode.ToString("X4", Culture) + "/" + packet.Payload.Length.ToString(Culture);

                                if (!groups.TryGetValue(key, out var group))
                                {
                                    group = new PacketGroup
                                    {
                                        Opcode = packet.Opcode,
                                        Length = packet.Payload.Length,
                                        FirstMs = packet.TimestampMs,
                                        Classification = ReplayPacketCatalog.Classify(reader.Header.GameVersion, packet.Opcode, packet.Payload.Length, profile)
                                    };
                                    groups.Add(key, group);
                                }

                                group.Count++;
                                group.LastMs = packet.TimestampMs;
                                var classification = group.Classification;
                                classifications.TryGetValue(classification.Confidence, out var classifiedCount);
                                classifications[classification.Confidence] = classifiedCount + 1;

                                if (result.PacketCount != 0 && packet.TimestampMs < previousMs)
                                    backwards++;

                                previousMs = packet.TimestampMs;
                                result.LastTimestampMs = packet.TimestampMs;
                                result.MaxTimestampMs = Math.Max(result.MaxTimestampMs, packet.TimestampMs);
                                result.PacketCount++;
                                objects.Add(packet.ObjectId);
                                var relativeOffset = packet.Offset - reader.DataOffset;

                                if (relativeOffset <= uint.MaxValue && chapterOffsets.Contains((uint)relativeOffset))
                                    chapterBoundaries.Add((uint)relativeOffset);

                                Csv(writer, packet.Index, "0x" + packet.Offset.ToString("X", Culture), packet.TimestampMs,
                                    FormatTime(packet.TimestampMs), "0x" + packet.ObjectId.ToString("X8", Culture),
                                    "0x" + packet.Opcode.ToString("X4", Culture), packet.Payload.Length,
                                    classification.Name ?? "", ConfidenceText(classification.Confidence),
                                    string.Join(" / ", classification.Candidates),
                                    string.IsNullOrEmpty(classification.Profile) ? "未指定版本；詳見 opcode 彙總" : classification.Profile + "；詳見 opcode 彙總",
                                    Hex(packet.Payload, Math.Min(32, packet.Payload.Length)));
                            }
                        }

                        result.OpcodeCount = groups.Values.Select(g => g.Opcode).Distinct().Count();

                        using (var writer = NewWriter(Path.Combine(output, "opcodes.csv.partial")))
                        {
                            Csv(writer, "opcode", "負載位元組數", "條數", "首次時間", "末次時間", "型別", "識別等級", "候選型別", "依據", "來源");

                            foreach (var group in groups.Values.OrderByDescending(g => g.Count).ThenBy(g => g.Opcode).ThenBy(g => g.Length))
                                Csv(writer, "0x" + group.Opcode.ToString("X4", Culture), group.Length, group.Count,
                                    FormatTime(group.FirstMs), FormatTime(group.LastMs), group.Classification.Name ?? "",
                                    ConfidenceText(group.Classification.Confidence), string.Join(" / ", group.Classification.Candidates),
                                    group.Classification.Evidence, group.Classification.SourceUrl);
                        }

                        using (var writer = NewWriter(Path.Combine(output, "chapters.csv.partial")))
                        {
                            Csv(writer, "章節", "型別原值", "包流偏移", "時間毫秒", "時間", "指向記錄邊界");

                            foreach (var chapter in reader.Chapters)
                                Csv(writer, chapter.Index, chapter.Type, "0x" + chapter.Offset.ToString("X", Culture),
                                    chapter.TimestampMs, FormatTime(chapter.TimestampMs), chapterBoundaries.Contains(chapter.Offset) ? "是" : "否");
                        }

                        WriteSummary(Path.Combine(output, "summary.md.partial"), input, reader, result, profile,
                            groups.Values.ToArray(), classifications, objects.Count, backwards, chapterBoundaries);

                        // 只有整个包流验证结束，才发布没有 partial 后缀的清单。
                        foreach (var file in files)
                            File.Move(Path.Combine(output, file + ".partial"), Path.Combine(output, file));

                        return result;
                    }
                    catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException)
                    {
                        throw new IOException("回放清單生成失敗；目錄中的 .partial 檔案不是完整結果：" + output + "。" + ex.Message, ex);
                    }
                }
            }
        }

        private static void WriteSummary(string path, string input, ReplayReader reader, ReplayInspectionResult result,
            string profile, PacketGroup[] groups, Dictionary<ReplayPacketConfidence, long> classifications,
            int objectCount, long backwards, HashSet<uint> chapterBoundaries)
        {
            using (var writer = NewWriter(path))
            {
                var header = reader.Header;
                writer.WriteLine("# 回放網路包清單\n");
                writer.WriteLine("- 輸入：`" + Path.GetFileName(input) + "`");
                writer.WriteLine("- SHA-256：`" + result.Sha256 + "`");
                writer.WriteLine("- 檔案大小：" + reader.Length.ToString(Culture) + " 位元組；資料起點：`0x" + reader.DataOffset.ToString("X", Culture) + "`");
                writer.WriteLine("- 回放格式：" + header.FormatVersion + "；內部構建號：`0x" + header.GameVersion.ToString("X8", Culture) + "`（" + header.GameVersion + "）");
                writer.WriteLine("- 錄製時間：" + header.TimestampUtc.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss zzz", Culture));
                writer.WriteLine("- 副本匹配條件 ID：" + header.ContentFinderConditionId);
                writer.WriteLine("- 記錄：" + result.PacketCount + " 條；opcode：" + result.OpcodeCount + " 種；opcode／長度組合：" + groups.Length + " 種；物件 ID：" + objectCount + " 個");
                writer.WriteLine("- 包流最大時間：" + FormatTime(result.MaxTimestampMs) + "；末條時間：" + FormatTime(result.LastTimestampMs));
                writer.WriteLine("- 檔案頭總時長／顯示時長：" + header.DeclaredDurationMs + " / " + header.DisplayedDurationMs + " 毫秒；宣告資料長度：" + header.DeclaredDataLength);
                writer.WriteLine("- 章節：" + reader.Chapters.Count + "；時間回退：" + backwards + " 次（保持檔案順序）");
                writer.WriteLine("- opcode 版本選項：" + (string.IsNullOrEmpty(profile) ? "未指定，僅列出候選" : profile + "（指定版本，尚未驗證回放內部構建號與版本表的對應關係）"));
                writer.WriteLine();

                if (header.DeclaredDataLength == 0 || header.DeclaredDurationMs == 0)
                    writer.WriteLine("檔案頭的長度或時長為零，可能未完成錄製收尾；本次依據實際檔案邊界讀取，不能用頭部零值判斷沒有戰鬥。包流已完整掃描至檔案末尾。\n");

                if (header.DeclaredDataLength != 0 && header.DeclaredDataLength != reader.Length - reader.DataOffset)
                    writer.WriteLine("檔案頭宣告的資料長度與實際包流長度不同；本次保留全部記錄，未依據宣告長度截斷。\n");

                if (reader.Chapters.Any(c => !chapterBoundaries.Contains(c.Offset)))
                    writer.WriteLine("部分章節未指向有效記錄起點，詳見 chapters.csv；不能直接使用這些章節跳轉。\n");

                writer.WriteLine("## 識別結果\n");

                foreach (var item in classifications.OrderBy(p => p.Key))
                    writer.WriteLine("- " + ConfidenceText(item.Key) + "：" + item.Value + " 條");

                writer.WriteLine("\n版本表匹配仍以所選版本為前提。僅有相同長度不能確認型別；未知包和長度衝突保留原始 opcode、偏移和負載預覽，不會生成可執行模擬動作。\n");
                writer.WriteLine("## 包型別分佈\n");
                writer.WriteLine("| opcode | 負載位元組 | 條數 | 型別或候選 | 依據 | 首次 | 末次 |\n| --- | ---: | ---: | --- | --- | --- | --- |");

                foreach (var group in groups.OrderByDescending(g => g.Count).ThenBy(g => g.Opcode).ThenBy(g => g.Length))
                    writer.WriteLine("| 0x" + group.Opcode.ToString("X4", Culture) + " | " + group.Length + " | " + group.Count + " | " +
                        (string.IsNullOrEmpty(group.Classification.Name) ? string.Join(" / ", group.Classification.Candidates) : group.Classification.Name).Replace("|", "\\|") + " | " +
                        ConfidenceText(group.Classification.Confidence) + " | " + FormatTime(group.FirstMs) + " | " + FormatTime(group.LastMs) + " |");

                writer.WriteLine("\n## 後續時間軸提取\n");
                writer.WriteLine("這一階段產出包清單，不直接執行回放。後續需要按確認的包佈局提取實體生命週期、位置與朝向、讀條與技能結算、ActorControl 子事件、Director 與場景效果，再將原始實體 ID 對映為本次模擬實體。\n");
                writer.WriteLine("DirectorUpdate 可出現在 ActorControlSelf 的子類別中，也存在獨立 Director 包；應檢查子類別與引數，不能只按 opcode 名稱過濾。ActionEffect 同時含動畫、目標和結算資訊，後續需要區分演出重現與傷害模擬。初始狀態、狀態效果和場地物件也可能是還原機制所必需的資料。\n");
                writer.WriteLine("- [逐條清單](packets.csv)：按檔案順序，含時間、物件、opcode、長度、識別依據與負載前 32 位元組。\n- [opcode 彙總](opcodes.csv)：按 opcode 和長度分別計數，含來源連結。\n- [章節清單](chapters.csv)：保留原始章節型別並檢查偏移。\n");
                writer.WriteLine("讀取結構參考：[Hypostasis FFXIVReplay](https://github.com/UnknownX7/Hypostasis/blob/c230760c7bbc85a6e37b8477012dcd92ab700dc7/Game/Structures/FFXIVReplay.cs)。opcode 來源與證據儲存在彙總清單中。原始檔案僅以只讀方式開啟，未上傳或修改。");
            }
        }

        private static string ConfidenceText(ReplayPacketConfidence confidence)
        {
            switch (confidence)
            {
                case ReplayPacketConfidence.LengthCandidate:
                    return "僅長度候選";
                case ReplayPacketConfidence.OpcodeCandidate:
                    return "版本未指定的 opcode 候選";
                case ReplayPacketConfidence.SelectedProfileCandidate:
                    return "指定版本候選，長度待核對";
                case ReplayPacketConfidence.SelectedProfileMatch:
                    return "指定版本 opcode 與長度匹配";
                case ReplayPacketConfidence.LengthConflict:
                    return "版本表與長度衝突";
                case ReplayPacketConfidence.RecordMarker:
                    return "回放擴充套件記錄";
                default:
                    return "未知";
            }
        }

        private static StreamWriter NewWriter(string path) => new StreamWriter(path, false, new UTF8Encoding(true));

        private static void Csv(TextWriter writer, params object[] values)
        {
            // 所有字段均加引号，避免多候选、说明和路径中的分隔符破坏列结构。
            writer.WriteLine(string.Join(",", values.Select(value => "\"" + Convert.ToString(value, Culture).Replace("\"", "\"\"") + "\"")));
        }

        private static string Hex(byte[] bytes, int count = -1)
            => bytes.Length == 0 || count == 0 ? "" : BitConverter.ToString(bytes, 0, count < 0 ? bytes.Length : count).Replace("-", "");

        private static string FormatTime(uint ms)
            => string.Format(Culture, "{0:D2}:{1:D2}:{2:D2}.{3:D3}", ms / 3600000, ms / 60000 % 60, ms / 1000 % 60, ms % 1000);
    }

    public sealed class ReplayInspectionResult
    {
        public string OutputDirectory { get; internal set; }
        public string Sha256 { get; internal set; }
        public long PacketCount { get; internal set; }
        public int OpcodeCount { get; internal set; }
        public uint MaxTimestampMs { get; internal set; }
        public uint LastTimestampMs { get; internal set; }
    }
}
