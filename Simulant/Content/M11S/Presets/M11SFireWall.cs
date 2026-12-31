using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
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

namespace Simulant.Content.M11S.Presets
{
    /// <summary>繁中服分支：火焰流與星軌鏈，整場出現兩次，內容相同。</summary>
    internal abstract class M11SFireWallBase : M11SPreset
    {
        protected const string Explanation =
            "火焰流：首領朝第一仇恨打兩次直線，兩位坦克都要站在線上，最前面的人會吃火抗性降低，第二次要換人站最前面。每次打完原地會再爆一次。\n" +
            "其他人不要站在首領與坦克的線上。第一次兩位坦克站正北，MT 在前；打完一起往面向首領的右手邊（西北）移，換 ST 在前。第二次打完 MT 回正北讓首領朝北，ST 去首領的右後方（東南）。\n" +
            "星軌鏈：四輪橫線加豎線，順序看魔法陣出現的先後。中途首領前後各一道 90 度扇形，MT 讓首領固定朝北，所以站東西兩側。\n" +
            "先站在第一輪沒有線、又在首領側面的位置，扇形一打完就鑽進第一輪的交點，留到結束。\n\n";
        /// <summary>這一段比第一次晚幾秒。</summary>
        protected abstract double Shift { get; }
        protected abstract int Round { get; }

        protected static ComboBoxOption<int>[] LineOptions() => new[]
        {
            Branch(nameof(FirstRow), "星軌鏈第一輪的橫線", "北邊數來第 1 條", "北邊數來第 2 條", "北邊數來第 3 條", "北邊數來第 4 條"),
            Branch(nameof(FirstColumn), "星軌鏈第一輪的豎線", "西邊數來第 1 條", "西邊數來第 2 條", "西邊數來第 3 條", "西邊數來第 4 條")
        };
        [SimOption] public int FirstRow { get; set; }
        [SimOption] public int FirstColumn { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            if (FirstRow > 0)
                M11SBranches.StartWith(Rolled.Rows[Round], FirstRow - 1);
            if (FirstColumn > 0)
                M11SBranches.StartWith(Rolled.Columns[Round], FirstColumn - 1);
        }

        // 第一次正北，第二次往西北〔攻略〕MMW，角度與距離由影片 647～652 秒量出。
        private const float FirstHeading = 0, SecondHeading = -42;
        private static Vector2 OnLine(float degreesEastOfNorth, float distance)
            => Scene.Center + new Vector2((float)Math.Sin(degreesEastOfNorth * Math.PI / 180), -(float)Math.Cos(degreesEastOfNorth * Math.PI / 180)) * distance;

        protected override void Build(SimTimeline timeline)
        {
            double At(double first) => T(first + Shift);
            double cast = At(M11SSchedule.FireWallCast);
            var hits = M11SSchedule.FireWallHits.Select(At).ToArray();
            var blasts = M11SSchedule.FireWallBlasts.Select(At).ToArray();
            timeline.At(cast, () =>
            {
                BossCast(46123);
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, slot == 0 ? Spot(OnLine(FirstHeading, 6), 0.15f) : slot == 1 ? Spot(OnLine(FirstHeading, 8.5f), 0.15f)
                        : Spot(new Vector2(100 + (slot % 2 == 0 ? -3 : 3), 107 + slot / 2), 0.6f), (cast + 2, hits[0] - 1), hits[0] + 0.05);
            }, "火焰流讀條");
            Brace(timeline, hits[0]);
            for (var i = 0; i < 2; i++)
            {
                var index = i;
                var heading = 0d;
                timeline.At(hits[i], () =>
                {
                    var order = EnmityOrder();
                    if (order.Length == 0 || Finished)
                        return;
                    heading = WeaponData.Heading(Boss.Pos, Scene.Party[order[0]].JudgementPosition);
                    var struck = Beam(46124, Boss.Pos, heading, 60, 6, Boss);
                    SharedBuster("火焰流", struck);
                    var front = ByDistance(struck, Boss.Pos);
                    if (front.Length > 0)
                        FrontOfLine("火焰流", front[0], 7);
                }, $"火焰流第 {i + 1} 下");
                timeline.At(hits[i] + 0.8, () =>
                {
                    if (!Finished)
                        Helper(Scene.Center, heading).ExecuteUntargeted(Silent(46125), (float)heading);
                }, $"火焰流第 {i + 1} 下的地面");
                AddAreas(timeline, "火焰流殘線", blasts[i], 3, Define(46126, ActionArea.Rectangle(60, 6)), () => new[] { (Scene.Center, heading) },
                    (spot, origin, line) => InBeam(spot, origin, line, 60, 6));
            }
            timeline.At(hits[0] + 0.1, () =>
            {
                Move(1, Spot(OnLine(SecondHeading, 6.5f), 0.15f), (hits[0] + 1.6, hits[1] - 1), hits[1] + 0.05, urgent: true);
                Move(0, Spot(OnLine(SecondHeading, 8.9f), 0.15f), (hits[0] + 1.6, hits[1] - 1), hits[1] + 0.05, urgent: true);
            }, "坦克換到另一條線");
            timeline.At(hits[1] + 0.1, () =>
            {
                for (var slot = 2; slot < 8; slot++)
                    Move(slot, Spot(new Vector2(slot % 2 == 0 ? 95 : 105, 103), 1), (hits[1] + 1.8, blasts[1] - 0.9), At(M11SSchedule.FireAndFuryCast), urgent: true);
            }, "其他人回到首領背後");
            // 正北那條殘線在第二下之後 0.6 秒才爆，兩位坦克等它爆完再回來。
            timeline.At(blasts[0] + 0.05, () =>
            {
                Move(0, Spot(new Vector2(100, 93), 0.15f), (blasts[0] + 1, blasts[1] - 0.9), At(M11SSchedule.FireAndFuryCast), urgent: true);
                Move(1, Spot(new Vector2(105, 103), 1), (blasts[0] + 1, blasts[1] - 0.9), At(M11SSchedule.FireAndFuryCast), urgent: true);
            }, "MT 把首領拉朝北");
            AddOrbital(timeline, At);
        }

