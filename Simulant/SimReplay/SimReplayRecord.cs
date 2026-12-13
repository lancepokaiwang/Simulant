using System.Collections.Generic;
using System.Numerics;

namespace Simulant.SimReplay
{
    /// <summary>讀回來的重播檔（繁中服分支新增）。每個清單對應一種行，依檔案順序排列。</summary>
    internal sealed class SimReplayRecord
    {
        internal int Version;
        internal readonly Dictionary<string, string> Header = new Dictionary<string, string>();
        internal readonly List<OptionEntry> Options = new List<OptionEntry>();
        internal readonly List<OptionValueEntry> OptionValues = new List<OptionValueEntry>();
        internal readonly List<SegmentEntry> Segments = new List<SegmentEntry>();
        internal readonly List<AnchorEntry> Anchors = new List<AnchorEntry>();
        internal readonly List<EnemyEntry> Enemies = new List<EnemyEntry>();
        internal readonly List<PartyFrame> Party = new List<PartyFrame>();
        internal readonly List<EnemyFrame> EnemyFrames = new List<EnemyFrame>();
        internal readonly List<LifeEvent> Lives = new List<LifeEvent>();
        internal readonly List<StatusEvent> Statuses = new List<StatusEvent>();
        internal readonly List<EnmityEvent> Enmity = new List<EnmityEvent>();
        internal readonly List<ActionEvent> Actions = new List<ActionEvent>();
        internal readonly List<LimitBreakEvent> LimitBreaks = new List<LimitBreakEvent>();
        internal readonly List<JudgementEvent> Judgements = new List<JudgementEvent>();
        internal readonly List<DigestEntry> Digests = new List<DigestEntry>();
        /// <summary>沒有 END 行時為 null，代表檔案不完整（插件或遊戲在記錄途中結束）。</summary>
        internal EndEntry End;
        /// <summary>最後一行寫到一半就中斷（插件或遊戲當掉），已略過那一行。</summary>
        internal bool Truncated;
    }

    internal sealed class OptionValueEntry
    {
        internal string SegmentKey, Property, Value;
        internal int Occurrence;
    }

    internal sealed class OptionEntry
    {
        internal string SegmentKey, Property, Raw, Resolved;
        internal int Occurrence;
    }

    internal sealed class SegmentEntry
    {
        internal string SegmentKey;
        internal int Occurrence, Seed;
    }

    internal sealed class AnchorEntry
    {
        internal double T, Origin;
        internal string SegmentKey;
        internal int Occurrence;
    }

    internal sealed class EnemyEntry
    {
        internal double T;
        internal string Reference;
        internal uint BaseId, NameId;
    }

    internal sealed class PartyFrame
    {
        internal double T;
        internal ActorSample[] Members;
    }

    internal sealed class EnemyFrame
    {
        internal double T;
        internal string Reference;
        internal ActorSample Sample;
    }

    internal sealed class LifeEvent
    {
        internal double T;
        internal int Slot;
        internal bool Died;
    }

    internal sealed class StatusEvent
    {
        internal double T;
        internal bool Adding;
        internal ushort StatusId, Param;
        internal string Target, Source;
        internal float Seconds;
        /// <summary>加上狀態時的效果欄位；移除的行或舊格式為 null。</summary>
        internal StatusDetail? Detail;
    }

    internal sealed class EnmityEvent
    {
        internal double T;
        internal string Boss;
        internal string[] Order;
    }

    internal sealed class ActionEvent
    {
        internal double T;
        internal uint ActionId;
        internal string AnimationTarget;
        internal Vector3 Position;
        internal readonly List<KeyValuePair<string, EffectSample[]>> Hits = new List<KeyValuePair<string, EffectSample[]>>();
    }

    internal sealed class LimitBreakEvent
    {
        internal double T;
        internal string Reference;
        internal int Level;
    }

    internal sealed class JudgementEvent
    {
        internal double T;
        internal string Name, Outcome;
        internal int[] Slots;
    }

    internal sealed class DigestEntry
    {
        internal string SegmentKey;
        internal int Occurrence;
        internal long Draws;
        internal ulong Digest;
    }

    internal sealed class EndEntry
    {
        internal double T;
        internal string Result, Reason;
    }
}
