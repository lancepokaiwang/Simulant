using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Runtime;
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
        internal const string SettingKind = "K";
        internal const string SegmentKind = "S";
        internal const string AnchorKind = "A";
        internal const string EnemyKind = "E";
        internal const string PartyKind = "P";
        internal const string BossCastKind = "BC";
        internal static string BossCast(double t, uint actionId, string name)
            => Join(BossCastKind, Num(t), Int(actionId), name);
        internal const string EnemySampleKind = "N";
        internal const string DeathKind = "D";
        internal const string RaiseKind = "R";
        internal const string StatusKind = "ST";
        internal const string EnmityKind = "EN";
        internal const string ActionKind = "AC";
        internal const string LimitBreakKind = "LB";
        /// <summary>繁中服分支（2026-12-19）新增：練習者本人的出手紀錄（絕 亞歷山大殲滅戰 P4 靜止命令）。</summary>
        internal const string LocalActionKind = "LA";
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

        /// <param name="parentKey">串接時的父段落；根段落為 null（寫成空白欄位）。</param>
        internal static string Segment(string segmentKey, int occurrence, int exerciseSeed, string parentKey = null, int parentOccurrence = -1)
            => Join(SegmentKind, segmentKey, Int(occurrence), Int(exerciseSeed), parentKey,
                parentKey == null ? string.Empty : Int(parentOccurrence));

        /// <summary>段落讀了全域設定或其他預設存下的值（例如 P5 的踩塔規則），重播時照紀錄取回。</summary>
        internal static string Setting(string segmentKey, int occurrence, string name, string value)
            => Join(SettingKind, segmentKey, Int(occurrence), name, value);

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

        /// <summary>
        /// 完整的狀態行：效果欄位（移除時空白）之後再記來源管理器，p 是練習者技能那一邊（練習者自己施放的技能造成的），e 是副本。
        /// 重播時只重新施加 p 的狀態，副本的狀態由機制程式重新產生。
        /// </summary>
        internal static string Status(double t, bool adding, ushort statusId, string target, string source, float seconds, ushort param,
            StatusDetail? detail, bool fromPlayerActions)
        {
            var fields = new List<string> { Num(t), adding ? "+" : "-", Int(statusId), target, source, Num(seconds), Int(param) };
            if (detail.HasValue)
            {
                var d = detail.Value;
                fields.AddRange(new[] { Int(d.Value), Flag(d.BreaksOnDamage), Int(d.PeriodicAmount), Flag(d.PeriodicHealing),
                    Num(d.TickInterval), Flag(d.LockMovement), d.ExpiresAt.HasValue ? Num(d.ExpiresAt.Value) : string.Empty });
            }
            else
            {
                fields.AddRange(Enumerable.Repeat(string.Empty, 7));
            }
            fields.Add(Origin(fromPlayerActions));
            return Join(StatusKind, fields.ToArray());
        }

        internal static string Enmity(double t, string boss, IReadOnlyList<string> order)
            => Join(EnmityKind, Num(t), boss, string.Join(",", order));

        /// <param name="fromPlayerActions">由練習者技能那一邊的管理器結算（一般技能）為 true；副本管理器結算（挑釁、退避、極限技）為 false。</param>
        internal static string PlayerAction(double t, uint actionId, string animationTarget, Vector3 position,
            IReadOnlyList<KeyValuePair<string, IReadOnlyList<EffectSample>>> hits, bool fromPlayerActions = false)
        {
            var targets = hits.Select(hit => hit.Key + "=" + string.Join("+", hit.Value.Select(Effect)));
            return Join(ActionKind, Num(t), Int(actionId), animationTarget,
                Group(Num(position.X), Num(position.Y), Num(position.Z)), string.Join(";", targets), Origin(fromPlayerActions));
        }

        /// <param name="target">極限技的目標（坦克、治療的是自己）；ground 是地面座標，沒有時為 null。</param>
        internal static string LimitBreak(double t, string reference, int level, string target = null, Vector3? ground = null)
            => Join(LimitBreakKind, Num(t), reference, Int(level), target ?? NoReference,
                ground.HasValue ? Group(Num(ground.Value.X), Num(ground.Value.Y), Num(ground.Value.Z)) : string.Empty);

        /// <summary>
        /// 繁中服分支（2026-12-19）新增（絕 亞歷山大殲滅戰 P4 靜止命令：〔攻略〕判定那一刻用技能或普攻也算動）：練習者本人的一筆出手紀錄
        /// （LocalPlayerActionLog），重播時寫回出手紀錄，預設判定練習者那一格時查到的和當時一樣。
        /// t 是開始，end 是結束（瞬發與普攻和開始相同），kind 是 i（瞬發）、c（讀條）、a（普攻）。
        /// 讀條在結束時才寫，所以這一行在檔案裡可能排在時間比它晚的行後面；讀回來後由 ReplayEvents 依時間排序。
        /// </summary>
        internal static string LocalPlayerAction(double start, double end, uint actionId, LocalPlayerActionKind kind)
            => Join(LocalActionKind, Num(start), Num(end), Int(actionId), LocalActionCode(kind));

        /// <summary>LA 行的種類代號。</summary>
        internal static string LocalActionCode(LocalPlayerActionKind kind)
            => kind == LocalPlayerActionKind.Cast ? "c" : kind == LocalPlayerActionKind.AutoAttack ? "a" : "i";

        /// <summary>LA 行的種類代號轉回種類；不認得的代號（日後新增的）當成瞬發，仍然算出手。</summary>
        internal static LocalPlayerActionKind ParseLocalActionCode(string code)
            => code == "c" ? LocalPlayerActionKind.Cast : code == "a" ? LocalPlayerActionKind.AutoAttack : LocalPlayerActionKind.Instant;

        // J 行可選的第八欄保留判定實際使用的座標。未記錄時維持原格式。
        internal static string Judgement(double t, string name, string outcome, IReadOnlyList<int> slots,
            string segmentKey = null, int segmentOccurrence = -1, IReadOnlyDictionary<int, Vector2> positions = null)
        {
            var hits = string.Join(",", slots.Select(slot => Int(slot)));
            if (positions == null || positions.Count == 0)
                return segmentKey == null ? Join(JudgementKind, Num(t), name, outcome, hits)
                    : Join(JudgementKind, Num(t), name, outcome, hits, segmentKey, Int(segmentOccurrence));

            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var points = string.Join(";", positions.OrderBy(p => p.Key).Select(p => Int(p.Key) + "," +
                p.Value.X.ToString("G9", culture) + "," + p.Value.Y.ToString("G9", culture)));
            return Join(JudgementKind, Num(t), name, outcome, hits, segmentKey ?? "", Int(segmentOccurrence), points);
        }

        internal static string Digest(string segmentKey, int occurrence, long draws, ulong digest)
            => Join(DigestKind, segmentKey, Int(occurrence), Int(draws), digest.ToString("X16", System.Globalization.CultureInfo.InvariantCulture));

        internal static string End(double t, string result, string reason) => Join(EndKind, Num(t), result, reason);

        private static string Flag(bool value) => value ? "1" : "0";

        private static string Origin(bool fromPlayerActions) => fromPlayerActions ? "p" : "e";

        private static string Sample(ActorSample sample)
            => Group(Num(sample.X), Num(sample.Y), Num(sample.Z), Num(sample.Heading),
                Int(sample.Hp), Int(sample.MaxHp), sample.Flag ? "1" : "0");

        private static string Effect(EffectSample effect)
            => string.Join(".", Int(effect.Type), Int(effect.P0), Int(effect.P1), Int(effect.P2),
                Int(effect.P3), Int(effect.P4), Int(effect.Value));
    }
}
