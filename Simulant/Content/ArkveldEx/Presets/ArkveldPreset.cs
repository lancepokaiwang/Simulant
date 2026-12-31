using Simulant.Content.ArkveldEx.Data;
using Simulant.Content.HeavyweightShared;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Presets
{
    /// <summary>
    /// 繁中服分支：極 護鎖刃龍狩獵戰各預設共用的場地、結晶與重複出現的機制。底層借用登天鬥祭場零式的 HeavyweightPreset。
    /// 時間取自〔FF Logs〕，技能編號與範圍取自〔BossMod〕與〔遊戲資料〕，站位照〔攻略：子言姐姐・ぬけまる G 式〕。
    /// </summary>
    internal abstract partial class ArkveldPreset : HeavyweightPreset<Scene>
    {
        protected const string SourceNote = "時間取自國際服公開戰報，技能範圍取自 BossMod，站位照子言姐姐／ぬけまる G 式。只有國際服（或繁中服更新 7.35 之後）能執行。";

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        public sealed override int TerritoryId => Scene.Territory;
        // 天氣 105 是開場的金色光柱、106 是護龍亂擊後的紅藍天空〔遊戲內逐一播放，和實戰影片比對〕。
        private const byte OpeningWeather = 105, LateWeather = 106;
        private static readonly PhaseData Opening = PhaseData.TerritoryWithWeather(OpeningWeather);
        public override PhaseData Phase => Opening;
        /// <summary>
        /// 場地效果第 0 格的 0x10 是白色發光的場邊，實戰整場都亮著。0x1 是紅色場邊；第 1、3 格是紅霧、第 2 格看不出變化，
        /// 實戰影片裡都沒有出現〔遊戲內逐一播放，和實戰影片比對〕。
        /// </summary>
        public override IReadOnlyList<ushort?> InitialMapEffects { get; } = new ushort?[] { 0x10 };
        /// <summary>回復藥：每人 10 次、補滿血、間隔 3 秒〔遊戲資料：ContentExAction 第 25 列〕〔FF Logs：9 場 237 次〕。</summary>
        public override byte DutyAction => 25;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        protected override Vector2 ArenaCenter => ArkveldArena.Center;
        protected override uint BossNameId => Scene.BossNameId;
        protected static readonly Vector2 Center = ArkveldArena.Center;
        private ArkveldPreset Top => (ArkveldPreset)Root;

        /// <summary>這一輪從哪一段開始。</summary>
        internal abstract ArkveldSection FirstSection { get; }
        protected sealed override double CombatStart => ArkveldSchedule.StartOf(FirstSection);

        protected sealed override void SpawnBoss(Action<SimActor> ready)
        {
            var (position, heading) = BossAt(FirstSection);
            Scene.SpawnBoss(ready, position, heading);
        }

        /// <summary>每一段開始時首領的位置與面向〔FF Logs〕。</summary>
        protected (Vector2 Position, double Heading) BossAt(ArkveldSection section)
        {
            switch (section)
            {
                case ArkveldSection.Opening:
                case ArkveldSection.Siege:
                    // 開怪後首領一直站在 (100, 89.5) 面向南，跳走之前沒有動過〔FF Logs：9 場〕。
                    return (new Vector2(100, 89.5f), 0);
                case ArkveldSection.Rush:
                    return AtEdge(4);
                case ArkveldSection.Chase:
                    return (new Vector2(100, 85), 0);
                case ArkveldSection.Weal:
                case ArkveldSection.Cross:
                    return AtEdge(0);
                case ArkveldSection.LateRush:
                    return AtEdge(CrossData.Site(Rolls.DiagonalCross == true));
                case ArkveldSection.Final:
                    return AtEdge(LateSiegeStart(0));
                default:
                    return (Center, 0);
            }
        }

        protected static (Vector2 Position, double Heading) AtEdge(int site) => (ArkveldArena.Edge(site), ArkveldArena.HeadingOf(ArkveldArena.Edge(site), Center));

        // ── 整場共用的隨機結果 ──
        private ArkveldRolls _rolls;
        protected ArkveldRolls Rolls => Top._rolls ?? (Top._rolls = new ArkveldRolls(Random));
        /// <summary>重新抽。每一輪開始時由最上層呼叫。</summary>
        protected void ResetRolls() => Top._rolls = null;

        /// <summary>最後一次兩色突進的起點；沒有打過那一段時才抽。choice 0 是隨機，1～8 是北起順時針。</summary>
        protected int LateSiegeStart(int choice)
            => (Rolls.LateSiegeStart ?? (Rolls.LateSiegeStart = Fix(choice, Random.Next(8)))).Value;

        // ── 場地 ──
        protected override bool InArena(Vector2 position, float margin) => ArkveldArena.Contains(position, margin);
        // 圓形場地外圈是一直都在的傷害地板，不會掉下去〔遊戲資料：場景檔的 dmfld〕；站上去的傷害與間隔沒有紀錄，用底層的規則〔推論〕。
        protected override bool Falls(Vector2 position) => false;

        /// <summary>
        /// 首領在第一次跳走（22.6 秒）之前一直站在 (100, 89.5)、面向正南，不跟著第一仇恨轉向〔FF Logs：9 場的咆哮與第一次鎖刃敲打〕。
        /// </summary>
        private bool Planted => BattleNow < ArkveldSchedule.Leaps[0].At;

        /// <summary>機制結束，首領恢復跟著第一仇恨；開場還不能動的時候留在原地。</summary>
        protected new void FaceTank(SimActor boss = null)
        {
            if (!Planted)
                base.FaceTank(boss);
        }

        // ── 失誤 ──
        // 被打到給易傷，不給傷害降低〔FF Logs：9 場 0 次傷害降低〕，所以輸出不會變少。
        protected override (ushort Status, float Seconds) HitMark => (ArkveldCombat.Vulnerable, ArkveldCombat.VulnerableSeconds);
        // 規則 5 的例外：戰報裡帶著易傷又被要躲的範圍（過半次數會給易傷的招式）打到 292 下，3 秒內倒下的 53 下，傷害每層多 15%〔FF Logs：9 場〕。
        // 有開「首領攻擊傷害」時照實際傷害決定生死；沒開時沒有血量可以算，照規則 2，帶著易傷再中招就陣亡。
        protected override bool HitMarkStacks => IncomingActive;
        // 被範圍打到是失誤，傷害結算前就要記下，免得被「首領攻擊傷害」的保底留在 1 點血。
        protected override bool BlameBeforeDamage => true;
        protected override int HitMarkLimit => ArkveldCombat.VulnerableStacks;

        protected override bool HasCommentator => false;

        // ── 依輸出扣血與首領傷害 ──
        protected sealed override CombatData Combat => ArkveldCombat.Data;
        protected sealed override DamageCurve BossCurve => ArkveldCombatData.Boss;
        protected sealed override IReadOnlyDictionary<ushort, uint> DamageOverTime => ArkveldCombat.DamageOverTime;
        protected sealed override AfflictionTable Afflictions => ArkveldCombat.Afflictions;

        protected sealed override double DamageTaken(int slot, uint action, double fraction, bool periodic)
        {
            var actor = Scene.Party[slot];
            // 護龍威壓自己的扣血是帶著它量的，不再加。
            if (!periodic && actor.HasStatus(new StatusDef(ArkveldCombat.Pressure)))
                fraction *= 1 + ArkveldCombat.PressureTaken;
            return fraction * (1 + ArkveldCombat.PerVulnerable * actor.StatusStacks(new StatusDef(ArkveldCombat.Vulnerable)));
        }

        protected sealed override void BossDefeated()
        {
            if (Finished)
                return;
            _host.LogSim("首領被擊倒。");
            Boss.StopCasting();
            Boss.SetTargetable(false);
            Boss.TakeDamage(uint.MaxValue);
            Conclude(4);
            ClearLeftovers();
        }

        protected sealed override IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => ArkveldSchedule.Auras;

        // ── 走位 ──
        protected override SimPosition InitialPartyPosition(int slot)
        {
            if (FirstSection == ArkveldSection.Opening)
                return Spot(PullSpots[slot], 0.6f);
            var (position, heading) = BossAt(FirstSection);
            return Spot(Around(position, heading, slot), 0.8f);
        }

        // 開怪前在首領南邊〔自訂〕。
        private static readonly Vector2[] PullSpots =
        {
            new Vector2(100, 108), new Vector2(102.5f, 109.5f), new Vector2(97, 113), new Vector2(103, 113),
            new Vector2(97.5f, 110), new Vector2(105, 111), new Vector2(94.5f, 112), new Vector2(107, 113.5f)
        };

        // 平常圍著首領的位置：方向（0 是首領正前方，正的是牠的左手邊）與距離〔自訂〕。首領的目標圈半徑 7.8 公尺〔BossMod〕。
        private static readonly (float Degrees, float Distance)[] Around0 = { (0, 7), (70, 7), (-25, 10), (25, 10), (-70, 7), (50, 8), (-45, 11), (45, 11.5f) };

        protected static Vector2 Around(Vector2 boss, double heading, int slot)
        {
            var (degrees, distance) = Around0[slot];
            var spot = boss + ArkveldArena.Toward(heading + degrees * Math.PI / 180, distance);
            var offset = spot - Center;
            return offset.Length() > ArkveldArena.Radius - 2.5f ? Center + offset * ((ArkveldArena.Radius - 2.5f) / offset.Length()) : spot;
        }

        /// <summary>照算好的步驟走。zero 是這個機制的零點，到了就停在那裡等下一步。</summary>
        /// <param name="strikes">看到黃圈放錯地方而改站位時，還要避開的範圍；時間以 zero 為零點。</param>
        /// <param name="keepLast">最後一步一定要到（踩塔），不改站位。</param>
        protected void AddRoute(SimTimeline timeline, double zero, Func<int, IReadOnlyList<Step>> route, double release, string name,
            IReadOnlyList<Strike> strikes = null, bool keepLast = false)
        {
            var steps = new IReadOnlyList<Step>[8];
            for (var slot = 0; slot < 8; slot++)
            {
                steps[slot] = route(slot);
                if (steps[slot] == null)
                {
                    _host.LogWarning($"{name}：第 {slot + 1} 個位置找不到安全的路線，留在原地。");
                    steps[slot] = Array.Empty<Step>();
                }
            }
            foreach (var group in Enumerable.Range(0, 8).SelectMany(slot => steps[slot].Select((step, index) => (slot, index, step)))
                .GroupBy(item => Math.Round(item.step.Leave, 2)).OrderBy(group => group.Key))
            {
                var items = group.ToArray();
                timeline.At(Math.Max(0, zero + group.Key), () =>
                {
                    foreach (var (slot, index, step) in items)
                    {
                        var last = index + 1 >= steps[slot].Count;
                        var next = last ? release : steps[slot][index + 1].Leave;
                        Walk(slot, ++_walk[slot], step.Spot, zero + step.Leave, zero + step.Arrive, zero + next, zero, strikes, last && keepLast);
                    }
                }, name + "走位");
            }
        }

        // 地上還沒爆的黃圈：圓心、半徑、爆炸的時間。
        private readonly List<(Vector2 Center, float Radius, double At)> _puddles = new List<(Vector2, float, double)>();

        /// <summary>對每個人腳下放黃圈，並記住位置，讓隊友繞開放錯地方的圈。</summary>
        protected void DropPuddles(SimTimeline timeline, uint action, double cast, double seconds, float radius)
        {
            AddPuddles(timeline, "黃圈", action, cast, seconds, radius, () => AliveSlots);
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                _puddles.RemoveAll(puddle => puddle.At < Now);
                _puddles.AddRange(AliveSlots.Select(slot => (Scene.Party[slot].JudgementPosition, radius, Now + seconds)));
            }, "記住黃圈的位置");
        }

        private const float Pace = 7.5f;
        // 每個人目前走到第幾步；等黃圈爆的人醒來時，已經換下一步就不走了。
        private readonly int[] _walk = new int[8];

        /// <summary>
        /// 走到下一步的位置。照著打時直接走；有人把黃圈放在別人要經過或要停的地方時，
        /// 其他人看得到圈，不該照原路走進去：換一個安全的位置，或先等那一圈爆完再走。
        /// </summary>
        /// <param name="exact">一定要到這個位置（踩塔），只能等，不能換地方。</param>
        private void Walk(int slot, int token, Vector2 wanted, double leave, double arrive, double until, double zero, IReadOnlyList<Strike> strikes, bool exact)
        {
            if (Finished || !IsAlive(slot) || _walk[slot] != token)
                return;
            var goal = exact ? wanted : Evade(slot, wanted, until, zero, strikes);
            var from = (Vector2)Scene.Party[slot].Pos;
            var blocked = _puddles.Where(puddle => puddle.At > Now && Crossed(puddle, from, goal)).OrderBy(puddle => puddle.At).Take(1).ToArray();
            if (blocked.Length > 0 && blocked[0].At + 0.06 < until)
            {
                var at = blocked[0].At + 0.06;
                var hold = Safest(slot, from, at, zero, strikes);
                if (hold is Vector2 spot && at + Vector2.Distance(spot, goal) / Pace <= (exact ? arrive + 0.5 : until))
                {
                    Move(slot, Spot(spot, 0), (Now, blocked[0].At - 0.3), at, urgent: true);
                    ScheduleAtOrNow(at, () => Walk(slot, token, wanted, at, Math.Max(arrive, at + 0.3), until, zero, strikes, exact), "等黃圈爆完再走");
                    return;
                }
            }
            Move(slot, Spot(goal, 0.25f), (leave, arrive), until, urgent: true);
        }

        /// <summary>現在出發的話，黃圈爆的那一刻人是不是在圈裡；趕路的速度快慢都算。</summary>
        private bool Crossed((Vector2 Center, float Radius, double At) puddle, Vector2 from, Vector2 goal)
        {
            var length = Vector2.Distance(from, goal);
            return new[] { 6.4f, 7.8f }.Any(speed =>
            {
                var walked = (float)(puddle.At - Now) * speed;
                return Vector2.Distance(puddle.Center, walked >= length ? goal : from + (goal - from) * (walked / length)) < puddle.Radius + 0.2f;
            });
        }

        /// <summary>停到 until、之後才離開的話，會不會被這個圈炸到。下一步常常要穿過同一個圈，離開後 0.6 秒內才爆的也算。</summary>
        private bool Caught((Vector2 Center, float Radius, double At) puddle, Vector2 spot, double until, float margin)
            => Vector2.Distance(puddle.Center, spot) < puddle.Radius + margin && puddle.At > Now && puddle.At < until + 0.6;

        /// <summary>預定要站的地方在停留期間會被黃圈炸到時，改站最近的安全位置。</summary>
        private Vector2 Evade(int slot, Vector2 wanted, double until, double zero, IReadOnlyList<Strike> strikes)
        {
            if (!_puddles.Any(puddle => Caught(puddle, wanted, until, 0.3f)))
                return wanted;
            return Nearest(slot, wanted, until, zero, strikes) ?? wanted;
        }

        /// <summary>等到 until 時最近的安全位置；原地安全就留在原地。</summary>
        private Vector2? Safest(int slot, Vector2 from, double until, double zero, IReadOnlyList<Strike> strikes)
            => !_puddles.Any(puddle => Caught(puddle, from, until, 0.3f)) && !Hits(strikes, zero, until).Any(strike => strike.Hits(from, 0.3f)) ? from : Nearest(slot, from, until, zero, strikes);

        private Strike[] Hits(IReadOnlyList<Strike> strikes, double zero, double until)
            => (strikes ?? Array.Empty<Strike>()).Where(strike => zero + strike.At > Now && zero + strike.At < until + 0.3).ToArray();

        private Vector2? Nearest(int slot, Vector2 wanted, double until, double zero, IReadOnlyList<Strike> strikes)
        {
            var from = (Vector2)Scene.Party[slot].Pos;
            var live = _puddles.Where(puddle => puddle.At > Now).ToArray();
            var reach = (float)Math.Max(0, live.Select(puddle => puddle.At).DefaultIfEmpty(until).Min() - Now - 0.3) * Pace;
            var hits = Hits(strikes, zero, until);
            for (var margin = 0.9f; margin > 0.2f; margin -= 0.3f)
            {
                var spots = Enumerable.Range(-19, 39).SelectMany(x => Enumerable.Range(-19, 39).Select(y => Center + new Vector2(x, y)))
                    .Where(spot => ArkveldArena.Contains(spot, 1.3f) && Vector2.Distance(spot, from) <= reach
                        && !live.Any(puddle => Caught(puddle, spot, until, margin)) && !hits.Any(strike => strike.Hits(spot, margin)))
                    .OrderBy(spot => Vector2.Distance(spot, wanted)).Take(1).ToArray();
                if (spots.Length > 0)
                    return spots[0];
            }
            return null;
        }

        // ── 範圍 ──
        protected static ActionDef Define(Strike strike)
        {
            switch (strike.Shape)
            {
                case StrikeShape.Circle:
                    return Define(strike.Action, ActionArea.Circle(strike.Size));
                case StrikeShape.Ring:
                    return Define(strike.Action, ActionArea.Donut(strike.Width, strike.Size));
                case StrikeShape.Rect:
                    return Define(strike.Action, ActionArea.Rectangle(strike.Size, strike.Width));
                default:
                    return Define(strike.Action, ActionArea.Cone(strike.Size, strike.Width));
            }
        }

        /// <summary>
        /// 播放並判定一串範圍，zero 是它們的零點（這一段的秒數）。同一刻打到的人只罰一次。
        /// touch 是碰到結晶後多久引爆，null 代表不會引爆結晶。
        /// </summary>
        protected void Play(double zero, IEnumerable<Strike> strikes, double? touch = null)
        {
            var casters = new Dictionary<Strike, SimActor>();
            var list = strikes.ToArray();
            foreach (var group in list.Where(strike => !strike.Instant).GroupBy(strike => Math.Round(strike.Cast, 2)))
            {
                var items = group.ToArray();
                ScheduleAtOrNow(zero + items[0].Cast, () =>
                {
                    if (Finished)
                        return;
                    foreach (var strike in items)
                    {
                        var caster = casters[strike] = Helper(strike.Origin, strike.Heading);
                        caster.BeginCastUntargeted(Define(strike), new Vector3(strike.Origin, 0), (float)strike.Heading, strike.OmenDelay);
                    }
                }, items[0].Name + "讀條");
            }
            foreach (var group in list.GroupBy(strike => Math.Round(strike.At, 2)))
            {
                var items = group.ToArray();
                ScheduleAtOrNow(zero + items[0].At, () =>
                {
                    if (Finished)
                        return;
                    var struck = new HashSet<int>();
                    var name = items[0].Name;
                    foreach (var strike in items)
                    {
                        var hit = Hit(strike, casters.TryGetValue(strike, out var caster) ? caster : Helper(strike.Origin, strike.Heading));
                        if (hit.Length > 0 && struck.Count == 0)
                            name = strike.Name;
                        struck.UnionWith(hit);
                        if (touch is double delay)
                            TouchCrystals(strike, delay);
                    }
                    PunishStruck(name, struck);
                }, items[0].Name + "判定");
            }
        }

        /// <summary>打一下，傳回被打到的人。</summary>
        protected int[] Hit(Strike strike, SimActor caster)
        {
            var hit = Struck(position => strike.Hits(position));
            Blame(hit);
            caster.ExecuteUntargeted(Define(strike), (float)strike.Heading, hits: Actors(hit));
            return hit;
        }

        /// <summary>對全隊的招式：首領讀條，讀完全員受傷，然後恢復跟著第一仇恨。</summary>
        protected void AddRoar(SimTimeline timeline, double cast, uint action, bool follow = true)
        {
            timeline.At(cast, () =>
            {
                if (Finished || Boss.Entity.Hp == 0)
                    return;
                Boss.BeginCast(Plain(action));
            }, "咆哮讀條");
            timeline.At(cast + ArkveldSchedule.RoarHit, () =>
            {
                if (Finished || Boss.Entity.Hp == 0)
                    return;
                Boss.Execute(Plain(action), hits: AliveParty);
                if (follow)
                    FaceTank();
            }, "咆哮");
        }

        protected void BossCast(uint action)
        {
            if (!Finished && Boss.Entity.Hp != 0)
                Boss.Cast(Silent(action));
        }

        /// <summary>首領停在現在的位置與面向，機制依這個方向判定。</summary>
        protected (Vector2 Position, double Heading) PinBoss()
        {
            var at = ((Vector2)Boss.Pos, (double)Boss.Heading);
            PlaceBoss(at.Item1, at.Item2);
            return at;
        }

        protected void Leap(int site)
        {
            if (site < 0)
                Jump(Boss, 43827, Center, 0, FollowMode);
            else
                Jump(Boss, 45175, ArkveldArena.Edge(site), AtEdge(site).Heading);
        }

        /// <summary>全隊受傷的招式。</summary>
        protected void RaidHit(uint action)
        {
            if (!Finished && Boss.Entity.Hp != 0)
                Raidwide(action);
        }

        /// <summary>前面的段落沒有執行時，補上這一段開始時首領的位置、天空與護龍威壓。</summary>
        protected void PrepareStage(ArkveldSection section)
        {
            SetOpeningEnmity();
            var (position, heading) = BossAt(section);
            Teleport(Boss, position, heading);
            PlaceBoss(position, heading);
            if (section == ArkveldSection.Rush)
                FaceTank();
            if (!ArkveldSchedule.IsLate(section))
                return;
            LateSky();
            AddPressure();
        }

        /// <summary>全員身上的護龍威壓。</summary>
        protected void AddPressure()
        {
            foreach (var slot in AliveSlots)
                Scene.Party[slot].SetStatus(ArkveldCombat.Pressure, 9999, 0, Boss);
        }

        /// <summary>護龍亂擊後的天空。</summary>
        protected void LateSky() => ChangeSky(LateWeather);

        // ── 結晶 ──
        private sealed class Crystal
        {
            internal SimActor Actor;
            internal bool Big, Shown, Lit;
            internal Vector2 Position;
        }

        private readonly Crystal[] _crystals = new Crystal[6];
        protected virtual bool NeedsCrystals => FirstSection <= ArkveldSection.SideWave;
        /// <summary>現身動作 show/mon_sp001：碎片聚成結晶，約 0.7 秒〔遊戲資料〕，和實戰影片相同。</summary>
        private const uint CrystalShow = 0x11D1;
        /// <summary>塔爆開後多久才長出結晶〔實戰影片量測，誤差 0.2 秒〕。</summary>
        private const double CrystalDelay = 1.4;

        protected sealed override void PrepareAdditionalActors(Action ready)
        {
            if (!NeedsCrystals)
            {
                ready();
                return;
            }
            var done = SimScene.WhenAllActorsReady(_crystals.Length, ready);
            for (var i = 0; i < _crystals.Length; i++)
            {
                var crystal = _crystals[i] = new Crystal { Big = i >= 4 };
                Scene.SpawnCrystal(crystal.Big, actor =>
                {
                    crystal.Actor = actor;
                    actor.Conceal();
                    done();
                });
            }
        }

        /// <summary>塔判定後，每座塔的位置留下一顆結晶。小塔四顆、大塔兩顆，順序和 TowerData 相同。</summary>
        protected void ShowCrystals(int pattern)
        {
            var towers = TowerData.Towers(pattern);
            for (var i = 0; i < towers.Length; i++)
            {
                var crystal = Top._crystals[i];
                if (Finished || crystal?.Actor?.IsActive != true)
                    continue;
                crystal.Position = towers[i].Position;
                crystal.Shown = true;
                crystal.Lit = false;
                Teleport(crystal.Actor, crystal.Position);
                ScheduleAtOrNow(Now + CrystalDelay, () =>
                {
                    if (!Finished && crystal.Shown)
                        Emerge(crystal.Actor, CrystalShow, () => crystal.Shown);
                }, "結晶出現");
            }
        }

        /// <summary>範圍碰到結晶就引爆〔FF Logs〕。</summary>
        protected void TouchCrystals(Strike strike, double delay)
        {
            foreach (var crystal in Top._crystals)
                if (crystal != null && crystal.Shown && !crystal.Lit && strike.Hits(crystal.Position, CrystalData.Touch))
                    Ignite(crystal, delay);
        }

        private void Ignite(Crystal crystal, double delay)
        {
            crystal.Lit = true;
            var start = Now + delay;
            SimActor caster = null;
            var radius = CrystalData.Radius(crystal.Big);
            var action = Define(CrystalData.Action(crystal.Big), ActionArea.Circle(radius));
            ScheduleAtOrNow(start, () =>
            {
                if (Finished)
                    return;
                crystal.Actor.BeginCast(Silent(CrystalData.Visual(crystal.Big)));
                caster = Helper(crystal.Position);
                caster.BeginCastUntargeted(action, new Vector3(crystal.Position, 0), 0);
            }, "結晶引爆讀條");
            ScheduleAtOrNow(start + CrystalData.VisualSeconds, () =>
            {
                if (!Finished)
                    crystal.Actor.Execute(Silent(CrystalData.Visual(crystal.Big)), hits: Array.Empty<SimActor>());
            }, "結晶碎裂");
            ScheduleAtOrNow(start + CrystalData.Boom, () =>
            {
                if (Finished || caster == null)
                    return;
                Blame(Struck(position => Vector2.Distance(position, crystal.Position) <= radius));
                PunishStruck(CrystalData.Name, Burst(CrystalData.Action(crystal.Big), crystal.Position, radius, caster));
                crystal.Shown = false;
                foreach (var other in Top._crystals)
                    if (other != null && other.Shown && !other.Lit && Vector2.Distance(crystal.Position, other.Position) <= radius + CrystalData.Touch)
                        Ignite(other, CrystalData.ChainDelay);
            }, "結晶爆炸");
            // 碎裂動作播完才收走，下一輪再用。
            ScheduleAtOrNow(start + CrystalData.Boom + 1.5, () =>
            {
                if (crystal.Actor.IsActive && !crystal.Shown)
                    crystal.Actor.Conceal();
            }, "收走結晶");
        }

        /// <summary>這一輪沒有被引爆的結晶收掉。</summary>
        protected void ClearCrystals()
        {
            foreach (var crystal in Top._crystals)
                if (crystal != null && crystal.Shown && !crystal.Lit)
                {
                    crystal.Shown = false;
                    var actor = crystal.Actor;
                    FadeAway(actor, () =>
                    {
                        if (!crystal.Shown)
                            actor.Conceal();
                    });
                }
        }
    }
}
