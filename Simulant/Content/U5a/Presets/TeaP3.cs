using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Core.Entity;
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
using static Simulant.Content.U5a.Data.TeaP3Data;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P3 完整（至尊亞歷山大），繁中服分支新增（2026-12-16）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔：第 6 次開怪（完整的一場）為主，第 3 次（次元斷絕全滅）交叉比對。
    /// 時間軸的零點是至尊亞歷山大開始讀時間停止（<see cref="TeaSchedule.P3"/>＝278.63），+303.05 是 P4 的零點（<see cref="TeaSchedule.P4"/>）。
    /// 各機制的位置、分配與範圍的純計算在 Data/TeaP3Data.cs（有單元測試）；這裡只排時間軸、演出與判定。
    /// 模擬隊員的站位照第 6 次的打法；記錄檔看不出來的部分標〔推論〕或〔自訂〕。
    /// </summary>
    [PhaseSelectionOrder(3.0)]
    internal class TeaP3 : TeaPreset
    {
        /// <summary>本預設最多同時用到的輔助施法者數量（全程串接時取各階段的最大值）。</summary>
        internal new const int HelperCount = 10;

        public TeaP3() : base(HelperCount)
        {
        }

        // 2026-12-16 使用者回報：原本用「P3 時停」（天氣 72、時間停止的音樂），一進場就是時間停止的樣子，而且單獨練習時一路維持到 P3 結束。
        // 改成一般的 P3 場地；時間停止的天氣只在全員凍結（+9.10～+18.10）時切換。
        public override PhaseData Phase => Scene.P3;
        public override string Name => "P3 完整（至尊亞歷山大）";
        // 繁中服分支（2026-12-20，最終審查修正）：說明補上勾選首領傷害時和實戰不同的地方，日期跟著改。
        public override DateTime LastUpdated => new DateTime(2026, 12, 25);
        public override string Description =>
            "依使用者的 ACT 記錄檔重現絕 亞歷山大殲滅戰 P3：時間停止 → 神罰射線（ST）→ 時空潛行 → 神罰射線（MT）→ 次元斷絕 → 百萬神聖 → 召喚亞歷山大 → 神聖審判，" +
            "從至尊亞歷山大讀時間停止開始，約 5 分鐘。可以從各機制前幾秒開始練習。\n\n" +
            "每輪隨機：時間停止的判決與 CC、BJ 的左右、時空潛行至尊亞歷山大在南或北與最後出現在東北或西北、電漿球與審判結晶的人、時空潛行的判決（MT 或 ST 其中一人拿禁止接近）、" +
            "次元斷絕的編號、CC 與 BJ 的左右、水池方向、淨化射線與計數的點名。\n\n" +
            "判定：易傷時再被打到陣亡（有記錄檔證據的例外寫在程式註解）；神罰射線之後的神聖火焰一定要開無敵（看你身上真正的無敵狀態，" +
            "行屍走肉觸發後的 10 秒也算）；神聖審判先打 CC、再打 BJ、再於讀條結束前把至尊亞歷山大的血量打到零；最後的神聖審判要有坦克三級極限技，你是坦克時要自己開；" +
            "神罰射線打到非坦克直接陣亡；審判結晶重疊、碰到至尊亞歷山大或不在真心的路線上時真心吸不滿 4 顆，沒有英格瑪秘典；" +
            "兩個乙太炸彈重疊（超電磁爆發）或電漿球到時間還沒碰到人（全場大爆炸）是團滅級傷害。\n\n" +
            "和實戰不同：時間停止若無法鎖住你的移動，改用凍結那一刻的位置判定並提示；夏諾雅的兩句話用聊天訊息顯示；" +
            "電漿球追人、真心吸收結晶、CC 與 BJ 的瞬移是近似的演出；乙太炸彈會在原地留罩，罩內的加重效果與結晶破碎的距離衰減沒有做；計數人數不對、懺悔水池沒人踩、" +
            "十字聖禮、雷射戰輪的後果是推論。尚未在遊戲中實測。\n\n" +
            "勾選「首領傷害」（實驗性）時，首領每一招照 FF Logs 通關紀錄的比例扣血，假隊友照「假隊友配置」那一場開減傷、上盾、補血。和實戰不同的地方：" +
            "每一招打到人之前，被打到的人血量比紀錄那一場同一招結算前少時，假補師補到那個比例（紀錄的治療常因點名不同補到別人身上），" +
            "你那個位置在紀錄裡的減傷、護盾、治療你沒做到造成的缺口不補；模擬的坦克在神罰射線命中前就開無敵（自訂；射線本身約 1.4 倍血量，你是坦克時命中前要開減傷或無敵）；" +
            "結晶破碎沒有距離衰減，每顆全場各吃一下（推論）；神聖審判有坦克三級極限技減傷的人照 80% 減傷扣血；正義衝擊狂潮每多一層，傷害多第一下的約 19%（FF Logs）。";

        private static readonly (string Name, double At)[] SectionList =
        {
            ("從頭開始（時間停止）", 0.0),
            ("神罰射線（第一輪）", 23.0),
            ("時空潛行", 42.05),
            ("神罰射線（第二輪）", 112.5),
            ("次元斷絕", 133.43),
            ("次元斷絕結算（末世宣言、淨化射線）", 160.7),
            ("神聖審判", 204.83),
        };

        private const int SectionBeam1 = 1, SectionInception = 2, SectionBeam2 = 3;
        private protected const int SectionWormhole = 4;
        private const int SectionWormholeResolve = 5, SectionJudgment = 6;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            SectionOption(SectionList.Select(section => section.Name).ToArray()),
            DamageOption(),
            // 繁中服分支（2026-12-19）：首領傷害（實驗性），見 TeaPreset.Incoming.cs。
            IncomingOption(),
            IncomingLineupOption(),
        };

        protected override IReadOnlyList<(string Name, double At)> Sections => SectionList;

        // ── 首領傷害（繁中服分支，2026-12-19，見 TeaPreset.Incoming.cs 與 docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md）──
        // 勾選時假隊友的職業與血量上限固定成選到的那一組；沒勾選時回傳 null，行為不變（同 TeaP1）。
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingPartyRoles();
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingPartyMaxHp();

        /// <summary>
        /// 首領傷害的主要首領：整個 P3 都是至尊亞歷山大（計畫裡首領方的減傷 Target −1 放在它身上；消失時只是移到場外，仍然在場）。
        /// 殘暴正義號、巡航驅逐者、電漿球、審判結晶與輔助施法者出招時把出招者當 source 傳入；P3 一律讀至尊亞歷山大身上的加上出招者身上的
        /// （TeaIncomingChoice.AnyEnemySharesPlan），所以不設第二個首領。
        /// </summary>
        protected override SimActor IncomingBoss => Ap;

        // 單獨從頭練習時，零點前 6.34 秒有 P2→P3 的轉場（場地效果、臺詞、首領出現），所以多留幾秒。
        protected override double OpeningLeadIn => StartSection == 0 && !Embedded ? 7 : 2;

        /// <summary>〔記錄檔〕P4 的零點（音樂 2D6）是本階段的 +303.05。</summary>
        internal override double EmbedDuration => _finale.Resolved && !_finale.Enraged ? _finale.End : 0;

        private JudgmentFinale _finale = new JudgmentFinale();

        // ── 實體 ──

        private const string AlexanderKey = "AlexanderPrime", CruiseChaserKey = "CruiseChaser", BruteJusticeKey = "BruteJustice";
        private const string ShanoaKey = "Shanoa", TrueHeartKey = "TrueHeart";
        private static string SphereKey(int index) => "Plasmasphere" + (index + 1);
        private static string CrystalKey(int index) => "JudgmentCrystal" + (index + 1);
        private static string ChakramKey(int index) => "SteamChakram" + (index + 1);

        private protected SimActor Ap => Actor(AlexanderKey);
        private SimActor Cc => Actor(CruiseChaserKey);
        private SimActor Bj => Actor(BruteJusticeKey);

        private IEnumerable<SimActor> MechanicActors
            => new[] { ShanoaKey, TrueHeartKey }
                .Concat(Enumerable.Range(0, 4).Select(SphereKey))
                .Concat(Enumerable.Range(0, 4).Select(CrystalKey))
                .Concat(Enumerable.Range(0, 2).Select(ChakramKey))
                .Select(Actor)
                .Where(actor => actor != null);

        /// <summary>
        /// 〔記錄檔〕ActorControl 0197 的參數：1E43 出現、1E39 消失。〔遊戲資料〕ActionTimeline 0x1E43 是 warp/warp_end（瞬移出現）、
        /// 0x1E39 是 warp/warp_start（瞬移消失）。
        /// </summary>
        private const uint AppearTimeline = 0x1E43, VanishTimeline = 0x1E39;

        /// <summary>
        /// 從播放消失動作（1E39）到模型隱藏的秒數〔記錄檔：第 6 次與第 3 次，1E39 到 261 行 ModelStatus 16384〕：
        /// 至尊亞歷山大 1.61～1.78、CC 0.49～0.58、BJ 0.99～1.09 秒。261 行是 ACT 輪詢記憶體得到的，時間只會偏晚，所以取觀察到的最小值。
        /// 繁中服分支（2026-12-19，使用者回報至尊亞歷山大消失與出現的特效沒有出現）：原本三者都是 0.6 秒，至尊亞歷山大的動作播到一半就被隱藏
        /// 〔推論：DisableDraw 連同角色身上的動作一起藏起來〕。
        /// </summary>
        private const double AlexanderVanishSeconds = 1.61, CruiseChaserVanishSeconds = 0.49, BruteJusticeVanishSeconds = 0.99;

        /// <summary>〔記錄檔〕次元斷絕 CC 每次超級摧毀者衝擊後 0.55～0.65 秒模型隱藏（沒有 1E39），下一次瞬移時再出現。取最小值。</summary>
        private const double CruiseChaserShockwaveHideSeconds = 0.55;

        protected override void PrepareActors(Action ready)
        {
            var actors = new List<(string, Action<Action<SimActor>>)>
            {
                Boss(AlexanderKey, Scene.AlexanderPrimeBase, Scene.AlexanderPrimeName, Scene.AlexanderPrimeHp),
                Boss(CruiseChaserKey, Scene.CruiseChaserBase, Scene.CruiseChaserName, Scene.CruiseChaserHp),
                Boss(BruteJusticeKey, Scene.BruteJusticeBase, Scene.BruteJusticeName, Scene.BruteJusticeHp),
                Mechanic(ShanoaKey, Scene.ShanoaBase, Scene.ShanoaName),
                Mechanic(TrueHeartKey, Scene.TrueHeartBase, Scene.TrueHeartName, Scene.TrueHeartHp),
            };
            for (var i = 0; i < 4; i++)
            {
                actors.Add(Mechanic(SphereKey(i), Scene.PlasmasphereBase, Scene.PlasmasphereName));
                actors.Add(Mechanic(CrystalKey(i), Scene.JudgmentCrystalBase, Scene.JudgmentCrystalName));
            }
            for (var i = 0; i < 2; i++)
                actors.Add(Mechanic(ChakramKey(i), Scene.SteamChakramBase, Scene.SteamChakramName));
            AcquireAll(ready, actors.ToArray());
        }

        // ── 每輪的隨機結果 ──

        private Verdict[] _temporal = new Verdict[8];
        /// <summary>
        /// 時間停止時 CC 在東（BJ 在西）。繁中服分支（2026-12-19）：使用者回報左右是隨機的。
        /// 〔FF Logs〕15 場中 7 場 CC 在東、8 場在西；〔記錄檔〕兩次都是 CC 在東（預設值）。
        /// </summary>
        private bool _temporalCruiseChaserEast = true;
        private bool _alexanderNorth;
        private int[] _sphereTargets = { 0, 1, 2, 3 };
        private int[] _crystalOf = Enumerable.Repeat(-1, 8).ToArray();
        private bool _appearEast;
        private Verdict[] _inception = new Verdict[8];
        private int[] _numbers = { 1, 2, 3, 4, 5, 6, 7, 8 };
        private bool _westPoolSouth;
        /// <summary>
        /// 次元斷絕時 BJ 在東北（CC 在西北）。繁中服分支（2026-12-25，使用者：實戰不是固定的）：每輪各半隨機，原本固定在西北。
        /// 〔FF Logs〕15 場中 10 場在東北，樣本少，不照比例抽。
        /// </summary>
        private bool _wormholeBruteJusticeEast;

        // 單獨練習次元斷絕（TeaP3Wormhole）時指定的值；0 與 null 是照抽籤的結果。
        private protected virtual int FixedNumber => 0;
        private protected virtual bool? FixedBruteJusticeEast => null;
        private protected virtual bool? FixedWestPoolSouth => null;
        /// <summary>提早結束本輪的時間（時間軸秒數）；null 是打完整個 P3。</summary>
        private protected virtual double? FinishAt => null;
        private int _rayTarget;
        private int[] _enumerationTargets = { 4, 5 };

        // ── 每輪的進行狀態 ──

        private Vector2?[] _frozen;
        private bool _freezeLocked = true;
        private int _beamTarget = -1;
        /// <summary>
        /// 這一輪該吃神罰射線的坦克（BeamRound 的 tank）。繁中服分支（2026-12-19，使用者決定）：該吃的人活著卻沒拿到仇恨（沒挑釁）時，
        /// 射線打到別人算他的失誤，被打到的模擬坦克也不會臨時開無敵（正式副本裡他沒準備無敵，三下神聖火焰會打死他）。
        /// </summary>
        private int _beamTank = -1;
        private readonly double[] _walkingDeadUntil = new double[8];
        private readonly bool[] _invulnerabilityFailed = new bool[8];
        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-20，審查修正）：每一輪（0 第一輪、1 第二輪）在神罰射線命中前開了無敵的模擬坦克（沒有時 -1），
        /// 原本命中後開無敵的節點看到同一個人就不再開（見 UseEarlyInvulnerability）。
        /// </summary>
        private readonly int[] _earlyInvulnerabilitySlot = { -1, -1 };
        /// <summary>首領傷害：各位置提早開的無敵預計結束的時間（模擬時間；沒有時 0），神聖火焰的寬限用（見 HolyFlame）。</summary>
        private readonly double[] _earlyInvulnerableUntil = new double[8];
        private readonly HashSet<int> _bladeTargets = new HashSet<int>();
        private readonly Vector2[] _spherePosition = new Vector2[4];
        private readonly bool[] _sphereDone = new bool[4];
        private readonly Vector2?[] _crystalPosition = new Vector2?[4];
        /// <summary>四顆審判結晶的結果（CrystalFall 判定）。繁中服分支（2026-12-19，稽核）。</summary>
        private readonly CrystalFate[] _crystalFate = new CrystalFate[4];
        /// <summary>真心吸滿 4 顆結晶、變成金色（之後才預告至尊亞歷山大的位置、給全員英格瑪秘典）。</summary>
        private int? _absorbedCrystals;
        private bool HeartAwakened => _absorbedCrystals == 4;
        internal bool CanSeeFutures => CanSeeFutureSelf(_absorbedCrystals);
        /// <summary>已經爆炸的乙太炸彈中心（相對場地中心），超電磁爆發的判定用。</summary>
        private readonly Vector2?[] _bombCenter = new Vector2?[4];
        private Vector2 _landing;
        /// <summary>
        /// 末世宣言五下的方向：+161.54 讀 484B 時從 BJ 的落點朝向離它最遠的人，之後固定。繁中服分支（2026-12-19，使用者決定；
        /// 原本固定朝場地中心）。
        /// </summary>
        private float _rayHeading;
        /// <summary>末世宣言瞄準的人（+161.54 時離 BJ 最遠的人；沒有時 -1），只用在日誌與失誤說明。</summary>
        private int _rayTargetSlot = -1;
        /// <summary>
        /// 次元斷絕被超級跳躍跳的人（沒有時 -1），只用在末世宣言的失誤說明。繁中服分支（2026-12-19，審查）：原本只看離落點不到 1.5 米，
        /// 其他人走到落點附近被打到時說明會寫錯。
        /// </summary>
        private int _jumpedSlot = -1;
        private Vector2 _cruiseChaserPosition;
        /// <summary>
        /// 各首領出現的次數（<see cref="RevealBoss"/> 加一）。繁中服分支（2026-12-19）：消失動作播完才隱藏，延後執行的隱藏先檢查次數沒變，
        /// 避免消失後很快又出現時（例如次元斷絕 +140.57 消失、+142.28 出現）把剛出現的首領又藏起來。
        /// </summary>
        private readonly Dictionary<SimActor, int> _revealCount = new Dictionary<SimActor, int>();
        /// <summary>
        /// 懺悔水池的場地物件：[階段, 0 西池／1 東池]。繁中服分支（2026-12-19，使用者回報水池畫成橘色的範圍預兆，實戰是黑色的水池）。
        /// </summary>
        private readonly EventObject[] _aetherFields = new EventObject[4];
        private readonly float[] _sphereScale = new float[4];
        private readonly EventObject[,] _pools = new EventObject[3, 2];
        private TeaBossHealth _alexanderHealth, _cruiseChaserHealth, _bruteJusticeHealth;
        private bool _cruiseChaserDefeated, _bruteJusticeDefeated;
        /// <summary>各位置第一次出現坦克三級極限技減傷的時間。</summary>
        private readonly double?[] _limitBreakSeenAt = new double?[8];
        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-20，審查修正）：輪詢第一次看到的坦克三級極限技減傷的狀態編號（沒有時 0）。
        /// 神聖審判落下時已經沒有人身上有這個狀態、只靠容許期間算有的時候，當作身上還有這個減傷（見 FinalJudgment）。
        /// </summary>
        private ushort _limitBreakStatus;
        private bool _limitBreakSimulationFailed;

        protected override void PrepareExercise()
        {
            var random = Random ?? new Random();
            _temporal = TemporalVerdicts(random);
            _alexanderNorth = random.Next(2) == 0;
            // 電漿球指向的 4 人與審判結晶的 4 人：遊戲隨機〔記錄檔：兩次沒有規則〕；結晶誰站哪一格是〔自訂〕（AssignCrystals）。
            var order = Shuffle(Enumerable.Range(0, 8).ToArray(), random);
            _sphereTargets = order.Take(4).ToArray();
            _crystalOf = AssignCrystals(order.Skip(4));
            _appearEast = random.Next(2) == 0;
            _inception = InceptionVerdicts(random);
            _numbers = WormholeNumbers(random);
            _westPoolSouth = random.Next(2) == 0;
            // 〔記錄檔〕淨化射線兩次都點 DPS（第 6 次 D1、第 3 次 D2），樣本太少，這裡八人都可能〔推論〕。
            _rayTarget = random.Next(8);
            // 〔記錄檔〕計數兩次都點兩名 DPS〔推論：只點 DPS〕。
            var dps = Shuffle(new[] { 4, 5, 6, 7 }, random);
            _enumerationTargets = new[] { dps[0], dps[1] };
            // 繁中服分支（2026-12-19，使用者：「MT 或 ST 都有可能拿到」）：時空潛行拿禁止接近的坦克隨機。
            // 放在最後抽，前面各項抽籤的順序不變。
            _inception = WithRestrainingTank(_inception, random.Next(2));
            // 繁中服分支（2026-12-19）：使用者回報時間停止 CC、BJ 的左右是隨機的。各半〔FF Logs：15 場 7:8〕。
            // 同樣放在最後抽，前面各項抽籤的結果不變。
            _temporalCruiseChaserEast = random.Next(2) == 0;
            // 繁中服分支（2026-12-25）：次元斷絕 BJ 的左右，同樣放在最後抽。舊的重播檔沒有這個值，當時固定在西北，所以重播時的後備值是西北。
            var bruteJusticeEast = random.Next(2) == 0;
            _wormholeBruteJusticeEast = FixedBruteJusticeEast ?? ReplayableSetting("P3.WormholeBruteJusticeEast",
                Simulant.SimReplay.ReplayPlayback.Current == null && bruteJusticeEast);
            _westPoolSouth = FixedWestPoolSouth ?? _westPoolSouth;
            if (FixedNumber > 0)
                SwapInto(_numbers, Self, FixedNumber);

            _frozen = null;
            _freezeLocked = true;
            _beamTarget = -1;
            Array.Clear(_walkingDeadUntil, 0, _walkingDeadUntil.Length);
            Array.Clear(_invulnerabilityFailed, 0, _invulnerabilityFailed.Length);
            _earlyInvulnerabilitySlot[0] = _earlyInvulnerabilitySlot[1] = -1;
            Array.Clear(_earlyInvulnerableUntil, 0, _earlyInvulnerableUntil.Length);
            _bladeTargets.Clear();
            Array.Clear(_spherePosition, 0, _spherePosition.Length);
            Array.Clear(_sphereDone, 0, _sphereDone.Length);
            Array.Clear(_aetherFields, 0, _aetherFields.Length);
            Array.Clear(_crystalPosition, 0, _crystalPosition.Length);
            Array.Clear(_crystalFate, 0, _crystalFate.Length);
            Array.Clear(_bombCenter, 0, _bombCenter.Length);
            _absorbedCrystals = null;
            _landing = Vector2.Zero;
            _rayHeading = ApocalypticRayHeading(WormholeJumpBait(_wormholeBruteJusticeEast));
            _rayTargetSlot = -1;
            _jumpedSlot = -1;
            _cruiseChaserPosition = WormholeCruiseChaser(_wormholeBruteJusticeEast);
            _revealCount.Clear();
            Array.Clear(_pools, 0, _pools.Length);
            _alexanderHealth = _cruiseChaserHealth = _bruteJusticeHealth = null;
            _cruiseChaserDefeated = _bruteJusticeDefeated = false;
            _finale = new JudgmentFinale();
            Array.Clear(_limitBreakSeenAt, 0, _limitBreakSeenAt.Length);
            _limitBreakStatus = 0;
            _limitBreakSimulationFailed = false;
            // 繁中服分支（2026-12-19，使用者要求）：把這一輪的抽籤結果寫進日誌（同 P2 的「P2 本輪」）。
            _host.LogSim(DescribeDraws());
        }

        private string DescribeDraws()
        {
            string Verdicts(Verdict[] verdicts) => string.Join("、", Enumerable.Range(0, 8)
                .Where(slot => verdicts[slot] != Verdict.None).Select(slot => Roles[slot] + VerdictName(verdicts[slot])));
            string Names(IEnumerable<int> slots) => string.Join("、", slots.Select(slot => Roles[slot]));
            return $"P3 本輪：時間停止判決 {Verdicts(_temporal)}，CC 在{CruiseChaserSide}、BJ 在{BruteJusticeSide}；" +
                $"時空潛行至尊亞歷山大在{(_alexanderNorth ? "北" : "南")}、最後出現在{(_appearEast ? "東北" : "西北")}；" +
                $"電漿球 {Names(_sphereTargets)}；審判結晶 {Names(Enumerable.Range(0, 8).Where(slot => _crystalOf[slot] >= 0))}；" +
                $"時空潛行判決 {Verdicts(_inception)}；" +
                $"次元斷絕編號 {string.Join("、", Enumerable.Range(0, 8).Select(slot => Roles[slot] + _numbers[slot]))}，" +
                $"BJ 在{(_wormholeBruteJusticeEast ? "東北" : "西北")}，懺悔水池西池偏{(_westPoolSouth ? "南" : "北")}；淨化射線 {Roles[_rayTarget]}；計數 {Names(_enumerationTargets)}。";
        }

        /// <summary>這一輪時間停止 CC、BJ 在哪一邊（東或西）。</summary>
        private string CruiseChaserSide => _temporalCruiseChaserEast ? "東" : "西";
        private string BruteJusticeSide => _temporalCruiseChaserEast ? "西" : "東";

        // ── 隊員開場位置 ──

        protected override SimPosition InitialPartyPosition(int slot, int section)
        {
            switch (section)
            {
                // 審查修正（2026-12-16）：時空潛行開始時還是第一輪（ST 吃射線）的站位、次元斷絕開始時是第二輪（MT）的站位。
                case SectionBeam1:
                case SectionInception:
                    return Spot(World(BeamSpot(slot, 1)), 0.4f);
                case SectionBeam2:
                case SectionWormhole:
                    return Spot(World(BeamSpot(slot, 0)), 0.4f);
                case SectionWormholeResolve:
                    var plan = WormholePlan(_numbers[slot], _westPoolSouth, _wormholeBruteJusticeEast);
                    return Spot(World(PlannedPosition(plan, SectionList[SectionWormholeResolve].At - SectionLeadIn, plan[0].Spot)), WormholeSpotRadius(_numbers[slot], _wormholeBruteJusticeEast));
                case SectionJudgment:
                    return Spot(World(MegaholySpot(slot)), 0.4f);
                default:
                    // 〔自訂〕P2 結束時全隊在場中偏南。
                    return base.InitialPartyPosition(slot, section);
            }
        }

        // ── 零點前（只在單獨從頭練習時）──

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-20，審查修正）：首領傷害，單獨從頭開始時在零點前（零點前約 7 秒的轉場期間；P3 沒有開場倒數）就開始（沒勾選時不做事），
            // 倒數期間自己加的護盾也進帳本（同 P1 的 BeforeMainTimeline）。計畫照段落的零點排，零點前不會提早放。
            // 全程串接時不在這裡開始（EmbedPreludeAhead 會在 P2 進行中就執行這個方法），由第 0 秒的設定節點接續 P2 那一段。
            if (!FromPreviousPhase)
                StartIncoming(TeaIncomingSegment.P3, 0);
            // 〔記錄檔〕P3 零點前還是 P2 的音樂（2D3），+7.98 才換成時間停止的音樂。全程串接時 P2 的音樂已經在播。
            if (!FromPreviousPhase)
                Bgm(Scene.P2.BGM);
            // 繁中服分支（2026-12-31）：上一輪的結尾換成了 P4 的天氣；沒有重新載入區域就再開始時，要換回 P3 的。
            if (!FromPreviousPhase)
                Weather(Scene.P3.Weather);
            // 〔記錄檔〕−6.34 場地效果（7 號播放 2／保存 4、2 號 P3 地板播放 2／保存 1）。
            ScheduleAtOrNow(-6.34, () =>
            {
                MapEffect(7, 2, 4);
                MapEffect(2, 2, 1);
            }, "P2→P3 轉場：場地效果");
            // 〔記錄檔〕267 行 BattleTalk 24005 在 274.3（P3 −4.33）。
            ScheduleAtOrNow(-4.33, () => Say(TeaSchedule.LineAlexanderPrimeP3, Scene.AlexanderPrimeName, Ap), "至尊亞歷山大登場臺詞");
            // 〔記錄檔〕−3.25 至尊亞歷山大出現在 (100,88)、CC 在 (106,100)、BJ 在 (94,100)，面向南，播放出現動作。
            // 繁中服分支（2026-12-19）：CC、BJ 的左右照這一輪抽到的（_temporalCruiseChaserEast；記錄檔兩次都是 CC 在東，
            // 西邊時左右對調，見 PlaceTemporalBosses）。
            ScheduleAtOrNow(TeaSchedule.TemporalBossEntry, () => PlaceTemporalBosses(appear: true), "至尊亞歷山大、CC、BJ 出現");
        }

        // ── 時間軸 ──

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, Setup, SetupPrefix + "場地、首領、仇恨與狀態");
            foreach (var at in AutoAttackTimes)
                timeline.At(at, AlexanderAutoAttack, "至尊亞歷山大普攻");
            TemporalStasis(timeline);
            // 繁中服分支（2026-12-20，審查修正）：命中與神聖火焰的時間改用 TeaP3Data（數值不變；首領傷害的提早開無敵與測試也用）。
            BeamRound(timeline, 1, tank: 1, provokeAt: 21.18, castAt: 24.49, hitAt: BeamHitAt[0], invulnerabilityAt: 32.35,
                flames: HolyFlameAt[0], handBackAt: 37.49);
            Inception(timeline);
            BeamRound(timeline, 2, tank: 0, provokeAt: 109.18, castAt: 113.92, hitAt: BeamHitAt[1], invulnerabilityAt: 123.75,
                flames: HolyFlameAt[1], handBackAt: 129.19);
            timeline.At(130.57, () =>
            {
                SimulatedShirk(0, 1);
                if (Self == 0 && IsAlive(Self) && !IsSimulated(Self))
                    Hint("【神罰射線（第二輪）】ST 已接回仇恨：請對 ST 用退避（記錄檔 MT 在這時退避）。");
            }, "MT 退避");
            Wormhole(timeline);
            Megaholy(timeline);
            Judgment(timeline);
            if (FinishAt is double finish)
                timeline.At(finish, FinishPhase, "單獨練習結束");
            return timeline;
        }

        /// <summary>〔記錄檔〕至尊亞歷山大的普攻 497C（打當前目標）的時間。</summary>
        private static readonly double[] AutoAttackTimes =
            { 31.50, 38.83, 41.87, 109.81, 112.85, 120.89, 123.92, 130.26, 133.30, 183.05, 186.09, 193.14, 200.19, 203.23 };

        /// <summary>至尊亞歷山大普攻一仇。繁中服分支（2026-12-19）：首領傷害扣被打到的人的血，沒勾選時不做事（普攻不算出招，見資料的 Autos）。</summary>
        private void AlexanderAutoAttack()
        {
            var target = AutoAttack(Ap, ActionId.未命名_497C);
            IncomingAutoAttack(Ap, ActionId.未命名_497C, target);
        }

        /// <summary>
        /// 零點的設定節點：從中途的段落開始時，把首領、場地、仇恨與已經拿到的狀態擺成那個時候的樣子。從頭開始時只擺時間停止的首領。
        /// </summary>
        private void Setup()
        {
            // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事。全程串接時接續 P2 那一段（護盾帳本、護盾條、假補師延續）；
            // 從中途的段落開始時，起點之前的計畫不放（TeaIncomingChoice.Cut）。放在第 0 秒的「設定：」節點（從中途開始時在起點那一刻執行），
            // 全程串接時不能放在 BeforeMainTimeline（全程的 EmbedPreludeAhead 會在 P2 進行中就執行它）。
            // 繁中服分支（2026-12-20，審查修正）：移到設定的最前面，後面的設定拋出例外時首領傷害照樣開始。計畫是排程，設定做完才執行，順序不變。
            // 單獨從頭開始時已經在 BeforeMainTimeline 開始了，這裡同一段不會重開（StartIncoming 看到同一段就不做事）。
            StartIncoming(TeaIncomingSegment.P3, TeaIncomingChoice.Cut(TeaIncomingSegment.P3, StartSectionTime));
            var section = StartSection;
            var ap = Ap;
            foreach (var actor in MechanicActors)
                HideMechanic(actor);

            // 單獨從頭開始時，轉場的場地效果已經在零點前播過；串接或從中途開始時在這裡換成 P3 的場地。
            if (section > 0 || Embedded)
                SwitchEnvironment(Scene.P3, music: false);
            // 〔記錄檔〕時間停止的音樂 2D4 在 +7.98、之後是 2D5（原作者 Scene 的 P3）。
            if (section > 0)
                Bgm(Scene.P3.BGM);

            switch (section)
            {
                case 0:
                    // 全程串接時，零點前的轉場（−6.34～0）由全程在 P2 進行中預先排好（PreludePlayed）。
                    // 沒有預先排好時（P2 提早結束等）首領在零點才出現，臺詞也延到零點播放〔自訂〕。
                    var late = FromPreviousPhase && !PreludePlayed;
                    PlaceTemporalBosses(appear: late);
                    if (late)
                        Say(TeaSchedule.LineAlexanderPrimeP3, Scene.AlexanderPrimeName, ap);
                    break;
                case SectionWormholeResolve:
                    SetupWormholeResolve();
                    break;
                default:
                    RevealBoss(ap, Center, 0, true);
                    HideBoss(Cc);
                    HideBoss(Bj);
                    break;
            }

            if (section > 0)
                Engage(ap, section == SectionWormholeResolve ? EnmityFollowMode.Disabled : EnmityFollowMode.MoveAndFace);
            // 〔記錄檔〕+129.19 ST 挑釁之後到 P3 結束都是 ST 拿仇恨。
            if (section >= SectionWormhole && ap != null && ap.IsActive)
                ap.SetPartyEnmity(85, 100, 20, 20, 25, 25, 25, 25);
            // 〔記錄檔〕+94.02 全員獲得英格瑪秘典（9999 秒，P4 要用）。
            if (section >= SectionBeam2)
                foreach (var slot in AliveSlots.ToArray())
                    Status(slot, StatusId.英格瑪秘典_862, 0, ap);

            // 只有純播放模式才把原始曲線的最後 1 HP 視為倒下。
            _alexanderHealth = TrackHealth("至尊亞歷山大", ap, TeaDamageData.AlexanderPrime, ResolveJudgment, mayDieEarly: true);
            _alexanderHealth.DamageDeadline = DivineJudgmentCastEnd;
            _alexanderHealth.ReplayEndsAtOne = !DamageActive;

            ResumeMovement(section);
        }

        /// <summary>
        /// 審查修正（2026-12-16）：從中途的段落開始時，段落開始前的最後一個走位指令被略過了，模擬隊員只會隨意走動。
        /// 照時間軸補發那一個指令（位置與停留的時間相同）〔自訂〕。
        /// </summary>
        private void ResumeMovement(int section)
        {
            switch (section)
            {
                case SectionBeam1:
                case SectionInception:
                    LineUpForBeam(1, 53.5, Vector2.Zero);
                    break;
                case SectionBeam2:
                    LineUpForBeam(0, 130.6, Vector2.Zero);
                    break;
                case SectionWormholeResolve:
                    var start = SectionList[SectionWormholeResolve].At - SectionLeadIn;
                    for (var slot = 0; slot < 8 && slot < _numbers.Length; slot++)
                    {
                        var plan = WormholePlan(_numbers[slot], _westPoolSouth, _wormholeBruteJusticeEast);
                        for (var i = plan.Count - 1; i >= 0; i--)
                        {
                            if (plan[i].At > start)
                                continue;
                            Go(slot, plan[i].Spot, i + 1 < plan.Count ? plan[i + 1].At : 178.3, WormholeSpotRadius(_numbers[slot], _wormholeBruteJusticeEast));
                            break;
                        }
                    }
                    break;
                case SectionJudgment:
                    LineUpForMegaholy();
                    break;
            }
        }

        private void PlaceTemporalBosses(bool appear)
        {
            // 繁中服分支（2026-12-19）：CC、BJ 的左右照這一輪抽到的（原本固定 CC 在東）。
            var bosses = new[]
            {
                (Ap, TemporalAlexander),
                (Cc, TemporalCruiseChaser(_temporalCruiseChaserEast)),
                (Bj, TemporalBruteJustice(_temporalCruiseChaserEast)),
            };
            foreach (var (boss, position) in bosses)
            {
                if (boss == null || !boss.IsActive)
                    continue;
                RestoreBoss(boss);
                RevealBoss(boss, World(position), 0, false);
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                if (appear)
                    Play(boss, AppearTimeline);
            }
        }

        /// <summary>
        /// 首領出場（同 <see cref="TeaPreset.ShowBoss"/>，position 是世界座標），並記一次出現（見 <see cref="_revealCount"/>）。
        /// 本預設讓首領出場一律經過這裡。
        /// </summary>
        private void RevealBoss(SimActor boss, Vector2 position, float heading, bool targetable)
        {
            if (boss == null || !boss.IsActive)
                return;
            _revealCount[boss] = RevealCount(boss) + 1;
            ShowBoss(boss, position, heading, targetable);
        }

        private int RevealCount(SimActor boss) => _revealCount.TryGetValue(boss, out var count) ? count : 0;

        /// <summary>
        /// 首領在新位置出現並播放出現動作（1E43）。position 以場地中心為原點。
        /// 繁中服分支（2026-12-19）規則：播完整段消失動作（1E39，<see cref="Vanish"/>）的首領，重新出現一律用這個，不能只用 ShowBoss
        /// 〔推論：記錄檔的隱藏是 261 行 ModelStatus 16384（0x4000），沒有對應的封包，看起來是客戶端在動作結束時自己隱藏的；
        /// 模擬的 DisableDraw 設的是 0x800，EnableDraw 不一定能清掉客戶端自己設的隱藏〕。
        /// </summary>
        private void Appear(SimActor boss, Vector2 position, float heading, bool targetable = false)
        {
            if (boss == null || !boss.IsActive)
                return;
            RevealBoss(boss, World(position), heading, targetable);
            Play(boss, AppearTimeline);
        }

        /// <summary>
        /// 首領播放消失動作（1E39），播完才隱藏並移到場外（<see cref="VanishSeconds"/>）。這段期間首領又出現（<see cref="RevealBoss"/>）時不隱藏。
        /// beforeHide 在隱藏前執行（例如清掉 BJ 旋轉的模型狀態）。之後要用 <see cref="Appear"/> 出現。
        /// </summary>
        private void Vanish(SimActor boss, Action beforeHide = null)
        {
            if (boss == null || !boss.IsActive)
                return;
            if (boss == Ap)
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.SetTargetable(false);
            Play(boss, VanishTimeline);
            var revealed = RevealCount(boss);
            Scheduler.ScheduleAfter(VanishSeconds(boss), () =>
            {
                if (RevealCount(boss) != revealed)
                    return;
                beforeHide?.Invoke();
                HideBoss(boss);
            }, "首領消失");
        }

        private double VanishSeconds(SimActor boss)
            => boss == Ap ? AlexanderVanishSeconds : boss == Cc ? CruiseChaserVanishSeconds : BruteJusticeVanishSeconds;

        private static void Turn(SimActor actor, float heading)
        {
            if (actor != null && actor.IsActive)
                actor.ActorSetPos(actor.Pos3D, heading);
        }

        // ── 走位 ──

        /// <summary>模擬隊員（含示範替身）立刻出發到 position（以場地中心為原點），到了之後停到 hold（時間軸秒數）。</summary>
        private void Go(int slot, Vector2 position, double hold, float radius = 0.3f)
        {
            if (!IsAlive(slot))
                return;
            var from = Scene.Party[slot].Pos - Center;
            var arrive = Now + Vector2.Distance(from, position) / RunSpeed + 0.5;
            Move(slot, Spot(World(position), radius), arrive, Math.Max(arrive, hold), urgent: true);
        }

        private void LineUpForBeam(int tank, double hold, Vector2 origin)
        {
            var ap = Ap;
            if (ap == null || !ap.IsActive)
                return;
            var radius = ap.Entity.HitboxRadius;
            GoAll(slot => PrimeBeamSpot(slot, tank, radius, origin), hold, 0.15f);
        }

        private void LineUpForMegaholy()
        {
            var ap = Ap;
            var top = SlotOf(TopEnmity(ap));
            var pull = IsTank(top) ? PrimePullSpot(ap.Entity.HitboxRadius, ap.Pos - Center) : Vector2.Zero;
            GoAll(slot => slot == top && IsTank(slot) ? pull : MegaholySpot(slot), 205.0);
        }

        // 固定轉場從讀條開始鎖住，避免讀完到消失之間又追著坦克跑。
        private protected void CastBeforeDeparture(ActionId id, float duration)
        {
            var ap = Ap;
            if (ap == null || !ap.IsActive)
                return;
            ap.FollowTopEnmity = EnmityFollowMode.Disabled;
            CastFrom(ap, id, duration);
        }

        private protected void GoAll(Func<int, Vector2> position, double hold, float radius = 0.3f)
        {
            for (var slot = 0; slot < Scene.Party.Count && slot < 8; slot++)
                Go(slot, position(slot), hold, radius);
        }

        /// <summary>給練習者看的提示（示範模式下不顯示）。</summary>
        private void Hint(string message)
        {
            if (!IsDemo)
                GameChat.SendEcho(message, playSound: false);
        }

        /// <summary>以北為上的八個方位。</summary>
        private static string Direction(Vector2 position)
        {
            var names = new[] { "北", "東北", "東", "東南", "南", "西南", "西", "西北" };
            var angle = Math.Atan2(position.X, -position.Y);
            var index = (int)Math.Round(angle / (Math.PI / 4));
            return names[(index % 8 + 8) % 8];
        }

        // ── 判定的共用 ──

        private static int[] Hits(ActionArea area, Vector2 origin, float heading, Vector2?[] positions)
            => Enumerable.Range(0, positions.Length)
                .Where(slot => positions[slot].HasValue && area.Contains(positions[slot].Value, origin, heading))
                .ToArray();

        /// <summary>
        /// 目標照 kind 的規則吃這一下；其他被打到的人是被波及（回報失誤）。
        /// 繁中服分支（2026-12-19）：首領傷害。原本叫 JudgeHits，和基底共用的 JudgeHits 同名，改名並經過基底的 JudgeHits：
        /// 勾選時只有該吃的目標（判定後還活著）扣 action 的首領傷害，扣完才附加 apply；被波及的人照原本的處罰（易傷與傷害降低，或致死），
        /// 不另外扣（同 TeaP1：機制判定失敗本來就會處罰，不重複扣血）。incoming 為 false 時誰都不扣（例如電漿球到時間還沒碰到人、全場大爆炸）。
        /// 沒勾選時照原本的順序（每個人判定完馬上附加），行為不變。scale：首領傷害是資料的幾倍（繁中服分支，2026-12-20：時空潛行的超級跳躍）。
        /// </summary>
        private void JudgeTargetedHits(IEnumerable<int> hits, int target, string mechanic, string strayReason, HitKind kind, SimActor source,
            Action<int> apply, ActionId action, bool incoming = true, double scale = 1)
        {
            JudgeHits(hits, slot =>
            {
                if (slot == target)
                    return JudgeIntended(slot, mechanic, kind, source);
                TakeStrayHit(slot, mechanic, strayReason, kind, source, apply: apply);
                return false;
            }, slot => incoming && slot == target, apply, action, source, scale: scale);
        }

        /// <summary>
        /// 該吃這一下的人的判定（首領傷害版的 TakeIntendedHit，繁中服分支 2026-12-19）：身上的易傷會致死就陣亡（規則 2）並回傳 false；
        /// 否則回傳 true，機制的狀態由 JudgeHits 的 after 附加（勾選首領傷害時在扣完血之後）。已陣亡回傳 false。
        /// </summary>
        private bool JudgeIntended(int slot, string mechanic, HitKind kind, SimActor source)
        {
            if (!IsAlive(slot))
                return false;
            if (!LethalVulnerability(slot, kind))
                return true;
            PunishHit(slot, mechanic, "身上還有易傷又被打中。", source, lethal: true);
            return false;
        }

        /// <summary>
        /// slots 都是該吃這一下的人（首領傷害版的 TakeIntendedHit 迴圈，繁中服分支 2026-12-19）：逐人 JudgeIntended，勾選首領傷害時
        /// 活下來的人扣 action 的首領傷害（shared：分攤，照判定前還活著的人數分，含這一下被判陣亡的人，同 TeaPreset.JudgeHits），再附加 apply。
        /// 沒勾選時每個人判定完馬上附加，行為不變。
        /// 繁中服分支（2026-12-20，保底與責任）：planned：分攤預定的成員（見 TeaPreset.JudgeHits）。
        /// </summary>
        private void IntendedHits(IEnumerable<int> slots, string mechanic, HitKind kind, SimActor source, Action<int> apply, ActionId action,
            bool shared = false, int[] planned = null)
            => JudgeHits(slots, slot => JudgeIntended(slot, mechanic, kind, source), slot => true, apply, action, source, shared, planned: planned);

        /// <summary>全隊的傷害演出（<see cref="TeaPreset.Raidwide"/>）加上首領傷害（繁中服分支，2026-12-19；沒勾選時只有演出，行為不變）。出招者不在時都不做。</summary>
        private void IncomingRaidwide(SimActor source, ActionId action)
        {
            if (source == null || !source.IsActive)
                return;
            Raidwide(source, action);
            IncomingHit(action, AliveParty, source);
        }

        private Action<int> VulnerabilityApplier(SimActor source, float magic, float physical)
            => slot =>
            {
                Status(slot, StatusId.魔法受傷加重, magic, source);
                Status(slot, StatusId.物理受傷加重, physical, source);
            };

        private void ClearAll(int slot, StatusId status)
        {
            for (var i = 0; i < 4 && slot < Scene.Party.Count && Scene.Party[slot].IsActive && Scene.Party[slot].Entity.HasStatus(status); i++)
                ClearStatus(slot, status);
        }

        private static StatusId? VerdictStatus(Verdict verdict)
        {
            switch (verdict)
            {
                case Verdict.Restraining:
                    return StatusId.判決確定禁止接近命令;
                case Verdict.HouseArrest:
                    return StatusId.判決確定強制接近命令;
                case Verdict.Aggravated:
                    return StatusId.判決確定加重罪;
                case Verdict.Shared:
                    return StatusId.判決確定集團罪;
                default:
                    return null;
            }
        }

        private static string VerdictName(Verdict verdict)
        {
            switch (verdict)
            {
                case Verdict.Restraining:
                    return "禁止接近命令";
                case Verdict.HouseArrest:
                    return "強制接近命令";
                case Verdict.Aggravated:
                    return "加重罪";
                case Verdict.Shared:
                    return "集團罪";
                default:
                    return "沒有判決";
            }
        }

        /// <summary>〔記錄檔〕連線編號：禁止接近 001D、強制接近 001C。</summary>
        private const uint RestrainingTether = 0x1D, HouseArrestTether = 0x1C;

        private void GiveVerdicts(Verdict[] verdicts, SimActor source)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var status = VerdictStatus(verdicts[slot]);
                if (status.HasValue)
                    Status(slot, status.Value, 0, source);
            }
            TetherPair(verdicts, Verdict.Restraining, RestrainingTether);
            TetherPair(verdicts, Verdict.HouseArrest, HouseArrestTether);
        }

        private void TetherPair(Verdict[] verdicts, Verdict kind, uint tether)
        {
            var pair = Enumerable.Range(0, 8).Where(slot => verdicts[slot] == kind).ToArray();
            if (pair.Length == 2 && IsAlive(pair[0]) && IsAlive(pair[1]))
                Tether(Scene.Party[pair[0]], Scene.Party[pair[1]], tether);
        }

        private void ClearVerdicts(Verdict[] verdicts)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var status = VerdictStatus(verdicts[slot]);
                if (status.HasValue)
                    ClearAll(slot, status.Value);
                if (slot < Scene.Party.Count)
                    Untether(Scene.Party[slot]);
            }
        }

        /// <summary>
        /// 誓約神判（4863）：連線的兩人距離不對就雙雙陣亡〔BossMod：TEAEnums 的註解，強制接近 5.34 米、禁止接近 25.45 米都致死；記錄檔只有成功時傷害 1〕。
        /// </summary>
        private void ResolveTether(Verdict[] verdicts, Verdict kind, Vector2?[] positions, int helper)
        {
            var pair = Enumerable.Range(0, 8).Where(slot => verdicts[slot] == kind).ToArray();
            if (pair.Length != 2 || !positions[pair[0]].HasValue || !positions[pair[1]].HasValue)
                return;
            var distance = Vector2.Distance(positions[pair[0]].Value, positions[pair[1]].Value);
            for (var i = 0; i < 2; i++)
                Scene.TargetEffect(ActionId.誓約神判, pair[i], PartyActors(new[] { pair[i] }), helper + i);
            if (TetherSatisfied(kind, distance))
            {
                // 繁中服分支（2026-12-19）：首領傷害，距離對了兩人各吃一下誓約神判（沒勾選時不做事）。距離不對的照原本雙雙陣亡，不另外扣。
                CheckRepeatDamage(ActionId.誓約神判, pair, Ap);
                IncomingHit(ActionId.誓約神判, PartyActors(pair), Ap);
                return;
            }
            var reason = kind == Verdict.Restraining
                ? FormattableString.Invariant($"禁止接近命令的兩人只相距 {distance:0.0} 米（要 {RestrainingMinDistance:0} 米以上）。")
                : FormattableString.Invariant($"強制接近命令的兩人相距 {distance:0.0} 米（要 {HouseArrestMaxDistance:0} 米以內）。");
            foreach (var slot in pair)
                PunishHit(slot, "誓約神判", reason, Ap, lethal: true);
        }

        // ── 時間停止（0～+19.22）──

        private void TemporalStasis(SimTimeline timeline)
        {
            timeline.At(0, () => CastFrom(Ap, ActionId.時間停止, 7.7f), "至尊亞歷山大讀時間停止");
            // 〔記錄檔〕判決的狀態與連線在 −0.09 出現（9999 秒，+10.93 消失），這裡放在零點（串接時也會給）。
            timeline.At(0, () =>
            {
                GiveVerdicts(_temporal, Ap);
                if (IsAlive(Self))
                    Hint($"【時間停止】你的判決：{VerdictName(_temporal[Self])}。這一輪 CC 在{CruiseChaserSide}、BJ 在{BruteJusticeSide}。" +
                        TemporalAdvice(_temporal[Self], IsTankHealer(Self), _temporalCruiseChaserEast));
            }, "時間停止：判決與連線");
            timeline.At(0.5, () => GoAll(slot => TemporalSpot(_temporal[slot], IsTankHealer(slot), _temporalCruiseChaserEast), 18.6),
                "時間停止：模擬隊員就位");
            timeline.At(7.98, () => Bgm(Scene.P3时停.BGM), "時間停止的音樂");
            timeline.At(FreezeStart, Freeze, "時間停止：全員凍結");
            timeline.At(10.93, () => ClearVerdicts(_temporal), "時間停止：判決狀態消失");
            timeline.At(11.02, ResolveTemporalVerdicts, "時間停止：誓約神判、重罰神判");
            timeline.At(13.02, () => TemporalAlphaSword(), "時間停止：CC 阿爾法之劍 1");
            timeline.At(13.29, () => TemporalFlamethrower(), "時間停止：BJ 大火炎放射 1");
            // 繁中服分支（2026-12-19）：三者的消失節點原本放在記錄檔「模型已經隱藏」的時間（+14.82、+16.77、+18.74），
            // 改成播放消失動作（1E39）的時間〔記錄檔：+13.15、+16.27、+17.70〕，隱藏由 Vanish 在動作播完後執行。
            timeline.At(13.15, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(14.09, () => TemporalAlphaSword(), "時間停止：CC 阿爾法之劍 2");
            timeline.At(15.16, () => TemporalAlphaSword(), "時間停止：CC 阿爾法之劍 3");
            timeline.At(15.60, () => TemporalFlamethrower(), "時間停止：BJ 大火炎放射 2");
            timeline.At(16.27, () => Vanish(Cc), "CC 消失");
            timeline.At(17.70, () => Vanish(Bj), "BJ 消失");
            timeline.At(FreezeEnd, Unfreeze, "時間停止解除");
            timeline.At(18.6, () => LineUpForBeam(1, 53.5, Vector2.Zero), "神罰射線（第一輪）：模擬隊員就位");
            timeline.At(19.05, () => Appear(Ap, Vector2.Zero, 0), "至尊亞歷山大出現在中心");
            timeline.At(19.22, () =>
            {
                var ap = Ap;
                if (ap == null || !ap.IsActive)
                    return;
                // 繁中服分支（2026-12-19，問題 17）：可以選中時列回敵人列表（+13.15 消失時被 HideBoss 移出）。
                SetBossTargetable(ap, true);
                Engage(ap, EnmityFollowMode.MoveAndFace);
            }, "至尊亞歷山大可選中");
        }

        /// <summary>
        /// 時間停止的站位提示。內側站位固定，招式依 CC 和 BJ 的位置決定。
        /// 場標〔記錄檔〕：B 在東、D 在西。
        /// </summary>
        private static string TemporalAdvice(Verdict verdict, bool tankHealer, bool cruiseChaserEast)
        {
            var cc = cruiseChaserEast ? "東" : "西";
            var bj = cruiseChaserEast ? "西" : "東";
            var bjMarker = cruiseChaserEast ? "D" : "B";
            switch (verdict)
            {
                case Verdict.Restraining:
                    return tankHealer
                        ? $"和連線的 DPS 拉開 30 米以上：你站最{bj}邊（{bjMarker} 外側，BJ 那一側）。"
                        : $"和連線的坦補拉開 30 米以上：你站最{cc}邊（CC 外側），吃 CC 第三刀。";
                case Verdict.Aggravated:
                    return $"身上會有易傷：躲到最{bj}邊（{bjMarker} 外側，BJ 那一側），離 CC、BJ 都遠。";
                default:
                    var tethered = verdict == Verdict.HouseArrest;
                    var side = tethered ? "和連線的人靠在一起，站東側" : "站西側";
                    var bait = tethered == cruiseChaserEast ? "CC 的刀" : "大火炎放射";
                    return $"{side}首領偏{(tankHealer ? "北" : "南")}，吃{bait}。";
            }
        }

        private void Freeze()
        {
            // 〔記錄檔〕+9.10 全員 45F 時間停止 9 秒；場地效果 1 號播放 20／保存 10、2 號播放 80／保存 40。
            MapEffect(1, 0x20, 0x10);
            MapEffect(2, 0x80, 0x40);
            // 〔推論〕記錄檔沒有天氣；照原作者 Scene 的「P3 時停」（天氣 72）在凍結時換天氣，解除時換回「P3」（天氣 71）。
            Weather(Scene.P3时停.Weather);
            _frozen = RelativePositions();
            _bladeTargets.Clear();
            _freezeLocked = FreezeParty(StatusId.時間停止_45F, (float)(FreezeEnd - FreezeStart), Ap);
            if (!_freezeLocked && !IsDemo)
                GameChat.SendEcho("【時間停止】模擬無法鎖住你的移動：請停在原地。之後的判定一律用此刻的位置，移動了會記一次失誤。", playSound: true);
        }

        /// <summary>凍結期間的判定位置：凍結那一刻的位置（之後陣亡的人不算）。</summary>
        private Vector2?[] FrozenPositions()
        {
            var current = RelativePositions();
            if (_frozen == null)
                return current;
            return Enumerable.Range(0, 8).Select(slot => current[slot].HasValue ? _frozen[slot] ?? current[slot] : null).ToArray();
        }

        private void Unfreeze()
        {
            // 〔記錄檔〕+18.10 音樂 2D5；場地效果 1 號播放 2／保存 1、2 號播放 20／保存 1。
            Bgm(Scene.P3.BGM);
            Weather(Scene.P3.Weather);
            MapEffect(1, 2, 1);
            MapEffect(2, 0x20, 1);
            if (_freezeLocked || IsDemo || _frozen == null || !_frozen[Self].HasValue || !IsAlive(Self))
                return;
            var moved = Vector2.Distance(RelativePosition(Self).Value, _frozen[Self].Value);
            if (moved > 1)
                Report(MechanicError.Rule("時間停止", new[] { Self },
                    FormattableString.Invariant($"時間停止期間移動了 {moved:0.0} 米（實戰不能移動；判定已改用凍結那一刻的位置）。")).WithAttribution(new[] { Self }));
        }

        private void ResolveTemporalVerdicts()
        {
            var ap = Ap;
            var positions = FrozenPositions();
            ResolveTether(_temporal, Verdict.Restraining, positions, 0);
            ResolveTether(_temporal, Verdict.HouseArrest, positions, 2);
            // 〔記錄檔〕重罰神判附加魔法受傷加重 4 秒＋物理受傷加重 11 秒，凍結期間不計時（FrozenSeconds）。
            var now = Now;
            var helper = 4;
            foreach (var slot in Enumerable.Range(0, 8).Where(slot => _temporal[slot] == Verdict.Aggravated && IsAlive(slot)).ToArray())
            {
                Scene.TargetEffect(ActionId.重罰神判, slot, PartyActors(new[] { slot }), helper++);
                // 繁中服分支（2026-12-19）：首領傷害（重罰神判），沒勾選時同原本的 TakeIntendedHit。
                IntendedHits(new[] { slot }, "重罰神判", HitKind.Default, ap, VulnerabilityApplier(ap, FrozenSeconds(4, now), FrozenSeconds(11, now)),
                    ActionId.重罰神判);
            }
        }

        /// <summary>
        /// 時間停止的阿爾法之劍〔記錄檔〕：CC 依離它最近的順序打三個人（第 6 次 H1→D1→D2），每下附加魔法＋物理受傷加重 5 秒（凍結期間不計時）。
        /// 每一刀打「還沒被這一輪打過、離 CC 最近」的人〔推論：和記錄檔的順序一致〕。扇形範圍內的其他人是被波及。
        /// </summary>
        private void TemporalAlphaSword()
        {
            var cc = Cc;
            var positions = FrozenPositions();
            // 繁中服分支（2026-12-19）：CC 的位置照這一輪的左右。
            var origin = TemporalCruiseChaser(_temporalCruiseChaserEast);
            var target = NearestEligible(positions, origin, slot => _bladeTargets.Contains(slot));
            if (target < 0 || cc == null || !cc.IsActive)
                return;
            _bladeTargets.Add(target);
            var heading = HeadingTo(origin, positions[target].Value);
            var hits = Hits(AlphaSwordArea, origin, heading, positions);
            Turn(cc, heading);
            cc.ExecuteActionEffect(ActionId.阿爾法之劍_486B, Scene.Party[target], heading, PartyActors(hits));
            var now = Now;
            JudgeTargetedHits(hits, target, "阿爾法之劍", "被打別人的阿爾法之劍掃到。", HitKind.Default, cc,
                VulnerabilityApplier(cc, FrozenSeconds(5, now), FrozenSeconds(5, now)), ActionId.阿爾法之劍_486B);
        }

        private void TemporalFlamethrower()
            => Flamethrower(TemporalBruteJustice(_temporalCruiseChaserEast), FrozenPositions(), frozen: true, groupAllowed: false);

        /// <summary>
        /// 大火炎放射（486C）：BJ 打離它最近、而且沒有火屬性耐性大幅降低的人〔推論：記錄檔裡每一下都避開有 832 的人〕，附加 832 六秒。
        /// groupAllowed 為 true 時扇形裡的人都算該吃（時空潛行第三下打人群，記錄檔兩次都這樣，是打法）。
        /// </summary>
        private void Flamethrower(Vector2 origin, Vector2?[] positions, bool frozen, bool groupAllowed)
        {
            var bj = Bj;
            var target = NearestEligible(positions, origin, slot => HasStatus(slot, StatusId.火屬性耐性大幅降低));
            if (target < 0 || bj == null || !bj.IsActive)
                return;
            var heading = HeadingTo(origin, positions[target].Value);
            var hits = Hits(FlamethrowerArea, origin, heading, positions);
            Turn(bj, heading);
            bj.ExecuteActionEffect(ActionId.大火炎放射_486C, Scene.Party[target], heading, PartyActors(hits));
            var now = Now;
            Action<int> apply = slot => Status(slot, StatusId.火屬性耐性大幅降低, frozen ? FrozenSeconds(6, now) : 6, bj);
            if (groupAllowed)
            {
                // 繁中服分支（2026-12-19）：首領傷害，扇形裡每個人各吃一份（不是分攤）。
                IntendedHits(hits, "大火炎放射", HitKind.Flamethrower, bj, apply, ActionId.大火炎放射_486C);
                return;
            }
            JudgeTargetedHits(hits, target, "大火炎放射", "被打別人的大火炎放射燒到。", HitKind.Flamethrower, bj, apply, ActionId.大火炎放射_486C);
        }

        // ── 神罰射線＋神聖火焰 ──

        /// <summary>〔記錄檔〕行屍走肉（810）；觸發後變成死而不僵（811），模擬沒有這個轉換。</summary>
        private const uint LivingDead = 810;
        /// <summary>首領傷害：提早開的無敵結束後，神聖火焰還算有無敵的秒數（繁中服分支，2026-12-20，見 HolyFlame）〔自訂〕。</summary>
        private const double EarlyInvulnerabilityGrace = 0.5;

        private void BeamRound(SimTimeline timeline, int round, int tank, double provokeAt, double castAt, double hitAt, double invulnerabilityAt,
            double[] flames, double handBackAt)
        {
            var name = round == 1 ? "神罰射線（第一輪）" : "神罰射線（第二輪）";
            var other = 1 - tank;
            timeline.At(provokeAt, () =>
            {
                SimulatedProvoke(tank, Ap);
                if (tank == Self && IsAlive(Self) && !IsSimulated(Self))
                    Hint($"【{name}】你要吃神罰射線：現在挑釁至尊亞歷山大，拿到仇恨第一。");
            }, $"{name}：{Roles[tank]} 挑釁");
            timeline.At(castAt, () =>
            {
                var ap = Ap;
                _beamTarget = SlotOf(TopEnmity(ap));
                _beamTank = tank;
                if (ap != null && ap.IsActive && Vector2.DistanceSquared(ap.Pos, Center) > 1f)
                    LineUpForBeam(tank, round == 1 ? 53.5 : 130.6, ap.Pos - Center);
                CastFrom(ap, ActionId.神罰射線, 4.7f, target: _beamTarget >= 0 ? Scene.Party[_beamTarget] : null);
                if (_beamTarget >= 0 && _beamTarget != tank && IsAlive(tank))
                    Report(MechanicError.Rule(name, new[] { _beamTarget },
                        $"{Roles[tank]} 沒有挑釁拿到仇恨第一，神罰射線改打 {Roles[_beamTarget]}。").WithAttribution(new[] { tank }));
                if (_beamTarget == Self)
                {
                    // 繁中服分支（2026-12-20，審查修正）：勾選首領傷害時射線本身也要扣血（坦克未減傷約 1.38 倍血量〔FF Logs〕），提示改成命中前就要處理。
                    // 沒勾選時同原本。
                    if (IncomingActive)
                        Hint(FormattableString.Invariant(
                            $"【神罰射線】目標是你：射線本身約 1.4 倍血量，命中（約 {hitAt - castAt:0} 秒後）前要開減傷或無敵；之後三下神聖火焰的傷害遠超過血量，一定要開無敵（10 秒的無敵在命中前 {hitAt - EarlyInvulnerabilityAt(round - 1):0.0} 秒左右開，可以同時蓋住射線和三下火焰）。"));
                    else
                        Hint("【神罰射線】目標是你：之後三下神聖火焰的傷害遠超過血量，一定要開無敵。");
                }
            }, $"{name}：讀條（打仇恨第一）");
            // 繁中服分支（2026-12-20，審查修正）：勾選首領傷害時，模擬的坦克在命中前開無敵（射線本身未減傷約 1.38 倍坦克血量〔FF Logs〕）。
            // 原本的時間在命中之後，只蓋神聖火焰；紀錄裡各配置的無敵時間與誰吃哪一輪不一（配置 C 兩位坦克的順序和模擬相反，
            // 配置 B 第一輪、D 第二輪在命中後才開），照紀錄的減傷吃射線時，打法正確的模擬坦克也可能被射線打死。
            // 10 秒的無敵蓋住命中與第三下神聖火焰（EarlyInvulnerabilityAt）〔自訂〕。沒勾選時不排這個節點（時間軸和原本相同，照原本在命中後開）；
            // 選項在建立時間軸之前已經決定（最上層的選項），執行時再檢查一次。
            if (IncomingActive)
                timeline.At(EarlyInvulnerabilityAt(round - 1), () => UseEarlyInvulnerability(round - 1), $"{name}：模擬坦克開無敵（首領傷害，命中前）");
            timeline.At(hitAt, ChasteningHeat, $"{name}：命中");
            // 〔記錄檔〕第一輪 ST 在 +32.35 開神聖領域。第二輪 MT 在 +117.94 開行屍走肉，但模擬沒有死而不僵，
            // 為了讓三下神聖火焰都在無敵時間內，模擬的 MT 改在 +123.75 開〔自訂〕。
            timeline.At(invulnerabilityAt, () => UseSimulatedInvulnerability(round - 1), $"{name}：模擬坦克開無敵");
            for (var i = 0; i < flames.Length; i++)
                timeline.At(flames[i], HolyFlame, $"{name}：神聖火焰 {i + 1}");
            timeline.At(handBackAt, () =>
            {
                SimulatedProvoke(other, Ap);
                if (other == Self && IsAlive(Self) && !IsSimulated(Self))
                    Hint($"【{name}】神聖火焰結束：現在挑釁，把至尊亞歷山大接回來。");
            }, $"{name}：{Roles[other]} 挑釁接回");
        }

        private void ChasteningHeat()
        {
            var ap = Ap;
            if (!IsAlive(_beamTarget))
                _beamTarget = SlotOf(TopEnmity(ap));
            var target = _beamTarget;
            if (target < 0 || ap == null || !ap.IsActive)
                return;
            var positions = RelativePositions();
            var hits = Hits(ChasteningHeatArea, positions[target].Value, 0, positions);
            ap.ExecuteActionEffect(ActionId.神罰射線, Scene.Party[target], null, PartyActors(hits));
            // 〔記錄檔〕神罰射線附加魔法受傷加重 10 秒。
            // 繁中服分支（2026-12-19，稽核）：約 6.5 萬〔攻略〕，〔FF Logs〕坦克未減傷約 6.4 萬；非坦克（血量約 2.9 萬）被打到即死（規則 3），
            // 仇恨第一是非坦克時也一樣。坦克被波及照原本的規則（易傷與傷害降低）。
            Action<int> apply = slot => Status(slot, StatusId.魔法受傷加重, 10, ap);
            foreach (var slot in hits.ToArray())
            {
                if (!IsTank(slot))
                    TakeStrayHit(slot, "神罰射線", slot == target ? "非坦克吃到神罰射線（傷害遠超過血量）。" : "站在坦克旁邊被神罰射線打到（傷害遠超過血量）。",
                        HitKind.Default, ap, lethal: true);
                else if (slot == target)
                {
                    // 繁中服分支（2026-12-20，審查修正）：首領傷害，模擬坦克要在命中前開無敵卻開不了時（模擬的限制）不扣射線的傷害，同神聖火焰不判定他。
                    if (IncomingActive && _invulnerabilityFailed[slot] && IsSimulated(slot))
                    {
                        TakeIntendedHit(slot, "神罰射線", HitKind.Default, ap, apply);
                        continue;
                    }
                    // 繁中服分支（2026-12-19）：首領傷害（坦克未減傷約 1.38 倍血量〔FF Logs〕，要自己開減傷或無敵），沒勾選時同原本的 TakeIntendedHit。
                    IntendedHits(new[] { slot }, "神罰射線", HitKind.Default, ap, apply, ActionId.神罰射線);
                }
                else
                    TakeStrayHit(slot, "神罰射線", "站在坦克旁邊被神罰射線打到。", HitKind.Default, ap, apply: apply);
            }
        }

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-20，審查修正）：神罰射線命中前，模擬的坦克先開無敵（round：0 第一輪、1 第二輪；時間見 TeaP3Data.EarlyInvulnerabilityAt）。
        /// 沒勾選首領傷害、目標不是活著的模擬坦克、或射線打到的不是該吃的坦克（他沒準備無敵，同 UseSimulatedInvulnerability）時不做事。
        /// 身上已經有無敵（例如示範模式照紀錄放了）時也重開一次，讓結束時間一定蓋住第三下神聖火焰。開不了時同原本：這一輪射線與神聖火焰不判定他（模擬的限制）。
        /// </summary>
        private void UseEarlyInvulnerability(int round)
        {
            if (!IncomingActive)
                return;
            var slot = _beamTarget;
            if (!IsAlive(slot) || !IsSimulated(slot) || !IsTank(slot) || slot != _beamTank)
                return;
            var used = false;
            try
            {
                used = Scene.Party[slot].UseInvulnerability();
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"模擬的 {Roles[slot]} 開無敵失敗：{error.Message}");
            }
            if (used)
            {
                _earlyInvulnerabilitySlot[round] = slot;
                _earlyInvulnerableUntil[slot] = Now + InvulnerabilitySeconds;
                return;
            }
            _invulnerabilityFailed[slot] = true;
            _host.LogWarning($"模擬的 {Roles[slot]} 無法開無敵，這一輪神罰射線與神聖火焰不判定他（首領傷害也不扣）。");
        }

        /// <summary>原本的模擬坦克開無敵（命中後，只蓋神聖火焰）。round：0 第一輪、1 第二輪。</summary>
        private void UseSimulatedInvulnerability(int round)
        {
            var slot = _beamTarget;
            if (!IsAlive(slot) || !IsSimulated(slot) || !IsTank(slot))
                return;
            // 繁中服分支（2026-12-20，審查修正）：首領傷害，這一輪已經在命中前開過無敵的同一個人不再開（10 秒已經蓋住三下神聖火焰）。
            if (_earlyInvulnerabilitySlot[round] == slot)
                return;
            // 該吃的坦克沒挑釁、射線打到這位模擬坦克：他沒有準備無敵（見 _beamTank）。
            if (IsAlive(_beamTank) && slot != _beamTank)
            {
                _host.LogSim($"神罰射線打到的是 {Roles[slot]}（該吃的是 {Roles[_beamTank]}），{Roles[slot]} 沒有準備無敵。");
                return;
            }
            var used = false;
            try
            {
                used = Scene.Party[slot].UseInvulnerability();
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"模擬的 {Roles[slot]} 開無敵失敗：{error.Message}");
            }
            if (used)
                return;
            // 模擬的限制（例如職業沒有可用的無敵）：不讓模擬隊員因此陣亡，神聖火焰不判定他。
            _invulnerabilityFailed[slot] = true;
            _host.LogWarning($"模擬的 {Roles[slot]} 無法開無敵，這一輪神聖火焰不判定他。");
        }

        /// <summary>
        /// 神聖火焰（4A82）：至尊亞歷山大朝吃射線的坦克放扇形〔BossMod：DivineSpear 24.2 米、90 度〕。
        /// 〔記錄檔〕第二輪 MT 吃到 71k→88k→100k，遠超過血量：目標沒有無敵就陣亡（規則 3），扇形裡的其他人也一樣。
        /// 無敵看練習者身上真正的狀態；行屍走肉期間被打到時，之後 10 秒當作死而不僵仍然有效〔推論：模擬沒有這個轉換〕。
        /// </summary>
        private void HolyFlame()
        {
            var ap = Ap;
            var target = _beamTarget;
            if (!IsAlive(target) || ap == null || !ap.IsActive)
                return;
            var positions = RelativePositions();
            // 一仇可以移動首領，每一發都重新取扇形原點；射線本身仍以被點名者為圓心。
            var origin = ap.Pos - Center;
            var heading = HeadingTo(origin, positions[target].Value);
            var hits = Hits(DivineSpearArea, origin, heading, positions);
            ap.ExecuteActionEffect(ActionId.神聖火焰, Scene.Party[target], heading, PartyActors(hits));
            foreach (var slot in hits)
            {
                if (slot != target)
                {
                    TakeStrayHit(slot, "神聖火焰", "被神聖火焰掃到（傷害遠超過血量）。", HitKind.Default, ap, lethal: true);
                    continue;
                }
                var actor = Scene.Party[slot];
                if (actor.Entity.HasStatus(LivingDead))
                    _walkingDeadUntil[slot] = Math.Max(_walkingDeadUntil[slot], Now + 10);
                // 繁中服分支（2026-12-20，審查修正）：首領傷害，模擬坦克在命中前開的無敵（UseEarlyInvulnerability）到第三下神聖火焰只剩約 0.3 秒，
                // 多給 0.5 秒寬限（EarlyInvulnerabilityGrace），排程稍微延遲時不誤判〔自訂〕。只有提早開過無敵的人有這個值，沒勾選時是 0、不影響。
                if (actor.JudgementInvulnerable || Now <= _walkingDeadUntil[slot] + 1e-6 || _invulnerabilityFailed[slot]
                    || (_earlyInvulnerableUntil[slot] > 0 && Now <= _earlyInvulnerableUntil[slot] + EarlyInvulnerabilityGrace))
                {
                    // 繁中服分支（2026-12-19）：首領傷害，身上現在真的有無敵或保命狀態時照扣（無敵扣 0、保命扣到剩 1）。
                    // 只靠延遲補償、行屍走肉觸發後的 10 秒（模擬沒有死而不僵）、提早開的無敵的寬限或模擬坦克開不了無敵而免死的不扣：
                    // 未減傷約 4 倍血量〔FF Logs〕，扣了一定被打死，和這裡的免死判定矛盾（模擬的限制）〔自訂〕。
                    if (actor.IsInvulnerable)
                        IncomingHit(ActionId.神聖火焰, new[] { actor }, ap);
                    continue;
                }
                PunishHit(slot, "神聖火焰", "神聖火焰的傷害遠超過血量（記錄檔 71k～100k），必須開無敵。", ap, lethal: true);
            }
        }

        // ── 時空潛行（+42.05～+109.85）──

        private Vector2 AlexanderInception => InceptionAlexander(_alexanderNorth);

        /// <summary>電漿球的速度〔記錄檔：約 4 米／秒〕、開始移動的時間〔記錄檔：約 +59.4〕。</summary>
        private const float SphereSpeed = 4;
        private const double SphereMoveAt = 59.4;
        /// <summary>電漿球撞到目標的距離：球的半徑加上隊員的半徑 0.5〔推論〕。</summary>
        private const float SphereContactMargin = 0.5f;
        /// <summary>〔自訂〕到 +71.5 還沒撞到目標的球在原地爆炸（記錄檔最晚 +70.39）。</summary>
        private const double SphereFallbackAt = 71.5;
        /// <summary>〔記錄檔〕電漿球指向目標（NPCTargetID，記錄沒有連線行）；這裡另外畫一條連線 000C 當提示〔自訂〕。</summary>
        private const uint SphereTether = 0x0C;

        private void Inception(SimTimeline timeline)
        {
            timeline.At(42.05, () => CastBeforeDeparture(ActionId.時空潛行陣列, 3.7f), "時空潛行陣列讀條");
            timeline.At(49.10, () =>
            {
                var ap = Ap;
                if (ap == null || !ap.IsActive)
                    return;
                ap.SetTargetable(false);
                ap.FollowTopEnmity = EnmityFollowMode.Disabled;
            }, "至尊亞歷山大不可選中");
            // 繁中服分支（2026-12-19）：原本至尊亞歷山大沒有消失與出現動作，+50.96 直接移到南或北。
            // 〔記錄檔〕+49.19 1E39、+50.96 隱藏、+51.17 在南或北顯示、+51.33 三者 1E43。
            timeline.At(49.19, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(50.96, () =>
            {
                Appear(Bj, InceptionBruteJustice, (float)(Math.PI / 2));
                Appear(Cc, InceptionCruiseChaser, (float)(-Math.PI / 2));
                Appear(Ap, AlexanderInception, HeadingTo(AlexanderInception, Vector2.Zero));
            }, "時空潛行：BJ 西、CC 東、至尊亞歷山大南或北");
            timeline.At(51.27, () =>
            {
                var shanoa = Actor(ShanoaKey);
                var position = InceptionShanoa(_alexanderNorth);
                ShowMechanic(shanoa, position, HeadingTo(position, Vector2.Zero));
                Play(shanoa, AppearTimeline);
            }, "夏諾雅出現");
            timeline.At(52.49, () =>
            {
                var cc = Cc;
                if (cc != null && cc.IsActive)
                    cc.ExecuteActionEffect(ActionId.未命名_4871, cc);
            }, "CC 4871（用途不明）");
            timeline.At(53.35, ShowSpheres, "電漿球出現");
            timeline.At(53.5, () =>
            {
                for (var i = 0; i < 4; i++)
                    Go(_sphereTargets[i], SphereDestination(i, _alexanderNorth), 71.0);
                for (var slot = 0; slot < 8; slot++)
                    if (_crystalOf[slot] >= 0)
                        Go(slot, CrystalSpot(_crystalOf[slot], _alexanderNorth), 71.0);
                InceptionHint();
            }, "時空潛行：帶電漿球、到結晶位置");
            timeline.At(57.49, () => CastFrom(Ap, ActionId.審判結晶_485B, 2.7f), "審判結晶讀條");
            timeline.At(SphereMoveAt, StartSpheres, "電漿球開始追人");
            timeline.At(61.20, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (_crystalOf[slot] >= 0)
                        Icon(slot, 0x60);
            }, "審判結晶點名");
            // 〔記錄檔〕電漿球每 2 秒加一層傷害降低（3F8），半徑跟著縮小。
            var stackTimes = new[] { 61.20, 63.21, 65.22, 67.22 };
            for (var i = 0; i < stackTimes.Length; i++)
            {
                var stacks = (ushort)(i + 1);
                var shrinkAt = stackTimes[i];
                timeline.At(shrinkAt, () =>
                {
                    for (var sphere = 0; sphere < 4; sphere++)
                    {
                        var actor = Actor(SphereKey(sphere));
                        if (!_sphereDone[sphere] && actor != null && actor.IsActive)
                        {
                            actor.SetStatus(StatusId.傷害降低_3F8, 0, stacks, actor);
                            actor.Entity.Scale = _sphereScale[sphere] * SphereScale(shrinkAt);
                            actor.Entity.HitboxRadius = SphereRadius(shrinkAt);
                        }
                    }
                }, "電漿球縮小");
            }
            timeline.At(66.24, CrystalFall, "審判結晶落下");
            timeline.At(66.33, () =>
            {
                var shanoa = Actor(ShanoaKey);
                if (shanoa != null && shanoa.IsActive)
                    shanoa.ExecuteActionEffect(ActionId.聲援, shanoa);
            }, "夏諾雅聲援");
            timeline.At(66.44, () =>
            {
                var heart = Actor(TrueHeartKey);
                var start = TrueHeartStart(_alexanderNorth);
                ShowMechanic(heart, start, HeadingTo(start, Vector2.Zero));
                // 繁中服分支（2026-12-18，使用者回報「真心是有血條且可以被鎖定與攻擊的，雖然他不會掉血」）：
                // 〔記錄檔〕第 6 次 +73.5～+92.3 有 53 次隊員的技能打在真心上，所以可以選中。血量不追蹤（隊員打它不會掉血）。
                if (heart != null && heart.IsActive)
                    heart.SetTargetable(true);
                Play(heart, AppearTimeline);
            }, "真心出現");
            timeline.At(66.91, () =>
            {
                for (var i = 0; i < 4; i++)
                {
                    if (!_crystalPosition[i].HasValue)
                        continue;
                    var crystal = Actor(CrystalKey(i));
                    ShowMechanic(crystal, _crystalPosition[i].Value, 0);
                    // 繁中服分支（2026-12-19，稽核）：結晶區重疊、碰到至尊亞歷山大的結晶落下就破碎〔攻略：灰機、MR〕。
                    if (_crystalFate[i] == CrystalFate.Overlap || _crystalFate[i] == CrystalFate.TouchedAlexander)
                    {
                        if (crystal != null && crystal.IsActive)
                        {
                            crystal.ExecuteActionEffect(ActionId.結晶破碎, crystal, null, AliveParty);
                            // 繁中服分支（2026-12-19）：首領傷害，提早破碎的結晶一樣全場吃一下結晶破碎（每顆結晶只破碎一次，
                            // 被真心吸收的在 +72.05／+72.99 破碎，見 ShatterCrystals）。這不是對被打到的人的處罰（機制只回報失誤），所以照扣〔推論〕。
                            CheckRepeatDamage(ActionId.結晶破碎, AliveSlots, crystal);
                            IncomingHit(ActionId.結晶破碎, AliveParty, crystal);
                        }
                        var index = i;
                        ScheduleAtOrNow(Now + 1, () => HideMechanic(Actor(CrystalKey(index))), "審判結晶破碎後消失");
                    }
                }
            }, "審判結晶實體出現");
            // 〔記錄檔〕夏諾雅（BNpcName 9222）的喊話：266 行 NpcYell 9430「喵！」、9431「嗚喵～」。
            // 模擬沒有夏諾雅的實體，也還沒有送 NpcYell 的做法，用聊天訊息顯示同樣的文字〔自訂〕。
            timeline.At(70.68, () => GameChat.SendEcho("夏諾雅：「喵！」", playSound: false), "夏諾雅喊話 1");
            timeline.At(71.0, () => GoAll(FlamethrowerPosition, 82.0), "時空潛行：大火炎放射站位");
            timeline.At(71.68, () => GameChat.SendEcho("夏諾雅：「嗚喵～」", playSound: false), "夏諾雅喊話 2");
            // 〔記錄檔〕真心約 +71.9 以約 10 米／秒往中心走，+72.05 碰到遠側兩顆、+72.99 碰到近側兩顆，停在 (100,109.36)。
            timeline.At(71.9, () =>
            {
                var heart = Actor(TrueHeartKey);
                if (heart != null && heart.IsActive)
                    heart.MoveNetworkTo(World(TrueHeartStop(_alexanderNorth)), 100);
            }, "真心往中心走");
            // 真心碰到結晶就引爆它（只有吸收得到的那幾顆）。
            timeline.At(72.05, () => ShatterCrystals(new[] { 2, 3 }.Where(i => _crystalFate[i] == CrystalFate.Absorbed).ToArray()), "結晶破碎（遠側）");
            timeline.At(72.99, () => ShatterCrystals(new[] { 0, 1 }.Where(i => _crystalFate[i] == CrystalFate.Absorbed).ToArray()), "結晶破碎（近側）");
            timeline.At(73.21, () =>
            {
                var heart = Actor(TrueHeartKey);
                if (heart == null || !heart.IsActive)
                    return;
                // 繁中服分支（2026-12-19，稽核）：沒有吸滿 4 顆就不會覺醒，沒有英格瑪秘典，也不會預告至尊亞歷山大的位置〔攻略：MR〕。
                var absorbed = _crystalFate.Count(fate => fate == CrystalFate.Absorbed);
                _absorbedCrystals = absorbed;
                if (!HeartAwakened)
                {
                    var placers = Enumerable.Range(0, 8).Where(slot => _crystalOf[slot] >= 0 && _crystalFate[_crystalOf[slot]] != CrystalFate.Absorbed).ToArray();
                    Report(MechanicError.Rule("審判結晶", placers,
                        $"真心只吸收到 {absorbed} 顆審判結晶（要 4 顆）：真心不會覺醒，沒有英格瑪秘典，P4 看不到未來的自己。").WithAttribution(placers));
                    return;
                }
                heart.ExecuteActionEffect(ActionId.未命名_4A4F, heart);
                // 〔記錄檔〕真心獲得英格瑪秘典 863（參數 0x171），變成金色。
                heart.SetStatus(StatusId.英格瑪秘典_863, 0, 0x171, heart);
            }, "真心吸收完結晶");
            timeline.At(77.55, () => Flamethrower(InceptionBruteJustice, RelativePositions(), frozen: false, groupAllowed: false), "大火炎放射 1");
            timeline.At(AetherFieldEnd, RemoveAetherFields, "乙太炸彈罩子消失");
            timeline.At(79.5, () =>
            {
                for (var i = 0; i < 4; i++)
                {
                    var actor = Actor(SphereKey(i));
                    if (actor != null && actor.IsActive && _sphereScale[i] > 0)
                    {
                        actor.Entity.Scale = _sphereScale[i];
                        actor.Entity.HitboxRadius = SphereRadius(0);
                    }
                    HideMechanic(actor);
                }
            }, "電漿球消失");
            timeline.At(79.69, () => Flamethrower(InceptionBruteJustice, RelativePositions(), frozen: false, groupAllowed: false), "大火炎放射 2");
            timeline.At(81.93, () => Flamethrower(InceptionBruteJustice, RelativePositions(), frozen: false, groupAllowed: true), "大火炎放射 3（打人群）");
            timeline.At(83.32, () =>
            {
                HideMechanic(Actor(CrystalKey(2)));
                HideMechanic(Actor(CrystalKey(3)));
            }, "審判結晶消失（遠側）");
            timeline.At(84.07, () =>
            {
                GiveVerdicts(_inception, Ap);
                if (IsAlive(Self))
                    Hint($"【時空潛行】你的判決：{VerdictName(_inception[Self])}。看真心飛去哪裡決定安全區。");
            }, "時空潛行：判決與連線");
            timeline.At(84.16, () => CastFrom(Ap, ActionId.時空潛行, 4.7f), "時空潛行讀條（十字）");
            timeline.At(84.54, () =>
            {
                HideMechanic(Actor(CrystalKey(0)));
                HideMechanic(Actor(CrystalKey(1)));
            }, "審判結晶消失（近側）");
            // 繁中服分支（2026-12-19）：CC 的消失節點原本在 +85.63（模型隱藏），改成 1E39 的時間〔記錄檔〕。
            timeline.At(85.14, () => Vanish(Cc), "CC 消失");
            // 〔記錄檔〕485E 讀完 n=0（站在十字上也沒被打到），只有演出。
            timeline.At(89.15, () =>
            {
                var ap = Ap;
                if (ap != null && ap.IsActive)
                    ap.ExecuteActionEffect(ActionId.時空潛行, ap);
            }, "時空潛行（十字，演出）");
            timeline.At(89.6, () =>
            {
                var heart = Actor(TrueHeartKey);
                if (HeartAwakened && heart != null && heart.IsActive)
                    heart.MoveNetworkTo(World(InceptionAppearPoint(_appearEast)), 76);
                Hint("【時空潛行】以真心消失點為北，集團罪＋MT＋ST 到左側場邊，其他人到右側場邊。");
            }, "真心飛向至尊亞歷山大的出現點");
            // 繁中服分支（2026-12-19）：〔記錄檔〕這一次沒有 1E39；〔遊戲資料〕時空潛行 485E 的 AnimationEnd 是 mon_sp/[SKL_ID]/hide/mon_sp011，
            // 技能本身就是隱藏動作。原本在這裡又播了一次消失動作，改成只隱藏（+96.08 用 Appear 出現）。
            timeline.At(89.89, () => HideBoss(Ap), "至尊亞歷山大消失");
            timeline.At(90.0, () => GoAll(PocketPosition, 97.6), "時空潛行：到安全區");
            timeline.At(93.22, () =>
            {
                var heart = Actor(TrueHeartKey);
                if (HeartAwakened && heart != null && heart.IsActive)
                    heart.ExecuteActionEffect(ActionId.未命名_4A50, heart, null, AliveParty);
            }, "真心 4A50");
            timeline.At(94.02, () =>
            {
                if (!HeartAwakened)
                    return;
                var heart = Actor(TrueHeartKey);
                foreach (var slot in AliveSlots.ToArray())
                    Status(slot, StatusId.英格瑪秘典_862, 0, heart);
            }, "全員獲得英格瑪秘典");
            timeline.At(94.90, () => Appear(Cc, Vector2.Zero, 0), "CC 到中心");
            timeline.At(96.08, () =>
            {
                var point = InceptionAppearPoint(_appearEast);
                Appear(Ap, point, InceptionAppearHeading(_appearEast));
            }, "至尊亞歷山大出現");
            timeline.At(97.19, ResolveInceptionVerdicts, "時空潛行：誓約神判、連帶神判、重罰神判");
            timeline.At(97.50, InceptionSacrament, "十字聖禮（瞬發）");
            // 繁中服分支（2026-12-19）：原本十字聖禮之後至尊亞歷山大一直留在出現點，+108.65 直接移回中心。
            // 〔記錄檔〕+99.59 1E39、+101.22 隱藏、+108.52 在中心顯示、+108.74 1E43。
            timeline.At(99.59, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(97.6, () =>
            {
                _bladeTargets.Clear();
                GoAll(BladePosition, 106.8);
                InceptionBladeHint();
            }, "時空潛行：CC 三刀的站位");
            timeline.At(102.54, () => CastFrom(Bj, ActionId.超級跳躍_4849, 3.9f), "BJ 超級跳躍讀條");
            timeline.At(103.47, () => CenterAlphaSword(), "CC 阿爾法之劍 1");
            timeline.At(103.86, () =>
            {
                var heart = Actor(TrueHeartKey);
                if (heart != null && heart.IsActive)
                    heart.SetTargetable(false);
                HideMechanic(heart);
            }, "真心消失");
            timeline.At(104.55, () => CenterAlphaSword(), "CC 阿爾法之劍 2");
            timeline.At(105.61, () => CenterAlphaSword(), "CC 阿爾法之劍 3");
            timeline.At(106.68, () => SuperJump(InceptionBruteJustice, out _, inception: true), "超級跳躍（打最遠的人）");
            timeline.At(106.8, () => LineUpForBeam(0, 130.6, Vector2.Zero), "神罰射線（第二輪）：模擬隊員就位");
            // 繁中服分支（2026-12-19）：CC、BJ 的消失節點原本在 +107.22、+109.85（模型隱藏），改成 1E39 的時間〔記錄檔：+106.73、+108.78〕。
            timeline.At(106.73, () => Vanish(Cc), "CC 消失");
            timeline.At(108.65, () =>
            {
                var ap = Ap;
                if (ap == null || !ap.IsActive)
                    return;
                Appear(ap, Vector2.Zero, 0, targetable: true);
                ap.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            }, "至尊亞歷山大回到中心、可選中");
            timeline.At(108.78, () => Vanish(Bj), "BJ 消失");
            timeline.At(109.50, () => HideMechanic(Actor(ShanoaKey)), "夏諾雅消失");
        }

        private void InceptionHint()
        {
            if (!IsAlive(Self))
                return;
            var sphere = Array.IndexOf(_sphereTargets, Self);
            if (sphere >= 0)
                Hint($"【時空潛行】電漿球指著你：把它帶到{Direction(SphereDestination(sphere, _alexanderNorth))}邊緣（以北為上），讓它追到最後才撞你。");
            else if (_crystalOf[Self] >= 0)
                Hint($"【時空潛行】你要放審判結晶：到{Direction(CrystalSpot(_crystalOf[Self], _alexanderNorth))}那一格（夏諾雅那一側，以北為上）。");
        }

        private void ShowSpheres()
        {
            var starts = Plasmaspheres(_alexanderNorth);
            for (var i = 0; i < 4; i++)
            {
                var sphere = Actor(SphereKey(i));
                _spherePosition[i] = starts[i];
                _sphereDone[i] = false;
                var target = _sphereTargets[i];
                var heading = IsAlive(target) ? HeadingTo(starts[i], RelativePosition(target).Value) : 0;
                ShowMechanic(sphere, starts[i], heading);
                if (sphere != null && sphere.IsActive)
                    _sphereScale[i] = sphere.Entity.Scale;
                if (IsAlive(target))
                    Tether(sphere, Scene.Party[target], SphereTether);
            }
        }

        /// <summary>
        /// 電漿球追向自己的目標〔記錄檔：約 +59.4 起以約 4 米／秒移動，+68.03～+70.39 撞到目標爆炸〕。位置由這裡計算（判定用），
        /// 實體同時用網路移動朝目標走（演出）。目標陣亡時原地爆炸；到 +71.5 還沒撞到也原地爆炸〔自訂〕。
        /// </summary>
        private void StartSpheres()
        {
            const double interval = 0.2;
            Poll(interval, () =>
            {
                var running = false;
                for (var i = 0; i < 4; i++)
                {
                    if (_sphereDone[i])
                        continue;
                    running = true;
                    UpdateSphere(i, interval);
                }
                return running;
            }, "電漿球追人");
        }

        private void UpdateSphere(int index, double interval)
        {
            var sphere = Actor(SphereKey(index));
            if (sphere == null || !sphere.IsActive)
            {
                _sphereDone[index] = true;
                return;
            }
            var target = _sphereTargets[index];
            if (!IsAlive(target))
            {
                ExplodeSphere(index, -1);
                return;
            }
            var targetPosition = RelativePosition(target).Value;
            var offset = targetPosition - _spherePosition[index];
            var distance = offset.Length();
            if (distance <= SphereRadius(Now) + SphereContactMargin)
            {
                ExplodeSphere(index, target);
                return;
            }
            if (Now >= SphereFallbackAt)
            {
                // 一直沒碰到人的電漿球在全場大爆炸〔攻略：灰機、MR、CGW〕。繁中服分支（2026-12-19，稽核）：原本只在原地爆炸、判圓內的人。
                // 照記錄檔的走位，模擬的 4 顆約在 +68.9 撞到目標（外掛日誌 3 次），比 +71.5 早。
                // 繁中服分支（2026-12-19）：首領傷害，這是失誤（全場大爆炸），乙太炸彈不另外扣。
                ExplodeSphere(index, target, incoming: false);
                WipeLevelHit("電漿球", $"電漿球一直沒碰到 {Roles[target]}，全場大爆炸。", new[] { target });
                return;
            }
            var step = Math.Min((float)(SphereSpeed * interval), distance);
            _spherePosition[index] += offset / distance * step;
            // 繁中服分支（2026-12-19，使用者：「綠球應該要慢慢追向連線玩家，但現階段只會瞬移」）：
            // 以前每 0.2 秒呼叫 MoveNetworkTo，每次都停下重新起步，球幾乎沒動，爆炸時才放到落點；改用只更新目標的追蹤移動。
            sphere.FollowNetworkTo(World(targetPosition), (byte)(SphereSpeed * 10));
        }

        /// <summary>
        /// 乙太炸彈（4872，圓 6 米）：目標吃到沒事（記錄檔 0～1.3k）；其他人被炸到是失誤。
        /// 繁中服分支（2026-12-19）：首領傷害，目標照資料扣血；incoming 為 false 時不扣（到時間還沒碰到人的全場大爆炸）。
        /// </summary>
        private void ExplodeSphere(int index, int target, bool incoming = true)
        {
            _sphereDone[index] = true;
            var sphere = Actor(SphereKey(index));
            var center = _spherePosition[index];
            var positions = RelativePositions();
            var hits = Hits(AetheroplasmArea, center, 0, positions);
            if (sphere != null && sphere.IsActive)
            {
                sphere.StopMoving();
                sphere.ActorSetPos(new Vector3(World(center), 0), sphere.Heading);
                Untether(sphere);
                sphere.ExecuteActionEffect(ActionId.乙太炸彈, sphere, null, PartyActors(hits));
                SpawnAetherField(index, center);
                Scene.Conceal(sphere);
            }
            JudgeTargetedHits(hits, target, "乙太炸彈", "被別人的電漿球炸到。", HitKind.Default, sphere, null, ActionId.乙太炸彈, incoming);
            // 兩個乙太炸彈的範圍重疊 → 超電磁爆發（團滅）〔攻略：灰機、MR、CGW〕。繁中服分支（2026-12-19，稽核）。
            var overlapped = Enumerable.Range(0, 4).Where(other => other != index && _bombCenter[other].HasValue &&
                Vector2.Distance(_bombCenter[other].Value, center) < AetheroplasmOverlapDistance).ToArray();
            _bombCenter[index] = center;
            if (overlapped.Length != 0)
            {
                var offenders = overlapped.Select(other => _sphereTargets[other]).Append(target).Where(slot => slot >= 0).Distinct().ToArray();
                WipeLevelHit("超電磁爆發", $"兩個乙太炸彈的範圍重疊（{string.Join("、", offenders.Select(slot => Roles[slot]))} 的電漿球）。", offenders);
            }
        }

        /// <summary>審判結晶落下（485C，圓 5 米）：點名的人腳下；其他人被砸到是失誤。結晶實體留在落點。</summary>
        private void CrystalFall()
        {
            var ap = Ap;
            var positions = RelativePositions();
            for (var slot = 0; slot < 8; slot++)
            {
                var index = _crystalOf[slot];
                if (index < 0 || !positions[slot].HasValue)
                    continue;
                var center = positions[slot].Value;
                _crystalPosition[index] = center;
                var hits = Hits(CrystalArea, center, 0, positions);
                Scene.PointEffect(index, ActionId.審判結晶_485C, World(center), 0, PartyActors(hits));
                JudgeTargetedHits(hits, slot, "審判結晶", "被別人的審判結晶砸到。", HitKind.Default, ap, null, ActionId.審判結晶_485C);
            }
            // 繁中服分支（2026-12-19，稽核）：結晶區重疊、碰到至尊亞歷山大、不在真心的路線上（見 TeaP3Data.JudgeCrystals）。
            JudgeCrystalPlacement(ap);
        }

        private void JudgeCrystalPlacement(SimActor ap)
        {
            var fates = JudgeCrystals(_crystalPosition, _alexanderNorth, AlexanderInception, ap != null && ap.IsActive ? ap.Entity.HitboxRadius : 0);
            Array.Copy(fates, _crystalFate, fates.Length);
            for (var slot = 0; slot < 8; slot++)
            {
                var index = _crystalOf[slot];
                if (index < 0)
                    continue;
                string reason;
                switch (_crystalFate[index])
                {
                    case CrystalFate.Overlap:
                        reason = "審判結晶和另一顆的結晶區重疊，落下就破碎。";
                        break;
                    case CrystalFate.TouchedAlexander:
                        reason = "審判結晶碰到至尊亞歷山大，落下就破碎。";
                        break;
                    case CrystalFate.OffPath:
                        reason = "審判結晶不在真心的路線上（真心沿著中線往中心走），吸收不到。";
                        break;
                    default:
                        continue;
                }
                Report(MechanicError.Rule("審判結晶", new[] { slot }, reason).WithAttribution(new[] { slot }));
            }
        }

        /// <summary>
        /// 結晶破碎（4A88）：全場依距離衰減的傷害〔記錄檔〕。
        /// 繁中服分支（2026-12-19）：首領傷害，每顆結晶全場各吃一下資料的量（15 場的中位數，沒有做距離衰減〔推論〕）；沒勾選時只有演出。
        /// </summary>
        private void ShatterCrystals(params int[] indices)
        {
            foreach (var index in indices)
            {
                var crystal = Actor(CrystalKey(index));
                if (_crystalPosition[index].HasValue && crystal != null && crystal.IsActive)
                {
                    crystal.ExecuteActionEffect(ActionId.結晶破碎, crystal, null, AliveParty);
                    CheckRepeatDamage(ActionId.結晶破碎, AliveSlots, crystal);
                    IncomingHit(ActionId.結晶破碎, AliveParty, crystal);
                }
            }
        }

        private Vector2 FlamethrowerPosition(int slot) => FlamethrowerSpot(slot, _alexanderNorth, Math.Max(0, slot - 2));

        private bool InSharedGroup(int slot) => slot == 0 || slot == 1 || _inception[slot] == Verdict.Shared;

        private Vector2 PocketPosition(int slot)
        {
            var shared = InSharedGroup(slot);
            var group = Enumerable.Range(0, 8).Where(other => InSharedGroup(other) == shared).ToList();
            return InceptionPocket(_appearEast, shared) + StackSpot(group.IndexOf(slot));
        }

        private Vector2 BladePosition(int slot)
        {
            // 繁中服分支（2026-12-19）：使用者決定 ST 固定去最東邊引導超級跳躍。排在東邊 7 米的人不含 ST、H1、H2 與禁止接近的 DPS；
            // MT 拿禁止接近時也排在這裡（見 TeaP3Data.InceptionBladeOthers）。
            var others = InceptionBladeOthers(_inception);
            return InceptionBladeSpot(slot, _inception[slot], Math.Max(0, others.IndexOf(slot)));
        }

        /// <summary>
        /// 時空潛行 CC 三刀與超級跳躍的提示（示範模式下不顯示）。繁中服分支（2026-12-19）：使用者回報 MT 拿禁止接近時是 MT 去 B 點。
        /// 超級跳躍固定由 ST 引導，不管誰拿禁止接近。
        /// </summary>
        private void InceptionBladeHint()
        {
            if (!IsAlive(Self) || IsSimulated(Self))
                return;
            if (Self == InceptionSuperJumpTank)
                Hint("【時空潛行】你是 ST：到最東邊（B 外側）引導殘暴正義號的超級跳躍（BJ 在西，跳最遠的人）。");
            else if (Self == 2)
                Hint("【時空潛行】你要吃 CC 的阿爾法之劍：站中心北邊 2 米（CC 在中心，依序砍最近的三人）。");
            else if (Self == 3)
                Hint("【時空潛行】你要吃 CC 的阿爾法之劍：站中心南邊 2 米（CC 在中心，依序砍最近的三人）。");
            else if (IsDps(Self) && _inception[Self] == Verdict.Restraining)
                Hint("【時空潛行】你要吃 CC 的阿爾法之劍：站中心西邊 2 米（CC 在中心，依序砍最近的三人）。");
            else
                Hint("【時空潛行】你身上有易傷：站中心東邊約 7 米，不要吃 CC 的刀；超級跳躍由 ST 到最東邊引導。");
        }

        /// <summary>
        /// 時空潛行的結算〔記錄檔：+97.19〕：誓約神判（禁止接近 坦克＋DPS；記錄檔兩次都是 ST）、連帶神判（集團罪，圓 4 米分攤，記錄檔 3 人）、重罰神判（加重罪，單體）。
        /// 連帶神判與重罰神判附加魔法受傷加重約 4 秒＋物理受傷加重約 11 秒。
        /// </summary>
        private void ResolveInceptionVerdicts()
        {
            var ap = Ap;
            ClearVerdicts(_inception);
            var positions = RelativePositions();
            ResolveTether(_inception, Verdict.Restraining, positions, 0);
            var apply = VulnerabilityApplier(ap, 4, 11);

            var shared = Enumerable.Range(0, 8).Where(slot => _inception[slot] == Verdict.Shared && IsAlive(slot)).DefaultIfEmpty(-1).First();
            if (shared >= 0)
            {
                var hits = Hits(SharedSentenceArea, positions[shared].Value, 0, positions);
                Scene.TargetEffect(ActionId.連帶神判, shared, PartyActors(hits), 2);
                if (hits.Length < SharedSentenceMinimum)
                {
                    // 〔推論〕記錄檔兩次都是 3 人分攤（D3 27078、ST 12709、MT 15472），人數不足的傷害沒有記錄，照非致命失誤處罰。
                    // 繁中服分支（2026-12-19，稽核）：一人吃時陣亡（規則 3）：三人分攤的實際扣血合計約 5.5 萬，一人吃遠超過血量〔推論〕。
                    foreach (var slot in hits)
                        PunishHit(slot, "連帶神判", $"集團罪的分攤只有 {hits.Length} 人（記錄檔是 3 人；推論）。", ap, lethal: hits.Length == 1);
                }
                else
                {
                    // 繁中服分支（2026-12-19）：首領傷害，人數夠時照人數分（分攤；人數不足的照上面的處罰，不另外扣）。
                    // 繁中服分支（2026-12-20，保底與責任）：預定成員是集團罪與兩位坦克（3 人，〔記錄檔〕），照計畫分幾份照這一組（表裡是 4 人）。
                    IntendedHits(hits, "連帶神判", HitKind.Default, ap, apply, ActionId.連帶神判, shared: true, planned: new[] { shared, 0, 1 });
                }
            }

            var helper = 3;
            foreach (var slot in Enumerable.Range(0, 8).Where(slot => _inception[slot] == Verdict.Aggravated && IsAlive(slot)).ToArray())
            {
                Scene.TargetEffect(ActionId.重罰神判, slot, PartyActors(new[] { slot }), helper++);
                IntendedHits(new[] { slot }, "重罰神判", HitKind.Default, ap, apply, ActionId.重罰神判);
            }
        }

        /// <summary>〔記錄檔〕連帶神判兩次都是 3 人分攤。</summary>
        private const int SharedSentenceMinimum = 3;

        /// <summary>
        /// 十字聖禮（485F，瞬發）：從至尊亞歷山大的出現點、沿面向與垂直方向的十字（長 100、寬 16）。記錄檔 n=0，
        /// 傷害沒有記錄；被打到當作傷害遠超過血量〔推論〕。
        /// </summary>
        private void InceptionSacrament()
        {
            var ap = Ap;
            var origin = InceptionAppearPoint(_appearEast);
            var heading = InceptionAppearHeading(_appearEast);
            var positions = RelativePositions();
            var hits = Hits(SacramentArea, origin, heading, positions);
            if (ap != null && ap.IsActive)
                ap.ExecuteActionEffect(ActionId.十字聖禮_485F, ap, heading, PartyActors(hits));
            foreach (var slot in hits)
                TakeStrayHit(slot, "十字聖禮", "站在十字聖禮的十字上（推論：傷害遠超過血量）。", HitKind.Default, ap, lethal: true);
        }

        /// <summary>
        /// 時空潛行最後 CC 在中心連砍三刀（486B）〔記錄檔：打最近的三人，實際是沒有易傷的 H1、H2 與禁止接近的 DPS〕，
        /// 每下附加魔法＋物理受傷加重 5 秒。每一刀打「還沒被這一輪打過、離 CC 最近」的人〔推論〕。
        /// </summary>
        private void CenterAlphaSword()
        {
            var cc = Cc;
            var positions = RelativePositions();
            var target = NearestEligible(positions, Vector2.Zero, slot => _bladeTargets.Contains(slot));
            if (target < 0 || cc == null || !cc.IsActive)
                return;
            _bladeTargets.Add(target);
            var heading = HeadingTo(Vector2.Zero, positions[target].Value);
            var hits = Hits(AlphaSwordArea, Vector2.Zero, heading, positions);
            Turn(cc, heading);
            cc.ExecuteActionEffect(ActionId.阿爾法之劍_486B, Scene.Party[target], heading, PartyActors(hits));
            JudgeTargetedHits(hits, target, "阿爾法之劍", "被打別人的阿爾法之劍掃到。", HitKind.Default, cc, VulnerabilityApplier(cc, 5, 5),
                ActionId.阿爾法之劍_486B);
        }

        /// <summary>
        /// 超級跳躍（484A，圓 10 米）：BJ 跳到離它最遠的人身上〔記錄檔〕。目標只帶物理受傷加重時不致死（例外見 <see cref="TeaP3Data.IsLethal"/>）。
        /// 回傳落點；jumped 是被跳的人（沒有跳時 -1）。
        /// 繁中服分支（2026-12-20，審查修正）：首領傷害，inception 為 true（時空潛行由 ST 引導的那一下）時被跳的人扣 InceptionSuperJump 的量
        /// （坦克約 0.60 倍血量），否則照招式表的 18506（次元斷絕：非坦克約 0.24、坦克約 0.10 倍〔FF Logs〕；以前坦克用到時空潛行的量）。
        /// </summary>
        private Vector2 SuperJump(Vector2 origin, out int jumped, bool inception = false)
        {
            var bj = Bj;
            var positions = RelativePositions();
            var target = Farthest(positions, origin);
            jumped = -1;
            if (target < 0 || bj == null || !bj.IsActive)
                return origin;
            jumped = target;
            var landing = positions[target].Value;
            var hits = Hits(SuperJumpArea, landing, 0, positions);
            RevealBoss(bj, World(landing), HeadingTo(origin, landing), false);
            bj.ExecuteActionEffect(ActionId.超級跳躍_484A, Scene.Party[target], null, PartyActors(hits));
            JudgeTargetedHits(hits, target, "超級跳躍", "被超級跳躍的落點波及。", HitKind.SuperJump, bj, null, ActionId.超級跳躍_484A,
                scale: SuperJumpScale(inception, IsTank(target)));
            return landing;
        }

        // ── 次元斷絕（+133.43～+182.83）──

        private void Wormhole(SimTimeline timeline)
        {
            timeline.At(130.6, () => GoAll(slot => StackSpot(slot) * 2, 150.0), "次元斷絕：模擬隊員到中心");
            timeline.At(133.43, () => CastBeforeDeparture(ActionId.次元斷絕陣列, 3.7f), "次元斷絕陣列讀條");
            timeline.At(140.48, () =>
            {
                var ap = Ap;
                if (ap == null || !ap.IsActive)
                    return;
                ap.SetTargetable(false);
                ap.FollowTopEnmity = EnmityFollowMode.Disabled;
            }, "至尊亞歷山大不可選中");
            // 繁中服分支（2026-12-19）：原本至尊亞歷山大沒有消失與出現動作，+142.28 直接移到南邊。
            // 〔記錄檔〕+140.57 1E39、+142.18 隱藏、+142.40 三者顯示、+142.71 三者 1E43（模擬照舊在 +142.28 出現）。
            timeline.At(140.57, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(142.28, () =>
            {
                var bruteJustice = WormholeBruteJustice(_wormholeBruteJusticeEast);
                var cruiseChaser = WormholeCruiseChaser(_wormholeBruteJusticeEast);
                Appear(Bj, bruteJustice, HeadingTo(bruteJustice, Vector2.Zero));
                Appear(Cc, cruiseChaser, HeadingTo(cruiseChaser, Vector2.Zero));
                _cruiseChaserPosition = cruiseChaser;
                Appear(Ap, WormholeAlexander, WormholeAlexanderHeading);
            }, "次元斷絕：BJ、CC 在北側兩角，至尊亞歷山大南");
            timeline.At(143.87, () => CastFrom(Cc, ActionId.限制器減檔_4B0F, 1.7f), "CC 限制器減檔讀條");
            timeline.At(145.88, () => CastFrom(Bj, ActionId.系統連接, 2.7f), "BJ 系統連接讀條");
            timeline.At(148.87, () => CastFrom(Ap, ActionId.懺悔區, 2.7f), "懺悔區讀條");
            // 繁中服分支（2026-12-19）：〔記錄檔〕CC 讀完限制器減檔後 +149.00 播消失動作（1E39）、+149.58 隱藏，+157.77 起每次瞬移才出現。
            timeline.At(149.00, () => Vanish(Cc), "CC 消失（次元斷絕）");
            timeline.At(149.63, () =>
            {
                ShowNumbers();
                if (IsAlive(Self))
                    Hint($"【次元斷絕】你是 {_numbers[Self]} 號。" + WormholeAdvice(_numbers[Self], _wormholeBruteJusticeEast));
            }, "次元斷絕：編號 1～8");
            timeline.At(149.70, ShowChakrams, "蒸氣戰輪出現");

            // 〔記錄檔＋推論〕各編號的走位（WormholePlan，單元測試檢查過不會被任何機制誤中）。
            for (var slot = 0; slot < 8; slot++)
            {
                var member = slot;
                timeline.At(WormholeMoveAt, () => FollowWormholePlan(member, WormholeMoveAt), "次元斷絕：模擬隊員走位");
                // 繁中服分支（2026-12-19）：出發時間從走位計畫取（兩種水池、八個編號），改計畫時不必另外登記。
                foreach (var at in WormholePlanTimes())
                {
                    var step = at;
                    timeline.At(step, () => FollowWormholePlan(member, step), "次元斷絕：模擬隊員走位");
                }
            }

            timeline.At(151.77, () =>
            {
                for (var i = 0; i < 2; i++)
                    CastFrom(Actor(ChakramKey(i)), ActionId.雷射戰輪, 5.7f, SteamChakrams[i].Heading);
            }, "雷射戰輪讀條");
            RepentancePools(timeline);
            timeline.At(155.03, () => CastFrom(Bj, ActionId.超級跳躍_4849, 3.9f), "BJ 超級跳躍讀條");
            timeline.At(SteamLaserAt, SteamLasers, "雷射戰輪");
            for (var number = 1; number <= 8; number++)
            {
                var n = number;
                var at = CruiseChaserHits[n - 1];
                if (n % 2 == 1)
                    timeline.At(at - CruiseChaserTeleportLead, () => CruiseChaserTeleport(n), $"CC 瞬移到 {n} 號");
                timeline.At(at, () => CruiseChaserStrike(n), n % 2 == 1 ? $"CC 阿爾法之劍（{n} 號）" : $"CC 超級摧毀者衝擊（{n} 號）");
                // 繁中服分支（2026-12-19）：〔記錄檔〕每次超級摧毀者衝擊後 CC 的模型隱藏（+161.18、+165.39、+169.73、+173.95，沒有 1E39），
                // 下一次瞬移再出現（CruiseChaserTeleport 播 1E43）。原本 CC 一直留在衝擊的位置，8 號之後由 +182.38 的消失動作離場。
                if (n % 2 == 0)
                    timeline.At(at + CruiseChaserShockwaveHideSeconds, () => HideBoss(Cc), $"CC 衝擊後消失（{n} 號）");
            }
            timeline.At(159.13, () => _landing = SuperJump(WormholeBruteJustice(_wormholeBruteJusticeEast), out _jumpedSlot), "超級跳躍（打最遠的人）");
            timeline.At(159.83, () =>
            {
                for (var i = 0; i < 2; i++)
                    HideMechanic(Actor(ChakramKey(i)));
            }, "蒸氣戰輪消失");
            timeline.At(160.03, () => CastFrom(Ap, ActionId.十字聖禮_4857, 5.7f, WormholeAlexanderHeading), "十字聖禮讀條");
            timeline.At(161.54, () =>
            {
                // 繁中服分支（2026-12-19，使用者決定）：末世宣言朝這時離 BJ 最遠的人，之後五下方向固定；BJ 轉向那個方向。
                // 原本固定朝場地中心，BJ 也沒有轉向（落地後一直面向東南）。
                // 〔記錄檔〕270 行：第 6 次 +161.23 面向 0.22（轉到一半）、+161.54 是 −2.3644；第 3 次 +161.49 是 −2.3081，輔助施法者也是這個面向。
                // 模擬在這一刻直接轉過去。
                _rayHeading = ApocalypticRayTarget();
                var bj = Bj;
                Turn(bj, _rayHeading);
                if (bj != null && bj.IsActive)
                    bj.ExecuteActionEffect(ActionId.末世宣言_484B, bj, _rayHeading);
            }, "BJ 末世宣言");
            timeline.At(161.85, () => Helper(RayHelper, World(_landing), _rayHeading), "末世宣言：施法者到落點");
            for (var i = 0; i < ApocalypticRayTimes.Length; i++)
                timeline.At(ApocalypticRayTimes[i], ApocalypticRay, $"末世宣言 {i + 1}");
            for (var round = 0; round < 3; round++)
            {
                var r = round;
                timeline.At(ConfessionTimes[r], () => Confession(r), $"罪惡感（第 {r + 1} 輪踩池）");
            }
            timeline.At(166.00, WormholeSacrament, "十字聖禮");
            timeline.At(171.67, () => CastFrom(Bj, ActionId.飛彈齊發, 2.7f), "BJ 飛彈齊發讀條");
            timeline.At(173.23, () =>
            {
                _rayTarget = RetargetIfDead(_rayTarget);
                if (_rayTarget < 0)
                    return;
                CastFrom(Ap, ActionId.淨化射線, 4.7f, target: Scene.Party[_rayTarget]);
                Icon(_rayTarget, 0x5D);
            }, "淨化射線讀條與點名");
            timeline.At(174.66, () =>
            {
                var bj = Bj;
                if (bj != null && bj.IsActive)
                    bj.ExecuteActionEffect(ActionId.飛彈齊發, bj);
            }, "BJ 飛彈齊發（演出）");
            // 〔記錄檔〕+174.92 全員身上的易傷（魔法、物理、受傷加重）一起消失。
            timeline.At(174.92, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    foreach (var status in Vulnerabilities)
                        ClearAll(slot, status);
            }, "次元斷絕：易傷消失");
            timeline.At(177.74, () =>
            {
                for (var i = 0; i < 2; i++)
                {
                    _enumerationTargets[i] = RetargetIfDead(_enumerationTargets[i], slot => IsDps(slot) && !_enumerationTargets.Contains(slot));
                    if (_enumerationTargets[i] >= 0)
                        Icon(_enumerationTargets[i], 0x41);
                }
            }, "計數點名");
            // 繁中服分支（2026-12-19）：原本 +182.38 讓 BJ、CC 播消失動作離場，註解寫「記錄檔沒有消失紀錄」，和記錄檔不符。
            // 〔記錄檔〕CC 在 8 號的衝擊後 +173.95 隱藏（上面的「CC 衝擊後消失」），BJ 在 +177.83 播 1E39、+178.92 隱藏。
            timeline.At(177.83, () => Vanish(Bj), "BJ 消失");
            timeline.At(178.18, IncineratingHeat, "淨化射線（分攤）");
            timeline.At(178.3, () => GoAll(slot => EnumerationSpot(slot, _enumerationTargets), 183.0), "計數：模擬隊員就位");
            // 繁中服分支（2026-12-19）：原本至尊亞歷山大沒有消失與出現動作，+182.38 直接移回中心。
            // 〔記錄檔〕+180.33 1E39、+182.11 隱藏、+182.20 在中心顯示、+182.47 1E43。
            timeline.At(180.33, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(182.38, () =>
            {
                var ap = Ap;
                if (ap != null && ap.IsActive)
                {
                    Appear(ap, Vector2.Zero, 0, targetable: true);
                    ap.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                }
            }, "至尊亞歷山大回到中心、可選中");
            timeline.At(182.83, Enumeration, "計數");
        }

        private const int RayHelper = 6;
        /// <summary>〔記錄檔〕雷射戰輪（4855）落下的時間。</summary>
        private const double SteamLaserAt = 157.75;

        private void FollowWormholePlan(int slot, double at)
        {
            if (slot >= _numbers.Length)
                return;
            var plan = WormholePlan(_numbers[slot], _westPoolSouth, _wormholeBruteJusticeEast);
            for (var i = 0; i < plan.Count; i++)
            {
                if (Math.Abs(plan[i].At - at) > 1e-6)
                    continue;
                var hold = i + 1 < plan.Count ? plan[i + 1].At : 178.3;
                // 繁中服分支（2026-12-19）：隨機範圍依編號（4、8 號較小，見 WormholeSpotRadius），原本一律 0.2 米。
                Go(slot, plan[i].Spot, hold, WormholeSpotRadius(_numbers[slot], _wormholeBruteJusticeEast));
            }
        }

        /// <summary>
        /// 次元斷絕 4 號與 1 號的提示（其他編號沒有）。繁中服分支（2026-12-19）〔自訂〕：位置照 WormholePlan。以北為上。
        /// 繁中服分支（2026-12-19，審查修正）：1 號在 163.6 從西北角 (−13.4,−13.4) 走到 (−18.5,∓0.51)，往南約 13 米、往西只有約 5 米，
        /// 是沿西邊場邊往南走，原本寫「往西走」；4 號的末世宣言原本寫「朝場中方向打」，和朝最遠的人的規則不一致（1 號提早離開時方向會變）。
        /// </summary>
        private static string WormholeAdvice(int number, bool bruteJusticeEast)
        {
            // 繁中服分支（2026-12-25）：BJ 在東北時由 3 號引導超級跳躍、2 號引導末世宣言〔攻略：MR〕。
            if (bruteJusticeEast)
                switch (number)
                {
                    case 3:
                        return "殘暴正義號在東北，你引導它的超級跳躍（跳離它最遠的人）：先站西南角往內一點（離場中約 17.5 米）；" +
                            "BJ 落地後馬上往外退一步（約 1.5 米）到它身後，站在落點上會被末世宣言打到；" +
                            "在那裡等 CC 砍完你（落地約 4 秒後），再沿西邊場邊往北走。";
                    case 2:
                        return "殘暴正義號在東北，末世宣言由你引導：CC 衝擊完你之後先留在東北角，等 CC 打 3 號（約 3 秒後）再沿東邊場邊往南走到正東邊（中線附近）。" +
                            "末世宣言朝殘暴正義號落地約 2.4 秒後離它最遠的人打（之後方向固定），你留在東北角時它就朝東北打，不會掃到隊友。";
                    default:
                        return "";
                }
            switch (number)
            {
                case 4:
                    return "你引導殘暴正義號的超級跳躍（跳離它最遠的人）：先站東南角往內一點（離場中約 17.5 米）；" +
                        "BJ 落地後馬上往外退一步（約 1.5 米）到它身後：末世宣言朝那時離 BJ 最遠的人打（照打法是西北角的 1 號，大約朝場中），" +
                        "站在落點上會被打到；等 CC 4 號的衝擊打完再沿東邊場邊往北走。";
                case 1:
                    return "CC 砍完你之後先留在西北角，等 CC 打 3 號（約 4 秒後）再沿西邊場邊往南走到正西邊（中線附近）：" +
                        "末世宣言朝殘暴正義號落地約 2.4 秒後離它最遠的人打（之後方向固定），" +
                        "你留在西北角時它就朝西北打，不會掃到隊友。";
                default:
                    return "";
            }
        }

        private void ShowNumbers()
        {
            // 〔記錄檔〕點名 004F～0056＝編號 1～8。
            for (var slot = 0; slot < 8; slot++)
                Icon(slot, (uint)(0x4F + _numbers[slot] - 1));
        }

        private void ShowChakrams()
        {
            for (var i = 0; i < 2; i++)
            {
                var chakram = Actor(ChakramKey(i));
                ShowMechanic(chakram, SteamChakrams[i].Position, SteamChakrams[i].Heading);
                Play(chakram, AppearTimeline);
            }
        }

        // ── 懺悔水池（場地物件）──

        /// <summary>
        /// 懺悔水池的三個階段〔記錄檔＋遊戲資料，見 TeaP3Data.RepentancePoolBases〕：生成 → 亮起 → 熄滅 → 刪除，前後兩個階段重疊約 1 秒。
        /// 繁中服分支（2026-12-19，使用者回報懺悔水池畫成橘色的範圍預兆，實戰是黑色水池場地物件、會縮小）：原本在 +151.86 用通用的
        /// 圓形預兆畫範圍、每輪罪惡感後換半徑重畫。節點名稱都不加「設定：」，從「神聖審判」段落開始時不會有水池；
        /// 從「次元斷絕結算」開始時由 SetupWormholeResolve 擺好已經亮起的第 1 階段。
        /// </summary>
        private void RepentancePools(SimTimeline timeline)
        {
            for (var stage = 0; stage < RepentancePoolBases.Length; stage++)
            {
                var s = stage;
                timeline.At(RepentancePoolSpawnTimes[s], () => SpawnPools(s), s == 0 ? "懺悔水池出現" : $"懺悔水池第 {s + 1} 階段出現（縮小）");
                timeline.At(RepentancePoolLightTimes[s], () => AnimatePools(s, RepentancePoolLightState, RepentancePoolLightMask), $"懺悔水池第 {s + 1} 階段亮起");
                timeline.At(RepentancePoolDimTimes[s], () => AnimatePools(s, RepentancePoolDimState, RepentancePoolDimMask), $"懺悔水池第 {s + 1} 階段熄滅");
                timeline.At(RepentancePoolRemoveTimes[s], () => RemovePools(s), $"懺悔水池第 {s + 1} 階段刪除");
            }
        }

        /// <summary>
        /// 在兩個池的位置生成第 stage 階段的場地物件。不帶版面編號（區域的版面裡沒有這三個 EObj），事件編號用絕 亞歷山大殲滅戰的副本控制器
        /// 〔推論：同 P1 的水窪與 P4 的籠子〕。生成失敗時記警告，改畫原本的圓形預兆（到該輪罪惡感為止）〔自訂〕。
        /// </summary>
        private void SpawnPools(int stage)
        {
            foreach (var west in new[] { true, false })
            {
                var side = west ? 0 : 1;
                if (_pools[stage, side] != null)
                    continue;
                var position = ConfessionPool(west, _westPoolSouth);
                try
                {
                    _pools[stage, side] = Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = RepentancePoolSlot(stage, west),
                        BaseId = RepentancePoolBases[stage],
                        EventId = Scene.DirectorId,
                        Pos = new Vector3(World(position), 0),
                        Heading = 0,
                    });
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogWarning($"懺悔水池（第 {stage + 1} 階段、{(west ? "西" : "東")}池）的場地物件生成失敗，改畫範圍提示（{error.Message}）。");
                    var seconds = ConfessionTimes[stage] - Now;
                    if (seconds > 0)
                        ShowCircleOmen(position, ConfessionRadius[stage], seconds);
                }
            }
        }

        /// <summary>播放第 stage 階段水池的動畫（〔記錄檔〕273 行 019D：亮起 (1,2)、熄滅 (4,8)）。失敗只記詳細日誌。</summary>
        private void AnimatePools(int stage, ushort state, ushort mask)
        {
            for (var side = 0; side < 2; side++)
            {
                var pool = _pools[stage, side];
                if (pool == null)
                    continue;
                try
                {
                    Scene.PlayEObjAnimation(pool, state, mask);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogVerbose($"懺悔水池（第 {stage + 1} 階段）的動畫 {state}/{mask} 失敗（{error.Message}）。");
                }
            }
        }

        private void SpawnAetherField(int index, Vector2 center)
        {
            if (Now >= AetherFieldEnd || _aetherFields[index] != null)
                return;
            try
            {
                _aetherFields[index] = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = AetherFieldSlot(index),
                    BaseId = AetherFieldBase,
                    EventId = Scene.DirectorId,
                    Pos = new Vector3(World(center), 0),
                });
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"乙太炸彈罩子生成失敗，改畫範圍提示（{error.Message}）。");
                ShowCircleOmen(center, 6, AetherFieldEnd - Now);
            }
        }

        private void RemoveAetherFields()
        {
            for (var i = 0; i < _aetherFields.Length; i++)
            {
                var field = _aetherFields[i];
                _aetherFields[i] = null;
                if (field == null)
                    continue;
                try { Scene.RemoveEObj(field); }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogVerbose($"乙太炸彈罩子移除失敗（{error.Message}）。");
                }
            }
        }

        private void RemovePools(int stage)
        {
            for (var side = 0; side < 2; side++)
            {
                var pool = _pools[stage, side];
                _pools[stage, side] = null;
                if (pool == null)
                    continue;
                try
                {
                    Scene.RemoveEObj(pool);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogVerbose($"懺悔水池（第 {stage + 1} 階段）刪除失敗（{error.Message}）。");
                }
            }
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-19）：首領傷害，沒開啟時不做事。全程在 P3 結束時也經由 EmbedStop 走到這裡：串接時不關
            // （StopIncomingOnEnd，P4 接著換段落；手動停止時由 TeaFullRun.OnStop 最後關），單獨練習時關閉（同 TeaP1）。
            var prime = Ap;
            if (prime != null && prime.IsActive)
                prime.FollowTopEnmity = EnmityFollowMode.Disabled;
            StopIncomingOnEnd();
            base.OnStop();
            if (Embedded)
                RemoveAetherFields();
            else
                Array.Clear(_aetherFields, 0, _aetherFields.Length);
            // 繁中服分支（2026-12-19）：全程串接時每個階段結束會經由 EmbedStop 走到這裡，這時不是停止模擬，場地物件不會由模擬回收，
            // 所以先試著刪除（水池在 +173.09 已由時間軸刪除，這裡只是保險）。全程停止模擬時也會走到這裡，刪除失敗只記詳細日誌。
            // 單獨練習停止模擬時場地物件由模擬本身回收（同 TeaP1、TeaP4），只放掉參照。
            if (Embedded)
                for (var stage = 0; stage < RepentancePoolBases.Length; stage++)
                    RemovePools(stage);
            Array.Clear(_pools, 0, _pools.Length);
        }

        /// <summary>從「次元斷絕結算」開始時，擺出 +157.7 的樣子。</summary>
        private void SetupWormholeResolve()
        {
            var ap = Ap;
            RevealBoss(ap, World(WormholeAlexander), WormholeAlexanderHeading, false);
            var bruteJustice = WormholeBruteJustice(_wormholeBruteJusticeEast);
            RevealBoss(Bj, World(bruteJustice), HeadingTo(bruteJustice, Vector2.Zero), false);
            // 繁中服分支（2026-12-19）：〔記錄檔〕CC 在 +149.58～+157.77 是隱藏的（+149.00 播消失動作），+157.77 瞬移到 1 號時才出現
            // （CruiseChaserTeleport）。原本在東北顯示。
            HideBoss(Cc);
            _cruiseChaserPosition = WormholeCruiseChaser(_wormholeBruteJusticeEast);
            ShowChakrams();
            ShowNumbers();
            // 繁中服分支（2026-12-19）：+149.63 的編號提示在段落開始前，這裡補上（含 4 號、1 號的提示）。
            if (IsAlive(Self))
                Hint($"【次元斷絕】你是 {_numbers[Self]} 號。" + WormholeAdvice(_numbers[Self], _wormholeBruteJusticeEast));
            // 繁中服分支（2026-12-19）：〔記錄檔〕這時第 1 階段的水池已經亮起（+153.60）。原本畫圓形預兆。
            // 繁中服分支（2026-12-19，審查修正）：〔記錄檔〕生成（+152.52）到亮起（+153.60）相隔約 1.08 秒。〔推論〕客戶端還沒載入場地物件的 SGB 時，
            // 同一刻送的動畫可能被忽略，所以和時間軸一樣，生成約 1 秒後才亮起（第 1 階段 +163.64 才熄滅，不會先後顛倒）。
            SpawnPools(0);
            Scheduler.ScheduleAfter(1.0, () => AnimatePools(0, RepentancePoolLightState, RepentancePoolLightMask), "懺悔水池第 1 階段亮起（從段落開始）");
            // 審查修正（2026-12-16）：雷射戰輪的讀條（151.77～157.75）在段落開始前，補上剩下的時間，讓直線看得到〔自訂〕。
            var remaining = SteamLaserAt - Now;
            if (remaining > 0.3)
                for (var i = 0; i < 2; i++)
                    CastFrom(Actor(ChakramKey(i)), ActionId.雷射戰輪, (float)remaining, SteamChakrams[i].Heading);
        }

        /// <summary>
        /// 雷射戰輪（4855，矩形長 70、寬 6）：兩條直線。記錄檔 n=0。
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：打到就陣亡（規則 3）。〔攻略：灰機〕約 9 萬並擊退，CGW 寫致死；
        /// 7.3 非坦克約 3 萬血、坦克約 4.6 萬血〔FF Logs〕。原本照非致命失誤處罰〔推論〕。
        /// </summary>
        private void SteamLasers()
        {
            var positions = RelativePositions();
            for (var i = 0; i < 2; i++)
            {
                var chakram = Actor(ChakramKey(i));
                var (position, heading) = SteamChakrams[i];
                var hits = Hits(LaserArea, position, heading, positions);
                if (chakram != null && chakram.IsActive)
                    chakram.ExecuteActionEffect(ActionId.雷射戰輪, chakram, heading, PartyActors(hits));
                foreach (var slot in hits)
                    TakeStrayHit(slot, "雷射戰輪", "站在雷射戰輪的直線上（約 9 萬，遠超過血量）。", HitKind.Default, chakram, lethal: true);
            }
        }

        /// <summary>
        /// 編號的目標。目標已陣亡時改打離 CC 最近、還活著的人〔推論：記錄檔第 3 次 3 號陣亡後，阿爾法之劍改朝東打到別人，規則未確定〕。
        /// </summary>
        private int WormholeTarget(int number)
        {
            var slot = Array.IndexOf(_numbers, number);
            if (IsAlive(slot))
                return slot;
            return NearestEligible(RelativePositions(), _cruiseChaserPosition);
        }

        private void CruiseChaserTeleport(int number)
        {
            var target = WormholeTarget(number);
            if (target < 0)
                return;
            var position = RelativePosition(target).Value;
            _cruiseChaserPosition = CruiseChaserSpot(position);
            // 繁中服分支（2026-12-19）：〔記錄檔〕+149.00 播過消失動作之後，每次瞬移 CC 都在新位置出現並播 1E43
            // （+158.02、+162.25、+166.49、+170.73，模型在 +157.77、+162.07、+166.26、+170.45 顯示）。原本只用 ShowBoss。
            Appear(Cc, _cruiseChaserPosition, HeadingTo(_cruiseChaserPosition, position));
        }

        /// <summary>
        /// CC 打編號〔記錄檔〕：單數號阿爾法之劍（4834，扇形）、雙數號超級摧毀者衝擊（49C3，矩形長 50、寬 10），
        /// 都附加魔法受傷加重約 10 秒＋物理受傷加重約 17 秒。易傷致死的例外見 <see cref="TeaP3Data.IsLethal"/>（CruiseChaser）。
        /// </summary>
        private void CruiseChaserStrike(int number)
        {
            var cc = Cc;
            var target = WormholeTarget(number);
            if (target < 0 || cc == null || !cc.IsActive)
                return;
            var positions = RelativePositions();
            var heading = HeadingTo(_cruiseChaserPosition, positions[target].Value);
            var odd = number % 2 == 1;
            var hits = Hits(odd ? AlphaSwordArea : ShockwaveArea, _cruiseChaserPosition, heading, positions);
            Turn(cc, heading);
            var name = odd ? "阿爾法之劍" : "超級摧毀者衝擊";
            var action = odd ? ActionId.阿爾法之劍_4834 : ActionId.超級摧毀者衝擊_49C3;
            cc.ExecuteActionEffect(action, Scene.Party[target], heading, PartyActors(hits));
            JudgeTargetedHits(hits, target, name, $"被打 {number} 號的{name}波及。", HitKind.CruiseChaser, cc, VulnerabilityApplier(cc, 10, 17), action);
        }

        /// <summary>
        /// 末世宣言的目標方向：從 BJ 的落點朝向這時（+161.54）離它最遠、還活著的人；沒有人時朝場地中心。
        /// 繁中服分支（2026-12-19，使用者決定，見 TeaP3Data.ApocalypticRayHeading）。照走位計畫最遠的是西北角的 1 號（BJ 在東北時是東北角的 2 號），和朝中心的方向相同；
        /// 練習者站錯變成最遠的人時，扇形會轉向他。
        /// </summary>
        private float ApocalypticRayTarget()
        {
            var positions = RelativePositions();
            var target = Farthest(positions, _landing);
            _rayTargetSlot = target;
            if (target < 0 || !positions[target].HasValue)
                return ApocalypticRayHeading(_landing);
            var heading = ApocalypticRayHeading(_landing, positions[target].Value);
            _host.LogSim(FormattableString.Invariant($"末世宣言朝離 BJ 最遠的 {Roles[target]}（{_numbers[target]} 號），面向 {heading:0.00}。"));
            return heading;
        }

        /// <summary>
        /// 末世宣言（484C ×5）：從 BJ 的落點、朝 +161.54 時決定的方向（<see cref="_rayHeading"/>）的扇形，五下方向固定。
        /// 繁中服分支（2026-12-19）：原本固定朝場地中心，註解寫「和朝向中心相差不到 0.05」；〔記錄檔〕第 3 次實際 −2.3081、朝中心 −2.4038，差 0.096。
        /// 站在落點上也會被打到（見 TeaP3Data.ApocalypticRayHits）。〔記錄檔〕第 3 次 D4 吃第一下 74353 陣亡：傷害遠超過血量。
        /// </summary>
        private void ApocalypticRay()
        {
            var heading = _rayHeading;
            var positions = RelativePositions();
            var hits = Enumerable.Range(0, 8)
                .Where(slot => positions[slot].HasValue && ApocalypticRayHits(positions[slot].Value, _landing, heading))
                .ToArray();
            var helper = Helper(RayHelper, World(_landing), heading);
            helper.ExecuteActionEffect(ActionId.末世宣言_484C, helper, heading, PartyActors(hits));
            // 繁中服分支（2026-12-19）：失誤說明寫出扇形瞄準的人；被跳的人沒有退到 BJ 身後時另外說明。
            // 繁中服分支（2026-12-19，審查修正）：用 _jumpedSlot 判斷是不是被跳的人，原本只看離落點不到 1.5 米（其他人走到落點附近時說明會寫錯）。
            var aim = _rayTargetSlot >= 0 && _rayTargetSlot < _numbers.Length
                ? $"扇形朝讀 484B 時離 BJ 最遠的 {Roles[_rayTargetSlot]}（{_numbers[_rayTargetSlot]} 號）；"
                : "";
            foreach (var slot in hits)
            {
                // 繁中服分支（2026-12-19）：審查時再補上距離條件。被跳的人退開之後才走進扇形（例如第 4、5 下時提早沿東邊場邊往北走）
                // 不是「沒有退到身後」，改用一般的說明；只有被跳的人還在落點附近（JumpedStillAtLandingRadius 內）才寫沒有退開。
                var reason = slot == _jumpedSlot && Vector2.Distance(positions[slot].Value, _landing) <= JumpedStillAtLandingRadius
                    ? $"被超級跳躍跳之後沒有退到殘暴正義號身後，被末世宣言打到（{aim}記錄檔一下 74k，傷害遠超過血量）。"
                    : $"站在末世宣言的扇形裡（{aim}記錄檔一下 74k，傷害遠超過血量）。";
                TakeStrayHit(slot, "末世宣言", reason, HitKind.Default, Bj, lethal: true);
            }
        }

        /// <summary>
        /// 失誤說明用：被跳的人離落點多近還算「沒有退到 BJ 身後」〔自訂〕。〔記錄檔〕實戰的 4 號退了約 2～2.2 米；走位計畫的退路在引導點後方約 1.41 米。
        /// 只影響說明文字，判定照扇形（<see cref="TeaP3Data.ApocalypticRayHits"/>）。
        /// </summary>
        private const float JumpedStillAtLandingRadius = 3f;

        /// <summary>
        /// 罪惡感（懺悔水池，4869／4868／4867，半徑 8／6／3）：該輪的編號踩自己的池〔記錄檔：5、6 → 7、8 → 1、2，單數西池、雙數東池〕，
        /// 附加魔法受傷加重 10 秒＋受傷加重 3 秒。易傷致死的例外見 <see cref="TeaP3Data.IsLethal"/>（Confession）。
        /// 沒人踩：繁中服分支（2026-12-18，使用者決定照攻略）發動強制告解（全體＋3 分鐘傷害降低）〔攻略：灰機〕，
        /// 身上有魔法受傷加重或受傷加重的人陣亡（魔法傷害，同罪惡感的例外）；CGW、MR 寫團滅，FF Logs 7.3 的戰報裡強制告解一次死 1～7 人。
        /// 原本只回報失誤〔推論〕。
        /// </summary>
        private void Confession(int round)
        {
            var ap = Ap;
            var positions = RelativePositions();
            var area = ActionArea.Circle(ConfessionRadius[round]);
            var action = round == 0 ? ActionId.罪惡感_4869 : round == 1 ? ActionId.罪惡感_4868 : ActionId.罪惡感_4867;
            Action<int> apply = slot =>
            {
                Status(slot, StatusId.魔法受傷加重, 10, ap);
                Status(slot, StatusId.受傷加重, 3, ap);
            };
            foreach (var west in new[] { true, false })
            {
                var pool = ConfessionPool(west, _westPoolSouth);
                var number = ConfessionSoaker(round, west);
                var soaker = Array.IndexOf(_numbers, number);
                var hits = Hits(area, pool, 0, positions);
                Scene.PointEffect(west ? 4 : 5, action, World(pool), 0, PartyActors(hits));
                var side = west ? "西" : "東";
                if (hits.Length == 0)
                {
                    var blamed = soaker >= 0 ? new[] { soaker } : Array.Empty<int>();
                    Report(MechanicError.Rule("強制告解", blamed, $"{side}邊的懺悔水池沒人踩（該踩的是 {number} 號），發動強制告解（全體傷害＋傷害降低）。")
                        .WithAttribution(blamed));
                    var everyone = AliveSlots.ToArray();
                    Scene.PointEffect(west ? 4 : 5, ActionId.強制告解, World(pool), 0, PartyActors(everyone));
                    PenaltyRaidwide(everyone, ap, slot => LethalVulnerability(slot, HitKind.Confession));
                    continue;
                }
                JudgeTargetedHits(hits, soaker, "罪惡感", $"不是這一輪該踩{side}池的人（該踩的是 {number} 號）。", HitKind.Confession, ap, apply, action);
            }
        }

        /// <summary>
        /// 十字聖禮（4857）：以至尊亞歷山大 (100,121.5) 為中心、面向北的十字（寬 16）：南北一臂沿 x＝100，東西一臂沿 y＝121.5（y≥113.5 都在範圍內）。
        /// 記錄檔 n=0，被打到當作傷害遠超過血量〔推論〕。繁中服分支（2026-12-19）：原本註解寫「十字沿 x＝100 與 y＝100」，和程式不符。
        /// </summary>
        private void WormholeSacrament()
        {
            var ap = Ap;
            var positions = RelativePositions();
            var hits = Hits(SacramentArea, WormholeAlexander, WormholeAlexanderHeading, positions);
            if (ap != null && ap.IsActive)
                ap.ExecuteActionEffect(ActionId.十字聖禮_4857, ap, WormholeAlexanderHeading, PartyActors(hits));
            foreach (var slot in hits)
                TakeStrayHit(slot, "十字聖禮", "站在十字聖禮的十字上（推論：傷害遠超過血量）。", HitKind.Default, ap, lethal: true);
        }

        /// <summary>
        /// 淨化射線（4A51，圓 5 米分攤）〔記錄檔：第 6 次 8 人分攤；第 3 次 3 人分攤，兩名 DPS 陣亡、坦克存活〕。
        /// 3 人以下分攤時非坦克陣亡〔推論〕。
        /// </summary>
        private void IncineratingHeat()
        {
            var ap = Ap;
            var target = IsAlive(_rayTarget) ? _rayTarget : RetargetIfDead(_rayTarget);
            if (target < 0 || ap == null || !ap.IsActive)
                return;
            var positions = RelativePositions();
            var hits = Hits(IncineratingHeatArea, positions[target].Value, 0, positions);
            ap.ExecuteActionEffect(ActionId.淨化射線, Scene.Party[target], null, PartyActors(hits));
            // 繁中服分支（2026-12-19）：首領傷害，分攤成功（沒有人因人數不足被判陣亡）時照人數分（SharedAbilities）；
            // 人數不足時照原本的處罰，整組不另外扣（不重複扣血）。沒勾選時同原本逐人 PunishHit 或 TakeIntendedHit。
            var failed = hits.Any(slot => IncineratingHeatLethal(hits.Length, IsTank(slot)));
            JudgeHits(hits, slot =>
            {
                if (IncineratingHeatLethal(hits.Length, IsTank(slot)))
                {
                    PunishHit(slot, "淨化射線", $"分攤只有 {hits.Length} 人（推論：3 人以下時非坦克承受不住）。", ap, lethal: true);
                    return false;
                }
                return JudgeIntended(slot, "淨化射線", HitKind.Default, ap);
            }, slot => !failed, null, ActionId.淨化射線, ap, shared: true);
        }

        /// <summary>
        /// 計數（4850，圓 5 米）：每個圈要正好 3 人〔攻略：consolegameswiki；BossMod：3～3 人〕。記錄檔成功時 n=0。
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：人數不是 3、或同一人同時在兩個圈裡，圈內的人全部陣亡〔攻略：灰機、MR、CGW；
        /// P2 記錄檔第 7 次 2 人時 9,999,999〕；人數對了，身上有易傷的人陣亡（規則 2，同 P2）。原本照非致命失誤處罰〔推論〕。
        /// </summary>
        private void Enumeration()
        {
            var positions = RelativePositions();
            var rings = new int[2][];
            for (var i = 0; i < 2; i++)
            {
                var marked = _enumerationTargets[i];
                rings[i] = IsAlive(marked) ? Hits(EnumerationArea, positions[marked].Value, 0, positions) : Array.Empty<int>();
            }
            var both = rings[0].Intersect(rings[1]).ToArray();
            for (var i = 0; i < 2; i++)
            {
                var marked = _enumerationTargets[i];
                if (!IsAlive(marked))
                    continue;
                var center = positions[marked].Value;
                var hits = rings[i];
                Scene.PointEffect(7 + i, ActionId.計數, World(center), 0, PartyActors(hits));
                string wrong = null;
                if (both.Length != 0)
                    wrong = $"{string.Join("、", both.Select(slot => Roles[slot]))} 同時在兩個計數的圈裡，兩個圈內的人全部陣亡。";
                else if (hits.Length != EnumerationCount)
                    wrong = $"計數的圈內要正好 {EnumerationCount} 人（實際 {hits.Length} 人），圈內的人全部陣亡。";
                if (wrong != null)
                {
                    Report(MechanicError.Rule("計數", hits, wrong).WithAttribution(both.Length != 0 ? both : hits));
                    Kill(hits);
                    continue;
                }
                foreach (var slot in hits.Where(HasVulnerability).ToArray())
                    PunishHit(slot, "計數", "身上還有易傷又吃到計數。", Ap, lethal: true);
            }
        }

        // ── 百萬神聖、召喚亞歷山大（+183～+207.82）──

        private void Megaholy(SimTimeline timeline)
        {
            timeline.At(183.0, LineUpForMegaholy, "百萬神聖：模擬隊員就位");
            timeline.At(187.16, () => CastFrom(Ap, ActionId.百萬神聖, 3.7f), "百萬神聖讀條 1");
            // 繁中服分支（2026-12-19）：首領傷害（全隊），沒勾選時只有演出。
            timeline.At(191.13, () => IncomingRaidwide(Ap, ActionId.百萬神聖), "百萬神聖 1");
            timeline.At(194.30, () => CastFrom(Ap, ActionId.百萬神聖, 3.7f), "百萬神聖讀條 2");
            timeline.At(198.27, () => IncomingRaidwide(Ap, ActionId.百萬神聖), "百萬神聖 2");
            timeline.At(204.77, () => Say(TeaSchedule.LineAlexanderPrimeJudgment, Scene.AlexanderPrimeName, Ap), "至尊亞歷山大：神聖審判的時刻到來了");
            timeline.At(204.83, () => CastBeforeDeparture(ActionId.召喚亞歷山大, 2.7f), "召喚亞歷山大讀條");
            timeline.At(205.0, () => GoAll(slot => JudgmentSpot(slot, 0), 400), "神聖審判：模擬隊員到 CC 旁");
            timeline.At(207.82, () =>
            {
                var ap = Ap;
                if (ap != null && ap.IsActive)
                    ap.ExecuteActionEffect(ActionId.召喚亞歷山大, ap);
            }, "召喚亞歷山大");
        }

        // ── 神聖審判（+213.61～+303.05）──

        /// <summary>〔記錄檔〕CC 在 +228.09、BJ 在 +242.61 倒下；至尊亞歷山大在 +281.53 剩 1 血。</summary>
        private const double CruiseChaserDiesAt = 228.09, BruteJusticeDiesAt = 242.61;
        /// <summary>CC 的黑暗命運讀完（+239.97）還沒打倒就全滅〔BossMod：EternalDarknessP3 是狂暴〕。</summary>
        private const double CruiseChaserDeadline = 239.97;
        /// <summary>〔記錄檔〕坦克三級極限技的減傷狀態（終極堡壘 196、原初大地 863、暗黑之力 864、靈魂之青 1931），8 秒。</summary>
        private static readonly uint[] TankLimitBreakStatuses = { 196, 863, 864, 1931 };
        private const double TankLimitBreakSeconds = 8;
        /// <summary>〔記錄檔〕神聖審判（487A）的施法者「亞歷山大」在 (109.83,88.84)。</summary>
        private static readonly Vector2 GiantAlexander = new Vector2(9.83f, -11.16f);
        private const int JudgmentHelper = 9;

        private void Judgment(SimTimeline timeline)
        {
            // 繁中服分支（2026-12-19）：原本至尊亞歷山大沒有消失與出現動作，+213.61 直接移到 (100,88)。
            // 〔記錄檔〕+211.97 1E39、+213.61 隱藏、+213.85 三者顯示、+214.11 CC 與至尊亞歷山大 1E43
            // （BJ 這次記錄檔沒有 1E43；模擬照舊用 Appear 讓 BJ 出現，確保 +178.92 消失後的隱藏能解除）。
            timeline.At(211.97, () => Vanish(Ap), "至尊亞歷山大消失");
            timeline.At(213.61, () =>
            {
                var bj = Bj;
                var cc = Cc;
                RestoreBoss(bj);
                RestoreBoss(cc);
                Appear(bj, JudgmentBruteJustice, 0);
                Appear(cc, JudgmentCruiseChaser, 0);
                // 〔記錄檔〕兩者最大血量改成 433785（原本的 20%）並回滿；血量照記錄檔，倒下由本預設判斷（DefeatWatch）。
                _cruiseChaserHealth = cc != null ? TrackHealth("巡航驅逐者", cc, TeaDamageData.CruiseChaserP3) : null;
                _bruteJusticeHealth = bj != null ? TrackHealth("殘暴正義號", bj, TeaDamageData.BruteJusticeP3) : null;
            }, "神聖審判：BJ、CC 出現");
            // 繁中服分支（2026-12-19）：出現時不可選中（原本是可選中，+214.02 再改成不可選中）；+215.18 的節點才改成可選中〔記錄檔〕。
            // 記錄檔裡至尊亞歷山大消失期間到 +214.02 前都還可以選中，模擬在 Vanish 時就不可選中，差約 2 秒。
            timeline.At(213.85, () =>
            {
                var ap = Ap;
                if (ap == null || !ap.IsActive)
                    return;
                Appear(ap, JudgmentAlexander, 0, targetable: false);
                ap.FollowTopEnmity = EnmityFollowMode.Disabled;
            }, "至尊亞歷山大出現");
            timeline.At(214.02, () =>
            {
                var ap = Ap;
                if (ap != null && ap.IsActive)
                {
                    ap.SetTargetable(false);
                    ap.SetStatus(StatusId.無敵, 0, 0, ap);
                }
                foreach (var boss in new[] { Bj, Cc })
                    if (boss != null && boss.IsActive)
                        boss.SetStatus(StatusId.英格瑪秘典_862, 0, 0, boss);
            }, "至尊亞歷山大無敵");
            // 繁中服分支（2026-12-19）：首領傷害（全隊），沒勾選時只有演出。
            timeline.At(214.11, () => IncomingRaidwide(Bj, ActionId.正義風暴), "正義風暴");
            timeline.At(215.18, () =>
            {
                var cc = Cc;
                var ap = Ap;
                // 繁中服分支（2026-12-19，問題 17）：可以選中時列回敵人列表（之前消失時被 HideBoss 移出，+213.61、+213.85 出現時不可選中）。
                if (cc != null && cc.IsActive)
                {
                    SetBossTargetable(cc, true);
                    Engage(cc);
                }
                if (ap != null && ap.IsActive)
                    SetBossTargetable(ap, true);
                // 〔記錄檔〕場地效果 3 號播放 8／保存 4（原作者標「北側超大亞歷山大」）。
                MapEffect(3, 8, 4);
            }, "CC、至尊亞歷山大可選中");
            timeline.At(215.27, () =>
            {
                var ap = Ap;
                CastFrom(Cc, ActionId.黑暗命運, 24.7f);
                CastFrom(ap, ActionId.神聖審判_4878, 74.7f);
                Tether(Bj, ap, 0x0C);
                Tether(Cc, ap, 0x0C);
                // 繁中服分支（2026-12-19，使用者回報 BJ 只站著疊傷害提高、沒有轉成火龍捲）：
                // 〔記錄檔〕+215.27 起 BJ 的模型狀態是 4（ActorControl 0x3F，遊戲一直重送到 BJ 倒下消失），倒下時清掉。
                ModelState(Bj, 4);
                DefeatWatch();
            }, "黑暗命運、神聖審判讀條");
            timeline.At(216.12, () =>
            {
                var bj = Bj;
                if (bj != null && bj.IsActive)
                {
                    // 繁中服分支（2026-12-19，問題 17）：可以選中時列回敵人列表（之前消失時被 HideBoss 移出）。
                    SetBossTargetable(bj, true);
                    Engage(bj);
                }
                // 審查修正（2026-12-16）：〔記錄檔〕CC 先倒（+228.09）、BJ 後倒，模擬隊員先打 CC。
                AttackTarget(_cruiseChaserDefeated ? bj : Cc);
            }, "BJ 可選中");
            // 〔記錄檔〕正義衝擊狂潮 4877 每 3.04 秒一下，紀錄中 8 下，慢場持續到倒下或神聖審判讀完，BJ 每下加一層傷害提高。
            // 繁中服分支（2026-12-20，審查修正）：時間改用 TeaP3Data.CrashingWaveAt（數值不變；資料產生器與測試也用）。
            for (var i = 0; CanContinueWaves(i + 1); i++)
            {
                var stacks = (ushort)(i + 1);
                timeline.At(CrashingWaveAt(i + 1), () =>
                {
                    var bj = Bj;
                    if (_bruteJusticeDefeated || bj == null || !bj.IsActive)
                        return;
                    Raidwide(bj, ActionId.正義衝擊狂潮);
                    // 繁中服分支（2026-12-19）：首領傷害（全隊），第 n 下是第一下的 CrashingWaveScale(n) 倍〔FF Logs〕；沒勾選時不做事。
                    // 傷害提高（0x1BB）不在減傷表裡，越打越痛只由倍數表現，不會重複算。
                    // 繁中服分支（2026-12-20，審查修正）：改用 IncomingHitAdjusted（IncomingHit 維持原本的參數，見 TeaPreset.Incoming.cs 開頭）。
                    // 紀錄裡殘暴正義號在第 8 下之前倒下的配置（A、D），之後幾下的減傷與治療由資料產生器借用另一組配置（TeaIncomingData 的 P3_A、P3_D）。
                    IncomingHitAdjusted((uint)ActionId.正義衝擊狂潮, $"正義衝擊狂潮（第 {stacks} 下）", AliveParty, bj, CrashingWaveScale(stacks));
                    bj.SetStatus(StatusId.傷害提高, 0, stacks, bj);
                }, $"正義衝擊狂潮 {i + 1}");
            }
            timeline.At(CruiseChaserDeadline, () =>
            {
                _cruiseChaserHealth?.Settle();
                ResolveAdds();
                if (_cruiseChaserDefeated)
                    return;
                var cc = Cc;
                if (cc != null && cc.IsActive)
                    cc.ExecuteActionEffect(ActionId.黑暗命運, cc, null, AliveParty);
                EnrageWipe("黑暗命運", "巡航驅逐者沒有在黑暗命運讀完前打倒。");
            }, "黑暗命運讀完（狂暴）");
            timeline.At(DivineJudgmentCastEnd, () =>
            {
                if (_finale.Resolved) return;
                _cruiseChaserHealth?.Settle();
                _bruteJusticeHealth?.Settle();
                ResolveAdds();
                _alexanderHealth?.Settle();
                ResolveJudgmentAt(Math.Max(Now, DivineJudgmentCastEnd));
            }, "神聖審判讀完（狂暴）");
        }

        private void ScheduleJudgment()
        {
            var start = _finale.Start;
            ScheduleAtOrNow(start + 0.15, ShowLimitBreak, "坦克三級極限技：量表與提示");
            ScheduleAtOrNow(start + 0.71, () => Say(TeaSchedule.LineCountdown10, Scene.AlexanderCountdownSpeaker), "距神聖審判還有 10 秒");
            ScheduleAtOrNow(start + 2.01, AlexanderLeaves, "至尊亞歷山大不可選中");
            ScheduleAtOrNow(start + 2.05, () => Vanish(Ap), "至尊亞歷山大消失");
            for (var i = 0; i < 5; i++)
            {
                var row = TeaSchedule.LineCountdown10 + 1 + (uint)i;
                ScheduleAtOrNow(start + 5.71 + i, () => Say(row, Scene.AlexanderCountdownSpeaker), $"距神聖審判還有 {5 - i} 秒");
            }
            // 繁中服分支（2026-12-19）：使用者回報最後的神聖審判看起來是場外的亞歷山大放的。
            // 原本只在 +287.28 從地面高度 0 放效果。改照記錄檔：輔助施法者「亞歷山大」（BNpcBase 9020、名稱 9225）在北邊場外的空中
            // (100,44.9)、高度 28.7、面向 0〔記錄檔：+282.08 的 03 行與 +282.24 的 271 行；20 行的座標 (91,106) 和名稱是 ACT 的舊快取，不能用〕，
            // +282.29 起讀 4A5A 4.7 秒，地面目標在場中 (99.99,99.99)、預兆面向 −π〔記錄檔：263 行〕，+287.28 結算，打到 0 人、
            // 效果位置在場中〔記錄檔：21 行與 264 行〕。最後一下 487A 仍由場內 (109.83,88.84) 的「亞歷山大」放（FinalJudgment）。
            ScheduleAtOrNow(start + 0.76, () =>
            {
                var helper = JudgmentCountdownCaster();
                CastFrom(helper, ActionId.未命名_4A5A, 4.7f, heading: (float)-Math.PI, ground: Center);
            }, "亞歷山大 4A5A 讀條（演出）");
            ScheduleAtOrNow(start + 5.75, () =>
            {
                var helper = JudgmentCountdownCaster();
                helper.ExecuteActionEffectAt(ActionId.未命名_4A5A, new Vector3(Center, 0), 0);
            }, "亞歷山大 4A5A（演出）");
            ScheduleAtOrNow(start + 6.86, UseTankLimitBreakIfNeeded, "模擬坦克開三級極限技");
            ScheduleAtOrNow(_finale.Impact, FinalJudgment, "神聖審判落下");
            ScheduleAtOrNow(start + 15.60, () =>
            {
                MapEffect(5, 2, 1);
                MapEffect(2, 8, 4);
                // 繁中服分支（2026-12-31）：天氣也在這時換成 P4 的。〔實戰影片〕白光散去時（P4 −2.8 秒）天空已經是 P4 的；
                // 記錄檔沒有天氣，和地板同一刻是〔推論〕（畫面全白）。原本到 P4 零點才換，看得到天空跳一下。
                Weather(Scene.P4.Weather);
            }, "場地換成 P4 地板");
            ScheduleAtOrNow(start + 18.49, () => Bgm(0x2C9), "P3 結束的音樂");
            ScheduleAtOrNow(_finale.End, End, "P3 結束");
        }

        /// <summary>〔記錄檔〕倒數演出 4A5A 的施法者「亞歷山大」在北邊場外的空中 (100,44.9)、高度 28.7。</summary>
        private static readonly Vector3 CountdownCasterPosition = new Vector3(0, -55.1f, 28.7f);

        /// <summary>
        /// 把第 <see cref="JudgmentHelper"/> 號輔助施法者放到倒數演出的位置（含高度）。之後用到這個輔助施法者的地方
        /// （FinalJudgment、P4）都透過 Helper／PlaceHelper 重新放位置，高度會回到 0。
        /// </summary>
        private SimActor JudgmentCountdownCaster()
        {
            var helper = Helpers[JudgmentHelper];
            helper.ActorSetPos(new Vector3(World(new Vector2(CountdownCasterPosition.X, CountdownCasterPosition.Y)), CountdownCasterPosition.Z), 0);
            return helper;
        }

        private bool Defeated(TeaBossHealth health, TeaDamageTarget data, double logTime)
        {
            if (Now < logTime - 0.05)
                return false;
            if (!DamageActive || health == null)
                return true;
            // 記錄檔的血量最後沒有扣到 0（倒下的那一下沒有記到），以記錄檔最後剩的血量當作打倒。
            return health.Hp <= data.MaxHp - data.Total[data.Total.Length - 1] + 1;
        }

        private void ResolveAdds()
        {
            if (!_cruiseChaserDefeated && Defeated(_cruiseChaserHealth, TeaDamageData.CruiseChaserP3, CruiseChaserDiesAt))
                DefeatCruiseChaser();
            if (!_bruteJusticeDefeated && Defeated(_bruteJusticeHealth, TeaDamageData.BruteJusticeP3, BruteJusticeDiesAt))
                DefeatBruteJustice();
            if (_alexanderHealth?.Zeroed == true) ResolveJudgment();
        }

        private void DefeatWatch()
        {
            Poll(0.2, () =>
            {
                ResolveAdds();
                return !(_cruiseChaserDefeated && _bruteJusticeDefeated) && Now < DivineJudgmentCastEnd;
            }, "神聖審判：BJ、CC 的血量");
        }

        private void DefeatCruiseChaser()
        {
            _cruiseChaserDefeated = true;
            _cruiseChaserHealth?.Stop(report: true);
            var cc = Cc;
            if (cc != null && cc.IsActive)
            {
                cc.StopCasting();
                Untether(cc);
                Scene.PlayDeath(cc);
                // 〔記錄檔〕倒下（+228.09）0.09 秒後播消失動作 1E39（+228.18）、0.58 秒後隱藏（+228.67）。
                // 繁中服分支（2026-12-19）：原本沒有消失動作，0.58 秒後直接隱藏。
                Scheduler.ScheduleAfter(0.09, () => Vanish(cc), "CC 倒下後消失");
            }
            if (!_bruteJusticeDefeated)
            {
                GoAll(slot => JudgmentSpot(slot, 1), 400);
                AttackTarget(Bj);
            }
        }

        /// <summary>模擬隊員的攻擊目標（只有演出；血量照記錄檔或依輸出扣血計算）。</summary>
        private void AttackTarget(SimActor boss)
        {
            if (boss == null || !boss.IsActive || boss.Entity.Hp == 0)
                return;
            try
            {
                Scene.EntityManager.SetCombatTarget(boss);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"切換模擬隊員的攻擊目標失敗：{error.Message}");
            }
        }

        private void DefeatBruteJustice()
        {
            _bruteJusticeDefeated = true;
            _bruteJusticeHealth?.Stop(report: true);
            var bj = Bj;
            if (bj != null && bj.IsActive)
            {
                Untether(bj);
                Scene.PlayDeath(bj);
                // 〔記錄檔〕倒下（+242.61）0.09 秒後播消失動作 1E39（+242.70）、1.08 秒後隱藏（+243.69）；消失前清掉旋轉的模型狀態（繁中服分支，2026-12-19）。
                // 繁中服分支（2026-12-19）：原本沒有消失動作，1.08 秒後直接隱藏。
                Scheduler.ScheduleAfter(0.09, () => Vanish(bj, beforeHide: () => ModelState(bj, 0)), "BJ 倒下後消失");
            }
            // 先結清無敵時段，再解除，避免把雙王仍存活時的攻擊補算到本體。
            _alexanderHealth?.Settle();
            var ap = Ap;
            if (ap != null && ap.IsActive)
                ap.RemoveStatus(StatusId.無敵, ap);
            GoAll(slot => JudgmentSpot(slot, 2), 400);
            AttackTarget(ap);
        }

        private void ResolveJudgment() => ResolveJudgmentAt(Now);

        private void ResolveJudgmentAt(double at)
        {
            if (!_finale.TryResolve(at, _bruteJusticeDefeated && _cruiseChaserDefeated, _alexanderHealth?.Zeroed == true))
                return;
            var ap = Ap;
            _alexanderHealth?.Stop(report: true);
            if (_finale.Enraged)
            {
                if (ap != null && ap.IsActive)
                    ap.ExecuteActionEffect(ActionId.神聖審判_4878, ap, null, AliveParty);
                EnrageWipe("神聖審判", "神聖審判讀完時至尊亞歷山大仍未被打倒。");
                return;
            }

            if (ap != null && ap.IsActive)
            {
                ap.StopCasting();
                ap.ExecuteActionEffect(ActionId.神聖審判_4879, ap);
            }
            ScheduleJudgment();
        }

        private void AlexanderLeaves()
        {
            var ap = Ap;
            if (ap != null && ap.IsActive)
                ap.SetTargetable(false);
        }

        private bool PractitionerIsTank()
        {
            if (IsDemo || !IsAlive(Self))
                return false;
            try
            {
                return SimEntityManager.IsTankJob(Scene.Party[Self].Job);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"無法讀取職業資料，改用小隊位置判斷是否為坦克：{error.Message}");
                return IsTank(Self);
            }
        }

        private void ShowLimitBreak()
        {
            try
            {
                Scene.EntityManager.ShowLimitBreakGauge(Me, 3, 30_000);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"極限技量表無法顯示：{error.Message}");
            }
            if (PractitionerIsTank())
                Hint("【神聖審判】你是坦克：請在神聖審判落下（約 15 秒後）前 8 秒內開坦克三級極限技。");
            // 從現在起記錄全隊身上第一次出現坦克三級極限技減傷的時間（8 秒後消失）。
            Poll(0.1, () =>
            {
                if (Now > _finale.Impact + 0.51)
                    return false;
                foreach (var slot in AliveSlots)
                    if (slot < _limitBreakSeenAt.Length && !_limitBreakSeenAt[slot].HasValue && HasTankLimitBreak(slot))
                    {
                        _limitBreakSeenAt[slot] = Now;
                        // 繁中服分支（2026-12-20，審查修正）：記下是哪一個減傷狀態（首領傷害的神聖審判用，見 FinalJudgment）。
                        if (_limitBreakStatus == 0)
                            _limitBreakStatus = TankLimitBreakStatusOn(slot);
                    }
                return true;
            }, "神聖審判：坦克三級極限技");
        }

        private bool HasTankLimitBreak(int slot)
            => IsAlive(slot) && TankLimitBreakStatuses.Any(status => Scene.Party[slot].Entity.HasStatus(status));

        /// <summary>slot 身上的坦克三級極限技減傷的狀態編號（沒有或已陣亡時 0）。繁中服分支（2026-12-20，審查修正）。</summary>
        private ushort TankLimitBreakStatusOn(int slot)
        {
            if (!IsAlive(slot))
                return 0;
            foreach (var status in TankLimitBreakStatuses)
                if (Scene.Party[slot].Entity.HasStatus(status))
                    return (ushort)status;
            return 0;
        }

        /// <summary>
        /// 落下時身上有坦克三級極限技的減傷，或剛出現過（9 秒內）。〔記錄檔〕MT 在 +288.39 開、+296.99 落下，相差 8.6 秒，
        /// 所以從第一次看到減傷算起多給 1 秒〔推論〕，避免減傷出現的延遲造成誤判。
        /// </summary>
        private bool CoveredByTankLimitBreak(int slot)
            => HasTankLimitBreak(slot)
                || slot < _limitBreakSeenAt.Length && _limitBreakSeenAt[slot].HasValue && Now - _limitBreakSeenAt[slot].Value <= TankLimitBreakSeconds + 1.0;

        /// <summary>
        /// 〔記錄檔〕MT 在 +288.39 開暗黑之力。練習者是坦克時由練習者自己開（同絕 光暗未來殲滅戰 P5 完整的做法），否則由模擬的坦克開（MT 優先）。
        /// </summary>
        private void UseTankLimitBreakIfNeeded()
        {
            if (PractitionerIsTank())
                return;
            SimActor tank = null;
            foreach (var slot in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
            {
                if (!IsAlive(slot) || !IsSimulated(slot))
                    continue;
                bool isTank;
                try
                {
                    isTank = SimEntityManager.IsTankJob(Scene.Party[slot].Job);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogWarning($"無法讀取 {Roles[slot]} 的職業資料：{error.Message}");
                    isTank = IsTank(slot);
                }
                if (isTank)
                {
                    tank = Scene.Party[slot];
                    break;
                }
            }
            var used = false;
            if (tank != null)
            {
                try
                {
                    used = Scene.EntityManager.UsePartyLimitBreak(tank, 3);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogWarning($"模擬坦克的三級極限技失敗：{error.Message}");
                }
            }
            if (used)
                return;
            // 模擬的限制（沒有活著的坦克、量表不足等）：不因此全滅。
            _limitBreakSimulationFailed = true;
            _host.LogWarning("模擬的坦克無法施放三級極限技，神聖審判不檢查極限技。");
        }

        /// <summary>
        /// 神聖審判（487A，全場）〔記錄檔：MT 開三級極限技，全員 12k～24k〕。落下時全隊身上要有坦克三級極限技的減傷，
        /// 沒有就全滅〔推論：記錄檔沒有沒開的例子〕。之後全員擊倒（〔記錄檔〕57 秒，P3→P4 的過場；單獨練習時只給 6 秒〔自訂〕）。
        /// </summary>
        private void FinalJudgment()
        {
            // Helper 會把位置連同高度重設（倒數演出時這個輔助施法者在高度 28.7 的空中）。
            var helper = Helper(JudgmentHelper, World(GiantAlexander));
            helper.ExecuteActionEffect(ActionId.神聖審判_487A, helper, null, AliveParty);
            if (!_limitBreakSimulationFailed)
            {
                // 審查修正（2026-12-16）：逐人判定（規則 4）。沒有減傷的人陣亡（傷害遠超過血量，規則 3〔推論〕）；全員都沒有就全滅。
                var alive = AliveSlots.ToArray();
                var uncovered = alive.Where(slot => !CoveredByTankLimitBreak(slot)).ToArray();
                if (alive.Length != 0 && uncovered.Length == alive.Length)
                {
                    EnrageWipe("神聖審判", "落下時全隊沒有坦克三級極限技的減傷（推論：沒開會全滅）。");
                    return;
                }
                foreach (var slot in uncovered)
                    PunishHit(slot, "神聖審判", "落下時身上沒有坦克三級極限技的減傷（推論：傷害遠超過血量）。", helper, lethal: true);
                // 繁中服分支（2026-12-19）：首領傷害，有坦克三級極限技減傷的人照扣（減傷表裡 80%，加上計畫的減傷與護盾；未減傷約非坦克 5 倍、
                // 坦克 2.1 倍血量〔FF Logs〕）。沒勾選時不做事（同原本：逐人判定，沒有減傷的陣亡）。
                // 繁中服分支（2026-12-20，審查修正）：原本只靠 9 秒容許（減傷剛消失）算有的人不扣，身上還有減傷的人反而扣約 1 倍血量，
                // 結果取決於不到一秒的時間差。改成容許期間內的人也照扣，當作身上還有那個 80% 的減傷（assumedStatus）〔自訂〕：
                // 減傷狀態用現在身上有的人的（一次極限技全隊是同一個狀態），都沒有時用輪詢記下的，再沒有時用終極堡壘（196，四種都是 80%）。
                if (IncomingActive)
                {
                    var covered = alive.Where(slot => IsAlive(slot) && Array.IndexOf(uncovered, slot) < 0).ToArray();
                    var limitBreak = covered.Select(TankLimitBreakStatusOn).FirstOrDefault(status => status != 0);
                    if (limitBreak == 0)
                        limitBreak = _limitBreakStatus != 0 ? _limitBreakStatus : (ushort)TankLimitBreakStatuses[0];
                    IncomingHitAdjusted((uint)ActionId.神聖審判_487A, "神聖審判", PartyActors(covered), helper, 1, limitBreak);
                }
            }
            var knockdown = Embedded ? 57f : 6f;
            foreach (var slot in AliveSlots.ToArray())
                SafeStatus(slot, StatusId.擊倒, knockdown, helper, TeaTransitionData.KnockdownParam);
        }

        private void End()
        {
            _alexanderHealth?.Stop(report: false);
            _cruiseChaserHealth?.Stop(report: false);
            _bruteJusticeHealth?.Stop(report: false);
            HideBoss(Ap);
            HideBoss(Cc);
            HideBoss(Bj);
            foreach (var actor in MechanicActors)
                HideMechanic(actor);
            // 繁中服分支（2026-12-19）：首領傷害，單獨練習時關閉；全程串接時不關（P4 在它的零點換段落，護盾帳本、護盾條、假補師延續）。
            StopIncomingOnEnd();
            FinishPhase();
        }
    }
}
