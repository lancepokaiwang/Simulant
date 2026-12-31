using Simulant.Core.Entity;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：首領倒下之後、清場之前的演出。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        // ContentDirectorBattleTalk 第 19 列第 12 號「It's all over...until next time!」，第一到第三層共用〔遊戲資料〕。
        // 實戰是倒下約 28 秒後、過本影片快結束時說（影片 656.14、676.94、744.54 秒）〔實戰影片〕。
        // 過本影片是遊戲的過場檔（Cutscene 3832、3834、3836），要由副本控制器播，模擬裡沒有，所以倒下後很快就說〔自訂〕。
        private const ushort VictoryText = 40712;
        private const uint VictoryVoice = 8205388;
        private const double VictoryLineAt = 2.5;
        /// <summary>倒下後幾秒算結束；之後還有 3 秒才清場，剛好把那一句說完。</summary>
        private const double VictorySeconds = 4;

        private bool _concluding, _concluded;
        private readonly List<EventObject> _groundObjects = new List<EventObject>();

        /// <summary>首領倒下，正在播最後的演出。這段期間 <see cref="Finished"/> 已經是 true，剩下的機制都不再執行。</summary>
        protected bool Concluding => Root._concluding;

        /// <summary>首領倒下：停掉剩下的機制，<paramref name="seconds"/> 秒的演出播完才算結束。</summary>
        protected void Conclude(double seconds)
        {
            var root = Root;
            if (root._finished)
                return;
            root.ReportDamage();
            root._finished = root._concluding = root._concluded = true;
            Scene.EntityManager.EndCombat();
            Scheduler.ScheduleAfter(seconds, () =>
            {
                root._concluding = false;
                root.FinishRound();
            }, "最後的演出結束");
        }

        private void FinishRound() => base.Complete();

        /// <summary>首領倒下後，照流程時間排的節點不再執行（讀條的判定、換邊、減傷等）。段落正常結束時不受影響。</summary>
        protected new void ScheduleAtOrNow(double at, Action action, string name)
        {
            var root = Root;
            base.ScheduleAtOrNow(at, () =>
            {
                if (!root._concluded)
                    action();
            }, name);
        }

        /// <summary>首領倒下後，每隔一段時間檢查的機制（圓環、連線距離）也停下來。</summary>
        internal new void Poll(double interval, Func<bool> update, string name, double firstDelay = 0)
        {
            var root = Root;
            base.Poll(interval, () => !root._concluded && update(), name, firstDelay);
        }

        /// <summary>第一到第三層打倒首領：解說員說完收場的那一句才清場。</summary>
        protected void Victory()
        {
            if (Finished)
                return;
            Conclude(VictorySeconds);
            ClearLeftovers();
            Scheduler.ScheduleAfter(VictoryLineAt, () =>
            {
                _host.LogSim("臺詞 19-12（解說員）");
                Scene.EntityManager.BattleTalk(CommentatorName, VictoryText, (uint)(LineSeconds * 1000), CommentatorStyle);
                Me.PlayVoice(VictoryVoice);
            }, "解說員：比賽結束");
        }

        /// <summary>
        /// 首領倒下時，把場上剩下的都收掉：小怪、分身、武器淡出，讀條、連線、隊員以外給的狀態、地上的火與肉塊、塔圈與預兆移除。
        /// 倒下之後排好的節點不再執行，原本負責收走它們的節點也包括在內。
        /// <paramref name="leaving"/> 自己有離場動畫，只取消連線，不停讀條（會蓋掉離場的動作）也不加淡出。
        /// </summary>
        protected void ClearLeftovers(params SimActor[] leaving)
        {
            var bosses = CombatBosses.Select(item => item.Actor).Append(Boss).Where(actor => actor != null).Distinct().ToArray();
            CloseMarks();
            var kept = new HashSet<SimActor>(Scene.Party.Concat(Scene.Helpers).Concat(bosses)) { Scene.LocalPlayer };
            foreach (var actor in Scene.EntityManager.SnapshotActors())
                if (!kept.Contains(actor) && actor.PetOwner == null && actor.IsActive && !actor.StayHidden)
                {
                    actor.CancelTether();
                    actor.SetEnemyListVisibility(false);
                    if (leaving.Contains(actor))
                        continue;
                    actor.StopCasting();
                    FadeAway(actor, actor.Conceal);
                }
            foreach (var helper in Scene.Helpers)
                helper.StopCasting();
            // 有些狀態的來源不是首領本體，例如水牢是水牢物件給的，所以隊員以外給的都清掉。
            var party = new HashSet<uint>(Scene.Party.Append(Scene.LocalPlayer).Select(actor => actor.Id));
            var sources = Scene.EntityManager.SnapshotActors().Where(actor => !party.Contains(actor.Id)).ToDictionary(actor => actor.Id);
            foreach (var actor in Scene.Party.Concat(bosses).Where(actor => actor.IsActive))
            {
                actor.CancelTether();
                foreach (var (status, id) in ReadStatuses(actor))
                    if (sources.TryGetValue(id, out var source))
                        actor.RemoveStatus(status, source);
            }
            // 首領身上的光環沒有來源，上面清不到。
            foreach (var (boss, status) in BossAuras.Select(aura => (Bosses.ElementAt(aura.Boss), aura.Status)).Distinct())
                if (boss?.IsActive == true)
                    boss.RemoveStatus(status);
            RemoveGroundObjects();
        }

        /// <summary>
        /// 塔圈、預兆這些用場地效果畫的東西怎麼關；不是這一類的（場地形狀、底圖）回傳 null，不去動它。
        /// 各層的數值和平常關掉時相同，關掉後的狀態是 4；場地自己的預兆則退回沒有預兆的狀態。
        /// </summary>
        protected virtual (ushort Play, ushort Save)? MarkOff(uint slot, ushort state) => null;

        /// <summary>還開著的塔圈與預兆。</summary>
        internal (uint Slot, ushort Play, ushort Save)[] OpenMarks()
            => (from item in Scene.MapEffectStates.ToArray()
                let off = MarkOff(item.Key, item.Value)
                where off != null && off.Value.Save != item.Value
                orderby item.Key
                select (item.Key, off.Value.Play, off.Value.Save)).ToArray();

        private void CloseMarks()
        {
            foreach (var (slot, play, save) in OpenMarks())
                Scene.PlayMapEffect(slot, play, save);
        }

        /// <summary>這個場地物件自己播退場動畫，收場時不要立刻刪掉。</summary>
        protected void ReleaseGroundObject(EventObject item) => Root._groundObjects.Remove(item);

        /// <summary>收掉還留在地上的場地物件（火、肉塊）。</summary>
        private void RemoveGroundObjects()
        {
            foreach (var item in Root._groundObjects)
                Scene.RemoveEObj(item);
            Root._groundObjects.Clear();
            Root._fires.Clear();
        }
    }
}
