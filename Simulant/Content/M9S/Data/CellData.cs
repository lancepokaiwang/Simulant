using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>
    /// 繁中服分支：籠中地獄的塔、籠子與兩種音波。八個方位各有一座塔，分兩次出現，每次四座。
    /// 位置取自〔FF Logs〕，範圍取自〔BossMod〕，站位取自〔攻略：MMW〕（三場紀錄的踩塔順序都相同）。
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

        // 從正北起順時針數的方位。塔之間的空隙是一個 45、兩個 90、一個 135 度，三種順序在三場紀錄的六組塔裡都出現過〔FF Logs〕。
        private static readonly int[][] Shapes = { new[] { 1, 2, 4, 7 }, new[] { 1, 3, 4, 7 }, new[] { 1, 2, 4, 6 } };
        /// <summary>三種形狀，各轉八個角度。</summary>
        internal const int Patterns = 24;

        /// <summary>
        /// 兩組塔的方位，各自從正北起順時針排好。第二組永遠是剩下的四個；八個角度都會出現是〔推論〕。
        /// 不會四正或四斜，也不會連續三個〔攻略：MMW〕。
        /// </summary>
        internal static int[][] Build(int pattern)
        {
            var first = Shapes[pattern / 8].Select(place => (place + pattern) % 8).OrderBy(place => place).ToArray();
            return new[] { first, Enumerable.Range(0, 8).Except(first).ToArray() };
        }

        private static readonly string[] PlaceNames = { "北", "東北", "東", "東南", "南", "西南", "西", "西北" };
        internal static string FirstSetName(int pattern) => string.Join("、", Build(pattern)[0].Select(place => PlaceNames[place]));

        /// <summary>從正北起順時針的角度換成位置。</summary>
        internal static Vector2 At(double degrees, double distance) => M9SArena.Polar(Math.PI - degrees * Math.PI / 180, distance);
        internal static Vector2 Tower(int place) => At(place * 45, Distance);

        /// <summary>踩塔的位置：貼著最寬空隙的兩座站離空隙遠一點，其他站塔中間〔攻略：MMW〕，免得被坦克的扇形掃到。</summary>
        internal static Vector2 TowerSpot(int[] places, int order)
        {
            var wide = Widest(places);
            var away = order == wide ? -1 : order == (wide + 1) % PerSet ? 1 : 0;
            return At(places[order] * 45 + away * EdgeStep, Distance);
        }
        /// <summary>往旁邊讓的角度，約 1.5 公尺〔自訂〕。</summary>
        private const double EdgeStep = 7;

        /// <summary>第一組由 MT 組、第二組由 ST 組踩；從正北起順時針依序是坦克、補師、近戰、遠程。</summary>
        internal static int SlotOf(int set, int order) => order * 2 + set;
        internal static bool IsOnTowers(int slot, int set) => slot % 2 == set;

        private static double Gap(int[] places, int index) => (places[(index + 1) % PerSet] - places[index] + 8) % 8 * 45;
        private static double Middle(int[] places, int index) => (places[index] * 45 + Gap(places, index) / 2) % 360;
        private static int Widest(int[] places) => Enumerable.Range(0, PerSet).OrderByDescending(index => Gap(places, index)).First();

        /// <summary>籠子之間最寬的空隙，從正北起順時針的角度。坦克在這裡吃扇形，四人分攤也在這裡。</summary>
        internal static double WideGap(int[] places) => Middle(places, Widest(places));

        /// <summary>
        /// 擴散音波：把最寬的空隙當成十二點，坦克在十二點，補師在左後（從那裡逆時針的下一個空隙），
        /// 兩名輸出在右後（順時針的下一個空隙）一起分攤〔攻略：MMW〕。
        /// </summary>
        internal static double SpreadGap(int[] places, int slot)
        {
            var wide = Widest(places);
            if (slot < 2)
                return Middle(places, wide);
            for (var step = 1; step < PerSet; step++)
            {
                var index = (wide + (slot < 4 ? PerSet - step : step)) % PerSet;
                if (Gap(places, index) > 60)
                    return Middle(places, index);
            }
            return Middle(places, wide);
        }

        internal static Vector2 SonicSpot(int[] places, int slot, bool shared)
            => At(shared ? WideGap(places) : SpreadGap(places, slot), SonicDistance);
    }
}
