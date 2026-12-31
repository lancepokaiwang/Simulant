using Simulant.Content.M10S.Data;
using Simulant.Content.M11S.Data;
using Simulant.Content.M12S.Data;
using Simulant.Content.M9S.Data;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class HeavyweightPresentationTests
    {
        [Fact]
        public void BrothersHaveDialogueAfterTheFirstThreeMinutes()
        {
            var lines = M10SSchedule.Dialogue;
            // 每一句都有；3、9、22 說兩次，28 說三次〔實戰影片〕。
            Assert.Equal(Enumerable.Range(0, 33), lines.Select(line => (int)line.Row).Distinct().OrderBy(row => row));
            Assert.Equal(new[] { 3, 9, 22, 28, 28 }, lines.GroupBy(line => (int)line.Row).SelectMany(group => Enumerable.Repeat(group.Key, group.Count() - 1)).OrderBy(row => row));
            Assert.Equal(lines.OrderBy(line => line.At).Select(line => line.At), lines.Select(line => line.At));
            Assert.All(lines, line => Assert.InRange(line.At, 0, M10SSchedule.BattleEnd));
            Assert.True(lines.Last().At > M10SSchedule.SectionStarts.Last());
            Assert.Equal(new uint[] { 0, 2, 4, 5, 8, 10, 13, 18, 21, 23 },
                lines.Where(line => line.Commentator).Select(line => line.Row).OrderBy(row => row));
        }

        /// <summary>打到人會附加的減益：招式要有首領傷害的紀錄（代表真的打過人），狀態是物理或魔法易傷、毒耐性降低、持續傷害。</summary>
        [Fact]
        public void Every_action_that_leaves_a_debuff_is_a_recorded_hit()
        {
            foreach (var (table, combat) in new[] { (M9SCombat.Afflictions, M9SCombat.Data), (M10SCombat.Afflictions, M10SCombat.Data), (M11SCombat.Afflictions, M11SCombat.Data), (DoorCombat.Afflictions, DoorCombat.Data) })
            {
                Assert.All(table.OnHit, item => Assert.True(combat.Hits.ContainsKey(item.Key), $"{item.Key} 沒有命中紀錄"));
                Assert.All(table.OnHit.Values, given => Assert.Contains((int)given.Status, new[] { 2940, 2941, 3935, 4149 }));
                Assert.All(table.OnHit.Values, given => Assert.InRange(given.Seconds, 0.9f, 15f));
                Assert.All(table.AlsoLethal, action => Assert.False(table.OnHit.ContainsKey(action)));
            }
        }

        [Fact]
        public void Vampire_says_every_line_once_in_order()
        {
            var lines = M9SSchedule.Dialogue;
            Assert.Equal(Enumerable.Range(0, 25), lines.Select(line => (int)line.Row).OrderBy(row => row));
            Assert.Equal(lines.OrderBy(line => line.At).Select(line => line.At), lines.Select(line => line.At));
            Assert.All(lines.Zip(lines.Skip(1), (a, b) => b.At - a.At), gap => Assert.True(gap >= 4));
        }

        [Fact]
        public void Commentary_never_overlaps_a_scripted_line()
        {
            void Check((double Since, double At)[] remarks, double[] lines)
                => Assert.All(remarks, remark =>
                {
                    Assert.True(remark.Since < remark.At);
                    Assert.All(lines, line => Assert.True(System.Math.Abs(line - remark.At) >= 4, $"評論 {remark.At} 和臺詞 {line} 重疊"));
                });
            Check(M9SSchedule.Remarks, M9SSchedule.Dialogue.Select(line => line.At).ToArray());
            Check(M10SSchedule.Remarks, M10SSchedule.Dialogue.Select(line => line.At).ToArray());
            Check(M11SSchedule.Remarks, M11SSchedule.Dialogue.Select(line => line.At).ToArray());
        }

        [Theory]
        [InlineData(0, 105, 1)]
        [InlineData(86, 105, 1)]
        [InlineData(148, 106, 0x10)]
        [InlineData(177, 108, 0x100)]
        [InlineData(531, 108, 0x100)]
        public void Brothers_arena_matches_the_section_start(double at, int weather, int save)
        {
            var stage = M10SSchedule.StageAt(at);
            Assert.Equal((weather, save), (stage.Weather, stage.Save));
        }

        [Fact]
        public void Board_tracks_use_every_slot_once()
        {
            var slots = from red in new[] { true, false } from centered in new[] { true, false } from other in new[] { true, false }
                select (int)InsaneAirData.TrackIndex(red, centered, other);
            Assert.Equal(Enumerable.Range(0x06, 8), slots.OrderBy(slot => slot));
        }

        [Fact]
        public void TyrantHasBothOpeningAnnouncementsAndAllBattleLines()
        {
            // 第 28 句在實戰影片裡沒有出現，第 16 句說兩次。
            Assert.Equal(Enumerable.Range(0, 30).Except(new[] { 28 }), M11SSchedule.Dialogue.Select(line => (int)line.Row).Distinct().OrderBy(row => row));
            Assert.Equal(2, M11SSchedule.Dialogue.Count(line => line.Row == 16));
            Assert.True(M11SSchedule.Dialogue.Single(line => line.Row == 1).Commentator);
        }

        [Theory]
        [InlineData(174, 0, 2)]
        [InlineData(180.4, 0, 2)]
        [InlineData(200, 0x1, 105)]
        [InlineData(248, 0x10, 106)]
        [InlineData(357, 0x10, 106)]
        public void BackgroundBeforeSectionExcludesEventsAtStart(double at, int state, int weather)
        {
            Assert.Equal(state, (int)M11SSchedule.BackgroundBefore(at).State);
            Assert.Equal(weather, (int)M11SSchedule.BackgroundBefore(at).Weather);
        }

        [Fact]
        public void Lindwurm_lines_follow_the_recorded_fight()
        {
            // 影片裡沒有出現的句子不播；門神第 16 句在倒下時說。
            Assert.Equal(new[] { 0, 1, 2, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14 }, DoorSchedule.Dialogue.Select(line => (int)line.Row).OrderBy(row => row));
            Assert.Equal(new[] { 21, 22, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 35, 36, 37 }, LordSchedule.Dialogue.Select(line => (int)line.Row).OrderBy(row => row));
            Assert.All(DoorSchedule.Dialogue, line => Assert.InRange(line.At, 0, DoorSchedule.Killed));
            Assert.All(LordSchedule.Dialogue, line => Assert.InRange(line.At, 0, LordSchedule.Killed));
        }

        [Fact]
        public void Transition_covers_every_line_the_fights_leave_out()
        {
            Assert.Equal(new[] { 16, 17, 18, 19, 20 }, DoorTransition.Dialogue.Select(line => (int)line.Row));
            Assert.Empty(DoorTransition.Dialogue.Select(line => line.Row).Intersect(DoorSchedule.Dialogue.Concat(LordSchedule.Dialogue).Select(line => line.Row)));
            // 最長的一句 7.1 秒，下一句開始前都說得完，最後一句在開打前說完。
            Assert.All(DoorTransition.Dialogue.Zip(DoorTransition.Dialogue.Skip(1), (a, b) => b.At - a.At), gap => Assert.True(gap > 7.2));
            Assert.True(DoorTransition.Dialogue.Last().At + 6 < DoorTransition.Start);
            Assert.True(DoorTransition.Dialogue.First().At + 3 < DoorTransition.ShortSeconds);
        }

        [Fact]
        public void Transition_steps_happen_in_order()
        {
            Assert.True(DoorTransition.HeartAppears < DoorTransition.BossGone);
            Assert.True(DoorTransition.HeartAppears < DoorTransition.Heartbeats.First());
            // 一次心跳 1 秒，下一次開始前要播完；最後一次在鏡頭切走前播完。
            Assert.All(DoorTransition.Heartbeats.Zip(DoorTransition.Heartbeats.Skip(1), (a, b) => b - a), gap => Assert.InRange(gap, 1, 4));
            Assert.True(DoorTransition.Heartbeats.Last() + 1 < DoorTransition.Birth);
            // 先跪倒再被拖走；從場地最遠的角落也趕得上：場邊判定時已經到了，而且那裡不在場邊的範圍內。
            var farthest = new[] { 80f, 120f }.SelectMany(x => new[] { 85f, 115f }.Select(y => Vector2.Distance(new Vector2(x, y), DoorTransition.PullSpot))).Max();
            Assert.True(DoorTransition.Pull < DoorTransition.Knockdown && DoorTransition.Knockdown < DoorTransition.PullMoves);
            Assert.True(DoorTransition.PullMoves + farthest / DoorTransition.PullSpeed < DoorTransition.RimCast + DoorTransition.RimCastSeconds);
            Assert.True(Vector2.Distance(DoorTransition.PullSpot, DoorData.Center) < DoorTransition.RimInner);
            // 地板在鏡頭切走之後才換；背景換好、鏡頭演完才起身、才能選中本體。
            Assert.True(DoorTransition.Birth < DoorTransition.Floor && DoorTransition.Floor < DoorTransition.Backdrop);
            Assert.InRange(DoorTransition.Backdrop - DoorTransition.Birth, 0, DoorTransition.LordSeconds);
            Assert.True(DoorTransition.Birth + DoorTransition.LordSeconds < DoorTransition.Knockdown + DoorTransition.KnockdownSeconds);
            Assert.True(DoorTransition.Knockdown + DoorTransition.KnockdownSeconds < DoorTransition.Targetable && DoorTransition.Targetable < DoorTransition.Start);
        }

        [Theory]
        [InlineData(new[] { 0, 6 }, 0, 2)]
        [InlineData(new[] { 0, 6 }, 6, 3)]
        [InlineData(new[] { 2, 5 }, 2, 2)]
        [InlineData(new[] { 2, 5 }, 5, 3)]
        [InlineData(new[] { 3, 5 }, 5, 2)]
        public void Doom_is_dispelled_by_list_order(int[] doomed, int slot, int healer)
        {
            Assert.Equal(healer, LordData.DispelHealer(slot, doomed));
        }
    }
}
