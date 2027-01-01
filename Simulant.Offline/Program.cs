using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Logging;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading;

namespace Simulant.Offline
{
    /// <summary>用法：Simulant.Offline &lt;sqpack 目錄&gt; &lt;預設類別名稱的一部分&gt; [種子起點] [場數] [選項=值…] [-v]</summary>
    internal static class Program
    {
        private static PluginHost _host;
        private static readonly object Gate = new object();
        private static StreamWriter _log;

        /// <summary>首領倒下後場上還留著什麼：沒藏起來的角色、讀條、連線、不是隊員給的狀態、地上的物件。</summary>
        private static string Leftovers(object run)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            object Member(object owner, string name)
            {
                for (var type = owner.GetType(); type != null; type = type.BaseType)
                {
                    var property = type.GetProperty(name, all | BindingFlags.DeclaredOnly);
                    if (property != null)
                        return property.GetValue(owner);
                    var field = type.GetField(name, all | BindingFlags.DeclaredOnly);
                    if (field != null)
                        return field.GetValue(owner);
                }
                throw new MissingMemberException(name);
            }
            MethodInfo read = null;
            for (var type = run.GetType(); type != null && read == null; type = type.BaseType)
                read = type.GetMethod("ReadStatuses", all | BindingFlags.DeclaredOnly, null, new[] { typeof(SimActor) }, null);

            var scene = Member(run, "Scene");
            var manager = (SimEntityManager)Member(scene, "EntityManager");
            var party = ((IEnumerable<SimActor>)Member(scene, "Party")).Append((SimActor)Member(scene, "LocalPlayer")).ToArray();
            var helpers = new HashSet<SimActor>((IEnumerable<SimActor>)Member(scene, "Helpers"));
            var bosses = new HashSet<SimActor>(((ValueTuple<string, SimActor, Simulant.Content.HeavyweightShared.DamageCurve>[])Member(run, "CombatBosses")).Select(item => item.Item2)) { (SimActor)Member(run, "Boss") };
            var ids = new HashSet<uint>(party.Select(actor => actor.Id));
            var actors = manager.SnapshotActors();
            var shown = actors.Where(actor => !bosses.Contains(actor) && !party.Contains(actor) && !helpers.Contains(actor) && actor.IsActive && !actor.StayHidden
                // 停在場外待命的看不到，不算。
                && Math.Abs(actor.Pos.X - 100) < 40 && Math.Abs(actor.Pos.Y - 100) < 40).ToArray();
            var casting = actors.Where(actor => actor.IsActive && !party.Contains(actor) && actor.Entity.CastingActionId != 0).ToArray();
            var statuses = party.Distinct().SelectMany(actor => ((HashSet<(ushort Status, uint Source)>)read.Invoke(null, new object[] { actor }))
                .Where(item => !ids.Contains(item.Source)).Select(item => item.Status)).ToArray();
            var ground = ((System.Collections.ICollection)Member(run, "_groundObjects")).Count;
            var auras = bosses.Where(actor => actor.IsActive).SelectMany(actor => ((HashSet<(ushort Status, uint Source)>)read.Invoke(null, new object[] { actor }))
                .Where(item => !ids.Contains(item.Source)).Select(item => item.Status)).ToArray();
            MethodInfo open = null;
            for (var type = run.GetType(); type != null && open == null; type = type.BaseType)
                open = type.GetMethod("OpenMarks", all | BindingFlags.DeclaredOnly);
            var marks = ((uint Slot, ushort Play, ushort Save)[])open.Invoke(run, null);
            return $"光環 {auras.Length} 圖案 {marks.Length} 角色 {shown.Length} 讀條 {casting.Length} 連線 {manager.Tethers.Count()} 狀態 {statuses.Length} 地上 {ground}"
                + (shown.Length > 0 ? "｜" + string.Join(",", shown.Select(actor => actor.Id.ToString("X")).Distinct()) : "")
                + (marks.Length > 0 ? "｜圖案 " + string.Join(",", marks.Select(mark => mark.Slot.ToString("X2"))) : "")
                + (auras.Length > 0 ? "｜光環 " + string.Join(",", auras.Distinct()) : "")
                + "｜效果 " + string.Join(",", ((SimScene)scene).MapEffectStates.OrderBy(item => item.Key).Where(item => item.Value != 4).Select(item => $"{item.Key:X2}={item.Value:X}"))
                + (statuses.Length > 0 ? "｜狀態 " + string.Join(",", statuses.Distinct()) : "");
        }

