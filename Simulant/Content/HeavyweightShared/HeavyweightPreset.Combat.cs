using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Simulation.Checks;
using Simulant.Simulation;
using Simulant.Simulation.Incoming;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Runtime.PlayerActions;
using Simulant.Simulation.Stats;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using CharacterEntity = Simulant.Core.Entity.Character;
using StatusTable = Simulant.Game.FFCS.Client.Game.StatusManager;

namespace Simulant.Content.HeavyweightShared
{
    // 依輸出扣血與首領傷害。規則同絕 光暗未來殲滅戰，資料由各層提供（CombatData），純計算在 CombatPlan.cs。
    // 狀態都放在流程的最上層，串接的段落共用同一份。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        // ── 選項 ──
        [SimOption(IsOptional = true)] public bool DamageMode { get; set; }
        [SimOption(IsOptional = true)] public bool IncomingMode { get; set; }

        protected virtual CombatData Combat => null;
        /// <summary>流程零點是開怪後第幾秒。</summary>
        protected virtual double CombatStart => 0;
        /// <summary>首領被打的過程。</summary>
        protected virtual DamageCurve BossCurve => null;
        /// <summary>同時在場的首領與各自被打的過程。預設只有一隻。</summary>
        protected virtual (string Name, SimActor Actor, DamageCurve Curve)[] CombatBosses => new[] { ("首領", Boss, BossCurve) };
        /// <summary>首領之間血量平均的時間（開怪後秒數）。</summary>
        protected virtual double[] AverageTimes => Array.Empty<double>();
        /// <summary>會持續扣血的狀態與每一跳的編號。</summary>
        protected virtual IReadOnlyDictionary<ushort, uint> DamageOverTime => null;

        /// <summary>身上的減益、首領的增益讓這一下變成多少（佔血量上限的比例）。</summary>
        protected virtual double DamageTaken(int slot, uint action, double fraction, bool periodic) => fraction;

        protected bool DamageActive => Root.DamageMode && Combat != null;
        protected bool IncomingActive => Root.IncomingMode && Combat != null;
        protected double BattleNow => Root.Now + Root.CombatStart;

        protected static CheckBoxOption DamageOption()
            => new CheckBoxOption(nameof(DamageMode), "依傷害輸出扣血（要自己打出該位置的傷害）", false,
                "勾選時，隊友的輸出照一場公開擊殺紀錄自動扣，你那個位置的份要自己打；寵物與持續傷害也自動扣。" +
                "你的每一下用紀錄裡同職業同技能的平均，暴擊、直擊隨機，不看你身上的裝備。" +
                "首領與小怪打完才會倒，沒打完就照實際機制處理。陣亡沒有輸出，傷害降低時輸出只剩 10%。");

        protected static CheckBoxOption IncomingOption()
            => new CheckBoxOption(nameof(IncomingMode), "首領攻擊傷害（要自己開減傷，實驗性）", false,
                "勾選時，首領的每一招照公開擊殺紀錄的數值扣血，減傷與護盾照狀態生效，血量歸零就陣亡。" +
                "隊友照紀錄開減傷、上護盾、補血；你那個位置的減傷與治療要自己按。勾選時隊友的職業固定成紀錄那一場的職業。");

        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingActive ? Combat.Jobs.Select(job => AutoRole.Fixed((Job)job)).ToArray() : null;
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingActive ? Combat.MaxHp : null;

        private void StartCombat(double seekCut)
        {
            if (DamageActive)
                StartDamage(seekCut);
            if (IncomingActive)
                StartIncoming(seekCut);
        }

        protected override void OnStop()
        {
            StopIncoming();
            if (Scene?.EntityManager != null)
            {
                Scene.EntityManager.ActionResolved = null;
                Scene.EntityManager.PlayerOutputScale = null;
            }
            base.OnStop();
        }

        // ── 依輸出扣血 ──
        private const double DrainInterval = 0.25;
        private const double DamageDownFactor = 0.1;

