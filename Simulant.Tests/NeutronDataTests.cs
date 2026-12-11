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
        public void Layout_draws_holes_from_the_logged_sets_with_at_most_one_big_hand_per_wave()
        {
            var bigHoles = new HashSet<Vector2>();
            for (var seed = 0; seed < 200; seed++)
            {
                var layout = NeutronData.Layout(new Random(seed));
                Assert.Equal(new[] { 3, 4, 3 }, layout.Select(wave => wave.Length));
                Assert.Equal(new[] { 1, 1, 0 }, layout.Select(wave => wave.Count(add => add.Big)));
                for (var wave = 0; wave < layout.Length; wave++)
                {
                    var positions = layout[wave].Select(add => add.Position).ToArray();
                    Assert.Contains(NeutronData.HoleSets[wave], holes => holes.SequenceEqual(positions));
                    Assert.All(layout[wave], add => Assert.True(add.DiesAfter > 5 && ArenaData.Contains(add.Position, 2)));
                    // 被打倒的時間是記錄檔那一波的時間重新分配。
                    Assert.Equal(NeutronData.Waves[wave].Select(add => add.DiesAfter).OrderBy(time => time),
                        layout[wave].Select(add => add.DiesAfter).OrderBy(time => time));
                }
                foreach (var add in layout.SelectMany(wave => wave).Where(add => add.Big))
                    bigHoles.Add(add.Position);
            }

            // 大手出現的洞不固定：第一波 7 個不同的洞、第二波 4 個，都抽得到。
            Assert.Equal(11, bigHoles.Count);
        }
    }
}
