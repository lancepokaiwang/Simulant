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
        internal static PhaseData TerritoryDefaults { get; } = new PhaseData("自動讀取", 0, 0, Enumerable.Empty<ushort?>()) { ReadsTerritory = true };

        /// <summary>繁中服分支：音樂與場地效果照區域資料讀取。</summary>
        internal bool ReadsTerritory { get; private set; }

        /// <summary>
        /// 繁中服分支：音樂與場地效果照區域資料，天氣由副本指定。
        /// 自動讀取取第一個大於 2 的天氣，有些副本的開場其實是天氣 2（阿卡狄亞零式登天鬥技場 重量級1~4 都是）。
        /// </summary>
        internal static PhaseData TerritoryWithWeather(byte weather)
            => new PhaseData("自動讀取（指定天氣）", weather, 0, Enumerable.Empty<ushort?>()) { ReadsTerritory = true };

        public override string ToString()
            => $"[階段] {Name}";

        private static Dictionary<int, Type> _territoryCache = null;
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
                    .Where(phaseField => !phaseField.IsDefined(typeof(IgnoreAttribute), inherit: false))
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
