using Simulant.Simulation.Stats;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰依輸出扣血的「紀錄水準」屬性（繁中服分支新增，2026-12-16）。練習者的每一下 = 紀錄平均 × 你的屬性和這組屬性的比值（DamageScaler）。
    /// 紀錄的技能平均（FruDamageData）來自九場通關紀錄的全部 72 人，但 FF Logs 的 combatantinfo 只有上傳者本人有屬性（九場共 9 人：
    /// 武僧 ×2、龍騎、詩人、黑魔、暗騎 ×2、武士、繪靈），大多數職業沒有同職業的資料，所以用下面的做法：
    /// <list type="bullet">
    /// <item>主屬性：ilvl 735 全身上限（FullCapGearMain）減掉上傳者和上限的平均差距（RecordMainDeficit），再加職業基本值與隊伍加成。</item>
    /// <item>武器基本性能：735 的上限 146。〔推論〕紀錄沒有裝備資料，假設紀錄的人用 735 的武器。</item>
    /// <item>副屬性：非坦克用 7 位上傳者的平均，坦克用 2 位暗騎的平均。補師沒有紀錄，用非坦克的值〔推論〕。</item>
    /// </list>
    /// 種族加成當 0（〔推論〕上傳者的種族不明；最多 3 點）。
    /// </summary>
    internal static class FruStatReference
    {
        /// <summary>〔遊戲資料〕ContentFinderCondition 1006（絕 光暗未來殲滅戰）的 ItemLevelSync。</summary>
        internal const int SyncItemLevel = 735;

        /// <summary>
        /// ilvl 735 全身的主屬性上限合計（所有職業相同，MeldParam 100）：雙手 628（或單手 449 + 盾 179）、頭 381、身 605、手 381、腿 605、腳 381、
        /// 耳、頸、腕、戒指 ×2 各 300。〔遊戲資料〕ItemLevel 735 的主屬性修正 4485 與 BaseParam 的部位百分比（已和 735 裝備的實際數值核對）。
        /// </summary>
        internal const int FullCapGearMain = 4481;

        /// <summary>
        /// 〔FF Logs〕8 位上傳者（排除吃了爆發藥的暗騎）的主屬性換算回加隊伍加成前，和 735 全身上限的差距平均 57.9 點
        /// （41.2、38.3、53.7、48.9、41.3、68.7、105.4、66.0）。〔推論〕他們有幾件 730 的裝備。
        /// </summary>
        internal const int RecordMainDeficit = 58;

        /// <summary>參考的武器基本性能（735 的上限）。〔推論〕</summary>
        internal const int ReferenceWeaponDamage = 146;

        /// <summary>〔FF Logs〕7 位非坦克上傳者的平均：信念、暴擊、直擊。</summary>
        internal const int OtherDetermination = 2184, OtherCrit = 2929, OtherDirectHit = 2110;

        /// <summary>〔FF Logs〕2 位暗騎上傳者的平均：信念、暴擊、直擊、堅韌。</summary>
        internal const int TankDetermination = 2582, TankCrit = 3168, TankDirectHit = 879, TankTenacity = 903;

        /// <summary>某個職業的參考屬性。jobModifier：該職業主屬性的係數（ClassJob 表）。</summary>
        internal static CombatProfile Profile(int jobModifier, bool tank)
        {
            var main = CombatStatMath.WithPartyBonus(CombatStatMath.BaseMainStat(jobModifier) + FullCapGearMain - RecordMainDeficit);
            return tank
                ? new CombatProfile(jobModifier, true, main, ReferenceWeaponDamage, TankDetermination, TankCrit, TankDirectHit, TankTenacity)
                : new CombatProfile(jobModifier, false, main, ReferenceWeaponDamage, OtherDetermination, OtherCrit, OtherDirectHit, CombatStatMath.BaseSubStat);
        }
    }
}
