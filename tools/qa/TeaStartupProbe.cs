// 繁中服分支：以獨立的 .NET Framework 程序檢查實際要給 ACT 載入的 DLL。
// 務必在新程序第一次讀取絕 亞歷山大殲滅戰傷害表。若在一般測試執行後才測，靜態初始化可能已經完成。
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

internal static class TeaStartupProbe
{
    private static int Main(string[] args)
    {
        if (args.Length != 1 && args.Length != 2)
        {
            Console.Error.WriteLine("TeaStartupProbe.exe <Simulant.dll> [release-label]");
            return 2;
        }

        var result = 1;
        // ACT 3.8.5.288 的預設堆疊為 1 MiB。以一半空間驗證，保留呼叫端餘裕。
        var thread = new Thread(() =>
        {
            try
            {
                var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
                if (args.Length == 2)
                    CheckRelease(assembly, args[1]);
                var data = assembly.GetType("Simulant.Content.U5a.Data.TeaIncomingData", true);
                var size = data.TypeInitializer.GetMethodBody().GetILAsByteArray().Length;
                Console.WriteLine("TeaIncomingData .cctor IL = {0} bytes", size);
                if (size >= 65536)
                    throw new InvalidOperationException("拒絕載入過大的絕 亞歷山大殲滅戰靜態初始化方法。");

                RuntimeHelpers.RunClassConstructor(data.TypeHandle);
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var plans = data.GetFields(flags).Where(f => f.FieldType.Name == "IncomingPhase")
                    .Select(f => f.GetValue(null)).Where(p => p != null).Distinct().Count();
                var lineups = (Array)data.GetField("Lineups", flags).GetValue(null);
                if (lineups.Length != 5 || plans != 25)
                    throw new InvalidOperationException("絕 亞歷山大殲滅戰傷害表的配置或階段不完整。");

                Console.WriteLine("PASS 512 KiB, 5 lineups, 25 plans");
                result = 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
            }
        }, 512 * 1024);
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return result;
    }

    // 檢查打包後的組件。只讀型別和內嵌資源，不建立 ACT 宿主或啟動模擬。
    private static void CheckRelease(Assembly assembly, string expected)
    {
        var build = assembly.GetType("Simulant.Core.TcBuild", true);
        var label = (string)build.GetMethod("Label", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { assembly.GetName().Version });
        if (label != expected)
            throw new InvalidOperationException("DLL 版本與發布包不一致：" + label);

        using (var stream = assembly.GetManifestResourceStream("Simulant.Docs.Changelog.md"))
        using (var reader = new StreamReader(stream))
        {
            var document = assembly.GetType("Simulant.Core.Changelog.ChangelogDocument", true);
            const BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic;
            var parsed = document.GetMethod("Parse", BindingFlags.Static | members)
                .Invoke(null, new object[] { reader.ReadToEnd() });
            var section = document.GetMethod("Find", BindingFlags.Instance | members)
                .Invoke(parsed, new object[] { expected });
            if (section == null || string.IsNullOrWhiteSpace((string)section.GetType()
                    .GetField("Body", BindingFlags.Instance | members).GetValue(section)))
                throw new InvalidOperationException("缺少本版更新紀錄。");
        }

        foreach (var preset in new[] { "TeaP1", "TeaP2", "TeaP3", "TeaP4", "TeaFullRun", "P4神圣大审判" })
            assembly.GetType("Simulant.Content.U5a.Presets." + preset, true);
        Console.WriteLine("PASS {0}, changelog, 6 TEA preset types", expected);
    }
}
