using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播時把現在生成的敵人對到紀錄裡的敵人（繁中服分支新增）。實體編號每次不同，
    /// 所以用（BNpcBase、BNpcName）分類，同一類依出現順序配對：現在第 n 個出現的對紀錄第 n 個。
    /// </summary>
    internal sealed class ReplayEnemyMap
    {
        private readonly object _gate = new object();
        private readonly Dictionary<(uint BaseId, uint NameId), List<string>> _recorded = new Dictionary<(uint, uint), List<string>>();
        private readonly Dictionary<uint, string> _byLive = new Dictionary<uint, string>();
        private readonly Dictionary<string, uint> _byReference = new Dictionary<string, uint>();

        /// <param name="recorded">紀錄裡第一次出現的敵人（EN 行），依檔案順序。</param>
        internal ReplayEnemyMap(IEnumerable<EnemyEntry> recorded)
        {
            foreach (var enemy in (recorded ?? new EnemyEntry[0]).Where(entry => entry?.Reference != null).OrderBy(entry => entry.T))
            {
                var key = (enemy.BaseId, enemy.NameId);
                if (!_recorded.TryGetValue(key, out var list))
                    _recorded[key] = list = new List<string>();
                if (!list.Contains(enemy.Reference))
                    list.Add(enemy.Reference);
            }
        }

        /// <summary>
        /// 傳回這個敵人在紀錄裡的參照；同一個敵人再問一次傳回同一個；對不到時為 null。
        /// </summary>
        /// <param name="candidate">紀錄裡的參照是否可以配對（例如從段落開始時排除已經消失的敵人）；null 表示都可以。</param>
        internal string Match(uint liveId, uint baseId, uint nameId, Func<string, bool> candidate = null)
        {
            lock (_gate)
            {
                if (_byLive.TryGetValue(liveId, out var known))
                    return known;

                if (!_recorded.TryGetValue((baseId, nameId), out var list))
                    return null;

                foreach (var reference in list)
                {
                    if (_byReference.ContainsKey(reference) || candidate != null && !candidate(reference))
                        continue;

                    _byLive[liveId] = reference;
                    _byReference[reference] = liveId;
                    return reference;
                }

                return null;
            }
        }

        /// <summary>
        /// 紀錄裡和這個參照同一類的其他敵人。從段落開始時，重複使用的一批小怪或武器出現順序可能和從頭播不同，
        /// 配對會互換；外觀相同，位置對得上任何一個就不算差異。
        /// </summary>
        internal IReadOnlyList<string> Peers(string reference)
            => _recorded.Values.Where(list => list.Contains(reference)).SelectMany(list => list).Where(item => item != reference).ToArray();

        /// <summary>已經配對過的敵人在紀錄裡的參照（不會新配對）。</summary>
        internal bool TryReference(uint liveId, out string reference)
        {
            lock (_gate)
                return _byLive.TryGetValue(liveId, out reference);
        }

        internal bool TryLive(string reference, out uint liveId)
        {
            lock (_gate)
                return _byReference.TryGetValue(reference ?? string.Empty, out liveId);
        }
    }
}
