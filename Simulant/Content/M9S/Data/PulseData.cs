using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Content.HeavyweightShared;

namespace Simulant.Content.M9S.Data
{
    /// <summary>繁中服分支：粉碎脈衝的落點與閃避位置。每次出現時場地都是圓形。只有計算，不碰遊戲。</summary>
    internal static class PulseData
    {
        internal const float Radius = 5;
        /// <summary>前兩次與之後各有幾個圓〔FF Logs：三場〕。</summary>
        internal const int Few = 6, Many = 8;
        private const float Reach = 17;

        /// <summary>在圓形場地裡隨機放，互不重疊；放不下就整組重來。</summary>
        internal static Vector2[] Place(int count, Random random)
        {
            while (true)
            {
                var places = new List<Vector2>();
                for (var attempt = 0; attempt < 200 && places.Count < count; attempt++)
                {
                    var position = M9SArena.Polar(random.NextDouble() * Math.PI * 2, Reach * Math.Sqrt(random.NextDouble()));
                    if (places.All(other => Vector2.Distance(position, other) >= Radius * 2))
                        places.Add(position);
                }
                if (places.Count == count)
                    return places.ToArray();
            }
        }

        /// <summary>離目前位置最近的空隙。圓互不重疊，空隙一定走得到（單元測試確認）。</summary>
        internal static Vector2? SafeSpot(Vector2 from, IReadOnlyList<Vector2> places)
        {
            foreach (var margin in new[] { 0.8f, 0.5f, 0.3f })
            {
                var spot = SafeSpotFinder.Nearest(from, M9SArena.Center, M9SArena.HalfSize, position => M9SArena.Contains(position, M9SArenaShape.Circle, 1)
                    && places.All(place => Vector2.Distance(position, place) >= Radius + margin));
                if (spot != null)
                    return spot;
            }
            return null;
        }
    }
}
