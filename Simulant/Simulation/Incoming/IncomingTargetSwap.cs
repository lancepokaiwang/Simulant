// 繁中服分支新增（2026-12-20）：首領傷害——隨機點名時，假隊友計畫的對象依實際被點的人換過來（純邏輯，不依賴 U7a 或遊戲）。
// 朋友回報（2026-12-20，0.5.0-tc.10）：絕 光暗未來殲滅戰 P2 光之暴走的光錘點到 D4，光爆後 D4 剩約 5,600 血，中央塔前沒人補，被侵蝕光打死。
// 假隊友的治療照參考那一場的對象重播：那一場光錘是 MT、H2，H2 光爆後剩約 5.6 萬、中央塔前被補回約 14 萬〔FF Logs〕；
// 九場通關紀錄裡被點光錘的非坦克到中央塔時都已補回 10～14 萬〔FF Logs〕。使用者決定（2026-12-20）：照死刑的做法，把對象換給實際被點的人。
// 執行時的呼叫在 U7aPreset.Incoming（SwapIncomingTargets）。
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Incoming {
  internal static class IncomingTargetSwap {
    /// <summary>坦克的位置（0 MT、1 ST），配對時坦克先對坦克。</summary>
    private static bool IsTank(int slot) => slot == 0 || slot == 1;

    /// <summary>
    /// 紀錄裡被點的是 reference，這一場實際是 actual：回傳位置對照表（長度 size，沒換的對到自己）。
    /// 兩邊都有的人不換；其餘的兩兩互換（紀錄的人 ↔ 實際的人），坦克先對坦克，其餘照順序。人數不同時只換到較少的那一邊為止。
    /// </summary>
    internal static int[] Pair(IReadOnlyList<int> reference, IReadOnlyList<int> actual, int size = 8) {
      if (reference == null) throw new ArgumentNullException(nameof(reference));
      if (actual == null) throw new ArgumentNullException(nameof(actual));
      var map = Enumerable.Range(0, size).ToArray();
      var from = reference.Where(slot => slot >= 0 && slot < size && !actual.Contains(slot)).Distinct().ToList();
      var to = actual.Where(slot => slot >= 0 && slot < size && !reference.Contains(slot)).Distinct().ToList();
      foreach (var slot in from) {
        if (to.Count == 0)
          break;
        var index = to.FindIndex(other => IsTank(other) == IsTank(slot));
        var pick = to[index < 0 ? 0 : index];
        to.Remove(pick);
        map[slot] = pick;
        map[pick] = slot;
      }
      return map;
    }

    // 光錘換人時，坦克和非坦克的血量基準不同。跨組沿用該次治療、護盾的原量，
    // 只按收受者相對自己紀錄位置的裝備差異縮放，避免 D4 收到 MT 的量時又被打六折。
    internal static int SupportScaleSlot(int recorded, int recipient)
      => IsTank(recorded) == IsTank(recipient) ? recorded : recipient;

    /// <summary>照對照表換位置；沒有對照表、首領（負數）或超出範圍的不換。</summary>
    internal static int Map(int[] map, int slot)
      => map != null && slot >= 0 && slot < map.Length ? map[slot] : slot;

    /// <summary>計畫項目的對象：別人給的才換；自己給自己的（自然回復、自己的減傷）留在原位。</summary>
    internal static int MapItem(int[] map, int source, int target)
      => source == target ? target : Map(map, target);
  }
}
