using Simulant.Replay;
using System;
using System.Globalization;
using System.IO;

namespace Simulant.ReplayTool
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] == "--help")
            {
                Console.WriteLine("回放只讀檢查和轉換工具");
                Console.WriteLine("Simulant.ReplayInspector.exe <回放.dat> [--output <新目錄>] [--profile CN7.57|CN7.58]");
                Console.WriteLine("Simulant.ReplayInspector.exe convert <回放.dat> --profile CN7.58 [--start-ms <毫秒>] [--end-ms <毫秒>] [--output <新目錄>]");
                Console.WriteLine("Simulant.ReplayInspector.exe generate <timeline.json> --output <新C#檔案>");
                Console.WriteLine("Simulant.ReplayInspector.exe health <回放.dat> --actor-id <十六進位制ID> --start-ms <毫秒> --end-ms <毫秒> [--output <新目錄>]");
                return args.Length == 0 ? 2 : 0;
            }

            try
            {
                var convert = args[0] == "convert";
                var generate = args[0] == "generate";
                var health = args[0] == "health";
                var inputIndex = convert || generate || health ? 1 : 0;
                if (args.Length <= inputIndex)
                    throw new ArgumentException("缺少輸入檔案。");

                var input = args[inputIndex];
                string output = null, profile = null;
                var startMs = 0u;
                var endMs = uint.MaxValue;
                var actorId = 0u;
                for (var i = inputIndex + 1; i < args.Length; i++)
                {
                    var option = args[i];
                    if (++i >= args.Length)
                        throw new ArgumentException("缺少引數值：" + option);

                    switch (option)
                    {
                        case "--output":
                            output = args[i];
                            break;
                        case "--profile" when !generate:
                            profile = args[i];
                            break;
                        case "--start-ms" when convert || health:
                            startMs = ParseMilliseconds(args[i], option);
                            break;
                        case "--end-ms" when convert || health:
                            endMs = ParseMilliseconds(args[i], option);
                            break;
                        case "--actor-id" when health:
                            var value = args[i].StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? args[i].Substring(2) : args[i];
                            if (!uint.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out actorId) || actorId == 0)
                                throw new ArgumentException("--actor-id 需要有效的十六進位制實體 ID。");
                            break;
                        default:
                            throw new ArgumentException("無法識別引數：" + option);
                    }
                }

                if (generate)
                {
                    if (output == null)
                        throw new ArgumentException("請指定 --output 和新的 C# 檔名。");
                    ReplayConversion.Generate(input, output);
                    Console.WriteLine("C# 時間軸底稿：" + Path.GetFullPath(output));
                    return 0;
                }

                if (output == null)
                    output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports",
                        Path.GetFileNameWithoutExtension(input) + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "Z");

                if (convert)
                {
                    ReplayConversion.Convert(input, output, profile, startMs, endMs);
                    Console.WriteLine("匯出完成：" + Path.GetFullPath(output));
                    Console.WriteLine("時間軸位於 timeline.json 和 timeline.g.cs，整份回放的調查清單位於 summary.md 和 TSV 檔案。");
                    return 0;
                }

                if (health)
                {
                    if (actorId == 0 || endMs == uint.MaxValue)
                        throw new ArgumentException("血量提取需要 --actor-id 和 --end-ms。");
                    ReplayHealthExport.Export(input, output, profile, actorId, startMs, endMs);
                    Console.WriteLine("血量樣本：" + Path.Combine(Path.GetFullPath(output), "health.tsv"));
                    return 0;
                }

                var result = ReplayInspector.Export(input, output, profile);
                Console.WriteLine(FormattableString.Invariant($"讀取完成：{result.PacketCount} 條記錄，{result.OpcodeCount} 種 opcode，最大時間 {result.MaxTimestampMs / 1000.0:F3} 秒。"));
                Console.WriteLine("原檔案 SHA-256：" + result.Sha256);
                Console.WriteLine("輸出目錄：" + result.OutputDirectory);
                Console.WriteLine("請先檢視 summary.md 與 opcodes.csv；全部記錄位於 packets.csv。");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("回放處理失敗：" + ex.Message);
                return 1;
            }
        }

        private static uint ParseMilliseconds(string value, string option)
        {
            if (!uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds))
                throw new ArgumentException(option + " 需要非負的整數毫秒。");

            return milliseconds;
        }
    }
}
