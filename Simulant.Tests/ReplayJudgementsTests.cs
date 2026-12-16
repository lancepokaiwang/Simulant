using Simulant.SimReplay;
using Xunit;

namespace Simulant.Tests
{
    public class ReplayJudgementsTests
    {
        private static JudgementEvent J(double t, string name, string outcome, params int[] slots)
            => new JudgementEvent { T = t, Name = name, Outcome = outcome, Slots = slots };

        [Fact]
        public void Same_outcome_and_slots_is_not_a_difference()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "ok", 0, 1, 2) });
            Assert.Null(judgements.Observe(10.2, "分攤", "ok", new[] { 2, 1, 0 }));
        }

        [Fact]
        public void Different_outcome_is_described()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "ok", 0) });
            var difference = judgements.Observe(10, "分攤", "fatal", new[] { 0 });
            Assert.Contains("分攤", difference);
            Assert.Contains("成功", difference);
            Assert.Contains("失敗", difference);
        }

        [Fact]
        public void Different_slots_are_described_with_roles()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "ok", 0, 2) });
            var difference = judgements.Observe(10, "分攤", "ok", new[] { 0 });
            Assert.Contains("H1", difference);
        }

        [Fact]
        public void Occurrences_are_matched_by_count()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "ok", 0), J(20, "分攤", "fatal", 0) });
            Assert.Null(judgements.Observe(10, "分攤", "ok", new[] { 0 }));
            Assert.Null(judgements.Observe(20, "分攤", "fatal", new[] { 0 }));
        }

        [Fact]
        public void Judgements_before_the_start_are_ignored()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "fatal", 0), J(200, "分攤", "ok", 0) }, fromTime: 100);
            Assert.Null(judgements.Observe(200, "分攤", "ok", new[] { 0 }));
        }

        [Fact]
        public void Extra_live_judgement_is_counted_not_reported()
        {
            var judgements = new ReplayJudgements(new JudgementEvent[0]);
            Assert.Null(judgements.Observe(5, "分攤", "ok", new[] { 0 }));
            Assert.Equal(1, judgements.ExtraCount);
        }

        [Fact]
        public void Recorded_judgements_that_never_happened_are_listed_until_a_time()
        {
            var judgements = new ReplayJudgements(new[] { J(10, "分攤", "ok", 0), J(20, "扇形", "ok", 1), J(90, "連線", "ok") });
            judgements.Observe(10, "分攤", "ok", new[] { 0 });
            var missing = judgements.Unmatched(50);
            Assert.Single(missing);
            Assert.Contains("扇形", missing[0]);
        }
    
        // 繁中服分支（重播跳轉）：被略過的段落的判定不參與比對。
        [Fact]
        public void Unmatched_IgnoresSkippedSegments()
        {
            var tail = J(64.05, "分身直線", "ok");
            tail.SegmentKey = "P11";
            tail.SegmentOccurrence = 0;
            var judgements = new ReplayJudgements(new[] { tail, J(71, "扇形", "ok") }, 63.5, 8, j => j.SegmentKey == "P11");
            Assert.Empty(judgements.Unmatched(65));
            Assert.Null(judgements.Observe(64.05, "分身直線", "warn", new int[0]));
            Assert.Equal(1, judgements.ExtraCount);
        }
}
}
