using System;
using System.Collections.Generic;
using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  // 受控的非坦克受擊序列。固定正常站位、初始一層、進中央塔，首領減傷僅計牽制。
  public class FruShieldFlowTests {
    private const int Mt = 0, St = 1, H2 = 3, D4 = 7;
    private readonly ShieldLedger ledger = new ShieldLedger();
    private readonly Dictionary<(ushort, uint), double> expires = new Dictionary<(ushort, uint), double>();
    private int recipient = D4;
    private double MaxHp => FruIncomingData.MaxHp[recipient];

    // 使用原計畫選擇施放者與收盾人。角色 ID 以槽位加一代替。
    private void Apply(double at, int[] map, int practice, bool demo) {
      foreach (var p in FruIncomingData.P2.Statuses.Where(x => x.At == at)) {
        if (!FruIncomingData.ShieldSize.TryGetValue(p.Status, out var fallback)) continue;
        var item = new PlanItem(p.At, p.Source, p.Target, p.Status, p.Buster);
        if (!IncomingPlan.Regular(new[] { item }, practice, demo, true).Any()) continue;
        if (FruIncomingData.P2.StatusTarget(p, map) != recipient) continue;
        uint source = (uint)(p.Source + 1);
        expires[(p.Status, source)] = at + p.Seconds;
        var size = p.Shield > 0 ? p.Shield : fallback;
        ledger.Add((uint)(recipient + 1), p.Status, source, size * MaxHp / FruIncomingData.MaxHp[IncomingTargetSwap.SupportScaleSlot(p.Target, recipient)]);
      }
    }

    private double Remaining(double at)
      => ledger.Remaining((uint)(recipient + 1), (status, source) => expires[(status, source)] > at);

    private double Hit(double at, uint action) {
      var ability = FruIncomingData.Abilities[action];
      var feint = FruIncomingData.P2.Statuses.Single(p => p.Status == 1195 && p.Anchor.Hit == 15);
      var start = 132.791 + feint.Anchor.Offset;
      var boss = at >= start && at < start + feint.Seconds ? new[] { feint.Status } : null;
      var mitigation = IncomingMath.Mitigate(ability.Kind, null, boss, FruIncomingData.Mitigations);
      return ledger.Absorb((uint)(recipient + 1), ability.NonTank * MaxHp * mitigation.Multiplier,
        (status, source) => expires[(status, source)] > at, null);
    }

    [Theory]
    [InlineData(Mt, St, true)]
    [InlineData(St, St, true)]
    [InlineData(Mt, H2, true)]
    [InlineData(St, H2, true)]
    [InlineData(Mt, D4, true)]
    [InlineData(St, D4, true)]
    [InlineData(Mt, St, false)]
    [InlineData(St, St, false)]
    [InlineData(Mt, H2, false)]
    [InlineData(St, H2, false)]
    [InlineData(Mt, D4, false)]
    [InlineData(St, D4, false)]
    public void HammerTargetSpendsEachShieldBeforeTheCentralTower(int partner, int practice, bool demo) {
      bool veil = demo || practice != St;
      bool prognosis = demo || practice != H2;
      Apply(126.68, null, practice, demo);
      Apply(127.75, null, practice, demo);
      double prior = 26977d + (prognosis ? 22834d : 0d);
      Assert.Equal(prior, Remaining(132.791), 6);
      Assert.Equal(1.2342 * MaxHp - prior, Hit(132.791, 40212), 6);
      Assert.Equal(0d, Remaining(132.791));

      var map = IncomingTargetSwap.Pair(new[] { Mt, H2 }, new[] { D4, partner });
      double scale = MaxHp / FruIncomingData.MaxHp[H2];
      Apply(137.66, map, practice, demo);
      double expected = veil ? 23315d * scale : 0d;
      Assert.Equal(expected, Remaining(137.66), 6);
      Apply(139.26, map, practice, demo);
      if (prognosis) expected += 33022d * scale;
      Assert.Equal(expected, Remaining(139.26), 6);

      // 第三錘與外塔同一出招組，放圈者正常不踩外塔。五錘都在牽制內。
      double hammer = 0.142 * MaxHp * 0.95;
      foreach (double at in new[] { 140.693, 142.246, 143.799, 145.352, 146.905 }) {
        Assert.Equal(Math.Max(0, hammer - expected), Hit(at, 40218), 6);
        expected = Math.Max(0, expected - hammer);
        Assert.Equal(expected, Remaining(at), 6);
      }
      Assert.Equal(0d, Remaining(146.905));

      Apply(148.76, map, practice, demo);
      double fresh = prognosis ? 21114d * scale : 0d;
      Assert.Equal(fresh, Remaining(148.76), 6);
      // 光爆已是每人傷害。中央塔之後才有下一批盾。
      Assert.Equal(0.7716 * MaxHp - fresh, Hit(149.703, 40217), 6);
      Assert.Equal(0d, Remaining(149.703));
      Assert.Equal(0.288 * MaxHp, Hit(158.726, 40213), 6);
    }

    // 全程 MT 練習。按實際點名順序對照，驗證接手紀錄中 MT 的非坦克。
    // 固定第一錘前滿血，按正常分攤並進中央塔的受擊量驗算，不推論實際站位。
    public static IEnumerable<object[]> NonTankPairs() {
      for (int first = 2; first < 8; ++first)
        for (int second = 2; second < 8; ++second) {
          if (first == second) continue;
          int slot = first == H2 ? second : first;
          yield return new object[] { first, second, slot };
        }
    }

    [Theory]
    [MemberData(nameof(NonTankPairs))]
    public void MtSubstituteSurvivesFiveHammersStackAndCenterTower(int first, int second, int slot) {
      var map = IncomingTargetSwap.Pair(new[] { Mt, H2 }, new[] { first, second });
      Assert.Equal(slot, map[Mt]);
      Assert.Equal(first == slot ? second : first, map[H2]);
      recipient = slot;
      Apply(137.66, map, Mt, false);
      Apply(139.26, map, Mt, false);
      Assert.Equal(44292d, Remaining(140.693), 6);
      double hp = MaxHp;
      double last = 140.693;
      void Resolve(double at, uint action) {
        foreach (var heal in FruIncomingData.P2.Heals.Where(h => h.At > last && h.At < at).OrderBy(h => h.At)) {
          if (IncomingTargetSwap.MapItem(map, heal.Source, heal.Target) != slot) continue;
          double factor = IncomingPlan.HealFactor(heal.Source, Mt, false);
          int basis = IncomingTargetSwap.SupportScaleSlot(heal.Target, slot);
          hp = Math.Min(MaxHp, hp + Math.Round(heal.Amount * factor * MaxHp / FruIncomingData.MaxHp[basis]));
        }
        hp -= Math.Round(Hit(at, action));
        Assert.InRange(hp, 1d, MaxHp);
        last = at;
      }
      foreach (double at in new[] { 140.693, 142.246, 143.799, 145.352, 146.905 })
        Resolve(at, 40218);
      Apply(148.76, map, Mt, false);
      Assert.Equal(0d, Remaining(149.703));
      Resolve(149.703, 40217);
      // 以原始事件排程在受控環境中的核對值為準，H2 在兩組都被點時保留自己。
      var afterBurst = new[] { 0, 0, 33154, 0, 16716, 18824, 16787, 17410 };
      var afterTower = new[] { 0, 0, 103352, 0, 17786, 27141, 18294, 22798 };
      Assert.Equal((double)afterBurst[slot], hp);
      Resolve(158.726, 40213);
      Assert.Equal((double)afterTower[slot], hp);
    }

    [Fact]
    public void WithoutSwapD4HasNoFreshShieldForTheStack() {
      Apply(137.66, null, D4, true);
      Apply(139.26, null, D4, true);
      Assert.Equal(23315d + 22500d, Remaining(139.26), 6);
      foreach (double at in new[] { 140.693, 142.246, 143.799, 145.352, 146.905 })
        Hit(at, 40218);
      Apply(148.76, null, D4, true);
      Assert.Equal(0d, Remaining(148.76));
      Assert.Equal(0.7716 * MaxHp, Hit(149.703, 40217), 6);
    }
  }
}
