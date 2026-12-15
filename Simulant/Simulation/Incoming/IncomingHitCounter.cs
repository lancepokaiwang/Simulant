// 繁中服分支新增（2026-12-15）：首領出招的計數（綁定用；純邏輯，不依賴遊戲記憶體）。
// 和產生器（tools/fflogs/gen_fru_incoming.py）的算法相同：不含普攻、不分技能，和上一下相隔超過 gap 秒算下一次出招。〔自訂〕
namespace Simulant.Simulation.Incoming {
  /// <summary>非執行緒安全，呼叫端加鎖。</summary>
  internal sealed class IncomingHitCounter {
    private readonly double _gap;
    private double _lastHitAt = double.NegativeInfinity;

    /// <param name="gap">出招的間隔（秒），用目前階段的 IncomingPhase.HitGap（P1 是 1.0）。</param>
    internal IncomingHitCounter(double gap) {
      _gap = gap;
    }

    /// <summary>已經打下來的出招次數。</summary>
    internal int Count { get; private set; }

    /// <summary>
    /// 記下一下傷害。開始新的一次出招時回傳次數（從 1 數起），同一次的後續或普攻回傳 0。
    /// 普攻不算、也不更新「上一下」的時間。
    /// </summary>
    internal int Register(double now, bool isAuto) {
      if (isAuto) return 0;
      bool started = now - _lastHitAt > _gap;
      _lastHitAt = now;
      if (!started) return 0;
      Count++;
      return Count;
    }

    /// <summary>從頭數起。目前執行時換階段是重新建立計數器（BeginIncomingPhase），沒有呼叫這個方法；留給需要在同一個計數器上重數的情況。</summary>
    internal void Reset() {
      Count = 0;
      _lastHitAt = double.NegativeInfinity;
    }
  }
}
