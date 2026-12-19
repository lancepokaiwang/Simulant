// 繁中服分支新增（2026-12-19）：絕亞首領傷害的假隊友配置。資料由 tools/fflogs/gen_tea_incoming.py 產生到 TeaIncomingData.cs。
// 階段資料的型別沿用絕伊甸的 IncomingPhase／IncomingAbility／PlannedStatus 等（Simulant.Content.U7a.Data）。
// 位置的編號：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
using System;
using System.Linq;
using Simulant.Content.U7a.Data;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 一組假隊友配置：FF Logs 一場 7.3 通關紀錄的職業、血量上限與 P1 的減傷、治療計畫〔FF Logs〕。
    /// P1 分兩段（見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md）：
    /// P1A 零點＝開怪；P1B 零點＝限制器減檔第一個標記（FF Logs＝正義飛踢讀條 − 28.09 秒，模擬＝TeaP1Data.LimitCutAt）。
    /// </summary>
    internal sealed class TeaLineup
    {
        internal TeaLineup(string name, uint[] jobs, double[] maxHp, IncomingPhase p1a, IncomingPhase p1b)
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
