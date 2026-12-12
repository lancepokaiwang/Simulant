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
    // 繁中服分支新增（2026-12-12，依使用者要求）：把 P1 到 P5 五個「完整」預設接成一場。
    //
    // 做法：P1 和單獨執行「P1 完整」時一樣，在開場就準備好；P2 之後的階段各有自己的首領與場地，
    // 所以在上一個階段結束時才清場、切換場地（場地效果、天氣、音樂取自 Scene 裡各階段的 PhaseData）、
    // 生成該階段的首領，再照該階段單獨執行時的順序開場（U7aPreset.EmbedPhase）。
    // 每個階段的長度由各「完整」預設自己提供（EmbedDuration）。
    //
    // 階段轉換是簡化的演出：上一個階段的首領無法選中或倒下 → 清場 → 間隔 → 場地與音樂切換、下一個階段開始
    // （下一個階段的首領何時出現、何時可以選中，由該階段的「完整」預設自己安排）。
    // 間隔（各「完整」預設的 EmbedNextPhaseAt），2026-12-12 用一份公開通關紀錄（FF Logs）校正：
    //   P1→P2 首領血量歸零後 0.17 秒切換場地；P2→P3 永久冰晶消失後 11.26 秒融合；P3→P4 融合後 181.05 秒希瓦可以選中；
    //   P4→P5 兩位首領無法選中後 77.1 秒潘多拉可以選中——這段是過場動畫，沒有製作，〔自訂〕只留 8 秒。
    //   P1→P2 實際上要等下一個階段的首領生成（約 1 秒），會比紀錄晚一點。
    // 實戰轉場時首領的動作、台詞與鏡頭沒有資料，都沒有製作。〔自訂〕換階段時模擬隊員復活。
    [PhaseSelectionOrder(5.95)]
    internal sealed class 全程 : U7aPreset
    {
        public override PhaseData Phase => Scene.P1;
        public override string Name => "P1～P5 全程";
        public override string Author => "Claude（串接各階段的完整預設）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中版新增，沒有實戰記錄檔可對照，也還沒有在遊戲裡完整跑過。\n\n" +
            "從 P1 開怪一路演到 P5 過本，全長約 17 分鐘。各階段的內容與「P1 完整」到「P5 完整」相同，" +
            "並沿用你在那五個預設與各機制單獨練習時選的選項（倒數秒數、P1 首領血量歸零時間、各機制的打法等）。\n\n" +
            "和實戰不同的地方：\n" +
            "· 不計算首領血量：P1 在「P1 完整」設定的歸零時間結束（早於 150 秒時改用預設的 158 秒），P2 到 P4 照那份紀錄的時間換下一個階段（P3、P4 是打倒首領的時間）。\n" +
            "· 階段轉換是簡化的：上一個階段的首領消失，隔幾秒切換場地與音樂，下一個階段的首領出現。" +
            "P1→P2、P2→P3、P3→P4 的間隔照一份公開通關紀錄；P4→P5 實戰有約 77 秒的過場動畫，沒有製作，這裡只留 8 秒。首領在轉場時的動作與台詞沒有製作。\n" +
            "· 換階段時，陣亡的模擬隊員會復活（可取消勾選）。你自己陣亡的話不會復活，模擬仍會繼續。\n" +
            "· 勾選「依輸出扣血」時，各階段的首領照那份紀錄扣血，你要打出自己那個位置的份；P1、P4、P5 在首領被打倒時轉場，" +
            "P1 狂暴、P2 永久冰晶時間切、P3 記憶終結時首領高於 20%、P4／P5 狂暴讀完還沒打倒都會全滅。\n\n" +
            "開場倒數的三個選項和「P1 完整」相同，兩邊的設定會共用。\n\n" +
            "建議先分別跑過各階段的「完整」預設，確認沒有問題再用這個。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            DamageOption(),
            // 開場倒數：和「P1 完整」相同的三個選項（名稱與標籤相同，兩邊的設定會共用）。
            new IntegerOption(nameof(Countdown), "開場倒數秒數", 0, 30, 0,
                "開場前的倒數秒數，0 為不倒數。倒數以聊天訊息顯示，不是遊戲內建的倒數畫面。"),
            new IntegerOption(nameof(CountdownSound), "倒數音效（每秒）", 12, 16, 0,
                "最後 5 秒每秒播放的遊戲內建聊天音效編號，對應巨集的 <se.1> 到 <se.16>，0 為無聲。"),
            new IntegerOption(nameof(StartSound), "倒數音效（開始與結束）", 4, 16, 0,
                "倒數開始與戰鬥開始時播放的遊戲內建聊天音效編號，對應巨集的 <se.1> 到 <se.16>，0 為無聲。"),
            new CheckBoxOption(nameof(ReviveBetweenPhases), "換階段時復活陣亡的模擬隊員", true,
                "實戰沒有這回事；勾選是為了讓後面的階段仍有完整的八人可以練習。")
        };

        [SimOption(IsOptional = true)] public bool ReviveBetweenPhases { get; set; } = true;
        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        [SimOption(IsOptional = true)] public int CountdownSound { get; set; } = 12;
        [SimOption(IsOptional = true)] public int StartSound { get; set; } = 4;

        // 下一個階段的實體在它的開場動作前這麼多秒開始生成（生成約需 1 秒）。
        private const double SpawnLead = 1.5;
        private const int MinimumP1KillTime = 150;
        private static readonly string[] PhaseNames = { "P2", "P3", "P4", "P5" };

        private P1完整 _p1;
        private readonly List<U7aPreset> _started = new List<U7aPreset>();
        private PhaseData _environment;
        private int? _environmentWorld;

        protected override double OpeningLeadIn => _p1?.EmbedLeadIn ?? 4;

        // 輔助施法者的數量取各階段中最多的，全程共用同一批。
        public 全程() : base(Math.Max(Math.Max(24, P42时间结晶.EmbedHelperCount), P51光尘之剑.HelperCount), 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _p1 = new P1完整();
            _p1.EmbedWithSavedOptions(this);
            // 倒數用全程自己的選項（原本只能沿用「P1 完整」存下的值，全程的介面上沒有）。
            _p1.Countdown = Countdown;
            _p1.CountdownSound = CountdownSound;
            _p1.StartSound = StartSound;
            // P1 各段的時間軸排到開怪後約 150 秒；首領太早倒下的話，後面的節點會用到已經清掉的首領。
            // 所以全程裡歸零時間早於 150 秒（不含 0＝不扣血）時改用預設值。
            if (!DamageMode && _p1.KillTime < MinimumP1KillTime)
            {
                _host.LogSim($"【全程】「P1 完整」的首領血量歸零時間設為 {_p1.KillTime} 秒，全程裡改用 {P1Schedule.DefaultKillTime} 秒。");
                _p1.KillTime = P1Schedule.DefaultKillTime;
            }
            _started.Add(_p1);
            _environment = Scene.P1;
        }

        protected override SimPosition InitialPartyPosition(int slot) => _p1.EmbedInitialPosition(slot);

        protected override void PrepareAdditionalActors(Action ready) => _p1.EmbedActors(this, ready);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // P1 的開場動作（倒數、建立仇恨）在開怪前就要開始，由 EmbedInto 立即排入。
            // 依輸出扣血時 P1 可能提早結束，剩下的節點要擋掉，不能留到 P2。
            var p1 = new SimTimeline();
            _p1.EmbedInto(p1, this, 0, OpeningLeadIn);
            timeline.At(0, Guard(p1, () => !_p1.EmbedCancelled));
            if (_p1.EmbedEndsOnItsOwn)
                _p1.EmbedFinished = part => EndPhase(part, 0);
            else
                timeline.At(_p1.EmbedDuration + 0.2, () => EndPhase(_p1, 0), "P1 結束");
            return timeline;
        }

        private static U7aPreset CreatePhase(int index)
        {
            switch (index)
            {
                case 0: return new P2完整();
                case 1: return new P3完整();
                case 2: return new P4完整();
                default: return new P5完整();
            }
        }

        /// <summary>上一個階段結束：清場，並在下一個階段的零點前生成它的首領。index 是下一個階段在 PhaseNames 裡的位置。</summary>
        private void EndPhase(U7aPreset previous, int index)
        {
            var phase = CreatePhase(index);
            var name = PhaseNames[index];
            // 下一個階段的零點（排程器的絕對秒數）。
            var originAt = previous.Origin + previous.EmbedNextPhaseAt;
            StopParts();
            Scene.SetCombatTarget(null);
            Scene.ClearPhaseActors();
            if (ReviveBetweenPhases)
                ReviveParty();

            var wait = Math.Max(0, originAt - Scheduler.ElapsedSeconds);
            var message = $"【全程】上一個階段結束，約 {wait:0} 秒後進入 {name}。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);

            // 模擬隊員走到下一個階段的起始站位（各階段的起始站位都是固定座標）。
            MoveAll(phase.EmbedInitialPosition, Now + Math.Max(2.5, wait - 1), Now + Math.Max(4, wait));
            Scheduler.Schedule(Math.Max(Scheduler.ElapsedSeconds, originAt - phase.EmbedLeadIn - SpawnLead),
                () => BeginPhase(phase, index, originAt), $"生成 {name} 的首領");
        }

        private void BeginPhase(U7aPreset phase, int index, double originAt)
        {
            var name = PhaseNames[index];
            _started.Add(phase);
            phase.EmbedPhase(this, () =>
            {
                // 場地、天氣與音樂在這個階段的零點切換。
                Scheduler.Schedule(phase.Origin, () =>
                {
                    SwitchEnvironment(phase.Phase);
                    var message = $"【全程】進入 {name}。";
                    _host.LogSim(message);
                    GameChat.SendEcho(message, playSound: false);
                }, $"切換到 {name} 的場地");

                void Finish()
                {
                    _host.LogSim("【全程】P5 結束，全程演出完畢。");
                    Complete();
                }

                if (phase.EmbedEndsOnItsOwn)
                {
                    // 依輸出扣血：首領被打倒時由該階段通知。
                    if (index + 1 < PhaseNames.Length)
                        phase.EmbedFinished = part => EndPhase(part, index + 1);
                    else
                        phase.EmbedFinished = _ => Scheduler.ScheduleAfter(1, Finish, "全程結束");
                    return;
                }
                var endsAt = phase.Origin + phase.EmbedDuration;
                if (index + 1 < PhaseNames.Length)
                    Scheduler.Schedule(endsAt + 0.2, () => EndPhase(phase, index + 1), $"{name} 結束");
                else
                    Scheduler.Schedule(endsAt + 1, Finish, "全程結束");
            }, originAt);
        }

        private void ReviveParty()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                var actor = Scene.Party[slot];
                if (!IsSimulated(slot) || !actor.IsActive || actor.Entity.HP != 0)
                    continue;
                try
                {
                    actor.Revive(actor.Entity.MaxHP);
                    _host.LogSim($"【全程】{Roles[slot]} 在換階段時復活。");
                }
                catch (Exception error)
                {
                    _host.LogWarning($"【全程】{Roles[slot]} 復活失敗：{error.Message}");
                }
            }
        }

        // 場地效果的寫法比照模擬開始時套用階段初始狀態的做法：把下一個階段有設定的槽位設成它的初始值；
        // 兩個階段都是預設值（0x4）的槽位不必重送。
        private void SwitchEnvironment(PhaseData next)
        {
            try
            {
                var previous = _environment?.MapEffectFlags;
                var effects = next.MapEffectFlags;
                for (var slot = 0; slot < effects.Count; slot++)
                {
                    if (!(effects[slot] is ushort mask))
                        continue;
                    var before = previous != null && slot < previous.Count ? previous[slot] : null;
                    if (before != mask || mask != 0x4)
                        Scene.PlayMapEffect((uint)slot, mask);
                }
                _environmentWorld = _host.WorldGeneration;
                _host.EnvironmentService.SetWeather(next.Weather);
                _host.EnvironmentService.SetBgm(next.BGM);
                _environment = next;
            }
            catch (Exception error)
            {
                _host.LogWarning($"【全程】切換到 {next.Name} 的場地失敗，機制仍會繼續：{error.Message}");
            }
        }

        private void StopParts()
        {
            foreach (var part in _started)
            {
                try
                {
                    part.EmbedStop();
                }
                catch (Exception)
                {
                    // 某一個階段的收尾失敗不影響其他階段。
                }
            }
            _started.Clear();
        }

        protected override void OnStop()
        {
            try
            {
                StopParts();
                // 場地效果由模擬工作階段還原成開始時的階段（P1）；天氣與音樂在這裡還原。
                if (_environmentWorld == _host.WorldGeneration && !ReferenceEquals(_environment, Scene.P1))
                {
                    _host.EnvironmentService.SetBgm(Scene.P1.BGM);
                    _host.EnvironmentService.SetWeather(Scene.P1.Weather);
                }
            }
            catch (Exception)
            {
                // 停止時場景可能已經在清理，還原失敗不影響停止。
            }
            finally
            {
                _environmentWorld = null;
                base.OnStop();
            }
        }
    }
}
