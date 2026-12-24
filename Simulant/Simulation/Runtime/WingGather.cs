using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Simulation.Geometry;
using Simulant.Utils;

namespace Simulant.Simulation.Runtime
{
    /// <summary>集合中的隊員這次更新該做什麼：不參加、留在原地（或繼續目前的走位）、走到集合點。</summary>
    internal enum WingGatherStep { Leave, Wait, Go }

    /// <summary>
    /// 只演出、不集合的翅膀開著時，讓騎士不移動、不轉向、不出手。和停手時段（BehaviorQuietWindow）分開記，
    /// 翅膀提前收起時才能只解除自己的，不影響機制要求的停手。收起時要指明是哪一次翅膀，比它晚開的不受影響。
    /// 可變 struct，只能直接在欄位上呼叫。
    /// </summary>
    internal struct WingHold
    {
        private object _owner;

        internal bool Active => _owner != null;

        internal void Open(object owner) => _owner = owner;

        internal void Close(object owner)
        {
            if (ReferenceEquals(_owner, owner))
                _owner = null;
        }
    }

    // 繁中服分支（2026-12-23）：騎士開翅膀（武装戍卫）的時段、範圍與集合點。只算資料，不讀遊戲記憶體。
    internal static class WingGather
    {
        internal const ushort AllyStatus = 1176, PaladinStatus = 1175;
        internal const uint Action = 7385;
        internal const double LeadSeconds = 3;     // 〔自訂〕
        internal const double MergeGap = 4;        // 〔FF Logs〕紀錄裡同一次翅膀每約 3～3.8 秒刷新一次
        internal const double CloseAfterLast = 1;  // 〔推論〕最後一次刷新後約 1 秒收起

        internal const float SpotSlack = 1.5f;     // 〔自訂〕離集合點超過這個距離才換位，騎士小幅轉動時不追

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

        /// <summary>
        /// 可以站的集合點。原本的點不能站（例如在場外）時，沿同一個方向往騎士靠近再找；都不能站時傳回 false。
        /// </summary>
        internal static bool TrySpot(int index, int count, Vector2 paladin, double paladinHeading, Func<Vector2, bool> canStand, out Vector2 spot)
        {
            var full = Spot(index, count, paladin, paladinHeading);
            foreach (var scale in new[] { 1f, 0.75f, 0.5f, 0.25f })
            {
                spot = scale == 1 ? full : paladin + (full - paladin) * scale;
                if (canStand(spot))
                    return true;
            }

            spot = full;
            return false;
        }

        /// <summary>要不要換位：已經不在翅膀後方，或離集合點超過 <see cref="SpotSlack"/>。正在走的人傳目的地。</summary>
        internal static bool OffSpot(Vector2 member, Vector2 spot, Vector2 paladin, double paladinHeading)
            => Vector2.Distance(member, spot) > SpotSlack || !Covers(member, paladin, paladinHeading, BackRadius + SpotSlack);

        /// <summary>
        /// 集合的優先順序：拿著可攻擊首領的一仇時不參加；機制走位、停手等（<paramref name="busy"/>）優先於集合，做完再歸隊。
        /// </summary>
        internal static WingGatherStep NextStep(bool holdsBoss, bool busy, bool offSpot)
            => holdsBoss ? WingGatherStep.Leave : !busy && offSpot ? WingGatherStep.Go : WingGatherStep.Wait;

        /// <summary>
        /// 模擬騎士要不要為了機制走位收起翅膀。閒晃、回近戰等可取消的走位（<paramref name="optionalMove"/>）
        /// 與機制前先回近戰的停留點（<paramref name="staging"/>）都不算。
        /// </summary>
        /// <param name="mustRun">目前的走位已經到了該出發的時刻；已經到位時為 false。</param>
        internal static bool ClosesForMechanic(bool open, bool optionalMove, bool staging, bool mustRun)
            => open && mustRun && !optionalMove && !staging;

        /// <summary>同一個擁有者再次開始集合時的開翅膀時刻：同一名騎士已經開著的翅膀不會因此變回還沒開。</summary>
        internal static double RenewedOpenAt(double current, double requested, bool samePaladin)
            => samePaladin ? Math.Min(current, requested) : requested;
    }
}