        private sealed class Fight
        {
            internal string Name;
            internal SimActor Actor;
            internal DamagePool.Target Target;
            internal Action Downed;
            internal bool Reported;
        }

        private readonly DamagePool _pool = new DamagePool();
        private readonly ConcurrentDictionary<uint, Fight> _fights = new ConcurrentDictionary<uint, Fight>();
        private readonly List<Fight> _allFights = new List<Fight>();
        private double _drained, _damageFrom, _dealt;
        private bool _damageReported;

        private void StartDamage(double seekCut)
        {
            _drained = _damageFrom = CombatStart + seekCut;
            var bosses = CombatBosses;
            var fractions = DamagePool.LoggedFractions(bosses.Select(item => item.Curve).ToArray(), AverageTimes, _drained);
            for (var i = 0; i < bosses.Length; i++)
            {
                var (name, actor, curve) = bosses[i];
                var boss = new DamagePool.Target(curve, curve.MaxHp, main: true) { Active = true };
                boss.Hp = Math.Max(1, boss.MaxHp * fractions[i]);
                AddFight(name, actor, boss, () =>
                {
                    bool all;
                    lock (_pool)
                        all = _pool.Targets.Where(target => target.Main).All(target => target.Down);
                    if (all)
                        BossDefeated();
                    else
                        BossDowned(actor);
                });
            }
            HookPlayerDamage();
            Poll(DrainInterval, Drain, "依輸出扣血");
        }

        /// <summary>其中一隻首領倒下，還有別的首領活著。</summary>
        protected virtual void BossDowned(SimActor boss) { }

        /// <summary>首領的血量變成平均值。</summary>
        protected void AverageBosses()
        {
            var root = Root;
            if (!root.DamageActive || root._allFights.Count == 0)
                return;
            lock (root._pool)
                root._pool.AverageMains();
        }

        /// <summary>機制打掉小怪一部分血量（佔最大值的比例）。</summary>
        protected void DamageAdd(SimActor actor, double fraction)
        {
            if (!Root._fights.TryGetValue(actor.Id, out var fight))
                return;
            lock (Root._pool)
                fight.Target.Hit(fraction * fight.Target.MaxHp, BattleNow);
        }

        /// <summary>全部首領的血量都歸零。</summary>
        protected virtual void BossDefeated() { }

        /// <summary>小怪出現、可以被打。floorUntil 之前（開怪後秒數）打不死；practiceOnly 是隊友打不到的目標。</summary>
        protected void FightAdd(string name, SimActor actor, DamageCurve curve, uint maxHp, Action downed, double floorUntil = 0, bool practiceOnly = false)
        {
            var root = Root;
            var target = new DamagePool.Target(curve, maxHp, main: false) { Active = true, Private = practiceOnly, FloorUntil = floorUntil };
            // 從中途開始時，紀錄裡在這之前打掉的份先扣。
            if (curve != null)
                target.Hp = Math.Max(1, maxHp - curve.Total(root._damageFrom));
            root.AddFight(name, actor, target, downed);
        }

        /// <summary>這個小怪沒有出現：紀錄裡打它的份改打別的目標。</summary>
        protected void FightSkip(DamageCurve curve)
        {
            var target = new DamagePool.Target(curve, curve.MaxHp, main: false) { Active = true };
            target.Hp = 0;
            lock (Root._pool)
                Root._pool.Add(target);
        }

        /// <summary>不再計算這個目標（被機制收掉，不是被打倒）。</summary>
        protected void AbandonFight(SimActor actor)
        {
            if (!Root._fights.TryRemove(actor.Id, out var fight))
                return;
            lock (Root._pool)
            {
                fight.Reported = true;
                fight.Target.Hp = 0;
            }
        }

        protected bool IsFighting(SimActor actor) => Root._fights.ContainsKey(actor.Id);

        private void AddFight(string name, SimActor actor, DamagePool.Target target, Action downed)
        {
            var fight = new Fight { Name = name, Actor = actor, Target = target, Downed = downed };
            lock (_pool)
            {
                _pool.Add(target);
                _allFights.Add(fight);
            }
            _fights[actor.Id] = fight;
            Show(fight);
        }

