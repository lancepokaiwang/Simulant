using Simulant.SimReplay;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>重播下拉選單的段落與小機制兩層清單（繁中服分支新增，重播跳轉）。</summary>
    public class ReplayChaptersTests
    {
        private const string Root = "P1完整", P11 = "P11", P12b = "P12b";

        private static void Segment(SimReplayRecord record, string key, double origin, string parent)
        {
            record.Segments.Add(new SegmentEntry { SegmentKey = key, ParentKey = parent, ParentOccurrence = parent == null ? -1 : 0 });
            record.Anchors.Add(new AnchorEntry { SegmentKey = key, Origin = origin });
        }

        private static void Judgement(SimReplayRecord record, double t, string name, string segment)
            => record.Judgements.Add(new JudgementEvent
            {
                T = t,
                Name = name,
                Outcome = "ok",
                Slots = new int[0],
                SegmentKey = segment,
                SegmentOccurrence = segment == null ? -1 : 0
            });

        private static SimReplayRecord Record(bool withSegments = true)
        {
            var record = new SimReplayRecord();
            Segment(record, Root, 14.6224, null);
            Segment(record, P11, 45.7324, Root);
            Segment(record, P12b, 63.5224, Root);
            Judgement(record, 30, "絕命戰士普攻", null);
            Judgement(record, 64.0519, "分身直線", withSegments ? P11 : null);
            Judgement(record, 64.0519, "分身直線", withSegments ? P11 : null);
            Judgement(record, 64.866, "四人分攤", withSegments ? P11 : null);
            for (var i = 0; i < 8; i++)
                Judgement(record, 71.1617 + i * 0.0001, "第一發扇形引導", withSegments ? P12b : null);
            Judgement(record, 89.6651, "光輪", withSegments ? P12b : null);
            Judgement(record, 99.6651, "光輪", withSegments ? P12b : null);
            record.End = new EndEntry { T = 173.9, Result = "completed" };
            return record;
        }

        private static ReplayChapter[] Build(SimReplayRecord record)
            => ReplayChapters.Build(record, ReplaySegments.Build(record, key => true), segment => segment.Key).ToArray();

        private static string[] MechanicsUnder(ReplayChapter[] chapters, string key)
            => chapters.SkipWhile(c => c.IsMechanic || c.Segment?.Key != key).Skip(1).TakeWhile(c => c.IsMechanic).Select(c => c.Label).ToArray();

        [Fact]
        public void Build_GroupsJudgementsUnderOwningSegment()
        {
            var chapters = Build(Record());
            Assert.Equal(new[] { "分身直線（01:04）", "四人分攤（01:04）" }, MechanicsUnder(chapters, P11));
            Assert.Equal("第一發扇形引導（01:11）", MechanicsUnder(chapters, P12b)[0]);
            var stack = chapters.Single(c => c.Name == "四人分攤");
            Assert.Equal(1, stack.Depth);
            Assert.Equal(P11, stack.Segment.Key);
            Assert.Equal(64.866, stack.Target);
        }

        [Fact]
        public void Build_MergesSameNameWithinHalfSecond()
        {
            Assert.Single(Build(Record()), c => c.Name == "第一發扇形引導");
        }

        [Fact]
        public void Build_RepeatedNameGetsOrdinal()
        {
            var names = MechanicsUnder(Build(Record()), P12b);
            Assert.Contains("光輪（01:29）", names);
            Assert.Contains("光輪 第 2 次（01:39）", names);
        }

        [Fact]
        public void Build_LegacyRecord_UsesFiveSecondRule()
        {
            var chapters = Build(Record(withSegments: false));
            Assert.Equal(new[] { "分身直線（01:04）", "四人分攤（01:04）" }, MechanicsUnder(chapters, P11));
        }

        [Fact]
        public void Build_FirstItemIsFromStart()
        {
            var chapters = Build(Record());
            Assert.Equal("從頭", chapters[0].Label);
            Assert.Equal(0, chapters[0].Target);
            Assert.Equal(0, chapters[0].Depth);
            Assert.Null(chapters[0].Segment);
            Assert.False(chapters[0].IsMechanic);
            Assert.Equal("絕命戰士普攻（00:30）", chapters[1].Label);
        }

        [Fact]
        public void Build_SegmentRowShowsNameAndOrigin()
        {
            var row = Build(Record()).Single(c => !c.IsMechanic && c.Segment?.Key == P11);
            Assert.Equal("P11（00:45）", row.Label);
            Assert.Equal(45.7324, row.Target);
            Assert.Equal(0, row.Depth);
        }
    }
}
