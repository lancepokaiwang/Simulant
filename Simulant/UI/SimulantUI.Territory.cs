#pragma warning disable IDE1006
using Lumina.Excel.Sheets;
using Simulant.Core.Environment;
using Simulant.Core.Zone;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Simulation;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Simulant.UI
{
    public partial class SimulantUI
    {
        private (uint TerritoryId, int Generation)? _spawnPickerWorld;
        private int _spawnPickerRequest;

        internal void RefreshSpawnPointPicker()
        {
            if (IsHandleCreated)
                BeginInvoke(new System.Action(() =>
                {
                    _spawnPickerWorld = null;
                    var available = GameDataAvailable && _host.PluginReady && !_host.IsInitializing && _host.FirewallEnabled;
                    UpdateSpawnPointPicker(available, !_switchingTerritory);
                }));
        }

        private void UpdateSpawnPointPicker(bool available, bool canMove)
        {
            spawnPicker.Visible = available;
            if (!available)
            {
                _spawnPickerWorld = null;
                cbxSpawnPoint.Items.Clear();
                return;
            }

            cbxSpawnPoint.Enabled = canMove && cbxSpawnPoint.SelectedItem is SpawnPoint;
            btnMoveToSpawnPoint.Enabled = cbxSpawnPoint.Enabled;
            if (!canMove)
                return;

            var world = (TerritoryId: _host.ZoneService.CurrentTerritoryId, Generation: _host.WorldGeneration);
            if (_spawnPickerWorld == world)
                return;

            _spawnPickerWorld = world;
            var request = ++_spawnPickerRequest;
            ShowSpawnPickerStatus(world.TerritoryId == 0 ? "當前地圖未就緒" : "正在查詢出生點…");
            if (world.TerritoryId != 0)
                _ = LoadSpawnPointsAsync(world, request);
        }

        private async Task LoadSpawnPointsAsync((uint TerritoryId, int Generation) world, int request)
        {
            bool IsCurrent() => !IsDisposed && !Disposing && !_host.Disposed && _host.FirewallEnabled &&
                _host.WorldGeneration == world.Generation && _spawnPickerWorld == world && _spawnPickerRequest == request;

            try
            {
                var points = await _host.ZoneService.GetSpawnPointsAsync(world.TerritoryId);
                if (!IsCurrent())
                    return;

                if (points.Length == 0)
                {
                    ShowSpawnPickerStatus("沒有候選出生點");
                    return;
                }

                cbxSpawnPoint.BeginUpdate();
                try
                {
                    cbxSpawnPoint.Items.Clear();
                    cbxSpawnPoint.Items.AddRange(points);
                    cbxSpawnPoint.SelectedIndex = 0;
                    cbxSpawnPoint.DropDownWidth = Math.Max(cbxSpawnPoint.Width,
                        points.Max(point => TextRenderer.MeasureText(point.ToString(), cbxSpawnPoint.Font).Width) + 52);
                }
                finally
                {
                    cbxSpawnPoint.EndUpdate();
                }

                cbxSpawnPoint.Enabled = !_switchingTerritory;
                btnMoveToSpawnPoint.Enabled = cbxSpawnPoint.Enabled;
            }
            catch (Exception error)
            {
                if (IsCurrent())
                {
                    ShowSpawnPickerStatus("出生點讀取失敗");
                    _host.LogWarning("讀取候選出生點失敗：" + error.Message);
                }
            }
        }

        private void ShowSpawnPickerStatus(string message)
        {
            cbxSpawnPoint.Items.Clear();
            cbxSpawnPoint.SelectedIndex = cbxSpawnPoint.Items.Add(message);
            cbxSpawnPoint.Enabled = false;
            btnMoveToSpawnPoint.Enabled = false;
        }

        private void btnMoveToSpawnPoint_Click(object sender, EventArgs e)
        {
            if (_spawnPickerWorld.HasValue && cbxSpawnPoint.SelectedItem is SpawnPoint point)
            {
                var world = _spawnPickerWorld.Value;
                _host.ZoneService.TryMoveToSpawnPoint(world.TerritoryId, world.Generation, point);
            }
        }

        private bool _switchingTerritory;
        internal bool IsSwitchingTerritory => _switchingTerritory;

        private int _selectedTerritoryId;
        private bool _updatingTerritoryIdInput;
        private bool _updatingPhaseSelection;
        private bool _restoredTerritorySelection;

        private void btnSelectTerritory_Click(object sender, EventArgs e)
        {
            using (var form = new TerritoryForm())
            {
                try
                {
                    form.LoadTerritoryData();
                }
                catch (Exception error)
                {
                    _host.LogError("讀取區域列表失敗：" + error.Message);
                    return;
                }

                if (form.ShowDialog(this) == DialogResult.OK)
                    numTerritoryId.Value = form.TerritoryIdResult;
            }
        }

        private void RestoreTerritorySelection()
        {
            if (_restoredTerritorySelection)
                return;

            _restoredTerritorySelection = true;
            var saved = _host.Configuration;
            var territoryId = saved.SelectedTerritoryId;
            if (territoryId <= 0 || territoryId > numTerritoryId.Maximum)
                return;

            _updatingTerritoryIdInput = true;

            try
            {
                numTerritoryId.Value = territoryId;
            }
            finally
            {
                _updatingTerritoryIdInput = false;
            }

            TryUpdateTerritoryData(territoryId, saved.SelectedPhaseKey);
        }

        private void numTerritoryId_ValueChanged(object sender, EventArgs e)
        {
            if (_updatingTerritoryIdInput)
                return;

            if (TryUpdateTerritoryData((int)numTerritoryId.Value))
                SaveTerritorySelection();
        }

        private void SaveTerritorySelection()
            => _host.SaveTerritorySelection(_selectedTerritoryId, GetPhaseSelectionKey(cbxPhase.SelectedItem));

        private static string GetPhaseSelectionKey(object item)
            => item is SimPresetBase preset ? preset.GetType().FullName : (item as PhaseData)?.Name;

        private bool TryUpdateTerritoryData(int territoryId, string phaseKey = null)
        {
            _selectedTerritoryId = territoryId;
            TerritoryType? territory;
            var territoryName = "無";
            var instanceName = "無";
            uint dutyImage = 0;

            try
            {
                territory = territoryId > 0 ? GameDataService.Instance.GetSheet<TerritoryType>().GetRowOrDefault((uint)territoryId) : null;
                if (territory.HasValue)
                {
                    territoryName = territoryId == GreenScreenStage.TerritoryId ? GreenScreenStage.Name
                        : territory.Value.PlaceName.ValueNullable?.Name.ExtractText() ?? "無";
                    // 繁中服分支：副本名稱和背景圖取自同一筆任務資料，綠幕不使用副本圖片。
                    var duty = territory.Value.ContentFinderCondition.ValueNullable;
                    var contentName = duty?.Name.ExtractText();
                    if (territoryId != GreenScreenStage.TerritoryId)
                        dutyImage = duty?.Image ?? 0;
                    if (!string.IsNullOrWhiteSpace(contentName))
                        instanceName = contentName;
                }
            }
            catch (Exception error)
            {
                _host.LogError("讀取區域資料失敗：" + error.Message);
                _selectedTerritoryId = 0;
                territory = null;
                territoryName = "區域資料讀取失敗";
                instanceName = "無";
            }

            lblZoneName.Text = territoryName == "無" ? "未選擇區域" : territoryName;
            lblTerritory.Text = instanceName == "無" ? string.Empty : instanceName;
            UpdateDutyBackground(dutyImage);

            presetControl.ClearPreset();

            _updatingPhaseSelection = true;

            try
            {
                var phases = PhaseData.GetPhases(_selectedTerritoryId);

                var sims = Assembly.GetExecutingAssembly().GetTypes() // 应该放在别的地方
                .Where(type =>
                        typeof(SimPresetBase).IsAssignableFrom(type)
                        && !type.IsAbstract
                        && type.GetConstructor(Type.EmptyTypes) != null)
                    .Select(type => (SimPresetBase)Activator.CreateInstance(type))
                    .Where(preset => preset.TerritoryId == _selectedTerritoryId)
                    .OrderBy(preset => preset.GetType().GetCustomAttribute<PhaseSelectionOrderAttribute>()?.SortIndex
                        ?? double.PositiveInfinity)
                    .ThenBy(preset => preset.Name)
                    .ToArray();
                // 繁中服分支（2026-12-15，使用者要求）：全部項目先放在 _phaseItems，清單只列看得到的；
                // 場地與測試項目按住 Alt 打開清單時才列出（SimulantUI.PhaseList.cs）。存下的選擇照舊還原，是隱藏項目也一樣。
                var items = phases.Cast<object>().Concat(sims).ToList();
                if (items.Count == 0 && territory.HasValue)
                    items.Add(PhaseData.TerritoryDefaults);
                _phaseItems = items.ToArray();

                var savedPhase = phaseKey == null ? null
                    : _phaseItems.FirstOrDefault(item => GetPhaseSelectionKey(item) == phaseKey);
                cbxPhase.Items.Clear();
                ShowPhaseItems(false, savedPhase ?? DefaultPhaseItem());
            }
            finally
            {
                _updatingPhaseSelection = false;
            }

            UpdateSelectedPresetControl();
            return _selectedTerritoryId == territoryId;
        }

        private void UpdateSelectedPresetControl()
        {
            if (cbxPhase.SelectedItem is SimPresetBase preset)
            {
                presetControl.LoadPreset(preset);
            }
            else
            {
                presetControl.ClearPreset();
            }
        }

        private bool TryGetSelectedPhase(out PhaseData phaseData)
        {
            if (cbxPhase.SelectedItem is PhaseData p)
            {
                phaseData = p;
                return true;
            }

            if (cbxPhase.SelectedItem is SimPresetBase s)
            {
                phaseData = s.Phase;
                return true;
            }

            phaseData = PhaseData.Empty;
            return false;
        }

        private bool IsCurrentTerritorySelected()
        {
            if (_selectedTerritoryId <= 0)
                return false;

            if (!_host.PluginReady)
                return false;

            return GameMain.Instance.CurrentTerritoryTypeId == _selectedTerritoryId;
        }

        private async void cbxPhase_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_updatingPhaseSelection || _switchingTerritory)
                return;

            UpdateSelectedPresetControl();
            SaveTerritorySelection();

            if (!_host.PluginReady ||
                !TryGetSelectedPhase(out var phaseData) ||
                !IsCurrentTerritorySelected())
                return;

            await _host.ZoneService.EnterPhase(phaseData);
        }

        private async void btnSimEnter_Click(object sender, EventArgs e)
        {
            if (_switchingTerritory)
            {
                _host.LogWarning("正在切換區域，跳過重複操作。");
                return;
            }

            _switchingTerritory = true;
            UpdateControlStates();

            try
            {
                if (_selectedTerritoryId <= 0)
                {
                    _host.LogError("未選擇有效的區域。");
                    return;
                }

                if (!TryGetSelectedPhase(out var phaseData))
                {
                    _host.LogError("未選擇有效的階段或模擬預設。");
                    return;
                }

                StopCurrentSession();

                if (!_host.ZoneService.TryEnterTerritory(_selectedTerritoryId))
                    return;

                if (await _host.ZoneService.EnterPhase(phaseData) && !IsDisposed && !Disposing && !_host.Disposed
                    && _host.ZoneService.ActiveGreenScreen != null)
                {
                    OpenGreenScreen();
                }
            }
            finally
            {
                _switchingTerritory = false;
                UpdateControlStates();
            }
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：模擬面板自動重新載入場地（停止後、下一輪開始前，見 PresetControl.ReloadZoneAsync）開始時呼叫。
        /// 和「載入區域」按鈕一樣設定 _switchingTerritory：期間不能再按「載入區域」、換階段（會取消進行中的進入階段）或開始模擬。
        /// 已經在切換區域時傳回 false，呼叫端不重新載入。
        /// </summary>
        private bool TryBeginAutomaticZoneSwitch()
        {
            if (_switchingTerritory)
                return false;

            _switchingTerritory = true;
            try
            {
                UpdateControlStates();
            }
            catch (Exception error)
            {
                _host.LogWarning("重新載入場地前更新介面失敗：" + error.Message);
            }
            return true;
        }

        /// <summary>繁中服分支（2026-12-19）：自動重新載入場地結束（不論成功與否），解鎖區域面板並更新控制項狀態。</summary>
        private void EndAutomaticZoneSwitch()
        {
            _switchingTerritory = false;
            UpdateControlStates();
        }

        private void btnSimExit_Click(object sender, EventArgs e)
        {
            _host.ZoneService.CancelPendingPhase();
            StopCurrentSession();
            _host.StopDebugEntities();
            try
            {
                _host.ZoneService.ExitToInitialTerritory();
            }
            finally
            {
                UpdateControlStates();
            }
        }
    }
}
