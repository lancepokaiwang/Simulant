using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    public class FearOfDeathDataTests
    {
        private static bool LineHits(Vector2 hand, Vector2 aim, Vector2 point)
        {
            var direction = Vector2.Normalize(aim - hand);
            var offset = point - hand;
            var along = Vector2.Dot(offset, direction);
            var across = Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
            return along >= 0 && along <= FearOfDeathData.LineLength && across <= FearOfDeathData.LineWidth / 2;
        }

        private static Vector2[] BaitPositions(Vector2[] hands)
        {
            var slots = FearOfDeathData.AssignSlots(hands);
            var positions = new Vector2[8];
            for (var i = 0; i < 8; i++)
                positions[slots[i]] = FearOfDeathData.BaitPosition(hands, i);
            return positions;
        }

        [Fact]
        public void Events_happen_in_order()
        {
            Assert.True(FearOfDeathData.CastShown < FearOfDeathData.RaidwideAt);
            Assert.True(FearOfDeathData.RaidwideAt < FearOfDeathData.CirclesAppearAt);
            Assert.True(FearOfDeathData.CirclesAppearAt + FearOfDeathData.CircleCastShown < FearOfDeathData.CirclesAt);
            Assert.True(FearOfDeathData.CirclesAt < FearOfDeathData.LinesAt);
        }

        [Fact]
        public void Every_pattern_has_four_hands_on_each_side()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                Assert.Equal(8, hands.Length);
                Assert.Equal(4, hands.Count(hand => hand.X < FearOfDeathData.MiddleX));
                Assert.Equal(8, hands.Distinct().Count());
            }
        }

        [Fact]
        public void Every_member_gets_exactly_one_hand()
        {
            foreach (var hands in FearOfDeathData.Patterns)
                Assert.Equal(Enumerable.Range(0, 8), FearOfDeathData.AssignSlots(hands).OrderBy(slot => slot));
        }

        [Fact]
        public void Left_side_goes_to_the_mt_group_and_right_side_to_the_st_group()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var slots = FearOfDeathData.AssignSlots(hands);
                for (var i = 0; i < 8; i++)
                    Assert.Equal(hands[i].X < FearOfDeathData.MiddleX, slots[i] % 2 == 0);
            }
        }

        [Fact]
        public void Tanks_and_healers_take_the_outer_columns_with_tanks_north()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var slots = FearOfDeathData.AssignSlots(hands);
                Vector2 Hand(int slot) => hands[Array.IndexOf(slots, slot)];
                foreach (var side in new[] { 0, 1 })
                {
                    var tank = Hand(side); var healer = Hand(2 + side); var north = Hand(4 + side); var south = Hand(6 + side);
                    Assert.Equal(tank.X, healer.X);
                    Assert.Equal(north.X, south.X);
                    Assert.True(Math.Abs(tank.X - FearOfDeathData.MiddleX) > Math.Abs(north.X - FearOfDeathData.MiddleX));
                    Assert.True(tank.Y < healer.Y);
                    Assert.True(north.Y < south.Y);
                }
            }
        }

        [Fact]
        public void First_pattern_matches_the_positions_in_the_log()
        {
            // 記錄檔 17:46:39 那一次：暗騎（MT）引導 (88,95)，武士（近戰）引導 (96,90)，白魔引導 (88,109)，舞者（遠程）引導 (96,104)。
            var hands = FearOfDeathData.Patterns[0];
            var slots = FearOfDeathData.AssignSlots(hands);
            Assert.Equal(0, slots[Array.IndexOf(hands, new Vector2(88, 95))]);
            Assert.Equal(4, slots[Array.IndexOf(hands, new Vector2(96, 90))]);
            Assert.Equal(2, slots[Array.IndexOf(hands, new Vector2(88, 109))]);
            Assert.Equal(6, slots[Array.IndexOf(hands, new Vector2(96, 104))]);
            Assert.Equal(1, slots[Array.IndexOf(hands, new Vector2(112, 90))]);
            Assert.Equal(5, slots[Array.IndexOf(hands, new Vector2(104, 95))]);
        }

        [Fact]
        public void Each_member_is_the_nearest_to_their_own_hand()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var slots = FearOfDeathData.AssignSlots(hands);
                var positions = BaitPositions(hands);
                for (var i = 0; i < 8; i++)
                {
                    var nearest = Enumerable.Range(0, 8).OrderBy(slot => Vector2.Distance(positions[slot], hands[i])).First();
                    Assert.Equal(slots[i], nearest);
                }
            }
        }

        [Fact]
        public void Bait_positions_are_outside_every_circle()
        {
            foreach (var hands in FearOfDeathData.Patterns)
                foreach (var position in BaitPositions(hands))
                    foreach (var hand in hands)
                        Assert.True(Vector2.Distance(position, hand) > FearOfDeathData.CircleRadius + 0.9f,
                            $"站位 {position} 離觸手 {hand} 的圓形範圍太近");
        }

        [Fact]
        public void Pre_positions_and_the_walk_to_the_bait_spot_never_enter_a_circle()
        {
            // 隨機取點的半徑也要算進去。
            var margin = FearOfDeathData.CircleRadius + FearOfDeathData.PrePositionRadius + 0.3f;
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var positions = BaitPositions(hands);
                for (var slot = 0; slot < 8; slot++)
                    for (var step = 0; step <= 20; step++)
                    {
                        var point = Vector2.Lerp(FearOfDeathData.PrePositions[slot], positions[slot], step / 20f);
                        foreach (var hand in hands)
                            Assert.True(Vector2.Distance(point, hand) > margin,
                                $"位置 {slot} 從預備站位走到引導站位時，在 {point} 太靠近觸手 {hand}");
                    }
            }
        }

        [Fact]
        public void Pre_positions_are_on_the_members_own_side()
        {
            for (var slot = 0; slot < 8; slot++)
                Assert.Equal(slot % 2 == 0, FearOfDeathData.PrePositions[slot].X < FearOfDeathData.MiddleX);
        }

        [Fact]
        public void Each_line_hits_only_its_own_baiter()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var slots = FearOfDeathData.AssignSlots(hands);
                var positions = BaitPositions(hands);
                for (var i = 0; i < 8; i++)
                {
                    var hit = Enumerable.Range(0, 8).Where(slot => LineHits(hands[i], positions[slots[i]], positions[slot])).ToArray();
                    Assert.Equal(new[] { slots[i] }, hit);
                }
            }
        }

        [Fact]
        public void Bait_positions_stay_inside_the_arena()
        {
            // 連同隨機取點的半徑都要在場地內，否則隊友會摔落。
            foreach (var hands in FearOfDeathData.Patterns)
                foreach (var position in BaitPositions(hands))
                    Assert.True(ArenaData.Contains(position, 1), $"引導站位 {position} 太靠近場地邊緣");
            foreach (var position in FearOfDeathData.PrePositions)
                Assert.True(ArenaData.Contains(position, FearOfDeathData.PrePositionRadius + 0.5f), $"預備站位 {position} 太靠近場地邊緣");
        }

        [Fact]
        public void Inner_baiters_keep_their_distance_when_pushed_sideways_by_the_edge()
        {
            foreach (var hands in FearOfDeathData.Patterns)
            {
                var slots = FearOfDeathData.AssignSlots(hands);
                for (var i = 0; i < 8; i++)
                    if (slots[i] >= 4)
                        Assert.InRange(Vector2.Distance(FearOfDeathData.BaitPosition(hands, i), hands[i]),
                            FearOfDeathData.InnerBaitDistance - 0.75f, FearOfDeathData.InnerBaitDistance + 0.01f);
            }
        }

        [Fact]
        public void Assignment_rejects_anything_but_eight_hands()
        {
            Assert.Throws<ArgumentException>(() => FearOfDeathData.AssignSlots(new Vector2[7]));
            Assert.Throws<ArgumentException>(() => FearOfDeathData.AssignSlots(null));
        }
    }
}
