using System.Linq;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class PaladinMitigationTests {
    [Fact]
    public void Only_unambiguous_sources_can_override_the_table() {
      var pairs = new (ushort, uint)[] { (2675, 4), (1174, 8), (1174, 9), (10, 0), (20, 0xE0000000) };
      Assert.Equal((uint?)4, IncomingMath.UniqueSource(pairs, 2675));
      foreach (ushort id in new ushort[] { 1174, 10, 20, 70 })
        Assert.Null(IncomingMath.UniqueSource(pairs, id));
    }

    [Fact]
    public void Only_captured_intervention_values_override_the_table() {
      Assert.True(IncomingMath.EnhancedIntervention(20));
      Assert.False(IncomingMath.EnhancedIntervention(10));
      Assert.Null(IncomingMath.EnhancedIntervention(null));
      Assert.Null(IncomingMath.EnhancedIntervention(0));
    }

    [Theory]
    [InlineData(false, false, 0.81)]
    [InlineData(false, true, 0.72)]
    [InlineData(true, false, 0.81)]
    [InlineData(true, true, 0.72)]
    public void Intervention_with_external_resolve(bool magic, bool enhanced, double expected) {
      var result = IncomingMath.Mitigate(magic ? DamageKind.Magical : DamageKind.Physical,
        new ushort[] { 1174, 2675, 1174, 2675 }, null, FruIncomingData.Mitigations, false, enhanced);
      Assert.Equal(expected, result.Multiplier, 9);
      Assert.Equal(2, result.Applied.Count);
      Assert.Equal(0.10, result.Applied.Single(x => x.Status == 2675).Percent, 9);
      Assert.Equal(enhanced ? 0.20 : 0.10, result.Applied.Single(x => x.Status == 1174).Percent, 9);
    }

    [Fact]
    public void Holy_sheltron_with_self_resolve() {
      var result = IncomingMath.Mitigate(DamageKind.Magical, new ushort[] { 2674, 2675 },
        null, FruIncomingData.Mitigations, knightResolveFromSelf: true);
      Assert.Equal(0.7225, result.Multiplier, 9);
    }

    [Fact]
    public void Recipient_rampart_does_not_enhance_intervention_after_resolve_expires() {
      var result = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1191, 1174 },
        null, FruIncomingData.Mitigations, interventionEnhancedAtCast: false);
      Assert.Equal(0.72, result.Multiplier, 9);
    }

    [Fact]
    public void Enhanced_intervention_outlasts_resolve() {
      var result = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1174 },
        null, FruIncomingData.Mitigations, interventionEnhancedAtCast: true);
      Assert.Equal(0.80, result.Multiplier, 9);
    }

    [Fact]
    public void Missing_context_preserves_existing_table() {
      var result = IncomingMath.Mitigate(DamageKind.Magical, new ushort[] { 1174, 2675 },
        null, FruIncomingData.Mitigations);
      Assert.Equal(0.765, result.Multiplier, 9);
    }
  }
}
