using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Content.NecronEx.Presets
{
    // 開發用工具（繁中服分支新增）：把這個副本用到的技能在遊戲資料裡的範圍設定寫進日誌，
    // 用來決定每個機制的判定形狀。技能編號取自使用者提供的 ACT 記錄檔。
    [PhaseSelectionOrder(99)]
    // 繁中服分支（2026-12-15，使用者要求）：工具，按住 Alt 打開選擇清單時才列出。
    [TestPreset]
    internal sealed class ActionDataDump : SimPresetBase<Scene>
    {
        // 繁中服分支：零點由 BeginTimeline／EmbedInto 設定，Now 與 Move 一律以它計時，不跟著子時間軸。
        private protected override bool ClockFollowsSubTimeline => false;

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);

        public override int TerritoryId => Scene.TerritoryId;
        public override string Name => "工具：輸出技能資料";
        public override string Author => "Claude";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override PhaseData Phase => PhaseData.TerritoryDefaults;
        public override int Level => 100;
        public override string Description => "開發用工具。開始後把這個副本各技能在遊戲資料裡的範圍類型、距離、寬度、讀條時間與預兆名稱寫進執行日誌與日誌檔，" +
            "不會生成任何東西，寫完就結束。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>();

        private static readonly uint[] ActionIds =
        {
            0xAE47, 0xAE30, 0xAE31, 0xAE32, 0xAE06, 0xAE07, 0xAE09, 0xAE44, 0xAE08, 0xAE0B, 0xAE15, 0xAE39, 0xAE3A, 0xAE17, 0xAE0C, 0xAE0E, 0xAE3F, 0xAE40, 0xAE10, 0xAE35, 0xAE36, 0xAE0D, 0xAE13, 0xB081, 0xAE0F, 0xAE18, 0xAE3C, 0xAE1B, 0xAE1D, 0xAE19, 0xAE0A, 0xAE1C, 0xAE1E, 0xAE1A, 0xAE1F, 0xAE20, 0xAE21, 0xAE16, 0xAE23, 0xAE22, 0xAE24, 0xAE25, 0xAE27, 0xAE2A, 0xAE2B, 0xAE3E, 0xAE2F, 0xAF12, 0xAE14, 0xAE42, 0xB070, 0xAE12, 0xB080, 0xAE11, 0xB07F, 0xAE37, 0xAE38, 0xAE33, 0xAF13, 0xB06F, 0xAE34
        };

        protected override void BuildTimeline(SimTimeline timeline)
            => timeline.At(0, () =>
            {
                Scene.PrepareSoloParty();
                var sheet = GameDataService.Instance.GetSheet<ActionRow>();
                foreach (var id in ActionIds)
                {
                    if (!sheet.TryGetRow(id, out var action))
                    {
                        _host.LogSim(FormattableString.Invariant($"[技能資料] {id:X4}：遊戲資料裡沒有這個技能"));
                        continue;
                    }

                    var omen = action.Omen.RowId == 0 ? "" : action.Omen.ValueNullable?.Path.ExtractText() ?? "";
                    var omenAlt = action.OmenAlt.RowId == 0 ? "" : action.OmenAlt.ValueNullable?.Path.ExtractText() ?? "";
                    var shape = FormattableString.Invariant(
                        $"[技能資料] {id:X4} {action.Name.ExtractText()}：CastType={action.CastType}，EffectRange={action.EffectRange}，XAxisModifier={action.XAxisModifier}，");
                    var extra = FormattableString.Invariant(
                        $"Cast={action.Cast100ms / 10f:0.0}+{action.ExtraCastTime100ms / 10f:0.0}，Omen={action.Omen.RowId}:{omen}，OmenAlt={action.OmenAlt.RowId}:{omenAlt}");
                    _host.LogSim(shape + extra);
                }

                _host.LogSim("技能資料輸出完成。");
                NotifyExerciseCompleted();
            }, "輸出技能資料");
    }
}
