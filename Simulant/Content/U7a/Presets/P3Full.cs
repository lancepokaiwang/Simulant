using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-12，依使用者要求）：把 P3 的兩個預設依實戰順序串起來，並補上原作者沒有做的段落
    // （開場的融合＋地獄審判、時間壓縮後的脈衝星震波＋黑色光環、結尾的狂暴讀條）。做法比照「P2 完整」。
    //
    // 時間以「融合」的全體傷害為 0 秒（cactbot 時間軸 futures_rewritten.txt 的 500.0）。
    //   〔cactbot〕首領可選中 514.3、地獄審判 518.3、時間壓縮·絕讀條結束 532.4、破盾一擊 580.1、
    //             脈衝星震波 588.5、黑色光環 596.8、延遲詠唱・遞進 605.9、啟示 621.2、脈衝星震波 658.2、記憶終結 672.0、首領消失 675.4。
    //   〔BossMod〕（FRUStates.cs）各讀條長度與間隔：地獄審判 4 秒；時間壓縮·絕在地獄審判後 4.3 秒開始讀 10 秒；
    //             脈衝星震波 5 秒；黑色光環在脈衝星震波後 3.2 秒開始讀 5 秒、讀完 0.2 秒後結算；
    //             延遲詠唱・遞進在黑色光環後 7.2 秒開始讀 2 秒；記憶終結在最後的脈衝星震波後 3.7 秒開始讀 10 秒。
    // 兩個預設的起點由它們自己的時間軸與 cactbot 對照得出：
    //   時間壓縮：第一次火 21.853 秒對應 544.2、第一次鐳射 26.94 秒對應 549.4、回返後結算 53.88 秒對應 576.2 → 22.35
    //   啟示：水分攤 15.56 秒對應 624.8、暗炎噴發 28.69 秒對應 637.9、暗夜舞蹈 36.81 秒對應 646.0 → 109.2
    //
    // 【已被下方 2026-12-14 的 9 場中位數取代，這一段只留作歷史，下列 83.79／109.46／153.42 不是現值。】
    // 2026-12-12 改用一份公開通關紀錄（FF Logs）的實測值（以融合為 0 秒）：暗之巫女可選中 14.26、地獄審判開始讀條 14.35、
    //   時間壓縮·絕開始讀條 22.60、脈衝星震波開始讀條 83.79、黑色光環開始讀條 91.95／結算 97.13、延遲詠唱・遞進開始讀條 104.32、
    //   黑暗大水花（啟示的第一個讀條）開始 109.46、記憶終結開始讀條 162.11、暗之巫女無法選中 175.64、P4 希瓦可選中 181.05。
    //   和上面 cactbot／BossMod 推得的值相差都在 0.4 秒內。啟示預設的最後脈衝星震波（109.46＋43.96＝153.42）與紀錄完全一致。
    // 2026-12-14 用 9 場公開通關紀錄（FF Logs）的中位數對照（docs/開發說明/08-首領時間軸對照.md 的 P3 段）：
    //   啟示的起點改成 9 場中位數 109.63、第一次脈衝星震波 83.90、記憶終結 162.11，補上暗之巫女的普攻（P3Schedule），
    //   暗之巫女只在紀錄裡被拉動過的空檔可被拉動（P3Schedule.MovableWindows）。
    // 〔自訂〕的部分：隊員在各段之間怎麼走位、黑色光環的站位（坦克在首領正面、其他人在背後）、
    //         地獄審判後血量幾秒補滿。這些沒有資料來源。
    [PhaseSelectionOrder(3.9)]
    internal sealed class P3完整 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        public override PhaseData Phase => Scene.P3;
        public override string Name => "P3 完整";
        public override string Author => "Claude（串接現有預設並補上缺少的段落）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 14);
        public override string Description => "繁中版新增，時間照 FF Logs 與使用者的 ACT 記錄檔。\n\n" +
            "依實戰順序連續演出：融合 → 地獄審判 → 時間壓縮·絕＋破盾一擊 → 脈衝星震波 → 黑色光環 → 啟示（含暗夜舞蹈）→ 脈衝星震波 → 記憶終結讀條，全長約 3 分鐘。\n" +
            "時間壓縮與啟示的設定可直接在這裡修改，與單一機制及全程同步。開場加速限單一機制。\n\n" +
            "補上的段落：\n" +
            "· 地獄審判：全隊血量變成 1，幾秒後補滿（只是演出）。\n" +
            "· 黑色光環：首領對一仇放扇形，兩位坦克要一起吃，其他人不能被打到。只判定你自己。\n" +
            "· 脈衝星震波、記憶終結：全體傷害，只有讀條與演出。記憶終結是狂暴：不計算血量時當作已經打到 20% 以下，只有全體傷害；勾選依輸出扣血時暗之巫女還有 20% 以上就全員陣亡。\n" +
            "· 暗之巫女只在紀錄裡被拉動過的三個時段（約 101.0～102.6 秒、152.2～154.0 秒、161.5～162.7 秒）會被你拉動，其他時間只面向一仇。模擬坦克拿一仇時，後兩個時段也會把她拖向場中。\n\n" +
            "各段的時間取自公開的時間軸；段落之間隊員走位的時機與黑色光環的站位是自訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option(), DamageOption(), FoodOption(), IncomingOption() };

        // 依輸出扣血：記憶終結結算時暗之巫女的血量要低於 20%，否則全滅〔BossMod：MemorysEndRaidwide／MemorysEndEnrage 的註解〕。
        // 紀錄那一場結算時還剩 13.1%。暗之巫女在 P3 不會被打倒（下限 1）。
        private const double MemorysEndThreshold = 20;
        private BossHealth _health;

        // ── 編號 ──〔BossMod〕FRUEnums.cs；技能名稱與讀條秒數已和繁中版客戶端的技能表核對（2026-12-12）。
        private const uint Junction = 40226, HellsJudgment = 40265, BlackHalo = 40290;
        private const uint SpellInWaitingRefrain = 40269, MemorysEnd = 40300, MemorysEndRaidwide = 40335, MemorysEndWipe = 40336;

        // ── 時間 ──
        private const double TargetableAt = 14.26;
        private const double HellsJudgmentCastAt = 14.35;
        private const float HellsJudgmentCast = 4;
        private const double HealedAt = HellsJudgmentCastAt + HellsJudgmentCast + 3;
        private const double RelativityAt = 22.60;
        // 〔FF Logs〕各讀條開始的時間與黑色光環結算的時間。
        // 繁中服分支（2026-12-14）：〔FF Logs〕9 場中位數 83.90（原 83.79，一場紀錄；差 0.11 秒在門檻內）。
        // 改的原因是新加的普攻（P3Schedule.AutoAttacks 的 83.81）：9 場都是普攻在前、讀條在後，原值會讓普攻落在讀條開始之後。
        private const double FirstPulsarCastAt = 83.90;
        private const float BlackHaloCast = 5;
        private const double PulsarCast = 5; // 〔BossMod〕脈衝星震波讀條 5 秒
        private const double BlackHaloCastAt = 91.95;
        private const double BlackHaloHitAt = 97.13;
        private const double RefrainCastAt = 104.32;
        // 繁中服分支（2026-12-14）：〔FF Logs〕9 場中位數 109.63（原 109.46，一場紀錄），見 P3Schedule.ApocalypseAt。
        private const double ApocalypseAt = P3Schedule.ApocalypseAt;
        // 繁中服分支（2026-12-14）：〔FF Logs〕9 場中位數 162.11。原本是「啟示的最後脈衝星震波結算＋3.7」（162.12），
        // 啟示的起點延後 0.17 秒後照原算法會變成 162.29（讀完 172.29，比中位數 172.07 晚 0.22 秒），所以改成直接用中位數。
        private const double EnrageCastAt = 162.11;
        private const float EnrageCast = 10;
        private const float MemorysEndCastBar = 9.7f;
        private const double BossLeavesAt = 175.64;
        private const double EndsAt = BossLeavesAt + 1;

        // 〔BossMod〕黑色光環是長 60 米的扇形，角度標註為「待確認」的 90 度。
        private static readonly ActionArea BlackHaloArea = ActionArea.Cone(60, 90);
        // 輔助施法者：時間壓縮與啟示用 0–10，這裡另外用第 11 個。
        private const int ExtraHelper = 11;

        private P31时间压缩绝 _relativity;
        private P32启示 _apocalypse;

        internal override double EmbedDuration => EndsAt;
        // 〔FF Logs〕融合後 181.05 秒 P4 希瓦可以選中（cactbot 是 180.8）。
        internal override double EmbedNextPhaseAt => 181.05;
        // 繁中服分支（2026-12-23）：變身從融合前就開始，單獨練習與串接都提早到那之前（原本 2 與 0 秒）。
        protected override double OpeningLeadIn => -TransitionData.OracleLoadAt;
        internal override double EmbedLeadIn => -TransitionData.OracleLoadAt;

        public P3完整() : base(12, 9707)
        {
        }

        // 繁中服分支（2026-12-15）：首領傷害（實驗性）。勾選時假隊友的職業與血量上限固定成參考那一場的紀錄；沒勾選時回傳 null，行為不變。
        // 用 IncomingActive（由最上層決定）：全程串接時子段落的 IncomingMode 可能沒設，不能憑它改隊員職業與血量。〔自訂〕
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingActive
            ? FruDamageData.SlotJob.Select(job => AutoRole.Fixed((Job)job)).ToArray()
            : null;

        protected override IReadOnlyList<uint> PartyMaxHp => IncomingActive
            ? FruIncomingData.MaxHp.Select(hp => (uint)hp).ToArray()
            : null;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareOracle(ready, parked: true);

        // ── 繁中服分支（重播跳轉）：重播可以從本階段的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）。
        /// 可否選中、位置、仇恨由重播照紀錄還原；這裡補蓋婭與希瓦·米特隆的回收、暗之巫女的顯示、坦克與戰鬥目標、
        /// 跟隨方式（依本預設的時間表），以及依輸出扣血的開始。
        /// </summary>
        private protected override void PrepareReplaySeek(SimReplay.ReplaySegment start)
        {
            var cut = SeekCut;
            ScheduleAtOrNow(cut, () =>
            {
                if (cut > TransitionData.GaiaBecomesOracleAt)
                {
                    Scene.ReleaseGaia();
                    Scene.Oracle.EnableDraw();
                }
                if (cut > TransitionData.UsurperGoneAt)
                    Scene.ReleaseTransitionShiva();
                if (cut <= TargetableAt)
                    return;
                Scene.SetTankTarget(Scene.Oracle);
                Scene.SetCombatTarget(Scene.Oracle);
                var changes = new List<(double, BossFollow)>
                {
                    (TargetableAt, BossFollow.Turn), (TeleportAt, BossFollow.Hold), (FirstPulsarCastAt, BossFollow.Turn), (ApocalypseAt - 0.1, BossFollow.Hold)
                };
                changes.AddRange(WindowChanges(P3Schedule.MovableWindows, npcPulls: P3Schedule.NpcPulls));
                ApplyFollow(Scene.Oracle, SimReplay.ReplaySeek.StateAt(cut, BossFollow.Hold, changes));
                if (DamageActive && _health == null && cut < EnrageCastAt + EnrageCast)
                {
                    _health = new BossHealth(this, "暗之巫女", Scene.Oracle, FruDamageData.P3, floor: 1);
                    _health.Start();
                }
            }, "重播接續：還原暗之巫女的狀態");
        }

        // 繁中服分支：暗之巫女停在場外，蓋婭變身時才移到出場位置並顯示（見 StartTransform）。
        protected override bool ParksBosses => true;

        protected override void PrepareExercise()
        {
            _relativity = new P31时间压缩绝();
            _apocalypse = new P32启示();
            // 全程設定攻略方式時照它（FruStrategy），取代各段存下的打法。
            var strategy = RunStrategy;
            _relativity.EmbedWithSavedOptions(this, strategy == null ? (Action)null : () =>
            {
                _relativity.Solution = strategy.Relativity;
                _relativity.SideRule = strategy.RelativitySide;
            });
            _apocalypse.EmbedWithSavedOptions(this, strategy == null ? (Action)null : () =>
            {
                _apocalypse.Solution = strategy.Apocalypse;
                _apocalypse.SwapMeleeSpread = strategy.SwapMeleeSpread;
                _apocalypse.SwapRangedSpread = strategy.SwapRangedSpread;
                _apocalypse.HalfReference = strategy.HalfReference;
                _apocalypse.Half = strategy.Half;
                _apocalypse.BaitTank = strategy.ApocalypseBaitTank;
                _apocalypse.DanceInvulnerable = strategy.ApocalypseDanceInvulnerable;
            });
            // 串接時各段照實戰的讀條長度。
            _relativity.FastOpening = false;
        }

        private IEnumerable<U7aPreset> Parts => new U7aPreset[] { _relativity, _apocalypse };

        // 繁中服分支（2026-12-18，使用者決定）：至黑之舞由模擬的引導坦克開無敵時，首領傷害不放他為這個死刑自己開的減傷
        // （參考那一場是騎士用鐵壁、極致防禦、聖盾陣硬吃）。隊友給的（MT 的獻奉、至黑之夜）照放。範圍見 ApocalypseData.IsDanceSelfMitigation。
        protected override bool SkipPlannedStatus(IncomingPhase phase, PlannedStatus planned)
            => phase.Number == 3 && _apocalypse != null && _apocalypse.DanceInvulnerableActive
                && ApocalypseData.IsDanceSelfMitigation(planned.At, planned.Source, planned.Target, _apocalypse.TankSlot, planned.Status);

        protected override bool SkipPlannedCast(IncomingPhase phase, PlannedCast cast)
            => phase.Number == 3 && _apocalypse != null && _apocalypse.DanceInvulnerableActive
                && ApocalypseData.IsDanceSelfMitigationCast(cast.At, cast.Source, cast.Target, _apocalypse.TankSlot, cast.Action);

        // 〔自訂〕P2 結束後全隊在場中偏南。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 6), 2.5f);

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 繁中服分支（2026-12-15）：轉場演出的蓋婭站在場中往南 10 米、面北（P2 永久冰晶擊碎時的位置），
            // 暗之巫女出現時回收（見 TargetableAt）。全程從 P2 接過來時她已經在那裡；單獨練習時在這裡生成，不等她生成好。
            var gaia = Scene.Gaia;
            if (gaia != null && gaia.IsActive)
                gaia.ActorSetPos(new Vector3(TransitionData.GaiaPosition, 0), TransitionData.GaiaHeading);
            else
                // 單獨練習：P2 結束時蓋婭跪著（碎冰擊之後，見 TransitionData.GaiaKneelModelState），生成後直接跪下。
                Scene.SpawnGaia(TransitionData.GaiaPosition, TransitionData.GaiaHeading, _ => Scene.KneelGaia());
            // 繁中服分支（2026-12-15，使用者回報）：希瓦·米特隆留在場中、面朝南邊的蓋婭，融合時對她施法（UsurperCastsOnGaia）。
            // 全程從 P2 接過來時她已經在場中（Scene.TransitionShiva）；單獨練習時在這裡生成，不等她生成好。
            var shiva = Scene.TransitionShiva;
            if (shiva != null && shiva.IsActive)
                shiva.ActorSetPos(new Vector3(Center, 0), TransitionData.ShivaFrozenHeading);
            else
                Scene.SpawnTransitionShiva(Center, TransitionData.ShivaFrozenHeading);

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

        // ── 暗之巫女的位置與面向〔九場〕（九場 FF Logs 公開通關紀錄都相同）──
        // 在南 10 米、面朝北出現；21.49 秒瞬移到場中；時間壓縮期間不跟隨一仇；啟示期間不跟隨一仇（跳躍由那一段自己處理）。
        // 繁中服分支（2026-12-14）：其餘時間只面向一仇，只有 P3Schedule.MovableWindows 的空檔可被拉動（原本出現到瞬移、
        // 脈衝星震波到啟示開始、最後的脈衝星震波起都跟隨一仇；9 場紀錄裡這些時段只有空檔內被拉動過）。
        private static readonly Vector2 OracleStart = new Vector2(0, 10);
        private const double TeleportAt = 21.49;

        // 暗之巫女在蓋婭變身時（StartTransform）才出現。
        protected override IEnumerable<SimActor> TransitionRevealed() => Enumerable.Empty<SimActor>();

        /// <summary>
        /// 蓋婭變成暗之巫女（繁中服分支，2026-12-23，使用者要求還原動畫，見 TransitionData.TransformAt）：
        /// 蓋婭播隱去動作、暗之巫女在同一個位置 (100, 110) 面北播現身動作，兩個動作都是 15 秒，在融合後約 9 秒交接。
        /// </summary>
        private void StartTransform()
        {
            var gaia = Scene.Gaia;
            if (gaia != null && gaia.IsActive)
                Play(gaia, TransitionData.GaiaTransformTimeline);
            else
                _host.LogVerbose("[P3 完整] 蓋婭沒有生成，只播暗之巫女現身。");
            Play(Scene.Oracle, TransitionData.OracleTransformTimeline);
            Scheduler.ScheduleAfter(TransitionData.OracleMoveDelay,
                () => Scene.Oracle.ActorSetPos(new Vector3(Center + OracleStart, 0), (float)Math.PI), "暗之巫女移到蓋婭的位置");
        }

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；越早越好，之前加上的護盾不會進帳本。
            // 〔FF Logs〕P3 資料的零點＝融合（0x9D22）的結算＝地獄審判開始讀條 − 14.35 秒，和本預設時間軸的零點相同；
            // 資料的第一次出招就是零點的融合，所以要在時間軸的 0 秒之前呼叫（BeforeMainTimeline 在 Origin 的時間軸節點之前執行）。
            StartIncoming(3);
            // 暗之巫女在蓋婭變身時才出現（StartTransform）。
            // 繁中服分支（2026-12-15，使用者回報暗之巫女提早出現、和蓋婭同時在場上）：原本在這裡就把隱藏中的暗之巫女移到出場位置，
            // 改成出現的那一刻才移過去，之前一直停在場外。〔推論〕隱藏後再瞬移可能讓客戶端重新顯示她（原因沒有確認）。
            Scene.Oracle.SetTargetable(false);
            Scene.Oracle.Entity.DisableDraw();
            HoldBoss(Scene.Oracle);
            Scene.EntityManager.SetCombatTarget(null);
            // 重播從這一段中間接續時變身已經過去，由 PrepareReplaySeek 還原。
            if (SeekCut > 0)
                return;
            ScheduleAtOrNow(TransitionData.OracleLoadAt, () => Scene.Oracle.EnableDraw(), "暗之巫女在場外載入模型");
            ScheduleAtOrNow(TransitionData.TransformAt, StartTransform, "蓋婭開始變成暗之巫女");
            ScheduleAtOrNow(TransitionData.UsurperLowersHandAt, () =>
            {
                var shiva = Scene.TransitionShiva;
                if (shiva != null && shiva.IsActive)
                    shiva.ActorControl(ActorControlCategory.SetModelState, 0);
            }, "希瓦·米特隆放下手");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                var helper = Scene.PlaceHelper(ExtraHelper, Center);
                helper.ExecuteActionEffect(Junction, helper, null, AliveParty, 8, 2.1f);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕融合 40226，資料的第一次出招（0.00 秒）。
                IncomingHit(Junction, "融合", AliveParty);
            }, "融合：全體傷害");
            // 繁中服分支（2026-12-23）：變身從融合前 2.42 秒開始（BeforeMainTimeline），這裡是收尾。時間都是〔記錄檔〕。
            timeline.At(TransitionData.UsurperLeavesAt, () =>
            {
                var shiva = Scene.TransitionShiva;
                if (shiva != null && shiva.IsActive)
                    Play(shiva, TransitionData.UsurperLeaveTimeline);
            }, "希瓦·米特隆離場");
            timeline.At(TransitionData.GaiaBecomesOracleAt, Scene.ReleaseGaia, "變身結束，回收蓋婭");
            timeline.At(TransitionData.UsurperGoneAt, Scene.ReleaseTransitionShiva, "回收希瓦·米特隆");
            timeline.At(TargetableAt, () =>
            {
                Scene.Oracle.SetTargetable(true);
                Scene.SetTankTarget(Scene.Oracle);
                Scene.SetCombatTarget(Scene.Oracle);
                // 繁中服分支（2026-12-14）：原本 FollowTank；〔FF Logs〕9 場在出現到瞬移之間都沒有被拉動，只面向一仇。
                TurnToTank(Scene.Oracle);
                if (DamageActive)
                {
                    _health = new BossHealth(this, "暗之巫女", Scene.Oracle, FruDamageData.P3, floor: 1);
                    _health.Start();
                }
            }, "暗之巫女出現");
            timeline.At(TeleportAt, () =>
            {
                HoldBoss(Scene.Oracle);
                JumpBoss(Scene.Oracle, (uint)ActionId.跳跃_暗, Center, (float)Math.PI);
            }, "暗之巫女瞬移到場中");
            timeline.At(HellsJudgmentCastAt, () => CastFrom(Scene.Oracle, (ActionId)HellsJudgment, HellsJudgmentCast), "地獄審判讀條");
            timeline.At(HellsJudgmentCastAt + HellsJudgmentCast, ResolveHellsJudgment, "地獄審判：全隊血量變成 1");
            timeline.At(HealedAt, HealParty, "補滿血量");
            // 〔自訂〕地獄審判後走到時間壓縮的起始站位。
            timeline.At(RelativityAt - 3, () => MoveAll(_relativity.EmbedInitialPosition, RelativityAt - 0.5, RelativityAt + 10),
                "走到時間壓縮的起始站位");
            _relativity.EmbedInto(timeline, this, RelativityAt, 0.5);

            timeline.At(FirstPulsarCastAt, () =>
            {
                // 繁中服分支（2026-12-14）：原本 FollowTank；之後只在空檔（P3Schedule.MovableWindows）可被拉動。
                TurnToTank(Scene.Oracle);
                Scene.Oracle.Cast(ActionId.脉冲星震波, target: Scene.Oracle);
                // 〔自訂〕坦克到首領正面（北），其他人到背後（南），準備黑色光環。
                MoveAll(HaloPosition, BlackHaloCastAt, BlackHaloHitAt + 0.3);
            }, "脈衝星震波讀條");
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕脈衝星震波 40282 讀條 5 秒，讀完全隊受傷（資料 88.99 秒）。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(FirstPulsarCastAt + PulsarCast, () => IncomingHit(ActionId.脉冲星震波, AliveParty), "脈衝星震波結算");
            timeline.At(BlackHaloCastAt, CastBlackHalo, "黑色光環讀條");
            // 繁中服分支（2026-12-15，使用者決定）：首領傷害勾選時，兩位坦克一起吃黑色光環。參考那一場是 MT 單吃，ST 這時沒有開減傷，
            // 平分後 ST 仍會被打死，所以讀條開始時替假 ST 開鐵壁＋極致防禦〔自訂〕。ST 是練習者本人時不開（自己開）。只在勾選時排這個節點。
            if (IncomingActive)
                timeline.At(BlackHaloCastAt, GiveHaloShareMitigation, "首領傷害：假 ST 黑色光環減傷（自訂）");
            timeline.At(BlackHaloHitAt, ResolveBlackHalo, "黑色光環判定");
            timeline.At(RefrainCastAt, () =>
            {
                // 繁中服分支（2026-12-15，讀條後的停頓）：〔FF Logs 9 場〕讀條列 1.7 秒（原本 2 秒），0.26 秒後本人出招（原本沒有）。
                CastFromWithSelfEffect(Scene.Oracle, (ActionId)SpellInWaitingRefrain, 1.7f);
                // 〔自訂〕黑色光環後走到啟示的起始站位。
                MoveAll(_apocalypse.EmbedInitialPosition, ApocalypseAt - 0.5, ApocalypseAt + 0.5);
            }, "延遲詠唱・遞進讀條");
            timeline.At(ApocalypseAt - 0.1, () => HoldBoss(Scene.Oracle), "啟示期間暗之巫女不跟隨一仇");
            _apocalypse.EmbedInto(timeline, this, ApocalypseAt, 0.5);
            // 繁中服分支（2026-12-14）：暗之巫女只在紀錄裡真的被拉動過的空檔可被拉動，其他時間只面向一仇（見 P3Schedule.MovableWindows）。
            // 同一時刻的節點依加入順序執行（SimTimeline），所以空檔節點排在 P3-2 嵌入之後，和 P3-2 同一時刻的節點相比一定後執行。
            // P3-2（P32启示）自己不改首領的跟隨方式（沒有 FollowTank／TurnToTank／HoldBoss／FollowTopEnmity），
            // 它最後一次移動首領是至黑之舞的跳躍（P3-2 的 39.599 秒 Knockback，P3 完整約 149.2 秒），在第二個空檔之前。
            // 第二個空檔（152.23～153.95，P3-2 的 42.60～44.32 秒）開始時把上面的 HoldBoss 改成可拉動，結束時回到只面向一仇。
            // 原本「最後的脈衝星震波起跟隨一仇」（P3-2 的 43.96 秒）落在這個空檔裡，改成只面向一仇會提早收掉空檔，所以不再另排
            // （脈衝星震波讀條中首領本來就不移動，空檔結束節點就是回到只面向一仇的時刻）。
            foreach (var window in P3Schedule.MovableWindows)
            {
                // 繁中服分支（2026-12-23）：NpcPulls 的空檔模擬坦克也拉得動，並記下首領從哪裡移到哪裡。
                var npcPulls = P3Schedule.NpcPulls(window.Start);
                timeline.At(window.Start, () =>
                {
                    if (npcPulls)
                        LogDrag("P3", true, Scene.Oracle);
                    FollowTank(Scene.Oracle, npcPulls);
                }, "空檔：暗之巫女可被拉動");
                timeline.At(window.End, () =>
                {
                    TurnToTank(Scene.Oracle);
                    if (npcPulls)
                        LogDrag("P3", false, Scene.Oracle);
                }, "空檔結束：暗之巫女只面向一仇");
            }
            timeline.At(P3Schedule.LastDragMoveAt, PrepareLastDrag, "一仇的模擬坦克走到場中另一側，準備拖動暗之巫女");
            // 繁中服分支（2026-12-14）：〔FF Logs〕9 場紀錄的暗之巫女普攻（原本沒有）。啟示段內的三次由 P3-2 自己放（P3Schedule.ApocalypseAutoAttacks）。
            foreach (var time in P3Schedule.AutoAttacks)
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P3), "暗之巫女普攻");

            // 繁中服分支（2026-12-15）：〔FF Logs 9 場〕讀條列 9.7 秒，暗之巫女本人在全體傷害前 0.09 秒放記憶終結（40300，結束動作 mon_sp008）。
            // 原本讀條列 10 秒、本人沒有出招（讀條條結束就收掉詠唱姿勢）。全體傷害的時間不變。
            timeline.At(EnrageCastAt, () => CastFrom(Scene.Oracle, (ActionId)MemorysEnd, MemorysEndCastBar), "記憶終結讀條（狂暴）");
            timeline.At(EnrageCastAt + EnrageCast - TransitionData.MemorysEndSelfBeforeRaidwide,
                () => Scene.Oracle.ExecuteActionEffect(MemorysEnd, Scene.Oracle, null, null, 1, 0.6f), "暗之巫女放記憶終結");
            timeline.At(EnrageCastAt + EnrageCast, () =>
            {
                var helper = Scene.PlaceHelper(ExtraHelper, Center);
                _health?.Stop(report: true);
                // 繁中服分支（2026-12-23）：〔記錄檔〕沒打到 20% 以下時放的是 40336，全員倒下；過關時才是 40335。
                if (_health != null && _health.Percent >= MemorysEndThreshold)
                {
                    helper.ExecuteActionEffect(MemorysEndWipe, helper, null, AliveParty, 8, 2.1f);
                    EnrageWipe("記憶終結",
                        FormattableString.Invariant($"結算時暗之巫女還有 {_health.Percent:0.0}%（要低於 {MemorysEndThreshold:0}%），"));
                    return;
                }
                helper.ExecuteActionEffect(MemorysEndRaidwide, helper, null, AliveParty, 8, 2.1f);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕記憶終結（全體）40335（資料 172.30 秒）。
                IncomingHit(MemorysEndRaidwide, "記憶終結（全體）", AliveParty);
                if (_health != null)
                    return;
                _host.LogSim("P3 完整：記憶終結讀條結束。實戰要在這之前打完 P3（首領血量低於 20% 時只是全體傷害）。");
            }, "記憶終結結算");
            timeline.At(BossLeavesAt, () =>
            {
                Scene.Oracle.StopCasting();
                Scene.Oracle.SetTargetable(false);
                // 繁中服分支（2026-12-15，轉場演出）：暗之巫女離場播 7737（warp_start）〔推論〕；換階段時才回收（ClearPhaseActors）。
                Play(Scene.Oracle, TransitionData.LeaveTimeline);
                Scene.SetCombatTarget(null);
            }, "暗之巫女無法選中");
            timeline.At(EndsAt, () =>
            {
                _host.LogSim("P3 完整：本輪到此為止。接下來是 P4。");
                Complete();
            }, "P3 完整結束");
            // 臺詞：灰機 wiki〈絕 光暗未來殲滅戰〉的副本台詞（2026-12-13）。P3 開場是蓋婭認出米特隆、暗之巫女自報名號；
            // 時間壓縮讀條時說 12、13 號，啟示讀條時說 11 號。開場三句的秒數照使用者的 ACT 記錄檔（2026-12-23，原本是〔推論〕）。
            // （16～23 號屬於 P2 絕對零度與永久冰晶，見 P24AbsoluteZero；14、15 號屬於 P4 時間結晶，見 P4Full。）
            timeline.At(2.9, () => Scene.ShowDialogue(Self, 25, GaiaName), "臺詞：P3 開場：你是……米特隆？！");
            timeline.At(10.93, () => Scene.ShowDialogue(Self, 26, OracleName), "臺詞：P3 開場：我是無影阿洛格里夫……");
            timeline.At(17.97, () => Scene.ShowDialogue(Self, 27, OracleName), "臺詞：P3 開場：為世界取回真正黑暗之人");
            // 11～13 號的時機改照原作者的回放（上游 bf607e0），排在 P31、P32 的時間軸裡，這裡不重複。
            // 暗之巫女只有語音的喊話（8205573「闇にまつろえ」、8205574「闇を呼び降ろす」），時機〔推論〕。
            InferredVoice(timeline, HellsJudgmentCastAt, () => Scene.Oracle, 8205574, "地獄審判：闇を呼び降ろす");
            InferredVoice(timeline, BlackHaloCastAt, () => Scene.Oracle, 8205573, "黑色光環：闇にまつろえ");
            return timeline;
        }

        /// <summary>
        /// 最後一個空檔前，拿一仇的模擬坦克先走到場中的另一側，空檔一開始暗之巫女就跟過去（繁中服分支，2026-12-23，使用者要求拖動首領）。
        /// 練習者本人拿一仇、暗之巫女已經在場中 1 米以內，或改版前錄的重播都不做。
        /// </summary>
        private void PrepareLastDrag()
        {
            if (!UptimePositioning || !Scene.Oracle.IsActive)
                return;
            var top = Scene.Oracle.GetPartyEnmityOrder().FirstOrDefault();
            for (var slot = 0; slot < Math.Min(2, Scene.Party.Count); slot++)
                if (ReferenceEquals(Scene.Party[slot], top) &&
                    UptimeGeometry.TryDragSpot(Scene.Oracle.Pos, Center, Scene.Oracle.Entity.HitboxRadius, out var spot))
                    // Move 只指揮活著的模擬隊員。
                    Move(slot, spot, P3Schedule.LastDragArriveBy, P3Schedule.MovableWindows.Last().End);
        }

        private void ResolveHellsJudgment()
        {
            Scene.Oracle.ExecuteActionEffect(HellsJudgment, Scene.Oracle, null, AliveParty, 8, 2.1f);
            foreach (var actor in AliveParty)
                actor.Entity.SetNetworkVitals(1);
        }

        private void HealParty()
        {
            foreach (var actor in AliveParty)
                actor.Entity.SetNetworkVitals(actor.Entity.MaxHp);
        }

        private SimPosition HaloPosition(int slot)
            => slot < 2 ? Spot(Center + new Vector2(slot == 0 ? -0.8f : 0.8f, -8), 0.4f) : Spot(Center + new Vector2(0, 8), 2);

        private SimActor HaloTarget()
            => Scene.Oracle.GetPartyEnmityOrder().FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0);

        // 繁中服分支：讀條開始時鎖定目標，結算打同一人（見 U7aPreset.LockedCastTarget）。
        private SimActor _haloTarget;

        private void CastBlackHalo()
        {
            var target = _haloTarget = HaloTarget();
            if (target == null)
                return;
            CastFrom(Scene.Oracle, (ActionId)BlackHalo, BlackHaloCast, (float)Scene.Oracle.Pos.HeadingTo(target.Pos));
            ShowHeadMarker(target, HeadMarkerData.BlackHalo); // 繁中服分支：〔FF Logs〕讀條開始時黑色光環標記
        }

        /// <summary>
        /// 假 ST 分攤黑色光環用的減傷〔自訂〕：鐵壁（1191，20 秒）＋極致防禦（3829，15 秒），減傷值見 FruIncomingData.Mitigations。
        /// 平分後一人約 1.3 倍血量上限，加上這兩個（連同參考那一場已有的堅角清汁）約扣 55%，可以活。
        /// </summary>
        private void GiveHaloShareMitigation()
        {
            const int st = 1;
            if (!IsDemo && Self == st)
                return;
            if (!IsAlive(st))
                return;
            var actor = Scene.Party[st];
            actor.SetStatus(1191, 20, 0, actor);
            actor.SetStatus(3829, 15, 0, actor);
        }

        private void ResolveBlackHalo()
        {
            var target = LockedCastTarget(_haloTarget, HaloTarget);
            if (target == null)
                return;

            var origin = Scene.Oracle.Pos;
            var heading = (float)origin.HeadingTo(target.Pos);
            var hit = PartySnapshot.Capture(Scene.Party).InArea(BlackHaloArea, origin, heading);
            Scene.Oracle.ExecuteActionEffect(BlackHalo, target, heading, hit.Select(member => member.Actor), 8, 0.6f);
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕黑色光環 40290（資料 97.50 秒）；非坦克被打到的處罰照舊。
            // 分攤（2026-12-15 使用者回報）：被打到的人平分，見 IncomingHit 的 shared。
            IncomingHit(BlackHalo, "黑色光環", hit.Select(member => member.Actor).ToArray(), shared: true);

            const string name = "黑色光環";
            // 〔FF Logs〕九場紀錄裡黑色光環一下約是血量上限的 237%：非坦克被打到必死。
            foreach (var member in hit.Where(member => member.Slot >= 2).ToArray())
                PunishHit(member.Slot, name, "不是坦克卻被扇形打到。", Scene.Oracle, lethal: true);
            if (IsDemo || !IsAlive(Self) || Self >= 2)
                return;
            var selfHit = hit.Any(member => member.Slot == Self);
            if (!selfHit)
                Warn(name, "坦克沒有進扇形一起分攤。");
            else if (hit.Count(member => member.Slot < 2) < 2)
                // 一位坦克單吃約 237%，實戰要開無敵；模擬器不判斷減傷技能，只提示。
                Warn(name, "扇形裡只有一位坦克（另一位沒有進來分攤；沒開無敵的話實戰會死）。");
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            StopIncomingOnEnd();
            _health?.Stop(report: false);
            try
            {
                foreach (var part in Parts)
                {
                    try
                    {
                        part?.EmbedStop();
                    }
                    catch (Exception)
                    {
                        // 某一段的收尾失敗不影響其他段。
                    }
                }
            }
            finally
            {
                base.OnStop();
            }
        }

        private void Warn(string name, string reason)
            => Report(MechanicError.Rule(name, new[] { Self }, reason).WithAttribution(new[] { Self }));
    }
}
