using Simulant.Content.NecronEx.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class NeutronDataTests
    {
        [Fact]
        public void Waves_match_the_log()
        {
            // 記錄檔（中子環讀條 177.29）：三波小圈讀條 196.50、204.50、212.54；各 3、4、3 隻，前兩波各有一隻邀死之手。
            Assert.InRange(NeutronData.WaveAt[0], 196.50 - 177.29 - 0.06, 196.50 - 177.29 + 0.06);
            Assert.InRange(NeutronData.WaveAt[1], 204.50 - 177.29 - 0.06, 204.50 - 177.29 + 0.06);
            Assert.InRange(NeutronData.WaveAt[2], 212.54 - 177.29 - 0.06, 212.54 - 177.29 + 0.06);
            Assert.Equal(new[] { 3, 4, 3 }, NeutronData.Waves.Select(wave => wave.Length));
            Assert.Equal(new[] { 1, 1, 0 }, NeutronData.Waves.Select(wave => wave.Count(add => add.Big)));
            Assert.Contains(NeutronData.Waves[0], add => add.Big && add.Position == new Vector2(105, 91));
            Assert.Contains(NeutronData.Waves[1], add => add.Big && add.Position == new Vector2(97, 89));
            // 每一隻都在場地內。
            Assert.All(NeutronData.Waves.SelectMany(wave => wave), add => Assert.True(ArenaData.Contains(add.Position, 2)));
        }

        [Fact]
        public void Anchors_avoid_every_spawn_circle_and_fit_the_broken_arena()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var anchor = NeutronData.Anchors[slot];
                // 中子環讀條時場地還是大十字破壞後的圓形。
                Assert.True(GrandCrossData.InArena(anchor, 2));
                foreach (var add in NeutronData.Waves.SelectMany(wave => wave))
                    Assert.True(Vector2.Distance(anchor, add.Position) > NeutronData.CircleRadius + NeutronData.AnchorRadius + 0.5f,
                        $"位置 {slot} 的站位在小圈 {add.Position} 裡");
                for (var other = slot + 1; other < 8; other++)
                    Assert.True(Vector2.Distance(anchor, NeutronData.Anchors[other]) > 1);
            }
        }

        [Fact]
        public void Line_geometry_follows_the_heading_convention()
        {
            var south = new NeutronLine { Origin = new Vector2(100, 90), Heading = 0, Length = 24, Target = -1 };
            Assert.True(NeutronData.InLine(south, new Vector2(100, 100)));
            Assert.False(NeutronData.InLine(south, new Vector2(100, 88)));
            Assert.False(NeutronData.InLine(south, new Vector2(104, 100)));
            Assert.False(NeutronData.InLine(south, new Vector2(100, 115)));
            var east = new NeutronLine { Origin = new Vector2(90, 100), Heading = (float)(Math.PI / 2), Length = 40, Target = -1 };
            Assert.True(NeutronData.InLine(east, new Vector2(125, 101)));
        }

        [Fact]
        public void Everyone_evades_lines_aimed_at_either_tank_from_every_add()
        {
            // 每一隻小怪朝任一位坦克的站位放直線時，所有人（包括被瞄準的坦克）都找得到安全的位置。
            foreach (var add in NeutronData.Waves.SelectMany(wave => wave).Where(add => !add.Big))
                foreach (var tank in new[] { 0, 1 })
                {
                    var aim = NeutronData.Anchors[tank] - add.Position;
                    var line = new NeutronLine
                    {
                        Origin = add.Position, Heading = (float)Math.Atan2(aim.X, aim.Y), Length = NeutronData.SmallLineLength, Target = -1
                    };
                    Assert.True(NeutronData.InLine(line, NeutronData.Anchors[tank]));
                    for (var slot = 0; slot < 8; slot++)
                    {
                        var position = NeutronData.Evade(slot, NeutronData.Anchors[slot], new[] { line });
                        Assert.False(NeutronData.InLine(line, position, 0.5f), $"位置 {slot} 躲不開從 {add.Position} 打向坦克 {tank} 的直線");
                        Assert.True(ArenaData.Contains(position, 1));
                    }
                }
        }

        [Fact]
        public void Tank_buster_target_stays_while_everyone_else_leaves_the_line()
        {
            for (var wave = 0; wave < 2; wave++)
            {
                var add = NeutronData.Waves[wave].Single(candidate => candidate.Big);
                var target = NeutronData.InitialTopEnmity(wave, Array.FindIndex(NeutronData.Waves[wave], candidate => candidate.Big));
                var aim = NeutronData.Anchors[target] - add.Position;
                var line = new NeutronLine
                {
                    Origin = add.Position, Heading = (float)Math.Atan2(aim.X, aim.Y), Length = NeutronData.BigLineLength, Target = target
                };
                Assert.Equal(NeutronData.Anchors[target], NeutronData.Evade(target, NeutronData.Anchors[target], new[] { line }));
                for (var slot = 0; slot < 8; slot++)
                    if (slot != target)
                        Assert.False(NeutronData.InLine(line, NeutronData.Evade(slot, NeutronData.Anchors[slot], new[] { line }), 0.5f));
            }
            // 記錄檔：第一隻邀死之手打 ST，第二隻打 MT。
            Assert.Equal(1, NeutronData.InitialTopEnmity(0, 2));
            Assert.Equal(0, NeutronData.InitialTopEnmity(1, 3));
        }

        [Fact]
        public void Every_add_starts_on_a_tank_with_a_valid_enmity_table()
        {
            for (var wave = 0; wave < NeutronData.Waves.Length; wave++)
                for (var index = 0; index < NeutronData.Waves[wave].Length; index++)
                {
                    var table = NeutronData.InitialEnmity(wave, index);
                    var top = NeutronData.InitialTopEnmity(wave, index);
                    Assert.Equal(8, table.Length);
                    Assert.InRange(top, 0, 1);
                    Assert.Equal(100, table[top]);
                    Assert.Equal(1, table.Count(value => value == table.Max()));
                    Assert.All(table, value => Assert.InRange(value, 1, 100));
                }
        }

        [Fact]
        public void Several_lines_at_once_still_leave_a_safe_spot()
        {
            // 第二波的三隻招死之手同時讀條（記錄檔 211.65 到 211.69），分別瞄準不同的坦克。
            var adds = NeutronData.Waves[1].Where(add => !add.Big).ToArray();
            for (var mask = 0; mask < 8; mask++)
            {
                var lines = adds.Select((add, i) =>
                {
                    var aim = NeutronData.Anchors[(mask >> i) & 1] - add.Position;
                    return new NeutronLine { Origin = add.Position, Heading = (float)Math.Atan2(aim.X, aim.Y), Length = NeutronData.SmallLineLength, Target = -1 };
                }).ToArray();
                for (var slot = 0; slot < 8; slot++)
                {
                    var position = NeutronData.Evade(slot, NeutronData.Anchors[slot], lines);
                    Assert.DoesNotContain(lines, line => NeutronData.InLine(line, position, 0.5f));
                }
            }
        }

        [Fact]
        public void Every_add_is_gone_before_the_phase_ends()
        {
            for (var wave = 0; wave < NeutronData.Waves.Length; wave++)
                foreach (var add in NeutronData.Waves[wave])
                    Assert.True(NeutronData.WaveAt[wave] + add.DiesAfter < NeutronData.EndsAt);
            // 記錄檔：永世黑暗在中子環讀條後 62.47 秒開始讀條。
            Assert.InRange(NeutronData.EndsAt, 239.76 - 177.29 - 0.06, 239.76 - 177.29 + 0.06);
        }

        [Fact]
        public void Layout_uses_ten_distinct_logged_holes_and_two_big_hands_in_different_waves()
        {
            var bigHoles = new HashSet<Vector2>();
            var bigWaves = new HashSet<string>();
            var firstWaves = new HashSet<Vector2>();
            for (var seed = 0; seed < 400; seed++)
            {
                var layout = NeutronData.Layout(new Random(seed));
                Assert.Equal(new[] { 3, 4, 3 }, layout.Select(wave => wave.Length));
                // 同一波最多一隻大手，每場兩隻。
                Assert.All(layout, wave => Assert.InRange(wave.Count(add => add.Big), 0, 1));
                Assert.Equal(NeutronData.BigHands, layout.Sum(wave => wave.Count(add => add.Big)));
                // 十個洞都不重複，而且都是記錄檔出現過的位置。
                var positions = layout.SelectMany(wave => wave).Select(add => add.Position).ToArray();
                Assert.Equal(10, positions.Distinct().Count());
                Assert.All(positions, position => Assert.Contains(position, NeutronData.AllHoles));
                Assert.All(positions, position => Assert.True(ArenaData.Contains(position, 2)));
                // 第二波固定是四個洞的那一組。
                Assert.Equal(NeutronData.Waves[1].Select(add => add.Position).OrderBy(p => p.X), layout[1].Select(add => add.Position).OrderBy(p => p.X));
                for (var wave = 0; wave < layout.Length; wave++)
                {
                    // 被打倒的時間是記錄檔那一波的時間重新分配，大手用最短的。
                    Assert.Equal(NeutronData.Waves[wave].Select(add => add.DiesAfter).OrderBy(time => time),
                        layout[wave].Select(add => add.DiesAfter).OrderBy(time => time));
                    foreach (var add in layout[wave].Where(add => add.Big))
                        Assert.Equal(layout[wave].Min(other => other.DiesAfter), add.DiesAfter);
                }
                // 第一隻大手瞄準 ST、第二隻瞄準 MT。
                Assert.Equal(new[] { 1, 0 }, layout.SelectMany(wave => wave).Where(add => add.Big).Select(add => add.BigTarget));

                foreach (var add in layout.SelectMany(wave => wave).Where(add => add.Big))
                    bigHoles.Add(add.Position);
                bigWaves.Add(string.Concat(layout.Select(wave => wave.Any(add => add.Big) ? "1" : "0")));
                foreach (var add in layout[0])
                    firstWaves.Add(add.Position);
            }

            Assert.Equal(12, NeutronData.AllHoles.Distinct().Count());
            Assert.Equal(12, bigHoles.Count);                                  // 每個洞都可能出大手
            Assert.Equal(new[] { "011", "101", "110" }, bigWaves.OrderBy(pattern => pattern));   // 第三波也可能有大手
            Assert.Equal(8, firstWaves.Count);                                 // 第一波可能是甲組或乙組

            // 第一、三波各用甲、乙其中一組的三個洞，而且是不同的組。
            for (var seed = 0; seed < 50; seed++)
            {
                var layout = NeutronData.Layout(new Random(seed));
                int Group(NeutronAdd[] wave) => Array.FindIndex(NeutronData.HoleGroups, group => wave.All(add => group.Contains(add.Position)));
                Assert.Equal(new[] { 0, 1 }, new[] { Group(layout[0]), Group(layout[2]) }.OrderBy(group => group));
                Assert.Equal(2, Group(layout[1]));
            }
        }
    }
}
