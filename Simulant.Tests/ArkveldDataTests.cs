using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Content.ArkveldEx.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>極 護鎖刃龍狩獵戰的純計算：窮舉每一種隨機結果，八個人都有安全的位置，而且走得到。</summary>
    public class ArkveldDataTests
    {
        private static readonly bool[] Both = { true, false };
        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();

        /// <summary>照路線走，每一次判定時都不能在範圍裡。</summary>
        private static void AssertSafe(string label, Vector2 from, Step[] route, IEnumerable<Strike> strikes, float margin = 0.5f, float speed = RoutePlanner.Speed)
        {
            Assert.True(route != null, label + "：找不到路線");
            foreach (var strike in strikes)
            {
                foreach (var pace in new[] { RoutePlanner.Speed, RoutePlanner.FastSpeed })
                foreach (var lag in new[] { 0, 0.4, 0.8 })
                {
                    var spot = RoutePlanner.PositionAt(from, route, strike.At - lag, pace);
                    Assert.True(ArkveldArena.Contains(spot, 1), $"{label}：{strike.At:0.00} 秒在場外 {spot}");
                    Assert.False(strike.Hits(spot, lag > 0 ? 0 : margin), $"{label}：{strike.At:0.00} 秒（提前 {lag}）被{strike.Name}打到，站在 {spot}");
                }
            }
            for (var i = 0; i < route.Length; i++)
            {
                Assert.True(ArkveldArena.Contains(route[i].Spot, 1), $"{label}：第 {i} 步的目的地在場外 {route[i].Spot}");
                var before = i == 0 ? from : route[i - 1].Spot;
                var seconds = route[i].Arrive - route[i].Leave;
                var distance = Vector2.Distance(before, route[i].Spot);
                Assert.True(distance <= seconds * speed + 0.3f, $"{label}：第 {i} 步 {seconds:0.00} 秒走不完 {distance:0.0} 公尺（{before} → {route[i].Spot}）");
                if (i > 0)
                    Assert.True(route[i].Leave >= route[i - 1].Arrive - 0.01, $"{label}：第 {i} 步還沒到就出發");
            }
        }

        private static void AssertApart(string label, IEnumerable<Vector2> spots, float distance)
        {
            var all = spots.ToArray();
            for (var i = 0; i < all.Length; i++)
                for (var j = i + 1; j < all.Length; j++)
                    Assert.True(Vector2.Distance(all[i], all[j]) > distance, $"{label}：第 {i} 與第 {j} 個人只差 {Vector2.Distance(all[i], all[j]):0.0} 公尺（{all[i]}、{all[j]}）");
        }

        [Fact]
        public void BlowsLeaveTheOtherSideFree()
        {
            foreach (var late in Both)
                foreach (var left in Both)
                    for (var facing = 0; facing < 24; facing++)
                        foreach (var distance in new[] { 0f, 6f, 10f, 13f, 20f })
                            for (var at = 0; at < 8; at++)
                            {
                                var boss = ArkveldArena.Edge(at, distance);
                                var heading = facing * Math.PI / 12;
                                // 首領面向場外時背後才有空間，實戰一定面向隊伍；這裡只要求面向場內。
                                if (distance > 0 && Math.Abs(ArkveldArena.Turn(heading, ArkveldArena.HeadingOf(boss, ArkveldArena.Center))) > (distance > 10 ? 0.35 : Math.PI / 2) + 0.01)
                                    continue;
                                var strikes = BlowData.Strikes(boss, heading, left, late);
                                foreach (var slot in Slots)
                                {
                                    var first = BlowData.Stand(boss, heading, !left, slot);
                                    var second = BlowData.Stand(boss, heading, left, slot);
                                    var label = $"雙敲 late={late} left={left} 面向 {facing} 首領 {boss} 第 {slot} 位";
                                    Assert.True(ArkveldArena.Contains(first, 1) && ArkveldArena.Contains(second, 1), $"{label} 在場外 {first} {second}");
                                    Assert.False(strikes.Take(3).Any(strike => strike.Hits(first, 0.8f)), $"{label} 第一刀 {first}");
                                    Assert.False(strikes.Skip(3).Any(strike => strike.Hits(second, 0.8f)), $"{label} 第二刀 {second}");
                                    Assert.True(strikes[2].Hits(second) && strikes[5].Hits(first), label + " 兩刀沒有各打一側");
                                    var time = BlowData.SecondHit(late) - BlowData.FirstHit(late) - 0.95;
                                    Assert.True(Vector2.Distance(first, second) <= time * 7.6f, $"{label} 換邊來不及：{Vector2.Distance(first, second):0.0}");
                                }
                            }
        }

        [Fact]
        public void SiegeRoutesAreSafeAndStacksHold()
        {
            foreach (var late in Both)
                foreach (var red in Both)
                    for (var start = 0; start < 8; start++)
                    {
                        var other = (start + 4) % 8;
                        var time = SiegeData.Of(late);
                        var strikes = SiegeData.Charge(start, red, late).Concat(SiegeData.Rattle(other, time.Rattle)).Concat(SiegeData.Charge(other, !red, late, time.Second)).ToArray();
                        var routes = Both.ToDictionary(near => near, near => SiegeData.Route(start, red, late, near));
                        foreach (var near in Both)
                            AssertSafe($"突進 late={late} red={red} start={start} near={near}", SiegeData.Stand(start, red, near, false), routes[near], strikes);
                        foreach (var judge in new[] { time.Judge, time.Second + time.Judge })
                        {
                            var spots = Both.Select(near => RoutePlanner.PositionAt(SiegeData.Stand(start, red, near, false), routes[near], judge)).ToArray();
                            Assert.True(Vector2.Distance(spots[0], spots[1]) > 2 * SiegeData.StackRadius - 0.1f, "兩組分攤疊在一起");
                            var second = judge > time.Judge;
                            foreach (var near in Both)
                                Assert.True(Vector2.Distance(spots[near == Both[0] ? 0 : 1], SiegeData.Stand(second ? other : start, second ? !red : red, near, true)) < 0.2f, "分攤時不在攻略的位置");
                        }
                        // 黃圈放在當時站的位置，爆炸時沒有人在裡面。
                        foreach (var cast in SiegeData.PuddleCasts)
                            foreach (var owner in Both)
                                foreach (var near in Both)
                                {
                                    var center = RoutePlanner.PositionAt(SiegeData.Stand(start, red, owner, false), routes[owner], time.Rattle + cast);
                                    var spot = RoutePlanner.PositionAt(SiegeData.Stand(start, red, near, false), routes[near], time.Rattle + cast + SiegeData.PuddleSeconds);
                                    Assert.True(Vector2.Distance(center, spot) > SiegeData.PuddleRadius + 0.4f, $"late={late} red={red} start={start} 黃圈炸到 {near}：{Vector2.Distance(center, spot):0.0}");
                                }
                    }
        }

        [Fact]
        public void RushRoutesAreSafe()
        {
            for (var start = 0; start < 8; start++)
                for (var pattern = 0; pattern < RushData.Patterns; pattern++)
                {
                    var from = ArkveldArena.Center;
                    AssertSafe($"三連突進 start={start} pattern={pattern}", from, RushData.Route(0.5, start, pattern), RushData.Strikes(start, pattern));
                }
        }

        [Fact]
        public void SpinSpreadsAreSafeAndApart()
        {
            foreach (var late in Both)
                foreach (var left in Both)
                    for (var facing = 0; facing < 24; facing++)
                    {
                        var heading = facing * Math.PI / 12;
                        var half = SpinData.HalfStrike(ArkveldArena.Center, heading, left, late);
                        var spots = Slots.Select(slot => SpinData.Spread(heading, left, slot)).ToArray();
                        foreach (var spot in spots)
                            Assert.True(ArkveldArena.Contains(spot, 1) && !half.Hits(spot, 0.8f), $"迴旋八散 {spot}");
                        AssertApart($"迴旋八散 left={left}", spots, SpinData.SpreadRadius + 1);
                    }
        }

        [Fact]
        public void TailAndChargeSpotsAreSafe()
        {
            for (var facing = 0; facing < 24; facing++)
                for (var at = 0; at < 8; at++)
                    foreach (var distance in new[] { 0f, 5f, 9f })
                    {
                        var boss = ArkveldArena.Edge(at, distance);
                        var heading = facing * Math.PI / 12;
                        foreach (var slot in Slots)
                        {
                            var spot = SpinData.AwayFromTail(boss, heading, slot);
                            Assert.True(ArkveldArena.Contains(spot, 1), $"甩尾在場外 {spot}");
                            Assert.False(SpinData.TailStrike(boss, heading, false).Hits(spot, 0.8f), $"甩尾 首領 {boss} 面向 {facing} 第 {slot} 位 {spot}");
                            var leave = SpinData.LeaveCircle(boss, slot);
                            Assert.True(Vector2.Distance(leave, boss) > SpinData.AfterRadius + 0.8f && ArkveldArena.Contains(leave, 1), $"離開追加圓 {boss} → {leave}");
                        }
                    }
        }

        [Fact]
        public void TowerRoutesFillEveryTowerAndLeavePuddles()
        {
            for (var pattern = 0; pattern < 2; pattern++)
            {
                var towers = TowerData.Towers(pattern);
                Assert.Equal(6, towers.Select(tower => tower.Slot).Distinct().Count());
                Assert.True(towers.Where(tower => tower.Big).All(tower => tower.Slot < 2), "大塔要由坦克踩");
                var origins = Slots.Select(slot => ArkveldArena.Center + new Vector2(slot - 3.5f, 3)).ToArray();
                var routes = Slots.Select(slot => TowerData.Route(pattern, slot)).ToArray();
                var puddles = (from round in Enumerable.Range(0, 3)
                               from slot in Slots
                               let cast = TowerData.PuddleCasts[round]
                               select Strike.Circle("黃圈", 43923, cast, cast + TowerData.PuddleSeconds, RoutePlanner.PositionAt(origins[slot], routes[slot], cast), TowerData.PuddleRadius)).ToArray();
                foreach (var slot in Slots)
                    AssertSafe($"塔 {pattern} 第 {slot} 位", origins[slot], routes[slot], puddles, 0.4f, slot == 2 || slot == 3 ? RoutePlanner.FastSpeed : RoutePlanner.Speed);
                foreach (var slot in Slots)
                {
                    var at = RoutePlanner.PositionAt(origins[slot], routes[slot], TowerData.Judge);
                    var inside = towers.Where(tower => Vector2.Distance(tower.Position, at) <= TowerData.Radius(tower.Big)).ToArray();
                    Assert.Equal(slot == 2 || slot == 3 ? 0 : 1, inside.Length);
                    if (inside.Length == 1)
                        Assert.Equal(slot, inside[0].Slot);
                    else
                        Assert.True(towers.All(tower => Vector2.Distance(tower.Position, at) > TowerData.Radius(tower.Big) + 0.8f), $"補師離塔太近 {at}");
                }
            }
        }

        /// <summary>補師待命的路會穿過大塔：期限要在判定前（隊員才會衝刺），晚 0.25 秒起步也要已經離開塔。</summary>
        [Fact]
        public void HealersLeaveTheBigTowersBeforeTheyResolve()
        {
            for (var pattern = 0; pattern < 2; pattern++)
                foreach (var slot in new[] { 2, 3 })
                {
                    var route = TowerData.Route(pattern, slot);
                    Assert.True(route.Last().Arrive < TowerData.Judge, "期限在判定之後，隊員不會趕路");
                    var at = RoutePlanner.PositionAt(ArkveldArena.Center, route, TowerData.Judge - 0.25, RoutePlanner.FastSpeed);
                    Assert.DoesNotContain(TowerData.Avoid(pattern, slot), tower => tower.Hits(at, 0.4f));
                }
        }

        /// <summary>
        /// 有人把黃圈放錯地方時，其他人依地上的圈改道：不被炸到、照樣踩到塔。圈壓在塔上、塔裡沒有地方可站時除外。
        /// 照預設的走法，每一步出發時依當時地上的圈重算，和 ArkveldPreset.Walk 相同。
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void MisplacedPuddlesDoNotCatchTheOthers(int pattern)
        {
            var random = new Random(20261231 + pattern);
            for (var run = 0; run < 40; run++)
            {
                var (culprit, round) = (run % 8, 1 + run / 8 % 2);
                var wrong = run < 16 ? ArkveldArena.Center : ArkveldArena.Center + ArkveldArena.Toward(random.NextDouble() * Math.PI * 2, 17 * (float)Math.Sqrt(random.NextDouble()));
                var others = Slots.Where(slot => slot != culprit).ToArray();
                var at = Slots.Select(slot => ArkveldArena.Center).ToArray();
                var puddles = Slots.Select(slot => Puddle(0, ArkveldArena.Center)).ToList();
                for (var step = 1; step < 4; step++)
                {
                    // 遠程最後一步比別人晚出發；這裡每個人走到自己的下一步為止。
                    var final = step == 3;
                    foreach (var slot in others)
                    {
                        var route = TowerData.Route(pattern, slot);
                        var start = route[step].Leave;
                        var end = final ? TowerData.Judge + 0.1 : route[step + 1].Leave;
                        var known = puddles.Where(puddle => puddle.At > start && puddle.Cast <= start).ToArray();
                        var rest = route.Skip(step).ToArray();
                        var goals = rest.Select((item, i) => new Goal(item.Arrive, i + 1 < rest.Length ? rest[i + 1].Leave : TowerData.Judge + 0.1, item.Spot)).ToList();
                        if (TowerData.Soak(pattern, slot) is Goal soak)
                            goals[goals.Count - 1] = soak;
                        var path = RoutePlanner.Clear(at[slot], start, rest, known) ? new[] { rest[0] }
                            : RoutePlanner.Detour(at[slot], start, goals, known.Concat(TowerData.Avoid(pattern, slot)), TowerData.Keep(pattern));
                        var label = $"型 {pattern} 第 {culprit} 位把第 {round + 1} 圈放在 {wrong}：第 {slot} 位第 {step} 步";
                        var mine = TowerData.Towers(pattern).Where(tower => tower.Slot == slot).ToArray();
                        foreach (var puddle in known.Where(puddle => puddle.At < end))
                        {
                            // 圈蓋住整座塔的可站範圍時躲不掉。
                            if (final && mine.Any(tower => Vector2.Distance(tower.Position, puddle.Origin) < TowerData.PuddleRadius + TowerData.Radius(tower.Big)) && puddle.At > TowerData.Judge)
                                continue;
                            Assert.False(puddle.Hits(RoutePlanner.PositionAt(at[slot], path, puddle.At)), label + $" 被 {puddle.Origin} 的圈炸到");
                        }
                        if (final)
                        {
                            var spot = RoutePlanner.PositionAt(at[slot], path, TowerData.Judge);
                            Assert.All(mine, tower => Assert.True(Vector2.Distance(tower.Position, spot) <= TowerData.Radius(tower.Big), label + $" 沒踩到塔，在 {spot}"));
                            Assert.DoesNotContain(TowerData.Avoid(pattern, slot), tower => tower.Hits(spot));
                        }
                        at[slot] = RoutePlanner.PositionAt(at[slot], path, end);
                    }
                    if (!final)
                    {
                        // 放下一圈的位置：出發前 0.08 秒，人已經停在那裡。
                        puddles.AddRange(others.Select(slot => Puddle(step, at[slot])));
                        puddles.Add(Puddle(step, step == round ? wrong : TowerData.Bait(pattern, culprit, step)));
                    }
                }
            }

            Strike Puddle(int round, Vector2 spot)
                => Strike.Circle("黃圈", 43923, TowerData.PuddleCasts[round], TowerData.PuddleCasts[round] + TowerData.PuddleSeconds, spot, TowerData.PuddleRadius);
        }

        [Fact]
        public void CenterWaveRoutesAreSafeAndSpread()
        {
            for (var pattern = 0; pattern < 2; pattern++)
                foreach (var support in Both)
                {
                    var strikes = CenterWaveData.Strikes();
                    var all = strikes.Concat(CrystalData.Explosions(pattern, strikes)).ToArray();
                    Assert.Equal(48 + 6, all.Length);
                    var routes = Slots.Select(slot => CenterWaveData.Route(pattern, slot, support)).ToArray();
                    foreach (var slot in Slots)
                        AssertSafe($"波狀 {pattern} support={support} 第 {slot} 位", TowerData.Final(pattern, slot), routes[slot], all);
                    for (var batch = 0; batch < 2; batch++)
                    {
                        var spots = Slots.Select(slot => RoutePlanner.PositionAt(TowerData.Final(pattern, slot), routes[slot], CenterWaveData.SpreadHits[batch])).ToArray();
                        foreach (var marked in Slots.Where(slot => CenterWaveData.Marked(slot, batch, support)))
                            foreach (var other in Slots.Where(slot => slot != marked))
                                Assert.True(Vector2.Distance(spots[marked], spots[other]) > CenterWaveData.Radius + 0.9f, $"波狀八散 {pattern} {support} {batch}：{marked} 打到 {other}（{spots[marked]}、{spots[other]}）");
                    }
                }
        }

        [Fact]
        public void SideWaveHas48OrdersAndEveryoneSurvives()
        {
            Assert.Equal(48, SideWaveData.Orders.Length);
            SideWaveData.Orders.AsParallel().ForAll(order =>
            {
                var strikes = SideWaveData.Strikes(order);
                var all = strikes.Concat(CrystalData.Explosions(TowerData.EastWest, strikes)).ToArray();
                foreach (var slot in Slots)
                    AssertSafe($"場邊波狀 {string.Join("", order)} 第 {slot} 位", TowerData.Final(TowerData.EastWest, slot), SideWaveData.Route(slot, order), all);
            });
        }

        [Fact]
        public void BossFacesOneOfTheEightDirectionsBeforeTheSpin()
        {
            // 0 是北起順時針；面向 0 是南、π/2 是東。
            Assert.Equal(new[] { 180, 135, 90, 45, 0, -45, -90, -135 }, Enumerable.Range(0, 8).Select(site =>
                (int)Math.Round(Math.IEEERemainder(SpinData.Facing(site), Math.PI * 2) * 180 / Math.PI)).Select(degrees => degrees == -180 ? 180 : degrees));
        }

        [Fact]
        public void HealersCoverEmptySmallTowersOnTheirOwnSide()
        {
            for (var pattern = 0; pattern < 2; pattern++)
                foreach (var tower in TowerData.Towers(pattern).Where(tower => !tower.Big))
                {
                    var west = tower.Position.X < 100;
                    Assert.Equal(west ? 2 : 3, TowerData.Substitute(tower.Position, _ => true));
                    Assert.Equal(west ? 3 : 2, TowerData.Substitute(tower.Position, slot => slot != (west ? 2 : 3)));
                    Assert.Equal(-1, TowerData.Substitute(tower.Position, _ => false));
                }
        }

        [Fact]
        public void ChaseStandsAreFarEnoughFromThePreviousJump()
        {
            foreach (var clockwise in Both)
            {
                var from = ArkveldArena.Edge(0);
                for (var index = 0; index < ChaseData.Jumps; index++)
                {
                    var stand = ChaseData.Stand(index, clockwise);
                    // 24 公尺以上才有活下來的紀錄〔FF Logs〕。
                    Assert.True(Vector2.Distance(from, stand) > 24, $"第 {index + 1} 跳只有 {Vector2.Distance(from, stand):0.0} 公尺");
                    from = stand;
                }
            }
        }

        [Fact]
        public void ChaseRoutesAreSafeAndLandOnThePlannedSites()
        {
            foreach (var clockwise in Both)
            {
                var strikes = ChaseData.Strikes(clockwise);
                Assert.Equal(16, strikes.Length);
                for (var index = 0; index < 8; index++)
                {
                    var from = ArkveldArena.Center + new Vector2(index - 3.5f, 2);
                    var route = ChaseData.Route(index, clockwise);
                    AssertSafe($"八連跳 順時針={clockwise} {index + 1} 號", from, route, strikes.Where((strike, i) => i != index * 2));
                    var landing = RoutePlanner.PositionAt(from, route, ChaseData.JumpAt(index));
                    Assert.True(Vector2.Distance(landing, ChaseData.Stand(index, clockwise)) < 0.2f, $"{index + 1} 號被跳到時在 {landing}");
                }
            }
        }

        /// <summary>回復藥固定補滿；記進職業治療表的話，勾「首領攻擊傷害」時會被改成紀錄的平均而補不滿。</summary>
        [Fact]
        public void MegaPotionIsNotAJobHeal()
            => Assert.DoesNotContain(ArkveldCombatData.PlayerHeal.Values, heals => heals.ContainsKey(44247));

        /// <summary>開頭要先站著等的路線也要有一步，否則隊友在第一次出發前沒有指令，會自己走回首領身邊而被打到。</summary>
        [Fact]
        public void PlannedRoutesGiveAnOrderFromTheStart()
        {
            var routes = new List<(string Name, double Start, Step[] Steps)>();
            for (var order = 0; order < SideWaveData.Orders.Length; order++)
                foreach (var slot in Slots)
                    routes.Add(($"場邊波狀 {order} 第 {slot} 位", -2, SideWaveData.Route(slot, SideWaveData.Orders[order])));
            foreach (var pattern in new[] { 0, 1 })
                foreach (var supportFirst in Both)
                    foreach (var slot in Slots)
                        routes.Add(($"中央波狀 {pattern} {supportFirst} 第 {slot} 位", -2, CenterWaveData.Route(pattern, slot, supportFirst)));
            foreach (var diagonal in Both)
                foreach (var left in Both)
                    routes.Add(($"往返 {diagonal} {left}", 0.5, CrossData.Route(diagonal, left)));
            foreach (var (name, start, steps) in routes)
                Assert.True(steps[0].Leave <= start + 0.001, $"{name}：第一步在 {steps[0].Leave:0.0} 秒，之前沒有指令");
        }

        [Fact]
        public void WealRoutesAreSafeForEveryTarget()
        {
            foreach (var first in Slots)
                foreach (var second in Slots)
                    foreach (var third in Slots)
                    {
                        var targets = new[] { first, second, third };
                        var origins = Slots.Select(slot => ArkveldArena.Center + new Vector2(slot - 3.5f, 0)).ToArray();
                        var routes = Slots.Select(slot => WealData.Route(slot, first)).ToArray();
                        var strikes = WealData.Strikes(targets, (slot, time) => RoutePlanner.PositionAt(origins[slot], routes[slot], time));
                        Assert.Equal(27, strikes.Length);
                        // 光束會引爆塔留下的結晶；第一個被點名的人換邊時，要趕在 (102, 90) 的大結晶爆炸前離開。
                        var blasts = CrystalData.Explosions(TowerData.NorthSouth, strikes, CrystalData.LaserDelay);
                        Assert.Equal(6, blasts.Length);
                        foreach (var slot in Slots)
                            AssertSafe($"三炮 {first}{second}{third} 第 {slot} 位", origins[slot], routes[slot], strikes.Concat(blasts));
                        var stack = Slots.Select(slot => RoutePlanner.PositionAt(origins[slot], routes[slot], WealData.StackHit)).ToArray();
                        foreach (var a in Slots)
                            foreach (var b in Slots)
                                Assert.Equal(SiegeData.NearGroup(a) == SiegeData.NearGroup(b), Vector2.Distance(stack[a], stack[b]) <= WealData.StackRadius + 0.5f);
                        AssertApart("三炮八散", Slots.Select(slot => RoutePlanner.PositionAt(origins[slot], routes[slot], WealData.SpreadHit)), WealData.SpreadRadius + 1);
                    }
        }

        [Fact]
        public void CrossRoutesAreSafe()
        {
            foreach (var diagonal in Both)
                foreach (var left in Both)
                {
                    var from = ArkveldArena.Center + new Vector2(0, -3);
                    var strikes = CrossData.Strikes(diagonal).Where(strike => strike.At < CrossData.Handover)
                        .Concat(BlowData.Strikes(CrossData.Boss(diagonal), ArkveldArena.HeadingOf(CrossData.Boss(diagonal), ArkveldArena.Center), left, true).Select(strike => strike.Delayed(CrossData.Blow)));
                    AssertSafe($"往返 斜={diagonal} 左={left}", from, CrossData.Route(diagonal, left), strikes);
                }
        }
        /// <summary>使用者要求走位全部照子言姐姐的攻略：安全還不夠，每一段都要站在攻略說的地方。</summary>
        [Fact]
        public void RushFollowsTheGuide()
        {
            for (var start = 0; start < 8; start++)
                for (var pattern = 0; pattern < RushData.Patterns; pattern++)
                {
                    var third = RushData.Landings(start, pattern)[2];
                    var route = RushData.Route(0.5, start, pattern);
                    double burst = RushData.FirstRing + 2 * RushData.RingInterval;
                    var spots = new[] { burst - 0.5, burst + 1.5, burst + 3.5 }.Select(time => RoutePlanner.PositionAt(ArkveldArena.Center, route, time)).ToArray();
                    Assert.InRange(Vector2.Distance(spots[0], third), 8.5f, 10);
                    Assert.True(Vector2.Distance(spots[0], ArkveldArena.Edge(start)) < 11, "要站在第三個圓靠首領的那一側");
                    Assert.True(Vector2.Distance(spots[1], third) < 6, "第三圓炸過要進圓裡");
                    // 交界：第三圓的第一環（8～14 公尺）裡，三個圓心都不在 8 公尺內。
                    Assert.InRange(Vector2.Distance(spots[2], third), 8.2f, 10);
                    Assert.All(RushData.Landings(start, pattern), landing => Assert.InRange(Vector2.Distance(spots[2], landing), 8.2f, 22.5f));
                }
        }

        [Fact]
        public void CrossFollowsTheGuide()
        {
            // 攻略「站位總結」的 MT 圖示換算成首領在南、先打左側：時間、離中心往東與往南。
            var guide = new[] { (3.4, 5.9f, 6.4f), (6.0, 2.4f, 2.1f), (14.1, 9.4f, 13.8f), (18.1, -10, 12.5f), (21.2, -12.8f, 14.6f), (26.4, -5.8f, 5.5f), (29.0, -5.8f, 5.5f), (31.7, 0, 0) };
            var route = CrossData.Route(false, true);
            foreach (var (time, right, down) in guide)
            {
                var spot = RoutePlanner.PositionAt(ArkveldArena.Center + new Vector2(0, -3), route, time);
                Assert.True(Vector2.Distance(spot, ArkveldArena.Center + new Vector2(right, down)) <= 2.5f, $"{time:0.0} 秒站在 {spot}，和攻略圖差太遠");
            }
        }

        [Fact]
        public void SideWaveWaitsOnTheThirdLane()
        {
            SideWaveData.Orders.AsParallel().ForAll(order =>
            {
                foreach (var slot in Slots)
                    foreach (var time in new[] { SideWaveData.FirstHits[0], SideWaveData.FirstHits[1] - 0.8 })
                    {
                        var spot = RoutePlanner.PositionAt(TowerData.Final(TowerData.EastWest, slot), SideWaveData.Route(slot, order), time);
                        Assert.True(SideWaveData.FromThirdLane(order, spot) <= SideWaveData.LaneReach + 0.1f, $"場邊波狀 {string.Join("", order)} 第 {slot} 位 {time:0.0} 秒不在第三批的線上：{spot}");
                    }
            });
        }

        /// <summary>前兩批過後切進的空地：攻略示範的順序要停在圖上的位置，其他順序也在場中央偏東、第三批的線外。</summary>
        [Fact]
        public void SideWaveEndsWhereTheGuideDoes()
        {
            Assert.Equal(41, SideWaveData.Orders.Count(SideWaveData.FollowsGuide));
            SideWaveData.Orders.Where(SideWaveData.FollowsGuide).AsParallel().ForAll(order =>
            {
                foreach (var slot in Slots)
                {
                    var spot = RoutePlanner.PositionAt(TowerData.Final(TowerData.EastWest, slot), SideWaveData.Route(slot, order), SideWaveData.End);
                    Assert.InRange(spot.X, 101.5f, 104.5f);
                    Assert.True(SideWaveData.FromThirdLane(order, spot) >= SideWaveData.Radius + 1, $"場邊波狀 {string.Join("", order)} 第 {slot} 位最後還在第三批的線上：{spot}");
                    if (order.SequenceEqual(new[] { 1, 0, 1, 2, 0, 2 }))
                        Assert.True(Vector2.Distance(spot, new Vector2(104.2f, 111)) <= 1.5f, $"攻略示範的順序，第 {slot} 位停在 {spot}");
                }
            });
        }

        [Fact]
        public void CenterWaveStartsInTwoTeamsAwayFromTheBigCrystals()
        {
            foreach (var pattern in new[] { 0, 1 })
                foreach (var support in Both)
                    foreach (var slot in Slots)
                    {
                        var route = CenterWaveData.Route(pattern, slot, support);
                        Assert.Equal(CenterWaveData.North(pattern, 0), !CenterWaveData.North(pattern, 1));
                        var first = RoutePlanner.PositionAt(TowerData.Final(pattern, slot), route, CenterWaveData.FirstHits[0]);
                        Assert.True(Vector2.Distance(first, CenterWaveData.First(pattern, slot)) < 0.3f);
                        Assert.All(TowerData.Towers(pattern).Where(tower => tower.Big), tower => Assert.True(Vector2.Distance(first, tower.Position) > CrystalData.BigRadius + 1));
                        Assert.True(Vector2.Distance(RoutePlanner.PositionAt(TowerData.Final(pattern, slot), route, CenterWaveData.FirstHits[1]), CenterWaveData.Second(pattern, slot)) < 0.3f);
                    }
        }

        /// <summary>第二圈放在塔與塔的空隙、不壓塔心；近戰第三圈回中央，遠程（含補師）到邊緣。</summary>
        [Fact]
        public void PuddlesFollowTheGuide()
        {
            foreach (var pattern in new[] { 0, 1 })
                foreach (var slot in Slots)
                {
                    foreach (var round in new[] { 1, 2 })
                        Assert.All(TowerData.Towers(pattern), tower => Assert.True(Vector2.Distance(TowerData.Bait(pattern, slot, round), tower.Position) >= TowerData.PuddleRadius, $"{pattern} 第 {slot} 位第 {round + 1} 圈壓到第 {tower.Slot} 位的塔"));
                    var third = Vector2.Distance(TowerData.Bait(pattern, slot, 2), ArkveldArena.Center);
                    if (TowerData.Ranged(slot))
                        Assert.InRange(third, 14, 18.5f);
                    else
                        Assert.Equal(0, third);
                }
        }

        /// <summary>地面範圍亮起的時間：敲打與迴旋在判定前 1.2 秒、擴散環在自己判定前 1.8 秒，其他一起讀就亮。</summary>
        [Fact]
        public void OmensLightUpWhenTheVideoShowsThem()
        {
            foreach (var late in Both)
            {
                var blows = BlowData.Strikes(ArkveldArena.Center, 0, true, late);
                foreach (var strike in blows)
                    Assert.Equal(strike.Size == BlowData.CleaveLength ? strike.At - strike.Cast - 1.2 : 0, strike.OmenDelay, 3);
                Assert.Equal(SpinData.HalfHit(late) - 1.2, SpinData.HalfStrike(ArkveldArena.Center, 0, true, late).OmenDelay, 3);
                Assert.Equal(0, SpinData.TailStrike(ArkveldArena.Center, 0, late).OmenDelay);
            }
            var rings = RushData.Strikes(0, 0).Where(strike => strike.Name == RushData.RingName).ToArray();
            Assert.Equal(12, rings.Length);
            Assert.All(rings, ring => Assert.Equal(ring.At - 1.8, ring.Cast + ring.OmenDelay, 3));
            Assert.All(CrossData.Strikes(true).Concat(SiegeData.Charge(0, true, true)), strike => Assert.Equal(0, strike.OmenDelay));
        }
    }
}
