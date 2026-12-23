// 繁中服分支：逐一建立每個預設的執行個體，執行按下「開始」時的選項載入，並排出自有副本的時間軸。
// 不連線遊戲。宿主與實體管理員是未初始化的物件，只供建立場景與時間軸使用。
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;

internal static class Check
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
    private static readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        var root = args[0];
        foreach (var folder in new[] { @"Simulant\bin\Release", @"Simulant\Costura64", "DLibs", "FFXIV_ACT_Plugin_CN" }.Select(x => Path.Combine(root, x)))
            if (Directory.Exists(folder))
                foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories).Where(x => x.EndsWith(".dll") || x.EndsWith(".exe")))
                    if (!Files.ContainsKey(Path.GetFileNameWithoutExtension(file)))
                        Files[Path.GetFileNameWithoutExtension(file)] = file;
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
            Files.TryGetValue(new AssemblyName(e.Name).Name, out var file) ? Assembly.LoadFrom(file) : null;
        return Run(Assembly.LoadFrom(Path.Combine(root, @"Simulant\bin\Release\Simulant.dll")));
    }

    private static MemberInfo Member(Type type, string name)
    {
        for (; type != null; type = type.BaseType)
        {
            var found = (MemberInfo)type.GetProperty(name, Any | BindingFlags.DeclaredOnly) ?? type.GetField(name, Any | BindingFlags.DeclaredOnly);
            if (found != null) return found;
        }
        throw new MissingMemberException(name);
    }
    private static object Get(object target, string name)
        => Member(target.GetType(), name) is PropertyInfo p ? p.GetValue(target) : ((FieldInfo)Member(target.GetType(), name)).GetValue(target);
    private static void Set(object target, string name, object value)
    {
        if (Member(target.GetType(), name) is PropertyInfo p) p.SetValue(target, value);
        else ((FieldInfo)Member(target.GetType(), name)).SetValue(target, value);
    }
    private static MethodInfo Method(Type type, string name)
    {
        for (; type != null; type = type.BaseType)
        {
            var found = type.GetMethods(Any | BindingFlags.DeclaredOnly).FirstOrDefault(m => m.Name == name);
            if (found != null) return found;
        }
        throw new MissingMethodException(name);
    }
    private static object Call(object target, string name, params object[] args) => Method(target.GetType(), name).Invoke(target, args);

    private static int Run(Assembly assembly)
    {
        Type Find(string name) => assembly.GetType(name, true);
        var baseType = Find("Simulant.Simulation.SimPresetBase");
        var hostType = Find("Simulant.Core.PluginHost");
        var host = FormatterServices.GetUninitializedObject(hostType);
        Set(host, "PluginLog", Activator.CreateInstance(((FieldInfo)Member(hostType, "PluginLog")).FieldType, true));
        var configuration = Member(hostType, "Configuration");
        var configurationType = configuration is PropertyInfo cp ? cp.PropertyType : ((FieldInfo)configuration).FieldType;
        var backing = hostType.GetField("<Configuration>k__BackingField", Any);
        if (backing != null) backing.SetValue(host, Activator.CreateInstance(configurationType, true));
        else Set(host, "Configuration", Activator.CreateInstance(configurationType, true));
        var entityType = Find("Simulant.Simulation.Runtime.SimEntityManager");
        var timelineType = Find("Simulant.Simulation.Timeline.SimTimeline");
        var schedulerType = Find("Simulant.Simulation.Timeline.SimScheduler");
        int total = 0, failed = 0, built = 0, skipped = 0;

        foreach (var type in assembly.GetTypes().Where(t => !t.IsAbstract && baseType.IsAssignableFrom(t)).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            total++;
            var stage = "建立";
            try
            {
                var preset = Activator.CreateInstance(type, true);
                var run = Call(preset, "CreateRun", host);
                Set(run, "Random", new Random(1));
                stage = "載入選項";
                var options = (IEnumerable)Get(preset, "AllOptions");
                Call(run, "LoadOptionsFrom", options);
                foreach (var option in options)
                {
                    var name = (string)Get(option, "PropertyName");
                    if (name != null && name.StartsWith("Linked_") && Get(option, "LinkedKey") == null)
                        throw new InvalidOperationException("連動選項沒有 LinkedKey，子段落讀不到：" + name);
                }
                stage = "時間軸";
                var build = Method(type, "BuildTimeline");
                if (build.DeclaringType == baseType)
                {
                    Console.WriteLine("OK 選項 " + type.FullName);
                    continue;
                }
                // 用 BuildTimeline 的預設自己設定 Origin；跟著子軸計時的話，串接時會用到上一層的起點。
                if ((bool)Get(run, "ClockFollowsSubTimeline"))
                    throw new InvalidOperationException("ClockFollowsSubTimeline 必須為 false，否則串接時的計時起點會錯。");
                var entities = FormatterServices.GetUninitializedObject(entityType);
                Set(run, "Scene", Call(run, "CreateScene", entities));
                var timeline = Activator.CreateInstance(timelineType, true);
                build.Invoke(run, new[] { timeline });
                built++;
                Console.WriteLine("OK 時間軸 " + type.FullName + " 節點 " + ((Array)Call(timeline, "Snapshot")).Length);
            }
            catch (Exception error)
            {
                while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException;
                // 只有真的要查遊戲資料表的時間軸不能離線排出；選項已經檢查過。
                if (stage == "時間軸" && error is InvalidOperationException && (error.StackTrace ?? "").Contains("GameDataService.get_Instance"))
                {
                    skipped++;
                    Console.WriteLine("未檢查 時間軸 " + type.FullName + "（需要遊戲資料）");
                    continue;
                }
                failed++;
                Console.WriteLine("失敗 " + stage + " " + type.FullName + "：" + error.GetType().Name + " " + error.Message
                    + " @ " + (error.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim());
            }
        }
        Console.WriteLine("預設 " + total + "、排出時間軸 " + built + "、需要遊戲資料而未檢查時間軸 " + skipped + "、失敗 " + failed);
        return total == 0 || failed != 0 ? 1 : 0;
    }
}
