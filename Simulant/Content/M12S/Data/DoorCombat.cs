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
        /// <summary>打到人就附加的易傷與耐性降低〔FF Logs：附加次數和命中次數相同〕。機制自己給的不在這裡。</summary>
        internal static readonly AfflictionTable Afflictions = new AfflictionTable
        {
            OnHit = new Dictionary<uint, (ushort, float)>
            {
                [46250] = (2941, 1.96f), [46254] = (2941, 1.96f), // 引爆細胞的分散與分攤
                [47545] = (2941, 1.96f), [46292] = (2941, 1.96f), [46293] = (2941, 1.96f), // 細胞轟炸、喋血
                [46260] = (2941, 8.96f), // 細胞連線拉斷
                [46251] = (2941, 4.96f), // 分裂災變
                [46248] = (2941, 1.96f), // 滴液災變；坦克吃完分裂災變 2.5 秒內又中就陣亡〔FF Logs〕
                [46252] = (3935, 1.96f), // 致死細胞的分散
                [46256] = (3935, 3.96f), // 細胞飛散的分散；0.2 秒後的塔不給
                [46255] = (4149, 14.96f), // 被觸手扇形打到
                [46258] = (4149, 14.91f), // 落點沒人踩的爆炸
            },
            // 肉塊爆炸：帶著連線拉斷的易傷被炸到，兩次都陣亡〔FF Logs〕。
            AlsoLethal = new HashSet<uint> { 46239 }
        };

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [4149] = 1004149 };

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
