using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Threading;

namespace Simulant.Simulation.Mechanics
{
    /// <summary>单次机制的开始、判定、结果与清理。实例只能使用一次，重复播放应创建新实例。</summary>
    public abstract class SimMechanic
    {
        private readonly object _gate = new object();
        private readonly List<SimScheduledAction> _nodes = new List<SimScheduledAction>();
        private bool _claimed;
        private bool _begun;
        private int _claimAttempted;
        private volatile bool _stopping;
        private volatile bool _cleaning;
        private volatile bool _completed;
        private bool _onCleanupFinished;
        private bool _cleanupCallbackFinished;
        private Action<SimMechanic> _released;

        public string Name { get; set; } = "機制";
        public double ResolveAfter { get; set; }
        public Action<MechanicContext> Started { get; set; }
        public Action<MechanicContext> Cleanup { get; set; }
        /// <summary>判定后先播放演出，无论成功失败；机制组会先播放全部子机制演出，再处理结果。</summary>
        public Action<MechanicResult> Visual { get; set; }
        public Action<MechanicResult> Succeeded { get; set; }
        public Action<MechanicResult> Failed { get; set; }
        public Action<MechanicResult> Resolved { get; set; }
        public MechanicResult Result { get; private set; }
        protected MechanicContext Context { get; private set; }
        protected virtual IReadOnlyList<SimMechanic> Children => Array.Empty<SimMechanic>();
        internal bool IsCleaning => _cleaning;
        /// <summary>這個機制屬於哪個段落（繁中服分支，重播跳轉）：Claim 時的目前段落；最上層為 null。</summary>
        internal SegmentStreams Segment { get; private set; }
        internal bool HasFailedCleanup => _stopping && !_cleaning && !_completed;

        internal void Claim(MechanicContext context, Action<SimMechanic> released = null)
        {
            if (Interlocked.CompareExchange(ref _claimAttempted, 1, 0) != 0)
                throw new InvalidOperationException("機制例項只能執行一次；重複播放請建立新例項。");

            lock (_gate)
            {
                SimTimeline.ValidateSeconds(ResolveAfter, nameof(ResolveAfter));
                ValidateCallbacks();
                Validate();
                _claimed = true;
                Segment = SegmentScope.Current;
                Context = context.Bind(ScheduleAfter);
                _released = released;
            }
        }

        internal void Begin(bool scheduleResolution = true)
        {
            lock (_gate)
            {
                if (_stopping || _completed)
                    return;

                _begun = true;

                try
                {
                    if (!Context.IsWorldValid)
                    {
                        Stop();
                        return;
                    }

                    OnStart();

                    if (_stopping)
                        return;

                    if (!Context.IsWorldValid)
                    {
                        Stop();
                        return;
                    }

                    Started?.Invoke(Context);

                    if (!_stopping && scheduleResolution)
                        ScheduleAfter(ResolveAfter, Resolve, Name + "判定");
                }
                catch
                {
                    Interrupt();
                    throw;
                }
            }
        }

        protected virtual void Validate()
        {
        }

        protected virtual void OnStart()
        {
        }

        protected abstract MechanicResult Evaluate(PartySnapshot snapshot);
        protected virtual void OnCleanup()
        {
        }

        /// <summary>子类可增加同步节点；机制结束或停止时，尚未执行的节点统一取消。</summary>
        protected void ScheduleAfter(double seconds, Action action, string name = null)
        {
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                if (!_claimed || _stopping || _completed)
                    throw new InvalidOperationException("機制尚未開始或正在停止，不能繼續新增節點。");

                var node = Context.Scheduler.ScheduleRelativeToNode(seconds, () =>
                {
                    lock (_gate)
                    {
                        if (_stopping || _completed)
                            return;

                        try
                        {
                            if (!Context.IsWorldValid)
                            {
                                Stop();
                                return;
                            }

                            action();
                        }
                        catch
                        {
                            Interrupt();
                            throw;
                        }
                    }
                }, name ?? Name);
                _nodes.Add(node);
            }
        }

        private void Resolve()
        {
            var snapshot = PartySnapshot.Capture(Context.Candidates);
            var result = EvaluateForGroup(snapshot);
            PresentForGroup(result);
            PublishForGroup(result);
            Stop();
        }

        internal MechanicResult EvaluateForGroup(PartySnapshot snapshot)
        {
            lock (_gate)
            {
                if (!_claimed || _stopping)
                    throw new InvalidOperationException("已停止的機制不能繼續判定。");

                if (!(this is MechanicGroup))
                {
                    var playback = Simulant.SimReplay.ReplayPlayback.Current;
                    if (playback != null)
                        snapshot = playback.JudgementInput(Name, Segment, snapshot);
                }
                return Evaluate(snapshot) ?? throw new InvalidOperationException("機制沒有返回判定結果。");
            }
        }

