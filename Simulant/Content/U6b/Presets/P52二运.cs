using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.EntityDefs;
using Simulant.Content.U6b.Mechanics;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Core.Environment;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U6b.Scene;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U6b.Presets
{
    /// <summary>从西格玛潜能量起读到欧米茄 F 回场，依次处理故障、波动炮、击退踩塔与第二次远近世界。</summary>
    [PhaseSelectionOrder(5.2)]
    internal sealed partial class P52二运 : P5DynamisPresetBase
    {
        internal enum TailDirection
        {
            [RandomEnum(Clockwise, Counterclockwise)]
            Random,
            Clockwise,
            Counterclockwise
        }

        public override string Name => "P5-2 二運（西格瑪）";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override string Description =>
            "國服野隊解法，可改用正米。斜米 1/2 號需注意偏下半場，且 1 靠外、2 靠內，假隊友會故意降低此容錯。為確保可練習全部情況，遠近世界點名全隨機，無優先順序。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(Diagonal), "斜米分散", true, "關閉後使用正米分散和對應頭標。"),
            Choice(nameof(SelfNumber), "初始點名", TargetNumber.Random,
                "1～3 號隨機獲得同號攻擊或鎖鏈。第四組斜米為攻擊 4 或方塊，正米為禁止 1 或禁止 2。",
                (TargetNumber.Random, "隨機"), 
                (TargetNumber.First, "1 號"), 
                (TargetNumber.Second, "2 號"), 
                (TargetNumber.Third, "3 號"),
                (TargetNumber.Fourth, "4 號（斜米）/ 禁止（正米）")),
            Choice<MarkerType?>(nameof(WorldMark), "後續點名", null,
                (null, "隨機"),
                (MarkerType.Attack1, "攻擊 1（遠傳 1）"),
                (MarkerType.Attack2, "攻擊 2（遠傳 2）"),
                (MarkerType.Attack3, "攻擊 3（近傳 1）"),
                (MarkerType.Attack4, "攻擊 4（近傳 2）"),
                (MarkerType.Bind1, "鎖鏈 1（遠世界）"),
                (MarkerType.Bind2, "鎖鏈 2（近世界）"),
                (MarkerType.Stop1, "禁止 1（閒人，引導遠鐳射）"),
                (MarkerType.Stop2, "禁止 2（閒人，引導遠鐳射）")),
            GlitchLinkDistanceOption(),
            WeaponTypeOptionF(),
            Choice(nameof(Turn), "背環鐳射", TailDirection.Random,
                (TailDirection.Random, "隨機"), 
                (TailDirection.Clockwise, "順時針"), 
                (TailDirection.Counterclockwise, "逆時針"))
        };

        internal bool Diagonal { get; set; } = true;
        internal MarkerType? WorldMark { get; set; }
        internal TailDirection Turn { get; set; }
        protected override int Operation => 2;
        protected override double EndAt => 70;
        protected override int HelperCount => 12;

        private bool Clockwise => Turn == TailDirection.Clockwise;
        private int _maleDir8;
        private int _femaleDir8;
        private double MaleNorth => _maleDir8.Dir8ToRad();
        private double FemaleNorth => _femaleDir8.Dir8ToRad();
        private SimActor _clone;
        private SimActor _body;
        private SimActor _tail;
        private readonly SimActor[] _arms = new SimActor[2];
        private int _nearWorld;
        private int _farWorld;

        /// <summary>一运结束时六人各有一层。二传两名禁止不接世界，指定分工时须让两人都带一层。</summary>
        protected override void SeedEnergy()
        {
            if (WorldMark.HasValue)
                _world = PracticeWorldGroup(WorldMark);
            var order = Random.Shuffled(AllSlots).OrderByDescending(slot => _world != null && (slot == _world[2] || slot == _world[3]));
            foreach (var slot in order.Take(6))
                SetEnergy(slot, 1);
        }

        /// <summary>完整阶段沿用分散解法，开场头标、故障、女刀和激光方向均随机。</summary>
        protected override void LoadSubPresetOptions(PresetConfiguration options)
        {
            Diagonal = options.Read(nameof(Diagonal), true);
            SelfNumber = TargetNumber.Random;
            LinkDistance = Glitch.Random.ResolveRandom(Random);
            WeaponF = WeaponTypeF.Random.ResolveRandom(Random);
            Turn = TailDirection.Random.ResolveRandom(Random);
        }

        /// <summary>所有时刻从 8014 起读算起。前半以 M 为北，后半重新抽取 F 的方位。</summary>
        internal override SimTimeline BuildMechanic()
        {
            var timeline = base.BuildMechanic();
            _maleDir8 = Random.Next(8);
            _femaleDir8 = Random.Next(8);
            var worlds = _world ?? Random.Shuffled(AllSlots);
            _farWorld = worlds[0];
            _nearWorld = worlds[1];
            DrawPairs();

            timeline.At(0.35, SpawnParts, "生成歐米茄本體、分身和部件");
            timeline.At(8, () => 远近世界.Mark(this, _nearWorld, _farWorld, 56), "二傳遠近世界");
            BuildTransformation(timeline);
            BuildSpread(timeline);
            BuildTowers(timeline);
            BuildSecondWorld(timeline);
            return timeline;
        }

        /// <summary>分身先于 M 出现在其对侧，场中的本体朝向分身。两只右臂在分散和二传时重复使用。</summary>
        private void SpawnParts()
        {
            var manager = Scene.EntityManager;
            var opposite = (float)NormalizeRad(MaleNorth + π);
            manager.SpawnNetworkBNpc(Npcs.欧米茄分身.At(Center + Polar(20, opposite), (float)MaleNorth), actor => _clone = actor);
            manager.SpawnNetworkBNpc(Npcs.欧米茄本体.At(Center, opposite), actor => _body = actor);
            manager.SpawnNetworkBNpc(Npcs.右臂.At(Center, πf), actor => _arms[0] = actor);
            manager.SpawnNetworkBNpc(Npcs.右臂.At(Center, πf), actor => _arms[1] = actor);
            manager.SpawnNetworkBNpc(Npcs.尾部组.At(Center, πf), actor => _tail = actor);
        }

        /// <summary>同一首领由 M 经液态变成 F。变形演出在场边，击退前返回场中。</summary>
        private void BuildTransformation(SimTimeline timeline)
        {
            var boss = Scene.OmegaM;
            var inward = (float)NormalizeRad(MaleNorth + π);
            timeline.At(8, Leave, "歐米茄 M 退場");
            timeline.At(10.15, ShowMale, "歐米茄 M 在場邊出現");
            timeline.At(13.1, () => _body.PlayTimeline(7747), "場中本體出現");
            timeline.At(16.1, () => _clone.PlayTimeline(7747), "歐米茄分身出現");
            timeline.At(22.35, () => boss.Execute(Actions.变形F), "變形 F");
            timeline.At(23.35, () => Scene.NextDummy(boss.Pos, inward).Execute(Actions.变形演出1), "液態變形特效");
            timeline.At(23.4, () => OmegaMF.Liquid(boss, true, p2: false), "歐米茄進入液態");
            timeline.At(24.45, () => boss.Execute(Actions.变形演出2), "液態變形動作");
            timeline.At(24.95, () => boss.SetModelState(11), "液態待機");
            timeline.At(26.9, () => _clone.PlayTimeline(7737), "歐米茄分身退場");
            timeline.At(28.55, () => boss.Execute(Actions.西格玛液态变形), "液態轉為歐米茄 F");
            timeline.At(29.45, () => _body.PlayTimeline(7737), "歐米茄本體退場");
            timeline.At(31.85, () => _body.Despawn(), "回收歐米茄本體");
            timeline.At(32.15, () => Scene.NextDummy(boss.Pos, inward).Execute(Actions.变形演出3), "歐米茄 F 變形特效");
            timeline.At(32.25, () => OmegaMF.Restore(boss, false, p2: false), "切換歐米茄 F 形態");
            timeline.At(32.75, () => boss.Execute(Actions.变形演出4), "歐米茄 F 變形動作");
            timeline.At(33.35, () => boss.SetModelState(11), "歐米茄 F 待機");
            timeline.At(34.8, () => boss.ExecuteAt(Actions.双子归位F, new Vector3(Center, 0), inward, hits: new[] { boss }), "歐米茄 F 回中演出");
            timeline.At(35.55, () => boss.ActorMove(new Vector3(Center, 0), inward, 0), "歐米茄 F 回中");
            timeline.At(39.05, () => boss.PlayTimeline(7737), "歐米茄 F 退場");
            timeline.At(41.05, () => _clone.Despawn(), "回收歐米茄分身");

            void Leave()
            {
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.SetTargetable(false);
                boss.PlayTimeline(7737);
            }

            void ShowMale()
            {
                boss.ActorSetPos(new Vector3(Center + Polar(20, MaleNorth), 0), inward);
                boss.PlayTimeline(7747);
            }
        }
    }
}
