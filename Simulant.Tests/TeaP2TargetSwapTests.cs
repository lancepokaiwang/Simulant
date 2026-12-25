using Simulant.Content.U5a.Data;
using System;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Simulant.Tests
{
    /// <summary>P2 假隊友轉火（2026-12-25）。模擬的扣血規則同 TeaBossHealth.Update。</summary>
    public class TeaP2TargetSwapTests
    {
        private readonly ITestOutputHelper _output;
        public TeaP2TargetSwapTests(ITestOutputHelper output) => _output = output;

        private static readonly TeaDamageTarget[] Boss = { TeaDamageData.BruteJustice, TeaDamageData.CruiseChaser };
        private static bool All(int slot) => true;

        [Fact]
        public void Thresholds_start_add_melee_and_stop()
        {
            var swap = new TeaP2TargetSwap();
            swap.Update(3, All);
            Assert.Equal(0, swap.Direction);
            swap.Update(3.1, All);
            Assert.Equal(new[] { 6, 7 }, Enumerable.Range(0, 8).Where(swap.Switched));
            Assert.Equal(new[] { 7 }, Enumerable.Range(0, 8).Where(swap.ChangesBoss));
            swap.Update(6.1, All);
            Assert.Equal(new[] { 4, 5, 6, 7 }, Enumerable.Range(0, 8).Where(swap.Switched));
            Assert.Equal(new[] { 4, 7 }, Enumerable.Range(0, 8).Where(swap.ChangesBoss));
            swap.Update(1.1, All);
            Assert.Equal(1, swap.Direction);
            swap.Update(0.9, All);
            Assert.Equal(0, swap.Direction);
            Assert.DoesNotContain(Enumerable.Range(0, 8), swap.Switched);
            swap.Update(-7, All);
            Assert.Equal(new[] { 5, 6 }, Enumerable.Range(0, 8).Where(swap.ChangesBoss));
        }

        [Theory]
        [InlineData(4, 7)]
        [InlineData(-4, 6)]
        public void Melee_covers_when_the_ranged_is_the_player_or_dead(double excess, int missing)
        {
            var swap = new TeaP2TargetSwap();
            swap.Update(excess, slot => slot != missing);
            Assert.True(swap.MeleeToo);
        }

        [Fact]
        public void Inherited_damage_does_not_count_the_log_switch_twice()
        {
            var brute = Boss[0];
            var cruise = Boss[1];
            double Got(double from, double to) => Enumerable.Range(0, 8).Sum(slot => TeaDamageShare.InheritedDirect(cruise, brute, slot, -1, from, to, 1));
            // 記錄檔裡巡航驅逐者倒下之後，隊員改打殘暴正義號的份已經在殘暴正義號的紀錄裡。
            Assert.Equal(0, Got(173, brute.RecordedThrough), 6);
            Assert.True(Got(brute.RecordedThrough, brute.RecordedThrough + 1) > 0);
            Assert.Equal(Got(100, 180), Got(100, 150) + Got(150, 180), 3);
            Assert.Equal(0, TeaDamageShare.InheritedDirect(cruise, brute, 4, 4, 100, 180, 1));
            Assert.Equal(0, TeaDamageShare.InheritedDirect(cruise, brute, 4, -1, 100, 180, 0));
        }

        /// <summary>回傳兩隻的倒下時間與轉火的總次數。練習者的總輸出和紀錄相同，但全部打在 focus 那一隻（−1：照紀錄；−2：不打）。</summary>
        private static (double Brute, double Cruise, int Swaps) Run(int self, int focus, bool enabled)
        {
            const double step = 0.5;
            var hp = Boss.Select(boss => (double)boss.MaxHp).ToArray();
            var zero = Boss.Select(boss => boss.MaxHp - (double)boss.Total.Last() + 1).ToArray();
            var down = new[] { double.PositiveInfinity, double.PositiveInfinity };
            var swap = new TeaP2TargetSwap();
            var swaps = 0;
            for (var t = 0.0; t < 230; t += step)
            {
                var now = t + step;
                var dealt = new double[2];
                for (var b = 0; b < 2; b++)
                {
                    var other = 1 - b;
                    var alive = double.IsInfinity(down[b]);
                    if (!alive && !enabled)
                        continue;
                    if (alive)
                        dealt[b] += TeaDamageShare.Total(Boss[b], now) - TeaDamageShare.Total(Boss[b], t);
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var direct = TeaDamageShare.Direct(Boss[b], slot, now) - TeaDamageShare.Direct(Boss[b], slot, t);
                        if (slot == self)
                        {
                            if (alive)
                                dealt[b] -= direct;
                            var hit = focus == -2 ? -1 : focus == -1 ? b : focus;
                            // 練習者看得到首領倒下，會改打另一隻。
                            if (hit >= 0)
                                dealt[double.IsInfinity(down[hit]) ? hit : 1 - hit] += direct;
                            continue;
                        }
                        if (!alive)
                        {
                            dealt[other] += TeaDamageShare.InheritedDirect(Boss[b], Boss[other], slot, self, t, now, 1);
                            continue;
                        }
                        var extra = TeaDamageShare.ContinuedDirect(Boss[b], slot, self, t, now, 1);
                        var away = enabled && double.IsInfinity(down[other]) && swap.Switched(slot) && swap.Direction == (b == 0 ? -1 : 1);
                        dealt[away ? other : b] += extra;
                        if (away)
                        {
                            dealt[b] -= direct;
                            dealt[other] += direct;
                        }
                    }
                }
                for (var b = 0; b < 2; b++)
                {
                    hp[b] = Math.Max(0, hp[b] - Math.Max(0, dealt[b]));
                    if (double.IsInfinity(down[b]) && TeaDamageShare.Depleted(hp[b], zero[b]))
                        down[b] = now;
                }
                if (!double.IsInfinity(down[0]) && !double.IsInfinity(down[1]))
                    break;
                if (!enabled || !double.IsInfinity(down[0]) || !double.IsInfinity(down[1]))
                    continue;
                double Ahead(int b) => 100 * (hp[b] - Math.Max(0, Boss[b].MaxHp - TeaDamageShare.Total(Boss[b], now))) / Boss[b].MaxHp;
                var before = swap.Direction;
                swap.Update(Ahead(0) - Ahead(1), slot => slot != self);
                if (before == 0 && swap.Direction != 0)
                    swaps++;
            }
            return (down[0], down[1], swaps);
        }

        [Fact]
        public void The_logged_fight_never_swaps_and_is_unchanged()
        {
            var with = Run(-1, -1, true);
            var without = Run(-1, -1, false);
            Assert.Equal(0, with.Swaps);
            Assert.Equal(without.Brute, with.Brute);
            Assert.Equal(without.Cruise, with.Cruise);
        }

        [Fact]
        public void Swapping_brings_the_two_kills_closer_when_the_player_hits_only_one_boss()
        {
            for (var self = 0; self < 8; self++)
                for (var focus = -2; focus < 2; focus++)
                {
                    if (focus == -1)
                        continue;
                    var with = Run(self, focus, true);
                    var without = Run(self, focus, false);
                    var gap = Math.Abs(with.Brute - with.Cruise);
                    var before = Math.Abs(without.Brute - without.Cruise);
                    _output.WriteLine(FormattableString.Invariant(
                        $"slot {self} focus {focus}: with {with.Brute:0.0}/{with.Cruise:0.0} ({with.Swaps}) without {without.Brute:0.0}/{without.Cruise:0.0}"));
                    // 一隻倒下後 1.25 秒開始讀 7.7 秒的團滅技。
                    // DPS 整場只打一隻時偏得太多，轉火不保證救得回來（練習者的失誤要有後果），只要求差距大幅縮小。
                    if (self < 4)
                        Assert.True(gap < 8.95, $"slot {self} focus {focus}: gap {gap}");
                    Assert.True(gap <= Math.Max(self < 4 ? before : before / 3, 3), $"slot {self} focus {focus}: {before} → {gap}");
                    Assert.InRange(with.Swaps, 0, 12);
                }
        }
    }
}
