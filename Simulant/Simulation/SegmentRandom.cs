using System;
using System.Collections.Generic;

namespace Simulant.Simulation
{
    // 繁中服分支新增（模擬重播）：每個段落（預設）各用一條機制亂數，由「種子＋段落類別全名＋第幾次出現」導出。
    // 原本整場共用一條亂數，單獨重跑其中一段時，點名、火雷會和全程那時不同；分開之後兩者相同。
    // 單獨執行時才有的開場抽籤（選項的隨機值、開場擺位）另用「開場亂數」，不消耗段落亂數。

    /// <summary>段落亂數的種子導出。演算法固定，重播檔依賴它；改了就要升級重播檔的格式版本。</summary>
    internal static class SegmentSeeds
    {
        internal const int ExerciseStream = 0;
        internal const int OpeningStream = 1;
        /// <summary>P13 罪壤斷南邊排隊的偏移與到位時間差用的獨立串流（追加的串流，既有導出不變，所以重播檔格式不用升版）。</summary>
        internal const int SouthQueueStream = 2;
        /// <summary>P21 神聖射線挑目標用的獨立串流（同上，追加的串流）。</summary>
        internal const int HolyRayStream = 3;

        /// <summary>FNV-1a 32 位元：先併入段落類別全名的每個 UTF-16 字元，再依序併入種子、出現次數、串流編號的 4 個位元組（小端）。</summary>
        internal static int Derive(int sessionSeed, string segmentKey, int occurrence, int stream)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (var c in segmentKey ?? string.Empty)
                {
                    hash ^= c;
                    hash *= 16777619;
                }

                foreach (var value in new[] { sessionSeed, occurrence, stream })
                {
                    for (var i = 0; i < 4; i++)
                    {
                        hash ^= (uint)(value >> (8 * i)) & 0xFF;
                        hash *= 16777619;
                    }
                }

                return (int)(hash & int.MaxValue);
            }
        }
    }

    /// <summary>和 <see cref="Random"/> 回傳相同的值，另外記下抽了幾次與結果的摘要，用來核對單獨執行與串接時的抽籤是否一致。</summary>
    internal sealed class TracingRandom : Random
    {
        private const ulong FnvOffset = 14695981039346656037;
        private const ulong FnvPrime = 1099511628211;
        private readonly object _gate = new object();
        private long _draws;
        private ulong _digest = FnvOffset;

        internal TracingRandom(int seed)
            : base(seed)
        {
            Seed = seed;
        }

        internal int Seed { get; }

        internal long Draws
        {
            get
            {
                lock (_gate)
                    return _draws;
            }
        }

        internal ulong Digest
        {
            get
            {
                lock (_gate)
                    return _digest;
            }
        }

        public override int Next()
        {
            lock (_gate)
                return Record(base.Next());
        }

        public override int Next(int maxValue)
        {
            lock (_gate)
                return Record(base.Next(maxValue));
        }

        public override int Next(int minValue, int maxValue)
        {
            lock (_gate)
                return Record(base.Next(minValue, maxValue));
        }

        public override double NextDouble()
        {
            lock (_gate)
            {
                var value = base.NextDouble();
                _draws++;
                Mix(BitConverter.DoubleToInt64Bits(value), 8);
                return value;
            }
        }

        public override void NextBytes(byte[] buffer)
        {
            lock (_gate)
            {
                base.NextBytes(buffer);
                _draws++;
                foreach (var value in buffer)
                    Mix(value, 1);
            }
        }

        private int Record(int value)
        {
            _draws++;
            Mix(value, 4);
            return value;
        }

        private void Mix(long value, int bytes)
        {
            unchecked
            {
                for (var i = 0; i < bytes; i++)
                {
                    _digest ^= (ulong)(value >> (8 * i)) & 0xFF;
                    _digest *= FnvPrime;
                }
            }
        }
    }

    /// <summary>一個段落實例拿到的亂數：機制用的段落亂數，以及單獨執行時開場用的亂數。</summary>
    internal sealed class SegmentStreams
    {
        internal SegmentStreams(string key, int occurrence, TracingRandom exercise, Random opening, object owner = null,
            SegmentStreams parent = null)
        {
            Key = key;
            Occurrence = occurrence;
            Exercise = exercise;
            Opening = opening;
            Owner = owner;
            Parent = parent;
        }

        /// <summary>串接時父段落的亂數；根段落為 null。重播時用來判斷段落的範圍（子孫段落不算「下一段」）。</summary>
        internal SegmentStreams Parent { get; }

        /// <summary>索取這組亂數的段落實例（重播檔結尾用來記下該段落實際的選項值）。</summary>
        internal object Owner { get; }

        internal string Key { get; }
        internal int Occurrence { get; }
        internal TracingRandom Exercise { get; }
        internal Random Opening { get; }
    }

    /// <summary>一場模擬的段落亂數來源。同一個段落實例（owner）重複索取時拿到同一組，出現次數不會多算。</summary>
    internal sealed class SegmentRandomSource
    {
        private readonly object _gate = new object();
        private readonly Dictionary<object, SegmentStreams> _byOwner = new Dictionary<object, SegmentStreams>(ReferenceComparer.Instance);
        private readonly Dictionary<string, int> _occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<SegmentStreams> _issued = new List<SegmentStreams>();

        /// <param name="firstOccurrence">
        /// 某個段落鍵第一次發出時從第幾次開始（0 起算）。從段落開始重播時用：
        /// 例如紀錄裡第 3 輪光塵之劍，單獨執行時第一次發出的就要是第 2 次（0 起算）的亂數。
        /// </param>
        internal SegmentRandomSource(int sessionSeed, IReadOnlyDictionary<string, int> firstOccurrence = null)
        {
            SessionSeed = sessionSeed;
            if (firstOccurrence != null)
                foreach (var pair in firstOccurrence)
                    _occurrences[pair.Key ?? string.Empty] = Math.Max(0, pair.Value);
        }

        internal int SessionSeed { get; }

        /// <summary>依發出順序列出本場所有段落的亂數。</summary>
        internal IReadOnlyList<SegmentStreams> Issued
        {
            get
            {
                lock (_gate)
                    return _issued.ToArray();
            }
        }

        internal SegmentStreams Issue(object owner, string segmentKey, SegmentStreams parent = null)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));

            var key = segmentKey ?? string.Empty;
            lock (_gate)
            {
                if (_byOwner.TryGetValue(owner, out var existing))
                    return existing;

                _occurrences.TryGetValue(key, out var occurrence);
                _occurrences[key] = occurrence + 1;
                var streams = new SegmentStreams(key, occurrence,
                    new TracingRandom(SegmentSeeds.Derive(SessionSeed, key, occurrence, SegmentSeeds.ExerciseStream)),
                    new Random(SegmentSeeds.Derive(SessionSeed, key, occurrence, SegmentSeeds.OpeningStream)), owner, parent);
                _byOwner.Add(owner, streams);
                _issued.Add(streams);
                return streams;
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object x, object y) => ReferenceEquals(x, y);

            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
