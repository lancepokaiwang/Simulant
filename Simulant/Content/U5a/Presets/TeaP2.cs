using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U5a.Data.TeaP2Data;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P2 完整（殘暴正義號＋巡航驅逐者）（繁中服分支新增，2026-12-16）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔：第 6 次開怪是完整的 P2，第 2、3、4、7 次用來對照失誤與隨機要素。
    /// 時間軸的零點是殘暴正義號的正義飛踢（TeaSchedule.P2），到 P3 的零點（時間停止開始讀條，零點後 181.85 秒）結束。
    /// 時間、範圍、站位規則都在 Data/TeaP2Data.cs（有單元測試）；這裡只負責把它們排進時間軸、演出與判定。
    /// </summary>
    [PhaseSelectionOrder(2.0)]
    internal sealed partial class TeaP2 : TeaPreset
    {
        /// <summary>輔助施法者的數量（見下方的分工）。全程串接時用最上層的數量。</summary>
        internal new const int HelperCount = 20;

        public TeaP2() : base(HelperCount)
        {
        }

        public override PhaseData Phase => Scene.P2;
        public override string Name => "P2 完整（殘暴正義號、巡航驅逐者）";
        // 繁中服分支（2026-12-20，最終審查修正）：說明補上出招前的血量與練習者造成的缺口，日期跟著改。
        public override DateTime LastUpdated => new DateTime(2026, 12, 20);

        public override string Description => "繁中版新增，依使用者的 ACT 記錄檔重現（第 6 次開怪為主，第 2、3、4、7 次對照）。尚未在遊戲內測試。\n\n" +
            "從殘暴正義號的正義飛踢開始，到至尊亞歷山大登場、P3 時間停止開始讀條為止（參考場約 3 分 2 秒，雙王晚倒時轉場順延）：" +
            "正義飛踢、龍捲風（慢場追加第四次）、非最終審判（非判決 4 次傳遞）、系統連接（水、雷壓縮 3 輪與活水之怒 ×3）、雷射戰輪、鷹式破壞砲、光子砲 ×2、迴旋碎踢、" +
            "飛彈齊發（大地飛彈、隱形地雷、計數、寒冰飛彈與冰牢）、終審開庭、限制器減檔與電漿護盾、大火炎放射、螺旋槳強風、終審閉庭、" +
            "雙重火箭拳擊、超級跳躍、末世宣言、擊破、死刑判決與黑暗命運。\n" +
            "非判決與判決的字母、水雷的起始持有者、蒸氣戰輪的方向、寒冰與計數的點名每輪隨機；模擬隊員照記錄檔那一隊的打法走位，自動互傳非判決。\n\n" +
            "和實戰不同：沒勾「首領傷害」時隊員血量不計算（光子砲把血量變成 1，2.5 秒後自動補滿，代替補師）；" +
            "勾選時首領每一招照紀錄扣血，光子砲之後不自動補滿，由假隊友照紀錄補回來（也會補你那一格；紀錄裡你那個位置自己放的治療不代放，練補師時你那一份要自己補；" +
            "示範模式由替身照紀錄放）；每一招打到人之前，被打到的人血量比紀錄那一場同一招結算前少時，假補師補到那個比例（紀錄的治療常因點名不同補到別人身上），" +
            "你那個位置在紀錄裡的減傷、護盾、治療你沒做到造成的缺口不補；首領照記錄檔在光子砲前後停手：光子砲①之前巡航驅逐者約 24.3 秒、殘暴正義號約 30.3 秒起，光子砲②從讀條起，" +
            "到首領恢復普攻（約 43.4、151.4 秒）之間不普攻；" +
            "電漿護盾在記錄檔的時間自動打破；" +
            "看不見的地雷在本機畫出地面標記；沒勾「依輸出扣血」時兩隻首領在記錄檔的時間倒下；記錄檔裡首領在最後又出現一次，這裡不顯示（P3 會接手）。\n" +
            "推論的數值：非判決的複製距離 2 米（NPC 僅依指定配對傳遞，擦撞不致死）、水分攤至少 3 人、雷分攤恰好 2 人、踩地雷的距離 3 米、活水之怒吸取 8 米、寒冰凍住活水之怒 10 米、" +
            "迴旋碎踢、大火炎放射、末世宣言的扇形 90 度、末世宣言射程 25.5 米、壓縮持有者陣亡時壓縮提前引爆並中斷傳遞、螺旋槳強風沒躲在冰牢後面陣亡、終審閉庭失敗時全滅。";

        // ── 選項 ──

        private static readonly (string Name, double At)[] SectionList =
        {
            ("從頭開始", 0.0),
            ("第一次審判／水雷（非最終審判）", NisiCast),
            ("計數（飛彈齊發、地雷、寒冰）", MissileCommandCast),
            ("最終審判模式（終審開庭、水雷②、大火炎放射）", FinalModeLine),
            ("第二次審判（水雷③、螺旋槳強風、終審閉庭）", CompressionBurst[2]),
            ("鐵拳（光子砲②、雙重火箭拳擊）", PhotonCast[1]),
            ("死刑判決（超級跳躍、末世宣言、擊破）", SuperJumpCast),
        };

        protected override IReadOnlyList<(string Name, double At)> Sections => SectionList;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            SectionOption(SectionList.Select(section => section.Name).ToArray()),
            DamageOption(),
            TargetSwapOption(),
            // 繁中服分支（2026-12-19）：首領傷害（實驗性，見 TeaPreset.Incoming.cs）。全程串接時由最上層的選項決定。
            IncomingOption(),
            IncomingLineupOption(),
        }.Concat(CountdownOptions()).ToList();

        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override int CountdownSeconds => Countdown;

        internal override double EmbedDuration => TeaSchedule.P3 - TeaSchedule.P2 + _finale.Shift;
        internal Action<double> PrepareNextPhase { get; set; }

        // ── 首領傷害（繁中服分支，2026-12-19，見 TeaPreset.Incoming.cs）──
        // 勾選時假隊友的職業與血量上限固定成選到的那一組；沒勾選時回傳 null，行為不變（同 P1 完整）。全程串接時用最上層的設定。
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingPartyRoles();
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingPartyMaxHp();

        /// <summary>首領傷害的主要首領：殘暴正義號（計畫裡首領方的減傷 −1 放在它身上）。</summary>
        protected override SimActor IncomingBoss => Brute;

        /// <summary>首領傷害的第二個首領：巡航驅逐者（有自己的計畫對象 −2，見 TeaIncomingChoice.SecondBossSharesPlan）。</summary>
        protected override SimActor IncomingSecondBoss => Cruise;

        // ── 實體與輔助施法者 ──

        internal const string BruteJusticeKey = "BruteJustice", CruiseChaserKey = "CruiseChaser", AlexanderPrimeKey = "AlexanderPrime";
        private static readonly string[] ChakramKeys = { "SteamChakram1", "SteamChakram2" };
        private static readonly string[] RageKeys = { "P2LiquidRage1", "P2LiquidRage2", "P2LiquidRage3" };
        private const string PrisonKey = "IcePrison", ShieldKey = "PlasmaShield";

        // 輔助施法者的分工：0～7 鷹式破壞砲與光子砲、8～9 大地飛彈、10～11 地雷、12～13 計數、14 寒冰飛彈、
        // 15 衝擊波、16 衝擊雷、17 末世宣言、18 懲戒波／懲戒雷。19 保留。
        private const int HelperHawk = 0, HelperEarthMissile = 8, HelperMine = 10, HelperEnumeration = 12, HelperIce = 14,
            HelperWater = 15, HelperThunder = 16, HelperApocalypse = 17, HelperPenalty = 18;

        /// <summary>頭標〔記錄檔〕27 行（沒有偏移）：水 0044、雷 0045、寒冰 0043、計數 0041。</summary>
        private const uint WaterIcon = 0x44, ThunderIcon = 0x45, IceIcon = 0x43, EnumerationIcon = 0x41;
        /// <summary>活水之怒的吸取連線〔記錄檔〕第 7 次 35 行 0003。</summary>
        private const uint DrainTether = 0x3;
        /// <summary>出現、消失的動作〔記錄檔〕ActorControl 0197 的 1E43、1E39。</summary>
        private const uint AppearTimeline = 0x1E43, VanishTimeline = 0x1E39;
        /// <summary>終審閉庭失敗版的臺詞〔推論〕：記錄檔第 4 次是「以命贖罪吧！」，列號取成功版 24003 的下一列。</summary>
        private const uint LineVerdictFailed = 24004;
        /// <summary>光子砲之後多久自動補滿〔自訂〕：模擬隊員不會補血，代替補師。</summary>
        private const double PhotonHealDelay = 2.5;
        /// <summary>終審閉庭失敗時多久全員陣亡〔記錄檔〕第 4 次生效後 1.36 秒出現「被判處死刑」。</summary>
        private const double VerdictExecutionDelay = 1.36;
        /// <summary>活水之怒吸取：連線後多久打下去〔推論〕第 7 次連線與吸取相隔約 1 秒。</summary>
        private const double DrainHitDelay = 1.0;
        /// <summary>
        /// 走位規劃花了這麼久以上就寫進一般日誌〔自訂〕（繁中服分支，2026-12-20，審查）：規劃期間排程停住、整段延後出發，
        /// 執行模型量到單一段落慢 0.15 秒起，延後才開始影響機制（例如活水之怒①的吸取）。
        /// </summary>
        private const double SlowPlanning = 0.15;

        private static readonly StatusId[] NisiStatus = { StatusId.最終判決α, StatusId.最終判決β, StatusId.最終判決γ, StatusId.最終判決δ };
        /// <summary>首領傷害的非判決持續傷害：身上有任一個非判決就繼續跳（繁中服分支，2026-12-19，見 TeaPreset.StartIncomingDot）。</summary>
        private static readonly ushort[] NisiHolds = NisiStatus.Select(status => (ushort)status).ToArray();
        private static readonly StatusId[] JudgmentStatus = { StatusId.終審判決α, StatusId.終審判決β, StatusId.終審判決γ, StatusId.終審判決δ };

        private SimActor Brute => Actor(BruteJusticeKey);
        private SimActor Cruise => Actor(CruiseChaserKey);
        private SimActor Prime => Actor(AlexanderPrimeKey);

        protected override void PrepareActors(Action ready)
            => AcquireAll(ready,
                Boss(BruteJusticeKey, Scene.BruteJusticeBase, Scene.BruteJusticeName, Scene.BruteJusticeHp),
                Boss(CruiseChaserKey, Scene.CruiseChaserBase, Scene.CruiseChaserName, Scene.CruiseChaserHp),
                Boss(AlexanderPrimeKey, Scene.AlexanderPrimeBase, Scene.AlexanderPrimeName, Scene.AlexanderPrimeHp),
                Mechanic(ChakramKeys[0], Scene.SteamChakramBase, Scene.SteamChakramName),
                Mechanic(ChakramKeys[1], Scene.SteamChakramBase, Scene.SteamChakramName),
                Mechanic(RageKeys[0], Scene.LiquidRageBase, Scene.LiquidRageName),
                Mechanic(RageKeys[1], Scene.LiquidRageBase, Scene.LiquidRageName),
                Mechanic(RageKeys[2], Scene.LiquidRageBase, Scene.LiquidRageName),
                Mechanic(PrisonKey, Scene.IcePrisonBase, Scene.IcePrisonName),
                // 繁中服分支（2026-12-19，問題 17）：原本生成時就列入敵人列表（enemyList: true），出場前停在場外的期間（全程是 P1 開場起）
                // 也一直列著。改成出場時由 ShowBoss(…, targetable: true) 列入、消失時由 HideBoss 移出（被打破後血量歸零也不列）。
                Mechanic(ShieldKey, Scene.PlasmaShieldBase, Scene.PlasmaShieldName, Scene.PlasmaShieldHp));

        // ── 每輪的狀態 ──

        private TeaP2Plan _plan;
        /// <summary>每個人身上的非判決字母（-1 為沒有）與到期時間（本預設的秒數）。</summary>
        private readonly int[] _nisi = new int[8];
        private readonly double[] _nisiUntil = new double[8];
        /// <summary>終審判決的字母（-1 為沒有）。</summary>
        private readonly int[] _judgment = new int[8];
        private int _water = -1, _thunder = -1;
        /// <summary>第 1～3 次引爆時的水壓縮持有者（下一次雷分攤要用）。</summary>
        private readonly int[] _roundWater = new int[3];
        private TeaP2WaterThunder[] _rounds;
        private readonly bool[] _rageActive = new bool[3];
        private readonly Vector2[] _ragePosition = new Vector2[3];
        private readonly double[] _rageArmedAt = new double[3];
        private bool _freezeOk, _frozen, _flameClearsRage;
        private Vector2 _prison;
        private Vector2[] _missilePositions = Array.Empty<Vector2>();
        private int[] _missileTargets = Array.Empty<int>();
        private Vector2[] _mines = Array.Empty<Vector2>();
        private bool[] _mineStepped = Array.Empty<bool>();
        private object[] _mineMarkers = Array.Empty<object>();
        private Vector2[] _hawkTargets = Array.Empty<Vector2>();
        private float _spinKickHeading;
        private Vector2? _kickOrigin;
        private bool _guideRows;
        private Vector2 _lastPlayerPosition;
        private double _lastPlayerAt;
        private int _rocketTarget = -1;
        private Vector2 _jumpLanding;
        private Vector2 _apocalypseOrigin;
        private float _apocalypseHeading;
        private TeaBossHealth _bruteHealth, _cruiseHealth;
        private Finale _finale = new Finale();
        private bool _bruteDown => _finale.BruteDown;
        private bool _cruiseDown => _finale.CruiseDown;
        private bool _phaseOver, _ownsPursuit, _lastTornadoStarted;
        private readonly Vector2?[] _plannedBoss = new Vector2?[Stages.Length];
        private Vector2[] _plannedPositions;
        private double _plannedFor = -1;
        /// <summary>模擬隊員的移動預測（走位規劃用，2026-12-16 新增）。</summary>
        private TeaP2Motion _motion;
        /// <summary>已經規劃（並排好指令）的段落（繁中服分支，2026-12-20：提前規劃用，見 PlanStageAhead）。</summary>
        private readonly bool[] _stagePlanned = new bool[Stages.Length];
        /// <summary>各段規劃的結果（繁中服分支，2026-12-20 第二次審查：開始時間重新規劃前作廢用，見 Replan）。</summary>
        private readonly TeaP2Stage[] _plannedStages = new TeaP2Stage[Stages.Length];
        /// <summary>提前規劃、在開始時間前規劃完的段落記下的狀況（開始時間用 TeaP2Data.EarlyPlanStale 檢查；其他段落為 null）。</summary>
        private readonly TeaP2EarlyPlan[] _earlyPlans = new TeaP2EarlyPlan[Stages.Length];
        /// <summary>各人排定、還沒出發的走位；之後的走位在它之前或同時出發時取消（同 TeaP2Motion.Add 取代之後的移動）。</summary>
        private readonly List<PendingMove>[] _pendingMoves = Enumerable.Range(0, 8).Select(_ => new List<PendingMove>()).ToArray();

        private sealed class PendingMove
        {
            internal double Depart;
            internal bool Cancelled;
            /// <summary>哪一段的走位（繁中服分支，2026-12-20 第二次審查：重新規劃時取消這一段排定的指令）。</summary>
            internal int Stage;
        }

        protected override void PrepareExercise()
        {
            _plan = CreatePlan(Random);
            for (var slot = 0; slot < 8; slot++)
            {
                _nisi[slot] = -1;
                _nisiUntil[slot] = 0;
                _judgment[slot] = -1;
            }
            _water = _thunder = -1;
            for (var round = 0; round < 3; round++)
            {
                _roundWater[round] = -1;
                _rageActive[round] = false;
                _ragePosition[round] = WaterSpots[round][0];
                _rageArmedAt[round] = double.MaxValue;
            }
            _rounds = PlannedWaterThunder(_plan);
            _freezeOk = _frozen = _flameClearsRage = false;
            _prison = WaterSpots[0][0];
            _mines = new[] { MineD3, MineD4 };
            _mineStepped = new bool[_mines.Length];
            _mineMarkers = Array.Empty<object>();
            _missileTargets = Array.Empty<int>();
            _missilePositions = Array.Empty<Vector2>();
            _hawkTargets = Array.Empty<Vector2>();
            _rocketTarget = -1;
            _jumpLanding = SuperJumpBait;
            _kickOrigin = null;
            _guideRows = false;
            _lastPlayerAt = double.NegativeInfinity;
            _finale = new Finale();
            _lastTornadoStarted = _phaseOver = _ownsPursuit = false;
            Array.Clear(_plannedBoss, 0, _plannedBoss.Length);
            _bruteHealth = _cruiseHealth = null;
            _swap = null;
            // 繁中服分支（2026-12-25）：假隊友轉火。舊的重播檔沒有這個值，當時不會轉火，所以重播時的後備值是關閉。
            _swapEnabled = ReplayableSetting("P2.NpcTargetSwap",
                Simulant.SimReplay.ReplayPlayback.Current == null && TargetSwapActive) && DamageModeActive;
            _plannedPositions = null;
            _plannedFor = -1;
            _motion = null;
            foreach (var pending in _pendingMoves)
                pending.Clear();
            Array.Clear(_stagePlanned, 0, _stagePlanned.Length);
            Array.Clear(_plannedStages, 0, _plannedStages.Length);
            Array.Clear(_earlyPlans, 0, _earlyPlans.Length);
            _host.LogSim(DescribePlan());
        }

        private string DescribePlan()
        {
            var holders = Enumerable.Range(0, 8).Where(slot => _plan.InitialNisi[slot] >= 0)
                .Select(slot => Roles[slot] + LetterNames[_plan.InitialNisi[slot]]);
            var judgments = Enumerable.Range(0, 4)
                .Select(letter => LetterNames[letter] + "＝" + string.Join("＋", Enumerable.Range(0, 8).Where(slot => _plan.Judgment[slot] == letter).Select(slot => Roles[slot])));
            // 繁中服分支（2026-12-19，使用者問非判決是不是隨機）：在非判決後面標出這一輪給的是坦補組還是 DPS 組，日誌比較好讀。
            // 只改日誌文字，抽籤（CreatePlan）的次數與順序不變，不影響種子與重播。
            var nisiGroup = _plan.NisiOnSupports ? "坦補組" : "DPS 組";
            return $"P2 本輪：蒸氣戰輪 {_plan.Chakrams}；非判決（{nisiGroup}）{string.Join("、", holders)}；終審判決 {string.Join("、", judgments)}；" +
                $"水 {Roles[_plan.WaterStart]}、雷 {Roles[_plan.ThunderStart]}；寒冰 {Roles[_plan.IceTank]}；" +
                $"計數 {Roles[_plan.Enumeration[0]]}、{Roles[_plan.Enumeration[1]]}。";
        }

        // ── 從哪裡開始 ──

        private static double SectionResume(int section)
            => section <= 0 || section >= SectionList.Length ? 0 : Math.Max(0, SectionList[section].At - SectionLeadSeconds);

        /// <summary>同 TeaPreset.SectionLeadIn 的預設值（段落前 3 秒開始）。</summary>
        private const double SectionLeadSeconds = 3;

        /// <summary>這一輪從本預設的哪一秒開始（同 TeaPreset 的段落開始時間：段落時間減 SectionLeadIn 3 秒）。</summary>
        private double ResumeAt => Embedded ? 0 : SectionResume(StartSection);

        protected override SimPosition InitialPartyPosition(int slot, int section)
            => Spot(PlannedPositions(SectionResume(section))[slot], section <= 0 ? 0.5f : 0.2f);

        /// <summary>照預定的打法推算 resume 秒時每個人的位置（做法同單元測試的走位模擬）。</summary>
        private Vector2[] PlannedPositions(double resume)
        {
            if (_plannedPositions != null && Math.Abs(_plannedFor - resume) < 1e-6)
                return _plannedPositions;
            var context = new TeaP2Context(_plan);
            context.LiquidRage1 = context.Prison = context.Rounds[0].Spots[context.Rounds[0].Water[0]];
            context.LiquidRage2 = context.Rounds[1].Spots[context.Rounds[1].Water[0]];
            var positions = Enumerable.Range(0, 8).Select(slot => RingSpot(slot, OpeningRadius)).ToArray();
            context.Position = slot => positions[slot];
            for (var id = 0; id < Stages.Length && Stages[id].Start < resume - 1e-6; id++)
            {
                if (id == StagePass3 || id == StageWater3Dps)
                    context.Holding = HoldingAfterPass2(_plan, context.NorthOther, context.SouthOther)
                        .Select((letter, slot) => InStartingGroup(_plan, slot) ? letter : -1).ToArray();
                if (id == StageFlamethrower)
                    context.BruteJustice = BossPositionAt(BruteJusticeMoves, BruteJusticeStart, Stages[id].Start);
                if (id == StageRowsDps || id == StageRowsSupport)
                    context.CruiseChaserHide = BossPositionAt(CruiseChaserMoves, CruiseChaserStart, Stages[StageRowsSupport].Start);
                // 2026-12-18：傳完非判決後的散開段落要看兩人身上的字母，用預定的傳遞推算。
                var at = Stages[id].Start;
                context.Nisi = Enumerable.Range(0, 8).Select(slot => PlannedNisi(slot, at).Letter).ToArray();
                var stage = BuildStage(id, context);
                foreach (var pair in stage.Targets)
                    positions[pair.Key] = pair.Value;
            }
            _plannedPositions = positions;
            _plannedFor = resume;
            return positions;
        }

        /// <summary>首領在 resume 秒時的位置：以當段記錄的終點起步，之後靠一仇拉動。</summary>
        private static Vector2 SetupPosition(BossMove[] moves, Vector2 start, double resume)
        {
            var position = start;
            foreach (var move in moves)
                if (move.Start < resume - 1e-6)
                    position = move.Position;
            return position;
        }

        // ── 時間軸 ──

        protected override SimTimeline BuildExercise()
        {
            var t = new SimTimeline();
            t.At(0, SetupScene, SetupPrefix + "P2 場地、音樂與首領");
            t.At(0, Opening, "正義飛踢");
            // 繁中服分支（2026-12-19，問題 17）：改用 SetBossTargetable（可以選中時同時列入敵人列表），取代本類別私有的 SetTargetable。
            t.At(BossesTargetable, () =>
            {
                SetBossTargetable(Brute, !_bruteDown);
                SetBossTargetable(Cruise, !_cruiseDown);
            }, "首領可以選中");
            t.At(FirstAutoAttack, () => Poll(AutoAttackInterval, AutoAttacks, "首領普攻"), SetupPrefix + "首領普攻");
            // 記錄座標只用於跳段初始位置與坦克引導，不再替一仇直接移動首領。
            if (Embedded)
                t.At(AlexanderAppears, StopPursuit, "P2 交還雙首領");
            foreach (var cast in TornadoCast)
            {
                var castAt = cast;
                // 審查修正（2026-12-16）：從段落中途開始、讀條已經開始時，用「設定：」節點補上剩下的讀條〔自訂〕。
                t.At(0, () =>
                {
                    if (ResumeAt > castAt && ResumeAt < castAt + TornadoCastTime)
                        ScheduleAtOrNow(castAt, () =>
                        {
                            var remaining = castAt + TornadoCastTime - Now;
                            if (remaining > 0.3)
                                CastByCruise(ActionId.龍捲風, (float)remaining);
                        }, "龍捲風讀條（從中途開始）");
                }, SetupPrefix + "龍捲風讀條（從中途開始）");
                t.At(cast, () => CastByCruise(ActionId.龍捲風, TornadoCastTime), "龍捲風讀條");
                t.At(cast + TornadoDelay, () =>
                {
                    if (!_cruiseDown)
                    {
                        Raidwide(Cruise, ActionId.龍捲風);
                        // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。〔FF Logs〕來源是巡航驅逐者，讀它身上的減傷。
                        IncomingHit(ActionId.龍捲風, AliveParty, Cruise);
                    }
                }, "龍捲風");
            }

            // 非最終審判、系統連接（+11～+37）
            t.At(NisiCast, () => CastByBrute(ActionId.非最終審判, NisiCastTime), "非最終審判讀條");
            t.At(NisiGiven, StartNisi, SetupPrefix + "非判決");
            t.At(LinkUpCast, () => CastByBrute(ActionId.系統連接, LinkUpCastTime), "系統連接讀條");
            t.At(CompressionGiven, StartCompressions, SetupPrefix + "水、雷壓縮");
            t.At(CompressionGiven, ShowChakrams, "蒸氣戰輪出現");
            t.At(ChakramCast, CastChakrams, "雷射戰輪讀條");
            t.At(GuidanceCast, () => CastByCruise(ActionId.制導_482F, GuidanceCastTime), "制導讀條");
            t.At(HawkCast, CastHawks, "鷹式破壞砲讀條");
            t.At(ChakramEffect, ResolveChakrams, "雷射戰輪");
            t.At(ChakramsVanish, HideChakrams, "蒸氣戰輪消失");
            t.At(PhotonCast[0], () => CastByCruise(ActionId.光子砲_4836, PhotonCastTime), "光子砲①讀條");
            t.At(HawkEffect, ResolveHawks, "鷹式破壞砲");
            t.At(PhotonHit[0], () => Photon(tanksOnly: false), "光子砲①");
            t.At(SpinKickCast, CastSpinKick, "迴旋碎踢讀條");
            t.At(SpinKickEffect, ResolveSpinKick, "迴旋碎踢");
            for (var round = 0; round < 3; round++)
            {
                var k = round;
                t.At(CompressionBurst[k], () => Burst(k), $"水雷{"①②③"[k]}：衝擊波與衝擊雷");
            }

            // 飛彈齊發（+55～+74）
            t.At(MissileCommandCast, () => CastByBrute(ActionId.飛彈齊發, MissileCommandCastTime), "飛彈齊發讀條");
            t.At(EarthMissileCast, CastEarthMissiles, "大地飛彈讀條");
            t.At(MarkersGiven, GiveIceAndEnumeration, "寒冰飛彈與計數點名");
            t.At(MineCast, CastMines, "隱形地雷散佈讀條");
            t.At(EarthMissileEffect, ResolveEarthMissiles, "大地飛彈");
            t.At(MinesArmed, ArmMines, "地雷設置完成");
            t.At(EnumerationEffect, ResolveEnumerationAndIce, "計數與寒冰飛彈");
            t.At(IcePrisonAppears, FreezeRage, "冰牢出現");
            t.At(MinesDetonate, DetonateMines, "地雷大爆炸");

            // 最終審判模式（+78～+97）
            t.At(FinalModeLine, () => Say(TeaSchedule.LineBruteJusticeFinalMode, Scene.BruteJusticeName, Brute), "臺詞：最終審判模式");
            t.At(JudgmentCast, () => CastByBrute(ActionId.終審開庭, JudgmentCastTime), "終審開庭讀條");
            t.At(JudgmentsGiven, GiveJudgments, "終審判決");
            t.At(LimiterCutCast, CastLimiterCut, "限制器減檔讀條");
            t.At(FlamethrowerCast, StartFlamethrower, "大火炎放射讀條");
            t.At(InvincibleFrom, () =>
            {
                var cruise = Cruise;
                if (!_cruiseDown && cruise != null && cruise.IsActive)
                    cruise.SetStatus(StatusId.無敵, (float)Math.Max(0.1, InvincibleUntil - Now), 0, cruise);
            }, "巡航驅逐者無敵");
            t.At(FlamethrowerEffect, () => { ResolveFlamethrower(); ResumePursuit(Brute, _bruteDown); }, "大火炎放射");
            t.At(ShieldAppears, ShowShield, "電漿護盾出現");
            t.At(ShieldBroken, BreakShield, "電漿護盾被打破");
            t.At(InvincibleUntil, EndInvincible, "巡航驅逐者無敵解除");
            t.At(ShieldGone, () => HideBoss(Actor(ShieldKey)), "電漿護盾消失");

            // 第二次審判（+110～+134）
            t.At(PropellerCast, () => FixedCast(Cruise, _cruiseDown, ActionId.螺旋槳強風, PropellerCastTime), "螺旋槳強風讀條");
            t.At(VerdictCast, () => CastByBrute(ActionId.終審閉庭, VerdictCastTime), "終審閉庭讀條");
            t.At(PropellerEffect, () => { ResolvePropeller(); ResumePursuit(Cruise, _cruiseDown); }, "螺旋槳強風");
            t.At(VerdictEffect, ResolveVerdict, "終審閉庭");
            t.At(PrisonGone, HidePrisonAndRages, "冰牢與活水之怒消失");
            t.At(StatusesCleared, ClearP2Statuses, "非判決與判決清除");

            // 鐵拳、死刑判決（+138～+175）
            t.At(PhotonCast[1], () => CastByCruise(ActionId.光子砲_4836, PhotonCastTime), "光子砲②讀條");
            t.At(PhotonHit[1], () => Photon(tanksOnly: true), "光子砲②");
            t.At(RocketPunchCast, CastRocketPunch, "雙重火箭拳擊讀條");
            t.At(RocketPunchEffect, ResolveRocketPunch, "雙重火箭拳擊");
            t.At(SuperJumpCast, () => FixedCast(Brute, _bruteDown, ActionId.超級跳躍_4849, SuperJumpCastTime), "超級跳躍讀條");
            t.At(SuperJumpEffect, ResolveSuperJump, "超級跳躍");
            t.At(SuperJumpEffect + 0.15, LandSuperJump, "殘暴正義號落地");
            t.At(ApocalypseLock, LockApocalypse, "末世宣言：鎖定方向");
            for (var hit = 0; hit < ApocalypseHits.Length; hit++)
            {
                var index = hit;
                t.At(ApocalypseHits[index], () => ResolveApocalypse(index), $"末世宣言 {index + 1}");
            }
            t.At(CruiseChaserDefeated, () =>
            {
                if (!DamageActive)
                    DefeatCruiseChaser();
            }, "巡航驅逐者倒下");
            t.At(BruteJusticeDefeated, () =>
            {
                if (!DamageActive)
                    DefeatBruteJustice();
            }, "殘暴正義號倒下");

            if (DamageActive)
            {
                t.At(LastTornadoCast, () =>
                {
                    if (!_bruteDown && _finale.CanTornado)
                    {
                        _lastTornadoStarted = true;
                        CastByCruise(ActionId.龍捲風, TornadoCastTime);
                    }
                }, "慢場龍捲風讀條");
                t.At(LastTornadoHit, () =>
                {
                    if (!_lastTornadoStarted || !_finale.CanTornado)
                        return;
                    Raidwide(Cruise, ActionId.龍捲風);
                    IncomingHit(ActionId.龍捲風, AliveParty, Cruise);
                }, "慢場龍捲風");
                t.At(BothEnrageAt, StartEnrage, "P2 雙王狂暴檢查");
            }

            // 模擬隊員的走位
            // 繁中服分支（2026-12-20）：多數段落提前到 TeaP2Data.PlanTime 規劃（最多提早 PlanLeadMax 秒），規劃花的時間不再延後出發；
            // 開始時間的節點只在沒有提前規劃時（傳完非判決後退開的段落、從段落中途開始時提前的節點被略過）才規劃。
            for (var stage = 0; stage < Stages.Length; stage++)
            {
                var id = stage;
                var planAt = PlanTime(id);
                if (planAt < Stages[id].Start - 1e-6)
                    t.At(planAt, () => PlanStageAhead(id), "走位規劃：" + Stages[id].Name);
                t.At(Stages[id].Start, () => RunStage(id), "走位：" + Stages[id].Name);
            }


            return t;
        }

        protected override void BeforeMainTimeline()
        {
            // 全程串接時，正義飛踢前的首領就位與臺詞由 P1 的限制器減檔收尾播放。
            if (FromPreviousPhase)
                return;
            // 繁中服分支（2026-12-20，最終審查修正）：首領傷害，單獨從頭開始時在開場倒數之前就開始（沒勾選時不做事）。以前要到第 0 秒的設定節點才開始，
            // 倒數期間自己上的護盾因為登記的掛鉤還沒設，不進帳本；開始之後護盾改成定量吸收、受傷不再自動打破，第 0 秒的正義飛踢完全沒被吸收，
            // 圖示卻一直留著（同 P1、P3 的 BeforeMainTimeline）。計畫照段落的零點排，零點前不會提早放；設定節點那一次遇到同一段不會重開。
            // 單獨練習或全程直接從 P2 開始時才執行；全程串接時上面已經返回（全程的 EmbedPreludeAhead 會在 P1 中途就執行它）。
            StartIncoming(TeaIncomingSegment.P2, 0);
            if (!Embedded) ScheduleCountdown();
            // 〔記錄檔〕−0.36 巡航驅逐者定位到 (104,100)、−0.09 殘暴正義號定位到 (94,100)（同時 267 行臺詞）、−0.04 巡航驅逐者出現動作。
            ScheduleAtOrNow(-0.36, () => ShowBoss(Cruise, CruiseChaserStart, 0, targetable: false), "巡航驅逐者就位");
            ScheduleAtOrNow(-0.09, () =>
            {
                ShowBoss(Brute, BruteJusticeStart, 0, targetable: false);
                Say(TeaSchedule.LineBruteJusticeP2, Scene.BruteJusticeName, Brute);
            }, "殘暴正義號就位");
            ScheduleAtOrNow(-0.04, () => Play(Cruise, AppearTimeline), "巡航驅逐者出現動作");
        }

        /// <summary>零點的設定（從段落中途開始時也會執行）：P2 的場地與音樂、首領位置與仇恨、血量，以及段落開始時的狀態。</summary>
        private void SetupScene()
        {
            var resume = ResumeAt;
            SwitchEnvironment(Scene.P2);
            var brute = Brute;
            var cruise = Cruise;
            var targetable = resume >= BossesTargetable;
            ShowBoss(brute, SetupPosition(BruteJusticeMoves, BruteJusticeStart, resume), 0, targetable);
            ShowBoss(cruise, SetupPosition(CruiseChaserMoves, CruiseChaserStart, resume), 0, targetable);
            // 〔記錄檔〕整個 P2 沒有換坦：MT 坦殘暴正義號、ST 坦巡航驅逐者。
            _ownsPursuit = true;
            Engage(brute, EnmityFollowMode.MoveAndFace);
            EngageOffTank(cruise, EnmityFollowMode.MoveAndFace);
            // 審查修正（2026-12-16）：記錄檔的累計傷害沒有扣到 0（倒下的那一下沒有記到：巡航驅逐者差 1、殘暴正義號差 1049），
            // 依輸出扣血時打到記錄檔最後剩的血量就算打倒，否則示範模式也一定過不了 DPS 檢查。
            _bruteHealth = TrackHealth("殘暴正義號", brute, TeaDamageData.BruteJustice, DefeatBruteJustice, logRemainderCountsAsZero: true);
            _cruiseHealth = TrackHealth("巡航驅逐者", cruise, TeaDamageData.CruiseChaser, DefeatCruiseChaser, logRemainderCountsAsZero: true);
            StartTargetSwap();
            _motion = new TeaP2Motion(Enumerable.Range(0, 8).Select(slot => Scene.Party[slot].Pos).ToArray(), Now);
            // 繁中服分支（2026-12-19）：首領傷害的 P2 段落（沒勾選時不做事）。放在第 0 秒的「設定：」節點（從段落中途開始也會執行），
            // 在 SetupSection 補上非判決之前（持續傷害要首領傷害已經開始）；全程串接時是換段落（護盾帳本、護盾條、假補師延續）。
            // 從段落中途開始時，起點之前的計畫不放（Cut）；串接時 StartSectionTime 是 0。
            // 繁中服分支（2026-12-20，最終審查修正）：單獨從頭開始時已經在 BeforeMainTimeline 開始了，這裡同一段不會重開。
            StartIncoming(TeaIncomingSegment.P2, TeaIncomingChoice.Cut(TeaIncomingSegment.P2, StartSectionTime));
            if (resume > 0)
            {
                SetupSection(resume);
                // 審查修正（2026-12-16）：從中途開始時，模擬隊員在各自下一個走位階段前站在預定的位置
                // （沒有移動指令時會隨意走動，近戰還會跑回首領身邊，計數、分攤就會失敗）。
                var planned = PlannedPositions(resume);
                for (var slot = 0; slot < 8 && slot < planned.Length; slot++)
                    if (Directed(slot) && IsAlive(slot))
                    {
                        // 繁中服分支（2026-12-20，審查）：衝刺與否照移動預測的規則決定（同 RunStage 的 CommandArrive），不讓控制器另外判斷。
                        var sprint = TeaP2Motion.Speed(new[] { Scene.Party[slot].Pos, planned[slot] }, Now, Now + 0.5) > TeaP2Motion.RunSpeed;
                        MoveVia(slot, planned[slot], null, sprint ? Now : EmbedDuration, EmbedDuration);
                        _motion.Add(slot, Now, Now + 0.5, new[] { planned[slot] }, sprint);
                    }
            }
        }

        private void Opening()
        {
            Raidwide(Brute, ActionId.正義飛踢);
            // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。排成同一刻的下一個動作：同一刻的排程照先後執行，
            // 這樣「設定：」節點開始首領傷害時排好的零點計畫（全程接續時上一段帶過來的護盾與減傷）先放上去再結算。
            if (IncomingActive)
                ScheduleAtOrNow(Now, () => IncomingHit(ActionId.正義飛踢, AliveParty, Brute), "首領傷害：正義飛踢");
            // 〔記錄檔〕0.00 MAPF 00020004 位置 07（場地發光；前 4 位是播放、後 4 位是保存）。
            MapEffect(7, 2, 4);
            if (FromPreviousPhase)
            {
                // 串接時零點前的節點（BeforeMainTimeline）不執行：殘暴正義號的臺詞由 P1 的收尾播放，巡航驅逐者的出現動作延到零點（記錄檔 −0.04）。
                Play(Cruise, AppearTimeline);
            }
        }

        // 一般讀條由仇恨控制器暫停。固定機制從起手到判定都不能重新追上坦克。
        private void FixedCast(SimActor boss, bool down, ActionId action, float seconds)
        {
            if (!_ownsPursuit || down || boss == null || !boss.IsActive)
                return;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            CastFrom(boss, action, seconds);
        }

        private void ResumePursuit(SimActor boss, bool down)
        {
            if (_ownsPursuit && !_phaseOver && !down && !_finale.Casting)
                FollowP2Tank(boss);
        }

        private void StopPursuit()
        {
            if (!_ownsPursuit)
                return;
            _ownsPursuit = false;
            foreach (var boss in new[] { Brute, Cruise })
                if (boss != null && boss.IsActive && boss.FollowTopEnmity == EnmityFollowMode.MoveAndFace)
                    boss.FollowTopEnmity = EnmityFollowMode.Disabled;
        }

        private void CastByBrute(ActionId action, float seconds)
        {
            if (!_bruteDown)
                CastFrom(Brute, action, seconds);
        }

        private void CastByCruise(ActionId action, float seconds)
        {
            if (!_cruiseDown)
                CastFrom(Cruise, action, seconds);
        }

        /// <summary>
        /// 普攻〔記錄檔〕：殘暴正義號 497B 一律打 MT、巡航驅逐者 497A 一律打 ST，+8.05 起每 3.04 秒；
        /// 讀條、超級跳躍到末世宣言、限制器減檔到無敵解除時暫停〔推論〕；一仇離首領太遠時不打〔自訂〕。
        /// </summary>
        private bool AutoAttacks()
        {
            if (_phaseOver || (_bruteDown && _cruiseDown))
                return false;
            var now = Now;
            if (now < FirstAutoAttack - 0.05)
                return true;
            // 繁中服分支（2026-12-19）：首領傷害實際在跑時，光子砲前後照記錄檔停手（光子砲把血量打到 1，這時被普攻打到會直接死；光子砲前多出來的
            // 普攻也會真的扣血、吃掉坦克的護盾）。光子砲①之前從這隻首領紀錄裡最後一下普攻之後（巡航驅逐者 24.28、殘暴正義號 30.32 秒）、
            // 光子砲②從讀條起，到恢復普攻（43.40、151.41 秒），見 TeaP2Data.PhotonPausesAutoAttack。沒勾選（或首領傷害沒有在跑）時血量不計算，照舊普攻。
            // 審查修正（2026-12-19）：看 IncomingRunning（以前看 IncomingActive）；光子砲①之前的停頓照記錄檔、兩隻首領分開（以前從光子砲讀條才停）。
            var running = IncomingRunning;
            TryAutoAttack(Brute, ActionId.未命名_497B, _bruteDown, BruteJusticeHitbox,
                (running && PhotonPausesAutoAttack(now, cruise: false)) || (now >= SuperJumpCast && now < ApocalypseHits[4] + 0.5));
            TryAutoAttack(Cruise, ActionId.未命名_497A, _cruiseDown, CruiseChaserHitbox,
                (running && PhotonPausesAutoAttack(now, cruise: true)) || (now >= LimiterCutCast && now < InvincibleUntil));
            return true;
        }

        private void TryAutoAttack(SimActor boss, ActionId action, bool down, float hitbox, bool busy)
        {
            if (down || busy || boss == null || !boss.IsActive || boss.HasPendingAction)
                return;
            var target = TopEnmity(boss);
            if (boss.Entity.HitboxRadius > 0)
                hitbox = boss.Entity.HitboxRadius;
            if (target == null || Vector2.Distance(target.Pos, boss.Pos) > hitbox + 5)
                return;
            var hit = AutoAttack(boss, action);
            // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事（普攻不算出招，見資料的 Autos）。
            IncomingAutoAttack(boss, action, hit);
        }

        // ── 從段落中途開始 ──

        /// <summary>
        /// 從段落中途開始時，照預定的打法補上當時的狀態：非判決、終審判決、水雷壓縮與耐性降低、活水之怒、冰牢。
        /// 傳遞的時間取各段走位到位的時間〔自訂〕。
        /// </summary>
        private void SetupSection(double resume)
        {
            var planned = PlannedWaterThunder(_plan);
            _rounds = planned;
            var water = new int[4];
            var thunder = new int[4];
            water[0] = _plan.WaterStart;
            thunder[0] = _plan.ThunderStart;
            for (var k = 1; k < 4; k++)
            {
                water[k] = planned[k - 1].NextWater;
                thunder[k] = planned[k - 1].NextThunder;
            }
            for (var k = 0; k < 4; k++)
            {
                var given = k == 0 ? CompressionGiven : CompressionBurst[k - 1] + NextCompressionDelay;
                // 第 4 組不會引爆，在 +133.23 被清除。
                var until = k < 3 ? CompressionBurst[k] : StatusesCleared;
                if (resume >= given && resume < until)
                {
                    GiveCompression(water[k], true, until);
                    GiveCompression(thunder[k], false, until);
                }
                if (k == 3)
                    continue;
                if (resume >= until)
                    _roundWater[k] = water[k];
                if (resume >= until && resume < until + ResistanceDownSeconds)
                {
                    var left = (float)(until + ResistanceDownSeconds - Now);
                    Status(water[k], StatusId.水屬性耐性大幅降低_860, left, Brute);
                    Status(thunder[k], StatusId.雷屬性耐性大幅降低, left, Brute);
                }
            }

            for (var k = 0; k < 3; k++)
            {
                if (planned[k].Spots.TryGetValue(water[k], out var spot))
                    _ragePosition[k] = spot;
                var spawn = CompressionBurst[k] + LiquidRageDelay;
                var gone = RageGoneAt[k];
                if (resume >= spawn && resume < gone)
                    SpawnRage(k, _ragePosition[k], spawn);
            }
            if (resume >= IcePrisonAppears && resume < PrisonGone)
            {
                _frozen = true;
                _prison = _ragePosition[0];
                Scene.Reveal(Actor(PrisonKey), _prison, 0);
            }

            if (resume >= NisiGiven && resume < StatusesCleared)
                for (var slot = 0; slot < 8; slot++)
                {
                    var (letter, until) = PlannedNisi(slot, resume);
                    if (letter >= 0 && until > resume)
                        GiveNisi(slot, letter, until);
                }
            if (resume >= JudgmentsGiven && resume < StatusesCleared)
                GiveJudgments();
        }

        /// <summary>照預定的傳遞推算某人在 resume 秒身上的非判決與到期時間。</summary>
        private (int Letter, double Until) PlannedNisi(int slot, double resume)
        {
            var pass1 = HoldingAfterPass1(_plan);
            EnumerationGroups(_plan.Enumeration[0], _plan.Enumeration[1], out var north, out var south);
            if (InStartingGroup(_plan, slot))
            {
                if (resume < NisiGiven + NisiSeconds)
                    return (_plan.InitialNisi[slot], NisiGiven + NisiSeconds);
                var t2 = slot == MT || slot == D2 ? Stages[StagePass2MainTank].Arrive
                    : slot == ST || slot == D1 ? Stages[StagePass2OffTank].Arrive : Stages[StagePass2Healers].Arrive;
                if (resume >= t2 && resume < t2 + NisiSeconds)
                    return (pass1[Pass2Partner(slot, north, south)], t2 + NisiSeconds);
                return (-1, 0);
            }
            var t3 = Stages[StagePass3].Arrive;
            if (resume >= t3 && resume < t3 + NisiSeconds)
                return (_plan.Judgment[slot], t3 + NisiSeconds);
            var t1 = slot == ST || slot == D1 ? Stages[StagePass1OffTank].Arrive : Stages[StagePass1].Arrive;
            if (resume >= t1 && resume < t1 + NisiSeconds)
                return (pass1[slot], t1 + NisiSeconds);
            return (-1, 0);
        }

        // ── 走位 ──

        /// <summary>
        /// 提前規劃一段（繁中服分支，2026-12-20；時間見 TeaP2Data.PlanTime）：位置用移動預測在開始時間的位置，指令照各人的出發時間排定（不早於開始時間）。
        /// 2026-12-20（第二次審查）：前幾段還有排在開始時間前、還沒送出的出發時，等最後一個出發送出再規劃（TeaP2Data.DeferPlanTime），
        /// 規劃時排程執行緒停住，排在規劃期間的出發會晚送出。
        /// </summary>
        private void PlanStageAhead(int id)
        {
            if (_phaseOver || _stagePlanned[id])
                return;
            var deferTo = DeferPlanTime(Now, Stages[id].Start,
                Enumerable.Range(0, 8).Where(slot => Directed(slot) && IsAlive(slot)).SelectMany(slot => _pendingMoves[slot]).Where(move => !move.Cancelled).Select(move => move.Depart));
            if (deferTo.HasValue)
            {
                // 改到開始時間的由開始時間的節點（RunStage）規劃。
                if (deferTo.Value < Stages[id].Start - 1e-6)
                    ScheduleAtOrNow(deferTo.Value, () => PlanStageAhead(id), "走位規劃（等前一段的出發送出）：" + Stages[id].Name);
                return;
            }
            PlanEarlierStages(id);
            PlanAndIssue(id);
        }

        /// <summary>
        /// 段落開始：已經提前規劃過就不再規劃（指令已經排好）；沒有提前規劃的段落在這時規劃（2026-12-19 以前的做法）。
        /// 繁中服分支（2026-12-20，第二次審查）：提前規劃的段落檢查規劃後到現在的變化（有人陣亡、練習者本人離預測太遠，見 TeaP2Data.EarlyPlanStale），
        /// 有變化就在這時重新規劃（Replan）。
        /// </summary>
        private void RunStage(int id)
        {
            if (_phaseOver)
                return;
            if (_stagePlanned[id])
            {
                var early = _earlyPlans[id];
                _earlyPlans[id] = null;
                if (early == null)
                    return;
                var boss = PlanningBoss(id);
                if (boss != null && boss.IsActive && BossPlanStale(_plannedBoss[id], boss.Pos))
                {
                    if (Replan(id))
                        _host.LogVerbose($"走位「{Stages[id].Name}」：首領位置改變，在開始時間重新規劃。");
                    return;
                }
                if (!EarlyPlanStale(early, IsActiveSlot, IsAlive, slot => Scene.Party[slot].Pos, out var changed, out var distance))
                    return;
                if (!Replan(id))
                    return;
                _host.LogVerbose(distance < 0
                    ? $"走位「{Stages[id].Name}」：{Roles[changed]} 在提前規劃後{(IsAlive(changed) ? "復活" : "陣亡")}，在開始時間重新規劃。"
                    : FormattableString.Invariant($"走位「{Stages[id].Name}」：{Roles[changed]} 離提前規劃時預測的位置 {distance:0.0} 米，在開始時間重新規劃。"));
                return;
            }
            PlanEarlierStages(id);
            PlanAndIssue(id);
        }

        private SimActor PlanningBoss(int id)
        {
            switch (id)
            {
                case StageWater2Dps:
                case StageFlamethrower:
                case StageReturn:
                    return Brute;
                case StageRage3:
                case StageSpinKick:
                case StageRowsDps:
                case StageRowsSupport:
                    return Cruise;
                default:
                    return null;
            }
        }

        private bool IsActiveSlot(int slot) => slot < Scene.Party.Count && Scene.Party[slot].IsActive;

        /// <summary>
        /// 在開始時間重新規劃這一段（繁中服分支，2026-12-20 第二次審查）：這一段與之後已經提前規劃的段落（接在這一段的預測後面）全部作廢——
        /// 移除排進移動預測的移動（TeaP2Data.DiscardPlan，後面的先移除）、取消排定的指令——再依序重新規劃。
        /// 之後的段落如果有不是提前規劃的（指令可能已經下了，只有規劃花的時間超過提前的時間才會發生），不重新規劃，照原本的規劃走（回傳 false）。
        /// </summary>
        private bool Replan(int id)
        {
            var stages = Enumerable.Range(id, Stages.Length - id).Where(j => _stagePlanned[j]).ToList();
            if (_motion == null || stages.Any(j => _plannedStages[j] == null || j > id && _earlyPlans[j] == null))
                return false;
            for (var i = stages.Count - 1; i >= 0; i--)
            {
                var j = stages[i];
                DiscardPlan(_plannedStages[j], _motion);
                foreach (var moves in _pendingMoves)
                {
                    foreach (var move in moves)
                        if (move.Stage == j)
                            move.Cancelled = true;
                    moves.RemoveAll(move => move.Cancelled);
                }
                _stagePlanned[j] = false;
                _plannedStages[j] = null;
                _earlyPlans[j] = null;
            }
            foreach (var j in stages)
                PlanAndIssue(j);
            return true;
        }

        /// <summary>
        /// 依序規劃（繁中服分支，2026-12-20）：還沒開始、也還沒規劃的前幾段先規劃。只有從段落中途開始（或重播跳轉）時提前規劃的節點被略過才會發生；
        /// 已經過了開始時間的段落不補（同原本：略過的節點不執行）。
        /// 2026-12-20（第二次審查）：傳完非判決後退開的段落（PlansOnPassResult）明確只在開始時間規劃。照 PlanTime 的順序本來就不會在開始時間前走到這裡
        /// （這種段落的 PlanTime 就是開始時間，之後的段落不會更早規劃）；開始時間的同一刻還沒規劃時照樣在這裡規劃，維持依序規劃。
        /// </summary>
        private void PlanEarlierStages(int id)
        {
            for (var earlier = 0; earlier < id; earlier++)
                if (!_stagePlanned[earlier] && Stages[earlier].Start > Now - 1e-6 &&
                    (!PlansOnPassResult(earlier) || Stages[earlier].Start <= Now + 1e-6))
                    PlanAndIssue(earlier);
        }

        /// <summary>規劃一段並排好每個人的指令（原本的 RunStage；繁中服分支 2026-12-20 拆出來給提前規劃共用）。</summary>
        private void PlanAndIssue(int id)
        {
            _stagePlanned[id] = true;
            var planStart = Now;
            if (id == StageWater1)
                PrepareRound(0);
            else if (id == StageWater2Dps)
                PrepareRound(1);
            else if (id == StageWater3Dps)
                PrepareRound(2);
            // 繁中服分支（2026-12-20）：提前規劃時，受指揮的人的位置用移動預測在開始時間的位置（同執行模型）。
            // 2026-12-20（第二次審查）：對齊預測與規劃用的位置改用 TeaP2Data.SyncPositions（執行模型共用）；練習者本人照 TeaP2Motion.FollowActual 對齊，
            // 提前規劃時也用預測在開始時間的位置（原本用規劃當下的實際位置，還在走上一段的人被當成停在半路）。
            var start = Stages[id].Start;
            var active = Enumerable.Range(0, 8).Select(IsActiveSlot).ToArray();
            var actual = Enumerable.Range(0, 8).Select(slot => active[slot] ? Scene.Party[slot].Pos : Center).ToArray();
            var alive = Enumerable.Range(0, 8).Select(IsAlive).ToArray();
            var directed = Enumerable.Range(0, 8).Select(Directed).ToArray();
            if (_motion == null)
                _motion = new TeaP2Motion(actual, Now);
            var positions = SyncPositions(_motion, actual, slot => active[slot], slot => alive[slot], slot => directed[slot], Now, start);
            var context = Context(positions, alive, directed);
            if (id == StageRowsDps)
                _guideRows = context.GuideCruise && directed[ST];
            if (id == StageRowsSupport)
                context.GuideCruise = _guideRows;
            if (id == StageSpinKick || id == StagePass1OffTank)
                context.KickHeading = _kickOrigin.HasValue ? (float?)_spinKickHeading : null;
            var tracked = PlanningBoss(id);
            _plannedBoss[id] = tracked != null && tracked.IsActive ? (Vector2?)tracked.Pos : null;
            if (id == StagePass3 || id == StageWater3Dps)
                context.Holding = Enumerable.Range(0, 8).Select(slot => InStartingGroup(_plan, slot) ? _nisi[slot] : -1).ToArray();
            // 2026-12-16：BuildStage 依移動預測安排路線與出發時間（避開不同字母的非判決、活水之怒、大地飛彈與地雷），並記進 _motion。
            var stage = BuildStage(id, context);
            _plannedStages[id] = stage;
            // 繁中服分支（2026-12-20，第二次審查）：在開始時間前規劃完的提前規劃記下狀況，開始時間檢查（RunStage）。
            // 規劃花的時間超過提前的時間時，部分指令會立即下達，當作在開始時間規劃（不再檢查）。
            _earlyPlans[id] = Now < start - 1e-6 ? EarlyPlan(stage, positions, slot => active[slot], slot => alive[slot], slot => directed[slot]) : null;
            // 繁中服分支（2026-12-19）：規劃完才下指令，整段（出發時間與移動預測）照規劃花的時間一起往後延，彼此的先後不變（見 TeaP2Data.Postpone）。
            // 2026-12-20（審查）：延後後再檢查危險範圍與到位時間（TeaP2Data.Revise）；規劃花 0.15 秒以上改記在一般日誌，方便對照回報。
            // 提前規劃且在開始時間前規劃完時 late 是負的，不延後。
            var late = Now - stage.Start;
            if (planStart < stage.Start - 1e-6 && Now - planStart >= 0.1)
                _host.LogVerbose($"走位「{stage.Name}」：提前 {stage.Start - planStart:0.00} 秒規劃，花了 {Now - planStart:0.000} 秒。");
            Postpone(stage, context, late);
            // Revise 本身也要時間：剩下的部分整段再延後一次（不再重新檢查），預測和實際下指令的時間才一致。
            var extra = Now - stage.Start - stage.Delay;
            if (extra > 0.01)
                Postpone(stage, context, extra, revise: false);
            late = stage.Delay;
            if (late >= SlowPlanning)
                _host.LogSim($"走位「{stage.Name}」：規劃花了 {late:0.000} 秒，整段延後出發。");
            else if (late >= 0.1)
                _host.LogVerbose($"走位「{stage.Name}」：規劃花了 {late:0.000} 秒，整段延後出發。");
            if (stage.Revised.Count > 0)
                _host.LogVerbose($"走位「{stage.Name}」：延後後 {string.Join("、", stage.Revised.Select(slot => Roles[slot] + (stage.Sprint.Contains(slot) ? "（衝刺）" : string.Empty)))} 重新選了路線。");
            if (stage.Late.Count > 0)
                _host.LogSim($"走位「{stage.Name}」：延後後 {string.Join("、", stage.Late.Select(slot => Roles[slot]))} 的路線會碰到危險範圍，找不到其他走法，照原路線走。");
            if (stage.PassWaitCapped.Count > 0)
                _host.LogSim($"走位「{stage.Name}」：{string.Join("、", stage.PassWaitCapped.Select(slot => Roles[slot]))} 等不到非判決傳完就要出發（再等會趕不上這一段）。");
            if (stage.Unresolved.Count > 0)
                _host.LogSim($"走位「{stage.Name}」：{string.Join("、", stage.Unresolved.Select(slot => Roles[slot]))} 找不到完全避開其他人的路線，照原路線走。");
            // 繁中服分支（2026-12-18）：沒有預留時間與切彎誤差的路線（TeaP2Data.TimingSlack），實際走時比較容易碰到；記下來方便對照回報。
            var tight = stage.Tight.Except(stage.Unresolved).ToList();
            if (tight.Count > 0)
                _host.LogVerbose($"走位「{stage.Name}」：{string.Join("、", tight.Select(slot => Roles[slot]))} 找不到預留誤差的路線，改用只保持 {NisiClearance} 米的路線。");
            // 繁中服分支（2026-12-20）：只預留一半誤差的路線（TeaP2Data.NarrowFactor）。
            var narrow = stage.Narrow.Except(stage.Unresolved).Except(tight).ToList();
            if (narrow.Count > 0)
                _host.LogVerbose($"走位「{stage.Name}」：{string.Join("、", narrow.Select(slot => Roles[slot]))} 找不到完整預留誤差的路線，改用一半的預留誤差。");
            foreach (var pair in stage.Targets)
            {
                var slot = pair.Key;
                if (!Directed(slot))
                    continue;
                var target = pair.Value;
                stage.Waypoints.TryGetValue(slot, out var waypoints);
                var depart = stage.DepartOf(slot);
                // 同 TeaP2Motion.Add：新的走位取代同時或之後才出發的舊走位。
                // 繁中服分支（2026-12-20，審查）：門檻用規劃時的出發時間（TeaP2Stage.ReplaceFrom，和 TeaP2Motion.Add 移除舊預測的時間一致），否則排在
                // [規劃的出發時間, 規劃的出發時間＋延後) 之間的舊指令不會取消，照舊路線出發，預測裡卻已經沒有這一段。
                var replaceFrom = stage.ReplaceFrom(slot);
                foreach (var old in _pendingMoves[slot])
                    if (old.Depart >= replaceFrom - 1e-9)
                        old.Cancelled = true;
                _pendingMoves[slot].RemoveAll(old => old.Cancelled);
                // 繁中服分支（2026-12-19）：到位時間改用 CommandArrive，讓控制器照規劃決定的速度走（原本給 stage.Arrive，由 TrySprint 自己判斷，
                // 和規劃的判斷不一致，使用者回報躲冰牢傳遞④時 ST 意外衝刺而和 H2 相撞）。
                if (depart <= Now + 1e-6)
                {
                    MoveVia(slot, target, waypoints, CommandArrive(stage, slot, Now, EmbedDuration), EmbedDuration);
                    continue;
                }
                // 比這一段晚出發的人（等大地飛彈落下、讓別人先過）到時候才走。
                var move = new PendingMove { Depart = depart, Stage = id };
                _pendingMoves[slot].Add(move);
                ScheduleAtOrNow(depart, () =>
                {
                    _pendingMoves[slot].Remove(move);
                    if (!move.Cancelled && !_phaseOver && Directed(slot) && IsAlive(slot))
                        MoveVia(slot, target, waypoints, CommandArrive(stage, slot, Now, EmbedDuration), EmbedDuration);
                }, $"走位：{stage.Name}（{Roles[slot]}）");
            }
        }

        /// <summary>會照指示走位的人（同 MoveVia 的條件：練習者本人在示範模式以外不受指揮）。</summary>
        private bool Directed(int slot) => !IsSolo && IsSimulated(slot) && CanDirect(slot);

        /// <summary>依實際的持有者決定這一次水雷分攤的成員與站位（TeaP2Data 的規則）。</summary>
        private void PrepareRound(int round)
        {
            var previous = round > 0 ? _roundWater[round - 1] : -1;
            var groups = WaterThunderGroups(round + 1, _water, _thunder, previous, IsAlive);
            AssignSpots(groups, round + 1, _plan.WaterOrder[round]);
            _rounds[round] = groups;
        }

        /// <summary>
        /// 目前的狀況（實際的持有者、活水之怒與冰牢的位置、隊員位置）。
        /// 繁中服分支（2026-12-19）：位置、存活、是否受指揮、判定延遲先取好放進陣列。走位規劃在最內層的迴圈裡呼叫 Alive 等函式幾十萬次，
        /// 原本每次都讀遊戲記憶體（IsAlive 要鎖兩次實體表、讀血量），使用者的日誌量到一段規劃花 0.9 秒（離線同樣的計算約 0.04 秒），
        /// 期間排程執行緒停住，正在走的人收不到位置封包、立即出發的人也晚出發。
        /// 2026-12-20（第二次審查）：位置、存活、是否受指揮由 PlanAndIssue 先取好傳進來（位置是 TeaP2Data.SyncPositions 的結果，提前規劃時是預測在開始時間的位置）。
        /// </summary>
        private TeaP2Context Context(Vector2[] positions, bool[] alive, bool[] directed)
        {
            var brute = Brute;
            var cruise = Cruise;
            var hasBrute = brute != null && brute.IsActive && !_bruteDown;
            var hasCruise = cruise != null && cruise.IsActive && !_cruiseDown;
            var spectating = IsSpectating;
            var selfLag = Scene.EntityManager.SelfJudgementAdvance;
            var lags = Enumerable.Range(0, 8).Select(slot => !spectating && slot == Self ? selfLag : 0).ToArray();
            return new TeaP2Context(_plan)
            {
                Rounds = _rounds,
                LiquidRage1 = _ragePosition[0],
                LiquidRage2 = _ragePosition[1],
                Prison = _frozen ? _prison : _ragePosition[0],
                BruteJustice = hasBrute ? brute.Pos : BruteJusticeStart,
                CruiseChaserHide = hasCruise ? cruise.Pos : CruiseChaserStart,
                BruteRadius = hasBrute && brute.Entity.HitboxRadius > 0 ? brute.Entity.HitboxRadius : BruteJusticeHitbox,
                CruiseRadius = hasCruise && cruise.Entity.HitboxRadius > 0 ? cruise.Entity.HitboxRadius : CruiseChaserHitbox,
                GuideBrute = hasBrute && directed[MT] && TopEnmity(brute) == Scene.Party[MT],
                GuideCruise = hasCruise && directed[ST] && TopEnmity(cruise) == Scene.Party[ST],
                KickOrigin = _kickOrigin,
                CheckRowPositions = hasCruise,
                Mines = _mines.Length == 2 ? _mines : new[] { MineD3, MineD4 },
                JumpLanding = _jumpLanding,
                Position = slot => positions[slot],
                Alive = slot => slot >= 0 && slot < 8 && alive[slot],
                LiquidRage3 = _ragePosition[2],
                // 沒有照預定消除（例如沒被凍住、大火炎放射沒蓋到）的活水之怒，規劃時當作一直都在。
                RageGone = Enumerable.Range(0, 3).Select(k => _rageActive[k] && Now >= RageGoneAt[k] ? double.MaxValue : RageGoneAt[k]).ToArray(),
                Missiles = _missilePositions.Length == 2 ? _missilePositions : new[] { MissileD3, MissileD4 },
                Motion = _motion,
                Nisi = (int[])_nisi.Clone(),
                NisiUntil = (double[])_nisiUntil.Clone(),
                Directed = slot => slot >= 0 && slot < 8 && directed[slot],
                // 本人操作的角色判定位置有延遲（SimActor.JudgementPosition）；示範模式、重播的替身沒有。
                JudgementLag = slot => slot >= 0 && slot < 8 ? lags[slot] : 0,
            };
        }

        // ── 非判決〔記錄檔〕──

        private void StartNisi()
        {
            if (ResumeAt <= NisiGiven + 1e-6)
                GiveInitialNisi();
            Poll(0.1, TickNisi, "非判決傳遞");
        }

        /// <summary>給起始的 4 人；原定的人已陣亡時改給他的傳遞搭檔〔推論〕（記錄檔第 1 次有人陣亡時由另一組的人拿到）。</summary>
        private void GiveInitialNisi()
        {
            var initial = (int[])_plan.InitialNisi.Clone();
            for (var slot = 0; slot < 8; slot++)
            {
                var letter = initial[slot];
                if (letter < 0)
                    continue;
                var holder = slot;
                if (!IsAlive(slot))
                {
                    var partner = Partner(slot);
                    if (!IsAlive(partner) || _plan.InitialNisi[partner] >= 0)
                        continue;
                    _host.LogSim($"原定拿到非判決{LetterNames[letter]}的 {Roles[slot]} 已陣亡，改給 {Roles[partner]}。");
                    _plan.InitialNisi[partner] = letter;
                    _plan.InitialNisi[slot] = -1;
                    holder = partner;
                }
                GiveNisi(holder, letter, Now + NisiSeconds);
            }
        }

        private void GiveNisi(int slot, int letter, double until)
        {
            if (!IsAlive(slot))
                return;
            _nisi[slot] = letter;
            _nisiUntil[slot] = until;
            Status(slot, NisiStatus[letter], (float)Math.Max(0.1, until - Now), Brute);
            // 繁中服分支（2026-12-19）：首領傷害的持續傷害（沒勾選時不做事）；身上沒有非判決（到期、清除、陣亡）時自動結束。
            StartIncomingDot(slot, "非判決", Brute, NisiHolds);
        }

        /// <summary>
        /// 非判決的複製〔記錄檔〕：持有者與沒有非判決的人靠近時，對方拿到一份新的 36 秒，給出的人保留自己的。
        /// 距離 2 米〔推論〕；身上已有任何字母的人不會再拿到〔推論〕。
        /// 持有不同字母的兩人中心相距 1 米內時皆陣亡，僅非判決使用即時位置。
        /// 規則在 TeaP2Data.StepNisi（單元測試用同一套）。
        /// </summary>
        private bool TickNisi()
        {
            if (_phaseOver)
                return false;
            var now = Now;
            if (now >= StatusesCleared)
                return false;
            var clashes = new List<(int A, int B)>();
            var copies = new List<(int Slot, int From)>();
            StepNisi(_nisi, _nisiUntil, now, slot => IsAlive(slot) ? Scene.Party[slot].Pos : Center, IsAlive, clashes, copies,
                (a, b) => PracticeContact(a, b, now, _nisi, _plan.Judgment, IsSimulated, id => _plannedStages[id]));
            foreach (var (slot, from) in copies)
            {
                var letter = _nisi[slot];
                Status(slot, NisiStatus[letter], (float)NisiSeconds, Brute);
                // 繁中服分支（2026-12-19）：首領傷害的持續傷害（同 GiveNisi）。
                StartIncomingDot(slot, "非判決", Brute, NisiHolds);
                _host.LogSim($"{Roles[slot]} 從 {Roles[from]} 拿到非判決{LetterNames[letter]}。");
            }
            foreach (var (a, b) in clashes)
            {
                var letterA = _nisi[a];
                var letterB = _nisi[b];
                PunishHit(a, "非判決", $"身上是非判決{LetterNames[letterA]}，和身上是非判決{LetterNames[letterB]}的 {Roles[b]} 靠太近（不同字母的非判決碰在一起，兩人都會陣亡）。", Brute, lethal: true);
                PunishHit(b, "非判決", $"身上是非判決{LetterNames[letterB]}，和身上是非判決{LetterNames[letterA]}的 {Roles[a]} 靠太近（不同字母的非判決碰在一起，兩人都會陣亡）。", Brute, lethal: true);
            }
            if (clashes.Count == 0)
                AvoidPlayerOnRoute(now);
            return true;
        }

        private void AvoidPlayerOnRoute(double now)
        {
            var player = Self;
            if (_motion == null || IsSolo || IsSpectating || player < 0 || player >= 8 || Directed(player) || !IsAlive(player))
                return;
            var actual = Scene.Party[player].Pos;
            var elapsed = now - _lastPlayerAt;
            var velocity = elapsed >= 0.04 && elapsed <= 0.3
                ? (actual - _lastPlayerPosition) / (float)elapsed : Vector2.Zero;
            _lastPlayerPosition = actual;
            _lastPlayerAt = now;
            if (velocity.LengthSquared() > 100)
                velocity = Vector2.Zero; // 瞬移、重試，不外推。
            if (velocity.LengthSquared() < 0.25f && Vector2.Distance(actual, _motion.PositionAt(player, now)) <= 0.1f
                && !_motion.IsMoving(player, now))
                return;
            TeaP2Context context = null;
            for (var slot = 0; slot < 8; slot++)
            {
                if (_nisi[slot] == _nisi[player] || !_motion.IsMoving(slot, now))
                    continue;
                var stage = _plannedStages.LastOrDefault(s => s != null && s.Targets.ContainsKey(slot) && s.DepartOf(slot) <= now);
                if (stage == null)
                    continue;
                if (context == null)
                {
                    var positions = Enumerable.Range(0, 8).Select(i => IsActiveSlot(i) ? Scene.Party[i].Pos : Center).ToArray();
                    context = Context(positions, Enumerable.Range(0, 8).Select(IsAlive).ToArray(), Enumerable.Range(0, 8).Select(Directed).ToArray());
                }
                var route = AvoidPlayer(context, stage, slot, player, now, velocity);
                if (route == null)
                    continue;
                var target = route[route.Count - 1];
                route.RemoveAt(route.Count - 1);
                MoveVia(slot, target, route, CommandArrive(stage, slot, Now, EmbedDuration), EmbedDuration);
                _host.LogVerbose($"走位「{stage.Name}」：{Roles[slot]} 改道避開練習者 {Roles[player]} 的非判決接觸。");
            }
        }

        private void GiveJudgments()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                _judgment[slot] = -1;
                if (!IsAlive(slot))
                    continue;
                var letter = _plan.Judgment[slot];
                _judgment[slot] = letter;
                // 〔記錄檔〕判決在終審閉庭之後（+133.23）清除；弱化狀態 3 是 9999 秒。
                Status(slot, JudgmentStatus[letter], (float)(StatusesCleared - Now), Brute);
                Status(slot, StatusId.終審弱化狀態3, 9999, Brute);
            }
        }

        // ── 水、雷壓縮與活水之怒〔記錄檔〕──

        private void StartCompressions()
        {
            if (ResumeAt <= CompressionGiven + 1e-6)
            {
                // 〔推論〕水給隨機一名補師、雷給隨機一名 DPS（6 次都是這樣）；原定的人已陣亡時改選。
                var water = RetargetIfDead(_plan.WaterStart, IsHealer);
                if (water < 0)
                    water = RetargetIfDead(_plan.WaterStart, slot => !IsTank(slot));
                var thunder = RetargetIfDead(_plan.ThunderStart, slot => IsDps(slot) && slot != water);
                if (thunder < 0)
                    thunder = RetargetIfDead(_plan.ThunderStart, slot => !IsTank(slot) && slot != water);
                GiveCompression(water, true, CompressionBurst[0]);
                GiveCompression(thunder, false, CompressionBurst[0]);
            }
            Poll(0.1, CheckCompressionHolders, "壓縮持有者");
        }

        private void GiveCompression(int slot, bool water, double until)
        {
            if (slot < 0 || !IsAlive(slot))
                return;
            if (water)
                _water = slot;
            else
                _thunder = slot;
            Status(slot, water ? StatusId.水屬性壓縮 : StatusId.雷屬性壓縮, (float)Math.Max(0.1, until - Now), Brute);
            Icon(slot, water ? WaterIcon : ThunderIcon);
        }

        /// <summary>
        /// 持有者陣亡〔記錄檔〕第 1、2、7 次：壓縮在狀態消失後約 0.1 秒提前引爆，變成懲戒波／懲戒雷（全場＋傷害降低 180 秒）。
        /// 之後這一條就不再傳下去〔推論〕。
        /// </summary>
        private bool CheckCompressionHolders()
        {
            if (_phaseOver || Now >= StatusesCleared)
                return false;
            if (_water >= 0 && !IsAlive(_water))
            {
                var holder = _water;
                _water = -1;
                ScheduleAtOrNow(Now + 0.1, () => CompressionPenalty(true, holder), "懲戒波");
            }
            if (_thunder >= 0 && !IsAlive(_thunder))
            {
                var holder = _thunder;
                _thunder = -1;
                ScheduleAtOrNow(Now + 0.1, () => CompressionPenalty(false, holder), "懲戒雷");
            }
            return true;
        }

        private void CompressionPenalty(bool water, int holder)
        {
            if (_phaseOver)
                return;
            var name = water ? "懲戒波" : "懲戒雷";
            Report(MechanicError.Rule(name, new[] { holder }, $"{(water ? "水" : "雷")}屬性壓縮的持有者陣亡，壓縮提前引爆（全場傷害＋傷害降低）。"));
            var hit = AliveSlots.ToArray();
            var helper = Helper(HelperPenalty, Center);
            helper.ExecuteActionEffect(water ? ActionId.懲戒波 : ActionId.懲戒雷, helper, null, Actors(hit));
            PenaltyRaidwide(hit, Brute);
        }

        /// <summary>
        /// 分攤只有持有者一人吃（繁中服分支，2026-12-18，使用者決定照攻略）：〔攻略：灰機〕壓縮只有一人處理時發動懲戒波／懲戒雷
        /// （全場約 3.5 萬＋3 分鐘傷害降低）。持有者陣亡（規則 3）〔推論〕：灰機寫水分攤 2 人時每人約 4 萬，一人吃推估約 8 萬，
        /// 再加懲戒波，遠超過 7.3 的血量（非坦克約 3 萬、坦克約 4.6 萬〔FF Logs〕）；雷一人吃的傷害攻略沒寫，比照水。
        /// 和攻略不同：灰機、CGW 寫一人吃時原持有者繼續拿壓縮；這裡持有者陣亡，所以這一條不再傳下去。
        /// </summary>
        private void SoloCompression(bool water, int holder)
        {
            if (_phaseOver)
                return;
            var name = water ? "懲戒波" : "懲戒雷";
            var element = water ? "水" : "雷";
            Report(MechanicError.Rule(name, new[] { holder }, $"{element}屬性壓縮只有持有者一人處理，發動{name}（全場傷害＋傷害降低）。")
                .WithAttribution(new[] { holder }));
            Kill(new[] { holder });
            var hit = AliveSlots.ToArray();
            var helper = Helper(HelperPenalty, Center);
            helper.ExecuteActionEffect(water ? ActionId.懲戒波 : ActionId.懲戒雷, helper, null, Actors(hit));
            PenaltyRaidwide(hit, Brute);
        }

        /// <summary>
        /// 水、雷壓縮引爆〔記錄檔〕：水是以持有者為中心的分攤（半徑 8，至少 3 人〔推論〕）、雷是恰好 2 人的分攤〔BossMod〕。
        /// 被打到的人身上有同屬性的耐性大幅降低就陣亡；持有者之後拿到耐性大幅降低 31 秒；
        /// 0.63 秒後活水之怒出現在水持有者引爆時的位置，0.67 秒後新的壓縮給這次分攤裡離持有者最近的人〔自訂，記錄檔 11 次中 8 次符合〕。
        /// </summary>
        private void Burst(int round)
        {
            var groups = _rounds[round] ?? PlannedWaterThunder(_plan)[round];
            var water = _water;
            var thunder = _thunder;
            _roundWater[round] = water;
            _water = _thunder = -1;
            var nextUntil = round < 2 ? CompressionBurst[round + 1] : Now + NextCompressionDelay + CompressionSeconds;
            if (water >= 0 && IsAlive(water))
            {
                ClearStatus(water, StatusId.水屬性壓縮);
                var position = PartyPosition(water);
                var expected = groups.Water.Contains(water) ? groups.Water : new[] { water };
                var mechanic = Stack("衝擊波", ActionId.衝擊波, water, WaterMinimum, expected, ActionArea.Circle(CompressionRadius), HelperWater);
                mechanic.Resolved = result => AfterStack(water, true, expected, result, nextUntil);
                Run(mechanic);
                ScheduleAtOrNow(Now + LiquidRageDelay, () =>
                {
                    if (!_phaseOver)
                        SpawnRage(round, position, Now);
                }, $"活水之怒{"①②③"[round]}出現");
            }
            if (thunder >= 0 && IsAlive(thunder))
            {
                ClearStatus(thunder, StatusId.雷屬性壓縮);
                var expected = groups.Thunder.Contains(thunder) ? groups.Thunder : new[] { thunder };
                var mechanic = Stack("衝擊雷", ActionId.衝擊雷, thunder, ThunderPlayers, expected, ActionArea.Circle(CompressionRadius), HelperThunder);
                mechanic.Resolved = result => AfterStack(thunder, false, expected, result, nextUntil);
                Run(mechanic);
            }
        }

        private void AfterStack(int holder, bool water, int[] expected, CheckResult result, double nextUntil)
        {
            var name = water ? "衝擊波" : "衝擊雷";
            var element = water ? "水" : "雷";
            var resistance = water ? StatusId.水屬性耐性大幅降低_860 : StatusId.雷屬性耐性大幅降低;
            var hit = result.Participants.Select(member => member.Slot).ToArray();
            if (hit.Length == 1 && hit[0] == holder)
            {
                ScheduleAtOrNow(Now + 0.1, () => SoloCompression(water, holder), water ? "懲戒波（一人處理）" : "懲戒雷（一人處理）");
                return;
            }
            // 繁中服分支（2026-12-19）：首領傷害。記下判定前還活著的人與這一下被處罰的人（下面的處罰都經過 Punish，處罰本身不變），
            // 分攤成功時沒被處罰的人扣這一招的傷害（見下方 IncomingAfterJudged）。
            var present = hit.Where(IsAlive).ToArray();
            var punished = new HashSet<int>();
            void Punish(int slot, string reason, bool lethal = false)
            {
                punished.Add(slot);
                PunishHit(slot, name, reason, Brute, lethal);
            }
            // 繁中服分支（2026-12-19，稽核）：水分攤只有 2 人時每人約 4 萬〔攻略：灰機〕，超過非坦克的血量（約 2.9 萬〔FF Logs〕），非坦克即死（規則 3）；
            // 坦克（約 4.6 萬）照人數不足的失敗處理（Report）。
            if (water && hit.Length > 1 && hit.Length < WaterMinimum)
                foreach (var slot in hit.Where(slot => !IsTank(slot)))
                    Punish(slot, FormattableString.Invariant($"水分攤只有 {hit.Length} 人，每人約 4 萬，超過非坦克的血量。"), lethal: true);
            foreach (var slot in hit)
                if (HasStatus(slot, resistance))
                    Punish(slot, $"身上有{element}屬性耐性大幅降低又吃到{name}。", lethal: true);
                // 審查修正（2026-12-16）：規則 2，身上還有易傷又被打到就陣亡（分攤的人也一樣）。
                // 人數不足時（!Success）失敗處理（Report）已經依「被打到之前」的易傷處罰過：原本有易傷的陣亡、其他人附加易傷。
                // 這裡不再判，否則剛附加的易傷會讓同一下再判一次陣亡（2026-12-16 使用者回報：衝擊波只有 2 人時 D2、D4 直接陣亡）。
                else if (result.Success && HasVulnerability(slot))
                    Punish(slot, $"身上還有易傷又吃到{name}。", lethal: true);
            if (!water && hit.Length > ThunderPlayers)
            {
                // 〔推論〕雷分攤恰好 2 人〔BossMod〕；多出來的人照被機制打到處罰。
                var extras = hit.Where(slot => !expected.Contains(slot)).ToArray();
                if (extras.Length == 0)
                    extras = hit.Skip(ThunderPlayers).ToArray();
                foreach (var slot in extras)
                    Punish(slot, "雷分攤只能 2 人，多出來的人被波及。");
            }
            // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。人數不足（!Success）時失敗處理已經處罰全部的人，不另外扣。
            // 〔FF Logs〕衝擊波、衝擊雷的來源是看不見的輔助角色（source 不給，讀主要首領殘暴正義號身上的）；衝擊波是分攤（資料是一人單吃的量，
            // 照判定前在圈內的人數分）、衝擊雷是每人的量。在持有者拿到耐性大幅降低之前結算（這一招自己給的狀態不影響這一招）。
            if (result.Success)
                IncomingAfterJudged(present, slot => !punished.Contains(slot), water ? ActionId.衝擊波 : ActionId.衝擊雷, null, shared: water,
                    planned: water ? expected : null);
            Status(holder, resistance, (float)ResistanceDownSeconds, Brute);
            var next = Nearest(holder, hit.Where(IsAlive), PartyPosition);
            if (next < 0)
            {
                _host.LogSim($"{name}沒有其他人被打到，{element}屬性壓縮不再傳下去。");
                return;
            }
            ScheduleAtOrNow(Now + NextCompressionDelay, () =>
            {
                if (!_phaseOver && Now < StatusesCleared)
                    GiveCompression(next, water, nextUntil);
            }, $"{element}屬性壓縮傳給下一位");
        }

        private void SpawnRage(int round, Vector2 position, double spawnTime)
        {
            _rageActive[round] = true;
            _ragePosition[round] = position;
            _rageArmedAt[round] = spawnTime + DrainArmDelay;
            var rage = Actor(RageKeys[round]);
            Scene.Reveal(rage, position, HeadingTo(position, Center));
            Poll(0.2, () => DrainTick(round), $"活水之怒{"①②③"[round]}：吸取");
        }

        private void RemoveRage(int round)
        {
            if (!_rageActive[round])
                return;
            _rageActive[round] = false;
            var rage = Actor(RageKeys[round]);
            Untether(rage);
            HideBoss(rage);
        }

        /// <summary>
        /// 活水之怒的吸取〔記錄檔〕第 7 次：出現後約 3.9 秒連線到 8 米〔BossMod〕內最近的人，約 1 秒後吸取（145,120，必死）。
        /// 吸取後再等 3.9 秒才會再找下一個人〔推論〕。
        /// </summary>
        private bool DrainTick(int round)
        {
            var rage = Actor(RageKeys[round]);
            if (_phaseOver || !_rageActive[round] || rage == null || !rage.IsActive)
                return false;
            if (Now < _rageArmedAt[round])
                return true;
            var center = _ragePosition[round];
            var target = AliveSlots
                .Select(slot => (Slot: slot, Distance: Vector2.Distance(PartyPosition(slot), center)))
                .Where(pair => pair.Distance <= DrainRadius)
                .OrderBy(pair => pair.Distance)
                .Select(pair => pair.Slot)
                .DefaultIfEmpty(-1).First();
            if (target < 0)
                return true;
            _rageArmedAt[round] = Now + DrainHitDelay + DrainArmDelay;
            Tether(rage, Scene.Party[target], DrainTether);
            ScheduleAtOrNow(Now + DrainHitDelay, () =>
            {
                Untether(rage);
                if (_phaseOver || !_rageActive[round] || !IsAlive(target))
                    return;
                rage.ExecuteActionEffect(ActionId.排水, Scene.Party[target], null, new[] { Scene.Party[target] });
                PunishHit(target, "活水之怒的吸取", "離活水之怒 8 米內，被連線吸取。", rage, lethal: true);
            }, "活水之怒：吸取");
            return true;
        }

        // ── 雷射戰輪、鷹式破壞砲、光子砲、迴旋碎踢 ──

        private void ShowChakrams()
        {
            for (var i = 0; i < 2; i++)
                Scene.Reveal(Actor(ChakramKeys[i]), ChakramPosition(_plan.Chakrams, i), ChakramHeading(_plan.Chakrams, i, _plan.ChakramJitter[i]));
        }

        private void CastChakrams()
        {
            for (var i = 0; i < 2; i++)
                CastFrom(Actor(ChakramKeys[i]), ActionId.雷射戰輪, ChakramCastTime, ChakramHeading(_plan.Chakrams, i, _plan.ChakramJitter[i]));
        }

        /// <summary>
        /// 雷射戰輪〔遊戲資料〕從戰輪沿面向的長方形，長 73、寬 6（〔BossMod〕）。記錄檔 0 人命中。
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：打到就陣亡（規則 3）。〔攻略：灰機〕約 9 萬並擊退，CGW 寫致死；
        /// 7.3 非坦克約 3 萬血、坦克約 4.6 萬血〔FF Logs〕，FF Logs 7.3 的戰報 102 次有人被它打死，95 次只死一人。
        /// </summary>
        private void ResolveChakrams()
        {
            for (var i = 0; i < 2; i++)
            {
                var chakram = Actor(ChakramKeys[i]);
                if (chakram == null || !chakram.IsActive)
                    continue;
                var origin = ChakramPosition(_plan.Chakrams, i);
                var heading = ChakramHeading(_plan.Chakrams, i, _plan.ChakramJitter[i]);
                var hits = Inside(position => InRectangle(origin, heading, ChakramLength, ChakramHalfWidth, position));
                chakram.ExecuteActionEffect(ActionId.雷射戰輪, chakram, heading, Actors(hits));
                PunishAll(hits, "雷射戰輪", "站在雷射戰輪的直線上（約 9 萬，遠超過血量）。", chakram, lethal: true);
            }
        }

        private void HideChakrams()
        {
            foreach (var key in ChakramKeys)
                HideBoss(Actor(key));
        }

        /// <summary>鷹式破壞砲〔記錄檔〕：落在讀條開始時每個人的位置，半徑 10。</summary>
        private void CastHawks()
        {
            _hawkTargets = AliveSlots.Select(PartyPosition).Take(8).ToArray();
            for (var i = 0; i < _hawkTargets.Length; i++)
                CastFrom(Helper(HelperHawk + i, _hawkTargets[i]), ActionId.鷹式破壞砲_4831, HawkCastTime, ground: _hawkTargets[i]);
        }

        private void ResolveHawks()
        {
            var count = new int[8];
            for (var i = 0; i < _hawkTargets.Length; i++)
            {
                var center = _hawkTargets[i];
                var hits = Inside(position => Vector2.Distance(position, center) <= HawkRadius);
                Scene.PointEffect(HelperHawk + i, ActionId.鷹式破壞砲_4831, center, 0, Actors(hits));
                foreach (var slot in hits)
                    count[slot]++;
            }
            for (var slot = 0; slot < 8; slot++)
                if (count[slot] > 0)
                    // 被打到就死〔攻略：灰機、CGW〕。繁中服分支（2026-12-19）：原本只給易傷，稽核後改成即死（和 P1 的鷹式破壞砲一致）。
                    PunishHit(slot, "鷹式破壞砲", count[slot] > 1 ? $"站在 {count[slot]} 個鷹式破壞砲的範圍內。" : "站在鷹式破壞砲的範圍內。", Cruise, lethal: true);
        }

        /// <summary>光子砲〔記錄檔〕：把目標的血量變成 1（不會致死）。①打全員；②只打兩隻首領各自的一仇（MT、ST）。</summary>
        private void Photon(bool tanksOnly)
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            var targets = tanksOnly
                ? new[] { TopEnmity(Brute), TopEnmity(cruise) }.Where(actor => actor != null).Distinct().Select(SlotOf).Where(slot => slot >= 0).ToArray()
                : AliveSlots.ToArray();
            for (var i = 0; i < targets.Length; i++)
            {
                var target = Scene.Party[targets[i]];
                Helper(HelperHawk + i, cruise.Pos).ExecuteActionEffect(ActionId.光子砲_4837, target, null, new[] { target });
            }
            SetHpToOne(targets);
            // 繁中服分支（2026-12-19）：首領傷害實際在跑時不自動補滿，由假隊友照紀錄的治療（紀錄裡光子砲之後馬上補血、上護盾）補回來；
            // 假隊友的治療也會補練習者那一格，不代放的只有紀錄裡練習者那個位置自己放的治療（IncomingPlan.HealFactor；示範模式由替身照放）。
            // 光子砲本身不在首領傷害的資料裡（模擬照舊把血量變成 1，不經過護盾：〔FF Logs〕15 場 150 次都沒有被吸收）。沒勾選時照舊。
            // 審查修正（2026-12-19）：看 IncomingRunning（以前看 IncomingActive）。首領傷害開啟失敗時 IncomingMode 仍是 true，但計畫的治療不會放，
            // 以前全隊會一直停在 1 血；現在照舊 2.5 秒後補滿。日誌的說法也改正（以前寫「你那一格要自己補」）。
            if (IncomingRunning)
            {
                _host.LogSim(IsDemo
                    ? "【首領傷害】光子砲把血量變成 1，不自動補滿：假隊友與替身照紀錄補回來。"
                    : "【首領傷害】光子砲把血量變成 1，不自動補滿：假隊友照紀錄補回來（也會補你那一格）；紀錄裡你那個位置自己放的治療不代放，練補師時你那一份要自己補。");
                return;
            }
            ScheduleAtOrNow(Now + PhotonHealDelay, () => HealToFull(targets), "光子砲之後補滿血量（代替補師）");
        }

        /// <summary>迴旋碎踢〔記錄檔〕：讀條開始時朝一仇（ST）鎖定方向，正面扇形半徑 5＋目標圈、90 度〔BossMod〕。</summary>
        private void CastSpinKick()
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            var target = TopEnmity(cruise);
            _kickOrigin = cruise.Pos;
            _spinKickHeading = target == null ? cruise.Entity.Heading : HeadingTo(_kickOrigin.Value, target.Pos);
            cruise.FollowTopEnmity = EnmityFollowMode.Disabled;
            cruise.FaceNetwork(_spinKickHeading);
            CastFrom(cruise, ActionId.迴旋碎踢, SpinKickCastTime, _spinKickHeading);
        }

        private void ResolveSpinKick()
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            var origin = cruise.Pos;
            var reach = cruise.Entity.HitboxRadius > 0 ? 5 + cruise.Entity.HitboxRadius : SpinKickRadius;
            var heading = _spinKickHeading;
            var hits = Inside(position => InCone(origin, heading, reach, SpinKickAngle, position));
            cruise.ExecuteActionEffect(ActionId.迴旋碎踢, cruise, heading, Actors(hits));
            // 被打到會死〔攻略：CGW〕。記錄檔與 FF Logs 15 場都沒有人被打到，傷害不明。
            // 繁中服分支（2026-12-19）：原本只給易傷，稽核後改成即死。
            PunishAll(hits, "迴旋碎踢", "站在巡航驅逐者的正面（迴旋碎踢）。", cruise, lethal: true);
            ResumePursuit(cruise, _cruiseDown);
        }

        // ── 飛彈齊發：大地飛彈、隱形地雷、計數、寒冰飛彈 ──

        /// <summary>大地飛彈〔記錄檔〕：打離殘暴正義號最遠的兩人（記錄檔一律是 D3、D4），地面圓形半徑 5。</summary>
        private void CastEarthMissiles()
        {
            var brute = Brute;
            if (_bruteDown || brute == null)
                return;
            var origin = brute.Pos;
            _missileTargets = AliveSlots.OrderByDescending(slot => Vector2.Distance(PartyPosition(slot), origin)).Take(2).ToArray();
            _missilePositions = _missileTargets.Select(PartyPosition).ToArray();
            for (var i = 0; i < _missilePositions.Length; i++)
                CastFrom(Helper(HelperEarthMissile + i, _missilePositions[i]), ActionId.大地飛彈, EarthMissileCastTime, ground: _missilePositions[i]);
        }

        private void ResolveEarthMissiles()
        {
            for (var i = 0; i < _missilePositions.Length; i++)
            {
                var center = _missilePositions[i];
                var hits = Inside(position => Vector2.Distance(position, center) <= EarthMissileRadius);
                Scene.PointEffect(HelperEarthMissile + i, ActionId.大地飛彈, center, 0, Actors(hits));
                PunishAll(hits, "大地飛彈", "站在大地飛彈的落點。", Brute);
            }
        }

        /// <summary>隱形地雷〔記錄檔〕：放在大地飛彈兩個目標當時的位置（+61.68），+64.68 設置完成。</summary>
        private void CastMines()
        {
            _mines = _missileTargets.Select(PartyPosition).ToArray();
            _mineStepped = new bool[_mines.Length];
            _mineMarkers = _mines.Select(_ => new object()).ToArray();
            for (var i = 0; i < _mines.Length; i++)
                CastFrom(Helper(HelperMine + i, _mines[i]), ActionId.隱形地雷散佈, MineCastTime, ground: _mines[i]);
        }

        /// <summary>地雷在遊戲裡看不見；練習時在本機畫出踩雷的範圍〔自訂〕。</summary>
        private void ArmMines()
        {
            for (var i = 0; i < _mines.Length; i++)
                GroundMarker(_mines[i], MineTriggerRadius, MinesDetonate - Now, _mineMarkers[i], new Vector4(1f, 0.5f, 0.1f, 0.6f));
            Poll(0.1, MineTick, "地雷");
        }

        /// <summary>
        /// 踩地雷〔記錄檔〕第 6 次 ST 踩兩顆（傷害被盾吸收）。踩雷距離 3 米〔推論〕；
        /// 非坦克踩到照被機制打到處罰〔推論，打法由坦克踩〕；坦克身上有易傷時陣亡（規則 2）。
        /// </summary>
        private bool MineTick()
        {
            if (_phaseOver || Now >= MinesDetonate)
                return false;
            for (var i = 0; i < _mines.Length; i++)
            {
                if (_mineStepped[i])
                    continue;
                var center = _mines[i];
                var steppers = Inside(position => Vector2.Distance(position, center) <= MineTriggerRadius);
                if (steppers.Length == 0)
                    continue;
                _mineStepped[i] = true;
                RemoveMarkers(_mineMarkers[i]);
                Scene.PointEffect(HelperMine + i, ActionId.地雷爆炸, center, 0, Actors(steppers));
                // 繁中服分支（2026-12-19）：首領傷害。沒有失誤的坦克（下面三種處罰都不符合的）扣地雷爆炸的傷害；要在處罰之前判斷（處罰會附加易傷）。
                var mineOk = steppers.Where(slot => IsTank(slot) && !HasStatus(slot, StatusId.雷屬性耐性大幅降低) && !HasVulnerability(slot)).ToArray();
                // 繁中服分支（2026-12-19，稽核）：〔FF Logs〕地雷爆炸未減傷約 3.4 萬，超過非坦克的血量（約 2.9 萬），非坦克踩到即死（規則 3）；
                // 地雷是雷屬性〔攻略：MR、CGW〕，坦克身上有雷屬性耐性大幅降低時也即死（同分攤的規則）。
                foreach (var slot in steppers)
                {
                    if (!IsTank(slot))
                        PunishHit(slot, "地雷爆炸", "非坦克踩到地雷（約 3.4 萬，超過非坦克的血量）。", Brute, lethal: true);
                    else if (HasStatus(slot, StatusId.雷屬性耐性大幅降低))
                        PunishHit(slot, "地雷爆炸", "身上有雷屬性耐性大幅降低又踩到地雷。", Brute, lethal: true);
                    else if (HasVulnerability(slot))
                        PunishHit(slot, "地雷爆炸", "坦克身上還有易傷又踩到地雷。", Brute);
                }
                // 〔FF Logs〕來源是看不見的輔助角色（source 不給，讀主要首領殘暴正義號身上的）；15 場都是坦克踩，每人的量。沒勾選時不做事。
                IncomingAfterJudged(steppers, mineOk.Contains, ActionId.地雷爆炸, null);
            }
            return _mineStepped.Any(stepped => !stepped);
        }

        /// <summary>沒有人踩的地雷〔記錄檔〕第 2 次 +73.92 地雷大爆炸：全場傷害＋傷害降低 180 秒。</summary>
        private void DetonateMines()
        {
            var left = Enumerable.Range(0, _mines.Length).Where(i => !_mineStepped[i]).ToArray();
            foreach (var marker in _mineMarkers)
                RemoveMarkers(marker);
            if (left.Length == 0 || _phaseOver)
                return;
            foreach (var i in left)
                _mineStepped[i] = true;
            Report(MechanicError.Rule("地雷大爆炸", Array.Empty<int>(), $"有 {left.Length} 顆地雷沒有人踩，全場傷害＋傷害降低。"));
            var hit = AliveSlots.ToArray();
            foreach (var i in left)
                Scene.PointEffect(HelperMine + i, ActionId.地雷大爆炸, _mines[i], 0, Actors(hit));
            PenaltyRaidwide(hit, Brute);
        }

        /// <summary>寒冰飛彈給一名坦克、計數給兩名 DPS〔記錄檔〕（各自隨機〔推論〕）；原定的人已陣亡時改選。</summary>
        private void GiveIceAndEnumeration()
        {
            var ice = RetargetIfDead(_plan.IceTank, IsTank);
            _plan.IceTank = ice;
            if (ice >= 0)
                Icon(ice, IceIcon);
            for (var i = 0; i < 2; i++)
            {
                var other = _plan.Enumeration[1 - i];
                var marked = RetargetIfDead(_plan.Enumeration[i], slot => IsDps(slot) && slot != other);
                _plan.Enumeration[i] = marked;
                if (marked >= 0)
                    Icon(marked, EnumerationIcon);
            }
        }

        /// <summary>
        /// 計數〔記錄檔〕：以頭標的人為中心半徑 5，恰好 3 人；不是 3 人時圈內全員陣亡（第 7 次 2 人時 9,999,999）。
        /// 寒冰飛彈：以目標為中心半徑 6；離活水之怒① 10 米內〔推論〕才會把它凍成冰牢。
        /// </summary>
        private void ResolveEnumerationAndIce()
        {
            EnumerationGroups(_plan.Enumeration[0], _plan.Enumeration[1], out var north, out var south);
            // 繁中服分支（2026-12-18）：〔攻略：灰機〕同一人同時在兩個圈裡，兩個圈內的人全部即死。
            var overlapped = EnumerationOverlap(_plan.Enumeration, PartyPosition);
            for (var i = 0; i < 2 && !overlapped; i++)
            {
                var marked = _plan.Enumeration[i];
                if (marked < 0 || !IsAlive(marked))
                    continue;
                var group = NorthGroup(north).Contains(marked) ? NorthGroup(north) : SouthGroup(south);
                var helper = HelperEnumeration + i;
                var mechanic = new AreaCheck("計數", ActionArea.Circle(EnumerationRadius), marked)
                {
                    RequiredPlayers = EnumerationPlayers,
                    FailureSeverity = MechanicFailureSeverity.Fatal,
                };
                mechanic.Visual = result =>
                {
                    Scene.TargetEffect(ActionId.計數, marked, result.HitActors, helper);
                    // 審查修正（2026-12-16）：規則 2，人數對了也一樣，身上還有易傷的人陣亡（人數不對時由 Failed 處理）。
                    if (result.Success)
                        foreach (var slot in result.Participants.Select(member => member.Slot).Where(HasVulnerability).ToArray())
                            PunishHit(slot, "計數", "身上還有易傷又吃到計數。", Brute, lethal: true);
                };
                mechanic.Failed = result => Report(result.DescribeFailure("計數", group, marked)
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result);
                Run(mechanic);
            }

            _freezeOk = false;
            var ice = _plan.IceTank;
            if (ice < 0 || !IsAlive(ice))
                return;
            var center = PartyPosition(ice);
            var others = Inside(position => Vector2.Distance(position, center) <= IceMissileRadius).Where(slot => slot != ice).ToArray();
            Scene.TargetEffect(ActionId.寒冰飛彈, ice, Actors(new[] { ice }.Concat(others)), HelperIce);
            PunishAll(others, "寒冰飛彈", "站在寒冰飛彈的範圍內。", Brute);
            var iceVulnerable = HasVulnerability(ice);
            if (iceVulnerable)
                PunishHit(ice, "寒冰飛彈", "身上還有易傷又吃到寒冰飛彈。", Brute);
            // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。目標（坦克）沒有易傷時扣寒冰飛彈的傷害；被波及的人照上面處罰、不另外扣。
            // 〔FF Logs〕來源是看不見的輔助角色（source 不給，讀主要首領殘暴正義號身上的）。
            IncomingAfterJudged(new[] { ice }, slot => !iceVulnerable, ActionId.寒冰飛彈, null);
            if (!_rageActive[0])
                return;
            var distance = Vector2.Distance(center, _ragePosition[0]);
            _freezeOk = distance <= FreezeRadius;
            if (!_freezeOk)
                Report(MechanicError.Rule("寒冰飛彈", new[] { ice }, FormattableString.Invariant(
                    $"離活水之怒① {distance:0.0} 米，超過 10 米，沒有凍成冰牢（之後的螺旋槳強風無處可躲）。")).WithAttribution(new[] { ice }));
        }

        /// <summary>
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：〔攻略：灰機〕同一人同時在兩個計數的圈裡，兩個圈內的人全部即死。
        /// 有重疊時播放演出並處死，回傳 true（不再做一般的人數判定）。
        /// </summary>
        private bool EnumerationOverlap(int[] marked, Func<int, Vector2> position)
        {
            if (marked.Length < 2 || marked.Any(slot => slot < 0 || !IsAlive(slot)))
                return false;
            var rings = marked.Select(owner =>
            {
                var center = position(owner);
                return Inside(point => Vector2.Distance(point, center) <= EnumerationRadius);
            }).ToArray();
            var both = rings[0].Intersect(rings[1]).ToArray();
            if (both.Length == 0)
                return false;
            for (var i = 0; i < 2; i++)
                Scene.TargetEffect(ActionId.計數, marked[i], Actors(rings[i]), HelperEnumeration + i);
            Report(MechanicError.Rule("計數", both, $"{string.Join("、", both.Select(slot => Roles[slot]))} 同時在兩個計數的圈裡，兩個圈內的人全部陣亡。")
                .WithAttribution(both));
            Kill(rings[0].Union(rings[1]));
            return true;
        }

        private void FreezeRage()
        {
            if (!_freezeOk || !_rageActive[0])
                return;
            _prison = _ragePosition[0];
            RemoveRage(0);
            _frozen = true;
            Scene.Reveal(Actor(PrisonKey), _prison, 0);
        }

        // ── 最終審判模式：限制器減檔、大火炎放射、電漿護盾 ──

        private void CastLimiterCut()
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            // 〔記錄檔〕巡航驅逐者面向北（−3.04），電漿護盾出現在正面 4.27 米。
            cruise.FollowTopEnmity = EnmityFollowMode.Disabled;
            cruise.FaceNetwork(LimiterCutHeading);
            CastFrom(cruise, ActionId.限制器減檔_4833, LimiterCutCastTime, LimiterCutHeading);
        }

        /// <summary>
        /// 大火炎放射〔記錄檔〕：朝殘暴正義號的目標（MT）的扇形，射程 100、90 度〔BossMod〕。目標得到火屬性耐性大幅降低 5.96 秒；
        /// 非坦克是目標時陣亡（規則 3）；扇形裡的其他人照被機制打到處罰〔推論〕。扇形蓋到活水之怒②時把它消除。
        /// </summary>
        private void StartFlamethrower()
        {
            FixedCast(Brute, _bruteDown, ActionId.大火炎放射_4845, FlamethrowerCastTime);
            if (!_ownsPursuit || _bruteDown || !_rageActive[1] || !Directed(MT) || !IsAlive(MT))
                return;
            var alive = Enumerable.Range(0, 8).Select(IsAlive).ToArray();
            var actual = Enumerable.Range(0, 8).Select(slot => alive[slot] ? Scene.Party[slot].Pos : Center).ToArray();
            var context = Context(actual, alive, Enumerable.Range(0, 8).Select(Directed).ToArray());
            context.Motion = null;
            var adjust = AdjustFlameAtCast(context);
            if (adjust.HasValue)
                MoveVia(MT, adjust.Value, null, FlamethrowerEffect - 0.5, EmbedDuration);
        }

        private void ResolveFlamethrower()
        {
            var brute = Brute;
            _flameClearsRage = false;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var target = TopEnmity(brute);
            if (target == null)
                return;
            var targetSlot = SlotOf(target);
            var origin = brute.Pos;
            var heading = HeadingTo(origin, target.Pos);
            var hits = Inside(position => InCone(origin, heading, FlamethrowerRadius, FlamethrowerAngle, position));
            brute.ExecuteActionEffect(ActionId.大火炎放射_4846, target, heading, Actors(hits));
            // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。目標是坦克、沒有易傷時扣大火炎放射的傷害（下面的成功分支），
            // 在處罰與火屬性耐性大幅降低之前結算（這一招自己給的狀態不影響這一招）；扇形裡的其他人照下面處罰、不另外扣。
            var targetOk = targetSlot >= 0 && IsTank(targetSlot) && !HasVulnerability(targetSlot);
            IncomingAfterJudged(hits, slot => slot == targetSlot && targetOk, ActionId.大火炎放射_4846, brute);
            foreach (var slot in hits)
            {
                if (slot != targetSlot)
                    PunishHit(slot, "大火炎放射", "站在大火炎放射的扇形裡（只能有殘暴正義號的目標）。", brute);
                else if (!IsTank(slot))
                    PunishHit(slot, "大火炎放射", "非坦克吃到大火炎放射。", brute, lethal: true);
                else if (HasVulnerability(slot))
                    PunishHit(slot, "大火炎放射", "坦克身上還有易傷又吃到大火炎放射。", brute);
                else
                    Status(slot, StatusId.火屬性耐性大幅降低, (float)FireResistanceSeconds, brute);
            }
            if (!_rageActive[1])
                return;
            _flameClearsRage = InCone(origin, heading, FlamethrowerRadius, FlamethrowerAngle, _ragePosition[1]);
            if (!_flameClearsRage)
                Report(MechanicError.Rule("大火炎放射", targetSlot >= 0 ? new[] { targetSlot } : Array.Empty<int>(),
                    "大火炎放射沒有蓋到活水之怒②，它會留在場上（之後靠近會被吸取）。"));
        }

        private void ShowShield()
        {
            if (_flameClearsRage)
                RemoveRage(1);
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            // 〔記錄檔〕電漿護盾在巡航驅逐者正面 4.27 米，面向 −3.07（北），可以選中。
            var position = cruise.Pos + Forward(LimiterCutHeading) * ShieldDistance;
            ShowBoss(Actor(ShieldKey), position, ShieldHeading, targetable: true);
        }

        /// <summary>電漿護盾〔記錄檔〕+92.28～92.46 被 D1、D4 從北側打破；模擬照記錄檔的時間自動打破〔自訂〕。</summary>
        private void BreakShield()
        {
            var shield = Actor(ShieldKey);
            if (shield == null || !shield.IsActive)
                return;
            shield.SetTargetable(false);
            Scene.PlayDeath(shield);
        }

        private void EndInvincible()
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            cruise.RemoveStatus(StatusId.無敵);
            ResumePursuit(cruise, _cruiseDown);
        }

        // ── 第二次審判：螺旋槳強風、終審閉庭 ──

        /// <summary>螺旋槳強風〔記錄檔〕：全場，躲在冰牢後面（從巡航驅逐者看過去被冰牢擋住）才不會被打到；被打到陣亡〔推論〕。</summary>
        private void ResolvePropeller()
        {
            var cruise = Cruise;
            if (_cruiseDown || cruise == null || !cruise.IsActive)
                return;
            var source = cruise.Pos;
            var exposed = AliveSlots.Where(slot => !_frozen || !Shadowed(source, _prison, PrisonRadius, PartyPosition(slot))).ToArray();
            cruise.ExecuteActionEffect(ActionId.螺旋槳強風, cruise, null, Actors(exposed));
            PunishAll(exposed, "螺旋槳強風", _frozen ? "沒有躲在冰牢後面。" : "沒有冰牢可以躲（寒冰飛彈沒有凍住活水之怒①）。", cruise, lethal: true);
        }

        /// <summary>
        /// 終審閉庭〔記錄檔〕：每個活著的人身上都要有和自己判決相同字母的非判決。第 4 次一人沒拿到就全滅：
        /// 臺詞變成失敗版，生效後 1.36 秒「被判處死刑」，全員陣亡〔推論：只要一人不符合就全滅〕。
        /// </summary>
        private void ResolveVerdict()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var failures = VerdictFailures(_nisi, _judgment, IsAlive);
            Raidwide(brute, ActionId.終審閉庭);
            if (failures.Length == 0)
            {
                // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。成功時是全場傷害；失敗時全滅（下方），不另外扣。
                IncomingHit(ActionId.終審閉庭, AliveParty, brute);
                Say(TeaSchedule.LineBruteJusticeVerdict, Scene.BruteJusticeName, brute);
                return;
            }
            Say(LineVerdictFailed, Scene.BruteJusticeName, brute);
            var detail = string.Join("、", failures.Select(slot =>
                $"{Roles[slot]} 判決{LetterNames[_judgment[slot]]}、非判決{(_nisi[slot] >= 0 ? LetterNames[_nisi[slot]] : "無")}"));
            Report(MechanicError.Rule("終審閉庭", failures, $"非判決和終審判決不同：{detail}。").WithAttribution(failures));
            ScheduleAtOrNow(Now + VerdictExecutionDelay, () =>
            {
                if (!_phaseOver)
                    EnrageWipe("終審閉庭", "有人身上的非判決和判決不同，全員被判處死刑，");
            }, "終審閉庭：死刑");
        }

        private void HidePrisonAndRages()
        {
            HideBoss(Actor(PrisonKey));
            _frozen = false;
            for (var round = 0; round < 3; round++)
                RemoveRage(round);
        }

        /// <summary>〔記錄檔〕+133.23 清除非判決、終審判決、弱化狀態 3 與第 4 組水、雷壓縮。</summary>
        private void ClearP2Statuses()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                for (var letter = 0; letter < 4; letter++)
                {
                    ClearStatus(slot, NisiStatus[letter]);
                    ClearStatus(slot, JudgmentStatus[letter]);
                }
                ClearStatus(slot, StatusId.終審弱化狀態3);
                ClearStatus(slot, StatusId.水屬性壓縮);
                ClearStatus(slot, StatusId.雷屬性壓縮);
                _nisi[slot] = -1;
            }
            _water = _thunder = -1;
        }

        // ── 鐵拳、超級跳躍、末世宣言 ──

        private void CastRocketPunch()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var target = TopEnmity(brute);
            _rocketTarget = SlotOf(target);
            CastFrom(brute, ActionId.雙重火箭拳擊, RocketPunchCastTime, target: target);
        }

        /// <summary>雙重火箭拳擊〔記錄檔〕：鎖定 MT 的半徑 3 分攤，兩名坦克一起吃。非坦克被打到陣亡（規則 3）；只有一名坦克時照被機制打到處罰〔推論〕。</summary>
        private void ResolveRocketPunch()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var target = IsAlive(_rocketTarget) ? _rocketTarget : SlotOf(TopEnmity(brute));
            if (target < 0)
                return;
            var center = PartyPosition(target);
            var hits = Inside(position => Vector2.Distance(position, center) <= RocketPunchRadius);
            brute.ExecuteActionEffect(ActionId.雙重火箭拳擊, Scene.Party[target], null, Actors(hits));
            // 繁中服分支（2026-12-19）：首領傷害。兩名坦克一起吃、沒有易傷的坦克扣這一招的傷害（下面的處罰都不符合的）；要在處罰之前判斷。
            var punchOk = hits.Count(IsTank) >= RocketPunchPlayers ? hits.Where(slot => IsTank(slot) && !HasVulnerability(slot)).ToArray() : Array.Empty<int>();
            foreach (var slot in hits.Where(slot => !IsTank(slot)))
                PunishHit(slot, "雙重火箭拳擊", "非坦克吃到雙重火箭拳擊。", brute, lethal: true);
            var tanks = hits.Where(IsTank).ToArray();
            foreach (var slot in tanks)
            {
                // 繁中服分支（2026-12-19）：使用者確認「一人吃必死」。〔FF Logs〕兩人分攤時每人未減傷約 4.3 萬，一人吃約 8.6 萬。
                if (tanks.Length < RocketPunchPlayers)
                    PunishHit(slot, "雙重火箭拳擊", "雙重火箭拳擊要兩名坦克一起分攤（一人吃約 8.6 萬）。", brute, lethal: true);
                else if (HasVulnerability(slot))
                    PunishHit(slot, "雙重火箭拳擊", "坦克身上還有易傷又吃到雙重火箭拳擊。", brute);
            }
            // 分攤（資料是一人單吃的量），照圈內判定前活著的人數分（被處罰的非坦克也站在分攤裡）。沒勾選時不做事。
            IncomingAfterJudged(hits, punchOk.Contains, ActionId.雙重火箭拳擊, brute, shared: true);
        }

        /// <summary>超級跳躍〔記錄檔〕：跳到離殘暴正義號最遠的人身上，半徑 10。其他被波及的人照被機制打到處罰。</summary>
        private void ResolveSuperJump()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var origin = brute.Pos;
            var target = AliveSlots.OrderByDescending(slot => Vector2.Distance(PartyPosition(slot), origin)).DefaultIfEmpty(-1).First();
            if (target < 0)
                return;
            var landing = PartyPosition(target);
            _jumpLanding = landing;
            var hits = Inside(position => Vector2.Distance(position, landing) <= SuperJumpRadius);
            brute.ExecuteActionEffect(ActionId.超級跳躍_484A, Scene.Party[target], null, Actors(hits));
            foreach (var slot in hits.Where(slot => slot != target))
                PunishHit(slot, "超級跳躍", "離超級跳躍的目標 10 米內。", brute);
            var targetVulnerable = HasVulnerability(target);
            if (targetVulnerable)
                PunishHit(target, "超級跳躍", "身上還有易傷又吃到超級跳躍。", brute);
            // 繁中服分支（2026-12-19）：首領傷害（沒勾選時不做事）。目標沒有易傷時扣超級跳躍的傷害；被波及的人照上面處罰、不另外扣。
            // 比例：TeaIncomingChoice.TryGetAbility 先查 P2 專用的 TeaIncomingData.SegmentAbilities，目前是空的，用招式表 18506。
            // 〔FF Logs〕招式表 18506 已不含 P3 時空潛行由 ST 引導的那幾筆（另見 InceptionSuperJump），非坦克 18 筆、坦克 2 筆，
            // 坦克值照非坦克 ÷ 2.368 推論〔推論〕（離殘暴正義號最遠的是坦克時用；記錄檔是 D3）。審查修正（2026-12-19）；註解更正（2026-12-20）。
            IncomingAfterJudged(hits, slot => slot == target && !targetVulnerable, ActionId.超級跳躍_484A, brute);
        }

        /// <summary>〔記錄檔〕+156.9～157.2 殘暴正義號落在目標的位置。</summary>
        private void LandSuperJump()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var target = TopEnmity(brute);
            var heading = target == null ? brute.Entity.Heading : HeadingTo(_jumpLanding, target.Pos);
            brute.ActorSetPos(new Vector3(_jumpLanding, 0), heading);
        }

        /// <summary>
        /// 末世宣言〔記錄檔〕：+159.18 朝殘暴正義號的目標（MT）鎖定方向，之後打 5 次。扇形 90 度〔BossMod〕、射程 25.5〔推論〕。
        /// 每次之前用輔助施法者的讀條顯示範圍〔自訂〕。
        /// </summary>
        private void LockApocalypse()
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var target = TopEnmity(brute);
            _apocalypseOrigin = brute.Pos;
            _apocalypseHeading = target == null ? brute.Entity.Heading : HeadingTo(_apocalypseOrigin, target.Pos);
            brute.FollowTopEnmity = EnmityFollowMode.Disabled;
            brute.FaceNetwork(_apocalypseHeading);
            brute.ExecuteActionEffect(ActionId.末世宣言_484B, brute, _apocalypseHeading);
            ShowApocalypseOmen(0);
        }

        private void ShowApocalypseOmen(int index)
        {
            var seconds = (float)Math.Max(0.3, ApocalypseHits[index] - Now - 0.05);
            CastFrom(Helper(HelperApocalypse, _apocalypseOrigin, _apocalypseHeading), ActionId.末世宣言_484C, seconds, _apocalypseHeading);
        }

        private void ResolveApocalypse(int index)
        {
            var brute = Brute;
            if (_bruteDown || brute == null || !brute.IsActive)
                return;
            var origin = _apocalypseOrigin;
            var heading = _apocalypseHeading;
            var hits = Inside(position => InCone(origin, heading, ApocalypseRadius, ApocalypseAngle, position));
            Scene.PointEffect(HelperApocalypse, ActionId.末世宣言_484C, origin, heading, Actors(hits));
            // 約 5 萬，被打到等於死〔攻略：灰機、MR、CGW〕；〔FF Logs〕非坦克未減傷約 8.4 萬（血量約 2.9 萬）。
            // 繁中服分支（2026-12-19）：原本只給易傷，稽核後改成即死（規則 3，和 P3 的末世宣言一致）。
            PunishAll(hits, "末世宣言", "站在末世宣言的扇形裡（傷害遠超過血量）。", brute, lethal: true);
            if (index + 1 < ApocalypseHits.Length)
                ShowApocalypseOmen(index + 1);
            else
                ResumePursuit(brute, _bruteDown);
        }

        // ── 擊破 ──

        private void ScheduleBossExit(SimActor boss, string name)
        {
            var down = Now;
            ScheduleAtOrNow(down + ExitAnimationDelay, () =>
            {
                if (!_phaseOver && CanExitP2Boss(Embedded && _finale.BothDown, Now - _finale.Shift))
                    Play(boss, VanishTimeline);
            }, name + "退場動作");
            ScheduleAtOrNow(down + 1.0, () =>
            {
                if (!_phaseOver && CanExitP2Boss(Embedded && _finale.BothDown, Now - _finale.Shift))
                    HideBoss(boss);
            }, name + "離場");
        }

        /// <summary>
        /// 巡航驅逐者倒下〔記錄檔〕：不可選中，0.09 秒後退場動作；1.25 秒後殘暴正義號讀死刑判決（7.7 秒），讀完就全滅〔BossMod〕。
        /// 沒勾「依輸出扣血」時在記錄檔的時間（+172.57）倒下；勾選時血量歸零才倒下。
        /// </summary>
        private void DefeatCruiseChaser()
        {
            if (_cruiseDown || _phaseOver || _finale.Wiped)
                return;
            _finale.Defeat(false, Now);
            _cruiseHealth?.Stop(report: true);
            var cruise = Cruise;
            if (cruise != null && cruise.IsActive)
            {
                cruise.StopCasting();
                cruise.SetTargetable(false);
                cruise.FollowTopEnmity = EnmityFollowMode.Disabled;
            }
            ScheduleBossExit(cruise, "巡航驅逐者");
            AfterDefeat();
        }

        /// <summary>殘暴正義號倒下〔記錄檔〕+174.35：死刑判決被中斷、不可選中。退場動作〔推論〕同巡航驅逐者。</summary>
        private void DefeatBruteJustice()
        {
            if (_bruteDown || _phaseOver || _finale.Wiped)
                return;
            _finale.Defeat(true, Now);
            _bruteHealth?.Stop(report: true);
            var brute = Brute;
            if (brute != null && brute.IsActive)
            {
                brute.StopCasting();
                brute.SetTargetable(false);
                brute.FollowTopEnmity = EnmityFollowMode.Disabled;
            }
            ScheduleBossExit(brute, "殘暴正義號");
            AfterDefeat();
        }

        private void AfterDefeat()
        {
            // 戰鬥目標管假隊友出手演出，實際扣血由 TeaBossHealth 計算。
            Scene.EntityManager.SetCombatTarget(_finale.BothDown ? null : _bruteDown ? Cruise : Brute);
            FocusSurvivor();
            if (!_finale.BothDown)
            {
                if (!_finale.Casting)
                    ScheduleAtOrNow(_finale.StartAt, StartEnrage, "P2 單王狂暴檢查");
                return;
            }

            // 兩隻都倒才排轉場，整段保留原本的退場、地板、登場間隔。
            if (Embedded)
                PrepareNextPhase?.Invoke(Origin + EmbedDuration);
            else
            {
                var offset = _finale.Shift;
                ScheduleAtOrNow(offset + P3FloorEffect, () =>
                {
                    MapEffect(7, 2, 4);
                    MapEffect(2, 2, 1);
                }, "P3 場地");
                ScheduleAtOrNow(offset + AlexanderLine, () =>
                    Say(TeaSchedule.LineAlexanderPrimeP3, Scene.AlexanderPrimeName, Prime), "臺詞：至尊亞歷山大");
                ScheduleAtOrNow(offset + AlexanderAppears, () =>
                    ShowBoss(Prime, AlexanderPrimePosition, 0, targetable: false), "至尊亞歷山大登場");
                ScheduleAtOrNow(offset + AlexanderAppears + 0.08, () => Play(Prime, AppearTimeline), "至尊亞歷山大出現動作");
            }
            ScheduleAtOrNow(EmbedDuration, EndPhase, "P2 結束");
        }

        private void StartEnrage()
        {
            if (_phaseOver || _finale.Casting || _finale.BothDown)
                return;
            _bruteHealth?.Settle();
            _cruiseHealth?.Settle();
            if (!_finale.TryStart(Now))
                return;
            if (!_bruteDown)
                CastFrom(Brute, ActionId.死刑判決, DeathSentenceCastTime);
            if (!_cruiseDown)
                CastFrom(Cruise, ActionId.黑暗命運_P2, EternalDarknessP2CastTime);
            _host.LogSim($"P2 狂暴讀條：{(_bruteDown ? "" : "死刑判決 ")}{(_cruiseDown ? "" : "黑暗命運")}（階段 {_finale.ResolveAt:0.00} 秒結算）。");
            ScheduleAtOrNow(_finale.ResolveAt, ResolveEnrage, "P2 狂暴讀完");
        }

        private void ResolveEnrage()
        {
            if (_phaseOver || _finale.BothDown)
                return;
            _bruteHealth?.Settle();
            _cruiseHealth?.Settle();
            if (!_finale.TryWipe(Now))
                return;
            _bruteHealth?.Stop(report: true);
            _cruiseHealth?.Stop(report: true);
            _phaseOver = true;
            var name = _bruteDown ? "黑暗命運" : _cruiseDown ? "死刑判決" : "死刑判決與黑暗命運";
            EnrageWipe(name, "狂暴讀條結束，仍有首領存活。");
        }

        private void EndPhase()
        {
            _phaseOver = true;
            StopPursuit();
            ClearSwapTargets();
            _bruteHealth?.Stop(report: false);
            _cruiseHealth?.Stop(report: false);
            foreach (var marker in _mineMarkers)
                RemoveMarkers(marker);
            // 繁中服分支（2026-12-19）：首領傷害。單獨練習時關閉；全程串接時不關（P3 換段落、TeaFullRun.OnStop 最後關），見 StopIncomingOnEnd。
            StopIncomingOnEnd();
            FinishPhase();
        }

        protected override void OnStop()
        {
            _phaseOver = true;
            StopPursuit();
            foreach (var marker in _mineMarkers)
                RemoveMarkers(marker);
            // 繁中服分支（2026-12-19）：首領傷害（同 EndPhase；手動停止時全程由 TeaFullRun.OnStop 關）。
            StopIncomingOnEnd();
        }

        // ── 小工具 ──

        private SimActor[] Actors(IEnumerable<int> slots) => slots.Select(slot => Scene.Party[slot]).ToArray();

        /// <summary>還活著、判定位置在範圍內的人。</summary>
        private int[] Inside(Func<Vector2, bool> area) => AliveSlots.Where(slot => area(PartyPosition(slot))).ToArray();

        private void PunishAll(IEnumerable<int> slots, string mechanic, string reason, SimActor source, bool lethal = false)
        {
            foreach (var slot in slots.ToArray())
                PunishHit(slot, mechanic, reason, source, lethal);
        }
    }
}
