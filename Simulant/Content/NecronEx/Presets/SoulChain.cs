using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum SoulChainStart
    {
        Any, Second, Third, Fourth
    }

    // 極 永恆黑暗殲滅戰的「青藍連魂＋靈魂輪轉＋二重／四重青藍浪潮」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值與來源在 Data/SoulChainData.cs；站位沿用 Data/SoulReapingData.cs。
    [PhaseSelectionOrder(10)]
    internal sealed class SoulChain : NecronPreset
    {
        public override string Name => "10 青藍連魂＋靈魂輪轉＋青藍浪潮";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間、標記與站位取自實戰的 ACT 記錄檔（三次）。\n\n" +
            "首領用 14.7 秒依序把鋼鐵、月環、兩翼、辣尾存進輪盤的四格（順序隨機，每存一個身前出現一個標記）。" +
            "接著讀靈魂輪轉把輪盤轉到新的起點，再讀二重或四重青藍浪潮，然後從新的起點開始依序放出四個技能（相隔約 2.8 秒），" +
            "扇形分攤和第四個技能一起結算。\n\n" +
            "站位只有兩組：月環與兩翼站靠近首領的內側，鋼鐵與辣尾站遠離首領、偏兩側的外側；前三個技能照四人一組站，最後一個依二重／四重分組。\n\n" +
            "存入時輪盤上會依序出現一到四顆菱形（羅馬數字 I 到 IV），靈魂輪轉後輪盤會轉到新的起點：最下面那一格先放。" +
            "實戰中這些格子會跟著首領的動作擺動，這裡固定不動。需要的話可以勾選在聊天視窗提示釋放順序。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<SoulChainStart>(nameof(StartFrom), "靈魂輪轉後的起點", SoulChainStart.Any, new Map<SoulChainStart>
            {
                [SoulChainStart.Any] = "隨機",
                [SoulChainStart.Second] = "從第 2 個存入的開始（2→3→4→1）",
                [SoulChainStart.Third] = "從第 3 個存入的開始（3→4→1→2）",
                [SoulChainStart.Fourth] = "從第 4 個存入的開始（4→1→2→3）"
            }),
            new ComboBoxOption<SoulReapingWave>(nameof(Wave), "分攤", SoulReapingWave.Any, new Map<SoulReapingWave>
            {
                [SoulReapingWave.Any] = "隨機",
                [SoulReapingWave.Two] = "二重青藍浪潮（四人一組）",
                [SoulReapingWave.Four] = "四重青藍浪潮（兩人一組）"
            }),
            new CheckBoxOption(nameof(Hint), "在聊天視窗提示釋放順序", false,
                "練習用。勾選時，靈魂輪轉讀完後會在聊天視窗顯示接下來四個技能的順序；實戰要自己看輪盤。")
        };

        [SimOption] public SoulChainStart StartFrom { get; set; }
        [SimOption] public SoulReapingWave Wave { get; set; }
        [SimOption(IsOptional = true)] public bool Hint { get; set; }

        private const int FirstStoredHelper = 0;
        private const int FirstConeHelper = 2;
        private SoulKind[] _stored = Array.Empty<SoulKind>();
        private SoulKind[] _order = Array.Empty<SoulKind>();
        private int _startSlot;
        private bool _four;

        protected override double OpeningLeadIn => 3;

        // 兩個輔助施法者負責儲存的技能，四個負責扇形。
        public SoulChain() : base(6)
        {
        }

        protected override void PrepareExercise()
        {
            _stored = SoulChainData.Shuffle(Random);
            _startSlot = StartFrom == SoulChainStart.Any
                ? SoulChainData.StartSlots[Random.Next(SoulChainData.StartSlots.Length)]
                : (int)StartFrom;
            _order = SoulChainData.ReleaseOrder(_stored, _startSlot);
            _four = Wave == SoulReapingWave.Any ? Random.Next(2) == 0 : Wave == SoulReapingWave.Four;
        }

        protected override void PrepareAdditionalActors(Action ready) => AcquireWheel(ready);

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 96 + slot * 1.2f), 2.5f);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static string Names(IEnumerable<SoulKind> kinds) => string.Join(" → ", kinds.Select(SoulReapingData.Describe));

        /// <summary>第 index 個技能的站位：前三個照四人一組，最後一個依二重／四重分組。</summary>
        private SimPosition Spot(int slot, int index)
            => Spot(SoulReapingData.Position(slot, _order[index], index == _order.Length - 1 && _four), SoulReapingData.SpotRadius);

        protected override SimTimeline BuildExercise()
        {
            var tide = _four ? ActionId.四重青藍浪潮 : ActionId.二重青藍浪潮;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim($"青藍連魂：存入順序 {Names(_stored)}；輪轉後從第 {_startSlot + 1} 個開始，釋放順序 {Names(_order)}；" +
                        (_four ? "四重青藍浪潮（兩人一組）。" : "二重青藍浪潮（四人一組）。"));
                    CastBoss(ActionId.青藍連魂, SoulChainData.CastShown);
                }, "青藍連魂讀條")
                .At(SoulChainData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍連魂, Boss, null, null, 1, 0.6f), "青藍連魂讀條結算")
                .At(SoulChainData.SpinCastAt, () => CastBoss(ActionId.靈魂輪轉, SoulChainData.SpinCastShown), "靈魂輪轉讀條")
                .At(SoulChainData.SpinEffectAt, () =>
                {
                    Boss.ExecuteActionEffect(ActionId.靈魂輪轉, Boss, null, null, 1, 0.6f);
                    SetPointer(0);
                    ArrangeWheel(_startSlot);
                    if (Hint)
                        GameChat.SendEcho($"【提示】釋放順序：{Names(_order)}", playSound: false);
                }, "靈魂輪轉讀條結算，輪盤轉到新的起點")
                .At(SoulChainData.TideCastAt, () =>
                {
                    CastBoss(tide, SoulChainData.TideCastShown);
                    MoveAll(slot => Spot(slot, 0), SoulChainData.ReleaseCastAt[0] - 1.5, SoulChainData.ReleaseCastAt[0] + SoulChainData.ReleaseDelay + 0.1,
                        urgent: true);
                }, "青藍浪潮讀條，到第一個技能的安全位置")
                .At(SoulChainData.TideEffectAt, () => Boss.ExecuteActionEffect(tide, Boss, null, null, 1, 0.6f), "青藍浪潮讀條結算")
                .At(SoulChainData.WavesAt, () => ResolveBlightWaves(_four, FirstConeHelper), "分攤扇形結算")
                .At(SoulChainData.ClearAt, () => SetPointer(_order.Length), "輪盤消失")
                .At(SoulChainData.ClearAt + 1, Complete, "青藍連魂結束");

            for (var i = 0; i < SoulChainData.MarkerAt.Length; i++)
            {
                var index = i;
                timeline
                    .At(SoulChainData.MarkerAt[index], () => ShowSoulMarker(_stored[index]), $"存入第 {index + 1} 個技能的標記")
                    .At(SoulChainData.MarkerAt[index] + SoulChainData.SlotDelay, () => StoreWheelSlot(index), $"輪盤的第 {index + 1} 格存入技能");
            }

            for (var i = 0; i < SoulChainData.ReleaseCastAt.Length; i++)
            {
                var index = i;
                var castAt = SoulChainData.ReleaseCastAt[index];
                var hitAt = castAt + SoulChainData.ReleaseDelay;
                timeline
                    .At(castAt, () => CastStoredSoul(_order[index], FirstStoredHelper), $"第 {index + 1} 個技能讀條")
                    // 放出去的那一格消失，輪盤轉到下一格。
                    .At(castAt + SoulChainData.AdvanceDelay, () =>
                    {
                        ClearWheelSlot((_startSlot + index) % _order.Length);
                        ArrangeWheel((_startSlot + index + 1) % _order.Length);
                    }, $"輪盤的第 {(_startSlot + index) % 4 + 1} 格放完")
                    .At(hitAt, () => ResolveStoredSoul(_order[index], FirstStoredHelper), $"第 {index + 1} 個技能結算");
                if (index + 1 < SoulChainData.ReleaseCastAt.Length)
                {
                    var next = SoulChainData.ReleaseCastAt[index + 1] + SoulChainData.ReleaseDelay;
                    var last = index + 2 == SoulChainData.ReleaseCastAt.Length;
                    timeline
                        .At(castAt + SoulChainData.AdvanceDelay, () => SetPointer(index + 1), "輪盤轉到下一格")
                        // 這一個結算後立刻走到下一個的安全位置；最後一個要停到扇形結算之後。
                        .At(hitAt + 0.05, () => MoveAll(slot => Spot(slot, index + 1), next - 0.5,
                            last ? SoulChainData.WavesAt + 0.3 : next + 0.1, urgent: true), $"到第 {index + 2} 個技能的安全位置");
                }
            }
            return timeline;
        }

        /// <summary>送出首領的模型狀態，表示輪盤目前指向哪一格（數值取自記錄檔）。</summary>
        private void SetPointer(int released)
            => Boss.ActorControl(ActorControlCategory.SetModelState, SoulChainData.StateAfter(_startSlot, released));

        // 中途停止時把輪盤收掉。
        protected override void OnStop()
        {
            base.OnStop();
            ClearWheel();
            if (Boss != null && Boss.IsActive)
                Boss.ActorControl(ActorControlCategory.SetModelState, 0);
        }
    }
}
