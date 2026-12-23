using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Simulant.Core;
using Simulant.Content.NecronEx.Presets;
using Simulant.Content.U7a.Presets;
using Simulant.Content.U5a.Presets;
using U7b = Simulant.Content.U7b.Presets;
using U6a = Simulant.Content.U6a.Presets;

namespace Simulant.Simulation
{
    // Each row identifies a single mechanic and its containing exercises.
    // A field is named by the mechanic, with optional phase and full-run aliases.
    internal static class MechanicOptions
    {
        private sealed class Group
        {
            internal Type Source, Phase, Full;
            internal Type[] Extra;
            internal string[] Fields;
        }

        private static Group Link<T, TPhase>(string fields, Type full = null, params Type[] extra) => new Group
        {
            Source = typeof(T), Phase = typeof(TPhase), Full = full ?? typeof(全程),
            Extra = extra, Fields = fields.Split(' ')
        };

        private static readonly Group[] Groups =
        {
            Link<P1完整,P1完整>("KillTime"),
            Link<P10旋风破,P1完整>("Variant StackRole FirstPowderMark:FirstPowderMark:P1FirstPowderMark"),
            Link<P11乐园绝技,P1完整>("Variant StackRole Fidget"),
            Link<P12b光轮召唤,P1完整>("Variant Layout ConeVariant ConeStackRole"),
            Link<P13罪壤断,P1完整>("SouthQueue:SouthQueue:P1SouthQueue EastWest::P1EastWest"),
            Link<P15踩塔,P1完整>("Line Side SecondPowderMark:SecondPowderMark:P1SecondPowderMark"),
            Link<P20四剑斩,P2完整>("Handling:SlapHandling:P2SlapHandling"),
            Link<P21钻石星尘,P2完整>("JpStyle:JpStyle:P2JpStyle JpBothCounterclockwise::P2BothCounterclockwise"),
            Link<P22镜中奇遇,P2完整>("BlueDirection RedAssignment::P2RedAssignment"),
            Link<P23光之失控,P2完整>("Strategy::P2LightRampant Assignment"),
            Link<P31时间压缩绝,P3完整>("Solution::P3Relativity SideRule::P3RelativitySide Initial NorthDirection"),
            Link<P32启示,P3完整>("Solution::P3Apocalypse SwapMeleeSpread::P3SwapMelee SwapRangedSpread::P3SwapRanged HalfReference::P3HalfReference Half::P3Half BaitTank::P3BaitTank DanceInvulnerable::P3DanceInvulnerable Initial EqualGroups StartDirection Rotation"),
            Link<P41光与暗的龙诗,P4完整>("Solution::P4Darklit HourglassSwap::P4HourglassSwap SquareSwap::P4SquareSwap TankBait::P4TankBait WaterSwap::P4WaterSwap Initial WaterRows Wing"),
            Link<P42时间结晶,P4完整>("Solution::P4Crystal RedPriority::P4RedPriority InitialDebuff Wave Purple AkhMornGroups::P4AkhMorn SelfMark::P4SelfMark"),
            Link<P5完整,P5完整>("ClearEnding"),
            Link<P51光尘之剑,P5完整>("CenterDir4 FirstLineDir4 RotateDirection"),
            Link<P52复乐园,P5完整>("TowerRule::P5TowerRule TowerGroups::P5TowerGroups Wait::P5Wait FirstTower Rotation Wings"),
            Link<P53星灵之剑,P5完整>("Order::P5PolarizingOrder Facing"),
            Link<U7b.P52癫狂交响曲,U7b.P5完整>("Spread", typeof(U7b.P5完整)),
            Link<U7b.P53三星,U7b.P5完整>("TowerOrder IdleClockwise", typeof(U7b.P5完整)),
            Link<U7b.P54混沌末世,U7b.P5完整>("EnableAuxiliaryLines LeftExaFlareOrder RightExaFlareOrder", typeof(U7b.P5完整)),
            Link<U6a.P71百京核爆剑,U6a.P7完整>("FireStrategy BaitOrder", typeof(U6a.P7完整)),
            Link<U6a.P72死亡轮回剑,U6a.P7完整>("TowerGroups BaitOrder", typeof(U6a.P7完整)),
            Link<U6a.P73十亿核爆剑,U6a.P7完整>("BaitOrder", typeof(U6a.P7完整)),
            Link<BlueShockwave,FrontHalf>("Tanks:Tanks:Tanks", typeof(FullFight), typeof(BackHalf), typeof(PanicCombo)),
            Link<ColdGrip,FrontHalf>("Side", typeof(FullFight), typeof(BackHalf), typeof(GraspCombo)),
            Link<FearOfDeath,FrontHalf>("Pattern", typeof(FullFight), typeof(BackHalf)),
            Link<MementoMori,FrontHalf>("Side Row", typeof(FullFight), typeof(BackHalf), typeof(PanicCombo)),
            Link<SoulReaping,FrontHalf>("Wave:SecondWave", typeof(FullFight)),
            Link<GrandCross,BackHalf>("First", typeof(FullFight)),
            Link<SoulChain,BackHalf>("StartFrom Wave Hint:Hint:Hint", typeof(FullFight)),
            Link<GraspCombo,BackHalf>("Pattern", typeof(FullFight)),
            Link<RingCombo,BackHalf>("Pattern Stored Wave", typeof(FullFight)),
            Link<TeaP4,TeaP4>("CommandRule AlphaGroups", typeof(TeaFullRun))
        };

