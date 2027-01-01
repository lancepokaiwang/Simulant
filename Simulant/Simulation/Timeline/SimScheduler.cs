using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Simulant.Simulation.Checks;

namespace Simulant.Simulation.Timeline
{
    /// <summary>
    /// Runs timeline nodes serially on one dedicated background thread, without per-node tasks or timers.
    /// Callbacks should do short synchronous work; a blocking callback delays all following nodes.
    /// </summary>
    public sealed class SimScheduler : IDisposable
    {
        private const double RoundEndDelay = 2;
        private readonly object _gate = new object();
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly List<SimScheduledAction> _heap = new List<SimScheduledAction>();
        private readonly Action<Exception, string> _errorHandler;
        private readonly Action _interruptAfterFailure;
        private readonly Action _finishRound;
        private readonly Thread _worker;
        private long _sequence;
        private bool _started;
        private bool _cancelled;
        private bool _drainingFailure;
        private bool _disposed;
        // 繁中服分支（模擬重播）：暫停時時鐘停止、不取出任何節點。
        private bool _paused;
        private SimScheduledAction _currentNode;
        private double _nativePresentationUntil;

        public SimScheduler(Action<Exception, string> errorHandler = null)
            : this(errorHandler, null)
        {
        }

        internal SimScheduler(Action<Exception, string> errorHandler, Action interruptAfterFailure, Action finishRound = null)
        {
            _errorHandler = errorHandler;
            _interruptAfterFailure = interruptAfterFailure;
            _finishRound = finishRound;
            _worker = new Thread(Run)
            {
                IsBackground = true,
                Name = "Simulant timeline"
            };
        }

        private double _guardUntil, _excludedDelay, _observed;
        private double _rate = 1, _wallOrigin, _simOrigin;

        // 只由重播會話設定。保留已走過的時間，喚醒按舊倍率等待的節點。
        internal double ReplayRate
        {
            get { lock (_gate) return _rate; }
            set
            {
                if (value != 0.25 && value != 0.5 && value != 1 && value != 2)
                    throw new ArgumentOutOfRangeException(nameof(value));
                lock (_gate)
                {
                    if (_rate == value) return;
                    var wall = _clock.Elapsed.TotalSeconds;
                    _simOrigin += (wall - _wallOrigin) * _rate;
                    _wallOrigin = wall;
                    _rate = value;
                    Monitor.PulseAll(_gate);
                }
            }
        }


        // 僅用於密集走位段落。按當前節點或下一個待執行節點限制積壓，
        // 讓長時間停頓不會吃掉兩次判定間的移動時間。所有讀取均在 _gate 內。
        internal void LimitBacklogUntil(double end)
        {
            lock (_gate)
            {
                _observed = ClockSecondsLocked();
                _guardUntil = end;
            }
        }

        private double ClockSecondsLocked()
        {
            var elapsed = _simOrigin + (_clock.Elapsed.TotalSeconds - _wallOrigin) * _rate - _excludedDelay;
            if (_guardUntil <= 0)
                return elapsed;

            var due = _currentNode != null ? _currentNode.Seconds : _heap.Count > 0 ? _heap[0].Seconds : double.PositiveInfinity;
            var limit = Math.Max(_observed, due + 0.125);
            if (elapsed > limit)
            {
                _excludedDelay += elapsed - limit;
                elapsed = limit;
            }
            if (elapsed >= _guardUntil)
                _guardUntil = 0;
            return _observed = elapsed;
        }

        public double ElapsedSeconds
        {
            get
            {
                lock (_gate)
                    return ClockSecondsLocked();
            }
        }

        /// <summary>The number of queued nodes; excludes the currently running node.</summary>
        public int PendingCount
        {
            get
            {
                lock (_gate)
                    return _heap.Count;
            }
        }

        public bool IsRunning
        {
            get
            {
                lock (_gate)
                    return _started && !_cancelled && !_drainingFailure;
            }
        }

        public bool IsSchedulerThread => Thread.CurrentThread == _worker;

        /// <summary>是否暫停中（繁中服分支新增，模擬重播用）。</summary>
        internal bool IsPaused
        {
            get
            {
                lock (_gate)
                    return _paused;
            }
        }

        /// <summary>
        /// 暫停（繁中服分支新增，模擬重播用）：時鐘停止，正在執行的節點跑完後不再取出節點；暫停中照常可以排入節點。
        /// 已停止的排程器不受影響。
        /// </summary>
        internal void Pause()
        {
            lock (_gate)
            {
                if (_cancelled || _paused)
                    return;

                _paused = true;
                _clock.Stop();
                Monitor.PulseAll(_gate);
            }
        }

