using Simulant.Content.U6a.ActionDefs;
using Simulant.Content.U6a.Presets;
using Simulant.Content.U6a.StatusDefs;
using Simulant.Simulation.Timeline;

namespace Simulant.Content.U6a.Mechanics
{
    internal static class 阿斯卡隆冰焰
    {
        internal static SimTimeline Build(U6aPreset preset, double hit, bool ice, float heading, string name)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var action = ice ? Actions.阿斯卡隆之冰 : Actions.阿斯卡隆之焰;
            timeline.At(0.933, () => scene.ThordanP7.SetStatus(Statuses.冰火武器特效, ice ? (ushort)0x12B : (ushort)0x12A),
                "龍威騎神武器亮起冰火特效");
            timeline.At(hit - 0.04, () => scene.ThordanP7.RemoveStatus(Statuses.冰火武器特效), "移除武器冰火特效");
            var label = name + (ice ? "／阿斯卡隆之冰（月環）" : "／阿斯卡隆之焰（鋼鐵）");
            timeline.At(hit, () => scene.Run(preset.Avoid(label, action, U6aPreset.Center, heading)), "鋼鐵或月環結算");
            return timeline;
        }
    }
}
