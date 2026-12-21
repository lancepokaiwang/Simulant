using Simulant.Content.U7a.Data;
using Simulant.Simulation;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-12，使用者要求）：「P1～P5 全程」的攻略方式。
    // 全程把這份設定交給各階段（U7aPreset.Strategy），各階段建立子段落時照它設定，取代各預設單獨練習時存下的打法選項。

    internal enum FruStrategyMode
    {
        /// <summary>繁中打法：有依據的項目固定，其餘可調。</summary>
        Tc,
        /// <summary>自定義：全部可調。</summary>
        Custom
    }

    /// <summary>絕 光暗未來殲滅戰各機制的打法。只包含打法，不包含每場隨機的機制變化（初始點名、光波方向等）。</summary>
    internal sealed class FruStrategy
    {
        // P1
        internal PowderMarkHandling FirstPowderMark { get; set; }
        internal PowderMarkHandling SecondPowderMark { get; set; }
        // P1 罪壤斷
        internal bool SouthQueue { get; set; }
        internal bool EastWest { get; set; }
        // P2
        internal QuadrupleSlapHandling SlapHandling { get; set; }
        internal bool JpStyle { get; set; }
        internal bool JpBothCounterclockwise { get; set; }
        internal RedMirrorAssignment RedAssignment { get; set; }
        internal LightRampantStrategy LightRampant { get; set; }
        // P3
        internal RelativitySolution Relativity { get; set; }
        internal RelativitySideRule RelativitySide { get; set; }
        internal ApocalypseSolution Apocalypse { get; set; }
        internal bool SwapMeleeSpread { get; set; }
        internal bool SwapRangedSpread { get; set; }
        internal ApocalypseReference HalfReference { get; set; }
        internal ApocalypseHalf Half { get; set; }
        internal Role8 ApocalypseBaitTank { get; set; }
        /// <summary>繁中服分支（2026-12-18）：至黑之舞的模擬引導坦克開無敵。沒有依據固定哪一種，繁中打法下也可以選。</summary>
        internal bool ApocalypseDanceInvulnerable { get; set; }
        // P4
        internal DarklitSolution Darklit { get; set; }
        internal DiagonalSwap HourglassSwap { get; set; }
        internal SideSwap SquareSwap { get; set; }
        internal SomberDanceBait DarklitTankBait { get; set; }
        internal DarklitWaterSwap DarklitWaterSwap { get; set; }
        internal CrystalSolution Crystal { get; set; }
        internal string RedPriority { get; set; }
        internal bool SelfMark { get; set; }
        internal AkhMornSplit AkhMornGroups { get; set; }
        // P5
        internal ParadiseTowerRule TowerRule { get; set; }
        internal ParadiseTowerGroups TowerGroups { get; set; }
        internal PolarizingOrder PolarizingOrder { get; set; }
        internal ParadiseWait TowerWait { get; set; }

        // ── 繁中打法固定的項目 ──
        // 依據：使用者說明繁中服是日野打法加跡部王國改，野隊招募寫「單逆、自標、安區、Y字」；
        // 其餘取自先前依使用者提供的日野攻略設定的繁中預設值（Core/TcDefaults.cs）與 P1 罪壤斷的使用者說明。
        // 沒有依據的項目在繁中打法下仍可調（使用者選擇，2026-12-12）。
        internal const bool TcSouthQueue = true;
        internal const bool TcEastWest = false; // 南邊排隊時不使用。
        internal const bool TcJpStyle = true;
        internal const RedMirrorAssignment TcRedAssignment = RedMirrorAssignment.Clockwise;
        internal const LightRampantStrategy TcLightRampant = LightRampantStrategy.Jp;
        internal const RelativitySolution TcRelativity = RelativitySolution.JP;
        // P3 啟示分組：攻略 PDF（ぬけまる兩套解法，和日野巨集一致）的 TH／DPS 換組＋Z 字站位；引導：使用者說明繁中服是 ST（2026-12-13）。
        internal const ApocalypseSolution TcApocalypse = ApocalypseSolution.SingleTcZ;
        internal const Role8 TcApocalypseBaitTank = Role8.ST;
        internal const ApocalypseReference TcHalfReference = ApocalypseReference.GroupSafe; // 安區
        internal const ApocalypseHalf TcHalf = ApocalypseHalf.NortheastToWest;
        internal const DarklitSolution TcDarklit = DarklitSolution.RopeHTMR;
        internal const SideSwap TcSquareSwap = SideSwap.Right;
        internal const CrystalSolution TcCrystal = CrystalSolution.YAntiKnockback; // Y字
        internal const string TcRedPriority = "23184567";
        internal const bool TcSelfMark = true; // 自標

        /// <summary>把繁中打法固定的項目套上去。</summary>
        internal void ApplyTc()
        {
            SouthQueue = TcSouthQueue;
            EastWest = TcEastWest;
            JpStyle = TcJpStyle;
            RedAssignment = TcRedAssignment;
            LightRampant = TcLightRampant;
            Relativity = TcRelativity;
            Apocalypse = TcApocalypse;
            ApocalypseBaitTank = TcApocalypseBaitTank;
            HalfReference = TcHalfReference;
            Half = TcHalf;
            Darklit = TcDarklit;
            SquareSwap = TcSquareSwap;
            Crystal = TcCrystal;
            RedPriority = TcRedPriority;
            SelfMark = TcSelfMark;
        }
    }
}
