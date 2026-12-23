using Simulant.Content.NecronEx.Data;
using Simulant.Game;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.NecronEx.Presets
{
    internal abstract partial class NecronPreset
    {
        protected void AddSequenceDialogue(Func<double, SimTimeline> stage, Func<double, double> map,
            double start, double end, Func<bool> defeated)
        {
            foreach (var cue in NecronDialogue.Between(start, end, map))
                stage(cue.Anchor).At(cue.At, () =>
                {
                    if (_complete || _wipeScheduled || defeated()) return;
                    var director = _host.ZoneService.ContentDirectorId;
                    if (director != Scene.DirectorId) return;
                    var local = Arena.LocalPlayer ?? Arena.Party[Self];
                    if (local == null || !local.IsActive) return;
                    local.ActorControlSelf(ActorControlCategory.DirectorUpdate, director, NecronDialogue.Command,
                        cue.Row, NecronDialogue.NameKind, NecronDialogue.NameId, SimCombatLog.NoTarget);
                    _host.LogSim($"[永恆黑暗台詞] {cue.Row:X2}");
                }, $"永恆黑暗台詞 {cue.Row:X2}");
        }

        private void AddSoloDialogue(SimTimeline timeline)
        {
            // 串接由最上層排一次。單練只取這個機制首次出現時的台詞，不帶入前後機制。
            if (Embedded || this is NecronSequence) return;
            double anchor;
            if (this is BlueShockwave) anchor = NecronSchedule.BlueShockwave1;
            else if (this is FearOfDeath) anchor = NecronSchedule.FearOfDeath1;
            else if (this is GrandCross) anchor = NecronSchedule.GrandCross;
            else if (this is NeutronPhase) anchor = NecronSchedule.Neutron1;
            else if (this is Grasp) anchor = NecronSchedule.Grasp1;
            else if (this is SoulChain) anchor = NecronSchedule.SoulChain1;
            else if (this is RingWave) anchor = NecronSchedule.RingWave1;
            else if (this is MassPanic) anchor = NecronSchedule.MassPanic1;
            else return;
            AddSequenceDialogue(_ => timeline, at => at - anchor, anchor, anchor + 0.01, () => false);
        }
    }
}
