using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Concurrent;

namespace Simulant.Content.U5a.Presets
{
    // 首領血量與依輸出扣血（繁中服分支新增，2026-12-16）。規則同絕 光暗未來殲滅戰 U7aPreset.Damage.cs，數值見 Data/TeaDamageShare.cs。
    internal abstract partial class TeaPreset
    {
        /// <summary>依輸出扣血。由最上層的預設決定，串接的子段落跟著最上層。</summary>
        [SimOption(IsOptional = true)]
        public bool DamageMode { get; set; }

        protected bool DamageActive => Root.DamageMode;
        internal bool DamageModeActive => DamageActive;

        /// <summary>「依輸出扣血」的選項，各預設共用同一段說明。</summary>
        protected static CheckBoxOption DamageOption()
            => new CheckBoxOption(nameof(DamageMode), "依輸出扣血（要自己打出該位置的傷害）", false,
                "勾選時，首領的血量照使用者 ACT 記錄檔那一場的輸出自動扣，你要用自己的攻擊打掉你那個位置的份；" +
                "寵物與持續傷害自動扣。你的每一下傷害用記錄檔裡同職業同技能的平均（記錄檔沒有你的職業時用該位置的平均）。" +
                "身上有傷害降低時輸出只算 10%，陣亡的人不輸出。超過傷害紀錄時，假隊友仍會攻擊可選中的首領。滅團期限由各階段狂暴技能決定；" +
                "比記錄檔快也不會提早換階段。不勾選時血量照記錄檔的時間播放。");

        /// <summary>P2 假隊友自動轉火（2026-12-25）。由最上層的預設決定，只在依輸出扣血時有作用。</summary>
        [SimOption(IsOptional = true)]
        public bool NpcTargetSwap { get; set; } = true;

        protected bool TargetSwapActive => Root.NpcTargetSwap;

        protected static CheckBoxOption TargetSwapOption()
            => new CheckBoxOption(nameof(NpcTargetSwap), "P2 假隊友自動轉火（依輸出扣血時）", true,
                "只在勾選「依輸出扣血」時有作用。P2 兩隻首領的血量差距比記錄檔同一時間多出 3% 以上時，假隊友的遠程改打血多的那隻，" +
                "多出 6% 以上時近戰也轉，拉回 1% 以內就換回來。一隻倒下後，所有活著的假隊友都打剩下那隻。" +
                "轉火不會增加總輸出，也不改變機制站位；坦克、補師與你自己的位置不會自動轉火。");

        // 查詢發生在玩家技能的執行緒，登記與移除發生在副本的執行緒。只用最上層預設的這一份。
        private readonly ConcurrentDictionary<uint, Action<uint>> _damageTargets = new ConcurrentDictionary<uint, Action<uint>>();
        private bool _damageHooked;

        private void HookPlayerDamage()
        {
            var root = Root;
            if (root._damageHooked)
                return;
            root._damageHooked = true;
            if (IsDemo)
            {
                _host.LogSim("依輸出扣血：開啟（示範模式，八個位置的輸出都自動扣）。");
                return;
            }
            var job = (uint)Scene.Party[Self].Entity.Job;
            var slot = Self;
            _host.LogSim(FormattableString.Invariant($"依輸出扣血：開啟。練習者職業編號 {job}，") +
                (TeaDamageData.ActionDamage.ContainsKey(job) ? "使用記錄檔裡這個職業每個技能的平均傷害。" : "記錄檔沒有這個職業，每一下都用這個位置的平均傷害。"));
            Scene.EntityManager.PlayerDamageResolver = (source, action, target) =>
            {
                if (!root._damageTargets.ContainsKey(target.Id))
                    return null;
                var amount = TeaDamageShare.DamageFor(job, slot, action);
                // 傷害降低時造成的傷害降低 90%（規則 6）。
                return OutputFactor(slot) < 1 ? (uint)(amount * DamageDownFactor) : amount;
            };
            Scene.EntityManager.PlayerDamageApplied = (source, action, target, amount) =>
            {
                if (root._damageTargets.TryGetValue(target.Id, out var handler))
                    handler(amount);
            };
        }

        /// <summary>傷害降低造成的輸出倍率（降低 90%，規則 6）。</summary>
        internal const double DamageDownFactor = 0.1;

        /// <summary>某位隊員目前的輸出倍率：陣亡 0；身上有傷害降低 0.1；否則 1。</summary>
        internal double OutputFactor(int slot)
        {
            if (!IsAlive(slot))
                return 0;
            return Scene.Party[slot].Entity.HasStatus(DamageDown) ? DamageDownFactor : 1;
        }

        internal void RegisterDamageTarget(SimActor actor, Action<uint> onPlayerDamage)
        {
            HookPlayerDamage();
            Root._damageTargets[actor.Id] = onPlayerDamage;
        }

        internal void UnregisterDamageTarget(SimActor actor) => Root._damageTargets.TryRemove(actor.Id, out _);

        internal void DamageMessage(string message, bool echo)
        {
            _host.LogSim(message);
            if (echo)
                GameChat.SendEcho(message, playSound: false);
        }

