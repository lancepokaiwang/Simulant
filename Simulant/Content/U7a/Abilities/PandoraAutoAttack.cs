using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;

namespace Simulant.Content.U7a.Abilities
{
    internal static class PandoraAutoAttack
    {
        private const int FirstHelper = 4;
        internal const int NextHelperIndex = FirstHelper + 2;

        // 繁中服分支（2026-12-15）：首領傷害。preset 是這一段所屬的預設（給 IncomingHit 用）；沒給或沒勾選首領傷害時不做事，行為不變。
        internal static void Add(SimTimeline timeline, Scene scene, double start, double hit, U7aPreset preset = null)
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
                // 〔FF Logs〕普攻 40115（0x9CB3）：潘多拉放 0x9CB2，輔助角色對仇恨前兩名結算，9 場紀錄全部打坦克。不算出招（資料的 Autos）。
                preset?.IncomingHit(ActionId.AA_P5结算, targets.Take(2));
            }, "雙坦普攻結算");
        }
    }
}
