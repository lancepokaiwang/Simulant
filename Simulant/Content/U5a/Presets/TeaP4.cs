using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.LayoutEngine;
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
using static Simulant.Content.U5a.Data.TeaP4Data;
using IncomingPhase = Simulant.Content.U7a.Data.IncomingPhase;
using PlannedCast = Simulant.Content.U7a.Data.PlannedCast;
using PlannedStatus = Simulant.Content.U7a.Data.PlannedStatus;
using NativeEventObject = Simulant.Game.FFCS.Client.Game.Object.EventObject;
using SharedGroupInstance = Simulant.Game.FFCS.Client.LayoutEngine.Group.SharedGroupLayoutInstance;

namespace Simulant.Content.U5a.Presets
{
    // 繁中服分支（2026-12-19）議題 12 審查後：舊選項的列舉 TeaP4MotionRule 搬到 TeaP4Data（測試專案連結得到，單元測試保護名稱）。

    /// <summary>
    /// 絕 亞歷山大殲滅戰 P4（完美亞歷山大）完整（繁中服分支新增，2026-12-16）：從 P3→P4 的轉場到時間牢獄讀完（時間切）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔的第 6 次開怪；時間、站位、點名的規則與來源在 Data/TeaP4Data.cs。
    /// 時間軸的零點是 P4 音樂（記錄檔 581.68，TeaSchedule.P4）。
    /// 首領的實體名稱用 "PerfectAlexander"（全程串接共用），四個未來的分身用 "PaFuture1"～"PaFuture4"（只有 P4 用）。
    /// P3→P4 的合體演出 2026-12-31 在國際服客戶端錄影比對過；各機制尚未逐項在遊戲內實測。
    /// </summary>
    [PhaseSelectionOrder(4.0)]
    internal sealed partial class TeaP4 : TeaPreset
    {
        /// <summary>本預設同時用到的輔助施法者：0～7 對各隊員的演出（神聖大審判的預兆與爆炸用 0～8），8～15 是未來觀測裡「未來的自己」。</summary>
        internal new const int HelperCount = 16;
        private const int FutureHelper = 8;

        internal const string BossKey = "PerfectAlexander";
        internal static readonly string[] CloneKeys = { "PaFuture1", "PaFuture2", "PaFuture3", "PaFuture4" };

        // ── Enums.cs 沒有列出的編號 ──
        // 〔記錄檔〕強制移動的兩個狀態（只有這兩個不在列舉裡）：接觸禁止命令（朝橘色誘導走）、逃亡禁止命令（背向紫色誘導走）。
        private const StatusId ContactProhibition = (StatusId)0xBEF;
        private const StatusId EscapeProhibition = (StatusId)0xBF1;
        // 〔推論〕記錄檔那一場沒有出現、照編號排列推測的技能（客戶端技能表沒有這一列時不播放）：
        // 行動命令沒在移動而陣亡 0x4880（靜止命令失敗是 0x4881）、未來裡的靜止命令 0x4B0E 與 0x489A（行動命令是 0x4B0D、0x4899）、
        // 分身下達的靜止命令 0x49AC（行動命令是 0x49AB）、未來裡的分攤版制導 0x48A1 與 0x48A3（分散版是 0x48A0、0x48A2）。
        private const uint MotionFailId = 0x4880, FutureStill1Id = 0x4B0E, FutureStill2Id = 0x489A, StillIssuedId = 0x49AC;
        private const uint FutureStackId = 0x48A1, FutureStackBaitsId = 0x48A3;
        /// <summary>
        /// 繁中服分支（2026-12-19）：β分身下達的分攤版制導 0x49AE（分散版 49AD〔記錄檔〕）。〔推論〕本機筆記照 cactbot 的觸發器正則推得，
        /// 客戶端技能表有這一列（名稱「制導」）；沒有這一列時改放 49AD。
        /// </summary>
        private const uint StackGuidanceIssuedId = 0x49AE;
        /// <summary>〔記錄檔〕隊員連到未來的自己的連線（0062）、強制接近（001C）、禁止接近（001D）。</summary>
        private const uint FutureTether = 0x62, NearTether = 0x1C, FarTether = 0x1D;
        /// <summary>〔記錄檔〕時間牢獄凍結時附加的 808 狀態參數（格子 86、時間牢獄命中 95）。</summary>
        private const ushort FreezeParam = 86, PrisonFreezeParam = 95;
        /// <summary>
        /// 繁中服分支（2026-12-19）議題 12：命令判定的取樣從判定前幾秒開始〔自訂〕：判定窗最長 0.5 秒（行動命令），
        /// 再加判定延遲的上限 1 秒（練習者本人的讀條沒有延遲補償，判定窗要往前移延遲那麼久，見 ObserveCommandSlot）。
        /// 其他時間安排（停手、踏步、終審判決到位）在 TeaP4Data。
        /// </summary>
        private const double CommandSampleLead = MotionCommandWindow + Core.Latency.LatencyMath.MaxSeconds + 0.05;

        private static readonly (StatusId Status, float Seconds)[] NoStatus = new (StatusId, float)[0];
        /// <summary>〔記錄檔〕個體斷罪、群體斷罪：魔法受傷加重 3.96 秒。</summary>
        private static readonly (StatusId Status, float Seconds)[] GuidanceStatus = { (StatusId.魔法受傷加重, 3.96f) };
        /// <summary>〔記錄檔〕污名、連帶、重罰神判：魔法受傷加重 3.96 秒＋物理受傷加重 10.96 秒。</summary>
        private static readonly (StatusId Status, float Seconds)[] SentenceStatus = { (StatusId.魔法受傷加重, 3.96f), (StatusId.物理受傷加重, 10.96f) };
        /// <summary>〔記錄檔〕正義之躍：物理受傷加重 4.96 秒。</summary>
        private static readonly (StatusId Status, float Seconds)[] JumpStatus = { (StatusId.物理受傷加重, 4.96f) };
        /// <summary>〔記錄檔〕誅罰：物理受傷加重 30 秒。</summary>
        private static readonly (StatusId Status, float Seconds)[] BusterStatus = { (StatusId.物理受傷加重, PunishmentVulnerabilitySeconds) };

        private static readonly (string Name, double At)[] SectionList =
        {
            ("從頭（轉場）", 0.0),
            ("完美亞歷山大可選中", TargetableAt),
            ("終審判決", VerdictCastAt),
            ("制導", Guidance1CastAt),
            ("未來觀測α", Alpha4895At),
            ("加重誅罰（第一次）", PunishmentAt[0]),
            ("未來觀測β", Beta4895At),
            ("神聖大審判（第一次）", GrandJudgmentAt[0]),
            ("時間牢獄", Prison4895At),
        };

        public TeaP4() : base(HelperCount)
        {
        }

        public override PhaseData Phase => Scene.P4;
        public override string Name => "P4 完整（完美亞歷山大）";
        // 繁中服分支（2026-12-20，最終審查修正）：說明補上出招前的血量、練習者造成的缺口與分攤人數，日期跟著改。
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);

