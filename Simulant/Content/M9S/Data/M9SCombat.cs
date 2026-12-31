using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：第一層「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_m9s_combat.py 產生在 M9SCombatData，
    /// 這裡放手動補上的部分與小怪的規則。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class M9SCombat
    {
        internal const ushort Bleed = 2942, InsideLeak = 3073, AfterLeak = 3074, Burn = 4149;
        /// <summary>持續傷害 4149 的秒數〔FF Logs〕。</summary>
        internal const float BurnSeconds = 15;

        internal static readonly CombatData Data = Build();

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint>
        {
            [Bleed] = 1002942, [InsideLeak] = 1003074, [AfterLeak] = 1003074, [Burn] = 1004149
        };

        /// <summary>打到人就附加的易傷與耐性降低〔FF Logs：附加次數和命中次數相同〕。機制自己給的不在這裡。</summary>
        internal static readonly AfflictionTable Afflictions = new AfflictionTable
        {
            OnHit = new Dictionary<uint, (ushort, float)>
            {
                [45982] = (2941, 0.96f), [47235] = (2941, 0.96f), // 擴散音波
            }
        };

        /// <summary>棺材機在這之前打不死：第三輪電鋸結束的時間，再早倒下的紀錄沒有看過〔簡化〕。</summary>
        internal const double CoffinFloor = 114.2;
        /// <summary>棺材機一直沒倒時，再前進一次把全員推出場地：起讀與判定的時間〔cactbot〕。</summary>
        internal const double CoffinPush = 126.3, CoffinPushHit = 131.3;
        /// <summary>連枷可以選中後開始讀條，讀完這麼多秒還沒倒就爆炸〔FF Logs：讀條 16 秒〕。</summary>
        internal const double FlailCast = 16;

        internal static DamageCurve Flail(int wave, int side) => M9SCombatData.Flails[wave * 2 + side];

        /// <summary>關著這個位置的籠子有多少血。</summary>
        internal static uint CellHp(int slot) => M9SCombatData.CellHp[slot < 2 ? 0 : slot < 4 ? 1 : 2];

        private static CombatData Build() => new CombatData
        {
            Jobs = M9SCombatData.Jobs,
            MaxHp = M9SCombatData.MaxHp,
            ActionDamage = M9SCombatData.ActionDamage,
            JobAverage = M9SCombatData.JobAverage,
            PlayerHeal = M9SCombatData.PlayerHeal,
            ShieldSize = M9SCombatData.ShieldSize,
            Statuses = M9SCombatData.Statuses,
            Heals = M9SCombatData.Heals,
            Hits = new Dictionary<uint, IncomingHit>(M9SCombatData.Hits)
            {
                // 紀錄裡只有坦克踩過坦克塔。其他人滿血時踩得住〔攻略：Thaliak〕，0.9 是〔推論〕。
                [45963] = new IncomingHit(M9SCombatData.Hits[45963].Tank, 0.9, true)
            },
            Shared = new Dictionary<uint, int> { [45955] = 8, [45983] = 4, [45985] = 4 }
        };
    }
}