        /// <summary>從暫停的時間點繼續（繁中服分支新增）。已停止的排程器不會恢復。</summary>
        internal void Resume()
        {
            lock (_gate)
            {
                if (_cancelled || !_paused)
                    return;

                _paused = false;
                if (_started)
                    _clock.Start();
                Monitor.PulseAll(_gate);
            }
        }

        /// <summary>每個節點開始執行前呼叫（名稱、排定秒數、實際秒數），供日誌追蹤使用；回呼的例外會被忽略（繁中服分支新增）。</summary>
        internal Action<string, double, double> NodeTrace { get; set; }

        /// <summary>当前节点所属子轴的计划起点。节点派生的延迟动作沿用同一起点。</summary>
        internal double? CurrentTimelineOrigin
        {
            get => IsSchedulerThread ? _currentNode?.TimelineOrigin : null;
            set
            {
                if (IsSchedulerThread && _currentNode != null)
                    _currentNode.TimelineOrigin = value;
            }
        }

        internal bool HasFailed { get; private set; }

        internal bool IsDrainingFailure
        {
            get
            {
                lock (_gate)
                    return _drainingFailure;
            }
        }

        /// <summary>Starts the clock and worker. Nodes may be queued before this call. Repeated calls are harmless.</summary>
        public void Start() => Start(null);

        /// <summary>先在调度线程上准备本轮场景，再按计划时间执行队列中的节点。</summary>
        internal void Start(Action initialize)
        {
            lock (_gate)
            {
                ThrowIfStopped();

                if (_started)
                    return;

                // 繁中服分支（模擬重播）：開始前就暫停時，時鐘等恢復才開始走。
                if (!_paused)
                    _clock.Start();

                try
                {
                    _worker.Start(initialize);
                    _started = true;
                }
                catch
                {
                    CancelCore();
                    throw;
                }
            }
        }

        /// <summary>Queues a node at an absolute time from Start. Past deadlines run as soon as possible.</summary>
        public SimScheduledAction Schedule(double seconds, Action action, string name = null)
            => Schedule(seconds, action, name, finishOnMechanicFailure: false);

        internal SimScheduledAction Schedule(double seconds, Action action, string name, bool finishOnMechanicFailure)
        {
            SimTimeline.ValidateSeconds(seconds, nameof(seconds));
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                ThrowIfStopped();
                var node = Enqueue(seconds, action, name, finishOnMechanicFailure);
                Monitor.Pulse(_gate);
                return node;
            }
        }

        /// <summary>Queues a node relative to the actual current clock time, including when called by a node.</summary>
        public SimScheduledAction ScheduleAfter(double seconds, Action action, string name = null)
            => ScheduleAfter(seconds, action, name, finishOnMechanicFailure: false);

