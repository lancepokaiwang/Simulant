using Simulant.Content.U7a.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum ApocalypseSolution
    {
        DoubleCN, DoubleHTDH, DoubleNA,
        SingleTHD, SingleReverseD, SingleHTDH, SingleJP, SingleBalanced,
        // 保留既有設定鍵，繁中換組後固定繼承空位。
        SingleTcZ
    }

    internal enum ApocalypseReference
    {
        FirstFire, GroupSafe, DriverSafe
    }

    internal enum ApocalypseHalf
    {
        NorthToSouthwest, NortheastToWest
    }

    internal enum ApocalypseDebuff
    {
        [RandomEnum(None, ShortWater, MediumWater, LongWater)]
        Random = -1,
        None, ShortWater, MediumWater, LongWater
    }

    [PhaseSelectionOrder(3.2)]
    internal sealed class P32启示 : U7aPreset
    {
        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareOracle(ready);

        public override string Name => "P3-2 啟示";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 12, 18);
        public override PhaseData Phase => Scene.P3;
        public override string Description => "從黑暗狂水點名開始，處理三輪四人分攤、碎靈一擊、啟示地火、八人分散及死刑擊退。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<ApocalypseSolution>(nameof(Solution), "分散與分攤的分組及優先順序", ApocalypseSolution.SingleReverseD, new Map<ApocalypseSolution>
            {
                [ApocalypseSolution.DoubleCN] = "雙分組：H12 > T12 > D1-4（MMW）",
                [ApocalypseSolution.DoubleHTDH] = "雙分組：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.DoubleNA] = "雙分組：H21 > T21 > D1-4（美服）",
                [ApocalypseSolution.SingleTHD] = "單分組：T12 > H12 > D1-4",
                [ApocalypseSolution.SingleReverseD] = "單分組：T12 > H12 > D4-1（MMW）",
                [ApocalypseSolution.SingleHTDH] = "單分組：H1 > T12 > D1-4 > H2",
                [ApocalypseSolution.SingleJP] = "單分組：H21 > T21 > D1-4（日服）",
                [ApocalypseSolution.SingleBalanced] = "單分組：自動分配每組雙近雙遠（含頭頂標點）",
                [ApocalypseSolution.SingleTcZ] = "單分組：TH／DPS 換組＋固定散開（繁中服）"
            }),
            new CheckBoxOption(nameof(SwapMeleeSpread), "同組內圈左右互換", false,
                "繁中固定散開從預站位起互換內圈左右，一路沿用到地火。其他打法只改地火分散。"),
            new CheckBoxOption(nameof(SwapRangedSpread), "同組外圈左右互換", false,
                "繁中固定散開從預站位起互換外圈左右，一路沿用到地火。其他打法只改地火分散。"),
            new ComboBoxOption<ApocalypseReference>(nameof(HalfReference), "地火分散劃分半場的方式", ApocalypseReference.GroupSafe, new Map<ApocalypseReference>
            {
                // 繁中服分支：文字加上日服的名稱（行為不變；八種型態和攻略 PDF 對照過，見 ApocalypseDataTests）。
                [ApocalypseReference.FirstFire] = "初始地火基準，然後反向找安全區（美服；日服啟示基準）",
                [ApocalypseReference.GroupSafe] = "三人安全區基準，即地火逆 45° 的安全區（日服安置基準／安地基準）",
                [ApocalypseReference.DriverSafe] = "單人安全區基準，即地火垂直 90° 的安全區"
            }),
            new ComboBoxOption<ApocalypseHalf>(nameof(Half), "半場分界線", ApocalypseHalf.NorthToSouthwest, new Map<ApocalypseHalf>
            {
                [ApocalypseHalf.NorthToSouthwest] = "正北至西南為 MT 組（國/美服）",
                [ApocalypseHalf.NortheastToWest] = "東北至正西為 MT 組（日服）"
            }),
            RoleOption(nameof(BaitTank), "死刑跳躍引導", Role8.MT, Role8.ST),
            // 繁中服分支（2026-12-18，使用者要求）：模擬的引導坦克在至黑之舞死刑前開本職業無敵。
            // 程式裡的預設不勾，舊重播檔沒有這個選項時照當時的行為；繁中預設勾選（TcDefaults）。
            new CheckBoxOption(nameof(DanceInvulnerable), "至黑之舞死刑：引導坦克開無敵", false,
                "勾選時，模擬的引導坦克在死刑前開本職業無敵（騎士神聖領域、戰士死鬥、暗騎行屍走肉、絕槍超火流星）。\n\n" +
                "勾選首領傷害時，引導坦克原本為這個死刑自己開的減傷（鐵壁、極致防禦、聖盾陣）不再開；隊友給的照常。\n\n" +
                "你自己是引導坦克時這個選項不作用，請自己開無敵或減傷。"),
            new ComboBoxOption<ApocalypseDebuff>(nameof(Initial), "初始點名", ApocalypseDebuff.Random, new Map<ApocalypseDebuff>
            {
                [ApocalypseDebuff.Random] = "隨機",
                [ApocalypseDebuff.None] = "無水",
                [ApocalypseDebuff.ShortWater] = "短水",
                [ApocalypseDebuff.MediumWater] = "中水",
                [ApocalypseDebuff.LongWater] = "長水"
            }),
            new CheckBoxOption(nameof(EqualGroups), "等機率分組代替等機率點名", true,
                "對於優先順序靠近兩側的職能，等機率點名的真隨機會導致很難練到換位的情況，故此推薦等機率分組的偽隨機點名以便練習。\n\n" +
                "開啟此選項後，會調整全隊點名的生成演算法，使玩家當前所選職能被分到兩組的機率相等。\n\n" +
                "此選項對於優先順序最高、最低的玩家無效。"),
            U7aExerciseOptions.Direction(nameof(StartDirection), "地火起始方向"),
            U7aExerciseOptions.Turn(nameof(Rotation), "地火旋轉")
        };

        [SimOption] public ApocalypseSolution Solution { get; set; }
        [SimOption] public bool SwapMeleeSpread { get; set; }
        [SimOption] public bool SwapRangedSpread { get; set; }
        [SimOption] public ApocalypseReference HalfReference { get; set; }
        [SimOption] public ApocalypseHalf Half { get; set; }
        [SimOption] public Role8 BaitTank { get; set; } = Role8.MT;
        /// <summary>繁中服分支（2026-12-18）：模擬的引導坦克在至黑之舞死刑前開無敵。</summary>
        [SimOption] public bool DanceInvulnerable { get; set; }
        [SimOption] public ApocalypseDebuff Initial { get; set; }
        [SimOption] public bool EqualGroups { get; set; }
        [SimOption] public ExerciseDirection StartDirection { get; set; }
        [SimOption] public ExerciseTurn Rotation { get; set; }
        private readonly List<EventObject> _lights = new List<EventObject>();
        private Vector2 _dance;
        private float _danceHeading;

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HalfReference, Half,
            StartDirection, Rotation, Random, GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow(40289).EffectRange,
            BaitTank, SwapMeleeSpread, SwapRangedSpread, EqualGroups);

        protected override SimPosition InitialPartyPosition(int slot)
            => IsSingleGroup ? Preposition(slot) : base.InitialPartyPosition(slot);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                for (var i = 0; i < 8; i++)
                    if (Orders[i] != 0)
                        Icon(i, 62);
                Scene.Oracle.Cast(ActionId.黑暗狂水_读条, executeOnFinish: false);
                if (IsSingleGroup)
                    MoveAll(slot => Scene.Party[slot].Pos, 13.9, 15.65);
                else
                    MoveAll(InitialStack, 13.9, 15.65);
            }, "黑暗狂水讀條並顯示分攤標記");
            timeline.At(4.88, () => Scene.Oracle.ExecuteActionEffect(ActionId.黑暗狂水_读条, Scene.Oracle), "黑暗狂水讀條結束演出");
            timeline.At(4.98, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (Orders[slot] != 0)
                        Scene.TargetEffect(ActionId.黑暗狂水_点名, slot);
            }, "延遲水點名演出");
            timeline.At(5.54, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (GroupMarkers[slot] is MarkerType marker)
                        MarkPartyMember(slot, marker);

                for (var i = 0; i < 8; i++)
                    if (Orders[i] != 0)
                    {
                        var round = Orders[i];
                        var (waterSeconds, markerSeconds) = round == 1 ? (10, 5) : round == 2 ? (29, 23) : (38, 33);
                        ApplyDelayedDarkWater(i, waterSeconds, markerSeconds);
                    }
                if (IsSingleGroup)
                    for (var slot = 0; slot < 8; slot++)
                        if (PositionOwners[slot] != slot)
                            Move(slot, InitialStack(slot), 13.9, 15.65);
            }, "賦予三組延遲水分攤");
            var waterMarks = new[] { 10.52, 28.52, 38.55 };
            timeline.AtEach(Enumerable.Range(0, waterMarks.Length), round => waterMarks[round], round =>
            {
                for (var group = 0; group < 2; group++)
                    ShowDarkWaterStackMarker(Target(round, group));
            }, _ => "延遲水分攤標記");
            // 繁中服分支（合併上游 bf607e0）：臺詞與系統提示的時機照原作者的回放。放在機制裡，單項練習、完整階段與全程都會播。
            timeline.At(8.05, () => Scene.ShowDialogue(Self, 11, OracleName, Scene.Oracle), "臺詞 暗之巫女：混沌的黑暗啊");
            timeline.At(8.05, () => Scene.Oracle.Cast(ActionId.启示_读条, target: Scene.Oracle), "啟示讀條");
            timeline.At(8.42, SpawnLights, "生成啟示地火光點");
            timeline.AtEach(Enumerable.Range(0, LightAnimationCount), LightAnimationAt, AnimateLights, _ => "啟示光點步進演出");
            timeline.At(12.77, () => Scene.PlayMapEffect(0x29, 0x20), "啟示場地魔法陣");
            timeline.At(37.96, () => Scene.PlayMapEffect(0x29, 8), "啟示地火場地效果結束");
            timeline.At(14.17, () => Scene.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎靈一擊讀條");
            timeline.At(15.56, () => ResolveWater(0), "第一輪四人水分攤");
            timeline.At(15.61, () =>
            {
                var positions = SampleFirstJump(Random);
                MoveAll(slot => positions[slot], 17.32, 18.7, true);
            }, "水分攤後散開躲碎靈一擊");
            timeline.At(17.24, () => Scene.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, Scene.Oracle), "碎靈一擊讀條結束演出");
            timeline.At(17.52, () => ResolveSpiritTaker(Scene.Oracle), "碎靈一擊鎖定與跳躍");
            timeline.At(20.34, () =>
            {
                Scene.Oracle.ExecuteActionEffectAt(ActionId.跳跃_暗, new Vector3(Center, 0), πf);
                Scene.Oracle.ActorMove(new Vector3(Center, 0), πf, 0);
                MoveAll(Spread, 25.1, 28.95, true);
            }, "回場並進入啟示分散安全區");
            timeline.At(23.7, () =>
            {
                Scene.Oracle.Cast(ActionId.暗炎喷发_读条, executeOnFinish: false);
                for (var i = 0; i < 8; i++)
                    Icon(i, 139);
            }, "暗炎噴發八人分散讀條");
            timeline.AtEach(Enumerable.Range(0, ExplosionCount), ExplosionAt,
                wave => Scene.Run(Explosions(wave).Select(point => Avoid("啟示地火", ActionId.启示_地火, point,
                    severity: MechanicFailureSeverity.Warning))), wave => $"第 {wave + 1} 輪啟示地火");
            timeline.At(27.64, () => Scene.Oracle.ExecuteActionEffect(ActionId.暗炎喷发_读条, Scene.Oracle), "暗炎噴發讀條結束演出");
            timeline.At(28.69, () => Scene.Run(Enumerable.Range(0, 8).Select(i => Spread(Roles[i] + "的暗炎噴發", i))), "八人暗炎噴發判定");
            // 外侧两人先经过前方近战的分散点，再回分摊组，不能斜穿相邻地火的圆边。
            timeline.At(28.74, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (IsTcZ && SpreadIndices[slot] >= 2)
                        MoveOuterAlongRadial(slot);
                    else
                        Move(slot, ReturnGate(slot), SpreadIndices[slot] >= 2 ? 30.2 : 29.65, 30.45, true);
            }, "分散後離開地火夾角");
            timeline.At(30.45, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    // 繁中服分支：繁中服打法的外圈在 28.74 秒已經一路排到第二水的位置（MoveOuterAlongRadial），這裡不再改。
                    if (!(IsTcZ && SpreadIndices[slot] >= 2))
                        // 繁中服分支（2026-12-23）：停到第六輪地火爆炸後（見 ApocalypseTiming.SecondStackHold）。
                        Move(slot, SecondStack(slot), 33.4, ApocalypseTiming.SecondStackHold, true);
            }, "沿安全方向按分攤組回中");
            timeline.At(31.41, () => Scene.Oracle.Cast(ActionId.暗夜舞蹈_读条, executeOnFinish: false), "至黑之舞讀條");
            timeline.At(34.53, () => ResolveWater(1), "第二輪四人水分攤");
            timeline.At(34.55, () => Move(TankSlot, TankPosition, 36.35, 37.84, true), "分攤後坦克邊出人群邊轉至 45° 貼邊引導");
            // 繁中服分支（2026-12-18，使用者要求）：只在勾選時排這個節點，沒勾選時時間軸和原本完全相同。時間見 ApocalypseData.DanceInvulnerabilityAt。
            if (DanceInvulnerable)
                timeline.At(ApocalypseData.DanceInvulnerabilityAt, () =>
                {
                    if (DanceInvulnerableActive && AliveParty.Contains(Scene.Party[TankSlot]) && Scene.Party[TankSlot].UseInvulnerability())
                        _host?.LogSim($"至黑之舞：{Roles[TankSlot]} 開無敵引導死刑。");
                }, "至黑之舞引導坦克開無敵");
            timeline.At(36.35, () => Scene.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_读条, Scene.Oracle), "至黑之舞讀條結束演出");
            timeline.At(36.81, BeginDance, "至黑之舞遠點跳躍");
            timeline.At(39.599, Knockback, "至黑之舞擊退演出與鎖定");
            timeline.At(40.5, () => MoveAll(i => FinalStack(i, _dance), 42.6, 44.2, true, gapClose: true), "擊退後近戰突進並準備第三輪分攤");
            timeline.At(43.56, () => ResolveWater(2), "第三輪四人水分攤");
            timeline.At(43.65, () => MoveAll(_ => AfterFinalStack(_dance), 45.2, 49.1), "分攤結束後回到 Boss 身後集合");
            timeline.At(43.96, () =>
            {
                Scene.Oracle.PlayVoice(8205574);
                Scene.Oracle.Cast(ActionId.脉冲星震波, target: Scene.Oracle);
                RegroupBehindDraggedBoss();
            }, "脈衝星震波讀條與語音");
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕脈衝星震波 40282 讀條 5 秒，讀完全隊受傷（P3 資料 158.52 秒）。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(43.96 + 5, () => IncomingHit(ActionId.脉冲星震波, AliveParty), "脈衝星震波結算");
            // 繁中服分支（2026-12-14）：〔FF Logs〕9 場紀錄的暗之巫女普攻（原本沒有，見 P3Schedule.ApocalypseAutoAttacks）。
            // 單獨練習與串接（P3 完整、全程）都由這裡放；P3 完整自己不放這三次，所以不會重複。
            // 單獨練習時打的是開場 SetCombatTarget 登記的預設仇恨表的一仇（MT）。
            foreach (var time in P3Schedule.ApocalypseAutoAttacks)
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P3), "暗之巫女普攻");
            timeline.At(49.1, Complete, "完成啟示練習");
            return timeline;
        }

        private void ResolveWater(int round)
        {
            var mechanics = new List<SimCheck>();
            for (var group = 0; group < 2; group++)
            {
                var target = Target(round, group);
                mechanics.Add(DarkWaterStack($"第{round + 1}輪{Roles[target]}的黑暗狂水", target, Group(group), resolvesOnDead: true));
            }
            var water = new CheckGroup(mechanics);
            if (round == 2)
                water.Resolved = _ =>
                {
                    ClearPartyMarks();
                    // 繁中服分支（使用者要求 2026-12-13）：分組標記可能用到攻擊 1，清掉後放回示範替身的攻擊 1。
                    RestoreStandInMark();
                };
            Scene.Run(water);
        }

        private void BeginDance()
        {
            const string name = "至黑之舞死刑";
            var snapshot = Simulant.SimReplay.ReplayPlayback.CaptureLock(name, Scene.Party);
            // 繁中服分支（2026-12-15）：只從存活的隊員裡挑最遠的人（陣亡的人不會被首領選中）。
            // 使用者回報：ST 在黑色光環陣亡後，跳躍目標挑到陣亡者，落點離場中心不到 2 米，ReturnForKnockback 的半徑變負數，模擬中止。
            // 全員存活時結果和原本相同；全員陣亡時照原本從所有人裡挑。
            var candidates = snapshot.Members.Where(p => !snapshot.IsDead(p.Slot)).ToArray();
            if (candidates.Length == 0)
                candidates = snapshot.Members.ToArray();
            var target = candidates.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Scene.Oracle.Pos)).First().Slot;
            var targetPosition = snapshot.Get(target).Position;
            var jumpStart = Scene.Oracle.Pos;
            _dance = JumpLanding(Scene.Oracle, targetPosition);
            _danceHeading = (float)Scene.Oracle.Pos.HeadingTo(targetPosition);
            var buster = Spread(name, target, ActionId.暗夜舞蹈_死刑, false);
            buster.LockedSnapshot = snapshot;
            buster.Rule = _ => target != TankSlot ? $"應由 {Roles[TankSlot]} 引導，實際為 {Roles[target]}。" : null;
            buster.Failed = result => Report(result.DescribeBaitFailure("至黑之舞死刑", new[] { TankSlot }, TankSlot, target)
                .WithAttribution(target == Self || TankSlot == Self || result.Participants.Any(p => p.Slot == Self)
                    ? new[] { Self } : Array.Empty<int>()), result);
            buster.Visual = result =>
            {
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。這裡的 Visual 取代了 Spread 內建的那一份，所以要自己呼叫。〔FF Logs〕至黑之舞（死刑）40182。
                IncomingHit(ActionId.暗夜舞蹈_死刑, result.HitActors);
                Scene.Oracle.ActorMove(Scene.Oracle.Entity.Pos3D, _danceHeading, 0);
                Scene.Oracle.ExecuteActionEffect(ActionId.暗夜舞蹈_死刑, Scene.Party[target], _danceHeading, result.HitActors);
                // 繁中服分支（2026-12-16，使用者回報「boss 引導完會後退一步」）：原本在這裡（死刑後 1.02 秒）把首領拉到程式算的落點。
                // 〔記錄檔〕ST 回報的重播：遊戲的跳躍動畫跟著目標當下的位置落地，ST 還在往外跑時落在程式落點外約 4 米，
                // 拉回時畫面上首領往場中走，擊退中心又照程式落點算，照畫面站位的人會被推進電網。
                // 〔FF Logs〕9 場實戰首領落地後到擊退後約 3.7 秒都不移動。改成不拉，等動畫走完採用畫面位置（AdoptLanding）。
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.02, exclude: Scene.Party[target],
                    afterMovement: () => ReturnForKnockback(target), name: "至黑之舞落點與死刑擊退");
                Scheduler.ScheduleAfter(ApocalypseData.DanceLandingAdoptDelay, () => AdoptLanding(jumpStart),
                    "至黑之舞落點採用畫面位置", finishOnMechanicFailure: true);
            };
            Scene.Run(buster);
            for (var i = 0; i < 8; i++)
                if (i != target)
                    ReturnForKnockback(i);
        }

        /// <summary>
        /// 繁中服分支（2026-12-16）：跳躍動畫走完後，落點改用畫面上首領的位置（見 <see cref="ApocalypseData.AdoptDanceLanding"/>），
        /// 擊退中心、模擬隊員的擊退前站位與之後的分攤位置都照它。畫面位置不合理時照程式算的落點，並和原本一樣把首領移過去。
        /// </summary>
        private void AdoptLanding(Vector2 jumpStart)
        {
            if (!Scene.Oracle.IsActive)
                return;
            var computed = _dance;
            var onScreen = Scene.Oracle.Pos;
            _dance = ApocalypseData.AdoptDanceLanding(computed, jumpStart, onScreen);
            _host?.LogVerbose(FormattableString.Invariant(
                $"至黑之舞落點：程式算 ({computed.X:F2}, {computed.Y:F2})，畫面 ({onScreen.X:F2}, {onScreen.Y:F2})，採用{(_dance == onScreen ? "畫面" : "程式算")}的位置。"));
            Scene.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0);
            for (var slot = 0; slot < 8; slot++)
                ReturnForKnockback(slot);
        }

        private void ReturnForKnockback(int slot)
        {
            var angle = (float)_dance.HeadingTo(Center) + (StackGroups[slot] == 0 ? -15 : 15).Deg();
            // 此公式大致可以使 30 度击退时，位于 r_max 的玩家被击退到贴场边。
            // 繁中服分支（2026-12-15）：落點離場中心不到 2 米時原式是負數，點位範圍會拋出例外而中止模擬；改成至少 0（正常落點不受影響）。
            var maxRadius = Math.Max(0f, 0.8f * (Distance(_dance, Center) - 2));
            Move(slot, SimPosition.AnnularSector(_dance, maxRadius * 0.75f, angle, maxRadius * 0.25f, 5.Deg()), 39.15, 40.4, true);
        }

        private void Knockback()
        {
            // 演出时锁定击退目标，实际位移从时间轴 40.35 秒开始。
            SimKnockback.Resolve(Scheduler, Scene.Party, KnockbackEffect.RadialFromRow(_dance, 201),
                movementAt: Origin + 40.35, name: "至黑之舞擊退位移開始");
            Scene.Oracle.ActorMove(new Vector3(_dance, 0), _danceHeading, 0);
            Scene.Oracle.ExecuteActionEffectAt(ActionId.暗夜舞蹈_跳跃, new Vector3(_dance, 0), _danceHeading);
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕至黑之舞（跳躍）40183，全隊。
            IncomingHit(ActionId.暗夜舞蹈_跳跃, AliveParty);
        }

        /// <summary>
        /// 繁中服分支（2026-12-23，使用者要求拖動首領）：P3 完整的 152.23 空檔會把暗之巫女拖離至黑之舞的落點，43.65 秒的集合點卻是照落點算的。
        /// 脈衝星震波開始讀條、她停下來之後，改照她實際的位置集合，才會仍在她身後。沒有移動時不重發；單獨練習沒有拖動的空檔，不會執行。
        /// </summary>
        private void RegroupBehindDraggedBoss()
        {
            if (Embedded && UptimePositioning && Distance(Scene.Oracle.Pos, _dance) > 0.5f)
            {
                var boss = Scene.Oracle.Pos;
                MoveAll(_ => AfterFinalStack(boss), 45.2, 49.1);
            }
        }

        private void SpawnLights()
        {
            for (var i = 0; i < 10; i++)
            {
                var dir8 = i < 8 ? i : FirstLightDir8 + (i == 8 ? 0 : 4);
                var point = i < 8 ? Center + PolarDir8(14, dir8) : Center;
                _lights.Add(Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = (byte)(20 + i),
                    BaseId = 0x1EB0FF,
                    EventId = 0x800375BF,
                    Pos = new Vector3(point, 0),
                    // 场中光点直接朝起始方向；外围 EObj 按切线朝向播放圆弧动画。
                    Heading = (float)(dir8 - (i < 8 ? Turn * 2 : 0)).Dir8ToRad(),
                    SharedTimelineState = 4,
                    Arg = (uint)((i < 8 ? 0x42 + Mod(-i, 8) : i == 8 ? 0x40 : 0x41) << 16) | 3,
                    TargetableFlags = 5
                }));
            }
        }

        private void AnimateLights(int beat)
        {
            if (beat <= 1)
            {
                Scene.PlayEObjAnimation(_lights[8], 4, 1);
                Scene.PlayEObjAnimation(_lights[9], 4, 1);
            }
            // 顺逆时针分别使用 0x10/0x20、0x40/0x80 播放及收尾；每拍最多续播三组圆弧。
            var animation = (ushort)(Turn > 0 ? beat == 4 ? 0x20 : 0x10 : beat == 4 ? 0x80 : 0x40);
            for (var trail = Math.Max(0, beat - 2); trail <= beat; trail++)
            {
                var dir8 = Mod(FirstLightDir8 - Turn * trail, 8);
                // 从第二拍起，上一拍推进到的那对光点在同一拍内连续播放两次。（上游 cbf4e3c：畫面不變，補上缺的 8 行日誌）
                var repeats = trail == beat - 1 ? 2 : 1;
                for (var i = 0; i < repeats; i++)
                {
                    Scene.PlayEObjAnimation(_lights[dir8], 4, animation);
                    Scene.PlayEObjAnimation(_lights[(dir8 + 4) % 8], 4, animation);
                }
            }
        }

        private static readonly int[] BalancedPriority = { 0, 1, 4, 5, 2, 3, 6, 7 };
        private static readonly Lazy<List<int[]>[,,]> BalancedAssignments = new Lazy<List<int[]>[,,]>(CreateBalancedAssignments);
        internal const int LightAnimationCount = 5;
        // 繁中服分支（2026-12-23）：地火的數值移到 ApocalypseTiming（沒有改）。
        internal const int ExplosionCount = ApocalypseTiming.ExplosionCount;
        internal static double LightAnimationAt(int step) => 14.816 + 2.003 * step;
        internal static double ExplosionAt(int volley) => ApocalypseTiming.ExplosionAt(volley);
        internal int[] Orders;
        internal readonly int[] StackGroups = new int[8];
        internal readonly int[] SpreadGroups = new int[8];
        internal readonly int[] SpreadIndices = new int[8];
        internal readonly MarkerType?[] GroupMarkers = new MarkerType?[8];
        /// <summary>点名后的站位编号：普通单分组继承换位对象，标点分组改用组内头标顺序。</summary>
        internal readonly int[] PositionOwners = Enumerable.Range(0, 8).ToArray();
        internal int FirstLightDir8;
        internal int Turn;
        internal int ThreeDir8;
        internal int TankSlot;
        /// <summary>
        /// 繁中服分支（2026-12-18）：這一場由模擬的引導坦克開無敵（勾了選項，引導坦克也不是練習者本人）。
        /// P3 完整用它決定首領傷害要不要略過引導坦克自己的減傷（ApocalypseData.IsDanceSelfMitigation）。
        /// </summary>
        internal bool DanceInvulnerableActive => DanceInvulnerable && IsSimulated(TankSlot);
        internal int TankDir8;
        internal bool IsSingleGroup { get; private set; }
        /// <summary>繁中服分支新增：選了「TH／DPS 換組＋固定散開」。</summary>
        internal bool IsTcZ { get; private set; }
        private bool _swapInner, _swapOuter;
        private int SeatOf(int owner) => ApocalypseData.Seat(owner, _swapInner, _swapOuter);
        private readonly Vector2[] _firstJump = new Vector2[8];
        private float _spiritTakerRadius;
        private int FireDirection(int slot) =>
            ApocalypseData.FireDirection(ThreeDir8, Turn, SpreadIndices[slot], IsTcZ) + SpreadGroups[slot] * 4;

        internal void AssignPositions(int self, ApocalypseDebuff debuff, ApocalypseSolution solution, ApocalypseReference reference, ApocalypseHalf half,
            ExerciseDirection start, ExerciseTurn turn, Random random, float spiritTakerRadius, Role8 tank = Role8.MT,
            bool swapMeleeSpreadPositions = false, bool swapRangedSpreadPositions = false, bool equalGroups = true)
        {
            _spiritTakerRadius = spiritTakerRadius;
            IsSingleGroup = solution > ApocalypseSolution.DoubleNA;
            IsTcZ = solution == ApocalypseSolution.SingleTcZ;
            var initial = (int)debuff.ResolveRandom(random);
            var prio = solution == ApocalypseSolution.DoubleCN ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == ApocalypseSolution.DoubleHTDH || solution == ApocalypseSolution.SingleHTDH ? new[] { 2, 0, 1, 4, 5, 6, 7, 3 } :
                solution == ApocalypseSolution.DoubleNA || solution == ApocalypseSolution.SingleJP ? new[] { 3, 2, 1, 0, 4, 5, 6, 7 } :
                // 繁中服分支：換組規則和日服相同（H21 > T21 > D1-4）。
                IsTcZ ? ApocalypseData.TcSwapPriority.ToArray() :
                solution == ApocalypseSolution.SingleReverseD ? new[] { 0, 1, 2, 3, 7, 6, 5, 4 } :
                solution == ApocalypseSolution.SingleBalanced ? BalancedPriority : Enumerable.Range(0, 8).ToArray();
            var rank = Array.IndexOf(prio, self);
            // 两端职能保持原规则，其他职能可先等概率选择自身的组别。
            var balanceSelf = equalGroups && rank > 0 && rank < prio.Length - 1;
            Orders = balanceSelf && solution == ApocalypseSolution.SingleBalanced
                ? DrawBalanced(self, initial, random)
                : AssignmentRandom.EqualDraw(Enumerable.Range(0, 8).Select(i => i / 2).ToArray(), random, self,
                    value => value == initial, balanceSelf ? prio : null);
            var doubleGroups = !IsSingleGroup;
            // 同点名的两人按优先级分为左、右；单分组只让原侧别不符的人换位。
            // 繁中服分支：繁中服打法用 ApocalypseData.Groups（算法和 OrderForGroups 的非平衡路徑相同，抽出來做單元測試）；
            // 原作者的選項照舊走 OrderForGroups，上游修改它時會跟著生效。
            if (IsTcZ)
                Array.Copy(ApocalypseData.Groups(Orders, prio), StackGroups, 8);
            else
            {
                var ordered = OrderForGroups(Orders, prio, solution == ApocalypseSolution.SingleBalanced);
                for (var i = 0; i < 8; i++)
                    StackGroups[ordered[i]] = i % 2;
            }
            if (solution == ApocalypseSolution.SingleBalanced)
            {
                var markers = new[] { MarkerType.Attack1, MarkerType.Attack2, MarkerType.Attack3, MarkerType.Attack4,
                    MarkerType.Bind1, MarkerType.Bind2, MarkerType.Bind3, MarkerType.Square };
                for (var group = 0; group < 2; group++)
                {
                    var members = prio.Where(slot => StackGroups[slot] == group).ToArray();
                    for (var index = 0; index < members.Length; index++)
                    {
                        PositionOwners[members[index]] = group * 4 + index;
                        GroupMarkers[members[index]] = markers[group * 4 + index];
                    }
                }
            }
            // 每個人只拿一個座位。移入者接手對側空位，留組者保留自己的方向。
            if (IsSingleGroup && solution != ApocalypseSolution.SingleBalanced)
                ApocalypseData.AssignSingleGroup(StackGroups, PositionOwners);
            _swapInner = IsTcZ && swapMeleeSpreadPositions;
            _swapOuter = IsTcZ && swapRangedSpreadPositions;
            for (var i = 0; i < 8; i++)
            {
                SpreadGroups[i] = doubleGroups ? i / 4 : StackGroups[i];
                SpreadIndices[i] = SeatOf(PositionOwners[i]);
            }

            // 碎灵一击先按左右分摊组展开，与稍后的地火分散使用不同站位。
            var farHealer = prio.First(i => i == 2 || i == 3);
            var farRanged = StackGroups[7] == 1 ? 7 : 6;
            for (var slot = 0; slot < 8; slot++)
            {
                var side = StackGroups[slot] == 0 ? -1 : 1;
                if (doubleGroups)
                {
                    _firstJump[slot] = slot == 0 ? new Vector2(0, -7.5f) : slot == 1 ? Vector2.Zero :
                        slot == 4 ? new Vector2(side * 7.5f, 0) : slot == 5 ? new Vector2(0, 7.5f) :
                        slot == farHealer ? new Vector2(-13, 0) : slot == farRanged ? new Vector2(13, 0) :
                        new Vector2(side * 7.071068f, slot < 4 ? -7.071068f : 7.071068f);
                }
                else
                {
                    var index = SpreadIndices[slot];
                    // 左组面朝场中时，纵向后退对应 X 负向，横向对应 Y；右组整体旋转 180°。
                    var position = new Vector2(index < 2 ? -4.5f : -13, index % 2 == 0 ? -4.5f : 4.5f);
                    _firstJump[slot] = side < 0 ? position : -position;
                    // 繁中服分支：繁中服打法兩組在北偏西／南偏東，散開點跟著轉（內圈橫移、外圈斜後退，〔攻略〕PDF 第 6 頁）。
                    if (IsTcZ)
                        _firstJump[slot] = ApocalypseData.TcFrame(_firstJump[slot]);
                }
            }

            // 其他攻略的互換選項只調整地火。繁中已在預站位套用。
            if (!IsTcZ)
                for (var slot = 0; slot < 8; slot++)
                    if (SpreadIndices[slot] < 2 ? swapMeleeSpreadPositions : swapRangedSpreadPositions)
                        SpreadIndices[slot] ^= 1;

            FirstLightDir8 = (int)start.ResolveRandom(random);
            Turn = turn.ResolveRandom(random) == ExerciseTurn.Clockwise ? 1 : -1;
            var halfStart = half == ApocalypseHalf.NorthToSouthwest ? 0 : -1;
            // 繁中服分支：公式搬到 ApocalypseData（內容相同），方便和攻略的八種型態對照測試。
            var dir8 = reference == ApocalypseReference.FirstFire ? ApocalypseData.FirstFireDir8(FirstLightDir8, Turn, halfStart)
                : reference == ApocalypseReference.GroupSafe ? ApocalypseData.GroupSafeDir8(FirstLightDir8, Turn, halfStart)
                : ApocalypseData.DriverSafeDir8(FirstLightDir8, Turn, halfStart);
            ThreeDir8 = Mod(dir8, 8);
            TankSlot = (int)tank - 1;
            TankDir8 = ApocalypseData.BaitDir8(ThreeDir8, Turn, StackGroups[TankSlot]);
        }

        private static int[] DrawBalanced(int self, int initial, Random random)
        {
            var group = random.Next(2);
            var candidates = BalancedAssignments.Value[self, initial, group];
            return candidates[random.Next(candidates.Count)].ToArray();
        }

        private static List<int[]>[,,] CreateBalancedAssignments()
        {
            // 自动双近双远还取决于其他点名组合；只枚举一次全部 2520 种合法点名，再按自身点名和组别直接抽取。
            var assignments = new List<int[]>[8, 4, 2];
            for (var self = 0; self < 8; self++)
                for (var kind = 0; kind < 4; kind++)
                    for (var group = 0; group < 2; group++)
                        assignments[self, kind, group] = new List<int[]>();
            var orders = new int[8];
            var remaining = new[] { 2, 2, 2, 2 };
            Add(0);
            return assignments;

            void Add(int slot)
            {
                if (slot == orders.Length)
                {
                    var candidate = orders.ToArray();
                    var ordered = OrderForGroups(candidate, BalancedPriority, true);
                    for (var index = 0; index < ordered.Length; index++)
                        assignments[ordered[index], candidate[ordered[index]], index % 2].Add(candidate);
                    return;
                }
                for (var kind = 0; kind < remaining.Length; kind++)
                    if (remaining[kind] > 0)
                    {
                        orders[slot] = kind;
                        remaining[kind]--;
                        Add(slot + 1);
                        remaining[kind]++;
                    }
            }
        }

        private static int[] OrderForGroups(int[] orders, int[] priority, bool balanced)
        {
            var ordered = priority.OrderBy(slot => orders[slot]).ToArray();
            if (!balanced)
                return ordered;

            var mixed = Enumerable.Range(0, 4).Where(i => Near(ordered[i * 2]) != Near(ordered[i * 2 + 1])).ToArray();
            for (var i = mixed.Length / 2; i < mixed.Length; i++)
            {
                var offset = mixed[i] * 2;
                (ordered[offset + 1], ordered[offset]) = (ordered[offset], ordered[offset + 1]);
            }
            if (Array.IndexOf(ordered, 0) % 2 != 0)
                for (var i = 0; i < 8; i += 2)
                {
                    (ordered[i + 1], ordered[i]) = (ordered[i], ordered[i + 1]);
                }
            return ordered;
        }

        private static bool Near(int slot) => slot < 2 || slot == 4 || slot == 5;
        internal int Target(int round, int group) => Enumerable.Range(0, 8).Single(i => Orders[i] == round + 1 && StackGroups[i] == group);
        internal int[] Group(int group) => Enumerable.Range(0, 8).Where(i => StackGroups[i] == group).ToArray();
        internal SimPosition Preposition(int slot) => PrepositionFor(slot);

        private SimPosition PrepositionFor(int owner)
        {
            var diagonal = (float)(1.5 / Math.Sqrt(2));
            var index = SeatOf(owner);
            var position = new Vector2(-8 + (index < 2 ? diagonal : -diagonal), index % 2 == 0 ? -diagonal : diagonal);
            var offset = owner < 4 ? position : -position;
            // 繁中服分支：繁中服打法 TH 組在 A 和 4 中間、DPS 組在 2 和 C 中間（〔攻略〕PDF 第 3 頁）；
            // 離場中的距離與內外列間距沿用原作者（〔自訂〕，PDF 沒寫）。
            if (IsTcZ)
                offset = ApocalypseData.TcFrame(offset);
            return SimPosition.Ellipse(Center + offset, 1);
        }

        internal SimPosition InitialStack(int slot)
        {
            if (IsSingleGroup)
                return PrepositionFor(PositionOwners[slot]);
            var center = Center + new Vector2(StackGroups[slot] == 0 ? -8 : 8, 0);
            return SimPosition.Ellipse(center + Polar(1.5f, center.HeadingTo(FirstJump(slot).Midpoint())), 0.5f);
        }

        internal SimPosition FirstJump(int slot) => SimPosition.Ellipse(Center + _firstJump[slot], IsSingleGroup ? 1 : 0.1f);

        internal Vector2[] SampleFirstJump(Random random)
        {
            var positions = new Vector2[8];
            var minimum = _spiritTakerRadius + 0.1f;
            // 保留各点指定的容差，避免随机落点使假队员互相波及。
            for (var attempt = 0; attempt < 32; attempt++)
            {
                for (var slot = 0; slot < 8; slot++)
                    positions[slot] = FirstJump(slot).Sample(random);
                if (Enumerable.Range(0, 8).All(slot => Enumerable.Range(0, slot)
                    .All(other => Vector2.DistanceSquared(positions[slot], positions[other]) > minimum * minimum)))
                    return positions;
            }
            return Enumerable.Range(0, 8).Select(slot => FirstJump(slot).Midpoint()).ToArray();
        }

        internal SimPosition Spread(int slot)
        {
            var dir8 = FireDirection(slot);
            var index = SpreadIndices[slot];
            var offset = index < 2 ? PolarDir8(10.25f, dir8)
                : PolarDir8(17.5f, dir8) + PolarDir8(index == 2 ? -3.5f : 3.5f, dir8 + 2);
            return SimPosition.Ellipse(Center + offset, 0.25f);
        }

        internal SimPosition ReturnGate(int slot)
        {
            var dir8 = FireDirection(slot);
            return SimPosition.Ellipse(Center + PolarDir8(SpreadIndices[slot] < 2 ? 4.5f : 10.25f, dir8), 0.1f);
        }

        /// <summary>繁中服分支新增：外圈分散點沿外側橫移到自己那條放射線的那一點（離場中 17.5 米，同外圈分散點）。</summary>
        internal Vector2 OuterRadialPoint(int slot) => Center + PolarDir8(17.5f, ThreeDir8 + SpreadGroups[slot] * 4);

        /// <summary>
        /// 繁中服分支新增：繁中服打法的外圈先沿外側橫移到自己那條放射線，再沿線直進，停在第二水的位置
        /// （〔攻略〕PDF 第 8 頁「外圈先橫移、再沿線回中央」「第二水停在自己這一側」，回中是一口氣跑完）。
        /// 用指定途經點一次走完（做法同 P23光之失控.MoveAroundPuddle）：轉彎不停，按全程判斷衝刺。
        /// 時間：己組放射線上離場中 14 米那一點在第 4 輪（32.03 秒）爆炸，要在那之前進到第二水的位置。
        /// 2026-12-13 使用者實測的模擬重播量到：先走到回中點、30.45 秒再接原作者「33.4 秒到第二水」那一步時，
        /// 外圈 30.45 秒還在離場中約 11 米，第 4 輪時離爆炸中心只剩約 9.0～9.4 米（〔推論〕地火半徑若是 BossMod 的 9 米就幾乎擦到）。
        /// 改成一路排到第二水、31.0 秒到位：全程約 16.8 米，以跑速 6 來不及，替身會衝刺（7.8）。
        /// </summary>
        private void MoveOuterAlongRadial(int slot)
        {
            // 和 SimPresetBase.Move 相同的條件：本人不是示範模式時不指揮。
            if (IsSolo || !IsSimulated(slot) || !CanDirect(slot))
                return;
            Scene.Party[slot].MoveForMechanic(SecondStack(slot), new[] { OuterRadialPoint(slot), ReturnGate(slot).Midpoint() },
                Origin + 31.0, Origin + ApocalypseTiming.SecondStackHold);
        }

        internal SimPosition SecondStack(int slot)
        {
            // 从人群方向朝单人方向为正；人群 -5°～30°，引导 T 固定 30°，判定后再边出去边修正至 45°。
            var dir8 = ThreeDir8 + StackGroups[slot] * 4;
            return SimPosition.AnnularSector(Center, 4.4f, dir8.Dir8ToRad() + (Turn * (slot == TankSlot ? 30 : 12.5)).Deg(),
                0.4f, (slot == TankSlot ? 0 : 17.5).Deg());
        }

        internal Vector2 TankPosition => Center + PolarDir8(18, TankDir8);
        internal SimPosition FinalStack(int slot, Vector2 landing)
            => SimPosition.AnnularSector(landing, Near(slot) ? 12 : 14,
                landing.HeadingTo(Center) + (StackGroups[slot] == 0 ? -25 : 25).Deg(),
                1, 8.Deg());

        internal SimPosition AfterFinalStack(Vector2 landing)
            => SimPosition.Ellipse(landing + Polar(7, landing.HeadingTo(Center)), 3);

        internal Vector2[] Explosions(int volley)
        {
            var result = new List<Vector2>();
            for (var step = volley; step >= volley - 2; step--)
            {
                if (step < -1)
                    continue;
                var position = step == -1 ? Center : Center + PolarDir8(14, FirstLightDir8 - Turn * step);
                result.Add(position);
                result.Add(2 * Center - position);
            }
            return result.ToArray();
        }
    }
}
