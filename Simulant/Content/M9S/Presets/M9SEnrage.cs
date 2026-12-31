using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Entity;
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

namespace Simulant.Content.M9S.Presets
{
    internal enum M9SEnding
    {
        KillDuringEnrage, Wipe
    }

    /// <summary>繁中服分支：殘暴之雨、第三次蝙蝠踐踏、半月斬、硬核、血腥抓撓、貪渴、第三次群體殺戮到狂暴。</summary>
    [PhaseSelectionOrder(12)]
    internal sealed class M9SEnrage : M9SBats
    {
        internal override M9SSection Section => M9SSection.Enrage;
        public override string Name => "12 最後的蝙蝠踐踏到狂暴";
        public override string Description => "殘暴之雨（五次），第三次蝙蝠踐踏接大範圍半月斬，大範圍硬核與粉碎脈衝，沒有蝙蝠的血腥抓撓，貪渴，第三次群體殺戮，最後是狂暴。\n\n" +
            "狂暴讀條 10 秒，讀完後 1.1 秒全滅的時間取自 cactbot，紀錄都在讀條結束前後擊殺。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            PatternOption(nameof(Pattern)),
            new ComboBoxOption<M9SEnding>(nameof(Ending), "結尾", M9SEnding.KillDuringEnrage, new Map<M9SEnding>
            {
                [M9SEnding.KillDuringEnrage] = "狂暴讀條中擊倒首領",
                [M9SEnding.Wipe] = "狂暴讀完，全滅"
            }, "勾選「依傷害輸出扣血」時不看這個選項：血量打完就擊倒，狂暴讀完還沒倒就全滅。後半完整與整場完整也沿用這個選項。"),
            TurnOption(nameof(Turn)),
            HalfMoonOption(nameof(HalfMoon)),
            ScratchOption(nameof(ScratchStart), "血腥抓撓")
        };

        [SimOption] public int Turn { get; set; }
        [SimOption] public int HalfMoon { get; set; }
        [SimOption] public int ScratchStart { get; set; }
        [SimOption] public M9SBatPattern Pattern { get; set; }
        [SimOption] public M9SEnding Ending { get; set; }
        protected override M9SBatPattern SelectedPattern => Pattern;
        protected override int SelectedTurn => Turn;
        protected override double Stomp => M9SSchedule.VampStomp3;

        private bool _leftFirst, _shifted;

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _leftFirst = Fix(HalfMoon, Random.Next(2) == 0);
            _shifted = Fix(ScratchStart, Random.Next(2) == 0);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddBrutalRain(timeline, T(M9SSchedule.Rain3), T(M9SSchedule.Rain3Hit), new Vector2(100, 105));
            AddBats(timeline);
            AddHalfMoon(timeline, T(M9SSchedule.HalfMoon6), null, _leftFirst, null);
            AddHardcore(timeline, T(M9SSchedule.Hardcore3), T(M9SSchedule.Hardcore3Hit));
            timeline.At(T(M9SSchedule.Hardcore3Hit) + 0.15, () => MoveAll(slot => Spot(slot == 0 ? new Vector2(100, 94) : new Vector2(98, 101), 0.6f),
                T(M9SSchedule.Pulse4), T(M9SSchedule.Pulse4) + 0.2, urgent: true), "集合放粉碎脈衝");
            AddPulse(timeline, T(M9SSchedule.Pulse4), Center);

            var path = DeathmatchData.Solve(180, null, _shifted);
            AddScratch(timeline, T(M9SSchedule.Scratch3), _shifted, (_, index) => CellData.At(path[index], DeathmatchData.StandDistance));
            AddThirst(timeline, T(M9SSchedule.Thirst2), T(M9SSchedule.Thirst2Hit));
            AddMassSlaughter(timeline, T(M9SSchedule.MassSlaughter3), T(M9SSchedule.MassSlaughter3Hit), clears: true);

            timeline.At(T(M9SSchedule.MassSlaughter3Hit) + 0.13, OverSatisfy, "滿足變成過度滿足");
            timeline.At(T(M9SSchedule.Enrage), () => BossCast(Plain(45934)), "狂暴讀條");
            if (!DamageActive && Ending == M9SEnding.KillDuringEnrage)
                timeline.At(T(M9SSchedule.Enrage) + 9, () =>
                {
                    _host.LogSim("首領在狂暴讀條中被擊倒。");
                    Boss.SetTargetable(false);
                    Boss.TakeDamage(uint.MaxValue);
                    Victory();
                }, "擊倒首領");
            else
                timeline.At(T(M9SSchedule.EnrageHit), () =>
                {
                    if (Finished)
                        return;
                    // 規則 1：狂暴時間到，全員陣亡。
                    Raidwide(45937);
                    Kill(AliveSlots.ToArray(), "狂暴");
                }, "狂暴");
        }
    }
}
