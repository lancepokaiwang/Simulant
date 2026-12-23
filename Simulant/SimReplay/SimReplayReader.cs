using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using static Simulant.SimReplay.SimReplayFormat;

namespace Simulant.SimReplay
{
    /// <summary>讀取重播檔（繁中服分支新增）。不認得的種類略過，方便日後加新的行。</summary>
    internal static class SimReplayReader
    {
        private static Dictionary<int, Vector2> ReadPositions(string text)
        {
            var points = new Dictionary<int, Vector2>();
            foreach (var item in text.Split(';'))
            {
                var v = item.Split(',');
                if (v.Length != 3 || !int.TryParse(v[0], NumberStyles.None, CultureInfo.InvariantCulture, out var slot)
                    || !float.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                    || !float.TryParse(v[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var y)
                    || float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)
                    || points.ContainsKey(slot))
                    return null;
                points.Add(slot, new Vector2(x, y));
            }
            return points;
        }

        internal static SimReplayRecord Read(TextReader reader)
        {
            if (reader == null)
                throw new ArgumentNullException(nameof(reader));

            var record = new SimReplayRecord();
            var lineNumber = 0;
            string line;
            // 格式錯誤的行先記著：如果它是最後一行而且沒有 END，代表寫到一半中斷，略過即可；後面還有資料就是檔案壞了。
            FormatException pending = null;

            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                if (lineNumber == 1)
                {
                    ReadHeader(line, record);
                    continue;
                }

                if (line.Length == 0)
                    continue;

                if (pending != null)
                    throw pending;

                try
                {
                    ReadLine(Split(line), record);
                }
                catch (Exception error) when (error is FormatException || error is OverflowException || error is IndexOutOfRangeException)
                {
                    pending = new FormatException($"重播檔第 {lineNumber} 行格式錯誤：{error.Message}", error);
                }
            }

            if (lineNumber == 0)
                throw new FormatException("重播檔第 1 行：檔案是空的。");

            if (pending != null)
            {
                if (record.End != null)
                    throw pending;
                record.Truncated = true;
            }

            return record;
        }

        private static void ReadHeader(string line, SimReplayRecord record)
        {
            var fields = Split(line.TrimStart('﻿'));
            if (fields.Length < 2 || fields[0] != Magic)
                throw new FormatException("重播檔第 1 行：不是重播檔（開頭不是 " + Magic + "）。");

            if (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var version) || version != SimReplayFormat.Version)
                throw new FormatException($"重播檔第 1 行：格式版本 {fields[1]} 不支援，這個版本的插件只能讀版本 {SimReplayFormat.Version}。");

