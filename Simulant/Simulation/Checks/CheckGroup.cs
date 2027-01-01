using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation.Checks
{
    // 繁中服分支：上游（8437d2e）改成逐個結算並刪掉這個類別；繁中版三個副本仍用同一份站位一起結算，所以保留。
    /// <summary>同组各项默认共用一份站位快照。先完成全部判定，再播放演出，最后依次处理各项和整组的结果。</summary>
    public sealed class CheckGroup : SimCheck
    {
        private readonly IReadOnlyList<SimCheck> _children;
        private readonly List<SimCheck> _claimedChildren = new List<SimCheck>();
        protected override IReadOnlyList<SimCheck> Children => _claimedChildren;

        public CheckGroup(params SimCheck[] children)
            : this((IEnumerable<SimCheck>)children)
        {
        }

        /// <summary>按传入顺序保存同一时刻结算的各项判定。</summary>
        public CheckGroup(IEnumerable<SimCheck> children)
        {
            var snapshot = children?.ToArray() ?? throw new ArgumentNullException(nameof(children));

            if (snapshot.Length == 0 || snapshot.Any(child => child == null) || snapshot.Distinct().Count() != snapshot.Length)
                throw new ArgumentException("判定組不能為空，各項判定必須有效且不能重複。", nameof(children));

            _children = Array.AsReadOnly(snapshot);
            Name = "判定組";
        }

        internal override bool HasCleanup => base.HasCleanup || _claimedChildren.Any(child => child.HasCleanup);

        protected override void OnStart()
        {
            // 全部子判定先登记生命周期，再进入任何可能生成实体或显示特效的开始回调。
            foreach (var child in _children)
            {
                if (child.ResolveAfter != 0)
                    throw new InvalidOperationException("同組判定的延遲由組統一指定，各項延遲必須為零。");

                child.Claim(Context);
                _claimedChildren.Add(child);
            }

            foreach (var child in _children)
                child.Begin(false);
        }

        internal override PartySnapshot SharedSnapshot
        {
            get
            {
                if (LockedSnapshot != null)
                    return LockedSnapshot;

                var first = _children[0].SharedSnapshot;
                return first != null && _children.All(child => child.SharedSnapshot == first) ? first : null;
            }
        }

        protected override CheckResult Evaluate(PartySnapshot snapshot)
        {
            var results = _children.Select(child => child.EvaluateForGroup(snapshot)).ToArray();
            var participants = results.SelectMany(result => result.Participants).GroupBy(member => member.Slot).Select(group => group.First());
            // 只汇总实际失败项；仅提示的子判定不能被外层判定组升级为中断。
            var severity = results.Any(result => !result.Success && result.FailureSeverity == MechanicFailureSeverity.Fatal)
                ? MechanicFailureSeverity.Fatal : MechanicFailureSeverity.Warning;
            return new CheckResult(snapshot, participants, results.All(result => result.Success),
                string.Join("；", results.Where(result => !result.Success).Select(result => result.Reason)),
                children: results, failureSeverity: severity);
        }

        internal override void PresentForGroup(CheckResult result)
        {
            for (var i = 0; i < _children.Count; i++)
                _children[i].PresentForGroup(result.Children[i]);

            base.PresentForGroup(result);
        }

        internal override void PublishForGroup(CheckResult result)
        {
            for (var i = 0; i < _children.Count; i++)
                _children[i].PublishForGroup(result.Children[i]);

            // 繁中服分支：子判定的致命失敗都已自行處理時，判定組也不再中斷模擬。
            var fatal = result.Children.Where(child => !child.Success && child.FailureSeverity == MechanicFailureSeverity.Fatal).ToArray();
            if (fatal.Length != 0 && fatal.All(child => child.ContinueAfterFatal))
                result.ContinueAfterFatal = true;

            base.PublishForGroup(result);
        }
    }
}