        /// <summary>
        /// 開始播放一個首領的血量：勾選「依輸出扣血」時照規則扣血，沒勾時照記錄檔的時間播放。
        /// mayDieEarly 為 false 時，首領在記錄檔倒下的時間之前血量至少留 1（不會提早換階段）。
        /// logRemainderCountsAsZero 為 true 時，血量剩到記錄檔最後剩的量（倒下的那一下沒有記到，差 1～千餘點）就當作打倒；
        /// 只給記錄檔裡真的倒下、而且沒有分血的首領用（審查修正 2026-12-16，P2）。
        /// </summary>
        protected TeaBossHealth TrackHealth(string name, SimActor actor, TeaDamageTarget data, Action onZero = null, bool mayDieEarly = false,
            bool logRemainderCountsAsZero = false)
        {
            var health = new TeaBossHealth(this, name, actor, data, onZero, mayDieEarly,
                logRemainderCountsAsZero ? TeaDamageShare.Subtract(data.MaxHp, data.Total[data.Total.Length - 1]) + 1 : 0);
            health.Start();
            return health;
        }
    }

    /// <summary>
    /// 一個首領的血量（繁中服分支新增，2026-12-16）。依輸出扣血時：紀錄裡其他人的輸出照時間自動扣，練習者的直接命中由 TeaPreset 的掛鉤交過來；
    /// 首領實體的血量依比例顯示。
    /// </summary>
    internal sealed class TeaBossHealth
    {

        private readonly TeaPreset _owner;
        private readonly TeaDamageTarget _data;
        private readonly Action _onZero;
        private readonly bool _mayDieEarly;
        private bool _running;
        private double _startTime;
        private double _lastDrain;
        private double _splitLoss;

        /// <summary>血量剩這麼多（含）以下就當作打倒（記錄檔最後剩的血量）；0 為要打到 0。</summary>
        private readonly double _zeroAt;

        internal TeaBossHealth(TeaPreset owner, string name, SimActor actor, TeaDamageTarget data, Action onZero, bool mayDieEarly,
            double zeroAt = 0)
        {
            _zeroAt = Math.Max(0, zeroAt);
            _owner = owner;
            Name = name;
            Actor = actor;
            _data = data;
            _onZero = onZero;
            _mayDieEarly = mayDieEarly;
        }

        internal string Name { get; }
        internal SimActor Actor { get; }
        /// <summary>剩餘血量（以紀錄的血量上限計）。</summary>
        internal double Hp { get; private set; }
        internal double Percent => 100 * Hp / _data.MaxHp;
        internal bool Zeroed { get; private set; }
        internal double PlayerDealt { get; private set; }

        /// <summary>某個位置的直接傷害現在改打哪一個首領（P2 轉火）；null 為照紀錄打這一個。</summary>
        internal Func<int, TeaBossHealth> Redirect { get; set; }
        private TeaDamageTarget _inherited;
        private double _inheritedFrom;

        /// <summary>現在能不能接收轉火過來的傷害。</summary>
        internal bool CanReceive => _running && !Zeroed && Actor.IsActive && Actor.Entity.IsTargetable && !Invulnerable &&
            TeaDamageShare.Hittable(_data, DataTime);

        /// <summary>血量百分比比紀錄同一時間高多少（負的是比較低）。</summary>
        internal double AheadOfLog => Percent - 100 * Math.Max(0, 1 - TeaDamageShare.Total(_data, DataTime) / _data.MaxHp);

        /// <summary>另一個首領倒下後，假隊友原本打牠的直接傷害改打這一個。寵物與持續傷害分不出是誰的，不轉。</summary>
        internal void Inherit(TeaBossHealth fallen)
        {
            _inheritedFrom = fallen._lastDrain;
            _inherited = fallen._data;
        }

        // 讀條截止後不能再補算玩家命中或 NPC 續打。預設無上限。
        internal double DamageDeadline { get; set; } = double.PositiveInfinity;
        internal bool ReplayEndsAtOne { get; set; }
        private double DataTime => Math.Min(_owner.Now, DamageDeadline);

