using Simulant.Content.U7a.Data;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P3-1 時間壓縮·絕的沙漏鐳射引導角度（繁中服分支新增，2026-12-14）。
    /// 角度是「沙漏 → 引導者」的方向和「場中心 → 沙漏」（場外方向）的夾角。
    /// 數值例子取自使用者 2026-12-14 15:25 那一場的日誌：西邊沙漏 (90.5, 100)、MT (90.74, 98.21)、ST (93.83, 93.92)。
    /// </summary>
    public class RelativityLaserDataTests
    {
        [Theory]
        [InlineData(60)]    // 原本的規則會報「過於偏向場外」，其實是安全的站法（假隊員也站 60°）
        [InlineData(67.5)]  // BossMod 的引導點
        [InlineData(80)]
        [InlineData(40)]
        [InlineData(95)]
        public void SafeAnglesAreNotReported(double angle)
        {
            Assert.Equal(LaserBaitAngle.Ok, RelativityLaserData.Classify(angle));
            Assert.Null(RelativityLaserData.RuleText(angle, firstWave: true));
        }

        [Fact]
        public void AlmostTangentialBaitIsReportedOnTheFirstWave()
        {
            Assert.Equal(LaserBaitAngle.TooTangential, RelativityLaserData.Classify(97.6));
            var text = RelativityLaserData.RuleText(97.6, firstWave: true);
            Assert.Contains("98°", text);
            Assert.Contains("67.5°", text);
        }

        /// <summary>
        /// 第二、三組鐳射時其他人在場中央（Between 的半徑 1／−1），另一位引導者在 90° 外的沙漏，
        /// 要超過約 124° 才掃得到；太貼切線在這兩組不會打到人，不提醒。
        /// </summary>
        [Fact]
        public void AlmostTangentialBaitIsNotReportedOnLaterWaves()
            => Assert.Null(RelativityLaserData.RuleText(97.6, firstWave: false));

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void BaitTooFarOutwardIsReported(bool firstWave)
        {
            Assert.Equal(LaserBaitAngle.TooOutward, RelativityLaserData.Classify(30));
            var text = RelativityLaserData.RuleText(30, firstWave);
            Assert.Contains("30°", text);
            Assert.Contains("67.5°", text);
        }

        [Fact]
        public void DistanceFromCenterLineMatchesTheLoggedDeath()
        {
            var hourglass = new Vector2(90.5f, 100f);
            var heading = Utils.Maths.HeadingTo(hourglass, new Vector2(90.74f, 98.21f));
            var distance = RelativityLaserData.DistanceFromCenterLine(hourglass, heading, new Vector2(93.83f, 93.92f));
            Assert.InRange(distance, 2.485, 2.5);
        }

        [Fact]
        public void FailureDetailNamesTheAngleAndHowCloseEachVictimWas()
        {
            var detail = RelativityLaserData.FailureDetail("MT", 97.6, new[] { ("ST", 2.493) });
            Assert.Contains("MT", detail);
            Assert.Contains("98°", detail);
            Assert.Contains("67.5°", detail);
            Assert.Contains("ST 離鐳射中線 2.49 碼", detail);
        }
    }
}