        private void HookPlayerDamage()
        {
            if (IsDemo)
            {
                _host.LogSim("依輸出扣血：開啟（示範模式，八個位置的輸出都自動扣）。");
                return;
            }
            var job = (uint)Scene.Party[Self].Entity.Job;
            var slot = Self;
            var data = Combat;
            _host.LogSim($"依輸出扣血：開啟。練習者職業編號 {job}，" +
                (data.ActionDamage.ContainsKey(job) ? "每一下用紀錄裡這個職業同技能的平均。" : "紀錄裡沒有這個職業，每一下用這個位置的平均。"));
            Scene.EntityManager.PlayerDamageResolver = (source, action, target) =>
                _fights.ContainsKey(target.Id) ? (uint)(data.DamageFor(job, slot, action) * OutputFactor(slot)) : (uint?)null;

            // 平均已經包含暴擊與直擊，這裡只把它拆成隨機的大小，長期平均不變。機率用紀錄裡兩位輸出的屬性〔FF Logs〕。
            var profile = new CombatProfile(100, false, 6794, 150, 2447, 3577, 1953, CombatStatMath.BaseSubStat);
            var scaler = new DamageScaler(profile, profile);
            var random = new Random();
            Scene.EntityManager.PlayerDamageRoll = (source, action, target, amount, flags) =>
            {
                (double Multiplier, bool Crit, bool DirectHit) roll;
                lock (random)
                    roll = scaler.Roll(random, (flags & 0x20) != 0, (flags & 0x40) != 0);
                return ((uint)Math.Max(1, Math.Round(amount * roll.Multiplier)), (byte)(flags | (roll.Crit ? 0x20 : 0) | (roll.DirectHit ? 0x40 : 0)));
            };
            Scene.EntityManager.PlayerDamageApplied = (source, action, target, amount) =>
            {
                if (IsReplay || !_fights.TryGetValue(target.Id, out var fight))
                    return;
                lock (_pool)
                {
                    if (!fight.Target.Active || fight.Target.Down)
                        return;
                    // 關著自己的籠子不在輸出統計裡，紀錄的份也沒有算它。
                    if (!fight.Target.Private)
                        _dealt += amount;
                    fight.Target.Hit(amount, BattleNow);
                }
                Show(fight);
            };
        }

        // 練習者打不動的目標，例如關著別人的籠子。
        private readonly ConcurrentDictionary<uint, byte> _untouchable = new ConcurrentDictionary<uint, byte>();
        /// <summary>練習者打這個目標有沒有傷害。</summary>
        protected void SetUntouchable(SimActor actor, bool untouchable)
        {
            if (untouchable)
                Root._untouchable[actor.Id] = 0;
            else
                Root._untouchable.TryRemove(actor.Id, out _);
        }

        /// <summary>沒有勾依輸出扣血時，傷害降低與打不動的目標一樣會反映在練習者打出的數字上。</summary>
        private void HookOutputScale()
        {
            _untouchable.Clear();
            if (!IsDemo)
                Scene.EntityManager.PlayerOutputScale = target => _untouchable.ContainsKey(target.Id) ? 0 : OutputFactor(Self);
        }

        /// <summary>輸出倍率：陣亡 0，傷害降低 0.1（使用者說明的規則 6）。</summary>
        private double OutputFactor(int slot)
            => !IsAlive(slot) ? 0 : Scene.Party[slot].HasStatus(new StatusDef(DamageDownStatus)) ? DamageDownFactor : 1;

        /// <summary>立刻結算到現在為止的輸出。限時打倒的目標在判定前要先結算，否則會差最後一次輪詢〔離線重播：水牢〕。</summary>
        protected void SettleDamage()
        {
            if (DamageActive)
                Root.Drain();
        }

        /// <summary>限時到了還沒打倒：先結算到現在的輸出再看。</summary>
        protected bool Survived(SimActor actor)
        {
            SettleDamage();
            return IsFighting(actor);
        }

