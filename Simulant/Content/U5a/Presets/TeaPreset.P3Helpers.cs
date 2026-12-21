using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    // 繁中服分支新增（2026-12-16）：P3（至尊亞歷山大）用到、之後其他階段也可能用到的共用輔助方法。
    // 寫在獨立的 partial 檔，不改動 TeaPreset.cs 本身。
    internal abstract partial class TeaPreset
    {
        /// <summary>
        /// 播放場地效果，播放與保存的掩碼都照記錄檔（257 行的旗標：高 16 位元是播放、低 16 位元是保存，例如 00020001 是播放 2、保存 1）。
        /// 不在絕 亞歷山大殲滅戰或場地還沒準備好時只記警告，機制繼續。
        /// </summary>
        protected void MapEffect(uint slot, ushort play, ushort save)
        {
            try
            {
                Scene.PlayMapEffect(slot, play, save);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"場地效果 {slot}（播放 {play:X}、保存 {save:X}）播放失敗，機制仍會繼續：{error.Message}");
            }
        }

        /// <summary>以場地中心為原點的位置（同 <see cref="At(float, float)"/>，參數是向量）。</summary>
        protected static Vector2 World(Vector2 relative) => Center + relative;

        /// <summary>某位隊員目前的判定位置（以場地中心為原點）；已陣亡或不在小隊裡時為 null。</summary>
        protected Vector2? RelativePosition(int slot) => IsAlive(slot) ? Scene.Party[slot].JudgementPosition - Center : (Vector2?)null;

        /// <summary>八個小隊位置目前的判定位置（以場地中心為原點），已陣亡的是 null。</summary>
        protected Vector2?[] RelativePositions() => Enumerable.Range(0, 8).Select(RelativePosition).ToArray();

        /// <summary>小隊位置對應的實體（已陣亡、不在小隊裡的略過）。</summary>
        protected IEnumerable<SimActor> PartyActors(IEnumerable<int> slots) => slots.Where(IsAlive).Select(slot => Scene.Party[slot]);

        /// <summary>某個實體在小隊裡的位置；不是隊員時為 -1。</summary>
        protected int SlotOf(SimActor actor)
        {
            if (actor == null)
                return -1;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (Scene.Party[slot] == actor)
                    return slot;
            return -1;
        }

        /// <summary>
        /// 依招式種類判斷「身上的易傷會不會讓這一下致死」（規則 2 與有證據的例外，見 <see cref="TeaP3Data.IsLethal"/>）。
        /// </summary>
        protected bool LethalVulnerability(int slot, TeaP3Data.HitKind kind)
        {
            if (!IsAlive(slot))
                return false;
            var entity = Scene.Party[slot].Entity;
            return TeaP3Data.IsLethal(kind, entity.HasStatus(StatusId.魔法受傷加重), entity.HasStatus(StatusId.物理受傷加重),
                entity.HasStatus(StatusId.受傷加重), entity.HasStatus(StatusId.火屬性耐性大幅降低));
        }

        /// <summary>
        /// 該吃這一下的人被打到：身上的易傷會致死就陣亡（規則 2），否則附加這個機制的狀態（apply，可為 null）。
        /// </summary>
        protected void TakeIntendedHit(int slot, string mechanic, TeaP3Data.HitKind kind, SimActor source, Action<int> apply)
        {
            if (!IsAlive(slot))
                return;
            if (LethalVulnerability(slot, kind))
            {
                PunishHit(slot, mechanic, "身上還有易傷又被打中。", source, lethal: true);
                return;
            }
            apply?.Invoke(slot);
        }

        /// <summary>
        /// 不該被打到的人被打到（或躲避失敗）：回報失誤；lethal 為 true（傷害遠超過血量，規則 3）或身上的易傷會致死時陣亡（規則 2），
        /// 否則附加這個機制的狀態（apply）、易傷與傷害降低。「失誤致死」關閉時照原作者的行為：致命的直接中斷模擬。
        /// </summary>
        protected void TakeStrayHit(int slot, string mechanic, string reason, TeaP3Data.HitKind kind, SimActor source, bool lethal = false,
            Action<int> apply = null)
        {
            if (!IsAlive(slot))
                return;
            var vulnerable = LethalVulnerability(slot, kind);
            var fatal = lethal || vulnerable;
            var why = vulnerable && !lethal ? reason + "身上還有易傷又被打中。" : reason;
            Report(MechanicError.Rule(mechanic, new[] { slot }, why).WithAttribution(new[] { slot }));
            if (!DeathOnFailure)
            {
                if (fatal)
                    throw new SimMechanicFailedException(mechanic, why, alreadyReported: true);
                return;
            }
            if (fatal)
            {
                Kill(new[] { slot });
                return;
            }
            apply?.Invoke(slot);
            Status(slot, StatusId.魔法受傷加重, PunishVulnerabilitySeconds, source);
            ApplyDamageDown(new[] { slot }, source);
        }

        /// <summary>
        /// 全隊鎖住移動 seconds 秒（例如時間停止）：狀態用 <see cref="SimEntityManager.SetMovementLockStatus"/> 附加，本機角色真的不能動、
        /// 模擬隊員也停下來。本機的移動限制函式沒有定位時，練習者這一格改成只顯示狀態、不鎖移動，回傳 false（呼叫端改用凍結時的位置判定並提示）。
        /// </summary>
        protected bool FreezeParty(StatusId status, float seconds, SimActor source)
        {
            var lockedEveryone = true;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var actor = Scene.Party[slot];
                try
                {
                    Scene.EntityManager.SetMovementLockStatus(actor, (ushort)status, seconds, 0, source);
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    // 狀態已經寫進管理器但鎖不住：拿掉它，否則之後每次附加狀態都會再嘗試鎖住而失敗。
                    lockedEveryone = false;
                    _host.LogWarning($"{Roles[slot]} 無法鎖住移動（{error.Message}），改成凍結時的位置判定。");
                    try
                    {
                        actor.RemoveStatus((ushort)status, source);
                    }
                    catch (Exception cleanup) when (!(cleanup is SimMechanicFailedException))
                    {
                        _host.LogWarning($"{Roles[slot]} 移除鎖移動的狀態失敗：{cleanup.Message}");
                    }
                }
                if (IsSimulated(slot))
                    actor.SuspendBehavior(seconds);
            }
            return lockedEveryone;
        }

        /// <summary>
        /// 附加可能帶有「不能移動」性質的狀態（例如擊倒）：本機的移動限制函式沒有定位而失敗時只記警告，不中斷機制。
        /// </summary>
        protected void SafeStatus(int slot, StatusId status, float seconds, SimActor source, ushort param = 0)
        {
            try
            {
                Status(slot, status, seconds, source, param);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"{Roles[slot]} 附加狀態 {(ushort)status:X} 失敗：{error.Message}");
                try
                {
                    ClearStatus(slot, status);
                }
                catch (Exception cleanup) when (!(cleanup is SimMechanicFailedException))
                {
                    _host.LogWarning($"{Roles[slot]} 移除狀態 {(ushort)status:X} 失敗：{cleanup.Message}");
                }
            }
        }

        /// <summary>在地面畫一個圓形預兆（只是提示，例如水池的範圍）。失敗時只記警告。position 以場地中心為原點。</summary>
        protected void ShowCircleOmen(Vector2 position, float radius, double seconds)
        {
            try
            {
                VfxManager.ShowOmen("general_1bf", new Vector3(World(position), 0), 0, new Vector3(radius, radius, 1), seconds, this);
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"範圍提示無法顯示：{error.Message}");
            }
        }

        /// <summary>機制實體出場（不可選中）：移到位置、顯示。position 以場地中心為原點。</summary>
        protected static void ShowMechanic(SimActor actor, Vector2 position, float heading)
        {
            if (actor == null || !actor.IsActive)
                return;
            Scene.Reveal(actor, World(position), heading);
            actor.SetTargetable(false);
        }

        /// <summary>設定模型狀態（ActorControl 0x3F；例如 P3 殘暴正義號的旋轉、P4 時間牢獄的完美亞歷山大）。實體不在時不送。</summary>
        protected static void ModelState(SimActor actor, uint state)
        {
            if (actor != null && actor.IsActive)
                actor.ActorControl(ActorControlCategory.SetModelState, state);
        }

        /// <summary>機制實體離場：停止讀條、隱藏、停到場外。不碰仇恨設定（機制實體不一定能跟隨一仇）。</summary>
        /// <remarks>繁中服分支（2026-12-19，問題 17）：停放改用 ParkActor（移過去之後再隱藏一次，同 HideBoss）。</remarks>
        protected static void HideMechanic(SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.StopCasting();
            Scene.Conceal(actor);
            ParkActor(actor);
        }

        /// <summary>
        /// 被打倒過的首領重新出場前恢復成活著的狀態（例如 P2 結束時倒下的殘暴正義號與巡航驅逐者，P3 結尾要再出場）。失敗只記警告。
        /// </summary>
        protected void RestoreBoss(SimActor boss)
        {
            if (boss == null || !boss.IsActive || boss.Entity.HP != 0)
                return;
            try
            {
                boss.Revive(Math.Max(1, boss.Entity.MaxHP));
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"首領恢復失敗：{error.Message}");
            }
        }

        /// <summary>模擬隊員（含示範替身）用挑釁搶仇恨；練習者自己的位子由練習者操作。</summary>
        protected void SimulatedProvoke(int slot, SimActor boss)
        {
            if (!IsSimulated(slot) || !IsAlive(slot) || boss == null || !boss.IsActive)
                return;
            Scene.Party[slot].Provoke(boss);
        }

        /// <summary>模擬隊員（含示範替身）用退避把仇恨讓給 to。</summary>
        protected void SimulatedShirk(int slot, int to)
        {
            if (!IsSimulated(slot) || !IsAlive(slot) || !IsAlive(to))
                return;
            Scene.Party[slot].Shirk(Scene.Party[to]);
        }
    }
}
