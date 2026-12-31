using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：第三層與第四層共用的範圍判定、分攤、連線與繞路。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        // ── 範圍 ──
        // 每個函式都播放技能、傳回被打到的隊員，處罰由呼叫的機制決定。
        protected int[] Struck(Func<Vector2, bool> contains) => AliveSlots.Where(slot => contains(Scene.Party[slot].JudgementPosition)).ToArray();
        protected SimActor[] Actors(IEnumerable<int> slots) => slots.Select(slot => Scene.Party[slot]).ToArray();

        protected int[] Burst(uint action, Vector2 center, float radius, SimActor caster = null)
        {
            var hit = Struck(position => Vector2.Distance(position, center) <= radius);
            (caster ?? Helper(center)).ExecuteUntargeted(Define(action, ActionArea.Circle(radius)), hits: Actors(hit));
            return hit;
        }

        /// <summary>以某位隊員為中心的圓，畫面打在那個人身上。</summary>
        protected int[] BurstOn(uint action, int target, float radius, SimActor caster = null)
        {
            var center = Scene.Party[target].JudgementPosition;
            var hit = Struck(position => Vector2.Distance(position, center) <= radius);
            (caster ?? Helper(center)).Execute(Define(action, ActionArea.Circle(radius)), Scene.Party[target], hits: Actors(hit));
            return hit;
        }

        /// <summary>從 origin 朝 heading 的直線。</summary>
        protected int[] Beam(uint action, Vector2 origin, double heading, float length, float width, SimActor caster = null)
        {
            var hit = Struck(position => InBeam(position, origin, heading, length, width));
            (caster ?? Helper(origin, heading)).ExecuteUntargeted(Define(action, ActionArea.Rectangle(length, width)), (float)heading, hits: Actors(hit));
            return hit;
        }

        /// <summary>扇形。<paramref name="except"/> 是放出扇形、不會被自己打到的人；<paramref name="ignoreWithin"/> 公尺內的人不算。</summary>
        protected int[] Fan(uint action, Vector2 origin, double heading, float radius, float degrees, SimActor caster = null, int except = -1, float ignoreWithin = 0)
        {
            var hit = Struck(position => InFan(position, origin, heading, radius, degrees) && (ignoreWithin <= 0 || Vector2.Distance(position, origin) > ignoreWithin)).Where(slot => slot != except).ToArray();
            (caster ?? Helper(origin, heading)).ExecuteUntargeted(Define(action, ActionArea.Cone(radius, degrees)), (float)heading, hits: Actors(hit));
            return hit;
        }

        internal static double HeadingOf(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);
        protected static Vector2 Toward(double heading, float distance = 1) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * distance;
        internal static bool InBeam(Vector2 position, Vector2 origin, double heading, float length, float width)
        {
            var forward = Toward(heading);
            var offset = position - origin;
            var along = Vector2.Dot(offset, forward);
            return along >= 0 && along <= length && Math.Abs(offset.X * forward.Y - offset.Y * forward.X) <= width / 2;
        }
        internal static bool InFan(Vector2 position, Vector2 origin, double heading, float radius, float degrees)
        {
            var offset = position - origin;
            return offset.Length() <= radius && (offset.LengthSquared() < 0.0001f
                || Math.Abs(Math.IEEERemainder(HeadingOf(origin, position) - heading, Math.PI * 2)) <= degrees * Math.PI / 360);
        }

        /// <summary>同一刻被多個範圍打到的人只罰一次。</summary>
        protected void PunishStruck(string name, IEnumerable<int> struck, HitPenalty penalty = HitPenalty.DamageDown, string detail = null)
        {
            var hit = struck.Where(IsAlive).Distinct().ToArray();
            if (hit.Length > 0)
                Punish(MechanicError.Fixed(name, Array.Empty<int>(), hit, detail).WithAttribution(hit), hit, penalty);
        }

        /// <summary>被範圍打到的人，要不要在傷害結算之前先記成失誤（見 <see cref="Blame"/>）。預設維持原本的順序。</summary>
        protected virtual bool BlameBeforeDamage => false;

        /// <summary>同時出現的多個範圍：起讀時決定位置，判定時一起算，每人最多罰一次。</summary>
        protected void AddAreas(SimTimeline timeline, string name, double at, double castSeconds, ActionDef action, Func<IEnumerable<(Vector2 Position, double Heading)>> places,
            Func<Vector2, Vector2, double, bool> contains, HitPenalty penalty = HitPenalty.DamageDown, Action<int[]> onHit = null)
        {
            var casters = new List<(SimActor Actor, Vector2 Position, double Heading)>();
            timeline.At(at - castSeconds, () =>
            {
                casters.Clear();
                if (Finished)
                    return;
                foreach (var (position, heading) in places())
                {
                    var caster = Helper(position, heading);
                    caster.BeginCastUntargeted(action, new Vector3(position, 0), (float)heading);
                    casters.Add((caster, position, heading));
                }
            }, name + "讀條");
            timeline.At(at, () =>
            {
                if (Finished)
                    return;
                var struck = new HashSet<int>();
                if (BlameBeforeDamage)
                    Blame(casters.SelectMany(item => Struck(spot => contains(spot, item.Position, item.Heading))).Distinct().ToArray());
                foreach (var (caster, position, heading) in casters)
                {
                    var hit = Struck(spot => contains(spot, position, heading));
                    caster.ExecuteUntargeted(action, (float)heading, hits: Actors(hit));
                    struck.UnionWith(hit);
                }
                PunishStruck(name, struck, penalty);
                onHit?.Invoke(struck.ToArray());
            }, name + "判定");
        }

        /// <summary>對腳下放圈：起讀時記下每個人的位置，<paramref name="castSeconds"/> 秒後爆炸。</summary>
        protected void AddPuddles(SimTimeline timeline, string name, uint action, double cast, double castSeconds, float radius, Func<IEnumerable<int>> targets,
            HitPenalty penalty = HitPenalty.DamageDown)
            => AddAreas(timeline, name, cast + castSeconds, castSeconds, Define(action, ActionArea.Circle(radius)),
                () => targets().Where(IsAlive).Select(slot => (Scene.Party[slot].JudgementPosition, 0d)).ToArray(),
                (spot, center, _) => Vector2.Distance(spot, center) <= radius, penalty);

        // ── 對人的範圍 ──
        /// <summary>每個目標一道，只能打到自己；被兩道以上打到或替別人擋到的人受罰。</summary>
        protected void Protean(string name, IEnumerable<(int Target, int[] Hit)> shots, HitPenalty penalty = HitPenalty.DamageDown)
        {
            var list = shots.ToArray();
            PunishStruck(name, list.SelectMany(shot => shot.Hit.Where(slot => slot != shot.Target))
                .Concat(list.GroupBy(shot => shot.Target).Where(group => group.Count() > 1).Select(group => group.Key)), penalty, "被別人的範圍打到");
        }

        /// <summary>人數不夠的分攤：範圍內的人陣亡。</summary>
        protected bool RequireShare(string name, IReadOnlyCollection<int> hit, int minimum)
        {
            if (Finished || hit.Count >= minimum)
                return true;
            var absent = AliveSlots.Except(hit).ToArray();
            Punish(MechanicError.Fixed(name, Array.Empty<int>(), hit.ToArray(), $"分攤人數不足，至少要 {minimum} 人").WithAttribution(absent), hit.ToArray(), HitPenalty.Death);
            return false;
        }

        /// <summary>從 origin 打向 target 的直線會先打到誰。</summary>
        protected int[] ByDistance(IEnumerable<int> slots, Vector2 origin)
            => slots.OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, origin)).ToArray();

        /// <summary>首領讀條，讀完時對全隊造成傷害，沒有判定。</summary>
        protected void AddRaidwide(SimTimeline timeline, string name, uint action, double cast, double hit, uint damage = 0)
        {
            timeline.At(cast, () =>
            {
                if (Finished || Boss.Entity.Hp == 0)
                    return;
                // 傷害另外出招的，首領照自己的讀條時間出手，不等傷害判定。
                if (damage == 0)
                    Boss.BeginCast(Plain(action));
                else
                    Boss.Cast(Silent(action));
            }, name + "讀條");
            timeline.At(hit, () =>
            {
                if (Finished || Boss.Entity.Hp == 0)
                    return;
                if (damage == 0)
                    Boss.Execute(Plain(action), hits: AliveParty);
                else
                    Raidwide(damage);
            }, name + "判定");
        }

        private readonly double[] _downAt = Enumerable.Repeat(double.NegativeInfinity, 8).ToArray();
        /// <summary>
        /// 機制沒處理好造成的全體傷害：全員傷害降低，身上已經有傷害降低的人陣亡。
        /// 同一刻的好幾個失誤（例如兩座塔同時沒人踩）只算一次，不是「易傷還在又被打到」。
        /// </summary>
        protected void PunishAll(string name, uint action, IReadOnlyCollection<int> causes, string detail)
        {
            if (Finished)
                return;
            var hit = AliveSlots.ToArray();
            if (BlameBeforeDamage)
                Blame(hit);
            Raidwide(action);
            var now = Scheduler.ElapsedSeconds;
            var fresh = hit.Where(slot => now - Root._downAt[slot] >= 0.1).ToArray();
            foreach (var slot in fresh)
                Root._downAt[slot] = now;
            Punish(MechanicError.Rule(name, causes.ToArray(), detail).WithAttribution(causes.ToArray()), fresh, HitPenalty.DamageDown);
        }

        // ── 場地變化 ──
        /// <summary>場地變化的副本控制器指令 0x8000000D〔BossMod〕。做法同 NecronPreset.SendDirector，不在副本裡時不送。</summary>
        protected void SendArena(params uint[] arguments)
        {
            var director = _host.ZoneService.ContentDirectorId;
            if (director == 0)
            {
                _host.LogSim("不在副本裡，略過場地變化的演出。");
                return;
            }
            foreach (var argument in arguments)
                (Scene.LocalPlayer ?? Scene.Party[Self]).ActorControlSelf(ActorControlCategory.DirectorUpdate, director, 0x8000000D, argument);
        }

        // ── 掉落的寬限 ──
        private readonly double[] _airborneUntil = new double[8];
        /// <summary>擊退飛行途中不判定掉落。練習者的判定位置會晚一點，所以要比飛行時間長。</summary>
        protected void MarkAirborne(IEnumerable<int> slots, double seconds)
        {
            foreach (var slot in slots)
                Root._airborneUntil[slot] = Scheduler.ElapsedSeconds + seconds;
        }
        private bool Airborne(int slot) => Scheduler.ElapsedSeconds < Root._airborneUntil[slot];

        // ── 走位 ──
        /// <summary>隊員轉向並維持一段時間，讓身上的扇形朝對的方向。練習者自己轉。</summary>
        protected void FaceMember(int slot, double heading, double seconds)
        {
            if (IsAlive(slot) && IsSimulated(slot))
                Scene.Party[slot].BehaviorController?.FaceForMechanic(Scene.Party[slot], (float)heading, seconds);
        }

        /// <summary>走到指定位置，路上繞開危險圈。練習者自己走。</summary>
        protected void MoveAround(int slot, Vector2 spot, float radius, (double Earliest, double Latest) arrive, double hold,
            IReadOnlyList<(Vector2 Center, float Radius)> circles, bool urgent = true)
        {
            var path = Array.Empty<Vector2>();
            if (IsSimulated(slot) && IsAlive(slot))
            {
                // 起點貼著圈的邊緣時先往外退一步，不然會從圈的邊上直接切過去。
                var from = Scene.Party[slot].Pos;
                var start = from;
                foreach (var (center, reach) in circles)
                {
                    var away = Vector2.Distance(start, center);
                    if (away < reach && away > reach - 1)
                        start = center + (start - center) * ((reach + 0.15f) / away);
                }
                path = Detour.Plan(start, spot, circles, position => InArena(position, 0.8f)).ToArray();
                if (start != from)
                    path = new[] { start }.Concat(path).ToArray();
            }
            MoveVia(slot, spot, radius, path, arrive, hold, urgent);
        }

        protected void MoveVia(int slot, Vector2 spot, float radius, IReadOnlyList<Vector2> path, (double Earliest, double Latest) arrive, double hold, bool urgent = true)
        {
            if (path.Count == 0)
            {
                Move(slot, Spot(spot, radius), arrive, hold, urgent);
                return;
            }
            if (IsSolo || !IsSimulated(slot) || !CanDirect(slot))
                return;
            var window = Tidy(arrive);
            Scene.Party[slot].MoveForMechanic(Spot(spot, radius), path, window.FromOrigin(TimelineOrigin), TimelineOrigin + Math.Max(hold, window.Latest), urgent: urgent);
        }
    }
}
