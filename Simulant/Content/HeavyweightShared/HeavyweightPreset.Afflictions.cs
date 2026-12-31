using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：首領的招式打到人時附加的減益，以及帶著易傷再中招的後果。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        protected virtual AfflictionTable Afflictions => null;
        /// <summary>這個人這時候會不會被附加減益；水牢裡的人只被線穿過，不附加。</summary>
        protected virtual bool CanAfflict(int slot) => true;

        // 每個人身上由對照表附加的減益是哪一招給的、到什麼時候。
        private readonly Dictionary<(int Slot, ushort Status), double> _afflictedUntil = new Dictionary<(int, ushort), double>();
        // 帶著易傷又被打到的人與害死他的機制，只有最上層那一份有內容，段落要用 Root 查。同一瞬間的分攤要先算完人數，才輪到他們倒下。
        private readonly Dictionary<int, string> _doomed = new Dictionary<int, string>();

        private const string UnnamedDoom = "易傷";

        // 每個人最近一次失誤的時間，只有最上層那一份有內容，用 Root 查。
        private readonly Dictionary<int, double> _faultedAt = new Dictionary<int, double>();
        /// <summary>失誤後這麼多秒內血不夠，算失誤的後果〔自訂〕。</summary>
        private const double FaultSeconds = 5;

        /// <summary>記下失誤的人。處罰排在傷害之後時先叫一次，免得被 KeepsAlive 保住。</summary>
        protected void Blame(IEnumerable<int> slots)
        {
            foreach (var slot in slots)
                Root._faultedAt[slot] = Scheduler.ElapsedSeconds;
        }

        private bool JustFaulted(int slot) => Root._faultedAt.TryGetValue(slot, out var at) && Scheduler.ElapsedSeconds - at < FaultSeconds;

        private void WatchHits()
        {
            _afflictedUntil.Clear();
            _doomed.Clear();
            _faultedAt.Clear();
            Scene.EntityManager.ActionResolved = ResolveHits;
        }

        private void ResolveHits(SimActor source, uint action, SimActor[] hits)
        {
            if (Finished || hits.Length == 0)
                return;
            var struck = Afflictions != null && (Afflictions.OnHit.ContainsKey(action) || Afflictions.AlsoLethal.Contains(action))
                ? hits.Select(actor => Scene.Party.IndexOf(actor)).Where(IsAlive).Distinct().Where(CanAfflict).ToArray()
                : Array.Empty<int>();
            // 規則 2：易傷或耐性降低還在（包括同一瞬間的第二發）又被打到就陣亡。
            // 登天鬥四層的紀錄裡，前一發已經給了易傷又中同類招式的全部陣亡，第二發的傷害是第一發的六倍以上；
            // 唯一活下來的一次開著無敵〔FF Logs〕。
            foreach (var slot in struck)
                if (StillVulnerable(slot, action))
                    Doom(slot);
            OnActionResolved(source, action, hits);
            if (Finished || struck.Length == 0 || !Afflictions.OnHit.TryGetValue(action, out var given))
                return;
            foreach (var slot in struck.Where(slot => IsAlive(slot) && !_doomed.ContainsKey(slot)))
            {
                Scene.Party[slot].SetStatus(given.Status, given.Seconds, 0, Boss);
                _afflictedUntil[(slot, given.Status)] = Scheduler.ElapsedSeconds + given.Seconds;
            }
        }

        // 同一刻排定的節點都跑完才倒下：被打死的人仍然算一份分攤，不連累其他站對的人〔推論〕。
        private void Doom(int slot)
        {
            if (_doomed.Count == 0)
                Scheduler.ScheduleRelativeToNode(0, ResolveDoomed, "易傷陣亡");
            if (!_doomed.ContainsKey(slot))
                _doomed.Add(slot, UnnamedDoom);
        }

        private void ResolveDoomed()
        {
            var groups = _doomed.Where(item => IsAlive(item.Key)).GroupBy(item => item.Value, item => item.Key).ToArray();
            _doomed.Clear();
            foreach (var group in groups)
                Punish(MechanicError.Rule(group.Key, group.ToArray(), "易傷還沒消失又被打到，或同時吃到兩發").WithAttribution(group), group.ToArray(), HitPenalty.Death);
        }

        /// <summary>
        /// 只和這一招自己會給的那種易傷比：物理易傷還在時吃魔法招式，實戰活得下來（落石後的大火 30 次）〔FF Logs〕。
        /// 致死細胞與細胞飛散的分散重疊沒有紀錄，照規則 2 處理〔推論〕。火、光與災變給的毒耐性降低由各段落自己判定。
        /// </summary>
        private bool StillVulnerable(int slot, uint action)
        {
            var status = Afflictions.OnHit.TryGetValue(action, out var given) ? given.Status : MagicVulnerabilityUp;
            return (status == PhysicalVulnerabilityUp || status == MagicVulnerabilityUp || status == PoisonResistanceDown) && !Invulnerable(slot)
                && _afflictedUntil.TryGetValue((slot, status), out var until) && Scheduler.ElapsedSeconds < until
                && Scene.Party[slot].HasStatus(new StatusDef(status));
        }

        private const ushort PhysicalVulnerabilityUp = 2940, MagicVulnerabilityUp = 2941, PoisonResistanceDown = 3935;
    }
}
