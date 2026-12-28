using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：第二層「依輸出扣血」與「首領傷害」用的資料。數值由 tools/fflogs/gen_heavyweight_combat.py 產生在 M10SCombatData，
    /// 這裡放手動補上的部分。不依賴遊戲，測試專案直接連結這個檔案。
    /// </summary>
    internal static class M10SCombat
    {
        internal const ushort Burn = 3065, Caged = 4829;

        internal static readonly CombatData Data = Build();

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [Burn] = 1003065, [Caged] = 1004829 };

        internal static DamageCurve Grave => M10SCombatData.Grave[0];
        /// <summary>混合爆破一次打掉水牢的比例。紀錄是 15%〔FF Logs〕；多給 0.1% 讓隊伍的份有約 6% 的餘裕〔自訂〕。</summary>
        internal const double BlastFraction = 0.151;

        private static CombatData Build()
        {
            var hits = new Dictionary<uint, IncomingHit>(M10SCombatData.Hits)
            {
                // 被關的人幾乎不受傷（約 4%），中位數被拉低，改用沒被關的人的數值〔FF Logs〕。
                [44487] = new IncomingHit(0.20, 0.51, false),
                // 第一下在紀錄裡全被護盾吸收，沒有數值，用後面幾下的水準〔推論〕。
                [46500] = M10SCombatData.Hits[46556],
                [46545] = new IncomingHit(0.103, 0.254, false),
                // 騰火踏浪四下樣本少，統一用同一組的水準〔推論〕。
                [47390] = new IncomingHit(0.335, 0.844, false)
            };
            return new CombatData
            {
                Jobs = M10SCombatData.Jobs,
                MaxHp = M10SCombatData.MaxHp,
                ActionDamage = M10SCombatData.ActionDamage,
                JobAverage = M10SCombatData.JobAverage,
                PlayerHeal = M10SCombatData.PlayerHeal,
                ShieldSize = M10SCombatData.ShieldSize,
                Statuses = M10SCombatData.Statuses,
                Heals = M10SCombatData.Heals,
                Hits = hits,
                Shared = new Dictionary<uint, int> { [46464] = 2, [46487] = 2, [46531] = 8, [46552] = 4 }
            };
        }
    }
}
