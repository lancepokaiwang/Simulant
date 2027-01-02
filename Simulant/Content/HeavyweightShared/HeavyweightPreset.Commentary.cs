using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：解說員看場上表現說的話，四層共用。
    // 內容是 ContentDirectorBattleTalk 第 19 列的 25～36 號〔遊戲資料〕；副本自己的臺詞表沒有這幾句，所以直接指定文字與語音。
    // 每層固定幾個時間點會評論一次，有人倒下、有人復活時也會說〔實戰影片〕。
    // 評論的好壞怎麼決定沒有資料，用「這段時間有沒有人失誤」代表〔推論〕。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        /// <summary>場上有沒有解說員。只有阿卡狄亞零式登天鬥技場有。</summary>
        protected virtual bool HasCommentator => true;
        private const uint CommentatorName = 13066;
        private const byte CommentatorStyle = 6;
        private const double LineSeconds = 4;
        // 連續有人倒下時不重複說〔自訂〕。
        private const double DownedInterval = 15;

        // 第一句的文字列號與語音編號，之後各句依序加一〔遊戲資料〕。
        private enum Remark { Struck, Evaded, Downed, Risen }
        private static readonly (uint Text, uint Voice, int Count)[] Remarks =
        {
            (40725, 8206066, 4), (40729, 8206070, 4), (40733, 8206074, 2), (40735, 8206076, 2)
        };

        // 只放最上層（Root）的。
        private readonly List<double> _mistakeTimes = new List<double>();
        private readonly HashSet<int> _downed = new HashSet<int>();
        private readonly int[] _lastRemark = { -1, -1, -1, -1 };
        // 和機制的亂數分開，多播一句不會改變後面抽到的機制。
        private readonly Random _remarkRandom = new Random();
        private double _lineUntil = double.NegativeInfinity, _downedAt = double.NegativeInfinity;

        protected new void ShowDialogue(uint row, SimActor speaker)
        {
            Root._lineUntil = Root.Now + LineSeconds;
            base.ShowDialogue(row, speaker);
        }

        protected new void ShowDialogue(uint row, EntityDef speaker)
        {
            Root._lineUntil = Root.Now + LineSeconds;
            base.ShowDialogue(row, speaker);
        }

        /// <summary>在 at 評論 since 之後的表現（都是時間軸的秒數）。</summary>
        protected void AddRemark(SimTimeline timeline, double since, double at)
        {
            var from = 0d;
            timeline.At(since, () => from = Root.Now, "解說員開始看");
            timeline.At(at, () =>
            {
                if (!Finished)
                    Root.Say(Root._mistakeTimes.Any(time => time >= from) ? Remark.Struck : Remark.Evaded);
            }, "解說員評論");
        }

        private void NoteMistake() => Root._mistakeTimes.Add(Root.Now);

        private void NoteDowned(IEnumerable<int> slots)
        {
            var root = Root;
            root._mistakeTimes.Add(root.Now);
            root._downed.UnionWith(slots);
            if (root.Now - root._downedAt < DownedInterval)
                return;
            root._downedAt = root.Now;
            Scheduler.ScheduleAfter(1, () =>
            {
                if (!Finished && AliveSlots.Any())
                    root.Say(Remark.Downed);
            }, "解說員：有人倒下");
        }

        private void WatchRisen()
        {
            var risen = _downed.Where(IsAlive).ToArray();
            if (risen.Length == 0)
                return;
            _downed.ExceptWith(risen);
            Say(Remark.Risen);
        }

        private void Say(Remark remark)
        {
            // 正在播別的臺詞時不插話〔自訂〕。
            if (!HasCommentator || Now < _lineUntil)
                return;
            _lineUntil = Now + LineSeconds;
            var kind = (int)remark;
            var (text, voice, count) = Remarks[kind];
            var pick = _remarkRandom.Next(count);
            if (pick == _lastRemark[kind])
                pick = (pick + 1) % count;
            _lastRemark[kind] = pick;
            _host.LogSim($"臺詞 19-{25 + (text - Remarks[0].Text) + pick}（解說員臨場）");
            Scene.EntityManager.BattleTalk(CommentatorName, (ushort)(text + pick), (uint)(LineSeconds * 1000), CommentatorStyle);
            Me.PlayVoice(voice + (uint)pick);
        }
    }
}