        private bool Drain()
        {
            if (_finished)
                return false;
            var now = BattleNow;
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            Fight[] fights;
            lock (_pool)
            {
                fights = _allFights.Where(fight => !fight.Reported).ToArray();
                if (replay != null)
                {
                    // 重播時血量照紀錄，倒下的時間才會和當時相同。
                    foreach (var fight in fights)
                        if (fight.Actor.IsActive && replay.RecordedHpFraction(fight.Actor, out var fraction))
                        {
                            // 門神倒下時血量留 1（要播最後一招，不播倒地），紀錄裡不會有 0；棺材機在能被打倒之前也停在 1，那時還不算倒下。
                            var hp = fraction * fight.Target.MaxHp;
                            fight.Target.Hp = hp < 1.5 && now >= fight.Target.FloorUntil ? 0 : hp;
                        }
                }
                else if (now > _drained)
                {
                    _pool.Advance(_drained, now, IsDemo ? -1 : Self, OutputFactor);
                    _drained = now;
                }
            }
            foreach (var fight in fights)
            {
                Show(fight);
                if (!fight.Target.Down || fight.Reported)
                    continue;
                fight.Reported = true;
                _fights.TryRemove(fight.Actor.Id, out _);
                _host.LogSim(FormattableString.Invariant($"【依輸出扣血】開怪後 {now:0.0} 秒打倒{fight.Name}。"));
                fight.Downed?.Invoke();
            }
            return !_finished;
        }

        /// <summary>依比例顯示血量。歸零的那一下留給 Downed 處理，這裡最低顯示 1。</summary>
        private static void Show(Fight fight)
        {
            if (!fight.Actor.IsActive || fight.Reported)
                return;
            var max = fight.Actor.Entity.MaxHp;
            if (max >= 2)
                fight.Actor.SetHp((uint)Math.Max(1, Math.Min(max, Math.Ceiling(fight.Target.Hp / fight.Target.MaxHp * max))));
        }

        private void ReportDamage()
        {
            if (_damageReported || !DamageActive || _drained <= _damageFrom)
                return;
            _damageReported = true;
            double left, dealt;
            lock (_pool)
            {
                left = 100 * _pool.Targets.Where(target => target.Main).Average(target => target.Hp / target.MaxHp);
                dealt = _dealt;
            }
            var logged = 100 * DamagePool.LoggedFractions(CombatBosses.Select(item => item.Curve).ToArray(), AverageTimes, _drained).Average();
            var message = FormattableString.Invariant($"首領血量剩 {left:0.0}%，紀錄這時是 {logged:0.0}%。");
            if (!IsDemo && !IsReplay)
            {
                var expected = _pool.Targets.Where(target => target.Curve != null)
                    .Sum(target => target.Curve.Direct(Self, _drained) - target.Curve.Direct(Self, _damageFrom));
                message = FormattableString.Invariant($"你的直接傷害 {dealt:0}，紀錄同位置同一段時間是 {expected:0}（達成 {(expected < 1 ? 100 : 100 * dealt / expected):0}%）。") + message;
            }
            _host.LogSim("【輸出統計】" + message);
            GameChat.SendEcho("【輸出統計】" + message, playSound: false);
        }

        // ── 首領傷害 ──
        private const double DotInterval = 3, CarryShieldSeconds = 10;
        private SimEntityManager _incomingOwner;
        private readonly ShieldLedger _shields = new ShieldLedger();
        private readonly Dictionary<uint, byte> _shieldBars = new Dictionary<uint, byte>();
        private Dictionary<uint, int> _slotOf;
        private readonly HashSet<uint> _estimatedLogged = new HashSet<uint>();
        private bool _incomingWarned;
        private int _nextHealer;

