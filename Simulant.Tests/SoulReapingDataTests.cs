using Simulant.Content.NecronEx.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class SoulReapingDataTests
    {
        public static IEnumerable<object[]> Cases()
        {
            foreach (var wings in new[] { true, false })
                foreach (var four in new[] { true, false })
                    yield return new object[] { wings, four };
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(SoulReapingData.MarkerAt < SoulReapingData.CastEffectAt);
            Assert.True(SoulReapingData.CastEffectAt < SoulReapingData.WaveCastAt);
            Assert.True(SoulReapingData.WaveEffectAt < SoulReapingData.StoredCastAt);
            Assert.True(SoulReapingData.StoredCastAt + SoulReapingData.StoredCastShown < SoulReapingData.StoredAt);
            Assert.True(SoulReapingData.StoredAt < SoulReapingData.WavesAt);
        }

        [Theory]
        [InlineData(false, 2, 4)]
        [InlineData(true, 4, 2)]
        public void Groups_cover_everyone_exactly_once(bool four, int groupCount, int size)
        {
            var groups = SoulReapingData.Groups(four);
            Assert.Equal(groupCount, groups.Length);
            Assert.All(groups, group => Assert.Equal(size, group.Length));
            Assert.Equal(Enumerable.Range(0, 8), groups.SelectMany(group => group).OrderBy(slot => slot));
            for (var slot = 0; slot < 8; slot++)
                Assert.Contains(slot, groups[SoulReapingData.GroupOf(slot, four)]);
        }

        [Fact]
        public void Pairs_match_the_log_and_the_guide()
        {
            // MT＋D1、H1＋D3、ST＋D2、H2＋D4
            Assert.Equal(SoulReapingData.GroupOf(0, true), SoulReapingData.GroupOf(4, true));
            Assert.Equal(SoulReapingData.GroupOf(2, true), SoulReapingData.GroupOf(6, true));
            Assert.Equal(SoulReapingData.GroupOf(1, true), SoulReapingData.GroupOf(5, true));
            Assert.Equal(SoulReapingData.GroupOf(3, true), SoulReapingData.GroupOf(7, true));
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Stack_positions_dodge_the_stored_attack_and_stay_in_the_arena(bool wings, bool four)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var position = SoulReapingData.Position(slot, wings, four);
                foreach (var offset in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                {
                    var edge = position + offset * (SoulReapingData.SpotRadius + 0.2f);
                    Assert.False(SoulReapingData.InStored(wings, edge), $"位置 {slot} 的站位 {edge} 在儲存技能的範圍內");
                    Assert.True(ArenaData.Contains(edge, 0.5f), $"位置 {slot} 的站位 {edge} 太靠近場地邊緣");
                }
            }
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public void Cones_aimed_at_one_group_never_reach_another(bool wings, bool four)
        {
            var groups = SoulReapingData.Groups(four);
            // 被瞄準的人和別組的人各自在取點半徑內偏移時，夾角仍要大於半角。取點半徑換算成的角度依各組離首領的距離而定。
            double Jitter(Vector2 position)
                => Math.Asin(SoulReapingData.SpotRadius / Vector2.Distance(position, SoulReapingData.TailOrigin)) * 180 / Math.PI;
            for (var a = 0; a < groups.Length; a++)
                for (var b = a + 1; b < groups.Length; b++)
                {
                    var first = SoulReapingData.GroupPosition(wings, four, a);
                    var second = SoulReapingData.GroupPosition(wings, four, b);
                    var difference = Math.Abs(SoulReapingData.BearingFromBoss(first) - SoulReapingData.BearingFromBoss(second));
                    var margin = SoulReapingData.ConeAngle / 2 + Jitter(first) + Jitter(second);
                    Assert.True(difference > margin, $"第 {a} 組與第 {b} 組從首領看只差 {difference:0.0} 度（需要 {margin:0.0}）");
                }
        }

        [Fact]
        public void Wings_positions_are_in_the_middle_and_tail_positions_on_the_sides()
        {
            foreach (var four in new[] { true, false })
                for (var slot = 0; slot < 8; slot++)
                {
                    Assert.InRange(SoulReapingData.Position(slot, true, four).X, 94, 106);
                    var side = SoulReapingData.Position(slot, false, four).X;
                    Assert.True(side < 94 || side > 106);
                }
        }

        [Theory]
        [InlineData((int)SoulKind.Circle, false)]
        [InlineData((int)SoulKind.Circle, true)]
        [InlineData((int)SoulKind.Donut, false)]
        [InlineData((int)SoulKind.Donut, true)]
        [InlineData((int)SoulKind.Wings, false)]
        [InlineData((int)SoulKind.Wings, true)]
        [InlineData((int)SoulKind.Tail, false)]
        [InlineData((int)SoulKind.Tail, true)]
        public void Positions_for_every_stored_skill_are_outside_its_area(int kindValue, bool four)
        {
            var kind = (SoulKind)kindValue;
            for (var slot = 0; slot < 8; slot++)
            {
                var position = SoulReapingData.Position(slot, kind, four);
                foreach (var offset in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
                {
                    var edge = position + offset * (SoulReapingData.SpotRadius + 0.2f);
                    Assert.False(SoulReapingData.InStored(kind, edge), $"位置 {slot} 的站位 {edge} 在{SoulReapingData.Describe(kind)}的範圍內");
                }
            }
        }

        [Fact]
        public void Inside_and_outside_positions_each_dodge_two_skills()
        {
            // 內側同時躲開月環與兩翼，外側同時躲開鋼鐵與辣尾，所以只需要兩組位置。
            Assert.True(SoulReapingData.StandsInside(SoulKind.Donut));
            Assert.True(SoulReapingData.StandsInside(SoulKind.Wings));
            Assert.False(SoulReapingData.StandsInside(SoulKind.Circle));
            Assert.False(SoulReapingData.StandsInside(SoulKind.Tail));
        }

        [Fact]
        public void Markers_are_distinct()
        {
            var markers = new[] { SoulKind.Circle, SoulKind.Donut, SoulKind.Wings, SoulKind.Tail }.Select(SoulReapingData.Marker).ToArray();
            Assert.Equal(new uint[] { 0x25C, 0x25D, 0x25E, 0x25F }, markers);
        }

        [Fact]
        public void Mt_group_stands_west_of_the_st_group()
        {
            foreach (var wings in new[] { true, false })
                foreach (var four in new[] { true, false })
                    Assert.True(SoulReapingData.Position(0, wings, four).X < SoulReapingData.Position(1, wings, four).X);
        }
    }
}
