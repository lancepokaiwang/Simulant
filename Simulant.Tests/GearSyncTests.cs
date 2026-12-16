using Simulant.Simulation.Stats;
using System.Collections.Generic;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 同步品級的規則（〔XIVGear〕datamanager_new.ts 的 applyIlvlData；〔遊戲資料〕繁中服 7.3x 的 ItemLevel、BaseParam 表）。
    /// 測試用的表只放力量（1）、物理基本性能（12）、暴擊（27）、直擊（22），數值照遊戲資料。
    /// </summary>
    public class GearSyncTests
    {
        private const int Str = 1, Pd = 12, Dh = 22, Crit = 27;

        private static readonly Dictionary<GearSlot, int> StandardSlots = new Dictionary<GearSlot, int>
        {
            [GearSlot.MainHand] = 100, [GearSlot.OffHand] = 40, [GearSlot.TwoHand] = 140,
            [GearSlot.Head] = 85, [GearSlot.Body] = 135, [GearSlot.Hands] = 85, [GearSlot.Legs] = 135, [GearSlot.Feet] = 85,
            [GearSlot.Ears] = 67, [GearSlot.Neck] = 67, [GearSlot.Wrists] = 67, [GearSlot.Ring] = 67,
        };

        private static readonly Dictionary<int, Dictionary<int, int>> Modifiers = new Dictionary<int, Dictionary<int, int>>
        {
            [710] = new Dictionary<int, int> { [Str] = 3927, [Pd] = 141, [Crit] = 2643, [Dh] = 2643 },
            [735] = new Dictionary<int, int> { [Str] = 4485, [Pd] = 146, [Crit] = 2807, [Dh] = 2807 },
            [790] = new Dictionary<int, int> { [Str] = 6000, [Pd] = 157, [Crit] = 3164, [Dh] = 3164 },
            // 只給副手上限的測試用：雙手減單手和直接算不同的品級修正。
            [999] = new Dictionary<int, int> { [Crit] = 2815 },
        };

        private static StatCapTable Table()
        {
            var all100 = new[] { 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100, 100 };
            var weapon = new Dictionary<GearSlot, int> { [GearSlot.MainHand] = 1000, [GearSlot.TwoHand] = 1000 };
            return new StatCapTable(new Dictionary<int, BaseParamCaps>
            {
                [Str] = new BaseParamCaps(StandardSlots, new[] { 90, 100, 100, 100, 70, 70, 70, 100, 70, 100, 100, 70, 70 }),
                [Crit] = new BaseParamCaps(StandardSlots, all100),
                [Dh] = new BaseParamCaps(StandardSlots, all100),
                [Pd] = new BaseParamCaps(weapon, new[] { 100, 100, 100, 100, 100, 100, 100, 100, 100, 50, 100, 100, 100 }),
            }, (level, param) => Modifiers.TryGetValue(level, out var row) && row.TryGetValue(param, out var value) ? value : (int?)null);
        }

        [Fact]
        public void Cap_uses_the_meld_param_of_the_item()
        {
            var table = Table();
            Assert.Equal(628, table.Cap(735, GearSlot.TwoHand, Str, 1));
            // MeldParam 90（索引 0）：fl(4485 × 0.9) = 4036 → fl(4036 × 1.4) = 5650 → 565。
            Assert.Equal(565, table.Cap(735, GearSlot.TwoHand, Str, 0));
            Assert.Equal(146, table.Cap(735, GearSlot.TwoHand, Pd, 1));
        }

        [Fact]
        public void Cap_is_null_when_the_item_level_or_param_is_unknown()
        {
            var table = Table();
            Assert.Null(table.Cap(735, GearSlot.Head, 44, 1));
            Assert.Null(table.Cap(123, GearSlot.Head, Crit, 1));
            Assert.Null(table.Cap(735, GearSlot.Head, Pd, 1));
        }

        [Fact]
        public void Off_hand_cap_is_two_hand_minus_one_hand()
        {
            // 品級修正 2815：雙手 394、單手 281.5 → 282，相減 112；直接算副手 40% 是 112.6 → 113。
            Assert.Equal(112, Table().Cap(999, GearSlot.OffHand, Crit, 1));
        }

        [Fact]
        public void Items_above_the_sync_level_are_capped_and_lose_materia()
        {
            var weapon = new GearPiece(790, GearSlot.TwoHand, 1);
            weapon.Stats[Str] = 840;
            weapon.Stats[Crit] = 443;
            weapon.Stats[Dh] = 310;
            weapon.Stats[Pd] = 157;
            weapon.Materia.Add((Crit, 54));
            weapon.Materia.Add((Dh, 54));

            var total = GearSync.Total(new[] { weapon }, 735, Table());

            Assert.Equal(628, total[Str]);
            Assert.Equal(393, total[Crit]);
            Assert.Equal(310, total[Dh]);
            Assert.Equal(146, total[Pd]);
        }

        [Fact]
        public void Items_at_or_below_the_sync_level_keep_materia_up_to_their_own_cap()
        {
            // 710 頭部：暴擊上限 fl(2643 × 0.85) = 2246 → 225；主要副屬性 225 加魔晶石 54 被截到 225，次要 158 加 54 = 212。
            var head = new GearPiece(710, GearSlot.Head, 1);
            head.Stats[Str] = 334;
            head.Stats[Crit] = 225;
            head.Stats[Dh] = 158;
            head.Materia.Add((Crit, 54));
            head.Materia.Add((Dh, 54));

            var total = GearSync.Total(new[] { head }, 735, Table());

            Assert.Equal(334, total[Str]);
            Assert.Equal(225, total[Crit]);
            Assert.Equal(212, total[Dh]);
        }

        [Fact]
        public void Totals_add_up_across_pieces()
        {
            var ring1 = new GearPiece(735, GearSlot.Ring, 1);
            ring1.Stats[Crit] = 197;
            var ring2 = new GearPiece(735, GearSlot.Ring, 1);
            ring2.Stats[Crit] = 138;
            ring2.Materia.Add((Crit, 54));

            var total = GearSync.Total(new[] { ring1, ring2 }, 735, Table());

            // 戒指暴擊上限 fl(2807 × 0.67) = 1880 → 188：197 已超過（截到 188），138 + 54 = 192 → 188。
            Assert.Equal(188 + 188, total[Crit]);
        }

        [Fact]
        public void Stats_without_a_cap_are_kept()
        {
            var piece = new GearPiece(790, GearSlot.Head, 1);
            piece.Stats[44] = 300;
            Assert.Equal(300, GearSync.Total(new[] { piece }, 735, Table())[44]);
        }
    }
}
