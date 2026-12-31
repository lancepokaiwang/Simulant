using Lumina.Excel.Sheets;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Simulation.Runtime.PlayerActions;
using System;

namespace Simulant.Core
{
    // 繁中服分支新增（2026-12-31）：副本專用技能（畫面上的任務動作）。送角色控制通知，由客戶端自己顯示按鈕與次數；順序從客戶端程式碼反推。
    internal sealed partial class SimActionService
    {
        // 極 護鎖刃龍狩獵戰的回復藥。
        private const uint MegaPotion = 44247;

        // 這一輪借出的副本技能與剩下的次數；0 是沒有。
        private uint _dutyAction;
        private int _dutyCharges;

        private void ShowDutyAction(byte row)
        {
            HideDutyAction();
            var player = row == 0 ? null : _host.EntityProvider.GetMyself();
            if (player == null)
                return;
            try
            {
                var data = GameDataService.Instance.GetSheet<ContentExAction>().GetRow(row);
                _dutyAction = data.Name[0].RowId;
                _dutyCharges = data.Charges[0];
                player.ActorControl(ActorControlCategory.SetDutyActionSet, row);
                // 剛載入區域時客戶端還沒讀好這一組，馬上啟用的話第一場不會出現按鈕（遊戲內實測），所以晚一秒。
                _scheduler?.ScheduleAfter(1, ActivateDutyAction, "啟用副本專用技能");
            }
            catch (Exception error)
            {
                // 少了這個技能仍然可以練習，不讓整場中止。
                _host.LogWarning("副本專用技能沒有顯示：" + error.Message);
            }
        }

        private void ActivateDutyAction()
        {
            var player = _host.EntityProvider.GetMyself();
            if (_dutyAction == 0 || player == null)
                return;
            var charges = (uint)_dutyCharges;
            PacketDispatcher.HandleActorControl(player.Native.EntityId, ActorControlCategory.SetDutyActionDetails, _dutyAction, charges, 0, 0, charges, 0, 0, 0, 0xE0000000, 0);
            // 少了「可以使用」這一步，按下去是「目前狀態無法使用」。
            player.ActorControl(ActorControlCategory.SetDutyActionAvailability, 1);
            player.ActorControl(ActorControlCategory.SetDutyActionActive, 1);
            _host.LogVerbose($"副本專用技能 {_dutyAction}，{_dutyCharges} 次。");
        }

        private void HideDutyAction()
        {
            if (_dutyAction == 0)
                return;
            _dutyAction = 0;
            try
            {
                var player = _host.EntityProvider.GetMyself();
                // 不把組號改回 0：客戶端下一幀才換組，馬上再開一場時會把新的一組也清掉。
                player?.ActorControl(ActorControlCategory.SetDutyActionAvailability, 0);
                player?.ActorControl(ActorControlCategory.SetDutyActionActive, 0);
            }
            catch (Exception error)
            {
                _host.LogWarning("副本專用技能沒有收掉：" + error.Message);
            }
        }

        private bool TryUseDutyAction(Character player, ActionRequest request)
        {
            if (_dutyAction == 0 || request.ActionType != ActionType.Action || request.ActionId != _dutyAction)
                return false;
            if (_dutyCharges <= 0)
            {
                player.RejectActionResult(request, 582);
                return true;
            }
            _dutyCharges--;
            if (_dutyAction == MegaPotion)
            {
                var packets = new ActionEffectPackets(player, request);
                // 補血量是自己血量上限的 100%〔FF Logs：9 場用了 237 次，有補血紀錄的 230 次都是〕。
                packets.Add(0).AddHeal(player, player.MaxHp);
                _entities.ResolveActionEffects(packets, JobActionsBase.For(player.Job));
            }
            player.ActorControl(ActorControlCategory.SetDutyActionCharges, (uint)_dutyCharges);
            _host.LogSim($"使用副本專用技能，剩 {_dutyCharges} 次。");
            return true;
        }
    }
}
