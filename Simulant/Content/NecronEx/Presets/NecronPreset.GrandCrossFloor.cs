using System;
using System.Numerics;
using Simulant.Content.NecronEx.Data;
using Simulant.Core;

namespace Simulant.Content.NecronEx.Presets
{
    internal abstract partial class NecronPreset
    {
        // The client continuously restores the original layer. A local ground
        // effect marks the fall boundary without changing layout or collision.
        private object _floorEffect;

        protected void SetGrandCrossFloor(bool broken)
        {
            var root = Root;
            if (broken == (root._floorEffect != null)) return;
            try
            {
                if (!broken)
                {
                    VfxManager.Remove(root._floorEffect);
                    root._floorEffect = null;
                    _host.LogSim("[大十字地板] 已移除圓形邊界。");
                    return;
                }
                var zone = _host.ZoneService;
                if (!_host.FirewallEnabled || zone?.IsInSimulatedTerritory != true ||
                    zone.ContentDirectorId != Scene.DirectorId) return;
                root._floorEffect = new object();
                VfxManager.ShowOmen(GrandCrossData.FloorOmen, new Vector3(GrandCrossData.Center, 0),
                    0, GrandCrossData.FloorScale, 3600, root._floorEffect);
                _host.LogSim("[大十字地板] 已建立月環邊界，半徑 9。");
            }
            catch (Exception ex)
            {
                _host.LogWarning("[大十字地板] 邊界特效失敗：" + ex.Message);
            }
        }
    }
}
