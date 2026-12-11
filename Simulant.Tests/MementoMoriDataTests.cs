using Simulant.Content.NecronEx.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class MementoMoriDataTests
    {
        public static IEnumerable<object[]> Cases()
        {
            foreach (var east in new[] { true, false })
                foreach (var row in MementoMoriData.OddRows)
                    yield return new object[] { east, row };
        }

        private static Vector2[] Positions(bool east, int row)
            => Enumerable.Range(0, 8).Select(slot => MementoMoriData.SpreadPosition(slot, east, row)).ToArray();

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(MementoMoriData.CastShown < MementoMoriData.TailAt);
            Assert.True(MementoMoriData.TailAt < MementoMoriData.SpreadCastAt);
            Assert.True(MementoMoriData.LinesCastAt + MementoMoriData.LinesCastShown < MementoMoriData.LinesAt);
            Assert.True(MementoMoriData.LinesAt < MementoMoriData.SpreadAt);
            // 紫色區域在辣尾之後出現，大圈結算後才消失。
            Assert.True(MementoMoriData.TailAt < MementoMoriData.ZoneAppearsAt);
            Assert.True(MementoMoriData.SpreadAt < MementoMoriData.ZoneEndsAt);
        }

        [Fact]
        public void Rows_are_as_wide_as_the_lines_and_cover_the_arena()
        {
            for (var i = 1; i < MementoMoriData.RowY.Length; i++)
                Assert.Equal(MementoMoriData.LineWidth, MementoMoriData.RowY[i] - MementoMoriData.RowY[i - 1]);
            Assert.Equal(ArenaData.MinY, MementoMoriData.RowY[0] - MementoMoriData.LineWidth / 2);
            Assert.Equal(ArenaData.MaxY, MementoMoriData.RowY[4] + MementoMoriData.LineWidth / 2);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Four_hands_face_the_four_line_side_and_one_faces_away(bool east, int row)
        {
            var facing = Enumerable.Range(0, 5).Select(r => MementoMoriData.FacesEast(east, row, r)).ToArray();
            Assert.Equal(4, facing.Count(f => f == east));
            Assert.Equal(!east, facing[row]);
            // 記錄檔：朝東的觸手在 X 103，朝西的在 X 97。
            for (var r = 0; r < 5; r++)
                Assert.Equal(facing[r] ? 103 : 97, MementoMoriData.HandPosition(east, row, r).X);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Tanks_go_to_the_four_line_side_and_everyone_else_to_the_other(bool east, int row)
        {
            var positions = Positions(east, row);
            for (var slot = 0; slot < 8; slot++)
                Assert.Equal(slot < 2 ? east : !east, positions[slot].X > 100);
            // 坦克站在反向觸手那一排。
            Assert.Equal(MementoMoriData.RowY[row], positions[0].Y);
            Assert.Equal(MementoMoriData.RowY[row], positions[1].Y);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Each_pair_has_the_even_slot_to_the_west(bool east, int row)
        {
            var positions = Positions(east, row);
            for (var slot = 0; slot < 8; slot += 2)
                Assert.True(positions[slot].X < positions[slot + 1].X);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Nobody_overlaps_anyone_elses_circle(bool east, int row)
        {
            var positions = Positions(east, row);
            // 兩人的隨機取點半徑都要算進去。
            var required = MementoMoriData.SpreadRadius + 2 * MementoMoriData.SpotRadius + 0.1f;
            for (var a = 0; a < 8; a++)
                for (var b = a + 1; b < 8; b++)
                    Assert.True(Vector2.Distance(positions[a], positions[b]) > required,
                        $"位置 {a} 與 {b} 相距 {Vector2.Distance(positions[a], positions[b]):0.00}，會重疊");
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Nobody_stands_in_a_line_or_in_the_middle_strip(bool east, int row)
        {
            var positions = Positions(east, row);
            for (var slot = 0; slot < 8; slot++)
            {
                Assert.False(MementoMoriData.InStrip(positions[slot]));
                foreach (var offset in new[] { new Vector2(0, -1), new Vector2(0, 1) })
                {
                    var edge = positions[slot] + offset * MementoMoriData.SpotRadius;
                    for (var r = 0; r < 5; r++)
                        Assert.False(MementoMoriData.InLine(east, row, r, edge), $"位置 {slot} 的站位 {edge} 在第 {r + 1} 排的直線裡");
                }
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Positions_stay_inside_the_arena(bool east, int row)
        {
            foreach (var position in Positions(east, row))
                Assert.True(ArenaData.Contains(position, MementoMoriData.SpotRadius + 0.2f), $"站位 {position} 太靠近場地邊緣");
            for (var slot = 0; slot < 8; slot++)
            {
                var staging = MementoMoriData.StagingPosition(slot, east);
                Assert.True(ArenaData.Contains(staging, MementoMoriData.SpotRadius + 0.2f));
                Assert.False(MementoMoriData.InStrip(staging));
                // 預備站位和最後的站位在同一側。
                Assert.Equal(staging.X, MementoMoriData.SpreadPosition(slot, east, row).X);
            }
        }

        [Fact]
        public void Positions_match_the_log_for_the_east_four_line_second_row_case()
        {
            // 記錄檔 17:47:02：東側四條、反向觸手在第 2 排。暗騎 (106.7, 96.1)、戰士 (116.5, 91.8)、白魔 (82.6, 101.7)、
            // 學者 (93.3, 103.5)、武士 (83.2, 86.0)、毒蛇 (93.5, 86.4)、舞者 (82.5, 114.5)、繪靈 (93.4, 114.3)。
            var log = new[]
            {
                new Vector2(106.7f, 96.1f), new Vector2(116.5f, 91.8f), new Vector2(82.6f, 101.7f), new Vector2(93.3f, 103.5f),
                new Vector2(83.2f, 86.0f), new Vector2(93.5f, 86.4f), new Vector2(82.5f, 114.5f), new Vector2(93.4f, 114.3f)
            };
            var positions = Positions(true, 1);
            for (var slot = 0; slot < 8; slot++)
                Assert.True(Vector2.Distance(log[slot], positions[slot]) < 2.5f,
                    $"位置 {slot}：記錄檔 {log[slot]}，模擬 {positions[slot]}");
        }

        [Fact]
        public void Rejects_rows_the_odd_hand_never_uses()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MementoMoriData.SpreadPosition(0, true, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => MementoMoriData.SpreadPosition(0, true, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => MementoMoriData.SpreadPosition(8, true, 2));
        }
    }
}
