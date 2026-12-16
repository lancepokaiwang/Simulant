using System.Collections.Generic;

namespace Simulant.Simulation.Stats
{
    /// <summary>
    /// 一個角色在副本裡（同步、隊伍加成、食物之後）和傷害有關的屬性（繁中服分支新增，2026-12-16）。
    /// 只算直接傷害用得到的：主屬性、武器基本性能、信念、堅韌（坦克）、暴擊、直擊。種族加成當 0（〔推論〕最多 3 點，影響不到 0.1%）。
    /// </summary>
    internal sealed class CombatProfile
    {
        private const int TenParam = 19, DhParam = 22, CritParam = 27, DetParam = 44;

        internal CombatProfile(int jobModifier, bool tank, int main, int weaponDamage, int determination, int crit, int directHit, int tenacity)
        {
            JobModifier = jobModifier;
            Tank = tank;
            Main = main;
            WeaponDamage = weaponDamage;
            Determination = determination;
            Crit = crit;
            DirectHit = directHit;
            Tenacity = tenacity;
        }

        /// <summary>職業的主屬性係數（ClassJob 表的 ModifierStrength 等）。</summary>
        internal int JobModifier { get; }
        internal bool Tank { get; }
        internal int Main { get; }
        internal int WeaponDamage { get; }
        internal int Determination { get; }
        internal int Crit { get; }
        internal int DirectHit { get; }
        internal int Tenacity { get; }

        /// <summary>不含暴擊、直擊的倍率：主屬性 × 武器 × 信念 × 堅韌（只有坦克）。</summary>
        internal double NonCritMultiplier
            => CombatStatMath.MainStatMultiplier(Main, Tank)
               * CombatStatMath.WeaponDamageMultiplier(WeaponDamage, JobModifier)
               * CombatStatMath.DeterminationMultiplier(Determination)
               * (Tank ? CombatStatMath.TenacityMultiplier(Tenacity) : 1);

        /// <summary>含暴擊、直擊期望值的倍率（比較用）。</summary>
        internal double ExpectedMultiplier => NonCritMultiplier * CombatStatMath.ExpectedCritDirectHit(Crit, DirectHit);

        /// <summary>
        /// 從裝備合計算出：主屬性 = 職業基本值 + 裝備，再加隊伍加成；副屬性 = 基本值 + 裝備 + 食物（用加成前的值算，〔XIVGear〕）。
        /// </summary>
        /// <param name="mainParam">職業的主屬性（BaseParam 1 力量、2 靈巧、4 智力、5 精神）。</param>
        /// <param name="weaponParam">武器基本性能（12 物理、13 魔法）。</param>
        /// <param name="gear">同步後的裝備合計（GearSync.Total）。</param>
        /// <param name="food">料理；null 為不吃。</param>
        internal static CombatProfile Build(int jobModifier, bool tank, int mainParam, int weaponParam,
            IReadOnlyDictionary<int, int> gear, FoodItem food)
        {
            int Gear(int param) => gear != null && gear.TryGetValue(param, out var value) ? value : 0;
            int Sub(int param, int baseValue)
            {
                var start = baseValue + Gear(param);
                return start + (food?.BonusFor(param, start) ?? 0);
            }

            var main = CombatStatMath.WithPartyBonus(CombatStatMath.BaseMainStat(jobModifier) + Gear(mainParam));
            return new CombatProfile(jobModifier, tank, main, Gear(weaponParam),
                Sub(DetParam, CombatStatMath.BaseDetermination), Sub(CritParam, CombatStatMath.BaseSubStat),
                Sub(DhParam, CombatStatMath.BaseSubStat), Sub(TenParam, CombatStatMath.BaseSubStat));
        }

        public override string ToString()
            => $"主屬性 {Main}、武器基本性能 {WeaponDamage}、信念 {Determination}、暴擊 {Crit}、直擊 {DirectHit}" + (Tank ? $"、堅韌 {Tenacity}" : string.Empty);
    }
}
