using Simulant.Content.U7a.Data;
using Simulant.Content.U7a.Abilities;
using Simulant.Core.Environment;
using Simulant.Core;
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
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.0)]
    internal class P5完整 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        public override PhaseData Phase => Scene.P5;

        public override string Name => "P5 完整";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override string Description => "連續練習 P5 的完整機制，包含三輪光塵之劍、兩輪復樂園、兩輪星靈之劍，以及潘多拉魔盒與失樂園。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            // 繁中服分支新增：依輸出扣血（同極 永恆黑暗殲滅戰）。
            DamageOption(),
            FoodOption(),
            IncomingOption(),
            new CheckBoxOption(nameof(ClearEnding), "播放過本收尾", true,
                "在失樂園演出中擊敗潘多拉。取消勾選時播放完整狂暴結算。")
        };

        private const double TargetableAfterStun = 0.223;
        private const double PullLeadIn = 5.315;
        private const uint Memories = 0x2F;
        private const uint PandoraMaxHp = 48_541_857;
        private const double LowHealthCheerPercent = 10;
        private const uint TotemItemId = 44_743;
        // 血量曲线以潘多拉可选中为零点，末点为击破前的剩余血量。
        private static readonly SimHpTrack HealthTrack = new SimHpTrack(
            (0, PandoraMaxHp), (10, 46_661_100), (20, 42_925_906), (30, 40_614_513),
            (40, 39_321_179), (50, 37_930_947), (60, 36_530_857), (70, 35_022_902),
            (80, 32_823_142), (90, 31_289_317), (100, 30_259_842), (110, 28_805_588),
            (120, 27_692_164), (130, 25_434_985), (140, 21_876_658), (150, 19_506_802),
            (160, 18_052_802), (170, 16_840_709), (180, 15_583_431), (190, 14_141_900),
            (200, 11_975_841), (210, 10_572_687), (220, 9_144_724), (230, 7_719_414),
            (240, 6_588_630), (250, 4_419_532), (260, 705_151), (262.823, 74_100));
        // 机制额外充能与血量曲线共用时间零点。
        private static readonly (double At, uint Units, uint Presentation)[] LimitBreakBonuses =
        {
            (38.299, 1800, 3), (112.301, 2400, 3), (124.394, 600, 3), (151.396, 1800, 3),
            (174.999, 300, 3), (177.966, 300, 3), (180.535, 600, 1), (215.300, 600, 3), (242.275, 1800, 3)
        };
        private (Dir4 Center, Dir4 FirstLine, ExerciseTurn Rotation) _fulgent;
        private (ParadiseTower First, ExerciseTurn Rotation, ParadiseWings Wings) _paradise;
        private ExerciseDirection _polarizingFacing;
        private (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) _towerAssignment;
        private PolarizingOrder _polarizingOrder;
        private ParadiseWait _towerWait;
        private int? _clearSceneWorld;
        private bool _clearTransitionActive;

        [SimOption(IsOptional = true)] public bool ClearEnding { get; set; } = true;
        protected override double OpeningLeadIn => Scene.PandoraOpeningStunSeconds + TargetableAfterStun;
        // 繁中服分支新增（整場串接用）：到過本黑屏結束為止，數值取自下面的時間軸（失樂園起點 PullLeadIn + 245.343，其後 18.5 + 1.639 秒）。
        internal override double EmbedDuration => PullLeadIn + 245.343 + 18.5 + 1.639;
        internal override bool EmbedEndsOnItsOwn => DamageActive;
        // 依輸出扣血：潘多拉在失樂園開始讀條前不會被打倒（下限 1，自訂）；之後歸零就播放過本收尾，失樂園讀完還沒打倒就全滅。
        // 紀錄那一場在失樂園開始讀條後 12.2 秒打倒。
        private BossHealth _health;
        private bool _pandoraDefeated;

        public P5完整() : this(P51光尘之剑.HelperCount)
        {
        }

        protected P5完整(int helperCount) : base(helperCount, 9707)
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

        protected override void PrepareExercise()
        {
            var config = _host.Configuration;
            var playback = Simulant.SimReplay.ReplayPlayback.Current != null;
            // 舊檔沒有方向等設定時沿用當時的逐輪抽籤，不讀現在的選項。
            T Setting<T>(SimPresetBase source, string key, string property, T fallback)
                => ReplayableSetting(key + "." + property, playback ? fallback :
                    MechanicOptions.Read(config, source, property, fallback));

            var blade = new P51光尘之剑();
            var paradise = new P52复乐园();
            var strikes = new P53星灵之剑();
            _fulgent = (Setting(blade, "P51", nameof(blade.CenterDir4), Dir4.Random),
                Setting(blade, "P51", nameof(blade.FirstLineDir4), Dir4.Random),
                Setting(blade, "P51", nameof(blade.RotateDirection), ExerciseTurn.Random));
            _paradise = (Setting(paradise, "P52", nameof(paradise.FirstTower), ParadiseTower.Random),
                Setting(paradise, "P52", nameof(paradise.Rotation), ExerciseTurn.Random),
                Setting(paradise, "P52", nameof(paradise.Wings), ParadiseWings.Random));

            var assignment = P52复乐园.ConfiguredAssignment(config);
            _towerAssignment = (Setting(paradise, "P52", nameof(paradise.TowerRule), assignment.Rule),
                Setting(paradise, "P52", nameof(paradise.TowerGroups), assignment.Groups));
            _towerWait = Setting(paradise, "P52", nameof(paradise.Wait),
                playback ? ParadiseWait.Between : P52复乐园.ConfiguredWait(config));
            _polarizingOrder = Setting(strikes, "P53", nameof(strikes.Order), P53星灵之剑.ConfiguredOrder(config));
            _polarizingFacing = playback ? ExerciseDirection.Random :
                MechanicOptions.Read(config, strikes, nameof(strikes.Facing), ExerciseDirection.Random);
            // 繁中服分支（2026-12-12）：全程設定攻略方式時照它（FruStrategy）。
            if (RunStrategy != null)
            {
                _towerAssignment = (RunStrategy.TowerRule, RunStrategy.TowerGroups);
                _polarizingOrder = RunStrategy.PolarizingOrder;
                _towerWait = RunStrategy.TowerWait;
            }
        }

        protected override SimPosition InitialPartyPosition(int slot) => SimPosition.Ellipse(Center + new Vector2(0, 14), 0.5f);

        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PreparePandora(actor =>
            {
                Scene.LockPandoraFacing();
                ready(actor);
            }, heading: 0, maxHp: PandoraMaxHp, targetable: false, parked: true);

        protected override bool ParksBosses => true;

        // ── 繁中服分支（重播跳轉）：重播可以從 P5 的任何一輪接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）。
        /// 可否選中、位置、血量（紀錄）、仇恨由重播還原；這裡補潘朵拉只面向一仇與依輸出扣血的開始。
        /// 起點之前的極限技槽額外充能不補（和當時不同）。
        /// </summary>
        private protected override void PrepareReplaySeek(SimReplay.ReplaySegment start)
        {
            var cut = SeekCut;
            ScheduleAtOrNow(cut, () =>
            {
                Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                if (DamageActive && _health == null)
                {
                    _health = new BossHealth(this, "潘多拉", Scene.Pandora, FruDamageData.P5, floor: 1, onZero: PlayDefeat);
                    _health.Start();
                }
            }, "重播接續：還原潘多拉的狀態");
        }

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；越早越好，之前加上的護盾不會進帳本。
            // 〔FF Logs〕P5 資料的零點＝潘多拉第一次可以選中，比本預設的零點（光塵之劍開始讀條前 PullLeadIn 5.315 秒）晚約 0.05 秒（見 08 的 P5），
            // 也就是模擬時間比資料時間晚約 0.05 秒；資料第一次出招在 11.23 秒（光塵之劍結算，模擬 11.30）。
            StartIncoming(5);
            // 繁中服分支：潘多拉從停放點移到場中出場，面向 0（面朝南，同原本生成時）。
            // 2026-12-30：全程的轉場演出還沒結束時她已經在場中，不能再移動，會打斷演出的動作。
            if (!RevealedByTransition)
                Scene.Pandora.ActorSetPos(new Vector3(Center, 0), 0);
            // 繁中服分支（重播跳轉）：從段落接續時開場已經過了，不再暈眩（隊員的狀態由重播照紀錄還原）。
            // 2026-12-30：全程的轉場演出自己處理全員擊倒，不再重設時間。
            Scene.PreparePandoraParty(Self, openingStun: SeekCut == 0 && !RevealedByTransition);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Scene.Pandora.SetTargetable(true);
                Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                if (DamageActive)
                {
                    _health = new BossHealth(this, "潘多拉", Scene.Pandora, FruDamageData.P5, floor: 1, onZero: PlayDefeat);
                    _health.Start();
                }
                // 繁中服分支（重播跳轉）：接續時零點已經過去（可能是負數，SimHpTrack 不收）；重播的首領血量照紀錄，不需要回放。
                else if (!IsReplaySeek)
                    HealthTrack.Play(Scene.Pandora, Origin);
            }, "潘多拉可選中並開始血量回放");
            timeline.AtEach(LimitBreakBonuses, bonus => bonus.At,
                bonus => Scene.EntityManager.GainLimitBreak(bonus.Units, bonus.Presentation), _ => "極限技槽額外充能");
            timeline.At(1.023, () => Scene.ShowDialogue(Self, 36, Scene.PandoraNameId), "潘多拉開場臺詞");
            PandoraAutoAttack.Add(timeline, Scene, 3.159, 3.835, this);

            FulgentBlade(0, 1);
            ParadiseRegained(37.149, 1);
            PolarizingStrikes(66.071, 1);
            timeline.At(PullLeadIn + 94.969, PandorasBox());
            FulgentBlade(113.150, 2);
            ParadiseRegained(154.464, 2);
            PolarizingStrikes(178.302, 2);
            FulgentBlade(203.974, 3);
            timeline.At(PullLeadIn + 245.343, ParadiseLost());
            return timeline;

            // 繁中服分支（模擬重播，使用者決定 2026-12-13）：每一輪是自己的段落，隨機的方向由那一輪的段落亂數決定，
            // 不再用 P5 完整的亂數；同一個種子的結果因此和以前不同。
            void FulgentBlade(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                timeline.At(offset, new P51光尘之剑.Round(this, offset, occurrence,
                    _fulgent.Center, _fulgent.FirstLine, _fulgent.Rotation).Build());
            }

            void ParadiseRegained(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                timeline.At(offset, new P52复乐园.Round(this, offset, occurrence,
                    _paradise.First, _paradise.Rotation, _paradise.Wings, _towerAssignment.Rule, _towerAssignment.Groups, _towerWait).Build());
            }

            void PolarizingStrikes(double start, int occurrence)
            {
                var offset = PullLeadIn + start;
                // 星靈之劍單練在建立 Round 前決定朝向。段落亂數從 0 編號，機制輪次從 1 編號。
                var facing = ExerciseDirection.Random;
                if (Simulant.SimReplay.ReplayPlayback.Current == null)
                {
                    var opening = RandomSource == null ? OpeningRandom ?? Random :
                        new Random(SegmentSeeds.Derive(RandomSource.SessionSeed, typeof(P53星灵之剑).FullName,
                            occurrence - 1, SegmentSeeds.OpeningStream));
                    facing = _polarizingFacing.ResolveRandom(opening);
                }
                facing = ReplayableSetting($"P53.Facing.{occurrence}", facing);
                // 舊檔未記錄朝向時沿用當場潘多拉的朝向與原有標點。
                float? heading = facing == ExerciseDirection.Random ? (float?)null : (float)facing.DirToRad(8);
                timeline.At(offset, new P53星灵之剑.Round(this, offset, occurrence, _polarizingOrder, heading).Build());
            }
        }

        private SimTimeline PandorasBox()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () =>
            {
                Scene.LockPandoraFacing();
                CastFrom(Scene.Pandora, ActionId.潘多拉魔盒, 11.7f, Scene.PandoraHeading);
            }, "潘多拉魔盒讀條");
            timeline.At(0.889, () => Scene.ShowDialogue(Self, 34, Scene.PandoraNameId), "潘多拉魔盒起手臺詞");
            timeline.At(4.446, () => Scene.SystemMessage(0x2975), "系統提示：超越極限"); // 上游 bf607e0
            timeline.At(7.930, () => Scene.ShowDialogue(Self, 38, Scene.PandoraNameId), "潘多拉魔盒結算前臺詞");
            timeline.At(8.222, UseTankLimitBreakIfNeeded, "非坦克玩家由假坦克開啟三級極限技");
            timeline.At(12.017, () =>
            {
                Scene.Pandora.ExecuteActionEffect(ActionId.潘多拉魔盒, Scene.Pandora, Scene.PandoraHeading, Scene.Party, 8, 6.1f);
                if (!Scene.EntityManager.TankLimitBreakActive)
                    throw new SimMechanicFailedException("潘多拉魔盒", "結算時需要坦克三級極限技減傷。");
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕潘多拉魔盒 40326（資料 112.25 秒），全隊；
                // 放在極限技檢查之後：沒開極限技時照原本的失敗訊息終止，不再另外扣血。
                IncomingHit(ActionId.潘多拉魔盒, AliveParty);
            }, "潘多拉魔盒全屏結算");
            timeline.At(13.960, () => Scene.PlayMapEffect(Memories, 0x10, 8), "場外回憶畫面暗下");
            timeline.At(18.12, () => Scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "魔盒演出後恢復一仇轉向");
            timeline.At(19.072, () => Scene.PlayMapEffect(Memories, 0x20, 1), "場外回憶畫面恢復");
            return timeline;
        }

        private void UseTankLimitBreakIfNeeded()
        {
            if (!IsDemo && SimEntityManager.IsTankJob(Scene.Party[Self].Job))
                return;

            var tank = Scene.Party.FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0 && SimEntityManager.IsTankJob(actor.Job));
            if (tank != null)
                Scene.EntityManager.UsePartyLimitBreak(tank, 3);
        }

        protected SimTimeline ParadiseLost()
        {
            const double enrageAt = 21.5;
            var timeline = new SimTimeline();
            timeline.At(0, () => Scene.ShowDialogue(Self, 48, Scene.PandoraNameId), "潘多拉的失樂園臺詞");
            // 繁中服分支：依輸出扣血時，從失樂園開始讀條起潘多拉可以被打倒。
            timeline.At(0, () => _health?.SetFloor(0), "依輸出扣血：潘多拉可以被打倒");
            timeline.At(0, () =>
            {
                Scene.LockPandoraFacing();
                Scene.PlaceHelper(0, Center, Scene.PandoraHeading).Cast(ActionId.失乐园_预兆, target: Scene.Helpers[0], castTime: 21.2f, executeOnFinish: false);
                CastFrom(Scene.Pandora, ActionId.失乐园_读条, 11.7f, Scene.PandoraHeading);
            }, "失樂園本體與輔助施法者讀條");
            timeline.At(5.429, () => Scene.ShowDialogue(Self, 49, Scene.GaiaNameId), "蓋婭的失樂園臺詞");
            timeline.At(10.501, () => Scene.ShowDialogue(Self, 50, Scene.RyneNameId), "琳的失樂園臺詞");
            timeline.At(12.035, () => Scene.Pandora.ExecuteActionEffect(ActionId.失乐园_读条, Scene.Pandora, Scene.PandoraHeading, null, 1, 13.8f), "失樂園本體演出");
            timeline.At(12.454, () => Scene.EntityManager.GainLimitBreak(30_000, 5), "失樂園讀條中補滿極限技槽");
            if (DamageActive)
            {
                // 繁中服分支：依輸出扣血時過本收尾由血量歸零觸發（PlayDefeat），這裡只放狂暴。
                timeline.At(enrageAt, () =>
                {
                    _health?.Stop(report: true);
                    Scene.Helpers[0].ExecuteActionEffect(ActionId.失乐园_预兆, Scene.Helpers[0], Scene.PandoraHeading, Scene.Party, 8, 2.1f);
                }, "失樂園狂暴結算");
                timeline.At(enrageAt + 0.6, () => EnrageWipe("失樂園狂暴",
                    FormattableString.Invariant($"失樂園讀完時潘多拉還有 {_health?.Percent ?? 0:0.0}%，")), "狂暴：全員陣亡");
                timeline.At(enrageAt + 0.3, () => Scene.ShowDialogue(Self, 52, Scene.PandoraNameId), "潘多拉的失樂園後臺詞（灰機 wiki）");
                // 灰機 wiki：失樂園讀條期間潘多拉血量低時，琳與蓋婭喊 51 號。〔推論〕「血量低」取 10% 以下。
                var cheered = false;
                for (var check = 12.5; check < enrageAt; check += 0.5)
                    timeline.At(check, () =>
                    {
                        if (!cheered && _health != null && _health.Percent <= LowHealthCheerPercent)
                        {
                            cheered = true;
                            Scene.ShowDialogue(Self, 51, RyneAndGaiaName);
                        }
                    }, "琳與蓋婭的低血量臺詞檢查");
                // 潘多拉倒下後，失樂園剩下的演出不再播放。
                return Guard(timeline, () => !_pandoraDefeated);
            }
            if (ClearEnding)
            {
                const double defeatAt = enrageAt - 3;
                // 灰機 wiki：失樂園讀條期間潘多拉血量低時，琳與蓋婭喊 51 號；照劇本打倒時放在倒下前〔推論〕。
                timeline.At(defeatAt - 3, () => Scene.ShowDialogue(Self, 51, RyneAndGaiaName), "琳與蓋婭的低血量臺詞");
                timeline.At(defeatAt, PlayDefeat, "潘多拉倒下");
            }
            else
            {
                timeline.At(enrageAt, () =>
                {
                    Scene.Helpers[0].ExecuteActionEffect(ActionId.失乐园_预兆, Scene.Helpers[0], Scene.PandoraHeading, Scene.Party, 8, 2.1f);
                }, "失樂園狂暴結算");
                // 繁中服分支：原本直接中斷模擬，改成全員陣亡後判定全滅。
                timeline.At(enrageAt + 0.6, () => EnrageWipe("失樂園狂暴", "沒有播放過本收尾，"), "狂暴：全員陣亡");
                timeline.At(enrageAt + 0.3, () => Scene.ShowDialogue(Self, 52, Scene.PandoraNameId), "潘多拉的失樂園後臺詞（灰機 wiki）");
            }
            return timeline;
        }

        // 繁中服分支：原本排在失樂園時間軸裡的過本收尾抽成方法，依輸出扣血時在血量歸零的那一刻播放。各步驟的間隔與原本相同。
        private void PlayDefeat()
        {
            if (_pandoraDefeated)
                return;
            _pandoraDefeated = true;
            _health?.Stop(report: true);
            const double completeAfter = 1.639;
            DefeatPandora();
            Scheduler.ScheduleAfter(0.048, BeginClearScene, "過本黑屏");
            Scheduler.ScheduleAfter(1.069, () =>
            {
                Scene.Pandora.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
                Scene.Pandora.ActorControl(ActorControlCategory.PlayActionTimeline, 0x49);
                _host.EnvironmentService.SetWeather(Scene.Complete.Weather, 0);
                _host.EnvironmentService.SetBgm(Scene.Complete.BGM);
            }, "隱藏潘多拉並切換過本天氣和音樂");
            Scheduler.ScheduleAfter(1.473, Scene.SpawnClearActors, "北側出現琳和蓋婭");
            Scheduler.ScheduleAfter(completeAfter, () =>
            {
                FinishClearTransition(30);
                _clearTransitionActive = false;
                Complete();
                if (Embedded)
                    NotifyEmbedFinished();
            }, "過本黑屏結束");
            Scheduler.ScheduleAfter(completeAfter + 1, () => Me.ShowItemGain(TotemItemId, 1), "獲得巫女圖騰");
            Scheduler.ScheduleAfter(8.079, () => Scene.Pandora.ActorControl(ActorControlCategory.DeadFadeOut), "潘多拉死亡淡出");
            Scheduler.ScheduleAfter(9.917, () => Scene.Pandora.Despawn(), "回收潘多拉");
        }

        private void DefeatPandora()
        {
            Scene.Pandora.StopCasting();
            Scene.Helpers[0].StopCasting();
            Scene.Pandora.Entity.SetNetworkVitals(0);
            Scene.Pandora.ActorControl(ActorControlCategory.ResetActionTimeline);
            Scene.Pandora.ActorControl(ActorControlCategory.DeathAnimation, 0xFFFF);
            Scene.Pandora.ActorControl(ActorControlCategory.SetCharacterMode, 2);
            Scene.Pandora.SetTargetable(false);
            Scene.SetCombatTarget(null);
            for (uint slot = 0x30; slot <= 0x35; slot++)
                Scene.PlayMapEffect(slot, 4, 4);
            Scene.PlayMapEffect(Memories, 8, 4);
        }

        private void BeginClearScene()
        {
            _clearSceneWorld = _host.WorldGeneration;
            _clearTransitionActive = true;
            StartClearTransition();

            Scene.LogDirector(0x40000003);
            Scene.LogDirector(0x40000007);
            Scene.LogDirector(0x40000007, 1);
        }

        protected virtual void StartClearTransition() => _host.EnvironmentService.FadeScreen(true, 30);
        protected virtual void FinishClearTransition(uint frames) => _host.EnvironmentService.FadeScreen(false, frames);

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            StopIncomingOnEnd();
            _health?.Stop(report: false);
            try
            {
                if (_clearSceneWorld == _host.WorldGeneration)
                {
                    if (_clearTransitionActive)
                        FinishClearTransition(0);
                    _host.EnvironmentService.SetBgm(Scene.P5.BGM);
                    _host.EnvironmentService.SetWeather(Scene.P5.Weather);
                }
            }
            finally
            {
                _clearSceneWorld = null;
                _clearTransitionActive = false;
                base.OnStop();
            }
        }
    }
}
