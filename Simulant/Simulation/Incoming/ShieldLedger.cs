// 繁中服分支新增（2026-12-15）：護盾帳本（定量吸收；純邏輯，不依賴遊戲記憶體）。
// 遊戲的護盾狀態只有百分比，沒有剩餘量；這裡自己記每個護盾還能吸多少傷害，依加入順序吸收。
using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Incoming {
  /// <summary>執行緒安全（內部 lock）。</summary>
  internal sealed class ShieldLedger {
    private sealed class Shield {
      internal uint Target;
      internal ushort Status;
      internal uint Source;
      internal double Remaining;
    }

    private readonly object _lock = new object();
    private readonly List<Shield> _shields = new List<Shield>();

    /// <summary>同一個（目標、狀態、施放者）再加一次時重設剩餘量（保留原本的順序）。</summary>
    internal void Add(uint targetId, ushort status, uint sourceId, double amount) {
      lock (_lock) {
        foreach (Shield s in _shields) {
          if (s.Target == targetId && s.Status == status && s.Source == sourceId) {
            s.Remaining = amount;
            return;
          }
        }
        _shields.Add(new Shield { Target = targetId, Status = status, Source = sourceId, Remaining = amount });
      }
    }

    /// <summary>
    /// 依加入順序吸收；isActive(status, sourceId) 為 false 的護盾（已到期）丟棄、不吸收。
    /// 回傳吸收後剩下的傷害。
    /// </summary>
    internal double Absorb(uint targetId, double damage, Func<ushort, uint, bool> isActive,
        List<(ushort Status, uint Source, double Absorbed, bool Depleted)> report) {
      lock (_lock) {
        double left = damage;
        for (int i = 0; i < _shields.Count;) {
          Shield s = _shields[i];
          if (s.Target != targetId) { i++; continue; }
          if (!isActive(s.Status, s.Source)) { _shields.RemoveAt(i); continue; }
          if (left <= 0) { i++; continue; }
          double take = Math.Min(left, s.Remaining);
          s.Remaining -= take;
          left -= take;
          bool depleted = s.Remaining <= 0;
          report?.Add((s.Status, s.Source, take, depleted));
          if (depleted) _shields.RemoveAt(i);
          else i++;
        }
        return left;
      }
    }

    /// <summary>
    /// 目標身上還有效的護盾剩餘量合計（隊伍列表的黃條用）；isActive 為 false 的護盾（已到期）順便丟棄。
    /// isActive 在帳本的鎖內呼叫：只能查呼叫前讀好的快照，不能呼叫任何管理器。
    /// </summary>
    internal double Remaining(uint targetId, Func<ushort, uint, bool> isActive) {
      lock (_lock) {
        double total = 0;
        for (int i = 0; i < _shields.Count;) {
          Shield s = _shields[i];
          if (s.Target != targetId) { i++; continue; }
          if (!isActive(s.Status, s.Source)) { _shields.RemoveAt(i); continue; }
          total += Math.Max(0, s.Remaining);
          i++;
        }
        return total;
      }
    }

    internal void Clear() {
      lock (_lock) _shields.Clear();
    }
  }
}
