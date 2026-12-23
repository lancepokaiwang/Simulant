using System.Collections.Generic;
using System.Numerics;
using Simulant.Simulation.Runtime;

namespace Simulant.SimReplay
{
    /// <summary>讀回來的重播檔（繁中服分支新增）。每個清單對應一種行，依檔案順序排列。</summary>
    internal sealed class SimReplayRecord
    {
        internal int Version;
        internal readonly Dictionary<string, string> Header = new Dictionary<string, string>();
        internal readonly List<OptionEntry> Options = new List<OptionEntry>();
        internal readonly List<OptionValueEntry> OptionValues = new List<OptionValueEntry>();
        internal readonly List<SettingEntry> Settings = new List<SettingEntry>();
        internal readonly List<SegmentEntry> Segments = new List<SegmentEntry>();
        internal readonly List<AnchorEntry> Anchors = new List<AnchorEntry>();
        internal readonly List<EnemyEntry> Enemies = new List<EnemyEntry>();
        internal readonly List<PartyFrame> Party = new List<PartyFrame>();
        internal readonly List<EnemyFrame> EnemyFrames = new List<EnemyFrame>();
        internal readonly List<LifeEvent> Lives = new List<LifeEvent>();
        internal readonly List<(double Time, uint Id, string Name)> BossCasts = new List<(double, uint, string)>();
        internal readonly List<StatusEvent> Statuses = new List<StatusEvent>();
        internal readonly List<EnmityEvent> Enmity = new List<EnmityEvent>();
        internal readonly List<ActionEvent> Actions = new List<ActionEvent>();
        internal readonly List<LimitBreakEvent> LimitBreaks = new List<LimitBreakEvent>();
        /// <summary>繁中服分支（2026-12-19）新增：練習者本人的出手紀錄（LA 行）；舊格式沒有。</summary>
        internal readonly List<LocalActionEvent> LocalActions = new List<LocalActionEvent>();
        internal readonly List<JudgementEvent> Judgements = new List<JudgementEvent>();
        internal readonly List<DigestEntry> Digests = new List<DigestEntry>();
        /// <summary>沒有 END 行時為 null，代表檔案不完整（插件或遊戲在記錄途中結束）。</summary>
        internal EndEntry End;
        /// <summary>最後一行寫到一半就中斷（插件或遊戲當掉），已略過那一行。</summary>
        internal bool Truncated;

        /// <summary>
        /// 最上層預設（標頭 preset，第 0 次）結尾時某個選項屬性的值（OV 行）。
        /// 依輸出扣血這類由最上層決定的選項，從段落開始重播時要照這個值。
        /// </summary>
        internal bool TryGetRootOptionValue(string property, out string value)
        {
            value = null;
            if (!Header.TryGetValue("preset", out var root) || string.IsNullOrEmpty(root))
                return false;

            foreach (var entry in OptionValues)
            {
                if (entry.SegmentKey == root && entry.Occurrence == 0 && entry.Property == property)
                {
                    value = entry.Value;
                    return true;
                }
            }

            return false;
        }
    }

    internal sealed class SettingEntry
    {
        internal string SegmentKey, Name, Value;
        internal int Occurrence;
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
        /// <summary>串接時的父段落；根段落或舊格式為 null／-1。</summary>
        internal string ParentKey;
        internal int ParentOccurrence = -1;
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
        /// <summary>由練習者技能那一邊的管理器施加（練習者自己的技能造成的）；舊格式為 false。</summary>
        internal bool FromPlayerActions;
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
        /// <summary>由練習者技能那一邊的管理器結算；false 是副本管理器（挑釁、退避、極限技結算）或舊格式。</summary>
        internal bool FromPlayerActions;
        internal readonly List<KeyValuePair<string, EffectSample[]>> Hits = new List<KeyValuePair<string, EffectSample[]>>();
    }

    internal sealed class LimitBreakEvent
    {
        internal double T;
        internal string Reference;
        internal int Level;
        /// <summary>極限技的目標與地面座標；舊格式為 null。</summary>
        internal string Target;
        internal Vector3? Ground;
    }

    /// <summary>
    /// 練習者本人的一筆出手紀錄（繁中服分支（2026-12-19）新增，LA 行）：T 是開始，End 是結束（瞬發與普攻和開始相同）。
    /// </summary>
    internal sealed class LocalActionEvent
    {
        internal double T, End;
        internal uint ActionId;
        internal LocalPlayerActionKind Kind;
    }

    internal sealed class JudgementEvent
    {
        internal double T;
        internal string Name, Outcome;
        internal Dictionary<int, Vector2> Positions;
        internal int[] Slots;
        /// <summary>判定所屬的段落（繁中服分支，重播跳轉）；舊格式或歸到最上層的判定為 null。</summary>
        internal string SegmentKey;
        /// <summary>判定所屬段落的第幾次；沒有段落時為 -1。</summary>
        internal int SegmentOccurrence = -1;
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
