using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Simulant.UI
{
    // 錯誤回報（繁中服分支新增）：把目前的區域、預設、選項與種子寫成文字，附在回報檔的 report.txt，
    // 開發者才知道玩家回報時在跑什麼。只讀介面上的值，不改動任何狀態。
    public partial class PresetControl
    {
        internal IReadOnlyList<string> DescribeForReport()
        {
            var lines = new List<string>();

            string territory;
            try
            {
                territory = GameMain.Instance.ThrowIfNull().CurrentTerritoryTypeId.Get().ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                territory = "無法讀取";
            }

            lines.Add("目前區域：" + territory);
            lines.Add("已載入模擬區域：" + (_host?.ZoneService?.IsInSimulatedTerritory == true ? "是" : "否"));

            var preset = _preset;
            if (preset == null)
            {
                lines.Add("預設：未選擇");
                return lines;
            }

            lines.Add(FormattableString.Invariant($"預設：{preset.Name}（{preset.GetType().FullName}，區域 {preset.TerritoryId}）"));

            var running = _session?.IsRunning == true;
            var replaying = running && _replayRun != null && ReferenceEquals(_replayRun.Session, _session);
            lines.Add("模擬：" + (replaying ? "重播中" : running ? "進行中" : "未進行"));

            lines.Add("選項：");
            foreach (var option in preset.AllOptions)
            {
                var value = option.SerializeCurrentValue();
                if (value != null)
                    lines.Add("　" + (option.Label?.Text ?? option.PropertyName) + " = " + value);
            }

            var seed = _txtSeed.Text.Trim();
            lines.Add("種子欄：" + (seed.Length == 0 ? "留空" : seed));
            lines.Add("上一場種子：" + (_lastAttempt.HasValue ? _lastAttempt.Value.Seed.ToString(CultureInfo.InvariantCulture) : "無"));
            lines.Add("連續練習：" + _numRepeat.Value.ToString(CultureInfo.InvariantCulture) + " 輪");
            return lines;
        }
    }
}
