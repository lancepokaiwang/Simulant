using Simulant.Game.Data;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Concurrent;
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
            if (Finished || hits.Length == 0 || Scene.Party.Contains(source))
                return;
            var struck = hits.Select(actor => Scene.Party.IndexOf(actor)).Where(IsAlive).Distinct().Where(CanAfflict).ToArray();
            // 規則 2：易傷或耐性降低還在（包括同一瞬間的第二發）又被同一類的傷害打到就陣亡，不分是哪一招，全體攻擊也算。
            // 倍率見 VulnerabilityRules；活下來的只有開著無敵的人〔FF Logs〕。
            foreach (var slot in struck)
                if (StillVulnerable(slot, action))
                    Doom(slot);
            OnActionResolved(source, action, hits);
            if (Finished || Afflictions == null || !Afflictions.OnHit.TryGetValue(action, out var given))
                return;
            foreach (var slot in struck.Where(slot => IsAlive(slot) && !_doomed.ContainsKey(slot)))
                Afflict(slot, given.Status, given.Seconds);
        }

        /// <summary>給易傷或耐性降低，並記下到期的時間。機制自己給的也要用這個，才會真的加重之後的傷害。</summary>
        protected void Afflict(int slot, ushort status, float seconds)
        {
            Scene.Party[slot].SetStatus(status, seconds, 0, Boss);
            Root._afflictedUntil[(slot, status)] = Scheduler.ElapsedSeconds + seconds;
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
        /// 身上有會加重這一招的減益。物理與魔法易傷看招式的傷害類型；屬性耐性降低只看 <see cref="AfflictionTable.Weakness"/> 列出的招式。
        /// 致死細胞與細胞飛散的分散重疊沒有紀錄，照規則 2 處理〔推論〕。光、暗與災變給的毒耐性降低由各段落自己判定。
        /// </summary>
        private bool StillVulnerable(int slot, uint action)
        {
            if (Carries(slot, VulnerabilityRules.AmplifierOf(AttackTypeOf(action))))
                return true;
            return Afflictions != null && (Afflictions.Weakness.TryGetValue(action, out var weakness) && Carries(slot, weakness)
                || Afflictions.OnHit.TryGetValue(action, out var given) && given.Status == PoisonResistanceDown && Carries(slot, PoisonResistanceDown));
        }

        private bool Carries(int slot, ushort status)
            => status != 0 && Root._afflictedUntil.TryGetValue((slot, status), out var until) && Scheduler.ElapsedSeconds < until
                && !Invulnerable(slot) && Scene.Party[slot].HasStatus(new StatusDef(status));

        private static readonly ConcurrentDictionary<uint, uint> AttackTypes = new ConcurrentDictionary<uint, uint>();
        private static uint AttackTypeOf(uint action) => AttackTypes.GetOrAdd(action, id
            => GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().TryGetRow(id, out var row) ? row.AttackType.RowId : 0);

        /// <summary>束縛：技能表的狀態本身沒有鎖移動，實際是伺服器定住，所以要另外鎖。被拉動的時間 <paramref name="after"/> 過後才鎖。</summary>
        protected void Bind(int slot, float seconds, double after = 0)
        {
            var actor = Scene.Party[slot];
            actor.SetStatus(BindStatus, seconds, 0, Boss);
            Scheduler.ScheduleAfter(after, () =>
            {
                if (!Finished && IsAlive(slot) && actor.HasStatus(new StatusDef(BindStatus)))
                    Scene.EntityManager.SetMovementLockStatus(actor, BindStatus, (float)(seconds - after), 0, Boss);
            }, "束縛定身");
        }

        private const ushort PoisonResistanceDown = 3935, BindStatus = 2518;
    }
}
