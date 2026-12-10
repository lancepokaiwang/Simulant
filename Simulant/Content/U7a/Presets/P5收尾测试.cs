using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.01)]
    internal sealed class P5收尾测试 : P5完整
    {
        public override string Name => "P5 收尾測試";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "從失樂園讀條開始，檢查 P5 的過本收尾。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            U7aExerciseOptions.Player(),
            new CheckBoxOption(nameof(UseNativeClearEvent), "播放原生過場（測試）", false,
                "開啟防火牆後，按回放執行副本過本 Event。")
        };

        private const byte ClearEventType = 0x0D;
        private uint _clearEventId;

        [SimOption] public bool UseNativeClearEvent { get; set; }

        public P5收尾测试() : base(1)
        {
        }

        protected override double OpeningLeadIn => 0;

        protected override void SchedulePrelude()
        {
            Eden.Pandora.Entity.SetNetworkVitals(4_419_532);
            Eden.Pandora.SetTargetable(true);
            Eden.EntityManager.ShowLimitBreakGauge(Eden.Party[Self], 3, 30_000);
        }

        protected override SimTimeline BuildExercise() => ParadiseLost();

        protected override void StartClearTransition()
        {
            if (!UseNativeClearEvent)
            {
                base.StartClearTransition();
                return;
            }

            if (!_host.FirewallService.IsEnabled)
                throw new InvalidOperationException("播放原生過場測試需要開啟防火牆。");

            var eventId = _host.ZoneService.ContentDirectorId;
            if (eventId == 0 || !PacketDispatcher.EventHandlersReady)
                throw new InvalidOperationException("當前副本的原生過場入口未就緒。");

            // 国服 7.58 两份回放的 EventStart 与 EventPlay8 参数一致。
            var playerId = (ulong)Eden.Party[Self].Id;
            _clearEventId = eventId;
            PacketDispatcher.HandleEventStartPacket(eventId, playerId, ClearEventType, 1, 1);
            PacketDispatcher.HandleEventPlayPacket(playerId, eventId, 3, 0x08502403,
                new uint[] { 3560, 1, 18, 0, 0 });
        }

        protected override void FinishClearTransition(uint frames)
        {
            if (!UseNativeClearEvent)
            {
                base.FinishClearTransition(frames);
                return;
            }

            if (_clearEventId != 0)
            {
                PacketDispatcher.HandleEventFinishPacket(_clearEventId, ClearEventType, 1, 1);
                _clearEventId = 0;
            }
        }
    }
}
