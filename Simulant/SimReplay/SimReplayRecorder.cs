using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using Simulant.Game;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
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
        internal const double SampleInterval = 0.01;
        private readonly SampleWindow _partyWindow = new SampleWindow();
        private readonly Dictionary<uint, SampleWindow> _enemyWindows = new Dictionary<uint, SampleWindow>();
        /// <summary>
        /// 繁中服分支：敵人能不能選中的上次結果。這個值要呼叫遊戲函式並排隊等畫面幀，每 0.01 秒對每個敵人各問一次，
        /// 分身多的副本（登天鬥第四層本體 35 個）會占滿時間軸〔2026-12-30 遊戲內量測〕。改成決定結果的記憶體欄位有變、或過了 <see cref="TargetableRefresh"/> 才問。
        /// </summary>
        private readonly Dictionary<uint, (ulong Key, double At, bool Value)> _targetable = new Dictionary<uint, (ulong, double, bool)>();
        private const double TargetableRefresh = 2;
        internal bool DiagnosticsOnly { get; }
        internal Action<double> OnFailure { get; set; }
        internal const string SampleNodeName = "記錄重播軌跡";
        internal const uint InvisibleDummyBaseId = 9020;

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

        internal SimReplayRecorder(SimReplayWriter writer, Func<double> clock, string fileName, Action<string> reportFailure, bool diagnosticsOnly = false)
        {
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _reportFailure = reportFailure;
            FileName = fileName;
            DiagnosticsOnly = diagnosticsOnly;
            _writer.Write(diagnosticsOnly ? "SIMDEBUG\t1" : SimReplayLines.Header());
        }

        internal string FileName { get; }

        private double Now => _clock();

        internal void BossCast(Lumina.Excel.Sheets.Action action)
            => Guard(() =>
            {
                var name = action.Name.ExtractText();
                if (!string.IsNullOrWhiteSpace(name))
                    Emit(SimReplayLines.BossCast(Now, action.RowId, name));
            });

        internal void Header(string key, string value)
            => Guard(() => Emit(SimReplayLines.HeaderEntry(key, value)));

        /// <summary>
        /// 一開始就記住這一場的預設，之後準備階段（Prepare）施加的狀態、技能也能把隊員寫成 p&lt;位子&gt;。
        /// </summary>
        internal void Bind(SimPresetBase run)
        {
            lock (_gate)
                _run = run;
        }

        /// <summary>記下選項的原始值與實際套用的值。值的轉換也在保護範圍內，轉換失敗只停止記錄，不影響載入選項。</summary>
        internal void Option(SimPresetBase run, PropertyInfo property, SimOptionBase option, object value)
            => Guard(() => Emit(SimReplayLines.Option(run.SegmentKey, run.Segment?.Occurrence ?? 0, property.Name,
                option.SerializeAppliedValue(),
                value == null ? null : System.ComponentModel.TypeDescriptor.GetConverter(property.PropertyType).ConvertToInvariantString(value))));

        /// <summary>段落與它的父段落（根段落沒有父段落）；重播用父段落算出每個段落在哪裡結束。</summary>
        internal void Segment(SegmentStreams streams)
            => Guard(() => Emit(SimReplayLines.Segment(streams.Key, streams.Occurrence, streams.Exercise.Seed,
                streams.Parent?.Key, streams.Parent?.Occurrence ?? -1)));

        /// <summary>段落讀到的全域設定或其他預設存下的值（重播時照紀錄取回）。</summary>
        internal void Setting(SimPresetBase run, string name, string value)
            => Guard(() => Emit(SimReplayLines.Setting(run.SegmentKey, run.Segment?.Occurrence ?? 0, name, value)));

        internal void Anchor(SimPresetBase run, double origin)
            => Guard(() => Emit(SimReplayLines.Anchor(Now, run.SegmentKey, run.Segment?.Occurrence ?? 0, origin)));

        /// <summary>不是預設的段落（串接時拆成段落的回合）的零點。</summary>
        internal void Anchor(SegmentStreams streams, double origin)
            => Guard(() => Emit(SimReplayLines.Anchor(Now, streams.Key, streams.Occurrence, origin)));

        /// <summary>每 0.01 秒取樣一次隊員與敵人，直到記錄結束。</summary>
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
        /// <param name="fromPlayerActions">由練習者技能那一邊的管理器施加（練習者自己的技能造成）時為 true。</param>
        internal void Status(bool adding, ushort statusId, Character target, Character source, float seconds, ushort param,
            StatusDetail? detail, bool fromPlayerActions)
            => Guard(() => Emit(SimReplayLines.Status(Now, adding, statusId, Reference(target), Reference(source), seconds, param,
                detail, fromPlayerActions)));

        internal void Enmity(SimActor boss, IReadOnlyList<SimActor> order)
            => Guard(() => Emit(SimReplayLines.Enmity(Now, Reference(boss),
                (order ?? Array.Empty<SimActor>()).Select(Reference).ToArray())));

        /// <param name="ground">地面技能的座標；沒有時用施放者的位置（在保護範圍內讀取）。</param>
        /// <param name="fromPlayerActions">由練習者技能那一邊的管理器結算時為 true；副本管理器（挑釁、退避）為 false。</param>
        internal void PlayerAction(uint actionId, Character animationTarget, Character source, Vector3? ground,
            IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits, bool fromPlayerActions)
        {
            Guard(() =>
            {
                var position = ground ?? source.Pos3D;
                var targets = (hits ?? Array.Empty<(Character, List<ActionEffect>)>())
                    .Select(hit => new KeyValuePair<string, IReadOnlyList<EffectSample>>(Reference(hit.Target),
                        (hit.Effects ?? new List<ActionEffect>())
                            .Select(effect => new EffectSample(effect.Type, effect.Param0, effect.Param1, effect.Param2,
                                effect.Param3, effect.Param4, effect.Value))
                            .ToArray()))
                    .ToArray();
                Emit(SimReplayLines.PlayerAction(Now, actionId, Reference(animationTarget), position, targets, fromPlayerActions));
            });
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令）：練習者本人的一筆出手紀錄（瞬發、普攻，或已經結束的整段讀條）。
        /// 時間沿用出手紀錄的時間（副本排程器的秒數，和這個記錄器的時鐘相同）。可在任一執行緒呼叫。
        /// </summary>
        internal void LocalPlayerAction(LocalPlayerActionRecord record)
            => Guard(() => Emit(SimReplayLines.LocalPlayerAction(record.Start, record.End, record.ActionId, record.Kind)));

        /// <param name="target">極限技的目標（坦克、治療的是自己）。</param>
        /// <param name="ground">地面極限技的座標；沒有時為 null。</param>
        internal void LimitBreak(SimActor actor, int level, SimActor target, Vector3? ground)
            => Guard(() => Emit(SimReplayLines.LimitBreak(Now, Reference(actor), level, Reference(target), ground)));

        /// <param name="segment">判定所屬的段落（繁中服分支，重播跳轉）；最上層為 null。</param>
        internal void Judgement(string name, CheckResult result, SegmentStreams segment, PartySnapshot input)
        {
            Guard(() =>
            {
                if (result == null)
                    return;

                var time = Now;
                var points = new Dictionary<int, Vector2>();
                SimPresetBase run;
                lock (_gate)
                    run = _run;
                var party = run?.ReplayParty;
                if (input != null)
                    foreach (var member in input.Members)
                    {
                        var slot = PartySnapshot.PartySlot(party, member.Actor);
                        if (slot >= 0)
                            points[slot] = member.Position;
                    }
                Emit(SimReplayLines.Judgement(time, name, ReplayOutcome.Of(result), ReplayOutcome.Slots(result),
                    segment?.Key, segment?.Occurrence ?? -1, points));
                if (!result.Skipped && !result.Success)
                    OnFailure?.Invoke(time);
            });
        }

        /// <summary>
        /// 寫入每個段落實際的選項值（OV）、亂數摘要（RD）與結果（END），然後關檔。只有第一次呼叫有效。
        /// 最後這幾行由寫入器一次放進佇列並停止收件，其他執行緒的行不會排在 END 之後。記錄已經因錯誤停止時只關檔。
        /// </summary>
        /// <param name="waitMilliseconds">最多等寫完幾毫秒。從排程執行緒結束時傳 0，不讓寫檔拖住時間軸（背景仍會寫完）。</param>
        internal void End(string result, string reason, IEnumerable<SegmentStreams> issued, int waitMilliseconds)
        {
            if (Interlocked.Exchange(ref _ended, 1) != 0)
                return;

            var failed = _stopped;
            _stopped = true;
            var lines = new List<string>();
            if (!failed && DiagnosticsOnly)
                lines.Add(SimReplayLines.End(Now, result, string.Empty));
            else if (!failed)
            {
                var segments = (issued ?? Enumerable.Empty<SegmentStreams>()).ToArray();
                foreach (var segment in segments)
                {
                    try
                    {
                        // 父預設可能在串接後用程式改過子段落的選項，所以結尾才記，記的是段落實際用的值。
                        if (segment.Owner is IReplaySegmentOwner owner)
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

            _writer.Finish(lines, waitMilliseconds);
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
                    // 從實際時刻排下一次。卡頓後不補採已經錯過的畫面。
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
                {
                    // 暫時不在場上（例如重新生成中）：沿用上一筆的存活狀態，不當成陣亡；還沒有上一筆時當成存活。
                    _alive[slot] = previous == null || slot >= previous.Length || previous[slot];
                    continue;
                }

                try
                {
                    var entity = actor.Entity;
                    var position = entity.Pos3D;
                    var alive = entity.Hp != 0;
                    samples[slot] = new ActorSample(position.X, position.Y, position.Z, entity.Heading, entity.Hp, entity.MaxHp, alive);
                    _alive[slot] = alive;
                }
                catch (Exception)
                {
                    // 檢查之後角色剛好消失：這一筆沿用上一筆的存活狀態，不當成陣亡，也不停止記錄。
                    _alive[slot] = previous == null || slot >= previous.Length || previous[slot];
                }
            }

            var write = _partyWindow.Update(t, samples, out var held);
            if (held.HasValue)
                Emit(SimReplayLines.Party(held.Value, _partyWindow.Previous));
            if (write)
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
                sample = new ActorSample(position.X, position.Y, position.Z, entity.Heading, entity.Hp, entity.MaxHp, Targetable(t, id, entity));
            }
            catch (Exception)
            {
                // 檢查之後敵人剛好消失：略過這一筆，不停止記錄。
                return;
            }

            if (!_enemyWindows.TryGetValue(id, out var window))
                _enemyWindows[id] = window = new SampleWindow();
            if (!window.Update(t, new[] { sample }, out var held))
                return;
            var reference = EnemyReference(id);
            if (_knownEnemies.Add(id))
                Emit(SimReplayLines.Enemy(t, reference, enemy.BNpcBaseId, enemy.BNpcNameId));
            if (held.HasValue)
                Emit(SimReplayLines.EnemySample(held.Value, reference, window.Previous[0]));
            Emit(SimReplayLines.EnemySample(t, reference, sample));
        }

        private bool Targetable(double t, uint id, Character entity)
        {
            var native = entity.Native;
            var key = (ulong)native.TargetableStatus.Get() | (ulong)native.RenderFlags.Get() << 8 | (native.DrawObject.IsNull() ? 0 : 1ul << 63);
            if (_targetable.TryGetValue(id, out var last) && last.Key == key && t >= last.At && t - last.At < TargetableRefresh)
                return last.Value;
            var value = entity.IsTargetable;
            _targetable[id] = (key, t, value);
            return value;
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

            // 寫入器已經失敗（例如磁碟寫不進去）：不再組字串，省下每 0.01 秒的工作。
            if (_writer.Failed)
            {
                _stopped = true;
                return;
            }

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
