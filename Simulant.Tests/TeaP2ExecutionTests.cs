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
    /// 絕 亞歷山大殲滅戰 P2 的走位在「遊戲裡實際的執行方式」下的驗證（繁中服分支新增，2026-12-19）。
    /// <para>
    /// TeaP2DataTests 用規劃器自己的移動預測（TeaP2Motion）驗證，預測和遊戲裡的行為不一樣時抓不到
    /// （2026-12-19 使用者回報：躲冰牢傳遞④時 ST 與 H2 相撞，單元測試全部通過）。
    /// 這裡照模擬端實際的做法另外推進一次，每段用「實際」位置與非判決重新規劃（同 TeaP2.PlanAndIssue）：
    /// </para>
    /// <list type="bullet">
    /// <item>規劃時間：同 TeaP2 的時間軸（2026-12-20 起提前到 TeaP2Data.PlanTime 規劃，受指揮的人的位置用移動預測在開始時間的位置；
    /// 傳完非判決後退開的段落在開始時間規劃）。</item>
    /// <item>指令：同 PlanAndIssue（規劃算完才下指令，比開始時間晚的部分整段延後並重新檢查，見 TeaP2Data.Postpone、Revise；晚出發的人照排定時間）。
    /// 規劃期間排程執行緒停住，正在走的人收不到新的位置封包（SimMovementController），規劃完才補上；
    /// 停住時剛好走到途經點的人，下一段照應該走到途經點的時間接著走（同控制器，2026-12-20 第二次審查修正；ExecOptions.WaypointStallLoss 可以改回原本的做法比較）。
    /// 每段規劃前的預測對齊用 TeaP2Data.SyncPositions（同 TeaP2.PlanAndIssue）；提前規劃的段落在開始時間用 EarlyPlanStale 檢查、有變化就重新規劃（同 TeaP2.Replan）。</item>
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
    /// <item>示範模式以外（2026-12-20 第二次審查加入，見 ExecOptions.Undirected）：練習者本人不受指揮，照規劃器預測他的路線走，起步早晚與判定延遲另外設定；
    /// 也可以指定在某個時間陣亡的人（ExecOptions.Deaths）。</item>
    /// </list>
    /// </summary>
    public class TeaP2ExecutionTests
    {
        private readonly ITestOutputHelper _output;

        public TeaP2ExecutionTests(ITestOutputHelper output) => _output = output;

        // 繁中服分支：固定會造成 ST 與 H2 相撞的機制配置。只保留測試需要的站位與順序，
        // 不依賴原跑的重播種子或 CreatePlan 取亂數的順序。
        private static TeaP2Plan RowsSupportClashPlan() => new TeaP2Plan
        {
            Chakrams = ChakramLayout.EastWest,
            ChakramJitter = new[] { -0.0277723186f, 0.05820608f },
            NisiOnSupports = false,
            InitialNisi = new[] { -1, -1, -1, -1, 0, 1, 2, 3 },
            Judgment = new[] { 0, 2, 3, 1, 0, 3, 2, 1 },
            WaterStart = H2,
            ThunderStart = D3,
            WaterOrder = new[] { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 2, 0 } },
            IceTank = MT,
            Enumeration = new[] { D4, D2 },
        };

        // 〔記錄檔〕段落開始到第一次下走位指令的延遲，未列出的段落用 0.01 秒。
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
        public void Reported_rows_avoid_clashes_with_both_dispatch_timings()
        {
            var plan = RowsSupportClashPlan();
            for (var seed = 1; seed <= 5; seed++)
            {
                // 固定字母順序、持毒先入列之後，舊發令延遲也不該重現 ST 與 H2 相撞。
                var before = Problems(Run(plan, Reported(seed, before: true)));
                Assert.Empty(before);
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

        /// <summary>使用者重播擬合的起步與平滑（見類別說明）。</summary>
        private static ExecOptions Fitted(int seed) => new ExecOptions { Seed = seed, ServerDelayMin = 0.12, ServerDelayMax = 0.14, TauMin = 0.34, TauMax = 0.36 };

        /// <summary>
        /// 示範模式以外（練習者本人不受指揮）：8 個職能輪流當練習者，他照規劃器預測他的路線走（ExecOptions.Undirected），模擬隊員都不能出問題
        /// （繁中服分支，2026-12-20 第二次審查）。不同字母相撞、找不到路線、機制失敗與終審閉庭字母不對（NpcProblems）都不容許；
        /// 練習者照預測走也不能出事（PlayerOnly：預測本身要是安全的走法）；開始時間檢查提前規劃時不需要重新規劃，
        /// 他離預測都在 ReplanDistance 內（TeaP2Motion.FollowActual 沿路線對齊，審查前一律站在實際位置時最多差 7.8 米）。
        /// 他起步比預測早或晚 0.1 秒內（PlayerLagMin～PlayerLagMax）、判定位置落後 0.35 秒。
        /// 預留誤差不足（Tight、Narrow）不算：練習者的出發時間與路線不會讓，模擬隊員只能繞開他；8 個職能各 100 種組合約一成有人只能預留一半誤差（實際都沒有出事）。
        /// </summary>
        [Theory]
        [InlineData(MT)]
        [InlineData(ST)]
        [InlineData(H1)]
        [InlineData(H2)]
        [InlineData(D1)]
        [InlineData(D2)]
        [InlineData(D3)]
        [InlineData(D4)]
        public void Practice_player_sweep(int slot)
        {
            const int plans = 100;
            var random = new Random(23);
            var bad = new List<string>();
            var worst = 0f;
            for (var i = 0; i < plans; i++)
            {
                var options = Fitted(i + 1);
                options.Undirected = slot;
                var exec = Run(CreatePlan(random), options);
                var problems = NpcProblems(exec, slot).Concat(PlayerOnly(exec, slot).Select(line => "練習者：" + line))
                    .Concat(exec.Replans.Select(line => "重新規劃：" + line)).ToList();
                if (problems.Count > 0)
                    bad.Add($"plan {i}: {string.Join(" | ", problems)}");
                foreach (var (stage, error) in exec.PredictionErrors)
                    worst = Math.Max(worst, error);
            }
            foreach (var line in bad)
                _output.WriteLine(line);
            _output.WriteLine($"練習者離預測最多 {worst:0.00} 米");
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
            Assert.True(worst < ReplanDistance, $"練習者離預測 {worst:0.00} 米");
        }

        /// <summary>
        /// 練習者本人沒有照預測走（每次移動有三成機會在途中停 1 秒）：開始時間檢查提前規劃時離預測超過 ReplanDistance 要重新規劃（繁中服分支，2026-12-20 第二次審查）。
        /// 只檢查重新規劃有發生、重新規劃的段落沒有人找不到路線；途中停下的那一段模擬隊員照原本的規劃走，可能出事（規劃只在段落開始前做一次，見 TC-PORT-TODO）。
        /// </summary>
        [Fact]
        public void Practice_player_off_prediction_replans()
        {
            const int plans = 10;
            var random = new Random(37);
            var replans = 0;
            for (var i = 0; i < plans; i++)
            {
                var options = Fitted(i + 1);
                options.Undirected = D2;
                options.PlayerPauseChance = 0.3;
                var exec = Run(CreatePlan(random), options);
                replans += exec.Replans.Count;
                foreach (var line in exec.Replans)
                    _output.WriteLine($"plan {i}: {line}");
            }
            Assert.True(replans > 0, "沒有重新規劃");
        }

        /// <summary>
        /// 提前規劃後、開始時間前有人陣亡（繁中服分支，2026-12-20 第二次審查）：開始時間要重新規劃（EarlyPlanStale 看到存活改變），
        /// 陣亡沒有改變傳遞結果的問題都不容許（DeathProblems：陣亡讓之後的傳遞拿錯字母、真實副本一樣會出事的不算）。
        /// 陣亡的時間在 PlanTime 到開始時間之間；規劃改到前一段的出發送出之後（DeferPlanTime）、陣亡時還沒規劃的段落不需要重新規劃，
        /// 只要求「陣亡時已經提前規劃、還沒開始」的段落存在時有重新規劃。
        /// </summary>
        [Fact]
        public void Death_before_stage_start_replans()
        {
            const int plans = 100;
            var random = new Random(41);
            var bad = new List<string>();
            int missing = 0, expecting = 0;
            for (var i = 0; i < plans; i++)
            {
                var plan = CreatePlan(random);
                var baseline = Run(plan, Fitted(i + 1));
                var options = Fitted(i + 1);
                options.Deaths = new[] { RandomDeath(new Random(41000 + i)) };
                var exec = Run(plan, options);
                var death = options.Deaths[0].Time;
                var expected = exec.EarlyPlannedAt.Any(pair => pair.Value < death && Stages[pair.Key].Start > death);
                if (expected)
                    expecting++;
                if (expected && !exec.Replans.Any(line => line.EndsWith("陣亡")))
                    missing++;
                var problems = DeathProblems(baseline, exec, -1);
                if (problems.Count > 0)
                    bad.Add($"plan {i}（slot {options.Deaths[0].Slot} 在 {options.Deaths[0].Time:0.00} 陣亡）: {string.Join(" | ", problems)}");
            }
            foreach (var line in bad)
                _output.WriteLine(line);
            _output.WriteLine($"{expecting}/{plans} 輪陣亡時已經有提前規劃、還沒開始的段落");
            Assert.True(expecting >= plans * 9 / 10, $"只有 {expecting}/{plans} 輪測到提前規劃後陣亡");
            Assert.True(missing == 0, $"{missing}/{expecting} 輪陣亡後沒有重新規劃");
            Assert.True(bad.Count == 0, $"{bad.Count}/{plans} 個組合有問題：{bad.FirstOrDefault()}");
        }

        /// <summary>
        /// 不受指揮的人對齊實際位置（TeaP2Motion.Sync／FollowActual，繁中服分支 2026-12-20 第二次審查）：在路線旁就沿同一條路線、同樣的速度重新算時間，
        /// 離路線太遠或快走完時站在實際位置，還沒起步時不改，之後才出發的移動保留。
        /// </summary>
        [Fact]
        public void Follow_actual_keeps_route_and_retimes()
        {
            var start = Enumerable.Range(0, 8).Select(slot => new Vector2(100, 100 + slot * 3)).ToArray();
            var from = start[0];
            var to = new Vector2(112, 100);
            TeaP2Motion Moving()
            {
                var motion = new TeaP2Motion(start, 0);
                // 10 秒出發、跑速（12 米 2 秒），10.5 秒起步（StartLag）；11.5 秒預測在 (106, 100)。
                motion.Add(0, 10, 20, new[] { to });
                return motion;
            }
            void Near(Vector2 expected, Vector2 actual) => Assert.True(Vector2.Distance(expected, actual) < 1e-3f, $"{actual} 不是 {expected}");

            // 晚了、在路線旁：現在剛好在實際位置，之後照同樣速度走到終點。
            var behind = Moving();
            var late = new Vector2(104.5f, 100.4f);
            behind.Sync(0, late, 11.5, directed: false);
            Near(late, behind.PositionAt(0, 11.5));
            Near(to, behind.PositionAt(0, 30));
            Assert.Equal(11.5 + Vector2.Distance(late, to) / TeaP2Motion.RunSpeed, behind.EndOf(0), 3);

            // 早了：同樣沿路線，提早到。
            var ahead = Moving();
            ahead.Sync(0, new Vector2(109, 100), 11.5, directed: false);
            Near(new Vector2(109, 100), ahead.PositionAt(0, 11.5));
            Assert.Equal(12.0, ahead.EndOf(0), 3);

            // 離路線超過 FollowTolerance：站在實際位置。
            var away = Moving();
            var off = new Vector2(106, 100 + TeaP2Motion.FollowTolerance + 0.5f);
            away.Sync(0, off, 11.5, directed: false);
            Near(off, away.PositionAt(0, 11.5));
            Near(off, away.PositionAt(0, 30));

            // 離終點不到 SettleDistance：站在實際位置。
            var done = Moving();
            var almost = new Vector2(112 - TeaP2Motion.SettleDistance / 2, 100);
            done.Sync(0, almost, 11.5, directed: false);
            Near(almost, done.PositionAt(0, 30));

            // 還沒起步（站在起點）：預測不變。
            var waiting = Moving();
            waiting.Sync(0, from, 10.2, directed: false);
            Near(new Vector2(106, 100), waiting.PositionAt(0, 11.5));

            // 之後才出發的移動保留，起點改成新預測在出發時的位置。
            var chained = Moving();
            var next = new Vector2(112, 110);
            chained.Add(0, 14, 20, new[] { next });
            chained.Sync(0, late, 11.5, directed: false);
            Near(to, chained.PositionAt(0, 14));
            Near(next, chained.PositionAt(0, 30));
        }

        /// <summary>
        /// 整段延後（Postpone）時，這一段讓兩人等傳遞完成時延長的前幾段配對豁免（TeaP2Stage.HeldPairs）也一起延後（繁中服分支，2026-12-20 第二次審查）；
        /// 其他前幾段的豁免不變。
        /// </summary>
        [Fact]
        public void Postpone_delays_held_pass_exemptions()
        {
            var context = new TeaP2Context(CreatePlan(new Random(5)))
            {
                Motion = new TeaP2Motion(Enumerable.Range(0, 8).Select(slot => new Vector2(100, 100 + slot * 3)).ToArray(), 0),
            };
            context.Motion.Exemptions.Add((MT, D2, 100.0));
            context.Motion.Exemptions.Add((ST, D1, 100.0));
            var stage = new TeaP2Stage(StageWater3Dps, Stages[StageWater3Dps].Name, Stages[StageWater3Dps].Start, Stages[StageWater3Dps].Arrive, Stages[StageWater3Dps].Deadline);
            stage.HeldPairs.Add(Math.Min(MT, D2) * 8 + Math.Max(MT, D2));
            Postpone(stage, context, 0.4, revise: false);
            Assert.Equal(100.4, context.Motion.Exemptions.Single(e => e.A == MT && e.B == D2).Until, 6);
            Assert.Equal(100.0, context.Motion.Exemptions.Single(e => e.A == ST && e.B == D1).Until, 6);
        }

        // 只在本測試依逐拍的坦克實際位置推進兩隻首領。受控的 9 m/s 等速模型，
        // 不宣稱驗過共用追擊控制器。用原走位、非判決、地雷和水雷檢查，不放寬判準。
        [Theory]
        [InlineData(5)]
        [InlineData(23)]
        // ST 在螺旋槳強風起讀後才出發，必須從側面入列，不能直接穿過別的字母。
        [InlineData(34)]
        [InlineData(41)]
        [InlineData(54)]
        [InlineData(96)]
        [InlineData(116)]
        [InlineData(814435721)]
        public void Moving_bosses_keep_mechanics_and_transfers_safe(int seed)
        {
            var options = Fitted(seed);
            var bj = BruteJusticeStart;
            var cc = CruiseChaserStart;
            var kick = 0f;
            var seen = 0;
            var frozen = WaterSpots[0][0];
            Vector2 Follow(Vector2 from, Vector2 target, float radius)
            {
                var delta = target - from;
                var run = delta.Length() - radius - 2.5f;
                return run <= 0 ? from : from + Vector2.Normalize(delta) * Math.Min(run, (float)(9 * Step));
            }
            options.TrackBosses = exec =>
            {
                var t = exec.Time;
                bool Between(double from, double to) => t >= from - 1e-7 && t < to - 1e-7;
                bool At(double at) => Math.Abs(t - at) < Step / 2;
                if (t < BossesTargetable)
                    return;
                if (!Between(NisiCast, NisiCast + NisiCastTime) && !Between(LinkUpCast, LinkUpCast + LinkUpCastTime)
                    && !Between(MissileCommandCast, MissileCommandCast + MissileCommandCastTime)
                    && !Between(JudgmentCast, JudgmentCast + JudgmentCastTime)
                    && !Between(FlamethrowerCast, FlamethrowerEffect + Step)
                    && !Between(VerdictCast, VerdictCast + VerdictCastTime))
                    bj = Follow(bj, exec.Client(MT), BruteJusticeHitbox);
                if (!TornadoCast.Any(start => Between(start, start + TornadoCastTime))
                    && !Between(GuidanceCast, GuidanceCast + GuidanceCastTime)
                    && !Between(PhotonCast[0], PhotonCast[0] + PhotonCastTime)
                    && !Between(SpinKickCast, SpinKickEffect + Step)
                    && !Between(LimiterCutCast, InvincibleUntil)
                    && !Between(PropellerCast, PropellerEffect + Step))
                    cc = Follow(cc, exec.Client(ST), CruiseChaserHitbox);
                if (At(SpinKickCast))
                    kick = HeadingTo(cc, exec.Client(ST));
                if (At(SpinKickEffect))
                {
                    seen++;
                    for (var slot = 0; slot < 8; slot++)
                        Assert.False(InCone(cc, kick, SpinKickRadius, SpinKickAngle, exec.Judged(slot)));
                }
                if (At(11))
                {
                    seen++;
                    foreach (var slot in new[] { MT, ST })
                        Assert.InRange(Vector2.Distance(exec.Client(slot), RingSpot(slot, OpeningRadius)), 0f, 0.25f);
                }
                if (At(EarthMissileCast))
                {
                    seen++;
                    var far = Enumerable.Range(0, 8).OrderByDescending(i => Vector2.Distance(bj, exec.Judged(i))).Take(2);
                    Assert.Equal(new[] { D3, D4 }, far.OrderBy(i => i).ToArray());
                }
                if (At(FlamethrowerEffect))
                {
                    seen++;
                    Assert.InRange(Vector2.Distance(bj, FlameBossSpot), 0f, 2.5f);
                    var heading = HeadingTo(bj, exec.Client(MT));
                    Assert.True(exec.Rages[1].HasValue);
                    Assert.True(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, exec.Rages[1].Value));
                    for (var slot = 1; slot < 8; slot++)
                        Assert.False(InCone(bj, heading, FlamethrowerRadius, FlamethrowerAngle, exec.Judged(slot)), $"大火炎放射誤中 slot={slot}");
                }
                if (At(PropellerEffect))
                {
                    seen++;
                    for (var slot = 0; slot < 8; slot++)
                        Assert.True(Shadowed(cc, frozen, PrisonRadius, exec.Judged(slot)), $"冰牢 slot={slot}");
                }
            };
            options.Observe = (id, context, exec) =>
            {
                context.GuideBrute = context.GuideCruise = true;
                context.CheckRowPositions = true;
                context.BruteJustice = bj;
                context.CruiseChaserHide = cc;
                frozen = context.Prison;
                if (id == StageSpinKick)
                {
                    context.KickHeading = kick;
                    context.KickOrigin = cc;
                }
            };
            var result = Run(CreatePlan(new Random(seed)), options);
            Assert.Equal(5, seen);
            Assert.Empty(Problems(result).Concat(result.Failures));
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
            /// <summary>每段規劃花的時間（段落編號、亂數）；遊戲裡量到 0.01～0.9 秒。開始時間重新規劃時再呼叫一次。</summary>
            internal Func<int, Random, double> PlanDelay = (id, random) => 0.01;
            /// <summary>
            /// true 時用 2026-12-19 以前的下指令方式：到位時間給段落的 Arrive（控制器自己判斷要不要衝刺）、規劃花的時間不延後整段、
            /// 預測走完就定在實際位置。
            /// </summary>
            internal bool Before;
            internal int Seed = 1;
            /// <summary>每段規劃前呼叫（段落編號、狀況、這一輪；除錯用）。</summary>
            internal Action<int, TeaP2Context, Exec> Observe = null;
            internal Action<Exec> TrackBosses;
            /// <summary>每段規劃、延後（Postpone）完呼叫（段落、狀況；繁中服分支 2026-12-20 第二次審查，測豁免用）。</summary>
            internal Action<TeaP2Stage, TeaP2Context> AfterPlan = null;
            /// <summary>
            /// 不受指揮的人（練習者本人，示範模式以外）；-1 為沒有（全員是模擬隊員，同示範模式）。繁中服分支（2026-12-20，第二次審查）：
            /// 他照規劃器預測他走的路線（stage.Waypoints＋目標：TeaP2Data.BasePoints 加上 StagePlanner.ChooseUndirected 繞開危險範圍與站在原地的人的途經點），
            /// 每段在規劃的出發時間後 PlayerLagMin～PlayerLagMax 秒起步（預測是 StartLag 0.5 秒），
            /// 速度同預測（照原路線的 TeaP2Motion.Speed，記在 stage.Sprint）；位置沒有網路延遲與平滑，判定位置落後 PlayerJudgementLag 秒（同 SimActor.JudgementPosition，預設 0.35 秒）。
            /// </summary>
            internal int Undirected = -1;
            internal double PlayerLagMin = 0.4, PlayerLagMax = 0.6;
            internal double PlayerJudgementLag = 0.35;
            /// <summary>練習者本人每次移動在途中停下 PlayerPause 秒的機率（沒有照預測走，測開始時間重新規劃；預設不停）。</summary>
            internal double PlayerPauseChance;
            internal double PlayerPause = 1.0;
            /// <summary>在指定時間陣亡的人（繁中服分支，2026-12-20 第二次審查：測提前規劃後、開始時間前有人陣亡）。</summary>
            internal (int Slot, double Time)[] Deaths = Array.Empty<(int, double)>();
            /// <summary>
            /// 排程執行緒停住（規劃）期間走到途經點時，true：下一段從停住結束的那一刻才開始走（2026-12-20 第二次審查修正前的 SimMovementController：
            /// UpdatedAt＝現在，停住的時間沒有補回來）；false（預設，同修正後的控制器）：照應該走到途經點的時間接著走。
            /// 繁中服分支（2026-12-20，第二次審查）加入。量測：每段輪流假設規劃花 0.5 秒，true 時 3500 輪有 3 輪模擬隊員相撞，false 時 0 輪，因此修正控制器。
            /// </summary>
            internal bool WaypointStallLoss = false;
        }

        private sealed class Mover
        {
            internal Vector2 Client;
            internal Vector2[] Path;
            /// <summary>下指令（送出第一個位置封包）的時間（排程時間）。</summary>
            internal double Issue;
            /// <summary>位置封包從送出到客戶端開始照它移動的延遲（秒）。</summary>
            internal double Delay;
            /// <summary>各段（Path[i]→Path[i+1]）開始走的排程時間；算到哪裡記到哪裡（見 Exec.PathAt）。</summary>
            internal readonly List<double> LegStart = new List<double>();
            internal double Speed;
            internal bool Direct;
            internal bool Sprint;
            internal double Latest;
            internal double NextCheck;
            internal double Tau;
        }

        private sealed class Command
        {
            internal int Slot, Stage;
            internal double Issue, Depart, Latest;
            internal Vector2[] Waypoints;
            internal Vector2 Target;
            internal bool Cancelled;
        }

        /// <summary>練習者本人的一次移動（見 ExecOptions.Undirected）。</summary>
        private sealed class PlayerCommand
        {
            internal int Stage;
            /// <summary>規劃的出發時間（預測從這時起加 StartLag 才走）與實際起步的時間。</summary>
            internal double Depart, Issue, Arrive;
            internal Vector2[] Points;
            /// <summary>預測他衝刺（stage.Sprint）。</summary>
            internal bool Sprint;
            internal bool Cancelled;
        }

        /// <summary>一個問題（陣亡、相撞、找不到路線等）與牽涉的人；Kind 見 Exec.Issues。</summary>
        internal sealed class Issue
        {
            internal string Text;
            internal int[] Slots;
            internal string Kind;
            /// <summary>相撞發生在第幾次非判決判定（見 Exec.NisiBefore）；其他為 -1。</summary>
            internal int NisiStep = -1;
            /// <summary>發生在哪一段（找不到路線是規劃的段落，其他是發生時已經開始的最後一段）。</summary>
            internal int Stage = -1;
        }

        /// <summary>這個時間已經開始的最後一段。</summary>
        internal static int StageAt(double time)
        {
            var id = 0;
            while (id + 1 < Stages.Length && Stages[id + 1].Start <= time + 1e-6)
                id++;
            return id;
        }

        /// <summary>這個時間（含）之後第一次非判決判定是第幾次（Exec.NisiBefore 的索引）。</summary>
        private static int NisiStepAt(double time) => Math.Max(0, (int)Math.Ceiling((time - NisiGiven) / 0.1 - 1e-6));

        /// <summary>照實際執行方式推進的一輪。</summary>
        internal sealed class Exec
        {
            private readonly Mover[] _movers = new Mover[8];
            private readonly List<Command> _pending = new List<Command>();
            private readonly List<PlayerCommand> _playerPending = new List<PlayerCommand>();
            private readonly List<(double From, double Until)> _stalls = new List<(double, double)>();
            private readonly Random _random, _playerRandom;
            private readonly ExecOptions _options;
            private readonly HashSet<double> _judged = new HashSet<double>();
            private readonly List<Vector2> _playerHistory = new List<Vector2>();
            private readonly Dictionary<int, List<Issue>> _unresolved = new Dictionary<int, List<Issue>>();
            private Vector2[] _hawks;
            private double _time;
            private int _nisiStep;
            private Vector2[] _playerPath;
            private double _playerStart, _playerSpeed, _playerPauseAt = double.MaxValue;
            internal readonly TeaP2Plan Plan;
            /// <summary>三次水、雷分攤的成員與站位：一開始是預定的（PlannedWaterThunder），規劃水雷那一段時照實際的持有者與存活重排（同 TeaP2.PrepareRound）。</summary>
            internal readonly TeaP2WaterThunder[] Rounds;
            internal readonly int[] Nisi = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly double[] NisiUntil = new double[8];
            internal readonly int[] AtVerdict = Enumerable.Repeat(-1, 8).ToArray();
            internal readonly bool[] Alive = Enumerable.Repeat(true, 8).ToArray();
            /// <summary>目前的水、雷壓縮持有者（同 TeaP2 的 _water、_thunder），與各次引爆時的持有者。</summary>
            internal int WaterHolder, ThunderHolder;
            internal readonly int[] RoundWater = { -1, -1, -1 }, RoundThunder = { -1, -1, -1 };
            internal readonly List<string> Clashes = new List<string>();
            /// <summary>機制失敗（每種只記一次）。</summary>
            internal readonly List<string> Failures = new List<string>();
            /// <summary>
            /// 所有問題與牽涉的人（繁中服分支，2026-12-20 第二次審查）。Kind：clash（不同字母相撞）、unresolved（找不到路線）、
            /// move（站位或走位造成的失敗）、death（只有有人陣亡才會發生的失敗：持有者或計數目標陣亡、計數的組員陣亡）。
            /// </summary>
            internal readonly List<Issue> Issues = new List<Issue>();
            /// <summary>每次非判決判定前每個人的字母（陣亡測試用來判斷相撞是不是陣亡改變了傳遞的結果）。</summary>
            internal readonly List<int[]> NisiBefore = new List<int[]>();
            /// <summary>非判決的複製與到期（除錯用）。</summary>
            internal readonly List<string> NisiLog = new List<string>();
            /// <summary>
            /// 提前規劃的段落到了開始時間，練習者本人的實際位置離規劃時預測的位置多遠（段落、米；繁中服分支 2026-12-20 第二次審查，量測 FollowActual 用）。
            /// </summary>
            internal readonly List<(int Stage, float Error)> PredictionErrors = new List<(int, float)>();
            /// <summary>走到途經點時排程執行緒正好停住的次數與停住剩下的秒數（WaypointStallLoss 為 true 時這段時間沒有補回來；量測用）。</summary>
            internal readonly List<double> WaypointStalls = new List<double>();
            /// <summary>開始時間重新規劃的段落與原因（繁中服分支，2026-12-20 第二次審查）。</summary>
            internal readonly List<string> Replans = new List<string>();
            internal readonly Dictionary<int, TeaP2Stage> Built = new Dictionary<int, TeaP2Stage>();
            /// <summary>各段 BuildStage 實際花的秒數（離線量測用）。</summary>
            internal readonly Dictionary<int, double> BuildSeconds = new Dictionary<int, double>();
            /// <summary>各段第一次提前規劃（在開始時間前規劃完）的時間（陣亡測試用來判斷陣亡時是否已經規劃過）。</summary>
            internal readonly Dictionary<int, double> EarlyPlannedAt = new Dictionary<int, double>();
            /// <summary>提前規劃改到前一段的出發送出之後（TeaP2Data.DeferPlanTime）的段落與時間。</summary>
            internal readonly List<(int Stage, double Time)> Deferred = new List<(int, double)>();
            /// <summary>各人每 0.1 秒的判定位置（除錯用）。</summary>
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
                _playerRandom = new Random(options.Seed * 7919 + 17);
                WaterHolder = plan.WaterStart;
                ThunderHolder = plan.ThunderStart;
                for (var slot = 0; slot < 8; slot++)
                    _movers[slot] = new Mover
                    {
                        Client = start[slot],
                        Path = new[] { start[slot] },
                        Speed = TeaP2Motion.RunSpeed,
                        Tau = options.TauMin + _random.NextDouble() * (options.TauMax - options.TauMin),
                    };
                if (options.Undirected >= 0)
                {
                    _playerPath = new[] { start[options.Undirected] };
                    _playerSpeed = TeaP2Motion.RunSpeed;
                }
            }

            internal double Time => _time;
            /// <summary>位置：模擬隊員是客戶端位置，練習者本人是自己的位置（同 TeaP2 讀的 Scene.Party[slot].Pos）。</summary>
            internal Vector2 Client(int slot) => _movers[slot].Client;
            /// <summary>判定位置（同 TeaP2 的 PartyPosition）：練習者本人落後 PlayerJudgementLag 秒，其他人同 Client。</summary>
            internal Vector2 Judged(int slot)
            {
                if (slot != _options.Undirected || _playerHistory.Count == 0)
                    return Client(slot);
                var index = (int)Math.Round((_time - _options.PlayerJudgementLag) / Step) - 1;
                return index < 0 ? _playerPath[0] : _playerHistory[Math.Min(index, _playerHistory.Count - 1)];
            }
            internal bool IsAlive(int slot) => slot >= 0 && slot < 8 && Alive[slot];
            /// <summary>練習者本人在 time（不晚於現在）的位置（量測用）。</summary>
            internal Vector2 PlayerHistoryAt(double time)
            {
                var index = (int)Math.Round(time / Step) - 1;
                return index < 0 || _playerHistory.Count == 0 ? _playerPath[0] : _playerHistory[Math.Min(index, _playerHistory.Count - 1)];
            }
            internal Random Random => _random;
            /// <summary>找不到路線（Issues 裡 Kind 為 unresolved 的；重新規劃作廢的段落不算）。</summary>
            internal List<string> Unresolved => _unresolved.OrderBy(pair => pair.Key).SelectMany(pair => pair.Value).Select(issue => issue.Text).ToList();
            internal IEnumerable<Issue> AllIssues => Issues.Concat(_unresolved.OrderBy(pair => pair.Key).SelectMany(pair => pair.Value));
            /// <summary>還沒送出的模擬隊員指令排定的時間（同 TeaP2 的 _pendingMoves；TeaP2Data.DeferPlanTime 用，繁中服分支 2026-12-20 第二次審查）。</summary>
            internal IEnumerable<double> PendingIssues => _pending.Where(command => !command.Cancelled).Select(command => command.Issue);

            internal void Stall(double from, double until)
            {
                if (until > from)
                    _stalls.Add((from, until));
            }

            /// <summary>同 RunStage：新的指令取消在 replaceFrom 或之後才出發的舊指令（replaceFrom 是延後前的出發時間）。</summary>
            internal void Enqueue(int slot, int stage, double replaceFrom, double depart, double issue, IReadOnlyList<Vector2> waypoints, Vector2 target, double latest)
            {
                foreach (var old in _pending)
                    if (old.Slot == slot && old.Depart >= replaceFrom - 1e-9)
                        old.Cancelled = true;
                _pending.RemoveAll(old => old.Cancelled);
                _pending.Add(new Command
                {
                    Slot = slot, Stage = stage, Depart = depart, Issue = issue, Latest = latest, Target = target,
                    Waypoints = waypoints?.ToArray() ?? Array.Empty<Vector2>(),
                });
            }

            /// <summary>練習者本人這一段的移動：規劃的出發時間後 PlayerLagMin～PlayerLagMax 秒起步，照 points 走（取代同時或之後才出發的舊移動）。</summary>
            internal void PlayerPlan(int stage, double depart, IReadOnlyList<Vector2> points, double arrive, bool sprint)
            {
                foreach (var old in _playerPending)
                    if (old.Depart >= depart - 1e-9)
                        old.Cancelled = true;
                _playerPending.RemoveAll(old => old.Cancelled);
                var lag = _options.PlayerLagMin + _playerRandom.NextDouble() * (_options.PlayerLagMax - _options.PlayerLagMin);
                _playerPending.Add(new PlayerCommand { Stage = stage, Depart = depart, Issue = depart + lag, Arrive = arrive, Sprint = sprint, Points = points.ToArray() });
            }

            /// <summary>重新規劃前取消這一段排定的指令與記下的「找不到路線」（同 TeaP2.Replan）。</summary>
            internal void CancelStage(int stage)
            {
                _pending.RemoveAll(command => command.Stage == stage);
                _playerPending.RemoveAll(command => command.Stage == stage);
                _unresolved.Remove(stage);
            }

            internal void AddUnresolved(TeaP2Stage stage, int slot)
            {
                if (!_unresolved.TryGetValue(stage.Id, out var list))
                    _unresolved[stage.Id] = list = new List<Issue>();
                list.Add(new Issue { Text = $"{stage.Name}：slot {slot} 找不到路線", Slots = new[] { slot }, Kind = "unresolved", Stage = stage.Id });
            }

            /// <summary>同 TeaP2.PrepareRound：依目前的持有者與存活決定這一次水雷分攤的成員與站位。</summary>
            internal void PrepareRound(int round)
            {
                var previous = round > 0 ? RoundWater[round - 1] : -1;
                var groups = WaterThunderGroups(round + 1, WaterHolder, ThunderHolder, previous, IsAlive);
                AssignSpots(groups, round + 1, Plan.WaterOrder[round]);
                Rounds[round] = groups;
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

            private void Dispatch(Command command)
            {
                if (!Alive[command.Slot])
                    return;
                var mover = _movers[command.Slot];
                var points = command.Waypoints.Concat(new[] { command.Target }).ToArray();
                mover.Path = new[] { mover.Client }.Concat(points).ToArray();
                mover.LegStart.Clear();
                mover.Direct = command.Waypoints.Length == 0;
                mover.Latest = command.Latest;
                mover.Issue = _time;
                mover.Delay = _options.ServerDelayMin + _random.NextDouble() * (_options.ServerDelayMax - _options.ServerDelayMin);
                var start = mover.Issue + mover.Delay;
                // MoveForMechanic 與第一次 UpdateMovement（指定途經點時只在出發前判斷）。
                mover.Sprint = _time + TravelTime(mover.Client, points, TeaP2Motion.RunSpeed) > command.Latest ||
                    start + TravelTime(mover.Client, points, TeaP2Motion.RunSpeed) > command.Latest;
                mover.Speed = mover.Sprint ? TeaP2Motion.SprintSpeed : TeaP2Motion.RunSpeed;
                mover.NextCheck = start + 0.1;
            }

            private void IssuePlayer(PlayerCommand command)
            {
                var slot = _options.Undirected;
                if (!Alive[slot])
                    return;
                var from = Client(slot);
                _playerPath = new[] { from }.Concat(command.Points).ToArray();
                // 速度同移動預測（StagePlanner.ChooseUndirected：照原路線決定，記在 stage.Sprint）。
                _playerSpeed = command.Sprint ? TeaP2Motion.SprintSpeed : TeaP2Motion.RunSpeed;
                _playerStart = _time;
                _playerPauseAt = double.MaxValue;
                if (_options.PlayerPauseChance > 0 && _playerRandom.NextDouble() < _options.PlayerPauseChance)
                    _playerPauseAt = _playerRandom.NextDouble() * TeaP2Motion.Length(_playerPath) / _playerSpeed;
            }

            private Vector2 PlayerAt(double time)
            {
                var moving = time - _playerStart;
                if (moving <= 0)
                    return _playerPath[0];
                if (moving > _playerPauseAt)
                    moving = Math.Max(_playerPauseAt, moving - _options.PlayerPause);
                return TeaP2Motion.Along(_playerPath, (float)(moving * _playerSpeed));
            }

            /// <summary>
            /// 照 SimMovementController 送出的位置（排程時間 tc）：沿路線等速前進。指定途經點時，每走完一段就從那個途經點接著走下一段；
            /// 走到途經點的那一刻排程執行緒停住（規劃）時，WaypointStallLoss 為 true 時下一段從停住結束才開始走（2026-12-20 第二次審查修正前的控制器），
            /// false（預設）時照應該走到途經點的時間接著走（同修正後的控制器）。
            /// </summary>
            private Vector2 PathAt(Mover mover, double tc)
            {
                var path = mover.Path;
                if (path.Length < 2 || tc <= mover.Issue)
                    return path[0];
                if (mover.LegStart.Count == 0)
                    mover.LegStart.Add(mover.Issue);
                for (var i = 0; i < path.Length - 1; i++)
                {
                    var length = Vector2.Distance(path[i], path[i + 1]);
                    var end = mover.LegStart[i] + length / mover.Speed;
                    if (tc < end)
                        return length <= 0 ? path[i + 1] : Vector2.Lerp(path[i], path[i + 1], (float)((tc - mover.LegStart[i]) * mover.Speed / length));
                    if (i + 1 >= path.Length - 1)
                        break;
                    if (mover.LegStart.Count == i + 1)
                    {
                        // tc 已經過了 end：end 之前開始的停住都已經記下（規劃開始時才記），算出來的不會再變。
                        var next = end;
                        foreach (var (from, until) in _stalls)
                            if (end >= from && end < until)
                            {
                                WaypointStalls.Add(until - end);
                                if (_options.WaypointStallLoss)
                                    next = until;
                            }
                        mover.LegStart.Add(next);
                    }
                }
                return path[path.Length - 1];
            }

            /// <summary>客戶端看到的伺服器位置：晚 Delay 秒；規劃期間排程執行緒停住，停在停住前最後送出的位置。</summary>
            private Vector2 Sent(Mover mover, double time)
            {
                var tc = time - mover.Delay;
                for (var i = _stalls.Count - 1; i >= 0; i--)
                {
                    var (from, until) = _stalls[i];
                    if (from <= tc)
                    {
                        if (tc < until)
                            tc = from;
                        break;
                    }
                }
                return PathAt(mover, tc);
            }

            private void Kill(int slot)
            {
                Alive[slot] = false;
                var mover = _movers[slot];
                mover.Path = new[] { mover.Client };
                mover.LegStart.Clear();
                mover.Issue = _time;
                mover.Delay = 0;
                _pending.RemoveAll(command => command.Slot == slot);
                if (slot == _options.Undirected)
                {
                    _playerPath = new[] { mover.Client };
                    _playerPauseAt = double.MaxValue;
                    _playerPending.Clear();
                }
            }

            internal void AdvanceTo(double until)
            {
                while (_time + Step <= until + 1e-9)
                {
                    _time += Step;
                    foreach (var (slot, time) in _options.Deaths)
                        if (Alive[slot] && _time >= time - 1e-9)
                            Kill(slot);
                    // 規劃期間排程執行緒停住，排定在這段時間的指令（前幾段晚出發的人）等規劃完才送出（2026-12-20）。
                    var stalled = _stalls.Any(stall => _time >= stall.From - 1e-9 && _time < stall.Until - 1e-9);
                    foreach (var command in _pending.Where(c => !stalled && !c.Cancelled && c.Issue <= _time + 1e-9).OrderBy(c => c.Issue).ToList())
                    {
                        _pending.Remove(command);
                        Dispatch(command);
                    }
                    // 練習者本人自己走，不受規劃影響。
                    foreach (var command in _playerPending.Where(c => !c.Cancelled && c.Issue <= _time + 1e-9).OrderBy(c => c.Issue).ToList())
                    {
                        _playerPending.Remove(command);
                        IssuePlayer(command);
                    }
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var mover = _movers[slot];
                        if (slot == _options.Undirected)
                        {
                            mover.Client = PlayerAt(_time);
                            _playerHistory.Add(mover.Client);
                            continue;
                        }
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
                                mover.LegStart.Clear();
                                mover.Issue = _time + 0.02 - mover.Delay;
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
                    _options.TrackBosses?.Invoke(this);
                    if (MissileTargets == null && _time >= EarthMissileCast)
                        MissileTargets = new[] { Judged(D3), Judged(D4) };
                    if (MineTargets == null && _time >= MineCast)
                        MineTargets = new[] { Judged(D3), Judged(D4) };
                    Judge();
                    StepNisiIfDue();
                }
            }

            /// <summary>記一個機制失敗（每種只記一次）；slots 是被打到或沒有到位的人，kind 見 Issues。</summary>
            private void Fail(string text, string kind, params int[] slots)
            {
                if (Failures.Contains(text))
                    return;
                Failures.Add(text);
                Issues.Add(new Issue { Text = text, Slots = slots, Kind = kind, Stage = StageAt(_time) });
            }

            /// <summary>這一步是不是剛到 time（每個時間只判定一次）。</summary>
            private bool Due(double time)
            {
                if (_time < time - 1e-9 || _judged.Contains(time))
                    return false;
                _judged.Add(time);
                return true;
            }

            /// <summary>在範圍內的活著的人（判定位置）。</summary>
            private int[] Inside(Vector2 center, float radius) => Enumerable.Range(0, 8).Where(slot => Alive[slot] && Vector2.Distance(Judged(slot), center) <= radius).ToArray();

            /// <summary>機制判定（同 TeaP2 的各個 Resolve；只看位置，不看易傷與血量）。</summary>
            private void Judge()
            {
                if (Due(ChakramEffect))
                    for (var i = 0; i < 2; i++)
                    {
                        var origin = ChakramPosition(Plan.Chakrams, i);
                        var heading = ChakramHeading(Plan.Chakrams, i, Plan.ChakramJitter[i]);
                        for (var slot = 0; slot < 8; slot++)
                            if (Alive[slot] && InRectangle(origin, heading, ChakramLength, ChakramHalfWidth, Judged(slot)))
                                Fail($"雷射戰輪：slot {slot}", "move", slot);
                    }
                if (Due(HawkCast))
                    _hawks = Enumerable.Range(0, 8).Where(slot => Alive[slot]).Select(Judged).ToArray();
                if (Due(HawkEffect))
                    for (var slot = 0; slot < 8; slot++)
                        if (Alive[slot] && _hawks.Any(center => Vector2.Distance(center, Judged(slot)) <= HawkRadius))
                            Fail($"鷹式破壞砲：slot {slot}", "move", slot);
                for (var k = 0; k < 3; k++)
                    if (Due(CompressionBurst[k]))
                        JudgeBurst(k);
                if (Due(EarthMissileEffect))
                    foreach (var missile in MissileTargets)
                        foreach (var slot in Inside(missile, EarthMissileRadius))
                            Fail($"大地飛彈：slot {slot}", "move", slot);
                if (Due(EnumerationEffect))
                    JudgeEnumeration();
                for (var k = 0; k < 3; k++)
                    if (Rages[k] != null && _time >= CompressionBurst[k] + LiquidRageDelay + DrainArmDelay && _time <= RageGoneAt[k])
                        foreach (var slot in Inside(Rages[k].Value, DrainRadius))
                            Fail($"活水之怒{"①②③"[k]}的吸取：slot {slot}", "move", slot);
                if (MineTargets != null && _time >= MinesArmed && _time <= MinesDetonate)
                    foreach (var mine in MineTargets)
                        foreach (var slot in Inside(mine, MineTriggerRadius))
                            if (slot != ST)
                                Fail($"地雷：slot {slot}", "move", slot);
            }

            /// <summary>
            /// 水雷分攤（同 TeaP2.Burst、AfterStack）：分組的人都要在範圍內、雷恰好 2 人、上一輪的持有者（耐性大幅降低）不能吃同屬性。
            /// 繁中服分支（2026-12-20，第二次審查）：持有者照實際（同 TeaP2 的 _water、_thunder），下一個持有者是被打到的人裡離持有者最近的（同 AfterStack），
            /// 原本照預定的分組；持有者陣亡時記成 death（懲戒波／懲戒雷）。
            /// </summary>
            private void JudgeBurst(int k)
            {
                var name = $"水雷{"①②③"[k]}";
                var groups = Rounds[k];
                var waterHolder = WaterHolder;
                var thunderHolder = ThunderHolder;
                RoundWater[k] = waterHolder;
                RoundThunder[k] = thunderHolder;
                WaterHolder = ThunderHolder = -1;
                if (waterHolder >= 0 && Alive[waterHolder])
                {
                    var water = Inside(Judged(waterHolder), CompressionRadius);
                    var expected = groups.Water.Contains(waterHolder) ? groups.Water : new[] { waterHolder };
                    foreach (var slot in expected.Where(slot => Alive[slot] && !water.Contains(slot)))
                        Fail($"{name}：slot {slot} 不在衝擊波範圍內", "move", slot);
                    if (k > 0 && RoundWater[k - 1] >= 0 && water.Contains(RoundWater[k - 1]))
                        Fail($"{name}：slot {RoundWater[k - 1]} 有水屬性耐性大幅降低又吃到衝擊波", "move", RoundWater[k - 1]);
                    WaterHolder = Nearest(waterHolder, water, Judged);
                    Rages[k] = Judged(waterHolder);
                }
                else if (waterHolder >= 0)
                    Fail($"{name}：水持有者 slot {waterHolder} 陣亡（懲戒波）", "death", waterHolder);
                if (thunderHolder >= 0 && Alive[thunderHolder])
                {
                    var thunder = Inside(Judged(thunderHolder), CompressionRadius);
                    var expected = groups.Thunder.Contains(thunderHolder) ? groups.Thunder : new[] { thunderHolder };
                    foreach (var slot in expected.Where(slot => Alive[slot] && !thunder.Contains(slot)))
                        Fail($"{name}：slot {slot} 不在衝擊雷範圍內", "move", slot);
                    if (thunder.Length > ThunderPlayers)
                        Fail($"{name}：衝擊雷 {thunder.Length} 人", "move", thunder.Where(slot => !expected.Contains(slot)).DefaultIfEmpty(thunder.Last()).ToArray());
                    if (k > 0 && RoundThunder[k - 1] >= 0 && thunder.Contains(RoundThunder[k - 1]))
                        Fail($"{name}：slot {RoundThunder[k - 1]} 有雷屬性耐性大幅降低又吃到衝擊雷", "move", RoundThunder[k - 1]);
                    ThunderHolder = Nearest(thunderHolder, thunder, Judged);
                }
                else if (thunderHolder >= 0)
                    Fail($"{name}：雷持有者 slot {thunderHolder} 陣亡（懲戒雷）", "death", thunderHolder);
            }

            /// <summary>計數與寒冰飛彈（同 TeaP2.ResolveEnumerationAndIce）；計數的目標或組員陣亡造成的失敗記成 death。</summary>
            private void JudgeEnumeration()
            {
                EnumerationGroups(Plan.Enumeration[0], Plan.Enumeration[1], out var north, out var south);
                var rings = Plan.Enumeration.Select(marked => Alive[marked] ? Inside(Judged(marked), EnumerationRadius) : Array.Empty<int>()).ToArray();
                var both = rings[0].Intersect(rings[1]).ToArray();
                if (both.Length > 0)
                    Fail("計數：有人同時在兩個圈裡", "move", both);
                for (var i = 0; i < 2; i++)
                {
                    var marked = Plan.Enumeration[i];
                    var group = NorthGroup(north).Contains(marked) ? NorthGroup(north) : SouthGroup(south);
                    if (rings[i].Length != EnumerationPlayers || group.Any(slot => Alive[slot] && !rings[i].Contains(slot)))
                        Fail($"計數：slot {marked} 的圈是 {string.Join(",", rings[i])}", group.Any(slot => !Alive[slot]) ? "death" : "move",
                            group.Where(slot => Alive[slot] && !rings[i].Contains(slot)).Concat(rings[i].Where(slot => !group.Contains(slot))).DefaultIfEmpty(marked).ToArray());
                }
                if (!Alive[Plan.IceTank])
                {
                    Fail($"寒冰飛彈：slot {Plan.IceTank} 陣亡", "death", Plan.IceTank);
                    return;
                }
                var ice = Judged(Plan.IceTank);
                foreach (var slot in Inside(ice, IceMissileRadius).Where(slot => slot != Plan.IceTank))
                    Fail($"寒冰飛彈：slot {slot}", "move", slot);
                if (Rages[0] != null && Vector2.Distance(ice, Rages[0].Value) > FreezeRadius)
                    Fail("寒冰飛彈：沒有凍住活水之怒①", "move", Plan.IceTank);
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
                    NisiBefore.Add(before);
                    StepNisi(Nisi, NisiUntil, time, Client, IsAlive, clashes, copies);
                    for (var slot = 0; slot < 8; slot++)
                        if (before[slot] >= 0 && Nisi[slot] < 0)
                            NisiLog.Add(FormattableString.Invariant($"{time:0.0} slot {slot} 的 {before[slot]} 到期"));
                    foreach (var (slot, from) in copies)
                        NisiLog.Add(FormattableString.Invariant($"{time:0.0} slot {slot} 從 slot {from} 拿到 {Nisi[slot]}（{Stages.Last(s => s.Start <= time + 1e-6).Name}）"));
                    foreach (var (a, b) in clashes)
                    {
                        var text = $"{Stages.Last(s => s.Start <= time + 1e-6).Name}：slot {a} 與 slot {b}（不同字母）";
                        if (!Clashes.Contains(text))
                        {
                            Clashes.Add(text);
                            Issues.Add(new Issue { Text = text, Slots = new[] { a, b }, Kind = "clash", NisiStep = _nisiStep, Stage = StageAt(time) });
                        }
                    }
                    if (time <= VerdictEffect + 1e-6)
                        Array.Copy(Nisi, AtVerdict, 8);
                    Trace.Add((time, Enumerable.Range(0, 8).Select(Judged).ToArray()));
                    _nisiStep++;
                }
            }
        }

        /// <summary>
        /// 照時間軸跑完整個 P2，位置照實際執行方式推進。規劃的流程同 TeaP2：
        /// PlanStageAhead（TeaP2Data.PlanTime 提前規劃；前幾段還有排定的出發時等出發送出，DeferPlanTime）、RunStage（開始時間：沒有規劃過就規劃，提前規劃的用 EarlyPlanStale 檢查、有變化就 Replan）、
        /// PlanAndIssue（SyncPositions 對齊預測與位置、BuildStage、Postpone、下指令）。同時間的節點照 TeaP2 加入時間軸的順序（SimScheduler 同時間依序號），
        /// 規劃花的時間讓之後的節點晚執行（排程執行緒停住）。
        /// </summary>
        internal static Exec Run(TeaP2Plan plan, ExecOptions options)
        {
            var start = Enumerable.Range(0, 8).Select(slot => RingSpot(slot, OpeningRadius)).ToArray();
            var context = new TeaP2Context(plan);
            var exec = new Exec(plan, options, start, context.Rounds);
            // 活水之怒出現前先用預定的位置（持有者的水分攤站位），出現後改成實際位置（同 TeaP2.Context 的 _ragePosition）。
            var rages = Enumerable.Range(0, 3).Select(k => WaterSpots[k][0]).ToArray();
            var motion = context.Motion = new TeaP2Motion(start, 0);
            var planned = new bool[Stages.Length];
            var built = new TeaP2Stage[Stages.Length];
            var early = new TeaP2EarlyPlan[Stages.Length];
            var busy = 0.0;
            // 時間軸的節點（時間、同時間的順序、段落、是否為開始時間的節點）；改時間的提前規劃（DeferPlanTime）排在同時間的節點之後（同 SimScheduler 的序號）。
            var events = new List<(double Time, int Order, int Id, bool AtStart)>();
            var laterOrder = 2 * Stages.Length;
            bool Directed(int slot) => slot != options.Undirected;
            bool Active(int slot) => true;

            void PlanAndIssue(int id, double now)
            {
                now = Math.Max(now, busy);
                exec.AdvanceTo(now);
                planned[id] = true;
                if (id == StageWater1)
                    exec.PrepareRound(0);
                else if (id == StageWater2Dps)
                    exec.PrepareRound(1);
                else if (id == StageWater3Dps)
                    exec.PrepareRound(2);
                var stageStart = Stages[id].Start;
                var actual = Enumerable.Range(0, 8).Select(exec.Client).ToArray();
                var alive = exec.Alive.ToArray();
                Vector2[] positions;
                if (options.Before)
                {
                    for (var slot = 0; slot < 8; slot++)
                        if (motion.EndOf(slot) <= now)
                            motion.Anchor(slot, actual[slot], now);
                    positions = actual;
                }
                else
                    positions = SyncPositions(motion, actual, Active, slot => alive[slot], Directed, now, stageStart);
                context.Position = slot => positions[slot];
                context.Alive = slot => slot >= 0 && slot < 8 && alive[slot];
                context.Directed = slot => slot >= 0 && slot < 8 && Directed(slot);
                context.JudgementLag = slot => slot == options.Undirected ? options.PlayerJudgementLag : 0;
                context.Rounds = exec.Rounds;
                context.Nisi = (int[])exec.Nisi.Clone();
                context.NisiUntil = (double[])exec.NisiUntil.Clone();
                for (var k = 0; k < 3; k++)
                    if (exec.Rages[k] != null && now >= CompressionBurst[k] + LiquidRageDelay)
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
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, stageStart);
                options.Observe?.Invoke(id, context, exec);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var stage = BuildStage(id, context);
                exec.BuildSeconds[id] = watch.Elapsed.TotalSeconds;
                exec.Built[id] = built[id] = stage;
                var planEnd = now + options.PlanDelay(id, exec.Random);
                exec.Stall(now, planEnd);
                // 同 TeaP2.PlanAndIssue：在開始時間前規劃完的提前規劃記下狀況，開始時間檢查。
                early[id] = !options.Before && planEnd < stageStart - 1e-6 ? EarlyPlan(stage, positions, Active, slot => alive[slot], Directed) : null;
                if (early[id] != null && !exec.EarlyPlannedAt.ContainsKey(id))
                    exec.EarlyPlannedAt[id] = now;
                if (!options.Before)
                    Postpone(stage, context, planEnd - stage.Start);
                options.AfterPlan?.Invoke(stage, context);
                foreach (var slot in stage.Unresolved.Concat(stage.Late))
                    exec.AddUnresolved(stage, slot);
                busy = planEnd;
                foreach (var pair in stage.Targets)
                {
                    var slot = pair.Key;
                    if (slot == options.Undirected)
                    {
                        // 練習者本人照規劃器預測他走的路線（stage.Waypoints＋目標，含 ChooseUndirected 的繞路）。
                        stage.Waypoints.TryGetValue(slot, out var route);
                        exec.PlayerPlan(id, stage.ReplaceFrom(slot), (route ?? new List<Vector2>()).Concat(new[] { pair.Value }).ToList(), stage.Arrive,
                            stage.Sprint.Contains(slot));
                        continue;
                    }
                    stage.Waypoints.TryGetValue(slot, out var waypoints);
                    var depart = stage.DepartOf(slot);
                    var issue = depart <= planEnd + 1e-6 ? planEnd : depart;
                    var latest = options.Before ? stage.Arrive : CommandArrive(stage, slot, issue, Hold);
                    exec.Enqueue(slot, id, stage.ReplaceFrom(slot), depart, issue, waypoints, pair.Value, latest);
                }
            }

            void PlanEarlierStages(int id, double now)
            {
                for (var earlier = 0; earlier < id; earlier++)
                {
                    var at = Math.Max(now, busy);
                    if (!planned[earlier] && Stages[earlier].Start > at - 1e-6 && (!PlansOnPassResult(earlier) || Stages[earlier].Start <= at + 1e-6))
                        PlanAndIssue(earlier, at);
                }
            }

            void PlanStageAhead(int id, double now)
            {
                if (planned[id])
                    return;
                // 同 TeaP2.PlanStageAhead：前幾段還有排在開始時間前、還沒送出的出發時，等最後一個出發送出再規劃。
                var at = Math.Max(now, busy);
                exec.AdvanceTo(at);
                var deferTo = DeferPlanTime(at, Stages[id].Start, exec.PendingIssues);
                if (deferTo.HasValue)
                {
                    exec.Deferred.Add((id, deferTo.Value));
                    if (deferTo.Value < Stages[id].Start - 1e-6)
                        events.Add((deferTo.Value, laterOrder++, id, false));
                    return;
                }
                PlanEarlierStages(id, now);
                PlanAndIssue(id, now);
            }

            void RunStage(int id, double now)
            {
                now = Math.Max(now, busy);
                if (planned[id])
                {
                    var plan0 = early[id];
                    early[id] = null;
                    if (plan0 == null)
                        return;
                    exec.AdvanceTo(now);
                    for (var slot = 0; slot < 8; slot++)
                        if (plan0.Expected[slot] is Vector2 expected && exec.IsAlive(slot))
                            exec.PredictionErrors.Add((id, Vector2.Distance(exec.Client(slot), expected)));
                    if (!EarlyPlanStale(plan0, Active, exec.IsAlive, exec.Client, out var changed, out var distance))
                        return;
                    // 同 TeaP2.Replan。
                    var stages = Enumerable.Range(id, Stages.Length - id).Where(j => planned[j]).ToList();
                    if (stages.Any(j => j > id && early[j] == null))
                        return;
                    for (var i = stages.Count - 1; i >= 0; i--)
                    {
                        var j = stages[i];
                        DiscardPlan(built[j], motion);
                        exec.CancelStage(j);
                        planned[j] = false;
                        early[j] = null;
                    }
                    exec.Replans.Add(distance < 0
                        ? $"{Stages[id].Name}：slot {changed} 陣亡"
                        : FormattableString.Invariant($"{Stages[id].Name}：slot {changed} 離預測 {distance:0.00} 米"));
                    foreach (var j in stages)
                        PlanAndIssue(j, now);
                    return;
                }
                PlanEarlierStages(id, now);
                PlanAndIssue(id, now);
            }

            for (var id = 0; id < Stages.Length; id++)
            {
                var at = options.Before ? Stages[id].Start : PlanTime(id);
                if (at < Stages[id].Start - 1e-6)
                    events.Add((at, 2 * id, id, false));
                events.Add((Stages[id].Start, 2 * id + 1, id, true));
            }
            while (events.Count > 0)
            {
                var e = events.OrderBy(x => x.Time).ThenBy(x => x.Order).First();
                events.Remove(e);
                if (e.AtStart)
                    RunStage(e.Id, e.Time);
                else
                    PlanStageAhead(e.Id, e.Time);
            }
            exec.AdvanceTo(VerdictEffect + 0.05);
            return exec;
        }

        /// <summary>
        /// 陣亡測試的陣亡（繁中服分支，2026-12-20 第二次審查）：隨機挑一段提前規劃的段落，在規劃後、開始時間前（PlanTime 到開始時間之間的 10%～90%）隨機一人陣亡。
        /// D3、D4 在地雷讀條（MineCast）前不陣亡：大地飛彈與地雷的目標在遊戲裡是離殘暴正義號最遠的兩人（〔記錄檔〕一律是 D3、D4），執行模型固定用 D3、D4。
        /// </summary>
        internal static (int Slot, double Time) RandomDeath(Random random)
        {
            var stages = Enumerable.Range(0, Stages.Length).Where(stage => PlanTime(stage) < Stages[stage].Start - 0.05).ToList();
            var id = stages[random.Next(stages.Count)];
            var time = PlanTime(id) + (0.1 + 0.8 * random.NextDouble()) * (Stages[id].Start - PlanTime(id));
            var slots = Enumerable.Range(0, 8).Where(slot => time >= MineCast || slot != D3 && slot != D4).ToList();
            return (slots[random.Next(slots.Count)], time);
        }

        /// <summary>
        /// 陣亡測試要算的問題（繁中服分支，2026-12-20 第二次審查）：走位造成的失敗（Kind 為 move）、找不到路線、不同字母相撞。
        /// 陣亡改變了傳遞的結果時不算（真實副本也一樣會出事）：相撞的兩人只要有一人的字母和沒有陣亡的同一輪（baseline，同樣的組合與誤差）不同，
        /// 或發生的那一段開始時任何人的字母和 baseline 不同（例如拿著字母的人陣亡、傳遞①的 D1 陣亡沒拿到 ST 的字母，之後的配對和站位跟著改變）。
        /// 只有陣亡才會發生的失敗（Kind 為 death）與終審閉庭的字母也不算。只牽涉練習者本人（undirected）的問題不算。
        /// </summary>
        internal static List<string> DeathProblems(Exec baseline, Exec run, int undirected)
        {
            var result = new List<string>();
            foreach (var issue in run.AllIssues)
            {
                if (issue.Kind == "death" || issue.Slots.All(slot => slot == undirected))
                    continue;
                if (issue.Kind == "clash")
                {
                    var step = issue.NisiStep;
                    if (step >= baseline.NisiBefore.Count || issue.Slots.Any(slot => run.NisiBefore[step][slot] != baseline.NisiBefore[step][slot]))
                        continue;
                }
                if (issue.Stage >= 0)
                {
                    var step = NisiStepAt(Stages[issue.Stage].Start);
                    if (step >= baseline.NisiBefore.Count || step >= run.NisiBefore.Count ||
                        Enumerable.Range(0, 8).Any(slot => run.NisiBefore[step][slot] != baseline.NisiBefore[step][slot]))
                        continue;
                }
                result.Add(issue.Text);
            }
            return result;
        }

        /// <summary>非判決的問題：不同字母相撞、找不到路線、終審閉庭時字母和判決不同（陣亡的人不算）。機制失敗另外看 Exec.Failures。</summary>
        internal static List<string> Problems(Exec exec)
        {
            var problems = new List<string>(exec.Clashes);
            problems.AddRange(exec.Unresolved);
            for (var slot = 0; slot < 8; slot++)
                if (exec.Alive[slot] && exec.AtVerdict[slot] != exec.Plan.Judgment[slot])
                    problems.Add($"終審閉庭：slot {slot} 非判決和判決不同");
            return problems;
        }

        /// <summary>
        /// 牽涉模擬隊員的問題（繁中服分支，2026-12-20 第二次審查）：相撞、找不到路線、機制失敗裡有任何一個不是練習者本人（ExecOptions.Undirected）的，
        /// 以及模擬隊員終審閉庭時字母不對。只牽涉練習者本人的（他照預測的路線走，不會閃開危險範圍）另外由 PlayerOnly 列出。
        /// </summary>
        internal static List<string> NpcProblems(Exec exec, int undirected)
        {
            var problems = exec.AllIssues.Where(issue => issue.Slots.Any(slot => slot != undirected)).Select(issue => issue.Text).ToList();
            for (var slot = 0; slot < 8; slot++)
                if (slot != undirected && exec.Alive[slot] && exec.AtVerdict[slot] != exec.Plan.Judgment[slot])
                    problems.Add($"終審閉庭：slot {slot} 非判決和判決不同");
            return problems;
        }

        /// <summary>只牽涉練習者本人的問題（見 NpcProblems）。</summary>
        internal static List<string> PlayerOnly(Exec exec, int undirected)
        {
            var problems = exec.AllIssues.Where(issue => issue.Slots.All(slot => slot == undirected)).Select(issue => issue.Text).ToList();
            if (undirected >= 0 && exec.Alive[undirected] && exec.AtVerdict[undirected] != exec.Plan.Judgment[undirected])
                problems.Add($"終審閉庭：slot {undirected} 非判決和判決不同");
            return problems;
        }
    }
}
