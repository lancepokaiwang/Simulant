using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.SimReplay.SimReplayFormat;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播檔每一種行的組成（繁中服分支新增）。這裡是格式唯一的來源，記錄器不自己拼字串。
    /// 時間 t 是排程秒數；ref 寫成 p&lt;位子&gt;、me、e&lt;實體編號 X8&gt; 或 -。不寫任何角色名字。
    /// </summary>
    internal static class SimReplayLines
    {
        internal const string HeaderKind = "H";
        internal const string OptionKind = "O";
        internal const string OptionValueKind = "OV";
        internal const string SegmentKind = "S";
        internal const string AnchorKind = "A";
        internal const string EnemyKind = "E";
        internal const string PartyKind = "P";
        internal const string EnemySampleKind = "N";
        internal const string DeathKind = "D";
        internal const string RaiseKind = "R";
        internal const string StatusKind = "ST";
        internal const string EnmityKind = "EN";
        internal const string ActionKind = "AC";
        internal const string LimitBreakKind = "LB";
        internal const string JudgementKind = "J";
        internal const string DigestKind = "RD";
        internal const string EndKind = "END";

        internal const string NoReference = "-";
        internal const string LocalPlayerReference = "me";

        internal static string Header() => Join(Magic, Int(Version));

        internal static string HeaderEntry(string key, string value) => Join(HeaderKind, key, value);

        internal static string Option(string segmentKey, int occurrence, string property, string raw, string resolved)
            => Join(OptionKind, segmentKey, Int(occurrence), property, raw, resolved);

        /// <summary>段落結束時實際的選項值（包括父預設在程式裡改過的），從某個段落開始重播時直接套用。</summary>
        internal static string OptionValue(string segmentKey, int occurrence, string property, string value)
            => Join(OptionValueKind, segmentKey, Int(occurrence), property, value);

        internal static string Segment(string segmentKey, int occurrence, int exerciseSeed)
            => Join(SegmentKind, segmentKey, Int(occurrence), Int(exerciseSeed));

        internal static string Anchor(double t, string segmentKey, int occurrence, double origin)
            => Join(AnchorKind, Num(t), segmentKey, Int(occurrence), Num(origin));

        internal static string Enemy(double t, string reference, uint baseId, uint nameId)
            => Join(EnemyKind, Num(t), reference, Int(baseId), Int(nameId));

        internal static string Party(double t, IReadOnlyList<ActorSample> members)
        {
            var fields = new string[members.Count + 1];
            fields[0] = Num(t);
            for (var i = 0; i < members.Count; i++)
                fields[i + 1] = Sample(members[i]);
            return Join(PartyKind, fields);
        }

        internal static string EnemySample(double t, string reference, ActorSample sample)
            => Join(EnemySampleKind, Num(t), reference, Sample(sample));

        internal static string Death(double t, int slot) => Join(DeathKind, Num(t), Int(slot));

        internal static string Raise(double t, int slot) => Join(RaiseKind, Num(t), Int(slot));

        internal static string Status(double t, bool adding, ushort statusId, string target, string source, float seconds, ushort param)
            => Join(StatusKind, Num(t), adding ? "+" : "-", Int(statusId), target, source, Num(seconds), Int(param));

        /// <summary>加上狀態時多記效果欄位：護盾量、受傷消失、持續量、是否回復、間隔、定身、到期時間（空白表示依持續時間）。</summary>
        internal static string Status(double t, bool adding, ushort statusId, string target, string source, float seconds, ushort param,
            StatusDetail detail)
            => Join(StatusKind, Num(t), adding ? "+" : "-", Int(statusId), target, source, Num(seconds), Int(param),
                Int(detail.Value), Flag(detail.BreaksOnDamage), Int(detail.PeriodicAmount), Flag(detail.PeriodicHealing),
                Num(detail.TickInterval), Flag(detail.LockMovement), detail.ExpiresAt.HasValue ? Num(detail.ExpiresAt.Value) : string.Empty);

        internal static string Enmity(double t, string boss, IReadOnlyList<string> order)
            => Join(EnmityKind, Num(t), boss, string.Join(",", order));

        internal static string PlayerAction(double t, uint actionId, string animationTarget, Vector3 position,
            IReadOnlyList<KeyValuePair<string, IReadOnlyList<EffectSample>>> hits)
        {
            var targets = hits.Select(hit => hit.Key + "=" + string.Join("+", hit.Value.Select(Effect)));
            return Join(ActionKind, Num(t), Int(actionId), animationTarget,
                Group(Num(position.X), Num(position.Y), Num(position.Z)), string.Join(";", targets));
        }

        internal static string LimitBreak(double t, string reference, int level)
            => Join(LimitBreakKind, Num(t), reference, Int(level));

        internal static string Judgement(double t, string name, string outcome, IReadOnlyList<int> slots)
            => Join(JudgementKind, Num(t), name, outcome, string.Join(",", slots.Select(slot => Int(slot))));

        internal static string Digest(string segmentKey, int occurrence, long draws, ulong digest)
            => Join(DigestKind, segmentKey, Int(occurrence), Int(draws), digest.ToString("X16", System.Globalization.CultureInfo.InvariantCulture));

        internal static string End(double t, string result, string reason) => Join(EndKind, Num(t), result, reason);

        private static string Flag(bool value) => value ? "1" : "0";

        private static string Sample(ActorSample sample)
            => Group(Num(sample.X), Num(sample.Y), Num(sample.Z), Num(sample.Heading),
                Int(sample.Hp), Int(sample.MaxHp), sample.Flag ? "1" : "0");

        private static string Effect(EffectSample effect)
            => string.Join(".", Int(effect.Type), Int(effect.P0), Int(effect.P1), Int(effect.P2),
                Int(effect.P3), Int(effect.P4), Int(effect.Value));
    }
}
