using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Simulant.Core.Environment
{
    public class PhaseData
    {
        public readonly string Name;
        public readonly byte Weather;
        public readonly ushort BGM;
        /// <summary>Overrides the current territory's recommended spawn point for this phase.</summary>
        public virtual Vector3? Spawn => null;

        /// <summary>下标为地图效果槽位；值为 null 时跳过该槽位。</summary>
        public readonly IReadOnlyList<ushort?> MapEffectFlags;

        public PhaseData(string name, byte weather, ushort bgm, IEnumerable<ushort?> mapEffectFlags)
        {
            Name = name;
            Weather = weather;
            BGM = bgm;
            MapEffectFlags = mapEffectFlags.ToList();
        }

        public static PhaseData Empty => new PhaseData("無資料", 0, 0, Enumerable.Empty<ushort?>());
        internal static PhaseData TerritoryDefaults { get; } = new PhaseData("自動讀取", 0, 0, Enumerable.Empty<ushort?>());

        public override string ToString()
            => $"[階段] {Name}";

        private static Dictionary<int, Type> _territoryCache = null;

        /// <summary>
        /// 「自動讀取」時個別槽位改用的動畫（繁中服分支新增）。通用的預設是把當前場景有的槽位都播放 4，
        /// 少數副本有槽位在 4 時是特效開啟的樣子（例如極 永恆女王的紅色警報），由場景類別的靜態欄位
        /// <c>DefaultMapEffectOverrides</c>（槽位 → 動畫）指定。只改當前場景有的槽位。
        /// </summary>
        internal static void ApplyDefaultOverrides(int territoryId, ushort?[] flags)
        {
            var type = GetTerritoryType(territoryId);
            var field = type?.GetField("DefaultMapEffectOverrides", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
                return;
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            if (!(field.GetValue(null) is IReadOnlyDictionary<int, ushort> overrides))
                return;
            foreach (var pair in overrides)
                if (pair.Key >= 0 && pair.Key < flags.Length && flags[pair.Key].HasValue)
                    flags[pair.Key] = pair.Value;
        }

        private static Type GetTerritoryType(int territoryId)
        {
            _territoryCache = _territoryCache ?? Assembly.GetExecutingAssembly()
                .GetTypes()
                .Select(t => new
                {
                    Type = t,
                    Attr = t.GetCustomAttribute<SimTerritoryAttribute>()
                })
                .Where(x => x.Attr != null)
                .ToDictionary(x => x.Attr.TerritoryId, x => x.Type); // does not allow duplicated ids for now
            return _territoryCache.TryGetValue(territoryId, out var type) ? type : null;
        }

        public static List<PhaseData> GetPhases(int territoryId)
        {
            _territoryCache = _territoryCache ?? Assembly.GetExecutingAssembly()
                .GetTypes()
                .Select(t => new
                {
                    Type = t,
                    Attr = t.GetCustomAttribute<SimTerritoryAttribute>()
                })
                .Where(x => x.Attr != null)
                .ToDictionary(x => x.Attr.TerritoryId, x => x.Type); // does not allow duplicated ids for now

            var result = new List<PhaseData>();

            if (_territoryCache.TryGetValue(territoryId, out var typeOfTerritory))
            {
                RuntimeHelpers.RunClassConstructor(typeOfTerritory.TypeHandle);

                result.AddRange(typeOfTerritory
                    .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .Select(phaseField => new
                    {
                        Field = phaseField,
                        Attr = phaseField.GetCustomAttribute<PhaseSelectionOrderAttribute>()
                    })
                    .Where(x => x.Attr != null)
                    .OrderBy(x => x.Attr.SortIndex)
                    .Select(x => (PhaseData)x.Field.GetValue(null))
                );
            }

            return result;
        }
    }
}
