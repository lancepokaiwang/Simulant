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
    /// <summary>繁中服分支：本體一運。兩次火、暗、扇形分身，第一次吃到暗的人第二次吃火。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class LordReplication : LordPreset
    {
        internal override LordSection Section => LordSection.Replication;
        public override string Name => "本體 1 開場與一運";
        public override string Description => "本體開場、自我複製與第一次雙重飛踢。\n\n" +
            "・第一次四個分身：火打最近的 1 人（2 人分攤）、暗打最近的 2 人（各一圈，同組兩人一起吃）、扇形前後各一道。西北 MT／D3、東北 D2／H2、西南 D1／H1、東南 ST／D4，近戰與坦克站近、遠程與補師站遠。\n" +
            "・接著迴旋蛇踢，看首領朝哪邊，躲到背後。\n" +
            "・第二次八個分身：第一次吃到暗的四人去火那邊兩兩分攤，其他四人各自吃一個暗。扇形方向和第一次相同，遠程走扇形沒打到的軸。\n" +
            "・身上有火或暗的耐性降低時又吃到同一種會陣亡。\n" +
            "・雙重飛踢：第一刀由被點名的坦克單獨開無敵（選項可改成雙坦分攤），其他人在背後；首領轉向後第二刀打半場，接著仇恨前兩名各吃一個大圈。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(), SobatOption() };

        private const ushort Fire = 2937, Dark = 3323;
        // 分身的編號：第一次是 0 火、1 暗、2 與 3 扇；分裂後依 SecondClones 的順序對應。
        private static readonly int[] Split = { 0, 4, 1, 5, 2, 3, 6, 7 };

        private double Vertical => Rolled.ScourgeVertical ? 0 : -Math.PI / 2; // 南北扇的分身面南、東西扇的面西〔cactbot〕

        protected override void Build(SimTimeline timeline)
        {
            var first = LordData.FirstClones(Rolled.ScourgeOnNorthSouth, Rolled.FireFirst);
            var second = LordData.SecondClones(Rolled.FireEast, Rolled.FireSouth);
            double Facing(int kind, Vector2 position) => kind < 2 ? HeadingOf(position, LordData.Center) : Vertical;

            timeline.At(0.6, Gather, "開場站位");
            timeline.At(T(LordSchedule.CloneCast) - 2.3, () =>
            {
                if (!Finished)
                    Jump(Boss, 46297, LordData.Center, Boss.Heading, EnmityFollowMode.FacingOnly);
            }, "首領回場中");
            timeline.At(T(LordSchedule.CloneCast), () => BossCast(46296), "自我複製讀條");
            timeline.At(T(LordSchedule.ClonesAppear), () =>
            {
                for (var i = 0; i < 4; i++)
                    ShowClone(i, first[i], Facing(i, first[i]));
            }, "四個分身出現");
            timeline.At(T(LordSchedule.ClonesAppear) + 1.5, () => MoveAll(slot => Spot(LordData.FirstSpot(slot, Rolled.ScourgeOnNorthSouth), 0.2f),
                (T(LordSchedule.FirstCast) - 4, T(LordSchedule.FirstCast) + 1), T(LordSchedule.FirstDark) + 0.1, urgent: true), "第一次站位");
            AddWave(timeline, "一運第一次", LordSchedule.FirstCast, LordSchedule.FirstFire, LordSchedule.FirstScourge, LordSchedule.FirstDark,
                new[] { (0, first[0]) }, new[] { (1, first[1]) }, new[] { (2, first[2]), (3, first[3]) }, shared: true);
            AddKick(timeline, T(LordSchedule.FirstKick), T(LordSchedule.FirstKickHit), T(LordSchedule.FirstDark) + 0.2, () => LordData.Center);
            timeline.At(T(LordSchedule.FirstKickHit) + 0.5, Gather, "回到場中");

            timeline.At(T(LordSchedule.SplitCasters), () => SplitClones(first, second, 0, 4, Facing), "火暗分身分裂");
            timeline.At(T(LordSchedule.SplitFans), () => SplitClones(first, second, 4, 8, Facing), "扇形分身分裂");
            timeline.At(T(LordSchedule.SplitFans) + 0.8, () => MoveAll(slot => Spot(
                    LordData.SecondSpot(slot, Scene.Party[slot].HasStatus(new StatusDef(Dark)), Rolled.ScourgeVertical, Rolled.FireEast, Rolled.FireSouth), 0.15f),
                (T(LordSchedule.SecondCast) + 0.3, T(LordSchedule.SecondFire) - 0.9), T(LordSchedule.SecondDark) + 0.1, urgent: true), "第二次站位");
            AddWave(timeline, "一運第二次", LordSchedule.SecondCast, LordSchedule.SecondFire, LordSchedule.SecondScourge, LordSchedule.SecondDark,
                new[] { (Split[0], second[0]), (Split[1], second[1]) }, new[] { (Split[2], second[2]), (Split[3], second[3]) },
                Enumerable.Range(4, 4).Select(i => (Split[i], second[i])).ToArray(), shared: false);
            timeline.At(T(LordSchedule.SecondDark) + 0.3, Gather, "回到場中");
            timeline.At(T(LordSchedule.SecondDark) + 0.8, () => HideClones(Enumerable.Range(0, 8)), "分身消失");
        }

        private void SplitClones(Vector2[] first, Vector2[] second, int from, int to, Func<int, Vector2, double> facing)
        {
            for (var i = from; i < to; i++)
            {
                var index = Split[i];
                // 新的分身從同一種的舊分身身上分出來。
                var parent = i < 2 ? 0 : i < 4 ? 1 : i % 2 == 0 ? 2 : 3;
                var kind = Math.Min(parent, 2);
                if (index >= 4)
                    ShowClone(index, first[parent], facing(kind, first[parent]));
                Gesture(Scene.Clones[index], 46297);
                SlideClone(index, second[i]);
            }
        }

        private void AddWave(SimTimeline timeline, string name, double cast, double fire, double scourge, double dark,
            (int Clone, Vector2 Position)[] fires, (int Clone, Vector2 Position)[] darks, (int Clone, Vector2 Position)[] scourges, bool shared)
        {
            timeline.At(T(cast), () =>
            {
                foreach (var (clone, _) in fires)
                    CloneCast(clone, 46301);
                foreach (var (clone, _) in darks)
                    CloneCast(clone, 46303);
                foreach (var (clone, _) in scourges)
                    CloneCast(clone, Rolled.ScourgeVertical ? 46298u : 46299u);
            }, name + "讀條");
            timeline.At(T(fire), () =>
            {
                if (Finished)
                    return;
                var shots = fires.Select(item => (item.Clone, Target: ByDistance(AliveSlots, item.Position).DefaultIfEmpty(-1).First())).Where(shot => shot.Target >= 0)
                    .Select(shot => (shot.Target, Hit: BurstOn(46302, shot.Target, LordData.SlamRadius, Scene.Clones[shot.Clone]))).ToArray();
                foreach (var shot in shots)
                    RequireShare(name + "天頂猛擊", shot.Hit, 2);
                Mark(name + "天頂猛擊", shots.SelectMany(shot => shot.Hit), Fire, 25);
            }, name + "天頂猛擊判定");
            timeline.At(T(scourge), () =>
            {
                if (!Finished)
                    PunishStruck(name + "有翼災變", scourges.SelectMany(item => new[] { 0, Math.PI }
                        .SelectMany(turn => Fan(46300, item.Position, Vertical + turn, LordData.ScourgeLength, LordData.ScourgeDegrees))).ToArray());
            }, name + "有翼災變判定");
            timeline.At(T(dark), () =>
            {
                if (Finished)
                    return;
                var shots = darks.SelectMany(item => ByDistance(AliveSlots, item.Position).Take(2))
                    .Select(target => (Target: target, Hit: BurstOn(46304, target, LordData.MagicRadius))).ToArray();
                // 第一次每個圈連同組的人一起打；兩個圈疊在一起、或第二次波及別人才算失誤。
                if (shared)
                    PunishStruck(name + "強力魔法", shots.SelectMany(shot => shot.Hit).GroupBy(slot => slot).Where(group => group.Count() > 1).Select(group => group.Key), HitPenalty.DamageDown, "兩個圈重疊");
                else
                    Protean(name + "強力魔法", shots);
                Mark(name + "強力魔法", shots.SelectMany(shot => shot.Hit), Dark, 24);
            }, name + "強力魔法判定");
        }

        /// <summary>給耐性降低；身上已經有同一種的人陣亡（規則 2）。</summary>
        private void Mark(string name, IEnumerable<int> hit, ushort status, float seconds)
        {
            foreach (var slot in hit.Where(IsAlive).Distinct().ToArray())
                if (Scene.Party[slot].HasStatus(new StatusDef(status)))
                    Punish(MechanicError.Rule(name, new[] { slot }, "身上還有同一種耐性降低").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.Death);
                else
                    Scene.Party[slot].SetStatus(status, seconds, 0, Boss);
        }
    }
}
