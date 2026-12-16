using Lumina.Excel.Sheets;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using MateriaRow = Lumina.Excel.Sheets.Materia;

namespace Simulant.Simulation.Stats
{
    /// <summary>
    /// 讀本機角色身上的裝備，換成 GearSync 用的資料（繁中服分支新增，2026-12-16，依輸出扣血照自己的屬性用）。
    /// 讀背包要呼叫遊戲函式，在 RunInFrame 裡一次讀完原始資料（物品編號、HQ、魔晶石），之後只查 Lumina 表。
    /// </summary>
    internal static class EquippedGear
    {
        // 這些 BaseParam 編號與 PlayerAttribute 的值相同：力量、靈巧、耐力、智力、精神、信仰、物理／魔法基本性能、堅韌、直擊、暴擊、信念、技速、詠速。
        internal static readonly int[] CombatParams = { 1, 2, 3, 4, 5, 6, 12, 13, 19, 22, 27, 44, 45, 46 };

        // EquippedItems 的格子：0 主手、1 副手、2 頭、3 身、4 手、5 腰（已廢除）、6 腿、7 腳、8 耳、9 頸、10 腕、11 右戒、12 左戒、13 靈魂水晶。
        private static readonly int[] Slots = { 0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12 };

        private struct RawItem
        {
            internal int Slot;
            internal uint ItemId;
            internal bool HighQuality;
            internal ushort[] Materia;
            internal byte[] Grades;
        }

        /// <summary>讀到的結果。</summary>
        internal sealed class Reading
        {
            internal List<GearPiece> Pieces { get; } = new List<GearPiece>();
            /// <summary>這個職業不能穿的裝備名稱（模擬切換職業時，主手是外掛換上的武器、護甲可能是別的職業的）。</summary>
            internal List<string> NotForJob { get; } = new List<string>();
            /// <summary>略過的裝備與原因（查不到物品、部位不支援等）。</summary>
            internal List<string> Skipped { get; } = new List<string>();
            /// <summary>遊戲目前顯示的屬性（PlayerState 的屬性陣列，未同步）：BaseParam 編號 → 數值。核對用。</summary>
            internal Dictionary<int, int> ClientAttributes { get; } = new Dictionary<int, int>();
            internal int EquippedCount { get; set; }
        }

        /// <summary>讀身上的裝備。jobId：目前的職業（ClassJob 編號），用來判斷每件裝備這個職業能不能穿。</summary>
        internal static Reading Read(uint jobId)
        {
            var raw = new List<RawItem>();
            var attributes = new Dictionary<int, int>();
            GameInterop.Connection.RunInFrame(() =>
            {
                var container = InventoryManager.Instance().GetInventoryContainer(InventoryType.EquippedItems);
                foreach (var slot in Slots)
                {
                    var item = container.GetInventorySlot(slot);
                    var id = item.ItemId.Get();
                    if (id == 0)
                        continue;
                    raw.Add(new RawItem
                    {
                        Slot = slot,
                        ItemId = id,
                        HighQuality = (item.Flags.Get() & 1) != 0,
                        Materia = item._materia.Get(),
                        Grades = item._materiaGrades.Get(),
                    });
                }
                var state = PlayerState.Instance();
                foreach (var param in CombatParams)
                    attributes[param] = state.GetAttribute((PlayerAttribute)param).Get();
            });

            var reading = new Reading { EquippedCount = raw.Count };
            foreach (var pair in attributes)
                reading.ClientAttributes[pair.Key] = pair.Value;

            var data = GameDataService.Instance;
            var items = data.GetSheet<Item>();
            var classJob = data.GetSheet<ClassJob>().GetRow(jobId);
            var jobFlag = typeof(ClassJobCategory).GetProperty(classJob.Abbreviation.ExtractText());

            foreach (var entry in raw)
            {
                var row = items.GetRowOrDefault(entry.ItemId);
                if (!row.HasValue)
                {
                    reading.Skipped.Add($"物品 {entry.ItemId}（查不到）");
                    continue;
                }
                var item = row.Value;
                var name = item.Name.ExtractText();
                if (jobFlag != null && item.ClassJobCategory.ValueNullable is ClassJobCategory category && !(bool)jobFlag.GetValue(category))
                    reading.NotForJob.Add(name);

                var piece = PieceFrom(item, entry.HighQuality, entry.Materia, entry.Grades);
                if (piece == null)
                {
                    reading.Skipped.Add($"{name}（部位 {item.EquipSlotCategory.RowId} 不支援）");
                    continue;
                }
                reading.Pieces.Add(piece);
            }

            return reading;
        }

