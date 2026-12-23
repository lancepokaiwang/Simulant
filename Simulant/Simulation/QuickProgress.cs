using System;
using System.Collections.Generic;

namespace Simulant.Simulation
{
    // Immutable hand-off from the scheduler to the ACT UI and the overlay.
    internal sealed class QuickProgress
    {
        internal readonly int Phase;
        internal readonly double Origin;

        internal QuickProgress(int phase, double origin)
        {
            Phase = phase;
            Origin = origin;
        }

        internal static int CurrentSection(IReadOnlyList<(string Name, double At)> sections, double now, int start)
        {
            // Direct entry begins a few seconds before the first selected mechanic.
            var index = start;
            for (int i = start + 1; i < sections.Count; i++)
                if (now >= sections[i].At) index = i;
            return index;
        }

        internal static string Label(string name, double elapsed)
        {
            var seconds = (int)Math.Max(0, elapsed);
            var phase = name?.Length >= 2 && name[0] == 'P' && char.IsDigit(name[1])
                ? name.Substring(0, name.StartsWith("P1.5", StringComparison.Ordinal) ? 4 : 2) : "";
            return $"{phase} {seconds / 60:00}:{seconds % 60:00}".TrimStart();
        }
    }
}
