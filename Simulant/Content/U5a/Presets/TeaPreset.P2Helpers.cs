using Simulant.Core;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    // 絕亞各階段都用得到的小工具（繁中服分支新增，2026-12-16，P2 實作時加入）。
    // 寫成獨立的 partial 檔，不改 TeaPreset.cs 的內容；P3、P4 也可以用。
    internal abstract partial class TeaPreset
    {
        /// <summary>
        /// 讓模擬隊員立即出發，依序經過途經點再到目標（緊急移動，不會先回近戰或晚出發）。
        /// 時間是本預設的相對秒數。規則同基底的 Move：練習者本人（示範模式以外）與已陣亡的人不受指揮。沒有途經點時改用一般的緊急移動。
        /// </summary>
        internal void MoveVia(int slot, Vector2 destination, IReadOnlyList<Vector2> waypoints, double arrive, double hold)
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                Move(slot, destination, arrive, Math.Max(arrive, hold), urgent: true);
                return;
            }
            if (IsSolo || !IsSimulated(slot) || !CanDirect(slot))
                return;
            var actor = Scene.Party[slot];
            actor.MoveForMechanic(destination, waypoints, Origin + Math.Max(arrive, Now), Origin + Math.Max(Math.Max(arrive, Now), hold));
        }

        /// <summary>
        /// 第二隻首領的仇恨（ST 第一、MT 第二），首領選中 ST、面向一仇。
        /// 串接時沿用首領現有的仇恨（同 <see cref="Engage"/> 的 KeepEnmity 規則）。
        /// </summary>
        protected void EngageOffTank(SimActor boss, EnmityFollowMode follow = EnmityFollowMode.FacingOnly)
        {
            if (boss == null || !boss.IsActive)
                return;
            if (Scene.KeepEnmity && Scene.EntityManager.HasPartyEnmity(boss))
                Scene.SetTankTarget(boss);
            else
            {
                Scene.EntityManager.SetSecondaryBossEnmity(boss);
                boss.Entity.SetNetworkTarget(Scene.Party[1].Entity);
            }
            boss.FollowTopEnmity = follow;
        }

        /// <summary>首領在 seconds 秒內走到 position（坦克把首領拉過去）。已經在附近時不動。</summary>
        protected static void WalkBoss(SimActor boss, Vector2 position, double seconds)
        {
            if (boss == null || !boss.IsActive)
                return;
            var distance = Vector2.Distance(boss.Pos, position);
            if (distance < 0.3f)
                return;
            var speed = distance / Math.Max(0.3, seconds);
            boss.MoveNetworkTo(position, (byte)Math.Max(10, Math.Min(250, Math.Round(speed * 10))));
        }

        /// <summary>把隊員的血量變成 1（例如光子砲：〔記錄檔〕效果是把 HP 設成 1，不會致死）。已陣亡的人不受影響。</summary>
        protected void SetHpToOne(IEnumerable<int> slots)
        {
            foreach (var slot in slots.Where(IsAlive))
            {
                var actor = Scene.Party[slot];
                if (actor.Entity.HP > 1)
                    actor.TakeDamage(actor.Entity.HP - 1);
                // 繁中服分支（2026-12-20）：首領傷害的責任帳跟著設定（照計畫也是 1），見 TeaIncomingDuty。
                IncomingHpSet(slot);
            }
        }

        /// <summary>把還活著的隊員補滿（代替補師的治療，模擬不計算隊員血量）〔自訂〕。</summary>
        protected void HealToFull(IEnumerable<int> slots)
        {
            foreach (var slot in slots.Where(IsAlive))
            {
                var actor = Scene.Party[slot];
                if (actor.Entity.HP < actor.Entity.MaxHP)
                    actor.SetHp(actor.Entity.MaxHP);
                // 繁中服分支（2026-12-20）：補滿不是練習者補的，責任帳跟著設定（見 TeaIncomingDuty）。
                IncomingHpSet(slot);
            }
        }

        /// <summary>只在本機顯示的地面圓形標記（例如看不見的地雷位置）。失敗時只記警告。</summary>
        protected void GroundMarker(Vector2 position, float radius, double seconds, object owner, Vector4? color = null)
        {
            try
            {
                VfxManager.ShowOmen("general_1bf", new Vector3(position, 0), 0, new Vector3(radius, radius, 1), seconds, owner, color);
            }
            catch (Exception error)
            {
                _host.LogWarning($"地面標記無法顯示，機制仍會繼續：{error.Message}");
            }
        }

        /// <summary>移除 <see cref="GroundMarker"/> 顯示的標記。</summary>
        protected void RemoveMarkers(object owner)
        {
            try
            {
                VfxManager.Remove(owner);
            }
            catch (Exception error)
            {
                _host.LogWarning($"地面標記無法移除：{error.Message}");
            }
        }

        /// <summary>隊員現在的判定位置（已陣亡的人也有位置）。</summary>
        protected Vector2 PartyPosition(int slot) => Scene.Party[slot].JudgementPosition;
    }
}
