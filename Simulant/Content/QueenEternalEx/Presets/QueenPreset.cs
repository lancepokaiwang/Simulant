using Simulant.Content.QueenEternalEx.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.QueenEternalEx.Presets
{
    /// <summary>
    /// 極 永恆女王殲滅戰各預設共用的小隊、首領、走位與失誤處理（繁中服分支新增）。
    /// 做法照極 永恆黑暗的 QueenPreset 複製後修改：首領由兩隻手普攻兩名坦克，場地會變形（虛景切換）。
    /// </summary>
    internal abstract partial class QueenPreset : SimPresetBase<Scene>
    {
        public sealed override int TerritoryId => Scene.TerritoryId;
        public sealed override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        // 階段的天氣、音樂與場地效果尚未定義，先用地圖的預設值。
        public override PhaseData Phase => PhaseData.TerritoryDefaults;

        /// <summary>開始與停止模擬時關閉紅色警報（絕對君權、永恆君權開啟；中途停止時不會留著）。</summary>
        public override IReadOnlyList<ushort?> InitialMapEffects { get; } =
            Enumerable.Range(0, Scene.AlarmMapEffectSlot + 1).Select(slot => slot == Scene.AlarmMapEffectSlot ? Scene.AlarmOffTimeline : (ushort?)null).ToArray();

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

        // ── 作為串接流程的子段落執行（做法比照絕伊甸的 U7aPreset）──
        /// <summary>為 true 時本預設由另一個預設串接執行，不自行準備場景，也不自行結束本輪。</summary>
        internal bool Embedded { get; private set; }
        private QueenPreset _root;
        /// <summary>串接流程最上層的預設；單獨執行時是自己。失誤紀錄與全滅判斷都記在這裡。</summary>
        protected QueenPreset Root => _root ?? this;
        /// <summary>二階段的首領：串接時整個流程只生成一次。</summary>
        internal SimActor QueenP2;
        internal void Embed(QueenPreset parent)
        {
            AdoptRuntime(parent);
            Embedded = true;
            _root = parent.Root;
            PlayerSlot = parent.PlayerSlot;
            PrepareExercise();
        }

        internal void EmbedActors(QueenPreset parent, Action ready)
        {
            Boss = parent.Boss;
            Array.Copy(parent._hands, _hands, _hands.Length);
            PrepareAdditionalActors(ready);
        }

        /// <summary>把子段落排進父時間軸：offset 為子段落零點相對父零點的秒數。子段落各自的開場前置動作（仇恨、普攻）不會執行。</summary>
        internal void EmbedInto(SimTimeline timeline, QueenPreset parent, double offset)
        {
            Origin = parent.Origin + offset;
            timeline.At(offset, BuildExercise());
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

        protected QueenPreset(int helperCount)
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

        /// <summary>生成本預設另外需要的實體（大旋風等），全部就緒後呼叫 ready。</summary>
        protected virtual void PrepareAdditionalActors(Action ready) => ready();

        /// <summary>安排時間軸零點之前的動作（仇恨、普攻等），用 BeforeOpening 排程。</summary>
        protected virtual void SchedulePrelude()
        {
        }

        private void PrepareScene()
        {
            // 這個場地走出去會摔落：隊員空閒時的隨意走動限制在場地內，離邊緣至少 IdleEdgeMargin（做法同極 永恆黑暗）。
            ResetIdleArea();

            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsSimulated(slot))
                    continue;
                Arena.Party[slot].Pos = InitialPartyPosition(slot).Sample(Random);
                // 面向北（首領在場地北側）。
                Arena.Party[slot].Heading = (float)Math.PI;
            }

            var actorReady = SimScene.WhenAllActorsReady(_helperCount + 1 + Scene.HandPositions.Length,
                () => PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            Arena.PrepareBoss(actor =>
            {
                Boss = actor;
                actorReady();
            });
            for (var i = 0; i < Scene.HandPositions.Length; i++)
            {
                var index = i;
                var position = Scene.HandPositions[i];
                Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = Scene.HandBaseId,
                    BNpcNameId = Scene.BossNameId,
                    Pos = position,
                    Heading = 0,
                    Level = 100,
                    Targetable = false,
                    EnemyListVisibility = false
                }, actor =>
                {
                    _hands[index] = actor;
                    actorReady();
                });
            }
            Arena.SpawnHelpers(_helperCount, new Vector3(Center, 0), actorReady, Scene.BossNameId);
        }

        private void BeginExercise()
        {
            LogMapEffectSlots("開始模擬");
            if (!Embedded)
                LogSceneGroups();
            BeginTimeline(OpeningLeadIn);
            Arena.SetCombatTarget(Boss);
            CheckArena();
            SchedulePrelude();
            PlayFromOrigin(BuildExercise());
        }

        /// <summary>走出場地的人摔落陣亡。場地範圍在 Data/ArenaData.cs〔BossMod〕。</summary>
        private void CheckArena()
        {
            if (_complete)
                return;

            var shape = Root._fallsSuspended ? ArenaShape.Normal : Shape;
            // 土之虛景浮空的人可以在平台以外的地方（正方形範圍內）。
            var fallen = Enumerable.Range(0, Arena.Party.Count)
                .Where(slot => IsAlive(slot) && !ArenaData.Contains(shape == ArenaShape.Earth && IsFlying(slot) ? ArenaShape.Normal : shape,
                    Arena.Party[slot].JudgementPosition - Center)).ToArray();
            foreach (var slot in fallen)
                Report(MechanicError.Boundary("場地邊緣", slot));
            Kill(fallen, "摔落");
            Scheduler.ScheduleAfter(0.1, CheckArena, "場地邊緣檢查");
        }

        // ── 場地形狀的變化（虛景切換改變場地，世界破碎恢復）──
        private ArenaShape _shape;
        /// <summary>目前的場地形狀。記在流程的最上層。</summary>
        protected ArenaShape Shape
        {
            get => Root._shape;
            private set => Root._shape = value;
        }

        /// <summary>改變場地形狀：送出副本控制器的指令與場地效果（數值取自記錄檔），並更新摔落的判定範圍。</summary>
        protected void ChangeArena(ArenaShape shape)
        {
            var from = Shape;
            Shape = shape;
            Root._fallsSuspended = false;
            ArenaEffects.Play(this, from, shape);
            ResetIdleArea();
            // 診斷：場地變化在遊戲裡沒有出現（使用者 2026-12-12 回報風之虛景），記錄切換前後各槽位的狀態。
            LogMapEffectSlots($"切換成{shape}之前");
            Scheduler.ScheduleAfter(1.5, () => LogMapEffectSlots($"切換成{shape} 1.5 秒後"), "記錄場地效果槽位");
        }

        /// <summary>
        /// 診斷：列出這個區域的場景版型與所有有動畫的場地組（佈局 ID、檔名、位置、各時間軸的名稱），
        /// 用來找風、土虛景的地板是哪一組（2026-12-12 地板沒有變化）。
        /// </summary>
        private void LogSceneGroups()
        {
            try
            {
                var data = Simulant.Game.Data.TerritoryEnvironmentData.Load(Simulant.Game.Data.GameDataService.Instance, (uint)Scene.TerritoryId);
                _host.LogVerbose("[場地組] 場景版型：" + string.Join("、", data.LayerSetKeys));
                foreach (var entry in data.SharedGroups.OrderBy(e => e.Key))
                {
                    var resource = entry.Value.Resource;
                    if (resource.Timelines.Length == 0)
                        continue;
                    var position = entry.Value.Position;
                    _host.LogVerbose(FormattableString.Invariant(
                        $"[場地組] 0x{entry.Key:X} {resource.Path} ({position.X:0.0}, {position.Y:0.0}, {position.Z:0.0})：")
                        + string.Join("；", resource.Timelines.Select(t => FormattableString.Invariant($"{t.Mask:X}={t.Name}"))));
                }
            }
            catch (Exception ex)
            {
                _host.LogVerbose("[場地組] 讀取失敗：" + ex.Message);
            }
        }

        /// <summary>診斷：把各場地效果槽位的狀態寫進日誌（詳細層級）。</summary>
        internal void LogMapEffectSlots(string label)
        {
            try
            {
                _host.LogVerbose($"[場地效果槽位] {label}：{_host.EnvironmentService.DescribeMapEffectSlots()}");
            }
            catch (Exception ex)
            {
                _host.LogVerbose($"[場地效果槽位] {label}：讀取失敗 {ex.Message}");
            }
        }

        /// <summary>暫時不判定摔落（場地變形的過渡期），直到下一次 ChangeArena。</summary>
        protected void SuspendFalls() => Root._fallsSuspended = true;
        /// <summary>恢復摔落判定（不換場地時用）。</summary>
        protected void ResumeFalls() => Root._fallsSuspended = false;
        private bool _fallsSuspended;

        // ── 浮空（土之虛景的重力異常）──
        private readonly bool[] _flying = new bool[8];
        /// <summary>浮空或落地時，自己對自己播放的特效。〔記錄檔：ActorControl 0xB8，參數 0x94D〕</summary>
        private const uint GravityToggleVfx = 0x94D;
        /// <summary>重力固定的秒數。〔記錄檔：約 1.0～1.3 秒〕</summary>
        internal const float GravityLockSeconds = 1.1f;
        private const float PermanentStatusSeconds = 9999;

        /// <summary>這名隊員目前是否浮空。</summary>
        protected bool IsFlying(int slot) => slot >= 0 && slot < Root._flying.Length && Root._flying[slot];

        /// <summary>浮空或落地：附加或移除重力異常與同時出現的狀態，並附加約 1 秒的重力固定。</summary>
        protected void SetFlying(int slot, bool flying)
        {
            if (slot < 0 || slot >= Root._flying.Length || Root._flying[slot] == flying)
                return;
            Root._flying[slot] = flying;
            if (slot >= Arena.Party.Count || !Arena.Party[slot].IsActive)
                return;
            var actor = Arena.Party[slot];
            actor.ActorControl(ActorControlCategory.TargetVFX, GravityToggleVfx, actor.Id, actor.Id);
            actor.SetStatus(StatusId.重力固定, GravityLockSeconds, 0, Boss);
            if (flying)
            {
                actor.SetStatus(StatusId.重力異常, PermanentStatusSeconds, 0x15E, Boss);
                actor.SetStatus(StatusId.重力異常_附帶2, PermanentStatusSeconds, 0, Boss);
                actor.SetStatus(StatusId.重力異常_附帶1, PermanentStatusSeconds, 0x21, Boss);
            }
            else
            {
                actor.RemoveStatus(StatusId.重力異常, Boss);
                actor.RemoveStatus(StatusId.重力異常_附帶2, Boss);
                actor.RemoveStatus(StatusId.重力異常_附帶1, Boss);
            }
        }

        /// <summary>全員落地（土之虛景結束或停止模擬時）。</summary>
        protected void ClearFlying()
        {
            for (var slot = 0; slot < Root._flying.Length; slot++)
            {
                if (!Root._flying[slot])
                    continue;
                Root._flying[slot] = false;
                if (slot >= Arena.Party.Count || !Arena.Party[slot].IsActive)
                    continue;
                var actor = Arena.Party[slot];
                actor.RemoveStatus(StatusId.重力異常, Boss);
                actor.RemoveStatus(StatusId.重力異常_附帶2, Boss);
                actor.RemoveStatus(StatusId.重力異常_附帶1, Boss);
            }
        }

        /// <summary>經過途經點（絕對座標）再到站位；沒有途經點時同 Move（急）。</summary>
        protected void MoveVia(int slot, IReadOnlyList<Vector2> waypoints, SimPosition destination, double arrive, double hold)
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                Move(slot, destination, arrive, hold, urgent: true);
                return;
            }
            if (!IsSolo && IsSimulated(slot) && CanDirect(slot))
                Scene.Party[slot].MoveForMechanic(destination, waypoints, Origin + arrive, Origin + hold);
        }

        private void ResetIdleArea()
            => Arena.EntityManager.IdleAreaFilter = position => ArenaData.Contains(Shape, position - Center, ArenaData.IdleEdgeMargin)
                // 土之虛景空閒時不要走進重力井（會切換浮空）。
                && (Shape != ArenaShape.Earth || ArenaData.GravityWells.All(well => Vector2.Distance(position - Center, well) > ArenaData.GravityWellRadius + 1));

        // 中途停止時，如果場地還是變形的狀態，由流程最上層的預設恢復。
        protected override void OnStop()
        {
            base.OnStop();
            if (!Embedded && Scene != null)
            {
                try
                {
                    ClearFlying();
                }
                catch (Exception)
                {
                    // 停止時隊員可能已經被清除。
                }
            }
            if (Embedded || Scene == null || Shape == ArenaShape.Normal)
                return;
            try
            {
                ChangeArena(ArenaShape.Normal);
            }
            catch (Exception)
            {
                // 停止時場景可能已經在清理，恢復失敗不影響停止。
                Shape = ArenaShape.Normal;
            }
        }

        /// <summary>
        /// 透過副本控制器送出場地變化的指令（數值取自記錄檔）。不在這個副本裡時不送，只記錄一行。
        /// </summary>
        internal void SendDirector(uint command, params uint[] arguments)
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
            => slot >= 0 && slot < Arena.Party.Count && Arena.Party[slot].IsActive && Arena.Party[slot].Entity.HP != 0;

        protected IEnumerable<SimActor> AliveParty => Arena.Party.Where(actor => actor.IsActive && actor.Entity.HP != 0);

        // ── 首領 ──

        /// <summary>設定開場仇恨（MT 第一、ST 第二），並讓首領選中 MT。這個首領不會轉向仇恨目標。</summary>
        protected void SetOpeningEnmity()
        {
            Arena.EntityManager.SetPartyEnmity(Boss, 100, 85, 20, 20, 25, 25, 25, 25);
            Boss.Entity.SetNetworkTarget(Arena.Party[0].Entity);
        }

        /// <summary>一階段首領的兩隻手。〔記錄檔：(102, 80) 那隻打 MT，(98, 80) 那隻打 ST〕</summary>
        private readonly SimActor[] _hands = new SimActor[2];

        // ── 開場倒數（使用者規則：從開怪開始的預設都要有）──
        // 音效編號與絕伊甸「P1 完整」相同：每秒 <se.12>，開始與結束 <se.4>。
        private const int CountdownTickSound = 12;
        private const int CountdownStartSound = 4;

        /// <summary>「開場倒數秒數」的選項，做法同極 永恆黑暗與絕伊甸。</summary>
        protected static IntegerOption CountdownOption(string name)
            => new IntegerOption(name, "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。倒數以聊天訊息顯示，不是遊戲內建的倒數畫面。倒數期間隊友不會動手，首領在倒數結束後才開始普攻與讀條。");

        /// <summary>安排開場倒數（OpeningLeadIn 要大於等於倒數秒數）。</summary>
        protected void ScheduleCountdown(int countdown)
        {
            if (countdown <= 0)
                return;
            // 倒數期間隊友不動手：先清掉共同攻擊的目標，開怪時再指回首領。
            Arena.EntityManager.SetCombatTarget(null);
            ScheduleAtOrNow(-countdown, () => GameChat.SendEcho($"戰鬥開始倒數 {countdown} 秒。", CountdownStartSound), "開場倒數");
            for (var second = Math.Min(5, countdown - 1); second >= 1; second--)
            {
                var remaining = second;
                ScheduleAtOrNow(-remaining, () => GameChat.SendEcho($"{remaining}", CountdownTickSound), "開場倒數");
            }
            ScheduleAtOrNow(0, () =>
            {
                Arena.EntityManager.SetCombatTarget(Boss);
                GameChat.SendEcho("戰鬥開始！", CountdownStartSound);
            }, "開場倒數結束");
        }

        /// <summary>二階段：換成二階段的首領（之後的讀條、普攻仇恨都用它）。</summary>
        protected void ReplaceBoss(SimActor actor)
        {
            Boss = actor;
            Arena.SetCombatTarget(actor);
        }

        /// <summary>普攻用的技能（二階段換成 0xA009）。</summary>
        protected ActionId AutoAttackAction = ActionId.普攻;

        /// <summary>兩隻手各普攻一名坦克：仇恨第一與第二、而且還活著的人（記錄檔中兩隻手同時出手）。</summary>
        protected void AttackTanks()
        {
            var order = Boss.GetPartyEnmityOrder().Where(actor => actor.IsActive && actor.Entity.HP != 0).Take(2).ToArray();
            for (var i = 0; i < order.Length && i < _hands.Length; i++)
                if (_hands[i] != null && _hands[i].IsActive)
                    _hands[i].ExecuteActionEffect(AutoAttackAction, order[i], null, null, 1, 0.1f);
        }

        /// <summary>從 from 秒到 until 秒之間，每 3.04 秒普攻一次（記錄檔的間隔）。</summary>
        protected void ScheduleAutoAttacks(SimTimeline timeline, double from, double until)
        {
            // 記錄檔的普攻時間可能早於本段的起點（例如分治法那段的第一下在 103.90，段落從 104 開始），時間軸不接受負數，略過。
            for (var at = from; at < until; at += AutoAttackInterval)
                if (at >= 0)
                    timeline.At(at, AttackTanks, "兩隻手普攻坦克");
        }

        internal const double AutoAttackInterval = 3.04;

        /// <summary>本段在整場戰鬥中的開始時間（開怪為零點）。各段的資料都用整場的時間，排進本段時間軸時減掉這個值。</summary>
        internal virtual double StartAt => 0;

        /// <summary>整場的時間換成本段時間軸的時間。</summary>
        protected double R(double fightTime) => fightTime - StartAt;

        /// <summary>
        /// 訴諸武力（死刑換 T）〔記錄檔〕：讀條 4.7 秒打 MT（頭標 0xDA），3.17 秒後第二下打 ST。
        /// 被打到的人附加打擊耐性降低（4 秒），身上已有的人再被打到視為陣亡；坦克以外的人被打到也視為陣亡（傷害遠超過血量）。
        /// </summary>
        protected void AddProsecution(SimTimeline timeline, double castAt)
        {
            timeline.At(R(castAt), () =>
            {
                var target = TopEnmity();
                if (target == null)
                    return;
                Boss.Cast(ActionId.訴諸武力, target: target, castTime: 4.7f, executeOnFinish: false);
                var slot = Arena.Party.IndexOf(target);
                if (slot >= 0)
                    Marker(slot, 0xDA);
            }, "訴諸武力讀條")
                .At(R(castAt + 4.96), () => HitTankbuster(ActionId.訴諸武力, TopEnmity()), "訴諸武力第一下")
                .At(R(castAt + 8.13), () =>
                {
                    // 第二下打 ST；ST 已陣亡時打 MT。〔推論：實戰是換 T 後的仇恨第一位〕
                    var target = IsAlive(1) ? Arena.Party[1] : TopEnmity();
                    HitTankbuster(ActionId.訴諸武力_第二下, target);
                }, "訴諸武力第二下");
        }

        /// <summary>合法武力的讀條（7.7 秒）：讀條的目標位置在首領東或西 15 米、北 10 米。〔記錄檔〕</summary>
        protected void CastLegitimateForce(bool eastFirst)
        {
            var action = eastFirst ? ActionId.合法武力_先東 : ActionId.合法武力_先西;
            Boss.Cast(action, target: null, castTime: 7.7f, omenHeading: 0,
                omenPosition: new Vector3(Scene.BossPosition.X + (eastFirst ? 15 : -15), Scene.BossPosition.Y - 10, 0), executeOnFinish: false);
            _host.LogSim($"合法武力：先打{(eastFirst ? "東" : "西")}半場。");
        }

        /// <summary>合法武力的一段：半場（寬 30、長 60）〔BossMod〕，打到就陣亡。讀條後 8.0 秒第一段、再 3.13 秒第二段。〔記錄檔〕</summary>
        protected void ResolveLegitimateForce(bool first, bool eastFirst)
        {
            var east = first == eastFirst;
            var action = first ? (eastFirst ? ActionId.合法武力_先東 : ActionId.合法武力_先西) : (eastFirst ? ActionId.合法武力_後西 : ActionId.合法武力_後東);
            var origin = new Vector2(Scene.BossPosition.X + (east ? 15 : -15), Scene.BossPosition.Y - 10);
            Run(new AreaMechanic($"合法武力（{(east ? "東" : "西")}半場）", ActionArea.Rectangle(60, 30), origin)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Fatal,
                Visual = result => Boss.ExecuteActionEffect(action, Boss, 0, result.HitActors, 8, 0.6f),
                Failed = result => Report(MechanicError.Fixed("合法武力", Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        private void HitTankbuster(ActionId action, SimActor target)
        {
            if (target == null)
                return;
            var slot = Arena.Party.IndexOf(target);
            Boss.ExecuteActionEffect(action, target, null, new[] { target }, 1, 0.6f);
            if (slot < 0 || !IsAlive(slot))
                return;
            if (slot > 1)
            {
                PunishHit(slot, "訴諸武力", "坦克以外的人吃到死刑。", Boss, lethal: true);
                return;
            }
            if (target.Entity.HasStatus(StatusId.打擊耐性降低))
            {
                PunishHit(slot, "訴諸武力", "同一名坦克連吃兩下死刑（要換 T）。", Boss, lethal: true);
                return;
            }
            target.SetStatus(StatusId.打擊耐性降低, 4, 0, Boss);
        }

        /// <summary>仇恨第一位、而且還活著的隊員；全員陣亡時為 null。</summary>
        protected SimActor TopEnmity()
            => Boss.GetPartyEnmityOrder().FirstOrDefault(actor => actor.IsActive && actor.Entity.HP != 0);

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
        protected internal AreaMechanic AvoidFromBoss(string name, ActionId action, ActionArea area, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaMechanic(name, area, new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y))
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result => Boss.ExecuteActionEffect(action, Boss, heading, result.HitActors, 8, 0.6f),
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        /// <summary>以某位隊員為中心的分散：範圍內只能有他自己，重疊視為致命。該隊員已陣亡時不發生。</summary>
        protected internal AreaMechanic Spread(string name, ActionId action, int target, float radius, int helper)
        {
            var mechanic = new AreaMechanic(name, ActionArea.Circle(radius), centerSlot: target)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Fatal
            };
            mechanic.Visual = result =>
            {
                if (IsAlive(target))
                    Helper(helper, Arena.Party[target].Pos).ExecuteActionEffect(action, Arena.Party[target], hitTargets: result.HitActors);
            };
            mechanic.Failed = result => Report(result.DescribeFailure(name, new[] { target }, target)
                .WithAttribution(result.Participants.Any(member => member.Slot == Self) ? new[] { Self } : Array.Empty<int>(), "可能是自身站得太近"), result);
            return mechanic;
        }

        /// <summary>播放場地效果。記錄檔的 32 位元數值是「播放 &lt;&lt; 16 | 保存」，槽位與數值取自記錄檔。</summary>
        internal void MapEffect(uint slot, uint flags) => Arena.PlayMapEffect(slot, (ushort)(flags >> 16), (ushort)(flags & 0xFFFF));

        /// <summary>在隊員頭上顯示點名標記；已陣亡的人不會被點名。</summary>
        protected void Marker(int slot, uint marker)
        {
            if (IsAlive(slot))
                Arena.Party[slot].ActorControl(ActorControlCategory.TargetIcon, marker, Arena.Party[slot].Id);
        }

        /// <summary>首領對全隊的傷害演出（沒有判定）。</summary>
        protected void Raidwide(ActionId action)
            => Boss.ExecuteActionEffect(action, Boss, null, AliveParty, 8, 0.6f);

        /// <summary>要躲開的地面範圍：範圍內有人就算失誤。演出由指定的輔助施法者在範圍中心播放。</summary>
        protected internal AreaMechanic Avoid(string name, ActionId action, Vector2 center, int helper, ActionArea area, float heading = 0,
            MechanicFailureSeverity severity = MechanicFailureSeverity.Fatal)
            => new AreaMechanic(name, area, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = severity,
                Visual = result =>
                {
                    var actor = Helper(helper, center, heading);
                    actor.ExecuteActionEffect(action, actor, heading, result.HitActors);
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };

        // ── 判定 ──

        internal void Run(SimMechanic mechanic) => Arena.EntityManager.RunMechanic(mechanic);

        internal void Run(IEnumerable<SimMechanic> mechanics)
        {
            var group = mechanics as IReadOnlyList<SimMechanic> ?? mechanics.ToArray();
            if (group.Count != 0)
                Run(group.Count == 1 ? group[0] : new MechanicGroup(group));
        }

        /// <summary>
        /// 回報一次失誤並執行處罰。規則（2026-12-10 使用者同意）：
        /// 致命失誤——被打到的人與造成失誤的人陣亡，模擬繼續，全員陣亡才結束；
        /// 非致命失誤——參與的人附加一層 60 秒的受傷加重並提示。
        /// 「失誤致死」設定關閉時恢復原作者的行為：致命失誤直接中斷模擬。
        /// </summary>
        internal void Report(MechanicError error, MechanicResult result = null)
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

        internal static bool DeathOnFailure => PluginHost.Instance?.Configuration.DeathOnFailure ?? true;

        /// <summary>被機制打到時附加的短時間易傷秒數（做法同絕伊甸的 PunishHit）。</summary>
        protected const float PunishVulnerabilitySeconds = 1.956f;

        /// <summary>
        /// 被機制打到的處罰（使用者規則）：身上已有易傷再被打到、或 lethal 為 true（傷害遠超過血量上限）就陣亡；
        /// 否則附加短時間易傷，並照極 永恆黑暗的做法疊一層 60 秒的受傷加重。關閉「失誤致死」時致命的直接中斷模擬。
        /// </summary>
        internal void PunishHit(int slot, string mechanic, string reason, SimActor source, bool lethal = false)
        {
            if (!IsAlive(slot))
                return;
            var actor = Arena.Party[slot];
            var vulnerable = actor.Entity.HasStatus(StatusId.魔法受傷加重);
            var fatal = lethal || vulnerable;
            var why = vulnerable && !lethal ? reason + "身上還有易傷又被打中。" : reason;
            Report(MechanicError.Rule(mechanic, new[] { slot }, why).WithAttribution(new[] { slot }));
            if (!DeathOnFailure)
            {
                if (fatal)
                    throw new SimMechanicFailedException(mechanic, why, alreadyReported: true);
                return;
            }
            if (fatal)
            {
                Kill(new[] { slot }, mechanic);
                return;
            }
            actor.SetStatus(StatusId.魔法受傷加重, PunishVulnerabilitySeconds, 0, source ?? Boss);
            actor.AdjustStatusStacks(StatusId.受傷加重, 1, 60, source ?? Boss);
        }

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
                actor.TakeDamage(actor.Entity.HP);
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

        protected void Complete()
        {
            if (Embedded)
                return;

            _complete = true;
            if (!_failedSelf && IsAlive(Self))
                VfxManager.ShowLockOn(Arena.Party[Self].Address, "m0489trg_a0c");
            _host.LogSim("本輪機制已結束，可停止或重新開始模擬。");
            NotifyExerciseCompleted();
        }
    }
}