        private bool Invulnerable
        {
            get
            {
                try
                {
                    return Actor.IsActive && Actor.Entity.HasStatus((uint)StatusId.無敵);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }
        private bool Scored => _owner.DamageModeActive;
        private int ScriptSlot => _owner.IsDemo ? -1 : _owner.Self;

        internal void Start()
        {
            if (_running || Actor == null)
                return;
            _running = true;
            _startTime = DataTime;
            _lastDrain = _startTime;
            Hp = TeaDamageShare.Subtract(_data.MaxHp, TeaDamageShare.Total(_data, _startTime));
            Show();
            if (Scored)
                _owner.RegisterDamageTarget(Actor, amount =>
                {
                    // 紀錄裡沒有人打得到這個首領的時段（不可選中）不計算；首領身上有無敵時也不計算（審查修正 2026-12-16，P3 神聖審判前的至尊亞歷山大）。
                    if (!_running || _owner.Now > DamageDeadline || !TeaDamageShare.Hittable(_data, DataTime) || Invulnerable)
                        return;
                    PlayerDealt += amount;
                    Hit(amount);
                });
            _owner.Poll(0.5, () =>
            {
                if (!_running)
                    return false;
                Update();
                return true;
            }, Name + "：血量");
        }

        /// <summary>有生命活水分一半的血給活水之手（〔記錄檔〕21.9 秒）。</summary>
        internal void Split()
        {
            var loss = Hp / 2;
            _splitLoss += loss;
            Hp -= loss;
            Show();
        }

        // 讀條結束前結清上次輪詢至現在的輸出。
        internal void Settle()
        {
            if (_running && (Scored || ReplayEndsAtOne) && !Zeroed)
                Update();
        }

        private void Update()
        {
            var now = DataTime;
            if (!Scored)
            {
                // 沒勾選：照紀錄播放。
                Hp = Math.Max(0, _data.MaxHp - TeaDamageShare.Total(_data, now) - _splitLoss);
                if (ReplayEndsAtOne && Hp <= 1) Hp = 0;
                Show();
                CheckZero(now);
                return;
            }

            var from = _lastDrain;
            if (now > from)
            {
                _lastDrain = now;
                // 無敵時不扣血，也不在解除後追補該段的紀錄輸出。
                if (Invulnerable)
                    return;
                var continued = now > _data.RecordedThrough && Actor.IsActive && Actor.Entity.IsTargetable;
                var amount = TeaDamageShare.Total(_data, now) - TeaDamageShare.Total(_data, from);
                for (var slot = 0; slot < 8; slot++)
                {
                    var direct = TeaDamageShare.Direct(_data, slot, now) - TeaDamageShare.Direct(_data, slot, from);
                    var extra = continued ? TeaDamageShare.ContinuedDirect(_data, slot, ScriptSlot, from, now, _owner.OutputFactor(slot)) : 0;
                    var receiver = slot == ScriptSlot ? null : Redirect?.Invoke(slot);
                    if (receiver != null)
                    {
                        // 轉火：這個位置的份從這一個首領拿掉，同樣的量打在另一個首領身上。
                        amount -= Math.Max(0, direct);
                        receiver.Hit(Math.Max(0, direct) * _owner.OutputFactor(slot) + extra);
                        continue;
                    }
                    amount += extra;
                    if (direct <= 0)
                        continue;
                    amount -= slot == ScriptSlot ? direct : direct * (1 - _owner.OutputFactor(slot));
                }
                if (_inherited != null)
                {
                    var since = _inheritedFrom;
                    _inheritedFrom = now;
                    if (CanReceive)
                        for (var slot = 0; slot < 8; slot++)
                            amount += TeaDamageShare.InheritedDirect(_inherited, _data, slot, ScriptSlot, since, now, _owner.OutputFactor(slot));
                }
                Hit(amount);
            }
            CheckZero(now);

        }

        private void Hit(double amount)
        {
            if (amount <= 0)
                return;
            Hp = TeaDamageShare.Subtract(Hp, amount);
            Show();
            CheckZero(DataTime);
        }

        private bool Floored(double now) => !_mayDieEarly && now < _data.LogEndsAt;

        private void CheckZero(double now)
        {
            // 繁中服分支（2026-12-20）：見底的判斷改用 TeaDamageShare.Depleted（不到 1 點血也算，避免浮點殘差卡在 0.1%）。
            if (Zeroed || !_running || !TeaDamageShare.Depleted(Hp, _zeroAt) || Floored(now))
                return;
            Hp = 0;
            Zeroed = true;
            Show();
            _onZero?.Invoke();
        }

        private void Show()
        {
            if (Actor == null || !Actor.IsActive)
                return;
            var max = Actor.Entity.MaxHp;
            if (max < 2)
                return;
            var shown = Math.Ceiling(Hp / _data.MaxHp * max);
            var floor = Floored(DataTime) ? 1u : 0u;
            Actor.SetHp((uint)Math.Max(floor, Math.Min(max, shown)));
        }

        /// <summary>停止。report 為 true 時在聊天欄報告練習者這一段的輸出（只在依輸出扣血時）。</summary>
        internal void Stop(bool report)
        {
            if (!_running)
                return;
            _running = false;
            if (!Scored)
                return;
            _owner.UnregisterDamageTarget(Actor);
            if (!report || ScriptSlot < 0)
                return;
            var now = DataTime;
            var expected = TeaDamageShare.Direct(_data, ScriptSlot, Math.Min(now, _data.LogEndsAt)) - TeaDamageShare.Direct(_data, ScriptSlot, _startTime);
            var percent = expected < 1 ? 100 : 100 * PlayerDealt / expected;
            _owner.DamageMessage(FormattableString.Invariant(
                $"【輸出統計：{Name}】你的直接傷害 {PlayerDealt:0}，{_data.Source}是 {expected:0}（達成 {percent:0}%）。血量剩 {Percent:0.0}%。"), echo: true);
        }
    }
}