        /// <summary>
        /// 一件裝備的屬性：Item 表的基本屬性、武器基本性能（12 物理、13 魔法）、HQ 加成，加上鑲嵌的魔晶石（Materia 表，grade 為等級索引）。
        /// 部位不支援時傳回 null。只查 Lumina 表，不讀遊戲記憶體。
        /// </summary>
        internal static GearPiece PieceFrom(Item item, bool highQuality, IReadOnlyList<ushort> materiaIds, IReadOnlyList<byte> grades)
        {
            var slot = SlotOf(item.EquipSlotCategory.RowId);
            if (slot == null)
                return null;

            var piece = new GearPiece((int)item.LevelItem.RowId, slot.Value, item.BaseParamModifier);
            void Add(int param, int value)
            {
                if (param == 0 || value == 0)
                    return;
                piece.Stats[param] = (piece.Stats.TryGetValue(param, out var current) ? current : 0) + value;
            }

            for (var i = 0; i < 6; i++)
                Add((int)item.BaseParam[i].RowId, item.BaseParamValue[i]);
            Add(12, item.DamagePhys);
            Add(13, item.DamageMag);
            // HQ 的加成在 BaseParamSpecial（只有可以做成 HQ 的物品；其他物品的這一欄是套裝效果，不算）。
            if (highQuality && item.CanBeHq)
                for (var i = 0; i < 6; i++)
                    Add((int)item.BaseParamSpecial[i].RowId, item.BaseParamValueSpecial[i]);

            if (materiaIds == null)
                return piece;
            var materiaSheet = GameDataService.Instance.GetSheet<MateriaRow>();
            for (var i = 0; i < materiaIds.Count; i++)
            {
                if (materiaIds[i] == 0)
                    continue;
                var materia = materiaSheet.GetRowOrDefault(materiaIds[i]);
                var grade = grades != null && i < grades.Count ? grades[i] : 0;
                if (!materia.HasValue || grade >= 16)
                    continue;
                var param = (int)materia.Value.BaseParam.RowId;
                var value = materia.Value.Value[grade];
                if (param != 0 && value > 0)
                    piece.Materia.Add((param, value));
            }
            return piece;
        }

        /// <summary>EquipSlotCategory 的列編號 → 部位；不支援的（腰帶、套裝類）傳回 null。</summary>
        internal static GearSlot? SlotOf(uint equipSlotCategory)
        {
            switch (equipSlotCategory)
            {
                case 1: return GearSlot.MainHand;
                case 2: return GearSlot.OffHand;
                case 3: return GearSlot.Head;
                case 4: return GearSlot.Body;
                case 5: return GearSlot.Hands;
                case 7: return GearSlot.Legs;
                case 8: return GearSlot.Feet;
                case 9: return GearSlot.Ears;
                case 10: return GearSlot.Neck;
                case 11: return GearSlot.Wrists;
                case 12: return GearSlot.Ring;
                case 13: return GearSlot.TwoHand;
                default: return null;
            }
        }

        private static StatCapTable _capTable;
        private static GameDataService _capTableSource;
        private static readonly object CapTableGate = new object();

