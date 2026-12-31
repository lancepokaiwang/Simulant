using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;

namespace Simulant.Core.Party
{
    /// <summary>遊戲內的小隊清單只是畫面，離線時不處理。</summary>
    internal sealed class SimPartyService
    {
        private object _owner;
        internal SimPartyService(PluginHost host) { }
        internal bool IsOwnedBy(object owner) => _owner != null && ReferenceEquals(_owner, owner);
        internal void Show(object owner, IReadOnlyList<SimActor> members) => _owner = owner;
        internal void RemoveMember(object owner, uint id) { }
        internal void SetEnmity(object owner, uint targetId, IReadOnlyList<SimActor> members, IReadOnlyList<int> enmity) { }
        internal void RefreshEnmity(object owner) { }
        internal static IntPtr GetSelectedTarget(bool preferSoftTarget = false) => IntPtr.Zero;
        internal void Restore(object owner) => _owner = null;
        internal void RestoreAll() => _owner = null;
        internal void InvalidateWorld() => _owner = null;
    }
}
