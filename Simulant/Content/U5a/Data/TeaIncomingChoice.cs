// 繁中服分支新增（2026-12-19）：絕亞首領傷害（P1）的選項與段落的純邏輯（不依賴遊戲，單元測試直接連結這個檔）。
// 「假隊友配置」選項的文字、配置的挑選、P1 兩段（P1A／P1B）的選擇與起點之前的計畫要略過多少秒。
// 設計見 docs/superpowers/specs/2026-12-19-tea-incoming-p1-design.md。
// 繁中服分支（2026-12-19）：延伸到 P2～P4（docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md）。段落多了 P2、P3、P4，
// SegmentZero／SegmentLabel／SegmentData 原本是二選一的三元運算式（新段落會拿到 P1A 的資料），改成涵蓋五段的 switch。
// 繁中服分支（2026-12-19，審查修正）：起點之前略過的判斷（SkippedByCut）抽出來給執行時與測試共用；
// 只放圖示的狀態（團輔、持續回復）放之前要留空的狀態槽（IsIconOnlyStatus、PlaceIconStatus）。
using System;
using System.Linq;

namespace Simulant.Content.U5a.Data
{
    /// <summary>「假隊友配置」選項的值：自動（依練習者的職業）或指定 A～E。</summary>
    internal enum TeaIncomingLineupChoice
    {
        Auto,
        A,
        B,
        C,
        D,
        E,
    }

    /// <summary>
    /// 絕亞首領傷害的段落：P1A 開怪 → 限制器減檔（零點＝開怪），P1B 限制器減檔 → P2（零點＝限制器減檔第一個點名，P1 時間 <see cref="TeaP1Data.LimitCutAt"/>），
    /// P2、P3、P4 各是一整個階段（零點＝該階段預設的零點）。各段各自數出招、各自綁定計畫（同絕伊甸的階段，見 TeaLineup）。
    /// </summary>
    internal enum TeaIncomingSegment
    {
        P1A,
        P1B,
        P2,
        P3,
        P4,
    }

    internal static class TeaIncomingChoice
    {
        /// <summary>
        /// 職業簡稱（臺灣繁體，ClassJob 編號為索引）。內容同 Simulation/Runtime/SimPartyNames 的繁中表（那個檔依賴遊戲資料，單元測試連結不到，所以另抄一份）。
        /// </summary>
        private static readonly string[] JobNames =
        {
            "冒險者", "劍術", "格鬥", "斧術", "槍術", "弓箭", "幻術", "咒術", "刻木", "鍛鐵", "鑄甲", "雕金", "製革", "裁衣", "鍊金", "烹調",
            "採礦", "園藝", "捕魚", "騎士", "武僧", "戰士", "龍騎", "詩人", "白魔", "黑魔", "秘術", "召喚", "學者", "雙劍", "忍者", "機工",
            "暗騎", "占星", "武士", "赤魔", "青魔", "絕槍", "舞者", "奪魂", "賢者", "毒蛇", "繪靈",
        };

        /// <summary>職業簡稱；表裡沒有的寫「職業 編號」。</summary>
        internal static string JobName(uint job)
            => job < JobNames.Length ? JobNames[job] : FormattableString.Invariant($"職業 {job}");

        /// <summary>選項裡一組配置的文字，例如「A：暗騎 戰士／占星 賢者／武士 奪魂 舞者 赤魔」（坦克／補師／DPS，照位置 MT ST H1 H2 D1～D4）。</summary>
        internal static string LineupLabel(TeaLineup lineup)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            string Names(int from, int count) => string.Join(" ", lineup.Jobs.Skip(from).Take(count).Select(JobName));
            return lineup.Name + "：" + Names(0, 2) + "／" + Names(2, 2) + "／" + Names(4, 4);
        }

        /// <summary>「自動」那一項的文字。</summary>
        internal const string AutoLabel = "自動（依你的職業）";

        /// <summary>選項裡這個值的文字：自動是 <see cref="AutoLabel"/>，A～E 是那一組的 <see cref="LineupLabel"/>（資料裡沒有那一組時只寫名稱）。</summary>
        internal static string ChoiceLabel(TeaLineup[] lineups, TeaIncomingLineupChoice choice)
        {
            if (choice == TeaIncomingLineupChoice.Auto)
                return AutoLabel;
            var lineup = TeaLineups.Find(lineups, choice.ToString());
            return lineup == null ? choice + "（沒有資料）" : LineupLabel(lineup);
        }

        /// <summary>
        /// 這一輪用哪一組：指定 A～E 時用那一組（資料裡沒有時退回自動）；自動時照 <see cref="TeaLineups.Auto"/>（練習位置的職業相同的第一組，否則第一組）。
        /// </summary>
        internal static TeaLineup Resolve(TeaLineup[] lineups, TeaIncomingLineupChoice choice, int slot, uint job)
        {
            if (lineups == null || lineups.Length == 0)
                throw new ArgumentException("沒有任何假隊友配置。", nameof(lineups));
            if (choice != TeaIncomingLineupChoice.Auto)
            {
                var named = TeaLineups.Find(lineups, choice.ToString());
                if (named != null)
                    return named;
            }
            return TeaLineups.Auto(lineups, slot, job);
        }

