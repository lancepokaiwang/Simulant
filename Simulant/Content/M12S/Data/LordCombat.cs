using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.M12S.Data
{
    /// <summary>
    /// 繁中服分支：本體「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_heavyweight_combat.py 產生在 LordCombatData，
    /// 這裡放手動補上的部分。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class LordCombat
    {
        // 雙重飛踢第一刀：紀錄裡都是一人開無敵承受，未減傷約是坦克血量的 4 倍〔FF Logs〕。兩人分攤時各吃一半。
        private static readonly IncomingHit Sobat = new IncomingHit(4.0, 10.0, false);

        internal static readonly CombatData Data = new CombatData
        {
            Jobs = LordCombatData.Jobs,
            MaxHp = LordCombatData.MaxHp,
            ActionDamage = LordCombatData.ActionDamage,
            JobAverage = LordCombatData.JobAverage,
            PlayerHeal = LordCombatData.PlayerHeal,
            ShieldSize = LordCombatData.ShieldSize,
            Statuses = LordCombatData.Statuses,
            Heals = LordCombatData.Heals,
            IgnoreBossDebuffs = LordCombatData.IgnoreBossDebuffs,
            Hits = new Dictionary<uint, IncomingHit>(LordCombatData.Hits)
            {
                [46369] = Sobat, [46370] = Sobat, [46371] = Sobat, [46372] = Sobat,
                // 重播的攤：紀錄裡四運是兩人與六人分攤，換算成二運的四人分攤〔FF Logs〕。
                [48733] = new IncomingHit(0.34, 0.85, false)
            },
            // 紀錄裡正常分攤的人數；人數不同時每人的傷害照比例變。
            Shared = new Dictionary<uint, int>
            {
                [46302] = 2, [46312] = 4, [46361] = 4, [48733] = 4, [46381] = 4, [46384] = 2, [46369] = 1, [46370] = 1, [46371] = 1, [46372] = 1
            }
        };
    }
}
