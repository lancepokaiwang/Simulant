using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.M12S.Data
{
    /// <summary>
    /// 繁中服分支：門神「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_heavyweight_combat.py 產生在 DoorCombatData，
    /// 這裡放手動補上的部分。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class DoorCombat
    {
        internal static readonly CombatData Data = new CombatData
        {
            Jobs = DoorCombatData.Jobs,
            MaxHp = DoorCombatData.MaxHp,
            ActionDamage = DoorCombatData.ActionDamage,
            JobAverage = DoorCombatData.JobAverage,
            PlayerHeal = DoorCombatData.PlayerHeal,
            ShieldSize = DoorCombatData.ShieldSize,
            Statuses = DoorCombatData.Statuses,
            Heals = DoorCombatData.Heals,
            IgnoreBossDebuffs = DoorCombatData.IgnoreBossDebuffs,
            // 濺血的中位數會讓紀錄裡活著的 D2 差 5% 被打死，調低到剛好活下來〔推論〕。
            Hits = new Dictionary<uint, IncomingHit>(DoorCombatData.Hits) { [47558] = new IncomingHit(0.323, 0.8, false) },
            // 紀錄裡正常分攤的人數；少人時每人的傷害照比例提高。
            Shared = new Dictionary<uint, int> { [46254] = 4, [46293] = 4, [47545] = 6 }
        };
    }
}
