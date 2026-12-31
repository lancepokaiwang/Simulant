using System;

namespace Simulant.Simulation.Runtime
{
    public sealed partial class SimEntityManager
    {
        /// <summary>蓋過 ACT 的同名類別：離線時沒有 ACT 視窗。</summary>
        private static class ActGlobals
        {
            internal static readonly Form oFormActMain = new Form();
            internal static string charName => "YOU";
            internal sealed class Form
            {
                internal void SetEncounter(DateTime time, string attacker, string victim) { }
                internal void EndCombat(bool export) { }
            }
        }
    }
}
