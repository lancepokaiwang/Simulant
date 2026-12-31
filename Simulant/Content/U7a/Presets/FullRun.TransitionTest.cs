using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>轉場測試要看的轉場（繁中服分支，2026-12-15）。數值是下一個階段在 全程.PhaseNames 裡的位置。</summary>
    internal enum TransitionTestChoice
    {
        P1ToP2 = 0,
        P2ToP3 = 1,
        P3ToP4 = 2,
        P4ToP5 = 3
    }

    // 繁中服分支（2026-12-15，使用者要求：單獨選階段看不到轉場，只能跑 17 分鐘的全程）：轉場測試。
    // 從上一個階段的結尾狀態開始（使用者選擇）：直接生成上一個階段結束時場上的首領，不跑任何機制，
    // 幾秒後走全程的換階段流程（EndPhase：清場、轉場臺詞與演出、換場地、下一個階段開場），下一個階段開始後一段時間自動結束。
    internal partial class 全程
    {
        /// <summary>上一個階段在測試開始後幾秒結束。〔自訂〕</summary>
        private const double TestPreviousEndsAt = 3.0;

        /// <summary>下一個階段的零點之後幾秒結束測試（null＝不是轉場測試）。</summary>
        private double? _stopAfterPhaseStarts;

        /// <summary>
        /// 下一個階段開始後幾秒結束測試（使用者選擇：開場約 10 秒）。P3 要等暗之巫女可以選中（14.26 秒〔FF Logs〕），所以是 17 秒。〔自訂〕
        /// </summary>
        private static double TestStopsAfter(int index) => index == (int)TransitionTestChoice.P2ToP3 ? 19 : 10;

        /// <summary>
        /// 轉場測試的 Phase（選預設時載入、模擬開始時套用的場地效果）固定是 P4（審查意見）：
        /// 模擬工作階段與介面讀的是介面上那個預設的 Phase，它的選項不會被設定（選項只套用到每一輪新建的實例），
        /// 所以 Phase 不能隨「轉場」選項變。開始時再由時間軸換成上一個階段的場地（BuildTransitionTest）。
        /// </summary>
        private protected static PhaseData TestAppliedPhase => Scene.P4;

        /// <summary>上一個階段的場地。</summary>
        private protected static PhaseData TestPreviousPhase(int index)
        {
            switch (index)
            {
                case 0: return Scene.P1;
                case 1: return Scene.P2;
                case 2: return Scene.P3;
                default: return Scene.P4;
            }
        }

        /// <summary>上一個階段的「完整」預設（只用來算轉場的間隔，不執行）。</summary>
        private static U7aPreset TestPreviousPreset(int index)
        {
            switch (index)
            {
                case 0: return new P1完整();
                case 1: return new P2完整();
                case 2: return new P3完整();
                default: return new P4完整();
            }
        }

        private protected void PrepareTransitionTest(int index)
        {
            // 下一個階段會讀攻略方式（RunStrategy），和全程一樣先設好；轉場測試沒有攻略選項，用預設的繁中打法。
            SetStrategy(BuildStrategy());
            _stopAfterPhaseStarts = TestStopsAfter(index);
            // 模擬工作階段套用的是 TestAppliedPhase，停止時場地效果也還原成它；天氣與音樂跟著還原成它。
            _startEnvironment = _environment = TestAppliedPhase;
        }

        /// <summary>
        /// 上一個階段結束時場上的首領〔推論：位置與外觀照各階段結尾的寫法〕：
        /// P1 絕命戰士在場中；P2 冰巫女（光之形態）在永久冰晶的位置、面朝南邊的蓋婭（同 P3 完整單獨練習時生成的希瓦）；
        /// P3 暗之巫女在場中；P4 希瓦·米特隆與暗之巫女在「光與暗的龍詩」開場的位置（Scene.PrepareP4Ending）。
        /// </summary>
        private protected void PrepareTransitionBosses(int index, Action<SimActor> ready)
        {
            switch (index)
            {
                case 0:
                    Scene.PrepareFatebreaker(ready);
                    break;
                case 1:
                    Scene.PrepareIceMaiden(Center, TransitionData.ShivaFrozenHeading, lightForm: true, ready: ready);
                    break;
                case 2:
                    Scene.PrepareOracle(ready);
                    break;
                default:
                    Scene.PrepareP4Ending(ready);
                    break;
            }
        }

        /// <summary>P2→P3 還要有跪著的蓋婭（P2 結束時的樣子，同 P3 完整單獨練習時的生成方式）。</summary>
        private protected void PrepareTransitionActors(int index, Action ready)
        {
            if (index == (int)TransitionTestChoice.P2ToP3)
                Scene.SpawnGaia(TransitionData.GaiaPosition, TransitionData.GaiaHeading, _ =>
                {
                    Scene.KneelGaia();
                    ready();
                });
            else
                ready();
        }

        /// <summary>小隊一開始就站在下一個階段的起始站位（換階段時全程也是讓隊員走到這裡），不必走動。</summary>
        private protected SimPosition TransitionTestPosition(int index, int slot) => CreatePhase(index).EmbedInitialPosition(slot);

        private protected SimTimeline BuildTransitionTest(int index)
        {
            var timeline = new SimTimeline();
            var previous = TestPreviousPhase(index);
            var next = PhaseNames[index];
            timeline.At(0, () =>
            {
                // 從模擬工作階段套用的場地（TestAppliedPhase）換成上一個階段的場地：場地效果只送不同的槽位，連天氣與音樂。
                if (ReferenceEquals(previous, _environment))
                {
                    _environmentWorld = _host.WorldGeneration;
                    _host.EnvironmentService.SetWeather(previous.Weather);
                    _host.EnvironmentService.SetBgm(previous.BGM);
                }
                else
                    SwitchEnvironment(previous);
                // 上一個階段結束時首領都不能選中（P1 絕命戰士倒下前可以選中）。
                foreach (var boss in TestPreviousBosses(index))
                {
                    if (boss == null || !boss.IsActive)
                        continue;
                    HoldBoss(boss);
                    if (index != (int)TransitionTestChoice.P1ToP2)
                        boss.SetTargetable(false);
                    // 繁中服分支（2026-12-23）：P2 結尾希瓦舉著手（記錄檔）。
                    if (index == (int)TransitionTestChoice.P2ToP3)
                        Scene.RaiseUsurperHand(boss);
                }
                var message = $"【轉場測試】{previous.Name} 的結尾，{TestPreviousEndsAt:0} 秒後轉場到 {next}。";
                _host.LogSim(message);
                GameChat.SendEcho(message, playSound: false);
            }, "轉場測試：上一個階段的結尾");

            switch (index)
            {
                case (int)TransitionTestChoice.P1ToP2:
                    // 同 P1 完整首領倒下（P1完整.Defeat）：死亡動作、淡出；全程在 0.2 秒後換階段。
                    timeline.At(TestPreviousEndsAt, () =>
                    {
                        var boss = Boss;
                        if (boss == null || !boss.IsActive)
                            return;
                        boss.StopCasting();
                        boss.SetTargetable(false);
                        Scene.PlayDeath(boss);
                        Scheduler.ScheduleAfter(TransitionData.DefeatFadeOutAfter, () =>
                        {
                            if (boss.IsActive)
                                boss.ActorControl(ActorControlCategory.DeadFadeOut);
                        }, "絕命戰士死亡淡出");
                    }, "轉場測試：絕命戰士倒下");
                    timeline.At(TestPreviousEndsAt + 0.2, () => EndForTransitionTest(index), "轉場測試：P1 結束");
                    break;
                case (int)TransitionTestChoice.P3ToP4:
                    // 同 P3 完整的結尾：暗之巫女播離場動作，1.2 秒後換階段。
                    timeline.At(TestPreviousEndsAt, () =>
                    {
                        var oracle = Scene.Oracle;
                        if (oracle != null && oracle.IsActive)
                            Play(oracle, TransitionData.LeaveTimeline);
                        Scene.SetCombatTarget(null);
                    }, "轉場測試：暗之巫女離場");
                    timeline.At(TestPreviousEndsAt + 1.2, () => EndForTransitionTest(index), "轉場測試：P3 結束");
                    break;
                case (int)TransitionTestChoice.P4ToP5:
                    // 同 P4 完整的結尾：兩位首領原地隱去。
                    timeline.At(TestPreviousEndsAt, () =>
                    {
                        HideP4Bosses();
                        EndForTransitionTest(index);
                    }, "轉場測試：P4 結束");
                    break;
                default:
                    timeline.At(TestPreviousEndsAt, () => EndForTransitionTest(index), $"轉場測試：{previous.Name} 結束");
                    break;
            }
            return timeline;
        }

        private IEnumerable<SimActor> TestPreviousBosses(int index)
        {
            switch (index)
            {
                case 0: return new[] { Boss };
                case 1: return new[] { Scene.Shiva };
                case 2: return new[] { Scene.Oracle };
                default: return new[] { Scene.Shiva, Scene.Oracle };
            }
        }

        /// <summary>
        /// 走全程的換階段流程。下一個階段的零點：和全程相同，上一個階段的「完整」預設的 EmbedNextPhaseAt − EmbedDuration，
        /// 再扣掉全程在 EmbedDuration 後 0.2 秒才換階段的時間。P4 用單獨執行時的值（比全程裡多 0.5 秒）。
        /// </summary>
        private void EndForTransitionTest(int index)
        {
            var previous = TestPreviousPreset(index);
            var gap = Math.Max(0, previous.EmbedNextPhaseAt - previous.EmbedDuration - 0.2);
            EndPhase(index, Scheduler.ElapsedSeconds + gap);
        }

        private void FinishTransitionTest()
        {
            StopParts();
            _host.LogSim("【轉場測試】下一個階段已經開始，測試結束。");
            Complete();
            Scheduler.ScheduleAfter(2.5, () => FinishTimeline?.Invoke(), "回收轉場測試的模擬實體");
        }
    }

    /// <summary>
    /// 工具：轉場演出測試（繁中服分支，2026-12-15，使用者要求）。流程寫在 全程（FullRun.TransitionTest.cs），這裡只有選項與介面文字。
    /// 測試用，選擇階段的清單預設不列出，按住 Alt 打開下拉選單時才列出（TestPreset）。
    /// </summary>
    [PhaseSelectionOrder(5.96)]
    [TestPreset]
    internal sealed class 轉場測試 : 全程
    {
        public override string Name => "工具：轉場演出測試";
        public override string Author => "Claude（使用者要求）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 15);
        public override string Description => "繁中版新增，測試用。\n\n" +
            "只看階段之間的轉場，不必跑 17 分鐘的「P1～P5 全程」。從上一個階段結束時的樣子開始（首領站好，不跑機制），" +
            "3 秒後照全程的流程轉場：清場、轉場臺詞與演出、換場地與音樂、下一個階段的首領出場；" +
            "下一個階段開始約 10 秒後（P3 是 17 秒，等暗之巫女可以選中）自動結束。\n\n" +
            "和全程不同的地方：上一個階段結尾的樣子是重建的（首領的位置與外觀是推論）；P4→P5 的時間比全程晚約 0.5 秒。" +
            "選這個預設時先載入 P4 的場地，開始後才換成上一個階段的場地；停止後回到 P4 的場地。\n\n" +
            "按住 Alt 打開選擇清單時才會列出。";

        // 固定，不隨選項變（見 TestAppliedPhase）。
        public override PhaseData Phase => TestAppliedPhase;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<TransitionTestChoice>(nameof(Transition), "轉場", TransitionTestChoice.P4ToP5, new Map<TransitionTestChoice>
            {
                [TransitionTestChoice.P1ToP2] = "P1→P2（絕命戰士倒下、冰巫女出場）",
                [TransitionTestChoice.P2ToP3] = "P2→P3（希瓦對蓋婭施法、蓋婭變成暗之巫女）",
                [TransitionTestChoice.P3ToP4] = "P3→P4（暗之巫女離場、P4 首領出場）",
                [TransitionTestChoice.P4ToP5] = "P4→P5（遊戲原生的轉場演出，約 1.5 分鐘）"
            }, "要看哪一段轉場。")
        };

        [SimOption] public TransitionTestChoice Transition { get; set; } = TransitionTestChoice.P4ToP5;

        protected override double OpeningLeadIn => 2;

        // 繁中服分支（重播跳轉）：轉場測試沒有完整的階段可以接續，維持舊做法（用段落自己的單獨預設）。
        internal override bool SupportsReplayStartAtSegment => false;

        protected override void PrepareExercise() => PrepareTransitionTest((int)Transition);

        protected override void PrepareBosses(Action<SimActor> ready) => PrepareTransitionBosses((int)Transition, ready);

        protected override void PrepareAdditionalActors(Action ready) => PrepareTransitionActors((int)Transition, ready);

        protected override SimPosition InitialPartyPosition(int slot) => TransitionTestPosition((int)Transition, slot);

        protected override SimTimeline BuildExercise() => BuildTransitionTest((int)Transition);
    }
}