        internal virtual void PresentForGroup(MechanicResult result)
        {
            lock (_gate)
            {
                if (_stopping || _completed)
                    return;

                if (!Context.IsWorldValid)
                {
                    Stop();
                    return;
                }

                // 目標已陣亡而略過的機制沒有演出（繁中服分支新增）。
                if (!result.Skipped)
                    Visual?.Invoke(result);
            }
        }

        internal virtual void PublishForGroup(MechanicResult result)
        {
            lock (_gate)
            {
                if (_stopping || _completed)
                    return;

                if (!Context.IsWorldValid)
                {
                    Stop();
                    return;
                }

                Result = result;

                // 機制組的結果由各個子機制分別記錄，這裡不重複（繁中服分支新增）。
                if (Simulant.Core.Logging.SimTrace.Enabled && !(this is MechanicGroup))
                    Simulant.Core.Logging.SimTrace.Write(Simulant.Core.Logging.SimTrace.DescribeMechanic(Name, result));

                // 繁中服分支（模擬重播）：記下判定結果；機制組同樣由子機制分別記錄。
                if (!(this is MechanicGroup))
                {
                    // 延遲結算使用的是鎖定快照，不能記成演出結束時的位置。
                    Simulant.SimReplay.ReplayCapture.Current?.Judgement(Name, result, Segment, result.Snapshot);
                    // 重播時和紀錄比對，不同就列為差異。
                    Simulant.SimReplay.ReplayPlayback.Current?.OnJudgement(Name, result, Segment);
                }

                if (result.Skipped)
                {
                    // 略過的機制不算成功也不算失敗；收尾回呼仍然執行，流程才不會卡住。
                }
                else if (result.Success)
                    Succeeded?.Invoke(result);
                else
                {
                    Failed?.Invoke(result);

                    if (result.FailureSeverity == MechanicFailureSeverity.Fatal && !result.ContinueAfterFatal)
                        throw new SimMechanicFailedException(Name, result.Reason, result.FailureReported);
                }

                if (!_stopping && Context.IsWorldValid)
                    Resolved?.Invoke(result);
            }
        }

        internal void Stop()
        {
            lock (_gate)
            {
                if (!_claimed || _completed || _cleaning)
                    return;

                _stopping = true;
                _cleaning = true;

                try
                {
                    foreach (var node in _nodes)
                        node.Cancel();

                    _nodes.Clear();
                    List<Exception> errors = null;

                    foreach (var child in Children)
                    {
                        try
                        {
                            child.Stop();
                        }
                        catch (Exception error)
                        {
                            (errors ?? (errors = new List<Exception>())).Add(error);
                        }
                    }

                    if (errors != null)
                        throw new AggregateException("部分子機制清理失敗，請重試停止。", errors);

                    if (_begun && Context.IsWorldValid)
                    {
                        if (!_onCleanupFinished)
                        {
                            OnCleanup();
                            _onCleanupFinished = true;
                        }

                        if (!_cleanupCallbackFinished && Context.IsWorldValid)
                        {
                            Cleanup?.Invoke(Context);
                            _cleanupCallbackFinished = true;
                        }
                    }

                    _completed = true;
                    _released?.Invoke(this);
                }
                finally
                {
                    _cleaning = false;
                }
            }
        }

        /// <summary>中断未执行节点，保留实体、演出及清理责任，直到显式停止会话。</summary>
        internal void Interrupt()
        {
            lock (_gate)
            {
                if (!_claimed || _completed)
                    return;

                _stopping = true;

                foreach (var node in _nodes)
                    node.Cancel();

                _nodes.Clear();

                foreach (var child in Children)
                    child.Interrupt();
            }
        }

        private void ValidateCallbacks()
        {
            if (Started != null)
                SimTimeline.ValidateAction(Started, nameof(Started));

            if (Cleanup != null)
                SimTimeline.ValidateAction(Cleanup, nameof(Cleanup));

            if (Visual != null)
                SimTimeline.ValidateAction(Visual, nameof(Visual));

            if (Succeeded != null)
                SimTimeline.ValidateAction(Succeeded, nameof(Succeeded));

            if (Failed != null)
                SimTimeline.ValidateAction(Failed, nameof(Failed));

            if (Resolved != null)
                SimTimeline.ValidateAction(Resolved, nameof(Resolved));
        }
    }
}
