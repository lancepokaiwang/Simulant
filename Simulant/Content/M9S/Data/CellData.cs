using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：籠中地獄的塔、籠子與兩種音波。八個方位各有一座塔，分兩次出現，每次四座。
    /// 位置取自〔FF Logs〕，範圍取自〔BossMod〕，站位取自〔攻略〕（wtfdig 的 toxic 打法；三場紀錄的踩塔順序都相同）。
    /// </summary>
    internal static class CellData
    {
        internal const int Sets = 2, PerSet = 4;
        internal const float Distance = 12, TowerRadius = 4;
        internal const float WideCone = 100, NarrowCone = 45, ConeLength = 40;
        /// <summary>等待與引導音波時離中央多遠〔FF Logs：4.5～7.5〕。</summary>
        internal const float SonicDistance = 6;
        /// <summary>踩過塔的人帶著後遺症的時間；期間再踩一次會陣亡〔FF Logs、狀態說明〕。</summary>
        internal const double AfterEffect = 25;
        internal const double LashFirst = 2.62, LashInterval = 2.985;
        internal const double CellAppear = 0.44, CellTargetable = 1.55;

        /// <summary>籠子從出現到被打倒的秒數，順序是坦克、補師、近戰、遠程，取自該場紀錄。</summary>
        internal static readonly double[][] DownAfterHit =
        {
            new[] { 7.5, 14.2, 15.6, 10.6 },
            new[] { 13.7, 11.3, 10.3, 14.6 }
        };

        // 從正北起順時針數的方位。紀錄的第一組是東北、東、南、西北，第二組是剩下的四個。
        private static readonly int[] LoggedSet = { 1, 2, 4, 7 };

        /// <summary>
        /// 兩組塔的方位，各自從正北起順時針排好。
        /// 三場紀錄都是同一個形狀轉不同角度，第二組永遠是剩下的四個；八個角度都會出現是〔推論〕。
        /// </summary>
        internal static int[][] Build(int turn)
        {
            var first = LoggedSet.Select(place => (place + turn) % 8).OrderBy(place => place).ToArray();
            return new[] { first, Enumerable.Range(0, 8).Except(first).ToArray() };
        }

        private static readonly string[] PlaceNames = { "北", "東北", "東", "東南", "南", "西南", "西", "西北" };
        internal static string FirstSetName(int turn) => string.Join("、", Build(turn)[0].Select(place => PlaceNames[place]));

        /// <summary>從正北起順時針的角度換成位置。</summary>
        internal static Vector2 At(double degrees, double distance) => M9SArena.Polar(Math.PI - degrees * Math.PI / 180, distance);
        internal static Vector2 Tower(int place) => At(place * 45, Distance);

        /// <summary>第一組由 MT 組、第二組由 ST 組踩；從正北起順時針依序是坦克、補師、近戰、遠程。</summary>
        internal static int SlotOf(int set, int order) => order * 2 + set;
        internal static bool IsOnTowers(int slot, int set) => slot % 2 == set;

        private static double Gap(int[] places, int index) => (places[(index + 1) % PerSet] - places[index] + 8) % 8 * 45;
        private static double Middle(int[] places, int index) => (places[index] * 45 + Gap(places, index) / 2) % 360;
        private static int Widest(int[] places) => Enumerable.Range(0, PerSet).OrderByDescending(index => Gap(places, index)).First();

        /// <summary>籠子之間最寬的空隙，從正北起順時針的角度。坦克在這裡吃扇形，四人分攤也在這裡。</summary>
        internal static double WideGap(int[] places) => Middle(places, Widest(places));

        /// <summary>擴散音波：坦克在最寬的空隙，補師在順時針下一個空隙，兩名輸出在逆時針下一個空隙一起分攤。</summary>
        internal static double SpreadGap(int[] places, int slot)
        {
            var wide = Widest(places);
            if (slot < 2)
                return Middle(places, wide);
            for (var step = 1; step < PerSet; step++)
            {
                var index = (wide + (slot < 4 ? step : PerSet - step)) % PerSet;
                if (Gap(places, index) > 60)
                    return Middle(places, index);
            }
            return Middle(places, wide);
        }

        internal static Vector2 SonicSpot(int[] places, int slot, bool shared)
            => At(shared ? WideGap(places) : SpreadGap(places, slot), SonicDistance);
    }
}
