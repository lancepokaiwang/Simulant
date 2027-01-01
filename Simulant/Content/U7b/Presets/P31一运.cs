using Simulant.Content.U7b.ActionDefs;
using Simulant.Content.U7b.EntityDefs;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(3.1)]
    internal sealed partial class P31一运 : U7bPreset
    {
        internal enum Element
        {
            [RandomEnum(Fire, Water, Free, Free)]
            Random,
            Fire, Water, Free
        }

        internal enum Wind
        {
            [RandomEnum(Forward, Reverse)]
            Random,
            Forward, Reverse
        }

        internal enum Order
        {
            [RandomEnum(FireFirst, WaterFirst)]
            Random,
            FireFirst, WaterFirst
        }

        internal enum MahjongOffset
        {
            Follow, Clockwise, Counterclockwise
        }

        internal enum MahjongNumber
        {
            [RandomEnum(One, Two, Three, Four, Five, Six, Seven, Eight)]
            Random = -1,
            One, Two, Three, Four, Five, Six, Seven, Eight
        }

        public override string Name => "P3-1 一運";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 29);
        public override PhaseData Phase => Scene.P34;
        public override string Description =>
            "從 P3 開場至 2 暴雷結束。國服野隊逃課火解法。\n" +
            "ST、H1、D1、D2 左，MT、H2、D3、D4 右。\n" +
            "火點名面向場外 TH 左 D 右，D3 超級跳。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            Choice(nameof(BaitOffset), "麻將引導位置偏向", MahjongOffset.Follow,
                "從自己對應的直條分身正對面偏轉 22.5°。跟隨時按第二輪分身發射的旋轉方向偏轉。",
                (MahjongOffset.Follow, "跟隨第二輪轉向（國服）"), 
                (MahjongOffset.Clockwise, "固定偏順時針"),
                (MahjongOffset.Counterclockwise, "固定偏逆時針")),
            ThunderOption(nameof(Thunder1), 1, ThunderOrder.MTMT),
            ThunderOption(nameof(Thunder2), 2, ThunderOrder.MTST),
            Choice(nameof(SelfElement), "自身水火", Element.Random,
                (Element.Random, "隨機"), 
                (Element.Fire, "火"), 
                (Element.Water, "水"), 
                (Element.Free, "閒人")),
            Choice(nameof(SelfWind), "自身風", Wind.Random,
                (Wind.Random, "隨機"), 
                (Wind.Forward, "順風（背對）"), 
                (Wind.Reverse, "逆風（面對）")),
            Choice(nameof(SelfMahjong), "自身麻將序號", MahjongNumber.Random,
                (MahjongNumber.Random, "隨機"), 
                (MahjongNumber.One, "1"), 
                (MahjongNumber.Two, "2"),
                (MahjongNumber.Three, "3"), 
                (MahjongNumber.Four, "4"), 
                (MahjongNumber.Five, "5"),
                (MahjongNumber.Six, "6"), 
                (MahjongNumber.Seven, "7"), 
                (MahjongNumber.Eight, "8")),
            Choice(nameof(First), "水火順序", Order.Random,
                (Order.Random, "隨機"), 
                (Order.FireFirst, "先火"), 
                (Order.WaterFirst, "先水"))
        };

        public MahjongOffset BaitOffset { get; set; } = MahjongOffset.Follow;
        public ThunderOrder Thunder1 { get; set; } = ThunderOrder.MTMT;
        public ThunderOrder Thunder2 { get; set; } = ThunderOrder.MTST;
        public Element SelfElement { get; set; }
        public Wind SelfWind { get; set; }
        public MahjongNumber SelfMahjong { get; set; } = MahjongNumber.Random;
        public Order First { get; set; }

        protected override int HelperCount => 9;
        protected override string FormatFailure(MechanicError error) => TimedFailure("一運", error);

        private SimActor[] _clones;
        private readonly Element[] _elements = new Element[8];
        private readonly bool[] _reverse = new bool[8];
        private int _fireDirN4;

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            BaitOffset = options.Read(nameof(BaitOffset), BaitOffset);
            Thunder1 = options.Read(nameof(Thunder1), Thunder1);
            Thunder2 = options.Read(nameof(Thunder2), Thunder2);
            SelfElement = Element.Random.ResolveRandom(Random);
            SelfWind = Wind.Random.ResolveRandom(Random);
            SelfMahjong = MahjongNumber.Random.ResolveRandom(Random);
            First = Order.Random.ResolveRandom(Random);
        }

        protected override void OnStart() => StartP3(this, BeginExercise);

        internal void PrepareOpening()
        {
            _clones = Scene.EntityManager.PrepareNpcs(Enumerable.Range(0, 8).Select(_ => Npcs.凯夫卡_究极冲击波.At(Center)).ToArray());
            PositionParty(InitialPosition, Center);
        }

        private void BeginExercise()
        {
            BeginTimeline();
            var timeline = BuildMechanic();
            timeline.At(119.05, Complete, "一運結束");
            PlayFromOrigin(timeline);
        }

        internal SimTimeline BuildMechanic()
        {
            AssignElements();
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.KefkaP3.Cast(Actions.重构), "重構");
            timeline.At(4.94, ShowDuelBosses, "雙首領出現");
            timeline.At(7, EngageDuelBosses, "雙首領可選中");
            timeline.At(7, () => ShowDialogue(0x15, Scene.KefkaP3), "決戰對白");
            timeline.At(7.08, () => Scene.KefkaP3.PlayTimeline(7737), "凱夫卡消失");
            timeline.At(7.10, () => Scene.ChaosP3.Cast(Actions.决战_卡).OnHit(AssignDuelGroups), "決戰 α");
            timeline.At(7.10, () => Scene.ExdeathP3.Cast(Actions.决战_艾), "決戰 β");
            timeline.At(9.07, () => ShowDialogue(0x16, Scene.KefkaP3), "凱夫卡登場對白");
            timeline.At(9.07, () => Scene.KefkaP3.ActorSetPos(new Vector3(100, 90, 0), 0), "凱夫卡移到北側");
            timeline.At(9.15, () => Scene.KefkaP3.PlayTimeline(7747), "凱夫卡出現");
            timeline.At(11.34, () => Scene.KefkaP3.Cast(Actions.真假魔法_隐身), "凱夫卡隱身");
            timeline.At(15.08, () => Scene.KefkaP3.SetModelState(4), "隱藏凱夫卡模型");

            timeline.At(24.40, () => Scene.ChaosP3.Cast(Actions.深层痛楚).OnHit(ApplyElements), "深層痛楚");
            AddCircles(timeline);
            timeline.At(41.23, () => Scene.PlayMapEffect(0x22, 2), "眾神之像發光");
            timeline.At(41.40, () => EndDuel(Scene.ChaosP3), "解除決戰分組");
            timeline.At(41.47, CastSteel, "艾克斯迪司連線眾神之像，暴雷鋼鐵");
            timeline.At(52.42, () => Scene.PlayMapEffect(0x22, 8), "眾神之像復原");
            AddThunder(timeline, 1, 52.56, Thunder1);

            timeline.At(63.25, () => Scene.KefkaP3.Execute(Actions.真假魔法_现身), "凱夫卡現身");
            timeline.At(64.07, () => Scene.KefkaP3.SetModelState(0), "顯示凱夫卡模型");
            timeline.At(65.36, () => Scene.KefkaP3.Cast(Actions.幻化), "幻化");
            timeline.At(65.44, CastImplosion, "經緯聚爆");
            timeline.At(69.43, () => Transform(Npcs.凯夫卡_幻化), "凱夫卡變身");
            timeline.At(70.58, () => ShowDialogue(0x17, Scene.KefkaP3), "幻化對白");
            timeline.At(74.40, () => Scene.KefkaP3.ActorControl(ActorControlCategory.SetAnimationState, 0, 1), "凱夫卡抬手");
            timeline.At(79.50, () => ShowDialogue(0x18, Scene.KefkaP3), "究極衝擊波對白");
            timeline.At(84.36, () => Transform(Npcs.凯夫卡_放大), "凱夫卡放大");
            timeline.At(86.32, () => Scene.KefkaP3.ActorControl(ActorControlCategory.SetAnimationState, 0, 0), "凱夫卡收手");
            timeline.At(85.55, Jump, "本影爆碎鎖定最遠玩家");
            timeline.At(85.63, () => Scene.ExdeathP3.Cast(Actions.真空波).OnHit(VacuumWave), "真空波");
            timeline.At(98.72, () => Scene.ExdeathP3.Execute(Actions.以太连接_艾), "艾克斯迪司以太連線");
            timeline.At(98.72, () => Scene.ChaosP3.Execute(Actions.以太连接_卡), "卡奧斯以太連線");
            timeline.At(108.39, () => ShowDialogue(0x19, Scene.KefkaP3), "究極衝擊波發動對白");
            AddMahjong(timeline);
            AddThunder(timeline, 2, 110.85, Thunder2);
            AddAutoAttacks(timeline);
            BuildMovement(timeline);
            return timeline;

            void Transform(EntityDef form)
            {
                Scene.KefkaP3.BeginFormChange(form);
                Scene.KefkaP3.SetFormStatus(form);
            }
        }

        private void AddAutoAttacks(SimTimeline timeline)
        {
            foreach (var at in new[] { 13.14, 16.15, 19.19, 22.23, 30.17, 33.24, 36.25, 39.22, 42.23, 45.30, 48.28,
                51.27, 54.31, 57.35, 60.31, 63.33, 71.41, 74.40, 77.43, 80.48, 83.44, 91.46, 95.52, 98.57, 101.60, 104.58, 107.57,
                110.58, 113.69, 116.61 })
                timeline.At(at, () => Scene.ChaosP3.Execute(Actions.AutoAttack_通用, Scene.ChaosP3.GetPartyEnmityOrder()[0]), "卡奧斯普攻");
            foreach (var at in new[] { 13.22, 16.18, 19.27, 22.23, 25.20, 28.22, 31.26, 34.27, 37.31, 40.30, 60.54,
                64.58, 67.62, 70.66, 73.64, 76.66, 79.70, 82.73, 93.73, 96.69, 99.78, 102.77, 105.79, 108.77, 116.79 })
                timeline.At(at, () => Scene.ExdeathP3.Execute(Actions.AutoAttack_艾, Scene.ExdeathP3.GetPartyEnmityOrder()[0]), "艾克斯迪司普攻");
        }
    }
}
