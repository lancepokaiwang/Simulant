using System.Numerics;
using Simulant.Content.NecronEx.Data;
using Simulant.Simulation.Geometry;
using Xunit;

namespace Simulant.Tests
{
    public class GrandCrossFloorTests
    {
        [Fact]
        public void GroundIndicatorMatchesGrandCross()
        {
            Assert.Equal("gl_sircle_6009at", GrandCrossData.FloorOmen);
            Assert.Equal(new Vector3(60, 60, 1), GrandCrossData.FloorScale);
            Assert.Equal(9f, GrandCrossData.ArenaRadius);
            Assert.Equal(new Vector2(100, 100), GrandCrossData.Center);
        }

        // 月環命中、隊員閒走及摔落各有用途。名義邊界同時在月環和圓場內。
        [Theory]
        [InlineData(100, 100, false, true,  true,  false)]
        [InlineData(108.39, 100, false, true,  true,  false)]
        [InlineData(108.41, 100, false, true,  false, false)]
        [InlineData(100, 91, true, true, false, false)]
        [InlineData(90.71, 100, true, false, false, false)]
        [InlineData(90.69, 100, true, false, false, true)]
        [InlineData(100, 110, true, false, false, true)]
        [InlineData(107, 107, true, false, false, true)]
        [InlineData(93, 93, true, false, false, true)]
        public void Rectangular_floor_and_broken_floor_have_distinct_limits(
            double x, double y, bool donutHit, bool inCircle, bool idle, bool falls)
        {
            var point = new Vector2((float)x, (float)y);
            var donut = ActionArea.Donut(GrandCrossData.ArenaRadius, GrandCrossData.DonutOuterRadius);

            Assert.Equal(new Vector2(100, 100), GrandCrossData.Center);
            Assert.False(ArenaData.HasFallen(point));
            Assert.Equal(donutHit, donut.Contains(point, GrandCrossData.Center, 0));
            Assert.Equal(inCircle, GrandCrossData.InArena(point));
            Assert.Equal(idle, GrandCrossData.InArena(point, ArenaData.IdleEdgeMargin));
            Assert.Equal(falls, !GrandCrossData.InArena(point, -ArenaData.FallTolerance));
        }

        // 完整時間表，未扣跳段時間。第二輪沿用第一輪的間隔。
        [Theory]
        [InlineData(false, 140.01, 141.13, 186.76)]
        [InlineData(true, 604.03, 605.15, 650.78)]
        public void Donut_resolves_before_break_and_restoration_precedes_neutron_damage(
            bool second, double donut, double broken, double restored)
        {
            var cross = second ? NecronSchedule.GrandCross2 : NecronSchedule.GrandCross;
            var neutron = second ? NecronSchedule.Neutron2 : NecronSchedule.Neutron1;
            Assert.Equal(donut, cross + GrandCrossData.CastEffectAt, 6);
            Assert.Equal(broken, cross + GrandCrossData.ArenaBreaksAt, 6);
            Assert.Equal(restored, neutron + NeutronData.ArenaRestoresAt, 6);
            Assert.True(cross + GrandCrossData.CrossAt < restored);
            Assert.True(restored < neutron + NeutronData.RaidwideAt);
        }
    }
}
