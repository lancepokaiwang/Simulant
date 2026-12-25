using Simulant.Content.U5a.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.SimReplay;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P1 完整：有生命活水到限制器減檔（正義飛踢為止）。繁中服分支新增，2026-12-16。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔：時間照第 6 次開怪（完整的一場），站位是第 1、2、3、4、6、7 次的規範化平均
    /// （規則與數值在 Data/TeaP1Data.cs，有單元測試）。零點＝開怪；96.78 秒（正義飛踢，P2 的零點）結束。
    /// 機制的判定照 CLAUDE.md「重現副本的規則」，例外與推論都在各處註解寫明。
    /// </summary>
    [PhaseSelectionOrder(1.0)]
    internal class TeaP1 : TeaPreset
    {
        /// <summary>輔助施法者的數量：鷹式破壞砲用 0、1 號，其餘預留給全程。</summary>
        internal new const int HelperCount = 8;

        public TeaP1() : base(HelperCount)
        {
        }

        public override string Name => "P1 完整（有生命活水、限制器減檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 16);
        public override PhaseData Phase => Scene.P1;

        public override string Description =>
            "繁中服分支新增，尚未在遊戲內實測。依使用者 2026-12-15 的繁中服 ACT 記錄檔重現 P1 有生命活水到轉場「限制器減檔」，" +
            "時間照完整打完的那一場（第 6 次開怪），站位照那個隊伍六場的平均，到殘暴正義號的正義飛踢（開怪後 96.78 秒）結束。\n\n" +
            "內容：開怪 → 流體擺動 → 傾瀉 → 活水之手與三個龍捲 → 手的訊號（要和活水疊在一起）→ 看得到與看不見的萬變水波、狩獵人偶 → 離別之手 → " +
            "雙順劈 → 污染蒸氣 ×3 → 苦痛之手 → 栓塞 → 把活水與手帶到 M 順時針 45° → 雙順劈 → 活水倒下 → 限制器減檔（1～8 號、鷹式破壞砲、" +
            "阿爾法之劍、超級摧毀者衝擊）→ 正義飛踢。\n\n" +
            "活水與手會追目前的一仇。MT 把活水拉到沒有龍捲的方位（M），ST 先接活水之手、MT 再把手帶到活水旁；" +
            "H1、D4 引導兩側龍捲的扇形，D3 引導對面龍捲，再跑回組內前方讓看不見的萬變水波從自己身上穿過整組（6 人一起吃），MT 開無敵硬吃。" +
            "限制器減檔只從西北、北、東北或東起跑，整組跟在鷹式破壞砲後面順時針繞場，奇數號站外圈、偶數號站同一方向的內圈。\n\n" +
            "隨機：M（八方之一）、放填充水壓的兩個龍捲、第一發鷹式破壞砲的軸、1～8 號。\n\n" +
            "和實戰不同或推論的部分：勾選「依輸出扣血」時，活水存活就繼續戰鬥到最後傾瀉讀完。慢場新增招式以演出為主，未完整模擬傷害、走位與驅散。" +
            "龍捲底下的水窪沒有演出；離別之手沒疊好的距離、栓塞的觸碰距離（處罰照攻略是團滅級）、巡航驅逐者的瞬移點都是推論；" +
            "阿爾法之劍與超級摧毀者衝擊沒有擊退（記錄檔每個人都開了防擊退，無法確認）；鷹式破壞砲沒有預兆（記錄檔看不到）。\n\n" +
            "勾選「首領傷害」（實驗性，尚未實測）時，首領每一招照 FF Logs 通關紀錄的比例扣血，假隊友照「假隊友配置」那一場開減傷、上盾、補血。";

        public override List<SimOptionBase> Options { get; } = BuildOptions();

        private static readonly string[] SectionNames = { "從頭開始", "萬變水波（龍捲出現前）", "限制器減檔" };

        private static List<SimOptionBase> BuildOptions()
        {
            var options = new List<SimOptionBase>
            {
                RoleOption<Role8>(nameof(PlayerSlot)),
                SectionOption(SectionNames),
                DamageOption(),
                // 繁中服分支（2026-12-19）：首領傷害（實驗性，見 TeaPreset.Incoming.cs）。
                IncomingOption(),
                IncomingLineupOption(),
            };
            options.AddRange(CountdownOptions());
            return options;
        }

        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override int CountdownSeconds => Countdown;

        /// <summary>
        /// 「從哪裡開始」的段落：萬變水波段落從 19.4 秒開始（傾瀉結算之後、手與龍捲出現前約 1 秒）；
        /// 限制器減檔段落從 65.0 秒開始（活水已倒下，隊員在中心附近）。
        /// </summary>
        protected override IReadOnlyList<(string Name, double At)> Sections => new[]
        {
            (SectionNames[0], 0.0), (SectionNames[1], 22.4), (SectionNames[2], 68.0),
        };

        internal Action<double> PrepareNextPhase { get; set; }
        private double _delay;
        private bool _enraged;
        private double LimitCutStart => TeaP1Data.LimitCutAt + _delay;
        internal override double EmbedDuration => TeaSchedule.P2 - TeaSchedule.P1 + _delay;
        protected override double IncomingDelay(TeaIncomingSegment segment) => segment == TeaIncomingSegment.P1B ? _delay : 0;

        // ── 首領傷害（繁中服分支，2026-12-19，見 TeaPreset.Incoming.cs）──
        // 勾選時假隊友的職業與血量上限固定成選到的那一組；沒勾選時回傳 null，行為不變（同絕 光暗未來殲滅戰 P1 完整）。
        protected override IReadOnlyList<AutoRole> PartyRoles => IncomingPartyRoles();
        protected override IReadOnlyList<uint> PartyMaxHp => IncomingPartyMaxHp();

        /// <summary>首領傷害的主要首領：P1A 是有生命活水，P1B（限制器減檔）是巡航驅逐者。</summary>
        protected override SimActor IncomingBoss
            => _defeated && Now >= LimitCutStart ? CruiseChaser : Liquid;

        /// <summary>
        /// 首領傷害的第二個首領：P1A 是活水之手（資料把首領方的減傷合成一個對象，計畫放在活水身上；手的招式活水與手身上的都算，見 IncomingHit），P1B 沒有。
        /// </summary>
        protected override SimActor IncomingSecondBoss
            => _defeated && Now >= LimitCutStart ? null : Hand;

        /// <summary>從 P1 時間 p1Start 開始首領傷害：那個時間所在的段落，起點之前的計畫不放。沒勾選時不做事。</summary>
        private void StartP1Incoming(double p1Start)
        {
            var segment = TeaIncomingChoice.SegmentAt(p1Start);
            StartIncoming(segment, TeaIncomingChoice.Cut(segment, p1Start));
        }

        /// <summary>依輸出扣血時，開怪前幾秒開始算練習者的命中（倒數讀條的第一發）〔自訂〕，同絕 光暗未來殲滅戰 P1 完整。</summary>
        private const double PrepullCreditSeconds = 2;

        // ── 實體 ──

        private const string LivingLiquidKey = "LivingLiquid";
        private const string LiquidHandKey = "LiquidHand";
        private const string CruiseChaserKey = "CruiseChaser";
        private const string BruteJusticeKey = "BruteJustice";
        private static readonly string[] RageKeys = { "P1LiquidRage1", "P1LiquidRage2", "P1LiquidRage3" };
        private static readonly string[] DollKeys = { "P1JagdDoll1", "P1JagdDoll2", "P1JagdDoll3", "P1JagdDoll4" };
        private static readonly string[] EmbolusKeys = { "P1Embolus1", "P1Embolus2" };

        private SimActor Liquid => Actor(LivingLiquidKey);
        private SimActor Hand => Actor(LiquidHandKey);
        private SimActor CruiseChaser => Actor(CruiseChaserKey);
        private SimActor BruteJustice => Actor(BruteJusticeKey);
        private SimActor Rage(int index) => Actor(RageKeys[index]);
        private SimActor Doll(int index) => Actor(DollKeys[index]);
        private SimActor Embolus(int index) => Actor(EmbolusKeys[index]);

        private static bool Active(SimActor actor) => actor != null && actor.IsActive;

        protected override void PrepareActors(Action ready)
        {
            var actors = new List<(string, Action<Action<SimActor>>)>
            {
                Boss(LivingLiquidKey, Scene.LivingLiquidBase, Scene.LivingLiquidName, Scene.LivingLiquidHp),
                Boss(LiquidHandKey, Scene.LiquidHandBase, Scene.LiquidHandName, Scene.LiquidHandHp),
                Boss(CruiseChaserKey, Scene.CruiseChaserBase, Scene.CruiseChaserName, Scene.CruiseChaserHp),
                Boss(BruteJusticeKey, Scene.BruteJusticeBase, Scene.BruteJusticeName, Scene.BruteJusticeHp),
            };
            actors.AddRange(RageKeys.Select(key => Mechanic(key, Scene.LiquidRageBase, Scene.LiquidRageName, Scene.LiquidRageHp)));
            // 人偶在 34.52 才可選中並列入敵人列表〔記錄檔〕，生成時先不列入。
            actors.AddRange(DollKeys.Select(key => Mechanic(key, Scene.JagdDollBase, Scene.JagdDollName, Scene.JagdDollHp)));
            actors.AddRange(EmbolusKeys.Select(key => Mechanic(key, Scene.EmbolusBase, Scene.EmbolusName)));
            AcquireAll(ready, actors.ToArray());
        }

        // ── 每輪的隨機結果與狀態 ──

        /// <summary>M：缺少龍捲的方位（0 北、1 東北……7 西北）。〔記錄檔〕六場是北、北、東、西南、東南、東南，當作八方隨機。</summary>
        private int _missing;
        /// <summary>放填充水壓的兩個龍捲（TornadoCompass 的索引）。〔記錄檔〕每場不同，〔推論〕三選二隨機。</summary>
        private int[] _fillers = { 0, 2 };
        /// <summary>限制器減檔隊伍先走的那一端 a（方位角）。</summary>
        private double _base;
        /// <summary>1～8 號各是哪個小隊位置（索引 0 是 1 號）。〔記錄檔〕和職能無關，隨機。</summary>
        private int[] _numberSlots = Enumerable.Range(0, 8).ToArray();

        // 單獨練習限制器減檔（TeaP1LimitCut）時指定的值；0 與 null 是照抽籤的結果。繁中服分支（2026-12-25）。
        private protected virtual int FixedNumber => 0;
        /// <summary>第一發鷹式破壞砲的軸（TeaP1Data.BaseEnd 的 axis）。</summary>
        private protected virtual int? FixedCannonAxis => null;

        private TeaBossHealth _health;
        private bool _defeated;
        /// <summary>龍捲底下的水窪（繁中服分支，2026-12-19 使用者回報沒有出現）。</summary>
        private readonly EventObject[] _puddles = new EventObject[TeaP1Data.PuddleCount];
        private readonly float[] _visibleFan = new float[3];
        private readonly Vector2?[] _dodges = new Vector2?[8];
        private readonly Vector2[] _emboliStart = new Vector2[2];
        private readonly Vector2[] _emboliToward = new Vector2[2];
        private readonly bool[] _emboliActive = new bool[2];
        private Vector2 _cruiserPoint;

        private bool _mtInvulnerabilityFailed;

        protected override void PrepareExercise()
        {
            _mtInvulnerabilityFailed = false;
            _missing = Random.Next(8);
            var skipped = Random.Next(3);
            _fillers = Enumerable.Range(0, 3).Where(index => index != skipped).ToArray();
            var axis = Random.Next(4);
            _base = TeaP1Data.BaseEnd(FixedCannonAxis ?? axis);
            var order = Enumerable.Range(0, 8).ToArray();
            for (var i = order.Length - 1; i > 0; i--)
            {
                var j = Random.Next(i + 1);
                var swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }
            if (FixedNumber > 0)
                TeaP3Data.SwapInto(order, FixedNumber - 1, Self);
            _numberSlots = order;
            _health = null;
            _defeated = _enraged = false;
            _delay = 0;
            Array.Clear(_dodges, 0, _dodges.Length);
            Array.Clear(_emboliActive, 0, _emboliActive.Length);
        }

        private static readonly string[] Directions = { "北", "東北", "東", "東南", "南", "西南", "西", "西北" };

        private string Direction(double compass) => Directions[(int)Math.Round(TeaP1Data.Normalize(compass) / 45) % 8];

        private Vector2 TornadoPosition(int index) => TeaP1Data.Polar(TeaP1Data.TornadoCompass(_missing)[index], TeaP1Data.TornadoRadius);

        private Vector2 MissingPoint => TeaP1Data.Polar(TeaP1Data.MissingCompass(_missing), TeaP1Data.TornadoRadius);

        private Vector2 P1World(TeaP1Data.PathPoint point) => point.Canonical ? TeaP1Data.P1World(point.Offset, _missing) : Center + point.Offset;

        private int NumberSlot(int number) => _numberSlots[number - 1];

        private int NumberOf(int slot) => Array.IndexOf(_numberSlots, slot) + 1;

        // ── 開場 ──

        protected override SimPosition InitialPartyPosition(int slot, int section)
        {
            switch (section)
            {
                case 1:
                    return Spot(TeaP1Data.P1SectionStart(slot), 0.3f);
                case 2:
                    return Spot(Center, 2.5f);
                default:
                    // 〔記錄檔〕開怪前全員站在南邊入口附近 (98～102, 105～116)。
                    return Spot(TeaP1Data.PrePull[slot], 0.4f);
            }
        }

        /// <summary>
        /// 開怪前（單獨執行從頭開始，或全程的開場前置）：活水在 (100,85) 面向南、可選中；倒數期間隊友不動手、首領不普攻，
        /// 零點建立仇恨（MT 第一、ST 第二）並讓隊友開始攻擊。只用 ScheduleAtOrNow 排程（全程會在它的零點呼叫）。
        /// </summary>
        protected override void BeforeMainTimeline()
        {
            // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事：越早越好，之前加上的護盾不會進帳本（同絕 光暗未來殲滅戰 P1 完整）。
            StartP1Incoming(0);
            var liquid = Liquid;
            Scene.KeepEnmity = true;
            Scene.EntityManager.SetCombatTarget(null);
            ShowBoss(liquid, TeaP1Data.LiquidSpawn, 0);
            Hold(liquid);
            ScheduleCountdown();
            if (DamageActive)
                ScheduleAtOrNow(-PrepullCreditSeconds, StartHealth, "依輸出扣血：開始");
            ScheduleAtOrNow(0, () =>
            {
                if (!Active(liquid))
                    return;
                Scene.SetTankTarget(liquid);
                // 一仇可以是本人或替身。讀條、移動鎖、不可選中時由共用追擊器停追。
                liquid.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                Scene.EntityManager.SetCombatTarget(liquid);
            }, "開怪：建立仇恨，隊友開始攻擊");
        }

        /// <summary>從段落中途開始時把場上的狀態設好（「設定：」節點，在開始的那一刻執行）；從頭開始時只開始播放血量。</summary>
        private void SetupSection()
        {
            var section = Embedded ? 0 : StartSection;
            _host.LogSim(FormattableString.Invariant(
                $"P1：M（沒有龍捲的方位）＝{Direction(TeaP1Data.MissingCompass(_missing))}；限制器減檔先往{Direction(_base)}走；") +
                "1～8 號：" + string.Join("、", Enumerable.Range(1, 8).Select(number => Roles[NumberSlot(number)])) + "。");
            // 繁中服分支（2026-12-19）：從後面的段落開始時沒有呼叫 BeforeMainTimeline，首領傷害在這裡開始（沒勾選時不做事）。
            if (section > 0)
                StartP1Incoming(StartSectionTime);
            if (section >= 2)
            {
                // 限制器減檔：活水已經倒下（不顯示），隊友不攻擊。
                _defeated = true;
                Scene.EntityManager.SetCombatTarget(null);
                return;
            }
            if (section == 1)
            {
                var liquid = Liquid;
                Scene.KeepEnmity = true;
                ShowBoss(liquid, TeaP1Data.LiquidOpening, (float)Math.PI);
                Scene.SetTankTarget(liquid);
                liquid.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                Scene.EntityManager.SetCombatTarget(liquid);
            }
            StartHealth();
        }

        private void StartHealth()
        {
            if (_health != null || _defeated || !Active(Liquid))
                return;
            // mayDieEarly 為 false：記錄檔倒下的時間（65.52）之前血量至少留 1，不會提早結束 P1。
            _health = TrackHealth("有生命活水", Liquid, TeaDamageData.LivingLiquid, Defeat);
        }

        // ── 時間軸 ──

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, SetupSection, SetupPrefix + "P1 的首領、血量與隨機結果");
            AddOpening(timeline);
            AddSplit(timeline);
            AddCascades(timeline);
            AddSecondHalf(timeline);
            AddDefeat(timeline);
            AddP1Movement(timeline);
            if (DamageActive && (Embedded || StartSection < 2))
                AddOvertime(timeline);
            else
                AddTransition(timeline);
            return timeline;
        }

        private void AddTransition(SimTimeline timeline)
        {
            AddLimitCut(timeline);
            if (IncomingActive)
            {
                // 繁中服分支（2026-12-19）：首領傷害的 P1B 從限制器減檔第一個點名開始（各自數出招）。
                // P2 開始時：單獨練習 P1 才關閉；全程串接時不關（StopIncomingOnEnd），由 P2 在它的零點換成 P2 那一段，護盾帳本、護盾條、假補師延續。
                // 只在勾選時加節點，沒勾選時時間軸不變。
                timeline.At(LimitCutStart, () => StartIncoming(TeaIncomingSegment.P1B), "首領傷害：P1B（限制器減檔）開始");
                timeline.At(EmbedDuration, StopIncomingOnEnd, "首領傷害：P1 結束");
            }
            // 比正義飛踢晚 0.01 秒結束：同一刻的節點（單獨練習時的正義飛踢）先執行，結束後的節點不再執行（TeaPreset.FinishPhase）。
            timeline.At(EmbedDuration + 0.01, FinishPhase, "P1 結束（正義飛踢，P2 開始）");
        }

        private void AddOpening(SimTimeline timeline)
        {
            timeline.At(TeaP1Data.MtProvokeLiquidAt, () => ProvokeOrHint(Liquid, 0, null), "MT 挑釁有生命活水");
            foreach (var at in TeaP1Data.LiquidAutoAttacks)
                timeline.At(at, () => Attack(Liquid, ActionId.未命名_4978), "有生命活水普攻");
            timeline.At(TeaP1Data.FluidSwingAt[0], () => Cleave(Liquid, ActionId.流體擺動, "流體擺動"), "流體擺動（打 MT）");
            timeline.At(TeaP1Data.DownpourCastAt, () =>
            {
                if (!_defeated)
                    CastFrom(Liquid, ActionId.傾瀉, TeaP1Data.DownpourCast);
            }, "傾瀉讀條");
            timeline.At(TeaP1Data.DownpourAt, Downpour, "傾瀉（全體，水屬性）");
        }

        private void AddSplit(SimTimeline timeline)
        {
            timeline.At(TeaP1Data.SplitAt, Split, "活水之手與三個活水之怒出現（分一半血）");
            timeline.At(TeaP1Data.SplitAnimationAt, () =>
            {
                // 〔記錄檔〕活水連續 8 次 SetAnimationState(0,1)，用途不明；模擬只送一次。
                if (!_defeated && Active(Liquid))
                    Liquid.ActorControl(ActorControlCategory.SetAnimationState, 0, 1);
            }, "活水分身的演出");

            timeline.At(TeaP1Data.StProvokeHandAt, () => ProvokeOrHint(Hand, 1, "【提示】ST：挑釁活水之手，往 M−128° 外側拉，站在離中心約 15 米處。"), "ST 挑釁活水之手");
            foreach (var at in TeaP1Data.HandAutoAttacks)
                timeline.At(at, () => Attack(Hand, ActionId.未命名_4979), "活水之手普攻");

            timeline.At(TeaP1Data.HandSignalAt, () =>
            {
                // 〔記錄檔〕手的模型狀態 0x14＋SetAnimationState(0,1)：要和活水疊在一起（離別之手）〔BossMod〕。
                if (_defeated || !Active(Hand))
                    return;
                Hand.ActorControl(ActorControlCategory.SetModelState, 0x14);
                Hand.ActorControl(ActorControlCategory.SetAnimationState, 0, 1);
            }, "手的訊號：疊在一起");
            timeline.At(TeaP1Data.MtProvokeHandAt, () => ProvokeOrHint(Hand, 0, "【提示】MT：挑釁活水之手，退到 M 外側讓兩隻靠攏，栓塞出現後沿外圈往 M+45° 拉。"), "MT 挑釁活水之手");
            timeline.At(TeaP1Data.HandSignalEndAt, () =>
            {
                if (_defeated || !Active(Hand))
                    return;
                Hand.ActorControl(ActorControlCategory.SetModelState, 0);
                Hand.ActorControl(ActorControlCategory.SetAnimationState, 0, 0);
            }, "手的訊號結束");
            timeline.At(TeaP1Data.HandOfPartingAt, HandOfParting, "離別之手（全體）");
        }

        private void AddCascades(SimTimeline timeline)
        {
            timeline.At(32.5, () =>
                Hint(0, "【提示】MT：順劈會給你水屬性耐性大幅降低，38.6 秒看不見的萬變水波會穿過整組打到你，請在 38.6 秒前開無敵（記錄檔 33.3～35.1 開）。"),
                "提示 MT 開無敵");
            timeline.At(TeaP1Data.MtInvulnerabilityAt, () =>
            {
                // 〔記錄檔〕MT 每場在 33.3～35.1 開行屍走肉，硬吃 38.64 看不見的萬變水波（這個隊伍的固定打法）。
                if (_defeated || !IsSimulated(0) || !IsAlive(0))
                    return;
                // 審查修正（2026-12-16）：同 P3，開不了（職業沒有無敵等）或丟出例外時只記警告，這一段不讓模擬的 MT 因此陣亡。
                var used = false;
                try
                {
                    used = Scene.Party[0].UseInvulnerability();
                }
                catch (Exception error) when (!(error is SimMechanicFailedException))
                {
                    _host.LogWarning($"模擬的 MT 開無敵失敗：{error.Message}");
                }
                if (!used)
                {
                    _mtInvulnerabilityFailed = true;
                    _host.LogWarning("模擬的 MT 無法開無敵，看不見的萬變水波前後 10 秒不判定 MT。");
                }
            }, "MT 開無敵");

            timeline.At(TeaP1Data.DollSpawnAt, () =>
            {
                if (_defeated)
                    return;
                for (var i = 0; i < DollKeys.Length; i++)
                    if (Active(Doll(i)))
                        Scene.Reveal(Doll(i), TeaP1Data.Polar(TeaP1Data.DollCompass[i], TeaP1Data.DollRadius), 0);
            }, "狩獵人偶出現");
            timeline.At(TeaP1Data.DollTargetableAt, () =>
            {
                if (_defeated)
                    return;
                for (var i = 0; i < DollKeys.Length; i++)
                    if (Active(Doll(i)))
                    {
                        Doll(i).SetTargetable(true);
                        Scene.EntityManager.SetEnemyListVisibility(Doll(i), true);
                    }
            }, "狩獵人偶可選中");

            timeline.At(TeaP1Data.CascadeFaceAt, AimVisibleFans, "龍捲面向最近的人");
            timeline.At(TeaP1Data.CascadeCastAt, () =>
            {
                if (_defeated)
                    return;
                for (var i = 0; i < 3; i++)
                    CastFrom(Rage(i), ActionId.萬變水波_49B5, TeaP1Data.CascadeCast, _visibleFan[i]);
            }, "看得到的萬變水波讀條");
            timeline.At(TeaP1Data.CascadeAt, VisibleCascade, "看得到的萬變水波");
            timeline.At(TeaP1Data.FluidSwingAt[1], () => Cleave(Liquid, ActionId.流體擺動, "流體擺動"), "流體擺動（打 MT）");
            timeline.At(TeaP1Data.FluidStrikeAt[0], () => Cleave(Hand, ActionId.流體強襲, "流體強襲"), "流體強襲（打手的仇恨目標）");
            timeline.At(TeaP1Data.HiddenCascadeFaceAt, () => AimHiddenFans(), "龍捲面向最近的人（看不見的萬變水波）");
            timeline.At(TeaP1Data.HiddenCascadeAt, HiddenCascade, "看不見的萬變水波");
        }

        private void AddSecondHalf(SimTimeline timeline)
        {
            foreach (var at in TeaP1Data.VaporAt)
                timeline.At(at, Vapor, "污染蒸氣（人偶）");
            timeline.At(TeaP1Data.HandOfPainCastAt, () =>
            {
                if (!_defeated)
                    CastFrom(Hand, ActionId.苦痛之手, TeaP1Data.HandOfPainCast);
            }, "苦痛之手讀條");
            timeline.At(TeaP1Data.HandOfPainAt, () =>
            {
                // 〔記錄檔〕全體 0～25.2k；傷害看手與活水的血量差（BossMod），公式不明，只有演出。
                if (!_defeated && Active(Hand))
                {
                    Raidwide(Hand, ActionId.苦痛之手);
                    // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事（比例照 FF Logs 的中位數，不看兩隻的血量差）。
                    IncomingHit(ActionId.苦痛之手, AliveParty, Hand);
                }
            }, "苦痛之手（全體）");
            timeline.At(TeaP1Data.FillAt, () =>
            {
                if (_defeated)
                    return;
                foreach (var index in _fillers)
                    if (Active(Rage(index)))
                        Rage(index).ExecuteActionEffect((uint)ActionId.填充水壓, Rage(index));
            }, "填充水壓（兩個龍捲）");
            timeline.At(TeaP1Data.EmbolusSpawnAt, SpawnEmboli, "栓塞出現");
            timeline.At(TeaP1Data.EmbolusSpawnAt + TeaP1Data.EmbolusMoveDelay, MoveEmboli, "栓塞開始前進");

            timeline.At(TeaP1Data.StProvokeHand2At, () => ProvokeOrHint(Hand, 1, "【提示】ST：挑釁活水之手（站在手的內側，順劈朝內打你）。"), "ST 再挑釁活水之手");
            timeline.At(TeaP1Data.FluidSwingAt[2], () => Cleave(Liquid, ActionId.流體擺動, "流體擺動"), "流體擺動（打 MT）");
            timeline.At(TeaP1Data.FluidStrikeAt[1], () => Cleave(Hand, ActionId.流體強襲, "流體強襲"), "流體強襲（打 ST）");
        }

        // cactbot TEA P1，秒數從開怪起算。慢場缺少同步的全隊走位與治療紀錄，
        // 未校正的招式先播演出，不讓固定站位的隊友因缺少後半段處理腳本而被判滅團。
        private void AddOvertime(SimTimeline timeline)
        {
            void At(double time, string name, Action action)
            {
                timeline.At(time, () =>
                {
                    if (_defeated || _enraged || !Active(Liquid))
                        return;
                    _health?.Settle();
                    CheckDefeat();
                    if (!_defeated)
                        action();
                }, name);
            }

            void Effect(SimActor source, uint id, SimActor target)
            {
                if (Active(source) && Active(target))
                    source.ExecuteActionEffect(id, target, Scene.HeadingTo(source.Pos, target.Pos), new[] { target }, 8, 0.6f);
            }

            void Fans(uint id, bool nearest)
            {
                var slots = AliveSlots.OrderBy(slot => Vector2.Distance(Scene.Party[slot].Pos, Liquid.Pos)).ToArray();
                foreach (var slot in (nearest ? slots.Take(4) : slots.Skip(4)))
                    Effect(Liquid, id, Scene.Party[slot]);
            }

            foreach (var time in TeaP1Data.LateWaves)
            {
                At(time - 3, "萬變水波讀條", () => CastFrom(Liquid, ActionId.萬變水波_4822, 3));
                At(time, "萬變水波預兆", () => Fans(0x4822, true));
                At(time + 2.1, "萬變水波第一輪", () => Fans(0x4823, true));
                At(time + 5.1, "沖洗", () => Fans(0x49B1, false));
                At(time + 5.2, "萬變水波第二輪", () => Fans(0x4823, true));
            }
            foreach (var time in TeaP1Data.LatePain)
            {
                At(time - TeaP1Data.HandOfPainCast, "苦痛之手讀條", () => CastFrom(Hand, ActionId.苦痛之手, TeaP1Data.HandOfPainCast));
                At(time, "苦痛之手", () => Raidwide(Hand, ActionId.苦痛之手));
            }
            foreach (var start in TeaP1Data.LateSplash)
                for (var hit = 0; hit < 6; hit++)
                    At(start + hit * 1.12, $"濺開 {hit + 1}", () => Raidwide(Liquid, (ActionId)0x49B2));
            At(86.6, "排水", () =>
            {
                Effect(Rage(0), 0x4827, TopEnmity(Liquid));
                if (Active(Hand))
                    Effect(Rage(1), 0x4827, TopEnmity(Hand));
            });
            At(91.7 - TeaP1Data.DownpourCast, "第二次傾瀉讀條", () => CastFrom(Liquid, ActionId.傾瀉, TeaP1Data.DownpourCast));
            At(91.7, "第二次傾瀉", () => Raidwide(Liquid, ActionId.傾瀉));
            At(95.9, "液體監獄", () =>
            {
                foreach (var slot in AliveSlots.OrderBy(slot => IsTank(slot)).Take(6))
                    Effect(Rage(slot % 3), 0x4828, Scene.Party[slot]);
            });
            void TornadoFans(uint id)
            {
                foreach (var rage in RageKeys.Select(Actor).Where(Active))
                    Effect(rage, id, AliveSlots.Select(slot => Scene.Party[slot]).OrderBy(actor => Vector2.Distance(actor.Pos, rage.Pos)).FirstOrDefault());
            }
            At(113, "龍捲萬變水波", () => TornadoFans(0x49B5));
            At(115.1, "龍捲萬變水波第二輪", () => TornadoFans(0x49B6));
            At(119.1, "填充水壓", () => TornadoFans(0x4829));
            At(124.2, "活水之手", () => Raidwide(Hand, ActionId.離別之手));
            At(134.1, "流體擺動", () => Effect(Liquid, (uint)ActionId.流體擺動, TopEnmity(Liquid)));
            At(TeaP1Data.EnrageAt - TeaP1Data.EnrageCast, "最後傾瀉讀條",
                () => CastFrom(Liquid, (ActionId)0x49B3, TeaP1Data.EnrageCast));
            At(TeaP1Data.EnrageAt, "最後傾瀉讀完", () =>
            {
                if (!TeaP1Data.EnrageFailed(Now, _defeated))
                    return;
                _enraged = true;
                _health?.Stop(report: true);
                Liquid.ExecuteActionEffect(0x49B3u, Liquid, null, AliveParty);
                EnrageWipe("傾瀉", "最後一次傾瀉讀完，有生命活水仍存活。");
            });
        }

        private void AddDefeat(SimTimeline timeline)
        {
            var data = TeaDamageData.LivingLiquid;
            // 記錄檔倒下的時間到了而血量只剩資料誤差（見 TeaP1Data.DefeatThreshold）就倒下；仍存活時持續判定到最後傾瀉。
            timeline.At(data.LogEndsAt, () => Poll(0.1, CheckDefeat, "有生命活水：倒下判定"), "有生命活水：倒下判定");
            timeline.At(TeaP1Data.LogDefeatAt + TeaP1Data.LineAfterDefeat, () =>
            {
                // 從「限制器減檔」段落開始時活水沒有出場，臺詞照記錄檔的時間播放。
                if (!Embedded && StartSection == 2)
                    Say(TeaSchedule.LineCruiseChaserLimitCut, Scene.CruiseChaserName, CruiseChaser);
            }, "巡航驅逐者臺詞（從限制器減檔開始時）");
        }

        // ── 首領 ──

        private static void Hold(SimActor boss)
        {
            if (Active(boss))
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
        }

        /// <summary>首領普攻（只有演出；勾選首領傷害時扣一仇的血）。</summary>
        private void Attack(SimActor boss, ActionId action)
        {
            if (!_defeated && Active(boss) && boss.Entity.IsTargetable)
            {
                var target = AutoAttack(boss, action);
                // 繁中服分支（2026-12-19）：首領傷害，沒勾選時不做事（普攻不算出招，見資料的 Autos；P1～P4 共用 IncomingAutoAttack）。
                IncomingAutoAttack(boss, action, target);
            }
        }

        /// <summary>
        /// 坦克挑釁〔記錄檔〕：模擬隊員（含替身）照記錄檔的時間挑釁；練習者自己時在聊天視窗提示（hint 為 null 或已經是一仇時不提示）。
        /// </summary>
        private void ProvokeOrHint(SimActor boss, int slot, string hint)
        {
            if (_defeated || !Active(boss) || !IsAlive(slot))
                return;
            if (IsSimulated(slot))
            {
                Scene.Party[slot].Provoke(boss);
                return;
            }
            if (hint != null && !ReferenceEquals(TopEnmity(boss), Scene.Party[slot]))
                Hint(slot, hint);
        }

        /// <summary>只給練習者看的提示（示範模式不送）；重播時只寫日誌。</summary>
        private void Hint(int slot, string text)
        {
            if (slot != Self || IsDemo || !IsAlive(slot))
                return;
            _host.LogSim(text);
            if (ReplayPlayback.Current == null)
                GameChat.SendEcho(text, playSound: false);
        }

        private ActionArea AreaOf(ActionId action, float casterHitbox, float? coneAngle, ActionArea fallback)
        {
            try
            {
                return ActionArea.FromAction((uint)action, casterHitbox, coneAngle);
            }
            catch (Exception error) when (error is InvalidOperationException || error is NotSupportedException)
            {
                _host.LogWarning($"{action} 的範圍無法從技能表取得，改用記錄檔與 BossMod 的範圍：{error.Message}");
                return fallback;
            }
        }

        /// <summary>還活著、判定位置在範圍內的人。</summary>
        private int[] HitSlots(ActionArea area, Vector2 origin, float heading)
            => AliveSlots.Where(slot => area.Contains(Scene.Party[slot].JudgementPosition, origin, heading)).ToArray();

        private IEnumerable<SimActor> Actors(IEnumerable<int> slots) => slots.Select(slot => Scene.Party[slot]);

        // ── 判定 ──

        /// <summary>行屍走肉、死而不僵〔記錄檔〕繁中服 26 行 0x32A「行屍走肉」、0x32B「死而不僵」（MT 暗騎）。</summary>
        private const ushort LivingDead = 0x32A;
        private const ushort WalkingDead = 0x32B;

        /// <summary>
        /// 一個人被機制打到的共通處理，回傳之後還活著沒有：
        /// - 判定當時有無敵（行屍走肉、死而不僵、神聖領域、死鬥、超火流星）：不陣亡也不處罰（failure 仍回報）。
        ///   〔記錄檔〕MT 每場靠行屍走肉吃下看不見的萬變水波（有 401 時 66k～83k），血量剩 1。
        /// - water 而且身上有 401「水屬性耐性大幅降低」：陣亡。這是規則 2 的例外依據——401 只放大水屬性：
        ///   〔記錄檔〕第 1 次 ST 吃順劈拿到 401 後被萬變水波打 56,717 死亡；每場 MT 有 401 時再吃物理的流體強襲傷害正常。
        /// - failure 不為 null（站錯被打）：照易傷規則處罰（第一次易傷＋傷害降低，已有易傷陣亡）。
        /// - 不是失誤但身上有易傷（魔法／物理受傷加重、受傷加重）：陣亡（規則 2）。
        /// </summary>
        private bool Hit(int slot, string mechanic, SimActor source, string failure, bool water)
        {
            if (!IsAlive(slot))
                return false;
            var actor = Scene.Party[slot];
            var waterDown = water && HasStatus(slot, StatusId.水屬性耐性大幅降低_401);
            // 模擬的 MT 開不了無敵（模擬的限制）時，那 10 秒當作有無敵。
            var exempt = MtInvulnerabilityExempt(slot);
            if (actor.JudgementInvulnerable || exempt)
            {
                if (waterDown && !exempt)
                    TriggerWalkingDead(slot, source);
                if (failure != null)
                    Report(MechanicError.Rule(mechanic, new[] { slot }, failure + "（身上有無敵，不處罰）").WithAttribution(new[] { slot }));
                return true;
            }
            if (waterDown)
            {
                PunishHit(slot, mechanic, "身上有水屬性耐性大幅降低時又被水屬性攻擊打到。", source, lethal: true);
                return IsAlive(slot);
            }
            if (failure != null)
            {
                PunishHit(slot, mechanic, failure, source);
                return IsAlive(slot);
            }
            if (HasVulnerability(slot))
            {
                PunishHit(slot, mechanic, string.Empty, source);
                return IsAlive(slot);
            }
            return true;
        }

        /// <summary>模擬的 MT 開不了無敵（模擬的限制）時，開無敵後 10 秒內當作有無敵（不判定、也不扣首領傷害）。</summary>
        private bool MtInvulnerabilityExempt(int slot)
            => slot == 0 && _mtInvulnerabilityFailed && IsSimulated(0) && Now < TeaP1Data.MtInvulnerabilityAt + 10;

        // 繁中服分支（2026-12-19）：首領傷害的共通命中處理 JudgeHits 搬到 TeaPreset（TeaPreset.Incoming.cs），給 P1～P4 共用，行為不變。

        /// <summary>
        /// 〔記錄檔〕MT 的行屍走肉在被打到 0 時變成死而不僵，2.76 秒後被補滿解除（模擬當作補師補滿）。
        /// 只改模擬隊員（含替身）的狀態；練習者自己的狀態是遊戲給的，不去動它。
        /// </summary>
        private void TriggerWalkingDead(int slot, SimActor source)
        {
            var actor = Scene.Party[slot];
            if (!IsSimulated(slot) || !actor.Entity.HasStatus(LivingDead))
                return;
            actor.RemoveStatus(LivingDead);
            actor.SetStatus(WalkingDead, 10, 0, actor);
            _host.LogSim($"{Roles[slot]} 的行屍走肉觸發死而不僵（被補滿前不會死）。");
            Scheduler.ScheduleAfter(TeaP1Data.WalkingDeadClearsAfter, () =>
            {
                if (actor.IsActive)
                    actor.RemoveStatus(WalkingDead);
            }, "死而不僵被補滿解除");
        }

        private void Water(int slot, SimActor source)
            => Status(slot, StatusId.水屬性耐性大幅降低_401, TeaP1Data.WaterVulnerabilitySeconds, source);

        /// <summary>
        /// 順劈（流體擺動、流體強襲，90° 扇形，朝首領的仇恨目標）：打到的仇恨目標是坦克時附加 401（3.96 秒）〔記錄檔〕；
        /// 其他被打到的人與非坦克的目標照易傷規則處罰並附加 401〔自訂〕。順劈是物理，401 不影響。
        /// </summary>
        private void Cleave(SimActor boss, ActionId action, string name)
        {
            if (_defeated || !Active(boss))
                return;
            var target = TopEnmity(boss);
            if (target == null)
                return;
            var targetSlot = SlotOf(target);
            var origin = boss.Pos;
            var heading = Scene.HeadingTo(origin, target.JudgementPosition);
            var range = action == ActionId.流體擺動 ? 8 : 10;
            var area = AreaOf(action, boss.Entity.HitboxRadius, 90, ActionArea.Cone(range + boss.Entity.HitboxRadius, 90));
            var hits = HitSlots(area, origin, heading).Union(IsAlive(targetSlot) ? new[] { targetSlot } : Array.Empty<int>()).ToArray();
            boss.ExecuteActionEffect((uint)action, target, heading, Actors(hits), 8, 0.6f);
            string Failure(int slot) => slot == targetSlot
                ? (IsTank(slot) ? null : $"不是坦克卻拿著{(boss == Hand ? "活水之手" : "有生命活水")}的仇恨，被{name}打到。")
                : $"站在{name}的範圍內。";
            // 繁中服分支（2026-12-19）：首領傷害只扣拿著仇恨的坦克（其他被打到的人是失誤，照易傷規則處罰），沒勾選時行為不變。
            JudgeHits(hits, slot => Hit(slot, name, boss, Failure(slot), water: false), slot => Failure(slot) == null,
                slot => Water(slot, boss), action, boss);
        }

        private void Downpour()
        {
            if (_defeated || !Active(Liquid))
                return;
            Raidwide(Liquid, ActionId.傾瀉);
            // 〔記錄檔〕傾瀉是水屬性：身上還有流體擺動給的 401 時陣亡（正常處理時 401 在 15.21 就消失了）。
            foreach (var slot in AliveSlots.ToArray())
                if (HasStatus(slot, StatusId.水屬性耐性大幅降低_401))
                    Hit(slot, "傾瀉", Liquid, null, water: true);
            // 繁中服分支（2026-12-19）：首領傷害（全體，上面判定陣亡的人略過），沒勾選時不做事。
            IncomingHit(ActionId.傾瀉, AliveParty, Liquid);
        }

        private void Split()
        {
            if (_defeated)
                return;
            var hand = Hand;
            // 〔記錄檔〕手出現時活水的血量減半，手拿到同樣的血量。
            _health?.Split();
            if (Active(hand))
            {
                ShowBoss(hand, Center, 0);
                // 〔記錄檔〕手出現後治療仇恨讓它先打 H1（21.19）、再打 H2（22.16），ST 在 22.3～23.8 挑釁。模擬讓 H1 一仇。
                hand.SetPartyEnmity(false, 20, 30, 60, 50, 10, 10, 10, 10);
                hand.Entity.SetNetworkTarget(Scene.Party[2].Entity);
                hand.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                if (Active(Liquid))
                    hand.SetHp(Liquid.Entity.Hp);
                Poll(0.5, () =>
                {
                    // 手的血量跟著活水顯示（記錄檔兩隻一直打得差不多；依輸出扣血只算打在活水身上的傷害）。
                    if (_defeated || !Active(hand) || !Active(Liquid))
                        return false;
                    hand.SetHp(Liquid.Entity.Hp);
                    return true;
                }, "活水之手：血量");
            }
            for (var i = 0; i < RageKeys.Length; i++)
                if (Active(Rage(i)))
                    Scene.Reveal(Rage(i), TornadoPosition(i), 0);
            SpawnPuddles();
            _host.LogSim($"活水之怒出現：M（沒有龍捲的方位）在{Direction(TeaP1Data.MissingCompass(_missing))}。");
        }

        private void HandOfParting()
        {
            var hand = Hand;
            var liquid = Liquid;
            if (_defeated || !Active(hand) || !Active(liquid))
                return;
            Raidwide(hand, ActionId.離別之手);
            var distance = Vector2.Distance(hand.Pos, liquid.Pos);
            if (distance <= TeaP1Data.HandOfPartingMaxDistance)
            {
                // 繁中服分支（2026-12-19）：首領傷害（全體），沒勾選時不做事。沒疊好時是團滅級傷害（下面），不另外扣。
                IncomingHit(ActionId.離別之手, AliveParty, hand);
                return;
            }
            // 手的訊號 0x14 要兩隻疊在一起，沒疊好是團滅級傷害〔攻略：灰機、MR、CGW〕。記錄檔沒有分開的例子。責任在手的仇恨坦克。
            // 繁中服分支（2026-12-19）：原本是全隊易傷加傷害降低〔推論〕，使用者決定「依照正式副本處理」，改成團滅級。
            var holder = SlotOf(TopEnmity(hand));
            WipeLevelHit("離別之手", FormattableString.Invariant($"有生命活水與活水之手沒有疊在一起（相距 {distance:0.0} 米）。"),
                holder >= 0 ? new[] { holder } : Array.Empty<int>());
        }

        // ── 龍捲的萬變水波 ──

        private Vector2?[] PartyPositions()
            => Enumerable.Range(0, Scene.Party.Count).Select(slot => IsAlive(slot) ? Scene.Party[slot].JudgementPosition : (Vector2?)null).ToArray();

        /// <summary>每個龍捲面向離它最近的人，回傳各龍捲的面向。</summary>
        private float[] AimFans()
        {
            var positions = PartyPositions();
            var headings = new float[3];
            for (var i = 0; i < 3; i++)
            {
                var origin = TornadoPosition(i);
                var nearest = TeaP1Data.Nearest(origin, positions);
                headings[i] = nearest < 0 ? TeaP1Data.HeadingTo(origin, Center) : TeaP1Data.HeadingTo(origin, positions[nearest].Value);
                if (Active(Rage(i)))
                    Rage(i).FaceNetwork(headings[i]);
            }
            return headings;
        }

        /// <summary>〔記錄檔〕看得到的萬變水波 49B5：讀條開始時（33.45）面向最近的人，方向就此固定。</summary>
        private void AimVisibleFans()
        {
            if (_defeated)
                return;
            var headings = AimFans();
            Array.Copy(headings, _visibleFan, 3);
        }

        private void AimHiddenFans()
        {
            if (!_defeated)
                AimFans();
        }

        private ActionArea CascadeArea(ActionId action)
            => action == ActionId.萬變水波_49B6
                // 49B6 的 castType 6 沒有通用的範圍規則，照 49B5 與 BossMod：30° 扇形、射程 40。
                ? ActionArea.Cone(TeaP1Data.CascadeRadius, TeaP1Data.CascadeAngle)
                : AreaOf(action, 0, TeaP1Data.CascadeAngle, ActionArea.Cone(TeaP1Data.CascadeRadius, TeaP1Data.CascadeAngle));

        /// <summary>〔記錄檔〕六場都沒有人被看得到的萬變水波打到；被打到算失誤，附加 401〔推論〕。</summary>
        private void VisibleCascade()
        {
            if (_defeated)
                return;
            var area = CascadeArea(ActionId.萬變水波_49B5);
            var hit = new HashSet<int>();
            for (var i = 0; i < 3; i++)
            {
                var rage = Rage(i);
                var hits = HitSlots(area, TornadoPosition(i), _visibleFan[i]);
                if (Active(rage))
                    rage.ExecuteActionEffect((uint)ActionId.萬變水波_49B5, rage, _visibleFan[i], Actors(hits), 8, 0.6f);
                hit.UnionWith(hits);
            }
            foreach (var slot in hit)
                if (Hit(slot, "萬變水波", Rage(0), "被看得到的萬變水波打到。", water: true))
                    Water(slot, Rage(0));
        }

        /// <summary>
        /// 〔記錄檔〕看不見的萬變水波 49B6：生效當下打最近的人，30° 扇形。這個隊伍的打法是 D3 把對面那一道帶回組內，6 人一起吃（六場都一樣），
        /// 所以被打到不算失誤（規則 5 的例外，證據同上）；打到的人附加 401，身上已有 401 而沒有無敵的人陣亡（MT 要開無敵）。
        /// 同一刻的三道一起判定（同時被兩道打到只算一次）。
        /// </summary>
        private void HiddenCascade()
        {
            if (_defeated)
                return;
            var area = CascadeArea(ActionId.萬變水波_49B6);
            var positions = PartyPositions();
            var hit = new HashSet<int>();
            for (var i = 0; i < 3; i++)
            {
                var origin = TornadoPosition(i);
                var nearest = TeaP1Data.Nearest(origin, positions);
                if (nearest < 0)
                    continue;
                var heading = TeaP1Data.HeadingTo(origin, positions[nearest].Value);
                var hits = HitSlots(area, origin, heading);
                var rage = Rage(i);
                if (Active(rage))
                    rage.ExecuteActionEffect((uint)ActionId.萬變水波_49B6, Scene.Party[nearest], heading, Actors(hits), 8, 0.6f);
                hit.UnionWith(hits);
                _host.LogSim($"看不見的萬變水波（{Direction(TeaP1Data.CompassOf(origin))}的龍捲）打到 {hits.Length} 人：{string.Join("、", hits.Select(slot => Roles[slot]))}。");
            }
            // 繁中服分支（2026-12-19）：首領傷害扣被打到、判定後還活著的人（模擬的 MT 開不了無敵而免判定時也不扣），沒勾選時行為不變。
            JudgeHits(hit.OrderBy(slot => slot), slot => Hit(slot, "萬變水波（看不見）", Rage(0), null, water: true),
                slot => !MtInvulnerabilityExempt(slot), slot => Water(slot, Rage(0)), ActionId.萬變水波_49B6, Rage(0));
        }

        /// <summary>
        /// 污染蒸氣（四隻人偶的圓形，半徑 8.8）：〔記錄檔〕每場都有 1～3 人被打到（傷害 0～2.4k），沒有後續效果，不算失誤；
        /// 打到的人附加光性爆雷 1 層、4.96 秒，身上有易傷時陣亡（規則 2）。
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：同一次被兩隻以上人偶的圈打到、或身上還有光性爆雷又被打到，光性爆雷疊到 2 層，
        /// 以那個人為中心發動污染蒸氣（481F，Exhaust），範圍內的人全部陣亡〔攻略：灰機、CGW；FF Logs 7.3 的戰報裡 481F 一次死 1～8 人〕。
        /// 範圍取技能表，取不到用 8.8 米〔推論：同人偶的污染蒸氣〕；有無敵的人不死。
        /// </summary>
        private void Vapor()
        {
            if (_defeated)
                return;
            var count = new Dictionary<int, int>();
            for (var i = 0; i < DollKeys.Length; i++)
            {
                var doll = Doll(i);
                if (!Active(doll))
                    continue;
                var origin = TeaP1Data.Polar(TeaP1Data.DollCompass[i], TeaP1Data.DollRadius);
                var area = AreaOf(ActionId.污染蒸氣, doll.Entity.HitboxRadius, null, ActionArea.Circle(8.8f));
                var hits = HitSlots(area, origin, 0);
                doll.ExecuteActionEffect((uint)ActionId.污染蒸氣, doll, null, Actors(hits), 8, 0.6f);
                foreach (var slot in hits)
                    count[slot] = (count.TryGetValue(slot, out var n) ? n : 0) + 1;
            }
            var exhausted = count.Keys.Where(slot => count[slot] >= 2 || HasStatus(slot, StatusId.光性爆雷)).OrderBy(slot => slot).ToArray();
            // 繁中服分支（2026-12-19）：首領傷害扣被打到、判定後還活著的人（光性爆雷疊到 2 層的人由下面的爆炸處理，不扣），沒勾選時行為不變。
            // 繁中服分支（2026-12-19，使用者回報圖示不對）：光性爆雷是層數型狀態，要給層數 1（TeaP1Data.VaporStatusStacks），給 0 客戶端會顯示預留圖示。
            // 判定（上面的 HasStatus）只看有沒有這個狀態，和層數無關。
            JudgeHits(count.Keys.Except(exhausted).OrderBy(slot => slot), slot => Hit(slot, "污染蒸氣", Doll(0), null, water: false),
                slot => true, slot => Status(slot, StatusId.光性爆雷, TeaP1Data.VaporStatusSeconds, Doll(0), TeaP1Data.VaporStatusStacks),
                ActionId.污染蒸氣, Doll(0));
            foreach (var slot in exhausted)
                Exhaust(slot, count[slot]);
        }

        /// <summary>光性爆雷 2 層：以那個人為中心的污染蒸氣（481F），範圍內的人（含自己）陣亡，有無敵的不死。</summary>
        private void Exhaust(int slot, int hitCount)
        {
            if (_defeated || !IsAlive(slot))
                return;
            var center = Scene.Party[slot].JudgementPosition;
            var area = AreaOf(ActionId.污染蒸氣_481F, 0, null, ActionArea.Circle(8.8f));
            var hits = HitSlots(area, center, 0);
            Doll(0).ExecuteActionEffect((uint)ActionId.污染蒸氣_481F, Scene.Party[slot], null, Actors(hits), 8, 0.6f);
            var why = hitCount >= 2 ? $"同時站在 {hitCount} 隻人偶的污染蒸氣裡" : "身上還有光性爆雷又被污染蒸氣打到";
            Report(MechanicError.Rule("光性爆雷", new[] { slot }, $"{why}，光性爆雷疊到 2 層爆炸，範圍內的人全部陣亡。")
                .WithAttribution(new[] { slot }));
            Kill(hits.Where(hit => !Scene.Party[hit].JudgementInvulnerable).ToArray());
        }

        // ── 栓塞 ──

        private void SpawnEmboli()
        {
            if (_defeated || !Active(Liquid))
                return;
            for (var k = 0; k < _fillers.Length && k < EmbolusKeys.Length; k++)
            {
                var embolus = Embolus(k);
                if (!Active(embolus))
                    continue;
                // 〔記錄檔〕栓塞生成在放填充水壓的龍捲位置，面向「當下活水的位置」。
                var start = TornadoPosition(_fillers[k]);
                var toward = Liquid.Pos;
                if (Vector2.Distance(start, toward) < 0.5f)
                    toward = Center;
                _emboliStart[k] = start;
                _emboliToward[k] = toward;
                _emboliActive[k] = true;
                Scene.Reveal(embolus, start, TeaP1Data.HeadingTo(start, toward));
            }
            Poll(0.1, CheckEmboli, "栓塞：觸碰判定");
        }

        private void MoveEmboli()
        {
            for (var k = 0; k < EmbolusKeys.Length; k++)
            {
                var embolus = Embolus(k);
                if (!_emboliActive[k] || !Active(embolus))
                    continue;
                var index = k;
                // 〔記錄檔〕每秒約 1.95 米（模擬的速度參數只有整數，用每秒 2 米），走到場邊消失。
                embolus.MoveNetworkTo(TeaP1Data.EmbolusEnd(_emboliStart[k], _emboliToward[k]), 20, () => VanishEmbolus(index));
            }
        }

        private void VanishEmbolus(int index)
        {
            _emboliActive[index] = false;
            var embolus = Embolus(index);
            if (!Active(embolus))
                return;
            embolus.StopMoving();
            Scene.Conceal(embolus);
            embolus.ActorSetPos(new Vector3(Scene.ParkedPosition, 0), 0);
        }

        /// <summary>
        /// 碰到栓塞：栓塞放爆發 482A（全體）並消失〔BossMod〕，團滅級傷害〔攻略：灰機、MR、CGW〕。
        /// 玩家：距離 1.5 米內〔推論〕，責任在碰到的人。活水或手：中心距離在栓塞半徑 1.0〔記錄檔〕加首領半徑以內〔推論〕，責任在那隻首領的仇恨坦克。
        /// 繁中服分支（2026-12-19）：原本只判玩家、而且是全隊易傷加傷害降低，使用者決定「依照正式副本處理」，改成團滅級並加上首領的判定。
        /// 依生成時活水的實際位置定向，碰撞也看兩隻首領當下的位置。拉晚或切入內圈仍會撞到。
        /// </summary>
        private bool CheckEmboli()
        {
            if (_defeated || !_emboliActive.Any(active => active))
                return false;
            for (var k = 0; k < EmbolusKeys.Length; k++)
            {
                var embolus = Embolus(k);
                if (!_emboliActive[k] || !Active(embolus))
                    continue;
                var touching = AliveSlots.Where(slot =>
                    Vector2.Distance(Scene.Party[slot].JudgementPosition, embolus.Pos) <= TeaP1Data.EmbolusContact).ToArray();
                var bosses = new[] { (Liquid, "有生命活水"), (Hand, "活水之手") }
                    .Where(boss => Active(boss.Item1) && Vector2.Distance(boss.Item1.Pos, embolus.Pos) <= TeaP1Data.EmbolusRadius + boss.Item1.Entity.HitboxRadius)
                    .ToArray();
                if (touching.Length == 0 && bosses.Length == 0)
                    continue;
                embolus.ExecuteActionEffect(BurstAction, embolus, null, AliveParty, 8, 0.6f);
                VanishEmbolus(k);
                var who = touching.Select(slot => Roles[slot]).Concat(bosses.Select(boss => boss.Item2));
                var offenders = touching.Concat(bosses.Select(boss => SlotOf(TopEnmity(boss.Item1))).Where(slot => slot >= 0)).Distinct();
                WipeLevelHit("爆發", string.Join("、", who) + " 碰到栓塞。", offenders);
            }
            return _emboliActive.Any(active => active);
        }

        /// <summary>爆發（碰到栓塞時全體）〔遊戲資料〕0x482A；共用的 ActionId 沒有列（記錄檔沒出現）。</summary>
        private const uint BurstAction = 0x482A;

        // ── 活水倒下 ──

        private bool CheckDefeat()
        {
            if (_defeated || _health == null)
                return false;
            var data = TeaDamageData.LivingLiquid;
            if (_health.Zeroed || _health.Hp <= data.MaxHp * TeaP1Data.DefeatThreshold)
            {
                Defeat();
                return false;
            }
            return !_enraged && Now < TeaP1Data.EnrageAt;
        }

        /// <summary>
        /// 有生命活水倒下〔記錄檔〕：+0.04 巡航驅逐者喊話（臺詞 24000）、+0.5 栓塞消失、+0.76～1.14 手／龍捲／人偶消失、+9.5 活水消失。
        /// 慢場的限制器減檔及 P2 出場均隨實際擊殺延後。
        /// </summary>
        private void Defeat()
        {
            if (_defeated || _enraged)
                return;
            _defeated = true;
            _health?.Stop(report: true);
            if (DamageActive)
            {
                _delay = TeaP1Data.TransitionDelay(Now);
                var transition = new SimTimeline();
                AddTransition(transition);
                Scheduler.PlayAt(Guard(transition, () => !_enraged && !PhaseEnded), Origin, Scheduler.ElapsedSeconds);
                PrepareNextPhase?.Invoke(Origin + EmbedDuration);
            }
            var liquid = Liquid;
            var hand = Hand;
            foreach (var boss in new[] { liquid, hand })
            {
                if (!Active(boss))
                    continue;
                boss.StopCasting();
                boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                boss.StopMoving();
                boss.SetTargetable(false);
            }
            foreach (var rage in RageKeys.Select(Actor).Where(Active))
                rage.StopCasting();
            Scene.PlayDeath(liquid);
            Scene.EntityManager.SetCombatTarget(null);
            _host.LogSim(FormattableString.Invariant($"有生命活水倒下（{Now:0.00} 秒；記錄檔 {TeaP1Data.LogDefeatAt:0.00} 秒）。"));
            Scheduler.ScheduleAfter(TeaP1Data.LineAfterDefeat,
                () => Say(TeaSchedule.LineCruiseChaserLimitCut, Scene.CruiseChaserName, CruiseChaser), "巡航驅逐者臺詞");
            Scheduler.ScheduleAfter(TeaP1Data.EmbolusVanishAfterDefeat, () =>
            {
                for (var k = 0; k < EmbolusKeys.Length; k++)
                    VanishEmbolus(k);
            }, "栓塞消失");
            Scheduler.ScheduleAfter(TeaP1Data.AddsVanishAfterDefeat, () =>
            {
                HideBoss(hand);
                foreach (var actor in RageKeys.Concat(DollKeys).Select(Actor).Where(Active))
                {
                    Scene.EntityManager.SetEnemyListVisibility(actor, false);
                    Scene.Conceal(actor);
                    actor.ActorSetPos(new Vector3(Scene.ParkedPosition, 0), 0);
                }
            }, "活水之手、龍捲、人偶消失");
            Scheduler.ScheduleAfter(TeaP1Data.LiquidVanishAfterDefeat, () => HideBoss(liquid), "有生命活水消失");
            Scheduler.ScheduleAfter(TeaP1Data.PuddleRemoveAfterDefeat, RemovePuddles, "龍捲的水窪消失");
        }

        /// <summary>
        /// 龍捲底下的水窪〔記錄檔：場地物件 1E9998，在三個龍捲的位置〕。位置隨龍捲變動，不帶版面編號生成（同原作者絕 光暗未來殲滅戰的冰圈殘留）；
        /// 事件編號用絕 亞歷山大殲滅戰的副本控制器〔推論〕。記錄檔裡淡出的模型狀態（256→2304）沒有做，直接刪除。
        /// </summary>
        private void SpawnPuddles()
        {
            for (var i = 0; i < _puddles.Length; i++)
            {
                if (_puddles[i] != null)
                    continue;
                try
                {
                    _puddles[i] = Scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)(TeaP1Data.PuddleEObjIndex + i),
                        BaseId = TeaP1Data.PuddleBase,
                        EventId = Scene.DirectorId,
                        Pos = new Vector3(TornadoPosition(i), 0),
                        Heading = 0,
                    });
                }
                catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
                {
                    _host.LogWarning($"龍捲的水窪 {i + 1} 生成失敗（{error.Message}）。");
                }
            }
        }

        private void RemovePuddles()
        {
            for (var i = 0; i < _puddles.Length; i++)
            {
                var puddle = _puddles[i];
                _puddles[i] = null;
                if (puddle == null)
                    continue;
                try
                {
                    Scene.RemoveEObj(puddle);
                }
                catch (InvalidOperationException error)
                {
                    _host.LogVerbose($"龍捲的水窪 {i + 1} 刪除失敗（{error.Message}）。");
                }
            }
        }

        protected override void OnStop()
        {
            // 繁中服分支（2026-12-19）：首領傷害，沒開啟時不做事。全程在 P1 結束時也經由 EmbedStop 走到這裡：串接時不關
            // （StopIncomingOnEnd，P2 接著換段落；手動停止時由 TeaFullRun.OnStop 最後關），單獨練習時關閉。
            StopIncomingOnEnd();
            Hold(Liquid);
            Hold(Hand);
            base.OnStop();
            // 停止模擬時場地物件由模擬本身回收（同 TeaP4），這裡只放掉參照。
            Array.Clear(_puddles, 0, _puddles.Length);
        }

        // ── 隊員走位 ──

        /// <summary>P1 的走位：照 TeaP1Data.P1Path，以跑速直線走、比記錄檔的時間早一點到（出發時間在建時間軸時就算好）。</summary>
        private void AddP1Movement(SimTimeline timeline)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                // 只改坦克的目的地。走位由 Move 限定為模擬隊員，首領依實際仇恨與位置追擊。
                var guide = slot == 0 ? Liquid : slot == 1 ? Hand : null;
                var path = Active(guide)
                    ? TeaP1Data.TankPath(slot, guide.Entity.HitboxRadius)
                    : TeaP1Data.P1Path(slot);
                var nominal = path.Select(P1World).ToArray();
                var departures = new double[path.Count];
                var previousAt = 0.0;
                var previous = TeaP1Data.PrePull[slot];
                for (var k = 0; k < path.Count; k++)
                {
                    departures[k] = TeaP1Data.Departure(previousAt, previous, path[k].At, nominal[k]);
                    previousAt = path[k].At;
                    previous = nominal[k];
                }
                for (var k = 0; k < path.Count; k++)
                {
                    var member = slot;
                    var point = path[k];
                    var position = nominal[k];
                    var hold = k + 1 < path.Count ? departures[k + 1] : TeaP1Data.LimitCutAt + TeaP1Data.GatherDepartAt;
                    timeline.At(departures[k], () =>
                    {
                        if (_defeated)
                            return;
                        var destination = point.Dodge ? DodgePosition(member, position) : position;
                        Move(member, Spot(destination, point.Spread), point.At, Math.Max(hold, point.At), urgent: true);
                    }, "P1 走位：" + Roles[member]);
                }
            }
        }

        /// <summary>
        /// H1、D4 閃開看得到的萬變水波〔記錄檔：往內側移約 2.7 米〕：以龍捲為圓心、維持距離，轉到扇形外 30°（往 M 那一側）。
        /// 依實際的扇形方向算（練習者站得比較近時扇形朝練習者，替身也一樣轉開）。
        /// </summary>
        private Vector2 DodgePosition(int slot, Vector2 nominal)
        {
            if (_dodges[slot].HasValue)
                return _dodges[slot].Value;
            var index = Array.IndexOf(TeaP1Data.CascadeBaits, slot);
            if (index < 0 || !IsAlive(slot) || Now < TeaP1Data.CascadeFaceAt)
                return nominal;
            var tornado = TornadoPosition(index);
            var distance = Vector2.Distance(Scene.Party[slot].Pos, tornado);
            var dodge = TeaP1Data.DodgeFan(tornado, _visibleFan[index], distance, MissingPoint);
            _dodges[slot] = dodge;
            return dodge;
        }

        // ── 限制器減檔 ──

        private void AddLimitCut(SimTimeline timeline)
        {
            var origin = LimitCutStart;
            timeline.At(origin, () =>
            {
                Scene.EntityManager.SetCombatTarget(null);
                if (Active(CruiseChaser))
                    CruiseChaser.ActorControl(ActorControlCategory.SetAnimationState, 1, 1);
            }, "限制器減檔開始");
            for (var number = 1; number <= 8; number++)
            {
                var n = number;
                timeline.At(origin + (n - 1) * TeaP1Data.IconInterval,
                    () => Icon(NumberSlot(n), TeaP1Data.FirstNumberIcon + (uint)(n - 1)), $"{n} 號點名");
                timeline.At(origin + TeaP1Data.HitAt(n) - TeaP1Data.KnockbackImmunityLead, () =>
                {
                    // 〔記錄檔〕每個人在自己被打之前都開了防擊退（演出）。
                    var slot = NumberSlot(n);
                    if (IsSimulated(slot) && IsAlive(slot))
                        Scene.Party[slot].UseKnockbackImmunity();
                }, $"{n} 號開防擊退");
            }

            for (var volley = 0; volley < TeaP1Data.CannonAt.Length; volley++)
            {
                var v = volley;
                timeline.At(origin + TeaP1Data.CannonAt[v], () => HawkBlaster(v), $"鷹式破壞砲（第 {v + 1} 發）");
            }
            for (var pair = 0; pair < 4; pair++)
            {
                var p = pair;
                timeline.At(origin + TeaP1Data.TeleportAt[p], () => Teleport(p), $"巡航驅逐者瞬移（{p * 2 + 1} 號）");
                timeline.At(origin + TeaP1Data.TeleportAt[p] + TeaP1Data.TeleportAnimationDelay,
                    () => Play(CruiseChaser, TeaP1Data.TeleportAnimation), "巡航驅逐者瞬移的動作");
                timeline.At(origin + TeaP1Data.SwordAt[p], () => Sword(p), $"阿爾法之劍（{p * 2 + 1} 號）");
                timeline.At(origin + TeaP1Data.BlasstyAt[p] - TeaP1Data.BlasstyTurnLead, () => FaceEven(p), $"巡航驅逐者轉向 {p * 2 + 2} 號");
                timeline.At(origin + TeaP1Data.BlasstyAt[p], () => Blassty(p), $"超級摧毀者衝擊（{p * 2 + 2} 號）");
                timeline.At(origin + TeaP1Data.BlasstyAt[p] + TeaP1Data.HideAfterBlassty, () => Scene.Conceal(CruiseChaser), "巡航驅逐者消失");
            }

            timeline.At(origin + TeaP1Data.ClearAt, () =>
            {
                // 〔記錄檔〕所有人的魔法受傷加重、物理受傷加重同時清除。
                for (var slot = 0; slot < Scene.Party.Count; slot++)
                {
                    ClearStatus(slot, StatusId.魔法受傷加重);
                    ClearStatus(slot, StatusId.物理受傷加重);
                }
                if (Active(CruiseChaser))
                    CruiseChaser.ActorControl(ActorControlCategory.SetAnimationState, 1, 0);
            }, "限制器減檔結束：清除易傷");
            // 〔記錄檔〕巡航驅逐者回到 (104,100)、殘暴正義號到 (94,100)，都面向南、不可選中（99.82 才可選中，P2 處理）。重複顯示不影響 P2。
            timeline.At(origin + TeaP1Data.CruiseChaserReturnAt, () => Scene.Reveal(CruiseChaser, TeaP1Data.CruiseChaserP2, 0), "巡航驅逐者回到東邊");
            timeline.At(origin + TeaP1Data.BruteJusticeArrivesAt, () => Scene.Reveal(BruteJustice, TeaP1Data.BruteJusticeP2, 0), "殘暴正義號出現");
            // 臺詞在 P2 的零點（正義飛踢）之前，全程時 P2 從零點開始播放，所以一律由 P1 播放；正義飛踢是 P2 的零點，全程時由 P2 處理。
            timeline.At(origin + TeaP1Data.BruteJusticeLineAt,
                () => Say(TeaSchedule.LineBruteJusticeP2, Scene.BruteJusticeName, BruteJustice), "殘暴正義號臺詞");
            timeline.At(origin + TeaP1Data.JusticeKickAt, () =>
            {
                if (Embedded || !Active(BruteJustice))
                    return;
                Raidwide(BruteJustice, ActionId.正義飛踢);
                // 〔記錄檔〕同一刻副本控制器換 P2 音樂 2D3、場地效果第 07 號 00020004（前 4 位是播放、後 4 位是保存）。
                MapEffect(7, 2, 4);
                Bgm(0x2D3);
            }, "正義飛踢（單獨練習時的收尾）");

            AddLimitCutMovement(timeline);
        }

        /// <summary>限制器減檔的走位：照號碼走 TeaP1Data.LimitCutPath（a 在 _base），P1 結束後 66.5 秒先到中心集合。</summary>
        private void AddLimitCutMovement(SimTimeline timeline)
        {
            var origin = LimitCutStart;
            for (var slot = 0; slot < 8; slot++)
            {
                var member = slot;
                var path = TeaP1Data.LimitCutPath(NumberOf(slot));
                var world = path.Select(point => TeaP1Data.LimitCutWorld(point.Offset, _base)).ToArray();
                var departures = new double[path.Count];
                departures[0] = TeaP1Data.GatherDepartAt;
                for (var k = 1; k < path.Count; k++)
                    departures[k] = TeaP1Data.Departure(path[k - 1].At, world[k - 1], path[k].At, world[k]);
                for (var k = 0; k < path.Count; k++)
                {
                    var point = path[k];
                    var position = world[k];
                    var hold = k + 1 < path.Count ? departures[k + 1] : point.At + 3;
                    timeline.At(origin + departures[k],
                        () => Move(member, Spot(position, point.Spread), origin + point.At, origin + Math.Max(hold, point.At), urgent: true),
                        "限制器減檔走位：" + Roles[member]);
                }
            }
        }

        /// <summary>鷹式破壞砲（半徑 10）〔記錄檔〕：被打到就陣亡（規則 3：記錄檔沒有人被打到，傷害未知，當作即死〔自訂〕）。沒有預兆（記錄檔看不到）。</summary>
        private void HawkBlaster(int volley)
        {
            var points = TeaP1Data.CannonPoints(_base, volley);
            var area = AreaOf(ActionId.鷹式破壞砲_4830, 0, null, ActionArea.Circle(TeaP1Data.CannonRadius));
            Run(points.Select((point, index) => (SimCheck)Avoid("鷹式破壞砲", ActionId.鷹式破壞砲_4830, point, index, area)).ToArray());
        }

        private Vector2? AlivePosition(int slot) => IsAlive(slot) ? Scene.Party[slot].JudgementPosition : (Vector2?)null;

        /// <summary>巡航驅逐者瞬移到奇數號的方向（TeaP1Data.TeleportPoint〔推論〕），面向外側。</summary>
        private void Teleport(int pair)
        {
            var cruiser = CruiseChaser;
            if (!Active(cruiser))
                return;
            var odd = NumberSlot(pair * 2 + 1);
            _cruiserPoint = TeaP1Data.TeleportPoint(AlivePosition(odd), _base + TeaP1Data.PairCompass[pair]);
            Scene.Reveal(cruiser, _cruiserPoint, TeaP1Data.OutwardHeading(TeaP1Data.CompassOf(_cruiserPoint)));
            // 繁中服分支（2026-12-19 診斷）：使用者回報全程時限制器減檔看不到巡航驅逐者（單獨練 P1 看得到）。
            // 重播檔顯示位置與判定都正常，記下顯示狀態找原因；確認後移除。
            LogCruiserDraw($"瞬移（{pair * 2 + 1} 號）");
            Scheduler.ScheduleAfter(0.1, () => LogCruiserDraw($"瞬移後 0.1 秒（{pair * 2 + 1} 號）"), "診斷：巡航驅逐者顯示狀態");
            Scheduler.ScheduleAfter(1.0, () => LogCruiserDraw($"瞬移後 1 秒（{pair * 2 + 1} 號）"), "診斷：巡航驅逐者顯示狀態");
        }

        /// <summary>診斷用（2026-12-19）：巡航驅逐者的位置、繪製旗標、模型是否載入、可否選中。</summary>
        private void LogCruiserDraw(string when)
        {
            try
            {
                var cruiser = CruiseChaser;
                if (cruiser == null || !cruiser.IsActive)
                {
                    _host.LogVerbose($"[診斷] 巡航驅逐者 {when}：實體不在（null 或已失效）。");
                    return;
                }
                var native = cruiser.Entity.Native;
                var flags = (ulong)native.RenderFlags.Get();
                var drawObject = native.DrawObject;
                var loaded = drawObject.IsNull() ? "未載入" : "已載入";
                _host.LogVerbose(FormattableString.Invariant(
                    $"[診斷] 巡航驅逐者 {when}：位置 ({cruiser.Pos.X:0.00}, {cruiser.Pos.Y:0.00})，繪製旗標 0x{flags:X}，模型{loaded}，編號 {cruiser.Id:X8}，全程串接 {Embedded}。"));
            }
            catch (Exception error)
            {
                _host.LogVerbose($"[診斷] 巡航驅逐者 {when}：讀取顯示狀態失敗（{error.Message}）。");
            }
        }

        /// <summary>
        /// 超級摧毀者衝擊前 0.04 秒（TeaP1Data.BlasstyTurnLead），巡航驅逐者原地瞬間轉向偶數號。
        /// 繁中服分支（2026-12-19，使用者回報 2／4／6 號的超級摧毀者衝擊不是直線衝刺）：原本用 FaceNetwork（ActorMove 轉向），
        /// 客戶端要約 0.4～0.5 秒才轉完；衝刺是 4B4F 動作（mon_sp002）本身的位移、方向跟著模型當下的面向，所以衝刺途中一路轉、走成弧線。
        /// 〔記錄檔〕實戰在出招前約 0.044 秒用 271（ActorSetPos）把面向直接設成出招方向，位置不變，整段沒有 270（ActorMove）。
        /// 改成 ActorSetPos 瞬間轉向（同 TeaP3 的 CC 超級摧毀者衝擊，Turn）。判定用的面向（EvenHeading）不變。
        /// </summary>
        private void FaceEven(int pair)
        {
            var cruiser = CruiseChaser;
            if (!Active(cruiser))
                return;
            TurnInstantly(cruiser, EvenHeading(pair));
        }

        /// <summary>
        /// 繁中服分支（2026-12-19）：原地瞬間轉向（ActorSetPos，位置不變），客戶端立刻套用面向，不像 ActorMove 會內插轉身。
        /// 限制器減檔期間巡航驅逐者沒有移動或仇恨跟隨，不需要像 FaceNetwork 那樣先 StopMoving。
        /// </summary>
        private static void TurnInstantly(SimActor actor, float heading) => actor.ActorSetPos(actor.Pos3D, heading);

        private float EvenHeading(int pair)
        {
            var target = AlivePosition(NumberSlot(pair * 2 + 2)) ?? TeaP1Data.Polar(_base + TeaP1Data.PairCompass[pair], 13.5);
            return Vector2.Distance(target, _cruiserPoint) < 1
                ? TeaP1Data.OutwardHeading(TeaP1Data.CompassOf(_cruiserPoint)) + (float)Math.PI
                : TeaP1Data.HeadingTo(_cruiserPoint, target);
        }

        /// <summary>阿爾法之劍：從瞬移點朝奇數號的 90° 扇形（射程 25＋巡航驅逐者半徑），打到的奇數號附加易傷〔記錄檔〕。</summary>
        private void Sword(int pair)
        {
            var cruiser = CruiseChaser;
            if (!Active(cruiser))
                return;
            var number = pair * 2 + 1;
            var odd = NumberSlot(number);
            var target = AlivePosition(odd) ?? TeaP1Data.Polar(_base + TeaP1Data.PairCompass[pair], 19);
            var heading = Vector2.Distance(target, _cruiserPoint) < 1
                ? TeaP1Data.OutwardHeading(TeaP1Data.CompassOf(_cruiserPoint))
                : TeaP1Data.HeadingTo(_cruiserPoint, target);
            // 繁中服分支（2026-12-19）：原本用 FaceNetwork（ActorMove，客戶端內插轉身），改成瞬間轉向，和超級摧毀者衝擊的 FaceEven 一致，
            // 避免揮刀時模型還在慢慢轉。〔記錄檔〕每次 4834 前約 0.045 秒同樣有一筆 271（ActorSetPos），這裡在出招同一刻轉向（同 TeaP3 的 CC）。
            TurnInstantly(cruiser, heading);
            var hitbox = cruiser.Entity.HitboxRadius;
            var area = AreaOf(ActionId.阿爾法之劍_4834, hitbox, 90, ActionArea.Cone(25 + hitbox, 90));
            NumberHit(cruiser, ActionId.阿爾法之劍_4834, "阿爾法之劍", number, area, heading);
        }

        /// <summary>超級摧毀者衝擊：從瞬移點朝偶數號的直線（長 50＋巡航驅逐者半徑、寬 10），打到的偶數號附加易傷〔記錄檔〕。</summary>
        private void Blassty(int pair)
        {
            var cruiser = CruiseChaser;
            if (!Active(cruiser))
                return;
            var heading = EvenHeading(pair);
            var hitbox = cruiser.Entity.HitboxRadius;
            var area = AreaOf(ActionId.超級摧毀者衝擊_4B4F, hitbox, null, ActionArea.Rectangle(50 + hitbox, 10));
            NumberHit(cruiser, ActionId.超級摧毀者衝擊_4B4F, "超級摧毀者衝擊", pair * 2 + 2, area, heading);
        }

        /// <summary>
        /// 號碼的攻擊打到的人：該號碼（技能鎖定他，一定打到）附加魔法受傷加重 9.96 秒與物理受傷加重 16.96 秒〔記錄檔〕，身上已有易傷就陣亡（規則 2）；
        /// 其他被打到的人照易傷規則處罰。沒有擊退（記錄檔每個人都開了防擊退，沒有足夠資料）。
        /// </summary>
        private void NumberHit(SimActor cruiser, ActionId action, string name, int number, ActionArea area, float heading)
        {
            var intended = NumberSlot(number);
            var hits = HitSlots(area, _cruiserPoint, heading);
            if (IsAlive(intended) && !hits.Contains(intended))
                hits = hits.Concat(new[] { intended }).ToArray();
            cruiser.ExecuteActionEffect((uint)action, IsAlive(intended) ? Scene.Party[intended] : cruiser, heading, Actors(hits), 8, 0.6f);
            // 繁中服分支（2026-12-19）：首領傷害只扣該號碼的人（其他被打到的人是失誤，照易傷規則處罰），易傷在扣血之後才附加；沒勾選時行為不變。
            JudgeHits(hits.OrderBy(slot => slot),
                slot => Hit(slot, name, cruiser, slot == intended ? null : $"不是 {number} 號卻被{name}打到（你是 {NumberOf(slot)} 號）。", water: false),
                slot => slot == intended,
                slot =>
                {
                    if (slot != intended)
                        return;
                    Status(slot, StatusId.魔法受傷加重, TeaP1Data.NumberMagicVulnerabilitySeconds, cruiser);
                    Status(slot, StatusId.物理受傷加重, TeaP1Data.NumberPhysicalVulnerabilitySeconds, cruiser);
                }, action, cruiser);
        }
    }
}
