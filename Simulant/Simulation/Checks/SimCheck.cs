using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Threading;

namespace Simulant.Simulation.Checks
{
    /// <summary>管理一次判定的调度、演出、结果和清理。每个实例只能运行一次。</summary>
    public abstract class SimCheck
    {
        private readonly object _gate = new object();
        private readonly List<SimScheduledAction> _nodes = new List<SimScheduledAction>();
        private bool _begun;
        private int _claimAttempted;
        private volatile bool _stopping;
        private volatile bool _cleaning;
        private volatile bool _completed;
        private Action<SimCheck> _released;

        public string Name { get; set; } = "判定";
        public double ResolveAfter { get; set; }
        public Action<CheckContext> Started { get; set; }
        public Action<CheckContext> Cleanup { get; set; }
        /// <summary>判定后先播放演出，无论成功失败；判定组会先播放全部子判定演出，再处理结果。</summary>
        public Action<CheckResult> Visual { get; set; }
        public Action<CheckResult> Succeeded { get; set; }
        public Action<CheckResult> Failed { get; set; }
        /// <summary>成功或失败回调结束后执行。团灭时仍可在此安排依赖本次结果的后续判定。</summary>
        public Action<CheckResult> Resolved { get; set; }
        public CheckResult Result { get; private set; }
        protected CheckContext Context { get; private set; }
        protected virtual IReadOnlyList<SimCheck> Children => Array.Empty<SimCheck>();
        internal bool IsCleaning => _cleaning;
        /// <summary>繁中服分支：停止後仍有清理回呼要執行，這段時間不能提前回收實體。判定組也要看子判定。</summary>
        internal virtual bool HasCleanup => Cleanup != null;
        /// <summary>這個機制屬於哪個段落（繁中服分支，重播跳轉）：Claim 時的目前段落；最上層為 null。</summary>
        internal SegmentStreams Segment { get; private set; }

        internal void Claim(CheckContext context, Action<SimCheck> released = null)
        {
            if (Interlocked.CompareExchange(ref _claimAttempted, 1, 0) != 0)
                throw new InvalidOperationException("判定例項只能執行一次；重複播放請建立新例項。");

            lock (_gate)
            {
                SimTimeline.ValidateSeconds(ResolveAfter, nameof(ResolveAfter));
                ValidateCallbacks();
                Validate();
                // 繁中服分支（重播跳轉）：記下建立時所在的段落。
                Segment = SegmentScope.Current;
                Context = context.Bind(ScheduleAfter);
                _released = released;
            }
        }

        internal void Begin(bool scheduleResolution = true)
        {
            lock (_gate)
            {
                if (_stopping)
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

                    OnBegin();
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

        /// <summary>在排入结算节点前安排判定自身的采样节点。</summary>
        protected virtual void OnBegin()
        {
        }

        /// <summary>整组或单项判定使用的锁定站位。省略时在结算节点采集。</summary>
        public PartySnapshot LockedSnapshot { get; set; }
        internal virtual PartySnapshot SharedSnapshot => LockedSnapshot;

        protected abstract CheckResult Evaluate(PartySnapshot snapshot);

        /// <summary>子类可增加同步节点；判定结束或停止时，尚未执行的节点统一取消。</summary>
        protected void ScheduleAfter(double seconds, Action action, string name = null)
        {
            SimTimeline.ValidateAction(action, nameof(action));

            lock (_gate)
            {
                if (Context == null || _stopping)
                    throw new InvalidOperationException("判定尚未開始或正在停止，不能繼續新增節點。");

                _nodes.Add(Context.Scheduler.ScheduleRelativeToNode(seconds, () => RunNode(action), name ?? Name));
            }
        }

        private void RunNode(Action action)
        {
            lock (_gate)
            {
                if (_stopping)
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
        }

        /// <summary>完成本次判定。持续判定可在首次违规时提前结算，取消剩余节点。</summary>
        protected void Resolve()
        {
            var snapshot = SharedSnapshot ?? PartySnapshot.Capture(Context.Candidates);
            var result = EvaluateForGroup(snapshot);
            PresentForGroup(result);
            PublishForGroup(result);
            Stop();
        }

        internal CheckResult EvaluateForGroup(PartySnapshot snapshot)
        {
            lock (_gate)
            {
                if (Context == null || _stopping)
                    throw new InvalidOperationException("已停止的判定不能繼續執行。");

                // 繁中服分支（模擬重播）：重播時改用紀錄裡的站位；已鎖定的站位仍以鎖定為準。
                if (!(this is CheckGroup))
                {
                    var playback = Simulant.SimReplay.ReplayPlayback.Current;
                    if (playback != null)
                        snapshot = playback.JudgementInput(Name, Segment, snapshot);
                }

                return Evaluate(LockedSnapshot ?? snapshot) ?? throw new InvalidOperationException("判定沒有返回結果。");
            }
        }

        internal virtual void PresentForGroup(CheckResult result)
        {
            lock (_gate)
            {
                if (_stopping)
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

        internal virtual void PublishForGroup(CheckResult result)
        {
            lock (_gate)
            {
                if (_stopping)
                    return;

                if (!Context.IsWorldValid)
                {
                    Stop();
                    return;
                }

                Result = result;

                // 機制組的結果由各個子機制分別記錄，這裡不重複（繁中服分支新增）。
                if (Simulant.Core.Logging.SimTrace.Enabled && !(this is CheckGroup))
                    Simulant.Core.Logging.SimTrace.Write(Simulant.Core.Logging.SimTrace.DescribeMechanic(Name, result));

                // 繁中服分支（模擬重播）：記下判定結果；機制組同樣由子機制分別記錄。
                if (!(this is CheckGroup))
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
                    Failed?.Invoke(result);

                if (!_stopping && Context.IsWorldValid)
                    Resolved?.Invoke(result);

                // 繁中服分支：略過的機制不算失敗；副本已自行處理陣亡的致命失敗（ContinueAfterFatal）不中斷模擬。
                if (!result.Skipped && !result.Success && result.FailureSeverity == MechanicFailureSeverity.Fatal && !result.ContinueAfterFatal)
                    throw new SimMechanicFailedException(Name, result.Reason, result.FailureReported);
            }
        }

        internal void Stop()
        {
            lock (_gate)
            {
                if (Context == null || _completed || _cleaning)
                    return;

                _stopping = true;
                _cleaning = true;

                try
                {
                    CancelNodes();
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
                        throw new AggregateException("部分子判定清理失敗，請重試停止。", errors);

                    if (_begun && Context.IsWorldValid)
                        Cleanup?.Invoke(Context);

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
                if (Context == null || _completed)
                    return;

                _stopping = true;
                CancelNodes();

                foreach (var child in Children)
                    child.Interrupt();
            }
        }

        private void CancelNodes()
        {
            foreach (var node in _nodes)
                node.Cancel();

            _nodes.Clear();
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
