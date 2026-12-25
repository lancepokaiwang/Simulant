using System;
using System.Linq;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 一個首領在記錄檔那一場裡被打的過程（繁中服分支新增，2026-12-16）。時間以該階段的零點計算（TeaSchedule），每格 1 秒。
    /// 數值由 tools/act/gen_tea_damage.py 從使用者的 ACT 記錄檔產生（TeaDamageData.cs）。
    /// </summary>
    internal sealed class TeaDamageTarget
    {
        internal TeaDamageTarget(string key, uint maxHp, double zero, double firstHit, double logEndsAt, int[] total, int[][] direct,
            string source = null)
        {
            Source = source ?? "記錄檔同位置同一段時間";
            Key = key;
            MaxHp = maxHp;
            Zero = zero;
            FirstHit = firstHit;
            LogEndsAt = logEndsAt;
            Total = total;
            // 最後一秒可能只有部分桶，或結尾有重複的累計值。不要重算最後一筆。
            var last = total.Length - 1;
            while (last > 0 && total[last] == total[last - 1])
                last--;
            RecordedThrough = Math.Max(logEndsAt, last * TeaDamageData.BucketSeconds);
            Direct = direct;
        }

        internal string Key { get; }
        /// <summary>結束報告裡「各位置的直接傷害」的來源說明（P4 是 FF Logs 通關紀錄的平均，2026-12-19）。</summary>
        internal string Source { get; }
        internal uint MaxHp { get; }
        /// <summary>階段零點（開打後秒數）。</summary>
        internal double Zero { get; }
        /// <summary>紀錄裡第一次有人打到這個首領的時間（階段時間）。</summary>
        internal double FirstHit { get; }
        /// <summary>紀錄裡這個首領最後一次血量變化的時間（階段時間；倒下或階段結束）。</summary>
        internal double LogEndsAt { get; }
        internal double RecordedThrough { get; }
        /// <summary>全隊的累計傷害（由首領血量的下降算出，含寵物、持續傷害與極限技；有生命活水分血給活水之手的那一下不算）。</summary>
        internal int[] Total { get; }
        /// <summary>各小隊位置的累計直接傷害（角色自己的技能與普攻），索引為 [小隊位置][格]。</summary>
        internal int[][] Direct { get; }
    }

    /// <summary>
    /// 絕 亞歷山大殲滅戰依輸出扣血的計算（繁中服分支新增，規則同極 永恆黑暗殲滅戰與絕 光暗未來殲滅戰）：
    /// 其他七個位置照記錄檔那一場的直接傷害自動扣，寵物與持續傷害（全隊合計減去直接傷害）也自動扣；練習者要用自己的攻擊打掉自己那個位置的直接傷害。
    /// 練習者的每一下用記錄檔裡同職業同技能的平均。
    /// </summary>
    internal static class TeaDamageShare
    {
        private static double Interpolate(int[] cumulative, double time)
        {
            if (cumulative.Length == 0 || time <= 0)
                return 0;
            var position = time / TeaDamageData.BucketSeconds;
            var index = (int)Math.Floor(position);
            if (index >= cumulative.Length - 1)
                return cumulative[cumulative.Length - 1];
            return cumulative[index] + (cumulative[index + 1] - cumulative[index]) * (position - index);
        }

        /// <summary>到階段時間 time 為止全隊的累計傷害。</summary>
        internal static double Total(TeaDamageTarget target, double time) => Interpolate(target.Total, time);

        /// <summary>到階段時間 time 為止某個位置的累計直接傷害。</summary>
        internal static double Direct(TeaDamageTarget target, int slot, double time) => Interpolate(target.Direct[slot], time);

        /// <summary>紀錄裡這個時間點前後兩秒有沒有人打到首領；沒有的話首領當時打不到（不可選中），練習者這時的命中不算。</summary>
        internal static bool Hittable(TeaDamageTarget target, double time)
        {
            if (time < target.FirstHit - 1)
                return false;
            if (time >= target.LogEndsAt - 1)
                return true;
            return Total(target, time + 2) - Total(target, time - 2) >= 1;
        }

        /// <summary>
        /// 練習者的一次命中造成多少傷害：先查自己職業的這個技能在記錄檔裡的平均；職業有資料但技能沒有時用職業的平均；
        /// 職業不在記錄檔裡時用記錄檔裡這個位置那位隊員的職業平均。
        /// </summary>
        internal static uint DamageFor(uint job, int slot, uint action)
        {
            if (TeaDamageData.ActionDamage.TryGetValue(job, out var actions) && actions.TryGetValue(action, out var amount))
                return (uint)amount;
            if (TeaDamageData.JobAverage.TryGetValue(job, out var average))
                return (uint)average;
            var slotJob = slot >= 0 && slot < TeaDamageData.SlotJob.Length ? TeaDamageData.SlotJob[slot] : 0;
            return TeaDamageData.JobAverage.TryGetValue(slotJob, out var slotAverage) ? (uint)slotAverage : 0;
        }

        // 原紀錄結束後，按各 NPC 對此目標的平均直接輸出延續。雙王分開取樣，
        // 不複製練習者的傷害，也不額外重播寵物、持續傷害或極限技。
        internal static double ContinuedDirect(TeaDamageTarget target, int slot, int practice, double from, double now, double factor)
        {
            var seconds = now - Math.Max(from, target.RecordedThrough);
            var duration = target.RecordedThrough - target.FirstHit;
            if (seconds <= 0 || duration <= 0 || slot == practice || factor <= 0)
                return 0;
            var series = target.Direct[slot];
            return series[series.Length - 1] * (seconds / duration) * factor;
        }

        /// <summary>
        /// 另一個首領倒下後，某個位置原本打牠的直接傷害（2026-12-25）。存活首領的紀錄還沒結束時照倒下那隻的紀錄，
        /// 結束後照倒下那隻的平均。分界用存活首領的紀錄結束時間，因為紀錄裡一隻倒下後隊員已經改打另一隻，不能重複算。
        /// </summary>
        internal static double InheritedDirect(TeaDamageTarget fallen, TeaDamageTarget survivor, int slot, int practice,
            double from, double now, double factor)
        {
            if (now <= from || slot == practice || factor <= 0)
                return 0;
            var recorded = Direct(fallen, slot, Math.Min(now, survivor.RecordedThrough)) -
                Direct(fallen, slot, Math.Min(from, survivor.RecordedThrough));
            var series = fallen.Direct[slot];
            var seconds = Math.Max(0, now - Math.Max(from, survivor.RecordedThrough));
            var average = series[series.Length - 1] / (fallen.RecordedThrough - fallen.FirstHit);
            return (Math.Max(0, recorded) + seconds * average) * factor;
        }

        /// <summary>血量減去傷害，不低於 0。</summary>
        internal static double Subtract(double hp, double amount) => Math.Max(0, hp - amount);

        /// <summary>
        /// 血量算不算見底：剩下的不超過 zeroAt，或不到 1 點血。
        /// 繁中服分支（2026-12-20，使用者回報 P4 卡在 0.1% 打不死）：依輸出扣血是一段一段相減，最後常留下 1e-9 這種浮點殘差，
        /// 原本只比 zeroAt（P4 是 0），殘差讓首領永遠不歸零，顯示時又進位成 1 點血。
        /// </summary>
        internal static bool Depleted(double hp, double zeroAt) => hp < 1 || hp <= zeroAt;

        /// <summary>直接傷害加總占全隊的比例（其餘是寵物、持續傷害、極限技）。</summary>
        internal static double DirectShare(TeaDamageTarget target)
        {
            var total = target.Total[target.Total.Length - 1];
            return total <= 0 ? 0 : target.Direct.Sum(slot => (double)slot[slot.Length - 1]) / total;
        }
    }
}