        /// <summary>從 BaseParam、ItemLevel 表建立上限表（同一份遊戲資料只建一次）。</summary>
        internal static StatCapTable CapTable()
        {
            var data = GameDataService.Instance;
            lock (CapTableGate)
            {
                if (_capTable != null && ReferenceEquals(_capTableSource, data))
                    return _capTable;

                var baseParams = data.GetSheet<BaseParam>();
                var rows = new Dictionary<int, BaseParamCaps>();
                foreach (var id in CombatParams)
                {
                    var row = baseParams.GetRowOrDefault((uint)id);
                    if (!row.HasValue)
                        continue;
                    var bp = row.Value;
                    var slots = new Dictionary<GearSlot, int>
                    {
                        [GearSlot.MainHand] = bp.OneHandWeaponPercent,
                        [GearSlot.OffHand] = bp.OffHandPercent,
                        [GearSlot.TwoHand] = bp.TwoHandWeaponPercent,
                        [GearSlot.Head] = bp.HeadPercent,
                        [GearSlot.Body] = bp.ChestPercent,
                        [GearSlot.Hands] = bp.HandsPercent,
                        [GearSlot.Legs] = bp.LegsPercent,
                        [GearSlot.Feet] = bp.FeetPercent,
                        [GearSlot.Ears] = bp.EarringPercent,
                        [GearSlot.Neck] = bp.NecklacePercent,
                        [GearSlot.Wrists] = bp.BraceletPercent,
                        [GearSlot.Ring] = bp.RingPercent,
                    };
                    var meld = new int[13];
                    for (var i = 0; i < meld.Length; i++)
                        meld[i] = bp.MeldParam[i];
                    rows[id] = new BaseParamCaps(slots, meld);
                }

                var levels = data.GetSheet<ItemLevel>();
                var cache = new ConcurrentDictionary<int, ItemLevel?>();
                int? Modifier(int level, int param)
                {
                    var row = cache.GetOrAdd(level, l => levels.GetRowOrDefault((uint)l));
                    if (!row.HasValue)
                        return null;
                    var r = row.Value;
                    switch (param)
                    {
                        case 1: return r.Strength;
                        case 2: return r.Dexterity;
                        case 3: return r.Vitality;
                        case 4: return r.Intelligence;
                        case 5: return r.Mind;
                        case 6: return r.Piety;
                        case 12: return r.PhysicalDamage;
                        case 13: return r.MagicalDamage;
                        case 19: return r.Tenacity;
                        case 22: return r.DirectHitRate;
                        case 27: return r.CriticalHit;
                        case 44: return r.Determination;
                        case 45: return r.SkillSpeed;
                        case 46: return r.SpellSpeed;
                        default: return null;
                    }
                }

                _capTable = new StatCapTable(rows, Modifier);
                _capTableSource = data;
                return _capTable;
            }
        }

        /// <summary>職業的主屬性（BaseParam 編號）、主屬性係數、是否坦克。〔遊戲資料〕ClassJob 表的 PrimaryStat、Modifier*、Role。</summary>
        internal static (int MainParam, int Modifier, bool Tank, string Abbreviation) JobInfo(uint jobId)
        {
            var job = GameDataService.Instance.GetSheet<ClassJob>().GetRow(jobId);
            int modifier;
            switch (job.PrimaryStat)
            {
                case 1: modifier = job.ModifierStrength; break;
                case 2: modifier = job.ModifierDexterity; break;
                case 4: modifier = job.ModifierIntelligence; break;
                case 5: modifier = job.ModifierMind; break;
                default: modifier = 100; break;
            }
            return (job.PrimaryStat, modifier, job.Role == 1, job.Abbreviation.ExtractText());
        }

        /// <summary>
        /// 料理吃下去的狀態與參數（繁中服分支，2026-12-16）。〔遊戲資料〕Item → ItemAction，Data[0] 是狀態編號（進食 48），Data[1] 是 ItemFood 的列。
        /// 狀態參數是 ItemFood 的列，HQ 再加 10000〔推論：遊戲顯示進食狀態說明時用這個參數查料理效果〕。不是料理時傳回 null。
        /// </summary>
        internal static (ushort StatusId, ushort Param)? FoodStatus(uint itemId, bool highQuality)
        {
            var item = GameDataService.Instance.GetSheet<Item>().GetRowOrDefault(itemId);
            if (!item.HasValue)
                return null;
            var action = item.Value.ItemAction.ValueNullable;
            if (!action.HasValue || action.Value.Data[0] == 0 || action.Value.Data[1] == 0)
                return null;
            return (action.Value.Data[0], (ushort)(action.Value.Data[1] + (highQuality ? 10000 : 0)));
        }

        /// <summary>武器基本性能用哪一個：物理職業（主屬性力量、靈巧）12，其他 13。</summary>
        internal static int WeaponParamFor(int mainParam) => mainParam == 1 || mainParam == 2 ? 12 : 13;

        internal static string Describe(IEnumerable<GearPiece> pieces)
            => string.Join("、", pieces.GroupBy(p => p.ItemLevel).OrderByDescending(g => g.Key).Select(g => $"{g.Key}×{g.Count()}"));
    }
}
