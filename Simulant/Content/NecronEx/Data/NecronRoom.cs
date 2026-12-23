using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    // TC ACT 2026-12-10 17:57:35–17:58:11. One local instance, no party traffic.
    internal static class NecronRoom
    {
        internal const uint GroupId = 0xB41321;
        internal static readonly uint[] PadSlots = { 0, 8, 16 };
        internal static bool AtEntryHeight(float height) => System.Math.Abs(height + 410) <= 1;
        internal static bool BelowRoom(float height) => height < -412;
        internal static readonly Vector3 Entry = new Vector3(100, -97.5f, -410);
        internal static readonly Vector3 Return = new Vector3(100, 105, 0);
        internal static readonly Vector3[] Pads =
        {
            new Vector3(100, -107.5f, -410),
            new Vector3(95.47f, -119.11f, -387),
            new Vector3(113.51f, -112.8f, -370),
            new Vector3(119.64f, -100.5f, -357),
            new Vector3(130, -100, -337)
        };
        internal static readonly Vector3[] Landings =
        {
            new Vector3(93.59f, -117.61f, -387),
            new Vector3(110.49f, -115.43f, -370),
            new Vector3(118.74f, -103.12f, -357),
            Pads[4]
        };
        internal static bool OnPad(int step, Vector3 position) =>
            step >= 0 && step < Pads.Length && Vector3.DistanceSquared(position, Pads[step]) <= 4;
    }
}
