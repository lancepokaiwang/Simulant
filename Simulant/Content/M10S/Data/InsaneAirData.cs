using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>滑板標記的內容：斜下是分散、水平是分攤、朝上是死刑〔攻略〕。</summary>
    internal enum BoardMechanic { Spread, Stack, Buster }

    /// <summary>
    /// 繁中服分支：狂浪騰空的標記路線、內容與站位。路線與內容是四場〔FF Logs〕的實際結果：
    /// 深藍北→東北→東、火紅南→西南→西，第四次其中一隻折回中央、另一隻到斜角。
    /// 站位照〔攻略〕MMW：分散時面向場內，由左到右是坦克、補師、遠程、近戰。
    /// </summary>
    internal static class InsaneAirData
    {
        internal const float Spacing = 13, Length = 60, BusterRadius = 6;
        internal const double ConeDegrees = 45;

        private static readonly Vector2[] BluePath = { new Vector2(0, -1), new Vector2(1, -1), new Vector2(1, 0), new Vector2(1, 1) };

        /// <summary>第 round 次標記的位置。centered 表示第四次折回中央的是這一隻。</summary>
        internal static Vector2 Marker(bool red, int round, bool centered)
        {
            if (round == 3 && centered)
                return new Vector2(100, 100);
            var step = BluePath[round] * (red ? -1 : 1);
            return new Vector2(100, 100) + step * Spacing;
        }

        /// <summary>地圖效果的位置：0x0E 是西北，往右再往下排到 0x16 東南（由客戶端的場地資料確認）。</summary>
        internal static byte MarkerIndex(Vector2 marker)
            => (byte)(0x0E + (int)Math.Round((marker.X - 87) / Spacing) + 3 * (int)Math.Round((marker.Y - 87) / Spacing));

        /// <summary>
        /// 紅藍兩條滑板軌跡的地圖效果（場地檔案 rai_blu／rai_red，索引 0x06～0x0D，藍紅交錯、共四種曲線）〔遊戲資料〕。
        /// 曲線的終點決定哪幾種可用：火紅折回中央是第 0、3 種，深藍折回中央是第 1、2 種。
        /// </summary>
        internal static byte TrackIndex(bool red, bool redCentered, bool other)
            => (byte)(0x06 + 2 * (redCentered ? (other ? 3 : 0) : other ? 2 : 1) + (red ? 1 : 0));

        /// <summary>第 round 次標記出現時，軌跡畫到那一段；四次打完收掉〔實戰影片〕。</summary>
        internal static uint TrackState(int round) => new[] { 0x00020001u, 0x00200010u, 0x00800040u, 0x02000100u }[round];
        internal const uint TrackEnd = 0x04000004;

        /// <summary>地圖效果的狀態〔BossMod〕〔cactbot〕。</summary>
        internal static uint MarkerState(bool red, BoardMechanic mechanic)
        {
            switch (mechanic)
            {
                case BoardMechanic.Spread: return red ? 0x02000100u : 0x00020001u;
                case BoardMechanic.Stack: return red ? 0x08000400u : 0x00200010u;
                default: return red ? 0x20001000u : 0x00800040u;
            }
        }

        /// <summary>站位朝哪個方向（度，0 是南、90 是東）：朝場外；中央朝剛離開的那一側；深藍的東南角往北偏，避開火紅第一次留下的火。</summary>
        internal static double Outward(bool red, int round, bool centered)
        {
            if (round == 3 && centered)
                return red ? 270 : 90;
            var blue = new double[] { 180, 135, 90, 115 }[round];
            if (!red)
                return blue;
            return round == 3 ? 225 : (blue + 180) % 360;
        }

        internal static Vector2 Direction(double degrees)
            => new Vector2((float)Math.Sin(degrees * Math.PI / 180), (float)Math.Cos(degrees * Math.PI / 180));

        private static readonly double[] SpreadAngles = { -56, -19, 19, 56 };

        /// <summary>rank：0 坦克、1 補師、2 遠程、3 近戰。</summary>
        internal static Vector2 Stand(bool red, int round, bool centered, BoardMechanic mechanic, int rank)
        {
            var marker = Marker(red, round, centered);
            var outward = Outward(red, round, centered);
            switch (mechanic)
            {
                case BoardMechanic.Spread: return marker + Direction(outward + SpreadAngles[rank]) * 4.7f;
                case BoardMechanic.Stack: return marker + Direction(outward) * 4.2f;
                default:
                    if (rank == 0)
                        return marker + Direction(outward) * 3.2f;
                    // 其他人離開坦克，也離另一隊夠遠：解除後的大圈半徑 15，紀錄裡每次都只炸到自己這隊的四個人〔FF Logs〕。
                    var idle = round == 3 && centered ? marker + Direction(outward) * 10.5f
                        : marker + (round == 3 ? Direction(red ? 120 : 170) : round == 2 ? new Vector2(0, red ? -1 : 1)
                            : Vector2.Normalize(new Vector2(100, 100) - marker)) * 9;
                    return idle + new Vector2(0, (rank - 2) * 0.8f);
            }
        }

        /// <summary>判定後先退出自己放的火。前三次退到標記內側；第四次兩隊離得近，火紅往旁邊退，大圈才不會炸到水組。</summary>
        internal static Vector2 StepBack(bool red, int round, bool centered)
            => Marker(red, round, centered) + (round == 3 && red ? Direction(centered ? 165 : 130) * 5.4f : -Direction(Outward(red, round, centered)) * 4.5f);

        /// <summary>合拉時的站位：坦克在北邊，其他人在南邊。</summary>
        internal static Vector2 Gather(int slot)
            => slot < 2 ? new Vector2(slot == 0 ? 96 : 104, 93) : new Vector2(slot % 2 == 0 ? 96.5f : 104.5f, slot < 4 ? 106 : 103);

        /// <summary>
        /// 集合點往東移多少：原位有火，或大家走過去要貼著火繞時，改到東側。
        /// 貼著扇形火的尖端走，遊戲內的位置誤差就足以踩到〔2026-12-30 遊戲日誌〕。
        /// </summary>
        internal static float GatherShift(Func<Vector2, bool> burning, Func<int, Vector2> from)
        {
            int Trouble(float shift) => Enumerable.Range(0, 8).Sum(slot =>
            {
                Vector2 start = from(slot), spot = Gather(slot) + new Vector2(shift, 0);
                return burning(spot) ? 100 : Enumerable.Range(1, 19).Any(i => burning(Vector2.Lerp(start, spot, i / 20f))) ? 1 : 0;
            });
            return Trouble(9) < Trouble(0) ? 9 : 0;
        }

        internal sealed class Pattern
        {
            internal BoardMechanic[] Blue, Red;
            /// <summary>第四次折回中央的是火紅（否則是深藍）。</summary>
            internal bool RedCentered;
        }

        private static Pattern Parse(string blue, string red, bool redCentered) => new Pattern
        {
            Blue = blue.Select(Read).ToArray(), Red = red.Select(Read).ToArray(), RedCentered = redCentered
        };
        private static BoardMechanic Read(char value) => value == '散' ? BoardMechanic.Spread : value == '攤' ? BoardMechanic.Stack : BoardMechanic.Buster;

        /// <summary>第一次狂浪騰空：四場〔FF Logs〕看到三種組合，只從這三種抽。折回中央的四場都是火紅。</summary>
        internal static readonly Pattern[] First =
        {
            Parse("散攤散死", "死散攤散", true), Parse("攤散死攤", "散死散攤", true), Parse("散死散攤", "散攤散死", true)
        };
        /// <summary>第二次：兩隻每次的內容都相同；四場看到三種順序，折回中央的兩隻各兩場。</summary>
        internal static readonly Pattern[] Second =
            new[] { "散死散攤", "散攤散死", "散攤死散" }.SelectMany(order => new[] { true, false }.Select(centered => Parse(order, order, centered))).ToArray();

        /// <summary>選項的名稱，順序和上面兩組相同。</summary>
        internal static readonly string[] FirstNames = First.Select(pattern => $"深藍{Spell(pattern.Blue)}，火紅{Spell(pattern.Red)}").ToArray(),
            SecondNames = Second.Select(pattern => $"{Spell(pattern.Red)}，{(pattern.RedCentered ? "火紅" : "深藍")}折回中央").ToArray();
        private static string Spell(BoardMechanic[] mechanics)
            => string.Concat(mechanics.Select(mechanic => mechanic == BoardMechanic.Spread ? "散" : mechanic == BoardMechanic.Stack ? "攤" : "死"));

        /// <summary>火紅留下的火：分散與分攤各留一道 45 度扇形，死刑留圓圈〔BossMod〕〔推論：依圓形火只有一個〕。</summary>
        internal static bool OnConeFire(Vector2 position, Vector2 origin, double heading) => WaveData.InCone(position, origin, heading, ConeDegrees);

        internal static double[] Baited(Vector2 marker, IEnumerable<Vector2> nearest)
            => nearest.Select(position => Math.Atan2(position.X - marker.X, position.Y - marker.Y)).ToArray();
    }
}
