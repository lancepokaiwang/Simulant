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
            Dictionary<uint, Dictionary<uint, int>> actionDamage = null, double tailTotal = 0, int[] tailDirect = null)
        {
            MaxHp = maxHp;
            LogEndsAt = logEndsAt;
            Total = total;
            Direct = direct;
            ActionDamage = actionDamage ?? new Dictionary<uint, Dictionary<uint, int>>();
            TailTotal = tailTotal;
            TailDirect = new double[direct.Length];
            if (tailDirect != null)
                for (var slot = 0; slot < TailDirect.Length; slot++)
                    TailDirect[slot] = tailDirect[slot];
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
        /// <summary>
        /// 繁中服分支（2026-12-14，使用者要求）：紀錄結束（首領被打倒）後全隊每秒的傷害，取倒下前 15 秒〔FF Logs〕。
        /// 紀錄結束後模擬隊員照這個速度繼續打，練習者的份不夠時首領晚一點倒（同實戰）。沒有被隊伍打倒的首領是 0（不延續）。
        /// </summary>
        internal double TailTotal { get; }
        /// <summary>同 TailTotal，各小隊位置每秒的直接傷害。</summary>
        internal double[] TailDirect { get; }
    }

    /// <summary>
    /// 繁中服分支（2026-12-14）：P2 絕對零度的光水晶在一份通關紀錄裡被打的速度〔FF Logs〕。
    /// 光水晶有四顆、各自倒下，誰先倒取決於誰打哪一顆，不能照首領那樣播放一條累計傷害曲線，
    /// 所以只存每秒的速度，由 LightCrystalHealth 照模擬裡的攻擊目標分別扣血。數值由 tools/fflogs/gen_fru_damage.py 產生（FruDamageData.LightCrystal）。
    /// </summary>
    internal sealed class FruCrystalDamage
    {
        internal FruCrystalDamage(uint maxHp, double[] slotRate, double[] slotStart, double otherRate, double recordLastDeathAt,
            double[] recordDeathsAt, double logAbsoluteZeroAt, Dictionary<uint, Dictionary<uint, int>> actionDamage)
        {
            MaxHp = maxHp;
            SlotRate = slotRate;
            SlotStart = slotStart;
            OtherRate = otherRate;
            RecordLastDeathAt = recordLastDeathAt;
            RecordDeathsAt = recordDeathsAt;
            LogAbsoluteZeroAt = logAbsoluteZeroAt;
            ActionDamage = actionDamage ?? new Dictionary<uint, Dictionary<uint, int>>();
            // 查表物件只用 ActionDamage。傷害曲線給一格 0、紀錄長度 0：誤用 Total／Direct／Hittable 時回傳 0／打得到，不會丟例外。
            var direct = new int[slotRate.Length][];
            for (var slot = 0; slot < direct.Length; slot++)
                direct[slot] = new[] { 0 };
            Lookup = new FruDamageTarget(maxHp, 0, new[] { 0 }, direct, ActionDamage);
        }

        /// <summary>每顆光水晶的血量上限。</summary>
        internal uint MaxHp { get; }
        /// <summary>
        /// 各小隊位置（MT、ST、H1、H2、D1、D2、D3、D4）每秒對光水晶的直接傷害：
        /// 那一場該位置打光水晶的直接傷害總和 ÷ 該位置第一下到最後一下的秒數。
        /// </summary>
        internal double[] SlotRate { get; }
        /// <summary>
        /// 各小隊位置在那一場第一下打到光水晶的時間，以 P24 的時間表示（絕對零度開始讀條為 0；紀錄的 P2 時間 − LogAbsoluteZeroAt）。
        /// 控制者裁定（2026-12-14）：模擬隊員從這時才開始打，只打分到的那顆（LightCrystalData.AssignedTarget），倒了就不再打光水晶。
        /// </summary>
        internal double[] SlotStart { get; }
        /// <summary>
        /// 其他來源（寵物、持續傷害等）每秒對每顆還活著的光水晶的傷害：
        /// （四顆血量的總減少 − 八個位置的直接傷害總和）÷ 光水晶被打的秒數 ÷ 4。
        /// </summary>
        internal double OtherRate { get; }
        /// <summary>那一場最後一顆光水晶倒下（死亡事件）的時間，P2 零點起算。</summary>
        internal double RecordLastDeathAt { get; }
        /// <summary>那一場四顆光水晶各自倒下（死亡事件）的時間，P2 零點起算、依先後；最後一個等於 <see cref="RecordLastDeathAt"/>。紀錄沒有哪一顆在哪個方位，所以只依先後對照。</summary>
        internal double[] RecordDeathsAt { get; }
        /// <summary>那一場絕對零度開始讀條的時間，P2 零點起算；P24 的時間加上這個值就是紀錄的時間。光水晶的紀錄時間一律用這個值換算。</summary>
        internal double LogAbsoluteZeroAt { get; }
        /// <summary>各職業每個技能打光水晶一次的平均傷害（九場紀錄，樣本 ≥ 3），索引為職業編號、技能編號。</summary>
        internal Dictionary<uint, Dictionary<uint, int>> ActionDamage { get; }
        /// <summary>給 RegisterDamageTarget 與 FruDamageShare.DamageFor 用的查表物件：先查光水晶的平均，沒有的話照 DamageFor 的退回順序。</summary>
        internal FruDamageTarget Lookup { get; }
    }

    /// <summary>
    /// 絕 光暗未來殲滅戰的依輸出扣血（繁中服分支新增），做法同極 永恆黑暗殲滅戰的 NecronEx/Data/DamageShare.cs：
    /// 紀錄裡的全隊傷害照時間自動扣掉，只有練習者那個位置的直接傷害要自己打；寵物與持續傷害也自動扣。
    /// 數值在 FruDamageData.cs（由 FF Logs 公開通關紀錄產生）。
    /// </summary>
    internal static class FruDamageShare
    {
        /// <summary>
        /// 到 time 秒為止的累計值。繁中服分支（2026-12-14）：最後一格的值是紀錄結束（LogEndsAt）時的累計，
        /// 原本當成最後一格邊界的值，紀錄的首領倒下時間因此晚了最多 5 秒（P1：156.55 → 160）；
        /// 紀錄結束後照 tailRate（每秒）繼續累加（使用者要求模擬隊員繼續打），tailRate 為 0 時不再增加。
        /// </summary>
        private static double Interpolate(FruDamageTarget target, int[] cumulative, double tailRate, double time)
        {
            if (time <= 0)
                return 0;
            var last = cumulative.Length - 1;
            if (time >= target.LogEndsAt)
                return cumulative[last] + tailRate * (time - target.LogEndsAt);
            var position = time / FruDamageData.BucketSeconds;
            var index = (int)Math.Floor(position);
            if (index >= last - 1)
            {
                var from = (last - 1) * (double)FruDamageData.BucketSeconds;
                return cumulative[last - 1] + (cumulative[last] - cumulative[last - 1]) * (time - from) / (target.LogEndsAt - from);
            }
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
        internal static double Total(FruDamageTarget target, double time) => Interpolate(target, target.Total, target.TailTotal, time);

        /// <summary>到該階段 time 秒為止，某個位置對這個首領的累計直接傷害。</summary>
        internal static double Direct(FruDamageTarget target, int slot, double time)
            => Interpolate(target, target.Direct[slot], target.TailDirect[slot], time);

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
