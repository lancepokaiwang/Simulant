using Simulant.SimReplay;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class ReplaySegmentsTests
    {
        private static void Segment(SimReplayRecord record, string key, int occ, double origin, string parent = null, int parentOcc = -1)
        {
            record.Segments.Add(new SegmentEntry { SegmentKey = key, Occurrence = occ, Seed = occ + 7, ParentKey = parent, ParentOccurrence = parentOcc });
            record.Anchors.Add(new AnchorEntry { T = origin, SegmentKey = key, Occurrence = occ, Origin = origin });
        }

        private static SimReplayRecord FullRun()
        {
            var record = new SimReplayRecord();
            Segment(record, "Full", 0, 0);
            Segment(record, "P1", 0, 1, "Full", 0);
            Segment(record, "P1a", 0, 5, "P1", 0);
            Segment(record, "P2", 0, 100, "Full", 0);
            Segment(record, "P5", 0, 300, "Full", 0);
            Segment(record, "P5-1", 0, 310, "P5", 0);
            Segment(record, "P5-1", 1, 400, "P5", 0);
            record.End = new EndEntry { T = 500, Result = "completed" };
            return record;
        }

        [Fact]
        public void Segments_end_at_the_next_segment_that_is_not_their_descendant()
        {
            var segments = ReplaySegments.Build(FullRun(), key => true);
            var p1 = segments.Single(s => s.Key == "P1");
            Assert.Equal(100, p1.RecordedEnd);
            Assert.Equal(1, p1.RecordedOrigin);
            Assert.Equal(100, segments.Single(s => s.Key == "P1a").RecordedEnd);
            Assert.Equal(400, segments.Single(s => s.Key == "P5-1" && s.Occurrence == 0).RecordedEnd);
            Assert.Equal(500, segments.Single(s => s.Key == "P5-1" && s.Occurrence == 1).RecordedEnd);
            Assert.Equal(500, segments.Single(s => s.Key == "Full").RecordedEnd);
        }

        [Fact]
        public void Segments_are_ordered_by_origin_and_keep_seed_and_parent()
        {
            var segments = ReplaySegments.Build(FullRun(), key => true);
            Assert.Equal(new[] { "Full", "P1", "P1a", "P2", "P5", "P5-1", "P5-1" }, segments.Select(s => s.Key).ToArray());
            var round = segments.Single(s => s.Key == "P5-1" && s.Occurrence == 1);
            Assert.Equal(8, round.Seed);
            Assert.Equal("P5", round.ParentKey);
        }

        [Fact]
        public void Natural_end_waits_a_little_for_the_replay_to_end_itself()
        {
            var record = FullRun();
            Assert.Equal(502, ReplaySegments.StopAt(record, null));
            record.End = new EndEntry { T = 450, Result = "failed" };
            Assert.Equal(452, ReplaySegments.StopAt(record, null));
        }

        [Fact]
        public void Stopped_recording_ends_where_it_was_stopped()
        {
            var record = FullRun();
            record.End = new EndEntry { T = 450, Result = "stopped" };
            Assert.Equal(450, ReplaySegments.StopAt(record, null));
        }

        [Fact]
        public void Segment_that_ends_before_the_recording_stops_at_its_end()
        {
            var record = FullRun();
            var segments = ReplaySegments.Build(record, key => true);
            Assert.Equal(100, ReplaySegments.StopAt(record, segments.Single(s => s.Key == "P1")));
            // 最後一段和整個紀錄同時結束：照自然結束等一下。
            Assert.Equal(502, ReplaySegments.StopAt(record, segments.Single(s => s.Key == "P5-1" && s.Occurrence == 1)));
        }

        [Fact]
        public void Recording_without_end_stops_at_the_last_party_frame()
        {
            var record = FullRun();
            record.End = null;
            record.Party.Add(new PartyFrame { T = 321.5, Members = new ActorSample[0] });
            Assert.Equal(321.5, ReplaySegments.StopAt(record, null));
        }

        [Fact]
        public void Entry_points_need_a_standalone_preset_and_a_parent()
        {
            var segments = ReplaySegments.Build(FullRun(), key => key != "P1a");
            Assert.False(segments.Single(s => s.Key == "Full").IsEntryPoint);
            Assert.False(segments.Single(s => s.Key == "P1a").IsEntryPoint);
            Assert.True(segments.Single(s => s.Key == "P2").IsEntryPoint);
        }

        [Fact]
        public void Missing_end_uses_the_last_party_frame()
        {
            var record = FullRun();
            record.End = null;
            record.Party.Add(new PartyFrame { T = 420, Members = new ActorSample[0] });
            var segments = ReplaySegments.Build(record, key => true);
            Assert.Equal(420, segments.Single(s => s.Key == "P5-1" && s.Occurrence == 1).RecordedEnd);
        }

        [Fact]
        public void Segment_without_anchor_is_left_out()
        {
            var record = FullRun();
            record.Segments.Add(new SegmentEntry { SegmentKey = "Lonely", Occurrence = 0, ParentKey = "Full", ParentOccurrence = 0 });
            Assert.DoesNotContain(ReplaySegments.Build(record, key => true), s => s.Key == "Lonely");
        }

        [Fact]
        public void Empty_record_has_no_segments()
            => Assert.Empty(ReplaySegments.Build(new SimReplayRecord(), key => true));
    }
}
