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

        // 繁中服分支（2026-12-18）：安全側那一組（預設 D3、D4）首塔判定前的站位。
        // 第一翼扇形 225° 對準一仇（預定站首塔對面 180°），往安全側只延伸 45°，邊緣在 135°。

        [Fact]
        public void First_cleave_safe_edge_is_45_degrees_from_the_tank()
            => Assert.Equal(135d, ParadiseData.FirstCleaveSafeEdgeDegrees, 6);

        [Fact]
        public void Safe_pair_leaves_room_for_the_tank_standing_off_by_16_degrees()
        {
            // 〔記錄檔〕使用者 2026-12-18 的外掛日誌：MT 自認站在首塔正對面，實際偏 14.3°～16.4°（約 1.8 米），
            // 原作者的 124° 讓 D3、D4 被扇形打死；116° 的 D1、D2 四次都沒事。替身在誤差圓裡隨機站，最差情況也要躲得開。
            var wait = ParadiseData.SafePairWait;
            var spread = Math.Asin(ParadiseData.WaitTolerance / wait.Radius) * 180 / Math.PI;
            var margin = ParadiseData.FirstCleaveSafeEdgeDegrees - wait.Degrees - spread;
            Assert.True(margin > 16.4, $"最差邊距只有 {margin}°");
        }

        [Fact]
        public void Safe_pair_stays_inside_the_safe_tower()
        {
            // 塔的半徑取不到；原作者讓這一組後來在 136°、7 米踩同一座塔，等待點加上誤差要比那裡更靠近塔中心。
            var tower = (ParadiseData.SafeTowerDegrees, ParadiseData.TowerDistance);
            Assert.True(Distance(ParadiseData.SafePairWait, tower) + ParadiseData.WaitTolerance <= Distance((136d, 7f), tower));
        }

        [Fact]
        public void Safe_pair_is_not_closer_to_the_near_tether_tank_than_the_original()
        {
            // 闇先時 ST 在王腳下引導近連線（原作者 FirstRolePosition：安全側 60°、1.6 米）。新站位不能比原作者的（124°、7 米）更靠近 ST。
            var nearTank = (60d, 1.6f);
            Assert.True(Distance(ParadiseData.SafePairWait, nearTank) >= Distance((124d, 7f), nearTank));
        }
    }
}