        private void StartIncoming(double seekCut)
        {
            var data = Combat;
            _slotOf = Scene.Party.Select((actor, slot) => (actor.Id, slot)).ToDictionary(item => item.Id, item => item.slot);
            _incomingOwner = PluginHost.Instance?.PlayerActions.EncounterEntities ?? Scene.EntityManager;
            _incomingOwner.ShieldsAbsorbByAmount = true;
            _incomingOwner.StatusApplied = OnShieldApplied;
            if (!IsDemo)
            {
                var job = (uint)Scene.Party[Self].Entity.Job;
                _incomingOwner.PlayerHealResolver = (source, action, recipient, original) => PracticeHeal(job, action, recipient);
                _incomingOwner.PeriodicHealResolver = (source, target, status, original) => PracticeHeal(job, 1000000u + status, target);
            }

            var start = CombatStart + seekCut;
            var statuses = 0;
            foreach (var buff in data.Statuses)
            {
                if (buff.Source == Self && !IsDemo)
                    continue;
                var planned = buff;
                if (planned.At < start)
                {
                    // 從中途開始：之前上的、還沒到期的補上剩下的時間。護盾多半已經被打掉，只補剛上的〔自訂〕。
                    if (planned.At + planned.Seconds <= start + 0.5 || data.ShieldSize.ContainsKey(planned.Status) && planned.At < start - CarryShieldSeconds)
                        continue;
                    planned.Seconds -= start - planned.At;
                    planned.At = start;
                }
                statuses++;
                ScheduleAtOrNow(planned.At - CombatStart, () => Safely(() => PlayBuff(planned)), "首領傷害：隊友的減傷");
            }
            foreach (var group in data.Heals.Where(heal => heal.At >= start && (heal.Source != Self || IsDemo)).GroupBy(heal => heal.At))
            {
                var heals = group.ToArray();
                ScheduleAtOrNow(group.Key - CombatStart, () => Safely(() =>
                {
                    foreach (var heal in heals)
                        if (IsAlive(heal.Source) && IsAlive(heal.Target))
                            Restore(heal.Target, heal.Amount * HpScale(heal.Target), Scene.Party[heal.Source].Id);
                }), "首領傷害：隊友的治療");
            }
            Poll(IncomingTopUp.Interval / 2, TopUp, "首領傷害：補師補血");
            Poll(1, RefreshShieldBars, "首領傷害：護盾條");
            if (DamageOverTime != null)
                Poll(DotInterval, TickDots, "首領傷害：持續傷害");
            _host.LogSim($"【首領傷害】開啟（實驗性）。隊友的減傷與護盾 {statuses} 項，" + (IsDemo ? "替身照紀錄放。" : "你那個位置的減傷與治療要自己按。"));
        }

        private void StopIncoming()
        {
            var owner = _incomingOwner;
            if (owner == null)
                return;
            _incomingOwner = null;
            foreach (var manager in new[] { owner, Scene?.EntityManager }.Where(manager => manager != null).Distinct())
            {
                manager.ShieldsAbsorbByAmount = false;
                manager.StatusApplied = null;
                manager.PlayerHealResolver = null;
                manager.PeriodicHealResolver = null;
                manager.ActionResolved = null;
            }
            _shields.Clear();
            Safely(() =>
            {
                foreach (var actor in Scene.Party.Where(actor => actor.IsActive && _shieldBars.TryGetValue(actor.Id, out var shown) && shown != 0))
                    actor.ActorControl(ActorControlCategory.SetShieldPercent, 0);
            });
        }

        private void Safely(Action action)
        {
            try
            {
                action();
            }
            catch (Exception error) when (!(error is SimMechanicFailedException) && !(error is OperationCanceledException))
            {
                if (!_incomingWarned)
                    _host.LogWarning("【首領傷害】執行失敗（只記一次）：" + error.Message);
                _incomingWarned = true;
            }
        }

        private double HpScale(int slot) => (double)Scene.Party[slot].Entity.MaxHp / Combat.MaxHp[slot];

        /// <summary>護盾的量：這一層的紀錄優先，沒有時用絕 光暗未來殲滅戰的表依血量比例換算，再沒有就用血量上限的 10%〔自訂〕。</summary>
        private double ShieldAmount(ushort status, int slot, double maxHp)
        {
            if (Combat.ShieldSize.TryGetValue(status, out var size))
                return size * maxHp / Combat.MaxHp[slot];
            if (FruIncomingData.ShieldSize.TryGetValue(status, out var other))
                return other * maxHp / FruIncomingData.MaxHp[slot];
            // 被打到就消失的減傷不是護盾，記 0，下一次被打到時移除。
            return FruIncomingData.Mitigations.ContainsKey(status) ? 0 : 0.1 * maxHp;
        }

