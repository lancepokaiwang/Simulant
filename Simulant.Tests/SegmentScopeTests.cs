using Simulant.Simulation;
using Simulant.Simulation.Timeline;
using System;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>段落閘門與目前段落（繁中服分支新增，重播跳轉）。</summary>
    public class SegmentScopeTests
    {
        private static SegmentStreams Streams(string key, int occurrence = 0, SegmentStreams parent = null)
            => new SegmentStreams(key, occurrence, null, null, parent: parent);

        [Fact]
        public void Wrap_SetsScopeDuringNode()
        {
            var segment = Streams("P11");
            SegmentStreams seen = null;
            var timeline = SegmentGate.Wrap(new SimTimeline().At(0, () => seen = SegmentScope.Current, "節點"), segment);
            foreach (var node in timeline.Snapshot())
                node.Action();
            Assert.Same(segment, seen);
            Assert.Null(SegmentScope.Current);
        }

        [Fact]
        public void Scheduler_CarriesScopeToFollowUps()
        {
            var segment = Streams("P11");
            SegmentStreams seen = null;
            using (var scheduler = new SimScheduler())
            using (var done = new ManualResetEventSlim())
            {
                var timeline = SegmentGate.Wrap(new SimTimeline().At(0, () =>
                    scheduler.ScheduleAfter(0.01, () =>
                    {
                        seen = SegmentScope.Current;
                        done.Set();
                    }, "後續"), "節點"), segment);
                scheduler.PlayAt(timeline, 0, 0);
                scheduler.Start();
                Assert.True(done.Wait(2000));
            }
            Assert.Same(segment, seen);
        }

        [Fact]
        public void SkippedSegment_NodesAndFollowUpsDoNotRun()
        {
            var skipped = Streams("P11");
            var ran = 0;
            var previous = SegmentGate.IsSkipped;
            SegmentGate.IsSkipped = segment => ReferenceEquals(segment, skipped);
            try
            {
                using (var scheduler = new SimScheduler())
                using (var marker = new ManualResetEventSlim())
                {
                    var timeline = SegmentGate.Wrap(new SimTimeline().At(0, () =>
                    {
                        Interlocked.Increment(ref ran);
                        scheduler.ScheduleAfter(0.01, () => Interlocked.Increment(ref ran), "後續");
                    }, "節點"), skipped);
                    scheduler.PlayAt(timeline, 0, 0);
                    scheduler.ScheduleAfter(0.1, marker.Set, "結束標記");
                    scheduler.Start();
                    Assert.True(marker.Wait(2000));
                }
            }
            finally
            {
                SegmentGate.IsSkipped = previous;
            }
            Assert.Equal(0, ran);
        }

        [Fact]
        public void OwnerOf_ReturnsInnermostSegment()
        {
            var parent = Streams("P1完整");
            var child = Streams("P11", parent: parent);
            var inner = SegmentGate.Wrap(new SimTimeline().At(0, () => { }, "子節點"), child);
            var outer = SegmentGate.Wrap(new SimTimeline().At(0, inner).At(1, () => { }, "父節點"), parent);
            var nodes = outer.Snapshot();
            Assert.Same(child, SegmentGate.OwnerOf(nodes[0]));
            Assert.Same(parent, SegmentGate.OwnerOf(nodes[1]));
            Assert.Null(SegmentGate.OwnerOf(new SimTimeline().At(0, () => { }, "根").Snapshot()[0]));
        }
    }
}
