using System;

namespace Simulant.Simulation.Stats
{
    /// <summary>
    /// 等級 100 的戰鬥屬性公式（繁中服分支新增，2026-12-16，依輸出扣血照自己的屬性用）。
    /// 公式與常數取自〔XIVGear〕xiv-gear-planner 的 xivmath.ts、xivconstants.ts（等級 100：主屬性基本值 440、副屬性基本值 420、
    /// levelDiv 2780、主屬性係數坦克 190 其他 237）；裝備上限的算法取自 datamanager_new.ts 的 statCapWithJob。
    /// 全部用整數運算取整，避免浮點誤差（例如 4980 × 1.05）。
    /// </summary>
    internal static class CombatStatMath
    {
        internal const int MainStatBase = 440;
        internal const int BaseSubStat = 420;
        /// <summary>信念與信仰的基本值（等級 100）。</summary>
        internal const int BaseDetermination = 440;
        internal const int LevelDiv = 2780;
        /// <summary>直擊的傷害倍率。</summary>
        internal const double DirectHitMultiplier = 1.25;
        /// <summary>隊伍加成（五種職能齊全）：主屬性與耐力 +5%。</summary>
        internal const int PartyBonusPercent = 5;

        /// <summary>職業的主屬性基本值：floor(440 × 職業係數 / 100)。</summary>
        internal static int BaseMainStat(int jobModifier) => (int)FloorDiv(MainStatBase * (long)jobModifier, 100);

        /// <summary>主屬性倍率：(trunc(係數 × (主屬性 − 440) / 440) + 100) / 100，最低 0。坦克係數 190，其他 237。</summary>
        internal static double MainStatMultiplier(int main, bool tank)
        {
            var power = tank ? 190L : 237L;
            // C# 的整數除法往零取整，和 JavaScript 的 Math.trunc 相同。
            var value = power * (main - MainStatBase) / MainStatBase + 100;
            return Math.Max(0, value) / 100.0;
        }

        /// <summary>武器倍率：floor(440 × 職業主屬性係數 / 1000 + 基本性能) / 100。</summary>
        internal static double WeaponDamageMultiplier(int weaponDamage, int jobModifier)
            => FloorDiv(MainStatBase * (long)jobModifier + 1000L * weaponDamage, 1000) / 100.0;

        /// <summary>信念倍率：(1000 + floor(140 × (信念 − 440) / 2780)) / 1000。</summary>
        internal static double DeterminationMultiplier(int determination)
            => (1000 + FloorDiv(140L * (determination - BaseDetermination), LevelDiv)) / 1000.0;

        /// <summary>堅韌倍率（只有坦克）：(1000 + floor(112 × (堅韌 − 420) / 2780)) / 1000。</summary>
        internal static double TenacityMultiplier(int tenacity)
            => (1000 + FloorDiv(112L * (tenacity - BaseSubStat), LevelDiv)) / 1000.0;

        /// <summary>暴擊率：floor(200 × (暴擊 − 420) / 2780 + 50) / 1000。</summary>
        internal static double CritChance(int crit)
            => FloorDiv(200L * (crit - BaseSubStat) + 50L * LevelDiv, LevelDiv) / 1000.0;

        /// <summary>暴擊倍率：(1400 + floor(200 × (暴擊 − 420) / 2780)) / 1000。</summary>
        internal static double CritMultiplier(int crit)
            => (1400 + FloorDiv(200L * (crit - BaseSubStat), LevelDiv)) / 1000.0;

        /// <summary>直擊率：floor(550 × (直擊 − 420) / 2780) / 1000，最低 0。</summary>
        internal static double DirectHitChance(int directHit)
            => Math.Max(0, FloorDiv(550L * (directHit - BaseSubStat), LevelDiv)) / 1000.0;

        /// <summary>暴擊的期望倍率：1 + 暴擊率 × (暴擊倍率 − 1)。</summary>
        internal static double ExpectedCrit(int crit) => 1 + CritChance(crit) * (CritMultiplier(crit) - 1);

        /// <summary>直擊的期望倍率：1 + 直擊率 × 0.25。</summary>
        internal static double ExpectedDirectHit(int directHit) => 1 + DirectHitChance(directHit) * (DirectHitMultiplier - 1);

        /// <summary>暴擊與直擊合計的期望倍率。</summary>
        internal static double ExpectedCritDirectHit(int crit, int directHit) => ExpectedCrit(crit) * ExpectedDirectHit(directHit);

        /// <summary>加上隊伍加成：floor(值 × 1.05)。</summary>
        internal static int WithPartyBonus(int value) => (int)FloorDiv(value * (100L + PartyBonusPercent), 100);

        /// <summary>食物的加成：min(上限, floor(加成前的值 × 百分比 / 100))。〔XIVGear〕食物用隊伍加成前的值計算。</summary>
        internal static int FoodBonus(int start, int percent, int max)
            => (int)Math.Min(max, FloorDiv(start * (long)percent, 100));

        /// <summary>
        /// 裝備某個屬性的上限：round(floor(floor(品級修正 × MeldParam / 100) × 部位百分比 / 100) / 10)。
        /// 品級修正取自 ItemLevel 表（該品級、該屬性），MeldParam 取自 BaseParam 表（索引為物品的 BaseParamModifier），部位百分比取自 BaseParam 表。
        /// 最後的四捨五入照 JavaScript 的 Math.round（.5 往上）。
        /// </summary>
        internal static int StatCap(int ilvlModifier, int meldParam, int slotPercent)
        {
            var scaled = FloorDiv(FloorDiv(ilvlModifier * (long)meldParam, 100) * slotPercent, 100);
            return (int)FloorDiv(scaled * 10 + 50, 100);
        }

        /// <summary>往負無限大取整的整數除法（b 為正）。</summary>
        internal static long FloorDiv(long a, long b)
        {
            var q = a / b;
            return (a % b != 0 && (a < 0) != (b < 0)) ? q - 1 : q;
        }
    }
}
