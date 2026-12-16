// 繁中服分支新增（2026-12-16）：首領傷害——假補師把坦克補滿的挑選規則測試。
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class IncomingTopUpTests {
    private static TankHp Tank(int slot, double hp, double maxHp, bool alive = true) => new TankHp(slot, alive, hp, maxHp);

    [Fact]
    public void Picks_the_tank_with_the_lowest_health_ratio() {
      Assert.Equal(0, IncomingTopUp.PickTank(new[] { Tank(0, 100_000, 200_000), Tank(1, 180_000, 200_000) }));
      Assert.Equal(1, IncomingTopUp.PickTank(new[] { Tank(0, 236_295, 236_295), Tank(1, 105_680, 206_195) }));
    }

    [Fact]
    public void Compares_ratios_not_raw_health() {
      // MT 12 萬／24 萬（50%）、ST 11 萬／20 萬（55%）：補 MT。
      Assert.Equal(0, IncomingTopUp.PickTank(new[] { Tank(0, 120_000, 240_000), Tank(1, 110_000, 200_000) }));
    }

    [Fact]
    public void Picks_nobody_when_both_tanks_are_full_or_dead() {
      Assert.Equal(-1, IncomingTopUp.PickTank(new[] { Tank(0, 200_000, 200_000), Tank(1, 200_000, 200_000) }));
      Assert.Equal(-1, IncomingTopUp.PickTank(new[] { Tank(0, 0, 200_000, alive: false), Tank(1, 200_000, 200_000) }));
    }

    [Fact]
    public void Skips_a_dead_tank() {
      Assert.Equal(1, IncomingTopUp.PickTank(new[] { Tank(0, 0, 200_000, alive: false), Tank(1, 190_000, 200_000) }));
    }

    [Fact]
    public void Breaks_a_tie_in_favour_of_the_first_tank() {
      Assert.Equal(0, IncomingTopUp.PickTank(new[] { Tank(0, 100_000, 200_000), Tank(1, 100_000, 200_000) }));
    }

    [Fact]
    public void Heals_a_fifth_of_maximum_health_but_never_past_full() {
      Assert.Equal(40_000, IncomingTopUp.Amount(100_000, 200_000), 6);
      Assert.Equal(10_000, IncomingTopUp.Amount(190_000, 200_000), 6);
      Assert.Equal(0, IncomingTopUp.Amount(200_000, 200_000), 6);
      Assert.Equal(0, IncomingTopUp.Amount(0, 0), 6);
    }

    [Fact]
    public void Two_healers_close_the_gap_between_the_two_wing_hits() {
      // 使用者回報（2026-12-16）：ST 吃完第一下連線剩 105,680／206,195，約 2.9 秒後第二下扇形扣 111,276～125,825 當場死。
      // 兩位補師錯開半個間隔輪流，2.9 秒內至少各補一次。
      Assert.True(IncomingTopUp.Interval <= 2.9);
      var hp = 105_680.0;
      for (var healer = 0; healer < 2; healer++)
        hp += IncomingTopUp.Amount(hp, 206_195);
      Assert.True(hp > 125_825, $"兩位補師各補一次後剩 {hp}，扛不住第二下。");
    }

    [Fact]
    public void The_practising_healer_does_not_heal_for_you() {
      Assert.False(IncomingTopUp.Acts(2, practiceSlot: 2, demo: false));
      Assert.True(IncomingTopUp.Acts(2, practiceSlot: 2, demo: true));
      Assert.True(IncomingTopUp.Acts(3, practiceSlot: 2, demo: false));
      Assert.True(IncomingTopUp.Acts(2, practiceSlot: 1, demo: false));
    }
  }
}
