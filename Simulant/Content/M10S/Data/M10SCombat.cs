using Simulant.Content.HeavyweightShared;
using System.Collections.Generic;
using System.Linq;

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

        internal static readonly Dictionary<ushort, uint> DamageOverTime = new Dictionary<ushort, uint> { [Burn] = 1003065, [3066] = 1003066, [Caged] = 1004829 };

        /// <summary>打到人就附加的易傷與耐性降低〔FF Logs：附加次數和命中次數相同〕。機制自己給的不在這裡。</summary>
        internal static readonly AfflictionTable Afflictions = new AfflictionTable
        {
            OnHit = new Dictionary<uint, (ushort, float)>
            {
                [46529] = (2941, 1.96f), // 空中旋火
                [46543] = (2941, 1.96f), [46544] = (2941, 1.96f), [46551] = (2941, 1.96f), [46552] = (2941, 1.96f), // 浪花飛濺、浪濤翻湧
                [46558] = (2941, 1.96f), [46561] = (2941, 1.96f), // 雙重與反向的扇形
                [46487] = (2941, 1.96f), // 異常旋繞巨火
                [46512] = (2941, 1.96f), [46513] = (2941, 1.96f), // 解除極限火蛇／水蛇的大圈
                [46577] = (2941, 0.96f), [46578] = (2941, 0.96f), [46581] = (2941, 0.96f), [46582] = (2941, 0.96f), // 滑板分散與分攤
                [46585] = (2941, 0.96f), [46586] = (2941, 0.96f), // 滑板死刑
                [46545] = (2941, 0.96f), [46546] = (2941, 0.96f), // 極限浪波
            },
            // 火抗性降低還在時，再被火紅的火屬性招式打到就陣亡。屬性取自技能表〔遊戲資料〕；四場戰報都沒有人這樣吃到，後果是〔推論〕。
            Weakness = new uint[] { 45953, 46487, 46510, 46523, 46524, 46525, 46526, 46529, 46531, 46538, 46545, 46577, 46581, 46585, 47390, 47391, 47392, 47393 }
                .ToDictionary(action => action, _ => (ushort)2937)
        };

        /// <summary>關在水牢裡的人受到外面的傷害，最多是血量上限的這個比例：極限浪波與混合爆破都是 0.04〔FF Logs〕。</summary>
        internal const double CagedDamage = 0.042;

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
                // 騰火踏浪的紀錄都是一人承受，兩人分攤時各吃一半〔攻略：可以分攤〕〔推論：平分〕。
                Shared = new Dictionary<uint, int> { [46464] = 2, [46487] = 2, [46531] = 8, [46552] = 4, [47390] = 1, [47391] = 1, [47392] = 1, [47393] = 1 }
            };
        }
    }
}
