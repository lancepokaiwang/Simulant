using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P1 時間表的對照測試。數值在搬進 P1Schedule 之前就已經由使用者實測過；
    /// 這裡把它們固定住，之後有人改動數值時必須同時改這裡，等於強迫確認一次。
    /// </summary>
    public class P1ScheduleTests
    {
        [Fact]
        public void Values_match_the_tested_schedule()
        {
            Assert.Equal(7.43, P1Schedule.OpeningCastAt);
            Assert.Equal(31.11, P1Schedule.UtopianSkyAt);
            Assert.Equal(48.9, P1Schedule.ImageCyclonicAt);
            Assert.Equal(80.27, P1Schedule.BossReturnsAt);
            Assert.Equal(81.52, P1Schedule.FirstGloryAt);
            Assert.Equal(93.05, P1Schedule.FallOfFaithAt);
            Assert.Equal(116.96, P1Schedule.SecondGloryAt);
            Assert.Equal(125.48, P1Schedule.LastTankbusterAt);
            Assert.Equal(151.12, P1Schedule.EnrageAt);
            Assert.Equal(5f, P1Schedule.GloryCast);
            Assert.Equal(9.7f, P1Schedule.EnrageCast);
            Assert.Equal(158, P1Schedule.DefaultKillTime);
            Assert.Equal(new[] { 0.29, 3.32, 6.36, 26.85, 29.87, 81.42, 123.92, 132.87, 146.02, 149.04 }, P1Schedule.AutoAttacks);
        }

        [Fact]
        public void MovementAfterChargeEndsBeforeSecondGlory()
        {
            Assert.Equal(new[] { 28.45, 132.95 }, P1Schedule.ReturnToCenterAt);
            var windows = P1Schedule.MovableWindows;
            Assert.Equal(3, windows.Length);
            Assert.Equal((26.85, P1Schedule.ReturnToCenterAt[0]), windows[0]);
            Assert.InRange(windows[1].Start, 105.866, 105.937);
            Assert.Equal(P1Schedule.SecondGloryAt, windows[1].End);
            Assert.Equal((146.02, P1Schedule.EnrageAt), windows[2]);
        }

        [Fact]
        public void MovableWindowsAreOrderedWithoutOverlap()
        {
            double previousEnd = 0;
            foreach (var window in P1Schedule.MovableWindows)
            {
                Assert.True(window.Start > previousEnd);
                Assert.True(window.End > window.Start);
                previousEnd = window.End;
            }
        }

        [Fact]
        public void Phases_are_in_chronological_order()
        {
            var phases = new[]
            {
                P1Schedule.OpeningCastAt, P1Schedule.UtopianSkyAt, P1Schedule.ImageCyclonicAt, P1Schedule.BossReturnsAt,
                P1Schedule.FirstGloryAt, P1Schedule.FallOfFaithAt, P1Schedule.SecondGloryAt, P1Schedule.LastTankbusterAt,
                P1Schedule.EnrageAt
            };
            Assert.Equal(phases.OrderBy(time => time), phases);
        }

        [Fact]
        public void Auto_attacks_are_in_order_and_stop_before_the_enrage_resolves()
        {
            Assert.Equal(P1Schedule.AutoAttacks.OrderBy(time => time), P1Schedule.AutoAttacks);
            Assert.True(P1Schedule.AutoAttacks.Last() < P1Schedule.EnrageAt + P1Schedule.EnrageCast);
        }

        [Fact]
        public void The_default_kill_time_falls_inside_the_enrage_cast()
        {
            Assert.InRange(P1Schedule.DefaultKillTime, P1Schedule.EnrageAt, P1Schedule.EnrageAt + P1Schedule.EnrageCast);
        }
    }
}