        // 可能在管理器的鎖裡呼叫，只能更新帳本。
        private void OnShieldApplied(CharacterEntity actor, ushort status, CharacterEntity source, bool breaksOnDamage)
        {
            if (breaksOnDamage && actor != null && source != null && _slotOf.TryGetValue(actor.Id, out var slot))
                _shields.Add(actor.Id, status, source.Id, ShieldAmount(status, slot, actor.MaxHp));
        }

        private uint? PracticeHeal(uint job, uint key, CharacterEntity recipient)
        {
            if (recipient == null || recipient.Hp == 0 || !_slotOf.TryGetValue(recipient.Id, out var slot))
                return null;
            if (Combat.PlayerHeal.TryGetValue(job, out var heals) && heals.TryGetValue(key, out var amount))
                return (uint)Math.Round((double)amount * recipient.MaxHp / Combat.MaxHp[slot]);
            if (FruIncomingData.PlayerHeal.TryGetValue(job, out var others) && others.TryGetValue(key, out var other))
                return (uint)Math.Round(other * recipient.MaxHp / FruIncomingData.MaxHp[slot]);
            return null;
        }

        private void PlayBuff(PlannedBuff buff)
        {
            if (_incomingOwner == null || !IsAlive(buff.Source))
                return;
            var source = Scene.Party[buff.Source];
            if (buff.Target < 0)
            {
                // 有兩隻首領時都上：減傷判定只看主要的那一隻。
                foreach (var boss in CombatBosses.Select(item => item.Actor))
                    if (boss != null && boss.IsActive && boss.Entity.Hp != 0)
                        boss.SetStatus(buff.Status, (float)buff.Seconds, 0, source);
                return;
            }
            if (!IsAlive(buff.Target))
                return;
            var target = Scene.Party[buff.Target];
            if (!Combat.ShieldSize.ContainsKey(buff.Status))
            {
                target.SetStatus(buff.Status, (float)buff.Seconds, 0, source);
                return;
            }
            Scene.EntityManager.SetShieldStatus(target, buff.Status, (float)buff.Seconds, 0, source);
            if (buff.Shield > 0)
                _shields.Add(target.Id, buff.Status, source.Id, buff.Shield * HpScale(buff.Target));
            RefreshShieldBar(target);
        }

        private void Restore(int slot, double amount, uint source)
        {
            var entity = Scene.Party[slot].Entity;
            var healed = (uint)Math.Min(Math.Max(0, Math.Round(amount)), entity.MaxHp - entity.Hp);
            if (healed == 0)
                return;
            PlayerActionRules.RestoreHp(entity, healed);
            entity.ActorControl(ActorControlCategory.HotDot, 0, 4u, healed, source);
        }

        /// <summary>
        /// 兩位模擬補師在紀錄的治療之外輪流補血：先補血量最低、不到八成的人，否則補沒滿血的坦克〔自訂〕。
        /// 模擬的點名和紀錄不同，只照紀錄補會漏掉被點到的人。練習者是補師時，他那一份不代補。
        /// </summary>
        private bool TopUp()
        {
            if (_incomingOwner == null || _finished)
                return false;
            Safely(() =>
            {
                var healer = IncomingTopUp.HealerSlots[_nextHealer++ % IncomingTopUp.HealerSlots.Length];
                if (!IncomingTopUp.Acts(healer, Self, IsDemo) || !IsAlive(healer))
                    return;
                double Ratio(int slot) => (double)Scene.Party[slot].Entity.Hp / Scene.Party[slot].Entity.MaxHp;
                var pick = AliveSlots.Where(slot => Ratio(slot) < 0.8 || slot < 2 && Ratio(slot) < 1).OrderBy(Ratio).Select(slot => (int?)slot).FirstOrDefault();
                if (pick is int target)
                    Restore(target, IncomingTopUp.Fraction * Scene.Party[target].Entity.MaxHp, Scene.Party[healer].Id);
            });
            return true;
        }

