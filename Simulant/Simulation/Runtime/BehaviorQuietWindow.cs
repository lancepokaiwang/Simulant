using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 模擬隊員的「停手時段」（繁中服分支（2026-12-19）新增，絕亞 P4 行動／靜止命令：〔攻略〕靜止命令判定那一刻
    /// 不能移動、轉身、用技能或普攻，模擬隊員要看得出在那段時間完全不動）。
    /// 時段 [From, Until] 用會話的絕對秒數（和排程器、MoveForMechanic 的時間相同），到 Until 自動失效，不需要另外恢復。
    /// 從呼叫 SimActor.HoldStill 起到 Until 為止，SimActorBehaviorController 不轉向目標、不閒晃、不回近戰；
    /// 出手只擋「會碰到 [From, Until]」的動作，所以時段開始前還能照常攻擊一陣子。
    /// 不依賴遊戲記憶體，Simulant.Tests 有單元測試。
    /// </summary>
    internal readonly struct BehaviorQuietWindow
    {
        /// <summary>
        /// 出手後動作還要持續多久（秒），加在讀條秒數後面判斷會不會碰到停手時段。〔自訂〕
        /// 瞬發戰技的出招動作約 0.6 秒（PlayerActionRules 查不到表時的動畫鎖）；
        /// 模擬隊員的讀條在讀條條結束後 0.3 秒出招（SimActor.Cast）。取 0.7 秒當折衷。
        /// </summary>
        internal const double ActionTailSeconds = 0.7;

        internal BehaviorQuietWindow(double from, double until)
        {
            From = from;
            Until = until;
        }

        /// <summary>停手時段開始（會話絕對秒數）。</summary>
        internal double From { get; }

        /// <summary>停手時段結束（會話絕對秒數）；到這一刻自動失效。</summary>
        internal double Until { get; }

        /// <summary>沒有停手時段（預設值）：任何時刻都不生效，行為與原本相同。</summary>
        internal static BehaviorQuietWindow None => new BehaviorQuietWindow(double.NegativeInfinity, double.NegativeInfinity);

        /// <summary>
        /// 這一刻是否還在停手的影響範圍內：從呼叫起（包含時段開始前的準備期）到 Until 為止。
        /// 這段時間不轉向目標、不閒晃、不回近戰。
        /// </summary>
        internal bool InEffect(double now) => now < Until;

        /// <summary>
        /// 現在開始一個讀條 <paramref name="castSeconds"/> 秒（瞬發為 0）的動作，會不會碰到停手時段；會碰到就不開始。
        /// 已經在讀的條不受影響（不打斷）。
        /// </summary>
        internal bool BlocksAction(double now, double castSeconds)
            => now < Until && now + Math.Max(0, castSeconds) + ActionTailSeconds > From;

        /// <summary>
        /// 加上一段新的停手時段。舊的時段還沒到期時取兩段的聯集（只會變長、不會縮短，兩次呼叫的時段之間也停手）；
        /// 已經到期時直接換成新的時段。
        /// </summary>
        internal BehaviorQuietWindow Merge(double now, double from, double until)
            => InEffect(now)
                ? new BehaviorQuietWindow(Math.Min(From, from), Math.Max(Until, until))
                : new BehaviorQuietWindow(from, until);

        /// <summary>參數檢查：兩個時間都要是有限數，而且結束不能早於開始。</summary>
        internal static bool IsValid(double from, double until)
            => !double.IsNaN(from) && !double.IsInfinity(from) && !double.IsNaN(until) && !double.IsInfinity(until) && until >= from;
    }
}
