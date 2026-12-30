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

        // 鐮刀：每人相對衝刺方向的角度。坦前後、補左右、輸出四斜〔攻略〕MMW，誰在哪一側用〔BossMod〕的分配。
        private static readonly double[] ScytheAngle = { 0, 180, 90, -90, 135, -135, 45, -45 };

        /// <summary>這把武器的站位，heading 是衝刺方向。</summary>
        internal static Vector2 Stand(WeaponKind kind, Vector2 weapon, double heading, int slot)
        {
            switch (kind)
            {
                case WeaponKind.Axe:
                    return weapon + Vector2.Normalize(Center - weapon) * 10;
                case WeaponKind.Scythe:
                    return weapon + Direction(heading + ScytheAngle[slot] * Math.PI / 180) * 2.2f;
                default:
                    // 十字的左後與右後：MT 組左、ST 組右。
                    return weapon + Direction(heading + (slot % 2 == 0 ? 135 : -135) * Math.PI / 180) * 7.5f;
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

        /// <summary>四個大漩渦（極武第 3 到第 6 把的位置）各由兩個人往外引〔BossMod〕，和〔FF Logs〕的站位相符。</summary>
        internal static Vector2 Gust(int slot)
        {
            switch (slot)
            {
                case 0: return Ultimate[5] + new Vector2(4.7f, -4.7f);
                case 6: return Ultimate[5] + new Vector2(-4.7f, -4.7f);
                case 2: return Ultimate[2] + new Vector2(-4.9f, -4.4f);
                case 4: return Ultimate[2] + new Vector2(-4.9f, 4.4f);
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
        /// <summary>坦克北排、近戰南排排成方形〔攻略〕MMW；整組往西挪 1.6 公尺，避開還沒爆炸的第三圈〔自訂〕。</summary>
        internal static readonly Vector2[] CometSpread =
        {
            new Vector2(94.4f, 96), new Vector2(102.4f, 96), new Vector2(82, 111.4f), new Vector2(119, 109.9f),
            new Vector2(94.4f, 104), new Vector2(102.4f, 104), new Vector2(82, 88.5f), new Vector2(118, 88.5f)
        };

        /// <summary>第二次：全隊一起順時針走三圈。從離最後一把武器最近的斜角開始，三個點兩兩距離都超過 6。</summary>
        internal static Vector2 Ring(Vector2 weapon, int round)
        {
            // 第三圈落在斜角上，分散時東西南北四個內圈位置才不會踩到。
            var start = new[] { 45, 135, 225, 315 }.OrderBy(angle => Vector2.Distance(Polar(angle + 220, 5), weapon)).First();
            return Polar(start + 220 - 110 * round, 5);
        }
        internal static Vector2 RingStack(Vector2 weapon) => Center - Vector2.Normalize(Ring(weapon, 2) - Center) * 4;
        internal static readonly Vector2[] RingSpread =
        {
            new Vector2(100, 90.3f), new Vector2(109.7f, 100), new Vector2(86, 114), new Vector2(114, 114),
            new Vector2(90.3f, 100), new Vector2(100, 109.7f), new Vector2(86, 86), new Vector2(114, 86)
        };

        // ── 鑄兵之令：轟擊 ──
        internal static readonly Vector2[] AxeStand =
        {
            new Vector2(100, 92), new Vector2(100, 92), new Vector2(86, 105.3f), new Vector2(113.7f, 106.7f),
            new Vector2(94.5f, 103.1f), new Vector2(105.7f, 103.1f), new Vector2(91, 112.6f), new Vector2(107.4f, 112.9f)
        };
        internal static Vector2 ScytheStand(int slot) => slot == 0 ? new Vector2(94.3f, 96.3f) : slot == 1 ? new Vector2(105.7f, 96.3f) : new Vector2(100, 107.4f);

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
        /// <summary>第一輪在斜鄰格等，判定後鑽進第一輪的交點〔攻略〕MMW 初見跑法；攻略是首領那一招打完直接進格，這裡先停在第二輪也安全的地方，練習者的判定位置比畫面晚時才不會被第二輪打到〔自訂〕。傳回等待點、第二輪的位置與交點。</summary>
        internal static Vector2[] Orbital(int[] rows, int[] columns, double facing)
        {
            var cell = new Vector2(Line(columns[0]), Line(rows[0]));
            // 兩段路的時間不同（等待點到第二輪約 1 秒、第二輪到交點 1.5 秒），找比較緊的那一段最寬鬆的組合。
            var grid = Enumerable.Range(-18, 37).SelectMany(x => Enumerable.Range(-18, 37).Select(y => Center + new Vector2(x, y))).ToArray();
            var firsts = grid.Where(spot => !InLines(spot, rows[0], columns[0], 0.7f) && !InFrontOrBack(spot, facing, 0.7f)).ToArray();
            Vector2 InCell(Vector2 spot) => Vector2.Clamp(spot, cell - new Vector2(3.6f), cell + new Vector2(3.6f));
            var best = new[] { cell, cell, cell };
            var cost = double.MaxValue;
            foreach (var second in grid.Where(spot => !InLines(spot, rows[1], columns[1], 0.7f)))
            {
                var last = Vector2.Distance(second, InCell(second)) / 7.2;
                if (last >= cost)
                    continue;
                foreach (var first in firsts)
                {
                    var value = Math.Max(last, Vector2.Distance(first, second) / 4.2) + Vector2.Distance(first, Center) * 0.001;
                    if (value >= cost)
                        continue;
                    cost = value;
                    best = new[] { first, second, InCell(second) };
                }
            }
            return best;
        }
    }
}
