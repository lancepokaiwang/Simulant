using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 一個首領在一份通關紀錄裡被打的過程（繁中服分支新增）。時間以該階段的零點計算，每格 FruDamageData.BucketSeconds 秒。
    /// </summary>
    internal sealed class FruDamageTarget
    {
        internal FruDamageTarget(uint maxHp, double logEndsAt, int[] total, int[][] direct,
            Dictionary<uint, Dictionary<uint, int>> actionDamage = null)
        {
            MaxHp = maxHp;
            LogEndsAt = logEndsAt;
            Total = total;
            Direct = direct;
            ActionDamage = actionDamage ?? new Dictionary<uint, Dictionary<uint, int>>();
        }

        /// <summary>首領的血量上限。</summary>
        internal uint MaxHp { get; }
        /// <summary>紀錄裡最後一次有人打到這個首領的時間。</summary>
        internal double LogEndsAt { get; }
        /// <summary>全隊的累計傷害（由首領的血量算出，包含寵物、持續傷害與極限技）。</summary>
        internal int[] Total { get; }
        /// <summary>各小隊位置的累計直接傷害（自己的技能與普攻，不含寵物與持續傷害），索引為 [小隊位置][格]。</summary>
        internal int[][] Direct { get; }
        /// <summary>
        /// 繁中服分支（2026-12-14）：只算這個首領的命中時，各職業每個技能直接命中一次的平均傷害（九場紀錄），索引為職業編號、技能編號。
        /// 全部首領合計的平均（FruDamageData.ActionDamage）比 P1 這種團輔密集的階段低，照抄紀錄的打法也打不到紀錄的份
        /// （P1 騎士只有 96.5%，ST 回報傷害永遠不達標），所以練習者的每一下先查這份。
        /// </summary>
        internal Dictionary<uint, Dictionary<uint, int>> ActionDamage { get; }
    }

    /// <summary>
    /// 絕伊甸的依輸出扣血（繁中服分支新增），做法同極永恆黑暗的 NecronEx/Data/DamageShare.cs：
    /// 紀錄裡的全隊傷害照時間自動扣掉，只有練習者那個位置的直接傷害要自己打；寵物與持續傷害也自動扣。
    /// 數值在 FruDamageData.cs（由 FF Logs 公開通關紀錄產生）。
    /// </summary>
    internal static class FruDamageShare
    {
        private static double Interpolate(int[] cumulative, double time)
        {
            if (time <= 0)
                return 0;
            var position = time / FruDamageData.BucketSeconds;
            var index = (int)Math.Floor(position);
            if (index >= cumulative.Length - 1)
                return cumulative[cumulative.Length - 1];
            return cumulative[index] + (cumulative[index + 1] - cumulative[index]) * (position - index);
        }

        /// <summary>
        /// 從血量扣掉一段傷害。剩不到 1 點就算歸零：照紀錄分段扣時浮點誤差會留下極小的血量，
        /// 首領顯示 0.0% 卻打不倒（2026-12-12 示範模式全程的 P1，使用者回報）。負的傷害不加血。
        /// </summary>
        internal static double Subtract(double hp, double amount)
        {
            if (amount <= 0)
                return hp;
            var left = hp - amount;
            return left < 1 ? 0 : left;
        }

        /// <summary>到該階段 time 秒為止，全隊對這個首領的累計傷害。</summary>
        internal static double Total(FruDamageTarget target, double time) => Interpolate(target.Total, time);

        /// <summary>到該階段 time 秒為止，某個位置對這個首領的累計直接傷害。</summary>
        internal static double Direct(FruDamageTarget target, int slot, double time) => Interpolate(target.Direct[slot], time);

        /// <summary>自動扣的部分：全隊的傷害扣掉練習者那個位置的直接傷害。示範模式下 self 傳 -1，全部自動扣。</summary>
        internal static double Scripted(FruDamageTarget target, int self, double time)
            => Total(target, time) - (self < 0 ? 0 : Direct(target, self, time));

        /// <summary>
        /// 紀錄裡這個時間點前後一格內有沒有人打到這個首領。沒有的話表示首領當時打不到（消失、無法選中），練習者這時的攻擊不計算。
        /// 紀錄結束後（練習者還沒打完自己的份）一直算打得到。
        /// </summary>
        internal static bool Hittable(FruDamageTarget target, double time)
        {
            if (time >= target.LogEndsAt - FruDamageData.BucketSeconds)
                return true;
            return Total(target, time + FruDamageData.BucketSeconds) - Total(target, time - FruDamageData.BucketSeconds) >= 1;
        }

        /// <summary>
        /// 練習者打 target 一次造成多少傷害：先查紀錄裡打同一個首領、同職業同技能的平均（繁中服分支，2026-12-14）；
        /// 沒有的話查全部首領合計的同職業同技能平均；職業有資料但技能沒有時用職業的平均；職業不在紀錄裡時用這個小隊位置的平均。
        /// target 為 null 時不查同一個首領的平均。
        /// </summary>
        internal static uint DamageFor(FruDamageTarget target, uint job, int slot, uint action)
        {
            if (target != null && target.ActionDamage.TryGetValue(job, out var phase) && phase.TryGetValue(action, out var phaseAmount))
                return (uint)phaseAmount;
            if (FruDamageData.ActionDamage.TryGetValue(job, out var actions))
                return (uint)(actions.TryGetValue(action, out var amount) ? amount : FruDamageData.JobAverage[job]);
            return (uint)FruDamageData.SlotAverage[Math.Max(0, Math.Min(7, slot))];
        }

        internal static IEnumerable<FruDamageTarget> All => new[]
        {
            FruDamageData.P1, FruDamageData.P2, FruDamageData.IceVeil, FruDamageData.P3,
            FruDamageData.P4Usurper, FruDamageData.P4Oracle, FruDamageData.P5
        };
    }
}
