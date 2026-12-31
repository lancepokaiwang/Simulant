using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：火蛇／水蛇的狀態與分組，火蛇段、場地分割與第二次狂浪騰空共用。</summary>
    internal abstract partial class M10SPreset
    {
        protected const ushort FireSnake = 4974, WaterSnake = 4975, XtremeFireSnake = 4827, XtremeWaterSnake = 4828;
        private int[] _fire = { 0, 2, 4, 6 }, _water = { 1, 3, 5, 7 };
        /// <summary>拿到火蛇與水蛇的人，依坦克、補師、近戰、遠程排。</summary>
        protected int[] FireTeam => Top._fire;
        protected int[] WaterTeam => Top._water;

        /// <summary>兩隻同時讀條，讀完給全隊火蛇或水蛇：離火紅最近（或最遠）的四人是火，其餘是水〔FF Logs〕。</summary>
        protected void AddSnaking(SimTimeline timeline, double cast, uint redAction, uint blueAction, ushort fire, ushort water, Func<bool> nearest)
        {
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                Red.BeginCast(Plain(redAction));
                Blue.BeginCast(Plain(blueAction));
            }, "火蛇與水蛇讀條");
            timeline.At(cast + 5, () =>
            {
                if (Finished)
                    return;
                var order = AliveSlots.OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Red.Pos)).ToArray();
                if (!nearest())
                    Array.Reverse(order);
                Top._fire = SnakingData.Arrange(order.Take(4));
                Top._water = SnakingData.Arrange(order.Skip(4));
                // 每隻只打到自己那四個人〔FF Logs〕。
                Red.Execute(Plain(redAction), hits: Actors(FireTeam.Where(IsAlive)));
                Blue.Execute(Plain(blueAction), hits: Actors(WaterTeam.Where(IsAlive)));
            }, "火蛇與水蛇判定");
            timeline.At(cast + 5.5, () =>
            {
                if (Finished)
                    return;
                // 極限火蛇／水蛇有 51 秒的倒數，前一次的火蛇／水蛇沒有〔FF Logs〕。
                var seconds = fire == XtremeFireSnake ? 51 : 0;
                foreach (var slot in FireTeam.Where(IsAlive))
                    Scene.Party[slot].SetStatus(fire, seconds, 0, Red);
                foreach (var slot in WaterTeam.Where(IsAlive))
                    Scene.Party[slot].SetStatus(water, seconds, 0, Blue);
                MatchTanks();
            }, "給火蛇與水蛇");
        }

        /// <summary>坦克挑釁和自己同色的首領〔攻略〕；同色的人打同色的首領。</summary>
        protected void MatchTanks()
        {
            SetTeamEnmity(Red, FireTeam);
            SetTeamEnmity(Blue, WaterTeam);
            Scene.SetCombatTarget(Red);
            foreach (var slot in AliveSlots.Where(IsSimulated))
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], WaterTeam.Contains(slot) ? Blue : Red);
        }

        private static void SetTeamEnmity(SimActor boss, int[] team)
        {
            var enmity = Enumerable.Repeat(15, 8).ToArray();
            foreach (var slot in team.Where(slot => slot >= 0))
                enmity[slot] = 30;
            if (team[0] >= 0)
                enmity[team[0]] = 100;
            for (var tank = 0; tank < 2; tank++)
                if (tank != team[0])
                    enmity[tank] = 60;
            boss.SetPartyEnmity(false, enmity);
        }

        protected void MoveTeam(int[] team, Func<int, SimPosition> spot, (double, double) arrive, double hold, bool urgent = false)
        {
            for (var rank = 0; rank < team.Length; rank++)
                if (team[rank] >= 0 && IsAlive(team[rank]))
                    Move(team[rank], spot(rank), arrive, hold, urgent: urgent);
        }

        /// <summary>空中旋火：只點 targets，每人圓 5，留下火圈。</summary>
        protected void AddInfernoOn(SimTimeline timeline, double cast, double hit, Func<int[]> targets, List<Vector2> puddles = null)
        {
            var action = Define(46529, ActionArea.Circle(RedHotData.InfernoRadius));
            var casters = new SimActor[8];
            timeline.At(cast, () =>
            {
                BossCast(46528);
                foreach (var slot in targets().Where(IsAlive))
                {
                    Icon(slot, 660);
                    casters[slot] = Helper(Scene.Center);
                    casters[slot].BeginCast(action, Scene.Party[slot]);
                }
            }, "空中旋火讀條");
            timeline.At(hit, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => casters[slot] != null).ToArray())
                {
                    var center = Scene.Party[slot].JudgementPosition;
                    Scene.Run(Spread("空中旋火", action, slot, casters[slot], HitPenalty.DamageDown));
                    AddFire("空中旋火", 0x1EBF31, center, 0, 2.2, position => Vector2.Distance(position, center) <= RedHotData.InfernoRadius);
                    puddles?.Add(center);
                }
            }, "空中旋火判定");
        }

        // 漩渦球浮出的時間比讀條早 1.3 秒；爆開的動畫自帶消失〔實戰影片〕。
        private const double AetherLead = 1.3;
        private const uint AetherRise = 0x11D5;

        /// <summary>水打到火圈：火圈的位置浮出漩渦球，讀條後爆出圓 9 的蒸氣，打到人給傷害降低〔FF Logs〕。</summary>
        protected void AddSteam(SimTimeline timeline, double cast, Func<Vector2[]> centers)
        {
            var action = Define(46587, ActionArea.Circle(SnakingData.SteamRadius));
            var casters = new List<(SimActor Actor, Vector2 Center)>();
            void Rise()
            {
                foreach (var center in centers().Where(center => casters.All(item => item.Center != center)).ToArray())
                {
                    var actor = Scene.NextAether();
                    actor.Conceal();
                    Teleport(actor, center);
                    Emerge(actor, AetherRise);
                    casters.Add((actor, center));
                }
            }
            timeline.At(cast - AetherLead, () =>
            {
                if (!Finished)
                    Rise();
            }, "漩渦球浮出");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                // 讀條前才決定的位置補上。
                Rise();
                foreach (var item in casters)
                    item.Actor.BeginCastUntargeted(action, new Vector3(item.Center, 0));
            }, "蒸氣爆發讀條");
            timeline.At(cast + 3, () =>
            {
                if (Finished)
                    return;
                var hit = AliveSlots.Where(slot => casters.Any(item => Vector2.Distance(Scene.Party[slot].JudgementPosition, item.Center) <= SnakingData.SteamRadius)).ToArray();
                foreach (var item in casters)
                    item.Actor.ExecuteUntargeted(action, hits: hit.Where(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, item.Center) <= SnakingData.SteamRadius)
                        .Select(slot => Scene.Party[slot]).ToArray());
                if (hit.Length > 0)
                    Punish(MechanicError.Fixed("蒸氣爆發", Array.Empty<int>(), hit).WithAttribution(hit), hit, HitPenalty.DamageDown);
            }, "蒸氣爆發判定");
            timeline.At(cast + 3 + 1.3, () =>
            {
                foreach (var item in casters.Where(item => item.Actor.IsActive))
                    item.Actor.Conceal();
            }, "漩渦球收走");
        }

        /// <summary>火浪回切：朝 candidates 裡最遠的人打出 330 度，留下火區。判定後呼叫 after（起點、最遠的人的位置）。</summary>
        protected void AddCutbackOn(SimTimeline timeline, int index, Func<int[]> candidates, Action<Vector2, Vector2> after)
        {
            double cast = T(M10SSchedule.Cutback[index]), hit = T(M10SSchedule.CutbackHit[index]);
            Vector2 from = default, farthest = default;
            timeline.At(cast, () =>
            {
                Red.FollowTopEnmity = EnmityFollowMode.Disabled;
                BossCast(46537);
            }, "火浪回切讀條");
            timeline.At(hit - 0.9, () =>
            {
                var slots = candidates().Where(IsAlive).ToArray();
                if (Finished || slots.Length == 0)
                    return;
                from = Red.Pos;
                farthest = slots.Select(slot => Scene.Party[slot].JudgementPosition).OrderByDescending(position => Vector2.Distance(position, from)).First();
                if (Vector2.Distance(from, farthest) < 0.1f)
                    farthest = from + new Vector2(0, 1);
                PlaceBoss(from, Red.Heading, Red); // 維持讀條時的面向，不轉向最遠的人〔FF Logs〕四場相符。
            }, "火浪回切鎖定最遠的人");
            timeline.At(hit, () =>
            {
                if (Finished || from == farthest)
                    return;
                Vector2 origin = from, target = farthest;
                var heading = Math.Atan2(target.X - origin.X, target.Y - origin.Y);
                Helper(origin, heading).ExecuteUntargeted(Define(46538, ActionArea.Cone(60, RedHotData.CutbackDegrees)), (float)heading, hits: AliveParty);
                AddFire("火浪回切", 0x1EBF33, origin, heading, 2.6, position => RedHotData.OnCutbackFire(position, origin, target));
                after(origin, target);
            }, "火浪回切判定");
        }
    }

    /// <summary>繁中服分支：第一次火蛇／水蛇奪浪。</summary>
    [PhaseSelectionOrder(5)]
    internal sealed class M10SSnaking : M10SPreset
    {
        internal override M10SSection Section => M10SSection.Snaking;
        public override string Name => "5 火蛇／水蛇奪浪";
        public override string Description => "全隊分成火組與水組，各自處理同色首領的機制。\n\n" +
            "起手 MT 組站火紅旁、ST 組站深藍旁，拿到狀態後改看身上的蛇，坦克挑釁同色的首領。\n" +
            "第一輪：火組在東側貼邊放四個火圈，水組在西側引旋水後往中間躲。\n" +
            "深藍的連線標出浪的來向，對面先出 120 度的浪尖轉體。火坦把火紅拉到西側角落，單吃熾焰衝擊。火圈由北到南是遠程、近戰、坦克、補師；第二輪由西到東是坦克、近戰、補師、遠程。\n" +
            "騰火踏浪：火紅跳四次，每次跳最遠的火組，順序是坦克、遠程、近戰、補師；水組的坦克、遠程、近戰和火組同職能的人疊在一起分攤，被跳過就回 D 點旁，不能再被跳到。\n" +
            "乘浪：水坦以外都開防擊退，直接站在分散或分攤的位置；水坦留著防擊退，站在來浪那一側讓浪推過去。分散時水組四角散開，分攤時和火組一起在火紅腳下。\n" +
            "接著火補站到深藍衝鋒正前方的圈外引導火浪回切，其他人進火紅腳下；安全的縫在衝鋒的反方向。水坦站最遠、開防擊退接深海衝擊。\n" +
            "水打到火圈會爆出 9 公尺的蒸氣。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(SnakingTargets), "誰拿火蛇（其他人拿水蛇）", "離火紅最近的四人", "離火紅最遠的四人"),
            Branch(nameof(SpinSide), "旋水時深藍在西側的哪邊", "偏北", "偏南"),
            Branch(nameof(Spin), "旋水", "雙重", "反向"),
            WaveOption(nameof(Wave), false),
            LaneOption(nameof(Lane), 1),
            Branch(nameof(Splash1), "第一次分散或分攤", "分散", "分攤"),
            Branch(nameof(Splash2), "第二次分散或分攤（乘浪之後）", "分散", "分攤")
        };

        [SimOption] public int SnakingTargets { get; set; }
        [SimOption] public int SpinSide { get; set; }
        [SimOption] public int Spin { get; set; }
        [SimOption] public int Wave { get; set; }
        [SimOption] public int Lane { get; set; }
        [SimOption] public int Splash1 { get; set; }
        [SimOption] public int Splash2 { get; set; }

        private bool DiveNorth => Rolled.Waves[1] == WaveDirection.North;
        private Vector2 F(Vector2 position) => SnakingData.Flip(position, DiveNorth);
        private readonly List<Vector2> _firstFires = new List<Vector2>(), _fires = new List<Vector2>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.SnakingNearest = Fix(SnakingTargets, Rolled.SnakingNearest);
            Rolled.SpinNorth = Fix(SpinSide, Rolled.SpinNorth);
            Rolled.DoubleDip[1] = Fix(Spin, Rolled.DoubleDip[1]);
            FixWave(1, Wave, Lane);
            Rolled.Spread[1] = Fix(Splash1, Rolled.Spread[1]);
            Rolled.Spread[2] = Fix(Splash2, Rolled.Spread[2]);
            _firstFires.Clear();
            _fires.Clear();
        }

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            timeline.At(T(234.2), () =>
            {
                SplitTargets();
                // 兩組各站自己首領的圈裡，拿到的狀態整組一致。
                MoveAll(slot => Spot(new Vector2(slot % 2 == 0 ? 109 : 91, 97 + slot / 2 * 2), 0.5f), (T(236.5), T(239)), T(M10SSchedule.SnakingHit) + 0.6);
            }, "兩組各站一邊");
            timeline.At(T(236.3), () =>
            {
                Jump(Red, 46456, new Vector2(105, 100), follow: EnmityFollowMode.MoveAndFace);
                Jump(Blue, 46457, new Vector2(95, 100), follow: EnmityFollowMode.MoveAndFace);
            }, "兩隻跳回場中");
            timeline.At(T(M10SSchedule.BrotherlyLove[1]), BrotherlyLove, "兄弟同心");
            AddSnaking(timeline, T(M10SSchedule.Snaking), 45953, 45954, FireSnake, WaterSnake, () => Rolled.SnakingNearest);

            AddFirstFire(timeline);
            AddDive(timeline);
            AddJumps(timeline);
            AddWaveAndCutback(timeline);
            AddDiversDare(timeline, 3, red: true, blue: true);
            // 火蛇與水蛇什麼時候消失查不到；這裡在鬥志昂揚之後清掉〔推論〕。
            timeline.At(T(323.2), ResetTeams, "清掉火蛇與水蛇");
        }

        private void AddFirstFire(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.Inferno[1]), hit = T(M10SSchedule.InfernoHit[1]), spin = T(M10SSchedule.SpinHit[1]);
            var blue = SnakingData.SpinOrigin(Rolled.SpinNorth);
            timeline.At(T(251.1), () =>
            {
                // 讀條時兩隻都轉向場內：火紅朝西、深藍朝東〔FF Logs：四場〕。
                JumpOntoBoard(Red, 46456, SnakingData.RedEast, -Math.PI / 2);
                JumpOntoBoard(Blue, 46457, blue, Math.PI / 2);
            }, "兩隻跳到東西兩側");
            timeline.At(T(251.6), () =>
            {
                MoveTeam(FireTeam, rank => Spot(SnakingData.FirstFire[rank], 0.2f), (cast - 0.5, hit - 1.5), hit + 0.1);
                MoveTeam(WaterTeam, rank => Spot(SnakingData.SpinSpot(blue, rank), 0.15f), (spin - 4, spin - 1.5), spin + 0.1);
            }, "火組到東側、水組到西側");
            AddInfernoOn(timeline, cast, hit, () => FireTeam, _firstFires);
            AddSpin(timeline, 1, () => WaterTeam, twice =>
                MoveTeam(WaterTeam, _ => Spot(SnakingData.SpinDodge(blue), 0.25f), (spin + 0.9, spin + 1.7), spin + 2.7, urgent: true));
            timeline.At(hit + 0.15, () =>
            {
                Red.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                // 旋水第二下（判定後 2.58 秒）沒有距離限制：先離開火圈，停在兩道扇形之間。
                MoveTeam(FireTeam, rank => Spot(SnakingData.FireBetweenSpins(Rolled.SpinNorth, rank), 0.2f), (hit + 1.6, spin + 2.3), spin + 2.65, urgent: true);
            }, "離開第一輪火圈");
            timeline.At(spin + 2.7, () =>
            {
                // 深藍從這時起跟著水坦走，直到跳回場中〔FF Logs：四場裡三場有移動〕。
                FaceTank(Blue);
                // 火坦往浪尖轉體那一側的西邊角落拉；其他火組在中間等。
                Move(FireTeam[0], Spot(F(SnakingData.SecondFire[0]), 0.2f), (hit + 6.8, T(M10SSchedule.HotImpact2Hit) - 2), T(M10SSchedule.InfernoHit[2]) + 0.1, urgent: true);
                for (var rank = 1; rank < 4; rank++)
                    if (FireTeam[rank] >= 0)
                        Move(FireTeam[rank], Spot(F(new Vector2(103 + rank, 92)), 0.6f), (hit + 4.5, hit + 6.5), T(M10SSchedule.HotImpact2Hit) + 0.3, urgent: true);
            }, "火坦往角落拉");
        }

        private void AddDive(SimTimeline timeline)
        {
            double impact = T(M10SSchedule.HotImpact2), impactHit = T(M10SSchedule.HotImpact2Hit), cast = T(M10SSchedule.DeepVarial),
                dive = T(M10SSchedule.DeepVarialHit), splash = T(M10SSchedule.SplashOrSlab[1]), inferno = T(M10SSchedule.InfernoHit[2]);
            var spread = Rolled.Spread[1];
            var hotImpact = Define(46464, ActionArea.Circle(6));
            timeline.At(T(261.9), () => MoveTeam(WaterTeam, rank => Spot(F(new Vector2(88 + rank, 97)), 0.6f), (T(265), T(267.5)), impactHit + 0.3), "水組離開火坦");
            timeline.At(impact, () =>
            {
                if (!Finished && IsAlive(FireTeam[0]))
                {
                    Icon(FireTeam[0], 259);
                    Red.BeginCast(hotImpact, Scene.Party[FireTeam[0]]);
                }
            }, "熾焰衝擊讀條");
            Brace(timeline, impactHit, invulnerable: true, only: () => FireTeam[0]);
            timeline.At(impactHit, () =>
            {
                // 〔攻略〕火坦開無敵單吃，所以單人承受不算失誤。
                if (!Finished && IsAlive(FireTeam[0]))
                    TankBuster("熾焰衝擊", hotImpact, FireTeam[0], Red);
            }, "熾焰衝擊判定");
            timeline.At(T(268.95), () =>
            {
                Blue.CancelTether();
                Jump(Blue, 46457, Scene.Center, DiveNorth ? 0 : Math.PI);
            }, "深藍跳到場中");
            // 讀條結束時移到場邊，約 0.8 秒〔FF Logs：四場都是先跳到場中〕。
            timeline.At(T(276.4), () => Slide(Blue, F(SnakingData.DiveOrigin), 0.8, DiveNorth ? 0 : Math.PI), "深藍滑到場邊");
            timeline.At(impactHit + 0.4, () =>
            {
                for (var rank = 1; rank < 4; rank++)
                    if (FireTeam[rank] >= 0)
                        Move(FireTeam[rank], Spot(F(SnakingData.SecondFire[rank]), 0.2f), (T(273), T(275.5)), inferno + 0.1);
                MoveTeam(WaterTeam, _ => Spot(F(SnakingData.WaterWait), 0.35f), (T(273), T(275.5)), dive + 0.2);
            }, "沿著場邊躲浪尖轉體");
            var cone = Define(46547, ActionArea.Cone(60, (float)SnakingData.DiveDegrees));
            cone.OmenDelay = 5.5f; // 扇形在判定前 1.3 秒才亮〔實戰影片〕。
            var heading = DiveNorth ? 0f : (float)Math.PI;
            SimActor caster = null;
            timeline.At(cast, () =>
            {
                BossCast(47249, boss: Blue);
                caster = Helper(F(SnakingData.DiveOrigin), heading);
                caster.BeginCastUntargeted(cone, null, heading);
                PlayMapEffect(DiveNorth ? (byte)0x02 : (byte)0x04, spread ? WallSpread : WallStack);
            }, "浪尖轉體讀條");
            timeline.At(dive, () =>
            {
                if (Finished || caster == null)
                    return;
                var hit = AliveSlots.Where(slot => SnakingData.InDive(F(Scene.Party[slot].JudgementPosition))).ToArray();
                caster.ExecuteUntargeted(cone, heading, hits: hit.Select(slot => Scene.Party[slot]).ToArray());
                if (hit.Length > 0)
                    Punish(MechanicError.Fixed("浪尖轉體", Array.Empty<int>(), hit).WithAttribution(hit), hit, HitPenalty.DamageDown);
                MoveTeam(WaterTeam, rank => Spot(F(SnakingData.Aerial(rank, spread)), 0.2f), (dive + 1, splash - 1.1), splash + 0.1, urgent: true);
            }, "浪尖轉體判定");
            timeline.At(splash + 0.3, () => PlayMapEffect(DiveNorth ? (byte)0x02 : (byte)0x04, WallHide), "水牆消失");
            AddInfernoOn(timeline, T(M10SSchedule.Inferno[2]), inferno, () => FireTeam, _fires);
            AddSplash(timeline, splash, spread, () => WaterTeam, aerial: true);
            // 浪尖轉體的水打到第一輪火圈。
            AddSteam(timeline, T(279.1), () => _firstFires.Where(center => SnakingData.InDive(F(center))).ToArray());
        }

        private void AddJumps(SimTimeline timeline)
        {
            var leave = T(M10SSchedule.InfernoHit[2]);
            timeline.At(leave + 0.15, () =>
            {
                MoveTeam(FireTeam, rank => Spot(F(SnakingData.LeaveSecondFire[rank]), 0.2f), (leave + 1.2, leave + 1.7), leave + 1.7, urgent: true);
                // 水組和火組同職能的人疊在一起分攤，水補留在 D 點旁〔攻略〕MMW。
                for (var rank = 0; rank < 4; rank++)
                    if (WaterTeam[rank] >= 0 && IsAlive(WaterTeam[rank]))
                    {
                        var jump = Array.IndexOf(SnakingData.JumpOrder, rank);
                        if (rank == 1)
                            Move(WaterTeam[rank], Spot(F(SnakingData.WaterDuringJumps), 0.4f), (leave + 2, leave + 4.5), T(M10SSchedule.FlameJumpHit[3]) + 0.3);
                        else
                            Move(WaterTeam[rank], Spot(F(SnakingData.JumpWait[rank]), 0.2f), (T(284.5), T(287)), T(M10SSchedule.FlameJumpHit[jump]) + 0.1);
                    }
            }, "離開第二輪火圈");
            timeline.At(T(282.5), () => JumpOntoBoard(Red, 46456, Scene.Center, 0), "火紅跳回中央");
            timeline.At(T(283), () =>
            {
                // 深藍從場邊走回 ST 旁邊〔FF Logs：約 284 秒開始走〕。
                Blue.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                MoveTeam(FireTeam, rank => Spot(F(SnakingData.JumpWait[rank]), 0.2f), (T(284.5), T(287)), T(M10SSchedule.FlameJumpHit[Array.IndexOf(SnakingData.JumpOrder, 0)]) + 0.1);
                for (var i = 1; i < 4; i++)
                {
                    var rank = SnakingData.JumpOrder[i];
                    if (FireTeam[rank] >= 0)
                        Move(FireTeam[rank], Spot(F(SnakingData.JumpWait[rank]), 0.2f), (T(284.5), T(287)), T(M10SSchedule.FlameJumpHit[i]) + 0.1);
                }
            }, "騰火踏浪站位");
            timeline.At(T(M10SSchedule.HotAerial), () => BossCast(46532), "騰火踏浪讀條");
            for (var i = 0; i < 4; i++)
            {
                var jump = i;
                var hit = T(M10SSchedule.FlameJumpHit[jump]);
                timeline.At(hit - 1.1, () => Gesture(Red, 47389), $"騰火踏浪第 {jump + 1} 跳起跳");
                timeline.At(hit, () => ResolveJump(jump), $"騰火踏浪第 {jump + 1} 跳");
            }
        }

        private void ResolveJump(int jump)
        {
            var target = FireTeam.Where(IsAlive).OrderByDescending(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Red.Pos)).DefaultIfEmpty(-1).First();
            if (Finished || target < 0)
                return;
            var center = Scene.Party[target].JudgementPosition;
            var action = Define(47390u + (uint)jump, ActionArea.Circle(SnakingData.JumpRadius));
            var remaining = (float)(7.96 - 2 * jump);
            Scene.Run(new AreaCheck("騰火踏浪", action, target)
            {
                MinPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => Helper(center).Execute(action, Scene.Party[target], result: result),
                Succeeded = result =>
                {
                    var hit = Slots(result);
                    // 可以分攤，但火抗性降低 II 還在時又被跳到就陣亡〔攻略〕（規則 2）。
                    var again = hit.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(2937)) && !Invulnerable(slot)).ToArray();
                    if (again.Length > 0)
                        Punish(MechanicError.Targeted("騰火踏浪", new[] { target }, hit, target).WithAttribution(again), again, HitPenalty.Death);
                    foreach (var slot in hit.Where(IsAlive))
                        Afflict(slot, 2937, remaining);
                }
            });
            AddFire("騰火踏浪", 0x1EBF32, center, 0, 2.1, position => Vector2.Distance(position, center) <= SnakingData.JumpRadius);
            _fires.Add(center);
            Slide(Red, center, 0.5, Vector2.Distance(Red.Pos, center) < 1 ? Red.Heading : HeadingOf(Red.Pos, center)); // 落地面向移動的方向〔FF Logs〕
            var rank = Array.IndexOf(FireTeam, target);
            if (rank < 0 || jump >= 3)
                return;
            // 分攤的水組跟著一起回 D 點旁；水補原本就在那裡。
            foreach (var slot in new[] { target, rank == 1 ? -1 : WaterTeam[rank] }.Where(slot => slot >= 0 && IsAlive(slot)))
                Move(slot, Spot(F(SnakingData.JumpSafe[rank]), 0.2f), (Now + 1.5, Math.Min(Now + 3.6, T(M10SSchedule.FlameJumpHit[3]) + 0.2)), T(M10SSchedule.FlameJumpHit[3]) + 0.2, urgent: true);
        }

        /// <summary>引導火浪回切的人：火補，陣亡時由其他火組頂替〔自訂〕。</summary>
        private int CutbackBaiter => IsAlive(FireTeam[1]) ? FireTeam[1] : FireTeam.Where(IsAlive).DefaultIfEmpty(-1).Last();

        private void AddWaveAndCutback(SimTimeline timeline)
        {
            var lane = Rolled.Lanes[1];
            var spread = Rolled.Spread[2];
            double hit = T(M10SSchedule.WaveHit[1]), splash = T(M10SSchedule.SplashOrSlab[2]), cut = T(M10SSchedule.CutbackHit[1]),
                impact = T(M10SSchedule.DeepImpactHit[1]);
            Vector2 Land(int slot)
            {
                var rank = Array.IndexOf(WaterTeam, slot);
                if (rank < 0)
                    return F(slot == CutbackBaiter ? SnakingData.HealerWait : SnakingData.FireLand(lane));
                return F(SnakingData.WaterLand(rank, lane, spread, DiveNorth));
            }
            // 水坦的防擊退要留給 12 秒後的深海衝擊，讓浪推過去；其他人開防擊退〔攻略〕MMW。
            bool Braced(int slot) => slot != WaterTeam[0];
            Vector2 Stand(int slot) => Land(slot) + (Braced(slot) ? Vector2.Zero : new Vector2(0, DiveNorth ? 10 : -10));
            AddWave(timeline, 1, 2, stand: Stand, waterOnly: () => WaterTeam, braced: Braced);
            timeline.At(T(M10SSchedule.FlameJumpHit[3]) + 0.15, () =>
            {
                foreach (var slot in AliveSlots.ToArray())
                    Move(slot, Spot(Stand(slot), 0.2f), (T(300), hit - 0.9), slot == CutbackBaiter || !Braced(slot) ? hit + 0.05 : splash + 0.1, urgent: true);
            }, "乘浪站位");
            timeline.At(hit + 0.2, () =>
            {
                if (CutbackBaiter >= 0)
                    Move(CutbackBaiter, Spot(F(SnakingData.HealerApproach(lane)), 0.2f), (hit + 1.6, hit + 2.3), splash + 0.1, urgent: true);
            }, "火補靠近引導的位置");
            timeline.At(T(298.4), () => Gesture(Red, 46460), "火紅落地");
            timeline.At(hit + 0.2, () =>
            {
                Red.FollowTopEnmity = EnmityFollowMode.Disabled;
                Red.MoveTo(F(SnakingData.RedStop(lane)), 25);
            }, "火紅到安全的那一道");
            AddSteam(timeline, T(303.88), () => _firstFires.Concat(_fires).ToArray());
            timeline.At(splash + 0.2, () => MoveAll(slot => slot == CutbackBaiter ? Spot(F(SnakingData.CutbackBait(lane)), 0.2f) : Spot(F(SnakingData.UnderRed(lane)), 0.15f),
                (splash + 1.3, cut - 1.6), cut + 0.1, urgent: true), "火補引導，其他人進火紅腳下");
            AddCutbackOn(timeline, 1, () => FireTeam, (from, farthest) =>
            {
                Blue.FollowTopEnmity = EnmityFollowMode.Disabled;
                Blue.MoveTo(RedHotData.Channel(from, farthest, 4), 9);
                MoveAll(slot => Spot(RedHotData.Channel(from, farthest, slot == WaterTeam[0] ? 12.5f : 5), slot == WaterTeam[0] ? 0.2f : 0.3f), (cut + 1, cut + 2.4), impact + 0.1, urgent: true);
            });
            timeline.At(cut + 0.4, () => FaceTank(Red), "火紅恢復跟著坦克");
            AddDeepImpact(timeline, 1, () => WaterTeam);
            timeline.At(impact + 0.3, () => FaceTank(Blue), "深藍恢復跟著坦克");
        }
    }

    internal static class M10SGeometry
    {
        internal static double HeadingToCenter(this Vector2 position) => Math.Atan2(100 - position.X, 100 - position.Y);
    }
}
