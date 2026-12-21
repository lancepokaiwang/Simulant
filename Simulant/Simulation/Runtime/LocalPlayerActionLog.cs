using System;
using System.Collections.Generic;
using System.Globalization;

namespace Simulant.Simulation.Runtime
{
    /// <summary>本機角色出手的種類（繁中服分支（2026-12-19）新增，見 <see cref="LocalPlayerActionLog"/>）。</summary>
    internal enum LocalPlayerActionKind : byte
    {
        /// <summary>瞬發的技能或一般動作（包含外掛自己結算的技能、極限技、沒有模擬效果的技能）。</summary>
        Instant,
        /// <summary>讀條技能：從送出請求（開始讀條）到讀條結束（讀完或取消）。</summary>
        Cast,
        /// <summary>自動攻擊（普攻）命中。</summary>
        AutoAttack
    }

    /// <summary>一筆本機角色的出手紀錄。時間都是副本那一邊排程器的會話絕對秒數。</summary>
    internal readonly struct LocalPlayerActionRecord
    {
        internal LocalPlayerActionRecord(double start, double end, uint actionId, LocalPlayerActionKind kind)
        {
            Start = start;
            End = end;
            ActionId = actionId;
            Kind = kind;
        }

        /// <summary>出手（瞬發、普攻）或開始讀條的時刻。</summary>
        internal double Start { get; }

        /// <summary>瞬發與普攻和 <see cref="Start"/> 相同；讀條是讀條結束的時刻，還沒結束時先用預計結束的時刻。</summary>
        internal double End { get; }

        /// <summary>請求裡的技能編號（一般動作是 GeneralAction 的編號）；普攻是普攻的技能編號。</summary>
        internal uint ActionId { get; }

        internal LocalPlayerActionKind Kind { get; }

        /// <summary>這筆紀錄和 [from, to] 有沒有重疊（端點相接也算）。</summary>
        internal bool Overlaps(double from, double to) => Start <= to && End >= from;

        public override string ToString()
        {
            var kind = Kind == LocalPlayerActionKind.Cast ? "讀條" : Kind == LocalPlayerActionKind.AutoAttack ? "普攻" : "瞬發";
            return Kind == LocalPlayerActionKind.Cast
                ? string.Format(CultureInfo.InvariantCulture, "{0} {1} {2:0.000}～{3:0.000}", kind, ActionId, Start, End)
                : string.Format(CultureInfo.InvariantCulture, "{0} {1} {2:0.000}", kind, ActionId, Start);
        }
    }

    /// <summary>
    /// 本機角色（練習者本人）最近的出手紀錄（繁中服分支（2026-12-19）新增，絕 亞歷山大殲滅戰 P4 靜止命令：〔攻略〕判定那一刻用技能或普攻也算動）。
    /// 由 SimActionService 在本機技能被接受、讀條開始與結束、普攻命中時寫入（本人旁觀時不寫），
    /// 重播時改由重播驅動照紀錄的 LA 行寫入（<see cref="RecordSpan"/>）；副本的預設透過 SimScene.LocalPlayerActedBetween 查詢。
    /// 寫入在「玩家技能」那一邊的排程執行緒或技能請求的輪詢執行緒，查詢在副本的排程執行緒，所以全部操作都在自己的鎖內；
    /// 鎖內不呼叫任何外部程式，不會和其他鎖互相等待。
    /// 只保留最近 <see cref="Capacity"/> 筆（環狀緩衝區），舊的自動丟掉。不依賴遊戲記憶體，Simulant.Tests 有單元測試。
    /// </summary>
    internal sealed class LocalPlayerActionLog
    {
        /// <summary>最多保留幾筆。普攻約 2.5 秒一次，加上技能，64 筆大約涵蓋最近 30 秒以上。〔自訂〕</summary>
        internal const int Capacity = 64;

        private readonly object _gate = new object();
        private readonly LocalPlayerActionRecord[] _records = new LocalPlayerActionRecord[Capacity];
        // 讀條還沒結束時記下它的請求物件，讀條結束時用來找回同一筆紀錄；結束後清成 null。
        private readonly object[] _castKeys = new object[Capacity];
        private int _next, _count;

        /// <summary>記一筆瞬發技能或普攻。時間不是有限數時不記。</summary>
        internal void Record(double time, uint actionId, LocalPlayerActionKind kind)
        {
            if (!IsFinite(time))
                return;

            lock (_gate)
                Add(new LocalPlayerActionRecord(time, time, actionId, kind), null);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：記一筆已經知道開始與結束的紀錄（重播時照紀錄寫入；讀條是整段，瞬發與普攻的結束等於開始）。
        /// 時間不是有限數時不記；結束早於開始時當成和開始相同。
        /// </summary>
        internal void RecordSpan(double start, double end, uint actionId, LocalPlayerActionKind kind)
        {
            if (!IsFinite(start))
                return;

            var finish = IsFinite(end) ? Math.Max(start, end) : start;
            lock (_gate)
                Add(new LocalPlayerActionRecord(start, finish, actionId, kind), null);
        }

        /// <summary>
        /// 記一段開始讀條。<paramref name="key"/> 是這次讀條的請求物件，讀條結束時用 <see cref="EndCast(object, double, bool)"/> 傳同一個物件。
        /// 結束先用「開始＋預計讀條秒數」，萬一沒有收到結束通知，也不會一直算成還在讀條。
        /// </summary>
        internal void BeginCast(object key, double time, uint actionId, double expectedSeconds)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (!IsFinite(time))
                return;

            var end = time + (IsFinite(expectedSeconds) && expectedSeconds > 0 ? expectedSeconds : 0);
            lock (_gate)
            {
                // 同一個請求不會重複開始；保險起見先結束舊的那筆。
                CloseCast(key, time, completed: false, out _);
                Add(new LocalPlayerActionRecord(time, end, actionId, LocalPlayerActionKind.Cast), key);
            }
        }

