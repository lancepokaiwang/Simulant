// 繁中服分支新增（2026-12-20）。〔FF Logs〕以 P2 原始護盾計畫檢查光錘換位，不補造未記錄的隊員。
using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class FruIncomingShieldTests {
    private static readonly int[] Reference = { 0, 3 };
    private static readonly int[] MtD4 = IncomingTargetSwap.Pair(Reference, new[] { 7, 0 });

    [Fact]
    public void EukrasianPrognosisDoesNotDoubleShieldTheCaster() {
      var phase = FruIncomingData.P2;
      var cast = phase.Statuses.Where(x => x.At == 139.26 && x.Source == 3 && x.Status == 2609).ToArray();
      Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 7 }, cast.Select(x => x.Target));
      Assert.Equal(new[] { 0, 1, 2, 7, 4, 5, 3 }, cast.Select(x => phase.StatusTarget(x, MtD4)));
      // 原本給 H2 的 33,022 交給 D4。縮放仍由寫入帳本處處理。
      var moved = Assert.Single(cast, x => phase.StatusTarget(x, MtD4) == 7);
      Assert.Equal(33022d, moved.Shield);
      Assert.Equal(3, moved.Target);
    }

    [Theory]
    [InlineData(137.66, 1362, 8)]
    [InlineData(139.26, 2609, 7)]
    [InlineData(148.76, 2609, 4)]
    [InlineData(159.38, 2609, 8)]
    [InlineData(162.72, 2609, 8)]
    public void APartyShieldFollowsTheSamePermutationForEveryOrderedPair(double at, int status, int count) {
      var phase = FruIncomingData.P2;
      var cast = phase.Statuses.Where(p => p.At == at && p.Status == status).ToArray();
      Assert.Equal(count, cast.Length);
      for (int a = 0; a < 8; a++) {
        for (int b = 0; b < 8; b++) {
          if (a == b) continue;
          var map = IncomingTargetSwap.Pair(Reference, new[] { a, b });
          var recipients = cast.Select(p => phase.StatusTarget(p, map)).ToArray();
          Assert.Equal(cast.Select(p => map[p.Target]), recipients);
          Assert.Equal(count, recipients.Distinct().Count());
        }
      }
      Assert.Equal(cast.Select(p => p.Target), cast.Select(p => phase.StatusTarget(p, null)));
    }

    private static PlannedStatus Item(int target, int source = 3, ushort status = 2609, double at = 139.26,
                                      int buster = 0, int hit = 16, double offset = -1.34)
      => new PlannedStatus(at, source, target, status, 30, buster, 0, hit, offset);

    private static IncomingPhase Phase(int number, params PlannedStatus[] statuses)
      => new IncomingPhase(number, 1, new uint[0], new double[0], statuses, new PlannedCast[0], new PlannedHeal[0]);

    [Fact]
    public void ASeparateOrInvalidRecordDoesNotTurnASelfShieldIntoAPartyShield() {
      var self = Item(3);
      Assert.Equal(3, Phase(2, self).StatusTarget(self, MtD4));
      foreach (var other in new[] {
          Item(7, source: 2), Item(7, status: 1362), Item(7, at: 139.27), Item(7, hit: 17),
          Item(7, offset: -1.33), Item(7, buster: 1), Item(3), Item(-1), Item(8) }) {
        Assert.Equal(3, Phase(2, self, other).StatusTarget(self, MtD4));
      }
      var group = Phase(2, self, Item(7));
      Assert.Equal(7, group.StatusTarget(self, MtD4));
      Assert.Equal(3, group.StatusTarget(Item(3, buster: 1), MtD4));
      Assert.Equal(3, Phase(1, self, Item(7)).StatusTarget(self, MtD4));
    }

    [Fact]
    public void PersonalMitigationHealsAndBossesKeepTheirExistingRules() {
      foreach (ushort status in new ushort[] { 1191, 2597 }) {
        var self = Item(3, status: status);
        var phase = Phase(2, self, Item(7, status: status));
        Assert.Equal(3, phase.StatusTarget(self, MtD4));
        Assert.Equal(7, phase.StatusTarget(Item(3, source: 2, status: status), MtD4));
        Assert.Equal(-1, phase.StatusTarget(Item(-1, status: status), MtD4));
      }
      Assert.Equal(3, IncomingTargetSwap.MapItem(MtD4, 3, 3));
      Assert.Equal(7, IncomingTargetSwap.MapItem(MtD4, 2, 3));
    }
  }
}
