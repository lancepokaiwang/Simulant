using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading;
using ActionEffect = Simulant.Game.FFCS.Client.Game.Character.ActionEffectHandler.Effect;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 記錄器的靜態入口（繁中服分支新增，模擬重播用）。和 SimTrace 同樣的模式：各處掛勾只要一行
    /// <c>ReplayCapture.Current?.X(...)</c>，不必把記錄器穿過層層參數。同一時間只有一場模擬在記錄。
    /// </summary>
    internal static class ReplayCapture
    {
        private static SimReplayRecorder _current;

        internal static SimReplayRecorder Current => Volatile.Read(ref _current);

        internal static void Attach(SimReplayRecorder recorder) => Volatile.Write(ref _current, recorder);

        /// <summary>只有目前掛著的是同一個記錄器時才清掉，避免下一場的記錄器被上一場的收尾清掉。</summary>
        internal static void Detach(SimReplayRecorder recorder) => Interlocked.CompareExchange(ref _current, null, recorder);
    }

    /// <summary>
    /// 一場模擬的重播記錄（繁中服分支新增）。把軌跡、狀態、仇恨、練習者的技能、判定與結果寫成重播檔的行。
    /// 隊員一律用位子編號，不讀取也不寫入任何角色名字。任何例外只回報一次並停止記錄，不影響模擬。
    /// </summary>
    internal sealed class SimReplayRecorder
    {
        internal const double SampleInterval = 0.1;
        internal const string SampleNodeName = "記錄重播軌跡";
        private const uint InvisibleDummyBaseId = 9020;

        private readonly SimReplayWriter _writer;
        private readonly Func<double> _clock;
        private readonly Action<string> _reportFailure;
        private readonly object _gate = new object();
        private readonly HashSet<uint> _knownEnemies = new HashSet<uint>();
        private SimPresetBase _run;
        private SimScheduler _scheduler;
        private bool[] _alive;
        private bool _partySizeWritten;
        private volatile bool _stopped;
        private int _ended;
        private int _failureReported;

        internal SimReplayRecorder(SimReplayWriter writer, Func<double> clock, string fileName, Action<string> reportFailure)
        {
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _reportFailure = reportFailure;
            FileName = fileName;
            _writer.Write(SimReplayLines.Header());
        }

        internal string FileName { get; }

        private double Now => _clock();

        internal void Header(string key, string value)
            => Guard(() => Emit(SimReplayLines.HeaderEntry(key, value)));

        internal void Option(SimPresetBase run, string property, string raw, string resolved)
            => Guard(() => Emit(SimReplayLines.Option(run.SegmentKey, run.Segment?.Occurrence ?? 0, property, raw, resolved)));

        internal void Segment(SegmentStreams streams)
            => Guard(() => Emit(SimReplayLines.Segment(streams.Key, streams.Occurrence, streams.Exercise.Seed)));

        internal void Anchor(SimPresetBase run, double origin)
            => Guard(() => Emit(SimReplayLines.Anchor(Now, run.SegmentKey, run.Segment?.Occurrence ?? 0, origin)));

        /// <summary>每 0.1 秒取樣一次隊員與敵人，直到記錄結束。</summary>
        internal void BeginSampling(SimScheduler scheduler, SimPresetBase run)
        {
            Guard(() =>
            {
                lock (_gate)
                {
                    _scheduler = scheduler;
                    _run = run;
                }

                scheduler.ScheduleAfter(SampleInterval, Sample, SampleNodeName);
            });
        }

        /// <param name="detail">加上狀態時的效果欄位（護盾量、持續效果等）；移除時為 null。</param>
        internal void Status(bool adding, ushort statusId, Character target, Character source, float seconds, ushort param,
            StatusDetail? detail = null)
            => Guard(() => Emit(detail.HasValue
                ? SimReplayLines.Status(Now, adding, statusId, Reference(target), Reference(source), seconds, param, detail.Value)
                : SimReplayLines.Status(Now, adding, statusId, Reference(target), Reference(source), seconds, param)));

        internal void Enmity(SimActor boss, IReadOnlyList<SimActor> order)
            => Guard(() => Emit(SimReplayLines.Enmity(Now, Reference(boss),
                (order ?? Array.Empty<SimActor>()).Select(Reference).ToArray())));

        internal void PlayerAction(uint actionId, Character animationTarget, Vector3 position,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)
        {
            Guard(() =>
            {
                var targets = (hits ?? Array.Empty<(Character, List<ActionEffect>)>())
                    .Select(hit => new KeyValuePair<string, IReadOnlyList<EffectSample>>(Reference(hit.Target),
                        (hit.Effects ?? new List<ActionEffect>())
                            .Select(effect => new EffectSample(effect.Type, effect.Param0, effect.Param1, effect.Param2,
                                effect.Param3, effect.Param4, effect.Value))
                            .ToArray()))
                    .ToArray();
                Emit(SimReplayLines.PlayerAction(Now, actionId, Reference(animationTarget), position, targets));
            });
        }

        internal void LimitBreak(SimActor actor, int level)
            => Guard(() => Emit(SimReplayLines.LimitBreak(Now, Reference(actor), level)));

        internal void Judgement(string name, MechanicResult result)
        {
            Guard(() =>
            {
                if (result == null)
                    return;

                var outcome = result.Skipped ? "skip"
                    : result.Success ? "ok"
                    : result.FailureSeverity == MechanicFailureSeverity.Fatal ? "fatal" : "warn";
                var slots = (result.Participants ?? Array.Empty<PartyMemberSnapshot>()).Select(member => member.Slot).ToArray();
                Emit(SimReplayLines.Judgement(Now, name, outcome, slots));
            });
        }

        /// <summary>
        /// 寫入每個段落實際的選項值（OV）、亂數摘要（RD）與結果（END），然後關檔（最多等 3 秒）。只有第一次呼叫有效。
        /// 最後這幾行由寫入器一次放進佇列並停止收件，其他執行緒的行不會排在 END 之後。記錄已經因錯誤停止時只關檔。
        /// </summary>
        internal void End(string result, string reason, IEnumerable<SegmentStreams> issued)
        {
            if (Interlocked.Exchange(ref _ended, 1) != 0)
                return;

            var failed = _stopped;
            _stopped = true;
            var lines = new List<string>();
            if (!failed)
            {
                var segments = (issued ?? Enumerable.Empty<SegmentStreams>()).ToArray();
                foreach (var segment in segments)
                {
                    try
                    {
                        // 父預設可能在串接後用程式改過子段落的選項，所以結尾才記，記的是段落實際用的值。
                        if (segment.Owner is SimPresetBase owner)
                            foreach (var option in owner.DescribeOptionValues())
                                lines.Add(SimReplayLines.OptionValue(segment.Key, segment.Occurrence, option.Key, option.Value));
                    }
                    catch (Exception)
                    { /* 某個段落讀不到選項值時略過它，其餘照寫。 */
                    }
                }

                try
                {
                    foreach (var segment in segments)
                        lines.Add(SimReplayLines.Digest(segment.Key, segment.Occurrence, segment.Exercise.Draws, segment.Exercise.Digest));
                    lines.Add(SimReplayLines.End(Now, result, reason));
                }
                catch (Exception error)
                {
                    lines.Clear();
                    Report(error);
                }
            }

            _writer.Finish(lines, 3000);
        }

        private void Sample()
        {
            if (_stopped)
                return;

            Guard(() =>
            {
                SimPresetBase run;
                lock (_gate)
                    run = _run;

                var t = Now;
                var party = run.ReplayParty ?? Array.Empty<SimActor>();
                if (party.Count > 0)
                    SampleParty(t, party);

                foreach (var enemy in run.ReplayEnemies)
                    SampleEnemy(t, enemy);
            });

            if (!_stopped)
            {
                try
                {
                    _scheduler.ScheduleAfter(SampleInterval, Sample, SampleNodeName);
                }
                catch (Exception)
                { /* 排程已停止：模擬結束，取樣跟著結束。 */
                }
            }
        }

        private void SampleParty(double t, IReadOnlyList<SimActor> party)
        {
            if (!_partySizeWritten)
            {
                _partySizeWritten = true;
                Emit(SimReplayLines.HeaderEntry("partySize", party.Count.ToString(CultureInfo.InvariantCulture)));
            }

            var samples = new ActorSample[party.Count];
            var firstSample = _alive == null || _alive.Length != party.Count;
            var previous = _alive;
            _alive = new bool[party.Count];

            for (var slot = 0; slot < party.Count; slot++)
            {
                var actor = party[slot];
                if (actor == null || !actor.IsActive)
                    continue;

                try
                {
                    var entity = actor.Entity;
                    var position = entity.Pos3D;
                    var alive = entity.HP != 0;
                    samples[slot] = new ActorSample(position.X, position.Y, position.Z, entity.Heading, entity.HP, entity.MaxHP, alive);
                    _alive[slot] = alive;
                }
                catch (Exception)
                {
                    // 檢查之後角色剛好消失：這一筆沿用上一筆的存活狀態，不當成陣亡，也不停止記錄。
                    if (previous != null && slot < previous.Length)
                        _alive[slot] = previous[slot];
                }
            }

            Emit(SimReplayLines.Party(t, samples));

            if (firstSample)
                return;

            for (var slot = 0; slot < party.Count; slot++)
            {
                if (previous[slot] && !_alive[slot])
                    Emit(SimReplayLines.Death(t, slot));
                else if (!previous[slot] && _alive[slot])
                    Emit(SimReplayLines.Raise(t, slot));
            }
        }

        private void SampleEnemy(double t, SimActor enemy)
        {
            if (enemy == null || !enemy.IsActive || enemy.BNpcBaseId == 0 || enemy.BNpcBaseId == InvisibleDummyBaseId)
                return;

            ActorSample sample;
            uint id;
            try
            {
                var entity = enemy.Entity;
                id = entity.Id;
                var position = entity.Pos3D;
                sample = new ActorSample(position.X, position.Y, position.Z, entity.Heading, entity.HP, entity.MaxHP, entity.IsTargetable);
            }
            catch (Exception)
            {
                // 檢查之後敵人剛好消失：略過這一筆，不停止記錄。
                return;
            }

            var reference = EnemyReference(id);
            if (_knownEnemies.Add(id))
                Emit(SimReplayLines.Enemy(t, reference, enemy.BNpcBaseId, enemy.BNpcNameId));
            Emit(SimReplayLines.EnemySample(t, reference, sample));
        }

        private string Reference(SimActor actor) => actor == null || !actor.IsActive ? SimReplayLines.NoReference : Reference(actor.Entity);

        /// <summary>隊員寫成 p&lt;位子&gt;；不在小隊名單裡的本機角色寫成 me；其餘寫成 e&lt;實體編號&gt;。</summary>
        private string Reference(Character character)
        {
            if (character == null)
                return SimReplayLines.NoReference;

            SimPresetBase run;
            lock (_gate)
                run = _run;

            var party = run?.ReplayParty;
            if (party != null)
            {
                for (var slot = 0; slot < party.Count; slot++)
                {
                    var member = party[slot];
                    if (member != null && member.IsActive && member.Entity.Identity == character.Identity)
                        return "p" + slot.ToString(CultureInfo.InvariantCulture);
                }
            }

            var local = run?.ReplayLocalPlayer;
            if (local != null && local.IsActive && local.Entity.Identity == character.Identity)
                return SimReplayLines.LocalPlayerReference;

            return EnemyReference(character.Id);
        }

        private static string EnemyReference(uint id) => "e" + id.ToString("X8", CultureInfo.InvariantCulture);

        private void Emit(string line)
        {
            if (!_stopped)
                _writer.Write(line);
        }

        private void Guard(Action action)
        {
            if (_stopped)
                return;

            try
            {
                action();
            }
            catch (Exception error)
            {
                _stopped = true;
                Report(error);
            }
        }

        private void Report(Exception error)
        {
            if (Interlocked.Exchange(ref _failureReported, 1) != 0)
                return;

            try
            {
                _reportFailure?.Invoke("記錄發生錯誤：" + error.Message);
            }
            catch
            { /* 回報失敗不能影響模擬。 */
            }
        }
    }
}
