using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>
    /// 繁中服分支：第二層（火紅與深藍）各預設共用的場地、臺詞與地上的火。
    /// 時間取自〔FF Logs〕，技能編號與範圍取自〔BossMod〕，站位照〔攻略〕MMW。
    /// </summary>
    internal abstract partial class M10SPreset : HeavyweightPreset<Scene>
    {
        protected const string SourceNote = "時間取自國際服擊殺紀錄，技能範圍取自 BossMod，站位照 MMW 攻略。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        public sealed override int TerritoryId => Scene.Territory;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => Scene.Center;
        protected override Vector2? PullPosition => new Vector2(100, 90);
        protected override IEnumerable<SimActor> Bosses => new[] { Red, Blue };
        protected sealed override IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => M10SSchedule.Auras;
        protected sealed override IReadOnlyDictionary<uint, (byte State, double After)> PosesAfter => M10SSchedule.Poses;
        protected sealed override ISet<uint> PoseEnders => M10SSchedule.PoseEnders;

        /// <summary>跳過去之後留在衝浪板上：接下來是板上的招式時用這個；接普通招式的用 Jump〔遊戲資料〕。</summary>
        protected void JumpOntoBoard(SimActor boss, uint action, Vector2 landing, double castHeading)
        {
            Jump(boss, action, landing, castHeading);
            // 跳躍動作 42 格。
            HoldPose(boss, M10SSchedule.BoardPose, 0.8);
        }
        protected override uint BossNameId => Scene.RedNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnRed(ready, PullStart);
        // 方形場地，走出邊緣會摔落是〔推論〕（攻略與紀錄都沒有人走出去）。
        protected override bool InArena(Vector2 position, float margin) => Top._roundArena
            ? Vector2.Distance(position, Scene.Center) <= 20 - margin : Scene.Contains(position, margin);
        /// <summary>水牢期間場地變成半徑 20 的圓形〔BossMod〕。</summary>
        private bool _roundArena;
        protected void MarkRoundArena(bool round) => Top._roundArena = round;

        // ── 依輸出扣血與首領傷害 ──
        protected sealed override CombatData Combat => M10SCombat.Data;
        protected sealed override (string Name, SimActor Actor, DamageCurve Curve)[] CombatBosses
            => new[] { ("火紅", Top.Red, M10SCombatData.Red), ("深藍", Top.Blue, M10SCombatData.Blue) };
        protected sealed override double[] AverageTimes => M10SSchedule.BrotherlyLove;
        protected sealed override IReadOnlyDictionary<ushort, uint> DamageOverTime => M10SCombat.DamageOverTime;
        protected sealed override AfflictionTable Afflictions => M10SCombat.Afflictions;
        protected sealed override bool CanAfflict(int slot) => !Scene.Party[slot].HasStatus(new StatusDef(M10SCombat.Caged));

        /// <summary>水牢裡的人只吃到很少的外面傷害；水牢自己的持續傷害照算。</summary>
        protected sealed override double DamageTaken(int slot, uint action, double fraction, bool periodic)
            => periodic || CanAfflict(slot) ? fraction : Math.Min(fraction, M10SCombat.CagedDamage);

        /// <summary>
        /// 先打到 1 滴血的那隻不會倒：另一隻掩護牠（2412，參數 100；被掩護 2413），兩隻繼續打，另一隻歸零才一起結束。四場都是〔FF Logs〕。
        /// </summary>
        protected sealed override void BossDowned(SimActor boss)
        {
            var guard = boss == Red ? Blue : Red;
            boss.SetHp(1);
            guard.SetStatus(2412, 9999, 100, guard);
            boss.SetStatus(2413, 9999, 0, guard);
        }

        protected sealed override void BossDefeated()
        {
            _host.LogSim("兩隻首領都被擊倒。");
            Defeat(Red);
            Defeat(Blue);
            Victory();
        }

        private void Defeat(SimActor boss)
        {
            boss.StopCasting();
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.StopMoving();
            boss.SetTargetable(false);
            boss.TakeDamage(uint.MaxValue);
        }

        private M10SPreset Top => (M10SPreset)Root;

        internal abstract M10SSection Section { get; }
        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - M10SSchedule.StartOf(Section);
        protected override double CombatStart => M10SSchedule.StartOf(Section);

        protected abstract void Build(SimTimeline timeline);

        protected override void SchedulePrelude()
        {
            // 沒事做的隊友會自己走動，不要走進火裡。
            Scene.EntityManager.IdleAreaFilter = position => InArena(position, 1.2f) && !NearFire(position);
            if (!IsReplaySeek)
                ShowStage(CombatStart);
            if (!IsReplaySeek)
                ScheduleAtOrNow(-3, () => EnterSection(Section), "準備首領");
            WatchFires();
        }

        // 0x01 的 0x10 是圓形場地的預兆，退回開場的狀態；0x02、0x04 水牆，0x06～0x0D 滑板軌跡，0x0E～0x16 滑板標記，0x17 水牢的水泡。
        protected sealed override (ushort Play, ushort Save)? MarkOff(uint slot, ushort state)
        {
            uint off;
            if (slot == 0x01 && state == 0x10)
                off = 0x00010001;
            else if (slot == 0x02 || slot == 0x04)
                off = WallHide;
            else if (slot >= 0x06 && slot <= 0x0D)
                off = InsaneAirData.TrackEnd;
            else if (slot >= 0x0E && slot <= 0x16)
                off = 0x00080004;
            else if (slot == 0x17)
                off = 0x00400004;
            else
                return null;
            return ((ushort)(off >> 16), (ushort)(off & 0xFFFF));
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var (at, row, commentator) in M10SSchedule.Dialogue)
                if (at >= M10SSchedule.StartOf(Section) && at < M10SSchedule.EndOf(Section))
                    timeline.At(T(at), () => Say(row, commentator), "臺詞");
            foreach (var (since, at) in M10SSchedule.Remarks)
                if (at >= M10SSchedule.StartOf(Section) && at < M10SSchedule.EndOf(Section))
                    AddRemark(timeline, T(Math.Max(since, M10SSchedule.StartOf(Section))), T(at));
            foreach (var stage in M10SSchedule.Stages)
                if (stage.At > M10SSchedule.StartOf(Section) && stage.At < M10SSchedule.EndOf(Section))
                    timeline.At(T(stage.At), () =>
                    {
                        PlayMapEffect(0x00, (uint)stage.Play << 16 | stage.Save);
                        ChangeSky(stage.Weather);
                    }, "場地底圖");
            Build(timeline);
            if (!Embedded)
                timeline.At(T(M10SSchedule.EndOf(Section)), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>直接換成開怪後 <paramref name="at"/> 秒的底圖、天氣與場邊的彩色地板，不播轉場。</summary>
        protected void ShowStage(double at)
        {
            var stage = M10SSchedule.StageAt(at);
            PlayMapEffect(0x00, (uint)stage.Save << 16 | stage.Save);
            // 方形場地四邊會打落的彩色地板（場地檔案 dmg_fl），開場就有〔實戰影片〕。
            PlayMapEffect(0x01, 0x00010001);
            ChangeSky(stage.Weather, 0);
        }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(uint action, SimActor target = null, SimActor boss = null)
        {
            boss = boss ?? Boss;
            if (Finished || boss.Entity.Hp == 0)
                return;
            TurnForCast(boss);
            // 鬥志昂揚由兩隻首領自己打到全隊，其他招式的傷害由輔助施法者放〔FF Logs〕。
            boss.Cast(action == 46520 || action == 46521 ? Plain(action) : Silent(action), target);
        }

        // 解說員 Metem，不在場上，只用名稱編號。
        private static readonly Simulant.Simulation.Runtime.EntityDef Commentator = new Simulant.Simulation.Runtime.EntityDef(0, 13066, 100);

        protected void Say(uint row, bool commentator)
        {
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（{(commentator ? "解說員" : "首領")}）");
            if (commentator)
                ShowDialogue(row, Commentator);
            else
            {
                var speaker = BlueRows.Contains(row) ? Blue : Red;
                // 深藍在 87.6 秒先說話、87.9 秒才入場。場外臺詞不綁定遠處的待命模型。
                if (speaker.StayHidden)
                    ShowDialogue(row, new Simulant.Simulation.Runtime.EntityDef(0, speaker.BNpcNameId, 100));
                else
                    ShowDialogue(row, speaker);
            }
        }
    }
}
