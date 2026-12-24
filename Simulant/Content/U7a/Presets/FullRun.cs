using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-12，依使用者要求）：把 P1 到 P5 五個「完整」預設接成一場。
    //
    // 做法：P1 和單獨執行「P1 完整」時一樣，在開場就準備好；P2 之後的階段各有自己的首領與場地，
    // 所以在上一個階段結束時才清場、切換場地（場地效果、天氣、音樂取自 Scene 裡各階段的 PhaseData）、
    // 生成該階段的首領，再照該階段單獨執行時的順序開場（U7aPreset.EmbedPhase）。
    // 每個階段的長度由各「完整」預設自己提供（EmbedDuration）。
    //
    // 階段轉換是簡化的演出：上一個階段的首領無法選中或倒下 → 清場 → 間隔 → 場地與音樂切換、下一個階段開始
    // （下一個階段的首領何時出現、何時可以選中，由該階段的「完整」預設自己安排）。
    // 間隔（各「完整」預設的 EmbedNextPhaseAt），2026-12-12 用一份公開通關紀錄（FF Logs）校正：
    //   P1→P2 首領血量歸零後 0.17 秒切換場地；P2→P3 永久冰晶消失後 11.26 秒融合；P3→P4 融合後 181.05 秒希瓦可以選中；
    //   P4→P5 兩位首領無法選中後 77.1 秒潘多拉可以選中——這段是過場動畫，動畫沒有製作，但照紀錄留出時間（2026-12-13 使用者要求）。
    //   2026-12-13 用兩份 FF Logs 檢查各階段首領可以選中與無法選中的時刻，見各「完整」預設；串接時下一個階段的首領生成後先隱藏、不可選中（U7aPreset.EmbedPhase）。
    //   P1→P2 實際上要等下一個階段的首領生成（約 1 秒），會比紀錄晚一點。
    // 實戰轉場時首領的動作、台詞與鏡頭沒有資料，都沒有製作。〔自訂〕換階段時模擬隊員復活。
    // （2026-12-15 起轉場有演出與臺詞，見 PlayP4ToP5、TransitionData；只看轉場用「工具：轉場演出測試」，FullRun.TransitionTest.cs。）
    // 繁中服分支（2026-12-15，使用者要求轉場測試）：改成 partial、不再 sealed，讓「工具：轉場演出測試」（FullRun.TransitionTest.cs）沿用這裡的轉場。
    [PhaseSelectionOrder(5.95)]
    internal partial class 全程 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        public override PhaseData Phase => Scene.P1;
        public override string Name => "P1～P5 全程";
        public override string Author => "Claude（串接各階段的完整預設）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 17);
        public override string Description => "繁中版新增，沒有實戰記錄檔可對照，也還沒有在遊戲裡完整跑過。\n\n" +
            "從 P1 開怪一路演到 P5 過本，全長約 17 分鐘。各階段的內容與「P1 完整」到「P5 完整」相同，" +
            "並沿用你在那五個預設單獨練習時選的其他選項（例如 P1 首領血量歸零時間）。\n\n" +
            "「起始階段」選 P2～P5 時，略過前面的階段，直接從那個階段的開頭一路打到 P5 過本；" +
            "選這個預設時載入的仍是 P1 的場地，開始模擬後才換成該階段的。\n\n" +
            "和實戰不同的地方：\n" +
            "· 不計算首領血量：P1 在「P1 完整」設定的歸零時間結束（早於 150 秒時改用預設的 158 秒），P2 到 P4 照那份紀錄的時間換下一個階段（P3、P4 是打倒首領的時間）。\n" +
            "· 階段轉換是簡化的：上一個階段的首領消失，隔幾秒切換場地與音樂，下一個階段的首領出現。" +
            "P1→P2、P2→P3、P3→P4 的間隔照一份公開通關紀錄；P4→P5 照紀錄留約 77 秒（實戰是過場動畫，遊戲檔案裡沒有；改在場上演：兩位首領化成光球、潘多拉出現，期間播轉場臺詞，可選鏡頭演出）。轉場時下一個階段的首領先隱藏、不可選中，到該階段開始才出現。\n" +
            "· 換階段時，陣亡的模擬隊員會復活（可取消勾選）。你自己陣亡的話不會復活，模擬仍會繼續。\n" +
            "· 勾選「依輸出扣血」時，各階段的首領照那份紀錄扣血，你要打出自己那個位置的份；P1、P4、P5 在首領被打倒時轉場，" +
            "P1 狂暴、P2 永久冰晶時間切、P3 記憶終結時首領高於 20%、P4／P5 狂暴讀完還沒打倒都會全滅。\n\n" +
            "開場倒數使用這裡的設定。\n\n" +
            "機制設定與各階段、單一機制同步。在這裡就能直接修改，各預設的職能與開場倒數分開保存。\n\n" +
            "建議先分別跑過各階段的「完整」預設，確認沒有問題再用這個。";

        // 繁中服分支（2026-12-15）：用到時才建立，轉場測試（子類別）用自己的選項時不必建立全程的選項。
        public override List<SimOptionBase> Options => _options ?? (_options = BuildOptions());
        private List<SimOptionBase> _options;

        private static List<SimOptionBase> BuildOptions()
        {
            var options = new List<SimOptionBase>
            {
            Role8Option(),
            // 繁中服分支（2026-12-17，使用者要求）：從指定的階段開始，一路打到過本。
            new ComboBoxOption<FruStartPhase>(nameof(StartPhase), "起始階段", FruStartPhase.P1, new Map<FruStartPhase>
            {
                [FruStartPhase.P1] = "P1（從頭開始）",
                [FruStartPhase.P2] = "P2 → 過本",
                [FruStartPhase.P3] = "P3 → 過本",
                [FruStartPhase.P4] = "P4 → 過本",
                [FruStartPhase.P5] = "P5 → 過本"
            }, "從哪個階段的開頭開始，之後一路打到 P5 過本。\n" +
               "選 P2～P5 時，開場和單獨練該階段的「完整」預設相同（首領滿血、全員滿血），不播前一個階段的轉場。"),
            DamageOption(),
            FoodOption(),
            // 繁中服分支（2026-12-15）：首領傷害（實驗性）。各階段由 EmbedPhase 執行自己的 BeforeMainTimeline，
            // 其中的 StartIncoming(n) 依序換階段；狀態放在這個最上層的預設上（_root）。
            IncomingOption(),
            // 開場倒數：和「P1 完整」相同的秒數選項。
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。仿生石在遊戲視窗上方顯示本機倒數，保留聊天提示與音效。"),
            new CheckBoxOption(nameof(ReviveBetweenPhases), "換階段時復活陣亡的模擬隊員", true,
                "實戰沒有這回事；勾選是為了讓後面的階段仍有完整的八人可以練習。"),
            // 繁中服分支（2026-12-15，使用者要求方案 B）：P4→P5 的鏡頭演出會直接寫遊戲記憶體，做成可以關掉的選項。
            new CheckBoxOption(nameof(TransitionCamera), "P4→P5 鏡頭演出（實驗性）", true,
                "P4→P5 的對話期間照過場的分鏡運鏡：特寫兩位首領、俯瞰光球繞場、潘多拉由腳到臉的特寫等，" +
                "結束前轉回原本的距離與視角、面向潘多拉。遊戲鏡頭只能繞著自己的角色轉，所以每個鏡頭都是從自己背後看過去。" +
                "會直接修改遊戲鏡頭的角度、距離與視角；鏡頭轉錯方向、畫面異常或遊戲不穩時請取消勾選。")
            };
            options.AddRange(StrategyOptions());
            return options;
        }

        // ── 攻略方式（繁中服分支 2026-12-12，使用者要求）──
        // 下面的選項複製自各機制預設（選項內容、預設值與說明相同），只換屬性名稱與標籤。
        // 原始欄位名稱用於舊重播。介面由 MechanicOptions 統一建立，不再鎖定單一機制的選擇。
        private static IEnumerable<SimOptionBase> StrategyOptions()
        {
            var mode = new ComboBoxOption<FruStrategyMode>(nameof(StrategyMode), "攻略方式", FruStrategyMode.Custom,
                new Map<FruStrategyMode> { [FruStrategyMode.Tc] = "繁中打法", [FruStrategyMode.Custom] = "同步設定" });

            var p13 = new P13罪壤断().Options;
            var p21 = new P21钻石星尘().Options;
            var p22 = new P22镜中奇遇().Options;
            var p23 = new P23光之失控().Options;
            var p31 = new P31时间压缩绝().Options;
            var p32 = new P32启示().Options;
            var p41 = new P41光与暗的龙诗().Options;
            var p42 = new P42时间结晶().Options;
            var p52 = new P52复乐园().Options;
            var p53 = new P53星灵之剑().Options;

            return new[]
            {
                mode,
                Copy(new P10旋风破().Options, "FirstPowderMark", nameof(P1FirstPowderMark), "P1 第一次連鎖爆印銘刻（暴風破後）"),
                Copy(new P15踩塔().Options, "SecondPowderMark", nameof(P1SecondPowderMark), "P1 第二次連鎖爆印銘刻（踩塔前）"),
                Copy(p13, "SouthQueue", nameof(P1SouthQueue), "P1 罪壤斷：南邊排隊"),
                Copy(p13, "EastWest", nameof(P1EastWest), "P1 罪壤斷：東西分組（南邊排隊時不使用）"),
                Copy(new P20四剑斩().Options, "Handling", nameof(P2SlapHandling), "P2 四劍斬：處理方式"),
                Copy(p21, "JpStyle", nameof(P2JpStyle), "P2 鑽石星塵與鏡中奇遇：日野打法"),
                Copy(p21, "JpBothCounterclockwise", nameof(P2BothCounterclockwise), "P2 鑽石星塵：雙逆（不勾為單逆）"),
                Copy(p22, "RedAssignment", nameof(P2RedAssignment), "P2 鏡中奇遇：第二次紅鏡子分配"),
                Copy(p23, "Strategy", nameof(P2LightRampant), "P2 光之暴走：解法"),
                Copy(p31, "Solution", nameof(P3Relativity), "P3 時間壓縮：解法"),
                // 繁中服分支（2026-12-13）：沒有依據固定哪一種，繁中打法下也可以選。
                Copy(p31, "SideRule", nameof(P3RelativitySide), "P3 時間壓縮：左右分配"),
                Copy(p32, "Solution", nameof(P3Apocalypse), "P3 啟示：分組及優先順序"),
                Copy(p32, "SwapMeleeSpread", nameof(P3SwapMelee), "P3 啟示：同組內圈左右互換"),
                Copy(p32, "SwapRangedSpread", nameof(P3SwapRanged), "P3 啟示：同組外圈左右互換"),
                Copy(p32, "HalfReference", nameof(P3HalfReference), "P3 啟示：劃分半場的方式"),
                Copy(p32, "Half", nameof(P3Half), "P3 啟示：半場分界線"),
                Copy(p32, "BaitTank", nameof(P3BaitTank), "P3 啟示：死刑跳躍引導"),
                // 繁中服分支（2026-12-18，使用者要求）：繁中打法下也可以選。
                Copy(p32, "DanceInvulnerable", nameof(P3DanceInvulnerable), "P3 啟示：至黑之舞引導坦克開無敵"),
                Copy(p41, "Solution", nameof(P4Darklit), "P4 光與暗的龍詩：解法"),
                Copy(p41, "HourglassSwap", nameof(P4HourglassSwap), "P4 光與暗的龍詩：沙漏換位"),
                Copy(p41, "SquareSwap", nameof(P4SquareSwap), "P4 光與暗的龍詩：方形換位"),
                Copy(p41, "TankBait", nameof(P4TankBait), "P4 光與暗的龍詩：死刑跳躍引導"),
                Copy(p41, "WaterSwap", nameof(P4WaterSwap), "P4 光與暗的龍詩：暗水換位時機"),
                Copy(p42, "Solution", nameof(P4Crystal), "P4 時間結晶：解法"),
                Copy(p42, "RedPriority", nameof(P4RedPriority), "P4 時間結晶：紅組優先順序"),
                Copy(p42, "SelfMark", nameof(P4SelfMark), "P4 時間結晶：自標"),
                Copy(p42, "AkhMornGroups", nameof(P4AkhMorn), "P4 死亡輪迴（四連）分組"),
                Copy(p52, "TowerRule", nameof(P5TowerRule), "P5 復樂園：踩塔分配方式"),
                Copy(p52, "TowerGroups", nameof(P5TowerGroups), "P5 復樂園：踩塔者順序"),
                Copy(p52, "Wait", nameof(P5Wait), "P5 復樂園：首塔前 DPS 等待位置"),
                Copy(p53, "Order", nameof(P5PolarizingOrder), "P5 星靈之劍：擋槍職能順序")
            };
        }

        private static SimOptionBase Copy(IEnumerable<SimOptionBase> source, string name, string property, string label)
            => source.First(option => option.PropertyName == name).CloneAs(property, label);

        [SimOption(IsOptional = true)] public FruStrategyMode StrategyMode { get; set; }
        [SimOption(IsOptional = true)] public PowderMarkHandling P1FirstPowderMark { get; set; }
        [SimOption(IsOptional = true)] public PowderMarkHandling P1SecondPowderMark { get; set; }

        /// <summary>
        /// 舊版（tc.6）的「P1 連鎖爆印銘刻：讀條中換 T」勾選，只供舊重播檔還原（繁中服分支，模擬重播）：兩次爆印都設成同一個值。
        /// 沒有 SimOption 標記，不會出現在介面，也不會被新的紀錄記下。
        /// </summary>
        [ReplayLegacyOption]
        internal bool P1TankSwap
        {
            set
            {
                P1FirstPowderMark = PowderMarkData.FromLegacyTankSwap(value);
                P1SecondPowderMark = P1FirstPowderMark;
            }
        }
        [SimOption(IsOptional = true)] public bool P1SouthQueue { get; set; }
        [SimOption(IsOptional = true)] public bool P1EastWest { get; set; }
        [SimOption(IsOptional = true)] public QuadrupleSlapHandling P2SlapHandling { get; set; }
        [SimOption(IsOptional = true)] public bool P2JpStyle { get; set; }
        [SimOption(IsOptional = true)] public bool P2BothCounterclockwise { get; set; }
        [SimOption(IsOptional = true)] public RedMirrorAssignment P2RedAssignment { get; set; }
        [SimOption(IsOptional = true)] public LightRampantStrategy P2LightRampant { get; set; }
        [SimOption(IsOptional = true)] public RelativitySolution P3Relativity { get; set; }
        [SimOption(IsOptional = true)] public RelativitySideRule P3RelativitySide { get; set; }
        [SimOption(IsOptional = true)] public ApocalypseSolution P3Apocalypse { get; set; }
        [SimOption(IsOptional = true)] public bool P3SwapMelee { get; set; }
        [SimOption(IsOptional = true)] public bool P3SwapRanged { get; set; }
        [SimOption(IsOptional = true)] public ApocalypseReference P3HalfReference { get; set; }
        [SimOption(IsOptional = true)] public ApocalypseHalf P3Half { get; set; }
        [SimOption(IsOptional = true)] public Role8 P3BaitTank { get; set; } = Role8.MT;
        [SimOption(IsOptional = true)] public bool P3DanceInvulnerable { get; set; }
        [SimOption(IsOptional = true)] public DarklitSolution P4Darklit { get; set; }
        [SimOption(IsOptional = true)] public DiagonalSwap P4HourglassSwap { get; set; }
        [SimOption(IsOptional = true)] public SideSwap P4SquareSwap { get; set; }
        [SimOption(IsOptional = true)] public SomberDanceBait P4TankBait { get; set; }
        [SimOption(IsOptional = true)] public DarklitWaterSwap P4WaterSwap { get; set; }
        [SimOption(IsOptional = true)] public CrystalSolution P4Crystal { get; set; }
        [SimOption(IsOptional = true)] public string P4RedPriority { get; set; }
        [SimOption(IsOptional = true)] public bool P4SelfMark { get; set; }
        [SimOption(IsOptional = true)] public AkhMornSplit P4AkhMorn { get; set; }
        [SimOption(IsOptional = true)] public ParadiseTowerRule P5TowerRule { get; set; }
        [SimOption(IsOptional = true)] public ParadiseTowerGroups P5TowerGroups { get; set; }
        [SimOption(IsOptional = true)] public PolarizingOrder P5PolarizingOrder { get; set; }
        [SimOption(IsOptional = true)] public ParadiseWait P5Wait { get; set; }

        /// <summary>依「攻略方式」組出各階段用的打法；繁中打法時固定的項目不管介面上的值，一律用繁中打法。</summary>
        private FruStrategy BuildStrategy()
        {
            var strategy = new FruStrategy
            {
                FirstPowderMark = P1FirstPowderMark,
                SecondPowderMark = P1SecondPowderMark,
                SouthQueue = P1SouthQueue,
                EastWest = P1EastWest,
                SlapHandling = P2SlapHandling,
                JpStyle = P2JpStyle,
                JpBothCounterclockwise = P2BothCounterclockwise,
                RedAssignment = P2RedAssignment,
                LightRampant = P2LightRampant,
                Relativity = P3Relativity,
                RelativitySide = P3RelativitySide,
                Apocalypse = P3Apocalypse,
                SwapMeleeSpread = P3SwapMelee,
                SwapRangedSpread = P3SwapRanged,
                HalfReference = P3HalfReference,
                Half = P3Half,
                ApocalypseBaitTank = P3BaitTank,
                ApocalypseDanceInvulnerable = P3DanceInvulnerable,
                Darklit = P4Darklit,
                HourglassSwap = P4HourglassSwap,
                SquareSwap = P4SquareSwap,
                DarklitTankBait = P4TankBait,
                DarklitWaterSwap = P4WaterSwap,
                Crystal = P4Crystal,
                RedPriority = P4RedPriority,
                SelfMark = P4SelfMark,
                AkhMornGroups = P4AkhMorn,
                TowerRule = P5TowerRule,
                TowerGroups = P5TowerGroups,
                PolarizingOrder = P5PolarizingOrder,
                TowerWait = P5Wait
            };
            if (StrategyMode == FruStrategyMode.Tc)
                strategy.ApplyTc();
            _host.LogSim(StrategyMode == FruStrategyMode.Tc
                ? $"【全程】攻略方式：繁中打法（{(strategy.JpBothCounterclockwise ? "雙逆" : "單逆")}）。"
                : "【全程】攻略方式：自定義。");
            return strategy;
        }

        [SimOption(IsOptional = true)] public FruStartPhase StartPhase { get; set; }
        [SimOption(IsOptional = true)] public bool ReviveBetweenPhases { get; set; } = true;
        [SimOption(IsOptional = true)] public bool TransitionCamera { get; set; } = true;
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        // 下一個階段的實體在它的開場動作前這麼多秒開始生成（生成約需 1 秒）。
        private const double SpawnLead = 1.5;
        private const int MinimumP1KillTime = 150;
        private static readonly string[] PhaseNames = { "P2", "P3", "P4", "P5" };

        // 起始階段是 P1 時是 _p1，否則是 _startPreset（P2～P5 的「完整」預設），另一個是 null；轉場測試兩個都是 null。
        private P1完整 _p1;
        private U7aPreset _startPreset;
        private readonly List<U7aPreset> _started = new List<U7aPreset>();
        private PhaseData _environment;
        // 繁中服分支（2026-12-15）：模擬開始時的場地（全程是 P1；轉場測試是上一個階段），停止時天氣與音樂還原成它。
        private PhaseData _startEnvironment = Scene.P1;
        private int? _environmentWorld;

        protected override double OpeningLeadIn => _p1?.EmbedLeadIn ?? FullRunStart.LeadIn(Countdown);

        // 繁中服分支（2026-12-15）：首領傷害。隊員職業與血量由最上層的預設在建立小隊時決定，所以全程自己要覆寫（同「P1 完整」）；
        // 五個階段的職業與血量上限相同。沒勾選時回傳 null，行為不變。〔自訂〕
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingActive
            ? FruDamageData.SlotJob.Select(job => AutoRole.Fixed((Simulant.Game.FFCS.Client.Game.Character.Job)job)).ToArray()
            : null;

        protected override IReadOnlyList<uint> PartyMaxHp => IncomingActive
            ? FruIncomingData.MaxHp.Select(hp => (uint)hp).ToArray()
            : null;

        // 輔助施法者的數量取各階段中最多的，全程共用同一批。
        public 全程() : base(Math.Max(Math.Max(24, P42时间结晶.EmbedHelperCount), P51光尘之剑.HelperCount), 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready)
        {
            if (_startPreset == null)
            {
                Scene.PrepareFatebreaker(ready);
                return;
            }
            // 繁中服分支（2026-12-17）：從 P2～P5 開始時不生成絕命戰士，只先換場地；該階段的首領由 BeginPhase 生成。
            // Phase 固定是 P1（介面與模擬工作階段讀的是介面上那個預設，選項不會套用到它，見 TestAppliedPhase），所以場地要在這裡換。
            SwitchEnvironment(_startPreset.Phase);
            ready(null);
        }

        protected override void PrepareExercise()
        {
            // 攻略方式要在各階段準備之前設好（各階段的 PrepareExercise 會讀 RunStrategy）。
            SetStrategy(BuildStrategy());
            _environment = Scene.P1;
            var startIndex = FullRunStart.PhaseIndex(StartPhase);
            if (startIndex >= 0)
            {
                _startPreset = CreatePhase(startIndex);
                return;
            }
            _p1 = new P1完整();
            _p1.EmbedWithSavedOptions(this);
            // 倒數用全程自己的選項（原本只能沿用「P1 完整」存下的值，全程的介面上沒有）。
            _p1.Countdown = Countdown;
            // P1 各段的時間軸排到開怪後約 150 秒；首領太早倒下的話，後面的節點會用到已經清掉的首領。
            // 所以全程裡歸零時間早於 150 秒（不含 0＝不扣血）時改用預設值。
            if (!DamageMode && _p1.KillTime < MinimumP1KillTime)
            {
                _host.LogSim($"【全程】「P1 完整」的首領血量歸零時間設為 {_p1.KillTime} 秒，全程裡改用 {P1Schedule.DefaultKillTime} 秒。");
                _p1.KillTime = P1Schedule.DefaultKillTime;
            }
            _started.Add(_p1);
        }

        protected override SimPosition InitialPartyPosition(int slot) => ((U7aPreset)_p1 ?? _startPreset).EmbedInitialPosition(slot);

        protected override void PrepareAdditionalActors(Action ready)
        {
            if (_p1 != null)
                _p1.EmbedActors(this, ready);
            else
                ready();
        }

        /// <summary>
        /// 從 P2～P5 開始（繁中服分支，2026-12-17，使用者要求）：全程的零點就是該階段的零點，倒數期間先生成它的首領（隱藏、不可選中），
        /// 之後和從 P1 打過來時相同（BeginPhase → EmbedPhase）。重播跳轉到 P2～P5 時由 BuildReplaySeekToPhase 開始，這裡不做。
        /// </summary>
        protected override void BeforeMainTimeline()
        {
            QuickPhase = new QuickProgress(FullRunStart.PhaseIndex(StartPhase) + 2, Origin);
            if (_startPreset == null || ReplaySeekPhaseIndex() >= 0)
                return;
            var index = FullRunStart.PhaseIndex(StartPhase);
            var message = $"【全程】從 {PhaseNames[index]} 開始。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
            // 從 P1 打過來時由 P1 完整打開，之後的階段沿用。
            Scene.KeepEnmity = true;
            ScheduleOpeningCountdown(Countdown, PhaseNames[index] + " ");
            BeginPhase(_startPreset, index, Origin);
        }

        // ── 繁中服分支（重播跳轉）：重播可以從任何階段的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;
        // 接續時不等開場倒數（同 P1 完整的 BaseLeadIn）。
        protected override double ReplaySeekLeadIn => 4;
        // 起點在 P2～P5 時不跑 P1，最上層的時間軸只有「直接開始該階段」一個節點，不切。
        protected override double SeekCut => ReplaySeekPhaseIndex() >= 0 ? 0 : base.SeekCut;

        private static readonly string[] PhaseKeys =
        {
            typeof(P2完整).FullName, typeof(P3完整).FullName, typeof(P4完整).FullName, typeof(P5完整).FullName
        };

        /// <summary>重播從段落接續、起點在 P2～P5（或就是那個階段）時，該階段在 PhaseNames 裡的位置；其他情形為 −1。</summary>
        private int ReplaySeekPhaseIndex()
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            var start = replay?.StartSegment;
            if (!IsReplaySeek || start == null)
                return -1;
            for (var index = 0; index < PhaseKeys.Length; index++)
                if (start.Key == PhaseKeys[index] || replay.IsAncestorOfStart(PhaseKeys[index], 0))
                    return index;
            return -1;
        }

        /// <summary>
        /// 起點在 P2～P5：不跑前面的階段與轉場演出、轉場臺詞，清掉 P1 的首領，場地直接換成該階段，
        /// 再照全程換階段的流程開始該階段（BeginPhase → EmbedPhase，階段裡再依起點過濾）。
        /// </summary>
        private SimTimeline BuildReplaySeekToPhase(int index)
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                var phase = CreatePhase(index);
                var name = PhaseNames[index];
                StopParts();
                Scene.SetCombatTarget(null);
                Scene.ClearPhaseActors();
                SwitchEnvironment(phase.Phase);
                _host.LogSim($"【全程】重播從 {name} 接續，略過前面的階段與轉場。");
                Scheduler.Schedule(Scheduler.ElapsedSeconds, () => BeginPhase(phase, index, Scheduler.ElapsedSeconds + phase.EmbedLeadIn),
                    $"生成 {name} 的首領");
            }, "重播接續：直接開始該階段");
            return timeline;
        }

        protected override SimTimeline BuildExercise()
        {
            var seekPhase = ReplaySeekPhaseIndex();
            if (seekPhase >= 0)
                return BuildReplaySeekToPhase(seekPhase);
            var timeline = new SimTimeline();
            // 從 P2～P5 開始：已經在 BeforeMainTimeline 開始，後面的階段由 BeginPhase 接著排。
            if (_startPreset != null)
                return timeline;
            // P1 的開場動作（倒數、建立仇恨）在開怪前就要開始，由 EmbedInto 立即排入。
            // 依輸出扣血時 P1 可能提早結束，剩下的節點要擋掉，不能留到 P2。
            var p1 = new SimTimeline();
            _p1.EmbedInto(p1, this, 0, OpeningLeadIn);
            timeline.At(0, Guard(p1, () => !_p1.EmbedCancelled));
            if (_p1.EmbedEndsOnItsOwn)
                _p1.EmbedFinished = part => EndPhase(part, 0);
            else
                timeline.At(_p1.EmbedDuration + 0.2, () => EndPhase(_p1, 0), "P1 結束");
            return timeline;
        }

        private static U7aPreset CreatePhase(int index)
        {
            switch (index)
            {
                case 0: return new P2完整();
                case 1: return new P3完整();
                case 2: return new P4完整();
                default: return new P5完整();
            }
        }

        /// <summary>上一個階段結束：清場，並在下一個階段的零點前生成它的首領。index 是下一個階段在 PhaseNames 裡的位置。</summary>
        private void EndPhase(U7aPreset previous, int index)
            // 下一個階段的零點（排程器的絕對秒數）。
            => EndPhase(index, previous.Origin + previous.EmbedNextPhaseAt);

        /// <summary>同上，直接指定下一個階段的零點（排程器的絕對秒數）。轉場測試從這裡開始（繁中服分支，2026-12-15）。</summary>
        private void EndPhase(int index, double originAt)
        {
            var phase = CreatePhase(index);
            var name = PhaseNames[index];
            // 繁中服分支（2026-12-15）：P4→P5 的演出要用到希瓦·米特隆與暗之巫女，換階段時先不回收（見 PlayP4ToP5）。
            var usurper = index == 3 ? Scene.Shiva : null;
            var oracle = index == 3 ? Scene.Oracle : null;
            // 繁中服分支（2026-12-23）：〔記錄檔〕永久冰晶的碎冰在融合前 7.2 秒才收，不跟著 P2 收尾。
            if (index == 1)
                Scene.KeepIceShards = true;
            StopParts();
            if (index == 1)
                Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, originAt - TransitionData.IceShardsClearBeforeJunction),
                    Scene.ClearIceShards, "碎冰收起");
            Scene.SetCombatTarget(null);
            // 繁中服分支（2026-12-15，使用者回報）：P2→P3 希瓦留在場中，P3 開頭對蓋婭施法、把她變成暗之巫女（P3 完整）。
            if (index == 1)
                Scene.KeepShivaForTransition();
            Scene.ClearPhaseActors(usurper, oracle);
            if (ReviveBetweenPhases)
                ReviveParty();

            var wait = Math.Max(0, originAt - Scheduler.ElapsedSeconds);
            PlayTransitionDialogue(index);
            var message = $"【全程】上一個階段結束，約 {wait:0} 秒後進入 {name}。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);

            // 模擬隊員走到下一個階段的起始站位（各階段的起始站位都是固定座標）。
            // 繁中服分支（2026-12-15）：P4→P5 在 9.64 秒全員擊倒，要在那之前走到。
            var p4End = originAt - P4完整.TransitionToP5;
            var arriveBy = index == 3 ? Math.Max(Now + 2.5, p4End + TransitionData.PullInAt - 0.5 - Origin) : Now + Math.Max(2.5, wait - 1);
            // 繁中服分支（2026-12-23，使用者要求）：P2→P3 騎士開著翅膀，隊伍留在他背後，收起之後才走到 P3 的起始站位（見 BeginPhase）。
            _wingsIntoP3 = index == 1 && WingsCarryIntoP3();
            if (!_wingsIntoP3)
                MoveAll(phase.EmbedInitialPosition, arriveBy, Now + Math.Max(4, wait));
            if (index == 3)
                PlayP4ToP5(usurper, oracle, p4End, phase);
            // 繁中服分支（2026-12-15）：P5 的潘多拉在轉場演出中途就出現（TransitionData.PandoraAppearsAt），所以提早生成；零點照舊。
            var spawnAt = index == 3
                ? Math.Min(p4End + TransitionData.PandoraSpawnAt, originAt - phase.EmbedLeadIn - SpawnLead)
                : originAt - phase.EmbedLeadIn - SpawnLead;
            Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, spawnAt),
                () => BeginPhase(phase, index, originAt), $"生成 {name} 的首領");
        }

        // 轉場臺詞：灰機 wiki〈絕 光暗未來殲滅戰〉的副本台詞（2026-12-13）。P2→P3 是永久冰晶被擊碎後蓋婭與希瓦·米特隆的對話；
        // P4→P5 是希瓦·米特隆與暗之巫女合而為一、潘多拉·米特隆現身。順序與說話者取自 wiki，秒數是〔推論〕
        // （P4→P5 約 77 秒的過場；FF Logs 記到希瓦在無法選中後約 9 秒還有動作，推論 54、55 號在那之前；P5 開場的 36 號由 P5 完整播放）。
        // 繁中服分支（2026-12-15）：55 號改由希瓦·米特隆與暗之巫女一起說（「你我將化為一體」）；補上漏掉的 57 號（蓋婭「不會讓你得逞的！」，
        // 秒數〔推論〕，語音辨識對到蓋婭的語音）。55～61 號表裡沒有語音，另外補（TransitionData.P4ToP5VoiceOf）。
        // 繁中服分支（2026-12-15，過場分析報告）：P4→P5 的 55 號之後改照影片的時間，從 P4 結束（兩位首領無法選中）算起，
        // 在 PlayP4ToP5 排（P4ToP5Lines，秒數見 TransitionData 的 Line 開頭常數，〔推論〕）。
        private static readonly (int Next, double After, uint Index, uint Speaker)[] TransitionLines =
        {
            // 繁中服分支（2026-12-23）：〔記錄檔〕23、24 號在絕對零度讀條後 78.18、84.20 秒，換階段（EndPhase）是 77.68 秒。
            (1, 0.5, 23, GaiaName), (1, 6.52, 24, UsurperName),
            (3, 2.0, 54, UsurperName)
        };

        private static readonly (double At, uint Index, uint Speaker)[] P4ToP5Lines =
        {
            (TransitionData.Line55At, 55, UsurperAndOracleName), (TransitionData.Line56At, 56, GaiaName),
            (TransitionData.Line57At, 57, GaiaName), (TransitionData.Line58At, 58, Scene.PandoraNameId),
            (TransitionData.Line59At, 59, GaiaName), (TransitionData.Line60At, 60, RyneName),
            (TransitionData.Line61At, 61, Scene.PandoraNameId), (TransitionData.Line33At, 33, Scene.PandoraNameId)
        };

        private void PlayTransitionDialogue(int next)
        {
            foreach (var line in TransitionLines.Where(line => line.Next == next))
            {
                var spoken = line;
                Scheduler.ScheduleAfter(spoken.After, () =>
                {
                    Scene.ShowDialogue(Self, spoken.Index, spoken.Speaker);
                    if (spoken.Next == 3)
                        PlayTransitionVoice(TransitionData.P4ToP5VoiceOf(spoken.Index));
                }, $"臺詞（推論）：轉場 {spoken.Index} 號");
            }
        }

        /// <summary>
        /// 補上表裡沒有的語音（繁中服分支，2026-12-15）。由場上看得到的首領發聲：合體前是希瓦·米特隆，潘多拉出現後是她
        /// （原作者的語音都由看得到的角色播；看不到的輔助施法者能不能發聲沒有確認）。都沒有時才用輔助施法者。voice 為 0 時不做事。
        /// </summary>
        private void PlayTransitionVoice(uint voice)
        {
            if (voice == 0)
                return;
            var speaker = _transitionSpeaker;
            var source = speaker != null && speaker.IsActive
                ? speaker
                : Scene.Helpers.FirstOrDefault(helper => helper != null && helper.IsActive);
            if (source != null)
                Voice(source, voice);
        }

        /// <summary>
        /// P4→P5 的演出（繁中服分支，2026-12-15，使用者要求還原轉場）。zeroAt 是 P4 結束（兩位首領無法選中）的排程器絕對秒數。
        /// 〔FF Logs 9 場〕8.74 秒希瓦·米特隆在 (94.5, 100) 面南放 0x9D27；9.64 秒 (100, 115) 面北放 0x9D28（施放者是輔助角色），
        /// 同一刻全員「擊倒」，76.85 秒解除（P5 開場自己的 2 秒擊倒接在最後，見 Scene.PreparePandoraParty）。
        /// 實戰這段是過場動畫，但客戶端沒有這段的過場檔，模擬器播不出來（見 TransitionData 的 P4→P5 說明），改成在場上演。
        /// 第二版（2026-12-15，使用者提供的過場分析報告）：兩位首領發光 → 化成兩顆光球逆時針繞場、在場中相撞（閃光）→
        /// 場中留下光核 → 潘多拉出現，臺詞時爆發、拔劍。時間依影片換算，都是〔推論〕；動作與特效用遊戲裡現成的代替（TransitionData）。
        /// </summary>
        private void PlayP4ToP5(SimActor usurper, SimActor oracle, double zeroAt, U7aPreset p5)
        {
            _transitionSpeaker = usurper;
            bool Active(SimActor actor) => actor != null && actor.IsActive;
            void At(double offset, Action action, string name)
                => Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, zeroAt + offset), action, name);
            var bosses = new[] { usurper, oracle };
            var orbs = new SimActor[2];
            // 首領不再跟隨或轉向一仇，只照演出移動。
            foreach (var boss in bosses)
                HoldBoss(boss);

            At(TransitionData.UsurperVisualAt - 3, () =>
            {
                if (Active(usurper))
                    usurper.MoveNetworkTo(TransitionData.UsurperVisualPosition, 60);
                if (Active(oracle))
                    oracle.MoveNetworkTo(TransitionData.OracleJoinPosition, 60);
            }, "P4→P5：希瓦·米特隆與暗之巫女走到場中兩側（推論）");
            At(TransitionData.UsurperVisualAt, () =>
            {
                if (Active(oracle))
                {
                    oracle.StopMoving();
                    oracle.ActorSetPos(new Vector3(TransitionData.OracleJoinPosition, 0), TransitionData.UsurperVisualHeading);
                }
                if (!Active(usurper))
                    return;
                usurper.StopMoving();
                usurper.ActorSetPos(new Vector3(TransitionData.UsurperVisualPosition, 0), TransitionData.UsurperVisualHeading);
                usurper.ExecuteActionEffect(TransitionData.UsurperVisual, usurper, TransitionData.UsurperVisualHeading, null, 1, 0.6f);
            }, "P4→P5：希瓦·米特隆的演出招式");
            At(TransitionData.PullInAt, () =>
            {
                var helper = Scene.PlaceHelper(0, TransitionData.PullInPosition, TransitionData.PullInHeading);
                helper.ExecuteActionEffect(TransitionData.PullIn, helper, TransitionData.PullInHeading, null, 1, 0.6f);
                var seconds = (float)(TransitionData.KnockdownEndsAt - TransitionData.PullInAt);
                // 狀態參數與來源同原作者 P5 開場的擊倒（Scene.PreparePandoraParty）；示範模式下替身也一樣。
                foreach (var actor in Scene.Party)
                    if (actor.IsActive && actor.Entity.Hp > 0)
                        actor.SetStatus(StatusId.击倒, seconds, 3783, Scene.Helpers[0]);
            }, "P4→P5：全員擊倒");
            // 繁中服分支（2026-12-16，使用者要求）：場標會影響過場的視覺效果，拉人時藏起來，擊倒解除時放回本副本的場標
            // （同模擬開始時放的；寫法同原作者 P5 星靈之劍途中換場標）。只是演出，寫入失敗記警告、不中止模擬。
            At(TransitionData.WaymarksHiddenAt, () => SetTransitionWaymarks(false), "P4→P5：隱藏場標");
            At(TransitionData.WaymarksBackAt, () => SetTransitionWaymarks(true), "P4→P5：放回場標");
            // 繁中服分支（2026-12-16，使用者回報）：0x9D28 會把全員沿直線吸到離施法點 (100, 115) 1 米處（從場中來的停在 (100, 114)），
            // 之前只播特效、沒有移動；鏡頭繞著本機角色轉，人不在南邊時分鏡的角度會錯。終點、時間見 TransitionData.PullTarget〔FF Logs〕。
            // 和擊倒一樣只拉活著的人；示範模式下替身也拉。不看防擊退〔推論：過場演出，FF Logs 10 場 80 人都被拉到〕。
            At(TransitionData.PullInAt + TransitionData.PullStartDelay, () =>
            {
                var pulled = new List<SimActor>();
                var longest = 0f;
                foreach (var actor in Scene.Party)
                {
                    if (!actor.IsActive || actor.Entity.Hp == 0)
                        continue;
                    var delta = TransitionData.PullTarget(actor.Pos) - actor.Pos;
                    var distance = delta.Length();
                    if (distance < 0.05f)
                        continue;
                    var duration = distance / TransitionData.PullSpeed;
                    actor.ApplyKnockback((float)Math.Atan2(delta.X, delta.Y), null, distance, duration);
                    pulled.Add(actor);
                    longest = Math.Max(longest, duration);
                }
                // 本機角色在擊倒（鎖移動）時能不能被遊戲的擊退函式拉動沒有實測過，拉完核對一次，沒到的記警告。
                Scheduler.ScheduleAfter(longest + 0.5, () => CheckPulled(pulled), "P4→P5：核對全員被拉到南邊");
            }, "P4→P5：全員被拉到南邊");

            foreach (var line in P4ToP5Lines)
            {
                var spoken = line;
                At(spoken.At, () =>
                {
                    Scene.ShowDialogue(Self, spoken.Index, spoken.Speaker);
                    PlayTransitionVoice(TransitionData.P4ToP5VoiceOf(spoken.Index));
                }, $"臺詞（推論）：轉場 {spoken.Index} 號");
            }

            At(TransitionData.UsurperGlowAt, () =>
            {
                if (Active(usurper))
                    Play(usurper, TransitionData.GlowTimeline);
            }, "P4→P5：希瓦·米特隆發光（推論）");
            At(TransitionData.OracleGlowAt, () =>
            {
                if (Active(oracle))
                    Play(oracle, TransitionData.GlowTimeline);
            }, "P4→P5：暗之巫女發光（推論）");
            At(TransitionData.OrbSpawnAt, () =>
            {
                // 光球先停在場外，化成光球時才放到首領的位置。〔遊戲資料〕P2「聖光」，同 P23光之失控。
                // 繁中服分支（2026-12-16）：待命點從北邊的停放點改到鏡頭後方（BehindCameraPosition），往北看時不會出現在遠處。
                for (var i = 0; i < orbs.Length; i++)
                {
                    var index = i;
                    Scene.SpawnMechanicActor(17826, 9318, 4355, 0xA55BFA, TransitionData.BehindCameraPosition + new Vector2(index * 5, 0), 0,
                        actor => orbs[index] = actor);
                }
            }, "P4→P5：生成光球（鏡頭後方待命）");
            // 繁中服分支（2026-12-16，使用者回報潘多拉還是在北邊很遠的地方看得到）：生成時的 DisableDraw 沒有維持住〔推論〕，
            // 生成後把她移到鏡頭後方再隱藏一次；前後記下繪製旗標，下次實測可以確認原因。
            At(TransitionData.PandoraWaitAt, () => WaitBehindCamera(p5, 0), "P4→P5：潘多拉移到鏡頭後方待命");
            At(TransitionData.BossesBecomeOrbsAt, () =>
            {
                foreach (var boss in bosses)
                {
                    if (!Active(boss))
                        continue;
                    boss.StopMoving();
                    Play(boss, TransitionData.LeaveTimeline);
                    boss.Despawn(TransitionData.LeaveDespawnDelay, "P4→P5：回收希瓦·米特隆與暗之巫女");
                }
                // 光球還沒生成好的話，生成好之後先瞬移到軌道上再開始移動（審查意見：否則會從場外滑進來）。
                var placed = new bool[orbs.Length];
                for (var i = 0; i < orbs.Length; i++)
                    if (Active(orbs[i]))
                    {
                        orbs[i].ActorSetPos(new Vector3(TransitionData.OrbPosition(i, TransitionData.BossesBecomeOrbsAt), 0), 0);
                        placed[i] = true;
                    }
                if (!placed[0] || !placed[1])
                    _host.LogWarning("【全程】P4→P5 的光球還沒生成好，生成好後才加入繞場。");
                // 56、57 號（蓋婭）的語音由場中的光球發聲（PlayTransitionVoice）。
                _transitionSpeaker = Active(orbs[0]) ? orbs[0] : null;
                // 繁中服分支（2026-12-15，使用者回報繞場「幀率很低」）：不再每 0.2 秒重新下 MoveNetworkTo（每次都會先停下再起步），
                // 改成直接送軌道前方的位置封包，客戶端一路平順地追（見 TransitionData.OrbPacketSeconds）。
                Poll(TransitionData.OrbPacketSeconds, () =>
                {
                    var t = Scheduler.ElapsedSeconds - zeroAt;
                    if (t >= TransitionData.OrbsCollideAt)
                        return false;
                    for (var i = 0; i < orbs.Length; i++)
                    {
                        if (!Active(orbs[i]))
                            continue;
                        if (!placed[i])
                        {
                            orbs[i].ActorSetPos(new Vector3(TransitionData.OrbPosition(i, t), 0), 0);
                            placed[i] = true;
                            continue;
                        }
                        var target = TransitionData.OrbPacketTarget(i, t);
                        var from = orbs[i].Pos;
                        var heading = (float)Math.Atan2(target.X - from.X, target.Y - from.Y);
                        orbs[i].ActorMove(new Vector3(target, 0), heading, TransitionData.OrbSpeedParam(i, t));
                    }
                    return true;
                }, "P4→P5：光球繞場（推論）");
            }, "P4→P5：兩位首領化成光球（推論）");
            At(TransitionData.OrbsCollideAt, () =>
            {
                // 兩顆在場中相撞：第一顆留下當光核並放爆炸的閃光（沒有判定，不扣血），第二顆回收。
                if (Active(orbs[1]))
                    orbs[1].Despawn();
                if (!Active(orbs[0]))
                    return;
                orbs[0].StopMoving();
                orbs[0].ActorSetPos(new Vector3(Center, 0), 0);
                orbs[0].ExecuteActionEffect((uint)ActionId.爆炸_光球, orbs[0], 0, null, 1, 0.6f);
            }, "P4→P5：光球相撞、閃光（推論）");
            // 繁中服分支（2026-12-15）：先在隱藏中移到場中，連模型的位置一起寫（PlaceWithModel），出現時再寫一次並核對。
            // 2026-12-16：移過來後再隱藏一次，並記下繪製旗標（見 WaitBehindCamera）。
            At(TransitionData.PandoraAppearsAt - TransitionData.PandoraPlaceLead, () =>
            {
                var pandora = Scene.Pandora;
                if (!Active(pandora) || p5.RevealedByTransition)
                    return;
                PlaceWithModel(pandora, Center, 0);
                pandora.Entity.DisableDraw();
                LogDrawFlags(pandora, "潘多拉移到場中（出現前）");
            }, "P4→P5：潘多拉在隱藏中移到場中");
            At(TransitionData.PandoraAppearsAt, () =>
            {
                // 繁中服分支（2026-12-16，使用者要求：沒有瞬移特效的話，用很刺眼的特效掩護她出現）：
                // 光核炸開成強光（同 22.2 秒相撞的閃光，沒有判定），潘多拉在閃光裡出現；光核稍後回收，免得特效跟著消失。
                var core = orbs[0];
                if (Active(core))
                {
                    core.ExecuteActionEffect((uint)ActionId.爆炸_光球, core, 0, null, 1, 0.6f);
                    core.Despawn(TransitionData.CoreDespawnAfterFlash, "P4→P5：回收光核");
                }
                _transitionSpeaker = null;
                // 繁中服分支（2026-12-15，使用者要求）：潘多拉出現時就換成 P5 的場地與天氣（原本要等 P5 開始、潘多拉可選中時才換）；
                // 音樂仍在 P5 開始時換（BeginPhase）。
                SwitchEnvironment(Scene.P5, music: false);
                // P5 的首領提早生成（EndPhase 的 spawnAt），這時應該已經生成好、隱藏著停在場中。
                var pandora = Scene.Pandora;
                if (!Active(pandora))
                {
                    _host.LogVerbose("【全程】潘多拉還沒生成，P5 開始時才出現。");
                    return;
                }
                Scheduler.ScheduleAfter(TransitionData.PandoraRevealAfterFlash, () =>
                {
                    if (!pandora.IsActive)
                        return;
                    PlaceWithModel(pandora, Center, 0);
                    pandora.EnableDraw();
                    // 7747＝warp/warp_end（同原作者 P2「本體在中央顯現」）。這個動作只播 cbbm_warp_3，潘多拉的模型看不出效果〔遊戲資料〕，
                    // 出現的特效靠上面的閃光；留著是為了和其他首領出場一致。
                    Play(pandora, TransitionData.AppearTimeline);
                    p5.RevealedByTransition = true;
                    _transitionSpeaker = pandora;
                    Scheduler.ScheduleAfter(TransitionData.PandoraModelCheckDelay, () => CheckModelPosition(pandora, "潘多拉", Center),
                        "P4→P5：核對潘多拉的模型位置");
                }, "P4→P5：潘多拉在閃光中出現");
            }, "P4→P5：光核炸開，潘多拉出現（推論）");
            At(TransitionData.PandoraBurstAt, () =>
            {
                if (Active(Scene.Pandora) && p5.RevealedByTransition)
                    Play(Scene.Pandora, TransitionData.PandoraBurstTimeline);
            }, "P4→P5：潘多拉爆發（推論）");
            At(TransitionData.PandoraSwordsAt, () =>
            {
                if (Active(Scene.Pandora) && p5.RevealedByTransition)
                    Play(Scene.Pandora, TransitionData.PandoraSwordsTimeline);
            }, "P4→P5：潘多拉拔劍（推論）");
            if (TransitionCamera)
                At(TransitionData.CameraStartAt, () => StartTransitionCamera(zeroAt, usurper, oracle, orbs), "P4→P5：鏡頭演出開始（實驗性）");
        }

        /// <summary>
        /// P4→P5：潘多拉生成好之後移到鏡頭後方待命、再隱藏一次（繁中服分支 2026-12-16）；還沒生成好時每 0.5 秒再試，最多 10 次。
        /// 前後記下繪製旗標：移動前「不畫模型的位元」已經沒有的話，表示生成時的 DisableDraw 被客戶端蓋掉了。
        /// </summary>
        private void WaitBehindCamera(U7aPreset p5, int attempt)
        {
            if (p5.RevealedByTransition)
                return;
            var pandora = Scene.Pandora;
            if (pandora == null || !pandora.IsActive)
            {
                if (attempt < 10)
                    Scheduler.ScheduleAfter(0.5, () => WaitBehindCamera(p5, attempt + 1), "P4→P5：等潘多拉生成好");
                else
                    _host.LogVerbose("【全程】潘多拉還沒生成，沒有移到鏡頭後方。");
                return;
            }
            LogDrawFlags(pandora, "潘多拉生成後（移到鏡頭後方前）");
            PlaceWithModel(pandora, TransitionData.BehindCameraPosition, 0);
            pandora.Entity.DisableDraw();
            LogDrawFlags(pandora, "潘多拉移到鏡頭後方、再隱藏一次後");
        }

        /// <summary>在日誌記下角色的繪製旗標（GameObject+0x118；0x2 是不畫模型）。只是診斷，讀不到時記警告。</summary>
        private void LogDrawFlags(SimActor actor, string when)
        {
            try
            {
                var flags = (ulong)actor.Entity.Native.RenderFlags.Get();
                _host.LogVerbose(FormattableString.Invariant(
                    $"【全程】{when}的繪製旗標 0x{flags:X}（不畫模型的位元：{((flags & 2) != 0 ? "有" : "沒有")}）。"));
            }
            catch (Exception error)
            {
                _host.LogWarning($"【全程】讀不到{when}的繪製旗標：{error.Message}");
            }
        }

        /// <summary>P4→P5 過場期間隱藏（visible = false）或放回（true）場標。</summary>
        private void SetTransitionWaymarks(bool visible)
        {
            try
            {
                if (visible)
                    GameMarkers.PlaceWaymarks(Waymarks);
                else
                    GameMarkers.ClearWaymarks();
                _host.LogVerbose(visible ? "【全程】P4→P5：放回場標。" : "【全程】P4→P5：隱藏場標。");
            }
            catch (Exception error)
            {
                _host.LogWarning((visible ? "【全程】放回場標失敗：" : "【全程】隱藏場標失敗：") + error.Message);
            }
        }

        /// <summary>P4→P5 拉人之後核對：還離施法點超過 PullStopDistance＋1 米的記警告（本機角色另外標明），都到了記一筆 Verbose。</summary>
        private void CheckPulled(List<SimActor> pulled)
        {
            var missed = new List<string>();
            foreach (var actor in pulled)
            {
                if (!actor.IsActive || actor.Entity.Hp == 0)
                    continue;
                var away = Vector2.Distance(actor.Pos, TransitionData.PullInPosition);
                if (away > TransitionData.PullStopDistance + 1)
                    missed.Add(FormattableString.Invariant($"{(actor.Entity.Identity.Slot == 0 ? "本機角色" : "隊員 " + Scene.Party.IndexOf(actor))}（離施法點 {away:F1} 米）"));
            }
            if (missed.Count == 0)
                _host.LogVerbose($"【全程】P4→P5 拉到南邊：{pulled.Count} 人都到了。");
            else
                _host.LogWarning("【全程】P4→P5 拉到南邊沒有到位：" + string.Join("、", missed));
        }

        /// <summary>
        /// 送位置封包之後，再直接把實體與模型（DrawObject）的位置與面向寫成同一點（EntityBase.Pos3D／Heading 的寫法）。
        /// 繁中服分支（2026-12-15）：隱藏中的角色只送位置封包時，模型會留在原地〔推論，見 PlayP4ToP5 的潘多拉出現〕。
        /// </summary>
        private void PlaceWithModel(SimActor actor, Vector2 position, float heading)
        {
            var target = new Vector3(position, 0);
            actor.ActorSetPos(target, heading);
            try
            {
                actor.Entity.Pos3D = target;
                actor.Entity.Heading = heading;
            }
            catch (Exception error)
            {
                _host.LogWarning("【全程】同步模型位置失敗：" + error.Message);
            }
        }

        /// <summary>出現後核對模型（DrawObject）的位置，在日誌記一筆；離預期超過 1 米時再同步一次。</summary>
        private void CheckModelPosition(SimActor actor, string label, Vector2 expected)
        {
            if (actor == null || !actor.IsActive)
                return;
            try
            {
                var draw = actor.Entity.Native.DrawObject;
                if (draw.IsNull())
                {
                    _host.LogVerbose($"【全程】{label}的模型還沒建立。");
                    return;
                }
                Vector3 model = draw.Position;
                var offset = (new Vector2(model.X, model.Z) - expected).Length();
                _host.LogVerbose(FormattableString.Invariant(
                    $"【全程】{label}的模型位置 ({model.X:F1}, {model.Z:F1})，離預期 {offset:F1} 米{(offset > 1 ? "，重新同步" : "")}。"));
                if (offset > 1)
                    PlaceWithModel(actor, expected, actor.Heading);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【全程】讀不到{label}的模型位置：{error.Message}");
            }
        }

        // P4→P5 的鏡頭演出（繁中服分支，2026-12-15）；模擬中止時在 OnStop 還原。
        private CameraController _camera;
        private CameraPump _cameraPump;

        /// <summary>
        /// P4→P5 的鏡頭演出（繁中服分支，2026-12-15，使用者要求方案 B，第二版依過場分析報告改成分鏡表）：
        /// 客戶端沒有過場檔，改成直接寫遊戲鏡頭（CameraController），照 TransitionData.P4ToP5Camera 的分鏡運鏡，
        /// CameraFinishAt 還原。讀不到鏡頭時只記警告、不影響模擬。
        /// 第三版（使用者回報「幀率很低」）：鏡頭在自己的執行緒上跟著遊戲畫面每幀寫一次（CameraPump），不再用排程器的輪詢（實際約 47 毫秒一次）；
        /// 對象的位置仍在排程器執行緒上讀（每 CameraSubjectSeconds 一次），鏡頭執行緒只讀最新的一份。
        /// </summary>
        private void StartTransitionCamera(double zeroAt, SimActor usurper, SimActor oracle, SimActor[] orbs)
        {
            StopTransitionCamera();
            var camera = new CameraController(new GameCameraRig(), message => _host.LogVerbose("【全程】" + message));
            if (!camera.Begin(TransitionData.CameraLimits))
            {
                _host.LogWarning("【全程】P4→P5 鏡頭演出略過：讀不到遊戲鏡頭或數值不合理，鏡頭維持原狀。");
                return;
            }
            _camera = camera;
            var sequence = new CameraSequence(TransitionData.P4ToP5Camera);
            var original = camera.OriginalPose;
            var logged = new HashSet<SimActor>();

            // 對象的地面位置換成遊戲座標（X 東、Y 上、Z 南）；身高用縮放×模型高度（TransitionData.CameraSubjectHeight）。
            CameraSubject? Of(SimActor actor, string label, float modelHeight)
            {
                if (actor == null || !actor.IsActive)
                    return null;
                Vector3 position;
                try
                {
                    position = actor.Pos3D;
                }
                catch (Exception)
                {
                    return null;
                }
                var height = TransitionData.CameraDefaultHeight;
                try
                {
                    var native = actor.Entity.Native;
                    float scale = native.Scale;
                    height = TransitionData.CameraSubjectHeight(scale, modelHeight);
                    if (logged.Add(actor))
                    {
                        float field = native.Height;
                        _host.LogVerbose(FormattableString.Invariant(
                            $"【全程】鏡頭對象 {label}：縮放 {scale:F2}，身高取 {height:F2} 米（模型高度欄位 {field:F2}）；地面高度 {position.Z:F2}。"));
                    }
                }
                catch (Exception)
                {
                    // 讀不到就用預設身高。
                }
                return new CameraSubject { Ground = new Vector3(position.X, position.Z, position.Y), Height = height };
            }

            CameraSubject? Resolve(int subject)
            {
                switch (subject)
                {
                    case TransitionData.CameraSubjectUsurper:
                        return Of(usurper, "希瓦·米特隆", TransitionData.UsurperModelHeight);
                    case TransitionData.CameraSubjectOracle:
                        return Of(oracle, "暗之巫女", TransitionData.OracleModelHeight);
                    case TransitionData.CameraSubjectBossPair:
                    {
                        var a = Of(usurper, "希瓦·米特隆", TransitionData.UsurperModelHeight);
                        var b = Of(oracle, "暗之巫女", TransitionData.OracleModelHeight);
                        if (!a.HasValue || !b.HasValue)
                            return a ?? b;
                        return new CameraSubject
                        {
                            Ground = (a.Value.Ground + b.Value.Ground) / 2,
                            Height = Math.Max(a.Value.Height, b.Value.Height)
                        };
                    }
                    case TransitionData.CameraSubjectCenter:
                    {
                        // 光球只取地面高度，身高用 CameraCenterHeight。
                        var core = Of(orbs[0], "光球", 1f);
                        var ground = core?.Ground.Y ?? 0;
                        return new CameraSubject { Ground = new Vector3(Center.X, ground, Center.Y), Height = TransitionData.CameraCenterHeight };
                    }
                    case TransitionData.CameraSubjectPandora:
                        return Of(Scene.Pandora, "潘多拉", TransitionData.PandoraModelHeight);
                    default:
                        return null;
                }
            }

            // 對象的位置只在排程器執行緒上讀，鏡頭執行緒讀最新的一份（整份換掉，不會讀到一半）。
            CameraSubject?[] subjects = null;
            void Snapshot()
            {
                var next = new CameraSubject?[TransitionData.CameraSubjectCount];
                for (var i = 0; i < next.Length; i++)
                    next[i] = Resolve(i);
                Volatile.Write(ref subjects, next);
            }
            Snapshot();

            var scheduler = Scheduler;
            var finishAt = zeroAt + TransitionData.CameraFinishAt;
            var startedAt = scheduler.ElapsedSeconds;
            var ticks = 0;
            var rateLogged = false;
            var nextReportAt = startedAt + TransitionData.CameraReportSeconds;
            CameraPump pump = null;
            pump = new CameraPump(new GameFrameCounter(), () =>
            {
                if (!scheduler.IsRunning)
                {
                    camera.Abort();
                    return false;
                }
                var now = scheduler.ElapsedSeconds;
                if (now >= finishAt)
                {
                    camera.Finish();
                    return false;
                }
                var current = Volatile.Read(ref subjects);
                CameraSubject? Current(int subject) => subject >= 0 && subject < current.Length ? current[subject] : null;
                camera.Apply(lookAt => sequence.Evaluate(now - zeroAt, lookAt, original, Current));

                ticks++;
                if (!rateLogged && now - startedAt >= 1)
                {
                    rateLogged = true;
                    _host.LogVerbose(FormattableString.Invariant(
                        $"【全程】鏡頭演出每秒寫入約 {ticks / (now - startedAt):F0} 次（{(pump.FollowingFrames ? "跟著遊戲畫面" : "固定間隔，讀不到畫面幀數")}）。"));
                }
                if (now >= nextReportAt)
                {
                    nextReportAt = now + TransitionData.CameraReportSeconds;
                    _host.LogVerbose(FormattableString.Invariant(
                        $"【全程】鏡頭演出 t={now - zeroAt:F1}：仰角修正 {camera.ElevationCorrection:F3}。"));
                }
                return camera.Active;
            }, error =>
            {
                _host.LogWarning("【全程】P4→P5 鏡頭演出出錯，已還原鏡頭：" + error.Message);
                camera.Abort();
            });
            _cameraPump = pump;
            pump.Start();

            Poll(TransitionData.CameraSubjectSeconds, () =>
            {
                if (!ReferenceEquals(_cameraPump, pump) || !pump.Running)
                    return false;
                Snapshot();
                return true;
            }, "P4→P5：鏡頭對象位置");
        }

        /// <summary>停下鏡頭執行緒並還原鏡頭（已經結束的話什麼都不做）。</summary>
        private void StopTransitionCamera()
        {
            var pump = _cameraPump;
            _cameraPump = null;
            pump?.Stop();
            _camera?.Abort();
            _camera = null;
        }

        // P4→P5 補語音的發聲者（場上看得到的：希瓦·米特隆 → 光球 → 潘多拉），沒有時是 null。
        private SimActor _transitionSpeaker;

        /// <summary>P2→P3 的轉場隊伍留在騎士背後（EndPhase 設定，BeginPhase 使用）。繁中服分支（2026-12-23）。</summary>
        private bool _wingsIntoP3;

        private void BeginPhase(U7aPreset phase, int index, double originAt)
        {
            QuickPhase = new QuickProgress(index + 2, originAt);
            var name = PhaseNames[index];
            _started.Add(phase);
            phase.EmbedPhase(this, () =>
            {
                // 場地、天氣與音樂在這個階段的零點切換。
                // 繁中服分支（重播跳轉）：從階段中間接續時零點已經過去（可能是負數，排程器不收），改成立刻切換。
                Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, phase.Origin), () =>
                {
                    // 繁中服分支（2026-12-15）：場地已在轉場時換好（P4→P5 潘多拉出現）就只換音樂，不重播場地效果。
                    if (ReferenceEquals(_environment, phase.Phase) && _environmentWorld == _host.WorldGeneration)
                        SwitchMusic(phase.Phase);
                    // 繁中服分支（2026-12-23）：〔記錄檔〕P3 的地板到暗之巫女可以選中時才換，零點只換音樂。
                    else if (index == 1)
                    {
                        SwitchMusic(phase.Phase);
                        Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, phase.Origin + TransitionData.P3FloorAt),
                            () => SwitchEnvironment(phase.Phase, music: false), "換成 P3 的地板");
                    }
                    else
                        SwitchEnvironment(phase.Phase);
                    var message = $"【全程】進入 {name}。";
                    _host.LogSim(message);
                    GameChat.SendEcho(message, playSound: false);
                }, $"切換到 {name} 的場地");

                if (index == 1 && _wingsIntoP3)
                    // 4 秒內走到〔自訂〕，約 11.2 秒到。P3 最早的機制走位是 19.60 秒走到時間壓縮的起始站位（P3完整 的 RelativityAt − 3），
                    // 之前只有融合（0 秒）與地獄審判（讀條 14.35 秒）兩個全體傷害，不看站位。
                    Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, phase.Origin + P3WingsClose),
                        () => MoveAll(phase.EmbedInitialPosition, Now + 4, Now + 4.5), "翅膀收起，走到 P3 的起始站位");

                void Finish()
                {
                    _host.LogSim("【全程】P5 結束，全程演出完畢。");
                    Complete();
                }

                // 繁中服分支（2026-12-15）：轉場測試在下一個階段開始後一段時間就結束，不接後面的階段。
                if (_stopAfterPhaseStarts.HasValue)
                {
                    Scheduler.Schedule(phase.Origin + _stopAfterPhaseStarts.Value, FinishTransitionTest, "轉場測試結束");
                    return;
                }

                if (phase.EmbedEndsOnItsOwn)
                {
                    // 依輸出扣血：首領被打倒時由該階段通知。
                    if (index + 1 < PhaseNames.Length)
                        phase.EmbedFinished = part => EndPhase(part, index + 1);
                    else
                        phase.EmbedFinished = _ => Scheduler.ScheduleAfter(1, Finish, "全程結束");
                    return;
                }
                var endsAt = phase.Origin + phase.EmbedDuration;
                if (index + 1 < PhaseNames.Length)
                    Scheduler.Schedule(endsAt + 0.2, () => EndPhase(phase, index + 1), $"{name} 結束");
                else
                    Scheduler.Schedule(endsAt + 1, Finish, "全程結束");
            }, originAt);
        }

        private void ReviveParty()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var actor = Scene.Party[slot];
                if (!IsSimulated(slot) || !actor.IsActive || actor.Entity.Hp != 0)
                    continue;
                try
                {
                    actor.Revive(actor.Entity.MaxHp);
                    _host.LogSim($"【全程】{Roles[slot]} 在換階段時復活。");
                }
                catch (Exception error)
                {
                    _host.LogWarning($"【全程】{Roles[slot]} 復活失敗：{error.Message}");
                }
            }
        }

        // 場地效果的寫法比照模擬開始時套用階段初始狀態的做法：把下一個階段有設定的槽位設成它的初始值；
        // 兩個階段都是預設值（0x4）的槽位不必重送。
        /// <param name="music">是否同時換音樂（繁中服分支，2026-12-15：P4→P5 潘多拉出現時先換場地，音樂等 P5 開始）。</param>
        private void SwitchEnvironment(PhaseData next, bool music = true)
        {
            try
            {
                var previous = _environment?.MapEffectFlags;
                var effects = next.MapEffectFlags;
                for (var slot = 0; slot < effects.Count; slot++)
                {
                    if (!(effects[slot] is ushort mask))
                        continue;
                    var before = previous != null && slot < previous.Count ? previous[slot] : null;
                    if (before != mask || mask != 0x4)
                        Scene.PlayMapEffect((uint)slot, mask);
                }
                _environmentWorld = _host.WorldGeneration;
                _host.EnvironmentService.SetWeather(next.Weather);
                if (music)
                    _host.EnvironmentService.SetBgm(next.BGM);
                _environment = next;
            }
            catch (Exception error)
            {
                _host.LogWarning($"【全程】切換到 {next.Name} 的場地失敗，機制仍會繼續：{error.Message}");
            }
        }

        private void SwitchMusic(PhaseData next)
        {
            try
            {
                _host.EnvironmentService.SetBgm(next.BGM);
            }
            catch (Exception error)
            {
                _host.LogWarning($"【全程】切換到 {next.Name} 的音樂失敗，機制仍會繼續：{error.Message}");
            }
        }

        private void StopParts()
        {
            foreach (var part in _started)
            {
                try
                {
                    part.EmbedStop();
                }
                catch (Exception)
                {
                    // 某一個階段的收尾失敗不影響其他階段。
                }
            }
            _started.Clear();
        }

        protected override void OnStop()
        {
            try
            {
                // 繁中服分支（2026-12-15）：P4→P5 鏡頭演出進行中就中止時，停下鏡頭執行緒並還原鏡頭。
                StopTransitionCamera();
                StopParts();
                // 繁中服分支（2026-12-15）：首領傷害只在最上層關一次（各階段串接時的 OnStop 不關，見 StopIncomingOnEnd）；重複呼叫安全。
                StopIncoming();
                Scene.ClearIceShards();
                // 場地效果由模擬工作階段還原成開始時的階段（P1，轉場測試是上一個階段）；天氣與音樂在這裡還原。
                if (_environmentWorld == _host.WorldGeneration && !ReferenceEquals(_environment, _startEnvironment))
                {
                    _host.EnvironmentService.SetBgm(_startEnvironment.BGM);
                    _host.EnvironmentService.SetWeather(_startEnvironment.Weather);
                }
            }
            catch (Exception)
            {
                // 停止時場景可能已經在清理，還原失敗不影響停止。
            }
            finally
            {
                _environmentWorld = null;
                base.OnStop();
            }
        }
    }
}
