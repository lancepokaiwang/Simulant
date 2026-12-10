using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using Simulant.Utils;
using System;
using System.Numerics;
using System.Windows.Forms;

namespace Simulant.UI
{
    public partial class SimulantUI
    {
        private string _networkNpcInput = "4909, 3765, 90";
        private NetworkPlayerSpawnSpec _networkPlayerInput;

        private ContextMenuStrip ConfigureNetworkEntityMenu()
        {
            var menu = new ContextMenuStripEx(components);
            var npc = menu.Items.Add("生成網路 NPC…", null, (_, __) => RunManualEntityAction(SpawnManualNetworkNpc));
            var player = menu.Items.Add("生成網路玩家…", null, (_, __) => RunManualEntityAction(SpawnManualNetworkPlayer));
            var local = menu.Items.Add("本地生成（備用）…", null, (_, __) => RunManualEntityAction(() => SpawnManualEntity(true)));
            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add("清理除錯與手動生成實體", null, (_, __) => RunManualEntityAction(() =>
            {
                _host.StopDebugEntities();

                if (_host.HasPendingDebugEntityCleanup)
                    _host.LogWarning("除錯已停止，部分實體仍待回收；請檢視錯誤日誌，再次執行清理可重試。");
                else
                    _host.LogSim("已停止除錯測試並清理手動生成實體。");
            }));

            menu.Opening += (_, __) =>
            {
                var ready = _host.CanRunDebug;
                npc.Enabled = ready && _host.GameDataReady && !_host.GameDataLoading;
                player.Enabled = ready;
                local.Enabled = ready;
            };

            return menu;
        }

        private void RunManualEntityAction(Action action)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                _host.LogError("手動實體操作失敗：" + error);
            }
            finally
            {
                UpdateControlStates();
            }
        }

        private Character GetManualSpawnSource()
        {
            _host.EnsureDebugAllowed();

            var source = _host.EntityProvider.GetMyself();

            if (source == null || !source.IsAlive)
                throw new InvalidOperationException("未找到有效的自身玩家，無法確定生成位置。");

            return source;
        }

        private static Vector3 GetManualSpawnPosition(Character source)
        {
            var heading = source.Heading;
            return source.Pos3D + new Vector3((float)Math.Sin(heading) * 3, (float)Math.Cos(heading) * 3, 0);
        }

        private void SpawnManualNetworkNpc()
        {
            GetManualSpawnSource();
            string input;

            using (var form = new SimpleInputForm("生成網路 NPC",
                "依次填寫：基礎編號、名字編號（可選）、等級（可選）。\n例如：4909, 3765, 90\n\n角色將在你面前生成並保留，直到手動清理或退出模擬。", _networkNpcInput))
                input = form.GetInput();

            if (input == null)
                return;

            var (baseId, nameId, level) = input.ParseArgs<uint, uint?, uint?>((1, null), (2, null));

            // 对话框打开期间可能切图，提交时重新获取玩家并验证模拟状态。
            var source = GetManualSpawnSource();
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId ?? 0,
                Level = checked((byte)(level ?? 1)),
                Pos = GetManualSpawnPosition(source),
                Heading = source.Heading
            };
            _host.DebugEntities.SpawnNetworkBNpc(spec, LogManualNetworkEntity);
            _networkNpcInput = input;
            _host.LogSim("網路 NPC 生成請求已提交，正在等待角色就緒。");
        }

        private void SpawnManualNetworkPlayer()
        {
            var source = GetManualSpawnSource();
            NetworkPlayerSpawnSpec spec;

            using (var form = new NetworkPlayerForm(source.Job, source.Level, _networkPlayerInput))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                    return;

                spec = form.GetSpec();
            }

            source = GetManualSpawnSource();
            spec.Pos = GetManualSpawnPosition(source);
            spec.Heading = source.Heading;
            _host.DebugEntities.SpawnNetworkPlayer(spec, LogManualNetworkEntity);
            _networkPlayerInput = spec;
            _host.LogSim("網路玩家生成請求已提交，正在等待角色就緒。");
        }

        private void LogManualNetworkEntity(SimActor actor)
            => _host.LogSim($"網路角色已就緒：實體編號 {actor.Id:X8}，戰鬥列表槽號 {actor.Entity.Identity.Slot / 2}。" +
                "請檢查外觀與選中狀態；角色會保留，可從“選單 → 除錯功能 → 新增實體”的右鍵選單清理。");
    }
}
