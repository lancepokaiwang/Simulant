using Simulant.Content.U7a.Abilities;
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
using System.Numerics;
using Job = Simulant.Game.FFCS.Client.Game.Character.Job;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-11，依使用者要求）：把 P2 的五個預設依實戰順序串起來，做法比照「P1 完整」。
    //
    // 各段的起點取自 cactbot 的時間軸（futures_rewritten.txt），以 P2 場地切換為 0 秒（時間軸的 200.0）：
    //   四劍斬開始讀條 210.3 → 10.3
    //   鑽石星塵：鑽石星塵結算 235.9 對應該預設的 10.079 秒，神聖射線 283.3 對應 57.368 秒 → 25.85
    //   鏡中奇遇：讀條結算 293.0 對應該預設的 2.9 秒，第一次強放逐 323.3 對應 33.27 秒 → 90.1
    //   光之失控：全體傷害 332.7 對應該預設的 4.971 秒，光之波動 370.8 對應 43.119 秒 → 127.7
    //   絕對零度：全體傷害 390.1 對應該預設的 10.9 秒 → 179.2
    // 2026-12-12 改用一份公開通關紀錄（FF Logs）的實測值，零點以四劍斬開始讀條往前 10.3 秒推得（同 cactbot 的定義），
    // 每個值是該段第一個讀條開始的時間：鏡中顯影 25.94、鏡中奇遇 90.10、光之失控 127.92、絕對零度 179.35。
    // 和上面 cactbot 推得的值相差 0.1～0.2 秒。四劍斬第二擊改依繁中 ACT，起讀為 10.3＋6.61＝16.91。
    // 各預設自己的開場動作（首領跳躍、仇恨、普攻）排在各自起點之前，換算後和時間軸上的「跳到南側 224.5」「回場中 326.4」相符。
    //
    // 首領的空檔（繁中服分支 2026-12-14）：〔FF Logs〕9 場公開紀錄裡，P2 冰巫女只有鏡中奇遇兩次拉怪
    // （約 +97.9～101.4、+110～116.2 秒）移動過，其餘時間都在場中；這兩次由 P22镜中奇遇 原本的設定處理，
    // 本預設其他地方的冰巫女只面向一仇（TurnToTank），不會被拉動。
    //
    // 各段之間隊員怎麼走到下一段的起始站位，時間軸沒有資料，是自訂的。
    // 鑽石星塵、鏡中奇遇、光之失控是原作者的預設，串接時只設定選項，不改它們的內容。
    [PhaseSelectionOrder(2.9)]
    internal sealed class P2完整 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        public override PhaseData Phase => Scene.P2;
        public override string Name => "P2 完整";
        public override string Author => "Claude（串接現有預設）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 11);
        public override string Description => "四劍斬與鑽石星塵已依繁中服實戰紀錄校正。\n\n" +
            "依實戰順序連續演出：四劍斬 → 鑽石星塵＋神聖射線 → 鏡中奇遇＋強放逐 → 光之失控＋強放逐＋光之波動 → 絕對零度～永久冰晶，全長約 4 分 17 秒。\n" +
            "機制選項可在這裡修改，與單一機制及全程同步。不計算血量；最後的永久冰晶階段時間到就結束。\n" +
            "各段的起點取自公開的時間軸；段落之間隊員走到下一段起始站位的時機是自訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            DamageOption(),
            FoodOption(),
            IncomingOption(),
            new CheckBoxOption(nameof(JpStyle), "日野打法", true,
                "勾選時各段都用日野打法：鑽石星塵與鏡中奇遇的「日野打法」、光之失控的「日野」解法、鏡子對稱時原地順時針找紅鏡。" +
                "取消勾選時用各預設原本的國服打法（永久冰晶階段只有日野站位）。"),
            // 繁中服分支（2026-12-14）：原本固定 MT 無敵單吃，改成可選；選「換 T」時神聖射線讀條開始時 MT 挑釁拿回冰巫女。
            new P20四剑斩().Options.First(o => o.PropertyName == "Handling").CloneAs(nameof(SlapHandling), "四劍斬：處理方式")
        };

        [SimOption(IsOptional = true)] public bool JpStyle { get; set; } = true;
        [SimOption(IsOptional = true)] public QuadrupleSlapHandling SlapHandling { get; set; } = QuadrupleSlapHandling.MtInvulnerable;

        private const double SlapAt = P2Schedule.SlapAt;
        private const double DiamondDustAt = 25.94;
        // 神聖射線開始讀條（見 P2Schedule.TakeBackAfterDiamondDust），不模擬退避〔自訂〕。
        private const double TakeBackAt = DiamondDustAt + P2Schedule.TakeBackAfterDiamondDust;
        private const double MirrorAt = 90.1;
        // 繁中服分支（2026-12-14，使用者決定）：由 127.92 改用 9 場中位數 127.82（見 P2Schedule.LightRampantAt）。
        private const double LightRampantAt = P2Schedule.LightRampantAt;
        private const double AbsoluteZeroAt = 179.35;
        // 〔cactbot〕場地切換後 4.1 秒首領才能選中。
        private const double TargetableAt = 4.1;
        // 絕對零度那一段從讀條到永久冰晶消失是 77 秒（FF Logs）。
        private const double EndsAt = AbsoluteZeroAt + P24绝对零度.PhaseEndsAt;

        // 〔FF Logs〕絕對零度讀完時冰巫女無法選中（讀條開始後 9.97 秒）。
        private const double ShivaLeavesAt = AbsoluteZeroAt + 9.97;

        // 繁中服分支（2026-12-14）：各段預設沒有安排、由本預設補上的冰巫女動作（對照表見開發說明 08-首領時間軸對照）。
        // 〔FF Logs〕9 場公開通關紀錄：四劍斬開始讀條後 12.2 秒普攻一次；
        // 可以選中到四劍斬之間沒有普攻，所以串接時 P20 不放開場前的普攻。
        // 絕對零度開始讀條前 6.33、3.30 秒普攻、2.94 秒原地跳躍一次；串接時 P24 不放它自己在 −2 秒的普攻。
        // 數值都在 P2Schedule。
        // 〔沿用 P23〕跳躍演出後多久落地：和原作者 P23 光之失控跳回場中相同（−1.182 起跳、−0.542 落地）。
        private const double JumpLandsAfter = 0.64;
        private BossHealth _shivaHealth;

        private P20四剑斩 _slap;
        private P21钻石星尘 _diamondDust;
        private P22镜中奇遇 _mirror;
        private P23光之失控 _lightRampant;
        private P24绝对零度 _absoluteZero;

        protected override double OpeningLeadIn => 2;
        // 整場串接時不必等實體就定位，首領生成好就開始。
        internal override double EmbedLeadIn => 0;
        internal override double EmbedDuration => EndsAt;
        // 〔FF Logs〕永久冰晶的死亡事件（76.98）後 11.26 秒融合（cactbot 是 11.2 秒）；使用者的 ACT 記錄檔是 88.2～88.3 秒。
        internal override double EmbedNextPhaseAt => AbsoluteZeroAt + TransitionData.JunctionAfterAbsoluteZero;

        // 輔助施法者的數量取各段中最多的（鑽石星塵 24 個），各段共用同一批。
        public P2完整() : base(24, 9707)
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

        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, 0, lightForm: false, ready: ready, parked: true);

        // ── 繁中服分支（重播跳轉）：重播可以從本階段的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）。
        /// 可否選中、位置、仇恨由重播照紀錄還原；這裡補冰巫女的坦克目標、戰鬥目標、只面向一仇，以及依輸出扣血的開始。
        /// 鏡中奇遇、光之失控期間的跟隨方式由各段自己在開頭設定。
        /// </summary>
        private protected override void PrepareReplaySeek(SimReplay.ReplaySegment start)
        {
            var cut = SeekCut;
            if (cut <= TargetableAt)
                return;
            ScheduleAtOrNow(cut, () =>
            {
                Scene.SetTankTarget(Scene.Shiva);
                Scene.SetCombatTarget(Scene.Shiva);
                TurnToTank(Scene.Shiva);
                if (DamageActive && _shivaHealth == null && cut < ShivaLeavesAt)
                {
                    _shivaHealth = new BossHealth(this, "冰巫女", Scene.Shiva, FruDamageData.P2, floor: 1);
                    _shivaHealth.Start();
                }
            }, "重播接續：還原冰巫女的狀態");
        }

        protected override bool ParksBosses => true;

        protected override void PrepareExercise()
        {
            // 四劍斬：全程有設定攻略方式時照它，否則照本預設的「四劍斬：處理方式」選項（預設 MT 無敵單吃，繁中打法常見）。
            // 繁中服分支：把全程實際採用的處理方式寫回本預設自己的選項，重播檔結尾才會記到當時的選擇（單獨重播這一段用）。
            SlapHandling = RunStrategy?.SlapHandling ?? SlapHandling;
            _slap = new P20四剑斩 { Handling = SlapHandling };
            _diamondDust = new P21钻石星尘 { JpStyle = JpStyle };
            _mirror = new P22镜中奇遇
            {
                BlueDirection = ExerciseDirection.Random,
                RedAssignment = JpStyle ? RedMirrorAssignment.Clockwise : RedMirrorAssignment.RangedLeft,
                JpStyle = JpStyle
            };
            _lightRampant = new P23光之失控
            {
                Strategy = JpStyle ? LightRampantStrategy.Jp : LightRampantStrategy.GreyNine,
                Assignment = LightRampantAssignment.Random
            };
            // 全程設定攻略方式時照它（FruStrategy）。
            if (RunStrategy != null)
            {
                _diamondDust.JpStyle = RunStrategy.JpStyle;
                _diamondDust.JpBothCounterclockwise = RunStrategy.JpBothCounterclockwise;
                _mirror.JpStyle = RunStrategy.JpStyle;
                _mirror.RedAssignment = RunStrategy.RedAssignment;
                _lightRampant.Strategy = RunStrategy.LightRampant;
            }
            _absoluteZero = new P24绝对零度();
            foreach (var part in Parts)
                part.EmbedMechanic(this);
        }

        private IEnumerable<U7aPreset> Parts
            => new U7aPreset[] { _slap, _diamondDust, _mirror, _lightRampant, _absoluteZero };

        /// <summary>
        /// 繁中服分支（2026-12-16，使用者要求）：依輸出扣血時，絕對零度讀完（冰巫女無法選中）那一刻冰巫女沒有低於 20% 就全滅
        /// （重現規則 1：DPS 檢查沒過）。門檻與來源見 P2Schedule.AbsoluteZeroHpLimit。
        /// 重播時血量照紀錄的比例，結果和當時相同。
        /// </summary>
        private void CheckAbsoluteZeroHp()
        {
            if (_shivaHealth == null || !P2Schedule.AbsoluteZeroWipes(_shivaHealth.Percent))
                return;
            // 繁中服分支（2026-12-23）：〔記錄檔〕全員在 0.9 秒後的全體傷害（改成 40334）倒下，所以這裡只判定，陣亡由 P24 處理。
            _absoluteZero.WipeReason = FormattableString.Invariant(
                $"冰巫女在絕對零度讀完時還剩 {_shivaHealth.Percent:0.0}%（要低於 {P2Schedule.AbsoluteZeroHpLimit:0}%），");
        }

        // 〔自訂〕P1 結束後全隊在場中附近。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(0, 6), 2.5f);

        protected override void PrepareAdditionalActors(Action ready)
        {
            // 依序讓各段生成自己的實體（映象、鏡子、水晶），全部就緒後才開始。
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

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；越早越好，之前加上的護盾不會進帳本。
            // 〔FF Logs〕P2 資料的零點＝四劍斬開始讀條 − 10.3 秒，和本預設時間軸的零點相同（SlapAt 10.3）；全程串接時 Origin 已是 P2 的零點。
            StartIncoming(2);
            // 繁中服分支（2026-12-14）：同一首領期間仇恨接續（見 Scene.SetTankTarget）。
            Scene.KeepEnmity = true;
            // 繁中服分支：冰巫女從停放點移到場中（面朝南）出場。
            Scene.Shiva.ActorSetPos(new Vector3(Center, 0), 0);
            Scene.Shiva.SetTargetable(false);
            Scene.EntityManager.SetCombatTarget(null);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            if (DamageActive)
            {
                // 冰巫女在 P2 不會被打倒（紀錄那一場絕對零度時還剩 14.1%）。永久冰晶的檢查在「P2-4」那一段。
                timeline.At(TargetableAt, () =>
                {
                    _shivaHealth = new BossHealth(this, "冰巫女", Scene.Shiva, FruDamageData.P2, floor: 1);
                    _shivaHealth.Start();
                }, "依輸出扣血：冰巫女");
                timeline.At(ShivaLeavesAt, () =>
                {
                    _shivaHealth?.Stop(report: true);
                    CheckAbsoluteZeroHp();
                }, "依輸出扣血：冰巫女結束");
            }
            timeline.At(TargetableAt, () =>
            {
                Scene.Shiva.SetTargetable(true);
                Scene.SetTankTarget(Scene.Shiva);
                Scene.SetCombatTarget(Scene.Shiva);
                // 〔九場〕冰巫女在場中面朝南出現，可選中後面向一仇；鏡中奇遇、光之失控期間由各段自己設定。
                // 繁中服分支（2026-12-14）：只轉向、不移動（〔FF Logs〕9 場 P2 只有鏡中奇遇兩次拉怪，見檔頭）。
                TurnToTank(Scene.Shiva);
            }, "冰巫女可以選中");

            // EmbedInto 後面兩個數字：段落的起點、該段開場動作最早提前幾秒。
            _slap.EmbedInto(timeline, this, SlapAt, 4);
            // 繁中服分支（2026-12-14）：〔FF Logs〕四劍斬後的第一次普攻（見 P2Schedule.FirstAutoAfterSlap）。
            timeline.At(SlapAt + P2Schedule.FirstAutoAfterSlap, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            // 〔自訂〕四劍斬結束後走到鑽石星塵的起始站位。
            timeline.At(DiamondDustAt - 4, () => MoveAll(_diamondDust.EmbedInitialPosition, DiamondDustAt - 1, DiamondDustAt + 13),
                "走到鑽石星塵的起始站位");
            _diamondDust.EmbedInto(timeline, this, DiamondDustAt, 1.5);
            // 繁中服分支：換 T 後 ST 拿著冰巫女（仇恨接續），神聖射線讀條開始時 MT 挑釁拿回，鏡中奇遇才會跟著 MT。
            if (_slap.Handling == QuadrupleSlapHandling.TankSwap)
                timeline.At(TakeBackAt, () => ProvokeBack(Scene.Shiva, MainTankSlot, "換 T 後輪到你挑釁拿回冰巫女。"), "MT 挑釁拿回冰巫女");
            // 〔自訂〕神聖射線結束後走到鏡中奇遇的起始站位。
            timeline.At(MirrorAt - 4, () => MoveAll(_mirror.EmbedInitialPosition, MirrorAt - 0.9, MirrorAt + 5),
                "走到鏡中奇遇的起始站位");
            _mirror.EmbedInto(timeline, this, MirrorAt, 1);
            // 光之失控從鏡中奇遇結束時的分散／分攤位置接著開始，不另外走位。
            _lightRampant.EmbedInto(timeline, this, LightRampantAt, 1.5);
            // 〔九場〕光之失控結束後到絕對零度讀完，冰巫女面向一仇（繁中服分支：不移動）。
            timeline.At(LightRampantAt + 44.6, () => TurnToTank(Scene.Shiva), "冰巫女面向一仇（不移動）");
            // 繁中服分支（2026-12-14）：〔FF Logs〕絕對零度前的兩次普攻與原地跳躍（見 P2Schedule）。
            foreach (var before in P2Schedule.AutosBeforeAbsoluteZero)
                timeline.At(AbsoluteZeroAt - before, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            timeline.At(AbsoluteZeroAt - P2Schedule.InPlaceJumpBeforeAbsoluteZero, () =>
            {
                var heading = Scene.Shiva.Heading;
                ShivaActions.StartJump(Scene.Shiva, Center, heading);
                Scheduler.ScheduleAfter(JumpLandsAfter, () =>
                {
                    if (Scene.Shiva.IsActive)
                        ShivaActions.FinishJump(Scene.Shiva, Center, heading);
                }, "冰巫女原地落地");
            }, "冰巫女原地跳躍");
            _absoluteZero.EmbedInto(timeline, this, AbsoluteZeroAt, 3);
            timeline.At(EndsAt, () =>
            {
                _host.LogSim("P2 完整：永久冰晶階段結束，本輪到此為止。");
                Complete();
            }, "P2 完整結束");
            // 繁中 ACT：首次四劍斬前 6.254 秒。
            timeline.At(P2Schedule.EntranceLineAt, () => Scene.ShowDialogue(Self, 3, UsurperName, Scene.Shiva), "冰巫女出現：竟然企圖擾亂這份寂靜");
            // 4 號由原作者排在鑽石星塵冰光形態交換時（P21钻石星尘.SwapArmor，閃光護甲附加的那一刻），和灰機 wiki 的「發動閃光護甲」一致，這裡不重複。
            return timeline;
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            StopIncomingOnEnd();
            _shivaHealth?.Stop(report: false);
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
    }
}
