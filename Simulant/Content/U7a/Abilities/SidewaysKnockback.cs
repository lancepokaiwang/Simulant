using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Abilities
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1 火直線的第二段：以南北中線為界，把全隊往東、西兩側擊退（繁中服分支新增）。
    /// 光輪召喚與踩塔共用這一份，差別只有特效的技能與輔助施法者、擊退距離、能否用防擊退技能抵銷。
    /// </summary>
    internal static class SidewaysKnockback
    {
        private const float Duration = 0.8f;

        /// <param name="helper">播放特效的輔助施法者編號。</param>
        /// <param name="effectHeading">特效的面向。</param>
        /// <param name="ignoreImmunity">為 true 時防擊退技能無效。</param>
        /// <param name="effectOrigin">特效來源。擊退方向仍依場中線判定。</param>
        internal static void Resolve(U7aPreset fight, int helper, ActionId action, float effectHeading, float distance, bool ignoreImmunity, Vector2? effectOrigin = null)
        {
            var party = fight.Scene.Party;
            var center = Scene.Center;
            fight.Scene.PointEffect(helper, action, effectOrigin ?? center, effectHeading, party);
            // 站在中線上的人算東側。
            var east = party.Where(actor => actor.Pos.X >= center.X).ToArray();
            var west = party.Where(actor => actor.Pos.X < center.X).ToArray();
            if (east.Length != 0)
                SimKnockback.Resolve(fight.Scheduler, east, KnockbackEffect.Directional((float)(Math.PI / 2), distance, Duration), ignoreImmunity: ignoreImmunity);
            if (west.Length != 0)
                SimKnockback.Resolve(fight.Scheduler, west, KnockbackEffect.Directional((float)(-Math.PI / 2), distance, Duration), ignoreImmunity: ignoreImmunity);
        }
    }
}
