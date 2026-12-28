using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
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
        // 踩到火會有灼傷，離開就消失；約 2 秒後第一次扣血，未減傷約 15 萬到 18 萬〔FF Logs〕。
        /// <summary>踩到時的灼傷狀態。預設是第二層火圈的灼傷 II〔FF Logs〕。</summary>
        protected virtual ushort BurnStatus => 3065;
        private const float BurnSeconds = 9999;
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
                fire.Object = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    // 消退中的舊火還佔著編號，所以輪流使用，不從頭開始。
                    Index = (byte)(Root._nextFireObject++ % 40),
                    BaseId = objectId,
                    EventId = Scene.EntityManager.DirectorId,
                    Pos = new Vector3(position, 0),
                    Heading = (float)heading
                });
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                _host.LogWarning($"「{name}」的場地物件生成失敗（{error.Message}），判定仍然有效。");
            }
            Root._fires.Add(fire);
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

        protected bool NearFire(Vector2 position)
        {
            var around = new[] { position, position + new Vector2(1, 0), position - new Vector2(1, 0), position + new Vector2(0, 1), position - new Vector2(0, 1) };
            return Root._fires.ToArray().Any(fire => around.Any(fire.Contains));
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
                    actor.SetStatus(BurnStatus, BurnSeconds, 0, Boss);
                    Report(MechanicError.Rule("地上的火", new[] { slot }, $"站在{fire.Name}留下的火裡").WithAttribution(new[] { slot }));
                }
                else if (fire == null && _inFire[slot])
                    actor.RemoveStatus(BurnStatus, Boss);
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
        /// 雙坦分攤的死刑：坦克以外的人被打到就陣亡（規則 3）；只有一名坦克而且沒開無敵也陣亡〔推論〕。
        /// </summary>
        protected void SharedBuster(string name, IReadOnlyCollection<int> hit)
        {
            if (Finished)
                return;
            var others = hit.Where(slot => slot > 1).ToArray();
            if (others.Length > 0)
                Punish(MechanicError.Fixed(name, new[] { 0, 1 }, hit, "坦克以外的人吃到死刑").WithAttribution(others), others, HitPenalty.Death);
            var tanks = hit.Where(slot => slot < 2 && IsAlive(slot)).ToArray();
            if (tanks.Length != 1 || Invulnerable(tanks[0]))
                return;
            var absent = new[] { 0, 1 }.Except(tanks).ToArray();
            Punish(MechanicError.Fixed(name, new[] { 0, 1 }, hit, "只有一名坦克承受，也沒有開無敵").WithAttribution(absent), tanks, HitPenalty.Death);
        }
    }
}