        public override string Description => "繁中版新增，轉場演出在國際服客戶端錄影比對過，機制尚未逐項在遊戲內實測。依使用者的 ACT 記錄檔（打到時間切的一場）重現 P4，時間、站位都照那一場。\n\n" +
            "流程：P3→P4 轉場（約 51 秒，遊戲原生的合體演出）→ 完美亞歷山大可選中 → 終審判決（兩道命令＋強制移動）→ 制導兩次（分散、分攤順序隨機）→ " +
            "未來觀測α → 加重誅罰 → 未來觀測β → 加重誅罰 → 神聖大審判 → 加重誅罰 → 神聖大審判 → 時間牢獄（時間切）。" +
            "不勾「依輸出扣血」時首領血量照記錄檔播放，時間牢獄命中 3 秒後全滅（記錄那一場剩約 1.3%）。" +
            "勾選時改用 FF Logs 7 場通關紀錄（P4 陣亡不超過 1 人）的平均：沒有人失誤時約在時間牢獄讀條中（P4 第 380 秒，可選中後約 328 秒）打倒首領，" +
            "本輪結束（之後的演出沒有資料；打倒時解除所有人的時間停止，籠子回到待機，自訂）。你要打出你那個位置的份（通關紀錄裡同職能的平均），打不夠、時間牢獄讀完前沒打光就照時間切全滅。\n\n" +
            "站位（以場地北方為上）：\n" +
            "· 平常坦克在首領北邊、其他人在南邊。\n" +
            "· 終審判決：橘色誘導站北邊（離中心 14 米），紫色誘導站南邊，其他六人站在紫色誘導北邊 2 米；強制移動的 5 秒內兩位誘導無法移動，橘色朝橘色誘導走、紫色背向紫色誘導走，都往北走 20 米。\n" +
            "· 制導：分散照記錄每人固定的位置；分攤是坦克與治療在北、DPS 在南，兩個點名在同一組時由編號較大的點名者和搭檔（MT↔D1、ST↔D2、H1↔D3、H2↔D4）交換。\n" +
            "· 未來觀測α：污名站在安全分身前面，其他人到對面；從場地南邊看，重罰三人在西、連帶與無在東（照記錄；「照攻略」時左右對調）。\n" +
            "· 未來觀測β：影子互相連線時，頭上顯示光（橘色）或暗（紫色）。紫色誘導站東邊（離中心 17 米），橘色誘導站北偏西場邊，其他人站在紫色誘導西邊 1～2 米；強制移動的 5 秒內兩位誘導無法移動，結束後連帶分攤組在北，三位被跳的人在東、西、南的場邊；" +
            "之後分散（或分攤：橘色四人在北、紫色四人在南各一組），再全員進拜火聖禮分身的月環裡。\n" +
            "· 加重誅罰：第一次雙坦分攤三下，第二次 ST、第三次 MT 開無敵單吃三下與接續的誅罰。每輪誅罰鎖定後，另一坦退到 5 米外，第三下結束再挑釁。真人請自行開無敵及換坦。\n" +
            "· 神聖大審判：先站在最後爆炸那一組的格子，第一組爆炸後走到隔壁第一組的格子，在那裡吃株連分攤。\n" +
            "· 時間牢獄：每人站一個格子，照攻略補 → 坦 → 遠 → 近（東北 H1、東 H2、東南 ST、南 MT、西南 D3、西 D4、西北 D1、北 D2）。\n\n" +
            "判定：身上還有同種受傷加重（魔法或物理）時又被同種傷害打到會陣亡（〔記錄檔〕身上只有物理受傷加重時被魔法的個體斷罪打到沒有陣亡）；" +
            "第一次被不該打到的機制打到附加受傷加重與傷害降低；十字聖禮、神聖大審判的爆炸、拜火聖禮、沒有遵守行動／靜止命令、碰到橘色誘導、誓約神判失敗直接陣亡；" +
            "非坦克吃到誅罰直接陣亡；連帶神判一人吃、株連少人、逃亡禁止命令離紫色誘導超過 30 米（推論）、誅罰後沒換坦被普攻打到也陣亡；" +
            "時間牢獄的牢籠落下時格子裡沒有人立刻全滅。示範模式下替身一樣判定。\n" +
            // 繁中服分支（2026-12-19）議題 12：命令改照攻略判定，說明跟著改。
            "行動／靜止命令（預設照攻略）：行動命令判定前 0.5 秒內要有動作（移動、跳、轉身或讀條），完全站著不動會陣亡；" +
            "靜止命令判定前 0.25 秒內不能移動、跳、轉身、讀條、用技能或普攻（坦克和近戰要先停普攻）。有判定延遲時，你的動作要再提早那麼久。" +
            "模擬隊員在行動命令時原地踏步、在靜止命令前後停手。選項「寬鬆」是舊版的判定（行動命令站著也通過，靜止命令只看有沒有走動）。\n\n" +
            "提示：未來觀測裡會出現每個人的影子（未來的自己），照記錄的路線走動，預演結束前被未來的機制打死；分工與命令另外用默語告訴你（自訂）。\n\n" +
            "推論或自訂的部分：命令的判定窗（行動 0.5 秒、靜止 0.25 秒）與門檻（移動 0.1 米、高度 0.1 米、轉向約 3 度）、瞬發技能與普攻不算行動命令的動作、強制移動用 5 秒走 20 米的直線近似、碰到橘色誘導的距離（1 米）、" +
            "誓約神判的距離（強制接近 5 米內、禁止接近 30 米以上）、拜火聖禮的內徑（6 米）、α的安全分身只在北偏東或北偏西、十字的順序、" +
            "β分散時依月環位置旋轉站位、β的分攤版（記錄是分散）、神聖大審判走的格子、時間牢獄格子的順序（照攻略固定，記錄那一場不同）、點名都是隨機。\n" +
            // 繁中服分支（2026-12-19）：首領傷害（實驗性，見 TeaPreset.Incoming.cs），說明跟著改（原本寫首領普攻的傷害沒有計算）。
            "P3→P4 的轉場播的是遊戲原生的合體演出（介面會自動隱藏，約 40 秒後恢復；演出中按暫停或停止會立刻還原介面，不接著演）。\n\n" +
            "和實戰不同：影子的路線照記錄那一場（依未來角色套用；β分攤版的影子也照分散版走）；" +
            "沒勾選「首領傷害」時首領各招與普攻的傷害沒有計算（普攻只用來判定誅罰後有沒有換坦）。\n\n" +
            "勾選「首領傷害」（實驗性，尚未實測）時，首領每一招照 FF Logs 通關紀錄的比例扣血，假隊友照「假隊友配置」那一場開減傷、上盾、補血。" +
            "處理成功的人才扣（分攤照人數分，失誤站進分攤的人、這一下被判陣亡的人也分走一份），失誤被打到的人照上面的判定處罰、不另外扣；" +
            "每一招打到人之前，被打到的人血量比紀錄那一場同一招結算前少時，假補師補到那個比例（和實戰不同；紀錄的治療常因分工不同補到別人身上），" +
            "你那個位置在紀錄裡的減傷、護盾、治療你沒做到造成的缺口不補；" +
            "首領普攻扣一仇（誅罰後沒換坦的先照上面的規則陣亡）；誅罰只扣目標，要開無敵或重減傷；正義之躍是分身出的，首領身上的雪仇等減傷不算。" +
            "誓約神判在 P4 幾乎沒有傷害，不扣。打倒完美亞歷山大時首領傷害跟著結束。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            SectionOption(SectionList.Select(section => section.Name).ToArray()),
            // 繁中服分支（2026-12-19）議題 12：使用者決定預設「照攻略」；原本的「照記錄（站著也會通過）」改名為「寬鬆」。
            // 原本說明寫「記錄檔裡行動命令判定時全員都站著」是錯的：重新查高度，多數人是在跳或在走（見 TeaP4Data 的命令判定註解）。
            // 屬性改名為 CommandRule（舊的 MotionRule 只供舊重播檔還原），存過的舊選項不會套到新選項上。
            new ComboBoxOption<TeaP4CommandRule>(nameof(CommandRule), "行動／靜止命令的判定", TeaP4CommandRule.Guide, new Map<TeaP4CommandRule>
            {
                [TeaP4CommandRule.Guide] = "照攻略（行動命令要動，靜止命令完全不能動）",
                [TeaP4CommandRule.Lenient] = "寬鬆（行動命令站著也通過，靜止命令只看有沒有走動）",
            }, "照攻略：行動命令判定時要在移動、跳、轉身或讀條，完全站著不動會陣亡；" +
                "靜止命令判定時不能移動、跳、轉身、讀條、用技能，普攻也算（坦克和近戰要先停普攻或取消選中首領）。" +
                "記錄檔裡行動命令時多數人在跳或在走，但也有人判定時已落地仍通過，所以行動命令看判定前 0.5 秒內有沒有動（推論）。" +
                "寬鬆是舊版的判定：行動命令一律通過，靜止命令只看判定前 0.25 秒有沒有走動。模擬隊員兩種都會在行動命令時踏步、在靜止命令前後停手。"),
            DamageOption(),
            // 繁中服分支（2026-12-19）：首領傷害（實驗性，見 TeaPreset.Incoming.cs）；單獨練習 P4 也能用，全程由最上層決定。
            IncomingOption(),
            IncomingLineupOption(),
            new ComboBoxOption<AlphaLayout>(nameof(AlphaGroups), "未來觀測α的分組", AlphaLayout.Record, new Map<AlphaLayout>
            {
                [AlphaLayout.Record] = "照記錄（從南邊看重罰在西）",
                [AlphaLayout.Guide] = "照攻略（左右對調）",
            }, "污名站在安全分身前面，其他人到對面分兩組。記錄那一隊的重罰組在西（從場地南邊看是左邊），和攻略相反。"),
        };

        /// <summary>行動／靜止命令的判定（繁中服分支（2026-12-19）新增，議題 12；取代舊的 MotionRule）。</summary>
        [SimOption]
        public TeaP4CommandRule CommandRule { get; set; }

        /// <summary>
        /// 舊版的「行動命令的判定」（tc 版本到 2026-12-19 為止的選項 MotionRule），只供舊重播檔還原（繁中服分支（2026-12-19），議題 12）：
        /// 舊紀錄都記著這個值（照記錄 Record／照攻略 Guide），重播時照當時的判定（舊的照記錄＝現在的寬鬆），不套用新的照攻略，
        /// 隊員死活才會和當時相同。沒有 SimOption 標記，不會出現在介面，也不會被新的紀錄記下；一般練習時一定是 null。
        /// 屬性名稱、只有 setter、ReplayLegacyOption 標記都不能改（重播檔記的是「MotionRule Record」），單元測試讀這個檔案檢查。
        /// </summary>
        [ReplayLegacyOption]
        internal TeaP4MotionRule MotionRule { set => _legacyMotionRule = value; }

        private TeaP4MotionRule? _legacyMotionRule;

        /// <summary>這一輪實際採用的命令判定（見 TeaP4Data.ResolveCommandJudging）。</summary>
        private CommandJudging Judging => ResolveCommandJudging(CommandRule,
            _legacyMotionRule.HasValue ? _legacyMotionRule.Value == TeaP4MotionRule.Guide : (bool?)null);

        [SimOption]
        public AlphaLayout AlphaGroups { get; set; }

        protected override IReadOnlyList<(string Name, double At)> Sections => SectionList;

        internal override double EmbedDuration => PrisonHitAt;

        // ── 首領傷害（繁中服分支，2026-12-19，見 TeaPreset.Incoming.cs）──
        // 勾選時假隊友的職業與血量上限固定成選到的那一組；沒勾選時回傳 null，行為不變（同 TeaP1）。
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingPartyRoles();
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingPartyMaxHp();

        /// <summary>
        /// 首領傷害的主要首領：完美亞歷山大（P4 沒有第二個首領）。計畫裡首領方的減傷（雪仇、牽制、昏亂）放在它身上；
        /// 分身出的正義之躍只讀分身身上的（見 IncomingHit：P4 不是 P3，其他敵人不合併計畫的對象）。
        /// </summary>
        protected override SimActor IncomingBoss => Boss();

        // ── 每輪的隨機結果 ──
        private VerdictRole[] _verdict = new VerdictRole[PartySize];
        private bool _verdictStillFirst;
        private bool _guidanceSpreadFirst;
        private int _stackFirst, _stackSecond;
        /// <summary>群體斷罪讀條時決定的分組（true＝北組）；結算時沿用，點名者在結算前陣亡也不重新分組。</summary>
        private bool[] _stackNorth;
        private AlphaRole[] _alpha = new AlphaRole[PartySize];
        private CloneSpot _alphaSafe;
        private bool _alphaMotion1, _alphaMotion2;
        private int[] _beta = new int[PartySize];
        private CloneSpot _donutJumper;
        private bool _betaSpread;
        private readonly string[] _judgmentOrders = new string[2];

        // ── 執行中的狀態 ──
        private readonly Vector2?[] _future = new Vector2?[PartySize];
        /// <summary>繁中服分支（2026-12-18）：未來觀測裡看得見的「未來的自己」（影子）；_shadowRound 每次生成加一，舊的回呼不再動作。</summary>
        private readonly SimActor[] _shadows = new SimActor[PartySize];
        private int _shadowRound;
        private bool _futuresShown;
        // 全程在 P3 結束時傳入。只隱藏隊員影子與連線，首領的分身、抽籤、實際結算仍照常。
        internal bool CanSeeFutures { get; set; }
        /// <summary>繁中服分支（2026-12-18）：時間牢獄的八個籠子（順序同 PrisonCells）。</summary>
        private readonly EventObject[] _cages = new EventObject[PrisonCells.Length];
        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：每格的 EObj 是否已綁定到它的場地組（<see cref="CheckCageBinding"/> 確認）。
        /// 沒有綁定的格子除了 019D 之外，另外直接播放場地組的時間軸（<see cref="PlayCageGroups"/>）。
        /// </summary>
        private readonly bool[] _cageBound = new bool[PrisonCells.Length];
        /// <summary>
        /// 繁中服分支（2026-12-19，審查修正）：已綁定、但送出 019D 0.3 秒後場地組沒有播放的格子（<see cref="VerifyCagePlayback"/>）；
        /// 之後這一格的狀態一律另外直接播放。
        /// </summary>
        private readonly bool[] _cage019DIneffective = new bool[PrisonCells.Length];
        /// <summary>每格改變狀態的序號；0.3 秒後的檢查只替該格最新的狀態補播（從中途開始時同一刻會連續設好幾個狀態）。</summary>
        private readonly int[] _cageStateSerial = new int[PrisonCells.Length];
        /// <summary>「籠子出現」時由本預設啟用（SetActive(true)）的場地組；打倒首領、籠子回到待機時再關閉。</summary>
        private readonly bool[] _cageActivated = new bool[PrisonCells.Length];
        /// <summary>這一輪已經記過警告的籠子問題（<see cref="WarnCage"/>；之後同一個問題只記一般日誌，避免洗版）。</summary>
        private readonly HashSet<string> _cageWarned = new HashSet<string>();
        /// <summary>每輪開始（PrepareExercise）與停止（OnStop）時加一，舊的綁定檢查與播放檢查不再寫入結果。</summary>
        private int _cageRound;
        /// <summary>八格全部（籠子出現、回到待機時一起設）。</summary>
        private static readonly int[] AllCageCells = Enumerable.Range(0, PrisonCells.Length).ToArray();
        /// <summary>
        /// GameObject+0x108：EObj 綁定的場地組（SharedGroupLayoutInstance*）。〔遊戲資料〕取自繁中服衛月附帶的 FFXIVClientStructs
        /// （本專案的 GameObject 沒有宣告），客戶端改版後要重新核對；讀錯只影響「有沒有綁定」的判斷。
        /// </summary>
        private const int BoundSharedGroupOffset = 0x108;
        /// <summary>生成後多久檢查綁定、每次改變籠子狀態後多久記錄播放狀態〔自訂〕。</summary>
        private const double CageBindingCheckDelay = 0.5, CagePlaybackLogDelay = 0.3;
        private readonly Vector2?[] _motionSample = new Vector2?[PartySize];
        private readonly Vector2[] _home = new Vector2[PartySize];
        private readonly Vector2?[] _landing = new Vector2?[3];
        private readonly int[] _jumpTarget = { -1, -1, -1 };
        private int _busterTarget = -1;
        private int _bindingTarget = -1;
        /// <summary>吃了誅罰（物理受傷加重 30 秒）的坦克與受傷加重結束的時間；換坦檢查用。</summary>
        private int _busterVulnerable = -1;
        private double _busterVulnerableUntil;

        protected override void PrepareExercise()
        {
            _verdict = VerdictRoles(Random);
            _verdictStillFirst = Random.Next(2) == 0;
            _guidanceSpreadFirst = Random.Next(2) == 0;
            var stack = Shuffle(Random, PartySize);
            _stackFirst = stack[0];
            _stackSecond = stack[1];
            _stackNorth = null;
            _alpha = AlphaRoles(Random);
            _alphaSafe = AlphaSafeCandidates[Random.Next(AlphaSafeCandidates.Length)];
            _alphaMotion1 = Random.Next(2) == 0;
            _alphaMotion2 = Random.Next(2) == 0;
            _beta = BetaRoles(Random);
            _donutJumper = BetaJumpers[Random.Next(BetaJumpers.Length)];
            _betaSpread = Random.Next(2) == 0;
            for (var i = 0; i < _judgmentOrders.Length; i++)
                _judgmentOrders[i] = JudgmentOrders[Random.Next(JudgmentOrders.Length)];
            CanSeeFutures = true;
            Array.Clear(_future, 0, _future.Length);
            _futuresShown = false;
            Array.Clear(_motionSample, 0, _motionSample.Length);
            Array.Clear(_landing, 0, _landing.Length);
            for (var i = 0; i < _jumpTarget.Length; i++)
                _jumpTarget[i] = -1;
            _busterTarget = -1;
            _bindingTarget = -1;
            _busterVulnerable = -1;
            ResetCageState();
            ResetTransition();
        }

        protected override void PrepareActors(Action ready)
        {
            var actors = new List<(string, Action<Action<SimActor>>)>
            {
                Boss(BossKey, Scene.PerfectAlexanderBase, Scene.PerfectAlexanderName, Scene.PerfectAlexanderHp),
            };
            // 〔記錄檔〕四個分身（B74～B77）和首領是同一種實體（BNpcBase 11349、名稱 9042），不可選中、不在敵人列表。
            foreach (var key in CloneKeys)
                actors.Add(Mechanic(key, Scene.PerfectAlexanderBase, Scene.PerfectAlexanderName, Scene.PerfectAlexanderHp));
            // 繁中服分支（2026-12-31）：P3→P4 原生演出用的四個角色。
            actors.AddRange(SceneActors());
            AcquireAll(ready, actors.ToArray());
        }

        protected override SimPosition InitialPartyPosition(int slot, int section)
        {
            if (section <= 0)
                return Spot(Center, 2);
            if (section <= 2)
                return Spot(OpeningSpots[slot], 0.6f);
            return Spot(UptimeSpots[slot], 0.6f);
        }

        protected override void BeforeMainTimeline()
        {
            // 〔記錄檔〕P3 結尾的神聖審判讓全員擊倒 57 秒，P4 的 51.4 秒左右解除。單獨練習時從 0 秒補上；串接時由 P3 給。
            if (FromPreviousPhase)
                return;
            // 繁中服分支（2026-12-31）：場地先擺成 P3 剛結束的樣子，齒輪與橫樑照記錄檔在 46.72 秒才出現。
            PrepareArena();
            ScheduleAtOrNow(0, () =>
            {
                // 審查修正（2026-12-16）：同 P3，用 SafeStatus（狀態會鎖移動，本機角色鎖不住時只記警告）。
                foreach (var slot in AliveSlots.ToArray())
                    SafeStatus(slot, StatusId.擊倒, (float)KnockdownEndsAt, null, TeaTransitionData.KnockdownParam);
            }, "轉場的擊倒");
        }

        private SimActor Boss() => Actor(BossKey);

        // 只有一般輸出空檔才引導一仇回中。固定機制的分散、強制移動、格子和牢獄仍用場地座標。
        private void MoveToUptime(double arrive, double hold, bool opening = false, bool returning = false, bool afterSwap = false)
        {
            var boss = Boss();
            var top = SlotOf(TopEnmity(boss));
            var spots = opening ? OpeningSpots : UptimeSpots;
            if (afterSwap && IsTank(top))
            {
                // 誅罰已結算，依真正接到一仇的人回正北，不把王反向拉回場心。
                var north = PunishmentLead(boss.Pos, boss.Entity.HitboxRadius);
                MoveAll(slot => slot == top ? Spot(north, 0.05f) : Spot(spots[slot], 0.5f), arrive, hold, urgent: true);
                return;
            }
            // 消失期間下一次登場固定在中心，不能用已移出場外的實體定位。
            var pull = IsTank(top) ? PerfectPullSpot(returning ? Center : boss.Pos, boss.Entity.HitboxRadius) : Center;
            MoveAll(slot => slot == top && IsTank(slot) ? Spot(pull, 0.15f) : Spot(spots[slot], 0.5f), arrive, hold);
        }

        // 模型固定朝南的演出從讀條開始就停追，到回場才恢復，不在讀條與效果的空檔滑動。
        private void CastFixed(ActionId action)
        {
            var boss = Boss();
            if (boss == null || !boss.IsActive)
                return;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            CastFrom(boss, action, 4.7f);
        }

        // ── 首領血量與依輸出扣血（繁中服分支，2026-12-16 協調者補上）──
        private TeaBossHealth _health;

        /// <summary>
        /// 完美亞歷山大可選中時開始播放血量（從中途開始時在那一刻開始）。〔記錄檔〕那一場沒有打倒它（時間切時剩約 1.3%），
        /// 繁中服分支（2026-12-19，使用者要求依輸出扣血時無人失誤可以過本）：勾選依輸出扣血時血量改用〔FF Logs〕通關紀錄的平均（TeaDamageDataP4.cs），
        /// 約在 P4 380 秒倒下；不勾時照記錄檔播放、時間切全滅（使用者之前的決定，TC-PORT-TODO）。mayDieEarly：打得比平均快時可以更早打倒。
        /// 時間切由時間軸的時間牢獄節點處理（全滅），DPS 檢查的時間放在它之後，不會重複判定。
        /// </summary>
        private void StartHealth(SimActor boss)
        {
            if (_health != null)
                return;
            var data = DamageModeActive ? TeaDamageData.PerfectAlexander : TeaDamageData.PerfectAlexanderLog;
            _health = TrackHealth("完美亞歷山大", boss, data, Defeated, mayDieEarly: true);
        }

        /// <summary>在時間切前打倒完美亞歷山大：記錄檔沒有之後的資料，本輪在這裡結束〔自訂〕。</summary>
        private void Defeated()
        {
            _health?.Stop(report: true);
            // 繁中服分支（2026-12-19）：首領傷害在打倒首領時結束。P4 是最後一個階段，FinishPhase（單獨練習的 Complete、全程的 Complete）
            // 都不會停止模擬，不關的話假隊友的計畫會繼續放、繼續補血。單獨練習與全程都關（StopIncoming，不是只在單獨練習時關的 StopIncomingOnEnd）。
            // 繁中服分支（2026-12-20，審查修正）：執行緒。這裡由 TeaBossHealth 歸零時呼叫，兩條路都在副本的排程器上，和時間軸同一條執行緒：
            // 自動扣血是 Poll（Scheduler.ScheduleAfter）；練習者的直接命中由 SimEntityManager 排進副本那一邊的排程器才呼叫 PlayerDamageApplied
            // （SimEntityManager.Actions.cs「排進副本那一邊的排程器」；SimSession 讓副本的 SimEntityManager 和預設共用同一個排程器）。所以 StopIncoming 不會和計畫、補血、首領傷害同時執行；
            // 本來就在這裡的 PlayDeath、FinishPhase 也靠同一件事。
            StopIncoming();
            var boss = Boss();
            if (boss != null && boss.IsActive)
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.StopCasting();
                boss.SetTargetable(false);
                Scene.PlayDeath(boss);
            }
            DamageMessage("【完美亞歷山大】在時間切之前打倒了！打倒之後的演出沒有資料，本輪在這裡結束。", echo: true);
            // 繁中服分支（2026-12-19，使用者回報打倒首領後已經被關的人一直凍著）：要在 FinishPhase 之前
            // （全程串接時 FinishPhase 會接著 EmbedStop → OnStop，籠子的參照會被清掉）。
            ReleasePrison();
            FinishPhase();
        }

        private SimActor Clone(int index) => Actor(CloneKeys[index]);
        private SimActor Member(int slot) => Scene.Party[slot];

        private int SlotOfBeta(int role) => Array.IndexOf(_beta, role);

        private static bool ActionExists(uint action)
        {
            try
            {
                return GameDataService.Instance?.GetSheet<Lumina.Excel.Sheets.Action>().TryGetRow(action, out _) == true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>技能的自身演出（首領或分身原地放）。</summary>
        private static void SelfEffect(SimActor actor, uint action, float? heading = null)
        {
            if (actor != null && actor.IsActive && action != 0)
                actor.ExecuteActionEffect(action, actor, heading);
        }

        private static void SelfEffect(SimActor actor, ActionId action, float? heading = null) => SelfEffect(actor, (uint)action, heading);

        private void Setup(SimTimeline timeline, double at, Action action, string name) => timeline.At(at, action, SetupPrefix + name);

        private void Echo(string message)
        {
            _host.LogSim(message);
            GameChat.SendEcho(message);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // 繁中服分支（2026-12-19）：首領傷害的 P4 段落在第 0 秒的「設定：」節點開始（從後面的段落開始時在開始的那一刻執行，起點之前的計畫不放）；
            // 全程串接時接續 P3（換段落，護盾與假補師延續）。不能放在 BeforeMainTimeline（全程會在 P3 中途就執行它）。沒勾選時不加節點，行為不變。
            if (IncomingActive)
                Setup(timeline, 0, () => StartIncoming(TeaIncomingSegment.P4, TeaIncomingChoice.Cut(TeaIncomingSegment.P4, StartSectionTime)), "首領傷害：P4 開始");
            AddTransition(timeline);
            AddAutoAttacks(timeline);
            AddVerdict(timeline);
            AddGuidance(timeline);
            AddAlpha(timeline);
            AddPunishment(timeline, 0, BetaStartMoveAt);
            AddBeta(timeline);
            AddPunishment(timeline, 1, GrandJudgmentAt[0]);
            AddGrandJudgment(timeline, 0, PunishmentAt[2]);
            AddPunishment(timeline, 2, GrandJudgmentAt[1]);
            AddGrandJudgment(timeline, 1, PrisonMoveAt);
            AddPrison(timeline);
            return timeline;
        }

        // ── 轉場與開場 ──

        private void AddTransition(SimTimeline timeline)
        {
            Setup(timeline, 0, () => Bgm(Scene.P4.BGM), "P4 音樂");
            // 繁中服分支（2026-12-19，使用者回報全程的 P4 場地暗暗的）：全程串接時天氣一直是 P3 的（71），沒有換成 P4 的（108）；
            // 單獨練習時進場就是 P4 的天氣。全程由 P3 在白光中換好（2026-12-31），這裡保留給單獨練習與從後面的段落開始；地板、齒輪等場地效果照記錄檔另外播。
            Setup(timeline, 0, () => Weather(Scene.P4.Weather), "P4 天氣");
            // 〔記錄檔〕場地效果（槽位 3、4，播放 2、保存 1）。
            // 繁中服分支（2026-12-31）：從後面的段落開始時，進場的場地（Scene.P4）已經是播完的樣子，不再補播；
            // 補播的話，開頭會看到北側閃光和齒輪重新出現一次（遊戲內錄影）。
            if (StartSectionTime <= ArenaEffect3At)
                Setup(timeline, ArenaEffect3At, () => Scene.PlayMapEffect(3, 2, 1), "場地效果（槽位 3）");
            timeline.At(LineAlexanderPrimeAt, () => Say(TeaSchedule.LineAlexanderPrimeP4, Scene.AlexanderPrimeName), "臺詞：至尊亞歷山大");
            timeline.At(LineBruteJusticeAt, () => Say(TeaSchedule.LineBruteJusticeMerge, Scene.BruteJusticeName), "臺詞：殘暴正義號");
            timeline.At(LineCruiseChaserAt, () => Say(TeaSchedule.LineCruiseChaserMerge, Scene.CruiseChaserName), "臺詞：巡航驅逐者");
            if (StartSectionTime <= ArenaEffect4At)
                Setup(timeline, ArenaEffect4At, () => Scene.PlayMapEffect(4, 2, 1), "場地效果（槽位 4）");
            timeline.At(LineMergedAt, () => Say(TeaSchedule.LinePerfectAlexanderMerged, Scene.PerfectAlexanderName), "臺詞：完美亞歷山大");
            // 繁中服分支（2026-12-31，使用者要求轉場和遊戲內建的一樣）：合體改播遊戲原生的演出，見 TeaP4.Transition.cs。
            AddNativeScene(timeline);
            // 〔記錄檔〕演出結束時她在場中、面朝南（0），可以選中之後才轉向一仇（原本寫成一出現就面朝北）。
            Setup(timeline, BossAppearsAt, SettleBoss, "完美亞歷山大出現");
            timeline.At(KnockdownEndsAt, () =>
            {
                if (Embedded)
                    return;
                for (var slot = 0; slot < Scene.Party.Count; slot++)
                    ClearStatus(slot, StatusId.擊倒);
            }, "擊倒解除");
            Setup(timeline, TargetableAt, () =>
            {
                var boss = Boss();
                if (boss == null || !boss.IsActive)
                    return;
                // 繁中服分支（2026-12-19，問題 17）：改用 SetBossTargetable，可以選中時明確列入敵人列表（和其他首領一致）。
                SetBossTargetable(boss, true);
                // 跳過已發生的挑釁時還原該輪的一仇；連續播放時不代替真人換坦。
                if (ExpectedTankAt(StartSectionTime) == 1)
                    EngageOffTank(boss, EnmityFollowMode.MoveAndFace);
                else
                    Engage(boss, EnmityFollowMode.MoveAndFace);
                StartHealth(boss);
            }, "完美亞歷山大可選中");
            timeline.At(TargetableAt + 0.1, () => MoveToUptime(TargetableAt + 4.5, VerdictStatusAt + 0.1, opening: true),
                "開場站位");
        }

        private void AddAutoAttacks(SimTimeline timeline)
        {
            foreach (var at in AutoAttackAt)
                timeline.At(at, () =>
                {
                    var boss = Boss();
                    if (boss != null && boss.IsActive && boss.Entity.IsTargetable)
                    {
                        var target = AutoAttack(boss, ActionId.未命名_4A8B);
                        CheckSwapAfterBuster(boss);
                        // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事。先判誅罰後有沒有換坦（沒換的已陣亡、不再扣），再扣一仇的血。
                        IncomingAutoAttack(boss, ActionId.未命名_4A8B, target);
                    }
                }, "完美亞歷山大普攻");
        }

        /// <summary>
        /// 誅罰後沒有換坦：首領的普攻打到身上還有誅罰的物理受傷加重的坦克就陣亡〔攻略：灰機「誅罰後換 T」〕（規則 2：普攻是物理〔推論〕）。
        /// 只看誅罰給的那一次（30 秒），不看正義之躍、連帶神判給的短物理受傷加重（記錄檔裡普攻打到那些坦克沒有陣亡）。
        /// 繁中服分支（2026-12-19，稽核後使用者決定「當然要」）。普攻的傷害：勾選首領傷害時，這裡判定完再由 AddAutoAttacks 扣一仇的血
        /// （繁中服分支，2026-12-19）；沒勾選時只有演出。
        /// </summary>
        private void CheckSwapAfterBuster(SimActor boss)
        {
            var slot = _busterVulnerable;
            if (slot < 0 || Now >= _busterVulnerableUntil || !IsAlive(slot))
                return;
            if (!ReferenceEquals(TopEnmity(boss), Member(slot)) || Member(slot).JudgementInvulnerable)
                return;
            if (!Member(slot).Entity.HasStatus(StatusId.物理受傷加重))
                return;
            var partner = Enumerable.Range(0, PartySize).Where(other => other != slot && IsTank(other)).ToArray();
            Report(MechanicError.Rule("誅罰", new[] { slot }, "誅罰後沒有換坦：身上還有物理受傷加重時被首領的普攻打到。")
                .WithAttribution(partner.Where(IsAlive).DefaultIfEmpty(slot).ToArray()));
            if (!DeathOnFailure)
                throw new SimMechanicFailedException("誅罰", "誅罰後沒有換坦。", alreadyReported: true);
            Kill(new[] { slot });
        }

        // ── 終審判決 ──

        private void AddVerdict(SimTimeline timeline)
        {
            timeline.At(VerdictCastAt, () => CastFrom(Boss(), ActionId.終審判決, 3.7f), "終審判決讀條");
            timeline.At(VerdictEffectAt, () => SelfEffect(Boss(), ActionId.終審判決), "終審判決結算演出");
            timeline.At(VerdictStatusAt, VerdictStatuses, "終審判決的狀態");
            timeline.At(VerdictCommand1CastAt, () => CastFrom(Boss(), VerdictCommandAction(true), (float)CommandCastSeconds), "終審判決第一道命令讀條");
            timeline.At(VerdictCommand1CastAt + CommandEffectDelay, () => SelfEffect(Boss(), VerdictCommandAction(true)), "第一道命令結算演出");
            AddCommandCheck(timeline, VerdictCommand1At, () => !_verdictStillFirst, "終審判決第一道命令", slot => _home[slot], VerdictMarchAt);
            timeline.At(VerdictMarchAt, VerdictMarch, "終審判決的強制移動");
            timeline.At(VerdictCommand2CastAt, () => CastFrom(Boss(), VerdictCommandAction(false), (float)CommandCastSeconds), "終審判決第二道命令讀條");
            timeline.At(VerdictCommand2CastAt + CommandEffectDelay, () => SelfEffect(Boss(), VerdictCommandAction(false)), "第二道命令結算演出");
            AddCommandCheck(timeline, VerdictCommand2At, () => _verdictStillFirst, "終審判決第二道命令", slot => _home[slot], Guidance1CastAt + 0.1);
        }

        /// <summary>〔記錄檔〕那一場先靜止（487F）後行動（487E）；順序隨機〔推論〕。</summary>
        private ActionId VerdictCommandAction(bool first) => first == _verdictStillFirst ? ActionId.靜止命令_487F : ActionId.行動命令_487E;

        private void VerdictStatuses()
        {
            var names = new List<string>();
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var role = _verdict[slot];
                Status(slot, VerdictStatus(role), 10, null);
                names.Add($"{Roles[slot]} {VerdictRoleName(role)}");
                _home[slot] = VerdictSpot(role);
                var jitter = role == VerdictRole.PurpleBait ? 0.2f : role == VerdictRole.OrangeBait ? 0.4f : 0.6f;
                // 繁中服分支（2026-12-19）議題 12：到位時間從第一道命令前 1.2 秒提早到 2.5 秒（VerdictSettleLead），
                // 第一道是靜止命令時，走位要在停手時段（判定前 1.5 秒起）開始前走完，判定時才不會還在移動。
                Move(slot, Spot(_home[slot], jitter), VerdictCommand1At - VerdictSettleLead, VerdictMarchAt);
            }
            _host.LogSim("終審判決：" + string.Join("、", names) + $"；{(_verdictStillFirst ? "先靜止後行動" : "先行動後靜止")}。");
        }

        private static StatusId VerdictStatus(VerdictRole role)
        {
            switch (role)
            {
                case VerdictRole.OrangeBait:
                    return StatusId.判決確定接觸保護命令;
                case VerdictRole.PurpleBait:
                    return StatusId.判決確定逃亡監察命令;
                case VerdictRole.Orange:
                    return StatusId.判決確定接觸禁止命令;
                default:
                    return StatusId.判決確定逃亡禁止命令;
            }
        }

        private static string VerdictRoleName(VerdictRole role)
        {
            switch (role)
            {
                case VerdictRole.OrangeBait:
                    return "橘色誘導";
                case VerdictRole.PurpleBait:
                    return "紫色誘導";
                case VerdictRole.Orange:
                    return "橘色";
                default:
                    return "紫色";
            }
        }

        private void VerdictMarch()
        {
            var orangeBait = Array.IndexOf(_verdict, VerdictRole.OrangeBait);
            var purpleBait = Array.IndexOf(_verdict, VerdictRole.PurpleBait);
            var oranges = Enumerable.Range(0, PartySize).Where(slot => _verdict[slot] == VerdictRole.Orange).ToArray();
            var purples = Enumerable.Range(0, PartySize).Where(slot => _verdict[slot] == VerdictRole.Purple).ToArray();
            var ends = ForcedMarch("終審判決", orangeBait, purpleBait, oranges, purples);
            // 兩位誘導留在實際定身點，解鎖後維持站位到第二道命令。
            foreach (var bait in new[] { orangeBait, purpleBait })
            {
                if (!IsAlive(bait))
                    continue;
                _home[bait] = Member(bait).Pos;
                Move(bait, Spot(_home[bait], 0.05f), VerdictMarchAt + MarchSeconds + 0.1, Guidance1CastAt + 0.1);
            }
            foreach (var pair in ends)
            {
                _home[pair.Key] = pair.Value;
                Move(pair.Key, Spot(pair.Value, 0.05f), VerdictMarchAt + MarchSeconds + 0.1, Guidance1CastAt + 0.1);
            }
        }

        /// <summary>
        /// 強制移動（終審判決與未來觀測β共用）：附加 5 秒的強制移動狀態，橘色朝橘色誘導、紫色背向紫色誘導各走 20 米（直線近似〔推論〕），
        /// 期間兩位誘導定身，橘色碰到橘色誘導或紫色離紫色誘導過遠就陣亡。誘導已陣亡時同色的人陣亡〔推論〕。回傳模擬隊員走完的位置（用來排之後的站位）。
        /// </summary>
        private Dictionary<int, Vector2> ForcedMarch(string name, int orangeBait, int purpleBait, int[] oranges, int[] purples)
        {
            var orangeSource = orangeBait >= 0 && IsAlive(orangeBait) ? Member(orangeBait) : null;
            var purpleSource = purpleBait >= 0 && IsAlive(purpleBait) ? Member(purpleBait) : null;
            // 只鎖實際生效的 BF0 / BF2；先前的 869 / 86B 是走位預告。
            // 交給狀態管理器在到期、移除或結束模擬時復原本機與隊員的移動。
            if (orangeSource != null)
                Scene.EntityManager.SetMovementLockStatus(orangeSource, (ushort)StatusId.接觸保護命令, MarchSeconds, 0, orangeSource);
            if (purpleSource != null)
                Scene.EntityManager.SetMovementLockStatus(purpleSource, (ushort)StatusId.逃亡監察命令, MarchSeconds, 0, purpleSource);
            foreach (var slot in oranges)
                Status(slot, ContactProhibition, MarchSeconds, orangeSource);
            foreach (var slot in purples)
                Status(slot, EscapeProhibition, MarchSeconds, purpleSource);

            var deaths = new List<int>();
            if (orangeSource == null)
                deaths.AddRange(oranges.Where(IsAlive));
            if (purpleSource == null)
                deaths.AddRange(purples.Where(IsAlive));
            foreach (var slot in deaths)
                Report(MechanicError.Rule(name, new[] { slot }, "同色的誘導已陣亡，強制移動失去對象。").WithAttribution(new[] { slot }));

            var ends = new Dictionary<int, Vector2>();
            var paths = new List<(int Slot, int Bait, float Distance, bool Toward)>();
            void March(int slot, SimActor source, bool toward)
            {
                if (!IsAlive(slot) || source == null || deaths.Contains(slot))
                    return;
                var actor = Member(slot);
                var position = actor.Pos;
                var origin = source.Pos;
                paths.Add((slot, toward ? orangeBait : purpleBait, Vector2.Distance(position, origin), toward));
                var heading = MarchHeading(position, origin, toward);
                ends[slot] = MarchEnd(position, origin, toward);
                actor.ApplyKnockback(heading, null, MarchDistance, MarchSeconds);
            }
            foreach (var slot in oranges)
                March(slot, orangeSource, true);
            foreach (var slot in purples)
                March(slot, purpleSource, false);

            if (deaths.Count != 0)
            {
                if (!DeathOnFailure)
                    throw new SimMechanicFailedException(name, "誘導已陣亡。", alreadyReported: true);
                Kill(deaths);
            }

            var start = Now;
            if (paths.Count != 0)
                Poll(0.1, () =>
                {
                    var elapsed = Now - start;
                    deaths.Clear();
                    foreach (var path in paths)
                    {
                        if (!IsAlive(path.Slot) || !MarchFailed(path.Distance, path.Toward, elapsed))
                            continue;
                        var reason = path.Toward
                            ? $"接觸禁止命令：碰到了橘色誘導 {Roles[path.Bait]}。"
                            : FormattableString.Invariant($"逃亡禁止命令：離紫色誘導 {Roles[path.Bait]} 太遠（{path.Distance + MarchDistanceSoFar(elapsed):0.0} 米，超過 {EscapeMaxDistance:0} 米）。");
                        Report(MechanicError.Rule(name, new[] { path.Slot }, reason).WithAttribution(new[] { path.Slot }));
                        deaths.Add(path.Slot);
                    }
                    if (deaths.Count != 0)
                    {
                        if (!DeathOnFailure)
                            throw new SimMechanicFailedException(name, "強制移動時與誘導距離不符。", alreadyReported: true);
                        Kill(deaths);
                    }
                    return elapsed < MarchSeconds;
                }, name + "：強制移動距離檢查");
            return ends;
        }

        // ── 行動命令與靜止命令 ──

        /// <summary>
        /// 命令的演出與判定。繁中服分支（2026-12-19）改寫（議題 12：使用者回報行動命令時隊員都不動、靜止命令時隊員還在攻擊；使用者決定判定「照攻略」）：
        /// · 模擬隊員（含示範替身）不管選項：行動命令判定前 0.3 秒開始原地往中心踏步來回（判定那一刻一定在走）；
        ///   靜止命令判定前 4 秒呼叫 SimActor.HoldStill，判定前 1.5 秒到判定後 0.5 秒不出手、不轉身、不閒晃（原本只有選照攻略時才踏步，也沒有停手）。
        /// · 判定照選項（見 TeaP4Data.CommandJudging）：照攻略時取樣判定窗內的位置、高度、面向與讀條，練習者本人另外查出手紀錄
        ///   （見 <see cref="ObserveCommandSlot"/>）；寬鬆與舊重播檔照舊版（判定前 0.25 秒記下水平位置，判定時比較）。
        /// home 是模擬隊員的站位（隊員現在的位置離它太遠時才當踏步的起點與終點，見 TeaP4Data.MotionStepOrigin），holdUntil 是踏步後站到幾秒。
        /// 這些節點都在各「從哪裡開始」段落的開頭之後，不用「設定：」節點；取樣與停手的時段到期自動結束，停止模擬或跳轉時不必另外收拾。
        /// </summary>
        private void AddCommandCheck(SimTimeline timeline, double at, Func<bool> motion, string name, Func<int, Vector2> home, double holdUntil)
        {
            CommandWatch watch = null;
            timeline.At(at - CommandHoldLead, () =>
            {
                if (!motion())
                    HoldStillForCommand(at);
            }, name + "：隊員停手");
            timeline.At(at - CommandSampleLead, () => watch = StartCommandWatch(at, name), name + "：開始取樣");
            // 舊版判定（寬鬆、舊重播檔）用的取樣點，照舊在判定前 0.25 秒。
            timeline.At(at - LegacyMotionWindow, SampleMotion, name + "：記下位置");
            timeline.At(at - MotionStepLead, () =>
            {
                if (motion())
                    StepForMotion(at, home, holdUntil);
            }, name + "：隊員踏步");
            timeline.At(at, () => JudgeCommand(name, motion(), watch), name + "判定");
        }

        /// <summary>
        /// 靜止命令：全隊在 [at−1.5, at+0.5] 停手（SimActor.HoldStill；時間換成會話的絕對秒數）。
        /// 本機角色呼叫了也不做事，所以不必先排除練習者本人；示範替身與重播的替身是模擬隊員，一樣停手。
        /// 機制走位不會被停下來，所以各命令前的走位都要在 at−1.5 之前走完（終審判決見 VerdictSettleLead）。
        /// </summary>
        private void HoldStillForCommand(double at)
        {
            var from = Origin + at - StillnessHoldBefore;
            var until = Origin + at + StillnessHoldAfter;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (IsAlive(slot))
                    Member(slot).HoldStill(from, until);
        }

        /// <summary>
        /// 行動命令：模擬隊員原地往中心踏 1 米、走回來、再踏出去、再走回來（約 4 米、0.7 秒），判定前 0.3 秒出發，判定那一刻一定在走。
        /// 繁中服分支（2026-12-19）議題 12 審查後修正：起點與終點改成隊員現在的位置（TeaP4Data.MotionStepOrigin），保留站位的隨機偏移；
        /// 原本用 home（沒有偏移、零容差），同一職責的隊員踏一次就疊在同一點。
        /// 練習者本人（示範模式以外）與已陣亡的人不受指揮（MoveVia 的規則）。
        /// </summary>
        private void StepForMotion(double at, Func<int, Vector2> home, double holdUntil)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var origin = IsAlive(slot) ? MotionStepOrigin(Member(slot).Pos, home(slot)) : home(slot);
                var step = MotionStepTarget(origin);
                MoveVia(slot, origin, new[] { step, origin, step }, at + MotionStepArrive, Math.Max(at + MotionStepArrive + 0.1, holdUntil));
            }
        }

        private void SampleMotion()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                _motionSample[slot] = IsAlive(slot) ? Member(slot).JudgementPosition : (Vector2?)null;
        }

        /// <summary>一道命令判定窗內的取樣（繁中服分支（2026-12-19）新增，議題 12）。時間是本預設的相對秒數。</summary>
        private sealed class CommandWatch
        {
            internal CommandWatch(double at, int count)
            {
                At = at;
                Samples = new List<(double T, CommandSample Sample, bool Casting)>[count];
                for (var i = 0; i < count; i++)
                    Samples[i] = new List<(double T, CommandSample Sample, bool Casting)>();
            }

            /// <summary>判定的時間。</summary>
            internal double At { get; }

            /// <summary>已經判定過，不再取樣。</summary>
            internal bool Closed { get; set; }

            /// <summary>
            /// 每個位子的取樣：T 是取樣的時間；位置與面向是 SimActor 的判定位置與判定面向（練習者本人已經往前取判定延遲那麼久，重播時替身照紀錄延後走）；
            /// Casting 是取樣當下有沒有在讀條（Entity.CastingActionId；沒有延遲補償）。
            /// </summary>
            internal List<(double T, CommandSample Sample, bool Casting)>[] Samples { get; }
        }

        private CommandWatch StartCommandWatch(double at, string name)
        {
            var watch = new CommandWatch(at, Scene.Party.Count);
            Poll(CommandSampleInterval, () =>
            {
                if (watch.Closed)
                    return false;
                SampleCommand(watch);
                return Now < at;
            }, name + "：取樣");
            return watch;
        }

        private void SampleCommand(CommandWatch watch)
        {
            var now = Now;
            for (var slot = 0; slot < Scene.Party.Count && slot < watch.Samples.Length; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var actor = Member(slot);
                if (!actor.IsActive)
                    continue;
                // 重播時練習者那一格是替身，它的讀條不是練習者當時的讀條：練習者的讀條改查重播檔的出手紀錄（LA 行，見 ObserveCommandSlot）。
                var readCasting = IsSimulated(slot) || !IsReplay;
                var casting = readCasting && actor.Entity.CastingActionId != 0;
                watch.Samples[slot].Add((now, new CommandSample(actor.JudgementPosition3D, actor.JudgementHeading), casting));
            }
        }

        /// <summary>
        /// 照攻略判定一個位子在判定窗內有沒有動（繁中服分支（2026-12-19）新增，議題 12）。
        /// 判定窗：行動命令判定前 0.5 秒、靜止命令判定前 0.25 秒到判定時（TeaP4Data.MotionCommandWindow、StillnessCommandWindow）。
        /// 判定時用實際的判定時間 judgedAt（審查後修正：排程的節點只會晚到，判定節點補的最後一筆和 Poll 跨過判定時間的那一筆
        /// 都晚於 watch.At 幾毫秒，上限只用 watch.At 會把它們丟掉，判定窗實際提早約 0.05 秒結束）。
        /// · 位置、高度、面向：用判定窗內每 0.05 秒的取樣（SimActor.JudgementPosition3D、JudgementHeading；
        ///   練習者本人本來就往前取判定延遲那麼久，和其他機制的判定位置一樣）。
        /// · 讀條：取樣當下的 Entity.CastingActionId。練習者本人的讀條沒有延遲補償，所以判定窗往前移判定延遲（EntityManager.SelfJudgementAdvance）。
        /// · 練習者本人（!IsSimulated(Self)，一般練習與一般紀錄的重播）：另外用 Scene.LocalPlayerActionsBetween 查同樣往前移的判定窗內的
        ///   讀條、技能、普攻（重播時是重播檔的 LA 行；SimScene.LocalPlayerActedBetween 的說明）。
        /// · 模擬隊員與示範替身只看位置、高度、面向、讀條：它們的瞬發技能查不到，改由 HoldStill 保證靜止命令前後不出手。
        /// </summary>
        private CommandObservation ObserveCommandSlot(int slot, bool motion, CommandWatch watch, double judgedAt, List<string> notes)
        {
            var window = motion ? MotionCommandWindow : StillnessCommandWindow;
            var practicer = IsCommandPracticer(slot);
            var lag = CommandLag(slot);
            const double slack = 1e-3;
            var end = Math.Max(watch.At, judgedAt);
            var from = watch.At - window - slack;
            var to = end + slack;
            var samples = watch.Samples[slot];
            var positions = samples.Where(sample => sample.T >= from && sample.T <= to).Select(sample => sample.Sample).ToArray();
            var extra = samples.Any(sample => sample.Casting && sample.T >= from - lag && sample.T <= to - lag)
                ? CommandActivity.Casting : CommandActivity.None;
            if (practicer)
            {
                var records = Scene.LocalPlayerActionsBetween(Origin + watch.At - window - lag, Origin + end - lag);
                foreach (var record in records)
                {
                    if (record.Kind == LocalPlayerActionKind.Cast)
                        extra |= CommandActivity.Casting;
                    else if (record.Kind == LocalPlayerActionKind.AutoAttack)
                        extra |= CommandActivity.AutoAttacked;
                    else
                        extra |= CommandActivity.UsedAction;
                }
                if (records.Length != 0)
                    notes.Add($"{Roles[slot]} 的出手紀錄：" + string.Join("、", records.Select(record => record.ToString())));
            }
            return ObserveCommand(positions, extra);
        }

        /// <summary>是不是練習者本人（示範模式以外；一般紀錄的重播也算，見 SimScene.LocalPlayerActedBetween）。</summary>
        private bool IsCommandPracticer(int slot) => slot == Self && !IsSimulated(slot);

        /// <summary>
        /// 判定延遲：練習者本人是 EntityManager.SelfJudgementAdvance（重播時是紀錄的延遲），其他人 0。
        /// 判定窗往前移這麼久，陣亡訊息也照這個值說明（TeaP4Data.CommandLagNote）。
        /// </summary>
        private double CommandLag(int slot) => IsCommandPracticer(slot) ? Scene.EntityManager.SelfJudgementAdvance : 0;

        private static string DescribeObservation(CommandObservation observation)
        {
            var text = FormattableString.Invariant(
                $"位移 {observation.Distance:0.00} 米、高度 {observation.Rise:0.00} 米、轉向 {observation.Turn * 180 / Math.PI:0} 度");
            if ((observation.Activity & CommandActivity.Casting) != 0)
                text += "、讀條";
            if ((observation.Activity & CommandActivity.UsedAction) != 0)
                text += "、技能";
            if ((observation.Activity & CommandActivity.AutoAttacked) != 0)
                text += "、普攻";
            return text;
        }

        private void JudgeCommand(string name, bool motion, CommandWatch watch)
        {
            var judging = Judging;
            if (watch != null && !watch.Closed)
            {
                // 判定那一刻再取一次。繁中服分支（2026-12-19）議題 12 審查後更正：節點只會晚到（排程以毫秒進位等待，通常晚 1～16 毫秒），
                // 這一筆的時間常常晚於 watch.At；判定窗的上限改用下面的 judgedAt（實際的判定時間），這一筆才會算進判定。
                if (judging == CommandJudging.Guide)
                    SampleCommand(watch);
                watch.Closed = true;
            }
            // 在補取樣之後才讀時間，補的那一筆一定不晚於它。
            var judgedAt = Now;
            if (judging == CommandJudging.Guide && watch == null)
            {
                // 照理不會發生（開始取樣的節點在判定前 1.55 秒，各段落都從更早開始）；沒有取樣就不判定，免得全員被當成沒動。
                _host.LogWarning($"{name}：沒有取樣，這一次不判定。");
                return;
            }

            var deaths = new List<int>();
            var pass = motion ? ActionId.行動命令_4A5F : ActionId.靜止命令_4A60;
            var summary = new List<string>();
            var notes = new List<string>();
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var actor = Member(slot);
                bool failed;
                string reason;
                if (judging == CommandJudging.Guide)
                {
                    var observation = ObserveCommandSlot(slot, motion, watch, judgedAt, notes);
                    failed = CommandFailed(motion, observation.Activity);
                    // 繁中服分支（2026-12-19）議題 12 審查後：練習者本人的陣亡訊息說明判定延遲讓判定窗往前移多少。
                    reason = failed ? CommandFailureText(motion, observation, CommandLag(slot)) : null;
                    summary.Add($"{Roles[slot]} {DescribeObservation(observation)}{(failed ? "（失敗）" : string.Empty)}");
                }
                else
                {
                    // 舊版判定（寬鬆與舊重播檔），內容沒有改：判定前 0.25 秒和判定時的水平位置。
                    float? distance = _motionSample[slot].HasValue
                        ? Vector2.Distance(_motionSample[slot].Value, actor.JudgementPosition) : (float?)null;
                    failed = LegacyCommandFailed(motion, judging == CommandJudging.LegacyGuide, distance);
                    reason = failed ? LegacyCommandFailureText(motion, distance, CommandLag(slot)) : null;
                }
                if (!failed)
                {
                    Scene.TargetEffect(pass, slot, new[] { actor });
                    continue;
                }
                var fail = motion ? (ActionExists(MotionFailId) ? MotionFailId : (uint)pass) : (uint)ActionId.靜止命令_4881;
                Helper(slot, actor.Pos).ExecuteActionEffect(fail, actor, null, new[] { actor });
                Report(MechanicError.Rule(name, new[] { slot }, reason).WithAttribution(new[] { slot }));
                deaths.Add(slot);
            }
            if (summary.Count != 0)
                _host.LogSim($"{name}（{(motion ? "行動命令" : "靜止命令")}，照攻略）：" + string.Join("；", summary) +
                    (notes.Count == 0 ? string.Empty : "。" + string.Join("；", notes)));
            if (deaths.Count == 0)
                return;
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(name, "沒有遵守命令。", alreadyReported: true);
            Kill(deaths);
        }

        /// <summary>默語提示用的命令名稱（繁中服分支（2026-12-19），議題 12：改成照攻略的說法）。</summary>
        private static string CommandName(bool motion) => motion ? "行動命令（要動：移動、跳或轉身）" : "靜止命令（完全不動，也不能用技能或普攻）";

        // ── 制導 ──

        private void AddGuidance(SimTimeline timeline)
        {
            AddGuidanceRound(timeline, Guidance1CastAt, Guidance1At, () => _guidanceSpreadFirst, "制導（第一次）", Guidance2CastAt + 0.1);
            AddGuidanceRound(timeline, Guidance2CastAt, Guidance2At, () => !_guidanceSpreadFirst, "制導（第二次）", Guidance2At + 0.2);
            timeline.At(Guidance2At + 0.2, () => MoveToUptime(Guidance2At + 4, AlphaClonesFadeAt), "制導結束，回到輸出位置");
        }

        private void AddGuidanceRound(SimTimeline timeline, double castAt, double resolveAt, Func<bool> spread, string name, double holdUntil)
        {
            timeline.At(castAt, () =>
            {
                var isSpread = spread();
                CastFrom(Boss(), isSpread ? ActionId.制導_488A : ActionId.制導_488B, (float)GuidanceCastSeconds);
                if (isSpread)
                {
                    foreach (var slot in AliveSlots)
                        Icon(slot, 0x8B);
                    MoveAll(slot => Spot(GuidanceSpreadSpots[slot], 0.4f), resolveAt - 0.5, holdUntil);
                    _host.LogSim($"{name}：個體斷罪（全員分散）。");
                    return;
                }
                var first = RetargetIfDead(_stackFirst, slot => slot != _stackSecond);
                var second = RetargetIfDead(_stackSecond, slot => slot != first);
                var targets = new[] { first, second }.Where(slot => slot >= 0).Distinct().ToArray();
                foreach (var slot in targets)
                    Icon(slot, 0x3E);
                var north = targets.Length == 2 ? GuidanceStackNorth(targets[0], targets[1]) : Enumerable.Range(0, PartySize).Select(slot => slot < 4).ToArray();
                _stackNorth = north;
                MoveAll(slot => Spot(north[slot] ? GuidanceNorthStack : GuidanceSouthStack, 0.8f), resolveAt - 0.5, holdUntil);
                _stackFirst = targets.Length > 0 ? targets[0] : _stackFirst;
                _stackSecond = targets.Length > 1 ? targets[1] : _stackSecond;
                _host.LogSim($"{name}：群體斷罪（兩組分攤），點名 {string.Join("、", targets.Select(slot => Roles[slot]))}。");
            }, name + "讀條與點名");
            timeline.At(castAt + GuidanceEffectDelay, () => SelfEffect(Boss(), spread() ? ActionId.制導_488A : ActionId.制導_488B), name + "結算演出");
            timeline.At(resolveAt, () =>
            {
                if (spread())
                {
                    RunZones("個體斷罪", HitKind.Magic, Boss(), GuidanceStatus,
                        AliveSlots.Select(slot => SpreadZone("個體斷罪", ActionId.個體斷罪, slot, GuidanceRadius)).ToArray());
                    return;
                }
                var targets = new[] { _stackFirst, _stackSecond }.Distinct().Where(IsAlive).ToArray();
                // 審查修正（2026-12-16）：沿用讀條時的分組（隊員照它站）；從中途開始沒有讀條時才重新算。
                var north = _stackNorth
                    ?? (targets.Length == 2 ? GuidanceStackNorth(targets[0], targets[1]) : Enumerable.Range(0, PartySize).Select(slot => slot < 4).ToArray());
                RunZones("群體斷罪", HitKind.Magic, Boss(), GuidanceStatus, targets.Select(target =>
                {
                    var group = Enumerable.Range(0, PartySize).Where(slot => north[slot] == north[target] && IsAlive(slot)).ToArray();
                    // 〔推論〕一組四人分攤，有人陣亡時以那一組還活著的人數為準。
                    return StackZone("群體斷罪", ActionId.群體斷罪, target, GuidanceRadius, Math.Min(4, group.Length), group);
                }).ToArray());
            }, name + "結算");
        }

        // ── 未來觀測α ──

        private void AddAlpha(SimTimeline timeline)
        {
            timeline.At(Alpha4895At, ReturnToCenter, "未來觀測前回場中（4895）");
            timeline.At(LineFutureAt, () => Say(TeaSchedule.LinePerfectAlexanderFuture, Scene.PerfectAlexanderName, Boss()), "臺詞：未來觀測");
            timeline.At(AlphaCastAt, () => CastFixed(ActionId.未來觀測α), "未來觀測α讀條");
            timeline.At(AlphaEffectAt, () => SelfEffect(Boss(), ActionId.未來觀測α), "未來觀測α結算演出");
            Setup(timeline, AlphaEffectAt, () => FaceSouth(Boss()), "完美亞歷山大面向南");
            Setup(timeline, AlphaVisionAt, () => VisionArena(true), "未來觀測的場地效果");
            Setup(timeline, AlphaTetherAt, () => ModelState(Boss(), 4), "完美亞歷山大的模型狀態（未來觀測）");
            timeline.At(AlphaTetherAt - ShadowSpawnLead, () =>
            {
                var assignment = AlphaShadowAssignment(_alpha);
                SpawnShadows(assignment, beta: false);
            }, "未來的自己（影子）出現");
            timeline.At(AlphaTetherAt, ShowFutures, "連到未來的自己");
            Setup(timeline, AlphaClonesAt, () => ShowClones(AlphaClones), "分身出現（α）");
            timeline.At(AlphaConfirmCastAt, () => CastFrom(Boss(), ActionId.未來確定α, (float)AlphaConfirmSeconds), "未來確定α讀條");

            // 未來的演出（只是看的；判定在現實）。
            timeline.At(AlphaFutureCommand1CastAt, () => CastFrom(CloneAt(AlphaClones, AlphaFirstIssuer), ActionId.未命名_4898, 0.7f), "未來：第一道命令讀條");
            timeline.At(AlphaFutureCommand1EffectAt, () => SelfEffect(CloneAt(AlphaClones, AlphaFirstIssuer), ActionId.未命名_4898), "未來：第一道命令");
            timeline.At(AlphaFutureCommand1At, () =>
            {
                var action = _alphaMotion1 ? (uint)ActionId.未命名_4B0D : FutureStill1Id;
                for (var slot = 0; slot < PartySize; slot++)
                    FutureEffect(action, slot);
            }, "未來：命令命中未來的自己");
            timeline.At(AlphaFutureDefamationAt, () =>
            {
                var slot = Array.IndexOf(_alpha, AlphaRole.Defamation);
                // 〔記錄檔〕污名的演出在影子當時的位置（那一場在 (109.24, 96.17)，正是影子停下的地方）。
                var at = FuturePosition(slot);
                if (at.HasValue)
                    Scene.PointEffect(slot, ActionId.未命名_48A4, at.Value);
            }, "未來：污名");
            timeline.At(AlphaFutureSolidarityAt, () => FutureEffect((uint)ActionId.未命名_48A6, Array.IndexOf(_alpha, AlphaRole.Solidarity)), "未來：連帶");
            timeline.At(AlphaFutureSeverityAt, () =>
            {
                for (var slot = 0; slot < PartySize; slot++)
                    if (_alpha[slot] == AlphaRole.Severity)
                        FutureEffect((uint)ActionId.未命名_48A5, slot);
                CastFrom(CloneAt(AlphaClones, _alphaSafe), ActionId.未命名_49AA, 0.7f);
            }, "未來：重罰、第二道命令讀條");
            timeline.At(AlphaFutureCommand2EffectAt, () => SelfEffect(CloneAt(AlphaClones, _alphaSafe), ActionId.未命名_49AA), "未來：第二道命令");
            timeline.At(AlphaFutureCommand2At, () =>
            {
                var action = _alphaMotion2 ? (uint)ActionId.未命名_4899 : FutureStill2Id;
                for (var slot = 0; slot < PartySize; slot++)
                    if (_alpha[slot] == AlphaRole.Defamation || _alpha[slot] == AlphaRole.None)
                        FutureEffect(action, slot);
            }, "未來：第二道命令命中未來的自己");
            for (var i = 0; i < AlphaFutureCrossAt.Length; i++)
            {
                var index = i;
                timeline.At(AlphaFutureCrossAt[i], () => SelfEffect(CloneAt(AlphaClones, AlphaCrossOrder(_alphaSafe)[index]), ActionId.未命名_489F),
                    $"未來：第 {i + 1} 道十字");
            }
            timeline.At(AlphaFutureCrossAt[2] + 0.2, EchoAlpha, "提示未來觀測α的分工");
            timeline.At(AlphaClonesFadeAt, FadeClones, "分身消失");
            timeline.At(AlphaClonesFadeAt, HideFutures, "未來觀測結束，連線消失");
            Setup(timeline, AlphaClonesFadeAt + 0.7, ConcealClones, "分身隱藏");
            timeline.At(AlphaClonesFadeAt + 0.05, () =>
            {
                for (var slot = 0; slot < PartySize; slot++)
                    _home[slot] = AlphaSpot(_alpha[slot], _alphaSafe, AlphaGroups);
                MoveAll(slot => Spot(_home[slot], AlphaJitter), AlphaBossLeavesAt, AlphaHoldUntil);
            }, "到未來觀測α的位置");
            timeline.At(AlphaConfirmEffectAt, () => SelfEffect(Boss(), ActionId.未來確定α), "未來確定α結算演出");
            Setup(timeline, AlphaClonesBackAt, () => ShowClones(AlphaClones), "分身回到現實");
            Setup(timeline, AlphaVisionEndsAt, () => VisionArena(false), "場地效果恢復");
            Setup(timeline, AlphaModelResetAt, () => ModelState(Boss(), 0), "完美亞歷山大的模型狀態恢復");
            Setup(timeline, AlphaBossLeavesAt, () => Boss()?.SetTargetable(false), "完美亞歷山大不可選中");
            timeline.At(AlphaBossFadeAt, () => Play(Boss(), DisappearTimeline), "完美亞歷山大消失");
            Setup(timeline, AlphaBossFadeAt + 0.8, () => ParkPerfect(Boss()), "完美亞歷山大隱藏");

            // 現實：兩道命令、三種神判、三道十字。
            timeline.At(AlphaCommand1EffectAt, () => SelfEffect(CloneAt(AlphaClones, AlphaFirstIssuer), IssuedCommand(_alphaMotion1)), "第一道命令（分身）");
            AddCommandCheck(timeline, AlphaCommand1At, () => _alphaMotion1, "未來確定α第一道命令", slot => _home[slot], AlphaHoldUntil);
            timeline.At(AlphaDefamationAt, () =>
            {
                var target = Array.IndexOf(_alpha, AlphaRole.Defamation);
                // 〔推論〕污名打到別人：記錄檔沒有樣本，當成一般的失誤（易傷＋傷害降低，已有魔法受傷加重就陣亡）。
                RunZones("污名神判", HitKind.Magic, Boss(), SentenceStatus,
                    new[] { SpreadZone("污名神判", ActionId.污名神判, target, DefamationRadius) });
            }, "污名神判");
            timeline.At(AlphaSolidarityAt, () =>
            {
                var target = Array.IndexOf(_alpha, AlphaRole.Solidarity);
                var group = Enumerable.Range(0, PartySize).Where(slot => (_alpha[slot] == AlphaRole.Solidarity || _alpha[slot] == AlphaRole.None) && IsAlive(slot)).ToArray();
                // 〔推論〕連帶要連帶本人加三位「無」一起分攤；有人陣亡時以還活著的人數為準。
                RunZones("連帶神判", HitKind.Magic, Boss(), SentenceStatus,
                    new[] { StackZone("連帶神判", ActionId.連帶神判, target, SolidarityRadius, Math.Max(1, group.Length), group) });
            }, "連帶神判");
            timeline.At(AlphaSeverityAt, () =>
            {
                var targets = Enumerable.Range(0, PartySize).Where(slot => _alpha[slot] == AlphaRole.Severity && IsAlive(slot)).ToArray();
                foreach (var slot in targets)
                    Scene.TargetEffect(ActionId.重罰神判, slot, new[] { Member(slot) });
                // 〔記錄檔〕重罰是單體，身上已有連帶給的魔法受傷加重的人陣亡（那一場 MT、D2、D4）。
                // 繁中服分支（2026-12-19）：首領傷害（三人各自單體），沒勾選時不做事。
                ApplyHits("重罰神判", HitKind.Magic, Boss(), SentenceStatus, targets, new Dictionary<int, string>(), new Dictionary<int, string>(),
                    SingleIncoming(ActionId.重罰神判, targets));
                SelfEffect(CloneAt(AlphaClones, _alphaSafe), IssuedCommand(_alphaMotion2));
            }, "重罰神判、第二道命令（分身）");
            for (var i = 0; i < AlphaCrossAt.Length; i++)
            {
                var index = i;
                timeline.At(AlphaCrossAt[i], () => AlphaCross(index), $"十字聖禮（第 {i + 1} 道）");
            }
            AddCommandCheck(timeline, AlphaCommand2At, () => _alphaMotion2, "未來確定α第二道命令", slot => _home[slot], AlphaHoldUntil);
            timeline.At(AlphaHoldUntil, () => MoveToUptime(AlphaBossReturnsAt + 1, PunishmentAt[0] + 0.05, returning: true),
                "未來觀測α結束，回到輸出位置");
            timeline.At(AlphaClonesLeaveAt, FadeClones, "分身消失");
            Setup(timeline, AlphaClonesLeaveAt + 0.6, ConcealClones, "分身隱藏");
            Setup(timeline, AlphaBossReturnsAt, BossReturns, "完美亞歷山大回場");
            timeline.At(AlphaBossAppearAt, () => Play(Boss(), AppearTimeline), "完美亞歷山大出現");
        }

        /// <summary>分身下達命令的演出；靜止命令的編號是推論，客戶端沒有時不播放（0）。</summary>
        private static uint IssuedCommand(bool motion) => motion ? (uint)ActionId.行動命令_49AB : ActionExists(StillIssuedId) ? StillIssuedId : 0;

        private void AlphaCross(int index)
        {
            var spot = AlphaCrossOrder(_alphaSafe)[index];
            var clone = CloneAt(AlphaClones, spot);
            var position = ClonePosition(spot);
            var heading = CloneHeading(spot);
            // 〔推論〕十字聖禮打到就陣亡（記錄檔沒有人被打到）。
            Run(Avoid("十字聖禮", ActionArea.Cross(CrossLength, CrossWidth), position, heading, result =>
            {
                if (clone != null && clone.IsActive)
                    clone.ExecuteActionEffect((uint)ActionId.十字聖禮_4889, clone, heading, result.HitActors);
            }));
        }

        private void EchoAlpha()
        {
            if (Self < 0 || Self >= PartySize)
                return;
            Echo($"未來觀測α：你的未來是「{AlphaRoleName(_alpha[Self])}」；安全的分身在{CloneName(_alphaSafe)}；" +
                $"第一道{CommandName(_alphaMotion1)}、第二道{CommandName(_alphaMotion2)}。");
        }

        // ── 未來觀測（α、β共用的演出）──

        private SimActor CloneAt(CloneSpot[] layout, CloneSpot spot)
        {
            var index = CloneIndex(layout, spot);
            return index < 0 ? null : Clone(index);
        }

        private void ShowClones(CloneSpot[] layout)
        {
            for (var i = 0; i < CloneKeys.Length; i++)
            {
                var clone = Clone(i);
                if (clone == null || !clone.IsActive)
                    continue;
                Scene.Reveal(clone, ClonePosition(layout[i]), CloneHeading(layout[i]));
                Play(clone, AppearTimeline);
            }
        }

        private void FadeClones()
        {
            for (var i = 0; i < CloneKeys.Length; i++)
                Play(Clone(i), DisappearTimeline);
        }

        private void ConcealClones()
        {
            for (var i = 0; i < CloneKeys.Length; i++)
                ParkPerfect(Clone(i));
        }

        private static void ParkPerfect(SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return;
            Scene.Conceal(actor);
            ParkActor(actor);
        }

        private void VisionArena(bool on)
        {
            // 〔記錄檔〕未來觀測開始：槽位 1、4、5 播放 0x80、保存 0x40；結束：槽位 1 播放 2、保存 1，槽位 4、5 播放 0x20、保存 1。
            if (on)
            {
                foreach (var slot in new uint[] { 1, 4, 5 })
                    Scene.PlayMapEffect(slot, 0x80, 0x40);
                return;
            }
            Scene.PlayMapEffect(1, 2, 1);
            Scene.PlayMapEffect(4, 0x20, 1);
            Scene.PlayMapEffect(5, 0x20, 1);
        }

        /// <summary>〔記錄檔〕未來觀測、時空干涉讀完時首領轉向南（0）不再跟著一仇轉。</summary>
        // 4895 只播放動作。先停掉舊追擊，再同步模型和目標圈，直到固定演出結束才恢復跟隨。
        private void ReturnToCenter()
        {
            var boss = Boss();
            if (boss == null || !boss.IsActive)
                return;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.StopMoving();
            boss.ActorSetPos(new Vector3(Center, 0), boss.Heading);
            SelfEffect(boss, ActionId.未命名_4895);
        }

        private static void FaceSouth(SimActor boss)
        {
            if (boss == null || !boss.IsActive)
                return;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.StopMoving();
            boss.ActorSetPos(new Vector3(Center, 0), 0);
        }

        /// <summary>首領回場：顯示在中心、可選中、繼續跟隨一仇（仇恨表沿用，不重設，坦克交換的結果才會留下來）。</summary>
        private void BossReturns()
        {
            var boss = Boss();
            if (boss == null || !boss.IsActive)
                return;
            ShowBoss(boss, Center, (float)Math.PI);
            boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
        }

        /// <summary>
        /// 連到未來的自己。繁中服分支（2026-12-18）：連到看得見的影子（<see cref="SpawnShadows"/>）；影子沒生成成功的人
        /// 照舊連到放在連線當時位置、看不見的輔助施法者。
        /// </summary>
        private void ShowFutures()
        {
            // 不建立替代用的輔助施法者連線，_future 仍為空，影子專用的特效也會跳過。
            if (!CanSeeFutures)
                return;
            _futuresShown = true;
            for (var slot = 0; slot < PartySize; slot++)
            {
                if (!IsAlive(slot))
                {
                    _future[slot] = null;
                    continue;
                }
                var actor = Member(slot);
                _future[slot] = actor.Pos;
                Helper(FutureHelper + slot, actor.Pos, actor.Heading);
                Tether(actor, LiveShadow(slot) ?? Helpers[FutureHelper + slot], FutureTether);
            }
        }

        private void HideFutures()
        {
            if (!CanSeeFutures)
                return;
            _futuresShown = false;
            for (var slot = 0; slot < PartySize; slot++)
            {
                Untether(Member(slot));
                Untether(Helpers[FutureHelper + slot]);
                Untether(LiveShadow(slot));
            }
        }

        /// <summary>由輔助施法者對某人「未來的自己」放技能（客戶端沒有這個技能時不放）；有影子時打在影子身上。</summary>
        private void FutureEffect(uint action, int slot)
        {
            if (slot < 0 || slot >= PartySize || !_future[slot].HasValue || !ActionExists(action))
                return;
            var shadow = LiveShadow(slot);
            if (shadow != null)
            {
                Helper(slot, shadow.Pos).ExecuteActionEffect(action, shadow);
                return;
            }
            Helper(slot, _future[slot].Value).ExecuteActionEffect(action, Helpers[FutureHelper + slot]);
        }

        /// <summary>某人「未來的自己」現在的位置：有影子時是影子的位置，否則是連線當時的位置。</summary>
        private Vector2? FuturePosition(int slot)
        {
            if (slot < 0 || slot >= PartySize)
                return null;
            return LiveShadow(slot)?.Pos ?? _future[slot];
        }

        // ── 未來的自己（影子）──

        /// <summary>還在場上的影子（倒下的也算，直到移除）。</summary>
        private SimActor LiveShadow(int slot)
        {
            var shadow = slot >= 0 && slot < PartySize ? _shadows[slot] : null;
            return shadow != null && shadow.IsActive ? shadow : null;
        }

        /// <summary>
        /// 繁中服分支（2026-12-18）：在每位活著的隊員目前的位置生成影子（外觀複製該隊員，不可選中、不在敵人列表），
        /// 照分配的記錄路線走（〔記錄檔〕6 米／秒），在路線的時間倒下、移除。路線見 <see cref="TeaP4Data.ShadowPath"/>。
        /// </summary>
        private void SpawnShadows(int[] assignment, bool beta)
        {
            RemoveAllShadows();
            if (!CanSeeFutures)
                return;
            var round = _shadowRound;
            for (var slot = 0; slot < PartySize; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                NetworkNpcSpawnSpec spec;
                try
                {
                    spec = ShadowSpec(Member(slot));
                }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
                {
                    _host.LogWarning($"未來觀測：{Roles[slot]} 的影子複製外觀失敗（{error.Message}），改用看不見的連線端點。");
                    continue;
                }
                var index = slot;
                var role = assignment[slot];
                var path = beta ? BetaShadowPaths[role] : AlphaShadowPaths[role];
                try
                {
                    SpawnShadow(spec, index, path, round, beta ? (int?)role : null);
                }
                catch (InvalidOperationException error)
                {
                    _host.LogWarning($"未來觀測：{Roles[slot]} 的影子生成失敗（{error.Message}），改用看不見的連線端點。");
                }
            }
        }

        /// <summary>讓未來的自己變成半透明（繁中服分支，2026-12-20，ActorControl 05F4）。</summary>
        private static void MakeTranslucent(SimActor shadow)
        {
            if (shadow != null && shadow.IsActive && shadow.Entity.Hp > 0)
                shadow.Entity.ActorControl(ActorControlCategory.SetActorTransparency);
        }

        private void SpawnShadow(NetworkNpcSpawnSpec spec, int index, ShadowPath path, int round, int? betaRole)
        {
            Scene.EntityManager.SpawnNetworkBNpc(spec, shadow =>
            {
                if (round != _shadowRound)
                {
                    TryDespawn(shadow);
                    return;
                }
                _shadows[index] = shadow;
                // 繁中服分支（2026-12-20，使用者回報分身是不透明的實體）：遊戲裡未來的自己是半透明的。
                // 用原作者忍者分身的半透明指令（ActorControl 05F4，NinjaActions.Show分身攻击）〔推論：ACT 記錄檔不記這種指令，照使用者在遊戲裡看到的〕。
                // 生成後隔 0.5 秒再送一次，以防模型還沒載入時第一次沒套上〔推論〕。
                MakeTranslucent(shadow);
                ScheduleAtOrNow(Now + 0.5, () =>
                {
                    if (round == _shadowRound)
                        MakeTranslucent(shadow);
                }, "未來的自己半透明");
                // 生成比連線晚完成時補上連線。
                if (_futuresShown && _future[index].HasValue && IsAlive(index))
                {
                    Untether(Member(index));
                    Tether(Member(index), shadow, FutureTether);
                }
                if (betaRole.HasValue)
                {
                    var role = betaRole.Value;
                    ScheduleAtOrNow(BetaFutureTetherAt, () =>
                    {
                        if (round != _shadowRound || !CanSeeFutures || !_futuresShown ||
                            !shadow.IsActive || shadow.Entity.Hp == 0)
                            return;
                        var remaining = BetaShadowRemaining(role, Now);
                        if (remaining > 0)
                            shadow.SetStatus(BetaShadowStatus, remaining, BetaShadowParam(role), shadow);
                    }, "未來觀測β：影子光暗標記");
                }
                for (var leg = 0; leg < path.Points.Length; leg++)
                {
                    var target = path.Points[leg];
                    var depart = path.DepartAt(leg, leg == 0 ? shadow.Pos : path.Points[leg - 1]);
                    ScheduleAtOrNow(depart, () =>
                    {
                        if (round == _shadowRound && shadow.IsActive && shadow.Entity.Hp > 0)
                            shadow.MoveNetworkTo(target, ShadowSpeedParam);
                    }, "未來的自己移動");
                }
                ScheduleAtOrNow(path.DeathAt, () =>
                {
                    if (round != _shadowRound || !shadow.IsActive)
                        return;
                    shadow.StopMoving();
                    if (betaRole.HasValue)
                        shadow.RemoveStatus(BetaShadowStatus, shadow);
                    Scene.PlayDeath(shadow);
                }, "未來的自己倒下");
                ScheduleAtOrNow(path.RemoveAt, () =>
                {
                    if (round == _shadowRound)
                        RemoveShadow(index);
                }, "未來的自己移除");
            });
        }

        /// <summary>〔記錄檔〕270 行的速度參數 0x3C（6 米／秒）。</summary>
        private const byte ShadowSpeedParam = (byte)(ShadowSpeed * 10);

        /// <summary>影子的生成資料：〔記錄檔〕戰鬥 NPC 0x2C56、名稱 0x6C、血量 38,418；外觀（人形模型、自訂外觀、裝備與武器）複製隊員。</summary>
        private static NetworkNpcSpawnSpec ShadowSpec(SimActor member)
        {
            var look = PlayerAppearanceSnapshot.Capture(member.Entity);
            return new NetworkNpcSpawnSpec
            {
                BNpcBaseId = ShadowBase,
                BNpcNameId = ShadowName,
                Level = 80,
                ModelCharaId = 0,
                MaxHp = ShadowHp,
                Pos = new Vector3(member.Pos, 0),
                Heading = member.Heading,
                Targetable = false,
                EnemyListVisibility = false,
                Customize = look.Customize,
                Equipment = look.Equipment,
                MainhandWeaponModel = look.MainhandWeaponModel,
                OffhandWeaponModel = look.OffhandWeaponModel,
            };
        }

        private void RemoveShadow(int slot)
        {
            var shadow = _shadows[slot];
            _shadows[slot] = null;
            TryDespawn(shadow);
        }

        /// <summary>回收影子；模擬正在清理（還有機制沒清乾淨）時會丟例外，那時交給模擬本身回收，只記一行。</summary>
        private void TryDespawn(SimActor shadow)
        {
            if (shadow == null || !shadow.IsActive)
                return;
            try
            {
                shadow.Despawn();
            }
            catch (InvalidOperationException error)
            {
                _host.LogVerbose($"未來觀測：影子稍後由模擬回收（{error.Message}）。");
            }
        }

        /// <summary>移除所有影子，並讓還沒完成的生成與排好的移動、倒下作廢。</summary>
        private void RemoveAllShadows()
        {
            _shadowRound++;
            for (var slot = 0; slot < PartySize; slot++)
                RemoveShadow(slot);
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-31）：演出中停止時先還介面與鏡頭。
            AbortNativeScene();
            var boss = Boss();
            if (boss != null && boss.IsActive)
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            // 繁中服分支（2026-12-19）：首領傷害，單獨練習時關閉；串接在全程裡時不關（全程的 OnStop 最後關），同 TeaP1。
            StopIncomingOnEnd();
            base.OnStop();
            // 停止模擬時實體由模擬本身回收（回收中途有機制沒清乾淨時提前刪除會丟例外），這裡只讓排好的動作作廢、放掉參照。
            _shadowRound++;
            Array.Clear(_shadows, 0, _shadows.Length);
            Array.Clear(_cages, 0, _cages.Length);
            ResetCageState();
        }

        // ── 加重誅罰 ──

        private static readonly double BetaStartMoveAt = BetaFutureDonutAt - 0.7;
        private static readonly double PrisonMoveAt = PrisonInterferenceAt + 0.2;
        private static readonly double AlphaHoldUntil = AlphaCrossAt[2] + 0.4;

        protected override bool SkipPlannedStatus(IncomingPhase phase, PlannedStatus planned)
            => ReplacesTankStatus(planned.At, planned.Status);

        protected override bool SkipPlannedCast(IncomingPhase phase, PlannedCast cast)
            => ReplacesTankCast(cast.At, cast.Action);

        /// <summary>
        /// 三下 4 米攻擊打當時一仇。第一次雙坦分攤，第二次 ST、第三次 MT 開無敵單吃。
        /// 誅罰在第二下前鎖定一仇（5 米、物理受傷加重 30 秒），最後一下後另一坦挑釁。
        /// </summary>
        private void AddPunishment(SimTimeline timeline, int index, double nextMoveAt)
        {
            var start = PunishmentAt[index];
            var solo = SoloTank(index);
            var name = $"加重誅罰（第 {index + 1} 次）";
            timeline.At(start, () =>
            {
                var boss = Boss();
                CastFrom(boss, ActionId.加重誅罰_4892, (float)PunishmentCastSeconds);
                var top = SlotOf(TopEnmity(boss));
                var partner = top == 0 ? 1 : top == 1 ? 0 : -1;
                var origin = IsTank(top) ? boss.Pos : Center;
                var lead = !IsTank(top) ? Center : IsSimulated(top)
                    ? PunishmentLead(origin, boss.Entity.HitboxRadius) : Member(top).Pos;
                var stack = PunishmentPartner(origin, lead, IsTank(top) ? boss.Entity.HitboxRadius : 0, solo >= 0);
                if (!IsSimulated(Self) && IsTank(Self))
                    Echo(solo < 0 ? "加重誅罰：雙坦分攤三下，之後退開換坦。"
                        : Self == solo ? "加重誅罰：請開無敵，單吃三下和接著的誅罰。"
                        : $"加重誅罰：{Roles[solo]} 開無敵單吃，請保持 5 米以上，第三下結束後挑釁。");
                MoveAll(slot => slot == top && IsTank(slot) ? Spot(lead, 0.2f)
                        : slot == partner ? Spot(stack, 0.2f)
                        : Spot(PunishmentPartySpot(slot, lead), 0.5f),
                    start + 4.5, start + PunishmentBusterDelay + 0.3);
            }, name + "讀條");
            timeline.At(start + PunishmentEffectDelay, () =>
            {
                var boss = Boss();
                SelfEffect(boss, ActionId.加重誅罰_4892);
                // 本人可能在讀條中才帶到分攤點。只修正另一位模擬坦克，不把本人移回預定位置。
                var top = SlotOf(TopEnmity(boss));
                if (IsTank(top) && !IsSimulated(top))
                    Move(1 - top, Spot(PunishmentPartner(boss.Pos, Member(top).Pos, boss.Entity.HitboxRadius, solo >= 0), 0.2f),
                        start + PunishmentStackDelays[0] - 0.3, start + PunishmentStackDelays[2] + 0.1, urgent: true);
            }, name + "結算演出");
            if (solo >= 0)
                timeline.At(start + PunishmentInvulnerabilityDelay, () =>
                {
                    if (!IsSimulated(solo) || !IsAlive(solo))
                        return;
                    if (!Member(solo).UseInvulnerability())
                        _host.LogWarning($"{name}：模擬的 {Roles[solo]} 無法開無敵。");
                }, $"{name}：{Roles[solo]} 無敵單吃");
            for (var i = 0; i < PunishmentStackDelays.Length; i++)
            {
                var hit = i + 1;
                timeline.At(start + PunishmentStackDelays[i], () => PunishmentStack(index, $"{name}第 {hit} 下"), $"{name}第 {hit} 下");
            }
            timeline.At(start + PunishmentBusterCastDelay, () =>
            {
                var target = TopEnmity(Boss());
                _busterTarget = SlotOf(target);
                if (target != null)
                    CastFrom(Boss(), ActionId.誅罰, (float)PunishmentBusterSeconds, target: target);
                var partner = _busterTarget == 0 ? 1 : _busterTarget == 1 ? 0 : -1;
                if (partner == Self && !IsSimulated(partner) && IsAlive(partner))
                    Echo("誅罰：第三下後到目標圈上，離點名坦克 5 米以上再挑釁，誅罰結算後回正北。");
            }, "誅罰讀條");
            timeline.At(start + PunishmentStackDelays[2] + 0.1, () =>
            {
                var partner = _busterTarget == 0 ? 1 : _busterTarget == 1 ? 0 : -1;
                var boss = Boss();
                if (partner < 0 || !IsAlive(_busterTarget) || boss == null || !boss.IsActive)
                    return;
                var lead = Member(_busterTarget).Pos;
                var aside = PunishmentPartner(boss.Pos, lead, boss.Entity.HitboxRadius, true);
                Move(partner, Spot(aside, 0.05f), start + PunishmentProvokeDelay - 0.1, start + PunishmentBusterDelay + 0.3, urgent: true);
                // 保持分攤結束時的實際落點，不能把已拉走的坦克送回場中北側。
                Move(_busterTarget, Spot(lead, 0.2f), start + PunishmentStackDelays[2] + 0.5, start + PunishmentBusterDelay + 0.3);
            }, "另一位坦克退開");
            timeline.At(start + PunishmentProvokeDelay, () =>
            {
                var partner = _busterTarget == 0 ? 1 : _busterTarget == 1 ? 0 : -1;
                var boss = Boss();
                if (partner >= 0 && IsSimulated(partner) && IsAlive(partner) && boss != null && boss.IsActive)
                    Member(partner).Provoke(boss);
            }, "另一位坦克挑釁");
            timeline.At(start + PunishmentBusterDelay, () => ResolveBuster("誅罰"), "誅罰結算");
            timeline.At(start + PunishmentBusterDelay + 0.3, () => MoveToUptime(start + PunishmentBusterDelay + 3.5, nextMoveAt, afterSwap: true),
                name + "結束，回到輸出位置");
        }

        private void PunishmentStack(int round, string name)
        {
            var target = SlotOf(TopEnmity(Boss()));
            if (target < 0)
                return;
            var tanks = new[] { 0, 1 }.Where(IsAlive).ToArray();
            var zone = StackZone(name, ActionId.加重誅罰_4893, target, PunishmentStackRadius,
                PunishmentMinimum(round, tanks.Length), SoloTank(round) < 0 ? tanks : new[] { target });
            // 〔推論〕非坦克進來分攤：記錄檔沒有樣本，當成一般的失誤。
            zone.Rule.Allowed = IsTank;
            zone.WrongReason = "非坦克吃到加重誅罰（坦克分攤）。";
            RunZones("加重誅罰", HitKind.Magic, Boss(), NoStatus, new[] { zone });
        }

        private void ResolveBuster(string name)
        {
            var target = _busterTarget;
            var boss = Boss();
            if (target < 0 || !IsAlive(target))
                return;
            var center = Member(target).JudgementPosition;
            var hit = AliveSlots.Where(slot => Vector2.Distance(Member(slot).JudgementPosition, center) <= PunishmentBusterRadius).ToArray();
            if (!hit.Contains(target))
                hit = hit.Concat(new[] { target }).ToArray();
            if (boss != null && boss.IsActive)
                boss.ExecuteActionEffect((uint)ActionId.誅罰, Member(target), null, hit.Select(Member).ToArray());
            // 規則 3：非坦克吃到誅罰（坦克死刑）直接陣亡；被波及的另一位坦克照一般失誤處理。誅罰是物理〔推論〕（附加的是物理受傷加重）。
            var lethal = hit.Where(slot => !IsTank(slot)).ToDictionary(slot => slot, slot => "非坦克吃到誅罰（坦克死刑）。");
            var wrong = hit.Where(slot => IsTank(slot) && slot != target).ToDictionary(slot => slot, slot => "被誅罰波及。");
            // 繁中服分支（2026-12-19）：首領傷害只扣誅罰的目標（被波及的另一位坦克是失誤、非坦克陣亡，照上面處罰），沒勾選時不做事。
            ApplyHits(name, HitKind.Physical, boss, BusterStatus, hit, wrong, lethal, SingleIncoming(ActionId.誅罰, target));
            _busterVulnerable = target;
            _busterVulnerableUntil = Now + PunishmentVulnerabilitySeconds;
        }

        // ── 未來觀測β ──

        private void AddBeta(SimTimeline timeline)
        {
            timeline.At(Beta4895At, ReturnToCenter, "未來觀測前回場中（4895）");
            timeline.At(BetaCastAt, () => CastFixed(ActionId.未來觀測β), "未來觀測β讀條");
            timeline.At(BetaEffectAt, () => SelfEffect(Boss(), ActionId.未來觀測β), "未來觀測β結算演出");
            Setup(timeline, BetaEffectAt, () => FaceSouth(Boss()), "完美亞歷山大面向南");
            Setup(timeline, BetaVisionAt, () => VisionArena(true), "未來觀測的場地效果");
            Setup(timeline, BetaTetherAt, () => ModelState(Boss(), 4), "完美亞歷山大的模型狀態（未來觀測）");
            timeline.At(BetaTetherAt - ShadowSpawnLead, () => SpawnShadows(_beta, beta: true), "未來的自己（影子）出現");
            timeline.At(BetaTetherAt, ShowFutures, "連到未來的自己");
            Setup(timeline, BetaClonesAt, () => ShowClones(BetaClones), "分身出現（β）");
            timeline.At(BetaConfirmCastAt, () => CastFrom(Boss(), ActionId.未來確定β, (float)BetaConfirmSeconds), "未來確定β讀條");

            // 未來的演出。
            timeline.At(BetaFutureTetherAt, () =>
            {
                FutureTetherBetween(4, 5, NearTether);
                FutureTetherBetween(6, 7, FarTether);
            }, "未來：強制接近與禁止接近的連線");
            timeline.At(BetaFuturePurple1At, () => FutureEffect((uint)ActionId.未命名_489C, SlotOfBeta(6)), "未來：紫色（禁止接近）");
            timeline.At(BetaFutureColorsAt, () =>
            {
                FutureEffect((uint)ActionId.未命名_489C, SlotOfBeta(4));
                FutureEffect((uint)ActionId.未命名_489B, SlotOfBeta(5));
                FutureEffect((uint)ActionId.未命名_489B, SlotOfBeta(7));
            }, "未來：紫色與橘色");
            timeline.At(BetaFutureSolidarityAt, () => FutureEffect((uint)ActionId.未命名_48A6, SlotOfBeta(BetaSolidarity)), "未來：連帶");
            // 繁中服分支（2026-12-19，使用者回報北方的三個分身沒有跳）：〔記錄檔〕489D 帶落點，三個分身跳到原位置的正對面、面向不變。
            timeline.At(BetaFutureJumpAt, () =>
            {
                foreach (var jumper in BetaJumpers)
                    CloneJump(CloneAt(BetaClones, jumper), (uint)ActionId.未命名_489D, BetaFutureDonutSpot(jumper), CloneHeading(jumper), null);
            }, "未來：正義之躍");
            timeline.At(BetaFutureGuidanceAt, () => SelfEffect(CloneAt(BetaClones, BetaGuidanceIssuer),
                _betaSpread ? (uint)ActionId.未命名_48A0 : ActionExists(FutureStackId) ? FutureStackId : 0), "未來：制導");
            timeline.At(BetaFutureBaitsAt, () =>
            {
                var action = _betaSpread ? (uint)ActionId.未命名_48A2 : FutureStackBaitsId;
                FutureEffect(action, SlotOfBeta(BetaPurpleBait));
                FutureEffect(action, SlotOfBeta(BetaOrangeBait));
            }, "未來：兩位誘導");
            timeline.At(BetaFutureBaitsAt + 0.5, EchoBeta, "提示未來觀測β的分工");
            timeline.At(BetaFutureDonutAt, () =>
            {
                var clone = CloneAt(BetaClones, _donutJumper);
                if (clone == null || !clone.IsActive)
                    return;
                // 〔記錄檔〕放拜火聖禮的分身在 489D 已跳到原位置的正對面，面向不變（這裡只是保險，已經在那裡就不會動）。
                clone.ActorSetPos(new Vector3(BetaFutureDonutSpot(_donutJumper), 0), CloneHeading(_donutJumper));
                SelfEffect(clone, ActionId.未命名_489E);
            }, "未來：拜火聖禮");
            timeline.At(BetaStartMoveAt, () =>
            {
                for (var slot = 0; slot < PartySize; slot++)
                    _home[slot] = BetaStartSpot(_beta[slot]);
                // 紫色三人的方向由和紫色誘導的相對位置決定（只差 1.5～2 米），紫色四人站得要準〔自訂〕。
                MoveAll(slot => Spot(_home[slot], IsPurple(_beta[slot]) ? BetaPurpleJitter : 0.3f), BetaClonesBackAt, BetaMarchAt + 0.05);
            }, "到未來觀測β的位置");
            timeline.At(BetaClonesFadeAt, FadeClones, "分身消失");
            timeline.At(BetaClonesFadeAt, HideFutures, "未來觀測結束，連線消失");
            Setup(timeline, BetaClonesFadeAt + 0.7, ConcealClones, "分身隱藏");
            timeline.At(BetaConfirmEffectAt, () => SelfEffect(Boss(), ActionId.未來確定β), "未來確定β結算演出");
            Setup(timeline, BetaClonesBackAt, () => ShowClones(BetaClones), "分身回到現實");
            Setup(timeline, BetaVisionEndsAt, () => VisionArena(false), "場地效果恢復");
            Setup(timeline, BetaModelResetAt, () => ModelState(Boss(), 0), "完美亞歷山大的模型狀態恢復");
            Setup(timeline, BetaBossLeavesAt, () => Boss()?.SetTargetable(false), "完美亞歷山大不可選中");
            timeline.At(BetaBossFadeAt, () => Play(Boss(), DisappearTimeline), "完美亞歷山大消失");
            Setup(timeline, BetaBossFadeAt + 0.8, () => ParkPerfect(Boss()), "完美亞歷山大隱藏");

            // 現實。
            timeline.At(BetaMarchAt, BetaMarch, "未來確定β的判決（強制移動）");
            timeline.At(BetaTethersEndAt, () =>
            {
                foreach (var role in BetaNearPair.Concat(BetaFarPair))
                {
                    var slot = SlotOfBeta(role);
                    ClearStatus(slot, StatusId.判決確定強制接近命令);
                    ClearStatus(slot, StatusId.判決確定禁止接近命令);
                    Untether(Member(slot));
                }
            }, "強制接近、禁止接近解除");
            timeline.At(BetaPairsAt, BetaPairsAndSolidarity, "誓約神判、連帶神判");
            timeline.At(BetaJumpAt, BetaJumps, "正義之躍");
            timeline.At(BetaJumpAt + 0.12, BetaGuidanceSpots, "到制導的位置");
            // 繁中服分支（2026-12-19）：分攤版改放 49AE（推論，見 StackGuidanceIssuedId）；原本兩種都放分散版的 49AD。
            timeline.At(BetaGuidanceEffectAt, () => SelfEffect(CloneAt(BetaClones, BetaGuidanceIssuer),
                _betaSpread || !ActionExists(StackGuidanceIssuedId) ? (uint)ActionId.制導_49AD : StackGuidanceIssuedId), "制導（分身）");
            timeline.At(BetaGuidanceAt, BetaGuidance, _betaSpread ? "個體斷罪" : "群體斷罪");
            timeline.At(BetaGuidanceAt + 0.1, () =>
            {
                // 審查修正（2026-12-16）：落點在場邊（離中心約 18.5 米）時，聚集點往中心收到 17 米內，加上 1.5 米的散布也不會碰到電網〔自訂〕。
                var landing = DonutGatherPoint(DonutLanding());
                MoveAll(slot => Spot(landing, 1.5f), BetaDonutAt - 0.4, BetaDonutAt + 0.5, urgent: true);
            }, "進月環");
            timeline.At(BetaDonutAt, () =>
            {
                var clone = CloneAt(BetaClones, _donutJumper);
                var landing = DonutLanding();
                // 〔推論〕拜火聖禮的內徑沒有預兆可查，取 6 米；打到就陣亡。
                Run(Avoid("拜火聖禮", ActionArea.Donut(DonutInner, DonutOuter), landing, 0, result =>
                {
                    if (clone != null && clone.IsActive)
                        clone.ExecuteActionEffect((uint)ActionId.拜火聖禮, clone, null, result.HitActors);
                }));
            }, "拜火聖禮");
            timeline.At(BetaDonutAt + 0.5, () => MoveToUptime(BetaBossReturnsAt + 1, PunishmentAt[1] + 0.05, returning: true),
                "未來觀測β結束，回到輸出位置");
            timeline.At(BetaClonesLeaveAt, FadeClones, "分身消失");
            Setup(timeline, BetaClonesLeaveAt + 0.6, ConcealClones, "分身隱藏");
            Setup(timeline, BetaBossReturnsAt, BossReturns, "完美亞歷山大回場");
            timeline.At(BetaBossAppearAt, () => Play(Boss(), AppearTimeline), "完美亞歷山大出現");
        }

        private void FutureTetherBetween(int fromRole, int toRole, uint tether)
        {
            var from = SlotOfBeta(fromRole);
            var to = SlotOfBeta(toRole);
            if (from < 0 || to < 0 || !_future[from].HasValue || !_future[to].HasValue)
                return;
            Tether(LiveShadow(from) ?? Helpers[FutureHelper + from], LiveShadow(to) ?? Helpers[FutureHelper + to], tether);
        }

        private void EchoBeta()
        {
            if (Self < 0 || Self >= PartySize)
                return;
            // 繁中服分支（2026-12-19）：分攤版寫明橘色（光）在北、紫色（暗）在南，以及你在哪一組。
            var stack = IsPurple(_beta[Self]) ? "你在南邊（紫色）那一組" : "你在北邊（橘色）那一組";
            Echo($"未來觀測β：你是「{BetaRoleName(_beta[Self])}」；之後是" +
                $"{(_betaSpread ? "個體斷罪（分散）" : $"群體斷罪（橘色（光）四人在北、紫色（暗）四人在南各一組分攤，{stack}）")}；" +
                $"放拜火聖禮（月環）的是{CloneName(_donutJumper)}的分身。");
        }

        private void BetaMarch()
        {
            var orangeBait = SlotOfBeta(BetaOrangeBait);
            var purpleBait = SlotOfBeta(BetaPurpleBait);
            var oranges = new[] { 3, 5, 7 }.Select(SlotOfBeta).ToArray();
            var purples = new[] { 2, 4, 6 }.Select(SlotOfBeta).ToArray();
            // 〔記錄檔〕強制接近（463）與禁止接近（464）一直到 240.66，連線：橘色強制接近→紫色強制接近、橘色禁止接近→紫色禁止接近。
            foreach (var role in BetaNearPair)
                Status(SlotOfBeta(role), StatusId.判決確定強制接近命令, 9999, null);
            foreach (var role in BetaFarPair)
                Status(SlotOfBeta(role), StatusId.判決確定禁止接近命令, 9999, null);
            Tether(Member(SlotOfBeta(5)), Member(SlotOfBeta(4)), NearTether);
            Tether(Member(SlotOfBeta(7)), Member(SlotOfBeta(6)), FarTether);

            ForcedMarch("未來確定β", orangeBait, purpleBait, oranges, purples);
            for (var slot = 0; slot < PartySize; slot++)
            {
                var role = _beta[slot];
                _home[slot] = BetaAfterMarchSpot(role);
                var jumper = role == 2 || role == 6;
                Move(slot, Spot(_home[slot], role == BetaPurpleBait ? 0.2f : jumper ? 0.4f : 0.6f),
                    jumper ? BetaJumpAt - 0.3 : BetaPairsAt - 0.3, BetaJumpAt + 0.1, urgent: role != BetaPurpleBait);
            }
        }

        private void BetaPairsAndSolidarity()
        {
            // 誓約神判〔推論〕：強制接近的兩人要在 5 米內、禁止接近的兩人要相距 30 米以上，沒做到兩人都陣亡。
            var deaths = new List<int>();
            void Check(int[] pair, bool near)
            {
                var a = SlotOfBeta(pair[0]);
                var b = SlotOfBeta(pair[1]);
                if (!IsAlive(a) || !IsAlive(b))
                    return;
                foreach (var slot in new[] { a, b })
                    Scene.TargetEffect(ActionId.誓約神判, slot, new[] { Member(slot) });
                var distance = Vector2.Distance(Member(a).JudgementPosition, Member(b).JudgementPosition);
                var failed = near ? distance > NearPairDistance : distance < FarPairDistance;
                if (!failed)
                    return;
                var why = near
                    ? FormattableString.Invariant($"強制接近命令：兩人相距 {distance:0.0} 米（要在 {NearPairDistance:0} 米內）。")
                    : FormattableString.Invariant($"禁止接近命令：兩人只相距 {distance:0.0} 米（要 {FarPairDistance:0} 米以上）。");
                Report(MechanicError.Rule("誓約神判", new[] { a, b }, why).WithAttribution(new[] { a, b }));
                deaths.Add(a);
                deaths.Add(b);
            }
            Check(BetaNearPair, true);
            Check(BetaFarPair, false);

            var target = SlotOfBeta(BetaSolidarity);
            var group = BetaStackRoles.Select(SlotOfBeta).Where(IsAlive).ToArray();
            // 〔推論〕連帶要分攤組五人一起吃；有人陣亡時以還活著的人數為準。
            RunZones("連帶神判", HitKind.Magic, Boss(), SentenceStatus,
                new[] { StackZone("連帶神判", ActionId.連帶神判, target, SolidarityRadius, Math.Max(1, group.Length), group) });

            if (deaths.Count == 0)
                return;
            if (!DeathOnFailure)
                throw new SimMechanicFailedException("誓約神判", "連線的兩人距離不對。", alreadyReported: true);
            Kill(deaths);
        }

        /// <summary>正義之躍：三個分身依序跳離自己最遠的人（半徑 10、物理），分身落在那個人身上。同一個人被跳兩次時第二次照易傷規則陣亡。</summary>
        private void BetaJumps()
        {
            for (var i = 0; i < BetaJumpers.Length; i++)
            {
                var jumper = BetaJumpers[i];
                var clone = CloneAt(BetaClones, jumper);
                var positions = Enumerable.Range(0, PartySize).Select(slot => IsAlive(slot) ? Member(slot).JudgementPosition : (Vector2?)null).ToArray();
                var target = Farthest(ClonePosition(jumper), positions);
                _jumpTarget[i] = target;
                if (target < 0)
                {
                    _landing[i] = null;
                    continue;
                }
                var center = positions[target].Value;
                _landing[i] = center;
                var hit = AliveSlots.Where(slot => Vector2.Distance(Member(slot).JudgementPosition, center) <= JumpRadius).ToArray();
                // 繁中服分支（2026-12-19）：原本同一刻瞬移到落點，跳躍動畫從落點開始播，看起來沒有跳。
                // 〔記錄檔〕正義之躍帶落點、面向跳躍的方向，0.93 秒後才移到落點，面向不變。
                CloneJump(clone, (uint)ActionId.正義之躍, center, HeadingTo(ClonePosition(jumper), center), hit.Select(Member).ToArray());
                var wrong = hit.Where(slot => slot != target).ToDictionary(slot => slot, slot => $"被跳向 {Roles[target]} 的正義之躍波及。");
                // 繁中服分支（2026-12-19）：首領傷害只扣被跳的人（被波及的是失誤），出招的是分身（讀分身身上的狀態），沒勾選時不做事。
                ApplyHits("正義之躍", HitKind.Physical, clone, JumpStatus, hit, wrong, new Dictionary<int, string>(), SingleIncoming(ActionId.正義之躍, target));
            }
            _host.LogSim("正義之躍：" + string.Join("、", BetaJumpers.Select((jumper, i) =>
                $"{CloneName(jumper)}→{(_jumpTarget[i] >= 0 ? Roles[_jumpTarget[i]] : "（沒有目標）")}")) + $"；拜火聖禮由{CloneName(_donutJumper)}放。");
        }

        /// <summary>
        /// 分身跳躍（同原作者希瓦的跳躍）：先播帶落點的技能演出，客戶端照動畫把分身移過去；
        /// <see cref="CloneJumpLandsAfter"/> 秒後結束時間軸移動、把位置定在落點〔記錄檔〕。
        /// </summary>
        private void CloneJump(SimActor clone, uint action, Vector2 landing, float heading, IEnumerable<SimActor> hits)
        {
            if (clone == null || !clone.IsActive)
                return;
            clone.ExecuteActionEffectAt(action, new Vector3(landing, 0), heading, 1.1f, hits);
            Scheduler.ScheduleAfter(CloneJumpLandsAfter, () =>
            {
                if (!clone.IsActive)
                    return;
                clone.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                clone.ActorMove(new Vector3(landing, 0), heading, 90);
            }, "分身落地");
        }

        private Vector2 DonutLanding()
        {
            var index = Array.IndexOf(BetaJumpers, _donutJumper);
            return index >= 0 && _landing[index].HasValue ? _landing[index].Value : BetaFutureDonutSpot(_donutJumper);
        }

        private void BetaGuidanceSpots()
        {
            if (_betaSpread)
            {
                var landing = DonutLanding();
                var donutIndex = Array.IndexOf(BetaJumpers, _donutJumper);
                var donutTarget = donutIndex >= 0 ? _jumpTarget[donutIndex] : -1;
                var jumpPositions = new Dictionary<int, Vector2>();
                foreach (var role in BetaJumpRoles)
                {
                    var slot = SlotOfBeta(role);
                    if (IsAlive(slot))
                        jumpPositions[role] = Member(slot).Pos;
                }
                var spots = BetaSpreadSpots(landing, donutTarget >= 0 ? _beta[donutTarget] : -1, jumpPositions);
                MoveAll(slot => Spot(spots[_beta[slot]], 0.4f), BetaGuidanceAt - 0.5, BetaGuidanceAt + 0.1, urgent: true);
                return;
            }
            // 繁中服分支（2026-12-19，使用者回報兩組都在南邊並排）：橘色（光）四人在北、紫色（暗）四人在南的固定分攤點（TeaP4Data.BetaGuidanceStackSpot）；
            // 原本兩組站在拜火聖禮落點旁並排，位置跟著落點走。
            MoveAll(slot => Spot(BetaGuidanceStackSpot(_beta[slot]), 0.7f), BetaGuidanceAt - 0.5, BetaGuidanceAt + 0.1, urgent: true);
        }

        private void BetaGuidance()
        {
            if (_betaSpread)
            {
                RunZones("個體斷罪", HitKind.Magic, Boss(), GuidanceStatus,
                    AliveSlots.Select(slot => SpreadZone("個體斷罪", ActionId.個體斷罪, slot, GuidanceRadius)).ToArray());
                return;
            }
            // 〔推論〕分攤版點名兩位誘導，紫色四人、橘色四人各一組。
            var zones = new[] { BetaPurpleBait, BetaOrangeBait }.Select(role =>
            {
                var target = SlotOfBeta(role);
                var group = Enumerable.Range(0, PartySize).Where(slot => IsPurple(_beta[slot]) == IsPurple(role) && IsAlive(slot)).ToArray();
                return StackZone("群體斷罪", ActionId.群體斷罪, target, GuidanceRadius, Math.Max(1, Math.Min(4, group.Length)), group);
            }).ToArray();
            RunZones("群體斷罪", HitKind.Magic, Boss(), GuidanceStatus, zones);
        }

        // ── 神聖大審判 ──

        private void AddGrandJudgment(SimTimeline timeline, int index, double nextMoveAt)
        {
            var start = GrandJudgmentAt[index];
            var name = $"神聖大審判（第 {index + 1} 次）";
            timeline.At(start, () =>
            {
                CastFrom(Boss(), ActionId.神圣大审判_读条, 2.7f);
                // 兩次共用。只指揮模擬隊員，尚未出現的預兆不影響預站位置。
                for (var tank = 0; tank < 2; tank++)
                    Move(tank, Spot(JudgmentReference, 0.3f), start + JudgmentTankReadyDelay, start + JudgmentMoveDelay, urgent: true);
                _host.LogSim($"{name}：爆炸順序 {string.Join("→", _judgmentOrders[index].Select(group => group.ToString()))}。");
            }, name + "讀條");
            timeline.At(start + GrandJudgmentEffectDelay, () => SelfEffect(Boss(), ActionId.神圣大审判_读条), name + "結算演出");
            for (var i = 0; i < GrandJudgmentOmenDelays.Length; i++)
            {
                var group = i;
                timeline.At(start + GrandJudgmentOmenDelays[i], () =>
                {
                    var cells = JudgmentGroup(_judgmentOrders[index][group]);
                    for (var h = 0; h < cells.Length; h++)
                        CastFrom(Helper(h, cells[h]), ActionId.神圣大审判_预兆, 1.2f);
                }, $"{name}第 {i + 1} 組預兆");
                timeline.At(start + GrandJudgmentBlastDelays[i], () =>
                {
                    var cells = JudgmentGroup(_judgmentOrders[index][group]);
                    Run(cells.Select((cell, h) => (SimCheck)Avoid($"神聖大審判（第 {group + 1} 組爆炸）", ActionId.神圣大审判_结算, cell, h,
                        ActionArea.Circle(BlastRadius))).ToArray());
                }, $"{name}第 {i + 1} 組爆炸");
            }
            timeline.At(start + JudgmentMoveDelay, () =>
            {
                var route = JudgmentRoute(_judgmentOrders[index]);
                MoveAll(slot => Spot(route.Start, 0.8f), start + GrandJudgmentBlastDelays[0] - 0.4, start + GrandJudgmentBlastDelays[0] + 0.1, urgent: true);
            }, name + "：站到最後爆炸那一組的格子");
            timeline.At(start + GrandJudgmentBlastDelays[0] + 0.1, () =>
            {
                var route = JudgmentRoute(_judgmentOrders[index]);
                MoveAll(slot => Spot(route.Then, 0.8f), start + GrandJudgmentBlastDelays[0] + 1.6, start + BindingDelay + 0.3, urgent: true);
            }, name + "：走到第一組爆炸過的格子");
            timeline.At(start + BindingCastDelay, () =>
            {
                var candidates = AliveSlots.ToArray();
                _bindingTarget = candidates.Length == 0 ? -1 : candidates[Random.Next(candidates.Length)];
                var boss = Boss();
                if (_bindingTarget < 0 || boss == null || !boss.IsActive)
                    return;
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.FaceNetwork(HeadingTo(boss.Pos, Member(_bindingTarget).Pos));
                CastFrom(boss, ActionId.株连, (float)BindingSeconds, target: Member(_bindingTarget));
            }, "株連讀條");
            timeline.At(start + BindingDelay, () =>
            {
                var boss = Boss();
                var target = _bindingTarget;
                if (target >= 0)
                {
                    var everyone = AliveSlots.ToArray();
                    // 〔推論〕株連要全員（還活著的人）一起分攤；目標已陣亡時不發生（記錄檔第一次的目標被爆炸打死，沒有結算）。
                    var zone = StackZone("株連", ActionId.株连, target, BindingRadius, Math.Max(1, everyone.Length), everyone, visual: result =>
                    {
                        if (boss != null && boss.IsActive)
                            boss.ExecuteActionEffect((uint)ActionId.株连, Member(target), null, result.HitActors);
                    });
                    RunZones("株連", HitKind.Magic, boss, NoStatus, new[] { zone });
                }
                if (boss != null && boss.IsActive)
                    boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            }, "株連結算");
            timeline.At(start + BindingDelay + 0.3, () => MoveToUptime(start + BindingDelay + 4, nextMoveAt),
                name + "結束，回到輸出位置");
        }

        // ── 時間牢獄 ──

        private void AddPrison(SimTimeline timeline)
        {
            // 繁中服分支（2026-12-18）：籠子的狀態都是 Setup 節點，從中途開始時也會依序補上。
            Setup(timeline, 0, SpawnCages, "時間牢獄的籠子（待機）");
            Setup(timeline, PrisonCagesShowAt, () =>
            {
                // 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：出現前再確認一次綁定（決定要不要直接播放場地組），
                // 場地組沒有啟用時先啟用〔推論〕（出生圈的程式用的是反向的 SetActive(false)）。
                CheckCageBinding("籠子出現前");
                ActivateCageGroups();
                CageStates(AllCageCells, CageShowState, CageShowMask);
            }, "時間牢獄的籠子出現");
            for (var i = 0; i < PrisonActivateAt.Length; i++)
            {
                var cell = i;
                Setup(timeline, PrisonActivateAt[i], () => CageState(cell, CageActiveState, CageActiveMask), $"時間牢獄第 {i + 1} 格的籠子亮起");
                Setup(timeline, PrisonFreezeAt[i], () => CageState(cell, CageFrozenState, CageFrozenMask), $"時間牢獄第 {i + 1} 格的籠子關上");
            }
            timeline.At(Prison4895At, ReturnToCenter, "時間牢獄前回場中（4895）");
            timeline.At(LinePrisonAt, () => Say(TeaSchedule.LinePerfectAlexanderPrison, Scene.PerfectAlexanderName, Boss()), "臺詞：時間牢獄");
            timeline.At(PrisonInterferenceAt, () => CastFixed(ActionId.時空干涉), "時空干涉讀條");
            timeline.At(PrisonMoveAt, () => MoveAll(slot => Spot(PrisonCells[PrisonCellOf(slot)], 0.4f), PrisonCastAt + 1, PrisonHitAt + 2),
                "站到時間牢獄的格子");
            timeline.At(PrisonInterferenceEffectAt, () => SelfEffect(Boss(), ActionId.時空干涉), "時空干涉結算演出");
            Setup(timeline, PrisonInterferenceEffectAt, () => FaceSouth(Boss()), "完美亞歷山大面向南");
            Setup(timeline, PrisonModelAt, () => ModelState(Boss(), 4), "完美亞歷山大的模型狀態（時間牢獄）");
            timeline.At(PrisonCastAt, () =>
            {
                CastFrom(Boss(), ActionId.時間牢獄, (float)PrisonCastSeconds);
                var cell = PrisonCellOf(Self);
                if (cell >= 0)
                    Echo($"時間牢獄（時間切）：格子從東北開始順時針一格一格亮起，你的格子是第 {cell + 1} 個（{PrisonCellNames[cell]}）。");
            }, "時間牢獄讀條");
            for (var i = 0; i < PrisonActivateAt.Length; i++)
            {
                var cell = i;
                timeline.At(PrisonActivateAt[i], () =>
                {
                    if (PrisonOrder[cell] == Self && IsAlive(Self))
                        Echo($"時間牢獄：你的格子（{PrisonCellNames[cell]}）亮起了。");
                }, $"時間牢獄第 {i + 1} 格亮起");
                timeline.At(PrisonFreezeAt[i], () => FreezeCell(cell, FreezeParam), $"時間牢獄第 {i + 1} 格凍結");
            }
            timeline.At(PrisonHitAt, () =>
            {
                // 〔記錄檔〕時間牢獄命中同時換音樂 2C9。
                // 繁中服分支（2026-12-20，使用者回報第八個人沒有被凍結）：原本命中時同時凍結北格與判全滅，全滅後時間軸停住，
                // 第八個人看起來沒被關。改照記錄檔：命中後 1.12 秒北格的籠子關上、1.47 秒北格的人凍結，之後才判全滅（見下面三個節點）。
                if (_health != null && _health.Zeroed)
                    return;
                _health?.Stop(report: true);
                Bgm(0x2C9);
                Raidwide(Boss(), ActionId.時間牢獄);
            }, "時間牢獄（時間切）");
            timeline.At(PrisonHitAt + PrisonLastCageDelay, () =>
            {
                if (_health != null && _health.Zeroed)
                    return;
                CageState(PrisonCells.Length - 1, CageFrozenState, CageFrozenMask);
            }, "時間牢獄第 8 格的籠子關上");
            timeline.At(PrisonHitAt + PrisonLastFreezeDelay, () => FreezeCell(PrisonCells.Length - 1, PrisonFreezeParam), "時間牢獄第 8 格凍結");
            timeline.At(PrisonHitAt + PrisonWipeDelay, () =>
            {
                if (_health != null && _health.Zeroed)
                    return;
                // 審查修正（2026-12-16）：只判全滅，不呼叫 FinishPhase（否則同時送出「本輪機制已結束」，連續練習會當成完成）。
                EnrageWipe("時間牢獄", "時間牢獄讀條結束（時間切）。");
            }, "時間牢獄全滅");
        }

        /// <summary>
        /// 生成八個籠子（版面編號決定各自的位置，見 TeaP4Data.PrisonCageLayouts），先設成待機狀態。
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：生成封包的 GimmickId 帶綁定的場地組；生成失敗的格子也照樣走直接播放場地組；
        /// 0.5 秒後檢查綁定（<see cref="CheckCageBinding"/>）。
        /// </summary>
        private void SpawnCages()
        {
            var spawned = new List<int>();
            for (var cell = 0; cell < _cages.Length; cell++)
            {
                if (_cages[cell] != null)
                    continue;
                spawned.Add(cell);
                _cageBound[cell] = false;
                try
                {
                    _cages[cell] = Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        // 繁中服分支（2026-12-19）：槽位常數搬到 TeaP4Data.PrisonCageEObjIndex（值不變，30～37）。
                        Index = (byte)(PrisonCageEObjIndex + cell),
                        BaseId = PrisonCageBase,
                        LayoutId = PrisonCageLayouts[cell],
                        // 〔推論〕事件編號用絕 亞歷山大殲滅戰的副本控制器（絕 光暗未來殲滅戰的場地物件也是這樣做）。
                        EventId = Scene.DirectorId,
                        // 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：GimmickId 帶 EObj 綁定的場地組（原本是 0）。
                        // 〔原作者〕上游提交 3947a4b 的 docs/NetworkEntities.md 記錄了伺服器生成出生圈 EObj 的封包（八份回放）：
                        // GimmickId 都是綁定的場地組，例如絕 亞歷山大殲滅戰 BaseId 2000182、LayoutId 0x7C1907、GimmickId 0x7C190B
                        // （〔遊戲資料〕planmap.lgb 裡 0x7C1907 的 BoundInstanceId 正是 0x7C190B）。籠子的 BaseId 0x1EA1A1（2007457）
                        // 和絕 光暗未來殲滅戰、絕 究極武器破壞作戰、絕 龍詩戰爭出生圈的 EObj 是同一列（沒有自己的模型，靠綁定的場地組顯示）。
                        // 籠子實際的生成封包沒有紀錄（ACT 記錄檔不記 GimmickId），照同類 EObj 推論〔推論〕。
                        GimmickId = PrisonCageGroups[cell],
                        Pos = new Vector3(Center, 0),
                        Heading = 0,
                    });
                }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
                {
                    _host.LogWarning($"時間牢獄：{PrisonCellNames[cell]}格的籠子生成失敗（{error.Message}），改用直接播放場地組。");
                }
            }
            if (spawned.Count == 0)
                return;
            // 繁中服分支（2026-12-19，審查修正）：生成完再一起設成待機，幾格的直接播放合在一次影格鎖裡（原本每格生成後各設一次）。
            CageStates(spawned.ToArray(), CageIdleState, CageIdleMask);
            var round = _cageRound;
            Scheduler.ScheduleAfter(CageBindingCheckDelay, () =>
            {
                if (round == _cageRound)
                    CheckCageBinding("生成後");
            }, "時間牢獄：檢查籠子的綁定");
        }

        /// <summary>改變一格籠子的狀態（見 <see cref="CageStates"/>）。</summary>
        private void CageState(int cell, ushort state, ushort mask) => CageStates(new[] { cell }, state, mask);

        /// <summary>
        /// 改變幾格籠子的狀態：照記錄送 019D 給 EObj。
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：EObj 沒有確認綁定到場地組的格子，另外直接播放場地組（<see cref="PlayCageGroups"/>）。
        /// 審查修正（2026-12-19）：已綁定的格子先只送 019D，0.3 秒後讀場地組的播放狀態（<see cref="VerifyCagePlayback"/>），沒有播放起來就補直接播放，
        /// 之後這一格一律另外直接播放（原本已綁定的格子只記錄、不補救，「綁定了但 019D 沒有畫面」時籠子仍然看不見）。
        /// 幾格的直接播放合在一次影格鎖裡。每一步失敗都只記警告，不影響機制。
        /// </summary>
        private void CageStates(int[] cells, ushort state, ushort mask)
        {
            var checks = new CageCheck[cells.Length];
            var direct = new List<int>();
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var cage = _cages[cell];
                if (cage != null)
                {
                    try
                    {
                        Scene.PlayEObjAnimation(cage, state, mask);
                    }
                    catch (Exception error) when (!(error is SimMechanicFailedException))
                    {
                        WarnCage($"019D {cell}", $"[籠子] {PrisonCellNames[cell]}格：送出 019D (0x{state:X}, 0x{mask:X}) 失敗（{error.Message}）。");
                    }
                }
                var playDirect = !_cageBound[cell] || _cage019DIneffective[cell];
                if (playDirect)
                    direct.Add(cell);
                checks[i] = new CageCheck
                {
                    Cell = cell,
                    Serial = ++_cageStateSerial[cell],
                    MayRetry = !playDirect,
                    // 繁中服分支（2026-12-19）：審查時補上生成失敗（沒有 EObj）的說法，這種格子沒有送 019D，原本也寫成「019D＋直接播放」。
                    How = cage == null ? "沒有 EObj，只直接播放" : playDirect ? "019D＋直接播放" : "已綁定，只送 019D",
                };
            }
            PlayCageGroups(direct, mask);
            ScheduleCagePlaybackCheck(checks, state, mask);
        }

        /// <summary>改變籠子狀態後要檢查的一格。Serial 是當時的狀態序號；MayRetry 表示只送了 019D（已綁定），沒有播放起來可以補直接播放。</summary>
        private struct CageCheck
        {
            internal int Cell, Serial;
            internal bool MayRetry;
            internal string How;
        }

        private void ScheduleCagePlaybackCheck(CageCheck[] checks, ushort state, ushort mask)
        {
            if (checks.Length == 0)
                return;
            var round = _cageRound;
            Scheduler.ScheduleAfter(CagePlaybackLogDelay, () => VerifyCagePlayback(checks, state, mask, round), "時間牢獄：檢查籠子的播放狀態");
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：記錄幾格場地組在狀態改變 0.3 秒後的播放狀態（只讀記憶體，同環境編輯器不包 RunInFrame），分辨 019D 和直接播放有沒有效果。
        /// 審查修正（2026-12-19）：只送 019D 的格子（已綁定），如果播放中與最近啟動都不含這次遮罩的任何位元，就當作 019D 沒有效果：
        /// 補直接播放、記警告，之後這一格的狀態一律另外直接播放（同一條時間軸重複播放〔推論〕無害）。
        /// 這一格之後又改過狀態（從中途開始時同一刻會連續設好幾個狀態）就不補播，以免舊的狀態蓋掉新的；讀不到播放狀態時也不補播
        /// （直接播放找場地組的方法相同，一樣會失敗）。
        /// </summary>
        private void VerifyCagePlayback(CageCheck[] checks, ushort state, ushort mask, int round)
        {
            if (round != _cageRound)
                return;
            (ushort? Recorded, ushort? Playing, ushort? LastStarted)?[] playback = null;
            try
            {
                var environment = _host.EnvironmentService;
                if (environment != null && environment.TryReadCurrent(out var shown))
                    playback = environment.ReadSceneAnimationPlayback(shown, checks.Select(check => ((int?)null, PrisonCageGroups[check.Cell])).ToArray());
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                var names = string.Join("、", checks.Select(check => PrisonCellNames[check.Cell] + "格"));
                WarnCage("playback", $"[籠子] 狀態 (0x{state:X}, 0x{mask:X}) 之後 0.3 秒：讀取{names}場地組的播放狀態失敗（{error.Message}）。");
                return;
            }
            var retry = new List<CageCheck>();
            for (var i = 0; i < checks.Length; i++)
            {
                var check = checks[i];
                var cell = check.Cell;
                // 繁中服分支（2026-12-19）：審查時把開頭的「019D」改成「狀態」：直接播放、補播與沒有 EObj 的格子也走這裡，括號裡寫實際做了什麼。
                var prefix = $"[籠子] {PrisonCellNames[cell]}格 狀態 (0x{state:X}, 0x{mask:X})（{check.How}）之後 0.3 秒：場地組 0x{PrisonCageGroups[cell]:X}";
                var current = playback == null || i >= playback.Length ? null : playback[i];
                if (!current.HasValue)
                {
                    _host.LogVerbose($"{prefix} 讀不到播放狀態（場地組沒有載入或區域未就緒）。");
                    continue;
                }
                var playing = current.Value.Playing;
                var lastStarted = current.Value.LastStarted;
                _host.LogVerbose($"{prefix} 播放中 {MaskText(playing)}、最近啟動 {MaskText(lastStarted)}。");
                var started = (playing ?? 0) | (lastStarted ?? 0);
                if (!check.MayRetry || (started & mask) != 0 || check.Serial != _cageStateSerial[cell] || round != _cageRound)
                    continue;
                _cage019DIneffective[cell] = true;
                _host.LogWarning($"[籠子] {PrisonCellNames[cell]}格已綁定但 019D 沒有播放（時間軸 0x{mask:X}；播放中 {MaskText(playing)}、最近啟動 {MaskText(lastStarted)}），" +
                    "改用直接播放；之後這一格的狀態也都另外直接播放。");
                retry.Add(new CageCheck { Cell = cell, Serial = check.Serial, MayRetry = false, How = "已綁定但 019D 沒有播放，補直接播放" });
            }
            if (retry.Count == 0)
                return;
            PlayCageGroups(retry.Select(check => check.Cell).ToList(), mask);
            ScheduleCagePlaybackCheck(retry.ToArray(), state, mask);
        }

        private static string MaskText(ushort? mask) => mask.HasValue ? $"0x{mask.Value:X}" : "無";

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：直接播放幾格場地組的時間軸（019D 第二個參數的每個位元），
        /// 用環境編輯器「場景動畫」同一個共用函式 EnvironmentService.ApplySceneAnimation（slot 為 null＝一般場地組）。
        /// 〔推論〕019D 的第二個參數是要播放的時間軸遮罩（原作者異三角、P51 的用法，以及場地效果的播放遮罩）。每個位元是
        /// SharedGroupLayoutInstance.TimelineIndices（16 格）的索引，和 SGB 裡時間軸名稱的順序無關；0x2000（第 13 位）也在 16 格內。
        /// 審查修正（2026-12-19）：幾格合在一次 RunInFrame 裡（原本每格各一次，籠子出現時連續 8 次），每格各自捕捉例外；
        /// 找場地組和播放在同一次影格鎖內（同 ZoneService.Spawn.cs 關閉出生圈），NativeCallScheduler.Execute 可以重入，
        /// ApplySceneAnimation 裡的原生呼叫會直接執行。失敗只記警告（同一格第一次記警告，之後記一般日誌）。
        /// </summary>
        private void PlayCageGroups(IList<int> cells, ushort mask)
        {
            if (cells.Count == 0)
                return;
            var played = new bool[cells.Count];
            var reasons = new string[cells.Count];
            var connection = GameInterop.Connection;
            var environment = _host.EnvironmentService;
            for (var i = 0; i < reasons.Length; i++)
                reasons[i] = connection == null || environment == null ? "遊戲沒有連線" : "找不到已載入的場地組、區域未就緒，或 PlayTimeline 回傳失敗";
            if (connection != null && environment != null)
            {
                try
                {
                    connection.RunInFrame(() =>
                    {
                        if (!environment.TryReadCurrent(out var shown))
                        {
                            for (var i = 0; i < reasons.Length; i++)
                                reasons[i] = "區域未就緒";
                            return;
                        }
                        for (var i = 0; i < cells.Count; i++)
                        {
                            try
                            {
                                played[i] = environment.ApplySceneAnimation(shown, null, PrisonCageGroups[cells[i]], mask);
                            }
                            catch (Exception error) when (!(error is SimMechanicFailedException))
                            {
                                reasons[i] = error.Message;
                            }
                        }
                    });
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    for (var i = 0; i < reasons.Length; i++)
                        if (!played[i])
                            reasons[i] = error.Message;
                }
            }
            for (var i = 0; i < cells.Count; i++)
            {
                if (played[i])
                    continue;
                var cell = cells[i];
                WarnCage($"play {cell}", $"[籠子] {PrisonCellNames[cell]}格：直接播放場地組 0x{PrisonCageGroups[cell]:X} 的時間軸 0x{mask:X} 失敗（{reasons[i]}）。");
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，審查修正）：籠子的問題，同一個問題（key）每輪第一次記警告，之後只記一般日誌，避免洗版。
        /// 讀記憶體或原生呼叫失敗原本只記一般日誌，容易漏看（CLAUDE.md 要使用者先找 [WARN ]）。
        /// </summary>
        private void WarnCage(string key, string message)
        {
            bool first;
            lock (_cageWarned)
                first = _cageWarned.Add(key);
            if (first)
                _host.LogWarning(message);
            else
                _host.LogVerbose(message);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：檢查每個籠子 EObj 有沒有綁定到它的場地組，並記錄診斷，一次實測就能看出是
        /// 沒有綁定、有綁定但狀態欄位是 0，還是時間軸遮罩不對。綁定的判斷：EObj 的 GameObject+0x108 等於依版面編號找到、
        /// 屬於目前版面的場地組（找法同 ZoneService.Spawn.cs 的出生圈：LayoutWorld.GetLayoutInstance 加上 Layout 是 ActiveLayout 的檢查）。
        /// 有綁定的格子之後先只送 019D（0.3 秒後沒有播放就補直接播放，見 <see cref="VerifyCagePlayback"/>），其他格子另外直接播放場地組。
        /// 在 RunInFrame 裡做；失敗只記警告。
        /// </summary>
        private void CheckCageBinding(string when)
        {
            var connection = GameInterop.Connection;
            if (connection == null)
            {
                _host.LogWarning($"[籠子] {when}：遊戲沒有連線，無法檢查綁定（全部改用直接播放場地組）。");
                return;
            }
            var round = _cageRound;
            var results = new (bool Bound, string Line, bool Failed)[_cages.Length];
            try
            {
                connection.RunInFrame(() =>
                {
                    var world = LayoutWorld.InstancePtrPtr == IntPtr.Zero ? default : LayoutWorld.Instance();
                    var active = world.IsNull() ? default : world.ActiveLayout;
                    for (var cell = 0; cell < results.Length; cell++)
                        results[cell] = DescribeCage(cell, world, active);
                });
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"[籠子] {when}：檢查綁定失敗（{error.Message}），沿用上次的結果。");
                return;
            }
            if (round != _cageRound)
                return;
            for (var cell = 0; cell < results.Length; cell++)
            {
                var result = results[cell];
                _cageBound[cell] = result.Bound;
                var plan = !result.Bound ? "019D＋直接播放場地組"
                    : _cage019DIneffective[cell] ? "019D 之前沒有播放起來，019D＋直接播放場地組"
                    : "先只送 019D，0.3 秒後沒有播放就補直接播放";
                var line = $"[籠子] {when}：{result.Line} → {plan}。";
                if (result.Failed)
                    WarnCage($"describe {cell}", line);
                else
                    _host.LogVerbose(line);
            }
            LogCenterEffectPlayback(when);
        }

        /// <summary>
        /// 一格籠子的綁定診斷（在 RunInFrame 裡呼叫；原生呼叫只有 GetLayoutInstance，其他都是讀記憶體）。讀不到的欄位寫進診斷，不丟例外；
        /// 整格讀取失敗時 Failed 為 true（呼叫端記警告）。
        /// </summary>
        private (bool Bound, string Line, bool Failed) DescribeCage(int cell, LayoutWorld world, LayoutManager active)
        {
            var name = PrisonCellNames[cell];
            var groupId = PrisonCageGroups[cell];
            try
            {
                var group = default(ILayoutInstance);
                string groupText, missing = null;
                if (world.IsNull() || active.IsNull())
                    groupText = missing = "版面未就緒";
                else
                {
                    group = world.GetLayoutInstance(InstanceType.SharedGroup, groupId);
                    if (group.IsNull())
                    {
                        groupText = "找不到";
                        missing = "場地組找不到";
                    }
                    else if (group.Layout.Ptr != active.Ptr)
                    {
                        groupText = $"不屬於目前版面（位址 0x{group.Ptr.Hex()}）";
                        missing = "場地組不屬於目前版面";
                        group = default;
                    }
                    else
                        groupText = $"位址 0x{group.Ptr.Hex()}、IsActive {group.IsActive}、{TimelineSlotText(group.Ptr)}";
                }

                var cage = _cages[cell];
                var boundPtr = IntPtr.Zero;
                string cageText;
                if (cage == null)
                    cageText = "沒有 EObj";
                else if (!cage.IsAlive)
                    cageText = "EObj 已失效";
                else
                {
                    var native = cage.Native;
                    var eobj = cage.Address.As<NativeEventObject>();
                    boundPtr = cage.Address.ReadPtr(BoundSharedGroupOffset);
                    cageText = $"EObj 0x{cage.Id:X8}、槽位 {cage.Identity.Slot}、客戶端版面編號 0x{native.LayoutId.Get():X}（應為 0x{PrisonCageLayouts[cell]:X}）、" +
                        $"GimmickId 0x{native.GimmickId.Get():X}、綁定場地組 0x{boundPtr.Hex()}（{BoundGroupLoadedText(boundPtr)}）、" +
                        $"ExportedSG 0x{eobj.ExportedSGRowPtr.Get().Hex()}、" +
                        $"SharedTimelineState 0x{eobj.SharedTimelineState.Get():X}、SharedGroupState 0x{eobj.Arg.Get():X}";
                }

                var bound = boundPtr != IntPtr.Zero && !group.IsNull() && boundPtr == group.Ptr;
                var match = cage == null || !cage.IsAlive ? "沒有 EObj"
                    : missing ?? (boundPtr == IntPtr.Zero ? "沒有綁定" : bound ? "一致" : "不一致");
                return (bound, $"{name}格：{cageText}／場地組 0x{groupId:X}：{groupText}；綁定：{match}", false);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                return (false, $"{name}格：讀取失敗（{error.Message}）", true);
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，審查修正）：EObj 綁定的場地組載入了沒有。只讀記憶體：場地組的子物件清單（Instances）不是空的就算載入
        /// （判斷同 SharedGroupTimelineReader.FindLoadedGroup）。原本呼叫原生的 GameObject.IsSharedGroupLoaded，但這個函式在本分支從沒用過，
        /// 呼叫目標也沒有和繁中服衛月附帶的 ClientStructs 核對過（那份的 GameObject 沒有這個方法），萬一對應到別的函式可能讓遊戲當掉，所以拿掉；
        /// 「有沒有綁定」由 GameObject+0x108 的比對回答。
        /// </summary>
        private static string BoundGroupLoadedText(IntPtr boundPtr)
        {
            if (boundPtr == IntPtr.Zero)
                return "無";
            try
            {
                return boundPtr.As<SharedGroupInstance>().Instances.Instances.Get().IsEmpty ? "子物件未載入" : "子物件已載入";
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                return $"子物件讀取失敗：{error.Message}";
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，審查修正）：場地組 TimelineIndices（16 格）裡有時間軸的槽位，寫成遮罩（只讀記憶體，診斷用）。
        /// 019D 第二個參數的位元不在這個遮罩裡，就表示那個位元沒有對應的時間軸（遮罩不對）。
        /// </summary>
        private static string TimelineSlotText(IntPtr groupPtr)
        {
            try
            {
                var indices = groupPtr.As<SharedGroupInstance>().TimelineIndices.Get();
                var slots = 0;
                for (var bit = 0; bit < indices.Length; bit++)
                    if (indices[bit] != 0)
                        slots |= 1 << bit;
                return $"有時間軸的槽位 0x{slots:X}";
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                return $"時間軸槽位讀取失敗（{error.Message}）";
            }
        }

        /// <summary>
        /// 〔遊戲資料〕和籠子同一個圖層（planmap.lgb LVD_gimmick_01）的場地中心特效場地組 0x7D13FB（sgvf_d2az_b1745.sgb），作用未查證〔推論：可能和時間牢獄的演出有關〕；
        /// 綁定檢查時順便記下它的播放狀態（只讀記憶體）。
        /// </summary>
        private void LogCenterEffectPlayback(string when)
        {
            try
            {
                var environment = _host.EnvironmentService;
                var playback = environment != null && environment.TryReadCurrent(out var shown)
                    ? environment.ReadSceneAnimationPlayback(shown, new (int?, uint)[] { (null, PrisonCenterEffectGroup) })
                    : null;
                var state = playback == null ? null : playback[0];
                _host.LogVerbose(state.HasValue
                    ? $"[籠子] {when}：場地中心的特效場地組 0x{PrisonCenterEffectGroup:X} 播放中 {MaskText(state.Value.Playing)}、最近啟動 {MaskText(state.Value.LastStarted)}。"
                    : $"[籠子] {when}：場地中心的特效場地組 0x{PrisonCenterEffectGroup:X} 讀不到播放狀態（沒有載入）。");
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                // 審查修正（2026-12-19）：讀取失敗改記警告（每輪一次）。
                WarnCage("center", $"[籠子] {when}：讀取場地中心特效場地組的播放狀態失敗（{error.Message}）。");
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：籠子出現時，場地組存在但沒有啟用（ILayoutInstance.IsActive 為 false）就啟用〔推論〕；
        /// active 為 false 時（打倒首領、籠子回到待機）只關閉出現時由本預設啟用的場地組。
        /// 找法同 ZoneService.Spawn.cs 的出生圈（依版面編號找、屬於目前版面才動），在 RunInFrame 裡做；有改的格子記日誌，失敗只記警告。
        /// </summary>
        private void SetCageGroupsActive(bool active)
        {
            var connection = GameInterop.Connection;
            if (connection == null || !active && !_cageActivated.Any(activated => activated))
                return;
            var changed = new List<int>();
            try
            {
                connection.RunInFrame(() =>
                {
                    if (LayoutWorld.InstancePtrPtr == IntPtr.Zero)
                        return;
                    var world = LayoutWorld.Instance();
                    var layout = world.IsNull() ? default : world.ActiveLayout;
                    if (layout.IsNull())
                        return;
                    for (var cell = 0; cell < PrisonCageGroups.Length; cell++)
                    {
                        if (!active && !_cageActivated[cell])
                            continue;
                        var group = world.GetLayoutInstance(InstanceType.SharedGroup, PrisonCageGroups[cell]);
                        if (group.IsNull() || group.Layout.Ptr != layout.Ptr || group.IsActive == active)
                            continue;
                        group.SetActive(active);
                        changed.Add(cell);
                    }
                });
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"[籠子] {(active ? "啟用" : "關閉")}場地組失敗（{error.Message}）。");
            }
            foreach (var cell in changed)
                _cageActivated[cell] = active;
            if (changed.Count == 0)
                return;
            var names = string.Join("、", changed.Select(cell => $"{PrisonCellNames[cell]}格 0x{PrisonCageGroups[cell]:X}"));
            _host.LogVerbose(active
                ? $"[籠子] 場地組原本沒有啟用，已啟用：{names}。"
                : $"[籠子] 籠子回到待機，關閉出現時啟用的場地組：{names}。");
        }

        private void ActivateCageGroups() => SetCageGroupsActive(true);

        /// <summary>每輪開始與停止時清掉籠子的綁定、019D 沒有效果、啟用與警告紀錄；舊的綁定檢查與播放檢查不再寫入。</summary>
        private void ResetCageState()
        {
            _cageRound++;
            Array.Clear(_cageBound, 0, _cageBound.Length);
            Array.Clear(_cage019DIneffective, 0, _cage019DIneffective.Length);
            Array.Clear(_cageActivated, 0, _cageActivated.Length);
            lock (_cageWarned)
                _cageWarned.Clear();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報打倒首領後已經被關的人一直凍著；使用者選「籠子回到待機並解除凍結」）〔自訂〕：
        /// 依輸出扣血時在時間切前打倒首領，移除所有人的時間停止（875）與 808（<see cref="PrisonFreezeStatuses"/>；〔遊戲資料〕875 鎖移動、技能與操作，
        /// 移除後移動限制跟著解除，做法同「擊倒解除」）；籠子還原成出現前的待機狀態 (1, 2)，走和平常一樣的路（<see cref="CageStates"/>），
        /// 出現時由本預設啟用的場地組再關閉。實戰打倒之後的演出沒有資料（〔FF Logs〕通關紀錄在打倒那一刻就結束）。示範模式下替身一樣解除。
        /// 「照記錄」時血量不會歸零，不會走到這裡。
        /// </summary>
        private void ReleasePrison()
        {
            var released = new List<int>();
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                try
                {
                    if (Member(slot).IsActive && Member(slot).Entity.HasStatus(StatusId.時間停止_875))
                        released.Add(slot);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogWarning($"{Roles[slot]} 讀取時間停止失敗：{error.Message}");
                }
                // 同「擊倒解除」不管身上有沒有都移除；本機角色的移動限制函式沒有定位時可能失敗，只記警告。
                foreach (var status in PrisonFreezeStatuses)
                {
                    try
                    {
                        ClearStatus(slot, (StatusId)status);
                    }
                    catch (Exception error) when (!(error is SimMechanicFailedException))
                    {
                        _host.LogWarning($"{Roles[slot]} 移除狀態 {status:X} 失敗：{error.Message}");
                    }
                }
            }
            if (released.Count > 0)
                Echo($"時間牢獄：首領已打倒，解除 {string.Join("、", released.Select(slot => Roles[slot]))} 的時間停止。");
            // 籠子還沒出現（時空干涉結算前打倒）時已經是待機，不用還原。
            if (Now < PrisonCagesShowAt)
                return;
            CageStates(AllCageCells, CageIdleState, CageIdleMask);
            SetCageGroupsActive(false);
        }

        /// <summary>
        /// 〔記錄檔〕格子凍結站在上面的人：時間停止（875）＋808 狀態，都是 9999 秒（同 <see cref="PrisonFreezeStatuses"/>，打倒首領時由
        /// <see cref="ReleasePrison"/> 移除）。
        /// </summary>
        private void FreezeCell(int cell, ushort param)
        {
            // 繁中服分支（2026-12-19，使用者回報打倒首領後還有人被凍住）：首領已被打倒時不再凍結任何人，空格也不判無期監禁
            // （打倒後的節點已經由 Guard 擋住，這裡是保險）。原本只有空格的分支有這個檢查。
            if (_health != null && _health.Zeroed)
                return;
            var position = PrisonCells[cell];
            var inside = AliveSlots.Where(slot => Vector2.Distance(Member(slot).JudgementPosition, position) <= PrisonCellRadius)
                .OrderBy(slot => Vector2.Distance(Member(slot).JudgementPosition, position)).ToArray();
            if (inside.Length == 0)
            {
                // 牢籠落下時範圍內沒有人 → 無期監禁，全員團滅〔攻略：灰機、MR、CGW〕。
                // 繁中服分支（2026-12-19，稽核）：原本空格不處理，要等時間牢獄讀完才全滅。
                var owner = cell < PrisonOrder.Length ? PrisonOrder[cell] : -1;
                var offenders = owner >= 0 ? new[] { owner } : Array.Empty<int>();
                Report(MechanicError.Rule("無期監禁", offenders, $"時間牢獄的{PrisonCellNames[cell]}格落下時沒有人在裡面。").WithAttribution(offenders));
                EnrageWipe("無期監禁", $"時間牢獄的{PrisonCellNames[cell]}格沒有人。");
                return;
            }
            // 繁中服分支（2026-12-19，審查修正）：狀態編號改用 PrisonFreezeStatuses（[0]＝時間停止 875、[1]＝808 帶參數），
            // 和打倒首領時解除凍結（ReleasePrison）用同一份，以後只改一邊也不會漏解。
            SafeStatus(inside[0], (StatusId)PrisonFreezeStatuses[0], 9999, null);
            SafeStatus(inside[0], (StatusId)PrisonFreezeStatuses[1], 9999, null, param);
        }

        // ── 判定：分種類的受傷加重（繁中服分支）──
        //
        // 規則 2 的例外，有證據〔記錄檔〕：β的連帶神判給的物理受傷加重（10.96 秒）還在時，同一批人被個體斷罪（魔法）打到沒有陣亡
        // （829.52，只剩物理受傷加重）；α的重罰神判（魔法）打到身上有連帶給的魔法受傷加重的人就陣亡（733.59 → 736.22）。
        // 所以這裡分種類判斷：魔法的機制看魔法受傷加重、物理的看物理受傷加重（受傷加重 0x1BC 兩種都算）。
        // 基底 TeaPreset 的 Stack／Spread／PunishHit 不分種類，P4 的分攤、分散、單體都改用下面的做法；要躲的範圍（十字、爆炸、月環）照基底直接陣亡。

        private enum HitKind
        {
            Magic,
            Physical,
        }

        private bool HasTypedVulnerability(int slot, HitKind kind)
            => IsAlive(slot) && (Member(slot).Entity.HasStatus(StatusId.受傷加重)
                || Member(slot).Entity.HasStatus(kind == HitKind.Magic ? StatusId.魔法受傷加重 : StatusId.物理受傷加重));

        private static string KindName(HitKind kind) => kind == HitKind.Magic ? "魔法受傷加重" : "物理受傷加重";

        /// <summary>
        /// 繁中服分支（2026-12-19）：首領傷害的單體命中組（重罰神判、誅罰、正義之躍：只扣 slots 裡的人，各自單吃），交給 ApplyHits。
        /// 招式不在 TeaP4Data.IncomingAbilities 裡、或 slots 沒有人時是空的。
        /// </summary>
        private static IReadOnlyList<IncomingHitGroup> SingleIncoming(ActionId action, params int[] slots)
            => IncomingGroups(new[] { ((uint)action, slots, false) });

        /// <summary>
        /// 一個以隊員為中心的範圍（分散、分攤）。
        /// 繁中服分支（2026-12-20，審查修正）：判定規則（招式、可以被打到的人、最少人數、一人吃／少人致死、是否分攤）搬到 TeaP4Data.ZoneRule，
        /// 由 TeaP4Data.ResolveZoneHits 判定（純函式，單元測試直接測）；這裡留演出、失誤訊息與應該在裡面的人。
        /// </summary>
        private sealed class Zone
        {
            internal AreaCheck Area;
            internal ZoneRule Rule;
            internal int Owner => Rule.Owner;
            /// <summary>不該被打到的人被打到時的訊息；null 用「被{名稱}打到。」。</summary>
            internal string WrongReason;
            /// <summary>分攤應該在裡面的人（人數不足時回報沒進來的人）。</summary>
            internal int[] Expected = new int[0];
            /// <summary>只有中心的人自己吃時發動的懲罰全場技能（群體斷罪→逃逸之罪，TeaP4Data.StackRule）；null 為沒有。</summary>
            internal ActionId? SoloPenalty => Rule.SoloPenalty ? ActionId.逃逸之罪 : (ActionId?)null;
        }

        private Zone SpreadZone(string name, ActionId action, int owner, float radius)
        {
            var area = new AreaCheck(name, ActionArea.Circle(radius), centerSlot: owner) { FailureSeverity = MechanicFailureSeverity.Warning };
            area.Visual = result => Scene.TargetEffect(action, owner, result.HitActors);
            return new Zone
            {
                Area = area,
                Rule = SpreadRule((uint)action, owner),
                WrongReason = $"被 {Roles[owner]} 的{name}打到。",
            };
        }

        private Zone StackZone(string name, ActionId action, int owner, float radius, int minimum, int[] expected, Action<CheckResult> visual = null)
        {
            var area = new AreaCheck(name, ActionArea.Circle(radius), centerSlot: owner) { FailureSeverity = MechanicFailureSeverity.Warning };
            area.Visual = visual ?? (result => Scene.TargetEffect(action, owner, result.HitActors));
            // 繁中服分支（2026-12-18，使用者決定照攻略）：〔攻略：灰機〕群體斷罪只有一人吃時發動逃逸之罪（全場＋傷害降低），那個人陣亡；
            // 連帶神判一人吃、株連少任何一人吃，吃到的人陣亡（2026-12-19，稽核）。規則與理由在 TeaP4Data.StackRule（2026-12-20 搬過去）。
            return new Zone { Area = area, Rule = StackRule((uint)action, owner, minimum), Expected = expected };
        }

        /// <summary>同一刻結算的一組範圍：先全部判定、播放演出，再一次處理命中（同時被兩個範圍打到也算失誤）。</summary>
        private void RunZones(string name, HitKind kind, SimActor source, (StatusId Status, float Seconds)[] statuses, IReadOnlyList<Zone> zones)
        {
            var live = zones.Where(zone => zone.Owner >= 0 && zone.Owner < PartySize).ToArray();
            if (live.Length == 0)
                return;
            var group = new CheckGroup(live.Select(zone => (SimCheck)zone.Area)) { Name = name };
            group.Resolved = result => ResolveZones(name, kind, source, statuses, live, result);
            Run(group);
        }

        private void ResolveZones(string name, HitKind kind, SimActor source, (StatusId Status, float Seconds)[] statuses, Zone[] zones,
            CheckResult result)
        {
            // 繁中服分支（2026-12-20，審查修正）：誰失誤、誰陣亡、首領傷害的命中組由 TeaP4Data.ResolveZoneHits 判定（純函式，單元測試用情境直接測）；
            // 這裡組訊息、回報沒進分攤的人。判定的順序、訊息與回報的順序同原本。
            var participants = new int[zones.Length][];
            for (var i = 0; i < zones.Length && i < result.Children.Count; i++)
                if (!result.Children[i].Skipped)
                    participants[i] = result.Children[i].Participants.Select(member => member.Slot).ToArray();
            var outcome = ResolveZoneHits(zones.Select(zone => zone.Rule).ToArray(), participants);
            foreach (var index in outcome.ShortZones)
            {
                var zone = zones[index];
                var absent = zone.Expected.Where(IsAlive).Except(participants[index]).ToArray();
                if (absent.Length != 0)
                    Report(MechanicError.Rule(name, absent, $"沒有進 {Roles[zone.Owner]} 的分攤。").WithAttribution(absent));
            }
            var wrong = outcome.Wrong.ToDictionary(pair => pair.Key, pair => ZoneFaultText(name, zones, participants, pair.Value));
            var lethal = outcome.Lethal.ToDictionary(pair => pair.Key, pair => ZoneFaultText(name, zones, participants, pair.Value));
            // 逃逸之罪和群體斷罪同時結算〔推論〕：只有結算前就有魔法受傷加重的人會被逃逸之罪打死。
            var vulnerableBefore = new HashSet<int>(AliveSlots.Where(slot => HasTypedVulnerability(slot, HitKind.Magic)));
            ApplyHits(name, kind, source, statuses, outcome.Hit, wrong, lethal, outcome.Incoming);
            foreach (var penalty in outcome.PenaltyZones.Select(index => zones[index].SoloPenalty.Value))
            {
                var everyone = AliveSlots.ToArray();
                if (source != null)
                    source.ExecuteActionEffect(penalty, source, null, everyone.Select(Member));
                // 逃逸之罪當作魔法傷害〔推論：群體斷罪附加的是魔法受傷加重〕：只看魔法受傷加重與受傷加重。
                PenaltyRaidwide(everyone, source, slot => vulnerableBefore.Contains(slot));
            }
        }

        /// <summary>範圍判定的失誤訊息（TeaP4Data.ZoneFault → 原本 ResolveZones 的文字）。</summary>
        private string ZoneFaultText(string name, Zone[] zones, int[][] participants, (ZoneFault Fault, int Zone) fault)
        {
            if (fault.Fault == ZoneFault.Double)
                return $"同時被兩個{name}打到。";
            var zone = zones[fault.Zone];
            var count = participants[fault.Zone].Length;
            switch (fault.Fault)
            {
                case ZoneFault.NotAllowed:
                    return zone.WrongReason ?? $"被{name}打到。";
                case ZoneFault.Solo:
                    // 一人吃：那個人陣亡（規則 3）〔推論：灰機寫分攤共約 8.5 萬，一人吃遠超過血量〕，另外發動懲罰全場技能〔攻略：灰機〕。
                    return $"{Roles[zone.Owner]} 的{name}只有一人吃（需要 {zone.Rule.Minimum} 人），發動{zone.SoloPenalty}（全場傷害＋傷害降低）。";
                case ZoneFault.TooFew:
                    return $"{Roles[zone.Owner]} 的{name}只有 {count} 人吃（需要 {zone.Rule.Minimum} 人），傷害遠超過血量。";
                default:
                    return $"{Roles[zone.Owner]} 的{name}人數不足：需要至少 {zone.Rule.Minimum} 人，實際 {count} 人。";
            }
        }

        /// <summary>
        /// 處理一次命中：lethal 裡的人直接陣亡（規則 3）；身上已有同種受傷加重的人陣亡（規則 2）；wrong 裡的人第一次被打到，
        /// 附加同種受傷加重（至少 10 秒）與傷害降低。其他被打到的人附加這個技能本來的狀態（〔記錄檔〕各技能附加的受傷加重）。
        /// 關閉「失誤致死」時照原作者的行為：致命的中斷模擬，非致命的只提示。
        /// 繁中服分支（2026-12-19）：incoming 是首領傷害的命中組（TeaP4Data.IncomingGroups、<see cref="SingleIncoming"/>），勾選首領傷害時
        /// 判定完、附加狀態前交給 JudgeHits 扣血：處理成功的人扣，wrong、lethal 裡的人照處罰不扣，這一下陣亡的人不扣但算分攤人數
        /// （繁中服分支，2026-12-20，最終審查修正：同 P2、P3 的 JudgeHits；見 TeaP4Data.IncomingTakes、TakesIncoming）。
        /// 沒勾選或 incoming 是 null 時不做事，行為不變。
        /// </summary>
        private void ApplyHits(string name, HitKind kind, SimActor source, (StatusId Status, float Seconds)[] statuses,
            IEnumerable<int> hit, IDictionary<int, string> wrong, IDictionary<int, string> lethal, IReadOnlyList<IncomingHitGroup> incoming = null)
        {
            var slots = hit.Distinct().Where(IsAlive).ToArray();
            var deaths = new List<int>();
            var punished = new List<int>();
            foreach (var slot in slots)
            {
                if (lethal.TryGetValue(slot, out var fatal))
                {
                    Report(MechanicError.Rule(name, new[] { slot }, fatal).WithAttribution(new[] { slot }));
                    deaths.Add(slot);
                    continue;
                }
                wrong.TryGetValue(slot, out var mistake);
                if (HasTypedVulnerability(slot, kind))
                {
                    Report(MechanicError.Rule(name, new[] { slot }, (mistake ?? string.Empty) + $"身上還有{KindName(kind)}又被打中。")
                        .WithAttribution(new[] { slot }));
                    deaths.Add(slot);
                    continue;
                }
                if (mistake != null)
                {
                    Report(MechanicError.Rule(name, new[] { slot }, mistake).WithAttribution(new[] { slot }));
                    punished.Add(slot);
                }
            }
            if (!DeathOnFailure && deaths.Count != 0)
                throw new SimMechanicFailedException(name, "有人受到致命傷害。", alreadyReported: true);

            // 繁中服分支（2026-12-19）：首領傷害（實驗性），沒勾選時不做事。附加狀態前扣（這一招自己給的狀態不影響這一招的傷害，同 JudgeHits）。
            // 繁中服分支（2026-12-20，審查修正）：每一組要扣誰、分攤算幾人由 TeaP4Data.IncomingTakes 決定（純函式），結果同原本。
            if (incoming != null && IncomingActive)
            {
                var mistaken = new HashSet<int>(wrong.Keys.Concat(lethal.Keys));
                foreach (var take in IncomingTakes(incoming, mistaken, deaths, IsAlive))
                    JudgeHits(take.Sharers, slot => true, slot => take.Takers.Contains(slot), null, (ActionId)take.Id, source, take.Shared);
            }

            var vulnerability = kind == HitKind.Magic ? StatusId.魔法受傷加重 : StatusId.物理受傷加重;
            foreach (var slot in slots.Except(deaths))
            {
                foreach (var (status, seconds) in statuses)
                    Status(slot, status, seconds, source);
                if (!DeathOnFailure || !punished.Contains(slot))
                    continue;
                var natural = statuses.Where(entry => entry.Status == vulnerability).Select(entry => entry.Seconds).DefaultIfEmpty(0).Max();
                Status(slot, vulnerability, Math.Max(PunishVulnerabilitySeconds, natural), source);
                ApplyDamageDown(new[] { slot }, source);
            }
            Kill(deaths);
        }
    }
}
