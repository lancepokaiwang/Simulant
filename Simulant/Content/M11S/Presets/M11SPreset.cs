using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M11S.Presets
{
    /// <summary>場地現在的形狀。</summary>
    internal enum M11SArena { Square, Split, EastOnly, WestOnly }

    /// <summary>
    /// 繁中服分支：第三層（霸王）各預設共用的場地、臺詞、普攻與全體攻擊。
    /// 時間取自〔FF Logs〕，技能編號與範圍取自〔BossMod〕，站位照〔攻略〕MMW。
    /// </summary>
    internal abstract partial class M11SPreset : HeavyweightPreset<Scene>
    {
        protected const string SourceNote = "時間取自國際服擊殺紀錄，技能範圍取自 BossMod，站位照 MMW 攻略。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        public sealed override int TerritoryId => Scene.Territory;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => Scene.Center;
        protected override Vector2? PullPosition => new Vector2(100, 90);
        protected override (double From, double To)[] RootedWindows => M11SSchedule.Rooted;
        protected sealed override IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => M11SSchedule.Auras;
        // 萬劫不朽的統治之後，身上多一層紫色的鬥氣，一直到最後〔實戰影片〕〔2026-12-30 遊戲內逐一試出來〕。
        protected sealed override IReadOnlyList<(double At, int Boss, uint State)> BossForms => new[] { (230.1, 0, 1u) };
        protected sealed override IReadOnlyDictionary<uint, (byte State, double After)> PosesAfter => M11SSchedule.Poses;
        protected sealed override ISet<uint> PoseEnders => M11SSchedule.PoseEnders;
        protected override uint BossNameId => Scene.BossNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnBoss(ready, PullStart);
        protected sealed override void PrepareAdditionalActors(Action ready) => Scene.SpawnAdditional(SimScene.WhenAllActorsReady(Scene.AdditionalActors, ready));

        private M11SPreset Top => (M11SPreset)Root;

        // ── 場地 ──
        private M11SArena _arena;
        protected M11SArena Arena => Top._arena;

        // 走出邊緣會摔落是〔推論〕（攻略與紀錄都沒有人走出去）。
        protected override bool InArena(Vector2 position, float margin)
        {
            if (Arena == M11SArena.Square)
                return Math.Abs(position.X - 100) <= 20 - margin && Math.Abs(position.Y - 100) <= 20 - margin;
            return Arena != M11SArena.EastOnly && MeteorData.OnPlatform(position, true, margin)
                || Arena != M11SArena.WestOnly && MeteorData.OnPlatform(position, false, margin);
        }

        /// <summary>場地指令的參數與地圖效果 0 的狀態取自〔BossMod〕與場地檔案；左右收起的對應是〔推論〕。</summary>
        protected void ChangeArena(M11SArena arena)
        {
            if (Finished)
                return;
            Top._arena = arena;
            switch (arena)
            {
                case M11SArena.Split:
                    Effect(0x00, 0x2, 0x1);
                    SendArena(2);
                    break;
                case M11SArena.EastOnly:
                    Effect(0x00, 0x20, 0x10);
                    SendArena(8);
                    break;
                case M11SArena.WestOnly:
                    Effect(0x00, 0x80, 0x40);
                    SendArena(0x10);
                    break;
                default:
                    // 0x4 是方形地板（def_on）。這個物件的 0x8 沒有動畫，播了不會恢復〔遊戲資料〕。
                    Effect(0x00, 0x4, 0x4);
                    SendArena(1);
                    break;
            }
        }

        // 0x00 是場地：裂開前與毀掉一邊之前的預兆（0x4000、0x800、0x200）退回沒有預兆的樣子。0x01 是背景，不動。
        // 0x0A～0x0D 是塔上的隕石，其他是魔法陣、塔的圖案與磁場。
        protected sealed override (ushort Play, ushort Save)? MarkOff(uint slot, ushort state)
            => slot == 0x00 && state == 0x4000 ? ((ushort)0x4, (ushort)0x4) : slot == 0x00 && (state == 0x800 || state == 0x200) ? ((ushort)0x1, (ushort)0x1)
                : slot < 0x02 ? ((ushort, ushort)?)null : slot >= 0x0A && slot <= 0x0D ? ((ushort)0x4, (ushort)0x4) : ((ushort)0x8, (ushort)0x4);

        protected void Effect(int index, ushort play, ushort save)
        {
            if (Finished)
                return;
            MarkArenaChanged();
            Scene.PlayMapEffect((uint)index, play, save);
        }

        // ── 依輸出扣血與首領傷害 ──
        protected sealed override CombatData Combat => M11SCombat.Data;
        protected sealed override DamageCurve BossCurve => M11SCombatData.Boss;
        protected sealed override IReadOnlyDictionary<ushort, uint> DamageOverTime => M11SCombat.DamageOverTime;
        protected sealed override AfflictionTable Afflictions => M11SCombat.Afflictions;

        protected sealed override void BossDefeated()
        {
            _host.LogSim("霸王被擊倒。");
            DefeatBoss();
            Victory();
        }

        protected void DefeatBoss()
        {
            Boss.StopCasting();
            Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Boss.StopMoving();
            Boss.SetTargetable(false);
            Boss.TakeDamage(uint.MaxValue);
        }

        // ── 段落 ──
        private M11SBranches _branches;
        /// <summary>這一輪的隨機結果，整個流程共用一份。</summary>
        protected M11SBranches Rolled => Top._branches;

        internal abstract M11SSection Section { get; }
        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - M11SSchedule.StartOf(Section);
        protected override double CombatStart => M11SSchedule.StartOf(Section);

        protected abstract void Build(SimTimeline timeline);

        protected override void PrepareExercise()
        {
            if (Embedded)
                return;
            _branches = M11SBranches.Roll(Random);
            _arena = M11SArena.Square;
            _vortices.Clear();
            Array.Clear(_weaponsUsed, 0, _weaponsUsed.Length);
        }

        protected override void SchedulePrelude()
        {
            // 沒事做的隊友會自己走動，不要走進火或漩渦裡。
            Scene.EntityManager.IdleAreaFilter = position => InArena(position, 1.2f) && !NearFire(position) && !NearVortex(position);
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => StartSection(CombatStart), "準備首領");
            WatchFires();
            Poll(0.1, CheckVortices, "大漩渦");
        }

        protected void StartSection(double at)
        {
            var (state, weather) = M11SSchedule.BackgroundBefore(at);
            if (state != 0)
                Effect(0x01, state, state);
            ChangeSky(weather, 0);
            if (!Root.FromPull)
                PlaceBoss(Scene.Center, Math.PI);
            SetOpeningEnmity();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            double from = M11SSchedule.StartOf(Section), to = M11SSchedule.EndOf(Section);
            bool Mine(double at) => at >= from && at < to;
            foreach (var (at, row, commentator) in M11SSchedule.Dialogue.Where(line => Mine(line.At)))
                timeline.At(T(at), () => Say(row, commentator), "臺詞");
            foreach (var (since, at) in M11SSchedule.Remarks.Where(remark => Mine(remark.At)))
                AddRemark(timeline, T(Math.Max(since, from)), T(at));
            foreach (var at in M11SSchedule.Autos.Where(Mine))
                timeline.At(T(at), () => AutoAttack(46085), "普攻");
            foreach (var at in M11SSchedule.Recenter.Where(Mine))
            {
                timeline.At(T(at), () =>
                {
                    Jump(Boss, 46084, Scene.Center, follow: FollowMode);
                }, "首領跳回場中");
            }
            foreach (var (at, action) in M11SSchedule.Gestures.Where(item => Mine(item.At)))
                timeline.At(T(at), () =>
                {
                    // 三重霸王墜擊前先轉向正北，之後不再轉〔FF Logs：三場〕。
                    if (action == 46139)
                        FaceNorth();
                    Gesture(Boss, action);
                }, "首領動作");
            foreach (var (at, play, save, weather) in M11SSchedule.Backgrounds)
                if (Mine(at))
                    timeline.At(T(at), () =>
                    {
                        Effect(0x01, play, save);
                        ChangeSky(weather);
                    }, "場地背景");
            foreach (var at in M11SSchedule.Crown.Where(Mine))
                AddRaidwide(timeline, "天頂的主宰", 46086, T(at) - 5, T(at));
            Build(timeline);
            if (!Embedded)
                timeline.At(T(to), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(uint action, SimActor target = null)
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Boss.Cast(Silent(action), target);
        }

        /// <summary>不管坦克在哪裡都轉向正北的招式，讀條開始時用〔FF Logs：三場〕。</summary>
        protected void FaceNorth()
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Boss.FaceNetwork((float)Math.PI);
        }

        // 解說員 Metem，不在場上，只用名稱編號。
        private static readonly EntityDef Commentator = new EntityDef(0, 13066, 100);

        private void Say(uint row, bool commentator)
        {
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（{(commentator ? "解說員" : "霸王")}）");
            if (commentator)
                ShowDialogue(row, Commentator);
            else
                ShowDialogue(row, Boss);
        }

        // ── 常用 ──
        /// <summary>隨機一位活著的補師，都陣亡時隨機一人；沒有人時傳回 -1。</summary>
        protected int PickHealer()
        {
            var healers = AliveSlots.Where(slot => slot == 2 || slot == 3).ToArray();
            var pool = healers.Length > 0 ? healers : AliveSlots.ToArray();
            return pool.Length == 0 ? -1 : pool[Random.Next(pool.Length)];
        }

        protected const ushort FireResistanceDown = 2937;
        /// <summary>直線最前面的人吃火抗性降低；身上已經有的時候再吃，沒開無敵就陣亡（規則 2）。</summary>
        protected void FrontOfLine(string name, int slot, float seconds)
        {
            if (Finished || !IsAlive(slot))
                return;
            if (Scene.Party[slot].HasStatus(new StatusDef(FireResistanceDown)) && !Invulnerable(slot))
            {
                Punish(MechanicError.Rule(name, new[] { slot }, "身上有火抗性降低還站在最前面").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.Death);
                return;
            }
            // 命中後 0.8 秒才出現〔FF Logs：三場 12 次都是 0.80 秒〕。
            if (seconds > 0)
                Scheduler.ScheduleAfter(0.8, () =>
                {
                    if (!Finished && IsAlive(slot))
                        Afflict(slot, FireResistanceDown, seconds);
                }, "火抗性降低");
        }
    }
}
