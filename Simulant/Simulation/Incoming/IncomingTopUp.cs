// 繁中服分支新增（2026-12-16）：首領傷害——假補師把坦克補滿（純邏輯，不依賴 U7a 或遊戲）。
// 使用者回報（2026-12-16）：自己當 ST，P5 復樂園第一輪開全減，吃完第一下孤翼後補師沒補，第二下當場被打死。
// 假隊友的治療原本只照參考那一場的時間和量重播，不看實際血量；紀錄裡那位坦克開了無敵沒掉血，補師也就沒補他。
// 使用者決定：假補師盡量把坦克補滿。執行時的呼叫在 U7aPreset.Incoming（ScheduleTankTopUp）。
using System.Collections.Generic;

namespace Simulant.Simulation.Incoming {
  /// <summary>一位坦克目前的血量（PickTank 用）。</summary>
  internal struct TankHp {
    public int Slot;
    public bool Alive;
    public double Hp;
    public double MaxHp;

    public TankHp(int slot, bool alive, double hp, double maxHp) {
      Slot = slot; Alive = alive; Hp = hp; MaxHp = maxHp;
    }
  }

  internal static class IncomingTopUp {
    /// <summary>
    /// 同一位補師兩次補坦克的間隔（秒），一個 GCD。兩位補師錯開半個間隔輪流，所以每 1.25 秒有一次。〔自訂〕
    /// 復樂園兩下孤翼相隔約 2.9 秒〔記錄檔〕（使用者 2026-12-16 的日誌），這段期間兩位補師至少各補一次。
    /// </summary>
    internal const double Interval = 2.5;

    /// <summary>
    /// 每次最多補坦克最大血量的這個比例（坦克約 20～24 萬血時每次約 4～5 萬）。〔自訂〕
    /// 和紀錄裡補師單體治療（含能力技）每下約 2～5 萬同一個量級〔FF Logs〕（FruIncomingData.PlayerHeal：神名約 5 萬、寄生清汁約 4.2 萬）。
    /// </summary>
    internal const double Fraction = 0.2;

    /// <summary>坦克的位置（0 MT、1 ST）。</summary>
    internal static readonly int[] TankSlots = { 0, 1 };

    /// <summary>補師的位置（2 H1、3 H2）。</summary>
    internal static readonly int[] HealerSlots = { 2, 3 };

    /// <summary>要補的坦克：活著、沒滿血、血量比例最低的那位；同比例取前面的。都滿血或都陣亡時回傳 −1。</summary>
    internal static int PickTank(IReadOnlyList<TankHp> tanks) {
      var best = -1;
      var bestRatio = double.MaxValue;
      foreach (var tank in tanks) {
        if (!tank.Alive || tank.MaxHp <= 0 || tank.Hp <= 0 || tank.Hp >= tank.MaxHp)
          continue;
        var ratio = tank.Hp / tank.MaxHp;
        if (ratio < bestRatio) {
          best = tank.Slot;
          bestRatio = ratio;
        }
      }
      return best;
    }

    /// <summary>這一次補多少：最大血量 × fraction，不超過缺口；沒有缺口時回傳 0。</summary>
    internal static double Amount(double hp, double maxHp, double fraction = Fraction) {
      if (maxHp <= 0 || hp >= maxHp)
        return 0;
      var missing = maxHp - (hp < 0 ? 0 : hp);
      var heal = maxHp * fraction;
      return heal < missing ? heal : missing;
    }

    /// <summary>這位補師會不會自動補坦克：練習者本人（不是示範模式）要自己補，不代補；其他照補。規則同 IncomingPlan.HealFactor。</summary>
    internal static bool Acts(int healerSlot, int practiceSlot, bool demo) {
      return IncomingPlan.HealFactor(healerSlot, practiceSlot, demo) != 0;
    }
  }
}
