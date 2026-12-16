using System;

namespace Simulant.Simulation.Stats
{
    /// <summary>
    /// 練習者每一下傷害的倍率（繁中服分支新增，2026-12-16，使用者選 B「照機率隨機」）。
    /// 紀錄裡同技能的平均傷害已經含紀錄那些人的暴擊、直擊，所以：
    /// 倍率 = (你的非暴擊倍率 ÷ 參考的) × 暴擊項 × 直擊項 × U(0.95, 1.05)。
    /// 暴擊項：保證暴擊時為 你的暴擊倍率 ÷ 參考的暴擊倍率；否則照你的暴擊率擲骰（暴擊時乘你的暴擊倍率），再除以參考的暴擊期望值。
    /// 直擊項：保證直擊時為 1；否則照你的直擊率擲骰（直擊時 1.25），再除以參考的直擊期望值。
    /// 每一下固定用三個亂數（暴擊、直擊、浮動），順序不變。
    /// </summary>
    internal sealed class DamageScaler
    {
        private readonly double _critChance;
        private readonly double _critMultiplier;
        private readonly double _directHitChance;
        private readonly double _referenceCritMultiplier;
        private readonly double _referenceExpectedCrit;
        private readonly double _referenceExpectedDirectHit;

        internal DamageScaler(CombatProfile you, CombatProfile reference)
        {
            You = you ?? throw new ArgumentNullException(nameof(you));
            Reference = reference ?? throw new ArgumentNullException(nameof(reference));
            BaseRatio = you.NonCritMultiplier / reference.NonCritMultiplier;
            _critChance = CombatStatMath.CritChance(you.Crit);
            _critMultiplier = CombatStatMath.CritMultiplier(you.Crit);
            _directHitChance = CombatStatMath.DirectHitChance(you.DirectHit);
            _referenceCritMultiplier = CombatStatMath.CritMultiplier(reference.Crit);
            _referenceExpectedCrit = CombatStatMath.ExpectedCrit(reference.Crit);
            _referenceExpectedDirectHit = CombatStatMath.ExpectedDirectHit(reference.DirectHit);
        }

        internal CombatProfile You { get; }
        internal CombatProfile Reference { get; }

        /// <summary>不含暴擊、直擊的比值。</summary>
        internal double BaseRatio { get; }

        /// <summary>沒有保證暴擊、直擊時，平均每一下的倍率。</summary>
        internal double ExpectedMultiplier
            => BaseRatio * CombatStatMath.ExpectedCrit(You.Crit) / _referenceExpectedCrit
               * CombatStatMath.ExpectedDirectHit(You.DirectHit) / _referenceExpectedDirectHit;

        /// <summary>擲一下。forcedCrit、forcedDirectHit：技能本身保證暴擊、直擊（傷害效果已標好）。</summary>
        internal (double Multiplier, bool Crit, bool DirectHit) Roll(Random random, bool forcedCrit, bool forcedDirectHit)
        {
            var critRoll = random.NextDouble();
            var directHitRoll = random.NextDouble();
            var varianceRoll = random.NextDouble();

            var crit = forcedCrit || critRoll < _critChance;
            var critFactor = forcedCrit
                ? _critMultiplier / _referenceCritMultiplier
                : (crit ? _critMultiplier : 1) / _referenceExpectedCrit;

            var directHit = forcedDirectHit || directHitRoll < _directHitChance;
            var directHitFactor = forcedDirectHit
                ? 1
                : (directHit ? CombatStatMath.DirectHitMultiplier : 1) / _referenceExpectedDirectHit;

            var variance = 0.95 + 0.1 * varianceRoll;
            return (BaseRatio * critFactor * directHitFactor * variance, crit, directHit);
        }
    }
}