        /// <summary>
        /// 結束一段讀條。讀完（<paramref name="completed"/> 為 true）時，結束取這一刻和預計結束的較晚者
        /// （外掛在進入滑步窗口時就結算，讀條條其實還要再走一下）；取消時就是這一刻。找不到對應的讀條時不做事。
        /// </summary>
        internal void EndCast(object key, double time, bool completed)
            => EndCast(key, time, completed, out _);

        /// <summary>同 <see cref="EndCast(object, double, bool)"/>，找到時傳回 true 和結束後的紀錄（寫進重播檔用）。</summary>
        internal bool EndCast(object key, double time, bool completed, out LocalPlayerActionRecord record)
        {
            record = default(LocalPlayerActionRecord);
            if (key == null || !IsFinite(time))
                return false;

            lock (_gate)
                return CloseCast(key, time, completed, out record);
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增：丟掉還沒結束的那段讀條（送出了讀條請求，但客戶端從來沒有真的開始讀條，例如請求被退回），
        /// 不留下一段很短的假讀條。找不到時傳回 false。
        /// </summary>
        internal bool DiscardCast(object key)
        {
            if (key == null)
                return false;

            lock (_gate)
            {
                for (var i = 0; i < _count; i++)
                {
                    if (!ReferenceEquals(_castKeys[Index(i)], key))
                        continue;

                    // 後面的紀錄往前移一格，維持由舊到新的順序。
                    for (var j = i; j < _count - 1; j++)
                    {
                        _records[Index(j)] = _records[Index(j + 1)];
                        _castKeys[Index(j)] = _castKeys[Index(j + 1)];
                    }

                    var lastIndex = Index(_count - 1);
                    _records[lastIndex] = default(LocalPlayerActionRecord);
                    _castKeys[lastIndex] = null;
                    _next = lastIndex;
                    _count--;
                    return true;
                }
            }

            return false;
        }

        /// <summary>清掉全部紀錄（每場模擬開始時）。</summary>
        internal void Clear()
        {
            lock (_gate)
            {
                Array.Clear(_records, 0, _records.Length);
                Array.Clear(_castKeys, 0, _castKeys.Length);
                _next = 0;
                _count = 0;
            }
        }

        /// <summary>
        /// [from, to]（會話絕對秒數，含端點）之間本機角色有沒有出手：瞬發或普攻的時刻落在區間內，或讀條期間和區間重疊。
        /// from 大於 to 或不是數字時視為空區間，傳回 false。
        /// </summary>
        internal bool ActedBetween(double from, double to)
        {
            if (double.IsNaN(from) || double.IsNaN(to) || from > to)
                return false;

            lock (_gate)
            {
                for (var i = 0; i < _count; i++)
                    if (_records[Index(i)].Overlaps(from, to))
                        return true;
            }

            return false;
        }

        /// <summary>和 [from, to] 重疊的紀錄，依開始時間排序（寫日誌用）。區間無效時傳回空陣列。</summary>
        internal LocalPlayerActionRecord[] Between(double from, double to)
        {
            if (double.IsNaN(from) || double.IsNaN(to) || from > to)
                return Array.Empty<LocalPlayerActionRecord>();

            var found = new List<LocalPlayerActionRecord>();
            lock (_gate)
            {
                for (var i = 0; i < _count; i++)
                {
                    var record = _records[Index(i)];
                    if (record.Overlaps(from, to))
                        found.Add(record);
                }
            }

            found.Sort((a, b) => a.Start.CompareTo(b.Start));
            return found.ToArray();
        }

        /// <summary>目前保留的筆數（測試用）。</summary>
        internal int Count
        {
            get
            {
                lock (_gate)
                    return _count;
            }
        }

        private void Add(LocalPlayerActionRecord record, object castKey)
        {
            _records[_next] = record;
            _castKeys[_next] = castKey;
            _next = (_next + 1) % Capacity;
            if (_count < Capacity)
                _count++;
        }

        private bool CloseCast(object key, double time, bool completed, out LocalPlayerActionRecord closed)
        {
            for (var i = 0; i < _count; i++)
            {
                var index = Index(i);
                if (!ReferenceEquals(_castKeys[index], key))
                    continue;

                var record = _records[index];
                var end = completed ? Math.Max(time, record.End) : time;
                closed = new LocalPlayerActionRecord(record.Start, Math.Max(record.Start, end), record.ActionId, record.Kind);
                _records[index] = closed;
                _castKeys[index] = null;
                return true;
            }

            closed = default(LocalPlayerActionRecord);
            return false;
        }

        // 第 i 筆（0 是最舊的）在陣列裡的位置。
        private int Index(int i) => (_next - _count + i + Capacity) % Capacity;

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
