// 繁中服分支新增（2026-12-15）：首領傷害——假隊友計畫的挑選規則（純邏輯，不依賴 U7a 或遊戲）。
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Incoming {
  /// <summary>計畫項目，欄位對應 FruIncomingTypes 的 PlannedStatus（取 At／Source／Target／Status／Buster）。</summary>
  internal struct PlanItem {
    public double At;
    public int Source;
    public int Target;
    public ushort Status;
    public int Buster;

    public PlanItem(double at, int source, int target, ushort status, int buster) {
      At = at; Source = source; Target = target; Status = status; Buster = buster;
    }
  }

  internal static class IncomingPlan {
    /// <summary>職能技能：鐵壁、雪仇、牽制、昏亂。替身職業與紀錄不同時，練習者位置只放這些。</summary>
    internal static readonly ushort[] RoleActionStatuses = { 1191, 1193, 1195, 1203 };

    /// <summary>
    /// 一般時間軸要放的項目：Buster == 0，而且不是練習者放的（示範模式除外）。
    /// 示範模式下替身職業和紀錄不同時，練習者位置只放 RoleActionStatuses。
    /// </summary>
    internal static IEnumerable<PlanItem> Regular(IEnumerable<PlanItem> all, int practiceSlot, bool demo, bool standInJobMatches) {
      return all.Where(p => p.Buster == 0 && Allowed(p, practiceSlot, demo, standInJobMatches));
    }

    /// <summary>
    /// 死刑實際打到 actualTarget：用紀錄裡「被打的人是 actualTarget」那一組，時間平移成 thisHitAt − 那一次的命中時間；
    /// 紀錄裡這位坦克沒有被打過時回傳空集合。練習者放的照 Regular 的規則排除。
    /// 死刑項目（Buster != 0）歸屬於時間上最近的那一次命中。
    /// </summary>
    internal static IEnumerable<PlanItem> BusterSet(IEnumerable<PlanItem> all, double[] busterHitAt, int[] busterTarget,
        int actualTarget, double thisHitAt, int practiceSlot, bool demo, bool standInJobMatches) {
      int hit = Array.IndexOf(busterTarget, actualTarget);
      if (hit < 0) return Enumerable.Empty<PlanItem>();
      double shift = thisHitAt - busterHitAt[hit];
      var result = new List<PlanItem>();
      foreach (var p in all) {
        if (p.Buster == 0 || !Allowed(p, practiceSlot, demo, standInJobMatches)) continue;
        if (NearestHit(busterHitAt, p.At) != hit) continue;
        var q = p;
        q.At += shift;
        result.Add(q);
      }
      return result;
    }

    /// <summary>
    /// 該位置的治療是否照放：source == -1（紀錄裡無法歸屬到位置的來源）一定放（1）；
    /// source == practiceSlot 而且不是示範模式時由練習者自己放，不放（0）；其他位置 1。
    /// 〔FF Logs〕資料裡已沒有 Combined HoTs（−2），不需要折扣規則。
    /// </summary>
    internal static double HealFactor(int source, int practiceSlot, bool demo) {
      return source == practiceSlot && !demo ? 0 : 1;
    }

    private static bool Allowed(PlanItem p, int practiceSlot, bool demo, bool standInJobMatches) {
      if (p.Source != practiceSlot) return true;
      if (!demo) return false;
      return standInJobMatches || Array.IndexOf(RoleActionStatuses, p.Status) >= 0;
    }

    private static int NearestHit(double[] hitAt, double t) {
      int best = 0;
      for (int i = 1; i < hitAt.Length; i++)
        if (Math.Abs(hitAt[i] - t) < Math.Abs(hitAt[best] - t)) best = i;
      return best;
    }
  }
}
