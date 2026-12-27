using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>
    /// 繁中服分支（試作）：確認能記下八人的位置與外觀、生成分身，再由分身在原位重演攻擊。
    /// 重演的順序、間隔與每個分身都放同一招是〔自訂〕；技能編號與範圍來自〔BossMod〕。
    /// </summary>
    internal sealed class PrototypeP0 : SimPresetBase<Scene>
    {
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => Scene.Territory;
        public override string Name => "試作 C：林德布魯姆（分身重演）";
        public override string Author => "Lance Wang";
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override int Level => 100;
        public override string Description => "技術試作，只有國際服能執行。技能順序是自訂的，場地是區域預設的樣子，不是後半場地。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };

        protected override int HelperCount => 8;

        private const int PartySize = 8;

        private static readonly ActionDef Staging = new ActionDef(46305);
        private static readonly ActionDef Reenactment = new ActionDef(46316);
        private static readonly ActionDef FirefallSplashReplay = new ActionDef(46317);

        private readonly SimActor[] _shadows = new SimActor[PartySize];
        private readonly Vector2?[] _recorded = new Vector2?[PartySize];

        protected override void OnStart()
        {
            Scene.PrepareBoss();
            PositionParty(RecordPosition, Scene.Center);
            StartCombat(() => Scene.Boss.SetPartyEnmity(100, 90, 12, 12, 15, 15, 15, 15), Begin);
        }

        private void Begin()
        {
            Scene.EntityManager.IdleAreaFilter = position => Vector2.Distance(position, Scene.Center) <= 18.5f;
            Scene.Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            var timeline = Build();
            BeginTimeline();
            PlayFromOrigin(timeline);
        }

        private SimTimeline Build()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(RecordPosition, (1, 3), 6.2), "站到記錄位置");
            timeline.At(2, () => Scene.Boss.Cast(Staging), "分身登場讀條");
            timeline.At(6, RecordParty, "記下位置並生成分身");
            timeline.At(8, () => MoveAll(SafePosition, (10, 14), 21), "離開分身");
            timeline.At(11, () => Scene.Boss.Cast(Reenactment), "重演讀條");
            timeline.At(16.5, () => Replay(0), "重演第一輪");
            timeline.At(19.5, () => Replay(1), "重演第二輪");
            timeline.At(23, RemoveShadows, "分身消失");
            timeline.At(25, Complete, "試作結束");
            return timeline;
        }

        private void RecordParty()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var index = slot;
                var member = Scene.Party[index];
                _recorded[index] = member.Pos;
                Scene.EntityManager.SpawnNetworkBNpc(Scene.UnderstudyOf(member), shadow => _shadows[index] = shadow);
            }
        }

        /// <summary>第一輪是偶數位子的分身，第二輪是奇數位子；每個分身在自己記下的位置放 5 公尺圓形。</summary>
        private void Replay(int wave)
        {
            for (var slot = wave; slot < PartySize; slot += 2)
                if (_recorded[slot] is Vector2 position)
                    Scene.Run(Avoid("分身重演", FirefallSplashReplay, position));
        }

        private void RemoveShadows()
        {
            for (var slot = 0; slot < PartySize; slot++)
            {
                if (_shadows[slot]?.IsActive == true)
                    _shadows[slot].Despawn();
                _shadows[slot] = null;
            }
        }

        private static SimPosition RecordPosition(int slot) => SimPosition.Ellipse(M12SPrototypeData.Record(slot), 0.3f);

        private static SimPosition SafePosition(int slot) => SimPosition.Ellipse(M12SPrototypeData.Safe, 2);
    }
}
