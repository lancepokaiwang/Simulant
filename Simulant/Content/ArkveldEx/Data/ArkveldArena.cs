using System;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Data
{
    /// <summary>
    /// 繁中服分支：極 護鎖刃龍狩獵戰的場地與方向。不依賴遊戲，測試專案直接連結這個檔案。
    /// 座標 x 往東、y 往南；面向 0 是南、π/2 是東。
    /// </summary>
    internal static class ArkveldArena
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        /// <summary>圓形場地的半徑〔BossMod〕；9 場裡活著的人離中心最遠約 20.0〔FF Logs〕。外圈是傷害地板〔遊戲資料：dmfld〕。</summary>
        internal const float Radius = 20;

        internal static bool Contains(Vector2 position, float margin) => Vector2.Distance(position, Center) <= Radius - margin;

        internal static Vector2 Toward(double heading, float distance = 1) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * distance;
        /// <summary>面向 heading 時的右手邊。</summary>
        internal static Vector2 RightOf(double heading, float distance = 1) => new Vector2(-(float)Math.Cos(heading), (float)Math.Sin(heading)) * distance;
        internal static double HeadingOf(Vector2 from, Vector2 to) => Math.Atan2(to.X - from.X, to.Y - from.Y);
        /// <summary>兩個方向的差，−π 到 π。</summary>
        internal static double Turn(double from, double to) => Math.IEEERemainder(to - from, 2 * Math.PI);

        /// <summary>場邊八方：0 是北，順時針每格 45 度。首領跳過去時離中心 20 公尺〔FF Logs〕。</summary>
        internal static Vector2 Edge(int direction, float distance = Radius) => Center + Toward(Math.PI - direction * Math.PI / 4, distance);

        /// <summary>以場地中心為軸順時針轉 quarter × 45 度。</summary>
        internal static Vector2 Rotate(Vector2 position, int eighths)
        {
            var offset = position - Center;
            var angle = eighths * Math.PI / 4;
            var (sin, cos) = ((float)Math.Sin(angle), (float)Math.Cos(angle));
            return Center + new Vector2(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
        }
    }

    internal enum StrikeShape { Circle, Ring, Rect, Fan }

    /// <summary>一次範圍攻擊：什麼時候起讀、什麼時候判定、打哪裡。時間是該招起讀後的秒數。</summary>
    internal sealed class Strike
    {
        internal string Name;
        internal uint Action;
        /// <summary>起讀時間；瞬發的和 <see cref="At"/> 相同。</summary>
        internal double Cast;
        internal double At;
        internal StrikeShape Shape;
        internal Vector2 Origin;
        internal double Heading;
        /// <summary>圓與扇形的半徑、圓環的外徑、直線的長度。</summary>
        internal float Size;
        /// <summary>圓環的內徑、直線的寬度、扇形的角度。</summary>
        internal float Width;

        /// <summary>地面範圍在判定前幾秒才亮；0 是一起讀就亮。</summary>
        internal double Lead;

        internal bool Instant => At - Cast < 0.05;
        internal float OmenDelay => Lead > 0 ? (float)Math.Max(0, At - Cast - Lead) : 0;

        /// <summary>打不打得到。margin 是額外保留的距離，走位用正數。</summary>
        internal bool Hits(Vector2 position, float margin = 0)
        {
            var offset = position - Origin;
            var distance = offset.Length();
            switch (Shape)
            {
                case StrikeShape.Circle:
                    return distance <= Size + margin;
                case StrikeShape.Ring:
                    return distance <= Size + margin && distance >= Width - margin;
                case StrikeShape.Rect:
                    var forward = ArkveldArena.Toward(Heading);
                    var along = Vector2.Dot(offset, forward);
                    return along >= -margin && along <= Size + margin && Math.Abs(offset.X * forward.Y - offset.Y * forward.X) <= Width / 2 + margin;
                default:
                    if (distance > Size + margin)
                        return false;
                    var turn = Math.Abs(ArkveldArena.Turn(Heading, ArkveldArena.HeadingOf(Vector2.Zero, offset)));
                    var half = Width * Math.PI / 360;
                    return turn <= half || distance <= margin || turn - half < Math.PI / 2 && distance * Math.Sin(turn - half) <= margin;
            }
        }

        internal static Strike Circle(string name, uint action, double cast, double at, Vector2 center, float radius)
            => new Strike { Name = name, Action = action, Cast = cast, At = at, Shape = StrikeShape.Circle, Origin = center, Size = radius };
        internal static Strike Ring(string name, uint action, double cast, double at, Vector2 center, float inner, float outer)
            => new Strike { Name = name, Action = action, Cast = cast, At = at, Shape = StrikeShape.Ring, Origin = center, Size = outer, Width = inner };
        internal static Strike Rect(string name, uint action, double cast, double at, Vector2 origin, double heading, float length, float width)
            => new Strike { Name = name, Action = action, Cast = cast, At = at, Shape = StrikeShape.Rect, Origin = origin, Heading = heading, Size = length, Width = width };
        internal static Strike Fan(string name, uint action, double cast, double at, Vector2 origin, double heading, float radius, float degrees)
            => new Strike { Name = name, Action = action, Cast = cast, At = at, Shape = StrikeShape.Fan, Origin = origin, Heading = heading, Size = radius, Width = degrees };

        /// <summary>地面範圍晚亮的招式。</summary>
        internal Strike Lit(double lead)
        {
            Lead = lead;
            return this;
        }

        internal Strike Delayed(double seconds)
        {
            var copy = (Strike)MemberwiseClone();
            copy.Cast += seconds;
            copy.At += seconds;
            return copy;
        }
    }
}
