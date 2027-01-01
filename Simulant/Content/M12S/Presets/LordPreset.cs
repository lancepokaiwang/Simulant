using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>
    /// 繁中服分支：第四層本體（林德布魯姆）各預設共用的場地、臺詞、普攻、全體攻擊與雙重飛踢。
    /// 時間與站位來源見 LordSchedule 與 LordData。
    /// </summary>
    internal abstract partial class LordPreset : HeavyweightPreset<LordScene>
    {
        protected const string SourceNote = "時間與分身位置取自國際服擊殺紀錄，技能範圍取自 BossMod，站位照 MMW 攻略。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override LordScene CreateScene(SimEntityManager entities) => new LordScene(_host, entities);
        public sealed override int TerritoryId => Simulant.Content.M12S.Scene.Territory;
        public override WaymarkLayout Waymarks => LordScene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => LordData.Center;
        protected override Vector2? PullPosition => new Vector2(100, 92);
        protected override (double From, double To)[] RootedWindows => LordSchedule.Rooted;
        protected sealed override IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => LordSchedule.Auras;
        protected override uint BossNameId => LordScene.BossNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnBoss(ready, PullStart);
        // 本體光分身就有 59 個角色，40 個會超過遊戲的上限。整場用量最密時，16 個輪一圈也要 10 秒以上〔離線量測〕。
        protected sealed override int HelperTotal => 16;
        protected sealed override void PrepareAdditionalActors(Action ready) => Scene.SpawnAdditional(SimScene.WhenAllActorsReady(LordScene.AdditionalActors, ready));
        protected override SimPosition InitialPartyPosition(int slot) => Spot(slot == 0 ? new Vector2(100, 94) : new Vector2(100 + (slot % 4 - 1.5f) * 2, slot < 4 ? 104 : 107), 0.6f);

        private LordPreset Top => (LordPreset)Root;

        // ── 場地 ──
        private LordArena _arena;

        // 場邊是紫色電網，碰到的後果沒有資料；摔出場外或平台之間的空隙當作陣亡〔攻略〕〔推論〕。
        protected override bool InArena(Vector2 position, float margin) => LordData.Contains(Top._arena, position, margin);

        /// <summary>地圖效果的編號取自場地檔案的動畫名稱，播放的時機是〔推論〕；平台的兩個狀態取自〔BossMod〕。</summary>
        protected void Effect(int index, ushort play, ushort save)
        {
            if (Finished)
                return;
            MarkArenaChanged();
            Scene.PlayMapEffect((uint)index, play, save);
        }

        private void ShowLordStage()
        {
            // 直接呈現本體的樣子，不播轉場。
            Effect(0x00, 0x4000, 0x4000);
            Effect(0x01, 0x1, 0x1);
            // 地面要另外換成第二階段的（bg2_ch_2nd），否則停在門神的狀態。
            Effect(0x21, 0x1, 0x1);
            // 圓場外圈的紫色電網。
            Effect(0x20, 0x1, 0x1);
            SetBgm(LordBgm);
            ChangeSky(LordWeather, 0);
            // 天空會隨艾歐澤亞時間變色，〔實戰影片〕全程是同一個樣子，所以固定在正午〔推論〕。
            FreezeTime(StageTime);
        }

        // 門神是 20241（BGM_EX5_Raid_27）；20242（Raid_28）是同一組曲子裡唯一沒有指定給副本的一首，用在本體是〔推論〕。
        internal const ushort LordBgm = 20242;
        // 天氣編號取自這張地圖的環境檔案〔遊戲資料〕，和〔實戰影片〕的天空顏色相符：門神是 2。
        internal const byte LordWeather = 105;
        private const byte GreenWeather = 106, BlueWeather = 107;
        internal const long StageTime = 12 * 3600;

        /// <summary>四運的綠色世界：看得到偽人與八個分身。</summary>
        protected void EnterDream() => EnterDream(false);

        private void EnterDream(bool instant)
        {
            Effect(0x01, instant ? (ushort)0x10 : (ushort)0x8, 0x10);
            SetWorld(LordWorld.Green);
        }

        protected void LeaveDream()
        {
            Effect(0x01, 0x1000, 0x1);
            SetWorld(LordWorld.Any);
        }

        // ── 四運的兩個世界 ──
        /// <summary>分身屬於哪個世界。藍色世界看得到存刀的分身與塔，綠色世界看得到偽人與接線的分身〔攻略〕。</summary>
        protected enum LordWorld { Any, Green, Blue }

        private LordWorld _world;
        private readonly Dictionary<SimActor, LordWorld> _present = new Dictionary<SimActor, LordWorld>();
        private readonly Dictionary<SimActor, uint> _pendingPose = new Dictionary<SimActor, uint>();
        private readonly HashSet<SimActor> _faded = new HashSet<SimActor>();
        // 每次出現加一，排好的隱藏只在中間沒有再出現時才生效。
        private readonly Dictionary<SimActor, int> _turns = new Dictionary<SimActor, int>();
        private int _nextSnake;

        // 正在播離場動畫、等著藏起來的分身；再次出現時移除。
        private readonly HashSet<SimActor> _leaving = new HashSet<SimActor>();
        // 剛分裂出來的分身到這個時間（開怪後的秒數）為止都看不見。
        private readonly Dictionary<SimActor, double> _unseenUntil = new Dictionary<SimActor, double>();

        private int Turn(SimActor actor)
        {
            Top._leaving.Remove(actor);
            Top._unseenUntil.Remove(actor);
            Top._turns.TryGetValue(actor, out var turn);
            return Top._turns[actor] = turn + 1;
        }

        /// <summary>之後檢查這個分身有沒有再次出現。</summary>
        private Func<bool> Current(SimActor actor)
        {
            Top._turns.TryGetValue(actor, out var turn);
            return () => Top._turns.TryGetValue(actor, out var current) && current == turn;
        }

        private void SetWorld(LordWorld world)
        {
            if (Finished)
                return;
            Top._world = world;
            ChangeSky(world == LordWorld.Green ? GreenWeather : world == LordWorld.Blue ? BlueWeather : LordWeather, 1);
            foreach (var item in Top._present.ToArray())
                if (Seen(item.Value))
                {
                    if (Top._pendingPose.TryGetValue(item.Key, out var pose))
                    {
                        Top._pendingPose.Remove(item.Key);
                        Emerge(item.Key, pose, Current(item.Key));
                    }
                    else if (item.Key.StayHidden)
                        item.Key.EnableDraw();
                }
                else
                    item.Key.Conceal();
        }

        protected bool Seen(LordWorld world) => world == LordWorld.Any || world == Top._world;

        /// <summary>
        /// 讓分身出現，<paramref name="timeline"/> 是出現的動畫。
        /// 先在場外載入模型，放進場的同時播動畫，不會先露出站著的樣子。
        /// </summary>
        protected void Show(SimActor actor, Vector2 position, double heading, uint timeline = 0, LordWorld world = LordWorld.Any)
        {
            if (Finished)
                return;
            Turn(actor);
            // 先隱藏，再移動與還原透明度，避免在目前世界短暫露出。
            if (!Seen(world))
                actor.Conceal();
            Top._pendingPose.Remove(actor);
            Teleport(actor, position, heading);
            Top._present[actor] = world;
            if (Top._faded.Remove(actor))
                actor.FadeIn();
            if (!Seen(world))
            {
                // 切到所屬世界時才播第一次站姿，後續切換不重播。
                if (timeline != 0)
                    Top._pendingPose[actor] = timeline;
                return;
            }
            if (timeline != 0)
                Emerge(actor, timeline, Current(actor));
            else
                actor.EnableDraw();
        }

        /// <summary>先把分身在場外載入好。之後用 <see cref="Perform"/> 出招時才放進場。</summary>
        protected void Prepare(SimActor actor, Vector2 position, double heading, LordWorld world = LordWorld.Any)
        {
            if (Finished)
                return;
            Turn(actor);
            actor.Conceal();
            Top._pendingPose.Remove(actor);
            Teleport(actor, position, heading);
            if (Top._faded.Remove(actor))
                actor.FadeIn();
            Top._present[actor] = world;
            if (Seen(world))
                actor.Preload();
        }

        /// <summary>招式的動畫自帶出現與離場〔遊戲資料〕：放進場的同時出招，<paramref name="seconds"/> 秒後動畫播完就藏起來。</summary>
        protected void Perform(SimActor actor, uint action, double seconds)
        {
            if (Finished)
                return;
            Enter(actor, seconds);
            Gesture(actor, action);
        }

        /// <summary>把 <see cref="Prepare"/> 過的分身放進場，<paramref name="seconds"/> 秒後藏起來。</summary>
        protected void Enter(SimActor actor, double seconds)
        {
            if (Top._present.TryGetValue(actor, out var world) && Seen(world))
                actor.EnableDraw();
            Stow(actor, seconds);
        }

        /// <summary>播離場的動畫，播完藏起來。這些動畫自己會讓模型消失，不要再加淡出：淡出過的透明度不會自己還原。</summary>
        protected void Leave(uint timeline, double seconds, params SimActor[] actors)
        {
            foreach (var actor in actors.Where(actor => actor.IsActive && Top._present.ContainsKey(actor)))
            {
                if (!actor.StayHidden)
                    actor.PlayTimeline(timeline);
                Stow(actor, seconds);
            }
        }

        /// <summary><paramref name="seconds"/> 秒後藏起來，中間又出現的不藏。</summary>
        protected void Stow(SimActor actor, double seconds)
        {
            // 不能用 Turn：還在等模型載入的出現會被當成過期。
            Top._turns.TryGetValue(actor, out var turn);
            Top._leaving.Add(actor);
            Scheduler.ScheduleAfter(seconds, () =>
            {
                Top._turns.TryGetValue(actor, out var current);
                if (!actor.IsActive || current != turn)
                    return;
                Top._leaving.Remove(actor);
                Top._present.Remove(actor);
                Top._pendingPose.Remove(actor);
                actor.Conceal();
            }, "離場動畫播完後藏起來");
        }

        /// <summary>淡出後藏起來，之後還會再用，所以不收走。沒有離場動畫的物件才用這個。</summary>
        protected void Hide(params SimActor[] actors)
        {
            foreach (var actor in actors.Where(actor => actor.IsActive && Top._present.ContainsKey(actor)))
            {
                Turn(actor);
                Top._present.Remove(actor);
                Top._pendingPose.Remove(actor);
                Top._faded.Add(actor);
                actor.FadeOut();
                Scheduler.ScheduleAfter(SimActor.FadeSeconds + 0.1, () =>
                {
                    if (actor.IsActive && Top._faded.Contains(actor))
                        actor.Conceal();
                }, "淡出後藏起來");
            }
        }

        protected void SetPlatforms(bool platforms)
        {
            if (Finished || Top._arena == LordArena.Platforms == platforms)
                return;
            Top._arena = platforms ? LordArena.Platforms : LordArena.Circle;
            // 分裂過一次之後，再變成平台用另一個動畫〔BossMod〕。
            if (platforms)
                Effect(0x21, Top._split ? (ushort)0x200 : (ushort)0x80, 0x40);
            else
                Effect(0x21, 0x100, 0x1);
            // 平台沒有外圈的電網〔實戰影片〕。
            Effect(0x20, platforms ? (ushort)0x8 : (ushort)0x2, platforms ? (ushort)0x4 : (ushort)0x1);
            Top._split |= platforms;
        }

        private bool _split;

        /// <summary>第 <paramref name="index"/> 次心象投影：偶數次切到藍色世界，奇數次切回綠色世界。第五次起藍色世界是兩個平台。</summary>
        protected void AddVision(SimTimeline timeline, int index, Action switched = null)
        {
            var cast = T(LordSchedule.Vision[index]);
            var toBlue = index % 2 == 0;
            timeline.At(cast, () =>
            {
                BossCast(48098);
                Effect(0x01, toBlue ? (ushort)0x20 : (ushort)0x200, toBlue ? (ushort)0x40 : (ushort)0x400);
                if (index >= 4 && toBlue)
                    Effect(0x21, 0x20, 0x10);
            }, $"心象投影 {index + 1} 讀條");
            timeline.At(cast + LordSchedule.VisionSwitch, () =>
            {
                Effect(0x01, toBlue ? (ushort)0x80 : (ushort)0x800, toBlue ? (ushort)0x100 : (ushort)0x10);
                SetWorld(toBlue ? LordWorld.Blue : LordWorld.Green);
                if (index >= 3)
                    SetPlatforms(toBlue);
                if (!Finished)
                    switched?.Invoke();
            }, toBlue ? "切到藍色世界" : "切到綠色世界");
        }

        // ── 依輸出扣血與首領傷害 ──
        protected sealed override CombatData Combat => LordCombat.Data;
        protected sealed override DamageCurve BossCurve => LordCombatData.Boss;

        // 塔底的藍色光圈，與地板換成平台前的預兆（0x21 的 0x10）。其他是場地與背景，不動。
        protected sealed override (ushort Play, ushort Save)? MarkOff(uint slot, ushort state)
            => slot == 0x21 && state == 0x10 ? ((ushort)0x1, (ushort)0x1) : slot >= 0x22 && slot <= 0x29 ? ((ushort)0x8, (ushort)0x4) : ((ushort, ushort)?)null;

        protected sealed override void BossDefeated()
        {
            if (Finished)
                return;
            DefeatBoss();
            Conclude(VanishSeconds);
            // 站在場上的分身變紅融化，和狂暴讀條中擊倒時一樣；其他時候擊倒也用同一個動作〔推論〕。
            var now = BattleNow;
            var shown = Top._present.Keys.Where(actor => actor.IsActive && !actor.StayHidden).ToArray();
            // 已經在播離場動畫或淡出的照原本的播完，不重播。分裂用的模型離場動畫很長，直接淡出。
            var leaving = shown.Where(Top._leaving.Contains).Except(Scene.Splits)
                .Concat(Top._faded.Where(actor => actor.IsActive && !actor.StayHidden)).ToArray();
            // 剛分裂出來、還看不見的分身直接藏起來，換動作會讓它現形。
            var unseen = shown.Where(actor => Top._unseenUntil.TryGetValue(actor, out var until) && now < until).ToArray();
            var melting = Scene.Clones.Intersect(shown).Except(leaving).Except(unseen).ToArray();
            foreach (var actor in Top._present.Keys.Except(leaving).ToArray())
                Turn(actor);
            // 要在融化之前停。讀條顯示結束後還有 0.3 秒才結算，所以不看有沒有在讀條，一律停掉。
            foreach (var clone in melting)
                clone.StopCasting();
            Leave(CloneMelt, 3, melting);
            foreach (var actor in unseen)
                actor.Conceal();
            HideTowers();
            Top._pendingPose.Clear();
            Top._present.Clear();
            ClearLeftovers(leaving.Concat(melting).ToArray());
        }

        /// <summary>倒下後幾秒算結束；加上清場前的 3 秒，最長的離場動畫（4.2 秒）播得完〔自訂〕。</summary>
        private const double VanishSeconds = 1.5;

        protected void DefeatBoss()
        {
            _host.LogSim("本體被擊倒。");
            Boss.StopCasting();
            Boss.StopMoving();
            Boss.SetTargetable(false);
            Boss.TakeDamage(uint.MaxValue);
        }

        // ── 段落 ──
        private LordBranches _branches;
        /// <summary>這一輪的隨機結果，整個流程共用一份。</summary>
        protected LordBranches Rolled => Top._branches;
        internal abstract LordSection Section { get; }
        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - LordSchedule.StartOf(Section);
        protected override double CombatStart => LordSchedule.StartOf(Section);
        protected abstract void Build(SimTimeline timeline);

        protected override void PrepareExercise()
        {
            if (!Embedded)
                StartOver();
            for (var i = 0; i < Rolled.SobatTurn.Length; i++)
                if (LordSchedule.Sobat[i] >= CombatStart && LordSchedule.Sobat[i] < LordSchedule.EndOf(Section))
                    Rolled.SobatTurn[i] = Fix(SobatSide, Rolled.SobatTurn[i]);
            Top.ArrangeDream();
        }

        private void StartOver()
        {
            _branches = LordBranches.Roll(Random);
            _arena = LordArena.Circle;
            _split = false;
            _rings = false;
            _world = LordWorld.Any;
            _present.Clear();
            _pendingPose.Clear();
            _faded.Clear();
            _turns.Clear();
            _nextSnake = 0;
        }

        /// <summary>單獨練習後半、或重播從中間接續時，前半的結果照打法。改了四運的隨機結果之後要再叫一次。</summary>
        internal void ArrangeDream()
        {
            _dream = Enumerable.Range(0, 8).Select(direction => new List<LordLine> { LordData.TakesSlam(direction) ? LordLine.Slam : LordLine.Burst }).ToArray();
            _eight = new int[8];
            for (var direction = 0; direction < 8; direction++)
                _eight[LordData.EightSource(direction, _branches.CardinalSlam)] = Array.IndexOf(_branches.DreamDouble, direction);
            _lit = Enumerable.Range(0, 8).Select(slot => LordData.IsSupport(slot) == _branches.LightSupport).ToArray();
        }

        protected override void SchedulePrelude()
        {
            ShowLordStage();
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => StartSection(CombatStart), "準備首領與場地");
        }

        /// <summary>補上開怪後 <paramref name="at"/> 秒時首領、場地與分身的狀態。</summary>
        protected void StartSection(double at)
        {
            if (!Root.FromPull)
                PlaceBoss(LordData.Center, Math.PI);
            SetOpeningEnmity();
            // SchedulePrelude 已切到本體場地。倒數與重播接續都不要再播一次轉場。
            double dreamFrom = LordSchedule.Dream[0] + LordSchedule.RaidDelay, dreamTo = LordSchedule.Dream[1] + LordSchedule.RaidDelay;
            if (at < dreamFrom || at >= dreamTo)
                return;
            EnterDream(true);
            var switched = LordSchedule.Vision.Count(cast => cast + LordSchedule.VisionSwitch <= at);
            if (switched % 2 == 1)
            {
                Effect(0x01, 0x100, 0x100);
                SetWorld(LordWorld.Blue);
            }
            // 四運後半單獨開始時已經分裂過一次，下一次須用再次分裂的動畫。
            Top._split = at >= LordSchedule.Vision[3] + LordSchedule.VisionSwitch;
            SetPlatforms(LordSchedule.PlatformsVisible(at));
            for (var slot = 0; slot < 8; slot++)
                if (at >= LordSchedule.DreamDoublesEnd)
                    ShowDouble(slot, Rolled.DreamDouble[slot], LordWorld.Green);
            if (at >= LordSchedule.CuttersAppear)
                ShowCutters();
            if (at >= LordSchedule.EightAppear + 3 && at < LordSchedule.Beats[3] + 1.6)
                for (var source = 0; source < 8; source++)
                    ShowEight(source);
            if (LordSchedule.TowersVisible(at))
                ShowTowers(at >= LordSchedule.MeteorsLower);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            double from = LordSchedule.StartOf(Section), to = LordSchedule.EndOf(Section);
            bool Mine(double at) => at >= from && at < to;
            foreach (var (at, row) in LordSchedule.Dialogue.Where(line => Mine(line.At)))
                timeline.At(T(at), () => Say(row), "臺詞");
            foreach (var at in LordSchedule.Autos.Where(Mine))
                timeline.At(T(at), () =>
                {
                    if (Finished || Boss.Entity.Hp == 0)
                        return;
                    foreach (var slot in EnmityOrder().Take(1))
                        Touched(slot);
                    AutoAttack(46367);
                }, "普攻");
            foreach (var at in LordSchedule.Aflame.Where(Mine))
                AddRaidwide(timeline, "境中奇焰", 46376, T(at), T(at) + LordSchedule.RaidDelay);
            foreach (var at in LordSchedule.Dream.Where(Mine))
                AddRaidwide(timeline, "境中奇夢", 46345, T(at), T(at) + LordSchedule.RaidDelay);
            for (var i = 0; i < LordSchedule.Sobat.Length; i++)
                if (Mine(LordSchedule.Sobat[i]))
                    AddSobat(timeline, i);
            Build(timeline);
            if (!Embedded)
                timeline.At(T(to), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>有人被攻擊打到。只有三運要記（α 不能碰到任何攻擊，β 一定要碰到）。</summary>
        protected virtual void Touched(int slot) { }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(uint action)
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Boss.Cast(Silent(action));
        }

        // 解說員 Metem，不在場上，只用名稱編號。這一層的臺詞全部是解說員說的。
        private static readonly EntityDef Commentator = new EntityDef(0, 13066, 100);

        protected void Say(uint row)
        {
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（解說員）");
            ShowDialogue(row, Commentator);
        }

        /// <summary>單獨練習後半段時，把前半段要記住的結果用默語告訴練習者。</summary>
        protected void Hint(string message)
        {
            if (Finished)
                return;
            _host.LogSim(message);
            GameChat.SendEcho(message);
        }

        // ── 分身 ──
        // 動畫編號：小蛇落下與分身現身是〔BossMod〕，其他由模型的動畫檔案對照影片找到〔遊戲資料〕〔實戰影片〕。
        private const ushort SnakeDrop = 0x11D5, SnakeBurst = 0x24DE, CloneRise = 0x1E46, CloneMelt = 0x11DE, SplitPose = 0x11DD, SplitRise = 0x11D3,
            DoubleRise = 0x11D2, DoubleLeave = 0x24DE;
        /// <summary>小蛇落下後，化成光柱與分身現身的時間〔實戰影片〕。</summary>
        private const double SnakeBurstAt = 2.1, CloneRiseAt = 2.9;

        /// <summary>分裂出來的分身，出現的動畫前面 5.7 秒看不見〔遊戲資料〕，加上放進場的延遲。</summary>
        private const double SplitUnseen = 5.8;

        /// <summary>分身直接站在場上。</summary>
        protected void ShowClone(int index, Vector2 position, double heading, LordWorld world = LordWorld.Any)
            => Show(Scene.Clones[index], position, heading, CloneRise, world);

        /// <summary>自我複製：小蛇從天上落下，化成紅色光柱，約 3 秒後分身現身〔實戰影片〕。</summary>
        protected void SummonClone(int index, Vector2 position, double heading, LordWorld world = LordWorld.Any)
        {
            if (Finished)
                return;
            var snake = Scene.Snakes[Top._nextSnake++ % Scene.Snakes.Length];
            Show(snake, position, heading, SnakeDrop, world);
            Scheduler.ScheduleAfter(SnakeBurstAt, () => Leave(SnakeBurst, 2, snake), "小蛇化成光柱");
            Scheduler.ScheduleAfter(CloneRiseAt, () => ShowClone(index, position, heading, world), "分身現身");
        }

        /// <summary>
        /// 分身一分為二：換成分裂用的模型演出 5.7 秒，兩個新的分身在左右各 5 公尺處顯現〔遊戲資料〕〔實戰影片〕。
        /// <paramref name="parent"/> 可以同時是新分身的其中一個。
        /// </summary>
        protected void SplitClone(int shell, int parent, Vector2 position, double heading, params (int Index, Vector2 Position)[] halves)
        {
            if (Finished)
                return;
            Show(Scene.Splits[shell], position, heading, SplitPose);
            Stow(Scene.Splits[shell], 7.2);
            Scheduler.ScheduleAfter(0.1, () =>
            {
                if (Finished)
                    return;
                // 先藏起原本的分身，再讓新的在兩側等著顯現；動畫的前 5.7 秒是看不見的。
                Top._present.Remove(Scene.Clones[parent]);
                Scene.Clones[parent].Conceal();
                foreach (var half in halves)
                {
                    Show(Scene.Clones[half.Index], half.Position, heading, SplitRise);
                    Top._unseenUntil[Scene.Clones[half.Index]] = BattleNow + SplitUnseen;
                }
            }, "分身換成分裂的模型");
        }

        private void PlaceClone(int index, Vector2 position, double heading, LordWorld world, bool summon)
        {
            if (summon)
                SummonClone(index, position, heading, world);
            else
                ShowClone(index, position, heading, world);
        }

        /// <summary>分身變紅融化〔實戰影片〕。</summary>
        protected void MeltClones(IEnumerable<int> indexes) => Leave(CloneMelt, 3, indexes.Select(index => Scene.Clones[index]).ToArray());

        /// <summary>分身讀條。首領倒下後不再出招。</summary>
        protected void CloneCast(int index, uint action)
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Scene.Clones[index].Cast(Silent(action));
        }

        /// <summary>讓分身走到新的位置（瞬發位移）。</summary>
        protected void SlideClone(int index, Vector2 position, float speed = 14)
        {
            if (!Finished)
                Scene.Clones[index].MoveTo(position, speed, false);
        }

        /// <summary>偽人出現在八個方位，固定面向場中〔攻略〕。</summary>
        private void ShowDouble(int slot, int direction, LordWorld world)
        {
            if (Finished)
                return;
            var spot = LordData.Direction(direction, LordData.DoubleRadius);
            Show(Scene.Doubles[slot], spot, HeadingOf(spot, LordData.Center), CloneRise, world);
        }

        /// <summary>時空重現：偽人腳下出現時鐘光圈，重播完消失〔BossMod〕〔實戰影片〕。</summary>
        protected void WindDoubles()
        {
            if (!Finished)
                foreach (var actor in Scene.Doubles.Where(Top._present.ContainsKey))
                    actor.SetStatus(2056, 9999, 0x442, Boss);
        }

        /// <summary>重播完的偽人化成黑色圓球消失。分攤的比其他的晚約 2 秒〔實戰影片〕。</summary>
        protected void AddDoubleLeave(SimTimeline timeline, double at, string name, Func<int[]> slots, Func<int, bool> slams)
        {
            foreach (var slam in new[] { false, true })
                timeline.At(at + (slam ? 5.2 : 3.2), () =>
                {
                    var actors = slots().Where(slot => slams(slot) == slam).Select(slot => Scene.Doubles[slot]).ToArray();
                    foreach (var actor in actors)
                        actor.RemoveStatus(2056);
                    Leave(DoubleLeave, 2, actors);
                }, name + (slam ? "分攤的偽人消失" : "偽人消失"));
        }

        /// <summary>八個偽人依出現順序，每次出現 <paramref name="perStep"/> 個，最後各自和本人連線。</summary>
        protected void AddDoubles(SimTimeline timeline, Func<int[]> directions, Func<int[][]> steps, double first, double gap, double tether, double untether, LordWorld world)
        {
            for (var i = 0; i < steps().Length; i++)
            {
                var step = i;
                timeline.At(first + i * gap, () =>
                {
                    if (Finished)
                        return;
                    // 先是看不出是誰的人形光影，之後才變成玩家的樣子〔實戰影片〕。
                    foreach (var direction in steps()[step])
                    {
                        var spot = LordData.Direction(direction, LordData.DoubleRadius);
                        Show(Scene.Shades[Array.IndexOf(directions(), direction)], spot, HeadingOf(spot, LordData.Center), DoubleRise, world);
                    }
                }, $"第 {i + 1} 批偽人出現");
            }
            timeline.At(tether, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots)
                    Scene.Shades[slot].TetherTo(Scene.Party[slot], LockedTether);
                _host.LogSim("偽人：" + string.Join("、", Enumerable.Range(0, 8).Select(slot => $"{Roles[slot]} {LordData.DirectionNames[directions()[slot]]}")));
            }, "偽人連線");
            timeline.At(untether, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    Scene.Shades[slot].CancelTether();
                    if (!Finished)
                        Helper(Scene.Shades[slot].Pos, Scene.Shades[slot].Heading).ExecuteUntargeted(Silent(46306), Scene.Shades[slot].Heading);
                }
            }, "偽人連線收起");
            timeline.At(untether + 0.5, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    Stow(Scene.Shades[slot], 0);
                    ShowDouble(slot, directions()[slot], world);
                }
            }, "偽人變成玩家的樣子");
        }

        // ── 易傷 ──
        protected const ushort MagicVulnerability = 2941;
        /// <summary>光耐性降低。</summary>
        protected const ushort LightDown = 4164;

        /// <summary>打到人並給魔法易傷；身上還有易傷的人直接陣亡（規則 2）。</summary>
        protected void Wound(string name, IEnumerable<int> hit, float seconds)
        {
            if (Finished)
                return;
            foreach (var slot in hit.Where(IsAlive).Distinct().ToArray())
                if (Scene.Party[slot].HasStatus(new StatusDef(MagicVulnerability)) && !Invulnerable(slot))
                    Punish(MechanicError.Rule(name, new[] { slot }, "身上還有魔法易傷").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.Death);
                else
                    Afflict(slot, MagicVulnerability, seconds);
        }

        /// <summary>被範圍打到：身上還有魔法易傷的人陣亡（規則 2），其他人給傷害降低。</summary>
        protected new void PunishStruck(string name, IEnumerable<int> struck, HitPenalty penalty = HitPenalty.DamageDown, string detail = null)
        {
            var hit = struck.Distinct().ToArray();
            var fatal = penalty == HitPenalty.DamageDown
                ? hit.Where(slot => IsAlive(slot) && Scene.Party[slot].HasStatus(new StatusDef(MagicVulnerability)) && !Invulnerable(slot)).ToArray()
                : Array.Empty<int>();
            base.PunishStruck(name, fatal, HitPenalty.Death, "身上還有魔法易傷");
            base.PunishStruck(name, hit.Except(fatal), penalty, detail);
        }

        /// <summary>點名四人分攤。人數太少時分攤的人陣亡，門檻 3 人取自〔BossMod〕。</summary>
        protected void SlamOn(string name, uint action, IEnumerable<(SimActor Caster, int Target)> shots)
        {
            if (Finished)
                return;
            // 由連著線的分身出招，看得到分身的動作〔FF Logs〕。
            foreach (var hit in shots.Where(shot => IsAlive(shot.Target)).Select(shot => BurstOn(action, shot.Target, LordData.SlamRadius, shot.Caster)).ToArray())
                if (RequireShare(name, hit, 3))
                    // 二運的分攤給 5 秒，其他給 2 秒〔FF Logs〕。
                    Wound(name, hit, action == 46312 ? 4.96f : 1.96f);
        }

        /// <summary>點名大圈：本人給易傷，被波及的人受罰。</summary>
        protected void BurstsOn(string name, uint action, IEnumerable<int> targets)
        {
            if (Finished)
                return;
            var shots = targets.Where(IsAlive).Select(target => (Target: target, Hit: BurstOn(action, target, LordData.BurstRadius))).ToArray();
            Strike(name, shots, 1.96f);
        }

        /// <summary>每人一發、不能重疊：同一瞬間吃到兩發的人陣亡〔推論，比照第二、三層與門神的紀錄〕，被波及的人受罰，被打到的人都有易傷〔FF Logs：一場的大圈 46360 波及第二人，兩人都有；其他招式沒有波及的樣本，比照處理〔推論〕〕。</summary>
        protected void Strike(string name, (int Target, int[] Hit)[] shots, float seconds)
        {
            var hit = shots.SelectMany(shot => shot.Hit).ToArray();
            var twice = hit.GroupBy(slot => slot).Where(group => group.Count() > 1 && !Invulnerable(group.Key)).Select(group => group.Key).ToArray();
            PunishStruck(name, twice, HitPenalty.Death, "同時吃到兩發");
            Protean(name, shots.Select(shot => (shot.Target, shot.Hit.Except(twice).ToArray())));
            Wound(name, hit.Except(twice), seconds);
        }

        // ── 偽人重播 ──
        private const float ReplaySeconds = 5.96f;

        /// <summary>
        /// 一組偽人重播當時的技能，<paramref name="contents"/> 是每個方位要重播什麼。
        /// 出招的是站在偽人前面（離場中 10）、面向偽人的首領分身，從 <paramref name="firstClone"/> 開始依序使用〔FF Logs〕。
        /// 分身出招時才現身，出完招就消失，都在招式的動畫裡〔遊戲資料〕〔實戰影片〕。
        /// 炎波打原本被打到的那四個人，不是最近的人〔FF Logs〕〔BossMod〕。
        /// </summary>
        protected void AddReplay(SimTimeline timeline, string name, double at, Func<int[]> directions, Func<int, IEnumerable<LordLine>> contents, int firstClone,
            Func<IEnumerable<int>> waved = null, LordWorld world = LordWorld.Any)
        {
            SimActor actorAt(int direction) => Scene.Clones[firstClone + Array.IndexOf(directions(), direction)];
            Vector2 Origin(int direction) => LordData.Direction(direction, LordData.DoubleRadius);
            int[] With(LordLine line) => directions().Where(direction => contents(direction).Contains(line)).ToArray();
            void When(double delay, LordLine line, Action<int> action, string what) => timeline.At(at + delay, () =>
            {
                if (Finished)
                    return;
                foreach (var direction in With(line))
                    action(direction);
            }, name + what);

            timeline.At(at - 1, () =>
            {
                if (Finished)
                    return;
                foreach (var direction in directions())
                {
                    var spot = LordData.Direction(direction, 10);
                    Prepare(actorAt(direction), spot, HeadingOf(LordData.Center, spot), world);
                }
            }, name + "分身準備");
            When(0, LordLine.Burst, direction => Perform(actorAt(direction), 46318, 3.2), "大圈起手");
            When(0, LordLine.Slam, direction => Perform(actorAt(direction), 46319, 4.2), "分攤起手");
            When(0, LordLine.Fan, direction => Perform(actorAt(direction), 46321, 3.2), "扇形起手");
            When(0, LordLine.Boss, direction =>
            {
                Enter(actorAt(direction), 4.2);
                var hit = Burst(46317, Origin(direction), LordData.FirefallRadius, actorAt(direction));
                PunishStruck(name + "落火飛濺", hit);
                Wound(name + "落火飛濺", hit, ReplaySeconds);
            }, "落火飛濺判定");
            timeline.At(at + LordSchedule.ReplayBurst, () =>
            {
                if (Finished)
                    return;
                var hit = With(LordLine.Burst).SelectMany(direction => Burst(48099, Origin(direction), LordData.BurstRadius)).Distinct().ToArray();
                PunishStruck(name + "大圈", hit);
                Wound(name + "大圈", hit, ReplaySeconds);
            }, name + "大圈判定");
            timeline.At(at + LordSchedule.ReplaySlam, () =>
            {
                if (Finished)
                    return;
                foreach (var direction in With(LordLine.Slam))
                {
                    var hit = Burst(48733, Origin(direction), LordData.SlamRadius);
                    // 沒有人進來時改成全體攻擊〔cactbot〕；至少 3 人是照點名分攤的門檻〔推論〕。
                    if (hit.Length == 0)
                        PunishAll(name + "分攤", 46320, Array.Empty<int>(), "沒有人進分攤");
                    else if (RequireShare(name + "分攤", hit, 3))
                        Wound(name + "分攤", hit, ReplaySeconds);
                }
                foreach (var direction in With(LordLine.Boss))
                {
                    var origin = Origin(direction);
                    var shots = (waved?.Invoke() ?? Array.Empty<int>()).Where(IsAlive)
                        .Select(target => (target, Fan(47329, origin, HeadingOf(origin, Scene.Party[target].JudgementPosition), LordData.WaveLength, LordData.WaveDegrees))).ToArray();
                    Strike(name + "炎波", shots, ReplaySeconds);
                }
            }, name + "分攤與炎波判定");
            // 扇形判定前 0.6 秒的預兆〔FF Logs〕。
            When(LordSchedule.ReplayFan - 0.58, LordLine.Fan, direction => Helper(Origin(direction), HeadingOf(Origin(direction), LordData.Center))
                .ExecuteUntargeted(Silent(46314), (float)HeadingOf(Origin(direction), LordData.Center)), "扇形預兆");
            When(LordSchedule.ReplayFan, LordLine.Fan, direction =>
            {
                var hit = Fan(47394, Origin(direction), HeadingOf(Origin(direction), LordData.Center), LordData.FanLength, LordData.FanDegrees);
                PunishStruck(name + "扇形", hit);
                Wound(name + "扇形", hit, ReplaySeconds);
            }, "扇形判定");
        }

        // ── 四運的分身 ──
        // 1～8 是接線的分身，14、15、0 是存刀的北、南、鋼鐵。單獨練習時每個分身只會出現一次，不靠淡出後再顯示。
        protected const int NorthCutterIndex = 14, SouthCutterIndex = 15, KickerIndex = 0;
        /// <summary>接線的分身最後各連到誰，依分身的方位。</summary>
        private int[] _eight;
        protected int[] EightHeld => Top._eight;
        /// <summary>吃到光點的人，不能踩風塔與暗塔。</summary>
        private bool[] _lit;
        protected bool[] Lit => Top._lit;

        /// <summary><paramref name="summon"/> 是照實戰從小蛇開始演出；從中間接續時直接站在場上。</summary>
        protected void ShowCutters(bool summon = false)
        {
            PlaceClone(NorthCutterIndex, LordData.NorthCutter, Math.PI, LordWorld.Blue, summon);
            PlaceClone(SouthCutterIndex, LordData.SouthCutter, 0, LordWorld.Blue, summon);
            PlaceClone(KickerIndex, LordData.Kicker, 0, LordWorld.Blue, summon);
        }

        protected void ShowEight(int source, bool summon = false)
        {
            var spot = LordData.Direction(source, LordData.EightRadius);
            PlaceClone(1 + source, spot, HeadingOf(spot, LordData.Center), LordWorld.Green, summon);
        }

        /// <summary>前後各一道 90° 扇。</summary>
        protected int[] Cut(Vector2 origin, bool vertical)
        {
            var heading = vertical ? 0 : Math.PI / 2;
            return Fan(46358, origin, heading, LordData.CutLength, LordData.CutDegrees)
                .Concat(Fan(46358, origin, heading + Math.PI, LordData.CutLength, LordData.CutDegrees)).ToArray();
        }

        // ── 四運的塔 ──
        private readonly List<EventObject> _towers = new List<EventObject>();
        /// <summary>
        /// 八顆隕石，看得出屬性。只在藍色世界出現〔攻略〕。<paramref name="low"/> 是直接出現在低處（第二次切到藍色世界時）。
        /// 動畫編號取自場地檔案：高處出現 0x2、降下 0x10、低處出現 0x20、砸落 0x80〔遊戲資料〕，時間取自〔實戰影片〕。
        /// </summary>
        protected void ShowTowers(bool low)
        {
            if (Finished)
                return;
            HideTowers();
            for (var index = 0; index < 8; index++)
            {
                var element = LordData.TowerElement(index, Rolled.StoneNorthWest);
                // 物件編號〔BossMod〕。
                var baseId = element == LordElement.Wind ? 0x1EBF25u : element == LordElement.Dark ? 0x1EBF26u : element == LordElement.Stone ? 0x1EBF27u : 0x1EBF28u;
                try
                {
                    var tower = SpawnGroundObject(baseId, LordData.Tower(index));
                    Scene.PlayEObjAnimation(tower, low ? (ushort)0x40 : (ushort)0x1, low ? (ushort)0x20 : (ushort)0x2);
                    Top._towers.Add(tower);
                }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
                {
                    _host.LogWarning($"塔的場地物件生成失敗（{error.Message}），判定仍然有效。");
                }
            }
            // 塔底的藍色光圈是場地物件 0x22～0x29，和塔同時出現。
            for (var ring = 0; ring < 8; ring++)
                Effect(0x22 + ring, 0x2, 0x1);
            Top._rings = true;
        }

        private bool _rings;

        protected void MoveTowers(ushort play, ushort save)
        {
            foreach (var tower in Top._towers)
                if (!Finished)
                    Scene.PlayEObjAnimation(tower, save, play);
        }

        protected void HideTowers(bool immediate = false)
        {
            if (Top._rings)
                for (var ring = 0; ring < 8; ring++)
                    Effect(0x22 + ring, immediate ? (ushort)0x4 : (ushort)0x8, 0x4);
            Top._rings = false;
            foreach (var tower in Top._towers)
                try
                {
                    // 換世界時不能在綠色圓場留下藍色平台的塔。踩塔結算仍保留退場動畫。
                    if (immediate)
                        Scene.RemoveEObj(tower);
                    else
                    {
                        Scene.RemoveEObj(tower, 7, 1, "塔消失");
                        ReleaseGroundObject(tower);
                    }
                }
                catch (InvalidOperationException error)
                {
                    _host.LogVerbose($"塔刪除失敗（{error.Message}）。");
                }
            Top._towers.Clear();
        }

        // ── 雙重飛踢 ──
        /// <summary>第一刀的打法。雙坦在正面分攤〔攻略：MMW〕；三場九次〔FF Logs〕都是被點名的坦克單獨開無敵、另一位在王背後。</summary>
        internal enum SobatPlan { Share, Solo }
        /// <summary>原本叫 SobatStrategy、預設單人無敵。改名讓以前存下來的選項不會蓋過新的預設。</summary>
        [SimOption(IsOptional = true)] public SobatPlan SobatOpener { get; set; }

        protected static ComboBoxOption<SobatPlan> SobatOption()
            => new ComboBoxOption<SobatPlan>(nameof(SobatOpener), "雙重飛踢第一刀", SobatPlan.Share, new Map<SobatPlan>
            {
                [SobatPlan.Share] = "雙坦在正面分攤（MMW）", [SobatPlan.Solo] = "被點名的坦克單獨開無敵"
            });

        /// <summary>第一刀之後左轉幾個 90°；每一段各有一次飛踢，各段分開選。</summary>
        [SimOption(IsOptional = true)] public int SobatSide { get; set; }
        protected static ComboBoxOption<int> SobatSideOption()
            => Branch(nameof(SobatSide), "雙重飛踢第二刀打哪邊（首領面向坦克時）", "同一邊（前方）", "首領的左側", "首領的背後", "首領的右側");

        private bool SobatSolo => Top.SobatOpener == SobatPlan.Solo;

        private double _sobatHeading;
        private SimActor _sobatCaster;

        private void TakeBoss(int tank)
        {
            if (!Finished && SobatSolo && IsAlive(tank) && IsSimulated(tank) && EnmityOrder().FirstOrDefault() != tank)
                Scene.Party[tank].Provoke(Boss);
        }

        private void AddSobat(SimTimeline timeline, int index)
        {
            var start = T(LordSchedule.Sobat[index]);
            var turn = Rolled.SobatTurn[index];
            double first = start + LordSchedule.SobatFirst, second = start + LordSchedule.SobatSecond, finisher = start + LordSchedule.SobatFinisher;
            var target = -1;
            // 單獨承受時三次輪流：第二次由 ST 承受，打完還給 MT〔FF Logs〕。分攤時不換坦。
            if (index == 1)
            {
                timeline.At(start - 1.5, () => TakeBoss(1), "ST 挑釁");
                timeline.At(finisher + 1, () => TakeBoss(0), "MT 挑釁");
            }
            timeline.At(start, () =>
            {
                if (Finished)
                    return;
                target = EnmityOrder().DefaultIfEmpty(-1).First();
                if (target < 0)
                    return;
                // 首領會跟著坦克走，從現在的位置出招。
                _sobatFrom = Boss.Pos;
                _sobatHeading = HeadingOf(_sobatFrom, Scene.Party[target].Pos);
                // 第三次接在境中奇夢的停頓後面，讀條時還不轉頭，第一刀出手才轉〔FF Logs：三場〕。
                PlaceBoss(_sobatFrom, index == 2 ? Boss.Heading : _sobatHeading);
                Icon(target, 598);
                BossCast(46368);
                MoveAll(slot => Spot(_sobatFrom + Toward(_sobatHeading, slot == target || slot < 2 && !SobatSolo ? 5.5f : -4.5f), 0.4f), (start + 1, first - 1), first + 0.05, urgent: true);
            }, "雙重飛踢讀條");
            if (SobatSolo)
                timeline.At(first - 1.2, () =>
                {
                    if (target >= 0 && target < 2 && IsAlive(target) && IsSimulated(target))
                        Scene.Party[target].UseInvulnerability();
                }, "坦克開無敵");
            else
                Brace(timeline, first, stacked: true);
            timeline.At(first, () =>
            {
                if (Finished || target < 0)
                    return;
                SharedBuster("雙重飛踢第一刀", Fan((uint)(46369 + turn), _sobatFrom, _sobatHeading, LordData.RoomRadius, 180, Boss), SobatSolo ? target : -1);
                // 往左轉 0、90、180、270 度〔cactbot〕〔FF Logs〕。
                _sobatHeading += turn * Math.PI / 2;
                // 第一刀出手後 1.4 秒才轉身〔FF Logs：三場九次，1.2～1.8 秒〕。
                ScheduleAtOrNow(first + 1.4, () =>
                {
                    if (!Finished)
                        PlaceBoss(_sobatFrom, _sobatHeading);
                }, "雙重飛踢轉身");
                // 第二刀的讀條與判定由輔助施法者放，首領的動作在第一刀那一招裡〔FF Logs〕。
                _sobatCaster = Helper(_sobatFrom, _sobatHeading);
                _sobatCaster.BeginCastUntargeted(Define(46373, ActionArea.Cone(LordData.RoomRadius, 180)), new Vector3(_sobatFrom, 0), (float)_sobatHeading);
                MoveAll(slot => Spot(Shifted(LordData.SobatSpot(slot, _sobatHeading), _sobatFrom), 0.4f), (first + 2, second - 0.9), finisher + 0.05, urgent: true);
            }, "雙重飛踢第一刀判定");
            timeline.At(second, () =>
            {
                if (!Finished && target >= 0)
                    PunishStruck("雙重飛踢第二刀", Fan(46373, _sobatFrom, _sobatHeading, LordData.RoomRadius, 180, _sobatCaster));
            }, "雙重飛踢第二刀判定");
            timeline.At(finisher, () =>
            {
                if (Finished)
                    return;
                var targets = EnmityOrder().Take(2).ToArray();
                var struck = targets.Select(slot => (slot, BurstOn(46374, slot, LordData.FinisherRadius))).ToArray();
                foreach (var (slot, hit) in struck)
                {
                    var others = hit.Where(other => other != slot || other > 1).ToArray();
                    if (others.Length > 0)
                        Punish(MechanicError.Fixed("魔力連擊", new[] { slot }, hit, "被別人的死刑打到，或坦克不在前兩名仇恨").WithAttribution(others), others, HitPenalty.Death);
                }
            }, "魔力連擊判定");
            // 收招約 3 秒，這段時間坦克離 15 公尺也不追〔FF Logs：三場〕。
            timeline.At(finisher + 3, () => FaceTank(), "首領恢復跟著坦克");
            timeline.At(finisher + 0.2, Gather, "回到場中");
        }

        /// <summary>空檔時的位置：MT 在北、其他人在首領南邊。</summary>
        protected void Gather() => MoveAll(slot => Spot(slot == 0 ? new Vector2(100, 94) : new Vector2(100 + (slot % 4 - 1.5f) * 1.6f, slot < 4 ? 104 : 106.5f), 0.6f),
            (Now + 2, Now + 4.5), Now + 5);

        private Vector2 _sobatFrom;

        /// <summary>以場中為準的站位，跟著首領的位置平移；移出場地就用原本的位置。</summary>
        protected Vector2 Shifted(Vector2 spot, Vector2 boss)
        {
            var moved = spot + boss - LordData.Center;
            return InArena(moved, 1) ? moved : spot;
        }

        // ── 迴旋蛇踢 ──
        private double _kickHeading;

        /// <summary>首領朝隨機一人的方向踢半個場地〔cactbot〕。隊友在 <paramref name="leave"/> 之後繞到背後。</summary>
        protected void AddKick(SimTimeline timeline, double cast, double hit, double leave, Func<Vector2> origin)
        {
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var targets = AliveSlots.ToArray();
                if (targets.Length == 0)
                    return;
                _kickHeading = HeadingOf(origin(), Scene.Party[targets[Random.Next(targets.Length)]].Pos);
                PlaceBoss(origin(), _kickHeading);
                if (Boss.Entity.Hp > 0)
                    Boss.BeginCastUntargeted(Define(46375, ActionArea.Cone(LordData.RoomRadius, 180)), null, (float)_kickHeading);
            }, "迴旋蛇踢讀條");
            timeline.At(leave, () => MoveAll(slot => Spot(Behind(origin()), 0.5f), (leave + 1, hit - 0.9), hit + 0.05, urgent: true), "繞到首領背後");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                PunishStruck("迴旋蛇踢", Fan(46375, origin(), _kickHeading, LordData.RoomRadius, 180, Boss));
                FaceTank();
            }, "迴旋蛇踢判定");
        }

        // 首領停在場邊時，正後方可能是場外，改站斜後方。
        private Vector2 Behind(Vector2 origin)
        {
            foreach (var turn in new[] { 0, 20, -20, 40, -40, 60, -60, 70, -70 })
            {
                var spot = origin - Toward(_kickHeading + turn * Math.PI / 180, 3.2f);
                if (InArena(spot, 1))
                    return spot;
            }
            return origin - Toward(_kickHeading, 0.8f);
        }

        // ── 可以搶的線 ──
        private const uint LockedTether = 373;
        private static uint TetherOf(LordLine line) => line == LordLine.Boss ? 374u : line == LordLine.Fan ? 367u : line == LordLine.Burst ? 368u : 369u;

        private List<(SimActor Source, LordLine Line, int Taker, SimTether Tether)> _lines = new List<(SimActor, LordLine, int, SimTether)>();

        /// <summary>
        /// 拉出可以搶的線。隊友走到自己要的那條線上搶下來，再站到來源前面等鎖定；練習者自己接。
        /// <paramref name="taker"/> 是打法規定要接的人。
        /// </summary>
        protected void OpenLines(IEnumerable<(SimActor Source, LordLine Line, int Holder, int Taker)> lines, double until)
        {
            _lines.Clear();
            if (Finished)
                return;
            foreach (var (source, line, holder, taker) in lines)
            {
                var first = IsAlive(holder) ? holder : AliveSlots.DefaultIfEmpty(-1).First();
                if (first >= 0)
                    _lines.Add((source, line, taker, source.TetherTo(Scene.Party[first], TetherOf(line)).AllowPickup(TetherEnd.Target)));
            }
            foreach (var item in _lines.ToArray())
            {
                var (source, line, taker, tether) = item;
                if (!IsSimulated(taker) || !CanDirect(taker) || IsSolo)
                    continue;
                Scene.Party[taker].FollowForMechanic(() => Spot(Grab(source, tether, Scene.Party[taker]), 0.05f), TimelineOrigin + until);
            }
        }

        private static Vector2 Grab(SimActor source, SimTether tether, SimActor taker)
        {
            // 首領在場中，往自己目前的方向站；分身在外圈，往場中站。
            var inward = LordData.Center - source.Pos;
            if (tether.Target == taker)
            {
                var side = inward.Length() > 1 ? inward : taker.Pos - source.Pos;
                return source.Pos + (side.Length() > 0.1f ? Vector2.Normalize(side) : new Vector2(0, -1)) * 3;
            }
            var along = tether.Target.JudgementPosition - source.Pos;
            var length = along.Length();
            return length < 0.1f ? source.Pos : source.Pos + along / length * Math.Min(2.5f, length / 2);
        }

        /// <summary>鎖定線，傳回每個人手上的線。沒接到該接的線只提示，後果由之後的技能決定。</summary>
        protected List<LordLine>[] LockLines()
        {
            var held = Enumerable.Range(0, 8).Select(_ => new List<LordLine>()).ToArray();
            foreach (var (source, line, taker, tether) in _lines)
            {
                tether.DisablePickup();
                var holder = Scene.Party.IndexOf(tether.Target);
                if (holder < 0)
                    continue;
                held[holder].Add(line);
                if (!Finished)
                    tether.Apply(LockedTether);
                if (holder != taker && IsAlive(taker))
                    Report(MechanicError.Fixed("接線", new[] { taker }, new[] { holder }).WithAttribution(new[] { taker, holder }.Where(slot => slot == Self).ToArray()));
            }
            return held;
        }

        protected void DropLines()
        {
            foreach (var item in _lines)
                item.Tether.Cancel();
            _lines.Clear();
        }

        /// <summary>四運每個方位的偽人會重播什麼。</summary>
        private List<LordLine>[] _dream;
        protected List<LordLine>[] Dream => Top._dream;
    }
}
