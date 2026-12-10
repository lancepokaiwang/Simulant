namespace Simulant.Simulation.Mechanics
{
    /// <summary>一次機制失誤要給的懲罰。</summary>
    internal enum PenaltyKind
    {
        /// <summary>不處罰（成功、目標已陣亡而略過，或分攤人數足夠只是名單不符）。</summary>
        None,
        /// <summary>吃到的人與造成失誤的人陣亡。</summary>
        Death,
        /// <summary>參與者附加一層死亡刻印（繁中服客戶端顯示的名稱待確認）；疊到第二層陣亡。</summary>
        MortalityMark,
        /// <summary>吃到的人附加傷害降低。</summary>
        DamageDown
    }

    /// <summary>
    /// 「失誤致死」開啟時的懲罰規則（繁中服分支新增，規則依使用者說明）。
    /// 只有判斷，不碰遊戲，方便單元測試；實際附加狀態與陣亡由預設執行。
    /// </summary>
    internal static class FailurePenalty
    {
        /// <summary>要求幾個人以上的範圍判定視為分攤類。</summary>
        internal const int StackMinimum = 2;
        /// <summary>死亡刻印疊到這個層數就陣亡。</summary>
        internal const int FatalMarkStacks = 2;

        /// <param name="success">判定是否成功。</param>
        /// <param name="skipped">機制因目標陣亡而沒有發生。</param>
        /// <param name="fatal">失敗級別是否為致命。</param>
        /// <param name="minimumPlayers">判定要求的最少人數；不是範圍判定或沒有要求時為 null。</param>
        /// <param name="participants">實際被判定命中的人數（不含陣亡者）。</param>
        internal static PenaltyKind Decide(bool success, bool skipped, bool fatal, int? minimumPlayers, int participants)
        {
            if (success || skipped)
                return PenaltyKind.None;

            if (fatal)
                return PenaltyKind.Death;

            // 分攤類：人數不足才處罰；人數足夠但站錯組只提示。
            if (minimumPlayers >= StackMinimum)
                return participants < minimumPlayers.Value ? PenaltyKind.MortalityMark : PenaltyKind.None;

            // 單體類的非致命失誤。
            return PenaltyKind.DamageDown;
        }

        /// <summary>刻印疊到這個層數時是否陣亡。</summary>
        internal static bool MarkIsFatal(int stacks) => stacks >= FatalMarkStacks;
    }
}
