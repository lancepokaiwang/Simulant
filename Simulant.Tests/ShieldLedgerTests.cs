// 繁中服分支新增（2026-12-15）：護盾帳本測試。
using System.Collections.Generic;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class ShieldLedgerTests {
    private static List<(ushort Status, uint Source, double Absorbed, bool Depleted)> NewReport() {
      return new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
    }

    private static bool AllActive(ushort s, uint src) { return true; }

    [Fact]
    public void PartialAbsorb() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 20000);
      var rep = NewReport();
      Assert.Equal(0, l.Absorb(1, 15000, AllActive, rep));
      Assert.Single(rep);
      Assert.Equal((ushort)2609, rep[0].Status);
      Assert.Equal(9u, rep[0].Source);
      Assert.Equal(15000, rep[0].Absorbed);
      Assert.False(rep[0].Depleted);

      rep = NewReport();
      Assert.Equal(5000, l.Absorb(1, 10000, AllActive, rep));
      Assert.Equal(5000, rep[0].Absorbed);
      Assert.True(rep[0].Depleted);
    }

    [Fact]
    public void FifoOrder() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 5000);
      l.Add(1, 1178, 9, 10000);
      var rep = NewReport();
      Assert.Equal(0, l.Absorb(1, 8000, AllActive, rep));
      Assert.Equal(2, rep.Count);
      Assert.Equal((ushort)2609, rep[0].Status);
      Assert.Equal(5000, rep[0].Absorbed);
      Assert.True(rep[0].Depleted);
      Assert.Equal((ushort)1178, rep[1].Status);
      Assert.Equal(3000, rep[1].Absorbed);
      Assert.False(rep[1].Depleted);
    }

    [Fact]
    public void SkipsInactiveShield() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 5000);
      var rep = NewReport();
      Assert.Equal(3000, l.Absorb(1, 3000, (s, src) => s != 2609, rep));
      Assert.Empty(rep);
      // 已被移除：之後即使判定為有效也不會吸收。
      Assert.Equal(3000, l.Absorb(1, 3000, AllActive, NewReport()));
    }

    [Fact]
    public void ReAddResets() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 5000);
      Assert.Equal(0, l.Absorb(1, 4000, AllActive, NewReport()));
      l.Add(1, 2609, 9, 5000);
      var rep = NewReport();
      Assert.Equal(0, l.Absorb(1, 5000, AllActive, rep));
      Assert.Equal(5000, rep[0].Absorbed);
      Assert.True(rep[0].Depleted);
    }

    [Fact]
    public void OtherTargetUntouched() {
      var l = new ShieldLedger();
      l.Add(2, 2609, 9, 5000);
      var rep = NewReport();
      Assert.Equal(1000, l.Absorb(1, 1000, AllActive, rep));
      Assert.Empty(rep);
      Assert.Equal(0, l.Absorb(2, 1000, AllActive, NewReport()));
    }

    // 受傷就消失、但不是護盾的減傷狀態（例如侍的 3853）用量 0 登記：被打到時不吸收，回報用完（執行時由 BreakShields 移除）。
    [Fact]
    public void ZeroAmountEntryDepletesWithoutAbsorbing() {
      var l = new ShieldLedger();
      l.Add(1, 3853, 9, 0);
      var rep = NewReport();
      Assert.Equal(12000, l.Absorb(1, 12000, AllActive, rep));
      Assert.Single(rep);
      Assert.Equal((ushort)3853, rep[0].Status);
      Assert.Equal(0, rep[0].Absorbed);
      Assert.True(rep[0].Depleted);
      // 已移除：下一次不再回報。
      rep = NewReport();
      Assert.Equal(12000, l.Absorb(1, 12000, AllActive, rep));
      Assert.Empty(rep);
    }

    // 隊伍列表的黃條：只算這個目標還有效的護盾剩餘量，到期的順便丟掉。
    [Fact]
    public void RemainingSumsActiveShieldsOfTarget() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 20000);
      l.Add(1, 1362, 8, 23000);
      l.Add(2, 2609, 9, 5000);
      l.Absorb(1, 5000, AllActive, NewReport());
      Assert.Equal(38000, l.Remaining(1, AllActive));
      Assert.Equal(23000, l.Remaining(1, (status, source) => status != 2609));
      // 到期的已丟棄：之後即使當作有效也不再計入。
      Assert.Equal(23000, l.Remaining(1, AllActive));
      Assert.Equal(5000, l.Remaining(2, AllActive));
      Assert.Equal(0, l.Remaining(3, AllActive));
    }

    [Fact]
    public void ClearRemovesAll() {
      var l = new ShieldLedger();
      l.Add(1, 2609, 9, 5000);
      l.Clear();
      Assert.Equal(1000, l.Absorb(1, 1000, AllActive, NewReport()));
    }
  }
}
