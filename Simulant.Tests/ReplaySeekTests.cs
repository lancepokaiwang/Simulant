using Simulant.SimReplay;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>重播跳轉的起點計畫（繁中服分支新增）。段落零點取自 20261215-152611 那份 P1 完整的紀錄。</summary>
    public class ReplaySeekTests
    {
        private const string Root = "P1完整", P10 = "P10", P11 = "P11", P12b = "P12b", P13 = "P13";

        private static void Segment(SimReplayRecord record, string key, double origin, string parent)
        {
            record.Segments.Add(new SegmentEntry { SegmentKey = key, Occurrence = 0, ParentKey = parent, ParentOccurrence = parent == null ? -1 : 0 });
            record.Anchors.Add(new AnchorEntry { T = 3.6, SegmentKey = key, Occurrence = 0, Origin = origin });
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

        private static SimReplayRecord P1Record(bool withSegments = true)
        {
            var record = new SimReplayRecord();
            Segment(record, Root, 14.6224, null);
            Segment(record, P10, 22.0524, Root);
            Segment(record, P11, 45.7324, Root);
            Segment(record, P12b, 63.5224, Root);
            Segment(record, P13, 107.6724, Root);
            Judgement(record, 64.0519, "分身直線", withSegments ? P11 : null);
            Judgement(record, 64.866, "四人分攤", withSegments ? P11 : null);
            Judgement(record, 71.1617, "第一發扇形引導", withSegments ? P12b : null);
            record.End = new EndEntry { T = 173.9272, Result = "completed" };
            return record;
        }

        private static ReplayStartPlan Plan(SimReplayRecord record, double target, double pauseLead = 0)
            => ReplaySeek.PlanFor(record, ReplaySegments.Build(record, key => true), target, pauseLead);

        // 2026-12-23 實測：「P1 完整」從 P1-1 接續，紀錄 40.8 秒還原、42.2 秒首領跳回場中、44.87 秒段落開始；首領停在 (100, 97)。
        [Theory]
        [InlineData(true, 44.87, 43.2, 3.03, true)]    // 準備時間內，上層的跳躍沒有執行：照紀錄放
        [InlineData(true, 44.87, 43.2, 0.5, false)]    // 差一點點不動，免得抖動
        [InlineData(true, 44.87, 44.87, 3.03, false)]  // 段落開始後由機制自己決定，差異照常回報
        [InlineData(false, 44.87, 43.2, 3.03, false)]  // 單獨的段落預設沒有略過上層
        [InlineData(true, null, 43.2, 3.03, false)]    // 從頭播
        public void Boss_follows_the_record_only_during_the_lead_in(bool rootSeek, double? origin, double t, float distance, bool expected)
            => Assert.Equal(expected, ReplaySeek.InLeadIn(rootSeek, origin, t) && distance > ReplaySeek.LeadInDistance);

        [Fact]
        public void PlanFor_TargetInsideOverlapTail_StartsAtEarlierSegment()
        {
            var plan = Plan(P1Record(), 64.0);
            Assert.Equal(P11, plan.Start.Key);
            Assert.Null(plan.PauseAt);
        }

        // 設計第 1 節：被略過的段落最後一個判定要在起點的零點以前。樂園絕技（P11）最後在 64.87 判定，
        // 光輪召喚（63.52）開始時會切掉它，所以光輪召喚範圍內的點都從樂園絕技開始。
        [Fact]
        public void PlanFor_SkippedSegmentJudgesAfterOrigin_StartsAtEarlierSegment()
        {
            var plan = Plan(P1Record(), 70);
            Assert.Equal(P11, plan.Start.Key);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void PlanFor_SkippedSegmentsDoneBeforeOrigin_StartsAtLaterSegment()
        {
            var plan = Plan(P1Record(), 110);
            Assert.Equal(P13, plan.Start.Key);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void PlanFor_LegacyRecord_UsesFiveSecondLead()
        {
            Assert.Equal(P11, Plan(P1Record(withSegments: false), 64.0).Start.Key);
            Assert.Equal(P12b, Plan(P1Record(withSegments: false), 69).Start.Key);
        }

        // 舊紀錄選段落（目標點就是段落零點）：從這一段開始、不暫停，不套用 5 秒規則。
        [Fact]
        public void PlanFor_LegacyRecord_SegmentOrigin_NoPause()
        {
            var plan = Plan(P1Record(withSegments: false), 45.7324);
            Assert.Equal(P11, plan.Start.Key);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void PlanFor_ChapterTarget_StartsBeforeLeadAndDoesNotPause()
        {
            var plan = Plan(P1Record(), 64.866, ReplaySeek.ChapterPauseLead);
            Assert.Equal(P11, plan.Start.Key);
            Assert.Null(plan.PauseAt);
            Assert.Equal(64.866, plan.Target);
        }

        [Fact]
        public void PlanFor_SegmentOrigin_NoPause()
        {
            var plan = Plan(P1Record(), 45.7324);
            Assert.Equal(P11, plan.Start.Key);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void PlanFor_ClampsTarget()
        {
            Assert.Equal(0, Plan(P1Record(), -3).Target);
            Assert.Equal(173.9272, Plan(P1Record(), 9999).Target);
        }

        [Fact]
        public void PlanFor_FromStartAtZero_NoPause()
        {
            var plan = Plan(P1Record(), 0);
            Assert.Null(plan.Start);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void PlanFor_NoEntryPoints_StartsFromBeginning()
        {
            var record = new SimReplayRecord();
            Segment(record, Root, 3, null);
            record.End = new EndEntry { T = 100, Result = "completed" };
            var plan = Plan(record, 40);
            Assert.Null(plan.Start);
            Assert.Null(plan.PauseAt);
        }

        [Fact]
        public void Skipped_IncludesEarlierSiblingsAndDescendants()
        {
            var record = P1Record();
            record.Segments.Add(new SegmentEntry { SegmentKey = "P10a", ParentKey = P10, ParentOccurrence = 0 });
            record.Anchors.Add(new AnchorEntry { SegmentKey = "P10a", Origin = 30 });
            var segments = ReplaySegments.Build(record, key => true);
            var skipped = ReplaySeek.Skipped(segments, segments.Single(s => s.Key == P12b));
            Assert.Contains((P10, 0), skipped);
            Assert.Contains(("P10a", 0), skipped);
            Assert.Contains((P11, 0), skipped);
            Assert.DoesNotContain((Root, 0), skipped);
            Assert.DoesNotContain((P12b, 0), skipped);
            Assert.DoesNotContain((P13, 0), skipped);
        }

        [Fact]
        public void Ancestors_ContainsRoot()
        {
            var segments = ReplaySegments.Build(P1Record(), key => true);
            var ancestors = ReplaySeek.Ancestors(segments, segments.Single(s => s.Key == P11));
            Assert.Equal(new[] { (Root, 0) }, ancestors.ToArray());
        }
    
        [Fact]
        public void Excluded_NewRecord_SkippedSegmentJudgements()
        {
            var record = P1Record();
            var segments = ReplaySegments.Build(record, key => true);
            var excluded = ReplaySeek.ExcludedJudgements(record, segments, segments.Single(s => s.Key == P12b));
            Assert.True(excluded(record.Judgements[0]));
            Assert.False(excluded(record.Judgements[2]));
        }

        [Fact]
        public void Excluded_LegacyRecord_WindowAfterStart()
        {
            var record = P1Record(withSegments: false);
            var segments = ReplaySegments.Build(record, key => true);
            var excluded = ReplaySeek.ExcludedJudgements(record, segments, segments.Single(s => s.Key == P12b));
            Assert.True(excluded(record.Judgements[0]));
            Assert.False(excluded(record.Judgements[2]));
        }

        [Fact]
        public void Excluded_FromStart_Nothing()
        {
            var record = P1Record();
            var excluded = ReplaySeek.ExcludedJudgements(record, ReplaySegments.Build(record, key => true), null);
            Assert.False(excluded(record.Judgements[0]));
        }

        [Fact]
        public void StateAt_TakesLastChangeBeforeCut()
        {
            var changes = new[] { (10.0, "轉向"), (20.0, "不跟隨"), (30.0, "轉向") };
            Assert.Equal("不跟隨", ReplaySeek.StateAt(25, "初始", changes));
        }

        [Fact]
        public void StateAt_ChangeAtCutIsNotApplied()
            => Assert.Equal("轉向", ReplaySeek.StateAt(20, "初始", new[] { (10.0, "轉向"), (20.0, "不跟隨") }));

        [Fact]
        public void StateAt_NoChangeBeforeCut_ReturnsInitial()
            => Assert.Equal("初始", ReplaySeek.StateAt(5, "初始", new[] { (10.0, "轉向") }));

        [Fact]
        public void StateAt_SameTime_LaterInListWins()
            => Assert.Equal("可拉動", ReplaySeek.StateAt(50, "初始", new[] { (40.0, "轉向"), (40.0, "可拉動") }));
}
}
