using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：極 護鎖刃龍狩獵戰「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_heavyweight_combat.py 產生在 ArkveldCombatData，
    /// 這裡放手動補上的規則。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class ArkveldCombat
    {
        /// <summary>
        /// 易傷：被要躲的範圍打到、漏塔時附加，60 秒，可以疊到 8 層；這個副本不給傷害降低〔FF Logs：9 場〕。
        /// 每一層讓承受的傷害多 15%（1 層 1.15、2 層 1.30、3 層 1.44、4 層 1.60、7 層 2.07 倍）〔FF Logs：538 下〕。
        /// </summary>
        internal const ushort Vulnerable = 1789;
        internal const float VulnerableSeconds = 60;
        /// <summary>狀態表的層數上限〔遊戲資料〕。</summary>
        internal const int VulnerableStacks = 8;
        internal const double PerVulnerable = 0.15;

        /// <summary>護龍威壓：護龍亂擊後全員都有，一直到結束。每 3 秒扣一次血，承受的傷害多 5%〔FF Logs：9 場〕。</summary>
        internal const ushort Pressure = 4574;
        internal const double PressureTaken = 0.05;

        internal static readonly CombatData Data = Build();

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [Pressure] = 1004574 };

        /// <summary>
        /// 打到人就附加的易傷，和命中次數相同〔FF Logs〕。分攤與龍光擴散給魔法易傷 2 秒，八連跳落地給物理易傷 9 秒；
        /// 帶著物理易傷再被跳到或劈到，傷害是平常的 11～12 倍（82 萬～137 萬，6 下），當場陣亡〔FF Logs〕；魔法易傷照規則 2 處理。
        /// </summary>
        internal static readonly AfflictionTable Afflictions = new AfflictionTable
        {
            OnHit = new Dictionary<uint, (ushort, float)>
            {
                [43906] = (2941, 2), [43907] = (2941, 2), [43932] = (2941, 2), [43956] = (2940, 9), [43959] = (2940, 9)
            }
        };

        private static CombatData Build() => new CombatData
        {
            Jobs = ArkveldCombatData.Jobs,
            MaxHp = ArkveldCombatData.MaxHp,
            ActionDamage = ArkveldCombatData.ActionDamage,
            JobAverage = ArkveldCombatData.JobAverage,
            PlayerHeal = ArkveldCombatData.PlayerHeal,
            ShieldSize = ArkveldCombatData.ShieldSize,
            Statuses = ArkveldCombatData.Statuses,
            Heals = ArkveldCombatData.Heals,
            Hits = new Dictionary<uint, IncomingHit>(ArkveldCombatData.Hits)
            {
                // 狂暴的最後一下是血量上限的 35～54 倍〔FF Logs：4 場〕。
                [44878] = new IncomingHit(35, 45, false)
            },
            // 分攤：3 人 0.75、4 人 0.56，總量不變。單分攤 6～7 人時約 0.64、8 人 0.56〔FF Logs〕。
            Shared = new Dictionary<uint, int> { [43906] = 4, [43907] = 4, [44812] = 7 }
        };
    }
}
