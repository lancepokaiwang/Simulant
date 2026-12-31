using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：首領在兩招之間的樣子——維持的姿勢（手上的武器、腳下的衝浪板）與身上的光環。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        /// <summary>
        /// 首領身上只有外觀、沒有圖示的狀態與出現時間〔FF Logs〕：開怪後的秒數、第幾隻首領（<see cref="Bosses"/> 的順序）、狀態、參數（null 是移除）。
        /// 各層覆寫；從中途開始的預設會先補上當時該有的那一個。
        /// </summary>
        protected virtual IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => Array.Empty<(double, int, ushort, ushort?)>();

        /// <summary>
        /// 首領換成另一種外觀的時間：模型的第一組動畫狀態，會開關模型自帶的特效〔遊戲資料：模型的 vm0001.avfx〕。戰報沒有記，時間由〔實戰影片〕對出來。
        /// </summary>
        protected virtual IReadOnlyList<(double At, int Boss, uint State)> BossForms => Array.Empty<(double, int, uint)>();

        /// <summary>
        /// 首領身上顯示哪些部位（bit0～3 對應模型的 atr_parts_a～d）與時間〔遊戲資料〕。伺服器沒開的部位不會出現，
        /// 動作檔的 C202 只決定「開了之後從第幾格開始看得到」。從中途開始的預設會先補上當時該有的部位。
        /// </summary>
        protected virtual IReadOnlyList<(double At, int Boss, byte Parts)> BossParts => Array.Empty<(double, int, byte)>();

        /// <summary>
        /// 這一招的動作播完後，要換成哪一種待機姿勢（ModelState），以及出招後幾秒換。
        /// 召喚武器、踩上衝浪板的動作一播完就會切回一般待機，武器與板子跟著縮掉；實戰是維持到用完為止。
        /// 從資料看得出來：下一招的起手姿勢是 battle/mon_sp_b_* 或 mon_sp_c_* 時，兩招之間就停在同名的 loop〔遊戲資料〕。
        /// 秒數是（動作長度 − 15 格）／30 再提早約 0.1 秒：太早會蓋掉動作，太晚會先看到武器縮小〔2026-12-30 遊戲錄影〕。
        /// </summary>
        protected virtual IReadOnlyDictionary<uint, (byte State, double After)> PosesAfter => NoPoses;
        /// <summary>出這些招式時恢復一般待機。</summary>
        protected virtual ISet<uint> PoseEnders => NoActions;

        private static readonly Dictionary<uint, (byte, double)> NoPoses = new Dictionary<uint, (byte, double)>();
        private static readonly HashSet<uint> NoActions = new HashSet<uint>();
        // 每隻首領現在排定或維持的姿勢；換成新的時，舊的排程就不再執行。
        private readonly Dictionary<SimActor, object> _poses = new Dictionary<SimActor, object>();

        private void StartAppearance()
        {
            Scene.EntityManager.ActionResolving = OnActionResolving;
            StartParts();
            foreach (var form in BossForms)
                ScheduleAtOrNow(form.At - CombatStart, () => SetForm(form.Boss, form.State), "首領換外觀");
            foreach (var group in BossAuras.GroupBy(aura => (aura.Boss, aura.Status)))
            {
                var current = group.Where(aura => aura.At <= BattleNow).OrderBy(aura => aura.At).Select(aura => aura.Param).LastOrDefault();
                if (current != null)
                    SetAura(group.Key.Boss, group.Key.Status, current);
                foreach (var aura in group.Where(aura => aura.At > BattleNow))
                    ScheduleAtOrNow(aura.At - CombatStart, () => SetAura(aura.Boss, aura.Status, aura.Param), "首領身上的光環");
            }
        }

        private void StartParts()
        {
            foreach (var group in BossParts.GroupBy(item => item.Boss))
            {
                var now = group.Where(item => item.At <= BattleNow).OrderBy(item => item.At).ToArray();
                if (now.Length > 0)
                    SetParts(group.Key, now.Last().Parts);
                foreach (var item in group.Where(item => item.At > BattleNow))
                    ScheduleAtOrNow(item.At - CombatStart, () => SetParts(item.Boss, item.Parts), "首領的部位");
            }
        }

        /// <summary>只顯示 <paramref name="parts"/> 指定的部位。</summary>
        protected void SetParts(int index, byte parts)
        {
            var boss = Bosses.ElementAt(index);
            // 高四位是「要改哪幾項」，四項一起改。
            if (!Finished && boss?.IsActive == true && boss.Entity.Hp != 0)
                boss.SetModelAttributes((byte)(0xF0 | parts));
        }

        private void SetForm(int index, uint state)
        {
            var boss = Bosses.ElementAt(index);
            if (!Finished && boss?.IsActive == true && boss.Entity.Hp != 0)
                boss.ActorControl(Simulant.Game.ActorControlCategory.SetAnimationState, 0, state);
        }

        private void SetAura(int index, ushort status, ushort? param)
        {
            var boss = Bosses.ElementAt(index);
            if (Finished || boss?.IsActive != true || boss.Entity.Hp == 0)
                return;
            if (param == null)
                boss.RemoveStatus(status);
            else
                boss.SetStatus(status, 9999, param.Value);
        }

        private void OnActionResolving(SimActor actor, ActionDef action, float facing)
        {
            // 要在出招之前恢復，否則會蓋掉這一招的動作。
            if (PoseEnders.Contains(action.Id))
                EndPose(actor);
            if (PosesAfter.TryGetValue(action.Id, out var pose))
                HoldPose(actor, pose.State, pose.After);
            FaceAction(actor, action, facing);
            if (Bosses.Contains(actor))
                HoldBoss(actor, BossLocks.Of(action.Id));
        }

        /// <summary>
        /// 首領出招後停在原地幾秒，不轉向也不追第一仇恨〔FF Logs：<see cref="BossLocks"/>〕。普攻走另一條路，不停；
        /// 時間軸安排的衝刺、跳躍、回場中也不受影響。
        /// </summary>
        protected static void HoldBoss(SimActor boss, double seconds) => boss.BossBehaviorController?.SuspendBoss(boss, seconds);

        /// <summary>
        /// 扇形與直線的特效照施放者自己的面向播，封包裡的方向不算數；沒先轉過去，畫面會打向別人（籠中地獄的音波曾經全部朝南）〔2026-12-30 錄影〕。
        /// 所以出招前一律先轉到判定的方向。圓形不用轉，免得首領無故轉頭。
        /// </summary>
        private static void FaceAction(SimActor actor, ActionDef action, float facing)
        {
            if (!action.HasDirection || Math.Abs(Math.IEEERemainder(facing - actor.Heading, 2 * Math.PI)) < 0.01)
                return;
            actor.StopMoving();
            actor.ActorSetPos(actor.Pos3D, facing);
        }

        /// <summary><paramref name="after"/> 秒後讓首領停在指定的待機姿勢，直到 <see cref="EndPose"/>。</summary>
        protected void HoldPose(SimActor actor, byte state, double after)
        {
            if (Finished)
                return;
            var token = new object();
            Root._poses[actor] = token;
            Scheduler.ScheduleAfter(after, () =>
            {
                if (Finished || !actor.IsActive || actor.Entity.Hp == 0 || !Root._poses.TryGetValue(actor, out var current) || current != token)
                    return;
                actor.SetModelState(state);
            }, "首領維持姿勢");
        }

        /// <summary>恢復一般待機。沒有維持姿勢時不做事。</summary>
        protected void EndPose(SimActor actor)
        {
            if (Root._poses.Remove(actor) && actor.IsActive)
                actor.SetModelState(0);
        }
    }
}
