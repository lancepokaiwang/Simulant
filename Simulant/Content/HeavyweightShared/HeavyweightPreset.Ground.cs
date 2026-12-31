using Simulant.Core.Entity;
using Simulant.Core.Environment;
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
    // 繁中服分支：留在地上的火圈，以及幾層都用到的死刑判定。狀態放在流程的最上層，串接的段落共用同一份。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        // ── 地上的火 ──
        // 踩到火會有灼傷，離開後換成 15 秒的灼傷；約 2 秒後第一次扣血，未減傷約 15 萬到 18 萬〔FF Logs〕。
        /// <summary>踩到時的灼傷狀態。預設是第二層火圈的灼傷 II〔FF Logs〕。</summary>
        protected virtual ushort BurnStatus => 3065;
        /// <summary>離開火之後還會燒 15 秒，再踩進去時換回上面那個〔FF Logs：第二層 10 次、第三層 1 次〕。</summary>
        protected const ushort AfterBurnStatus = 3066;
        private const float BurnSeconds = 0, AfterBurnSeconds = 15;
        private const double FireInterval = 0.1;
        // 兩次扣血（間隔 3 秒）會超過非坦克的血量，連續站這麼久就陣亡〔推論〕。
        private const double DeadlyFireSeconds = 5;

        private sealed class Fire
        {
            internal string Name;
            internal Func<Vector2, bool> Contains;
            internal double ActiveAt;
            internal EventObject Object;
        }

        private readonly List<Fire> _fires = new List<Fire>();
        private readonly double[] _burning = new double[8];
        private readonly bool[] _inFire = new bool[8];
        private byte _nextFireObject;

        /// <summary>
        /// 從輪到的編號起找空位，不覆蓋職業技能或仍在消退的物件。
        /// </summary>
        protected EventObject SpawnGroundObject(uint objectId, Vector2 position, double heading = 0)
        {
            var item = Scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = (byte)(Root._nextFireObject++ % 40),
                PreferFreeSlot = true,
                BaseId = objectId,
                EventId = Scene.EntityManager.DirectorId,
                Pos = new Vector3(position, 0),
                Heading = (float)heading
            });
            Root._groundObjects.Add(item);
            return item;
        }

        /// <summary>
        /// 在地上留下火。畫面立刻出現，<paramref name="delay"/> 秒後踩到才算；實戰是出現多久後開始有傷害沒有資料，
        /// 用紀錄裡放火的人都來得及離開、沒有灼傷的時間〔自訂〕。
        /// </summary>
        protected void AddFire(string name, uint objectId, Vector2 position, double heading, double delay, Func<Vector2, bool> contains)
        {
            if (Finished)
                return;
            var fire = new Fire { Name = name, Contains = contains, ActiveAt = Scheduler.ElapsedSeconds + delay };
            try
            {
                fire.Object = SpawnGroundObject(objectId, position, heading);
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                _host.LogWarning($"「{name}」的場地物件生成失敗（{error.Message}），判定仍然有效。");
            }
            Root._fires.Add(fire);
            Scene.EntityManager.HazardsChanged();
        }

        /// <summary>鬥志昂揚清掉場上所有的火。</summary>
        protected void ClearFires()
        {
            foreach (var fire in Root._fires.Where(fire => fire.Object != null))
            {
                try
                {
                    // 事件狀態 7 是消退〔BossMod〕，播完再刪；演出多久是〔自訂〕。
                    Scene.RemoveEObj(fire.Object, 7, 1.5, $"刪除「{fire.Name}」的火");
                }
                catch (InvalidOperationException error)
                {
                    _host.LogVerbose($"「{fire.Name}」刪除失敗（{error.Message}）。");
                }
            }
            Root._fires.Clear();
        }

        protected bool NearFire(Vector2 position) => NearFire(position, 1);

        protected bool NearFire(Vector2 position, float margin)
        {
            var around = new[] { position, position + new Vector2(margin, 0), position - new Vector2(margin, 0), position + new Vector2(0, margin), position - new Vector2(0, margin) };
            return Root._fires.ToArray().Any(fire => around.Any(fire.Contains));
        }

        private readonly List<(Vector2 Center, float Radius, double Until)> _warnings = new List<(Vector2, float, double)>();

        /// <summary>馬上要爆的圈：到 <paramref name="until"/>（流程秒數）為止，隊友走路時繞開。</summary>
        protected void Warn(Vector2 center, float radius, double until)
        {
            // 串接的段落各有自己的零點，一律換成排程器的時間。
            Root._warnings.RemoveAll(item => item.Until < Scheduler.ElapsedSeconds);
            Root._warnings.Add((center, radius, Scheduler.ElapsedSeconds + until - Now));
            Scene.EntityManager.HazardsChanged();
        }

        private int FireHazard(Vector2 position, float margin)
        {
            var worst = SafeRoute.Safe;
            // 規劃一條路線會問幾千次，時間只讀一次，到最高的一級就不用再看。
            var now = Scheduler.ElapsedSeconds;
            foreach (var warning in Root._warnings.ToArray())
                if (now <= warning.Until && Vector2.Distance(position, warning.Center) <= warning.Radius + margin)
                    return SafeRoute.Danger;
            foreach (var fire in Root._fires.ToArray())
            {
                // 已經走得到的時間才算會被燒：剛留下的火在開始傷人之前可以穿過去。
                var weight = now + 0.6 >= fire.ActiveAt ? SafeRoute.Danger : SafeRoute.Soon;
                if (weight > worst && (fire.Contains(position) || fire.Contains(position + new Vector2(margin, 0)) || fire.Contains(position - new Vector2(margin, 0))
                    || fire.Contains(position + new Vector2(0, margin)) || fire.Contains(position - new Vector2(0, margin))))
                {
                    if (weight == SafeRoute.Danger)
                        return weight;
                    worst = weight;
                }
            }
            return worst;
        }

        /// <summary>每 0.1 秒檢查一次；用到地上的火的層在 SchedulePrelude 啟動。</summary>
        protected void WatchFires() => Poll(FireInterval, CheckFire, "地上的火");

        private bool CheckFire()
        {
            if (Finished)
                return false;
            foreach (var slot in AliveSlots.ToArray())
            {
                var actor = Scene.Party[slot];
                var fire = _fires.FirstOrDefault(item => Scheduler.ElapsedSeconds >= item.ActiveAt && item.Contains(actor.JudgementPosition));
                if (fire != null && !_inFire[slot])
                {
                    _burning[slot] = 0;
                    if (actor.HasStatus(new StatusDef(AfterBurnStatus)))
                        actor.RemoveStatus(AfterBurnStatus, Boss);
                    actor.SetStatus(BurnStatus, BurnSeconds, 0, Boss);
                    Report(MechanicError.Rule("地上的火", new[] { slot }, $"站在{fire.Name}留下的火裡").WithAttribution(new[] { slot }));
                }
                else if (fire == null && _inFire[slot])
                {
                    actor.RemoveStatus(BurnStatus, Boss);
                    actor.SetStatus(AfterBurnStatus, AfterBurnSeconds, 0, Boss);
                }
                _inFire[slot] = fire != null;
                if (fire != null && (_burning[slot] += FireInterval) >= DeadlyFireSeconds)
                    Kill(new[] { slot }, "地上的火");
            }
            return true;
        }

        // ── 死刑 ──
        /// <summary>單人死刑：坦克以外的人被打到就陣亡（規則 3）。</summary>
        protected void TankBuster(string name, ActionDef action, int target, SimActor caster)
            => Scene.Run(new AreaCheck(name, action, target)
            {
                MinPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], result: result),
                Succeeded = result =>
                {
                    var others = Slots(result).Where(slot => slot > 1).ToArray();
                    if (others.Length > 0)
                        Punish(MechanicError.Fixed(name, new[] { 0, 1 }, Slots(result), "坦克以外的人吃到死刑").WithAttribution(others), others, HitPenalty.Death);
                }
            });

        // 神聖領域、死鬥、行屍走肉、死而不僵、出死入生、超火流星〔遊戲資料〕。
        private static readonly ushort[] InvulnerableStatuses = { 82, 409, 810, 811, 3255, 1836 };
        /// <summary>坦克正在開無敵。</summary>
        protected bool Invulnerable(int slot) => InvulnerableStatuses.Any(status => Scene.Party[slot].HasStatus(new StatusDef(status)));

        /// <summary>
        /// 替身坦克在死刑前開自己的減傷；<paramref name="invulnerable"/> 是改開無敵（攻略要求單吃的死刑）。
        /// 紀錄的減傷跟著那一隊的分工，這一輪吃死刑的坦克不同時會對不上〔自訂〕。練習者自己的要自己按。
        /// <paramref name="stacked"/> 是再疊鐵壁與短減傷：兩人分攤後每人仍有血量的兩倍，只開一個 40% 撐不過〔推論〕。
        /// </summary>
        protected void Brace(SimTimeline timeline, double hit, bool invulnerable = false, Func<int> only = null, bool stacked = false) => timeline.At(hit - 1.5, () =>
        {
            if (Finished || !IncomingActive)
                return;
            foreach (var slot in only == null ? new[] { 0, 1 } : new[] { only() })
            {
                if (!IsAlive(slot) || slot == Self && !IsDemo)
                    continue;
                var job = Combat.Jobs[slot];
                // 19 騎士、21 戰士、32 暗黑騎士、37 絕槍戰士〔遊戲資料〕。
                ushort status = job == 19 ? (ushort)(invulnerable ? 82 : 3829) : job == 21 ? (ushort)(invulnerable ? 409 : 3832)
                    : job == 32 ? (ushort)(invulnerable ? 810 : 3835) : (ushort)(invulnerable ? 1836 : 3838);
                void Give(ushort id, float seconds)
                {
                    if (!Scene.Party[slot].HasStatus(new StatusDef(id)))
                        Scene.Party[slot].SetStatus(id, seconds, 0, Scene.Party[slot]);
                }
                Give(status, invulnerable ? 8 : 15);
                if (!stacked)
                    continue;
                // 鐵壁，以及聖盾陣、原初的血氣、獻奉、剛玉之心〔遊戲資料〕。
                Give(1191, 20);
                Give(job == 19 ? (ushort)2674 : job == 21 ? (ushort)2678 : job == 32 ? (ushort)2682 : (ushort)2683, 8);
            }
        }, invulnerable ? "替身坦克開無敵" : "替身坦克開減傷");

        /// <summary>
        /// 雙坦分攤的死刑：坦克以外的人被打到就陣亡（規則 3）；只有一名坦克而且沒開無敵也陣亡〔推論〕。
        /// </summary>
        protected void SharedBuster(string name, IReadOnlyCollection<int> hit, int solo = -1)
        {
            if (Finished)
                return;
            var others = hit.Where(slot => slot > 1).ToArray();
            if (others.Length > 0)
                Punish(MechanicError.Fixed(name, new[] { 0, 1 }, hit, "坦克以外的人吃到死刑").WithAttribution(others), others, HitPenalty.Death);
            var tanks = hit.Where(slot => slot < 2 && IsAlive(slot)).ToArray();
            if (tanks.Length != 1 || Invulnerable(tanks[0]))
                return;
            // 打法是單獨承受時，沒開無敵是被點名那個人的責任，不是沒來分攤的人。
            var absent = solo >= 0 ? new[] { solo } : new[] { 0, 1 }.Except(tanks).ToArray();
            Punish(MechanicError.Fixed(name, new[] { 0, 1 }, hit, "只有一名坦克承受，也沒有開無敵").WithAttribution(absent), tanks, HitPenalty.Death);
        }
    }
}
