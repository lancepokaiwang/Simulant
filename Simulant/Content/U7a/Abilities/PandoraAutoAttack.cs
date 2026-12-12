using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.U7a.Abilities
{
    internal static class PandoraAutoAttack
    {
        private const int FirstHelper = 4;
        internal const int NextHelperIndex = FirstHelper + 2;

        internal static void Add(SimTimeline timeline, Scene scene, double start, double hit)
        {
            timeline.At(start, () => scene.Pandora.ExecuteActionEffect(ActionId.AA_P5动作,
                scene.Pandora, scene.PandoraHeading, null, 1, 0.2f), "潘多拉雙坦普攻起手");
            timeline.At(hit - 0.12, () =>
            {
                scene.PlaceHelper(FirstHelper, Scene.Center, scene.PandoraHeading);
                scene.PlaceHelper(FirstHelper + 1, Scene.Center, scene.PandoraHeading);
            }, "普攻輔助施法者轉向");
            timeline.At(hit, () =>
            {
                var targets = scene.Pandora.GetPartyEnmityOrder();
                for (var index = 0; index < Math.Min(2, targets.Length); index++)
                    scene.Helpers[FirstHelper + index].ExecuteActionEffect(ActionId.AA_P5结算, targets[index], scene.PandoraHeading, null, 1, 0.6f);
            }, "雙坦普攻結算");
        }
    }
}
