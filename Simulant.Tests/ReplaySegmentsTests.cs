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

        // 最終審查 I-2：從段落開始時，單獨的預設自己演完就停（規格第 5 節），不要播到下一段的零點。
        [Fact]
        public void Segment_replay_stops_shortly_after_the_standalone_preset_completes()
        {
            var record = FullRun();
            var round = ReplaySegments.Build(record, key => true).Single(s => s.Key == "P5-1" && s.Occurrence == 0);
            Assert.Equal(332, ReplaySegments.StopAt(record, round, completedAt: 330));
            Assert.Equal(400, ReplaySegments.StopAt(record, round, completedAt: null));
            Assert.Equal(400, ReplaySegments.StopAt(record, round, completedAt: 399));
        }

        [Fact]
        public void Whole_run_replay_does_not_stop_at_completion()
            => Assert.Equal(502, ReplaySegments.StopAt(FullRun(), null, completedAt: 330));

        [Fact]
        public void Segment_comparison_ends_where_the_standalone_preset_completed()
        {
            var round = ReplaySegments.Build(FullRun(), key => true).Single(s => s.Key == "P5-1" && s.Occurrence == 0);
            Assert.Equal(330, ReplaySegments.ComparisonEnd(332, round, completedAt: 330));
            Assert.Equal(350, ReplaySegments.ComparisonEnd(350, round, completedAt: null));
            Assert.Equal(400, ReplaySegments.ComparisonEnd(450, round, completedAt: null));
            Assert.Equal(450, ReplaySegments.ComparisonEnd(450, null, completedAt: 330));
        }

        // 最終審查 I-3：依輸出扣血等由最上層決定的選項，從段落開始時要照紀錄最上層預設的值。
        [Fact]
        public void Root_option_value_comes_from_the_recorded_top_preset()
        {
            var record = new SimReplayRecord();
            record.Header["preset"] = "Ns.FullRun";
            record.OptionValues.Add(new OptionValueEntry { SegmentKey = "Ns.P1Full", Occurrence = 0, Property = "DamageMode", Value = "False" });
            record.OptionValues.Add(new OptionValueEntry { SegmentKey = "Ns.FullRun", Occurrence = 0, Property = "DamageMode", Value = "True" });
            Assert.True(record.TryGetRootOptionValue("DamageMode", out var value));
            Assert.Equal("True", value);
            Assert.False(record.TryGetRootOptionValue("Damage", out _));
        }

        [Fact]
        public void Root_option_is_unknown_without_a_preset_header()
        {
            var record = new SimReplayRecord();
            record.OptionValues.Add(new OptionValueEntry { SegmentKey = "Ns.FullRun", Occurrence = 0, Property = "DamageMode", Value = "True" });
            Assert.False(record.TryGetRootOptionValue("DamageMode", out _));
        }

        // 最終審查 I-1：外掛自己關掉浮動視窗時，視窗的「停止」不能再停掉剛開始的模擬。
        [Fact]
        public void Window_link_runs_the_action_while_attached()
        {
            var link = new ReplayWindowLink();
            var calls = 0;
            link.Guard(() => calls++)();
            Assert.Equal(1, calls);
        }

        [Fact]
        public void Window_link_drops_the_action_after_detach()
        {
            var link = new ReplayWindowLink();
            var calls = 0;
            var stop = link.Guard(() => calls++);
            link.Detach();
            stop();
            Assert.Equal(0, calls);
            Assert.True(link.IsDetached);
        }
    
        // 繁中服分支（重播跳轉）：最上層接續時一律播到紀錄結尾。
        [Fact]
        public void StopAt_ToRecordEnd_IgnoresSegmentEnd()
        {
            var record = FullRun();
            var p1 = ReplaySegments.Build(record, key => true).Single(s => s.Key == "P1");
            Assert.Equal(502, ReplaySegments.StopAt(record, p1, completedAt: 50, toRecordEnd: true));
            Assert.Equal(450, ReplaySegments.ComparisonEnd(450, p1, completedAt: 50, toRecordEnd: true));
        }

        // 極 永恆黑暗殲滅戰依輸出扣血：小怪打完（紀錄第 300 秒）後，流程與後面的段落零點平移 25 秒，各多一個錨點。
        private static SimReplayRecord ShiftedRecord()
        {
            var record = new SimReplayRecord();
            record.Segments.Add(new SegmentEntry { SegmentKey = "Seq", Occurrence = 0, ParentOccurrence = -1 });
            record.Segments.Add(new SegmentEntry { SegmentKey = "Before", Occurrence = 0, ParentKey = "Seq", ParentOccurrence = 0 });
            record.Segments.Add(new SegmentEntry { SegmentKey = "After", Occurrence = 0, ParentKey = "Seq", ParentOccurrence = 0 });
            record.Anchors.Add(new AnchorEntry { T = 3.6, SegmentKey = "Seq", Occurrence = 0, Origin = 14.6 });
            record.Anchors.Add(new AnchorEntry { T = 3.6, SegmentKey = "Before", Occurrence = 0, Origin = 100 });
            record.Anchors.Add(new AnchorEntry { T = 3.6, SegmentKey = "After", Occurrence = 0, Origin = 300 });
            record.Anchors.Add(new AnchorEntry { T = 300, SegmentKey = "Seq", Occurrence = 0, Origin = 39.6 });
            record.Anchors.Add(new AnchorEntry { T = 300, SegmentKey = "After", Occurrence = 0, Origin = 325 });
            return record;
        }

        [Fact]
        public void Build_ReanchoredSegment_UsesAnchorSetBeforeItStarts()
        {
            var segments = ReplaySegments.Build(ShiftedRecord(), key => true);
            Assert.Equal(325, segments.Single(s => s.Key == "After").RecordedOrigin, 6);
            Assert.Equal(14.6, segments.Single(s => s.Key == "Seq").RecordedOrigin, 6);
            Assert.Equal(100, segments.Single(s => s.Key == "Before").RecordedOrigin, 6);
        }

        [Fact]
        public void UsesLastAnchors_OnlyWhenStartWasReanchored()
        {
            var record = ShiftedRecord();
            var segments = ReplaySegments.Build(record, key => true);
            Assert.True(ReplaySegments.UsesLastAnchors(record, segments.Single(s => s.Key == "After")));
            Assert.False(ReplaySegments.UsesLastAnchors(record, segments.Single(s => s.Key == "Before")));
            Assert.False(ReplaySegments.UsesLastAnchors(record, null));
        }

        [Fact]
        public void AnchorOrigin_FirstOrLast()
        {
            var record = ShiftedRecord();
            Assert.Equal(14.6, ReplaySegments.AnchorOrigin(record, "Seq", 0, last: false).Value, 6);
            Assert.Equal(39.6, ReplaySegments.AnchorOrigin(record, "Seq", 0, last: true).Value, 6);
            Assert.Null(ReplaySegments.AnchorOrigin(record, "Missing", 0, last: true));
        }
}
}
