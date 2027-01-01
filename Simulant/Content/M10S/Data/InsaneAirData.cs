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

        /// <summary>滑一段的時間：到位前 1.7 秒開始〔FF Logs：四場 64 段〕。</summary>
        internal const double GlideTime = 1.7;

        // 火紅的兩條軌跡：起點東南角 → 南 → 西南 → 西 → 中央或西北角。每段依時間平均取七點，由四場的座標擬合（誤差中位數約 0.5 公尺）〔FF Logs〕。
        // 深藍是另一條轉 180 度。第一條是場地檔案的第 0、2 種曲線，第二條是第 1、3 種〔遊戲資料：曲線經過的格子〕。
        private static readonly Vector2[][][] RedTracks =
        {
            new[]
            {
                new[] { new Vector2(116.0f, 111.8f), new Vector2(119.2f, 106.2f), new Vector2(116.1f, 100.9f), new Vector2(110.5f, 101.3f), new Vector2(107.2f, 106.8f), new Vector2(104.4f, 111.2f), new Vector2(101.0f, 113.0f) },
                new[] { new Vector2(96.6f, 112.1f), new Vector2(92.7f, 106.5f), new Vector2(88.2f, 100.6f), new Vector2(83.2f, 101.6f), new Vector2(80.5f, 106.7f), new Vector2(83.3f, 111.3f), new Vector2(86.2f, 112.9f) },
                new[] { new Vector2(91.9f, 112.2f), new Vector2(96.7f, 109.4f), new Vector2(99.6f, 103.7f), new Vector2(98.2f, 95.8f), new Vector2(92.4f, 93.6f), new Vector2(88.8f, 95.6f), new Vector2(87.2f, 99.0f) },
                new[] { new Vector2(87.0f, 102.6f), new Vector2(90.6f, 108.9f), new Vector2(97.6f, 112.5f), new Vector2(104.5f, 111.1f), new Vector2(106.5f, 106.6f), new Vector2(104.6f, 102.2f), new Vector2(101.5f, 100.2f) },
                new[] { new Vector2(87.8f, 103.0f), new Vector2(93.1f, 106.0f), new Vector2(99.1f, 102.4f), new Vector2(99.5f, 95.4f), new Vector2(96.1f, 89.5f), new Vector2(91.4f, 87.6f), new Vector2(88.6f, 87.2f) }
            },
            new[]
            {
                new[] { new Vector2(112.4f, 108.7f), new Vector2(110.0f, 103.7f), new Vector2(103.6f, 99.9f), new Vector2(96.6f, 101.7f), new Vector2(93.6f, 107.4f), new Vector2(95.5f, 111.1f), new Vector2(98.8f, 112.9f) },
                new[] { new Vector2(103.9f, 111.9f), new Vector2(106.1f, 106.3f), new Vector2(101.9f, 100.9f), new Vector2(96.0f, 99.9f), new Vector2(90.1f, 103.8f), new Vector2(87.6f, 108.7f), new Vector2(87.1f, 112.1f) },
                new[] { new Vector2(88.1f, 116.5f), new Vector2(94.1f, 119.2f), new Vector2(99.3f, 116.1f), new Vector2(98.7f, 110.8f), new Vector2(91.5f, 107.4f), new Vector2(87.7f, 104.5f), new Vector2(87.1f, 101.5f) },
                new[] { new Vector2(87.5f, 97.6f), new Vector2(91.0f, 91.8f), new Vector2(97.3f, 87.5f), new Vector2(103.9f, 88.2f), new Vector2(106.5f, 92.7f), new Vector2(104.1f, 97.4f), new Vector2(100.8f, 99.8f) },
                new[] { new Vector2(87.1f, 97.5f), new Vector2(91.8f, 92.4f), new Vector2(98.0f, 87.8f), new Vector2(98.3f, 82.8f), new Vector2(93.9f, 80.7f), new Vector2(88.9f, 82.3f), new Vector2(86.9f, 85.1f) }
            }
        };

        // 起點，與四次到位時的面向（度）；最後兩個是折回中央與到斜角。
        private static readonly double[][] RedHeadings = { new double[] { 90, -90, 90, 0, -90, -90 }, new double[] { 180, 90, 0, 180, -90, 0 } };

        // 深藍走的是火紅另一條軌跡的對稱。
        private static int RedTrack(bool red, bool redCentered, bool other)
            => ((TrackIndex(true, redCentered, other) - 0x07) / 2 % 2 == 0) == red ? 0 : 1;

        private static double Turned(bool red, double degrees) => (degrees + (red ? 0 : 180)) * Math.PI / 180;

        /// <summary>在起點讀條時的面向。</summary>
        internal static double StartHeading(bool red, bool redCentered, bool other) => Turned(red, RedHeadings[RedTrack(red, redCentered, other)][0]);

        /// <summary>滑到第 round 次標記的路線（最後一點是標記）與到位後的面向。</summary>
        internal static (Vector2[] Path, double Heading) Glide(bool red, int round, bool redCentered, bool other)
        {
            var centered = redCentered == red;
            var track = RedTrack(red, redCentered, other);
            var leg = round == 3 && !centered ? 4 : round;
            return (RedTracks[track][leg].Select(point => red ? point : new Vector2(200, 200) - point).Append(Marker(red, round, centered)).ToArray(),
                Turned(red, RedHeadings[track][leg + 1]));
        }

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
