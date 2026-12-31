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
    /// <summary>繁中服分支：本體四運前半。偽人、存刀、接線、隕石、光點與四拍攤圈。</summary>
    [PhaseSelectionOrder(15)]
    internal sealed class LordMemory : LordPreset
    {
        internal override LordSection Section => LordSection.Memory;
        public override string Name => "本體 4 四運前半（境中奇夢）";
        public override string Description => "境中奇夢到四拍攤圈。場地在綠色與藍色世界之間切換，上次沒解完的效果會留著。\n\n" +
            "・綠：八個偽人先正點四個或先斜點四個，記住順序與自己的方位。\n" +
            "・藍：北、南兩個分身各存一刀（一個打南北、一個打東西），中間一個存鋼鐵。\n" +
            "・綠：八個分身，正點四個同一種、斜點四個另一種。偽人在 A、B、3、4 的接攤，在 C、D、1、2 的接圈；同色一組（A1、B2、C3、D4）。\n" +
            "・藍：存下來的刀放出來。打南北的在北邊就站北側外角，在南邊就站南側外角。接著場地變成兩個平台，各四人散開吃光點，順便記塔的屬性。\n" +
            "・綠：依分身出現順序四拍攤圈。A、1、B、2 在東北，C、3、D、4 在西北；輪到大圈的人往南貼邊。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(MyDouble), "我的偽人在哪個方位", LordData.DirectionNames),
            Branch(nameof(FirstDoubles), "先出現的偽人", "正點（ABCD）", "斜點（1234）"),
            Branch(nameof(NorthCutter), "北邊分身的扇形", "打南北", "打東西"),
            Branch(nameof(SlamSource), "給攤的四個分身在", "正點", "斜點"),
            Branch(nameof(MyLight), "境中奇奧點我", "點我", "不點我")
        };

        [SimOption] public int MyDouble { get; set; }
        [SimOption] public int FirstDoubles { get; set; }
        [SimOption] public int NorthCutter { get; set; }
        [SimOption] public int SlamSource { get; set; }
        [SimOption] public int MyLight { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixOwn(MyDouble, Rolled.DreamDouble, Self);
            Rolled.CardinalFirst = Fix(FirstDoubles, Rolled.CardinalFirst);
            Rolled.NorthCutsVertical = Fix(NorthCutter, Rolled.NorthCutsVertical);
            Rolled.CardinalSlam = Fix(SlamSource, Rolled.CardinalSlam);
            Rolled.LightSupport = FixMine(MyLight, Rolled.LightSupport);
            ((LordPreset)Root).ArrangeDream();
        }

        private int DirectionOf(int slot) => Rolled.DreamDouble[slot];

        protected override void Build(SimTimeline timeline)
        {
            var vertical = Rolled.NorthCutsVertical;
            var omens = new List<(SimActor Caster, float Heading)>();
            timeline.At(T(LordSchedule.Dream[0]) + LordSchedule.RaidDelay + 0.05, EnterDream, "進入綠色世界");
            for (var i = 0; i < 4; i++)
                AddVision(timeline, i);

            timeline.At(T(262.2), () =>
            {
                if (!Finished)
                    Jump(Boss, 46297, LordData.Center, Boss.Heading, FollowMode);
            }, "首領回場中");
            timeline.At(T(LordSchedule.DreamStaging), () => BossCast(46305), "模仿細胞讀條");
            int[] cardinal = { 0, 2, 4, 6 }, diagonal = { 1, 3, 5, 7 };
            AddDoubles(timeline, () => Rolled.DreamDouble, () => Rolled.CardinalFirst ? new[] { cardinal, diagonal } : new[] { diagonal, cardinal },
                T(LordSchedule.DreamDoubles), LordSchedule.DreamDoublesGap, T(LordSchedule.DreamDoublesLock), T(LordSchedule.DreamDoublesEnd), LordWorld.Green);

            // ── 存刀 ──
            timeline.At(T(LordSchedule.CuttersCast), () => BossCast(46296), "自我複製讀條（存刀）");
            timeline.At(T(LordSchedule.CuttersAppear), () => ShowCutters(true), "三個分身出現");
            timeline.At(T(LordSchedule.CuttersPose), () =>
            {
                CloneCast(NorthCutterIndex, vertical ? 46352u : 46351u);
                CloneCast(SouthCutterIndex, vertical ? 46351u : 46352u);
                // 飛踢分身腳下的圓和兩組扇形一起亮〔實戰影片〕。
                if (!Finished && Boss.Entity.Hp > 0)
                    Scene.Clones[KickerIndex].BeginCastUntargeted(Define(46353, ActionArea.Circle(LordData.KickRadius)), new Vector3(LordData.Kicker, 0));
                omens.Clear();
                ShowCutOmen(LordData.NorthCutter, vertical, omens);
                ShowCutOmen(LordData.SouthCutter, !vertical, omens);
            }, "存刀演出");
            timeline.At(T(LordSchedule.CuttersPoseEnd), () =>
            {
                if (Finished)
                    return;
                foreach (var (caster, heading) in omens)
                    caster.ExecuteUntargeted(Silent(46354), heading);
                if (omens.Count > 0)
                    Scene.Clones[KickerIndex].ExecuteUntargeted(Silent(46353));
            }, "存刀演出結束");

            AddLines(timeline);

            // ── 放刀、隕石 ──
            timeline.At(T(LordSchedule.EightLock) + 0.1, () => MoveAll(slot => Spot(LordData.StoredCutSpot(slot, vertical), 0.3f),
                (Now + 2, T(LordSchedule.CutKick) - 0.7), T(LordSchedule.CutFans) + 0.05, urgent: true), "躲存下來的刀");
            timeline.At(T(LordSchedule.CutKick) - 0.9, () =>
            {
                Gesture(Scene.Clones[NorthCutterIndex], vertical ? 46356u : 46355u);
                Gesture(Scene.Clones[SouthCutterIndex], vertical ? 46355u : 46356u);
                Gesture(Scene.Clones[KickerIndex], 46357);
            }, "放刀起手");
            timeline.At(T(LordSchedule.CutKick), () =>
            {
                if (!Finished)
                    PunishStruck("存下來的迴旋蛇踢", Burst(48789, LordData.Kicker, LordData.KickRadius));
            }, "存下來的蛇踢判定");
            timeline.At(T(LordSchedule.CutFans), () =>
            {
                if (!Finished)
                    PunishStruck("存下來的力量噴湧", Cut(LordData.NorthCutter, vertical).Concat(Cut(LordData.SouthCutter, !vertical)).ToArray());
            }, "存下來的扇形判定");
            AddRaidwide(timeline, "隕石", 46322, T(LordSchedule.MeteorCast), T(LordSchedule.MeteorHit));

            // ── 平台與光點 ──
            timeline.At(T(LordSchedule.DownfallCast), () => BossCast(46323), "隕落讀條");
            timeline.At(T(LordSchedule.CutFans) + 0.3, () => MoveAll(slot => Spot(LordData.Platform(!LordData.WestGroup(slot)) + new Vector2(0, slot < 4 ? -2 : 2), 0.8f),
                (Now + 2, T(LordSchedule.PlatformsFirst) - 1.5), T(LordSchedule.MeteorsAppear)), "站到自己的平台");
            timeline.At(T(LordSchedule.PlatformsFirst), () => SetPlatforms(true), "場地變成兩個平台");
            timeline.At(T(LordSchedule.MeteorsAppear), () => ShowTowers(false), "八顆隕石出現");
            timeline.At(T(LordSchedule.MeteorsLower), () => MoveTowers(0x10, 0x40), "隕石降到低處");
            timeline.At(T(LordSchedule.ArcanumCast), () => BossCast(46377), "境中奇奧讀條");
            timeline.At(T(LordSchedule.MeteorsAppear) + 1, () => MoveAll(slot => Spot(LordData.TowerWaitSpot(slot), 0.3f),
                (Now + 1.5, T(LordSchedule.Arcanum) - 1),
                // 平台收起來之前不能自己走動，中間有空隙。
                T(LordSchedule.Vision[3]) + LordSchedule.VisionSwitch + 0.4), "光點散開");
            timeline.At(T(LordSchedule.Arcanum), () =>
            {
                if (Finished)
                    return;
                var shots = AliveSlots.Where(slot => LordData.IsSupport(slot) == Rolled.LightSupport).ToArray()
                    .Select(slot => (Target: slot, Hit: BurstOn(47577, slot, LordData.ArcanumRadius))).ToArray();
                Protean("境中奇奧", shots);
                foreach (var slot in shots.SelectMany(shot => shot.Hit).Where(IsAlive).Distinct())
                {
                    Lit[slot] = true;
                    Scene.Party[slot].SetStatus(LightDown, 24, 0, Boss);
                }
            }, "境中奇奧判定");
            // 給的時候是 24 秒，離開境中時就提早消失〔FF Logs：三場都是 8.0 秒〕。
            // 確認塔位後往前集合，等場地切換〔攻略：MMW〕。平台收起來之前不能走進中間的空隙。
            timeline.At(T(LordSchedule.Arcanum) + 0.5, () => MoveAll(slot => Spot(LordData.TowerGather(slot), 0.4f),
                (Now + 1.5, Now + 4), T(LordSchedule.Vision[3]) + LordSchedule.VisionSwitch + 0.4), "往首領前面集合");
            timeline.At(T(LordSchedule.Arcanum) + 8.02, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(LightDown))).ToArray())
                    Scene.Party[slot].RemoveStatus(LightDown, Boss);
            }, "光耐性降低消失");
            timeline.At(T(LordSchedule.Vision[3]) + LordSchedule.VisionSwitch, () => HideTowers(immediate: true), "塔看不見了");
            AddBeats(timeline);
            timeline.At(T(LordSchedule.Beats[3]) + LordSchedule.BeatBurst + 0.5, () =>
            {
                // 直接站換好的塔位〔攻略：MMW〕。
                MoveAll(slot => Spot(LordData.Tower(LordData.TowerOf(slot, Rolled.StoneNorthWest, Rolled.LightSupport)), 0.3f), (Now + 1.5, T(LordSchedule.EndOf(Section)) + 5), T(LordSchedule.EndOf(Section)) + 5);
            }, "回到換好的塔位");
        }

        private void ShowCutOmen(Vector2 origin, bool vertical, List<(SimActor Caster, float Heading)> omens)
        {
            if (Finished || Boss.Entity.Hp == 0)
                return;
            var action = Define(46354, ActionArea.Cone(LordData.CutLength, LordData.CutDegrees));
            foreach (var turn in new[] { 0, Math.PI })
            {
                var heading = (vertical ? 0 : Math.PI / 2) + turn;
                var caster = Helper(origin, heading);
                caster.BeginCastUntargeted(action, new Vector3(origin, 0), (float)heading);
                omens.Add((caster, (float)heading));
            }
        }

        // ── 接線 ──
        private void AddLines(SimTimeline timeline)
        {
            timeline.At(T(LordSchedule.EightCast), () => BossCast(46296), "自我複製讀條（接線）");
            for (var i = 0; i < 4; i++)
            {
                var pair = i;
                timeline.At(T(LordSchedule.EightAppear) + i * LordSchedule.EightGap, () =>
                {
                    foreach (var source in LordData.EightOrder[pair])
                        ShowEight(source, true);
                }, $"接線分身第 {i + 1} 對出現");
            }
            timeline.At(T(LordSchedule.EightAppear), () => MoveAll(slot => Spot(LordData.Direction(DirectionOf(slot), 5.5f), 0.4f),
                (Now + 2, T(LordSchedule.EightLines) - 1.5), T(LordSchedule.EightLines)), "站到自己偽人的方向");
            timeline.At(T(LordSchedule.EightLines), () => OpenLines(Enumerable.Range(0, 8).Select(source => (Scene.Clones[1 + source], LordData.EightLine(source, Rolled.CardinalSlam), Rolled.EightHolder[source],
                Enumerable.Range(0, 8).First(slot => LordData.EightSource(DirectionOf(slot), Rolled.CardinalSlam) == source))), T(LordSchedule.EightLock)), "技能線出現");
            timeline.At(T(LordSchedule.EightLock), () =>
            {
                if (Finished)
                    return;
                for (var source = 0; source < 8; source++)
                    EightHeld[source] = Scene.Party.IndexOf(Scene.Clones[1 + source].GetTether()?.Target);
                var held = LockLines();
                for (var slot = 0; slot < 8; slot++)
                    Dream[DirectionOf(slot)] = held[slot];
            }, "技能線鎖定");
            timeline.At(T(LordSchedule.EightLock) + 1.2, DropLines, "技能線收起");
        }

        // ── 四拍攤圈 ──
        private void AddBeats(SimTimeline timeline)
        {
            int[] Holders(int beat, LordLine line) => LordData.EightOrder[beat].Where(source => LordData.EightLine(source, Rolled.CardinalSlam) == line)
                .Select(source => EightHeld[source]).Where(IsAlive).Distinct().ToArray();
            for (var i = 0; i < 4; i++)
            {
                var beat = i;
                var at = T(LordSchedule.Beats[beat]);
                var burst = LordData.EightLine(LordData.EightOrder[beat][0], Rolled.CardinalSlam) == LordLine.Burst;
                var hit = at + (burst ? LordSchedule.BeatBurst : 0);
                var leave = beat == 0 ? T(LordSchedule.Vision[3]) + LordSchedule.VisionSwitch + 0.3
                    : T(LordSchedule.Beats[beat - 1]) + (burst ? 0 : LordSchedule.BeatBurst) + 0.1;
                timeline.At(leave, () => MoveAll(slot => Spot(!burst ? LordData.BeatSpot(DirectionOf(slot), false)
                        : Holders(beat, LordLine.Burst).Contains(slot) ? LordData.BeatSpot(DirectionOf(slot), true) : LordData.BeatAside(DirectionOf(slot)), 0.35f),
                    (leave + 1.5, hit - 0.8), hit + 0.05, urgent: true), $"第 {beat + 1} 拍站位");
                timeline.At(at, () =>
                {
                    if (Finished)
                        return;
                    if (!burst)
                    {
                        SlamOn($"第 {beat + 1} 拍重猛擊", 46361, LordData.EightOrder[beat].Where(source => LordData.EightLine(source, Rolled.CardinalSlam) == LordLine.Slam)
                            .Select(source => (Scene.Clones[1 + source], EightHeld[source])).GroupBy(shot => shot.Item2).Select(group => group.First()));
                        return;
                    }
                    foreach (var source in LordData.EightOrder[beat])
                        Gesture(Scene.Clones[1 + source], 46359);
                }, $"第 {beat + 1} 拍");
                // 每一拍出招的兩個分身各自融化〔實戰影片〕。
                timeline.At(at + 3.65, () => MeltClones(LordData.EightOrder[beat].Select(source => 1 + source)), $"第 {beat + 1} 拍的分身融化");
                if (burst)
                    timeline.At(hit, () => BurstsOn($"第 {beat + 1} 拍魔力爆發", 46360, Holders(beat, LordLine.Burst)), $"第 {beat + 1} 拍大圈判定");
            }
        }
    }
}
