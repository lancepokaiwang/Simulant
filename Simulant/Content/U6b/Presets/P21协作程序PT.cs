using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using static Simulant.Content.U6b.Scene;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从协作程序 PT 起读到双子交换形态并恢复可选中。</summary>
    [PhaseSelectionOrder(2.1)]
    internal sealed partial class P21协作程序PT : U6bPreset
    {
        public override string Name => "P2-1 協作程式 PT";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 26);
        public override PhaseData Phase => Scene.P2;
        public override string Description =>
            "開場橫向排隊。遠近線時隊友會模仿你的錯誤站位，或故意站在容錯低的位置。請自行站準，如遠線貼邊，而不是跟隨隊友跑動。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            PriorityOption(),
            AutoMarkByPriorityOption(),
            EqualGroupsOption(),
            GlitchLinkDistanceOption(),
            WeaponTypeOptionM(),
            WeaponTypeOptionF()
        };

        internal const double EndAt = 34.65;
        protected override int HelperCount => 16;
        protected override string TriggernometryInitLog => "U6b:P21";

        protected override void PrepareBosses() => Scene.PrepareTwins(entrance: false);

        internal override SimPosition InitialPartyPosition(int slot) => TwinPosition(slot);

        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Priority = options.Read(nameof(Priority), PrioHTDH);
            AutoMarkByPriority = options.Read(nameof(AutoMarkByPriority), false);
            EqualGroups = options.Read(nameof(EqualGroups), DefaultEqualGroups);
            WeaponM = WeaponTypeM.Random.ResolveRandom(Random);
            WeaponF = WeaponTypeF.Random.ResolveRandom(Random);
            LinkDistance = Glitch.Random.ResolveRandom(Random);
        }

        internal override SimTimeline BuildExercise()
        {
            return new SimTimeline()
                .At(0, () => Scene.StartP2Combat(false), "雙子可選中")
                .At(0, BuildMechanic())
                .At(EndAt, () => Scene.StartP2Combat(true), "雙子交換形態後落地")
                .At(EndAt, Complete, "一運結束");
        }

        /// <summary>协作程序 PT。先躲男女分身，再以眼睛为北分散，最后以距场中 13 米的本体 M 为北击退分摊。</summary>
        internal SimTimeline BuildMechanic()
        {
            _eyeDir8 = Random.Next(8);
            _maleDir8 = Random.Next(8);
            _femaleDirN8 = Random.Next(8);
            DrawSynergy();

            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.OmegaM2F.Cast(Actions.协作程序PT_M), "協作程式 PT（M）");
            timeline.At(0, () => Scene.OmegaF2M.Cast(Actions.协作程序PT_F), "協作程式 PT（F）");
            timeline.At(0, () => MoveAll(SynergyQueue, 3, 8.3, urgent: true), "排隊確認索尼標記");
            timeline.At(0.45, SpawnSynergyClones, "生成一運分身");
            timeline.At(6.1, StartSynergy, "眼睛、故障和四對索尼線");
            timeline.At(6.25, HideTwins, "雙子隱去");
            timeline.At(8.2, PlaceSynergyClones, "雙子與分身定位、持械");
            timeline.At(8.3, RevealSynergyClones, "雙子與第一對分身登場");
            timeline.At(11.95, CastSynergyClones, "男女分身同時起讀");
            timeline.At(13.6, SpreadForEye, "分散準備歐米茄烈炎");
            timeline.At(14.3, RevealMen, "四名劍擊分身登場");
            timeline.At(16.1, () => Scene.PlayMapEffect(EyeSlot, 0x80), "光學射線預兆");
            timeline.At(16.65, HideSynergyClones, "第一對分身退場");
            if (!Far)
                timeline.At(17.9, MirrorPartnerForEye, "中線沿眼睛軸映象跟隨");
            timeline.At(18.85, () => Scene.PlayMapEffect(EyeSlot, 0x1000, 1), "光學射線發射");
            timeline.At(18.95, () => 光学射线F.Cast(this, Scene.OpticalUnit), "光學射線 F");
            timeline.At(19.9, ResolveFlames, "歐米茄烈炎分散");
            Sony.AddGlitchChecks(this, timeline, 19.9, _synergyOrder, Far, "歐米茄烈炎");
            timeline.At(20.75, AssignSpotlights, "聚光燈點名與換位");
            timeline.At(24.95, () => Scene.PlayMapEffect(EyeSlot, 8), "眼睛消失");
            timeline.At(27.05, () => Scene.OmegaM2F.Execute(Actions.能量放出.OnKnockback(FollowForSpotlights)), "能量放出");
            timeline.At(29.1, () => ClearPriorityMarks(SynergyMarks), "清除索尼分組標記");
            timeline.At(29.95, CastFiveSlashes, "五發劍擊");
            timeline.At(31.4, ResolveSpotlights, "聚光燈分攤");
            Sony.AddGlitchChecks(this, timeline, 31.4, _synergyOrder, Far, "聚光燈");
            timeline.At(31.75, () => MoveAll(SimPosition.Ellipse(Center, 5), (33.05, 34.6), 34.75), "聚光燈後回中");
            timeline.At(34.6, HideMen, "劍擊分身退場");
            BuildTwinTransformation(timeline);
            return timeline;
        }
    }
}
