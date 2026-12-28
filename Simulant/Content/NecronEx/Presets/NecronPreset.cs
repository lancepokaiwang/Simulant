using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰各預設共用的小隊、首領、走位與失誤處理（繁中服分支新增）。
    /// 做法比照絕 光暗未來殲滅戰的 U7aPreset：每個副本有自己的基底類別，共用的規則（處罰、陣亡者的處理）在 Simulation 底下。
    /// </summary>
    internal abstract partial class NecronPreset : SimPresetBase<Scene>
    {
        // 繁中服分支：零點由 BeginTimeline／EmbedInto 設定，Now 與 Move 一律以它計時，不跟著子時間軸。
        private protected override bool ClockFollowsSubTimeline => false;

        public sealed override int TerritoryId => Scene.TerritoryId;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        // 階段的天氣、音樂與場地效果尚未定義，先用地圖的預設值。
        public override PhaseData Phase => PhaseData.TerritoryDefaults;

        protected static Vector2 Center => Scene.Center;
        /// <summary>承載技能演出的假人，整個流程共用場景上的同一批（串接時子段落用的數量不超過最上層）。</summary>
        internal SimActor[] Helpers => Scene.Helpers;
        private readonly int _helperCount;
        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        internal Scene Arena => Scene;
        protected SimActor Boss { get; private set; }
        /// <summary>場景就緒後到時間軸零點之間的準備秒數，用來安排開場的普攻與站位。</summary>
        protected virtual double OpeningLeadIn => 0;
        private readonly HashSet<int> _marked = new HashSet<int>();
        private bool _failedSelf;
        private bool _wipeScheduled;
        private bool _complete;

        // ── 作為串接流程的子段落執行（做法比照絕 光暗未來殲滅戰的 U7aPreset）──
        /// <summary>為 true 時本預設由另一個預設串接執行，不自行準備場景，也不自行結束本輪。</summary>
        internal bool Embedded { get; private set; }
        private NecronPreset _root;
        /// <summary>串接流程最上層的預設；單獨執行時是自己。失誤紀錄與全滅判斷都記在這裡。</summary>
        private NecronPreset Root => _root ?? this;
        /// <summary>串接流程共用的觸手。各段依序使用，不必每段各生成一批。</summary>
        internal SimActor[] HandPool;

        internal void Embed(NecronPreset parent)
        {
            AdoptRuntime(parent);
            Embedded = true;
            _root = parent.Root;
            PlayerSlot = parent.PlayerSlot;
            PrepareExercise();
        }

        internal void EmbedActors(NecronPreset parent, Action ready)
        {
            Boss = parent.Boss;
            PrepareAdditionalActors(ready);
        }

        /// <summary>把子段落排進父時間軸：offset 為子段落零點相對父零點的秒數。子段落各自的開場前置動作（仇恨、普攻）不會執行。</summary>
        internal void EmbedInto(SimTimeline timeline, NecronPreset parent, double offset)
        {
            Origin = parent.Origin + offset;
            // 繁中服分支（重播跳轉）：本段的節點包上段落閘門，執行時標記目前段落；重播從之後的段落接續時整段不執行。
            timeline.At(offset, SegmentGate.Wrap(BuildExercise(), Segment));
        }

        internal void EmbedStop() => OnStop();

        /// <summary>依輸出扣血時，小怪階段的小怪全部被打倒了。串接的流程用這個通知決定後面的內容什麼時候開始。</summary>
        internal virtual void OnAddsCleared() { }

        /// <summary>通知最上層的流程：小怪全部被打倒了。</summary>
        protected void NotifyAddsCleared()
        {
            if (Embedded)
                Root.OnAddsCleared();
        }

        private readonly Dictionary<string, SimActor[]> _sharedActors = new Dictionary<string, SimActor[]>();

        /// <summary>
        /// 取得一組機制用的實體（先放在場外遠處）。串接時同一個 key 的實體整個流程只生成一次，各段依序共用。
        /// </summary>
        protected void AcquireShared(string key, int count, uint baseId, uint nameId, Action<SimActor[]> ready)
        {
            if (Root._sharedActors.TryGetValue(key, out var existing) && existing.Length >= count)
            {
                ready(existing);
                return;
            }

            var actors = new SimActor[count];
            var actorReady = SimScene.WhenAllActorsReady(count, () =>
            {
                Root._sharedActors[key] = actors;
                ready(actors);
            });
            for (var i = 0; i < count; i++)
            {
                var index = i;
                SpawnMechanicActor(baseId, nameId, ParkedPosition, 0, actor =>
                {
                    actors[index] = actor;
                    actorReady();
                });
            }
        }

        /// <summary>取得本段要用的觸手：單獨執行時自己生成，串接時從共用的觸手裡拿。</summary>
        protected void AcquireHands(SimActor[] hands, Action ready)
        {
            if (!Embedded)
            {
                SpawnHands(hands, ready);
                return;
            }

            Array.Copy(Root.HandPool, hands, hands.Length);
            ShareWithRoot(hands);
            ready();
        }

        /// <summary>登記這一段複製的共用實體，之後換新時一起更新。</summary>
        protected void ShareWithRoot(SimActor[] actors) => Root._actorHolders.Add(actors);

        /// <summary>各段複製過去的共用實體陣列。實體換新時每一份都要跟著換。只有最上層的有內容。</summary>
        private readonly List<SimActor[]> _actorHolders = new List<SimActor[]>();

        /// <summary>
        /// 繁中服分支（使用者要求，物件不要瞬間消失）：這些實體花 1 秒淡出後收走。
        /// 淡出過的實體不會再顯示，不能移到場外等下一次使用，所以串接時同時在場外生成新的，好了再換進共用的陣列與各段手上的那一份。
        /// 換好之前各段拿到的還是舊的，不會是空的。
        /// </summary>
        protected void RetireShared(SimActor[] actors, uint baseId, uint nameId)
        {
            foreach (var old in actors.ToArray())
            {
                if (old == null || !old.IsActive)
                    continue;
                old.FadeAndDespawn();
                if (!Embedded)
                    continue;
                SpawnMechanicActor(baseId, nameId, ParkedPosition, 0, fresh =>
                {
                    var holders = Root._actorHolders.Concat(Root._sharedActors.Values);
                    if (Root.HandPool != null)
                        holders = holders.Concat(new[] { Root.HandPool });
                    foreach (var holder in holders)
                    {
                        var index = Array.IndexOf(holder, old);
                        if (index >= 0)
                            holder[index] = fresh;
                    }
                });
            }
        }

        /// <summary>觸手淡出後收走。</summary>
        protected void RetireHands(SimActor[] hands) => RetireShared(hands, Scene.HandBaseId, Scene.HandNameId);

        /// <summary>生成觸手並放在場外遠處，要用時才移到位置上。</summary>
        protected void SpawnHands(SimActor[] hands, Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(hands.Length, ready);
            for (var i = 0; i < hands.Length; i++)
            {
                var index = i;
                SpawnMechanicActor(Scene.HandBaseId, Scene.HandNameId, ParkedPosition, 0, actor =>
                {
                    hands[index] = actor;
                    actorReady();
                });
            }
        }

        protected NecronPreset(int helperCount)
        {
            _helperCount = helperCount;
        }

        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () => PrepareParty(PrepareScene), "準備模擬小隊和場景");
        }

        /// <summary>每輪開始時決定隨機結果。</summary>
        protected virtual void PrepareExercise()
        {
        }

        protected abstract SimTimeline BuildExercise();
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(Center, 4);

        /// <summary>生成本預設另外需要的實體（觸手等），全部就緒後呼叫 ready。</summary>
        protected virtual void PrepareAdditionalActors(Action ready) => ready();

        /// <summary>安排時間軸零點之前的動作（仇恨、普攻等），用 BeforeOpening 排程。</summary>
        protected virtual void SchedulePrelude()
        {
        }

        private void PrepareScene()
        {
            // 這個場地走出去會摔落：隊員空閒時的隨意走動限制在場地內，離邊緣至少 IdleEdgeMargin。
            // （使用者實測「前半完整」時，站在角落分散的隊員在兩個機制之間閒晃走出場地摔落。）
            Arena.EntityManager.IdleAreaFilter = position => ArenaData.Contains(position, ArenaData.IdleEdgeMargin);

            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsSimulated(slot))
                    continue;
                // 繁中服分支（模擬重播）：開場擺位只在單獨執行時發生，改用開場亂數，不消耗段落亂數。
                Arena.Party[slot].Pos = InitialPartyPosition(slot).Sample(OpeningRandom ?? Random);
                // 面向北（首領在場地北側）。
                Arena.Party[slot].Heading = (float)Math.PI;
            }

            var actorReady = SimScene.WhenAllActorsReady(_helperCount + 1,
                () => PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            Arena.PrepareNecron(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Arena.SpawnHelpers(_helperCount, new Vector3(Center, 0), actorReady, Scene.NecronNameId);
        }

        /// <summary>重播從段落接續時（最上層預設），零點前等待的秒數（繁中服分支，重播跳轉）。預設和單獨執行相同。</summary>
        protected virtual double ReplaySeekLeadIn => OpeningLeadIn;

        private void BeginExercise()
        {
            // 繁中服分支（重播跳轉）：重播從段落接續時零點往前平移 seekCut 秒，起點之前的節點不執行，
            // 留下的狀態由 PrepareReplaySeek 補上（見 SimPresetBase.ReplaySeekCut）。一般模擬時 seekCut 為 0，行為不變。
            var seekCut = ReplaySeekCut(Segment);
            BeginTimeline((IsReplaySeek ? ReplaySeekLeadIn : OpeningLeadIn) - seekCut);
            Arena.SetCombatTarget(Boss);
            EnableDamage();
            StartIncoming();
            CheckArena();
            if (seekCut > 0)
                PrepareReplaySeek(Simulant.SimReplay.ReplayPlayback.Current.StartSegment);
            SchedulePrelude();
            var timeline = BuildExercise();
            AddSoloDialogue(timeline);
            EnterCombatUnlessCountingDown();
            PlayFromOrigin(FilterForReplaySeek(timeline, seekCut));
        }

        /// <summary>走出場地的人摔落陣亡（使用者說明）。場地範圍在 Data/ArenaData.cs，是由技能範圍與記錄檔推得的。</summary>
        private void CheckArena()
        {
            if (_complete)
                return;

            var hasFallen = _hasFallen ?? ArenaData.HasFallen;
            var fallen = Enumerable.Range(0, Arena.Party.Count)
                .Where(slot => IsAlive(slot) && !(slot == Self && (_inRoom || (_personal && Simulant.SimReplay.ReplayPlayback.Current != null) || Scheduler.ElapsedSeconds < _landingUntil))
                    && hasFallen(Arena.Party[slot].JudgementPosition)).ToArray();
            foreach (var slot in fallen)
                Report(MechanicError.Boundary("場地邊緣", slot));
            Kill(fallen, "摔落");
            Scheduler.ScheduleAfter(0.1, CheckArena, "場地邊緣檢查");
        }

        // ── 場地形狀的變化（大十字會破壞場地外圈）──
        private Func<Vector2, bool> _hasFallen;
        private bool _arenaBroken;
        /// <summary>場地外圈目前是否被破壞（大十字破壞，中子環恢復）。記在流程的最上層。</summary>
        protected bool ArenaBroken
        {
            get => Root._arenaBroken;
            set => Root._arenaBroken = value;
        }

        /// <summary>暫時改變場地的範圍：hasFallen 判斷是否摔落，idleAllowed 限制隊員空閒走動的範圍。</summary>
        protected void OverrideArena(Func<Vector2, bool> hasFallen, Func<Vector2, bool> idleAllowed)
        {
            Root._hasFallen = hasFallen;
            Arena.EntityManager.IdleAreaFilter = idleAllowed;
        }

        /// <summary>
        /// 把被大十字破壞的場地恢復原狀（副本控制器的指令取自記錄檔；記錄中副本指令 0、1 之後模型狀態為 0）。場地沒有被破壞時什麼都不做。
        /// </summary>
        protected void RestoreArena()
        {
            if (!ArenaBroken)
                return;
            ArenaBroken = false;
            try
            {
                SendDirector(GrandCrossData.ArenaCommand, GrandCrossData.RestoreArguments);
                if (Boss != null && Boss.IsActive)
                    Boss.ActorControl(ActorControlCategory.SetModelState, GrandCrossData.RestoredBossModelState);
            }
            finally
            {
                SetGrandCrossFloor(false);
                ResetArena();
            }
        }

        // 中途停止時，如果場地還是被破壞的狀態，由流程最上層的預設恢復。
        protected override void OnStop()
        {
            StopIncoming();
            base.OnStop();
            if (Embedded || Scene == null)
                return;
            try
            {
                if (ArenaBroken)
                    RestoreArena();
                else if (_floorEffect != null)
                    SetGrandCrossFloor(false);
            }
            catch (Exception)
            {
                // 停止時場景可能已經在清理，恢復失敗不影響停止。
                ArenaBroken = false;
            }
        }

        /// <summary>恢復成原本的長方形場地。</summary>
        protected void ResetArena()
        {
            Root._hasFallen = null;
            Arena.EntityManager.IdleAreaFilter = position => ArenaData.Contains(position, ArenaData.IdleEdgeMargin);
        }

        /// <summary>
        /// 透過副本控制器送出場地變化的指令（數值取自記錄檔）。不在這個副本裡時不送，只記錄一行。
        /// </summary>
        protected void SendDirector(uint command, params uint[] arguments)
        {
            var director = _host.ZoneService.ContentDirectorId;
            if (director != Scene.DirectorId)
            {
                _host.LogSim(FormattableString.Invariant($"副本控制器編號是 {director:X8}，不是這個副本的 {Scene.DirectorId:X8}，略過場地變化的演出。"));
                return;
            }

            foreach (var argument in arguments)
                // 場地變化的指令要送給本機角色；示範模式下本人不在小隊名單裡。
                (Arena.LocalPlayer ?? Arena.Party[Self]).ActorControlSelf(ActorControlCategory.DirectorUpdate, director, command, argument);
        }

        // ── 走位 ──

        protected static SimPosition Spot(Vector2 position, float radius = 0.8f) => SimPosition.Ellipse(position, radius);

        /// <summary>已陣亡的隊員不受走位指揮；自己由共用基底略過。</summary>
        protected internal override bool CanDirect(int slot) => IsAlive(slot);

        // ── 陣亡者 ──（首領的機制不會對已陣亡的人使用）

        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Arena.Party.Count && Arena.Party[slot].IsActive && Arena.Party[slot].Entity.Hp != 0;

        protected IEnumerable<SimActor> AliveParty => Arena.Party.Where(actor => actor.IsActive && actor.Entity.Hp != 0);

        // ── 首領 ──

        /// <summary>設定開場仇恨（MT 第一、ST 第二），並讓首領選中 MT。這個首領不會轉向仇恨目標。</summary>
        protected void SetOpeningEnmity()
        {
            Arena.EntityManager.SetPartyEnmity(Boss, 100, 85, 20, 20, 25, 25, 25, 25);
            Boss.Entity.SetNetworkTarget(Arena.Party[0].Entity);
        }

        /// <summary>仇恨第一位、而且還活著的隊員；全員陣亡時為 null。</summary>
        protected SimActor TopEnmity()
            => Boss.GetPartyEnmityOrder().FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0);

        protected void AttackTopEnmity()
        {
            var target = TopEnmity();
            if (target != null)
            {
                Boss.ExecuteActionEffect(ActionId.普攻, target, null, null, 1, 0.1f);
                IncomingHits(ActionId.普攻, new[] { target });
            }
        }

        /// <summary>首領對自己讀條（只顯示讀條列，結算由時間軸另外安排）。</summary>
        protected void CastBoss(ActionId action, float seconds)
            => Boss.Cast(action, target: Boss, castTime: seconds, executeOnFinish: false);

        internal SimActor Helper(int index, Vector2 position, float heading = 0)
        {
            var actor = Helpers[index];
            // 輔助施法者只負責播放瞬間的特效，先同步位置與面向再施放。
            actor.ActorSetPos(new Vector3(position, 0), heading);
            return actor;
        }

        /// <summary>不用時把機制用的實體放在場外遠處。</summary>
        protected static readonly Vector2 ParkedPosition = Scene.Center + new Vector2(0, -300);

        /// <summary>生成不可選中、不顯示在敵人列表的機制用實體。</summary>
        protected void SpawnMechanicActor(uint baseId, uint nameId, Vector2 position, float heading, Action<SimActor> ready)
            => Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100,
                Targetable = false,
                EnemyListVisibility = false
            }, ready);

        /// <summary>輔助施法者在指定位置顯示地面範圍的讀條（只顯示，結算另外安排）。</summary>
        protected void CastGround(int helper, ActionId action, Vector2 position, float seconds, float heading = 0)
            => Helper(helper, position, heading).Cast(action, target: null, castTime: seconds, omenHeading: heading,
                omenPosition: new Vector3(position, 0), executeOnFinish: false);

        /// <summary>輔助施法者站在指定位置、朝指定方向讀條（只顯示，結算另外安排）。用於從施法者位置發出的直線等範圍。</summary>
        protected void CastFromHelper(int helper, ActionId action, Vector2 position, float heading, float seconds)
        {
            var actor = Helper(helper, position, heading);
            actor.Cast(action, target: actor, castTime: seconds, omenHeading: heading, executeOnFinish: false);
        }

        /// <summary>從首領位置發出、要躲開的範圍，演出由首領自己播放。</summary>
        protected internal AreaCheck AvoidFromBoss(string name, ActionId action, ActionArea area, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaCheck(name, area, new Vector2(Scene.NecronPosition.X, Scene.NecronPosition.Y))
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result => Strike(Boss, action, Boss, heading, result.HitActors, 8, 0.6f),
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        /// <summary>以某位隊員為中心的分散：範圍內只能有他自己，重疊視為致命。該隊員已陣亡時不發生。</summary>
        protected internal AreaCheck Spread(string name, ActionId action, int target, float radius, int helper)
        {
            var mechanic = new AreaCheck(name, ActionArea.Circle(radius), centerSlot: target)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Fatal
            };
            mechanic.Visual = result =>
            {
                if (IsAlive(target))
                    Strike(Helper(helper, Arena.Party[target].Pos), action, Arena.Party[target], hitTargets: result.HitActors);
            };
            mechanic.Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                .WithAttribution(result.Participants.Any(member => member.Slot == Self) ? new[] { Self } : Array.Empty<int>(), "可能是自身站得太近"), result);
            return mechanic;
        }

        /// <summary>播放場地效果（地板上的區域、場地變化等）。槽位與數值取自記錄檔。</summary>
        protected void MapEffect(uint slot, ushort value) => Arena.PlayMapEffect(slot, value);

        /// <summary>在隊員頭上顯示點名標記；已陣亡的人不會被點名。</summary>
        protected void Marker(int slot, uint marker)
        {
            if (IsAlive(slot))
                Arena.Party[slot].ActorControl(ActorControlCategory.TargetIcon, marker, Arena.Party[slot].Id);
        }

        /// <summary>首領對全隊的傷害演出（沒有判定）。</summary>
        protected void Raidwide(ActionId action)
            => Strike(Boss, action, Boss, null, AliveParty, 8, 0.6f);

        /// <summary>要躲開的地面範圍：範圍內有人就算失誤。演出由指定的輔助施法者在範圍中心播放。</summary>
        protected internal AreaCheck Avoid(string name, ActionId action, Vector2 center, int helper, ActionArea area, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaCheck(name, area, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    var actor = Helper(helper, center, heading);
                    Strike(actor, action, actor, heading, result.HitActors);
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        // ── 判定 ──

        internal void Run(SimCheck mechanic) => Arena.EntityManager.RunCheck(mechanic);

        internal void Run(IEnumerable<SimCheck> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimCheck> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new CheckGroup(group));
        }

        /// <summary>
        /// 回報一次失誤並執行處罰。規則（2026-12-10 使用者同意）：
        /// 致命失誤——被打到的人與造成失誤的人陣亡，模擬繼續，全員陣亡才結束；
        /// 非致命失誤——參與的人附加一層 60 秒的受傷加重並提示。
        /// 「失誤致死」設定關閉時恢復原作者的行為：致命失誤直接中斷模擬。
        /// </summary>
        internal new void Report(MechanicError error, CheckResult result = null)
        {
            foreach (var slot in error.Offenders)
                MarkOffender(slot);
            // 串接時顯示所在段落的名稱，時間以整個流程的零點為準。
            var message = FormattableString.Invariant($"[{(Embedded ? Name : _preset.Name)}] {Root.Now:0.000} 秒：") + error.Format(Self, s => Roles[s]);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result == null)
                return;

            result.FailureReported = true;
            if (!DeathOnFailure || result.Success)
                return;

            // 處罰的種類由 Simulation/Mechanics/FailurePenalty.cs 決定（有單元測試）；這個副本沒有刻印，非致命的一律附加受傷加重。
            switch (FailurePenalty.Decide(result.Success, result.Skipped, result.FailureSeverity == MechanicFailureSeverity.Fatal,
                result.MinimumPlayers, result.Participants.Count))
            {
                case PenaltyKind.Death:
                    Kill(result.Participants.Select(member => member.Slot).Concat(error.Offenders).Distinct());
                    result.ContinueAfterFatal = true;
                    break;
                case PenaltyKind.MortalityMark:
                case PenaltyKind.DamageDown:
                    // 記錄檔中的受傷加重是可疊層的狀態，每次失誤加一層並重設為 60 秒。
                    foreach (var member in result.Participants)
                        if (IsAlive(member.Slot))
                            Arena.Party[member.Slot].AdjustStatusStacks(StatusId.受傷加重, 1, 60, Boss);
                    break;
            }
        }

        // 繁中服分支（模擬重播）：重播時用紀錄當時的設定。
        internal static bool DeathOnFailure => Simulant.SimReplay.ReplayPlayback.Current?.DeathOnFailure
            ?? PluginHost.Instance?.Configuration.DeathOnFailure ?? true;

        private void MarkOffender(int slot)
        {
            Root._failedSelf |= slot == Self;
            if (slot >= 0 && slot < Arena.Party.Count && Root._marked.Add(slot))
            {
                // 失誤標記只是外觀，建立失敗（例如那個實體目前沒有模型）不能中斷模擬（2026-12-12 使用者回報因此終止）。
                try
                {
                    VfxManager.ShowLockOn(Arena.Party[slot].Address, "m0489trg_b0c");
                }
                catch (Exception ex)
                {
                    _host.LogWarning($"{Roles[slot]} 的失誤標記無法顯示：{ex.Message}");
                }
            }
        }

        /// <summary>
        /// 繁中服分支（模擬重播）：從段落開始時，紀錄裡已陣亡的隊員走同一套陣亡處理；
        /// 失誤致死關閉時這裡不能中斷模擬，改成直接倒下。
        /// </summary>
        internal override void ReplayRestoreDeath(int slot)
        {
            if (DeathOnFailure)
                Kill(new[] { slot }, "重播還原");
            else
                base.ReplayRestoreDeath(slot);
        }

        /// <summary>
        /// 繁中服分支（模擬重播）：依輸出扣血由最上層決定（DamageActive = Root.DamageEnabled），從段落開始時照紀錄最上層的值。
        /// 各預設的選項屬性都叫 Damage；沒有這個屬性的預設略過。
        /// </summary>
        internal override IEnumerable<string> RootGovernedOptions => new[] { "Damage", nameof(IncomingMode) };

        /// <summary>讓指定的隊員陣亡。失誤致死關閉時改為中斷模擬。全員陣亡時結束本輪。</summary>
        protected void Kill(IEnumerable<int> slots, string mechanicName = "失誤")
        {
            var targets = slots.Where(IsAlive).Distinct().ToArray();
            if (targets.Length == 0)
                return;

            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanicName, "有人受到致命傷害。", alreadyReported: true);

            foreach (var slot in targets)
            {
                var actor = Arena.Party[slot];
                actor.TakeDamage(actor.Entity.Hp);
                var isMe = slot == Self && !IsDemo;
                _host.LogSim($"{Roles[slot]} 陣亡。" + (isMe ? "（你已陣亡，模擬會繼續進行，可按「停止模擬」結束。）" : string.Empty));
                if (isMe)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            if (Root._wipeScheduled || AliveParty.Any())
                return;
            Root._wipeScheduled = true;
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }

        protected new void Complete()
        {
            if (Embedded)
                return;

            _complete = true;
            if (!_failedSelf && IsAlive(Self))
                VfxManager.ShowLockOn(Arena.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本輪機制已結束。");
            NotifyExerciseCompleted();
        }
    }
}
