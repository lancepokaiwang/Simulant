using Simulant.Game;
using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 讀條條結束後保持詠唱姿勢的規則（繁中服分支，2026-12-15，使用者回報讀條完常停約一秒才出招）。
    /// 〔FF Logs〕出招的時間和實戰相同；差別在模擬一到讀條時間就收掉詠唱姿勢，首領變回站姿等到出招，
    /// 實戰的詠唱姿勢維持到出招封包到達〔推論，待使用者實測〕。開啟後讀條條結束時先不收，
    /// 等首領下一個動作（出招、移動、播放動作等）的同一刻才收；等不到時保底收掉，避免卡在詠唱姿勢。
    /// 不依賴遊戲記憶體，Simulant.Tests 有單元測試。
    /// </summary>
    internal static class CastPoseHold
    {
        /// <summary>沒有自動結算時，保持詠唱姿勢最多幾秒。〔自訂〕</summary>
        internal const double MinimumFallbackSeconds = 1.0;

        /// <summary>自動結算之後再多等的秒數，讓結算先收掉詠唱姿勢。〔自訂〕</summary>
        private const double AfterEffectMargin = 0.1;

        /// <summary>
        /// 讀條條結束到施放者本人出招的秒數。〔FF Logs〕絕 光暗未來殲滅戰 9 場、92 種讀條的中位數都在 0.26～0.29 秒（黑色光環 0.53 是例外）。
        /// 用在預設沒有另外排本人出招的讀條（U7aPreset.CastFromWithSelfEffect）。
        /// </summary>
        internal const double SelfEffectAfterBar = 0.28;

        /// <summary>讀條沒有被取消、施放者也還沒有做別的動作（仍保持著同一招的詠唱姿勢）時，才補上本人出招。</summary>
        internal static bool ShouldPlaySelfEffect(uint? heldActionId, uint actionId) => actionId != 0 && heldActionId == actionId;

        /// <summary>
        /// 有追加讀條的招式照原作者的順序（結算先播，追加讀條走完才收），不保持。
        /// holdsPose 為 false 的角色（看不到的輔助施法者，見 SimActor.HoldsCastPose）也不保持：它們沒有姿勢可看，
        /// 而收掉讀條時會一併清掉預兆，保持的話結算節點沒碰到它時預兆會多留到保底時間（審查意見，2026-12-15）。
        /// </summary>
        internal static bool ShouldHold(bool enabled, float extraCastSeconds, bool holdsPose)
            => enabled && holdsPose && extraCastSeconds <= 0;

        /// <summary>保底收尾的秒數（從讀條條結束算起）。secondsUntilEffect 是到自動結算的秒數，沒有排自動結算時為 null。</summary>
        internal static double FallbackSeconds(double? secondsUntilEffect)
            => secondsUntilEffect.HasValue
                ? Math.Max(MinimumFallbackSeconds, secondsUntilEffect.Value + AfterEffectMargin)
                : MinimumFallbackSeconds;

        /// <summary>和角色動作有關的 ActorControl：送出前先收掉保持中的詠唱姿勢。</summary>
        internal static bool ReleasesOn(ActorControlCategory category)
        {
            switch (category)
            {
                case ActorControlCategory.PlayActionTimeline:
                case ActorControlCategory.PlayCharacterTimeline:
                case ActorControlCategory.ResetActionTimeline:
                case ActorControlCategory.SetAnimationState:
                case ActorControlCategory.SetModelState:
                case ActorControlCategory.SetRenderVisibility:
                case ActorControlCategory.WarpWithAnimation:
                case ActorControlCategory.PlayRemoteTimelineMove:
                case ActorControlCategory.CancelCast:
                    return true;
                default:
                    return false;
            }
        }
    }
}
