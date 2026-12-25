using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P1 與限制器減檔的站位規則（繁中服分支新增，2026-12-16）：用記錄檔的打法走一次，
    /// 確認每個機制打到的人和記錄檔一樣（〔記錄檔〕第 1、2、3、4、6、7 次開怪的結果）。
    /// </summary>
    public class TeaP1DataTests
    {
        [Theory]
        [InlineData(65.52, 68.69)]
        [InlineData(65.56, 68.69)]
        [InlineData(70.56, 73.69)]
        [InlineData(140.56, 143.69)]
        public void Limit_cut_waits_for_the_kill(double defeat, double firstIcon)
        {
            var delay = TeaP1Data.TransitionDelay(defeat);
            Assert.Equal(firstIcon, TeaP1Data.LimitCutAt + delay, 5);
            Assert.True(firstIcon + TeaP1Data.GatherDepartAt > defeat);
            Assert.False(TeaP1Data.EnrageFailed(defeat, false));
        }

        [Fact]
        public void Last_cascade_checks_survivors_only_after_cast()
        {
            Assert.False(TeaP1Data.EnrageFailed(67.52, false));
            Assert.False(TeaP1Data.EnrageFailed(142.099, false));
            Assert.False(TeaP1Data.EnrageFailed(142.1, true));
            Assert.True(TeaP1Data.EnrageFailed(142.1, false));
            Assert.Equal(4, TeaP1Data.LatePain.Length);
            Assert.Equal(2, TeaP1Data.LateWaves.Length);
            Assert.All(TeaP1Data.LateSplash, time => Assert.True(time + 5.6 < TeaP1Data.EnrageAt));
        }

        [Fact]
        public void Every_practice_slot_has_npc_damage_after_the_log()
        {
            foreach (var data in new[] { TeaDamageData.LivingLiquid, TeaDamageData.BruteJusticeP3, TeaDamageData.CruiseChaserP3, TeaDamageData.AlexanderPrime })
            {
                var start = data.RecordedThrough + 2;
                Assert.True(TeaDamageShare.Hittable(data, start));
                foreach (var player in Enumerable.Range(0, 8))
                {
                    Assert.Equal(0d, TeaDamageShare.ContinuedDirect(data, player, player, start, start + 1, 1));
                    Assert.True(Enumerable.Range(0, 8).Sum(slot => TeaDamageShare.ContinuedDirect(data, slot, player, start, start + 1, 1)) > 0);
                }
            }
        }

        private static readonly int[] Slots = Enumerable.Range(0, 8).ToArray();
        private const int Mt = 0, St = 1, H1 = 2, H2 = 3, D1 = 4, D2 = 5, D3 = 6, D4 = 7;

        // ── P1 的走位模型 ──

        private static Vector2 World(TeaP1Data.PathPoint point, int missing)
            => point.Canonical ? TeaP1Data.P1World(point.Offset, missing) : TeaP1Data.Center + point.Offset;

        private static (double At, Vector2 Position)[] Path(int slot, int missing, Vector2? dodge = null)
        {
            var points = new List<(double, Vector2)> { (0.0, TeaP1Data.PrePull[slot]) };
            foreach (var point in TeaP1Data.P1Path(slot))
                points.Add((point.At, point.Dodge && dodge.HasValue ? dodge.Value : World(point, missing)));
            return points.ToArray();
        }

        private static Vector2[] Tornadoes(int missing)
            => TeaP1Data.TornadoCompass(missing).Select(compass => TeaP1Data.Polar(compass, TeaP1Data.TornadoRadius)).ToArray();

        private static Vector2 MissingPoint(int missing) => TeaP1Data.Polar(TeaP1Data.MissingCompass(missing), TeaP1Data.TornadoRadius);

        private static Vector2?[] Nullable(IEnumerable<Vector2> positions) => positions.Select(p => (Vector2?)p).ToArray();

        /// <summary>看得到的萬變水波讀條開始時（33.54）各龍捲面向的人與方向。</summary>
        private static (int Bait, float Heading)[] VisibleFans(int missing)
        {
            var before = Slots.Select(slot => TeaP1Data.PositionAt(Path(slot, missing), TeaP1Data.CascadeCastAt)).ToArray();
            return Tornadoes(missing).Select(tornado =>
            {
                var bait = TeaP1Data.Nearest(tornado, Nullable(before));
                return (bait, TeaP1Data.HeadingTo(tornado, before[bait]));
            }).ToArray();
        }

        /// <summary>時間 t 各隊員的位置（H1、D4 的閃避點照實際的扇形方向算）。</summary>
        private static Vector2[] Party(double t, int missing)
        {
            var tornadoes = Tornadoes(missing);
            var before = Slots.Select(slot => TeaP1Data.PositionAt(Path(slot, missing), TeaP1Data.CascadeCastAt)).ToArray();
            var dodges = new Vector2?[8];
            var fans = VisibleFans(missing);
            for (var i = 0; i < 3; i++)
            {
                var bait = fans[i].Bait;
                if (TeaP1Data.P1Path(bait).Any(point => point.Dodge))
                    dodges[bait] = TeaP1Data.DodgeFan(tornadoes[i], fans[i].Heading, Vector2.Distance(tornadoes[i], before[bait]), MissingPoint(missing));
            }
            return Slots.Select(slot => TeaP1Data.PositionAt(Path(slot, missing, dodges[slot]), t)).ToArray();
        }

        private static int[] InCone(Vector2[] party, Vector2 origin, float heading, float radius, float angle)
            => Slots.Where(slot => TeaP1Data.InCone(origin, heading, party[slot], radius, angle)).ToArray();

        // ── 座標 ──

        [Fact]
        public void Canonical_coordinates_match_the_logged_boss_positions()
        {
            // 〔記錄檔〕第 6 次：龍捲在西北、西南、東北，M＝東南。
            var tornadoes = new[] { new Vector2(89.39f, 89.39f), new Vector2(89.39f, 110.61f), new Vector2(110.61f, 89.39f) };
            var missing = TeaP1Data.MissingFrom(tornadoes);
            Assert.Equal(3, missing);
            Assert.Equal(new[] { 45.0, 225.0, 315.0 }, TeaP1Data.TornadoCompass(missing).OrderBy(c => c).ToArray());

            // 活水被拉到 M（109.88,109.70）、手被 ST 拉到（101.43,88.21）、第二次移動活水到（99.93,117.05）。
            Assert.InRange(Vector2.Distance(TeaP1Data.P1Canon(new Vector2(109.88f, 109.70f), missing), TeaP1Data.LiquidDrag1Target), 0, 0.5f);
            Assert.InRange(Vector2.Distance(TeaP1Data.P1Canon(new Vector2(101.43f, 88.21f), missing), TeaP1Data.HandDrag1Target), 0, 0.7f);
            Assert.InRange(Vector2.Distance(TeaP1Data.P1Canon(new Vector2(99.93f, 117.05f), missing), TeaP1Data.LiquidDrag3Target), 0, 0.3f);
            Assert.InRange(Vector2.Distance(TeaP1Data.P1Canon(new Vector2(110.55f, 109.18f), missing), TeaP1Data.HandDrag2Target), 0, 0.5f);

            for (var m = 0; m < 8; m++)
            {
                var point = new Vector2(103.2f, 91.7f);
                Assert.InRange(Vector2.Distance(TeaP1Data.P1World(TeaP1Data.P1Canon(point, m), m), point), 0, 1e-3f);
                // M 在規範化座標的正南。
                Assert.InRange(Vector2.Distance(TeaP1Data.P1Canon(MissingPoint(m), m), new Vector2(0, TeaP1Data.TornadoRadius)), 0, 1e-3f);
            }
        }

        // ── 開場與順劈 ──

        [Fact]
        public void Opening_fluid_swing_only_hits_mt()
        {
            var party = Party(TeaP1Data.FluidSwingAt[0], 4);
            var heading = TeaP1Data.HeadingTo(TeaP1Data.LiquidOpening, party[Mt]);
            Assert.Equal(new[] { Mt }, InCone(party, TeaP1Data.LiquidOpening, heading, 8 + 3.5f, 90));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(6)]
        public void Cleaves_only_hit_the_tank_holding_each_boss(int missing)
        {
            // 〔記錄檔〕37.56 流體擺動、37.65 流體強襲都只打 MT；56.67 流體擺動打 MT、56.90 流體強襲打 ST。
            // 範圍：流體擺動 8＋活水半徑 3.5、流體強襲 10＋手半徑 1.6，都是 90°。
            void Check(double t, Vector2 canonBoss, int target, float radius)
            {
                var party = Party(t, missing);
                var boss = TeaP1Data.P1World(canonBoss, missing);
                Assert.Equal(new[] { target }, InCone(party, boss, TeaP1Data.HeadingTo(boss, party[target]), radius, 90));
            }

            Check(TeaP1Data.FluidSwingAt[1], TeaP1Data.LiquidDrag1Target, Mt, 11.5f);
            Check(TeaP1Data.FluidStrikeAt[0], TeaP1Data.HandDrag2Target, Mt, 11.6f);
            Check(TeaP1Data.FluidSwingAt[2], TeaP1Data.LiquidDrag3Target, Mt, 11.5f);
            Check(TeaP1Data.FluidStrikeAt[1], TeaP1Data.HandDrag3Target, St, 11.6f);
        }

        // 只測路線幾何。按追擊器的 9 m/s 上限與半徑 + 2.5 m 停距，每 50 ms 取樣，
        // 不預設首領到過記錄檔座標，也不代替執行時的仇恨、讀條或動畫。
        private static Vector2 Follow(Vector2 boss, Vector2 leader, float radius)
        {
            var delta = leader - boss;
            var distance = delta.Length();
            var excess = distance - (radius + 2.5f);
            return excess <= 0.025f ? boss : boss + delta * (Math.Min(excess, 0.45f) / distance);
        }

        [Fact]
        public void Tank_guides_allow_for_hitboxes_and_keep_random_spots_inside_the_wall()
        {
            var opening = TeaP1Data.TankPath(Mt, TeaP1Data.LiquidRadius)[0];
            Assert.InRange(Vector2.Distance(TeaP1Data.Center + opening.Offset, TeaP1Data.LiquidOpening), 5.99f, 6.01f);
            var split = TeaP1Data.TankPath(St, TeaP1Data.HandRadius).Single(p => p.At == 28);
            Assert.InRange(Vector2.Distance(split.Offset, TeaP1Data.HandDrag1Target), 4.09f, 4.11f);
            foreach (var slot in new[] { Mt, St })
            foreach (var radius in new[] { 1.6f, 3.5f, 4f })
            foreach (var point in TeaP1Data.TankPath(slot, radius))
                Assert.True(point.Offset.Length() + point.Spread < 20);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Tank_handoffs_stack_for_parting_then_clear_all_embolus_lines(int missing)
        {
            const float llRadius = TeaP1Data.LiquidRadius, handRadius = TeaP1Data.HandRadius;
            var liquid = TeaP1Data.LiquidSpawn;
            var hand = TeaP1Data.Center;
            var paths = Slots.Select(s => Path(s, missing)).ToArray();
            var tornadoes = Tornadoes(missing);
            Vector2 At(int slot, double seconds) => TeaP1Data.PositionAt(paths[slot], seconds);
            void CheckCone(double at, Vector2 boss, int target, float range)
            {
                var party = Party(at, missing);
                var facing = TeaP1Data.HeadingTo(boss, party[target]);
                Assert.Equal(new[] { target }, InCone(party, boss, facing, range, 90));
            }

            var aim = Vector2.Zero;
            var stationaryHit = false;
            for (var tick = 1; tick <= TeaP1Data.LogDefeatAt * 20; tick++)
            {
                var now = tick / 20.0;
                var mt = At(Mt, now);
                var st = At(St, now);
                if (now < TeaP1Data.DownpourCastAt || now >= TeaP1Data.DownpourCastAt + TeaP1Data.DownpourCast)
                    liquid = Follow(liquid, mt, llRadius);
                if (now == TeaP1Data.FluidSwingAt[0])
                {
                    Assert.InRange(Vector2.Distance(liquid, TeaP1Data.LiquidOpening), 0f, 0.25f);
                    CheckCone(now, liquid, Mt, 8 + llRadius);
                }
                if (now < TeaP1Data.SplitAt)
                    continue;

                // 手先取 H1，依序由 ST、MT、ST 挑釁。接手前就要站到可挑釁的距離。
                if (now == TeaP1Data.MtProvokeHandAt)
                    Assert.InRange(Vector2.Distance(mt, hand), 0f, 25f);
                if (now == TeaP1Data.StProvokeHandAt || now == TeaP1Data.StProvokeHand2At)
                    Assert.InRange(Vector2.Distance(st, hand), 0f, 25f);
                var leader = now < TeaP1Data.StProvokeHandAt ? At(H1, now)
                    : now < TeaP1Data.MtProvokeHandAt || now >= TeaP1Data.StProvokeHand2At ? st : mt;
                hand = Follow(hand, leader, handRadius);
                if (now == 28)
                    Assert.InRange(Vector2.Distance(hand, TeaP1Data.P1World(TeaP1Data.HandDrag1Target, missing)), 0f, 0.6f);
                if (now == TeaP1Data.HandOfPartingAt)
                    Assert.True(Vector2.Distance(hand, liquid) <= TeaP1Data.HandOfPartingMaxDistance);
                // 用技能時刻前最近的一個取樣點，兩刀各取自己的首領位置。
                bool Due(double at) => now <= at && now + 0.05 > at;
                if (Due(TeaP1Data.FluidSwingAt[1]))
                    CheckCone(TeaP1Data.FluidSwingAt[1], liquid, Mt, 8 + llRadius);
                if (Due(TeaP1Data.FluidStrikeAt[0]))
                    CheckCone(TeaP1Data.FluidStrikeAt[0], hand, Mt, 10 + handRadius);
                if (Due(TeaP1Data.FluidSwingAt[2]))
                    CheckCone(TeaP1Data.FluidSwingAt[2], liquid, Mt, 8 + llRadius);
                if (Due(TeaP1Data.FluidStrikeAt[1]))
                    CheckCone(TeaP1Data.FluidStrikeAt[1], hand, St, 10 + handRadius);

                if (now < TeaP1Data.EmbolusSpawnAt)
                    continue;
                if (now == TeaP1Data.EmbolusSpawnAt)
                    aim = liquid;
                foreach (var start in tornadoes)
                {
                    var ball = TeaP1Data.EmbolusPosition(start, aim, now - TeaP1Data.EmbolusSpawnAt);
                    stationaryHit |= Vector2.Distance(ball, aim) <= llRadius + TeaP1Data.EmbolusRadius;
                    Assert.True(Vector2.Distance(ball, liquid) > llRadius + TeaP1Data.EmbolusRadius);
                    Assert.True(Vector2.Distance(ball, hand) > handRadius + TeaP1Data.EmbolusRadius);
                    foreach (var slot in Slots)
                        Assert.True(Vector2.Distance(ball, At(slot, now)) > TeaP1Data.EmbolusContact);
                }
            }
            Assert.InRange(Vector2.Distance(liquid, TeaP1Data.P1World(TeaP1Data.LiquidDrag3Target, missing)), 0f, 1f);
            Assert.InRange(Vector2.Distance(hand, TeaP1Data.P1World(TeaP1Data.HandDrag3Target, missing)), 0f, 1f);
            Assert.True(stationaryHit); // 反例：若 MT 留在原地，活水會被栓塞撞到。
        }

        // ── 龍捲的萬變水波 ──

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Visible_cascade_is_baited_by_h1_d3_d4_and_hits_nobody(int missing)
        {
            // 〔記錄檔〕看得到的 49B5 朝讀條開始時最近的人：M−90° 是 H1、對面是 D3、M+90° 是 D4；六場都沒打到人。
            var fans = VisibleFans(missing);
            Assert.Equal(TeaP1Data.CascadeBaits, fans.Select(fan => fan.Bait).ToArray());

            var party = Party(TeaP1Data.CascadeAt, missing);
            var tornadoes = Tornadoes(missing);
            for (var i = 0; i < 3; i++)
                Assert.Empty(InCone(party, tornadoes[i], fans[i].Heading, TeaP1Data.CascadeRadius, TeaP1Data.CascadeAngle));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(7)]
        public void Hidden_cascade_from_the_far_tornado_goes_through_d3_into_the_group(int missing)
        {
            // 〔記錄檔〕看不見的 49B6 打生效當下最近的人：兩側各打 H1、D4 一人；對面那一道最近的是 D3，
            // 從 D3 身上穿過整組，打到 D3、D1、D2、H2、ST、MT 共 6 人（每一場都一樣）。
            var party = Party(TeaP1Data.HiddenCascadeAt, missing);
            var tornadoes = Tornadoes(missing);
            var expected = new[] { new[] { H1 }, new[] { Mt, St, H2, D1, D2, D3 }, new[] { D4 } };
            for (var i = 0; i < 3; i++)
            {
                var target = TeaP1Data.Nearest(tornadoes[i], Nullable(party));
                Assert.Equal(TeaP1Data.CascadeBaits[i], target);
                var hit = InCone(party, tornadoes[i], TeaP1Data.HeadingTo(tornadoes[i], party[target]), TeaP1Data.CascadeRadius, TeaP1Data.CascadeAngle);
                Assert.Equal(expected[i], hit);
            }
        }

        // ── 人偶的污染蒸氣 ──

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Nobody_stands_in_two_vapor_circles(int missing)
        {
            // 繁中服分支（2026-12-18）：同時被兩隻人偶的污染蒸氣打到會光性爆雷爆炸，範圍內全滅。
            // 〔記錄檔〕7 場的三次污染蒸氣都沒有人同時在兩個圈內。模擬的判定位置比實際晚（判定延遲 0.35～1 秒），
            // 隊員起步又晚約 0.5 秒，所以檢查生效前 0～1.5 秒的位置；半徑 8.8 多留 0.5 米給到位的隨機範圍。
            var dolls = TeaP1Data.DollCompass.Select(compass => TeaP1Data.Polar(compass, TeaP1Data.DollRadius)).ToArray();
            foreach (var vapor in TeaP1Data.VaporAt)
                for (var lag = 0.0; lag <= 1.5 + 1e-9; lag += 0.05)
                {
                    var party = Party(vapor - lag, missing);
                    foreach (var slot in Slots)
                    {
                        var circles = dolls.Count(doll => Vector2.Distance(doll, party[slot]) <= 8.8f + 0.5f);
                        Assert.True(circles <= 1, $"M={missing}：{vapor} 秒的污染蒸氣（提早 {lag:0.00} 秒）時 slot {slot} 在 {circles} 個圈內，位置 {party[slot]}。");
                    }
                }
        }

        [Fact]
        public void Dodge_leaves_the_fan_with_margin()
        {
            var tornado = TeaP1Data.Polar(90, TeaP1Data.TornadoRadius);
            var bait = TeaP1Data.P1World(new Vector2(17.5f, 7.5f), 4);
            var heading = TeaP1Data.HeadingTo(tornado, bait);
            var dodge = TeaP1Data.DodgeFan(tornado, heading, Vector2.Distance(tornado, bait), MissingPoint(4));
            Assert.False(TeaP1Data.InCone(tornado, heading, dodge, TeaP1Data.CascadeRadius, TeaP1Data.CascadeAngle + 20));
            // 往 M 那一側閃（離 M 比原本近）。
            Assert.True(Vector2.Distance(dodge, MissingPoint(4)) < Vector2.Distance(bait, MissingPoint(4)));
            Assert.InRange(Vector2.Distance(dodge, tornado), Vector2.Distance(bait, tornado) - 0.01f, Vector2.Distance(bait, tornado) + 0.01f);
        }

        // ── 栓塞 ──

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(4)]
        public void Emboli_never_touch_the_party_whichever_two_tornadoes_fill(int missing)
        {
            // 填充水壓由三個龍捲中的兩個放〔記錄檔：每場不同〕，栓塞朝生成當下活水的位置直線前進到場邊。
            var tornadoes = Tornadoes(missing);
            var liquid = TeaP1Data.P1World(TeaP1Data.LiquidDrag1Target, missing);
            foreach (var tornado in tornadoes)
            {
                for (var t = TeaP1Data.EmbolusSpawnAt; t <= TeaP1Data.LogDefeatAt; t += 0.1)
                {
                    var embolus = TeaP1Data.EmbolusPosition(tornado, liquid, t - TeaP1Data.EmbolusSpawnAt);
                    var party = Party(t, missing);
                    foreach (var slot in Slots)
                        Assert.True(Vector2.Distance(embolus, party[slot]) > TeaP1Data.EmbolusContact,
                            FormattableString.Invariant($"{t:0.0} 秒時 {slot} 號位置碰到從 {tornado} 出發的栓塞"));
                }
            }
        }

        [Fact]
        public void Embolus_ends_at_the_arena_edge()
        {
            var start = TeaP1Data.Polar(90, TeaP1Data.TornadoRadius);
            var end = TeaP1Data.EmbolusEnd(start, TeaP1Data.P1World(TeaP1Data.LiquidDrag1Target, 4));
            Assert.InRange(Vector2.Distance(end, TeaP1Data.Center), 19.99f, 20.01f);
            // 〔記錄檔〕第 6 次栓塞約在 62.7～63.0 秒走到場邊消失。
            var seconds = Vector2.Distance(start, end) / TeaP1Data.EmbolusSpeed + TeaP1Data.EmbolusMoveDelay + TeaP1Data.EmbolusSpawnAt;
            Assert.InRange(seconds, 60.5, 64.0);
        }

        // ── 活水倒下 ──

        [Fact]
        public void Logged_damage_plus_split_leaves_less_than_the_defeat_threshold()
        {
            // 分血在手出現時（20.46）；照記錄檔的傷害扣到 65.52，剩下的血要低於倒下的門檻，才會在記錄檔的時間倒下。
            var ll = TeaDamageData.LivingLiquid;
            var split = (ll.MaxHp - TeaDamageShare.Total(ll, TeaP1Data.SplitAt)) / 2;
            var residual = ll.MaxHp - TeaDamageShare.Total(ll, ll.LogEndsAt) - split;
            Assert.InRange(residual / ll.MaxHp, 0, TeaP1Data.DefeatThreshold);
        }

        // ── 限制器減檔 ──

        [Fact]
        public void Limit_cut_ends_at_the_justice_kick()
        {
            Assert.Equal(TeaSchedule.P2, TeaP1Data.LimitCutAt + TeaP1Data.JusticeKickAt, 3);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 45)]
        [InlineData(2, 90)]
        [InlineData(3, 315)]
        public void Limit_cut_starts_on_the_designated_side_for_all_eight_numbers(int axis, double expected)
        {
            var heading = TeaP1Data.BaseEnd(axis);
            Assert.Equal(expected, heading);
            for (var number = 1; number <= 8; number++)
            {
                var first = LimitCutWorld(number, heading).First(point => Vector2.Distance(point.Position, TeaP1Data.Center) > 3);
                var deviation = Math.IEEERemainder(TeaP1Data.CompassOf(first.Position) - expected, 360);
                Assert.InRange(Math.Abs(deviation), 0, 22.5);
            }
        }

        [Fact]
        public void Northwest_start_preserves_both_hawk_blaster_endpoints()
        {
            for (var volley = 0; volley < TeaP1Data.CannonAt.Length; volley++)
            {
                var expected = TeaP1Data.CannonPoints(135, volley);
                var actual = TeaP1Data.CannonPoints(TeaP1Data.BaseEnd(3), volley);
                Assert.Equal(expected.Length, actual.Length);
                foreach (var target in expected)
                    Assert.Contains(actual, point => Vector2.Distance(target, point) < 0.001f);
            }
        }

        [Fact]
        public void Hawk_blasters_rotate_clockwise_with_two_centre_shots()
        {
            var first = TeaP1Data.CannonPoints(0, 0);
            Assert.Equal(2, first.Length);
            Assert.InRange(Vector2.Distance(first[0], new Vector2(100, 86)), 0, 1e-3f);
            Assert.InRange(Vector2.Distance(first[1], new Vector2(100, 114)), 0, 1e-3f);
            // 第 2 發順時針 45°（東北／西南）。
            Assert.InRange(TeaP1Data.CompassOf(TeaP1Data.CannonPoints(0, 1)[0]), 44.9, 45.1);
            Assert.Equal(new[] { TeaP1Data.Center }, TeaP1Data.CannonPoints(0, 4));
            Assert.Equal(new[] { TeaP1Data.Center }, TeaP1Data.CannonPoints(0, 9));
            Assert.InRange(Vector2.Distance(TeaP1Data.CannonPoints(0, 5)[0], first[0]), 0, 1e-3f);
        }

        private static (double At, Vector2 Position)[] LimitCutWorld(int number, double baseCompass)
            => TeaP1Data.LimitCutPath(number).Select(point => (point.At, TeaP1Data.LimitCutWorld(point.Offset, baseCompass))).ToArray();

        [Theory]
        [InlineData(0)]
        [InlineData(45)]
        [InlineData(90)]
        [InlineData(135)]
        [InlineData(315)]
        public void Nobody_stands_in_a_hawk_blaster(double baseCompass)
        {
            // 〔記錄檔〕六場都沒有人被鷹式破壞砲打到：照路線走，每一發炸的時候每個號碼都在半徑 10 外。
            for (var volley = 0; volley < TeaP1Data.CannonAt.Length; volley++)
            {
                var t = TeaP1Data.CannonAt[volley];
                foreach (var cannon in TeaP1Data.CannonPoints(baseCompass, volley))
                    for (var number = 1; number <= 8; number++)
                    {
                        var position = TeaP1Data.PositionAt(LimitCutWorld(number, baseCompass), t);
                        Assert.True(Vector2.Distance(position, cannon) > TeaP1Data.CannonRadius,
                            FormattableString.Invariant($"{number} 號在 +{t} 被鷹式破壞砲打到（距離 {Vector2.Distance(position, cannon):0.00}）"));
                    }
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(90)]
        [InlineData(135)]
        [InlineData(45)]
        [InlineData(315)]
        public void Sword_and_blassty_only_hit_their_number(double baseCompass)
        {
            // 〔記錄檔〕每次阿爾法之劍和超級摧毀者衝擊都只打到 1 人。範圍：劍 25＋巡航驅逐者半徑 5、90°；衝擊長 50＋5、寬 10。
            for (var pair = 0; pair < 4; pair++)
            {
                var odd = pair * 2 + 1;
                var even = odd + 1;
                var cruiser = TeaP1Data.TeleportPoint(TeaP1Data.PositionAt(LimitCutWorld(odd, baseCompass), TeaP1Data.TeleportAt[pair]),
                    baseCompass + TeaP1Data.PairCompass[pair]);
                Assert.InRange(Vector2.Distance(cruiser, TeaP1Data.Center), 16.3f, 17.5f);

                var swordAt = TeaP1Data.SwordAt[pair];
                var party = Enumerable.Range(1, 8).Select(n => TeaP1Data.PositionAt(LimitCutWorld(n, baseCompass), swordAt)).ToArray();
                var heading = TeaP1Data.HeadingTo(cruiser, party[odd - 1]);
                var hit = Enumerable.Range(1, 8).Where(n => TeaP1Data.InCone(cruiser, heading, party[n - 1], 30, 90)).ToArray();
                Assert.Equal(new[] { odd }, hit);

                var blasstyAt = TeaP1Data.BlasstyAt[pair];
                party = Enumerable.Range(1, 8).Select(n => TeaP1Data.PositionAt(LimitCutWorld(n, baseCompass), blasstyAt)).ToArray();
                heading = TeaP1Data.HeadingTo(cruiser, party[even - 1]);
                hit = Enumerable.Range(1, 8).Where(n => TeaP1Data.InRectangle(cruiser, heading, party[n - 1], 55, 10)).ToArray();
                Assert.Equal(new[] { even }, hit);
            }
        }

        /// <summary>每次起步都晚 delay 秒、跑速 6 米時，某一刻的實際位置（晚了就從當時的位置直接追下一點）。</summary>
        private static Vector2 LaggedPosition(int number, double delay, double at)
        {
            var path = LimitCutWorld(number, 0);
            var position = TeaP1Data.Center;
            var target = position;
            var next = 0;
            const double step = 0.01;
            for (var t = TeaP1Data.GatherDepartAt; t < at; t += step)
            {
                while (next < path.Length && t >= delay + (next == 0 ? TeaP1Data.GatherDepartAt :
                    TeaP1Data.Departure(path[next - 1].At, path[next - 1].Position, path[next].At, path[next].Position)))
                    target = path[next++].Position;
                var left = Vector2.Distance(position, target);
                if (left > 0)
                    position = Vector2.Lerp(position, target, (float)Math.Min(1, TeaP1Data.RunSpeed * step / left));
            }
            return position;
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.2)]
        [InlineData(0.4)]
        [InlineData(0.6)]
        [InlineData(0.8)]
        public void Late_starts_do_not_get_anyone_hit(double delay)
        {
            // 2026-12-26 回報：假隊友實際起步晚 0.4～0.6 秒，1 號被 4 號的超級摧毀者衝擊打到。
            for (var volley = 0; volley < TeaP1Data.CannonAt.Length; volley++)
                foreach (var cannon in TeaP1Data.CannonPoints(0, volley))
                    for (var number = 1; number <= 8; number++)
                        Assert.True(Vector2.Distance(LaggedPosition(number, delay, TeaP1Data.CannonAt[volley]), cannon) > TeaP1Data.CannonRadius + 0.4f,
                            $"{number} 號，第 {volley + 1} 發");
            for (var pair = 0; pair < 4; pair++)
            {
                var odd = pair * 2 + 1;
                var cruiser = TeaP1Data.TeleportPoint(LaggedPosition(odd, delay, TeaP1Data.TeleportAt[pair]), TeaP1Data.PairCompass[pair]);
                var swordAt = TeaP1Data.SwordAt[pair];
                var heading = TeaP1Data.HeadingTo(cruiser, LaggedPosition(odd, delay, swordAt));
                Assert.Equal(new[] { odd }, Enumerable.Range(1, 8).Where(n =>
                    TeaP1Data.InCone(cruiser, heading, LaggedPosition(n, delay, swordAt), 30, 90)));
                var blasstyAt = TeaP1Data.BlasstyAt[pair];
                heading = TeaP1Data.HeadingTo(cruiser, LaggedPosition(odd + 1, delay, blasstyAt));
                // 寬 10 再加左右各 0.4 米的隨機站位。
                Assert.Equal(new[] { odd + 1 }, Enumerable.Range(1, 8).Where(n =>
                    TeaP1Data.InRectangle(cruiser, heading, LaggedPosition(n, delay, blasstyAt), 55, 10.8f)));
            }
        }

        [Fact]
        public void Teleport_lands_on_a_close_odd_number_and_inside_a_far_one()
        {
            // 〔記錄檔〕第 6 次 1 號瞬移那一刻在 (111.7,87.8)，巡航驅逐者落在 (111.54,87.99)。
            var close = TeaP1Data.TeleportPoint(new Vector2(111.7f, 87.8f), 0);
            Assert.InRange(Vector2.Distance(close, new Vector2(111.54f, 87.99f)), 0, 0.5f);
            // 站在 r 19 的人：落在同一方向的 r 17。
            var far = TeaP1Data.TeleportPoint(TeaP1Data.Polar(135, 19), 0);
            Assert.InRange(Vector2.Distance(far, TeaP1Data.Polar(135, 17)), 0, 1e-3f);
            // 已陣亡（沒有位置）：用預定的方位。
            Assert.InRange(Vector2.Distance(TeaP1Data.TeleportPoint(null, 224), TeaP1Data.Polar(224, 17)), 0, 1e-3f);
        }

        [Fact]
        public void Number_paths_hit_at_the_logged_spots()
        {
            // 奇數號在 r≈19、偶數號在同一方向的 r≈13.5 被打。
            for (var number = 1; number <= 8; number++)
            {
                var position = TeaP1Data.PositionAt(LimitCutWorld(number, 0), TeaP1Data.HitAt(number));
                var r = Vector2.Distance(position, TeaP1Data.Center);
                Assert.InRange(r, number % 2 == 1 ? 18.5f : 13.0f, number % 2 == 1 ? 19.5f : 14.0f);
                Assert.InRange(TeaP1Data.AngleBetween(TeaP1Data.CompassOf(position), TeaP1Data.PairCompass[(number - 1) / 2]), 0, 2);
            }
        }
    }
}
