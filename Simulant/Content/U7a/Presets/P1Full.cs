using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;
using System;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服移植時新增：把 P1 現有的預設依實戰順序串起來。
    // 各段的起點取自 cactbot futures_rewritten.txt 與一份公開 FFLogs 記錄的技能時間，並與使用者提供的減傷時間軸截圖核對（以開怪為零點）：
    //   暴風破讀條 7.4、樂園絕技 31.2、暴風破（分身）48.9、本體重新出現 80.4、光焰圓光 81.5、罪壤斷 93.3、
    //   光焰圓光 117.3、連鎖爆印銘刻 125.8、狂暴讀條 150.5。
    // 連鎖爆印銘刻＋踩塔由 P15 負責；狂暴讀條在爆印引爆後開始（cactbot：狂暴開始讀條 150.5、結算 160.2，換算為 143.1 與 152.8）。
    // 2026-12-12 起時間表改用九場 FF Logs 紀錄的中位數（見 Data/P1Schedule.cs），狂暴開始讀條為 151.12。
    [PhaseSelectionOrder(1.9)]
    internal sealed class P1完整 : U7aPreset
    {
        public override string Name => "P1 完整";
        public override string Author => "Claude（串接現有預設）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照。\n\n" +
            "依實戰順序連續演出：暴風破＋連鎖爆印銘刻 → 樂園絕技 → 暴風破（分身）＋光輪召喚 → 光焰圓光 → 罪壤斷 → 光焰圓光 → 連鎖爆印銘刻＋踩塔 → 狂暴。\n\n" +
            "實戰要在狂暴讀完前打完 P1，首領血量照「首領血量歸零時間」播放（或勾選依輸出扣血），狂暴讀完前沒有歸零就全員陣亡。各段的分攤/分散、火雷等一律隨機；" +
            "各段的細節與單獨練習時相同，光輪召喚與踩塔的部分仍待實戰記錄校正。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new CheckBoxOption(nameof(SouthQueue), "罪壤斷用繁中打法（南邊排隊）", true,
                "與「P1-3 罪壤斷」的同名選項相同。取消勾選時使用該預設的預設站法。"),
            P10旋风破.PowderMarkOption(nameof(FirstPowderMark), "第一次連鎖爆印銘刻（暴風破後）"),
            P10旋风破.PowderMarkOption(nameof(SecondPowderMark), "第二次連鎖爆印銘刻（踩塔前）"),
            new IntegerOption(nameof(KillTime), "首領血量歸零時間（秒，0 為不扣血）", P1Schedule.DefaultKillTime, 160, 0,
                "首領血量會依時間等速下降，在開怪後這個秒數歸零並結束本輪；首領消失期間不扣血。" +
                "這只是照時間播放，和實際輸出無關，不是真正的 DPS 檢測。狂暴在 151.1 秒開始讀條、約 161 秒讀完，預設在讀到約 2/3 時歸零（日野打法的建議）。"),
            DamageOption(),
            FoodOption(),
            IncomingOption(),
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。倒數以聊天訊息顯示，不是遊戲內建的倒數畫面。"),
            new IntegerOption(nameof(CountdownSound), "倒數音效（每秒）", 12, 16, 0,
                "最後 5 秒每秒播放的遊戲內建聊天音效編號，對應巨集的 <se.1> 到 <se.16>，0 為無聲。"),
            new IntegerOption(nameof(StartSound), "倒數音效（開始與結束）", 4, 16, 0,
                "倒數開始與戰鬥開始時播放的遊戲內建聊天音效編號，對應巨集的 <se.1> 到 <se.16>，0 為無聲。")
        };

        // 以下時間以開怪（倒數結束）為零點。開怪後 7.4 秒才開始讀暴風破（cactbot：讀條結束 13.9，讀條 6.5 秒）。
        // 數值集中在 Data/P1Schedule.cs（含各項來源）；這裡保留原本的名稱，其餘程式碼不必更動。
        private const double OpeningCastAt = P1Schedule.OpeningCastAt;
        private const double UtopianSkyAt = P1Schedule.UtopianSkyAt;
        private const double ImageCyclonicAt = P1Schedule.ImageCyclonicAt;
        private const double BossReturnsAt = P1Schedule.BossReturnsAt;
        private const double FirstGloryAt = P1Schedule.FirstGloryAt;
        private const double FallOfFaithAt = P1Schedule.FallOfFaithAt;
        private const double SecondGloryAt = P1Schedule.SecondGloryAt;
        private const double LastTankbusterAt = P1Schedule.LastTankbusterAt;
        // 首領普攻。前八次取自公開 FFLogs 記錄的事件時間（毫秒級）；最後兩次那場已打完 P1，取自使用者提供的減傷時間軸截圖（精度 1 秒）。
        // 各段起點也依同一份記錄微調：樂園絕技爆印 40.38、分攤 50.19；分身暴風破第一發 56.48；光焰圓光 86.51、122.05；連鎖爆印銘刻 24.25、130.56。
        // 罪壤斷前後的三次（1:29、1:32、1:56）由罪壤斷預設自己安排，這裡不重複。
        private static readonly double[] AutoAttacks = P1Schedule.AutoAttacks;
        private const float GloryCast = P1Schedule.GloryCast;
        private const double EnrageAt = P1Schedule.EnrageAt;
        private const float EnrageCast = P1Schedule.EnrageCast;

        private bool _defeated;
        // 整場串接用：P1 在首領血量歸零時結束（沒有設定歸零時間時是狂暴讀完；依輸出扣血時是實際被打倒的時間）。
        internal override double EmbedDuration
            => _defeatedAt ?? (KillTime > 0 && Math.Max(KillTime, 20) < EnrageAt + EnrageCast ? Math.Max(KillTime, 20) : EnrageAt + EnrageCast + 2);
        internal override bool EmbedEndsOnItsOwn => DamageActive;
        private double? _defeatedAt;
        private BossHealth _health;
        // 〔FF Logs〕一份公開通關紀錄：首領血量歸零 0.17 秒後 P2 的場地切換（以四劍斬開始讀條往前 10.3 秒推得）。
        internal override double EmbedNextPhaseAt => EmbedDuration + 0.17;

        private P10旋风破 _opening;
        private P11乐园绝技 _utopianSky;
        private P12b光轮召唤 _turnOfHeavens;
        private P13罪壤断 _fallOfFaith;
        private P15踩塔 _explosions;

        [SimOption(IsOptional = true)] public bool SouthQueue { get; set; } = true;
        [SimOption(IsOptional = true)] public PowderMarkHandling FirstPowderMark { get; set; }
        [SimOption(IsOptional = true)] public PowderMarkHandling SecondPowderMark { get; set; }

        /// <summary>
        /// 舊版（tc.6）的「連鎖爆印銘刻讀條中換 T」勾選，只供舊重播檔還原（繁中服分支，模擬重播）。
        /// 沒有 SimOption 標記，不會出現在介面，也不會被新的紀錄記下。
        /// </summary>
        [ReplayLegacyOption]
        internal bool TankSwap
        {
            set
            {
                FirstPowderMark = value ? PowderMarkHandling.TankSwap : PowderMarkHandling.Solo;
                SecondPowderMark = FirstPowderMark;
            }
        }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        [SimOption(IsOptional = true)] public int KillTime { get; set; } = P1Schedule.DefaultKillTime;
        // 樂園絕技結算的同一刻首領消失，到光輪召喚結束後才重新出現，這段期間不扣血。
        // 繁中服分支（2026-12-14）：〔FF Logs〕9 場都在讀條開始後 3.97 秒結算並無法選中（UtopianSkyData.ResolveAt），
        // 原本是 4.5 秒（舊的消失時間），血量軌跡跟著改。
        private const double BossLeavesAt = UtopianSkyAt + UtopianSkyData.ResolveAt;
        [SimOption(IsOptional = true)] public int CountdownSound { get; set; } = 12;
        [SimOption(IsOptional = true)] public int StartSound { get; set; } = 4;
        private const double BaseLeadIn = 4;

        /// <summary>
        /// 依輸出扣血從開怪前幾秒開始算練習者的命中（繁中服分支，2026-12-14）：
        /// 倒數時詠唱的第一發（例如騎士的聖靈）在詠唱剩滑步時間時就結算，比開怪早約 0.5 秒；
        /// 原本在開怪才登記首領，這一發不算（ST 回報附的外掛日誌：倒數 −1.5 秒詠唱聖靈，t≈−0.5 結算，沒有扣血）。
        /// 〔FF Logs〕扣血資料那一場的騎士開怪那一發在零點後 0.67 秒打中，有算在那個位置的份裡。
        /// 〔自訂〕2 秒：涵蓋正常的倒數讀條，太早出手（實戰會提早開怪）不算。
        /// </summary>
        private const double PrepullCreditSeconds = 2;
        protected override double OpeningLeadIn => Math.Max(BaseLeadIn, Countdown);

        public P1完整() : base(18, 9707)
        {
        }

        // 繁中服分支（2026-12-15）：首領傷害（實驗性）。勾選時假隊友的職業與血量上限固定成參考那一場的紀錄；沒勾選時回傳 null，行為不變。
        // 用 IncomingActive（由最上層決定）而不是 IncomingMode：從段落開始的重播可能只把子段落的 IncomingMode 設起來，
        // 但 StartIncoming 不會執行，這時不能把隊員職業與血量改掉。〔自訂〕
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingActive
            ? FruDamageData.SlotJob.Select(job => AutoRole.Fixed((Job)job)).ToArray()
            : null;

        protected override IReadOnlyList<uint> PartyMaxHp => IncomingActive
            ? FruIncomingData.MaxHp.Select(hp => (uint)hp).ToArray()
            : null;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        // ── 繁中服分支（重播跳轉）：重播可以從 P1 的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;
        // 接續時不等開場倒數。
        protected override double ReplaySeekLeadIn => BaseLeadIn;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）。
        /// 位置、血量、狀態、可否選中、仇恨由重播照紀錄還原；這裡補首領的跟隨方式，以及樂園絕技被略過時首領的離場。
        /// </summary>
        private protected override void PrepareReplaySeek(SimReplay.ReplaySegment start)
        {
            var cut = SeekCut;
            ScheduleAtOrNow(cut, () =>
            {
                // 開怪到暴風破讀條由上層節點處理；之後只面向一仇，空檔內可被拉動（P1Schedule.MovableWindows）。
                if (cut > OpeningCastAt)
                {
                    var changes = new List<(double, BossFollow)> { (OpeningCastAt, BossFollow.Hold), (OpeningConesEndAt, BossFollow.Turn) };
                    changes.AddRange(WindowChanges(P1Schedule.MovableWindows));
                    ApplyFollow(Boss, SimReplay.ReplaySeek.StateAt(cut, BossFollow.Turn, changes));
                }
                // 樂園絕技結算到本體重新出現之間首領不在場；從光輪召喚接續時樂園絕技沒有執行，由這裡讓它離場。
                if (cut > BossLeavesAt && cut < BossReturnsAt)
                {
                    Boss.SetTargetable(false);
                    Scene.EntityManager.SetEnemyListVisibility(Boss, false);
                    Boss.Entity.DisableDraw();
                }
            }, "重播接續：還原絕命戰士的狀態");
            if (cut > BossLeavesAt && cut < BossReturnsAt)
                ScheduleAtOrNow(BossReturnsAt, () => Boss.Entity.EnableDraw(), "重播接續：絕命戰士重新顯示");
        }

        protected override void PrepareExercise()
        {
            // 繁中服分支：兩次連鎖爆印銘刻各自選換 T 或不換（全程照 FruStrategy）。
            var firstMark = RunStrategy?.FirstPowderMark ?? FirstPowderMark;
            var secondMark = RunStrategy?.SecondPowderMark ?? SecondPowderMark;
            // 繁中服分支：把全程實際採用的選擇寫回本預設自己的選項。重播檔結尾記的是本段的選項值，
            // 不寫回的話，從全程紀錄單獨重播這一段會拿到預設值而不是當時的選擇。
            FirstPowderMark = firstMark;
            SecondPowderMark = secondMark;
            _opening = new P10旋风破 { SkipOpeningAttacks = true, FirstPowderMark = firstMark };
            _utopianSky = new P11乐园绝技();
            _turnOfHeavens = new P12b光轮召唤 { EmbedDelay = 2 };
            // 全程設定攻略方式時照它（FruStrategy），否則照本預設的選項。
            _fallOfFaith = RunStrategy != null
                ? new P13罪壤断 { SouthQueue = RunStrategy.SouthQueue, EastWest = RunStrategy.EastWest }
                : new P13罪壤断 { SouthQueue = SouthQueue };
            _explosions = new P15踩塔 { SecondPowderMark = secondMark };
            foreach (var part in Parts)
                part.Embed(this);
        }

        private IEnumerable<U7aPreset> Parts => new U7aPreset[] { _opening, _utopianSky, _turnOfHeavens, _fallOfFaith, _explosions };

        // 全隊從副本入口開始（P1 的進場座標 <100, 115>，即場地中心往南 15）。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 15), 1.8f);

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 依序讓各段生成自己的分身與光輪，全部就緒後才開始。
            var parts = Parts.ToArray();
            void Next(int index)
            {
                if (index == parts.Length)
                    ready();
                else
                    parts[index].EmbedActors(this, () => Next(index + 1));
            }
            Next(0);
        }

        // ── 首領的位置與面向〔九場〕（2026-12-12，九場 FF Logs 公開通關紀錄都相同）──
        // 開怪時首領在北 10 米、面朝南，MT 在第一個機制前把它拉到場中附近（紀錄約 5 秒，停在北 0.8 米左右）；
        // 暴風破讀條開始到最後一發扇形，面向鎖定朝北；之後跟隨一仇。28.45 與 132.95 秒首領自己回到場中正中央。
        private static readonly Vector2 BossStart = new Vector2(0, -10);
        private static double OpeningConesEndAt => OpeningCastAt + CyclonicBreakData.BossFirstConeAt + CyclonicBreakData.ConeInterval * 3 + 0.05;

        /// <summary>模擬 MT 開怪後要站的位置：首領停在離 MT 7.5 米（碰撞半徑 5 加追擊距離 2.5）處，也就是北 0.8 米。〔自訂〕</summary>
        private Vector2 PullSpot => Center + new Vector2(0, -0.8f + Boss.Entity.HitboxRadius + 2.5f);

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事：越早越好，之前加上的護盾不會進帳本。
            StartIncoming(1);
            // 繁中服分支（2026-12-14）：同一首領期間仇恨接續（見 Scene.SetTankTarget）。
            Scene.KeepEnmity = true;
            // 開怪前隊友不動手：先清掉戰鬥目標，開怪時再建立仇恨並指回首領。
            Scene.EntityManager.SetCombatTarget(null);
            HoldBoss(Boss);
            Boss.ActorSetPos(new Vector3(Center + BossStart, 0), 0);
            ScheduleAtOrNow(0, () =>
            {
                FaceTopEnmity(Boss);
                // 開怪時首領可以被拉動（不論 MT 是不是練習者），把它拉到場中是 MT 的工作。
                Boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                Scene.EntityManager.SetCombatTarget(Boss);
            }, "開怪：建立仇恨，隊友開始攻擊");
            // 繁中服分支（重播跳轉）：重播從段落接續時不倒數（開場已經過了）。
            if (Countdown > 0 && !IsReplaySeek)
            {
                // 倒數期間隊友留在入口，戰鬥開始才走位（使用者說明）。
                ScheduleAtOrNow(-Countdown, () => GameChat.SendEcho($"戰鬥開始倒數 {Countdown} 秒。", StartSound), "開場倒數");
                for (var second = Math.Min(5, Countdown - 1); second >= 1; second--)
                {
                    var remaining = second;
                    ScheduleAtOrNow(-remaining, () => GameChat.SendEcho($"{remaining}", CountdownSound), "開場倒數");
                }
                ScheduleAtOrNow(0, () => GameChat.SendEcho("戰鬥開始！", StartSound), "開場倒數結束");
            }

            foreach (var time in new[] { -3.95, -2.5, -1.0 })
            {
                ScheduleAtOrNow(time, () =>
                {
                    _utopianSky.HideAllImages();
                    _turnOfHeavens.HideEverything();
                }, "隱藏後面段落才會出現的分身與光輪");
            }

            if (DamageActive)
                ScheduleAtOrNow(-PrepullCreditSeconds, () =>
                {
                    // 依輸出扣血：首領的血量照紀錄扣，練習者自己的份要自己打（取代「首領血量歸零時間」）。
                    // 繁中服分支（2026-12-14）：提早到開怪前開始，倒數時詠唱的第一發才算得到（見 PrepullCreditSeconds）。
                    // 開怪前的時間不能排進 SimTimeline（只接受零點之後），所以和開場倒數一樣用 ScheduleAtOrNow 排。
                    _health = new BossHealth(this, "絕命戰士", Boss, FruDamageData.P1, onZero: () => Defeat(true));
                    _health.Start();
                }, "依輸出扣血：開始");
        }

        private void Glory(SimTimeline timeline, double at)
            => timeline
                .At(at, () => CastFrom(Boss, ActionId.光焰圆光, GloryCast - 0.3f), "光焰圓光讀條")
                .At(at + GloryCast, () =>
                {
                    Boss.ExecuteActionEffect(ActionId.光焰圆光, Boss, null, Scene.Party, 8, 0.8f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事（先全體傷害，再記出血的減傷倍率）。
                    IncomingHit(ActionId.光焰圆光, AliveParty);
                    IncomingBleed(at + GloryCast);
                }, "光焰圓光全體傷害");

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                for (var slot = 1; slot < Scene.Party.Count; slot++)
                    Move(slot, _opening.EmbedInitialPosition(slot), 4.5, OpeningCastAt, urgent: true);
                // 模擬 MT 先走到場中偏南把首領拉過來，暴風破開始讀條後再去自己的引導位。
                Move(0, Spot(PullSpot, 0.3f), 2.4, OpeningCastAt, urgent: true);
            }, "開怪，MT 把首領拉到場中，其他隊友從入口走到八方位");
            timeline.At(OpeningCastAt, () =>
            {
                HoldBoss(Boss);
                Boss.FaceNetwork((float)Math.PI);
                // 拉怪停下的位置每輪不同（2026-12-12 偏了 1.76 米，第四發扇形打到 H2、D4，使用者回報）：
                // 暴風破的站位以首領實際的位置為中心（P10 旋風破），MT 也一樣。
                Move(0, _opening.SpotNearBoss(0), OpeningCastAt + 3, OpeningCastAt + 7, urgent: true);
            }, "暴風破讀條：首領面向鎖定朝北，MT 去引導位");
            timeline.At(OpeningConesEndAt, () => TurnToTank(Boss), "最後一發扇形後首領面向一仇（不移動）");
            // 繁中服分支（2026-12-14）：首領只在紀錄裡真的移動過的空檔可被拉動，其他時間只面向一仇（見 P1Schedule.MovableWindows）。
            // 同一時刻的節點依加入順序執行（SimTimeline 文件與實作皆如此）：第一個空檔的結束節點（28.45 秒）
            // 必須先於下面「首領跳回場中」加入，才會先收回拉動、再跳回場中，跳回之後首領不會被拉走。
            // 第二個空檔（146.02 秒起）會在 P15踩塔 的「爆印引爆」還原（146.50 秒）之前把首領設成可拉動；
            // P15 的還原只在首領仍是「鎖定」時才套用，所以這裡的設定會保留（見 P15Explosion）。
            foreach (var window in P1Schedule.MovableWindows)
            {
                timeline.At(window.Start, () => FollowTank(Boss), "空檔：首領可被拉動");
                timeline.At(window.End, () => TurnToTank(Boss), "空檔結束：首領只面向一仇");
            }
            foreach (var at in P1Schedule.ReturnToCenterAt)
                timeline.At(at, () => JumpBoss(Boss, FatebreakerJump, Center, Boss.Heading), "首領跳回場中");
            // 依輸出扣血在 BeforeMainTimeline 裡開始（開怪前 PrepullCreditSeconds 秒）。
            if (!DamageActive && KillTime > 0)
                AddHealthTrack(timeline);
            foreach (var time in AutoAttacks)
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
            _opening.EmbedInto(timeline, this, OpeningCastAt, 0.5);
            _utopianSky.EmbedInto(timeline, this, UtopianSkyAt, 4);
            _turnOfHeavens.EmbedInto(timeline, this, ImageCyclonicAt, 0.5);
            timeline.At(BossReturnsAt, () =>
            {
                _turnOfHeavens.HideEverything();
                Play(Boss, 7747);
                Boss.SetTargetable(true);
                Scene.EntityManager.SetEnemyListVisibility(Boss, true);
                Boss.ActorSetPos(new Vector3(Center, 0), Boss.Heading);
                TurnToTank(Boss);
            }, "絕命戰士本體重新出現");
            Glory(timeline, FirstGloryAt);
            _fallOfFaith.EmbedInto(timeline, this, FallOfFaithAt, 3.8);
            // 罪壤斷那一段開場與結束時把首領設回「只轉向」。繁中服分支：不在空檔內，不再恢復成可拉動，只面向一仇。
            timeline.At(FallOfFaithAt - 3.6, () => TurnToTank(Boss), "首領面向一仇（不移動）");
            timeline.At(FallOfFaithAt + 13.5, () => TurnToTank(Boss), "罪壤斷後首領面向一仇（不移動）");
            Glory(timeline, SecondGloryAt);
            _explosions.EmbedInto(timeline, this, LastTankbusterAt, 0.2);
            timeline.At(LastTankbusterAt - 3.9, () => TurnToTank(Boss), "首領面向一仇（不移動）");
            timeline
                .At(EnrageAt, () =>
                {
                    if (!_defeated)
                        CastFrom(Boss, ActionId.光焰圆光_狂暴, EnrageCast);
                }, "狂暴讀條")
                .At(EnrageAt + EnrageCast, () =>
                {
                    // 串接成整場時首領已經倒下，後面接 P2，不演出狂暴。
                    if (_defeated)
                        return;
                    Boss.ExecuteActionEffect(ActionId.光焰圆光_狂暴, Boss, null, Scene.Party, 8, 0.8f);
                    _health?.Stop(report: true);
                    EnrageWipe("狂暴", _health != null
                        ? FormattableString.Invariant($"首領在狂暴讀完前沒有被打倒（還剩 {_health.Percent:0.0}%），")
                        : "首領在狂暴讀完前沒有被打倒（「首領血量歸零時間」設為 0 或晚於狂暴），");
                }, "狂暴結算")
                .At(EnrageAt + EnrageCast + 2, Complete, "P1 完整結束");
            // 臺詞〔推論〕：見 U7aPreset.Dialogue.cs。
            InferredLine(timeline, 1.0, 0, FatebreakerName, "開怪：現在是履行諾言的時候了");
            InferredLine(timeline, UtopianSkyAt, 1, FatebreakerName, "樂園絕技：讓我看看你的力量究竟有多強");
            InferredLine(timeline, EnrageAt + 0.5, 2, FatebreakerName, "狂暴讀條：只有我才能保護她", () => !_defeated);
            return timeline;
        }

        // 簡單版血量：依時間等速下降，與實際輸出無關。首領可被攻擊的時間為開怪到消失、重新出現到歸零。
        private void AddHealthTrack(SimTimeline timeline)
        {
            double kill = Math.Max(KillTime, 20);
            timeline.At(0, () =>
            {
                var max = Boss.Entity.MaxHP;
                if (max < 2)
                    return;

                (double, uint)[] samples;
                if (kill <= BossLeavesAt)
                    samples = new[] { (0d, max), (kill, 1u) };
                else if (kill <= BossReturnsAt + 1)
                    samples = new[] { (0d, max), (BossLeavesAt, 1u) };
                else
                {
                    var active = BossLeavesAt + (kill - BossReturnsAt);
                    var atLeave = (uint)Math.Max(1, max * (1 - BossLeavesAt / active));
                    samples = new[] { (0d, max), (BossLeavesAt, atLeave), (BossReturnsAt, atLeave), (kill, 1u) };
                }
                // 繁中服分支（重播跳轉）：接續時零點已經過去（可能是負數，SimHealthTrack 不收）；重播的首領血量照紀錄，不需要回放。
                if (!IsReplaySeek)
                    new SimHealthTrack(samples).Play(Boss, Scheduler, Origin);
            }, "開始播放首領血量");

            if (kill < EnrageAt + EnrageCast)
            {
                timeline.At(kill, () => Defeat(false), "首領血量歸零");
            }
        }

        private void Defeat(bool byDamage)
        {
            if (_defeated)
                return;
            _defeated = true;
            _defeatedAt = Now;
            _health?.Stop(report: true);
            _host.LogSim(byDamage
                ? FormattableString.Invariant($"P1 完整：首領在 {Now:0.0} 秒被打倒（紀錄那一場是 156.6 秒，狂暴讀條約 56%）。")
                : $"P1 完整：首領血量在 {Now:0} 秒歸零，本輪結束（血量依時間播放，與實際輸出無關）。");
            GameChat.SendEcho("首領血量歸零，P1 結束。", StartSound);
            Boss.StopCasting();
            Boss.SetTargetable(false);
            // 繁中服分支（2026-12-15）：〔FF Logs 9 場〕絕命戰士在 P1 結束時是「死亡」，2.19 秒後冰巫女可以選中；
            // 原本播 7737（傳送離場，2026-12-10 推論加的）。倒下的寫法照原作者 P5 潘多拉倒下（DefeatPandora），淡出的時間是〔推論〕。
            Scene.PlayDeath(Boss);
            var boss = Boss;
            Scheduler.ScheduleAfter(TransitionData.DefeatFadeOutAfter, () =>
            {
                if (boss.IsActive)
                    boss.ActorControl(ActorControlCategory.DeadFadeOut);
            }, "絕命戰士死亡淡出");
            Complete();
            // 串接成整場時由外層接著演 P2，不在這裡結束本輪。
            if (Embedded)
                NotifyEmbedFinished();
            else
                Scheduler.ScheduleAfter(2.5, () => FinishTimeline?.Invoke(), "回收 P1 完整的模擬實體");
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            StopIncomingOnEnd();
            _health?.Stop(report: false);
            if (_utopianSky != null)
                _utopianSky.EmbedStop();
            base.OnStop();
        }
    }
}