        private static string Saved(Configuration config, Type source, string field)
            => config.Presets.Find(p => p.Id == source.FullName)?.Options.Find(o => o.Name == field)?.Value;

        internal static void Bind(SimPresetBase owner, List<SimOptionBase> options)
        {
            var type = owner.GetType();
            if (owner is NecronPreset && options.Any(o => o.PropertyName == "PlayerSlot"))
                options.Insert(1, NecronPreset.IncomingOption());
            if (type == typeof(全程))
                options.Single(o => o.PropertyName == "StrategyMode").LegacyOnly = true;
            var linked = new List<SimOptionBase>();
            foreach (var group in Groups)
            {
                var single = type == group.Source;
                if (!single && type != group.Phase && type != group.Full && !group.Extra.Contains(type)) continue;
                var child = single ? owner : (SimPresetBase)Activator.CreateInstance(group.Source);
                var originals = single ? options : child.Options;
                foreach (var field in group.Fields)
                {
                    var names = field.Split(':');
                    var key = names[0];
                    var source = originals.Single(o => o.PropertyName == key);
                    var phase = names.Length > 1 && names[1].Length > 0 ? names[1] : null;
                    var full = names.Length > 2 ? names[2] : null;
                    var alias = type == group.Full ? full : phase;
                    // 舊版用顯示文字共用選項。巨手和儲存技能有同名但可選範圍不同的欄位。
                    var legacyKey = (group.Source == typeof(GraspCombo) || group.Source == typeof(RingCombo))
                        && (key == "Pattern" || key == "Stored") ? null : source.ShareKey;
                    var local = single ? source : alias == null ? null : options.Single(o => o.PropertyName == alias);
                    if (!single && local != null) options.Remove(local);
                    var item = single ? source : source.CloneAs(alias ?? $"Linked_{group.Source.Name}_{key}", source.Caption);
                    var sourceType = group.Source;
                    if (type == typeof(全程) && key == "KillTime")
                        item = source.CloneAs(item.PropertyName, "血量歸零秒數（全程至少 150 秒）");
                    item.LinkedKey = $"mechanic/{sourceType.Name}/{key}";
                    item.LegacyValue = (config, territory) =>
                        Saved(config, sourceType, key)
                        ?? (sourceType == typeof(P21钻石星尘) && key == "JpStyle" ? Saved(config, typeof(P22镜中奇遇), key) : null)
                        ?? (phase == null ? null : Saved(config, group.Phase, phase))
                        ?? (phase == null ? null : group.Extra.Select(t => Saved(config, t, phase)).FirstOrDefault(v => v != null))
                        ?? (full == null ? null : Saved(config, group.Full, full))
                        ?? (legacyKey == null ? null : SharedOptionStore.Find(config.SharedOptions, territory, legacyKey))
                        ?? TcDefaults.Find(sourceType.Name, key)
                        ?? source.SerializeCurrentDefault();
                    item.Section = single ? "機制設定 · 各層同步" : child.Name;
                    if (!single && type == typeof(全程))
                        item.Page = group.Phase.Name.Substring(0, 2);
                    linked.Add(item);
                }
            }

            if (type == typeof(P22镜中奇遇))
            {
                var style = options.Single(o => o.PropertyName == "JpStyle");
                var shared = new P21钻石星尘().AllOptions.Single(o => o.PropertyName == "JpStyle");
                style.LinkedKey = shared.LinkedKey;
                style.LegacyValue = shared.LegacyValue;
                style.Section = "機制設定 · 各層同步";
                linked.Add(style);
            }
            foreach (var item in linked) options.Remove(item);
            options.AddRange(linked);
            foreach (var item in options)
                if (item.PropertyName == "PlayerSlot" || item.PropertyName == "DemoMode" ||
                    item.PropertyName == "Countdown" || item.PropertyName == "StartPhase" || item.PropertyName == "StartSection")
                    item.LinkedKey = $"launch/{type.FullName}/{item.PropertyName}";
        }

        internal static T Read<T>(Configuration config, SimPresetBase source, string property, T fallback)
        {
            var option = source.AllOptions.Single(o => o.PropertyName == property);
            var value = option.SharedValue(config, source.TerritoryId);
            if (value == null) return fallback;
            try { return (T)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(value); }
            catch (Exception error) when (error is ArgumentException || error is FormatException || error is NotSupportedException)
            { return fallback; }
        }
    }
}
