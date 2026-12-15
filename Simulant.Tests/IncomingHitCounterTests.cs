// 繁中服分支新增（2026-12-15）：首領出招計數（綁定用）的測試。
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class IncomingHitCounterTests {
    [Fact]
    public void FirstHitStartsOne() {
      var c = new IncomingHitCounter(1.0);
      Assert.Equal(1, c.Register(10, false));
    }

    [Fact]
    public void WithinGapSameHit() {
      var c = new IncomingHitCounter(1.0);
      c.Register(10, false);
      Assert.Equal(0, c.Register(10.9, false));
      Assert.Equal(0, c.Register(11.8, false));
      Assert.Equal(1, c.Count);
    }

    [Fact]
    public void BeyondGapNextHit() {
      var c = new IncomingHitCounter(1.0);
      c.Register(10, false);
      Assert.Equal(2, c.Register(11.01, false));
    }

    [Fact]
    public void AutosIgnored() {
      // 普攻不更新「上一下」的時間，所以 7.0 − 5.5 ＞ 1 是第 2 次。
      var c = new IncomingHitCounter(1.0);
      Assert.Equal(0, c.Register(5, true));
      Assert.Equal(1, c.Register(5.5, false));
      Assert.Equal(0, c.Register(6.4, true));
      Assert.Equal(2, c.Register(7.0, false));
    }

    [Fact]
    public void ResetStartsOver() {
      var c = new IncomingHitCounter(1.0);
      c.Register(10, false);
      c.Reset();
      Assert.Equal(0, c.Count);
      Assert.Equal(1, c.Register(10.5, false));
    }
  }
}
