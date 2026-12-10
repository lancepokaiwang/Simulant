using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace Simulant.Replay
{
    internal static class ReplayConversion
    {
        internal const uint AuditedBuild = 0x00D975C9;
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        private sealed class Group
        {
            internal ReplayPacket First;
            internal ReplayPacket Last;
            internal readonly long[] Counts = new long[4];

            internal void Track(ReplayPacket packet, ReplayPacketUse use)
            {
                if (First == null)
                    First = packet;
                Last = packet;
                Counts[(int)use]++;
            }
        }

        /// <summary>核对整份录像。JSON 和底稿使用指定区间，区间两端均包含。</summary>
        internal static void Convert(string inputPath, string outputDirectory, string profile, uint startMs, uint endMs)
        {
            if (profile != ReplayPacketCatalog.China758Profile)
                throw new ArgumentException("回放轉換目前支援已核對的 CN7.58。");
            if (endMs < startMs)
                throw new ArgumentException("區間結束時間必須大於或等於開始時間。");

            var input = Path.GetFullPath(inputPath);
            var output = ReplayInspector.ValidateOutputDirectory(input, outputDirectory);
            using (var stream = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create())
            {
                var hash = Hex(sha.ComputeHash(stream));
                stream.Position = 0;
                using (var reader = new ReplayReader(stream, true))
                {
                    if (reader.Header.GameVersion != AuditedBuild)
                        throw new InvalidDataException($"該錄影的構建號為 0x{reader.Header.GameVersion:X8}。當前轉換器已核對的構建為 0x{AuditedBuild:X8}。");

                    var document = new ReplayTimelineDocument
                    {
                        Source = new ReplayOrigin
                        {
                            File = Path.GetFileName(input),
                            Sha256 = hash,
                            Profile = profile,
                            Build = reader.Header.GameVersion,
                            Format = reader.Header.FormatVersion
                        },
                        DutyId = reader.Header.ContentFinderConditionId,
                        StartMs = startMs,
                        EndMs = endMs
                    };
                    Export(reader, document, output);
                }
            }
        }

        private static void Export(ReplayReader reader, ReplayTimelineDocument document, string output)
        {
            var decoder = new ReplayTimelineDecoder(document);
            var groups = new Dictionary<int, Group>();
            var controls = new Dictionary<int, Group>();
            var classifications = new Dictionary<int, ReplayPacketClassification>();
            var initialCaptured = false;
            var maxMs = 0u;
            var previousMs = 0u;
            var regressions = 0L;
            var count = 0L;

            Directory.CreateDirectory(output);
            using (var unresolved = Writer(output, "unresolved.tsv"))
            {
                unresolved.WriteLine("記錄\t偏移\t時間毫秒\t操作碼\t型別\t長度\t物件ID\t正文HEX");
                foreach (var packet in reader.ReadPackets())
                {
                    if (!initialCaptured && packet.TimestampMs >= document.StartMs)
                    {
                        decoder.CaptureInitial();
                        initialCaptured = true;
                    }

                    count++;
                    maxMs = Math.Max(maxMs, packet.TimestampMs);
                    if (packet.TimestampMs < previousMs)
                        regressions++;
                    previousMs = packet.TimestampMs;

                    var key = packet.Opcode << 16 | packet.Payload.Length;
                    if (!classifications.TryGetValue(key, out var classification))
                    {
                        classification = ReplayPacketCatalog.Classify(document.Source.Build, packet.Opcode,
                            packet.Payload.Length, document.Source.Profile);
                        classifications.Add(key, classification);
                    }

                    var use = decoder.Read(packet, classification.Name);
                    Track(groups, key, packet, use);
                    if (classification.Name.StartsWith("ActorControl", StringComparison.Ordinal) && packet.Payload.Length >= 2)
                        Track(controls, packet.Opcode << 16 | ReplayReader.UInt16(packet.Payload, 0), packet, use);
                    if (use == ReplayPacketUse.Unresolved)
                        WriteUnresolved(unresolved, packet, classification.Name);
                }
            }

            if (!initialCaptured || count == 0)
                throw new InvalidDataException("指定區間開始時間超出回放記錄的時間範圍。");
            document.EndMs = Math.Min(document.EndMs, maxMs);
            decoder.PruneUnusedEntities();

            using (var stream = File.Create(Path.Combine(output, "timeline.json.partial")))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Utf8, false, true, "  "))
                Serializer().WriteObject(writer, document);

            ReplayTimelineGenerator generator;
            using (var writer = Writer(output, "timeline.g.cs"))
            {
                generator = new ReplayTimelineGenerator(document, writer);
                generator.Write();
            }

            WriteCoverage(output, groups, controls, classifications);
            WriteSummary(output, reader, document, groups, controls, classifications, count, regressions, generator);
            foreach (var file in new[] { "timeline.json", "timeline.g.cs", "packets.tsv", "actor-control.tsv", "unresolved.tsv", "summary.md" })
                File.Move(Path.Combine(output, file + ".partial"), Path.Combine(output, file));
        }

        /// <summary>用已经编辑的 JSON 重新生成 C#，无需重新读取原录像。</summary>
        internal static void Generate(string inputPath, string outputPath)
        {
            ReplayTimelineDocument document;
            using (var input = File.OpenRead(inputPath))
                document = Serializer().ReadObject(input) as ReplayTimelineDocument;
            if (document?.SchemaVersion != ReplayTimelineDocument.CurrentSchemaVersion)
                throw new InvalidDataException("不支援此時間軸 JSON 的 SchemaVersion。");
            if (document.Entities == null || document.InitialState == null || document.Events == null ||
                document.InitialState.Concat(document.Events).Any(e => e == null || string.IsNullOrEmpty(e.Kind) || e.TimeMs < 0))
                throw new InvalidDataException("時間軸 JSON 缺失實體表或事件欄位，或包含負時間。");

            var path = Path.GetFullPath(outputPath);
            if (File.Exists(path) || Directory.Exists(path))
                throw new IOException("生成目標已存在，請指定新的 C# 檔案。");

            using (var draft = new StringWriter(Culture))
            {
                new ReplayTimelineGenerator(document, draft).Write();
                using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(output, Utf8))
                    writer.Write(draft.ToString());
            }
        }

        private static DataContractJsonSerializer Serializer()
        {
            return new DataContractJsonSerializer(typeof(ReplayTimelineDocument), new DataContractJsonSerializerSettings
            {
                MaxItemsInObjectGraph = int.MaxValue
            });
        }

        private static void Track(Dictionary<int, Group> groups, int key, ReplayPacket packet, ReplayPacketUse use)
        {
            if (!groups.TryGetValue(key, out var group))
            {
                group = new Group();
                groups.Add(key, group);
            }

            group.Track(packet, use);
        }

        private static void WriteUnresolved(TextWriter writer, ReplayPacket p, string name)
        {
            writer.WriteLine(FormattableString.Invariant($"{p.Index}\t0x{p.Offset:X}\t{p.TimestampMs}\t0x{p.Opcode:X4}\t{name}\t{p.Payload.Length}\t0x{p.ObjectId:X8}\t{Hex(p.Payload)}"));
        }

        private static void WriteCoverage(string output, Dictionary<int, Group> groups, Dictionary<int, Group> controls,
            Dictionary<int, ReplayPacketClassification> classifications)
        {
            const string Counts = "時間軸\t參考\t過濾\t待核對\t首次毫秒\t末次毫秒\t第一條偏移";
            using (var writer = Writer(output, "packets.tsv"))
            {
                writer.WriteLine("操作碼\t長度\t型別\t識別\t候選\t" + Counts);
                foreach (var entry in groups.OrderBy(pair => pair.Value.First.Opcode).ThenBy(pair => pair.Value.First.Payload.Length))
                {
                    var p = entry.Value.First;
                    var c = classifications[entry.Key];
                    writer.WriteLine(FormattableString.Invariant($"0x{p.Opcode:X4}\t{p.Payload.Length}\t{c.Name}\t{c.Confidence}\t{string.Join(" / ", c.Candidates)}\t{GroupText(entry.Value)}"));
                }
            }

            using (var writer = Writer(output, "actor-control.tsv"))
            {
                writer.WriteLine("操作碼\t子型別\t含義\t" + Counts);
                foreach (var entry in controls.OrderBy(pair => pair.Key))
                {
                    var category = (ushort)entry.Key;
                    writer.WriteLine(FormattableString.Invariant($"0x{entry.Value.First.Opcode:X4}\t0x{category:X4}\t{ReplayTimelineDecoder.ControlName(category)}\t{GroupText(entry.Value)}"));
                }
            }
        }

        private static string GroupText(Group group)
        {
            return FormattableString.Invariant($"{string.Join("\t", group.Counts)}\t{group.First.TimestampMs}\t{group.Last.TimestampMs}\t0x{group.First.Offset:X}");
        }

        private static void WriteSummary(string output, ReplayReader reader, ReplayTimelineDocument document,
            Dictionary<int, Group> groups, Dictionary<int, Group> controls, Dictionary<int, ReplayPacketClassification> classifications,
            long count, long regressions, ReplayTimelineGenerator generator)
        {
            using (var writer = Writer(output, "summary.md"))
            {
                writer.WriteLine("# 回放轉換報告");
                writer.WriteLine();
                writer.WriteLine($"- 來源 {document.Source.File}，SHA-256 {document.Source.Sha256}。");
                writer.WriteLine($"- 容器格式 {document.Source.Format}，客戶端構建 0x{document.Source.Build:X8}，包版本 {document.Source.Profile}。");
                writer.WriteLine($"- 區域 {document.TerritoryId}，副本匹配編號 {document.DutyId}，分析視窗 {document.StartMs}–{document.EndMs} 毫秒。");
                writer.WriteLine($"- 全檔案 {count} 條記錄，{groups.Count} 個 opcode 與長度組合，{controls.Count} 個 ActorControl 包族與子型別組合，{regressions} 處原始時間回退。");
                writer.WriteLine($"- 全檔案用途計數為時間軸 {Total(groups, ReplayPacketUse.Timeline)}，參考 {Total(groups, ReplayPacketUse.Reference)}，過濾 {Total(groups, ReplayPacketUse.Filtered)}，待核對 {Total(groups, ReplayPacketUse.Unresolved)}。");
                writer.WriteLine($"- JSON 含 {document.Entities.Count} 個實體生命週期，{document.InitialState.Count} 條初始狀態，{document.Events.Count} 條區間事件。");
                writer.WriteLine($"- C# 寫入 {generator.NodeCount} 個排程節點，{generator.Pending.Values.Sum()} 條待核對註釋。");
                writer.WriteLine();
                writer.WriteLine("時間軸資料按記錄順序儲存。同毫秒的事件保留原順序。相對時間從區間起點計，座標使用 Z 高度。");
                writer.WriteLine("unresolved.tsv 儲存未歸一化記錄的完整負載和偏移，packets.tsv 與 actor-control.tsv 覆蓋全檔案。");
                writer.WriteLine("timeline.g.cs 用於複核後接入現有模擬，點名規則和機制判定由指令碼作者定義。");

                WriteEntrySummary(writer, document, groups, classifications);

                if (generator.Pending.Count > 0)
                {
                    writer.WriteLine();
                    writer.WriteLine("| 底稿待核對 | 事件數 |");
                    writer.WriteLine("| --- | ---: |");
                    foreach (var kind in generator.Pending.OrderByDescending(item => item.Value).ThenBy(item => item.Key))
                        writer.WriteLine($"| {kind.Key} | {kind.Value} |");
                }

                if (reader.Chapters.Count > 0)
                {
                    writer.WriteLine();
                    writer.WriteLine("| 章節 | 型別 | 毫秒 | 區內偏移 |");
                    writer.WriteLine("| ---: | ---: | ---: |");
                    foreach (var chapter in reader.Chapters)
                        writer.WriteLine($"| {chapter.Index} | {chapter.Type} | {chapter.TimestampMs} | 0x{chapter.Offset:X} |");
                }
            }
        }

        private static void WriteEntrySummary(TextWriter writer, ReplayTimelineDocument document,
            Dictionary<int, Group> groups, Dictionary<int, ReplayPacketClassification> classifications)
        {
            var packets = groups
                .Select(pair => (Group: pair.Value, Name: classifications[pair.Key].Name))
                .Select(entry => (entry.Group, entry.Name, Handling: DescribeEntries(entry.Name)))
                .Where(entry => entry.Handling != null)
                .OrderBy(entry => entry.Group.First.Opcode)
                .ThenBy(entry => entry.Group.First.Payload.Length)
                .ToArray();
            if (packets.Length == 0)
                return;

            writer.WriteLine();
            writer.WriteLine("| 多條目包與場地效果 | Opcode | 全回放包數 | 條目處理 |");
            writer.WriteLine("| --- | --- | ---: | --- |");
            foreach (var entry in packets)
                writer.WriteLine($"| {entry.Name} | 0x{entry.Group.First.Opcode:X4} | {entry.Group.Counts.Sum()} | {entry.Handling} |");

            if (packets.Any(entry => entry.Name.StartsWith("MapEffect", StringComparison.Ordinal)))
            {
                var initialMapEffects = document.InitialState.Count(e => e.MapSlot.HasValue);
                var mapEffects = document.Events.Count(e => e.Kind == "MapEffect");
                var mapStates = document.Events.Count(e => e.Kind == "MapEffectState");
                writer.WriteLine();
                writer.WriteLine($"所選區間的 JSON 含 {initialMapEffects} 項起始槽位狀態、{mapEffects} 條 MapEffect 和 {mapStates} 條 MapEffectState。");
            }
        }

        private static string DescribeEntries(string name)
        {
            if (name.StartsWith("MapEffect", StringComparison.Ordinal))
                return name == "MapEffectStateSnapshot" ? "按變化槽位生成 MapEffectState" : "每個槽位生成一條 MapEffect";
            if (name.StartsWith("ActionEffect", StringComparison.Ordinal))
                return "每次結算保留一個事件，保留逐目標效果陣列，C# 傳入命中名單";
            if (name.StartsWith("EffectResult", StringComparison.Ordinal))
                return "逐條讀取確認和附帶的狀態效果，關聯相應結算";
            if (name == "StatusEffectList2" || name == "StatusEffectList3")
                return "待核對負載佈局";
            if (name.IndexOf("StatusEffectList", StringComparison.Ordinal) >= 0)
                return "逐槽比較狀態，匯出新增、重新整理和移除";

            switch (name)
            {
                case "ActorTimelineBatch":
                    return "每個實體和時間軸配對生成一條 PlayTimeline";
                case "PlaceFieldMarkerPreset":
                    return "展開八個標點槽位，保留啟用及清除狀態";
                case "UpdateParty":
                    return "遍歷成員，維護小隊槽位並保留可解析的名單";
                case "PlayerSpawn":
                case "NpcSpawn":
                case "NpcSpawn2":
                    return "生成單個實體，逐槽讀取附帶的初始狀態";
                case "UpdateHate":
                case "UpdateHater":
                    return "仇恨列表包，作為調查參考";
                case "UpdatePartyMemberPositions":
                    return "小隊位置同步，按過濾規則跳過";
                case "ContentDirectorSlotAssignments":
                    return "副本控制器槽分配，作為調查參考";
                default:
                    return null;
            }
        }

        private static long Total(Dictionary<int, Group> groups, ReplayPacketUse use)
            => groups.Values.Sum(group => group.Counts[(int)use]);

        private static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", string.Empty);

        private static StreamWriter Writer(string output, string filename)
            => new StreamWriter(Path.Combine(output, filename + ".partial"), false, Utf8) { NewLine = "\r\n" };
    }
}
