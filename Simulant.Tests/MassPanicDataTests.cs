using Simulant.Content.NecronEx.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class MassPanicDataTests
    {
        public static IEnumerable<object[]> Patterns()
        {
            foreach (var east in new[] { true, false })
                foreach (var row in MementoMoriData.OddRows)
                    yield return new object[] { east, row };
        }

        private static PanicLeg[][] AllLegs(bool? east, int row)
            => Enumerable.Range(0, 8).Select(slot => MassPanicData.Legs(slot, east, row)).ToArray();

        [Fact]
        public void Towers_match_the_guide_layout()
        {
            Assert.Equal(10, MassPanicData.Towers.Length);
            // 槽位連續，由北到南、同一排先西後東。
            Assert.Equal(Enumerable.Range(0x1A, 10).Select(value => (uint)value), MassPanicData.Towers.Select(tower => tower.MapSlot));
            // 中間兩座四人；兩側由北到南 3-2-2-3。
            Assert.Equal(new[] { 4, 4 }, MassPanicData.Towers.Where(tower => tower.Position.X == 100).Select(tower => tower.Required));
            foreach (var west in new[] { true, false })
                Assert.Equal(new[] { 3, 2, 2, 3 }, MassPanicData.Towers.Where(tower => west ? tower.Position.X < 100 : tower.Position.X > 100)
                    .OrderBy(tower => tower.Position.Y).Select(tower => tower.Required));
            // 塔彼此不重疊，都在場地內。
            for (var a = 0; a < 10; a++)
            {
                Assert.True(ArenaData.Contains(MassPanicData.Towers[a].Position, MassPanicData.TowerRadius - 0.1f));
                for (var b = a + 1; b < 10; b++)
                    Assert.True(Vector2.Distance(MassPanicData.Towers[a].Position, MassPanicData.Towers[b].Position) >= 2 * MassPanicData.TowerRadius);
            }
        }

        [Fact]
        public void Count_values_match_the_log()
        {
            Assert.Equal(new ushort[] { 0x0002, 0x0020, 0x0080, 0x0200, 0x0800 }, Enumerable.Range(0, 5).Select(MassPanicData.CountValue));
        }

        [Fact]
        public void Times_match_the_log()
        {
            // 記錄檔（群體恐慌讀條 442.05）：辣尾 453.14、直線 459.40、紫色區域 454.26 到 464.23、青藍衝擊 464.99 與 469.10。
            // 用範圍比較，避免剛好落在四捨五入邊界。
            void Near(double logged, double actual) => Assert.InRange(actual, logged - 442.05 - 0.06, logged - 442.05 + 0.06);
            Near(453.14, MassPanicData.TailAt);
            Near(459.40, MassPanicData.LinesAt);
            Near(454.26, MassPanicData.ZoneFrom);
            Near(464.23, MassPanicData.ZoneTo);
            Near(464.99, MassPanicData.FirstConeAt);
            Near(469.10, MassPanicData.SecondConeAt);
            Assert.Equal(NecronSchedule.MementoMori2 - NecronSchedule.MassPanic1, MassPanicData.MementoCastAt, 2);
            Assert.Equal(NecronSchedule.BlueShockwave3 - NecronSchedule.MassPanic1, MassPanicData.ShockwaveCastAt, 2);
        }

        [Theory]
        [MemberData(nameof(Patterns))]
        public void Every_tower_gets_exactly_the_people_it_needs(bool east, int row)
        {
            var legs = AllLegs(east, row);
            for (var tower = 0; tower < 10; tower++)
            {
                var assigned = Enumerable.Range(0, 8).Count(slot => legs[slot].Any(leg => leg.Tower == tower));
                Assert.Equal(MassPanicData.Towers[tower].Required, assigned);
            }
            // 坦克只踩兩輪，其他人踩四輪。
            Assert.Equal(new[] { 2, 2, 4, 4, 4, 4, 4, 4 }, legs.Select(list => list.Length));
        }

        [Fact]
        public void Assignments_match_the_logged_clear()
        {
            var legs = AllLegs(null, 0);
            int[] Group(int tower) => Enumerable.Range(0, 8).Where(slot => legs[slot].Any(leg => leg.Tower == tower)).ToArray();
            Assert.Equal(new[] { 0, 1, 4, 5 }, Group(MassPanicData.MiddleNorth));
            Assert.Equal(new[] { 2, 3, 6, 7 }, Group(MassPanicData.MiddleSouth));
            Assert.Equal(new[] { 0, 2 }, Group(MassPanicData.WestLower));
            Assert.Equal(new[] { 6, 7 }, Group(MassPanicData.WestUpper));
            Assert.Equal(new[] { 4, 5 }, Group(MassPanicData.EastUpper));
            Assert.Equal(new[] { 1, 3 }, Group(MassPanicData.EastLower));
            Assert.Equal(new[] { 2, 6, 7 }, Group(MassPanicData.SouthWest));
            Assert.Equal(new[] { 3, 4, 5 }, Group(MassPanicData.NorthEast));
            Assert.Equal(new[] { 2, 6, 7 }, Group(MassPanicData.SouthEast));
            Assert.Equal(new[] { 3, 4, 5 }, Group(MassPanicData.NorthWest));
        }

        [Theory]
        [MemberData(nameof(Patterns))]
        public void Waiting_spots_are_outside_every_tower_and_inside_the_arena(bool east, int row)
        {
            var legs = AllLegs(east, row);
            for (var slot = 0; slot < 8; slot++)
                foreach (var leg in legs[slot].Skip(1))
                {
                    Assert.True(ArenaData.Contains(leg.Wait, 0.8f), $"位置 {slot} 的等待點 {leg.Wait} 太靠近場地邊緣");
                    for (var tower = 0; tower < 10; tower++)
                        Assert.True(Vector2.Distance(leg.Wait, MassPanicData.Towers[tower].Position) > MassPanicData.TowerRadius + MassPanicData.SpotRadius + 0.4f,
                            $"位置 {slot} 的等待點 {leg.Wait} 在塔 {tower} 裡");
                    // 等待點離自己要踩的塔不遠，可以馬上進去。
                    Assert.True(Vector2.Distance(leg.Wait, MassPanicData.Towers[leg.Tower].Position) < 6.5f);
                }
        }

        [Fact]
        public void Standing_spots_are_inside_their_tower_and_do_not_coincide()
        {
            for (var tower = 0; tower < 10; tower++)
            {
                var spots = Enumerable.Range(0, 8).Select(slot => MassPanicData.TowerSpot(tower, slot)).ToArray();
                foreach (var spot in spots)
                    Assert.True(Vector2.Distance(spot, MassPanicData.Towers[tower].Position) + MassPanicData.SpotRadius < MassPanicData.TowerRadius - 0.1f);
                Assert.Equal(8, spots.Distinct().Count());
            }
        }

        [Theory]
        [MemberData(nameof(Patterns))]
        public void Nobody_waits_in_the_middle_strip_while_the_tail_or_the_zone_is_there(bool east, int row)
        {
            var legs = AllLegs(east, row);
            for (var slot = 0; slot < 8; slot++)
            {
                // 第二輪與第三輪的等待點、躲直線的位置都在場中直條之外（辣尾與紫色區域都是 X 94 到 106）。
                foreach (var leg in legs[slot].Skip(1).Take(2))
                {
                    Assert.False(MementoMoriData.InStrip(leg.Wait), $"位置 {slot} 的等待點 {leg.Wait} 在場中直條裡");
                    if (leg.Hold.HasValue)
                        Assert.False(MementoMoriData.InStrip(leg.Hold.Value));
                }
                // 第四輪要橫越場地中間，必須等紫色區域消失。
                if (legs[slot].Length == 4)
                    Assert.True(legs[slot][3].DepartAt > MassPanicData.ZoneTo);
                Assert.False(MementoMoriData.InStrip(MassPanicData.TankRest(slot < 2 ? slot : 0, east, row)));
            }
            // 第二輪最早在辣尾結算前一點點才進塔（那時第一輪的魔法受傷加重也快結束了）。
            Assert.All(legs.SelectMany(list => list.Skip(1).Take(1)), leg => Assert.True(leg.EnterAt < MassPanicData.TailAt));
        }

        [Theory]
        [MemberData(nameof(Patterns))]
        public void Everyone_is_clear_of_the_five_lines(bool east, int row)
        {
            var legs = AllLegs(east, row);
            bool InAnyLine(Vector2 position)
                => Enumerable.Range(0, 5).Any(index => MementoMoriData.InLine(east, row, index, position));

            for (var slot = 0; slot < 8; slot++)
            {
                // 直線結算時每個人待的位置：坦克在休息位置；其他人在第三輪的 Hold（有的話）或等待點。
                var position = slot < 2
                    ? MassPanicData.TankRest(slot, east, row)
                    : legs[slot][2].Hold ?? legs[slot][2].Wait;
                foreach (var offset in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                    Assert.False(InAnyLine(position + offset * (MassPanicData.SpotRadius + 0.3f)), $"位置 {slot} 在直線結算時站的 {position} 會被打到");
                if (slot >= 2 && legs[slot][2].Hold.HasValue)
                    Assert.True(legs[slot][2].DepartAt > MassPanicData.LinesAt);
            }
        }

        [Theory]
        [MemberData(nameof(Patterns))]
        public void Tower_groups_stay_out_of_both_tank_buster_cones(bool east, int row)
        {
            var legs = AllLegs(east, row);
            foreach (var slot in new[] { 2, 6, 7 })
            {
                // 西邊那組：第一段時站在西南的塔裡，第二段時站在東南的塔裡。
                Assert.False(MassPanicData.InCone(BlueShockwaveData.FirstTankSpot, Jitter(MassPanicData.TowerSpot(MassPanicData.SouthWest, slot), -1)));
                Assert.False(MassPanicData.InCone(BlueShockwaveData.SecondTankSpot, Jitter(MassPanicData.TowerSpot(MassPanicData.SouthEast, slot), 1)));
                Assert.False(MassPanicData.InCone(BlueShockwaveData.SecondTankSpot, legs[slot][3].Wait));
            }
            foreach (var slot in new[] { 3, 4, 5 })
            {
                // 東邊那組：第一段時站在東北的塔裡，結算後才往西北走；第二段時在西北的塔或它的等待點。
                Assert.False(MassPanicData.InCone(BlueShockwaveData.FirstTankSpot, MassPanicData.TowerSpot(MassPanicData.NorthEast, slot)));
                Assert.True(legs[slot][3].DepartAt > MassPanicData.FirstConeAt);
                Assert.False(MassPanicData.InCone(BlueShockwaveData.SecondTankSpot, MassPanicData.TowerSpot(MassPanicData.NorthWest, slot)));
                Assert.False(MassPanicData.InCone(BlueShockwaveData.SecondTankSpot, legs[slot][3].Wait));
            }
        }

        private static Vector2 Jitter(Vector2 position, float outward) => position + new Vector2(outward * MassPanicData.SpotRadius, 0);

        [Fact]
        public void Without_memento_mori_nobody_hides()
        {
            foreach (var list in AllLegs(null, 0))
                Assert.All(list.Take(3), leg => Assert.Null(leg.Hold));
        }

        [Fact]
        public void Schedule_leaves_room_before_the_deadline()
        {
            // 第四輪：出發後走到塔、等魔法受傷加重結束（第三輪最晚約在直線結算後 4 秒踩掉），都要早於時限。
            foreach (var slot in new[] { 2, 3, 4, 5, 6, 7 })
            {
                var last = MassPanicData.Legs(slot, true, 2)[3];
                Assert.True(last.DepartAt + 3.5 < MassPanicData.Deadline);
            }
            Assert.True(MassPanicData.Deadline < MassPanicData.BurstAt);
        }
    }
}
