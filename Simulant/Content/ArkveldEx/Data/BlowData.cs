using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：鎖刃敲打 ×2（先後打首領左右兩側）。技能編號、範圍取自〔BossMod〕，時間、左右與側偏量取自〔FF Logs〕9 場。
    /// 矩形寬 28 公尺、中心偏離首領 7 公尺，所以越過中線 7 公尺以內還是會被打到。
    /// </summary>
    internal static class BlowData
    {
        /// <summary>轉場後讀條短 1 秒，技能編號也不同。</summary>
        internal struct Set
        {
            internal uint Visual, ArmFront, ArmSide, Cleave;
        }

        /// <summary>第一刀。left 是打首領的左側。</summary>
        internal static Set First(bool left, bool late)
            => late ? left ? new Set { Visual = 45081, ArmFront = 45083, ArmSide = 45084, Cleave = 45085 } : new Set { Visual = 45082, ArmFront = 45086, ArmSide = 45087, Cleave = 45088 }
                : left ? new Set { Visual = 43887, ArmFront = 43889, ArmSide = 43890, Cleave = 43891 } : new Set { Visual = 43888, ArmFront = 45077, ArmSide = 45078, Cleave = 43892 };

        /// <summary>第二刀，left 是第二刀打首領的左側。</summary>
        internal static Set Second(bool left, bool late)
            => late ? left ? new Set { Visual = 45089, ArmFront = 45091, ArmSide = 45092, Cleave = 45093 } : new Set { Visual = 45090, ArmFront = 45094, ArmSide = 45095, Cleave = 45096 }
                : left ? new Set { Visual = 43893, ArmFront = 43895, ArmSide = 43896, Cleave = 43897 } : new Set { Visual = 43894, ArmFront = 45079, ArmSide = 45080, Cleave = 43898 };

        // 起讀後的秒數〔FF Logs：9 場中位數〕。
        internal static double SecondVisual(bool late) => late ? 8.07 : 9.08;
        internal static double FirstHit(bool late) => late ? 6.24 : 7.21;
        internal static double SecondHit(bool late) => late ? 10.30 : 11.31;
        internal const double Length = 12.2;
        /// <summary>大矩形不是一起讀就亮，判定前約 1.2 秒才亮〔實戰影片量測，誤差 0.2 秒〕。</summary>
        internal const double OmenLead = 1.2;

        internal const float Offset = 7, CleaveWidth = 28, CleaveLength = 80, ArmLength = 40, ArmWidth = 4;
        private const double ArmTurn = Math.PI / 12;
        internal const string FirstName = "鎖刃敲打第一刀", SecondName = "鎖刃敲打第二刀";

        internal static Strike[] Strikes(Vector2 boss, double heading, bool leftFirst, bool late)
        {
            var first = First(leftFirst, late);
            var second = Second(!leftFirst, late);
            double a = FirstHit(late), b = SecondHit(late), cast = SecondVisual(late) + 0.05;
            return new[]
            {
                Arm(FirstName, first.ArmFront, 0, a - 0.99, 0), Arm(FirstName, first.ArmSide, 0, a - 0.60, Tilt(leftFirst)), Cleave(FirstName, first.Cleave, 0.04, a, leftFirst),
                Arm(SecondName, second.ArmFront, cast, b - 1.02, 0), Arm(SecondName, second.ArmSide, cast, b - 0.62, Tilt(!leftFirst)), Cleave(SecondName, second.Cleave, cast, b, !leftFirst)
            };

            double Tilt(bool left) => left ? ArmTurn : -ArmTurn;
            Strike Arm(string name, uint action, double start, double at, double turn)
                => Strike.Rect(name, action, start, at, boss, heading + turn, ArmLength, ArmWidth);
            Strike Cleave(string name, uint action, double start, double at, bool left)
                => Strike.Rect(name, action, start, at, boss + ArkveldArena.RightOf(heading, left ? -Offset : Offset) - ArkveldArena.Toward(heading, CleaveLength / 2), heading, CleaveLength, CleaveWidth).Lit(OmenLead);
        }

        // 每個人離中線與前後的距離；離中線至少 8.7，比危險範圍多 1.7 公尺〔自訂〕。
        private static readonly (float Side, float Ahead)[] Formation =
        {
            (8.8f, 5), (8.8f, 3), (10.2f, 6.5f), (10.4f, 2), (8.8f, 1), (8.8f, -1), (10.6f, 4.5f), (10.6f, 0.5f)
        };

        /// <summary>站在首領左側或右側的位置。首領貼著場邊時往場內挪。</summary>
        internal static Vector2 Stand(Vector2 boss, double heading, bool left, int slot)
        {
            var (side, ahead) = Formation[slot];
            var line = boss + ArkveldArena.RightOf(heading, left ? -side : side);
            var spots = Enumerable.Range(0, 60).SelectMany(i => new[] { ahead + i * 0.5f, ahead - i * 0.5f }).Select(along => line + ArkveldArena.Toward(heading, along));
            var inside = spots.Where(spot => ArkveldArena.Contains(spot, 1.6f)).Take(1).ToArray();
            if (inside.Length > 0)
                return inside[0];
            // 首領被拉到場邊、這一側幾乎沒有空間時，貼近中線一點。
            line = boss + ArkveldArena.RightOf(heading, left ? -8.2f : 8.2f);
            return spots.OrderBy(spot => Vector2.Distance(spot, ArkveldArena.Center)).First();
        }
    }
}
