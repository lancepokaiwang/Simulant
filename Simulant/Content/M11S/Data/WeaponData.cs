using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M11S.Data
{
    /// <summary>
    /// 繁中服分支：武器、彗星雨、統治、星軌鏈的幾何與站位。位置取自三場〔FF Logs〕，範圍取自〔BossMod〕，站位照〔攻略〕MMW，
    /// MMW 沒有座標的地方用〔BossMod〕的距離。
    /// </summary>
    internal static class WeaponData
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float AxeRadius = 8, DonutInner = 5, CrossHalfWidth = 5, LineHalfWidth = 3;

        internal static Vector2 Direction(double heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
        internal static double Heading(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);
        private static Vector2 Polar(double degrees, float radius) => Center + Direction(degrees * Math.PI / 180) * radius;

        /// <summary>三把武器離中心 12，順時針排列。基準是西南、北、東〔FF Logs〕；另一種朝向是轉 180 度。</summary>
        internal static Vector2[] Triangle(int first, bool turned)
            => Enumerable.Range(0, 3).Select(i => Polar(new[] { 315, 195, 75 }[(first + i) % 3] + (turned ? 180 : 0), 12)).ToArray();

        /// <summary>極武的六個位置，三場都相同〔FF Logs〕。攻略說繞向有順時針與逆時針兩種，沒有看過另一種。</summary>
        internal static readonly Vector2[] Ultimate =
        {
            new Vector2(106, 110.4f), new Vector2(110.4f, 94), new Vector2(91.1f, 99.2f),
            new Vector2(98.6f, 112.1f), new Vector2(110.6f, 100.1f), new Vector2(100, 88)
        };

        // 鐮刀：每人相對衝刺方向的角度。從前方順時針 MT、D4、H2、D2、ST、D1、H1、D3，站在目標圈上〔攻略〕MMW。
        private static readonly double[] ScytheAngle = { 0, 180, 90, -90, 135, -135, 45, -45 };

        /// <summary>這把武器的站位，heading 是衝刺方向。</summary>
        internal static Vector2 Stand(WeaponKind kind, Vector2 weapon, double heading, int slot)
        {
            switch (kind)
            {
                case WeaponKind.Axe:
                    return weapon + Vector2.Normalize(Center - weapon) * 10;
                case WeaponKind.Scythe:
                    return weapon + Direction(heading + ScytheAngle[slot] * Math.PI / 180) * 2.6f;
                default:
                    // 十字的左後與右後：MT 組左、ST 組右〔攻略〕MMW。圖上離武器約 12 公尺，鐮刀接劍時從對面跑不到，所以站 8 公尺；鐮刀圖上約 4 公尺，也縮到 2.6〔自訂〕。
                    return weapon + Direction(heading + (slot % 2 == 0 ? 135 : -135) * Math.PI / 180) * 8;
            }
        }

        internal static bool Hits(WeaponKind kind, Vector2 weapon, double heading, Vector2 position)
        {
            var offset = position - weapon;
            if (kind == WeaponKind.Axe)
                return offset.Length() <= AxeRadius;
            if (kind == WeaponKind.Scythe)
                return offset.Length() >= DonutInner;
            var forward = Direction(heading);
            float along = Vector2.Dot(offset, forward), across = offset.X * forward.Y - offset.Y * forward.X;
            return Math.Abs(across) <= CrossHalfWidth && Math.Abs(along) <= 40 || Math.Abs(along) <= CrossHalfWidth && Math.Abs(across) <= 40;
        }

        /// <summary>四個大漩渦（極武第 3 到第 6 把的位置）各由兩個人往外引：北 MT、D1，西 H1、D3，東 H2、D4，南 ST、D2〔攻略〕MMW。</summary>
        internal static Vector2 Gust(int slot)
        {
            switch (slot)
            {
                case 0: return Ultimate[5] + new Vector2(4.7f, -4.7f);
                case 4: return Ultimate[5] + new Vector2(-4.7f, -4.7f);
                case 2: return Ultimate[2] + new Vector2(-4.9f, -4.4f);
                case 6: return Ultimate[2] + new Vector2(-4.9f, 4.4f);
                case 7: return Ultimate[4] + new Vector2(4.4f, -4.9f);
                case 3: return Ultimate[4] + new Vector2(4.4f, 4.9f);
                case 5: return Ultimate[3] + new Vector2(4.9f, 4.4f);
                default: return Ultimate[3] + new Vector2(-4.9f, 4.4f);
            }
        }

        // ── 彗星雨 ──
        internal const float CometRadius = 6;
        // 第一次：近戰與坦克一起走，遠程與補師各走一個角落再往內收〔攻略〕MMW。第三圈以後 MMW 沒有座標，往中央靠，讓最後能集合分攤〔自訂〕。
        private static readonly Vector2[] Middle = { new Vector2(100, 101.5f), new Vector2(100, 93), new Vector2(109, 97.7f) };
        private static readonly Vector2[][] Corner =
        {
            new[] { new Vector2(81.5f, 118.2f), new Vector2(89.6f, 118.8f), new Vector2(89.5f, 111.4f) },
            new[] { new Vector2(118.3f, 118.2f), new Vector2(118.9f, 109.9f), new Vector2(111.4f, 109.9f) },
            new[] { new Vector2(81.4f, 81.6f), new Vector2(89.2f, 81), new Vector2(89.5f, 88.5f) },
            new[] { new Vector2(118.5f, 81.6f), new Vector2(110.4f, 81), new Vector2(110.5f, 88.5f) }
        };
        internal static Vector2 Cometite(int slot, int round) => slot == 2 ? Corner[0][round] : slot == 3 ? Corner[1][round] : slot == 6 ? Corner[2][round] : slot == 7 ? Corner[3][round] : Middle[round];

        internal static readonly Vector2 CometStack = new Vector2(100, 103);
        /// <summary>坦克北排、近戰南排排成方形，遠程與補師在四個外角〔攻略〕MMW，座標由影片 357 秒的圖量出。</summary>
        internal static readonly Vector2[] CometSpread =
        {
            new Vector2(93.8f, 94.2f), new Vector2(105.3f, 94.2f), new Vector2(88.4f, 111.8f), new Vector2(111.1f, 111.6f),
            new Vector2(93.8f, 105.7f), new Vector2(105.3f, 105.7f), new Vector2(87.6f, 88.3f), new Vector2(111.6f, 88.3f)
        };

        /// <summary>第二次彗星雨以停在最後一把武器上的首領為中心：back 是往背後（場中）的距離，right 是背對場外時順時針那一側的距離。</summary>
        private static Vector2 BehindBoss(Vector2 weapon, float back, float right)
        {
            var toward = Vector2.Normalize(Center - weapon);
            return weapon + toward * back + new Vector2(-toward.Y, toward.X) * right;
        }
        /// <summary>第二次：全員先在首領背後集合，坦克與近戰順時針繞首領的目標圈，遠程與補師往後退〔攻略〕MMW。每圈的間隔〔自訂〕，要超過 6 公尺。</summary>
        internal static Vector2 Ring(Vector2 weapon, int slot, int round)
        {
            if (slot == 2 || slot == 3 || slot >= 6)
                return BehindBoss(weapon, 5 + 6.8f * round, 0);
            var angle = 110 * round * Math.PI / 180;
            return BehindBoss(weapon, 5 * (float)Math.Cos(angle), 5 * (float)Math.Sin(angle));
        }
        internal static Vector2 RingStack(Vector2 weapon) => BehindBoss(weapon, 8, 0);
        // 坦克在首領前面兩側、近戰在背後兩側，遠程與補師在外圈由左到右 H1、D3、D4、H2〔攻略〕MMW，座標由影片 419 秒的圖量出。
        private static readonly Vector2[] AroundBoss =
        {
            new Vector2(-5.2f, 5.2f), new Vector2(-5.2f, -5.2f), new Vector2(7.6f, 16), new Vector2(14.8f, -12.7f),
            new Vector2(5, 5), new Vector2(5, -5), new Vector2(22.3f, 10.6f), new Vector2(24.4f, -4)
        };
        internal static Vector2 RingSpread(Vector2 weapon, int slot) => BehindBoss(weapon, AroundBoss[slot].X, AroundBoss[slot].Y);

        /// <summary>目標點還在沒爆炸的黃圈裡時，先停在圈外離目標最近的地方，爆炸後再走過去。</summary>
        internal static Vector2 Outside(Vector2 goal, IReadOnlyList<Vector2> circles, float radius)
        {
            bool Clear(Vector2 spot) => Math.Abs(spot.X - Center.X) < 19 && Math.Abs(spot.Y - Center.Y) < 19 && circles.All(center => Vector2.Distance(center, spot) >= radius);
            for (var distance = 0f; distance < 14; distance += 0.25f)
                for (var step = 0; step < 48; step++)
                {
                    var spot = goal + Direction(step * Math.PI / 24) * distance;
                    if (Clear(spot))
                        return spot;
                }
            return goal;
        }

        // ── 鑄兵之令：轟擊 ──
        internal static readonly Vector2[] AxeStand =
        {
            new Vector2(100, 92), new Vector2(100, 92), new Vector2(86, 105.3f), new Vector2(113.7f, 106.7f),
            new Vector2(94.5f, 103.1f), new Vector2(105.7f, 103.1f), new Vector2(91, 112.6f), new Vector2(107.4f, 112.9f)
        };
        internal static Vector2 ScytheStand(int slot) => slot == 0 ? new Vector2(95, 92.8f) : slot == 1 ? new Vector2(105, 92.8f) : new Vector2(100, 107.4f);

        // ── 鑄兵之令：統治 ──
        /// <summary>六道劍痕：落單的一道在 lone 側，另一方向三道，加上兩條對角線。〔FF Logs〕三場相符。</summary>
        internal static (Vector2 Center, double Heading)[] Slashes(int lone)
        {
            var side = new[] { new Vector2(0, -15), new Vector2(15, 0), new Vector2(0, 15), new Vector2(-15, 0) }[lone];
            var vertical = lone % 2 == 0;
            double along = vertical ? 0 : Math.PI / 2, across = vertical ? Math.PI / 2 : 0;
            var step = vertical ? new Vector2(15, 0) : new Vector2(0, 15);
            return new[] { (Center + side, across), (Center, along), (Center + step, along), (Center - step, along), (Center, Math.PI / 4), (Center, -Math.PI / 4) };
        }
        internal static bool InSlash(Vector2 position, (Vector2 Center, double Heading) slash)
        {
            var forward = Direction(slash.Heading);
            var offset = position - slash.Center;
            return Math.Abs(offset.X * forward.Y - offset.Y * forward.X) <= 5 && Math.Abs(Vector2.Dot(offset, forward)) <= 30;
        }
        /// <summary>兩人一組：MT＋D1、ST＋D2 站近的兩格，H1＋D3、H2＋D4 站沒有劍痕的外側〔攻略〕MMW。</summary>
        internal static Vector2 HurricaneStand(int slot, int lone)
        {
            // 以落單在北的情況旋轉。近的兩格用場地方位：MT 組在北或西，ST 組在東或南。
            bool west = slot % 2 == 0, near = slot < 2 || slot == 4 || slot == 5;
            if (near)
                return Center + (lone % 2 == 0 ? new Vector2(west ? -8.5f : 8.5f, 0) : new Vector2(0, west ? -8.5f : 8.5f));
            var local = new Vector2(west ? -7.5f : 7.5f, 17);
            for (var i = 0; i < lone; i++)
                local = new Vector2(-local.Y, local.X);
            return Center + local;
        }

        // ── 星軌鏈 ──
        internal static float Line(int index) => 85 + 10 * index;
        internal static bool InLines(Vector2 position, int row, int column, float margin = 0)
            => Math.Abs(position.Y - Line(row)) <= 5 + margin || Math.Abs(position.X - Line(column)) <= 5 + margin;
        /// <summary>首領面向 facing，前後各一道 90 度扇形。</summary>
        internal static bool InFrontOrBack(Vector2 position, double facing, float margin = 0)
        {
            var forward = Direction(facing);
            var offset = position - Center;
            float along = Math.Abs(Vector2.Dot(offset, forward)), across = Math.Abs(offset.X * forward.Y - offset.Y * forward.X);
            return across <= along + margin * 1.42f;
        }
        /// <summary>
        /// 第一輪在斜鄰格等，首領前後的扇形一打完就鑽進第一輪的交點，留到結束〔攻略〕MMW 初見跑法。
        /// 等待點選避開第一輪與扇形、又離交點最近的地方。傳回等待點與交點。
        /// </summary>
        internal static Vector2[] Orbital(int[] rows, int[] columns, double facing)
        {
            var cell = new Vector2(Line(columns[0]), Line(rows[0]));
            Vector2 InCell(Vector2 spot) => Vector2.Clamp(spot, cell - new Vector2(3.6f), cell + new Vector2(3.6f));
            var first = Enumerable.Range(-36, 73).SelectMany(x => Enumerable.Range(-36, 73).Select(y => Center + new Vector2(x, y) * 0.5f))
                .Where(spot => !InLines(spot, rows[0], columns[0], 0.7f) && !InFrontOrBack(spot, facing, 0.7f))
                .OrderBy(spot => Vector2.Distance(spot, InCell(spot)) + Vector2.Distance(spot, Center) * 0.001).First();
            return new[] { first, InCell(first) };
        }
    }
}
