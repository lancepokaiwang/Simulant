using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.Data;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;
using BNpcName = Lumina.Excel.Sheets.BNpcName;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播驅動（繁中服分支新增）：排程節點「重播驅動」每 0.1 秒照紀錄移動八個位子、設定敵人血量、
    /// 由替身照樣做練習者當時的事，並比對陣亡與首領位置；播到紀錄的結尾時結束重播。
    /// 在排程執行緒上執行，所以暫停時（排程器暫停）不會動。
    /// </summary>
    internal sealed class ReplayDriver
    {
        internal const double Interval = 0.1;
        internal const string NodeName = "重播驅動";
        // 陣亡、首領位置和紀錄不同持續這麼久才算差異。
        private const double Persistence = 1;
        private const float BossDistance = 3;
        // 原地轉向超過這個角度（弧度）才送封包。
        private const double TurnThreshold = 0.05;
        // 極限技放不出來（例如還在前一個技能的動作裡）時，這麼久之內每一格重試一次。
        private const double LimitBreakRetry = 1;
        private const byte DefaultSpeedParam = 20;
        // 從段落開始時，這麼久（現在的秒數）還沒對上段落的零點就警告。
        private const double AlignWarningAfter = 60;

        private readonly PluginHost _host;
        private readonly ReplayPlayback _playback;
        private readonly SimScheduler _scheduler;
        private readonly SimPresetBase _run;
        private readonly SimEntityManager _entities;
        private readonly Action _reachEnd;
        // 繁中服分支（重播跳轉）：到目標點自動暫停。
        private readonly Action _autoPause;
        private readonly ReplayAutoPause _autoPauseGate;
        private readonly IReadOnlyList<ReplaySegment> _segments;
        private readonly SimActor[] _driven;
        private readonly Vector3?[] _sent;
        private readonly byte[] _speed;
        private readonly double?[] _lifeSince;
        private readonly bool[] _lifeReported;
        private readonly Dictionary<string, double> _bossSince = new Dictionary<string, double>();
        private readonly Dictionary<string, double> _bossBehind = new Dictionary<string, double>();
        private readonly HashSet<string> _bossReported = new HashSet<string>();
        private readonly HashSet<string> _warned = new HashSet<string>();
        private int _nextEvent;
        private bool _ended;

        /// <param name="reachEnd">播到紀錄（或段落）的結尾時呼叫，在排程執行緒上。</param>
        /// <param name="autoPause">播到 <see cref="ReplayPlayback.PauseAt"/> 時呼叫一次（暫停會話），在排程執行緒上。</param>
        internal ReplayDriver(PluginHost host, ReplayPlayback playback, SimScheduler scheduler, SimPresetBase run,
            SimEntityManager entities, Action reachEnd, Action autoPause = null)
        {
            _autoPause = autoPause;
            _autoPauseGate = new ReplayAutoPause(playback?.PauseAt);
            _host = host;
            _playback = playback ?? throw new ArgumentNullException(nameof(playback));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _playback.PartyForJudgement = () => _run.ReplayParty;
            _entities = entities ?? throw new ArgumentNullException(nameof(entities));
            _reachEnd = reachEnd;
            _segments = ReplaySegments.Build(playback.Record, _ => false);

            var size = Math.Max(playback.PartySize, playback.Track.PartySize);
            _driven = new SimActor[size];
            _sent = new Vector3?[size];
            _speed = Enumerable.Repeat(DefaultSpeedParam, size).ToArray();
            _lifeSince = new double?[size];
            _lifeReported = new bool[size];

            // 從段落開始時，在段落的零點對上紀錄的那一刻還原當時的狀態；之前的練習者事件由還原處理，不再重做。
            if (playback.StartSegment != null)
                playback.StartReached = RestoreState;
        }

        internal void Begin() => _scheduler.ScheduleAfter(Interval, Tick, NodeName);

        private void Tick()
        {
            if (_ended)
                return;

            try
            {
                if (!_playback.Paused)
                    Step();
            }
            catch (Exception error)
            {
                WarnOnce("step", "重播驅動發生錯誤（之後同樣的錯誤不再顯示）：" + error.Message);
            }

            if (_ended)
                return;

            try
            {
                // 以這個節點排定的時間為基準，間隔不會因為節點延遲而越拉越長。
                _scheduler.ScheduleRelativeToNode(Interval, Tick, NodeName);
            }
            catch (Exception)
            { /* 排程已停止：模擬結束，驅動跟著結束。 */
            }
        }

        private void Step()
        {
            // 從段落開始：段落的零點對上紀錄之前不知道現在對應紀錄的哪裡，驅動不動；隊員已被接管，停在生成的位置。
            if (!_playback.StartAligned)
            {
                if (_playback.Now > AlignWarningAfter)
                    WarnOnce("align", string.Format(CultureInfo.InvariantCulture,
                        "重播：已經 {0:0} 秒，段落「{1}」的零點還沒有對上紀錄，無法從這裡重播（插件版本或選項可能不同）。",
                        _playback.Now, _playback.StartSegment.Key));
                return;
            }

            var t = _playback.RecordedNow;
            // 段落結尾或紀錄結尾；從段落開始時，單獨的預設演完之後不久也停（最終審查 I-2）。
            var completedAt = _playback.CompletedAt;
            var standalone = _playback.IsStandaloneStart;
            if (t >= ReplaySegments.StopAt(_playback.Record, _playback.StartSegment, completedAt, toRecordEnd: !standalone))
            {
                _ended = true;
                // 從段落開始（單獨的段落預設）而且還沒演完時，停下來的原因是到了下一段的起點，不是紀錄結尾。
                var atSegmentEnd = standalone && !completedAt.HasValue && t < (_playback.Record.End?.T ?? double.PositiveInfinity);
                _host?.LogSim(string.Format(CultureInfo.InvariantCulture,
                    completedAt.HasValue ? "重播：段落已經演完（紀錄第 {0:0.0} 秒），結束重播。"
                    : atSegmentEnd ? "重播到達這一段的結尾（紀錄第 {0:0.0} 秒，下一段從這裡開始），結束重播。"
                    : "重播到達紀錄的結尾（紀錄第 {0:0.0} 秒），結束重播。", t));
                _reachEnd?.Invoke();
                return;
            }

            DriveParty(t);
            DriveEnemies(t);
            PlayEvents(t);

            if (_autoPauseGate.ShouldFire(_playback.StartAligned, t))
            {
                var label = string.IsNullOrEmpty(_playback.TargetLabel) ? string.Empty : "「" + _playback.TargetLabel + "」";
                var message = string.Format(CultureInfo.InvariantCulture, "重播：到達{0}（紀錄第 {1:0.0} 秒），自動暫停。按播放繼續。", label, t);
                _host?.LogSim(message);
                try
                {
                    GameChat.SendEcho(message, playSound: false);
                }
                catch (Exception)
                { /* 聊天欄送不出去不影響重播。 */
                }
                _autoPause?.Invoke();
            }
        }

        // ── 從段落開始：還原當時的狀態 ──

        /// <summary>
        /// 段落的零點對上紀錄的那一刻（排程執行緒上）：照紀錄還原八個人與敵人的位置、面向、血量、陣亡與狀態（剩餘時間）。
        /// 之後的練習者事件從這個時間開始重做。
        /// </summary>
        private void RestoreState()
        {
            var t = _playback.RecordedNow;
            var snapshot = ReplayState.ForSeek(_playback.Record, t);
            while (_nextEvent < _playback.Events.Count && _playback.Events[_nextEvent].T < t)
            {
                // 繁中服分支（2026-12-19）審查第二輪：段落零點之前開始、零點時還沒結束的練習者讀條（LA 行）也寫回出手紀錄，
                // 時間換成這一場的排程秒數（零點＝紀錄的 t）；原本整筆略過，零點後不久的判定查不到這段讀條。
                var skipped = _playback.Events[_nextEvent++];
                if (skipped.Kind == ReplayEventKind.LocalAction && ReplayEvents.InProgressAt(skipped.LocalAction, t))
                {
                    var span = ReplayEvents.MapLocalAction(skipped.LocalAction, t, _scheduler.ElapsedSeconds);
                    _entities.LocalPlayerActions.RecordSpan(span.Start, span.End, skipped.LocalAction.ActionId, skipped.LocalAction.Kind);
                }
            }

            var party = _run.ReplayParty ?? Array.Empty<SimActor>();
            var count = Math.Min(party.Count, Math.Min(_driven.Length, snapshot.Party.Length));
            for (var slot = 0; slot < count; slot++)
            {
                var actor = party[slot];
                var point = snapshot.Party[slot];
                if (actor == null || !actor.IsActive || point == null)
                    continue;

                try
                {
                    var entity = actor.Entity;
                    entity.ActorSetPos(point.Value.Position, point.Value.Heading);
                    _driven[slot] = actor;
                    UseRecordedJudgement(slot, actor);
                    _sent[slot] = point.Value.Position;
                    if (!point.Value.Flag)
                        _run.ReplayRestoreDeath(slot);
                    else if (point.Value.MaxHp != 0 && entity.MaxHp != 0)
                        entity.SetNetworkVitals((uint)Math.Max(1, Math.Min(entity.MaxHp,
                            Math.Ceiling((double)point.Value.Hp / point.Value.MaxHp * entity.MaxHp))));
                }
                catch (Exception error)
                {
                    WarnOnce("restore" + slot.ToString(CultureInfo.InvariantCulture),
                        "重播：還原 " + ReplayRoles.Slot(slot, _playback.PartySize) + " 的狀態失敗：" + error.Message);
                }
            }

            // 先配對敵人並照紀錄設定血量，再把位置與面向搬到當時的地方。
            DriveEnemies(t);
            foreach (var pair in snapshot.Enemies)
            {
                var enemy = Actor(pair.Key);
                if (enemy == null)
                    continue;
                try
                {
                    // 藏起來、停在場外的不搬：放回場內座標會讓客戶端重新顯示而閃爍，出現時機制會自己擺位置。
                    if (!enemy.Stowed)
                        enemy.Entity.ActorSetPos(pair.Value.Position, pair.Value.Heading);
                    // 繁中服分支（重播跳轉）：最上層接續時，起點之前的段落設定的可否選中沒有執行，照紀錄補上。
                    if (_playback.Mode == ReplayLaunchMode.RootSeek && enemy.Entity.IsTargetable != pair.Value.Flag)
                        enemy.SetTargetable(pair.Value.Flag);
                }
                catch (Exception error)
                {
                    WarnOnce("restoreEnemy", "重播：還原敵人的位置失敗：" + error.Message);
                }
            }

            var restored = 0;
            foreach (var active in snapshot.Statuses)
            {
                var status = active.Event;
                var target = Actor(status.Target);
                if (target == null || target.Entity.Hp == 0)
                    continue;
                // 施加者已經不在場（例如上一個階段的首領）：當成自己身上的，效果（易傷、減傷）照樣保留。
                var source = Actor(status.Source) ?? target;
                try
                {
                    _entities.ReplayStatus(target, status.StatusId, (float)active.Remaining, status.Param, source, status.Detail);
                    restored++;
                }
                catch (Exception error)
                {
                    WarnOnce("restoreStatus", "重播：還原狀態失敗：" + error.Message);
                }
            }

            _host?.LogSim(string.Format(CultureInfo.InvariantCulture,
                "重播：已還原紀錄第 {0:0.0} 秒的狀態（{1} 個隊員、{2} 個敵人、{3} 個狀態），從段落「{4}」開始。",
                t, snapshot.Party.Count(point => point != null), snapshot.Enemies.Count, restored, _playback.StartSegment?.Key));
        }

        // ── 隊伍 ──

        private void DriveParty(double t)
        {
            var party = _run.ReplayParty ?? Array.Empty<SimActor>();
            var count = Math.Min(party.Count, Math.Min(_driven.Length, _playback.Track.PartySize));
            for (var slot = 0; slot < count; slot++)
            {
                var actor = party[slot];
                if (actor == null || !actor.IsActive)
                    continue;

                if (!ReferenceEquals(_driven[slot], actor))
                {
                    // 新的角色（例如換階段重新生成）：從它目前的位置開始。
                    _driven[slot] = actor;
                    UseRecordedJudgement(slot, actor);
                    _sent[slot] = null;
                }

                try
                {
                    MoveMember(slot, actor, t);
                    CompareLife(slot, actor, t);
                }
                catch (Exception error)
                {
                    WarnOnce("party" + slot.ToString(CultureInfo.InvariantCulture),
                        ReplayRoles.Slot(slot, _playback.PartySize) + " 的重播移動失敗：" + error.Message);
                }
            }
        }

        /// <summary>判定用紀錄裡這一刻的位置，不用畫面上還在追的位置（繁中服分支，2026-12-23）。已陣亡或還沒對上紀錄時照原本的。</summary>
        private void UseRecordedJudgement(int slot, SimActor actor)
            => actor.ReplayJudgement = () => !_ended && _playback.StartAligned && actor.Entity.Hp != 0 &&
                _playback.Track.TryParty(slot, ReplayTrack.JudgementTime(_playback.RecordedNow, slot, _playback.Self, _playback.Demo, _playback.Latency), out var point)
                ? point.Position : (Vector3?)null;

        private void MoveMember(int slot, SimActor actor, double t)
        {
            var entity = actor.Entity;
            if (entity.Hp == 0)
                return;

            // 送的是「伺服器位置」，客戶端會平滑追上；往前看一格，畫面上的位置才會和紀錄同時。
            var at = t + Interval;
            // 一般模式的紀錄：練習者本人的判定位置是延後判定延遲的位置，替身就延後這麼久走，判定才會相同。
            if (slot == _playback.Self && !_playback.Demo)
                at -= _playback.Latency;
            if (!_playback.Track.TryParty(slot, at, out var point))
                return;

            var current = entity.Pos3D;
            var from = _sent[slot] ?? current;
            var plan = ReplayMotion.Plan(from, point.Position, Interval, _scheduler.ReplayRate);
            // 畫面上的位置和要去的地方差太多（剛開始或被其他東西拉開）：直接瞬移過去。
            if (plan.Kind != MotionKind.Teleport && Horizontal(current, point.Position) > ReplayMotion.TeleportDistance)
                plan = new MotionPlan { Kind = MotionKind.Teleport };

            switch (plan.Kind)
            {
                case MotionKind.Teleport:
                    entity.ActorSetPos(point.Position, point.Heading);
                    _sent[slot] = point.Position;
                    break;
                case MotionKind.Walk:
                    entity.ActorMove(point.Position, point.Heading, plan.SpeedParam);
                    _sent[slot] = point.Position;
                    _speed[slot] = plan.SpeedParam;
                    break;
                default:
                    // 原地轉向：沿用上一次的速度，客戶端還在追上一個位置時不會被打斷。
                    if (AngleBetween(entity.Heading, point.Heading) > TurnThreshold)
                        entity.ActorMove(from, point.Heading, _speed[slot]);
                    _sent[slot] = from;
                    break;
            }
        }

        private void CompareLife(int slot, SimActor actor, double t)
        {
            if (!_playback.Track.TryParty(slot, t, out var point))
                return;

            var recordedAlive = point.Flag;
            var liveAlive = actor.Entity.Hp != 0;
            if (recordedAlive == liveAlive)
            {
                _lifeSince[slot] = null;
                _lifeReported[slot] = false;
                return;
            }

            if (_lifeSince[slot] == null)
                _lifeSince[slot] = t;
            if (_lifeReported[slot] || t - _lifeSince[slot].Value < Persistence)
                return;

            _lifeReported[slot] = true;
            var role = ReplayRoles.Slot(slot, _playback.PartySize);
            _playback.AddDiff(_lifeSince[slot].Value, string.Format(CultureInfo.InvariantCulture,
                "紀錄第 {0:0.0} 秒：{1} 重播{2}，紀錄{3}", _lifeSince[slot].Value, role,
                liveAlive ? "還活著" : "陣亡", liveAlive ? "已陣亡" : "還活著"));
        }

        // ── 敵人 ──

        private void DriveEnemies(double t)
        {
            foreach (var enemy in _run.ReplayEnemies)
            {
                if (enemy == null || !enemy.IsActive || enemy.BNpcBaseId == 0 || enemy.BNpcBaseId == SimReplayRecorder.InvisibleDummyBaseId)
                    continue;

                try
                {
                    DriveEnemy(enemy, t);
                }
                catch (Exception error)
                {
                    WarnOnce("enemy" + enemy.BNpcBaseId.ToString(CultureInfo.InvariantCulture),
                        "重播設定敵人血量失敗：" + error.Message);
                }
            }
        }

        private void DriveEnemy(SimActor enemy, double t)
        {
            var entity = enemy.Entity;
            // 紀錄裡已經消失的敵人不配對（從段落開始時尤其重要）。
            var reference = _playback.Enemies.Match(entity.Id, enemy.BNpcBaseId, enemy.BNpcNameId,
                candidate => (_playback.Track.EnemyLastSeen(candidate) ?? double.NegativeInfinity) >= t - 1);
            if (reference == null || !_playback.Track.TryEnemy(reference, t, out var point) || point.MaxHp == 0)
                return;

            var max = entity.MaxHp;
            if (max != 0)
            {
                var fraction = Math.Max(0, Math.Min(1, (double)point.Hp / point.MaxHp));
                var hp = (uint)Math.Min(max, Math.Ceiling(fraction * max));
                if (entity.Hp != hp)
                    entity.SetNetworkVitals(hp);
            }

            CompareBossPosition(reference, enemy, point, t);
        }

        private void CompareBossPosition(string reference, SimActor enemy, TrackPoint point, double t)
        {
            var entity = enemy.Entity;
            // 只比對選得到的（首領與要打的小怪）；機制用的看不見的實體由機制自己決定位置，收起來的也看不到。
            if (!point.Flag || !entity.IsTargetable || enemy.StayHidden)
            {
                _bossSince.Remove(reference);
                return;
            }

            // 接續的準備時間內上層的節點沒有執行（例如首領跳回場中），位置照紀錄，不算差異。
            if (ReplaySeek.InLeadIn(_playback.Mode == ReplayLaunchMode.RootSeek, _playback.StartSegment?.RecordedOrigin, t))
            {
                _bossSince.Remove(reference);
                if (Horizontal(entity.Pos3D, point.Position) > ReplaySeek.LeadInDistance)
                    entity.ActorSetPos(point.Position, point.Heading);
                return;
            }

            // 快於一倍速時，跳躍動畫與超過速度上限的衝刺由客戶端照真實時間播，首領仍會落後；機制從首領的位置判定，所以要拉回來。
            var distance = Horizontal(entity.Pos3D, point.Position);
            // 接續播放時同一類敵人配對互換：站在另一個同類敵人的位置上就是對的，不報差異，也不能把它拉走。
            if (distance > ReplayMotion.CatchUpDistance && _playback.Mode == ReplayLaunchMode.RootSeek &&
                _playback.Enemies.Peers(reference).Any(peer => _playback.Track.TryEnemy(peer, t, out var other) &&
                    Horizontal(entity.Pos3D, other.Position) <= ReplayMotion.CatchUpDistance))
            {
                _bossSince.Remove(reference);
                _bossBehind.Remove(reference);
                return;
            }
            if (distance <= ReplayMotion.CatchUpDistance)
            {
                _bossBehind.Remove(reference);
                // 紀錄裡已經站定、重播停在旁邊一點：走過去。用移動包，不打斷讀條與動作。
                if (_playback.Track.TryEnemy(reference, t - ReplayMotion.CatchUpAfter, out var before) &&
                    _playback.Track.TryEnemy(reference, t + Interval, out var after) &&
                    ReplayMotion.NeedsSettle(_scheduler.ReplayRate, distance, before.Position, point.Position, after.Position))
                    entity.ActorMove(point.Position, point.Heading, ReplayMotion.ScaleSpeed(60, _scheduler.ReplayRate));
            }
            else if (!_bossBehind.TryGetValue(reference, out var behind))
                _bossBehind[reference] = t;
            else if (ReplayMotion.NeedsCatchUp(_scheduler.ReplayRate, distance, t - behind))
            {
                _bossBehind.Remove(reference);
                _bossSince.Remove(reference);
                entity.ActorSetPos(point.Position, point.Heading);
                return;
            }

            if (distance <= BossDistance)
            {
                _bossSince.Remove(reference);
                return;
            }

            if (!_bossSince.TryGetValue(reference, out var since))
                _bossSince[reference] = since = t;
            if (t - since < Persistence)
                return;

            // 每個首領在每個段落只報一次。
            var key = reference + "@" + CurrentSegment(t);
            if (!_bossReported.Add(key))
                return;

            var position = entity.Pos3D;
            _playback.AddDiff(since, string.Format(CultureInfo.InvariantCulture,
                "紀錄第 {0:0.0} 秒：{1} 的位置和紀錄差 {2:0.0} 米（重播 {3:0.0}, {4:0.0}，紀錄 {5:0.0}, {6:0.0}）",
                since, EnemyName(enemy), Horizontal(position, point.Position), position.X, position.Y, point.Position.X, point.Position.Y));
        }

        private string CurrentSegment(double t)
        {
            ReplaySegment current = null;
            foreach (var segment in _segments)
                if (segment.RecordedOrigin <= t && t < segment.RecordedEnd)
                    current = segment;
            return current == null ? string.Empty : current.Key + "#" + current.Occurrence.ToString(CultureInfo.InvariantCulture);
        }

        private static string EnemyName(SimActor enemy)
        {
            try
            {
                var name = ActionTimelineModel.GetName(GameDataService.Instance.GetSheet<BNpcName>(), enemy.BNpcNameId);
                if (!string.IsNullOrEmpty(name))
                    return name;
            }
            catch (Exception)
            { /* 名稱讀不到時用編號。 */
            }
            return "敵人 #" + enemy.BNpcNameId.ToString(CultureInfo.InvariantCulture);
        }

        // ── 練習者事件 ──

        /// <summary>把下一格之內的練習者事件排在各自的時間（比每 0.1 秒做一次準）。</summary>
        private void PlayEvents(double t)
        {
            var events = _playback.Events;
            while (_nextEvent < events.Count && events[_nextEvent].T < t + Interval)
            {
                var next = events[_nextEvent++];
                _scheduler.ScheduleAfter(Math.Max(0, next.T - t), () => SafePlay(next), "重播練習者的事件");
            }
        }

        private void SafePlay(ReplayEvent next)
        {
            if (_ended)
                return;

            try
            {
                Play(next);
            }
            catch (Exception error)
            {
                WarnOnce("event" + next.Kind, "重播練習者的事件失敗（" + next.Kind + "）：" + error.Message);
            }
        }

        private void Play(ReplayEvent next)
        {
            // 繁中服分支（2026-12-19，絕 亞歷山大殲滅戰 P4 靜止命令）：練習者本人的出手紀錄照紀錄寫回（時間換成這一場的排程秒數），
            // 預設判定練習者那一格時（SimScene.LocalPlayerActedBetween）查到的和當時一樣。只是紀錄，不需要替身，也不施放任何東西
            // （技能本身由 Action 事件讓替身照樣施放）。
            if (next.Kind == ReplayEventKind.LocalAction)
            {
                var local = next.LocalAction;
                var span = ReplayEvents.MapLocalAction(local, local.T, _scheduler.ElapsedSeconds);
                _entities.LocalPlayerActions.RecordSpan(span.Start, span.End, local.ActionId, local.Kind);
                return;
            }

            var standIn = StandIn();
            if (standIn == null)
                return;

            switch (next.Kind)
            {
                case ReplayEventKind.Action:
                    PlayAction(standIn, next.Action);
                    break;
                case ReplayEventKind.Provoke:
                case ReplayEventKind.Shirk:
                    {
                        var target = Actor(next.Action.AnimationTarget);
                        if (target != null)
                            _entities.UsePartyEnmityAction(standIn, next.Kind == ReplayEventKind.Provoke, target);
                        break;
                    }
                case ReplayEventKind.LimitBreak:
                    PlayLimitBreak(standIn, next);
                    break;
                case ReplayEventKind.StatusAdd:
                    {
                        var status = next.Status;
                        var target = Actor(status.Target);
                        if (target == null)
                            return;
                        var source = Actor(status.Source) ?? target;
                        _entities.ReplayStatus(target, status.StatusId, status.Seconds, status.Param, source, status.Detail);
                        break;
                    }
                case ReplayEventKind.StatusRemove:
                    {
                        var status = next.Status;
                        var target = Actor(status.Target);
                        if (target == null)
                            return;
                        var source = Actor(status.Source);
                        _entities.RemoveStatus(target.Entity, status.StatusId, source?.Entity.Id);
                        break;
                    }
            }
        }

        private void PlayLimitBreak(SimActor standIn, ReplayEvent next)
        {
            var limitBreak = next.LimitBreak;
            if (_entities.ReplayPartyLimitBreak(standIn, limitBreak.Level, Actor(limitBreak.Target), limitBreak.Ground))
                return;

            // 可能還在前一個技能的動作裡：一秒內重試。
            if (_playback.RecordedNow - limitBreak.T < LimitBreakRetry)
            {
                _scheduler.ScheduleAfter(Interval, () => SafePlay(next), "重播練習者的極限技（重試）");
                return;
            }

            _playback.AddDiff(limitBreak.T, string.Format(CultureInfo.InvariantCulture,
                "紀錄第 {0:0.0} 秒：練習者的 {1} 級極限技重播時放不出來（量表不足、替身無法行動或正在施放其他極限技）",
                limitBreak.T, limitBreak.Level));
        }

        private void PlayAction(SimActor standIn, ActionEvent action)
        {
            var hits = new List<(Character Target, List<ActionEffect> Effects)>();
            foreach (var hit in action.Hits)
            {
                var target = Actor(hit.Key);
                if (target == null)
                    continue;
                hits.Add((target.Entity, hit.Value.Select(effect => new ActionEffect
                {
                    Type = effect.Type,
                    Param0 = effect.P0,
                    Param1 = effect.P1,
                    Param2 = effect.P2,
                    Param3 = effect.P3,
                    Param4 = effect.P4,
                    Value = effect.Value
                }).ToList()));
            }

            var animationTarget = Actor(action.AnimationTarget);
            // 沒有動畫目標的是地面技能：照紀錄的座標施放。
            Vector3? ground = animationTarget == null ? action.Position : (Vector3?)null;
            _entities.ResolveActionResults(standIn.Entity, null, animationTarget?.Entity, action.ActionId, hits, positionOverride: ground);
        }

        /// <summary>練習者那一格（重播時由替身站位）。</summary>
        private SimActor StandIn()
        {
            var party = _run.ReplayParty;
            var self = _playback.Self;
            if (party == null || self < 0 || self >= party.Count)
                return null;
            var actor = party[self];
            return actor != null && actor.IsActive ? actor : null;
        }

        /// <summary>紀錄裡的參照對應到現在的角色：p&lt;位子&gt; 是隊員，e&lt;編號&gt; 是已配對的敵人；me（示範模式的本人）與其他的不處理。</summary>
        private SimActor Actor(string reference)
        {
            if (string.IsNullOrEmpty(reference) || reference == SimReplayLines.NoReference)
                return null;

            if (reference[0] == 'p' && int.TryParse(reference.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot))
            {
                var party = _run.ReplayParty;
                if (party == null || slot < 0 || slot >= party.Count)
                    return null;
                var member = party[slot];
                return member != null && member.IsActive ? member : null;
            }

            if (reference[0] == 'e' && _playback.Enemies.TryLive(reference, out var liveId))
                return _run.ReplayEnemies.FirstOrDefault(actor => actor != null && actor.IsActive && actor.Entity.Id == liveId);

            return null;
        }

        private void WarnOnce(string key, string message)
        {
            if (_warned.Add(key))
                _host?.LogWarning(message);
        }

        private static float Horizontal(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();

        private static double AngleBetween(float a, float b)
        {
            var difference = Math.Abs(a - b) % (2 * Math.PI);
            return difference > Math.PI ? 2 * Math.PI - difference : difference;
        }
    }
}
