using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Presets
{
    // 試作（繁中服分支新增）：只用來確認模擬器能不能載入這張地圖、生成首領並播放讀條。
    // 確認之後會由正式的預設取代。
    [PhaseSelectionOrder(0)]
    internal sealed class SpawnTest : SimPresetBase
    {
        internal override SimScene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => Scene.TerritoryId;
        public override string Name => "試作：載入與首領";
        public override string Author => "Claude";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override int Level => 100;
        public override string Description => "試作，用來確認這個副本能不能做。\n\n" +
            "開始後會在場地北側生成首領「永恆黑暗」，3 秒後讀一次青藍衝擊（5.7 秒），讀完不會有傷害與判定，20 秒後結束。\n\n" +
            "請看：地圖是否正常載入、首領的外觀與位置是否正確、讀條列與技能名稱是否出現。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>();

        protected override void BuildTimeline(SimTimeline timeline)
            => timeline.At(0, () =>
            {
                CurrentScene.PrepareSoloParty();
                ((Scene)CurrentScene).PrepareNecron(boss =>
                {
                    _host.LogSim($"試作：首領已生成，位置 {boss.Pos}。");
                    var mechanic = new SimTimeline()
                        .At(3, () => boss.Cast(ActionId.青藍衝擊_讀條, castTime: 5.7f, executeOnFinish: false), "青藍衝擊讀條")
                        .At(20, () =>
                        {
                            CurrentScene.EntityManager.Delete(boss);
                            _host.LogSim("試作結束，可停止模擬。");
                            NotifyExerciseCompleted();
                        }, "試作結束");
                    Play(mechanic);
                });
            }, "生成首領");
    }
}
