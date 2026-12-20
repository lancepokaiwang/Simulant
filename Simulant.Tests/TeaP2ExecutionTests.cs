using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using Xunit.Abstractions;
using static Simulant.Content.U5a.Data.TeaP2Data;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕亞 P2 的走位在「遊戲裡實際的執行方式」下的驗證（繁中服分支新增，2026-12-19）。
    /// <para>
    /// TeaP2DataTests 用規劃器自己的移動預測（TeaP2Motion）驗證，預測和遊戲裡的行為不一樣時抓不到
    /// （2026-12-19 使用者回報：躲冰牢傳遞④時 ST 與 H2 相撞，單元測試全部通過）。
    /// 這裡照模擬端實際的做法另外推進一次，每段開始時用「實際」位置與非判決重新規劃（同 TeaP2.RunStage）：
    /// </para>
    /// <list type="bullet">
    /// <item>指令：同 RunStage（規劃算完才下指令，整段照規劃花的時間延後，見 TeaP2Data.Postpone；晚出發的人照排定時間）。
    /// 規劃期間排程執行緒停住，正在走的人收不到新的位置封包（SimMovementController），規劃完才補上。</item>
    /// <item>速度：同 SimActorBehaviorController.TrySprint（「現在＋TravelTime」超過指令的到位時間就衝刺；
    /// TravelTime＝路程÷6＋0.2 秒×剩下的點數＋0.2 秒；沒有途經點的移動在途中每 0.1 秒用目前位置重新判斷）。
    /// 指令的到位時間同 RunStage（TeaP2Data.CommandArrive）。</item>
    /// <item>位置：伺服器位置在指令後 ServerDelay 秒起沿路線等速前進；客戶端（判定用的位置）是伺服器位置的一階低通，時間常數 Tau。
    /// 〔記錄檔〕2026-12-19 使用者的模擬重播擬合：H2 起步 0.12 秒、τ 0.36（RMS 0.04 米，含 137 度的轉彎）；
    /// ST 衝刺 7.8 米／秒、起步 0.14 秒、τ 0.34（RMS 0.04 米）；D1 起步 0.20 秒、τ 0.26。</item>
    /// </list>
    /// </summary>
    public class TeaP2ExecutionTests
    {
        private readonly ITestOutputHelper _output;

        public TeaP2ExecutionTests(ITestOutputHelper output) => _output = output;

        /// <summary>
        /// 使用者 2026-12-19 回報的那一輪：P2 練習的亂數種子（〔記錄檔〕模擬重播開頭記的種子）產生的組合，
        /// 各段規劃花的時間照外掛日誌（段落開始到第一個走位指令；沒列出的段落當作 0.01 秒）。
        /// </summary>
        private const int ReportedSeed = 39677543;
        private static readonly Dictionary<int, double> ReportedPlanTimes = new Dictionary<int, double>
        {
            [StageOpening] = 0.034, [StageSpread] = 0.387, [StagePass1] = 0.076, [StageRage2] = 0.169, [StagePass3] = 0.895, [StageRowsSupport] = 0.125,
        };

        /// <summary>同一輪重播擬合出來的起步與平滑（見類別說明）；before 為 true 時用 2026-12-19 以前的下指令方式。</summary>
        private static ExecOptions Reported(int seed, bool before)
        {
            var options = new ExecOptions
            {
                Seed = seed, ServerDelayMin = 0.12, ServerDelayMax = 0.14, TauMin = 0.34, TauMax = 0.36,
                PlanDelay = (id, random) => ReportedPlanTimes.TryGetValue(id, out var time) ? time : 0.01,
            };
            if (before)
            {
                // 2026-12-19 以前：到位時間給段落的 Arrive（控制器自己判斷要不要衝刺）、規劃花的時間不延後整段。
                options.CommandArrive = (stage, slot, now) => stage.Arrive;
                options.Postpone = false;
            }
            return options;
        }

        [Fact]
        public void Reported_rows_support_clash_comes_from_the_old_dispatch()
        {
            var plan = CreatePlan(new Random(ReportedSeed));
            for (var seed = 1; seed <= 5; seed++)
            {
                // 原本的下指令方式：ST 衝刺（規劃是跑步），在躲冰牢傳遞④和往西走的 H2 相撞（同使用者的回報）。
                var before = Problems(Run(plan, Reported(seed, before: true)));
                Assert.Contains("躲冰牢：坦補入列（非判決傳遞④）：slot 1 與 slot 3（不同字母）", before);
                // 現在的做法：照規劃的速度走、規劃的時間整段延後，整個 P2 沒有人碰到不同字母，終審閉庭時字母和判決一致。
                var after = Problems(Run(plan, Reported(seed, before: false)));
                Assert.True(after.Count == 0, $"seed {seed}: {string.Join(" | ", after)}");
            }
        }

        /// <summary>
        /// 各種組合在執行誤差下（起步 0.10～0.25 秒、客戶端平滑 0.20～0.38 秒，每人不同）跑完 P2。
        /// 容許的少數是規劃器自己標成「沒有預留誤差」的路線（Tight，例如活水之怒②閃避時 D4 從 D2 的站位旁邊經過），見 TeaP2.RunStage 的日誌。
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Execution_lag_sweep(bool slowPlanning)
        {
            var random = new Random(19);
            const int plans = 80;
            var bad = new List<string>();
            for (var i = 0; i < plans; i++)
            {
                var plan = CreatePlan(random);
                var options = new ExecOptions { Seed = i + 1 };
                if (slowPlanning)
                    options.PlanDelay = (id, r) => ReportedPlanTimes.TryGetValue(id, out var time) ? time : 0.01;
                var problems = Problems(Run(plan, options));
                if (problems.Count > 0)
                    bad.Add($"plan {i}: {string.Join(" | ", problems)}");
            }
            foreach (var line in bad)
                _output.WriteLine(line);
            Assert.True(bad.Count <= plans / 40, $"{bad.Count}/{plans} 個組合有問題");
            Assert.DoesNotContain(bad, line => line.Contains("終審閉庭"));
        }

        private const double Step = 0.01;
        /// <summary>P2 的停留時間（同 TeaP2.EmbedDuration）。</summary>
        internal const double Hold = TeaSchedule.P3 - TeaSchedule.P2;

        /// <summary>執行時的誤差設定。</summary>
        internal sealed class ExecOptions
        {
            /// <summary>指令到伺服器位置開始移動的秒數範圍。</summary>
            internal double ServerDelayMin = 0.10, ServerDelayMax = 0.25;
            /// <summary>客戶端平滑的時間常數範圍（每人固定一個）。</summary>
            internal double TauMin = 0.20, TauMax = 0.38;
            /// <summary>客戶端追上伺服器位置的最低速度（米／秒）：重播裡停下前不會拖出長尾，〔記錄檔〕擬合 4 米／秒時 D1～D3 的 RMS 0.04 米。</summary>
            internal float ApproachFloor = 3f;
            /// <summary>每段規劃花的時間（段落編號、亂數）；遊戲裡量到 0.01～0.9 秒。</summary>
            internal Func<int, Random, double> PlanDelay = (id, random) => 0.01;
            /// <summary>規劃完整段一起往後延（同 TeaP2.RunStage 呼叫 TeaP2Data.Postpone）；false 為 2026-12-19 以前的做法。</summary>
            internal bool Postpone = true;
            /// <summary>RunStage 給 MoveVia 的到位時間（段落、小隊位置、下指令的時間）；預設同模擬端（TeaP2Data.CommandArrive）。</summary>
            internal Func<TeaP2Stage, int, double, double> CommandArrive = (stage, slot, now) => TeaP2Data.CommandArrive(stage, slot, now, Hold);
            internal int Seed = 1;
        }

        private sealed class Mover
        {
            internal Vector2 Client;
            internal Vector2[] Path;
            internal double Start;
            internal double Speed;
            internal bool Direct;
            internal bool Sprint;
            internal double Latest;
            internal double NextCheck;
            internal double Tau;
        }

        private sealed class Command
        {
            internal int Slot;
            internal double Issue, Depart, Latest;
            internal Vector2[] Waypoints;
            internal Vector2 Target;
            internal bool Cancelled;
        }

        /// <summary>照實際執行方式推進的一輪。</summary>
        internal sealed class Exec
        {
            private readonly Mover[] _movers = new Mover[8];
            private readonly List<Command> _pending = new List<Command>();
            private readonly List<(double From, double Until)> _stalls = new List<(double, double)>();
            private readonly Random _random;
            private readonly ExecOptions _options;
            private double _time;
            private int _nisiStep;
            internal readonly TeaP2Plan Plan;
            internal readonly int[] Nisi = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly double[] NisiUntil = new double[8];
            internal readonly int[] AtVerdict = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly List<string> Clashes = new List<string>();
            /// <summary>非判決的複製與到期（除錯用）。</summary>
            internal readonly List<string> NisiLog = new List<string>();
            internal readonly List<string> Unresolved = new List<string>();
            internal readonly Dictionary<int, TeaP2Stage> Built = new Dictionary<int, TeaP2Stage>();
            /// <summary>各人每 0.1 秒的客戶端位置（除錯用）。</summary>
            internal readonly List<(double Time, Vector2[] Positions)> Trace = new List<(double, Vector2[])>();
            internal Vector2[] MissileTargets, MineTargets;
            /// <summary>各段下指令的時間（除錯用）。</summary>
            internal readonly List<(int Stage, int Slot, double Issue)> IssueLog = new List<(int, int, double)>();

            internal Exec(TeaP2Plan plan, ExecOptions options, IReadOnlyList<Vector2> start)
            {
                Plan = plan;
                _options = options;
                _random = new Random(options.Seed);
                for (var slot = 0; slot < 8; slot++)
                    _movers[slot] = new Mover
                    {
                        Client = start[slot],
                        Path = new[] { start[slot] },
                        Speed = TeaP2Motion.RunSpeed,
                        Tau = options.TauMin + _random.NextDouble() * (options.TauMax - options.TauMin),
                    };
            }

            internal double Time => _time;
            internal Vector2 Client(int slot) => _movers[slot].Client;
            internal Random Random => _random;

            internal void Stall(double from, double until)
            {
                if (until > from)
                    _stalls.Add((from, until));
            }

            /// <summary>同 RunStage：新的指令取消同時或之後才出發的舊指令。</summary>
            internal void Enqueue(int slot, double depart, double issue, IReadOnlyList<Vector2> waypoints, Vector2 target, double latest)
            {
                foreach (var old in _pending)
                    if (old.Slot == slot && old.Depart >= depart - 1e-9)
                        old.Cancelled = true;
                _pending.RemoveAll(old => old.Cancelled);
                _pending.Add(new Command
                {
                    Slot = slot, Depart = depart, Issue = issue, Latest = latest, Target = target,
                    Waypoints = waypoints?.ToArray() ?? Array.Empty<Vector2>(),
                });
            }

            private static double TravelTime(Vector2 from, IReadOnlyList<Vector2> points, double speed)
            {
                double distance = 0;
                foreach (var point in points)
                {
                    distance += Vector2.Distance(from, point);
                    from = point;
                }
                return distance / speed + 0.2 * points.Count + 0.2;
            }

            private void Issue(Command command)
            {
                var mover = _movers[command.Slot];
                var points = command.Waypoints.Concat(new[] { command.Target }).ToArray();
                mover.Path = new[] { mover.Client }.Concat(points).ToArray();
                mover.Direct = command.Waypoints.Length == 0;
                mover.Latest = command.Latest;
                mover.Start = _time + _options.ServerDelayMin + _random.NextDouble() * (_options.ServerDelayMax - _options.ServerDelayMin);
                // MoveForMechanic 與第一次 UpdateMovement（指定途經點時只在出發前判斷）。
                mover.Sprint = _time + TravelTime(mover.Client, points, TeaP2Motion.RunSpeed) > command.Latest ||
                    mover.Start + TravelTime(mover.Client, points, TeaP2Motion.RunSpeed) > command.Latest;
                mover.Speed = mover.Sprint ? TeaP2Motion.SprintSpeed : TeaP2Motion.RunSpeed;
                mover.NextCheck = mover.Start + 0.1;
            }

            private Vector2 Server(Mover mover, double time)
                => time <= mover.Start ? mover.Path[0] : TeaP2Motion.Along(mover.Path, (float)((time - mover.Start) * mover.Speed));

            /// <summary>客戶端看到的伺服器位置：規劃期間排程執行緒停住，停在停住前最後送出的位置。</summary>
            private Vector2 Sent(Mover mover, double time)
            {
                foreach (var (from, until) in _stalls)
                    if (time >= from && time < until)
                        return Server(mover, from);
                return Server(mover, time);
            }

            internal void AdvanceTo(double until)
            {
                while (_time + Step <= until + 1e-9)
                {
                    _time += Step;
                    foreach (var command in _pending.Where(c => !c.Cancelled && c.Issue <= _time + 1e-9).OrderBy(c => c.Issue).ToList())
                    {
                        _pending.Remove(command);
                        Issue(command);
                    }
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var mover = _movers[slot];
                        var end = mover.Path[mover.Path.Length - 1];
                        // 沒有途經點的移動：途中每 0.1 秒用目前位置重新判斷要不要衝刺（衝刺時從目前位置重新出發）。
                        if (mover.Direct && !mover.Sprint && _time >= mover.NextCheck && Vector2.Distance(mover.Client, end) > 0.025f)
                        {
                            mover.NextCheck = _time + 0.1;
                            if (_time + Vector2.Distance(mover.Client, end) / TeaP2Motion.RunSpeed + 0.4 > mover.Latest)
                            {
                                mover.Sprint = true;
                                mover.Speed = TeaP2Motion.SprintSpeed;
                                mover.Path = new[] { mover.Client, end };
                                mover.Start = _time + 0.02;
                            }
                        }
                        var sent = Sent(mover, _time);
                        var gap = Vector2.Distance(sent, mover.Client);
                        if (gap > 1e-6f)
                        {
                            var k = (float)(1 - Math.Exp(-Step / mover.Tau));
                            var stepLength = Math.Min(gap, Math.Max(gap * k, _options.ApproachFloor * (float)Step));
                            mover.Client += (sent - mover.Client) / gap * stepLength;
                        }
                    }
                    if (MissileTargets == null && _time >= EarthMissileCast)
                        MissileTargets = new[] { Client(D3), Client(D4) };
                    if (MineTargets == null && _time >= MineCast)
                        MineTargets = new[] { Client(D3), Client(D4) };
                    StepNisiIfDue();
                }
            }

            private void StepNisiIfDue()
            {
                while (true)
                {
                    var time = NisiGiven + _nisiStep * 0.1;
                    if (time >= StatusesCleared && _time >= StatusesCleared)
                    {
                        // 終審閉庭後全部清除（同 TeaP2.TickNisi 停止、狀態清除）。
                        for (var slot = 0; slot < 8; slot++)
                            Nisi[slot] = -1;
                        return;
                    }
                    if (time > _time + 1e-9 || time >= StatusesCleared)
                        return;
                    if (_nisiStep == 0)
                        for (var slot = 0; slot < 8; slot++)
                            if (Plan.InitialNisi[slot] >= 0)
                            {
                                Nisi[slot] = Plan.InitialNisi[slot];
                                NisiUntil[slot] = time + NisiSeconds;
                            }
                    var clashes = new List<(int A, int B)>();
                    var copies = new List<(int Slot, int From)>();
                    var before = (int[])Nisi.Clone();
                    StepNisi(Nisi, NisiUntil, time, Client, _ => true, clashes, copies);
                    for (var slot = 0; slot < 8; slot++)
                        if (before[slot] >= 0 && Nisi[slot] < 0)
                            NisiLog.Add(FormattableString.Invariant($"{time:0.0} slot {slot} 的 {before[slot]} 到期"));
                    foreach (var (slot, from) in copies)
                        NisiLog.Add(FormattableString.Invariant($"{time:0.0} slot {slot} 從 slot {from} 拿到 {Nisi[slot]}（{Stages.Last(s => s.Start <= time + 1e-6).Name}）"));
                    foreach (var (a, b) in clashes)
                    {
                        var text = $"{Stages.Last(s => s.Start <= time + 1e-6).Name}：slot {a} 與 slot {b}（不同字母）";
                        if (!Clashes.Contains(text))
                            Clashes.Add(text);
                    }
                    if (time <= VerdictEffect + 1e-6)
                        Array.Copy(Nisi, AtVerdict, 8);
                    if (_nisiStep % 1 == 0)
                        Trace.Add((time, Enumerable.Range(0, 8).Select(Client).ToArray()));
                    _nisiStep++;
                }
            }
        }

        /// <summary>
        /// 照時間軸跑完整個 P2（同 TeaP2.RunStage：每段開始時 SyncMotion、用實際位置與非判決建立並規劃，再照規劃下指令），
        /// 位置照實際執行方式推進。
        /// </summary>
        internal static Exec Run(TeaP2Plan plan, ExecOptions options)
        {
            var start = Enumerable.Range(0, 8).Select(slot => RingSpot(slot, OpeningRadius)).ToArray();
            var exec = new Exec(plan, options, start);
            var context = new TeaP2Context(plan);
            context.LiquidRage1 = context.Prison = context.Rounds[0].Spots[context.Rounds[0].Water[0]];
            context.LiquidRage2 = context.Rounds[1].Spots[context.Rounds[1].Water[0]];
            context.LiquidRage3 = context.Rounds[2].Spots[context.Rounds[2].Water[0]];
            var motion = context.Motion = new TeaP2Motion(start, 0);
            var busy = 0.0;
            for (var id = 0; id < Stages.Length; id++)
            {
                var planStart = Math.Max(Stages[id].Start, busy);
                exec.AdvanceTo(planStart);
                // SyncMotion：已經走完的人用實際位置對齊。
                for (var slot = 0; slot < 8; slot++)
                    if (motion.EndOf(slot) <= planStart)
                        motion.Anchor(slot, exec.Client(slot), planStart);
                var positions = Enumerable.Range(0, 8).Select(exec.Client).ToArray();
                context.Position = slot => positions[slot];
                context.Nisi = (int[])exec.Nisi.Clone();
                context.NisiUntil = (double[])exec.NisiUntil.Clone();
                if (id == StagePass3 || id == StageWater3Dps)
                    context.Holding = Enumerable.Range(0, 8).Select(slot => InStartingGroup(plan, slot) ? exec.Nisi[slot] : -1).ToArray();
                if (exec.MissileTargets != null)
                    context.Missiles = exec.MissileTargets;
                if (exec.MineTargets != null)
                    context.Mines = exec.MineTargets;
                if (id == StageFlamethrower)
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, Stages[id].Start);
                var stage = BuildStage(id, context);
                exec.Built[id] = stage;
                foreach (var slot in stage.Unresolved)
                    exec.Unresolved.Add($"{stage.Name}：slot {slot} 找不到路線");
                var planEnd = planStart + options.PlanDelay(id, exec.Random);
                exec.Stall(planStart, planEnd);
                if (options.Postpone)
                    TeaP2Data.Postpone(stage, motion, planEnd - stage.Start);
                busy = planEnd;
                foreach (var pair in stage.Targets)
                {
                    var slot = pair.Key;
                    stage.Waypoints.TryGetValue(slot, out var waypoints);
                    var depart = stage.DepartOf(slot);
                    var issue = depart <= planEnd + 1e-6 ? planEnd : depart;
                    var latest = options.CommandArrive(stage, slot, issue);
                    exec.Enqueue(slot, depart, issue, waypoints, pair.Value, latest);
                    exec.IssueLog.Add((id, slot, issue));
                }
            }
            exec.AdvanceTo(VerdictEffect + 0.05);
            return exec;
        }

        internal static List<string> Problems(Exec exec)
        {
            var problems = new List<string>(exec.Clashes);
            problems.AddRange(exec.Unresolved);
            for (var slot = 0; slot < 8; slot++)
                if (exec.AtVerdict[slot] != exec.Plan.Judgment[slot])
                    problems.Add($"終審閉庭：slot {slot} 非判決和判決不同");
            return problems;
        }
    }
}
