using Simulant.Simulation;
using System;
using System.Collections.Generic;
using Xunit;

namespace Simulant.Tests
{
    public class SegmentRandomTests
    {
        private const string FullRunKey = "Simulant.Content.U7a.Presets.全程";

        [Fact]
        public void Derive_is_pinned()
        {
            Assert.Equal(577911453, SegmentSeeds.Derive(1366135771, FullRunKey, 0, SegmentSeeds.ExerciseStream));
            Assert.Equal(1380318092, SegmentSeeds.Derive(1366135771, FullRunKey, 0, SegmentSeeds.OpeningStream));
            Assert.Equal(1158732668, SegmentSeeds.Derive(1366135771, FullRunKey, 1, SegmentSeeds.ExerciseStream));
        }

        [Fact]
        public void Derive_is_never_negative()
        {
            foreach (var seed in new[] { 0, 1, 12345, int.MaxValue })
                foreach (var key in new[] { string.Empty, "A", FullRunKey, null })
                    for (var occurrence = 0; occurrence < 4; occurrence++)
                        for (var stream = 0; stream < 2; stream++)
                            Assert.True(SegmentSeeds.Derive(seed, key, occurrence, stream) >= 0);
        }

        [Fact]
        public void TracingRandom_returns_the_same_values_as_Random()
        {
            var traced = new TracingRandom(20261213);
            var plain = new Random(20261213);

            Assert.Equal(plain.Next(), traced.Next());
            Assert.Equal(plain.Next(10), traced.Next(10));
            Assert.Equal(plain.Next(-5, 5), traced.Next(-5, 5));
            Assert.Equal(plain.NextDouble(), traced.NextDouble());
            var expected = new byte[3];
            var actual = new byte[3];
            plain.NextBytes(expected);
            traced.NextBytes(actual);
            Assert.Equal(expected, actual);
            Assert.Equal(5, traced.Draws);
            Assert.Equal(20261213, traced.Seed);
        }

        [Fact]
        public void TracingRandom_digest_depends_on_the_draw_sequence()
        {
            TracingRandom Run(Action<Random> draws)
            {
                var random = new TracingRandom(7);
                draws(random);
                return random;
            }

            var a = Run(r => { r.Next(8); r.NextDouble(); });
            var b = Run(r => { r.Next(8); r.NextDouble(); });
            var more = Run(r => { r.Next(8); r.NextDouble(); r.Next(); });
            var other = Run(r => { r.NextDouble(); r.Next(8); });

            Assert.Equal(a.Digest, b.Digest);
            Assert.Equal(a.Draws, b.Draws);
            Assert.NotEqual(a.Digest, more.Digest);
            Assert.NotEqual(a.Digest, other.Digest);
        }

        [Fact]
        public void Issue_counts_occurrences_per_key()
        {
            var source = new SegmentRandomSource(42);
            Assert.Equal(0, source.Issue(new object(), "A").Occurrence);
            Assert.Equal(1, source.Issue(new object(), "A").Occurrence);
            Assert.Equal(0, source.Issue(new object(), "B").Occurrence);
            Assert.Equal(3, source.Issued.Count);
            Assert.Equal("B", source.Issued[2].Key);
        }

        [Fact]
        public void Issued_streams_remember_their_owner()
        {
            var source = new SegmentRandomSource(1);
            var first = new object();
            var second = new object();
            source.Issue(first, "A");
            source.Issue(second, "A");
            Assert.Same(first, source.Issued[0].Owner);
            Assert.Same(second, source.Issued[1].Owner);
        }

        [Fact]
        public void Issued_streams_remember_their_parent()
        {
            var source = new SegmentRandomSource(1);
            var root = source.Issue(new object(), "Root");
            var child = source.Issue(new object(), "Child", root);
            Assert.Null(root.Parent);
            Assert.Same(root, child.Parent);
        }

        [Fact]
        public void First_occurrence_can_start_later()
        {
            var full = new SegmentRandomSource(77);
            full.Issue(new object(), "P51");
            full.Issue(new object(), "P51");
            var third = full.Issue(new object(), "P51");

            var entry = new SegmentRandomSource(77, new Dictionary<string, int> { ["P51"] = 2 });
            var first = entry.Issue(new object(), "P51");
            Assert.Equal(2, first.Occurrence);
            Assert.Equal(third.Exercise.Seed, first.Exercise.Seed);
            Assert.Equal(third.Opening.Next(), first.Opening.Next());
            Assert.Equal(3, entry.Issue(new object(), "P51").Occurrence);
        }

        [Fact]
        public void Other_keys_still_start_at_zero()
        {
            var entry = new SegmentRandomSource(77, new Dictionary<string, int> { ["P51"] = 2 });
            Assert.Equal(0, entry.Issue(new object(), "P52").Occurrence);
        }

        [Fact]
        public void Issue_returns_the_same_streams_for_the_same_owner()
        {
            var source = new SegmentRandomSource(42);
            var owner = new object();
            Assert.Same(source.Issue(owner, "A"), source.Issue(owner, "A"));
            Assert.Single(source.Issued);
            Assert.Equal(0, source.Issue(new object(), "B").Occurrence);
            Assert.Equal(1, source.Issue(new object(), "A").Occurrence);
        }

        [Fact]
        public void Streams_use_the_derived_seeds()
        {
            var source = new SegmentRandomSource(42);
            var streams = source.Issue(new object(), "A");

            Assert.Equal(42, source.SessionSeed);
            Assert.Equal(SegmentSeeds.Derive(42, "A", 0, SegmentSeeds.ExerciseStream), streams.Exercise.Seed);
            Assert.Equal(new Random(SegmentSeeds.Derive(42, "A", 0, SegmentSeeds.OpeningStream)).Next(), streams.Opening.Next());
        }
    }
}
