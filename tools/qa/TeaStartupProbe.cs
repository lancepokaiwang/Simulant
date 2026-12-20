// 繁中服分支：以獨立的 .NET Framework 程序檢查實際要給 ACT 載入的 DLL。
// 務必在新程序第一次讀取絕亞傷害表。若在一般測試執行後才測，靜態初始化可能已經完成。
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
        if (args.Length != 1)
        {
            Console.Error.WriteLine("TeaStartupProbe.exe <Simulant.dll>");
            return 2;
        }

        var result = 1;
        // ACT 3.8.5.288 的預設堆疊為 1 MiB。以一半空間驗證，保留呼叫端餘裕。
        var thread = new Thread(() =>
        {
            try
            {
                var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
                var data = assembly.GetType("Simulant.Content.U5a.Data.TeaIncomingData", true);
                var size = data.TypeInitializer.GetMethodBody().GetILAsByteArray().Length;
                Console.WriteLine("TeaIncomingData .cctor IL = {0} bytes", size);
                if (size >= 65536)
                    throw new InvalidOperationException("拒絕載入過大的絕亞靜態初始化方法。");

                RuntimeHelpers.RunClassConstructor(data.TypeHandle);
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var plans = data.GetFields(flags).Where(f => f.FieldType.Name == "IncomingPhase")
                    .Select(f => f.GetValue(null)).Where(p => p != null).Distinct().Count();
                var lineups = (Array)data.GetField("Lineups", flags).GetValue(null);
                if (lineups.Length != 5 || plans != 25)
                    throw new InvalidOperationException("絕亞傷害表的配置或階段不完整。");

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
}
