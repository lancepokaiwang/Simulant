using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.M11S.Data
{
    /// <summary>
    /// 繁中服分支：第三層「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_heavyweight_combat.py 產生在 M11SCombatData，
    /// 這裡放手動補上的部分。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class M11SCombat
    {
        internal const ushort Burn = 3065;

        internal static readonly CombatData Data = new CombatData
        {
            Jobs = M11SCombatData.Jobs,
            MaxHp = M11SCombatData.MaxHp,
            ActionDamage = M11SCombatData.ActionDamage,
            JobAverage = M11SCombatData.JobAverage,
            PlayerHeal = M11SCombatData.PlayerHeal,
            ShieldSize = M11SCombatData.ShieldSize,
            Statuses = M11SCombatData.Statuses,
            Heals = M11SCombatData.Heals,
            Hits = M11SCombatData.Hits,
            // 紀錄裡正常分攤的人數；少人時每人的傷害照比例提高。
            Shared = new Dictionary<uint, int>
            {
                [46091] = 2, [46096] = 6, [46101] = 8, [46107] = 8, [46109] = 4, [46116] = 2, [46124] = 2, [46138] = 4, [46153] = 4, [46167] = 2,
                [46171] = 2, [47038] = 4
            }
        };
        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [Burn] = 1003065 };
    }
}