        private static int Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
            {
                var name = new AssemblyName(e.Name).Name;
                return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(item => item.GetName().Name == name);
            };
            try
            {
                return Check(args);
            }
            catch (Exception error)
            {
                for (; error != null; error = error.InnerException)
                {
                    Console.WriteLine($"{error.GetType()}: {error.Message}\n{error.StackTrace}");
                    if (error is ReflectionTypeLoadException load)
                        foreach (var item in load.LoaderExceptions.Select(e => e.Message).Distinct())
                            Console.WriteLine("  " + item);
                }
                return 2;
            }
        }

        private static int Check(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            FakeGame.Initialize();
            new GameDataService(args[0]).Activate();
            _host = Host();
            if (args[1] == "-ground-slots")
                return CheckGroundSlots();
            if (args[1] == "-scale")
            {
                // 傷害降低與打不動的目標：練習者打出的數字。
                foreach (var damage in new uint[] { 4000, 65535, 97314, 176445 })
                    foreach (var scale in new[] { 1, 0.1, 0 })
                    {
                        var effect = SimEntityManager.ScaleDamage(new Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect
                        {
                            Type = 0x03, Value = (ushort)damage, Param3 = (byte)(damage >> 16), Param4 = (byte)(damage > ushort.MaxValue ? 0x40 : 0)
                        }, scale);
                        Console.WriteLine($"原本 {damage} × {scale} → {(effect.Type == 0x03 ? ((effect.Param4 & 0x40) != 0 ? effect.Param3 << 16 : 0) + effect.Value + "" : "無效")}");
                    }
                return 0;
            }
            if (args[1] == "-radii")
            {
                Console.WriteLine(FakeGame.CompareRadii());
                return 0;
            }
            if (args[1] == "-branches")
                return ListBranches();
            var type = typeof(Program).Assembly.GetTypes().Where(item => !item.IsAbstract && typeof(SimPresetBase).IsAssignableFrom(item))
                .Where(item => item.FullName.EndsWith("." + args[1], StringComparison.Ordinal)).Single();
            int first = args.Length > 2 ? int.Parse(args[2]) : 1, count = args.Length > 3 ? int.Parse(args[3]) : 1;
            Simulant.Simulation.Runtime.SimSession.RecordDemoAsReplay = args.Contains("-replay");
            var options = args.Skip(4).Where(item => item.Contains("=")).Select(item => item.Split('=')).ToDictionary(item => item[0], item => item[1]);
            // 「段落.選項=值」：當作在那一段的單項練習存過，跑前半、後半或整場時會沿用。
            foreach (var pair in options.Where(item => item.Key.Contains(".")).ToArray())
            {
                options.Remove(pair.Key);
                var name = pair.Key.Split('.');
                var section = (SimPresetBase)Activator.CreateInstance(typeof(Program).Assembly.GetTypes().Single(item => item.Name == name[0] && !item.IsAbstract), true);
                Simulant.Core.SharedOptionStore.Update(_host.Configuration.SharedOptions, section.TerritoryId,
                    new[] { new KeyValuePair<string, string>(section.AllOptions.Single(item => item.PropertyName == name[1]).ShareKey, pair.Value) });
            }
            var bad = 0;
            for (var seed = first; seed < first + count; seed++)
            {
                bad += Run(type, seed, options, args.Contains("-v")) ? 0 : 1;
                if (args.Contains("-replay"))
                    bad += Replay(type, seed, args.Contains("-v"));
            }
            Console.WriteLine($"{type.Name}：{count} 場，{bad} 場有問題。");
            if (args.Contains("-v"))
                Console.WriteLine("沒有模擬的原生呼叫：" + string.Join("、", FakeGame.Ignored.Select(item => $"{item.Key}×{item.Value}")));
            return bad == 0 ? 0 : 1;
        }

        /// <summary>列出每個預設的隨機分支選項：類別、屬性、值、顯示的文字，用來逐一測試。</summary>
        private static int ListBranches()
        {
            var keys = new Dictionary<string, string>();
            var bad = 0;
            foreach (var type in typeof(Program).Assembly.GetTypes().Where(item => !item.IsAbstract && typeof(SimPresetBase).IsAssignableFrom(item)).OrderBy(item => item.FullName))
            {
                var preset = (SimPresetBase)Activator.CreateInstance(type);
                IReadOnlyList<SimOptionBase> all;
                try
                {
                    all = preset.AllOptions;
                }
                catch (Exception error)
                {
                    Console.WriteLine($"{type.Name} 的選項列不出來：{error.Message}");
                    bad++;
                    continue;
                }
                foreach (var option in all)
                {
                    object Field(string name)
                    {
                        for (var owner = option.GetType(); owner != null; owner = owner.BaseType)
                            if (owner.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) is FieldInfo field)
                                return field.GetValue(option);
                        return null;
                    }
                    var choices = Field("_options") as Array;
                    if (choices == null || choices.Length == 0 || !choices.GetValue(0).ToString().Contains("隨機"))
                        continue;
                    // 登天鬥各段的隨機分支要各記各的，識別相同就會互相蓋掉。
                    if (System.Text.RegularExpressions.Regex.IsMatch(type.Namespace ?? "", @"\.(M(9|1[012])S|ArkveldEx)\."))
                    {
                        if (keys.TryGetValue(option.ShareKey, out var other))
                        {
                            Console.WriteLine($"重複的識別：{other} 與 {type.Name}.{option.PropertyName}");
                            bad++;
                        }
                        keys[option.ShareKey] = $"{type.Name}.{option.PropertyName}";
                    }
                    foreach (var choice in choices)
                    {
                        Console.WriteLine($"{type.Name}\t{option.PropertyName}\t{choice.GetType().GetField("Item1").GetValue(choice)}\t{Field("_labelText")}\t{choice.GetType().GetField("Item2").GetValue(choice)}");
                    }
                }
            }
            Console.WriteLine($"登天鬥的隨機分支選項 {keys.Count} 個，識別重複 {bad} 個。");
            return bad == 0 ? 0 : 1;
        }

        /// <summary>這一場抽到（或選定）的結果，寫進日誌供核對。</summary>
        private static string Rolls(object run)
        {
            const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            string Show(object value) => value is string || !(value is System.Collections.IEnumerable many) ? value?.ToString() : "[" + string.Join(" ", many.Cast<object>().Select(Show)) + "]";
            bool Plain(Type type) => type.IsArray ? Plain(type.GetElementType()) : type.IsEnum || type.IsPrimitive || type == typeof(System.Numerics.Vector2) || type.Name == "MortalOrb" || type.Name == "Pattern";
            var found = new List<string>();
            for (var type = run.GetType(); type != null && !type.Name.StartsWith("HeavyweightPreset"); type = type.BaseType)
                foreach (var field in type.GetFields(Own))
                    if (field.Name == "_branches")
                        found.AddRange(field.FieldType.GetFields(Own).Select(item => $"{item.Name}={Show(item.GetValue(field.GetValue(run)))}"));
                    else if (Plain(field.FieldType) && !field.Name.StartsWith("<"))
                        found.Add($"{field.Name}={Show(field.GetValue(run))}");
            return string.Join("; ", found);
        }

        private static T Bare<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

        private static void Set(object target, string name, object value)
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = target.GetType();
            var field = type.GetField(name, Any) ?? type.GetField($"<{name}>k__BackingField", Any)
                ?? throw new MissingFieldException(type.Name, name);
            field.SetValue(target, value);
        }

        // 場地物件與職業技能共用 40 格。用實際的生成與回收流程測試覆蓋、滿載和重用。
        private static int CheckGroundSlots()
        {
            var spawner = _host.EntitySpawner;
            var first = spawner.SpawnEObj(new EventObjectSpawnSpec { Index = 39, BaseId = 1 });
            EventObject Spawn() => spawner.SpawnEObj(new EventObjectSpawnSpec { Index = 39, BaseId = 2, PreferFreeSlot = true });
            var second = Spawn();
            if (!first.IsAlive || !second.IsAlive || first.Identity.Slot == second.Identity.Slot)
                throw new InvalidOperationException("碰撞時原有特效被覆蓋。");
            var rest = Enumerable.Range(0, 38).Select(_ => Spawn()).ToArray();
            var full = false;
            try { Spawn(); }
            catch (InvalidOperationException) { full = true; }
            if (!full || !first.IsAlive || !second.IsAlive || rest.Any(item => !item.IsAlive))
                throw new InvalidOperationException("滿載時不應移除其他物件。");
            spawner.Delete(second);
            var replacement = Spawn();
            spawner.Delete(second);
            if (!replacement.IsAlive || replacement.Identity.Slot != second.Identity.Slot || !first.IsAlive)
                throw new InvalidOperationException("回收後重用或延遲刪除錯誤。");
            spawner.Delete(replacement);
            foreach (var item in rest)
                spawner.Delete(item);
            spawner.Delete(first);
            Console.WriteLine("場地物件碰撞、滿載、重用與延遲刪除檢查通過。");
            return 0;
        }

        private static PluginHost Host()
        {
            var host = Bare<PluginHost>();
            PluginHost.Instance = host;
            Set(host, "Configuration", new Configuration { GenerateActLogs = false, DeveloperMode = true });
            Set(host, "PluginReady", true);
            Set(host, "PluginLog", new PluginLog());
            host.FirewallService = new Core.Firewall.FirewallService(host);
            host.EntityRegistry = new EntityRegistry();
            host.EntityProvider = new EntityProvider(host.EntityRegistry, () => 0x10FF0001);
            host.EntitySpawner = new EntitySpawner(host.EntityRegistry, host.EntityProvider, message => host.LogError(message), () => true);
            host.EntitySpawner.ResumeWorld();
            host.ZoneService = new Core.Zone.ZoneService(host);
            host.EnvironmentService = new Core.Environment.EnvironmentService(host);
            host.PartyService = new Core.Party.SimPartyService(host);
            Set(host, "PlayerActions", new SimActionService(host));
            return host;
        }

        /// <summary>把剛錄好的一場從頭重播一次，再從每個可以跳轉的段落各播一次；回傳有問題的次數。</summary>
        private static int Replay(Type type, int seed, bool verbose)
        {
            var path = Directory.GetFiles(_host.ResolveReplayDirectory(), $"*_{seed}*.simrec").OrderByDescending(File.GetLastWriteTimeUtc).First();
            SimReplay.SimReplayRecord record;
            using (var reader = new StreamReader(path))
                record = SimReplay.SimReplayReader.Read(reader);
            var bad = 0;
            var starts = new SimReplay.ReplaySegment[] { null }.Concat(SimReplay.ReplaySegments.Build(record, _ => true).Where(item => item.IsEntryPoint)).ToArray();
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var plan = new SimReplay.ReplayStartPlan { Start = start, Target = start?.RecordedOrigin ?? 0 };
                var playback = new SimReplay.ReplayPlayback(_host, record, Path.GetFileName(path), plan, SimReplay.ReplayLaunchMode.RootSeek);
                bad += Run(type, seed, null, verbose, playback, $"重播{i}") ? 0 : 1;
            }
            File.Delete(path);
            return bad;
        }

        private static bool Run(Type type, int seed, Dictionary<string, string> options, bool verbose,
            SimReplay.ReplayPlayback playback = null, string label = null)
        {
            Directory.CreateDirectory("offline-logs");
            var problems = new List<string>();
            var screen = new List<string>();
            using (_log = new StreamWriter(Path.Combine("offline-logs", $"{type.Name}-{seed}{(label == null ? null : "-r" + label.Substring(2))}.log")))
            {
                SimSession session = null;
                SimScheduler scheduler = null;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                double Now()
                {
                    if (scheduler == null && session != null)
                        scheduler = (SimScheduler)typeof(SimSession).GetField("_scheduler", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    return scheduler?.ElapsedSeconds ?? 0;
                }
                PluginLog.Sink = (kind, message) =>
                {
                    lock (Gate)
                    {
                        _log.WriteLine($"{Now(),8:F2} [{kind}] {message}");
                        if (kind == LogType.Error || kind == LogType.Warning || message.Contains("陣亡") || message.Contains("全滅") || message.Contains("留 1 點血"))
                        {
                            _log.WriteLine("         [位置] " + FakeGame.PartyPositions());
                            problems.Add($"{Now(),8:F2} [{kind}] {message.Replace("\r", "").Replace("\n", " ")}");
                        }
                    }
                };
                FakeGame.Trace = message =>
                {
                    lock (Gate)
                    {
                        _log.WriteLine($"{Now(),8:F2} [畫面] {message}");
                        // 判定正確但特效打向別處，隊員不會失誤，所以要另外算問題。
                        if (message.StartsWith("朝向不符") || message.StartsWith("畫面沒打到") || message.StartsWith("停頓中"))
                            problems.Add($"{Now(),8:F2} [Error] {message}");
                    }
                };
                Simulant.Core.Logging.SimTrace.Attach(message =>
                {
                    lock (Gate)
                        if (!message.Contains("期間略過"))
                            _log.WriteLine($"{Now(),8:F2} {message}");
                });
                SpawnSelf();
                var preset = (SimPresetBase)Activator.CreateInstance(type);
                preset.AllOptions.Single(item => item.PropertyName == "DemoMode").RestoreValue("True");
                foreach (var pair in options ?? new Dictionary<string, string>())
                {
                    var option = preset.AllOptions.Single(item => item.PropertyName == pair.Key);
                    option.RestoreValue(pair.Value);
                }
                session = playback == null ? preset.CreateSimSession(_host, seed) : preset.CreateReplaySession(_host, playback);
                session.Start();
                if (playback != null)
                    session.SetReplayRate(1);
                Now();
                var rolled = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                scheduler.Schedule(0.5, () => { lock (Gate) _log.WriteLine("         [隨機] " + Rolls(rolled)); }, "離線檢查：記隨機結果");
                // 要使用者打倒數才開怪的預設（絕 歐米茄 P1 完整）：這裡沒有人打倒數，小隊就緒後直接開怪，否則會一直等下去。
                if (playback == null && preset.ManualStart)
                {
                    var manager = ((SimScene)rolled.GetType().GetProperty("Scene", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(rolled)).EntityManager;
                    void Pull()
                    {
                        var begin = manager.StartAfterCountdown;
                        manager.StartAfterCountdown = null;
                        if (begin == null)
                            scheduler.ScheduleAfter(0.5, Pull, "離線檢查：等小隊就緒");
                        else
                            begin();
                    }
                    scheduler.ScheduleAfter(1, Pull, "離線檢查：代替倒數開怪");
                }
                // KILLAT=秒數：在那一刻把首領打倒，檢查提早擊倒時場上有沒有收乾淨；之後每 2 秒記一次隊員的位置。
                if (playback == null && double.TryParse(Environment.GetEnvironmentVariable("KILLAT"), out var killAt))
                {
                    var defeated = type.GetMethod("BossDefeated", BindingFlags.Instance | BindingFlags.NonPublic);
                    // 執行的是另外建立的一份，不是上面那個預設物件。
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    scheduler.Schedule(killAt, () => defeated.Invoke(run, null), "離線檢查：提早擊倒");
                    foreach (var wait in new[] { 1.6, 4.3 })
                        scheduler.Schedule(killAt + wait, () => { lock (Gate) _log.WriteLine($"{Now(),8:F2} [殘留] {wait} " + Leftovers(run)); }, "離線檢查：殘留");
                    for (var after = 0; after < 50; after++)
                        scheduler.Schedule(killAt + after * 2, () => { lock (Gate) _log.WriteLine($"{Now(),8:F2} [位置] " + FakeGame.PartyPositions()); }, "離線檢查：記位置");
                }
                // LAG=秒數：隊友也改用這麼久以前的位置判定。遊戲裡隊友的實際位置會比這裡的假遊戲慢，剛好走到的路線在這裡不會失誤、在遊戲裡會中招。
                if (playback == null && double.TryParse(Environment.GetEnvironmentVariable("LAG"), out var lag))
                {
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    var sample = typeof(SimActor).GetMethod("StartJudgementSampling", BindingFlags.Instance | BindingFlags.NonPublic);
                    scheduler.Schedule(0.1, () =>
                    {
                        var party = ((SimScene)run.GetType().GetProperty("Scene", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run)).Party;
                        foreach (var actor in party.Skip(1))
                            sample.Invoke(actor, new object[] { scheduler, lag });
                        lock (Gate)
                            _log.WriteLine($"{Now(),8:F2} [落後] {party.Count() - 1} 位隊友用 {lag} 秒前的位置判定");
                    }, "離線檢查：隊友的位置落後");
                }
                // NUDGE=秒數:槽位:靠近的槽位:x,y（可用 ; 分隔好幾個）：在那一刻把某位隊員搬到另一位旁邊，重現站錯位置的後果。靠近的槽位寫 -1 時，x,y 是場地座標。
                foreach (var item in playback == null ? (Environment.GetEnvironmentVariable("NUDGE") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>())
                {
                    var part = item.Split(':');
                    var offset = part[3].Split(',').Select(float.Parse).ToArray();
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    scheduler.Schedule(double.Parse(part[0]), () =>
                    {
                        var party = ((SimScene)run.GetType().GetProperty("Scene", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run)).Party;
                        var actor = party[int.Parse(part[1])];
                        actor.StopMoving();
                        actor.ActorSetPos(new System.Numerics.Vector3((part[2] == "-1" ? default(System.Numerics.Vector2) : (System.Numerics.Vector2)party[int.Parse(part[2])].Pos) + new System.Numerics.Vector2(offset[0], offset[1]), 0), actor.Heading);
                    }, "離線檢查：搬動隊員");
                }
                // AFFLICT=秒數:槽位:狀態:持續秒數（可用 ; 分隔好幾個）：在那一刻給隊員一個減益，檢查之後被打到有沒有真的加重。
                foreach (var item in playback == null ? (Environment.GetEnvironmentVariable("AFFLICT") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>())
                {
                    var part = item.Split(':');
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    var afflict = run.GetType().GetMethod("Afflict", BindingFlags.Instance | BindingFlags.NonPublic);
                    scheduler.Schedule(double.Parse(part[0]), () =>
                    {
                        lock (Gate)
                            _log.WriteLine($"{Now(),8:F2} [注入] {item}");
                        afflict.Invoke(run, new object[] { int.Parse(part[1]), ushort.Parse(part[2]), float.Parse(part[3]) });
                    }, "離線檢查：給減益");
                }
                // DOWN=秒數:槽位（可用 ; 分隔好幾個）：在那一刻讓隊員陣亡，檢查之後的補位與其他人受不受牽連。
                foreach (var item in playback == null ? (Environment.GetEnvironmentVariable("DOWN") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>())
                {
                    var part = item.Split(':');
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    var kill = run.GetType().GetMethod("Kill", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(IEnumerable<int>), typeof(string) }, null);
                    scheduler.Schedule(double.Parse(part[0]), () => kill.Invoke(run, new object[] { new[] { int.Parse(part[1]) }, "離線檢查" }), "離線檢查：隊員陣亡");
                }
                // LOCKAT=秒數,秒數…：記下那時每位隊員是不是被定身，檢查束縛有沒有真的鎖住移動。
                foreach (var at in (Environment.GetEnvironmentVariable("LOCKAT") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(double.Parse))
                {
                    var run = typeof(SimSession).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                    scheduler.Schedule(at, () =>
                    {
                        var party = ((SimScene)run.GetType().GetProperty("Scene", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run)).Party;
                        var before = party.Select(actor => actor.Pos).ToArray();
                        foreach (var actor in party)
                            actor.MoveTo(actor.Pos + new System.Numerics.Vector2(0, 3), 6);
                        scheduler.Schedule(at + 0.3, () =>
                        {
                            lock (Gate)
                                _log.WriteLine($"{Now(),8:F2} [定身] " + string.Join(" ", party.Select((actor, slot) => (actor.MovementLocked ? "鎖" : "動") + $"{System.Numerics.Vector2.Distance(actor.Pos, before[slot]):F1}")));
                        }, "離線檢查：量有沒有移動");
                    }, "離線檢查：叫隊員移動");
                }
                // 檢查借用的畫面（白幕、演出鏡頭）有沒有還：FAILAT=秒數 讓節點出錯、PAUSEAT=秒數 暫停兩秒再繼續、FAILFADE=次數 讓前幾次退白幕出錯、
                // STOPAT=秒數 在那時按停止、PAUSEHIT=1 在轉白的呼叫執行到一半時按暫停。
                int.TryParse(Environment.GetEnvironmentVariable("FAILFADE"), out FakeGame.FailFadeIn);
                if (double.TryParse(Environment.GetEnvironmentVariable("FAILAT"), out var failAt))
                {
                    scheduler.Schedule(failAt - 0.01, () => screen.Add($"出錯前：{FakeGame.ScreenState()}"), "離線檢查：記畫面");
                    scheduler.Schedule(failAt, () => throw new InvalidOperationException("離線檢查：節點故意出錯"), "離線檢查：節點出錯");
                }
                var stopAt = double.TryParse(Environment.GetEnvironmentVariable("STOPAT"), out var stop) ? stop : double.MaxValue;
                if (Environment.GetEnvironmentVariable("PAUSEHIT") == "1")
                    FakeGame.WhiteOutHook = () =>
                    {
                        System.Threading.Tasks.Task.Run(() =>
                        {
                            session.Pause();
                            screen.Add($"撞上轉白的暫停之後：{FakeGame.ScreenState()}");
                            Thread.Sleep(1000);
                            session.Resume();
                        });
                        Thread.Sleep(200);
                    };
                var pauseAt = double.TryParse(Environment.GetEnvironmentVariable("PAUSEAT"), out var pause) ? pause : double.MaxValue;
                double last = -1, nextTrack = 0;
                var moved = watch.Elapsed.TotalSeconds;
                var stuck = false;
                while (session.IsRunning && !stuck)
                {
                    Thread.Sleep(5);
                    if (scheduler.ElapsedSeconds >= stopAt)
                    {
                        screen.Add($"{Now():F2} 按停止前：{FakeGame.ScreenState()}");
                        session.Stop();
                        screen.Add($"第一次停止後：{FakeGame.ScreenState()}，還有東西沒還 {session.HasPendingCleanup}");
                        break;
                    }
                    if (scheduler.ElapsedSeconds >= pauseAt)
                    {
                        pauseAt = double.MaxValue;
                        screen.Add($"{Now():F2} 暫停前：{FakeGame.ScreenState()}");
                        session.Pause();
                        Thread.Sleep(2000);
                        screen.Add($"{Now():F2} 暫停中：{FakeGame.ScreenState()}");
                        session.Resume();
                        moved = watch.Elapsed.TotalSeconds;
                    }
                    if (scheduler.ElapsedSeconds > last)
                    {
                        last = scheduler.ElapsedSeconds;
                        moved = watch.Elapsed.TotalSeconds;
                        // 每 0.25 秒記一次首領的位置，用來和實戰紀錄比對有沒有跟著坦克走。
                        if (last >= nextTrack)
                        {
                            nextTrack = last + 0.25;
                            FakeGame.Observing = true;
                            lock (Gate)
                                foreach (var line in FakeGame.BossPositions())
                                    _log.WriteLine($"{last,8:F2} [首領] {line}");
                            lock (Gate)
                                foreach (var line in FakeGame.HiddenOnStage())
                                    _log.WriteLine($"{last,8:F2} [畫面] {line}");
                            FakeGame.Observing = false;
                        }
                    }
                    // 模擬時間十秒沒有前進就是卡死，在遊戲裡會整個凍結；印出卡在哪裡。
                    stuck = watch.Elapsed.TotalSeconds - moved > 10;
                }
                Thread.Sleep(100);
                if (stuck)
                    problems.Add("模擬卡住，時間不再前進：" + Environment.NewLine + StackOf((Thread)typeof(Simulant.Simulation.Timeline.SimScheduler).GetField("_worker", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(scheduler)));
                if (playback != null)
                    foreach (var diff in playback.Diffs)
                        problems.Add($"{diff.T,8:F2} [不同] {diff.Text}");
                // 練習演完只結束錄影，場上的角色要留到按停止才清理。
                var entities = (SimEntityManager)typeof(SimSession).GetField("_entityManager", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session);
                var finished = playback == null && session.ExerciseCompleted;
                if (finished && (entities.Party.Count == 0 || entities.Party.Any(actor => !actor.IsActive) || !session.HasPendingCleanup))
                    problems.Add("演完後場上的角色被清掉了");
                if (finished && typeof(SimSession).GetField("_recorder", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(session) != null)
                    problems.Add("演完後錄影沒有結束");
                Console.WriteLine($"── {(label == null ? "種子" : label + "（從 " + (playback.StartSegment?.Key.Split('.').Last() ?? "頭") + "）種子")} {seed}：{(problems.Count == 0 ? "沒有失誤" : problems.Count + " 個問題")}，模擬 {scheduler.ElapsedSeconds:F0} 秒，花 {watch.Elapsed.TotalSeconds:F1} 秒");
                foreach (var line in problems.Take(verbose ? 200 : 25))
                    Console.WriteLine("   " + (line.Length > 1800 ? line.Substring(0, 1800) : line));
                screen.Add($"停止前：{FakeGame.ScreenState()}");
                session.Stop();
                screen.Add($"停止後：{FakeGame.ScreenState()}，還有東西沒還 {session.HasPendingCleanup}");
                if (session.HasPendingCleanup)
                {
                    session.Stop();
                    screen.Add($"再停止一次：{FakeGame.ScreenState()}，還有東西沒還 {session.HasPendingCleanup}");
                }
                if (finished && session.HasPendingCleanup)
                {
                    problems.Add("演完後按停止沒有清乾淨");
                    Console.WriteLine("   " + problems.Last());
                }
                if (screen.Count > 2 || Environment.GetEnvironmentVariable("FAILFADE") != null)
                    foreach (var line in screen)
                        Console.WriteLine("   [借用的畫面] " + line);
                PluginLog.Sink = null;
                Simulant.Core.Logging.SimTrace.Attach(null);
                FakeGame.Trace = null;
            }
            return problems.Count == 0;
        }

        private static string StackOf(Thread thread)
        {
            if (thread == null)
                return "（找不到執行緒）";
#pragma warning disable 612, 618
            thread.Suspend();
            try { return new System.Diagnostics.StackTrace(thread, false).ToString(); }
            finally { thread.Resume(); }
#pragma warning restore 612, 618
        }

        private static void SpawnSelf()
        {
            if (_host.EntityProvider.GetMyself() != null)
                return;
            FakeGame.SpawnCharacter(0, 0x10FF0001, new Simulant.Game.FFCS.Client.Game.Network.CommonSpawnData
            {
                ObjectKind = Simulant.Game.FFCS.Client.Game.Object.ObjectKind.Pc,
                Position = new System.Numerics.Vector3(100, 0, 110),
                HealthPoints = 300000,
                MaxHealthPoints = 300000,
                ResourcePoints = 10000,
                MaxResourcePoints = 10000,
                Level = 100,
                ClassJobId = byte.Parse(Environment.GetEnvironmentVariable("SELFJOB") ?? "32")
            });
        }
    }
}