        /// <summary>段落的零點：P1A、P1B 是 P1 時間（P1B＝限制器減檔），P2～P4 是 0（以開始這一段的階段預設的 Origin 為零點）。</summary>
        internal static double SegmentZero(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return 0;
                case TeaIncomingSegment.P1B:
                    return TeaP1Data.LimitCutAt;
                case TeaIncomingSegment.P2:
                case TeaIncomingSegment.P3:
                case TeaIncomingSegment.P4:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>P1 時間 p1Time 屬於哪一段（限制器減檔第一個點名之前是 P1A，之後是 P1B）。</summary>
        internal static TeaIncomingSegment SegmentAt(double p1Time)
            => p1Time < TeaP1Data.LimitCutAt - 1e-6 ? TeaIncomingSegment.P1A : TeaIncomingSegment.P1B;

        /// <summary>
        /// 從段落中途開始（「從哪裡開始」選了後面的段落，起點 p1Start）時，這一段計畫裡起點之前要略過的秒數（段落的時間）。
        /// p1Start 是呼叫者的時間軸秒數：P1A、P1B 是 P1 時間，P2～P4 是該階段的時間（零點 0，所以略過的秒數就是起點）。
        /// 這些機制不會發生，計畫裡在那之前的減傷、治療也不放，否則會在開始那一刻一次全部放出來（同絕伊甸重播接續的 SeekCut）。〔自訂〕
        /// </summary>
        internal static double Cut(TeaIncomingSegment segment, double p1Start)
            => Math.Max(0, p1Start - SegmentZero(segment));

        /// <summary>計畫裡 at 秒（段落的時間）的項目在起點 cut（<see cref="Cut"/>）之前、要略過。執行時排程與綁定項目都用這個判斷。</summary>
        internal static bool SkippedByCut(double at, double cut) => at < cut;

        /// <summary>
        /// 只放圖示的狀態（團輔、持續回復）放上去時至少要留幾格空的狀態槽。遊戲的狀態表前 30 格滿了，模擬再加狀態會丟例外
        /// （Character.SetStatus），機制的減益與真正的減傷、護盾就放不上去。審查時算過計畫裡同一個人同時最多 20 個狀態（其中 8 個是圖示）。〔自訂〕
        /// </summary>
        internal const int IconStatusMinFreeSlots = 6;

        /// <summary>這個狀態在計畫裡只放圖示（團輔或持續回復，不影響傷害）。</summary>
        internal static bool IsIconOnlyStatus(ushort status)
            => TeaIncomingData.RaidBuffStatuses.Contains(status) || TeaIncomingData.RegenStatuses.Contains(status);

        /// <summary>
        /// 只放圖示的狀態要不要放：同一來源的同一個狀態已經在身上（refresh）時只是刷新、不佔新的格子，照放；
        /// 否則空的狀態槽（前 30 格）至少要有 <see cref="IconStatusMinFreeSlots"/> 格才放。
        /// </summary>
        internal static bool PlaceIconStatus(int freeSlots, bool refresh) => refresh || freeSlots >= IconStatusMinFreeSlots;

        /// <summary>日誌用的段落名稱。</summary>
        internal static string SegmentLabel(TeaIncomingSegment segment)
        {
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return "P1A（開怪 → 限制器減檔）";
                case TeaIncomingSegment.P1B:
                    return "P1B（限制器減檔 → P2）";
                case TeaIncomingSegment.P2:
                    return "P2（殘暴正義號與巡航驅逐者）";
                case TeaIncomingSegment.P3:
                    return "P3（至尊亞歷山大）";
                case TeaIncomingSegment.P4:
                    return "P4（完美亞歷山大）";
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }

        /// <summary>這一組配置的這一段資料。</summary>
        internal static Simulant.Content.U7a.Data.IncomingPhase SegmentData(TeaLineup lineup, TeaIncomingSegment segment)
        {
            if (lineup == null)
                throw new ArgumentNullException(nameof(lineup));
            switch (segment)
            {
                case TeaIncomingSegment.P1A:
                    return lineup.P1A;
                case TeaIncomingSegment.P1B:
                    return lineup.P1B;
                case TeaIncomingSegment.P2:
                    return lineup.P2;
                case TeaIncomingSegment.P3:
                    return lineup.P3;
                case TeaIncomingSegment.P4:
                    return lineup.P4;
                default:
                    throw new ArgumentOutOfRangeException(nameof(segment), segment, "沒有這個段落。");
            }
        }
    }
}
