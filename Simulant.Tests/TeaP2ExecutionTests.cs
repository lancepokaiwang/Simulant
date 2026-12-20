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
    /// 這裡照模擬端實際的做法另外推進一次，每段用「實際」位置與非判決重新規劃（同 TeaP2.PlanAndIssue）：
    /// </para>
    /// <list type="bullet">
    /// <item>規劃時間：同 TeaP2 的時間軸（2026-12-20 起提前到 TeaP2Data.PlanTime 規劃，受指揮的人的位置用移動預測在開始時間的位置；
    /// 傳完非判決後退開的段落在開始時間規劃）。</item>
    /// <item>指令：同 PlanAndIssue（規劃算完才下指令，比開始時間晚的部分整段延後並重新檢查，見 TeaP2Data.Postpone、Revise；晚出發的人照排定時間）。
    /// 規劃期間排程執行緒停住，正在走的人收不到新的位置封包（SimMovementController），規劃完才補上。
    /// 每段開始時的預測對齊用 TeaP2Motion.Sync（同 TeaP2.SyncMotion）。</item>
    /// <item>速度：同 SimActorBehaviorController.TrySprint（「現在＋TravelTime」超過指令的到位時間就衝刺；
    /// TravelTime＝路程÷6＋0.2 秒×剩下的點數＋0.2 秒；沒有途經點的移動在途中每 0.1 秒用目前位置重新判斷）。
    /// 指令的到位時間同 RunStage（TeaP2Data.CommandArrive：規劃要衝刺的人給「現在」、其他人給停留時間，控制器的判斷一定照規劃）。
    /// 控制器的規則是照抄的（控制器不在 Data 裡，測試專案連結不到）；改控制器時這裡要跟著改，不過現在的做法只用到「一定衝刺／一定不衝刺」兩種結果，
    /// 只有 2026-12-19 以前的做法（ExecOptions.Before）會用到 TravelTime 的細節。</item>
    /// <item>位置：伺服器位置在指令後 ServerDelay 秒起沿路線等速前進；客戶端（判定用的位置）是伺服器位置的一階低通，時間常數 Tau。
    /// 〔記錄檔〕2026-12-19 使用者的模擬重播擬合：H2 起步 0.12 秒、τ 0.36（RMS 0.04 米，含 137 度的轉彎）；
    /// ST 衝刺 7.8 米／秒、起步 0.14 秒、τ 0.34（RMS 0.04 米）；D1 起步 0.20 秒、τ 0.26。</item>
    /// <item>機制（2026-12-20 審查後加入，見 Exec.Judge）：雷射戰輪、鷹式破壞砲、三次水雷分攤（含耐性降低的人）、大地飛彈、
    /// 計數（含同時在兩個圈裡）、寒冰飛彈與凍住活水之怒①、地雷、三次活水之怒的吸取。判定都用客戶端位置（同 TeaP2 的 PartyPosition），
    /// 吸取與地雷每 0.01 秒檢查（遊戲裡吸取每 0.2 秒、地雷每 0.1 秒判定一次，這裡比較嚴）。</item>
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
        private static ExecOptions Reported(int seed, bool before) => new ExecOptions
        {
            Seed = seed, ServerDelayMin = 0.12, ServerDelayMax = 0.14, TauMin = 0.34, TauMax = 0.36, Before = before,
            PlanDelay = (id, random) => ReportedPlanTimes.TryGetValue(id, out var time) ? time : 0.01,
        };

        [Fact]
        public void Reported_rows_support_clash_comes_from_the_old_dispatch()
        {
            var plan = CreatePlan(new Random(ReportedSeed));
            for (var seed = 1; seed <= 5; seed++)
            {
                // 原本的下指令方式：ST 衝刺（規劃是跑步），在躲冰牢傳遞④和往西走的 H2 相撞（同使用者的回報）。
                var before = Problems(Run(plan, Reported(seed, before: true)));
                Assert.Contains("躲冰牢：坦補入列（非判決傳遞④）：slot 1 與 slot 3（不同字母）", before);
                // 現在的做法：整個 P2 沒有人碰到不同字母，終審閉庭時字母和判決一致，機制也都沒有失敗。
                var after = Run(plan, Reported(seed, before: false));
                var problems = Problems(after).Concat(after.Failures).ToList();
                Assert.True(problems.Count == 0, $"seed {seed}: {string.Join(" | ", problems)}");
            }
        }

        /// <summary>
        /// 跑 plans 種組合（亂數種子 seed 產生），回傳有問題的組合：不同字母相撞、找不到路線、終審閉庭字母不對（Problems）、機制失敗（Exec.Failures），
        /// 以及規劃器沒有完整預留誤差的路線（TeaP2Stage.Tight、Narrow）。
        /// </summary>
        private List<string> Sweep(int seed, int plans, Func<int, ExecOptions> options, bool margins = true)
        {
            var random = new Random(seed);
            var bad = new List<string>();
            for (var i = 0; i < plans; i++)
            {
                var plan = CreatePlan(random);
                var exec = Run(plan, options(i));
                var problems = Problems(exec).Concat(exec.Failures).ToList();
                if (margins)
                    foreach (var stage in exec.Built.Values)
                    {
                        problems.AddRange(stage.Tight.Select(slot => $"{stage.Name}：slot {slot} 沒有預留誤差"));
                        problems.AddRange(stage.Narrow.Select(slot => $"{stage.Name}：slot {slot} 只預留一半誤差"));
                    }
                if (problems.Count > 0)
                    bad.Add($"plan {i}: {string.Join(" | ", problems)}");
            }
            foreach (var line in bad)
                _output.WriteLine(line);
            return bad;
        }

        /// <summary>
        /// 各種組合在執行誤差下（起步 0.10～0.25 秒、客戶端平滑 0.20～0.38 秒，每人不同）跑完 P2：不容許任何問題，
        /// 每個人的路線都要有完整的預留誤差（繁中服分支，2026-12-20 收緊：原本容許 1/40 的組合有問題）。
        /// slowPlanning 時各段規劃花的時間照使用者 2026-12-19 的外掛日誌。
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Execution_lag_sweep(bool slowPlanning)
        {
            const int plans = 200;
            var bad = Sweep(19, plans, i =>
            {
                var options = new ExecOptions { Seed = i + 1 };
                if (slowPlanning)
                    options.PlanDelay = (id, r) => ReportedPlanTimes.TryGetValue(id, out var time) ? time : 0.01;
                return options;
            });
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>使用者重播擬合的起步與平滑（起步 0.12～0.14 秒、平滑 0.34～0.36 秒，見類別說明），400 種組合都不能有問題（繁中服分支，2026-12-20）。</summary>
        [Fact]
        public void Fitted_lag_sweep()
        {
            const int plans = 400;
            var bad = Sweep(23, plans, i => new ExecOptions { Seed = i + 1, ServerDelayMin = 0.12, ServerDelayMax = 0.14, TauMin = 0.34, TauMax = 0.36 });
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>每段規劃花 0～0.3 秒（隨機）、每人起步不同，都不能有問題（繁中服分支，2026-12-20）。</summary>
        [Fact]
        public void Random_planning_time_sweep()
        {
            const int plans = 200;
            var bad = Sweep(29, plans, i => new ExecOptions { Seed = i + 1, PlanDelay = (id, r) => r.NextDouble() * 0.3 });
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>
        /// 單一段落的規劃特別慢（2026-12-20 審查：遊戲裡三輪日誌都有 0.17～1.49 秒的段落）。整段延後後 Revise 要讓時間固定的機制照樣成功：
        /// 活水之怒①：坦補再走（吸取①）、躲冰牢：DPS 排隊（吸取③）、計數集合與寒冰（計數、地雷）、大地飛彈閃避（下一段的計數集合）。
        /// 繁中服分支（2026-12-20）：收緊成不容許任何問題（原本容許 1 種），並加上非判決傳遞③：散開（不提前規劃，慢 0.5 秒時傳遞③的 D1 晚到，
        /// 水雷③提前規劃時傳遞還沒發生，見 WaitForPendingPasses）。
        /// </summary>
        [Theory]
        [InlineData(StageRage1Support, 0.2)]
        [InlineData(StageRage1Support, 0.3)]
        [InlineData(StageRage1Support, 0.5)]
        [InlineData(StageRowsDps, 0.2)]
        [InlineData(StageRowsDps, 0.3)]
        [InlineData(StageRowsDps, 0.5)]
        [InlineData(StageEnumeration, 0.3)]
        [InlineData(StageEnumeration, 0.5)]
        [InlineData(StageEarthMissile, 0.4)]
        [InlineData(StagePass3Apart, 0.5)]
        public void Single_slow_stage(int id, double delay)
        {
            const int plans = 30;
            // 大地飛彈閃避慢時，計數集合與寒冰的 D3 有時只能預留一半誤差（見 NarrowFactor），這裡只看實際的問題。
            var bad = Sweep(23, plans, i => new ExecOptions { Seed = i + 1, PlanDelay = (stage, r) => stage == id ? delay : 0.01 }, margins: id != StageEarthMissile);
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>
        /// 非判決傳遞③：散開（不提前規劃）規劃慢 0.5 秒：傳遞③的 D1 晚到 MT 身邊，水雷③提前規劃時兩人還沒傳完，
        /// 等傳遞的兩人豁免要延長（WaitForPendingPasses，繁中服分支 2026-12-20）。不延長時這 25 種組合有 1 種（plan 9）D1 找不到路線、和 D4 相撞。
        /// </summary>
        [Fact]
        public void Pass3_apart_slow_keeps_pending_pass_exempt()
        {
            const int plans = 25;
            var bad = Sweep(19, plans, i => new ExecOptions
            {
                Seed = i + 1, ServerDelayMin = 0.12, ServerDelayMax = 0.14, TauMin = 0.34, TauMax = 0.36,
                PlanDelay = (stage, r) => stage == StagePass3Apart ? 0.5 : 0.01,
            });
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>每一段輪流規劃慢 0.5 秒（其他段 0.01 秒），每段 8 種組合，都不能有人陣亡或傳錯（繁中服分支，2026-12-20）。</summary>
        [Fact]
        public void Every_stage_slow_once()
        {
            const int plans = 8;
            var bad = new List<string>();
            for (var id = 0; id < Stages.Length; id++)
            {
                var slow = id;
                bad.AddRange(Sweep(31 + id, plans, i => new ExecOptions { Seed = i + 1, PlanDelay = (stage, r) => stage == slow ? 0.5 : 0.01 }, margins: false)
                    .Select(line => $"{Stages[slow].Name} 慢：{line}"));
            }
            Assert.True(bad.Count == 0, $"{bad.Count} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>
        /// 提前規劃的時間（TeaP2Data.PlanTime，繁中服分支 2026-12-20）：不晚於開始時間、最多提早 PlanLeadMax 秒、不早於上一段，
        /// 規劃用到的狀況（PlanInputChanges）在開始時間前改變的，一定在規劃之前；傳完非判決後退開的段落與開場在開始時間規劃。
        /// </summary>
        [Fact]
        public void Plan_time_respects_inputs()
        {
            var previous = double.MinValue;
            for (var id = 0; id < Stages.Length; id++)
            {
                var start = Stages[id].Start;
                var at = PlanTime(id);
                Assert.True(at <= start + 1e-9, $"{Stages[id].Name}：{at} 晚於開始 {start}");
                Assert.True(at >= start - PlanLeadMax - 1e-9, $"{Stages[id].Name}：{at} 太早");
                Assert.True(at >= previous - 1e-9, $"{Stages[id].Name}：{at} 早於上一段 {previous}");
                if (id == 0 || PlansOnPassResult(id))
                    Assert.Equal(start, at, 6);
                foreach (var change in PlanInputChanges)
                    if (change <= start)
                        Assert.True(change < at, $"{Stages[id].Name}：狀況在 {change} 改變，規劃在 {at}");
                previous = at;
            }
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
            /// <summary>
            /// true 時用 2026-12-19 以前的下指令方式：到位時間給段落的 Arrive（控制器自己判斷要不要衝刺）、規劃花的時間不延後整段、
            /// 預測走完就定在實際位置。
            /// </summary>
            internal bool Before;
            internal int Seed = 1;
            /// <summary>每段規劃前呼叫（段落編號、狀況、這一輪；除錯用）。</summary>
            internal Action<int, TeaP2Context, Exec> Observe = null;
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
            private readonly HashSet<double> _judged = new HashSet<double>();
            private Vector2[] _hawks;
            private double _time;
            private int _nisiStep;
            internal readonly TeaP2Plan Plan;
            internal readonly TeaP2WaterThunder[] Rounds;
            internal readonly int[] Nisi = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly double[] NisiUntil = new double[8];
            internal readonly int[] AtVerdict = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly List<string> Clashes = new List<string>();
            /// <summary>機制失敗（每種只記一次）。</summary>
            internal readonly List<string> Failures = new List<string>();
            /// <summary>非判決的複製與到期（除錯用）。</summary>
            internal readonly List<string> NisiLog = new List<string>();
            internal readonly List<string> Unresolved = new List<string>();
            internal readonly Dictionary<int, TeaP2Stage> Built = new Dictionary<int, TeaP2Stage>();
            /// <summary>各段 BuildStage 實際花的秒數（離線量測用）。</summary>
            internal readonly Dictionary<int, double> BuildSeconds = new Dictionary<int, double>();
            /// <summary>各人每 0.1 秒的客戶端位置（除錯用）。</summary>
            internal readonly List<(double Time, Vector2[] Positions)> Trace = new List<(double, Vector2[])>();
            internal Vector2[] MissileTargets, MineTargets;
            /// <summary>三隻活水之怒出現的位置（水分攤引爆時持有者的位置，同 TeaP2.Burst）。</summary>
            internal readonly Vector2?[] Rages = new Vector2?[3];

            internal Exec(TeaP2Plan plan, ExecOptions options, IReadOnlyList<Vector2> start, TeaP2WaterThunder[] rounds)
            {
                Plan = plan;
                Rounds = rounds;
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

            /// <summary>同 RunStage：新的指令取消在 replaceFrom 或之後才出發的舊指令（replaceFrom 是延後前的出發時間）。</summary>
            internal void Enqueue(int slot, double replaceFrom, double depart, double issue, IReadOnlyList<Vector2> waypoints, Vector2 target, double latest)
            {
                foreach (var old in _pending)
                    if (old.Slot == slot && old.Depart >= replaceFrom - 1e-9)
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
                    // 規劃期間排程執行緒停住，排定在這段時間的指令（前幾段晚出發的人）等規劃完才送出（2026-12-20）。
                    var stalled = _stalls.Any(stall => _time >= stall.From - 1e-9 && _time < stall.Until - 1e-9);
                    foreach (var command in _pending.Where(c => !stalled && !c.Cancelled && c.Issue <= _time + 1e-9).OrderBy(c => c.Issue).ToList())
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
                    Judge();
                    StepNisiIfDue();
                }
            }

            private void Fail(string text)
            {
                if (!Failures.Contains(text))
                    Failures.Add(text);
            }

            /// <summary>這一步是不是剛到 time（每個時間只判定一次）。</summary>
            private bool Due(double time)
            {
                if (_time < time - 1e-9 || _judged.Contains(time))
                    return false;
                _judged.Add(time);
                return true;
            }

            private int[] Inside(Vector2 center, float radius) => Enumerable.Range(0, 8).Where(slot => Vector2.Distance(Client(slot), center) <= radius).ToArray();

            /// <summary>機制判定（同 TeaP2 的各個 Resolve；只看位置，不看易傷與血量）。</summary>
            private void Judge()
            {
                if (Due(ChakramEffect))
                    for (var i = 0; i < 2; i++)
                    {
                        var origin = ChakramPosition(Plan.Chakrams, i);
                        var heading = ChakramHeading(Plan.Chakrams, i, Plan.ChakramJitter[i]);
                        for (var slot = 0; slot < 8; slot++)
                            if (InRectangle(origin, heading, ChakramLength, ChakramHalfWidth, Client(slot)))
                                Fail($"雷射戰輪：slot {slot}");
                    }
                if (Due(HawkCast))
                    _hawks = Enumerable.Range(0, 8).Select(Client).ToArray();
                if (Due(HawkEffect))
                    for (var slot = 0; slot < 8; slot++)
                        if (_hawks.Any(center => Vector2.Distance(center, Client(slot)) <= HawkRadius))
                            Fail($"鷹式破壞砲：slot {slot}");
                for (var k = 0; k < 3; k++)
                    if (Due(CompressionBurst[k]))
                        JudgeBurst(k);
                if (Due(EarthMissileEffect))
                    foreach (var missile in MissileTargets)
                        foreach (var slot in Inside(missile, EarthMissileRadius))
                            Fail($"大地飛彈：slot {slot}");
                if (Due(EnumerationEffect))
                    JudgeEnumeration();
                for (var k = 0; k < 3; k++)
                    if (Rages[k] != null && _time >= CompressionBurst[k] + LiquidRageDelay + DrainArmDelay && _time <= RageGoneAt[k])
                        foreach (var slot in Inside(Rages[k].Value, DrainRadius))
                            Fail($"活水之怒{"①②③"[k]}的吸取：slot {slot}");
                if (MineTargets != null && _time >= MinesArmed && _time <= MinesDetonate)
                    foreach (var mine in MineTargets)
                        foreach (var slot in Inside(mine, MineTriggerRadius))
                            if (slot != ST)
                                Fail($"地雷：slot {slot}");
            }

            /// <summary>水雷分攤（同 TeaP2.Burst、AfterStack）：分組的人都要在範圍內、雷恰好 2 人、上一輪的持有者（耐性大幅降低）不能吃同屬性。</summary>
            private void JudgeBurst(int k)
            {
                var name = $"水雷{"①②③"[k]}";
                var groups = Rounds[k];
                var water = Inside(Client(groups.Water[0]), CompressionRadius);
                var thunder = Inside(Client(groups.Thunder[0]), CompressionRadius);
                foreach (var slot in groups.Water.Where(slot => !water.Contains(slot)))
                    Fail($"{name}：slot {slot} 不在衝擊波範圍內");
                foreach (var slot in groups.Thunder.Where(slot => !thunder.Contains(slot)))
                    Fail($"{name}：slot {slot} 不在衝擊雷範圍內");
                if (thunder.Length > ThunderPlayers)
                    Fail($"{name}：衝擊雷 {thunder.Length} 人");
                if (k > 0)
                {
                    var previousWater = Rounds[k - 1].Water[0];
                    var previousThunder = Rounds[k - 1].Thunder[0];
                    if (water.Contains(previousWater))
                        Fail($"{name}：slot {previousWater} 有水屬性耐性大幅降低又吃到衝擊波");
                    if (thunder.Contains(previousThunder))
                        Fail($"{name}：slot {previousThunder} 有雷屬性耐性大幅降低又吃到衝擊雷");
                }
                Rages[k] = Client(groups.Water[0]);
            }

            /// <summary>計數與寒冰飛彈（同 TeaP2.ResolveEnumerationAndIce）。</summary>
            private void JudgeEnumeration()
            {
                EnumerationGroups(Plan.Enumeration[0], Plan.Enumeration[1], out var north, out var south);
                var rings = Plan.Enumeration.Select(marked => Inside(Client(marked), EnumerationRadius)).ToArray();
                if (rings[0].Intersect(rings[1]).Any())
                    Fail("計數：有人同時在兩個圈裡");
                for (var i = 0; i < 2; i++)
                {
                    var marked = Plan.Enumeration[i];
                    var group = NorthGroup(north).Contains(marked) ? NorthGroup(north) : SouthGroup(south);
                    if (rings[i].Length != EnumerationPlayers || group.Any(slot => !rings[i].Contains(slot)))
                        Fail($"計數：slot {marked} 的圈是 {string.Join(",", rings[i])}");
                }
                var ice = Client(Plan.IceTank);
                foreach (var slot in Inside(ice, IceMissileRadius).Where(slot => slot != Plan.IceTank))
                    Fail($"寒冰飛彈：slot {slot}");
                if (Rages[0] != null && Vector2.Distance(ice, Rages[0].Value) > FreezeRadius)
                    Fail("寒冰飛彈：沒有凍住活水之怒①");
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
            var context = new TeaP2Context(plan);
            var exec = new Exec(plan, options, start, context.Rounds);
            // 活水之怒出現前先用預定的位置（持有者的水分攤站位），出現後改成實際位置（同 TeaP2.Context 的 _ragePosition）。
            var rages = Enumerable.Range(0, 3).Select(k => context.Rounds[k].Spots[context.Rounds[k].Water[0]]).ToArray();
            var motion = context.Motion = new TeaP2Motion(start, 0);
            var busy = 0.0;
            for (var id = 0; id < Stages.Length; id++)
            {
                // 同 TeaP2：提前到 PlanTime 規劃（2026-12-20）；2026-12-19 以前的做法在開始時間規劃。
                var planStart = Math.Max(options.Before ? Stages[id].Start : PlanTime(id), busy);
                exec.AdvanceTo(planStart);
                for (var slot = 0; slot < 8; slot++)
                {
                    if (!options.Before)
                        motion.Sync(slot, exec.Client(slot), planStart, directed: true);
                    else if (motion.EndOf(slot) <= planStart)
                        motion.Anchor(slot, exec.Client(slot), planStart);
                }
                // 提前規劃時，位置用移動預測在開始時間的位置（同 TeaP2.Context 的 previewAt）。
                var ahead = planStart < Stages[id].Start - 1e-9;
                var positions = Enumerable.Range(0, 8).Select(slot => ahead ? motion.PositionAt(slot, Stages[id].Start) : exec.Client(slot)).ToArray();
                context.Position = slot => positions[slot];
                context.Nisi = (int[])exec.Nisi.Clone();
                context.NisiUntil = (double[])exec.NisiUntil.Clone();
                for (var k = 0; k < 3; k++)
                    if (exec.Rages[k] != null && planStart >= CompressionBurst[k] + LiquidRageDelay)
                        rages[k] = exec.Rages[k].Value;
                context.LiquidRage1 = context.Prison = rages[0];
                context.LiquidRage2 = rages[1];
                context.LiquidRage3 = rages[2];
                if (id == StagePass3 || id == StageWater3Dps)
                    context.Holding = Enumerable.Range(0, 8).Select(slot => InStartingGroup(plan, slot) ? exec.Nisi[slot] : -1).ToArray();
                if (exec.MissileTargets != null)
                    context.Missiles = exec.MissileTargets;
                if (exec.MineTargets != null)
                    context.Mines = exec.MineTargets;
                if (id == StageFlamethrower)
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, Stages[id].Start);
                options.Observe?.Invoke(id, context, exec);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var stage = BuildStage(id, context);
                exec.BuildSeconds[id] = watch.Elapsed.TotalSeconds;
                exec.Built[id] = stage;
                var planEnd = planStart + options.PlanDelay(id, exec.Random);
                exec.Stall(planStart, planEnd);
                if (!options.Before)
                    Postpone(stage, context, planEnd - stage.Start);
                foreach (var slot in stage.Unresolved.Concat(stage.Late))
                    exec.Unresolved.Add($"{stage.Name}：slot {slot} 找不到路線");
                busy = planEnd;
                foreach (var pair in stage.Targets)
                {
                    var slot = pair.Key;
                    stage.Waypoints.TryGetValue(slot, out var waypoints);
                    var depart = stage.DepartOf(slot);
                    var issue = depart <= planEnd + 1e-6 ? planEnd : depart;
                    var latest = options.Before ? stage.Arrive : CommandArrive(stage, slot, issue, Hold);
                    exec.Enqueue(slot, stage.ReplaceFrom(slot), depart, issue, waypoints, pair.Value, latest);
                }
            }
            exec.AdvanceTo(VerdictEffect + 0.05);
            return exec;
        }

        /// <summary>非判決的問題：不同字母相撞、找不到路線、終審閉庭時字母和判決不同。機制失敗另外看 Exec.Failures。</summary>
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
