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
    /// <summary>繁中服分支：開場、第一次轟擊與兵武一。</summary>
    [PhaseSelectionOrder(1)]
    internal sealed class M11SOpening : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Opening;
        public override string Name => "1 轟擊與兵武一";
        public override string Description => "開怪到第一組地面武器結束。\n\n" +
            "轟擊是斧或鐮刀，第三段的第二次一定相反。\n" +
            "・斧：兩位坦克在首領北側疊在一起分攤死刑，接著其他六人分散。\n" +
            "・鐮刀：MT 西北、ST 東北各接一道扇形，其他六人在首領南側疊成一線分攤。\n" +
            "兵武：看首領面向哪一把，之後順時針跑完三把。前方是首領衝過來的方向。\n" +
            "・斧：武器周圍危險，全隊靠場中分攤。\n" +
            "・鐮刀：進武器腳下，坦克前後、補師左右、輸出四個斜角，每人一道扇形。\n" +
            "・劍：避開十字，MT 組在左後、ST 組在右後，跟著自己的補師四人分攤。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Steel), "鑄兵之令", "斧", "鐮刀"),
            WeaponOption(nameof(WeaponOrder), "三把武器的順序")
        };

        [SimOption] public int Steel { get; set; }
        [SimOption] public int WeaponOrder { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.FirstAxe = Fix(Steel, Rolled.FirstAxe);
            if (WeaponOrder > 0)
                Rolled.Weapons[0] = M11SBranches.Orders[WeaponOrder - 1];
        }

        protected override void Build(SimTimeline timeline)
        {
            AddRawSteel(timeline, 0);
            AddTrophyCasts(timeline, 0);
            AddWeapons(timeline, 0, T(M11SSchedule.TrophyWeapons[0]) + 3, 0);
        }
    }

    /// <summary>繁中服分支：彗星雨與兵武二。</summary>
    [PhaseSelectionOrder(2)]
    internal sealed class M11SStardust : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Stardust;
        public override string Name => "2 彗星雨與兵武二";
        public override string Description => "武器先放在地上，中間插入一次彗星雨，三把武器打完再來一次，兩次的分散與分攤一定相反。\n\n" +
            "第一次彗星雨：坦克與近戰一起從首領腳下往北、再順時針走三圈；H1 西南、H2 東南、D3 西北、D4 東北各走自己的角落。\n" +
            "兵武：和第一次相同，但起點與三角形的朝向不固定。\n" +
            "第二次彗星雨：首領停在最後一把武器的位置，全隊先到首領背後（場中那一側）。坦克與近戰順時針繞首領走三圈，遠程與補師往後退三圈。\n" +
            "分攤在首領背後；分散時坦克在首領前面兩側、近戰在背後兩側，遠程與補師在外圈，由左到右是 H1、D3、D4、H2（從場中看向首領是由右到左）。\n" +
            "分散的位置如果還有沒爆炸的黃圈，先停在圈外，爆完再就位。每一圈的間隔是自訂的。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Comet), "第一次彗星雨（第二次相反）", "分散", "分攤"),
            WeaponOption(nameof(WeaponOrder), "三把武器的順序"),
            Branch(nameof(FirstPlace), "第一把武器的位置", "西南", "北", "東", "東北", "南", "西")
        };

        [SimOption] public int Comet { get; set; }
        [SimOption] public int WeaponOrder { get; set; }
        [SimOption] public int FirstPlace { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.FirstSpread = Fix(Comet, Rolled.FirstSpread);
            if (WeaponOrder > 0)
                Rolled.Weapons[1] = M11SBranches.Orders[WeaponOrder - 1];
            if (FirstPlace > 0)
                Rolled.Positions[1] = WeaponData.Triangle((FirstPlace - 1) % 3, FirstPlace > 3);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddTrophyCasts(timeline, 1);
            AddRaidless(timeline, "彗星雨", 46098, T(M11SSchedule.Stardust));
            AddWeapons(timeline, 1, T(M11SSchedule.TrophyWeapons[1]) + 3, 0);
            AddCometites(timeline, 0, WeaponData.Cometite, WeaponData.CometStack, slot => WeaponData.CometSpread[slot], T(M11SSchedule.Stardust) + 0.5);
            var last = Rolled.Positions[1][2];
            AddCometites(timeline, 1, (slot, round) => WeaponData.Ring(last, slot, round), WeaponData.RingStack(last), slot => WeaponData.RingSpread(last, slot),
                T(M11SSchedule.FirstDash[1]) + 2 * M11SSchedule.DashInterval + M11SSchedule.AreaDelay + 0.1);
        }
    }

    /// <summary>繁中服分支：統治與第二次轟擊。</summary>
    [PhaseSelectionOrder(3)]
    internal sealed class M11SDomination : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Domination;
        public override string Name => "3 統治與轟擊";
        public override string Description => "七連全體攻擊後，場上出現六道劍痕，同時兩人一組分攤。\n\n" +
            "找出落單的那一道（和另外三道垂直）：中央劍痕的左右兩格是近的安全格，落單的對側外圍還有兩格。\n" +
            "・MT＋D1 站北或西側的近格，ST＋D2 站東或南側的近格。\n" +
            "・H1＋D3 與 H2＋D4 站外圍，面向場中看是左邊與右邊。\n" +
            "點名的是坦克與補師，或全部輸出，每圈剛好兩人。\n" +
            "接著是和開場相反的轟擊。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(LoneSide), "統治落單的劍痕在哪一側", "北", "東", "南", "西"),
            Branch(nameof(Hurricane), "霸王颶風點誰", "輸出", "坦克與補師"),
            SoloBranch(nameof(Steel), "鑄兵之令", "斧", "鐮刀")
        };

        [SimOption] public int LoneSide { get; set; }
        [SimOption] public int Hurricane { get; set; }
        [SimOption] public int Steel { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.LoneSlash = Fix(LoneSide, Rolled.LoneSlash);
            Rolled.HurricaneOnDps = Fix(Hurricane, Rolled.HurricaneOnDps);
            if (!Embedded)
                Rolled.FirstAxe = !Fix(Steel, !Rolled.FirstAxe);
        }

        protected override void Build(SimTimeline timeline)
        {
            var hits = M11SSchedule.DominationHits.Select(T).ToArray();
            timeline.At(T(M11SSchedule.DominationCast), () => { FaceNorth(); BossCast(47035); }, "鑄兵之令：統治讀條");
            for (var i = 0; i < hits.Length; i++)
            {
                var action = i == 0 ? 46111u : i < hits.Length - 1 ? 46113u : 47082u;
                timeline.At(hits[i], () =>
                {
                    if (!Finished)
                        Raidwide(action);
                }, $"統治的戰舞第 {i + 1} 下");
            }

            double cast = T(M11SSchedule.HurricaneCast), hit = T(M11SSchedule.HurricaneHit), slash = T(M11SSchedule.ExplosionHit);
            var slashes = WeaponData.Slashes(Rolled.LoneSlash);
            // 先後兩招是同一組線、同時起讀〔FF Logs〕；兩下都打到的人只罰一次。
            // 第二招的預兆就是地上那六道劍痕，從起讀留到爆炸；第一招的紅色範圍到最後才亮〔實戰影片〕。
            var already = new int[0];
            var scars = new List<(SimActor Caster, Vector2 Origin, double Heading)>();
            timeline.At(T(M11SSchedule.ExplosionCast), () =>
            {
                scars.Clear();
                if (Finished)
                    return;
                foreach (var line in slashes)
                {
                    var origin = line.Center - WeaponData.Direction(line.Heading) * 30;
                    var caster = Helper(origin, line.Heading);
                    caster.BeginCastUntargeted(Define(47036, ActionArea.Rectangle(60, 10)), new Vector3(origin, 0), (float)line.Heading);
                    scars.Add((caster, origin, line.Heading));
                }
            }, "劍痕出現");
            var explosion = Define(46112, ActionArea.Rectangle(60, 10));
            explosion.OmenDelay = 4; // 判定前約 0.6 秒才亮〔實戰影片〕。
            AddAreas(timeline, "爆炸（劍痕）", slash, M11SSchedule.ExplosionHit - M11SSchedule.ExplosionCast, explosion,
                () => slashes.Select(line => (line.Center - WeaponData.Direction(line.Heading) * 30, line.Heading)),
                (spot, origin, heading) => InBeam(spot, origin, heading, 60, 10), onHit: struck => already = struck);
            timeline.At(T(M11SSchedule.ExplosionHit2), () =>
            {
                if (Finished)
                    return;
                var struck = scars.SelectMany(scar => Beam(47036, scar.Origin, scar.Heading, 60, 10, scar.Caster)).ToArray();
                PunishStruck("爆炸（劍痕）", struck.Except(already));
            }, "劍痕第二下");

            var targets = Array.Empty<int>();
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                targets = AliveSlots.Where(slot => slot >= 4 == Rolled.HurricaneOnDps).ToArray();
                foreach (var slot in targets)
                    Icon(slot, 161);
            }, "霸王颶風點名");
            timeline.At(T(M11SSchedule.ExplosionCast) + 0.3, () => MoveAll(slot => Spot(WeaponData.HurricaneStand(slot, Rolled.LoneSlash), 0.25f),
                (hit - 2.2, hit - 1), slash + 0.65), "劍痕站位");
            timeline.At(hit, () =>
            {
                foreach (var slot in targets.Where(IsAlive))
                {
                    if (Finished)
                        return;
                    var struck = Burst(46116, Scene.Party[slot].JudgementPosition, 6);
                    // 剛好兩人〔BossMod〕；人數不對的後果是〔推論〕：不足陣亡，太多給傷害降低。
                    if (RequireShare("霸王颶風", struck, 2) && struck.Length > 2)
                        PunishStruck("霸王颶風", struck, detail: "每圈只能兩個人");
                }
            }, "霸王颶風判定");
            AddRawSteel(timeline, 1);
        }
    }

    /// <summary>繁中服分支：霸王大漩渦與歷戰之極武。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class M11SUltimate : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Ultimate;
        public override string Name => "4 歷戰之極武";
        public override string Description => "全員血量變成 1，接著連續六把武器。\n\n" +
            "記住武器出現的順序，每把的處理和兵武相同。前三把與後三把各是斧、鐮刀、劍一把。\n" +
            "從第三把開始，武器打完會在原地留下大漩渦，判定完馬上離開，也不要走進之前的漩渦。\n" +
            "六把打完後，每個漩渦朝最近的兩個人各吹一道 90 度的強風：北邊 MT、D1，西邊 H1、D3，東邊 H2、D4，南邊 ST、D2，往外側兩邊拉開。\n" +
            "漩渦什麼時候消失沒有資料，這裡是強風後 2.5 秒。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            WeaponOption(nameof(FrontOrder), "前三把武器的順序"),
            WeaponOption(nameof(RearOrder), "後三把武器的順序")
        };

        [SimOption] public int FrontOrder { get; set; }
        [SimOption] public int RearOrder { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            var weapons = Rolled.Weapons[2];
            Rolled.Weapons[2] = (FrontOrder > 0 ? M11SBranches.Orders[FrontOrder - 1] : weapons.Take(3))
                .Concat(RearOrder > 0 ? M11SBranches.Orders[RearOrder - 1] : weapons.Skip(3)).ToArray();
        }

        protected override void Build(SimTimeline timeline)
        {
            double drain = T(M11SSchedule.Charybdistopia) + 5;
            timeline.At(T(M11SSchedule.Charybdistopia), () => BossCast(46117), "霸王大漩渦讀條");
            timeline.At(drain, () =>
            {
                if (Finished)
                    return;
                foreach (var actor in AliveParty)
                    actor.SetHp(1);
            }, "全員血量變成 1");
            if (!IncomingActive)
                timeline.At(drain + 5, () =>
                {
                    foreach (var actor in AliveParty)
                        actor.SetHp(actor.Entity.MaxHp);
                }, "補滿（沒有開首領攻擊傷害時自動處理）");
            timeline.At(T(M11SSchedule.UltimateCast), () => BossCast(47085), "歷戰之極武讀條");
            timeline.At(T(M11SSchedule.ApexCast), () => BossCast(47086), "鑄兵崩落讀條");
            AddWeaponHint(timeline, 2, T(M11SSchedule.ApexCast) + 1);
            // 武器出現的間隔沒有紀錄，由〔cactbot〕的提示時間推算約 4 秒〔推論〕。
            AddWeapons(timeline, 2, T(M11SSchedule.FirstDash[2]) - 6.6, 4.05);

            double gust = T(M11SSchedule.GustHit), last = T(M11SSchedule.FirstDash[2]) + 5 * M11SSchedule.DashInterval + M11SSchedule.AreaDelay;
            timeline.At(last + 0.1, () =>
            {
                // 最後一把的漩渦要再過 0.1 秒才出現。
                var circles = VortexCircles(Rolled.Positions[2].Last());
                for (var slot = 0; slot < 8; slot++)
                    MoveAround(slot, WeaponData.Gust(slot), 0.15f, (gust - 3, gust - 1), gust + 0.1, circles);
            }, "引導強風");
            timeline.At(T(M11SSchedule.ImmortalReign), () => BossCast(46120), "萬劫不朽的統治讀條");
            timeline.At(gust, () =>
            {
                if (Finished)
                    return;
                Protean("強風", ActiveVortices.SelectMany(vortex => ByDistance(AliveSlots, vortex.Position).Take(2)
                    .Select(slot => (slot, Fan(46119, vortex.Position, WeaponData.Heading(vortex.Position, Scene.Party[slot].JudgementPosition), 60, 90)))).ToArray());
            }, "強風判定");
            timeline.At(gust + 2.5, RemoveVortices, "大漩渦消失");
            AddRaidwide(timeline, "舉世無雙的霸王", 46121, T(M11SSchedule.OneAndOnly), T(M11SSchedule.OneAndOnlyHit), 46122);
        }
    }
}
