using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Stats
{
    // 同步品級的裝備屬性（繁中服分支新增，2026-12-16，依輸出扣血照自己的屬性用）。
    // 規則照〔XIVGear〕datamanager_new.ts 的 applyIlvlData：品級高於同步品級的裝備拿掉魔晶石、每個屬性截到同步品級的上限；
    // 品級在同步品級以下的照原本的屬性加魔晶石，每個屬性截到這件裝備自己品級的上限。
    // 這個檔案不讀遊戲，表的內容由呼叫端（EquippedGear）從 Lumina 填入，單元測試用手填的表。

    /// <summary>裝備部位（對應 BaseParam 表的部位百分比欄位）。</summary>
    internal enum GearSlot
    {
        MainHand,
        TwoHand,
        OffHand,
        Head,
        Body,
        Hands,
        Legs,
        Feet,
        Ears,
        Neck,
        Wrists,
        Ring,
    }

    /// <summary>BaseParam 表的一列：各部位的百分比與 MeldParam（索引為物品的 BaseParamModifier）。</summary>
    internal sealed class BaseParamCaps
    {
        internal BaseParamCaps(IReadOnlyDictionary<GearSlot, int> slotPercent, IReadOnlyList<int> meldParam)
        {
            SlotPercent = slotPercent ?? throw new ArgumentNullException(nameof(slotPercent));
            MeldParam = meldParam ?? throw new ArgumentNullException(nameof(meldParam));
        }

        internal IReadOnlyDictionary<GearSlot, int> SlotPercent { get; }
        internal IReadOnlyList<int> MeldParam { get; }
    }

    /// <summary>裝備屬性的上限表：BaseParam 的部位百分比與 MeldParam，加上 ItemLevel 表各品級的屬性修正。</summary>
    internal sealed class StatCapTable
    {
        private readonly IReadOnlyDictionary<int, BaseParamCaps> _baseParams;
        private readonly Func<int, int, int?> _ilvlModifier;

        /// <param name="baseParams">BaseParam 編號 → 該列的資料。</param>
        /// <param name="ilvlModifier">(品級, BaseParam 編號) → ItemLevel 表的修正值；沒有時傳回 null。</param>
        internal StatCapTable(IReadOnlyDictionary<int, BaseParamCaps> baseParams, Func<int, int, int?> ilvlModifier)
        {
            _baseParams = baseParams ?? throw new ArgumentNullException(nameof(baseParams));
            _ilvlModifier = ilvlModifier ?? throw new ArgumentNullException(nameof(ilvlModifier));
        }

        /// <summary>
        /// 某個品級、部位的裝備某個屬性的上限；不知道這個屬性或品級、或這個部位沒有百分比時傳回 null（不設上限）。
        /// 副手：BaseParam 的單手 + 副手百分比等於雙手時，用「雙手上限 − 單手上限」（〔XIVGear〕避免兩邊各自四捨五入的誤差）。
        /// </summary>
        internal int? Cap(int itemLevel, GearSlot slot, int baseParam, int meldIndex)
        {
            var modifier = _ilvlModifier(itemLevel, baseParam);
            if (modifier == null || modifier.Value == 0 || !_baseParams.TryGetValue(baseParam, out var row))
                return null;

            if (slot == GearSlot.OffHand &&
                row.SlotPercent.TryGetValue(GearSlot.MainHand, out var one) &&
                row.SlotPercent.TryGetValue(GearSlot.OffHand, out var off) &&
                row.SlotPercent.TryGetValue(GearSlot.TwoHand, out var two) &&
                one + off == two)
            {
                var twoHand = Compute(modifier.Value, row, GearSlot.TwoHand, meldIndex);
                var oneHand = Compute(modifier.Value, row, GearSlot.MainHand, meldIndex);
                return twoHand - oneHand;
            }

            if (!row.SlotPercent.ContainsKey(slot))
                return null;
            return Compute(modifier.Value, row, slot, meldIndex);
        }

        private static int? Compute(int modifier, BaseParamCaps row, GearSlot slot, int meldIndex)
        {
            if (!row.SlotPercent.TryGetValue(slot, out var percent))
                return null;
            // 〔XIVGear〕沒有 BaseParamModifier 時用 100。
            var meld = meldIndex >= 0 && meldIndex < row.MeldParam.Count ? row.MeldParam[meldIndex] : 100;
            return CombatStatMath.StatCap(modifier, meld, percent);
        }
    }

    /// <summary>身上的一件裝備：品級、部位、BaseParamModifier、屬性（已含 HQ 加成與武器基本性能）與鑲嵌的魔晶石。</summary>
    internal sealed class GearPiece
    {
        internal GearPiece(int itemLevel, GearSlot slot, int meldIndex)
        {
            ItemLevel = itemLevel;
            Slot = slot;
            MeldIndex = meldIndex;
        }

        internal int ItemLevel { get; }
        internal GearSlot Slot { get; }
        /// <summary>Item 表的 BaseParamModifier（BaseParam.MeldParam 的索引）。</summary>
        internal int MeldIndex { get; }
        /// <summary>BaseParam 編號 → 數值。武器基本性能是 12（物理）、13（魔法）。</summary>
        internal Dictionary<int, int> Stats { get; } = new Dictionary<int, int>();
        /// <summary>鑲嵌的魔晶石：(BaseParam 編號, 數值)。</summary>
        internal List<(int Param, int Value)> Materia { get; } = new List<(int Param, int Value)>();
    }

    internal static class GearSync
    {
        /// <summary>同步到 syncLevel 之後，所有裝備的屬性合計（BaseParam 編號 → 數值）。</summary>
        internal static Dictionary<int, int> Total(IEnumerable<GearPiece> pieces, int syncLevel, StatCapTable caps)
        {
            var total = new Dictionary<int, int>();
            foreach (var piece in pieces)
            {
                var synced = piece.ItemLevel > syncLevel;
                var capLevel = synced ? syncLevel : piece.ItemLevel;
                var stats = new Dictionary<int, int>(piece.Stats);
                if (!synced)
                    foreach (var (param, value) in piece.Materia)
                        stats[param] = (stats.TryGetValue(param, out var current) ? current : 0) + value;

                foreach (var pair in stats)
                {
                    var cap = caps.Cap(capLevel, piece.Slot, pair.Key, piece.MeldIndex);
                    var value = cap.HasValue ? Math.Min(pair.Value, cap.Value) : pair.Value;
                    total[pair.Key] = (total.TryGetValue(pair.Key, out var sum) ? sum : 0) + value;
                }
            }
            return total;
        }
    }
}
