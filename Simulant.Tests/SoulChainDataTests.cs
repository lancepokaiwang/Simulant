using Simulant.Content.NecronEx.Data;
using System;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class SoulChainDataTests
    {
        // 測試方法是公開的，參數不能用內部的列舉，所以用整數表示四種技能。
        private const int C = (int)SoulKind.Circle, D = (int)SoulKind.Donut, E = (int)SoulKind.Wings, F = (int)SoulKind.Tail;

        private static SoulKind[] Kinds(int[] values) => values.Select(value => (SoulKind)value).ToArray();

        // 記錄檔的三次：存入順序、輪轉後首領的模型狀態、實際的釋放順序。
        [Theory]
        [InlineData(new[] { C, E, F, D }, 22u, new[] { D, C, E, F })]
        [InlineData(new[] { F, E, D, C }, 147u, new[] { E, D, C, F })]
        [InlineData(new[] { D, E, C, F }, 147u, new[] { E, C, F, D })]
        public void Release_order_matches_the_three_logged_chains(int[] stored, uint stateAfterSpin, int[] released)
        {
            var startSlot = Array.IndexOf(SoulChainData.PointerState, stateAfterSpin);
            Assert.Equal(Kinds(released), SoulChainData.ReleaseOrder(Kinds(stored), startSlot));
            Assert.Contains(startSlot, SoulChainData.StartSlots);
        }

        // 記錄檔：每放完一個技能，模型狀態依 147 → 65 → 22 → 21 的順序換到下一個，最後變成 0。
        [Theory]
        [InlineData(22u, new uint[] { 22, 21, 147, 65, 0 })]
        [InlineData(147u, new uint[] { 147, 65, 22, 21, 0 })]
        public void Pointer_states_follow_the_logged_sequence(uint stateAfterSpin, uint[] expected)
        {
            var startSlot = Array.IndexOf(SoulChainData.PointerState, stateAfterSpin);
            Assert.Equal(expected, Enumerable.Range(0, 5).Select(released => SoulChainData.StateAfter(startSlot, released)));
        }

        [Fact]
        public void The_guide_example_starts_from_the_third_slot()
        {
            // 攻略的例子：依 3→4→1→2 的順序釋放。
            Assert.Equal(Kinds(new[] { E, F, C, D }), SoulChainData.ReleaseOrder(Kinds(new[] { C, D, E, F }), 2));
        }

        [Fact]
        public void Shuffle_stores_each_skill_exactly_once()
        {
            var random = new Random(12345);
            for (var i = 0; i < 50; i++)
                Assert.Equal(Kinds(new[] { C, D, E, F }), SoulChainData.Shuffle(random).OrderBy(kind => kind));
        }

        [Fact]
        public void Events_happen_in_order_and_releases_leave_time_to_move()
        {
            Assert.True(SoulChainData.MarkerAt.Last() < SoulChainData.CastEffectAt);
            Assert.True(SoulChainData.CastEffectAt < SoulChainData.SpinCastAt);
            Assert.True(SoulChainData.SpinEffectAt < SoulChainData.TideCastAt);
            Assert.True(SoulChainData.TideEffectAt < SoulChainData.ReleaseCastAt[0]);
            for (var i = 1; i < SoulChainData.ReleaseCastAt.Length; i++)
            {
                // 上一個結算到下一個結算之間要走得到另一組位置（內外側相距約 7.6，走路約每秒 6）。
                var gap = SoulChainData.ReleaseCastAt[i] - SoulChainData.ReleaseCastAt[i - 1];
                Assert.InRange(gap, 2.7, 2.9);
            }
            Assert.Equal(SoulChainData.WavesAt, SoulChainData.ReleaseCastAt.Last() + SoulChainData.ReleaseDelay + 0.18, 2);
            Assert.True(SoulChainData.WavesAt < SoulChainData.ClearAt);
        }

        [Fact]
        public void Wheel_slots_use_the_logged_tethers_and_sit_on_an_upright_circle()
        {
            // 記錄檔：第 1 到第 4 格的連線依序是 0x15B、0x15C、0x15D、0x15E。
            Assert.Equal(new uint[] { 0x15B, 0x15C, 0x15D, 0x15E }, Enumerable.Range(0, 4).Select(SoulChainData.SlotTether));
            var positions = Enumerable.Range(0, 4).Select(SoulChainData.WheelPosition).ToArray();
            // 下、西、上、東：都在同一個直立的平面上，離圓心的距離相同。
            Assert.All(positions, position => Assert.Equal(SoulChainData.WheelY, position.Y));
            Assert.True(positions[0].Z < positions[1].Z && positions[1].Z < positions[2].Z);
            Assert.True(positions[1].X < 100 && positions[3].X > 100);
            Assert.Equal(positions[1].Z, positions[3].Z);
            Assert.True(positions[0].Z > 0, "最下面的格子不能在地面以下");
        }

        [Fact]
        public void Wheel_arrangement_matches_the_log()
        {
            // 存入時（下一個要放的是第 1 格）：第 1 格在下、第 2 格在西、第 3 格在上、第 4 格在東。
            Assert.Equal(new[] { 0, 1, 2, 3 }, Enumerable.Range(0, 4).Select(slot => SoulChainData.WheelPositionOf(slot, 0)));
            // 記錄檔：輪轉後從第 4 格開始的那一次，第 4 格在下、第 1 格在西、第 2 格在上、第 3 格在東。
            Assert.Equal(0, SoulChainData.WheelPositionOf(3, 3));
            Assert.Equal(1, SoulChainData.WheelPositionOf(0, 3));
            Assert.Equal(2, SoulChainData.WheelPositionOf(1, 3));
            Assert.Equal(3, SoulChainData.WheelPositionOf(2, 3));
        }

        [Fact]
        public void Inside_and_outside_spots_are_within_walking_distance()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var inside = SoulReapingData.Position(slot, SoulKind.Wings, false);
                var outside = SoulReapingData.Position(slot, SoulKind.Tail, false);
                Assert.True(System.Numerics.Vector2.Distance(inside, outside) < 9, $"位置 {slot} 的內外側站位相距太遠");
            }
        }
    }
}
