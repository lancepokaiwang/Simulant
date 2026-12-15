// 繁中服分支新增（2026-12-15）：首領傷害的減傷計算測試。
using System.Collections.Generic;
using System.Linq;
using Simulant.Simulation.Incoming;
using Xunit;

namespace Simulant.Tests {
  public class IncomingMathTests {
    private const double Eps = 1e-9;

    private static Dictionary<ushort, MitigationEntry> Table() {
      return new Dictionary<ushort, MitigationEntry> {
        [1951] = new MitigationEntry(0.15, 0.15),
        [1195] = new MitigationEntry(0.10, 0.05, onSource: true),
        [1193] = new MitigationEntry(0.10, 0.10, onSource: true),
        [1203] = new MitigationEntry(0.05, 0.10, onSource: true),
        [2618] = new MitigationEntry(0.10, 0.10),
        [1191] = new MitigationEntry(0.20, 0.20),
        [82] = new MitigationEntry(0, 0, special: MitigationSpecial.Invulnerable),
        [810] = new MitigationEntry(0, 0, special: MitigationSpecial.HpFloor),
      };
    }

    [Fact]
    public void PhysicalProductMatchesLog() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1951, 2618 }, new ushort[] { 1195, 1193 }, Table());
      Assert.Equal(0.85 * 0.9 * 0.9 * 0.9, r.Multiplier, 9);
      Assert.Equal(0.61965, r.Multiplier, 9);
    }

    [Fact]
    public void MagicalUsesMagicalColumn() {
      var t = Table();
      Assert.Equal(0.9, IncomingMath.Mitigate(DamageKind.Magical, new ushort[0], new ushort[] { 1203 }, t).Multiplier, 9);
      Assert.Equal(0.95, IncomingMath.Mitigate(DamageKind.Physical, new ushort[0], new ushort[] { 1203 }, t).Multiplier, 9);
    }

    [Fact]
    public void OnSourceIgnoredOnTarget() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1193 }, new ushort[0], Table());
      Assert.Equal(1.0, r.Multiplier, 9);
    }

    [Fact]
    public void DuplicateStatusCountedOnce() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1191, 1191 }, new ushort[0], Table());
      Assert.Equal(0.8, r.Multiplier, 9);
    }

    [Fact]
    public void InvulnerableZeroes() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 82 }, new ushort[0], Table());
      Assert.True(r.Invulnerable);
      Assert.Equal(0.0, r.Multiplier);
    }

    [Fact]
    public void HpFloorFlag() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 810 }, new ushort[0], Table());
      Assert.True(r.HpFloor);
      Assert.Equal(1.0, r.Multiplier);
    }

    [Fact]
    public void AppliedListsPercents() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 1951 }, new ushort[0], Table());
      Assert.Contains(r.Applied, a => a.Status == 1951 && System.Math.Abs(a.Percent - 0.15) < Eps);
    }

    [Fact]
    public void UnknownStatusIgnored() {
      var r = IncomingMath.Mitigate(DamageKind.Physical, new ushort[] { 9999 }, new ushort[0], Table());
      Assert.Equal(1.0, r.Multiplier);
      Assert.Empty(r.Applied);
    }
  }
}
