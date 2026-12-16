using System.Collections.Generic;

namespace Simulant.SimReplay
{
    /// <summary>
    /// 重播的時間對齊（繁中服分支新增）。實體生成、讀檔的時間每次不同，段落的零點在重播時會比紀錄早或晚；
    /// 每次段落設定零點，就用「同一段落第 n 次設定」對上紀錄裡的第 n 筆錨點，算出目前的位移。
    /// 重播時間 live 對應紀錄時間 live − Offset。
    /// </summary>
    internal sealed class ReplayTimeMap
    {
        private readonly object _gate = new object();
        private readonly Dictionary<(string Key, int Occurrence), List<double>> _recorded =
            new Dictionary<(string, int), List<double>>();
        private readonly Dictionary<(string Key, int Occurrence), int> _seen = new Dictionary<(string, int), int>();
        private double _offset;
        private bool _aligned;

        /// <param name="recorded">紀錄裡的錨點（A 行），依檔案順序。</param>
        /// <param name="lastAnchorsOnly">每個段落只用紀錄裡最後一個錨點（起點段落被重設過零點、重播不會再重設時，見 ReplaySegments.UsesLastAnchors）。</param>
        /// <param name="initialOffset">對上第一個錨點之前用的位移；從段落開始重播時是「重播的零點 − 紀錄的零點」。</param>
        internal ReplayTimeMap(IEnumerable<AnchorEntry> recorded, double initialOffset = 0, bool lastAnchorsOnly = false)
        {
            foreach (var anchor in recorded ?? new AnchorEntry[0])
            {
                var key = (anchor.SegmentKey, anchor.Occurrence);
                if (!_recorded.TryGetValue(key, out var origins))
                    _recorded[key] = origins = new List<double>();
                else if (lastAnchorsOnly)
                    origins.Clear();
                origins.Add(anchor.Origin);
            }

            InitialOffset = initialOffset;
            _offset = initialOffset;
        }

        internal double InitialOffset { get; }

        internal double Offset
        {
            get
            {
                lock (_gate)
                    return _offset;
            }
        }

        /// <summary>是否已經對上至少一個錨點。</summary>
        internal bool Aligned
        {
            get
            {
                lock (_gate)
                    return _aligned;
            }
        }

        /// <summary>重播中某段落設定了零點。紀錄裡有對應的錨點時更新位移並傳回 true；沒有時位移不變。</summary>
        internal bool OnLiveAnchor(string segmentKey, int occurrence, double liveOrigin)
        {
            lock (_gate)
            {
                var key = (segmentKey, occurrence);
                _seen.TryGetValue(key, out var index);
                _seen[key] = index + 1;
                if (!_recorded.TryGetValue(key, out var origins) || index >= origins.Count)
                    return false;

                _offset = liveOrigin - origins[index];
                _aligned = true;
                return true;
            }
        }

        internal double ToRecorded(double live) => live - Offset;
    }
}
