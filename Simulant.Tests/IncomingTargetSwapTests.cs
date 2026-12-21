// 繁中服分支新增（2026-12-20）：首領傷害——隨機點名時，假隊友計畫的對象依實際被點的人換過來。
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class IncomingTargetSwapTests {
    // 位置 0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
    private static readonly int[] ReferenceHammer = { 0, 3 }; // 參考那一場的光錘：MT、H2

    [Fact]
    public void Swaps_the_reference_target_with_the_actual_one() {
      // 朋友回報那一場：光錘點到 D4、MT。MT 不變，H2 和 D4 互換。
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 7, 0 });
      Assert.Equal(7, IncomingTargetSwap.Map(map, 3));
      Assert.Equal(3, IncomingTargetSwap.Map(map, 7));
      Assert.Equal(0, IncomingTargetSwap.Map(map, 0));
      for (var slot = 1; slot < 7; slot++)
        if (slot != 3)
          Assert.Equal(slot, IncomingTargetSwap.Map(map, slot));
    }

    [Fact]
    public void Same_targets_as_the_reference_change_nothing() {
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 3, 0 });
      for (var slot = 0; slot < 8; slot++)
        Assert.Equal(slot, IncomingTargetSwap.Map(map, slot));
    }

    [Fact]
    public void Pairs_a_tank_with_a_tank_first() {
      // 點到 ST、D2：MT 的換給 ST，H2 的換給 D2。
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 5, 1 });
      Assert.Equal(1, IncomingTargetSwap.Map(map, 0));
      Assert.Equal(0, IncomingTargetSwap.Map(map, 1));
      Assert.Equal(5, IncomingTargetSwap.Map(map, 3));
      Assert.Equal(3, IncomingTargetSwap.Map(map, 5));
    }

    [Fact]
    public void Two_non_tanks_still_take_both_reference_targets() {
      // 點到 D1、D3（沒有坦克）：MT、H2 的各換給其中一人，每個人只對到一個。
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 4, 6 });
      var toMt = IncomingTargetSwap.Map(map, 0);
      var toH2 = IncomingTargetSwap.Map(map, 3);
      Assert.Contains(toMt, new[] { 4, 6 });
      Assert.Contains(toH2, new[] { 4, 6 });
      Assert.NotEqual(toMt, toH2);
      Assert.Equal(0, IncomingTargetSwap.Map(map, toMt));
      Assert.Equal(3, IncomingTargetSwap.Map(map, toH2));
    }

    [Fact]
    public void No_map_or_boss_targets_are_left_alone() {
      Assert.Equal(3, IncomingTargetSwap.Map(null, 3));
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 7, 0 });
      Assert.Equal(-1, IncomingTargetSwap.Map(map, -1));
      Assert.Equal(-2, IncomingTargetSwap.Map(map, -2));
    }

    [Fact]
    public void HammerSupportUsesRecipientBaselineOnlyAcrossTankBoundary() {
      for (int first = 0; first < 8; first++)
        for (int second = 0; second < 8; second++) {
          if (first == second) continue;
          var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { first, second });
          for (int slot = 0; slot < 8; slot++) {
            int recipient = map[slot];
            int expected = (slot < 2) != (recipient < 2) ? recipient : slot;
            Assert.Equal(expected, IncomingTargetSwap.SupportScaleSlot(slot, recipient));
          }
        }
    }

    [Fact]
    public void Only_items_given_by_someone_else_move() {
      var map = IncomingTargetSwap.Pair(ReferenceHammer, new[] { 7, 0 });
      // H1 → H2 的治療改給 D4；H2 自己的自然回復、技能留在 H2。
      Assert.Equal(7, IncomingTargetSwap.MapItem(map, 2, 3));
      Assert.Equal(3, IncomingTargetSwap.MapItem(map, 3, 3));
      // 沒有施放者（-1）的照樣換。
      Assert.Equal(7, IncomingTargetSwap.MapItem(map, -1, 3));
    }
  }
}
