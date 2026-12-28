using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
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
    /// <summary>繁中服分支：本體終盤。第三次雙重飛踢、兩次境中奇獄與狂暴。</summary>
    [PhaseSelectionOrder(16)]
    internal sealed class LordFinale : LordPreset
    {
        internal override LordSection Section => LordSection.Finale;
        public override string Name => "本體 6 終盤與狂暴";
        public override string Description => "第三次雙重飛踢，接著兩次境中奇獄（全體攻擊，首領加 4 個、8 個分身），最後狂暴。\n\n" +
            "・雙重飛踢的打法和前兩次相同。\n" +
            "・兩次境中奇獄只需要減傷與補血。\n" +
            "・狂暴讀條 10 秒，讀完全滅。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(), SobatOption(),
            new ComboBoxOption<DoorEnding>(nameof(Ending), "狂暴怎麼結束（沒有勾依輸出扣血時）", DoorEnding.Kill, new Map<DoorEnding>
            {
                [DoorEnding.Kill] = "狂暴讀條中擊倒首領", [DoorEnding.Wipe] = "狂暴讀完，全滅"
            })
        };

        [SimOption] public DoorEnding Ending { get; set; }

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(LordSchedule.FinaleCast), () => BossCast(46188), "自我複製讀條");
            timeline.At(T(LordSchedule.FinaleCast) + 5.4, () => ShowAll(0, LordData.FourClones), "四個分身出現");
            AddHell(timeline, "境中奇獄第一次", LordSchedule.HellFour, 46388, 0, 4);
            timeline.At(T(LordSchedule.HellFour) + LordSchedule.HellDelay + 1, () => HideClones(Enumerable.Range(0, 4)), "四個分身消失");
            timeline.At(T(LordSchedule.HellEight) - 3, () => ShowAll(4, LordData.EightClones), "八個分身出現");
            AddHell(timeline, "境中奇獄第二次", LordSchedule.HellEight, 46389, 4, 8);
            timeline.At(T(LordSchedule.Enrage) - 3, () =>
            {
                // 另外八個分身的位置沒有查，放在外面一圈〔自訂〕。12～15 沒出現過，0～3 先前淡出過。
                for (var i = 0; i < 8; i++)
                    ShowClone(i < 4 ? 12 + i : i - 4, LordData.Direction(i, 15), HeadingOf(LordData.Direction(i, 15), LordData.Center));
            }, "十六個分身");
            timeline.At(T(LordSchedule.Enrage), () =>
            {
                BossCast(46391);
                for (var i = 0; i < 16; i++)
                    CloneCast(i, 48833);
            }, "狂暴讀條");
            if (!DamageActive && Ending == DoorEnding.Kill)
                timeline.At(T(LordSchedule.Killed), () =>
                {
                    if (Finished)
                        return;
                    for (var i = 0; i < 16; i++)
                        Scene.Clones[i].StopCasting();
                    HideClones(Enumerable.Range(0, 16));
                    DefeatBoss();
                }, "擊倒首領");
            else
                timeline.At(T(LordSchedule.EnrageHit), () =>
                {
                    if (Finished)
                        return;
                    Raidwide(46391);
                    Kill(AliveSlots.ToArray(), "境中奇獄（狂暴）");
                }, "狂暴");
        }

        private void ShowAll(int first, (Vector2 Position, double Heading)[] places)
        {
            for (var i = 0; i < places.Length; i++)
                ShowClone(first + i, places[i].Position, places[i].Heading);
        }

        /// <summary>首領與每個分身各打一次全體。</summary>
        private void AddHell(SimTimeline timeline, string name, double cast, uint action, int first, int count)
        {
            AddRaidwide(timeline, name, 46387, T(cast), T(cast) + LordSchedule.HellDelay);
            timeline.At(T(cast), () =>
            {
                if (!Finished && Boss.Entity.Hp > 0)
                    for (var i = 0; i < count; i++)
                        Scene.Clones[first + i].BeginCast(Plain(action));
            }, name + "分身讀條");
            timeline.At(T(cast) + LordSchedule.HellDelay, () =>
            {
                if (Finished || Boss.Entity.Hp == 0)
                    return;
                for (var i = 0; i < count; i++)
                    Scene.Clones[first + i].Execute(Plain(action), hits: AliveParty);
            }, name + "分身判定");
        }
    }
}
