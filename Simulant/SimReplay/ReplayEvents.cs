using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    internal enum ReplayEventKind
    {
        Action,
        Provoke,
        Shirk,
        LimitBreak,
        StatusAdd,
        StatusRemove,
        /// <summary>繁中服分支（2026-12-19）新增：練習者本人的出手紀錄（LA 行），寫回出手紀錄給預設判定用。</summary>
        LocalAction
    }

    /// <summary>重播時要由替身照樣做的一件練習者的事（繁中服分支新增）。</summary>
    internal sealed class ReplayEvent
    {
        internal double T;
        internal ReplayEventKind Kind;
        internal ActionEvent Action;
        internal LimitBreakEvent LimitBreak;
        internal StatusEvent Status;
        internal LocalActionEvent LocalAction;
    }

    internal static class ReplayEvents
    {
        internal const uint ProvokeAction = 7533;
        internal const uint ShirkAction = 7537;

        /// <summary>
        /// 練習者當時做的事，依時間排序：
        /// 練習者技能那一邊結算的技能與狀態；副本代為結算的挑釁、退避；練習者自己的極限技（示範模式的紀錄沒有）。
        /// 副本那一邊的其他技能結算（極限技的效果等）由重播重新產生，不在這裡。
        /// 繁中服分支（2026-12-19）：另外有練習者本人的出手紀錄（LA 行，示範模式的紀錄沒有）。
        /// </summary>
        internal static IReadOnlyList<ReplayEvent> Practitioner(SimReplayRecord record, int self, bool demo)
        {
            var events = new List<ReplayEvent>();
            if (record == null)
                return events;

            foreach (var action in record.Actions)
            {
                if (action.FromPlayerActions)
                    events.Add(new ReplayEvent { T = action.T, Kind = ReplayEventKind.Action, Action = action });
                else if (action.ActionId == ProvokeAction)
                    events.Add(new ReplayEvent { T = action.T, Kind = ReplayEventKind.Provoke, Action = action });
                else if (action.ActionId == ShirkAction)
                    events.Add(new ReplayEvent { T = action.T, Kind = ReplayEventKind.Shirk, Action = action });
            }

            if (!demo)
            {
                var reference = "p" + self.ToString(System.Globalization.CultureInfo.InvariantCulture);
                foreach (var limitBreak in record.LimitBreaks.Where(lb => lb.Reference == reference))
                    events.Add(new ReplayEvent { T = limitBreak.T, Kind = ReplayEventKind.LimitBreak, LimitBreak = limitBreak });
            }

            // 繁中服分支（2026-12-19，絕 亞歷山大殲滅戰 P4 靜止命令）：練習者本人的出手紀錄，重播時寫回出手紀錄，預設判定練習者那一格時查到的和當時一樣。
            // 示範模式的紀錄本人只旁觀，不會寫這種行；保險起見也不取，旁觀者的動作不能算成練習者出手。
            if (!demo)
                foreach (var local in record.LocalActions)
                    events.Add(new ReplayEvent { T = local.T, Kind = ReplayEventKind.LocalAction, LocalAction = local });

            foreach (var status in record.Statuses.Where(status => status.FromPlayerActions))
                events.Add(new ReplayEvent
                {
                    T = status.T,
                    Kind = status.Adding ? ReplayEventKind.StatusAdd : ReplayEventKind.StatusRemove,
                    Status = status
                });

            // 穩定排序：同一時間維持上面的順序。
            return events.OrderBy(e => e.T).ToArray();
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）審查第二輪新增：練習者的一筆出手紀錄（LA 行）換成這一場的排程秒數。
        /// 紀錄的 <paramref name="recordedNow"/> 對上這一場的 <paramref name="sessionNow"/>：照紀錄的時間播放時兩者是 local.T 與播放當下；
        /// 從段落開始時是段落零點（紀錄的 t）與零點當下。結束早於開始的紀錄由 LocalPlayerActionLog.RecordSpan 當成和開始相同。
        /// </summary>
        internal static (double Start, double End) MapLocalAction(LocalActionEvent local, double recordedNow, double sessionNow)
            => (sessionNow - (recordedNow - local.T), sessionNow + (local.End - recordedNow));

        /// <summary>
        /// 繁中服分支（2026-12-19）審查第二輪新增：從段落開始時（紀錄的 <paramref name="recordedNow"/> 是零點），
        /// 零點之前開始的這筆出手紀錄在零點時還沒結束（讀條），要寫回出手紀錄；瞬發與普攻的結束等於開始，已經過去，不寫。
        /// </summary>
        internal static bool InProgressAt(LocalActionEvent local, double recordedNow)
            => local.T < recordedNow && local.End >= recordedNow;
    }
}