        private void AddOrbital(SimTimeline timeline, Func<double, double> at)
        {
            int[] rows = Rolled.Rows[Round], columns = Rolled.Columns[Round];
            var hits = M11SSchedule.OrbitalHits.Select(at).ToArray();
            double fury = at(M11SSchedule.FireAndFuryCast), furyHit = at(M11SSchedule.FireAndFuryHit);
            timeline.At(at(M11SSchedule.OrbitalCast), () => BossCast(46130), "星軌鏈讀條");
            for (var i = 0; i < 4; i++)
            {
                var index = i;
                // 光圈在判定前 8.1 秒出現、6.1 秒連成白線、判定後 0.9 秒淡出〔實戰影片〕；位置與狀態取自場地檔案。
                timeline.At(hits[i] - 8.1, () =>
                {
                    Effect(0x02 + columns[index], 0x2, 0x1);
                    Effect(0x06 + rows[index], 0x2, 0x1);
                }, $"星軌鏈第 {i + 1} 組魔法陣");
                AddAreas(timeline, $"星軌鏈第 {i + 1} 輪", hits[i], 6, Define(46131, ActionArea.Rectangle(60, 10)),
                    () => new[] { (new Vector2(WeaponData.Line(columns[index]), 70), 0d), (new Vector2(70, WeaponData.Line(rows[index])), Math.PI / 2) },
                    (spot, origin, heading) => InBeam(spot, origin, heading, 60, 10));
                timeline.At(hits[i] - 6.1, () =>
                {
                    Effect(0x02 + columns[index], 0x20, 0x10);
                    Effect(0x06 + rows[index], 0x20, 0x10);
                }, $"星軌鏈第 {i + 1} 組連成線");
                timeline.At(hits[i] + 0.9, () =>
                {
                    Effect(0x02 + columns[index], 0x8, 0x4);
                    Effect(0x06 + rows[index], 0x8, 0x4);
                }, $"星軌鏈第 {i + 1} 組消失");
            }
            var path = new Vector2[2];
            var facing = Math.PI;
            timeline.At(fury, () =>
            {
                if (Finished)
                    return;
                // 讀條開始後首領不再轉向〔攻略〕。
                var stance = BossStance();
                facing = stance.Heading;
                PlaceBoss(stance.Position, facing);
                BossCast(46127);
                path = WeaponData.Orbital(rows, columns, facing);
                MoveAll(_ => Spot(path[0], 0.25f), (fury + 1.2, hits[0] - 1), furyHit + 0.03);
            }, "獸焰連尾擊讀條");
            // 前後各是一招〔FF Logs〕。
            foreach (var (tail, turn) in new[] { (46129u, 0d), (46128u, Math.PI) })
                AddAreas(timeline, turn == 0 ? "獸焰連尾擊" : "獸焰連尾擊（後）", furyHit, 4.85, Define(tail, ActionArea.Cone(60, 90)), () => new[] { (Boss.Pos, facing + turn) },
                    (spot, origin, heading) => InFan(spot, origin, heading, 60, 90));
            timeline.At(furyHit + 0.05, () => MoveAll(_ => Spot(path[1], 0.2f), (furyHit + 0.3, furyHit + 0.7), hits[3] + 0.1, urgent: true), "鑽進第一輪的交點");
            timeline.At(furyHit + 0.6, () => FaceTank(), "首領恢復轉向");
        }
    }

    [PhaseSelectionOrder(5)]
    internal sealed class M11SFireWall : M11SFireWallBase
    {
        internal override M11SSection Section => M11SSection.FireWall;
        protected override double Shift => 0;
        protected override int Round => 0;
        public override string Name => "5 火焰流與星軌鏈（一）";
        public override string Description => Explanation + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(), LineOptions()[0], LineOptions()[1] };
    }

    [PhaseSelectionOrder(8)]
    internal sealed class M11SFireWall2 : M11SFireWallBase
    {
        internal override M11SSection Section => M11SSection.FireWall2;
        protected override double Shift => M11SSchedule.SecondFireWall;
        protected override int Round => 1;
        public override string Name => "8 火焰流與星軌鏈（二）";
        public override string Description => "和第 5 段相同，最後多一次全體攻擊。\n\n" + Explanation + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(), LineOptions()[0], LineOptions()[1] };
    }
}
