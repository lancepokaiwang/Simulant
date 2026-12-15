// 繁中服分支新增（2026-12-15）：假隊友計畫的挑選規則測試。
using System.Linq;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class IncomingPlanTests {
    private static PlanItem Item(double at, int src, int tgt, ushort status, int buster = 0) {
      return new PlanItem { At = at, Source = src, Target = tgt, Status = status, Buster = buster };
    }

    private static PlanItem[] Sample() {
      return new[] {
        Item(10, 0, 0, 1000),            // 位置 0 自己放
        Item(11, 1, 0, 1001),            // ST 給 MT 的干預
        Item(12, 0, 0, 1191),            // 位置 0 的職能技能（鐵壁）
        Item(24, 0, 0, 2000, 1),         // 第 1 次死刑（打位置 0）
        Item(25, 1, 1, 2001, 1),         // 第 1 次死刑組內其他人
        Item(128, 1, 1, 3000, 2),        // 第 2 次死刑（打位置 1）
      };
    }

    [Fact]
    public void PracticeSlotSkipped() {
      var r = IncomingPlan.Regular(Sample(), 0, false, true).ToList();
      Assert.DoesNotContain(r, p => p.Source == 0);
      Assert.Contains(r, p => p.Source == 1 && p.Target == 0);
    }

    [Fact]
    public void DemoKeepsPracticeSlot() {
      var r = IncomingPlan.Regular(Sample(), 0, true, true).ToList();
      Assert.Contains(r, p => p.Source == 0 && p.Status == 1000);
    }

    [Fact]
    public void RoleActionsOnlyWhenJobDiffers() {
      var r = IncomingPlan.Regular(Sample(), 0, true, false).Where(p => p.Source == 0).ToList();
      Assert.Single(r);
      Assert.Equal(1191, r[0].Status);
      var all = IncomingPlan.Regular(Sample(), 0, true, false).ToList();
      Assert.Contains(all, p => p.Source == 1 && p.Status == 1001);
    }

    [Fact]
    public void BusterItemsExcludedFromRegular() {
      Assert.DoesNotContain(IncomingPlan.Regular(Sample(), 4, false, true), p => p.Buster != 0);
    }

    [Fact]
    public void BusterSetFollowsActualTarget() {
      var r = IncomingPlan.BusterSet(Sample(), new double[] { 26, 131 }, new[] { 0, 1 }, 0, 131, 4, false, true).ToList();
      Assert.Equal(2, r.Count);
      Assert.All(r, p => Assert.Equal(1, p.Buster));
      Assert.Contains(r, p => p.Status == 2000 && p.At == 24 + 105);
      Assert.Contains(r, p => p.Status == 2001 && p.At == 25 + 105);
      Assert.DoesNotContain(r, p => p.Status == 3000);
    }

    [Fact]
    public void BusterSetSecondSet() {
      var r = IncomingPlan.BusterSet(Sample(), new double[] { 26, 131 }, new[] { 0, 1 }, 1, 140, 4, false, true).ToList();
      Assert.Single(r);
      Assert.Equal(3000, r[0].Status);
      Assert.Equal(128 + 9, r[0].At);
    }

    [Fact]
    public void BusterSetLengthMismatchThrows() {
      Assert.Throws<System.ArgumentException>(() =>
        IncomingPlan.BusterSet(Sample(), new double[] { 26 }, new[] { 0, 1 }, 0, 26, 4, false, true).ToList());
    }

    [Fact]
    public void BusterSetEmptyForUnknownTank() {
      Assert.Empty(IncomingPlan.BusterSet(Sample(), new double[] { 26, 131 }, new[] { 0, 1 }, 2, 131, 4, false, true));
    }

    [Fact]
    public void BusterSetExcludesPracticeSlot() {
      var r = IncomingPlan.BusterSet(Sample(), new double[] { 26, 131 }, new[] { 0, 1 }, 0, 131, 0, false, true).ToList();
      Assert.DoesNotContain(r, p => p.Source == 0);
      Assert.Single(r);
    }

    [Theory]
    [InlineData(-1, 0, false, 1.0)]
    [InlineData(0, 0, false, 0.0)]
    [InlineData(0, 0, true, 1.0)]
    [InlineData(1, 0, false, 1.0)]
    public void HealFactorRules(int source, int slot, bool demo, double expected) {
      Assert.Equal(expected, IncomingPlan.HealFactor(source, slot, demo));
    }
  }
}
