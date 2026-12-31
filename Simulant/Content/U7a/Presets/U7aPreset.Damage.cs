using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Presets
{
    // 依輸出扣血與整場串接的輔助（繁中服分支新增，2026-12-12）。規則同極 永恆黑暗殲滅戰，數值見 Data/FruDamageShare.cs。
    internal abstract partial class U7aPreset
    {
        /// <summary>依輸出扣血。由最上層的預設（各「完整」預設或全程）決定，串接的子段落跟著最上層。</summary>
        [SimOption(IsOptional = true)]
        public bool DamageMode { get; set; }

        protected bool DamageActive => (_root ?? this).DamageMode;

        /// <summary>全程設定的攻略方式（FruStrategy.cs）；單獨執行各預設時為 null，照各預設自己的選項。</summary>
        internal FruStrategy RunStrategy => (_root ?? this)._strategy;
        private FruStrategy _strategy;
        protected void SetStrategy(FruStrategy strategy) => _strategy = strategy;

        protected static CheckBoxOption DamageOption()
            => new CheckBoxOption(nameof(DamageMode), "依輸出扣血（要自己打出該位置的傷害）", false,
                "勾選時，首領的血量照一份公開通關紀錄（FF Logs）那一場的輸出自動扣，你要用自己的攻擊打掉你那個位置的份；" +
                "寵物與持續傷害自動扣。你的每一下傷害用紀錄裡打同一個首領、同職業同技能的平均（紀錄裡沒有你的職業時用該位置的平均），" +
                "再照你身上的裝備（同步到 ilvl 735）與下面選的食物換算，暴擊、直擊照你的機率隨機。" +
                "首領在狂暴讀完前沒打掉就全滅。不勾選時照原本的時間播放血量。");

        // 查詢發生在玩家技能的執行緒，登記與移除發生在副本的執行緒。只用最上層預設的這一份。
        // 繁中服分支（2026-12-14）：同時記下這個首領的紀錄資料，練習者的每一下用打同一個首領的技能平均。
        private readonly ConcurrentDictionary<uint, (FruDamageTarget Data, Action<uint> OnHit)> _damageTargets =
            new ConcurrentDictionary<uint, (FruDamageTarget Data, Action<uint> OnHit)>();
        private bool _damageHooked;

        private void HookPlayerDamage()
        {
            var root = _root ?? this;
            if (root._damageHooked)
                return;
            root._damageHooked = true;

            if (IsDemo)
            {
                // 示範模式：替身不會攻擊，練習者那個位置的份也自動扣。
                _host.LogSim("依輸出扣血：開啟（示範模式，八個位置的輸出都自動扣）。");
                return;
            }

            var job = (uint)Scene.Party[Self].Entity.Job;
            var slot = Self;
            _host.LogSim(FormattableString.Invariant($"依輸出扣血：開啟。練習者職業編號 {job}，") +
                (FruDamageData.ActionDamage.ContainsKey(job) ? "使用紀錄裡這個職業每個技能打同一個首領的平均傷害。" : "紀錄裡沒有這個職業，每一下都用這個位置的平均傷害。"));
            Scene.EntityManager.PlayerDamageResolver = (source, action, target) =>
            {
                if (!root._damageTargets.TryGetValue(target.Id, out var entry))
                    return null;
                var amount = FruDamageShare.DamageFor(entry.Data, job, slot, action);
                // 傷害降低、破滅刻印（死亡刻印）都是造成的傷害降低 90%（使用者說明）。
                return OutputFactor(slot) < 1 ? (uint)(amount * DamageDownFactor) : amount;
            };
            // 繁中服分支（2026-12-16，使用者選 B）：上面的紀錄平均再乘上你的屬性和紀錄的比值、暴擊與直擊（照機率隨機）、±5% 浮動。
            // 讀不到職業資料時 scaler 為 null，維持紀錄的平均（不擲骰）。見 U7aPreset.Stats.cs。
            // 繁中服分支（2026-12-16）：模擬開始時已經算好（PreparePracticeStats，同時顯示進食圖示）就用那一份。
            var scaler = root._practiceScalerReady ? root._practiceScaler : CreatePracticeScaler(job);
            if (scaler != null)
            {
                var random = new Random();
                Scene.EntityManager.PlayerDamageRoll = (source, action, target, amount, flags) =>
                {
                    (double Multiplier, bool Crit, bool DirectHit) roll;
                    lock (random)
                        roll = scaler.Roll(random, (flags & 0x20) != 0, (flags & 0x40) != 0);
                    var scaled = (uint)Math.Max(1, Math.Round(amount * roll.Multiplier));
                    return (scaled, (byte)(flags | (roll.Crit ? 0x20 : 0) | (roll.DirectHit ? 0x40 : 0)));
                };
            }
            Scene.EntityManager.PlayerDamageApplied = (source, action, target, amount) =>
            {
                if (root._damageTargets.TryGetValue(target.Id, out var entry))
                    entry.OnHit(amount);
            };
        }

        /// <summary>傷害降低與破滅刻印造成的傷害倍率（降低 90%，使用者說明）。</summary>
        internal const double DamageDownFactor = 0.1;

        /// <summary>
        /// 某位隊員目前的輸出倍率：陣亡 0；身上有傷害降低或破滅刻印（死亡刻印）0.1；否則 1。
        /// 依輸出扣血時，模擬隊員照紀錄的輸出乘上這個倍率，練習者的每一下也乘上這個倍率（使用者要求：犯錯就打不掉）。
        /// </summary>
        internal double OutputFactor(int slot)
        {
            if (slot < 0 || slot >= Scene.Party.Count || !IsAlive(slot))
                return 0;
            var entity = Scene.Party[slot].Entity;
            return entity.HasStatus(DamageDown) || entity.HasStatus(StatusId.死亡刻印) ? DamageDownFactor : 1;
        }

        internal void RegisterDamageTarget(SimActor actor, FruDamageTarget data, Action<uint> onPlayerDamage)
        {
            HookPlayerDamage();
            (_root ?? this)._damageTargets[actor.Id] = (data, onPlayerDamage);
        }

        internal void UnregisterDamageTarget(SimActor actor) => (_root ?? this)._damageTargets.TryRemove(actor.Id, out _);

        /// <summary>
        /// 狂暴（或時間切）結算：全員陣亡，1.5 秒後判定全滅並結束模擬（繁中服分支，2026-12-12 補上；原本只結束本輪或直接中斷，沒有人陣亡）。
        /// </summary>
        protected void EnrageWipe(string mechanic, string reason)
        {
            var message = $"【{mechanic}】{reason}全員陣亡。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: true);
            Kill(Enumerable.Range(0, Scene.Party.Count));
        }

        /// <summary>易傷的秒數〔自訂〕：沒有實戰紀錄（九場通關紀錄裡沒人被這些技能打到），沿用原作者同類機制（強放逐、光之海嘯）的 1.956 秒。</summary>
        protected const float PunishVulnerabilitySeconds = 1.956f;

        /// <summary>
        /// 被機制打到的處罰（2026-12-12 補上；給繁中服新做、沒有走通用判定的段落用，規則同 FailurePenalty 與使用者確認的「易傷時再被打到必死」）：
        /// 身上已有易傷再被打到、或 lethal 為 true（傷害遠超過血量上限）就陣亡；否則附加易傷與傷害降低。
        /// 關閉「失誤致死」時照原作者的行為：致命的直接中斷模擬，非致命的只提示。
        /// </summary>
        protected void PunishHit(int slot, string mechanic, string reason, SimActor source, bool lethal = false)
        {
            if (!IsAlive(slot))
                return;
            var actor = Scene.Party[slot];
            var vulnerable = actor.Entity.HasStatus(StatusId.魔法受伤加重) || actor.Entity.HasStatus(StatusId.物理受伤加重);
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
            actor.SetStatus(StatusId.魔法受伤加重, PunishVulnerabilitySeconds, 0, source ?? Boss);
            ApplyDamageDown(new[] { slot }, source ?? Boss);
        }

        internal void DamageMessage(string message, bool echo)
        {
            _host.LogSim(message);
            if (echo)
                GameChat.SendEcho(message, playSound: false);
        }

        // ── 整場串接：提早結束的階段 ──

        private volatile bool _embedCancelled;

        /// <summary>
        /// 讓時間軸的節點在 active 回傳 false 之後不再執行（整場串接時，提早結束的階段剩下的節點不能留到下一個階段）。
        /// 節點自己另外排的後續動作（例如輪詢）不受影響。
        /// </summary>
        /// 繁中服分支（重播跳轉）：實作移到 SegmentGate.Guard，重播接續時的過濾才看得到被擋住的節點屬於哪個段落。
        internal static SimTimeline Guard(SimTimeline timeline, Func<bool> active) => SegmentGate.Guard(timeline, active);

        internal bool EmbedCancelled => _embedCancelled;

        /// <summary>為 true 時本階段在整場串接裡自己決定何時結束（依輸出扣血時看首領何時被打倒），結束時呼叫 EmbedFinished。</summary>
        internal virtual bool EmbedEndsOnItsOwn => false;
        internal Action<U7aPreset> EmbedFinished { get; set; }
        protected void NotifyEmbedFinished() => EmbedFinished?.Invoke(this);

        // ── 首領的移動與面向（2026-12-12，依九場 FF Logs 公開通關紀錄）──
        // 實戰中首領沒有在讀條、也沒有被機制鎖住時會面向一仇，一仇離開碰撞半徑＋2.5 米（模擬器的追擊距離）就會跟過去。

        /// <summary>
        /// 讓首領面向一仇，而且只有練習者本人（MT 或 ST，非示範模式）拿著一仇時才會被拉動（同實戰，拉走了機制位置也會跟著偏）；
        /// 模擬隊員或替身拿著時只轉向、不移動，預設好的站位才不會被打亂。每次更新都看當下的一仇，所以中途挑釁立即生效。
        /// 重播時 IsDemo 跟著紀錄、替身坐練習者的位子，結果和原本那場一致。
        /// 繁中服分支（2026-12-23，使用者要求）：<paramref name="npcMayPull"/> 為 true 的空檔（P3Schedule／P4Schedule 的 NpcPulls），
        /// 模擬坦克拿著一仇時首領也跟著走。改版前錄的重播沒有 UptimePositioning，照舊不動。
        /// </summary>
        protected void FollowTank(SimActor boss, bool npcMayPull = false)
        {
            if (boss != null && boss.IsActive)
                boss.FollowTopEnmityPulledOnlyBy(actor => DragRules.MayPull(SlotOf(actor), Self, IsDemo, npcMayPull, UptimePositioning));
        }

        /// <summary>
        /// 這一場是否套用空檔站位與拖動（繁中服分支，2026-12-23）。重播時照紀錄的行為版本，所以讀 PlayerBehavior，不讀目前的設定。
        /// </summary>
        protected bool UptimePositioning => Scene.EntityManager.PlayerBehavior.UptimePositioning;

        /// <summary>這個角色在小隊裡的位子，不在小隊裡（或為 null）時傳回 -1（繁中服分支，2026-12-23）。</summary>
        private int SlotOf(SimActor actor)
        {
            for (var slot = 0; actor != null && slot < Scene.Party.Count; slot++)
                if (ReferenceEquals(Scene.Party[slot], actor))
                    return slot;
            return -1;
        }

        /// <summary>首領一仇的位子，沒有時傳回 -1（繁中服分支，2026-12-23）。</summary>
        protected int TopEnmitySlot(SimActor boss) => SlotOf(boss.GetPartyEnmityOrder().FirstOrDefault());

        /// <summary>拖動時段的開始與結束記到日誌，方便對照首領移動了多少（繁中服分支，2026-12-23）。</summary>
        protected void LogDrag(string phase, bool start, SimActor boss)
        {
            if (boss == null || !boss.IsActive)
                return;
            var slot = TopEnmitySlot(boss);
            _host.LogVerbose(FormattableString.Invariant(
                $"[拖動] {phase} {(start ? "開始" : "結束")} 首領 ({boss.Pos.X:F2}, {boss.Pos.Y:F2})，一仇 {(slot < 0 ? "無" : Roles[slot])}"));
        }

        /// <summary>首領只面向一仇、不移動（實戰中首領一招接一招，沒有被拉動的空檔）。</summary>
        protected static void TurnToTank(SimActor boss)
        {
            if (boss != null && boss.IsActive)
                boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
        }

        /// <summary>首領不跟隨一仇（讀條、機制鎖定面向或瞬移期間）。</summary>
        protected static void HoldBoss(SimActor boss)
        {
            if (boss != null && boss.IsActive)
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
        }

        /// <summary>
        /// P4 結束時兩位首領原地隱去（繁中服分支，2026-12-30，〔記錄檔〕；P4 完整與轉場演出測試共用）。
        /// 先記住實體再排程：換階段時 Scene 的引用會馬上清掉。
        /// </summary>
        protected void HideP4Bosses()
        {
            var usurper = Scene.Shiva;
            var oracle = Scene.Oracle;
            Scheduler.ScheduleAfter(TransitionData.P4BossesHideAt, () =>
            {
                if (oracle != null && oracle.IsActive)
                    Play(oracle, TransitionData.OracleHideTimeline);
                if (usurper != null && usurper.IsActive)
                    Play(usurper, TransitionData.UsurperHideTimeline);
            }, "P4→P5：兩位首領隱去");
        }

        /// <summary>首領的跟隨方式（繁中服分支，重播跳轉：從段落接續時依時間表還原起點當時的方式）。</summary>
        protected enum BossFollow
        {
            Hold,
            Turn,
            Follow,
            /// <summary>模擬坦克也拉得動的空檔（繁中服分支，2026-12-23）。</summary>
            FollowNpc
        }

        /// <summary>套用 <see cref="BossFollow"/>：Hold → HoldBoss、Turn → TurnToTank、Follow 與 FollowNpc → FollowTank。</summary>
        protected void ApplyFollow(SimActor boss, BossFollow mode)
        {
            if (mode == BossFollow.Follow || mode == BossFollow.FollowNpc)
                FollowTank(boss, mode == BossFollow.FollowNpc);
            else if (mode == BossFollow.Turn)
                TurnToTank(boss);
            else
                HoldBoss(boss);
        }

        /// <summary>空檔的開始與結束換成跟隨方式的變化（開始可被拉動，結束改成 after）。npcPulls：這個開始時間的空檔是否連模擬坦克也拉得動。</summary>
        protected static IEnumerable<(double At, BossFollow State)> WindowChanges(IEnumerable<(double Start, double End)> windows,
            BossFollow after = BossFollow.Turn, Func<double, bool> npcPulls = null)
        {
            foreach (var window in windows)
            {
                yield return (window.Start, npcPulls?.Invoke(window.Start) == true ? BossFollow.FollowNpc : BossFollow.Follow);
                yield return (window.End, after);
            }
        }

        /// <summary>絕命戰士回到場中時用的跳躍技能〔FF Logs〕：紀錄裡回位前都會放 0x9CED（繁中版技能表沒有名稱）。</summary>
        protected const uint FatebreakerJump = 0x9CED;

        /// <summary>
        /// 首領用跳躍技能回到固定位置（實戰的「回到場中」）：先放技能演出，預設 0.7 秒後更新位置。heading：0 南、π/2 東、π 北。
        /// 做法同原作者時間結晶的 AddJump（技能演出後 0.58～0.77 秒落地）。
        /// </summary>
        protected void JumpBoss(SimActor boss, uint action, Vector2 position, float heading, Action landed = null, double positionDelay = 0.7)
        {
            if (boss == null || !boss.IsActive)
                return;
            boss.StopCasting();
            boss.ExecuteActionEffectAt(action, new Vector3(position, 0), heading, 1.1f);
            Scheduler.ScheduleAfter(positionDelay, () =>
            {
                if (!boss.IsActive)
                    return;
                boss.ActorMove(new Vector3(position, 0), heading, 90);
                landed?.Invoke();
            }, "首領跳躍落地");
        }
    }

    /// <summary>
    /// 一個首領的依輸出扣血（繁中服分支新增）：紀錄裡其他人的輸出照時間自動扣，練習者的直接命中由 U7aPreset 的掛鉤交過來。
    /// 首領實體的血量依比例顯示，所以不必和紀錄的血量上限相同。
    /// </summary>
    internal sealed class BossHealth
    {
        private readonly U7aPreset _owner;
        private readonly FruDamageTarget _data;
        private readonly double _offset;
        private readonly Action _onZero;
        private bool _running;
        private double _startTime;
        private double _lastDrain;
        private uint _floor;

        /// <param name="offset">預設的時間（Now）加上這個值才是紀錄裡該階段的時間。</param>
        /// <param name="floor">血量顯示的下限；不為 0 時首領不會被打倒（onZero 等下限改成 0 才會觸發）。</param>
        internal BossHealth(U7aPreset owner, string name, SimActor actor, FruDamageTarget data, double offset = 0, uint floor = 0, Action onZero = null)
        {
            _owner = owner;
            Name = name;
            Actor = actor;
            _data = data;
            _offset = offset;
            _floor = floor;
            _onZero = onZero;
        }

        internal string Name { get; }
        internal SimActor Actor { get; }
        /// <summary>剩餘血量（以紀錄的血量上限計）。</summary>
        internal double Hp { get; private set; }
        internal double Percent => 100 * Hp / _data.MaxHp;
        internal bool Zeroed { get; private set; }
        internal double PlayerDealt { get; private set; }
        internal bool Running => _running;

        private double DataTime => _owner.Now + _offset;
        private int ScriptSlot => _owner.IsDemo ? -1 : _owner.Self;

        internal void Start()
        {
            if (_running || Actor == null)
                return;
            _running = true;
            _startTime = DataTime;
            Hp = FruDamageShare.Subtract(_data.MaxHp, FruDamageShare.Total(_data, _startTime));
            _lastDrain = _startTime;
            Show();
            _owner.RegisterDamageTarget(Actor, _data, amount =>
            {
                // 紀錄裡沒有人打得到這個首領的時段（消失、無法選中）不計算。
                if (!_running || !FruDamageShare.Hittable(_data, DataTime))
                    return;
                PlayerDealt += amount;
                Hit(amount);
            });
            _owner.Poll(0.5, () =>
            {
                if (!_running)
                    return false;
                Drain();
                return true;
            }, Name + "：依紀錄扣血");
        }

        /// <summary>
        /// 每 0.5 秒照紀錄扣一次：這段時間全隊的傷害，扣掉練習者自己的直接傷害；其他位置陣亡的不算、有傷害降低或破滅刻印的只算 10%。
        /// 只調整直接傷害，寵物與持續傷害照紀錄（資料沒有分到人）。
        /// 紀錄結束（首領在紀錄裡倒下）後，FruDamageShare 照倒下前 15 秒的速度延續，模擬隊員繼續打（繁中服分支，2026-12-14 使用者要求）。
        /// </summary>
        private void Drain()
        {
            // 繁中服分支（模擬重播）：重播時血量照紀錄的比例，歸零換階段的時間因此和當時相同（最多晚一次扣血的間隔）。
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null)
            {
                if (replay.RecordedHpFraction(Actor, out var fraction))
                {
                    _lastDrain = DataTime;
                    Hp = fraction * _data.MaxHp;
                    Show();
                    CheckZero();
                }
                return;
            }

            var now = DataTime;
            var from = _lastDrain;
            if (now <= from)
                return;
            _lastDrain = now;
            var amount = FruDamageShare.Total(_data, now) - FruDamageShare.Total(_data, from);
            for (var slot = 0; slot < 8; slot++)
            {
                var direct = FruDamageShare.Direct(_data, slot, now) - FruDamageShare.Direct(_data, slot, from);
                if (direct <= 0)
                    continue;
                if (slot == ScriptSlot)
                    amount -= direct;
                else
                    amount -= direct * (1 - _owner.OutputFactor(slot));
            }
            Hit(amount);
        }

        private void Hit(double amount)
        {
            // 繁中服分支（模擬重播）：重播時血量只照紀錄（紀錄已經包含所有傷害）。
            if (amount <= 0 || Simulant.SimReplay.ReplayPlayback.Current != null)
                return;
            Hp = FruDamageShare.Subtract(Hp, amount);
            Show();
            CheckZero();
        }

        /// <summary>劇情 NPC 的傷害（不算練習者的輸出），例如蓋婭的碎冰擊。</summary>
        internal void Strike(double amount)
        {
            if (_running)
                Hit(amount);
        }

        /// <summary>改變血量下限；改成 0 時若血量已經歸零立刻觸發 onZero。</summary>
        internal void SetFloor(uint floor)
        {
            _floor = floor;
            Show();
            CheckZero();
        }

        private void CheckZero()
        {
            if (Zeroed || !_running || Hp > 0 || _floor != 0)
                return;
            Zeroed = true;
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
            Actor.SetHp((uint)Math.Max(_floor, Math.Min(max, shown)));
        }

        /// <summary>停止扣血。report 為 true 時在聊天欄報告練習者這一段的輸出。</summary>
        internal void Stop(bool report)
        {
            if (!_running)
                return;
            _running = false;
            _owner.UnregisterDamageTarget(Actor);
            // 繁中服分支（模擬重播）：重播時本人沒有輸出，不報告。
            if (!report || ScriptSlot < 0 || Simulant.SimReplay.ReplayPlayback.Current != null)
                return;
            var now = DataTime;
            var expected = FruDamageShare.Direct(_data, ScriptSlot, Math.Min(now, _data.LogEndsAt)) - FruDamageShare.Direct(_data, ScriptSlot, _startTime);
            var logged = 100.0 * Math.Max(0, _data.MaxHp - FruDamageShare.Total(_data, now)) / _data.MaxHp;
            var percent = expected < 1 ? 100 : 100 * PlayerDealt / expected;
            _owner.DamageMessage(FormattableString.Invariant(
                $"【輸出統計：{Name}】你的直接傷害 {PlayerDealt:0}，紀錄同位置同一段時間是 {expected:0}（達成 {percent:0}%）。") +
                FormattableString.Invariant($"血量剩 {Percent:0.0}%，紀錄這時是 {logged:0.0}%。"), echo: true);
        }
    }
}
