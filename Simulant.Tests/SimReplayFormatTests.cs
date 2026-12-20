using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    public class SimReplayFormatTests
    {
        [Fact]
        public void Escape_round_trips_tabs_newlines_and_backslashes()
        {
            const string text = "原因：站錯\n判定時站位：MT (1.00, 2.00)\t\\尾\r";
            var line = SimReplayFormat.Join("J", "12.5", text);
            Assert.DoesNotContain("\n", line);
            Assert.DoesNotContain("\r", line);
            Assert.Equal(new[] { "J", "12.5", text }, SimReplayFormat.Split(line));
        }

        [Fact]
        public void Null_fields_are_written_as_empty()
        {
            Assert.Equal(new[] { "H", "key", "" }, SimReplayFormat.Split(SimReplayFormat.Join("H", "key", null)));
        }

        [Fact]
        public void Numbers_use_invariant_culture()
        {
            var original = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                Assert.Equal("1.5", SimReplayFormat.Num(1.5));
                Assert.Equal("100.1235", SimReplayFormat.Num(100.12345));
                Assert.Equal("-3", SimReplayFormat.Num(-3.0));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }

        // 繁中服分支（重播跳轉）：判定記下所屬段落。
        [Fact]
        public void Judgement_WithSegment_RoundTrips()
        {
            const string key = "Simulant.Content.U7a.Presets.P11乐园绝技";
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Judgement(64.05, "分身直線", "ok", new int[0], key, 0));
            Assert.Equal(key, record.Judgements[0].SegmentKey);
            Assert.Equal(0, record.Judgements[0].SegmentOccurrence);
        }

        [Fact]
        public void Judgement_LegacyLine_HasNoSegment()
        {
            var record = ReadLines(SimReplayLines.Header(), "J\t64.05\t分身直線\tok\t");
            Assert.Null(record.Judgements[0].SegmentKey);
            Assert.Equal(-1, record.Judgements[0].SegmentOccurrence);
        }

        [Fact]
        public void Judgement_NullSegment_WritesLegacyColumns()
        {
            var line = SimReplayLines.Judgement(64.05, "分身直線", "ok", new[] { 1 }, null, -1);
            Assert.Equal(5, SimReplayFormat.Split(line).Length);
        }

        private static SimReplayRecord ReadLines(params string[] lines)
            => SimReplayReader.Read(new StringReader(string.Join("\r\n", lines)));

        private static ActorSample Sample(float x, uint hp, bool flag)
            => new ActorSample(x, x + 1, 0.5f, 3.1416f, hp, 200000, flag);

        [Fact]
        public void Every_line_kind_round_trips_through_the_reader()
        {
            var party = new ActorSample[8];
            for (var i = 0; i < 8; i++)
                party[i] = Sample(90 + i, (uint)(1000 * i), i != 3);

            var hits = new List<KeyValuePair<string, IReadOnlyList<EffectSample>>>
            {
                new KeyValuePair<string, IReadOnlyList<EffectSample>>("e4000ABCD", new[] { new EffectSample(3, 1, 2, 3, 4, 5, 12345), new EffectSample(14, 0, 0, 0, 0, 0, 82) }),
                new KeyValuePair<string, IReadOnlyList<EffectSample>>("p1", new[] { new EffectSample(4, 0, 0, 0, 0, 0, 7000) })
            };

            var record = ReadLines(
                SimReplayLines.Header(),
                SimReplayLines.HeaderEntry("preset", "Simulant.Content.U7a.Presets.全程"),
                SimReplayLines.HeaderEntry("seed", "1366135771"),
                SimReplayLines.Option("Simulant.Content.U7a.Presets.全程", 0, "StrategyMode", "Tc", "Tc"),
                SimReplayLines.Segment("Simulant.Content.U7a.Presets.P13罪壤断", 1, 577911453),
                SimReplayLines.Anchor(12.3456, "Simulant.Content.U7a.Presets.P13罪壤断", 1, 20.5),
                SimReplayLines.Enemy(1.1, "e4000ABCD", 17819, 13554),
                SimReplayLines.Party(2.25, party),
                SimReplayLines.EnemySample(2.25, "e4000ABCD", Sample(100, 999, true)),
                SimReplayLines.Death(30.1, 3),
                SimReplayLines.Raise(45.2, 3),
                SimReplayLines.Status(5.5, true, 2941, "p0", "e4000ABCD", 30.25f, 2),
                SimReplayLines.Status(6, false, 2941, "p0", "-", 0, 0),
                SimReplayLines.Enmity(7, "e4000ABCD", new[] { "p1", "p0", "me" }),
                SimReplayLines.PlayerAction(8.125, 7533, "e4000ABCD", new Vector3(100.5f, 99.25f, 0), hits),
                SimReplayLines.LimitBreak(9, "p0", 3),
                SimReplayLines.Judgement(10, "第一發扇形引導", "fatal", new[] { 0, 4 }),
                SimReplayLines.Judgement(11, "空的判定", "skip", new int[0]),
                SimReplayLines.Digest("Simulant.Content.U7a.Presets.全程", 0, 123, 0xABCDEF0123456789UL),
                SimReplayLines.End(600.5, "failed", "全滅：全員陣亡。\n第二行"));

            Assert.Equal(1, record.Version);
            Assert.Equal("Simulant.Content.U7a.Presets.全程", record.Header["preset"]);
            Assert.Equal("1366135771", record.Header["seed"]);

            var option = Assert.Single(record.Options);
            Assert.Equal(("Simulant.Content.U7a.Presets.全程", 0, "StrategyMode", "Tc", "Tc"),
                (option.SegmentKey, option.Occurrence, option.Property, option.Raw, option.Resolved));

            var segment = Assert.Single(record.Segments);
            Assert.Equal(("Simulant.Content.U7a.Presets.P13罪壤断", 1, 577911453), (segment.SegmentKey, segment.Occurrence, segment.Seed));

            var anchor = Assert.Single(record.Anchors);
            Assert.Equal(12.3456, anchor.T, 4);
            Assert.Equal(20.5, anchor.Origin, 4);
            Assert.Equal(1, anchor.Occurrence);

            var enemy = Assert.Single(record.Enemies);
            Assert.Equal(("e4000ABCD", 17819u, 13554u), (enemy.Reference, enemy.BaseId, enemy.NameId));

            var frame = Assert.Single(record.Party);
            Assert.Equal(2.25, frame.T, 4);
            Assert.Equal(8, frame.Members.Length);
            for (var i = 0; i < 8; i++)
                AssertSample(party[i], frame.Members[i]);

            var enemyFrame = Assert.Single(record.EnemyFrames);
            Assert.Equal("e4000ABCD", enemyFrame.Reference);
            AssertSample(Sample(100, 999, true), enemyFrame.Sample);

            Assert.Equal(2, record.Lives.Count);
            Assert.True(record.Lives[0].Died);
            Assert.False(record.Lives[1].Died);
            Assert.Equal(3, record.Lives[1].Slot);

            Assert.Equal(2, record.Statuses.Count);
            var added = record.Statuses[0];
            Assert.True(added.Adding);
            Assert.Equal(((ushort)2941, "p0", "e4000ABCD", (ushort)2), (added.StatusId, added.Target, added.Source, added.Param));
            Assert.Equal(30.25f, added.Seconds, 4);
            Assert.False(record.Statuses[1].Adding);
            Assert.Equal("-", record.Statuses[1].Source);

            var enmity = Assert.Single(record.Enmity);
            Assert.Equal("e4000ABCD", enmity.Boss);
            Assert.Equal(new[] { "p1", "p0", "me" }, enmity.Order);

            var action = Assert.Single(record.Actions);
            Assert.Equal(7533u, action.ActionId);
            Assert.Equal("e4000ABCD", action.AnimationTarget);
            Assert.Equal(100.5f, action.Position.X, 4);
            Assert.Equal(99.25f, action.Position.Y, 4);
            Assert.Equal(2, action.Hits.Count);
            Assert.Equal("e4000ABCD", action.Hits[0].Key);
            Assert.Equal(new[] { new EffectSample(3, 1, 2, 3, 4, 5, 12345), new EffectSample(14, 0, 0, 0, 0, 0, 82) }, action.Hits[0].Value);
            Assert.Equal("p1", action.Hits[1].Key);
            Assert.Equal(new[] { new EffectSample(4, 0, 0, 0, 0, 0, 7000) }, action.Hits[1].Value);

            var limitBreak = Assert.Single(record.LimitBreaks);
            Assert.Equal(("p0", 3), (limitBreak.Reference, limitBreak.Level));

            Assert.Equal(2, record.Judgements.Count);
            Assert.Equal("第一發扇形引導", record.Judgements[0].Name);
            Assert.Equal("fatal", record.Judgements[0].Outcome);
            Assert.Equal(new[] { 0, 4 }, record.Judgements[0].Slots);
            Assert.Empty(record.Judgements[1].Slots);

            var digest = Assert.Single(record.Digests);
            Assert.Equal((123L, 0xABCDEF0123456789UL), (digest.Draws, digest.Digest));

            Assert.NotNull(record.End);
            Assert.Equal("failed", record.End.Result);
            Assert.Equal("全滅：全員陣亡。\n第二行", record.End.Reason);
            Assert.Equal(600.5, record.End.T, 4);
        }

        private static void AssertSample(ActorSample expected, ActorSample actual)
        {
            Assert.Equal(expected.X, actual.X, 4);
            Assert.Equal(expected.Y, actual.Y, 4);
            Assert.Equal(expected.Z, actual.Z, 4);
            Assert.Equal(expected.Heading, actual.Heading, 4);
            Assert.Equal(expected.Hp, actual.Hp);
            Assert.Equal(expected.MaxHp, actual.MaxHp);
            Assert.Equal(expected.Flag, actual.Flag);
        }

        [Fact]
        public void Missing_end_line_means_incomplete()
        {
            var record = ReadLines(SimReplayLines.Header(), SimReplayLines.HeaderEntry("seed", "1"));
            Assert.Null(record.End);
        }

        [Fact]
        public void A_leading_byte_order_mark_is_accepted()
        {
            var record = ReadLines("﻿" + SimReplayLines.Header(), SimReplayLines.End(1, "completed", ""));
            Assert.Equal("completed", record.End.Result);
        }

        [Fact]
        public void Wrong_magic_or_version_throws_with_line_number()
        {
            var version = Assert.Throws<FormatException>(() => ReadLines("SIMREC\t2"));
            Assert.Contains("第 1 行", version.Message);
            var magic = Assert.Throws<FormatException>(() => ReadLines("HELLO\t1"));
            Assert.Contains("第 1 行", magic.Message);
        }

        [Fact]
        public void Malformed_known_line_throws_with_line_number()
        {
            // 格式錯誤的行後面還有資料，代表不是寫到一半被截斷，而是檔案壞了。
            var error = Assert.Throws<FormatException>(() => ReadLines(SimReplayLines.Header(), "D\tnot-a-number\t3",
                SimReplayLines.End(2, "completed", "")));
            Assert.Contains("第 2 行", error.Message);
        }

        [Fact]
        public void A_cut_off_last_line_without_END_is_ignored()
        {
            var record = ReadLines(SimReplayLines.Header(), SimReplayLines.Death(1, 2), "P\t1.5\t100,1");
            Assert.True(record.Truncated);
            Assert.Single(record.Lives);
            Assert.Empty(record.Party);
            Assert.Null(record.End);
        }

        [Fact]
        public void A_complete_file_is_not_marked_truncated()
            => Assert.False(ReadLines(SimReplayLines.Header(), SimReplayLines.End(2, "completed", "")).Truncated);

        [Fact]
        public void A_malformed_line_after_END_still_throws()
        {
            var error = Assert.Throws<FormatException>(() => ReadLines(SimReplayLines.Header(),
                SimReplayLines.End(2, "completed", ""), "D\tnot-a-number\t3"));
            Assert.Contains("第 3 行", error.Message);
        }

        [Fact]
        public void Status_details_round_trip()
        {
            var detail = new StatusDetail(value: 45000, breaksOnDamage: true, periodicAmount: 1200, periodicHealing: true,
                tickInterval: 3, lockMovement: true, expiresAt: 61.25);
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Status(10, true, 1178, "p0", "p0", 7f, 0, detail),
                SimReplayLines.Status(11, false, 1178, "p0", "p0", 0f, 0));

            var added = record.Statuses[0].Detail;
            Assert.True(added.HasValue);
            Assert.Equal(45000u, added.Value.Value);
            Assert.True(added.Value.BreaksOnDamage);
            Assert.Equal(1200u, added.Value.PeriodicAmount);
            Assert.True(added.Value.PeriodicHealing);
            Assert.Equal(3, added.Value.TickInterval, 4);
            Assert.True(added.Value.LockMovement);
            Assert.Equal(61.25, added.Value.ExpiresAt.Value, 4);
            Assert.Null(record.Statuses[1].Detail);
        }

        [Fact]
        public void Status_detail_without_explicit_expiry_round_trips_as_null()
        {
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Status(10, true, 1178, "p0", "p0", 7f, 0, new StatusDetail(0, false, 0, false, 0, false, null)));
            Assert.Null(record.Statuses[0].Detail.Value.ExpiresAt);
        }

        [Fact]
        public void Segment_parent_round_trips()
        {
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Segment("Root", 0, 11),
                SimReplayLines.Segment("Child", 1, 22, "Root", 0));
            Assert.Null(record.Segments[0].ParentKey);
            Assert.Equal(-1, record.Segments[0].ParentOccurrence);
            Assert.Equal(("Root", 0), (record.Segments[1].ParentKey, record.Segments[1].ParentOccurrence));
            Assert.Equal(22, record.Segments[1].Seed);
        }

        [Fact]
        public void Status_origin_round_trips()
        {
            var detail = new StatusDetail(0, false, 0, false, 0, false, null);
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Status(1, true, 1191, "p0", "p0", 20f, 0, detail, fromPlayerActions: true),
                SimReplayLines.Status(2, false, 1191, "p0", "p0", 0f, 0, null, fromPlayerActions: true),
                SimReplayLines.Status(3, true, 2941, "p1", "e4000ABCD", 30f, 0, detail, fromPlayerActions: false));
            Assert.True(record.Statuses[0].FromPlayerActions);
            Assert.NotNull(record.Statuses[0].Detail);
            Assert.True(record.Statuses[1].FromPlayerActions);
            Assert.Null(record.Statuses[1].Detail);
            Assert.False(record.Statuses[2].FromPlayerActions);
        }

        [Fact]
        public void Action_origin_round_trips()
        {
            var hits = new List<KeyValuePair<string, IReadOnlyList<EffectSample>>>();
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.PlayerAction(1, 7531, "p0", new Vector3(1, 2, 3), hits, fromPlayerActions: true),
                SimReplayLines.PlayerAction(2, 7533, "e4000ABCD", new Vector3(1, 2, 3), hits, fromPlayerActions: false));
            Assert.True(record.Actions[0].FromPlayerActions);
            Assert.False(record.Actions[1].FromPlayerActions);
            Assert.Empty(record.Actions[0].Hits);
        }

        [Fact]
        public void Local_player_actions_round_trip()
        {
            // 繁中服分支（2026-12-19）：練習者本人的出手紀錄（LA 行）。讀條在結束時才寫，檔案裡可能排在比它晚的行後面。
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.LocalPlayerAction(12.5, 12.5, 3543, Simulant.Simulation.Runtime.LocalPlayerActionKind.Instant),
                SimReplayLines.LocalPlayerAction(10, 12.25, 25871, Simulant.Simulation.Runtime.LocalPlayerActionKind.Cast),
                SimReplayLines.LocalPlayerAction(13, 13, 7, Simulant.Simulation.Runtime.LocalPlayerActionKind.AutoAttack),
                "LA\t14\t14\t9\tz",
                "LA\t15\t15\t9");
            Assert.Equal(5, record.LocalActions.Count);
            var cast = record.LocalActions[1];
            Assert.Equal((10.0, 12.25, 25871u, Simulant.Simulation.Runtime.LocalPlayerActionKind.Cast), (cast.T, cast.End, cast.ActionId, cast.Kind));
            Assert.Equal(Simulant.Simulation.Runtime.LocalPlayerActionKind.Instant, record.LocalActions[0].Kind);
            Assert.Equal(Simulant.Simulation.Runtime.LocalPlayerActionKind.AutoAttack, record.LocalActions[2].Kind);
            // 不認得或缺少的種類代號當成瞬發（仍然算出手）。
            Assert.Equal(Simulant.Simulation.Runtime.LocalPlayerActionKind.Instant, record.LocalActions[3].Kind);
            Assert.Equal(Simulant.Simulation.Runtime.LocalPlayerActionKind.Instant, record.LocalActions[4].Kind);
        }

        [Fact]
        public void LimitBreak_target_round_trips()
        {
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.LimitBreak(5, "p0", 3, "e4000ABCD", new Vector3(100, 95.5f, 0)),
                SimReplayLines.LimitBreak(6, "p1", 3, "p1", null));
            Assert.Equal("e4000ABCD", record.LimitBreaks[0].Target);
            Assert.Equal(new Vector3(100, 95.5f, 0), record.LimitBreaks[0].Ground.Value);
            Assert.Equal("p1", record.LimitBreaks[1].Target);
            Assert.Null(record.LimitBreaks[1].Ground);
        }

        [Fact]
        public void Settings_round_trip()
        {
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.Setting("Simulant.Content.U7a.Presets.P5完整", 0, "TowerRule", "Hino"),
                SimReplayLines.Setting("Simulant.Content.U7a.Presets.P5完整", 0, "Empty", null));
            Assert.Equal(2, record.Settings.Count);
            var first = record.Settings[0];
            Assert.Equal(("Simulant.Content.U7a.Presets.P5完整", 0, "TowerRule", "Hino"), (first.SegmentKey, first.Occurrence, first.Name, first.Value));
            Assert.Equal("", record.Settings[1].Value);
        }

        [Fact]
        public void Old_lines_without_new_fields_still_read()
        {
            var record = ReadLines(SimReplayLines.Header(),
                "S\tRoot\t0\t11",
                "ST\t1\t+\t1191\tp0\tp0\t20\t0",
                "AC\t1\t7531\tp0\t1,2,3\t",
                "LB\t5\tp0\t3");
            Assert.Null(record.Segments[0].ParentKey);
            Assert.False(record.Statuses[0].FromPlayerActions);
            Assert.False(record.Actions[0].FromPlayerActions);
            Assert.Null(record.LimitBreaks[0].Target);
            Assert.Null(record.LimitBreaks[0].Ground);
        }

        [Fact]
        public void Option_values_round_trip()
        {
            var record = ReadLines(SimReplayLines.Header(),
                SimReplayLines.OptionValue("Simulant.Content.U7a.Presets.P13罪壤断", 0, "SouthQueue", "MtFirst"),
                SimReplayLines.OptionValue("Simulant.Content.U7a.Presets.P13罪壤断", 0, "Note", null));

            Assert.Equal(2, record.OptionValues.Count);
            var first = record.OptionValues[0];
            Assert.Equal(("Simulant.Content.U7a.Presets.P13罪壤断", 0, "SouthQueue", "MtFirst"),
                (first.SegmentKey, first.Occurrence, first.Property, first.Value));
            Assert.Equal("", record.OptionValues[1].Value);
        }

        [Fact]
        public void Unknown_kinds_are_ignored()
        {
            var record = ReadLines(SimReplayLines.Header(), "ZZ\t1\t2", SimReplayLines.Death(1, 2), SimReplayLines.End(2, "completed", ""));
            Assert.Single(record.Lives);
            Assert.NotNull(record.End);
        }
    }
}
