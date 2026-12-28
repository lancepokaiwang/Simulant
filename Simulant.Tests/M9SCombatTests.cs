using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class M9SCombatTests
    {
        private sealed class Fight
        {
            internal readonly DamagePool Pool = new DamagePool();
            internal readonly Dictionary<string, DamagePool.Target> Targets = new Dictionary<string, DamagePool.Target>();
            internal readonly Dictionary<string, double> Down = new Dictionary<string, double>();

            private void Add(string name, DamageCurve curve, bool main, double floor = 0)
                => Pool.Add(Targets[name] = new DamagePool.Target(curve, curve.MaxHp, main) { Active = true, FloorUntil = floor });

            // 和預設相同的出現時間，每 0.25 秒推進一次。
            internal Fight(int practice, Func<int, double> factor, double practiceShare = 0, bool skipNorth = false)
            {
                Add("boss", M9SCombatData.Boss, true);
                var last = 0.0;
                for (var time = 0.25; time <= M9SSchedule.EnrageHit; time += 0.25)
                {
                    if (last < M9SSchedule.CoffinTargetable && time >= M9SSchedule.CoffinTargetable)
                        Add("coffin", M9SCombatData.Coffinmaker, false, M9SCombat.CoffinFloor);
                    for (var wave = 0; wave < FlailData.Waves; wave++)
                    {
                        var flail = M9SSchedule.TowerHit[wave] + FlailData.FlailTargetable + 0.5;
                        if (last < flail && time >= flail)
                            for (var side = 0; side < 2; side++)
                            {
                                Add($"flail{wave}{side}", M9SCombat.Flail(wave, side), false);
                                if (skipNorth && side == 0)
                                    Targets[$"flail{wave}{side}"].Hp = 0;
                            }
                        var nail = M9SSchedule.TowerHit[wave] + FlailData.DoornailTargetable;
                        if (last < nail && time >= nail)
                            Add($"nail{wave}", M9SCombatData.Doornails[wave], false);
                    }
                    Pool.Advance(last, time, practice, factor);
                    if (practice >= 0)
                        foreach (var target in Pool.Targets)
                            target.Hit(practiceShare * (target.Curve.Direct(practice, time) - target.Curve.Direct(practice, last)), time);
                    foreach (var target in Targets.Where(target => target.Value.Down && !Down.ContainsKey(target.Key)))
                        Down[target.Key] = time;
                    last = time;
                }
            }
        }

        [Fact]
        public void Demo_party_kills_everything_at_the_logged_times()
        {
            var fight = new Fight(-1, _ => 1);
            Assert.InRange(fight.Down["boss"], 595, 605.5);
            Assert.InRange(fight.Down["coffin"], M9SCombat.CoffinFloor, 119);
            for (var wave = 0; wave < FlailData.Waves; wave++)
            {
                for (var side = 0; side < 2; side++)
                    Assert.True(fight.Down[$"flail{wave}{side}"] < M9SSchedule.TowerHit[wave] + FlailData.FlailTargetable + 0.5 + M9SCombat.FlailCast);
                Assert.True(fight.Down[$"nail{wave}"] < (wave + 1 < FlailData.Waves ? M9SSchedule.TowerHit[wave + 1] : M9SSchedule.Screech4Hit));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(6)]
        public void Practice_slot_that_matches_the_log_still_kills_the_boss(int slot)
            => Assert.True(new Fight(slot, _ => 1, 1.0).Down.ContainsKey("boss"));

        [Theory]
        [InlineData(4)]
        [InlineData(7)]
        public void Idle_damage_dealer_fails_the_enrage(int slot)
            => Assert.False(new Fight(slot, _ => 1).Down.ContainsKey("boss"));

        [Fact]
        public void Two_dead_party_members_fail_the_enrage()
            => Assert.False(new Fight(-1, slot => slot > 5 ? 0 : 1).Down.ContainsKey("boss"));

        [Fact]
        public void Damage_for_a_missing_flail_goes_to_other_targets()
        {
            var fight = new Fight(-1, _ => 1, skipNorth: true);
            Assert.True(fight.Down["boss"] < new Fight(-1, _ => 1).Down["boss"]);
        }

        [Fact]
        public void Private_targets_are_only_hit_by_the_practice_slot()
        {
            var pool = new DamagePool();
            var cell = new DamagePool.Target(null, 1000, false) { Active = true, Private = true };
            pool.Add(new DamagePool.Target(M9SCombatData.Boss, M9SCombatData.Boss.MaxHp, true) { Active = true });
            pool.Add(cell);
            pool.Advance(0, 100, -1, _ => 1);
            Assert.Equal(1000, cell.Hp);
            cell.Hit(1000, 100);
            Assert.True(cell.Down);
        }

        [Fact]
        public void Combat_data_covers_every_job_status_and_dot()
        {
            var data = M9SCombat.Data;
            Assert.Equal(8, data.Jobs.Length);
            Assert.Equal(8, data.MaxHp.Length);
            Assert.All(data.Jobs, job => Assert.True(data.JobAverage[job] > 0));
            Assert.All(data.Jobs, job => Assert.True(data.ActionDamage.ContainsKey(job)));
            Assert.All(M9SCombat.DamageOverTime.Values, key => Assert.True(data.Hits.ContainsKey(key)));
            Assert.All(data.Statuses, buff => Assert.True(buff.Source >= 0 && buff.Source < 8 && buff.Target >= -1 && buff.Target < 8 && buff.Seconds > 0));
            Assert.All(data.Heals, heal => Assert.True(heal.Source >= 0 && heal.Source < 8 && heal.Target >= 0 && heal.Target < 8 && heal.Amount > 0));
        }

        [Fact]
        public void Shared_damage_grows_when_fewer_people_stack()
        {
            var full = M9SCombat.Data.Fraction(45983, 4, 4, out _, out var estimated);
            Assert.False(estimated);
            Assert.Equal(full * 4 / 3, M9SCombat.Data.Fraction(45983, 4, 3, out _, out _), 6);
            M9SCombat.Data.Fraction(1, 4, 1, out _, out estimated);
            Assert.True(estimated);
        }

        [Fact]
        public void Each_bat_takes_the_four_nearest_people()
        {
            var bats = new[] { new Vector2(100, 91), new Vector2(100, 109) };
            var party = Enumerable.Range(0, 8).Select(slot => (Vector2?)(bats[slot % 2] + new Vector2(slot * 0.1f, 0))).ToArray();
            Assert.Equal(new[] { 0, 1, 0, 1, 0, 1, 0, 1 }, DeathmatchData.AssignBats(party, bats));

            // 7 號跑到 MT 組的塔：五個人裡最遠的 7 號連到對面。
            party[7] = bats[0] + new Vector2(3, 0);
            Assert.Equal(1, DeathmatchData.AssignBats(party, bats)[7]);
            // 7 號站得比較近：換成別人被擠到對面。
            party[7] = bats[0];
            var assigned = DeathmatchData.AssignBats(party, bats);
            Assert.Equal(0, assigned[7]);
            Assert.Equal(1, assigned[6]);
            // 陣亡的人不連線，剩下的人照樣每隻最多四個。
            party[0] = null;
            Assert.Equal(-1, DeathmatchData.AssignBats(party, bats)[0]);
        }
    }
}
