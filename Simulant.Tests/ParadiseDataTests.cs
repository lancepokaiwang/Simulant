using Simulant.Content.U7a.Data;
using System;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// P5-2 復樂園：去危險側塔的那一組在首塔判定前站哪裡（繁中服分支新增）。
    /// 角度以首塔方向為 0、正值是安全側；塔離場中 7 米，安全側的塔在 120°。
    /// </summary>
    public class ParadiseDataTests
    {
        private static double Distance((double Degrees, float Radius) a, (double Degrees, float Radius) b)
        {
            var delta = (a.Degrees - b.Degrees) * Math.PI / 180;
            return Math.Sqrt(a.Radius * a.Radius + b.Radius * b.Radius - 2 * a.Radius * b.Radius * Math.Cos(delta));
        }

        [Fact]
        public void Original_wait_is_between_the_first_and_the_safe_tower()
            => Assert.Equal((60d, 8f), ParadiseData.DangerPairWait(false));

        [Fact]
        public void Guide_wait_stands_inside_the_safe_tower()
        {
            // 〔攻略〕ぬけまる P5 第 5、6 頁：DPS 四人先一起站進安全側的塔，首塔判定後近戰再換到危險側。
            var wait = ParadiseData.DangerPairWait(true);
            Assert.True(Distance(wait, (ParadiseData.SafeTowerDegrees, ParadiseData.TowerDistance)) < 1.0);
        }

        [Fact]
        public void Guide_wait_is_not_closer_to_the_boss_than_the_original()
        {
            // 闇先時 ST 在王腳下接近圓；〔攻略〕「略靠外躲 ST 圓」，所以等待點不比原作者的更靠近場中。
            Assert.True(ParadiseData.DangerPairWait(true).Radius >= ParadiseData.TowerDistance);
        }
    }
}
