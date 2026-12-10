using Lumina.Excel.Sheets;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Core.Entity
{
    /// <summary>应用幻境·秘影武器与 99 级职业蓝装的五件护甲；没有对应预设时保留复制的外观。</summary>
    internal static class JobEquipment
    {
        // 来源：2026.07.16.0001.0000 客户端的 Item 表；按 ClassJobCategory 和 EquipSlotCategory 核对职业与部位。
        // 武器为幻境·秘影系列，物品 51000–51021、装等 795；护甲沿用物品 42569–42695 中等级 99 的职业校服蓝装。
        // 共 21 个普通战斗职业、105 件护甲、21 件主手和骑士盾牌；没有饰品，特殊职业和基础职业没有此套装。
        // 主手物品的 ModelSub 同时包含拳套、箭袋、枪盒、卡牌、刀鞘、双刀和画板等副手模型，不能统一清空。
        internal static readonly Dictionary<Job, (ushort ArmorId, uint MainhandItemId, uint OffhandItemId)> Sets =
            new Dictionary<Job, (ushort ArmorId, uint MainhandItemId, uint OffhandItemId)>
            {
                [Job.PLD] = (772, 51000, 51021), // 迅骑；幻境利剑·秘影、幻境盾·秘影
                [Job.MNK] = (773, 51001, 0), // 静修士；幻境旋棍·秘影
                [Job.WAR] = (774, 51002, 0), // 苦训；幻境战锤·秘影
                [Job.DRG] = (775, 51003, 0), // 腾空；幻境长枪·秘影
                [Job.BRD] = (776, 51004, 0), // 比胡；幻境琴弓·秘影
                [Job.WHM] = (777, 51005, 0), // 虔诚；幻境牧杖·秘影
                [Job.BLM] = (778, 51006, 0), // 大法师；幻境咒杖·秘影
                [Job.SMN] = (779, 51007, 0), // 塑形；幻境魔导书·秘影
                [Job.SCH] = (780, 51008, 0), // 教育；幻境魔导典·秘影
                [Job.NIN] = (781, 51009, 0), // 百地；幻境匕首·秘影
                [Job.DRK] = (782, 51010, 0), // 堕落；幻境断头剑·秘影
                [Job.MCH] = (783, 51011, 0), // 前驱者；幻境左轮枪·秘影
                [Job.AST] = (784, 51012, 0), // 记星士；幻境天球仪·秘影
                [Job.SAM] = (785, 51013, 0), // 左近士；幻境武士刀·秘影
                [Job.RDM] = (786, 51014, 0), // 玫瑰血；幻境刺剑·秘影
                [Job.GNB] = (787, 51015, 0), // 堡垒；幻境枪刃·秘影
                [Job.DNC] = (788, 51016, 0), // 跃舞；幻境折扇·秘影
                [Job.RPR] = (790, 51017, 0), // 暗杀者；幻境战镰·秘影
                [Job.SGE] = (789, 51018, 0), // 蛇杖；幻境振空摆·秘影
                [Job.VPR] = (840, 51019, 0), // 蝰蛇；幻境双牙·秘影
                [Job.PCT] = (841, 51020, 0), // 绘灵法师；幻境圆笔·秘影
            };

        internal static (ulong Mainhand, ulong Offhand, uint MainhandItemId, uint OffhandItemId) GetWeapons(ClassJob job)
        {
            if (Sets.TryGetValue((Job)job.RowId, out var set))
            {
                ResolveSetWeapons((Job)job.RowId, set.MainhandItemId, set.OffhandItemId, out var setMainhand, out var setOffhand);
                return GetWeapons(setMainhand, setOffhand);
            }

            var weapon = job.ItemStartingWeaponMainHand.ValueNullable;
            if (!weapon.HasValue || weapon.Value.ModelMain == 0)
            {
                var jobFlag = typeof(ClassJobCategory).GetProperty(job.Abbreviation.ExtractText());
                if (jobFlag != null)
                {
                    // 跳过主手装备分类里没有显示名称的内部物品。
                    var item = GameDataService.Instance.GetSheet<Item>().FirstOrDefault(row =>
                        row.ModelMain != 0 &&
                        row.EquipSlotCategory.ValueNullable?.MainHand == 1 &&
                        row.ClassJobCategory.ValueNullable is ClassJobCategory category &&
                        (bool)jobFlag.GetValue(category) &&
                        row.Name.ExtractText().Length != 0);
                    if (item.RowId != 0)
                        weapon = item;
                }
            }

            if (!weapon.HasValue || weapon.Value.ModelMain == 0)
                throw new InvalidOperationException($"未找到職業 {(Job)job.RowId} 的主手武器外觀。");

            return GetWeapons(weapon.Value.RowId, job.ItemStartingWeaponOffHand.RowId);
        }

        private static (ulong Mainhand, ulong Offhand, uint MainhandItemId, uint OffhandItemId) GetWeapons(uint mainhandItemId, uint offhandItemId)
        {
            var items = GameDataService.Instance.GetSheet<Item>();
            var mainhand = items.GetRow(mainhandItemId);
            var offhand = items.GetRowOrDefault(offhandItemId)?.ModelMain ?? 0;
            return (mainhand.ModelMain, offhand != 0 ? offhand : mainhand.ModelSub, mainhandItemId, offhandItemId);
        }

        // 幻境·秘影武器在较旧的客户端（如繁中服 7.3x）不存在。缺少预设物品时，
        // 改用该职业在当前客户端 Item 表中品级最高、带模型且有名称的主手或副手。
        private static readonly Dictionary<(Job Job, bool Offhand), uint> FallbackWeapons = new Dictionary<(Job Job, bool Offhand), uint>();

        private static void ResolveSetWeapons(Job job, uint mainhandItemId, uint offhandItemId, out uint mainhand, out uint offhand)
        {
            var items = GameDataService.Instance.GetSheet<Item>();
            var mainhandRow = items.GetRowOrDefault(mainhandItemId);
            mainhand = mainhandRow.HasValue && mainhandRow.Value.ModelMain != 0 ? mainhandItemId : FindFallbackWeapon(job, false);
            if (mainhand == 0)
                throw new InvalidOperationException($"未找到職業 {job} 的主手武器外觀。");

            offhand = offhandItemId;
            if (offhandItemId != 0)
            {
                var offhandRow = items.GetRowOrDefault(offhandItemId);
                if (!offhandRow.HasValue || offhandRow.Value.ModelMain == 0)
                    offhand = FindFallbackWeapon(job, true);
            }
        }

        private static uint FindFallbackWeapon(Job job, bool offhand)
        {
            lock (FallbackWeapons)
            {
                if (FallbackWeapons.TryGetValue((job, offhand), out var cached))
                    return cached;

                uint best = 0;
                uint bestLevel = 0;
                var jobFlag = typeof(ClassJobCategory).GetProperty(job.ToString());
                if (jobFlag != null)
                {
                    foreach (var row in GameDataService.Instance.GetSheet<Item>())
                    {
                        if (row.ModelMain == 0)
                            continue;

                        var slot = row.EquipSlotCategory.ValueNullable;
                        if (!slot.HasValue || (offhand ? slot.Value.OffHand : slot.Value.MainHand) != 1)
                            continue;

                        var category = row.ClassJobCategory.ValueNullable;
                        if (!category.HasValue || !(bool)jobFlag.GetValue(category.Value) || row.Name.ExtractText().Length == 0)
                            continue;

                        var level = row.LevelItem.RowId;
                        if (best == 0 || level > bestLevel)
                        {
                            best = row.RowId;
                            bestLevel = level;
                        }
                    }
                }

                FallbackWeapons[(job, offhand)] = best;
                return best;
            }
        }

        // 将当前物品数据转成原生更新包，供模拟切职后还原装备的完整数据（镶嵌等）。
        internal static unsafe InventoryItemPacket CaptureEquippedItem(ushort slot)
        {
            var item = InventoryManager.Instance().GetInventoryContainer(InventoryType.EquippedItems).GetInventorySlot(slot);
            var packet = new InventoryItemPacket
            {
                InventoryType = (ushort)InventoryType.EquippedItems,
                Slot = slot,
                Quantity = item.GetQuantity(),
                ItemId = item.ItemId,
                CrafterContentId = item.CrafterContentId,
                ItemFlags = item.Flags,
                Condition = item.Condition,
                SpiritbondOrCollectability = item.SpiritbondOrCollectability,
                GlamourId = item.GlamourId
            };
            var materia = item._materia.Get();
            var grades = item._materiaGrades.Get();
            var stains = item._stains.Get();
            for (var i = 0; i < materia.Length; i++)
            {
                packet._materia[i] = materia[i];
                packet._materiaGrades[i] = grades[i];
            }
            for (var i = 0; i < stains.Length; i++)
                packet._stains[i] = stains[i];
            return packet;
        }

        internal static unsafe bool TryApply(Job job, ref CommonSpawnData common)
        {
            if (!Sets.TryGetValue(job, out var set))
                return false;

            ResolveSetWeapons(job, set.MainhandItemId, set.OffhandItemId, out var mainhandItemId, out var offhandItemId);
            var (mainhand, offhand, _, _) = GetWeapons(mainhandItemId, offhandItemId);
            common.MainhandWeaponModel = mainhand;
            common.OffhandWeaponModel = offhand;

            // 已逐件核对：每套五件护甲均使用相同模型编号、变体 1。旧格式的高字节是第一染色。
            var armor = (uint)set.ArmorId | 1u << 16;
            fixed (uint* equipment = common.Equipment)
            fixed (byte* stain2 = common.ModelStain2)
            {
                for (var i = 0; i < 5; i++)
                {
                    equipment[i] = armor;
                    stain2[i] = 0;
                }
            }
            return true;
        }

    }
}
