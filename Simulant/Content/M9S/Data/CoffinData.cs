using System;
using System.Linq;
using System.Numerics;
using Simulant.Content.HeavyweightShared;

namespace Simulant.Content.M9S.Data
{
    /// <summary>繁中服分支：棺材機場地的電鋸與半月斬。位置與範圍取自〔FF Logs〕與〔BossMod〕。</summary>
    internal static class CoffinData
    {
        internal const int Rounds = 3;
        internal static readonly float[] LaneX = { 92.5f, 97.5f, 102.5f, 107.5f };
        internal const float LaneWidth = 5;
        internal static readonly float[] SawLength = { 32, 22, 12 };
        internal static readonly uint[] SawAction = { 45928, 45929, 45930 };
        /// <summary>
        /// 前進打到的範圍的北端，往南 10 公尺，剛好打到前進後的場地北端 90／100／110。
        /// 〔FF Logs〕第一次前進時有三名隊員站在 y=91 沒被打到；用棺材機停下的位置 85 當起點會多打半排。
        /// </summary>
        internal static readonly float[] AdvanceOriginY = { 80, 90, 100 };
        internal const float AdvanceLength = 10, AdvanceWidth = 20;
        /// <summary>棺材機每次前進前的位置；前進後往南 10 公尺。</summary>
        internal static readonly float[] MachineY = { 75, 85, 95 };
        internal static readonly M9SArenaShape[] Shapes = { M9SArenaShape.Coffin1, M9SArenaShape.Coffin2, M9SArenaShape.Coffin3 };

        /// <summary>
        /// 首領放半月斬的位置與面向：前兩輪在左右兩側各一次，先哪一側是隨機的〔FF Logs：兩場先東、一場先西〕；第三、四輪都在最南側。
        /// </summary>
        internal static (Vector2 Position, double Heading) BossSpot(int round, bool eastFirst)
            => round >= 2 ? (new Vector2(100, 121.8f), Math.PI)
                : (round == 0) == eastFirst ? (new Vector2(112, round == 0 ? 100 : 110), -Math.PI / 2) : (new Vector2(88, round == 0 ? 100 : 110), Math.PI / 2);

        /// <summary>
        /// 四條電鋸的場地效果（播放、保存），每前進一次換一組：前進、出招、收掉。
        /// 前進（180 格）是「點火、5.3 秒後往前衝、熄火」的整段動畫，要在棺材機前進起讀時播；
        /// 出招（210 格）一開始就換成藍火，5 秒時衝出去〔遊戲資料〕〔實戰影片〕。前進播得太晚會蓋掉藍火。
        /// 取自國際服客戶端的動畫清單 saw1_10m_a／20m_a／30m_a、saw1_push_*、saw1_off_*；第一輪和〔BossMod〕記下的值相同。
        /// </summary>
        internal const uint FirstSawSlot = 0x09;
        internal static readonly (ushort Play, ushort Save)[] SawMove = { (0x20, 0x10), (0x80, 0x40), (0x200, 0x100) };
        internal static readonly (ushort Play, ushort Save)[] SawPush = { (0x400, 0x10), (0x800, 0x40), (0x1000, 0x100) };
        /// <summary>尖嘯命中、場地變窄時出現的電鋸牆，還沒點火〔遊戲資料：saw1_default_a〕〔實戰影片〕。</summary>
        internal static readonly (ushort Play, ushort Save) SawAppear = (0x2, 0x1);
        // 另有 saw1_40m_a（0x8），9.3 秒時才往前衝，和最後一次前進的 5 秒讀條對不上，用途查不到，不播。
        /// <summary>電鋸與半月斬第一刀的地面範圍在起讀 4 秒後才亮，第二刀是 7 秒〔實戰影片：兩次半月斬、兩批電鋸相同〕。</summary>
        internal const float OmenDelay = 4, SecondCutOmenDelay = 7;
        internal static readonly (ushort Play, ushort Save) SawOffAfterLastRound = (0x8000, 0x4);

        /// <summary>第一批電鋸的四種組合（紀錄出現過外外與交錯），第二批是另外兩條〔BossMod〕。</summary>
        internal static readonly int[][] FirstSaws = { new[] { 0, 3 }, new[] { 1, 2 }, new[] { 0, 2 }, new[] { 1, 3 } };
        internal static int[] OtherSaws(int[] first) => Enumerable.Range(0, 4).Except(first).ToArray();

        internal static float SawOriginY(int round) => M9SArena.NorthEdge(Shapes[round]);
        internal static bool InSaw(float x, int lane, float margin) => Math.Abs(x - LaneX[lane]) < LaneWidth / 2 + margin;

        // ── 半月斬 ──
        internal const float HalfMoonRadius = 60;
        /// <summary>大範圍時，扇形會多蓋過中線 4 公尺〔BossMod〕。</summary>
        internal const float LargeOverlap = 4;

        /// <summary>這一刀打的方向：首領的左邊是面向加 90 度。</summary>
        internal static double CleaveHeading(double bossHeading, bool leftFirst, bool firstCut)
            => bossHeading + (leftFirst == firstCut ? Math.PI / 2 : -Math.PI / 2);

        internal static Vector2 CleaveOrigin(Vector2 boss, double cleaveHeading, bool large)
            => large ? boss - M9SArena.Direction(cleaveHeading) * LargeOverlap : boss;

        internal static bool InCleave(Vector2 position, Vector2 boss, double cleaveHeading, bool large, float margin)
            => Vector2.Dot(position - CleaveOrigin(boss, cleaveHeading, large), M9SArena.Direction(cleaveHeading)) > -margin;

        internal static uint CleaveCast(bool leftFirst, bool large) => leftFirst ? (large ? 45903u : 45902u) : large ? 45905u : 45904u;
        internal static uint CleaveAction(bool leftFirst, bool firstCut, bool large)
            => (leftFirst ? 45943u : 45947u) + (large ? 2u : 0u) + (firstCut ? 0u : 1u);

        /// <summary>
        /// 兩刀各自的安全點。saws 為 null 時沒有電鋸。離範圍的距離先留 1.2 公尺，擠不下時依序縮小；完全沒有時為 null。
        /// </summary>
        internal static (Vector2 First, Vector2 Second)? Solve(Vector2 near, M9SArenaShape shape, Vector2 boss, double bossHeading,
            bool leftFirst, bool large, int[] saws)
        {
            foreach (var margin in new[] { 1.2f, 0.8f, 0.4f, 0.1f })
            {
                bool Safe(Vector2 position, bool firstCut)
                    => M9SArena.Contains(position, shape, margin)
                        && !InCleave(position, boss, CleaveHeading(bossHeading, leftFirst, firstCut), large, margin)
                        && (saws == null || (firstCut ? saws : OtherSaws(saws)).All(lane => !InSaw(position.X, lane, margin)));

                var found = SafeSpotFinder.NearestPair(near, M9SArena.Center, M9SArena.HalfSize,
                    position => Safe(position, true), position => Safe(position, false));
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
