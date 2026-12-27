using System;
using System.Numerics;

namespace Simulant.Content.M9S.Data
{
    /// <summary>第一層的場地形狀。</summary>
    internal enum M9SArenaShape
    {
        /// <summary>一般的正方形，邊長 40。</summary>
        Square,
        /// <summary>東西兩側消失，寬 20、長 40。</summary>
        Narrow,
        /// <summary>棺材機第一次前進後，北端到 y=90。</summary>
        Coffin1,
        /// <summary>第二次前進後，北端到 y=100。</summary>
        Coffin2,
        /// <summary>第三次前進後，北端到 y=110。</summary>
        Coffin3,
        /// <summary>圓形，半徑 20。</summary>
        Circle
    }

    /// <summary>繁中服分支：第一層的場地範圍，尺寸與場地效果取自〔BossMod〕。</summary>
    internal static class M9SArena
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal const float HalfSize = 20;
        internal const float NarrowHalfWidth = 10;
        internal const float Radius = 20;
        /// <summary>隊員空閒走動時離邊緣保留的距離〔自訂〕。</summary>
        internal const float IdleMargin = 1.2f;

        /// <summary>可以站的範圍的北端。</summary>
        internal static float NorthEdge(M9SArenaShape shape)
        {
            switch (shape)
            {
                case M9SArenaShape.Coffin1: return 90;
                case M9SArenaShape.Coffin2: return 100;
                case M9SArenaShape.Coffin3: return 110;
                default: return 80;
            }
        }

        internal static bool Contains(Vector2 position, M9SArenaShape shape, float margin = 0)
        {
            if (shape == M9SArenaShape.Circle)
                return Vector2.Distance(position, Center) <= Radius - margin;
            var halfWidth = shape == M9SArenaShape.Square ? HalfSize : NarrowHalfWidth;
            return Math.Abs(position.X - Center.X) <= halfWidth - margin
                && position.Y >= NorthEdge(shape) + margin && position.Y <= Center.Y + HalfSize - margin;
        }

        /// <summary>
        /// 掉出場地。棺材機場地的北側與圓形場地的角落在客戶端裡是傷害地板（dfloor），地面還在，只有變窄的兩側真的消失。
        /// </summary>
        internal static bool Falls(Vector2 position, M9SArenaShape shape)
            => !Contains(position, shape == M9SArenaShape.Square || shape == M9SArenaShape.Circle ? M9SArenaShape.Square : M9SArenaShape.Narrow);

        /// <summary>方位角的單位向量：0 南、π/2 東、π 北。</summary>
        internal static Vector2 Direction(double heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));

        internal static Vector2 Polar(double heading, double radius) => Center + Direction(heading) * (float)radius;

        internal static double HeadingOf(Vector2 position)
        {
            var offset = position - Center;
            return Math.Atan2(offset.X, offset.Y);
        }

        /// <summary>兩個角度的差，-π 到 π。</summary>
        internal static double AngleDifference(double a, double b)
        {
            var difference = (a - b) % (Math.PI * 2);
            if (difference > Math.PI)
                difference -= Math.PI * 2;
            else if (difference <= -Math.PI)
                difference += Math.PI * 2;
            return difference;
        }
    }
}
