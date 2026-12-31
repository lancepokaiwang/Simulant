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
    // 繁中服分支新增（2026-12-12，依使用者要求）：把 P4 的兩個預設依實戰順序串起來，並補上原作者沒有做的段落
    // （開場的賦形＋天光輪迴＋忘卻的此岸、龍詩之後的第一次死亡輪迴＋無盡頓悟、結尾的狂暴讀條）。
    //
    // 時間以希瓦可以選中為 0 秒（cactbot 時間軸 futures_rewritten.txt 的 680.8）。
    //   〔cactbot〕賦形 689.2、天光輪迴 702.9（持續 5.1 秒）、忘卻的此岸 705.4、暗之巫女可選中 706.2、
    //             光與暗的龍詩 714.9、忘卻的此岸 744.4、暗之巫女回場中 745.4、死亡輪迴 750.7、無盡頓悟 760.8、
    //             換位 765.1、時間結晶 776.3、狂暴開始讀條 846.5、狂暴 856.5。
    //   〔BossMod〕（FRUStates.cs、FRUEnums.cs）賦形讀 3 秒；天光輪迴的預兆讀條 2.5 秒，之後在原地連續傷害 10 次；
    //             死亡輪迴讀 4 秒、讀完 0.9 秒後第一次分攤、
    //             之後每 1.1 秒一次共 4 次；無盡頓悟讀 6 秒、讀完 0.9 秒後分攤。
    // 兩個預設的起點由它們自己的時間軸與 cactbot 對照得出：
    //   光與暗的龍詩：雙塔 16.2 秒對應 726.1、真夜舞蹈最遠 27.78 秒對應 737.7 → 29.1
    //   時間結晶：黑暗狂水 22.888 秒對應 789.3、黑暗神聖 27.885 秒對應 794.3 → 85.6
    // 時間結晶那個預設的結尾已經包含第二次死亡輪迴與無盡頓悟，這裡不重複。
    // 2026-12-15 用 9 場公開通關紀錄（FF Logs）的中位數對照（docs/開發說明/08-首領時間軸對照.md 的 P4 段）：
    //   補上冰巫女的 4 次普攻（P4Schedule.ShivaAutoAttacks），冰巫女只在紀錄裡被拉動過的空檔可被拉動（P4Schedule.ShivaMovableWindows），
    //   狂暴開始讀條改成 2 場中位數 165.48（P4Schedule.EnrageCastAt）；時間結晶結尾的死亡輪迴、無盡頓悟在 P42 改（見 P4Schedule）。
    //
    // 〔自訂〕的部分：第一次死亡輪迴時兩位首領的位置（比照時間結晶預設結尾的站法）、
    //         段落之間隊員走位的時機。這些沒有資料來源。
    // 繁中服分支（2026-12-16）：希瓦原本一開場就是龍的型態（原作者 P4 各段的模型），改成白衣出場、賦形後變身（見 DrachenArmorAt）。
    [PhaseSelectionOrder(4.9)]
    internal sealed class P4完整 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        public override PhaseData Phase => Scene.P4;
        public override string Name => "P4 完整";
        public override string Author => "Claude（串接現有預設並補上缺少的段落）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 15);
        public override string Description => "繁中版新增，沒有實戰記錄檔可對照。\n\n" +
            "依實戰順序連續演出：賦形 → 天光輪迴＋忘卻的此岸 → 光與暗的龍詩 → 死亡輪迴＋無盡頓悟 → 時間結晶（含第二次死亡輪迴＋無盡頓悟）→ 狂暴讀條，全長約 3 分鐘。\n" +
            "龍詩與時間結晶的設定可直接在這裡修改，與單一機制及全程同步。開場加速限單一機制。\n\n" +
            "補上的段落：\n" +
            "· 天光輪迴：每個人腳下出現圓圈，之後連續傷害 10 次。從場中看向希瓦，隊伍站右邊的標點、MT 站左邊的標點，圓圈出現後離開。只判定你自己有沒有站在圓圈裡。\n" +
            "· 第一次死亡輪迴：MT、ST 各帶四人分攤 4 次（MT 組在西、ST 組在東）；無盡頓悟：全員在場中分攤。\n" +
            "· 賦形、忘卻的此岸：只有讀條與演出。不計算血量時照實戰紀錄在 165.7 秒打倒兩位首領；勾選依輸出扣血時沒打倒就會讀狂暴（記憶終結＋絕對零度），讀完全員陣亡。\n" +
            "· 無盡頓悟的血量差（只在勾選依輸出扣血時檢查）：讀條結束時兩位首領的血量相差超過 5%，這次分攤就變成致命傷害，被打到的人全部陣亡；開始讀條時差太多，兩位首領之間會出現連線。\n" +
            "· 冰巫女只在紀錄裡被拉動過的三個時段（約 11.6～14.8 秒、22.8～25.3 秒、63.3～64.4 秒）會被你拉動，其他時間不移動；模擬坦克拿一仇時只在第二個時段拖她；暗之巫女不會被拉動。\n\n" +
            "各段的時間取自公開的時間軸；段落之間走位的時機是自訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option(), DamageOption(), FoodOption(), IncomingOption() };

        // ── 編號 ──〔BossMod〕FRUEnums.cs；技能名稱與讀條秒數已和繁中版客戶端的技能表核對（2026-12-12）。
        private const uint Materialization = 40246, AkhRhai = 40237, AkhRhaiHit = 40238;
        private const uint MemorysEndP4 = 40305, AbsoluteZeroP4 = 40245;
        // 繁中服分支（2026-12-15）：聖龍的普攻〔FF Logs〕，只用在首領傷害。
        private const uint WyrmAutoAttack = 40178;

        // ── 時間 ──
        // 〔FF Logs〕2026-12-12 改用一份公開通關紀錄的實測值（以希瓦可選中為 0 秒），和原本由 cactbot／BossMod 推得的值相差 0.2～0.7 秒。
        private const double MaterializationCastAt = 5.23;
        // 繁中服分支（2026-12-16）：〔FF Logs 9 場〕賦形開始讀條後 9.08～9.12 秒（中位數 9.10）冰巫女變身（武器狀態 2273）。
        // 聖龍同時顯示〔推論〕：紀錄只看得到聖龍在約 22.4 秒第一次普攻。原本〔自訂〕19.44 秒顯示聖龍，希瓦從開場就是龍的型態（使用者回報）。
        private const double DrachenArmorAt = MaterializationCastAt + 9.10;
        // 冰巫女的名稱編號（BNpcName），同原作者 P2 鏡中奇遇的喊話。
        private const uint ShivaNameId = 12809;
        // 天光輪迴：19.44 開始讀條，22.02 起每 0.58 秒一次、共 10 次，最後一次 27.24。
        private const double AkhRhaiBaitAt = 19.44;
        private const float AkhRhaiCast = 2.2f;
        // 繁中服分支（2026-12-23）：〔記錄檔〕讀條 2.2 秒，開始讀條後 2.46 秒圓圈的施放者放出 0x9D2D（硬直 3.1 秒），之後才由另外 8 個施放者連續放 0x9D2E。
        // 原本只有讀條、沒有放 0x9D2D，所以地火沒有演出（使用者回報）。
        private const double AkhRhaiEffectAt = AkhRhaiBaitAt + 2.46;
        private const int AkhRhaiHitHelper = 8;
        private const double AkhRhaiFirstHitAt = 22.02;
        private const double AkhRhaiLastHitAt = 27.24;
        private const int AkhRhaiHits = 10;
        private const double FirstEdgeCastAt = 19.44;
        private const double OracleAppearsAt = 25.41;
        // 光與暗的龍詩開始讀條 28.84；龍詩預設的雙塔 16.2 秒對應紀錄的 45.02、真夜舞蹈最遠 27.78 秒對應 56.53，換算都是 28.75～28.84。
        private const double DarklitAt = 28.84;
        private const double SecondEdgeCastAt = 58.26;
        // 繁中服分支（2026-12-15）：與 P4Schedule 的第三段空檔結束共用同一個常數。
        private const double OracleCenterAt = P4Schedule.OracleJumpAt;
        // 死亡輪迴 65.64 開始讀條，70.51 起每 1.07 秒一次分攤共 4 次；無盡頓悟 73.81 開始讀條、80.69 分攤。
        private const double AkhMornCastAt = 65.64;
        private const double AkhMornFirstHitAt = 70.51;
        private const double AkhMornInterval = 1.07;
        private const double MornAfahCastAt = 73.81;
        private const double MornAfahHitAt = 80.69;
        private const double RepositionAt = 84.12;
        // 時間結晶開始讀條 85.37；該預設的點名 10.8 秒對應紀錄的 96.18（換算 85.38）。
        private const double CrystallizeAt = 85.37;
        // 那一場在第二次無盡頓悟之後 165.66 打倒 P4（兩位首領同時無法選中），狂暴沒有讀。
        // 不扣血時單獨練習與整場串接都照這個時間結束；依輸出扣血時沒打倒才讀狂暴。
        private const double DefeatedAt = 165.66;
        // 繁中服分支（2026-12-15）：〔FF Logs〕2 場中位數 165.48（原 165.7，cactbot 時間軸；差 +0.22）。
        // 比 DefeatedAt 早，所以狂暴讀條節點改用 P4Schedule.EnrageCastStarts 判斷要不要讀（不扣血時照舊不讀）。
        private const double EnrageCastAt = P4Schedule.EnrageCastAt;
        private const float EnrageCast = 10;
        private const double EndsAt = EnrageCastAt + EnrageCast + 1;

        private static readonly ActionArea AkhRhaiArea = ActionArea.Circle(4);
        // 天光輪迴的站位見 DarklitData.AkhRhaiStack／AkhRhaiEscape（2026-12-23，使用者指定；原本〔自訂〕全隊集合在希瓦和場中之間）。
        // 繁中服分支（2026-12-19，使用者回報）：原本固定在南側（C 點那一側），希瓦在北側（A 點那一側）出現時隊員仍站南側、打不到首領。
        // 改成跟著希瓦出現的那一側（BeforeMainTimeline 抽的北或南）。
        private bool? _shivaSouth;
        // BeforeMainTimeline 沒執行時（例如重播從後面的段落接續）改看希瓦目前的位置。
        private bool ShivaSouth => _shivaSouth ?? Scene.Shiva.Pos.Y >= Center.Y;
        private SimPosition AkhRhaiStack(int slot) => Spot(Center + DarklitData.AkhRhaiStack(ShivaSouth, slot == 0), slot == 0 ? 0.5f : 0.8f);
        private SimPosition AkhRhaiEscape(int slot) => Spot(Center + DarklitData.AkhRhaiEscape(ShivaSouth, slot == 0), slot == 0 ? 0.5f : 1.5f);

        private P41光与暗的龙诗 _darklit;
        private P42时间结晶 _crystallize;
        private readonly List<Vector2> _puddles = new List<Vector2>();
        // 依輸出扣血：兩位首領都要打倒。四場紀錄都在 165.6 秒左右轉場（首領在 160 秒前後就已經歸零），
        // 所以在這之前打倒仍照 165.66 秒結束；來不及的話在狂暴讀條中打倒就立刻結束，讀完還沒打倒就全滅。
        private BossHealth _shivaHealth, _oracleHealth;
        private bool _ended;
        private double? _endedAt;

        internal override double EmbedDuration => _endedAt ?? (Embedded ? DefeatedAt + 0.5 : EndsAt);
        internal override bool EmbedEndsOnItsOwn => DamageActive;
        // 實戰兩位首領無法選中後約 77 秒才到 P5（FF Logs 兩場：77.1、77.7 秒），中間是過場動畫。
        // 2026-12-13 使用者要求照紀錄留出這段時間（原本〔自訂〕只留 8 秒）；期間播遊戲原生的轉場演出（全程.PlayP4ToP5）。
        internal const double TransitionToP5 = 77.1;
        internal override double EmbedNextPhaseAt => (_endedAt ?? (Embedded ? DefeatedAt : EndsAt)) + TransitionToP5;

        // 串接時一開始只顯示希瓦（暗之巫女、聖龍由本階段之後顯示）。
        protected override IEnumerable<SimActor> TransitionRevealed()
        {
            yield return Scene.Shiva;
        }
        protected override bool IsP4 => true;
        protected override double OpeningLeadIn => 2;
        // 整場串接時不必等實體就定位，首領生成好就開始。
        internal override double EmbedLeadIn => 0;

        // 輔助施法者的數量取各段中最多的（時間結晶），各段共用同一批；天光輪迴用前 16 個（圓圈 8 個、連續傷害 8 個）。
        public P4完整() : base(Math.Max(P42时间结晶.EmbedHelperCount, 16), 9707)
        {
        }

        // 繁中服分支（2026-12-16）：希瓦白衣出場，DrachenArmorAt 才變成龍的型態。
        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareDarklit(ready, parked: true, armored: false);

        // ── 繁中服分支（重播跳轉）：重播可以從本階段的段落接續，一路播到紀錄結束 ──
        internal override bool SupportsReplayStartAtSegment => true;

        /// <summary>
        /// 起點之前的節點不執行時，補上它們留下的狀態（稽核見 docs/開發說明/06-重播-播放.md「從段落接續：各預設的處理」）。
        /// 可否選中、位置、仇恨由重播照紀錄還原；這裡補希瓦的坦克目標與跟隨方式（P4Schedule.ShivaMovableWindows）、
        /// 聖龍與暗之巫女的顯示，以及依輸出扣血的開始。
        /// </summary>
        private protected override void PrepareReplaySeek(SimReplay.ReplaySegment start)
        {
            var cut = SeekCut;
            ScheduleAtOrNow(cut, () =>
            {
                Scene.SetTankTarget(Scene.Shiva);
                var changes = new List<(double, BossFollow)> { (0, BossFollow.Turn), (BossesRepositionAt, BossFollow.Hold) };
                foreach (var window in P4Schedule.ShivaMovableWindows)
                {
                    changes.Add((window.Start, P4Schedule.NpcPulls(window.Start) ? BossFollow.FollowNpc : BossFollow.Follow));
                    changes.Add((window.End, window.HoldAfter || P4Schedule.Transforming(window.End, DrachenArmorAt) ? BossFollow.Hold : BossFollow.Turn));
                    if (window.Start < DrachenArmorAt)
                    {
                        changes.Add((DrachenArmorAt, BossFollow.Hold));
                        changes.Add((P4Schedule.TransformEndsAt, BossFollow.Turn));
                    }
                }
                changes.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                ApplyFollow(Scene.Shiva, SimReplay.ReplaySeek.StateAt(cut, BossFollow.Hold, changes));
                if (cut > DrachenArmorAt)
                {
                    Scene.ArmorShiva(animate: false);
                    Scene.Wyrm.ActorSetPos(Scene.Shiva.Pos3D, Scene.Shiva.Heading);
                    Scene.Wyrm.EnableDraw();
                }
                if (cut > OracleAppearsAt)
                    Scene.Oracle.EnableDraw();
                if (!DamageActive)
                    return;
                if (_shivaHealth == null)
                {
                    _shivaHealth = new BossHealth(this, "希瓦", Scene.Shiva, FruDamageData.P4Usurper, onZero: OnBossZero);
                    _shivaHealth.Start();
                }
                if (cut > OracleAppearsAt && _oracleHealth == null)
                {
                    _oracleHealth = new BossHealth(this, "暗之巫女", Scene.Oracle, FruDamageData.P4Oracle, onZero: OnBossZero);
                    _oracleHealth.Start();
                }
            }, "重播接續：還原首領的狀態");
        }

        // 繁中服分支（2026-12-15）：首領傷害（實驗性）。勾選時假隊友的職業與血量上限固定成參考那一場的紀錄；沒勾選時回傳 null，行為不變。
        // 用 IncomingActive（由最上層決定）：全程串接時子段落的 IncomingMode 可能沒設，不能憑它改隊員職業與血量。〔自訂〕
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingActive
            ? FruDamageData.SlotJob.Select(job => AutoRole.Fixed((Job)job)).ToArray()
            : null;

        protected override IReadOnlyList<uint> PartyMaxHp => IncomingActive
            ? FruIncomingData.MaxHp.Select(hp => (uint)hp).ToArray()
            : null;

        // 繁中服分支（2026-12-15）：首領傷害的兩個首領。本預設的 Boss 是暗之巫女（Scene.PrepareDarklit 交出暗之巫女），
        // 但 P4 資料的首領（計畫的 Target −1、首領方減傷）是冰巫女 17833，第二個首領（Target −2）是暗之巫女 17835〔FF Logs〕。
        // 單獨練習與全程串接都由本預設呼叫 StartIncoming(4)，所以本預設就是這個階段的 PhasePreset；
        // 串接的 P4-1、P4-2 和本預設共用同一個 Scene，Scene.Shiva／Scene.Oracle 是同一組實體（P4-2 串接時不另外生成首領）。
        protected override SimActor IncomingBoss => Scene.Shiva;
        protected override SimActor IncomingSecondBoss => Scene.Oracle;

        // 繁中服分支：希瓦、暗之巫女、聖龍停在場外。BeforeMainTimeline 本來就會把希瓦、聖龍移到出場位置，
        // 暗之巫女在「暗之巫女出現」時移位；希瓦到 0 秒才可選中（原本單獨練習時一生成就可選中，開場前假隊友會先打）。
        protected override bool ParksBosses => true;

        protected override void PrepareExercise()
        {
            // 每一輪重新抽希瓦出現的那一側（BeforeMainTimeline）。
            _shivaSouth = null;
            _darklit = new P41光与暗的龙诗();
            // 全程設定攻略方式時照它（FruStrategy），取代各段存下的打法。
            var strategy = RunStrategy;
            _darklit.EmbedWithSavedOptions(this, strategy == null ? (Action)null : () =>
            {
                _darklit.Solution = strategy.Darklit;
                _darklit.HourglassSwap = strategy.HourglassSwap;
                _darklit.SquareSwap = strategy.SquareSwap;
                _darklit.TankBait = strategy.DarklitTankBait;
                _darklit.WaterSwap = strategy.DarklitWaterSwap;
            });
            _darklit.FastOpening = false;
            _crystallize = new P42时间结晶();
            _crystallize.Embed(this, strategy == null ? (Action)null : () =>
            {
                _crystallize.Solution = strategy.Crystal;
                _crystallize.RedPriority = strategy.RedPriority;
                _crystallize.SelfMark = strategy.SelfMark;
                _crystallize.AkhMornGroups = strategy.AkhMornGroups;
            });
        }

        // 〔自訂〕P3 結束後全隊在場中。
        // 繁中服分支（2026-12-19）：原本在場中偏南（天光輪迴的集合點）。起始站位在希瓦出現之前就要決定
        // （單獨練習擺放隊員、全程轉場走位都在 BeforeMainTimeline 之前），所以改站場中，希瓦出現後才走到她那一側集合。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center, 2);

        protected override void PrepareAdditionalActors(Action ready)
            => _darklit.EmbedActors(this, () => _crystallize.EmbedActors(ready));

        // ── 首領的位置與面向〔九場〕（九場 FF Logs 公開通關紀錄）──
        // 希瓦在北或南 10 米出現（九場裡北四場、南五場）、面朝場中，可選中後面向一仇；
        // 繁中服分支（2026-12-15）：原本可選中後就跟隨一仇，改成只在 P4Schedule.ShivaMovableWindows 的空檔可被拉動（9 場紀錄裡只有這些時段被拉動過）。
        // 暗之巫女約 25.4 秒在東 3.5 米出現；27.65 秒希瓦瞬移回場中、暗之巫女到南 5 米，準備光與暗的龍詩，之後由各段自己處理。
        // 死亡輪迴時兩位首領在東西各 3.5 米（九場相同）。
        private const double BossesRepositionAt = 27.65;
        private static readonly Vector2 OracleAppearsOffset = new Vector2(3.5f, 0);

        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事；越早越好，之前加上的護盾不會進帳本。
            // 〔FF Logs〕P4 資料的零點＝冰巫女可以選中＝賦形（0x9D36）開始讀條 − 5.23 秒，和本預設時間軸的零點相同（MaterializationCastAt 5.23，
            // 0 秒的節點讓冰巫女可以選中）。資料的第一次出招在 24.42 秒（忘卻的此岸），BeforeMainTimeline 在 Origin 的時間軸節點之前執行。
            StartIncoming(4);
            // 暗之巫女在天光輪迴途中才出現；聖龍在「聖龍護甲」時才顯示。
            Scene.Oracle.SetTargetable(false);
            Scene.Oracle.Entity.DisableDraw();
            Scene.Wyrm.Entity.DisableDraw();
            HoldBoss(Scene.Shiva);
            HoldBoss(Scene.Oracle);
            var south = Random.Next(2) == 0;
            _shivaSouth = south;
            var start = Center + new Vector2(0, south ? 10 : -10);
            var heading = south ? (float)Math.PI : 0f;
            Scene.Shiva.ActorSetPos(new Vector3(start, 0), heading);
            Scene.Wyrm.ActorSetPos(new Vector3(start, 0), heading);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(AkhRhaiStack, 5, AkhRhaiBaitAt + 0.1), "隊伍與 MT 分站希瓦兩側的標點，準備引導天光輪迴");
            // 繁中服分支（2026-12-15，讀條後的停頓）：〔FF Logs 9 場〕讀條列 2.7 秒（原本 3 秒），0.28 秒後本人出招（原本沒有）。
            timeline.At(MaterializationCastAt, () => CastFromWithSelfEffect(Scene.Shiva, (ActionId)Materialization, 2.7f), "賦形讀條");
            timeline.At(0, () =>
            {
                // 〔FF Logs 兩場〕希瓦在 P4 開始時（賦形讀條前約 5.2 秒）可以選中。
                Scene.Shiva.SetTargetable(true);
                Scene.SetTankTarget(Scene.Shiva);
                // 繁中服分支（2026-12-15）：原本 FollowTank；〔FF Logs〕9 場只在空檔裡被拉動過（見 P4Schedule.ShivaMovableWindows），其他時間只面向一仇。
                TurnToTank(Scene.Shiva);
            }, "希瓦可選中，面向一仇");
            // 臺詞「來吧！聖龍！」（副本控制器臺詞 5 號，繁中客戶端 InstanceContentTextData 41805）。
            // 〔記錄檔〕和變身同一刻（14.35 秒）。原本〔推算〕早 3 秒。
            timeline.At(DrachenArmorAt, () => Scene.ShowDialogue(Self, 5, ShivaNameId), "希瓦的臺詞：來吧！聖龍！");
            timeline.At(DrachenArmorAt, () =>
            {
                // 變身動畫播完之前不跟隨、不轉向（見 P4Schedule.TransformEndsAt）。
                HoldBoss(Scene.Shiva);
                Scene.ArmorShiva();
                Scene.Wyrm.ActorSetPos(Scene.Shiva.Pos3D, Scene.Shiva.Heading);
                Scene.Wyrm.EnableDraw();
            }, "聖龍護甲：希瓦變成龍的型態、聖龍出現");
            timeline.At(P4Schedule.TransformEndsAt, () => TurnToTank(Scene.Shiva), "變身動畫結束，希瓦面向一仇");
            timeline.At(AkhRhaiBaitAt, BaitAkhRhai, "天光輪迴：每人腳下出現圓圈");
            timeline.At(AkhRhaiEffectAt, ShowAkhRhai, "天光輪迴：地火演出");
            for (var i = 0; i < AkhRhaiHits; i++)
                timeline.At(AkhRhaiFirstHitAt + i * (AkhRhaiLastHitAt - AkhRhaiFirstHitAt) / (AkhRhaiHits - 1), HitAkhRhai, "天光輪迴連續傷害");
            timeline.At(FirstEdgeCastAt, CastEdge, "忘卻的此岸讀條");
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕忘卻的此岸 40174（水晶的讀條，全體；不吃首領方的減傷）。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(FirstEdgeCastAt + P4Schedule.EdgeHitDelay, EdgeHit, "忘卻的此岸結算");
            timeline.At(OracleAppearsAt, () =>
            {
                Scene.Oracle.ActorSetPos(new Vector3(Center + OracleAppearsOffset, 0), 0.77f);
                Scene.Oracle.EnableDraw();
                // 繁中服分支（2026-12-15，轉場演出）：出場播 7747（warp_end）〔推論〕。
                Play(Scene.Oracle, TransitionData.AppearTimeline);
                Scene.Oracle.SetTargetable(true);
            }, "暗之巫女出現");
            timeline.At(BossesRepositionAt, () =>
            {
                HoldBoss(Scene.Shiva);
                JumpShiva(Center, (float)Math.PI);
                JumpBoss(Scene.Oracle, (uint)ActionId.跳跃_暗, Center + new Vector2(0, 5), 0);
            }, "希瓦回到場中、暗之巫女到南側，準備光與暗的龍詩");
            _darklit.EmbedInto(timeline, this, DarklitAt, 0.5);

            timeline.At(SecondEdgeCastAt, CastEdge, "忘卻的此岸讀條");
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(SecondEdgeCastAt + P4Schedule.EdgeHitDelay, EdgeHit, "忘卻的此岸結算");
            timeline.At(OracleCenterAt, () =>
            {
                // 兩位首領的位置比照時間結晶預設結尾的死亡輪迴；九場紀錄都是東西各 3.5 米，相同。
                // 繁中服分支（2026-12-13）：原本只是移動過去（看起來像走回去），改成跳躍。
                // 〔FF Logs 三場〕死亡輪迴讀條前 1.25～1.35 秒，希瓦放 0x9CEF（跳躍_光）、暗之巫女放 0x9CB5（跳躍_暗），
                // 同原作者時間結晶預設結尾第二次死亡輪迴前的 AddJump。
                JumpShiva(Center + new Vector2(-3.54f, 0), 0);
                JumpBoss(Scene.Oracle, (uint)ActionId.跳跃_暗, Center + new Vector2(3.54f, 0), 0);
                // 繁中服分支（2026-12-13）：分組照時間結晶的「死亡輪迴（四連）分組」選項（4＋4 或 1＋7）。
                MoveAll(slot => _crystallize.AkhMornFor(slot, 1), AkhMornFirstHitAt - 1.2, MornAfahCastAt);
            }, "首領回到場中，死亡輪迴分組站位");
            timeline.At(AkhMornCastAt, () =>
            {
                Scene.Shiva.Cast(ActionId.死亡轮回_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.死亡轮回_暗读条, target: Scene.ST);
            }, "死亡輪迴雙讀條");
            for (var hit = 0; hit < 4; hit++)
            {
                var number = hit + 1;
                timeline.At(AkhMornFirstHitAt + hit * AkhMornInterval, () => ResolveAkhMorn(number), $"死亡輪迴第 {number} 次分攤");
            }
            timeline.At(MornAfahCastAt, () =>
            {
                Scene.Shiva.Cast(ActionId.无尽顿悟_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.无尽顿悟_暗读条, target: Scene.MT);
                MoveAll(_ => P42时间结晶.MornAfah, MornAfahHitAt - 1.5, MornAfahHitAt + 0.3);
            }, "無盡頓悟雙讀條與八人集合");
            timeline.At(MornAfahHitAt, ResolveMornAfah, "無盡頓悟八人分攤");
            timeline.At(MornAfahHitAt + 0.5, () => MoveAll(_ => Spot(Center, 5), RepositionAt, CrystallizeAt + 10),
                "走到時間結晶的起始站位");
            timeline.At(RepositionAt, () =>
            {
                // 時間結晶預設開場的位置：希瓦與聖龍在南側面朝南，暗之巫女在場中面朝北。
                // 繁中服分支（2026-12-13）：原本只是移動過去，改成跳躍。
                // 〔FF Logs 三場〕無盡頓悟分攤後約 3.4 秒（死亡輪迴讀條後 18.44 秒），兩位首領同時放 0x9CEF、0x9CB5。
                JumpShiva(Center + new Vector2(0, 5), 0);
                JumpBoss(Scene.Oracle, (uint)ActionId.跳跃_暗, Center, πf);
            }, "首領換位");
            _crystallize.MornAfahTarget = MornAfahTarget;
            _crystallize.EmbedInto(timeline, this, CrystallizeAt);
            // 繁中服分支（2026-12-26）：第二次無盡頓悟的分攤由時間結晶演出，這裡只補血量差的檢查；排在嵌入之後，同一刻先演出再判定。
            AddMornAfahHpCheck(timeline, MornAfahCastAt);
            AddMornAfahHpCheck(timeline, CrystallizeAt + P4Schedule.CrystalMornAfahCastAt);
            timeline.At(CrystallizeAt + P4Schedule.CrystalMornAfahCastAt + P4Schedule.MornAfahHitDelay + 0.05, () =>
            {
                if (_mornAfahLethal)
                    KillByMornAfah(playEffect: false);
            }, "第二次無盡頓悟：血量差結算");
            // 繁中服分支（2026-12-15）：第四次忘卻的此岸（原本兩個預設都沒有，見 P4Schedule.FourthEdgeCastAt）。
            // 讀條與結算都只在勾選首領傷害時出現：沒勾選時行為和原本相同（控制者裁定；08 的時間軸對照不含忘卻的此岸）。
            // 繁中服分支（2026-12-15）：節點只在勾選時才排（選項在建立時間軸前就定了），沒勾選時日誌不多出這些節點。
            if (IncomingActive)
            {
                timeline.At(P4Schedule.FourthEdgeCastAt, CastEdge, "忘卻的此岸讀條（第四次，只在首領傷害）");
                timeline.At(P4Schedule.FourthEdgeCastAt + P4Schedule.EdgeHitDelay, EdgeHit, "忘卻的此岸結算（第四次）");
            }

            // 繁中服分支（2026-12-15）：冰巫女只在紀錄裡真的被拉動過的空檔可被拉動（見 P4Schedule.ShivaMovableWindows，場數 4、2、4 場）。
            // 同一時刻的節點依加入順序執行（SimTimeline），所以空檔節點排在兩段嵌入與本預設其他節點之後：
            // 第三段的結束（64.39）和「首領回到場中」的跳躍同一刻，一定在跳躍之後才改回不跟隨。
            // P4-1（P41光与暗的龙诗，28.84～61.84）與 P4-2（P42时间结晶）都不改首領的跟隨方式（沒有 FollowTank／TurnToTank／HoldBoss／
            // FollowTopEnmity），所以 27.65 的 HoldBoss 一直維持到第三段開始（63.25，P4-1 已結束）。
            // 前兩段結束回到只面向一仇；第三段在 HoldBoss 期間，結束回到不跟隨，因為之後的時間結晶用 FaceNetwork 指定冰巫女的面向。
            foreach (var time in P4Schedule.WyrmFollowTimes(DrachenArmorAt))
                timeline.At(time, FollowShivaWithWyrm, "聖龍跟隨冰巫女");
            foreach (var window in P4Schedule.ShivaMovableWindows)
            {
                // 第一段的結束在變身動畫中，不恢復轉向，等動畫結束的節點。
                var holdAfter = window.HoldAfter || P4Schedule.Transforming(window.End, DrachenArmorAt);
                // 繁中服分支（2026-12-23）：NpcPulls 的空檔模擬坦克也拉得動，並記下首領從哪裡移到哪裡。
                var npcPulls = P4Schedule.NpcPulls(window.Start);
                timeline.At(window.Start, () =>
                {
                    if (npcPulls)
                        LogDrag("P4", true, Scene.Shiva);
                    FollowTank(Scene.Shiva, npcPulls);
                }, "空檔：冰巫女可被拉動");
                timeline.At(window.End, () =>
                {
                    if (holdAfter)
                        HoldBoss(Scene.Shiva);
                    else
                        TurnToTank(Scene.Shiva);
                    if (npcPulls)
                        LogDrag("P4", false, Scene.Shiva);
                }, holdAfter ? "空檔結束：冰巫女不跟隨" : "空檔結束：冰巫女只面向一仇");
            }
            // 繁中服分支（2026-12-15）：〔FF Logs〕9 場紀錄的冰巫女普攻（原本沒有）。都不在 P4-1、P4-2 的範圍裡。
            foreach (var time in P4Schedule.ShivaAutoAttacks)
                timeline.At(time, ShivaAutoAttack, "冰巫女普攻");

            if (DamageActive)
            {
                timeline.At(0, () =>
                {
                    _shivaHealth = new BossHealth(this, "希瓦", Scene.Shiva, FruDamageData.P4Usurper, onZero: OnBossZero);
                    _shivaHealth.Start();
                }, "依輸出扣血：希瓦");
                timeline.At(OracleAppearsAt, () =>
                {
                    _oracleHealth = new BossHealth(this, "暗之巫女", Scene.Oracle, FruDamageData.P4Oracle, onZero: OnBossZero);
                    _oracleHealth.Start();
                }, "依輸出扣血：暗之巫女");
            }
            timeline.At(DefeatedAt, () =>
            {
                // 不扣血時照紀錄在這裡打倒 P4（單獨練習與整場串接都一樣）；依輸出扣血時要兩位首領都已歸零。
                if (!DamageActive || BothZeroed)
                    EndP4();
            }, "打倒 P4");
            timeline.At(EnrageCastAt, () =>
            {
                // 繁中服分支（2026-12-15）：狂暴讀條提前到 165.48（早於打倒的 165.66），原本只看 _ended。
                // 不扣血時不讀（165.66 照紀錄打倒，和原本相同）；依輸出扣血時兩位首領都已歸零也不讀（165.66 轉場）。
                if (!EnrageCastStarts)
                    return;
                CastFrom(Scene.Oracle, (ActionId)MemorysEndP4, EnrageCast);
                CastFrom(Scene.Shiva, (ActionId)AbsoluteZeroP4, EnrageCast);
            }, "狂暴讀條（記憶終結＋絕對零度）");
            timeline.At(EnrageCastAt + EnrageCast, () =>
            {
                if (_ended)
                    return;
                Scene.Oracle.StopCasting();
                Scene.Shiva.StopCasting();
                Scene.Oracle.ExecuteActionEffect(MemorysEndP4, Scene.Oracle, null, AliveParty, 8, 0.8f);
                _shivaHealth?.Stop(report: true);
                _oracleHealth?.Stop(report: true);
                EnrageWipe("狂暴", FormattableString.Invariant(
                    $"狂暴讀完時首領還沒打倒（希瓦 {_shivaHealth?.Percent ?? 100:0.0}%、暗之巫女 {_oracleHealth?.Percent ?? 100:0.0}%），"));
            }, "狂暴結算");
            timeline.At(EndsAt, () =>
            {
                if (_ended)
                    return;
                Scene.Oracle.SetTargetable(false);
                Scene.Shiva.SetTargetable(false);
                Scene.SetCombatTarget(null);
                Complete();
            }, "兩位首領無法選中，P4 完整結束");
            // 臺詞：灰機 wiki〈絕 光暗未來殲滅戰〉的副本台詞（2026-12-13）。誰說、在哪個機制說取自 wiki；
            // 28 號 wiki 沒寫觸發條件，秒數是〔推論〕。
            // 5 號（聖龍護甲）另外排；53 號「光與暗的力量匯聚於此」（語音 8205529）原作者已放在時間結晶結尾的死亡輪迴，這裡不重複。
            // 31、32 號是伊甸守衛發動失樂園時說的（記憶或未來的碎片被破壞的失敗演出），模擬器沒有這段，不播。
            InferredLine(timeline, 0.5, 28, UsurperName, "P4 開場：她還沒有真正甦醒");
            InferredLine(timeline, MaterializationCastAt, 29, UsurperName, "賦形讀條：我將消除所有多餘的記憶");
            // 6～9、14、15 號的時機改照原作者的回放（上游 bf607e0），排在 P41、P42 的時間軸裡，這裡不重複。
            // 繁中服分支（2026-12-15）：和狂暴讀條用同一個條件（原本 !_ended；狂暴提前到打倒之前，見 EnrageCastAt）。
            InferredLine(timeline, EnrageCastAt, 30, UsurperName, "碎片被破壞（狂暴）：一同回歸黑暗吧", () => EnrageCastStarts);
            return timeline;
        }

        private bool BothZeroed => _shivaHealth != null && _oracleHealth != null && _shivaHealth.Zeroed && _oracleHealth.Zeroed;
        private bool EnrageCastStarts => P4Schedule.EnrageCastStarts(_ended, DamageActive, BothZeroed);

        /// <summary>
        /// 冰巫女普攻當下的一仇（繁中服分支，2026-12-15）。本預設的 Boss 是暗之巫女，所以不用 AttackTopEnmity；
        /// 做法同 AttackTopEnmity（每次執行時看當下一仇，中途挑釁立即生效）。
        /// </summary>
        private void ShivaAutoAttack()
        {
            var target = Scene.Shiva.GetPartyEnmityOrder().FirstOrDefault();
            if (target == null)
                return;
            Scene.Shiva.ExecuteAutoAttack(ActionId.AA_P4, target, 0.1f);
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕冰巫女普攻 40177。
            IncomingHit(ActionId.AA_P4, new[] { target }, Scene.Shiva);
            if (!IncomingActive)
                return;
            // 〔FF Logs〕聖龍（17834）和冰巫女同時普攻（40178），9 場 35 次都打另一位坦克（36 下都是坦克）。
            // 只有首領傷害（不扣首領方的減傷，資料 IgnoresBossMitigation）；聖龍沒有普攻的演出，沒勾選時照舊不打。〔推論：另一位坦克＝冰巫女一仇以外、活著的坦克〕
            var other = Enumerable.Range(0, Math.Min(2, Scene.Party.Count)).Select(slot => Scene.Party[slot])
                .FirstOrDefault(tank => !ReferenceEquals(tank, target) && tank.IsActive && tank.Entity.Hp != 0);
            if (other != null)
                IncomingHit(WyrmAutoAttack, "普攻（P4 巨龍）", new[] { other });
        }

        /// <summary>忘卻的此岸的結算：首領傷害（繁中服分支，2026-12-15；沒勾選時不做事）。不吃首領方的減傷，不傳來源。</summary>
        private void EdgeHit() => IncomingHit(ActionId.忘却的此岸, AliveParty);

        private void OnBossZero()
        {
            // 在 165.66 秒之前打倒的話等到那時才轉場（同紀錄）；狂暴讀條中打倒的話立刻結束。
            if (BothZeroed && Now >= DefeatedAt)
                EndP4();
        }

        private void EndP4()
        {
            if (_ended)
                return;
            _ended = true;
            _endedAt = Now;
            _shivaHealth?.Stop(report: true);
            _oracleHealth?.Stop(report: true);
            Scene.Oracle.StopCasting();
            Scene.Shiva.StopCasting();
            Scene.Oracle.SetTargetable(false);
            Scene.Shiva.SetTargetable(false);
            Scene.SetCombatTarget(null);
            DamageMessage(FormattableString.Invariant($"P4 完整：在 {Now:0.0} 秒打倒暗之巫女與希瓦（提早打倒的紀錄都在 165.7 秒左右轉場；扣血資料那一場在狂暴讀條中 168.6 秒打倒）。"), echo: true);
            HideP4Bosses();
            if (Embedded)
                NotifyEmbedFinished();
            else
            {
                Complete();
                Scheduler.ScheduleAfter(2.5, () => FinishTimeline?.Invoke(), "回收 P4 完整的模擬實體");
            }
        }

        /// <summary>聖龍只跟隨冰巫女的實際位移，不自行追坦克。</summary>
        private void FollowShivaWithWyrm()
        {
            if (!Scene.Shiva.IsActive || !Scene.Wyrm.IsActive)
                return;
            var target = Scene.Shiva.Pos3D;
            if (Vector3.DistanceSquared(Scene.Wyrm.Pos3D, target) > 0.05f * 0.05f)
                Scene.Wyrm.ActorMove(target, Scene.Shiva.Heading, 90);
        }

        /// <summary>希瓦用跳躍_光跳到指定位置，聖龍比希瓦晚約 0.28 秒落地（同原作者時間結晶的跳躍）。</summary>
        private void JumpShiva(Vector2 position, float heading)
            => JumpBoss(Scene.Shiva, (uint)ActionId.跳跃_光, position, heading,
                () => Scheduler.ScheduleAfter(0.28, () => Scene.Wyrm.ActorMove(new Vector3(position, 0), heading, 60), "聖龍跟隨落點"));

        private void CastEdge()
        {
            if (Scene.Crystal != null && Scene.Crystal.Actor.IsActive)
                Scene.Crystal.Actor.Cast(ActionId.忘却的此岸);
        }

        // ── 天光輪迴 ──

        private void BaitAkhRhai()
        {
            _puddles.Clear();
            var index = 0;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var position = Scene.Party[slot].Pos;
                _puddles.Add(position);
                CastFrom(Scene.PlaceHelper(index++, position), (ActionId)AkhRhai, AkhRhaiCast, ground: position);
            }
            // 圓圈出現後離開。
            MoveAll(AkhRhaiEscape, AkhRhaiFirstHitAt - 0.3, DarklitAt);
        }

        /// <summary>讀條後的地火演出（繁中服分支，2026-12-23）：由讀條的施放者在原地放出 0x9D2D。</summary>
        private void ShowAkhRhai()
        {
            for (var i = 0; i < _puddles.Count; i++)
                Scene.GroundEffect(i, (ActionId)AkhRhai, _puddles[i], duration: 3.1f);
        }

        private void HitAkhRhai()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < _puddles.Count; i++)
                // 用另外 8 個施放者（同記錄檔），才不會中斷 0x9D2D 的演出。
                Scene.GroundEffect(AkhRhaiHitHelper + i, (ActionId)AkhRhaiHit, _puddles[i], snapshot.InArea(AkhRhaiArea, _puddles[i]).Select(member => member.Actor), 0.6f);

            // 每一下都算：第一下易傷＋傷害降低，0.58 秒後的下一下還在圈裡就陣亡（易傷 1.956 秒）。
            var hitSlots = _puddles.SelectMany(puddle => snapshot.InArea(AkhRhaiArea, puddle).Select(member => member.Slot)).Distinct().ToArray();
            foreach (var slot in hitSlots)
                PunishHit(slot, "天光輪迴", "站在圓圈裡（圓圈出現後要離開，傷害會連續 10 次）。", Scene.Shiva);
        }

        // ── 死亡輪迴與無盡頓悟 ──

        private void ResolveAkhMorn(int number)
        {
            var mechanics = new List<AreaCheck>();
            for (var tank = 0; tank < 2; tank++)
            {
                if (!IsAlive(tank))
                    continue;
                // 繁中服分支（2026-12-13）：1＋7（攻略 PDF ぬけまる P4）時這是第一次死亡輪迴，MT 單吃希瓦，ST 帶其餘六人接暗之巫女。
                var oneSeven = _crystallize.AkhMornGroups == AkhMornSplit.OneSeven;
                var group = Enumerable.Range(0, 8).Where(slot => AkhMornData.Side(slot, oneSeven, 1) == tank && IsAlive(slot)).ToArray();
                var label = oneSeven ? (tank == 0 ? "MT 單吃" : "ST 與其餘六人") : tank == 0 ? "MT 組" : "ST 組";
                // 繁中服分支（2026-12-15）：首領傷害的出招首領：光（40248）是冰巫女、暗（40303）是暗之巫女〔FF Logs〕（各自讀身上的雪仇等）。
                mechanics.Add(Stack($"死亡輪迴第 {number} 次（{label}）", tank, group.Length, group,
                    tank == 0 ? ActionId.死亡轮回_光结算 : ActionId.死亡轮回_暗结算, tank == 0 ? Scene.Shiva : Scene.Oracle));
            }
            if (mechanics.Count != 0)
                Scene.Run(mechanics);
        }

        /// <summary>無盡頓悟打希瓦的一仇〔攻略、BossMod〕（繁中服分支，2026-12-26；原本固定打 MT）。沒有存活的人時傳回 0。</summary>
        private int MornAfahTarget()
        {
            var top = Scene.Shiva.GetPartyEnmityOrder().FirstOrDefault(actor => actor.IsActive && actor.Entity.Hp != 0);
            return Enumerable.Range(0, Scene.Party.Count).Where(slot => top == null ? IsAlive(slot) : ReferenceEquals(Scene.Party[slot], top))
                .DefaultIfEmpty(0).First();
        }

        private bool _mornAfahLethal;
        private double _mornAfahShiva, _mornAfahOracle;

        /// <summary>
        /// 無盡頓悟的血量差檢查（繁中服分支，2026-12-26，使用者要求；門檻與依據見 P4Schedule）。
        /// 只在依輸出扣血時有意義：不扣血時血量照紀錄播放。改版前錄的重播沒有這個檢查。
        /// </summary>
        private void AddMornAfahHpCheck(SimTimeline timeline, double castAt)
        {
            if (!DamageActive)
                return;
            timeline.At(castAt + P4Schedule.MornAfahTetherDelay, () =>
            {
                _mornAfahLethal = false;
                if (!ReadMornAfahHp())
                    return;
                var tether = P4Schedule.MornAfahTether(_mornAfahShiva, _mornAfahOracle);
                if (tether == 0)
                    return;
                Scene.Shiva.TetherTo(Scene.Oracle, tether);
                DamageMessage($"【無盡頓悟】{MornAfahGap()}，讀條結束前要壓到 {P4Schedule.MornAfahHpLimit:0}% 以內。", echo: true);
            }, "無盡頓悟：血量差連線");
            timeline.At(castAt + P4Schedule.MornAfahJudgeDelay,
                () => _mornAfahLethal = ReadMornAfahHp() && P4Schedule.MornAfahFails(_mornAfahShiva, _mornAfahOracle),
                "無盡頓悟：讀條結束，檢查血量差");
            // 〔推論〕連線何時消失沒有紀錄，取分攤之後。
            timeline.At(castAt + P4Schedule.MornAfahHitDelay + 0.5, () =>
            {
                if (Scene.Shiva.IsActive)
                    Scene.Shiva.CancelTether();
            }, "無盡頓悟：連線消失");
        }

        private bool ReadMornAfahHp()
        {
            if (!Scene.EntityManager.PlayerBehavior.MornAfahHpCheck || _shivaHealth == null || _oracleHealth == null || !_shivaHealth.Running || !_oracleHealth.Running)
                return false;
            _mornAfahShiva = _shivaHealth.Percent;
            _mornAfahOracle = _oracleHealth.Percent;
            return true;
        }

        private string MornAfahGap() => FormattableString.Invariant(
            $"希瓦 {_mornAfahShiva:0.0}%、暗之巫女 {_mornAfahOracle:0.0}%，相差 {Math.Abs(_mornAfahShiva - _mornAfahOracle):0.0}%");

        /// <summary>
        /// 血量差太多的無盡頓悟：範圍內的人全部陣亡，無敵也擋不住〔攻略〕。〔記錄檔〕兩次都是 9999999 傷害。
        /// 只打範圍內的人，所以一仇的坦克離開人群單吃，其他人可以活下來〔攻略〕。
        /// </summary>
        private void KillByMornAfah(bool playEffect)
        {
            _mornAfahLethal = false;
            var target = MornAfahTarget();
            if (!IsAlive(target))
                return;
            const string mechanic = "無盡頓悟";
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hit = snapshot.InArea(ActionArea.FromAction(ActionId.无尽顿悟_光结算), snapshot.Get(target).Position)
                .Where(member => IsAlive(member.Slot)).ToArray();
            if (playEffect)
                Scene.TargetEffect(ActionId.无尽顿悟_光结算, target, hit.Select(member => member.Actor));
            var slots = hit.Select(member => member.Slot).ToArray();
            var reason = $"{MornAfahGap()}，超過 {P4Schedule.MornAfahHpLimit:0}%，分攤變成致命傷害。";
            Report(MechanicError.Rule(mechanic, slots, reason));
            // 關閉「失誤致死」時照原作者的行為：致命失誤直接中斷模擬。
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanic, reason, alreadyReported: true);
            Kill(slots);
        }

        private void ResolveMornAfah()
        {
            if (_mornAfahLethal)
            {
                KillByMornAfah(playEffect: true);
                return;
            }
            var alive = Enumerable.Range(0, 8).Where(IsAlive).ToArray();
            var target = MornAfahTarget();
            if (alive.Length != 0)
                // 繁中服分支（2026-12-15）：首領傷害的出招首領是冰巫女〔FF Logs〕。
                Scene.Run(Stack("無盡頓悟", target, alive.Length, alive, ActionId.无尽顿悟_光结算, Scene.Shiva));
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            StopIncomingOnEnd();
            _shivaHealth?.Stop(report: false);
            _oracleHealth?.Stop(report: false);
            try
            {
                try
                {
                    _darklit?.EmbedStop();
                }
                catch (Exception)
                {
                    // 某一段的收尾失敗不影響其他段。
                }
                try
                {
                    _crystallize?.EmbedStop();
                }
                catch (Exception)
                {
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
