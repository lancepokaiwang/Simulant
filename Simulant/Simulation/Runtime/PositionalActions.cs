namespace Simulant.Simulation.Runtime
{
    /// <summary>繁中服分支（2026-12-23）新增：演出循環用的身位表，以及近戰隊員何時可以用遠程攻擊。不依賴遊戲記憶體。</summary>
    internal static class PositionalActions
    {
        /// <summary>〔自訂〕離開近戰範圍（以及還要留在外面）超過這個秒數才用遠程攻擊，約一個技能循環。</summary>
        internal const double DistantAfterSeconds = 2.5;

        /// <summary>技能的身位要求；沒有身位的技能回傳 <see cref="AttackSide.None"/>。</summary>
        internal static AttackSide SideOf(uint actionId)
        {
            // 〔遊戲資料〕繁中服 ActionTransient，2026-12-23
            switch (actionId)
            {
                case 56:    // 武僧
                case 3554:  // 龍騎
                case 3563:  // 忍者
                case 7482:  // 武士
                case 24382: // 奪魂
                case 34610: // 毒蛇
                    return AttackSide.Flank;
                case 66:    // 武僧
                case 88:    // 龍騎
                case 3556:  // 龍騎
                case 2255:  // 忍者
                case 7481:  // 武士
                case 24383: // 奪魂
                case 34612: // 毒蛇
                    return AttackSide.Rear;
                default:
                    return AttackSide.None;
            }
        }

        /// <summary>
        /// 近戰隊員在範圍外時是否該用遠程攻擊：已經離開夠久、還要在外面夠久，而且不是正在跑回去。
        /// </summary>
        /// <param name="now">目前時刻（秒）。</param>
        /// <param name="outsideSince">離開近戰範圍的時刻；在範圍內時為正無限大。</param>
        /// <param name="stayUntil">目前走位要求留在外面到何時；沒有走位時傳 <paramref name="now"/>。</param>
        /// <param name="returning">是否正在跑回近戰位置。</param>
        internal static bool UseDistant(double now, double outsideSince, double stayUntil, bool returning)
            => !returning && now - outsideSince >= DistantAfterSeconds && stayUntil - now >= DistantAfterSeconds;

        /// <summary>
        /// 目前的走位要求留在近戰範圍外到何時。沒有走位（<paramref name="holdUntil"/> 為 null），或目的地就在範圍內時，都等於馬上要回去。
        /// </summary>
        /// <param name="destinationGap">目的地離首領碰撞圈的距離，已扣掉自己的碰撞半徑。</param>
        internal static double StayOutsideUntil(double now, double? holdUntil, double destinationGap)
            => holdUntil.HasValue && destinationGap > UptimeGeometry.MeleeReach ? holdUntil.Value : now;
    }
}
