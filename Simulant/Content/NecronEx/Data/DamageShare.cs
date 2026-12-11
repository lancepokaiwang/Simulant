using System;
using System.Linq;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>
    /// 依記錄檔的實際輸出計算扣血（繁中服分支新增）。數值在 DamageLogData.cs（由記錄檔產生）。
    /// 規則（使用者決定）：其他七個位置照記錄檔那一場自動打滿，練習的人要靠自己的攻擊打掉自己那個位置的份。
    /// 練習者自己位置的寵物與持續傷害也自動計算，只有技能與普攻的直接命中要自己打。
    /// </summary>
    internal static class DamageShare
    {
        private static double Interpolate(int[] cumulative, double time)
        {
            if (time <= 0)
                return 0;
            var position = time / DamageLogData.BucketSeconds;
            var index = (int)Math.Floor(position);
            if (index >= cumulative.Length - 1)
                return cumulative[cumulative.Length - 1];
            return cumulative[index] + (cumulative[index + 1] - cumulative[index]) * (position - index);
        }

        /// <summary>某個位置到開怪後 time 秒為止，對首領的累計直接傷害（技能與普攻）。</summary>
        internal static double BossDirect(int slot, double time) => Interpolate(DamageLogData.BossDirect[slot], time);
        /// <summary>某個位置到開怪後 time 秒為止，對首領的累計自動傷害（寵物與持續傷害）。</summary>
        internal static double BossAuto(int slot, double time) => Interpolate(DamageLogData.BossAuto[slot], time);

        /// <summary>全隊到開怪後 time 秒為止對首領的累計傷害。</summary>
        internal static double BossTotal(double time) => Enumerable.Range(0, 8).Sum(slot => BossDirect(slot, time) + BossAuto(slot, time));

        /// <summary>會自動扣的部分：練習者以外七個位置的全部傷害，加上練習者自己位置的自動傷害。</summary>
        internal static double BossScripted(int self, double time) => BossTotal(time) - BossDirect(self, time);

        /// <summary>
        /// 記錄檔中這個時間點前後五秒有沒有人打到首領。沒有的話表示首領當時打不到（小怪階段、個人場地），練習者這時打首領不計算。
        /// </summary>
        internal static bool BossHittable(double time)
        {
            // 記錄檔在首領被打倒時結束；之後（練習者還沒打完自己的份、繼續打到狂暴）首領一直打得到。
            // 原本沒有這個判斷：記錄檔結束五秒後就一律當成打不到，血量停在練習者還沒打完的份不再下降（2026-12-11 使用者實測）。
            if (time >= LogEndsAt - DamageLogData.BucketSeconds)
                return true;
            return BossTotal(time + DamageLogData.BucketSeconds) - BossTotal(time - DamageLogData.BucketSeconds) >= 1;
        }

        /// <summary>記錄檔的傷害資料涵蓋到開怪後幾秒（首領被打倒的時間，取到五秒的整數倍）。</summary>
        internal static double LogEndsAt => (DamageLogData.BossDirect[0].Length - 1) * (double)DamageLogData.BucketSeconds;

        /// <summary>
        /// 練習者的一次命中造成多少傷害：先查自己職業的這個技能在記錄檔裡的平均；職業有資料但技能沒有時用職業的平均；
        /// 職業不在記錄檔裡時用這個小隊位置的平均。
        /// </summary>
        internal static uint DamageFor(uint job, int slot, uint action)
        {
            if (DamageLogData.ActionDamage.TryGetValue(job, out var actions))
                return (uint)(actions.TryGetValue(action, out var amount) ? amount : DamageLogData.JobAverage[job]);
            return (uint)DamageLogData.SlotAverage[slot];
        }

        /// <summary>
        /// 小怪階段裡練習者那個位置要負責的比例：記錄檔中這個位置對十隻小怪的直接傷害，除以十隻的總血量。
        /// 記錄檔裡每個人打哪幾隻差很多，所以不分每一隻，統一用這個比例；練習者打在哪一隻都算，打超過的部分會算到其他小怪身上。
        /// </summary>
        internal static double AddPlayerShare(int self)
        {
            var direct = DamageLogData.AddDirect.SelectMany(wave => wave).Sum(add => (double)add[self]);
            var count = DamageLogData.AddDirect.Sum(wave => wave.Length);
            return direct / (count * (double)DamageLogData.AddMaxHp);
        }

        /// <summary>小怪的數量。</summary>
        internal static int AddCount => DamageLogData.AddDirect.Sum(wave => wave.Length);
    }
}