        private bool TickDots()
        {
            if (_incomingOwner == null || _finished)
                return false;
            foreach (var slot in AliveSlots.ToArray())
            {
                var ids = ReadStatuses(Scene.Party[slot]).Select(item => item.Status).ToArray();
                foreach (var dot in DamageOverTime.Where(dot => ids.Contains(dot.Key)))
                    Hurt(slot, dot.Value, 1, periodic: true);
            }
            return true;
        }

        /// <summary>一招打到人的時候依紀錄的比例扣血。隊友與練習者自己的技能不算。</summary>
        private void OnActionResolved(SimActor source, uint action, SimActor[] hits)
        {
            if (_incomingOwner == null || Finished || hits.Length == 0 || _slotOf.ContainsKey(source.Id))
                return;
            // 首領本體的讀條多半只是演出，傷害由輔助施法者另外出招；本體的招式有紀錄才算，免得同一招扣兩次。
            if (CombatBosses.Any(item => item.Actor == source) && !Combat.Hits.ContainsKey(action))
                return;
            var victims = hits.Select(actor => _slotOf.TryGetValue(actor.Id, out var slot) ? slot : -1).Where(IsAlive).Distinct().ToArray();
            foreach (var slot in victims)
                Hurt(slot, action, victims.Length, periodic: false);
        }

        private void Hurt(int slot, uint action, int victims, bool periodic) => Safely(() =>
        {
            if (!IsAlive(slot) || Root._doomed.ContainsKey(slot))
                return;
            var actor = Scene.Party[slot];
            var fraction = DamageTaken(slot, action, Combat.Fraction(action, slot, victims, out var physical, out var estimated), periodic);
            if (estimated && _estimatedLogged.Add(action))
                _host.LogSim($"【首領傷害】技能 {action} 沒有紀錄，用其他要躲的範圍的水準（推論）。");
            var pairs = ReadStatuses(actor);
            var mitigation = HitMitigationRules.Resolve(physical ? DamageKind.Physical : DamageKind.Magical, actor, Scene.Party,
                new HashSet<ushort>(pairs.Select(item => item.Status)), pairs,
                Combat.IgnoreBossDebuffs?.Contains(action) == true ? Enumerable.Empty<ushort>() : ReadStatuses(Boss).Select(item => item.Status), FruIncomingData.Mitigations);
            if (mitigation.Invulnerable)
                return;

            var entity = actor.Entity;
            var raw = entity.MaxHp * fraction;
            var report = new List<(ushort Status, uint Source, double Absorbed, bool Depleted)>();
            var left = _shields.Absorb(actor.Id, raw * mitigation.Multiplier, (status, from) => pairs.Contains((status, from)), report);
            foreach (var status in report.Where(item => item.Depleted).Select(item => item.Status).Distinct())
                BreakShield(actor, status);
            RefreshShieldBar(actor);

            var damage = (uint)Math.Max(0, Math.Round(left));
            var hp = entity.Hp;
            var fatal = damage >= hp && !mitigation.HpFloor;
            if (fatal && KeepsAlive(slot, action, victims, pairs))
            {
                fatal = false;
                if (_rescued.Add((slot, action)))
                    _host.LogSim(FormattableString.Invariant($"【首領傷害】{Roles[slot]} 照紀錄補的血不夠撐過技能 {action}（受到 {damage}、當時 {hp}），留 1 點血繼續。"));
                damage = Math.Max(1, damage);
            }
            if (slot == Self && !periodic || fatal)
                _host.LogSim(FormattableString.Invariant($"【首領傷害】{Roles[slot]} 技能 {action}：原始 {raw:0}，減傷 {1 - mitigation.Multiplier:0%}，護盾吸收 {raw * mitigation.Multiplier - left:0}，扣 {damage}，剩 {(fatal ? 0 : Math.Max(1, (long)hp - damage))}。"));
            if (damage == 0)
                return;
            entity.ActorControl(ActorControlCategory.HotDot, 0, 3u, damage, Boss.Id);
            if (!fatal)
            {
                actor.TakeDamage(Math.Min(damage, hp - 1));
                return;
            }
            GameChat.SendEcho(FormattableString.Invariant($"【首領傷害】{Roles[slot]} 被打死：受到 {damage}，當時血量 {hp}，減傷 {1 - mitigation.Multiplier:0%}。"), playSound: slot == Self);
            Kill(new[] { slot }, "首領傷害");
        });

