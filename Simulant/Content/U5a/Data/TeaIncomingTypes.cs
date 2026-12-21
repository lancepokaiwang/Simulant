// 繁中服分支新增（2026-12-19）：絕 亞歷山大殲滅戰首領傷害的假隊友配置。資料由 tools/fflogs/gen_tea_incoming.py 產生到 TeaIncomingData.cs。
// 階段資料的型別沿用絕 光暗未來殲滅戰的 IncomingPhase／IncomingAbility／PlannedStatus 等（Simulant.Content.U7a.Data）。
// 位置的編號：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
// 繁中服分支（2026-12-19）：首領傷害延伸到 P2～P4，配置多了 P2、P3、P4 三段（設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md）。
// 繁中服分支（2026-12-20，整合）：出招前的血量（TeaHpCheckpoint，見 TeaIncomingData.HpCheckpoints）。
using System;
using System.Linq;
using Simulant.Content.U7a.Data;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 一組假隊友配置：FF Logs 一場 7.3 通關紀錄的職業、血量上限與 P1～P4 的減傷、治療、團輔計畫〔FF Logs〕。
    /// P1 分兩段（見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md）：
    /// P1A 零點＝開怪；P1B 零點＝限制器減檔第一個標記（FF Logs＝正義飛踢讀條 − 28.09 秒，模擬＝TeaP1Data.LimitCutAt）。
    /// P2～P4 各一段，零點是該階段預設的零點（FF Logs：P2＝正義飛踢的 cast、P3＝時間停止開始讀條、P4＝終審判決開始讀條 − 61.84 秒）；
    /// P2、P3 的最後一小段以下一階段的零點對齊（擊殺快慢不同，見產生器 tools/fflogs/gen_tea_incoming.py）。
    /// </summary>
    internal sealed class TeaLineup
    {
        internal TeaLineup(string name, uint[] jobs, double[] maxHp, IncomingPhase p1a, IncomingPhase p1b, IncomingPhase p2, IncomingPhase p3,
            IncomingPhase p4)
        {
            if (jobs == null || jobs.Length != 8)
                throw new ArgumentException("配置要有 8 個職業。", nameof(jobs));
            if (maxHp == null || maxHp.Length != 8)
                throw new ArgumentException("配置要有 8 個血量上限。", nameof(maxHp));
            Name = name;
            Jobs = jobs;
            MaxHp = maxHp;
            P1A = p1a;
            P1B = p1b;
            P2 = p2;
            P3 = p3;
            P4 = p4;
        }

        /// <summary>配置名稱（A～E）。</summary>
        internal readonly string Name;
        /// <summary>各位置的職業（ClassJob 編號）。</summary>
        internal readonly uint[] Jobs;
        /// <summary>各位置的血量上限（那一場 P1 最常見的值）。</summary>
        internal readonly double[] MaxHp;
        /// <summary>P1 開怪 → 限制器減檔。</summary>
        internal readonly IncomingPhase P1A;
        /// <summary>P1 限制器減檔 → P2。</summary>
        internal readonly IncomingPhase P1B;
        /// <summary>P2（殘暴正義號與巡航驅逐者）：正義飛踢 → 時間停止。</summary>
        internal readonly IncomingPhase P2;
        /// <summary>P3（至尊亞歷山大）：時間停止 → P4 的零點。</summary>
        internal readonly IncomingPhase P3;
        /// <summary>P4（完美亞歷山大）：P4 的零點 → 戰鬥結束。</summary>
        internal readonly IncomingPhase P4;
    }

    /// <summary>
    /// 首領的一招在參考那一場結算前，被打到的人的血量比例〔FF Logs〕（繁中服分支 2026-12-20，整合；產生器 gen_tea_incoming.py 的〈出招前的血量〉）：
    /// Ability 招式、At 段落的時間（calculateddamage 的時間對到模擬）、Tank／NonTank 坦克與非坦克的中位數（NaN＝那一下沒有打到這一類）。
    /// 執行時同一招打到人之前，假補師把被打到的人補到這個比例（見 TeaIncomingChoice.HpCheckpointTopUp）。
    /// </summary>
    internal struct TeaHpCheckpoint
    {
        internal TeaHpCheckpoint(uint ability, double at, double tank, double nonTank)
        {
            Ability = ability;
            At = at;
            Tank = tank;
            NonTank = nonTank;
        }

        internal readonly uint Ability;
        internal readonly double At;
        internal readonly double Tank;
        internal readonly double NonTank;
    }

    internal static class TeaLineups
    {
        /// <summary>
        /// 「自動」的選法：練習位置的職業和哪一組同位置的職業相同就用那一組（照 A～E 的順序取第一個），都沒有就用第一組（A）。
        /// </summary>
        internal static TeaLineup Auto(TeaLineup[] lineups, int slot, uint job)
            => lineups.FirstOrDefault(lineup => slot >= 0 && slot < 8 && lineup.Jobs[slot] == job) ?? lineups[0];

        /// <summary>依名稱（A～E）找配置；找不到回傳 null。</summary>
        internal static TeaLineup Find(TeaLineup[] lineups, string name)
            => lineups.FirstOrDefault(lineup => string.Equals(lineup.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}
