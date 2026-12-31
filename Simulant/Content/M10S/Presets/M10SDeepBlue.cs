using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>二選一的隨機機制要不要固定。</summary>
    public enum M10SEither { Any, First, Second }

    /// <summary>繁中服分支：火紅離場後，只有深藍一隻首領。</summary>
    [PhaseSelectionOrder(2)]
    internal sealed class M10SDeepBlue : M10SPreset
    {
        internal override M10SSection Section => M10SSection.DeepBlue;
        public override string Name => "2 深藍單獨";
        public override string Description => "深藍上場到第二次鬥志昂揚。\n\n" +
            "驚濤駭浪：深藍用連線標出浪從哪一側來。\n" +
            "破勢乘浪：深藍佔左、中、右其中一道衝過全場，同時全場被大浪推 10 公尺。面向浪，MT 組偏左、ST 組偏右，靠浪那一側站，避開深藍那一道。\n" +
            "推完接分散（小水球八顆）或兩組分攤（大水球兩顆）。\n" +
            "旋水：以深藍為中心八方站位。雙重打原位，要移到兩道之間；反向打原位兩側，留在原地。\n" +
            "深海衝擊：打離深藍最遠的人，由 MT 站遠承受，會被推開 10 公尺。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new ComboBoxOption<M10SEither>(nameof(Splash), "乘浪之後", M10SEither.Any, new Map<M10SEither>
            {
                [M10SEither.Any] = "隨機", [M10SEither.First] = "分散", [M10SEither.Second] = "分攤"
            }),
            new ComboBoxOption<M10SEither>(nameof(Spin), "旋水", M10SEither.Any, new Map<M10SEither>
            {
                [M10SEither.Any] = "隨機", [M10SEither.First] = "雙重", [M10SEither.Second] = "反向"
            }),
            WaveOption(nameof(Wave), false),
            LaneOption(nameof(Lane), 0)
        };

        [SimOption] public int Wave { get; set; }
        [SimOption] public int Lane { get; set; }
        [SimOption] public M10SEither Splash { get; set; }
        [SimOption] public M10SEither Spin { get; set; }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(WaveData.Clock(WaveData.BlueReturn, Math.PI, slot, 6), 0.6f);

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixWave(0, Wave, Lane);
            if (Splash != M10SEither.Any)
                Rolled.Spread[0] = Splash == M10SEither.First;
            if (Spin != M10SEither.Any)
                Rolled.DoubleDip[0] = Spin == M10SEither.First;
        }

        protected internal override void EnterSection(M10SSection section)
        {
            base.EnterSection(section);
            // 火紅還在場上，1 秒後才跳走。
            Appear(Red, Scene.Center, Math.PI, follow: EnmityFollowMode.FacingOnly);
        }

        // 深藍會跟著坦克走，八方以牠現在的位置為準；靠場邊時收在場內。
        private Vector2 Around(int slot, float distance = WaveData.SpinDistance, double turn = 0)
        {
            var spot = WaveData.Clock(Blue.Entity.IsTargetable ? Blue.Pos : WaveData.BlueReturn, Math.PI, slot, distance, turn);
            return new Vector2(Math.Max(81, Math.Min(119, spot.X)), Math.Max(81, Math.Min(119, spot.Y)));
        }

        private int Soaker => IsAlive(0) ? 0 : 1;

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(87.07), () =>
            {
                Jump(Red, 46456, new Vector2(100, 92.5f), Math.PI); // 落點〔FF Logs〕
            }, "火紅跳走");
            timeline.At(T(87.9), () =>
            {
                Leave(Red);
                Appear(Blue, WaveData.BlueReturn, 0, targetable: false);
                MoveAll(slot => Spot(Around(slot, 6), 0.8f), (T(89), T(91)), T(M10SSchedule.TakeOff[0]) + 4);
            }, "深藍上場");
            timeline.At(T(91.12), () =>
            {
                Appear(Blue, WaveData.BlueReturn, Math.PI);
                Scene.SetCombatTarget(Blue);
            }, "深藍可以選中");
            foreach (var at in M10SSchedule.BlueAutos)
                timeline.At(T(at), () => AutoAttack(48640, Blue), "深藍普攻");

            AddWave(timeline, 0, 0);

            double spin = T(M10SSchedule.SpinHit[0]), splash = T(M10SSchedule.SplashOrSlab[0]);
            timeline.At(splash + 0.3, () =>
            {
                Scene.SetCombatTarget(Blue);
                MoveAll(slot => Spot(Around(slot), 0.2f), (splash + 2.5, spin - 1.5), spin + 0.1);
            }, "以深藍為中心八方站位");
            timeline.At(spin - 3, () =>
            {
                Blue.FollowTopEnmity = EnmityFollowMode.Disabled;
                // 前面算站位時深藍還在追坦克，站定之後要照牠最後的位置校正，否則扇形的角度會偏。
                MoveAll(slot => Spot(Around(slot), 0.15f), (spin - 2.1, spin - 1.1), spin + 0.1, urgent: true);
            }, "深藍固定面向，校正八方站位");
            AddSpin(timeline, 0, () => AliveSlots.ToArray(), twice =>
                MoveAll(slot => Spot(Around(slot, turn: twice ? WaveData.SpinStep : 0), 0.15f), (spin + 0.7, spin + 1.6), spin + 2.7, urgent: true));
            timeline.At(spin + 2.8, () =>
            {
                var hold = T(M10SSchedule.DeepImpactHit[0]) + 0.1;
                FaceTank(Blue);
                for (var slot = 0; slot < 8; slot++)
                    if (slot != Soaker)
                        Move(slot, Spot(Blue.Pos + new Vector2(0, -2.5f), 1), (spin + 4.5, hold - 2.5), hold);
            }, "其他人靠近深藍");
            // 起讀後深藍就不追了，MT 這時才走，不會把牠帶偏。站到場地中間偏南，被推開後還在場內。
            timeline.At(T(M10SSchedule.DeepImpact[0]) + 0.1, () => Move(Soaker, Spot(Blue.Pos + new Vector2(0, 9.5f), 0.3f),
                (T(M10SSchedule.DeepImpact[0]) + 1.8, T(M10SSchedule.DeepImpactHit[0]) - 1.6), T(M10SSchedule.DeepImpactHit[0]) + 0.1, urgent: true), "MT 站最遠");
            AddDeepImpact(timeline, 0, () => AliveSlots.ToArray());
            timeline.At(T(M10SSchedule.DeepImpactHit[0]) + 0.8, () => MoveAll(slot => Spot(Around(slot, 6), 0.8f),
                (T(M10SSchedule.DeepImpactHit[0]) + 2, T(M10SSchedule.DiversDareHit[1]) - 1), T(M10SSchedule.DiversDareHit[1]) + 0.5), "回到深藍旁");
            AddDiversDare(timeline, 1, red: false, blue: true);
        }
    }
}
