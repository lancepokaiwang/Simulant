using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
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
        protected override uint BossNameId => Scene.RedNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnRed(ready);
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

        protected sealed override void BossDowned(SimActor boss) => Defeat(boss);

        protected sealed override void BossDefeated()
        {
            _host.LogSim("兩隻首領都被擊倒。");
            Defeat(Red);
            Defeat(Blue);
            Complete();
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
                ScheduleAtOrNow(-3, () => EnterSection(Section), "準備首領");
            Poll(FireInterval, CheckFire, "地上的火");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var (at, row, commentator) in M10SSchedule.Dialogue)
                if (at >= M10SSchedule.StartOf(Section) && at < M10SSchedule.EndOf(Section))
                    timeline.At(T(at), () => Say(row, commentator), "臺詞");
            Build(timeline);
            if (!Embedded)
                timeline.At(T(M10SSchedule.EndOf(Section)), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(uint action, SimActor target = null, SimActor boss = null)
        {
            if (!Finished && (boss ?? Boss).Entity.Hp > 0)
                (boss ?? Boss).Cast(new ActionDef(action), target);
        }

        // 解說員 Metem，不在場上，只用名稱編號。
        private static readonly Simulant.Simulation.Runtime.EntityDef Commentator = new Simulant.Simulation.Runtime.EntityDef(0, 13066, 100);

        private void Say(uint row, bool commentator)
        {
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（{(commentator ? "解說員" : "首領")}）");
            if (commentator)
                ShowDialogue(row, Commentator);
            else
                ShowDialogue(row, BlueRows.Contains(row) ? Blue : Red);
        }

        // ── 地上的火 ──
        // 踩到火會有灼傷，離開就消失；約 2 秒後第一次扣血，未減傷約 15 萬到 18 萬〔FF Logs〕。
        private const ushort BurnStatus = 3065;
        private const float BurnSeconds = 9999;
        private const double FireInterval = 0.1;
        // 兩次扣血（間隔 3 秒）會超過非坦克的血量，連續站這麼久就陣亡〔推論〕。
        private const double DeadlyFireSeconds = 5;

        private sealed class Fire
        {
            internal string Name;
            internal Func<Vector2, bool> Contains;
            internal double ActiveAt;
            internal EventObject Object;
        }

        private readonly List<Fire> _fires = new List<Fire>();
        private readonly double[] _burning = new double[8];
        private readonly bool[] _inFire = new bool[8];
        private byte _nextFireObject;

        /// <summary>
        /// 在地上留下火。畫面立刻出現，<paramref name="delay"/> 秒後踩到才算；實戰是出現多久後開始有傷害沒有資料，
        /// 用紀錄裡放火的人都來得及離開、沒有灼傷的時間〔自訂〕。
        /// </summary>
        protected void AddFire(string name, uint objectId, Vector2 position, double heading, double delay, Func<Vector2, bool> contains)
        {
            if (Finished)
                return;
            var fire = new Fire { Name = name, Contains = contains, ActiveAt = Scheduler.ElapsedSeconds + delay };
            try
            {
                fire.Object = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    // 消退中的舊火還佔著編號，所以輪流使用，不從頭開始。
                    Index = (byte)(Top._nextFireObject++ % 40),
                    BaseId = objectId,
                    EventId = Scene.EntityManager.DirectorId,
                    Pos = new Vector3(position, 0),
                    Heading = (float)heading
                });
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                _host.LogWarning($"「{name}」的場地物件生成失敗（{error.Message}），判定仍然有效。");
            }
            Top._fires.Add(fire);
        }

        /// <summary>鬥志昂揚清掉場上所有的火。</summary>
        protected void ClearFires()
        {
            foreach (var fire in Top._fires.Where(fire => fire.Object != null))
            {
                try
                {
                    // 事件狀態 7 是消退〔BossMod〕，播完再刪；演出多久是〔自訂〕。
                    Scene.RemoveEObj(fire.Object, 7, 1.5, $"刪除「{fire.Name}」的火");
                }
                catch (InvalidOperationException error)
                {
                    _host.LogVerbose($"「{fire.Name}」刪除失敗（{error.Message}）。");
                }
            }
            Top._fires.Clear();
        }

        private bool NearFire(Vector2 position)
        {
            var around = new[] { position, position + new Vector2(1, 0), position - new Vector2(1, 0), position + new Vector2(0, 1), position - new Vector2(0, 1) };
            return Top._fires.ToArray().Any(fire => around.Any(fire.Contains));
        }

        private bool CheckFire()
        {
            if (Finished)
                return false;
            foreach (var slot in AliveSlots.ToArray())
            {
                var actor = Scene.Party[slot];
                var fire = _fires.FirstOrDefault(item => Scheduler.ElapsedSeconds >= item.ActiveAt && item.Contains(actor.JudgementPosition));
                if (fire != null && !_inFire[slot])
                {
                    _burning[slot] = 0;
                    actor.SetStatus(BurnStatus, BurnSeconds, 0, Boss);
                    Report(MechanicError.Rule("地上的火", new[] { slot }, $"站在{fire.Name}留下的火裡").WithAttribution(new[] { slot }));
                }
                else if (fire == null && _inFire[slot])
                    actor.RemoveStatus(BurnStatus, Boss);
                _inFire[slot] = fire != null;
                if (fire != null && (_burning[slot] += FireInterval) >= DeadlyFireSeconds)
                    Kill(new[] { slot }, "地上的火");
            }
            return true;
        }
    }
}
