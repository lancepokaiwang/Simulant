using Simulant.Content.U5a.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P1～P4 全程（繁中服分支新增，2026-12-16）：從開怪一路打到 P4 時間切，依記錄檔的時間把四個階段串起來。
    /// 各階段用使用者單獨練習該階段時存下的選項（職能、示範模式、依輸出扣血、開場倒數用全程自己的）。
    /// 前一個階段結束（FinishPhase）時立刻開始下一個階段；下一個階段零點前的轉場在前一個階段開始時先排好（EmbedPreludeAhead）。
    /// 實體在開場時全部生成，各階段共用同一個 key 的實體。
    /// </summary>
    [PhaseSelectionOrder(4.9)]
    internal sealed class TeaFullRun : TeaPreset
    {
        public override string Name => "P1～P4 全程（開場到時間切）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 31);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "依繁中服戰鬥記錄的時間，" +
            "把 P1（有生命活水、限制器減檔）、P2（殘暴正義號、巡航驅逐者）、P3（至尊亞歷山大）、P4（完美亞歷山大）連續演出，" +
            "最後時間牢獄命中 3 秒後全員陣亡（勾選「依輸出扣血」而且輸出足夠時，在讀條中打倒完美亞歷山大，本輪結束）。\n\n" +
            "各階段的處理與單獨練習時相同，使用你單獨練習該階段時存下的選項；職能、示範、依輸出扣血、開場倒數用這裡的選項。\n\n" +
            "勾選「依輸出扣血」時，P2 在雙王都倒下後轉場，狂暴讀完仍有首領存活才會因輸出不足全滅；P4 完美亞歷山大在記錄檔裡沒有打倒（時間切時剩約 1.3%），" +
            "所以勾選時 P4 改用 FF Logs 通關紀錄的平均輸出：沒有人失誤時約在時間牢獄讀條中打倒，打倒時本輪結束。\n\n" +
            "勾選「首領傷害」（實驗性，數值仍待校正）時，P1～P4 都會扣首領傷害，換階段時不中斷（護盾與假補師延續）；假隊友的職業與血量上限整場都用「假隊友配置」那一組。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>(new SimOptionBase[]
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<int>(nameof(StartPhase), "起始階段", 0, new Map<int>
            {
                [0] = "P1（從頭開始）", [1] = "P2 → P4", [2] = "P3 → P4", [3] = "P4"
            }),
            DamageOption(),
            TargetSwapOption(),
            // 繁中服分支（2026-12-19）：首領傷害（實驗性），P1～P4 都有資料，換階段時不關（各階段的 StopIncomingOnEnd），最後由 OnStop 關。
            IncomingOption(),
            IncomingLineupOption(),
        }.Concat(CountdownOptions()));

        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override int CountdownSeconds => Countdown;

        [SimOption(IsOptional = true)] public int StartPhase { get; set; }
        private TeaPreset[] _parts;

        // 繁中服分支（2026-12-19）：首領傷害。隊員職業與血量由最上層的預設在建立小隊時決定，所以全程自己要覆寫（同絕 光暗未來殲滅戰全程）；
        // 沒勾選時回傳 null，行為不變。
        protected override IReadOnlyList<Simulant.Simulation.AutoRole> PartyRoles => IncomingPartyRoles();
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingPartyMaxHp();

        public TeaFullRun() : base(new[] { TeaP1.HelperCount, TeaP2.HelperCount, TeaP3.HelperCount, TeaP4.HelperCount }.Max())
        {
        }

        protected override void PrepareExercise()
        {
            _parts = new TeaPreset[] { new TeaP1(), new TeaP2(), new TeaP3(), new TeaP4() };
        }

        protected override SimPosition InitialPartyPosition(int slot, int section) => _parts[StartPhase].EmbedInitialPosition(slot);

        protected override double OpeningLeadIn => StartPhase == 2 ? Math.Max(7, base.OpeningLeadIn) : base.OpeningLeadIn;

        protected override void BeforePartyPlacement()
        {
            if (StartPhase == 0) return;
            // P2 站位需要先建立本輪的點名計畫。跳過前段時不會收到上一階段的轉場狀態。
            var first = _parts[StartPhase];
            first.DirectEntry = true;
            first.Embed(this);
        }

        protected override void PrepareActors(Action ready)
        {
            foreach (var part in _parts.Skip(StartPhase == 0 ? 0 : StartPhase + 1))
                part.Embed(this);
            PrepareParts(StartPhase, ready);
        }

        private void PrepareParts(int index, Action ready)
        {
            if (index >= _parts.Length)
            {
                ready();
                return;
            }
            _parts[index].EmbedPrepareActors(() => PrepareParts(index + 1, ready));
        }

        protected override void BeforeMainTimeline()
        {
            ScheduleCountdown();
            QuickPhase = new QuickProgress(StartPhase + 1, Origin);
            _parts[StartPhase].EmbedPrelude(Origin);
        }

        protected override SimTimeline BuildExercise()
            => new SimTimeline().At(0, () => StartPart(StartPhase), $"P{StartPhase + 1} 開始");

        private void StartPart(int index)
        {
            var part = _parts[index];
            part.PhaseFinished = finished =>
            {
                if (finished is TeaP3 prime && index + 1 < _parts.Length && _parts[index + 1] is TeaP4 perfect)
                    perfect.CanSeeFutures = prime.CanSeeFutures;
                finished.EmbedStop();
                if (index + 1 < _parts.Length)
                    StartPart(index + 1);
                else
                    Complete();
            };
            _host.LogSim($"【全程】{part.Name} 開始（全程 {Now:0.0} 秒，記錄檔 {PartStartsAt(index):0.0} 秒）。");
            // 審查修正（2026-12-16）：零點用預計的時間（上一個階段的零點＋長度），差 0.5 秒內時不累積排程延遲與 P1 的 0.01 秒；
            // 差太多（上一個階段提早結束）時用現在。
            var origin = Scheduler.ElapsedSeconds;
            if (index == StartPhase)
                origin = Origin;
            else if (_parts[index - 1].EmbedDuration > 0)
            {
                var planned = _parts[index - 1].Origin + _parts[index - 1].EmbedDuration;
                if (Math.Abs(planned - origin) <= 0.5)
                    origin = planned;
            }
            // P2 慢場時兩隻首領仍在場上，P3 的登場必須等雙王都倒下。
            if (part is TeaP1 liquid && DamageActive)
                liquid.PrepareNextPhase = _parts[index + 1].EmbedPreludeAhead;
            if (part is TeaP2 duo)
                duo.PrepareNextPhase = _parts[index + 1].EmbedPreludeAhead;
            QuickPhase = new QuickProgress(index + 1, origin);
            part.EmbedStart(origin);
            // 下一個階段零點前的轉場（首領登場、臺詞、場地效果）照記錄檔的時間先排好，落在本階段的最後幾秒。
            if (!(part is TeaP2) && !(part is TeaP1 && DamageActive) && index + 1 < _parts.Length && part.EmbedDuration > 0)
                _parts[index + 1].EmbedPreludeAhead(part.Origin + part.EmbedDuration);
        }

        // 繁中服分支（2026-12-31）：P4 的原生轉場演出會借用介面與鏡頭，出錯與暫停時轉給各階段歸還。
        internal override void ReturnScreen()
        {
            foreach (var part in _parts ?? Array.Empty<TeaPreset>())
                part.ReturnScreen();
        }

        internal override void HoldScreen(bool held)
        {
            foreach (var part in _parts ?? Array.Empty<TeaPreset>())
                part.HoldScreen(held);
        }

        private static double PartStartsAt(int index) => new[] { TeaSchedule.P1, TeaSchedule.P2, TeaSchedule.P3, TeaSchedule.P4 }[index];

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-31）：先還介面與鏡頭；後面任何一個階段停止時出錯，畫面也已經還給玩家。
            ReturnScreen();
            base.OnStop();
            if (_parts != null)
                foreach (var part in _parts.Skip(StartPhase))
                    part.EmbedStop();
            // 繁中服分支（2026-12-19）：首領傷害的狀態在最上層，換階段時不關（各階段串接時呼叫 StopIncomingOnEnd 不做事），
            // 整輪結束或手動停止時在這裡關（沒開啟時不做事）。
            StopIncoming();
        }
    }
}
