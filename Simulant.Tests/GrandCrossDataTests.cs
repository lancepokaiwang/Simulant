using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class GrandCrossDataTests
    {
        private static double Normalize(double degrees)
        {
            degrees %= 360;
            if (degrees > 180) degrees -= 360;
            if (degrees <= -180) degrees += 360;
            return degrees;
        }

        /// <summary>兩條穿過中心的直線之間的夾角（0 到 90 度）。</summary>
        private static double LineDifference(double a, double b)
        {
            var difference = Math.Abs(Normalize(a - b)) % 180;
            return Math.Min(difference, 180 - difference);
        }

        private static double AngleOf(double x, double y) => Math.Atan2(y - 100, x - 100) * 180 / Math.PI;

        [Fact]
        public void Start_positions_match_both_logged_layouts()
        {
            // 打完的那一場：第一對在 <89.45, 94.29>，第二對在 <104.59, 88.91>。
            Assert.True(Vector2.Distance(new Vector2(89.45f, 94.29f), GrandCrossData.At(GrandCrossData.StartAngle(true, false), 12)) < 0.2f);
            Assert.True(Vector2.Distance(new Vector2(104.59f, 88.91f), GrandCrossData.At(GrandCrossData.StartAngle(false, false), 12)) < 0.2f);
            // 另外三場：第一對在 <94.29, 110.55>，第二對在 <88.91, 95.41>。
            Assert.True(Vector2.Distance(new Vector2(94.29f, 110.55f), GrandCrossData.At(GrandCrossData.StartAngle(true, true), 12)) < 0.2f);
            Assert.True(Vector2.Distance(new Vector2(88.91f, 95.41f), GrandCrossData.At(GrandCrossData.StartAngle(false, true), 12)) < 0.2f);
        }

        // 記錄檔（大十字讀條 133.04）：雷射發射的時間與發射的魂塊位置。
        [Theory]
        [InlineData(true, 0, 150.65, 88.07, 100.00)]
        [InlineData(true, 1, 157.31, 110.39, 94.00)]
        [InlineData(true, 2, 163.97, 93.76, 110.18)]
        [InlineData(false, 0, 152.66, 95.63, 88.87)]
        [InlineData(false, 1, 161.34, 89.25, 94.81)]
        public void Lasers_fire_at_the_logged_times_along_the_logged_lines(bool pairA, int index, double loggedTime, double x, double y)
        {
            var pair = pairA ? GrandCrossData.PairA : GrandCrossData.PairB;
            Assert.InRange(GrandCrossData.FireTime(pair, index), loggedTime - 133.04 - 0.06, loggedTime - 133.04 + 0.06);
            var angle = GrandCrossData.FireAngle(pair, GrandCrossData.StartAngle(pairA, false), index);
            // 模型的轉動角度是取整的（150 與 315 度），和記錄檔相差在 4 度以內。
            Assert.True(LineDifference(angle, AngleOf(x, y)) < 4, $"雷射的方位 {angle:0.0} 與記錄檔的 {AngleOf(x, y):0.0} 相差太多");
        }

        [Fact]
        public void Orbs_rotate_clockwise_and_stop_before_firing()
        {
            foreach (var pair in new[] { GrandCrossData.PairA, GrandCrossData.PairB })
            {
                var start = 10.0;
                Assert.Equal(start, GrandCrossData.OrbAngle(pair, start, GrandCrossData.FirstTetherAt - 1));
                // 轉動期間方位持續增加（順時針）。
                var early = GrandCrossData.OrbAngle(pair, start, GrandCrossData.FirstTetherAt + 1);
                var later = GrandCrossData.OrbAngle(pair, start, GrandCrossData.FirstTetherAt + 2);
                Assert.True(later > early && early > start);
                // 發射時已經停在這一輪的終點。
                for (var i = 0; i < pair.Fires; i++)
                {
                    Assert.True(pair.SweepSeconds < pair.FireDelay);
                    Assert.Equal(GrandCrossData.FireAngle(pair, start, i), GrandCrossData.OrbAngle(pair, start, GrandCrossData.FireTime(pair, i)), 6);
                }
            }
            // 記錄檔：第一對約每秒 28.6 度、第二對約每秒 45.6 度（第二對比較快）。
            Assert.InRange(GrandCrossData.PairA.Sweep / GrandCrossData.PairA.SweepSeconds, 27.5, 29.5);
            Assert.InRange(GrandCrossData.PairB.Sweep / GrandCrossData.PairB.SweepSeconds, 44.5, 46.5);
        }

        [Fact]
        public void Towers_appear_on_the_soaking_groups_home_directions()
        {
            // 記錄檔：斜點的塔在 (±3.89, ±3.89)，正點的塔在 (±5.5, 0) 與 (0, ±5.5)。
            var diagonal = GrandCrossData.Towers(supportsSoak: false);
            var cardinal = GrandCrossData.Towers(supportsSoak: true);
            Assert.Contains(diagonal, tower => Vector2.Distance(tower, new Vector2(96.11f, 103.89f)) < 0.05f);
            Assert.Contains(diagonal, tower => Vector2.Distance(tower, new Vector2(103.89f, 96.11f)) < 0.05f);
            Assert.Contains(cardinal, tower => Vector2.Distance(tower, new Vector2(94.5f, 100)) < 0.05f);
            Assert.Contains(cardinal, tower => Vector2.Distance(tower, new Vector2(100, 105.5f)) < 0.05f);
            Assert.Equal(4, diagonal.Length);
            Assert.Equal(4, cardinal.Length);
        }

        [Fact]
        public void Home_directions_match_the_logged_party()
        {
            // 記錄檔第一輪結算時：MT <-0.4, -7.2>、ST <+7.9, -0.1>、H1 <-7.8, +1.4>、H2 <-0.6, +7.9>（分散）；
            // D1 <-4.8, -4.1>、D2 <+4.5, -3.8>、D3 <-4.8, +4.7>、D4 <+4.4, +4.6>（踩塔）。
            var logged = new[]
            {
                new Vector2(-0.4f, -7.2f), new Vector2(7.9f, -0.1f), new Vector2(-7.8f, 1.4f), new Vector2(-0.6f, 7.9f),
                new Vector2(-4.8f, -4.1f), new Vector2(4.5f, -3.8f), new Vector2(-4.8f, 4.7f), new Vector2(4.4f, 4.6f)
            };
            for (var slot = 0; slot < 8; slot++)
            {
                var expected = GrandCrossData.At(GrandCrossData.HomeAngle[slot],
                    slot < 4 ? GrandCrossData.SpreadDistance : GrandCrossData.TowerDistance) - GrandCrossData.Center;
                Assert.True(Vector2.Distance(expected, logged[slot]) < 2, $"位置 {slot} 的方位與記錄檔不符");
            }
        }

        public static System.Collections.Generic.IEnumerable<object[]> Variants()
        {
            foreach (var supportsFirst in new[] { true, false })
                foreach (var puddle in new[] { true, false })
                    foreach (var rotated in new[] { true, false })
                        yield return new object[] { supportsFirst, puddle, rotated };
        }

        [Theory]
        [MemberData(nameof(Variants))]
        public void Party_dodges_every_laser_and_never_leaves_the_arena(bool supportsFirst, bool puddle, bool rotated)
        {
            foreach (var fire in GrandCrossData.Fires(rotated))
                for (var slot = 0; slot < 8; slot++)
                {
                    var position = GrandCrossData.Position(slot, fire.Key, supportsFirst, puddle, rotated);
                    Assert.True(Math.Abs(GrandCrossData.SignedDistanceToLine(position, fire.Value)) >= GrandCrossData.LaserWidth / 2 + 0.7f,
                        $"位置 {slot} 在 {fire.Key:0.00} 秒的雷射範圍內");
                }

            for (var time = 6.0; time < GrandCrossData.CrossAt + 1; time += 0.05)
                for (var slot = 0; slot < 8; slot++)
                    Assert.True(GrandCrossData.InArena(GrandCrossData.Position(slot, time, supportsFirst, puddle, rotated), 0.5f),
                        $"位置 {slot} 在 {time:0.00} 秒離場地邊緣太近");
        }

        [Theory]
        [MemberData(nameof(Variants))]
        public void Each_round_resolves_with_soakers_in_towers_and_spreaders_apart(bool supportsFirst, bool puddle, bool rotated)
        {
            for (var round = 0; round < 2; round++)
            {
                var supportsMarked = round == 0 ? supportsFirst : !supportsFirst;
                var time = GrandCrossData.RoundAt[round];
                var positions = Enumerable.Range(0, 8).Select(slot => GrandCrossData.Position(slot, time, supportsFirst, puddle, rotated)).ToArray();
                var towers = GrandCrossData.Towers(!supportsMarked);
                // 每座塔恰好有一個沒被點名的人。
                foreach (var tower in towers)
                    Assert.Equal(1, Enumerable.Range(0, 8).Count(slot => GrandCrossData.IsSupport(slot) != supportsMarked
                        && Vector2.Distance(positions[slot], tower) < GrandCrossData.TowerRadius - 0.5f));
                // 被點名的人的分散圈裡沒有別人。
                foreach (var slot in Enumerable.Range(0, 8).Where(slot => GrandCrossData.IsSupport(slot) == supportsMarked))
                    for (var other = 0; other < 8; other++)
                        if (other != slot)
                            Assert.True(Vector2.Distance(positions[slot], positions[other]) > GrandCrossData.SpreadRadius + 0.8f,
                                $"第 {round + 1} 輪位置 {slot} 的分散圈會打到位置 {other}");
            }
        }

        [Theory]
        [MemberData(nameof(Variants))]
        public void Puddles_are_baited_in_the_middle_and_everyone_ends_on_a_diagonal(bool supportsFirst, bool puddle, bool rotated)
        {
            // 四批黃圈讀條的當下，被點的那一組都在場地中間。
            for (var batch = 0; batch < 4; batch++)
            {
                var supports = (batch % 2 == 0) == puddle;
                foreach (var slot in Enumerable.Range(0, 8).Where(slot => GrandCrossData.IsSupport(slot) == supports))
                    Assert.True(Vector2.Distance(GrandCrossData.Center,
                        GrandCrossData.Position(slot, GrandCrossData.PuddleCastAt[batch], supportsFirst, puddle, rotated)) < 0.1f);
            }
            // 最後的十字結算時每個人都在斜點，離兩條中線夠遠。
            for (var slot = 0; slot < 8; slot++)
                Assert.False(GrandCrossData.InCross(GrandCrossData.Position(slot, GrandCrossData.CrossAt, supportsFirst, puddle, rotated)));
        }

        [Fact]
        public void Dodge_moves_sideways_only_when_needed()
        {
            // 在線上：往旁邊移到剛好夠遠的地方。
            var moved = GrandCrossData.Dodge(GrandCrossData.At(0, 7.6), 0, true);
            Assert.Equal(GrandCrossData.LaserClearance, Math.Abs(GrandCrossData.SignedDistanceToLine(moved, 0)), 3);
            Assert.True(GrandCrossData.InArena(moved, 0.5f));
            // 本來就夠遠：不動。
            var far = GrandCrossData.At(90, 7.6);
            Assert.Equal(far, GrandCrossData.Dodge(far, 0, true));
        }

        [Fact]
        public void Times_match_the_log()
        {
            // 記錄檔（大十字讀條 133.04）：黃圈 145.19、147.21、169.38、171.39；點名 149.22、160.31；結算 154.18、165.27；十字 174.12。
            void Near(double logged, double actual) => Assert.InRange(actual, logged - 133.04 - 0.06, logged - 133.04 + 0.06);
            Near(145.19, GrandCrossData.PuddleCastAt[0]);
            Near(147.21, GrandCrossData.PuddleCastAt[1]);
            Near(169.38, GrandCrossData.PuddleCastAt[2]);
            Near(171.39, GrandCrossData.PuddleCastAt[3]);
            Near(149.22, GrandCrossData.RoundStartAt[0]);
            Near(160.31, GrandCrossData.RoundStartAt[1]);
            Near(154.18, GrandCrossData.RoundAt[0]);
            Near(165.27, GrandCrossData.RoundAt[1]);
            Near(170.14, GrandCrossData.CrossCastAt);
            Near(174.12, GrandCrossData.CrossAt);
            Near(141.13, GrandCrossData.ArenaBreaksAt);
            Near(145.06, GrandCrossData.FirstTetherAt);
        }
    }
}
