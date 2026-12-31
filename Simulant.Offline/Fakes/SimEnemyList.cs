using System.Collections.Generic;

namespace Simulant.Core.Entity
{
    /// <summary>敵對清單只是畫面，離線時不處理。</summary>
    internal sealed class SimEnemyList
    {
        internal SimEnemyList(PluginHost host) { }
        internal bool HasPendingCleanup => false;
        internal void StartLettersAt(char letter) { }
        internal void Refresh(uint playerId, IReadOnlyList<(uint EntityId, byte Enmity)> enemies) { }
        internal void Restore() { }
    }
}
