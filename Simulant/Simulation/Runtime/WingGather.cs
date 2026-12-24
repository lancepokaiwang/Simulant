using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Geometry;
using Simulant.Utils;

namespace Simulant.Simulation.Runtime
{
    // 繁中服分支（2026-12-23）：騎士開翅膀（武装戍卫）的時段、範圍與集合點。只算資料，不讀遊戲記憶體。
    internal static class WingGather
    {
        internal const ushort AllyStatus = 1176, PaladinStatus = 1175;
        internal const uint Action = 7385;
        internal const double LeadSeconds = 3;     // 〔自訂〕
        internal const double MergeGap = 4;        // 紀錄裡同一次翅膀每約 3～3.8 秒刷新一次
        internal const double CloseAfterLast = 1;  // 〔推論〕最後一次刷新後約 1 秒收起

        private const float ConeDegrees = 120;     // 同 PaladinActions 的武装戍卫範圍

        // 集合點分前後兩排，前排最多 4 人。排距與角度間隔讓任兩點至少相距 1 米。〔自訂〕
        private const int FrontRowSize = 4;
        private const float FrontRadius = 2.8f;
        private const float BackRadius = 4.2f;
        private const double SpotStepDegrees = 24;

        /// <summary>
        /// 由減傷紀錄推算翅膀開啟時段。<paramref name="times"/> 是同一階段、同一騎士的 1176 時間（可重複、不必排序）；
        /// <paramref name="continues"/> 表示下一階段 0.5 秒內就有 1176，此時最後一段延續到 <paramref name="phaseEnd"/>。
        /// </summary>
        internal static IReadOnlyList<(double Open, double Close)> Episodes(IEnumerable<double> times, bool continues = false, double phaseEnd = 0)
        {
            var episodes = new List<(double Open, double Close)>();
            var open = 0.0;
            var last = 0.0;
            var started = false;

            foreach (var time in times.OrderBy(t => t))
            {
                if (started && time - last > MergeGap)
                {
                    episodes.Add((open, last + CloseAfterLast));
                    started = false;
                }

                if (!started)
                {
                    open = time;
                    started = true;
                }

                last = time;
            }

            if (started)
            {
                var reachesNextPhase = continues && phaseEnd >= last && phaseEnd - last <= MergeGap;
                episodes.Add((open, reachesNextPhase ? phaseEnd : last + CloseAfterLast));
            }

            return episodes;
        }

        /// <summary>隊員是否在翅膀範圍內（騎士背後 120 度、<paramref name="range"/> 米）。站在騎士身上算在內。</summary>
        internal static bool Covers(Vector2 member, Vector2 paladin, double paladinHeading, float range)
            => ActionArea.Cone(range, ConeDegrees).Contains(member, paladin, (float)(paladinHeading + Math.PI));

        /// <summary>第 <paramref name="index"/>（0～6）名隊員的集合點：騎士後方 2～5 米、偏離正後方 40 度以內。</summary>
        internal static Vector2 Spot(int index, int count, Vector2 paladin, double paladinHeading)
        {
            var front = index < FrontRowSize;
            var inRow = front ? Math.Min(count, FrontRowSize) : count - FrontRowSize;
            var slot = front ? index : index - FrontRowSize;
            var offset = (slot - (inRow - 1) / 2.0) * SpotStepDegrees.Deg();
            return paladin + Maths.Polar(front ? FrontRadius : BackRadius, paladinHeading + Math.PI + offset);
        }
    }
}
