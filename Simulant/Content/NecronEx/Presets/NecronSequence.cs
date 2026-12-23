using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    /// <summary>
    /// 把數個單獨的預設依實戰時間串成一段連續的流程（繁中服分支新增）。
    /// 各段共用首領、輔助施法者與觸手；各段自己的開場前置動作不執行，仇恨與普攻由這裡統一安排。
    /// </summary>
    internal abstract class NecronSequence : NecronPreset
    {
        private readonly List<(double At, NecronPreset Part)> _parts = new List<(double, NecronPreset)>();
        private const int HandCount = 8;

        // 各段最多用到十三個輔助施法者（大十字）與八隻觸手。
        protected NecronSequence() : base(13)
        {
        }

        private const double BaseLeadIn = 4;
        protected override double OpeningLeadIn => Math.Max(BaseLeadIn, CountdownSeconds);

        // ── 繁中服分支（重播跳轉）：重播可以從流程裡的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;
        // 接續時不等開場倒數。
        protected override double ReplaySeekLeadIn => BaseLeadIn;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）：
        /// 依輸出扣血的首領血量；大十字破壞、還沒被中子環恢復的場地。位置、血量、狀態、可否選中由重播照紀錄還原。
        /// </summary>
        private protected override void PrepareReplaySeek(Simulant.SimReplay.ReplaySegment start)
        {
            var cut = ReplaySeekCut(Segment);
            if (DamageEnabled)
                ScheduleAtOrNow(cut, StartBossHealth, "重播接續：設定首領血量");
            // 被略過的段落依序推算場地：保留破壞的大十字之後場地是破壞的，中子環恢復。
            GrandCross breaker = null;
            foreach (var (at, part) in _parts)
            {
                if (at >= cut)
                    continue;
                if (part is GrandCross cross && cross.KeepArenaBroken)
                    breaker = cross;
                else if (part is NeutronPhase)
                    breaker = null;
            }
            if (breaker != null)
                ScheduleAtOrNow(cut, breaker.BreakArenaForReplaySeek, "重播接續：場地外圈維持被大十字破壞");
        }

        /// <summary>開場倒數的秒數，0 為不倒數。只有從開怪開始的流程才有意義。</summary>
        protected virtual int CountdownSeconds => 0;
        // 音效編號與絕 光暗未來殲滅戰「P1 完整」的預設相同：每秒 <se.12>，開始與結束 <se.4>。

        /// <summary>「開場倒數秒數」的選項。本機畫面、聊天訊息與音效同絕 光暗未來殲滅戰「P1 完整」。</summary>
        protected static IntegerOption CountdownOption(string name)
            => new IntegerOption(name, "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。仿生石在遊戲視窗上方顯示本機倒數，保留聊天提示與音效。倒數期間隊友不會動手，首領在倒數結束後才開始普攻與讀條。");

        /// <summary>流程開始的時間（以開怪為零點）。從中途開始的流程用它把實戰時間換算成自己的時間軸。</summary>
        protected virtual double StartsAt => 0;
        /// <summary>
        /// 略過一段實戰時間：SkipFrom（以開怪為零點）之後的所有段落與普攻都提早 SkipSeconds 秒。
        /// 負值代表為個人場地額外預留練習時間。預設不略過。
        /// </summary>
        protected virtual double SkipFrom => double.MaxValue;
        protected virtual double SkipSeconds => 0;

        /// <summary>把實戰時間（以開怪為零點）換算成這個流程時間軸上的時間。</summary>
        protected double Map(double at) => (at >= SkipFrom ? at - SkipSeconds : at) - StartsAt;

        /// <summary>首領普攻的時間（以開怪為零點）。</summary>
        protected abstract double[] AutoAttacks { get; }
        /// <summary>流程結束的時間（以開怪為零點）。</summary>
        protected abstract double EndsAt { get; }
        /// <summary>用 Add 依序加入各段。每輪開始時呼叫一次。</summary>
        protected abstract void BuildSequence();

        // 同一機制重複出現時共用選項，但每次都讓子段自行抽取「隨機」的結果。
        private readonly Dictionary<string, object> _choices = new Dictionary<string, object>();

        internal T Choice<T>(NecronPreset source, string property, T previous)
        {
            var key = source.GetType().Name + "." + property;
            // 舊重播沒有這些欄位，原樣使用各段當時寫死或由父預設帶入的值。
            if (Simulant.SimReplay.ReplayPlayback.Current != null)
                return ReplayableSetting(key, previous);
            if (_choices.TryGetValue(key, out var value))
                return (T)value;
            var choice = ReplayableSetting(key, MechanicOptions.Read(_host.Configuration, source, property, previous));
            _choices.Add(key, choice);
            return choice;
        }

        /// <summary>加入一段：at 為該段零點的實戰時間（以開怪為零點）。加入時就會決定該段的隨機結果。</summary>
        internal T Add<T>(double at, T part) where T : NecronPreset
        {
            // 要在 PrepareExercise 抽方向、點名和分攤前套用。黑暗巨腕與青藍之魂依各次組合另行處理。
            switch ((NecronPreset)part)
            {
                case ColdGrip grip:
                    grip.Side = Choice(grip, nameof(grip.Side), grip.Side);
                    break;
                case FearOfDeath fear:
                    fear.Pattern = Choice(fear, nameof(fear.Pattern), fear.Pattern);
                    break;
                case MementoMori memento:
                    memento.Side = Choice(memento, nameof(memento.Side), memento.Side);
                    memento.Row = Choice(memento, nameof(memento.Row), memento.Row);
                    break;
                case GrandCross cross:
                    cross.First = Choice(cross, nameof(cross.First), cross.First);
                    break;
                case SoulChain chain:
                    chain.StartFrom = Choice(chain, nameof(chain.StartFrom), chain.StartFrom);
                    chain.Wave = Choice(chain, nameof(chain.Wave), chain.Wave);
                    break;
            }
            part.Embed(this);
            _parts.Add((Map(at), part));
            return part;
        }

        protected sealed override void PrepareExercise()
        {
            _parts.Clear();
            _choices.Clear();
            _held = null;
            _released = false;
            _ending = false;
            _defeated = false;
            BuildSequence();
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 100), 3);

        protected override void PrepareAdditionalActors(Action ready)
        {
            HandPool = new SimActor[HandCount];
            SpawnHands(HandPool, () => Next(0));

            // 依序讓各段取得自己要用的實體，全部就緒後才開始。
            void Next(int index)
            {
                if (index == _parts.Count)
                    ready();
                else
                    _parts[index].Part.EmbedActors(this, () => Next(index + 1));
            }
        }

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-1, SetOpeningEnmity, "開場仇恨");
            // 繁中服分支（重播跳轉）：重播從段落接續時不倒數。
            var countdown = IsReplaySeek ? 0 : CountdownSeconds;
            if (countdown <= 0)
                return;

            // 倒數期間隊友不動手：先清掉共同攻擊的目標，開怪時再指回首領。
            Arena.EntityManager.SetCombatTarget(null);
            ScheduleOpeningCountdown(countdown, onPull: () => Arena.EntityManager.SetCombatTarget(Boss));
        }

        // ── 等小怪打完才繼續（依輸出扣血時）──
        /// <summary>
        /// 流程在這個實戰時間（以開怪為零點）之後的內容，要等小怪全部被打倒才開始；沒有這種地方時為 double.MaxValue。
        /// 只有依輸出扣血時才會等：實戰是小怪打完首領才讀永世黑暗，打得比記錄檔快或慢，後面的內容都跟著提前或延後。
        /// 不依輸出扣血時小怪照記錄檔的時間消失，時間軸固定。
        /// </summary>
        protected virtual double HoldAt => double.MaxValue;
        /// <summary>等待中的節點（時間是原本排定的時間，以流程的零點起算）。</summary>
        private SimTimeline.Node[] _held;
        private bool _released;

        protected override SimTimeline BuildExercise()
        {
            // 繁中服分支（重播跳轉）：重播從等待點之後的段落接續時，小怪階段沒有執行，不等。
            var seekCut = ReplaySeekCut(Segment);
            var hold = DamageEnabled && HoldAt > StartsAt && HoldAt < EndsAt && Map(HoldAt) > seekCut;
            var heldFrom = hold ? Map(HoldAt) : double.MaxValue;
            var first = new SimTimeline();
            var second = hold ? new SimTimeline() : first;
            SimTimeline Stage(double mapped) => mapped >= heldFrom ? second : first;
            AddSequenceDialogue(Stage, Map, StartsAt, EndsAt, () => _defeated);

            foreach (var time in AutoAttacks)
                if (time >= StartsAt && time < EndsAt)
                    Stage(Map(time)).At(Map(time), AttackTopEnmity, "首領普攻");
            foreach (var (at, part) in _parts)
                part.EmbedInto(Stage(at), this, at);
            if (DamageEnabled)
            {
                first.At(0, StartBossHealth, "設定首領血量");
                for (var time = 1.0; time < Map(EndsAt) - 0.1; time += 1)
                    Stage(time).At(time, DrainBoss, "其他位置對首領的傷害");
                second.At(Map(EndsAt) - 0.05, ReportDamage, "輸出統計");
            }
            // 有等待點的流程，額外的節點都在等待點之後（整場的永世黑暗）。
            AddExtras(second);
            if (_ending)
                AddEndingNodes(second);
            second.At(Map(EndsAt), Complete, Name + "結束");
            if (hold)
                _held = FilterForReplaySeek(second, seekCut).Snapshot();
            return first;
        }

        /// <summary>
        /// 小怪全部被打倒：後面的內容從現在開始。永世黑暗在最後一隻小怪倒下後 NeutronData.CastAfterAddsDown 秒開始讀條（同記錄檔），
        /// 之後所有內容的時間跟著平移。做法是把流程的零點移動同樣的秒數，還沒開始的各段也一起移動。
        /// </summary>
        internal override void OnAddsCleared()
        {
            if (_held == null || _released)
                return;
            _released = true;

            var heldFrom = Map(HoldAt);
            var shift = Now + NeutronData.CastAfterAddsDown - heldFrom;
            Origin += shift;
            foreach (var (at, part) in _parts)
                if (at >= heldFrom)
                    part.Origin += shift;

            var now = Scheduler.ElapsedSeconds;
            foreach (var node in _held)
                Scheduler.Schedule(Math.Max(now, Origin + node.Seconds), node.Action, node.Name);
            _host.LogSim(FormattableString.Invariant($"小怪全部打倒，後面的內容比記錄檔的時間{(shift >= 0 ? "延後" : "提前")} {Math.Abs(shift):0.0} 秒。"));
        }

        // ── 結尾：第二次大十字與之後的中子環 ──
        private bool _ending;

        /// <summary>
        /// 加入結尾：第二次大十字（內容同第一次）、之後的中子環（全體傷害＋恢復場地，這次沒有小怪）、最後的狂暴（永世黑暗，全滅）。
        /// 記錄檔那一場在第二次大十字途中就打倒首領，這一段的時間取自 cactbot 的時間軸，見 NecronSchedule.Neutron2。
        /// </summary>
        protected void AddEnding()
        {
            Add(NecronSchedule.GrandCross2, new GrandCross { KeepArenaBroken = true });
            _ending = true;
        }

        private void AddEndingNodes(SimTimeline timeline)
        {
            var start = Map(NecronSchedule.Neutron2);
            timeline
                .At(start, () => CastBoss(ActionId.中子環, NeutronData.CastShown), "最後的中子環讀條")
                .At(start + NeutronData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.中子環, Boss, null, null, 1, 0.6f), "最後的中子環讀條結算")
                .At(start + NeutronData.ArenaRestoresAt, RestoreArena, "場地恢復")
                .At(start + NeutronData.RaidwideAt, () => Raidwide(ActionId.中子環_全體), "最後的中子環全體傷害")
                .At(Map(NecronSchedule.Enrage), () => CastBoss(ActionId.永世黑暗_狂暴, NecronSchedule.EnrageCastShown), "狂暴：永世黑暗讀條")
                .At(Map(NecronSchedule.EnrageEffect), () =>
                {
                    Boss.ExecuteActionEffect(ActionId.永世黑暗_狂暴, Boss, null, AliveParty, 8, 0.6f);
                    // 讀完之後首領不能選中（使用者說明）；狂暴之後戰鬥已經結束。
                    Boss.SetTargetable(false);
                    const string message = "【狂暴】永世黑暗：時間到了還沒有打倒首領，全滅。";
                    _host.LogWarning(message);
                    GameChat.SendEcho(message, playSound: true);
                    Kill(Enumerable.Range(0, Arena.Party.Count), "狂暴");
                }, "狂暴：永世黑暗結算，全滅");
        }

        // ── 首領血量（依輸出扣血）──
        private bool _defeated;
        /// <summary>流程有沒有演到記錄檔中首領被打倒的時間之後。有的話血量可以歸零（打倒首領），否則最少留 1。</summary>
        private bool CanDefeat => EndsAt > NecronSchedule.LoggedKill;

        private double _realStart;
        private double _scriptedStart;
        private double _scriptedDone;
        private double _playerDealt;

        /// <summary>把這個流程時間軸上的時間換算回實戰時間（以開怪為零點）。</summary>
        private double RealTime(double now)
        {
            var at = now + StartsAt;
            return NecronSchedule.RecordedTime(at, SkipFrom, SkipSeconds);
        }

        /// <summary>
        /// 首領目前的血量。由這裡自己記：實體身上的血量要等遊戲處理完封包才會更新，連續兩次扣血時讀到的會是舊值，
        /// 會漏算傷害，血量歸零的那一下也可能沒有被發現。
        /// </summary>
        private double _bossHp;

        /// <summary>扣首領的血。流程在首領被打倒之前就結束時最少留 1；否則血量歸零就是打倒首領，本輪結束。</summary>
        private void HitBoss(double amount)
        {
            var floor = CanDefeat ? 0 : 1;
            if (_defeated || amount <= 0 || _bossHp <= floor)
                return;

            _bossHp = Math.Max(floor, _bossHp - amount);
            if (_bossHp >= 1)
            {
                Boss.SetHp((uint)Math.Ceiling(_bossHp));
                return;
            }

            _bossHp = 0;
            Boss.TakeDamage(uint.MaxValue);
            BossDefeated();
        }

        private void BossDefeated()
        {
            ReportDamage();
            _defeated = true;
            var message = FormattableString.Invariant($"【首領被打倒】開怪後 {RealTime(Now):0.0} 秒（記錄檔那一場是 {NecronSchedule.LoggedKill:0.0} 秒）。本輪結束。");
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: true);
            Complete();
            Scheduler.ScheduleAfter(2.5, () => FinishTimeline?.Invoke(), "首領被打倒，回收模擬實體");
        }

        /// <summary>
        /// 到實戰時間 real 為止，練習者要自己打的累計傷害。被略過的那段時間（個人場地）練習者沒有機會打，不算在內，改由自動扣血補上。
        /// </summary>
        private double PlayerDue(double real)
        {
            // 示範模式：練習者那個位置的份也自動扣血。
            if (IsDemo)
                return 0;

            var due = DamageShare.BossDirect(Self, real);
            if (SkipSeconds > 0 && real > SkipFrom)
                due -= DamageShare.BossDirect(Self, Math.Min(real, SkipFrom + SkipSeconds)) - DamageShare.BossDirect(Self, SkipFrom);
            return due;
        }

        private double Scripted(double real) => DamageShare.BossTotal(real) - PlayerDue(real);

        private void StartBossHealth()
        {
            _realStart = RealTime(0);
            _scriptedStart = Scripted(_realStart);
            _scriptedDone = 0;
            _playerDealt = 0;
            _bossHp = DamageLogData.BossMaxHp;
            // 從中途開始的流程：首領的血量從記錄檔那個時間點的血量開始。
            HitBoss(DamageShare.BossTotal(_realStart));
            RegisterDamageTarget(Boss, amount =>
            {
                // 記錄檔中沒有人打得到首領的時段（小怪階段、個人場地）不計算。
                if (!DamageShare.BossHittable(RealTime(Now)))
                    return;
                _playerDealt += amount;
                HitBoss(amount);
            });
        }

        private void DrainBoss()
        {
            // 繁中服分支（模擬重播）：重播時首領血量照紀錄的比例，被打倒的時間因此和當時相同（最多晚一次扣血的間隔）。
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null)
            {
                if (!_defeated && replay.RecordedHpFraction(Boss, out var fraction))
                {
                    var recorded = fraction * DamageLogData.BossMaxHp;
                    if (recorded < _bossHp)
                        HitBoss(_bossHp - recorded);
                    else
                        _bossHp = recorded;
                }
                return;
            }

            var target = Scripted(RealTime(Now)) - _scriptedStart;
            var delta = target - _scriptedDone;
            if (delta < 1)
                return;
            _scriptedDone = target;
            HitBoss(delta);
        }

        private void ReportDamage()
        {
            // 示範模式沒有練習者自己的輸出可以統計；重播時本人也沒有輸出（繁中服分支）。
            if (_defeated || IsDemo || IsReplay)
                return;
            var real = RealTime(Now);
            var expected = PlayerDue(real) - PlayerDue(_realStart);
            var logged = 100.0 * (DamageLogData.BossMaxHp - DamageShare.BossTotal(real)) / DamageLogData.BossMaxHp;
            var actual = 100.0 * _bossHp / DamageLogData.BossMaxHp;
            var percent = expected < 1 ? 100 : 100 * _playerDealt / expected;
            var message = FormattableString.Invariant($"【輸出統計】你對首領的直接傷害 {_playerDealt:0}，記錄檔同位置同一段時間是 {expected:0}（達成 {percent:0.0}%）。") +
                FormattableString.Invariant($"首領血量剩 {actual:0.0}%，記錄檔這時是 {logged:0.0}%。");
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
        }

        /// <summary>加入不屬於任何一段的節點。</summary>
        protected virtual void AddExtras(SimTimeline timeline)
        {
        }

        protected override void OnStop()
        {
            foreach (var (_, part) in _parts)
                part.EmbedStop();
            base.OnStop();
        }
    }
}