        internal SimScheduledAction ScheduleAfter(double seconds, Action action, string name, bool finishOnMechanicFailure)
        {
            SimTimeline.ValidateSeconds(seconds, nameof(seconds));
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                ThrowIfStopped();
                var time = ClockSecondsLocked() + seconds;
                SimTimeline.ValidateSeconds(time, nameof(seconds));
                var node = Enqueue(time, action, name, finishOnMechanicFailure);
                Monitor.Pulse(_gate);
                return node;
            }
        }

        /// <summary>供机制添加可取消节点；节点内部以计划时间为基准，避免开始演出的耗时推迟判定。</summary>
        internal SimScheduledAction ScheduleRelativeToNode(double seconds, Action action, string name = null,
            bool finishOnMechanicFailure = false)
        {
            SimTimeline.ValidateSeconds(seconds, nameof(seconds));
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                ThrowIfStopped();
                var anchor = IsSchedulerThread && _currentNode != null ? _currentNode.Seconds : ClockSecondsLocked();
                var time = anchor + seconds;
                SimTimeline.ValidateSeconds(time, nameof(seconds));
                var node = Enqueue(time, action, name, finishOnMechanicFailure);
                Monitor.Pulse(_gate);
                return node;
            }
        }

        /// <summary>
        /// Queues a snapshot of the timeline. Inside a node, the anchor is that node's planned time,
        /// preventing accumulated drift. From other threads, the anchor is the actual current time.
        /// </summary>
        public void Play(SimTimeline timeline, double delaySeconds = 0)
        {
            if (timeline == null)
                throw new ArgumentNullException(nameof(timeline));

            SimTimeline.ValidateSeconds(delaySeconds, nameof(delaySeconds));
            var nodes = timeline.Snapshot();

            lock (_gate)
            {
                ThrowIfStopped();
                var anchor = (IsSchedulerThread && _currentNode != null ? _currentNode.Seconds : ClockSecondsLocked()) + delaySeconds;
                SimTimeline.ValidateSeconds(anchor, nameof(delaySeconds));

                QueueTimeline(nodes, anchor, 0);
            }
        }

        /// <summary>按指定原点排入时间轴，早于开场的节点在开场时按添加顺序执行。</summary>
        internal void PlayAt(SimTimeline timeline, double origin, double notBefore)
        {
            var nodes = timeline.Snapshot();
            lock (_gate)
            {
                ThrowIfStopped();
                QueueTimeline(nodes, origin, notBefore);
            }
        }

        private void QueueTimeline(SimTimeline.Node[] nodes, double origin, double notBefore)
        {
            foreach (var node in nodes)
                SimTimeline.ValidateSeconds(Math.Max(notBefore, origin + node.Seconds), nameof(nodes));

            foreach (var node in nodes)
            {
                // 快进只改变节点执行的下限，走位截止时间仍按原计划计算。
                var time = Math.Max(notBefore, origin + node.Seconds);
                Enqueue(time, node.Action, node.Name).TimelineOrigin = origin + node.Offset;
            }
            Monitor.Pulse(_gate);
        }

        /// <summary>
        /// Permanently stops accepting nodes, clears the queue, and freezes the clock.
        /// A callback already claimed by the worker may finish; use Dispose to wait for it.
        /// </summary>
        public void Cancel()
        {
            lock (_gate)
                CancelCore();
        }

        /// <summary>
        /// Cancels all pending work and waits for the worker to exit. When called by the worker itself,
        /// cancellation is immediate and the worker exits after the current callback returns.
        /// </summary>
        public void Dispose()
        {
            bool join;

            lock (_gate)
            {
                _disposed = true;
                CancelCore();
                Monitor.PulseAll(_gate);
                join = _started && !IsSchedulerThread;
            }

            // No callback, error handler, or thread join runs while holding the queue lock.
            if (join)
                _worker.Join();
        }

        /// <summary>记录已经交给客户端执行的位移结束时间。</summary>
        internal void TrackNativePresentation(double duration)
        {
            lock (_gate)
            {
                _nativePresentationUntil = Math.Max(_nativePresentationUntil, ClockSecondsLocked() + duration);
                Monitor.Pulse(_gate);
            }
        }

        internal bool Cancel(SimScheduledAction node)
        {
            lock (_gate)
            {
                if (node.State != SimScheduledAction.Queued)
                    return false;

                RemoveAt(node.HeapIndex);
                node.Action = null;
                Volatile.Write(ref node.State, SimScheduledAction.Cancelled);
                Monitor.Pulse(_gate);
                return true;
            }
        }

        private void CancelCore()
        {
            if (_cancelled)
                return;

            _cancelled = true;
            _clock.Stop();

            foreach (var node in _heap)
            {
                node.HeapIndex = -1;
                node.Action = null;
                Volatile.Write(ref node.State, SimScheduledAction.Cancelled);
            }

            _heap.Clear();
            Monitor.PulseAll(_gate);
        }

        private void ThrowIfStopped()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(SimScheduler));

            if (_cancelled)
                throw new InvalidOperationException("The scheduler has been cancelled and cannot be restarted.");
        }

        /// <summary>开场等待不占用队列。停止时唤醒线程，让会话立即接管待回收的请求。</summary>
        internal void WaitForPreparation(int milliseconds)
        {
            lock (_gate)
            {
                if (!_cancelled)
                    Monitor.Wait(_gate, milliseconds);
                ThrowIfStopped();
            }
        }

        private void Run(object state)
        {
            if (state is Action initialize && IsRunning)
            {
                try
                {
                    initialize();
                }
                catch (Exception exception)
                {
                    HandleNodeFailure(exception, "初始化模擬");
                }
            }

            while (TryTakeNext(out var node, out var action))
            {
                TraceNode(node);

                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    HandleNodeFailure(exception, node.Name);
                }
                finally
                {
                    Complete(node);
                }
            }

            Cancel();
            if (HasFailed)
            {
                try
                {
                    _interruptAfterFailure?.Invoke();
                }
                catch
                { /* 清理回调失败后仍保留现场，等待显式停止。 */ }
            }
        }

        private void TraceNode(SimScheduledAction node)
        {
            var trace = NodeTrace;
            if (trace == null)
                return;

            try
            {
                trace(node.Name, node.Seconds, ElapsedSeconds);
            }
            catch
            { /* 追蹤失敗不能影響時間軸。 */
            }
        }

        private bool TryTakeNext(out SimScheduledAction node, out Action action)
        {
            node = null;
            action = null;

            lock (_gate)
            {
                while (!_cancelled)
                {
                    // 繁中服分支（模擬重播）：暫停中不取出節點，等恢復或停止。
                    if (_paused)
                    {
                        Monitor.Wait(_gate);
                        continue;
                    }

                    if (_heap.Count == 0 && !_drainingFailure)
                    {
                        Monitor.Wait(_gate);
                        continue;
                    }

                    var dueAt = _heap.Count == 0 ? _nativePresentationUntil : _heap[0].Seconds;
                    var remaining = (dueAt - ClockSecondsLocked()) / _rate;
                    if (remaining > 0)
                    {
                        var milliseconds = remaining >= int.MaxValue / 1000.0
                            ? int.MaxValue : Math.Max(1, (int)Math.Ceiling(remaining * 1000));
                        Monitor.Wait(_gate, milliseconds);
                        continue;
                    }

                    if (_heap.Count == 0)
                        return false;

                    node = _heap[0];
                    RemoveAt(0);
                    Volatile.Write(ref node.State, SimScheduledAction.Running);
                    action = node.Action;
                    node.Action = null;
                    _currentNode = node;
                    return true;
                }
            }

            return false;
        }

        private void Complete(SimScheduledAction node)
        {
            lock (_gate)
            {
                if (_guardUntil > 0)
                    ClockSecondsLocked();
                _currentNode = null;
                Volatile.Write(ref node.State, SimScheduledAction.Completed);
            }
        }

        private void HandleNodeFailure(Exception exception, string name)
        {
            lock (_gate)
            {
                // 其他线程已停止时，当前节点的退出不再报告为新错误。
                if (_cancelled)
                    return;

                if (exception is SimMechanicFailedException && _interruptAfterFailure != null)
                {
                    // 从第一次失败开始计时，期间后续判定仍按原时间运行并报告结果。
                    if (!HasFailed)
                        Enqueue(ClockSecondsLocked() + RoundEndDelay, BeginFailureDrain, "機制失敗後中斷時間軸");
                }
                else
                    CancelCore();

                HasFailed = true;
            }

            try
            {
                _errorHandler?.Invoke(exception, name);
            }
            catch
            { /* An error reporter must not bring down the host process. */
            }
        }

        /// <summary>正常结束后保留两秒战斗状态，不影响仍在播放的演出。</summary>
        internal void ScheduleRoundEnd()
        {
            if (_finishRound != null)
                ScheduleAfter(RoundEndDelay, _finishRound, "本輪結束後脫戰");
        }

        private void BeginFailureDrain()
        {
            lock (_gate)
            {
                _drainingFailure = true;
                foreach (var node in _heap.ToArray())
                    if (!node.FinishOnMechanicFailure)
                        Cancel(node);
            }

            // 首次严重失误的两秒缓冲已经结束，不再等剩余演出和强制移动。
            _finishRound?.Invoke();
        }

        private SimScheduledAction Enqueue(double seconds, Action action, string name, bool finishOnMechanicFailure = false)
        {
            // 繁中服分支（重播跳轉）：在某個段落的節點裡排出的動作也屬於同一段落（判定記錄所屬段落用）。
            // 沒有目前段落時（一般情況與最上層）不改動 action。
            action = SegmentScope.Bind(action);
            var node = new SimScheduledAction(this, seconds, _sequence++, action, name, finishOnMechanicFailure)
            {
                TimelineOrigin = CurrentTimelineOrigin
            };
            if (_drainingFailure && !finishOnMechanicFailure)
            {
                node.Action = null;
                Volatile.Write(ref node.State, SimScheduledAction.Cancelled);
                return node;
            }

            node.HeapIndex = _heap.Count;
            _heap.Add(node);
            SiftUp(node.HeapIndex);
            return node;
        }

        private static bool ComesBefore(SimScheduledAction left, SimScheduledAction right)
            => left.Seconds < right.Seconds || (left.Seconds == right.Seconds && left.Sequence < right.Sequence);

        private void RemoveAt(int index)
        {
            var removed = _heap[index];
            var lastIndex = _heap.Count - 1;
            var last = _heap[lastIndex];
            _heap.RemoveAt(lastIndex);
            removed.HeapIndex = -1;

            if (index == lastIndex)
                return;

            _heap[index] = last;
            last.HeapIndex = index;

            if (index > 0 && ComesBefore(last, _heap[(index - 1) / 2]))
                SiftUp(index);
            else
                SiftDown(index);
        }

        private void SiftUp(int index)
        {
            while (index > 0)
            {
                var parent = (index - 1) / 2;

                if (!ComesBefore(_heap[index], _heap[parent]))
                    return;

                Swap(index, parent);
                index = parent;
            }
        }

        private void SiftDown(int index)
        {
            while (index < _heap.Count / 2)
            {
                var child = index * 2 + 1;

                if (child + 1 < _heap.Count && ComesBefore(_heap[child + 1], _heap[child]))
                    child++;

                if (!ComesBefore(_heap[child], _heap[index]))
                    return;

                Swap(index, child);
                index = child;
            }
        }

        private void Swap(int first, int second)
        {
            var node = _heap[first];
            _heap[first] = _heap[second];
            _heap[second] = node;
            _heap[first].HeapIndex = first;
            _heap[second].HeapIndex = second;
        }
    }
}
