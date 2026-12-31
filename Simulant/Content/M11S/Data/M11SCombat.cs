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
                [46171] = 2, [47038] = 4, [46174] = 8
            },
            // 碎心踢：單吃約是血量上限的 1.6 倍（三場 15 下），兩位坦克分攤時每人最多 0.59〔FF Logs〕。首領疊的傷害提升已經包含在內。
            // 非坦克沒有單吃的紀錄，4 是〔推論〕。
            ByVictims = new Dictionary<(uint, int), IncomingHit>
            {
                [(46174, 1)] = new IncomingHit(1.6, 4, false), [(46174, 2)] = new IncomingHit(0.59, 2, false)
            }
        };
        /// <summary>打到人就附加的易傷與耐性降低〔FF Logs：附加次數和命中次數相同〕。機制自己給的不在這裡。</summary>
        internal static readonly AfflictionTable Afflictions = new AfflictionTable
        {
            OnHit = new Dictionary<uint, (ushort, float)>
            {
                [46091] = (2940, 1.96f), [46092] = (2940, 1.96f), [46095] = (2940, 1.96f), [46096] = (2940, 1.96f), // 兩種開場死刑與分攤
                [46107] = (2940, 1.96f), [46108] = (2940, 1.96f), [46109] = (2940, 1.96f), // 三種武器的範圍
                [46100] = (2941, 2.96f), [46116] = (2941, 2.96f), [46119] = (2941, 2.96f), // 彗星、霸王颶風、強風
                [46134] = (2941, 2.96f), [46138] = (2941, 2.96f), // 奪命鏈、大火
                [46147] = (2941, 2.96f), [46151] = (2941, 2.96f), // 平臺上的連線直線與火焰吐息
                [46171] = (2941, 2.96f), [47038] = (2941, 2.96f), // 四向與二向回旋火
                [46153] = (2941, 0.96f), // 重隕石
            },
            // 王者隕石震兩道同時打到：第二道是平常的六倍，兩個人都陣亡〔FF Logs〕。其他火屬性招式沒有被火抗性降低加重（四向回旋火 3 次）〔FF Logs〕。
            Weakness = new Dictionary<uint, ushort> { [46169] = 2937 }
        };

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [Burn] = 1003065, [3066] = 1003066 };
    }
}
