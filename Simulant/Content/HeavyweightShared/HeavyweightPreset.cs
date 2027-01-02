using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>被機制打到的後果。</summary>
    internal enum HitPenalty
    {
        /// <summary>直接陣亡。</summary>
        Death,
        /// <summary>附加傷害降低；身上已經有傷害降低時陣亡。</summary>
        DamageDown,
        /// <summary>附加傷害降低，已經有時只重新計時。用在紀錄證實連續被打到也沒有陣亡的機制（規則 5 的例外）。</summary>
        RepeatableDamageDown,
        /// <summary>附加切傷（持續傷害）；身上已經有切傷時陣亡。</summary>
        Bleed
    }

    /// <summary>
    /// 繁中服分支：阿卡狄亞零式登天鬥技場 重量級1~4 各層共用的底層。負責開場流程、段落串接、重播跳轉、走位、失誤處罰與場地邊緣。
    /// 各層只要提供首領、場地形狀與機制。做法比照 NecronPreset 與 U7aPreset，差別是沒有依賴特定副本的內容。
    /// </summary>
    internal abstract partial class HeavyweightPreset<TScene> : SimPresetBase<TScene> where TScene : SimScene
    {
        // 零點由 BeginTimeline 與 EmbedInto 設定，走位一律以它計時。小隊由 PrepareParty 非同步生成。
        private protected override bool ClockFollowsSubTimeline => false;

        public sealed override int Level => 100;
        // 四層的開場都是天氣 2〔實戰影片〕〔遊戲資料：環境檔〕；自動讀取會拿到 105，那是中途才換的。
        private static readonly PhaseData OpeningPhase = PhaseData.TerritoryWithWeather(2);
        public override PhaseData Phase => OpeningPhase;
        public override string Author => "Lance Wang";

        /// <summary>技能「傷害降低」，30 秒〔FF Logs〕。</summary>
        protected const ushort DamageDownStatus = 2911;
        protected const float DamageDownSeconds = 30;
        /// <summary>被打到時附加的狀態。登天鬥是傷害降低；其他副本依戰報覆寫。</summary>
        protected virtual (ushort Status, float Seconds) HitMark => (DamageDownStatus, DamageDownSeconds);
        /// <summary>帶著 <see cref="HitMark"/> 再被打到時只疊層、不直接陣亡（由扣血決定生死）。規則 2 的例外，要有證據才能開。</summary>
        protected virtual bool HitMarkStacks => false;
        /// <summary>疊層的上限。</summary>
        protected virtual int HitMarkLimit => 16;
        /// <summary>技能「切傷」，15 秒〔FF Logs〕。</summary>
        private const ushort BleedStatus = 2942;
        private const float BleedSeconds = 15;
        // 同時存在的讀條最多約 30 個（乙太流失的扇形、分散與十字）。
        // 遊戲最多 99 個角色（扣掉自己）；分身多的本體改用較少的數量。
        protected virtual int HelperTotal => 40;
        private const double ArenaCheckInterval = 0.1;
        private const float FallenDepth = 1.5f;
        // 傷害地板多久判定一次；實際的間隔與傷害沒有資料〔自訂〕。
        private const double DamageFloorInterval = 3;
        private readonly double[] _nextFloorHit = new double[8];

        private HeavyweightPreset<TScene> _root;
        /// <summary>串接流程的最上層；單獨執行時是自己。跨段落的狀態都記在這裡。</summary>
        protected HeavyweightPreset<TScene> Root => _root ?? this;
        internal bool Embedded => _root != null;
        internal SimActor Boss { get; private set; }

        private int _nextHelper;
        private bool _wipeScheduled;
        private bool _finished;
        /// <summary>本輪已經結束，只剩清場前的幾秒，之後的機制不再判定。</summary>
        protected bool Finished => Root._finished;
        private bool _arenaChanged;

        protected virtual double OpeningLeadIn => 4;
        protected virtual SimPosition InitialPartyPosition(int slot) => Spot(ArenaCenter, 4);

        // ── 各層要提供的內容 ──
        protected abstract Vector2 ArenaCenter { get; }
        protected abstract uint BossNameId { get; }
        protected abstract void SpawnBoss(Action<SimActor> ready);
        /// <summary>位置是否在目前的場地裡，margin 是離邊緣保留的距離。</summary>
        protected abstract bool InArena(Vector2 position, float margin);

        /// <summary>地上有持續傷害的區域，隊友走路時會繞開。各層可以加上自己的（漩渦、傷害地板）。</summary>
        protected virtual int Hazard(Vector2 position, float margin) => FireHazard(position, margin);
        protected bool Unsafe(Vector2 position, float margin) => Hazard(position, margin) > SafeRoute.Safe;
        /// <summary>不在安全範圍裡的位置會不會掉下去。傳回 false 代表站在傷害地板上。</summary>
        protected virtual bool Falls(Vector2 position) => true;
        /// <summary>每輪開始時決定隨機結果，串接時在這裡加入各段。</summary>
        protected virtual void PrepareExercise() { }
        /// <summary>生成首領以外的實體，全部就緒後呼叫 ready。只有最上層會執行。</summary>
        protected virtual void PrepareAdditionalActors(Action ready) => ready();
        /// <summary>零點之前的動作：仇恨、場地初始狀態、倒數。只有最上層會執行。</summary>
        protected virtual void SchedulePrelude() { }
        protected abstract SimTimeline BuildExercise();

        // ── 串接 ──
        /// <summary>讓這一段沿用使用者單獨練習時存下的選項，再接到父流程。</summary>
        internal void EmbedWithSavedOptions(HeavyweightPreset<TScene> parent)
        {
            AdoptRuntime(parent);
            LoadSavedOptions();
            // 選項會帶入該段自己的職能與示範設定，再接一次改回父流程的值。
            AdoptRuntime(parent);
            _root = parent.Root;
            PrepareExercise();
        }

        /// <summary>在排進時間軸之前就需要首領的場合（補上段落的起始狀態）。</summary>
        internal void AdoptBoss(HeavyweightPreset<TScene> parent) => Boss = parent.Boss;

        /// <summary>把這一段排進父時間軸，offset 是這一段的零點相對父零點的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, HeavyweightPreset<TScene> parent, double offset)
        {
            Boss = parent.Boss;
            Origin = parent.Origin + offset;
            timeline.At(offset, SegmentGate.Wrap(BuildExercise(), Segment));
        }

        // ── 開場 ──
        protected sealed override void BuildTimeline(SimTimeline timeline)
        {
            PrepareExercise();
            timeline.At(0, () => PrepareParty(PrepareScene), "準備模擬小隊和場景");
        }

        private void PrepareScene()
        {
            Scene.EntityManager.KeepEffectAfterExtraCast = true;
            Scene.EntityManager.IdleAreaFilter = position => InArena(position, 1.2f) && !Unsafe(position, 0.6f);
            Scene.EntityManager.Hazards = new SafeRoute(position => !InArena(position, 0.15f) ? SafeRoute.Void : Hazard(position, 0.5f));
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsSimulated(slot))
                    continue;
                Scene.Party[slot].Pos = (FromPull ? Spot(PullSpots[slot], 0.6f) : InitialPartyPosition(slot)).Sample(OpeningRandom ?? Random);
                Scene.Party[slot].Heading = (float)Math.PI;
                Scene.Party[slot].BehaviorOptions.CatchUp = true;
            }

            var actorReady = SimScene.WhenAllActorsReady(HelperTotal + 1,
                () => PrepareAdditionalActors(() => Scheduler.ScheduleAfter(2, BeginExercise, "場景就緒後開始機制")));
            SpawnBoss(actor =>
            {
                Boss = actor;
                actorReady();
            });
            Scene.SpawnHelpers(HelperTotal, new Vector3(ArenaCenter, 0), actorReady, BossNameId);
            KeepActorsHidden();
        }

        /// <summary>還沒上場的首領與分身，模型載入後會被客戶端顯示出來；每 0.1 秒檢查，看到就再隱藏。</summary>
        private void KeepActorsHidden()
        {
            int hidden = 0, onStage = 0;
            var transparent = new Dictionary<SimActor, double>();
            var failed = false;
            Poll(0.1, () =>
            {
                try
                {
                    foreach (var actor in Scene.EntityManager.SnapshotActors())
                        if (actor.KeepHidden())
                        {
                            // 區分場外預載與場中閃現。避免每次輪詢刷滿日誌。
                            var position = actor.Entity.Pos;
                            if (Vector2.DistanceSquared(position, ArenaCenter) > 10000)
                            {
                                if (hidden++ == 0)
                                    _host.LogVerbose($"場外預載模型 {actor.BNpcBaseId} 自行顯示，已重新隱藏。");
                            }
                            else if (++onStage <= 20 || onStage % 100 == 0)
                                _host.LogVerbose($"場內模型 {actor.BNpcBaseId} 自行顯示，已重新隱藏。位置 ({position.X:F1}, {position.Y:F1})，流程 {Now:F3} 秒，累計 {onStage} 次。");
                        }
                        else if (!actor.UnexpectedlyTransparent || Vector2.DistanceSquared(actor.Entity.Pos, ArenaCenter) > 2500)
                            transparent.Remove(actor);
                        else if (!transparent.TryGetValue(actor, out var since))
                            transparent[actor] = Now;
                        else if (since >= 0 && Now - since > 1.5)
                        {
                            // 淡出只有 1 秒，之後會收走；超過就是該出現的東西看不到。每次出現只記一次。
                            transparent[actor] = -1;
                            _host.LogWarning($"場內模型 {actor.BNpcBaseId} 應該看得到，卻是透明的（流程 {since:F1} 秒起）。");
                        }
                }
                catch (Exception error) when (error is InvalidOperationException || error is NullReferenceException)
                {
                    if (!failed)
                        _host.LogWarning($"檢查實體的顯示狀態失敗（之後不再記錄）：{error.Message}");
                    failed = true;
                }
                return true;
            }, "還沒上場的實體保持隱藏");
        }

        private void BeginExercise()
        {
            var seekCut = ReplaySeekCut(Segment);
            BeginTimeline((IsReplaySeek ? 4 : OpeningLeadIn) - seekCut);
            Scene.SetCombatTarget(Boss);
            CheckArena();
            WatchHits();
            HookOutputScale();
            Scene.EntityManager.MirrorStandInDebuffs = true;
            SchedulePrelude();
            ScheduleFollow();
            StartAppearance();
            // 起點是流程的第一段時 seekCut 為 0，一樣要補上該段開始時的場地。
            if (IsReplaySeek && Simulant.SimReplay.ReplayPlayback.Current.StartSegment != null)
            {
                PrepareReplaySeek(Simulant.SimReplay.ReplayPlayback.Current.StartSegment);
                ScheduleAtOrNow(seekCut - 2.9, () => PlaceBossesAsRecorded(0), "重播接續：首領放到紀錄裡的位置");
                // 前一段最後幾秒的跳躍或衝刺不會重播，首領會從舊位置自己走過來；差得多時在段落開始後 1.3 秒再放一次。
                ScheduleAtOrNow(seekCut + 1.3, () => PlaceBossesAsRecorded(1.5f), "重播接續：補上前一段最後的移動");
            }
            StartCombat(seekCut);
            var timeline = BuildExercise();
            EnterCombatUnlessCountingDown();
            // 首領提早倒下時，剩下的節點不再執行；倒下後的演出可能長達一分多鐘。
            PlayFromOrigin(FilterForReplaySeek(SegmentGate.Guard(timeline, () => !_concluded), seekCut));
        }

        protected new void Complete()
        {
            if (Embedded || _finished)
                return;
            ReportDamage();
            _finished = true;
            base.Complete();
        }

        // ── 場地 ──
        /// <summary>場地效果改變過後，停止時要重新載入區域才會恢復原狀。</summary>
        internal override bool ReloadZoneAfterStop => Root._arenaChanged;
        protected void MarkArenaChanged() => Root._arenaChanged = true;

        /// <summary>換天氣（天空與光線）。記在最上層，停止時才會還原。</summary>
        protected void ChangeSky(byte weather, float transition = 1)
        {
            if (Finished)
                return;
            _host.LogVerbose($"天氣 {weather}，流程 {Now:F3} 秒。");
            Root.SetWeather(weather, transition);
        }

        // 地板沒有技能編號。
        private const uint FloorAction = 0;

        private void CheckArena()
        {
            if (_finished)
            {
                // 首領倒下後的過場也會換地板，旁觀的人掉下去一樣要放回來。
                if (!Concluding)
                    return;
                CatchFallenSpectator();
                Scheduler.ScheduleAfter(ArenaCheckInterval, CheckArena, "場地邊緣檢查");
                return;
            }
            foreach (var slot in AliveSlots.Where(slot => !Airborne(slot) && !InArena(Scene.Party[slot].JudgementPosition, 0)).ToArray())
            {
                if (Falls(Scene.Party[slot].JudgementPosition))
                    Punish(MechanicError.Boundary("場地邊緣", slot), new[] { slot }, HitPenalty.Death);
                else if (Scheduler.ElapsedSeconds >= _nextFloorHit[slot])
                {
                    _nextFloorHit[slot] = Scheduler.ElapsedSeconds + DamageFloorInterval;
                    Punish(MechanicError.Rule("傷害地板", new[] { slot }, "站在有傷害的地板上").WithAttribution(new[] { slot }),
                        new[] { slot }, HitPenalty.DamageDown);
                    // 疊層的關卡照實際傷害決定生死，地板也要扣血；沒有紀錄，用其他要躲的範圍的水準〔推論〕。
                    if (HitMarkStacks)
                        Hurt(slot, FloorAction, 1, periodic: false);
                }
            }
            CatchFallenSpectator();
            WatchRisen();
            Scheduler.ScheduleAfter(ArenaCheckInterval, CheckArena, "場地邊緣檢查");
        }

        /// <summary>
        /// 旁觀（示範與重播）時地板收起來，本人會掉下去，之後整場都看不到場地〔2026-12-30 遊戲錄影：王者隕石〕。
        /// 掉下去就放回最近的平台。自己練習時摔下去是失誤，照常判定，不放回。
        /// </summary>
        private void CatchFallenSpectator()
        {
            var me = IsSpectating ? Scene.LocalPlayer : null;
            if (me == null || !me.IsActive || me.Pos3D.Z > -FallenDepth)
                return;
            var from = me.Pos;
            var spots = Enumerable.Range(-20, 41).SelectMany(x => Enumerable.Range(-20, 41).Select(y => ArenaCenter + new Vector2(x, y)))
                .Where(spot => InArena(spot, 2)).OrderBy(spot => Vector2.DistanceSquared(spot, from)).ToArray();
            if (spots.Length == 0)
                return;
            me.ActorSetPos(new Vector3(spots[0], 0), me.Heading);
            _host.LogVerbose($"旁觀的角色掉出場地，放回 {spots[0]}。");
        }

        // ── 走位 ──
        protected static SimPosition Spot(Vector2 position, float radius = 0.4f) => SimPosition.Ellipse(position, radius);
        protected internal override bool CanDirect(int slot) => IsAlive(slot);

        protected internal bool IsAlive(int slot)
            => slot >= 0 && slot < Scene.Party.Count && Scene.Party[slot].IsActive && Scene.Party[slot].Entity.Hp != 0;
        protected IEnumerable<int> AliveSlots => Enumerable.Range(0, Scene.Party.Count).Where(IsAlive);
        protected SimActor[] AliveParty => AliveSlots.Select(slot => Scene.Party[slot]).ToArray();

        // ── 首領 ──
        protected void SetOpeningEnmity()
        {
            // 不連帶設定攻擊目標，否則開場倒數期間隊友會提早開打。
            Boss.SetPartyEnmity(false, 100, 85, 20, 20, 25, 25, 25, 25);
            if (Root.FromPull)
                PlaceBoss(PullPosition.Value, 0);
            else
                FaceTank();
        }

        // ── 跟著第一仇恨 ──
        /// <summary>
        /// 首領釘在原地、只轉向不走路的時段（開怪後的秒數）。其他時候沒有讀條就會追第一仇恨：
        /// 離開目標圈 2.5 公尺以上才走，和原版的規則相同〔FF Logs：各層三場以上，普攻與移動的位置〕。
        /// </summary>
        protected virtual (double From, double To)[] RootedWindows => Array.Empty<(double, double)>();

        /// <summary>現在沒有讀條時首領該怎麼跟。</summary>
        protected EnmityFollowMode FollowMode
            // 跳回場中常和釘住的起點同一刻，留 0.05 秒避免浮點誤差。
            => RootedWindows.Any(window => BattleNow + 0.05 >= window.From && BattleNow + 0.05 < window.To) ? EnmityFollowMode.FacingOnly : EnmityFollowMode.MoveAndFace;

        /// <summary>機制結束，首領恢復跟著第一仇恨。</summary>
        protected void FaceTank(SimActor boss = null)
        {
            boss = boss ?? Boss;
            if (!Finished && boss.Entity.Hp != 0)
                boss.FollowTopEnmity = FollowMode;
        }

        /// <summary>開怪前首領站的地方，由 MT 往場中拉〔FF Logs〕。首領不會走動的關卡傳回 null。</summary>
        protected virtual Vector2? PullPosition => null;
        /// <summary>開怪時首領直接生成的位置；不是從開怪開始時為 null。生成後才搬會看到首領瞬移。</summary>
        protected Vector2? PullStart => FromPull ? PullPosition : null;
        /// <summary>這一輪是從開怪開始的。重播從中間接續時不是。</summary>
        protected internal bool FromPull => PullPosition != null && CombatStart <= 0 && (!IsReplaySeek || ReplaySeekCut(Segment) <= 0);

        // 開怪前全隊在首領南邊。〔FF Logs〕MT 離首領 17 到 24 公尺，其他人的位置是〔自訂〕。
        private static readonly Vector2[] PullSpots =
        {
            new Vector2(100, 108), new Vector2(102.5f, 109.5f), new Vector2(97, 113), new Vector2(103, 113),
            new Vector2(97.5f, 110), new Vector2(105, 111), new Vector2(94.5f, 112), new Vector2(107, 113.5f)
        };

        private void ScheduleFollow()
        {
            if (FromPull)
            {
                ScheduleAtOrNow(0, () => FaceTank(), "開怪，首領追向 MT");
                // 首領往南走到場中，MT 再穿過去站到北邊〔FF Logs：約 4 秒完成〕。
                // 準備期間就要叫大家留在原地，否則坦克與近戰會先跑去貼首領，首領拉不到場中〔2026-12-30 離線日誌：第三層停在 (99, 93)〕。
                ScheduleAtOrNow(-600, () => MoveAll(slot => Spot(PullSpots[slot], 0.6f), (Now, Now + 0.4), 1.4), "開怪前留在首領南邊");
                ScheduleAtOrNow(1.4, () => MoveAll(InitialPartyPosition, (3.2, 4.4), 5, urgent: true), "MT 把首領拉到場中");
            }
            foreach (var edge in RootedWindows.SelectMany(window => new[] { window.From, window.To }))
                if (edge > BattleNow && edge < 1e6)
                    ScheduleAtOrNow(edge - CombatStart + 0.01, () =>
                    {
                        if (Boss.FollowTopEnmity != EnmityFollowMode.Disabled)
                            FaceTank();
                    }, "首領開始或停止追第一仇恨");
        }

        /// <summary>還活著的隊員，照仇恨高低排列。有兩隻首領時用 <paramref name="boss"/> 指定是哪一隻。</summary>
        protected int[] EnmityOrder(SimActor boss = null)
            => (boss ?? Boss).GetPartyEnmityOrder().Select(actor => Scene.Party.IndexOf(actor)).Where(IsAlive).ToArray();

        /// <summary>普攻。<paramref name="count"/> 是同時打到仇恨最高的幾個人。</summary>
        protected void AutoAttack(uint action, SimActor boss = null, int count = 1)
        {
            if (Finished)
                return;
            boss = boss ?? Boss;
            var order = EnmityOrder(boss);
            if (order.Length == 0)
                return;
            var targets = order.Take(count).Select(slot => Scene.Party[slot]).ToArray();
            boss.ExecuteActionEffect(action, targets[0], null, count == 1 ? null : targets, count, 0.1f);
            // 普攻走的是另一條出招路徑，不會觸發 ActionResolved；易傷與扣血要和其他招式一樣算。
            // 魔法易傷下的物理普攻和平常一樣（78 下）〔FF Logs〕；帶同類易傷吃普攻沒有紀錄，照規則 2 陣亡〔推論〕。
            Root.ResolveHits(boss, action, targets);
        }

        /// <summary>
        /// 重播從中間開始時，首領要站在紀錄裡的位置。首領會跟著坦克走，不一定在場中；
        /// 差半公尺，從首領拉出來的線就可能被別人擋到〔離線重播：本體二運〕。
        /// </summary>
        private void PlaceBossesAsRecorded(float tolerance)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            foreach (var boss in Bosses)
                // 已經離場藏起來的不放回場內，否則會在場上閃爍。
                if (!Finished && boss != null && boss.IsActive && !boss.StayHidden && boss.Entity.IsTargetable && replay.RecordedPosition(boss, out var position, out var heading) && InArena(position, 0)
                    && Vector2.Distance(boss.Pos, position) >= tolerance)
                    Teleport(boss, position, heading);
        }

        /// <summary>
        /// 首領現在的位置與面向，給「讀條那一刻朝哪裡就打哪裡」的招式用。重播時照紀錄：
        /// 坦克貼得很近時，差幾公分面向就差很多，重算會把沒打到人的場次播成打到人。
        /// </summary>
        protected (Vector2 Position, double Heading) BossStance(SimActor boss = null)
        {
            boss = boss ?? Boss;
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            return replay != null && replay.RecordedPosition(boss, out var position, out var heading) && InArena(position, 0)
                ? (position, heading)
                : (boss.Pos, boss.Heading);
        }

        private readonly Dictionary<string, int> _changes = new Dictionary<string, int>();

        /// <summary>開始追蹤一個會中途換人的結果（例如線在誰手上），之後每次輪詢都用 <see cref="ReplayableChange"/>。</summary>
        protected void TrackChanges(string name, int initial)
        {
            _changes[name] = 1;
            ReplayableSetting(name + "#0", ChangeText(initial));
        }

        /// <summary>
        /// 現在的結果。平常傳回剛算出來的值，換人時寫進重播檔；重播時照紀錄的時間換人，不重算：
        /// 每 0.1 秒看一次「誰碰到線」，重播時差幾毫秒就會是另一個人先碰到。舊的重播檔沒有記，照樣重算。
        /// </summary>
        protected int ReplayableChange(string name, int current, int live)
        {
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay == null || !Recorded(0, out _, out _))
            {
                if (replay == null && live != current)
                    ReplayableSetting(name + "#" + _changes[name]++, ChangeText(live));
                return live;
            }
            while (Recorded(_changes[name], out var time, out var value) && time <= Now)
            {
                current = value;
                _changes[name]++;
            }
            return current;

            bool Recorded(int index, out double at, out int result)
            {
                at = 0;
                result = 0;
                if (!replay.TryGetSetting(SegmentKey, Segment?.Occurrence ?? 0, name + "#" + index, out var text))
                    return false;
                var parts = text.Split(':');
                return parts.Length == 2 && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out at)
                    && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
            }
        }

        private string ChangeText(int value) => FormattableString.Invariant($"{Now:0.###}:{value}");

        /// <summary>場上的首領；有兩隻的由該層覆寫。</summary>
        protected virtual IEnumerable<SimActor> Bosses => new[] { Boss };

        /// <summary>把首領固定在指定位置與面向，不再跟著仇恨轉向。</summary>
        protected void PlaceBoss(Vector2 position, double heading, SimActor boss = null)
        {
            boss = boss ?? Boss;
            Root._glides.Remove(boss);
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Teleport(boss, position, heading);
        }

        // 進行中的滑行；換成新的移動或被放到別處時，舊的收尾就不再執行。
        private readonly Dictionary<SimActor, object> _glides = new Dictionary<SimActor, object>();

        /// <summary>取消還沒結束的跳躍或滑行（首領離場時用）。</summary>
        protected void StopGlide(SimActor boss) => Root._glides.Remove(boss);

        /// <summary>在 <paramref name="seconds"/> 秒內滑到目標，不瞬移。衝刺約 0.5 秒滑完〔FF Logs〕。</summary>
        protected void Slide(SimActor boss, Vector2 target, double seconds, double heading)
        {
            if (Finished || boss.Entity.Hp == 0)
                return;
            var token = new object();
            Root._glides[boss] = token;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Glide(boss, target, seconds, heading, token);
        }

        /// <summary>
        /// 首領跳到別處：招式帶著落點，起跳約 0.4 秒後滑過去、0.45 秒到〔FF Logs：兩隻首領的座標〕。
        /// 落地後面向移動的方向，原地跳則不轉〔FF Logs：98 次有 96 次〕；<paramref name="castHeading"/> 是下一次讀條開始時才轉過去的方向。
        /// </summary>
        protected void Jump(SimActor boss, uint action, Vector2 landing, double? castHeading = null, EnmityFollowMode follow = EnmityFollowMode.Disabled)
        {
            if (Finished || boss.Entity.Hp == 0)
                return;
            var token = new object();
            Root._glides[boss] = token;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.StopMoving();
            Vector2 from = boss.Pos;
            // 起跳朝移動的方向；落地預設維持同一個方向。
            var facing = Vector2.Distance(from, landing) < 1 ? boss.Heading : HeadingOf(from, landing);
            var landed = facing;
            if (!LandingFacesTravel && castHeading is double fixedHeading)
            {
                landed = fixedHeading;
                facing = Vector2.Distance(from, landing) < 0.5f ? landed : HeadingOf(from, landing);
            }
            if (castHeading is double next)
                Root._castHeadings[boss] = next;
            else
                Root._castHeadings.Remove(boss);
            boss.ExecuteAt(Plain(action), new Vector3(landing, 0), (float)facing, hits: Array.Empty<SimActor>());
            Scheduler.ScheduleAfter(0.4, () => Glide(boss, landing, 0.45, landed, token, follow), "首領起跳後移動");
        }

        /// <summary>跳躍落地面向移動的方向，讀條才轉〔FF Logs：登天鬥四層〕。沒有核對過的副本傳回 false，落地就朝指定的方向。</summary>
        protected virtual bool LandingFacesTravel => true;

        private readonly Dictionary<SimActor, double> _castHeadings = new Dictionary<SimActor, double>();

        /// <summary>讀條開始：跳躍時指定了方向的話，這時才轉過去〔FF Logs〕。</summary>
        protected void TurnForCast(SimActor boss)
        {
            if (!Root._castHeadings.TryGetValue(boss, out var heading))
                return;
            Root._castHeadings.Remove(boss);
            boss.FaceNetwork((float)heading);
        }

        /// <summary>沿著一串位置等速滑過去（每段 <paramref name="step"/> 秒），走完面向 <paramref name="heading"/>。</summary>
        protected void GlideAlong(SimActor boss, Vector2[] path, double step, double heading)
        {
            if (Finished || boss.Entity.Hp == 0)
                return;
            var token = new object();
            Root._glides[boss] = token;
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Leg(0);

            void Leg(int index)
            {
                if (Finished || !boss.IsActive || !Root._glides.TryGetValue(boss, out var current) || current != token)
                    return;
                if (index == path.Length)
                {
                    Root._glides.Remove(boss);
                    boss.StopMoving();
                    boss.ActorMove(new Vector3(path[index - 1], 0), (float)heading);
                    return;
                }
                boss.MoveTo(path[index], (float)(Vector2.Distance(boss.Pos, path[index]) / step));
                Scheduler.ScheduleAfter(step, () => Leg(index + 1), "沿曲線滑行");
            }
        }

        private void Glide(SimActor boss, Vector2 target, double seconds, double heading, object token, EnmityFollowMode follow = EnmityFollowMode.Disabled)
        {
            bool Current() => !Finished && boss.IsActive && Root._glides.TryGetValue(boss, out var current) && current == token;
            if (!Current())
                return;
            var distance = Vector2.Distance(boss.Pos, target);
            if (distance > 0.3f)
                boss.MoveTo(target, (float)(distance / seconds));
            Scheduler.ScheduleAfter(seconds + 0.05, () =>
            {
                if (!Current())
                    return;
                Root._glides.Remove(boss);
                // 途中已經改成跟著坦克走的，不要拉回來。
                if (boss.FollowTopEnmity != EnmityFollowMode.Disabled)
                    return;
                // 已經滑到就只轉向：瞬移剛好落在衝刺動作拿起武器的時刻（第 0.53 秒〔遊戲資料〕），避免打斷動作〔推論〕。
                if (Vector2.Distance(boss.Pos, target) < 0.3f)
                {
                    boss.StopMoving();
                    boss.ActorMove(new Vector3(target, 0), (float)heading);
                }
                else
                    Teleport(boss, target, heading);
                boss.FollowTopEnmity = follow;
            }, "首領到位");
        }

        /// <summary>
        /// 重新出現。用隱藏動畫（hide/mon_sp）離場的模型，只開啟繪製仍然看不見，要再播一次出現動畫〔遊戲資料〕。
        /// 模型載入要一點時間，載入前播的動畫會被吃掉，所以等到載入完再播。
        /// </summary>
        protected void Reveal(SimActor actor, uint showTimeline)
        {
            actor.EnableDraw();
            var tries = 0;
            Poll(0.05, () =>
            {
                if (Finished || !actor.IsActive || actor.StayHidden)
                    return false;
                if (!actor.ModelLoaded && ++tries < 60)
                    return true;
                actor.PlayTimeline(showTimeline);
                return false;
            }, "等模型載入後播出現動畫", 0.05);
        }

        /// <summary>
        /// 讓藏起來的物件出現：先在場外載入模型，放進場的同時播 <paramref name="timeline"/>，不會先露出站著的樣子。
        /// <paramref name="valid"/> 回傳 false 時放棄（等載入的期間又被藏起來或改用在別處）。
        /// </summary>
        protected void Emerge(SimActor actor, uint timeline, Func<bool> valid = null)
        {
            var tries = 0;
            actor.Preload();
            Poll(0.05, () =>
            {
                if (Finished || !actor.IsActive || actor.StayHidden || valid?.Invoke() == false)
                    return false;
                if (!actor.ModelLoaded && ++tries < 60)
                    return true;
                if (tries > 2)
                    _host.LogVerbose($"模型 {actor.BNpcBaseId} 載入較慢，晚了 {tries * 0.05:F2} 秒出現。");
                actor.EnableDraw();
                actor.PlayTimeline(timeline);
                return false;
            }, "等模型載入後出現", 0.05);
        }

        /// <summary>首領的瞬發演出，沒有判定。</summary>
        protected void Gesture(SimActor actor, uint action, double? heading = null)
        {
            if (!Finished && actor.IsActive && Boss.Entity.Hp > 0)
                actor.ExecuteUntargeted(Plain(action), (float?)heading, hits: Array.Empty<SimActor>());
        }

        /// <summary>
        /// 只用技能表資料的招式。技能表的範圍類型沒有定義時（例如 47249 的 CastType 7），結算會丟例外中止整個模擬，
        /// 這類招式只播演出；判定由各機制自己指定範圍。
        /// </summary>
        protected static ActionDef Plain(uint action)
        {
            var plain = new ActionDef(action);
            if (plain.ResolveTargeting(null, null) != ActionTargeting.Auto)
                return plain;
            try
            {
                _ = plain.Area;
                return plain;
            }
            catch (Exception error) when (error is NotSupportedException || error is InvalidOperationException || error is ArgumentException)
            {
                return new ActionDef(action, targeting: ActionTargeting.None);
            }
        }

        /// <summary>
        /// 只有演出、不算打到任何人的招式。首領與分身的讀條多半是這種，傷害由輔助施法者另外出招〔FF Logs〕；
        /// 照技能表的範圍算的話，會把站對位置的人也算成被打到。
        /// </summary>
        protected static ActionDef Silent(uint action) => new ActionDef(action, targeting: ActionTargeting.None);

        // ── 技能演出與判定 ──
        /// <summary>直接移到指定位置。先停掉進行中的移動，否則舊的移動會一直等它走到原本的目標，30 秒後逾時而中斷模擬。</summary>
        protected static void Teleport(SimActor actor, Vector2 position, double heading = 0)
        {
            actor.StopMoving();
            actor.ActorSetPos(new Vector3(position, 0), (float)heading);
        }

        /// <summary>
        /// 花 1 秒淡出，完全看不見之後才收走，不會瞬間消失。
        /// 淡出後透明度會停在 0，再顯示也看不見〔2026-12-30 遊戲內量測〕，所以收走之後馬上還原，之後可以重複使用。
        /// </summary>
        protected void FadeAway(SimActor actor, Action remove)
        {
            if (!actor.IsActive)
                return;
            actor.FadeOut();
            Scheduler.ScheduleAfter(SimActor.FadeSeconds + 0.1, () =>
            {
                if (!actor.IsActive)
                    return;
                remove();
                if (actor.IsActive)
                    actor.FadeIn();
            }, "淡出後收走");
        }

        /// <summary>輪流取用看不見的輔助施法者。整個流程共用同一批，串接的各段接著上一段的順序。</summary>
        protected SimActor Helper(Vector2 position, double heading = 0)
        {
            var helpers = Scene.Helpers;
            var actor = helpers[Root._nextHelper++ % helpers.Length];
            actor.ActorSetPos(new Vector3(position, 0), (float)heading);
            return actor;
        }

        /// <summary>對全隊的傷害演出，沒有判定。</summary>
        protected void Raidwide(uint action)
            => Helper(ArenaCenter).Execute(Plain(action), hits: AliveParty);

        protected static ActionDef Define(uint action, ActionArea area) => new ActionDef(action) { Area = area };

        /// <summary>
        /// 有讀條與地面預兆、要躲開的範圍。從 <paramref name="castSeconds"/> 秒前開始讀條，在 <paramref name="at"/> 判定。
        /// 位置在起讀時決定。
        /// </summary>
        protected void AddDodge(SimTimeline timeline, string name, ActionDef action, double at, double castSeconds,
            Func<Vector2> position, Func<double> heading = null, HitPenalty penalty = HitPenalty.DamageDown, Action<CheckResult> onHit = null)
        {
            SimActor caster = null;
            var center = Vector2.Zero;
            var facing = 0f;
            timeline.At(at - castSeconds, () =>
            {
                center = position();
                facing = (float)(heading?.Invoke() ?? 0);
                caster = Helper(center, facing);
                caster.BeginCast(action, heading: facing);
            }, name + "讀條");
            timeline.At(at, () =>
            {
                if (caster != null)
                    Scene.Run(Dodge(name, action, center, facing, caster, penalty, onHit));
            }, name + "判定");
        }

        /// <summary>要躲開的範圍，範圍內有人就是失誤。</summary>
        protected AreaCheck Dodge(string name, ActionDef action, Vector2 center, float heading, SimActor caster,
            HitPenalty penalty = HitPenalty.DamageDown, Action<CheckResult> onHit = null)
            => new AreaCheck(name, action, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, heading: heading, result: result),
                Failed = result =>
                {
                    var hit = Slots(result);
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), hit).WithAttribution(hit), hit, penalty, result);
                    onHit?.Invoke(result);
                }
            };

        /// <summary>以某位隊員為中心、只能打到自己的範圍。被波及的人照 penalty 處罰，中心的人不罰。</summary>
        protected AreaCheck Spread(string name, ActionDef action, int target, SimActor caster, HitPenalty penalty)
            => new AreaCheck(name, action, target)
            {
                MaxPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], result: result),
                Failed = result =>
                {
                    var others = Slots(result).Where(slot => slot != target).ToArray();
                    Punish(MechanicError.Targeted(name, new[] { target }, Slots(result), target)
                        .WithAttribution(others.Contains(Self) ? new[] { Self } : Array.Empty<int>(), "可能是自身站得太近"), others, penalty, result);
                }
            };

        /// <summary>
        /// 以某位隊員為中心的分攤。人數不足時範圍內的人陣亡；人數夠但有人沒進來時只提示。
        /// </summary>
        protected AreaCheck Stack(string name, ActionDef action, int target, int minimum, SimActor caster, bool reportAbsent, Func<int, bool> member = null)
            => new AreaCheck(name, action, target)
            {
                MinPlayers = minimum,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], result: result),
                Succeeded = result =>
                {
                    var absent = result.Skipped ? Array.Empty<int>() : AliveSlots.Except(Slots(result)).ToArray();
                    if (reportAbsent && absent.Length > 0)
                        Report(MechanicError.Rule(name, absent, "沒有進分攤").WithAttribution(absent));
                },
                Failed = result =>
                {
                    // 同時有好幾個分攤時，只有該進這一個的人算沒到。
                    var absent = AliveSlots.Except(Slots(result)).Where(slot => member?.Invoke(slot) != false).ToArray();
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), Slots(result), $"分攤人數不足，至少要 {minimum} 人").WithAttribution(absent),
                        Slots(result), HitPenalty.Death, result);
                }
            };

        protected static int[] Slots(CheckResult result) => result.Participants.Select(member => member.Slot).ToArray();

        // ── 失誤 ──
        internal static bool DeathOnFailure => Simulant.SimReplay.ReplayPlayback.Current?.DeathOnFailure
            ?? PluginHost.Instance?.Configuration.DeathOnFailure ?? true;

        /// <summary>記錄並提示一次失誤。失誤次數與標記記在流程的最上層。</summary>
        internal new void Report(MechanicError error, CheckResult result = null)
        {
            var root = Root;
            if (root._finished)
                return;
            NoteMistake();
            var message = FormattableString.Invariant($"[{Name}] {root.Now:0.000} 秒：") + root.RecordMistake(error);
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            if (result != null)
                result.FailureReported = true;
        }

        private readonly double[] _bleedAt = Enumerable.Repeat(double.NegativeInfinity, 8).ToArray();

        // ── 走位 ──
        /// <summary>
        /// 整理到位時間窗：底層規定「最早到達 ≤ 最晚到達 ≤ 結束保持」，不符合就中止整個模擬。
        /// 段落裡的時間由多個機制時間相減得出，這裡統一把順序排好，不因為時間窗太緊而中斷練習。
        /// </summary>
        private static ArrivalWindow Tidy(ArrivalWindow arrive)
            => arrive.Earliest is double first && first > arrive.Latest ? (arrive.Latest, arrive.Latest) : arrive;

        protected new void Move(int slot, SimPosition position, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI, bool straight = false)
            => base.Move(slot, position, Tidy(arrive), Math.Max(hold, arrive.Latest), urgent, gapClose, northHeading, straight);

        protected new void MoveAll(SimPosition destination, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI, bool straight = false)
            => MoveAll(_ => destination, arrive, hold, urgent, gapClose, northHeading, straight);

        protected new void MoveAll(IReadOnlyList<SimPosition> destinations, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI, bool straight = false)
            => MoveAll(slot => destinations[slot], arrive, hold, urgent, gapClose, northHeading, straight);

        protected new void MoveAll(Func<int, SimPosition> destination, ArrivalWindow arrive, double hold, bool urgent = false, bool gapClose = false, double northHeading = Math.PI, bool straight = false)
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Move(slot, destination(slot), arrive, hold, urgent, gapClose, northHeading, straight);
        }

        /// <summary>提示失誤並處罰被打到的人。</summary>
        protected void Punish(MechanicError error, IReadOnlyCollection<int> victims, HitPenalty penalty, CheckResult result = null)
        {
            if (Finished)
                return;
            // 這些人同一刻已經因為易傷要陣亡，不再記一次失誤；陣亡時用這個機制的名稱。
            if (penalty != HitPenalty.Death && victims.Any(Root._doomed.ContainsKey))
            {
                foreach (var slot in victims.Where(slot => Root._doomed.TryGetValue(slot, out var cause) && cause == UnnamedDoom).ToArray())
                    Root._doomed[slot] = error.Description;
                victims = victims.Where(slot => !Root._doomed.ContainsKey(slot)).ToArray();
                if (victims.Count == 0)
                    return;
            }
            Report(error, result);
            Blame(victims);
            if (penalty == HitPenalty.Death)
            {
                Kill(victims, error.Description);
                return;
            }

            var downed = victims.Where(IsAlive).ToArray();
            if (penalty == HitPenalty.DamageDown && HitMarkStacks)
            {
                foreach (var slot in downed)
                    // 到上限時只刷新時間。
                    Scene.Party[slot].AdjustStatusStacks(HitMark.Status, Scene.Party[slot].StatusStacks(new StatusDef(HitMark.Status)) < HitMarkLimit ? 1 : 0, HitMark.Seconds, Boss);
                return;
            }
            var status = penalty == HitPenalty.Bleed ? BleedStatus : HitMark.Status;
            var already = penalty == HitPenalty.RepeatableDamageDown ? Array.Empty<int>()
                : downed.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(status))
                    // 同一刻被兩把電鋸打到只算一次，不是「切傷還在又碰到」。
                    && !(penalty == HitPenalty.Bleed && Now - _bleedAt[slot] < 0.05)).ToArray();
            foreach (var slot in downed.Except(already))
                Scene.Party[slot].SetStatus(status, penalty == HitPenalty.Bleed ? BleedSeconds : HitMark.Seconds, 0, Boss);
            if (penalty == HitPenalty.Bleed)
                foreach (var slot in downed.Except(already))
                    _bleedAt[slot] = Now;
            // 規則 2：身上還有同一種狀態時又被打到，死亡。
            Kill(already, error.Description);
        }

        internal override void ReplayRestoreDeath(int slot)
        {
            if (DeathOnFailure)
                Kill(new[] { slot }, "重播還原");
            else
                base.ReplayRestoreDeath(slot);
        }

        /// <summary>讓指定的隊員陣亡。「失誤致死」關閉時改為中斷模擬。全員陣亡時結束本輪。</summary>
        protected void Kill(IEnumerable<int> slots, string mechanic)
        {
            var targets = slots.Where(IsAlive).Distinct().ToArray();
            if (targets.Length == 0 || Finished)
                return;
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanic, "有人受到致命傷害。", alreadyReported: true);

            foreach (var slot in targets)
            {
                Scene.Party[slot].TakeDamage(Scene.Party[slot].Entity.Hp);
                var isMe = slot == Self && !IsSpectating;
                _host.LogSim($"{Roles[slot]} 陣亡（{mechanic}）。");
                if (isMe)
                    GameChat.SendEcho("【你已陣亡】模擬會繼續進行，可按「停止模擬」結束或重新開始。", playSound: true);
            }

            NoteDowned(targets);
            if (Root._wipeScheduled || AliveSlots.Any())
                return;
            Root._wipeScheduled = true;
            Root.ReportDamage();
            Scheduler.ScheduleAfter(1.5, () => throw new SimMechanicFailedException("全滅", "全員陣亡。"), "全員陣亡，結束模擬");
        }
    }
}