            record.Version = version;
        }

        private static void ReadLine(string[] f, SimReplayRecord record)
        {
            switch (f[0])
            {
                case SimReplayLines.HeaderKind:
                    record.Header[f[1]] = f[2];
                    break;
                case SimReplayLines.OptionKind:
                    record.Options.Add(new OptionEntry { SegmentKey = f[1], Occurrence = ParseInt(f[2]), Property = f[3], Raw = f[4], Resolved = f[5] });
                    break;
                case SimReplayLines.OptionValueKind:
                    record.OptionValues.Add(new OptionValueEntry { SegmentKey = f[1], Occurrence = ParseInt(f[2]), Property = f[3], Value = f[4] });
                    break;
                case SimReplayLines.SegmentKind:
                    record.Segments.Add(new SegmentEntry
                    {
                        SegmentKey = f[1],
                        Occurrence = ParseInt(f[2]),
                        Seed = ParseInt(f[3]),
                        ParentKey = f.Length > 4 && f[4].Length > 0 ? f[4] : null,
                        ParentOccurrence = f.Length > 5 && f[5].Length > 0 ? ParseInt(f[5]) : -1
                    });
                    break;
                case SimReplayLines.SettingKind:
                    record.Settings.Add(new SettingEntry { SegmentKey = f[1], Occurrence = ParseInt(f[2]), Name = f[3], Value = f[4] });
                    break;
                case SimReplayLines.AnchorKind:
                    record.Anchors.Add(new AnchorEntry { T = ParseNum(f[1]), SegmentKey = f[2], Occurrence = ParseInt(f[3]), Origin = ParseNum(f[4]) });
                    break;
                case SimReplayLines.EnemyKind:
                    record.Enemies.Add(new EnemyEntry { T = ParseNum(f[1]), Reference = f[2], BaseId = ParseUInt(f[3]), NameId = ParseUInt(f[4]) });
                    break;
                case SimReplayLines.PartyKind:
                    record.Party.Add(new PartyFrame { T = ParseNum(f[1]), Members = f.Skip(2).Select(ParseSample).ToArray() });
                    break;
                case SimReplayLines.EnemySampleKind:
                    record.EnemyFrames.Add(new EnemyFrame { T = ParseNum(f[1]), Reference = f[2], Sample = ParseSample(f[3]) });
                    break;
                case SimReplayLines.DeathKind:
                case SimReplayLines.RaiseKind:
                    record.Lives.Add(new LifeEvent { T = ParseNum(f[1]), Slot = ParseInt(f[2]), Died = f[0] == SimReplayLines.DeathKind });
                    break;
                case SimReplayLines.StatusKind:
                    record.Statuses.Add(new StatusEvent
                    {
                        T = ParseNum(f[1]),
                        Adding = f[2] == "+",
                        StatusId = ParseUShort(f[3]),
                        Target = f[4],
                        Source = f[5],
                        Seconds = ParseFloat(f[6]),
                        Param = ParseUShort(f[7]),
                        Detail = f.Length >= 15 && f[8].Length > 0 ? ParseStatusDetail(f) : (StatusDetail?)null,
                        FromPlayerActions = f.Length > 15 && f[15] == "p"
                    });
                    break;
                case SimReplayLines.EnmityKind:
                    record.Enmity.Add(new EnmityEvent { T = ParseNum(f[1]), Boss = f[2], Order = SplitList(f[3], ',').ToArray() });
                    break;
                case SimReplayLines.ActionKind:
                    record.Actions.Add(ParseAction(f));
                    break;
                case SimReplayLines.LimitBreakKind:
                    record.LimitBreaks.Add(new LimitBreakEvent
                    {
                        T = ParseNum(f[1]),
                        Reference = f[2],
                        Level = ParseInt(f[3]),
                        Target = f.Length > 4 && f[4].Length > 0 ? f[4] : null,
                        Ground = f.Length > 5 && f[5].Length > 0 ? ParseVector(f[5]) : (Vector3?)null
                    });
                    break;
                // 繁中服分支（2026-12-19）：練習者本人的出手紀錄（絕 亞歷山大殲滅戰 P4 靜止命令）。
                case SimReplayLines.LocalActionKind:
                    record.LocalActions.Add(new LocalActionEvent
                    {
                        T = ParseNum(f[1]),
                        End = ParseNum(f[2]),
                        ActionId = ParseUInt(f[3]),
                        Kind = SimReplayLines.ParseLocalActionCode(f.Length > 4 ? f[4] : null)
                    });
                    break;
                case SimReplayLines.BossCastKind:
                    record.BossCasts.Add((ParseNum(f[1]), ParseUInt(f[2]), f[3]));
                    break;
                case SimReplayLines.JudgementKind:
                    record.Judgements.Add(new JudgementEvent
                    {
                        T = ParseNum(f[1]),
                        Name = f[2],
                        Outcome = f[3],
                        Positions = f.Length > 7 ? ReadPositions(f[7]) : null,
                        Slots = SplitList(f[4], ',').Select(ParseInt).ToArray(),
                        // 繁中服分支（重播跳轉）：判定所屬的段落；舊格式沒有這兩欄。
                        SegmentKey = f.Length > 6 && f[5].Length > 0 ? f[5] : null,
                        SegmentOccurrence = f.Length > 6 && f[5].Length > 0 ? ParseInt(f[6]) : -1
                    });
                    break;
                case SimReplayLines.DigestKind:
                    record.Digests.Add(new DigestEntry
                    {
                        SegmentKey = f[1],
                        Occurrence = ParseInt(f[2]),
                        Draws = ParseLong(f[3]),
                        Digest = ulong.Parse(f[4], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)
                    });
                    break;
                case SimReplayLines.EndKind:
                    record.End = new EndEntry { T = ParseNum(f[1]), Result = f[2], Reason = f[3] };
                    break;
            }
        }

        private static Vector3 ParseVector(string text)
        {
            var v = text.Split(',');
            if (v.Length != 3)
                throw new FormatException($"座標應有 3 個值，實際 {v.Length} 個。");
            return new Vector3(ParseFloat(v[0]), ParseFloat(v[1]), ParseFloat(v[2]));
        }

        private static StatusDetail ParseStatusDetail(string[] f)
            => new StatusDetail(ParseUInt(f[8]), ParseFlag(f[9]), ParseUInt(f[10]), ParseFlag(f[11]), ParseNum(f[12]), ParseFlag(f[13]),
                f[14].Length == 0 ? (double?)null : ParseNum(f[14]));

        private static bool ParseFlag(string text)
        {
            if (text == "1")
                return true;
            if (text == "0")
                return false;
            throw new FormatException($"旗標應為 0 或 1，實際為「{text}」。");
        }

        private static ActorSample ParseSample(string text)
        {
            var v = text.Split(',');
            if (v.Length != 7)
                throw new FormatException($"角色資料應有 7 個值，實際 {v.Length} 個。");

            return new ActorSample(ParseFloat(v[0]), ParseFloat(v[1]), ParseFloat(v[2]), ParseFloat(v[3]),
                ParseUInt(v[4]), ParseUInt(v[5]), v[6] == "1");
        }

        private static ActionEvent ParseAction(string[] f)
        {
            var action = new ActionEvent
            {
                T = ParseNum(f[1]),
                ActionId = ParseUInt(f[2]),
                AnimationTarget = f[3],
                Position = ParseVector(f[4]),
                FromPlayerActions = f.Length > 6 && f[6] == "p"
            };

            foreach (var target in SplitList(f[5], ';'))
            {
                var separator = target.IndexOf('=');
                if (separator < 0)
                    throw new FormatException($"技能目標「{target}」缺少「=」。");

                var effects = SplitList(target.Substring(separator + 1), '+').Select(ParseEffect).ToArray();
                action.Hits.Add(new KeyValuePair<string, EffectSample[]>(target.Substring(0, separator), effects));
            }

            return action;
        }

        private static EffectSample ParseEffect(string text)
        {
            var v = text.Split('.');
            if (v.Length != 7)
                throw new FormatException($"技能效果應有 7 個值，實際 {v.Length} 個。");

            return new EffectSample(ParseByte(v[0]), ParseByte(v[1]), ParseByte(v[2]), ParseByte(v[3]),
                ParseByte(v[4]), ParseByte(v[5]), ParseUShort(v[6]));
        }
    }
}
