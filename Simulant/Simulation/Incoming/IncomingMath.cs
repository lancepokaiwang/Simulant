// 繁中服分支新增（2026-12-15）：首領傷害的減傷計算（純邏輯，不依賴遊戲記憶體）。
// 各組減傷相乘。同一狀態或同組互斥減傷只計一次。
using System.Collections.Generic;

namespace Simulant.Simulation.Incoming {
  internal enum DamageKind { Physical, Magical }

  /// <summary>行屍走肉、死鬥這類血量不會低於 1 的是 HpFloor；無敵是 Invulnerable。</summary>
  internal enum MitigationSpecial { None, Invulnerable, HpFloor }

  internal struct MitigationEntry {
    internal MitigationEntry(double physical, double magical, bool onSource = false, MitigationSpecial special = MitigationSpecial.None) {
      Physical = physical;
      Magical = magical;
      OnSource = onSource;
      Special = special;
    }

    /// <summary>物理減傷（0.10 = 減 10%）。</summary>
    internal double Physical;
    /// <summary>魔法減傷（0.10 = 減 10%）。</summary>
    internal double Magical;
    /// <summary>true：加在首領身上（雪仇、牽制、昏亂、武裝解除）。</summary>
    internal bool OnSource;
    internal MitigationSpecial Special;
  }

  internal struct MitigationResult {
    internal double Multiplier;
    internal IReadOnlyList<(ushort Status, double Percent)> Applied;
    internal bool Invulnerable;
    internal bool HpFloor;
  }

  internal static class IncomingMath {
    // 只有單一可辨識的來源才能套用條件倍率。舊重播或來源衝突時沿用資料表。
    internal static uint? UniqueSource(IEnumerable<(ushort Status, uint Source)> pairs, ushort status) {
      uint? source = null;
      foreach (var pair in pairs) {
        if (pair.Status != status) continue;
        if (pair.Source == 0 || pair.Source == 0xE0000000 ||
            (source.HasValue && source.Value != pair.Source)) return null;
        source = pair.Source;
      }
      return source;
    }

    internal static bool? EnhancedIntervention(uint? mitigationPercent)
      => mitigationPercent == 20 ? true : mitigationPercent == 10 ? false : (bool?)null;

    // 同一等級下各組內的減傷比例相同。只共用去重鍵，回報仍顯示實際狀態。
    private static ushort MitigationKey(ushort status) {
      switch (status) {
        case 1951: // 策動
        case 1934: // 行吟
        case 1826: // 防守之桑巴
          return 1951;
        case 2618: // 堅角清汁
        case 2619: // 寄生清汁
          return 2618;
        default:
          return status;
      }
    }

    /// <summary>
    /// targetStatuses：目標身上的狀態；sourceStatuses：首領身上的狀態。同一個狀態編號只算一次。
    /// OnSource 的項目只從 sourceStatuses 算，其他只從 targetStatuses 算。表裡沒有的狀態忽略。
    /// </summary>
    internal static MitigationResult Mitigate(DamageKind kind, IEnumerable<ushort> targetStatuses,
        IEnumerable<ushort> sourceStatuses, IReadOnlyDictionary<ushort, MitigationEntry> table,
        bool? knightResolveFromSelf = null, bool? interventionEnhancedAtCast = null) {
      var applied = new List<(ushort Status, double Percent)>();
      var seen = new HashSet<ushort>();
      double multiplier = 1.0;
      bool invulnerable = false, hpFloor = false;

      void Scan(IEnumerable<ushort> statuses, bool onSource) {
        if (statuses == null) return;
        foreach (ushort status in statuses) {
          if (!table.TryGetValue(status, out MitigationEntry e)) continue;
          if (e.OnSource != onSource) continue;
          if (!seen.Add(onSource ? status : MitigationKey(status))) continue;
          double percent = kind == DamageKind.Physical ? e.Physical : e.Magical;
          // PaladinActions：堅守由聖盾陣給自己或由干預給隊友。干預看出手時施放者的狀態。
          // 沒有來源或出手快照的舊資料保留原表。不可用受擊時身上的鐵壁反推。
          if (!onSource && status == 2675 && knightResolveFromSelf.HasValue)
            percent = knightResolveFromSelf.Value ? 0.15 : 0.10;
          if (!onSource && status == 1174 && interventionEnhancedAtCast.HasValue)
            percent = interventionEnhancedAtCast.Value ? 0.20 : 0.10;
          if (percent != 0) {
            multiplier *= 1.0 - percent;
            applied.Add((status, percent));
          }
          if (e.Special == MitigationSpecial.Invulnerable) invulnerable = true;
          else if (e.Special == MitigationSpecial.HpFloor) hpFloor = true;
        }
      }

      Scan(targetStatuses, false);
      Scan(sourceStatuses, true);

      return new MitigationResult {
        Multiplier = invulnerable ? 0.0 : multiplier,
        Applied = applied,
        Invulnerable = invulnerable,
        HpFloor = hpFloor,
      };
    }
  }
}
