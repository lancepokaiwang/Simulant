using Simulant.Simulation;
using Simulant.Simulation.Timeline;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>最上層預設接續時的時間軸過濾（繁中服分支新增，重播跳轉）。</summary>
    public class ReplaySeekFilterTests
    {
        private static readonly SegmentStreams Root = new SegmentStreams("P1完整", 0, null, null);
        private static readonly SegmentStreams P10 = new SegmentStreams("P10", 0, null, null, parent: Root);
        private static readonly SegmentStreams P11 = new SegmentStreams("P11", 0, null, null, parent: Root);
        private static readonly SegmentStreams P12b = new SegmentStreams("P12b", 0, null, null, parent: Root);

        // 父時間軸：根節點 0、20、40；P10 在 7（開場 6.5）；P11 在 31（開場 27，尾巴 50）；P12b 在 49。
        private static SimTimeline Timeline()
        {
            var timeline = new SimTimeline()
                .At(0, () => { }, "根 0")
                .At(20, () => { }, "根 20")
                .At(40, () => { }, "根 40");
            timeline.At(6.5, SegmentGate.Wrap(new SimTimeline().At(0, () => { }, "P10 開場").At(10, () => { }, "P10 結算"), P10));
            timeline.At(27, SegmentGate.Wrap(new SimTimeline().At(0, () => { }, "P11 開場").At(23, () => { }, "P11 尾巴"), P11));
            timeline.At(49, SegmentGate.Wrap(new SimTimeline().At(0, () => { }, "P12b 開場"), P12b));
            return timeline;
        }

        // 從 P11 開始：P10 被略過，根是祖先。
        private static string[] FilterFromP11(double cut)
            => SegmentGate.FilterForReplaySeek(Timeline(), cut, segment => segment == P10, owner => owner != null && owner != Root)
                .Snapshot().Select(node => node.Name).ToArray();

        [Fact]
        public void Filter_DropsRootNodesBeforeCut()
        {
            var names = FilterFromP11(31);
            Assert.DoesNotContain("根 0", names);
            Assert.DoesNotContain("根 20", names);
            Assert.Contains("根 40", names);
        }

        [Fact]
        public void Filter_KeepsStartSegmentPrelude()
            => Assert.Contains("P11 開場", FilterFromP11(31));

        [Fact]
        public void Filter_DropsSkippedSegmentTail()
        {
            var names = FilterFromP11(31);
            Assert.DoesNotContain("P10 開場", names);
            Assert.DoesNotContain("P10 結算", names);
        }

        // 整場串接把整個 P1 包在 Guard 裡（FullRun）：過濾仍要看得到裡面的段落。
        [Fact]
        public void Filter_KeepsStartSegmentPreludeInsideGuard()
        {
            var names = SegmentGate.FilterForReplaySeek(SegmentGate.Guard(Timeline(), () => true), 31,
                    segment => segment == P10, owner => owner != null && owner != Root)
                .Snapshot().Select(node => node.Name).ToArray();
            Assert.Contains("P11 開場", names);
            Assert.DoesNotContain("P10 開場", names);
        }

        [Fact]
        public void Guard_StopsNodesWhenInactive()
        {
            var ran = 0;
            var active = true;
            var guarded = SegmentGate.Guard(SegmentGate.Wrap(new SimTimeline().At(0, () => ran++, "x"), P11), () => active);
            var action = guarded.Snapshot().Single().Action;
            action();
            active = false;
            action();
            Assert.Equal(1, ran);
        }

        [Fact]
        public void Filter_KeepsLaterSegments()
        {
            var names = FilterFromP11(31);
            Assert.Contains("P11 尾巴", names);
            Assert.Contains("P12b 開場", names);
        }

        [Fact]
        public void Filter_KeepsNodeTimes()
        {
            var node = SegmentGate.FilterForReplaySeek(Timeline(), 31, segment => segment == P10, owner => owner != null && owner != Root)
                .Snapshot().Single(n => n.Name == "P11 尾巴");
            Assert.Equal(50, node.Seconds, 6);
        }

        [Fact]
        public void Filter_UnchangedWhenCutIsZero()
        {
            var original = Timeline().Snapshot();
            var filtered = SegmentGate.FilterForReplaySeek(Timeline(), 0, null, owner => false).Snapshot();
            Assert.Equal(original.Select(n => (n.Name, n.Seconds)), filtered.Select(n => (n.Name, n.Seconds)));
        }
    }
}
