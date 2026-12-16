using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Simulation
{
    /// <summary>
    /// 目前正在執行哪個段落的節點（繁中服分支新增，重播跳轉）。
    /// 由 <see cref="SegmentGate"/> 包起來的節點執行時設定；排程器在排入節點時帶上它（見 SimScheduler.Enqueue），
    /// 所以節點之後排出的動作也算同一個段落。判定用它記下自己屬於哪一段。null 表示最上層。
    /// </summary>
    internal static class SegmentScope
    {
        [ThreadStatic]
        private static SegmentStreams _current;

        internal static SegmentStreams Current => _current;

        /// <summary>在 using 範圍內把目前段落設成 segment，結束時恢復原值。segment 可以是 null（最上層）。</summary>
        internal static IDisposable Enter(SegmentStreams segment)
        {
            var previous = _current;
            _current = segment;
            return new Restore(previous);
        }

        /// <summary>目前有段落時，傳回在同一個段落裡執行 action 的動作；沒有時原樣傳回。</summary>
        internal static Action Bind(Action action)
        {
            var segment = _current;
            if (segment == null || action == null)
                return action;
            return () =>
            {
                using (Enter(segment))
                    action();
            };
        }

        private sealed class Restore : IDisposable
        {
            private readonly SegmentStreams _previous;
            private bool _disposed;

            internal Restore(SegmentStreams previous) => _previous = previous;

            public void Dispose()
            {
                if (_disposed)
                    return;
                _disposed = true;
                _current = _previous;
            }
        }
    }

    /// <summary>
    /// 段落閘門（繁中服分支新增，重播跳轉）：把子段落的時間軸節點包起來，執行時設定目前段落；
    /// 重播從後面的段落開始時，被略過的段落（<see cref="IsSkipped"/>）的節點整個不執行。
    /// 一般模擬 <see cref="IsSkipped"/> 是 null，行為只多設定目前段落。
    /// </summary>
    internal static class SegmentGate
    {
        /// <summary>重播時由 ReplayPlayback 設定；傳回 true 的段落不執行。</summary>
        internal static Func<SegmentStreams, bool> IsSkipped { get; set; }

        /// <summary>傳回新的時間軸，每個節點在 segment 的閘門裡執行；segment 為 null 時原樣傳回。</summary>
        internal static SimTimeline Wrap(SimTimeline timeline, SegmentStreams segment)
        {
            if (timeline == null)
                throw new ArgumentNullException(nameof(timeline));
            if (segment == null)
                return timeline;

            var wrapped = new SimTimeline();
            foreach (var node in timeline.Snapshot())
                wrapped.At(node.Seconds, new GatedAction(segment, node.Action).Run, node.Name);
            return wrapped;
        }

        /// <summary>
        /// 讓時間軸的節點在 active 回傳 false 之後不再執行（整場串接時，提早結束的階段剩下的節點不能留到下一個階段）。
        /// 節點自己另外排的後續動作（例如輪詢）不受影響。
        /// </summary>
        internal static SimTimeline Guard(SimTimeline timeline, Func<bool> active)
        {
            if (timeline == null)
                throw new ArgumentNullException(nameof(timeline));
            if (active == null)
                throw new ArgumentNullException(nameof(active));
            // 用具名的包裝而不是閉包：重播接續的過濾（OwnerOf／OwnersOf）要能看穿它，找到裡面的段落閘門。
            var guarded = new SimTimeline();
            foreach (var node in timeline.Snapshot())
                guarded.At(node.Seconds, new GuardedAction(active, node.Action).Run, node.Name);
            return guarded;
        }

        /// <summary>直接在 segment 的閘門裡執行（不經時間軸的地方用，例如串接時立即執行的開場動作）。</summary>
        internal static void Run(SegmentStreams segment, Action action)
        {
            if (segment == null)
                action();
            else
                new GatedAction(segment, action).Run();
        }

        /// <summary>節點最內層的段落；沒有閘門時為 null（最上層）。會看穿 <see cref="Guard"/> 的包裝。</summary>
        internal static SegmentStreams OwnerOf(SimTimeline.Node node)
        {
            SegmentStreams owner = null;
            foreach (var segment in OwnersOf(node))
                owner = segment;
            return owner;
        }

        /// <summary>
        /// 最上層預設從某個段落接續時的時間軸過濾（重播跳轉）：節點的任何一層閘門被略過就丟掉；
        /// 時間早於 cut、而且最內層的段落不保留早期節點（最上層與起點的祖先）時也丟掉。其餘節點時間不變。
        /// </summary>
        /// <param name="cut">起點段落在這條時間軸上的零點（秒）；0 時只過濾被略過的段落。</param>
        /// <param name="isSkipped">整段不執行的段落；null 表示沒有。</param>
        /// <param name="keepsEarlyNodes">最內層段落（null 為最上層）在 cut 之前的節點是否保留：起點段落、它的子孫與之後的段落保留。</param>
        internal static SimTimeline FilterForReplaySeek(SimTimeline timeline, double cut, Func<SegmentStreams, bool> isSkipped,
            Func<SegmentStreams, bool> keepsEarlyNodes)
        {
            if (timeline == null)
                throw new ArgumentNullException(nameof(timeline));

            var filtered = new SimTimeline();
            foreach (var node in timeline.Snapshot())
            {
                if (isSkipped != null && OwnersOf(node).Any(isSkipped))
                    continue;
                if (node.Seconds < cut && keepsEarlyNodes?.Invoke(OwnerOf(node)) != true)
                    continue;
                filtered.At(node.Seconds, node.Action, node.Name);
            }
            return filtered;
        }

        /// <summary>節點由外到內的每一層閘門的段落。</summary>
        private static IEnumerable<SegmentStreams> OwnersOf(SimTimeline.Node node)
        {
            var action = node?.Action;
            while (action != null)
            {
                if (action.Target is GatedAction gated)
                {
                    yield return gated.Segment;
                    action = gated.Inner;
                }
                else if (action.Target is GuardedAction guarded)
                    action = guarded.Inner;
                else
                    yield break;
            }
        }

        private sealed class GuardedAction
        {
            private readonly Func<bool> _active;
            internal readonly Action Inner;

            internal GuardedAction(Func<bool> active, Action inner)
            {
                _active = active;
                Inner = inner ?? throw new ArgumentNullException(nameof(inner));
            }

            internal void Run()
            {
                if (_active())
                    Inner();
            }
        }

        private sealed class GatedAction
        {
            internal readonly SegmentStreams Segment;
            internal readonly Action Inner;

            internal GatedAction(SegmentStreams segment, Action inner)
            {
                Segment = segment;
                Inner = inner ?? throw new ArgumentNullException(nameof(inner));
            }

            internal void Run()
            {
                if (IsSkipped?.Invoke(Segment) == true)
                    return;
                using (SegmentScope.Enter(Segment))
                    Inner();
            }
        }
    }
}
