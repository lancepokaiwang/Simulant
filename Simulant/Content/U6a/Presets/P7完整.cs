using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6a.Presets
{
    [PhaseSelectionOrder(7.9)]
    internal sealed class P7完整 : U6aPreset
    {
        public override string Name => "P7 完整階段";
        public override string Description => "從異史終結開始，連續練習百京核爆劍、死亡輪迴劍、十億核爆劍及八組三劍一體。下方各段的解法與接刀順序會和單一機制練習同步。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(PlayEnrage), "直至無盡頓悟劍狂暴結算", false)
        };

        // 本体血量曲线以异史终结结算为零点。
        private static readonly SimHealthTrack Health = new SimHealthTrack(
            (0, Scene.BossMaxHp), (9.970, 12_175_509), (21.977, 11_321_577), (33.991, 10_623_101),
            (46.029, 10_061_470), (58.155, 9_390_511), (70.181, 8_935_917), (82.256, 7_953_291),
            (94.281, 6_728_817), (106.391, 6_166_753), (118.752, 5_671_416), (130.877, 5_101_518),
            (143.000, 4_522_207), (155.104, 3_954_732), (167.116, 3_351_555), (179.289, 2_715_641),
            (191.332, 2_191_144), (203.357, 1_213_326), (215.450, 373_061), (222.554, 8_005));
        private int _world;
        private bool _openingMusic;

        [SimOption] public bool PlayEnrage { get; set; }

        protected override Vector2 InitialBossPosition => Center + new Vector2(0, -12);
        protected override bool InitialBossTargetable => false;

        public P7完整() : base(10)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            if (!PlayEnrage)
                timeline.At(0, () => Health.Play(Scene.Thordan, Origin), "開始回放本體血量");

            // 时间轴从异史终结结算开始。
            timeline.At(0, () =>
            {
                _world = _host.WorldGeneration;
                _openingMusic = true;
                _host.EnvironmentService.SetBgm(1);
                Scene.PointEffect(2, ActionId.异史终结, Center + new Vector2(0, -12), Scene.Party);
            }, "異史終結");
            timeline.At(4.939, () => Scene.Thordan.ActorSetPos(new Vector3(Center, 0), 0), "龍威騎神托爾丹回中");
            timeline.At(8.992, () => Scene.Thordan.SetTargetable(true), "龍威騎神托爾丹可選中");
            timeline.At(9.074, () => Scene.Thordan.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43), "階段開場演出");
            timeline.At(12.059, RestoreOpeningMusic, "切換至 P7 戰鬥音樂");

            var configuration = _host.Configuration;
            // 三段的接刀欄位同名，須按機制分開保存。舊錄影無設定時仍照原方式讀取單練值。
            var playback = Simulant.SimReplay.ReplayPlayback.Current != null;
            T Setting<T>(SimPresetBase source, string property, T original)
                => ReplayableSetting(source.GetType().Name + "." + property,
                    playback ? original : MechanicOptions.Read(configuration, source, property, original));

            var fire = new P71百京核爆剑();
            var tower = new P72死亡轮回剑();
            var giga = new P73十亿核爆剑();
            var exaflare = configuration.OptionsFor<P71百京核爆剑>();
            var akhMorn = configuration.OptionsFor<P72死亡轮回剑>();
            var gigaflare = configuration.OptionsFor<P73十亿核爆剑>();
            var fireStrategy = Setting(fire, nameof(fire.FireStrategy),
                exaflare.Read(nameof(fire.FireStrategy), P71百京核爆剑.DefaultFireStrategy));
            var towerGroups = Setting(tower, nameof(tower.TowerGroups),
                akhMorn.Read(nameof(tower.TowerGroups), P72死亡轮回剑.DefaultTowerGroups));
            var baitOrders = new[]
            {
                Setting(fire, nameof(BaitOrder), exaflare.Read(nameof(BaitOrder), DefaultBaitOrder)),
                Setting(tower, nameof(BaitOrder), akhMorn.Read(nameof(BaitOrder), DefaultBaitOrder)),
                Setting(giga, nameof(BaitOrder), gigaflare.Read(nameof(BaitOrder), DefaultBaitOrder))
            };

            var starts = new[] { 13.275, 34.404, 58.966, 92.133, 113.388, 138.839, 172.075, 193.222 };
            var trinity = new[] { 28.461, 52.980, 86.118, 107.314, 132.849, 165.985, 187.217, 213.755 };
            for (var i = 0; i < starts.Length; i++)
            {
                var start = starts[i];
                var occurrence = i / 3 + 1;
                switch (i % 3)
                {
                    case 0:
                        timeline.At(start, () => Play(P71百京核爆剑.BuildRound(this, start, occurrence, Scene.MainTankDirection, fireStrategy)),
                            $"第 {occurrence} 輪百京核爆劍");
                        break;
                    case 1:
                        timeline.At(start, () => Play(P72死亡轮回剑.BuildRound(this, start, occurrence, Scene.MainTankDirection, towerGroups)),
                            $"第 {occurrence} 輪死亡輪迴劍");
                        break;
                    case 2:
                        timeline.At(start, () => Play(P73十亿核爆剑.BuildRound(this, start, occurrence, Scene.MainTankDirection)),
                            $"第 {occurrence} 輪十億核爆劍");
                        break;
                }
                Trinity.Add(timeline, baitOrders[i % 3], i, trinity[i], i % 3 == 0 ? start + 12.64 : 0);
            }

            const double enrage = 219.828;
            timeline.At(enrage, () => Play(BuildEnrage(enrage)), "無盡頓悟劍");
            if (PlayEnrage)
                return timeline;
            timeline.At(222.722, () =>
            {
                Scene.Thordan.StopCasting();
                for (var i = 0; i < 3; i++)
                    Scene.Helpers[i].StopCasting();
                Scene.Thordan.Entity.SetNetworkVitals(0);
                Scene.Thordan.ActorControl(ActorControlCategory.DeathAnimation);
                Scene.Thordan.ActorControl(ActorControlCategory.SetStatus, 2);
                Scene.Thordan.SetTargetable(false);
                Scene.SetCombatTarget(null);
            }, "擊敗龍威騎神托爾丹");
            Finish(timeline, 224);
            return timeline;
        }

        private SimTimeline BuildEnrage(double start)
        {
            var timeline = new SimTimeline();
            var front = Scene.MainTankDirection;
            var centers = P7SwordDirections(front).Select(SwordCenter).ToArray();
            var actions = new[] { ActionId.无尽顿悟剑_左塔, ActionId.无尽顿悟剑_右塔, ActionId.无尽顿悟剑_后塔 };
            timeline.At(0, () =>
            {
                Scene.CastBoss(ActionId.无尽顿悟剑_读条, 9.7f, front);
                for (var i = 0; i < 3; i++)
                    Scene.CastAt(i, actions[i], centers[i], 0, 10.4f);
            }, "無盡頓悟劍讀條");
            if (!PlayEnrage)
                return timeline;

            var firstSoakers = new[] { 2, 3, 4 };
            var secondSoakers = new[] { 5, 6, 7 };
            var spent = new HashSet<SimActor>();

            timeline.At(0.93, () =>
            {
                for (var i = 0; i < firstSoakers.Length; i++)
                    Move(firstSoakers[i], SimPosition.Ellipse(centers[i], 0.22f), start + 10.44, start + 10.90);
                foreach (var slot in Slots.Except(firstSoakers))
                    Move(slot, SimPosition.Ellipse(Center, 0.22f), start + 10.44, start + 13.92);
            }, "無盡頓悟劍安排三座單人塔");
            timeline.At(9.99, () => Scene.BossEffect(ActionId.无尽顿悟剑_读条, front), "無盡頓悟劍起手");
            timeline.At(10.69, () =>
            {
                var snapshot = PartySnapshot.Capture(Scene.Party);
                for (var i = 0; i < centers.Length; i++)
                    HitEnrageTower(snapshot, i, actions[i]);
            }, "無盡頓悟劍三塔結算");
            timeline.At(10.8, () =>
            {
                for (var i = 0; i < secondSoakers.Length; i++)
                    Move(secondSoakers[i], SimPosition.Ellipse(centers[i], 0.22f), start + 13.68, start + 13.98);
            }, "無盡頓悟劍安排後續踩塔");
            var pulses = new[] { (Swing: 13.11, Hit: 13.92, Blast: 14.99), (Swing: 16.16, Hit: 16.97, Blast: 18.05) };
            for (var pulse = 0; pulse < pulses.Length; pulse++)
            {
                var timing = pulses[pulse];
                var final = pulse == pulses.Length - 1;
                var empty = new List<int>();
                timeline.At(timing.Swing, () => Scene.BossEffect(ActionId.无尽顿悟剑_挥剑, front), "無盡頓悟劍揮劍");
                timeline.At(timing.Hit, () =>
                {
                    var snapshot = PartySnapshot.Capture(Scene.Party);
                    for (var i = 0; i < centers.Length; i++)
                        if (!HitEnrageTower(snapshot, i, ActionId.无尽顿悟剑_塔内攻击))
                            empty.Add(i);
                }, "無盡頓悟劍塔內攻擊");
                timeline.At(timing.Blast, () =>
                {
                    var survivors = Scene.Party.Where(actor => !spent.Contains(actor)).ToArray();
                    foreach (var i in empty)
                        Scene.PointEffect(i, ActionId.无尽顿悟剑_狂暴, centers[i], survivors);
                    if (empty.Count != 0)
                        spent.UnionWith(survivors.Where(actor => !actor.JudgementInvulnerable));
                    if (final)
                        throw new SimMechanicFailedException("無盡頓悟劍狂暴");
                }, "無盡頓悟劍漏塔結算");
            }
            return timeline;

            bool HitEnrageTower(PartySnapshot snapshot, int tower, ActionId action)
            {
                // 99999 伤害按实际踩塔者结算。倒下的队员不计入后续波次。
                var hits = snapshot.InArea(ActionArea.FromAction(action), centers[tower])
                    .Select(member => member.Actor).Where(actor => !spent.Contains(actor)).ToArray();
                Scene.PointEffect(tower, action, centers[tower], hits);
                spent.UnionWith(hits.Where(actor => !actor.JudgementInvulnerable));
                return hits.Length != 0;
            }
        }

        private void RestoreOpeningMusic()
        {
            if (_openingMusic && _world == _host.WorldGeneration)
                _host.EnvironmentService.SetBgm(Scene.P7.BGM);
            _openingMusic = false;
        }

        protected override void OnStop() => RestoreOpeningMusic();
    }
}
