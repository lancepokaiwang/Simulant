using Simulant.Content.M9S.Data;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.M9S.Presets
{
    /// <summary>繁中服分支：一個段落。單獨執行是單項練習，也由前半、後半與整場依實戰時間串接。</summary>
    internal abstract class M9SSectionPreset : M9SPreset
    {
        internal abstract M9SSection Section { get; }
        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - M9SSchedule.StartOf(Section);

        protected sealed override double CombatStart => M9SSchedule.StartOf(Section);

        /// <summary>從這一段開始時的場地；前面的段落都沒有執行，要直接擺好。</summary>
        internal virtual M9SArenaShape StartShape => M9SSchedule.ShapeAt(Section);
        internal virtual int StartSatiety => M9SSchedule.SatietyAt(Section);

        protected abstract void Build(SimTimeline timeline);

        protected sealed override void SchedulePrelude()
            => ScheduleAtOrNow(-3, () =>
            {
                SetOpeningEnmity();
                SetShape(StartShape);
                AddSatiety(StartSatiety);
            }, "準備首領與場地");

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var (at, action) in M9SSchedule.AutosBetween(M9SSchedule.StartOf(Section), M9SSchedule.EndOf(Section)))
                timeline.At(T(at), () => AutoAttack(action), "首領普攻");
            foreach (var (at, row, commentator) in M9SSchedule.Dialogue)
                if (at >= M9SSchedule.StartOf(Section) && at < M9SSchedule.EndOf(Section))
                    timeline.At(T(at), () => Say(row, commentator), "臺詞");
            foreach (var (since, at) in M9SSchedule.Remarks)
                if (at >= M9SSchedule.StartOf(Section) && at < M9SSchedule.EndOf(Section))
                    AddRemark(timeline, T(Math.Max(since, M9SSchedule.StartOf(Section))), T(at));
            foreach (var at in M9SSchedule.Recenter)
                if (at >= M9SSchedule.StartOf(Section) && at < M9SSchedule.EndOf(Section))
                    timeline.At(T(at), () =>
                    {
                        Jump(Boss, 45874, Center, follow: FollowMode);
                        // 棺材機之後那次跳回來就不再轉，直到群體殺戮讀條〔FF Logs：三場〕。
                        if (at == M9SSchedule.BossToCenter)
                            HoldBoss(Boss, 3.3);
                    }, "首領跳回場中");
            // 重播從這一段接續時，前面被打到多少次沒有重演，所以把開始時的層數寫進重播檔。
            timeline.At(0, () => AddSatiety(ReplayableSetting("Satiety", Satiety) - Satiety), "記錄滿足層數");
            Build(timeline);
            if (!Embedded)
                timeline.At(T(M9SSchedule.EndOf(Section)), Complete, Name + "結束");
            return timeline;
        }
    }
}
