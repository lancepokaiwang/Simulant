using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    internal static class CrystalWaveRoute
    {
        // 第二組從南面起攻。先靠近白圈的進場側，避免走到圓心後才折返。
        internal static Vector2 Approach(Vector2 wait, Vector2 puddle)
        {
            var delta = wait - puddle;
            return delta.LengthSquared() < 1 ? puddle : puddle + Vector2.Normalize(delta) * 0.7f;
        }

        // 南起第二道覆蓋 Y=100..110。先過線，再於 39.92 秒開始橫移去回返點。
        internal static readonly Vector2 SouthStage = new Vector2(100, 114);
        internal const float SouthStageRadius = 0.35f;

        internal static Vector2 SouthExit(Vector2 position)
            => new Vector2(position.X, 106);

        internal static double ExitArrival(double now)
            => System.Math.Max(now + 0.05, 37.25);
    }
}