        private readonly HashSet<(int, uint)> _rescued = new HashSet<(int, uint)>();

        /// <summary>
        /// 替身站位正確，只因為減傷與治療照另一隊的紀錄放、和這一輪的點名對不上而死，是模擬的誤差，留 1 點血。
        /// 練習者造成的不擋：自己被打死、自己是補師沒補、該放的減傷沒放、分攤人數不足、被失誤波及都照樣陣亡（使用者 2026-12-27 的規定）。
        /// 站錯位置的陣亡由各機制的 Punish 判定，不經過這裡。
        /// </summary>
        private bool KeepsAlive(int slot, uint action, int victims, IReadOnlyCollection<(ushort Status, uint Source)> pairs)
        {
            if (IsReplay || !IsDemo && slot == Self)
                return false;
            if (Combat.Shared != null && Combat.Shared.TryGetValue(action, out var usual) && victims < usual)
                return false;
            // 剛失誤多挨了一下，血不夠是失誤的後果。
            if (JustFaulted(slot))
                return false;
            if (IsDemo)
                return true;
            if (Self == 2 || Self == 3)
                return false;
            var now = BattleNow;
            var onBoss = ReadStatuses(Boss).Select(item => item.Status).ToArray();
            return !Combat.Statuses.Any(buff => buff.Source == Self && buff.At <= now && now <= buff.At + buff.Seconds
                && (buff.Target == slot && !pairs.Any(item => item.Status == buff.Status) || buff.Target < 0 && !onBoss.Contains(buff.Status)));
        }

        private void BreakShield(SimActor actor, ushort status)
        {
            Scene.EntityManager.BreakShields(actor.Entity, status);
            var player = PluginHost.Instance?.PlayerActions.Entities;
            if (player != null && !ReferenceEquals(player, Scene.EntityManager))
                player.BreakShields(actor.Entity, status);
        }

        private bool RefreshShieldBars()
        {
            if (_incomingOwner == null || _finished)
                return false;
            foreach (var actor in Scene.Party.Where(actor => actor.IsActive))
                RefreshShieldBar(actor);
            return true;
        }

        private void RefreshShieldBar(SimActor actor) => Safely(() =>
        {
            var pairs = ReadStatuses(actor);
            var remaining = actor.Entity.Hp == 0 ? 0 : _shields.Remaining(actor.Id, (status, source) => pairs.Contains((status, source)));
            var percent = (byte)Math.Min(100, Math.Round(remaining * 100 / Math.Max(1, actor.Entity.MaxHp)));
            if (_shieldBars.TryGetValue(actor.Id, out var shown) ? shown == percent : percent == 0)
                return;
            actor.ActorControl(ActorControlCategory.SetShieldPercent, percent);
            _shieldBars[actor.Id] = percent;
        });

        protected static HashSet<(ushort Status, uint Source)> ReadStatuses(SimActor actor)
        {
            var result = new HashSet<(ushort, uint)>();
            if (actor == null || !actor.IsActive)
                return result;
            var table = actor.Entity.Native.StatusManager.ReadStatusTable();
            for (var offset = 0; table != null && offset + StatusTable.StatusSize <= table.Length; offset += StatusTable.StatusSize)
            {
                var id = StatusTable.ReadStatusId(table, offset);
                if (id != 0)
                    result.Add((id, BitConverter.ToUInt32(table, offset + 8)));
            }
            return result;
        }
    }
}
