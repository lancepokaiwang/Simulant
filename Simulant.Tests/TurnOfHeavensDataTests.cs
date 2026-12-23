using Simulant.Content.U7a.Data;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>光輪召喚資料的對照測試與規則。數值搬進資料表之前已由使用者實測。</summary>
    public class TurnOfHeavensDataTests
    {
        [Fact]
        public void Values_match_the_tested_data()
        {
            Assert.Equal(6.7f, TurnOfHeavensData.CastDuration);
            Assert.Equal(0.0, TurnOfHeavensData.LineCastAt);
            Assert.Equal(7.7f, TurnOfHeavensData.LineCastDuration);
            Assert.Equal(7.98, TurnOfHeavensData.TetherAt);
            Assert.Equal(8.0, TurnOfHeavensData.LightningLineAt);
            Assert.Equal(9.7, TurnOfHeavensData.BurnoutAt, 10);
            Assert.Equal(10.1, TurnOfHeavensData.HaloCastAt, 10);
            Assert.Equal(14.0, TurnOfHeavensData.FireLineAt, 10);
            Assert.Equal(16.0, TurnOfHeavensData.KnockbackAt, 10);
            Assert.Equal(18.1, TurnOfHeavensData.HalosAt, 10);
            Assert.Equal(18.63, TurnOfHeavensData.FettersAt);
            Assert.Equal(3.96f, TurnOfHeavensData.FettersDuration);
            Assert.Equal(22.1, TurnOfHeavensData.StacksAt, 10);
            Assert.Equal(15f, TurnOfHeavensData.HaloRadius);
            Assert.Equal(15f, TurnOfHeavensData.KnockbackDistance);
            Assert.Equal(12.5f, TurnOfHeavensData.WaymarkRadius);
            Assert.Equal(5.4f, TurnOfHeavensData.LaneOffset);
            Assert.Equal(8.5f, TurnOfHeavensData.InnerWait);
            Assert.Equal(2.4f, TurnOfHeavensData.KnockbackWait);
            Assert.Equal(5f, TurnOfHeavensData.StackDistance);
            Assert.Equal(new[] { true, false, false, false, false, true, true, true }, TurnOfHeavensData.WestHalo);
            Assert.Equal(new[] { 0, 1, 3, 2, 0, 1, 2, 3 }, TurnOfHeavensData.Priority);
        }

        [Fact]
        public void Events_happen_in_order()
        {
            var times = new[]
            {
                TurnOfHeavensData.TetherAt, TurnOfHeavensData.LightningLineAt, TurnOfHeavensData.BurnoutAt,
                TurnOfHeavensData.HaloCastAt, TurnOfHeavensData.FireLineAt, TurnOfHeavensData.KnockbackAt,
                TurnOfHeavensData.HalosAt, TurnOfHeavensData.FettersAt, TurnOfHeavensData.StacksAt
            };
            Assert.Equal(times.OrderBy(time => time), times);
        }

        [Fact]
        public void The_tethered_players_stay_bound_until_the_stacks_resolve()
            => Assert.True(TurnOfHeavensData.FettersAt + TurnOfHeavensData.FettersDuration >= TurnOfHeavensData.StacksAt);

        [Fact]
        public void Half_of_the_halos_are_fire_and_they_are_next_to_each_other()
        {
            var fire = Enumerable.Range(0, 8).Where(spot => TurnOfHeavensData.WestHalo[spot]).ToArray();
            Assert.Equal(4, fire.Length);
            // 相鄰：恰好有一處從火換到雷、一處從雷換到火。
            var changes = Enumerable.Range(0, 8).Count(spot => TurnOfHeavensData.WestHalo[spot] != TurnOfHeavensData.WestHalo[(spot + 1) % 8]);
            Assert.Equal(2, changes);
        }

        [Fact]
        public void Priority_orders_supports_and_damage_dealers_without_ties()
        {
            Assert.Equal(4, TurnOfHeavensData.Priority.Take(4).Distinct().Count());
            Assert.Equal(4, TurnOfHeavensData.Priority.Skip(4).Distinct().Count());
            // 坦補：H1 > H2 > ST > MT；DPS：D4 > D3 > D2 > D1。
            Assert.True(TurnOfHeavensData.Priority[2] > TurnOfHeavensData.Priority[3]);
            Assert.True(TurnOfHeavensData.Priority[3] > TurnOfHeavensData.Priority[1]);
            Assert.True(TurnOfHeavensData.Priority[1] > TurnOfHeavensData.Priority[0]);
            Assert.True(TurnOfHeavensData.Priority[7] > TurnOfHeavensData.Priority[6]);
            Assert.True(TurnOfHeavensData.Priority[6] > TurnOfHeavensData.Priority[5]);
            Assert.True(TurnOfHeavensData.Priority[5] > TurnOfHeavensData.Priority[4]);
        }

        // 分身照記錄檔分批進場、退場（2026-12-23）：每個分身要用到的那段時間一定在場上。
        [Fact]
        public void Every_image_is_on_the_field_while_it_acts()
        {
            var turn = CyclonicBreakData.TurnOfHeavensCastAt;
            var times = TurnOfHeavensData.ImageTimes;
            Assert.Equal(6, times.Length);
            Assert.All(times, time => Assert.True(time.EnterAt < time.LeaveAt));
            void Covers(int image, double from, double to)
            {
                Assert.True(times[image].EnterAt < from, $"分身 {image} 進場太晚");
                Assert.True(times[image].LeaveAt > to, $"分身 {image} 退場太早");
            }
            Covers(0, 0, CyclonicBreakData.ImageCastDuration);
            Covers(1, turn + TurnOfHeavensData.LineCastAt, turn + TurnOfHeavensData.BurnoutAt);
            Covers(2, turn + TurnOfHeavensData.FireCastAt, turn + TurnOfHeavensData.KnockbackAt);
            Covers(3, turn + TurnOfHeavensData.TetherAt, turn + TurnOfHeavensData.StacksAt);
            Covers(4, turn + TurnOfHeavensData.TetherAt, turn + TurnOfHeavensData.StacksAt);
            Covers(5, turn, turn + TurnOfHeavensData.CastDuration);
        }

        [Fact]
        public void The_starting_groups_stand_outside_the_widened_lightning_line()
        {
            // 擴寬後的雷直線半寬 10；站位的隨機誤差半徑為 1.2。
            Assert.True(TurnOfHeavensData.WaymarkRadius - 1.2f > 10);
        }
    }
}
