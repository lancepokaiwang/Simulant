namespace Simulant.UI
{
    /// <summary>
    /// 繁中服分支（2026-12-19）：自動重新載入場地（停止後、下一輪開始前，見 PresetControl.ReloadZoneAsync）的結果。
    /// 原本是 PresetControl 裡的私有列舉，審查建議抽出來和下面的判斷一起做單元測試。
    /// </summary>
    internal enum ZoneReloadResult
    {
        /// <summary>重新載入區域並進入了開始階段。</summary>
        Reloaded,
        /// <summary>沒有動到區域（不在模擬區域、區域不同、正在切換等，原因已經記成警告）。</summary>
        Skipped,
        /// <summary>重新載入區域或進入階段沒有完成。</summary>
        Failed,
        /// <summary>重新載入完成，但期間有停止（停止版本變了）。</summary>
        Cancelled
    }

    /// <summary>繁中服分支（2026-12-19）：使用者停止後，記下的重新載入要怎麼處理（見 <see cref="ZoneReloadRules.ChooseStopTarget"/>）。</summary>
    internal enum StopReloadTarget
    {
        /// <summary>重新載入到要求的那一輪的預設的開始階段。</summary>
        RequestingPreset,
        /// <summary>重新載入到介面上目前選的預設的開始階段。</summary>
        SelectedPreset,
        /// <summary>這次不重新載入，要求留給下一次開始前處理。</summary>
        Defer
    }

    /// <summary>
    /// 繁中服分支（2026-12-19）：自動重新載入場地的純邏輯，不碰遊戲與 WinForms，給 Simulant.Tests 連結編譯測試。
    /// </summary>
    internal static class ZoneReloadRules
    {
        /// <summary>
        /// 記下的重新載入要求是否仍要做：記下時存的是那一輪開始時的世界序號，之後區域重新載入、換過區域或切換遊戲行程
        /// （世界序號加一）就不用再做。
        /// </summary>
        internal static bool IsPendingCurrent(int recordedWorld, int currentWorld)
            => recordedWorld == currentWorld;

        /// <summary>
        /// 開始前重新載入的結果對應到要不要繼續開始（Proceed）、是不是已經進入了這次要開始的預設的開始階段（PhaseReady，
        /// 呼叫端要重新讀世界序號、重複上場不用再準備階段）。Skipped 沒有動到區域，照原本的做法開始；Failed、Cancelled 取消這次開始。
        /// </summary>
        internal static (bool Proceed, bool PhaseReady) DecideStart(ZoneReloadResult result)
        {
            switch (result)
            {
                case ZoneReloadResult.Reloaded:
                    return (true, true);
                case ZoneReloadResult.Skipped:
                    return (true, false);
                default:
                    return (false, false);
            }
        }

        /// <summary>
        /// 使用者停止時，記下的重新載入要載入到哪個預設的開始階段。
        /// 停止前有會話：要求就是這一輪記下的，載入到那一輪的預設（重播時是重播自己建立的實例，不一定是介面上的預設）。
        /// 停止前沒有會話：要求是之前換預設（LoadPreset）等清理時記下的，介面上可能已經換成別的預設；
        /// 介面上選的預設在同一個區域時載入到它，和介面、區域面板一致。沒有選預設或區域不同時這次不載入，留給下一次開始前處理
        /// （載入到舊預設的階段會和介面上選的不一致）。
        /// </summary>
        /// <param name="selectedTerritoryId">介面上選的預設的區域；沒有選預設時為 null。</param>
        internal static StopReloadTarget ChooseStopTarget(bool hadSession, int requestingTerritoryId, int? selectedTerritoryId)
        {
            if (hadSession)
                return StopReloadTarget.RequestingPreset;
            return selectedTerritoryId == requestingTerritoryId ? StopReloadTarget.SelectedPreset : StopReloadTarget.Defer;
        }

        /// <summary>
        /// 重新載入區域（世界序號 worldBefore → worldAfter）後，「重複上場」的上一場要不要帶到新的世界序號：
        /// 上一場是在重新載入前的這個世界開始的才帶，否則照舊（CanRetry 本來就是 false 的不因為重新載入變成可以重複上場）。
        /// </summary>
        internal static (int World, int Seed)? CarryAttempt((int World, int Seed)? attempt, int worldBefore, int worldAfter)
            => attempt.HasValue && attempt.Value.World == worldBefore ? (worldAfter, attempt.Value.Seed) : attempt;
    }
}
